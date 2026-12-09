using Noctave.Engine.Timing;

namespace Noctave.Tests;

public class TimingTests
{
    [Fact]
    public void ClockFollowsSourceAtSpeed()
    {
        var src = new FakeClock();
        var clock = new SongClock(src);
        clock.SetSpeed(0.5);
        clock.Start(10);
        src.Seconds = 4;
        Assert.Equal(12, clock.Position, 6);
    }

    [Fact]
    public void TimestampedPositionIgnoresFrameJitter()
    {
        var src = new FakeClock();
        var clock = new SongClock(src);
        clock.Start(0);
        src.Seconds = 2.0;                       // the frame sees 2.0 s...
        double at = clock.PositionAt(FakeClock.Ticks(1.9));   // ...but the key was pressed at 1.9 s
        Assert.Equal(1.9, at, 6);
    }

    [Fact]
    public void InputOffsetShiftsOnlyTimestampedInput()
    {
        var src = new FakeClock();
        var clock = new SongClock(src) { InputOffset = 0.05 };
        clock.Start(0);
        src.Seconds = 1;
        Assert.Equal(1.0, clock.Position, 6);
        Assert.Equal(1.05, clock.PositionAt(FakeClock.Ticks(1.0)), 6);
    }

    [Fact]
    public void HoldStopsTheClockAtTheLimit()
    {
        var src = new FakeClock();
        var clock = new SongClock(src);
        clock.Start(0);
        src.Seconds = 5;
        clock.Hold(2);
        Assert.True(clock.Position <= 2.0001);
    }
}
