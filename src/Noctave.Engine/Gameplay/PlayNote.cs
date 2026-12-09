using Noctave.Engine.Songs;

namespace Noctave.Engine.Gameplay;

/// <summary>Runtime state of one note of the song for the current play-through.</summary>
public sealed class PlayNote
{
    public int Midi;
    public double Start;      // chart seconds
    public double Length;     // chart seconds
    public Hand Hand;
    public bool Mine;         // played by the user (false: played by the app)
    public Judgement Result;
    public double ErrorMs;
    public bool Held;         // key currently held for this note
    public bool AutoOn;       // app-played note already triggered
    public bool AutoOff;
    public double End => Start + Length;
    public bool IsJudged => Result != Judgement.None;
}
