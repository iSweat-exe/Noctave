using Microsoft.Xna.Framework;
using Noctave.Framework.Graphics;
using Noctave.Framework.Text;
using Noctave.UI.Components;
using Noctave.UI.Layout;
using Noctave.UI.Navigation;
using Noctave.UI.Themes;

namespace Noctave.UI.Screens;

/// <summary>"Accueil": decorative falling notes + piano band, big skewed tiles (main / training / ranked submenus) and the skin shortcut.</summary>
public sealed class HomeScreen : MenuScreen
{
    private enum Menu { Main, Train, Ranked }

    private readonly UIContainer _band = new();
    private readonly Button _skin;
    private Menu _menu = Menu.Main;
    private float _anim;

    public HomeScreen(AppServices app) : base(app, "home")
    {
        Root.Content.Add(_band);
        _band.Bounds = new RectF(0, 490, 1920, 200);
        _skin = Root.Content.Add(new Button
        {
            Label = "Personnaliser mon skin", Icon = Icon.Palette,
            Style = ButtonStyle.Pill(Colors.Purple, Colors.PurpleShadow, Colors.PurpleInk),
            Bounds = new RectF(0, 730, 0, 60),
            Clicked = () => Manager?.Push(Factory.Skins()),
        });
        AttachChrome();
        BuildMenu();
    }

    public void ShowTrain() { _menu = Menu.Train; BuildMenu(); }

    private void BuildMenu()
    {
        _band.Clear();
        var items = new List<(string label, string? sub, Icon icon, Color fill, Color band, Color ink, float w, Action act)>();
        var skinOk = true;
        switch (_menu)
        {
            case Menu.Main:
                items.Add(("Réglages", null, Icon.Gear, Colors.Tile, Colors.TileShadow, Colors.Ink, 190, () => Settings.Toggle()));
                items.Add(("Entraînement", "En solo", Icon.Target, Colors.Green, Colors.GreenShadow, Colors.OnGreenBright, 340, () => { _menu = Menu.Train; BuildMenu(); }));
                items.Add(("Ranked", "En ligne", Icon.Trophy, Colors.Yellow, Colors.YellowShadow, Colors.YellowInk, 340, () => { _menu = Menu.Ranked; BuildMenu(); }));
                items.Add(("Quitter", null, Icon.Close, Colors.Red, Colors.RedShadow, ColorUtil.Hex("#2b0505"), 200, () => App.Quit?.Invoke()));
                break;
            case Menu.Train:
                items.Add(("Retour", null, Icon.ChevronLeft, Colors.Tile, Colors.TileShadow, Colors.Ink, 190, () => { _menu = Menu.Main; BuildMenu(); }));
                items.Add(("Bases", "Apprendre", Icon.Star, Colors.Green, Colors.GreenShadow, Colors.OnGreenBright, 230, () => Toast("Leçons : bientôt disponibles")));
                items.Add(("Musiques", "Jouer", Icon.Note, Colors.Blue, Colors.BlueShadow, Colors.BlueInk, 230, () => Manager?.Push(Factory.Songs())));
                items.Add(("Rythme", "Exercices", Icon.Clock, Colors.Orange, Colors.OrangeShadow, ColorUtil.Hex("#3a2000"), 230, () => Toast("Exercices de rythme : bientôt disponibles")));
                items.Add(("Notes", "Les nommer", Icon.Piano, Colors.Purple, Colors.PurpleShadow, Colors.PurpleInk, 230, () => Toast("Lecture de notes : bientôt disponible")));
                break;
            case Menu.Ranked:
                items.Add(("Retour", null, Icon.ChevronLeft, Colors.Tile, Colors.TileShadow, Colors.Ink, 190, () => { _menu = Menu.Main; BuildMenu(); }));
                items.Add(("Classement", "Ta position", Icon.Trophy, Colors.Yellow, Colors.YellowShadow, Colors.YellowInk, 340, () => Toast("Classement en ligne : bientôt disponible")));
                items.Add(("Versus", "Duel en ligne", Icon.Users, Colors.Purple, Colors.PurpleShadow, Colors.PurpleInk, 340, () => Toast("Versus : bientôt disponible")));
                break;
        }
        _ = skinOk;
        float total = items.Sum(i => i.w);
        float x = (1920 - total) / 2f;
        foreach (var it in items)
        {
            var st = ButtonStyle.Tile(it.fill, it.band, it.ink);
            _band.Add(new Button
            {
                Label = it.label, Subtitle = it.sub, Icon = it.icon, Style = st, Clicked = it.act,
                Bounds = new RectF(x, 0, it.w, 200),
            });
            x += it.w;
        }
        _anim = 0;
    }

