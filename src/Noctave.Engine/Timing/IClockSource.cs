using System.Diagnostics;

namespace Noctave.Engine.Timing;

/// <summary>
/// A monotonic time base in seconds. The audio backend provides one derived from the audio device's
/// own sample counter so that gameplay stays locked to what the player hears.
/// </summary>
public interface IClockSource
{
    /// <summary>Current time in seconds.</summary>
    double Now { get; }

    /// <summary>Converts a <see cref="Stopwatch.GetTimestamp"/> value captured earlier (e.g. in a MIDI callback) to this time base.</summary>
    double FromTimestamp(long stopwatchTicks);
}

public sealed class StopwatchClockSource : IClockSource
{
    private static readonly double TicksToSeconds = 1.0 / Stopwatch.Frequency;
    private readonly long _origin = Stopwatch.GetTimestamp();

    public double Now => (Stopwatch.GetTimestamp() - _origin) * TicksToSeconds;

    public double FromTimestamp(long stopwatchTicks) => (stopwatchTicks - _origin) * TicksToSeconds;
}
