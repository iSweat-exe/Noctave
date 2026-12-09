using Microsoft.Xna.Framework;
using Noctave.Framework.Graphics;
using Noctave.Framework.Text;
using Noctave.UI.Animation;
using Noctave.UI.Layout;
using Noctave.UI.Themes;

namespace Noctave.UI.Components;

/// <summary>
/// Settings dropdown: 64 px field (small label + value + chevron chip) opening a rounded list in the overlay layer.
/// </summary>
public sealed class Dropdown : UIElement
{
    private readonly UIAnimation _hover = new();
    private Popup? _popup;
    private long _closedFrame = -10;

    public string Label { get; set; } = "";
    public IReadOnlyList<string> Options { get; set; } = Array.Empty<string>();
    public IReadOnlyList<string>? Descriptions { get; set; }
    public int SelectedIndex { get; set; }
    public Action<int, string>? Changed { get; set; }
    public bool IsOpen => _popup is not null;
    /// <summary>Compact "chip + value" style used by the song filters (48 px high).</summary>
    public bool Compact { get; set; }
    public float ItemHeight { get; set; }
    public float PopupMinWidth { get; set; }
    public override bool Interactive => true;

    public Dropdown() => Bounds = new RectF(0, 0, 486, 64);

    public string SelectedText => SelectedIndex >= 0 && SelectedIndex < Options.Count ? Options[SelectedIndex] : "";

    public override void Update(UIContext ctx)
    {
        _hover.AnimateTo(ctx.IsHot(this) || IsOpen ? 1 : 0, 0.09f);
        _hover.Update(ctx.Dt);
        // The popup lives in the overlay; if our screen left, make sure it goes away.
        if (_popup is not null && _popup.Parent is null) _popup = null;
    }

    public override void OnClick(UIContext ctx)
    {
        if (IsOpen) { Close(ctx); return; }
        // Guard: the click that closed the popup (scrim) must not reopen it the same frame.
        if (ctx.Frame - _closedFrame <= 1) return;
        Open(ctx);
    }

    private void Open(UIContext ctx)
    {
        var host = Parent?.FindOverlayHost();
        if (host is null || Options.Count == 0) return;
        _popup = new Popup(this);
        host.Add(_popup);
    }

    internal void Close(UIContext ctx)
    {
        if (_popup is null) return;
        _popup.Parent?.Remove(_popup);
        _popup = null;
        _closedFrame = ctx.Frame;
    }

    internal void Pick(UIContext ctx, int index)
    {
        SelectedIndex = index;
        Close(ctx);
        Changed?.Invoke(index, Options[index]);
    }

    public override void Draw(Renderer2D r, UIContext ctx)
    {
        bool open = IsOpen;
        if (Compact) { DrawCompact(r, open); return; }
        var border = open ? Colors.Blue : Color.Lerp(Colors.Border, Colors.InkMuted, _hover.Value * 0.6f);
        var shadow = open ? Colors.BlueShadow : Colors.TileShadow;
        r.RoundRect(new RectF(Rect.X, Rect.Y + 4, Rect.W, Rect.H - 4), 14, shadow);
        r.RoundRect(new RectF(Rect.X, Rect.Y, Rect.W, Rect.H - 4), 14, Colors.PanelRaised, border, 2);

        float midY = Rect.Y + (Rect.H - 4) / 2;
        r.Text(Label, new RectF(Rect.X + 16, midY - 26, Rect.W - 80, 20), 13, FontWeight.ExtraBold, Colors.InkMuted, HAlign.Left, VAlign.Middle, true);
        r.Text(SelectedText, new RectF(Rect.X + 16, midY - 4, Rect.W - 80, 26), 17, FontWeight.Black, Colors.Ink, HAlign.Left, VAlign.Middle, true);

        var chip = new RectF(Rect.Right - 12 - 36, midY - 18, 36, 36);
        r.RoundRect(chip, 10, open ? Colors.Blue : Colors.Panel);
        Icons.Draw(r, open ? Icon.ChevronUp : Icon.ChevronDown, chip.X + 8, chip.Y + 8, 20, open ? Colors.BlueInk : Colors.Ink);
    }

    private void DrawCompact(Renderer2D r, bool open)
    {
        var border = open ? Colors.Blue : Color.Lerp(Colors.Border, Colors.InkMuted, _hover.Value * 0.6f);
        var shadow = open ? Colors.BlueShadow : Colors.TileShadow;
        var body = new RectF(Rect.X, Rect.Y, Rect.W, Rect.H - 4);
        r.RoundRect(new RectF(Rect.X, Rect.Y + 4, Rect.W, Rect.H - 4), 14, shadow);
        r.RoundRect(body, 14, Colors.TopBar);
        if (Label.Length == 0)
        {
            // Bare variant (no label chip): value 19 px + chevron on a raised field.
            r.RoundRect(body, 14, Colors.PanelRaised, border, 2);
            r.Text(SelectedText, new RectF(body.X + 24, body.Y, body.W - 70, body.H), 19, FontWeight.Black, Colors.Ink, HAlign.Left, VAlign.Middle, true);
            Icons.Draw(r, open ? Icon.ChevronUp : Icon.ChevronDown, body.Right - 36, body.CenterY - 9, 18, Colors.Ink);
            return;
        }
        float chipW = r.MeasureText(Label, 14, FontWeight.Black) + 24;
        r.PushClip(new RectF(body.X, body.Y, chipW, body.H));
        r.RoundRect(body, 14, Colors.PanelRaised);
        r.PopClip();
        r.RoundRect(body, 14, Color.Transparent, border, 2);
        r.Text(Label, new RectF(body.X, body.Y, chipW, body.H), 14, FontWeight.Black, Colors.Ink, HAlign.Center, VAlign.Middle);
        r.Text(SelectedText, new RectF(body.X + chipW + 12, body.Y, body.W - chipW - 44, body.H), 15, FontWeight.ExtraBold, Colors.Ink, HAlign.Left, VAlign.Middle, true);
        Icons.Draw(r, open ? Icon.ChevronUp : Icon.ChevronDown, body.Right - 28, body.CenterY - 8, 16, Colors.Ink);
    }

