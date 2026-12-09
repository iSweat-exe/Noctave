using Noctave.Engine.Gameplay;

namespace Noctave.Tests;

public class JudgementAndScoreTests
{
    [Theory]
    [InlineData(0, Judgement.Perfect)]
    [InlineData(45, Judgement.Perfect)]
    [InlineData(46, Judgement.Good)]
    [InlineData(150, Judgement.Good)]
    [InlineData(151, Judgement.Miss)]
    public void StandardWindows(double ms, Judgement expected) =>
        Assert.Equal(expected, JudgementWindows.Standard.Classify(ms));

    [Fact]
    public void StrictWindowsAreTighter()
    {
        Assert.Equal(Judgement.Good, JudgementWindows.Strict.Classify(40));
        Assert.Equal(Judgement.Miss, JudgementWindows.Strict.Classify(100));
    }

    [Fact]
    public void AllPerfectReachesMaxScore()
    {
        var s = new ScoreState { TotalNotes = 10 };
        for (int i = 0; i < 10; i++) s.Register(Judgement.Perfect, false);
        Assert.Equal(ScoreState.MaxScore, s.Score);
        Assert.Equal(100, s.Accuracy, 3);
        Assert.Equal("S", s.Grade());
        Assert.Equal(10, s.MaxCombo);
    }

    [Fact]
    public void MissBreaksComboAndDrainsEnergy()
    {
        var s = new ScoreState { TotalNotes = 4 };
        s.Register(Judgement.Perfect, false);
        s.Register(Judgement.Perfect, false);
        double energy = s.Energy;
        s.Register(Judgement.Miss, false);
        Assert.Equal(0, s.Combo);
        Assert.Equal(2, s.MaxCombo);
        Assert.True(s.Energy < energy);
    }

    [Fact]
    public void NoFailKeepsAtLeastOneEnergy()
    {
        var s = new ScoreState { TotalNotes = 20 };
        for (int i = 0; i < 20; i++) s.Register(Judgement.Miss, true);
        Assert.False(s.IsEmpty);
    }

    [Fact]
    public void MultiplierScalesScore()
    {
        var s = new ScoreState { TotalNotes = 2, Multiplier = 0.5 };
        s.Register(Judgement.Perfect, false);
        s.Register(Judgement.Perfect, false);
        Assert.Equal(500_000, s.Score);
    }
}
