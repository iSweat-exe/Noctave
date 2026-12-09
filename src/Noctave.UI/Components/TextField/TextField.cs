using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using Noctave.Framework.Graphics;
using Noctave.Framework.Text;
using Noctave.UI.Layout;
using Noctave.UI.Themes;

namespace Noctave.UI.Components;

/// <summary>Single-line text input (search boxes).</summary>
public class TextField : UIElement
{
    private bool _focused;
    private double _blink;

    public string Text { get; set; } = "";
    public string Placeholder { get; set; } = "";
    public float Size { get; set; } = 23;
    public Color Ink { get; set; } = Colors.Ink;
    public Action<string>? Changed { get; set; }
    public Action? Submitted { get; set; }
    public Icon? TrailingIcon { get; set; }
    public int MaxLength { get; set; } = 64;

    public override bool Interactive => true;
    public override bool Focusable => true;
    public override void OnFocusChanged(bool focused) { _focused = focused; _blink = 0; }

    public override void Update(UIContext ctx) => _blink += ctx.Dt;

    public override void OnText(UIContext ctx, string text)
    {
        if (Text.Length + text.Length > MaxLength) return;
        Text += text;
        Changed?.Invoke(Text);
    }

    public override bool OnKeyDown(UIContext ctx, Keys key)
    {
        switch (key)
        {
            case Keys.Back when Text.Length > 0:
                Text = Text[..^1];
                Changed?.Invoke(Text);
                return true;
            case Keys.Enter:
                Submitted?.Invoke();
                return true;
            case Keys.Escape:
                ctx.Focus = null;
                _focused = false;
                return true;
        }
        return false;
    }

    public override void Draw(Renderer2D r, UIContext ctx)
    {
        float iconRoom = TrailingIcon is null ? 0 : 40;
        var box = new RectF(Rect.X, Rect.Y, Rect.W - iconRoom, Rect.H);
        if (Text.Length == 0)
            r.Text(Placeholder, box, Size, FontWeight.ExtraBold, Colors.InkMuted, HAlign.Left, VAlign.Middle, true);
        else
            r.Text(Text, box, Size, FontWeight.ExtraBold, Ink, HAlign.Left, VAlign.Middle, true);

        if (_focused && ((int)(_blink * 2)) % 2 == 0)
        {
            float w = Text.Length == 0 ? 0 : MathF.Min(box.W, r.MeasureText(Text, Size, FontWeight.ExtraBold));
            float lh = r.LineHeight(Size, FontWeight.ExtraBold);
            r.Rect(new RectF(box.X + w + 2, Rect.CenterY - lh / 2, 2, lh), Ink);
        }
        if (TrailingIcon is { } icon)
            Icons.Draw(r, icon, Rect.Right - 28, Rect.CenterY - 12, 24, Colors.Ink);
    }
}
