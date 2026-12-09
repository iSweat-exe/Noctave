namespace Noctave.Engine.Gameplay;

public enum Judgement : byte
{
    None = 0,
    Perfect,
    Good,
    Miss,
}

/// <summary>Timing windows in milliseconds. Same scale as the timing bar of the design (±150 ms).</summary>
public readonly record struct JudgementWindows(double PerfectMs, double GoodMs)
{
    public static readonly JudgementWindows Standard = new(45, 150);
    public static readonly JudgementWindows Strict = new(30, 90);

    public Judgement Classify(double absErrorMs) =>
        absErrorMs <= PerfectMs ? Judgement.Perfect : absErrorMs <= GoodMs ? Judgement.Good : Judgement.Miss;

    public static double Points(Judgement j) => j switch
    {
        Judgement.Perfect => 1.0,
        Judgement.Good => 0.6,
        _ => 0.0,
    };
}

/// <summary>Emitted whenever a note is judged or a wrong key is pressed.</summary>
public readonly record struct JudgeEvent(Judgement Judgement, double ErrorMs, int Midi, double SongTime, bool WrongKey);
