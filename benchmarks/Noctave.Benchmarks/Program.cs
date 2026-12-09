using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Running;
using Noctave.Audio;
using Noctave.Engine.Audio;
using Noctave.Engine.Gameplay;
using Noctave.Engine.Music;
using Noctave.Engine.Songs;
using Noctave.Engine.Timing;

namespace Noctave.Benchmarks;

internal static class Program
{
    private static void Main(string[] args) => BenchmarkSwitcher.FromAssembly(typeof(Program).Assembly).Run(args);
}

/// <summary>Per-frame gameplay cost. At 240 FPS the whole frame budget is 4.16 ms: the session must stay in the microsecond range and allocate nothing.</summary>
[MemoryDiagnoser]
public class GameplayBenchmarks
{
    private GameplaySession _session = null!;
    private readonly ManualClock _clock = new();

    private sealed class ManualClock : IClockSource
    {
        public double Seconds;
        public double Now => Seconds;
        public double FromTimestamp(long ticks) => ticks / 1_000_000.0;
    }

    [GlobalSetup]
    public void Setup()
    {
        var library = SongLibrary.Load();
        var song = library.Songs.OrderByDescending(s => s.Notes).First();
        _session = new GameplaySession(song, library.GetChart(song), new PianoLayout(21, 108), new GameOptions(), new SongClock(_clock), new NullAudioEngine());
        _session.Update(GameplaySession.CountdownSeconds + 0.01);
    }

    [Benchmark]
    public void UpdateFrame()
    {
        _clock.Seconds += 1.0 / 240;
        _session.Update(1.0 / 240);
    }

    [Benchmark]
    public void JudgeNoteOn() => _session.NoteOn(60, 100, (long)(_clock.Seconds * 1_000_000));
}

/// <summary>Audio callback cost for a 128-frame buffer (~2.7 ms at 48 kHz) with a dense chord sounding.</summary>
[MemoryDiagnoser]
public class AudioBenchmarks
{
    private AudioEngine _engine = null!;
    private readonly float[] _buffer = new float[128 * 2];

    [GlobalSetup]
    public void Setup()
    {
        _engine = new AudioEngine();
        for (int n = 40; n < 88; n += 4) _engine.NoteOn(n, 110);
    }

    [Benchmark]
    public void Render128Frames() => _engine.Render(_buffer, 128);
}
