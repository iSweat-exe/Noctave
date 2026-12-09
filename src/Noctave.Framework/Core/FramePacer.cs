using System.Diagnostics;

namespace Noctave.Framework.Core;

/// <summary>
/// Limits the frame rate with a hybrid sleep/spin wait for steady pacing. With a 1 ms system timer
/// (see Noctave.Platform) the sleep part is accurate; the final stretch is spun for sub-millisecond precision.
/// </summary>
public sealed class FramePacer
{
    private readonly long _frequency = Stopwatch.Frequency;
    private long _interval;
    private long _deadline;

    public int TargetFps { get; private set; }

    public void SetTarget(int fps)
    {
        TargetFps = fps;
        _interval = fps <= 0 ? 0 : _frequency / fps;
        _deadline = Stopwatch.GetTimestamp() + _interval;
    }

    public void Wait()
    {
        if (_interval == 0) return;
        long now = Stopwatch.GetTimestamp();
        long sleepMargin = _frequency / 500; // spin the last 2 ms
        while (_deadline - now > sleepMargin)
        {
            Thread.Sleep(1);
            now = Stopwatch.GetTimestamp();
        }
        var spin = new SpinWait();
        while (now < _deadline)
        {
            spin.SpinOnce(-1);
            now = Stopwatch.GetTimestamp();
        }
        _deadline += _interval;
        if (now - _deadline > _interval * 2) _deadline = now + _interval; // fell behind: do not burst to catch up
    }
}

/// <summary>Rolling frame-time statistics for the FPS overlay.</summary>
public sealed class FrameStats
{
    private readonly double[] _times = new double[240];
    private int _index, _count;

    public void Add(double seconds)
    {
        _times[_index] = seconds;
        _index = (_index + 1) % _times.Length;
        _count = Math.Min(_count + 1, _times.Length);
    }

    public double AverageFps
    {
        get
        {
            if (_count == 0) return 0;
            double sum = 0;
            for (int i = 0; i < _count; i++) sum += _times[i];
            return _count / sum;
        }
    }

    public double WorstFrameMs
    {
        get
        {
            double worst = 0;
            for (int i = 0; i < _count; i++) worst = Math.Max(worst, _times[i]);
            return worst * 1000;
        }
    }

    /// <summary>Average FPS of the slowest 1 % of the recent frames.</summary>
    public double OnePercentLowFps
    {
        get
        {
            if (_count == 0) return 0;
            int n = Math.Max(1, _count / 100);
            Span<double> copy = stackalloc double[_times.Length];
            _times.AsSpan(0, _count).CopyTo(copy);
            var s = copy[.._count];
            s.Sort();
            double sum = 0;
            for (int i = _count - n; i < _count; i++) sum += s[i];
            return n / sum;
        }
    }
}
