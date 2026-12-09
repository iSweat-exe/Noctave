using Microsoft.Xna.Framework;
using Noctave.UI.Themes;

namespace Noctave.UI.Components;

public enum ButtonContent
{
    /// <summary>Icon above the label (home tiles).</summary>
    Vertical,
    /// <summary>Icon left of the label.</summary>
    Horizontal,
}

/// <summary>Visual recipe of a button. Presets reproduce the design's tile, pill, compact and top-bar buttons.</summary>
public sealed class ButtonStyle
{
    public Color Fill { get; set; } = Colors.Tile;
    public Color Band { get; set; } = Colors.TileShadow;
    public float BandHeight { get; set; } = 10;
    public Color Ink { get; set; } = Colors.Ink;
    /// <summary>Icon colour when it differs from the label's.</summary>
    public Color? IconInk { get; set; }
    public float Radius { get; set; }
    public float SkewDegrees { get; set; }
    public Color Border { get; set; } = Color.Transparent;
    public float BorderWidth { get; set; }
    public float LabelSize { get; set; } = 28;
    public float SubSize { get; set; } = 16;
    public float IconSize { get; set; } = 60;
    public float Gap { get; set; } = 8;
    public ButtonContent Content { get; set; } = ButtonContent.Vertical;
    public bool FlatHover { get; set; }

    /// <summary>Menu tile: skewX(-14deg), 10 px inset band.</summary>
    public static ButtonStyle Tile(Color fill, Color band, Color ink) => new()
    {
        Fill = fill, Band = band, Ink = ink, SkewDegrees = -14, BandHeight = 10, LabelSize = 28, SubSize = 16, IconSize = 60,
    };

    /// <summary>Rounded call-to-action (e.g. "Personnaliser mon skin").</summary>
    public static ButtonStyle Pill(Color fill, Color band, Color ink) => new()
    {
        Fill = fill, Band = band, Ink = ink, Radius = 18, BandHeight = 6, LabelSize = 20, IconSize = 28, Gap = 12, Content = ButtonContent.Horizontal,
    };

    /// <summary>Full-width setting action (height 52, radius 14, 4 px band).</summary>
    public static ButtonStyle Action(Color fill, Color band, Color ink) => new()
    {
        Fill = fill, Band = band, Ink = ink, Radius = 14, BandHeight = 4, LabelSize = 15, IconSize = 20, Gap = 10, Content = ButtonContent.Horizontal,
    };

    /// <summary>Bottom-bar skewX(-10deg) button.</summary>
    public static ButtonStyle Skewed(Color fill, Color band, Color ink) => new()
    {
        Fill = fill, Band = band, Ink = ink, Radius = 14, SkewDegrees = -10, BandHeight = 7, LabelSize = 18, IconSize = 26, Gap = 24, Content = ButtonContent.Horizontal,
    };

    /// <summary>Transparent top-bar icon button.</summary>
    public static ButtonStyle Flat() => new()
    {
        Fill = Color.Transparent, Band = Color.Transparent, BandHeight = 0, FlatHover = true, IconSize = 26, LabelSize = 15,
    };
}
