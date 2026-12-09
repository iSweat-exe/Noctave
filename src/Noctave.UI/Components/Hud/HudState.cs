namespace Noctave.UI.Components;

/// <summary>Everything the skinnable HUD elements display. Filled by the game each frame, or with sample data by the skin editor.</summary>
public sealed class HudState
{
    public float Progress;
    public float Energy = 1;
    public string Title = "";
    public string Subtitle = "";
    public string Position = "";
    public int Score;
    public float Accuracy;
    public int Combo;
    public int Perfect, Good, Miss;
    public string JudgementText = "";
    public float JudgementAlpha;
    public Microsoft.Xna.Framework.Color JudgementColor = Microsoft.Xna.Framework.Color.White;
    /// <summary>Last hit offset in seconds (negative = early), for the timing bar.</summary>
    public float TimingOffset;
    public float TimingAlpha;
    public float PerfectWindow = 0.045f, GoodWindow = 0.15f;
    public List<string> ActiveModCodes { get; } = new();
    public List<(string name, int score, bool me)> Board { get; } = new();
    public float ComboPulse;

    public static HudState Sample()
    {
        var s = new HudState
        {
            Progress = 0.36f, Energy = 0.82f, Title = "Au clair de la lune", Subtitle = "Traditionnel · Débutant · ★ 1,2",
            Position = "Mesure 6 / 16 · 0:15 / 0:42", Score = 356250, Accuracy = 0.912f, Combo = 14, Perfect = 21, Good = 3, Miss = 1,
            JudgementText = "Parfait !", JudgementAlpha = 1, JudgementColor = Noctave.UI.Themes.Colors.GreenBright, TimingOffset = 0.012f, TimingAlpha = 1,
        };
        s.ActiveModCodes.AddRange(new[] { "AT", "NN" });
        s.Board.Add(("Léa", 412300, false));
        s.Board.Add(("Toi", 356250, true));
        s.Board.Add(("Max", 301120, false));
        s.Board.Add(("Noé", 255400, false));
        s.Board.Add(("Zoé", 198000, false));
        return s;
    }
}
