using Microsoft.Xna.Framework;
using Noctave.Engine.Gameplay;
using Noctave.Framework.Graphics;
using Noctave.Framework.Text;
using Noctave.UI.Animation;
using Noctave.UI.Components;
using Noctave.UI.Layout;
using Noctave.UI.Navigation;
using Noctave.UI.Themes;

namespace Noctave.UI.Overlays;

/// <summary>
/// "Choix des modes": five skewed columns (presets + the four colour-coded groups), green header bar,
/// search / preset selector and a bottom bar summarising tempo, speed, hands, notes and the score multiplier.
/// </summary>
public sealed class ModesPanel : UIContainer
{
    private const float SkewDeg = -9f;
    private static readonly float Tan = MathF.Tan(9f * MathF.PI / 180f);
    private const float ColTop = 250, ColH = 690, HeaderH = 56, RowH = 68, RowStep = 76, ColCenterY = ColTop + ColH / 2f;
    // Visual column left edges (at the column's vertical centre) and widths.
    private static readonly float[] ColLeft = { 80.6f, 320.6f, 702.6f, 1084.6f, 1466.6f };
    private static readonly float[] ColW = { 230, 372, 372, 372, 372 };

    private readonly AppServices _app;
    private readonly UIAnimation _in = new();
    private bool _open;
    private readonly List<ModeChip> _chips = new();
    private readonly TextField _search;
    private readonly Dropdown _preset;
    private readonly Button _close, _back, _clear;

    public bool IsOpen => _open;

    public ModesPanel(AppServices app)
    {
        _app = app;
        Bounds = new RectF(0, 0, 1920, 1080);
        BlocksInput = true;
        Visible = false;
        foreach (var mod in ModCatalog.All)
            _chips.Add(Add(new ModeChip(app, mod, this)));

        _search = Add(new TextField { Placeholder = "Rechercher un mode…", Size = 20, TrailingIcon = Icon.Search, Bounds = new RectF(150, 180, 340, 52) });
        _preset = Add(new Dropdown
        {
            Compact = true, Label = "", Options = new[] { "Personnaliser", "Débutant", "Défi", "Aucun mode" },
            Bounds = new RectF(1270, 180, 520, 52), ItemHeight = 46, PopupMinWidth = 520,
            Changed = (i, _) => ApplyPreset(i),
        });
        _close = Add(new Button { Icon = Icon.Close, Style = ButtonStyle.Flat(), Bounds = new RectF(1744, 82, 60, 60), Clicked = Close });
        _back = Add(new Button
        {
            Label = "Retour", Icon = Icon.ChevronLeft,
            Style = ButtonStyle.Skewed(Colors.Purple, Colors.PurpleShadow, Colors.PurpleInk), Bounds = new RectF(22, 1002, 290, 64), Clicked = Close,
        });
        _clear = Add(new Button
        {
            Label = "Tout désélectionner",
            Style = ButtonStyle.Skewed(Colors.PanelRaised, Colors.Border, Colors.Ink), Bounds = new RectF(548, 1002, 258, 60),
            Clicked = ClearAll,
        });
    }

    private void ClearAll()
    {
        var o = _app.Options;
        o.SpeedPercent = 100; o.Hands = HandMode.Both; o.Loop = false; o.Metronome = false; o.Wait = false; o.ShowNames = false; o.Mods.Clear();
    }

    private void ApplyPreset(int index)
    {
        if (index == 0) return;
        ClearAll();
        var o = _app.Options;
        switch (index)
        {
            case 1: o.Flip("slow"); o.Flip("names"); o.Flip("guide"); break;
            case 2: o.Flip("fast"); o.Flip("hidden"); break;
        }
        _preset.SelectedIndex = 0;
    }

    public void Open() { _open = true; Visible = true; _in.AnimateTo(1, 0.16f, EasingKind.EaseOutCubic); }
    public void Close() { _open = false; _in.AnimateTo(0, 0.12f); }

    private bool Matches(ModDefinition m)
    {
        string q = _search.Text.Trim();
        return q.Length == 0 || m.Name.Contains(q, StringComparison.OrdinalIgnoreCase) || m.Description.Contains(q, StringComparison.OrdinalIgnoreCase);
    }

