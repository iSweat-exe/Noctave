namespace Noctave.Engine.Songs;

public enum Hand : byte
{
    Left = 0,
    Right = 1,
}

/// <summary>One expected note. Times are in beats; seconds = beats * 60 / bpm.</summary>
public readonly record struct ChartNote(int Midi, double StartBeat, double LengthBeats, Hand Hand);

/// <summary>Note data of a song, sorted by start beat.</summary>
public sealed class Chart
{
    public ChartNote[] Notes { get; }
    public double Bpm { get; }
    public int BeatsPerBar { get; }

    /// <summary>True when the notes come from <see cref="ChartGenerator"/> instead of real sheet music.</summary>
    public bool IsGenerated { get; init; }

    public Chart(IEnumerable<ChartNote> notes, double bpm, int beatsPerBar = 4)
    {
        Notes = notes.OrderBy(n => n.StartBeat).ThenBy(n => n.Midi).ToArray();
        Bpm = bpm <= 0 ? 90 : bpm;
        BeatsPerBar = beatsPerBar <= 0 ? 4 : beatsPerBar;
    }

    public double SecondsPerBeat => 60.0 / Bpm;

    public double TotalBeats
    {
        get
        {
            double end = 0;
            foreach (var n in Notes) end = Math.Max(end, n.StartBeat + n.LengthBeats);
            return end;
        }
    }

    public int Bars => (int)Math.Ceiling(TotalBeats / BeatsPerBar);

    public double DurationSeconds => TotalBeats * SecondsPerBeat;

    public double ToSeconds(double beats) => beats * SecondsPerBeat;

    public (int lo, int hi) Range(Hand? hand = null)
    {
        int lo = int.MaxValue, hi = int.MinValue;
        foreach (var n in Notes)
        {
            if (hand is not null && n.Hand != hand) continue;
            lo = Math.Min(lo, n.Midi);
            hi = Math.Max(hi, n.Midi);
        }
        return lo > hi ? (60, 60) : (lo, hi);
    }

    /// <summary>Notes that start at exactly the same time: a chord.</summary>
    public int CountChords()
    {
        int chords = 0;
        for (int i = 0; i < Notes.Length;)
        {
            int j = i + 1;
            while (j < Notes.Length && Math.Abs(Notes[j].StartBeat - Notes[i].StartBeat) < 1e-6) j++;
            if (j - i > 1) chords++;
            i = j;
        }
        return chords;
    }
}
