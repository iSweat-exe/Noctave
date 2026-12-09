namespace Noctave.Engine.Music;

/// <summary>Result of the first-launch calibration: the playable range of the user's piano.</summary>
public sealed record PianoCalibration(int Lo, int Hi)
{
    public const int MinKeys = 25;

    public int Size => Hi - Lo + 1;

    public static PianoCalibration Default => new(21, 108);

    /// <summary>The layout range: extended so that it starts and ends on white keys.</summary>
    public PianoLayout CreateLayout() => new(Lo, Hi);

    public string Describe(NoteNotation n) =>
        $"{NoteNames.LabelWithOctave(Lo, n)} à {NoteNames.LabelWithOctave(Hi, n)}";
}

/// <summary>
/// Two-notes calibration state machine: highest key first, then lowest key.
/// Mirrors the "Réglons ton piano" screen.
/// </summary>
public sealed class CalibrationSession
{
    public int? High { get; private set; }
    public int? Low { get; private set; }
    public string Error { get; private set; } = "";

    public enum Step { High, Low, Done }

    public Step Current => High is null ? Step.High : Low is null ? Step.Low : Step.Done;

    public PianoCalibration? Result => Current == Step.Done ? new PianoCalibration(Low!.Value, High!.Value) : null;

    public void Press(int midi)
    {
        if (midi < 21 || midi > 108) return;
        switch (Current)
        {
            case Step.High:
                High = midi;
                Error = "";
                break;
            case Step.Low:
                if (midi >= High!.Value)
                    Error = "Cette touche n’est pas à gauche de la première. Réessaie.";
                else if (High.Value - midi + 1 < PianoCalibration.MinKeys)
                    Error = "Noctave a besoin d’au moins 25 touches. Réessaie.";
                else
                {
                    Low = midi;
                    Error = "";
                }
                break;
        }
    }

    public void Reset()
    {
        High = null;
        Low = null;
        Error = "";
    }
}
