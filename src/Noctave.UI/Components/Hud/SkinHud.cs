using Microsoft.Xna.Framework;
using Noctave.Engine.Gameplay;
using Noctave.Engine.Skins;
using Noctave.Framework.Graphics;
using Noctave.Framework.Text;
using Noctave.UI.Themes;

namespace Noctave.UI.Components;

/// <summary>
/// Draws the skinnable gameplay HUD elements (progress, energy, info, board, score, accuracy, pause, mods, timing bar,
/// judgement, combo, counters) from <see cref="SkinElement"/> geometry. Shared by the game screen and the skin editor.
/// </summary>
public static class SkinHud
{
    private static readonly Color TextShadow = Colors.HudDeep;

    /// <summary>Applies the element's scale / rotation / opacity around its centre.</summary>
    public static void Begin(Renderer2D r, SkinElement e)
    {
        float cx = e.X + e.W / 2, cy = e.Y + e.H / 2;
        if (MathF.Abs(e.S - 100) > 0.01f || MathF.Abs(e.R) > 0.01f)
            r.PushTransform(Matrix3x2Like.ScaleRotateAround(cx, cy, e.S / 100f, e.R));
        else
            r.PushTransform(Matrix3x2Like.Identity);
        r.PushOpacity(e.O / 100f);
    }

    public static void End(Renderer2D r)
    {
        r.PopOpacity();
        r.PopTransform();
    }

    public static bool IsHudElement(string type) => type is "Progress" or "Energy" or "Info" or "Board" or "Score" or "Acc" or "Pause"
        or "Mods" or "Timing" or "Judge" or "Combo" or "Counts";

    public static void Draw(Renderer2D r, SkinElement e, HudState s, SkinTheme theme)
    {
        var box = new RectF(e.X, e.Y, e.W, e.H);
        Color ink = e.Ink is null ? Colors.Ink : ColorUtil.FromArgb(SkinColor.Parse(e.Ink));
        Color accent = e.Color is null ? Colors.Blue : ColorUtil.FromArgb(SkinColor.Parse(e.Color));
        switch (e.Type)
        {
            case "Progress":
                r.Rect(box, Colors.TopBar);
                r.Rect(new RectF(box.X, box.Y, box.W * Math.Clamp(s.Progress, 0, 1), box.H), e.Color is null ? ColorUtil.Hex(theme.Right) : accent);
                break;
            case "Energy":
            {
                float h = box.H;
                Icons.Draw(r, Icon.Heart, box.X, box.Y + (h - h * 0.9f) / 2, h * 0.9f, Colors.Red);
                var track = new RectF(box.X + h + 12, box.Y + h * 0.12f, box.W - h - 12, h * 0.76f);
                r.RoundRect(track, track.H / 2, Colors.TopBar, Colors.HudLine, 2);
                float w = MathF.Max(track.H, track.W * Math.Clamp(s.Energy, 0, 1));
                if (s.Energy > 0.005f) r.RoundRect(new RectF(track.X, track.Y, w, track.H), track.H / 2, s.Energy < 0.3f ? Colors.Red : e.Color is null ? Colors.GreenBright : accent);
                break;
            }
            case "Info":
            {
                r.RoundRect(box, 16, Colors.HudPanel, Colors.HudLine, 2);
                float fs = Math.Clamp(box.H * 0.2f, 14, 30);
                r.Text(s.Title, new RectF(box.X + 18, box.Y + box.H * 0.12f, box.W - 30, fs * 1.3f), fs, FontWeight.Black, ink, HAlign.Left, VAlign.Middle, true);
                r.Text(s.Subtitle, new RectF(box.X + 18, box.Y + box.H * 0.40f, box.W - 30, fs), fs * 0.6f, FontWeight.Bold, Colors.InkDim, HAlign.Left, VAlign.Middle, true);
                r.Text(s.Position, new RectF(box.X + 18, box.Y + box.H * 0.66f, box.W - 30, fs), fs * 0.62f, FontWeight.Black, ink, HAlign.Left, VAlign.Middle, true);
                break;
            }
            case "Board":
            {
                int n = Math.Max(1, s.Board.Count);
                float rowH = (box.H - (n - 1) * box.H * 0.025f) / n;
                for (int i = 0; i < s.Board.Count; i++)
                {
                    var (name, score, me) = s.Board[i];
                    var row = new RectF(box.X, box.Y + i * (rowH + box.H * 0.025f), box.W, rowH);
                    r.RoundRect(row, 14, me ? Colors.Alpha(Colors.Blue, 0.35f) : Colors.HudPanel, me ? Colors.Blue : Colors.HudLine, 2);
                    float fs = Math.Clamp(rowH * 0.34f, 12, 22);
                    r.Text($"{i + 1}", new RectF(row.X + 14, row.Y, 28, row.H), fs, FontWeight.Black, Colors.InkDim, HAlign.Left, VAlign.Middle);
                    r.Text(name, new RectF(row.X + 44, row.Y, row.W - 150, row.H), fs, FontWeight.Black, ink, HAlign.Left, VAlign.Middle, true);
                    r.Text(Format(score), new RectF(row.Right - 110, row.Y, 96, row.H), fs, FontWeight.Black, Colors.Alpha(ink, 0.85f), HAlign.Right, VAlign.Middle);
                }
                break;
            }
            case "Score":
                ShadowText(r, Format(s.Score).Replace(" ", "").PadLeft(7, '0'), box, MathF.Min(box.H * 0.95f, 76), FontWeight.Black, ink, HAlign.Right, 5);
                break;
            case "Acc":
                ShadowText(r, $"{s.Accuracy * 100:0.00} %".Replace('.', ','), box, MathF.Min(box.H * 0.8f, 44), FontWeight.Black, e.Color is null ? Colors.Yellow : accent, HAlign.Right, 3);
                break;
            case "Pause":
                r.RoundRect(box, box.H * 0.28f, Colors.Tile);
                r.RoundRect(new RectF(box.X, box.Bottom - 5, box.W, 5), 2, Colors.TileShadow);
                Icons.Draw(r, Icon.Pause, box.CenterX - box.W * 0.24f, box.CenterY - box.H * 0.24f, box.H * 0.48f, ink);
                break;
            case "Mods":
            {
                float gap = 8;
                float cw = Math.Min(box.H * 1.4f, 70);
                float x = box.Right - cw;
                for (int i = s.ActiveModCodes.Count - 1; i >= 0; i--)
                {
                    var chip = new RectF(x, box.Y, cw, box.H);
                    var mod = ModCatalog.All.FirstOrDefault(m => m.Code == s.ActiveModCodes[i]);
                    var (bg, fg) = mod is null ? (0xFF89E219u, 0xFF173303u) : mod.Colors;
                    r.RoundRect(chip, 12, ColorUtil.FromArgb(bg));
                    r.Text(s.ActiveModCodes[i], chip, box.H * 0.45f, FontWeight.Black, ColorUtil.FromArgb(fg), HAlign.Center, VAlign.Middle);
                    x -= cw + gap;
                }
                break;
            }
            case "Timing":
                DrawTiming(r, box, s);
                break;
            case "Judge":
                if (s.JudgementAlpha > 0.01f && s.JudgementText.Length > 0)
                {
                    r.PushOpacity(s.JudgementAlpha);
                    ShadowText(r, s.JudgementText, box, MathF.Min(box.H * 0.8f, 56), FontWeight.Black, s.JudgementColor, HAlign.Center, 4);
                    r.PopOpacity();
                }
                break;
            case "Combo":
                if (s.Combo > 1)
                {
                    float pulse = 1 + s.ComboPulse * 0.08f;
                    float big = box.H * 0.62f * pulse;
                    ShadowText(r, $"{s.Combo}×", new RectF(box.X, box.Y + box.H * 0.05f, box.W, box.H * 0.65f), big, FontWeight.Black, ink, HAlign.Left, 6);
                    r.Text("Combo", new RectF(box.X, box.Y + box.H * 0.70f, box.W, box.H * 0.25f), box.H * 0.2f, FontWeight.Black, Colors.InkDim, HAlign.Left, VAlign.Middle);
                }
                break;
            case "Counts":
            {
                float fs = box.H * 0.15f;
                var rows = new (string label, int v, Color c)[] { ("Parfait", s.Perfect, Colors.Blue), ("Bien", s.Good, Colors.GreenBright), ("Raté", s.Miss, Colors.RedSoft) };
                for (int i = 0; i < rows.Length; i++)
                {
                    var row = new RectF(box.X, box.Y + i * box.H / 3f, box.W, box.H / 3f);
                    ShadowText(r, rows[i].label, row, fs, FontWeight.Black, rows[i].c, HAlign.Left, 3);
                    ShadowText(r, rows[i].v.ToString(), row, fs, FontWeight.Black, Color.White, HAlign.Right, 3);
                }
                break;
            }
        }
    }

