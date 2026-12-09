using Microsoft.Xna.Framework;
using Noctave.Engine.Skins;
using Noctave.Framework.Graphics;
using Noctave.Framework.Text;
using Noctave.UI.Components;
using Noctave.UI.Layout;
using Noctave.UI.Navigation;
using Noctave.UI.Themes;

namespace Noctave.UI.Screens;

/// <summary>"Éditeur de skins": own top bar, skin / element lists, live preview canvas, inspector and colour palette.</summary>
public sealed class SkinsScreen : MenuScreen
{
    private static readonly string[] HandColors = { "#89e219", "#1cb0f6", "#ffc800", "#ff9600", "#ff4b4b", "#ce82ff", "#ffffff" };
    private static readonly string[] BgColors = { "#1b242d", "#0d1217", "#26323d", "#1a1530", "#0f2430", "#14261a", "#2b1418" };
    private static readonly Color Chip = ColorUtil.Hex("#37464f");
    private static readonly Color Selected = ColorUtil.Hex("#12384c");
    private static readonly Color Caption = ColorUtil.Hex("#8fa3b0");

    private SkinDefinition _edit;
    private readonly SkinCanvas _canvas;
    private readonly UIContainer _side = new();
    private readonly UIContainer _props = new();
    private readonly TextField _name = new();
    private readonly Button _magnet;
    private bool _dirty;

    public SkinsScreen(AppServices app) : base(app, "skins")
    {
        _edit = app.CurrentSkin.Clone();
        _canvas = new SkinCanvas { Bounds = new RectF(316, 88, 1248, 702), Skin = _edit };
        _canvas.Edited = () => { _dirty = true; };
        _canvas.SelectionChanged = _ => { BuildProps(); BuildSide(); };
        Root.Content.Add(_canvas);
        _side.Bounds = new RectF(0, 0, 300, 1080);
        _props.Bounds = new RectF(1580, 0, 340, 1080);
        Root.Content.Add(_side);
        Root.Content.Add(_props);

        // ---- top bar
        Root.Content.Add(new Button
        {
            Label = "Accueil", Icon = Icon.ChevronLeft,
            Style = new ButtonStyle { Fill = Colors.Red, Band = Colors.RedShadow, BandHeight = 4, Ink = ColorUtil.Hex("#2b0000"), Radius = 12, LabelSize = 15, IconSize = 16, Gap = 10, Content = ButtonContent.Horizontal },
            Bounds = new RectF(20, 14, 111, 44), Clicked = () => Manager?.Pop(),
        });
        Root.Content.Add(new Button { Label = "En jeu", Style = Segment(true), Bounds = new RectF(377, 17, 120, 38) });
        Root.Content.Add(new Button { Label = "Accueil", Style = Segment(false), Bounds = new RectF(503, 17, 120, 38), Clicked = () => Toast("Édition de l’écran d’accueil : bientôt disponible") });
        Root.Content.Add(new Button { Icon = Icon.Repeat, Style = ChipStyle(), Bounds = new RectF(1503, 14, 48, 44), Disabled = true });
        Root.Content.Add(new Button { Icon = Icon.Repeat, Style = ChipStyle(), Bounds = new RectF(1567, 14, 48, 44), Disabled = true });
        Root.Content.Add(new Button
        {
            Label = "Aperçu", Icon = Icon.Play,
            Style = new ButtonStyle { Fill = Colors.Blue, Band = Colors.BlueShadow, BandHeight = 4, Ink = Colors.BlueInk, Radius = 12, LabelSize = 15, IconSize = 16, Gap = 10, Content = ButtonContent.Horizontal },
            Bounds = new RectF(1631, 14, 112, 44), Clicked = () => Toast("Aperçu : lance un morceau pour voir ce skin en jeu"),
        });
        Root.Content.Add(new Button
        {
            Label = "Enregistrer", Icon = Icon.Download,
            Style = new ButtonStyle { Fill = Colors.Green, Band = Colors.GreenShadow, BandHeight = 4, Ink = Colors.OnGreenBright, Radius = 12, LabelSize = 15, IconSize = 16, Gap = 10, Content = ButtonContent.Horizontal },
            Bounds = new RectF(1758, 14, 142, 44), Clicked = SaveCurrent,
        });

        // ---- toolbar under the canvas
        _magnet = Root.Content.Add(new Button
        {
            Label = "Magnétisme : 10 px", Style = new ButtonStyle { Fill = Colors.Blue, Band = Colors.BlueShadow, BandHeight = 4, Ink = Colors.BlueInk, Radius = 12, LabelSize = 14, Content = ButtonContent.Horizontal },
            Bounds = new RectF(316, 804, 190, 40),
        });
        _magnet.Clicked = () =>
        {
            _canvas.Magnet = !_canvas.Magnet;
            _magnet.Label = _canvas.Magnet ? "Magnétisme : 10 px" : "Magnétisme : off";
            _magnet.FillOverride = _canvas.Magnet ? null : Chip;
            _magnet.InkOverride = _canvas.Magnet ? null : Colors.Ink;
        };
        Root.Content.Add(new Button
        {
            Label = "Réinitialiser la disposition", Icon = Icon.Repeat, Style = ChipStyle(15, 18),
            Bounds = new RectF(518, 802, 250, 44),
            Clicked = () => { if (IsDefault) { Toast("Le skin par défaut est en lecture seule : duplique-le."); return; } _edit.Game = SkinFactory.DefaultGame(); _canvas.Selected = null; _dirty = true; BuildSide(); BuildProps(); },
        });

        // ---- palette panel
        AddSwatches(338, 902, () => _edit.Theme.Right, v => _edit.Theme.Right = v, HandColors);
        AddSwatches(749, 902, () => _edit.Theme.Left, v => _edit.Theme.Left = v, HandColors);
        AddSwatches(1159, 902, () => _edit.Theme.Line, v => _edit.Theme.Line = v, HandColors);
        AddSwatches(338, 992, () => _edit.Theme.Bg, v => _edit.Theme.Bg = v, BgColors);
        AddSegments(749, 992, new[] { "Carré", "Doux", "Rond" }, new[] { "Carré", "Doux", "Rond" }, () => _edit.Theme.Radius, v => _edit.Theme.Radius = v);
        AddSegments(1159, 992, new[] { "Aucune", "Légères", "Fortes" }, new[] { "Aucune", "Légères", "Intenses" }, () => _edit.Theme.Sparks, v => _edit.Theme.Sparks = v);

        BuildSide();
        BuildProps();
        UpdateReadOnly();
    }

