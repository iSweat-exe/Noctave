using Noctave.Engine.Music;

namespace Noctave.Engine.Songs;

/// <summary>Public-domain melodies shipped with the game, written as note strings.</summary>
public static class BuiltInCharts
{
    // "C4:1" = note C4 lasting 1 beat; "-:1" = rest.
    private static readonly Dictionary<string, (double bpm, string right, string? left)> Melodies = new()
    {
        ["Au clair de la lune|Traditionnel"] = (90,
            string.Join(' ', Rep(AuClairA, 2).Append(AuClairB).Append(AuClairA)),
            string.Join(' ', Rep(AuClairLA, 2).Append(AuClairLB).Append(AuClairLA))),
        ["Frère Jacques|Traditionnel"] = (100,
            "C4:1 D4:1 E4:1 C4:1 C4:1 D4:1 E4:1 C4:1 E4:1 F4:1 G4:2 E4:1 F4:1 G4:2 " +
            "G4:.5 A4:.5 G4:.5 F4:.5 E4:1 C4:1 G4:.5 A4:.5 G4:.5 F4:.5 E4:1 C4:1 C4:1 G3:1 C4:2 C4:1 G3:1 C4:2", null),
        ["Ah ! vous dirai-je, maman|Traditionnel"] = (96,
            "C4:1 C4:1 G4:1 G4:1 A4:1 A4:1 G4:2 F4:1 F4:1 E4:1 E4:1 D4:1 D4:1 C4:2 " +
            "G4:1 G4:1 F4:1 F4:1 E4:1 E4:1 D4:2 G4:1 G4:1 F4:1 F4:1 E4:1 E4:1 D4:2 " +
            "C4:1 C4:1 G4:1 G4:1 A4:1 A4:1 G4:2 F4:1 F4:1 E4:1 E4:1 D4:1 D4:1 C4:2", null),
        ["Ode à la joie|Beethoven"] = (108,
            "E4:1 E4:1 F4:1 G4:1 G4:1 F4:1 E4:1 D4:1 C4:1 C4:1 D4:1 E4:1 E4:1.5 D4:.5 D4:2 " +
            "E4:1 E4:1 F4:1 G4:1 G4:1 F4:1 E4:1 D4:1 C4:1 C4:1 D4:1 E4:1 D4:1.5 C4:.5 C4:2 " +
            "D4:1 D4:1 E4:1 C4:1 D4:1 E4:.5 F4:.5 E4:1 C4:1 D4:1 E4:.5 F4:.5 E4:1 D4:1 C4:1 D4:1 G3:2 " +
            "E4:1 E4:1 F4:1 G4:1 G4:1 F4:1 E4:1 D4:1 C4:1 C4:1 D4:1 E4:1 D4:1.5 C4:.5 C4:2", null),
    };

    private const string AuClairA = "C4:1 C4:1 C4:1 D4:1 E4:2 D4:2 C4:1 E4:1 D4:1 D4:1 C4:4";
    private const string AuClairB = "D4:1 D4:1 D4:1 D4:1 A3:2 A3:2 D4:1 C4:1 B3:1 A3:1 G3:4";
    private const string AuClairLA = "C3:4 C3:2 G2:2 G2:4 C3:4";
    private const string AuClairLB = "D3:4 A2:4 D3:2 D2:2 G2:4";

    private static IEnumerable<string> Rep(string s, int n) => Enumerable.Repeat(s, n);

    public static bool TryGet(SongInfo song, out Chart chart)
    {
        if (Melodies.TryGetValue(song.Id, out var m))
        {
            var notes = new List<ChartNote>();
            Parse(m.right, Hand.Right, notes);
            if (m.left is not null) Parse(m.left, Hand.Left, notes);
            else AddBass(notes);
            chart = new Chart(notes, m.bpm);
            return true;
        }
        chart = null!;
        return false;
    }

    private static void Parse(string text, Hand hand, List<ChartNote> output)
    {
        double at = 0;
        foreach (var token in text.Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            int colon = token.IndexOf(':');
            string name = token[..colon];
            double len = double.Parse(token[(colon + 1)..], System.Globalization.CultureInfo.InvariantCulture);
            if (name != "-") output.Add(new ChartNote(NoteNames.Parse(name), at, len, hand));
            at += len;
        }
    }

    /// <summary>Simple I–IV–V bass line: one root note per bar from the chord that fits the bar's melody best.</summary>
    private static void AddBass(List<ChartNote> notes)
    {
        int[][] triads = { new[] { 0, 4, 7 }, new[] { 5, 9, 0 }, new[] { 7, 11, 2 } };
        int[] roots = { 48, 41, 43 }; // C3, F2, G2
        double total = notes.Count == 0 ? 0 : notes.Max(n => n.StartBeat + n.LengthBeats);
        int bars = (int)Math.Ceiling(total / 4);
        var right = notes.ToArray();
        for (int b = 0; b < bars; b++)
        {
            int best = 0, bestScore = -1;
            for (int c = 0; c < 3; c++)
            {
                int score = 0;
                foreach (var n in right)
                    if (n.StartBeat >= b * 4 && n.StartBeat < b * 4 + 4 && triads[c].Contains(NoteNames.PitchClass(n.Midi))) score++;
                if (score > bestScore) { bestScore = score; best = c; }
            }
            notes.Add(new ChartNote(roots[best], b * 4, 4, Hand.Left));
        }
    }
}
