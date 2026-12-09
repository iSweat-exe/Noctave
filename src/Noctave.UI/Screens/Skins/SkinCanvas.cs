using Microsoft.Xna.Framework;
using Noctave.Engine.Music;
using Noctave.Engine.Skins;
using Noctave.Framework.Graphics;
using Noctave.UI.Components;
using Noctave.UI.Layout;
using Noctave.UI.Themes;

namespace Noctave.UI.Screens;

/// <summary>Scaled live preview of the gameplay screen where HUD elements can be selected, dragged and resized.</summary>
public sealed class SkinCanvas : UIElement
{
    private readonly HudState _sample = HudState.Sample();
    private Vector2 _grab;
    private SkinElement? _dragging;
    private bool _resizing;
    private (float x, float y, float w, float h) _start;

    public SkinDefinition? Skin { get; set; }
    public SkinElement? Selected { get; set; }
    public bool ReadOnly { get; set; }
    /// <summary>Snap to a 10 px grid while dragging (Alt temporarily disables it).</summary>
    public bool Magnet { get; set; } = true;
    public Action? Edited { get; set; }
    public Action<SkinElement?>? SelectionChanged { get; set; }
    public override bool Interactive => true;

    private float Scale => Rect.W / 1920f;

    private Vector2 ToCanvas(Vector2 screen) => new((screen.X - Rect.X) / Scale, (screen.Y - Rect.Y) / Scale);

    public override void OnPointerDown(UIContext ctx)
    {
        if (Skin is null) return;
        var p = ToCanvas(ctx.Mouse);
        // Resize handle of the current selection first
        if (Selected is { Locked: false } sel && !ReadOnly)
        {
            float hs = 22 / Scale * 0.6f;
            if (new RectF(sel.X + sel.W - hs, sel.Y + sel.H - hs, hs * 2, hs * 2).Contains(p))
            {
                _dragging = sel; _resizing = true; _grab = p; _start = (sel.X, sel.Y, sel.W, sel.H);
                return;
            }
        }
        SkinElement? hit = null;
        for (int i = Skin.Game.Count - 1; i >= 0; i--)
        {
            var e = Skin.Game[i];
            if (e.Hidden) continue;
            if (e.Type is "Keyboard" or "Hitline" && Selected != e && Skin.Game.Any(o => o != e && !o.Hidden && Contains(o, p))) continue;
            if (Contains(e, p)) { hit = e; break; }
        }
        Selected = hit;
        SelectionChanged?.Invoke(hit);
        if (hit is { Locked: false } && !ReadOnly)
        {
            _dragging = hit; _resizing = false; _grab = p; _start = (hit.X, hit.Y, hit.W, hit.H);
        }
    }

    private static bool Contains(SkinElement e, Vector2 p) => new RectF(e.X, e.Y, e.W, MathF.Max(e.H, 16)).Contains(p);

    public override void OnPointerDrag(UIContext ctx)
    {
        if (_dragging is null) return;
        var p = ToCanvas(ctx.Mouse);
        float dx = p.X - _grab.X, dy = p.Y - _grab.Y;
        bool snap = Magnet && !ctx.Input.Alt;
        if (_resizing)
        {
            _dragging.W = Snap(MathF.Max(8, _start.w + dx), snap);
            _dragging.H = Snap(MathF.Max(4, _start.h + dy), snap);
        }
        else
        {
            _dragging.X = Snap(_start.x + dx, snap);
            _dragging.Y = Snap(_start.y + dy, snap);
        }
        Edited?.Invoke();
    }

    private static float Snap(float v, bool on) => on ? MathF.Round(v / 10f) * 10f : v;

    public override void OnPointerUp(UIContext ctx) { _dragging = null; _resizing = false; }

    public override void Draw(Renderer2D r, UIContext ctx)
    {
        if (Skin is null) return;
        float k = Scale;
        r.PushClip(Rect);
        r.PushTransform(new Matrix3x2Like(k, 0, 0, k, Rect.X, Rect.Y));
        var bg = ColorUtil.FromArgb(SkinColor.Parse(Skin.Theme.Bg));
        r.Rect(new RectF(0, 0, 1920, 1080), bg);
        // Falling-note lanes and a few sample notes
        int lanes = 22;
        float lw = 1920f / lanes;
        for (int i = 0; i < lanes; i++)
            if (i % 2 == 0) r.Rect(new RectF(i * lw, 0, lw, 868), Colors.Alpha(Color.White, 0.025f));
        var right = ColorUtil.FromArgb(SkinColor.Parse(Skin.Theme.Right));
        var left = ColorUtil.FromArgb(SkinColor.Parse(Skin.Theme.Left));
        float rad = Skin.Theme.Radius == "Carré" ? 4 : Skin.Theme.Radius == "Doux" ? 10 : 16;
        (int lane, float y, float h, bool l)[] notes = { (4, 520, 120, true), (6, 380, 70, true), (9, 240, 160, true), (13, 460, 90, false), (15, 300, 60, false), (17, 120, 190, false) };
        foreach (var n in notes)
            r.RoundRectBand(new RectF(n.lane * lw + 2, n.y, lw - 4, n.h), rad, n.l ? left : right, Colors.Alpha(Color.Black, 0.32f), 6);

        foreach (var e in Skin.Game)
        {
            if (e.Hidden) continue;
            SkinHud.Begin(r, e);
            switch (e.Type)
            {
                case "Keyboard":
                    DrawKeyboard(r, e);
                    break;
                case "Hitline":
                    r.Rect(new RectF(e.X, e.Y, e.W, e.H), ColorUtil.FromArgb(SkinColor.Parse(Skin.Theme.Line)));
                    break;
                default:
                    SkinHud.Draw(r, e, _sample, Skin.Theme);
                    break;
            }
            SkinHud.End(r);
        }
        if (Selected is { } s && !s.Hidden)
        {
            var box = new RectF(s.X, s.Y, s.W, MathF.Max(s.H, 6));
            r.RoundRect(box.Inflate(4), 8, Color.Transparent, Colors.Blue, 3 / k);
            if (!s.Locked && !ReadOnly)
            {
                float hs = 11 / k;
                r.RoundRect(new RectF(box.Right - hs, box.Bottom - hs, hs * 2, hs * 2), 3 / k, Colors.Blue, Color.White, 2 / k);
            }
        }
        r.PopTransform();
        r.PopClip();
        r.RoundRect(Rect.Inflate(2), 2, Color.Transparent, Colors.Border, 2);
    }

    private void DrawKeyboard(Renderer2D r, SkinElement e)
    {
        var layout = new PianoLayout(36, 96);
        float u = e.W / layout.WhiteCount;
        r.Rect(new RectF(e.X, e.Y, e.W, e.H), Colors.PianoBed);
        foreach (var key in layout.Keys)
            if (!key.IsBlack) r.RoundRectBand(new RectF(e.X + key.X * u + 2, e.Y + 4, u - 3, e.H - 6), 6, Colors.PianoKey, Colors.Alpha(Color.Black, 0.25f), 6);
        foreach (var key in layout.Keys)
            if (key.IsBlack) r.RoundRect(new RectF(e.X + key.X * u + 1, e.Y + 4, key.Width * u, (e.H - 6) * 0.63f), 5, Colors.PianoKeyLabel);
    }
}