    private static float VisualX(float left, float y) => left - Tan * (y - ColCenterY);

    private void Layout()
    {
        var cats = Enum.GetValues<ModCategory>();
        for (int g = 0; g < cats.Length; g++)
        {
            int row = 0;
            foreach (var chip in _chips)
            {
                if (chip.Mod.Category != cats[g]) continue;
                bool show = Matches(chip.Mod);
                chip.Visible = show;
                if (!show) continue;
                float y = ColTop + HeaderH + 10 + row * RowStep;
                float x = VisualX(ColLeft[g + 1] + 8, y + RowH / 2f);
                chip.Bounds = new RectF(x, y, ColW[g + 1] - 16, RowH);
                row++;
            }
        }
    }

    public override void Update(UIContext ctx)
    {
        _in.Update(ctx.Dt);
        if (!_open && !_in.IsRunning) Visible = false;
        if (_open && ctx.Input.Pressed(Microsoft.Xna.Framework.Input.Keys.Escape) && ctx.Focus is null) Close();
        Layout();
        base.Update(ctx);
    }

    public override void Draw(Renderer2D r, UIContext ctx)
    {
        float t = _in.Value;
        r.PushOpacity(t);
        r.Rect(new RectF(0, 64, 1920, 1016), new Color(13, 18, 23, 235));

        // Header bar
        var bar = new RectF(90, 64, 1740, 96);
        r.PushClip(new RectF(bar.X, bar.Y, bar.W, bar.H));
        r.Shape(new ShapeStyle { Rect = new RectF(bar.X, bar.Y - 40, bar.W, bar.H + 40), Radius = 22, Fill = new Color(31, 58, 26), FillBottom = new Color(31, 58, 26), Band = Colors.GreenBright, BandHeight = 6 });
        r.PopClip();
        r.Text("Choix des modes", new RectF(210, 86, 684, 34), 28, FontWeight.Black, Colors.Ink, HAlign.Left, VAlign.Middle);
        r.Text("Adapte le morceau à ton entraînement. Certains modes modifient le score ou le retirent du classement.", new RectF(210, 120, 1200, 19), 14, FontWeight.ExtraBold, Colors.Ink, HAlign.Left, VAlign.Middle);

        r.RoundRect(new RectF(130, 180, 380, 52), 14, Colors.PanelRaised);

        // Columns
        string[] titles = { "Mes préréglages", ModCatalog.CategoryTitle(ModCategory.Reduce), ModCatalog.CategoryTitle(ModCategory.Increase), ModCatalog.CategoryTitle(ModCategory.Training), ModCatalog.CategoryTitle(ModCategory.Convert) };
        Color[] heads = { Colors.Yellow, Colors.GreenBright, Colors.RedSoft, Colors.Blue, Colors.Purple };
        Color[] inks = { Colors.YellowInk, Colors.OnGreenBright, ColorUtil.Hex("#3d0808"), Colors.BlueInk, ColorUtil.Hex("#2c0b45") };
        for (int c = 0; c < 5; c++)
        {
            var col = new RectF(ColLeft[c], ColTop, ColW[c], ColH);
            r.Shape(new ShapeStyle { Rect = col, Radius = 16, Fill = Colors.PanelRaised, FillBottom = Colors.PanelRaised, SkewDegrees = SkewDeg });
            var head = new RectF(ColLeft[c], ColTop, ColW[c], HeaderH);
            // Header: same skew as the column, square bottom edge
            r.Shape(new ShapeStyle { Rect = new RectF(head.X, head.Y, head.W, head.H), Radius = 16, Fill = heads[c], FillBottom = heads[c], SkewDegrees = SkewDeg });
            r.Shape(new ShapeStyle { Rect = new RectF(head.X, head.Y + 24, head.W, head.H - 24), Radius = 0, Fill = heads[c], FillBottom = heads[c], SkewDegrees = SkewDeg });
            // Light diagonal stripes on the right half of the header
            for (int k = 0; k < 2; k++)
            {
                float sx = head.Right - 150 + k * 66;
                Span<Vector2> poly = stackalloc Vector2[4]
                {
                    new(VisualX(sx + 40, ColTop), ColTop), new(VisualX(sx + 80, ColTop), ColTop),
                    new(VisualX(sx + 80 - 22, ColTop + HeaderH), ColTop + HeaderH), new(VisualX(sx + 40 - 22, ColTop + HeaderH), ColTop + HeaderH),
                };
                r.Polygon(poly, Color.White.Alpha(0.18f));
            }
            r.Text(titles[c], new RectF(VisualX(ColLeft[c], ColTop + HeaderH / 2f) + 20, ColTop + 15, ColW[c] - 40, 26), 19, FontWeight.Black, inks[c], HAlign.Left, VAlign.Middle);
        }

        // Presets column: dashed "+" slot
        {
            float y = ColTop + HeaderH + 10;
            float x = VisualX(ColLeft[0] + 8, y + RowH / 2f);
            var slot = new RectF(x, y, ColW[0] - 16, RowH);
            r.Shape(new ShapeStyle { Rect = slot, Radius = 12, Fill = Colors.Panel, FillBottom = Colors.Panel, SkewDegrees = SkewDeg });
            DashedBorder(r, slot, Colors.InkMuted);
            r.RoundRect(new RectF(slot.CenterX - 12, slot.CenterY - 1.5f, 24, 3), 1.5f, Colors.Ink);
            r.RoundRect(new RectF(slot.CenterX - 1.5f, slot.CenterY - 12, 3, 24), 1.5f, Colors.Ink);
        }

        DrawBottomBar(r);
        base.Draw(r, ctx);
        r.PopOpacity();
    }

