using Noctave.Engine.Songs;

namespace Noctave.Engine.Gameplay;

/// <summary>
/// Adapts a chart to the player's keyboard: first as written, then by moving each hand by whole octaves,
/// otherwise by dropping the left hand and fitting the right hand alone.
/// </summary>
public readonly record struct KeyboardFitResult(int RightShift, int LeftShift, bool LeftHandDropped, bool Fits)
{
    public bool Adapted => RightShift != 0 || LeftShift != 0 || LeftHandDropped;

    public string Describe() =>
        LeftHandDropped ? "Clavier trop court : main gauche masquée."
        : Adapted ? $"Octaves ajustées : main droite {Fmt(RightShift)}, main gauche {Fmt(LeftShift)}."
        : "";

    private static string Fmt(int semis) => semis == 0 ? "0" : (semis > 0 ? "+" : "−") + Math.Abs(semis / 12) + " oct.";
}

public static class KeyboardFit
{
    private static readonly int[] Shifts = { 0, 12, -12, 24, -24, 36, -36, 48, -48 };

    public static KeyboardFitResult Fit(ReadOnlySpan<ChartNote> notes, int lo, int hi)
    {
        bool hasR = false, hasL = false;
        int rLo = int.MaxValue, rHi = int.MinValue, lLo = int.MaxValue, lHi = int.MinValue;
        foreach (var n in notes)
        {
            if (n.Hand == Hand.Right) { hasR = true; rLo = Math.Min(rLo, n.Midi); rHi = Math.Max(rHi, n.Midi); }
            else { hasL = true; lLo = Math.Min(lLo, n.Midi); lHi = Math.Max(lHi, n.Midi); }
        }
        if (!hasR && !hasL) return new KeyboardFitResult(0, 0, false, true);

        bool Inside(int a, int b, int d) => a + d >= lo && b + d <= hi;

        if (hasR && hasL)
        {
            int bestCost = int.MaxValue, bestR = 0, bestL = 0;
            foreach (int r in Shifts)
                foreach (int l in Shifts)
                {
                    if (!Inside(rLo, rHi, r) || !Inside(lLo, lHi, l) || lHi + l >= rLo + r) continue;
                    int cost = Math.Abs(r) + Math.Abs(l);
                    if (cost < bestCost) { bestCost = cost; bestR = r; bestL = l; }
                }
            if (bestCost != int.MaxValue) return new KeyboardFitResult(bestR, bestL, false, true);
        }

        if (hasR)
        {
            foreach (int r in Shifts)
                if (Inside(rLo, rHi, r)) return new KeyboardFitResult(r, 0, hasL, true);
            return new KeyboardFitResult(0, 0, hasL, false);
        }
        foreach (int l in Shifts)
            if (Inside(lLo, lHi, l)) return new KeyboardFitResult(0, l, false, true);
        return new KeyboardFitResult(0, 0, false, false);
    }
}
