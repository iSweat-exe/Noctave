using System.Text;

namespace Noctave.Engine.Music;

public enum NoteNotation
{
    French,   // Do Ré Mi
    English,  // C D E
}

/// <summary>MIDI number / note name conversions (scientific notation: C4 = 60 = middle C).</summary>
public static class NoteNames
{
    private static readonly string[] Sharp = { "C", "C#", "D", "D#", "E", "F", "F#", "G", "G#", "A", "A#", "B" };
    private static readonly string[] French = { "Do", "Do♯", "Ré", "Ré♯", "Mi", "Fa", "Fa♯", "Sol", "Sol♯", "La", "La♯", "Si" };
    private static readonly string[] English = { "C", "C♯", "D", "D♯", "E", "F", "F♯", "G", "G♯", "A", "A♯", "B" };
    private static readonly bool[] BlackPc = { false, true, false, true, false, false, true, false, true, false, true, false };

    public const int MiddleC = 60;

    public static bool IsBlack(int midi) => BlackPc[PitchClass(midi)];

    public static int PitchClass(int midi) => ((midi % 12) + 12) % 12;

    public static int Octave(int midi) => (int)Math.Floor(midi / 12.0) - 1;

    /// <summary>"C#4" style identifier.</summary>
    public static string Id(int midi) => Sharp[PitchClass(midi)] + Octave(midi);

    /// <summary>Short label without octave, in the requested notation (e.g. "Do", "Ré♯").</summary>
    public static string Label(int midi, NoteNotation notation) =>
        (notation == NoteNotation.French ? French : English)[PitchClass(midi)];

    /// <summary>Label with octave, used by the calibration screen ("La0", "Do8").</summary>
    public static string LabelWithOctave(int midi, NoteNotation notation) => Label(midi, notation) + Octave(midi);

    /// <summary>Parses "C4", "F#3", "Bb2", "Do4" style identifiers. Returns -1 on failure.</summary>
    public static int Parse(string id)
    {
        if (string.IsNullOrWhiteSpace(id)) return -1;
        int i = 0;
        int pc;
        switch (char.ToUpperInvariant(id[i++]))
        {
            case 'C': pc = 0; break;
            case 'D': pc = 2; break;
            case 'E': pc = 4; break;
            case 'F': pc = 5; break;
            case 'G': pc = 7; break;
            case 'A': pc = 9; break;
            case 'B': pc = 11; break;
            default: return -1;
        }
        while (i < id.Length && (id[i] == '#' || id[i] == 'b' || id[i] == '♯' || id[i] == '♭'))
        {
            pc += (id[i] == '#' || id[i] == '♯') ? 1 : -1;
            i++;
        }
        if (!int.TryParse(id.AsSpan(i), out int oct)) return -1;
        return (oct + 1) * 12 + pc;
    }

    public static string FormatList(IEnumerable<int> midis, NoteNotation notation)
    {
        var sb = new StringBuilder();
        foreach (int m in midis)
        {
            if (sb.Length > 0) sb.Append(' ');
            sb.Append(Label(m, notation));
        }
        return sb.ToString();
    }
}
