using Microsoft.Xna.Framework;
using Noctave.Engine.Music;
using Noctave.Framework.Graphics;
using Noctave.Framework.Text;
using Noctave.UI.Layout;
using Noctave.UI.Themes;

namespace Noctave.UI.Components;

/// <summary>
/// Piano keyboard drawn with SDF shapes: white keys with a 3 px gap and inset depth band, black keys 62% wide
/// covering the upper 63%. Can be played with the mouse (calibration mock-up, practice without a MIDI piano).
/// </summary>
public sealed class PianoKeyboard : UIElement
{
    private readonly Color?[] _highlight = new Color?[128];
    private readonly bool[] _down = new bool[128];
    private int _mouseKey = -1;

    public PianoLayout Layout { get; set; } = new(21, 108);
    public bool Playable { get; set; }
    public bool ShowLabels { get; set; }
    public NoteNotation Notation { get; set; } = NoteNotation.French;
    public float Gap { get; set; } = 3;
    public float Alpha { get; set; } = 1;
    /// <summary>Colour of the glowing guide line on top of the keyboard (0 alpha = none).</summary>
    public Color TopLine { get; set; } = Colors.Yellow;
    public float TopLineThickness { get; set; } = 6;
    public bool DrawBed { get; set; }

    public Action<int>? NoteDown { get; set; }
    public Action<int>? NoteUp { get; set; }

    public override bool Interactive => Playable;

    public void SetDown(int midi, bool down, Color? highlight = null)
    {
        if ((uint)midi >= 128) return;
        _down[midi] = down;
        _highlight[midi] = down ? highlight : null;
    }

    public void ClearKeys()
    {
        Array.Clear(_down);
        Array.Clear(_highlight);
    }

    public bool IsDown(int midi) => (uint)midi < 128 && _down[midi];

    /// <summary>Absolute rectangle of a key (white or black) inside this element.</summary>
    public RectF KeyRect(int midi, float blackHeightRatio = 0.63f)
    {
        var k = Layout.Get(midi);
        float u = Rect.W / Layout.WhiteCount;
        float x = Rect.X + k.X * u, w = k.Width * u;
        return k.IsBlack ? new RectF(x, Rect.Y, w, Rect.H * blackHeightRatio) : new RectF(x, Rect.Y, w, Rect.H);
    }

    public override void OnPointerDown(UIContext ctx) => Press(ctx);

    public override void OnPointerDrag(UIContext ctx) => Press(ctx);

    public override void OnPointerUp(UIContext ctx) => Release();

    private void Press(UIContext ctx)
    {
        var m = ctx.Mouse;
        int key = Layout.HitTest((m.X - Rect.X) / Rect.W, (m.Y - Rect.Y) / Rect.H);
        if (key == _mouseKey) return;
        Release();
        if (key >= 0)
        {
            _mouseKey = key;
            SetDown(key, true);
            NoteDown?.Invoke(key);
        }
    }

    private void Release()
    {
        if (_mouseKey < 0) return;
        SetDown(_mouseKey, false);
        NoteUp?.Invoke(_mouseKey);
        _mouseKey = -1;
    }

    public override void Draw(Renderer2D r, UIContext ctx)
    {
        if (Alpha < 1) r.PushOpacity(Alpha);
        if (DrawBed)
            r.RoundRect(new RectF(Rect.X - 6, Rect.Y - TopLineThickness, Rect.W + 12, Rect.H + TopLineThickness + 8), 12, Colors.PianoBed);
        if (TopLine.A > 0)
            r.Rect(new RectF(Rect.X, Rect.Y - TopLineThickness, Rect.W, TopLineThickness), TopLine);

        var keys = Layout.Keys;
        float u = Rect.W / Layout.WhiteCount;
        float radius = Math.Clamp(u * 0.16f, 3, 8);
        for (int i = 0; i < keys.Length; i++)
        {
            var k = keys[i];
            if (k.IsBlack) continue;
            var rect = new RectF(Rect.X + k.X * u, Rect.Y, u - Gap, Rect.H);
            var fill = _down[k.Midi] ? (_highlight[k.Midi] ?? Colors.PianoKeyPressed) : Colors.PianoKey;
            r.RoundRectBand(rect, radius, fill, Colors.Alpha(Color.Black, _down[k.Midi] ? 0.28f : 0.18f), _down[k.Midi] ? 5 : 8);
            if (ShowLabels && (_down[k.Midi] || NoteNames.PitchClass(k.Midi) == 0 || Layout.WhiteCount <= 36))
            {
                string text = NoteNames.PitchClass(k.Midi) == 0 ? NoteNames.LabelWithOctave(k.Midi, Notation) : NoteNames.Label(k.Midi, Notation);
                float size = Math.Clamp(u * 0.34f, 9, 18);
                r.Text(text, new RectF(rect.X, rect.Bottom - size - 16, rect.W, size + 4), size, FontWeight.ExtraBold, Colors.PianoKeyLabel, HAlign.Center, VAlign.Middle);
            }
        }
        for (int i = 0; i < keys.Length; i++)
        {
            var k = keys[i];
            if (!k.IsBlack) continue;
            var rect = new RectF(Rect.X + k.X * u + Gap * 0.5f, Rect.Y, k.Width * u - Gap * 0.5f, Rect.H * 0.63f);
            var fill = _down[k.Midi] ? (_highlight[k.Midi] ?? Colors.Blue) : Colors.PianoKeyLabel;
            r.RoundRectBand(rect, Math.Clamp(u * 0.12f, 3, 6), fill, Colors.Alpha(Color.Black, 0.4f), 6);
        }
        if (Alpha < 1) r.PopOpacity();
    }
}
