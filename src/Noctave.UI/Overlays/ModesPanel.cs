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

/// <summary>"Choix des modes": 23 modes in four colour-coded groups with conflict handling, speed readout and score multiplier.</summary>
public sealed class ModesPanel : UIContainer
{
    private readonly AppServices _app;
    private readonly UIAnimation _in = new();
    private bool _open;
    private readonly ModeChip[] _chips;
    private readonly Button _close, _reset;

    public bool IsOpen => _open;

    public ModesPanel(AppServices app)
    {
        _app = app;
        Bounds = new RectF(0, 0, 1920, 1080);
        BlocksInput = true;
        Visible = false;
        var list = new List<ModeChip>();
        var groups = Enum.GetValues<ModCategory>();
        float colW = 438, gap = 20, x0 = (1920 - (colW * 4 + gap * 3)) / 2f;
        for (int g = 0; g < groups.Length; g++)
        {
            int row = 0;
            foreach (var mod in ModCatalog.All.Where(m => m.Category == groups[g]))
            {
                var chip = new ModeChip(app, mod) { Bounds = new RectF(x0 + g * (colW + gap), 262 + row * 82, colW, 72) };
                Add(chip);
                list.Add(chip);
                row++;
            }
        }
        _chips = list.ToArray();
        _close = Add(new Button
        {
            Label = "Terminé", Icon = Icon.Check, Style = ButtonStyle.Skewed(Colors.Green, Colors.GreenShadow, Colors.OnGreenBright),
            Bounds = new RectF(1920 / 2f + 20, 930, 300, 68), Clicked = Close,
        });
        _reset = Add(new Button
        {
            Label = "Tout désactiver", Icon = Icon.Repeat, Style = ButtonStyle.Skewed(Colors.Tile, Colors.TileShadow, Colors.Ink),
            Bounds = new RectF(1920 / 2f - 340, 930, 320, 68),
            Clicked = () => { var o = _app.Options; o.SpeedPercent = 100; o.Hands = HandMode.Both; o.Loop = false; o.Metronome = false; o.Wait = false; o.ShowNames = false; o.Mods.Clear(); },
        });
    }

    public void Open() { _open = true; Visible = true; _in.AnimateTo(1, 0.16f, EasingKind.EaseOutCubic); }
    public void Close() { _open = false; _in.AnimateTo(0, 0.12f); }

    public override void Update(UIContext ctx)
    {
        _in.Update(ctx.Dt);
        if (!_open && !_in.IsRunning) Visible = false;
        if (_open && ctx.Input.Pressed(Microsoft.Xna.Framework.Input.Keys.Escape)) Close();
        base.Update(ctx);
    }

    public override void Draw(Renderer2D r, UIContext ctx)
    {
        float t = _in.Value;
        r.PushOpacity(t);
        r.Rect(Rect, Colors.Alpha(ColorUtil.Hex("#0b1015"), 0.88f));
        r.Text("Choix des modes", new RectF(0, 96, 1920, 56), 48, FontWeight.Black, Colors.Ink, HAlign.Center, VAlign.Middle);
        var o = _app.Options;
        string summary = $"{o.Summary()}  ·  Vitesse {o.SpeedPercent} %  ·  Score ×{o.ScoreMultiplier():0.00}  ·  {(o.IsRanked ? "Classé" : "Non classé")}";
        r.Text(summary, new RectF(0, 158, 1920, 30), 19, FontWeight.ExtraBold, o.IsRanked ? Colors.GreenBright : Colors.Orange, HAlign.Center, VAlign.Middle);
        var groups = Enum.GetValues<ModCategory>();
        float colW = 438, gap = 20, x0 = (1920 - (colW * 4 + gap * 3)) / 2f;
        for (int g = 0; g < groups.Length; g++)
        {
            var c = ColorUtil.FromArgb(ModCatalog.All.First(m => m.Category == groups[g]).Colors.bg);
            r.Text(ModCatalog.CategoryTitle(groups[g]), new RectF(x0 + g * (colW + gap), 210, colW, 36), 22, FontWeight.Black, c, HAlign.Left, VAlign.Middle);
            r.Rect(new RectF(x0 + g * (colW + gap), 248, colW, 4), c);
        }
        base.Draw(r, ctx);
        r.PopOpacity();
    }

    private sealed class ModeChip : UIElement
    {
        private readonly AppServices _app;
        private readonly ModDefinition _mod;
        private readonly UIAnimation _hover = new();
        public override bool Interactive => true;
        public ModeChip(AppServices app, ModDefinition mod) { _app = app; _mod = mod; Tooltip = mod.Description; }

        public override void Update(UIContext ctx)
        {
            _hover.AnimateTo(ctx.IsHot(this) ? 1 : 0, 0.08f);
            _hover.Update(ctx.Dt);
        }

        public override void OnClick(UIContext ctx) => _app.Options.Flip(_mod.Id);

        public override void Draw(Renderer2D r, UIContext ctx)
        {
            var o = _app.Options;
            bool on = o.IsOn(_mod.Id);
            var (bgU, fgU) = _mod.Colors;
            var bg = ColorUtil.FromArgb(bgU); var fg = ColorUtil.FromArgb(fgU);
            var fill = on ? bg : Colors.ModeOff;
            var band = on ? Colors.Alpha(Color.Black, 0.25f) : Colors.Alpha(Color.Black, 0.30f);
            r.RoundRectBand(Rect, 16, fill, band, 6);
            if (_hover.Value > 0.01f) r.RoundRect(Rect, 16, Colors.Alpha(Color.White, 0.08f * _hover.Value));
            var ink = on ? fg : Colors.Ink;
            var code = new RectF(Rect.X + 12, Rect.CenterY - 24, 48, 44);
            r.RoundRect(code, 12, on ? Colors.Alpha(Color.Black, 0.18f) : Colors.Alpha(Color.Black, 0.25f));
            r.Text(_mod.Code, code, 18, FontWeight.Black, ink, HAlign.Center, VAlign.Middle);
            string name = _mod.Name;
            if (_mod.Id == "slow" && o.SpeedPercent < 100) name += $" · {o.SpeedPercent} %";
            if (_mod.Id == "fast" && o.SpeedPercent > 100) name += $" · {o.SpeedPercent} %";
            r.Text(name, new RectF(Rect.X + 72, Rect.Y + 8, Rect.W - 84, 28), 19, FontWeight.Black, ink, HAlign.Left, VAlign.Middle, true);
            r.Text(_mod.Description, new RectF(Rect.X + 72, Rect.Y + 36, Rect.W - 84, 24), 13, FontWeight.ExtraBold, on ? Colors.Alpha(fg, 0.8f) : Colors.InkMuted, HAlign.Left, VAlign.Middle, true);
        }
    }
}
