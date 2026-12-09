using Noctave.Engine.Gameplay;
using Noctave.Engine.Music;
using Noctave.Engine.Timing;

namespace Noctave.Tests;

public class GameplaySessionTests
{
    private static (GameplaySession s, FakeClock fake, RecordingAudio audio) Create(GameOptions? options = null)
    {
        var fake = new FakeClock();
        var audio = new RecordingAudio();
        var clock = new SongClock(fake);
        var session = new GameplaySession(Charts.Info(), Charts.FourNotes(), new PianoLayout(21, 108), options ?? new GameOptions { Wait = false }, clock, audio);
        return (session, fake, audio);
    }

    private static void FinishCountdown(GameplaySession s, FakeClock fake)
    {
        s.Update(GameplaySession.CountdownSeconds + 0.01);
        Assert.Equal(SessionPhase.Playing, s.Phase);
    }

    [Fact]
    public void CountdownThenPlaying()
    {
        var (s, fake, _) = Create();
        Assert.Equal(SessionPhase.Countdown, s.Phase);
        FinishCountdown(s, fake);
    }

    [Fact]
    public void PerfectTimestampedHitsScoreMaximum()
    {
        var (s, fake, _) = Create();
        FinishCountdown(s, fake);
        // Song time 0 corresponds to fake.Seconds == lead-in; the clock was resumed at fake time 0 from -LeadIn.
        double[] starts = { 0.0, 0.5, 1.0, 1.5 };
        int[] notes = { 60, 62, 64, 65 };
        for (int i = 0; i < 4; i++)
        {
            fake.Seconds = GameplaySession.LeadInSeconds + starts[i];
            s.Update(0.001);
            s.NoteOn(notes[i], 100, FakeClock.Ticks(fake.Seconds));
            s.NoteOff(notes[i]);
        }
        Assert.Equal(4, s.Score.Perfect);
        Assert.Equal(ScoreState.MaxScore, s.Score.Score);
        Assert.Equal(4, s.Score.MaxCombo);
    }

    [Fact]
    public void TimestampDecidesTheJudgementNotTheFrameTime()
    {
        var (s, fake, _) = Create();
        FinishCountdown(s, fake);
        // The frame runs 120 ms late, but the MIDI event happened exactly on time.
        fake.Seconds = GameplaySession.LeadInSeconds + 0.12;
        s.Update(0.001);
        s.NoteOn(60, 100, FakeClock.Ticks(GameplaySession.LeadInSeconds));
        Assert.Equal(1, s.Score.Perfect);
    }

    [Fact]
    public void LateHitIsGoodAndVeryLateIsMissedByTheScan()
    {
        var (s, fake, _) = Create();
        FinishCountdown(s, fake);
        fake.Seconds = GameplaySession.LeadInSeconds + 0.1;
        s.Update(0.001);
        s.NoteOn(60, 100, FakeClock.Ticks(fake.Seconds));
        Assert.Equal(1, s.Score.Good);

        fake.Seconds = GameplaySession.LeadInSeconds + 3.0;
        s.Update(0.001);
        Assert.Equal(3, s.Score.Miss);
    }

    [Fact]
    public void WrongKeyRaisesEventAndHurtsEnergy()
    {
        var (s, fake, _) = Create();
        FinishCountdown(s, fake);
        double energy = s.Score.Energy;
        JudgeEvent? seen = null;
        s.Judged += e => seen = e;
        fake.Seconds = GameplaySession.LeadInSeconds;
        s.Update(0.001);
        s.NoteOn(80, 100, FakeClock.Ticks(fake.Seconds));
        Assert.True(seen?.WrongKey);
        Assert.True(s.Score.Energy < energy);
    }

    [Fact]
    public void WaitModeNeverMissesAndHoldsTheClock()
    {
        var (s, fake, _) = Create(new GameOptions { Wait = true });
        FinishCountdown(s, fake);
        fake.Seconds = 10;
        s.Update(0.016);
        Assert.Equal(0, s.Score.Miss);
        Assert.True(s.Clock.Position < 1.0);
        Assert.True(s.WaitingForPlayer);
    }

    [Fact]
    public void RestartResetsEverything()
    {
        var (s, fake, _) = Create();
        FinishCountdown(s, fake);
        fake.Seconds = GameplaySession.LeadInSeconds;
        s.Update(0.001);
        s.NoteOn(60, 100, FakeClock.Ticks(fake.Seconds));
        s.Restart();
        Assert.Equal(0, s.Score.Perfect);
        Assert.Equal(SessionPhase.Countdown, s.Phase);
        Assert.All(s.Notes, n => Assert.False(n.IsJudged));
    }

    [Fact]
    public void DemoModePlaysAllNotesThroughTheAudioEngine()
    {
        var opts = new GameOptions { Wait = false };
        opts.Mods.Add("demo");
        var (s, fake, audio) = Create(opts);
        FinishCountdown(s, fake);
        for (double t = 0; t <= 3; t += 0.05)
        {
            fake.Seconds = GameplaySession.LeadInSeconds + t;
            s.Update(0.05);
        }
        Assert.Equal(4, audio.NoteOns);
    }

    [Fact]
    public void PausingFreezesTheClock()
    {
        var (s, fake, _) = Create();
        FinishCountdown(s, fake);
        fake.Seconds = 1;
        s.Pause();
        double p = s.Clock.Position;
        fake.Seconds = 5;
        Assert.Equal(p, s.Clock.Position, 6);
        s.Resume();
        Assert.Equal(SessionPhase.Playing, s.Phase);
    }
}

public class GameplayAllocationTests
{
    [Fact]
    public void FrameUpdateAndJudgementAllocateNothing()
    {
        var lib = Noctave.Engine.Songs.SongLibrary.Load();
        var song = lib.Songs.OrderByDescending(s => s.Notes).First();
        var fake = new FakeClock();
        var session = new GameplaySession(song, lib.GetChart(song), new PianoLayout(21, 108), new GameOptions(), new SongClock(fake), new RecordingAudio());
        session.Update(GameplaySession.CountdownSeconds + 0.01);
        for (int i = 0; i < 200; i++) { fake.Seconds += 1.0 / 240; session.Update(1.0 / 240); }   // warm up (JIT)

        long before = GC.GetAllocatedBytesForCurrentThread();
        for (int i = 0; i < 2000; i++)
        {
            fake.Seconds += 1.0 / 240;
            session.Update(1.0 / 240);
            session.NoteOn(60 + i % 12, 90, FakeClock.Ticks(fake.Seconds));
            session.NoteOff(60 + i % 12);
        }
        long allocated = GC.GetAllocatedBytesForCurrentThread() - before;
        Assert.True(allocated < 2048, $"gameplay loop allocated {allocated} bytes over 2000 frames");
    }
}
