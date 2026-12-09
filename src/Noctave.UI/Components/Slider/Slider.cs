using Microsoft.Xna.Framework;
using Noctave.Framework.Graphics;
using Noctave.Framework.Text;
using Noctave.UI.Layout;
using Noctave.UI.Themes;

namespace Noctave.UI.Components;

/// <summary>Horizontal slider with a pill track and round thumb. Optional multi-colour track (difficulty filter).</summary>
public class Slider : UIElement
{
    public float Min { get; set; }
    public float Max { get; set; } = 100;
    public float Step { get; set; } = 1;
    public float Value { get; set; }
    public Action<float>? Changed { get; set; }
    public Color Fill { get; set; } = Colors.Blue;
    public Color[]? TrackGradient { get; set; }
    public float TrackHeight { get; set; } = 14;
    public bool ShowFill { get; set; } = true;

    public override bool Interactive => true;

    public override void OnPointerDown(UIContext ctx) => Drag(ctx);
    public override void OnPointerDrag(UIContext ctx) => Drag(ctx);

    private void Drag(UIContext ctx)
    {
        float t = Math.Clamp((ctx.Mouse.X - Rect.X - 12) / MathF.Max(1, Rect.W - 24), 0, 1);
        float v = Min + t * (Max - Min);
        if (Step > 0) v = MathF.Round(v / Step) * Step;
        v = Math.Clamp(v, Min, Max);
        if (MathF.Abs(v - Value) > 1e-4f)
        {
            Value = v;
            Changed?.Invoke(v);
        }
    }

    public override void Draw(Renderer2D r, UIContext ctx)
    {
        float cy = Rect.CenterY;
        var track = new RectF(Rect.X, cy - TrackHeight / 2, Rect.W, TrackHeight);
        float t = Max > Min ? (Value - Min) / (Max - Min) : 0;
        float tx = Rect.X + 12 + t * (Rect.W - 24);

        if (TrackGradient is { Length: > 1 } g)
        {
            const int segments = 40;
            r.PushClip(track);
            float segW = track.W / segments;
            for (int i = 0; i < segments; i++)
            {
                float f = i / (float)(segments - 1) * (g.Length - 1);
                int a = Math.Min((int)f, g.Length - 2);
                var col = Color.Lerp(g[a], g[a + 1], f - a);
                r.Rect(new RectF(track.X + i * segW, track.Y, segW + 1, track.H), col);
            }
            r.PopClip();
            // Rounded ends: overdraw the corners with an outline ring in the panel colour.
            r.RoundRect(track.Inflate(3), track.H / 2 + 3, Color.Transparent, Colors.TopBar, 3);
        }
        else
        {
            r.RoundRect(track, track.H / 2, Colors.Track, Colors.Border, 2);
            if (ShowFill && t > 0)
                r.RoundRect(new RectF(track.X, track.Y, MathF.Max(track.H, tx - track.X), track.H), track.H / 2, Fill);
        }

        bool hot = ctx.IsHot(this) || ctx.Active == this;
        r.Circle(tx, cy, hot ? 14 : 12, Color.White);
        r.Ring(tx, cy, hot ? 14 : 12, 3, Fill);
    }
}
