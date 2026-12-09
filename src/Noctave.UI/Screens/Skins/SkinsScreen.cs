using Microsoft.Xna.Framework;
using Noctave.Engine.Skins;
using Noctave.Framework.Graphics;
using Noctave.Framework.Text;
using Noctave.UI.Components;
using Noctave.UI.Layout;
using Noctave.UI.Navigation;
using Noctave.UI.Themes;

namespace Noctave.UI.Screens;

/// <summary>"Éditeur de skins": skin list, element list, live preview canvas and property inspector.</summary>
public sealed class SkinsScreen : MenuScreen
{
    private static readonly string[] Palette = { "#89e219", "#58cc02", "#1cb0f6", "#74d4ff", "#ffc800", "#ff9600", "#ff4b4b", "#ce82ff", "#ffffff", "#1b242d", "#0d1217", "#26323d" };

    private SkinDefinition _edit;
    private readonly SkinCanvas _canvas;
    private readonly UIContainer _side = new();
    private readonly UIContainer _props = new();
    private readonly TextField _name = new();
    private bool _dirty;

    public SkinsScreen(AppServices app) : base(app, "skins")
    {
        _edit = app.CurrentSkin.Clone();
        _canvas = new SkinCanvas { Bounds = new RectF(310, 92, 1920 - 310 - 340, (1920 - 310 - 340) * 9f / 16f), Skin = _edit };
        _canvas.Edited = () => { _dirty = true; };
        _canvas.SelectionChanged = _ => { BuildProps(); BuildSide(); };
        Root.Content.Add(_canvas);
        _side.Bounds = new RectF(0, 72, 300, 1008);
        _props.Bounds = new RectF(1920 - 340, 72, 340, 1008);
        Root.Content.Add(_side);
        Root.Content.Add(_props);
        AttachChrome();
        BuildSide();
        BuildProps();
        UpdateReadOnly();
    }

    private bool IsDefault => _edit.Id == "default";

    private void UpdateReadOnly() => _canvas.ReadOnly = IsDefault;

    private void Select(SkinDefinition skin)
    {
        _edit = skin.Clone();
        App.Skins.Current = skin.Id;
        App.Settings.CurrentSkin = skin.Id;
        _canvas.Skin = _edit;
        _canvas.Selected = null;
        _dirty = false;
        UpdateReadOnly();
        BuildSide();
        BuildProps();
    }

    private void SaveCurrent()
    {
        if (IsDefault) { Toast("Le skin par défaut est en lecture seule : duplique-le."); return; }
        int i = App.Skins.Skins.FindIndex(s => s.Id == _edit.Id);
        if (i >= 0) App.Skins.Skins[i] = _edit.Clone();
        App.Skins.Save();
        App.Settings.Save();
        _dirty = false;
        Toast("Skin enregistré");
    }

    private void Duplicate()
    {
        var copy = _edit.Clone();
        copy.Id = "s" + DateTime.UtcNow.Ticks.ToString("x");
        copy.Name = _edit.Name + " (copie)";
        App.Skins.Skins.Add(copy);
        Select(copy);
        SaveCurrent();
    }

    private void Delete()
    {
        if (IsDefault) return;
        App.Skins.Skins.RemoveAll(s => s.Id == _edit.Id);
        App.Skins.Save();
        Select(App.Skins.Skins[0]);
    }

    // ----------------------------------------------------------- side panel

