using Noctave.Framework.Graphics;

namespace Noctave.UI.Layout;

/// <summary>Helpers to build absolute layouts from the design's coordinates.</summary>
public static class UILayout
{
    /// <summary>Centres a box of the given size inside another rectangle.</summary>
    public static RectF Center(RectF outer, float w, float h) =>
        new(outer.X + (outer.W - w) * 0.5f, outer.Y + (outer.H - h) * 0.5f, w, h);

    /// <summary>Lays out <paramref name="widths"/> side by side with a gap, centred horizontally at y.</summary>
    public static RectF[] CenteredRow(float centerX, float y, float h, float gap, params float[] widths)
    {
        float total = widths.Sum() + gap * (widths.Length - 1);
        float x = centerX - total * 0.5f;
        var rects = new RectF[widths.Length];
        for (int i = 0; i < widths.Length; i++)
        {
            rects[i] = new RectF(x, y, widths[i], h);
            x += widths[i] + gap;
        }
        return rects;
    }
}
