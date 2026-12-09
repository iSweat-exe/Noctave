using Microsoft.Xna.Framework;
using Noctave.Engine.Gameplay;
using Noctave.Engine.Input;
using Noctave.Engine.Music;
using Noctave.Framework.Graphics;
using Noctave.Framework.Text;
using Noctave.UI.Animation;
using Noctave.UI.Components;
using Noctave.UI.Layout;
using Noctave.UI.Navigation;
using Noctave.UI.Themes;

namespace Noctave.UI.Overlays;

/// <summary>
/// Settings drawer (Ctrl + O): 230 px category rail + 534 px scrolling panel with search, as in the design.
/// Seven categories: Général, Piano MIDI, Audio, Jeu, Affichage, En ligne, Raccourcis.
/// </summary>
public sealed class SettingsOverlay : UIContainer
{
    private static readonly (string name, Icon icon)[] Categories =
    {
        ("Général", Icon.Gear), ("Piano MIDI", Icon.Piano), ("Audio", Icon.Volume), ("Jeu", Icon.Gamepad),
        ("Affichage", Icon.Monitor), ("En ligne", Icon.Globe), ("Raccourcis", Icon.Keyboard),
    };

    private readonly AppServices _app;
    private readonly UIAnimation _slide = new();
    private readonly ScrollView _scroll = new();
    private readonly TextField _search = new();
    private int _category;
    private string _query = "";
    private bool _open;
    private float _y;

    public bool IsOpen => _open;
    public Action? RecalibrateRequested { get; set; }

    public SettingsOverlay(AppServices app)
    {
        _app = app;
        Bounds = new RectF(0, Spacing.TopBarHeight, 230 + 534, 1016);
        Visible = false;
        BlocksInput = true;
        _search.Placeholder = "Tape pour rechercher";
        _search.Size = 17;
        _search.TrailingIcon = Icon.Search;
        _search.Bounds = new RectF(230 + 24 + 16, 114, 534 - 48 - 32, 48);
        _search.Changed = q => { _query = q.Trim(); Rebuild(); };
        Add(_search);
        _scroll.Bounds = new RectF(230, 188, 534, 1016 - 188);
        Add(_scroll);
        Rebuild();
    }

    public void Toggle(int? category = null)
    {
        if (category is { } c) { _category = c; Rebuild(); }
        if (_open && category is null) Close(); else Open();
    }

    public void Open()
    {
        _open = true;
        Visible = true;
        _slide.AnimateTo(1, 0.2f, EasingKind.EaseOutCubic);
    }

    public void Close()
    {
        _open = false;
        _slide.AnimateTo(0, 0.14f, EasingKind.EaseOutCubic);
        _app.SaveSettings();
    }

    public override void Update(UIContext ctx)
    {
        _slide.Update(ctx.Dt);
        if (!_open && !_slide.IsRunning) Visible = false;
        float t = _slide.Value;
        Bounds = new RectF(-(1 - t) * 780, Spacing.TopBarHeight, 764, 1016);
        base.Update(ctx);
    }

    protected override void DrawBackground(Renderer2D r, UIContext ctx)
    {
        float t = _slide.Value;
        r.Glow(Rect.Right + 6, Rect.CenterY, 28, Rect.H * 0.5f, Colors.Alpha(Color.Black, 0.35f * t), 2f);
        var rail = new RectF(Rect.X, Rect.Y, 230, Rect.H);
        r.Rect(rail, Colors.PanelDeep);
        r.Rect(new RectF(Rect.X + 230, Rect.Y, 534, Rect.H), Colors.Panel);

        for (int i = 0; i < Categories.Length; i++)
        {
            var row = new RectF(rail.X, rail.Y + 4 + i * 56, 230, 56);
            bool sel = i == _category;
            if (sel) r.Rect(row, Colors.Alpha(Colors.Blue, 0.10f));
            r.RoundRect(new RectF(row.X + 14, row.CenterY - 14, 5, 28), 3, sel ? Colors.Blue : Color.Transparent);
            Icons.Draw(r, Categories[i].icon, row.X + 36, row.CenterY - 12, 24, sel ? Colors.Blue : Colors.Ink);
            r.Text(Categories[i].name, new RectF(row.X + 72, row.Y, 150, row.H), 16, FontWeight.ExtraBold, sel ? Colors.Blue : Colors.Ink, HAlign.Left, VAlign.Middle);
        }

        float px = Rect.X + 230;
        r.Text("Réglages", new RectF(px + 24, Rect.Y + 30, 360, 48), 40, FontWeight.Black, Colors.Ink, HAlign.Left, VAlign.Middle);
        var kbd = new RectF(px + 534 - 24 - 82, Rect.Y + 42, 82, 28);
        r.RoundRect(kbd, 8, Color.Transparent, Colors.Border, 2);
        r.Text("Ctrl + O", kbd, 13, FontWeight.ExtraBold, Colors.InkMuted, HAlign.Center, VAlign.Middle);
        r.Text("Adapte Noctave à ta façon de jouer", new RectF(px + 24, Rect.Y + 78, 480, 24), 17, FontWeight.Bold, Colors.InkMuted, HAlign.Left, VAlign.Middle);
        r.RoundRect(new RectF(px + 24, Rect.Y + 114, 486, 48), 12, Colors.PanelRaised);
        r.Rect(new RectF(px, Rect.Y + 176, 534, 3), Colors.PanelDeep);
    }

