using Noctave.Engine.Music;

namespace Noctave.Engine.Songs;

/// <summary>
/// Builds a deterministic practice chart from a catalogue entry (bpm, bars, note counts per hand, range)
/// for songs that do not ship with real sheet music yet. Same title → same chart.
/// </summary>
public static class ChartGenerator
{
    private static readonly int[] Major = { 0, 2, 4, 5, 7, 9, 11 };
    private static readonly int[] Minor = { 0, 2, 3, 5, 7, 8, 10 };

    public static Chart Generate(SongInfo song)
    {
        var rng = new Random(StableHash(song.Id));
        bool minor = song.Title.Contains("mineur", StringComparison.OrdinalIgnoreCase);
        int[] scale = minor ? Minor : Major;
        int tonic = minor ? 9 : 0; // A minor / C major: only white keys
        int bars = Math.Max(1, song.Bars);
        var notes = new List<ChartNote>();

        Fill(notes, rng, Hand.Right, song.RightHandNotes, bars, scale, tonic, centre: 72, octaves: Math.Max(1, song.Span - 2));
        Fill(notes, rng, Hand.Left, song.LeftHandNotes, bars, scale, tonic, centre: 48, octaves: 1);
        return new Chart(notes, song.Bpm) { IsGenerated = true };
    }

    private static void Fill(List<ChartNote> notes, Random rng, Hand hand, int count, int bars, int[] scale, int tonic, int centre, int octaves)
    {
        if (count <= 0) return;
        int slotsPerBar = 8;
        while (bars * slotsPerBar < count && slotsPerBar < 32) slotsPerBar *= 2;
        double slot = 4.0 / slotsPerBar;
        int total = bars * slotsPerBar;
        int degree = 0;
        int octave = 0;
        int placed = 0;
        // Spread `count` notes evenly over the available slots.
        for (int i = 0; i < total && placed < count; i++)
        {
            long target = (long)(i + 1) * count / total;
            if (target <= placed) continue;
            int step = rng.Next(-2, 3);
            degree += step;
            while (degree < 0) { degree += 7; octave--; }
            while (degree >= 7) { degree -= 7; octave++; }
            octave = Math.Clamp(octave, -octaves / 2, octaves / 2);
            int midi = centre - centre % 12 + tonic + scale[degree] + octave * 12;
            midi = Math.Clamp(midi, 24, 105);
            notes.Add(new ChartNote(midi, i * slot, slot * (hand == Hand.Left ? 2 : 0.95), hand));
            placed++;
        }
    }

    private static int StableHash(string s)
    {
        unchecked
        {
            int h = 17;
            foreach (char c in s) h = h * 31 + c;
            return h;
        }
    }
}
