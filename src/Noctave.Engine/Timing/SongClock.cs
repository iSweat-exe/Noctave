namespace Noctave.Engine.Timing;

/// <summary>
/// Position in the song, in chart seconds. Advances at <see cref="Speed"/> × real time against an
/// <see cref="IClockSource"/>; can be paused, seeked and held (wait mode) without drifting.
/// </summary>
public sealed class SongClock
{
    private readonly IClockSource _source;
    private double _baseSource;
    private double _baseSong;
    private bool _running;

    public SongClock(IClockSource source) => _source = source;

    public IClockSource Source => _source;

    public bool IsRunning => _running;

    public double Speed { get; private set; } = 1.0;

    /// <summary>Input/audio latency compensation in seconds, applied to timestamped input only.</summary>
    public double InputOffset { get; set; }

    public double Position => _running ? _baseSong + (_source.Now - _baseSource) * Speed : _baseSong;

    /// <summary>Song position corresponding to a host timestamp (Stopwatch ticks), for timestamped MIDI input.</summary>
    public double PositionAt(long stopwatchTicks)
    {
        if (!_running) return _baseSong + InputOffset * Speed;
        return _baseSong + (_source.FromTimestamp(stopwatchTicks) - _baseSource) * Speed + InputOffset * Speed;
    }

    public void Seek(double songSeconds)
    {
        _baseSong = songSeconds;
        _baseSource = _source.Now;
    }

    public void Start(double fromSongSeconds)
    {
        _baseSong = fromSongSeconds;
        _baseSource = _source.Now;
        _running = true;
    }

    public void Pause()
    {
        if (!_running) return;
        _baseSong = Position;
        _running = false;
    }

    public void Resume()
    {
        if (_running) return;
        _baseSource = _source.Now;
        _running = true;
    }

    public void SetSpeed(double speed)
    {
        double p = Position;
        Speed = Math.Clamp(speed, 0.1, 4);
        _baseSong = p;
        _baseSource = _source.Now;
    }

    /// <summary>Wait mode: never let the position go past <paramref name="limit"/>.</summary>
    public bool Hold(double limit)
    {
        if (Position <= limit) return false;
        _baseSong = limit;
        _baseSource = _source.Now;
        return true;
    }
}