    private void BuildSide()
    {
        _side.Clear();
        float y = 16;
        _side.Add(new Label("MES SKINS", 13, FontWeight.Black, ColorUtil.Hex("#8fa3b0"), new RectF(16, y, 260, 20))); y += 28;
        foreach (var skin in App.Skins.Skins.Take(4))
        {
            var s = skin;
            bool cur = s.Id == _edit.Id;
            _side.Add(new Button
            {
                Label = s.Name, Style = new ButtonStyle { Fill = cur ? Colors.Alpha(Colors.Blue, 0.18f) : Color.Transparent, Band = Color.Transparent, BandHeight = 0, Radius = 10, Border = cur ? Colors.Blue : Colors.HudLine, BorderWidth = 2, LabelSize = 15, Content = ButtonContent.Horizontal },
                Bounds = new RectF(16, y, 268, 40), Clicked = () => Select(s),
            });
            y += 44;
        }
        y += 6;
        _name.Text = _edit.Name;
        _name.Size = 15;
        _name.Bounds = new RectF(28, y, 244, 40);
        _name.Changed = t => { if (!IsDefault) { _edit.Name = t; _dirty = true; } };
        _side.Add(new Panel { Bounds = new RectF(16, y, 268, 40), Fill = Colors.TopBar, Border = Colors.HudLine, BorderWidth = 2, Radius = 10 });
        _side.Add(_name);
        y += 50;
        var btn = ButtonStyle.Action(Colors.HudLine, Colors.PanelRaised, Colors.Ink);
        btn.LabelSize = 14;
        _side.Add(new Button { Label = "Dupliquer", Icon = Icon.Download, Style = btn, Bounds = new RectF(16, y, 120, 44), Clicked = Duplicate });
        _side.Add(new Button { Label = "Suppr.", Icon = Icon.Close, Style = btn, Bounds = new RectF(144, y, 92, 44), Clicked = Delete, Disabled = IsDefault });
        y += 52;
        var save = ButtonStyle.Action(Colors.Green, Colors.GreenShadow, Colors.OnGreenBright);
        save.LabelSize = 14;
        _side.Add(new Button { Label = _dirty ? "Enregistrer *" : "Enregistré", Style = save, Bounds = new RectF(16, y, 268, 44), Clicked = SaveCurrent, Disabled = IsDefault });
        y += 60;
        _side.Add(new Label("ÉLÉMENTS", 13, FontWeight.Black, ColorUtil.Hex("#8fa3b0"), new RectF(16, y, 260, 20))); y += 26;
        var list = new ScrollView { Bounds = new RectF(8, y, 284, 1008 - y - 12) };
        float ly = 0;
        foreach (var e in _edit.Game)
        {
            var el = e;
            bool sel = _canvas.Selected == el;
            list.Add(new ElementRow(el, sel, () => { _canvas.Selected = el; BuildProps(); BuildSide(); }, () => { if (!IsDefault) { el.Hidden = !el.Hidden; _dirty = true; BuildSide(); } }, () => { if (!IsDefault) { el.Locked = !el.Locked; _dirty = true; BuildSide(); } })
            { Bounds = new RectF(0, ly, 276, 34) });
            ly += 37;
        }
        list.ContentHeight = ly;
        _side.Add(list);
    }

    // ----------------------------------------------------------- inspector

    private void BuildProps()
    {
        _props.Clear();
        float y = 16;
        var e = _canvas.Selected;
        if (IsDefault)
            _props.Add(new Label("Skin par défaut : lecture seule. Duplique-le pour le modifier.", 13, FontWeight.ExtraBold, Colors.Orange, new RectF(16, y, 308, 40)) { MaxLines = 2 });
        y += 48;
        if (e is null)
        {
            _props.Add(new Label("THÈME", 13, FontWeight.Black, ColorUtil.Hex("#8fa3b0"), new RectF(16, y, 300, 20))); y += 28;
            y = ColorRow("Notes main droite", () => _edit.Theme.Right, v => _edit.Theme.Right = v, y);
            y = ColorRow("Notes main gauche", () => _edit.Theme.Left, v => _edit.Theme.Left = v, y);
            y = ColorRow("Ligne de frappe", () => _edit.Theme.Line, v => _edit.Theme.Line = v, y);
            y = ColorRow("Fond", () => _edit.Theme.Bg, v => _edit.Theme.Bg = v, y);
            var radius = new Dropdown { Label = "Coins des notes", Options = new[] { "Carré", "Doux", "Rond" }, SelectedIndex = Math.Max(0, Array.IndexOf(new[] { "Carré", "Doux", "Rond" }, _edit.Theme.Radius)), Bounds = new RectF(16, y, 308, 64) };
            radius.Changed = (_, v) => { if (!IsDefault) { _edit.Theme.Radius = v; _dirty = true; } };
            _props.Add(radius); y += 76;
            var sparks = new Dropdown { Label = "Étincelles", Options = new[] { "Aucune", "Légères", "Intenses" }, SelectedIndex = Math.Max(0, Array.IndexOf(new[] { "Aucune", "Légères", "Intenses" }, _edit.Theme.Sparks)), Bounds = new RectF(16, y, 308, 64) };
            sparks.Changed = (_, v) => { if (!IsDefault) { _edit.Theme.Sparks = v; _dirty = true; } };
            _props.Add(sparks);
            return;
        }
        _props.Add(new Label(e.Name, 22, FontWeight.Black, Colors.Ink, new RectF(16, y - 36, 308, 30)));
        y += 4;
        y = Num("X", e.X, 0, 1920, v => e.X = v, y);
        y = Num("Y", e.Y, 0, 1080, v => e.Y = v, y);
        y = Num("Largeur", e.W, 8, 1920, v => e.W = v, y);
        y = Num("Hauteur", e.H, 4, 1080, v => e.H = v, y);
        y = Num("Échelle %", e.S, 20, 250, v => e.S = v, y);
        y = Num("Rotation °", e.R, -180, 180, v => e.R = v, y);
        y = Num("Opacité %", e.O, 0, 100, v => e.O = v, y);
        if (e.Type is "Progress" or "Energy" or "Acc")
            y = ColorRow("Couleur", () => e.Color ?? "#89e219", v => e.Color = v, y, true);
        y = ColorRow("Texte", () => e.Ink ?? "#ffffff", v => e.Ink = v, y, true);
    }