    private static ButtonStyle Segment(bool on) => new()
    {
        Fill = on ? Colors.Blue : Color.Transparent, Band = Color.Transparent, BandHeight = 0, Ink = on ? Colors.BlueInk : Colors.Ink, Radius = 10, LabelSize = 15, Content = ButtonContent.Horizontal,
        FlatHover = !on,
    };

    private static ButtonStyle ChipStyle(float label = 15, float icon = 20) => new()
    {
        Fill = Chip, Band = Colors.Alpha(Color.Black, 0.18f), BandHeight = 4, Ink = Colors.Ink, Radius = 12, LabelSize = label, IconSize = icon, Gap = 10, Content = ButtonContent.Horizontal,
    };

    private void AddSwatches(float x, float y, Func<string> get, Action<string> set, string[] colors)
    {
        for (int i = 0; i < colors.Length; i++)
        {
            string hex = colors[i];
            Root.Content.Add(new Swatch(ColorUtil.Hex(hex), () => string.Equals(get(), hex, StringComparison.OrdinalIgnoreCase))
            {
                Bounds = new RectF(x + i * 44, y, 34, 34),
                Clicked = () => { if (!IsDefault) { set(hex); _dirty = true; } else Toast("Le skin par défaut est en lecture seule : duplique-le."); },
            });
        }
    }

