using Microsoft.Xna.Framework;
using Noctave.Framework.Graphics;
using Noctave.UI.Animation;
using Noctave.UI.Layout;
using Noctave.UI.Themes;

namespace Noctave.UI.Components;

/// <summary>Green outlined switch (60×26 track, 14 px knob), like the "Heure au format 24 h" setting.</summary>
public class Toggle : UIElement
{
    private readonly UIAnimation _t = new();
    private bool _init;

    public bool Value { get; set; }
    public Action<bool>? Changed { get; set; }
    public override bool Interactive => true;

    public Toggle() => Bounds = new RectF(0, 0, 60, 44);

    public override void Update(UIContext ctx)
    {
        if (!_init) { _t.Snap(Value ? 1 : 0); _init = true; }
        _t.AnimateTo(Value ? 1 : 0, 0.14f, EasingKind.EaseOutCubic);
        _t.Update(ctx.Dt);
    }

    public override void OnClick(UIContext ctx)
    {
        Value = !Value;
        Changed?.Invoke(Value);
    }

    public override void Draw(Renderer2D r, UIContext ctx)
    {
        float t = _t.Value;
        var track = new RectF(Rect.X, Rect.CenterY - 13, 60, 26);
        var bg = ColorUtilLerp(Color.Transparent, Colors.Green, t);
        r.RoundRect(track, 13, bg, Colors.Green, 3);
        var knob = ColorUtilLerp(Colors.Green, Color.White, t);
        r.Circle(Rect.X + 15 + 25 * t, Rect.CenterY, 7, knob);
        if (ctx.IsHot(this)) r.Ring(Rect.X + 30, Rect.CenterY, 29, 2, Colors.Alpha(Color.White, 0.18f));
    }

    private static Color ColorUtilLerp(Color a, Color b, float t) => Color.Lerp(a, b, t);
}