    public override bool OnKeyDown(UIContext ctx, Microsoft.Xna.Framework.Input.Keys key) => false;

    public override void OnClick(UIContext ctx) { }

    public override void OnPointerDown(UIContext ctx)
    {
        var m = ctx.Mouse;
        if (m.X >= Rect.X && m.X < Rect.X + 230)
        {
            int i = (int)((m.Y - Rect.Y - 4) / 56);
            if (i >= 0 && i < Categories.Length)
            {
                _category = i;
                _query = ""; _search.Text = "";
                Rebuild();
                _scroll.ScrollTo(0, true);
            }
        }
    }

    // ---------------------------------------------------------------- content

    private void Rebuild()
    {
        _scroll.Clear();
        _y = 16;
        bool searching = _query.Length > 0;
        for (int c = 0; c < Categories.Length; c++)
        {
            if (!searching && c != _category) continue;
            var before = _scroll.Children.Count;
            int sectionStart = _scroll.Children.Count;
            float startY = _y;
            AddCategory(c, searching);
            if (searching && _scroll.Children.Count == sectionStart) _y = startY;
        }
        if (_scroll.Children.Count == 0)
            AddInfo("Aucun réglage ne correspond à cette recherche.");
        _scroll.ContentHeight = _y + 24;
    }

    private bool Matches(string text) => _query.Length == 0 || text.Contains(_query, StringComparison.OrdinalIgnoreCase);

