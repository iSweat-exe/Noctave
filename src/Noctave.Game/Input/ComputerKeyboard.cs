using Microsoft.Xna.Framework.Input;

namespace Noctave.Game.Input;

/// <summary>Plays the piano with the computer keyboard (AZERTY/QWERTY-agnostic physical layout): two rows, one octave and a half.</summary>
public static class ComputerKeyboard
{
    // Lower row = white keys, upper row = black keys, same geometry as a tracker-style layout.
    public static readonly (Keys key, int semitone)[] Map =
    {
        (Keys.A, 0), (Keys.W, 1), (Keys.S, 2), (Keys.E, 3), (Keys.D, 4), (Keys.F, 5), (Keys.T, 6), (Keys.G, 7),
        (Keys.Y, 8), (Keys.H, 9), (Keys.U, 10), (Keys.J, 11), (Keys.K, 12), (Keys.O, 13), (Keys.L, 14), (Keys.P, 15), (Keys.OemSemicolon, 16),
    };
}
