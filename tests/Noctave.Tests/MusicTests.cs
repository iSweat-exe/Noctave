using Noctave.Engine.Gameplay;
using Noctave.Engine.Music;
using Noctave.Engine.Songs;

namespace Noctave.Tests;

public class MusicTests
{
    [Fact]
    public void Standard88KeyLayout()
    {
        var l = new PianoLayout(21, 108);
        Assert.Equal(52, l.WhiteCount);
        Assert.Equal(88, l.Keys.Length);
        Assert.False(l.Get(60).IsBlack);
        Assert.True(l.Get(61).IsBlack);
    }

    [Fact]
    public void HitTestPrefersBlackKeysInTheUpperPart()
    {
        var l = new PianoLayout(48, 72);
        var (x, w) = l.Normalized(61);
        Assert.Equal(61, l.HitTest(x + w / 2, 0.2f));
        Assert.Equal(60, l.HitTest(x + w / 2, 0.9f) is var m && m is 60 or 62 ? 60 : m);
        Assert.Equal(-1, l.HitTest(1.2f, 0.5f));
    }

    [Theory]
    [InlineData(60, "Do")]
    [InlineData(61, "Do♯")]
    [InlineData(69, "La")]
    public void FrenchNoteNames(int midi, string expected) =>
        Assert.Equal(expected, NoteNames.Label(midi, NoteNotation.French));

    [Fact]
    public void CalibrationNeedsHighThenLowAndEnoughKeys()
    {
        var c = new CalibrationSession();
        c.Press(108);
        Assert.Equal(CalibrationSession.Step.Low, c.Current);
        c.Press(100);                       // only 9 keys
        Assert.NotEmpty(c.Error);
        Assert.Null(c.Result);
        c.Press(21);
        Assert.Equal(new PianoCalibration(21, 108), c.Result);
        Assert.Equal(88, c.Result!.Size);
    }

    [Fact]
    public void CalibrationRejectsALowKeyAboveTheHighKey()
    {
        var c = new CalibrationSession();
        c.Press(72);
        c.Press(80);
        Assert.NotEmpty(c.Error);
        Assert.Equal(CalibrationSession.Step.Low, c.Current);
    }

    [Fact]
    public void KeyboardFitTransposesIntoSmallKeyboards()
    {
        var notes = new[] { new ChartNote(36, 0, 1, Hand.Left), new ChartNote(84, 1, 1, Hand.Right) };
        var fit = KeyboardFit.Fit(notes, 48, 84);       // 37-key keyboard
        Assert.True(fit.Fits);
        Assert.True(fit.Adapted);
        Assert.InRange(36 + fit.LeftShift, 48, 84);
        Assert.InRange(84 + fit.RightShift, 48, 84);
    }

    [Fact]
    public void KeyboardFitDoesNothingWhenEverythingFits()
    {
        var fit = KeyboardFit.Fit(Charts.FourNotes().Notes, 21, 108);
        Assert.False(fit.Adapted);
    }

    [Fact]
    public void ModConflictsSwitchOtherModesOff()
    {
        var o = new GameOptions { Wait = true };
        o.Flip("sudden");
        Assert.True(o.IsOn("sudden"));
        Assert.False(o.IsOn("wait"));
        o.Flip("nofail");
        Assert.True(o.IsOn("nofail"));
        Assert.False(o.IsOn("sudden"));
    }

    [Fact]
    public void SlowCyclesThroughSpeedsAndMakesTheScoreUnranked()
    {
        var o = new GameOptions();
        o.Flip("slow"); Assert.Equal(75, o.SpeedPercent);
        o.Flip("slow"); Assert.Equal(50, o.SpeedPercent);
        o.Flip("slow"); Assert.Equal(100, o.SpeedPercent);
        o.Flip("slow");
        Assert.False(o.IsRanked);
        Assert.True(o.ScoreMultiplier() < 1);
    }

    [Fact]
    public void EveryModHasUniqueIdAndCode()
    {
        Assert.Equal(ModCatalog.All.Length, ModCatalog.All.Select(m => m.Id).Distinct().Count());
        Assert.Equal(ModCatalog.All.Length, ModCatalog.All.Select(m => m.Code).Distinct().Count());
        Assert.Equal(23, ModCatalog.All.Length);
    }
}
