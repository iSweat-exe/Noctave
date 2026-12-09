using Noctave.Engine.Audio;
using Noctave.Engine.Songs;
using Noctave.Engine.Timing;

namespace Noctave.Tests;

/// <summary>Manually advanced clock. Timestamps are expressed directly in microseconds.</summary>
internal sealed class FakeClock : IClockSource
{
    public double Seconds { get; set; }
    public double Now => Seconds;
    public double FromTimestamp(long ticks) => ticks / 1_000_000.0;
    public static long Ticks(double seconds) => (long)Math.Round(seconds * 1_000_000.0);
}

internal sealed class RecordingAudio : IAudioEngine
{
    public int NoteOns, Clicks;
    public bool IsRunning => true;
    public IClockSource Clock { get; } = new FakeClock();
    public double OutputLatency => 0;
    public float MasterVolume { get; set; } = 1;
    public float MusicVolume { get; set; } = 1;
    public float MetronomeVolume { get; set; } = 1;
    public void NoteOn(int midi, int velocity, bool demo = false) => NoteOns++;
    public void NoteOff(int midi) { }
    public void SustainPedal(bool down) { }
    public void AllNotesOff() { }
    public void Click(bool accent) => Clicks++;
    public void Start() { }
    public void Dispose() { }
}

internal static class Charts
{
    public static SongInfo Info(string title = "Test") => new() { Title = title, By = "Tests", Bpm = 120, Stars = 1, Seconds = 10, Bars = 4 };

    /// <summary>Four quarter notes at 120 BPM (0.5 s apart) on C4, D4, E4, F4, right hand.</summary>
    public static Chart FourNotes() => new(new[]
    {
        new ChartNote(60, 0, 1, Hand.Right), new ChartNote(62, 1, 1, Hand.Right),
        new ChartNote(64, 2, 1, Hand.Right), new ChartNote(65, 3, 1, Hand.Right),
    }, 120);
}
