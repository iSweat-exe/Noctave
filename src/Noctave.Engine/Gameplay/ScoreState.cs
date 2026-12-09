namespace Noctave.Engine.Gameplay;

/// <summary>Score, combo, accuracy and energy. Allocation-free.</summary>
public sealed class ScoreState
{
    public const int MaxScore = 1_000_000;

    public int Perfect { get; private set; }
    public int Good { get; private set; }
    public int Miss { get; private set; }
    public int Combo { get; private set; }
    public int MaxCombo { get; private set; }
    public double Energy { get; private set; } = 82;
    public double Multiplier { get; set; } = 1;
    public int TotalNotes { get; set; }

    private double _points;

    public int Judged => Perfect + Good + Miss;

    public int Score => TotalNotes == 0 ? 0 : (int)Math.Round(MaxScore * _points / TotalNotes * Multiplier);

    /// <summary>Accuracy in percent over the notes judged so far (100 % at the start).</summary>
    public double Accuracy => Judged == 0 ? 100 : _points / Judged * 100;

    public bool IsEmpty => Energy <= 0;

    public void Register(Judgement j, bool noFail)
    {
        switch (j)
        {
            case Judgement.Perfect:
                Perfect++; Combo++; Energy += 3; _points += 1;
                break;
            case Judgement.Good:
                Good++; Combo++; Energy += 1; _points += 0.6;
                break;
            case Judgement.Miss:
                Miss++; Combo = 0; Energy -= 18;
                break;
            default:
                return;
        }
        MaxCombo = Math.Max(MaxCombo, Combo);
        Energy = Math.Clamp(Energy, noFail ? 1 : 0, 100);
    }

    public void WrongKey(bool noFail)
    {
        Energy = Math.Clamp(Energy - 4, noFail ? 1 : 0, 100);
    }

    public void Reset()
    {
        Perfect = Good = Miss = Combo = MaxCombo = 0;
        Energy = 82;
        _points = 0;
    }

    public string Grade()
    {
        double a = Accuracy;
        return a >= 97 ? "S" : a >= 90 ? "A" : a >= 80 ? "B" : a >= 70 ? "C" : "D";
    }
}