    private void AddSegments(float x, float y, string[] labels, string[] values, Func<string> get, Action<string> set)
    {
        for (int i = 0; i < labels.Length; i++)
        {
            string label = labels[i], value = values[i];
            Root.Content.Add(new Seg(label, () => get() == value)
            {
                Bounds = new RectF(x + i * 110, y, 104, 36),
                Clicked = () => { if (!IsDefault) { set(value); _dirty = true; } else Toast("Le skin par défaut est en lecture seule : duplique-le."); },
            });
        }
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
        if (IsDefault) { Toast("Le skin par défaut ne peut pas être supprimé."); return; }
        App.Skins.Skins.RemoveAll(s => s.Id == _edit.Id);
        App.Skins.Save();
        Select(App.Skins.Skins[0]);
    }

    // ----------------------------------------------------------- left panel

    private void BuildSide()
    {
        _side.Clear();
        _side.Add(new Label("MES SKINS", 13, FontWeight.Black, Caption, new RectF(16, 88, 268, 18)));
        float y = 116;
        foreach (var skin in App.Skins.Skins.Take(4))
        {
            var s = skin;
            _side.Add(new SkinRow(s.Name, s.Id == _edit.Id, () => Select(s)) { Bounds = new RectF(16, y, 258, 40) });
            y += 44;
        }
        y += 6;
        _name.Text = _edit.Name;
        _name.Size = 15;
        _name.Bounds = new RectF(30, y, 240, 40);
        _name.Changed = t => { if (!IsDefault) { _edit.Name = t; _dirty = true; } };
        _side.Add(new Panel { Bounds = new RectF(16, y, 268, 40), Fill = Colors.TopBar, Border = Chip, BorderWidth = 2, Radius = 10 });
        _side.Add(_name);
        y += 50;
        var chip = ChipStyle(15, 20);
        _side.Add(new Button { Label = "Nouveau", Icon = Icon.Star, Style = chip, Bounds = new RectF(16, y, 104, 44), Clicked = NewSkin });
        _side.Add(new Button { Icon = Icon.Copy, Style = chip, Bounds = new RectF(128, y, 48, 44), Clicked = Duplicate });
        var del = ChipStyle(14, 18);
        _side.Add(new Button { Label = "Supprimer", Style = del, Bounds = new RectF(184, y, 100, 44), Clicked = Delete });

        _side.Add(new Label("ÉLÉMENTS", 13, FontWeight.Black, Caption, new RectF(16, 364, 268, 18)));
        var list = new ScrollView { Bounds = new RectF(16, 394, 268, 580) };
        float ly = 0;
        foreach (var e in _edit.Game)
        {
            var el = e;
            bool sel = _canvas.Selected == el;
            list.Add(new ElementRow(el, sel, () => { _canvas.Selected = el; BuildProps(); BuildSide(); },
                () => { if (!IsDefault) { el.Hidden = !el.Hidden; _dirty = true; BuildSide(); } },
                () => { if (!IsDefault) { _edit.Game.Remove(el); if (_canvas.Selected == el) _canvas.Selected = null; _dirty = true; BuildSide(); BuildProps(); } })
            { Bounds = new RectF(0, ly, 258, 34) });
            ly += 37;
        }
        list.ContentHeight = ly;
        _side.Add(list);

        _side.Add(new Label("AJOUTER", 13, FontWeight.Black, Caption, new RectF(16, 982, 268, 18)));
        float ax = 16;
        foreach (var (label, w) in new[] { ("Texte", 84f), ("Forme", 88f), ("Image", 80f) })
        {
            _side.Add(new Button { Label = label, Style = ChipStyle(15, 18), Bounds = new RectF(ax, 1010, w, 44), Clicked = () => Toast("Éléments personnalisés : bientôt disponibles") });
            ax += w + 4;
        }
    }

    private void NewSkin()
    {
        var skin = SkinFactory.CreateDefault();
        skin.Id = "s" + DateTime.UtcNow.Ticks.ToString("x");
        skin.Name = "Nouveau skin";
        App.Skins.Skins.Add(skin);
        Select(skin);
        SaveCurrent();
    }

    // ----------------------------------------------------------- inspector