    private float Num(string label, float value, float min, float max, Action<float> set, float y)
    {
        var row = new PropSlider(label, value, min, max, v => { if (!IsDefault) { set(v); _dirty = true; } }) { Bounds = new RectF(16, y, 308, 52) };
        _props.Add(row);
        return y + 56;
    }

    private float ColorRow(string label, Func<string> get, Action<string> set, float y, bool element = false)
    {
        _props.Add(new Label(label, 14, FontWeight.ExtraBold, Colors.InkMuted, new RectF(16, y, 300, 20)));
        for (int i = 0; i < Palette.Length; i++)
        {
            string hex = Palette[i];
            var sw = new Swatch(ColorUtil.Hex(hex), () => string.Equals(get(), hex, StringComparison.OrdinalIgnoreCase))
            {
                Bounds = new RectF(16 + i * 25, y + 24, 22, 22),
                Clicked = () => { if (!IsDefault) { set(hex); _dirty = true; } },
            };
            _props.Add(sw);
        }
        return y + 56;
    }

    public override void Update(UIContext ctx)
    {
        var input = ctx.Input;
        if (_canvas.Selected is { Locked: false } e && !IsDefault && ctx.Focus is null && !Settings.IsOpen)
        {
            float step = input.Shift ? 10 : 1;
            bool moved = false;
            if (input.Pressed(Microsoft.Xna.Framework.Input.Keys.Left)) { e.X -= step; moved = true; }
            if (input.Pressed(Microsoft.Xna.Framework.Input.Keys.Right)) { e.X += step; moved = true; }
            if (input.Pressed(Microsoft.Xna.Framework.Input.Keys.Up)) { e.Y -= step; moved = true; }
            if (input.Pressed(Microsoft.Xna.Framework.Input.Keys.Down)) { e.Y += step; moved = true; }
            if (moved) { _dirty = true; BuildProps(); }
        }
        if (input.Ctrl && input.Pressed(Microsoft.Xna.Framework.Input.Keys.S)) SaveCurrent();
        // Keep the inspector sliders in sync while dragging on the canvas.
        if (_canvas.Selected is not null && input.LeftDown && ctx.Active == _canvas) _syncTimer = 0.05f;
        if (_syncTimer > 0 && (_syncTimer -= ctx.Dt) <= 0) BuildProps();
        base.Update(ctx);
    }

    private float _syncTimer;

