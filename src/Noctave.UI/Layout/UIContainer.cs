using Microsoft.Xna.Framework;
using Noctave.Framework.Graphics;

namespace Noctave.UI.Layout;

/// <summary>An element that owns children. Supports absolute placement, simple Row/Column flow, clipping and scroll offset.</summary>
public class UIContainer : UIElement
{
    private readonly List<UIElement> _children = new();

    public IReadOnlyList<UIElement> Children => _children;
    public LayoutDirection Direction { get; set; } = LayoutDirection.None;
    public float Gap { get; set; }
    public float PaddingLeft { get; set; }
    public float PaddingTop { get; set; }
    public float PaddingRight { get; set; }
    public float PaddingBottom { get; set; }
    public CrossAlign CrossAlign { get; set; } = CrossAlign.Start;
    public MainAlign MainAlign { get; set; } = MainAlign.Start;
    public bool ClipChildren { get; set; }
    /// <summary>Scroll offset applied to children (positive = content moved up/left).</summary>
    public Vector2 ScrollOffset { get; set; }
    /// <summary>Blocks the mouse for everything beneath it (modal panels, overlays).</summary>
    public bool BlocksInput { get; set; }
    public override bool Interactive => BlocksInput;
    /// <summary>Layer used by popups (dropdown lists). Set on a screen's content root.</summary>
    public UIContainer? OverlayHost { get; set; }

    public UIContainer? FindOverlayHost()
    {
        for (UIContainer? c = this; c is not null; c = c.Parent)
            if (c.OverlayHost is not null) return c.OverlayHost;
        return null;
    }

    public T Add<T>(T child) where T : UIElement
    {
        child.Parent?.Remove(child);
        child.Parent = this;
        _children.Add(child);
        return child;
    }

    public void Remove(UIElement child)
    {
        if (_children.Remove(child)) child.Parent = null;
    }

    public void Clear()
    {
        foreach (var c in _children) c.Parent = null;
        _children.Clear();
    }

    public void SetPadding(float all) => PaddingLeft = PaddingTop = PaddingRight = PaddingBottom = all;

    internal override void ComputeRect(Vector2 origin)
    {
        if (Direction != LayoutDirection.None) Arrange();
        base.ComputeRect(origin);
        var childOrigin = new Vector2(Rect.X - ScrollOffset.X, Rect.Y - ScrollOffset.Y);
        foreach (var c in _children) c.ComputeRect(childOrigin);
    }

    /// <summary>Flow layout for Row/Column: fixed-size children plus Flex children sharing the remaining space.</summary>
    private void Arrange()
    {
        bool row = Direction == LayoutDirection.Row;
        float inner = (row ? Bounds.W - PaddingLeft - PaddingRight : Bounds.H - PaddingTop - PaddingBottom);
        float cross = row ? Bounds.H - PaddingTop - PaddingBottom : Bounds.W - PaddingLeft - PaddingRight;
        int count = 0;
        float fixedSum = 0, flexSum = 0;
        foreach (var c in _children)
        {
            if (!c.Visible) continue;
            count++;
            if (c.Flex > 0) flexSum += c.Flex; else fixedSum += row ? c.Bounds.W : c.Bounds.H;
        }
        if (count == 0) return;
        float free = inner - fixedSum - Gap * (count - 1);
        float used = fixedSum + Gap * (count - 1);
        if (flexSum > 0) used = inner;
        float start = row ? PaddingLeft : PaddingTop;
        float extra = inner - used;
        float spacing = Gap;
        switch (MainAlign)
        {
            case MainAlign.Center: start += extra / 2; break;
            case MainAlign.End: start += extra; break;
            case MainAlign.SpaceBetween when count > 1 && flexSum <= 0: spacing = Gap + extra / (count - 1); break;
        }
        float pos = start;
        foreach (var c in _children)
        {
            if (!c.Visible) continue;
            float main = c.Flex > 0 ? Math.Max(0, free) * c.Flex / flexSum : (row ? c.Bounds.W : c.Bounds.H);
            float size = row ? c.Bounds.H : c.Bounds.W;
            float crossPos = row ? PaddingTop : PaddingLeft;
            switch (CrossAlign)
            {
                case CrossAlign.Center: crossPos += (cross - size) / 2; break;
                case CrossAlign.End: crossPos += cross - size; break;
                case CrossAlign.Stretch: size = cross; break;
            }
            c.Bounds = row ? new RectF(pos, crossPos, main, size) : new RectF(crossPos, pos, size, main);
            pos += main + spacing;
        }
    }

    public override UIElement? HitTest(Vector2 p)
    {
        if (!Visible || !Enabled) return null;
        if (ClipChildren && !Rect.Contains(p)) return null;
        for (int i = _children.Count - 1; i >= 0; i--)
        {
            var hit = _children[i].HitTest(p);
            if (hit is not null) return hit;
        }
        return BlocksInput && Rect.Contains(p) ? this : null;
    }

    public override void Update(UIContext ctx)
    {
        foreach (var c in _children)
            if (c.Visible) c.Update(ctx);
    }

    public override void Draw(Renderer2D r, UIContext ctx)
    {
        if (ClipChildren) r.PushClip(Rect);
        DrawBackground(r, ctx);
        foreach (var c in _children)
            if (c.Visible) c.Draw(r, ctx);
        if (ClipChildren) r.PopClip();
    }

    protected virtual void DrawBackground(Renderer2D r, UIContext ctx) { }
}
