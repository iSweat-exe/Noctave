using System.Diagnostics;
using System.Runtime.InteropServices;
using NAudio.CoreAudioApi;
using NAudio.Wave;

namespace Noctave.Audio;

internal interface IAudioOutput : IDisposable
{
    double LatencySeconds { get; }
    void Start(RenderCallback render);
}

internal delegate void RenderCallback(Span<float> stereo, int frames);

/// <summary>WASAPI event-driven output (shared mode by default, exclusive on request) for low latency.</summary>
internal sealed class WasapiAudioOutput : IAudioOutput
{
    private readonly WasapiOut _out;
    private readonly Provider _provider;

    public double LatencySeconds { get; }

    public WasapiAudioOutput(int sampleRate, int latencyMs, bool exclusive)
    {
        _provider = new Provider(sampleRate);
        _out = new WasapiOut(exclusive ? AudioClientShareMode.Exclusive : AudioClientShareMode.Shared, true, latencyMs);
        _out.Init(_provider);
        // The device holds roughly two buffers of latency in event-driven mode.
        LatencySeconds = latencyMs * 2 / 1000.0;
    }

    public void Start(RenderCallback render)
    {
        _provider.Callback = render;
        _out.Play();
    }

    public void Dispose()
    {
        _out.Stop();
        _out.Dispose();
    }

    private sealed class Provider : IWaveProvider
    {
        private float[] _scratch = new float[4096 * 2];
        private bool _prioritised;

        public Provider(int sampleRate) => WaveFormat = WaveFormat.CreateIeeeFloatWaveFormat(sampleRate, 2);

        public WaveFormat WaveFormat { get; }
        public RenderCallback? Callback { get; set; }

        public int Read(byte[] buffer, int offset, int count)
        {
            if (!_prioritised)
            {
                _prioritised = true;
                Prioritise();
            }

            int frames = count / 8;
            if (frames * 2 > _scratch.Length) _scratch = new float[frames * 2];
            if (Callback is { } cb) cb(_scratch, frames);
            else Array.Clear(_scratch, 0, frames * 2);
            Buffer.BlockCopy(_scratch, 0, buffer, offset, frames * 8);
            return frames * 8;
        }

        private static void Prioritise()
        {
            try
            {
                Thread.CurrentThread.Priority = ThreadPriority.Highest;
                if (OperatingSystem.IsWindows())
                {
                    uint task = 0;
                    AvSetMmThreadCharacteristicsW("Pro Audio", ref task);
                }
            }
            catch { /* best effort */ }
        }

        [DllImport("avrt.dll", CharSet = CharSet.Unicode)]
        private static extern IntPtr AvSetMmThreadCharacteristicsW(string taskName, ref uint taskIndex);
    }
}