    public override void Draw(Renderer2D r, UIContext ctx)
    {
        r.Rect(new RectF(0, 0, 1920, 1080), Colors.PanelDeep);
        r.Rect(new RectF(0, 72, 300, 1008), Colors.Panel);
        r.Rect(new RectF(1920 - 340, 72, 340, 1008), Colors.Panel);
        r.Text("Éditeur de skins", new RectF(310, 68, 500, 24), 15, FontWeight.Black, Colors.InkMuted, HAlign.Left, VAlign.Middle);
        r.Text("Clique un élément pour le déplacer · coin bleu = redimensionner · Alt = sans magnétisme", new RectF(310, 92 + _canvas.Bounds.H + 8, 1260, 26), 14, FontWeight.Bold, Colors.InkMuted, HAlign.Left, VAlign.Middle);
        base.Draw(r, ctx);
        if (ToastText.Length > 0 && ToastAlpha > 0)
        {
            r.PushOpacity(ToastAlpha);
            r.Text(ToastText, new RectF(310, 1000, 1260, 40), 20, FontWeight.ExtraBold, Colors.Ink, HAlign.Center, VAlign.Middle);
            r.PopOpacity();
        }
    }

    // ----------------------------------------------------------- small elements

    private sealed class ElementRow : UIElement
    {
        private readonly SkinElement _e;
        private readonly bool _sel;
        private readonly Action _pick, _hide, _lock;
        public override bool Interactive => true;
        public ElementRow(SkinElement e, bool sel, Action pick, Action hide, Action lockIt) { _e = e; _sel = sel; _pick = pick; _hide = hide; _lock = lockIt; }

        public override void OnClick(UIContext ctx)
        {
            var m = ctx.Mouse;
            if (m.X > Rect.Right - 38) _hide();
            else if (m.X > Rect.Right - 72) _lock();
            else _pick();
        }

        public override void Draw(Renderer2D r, UIContext ctx)
        {
            r.RoundRect(Rect, 10, _sel ? Colors.Alpha(Colors.Blue, 0.22f) : ctx.IsHot(this) ? Colors.PanelRaised : Color.Transparent);
            r.Text(_e.Name, new RectF(Rect.X + 10, Rect.Y, Rect.W - 90, Rect.H), 14, FontWeight.ExtraBold, _e.Hidden ? Colors.InkDim : _sel ? Colors.Blue : Colors.Ink, HAlign.Left, VAlign.Middle, true);
            Icons.Draw(r, Icon.Eye, Rect.Right - 32, Rect.CenterY - 9, 18, _e.Hidden ? Colors.InkDim : Colors.Ink);
            if (_e.Hidden) r.Line(new Vector2(Rect.Right - 32, Rect.CenterY + 9), new Vector2(Rect.Right - 14, Rect.CenterY - 9), 2, Colors.Red);
            r.Circle(Rect.Right - 54, Rect.CenterY, 5, _e.Locked ? Colors.Orange : Colors.Alpha(Color.White, 0.2f));
        }
    }

    private sealed class PropSlider : UIContainer
    {
        private readonly string _label;
        private readonly Slider _slider;
        public PropSlider(string label, float v, float min, float max, Action<float> set)
        {
            _label = label;
            _slider = Add(new Slider { Min = min, Max = max, Step = 1, Value = v, Fill = Colors.Blue, TrackHeight = 8, Bounds = new RectF(0, 22, 308, 28) });
            _slider.Changed = set;
        }
        public override void Draw(Renderer2D r, UIContext ctx)
        {
            r.Text(_label, new RectF(Rect.X, Rect.Y, 200, 22), 14, FontWeight.ExtraBold, Colors.InkMuted, HAlign.Left, VAlign.Middle);
            r.Text(((int)_slider.Value).ToString(), new RectF(Rect.Right - 80, Rect.Y, 80, 22), 14, FontWeight.Black, Colors.Ink, HAlign.Right, VAlign.Middle);
            base.Draw(r, ctx);
        }
    }

    private sealed class Swatch : UIElement
    {
        private readonly Color _c;
        private readonly Func<bool> _sel;
        public Action? Clicked { get; set; }
        public override bool Interactive => true;
        public Swatch(Color c, Func<bool> sel) { _c = c; _sel = sel; }
        public override void OnClick(UIContext ctx) => Clicked?.Invoke();
        public override void Draw(Renderer2D r, UIContext ctx)
        {
            r.RoundRect(Rect, 6, _c, _sel() ? Color.White : Colors.Border, _sel() ? 3 : 2);
        }
    }
}
