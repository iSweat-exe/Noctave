using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using Noctave.Framework.Graphics;
using Noctave.UI.Layout;

namespace Noctave.UI.Navigation;

/// <summary>
/// Root of a screen's element tree plus an overlay layer (dropdown popups, settings panel, dialogs).
/// Routes pointer, wheel, keyboard and text input to the right element.
/// </summary>
public sealed class UIRoot
{
    private float _hoverTime;
    private UIElement? _lastHot;

    public UIContainer Content { get; } = new() { Bounds = new RectF(0, 0, Renderer2D.DesignWidth, Renderer2D.DesignHeight) };
    public UIContainer Overlay { get; } = new() { Bounds = new RectF(0, 0, Renderer2D.DesignWidth, Renderer2D.DesignHeight) };

    /// <summary>Called when the user presses the mouse on nothing interactive inside the overlay layer (dismiss popups).</summary>
    public Action? OutsideOverlayClick { get; set; }

    public UIRoot() => Content.OverlayHost = Overlay;

    public void Update(UIContext ctx)
    {
        var origin = Vector2.Zero;
        Content.ComputeRect(origin);
        Overlay.ComputeRect(origin);

        var input = ctx.Input;
        var mouse = input.Mouse;

        // Overlay first: popups sit above the content and may swallow input.
        UIElement? hit = Overlay.HitTest(mouse);
        bool overlayHit = hit is not null;
        hit ??= Content.HitTest(mouse);
        ctx.Hot = ctx.Active ?? hit;
        if (ctx.Active is not null && !ctx.Active.Enabled) ctx.Active = null;

        if (input.LeftPressed)
        {
            if (!overlayHit && Overlay.Children.Count > 0) OutsideOverlayClick?.Invoke();
            ctx.Active = hit;
            var focus = hit is { Focusable: true } ? hit : null;
            if (ctx.Focus != focus)
            {
                ctx.Focus?.OnFocusChanged(false);
                ctx.Focus = focus;
                ctx.Focus?.OnFocusChanged(true);
            }
            hit?.OnPointerDown(ctx);
        }
        else if (ctx.Active is not null && input.LeftDown)
        {
            ctx.Active.OnPointerDrag(ctx);
        }

        if (input.LeftReleased && ctx.Active is not null)
        {
            var active = ctx.Active;
            active.OnPointerUp(ctx);
            if (active.ContainsPoint(mouse) && active.Enabled) active.OnClick(ctx);
            ctx.Active = null;
        }

        if (input.Wheel != 0)
        {
            for (var e = hit; e is not null; e = e.Parent)
                if (e.OnWheel(ctx, input.Wheel / 120f)) break;
        }

        if (ctx.Focus is { } f)
        {
            if (input.HasTypedText) f.OnText(ctx, input.TypedText);
            Span<Keys> pressed = stackalloc Keys[8];
            int n = input.GetPressedKeys(pressed);
            for (int i = 0; i < n; i++) f.OnKeyDown(ctx, pressed[i]);
        }

        // Tooltip
        if (hit == _lastHot && hit is not null) _hoverTime += ctx.Dt; else _hoverTime = 0;
        _lastHot = hit;
        ctx.TooltipText = _hoverTime > 0.45f && !input.LeftDown ? hit?.Tooltip : null;

        Content.Update(ctx);
        Overlay.Update(ctx);
    }

    public void Draw(Renderer2D r, UIContext ctx)
    {
        Content.Draw(r, ctx);
        Overlay.Draw(r, ctx);
        if (ctx.TooltipText is { } tip) DrawTooltip(r, ctx, tip);
    }

    public void DrawTooltipOnly(Renderer2D r, UIContext ctx)
    {
        if (ctx.TooltipText is { } tip) DrawTooltip(r, ctx, tip);
    }

    private static void DrawTooltip(Renderer2D r, UIContext ctx, string text)
    {
        float w = r.MeasureText(text, 14, Noctave.Framework.Text.FontWeight.ExtraBold) + 24;
        var m = ctx.Mouse;
        float x = Math.Min(m.X + 14, Renderer2D.DesignWidth - w - 8), y = m.Y + 22;
        var box = new RectF(x, y, w, 32);
        r.RoundRect(box, 10, Themes.Colors.PanelDeep, Themes.Colors.Border, 2);
        r.Text(text, box, 14, Noctave.Framework.Text.FontWeight.ExtraBold, Themes.Colors.Ink, HAlign.Center, VAlign.Middle);
    }
}
