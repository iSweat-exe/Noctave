using Microsoft.Xna.Framework;
using Noctave.Engine.Gameplay;
using Noctave.Engine.Music;
using Noctave.Engine.Skins;
using Noctave.Engine.Songs;
using Noctave.Framework.Graphics;
using Noctave.Framework.Text;
using Noctave.UI.Components;
using Noctave.UI.Themes;

namespace Noctave.Game.Rendering;

/// <summary>
/// Draws the falling notes above the hit line. Only the visible window of notes is walked (notes are sorted by start),
/// no allocations per frame (note labels are cached).
/// </summary>
public sealed class FallingNotesRenderer
{
    /// <summary>Seconds of song time visible between the hit line and the top of the screen.</summary>
    public const double ViewSeconds = 2.4;

    private readonly string[] _labels = new string[128];
    private int _first;

    public Color Right { get; private set; } = Colors.GreenBright;
    public Color Left { get; private set; } = Colors.NoteLeft;
    public float Radius { get; private set; } = 16;

    public FallingNotesRenderer(NoteNotation notation)
    {
        for (int m = 0; m < 128; m++) _labels[m] = NoteNames.Label(m, notation);
    }

    public void ApplyTheme(SkinTheme theme)
    {
        Right = ColorUtil.FromArgb(SkinColor.Parse(theme.Right));
        Left = ColorUtil.FromArgb(SkinColor.Parse(theme.Left));
        Radius = theme.Radius switch { "Carré" => 4, "Doux" => 10, _ => 16 };
    }

    public void Reset() => _first = 0;

    public void Draw(Renderer2D r, GameplaySession s, PianoKeyboard keys, float top, float hitY, bool showNames)
    {
        var notes = s.Notes;
        if (s.IsMemory || notes.Length == 0) return;
        double pos = s.Clock.Position;
        float pps = (float)((hitY - top) / ViewSeconds);

        // Seek forward past notes that are completely below the hit line.
        while (_first < notes.Length && notes[_first].End < pos - 0.3) _first++;
        if (pos < notes[Math.Min(_first, notes.Length - 1)].Start - ViewSeconds - 5) _first = 0;
        // Loops/restarts move the clock backwards.
        while (_first > 0 && notes[_first - 1].End >= pos - 0.3) _first--;

        r.PushClip(new RectF(0, top, 1920, hitY - top + 2));
        for (int i = _first; i < notes.Length; i++)
        {
            var n = notes[i];
            double dt = n.Start - pos;
            if (dt > ViewSeconds) break;

            var key = keys.KeyRect(n.Midi);
            bool black = NoteNames.IsBlack(n.Midi);
            float x = key.X + (black ? 1 : 2), w = key.W - (black ? 2 : 5);
            float bottom = hitY - (float)(dt * pps);
            float height = MathF.Max(22, (float)(n.Length * pps));
            float y = bottom - height;
            if (n.IsJudged && n.Result != Judgement.Miss)
            {
                // Hit notes are eaten by the hit line while the key is held.
                if (!n.Held && pos > n.End) continue;
                bottom = MathF.Min(bottom, hitY);
                y = MathF.Min(y, bottom);
                height = bottom - y;
                if (height < 4) continue;
            }
            if (y > hitY) continue;

            Color c = n.Hand == Hand.Right ? Right : Left;
            if (black) c = Darken(c, 0.78f);
            float alpha = n.Mine ? 1f : 0.45f;
            if (n.Result == Judgement.Miss) { c = Colors.Tile; alpha = 0.55f; }
            if (s.IsHidden)
            {
                float fadeStart = hitY - 360;
                if (bottom > fadeStart) alpha *= Math.Clamp(1 - (bottom - fadeStart) / 220f, 0, 1);
            }
            if (alpha <= 0.01f) continue;

            float rad = MathF.Min(Radius, MathF.Min(w, height) * 0.5f);
            if (alpha < 1) r.PushOpacity(alpha);
            r.RoundRectBand(new RectF(x, y, w, height), rad, c, Colors.Alpha(Color.Black, 0.35f), MathF.Min(8, height * 0.4f));
            if (n.Held && n.IsJudged)
                r.RoundRect(new RectF(x, y, w, height), rad, Colors.Alpha(Color.White, 0.28f));
            if (showNames && height >= 26 && w >= 22)
                r.Text(_labels[n.Midi], new RectF(x, bottom - 30, w, 26), MathF.Min(16, w * 0.42f), FontWeight.Black, Colors.Alpha(Color.Black, 0.55f), HAlign.Center, VAlign.Middle);
            if (alpha < 1) r.PopOpacity();
        }
        r.PopClip();
    }

    private static Color Darken(Color c, float f) => new((byte)(c.R * f), (byte)(c.G * f), (byte)(c.B * f), c.A);
}