    private static void DashedBorder(Renderer2D r, RectF b, Color c)
    {
        const float dash = 9, gap = 6, th = 2;
        for (float x = b.X + 8; x < b.Right - 8; x += dash + gap)
        {
            float w = MathF.Min(dash, b.Right - 8 - x);
            r.Rect(new RectF(x, b.Y, w, th), c);
            r.Rect(new RectF(x, b.Bottom - th, w, th), c);
        }
        for (float y = b.Y + 8; y < b.Bottom - 8; y += dash + gap)
        {
            float h = MathF.Min(dash, b.Bottom - 8 - y);
            r.Rect(new RectF(b.X, y, th, h), c);
            r.Rect(new RectF(b.Right - th, y, th, h), c);
        }
    }

    private void DrawBottomBar(Renderer2D r)
    {
        r.Rect(new RectF(0, 1000, 1920, 80), Colors.TopBar);
        // Selected "Modes" tab (green)
        r.Shape(new ShapeStyle { Rect = new RectF(376, 984, 150, 96), Radius = 14, Fill = Colors.GreenBright, FillBottom = Colors.GreenBright, Band = Colors.Green, BandHeight = 8, SkewDegrees = -10 });
        Icons.Draw(r, Icon.Sliders, 451 - 12, 1006, 24, Colors.OnGreenBright);
        r.Text("Modes", new RectF(376, 1036, 150, 22), 16, FontWeight.Black, Colors.OnGreenBright, HAlign.Center, VAlign.Middle);

        var o = _app.Options;
        var song = _app.SelectedSong;
        int bpm = song is null ? 0 : (int)Math.Round(song.Bpm * o.SpeedPercent / 100.0);
        r.Shape(new ShapeStyle { Rect = new RectF(1012, 1002, 590, 62), Radius = 14, Fill = Colors.PanelRaised, FillBottom = Colors.PanelRaised, Band = Colors.Border, BandHeight = 4, SkewDegrees = -10 });
        if (song is not null)
        {
            var tone = ColorUtil.FromArgb(Engine.Songs.SongInfo.ToneFor(song.Stars));
            var pill = new RectF(1087, 1020, 72, 30);
            r.RoundRect(pill, 15, tone);
            Icons.Draw(r, Icon.Star, pill.X + 10, pill.CenterY - 8, 16, Colors.PanelDeep);
            r.Text(song.Stars.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture).Replace('.', ','), new RectF(pill.X + 34, pill.Y, 36, pill.H), 17, FontWeight.Black, Colors.PanelDeep, HAlign.Left, VAlign.Middle);
            Stat(r, "Tempo", $"{bpm} BPM", 1222);
            Stat(r, "Vitesse", $"{o.SpeedPercent} %", 1322);
            Stat(r, "Mains", o.Hands == HandMode.Both ? "2" : "1", 1410);
            Stat(r, "Notes", song.Notes.ToString(), 1492);
        }
        bool ranked = o.IsRanked;
        r.Shape(new ShapeStyle { Rect = new RectF(1620, 1002, 270, 62), Radius = 14, Fill = Colors.PanelRaised, FillBottom = Colors.PanelRaised, Band = ranked ? Colors.GreenBright : Colors.Yellow, BandHeight = 5, SkewDegrees = -10 });
        r.Text(ranked ? "Classé" : "Non classé", new RectF(1660, 1002, 110, 56), 18, FontWeight.Black, ranked ? Colors.GreenBright : Colors.Yellow, HAlign.Left, VAlign.Middle);
        r.Text($"{o.ScoreMultiplier():0.00}".Replace('.', ',') + " ×", new RectF(1790, 1002, 90, 56), 18, FontWeight.Black, Colors.Ink, HAlign.Left, VAlign.Middle);
    }

    private static void Stat(Renderer2D r, string label, string value, float cx)
    {
        r.Text(label, new RectF(cx - 60, 1012, 120, 18), 13, FontWeight.ExtraBold, Colors.InkMuted, HAlign.Center, VAlign.Middle);
        r.Text(value, new RectF(cx - 60, 1030, 120, 28), 21, FontWeight.Black, Colors.Ink, HAlign.Center, VAlign.Middle);
    }

    private sealed class ModeChip : UIElement
    {
        private readonly AppServices _app;
        private readonly UIAnimation _hover = new();
        public ModDefinition Mod { get; }
        public override bool Interactive => true;
        public ModeChip(AppServices app, ModDefinition mod, ModesPanel owner) { _app = app; Mod = mod; Tooltip = mod.Description; }

        public override void Update(UIContext ctx)
        {
            _hover.AnimateTo(ctx.IsHot(this) ? 1 : 0, 0.08f);
            _hover.Update(ctx.Dt);
        }

        public override void OnClick(UIContext ctx) => _app.Options.Flip(Mod.Id);

        public override void Draw(Renderer2D r, UIContext ctx)
        {
            var o = _app.Options;
            bool on = o.IsOn(Mod.Id);
            var (bgU, fgU) = Mod.Colors;
            var bg = ColorUtil.FromArgb(bgU); var fg = ColorUtil.FromArgb(fgU);
            var fill = on ? bg : Colors.ModeOff;
            var band = Color.Black.Alpha(on ? 0.22f : 0.28f);
            r.Shape(new ShapeStyle { Rect = Rect, Radius = 12, Fill = fill, FillBottom = fill, Band = band, BandHeight = 5, SkewDegrees = SkewDeg });
            if (_hover.Value > 0.01f)
                r.Shape(new ShapeStyle { Rect = Rect, Radius = 12, Fill = Color.White.Alpha(0.08f * _hover.Value), FillBottom = Color.White.Alpha(0.08f * _hover.Value), SkewDegrees = SkewDeg });
            var ink = on ? fg : Colors.Ink;
            var box = new RectF(Rect.X + 16, Rect.Y + 9, 58, 50);
            r.RoundRect(box, 14, on ? fg : Colors.PanelRaised);
            r.Text(Mod.Code, box, 15, FontWeight.Black, bg, HAlign.Center, VAlign.Middle);
            string name = Mod.Name;
            if (Mod.Id == "slow" && o.SpeedPercent < 100) name += $" · {o.SpeedPercent} %";
            if (Mod.Id == "fast" && o.SpeedPercent > 100) name += $" · {o.SpeedPercent} %";
            r.Text(name, new RectF(Rect.X + 86, Rect.Y + 14, Rect.W - 100, 24), 18, FontWeight.Black, ink, HAlign.Left, VAlign.Middle, true);
            r.Text(Mod.Description, new RectF(Rect.X + 86, Rect.Y + 38, Rect.W - 100, 16), 12.5f, FontWeight.ExtraBold, ink, HAlign.Left, VAlign.Middle, true);
        }
    }
}
