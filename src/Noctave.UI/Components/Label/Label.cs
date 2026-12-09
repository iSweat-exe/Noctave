using Microsoft.Xna.Framework;
using Noctave.Framework.Graphics;
using Noctave.Framework.Text;
using Noctave.UI.Layout;
using Noctave.UI.Themes;

namespace Noctave.UI.Components;

/// <summary>Single-line (or word-wrapped) text.</summary>
public class Label : UIElement
{
    public string Text { get; set; } = "";
    public float Size { get; set; } = Typography.Body;
    public FontWeight Weight { get; set; } = FontWeight.ExtraBold;
    public Color Color { get; set; } = Colors.Ink;
    public HAlign HAlign { get; set; } = HAlign.Left;
    public VAlign VAlign { get; set; } = VAlign.Middle;
    public bool Ellipsis { get; set; } = true;
    public int MaxLines { get; set; } = 1;
    public float LineHeightFactor { get; set; } = 1.25f;
    public float LetterSpacing { get; set; }
    /// <summary>Soft drop shadow like the design's HUD text (text-shadow: 0 Npx 0 #0d1217).</summary>
    public float ShadowOffset { get; set; }

    public Label() { }

    public Label(string text, float size, FontWeight weight, Color color, RectF bounds)
    {
        Text = text; Size = size; Weight = weight; Color = color; Bounds = bounds;
    }

    public override void Draw(Renderer2D r, UIContext ctx)
    {
        if (string.IsNullOrEmpty(Text)) return;
        if (MaxLines <= 1) { DrawLine(r, Text, Rect); return; }
        float lh = Size * LineHeightFactor;
        int line = 0;
        foreach (var l in Wrap(r, Text, Rect.W, MaxLines))
        {
            DrawLine(r, l, new RectF(Rect.X, Rect.Y + line * lh, Rect.W, lh));
            line++;
        }
    }

    private void DrawLine(Renderer2D r, string text, RectF box)
    {
        if (ShadowOffset > 0)
            r.Text(text, box.Offset(0, ShadowOffset), Size, Weight, Colors.HudDeep, HAlign, VAlign, Ellipsis, LetterSpacing);
        r.Text(text, box, Size, Weight, Color, HAlign, VAlign, Ellipsis, LetterSpacing);
    }

    private IEnumerable<string> Wrap(Renderer2D r, string text, float width, int maxLines)
    {
        var words = text.Split(' ');
        var line = new System.Text.StringBuilder();
        int emitted = 0;
        foreach (var w in words)
        {
            string candidate = line.Length == 0 ? w : line + " " + w;
            if (line.Length > 0 && r.MeasureText(candidate, Size, Weight) > width)
            {
                yield return line.ToString();
                if (++emitted >= maxLines) yield break;
                line.Clear();
                line.Append(w);
            }
            else
            {
                line.Clear();
                line.Append(candidate);
            }
        }
        if (line.Length > 0 && emitted < maxLines) yield return line.ToString();
    }
}