    private void AddCategory(int c, bool showTitle)
    {
        int start = _scroll.Children.Count;
        float y0 = _y;
        if (showTitle) AddTitle(Categories[c].name);
        int afterTitle = _scroll.Children.Count;
        var s = _app.Settings;
        switch (c)
        {
            case 0:
                Sub("Actions rapides");
                Action("Lancer l’assistant de configuration", Colors.Blue, Colors.BlueShadow, Colors.BlueInk, () => { Close(); RecalibrateRequested?.Invoke(); });
                Action("Signaler un problème", Colors.Yellow, Colors.YellowShadow, Colors.YellowInk, () => _app.Toast?.Invoke("Ouvre une issue sur github.com/iSweat-exe/Noctave"));
                Action("Exporter les journaux", Colors.Orange, Colors.OrangeShadow, ColorUtil.Hex("#3a2000"), () => _app.Toast?.Invoke($"Journaux : {Noctave.Engine.Core.AppPaths.Root}"));
                Sub("Langue et heure");
                Drop("Langue", new[] { "Français", "English" }, Array.IndexOf(new[] { "Français", "English" }, s.Language), (i, v) => s.Language = v);
                Check("Heure au format 24 h", s.Use24HourClock, v => s.Use24HourClock = v);
                break;
            case 1:
                Sub("Piano");
                var devices = new List<string> { "Aucun" };
                devices.AddRange(_app.Midi.Devices.Select(d => d.Name));
                int idx = s.MidiDevice is null ? 0 : Math.Max(0, devices.IndexOf(s.MidiDevice));
                Drop("Appareil MIDI", devices, idx, (i, v) =>
                {
                    s.MidiDevice = i == 0 ? null : v;
                    if (i == 0) _app.Midi.Disconnect(); else _app.Midi.Connect(v);
                });
                string kb = _app.Piano is { } p ? $"{p.Size} touches · {p.Describe(s.Notation)}" : "Non calibré";
                Info($"Clavier détecté : {kb}");
                Action("Recalibrer le piano", Colors.Green, Colors.GreenShadow, Colors.OnGreenBright, () => { Close(); RecalibrateRequested?.Invoke(); });
                Sub("Réponse");
                Sl("Sensibilité à la vélocité", s.VelocitySensitivity, 0, 100, 1, "%", v => s.VelocitySensitivity = (int)v);
                Sl("Décalage d’entrée", s.InputOffsetMs, -100, 100, 1, " ms", v => s.InputOffsetMs = (int)v);
                break;
            case 2:
                Sub("Volumes");
                Sl("Volume général", s.MasterVolume, 0, 100, 1, "%", v => { s.MasterVolume = (int)v; _app.ApplyAudioSettings(); });
                Sl("Musique", s.MusicVolume, 0, 100, 1, "%", v => { s.MusicVolume = (int)v; _app.ApplyAudioSettings(); });
                Sl("Métronome", s.MetronomeVolume, 0, 100, 1, "%", v => { s.MetronomeVolume = (int)v; _app.ApplyAudioSettings(); });
                Check("Jouer le son du piano", s.PlayPianoSound, v => s.PlayPianoSound = v);
                break;
            case 3:
                Sub("Partition");
                Drop("Notation des notes", new[] { "Do Ré Mi", "C D E" }, s.Notation == NoteNotation.French ? 0 : 1, (i, v) => s.Notation = i == 0 ? NoteNotation.French : NoteNotation.English);
                Check("Afficher le nom des notes", s.ShowNoteNames, v => s.ShowNoteNames = v);
                Sub("Au lancement");
                Sl("Vitesse par défaut", s.DefaultSpeedPercent, 25, 200, 5, "%", v => s.DefaultSpeedPercent = (int)v);
                Drop("Mains", new[] { "Deux mains", "Main gauche", "Main droite" }, (int)s.DefaultHands, (i, v) => s.DefaultHands = (HandMode)i);
                Check("Attendre la bonne note", s.WaitForNote, v => s.WaitForNote = v);
                Check("Boucle par défaut", s.LoopByDefault, v => s.LoopByDefault = v);
                break;
            case 4:
                Sub("Fenêtre");
                Check("Plein écran", s.Fullscreen, v => { s.Fullscreen = v; _app.SaveSettings(); });
                Check("Synchronisation verticale", s.VSync, v => { s.VSync = v; _app.SaveSettings(); });
                string[] caps = { "60 FPS", "120 FPS", "144 FPS", "240 FPS", "Illimité" };
                int[] capValues = { 60, 120, 144, 240, 0 };
                Drop("Limite d’images par seconde", caps, Math.Max(0, Array.IndexOf(capValues, s.FrameRateCap)), (i, v) => { s.FrameRateCap = capValues[i]; _app.SaveSettings(); });
                Check("Afficher les FPS", s.ShowFps, v => s.ShowFps = v);
                break;
            case 5:
                Sub("Confidentialité");
                Check("Apparaître hors ligne", s.AppearOffline, v => s.AppearOffline = v);
                Check("Recevoir des invitations", s.ReceiveInvites, v => s.ReceiveInvites = v);
                Info("Les modes en ligne arrivent dans une prochaine version.");
                break;
            case 6:
                Sub("Raccourcis clavier");
                foreach (var (k, d) in new[] { ("Ctrl + O", "Ouvrir les réglages"), ("Échap", "Retour / pause"), ("Espace", "Pause pendant le jeu"),
                    ("↑ ↓", "Choisir un morceau"), ("Entrée", "Jouer"), ("F11", "Plein écran") })
                    KeyRow(k, d);
                break;
        }
        // Drop the whole category when searching and nothing matched.
        if (_query.Length > 0 && _scroll.Children.Count == afterTitle)
        {
            while (_scroll.Children.Count > start) _scroll.Remove(_scroll.Children[^1]);
            _y = y0;
        }
        else if (_query.Length == 0 || _scroll.Children.Count > afterTitle) _y += 12;
    }

    private void AddTitle(string text) => Put(new Label(text, 28, FontWeight.Black, Colors.Ink, new RectF(24, _y, 486, 36)), 36, 8);

    private void Sub(string text)
    {
        if (_query.Length > 0) return;
        _y += 12;
        Put(new Label(text, 18, FontWeight.ExtraBold, Colors.Ink, new RectF(30, _y, 480, 28)), 28, 8);
    }

    private void Put(UIElement e, float height, float gap)
    {
        e.Bounds = new RectF(e.Bounds.X, _y, e.Bounds.W, height);
        _scroll.Add(e);
        _y += height + gap;
    }