    private void BuildProps()
    {
        _props.Clear();
        const float x = 18, w = 304;
        _props.Add(new Label("PROPRIÉTÉS", 13, FontWeight.Black, Caption, new RectF(x, 88, w, 18)));
        var e = _canvas.Selected;
        if (IsDefault)
            _props.Add(new Label("Skin par défaut : lecture seule. Duplique-le pour le modifier.", 13, FontWeight.ExtraBold, Colors.Orange, new RectF(x, 900, w, 40)) { MaxLines = 2 });
        if (e is null)
        {
            _props.Add(new Label("Sélectionne un élément sur l’aperçu ou dans la liste pour modifier sa position, sa taille et son style.", 14, FontWeight.ExtraBold, Colors.InkMuted, new RectF(x, 118, w, 80)) { MaxLines = 4 });
            return;
        }
        _props.Add(new Label(e.Name, 22, FontWeight.Black, Colors.Ink, new RectF(x, 118, w, 30)));
        NumField("X", e.X, x, 160, v => e.X = v);
        NumField("Y", e.Y, x + 158, 160, v => e.Y = v);
        NumField("Largeur", e.W, x, 232, v => e.W = MathF.Max(8, v));
        NumField("Hauteur", e.H, x + 158, 232, v => e.H = MathF.Max(4, v));
        Slide("Taille", e.S, 20, 250, " %", 306, v => e.S = v);
        Slide("Rotation", e.R, -180, 180, "°", 364, v => e.R = v);
        Slide("Opacité", e.O, 0, 100, " %", 422, v => e.O = v);

        var chip = ChipStyle(15, 18);
        chip.Band = Colors.Alpha(Color.Black, 0.2f);
        Act("Centrer ↔", x, 480, () => e.X = MathF.Round((1920 - e.W) / 2f));
        Act("Centrer ↕", x + 156, 480, () => e.Y = MathF.Round((1080 - e.H) / 2f));
        Act("Devant", x, 532, () => { _edit.Game.Remove(e); _edit.Game.Add(e); BuildSide(); });
        Act("Derrière", x + 156, 532, () => { _edit.Game.Remove(e); _edit.Game.Insert(0, e); BuildSide(); });
        Act(e.Locked ? "Déverrouiller" : "Verrouiller", x, 584, () => { e.Locked = !e.Locked; BuildProps(); });
        Act("Dupliquer", x + 156, 584, () =>
        {
            var copy = e.Clone();
            copy.Id = e.Id + "_" + DateTime.UtcNow.Ticks.ToString("x");
            copy.X += 20; copy.Y += 20;
            _edit.Game.Add(copy);
            _canvas.Selected = copy;
            BuildSide(); BuildProps();
        }, Icon.Copy);
        _props.Add(new Button
        {
            Label = "Supprimer l’élément", Icon = Icon.Trash,
            Style = new ButtonStyle { Fill = Colors.RedSoft, Band = Colors.RedShadow, BandHeight = 4, Ink = ColorUtil.Hex("#3d0808"), Radius = 12, LabelSize = 15, IconSize = 18, Gap = 10, Content = ButtonContent.Horizontal },
            Bounds = new RectF(x, 640, w, 44),
            Clicked = () => { if (IsDefault) return; _edit.Game.Remove(e); _canvas.Selected = null; _dirty = true; BuildSide(); BuildProps(); },
        });
    }

    private void Act(string label, float x, float y, Action act, Icon? icon = null)
    {
        _props.Add(new Button
        {
            Label = label, Icon = icon, Style = ChipStyle(15, 18), Bounds = new RectF(x, y, 148, 44),
            Clicked = () => { if (IsDefault) { Toast("Le skin par défaut est en lecture seule : duplique-le."); return; } act(); _dirty = true; BuildProps(); },
        });
    }

    private void NumField(string label, float value, float x, float y, Action<float> set)
    {
        _props.Add(new Label(label, 13, FontWeight.ExtraBold, Colors.InkDim, new RectF(x, y, 146, 18)));
        _props.Add(new Panel { Bounds = new RectF(x, y + 22, 146, 40), Fill = Colors.TopBar, Border = Chip, BorderWidth = 2, Radius = 10 });
        var tf = new TextField { Size = 16, Text = ((int)MathF.Round(value)).ToString(), Bounds = new RectF(x + 14, y + 22, 122, 40), MaxLength = 5 };
        tf.Changed = t =>
        {
            if (IsDefault) return;
            if (float.TryParse(t, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float v)) { set(v); _dirty = true; }
        };
        _props.Add(tf);
    }

