using Microsoft.Xna.Framework;
using Noctave.Framework.Graphics;
using Noctave.UI.Layout;
using Noctave.UI.Themes;

namespace Noctave.UI.Components;

public class ProgressBar : UIElement
{
    public float Value { get; set; }          // 0..1
    public Color Track { get; set; } = Colors.Track;
    public Color Fill { get; set; } = Colors.GreenBright;
    public Color TrackBorder { get; set; } = Color.Transparent;
    public float TrackBorderWidth { get; set; }
    public bool Rounded { get; set; } = true;

    public override void Draw(Renderer2D r, UIContext ctx)
    {
        float rad = Rounded ? Rect.H / 2 : 0;
        r.RoundRect(Rect, rad, Track, TrackBorder, TrackBorderWidth);
        float w = Rect.W * Math.Clamp(Value, 0, 1);
        if (w > 0.5f) r.RoundRect(new RectF(Rect.X, Rect.Y, MathF.Max(w, Rect.H), Rect.H), rad, Fill);
    }
}
