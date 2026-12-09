using System.Diagnostics;
using Noctave.Engine.Timing;

namespace Noctave.Audio;

/// <summary>
/// Clock derived from the number of frames the device has consumed. Between audio callbacks it is
/// interpolated with the high-resolution timer, and it never goes backwards. This is the time base the
/// gameplay uses, so notes stay locked to what the player hears.
/// </summary>
public sealed class AudioClockSource : IClockSource
{
    private static readonly double TickSeconds = 1.0 / Stopwatch.Frequency;

    private readonly int _sampleRate;
    private readonly long _origin = Stopwatch.GetTimestamp();
    private int _version;
    private long _framesAtStamp;
    private long _stampTicks;
    private double _latency;
    private bool _hasAudio;
    private double _last;

    public AudioClockSource(int sampleRate) => _sampleRate = sampleRate;

    /// <summary>Seconds of audio that are buffered between the render callback and the speakers.</summary>
    public double Latency
    {
        get => _latency;
        set => _latency = value;
    }

    /// <summary>Called by the audio thread at the end of each render callback.</summary>
    internal void Publish(long totalFramesRendered)
    {
        Interlocked.Increment(ref _version); // odd: write in progress
        _framesAtStamp = totalFramesRendered;
        _stampTicks = Stopwatch.GetTimestamp();
        _hasAudio = true;
        Interlocked.Increment(ref _version); // even: stable
    }

    private double Compute(long nowTicks)
    {
        long frames, stamp;
        bool audio;
        int v1, v2;
        do
        {
            v1 = Volatile.Read(ref _version);
            frames = _framesAtStamp;
            stamp = _stampTicks;
            audio = _hasAudio;
            v2 = Volatile.Read(ref _version);
        } while (v1 != v2 || (v1 & 1) != 0);

        if (!audio) return (nowTicks - _origin) * TickSeconds;
        // Time (in audio seconds) of the sample the speakers are playing now.
        return frames / (double)_sampleRate + (nowTicks - stamp) * TickSeconds - _latency;
    }

    public double Now
    {
        get
        {
            double t = Compute(Stopwatch.GetTimestamp());
            double last = _last;
            if (t < last) t = last; // monotonic
            _last = t;
            return t;
        }
    }

    public double FromTimestamp(long stopwatchTicks) => Compute(stopwatchTicks);
}