    private void Slide(string label, float value, float min, float max, string unit, float y, Action<float> set)
    {
        _props.Add(new PropSlider(label, value, min, max, unit, v => { if (!IsDefault) { set(v); _dirty = true; } }) { Bounds = new RectF(18, y, 304, 52) });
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
            if (input.Pressed(Microsoft.Xna.Framework.Input.Keys.Delete)) { _edit.Game.Remove(e); _canvas.Selected = null; _dirty = true; BuildSide(); BuildProps(); }
            if (moved) { _dirty = true; BuildProps(); }
        }
        if (input.Ctrl && input.Pressed(Microsoft.Xna.Framework.Input.Keys.S)) SaveCurrent();
        // Keep the inspector in sync while dragging on the canvas.
        if (_canvas.Selected is not null && input.LeftDown && ctx.Active == _canvas) _syncTimer = 0.05f;
        if (_syncTimer > 0 && (_syncTimer -= ctx.Dt) <= 0) BuildProps();
        base.Update(ctx);
    }

    private float _syncTimer;

    public override void Draw(Renderer2D r, UIContext ctx)
    {
        r.Rect(new RectF(0, 0, 1920, 1080), Colors.Background);
        r.Rect(new RectF(0, 72, 300, 1008), Colors.Panel);
        r.Rect(new RectF(1580, 72, 340, 1008), Colors.Panel);
        r.Rect(new RectF(0, 0, 1920, 72), Colors.TopBar);
        r.Text("Éditeur de skins", new RectF(147, 20, 220, 32), 24, FontWeight.Black, Colors.Ink, HAlign.Left, VAlign.Middle);
        r.RoundRect(new RectF(372, 12, 256, 48), 14, Colors.Background);
        // Selected-pill sits under the "En jeu" button
        r.RoundRect(new RectF(377, 17, 120, 38), 10, Colors.Blue);
        r.Text("Glisser : déplacer · Carré bleu : taille · Rond jaune : rotation · Flèches : 1 px (Maj : 10) · Suppr · Ctrl + D", new RectF(780, 806, 784, 18 + 22), 13, FontWeight.ExtraBold, ColorUtil.Hex("#afc0cb"), HAlign.Right, VAlign.Middle, true);

        // Palette panel
        r.RoundRect(new RectF(316, 858, 1248, 206), 16, Colors.Panel);
        foreach (var (label, px, py) in new[] { ("MAIN DROITE", 338f, 876f), ("MAIN GAUCHE", 749f, 876f), ("LIGNE DE FRAPPE", 1159f, 876f), ("FOND", 338f, 966f), ("FORME DES NOTES", 749f, 966f), ("ÉTINCELLES", 1159f, 966f) })
            r.Text(label, new RectF(px, py, 300, 18), 13, FontWeight.Black, Caption, HAlign.Left, VAlign.Middle);

        base.Draw(r, ctx);
        if (ToastText.Length > 0 && ToastAlpha > 0)
        {
            r.PushOpacity(ToastAlpha);
            var box = new RectF(660, 760, 600, 44);
            r.RoundRect(box, 14, Colors.TopBar, Colors.Border, 2);
            r.Text(ToastText, box, 16, FontWeight.ExtraBold, Colors.Ink, HAlign.Center, VAlign.Middle);
            r.PopOpacity();
        }
    }

    // ----------------------------------------------------------- small elements

    private sealed class SkinRow : UIElement
    {
        private readonly string _name;
        private readonly bool _sel;
        private readonly Action _pick;
        public override bool Interactive => true;
        public SkinRow(string name, bool sel, Action pick) { _name = name; _sel = sel; _pick = pick; }
        public override void OnClick(UIContext ctx) => _pick();
        public override void Draw(Renderer2D r, UIContext ctx)
        {
            r.RoundRect(Rect, 10, _sel ? Selected : ctx.IsHot(this) ? Colors.Alpha(Color.White, 0.04f) : Color.Transparent, _sel ? Colors.Blue : Chip, 2);
            r.Circle(Rect.X + 20, Rect.CenterY, 6, Colors.GreenBright);
            r.Text(_name, new RectF(Rect.X + 36, Rect.Y, Rect.W - 46, Rect.H), 15, FontWeight.Black, Colors.Ink, HAlign.Left, VAlign.Middle, true);
        }
    }

    private sealed class ElementRow : UIElement
    {
        private readonly SkinElement _e;
        private readonly bool _sel;
        private readonly Action _pick, _hide, _delete;
        public override bool Interactive => true;
        public ElementRow(SkinElement e, bool sel, Action pick, Action hide, Action delete) { _e = e; _sel = sel; _pick = pick; _hide = hide; _delete = delete; }

        public override void OnClick(UIContext ctx)
        {
            var m = ctx.Mouse;
            if (m.X > Rect.Right - 34) _delete();
            else if (m.X > Rect.Right - 70) _hide();
            else _pick();
        }

        public override void Draw(Renderer2D r, UIContext ctx)
        {
            r.RoundRect(Rect, 10, _sel ? Selected : ctx.IsHot(this) ? Colors.Alpha(Color.White, 0.04f) : Color.Transparent);
            r.Text(_e.Name, new RectF(Rect.X + 10, Rect.Y, Rect.W - 90, Rect.H), 14, FontWeight.ExtraBold, _e.Hidden ? Colors.InkDim : Colors.Ink, HAlign.Left, VAlign.Middle, true);
            Icons.Draw(r, Icon.Eye, Rect.Right - 62, Rect.CenterY - 9, 18, _e.Hidden ? Colors.InkDim : Colors.Ink);
            if (_e.Hidden) r.Line(new Vector2(Rect.Right - 62, Rect.CenterY + 9), new Vector2(Rect.Right - 44, Rect.CenterY - 9), 2, Colors.Red);
            Icons.Draw(r, Icon.Trash, Rect.Right - 30, Rect.CenterY - 8, 16, Colors.RedSoft);
        }
    }

    private sealed class PropSlider : UIContainer
    {
        private readonly string _label, _unit;
        private readonly Slider _slider;
        public PropSlider(string label, float v, float min, float max, string unit, Action<float> set)
        {
            _label = label; _unit = unit;
            _slider = Add(new Slider { Min = min, Max = max, Step = 1, Value = v, Fill = Colors.Blue, TrackHeight = 8, Bounds = new RectF(0, 22, 304, 28) });
            _slider.Changed = set;
        }
        public override void Draw(Renderer2D r, UIContext ctx)
        {
            r.Text(_label, new RectF(Rect.X, Rect.Y, 200, 18), 13, FontWeight.ExtraBold, Colors.InkDim, HAlign.Left, VAlign.Middle);
            r.Text($"{(int)_slider.Value}{_unit}", new RectF(Rect.Right - 80, Rect.Y, 80, 18), 13, FontWeight.ExtraBold, Colors.Ink, HAlign.Right, VAlign.Middle);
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
        public override void Draw(Renderer2D r, UIContext ctx) =>
            r.RoundRect(Rect, 10, _c, _sel() ? Color.White : Chip, 3);
    }

    private sealed class Seg : UIElement
    {
        private readonly string _label;
        private readonly Func<bool> _sel;
        public Action? Clicked { get; set; }
        public override bool Interactive => true;
        public Seg(string label, Func<bool> sel) { _label = label; _sel = sel; }
        public override void OnClick(UIContext ctx) => Clicked?.Invoke();
        public override void Draw(Renderer2D r, UIContext ctx)
        {
            bool on = _sel();
            r.RoundRect(Rect, 10, on ? Colors.Blue : Chip);
            r.Text(_label, Rect, 14, FontWeight.Black, on ? Colors.BlueInk : Colors.Ink, HAlign.Center, VAlign.Middle);
        }
    }
}
