using Noctave.Engine.Audio;
using Noctave.Engine.Timing;

namespace Noctave.Audio;

public sealed class AudioEngineOptions
{
    public int SampleRate { get; init; } = 48000;
    /// <summary>Requested device buffer in milliseconds (shared mode). Lower = less latency, more risk of glitches.</summary>
    public int LatencyMs { get; init; } = 10;
    public bool ExclusiveMode { get; init; }
}

/// <summary>
/// Dedicated audio backend: owns its real-time render thread (via WASAPI), receives commands through a
/// lock-free queue and exposes a sample-accurate clock. Nothing on the game thread ever blocks on audio.
/// </summary>
public sealed class AudioEngine : IAudioEngine
{
    private readonly AudioEngineOptions _options;
    private readonly CommandQueue _queue = new();
    private readonly PianoSynth _synth;
    private readonly ClickGenerator _click;
    private readonly AudioClockSource _clock;
    private IAudioOutput? _output;
    private long _framesRendered;
    private float _master = 0.8f, _music = 0.7f, _metro = 0.5f; // audio-thread copies

    public AudioEngine(AudioEngineOptions? options = null)
    {
        _options = options ?? new AudioEngineOptions();
        _synth = new PianoSynth(_options.SampleRate);
        _click = new ClickGenerator(_options.SampleRate);
        _clock = new AudioClockSource(_options.SampleRate);
    }

    public bool IsRunning => _output is not null;
    public IClockSource Clock => _clock;
    public double OutputLatency => _clock.Latency;
    public string? LastError { get; private set; }

    private float _masterTarget = 0.8f, _musicTarget = 0.7f, _metroTarget = 0.5f;
    public float MasterVolume { get => _masterTarget; set { _masterTarget = Math.Clamp(value, 0, 1); Send(AudioCommandType.MasterVolume, 0, 0, _masterTarget); } }
    public float MusicVolume { get => _musicTarget; set { _musicTarget = Math.Clamp(value, 0, 1); Send(AudioCommandType.MusicVolume, 0, 0, _musicTarget); } }
    public float MetronomeVolume { get => _metroTarget; set { _metroTarget = Math.Clamp(value, 0, 1); Send(AudioCommandType.MetronomeVolume, 0, 0, _metroTarget); } }

    public void Start()
    {
        if (_output is not null) return;
        try
        {
            var output = new WasapiAudioOutput(_options.SampleRate, _options.LatencyMs, _options.ExclusiveMode);
            output.Start(Render);
            _clock.Latency = output.LatencySeconds;
            _output = output;
        }
        catch (Exception e)
        {
            // No audio device (or WASAPI unavailable): the game keeps running silently on the Stopwatch clock.
            LastError = e.Message;
            _output = null;
        }
    }

    private void Send(AudioCommandType type, int a, int b, float f) => _queue.TryEnqueue(new AudioCommand(type, a, b, f));

    public void NoteOn(int midi, int velocity, bool demo = false) => Send(AudioCommandType.NoteOn, midi, (velocity & 0x7F) | (demo ? 0x100 : 0), 0);
    public void NoteOff(int midi) => Send(AudioCommandType.NoteOff, midi, 0, 0);
    public void SustainPedal(bool down) => Send(AudioCommandType.Sustain, down ? 1 : 0, 0, 0);
    public void AllNotesOff() => Send(AudioCommandType.AllNotesOff, 0, 0, 0);
    public void Click(bool accent) => Send(AudioCommandType.Click, accent ? 1 : 0, 0, 0);

    /// <summary>Real-time render callback: fills <paramref name="stereo"/> (interleaved L/R) with <paramref name="frames"/> frames.</summary>
    public void Render(Span<float> stereo, int frames)
    {
        stereo[..(frames * 2)].Clear();

        while (_queue.TryDequeue(out var c))
        {
            switch (c.Type)
            {
                case AudioCommandType.NoteOn: _synth.NoteOn(c.A, c.B & 0x7F, (c.B & 0x100) != 0, _music); break;
                case AudioCommandType.NoteOff: _synth.NoteOff(c.A); break;
                case AudioCommandType.Sustain: _synth.Sustain(c.A != 0); break;
                case AudioCommandType.AllNotesOff: _synth.AllNotesOff(); break;
                case AudioCommandType.Click: _click.Trigger(c.A != 0); break;
                case AudioCommandType.MasterVolume: _master = c.F; break;
                case AudioCommandType.MusicVolume: _music = c.F; break;
                case AudioCommandType.MetronomeVolume: _metro = c.F; break;
            }
        }

        _synth.Render(stereo, frames, _master);
        _click.Render(stereo, frames, _metro * _master);

        // Soft limiter (tanh-like) so a dense chord can never clip.
        for (int i = 0; i < frames * 2; i++)
        {
            float x = stereo[i];
            stereo[i] = x / (1f + MathF.Abs(x));
        }

        _framesRendered += frames;
        _clock.Publish(_framesRendered);
    }

    public void Dispose()
    {
        _output?.Dispose();
        _output = null;
    }
}