    public override bool HandlesEscape => _menu != Menu.Main || base.HandlesEscape;

    public override void Update(UIContext ctx)
    {
        _anim = MathF.Min(1, _anim + ctx.Dt * 6);
        var input = ctx.Input;
        if (input.Pressed(Microsoft.Xna.Framework.Input.Keys.Escape) && _menu != Menu.Main && !Settings.IsOpen)
        {
            _menu = Menu.Main;
            BuildMenu();
        }
        _skin.Visible = _menu == Menu.Main && App.CurrentSkin is not null;
        float w = _skin.Style.LabelSize * 0 + 330;
        _skin.Bounds = new RectF((1920 - w) / 2f, 730, w, 60);
        base.Update(ctx);
    }

    public override void Draw(Renderer2D r, UIContext ctx)
    {
        DrawBackdrop(r, ctx);
        r.Rect(new RectF(0, 490, 1920, 200), Colors.HudPanel.Alpha(0.92f));
        r.PushOpacity(_anim);
        base.Draw(r, ctx);
        r.PopOpacity();
        if (ToastText.Length > 0 && ToastAlpha > 0)
        {
            r.PushOpacity(ToastAlpha);
            r.Text(ToastText, new RectF(0, 820, 1920, 40), 22, FontWeight.ExtraBold, Colors.Ink, HAlign.Center, VAlign.Middle);
            r.PopOpacity();
        }
    }

    private static readonly (float x, float y, float h, int tone)[] Decor =
    {
        (90, 110, 150, 0), (250, 290, 76, 0), (420, 90, 60, 1), (560, 150, 100, 0),
        (1240, 120, 70, 2), (1420, 250, 170, 2), (1610, 90, 60, 2), (1760, 330, 80, 2),
        (980, 100, 120, 3), (820, 250, 60, 4),
    };

    private void DrawBackdrop(Renderer2D r, UIContext ctx)
    {
        foreach (var n in Decor)
        {
            var col = n.tone switch { 0 => Colors.NoteLeft, 1 => Colors.NoteLeftSharp, 2 => Colors.GreenBright, 3 => Colors.Purple, _ => Colors.Orange };
            float bob = MathF.Sin((float)ctx.Time * 0.6f + n.x * 0.01f) * 6;
            r.RoundRectBand(new RectF(n.x, n.y + bob, 52, n.h), 16, Colors.Alpha(col, 0.55f), Colors.Alpha(Color.Black, 0.35f * 0.55f), 8);
        }
        // Piano strip along the bottom (36 white keys, opacity .35)
        r.PushOpacity(0.35f);
        r.Rect(new RectF(0, 1080 - 150 - 6, 1920, 6), Colors.Yellow);
        float step = 1920f / 36f;
        for (int i = 0; i < 36; i++)
            r.RoundRectBand(new RectF(i * step, 1080 - 150, step - 3, 150), 8, Colors.Lane, Colors.Alpha(Color.Black, 0.2f), 8);
        int[] blacks = { 0, 1, 3, 4, 5 };
        for (int i = 0; i < 36; i++)
        {
            int pc = i % 7;
            if (pc == 2 || pc == 6) continue;
            r.RoundRect(new RectF(i * step + step - 3 - 15.5f + 1.5f, 1080 - 150, 31, 92), 6, Colors.PianoKeyLabel);
        }
        r.PopOpacity();
    }
}
