using Microsoft.Xna.Framework;
using Noctave.Framework.Graphics;
using Noctave.UI.Layout;
using Noctave.UI.Themes;

namespace Noctave.UI.Components;

/// <summary>Vertical scroll container with smooth wheel scrolling and a thin scrollbar.</summary>
public class ScrollView : UIContainer
{
    private float _target;
    private float _current;

    public float ContentHeight { get; set; }
    public float WheelStep { get; set; } = 90;
    public float Scroll => _current;

    public ScrollView()
    {
        ClipChildren = true;
        BlocksInput = true;
    }

    public float MaxScroll => MathF.Max(0, ContentHeight - Bounds.H);

    public void ScrollTo(float y, bool instant = false)
    {
        _target = Math.Clamp(y, 0, MaxScroll);
        if (instant) _current = _target;
    }

    public override bool OnWheel(UIContext ctx, float delta)
    {
        if (MaxScroll <= 0) return false;
        _target = Math.Clamp(_target - delta * WheelStep, 0, MaxScroll);
        return true;
    }

    public override void Update(UIContext ctx)
    {
        _target = Math.Clamp(_target, 0, MaxScroll);
        float k = 1 - MathF.Exp(-ctx.Dt * 18f);
        _current += (_target - _current) * k;
        if (MathF.Abs(_target - _current) < 0.2f) _current = _target;
        ScrollOffset = new Vector2(0, MathF.Round(_current));
        base.Update(ctx);
    }

    public override void Draw(Renderer2D r, UIContext ctx)
    {
        base.Draw(r, ctx);
        if (MaxScroll <= 0) return;
        float trackH = Rect.H - 8;
        float thumbH = MathF.Max(40, trackH * Rect.H / ContentHeight);
        float y = Rect.Y + 4 + (trackH - thumbH) * (_current / MaxScroll);
        r.RoundRect(new RectF(Rect.Right - 8, y, 5, thumbH), 3, Colors.Tile);
    }
}