    private void Action(string label, Color fill, Color band, Color ink, Action click)
    {
        if (!Matches(label)) return;
        Put(new Button { Label = label, Style = ButtonStyle.Action(fill, band, ink), Clicked = click, Bounds = new RectF(24, 0, 486, 52) }, 52, 8);
    }

    private void Drop(string label, IReadOnlyList<string> options, int selected, Action<int, string> changed)
    {
        if (!Matches(label)) return;
        var dd = new Dropdown { Label = label, Options = options, SelectedIndex = Math.Max(0, selected), Bounds = new RectF(24, 0, 486, 64) };
        dd.Changed = (i, v) => { changed(i, v); _app.Settings.Save(); };
        Put(dd, 64, 12);
    }

    private void Check(string label, bool value, Action<bool> set)
    {
        if (!Matches(label)) return;
        var row = new ToggleRow(label, value, v => { set(v); _app.Settings.Save(); }) { Bounds = new RectF(24, 0, 486, 56) };
        Put(row, 56, 4);
    }

    private void Sl(string label, float value, float min, float max, float step, string unit, Action<float> set)
    {
        if (!Matches(label)) return;
        var row = new SliderRow(label, value, min, max, step, unit, set) { Bounds = new RectF(24, 0, 486, 68) };
        Put(row, 68, 4);
    }

    private void Info(string text) { if (_query.Length == 0) Put(new Label(text, 15, FontWeight.Bold, Colors.InkMuted, new RectF(30, 0, 470, 44)) { MaxLines = 2 }, 44, 4); }
    private void AddInfo(string text) => Put(new Label(text, 16, FontWeight.Bold, Colors.InkMuted, new RectF(30, 0, 470, 30)), 30, 4);

    private void KeyRow(string key, string desc)
    {
        if (!Matches(desc) && !Matches(key)) return;
        Put(new KeyRowElement(key, desc) { Bounds = new RectF(24, 0, 486, 44) }, 44, 4);
    }

    // ---------------------------------------------------------------- row elements

    private sealed class ToggleRow : UIContainer
    {
        private readonly string _label;
        public ToggleRow(string label, bool value, Action<bool> changed)
        {
            _label = label;
            Add(new Toggle { Value = value, Changed = changed, Bounds = new RectF(486 - 60, 6, 60, 44) });
        }
        public override void Draw(Renderer2D r, UIContext ctx)
        {
            r.Text(_label, new RectF(Rect.X + 6, Rect.Y, 400, Rect.H), 17, FontWeight.ExtraBold, Colors.Ink, HAlign.Left, VAlign.Middle, true);
            base.Draw(r, ctx);
        }
    }

    private sealed class SliderRow : UIContainer
    {
        private readonly string _label, _unit;
        private readonly Slider _slider;
        public SliderRow(string label, float value, float min, float max, float step, string unit, Action<float> changed)
        {
            _label = label; _unit = unit;
            _slider = Add(new Slider { Min = min, Max = max, Step = step, Value = value, Fill = Colors.Blue, Bounds = new RectF(0, 30, 486, 36) });
            _slider.Changed = changed;
        }
        public override void Draw(Renderer2D r, UIContext ctx)
        {
            r.Text(_label, new RectF(Rect.X + 6, Rect.Y, 360, 28), 17, FontWeight.ExtraBold, Colors.Ink, HAlign.Left, VAlign.Middle, true);
            r.Text($"{(int)_slider.Value}{_unit}", new RectF(Rect.Right - 120, Rect.Y, 120, 28), 17, FontWeight.Black, Colors.BlueLight, HAlign.Right, VAlign.Middle);
            base.Draw(r, ctx);
        }
    }

    private sealed class KeyRowElement : UIElement
    {
        private readonly string _key, _desc;
        public KeyRowElement(string key, string desc) { _key = key; _desc = desc; }
        public override void Draw(Renderer2D r, UIContext ctx)
        {
            float w = r.MeasureText(_key, 14, FontWeight.ExtraBold) + 24;
            var k = new RectF(Rect.X + 6, Rect.CenterY - 15, w, 30);
            r.RoundRect(k, 8, Color.Transparent, Colors.Border, 2);
            r.Text(_key, k, 14, FontWeight.ExtraBold, Colors.Ink, HAlign.Center, VAlign.Middle);
            r.Text(_desc, new RectF(k.Right + 16, Rect.Y, Rect.W - w - 40, Rect.H), 16, FontWeight.Bold, Colors.InkMuted, HAlign.Left, VAlign.Middle, true);
        }
    }
}
