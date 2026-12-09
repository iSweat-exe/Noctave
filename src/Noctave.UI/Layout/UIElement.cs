using Microsoft.Xna.Framework;
using Noctave.Framework.Graphics;

namespace Noctave.UI.Layout;

/// <summary>
/// Base class of every UI component. <see cref="Bounds"/> are local to the parent (like CSS absolute positioning);
/// <see cref="Rect"/> is the resulting absolute rectangle in virtual 1920×1080 space, recomputed every frame.
/// </summary>
public abstract class UIElement
{
    public RectF Bounds { get; set; }
    public RectF Rect { get; private set; }
    public bool Visible { get; set; } = true;
    public bool Enabled { get; set; } = true;
    public UIContainer? Parent { get; internal set; }
    public string? Name { get; set; }
    public string? Tooltip { get; set; }

    /// <summary>When true the element receives pointer events (buttons, sliders...). Labels and decor are transparent to the mouse.</summary>
    public virtual bool Interactive => false;
    public virtual bool Focusable => false;

    /// <summary>Position/size shortcuts.</summary>
    public float X { get => Bounds.X; set => Bounds = Bounds with { X = value }; }
    public float Y { get => Bounds.Y; set => Bounds = Bounds with { Y = value }; }
    public float W { get => Bounds.W; set => Bounds = Bounds with { W = value }; }
    public float H { get => Bounds.H; set => Bounds = Bounds with { H = value }; }

    /// <summary>Layout hints used by Row/Column containers. NaN = take the element's own size.</summary>
    public float Flex { get; set; }

    internal virtual void ComputeRect(Vector2 origin)
    {
        Rect = new RectF(origin.X + Bounds.X, origin.Y + Bounds.Y, Bounds.W, Bounds.H);
    }

    public virtual UIElement? HitTest(Vector2 p)
    {
        if (!Visible || !Enabled || !Interactive) return null;
        return ContainsPoint(p) ? this : null;
    }

    public virtual bool ContainsPoint(Vector2 p) => Rect.Contains(p);

    public virtual void Update(UIContext ctx) { }
    public abstract void Draw(Renderer2D r, UIContext ctx);

    // Pointer events (only delivered when Interactive)
    public virtual void OnPointerDown(UIContext ctx) { }
    public virtual void OnPointerDrag(UIContext ctx) { }
    public virtual void OnPointerUp(UIContext ctx) { }
    public virtual void OnClick(UIContext ctx) { }
    public virtual bool OnWheel(UIContext ctx, float delta) => false;
    public virtual bool OnKeyDown(UIContext ctx, Microsoft.Xna.Framework.Input.Keys key) => false;
    public virtual void OnText(UIContext ctx, string text) { }
    public virtual void OnFocusChanged(bool focused) { }
}
