using Microsoft.Xna.Framework;
using Noctave.Framework.Graphics;
using Noctave.Framework.Text;
using Noctave.UI.Animation;
using Noctave.UI.Layout;
using Noctave.UI.Themes;

namespace Noctave.UI.Components;

public class Button : UIElement
{
    private readonly UIAnimation _hover = new();
    private readonly UIAnimation _press = new();

    public string Label { get; set; } = "";
    public string? Subtitle { get; set; }
    public Icon? Icon { get; set; }
    public ButtonStyle Style { get; set; } = new();
    public Action? Clicked { get; set; }
    /// <summary>Overrides the fill (e.g. mode on/off colours, selected states).</summary>
    public Color? FillOverride { get; set; }
    public Color? InkOverride { get; set; }
    public Color? BandOverride { get; set; }
    public bool Toggled { get; set; }
    public bool Disabled { get; set; }
    public float Opacity { get; set; } = 1;

    public override bool Interactive => !Disabled;
    public override bool Focusable => false;

    public override bool ContainsPoint(Vector2 p)
    {
        if (Style.SkewDegrees == 0) return Rect.Contains(p);
        float skew = MathF.Tan(Style.SkewDegrees * MathF.PI / 180f);
        float localY = p.Y - Rect.CenterY;
        return Rect.Contains(p.X - skew * localY, p.Y);
    }

    public override void Update(UIContext ctx)
    {
        _hover.AnimateTo(ctx.IsHot(this) && !Disabled ? 1 : 0, 0.09f);
        _press.AnimateTo(ctx.IsPressed(this) ? 1 : 0, 0.05f);
        _hover.Update(ctx.Dt);
        _press.Update(ctx.Dt);
    }

    public override void OnClick(UIContext ctx) => Clicked?.Invoke();

    public override void Draw(Renderer2D r, UIContext ctx)
    {
        var s = Style;
        Color fill = FillOverride ?? s.Fill;
        Color ink = InkOverride ?? s.Ink;
        Color band = BandOverride ?? s.Band;
        if (Disabled) { fill = Colors.PanelRaised; band = Colors.Border; ink = Colors.InkMuted; }
        if (Opacity < 1) r.PushOpacity(Opacity);

        var shape = new ShapeStyle
        {
            Rect = Rect, Radius = s.Radius, Fill = fill, FillBottom = fill, Band = band, BandHeight = s.BandHeight,
            SkewDegrees = s.SkewDegrees, Border = s.Border, BorderWidth = s.BorderWidth,
        };
        if (fill.A > 0 || s.BorderWidth > 0) r.Shape(shape);

        float hv = _hover.Value, pv = _press.Value;
        if (hv > 0.01f || pv > 0.01f)
        {
            var overlay = shape;
            overlay.Band = Color.Transparent; overlay.BandHeight = 0; overlay.BorderWidth = 0;
            overlay.Gradient = false;
            Color o = pv > 0.5f ? Colors.Alpha(Color.Black, 0.18f) : Colors.Alpha(Color.White, (s.FlatHover ? 0.08f : 0.10f) * hv);
            overlay.Fill = overlay.FillBottom = o;
            r.Shape(overlay);
        }

        DrawContent(r, ink);
        if (Opacity < 1) r.PopOpacity();
    }

    private void DrawContent(Renderer2D r, Color ink)
    {
        var s = Style;
        float contentBottom = s.BandHeight; // text sits above the band
        var area = Rect.Deflate(0, 0, 0, contentBottom * 0.0f);
        if (s.Content == ButtonContent.Vertical)
        {
            bool hasSub = !string.IsNullOrEmpty(Subtitle);
            float iconH = Icon is null ? 0 : s.IconSize;
            float labelH = r.LineHeight(s.LabelSize, FontWeight.Black);
            float subH = hasSub ? r.LineHeight(s.SubSize, FontWeight.ExtraBold) : 0;
            int parts = (Icon is null ? 0 : 1) + 1 + (hasSub ? 1 : 0);
            float total = iconH + labelH + subH + s.Gap * (parts - 1);
            float y = area.Y + (area.H - total) * 0.5f;
            if (Icon is { } icon)
            {
                Icons.Draw(r, icon, area.CenterX - s.IconSize / 2, y, s.IconSize, s.IconInk ?? ink);
                y += iconH + s.Gap;
            }
            r.Text(Label, new RectF(area.X, y, area.W, labelH), s.LabelSize, FontWeight.Black, ink, HAlign.Center, VAlign.Top);
            y += labelH + s.Gap;
            if (hasSub) r.Text(Subtitle!, new RectF(area.X, y, area.W, subH), s.SubSize, FontWeight.ExtraBold, ink, HAlign.Center, VAlign.Top);
        }
        else
        {
            float labelW = r.MeasureText(Label, s.LabelSize, FontWeight.Black);
            float iconW = Icon is null ? 0 : s.IconSize;
            float total = iconW + (Icon is null || labelW == 0 ? 0 : s.Gap) + labelW;
            float x = area.X + (area.W - total) * 0.5f;
            if (Icon is { } icon)
            {
                Icons.Draw(r, icon, x, area.CenterY - s.IconSize / 2 - s.BandHeight * 0.0f, s.IconSize, s.IconInk ?? ink);
                x += iconW + s.Gap;
            }
            if (labelW > 0)
                r.Text(Label, new RectF(x, area.Y, labelW + 2, area.H - s.BandHeight * 0.0f), s.LabelSize, FontWeight.Black, ink, HAlign.Left, VAlign.Middle);
        }
    }
}