    private sealed class Popup : UIContainer
    {
        private readonly Dropdown _owner;

        public Popup(Dropdown owner)
        {
            _owner = owner;
            Bounds = new RectF(0, 0, Renderer2D.DesignWidth, Renderer2D.DesignHeight);
            Add(new Scrim(owner));
            var list = Add(new OptionList(owner));
            list.Name = "list";
        }

        public override void Update(UIContext ctx)
        {
            var list = (OptionList)Children[1];
            var f = _owner.Rect;
            float h = list.DesiredHeight;
            float y = f.Bottom + 10;
            if (y + h > Renderer2D.DesignHeight - 8) y = MathF.Max(8, f.Y - 10 - h);
            list.Bounds = new RectF(f.X, y, MathF.Max(f.W, _owner.PopupMinWidth), h);
            base.Update(ctx);
        }
    }

    private sealed class Scrim : UIElement
    {
        private readonly Dropdown _owner;
        public Scrim(Dropdown owner) { _owner = owner; Bounds = new RectF(0, 0, Renderer2D.DesignWidth, Renderer2D.DesignHeight); }
        public override bool Interactive => true;
        public override void OnPointerDown(UIContext ctx) => _owner.Close(ctx);
        public override void Draw(Renderer2D r, UIContext ctx) { }
    }

    private sealed class OptionList : UIElement
    {
        private readonly Dropdown _owner;
        private readonly UIAnimation _open = new();
        public OptionList(Dropdown owner) { _owner = owner; _open.AnimateTo(1, 0.12f); }
        public override bool Interactive => true;

        private float ItemH => _owner.ItemHeight > 0 ? _owner.ItemHeight : _owner.Descriptions is null ? 52 : 64;
        public float DesiredHeight => 16 + _owner.Options.Count * ItemH + Math.Max(0, _owner.Options.Count - 1) * 4;

        private int IndexAt(float y)
        {
            float rel = y - Rect.Y - 8;
            int i = (int)(rel / (ItemH + 4));
            return i >= 0 && i < _owner.Options.Count && rel - i * (ItemH + 4) <= ItemH ? i : -1;
        }

        public override void Update(UIContext ctx) => _open.Update(ctx.Dt);

        public override void OnClick(UIContext ctx)
        {
            int i = IndexAt(ctx.Mouse.Y);
            if (i >= 0) _owner.Pick(ctx, i);
        }

        public override void Draw(Renderer2D r, UIContext ctx)
        {
            float t = _open.Value;
            r.PushOpacity(t);
            var rect = Rect;
            r.RoundRect(new RectF(rect.X, rect.Y + 4, rect.W, rect.H), 16, Colors.Border);
            r.Shape(new ShapeStyle
            {
                Rect = new RectF(rect.X, rect.Y, rect.W, rect.H), Radius = 16, Fill = Colors.Panel, FillBottom = Colors.Panel,
                Border = Colors.Border, BorderWidth = 2,
            });
            int hover = ctx.Hot == this ? IndexAt(ctx.Mouse.Y) : -1;
            for (int i = 0; i < _owner.Options.Count; i++)
            {
                var item = new RectF(rect.X + 8, rect.Y + 8 + i * (ItemH + 4), rect.W - 16, ItemH);
                bool selected = i == _owner.SelectedIndex;
                var bg = selected ? Colors.Alpha(Colors.Blue, 0.18f) : hover == i ? Colors.PanelRaised : Color.Transparent;
                r.RoundRect(item, 12, bg, selected ? Colors.Blue : Color.Transparent, 2);
                if (_owner.Descriptions is { } d && i < d.Count)
                {
                    r.Text(_owner.Options[i], new RectF(item.X + 12, item.Y + 8, item.W - 60, 24), 16, FontWeight.Black, Colors.Ink, HAlign.Left, VAlign.Middle, true);
                    r.Text(d[i], new RectF(item.X + 12, item.Y + 32, item.W - 60, 22), 13, FontWeight.ExtraBold, Colors.InkMuted, HAlign.Left, VAlign.Middle, true);
                }
                else
                    r.Text(_owner.Options[i], new RectF(item.X + 12, item.Y, item.W - 60, item.H), 16, FontWeight.Black, selected ? Colors.Blue : Colors.Ink, HAlign.Left, VAlign.Middle, true);
                if (selected) Icons.Draw(r, Icon.Check, item.Right - 36, item.CenterY - 12, 24, Colors.Blue);
            }
            r.PopOpacity();
        }
    }
}
