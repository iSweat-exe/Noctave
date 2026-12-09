using Microsoft.Xna.Framework;
using Noctave.Engine.Input;
using Noctave.Framework.Graphics;
using Noctave.Framework.Text;
using Noctave.UI.Animation;
using Noctave.UI.Layout;
using Noctave.UI.Navigation;
using Noctave.UI.Themes;

namespace Noctave.UI.Components;

/// <summary>Top bar: shortcuts on the left, sections centred, MIDI chip, player badge and clock on the right.</summary>
public sealed class NavigationBar : UIContainer
{
    private readonly AppServices _app;
    private readonly NavButton _settings, _home, _train, _songs, _ranked, _skins, _friends;
    private readonly MidiChip _midi;

    public Action? OpenSettings { get; set; }
    public Action? GoHome { get; set; }
    public Action? GoTrain { get; set; }
    public Action? GoSongs { get; set; }
    public Action? GoRanked { get; set; }
    public Action? GoSkins { get; set; }
    public Action? GoFriends { get; set; }
    public Action? OpenMidi { get; set; }

    public string Active { get; set; } = "";
    public bool SettingsOpen { get; set; }

    public NavigationBar(AppServices app)
    {
        _app = app;
        Bounds = new RectF(0, 0, Renderer2D.DesignWidth, Spacing.TopBarHeight);
        _settings = Add(new NavButton(Icon.Gear, "Réglages (Ctrl + O)") { Bounds = new RectF(16, 0, 56, 64) });
        _home = Add(new NavButton(Icon.Home, "Accueil") { Bounds = new RectF(72, 0, 56, 64) });
        float cx = Renderer2D.DesignWidth / 2f - 140;
        _train = Add(new NavButton(Icon.Target, "Entraînement") { Bounds = new RectF(cx, 0, 56, 64) });
        _songs = Add(new NavButton(Icon.Note, "Musiques") { Bounds = new RectF(cx + 56, 0, 56, 64) });
        _ranked = Add(new NavButton(Icon.Trophy, "Classement") { Bounds = new RectF(cx + 112, 0, 56, 64) });
        _skins = Add(new NavButton(Icon.Palette, "Skins") { Bounds = new RectF(cx + 168, 0, 56, 64) });
        _friends = Add(new NavButton(Icon.Users, "Amis") { Bounds = new RectF(cx + 224, 0, 56, 64) });
        _midi = Add(new MidiChip(app) { Bounds = new RectF(1920 - 24 - 104 - 24 - 150 - 24 - 44, 10, 44, 44) });
        _settings.Clicked = () => OpenSettings?.Invoke();
        _home.Clicked = () => GoHome?.Invoke();
        _train.Clicked = () => GoTrain?.Invoke();
        _songs.Clicked = () => GoSongs?.Invoke();
        _ranked.Clicked = () => GoRanked?.Invoke();
        _skins.Clicked = () => GoSkins?.Invoke();
        _friends.Clicked = () => GoFriends?.Invoke();
        _midi.Clicked = () => OpenMidi?.Invoke();
    }

    public override void Update(UIContext ctx)
    {
        _settings.Selected = SettingsOpen;
        _home.Selected = Active == "home";
        _train.Selected = Active == "train";
        _songs.Selected = Active == "songs";
        _ranked.Selected = Active == "ranked";
        _skins.Selected = Active == "skins";
        _friends.Selected = Active == "friends";
        base.Update(ctx);
    }

    protected override void DrawBackground(Renderer2D r, UIContext ctx) => r.Rect(Rect, Colors.TopBar);

    public override void Draw(Renderer2D r, UIContext ctx)
    {
        base.Draw(r, ctx);
        // Player badge + clock
        float right = Rect.Right - 24;
        string time = (_app.Settings.Use24HourClock ? DateTime.Now.ToString("HH:mm") : DateTime.Now.ToString("h:mm tt"));
        r.Text(time, new RectF(right - 104, 0, 104, 64), 20, FontWeight.Black, Colors.Ink, HAlign.Right, VAlign.Middle);
        float bx = right - 104 - 24 - 150;
        r.RoundRect(new RectF(bx, 12, 40, 40), 12, Colors.Blue);
        r.Text(_app.PlayerName, new RectF(bx + 52, 12, 100, 22), 16, FontWeight.ExtraBold, Colors.Ink, HAlign.Left, VAlign.Middle, true);
        r.Text(_app.PlayerRank, new RectF(bx + 52, 32, 100, 20), 13, FontWeight.ExtraBold, Colors.InkMuted, HAlign.Left, VAlign.Middle, true);
    }

    private sealed class NavButton : UIElement
    {
        private readonly UIAnimation _hover = new();
        private readonly Icon _icon;
        public bool Selected { get; set; }
        public Action? Clicked { get; set; }
        public override bool Interactive => true;

        public NavButton(Icon icon, string tooltip) { _icon = icon; Tooltip = tooltip; }

        public override void Update(UIContext ctx)
        {
            _hover.AnimateTo(ctx.IsHot(this) ? 1 : 0, 0.08f);
            _hover.Update(ctx.Dt);
        }

        public override void OnClick(UIContext ctx) => Clicked?.Invoke();

        public override void Draw(Renderer2D r, UIContext ctx)
        {
            if (Selected) r.Rect(Rect, Colors.PanelRaised);
            else if (_hover.Value > 0.01f) r.Rect(Rect, Colors.Alpha(Color.White, 0.07f * _hover.Value));
            if (Selected) r.Rect(new RectF(Rect.X, Rect.Bottom - 4, Rect.W, 4), Colors.Blue);
            Icons.Draw(r, _icon, Rect.CenterX - 13, Rect.CenterY - 13, 26, Colors.Ink);
        }
    }

    private sealed class MidiChip : UIElement
    {
        private readonly AppServices _app;
        public Action? Clicked { get; set; }
        public override bool Interactive => true;

        public MidiChip(AppServices app)
        {
            _app = app;
            Tooltip = "Piano MIDI";
        }

        public override void OnClick(UIContext ctx) => Clicked?.Invoke();

        public override void Draw(Renderer2D r, UIContext ctx)
        {
            bool connected = _app.Midi.State == MidiConnectionState.Connected;
            Tooltip = connected ? $"Piano MIDI : {_app.Midi.DeviceName}" : "Piano MIDI : non connecté";
            r.RoundRect(Rect, 12, ctx.IsHot(this) ? Colors.PanelRaised.Alpha(1f) : Colors.PanelRaised, Colors.Border, 2);
            Icons.Draw(r, Icon.Piano, Rect.CenterX - 11, Rect.CenterY - 11, 22, Colors.Ink);
            r.Circle(Rect.Right - 2, Rect.Y + 2, 6, Colors.TopBar);
            r.Circle(Rect.Right - 2, Rect.Y + 2, 4.2f, connected ? Colors.Green : Colors.Red);
        }
    }
}
