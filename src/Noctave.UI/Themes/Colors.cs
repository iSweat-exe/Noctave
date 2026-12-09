using Microsoft.Xna.Framework;
using Noctave.Framework.Graphics;

namespace Noctave.UI.Themes;

/// <summary>Colour tokens of the Noctave design (dark Pop-3D look on top of the Duolingo-style palette).</summary>
public static class Colors
{
    private static Color H(string hex) => ColorUtil.Hex(hex);

    // Palette (design system tokens)
    public static readonly Color Green = H("#58cc02");
    public static readonly Color GreenShadow = H("#58a700");
    public static readonly Color GreenBright = H("#89e219");
    public static readonly Color OnGreenBright = H("#173303");
    public static readonly Color Blue = H("#1cb0f6");
    public static readonly Color BlueShadow = H("#1899d6");
    public static readonly Color BlueInk = H("#06293b");
    public static readonly Color BlueLight = H("#74d4ff");
    public static readonly Color Red = H("#ff4b4b");
    public static readonly Color RedShadow = H("#ea2b2b");
    public static readonly Color RedSoft = H("#ff6b6b");
    public static readonly Color Yellow = H("#ffc800");
    public static readonly Color YellowShadow = H("#f6c100");
    public static readonly Color YellowInk = H("#3d2f00");
    public static readonly Color Orange = H("#ff9600");
    public static readonly Color OrangeShadow = H("#cd7900");
    public static readonly Color Purple = H("#ce82ff");
    public static readonly Color PurpleShadow = H("#a568cc");
    public static readonly Color PurpleInk = H("#2a0a45");

    // Surfaces (dark theme)
    public static readonly Color Background = H("#26323d");
    public static readonly Color TopBar = H("#141b22");
    public static readonly Color PanelDeep = H("#11171d");
    public static readonly Color Panel = H("#1b242d");
    public static readonly Color PanelRaised = H("#26323d");
    public static readonly Color Border = H("#46515b");
    public static readonly Color Tile = H("#56636f");
    public static readonly Color TileShadow = H("#46515b");
    public static readonly Color ModeOff = H("#3c4a57");
    public static readonly Color Track = H("#0b1015");

    // Text
    public static readonly Color Ink = Color.White;
    public static readonly Color InkMuted = H("#c3ced8");
    public static readonly Color InkDim = H("#afc0cb");

    // Piano / game
    public static readonly Color PianoBed = H("#3c4650");
    public static readonly Color PianoKey = Color.White;
    public static readonly Color PianoKeyPressed = H("#b5ddfb");
    public static readonly Color PianoKeyLabel = H("#2f3a44");
    public static readonly Color NoteLeft = H("#1c7ed6");
    public static readonly Color NoteLeftSharp = H("#1864ab");
    public static readonly Color NoteRightSharp = H("#5c9e0a");
    public static readonly Color Lane = H("#dff3fe");
    public static readonly Color LaneAlt = H("#eef9ff");
    public static readonly Color GameBackground = H("#1b242d");
    public static readonly Color GameLane = H("#222d37");
    public static readonly Color GameOctaveLine = H("#2e3b46");
    public static readonly Color HudLine = H("#37464f");
    public static readonly Color HudDeep = H("#0d1217");
    public static readonly Color HudPanel = new(20, 27, 34, 220);

    public static Color Alpha(this Color c, float a) => new((byte)c.R, (byte)c.G, (byte)c.B, (byte)Math.Clamp(a * 255f, 0, 255));
}