    private static void DrawTiming(Renderer2D r, RectF box, HudState s)
    {
        float bh = box.H * 0.26f;
        var bar = new RectF(box.X, box.CenterY - bh / 2, box.W, bh);
        r.RoundRect(bar, bh / 2, Colors.Orange);
        float goodW = box.W * Math.Clamp(s.GoodWindow / 0.25f, 0.1f, 1);
        float perfW = box.W * Math.Clamp(s.PerfectWindow / 0.25f, 0.05f, 1);
        r.Rect(new RectF(box.CenterX - goodW / 2, bar.Y, goodW, bh), Colors.Blue);
        r.Rect(new RectF(box.CenterX - perfW / 2, bar.Y, perfW, bh), Colors.GreenBright);
        r.Rect(new RectF(box.CenterX - 2, box.Y, 4, box.H), Colors.Alpha(Color.White, 0.5f));
        if (s.TimingAlpha > 0.01f)
        {
            float x = box.CenterX + Math.Clamp(s.TimingOffset / 0.25f, -0.5f, 0.5f) * box.W;
            r.PushOpacity(s.TimingAlpha);
            r.Rect(new RectF(x - 2, box.Y + box.H * 0.12f, 4, box.H * 0.76f), Color.White);
            r.PopOpacity();
        }
    }

    private static void ShadowText(Renderer2D r, string text, RectF box, float size, FontWeight w, Color c, HAlign h, float shadow)
    {
        r.Text(text, new RectF(box.X, box.Y + shadow, box.W, box.H), size, w, TextShadow, h, VAlign.Middle);
        r.Text(text, box, size, w, c, h, VAlign.Middle);
    }

    public static string Format(int n) => n.ToString("N0", System.Globalization.CultureInfo.InvariantCulture).Replace(',', ' ');
}
