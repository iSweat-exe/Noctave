using Microsoft.Xna.Framework;

namespace Noctave.Framework.Graphics;

public static class ColorUtil
{
    /// <summary>"#rrggbb" / "#aarrggbb" (hex) to a MonoGame color.</summary>
    public static Color Hex(string hex)
    {
        string h = hex.TrimStart('#');
        uint v = Convert.ToUInt32(h, 16);
        return h.Length == 8 ? FromArgb(v) : FromArgb(0xFF000000 | v);
    }

    public static Color FromArgb(uint argb) =>
        new((byte)(argb >> 16), (byte)(argb >> 8), (byte)argb, (byte)(argb >> 24));

    public static Color Rgb(int rgb) => FromArgb(0xFF000000 | (uint)rgb);

    public static Color WithAlpha(this Color c, float alpha) =>
        new(c.R, c.G, c.B, (byte)Math.Clamp(c.A * alpha, 0, 255));

    /// <summary>Opacity multiplier (premultiplication is done in the shader / by the caller).</summary>
    public static Color Fade(this Color c, float opacity) => opacity >= 0.999f ? c : c.WithAlpha(opacity);

    public static Color Lerp(Color a, Color b, float t) => Color.Lerp(a, b, Math.Clamp(t, 0, 1));

    public static Color Black(float a) => new Color((byte)0, (byte)0, (byte)0, (byte)(Math.Clamp(a, 0, 1) * 255));
    public static Color White(float a) => new Color((byte)255, (byte)255, (byte)255, (byte)(Math.Clamp(a, 0, 1) * 255));
}
