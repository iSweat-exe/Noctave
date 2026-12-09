using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using Noctave.Engine.Songs;
using Noctave.Framework.Graphics;
using Noctave.Framework.Text;
using Noctave.UI.Components;
using Noctave.UI.Layout;
using Noctave.UI.Navigation;
using Noctave.UI.Overlays;
using Noctave.UI.Themes;

namespace Noctave.UI.Screens;

/// <summary>"Choisir un morceau": detail panel on the left, search / difficulty / filters and the song list on the right, action bar at the bottom.</summary>
public sealed class SongsScreen : MenuScreen
{
    private readonly SongListView _list;
    private readonly TextField _search;
    private readonly Slider _difficulty;
    private readonly Dropdown _sort, _level, _collection;
    private readonly Button _favFilter;
    private readonly ModesPanel _modes;
    private bool _onlyFavorites;
    private int _tab;
    private readonly Random _rng = new();

    private static readonly string[] SortNames = { "Titre", "Compositeur", "Difficulté", "Durée" };

    public SongsScreen(AppServices app) : base(app, "songs")
    {
        _list = Root.Content.Add(new SongListView { Bounds = new RectF(955, 268, 965, 1080 - 268 - 80) });
        _list.IsFavorite = s => App.Settings.Favorites.Contains(s.Id);
        _list.Picked = s => App.SelectedSong = s;
        _list.Activated = s => Play();

        _search = Root.Content.Add(new TextField
        {
            Placeholder = "Rechercher un morceau…", Size = 23, TrailingIcon = Icon.Search,
            Bounds = new RectF(955 + 34, 72, 965 - 34 - 70, 72),
        });
        _search.Changed = _ => Refresh();

        _difficulty = Root.Content.Add(new Slider
        {
            Min = 0, Max = 5, Step = 0.5f, Value = 0, TrackHeight = 14, ShowFill = false,
            TrackGradient = new[] { Colors.Blue, Colors.Green, Colors.Yellow, Colors.Orange, Colors.Red, Colors.PurpleShadow },
            Bounds = new RectF(955 + 200, 154, 410, 48),
        });
        _difficulty.Changed = _ => Refresh();

        _favFilter = Root.Content.Add(new Button
        {
            Label = "Mes favoris", Icon = Icon.Heart,
            Style = new ButtonStyle { Fill = Colors.Blue, Band = Colors.Alpha(Color.Black, 0.2f), BandHeight = 4, Ink = Colors.BlueInk, Radius = 14, LabelSize = 15, IconSize = 20, Gap = 8, Content = ButtonContent.Horizontal },
            Bounds = new RectF(955 + 640, 154, 170, 48),
            Clicked = () => { _onlyFavorites = !_onlyFavorites; Refresh(); },
        });

        _sort = Root.Content.Add(new Dropdown { Compact = true, Label = "Trier", Options = SortNames, Bounds = new RectF(955, 214, 190, 48), ItemHeight = 46, PopupMinWidth = 170, Changed = (_, _) => Refresh() });
        _level = Root.Content.Add(new Dropdown { Compact = true, Label = "Niveau", Options = new[] { "Tous", "Débutant", "Intermédiaire", "Avancé" }, Bounds = new RectF(955 + 202, 214, 200, 48), ItemHeight = 46, PopupMinWidth = 180, Changed = (_, _) => Refresh() });
        var colls = new List<string> { "Tous les morceaux" };
        colls.AddRange(App.Library.Songs.Select(s => s.Collection).Where(c => !string.IsNullOrEmpty(c)).Distinct());
        _collection = Root.Content.Add(new Dropdown { Compact = true, Label = "Collection", Options = colls, Bounds = new RectF(955 + 414, 214, 250, 48), ItemHeight = 46, PopupMinWidth = 230, Changed = (_, _) => Refresh() });

        // Bottom action bar
        float by = 1080 - 80 + 6;
        Root.Content.Add(new Button { Label = "Retour", Icon = Icon.ChevronLeft, Style = ButtonStyle.Skewed(Colors.Tile, Colors.TileShadow, Colors.Ink), Bounds = new RectF(40, by, 220, 68), Clicked = () => Manager?.Pop() });
        Root.Content.Add(new Button { Label = "Modes", Icon = Icon.Sliders, Style = ButtonStyle.Skewed(Colors.Blue, Colors.BlueShadow, Colors.BlueInk), Bounds = new RectF(280, by, 220, 68), Clicked = () => _modes!.Open() });
        Root.Content.Add(new Button { Label = "Aléatoire", Icon = Icon.Dice, Style = ButtonStyle.Skewed(Colors.Purple, Colors.PurpleShadow, Colors.PurpleInk), Bounds = new RectF(520, by, 240, 68), Clicked = Random });
        Root.Content.Add(new Button { Label = "Options", Icon = Icon.Gear, Style = ButtonStyle.Skewed(Colors.Tile, Colors.TileShadow, Colors.Ink), Bounds = new RectF(780, by, 220, 68), Clicked = () => Settings.Toggle(3) });
        Root.Content.Add(new Button { Label = "Jouer", Icon = Icon.Play, Style = ButtonStyle.Skewed(Colors.Green, Colors.GreenShadow, Colors.OnGreenBright), Bounds = new RectF(1920 - 40 - 380, by, 380, 68), Clicked = Play });

        _modes = new ModesPanel(app);
        AttachChrome();
        Root.Content.Add(_modes);
        Refresh();
        App.SelectedSong ??= _list.Items.Count > 0 ? _list.Items[0] : null;
        _list.Selected = App.SelectedSong;
        _list.ScrollToSelected();
    }

    public override void OnEnter()
    {
        App.Options = App.Settings.CreateOptions();
    }

    public override bool HandlesEscape => _modes.IsOpen || base.HandlesEscape || _search.Text.Length > 0 && false;

    private void Refresh()
    {
        IEnumerable<SongInfo> q = App.Library.Songs;
        string text = _search.Text.Trim();
        if (text.Length > 0)
            q = q.Where(s => s.Title.Contains(text, StringComparison.OrdinalIgnoreCase) || s.By.Contains(text, StringComparison.OrdinalIgnoreCase));
        q = q.Where(s => s.Stars >= _difficulty.Value);
        if (_level.SelectedIndex > 0) q = q.Where(s => s.Level == _level.SelectedText);
        if (_collection.SelectedIndex > 0) q = q.Where(s => s.Collection == _collection.SelectedText);
        if (_onlyFavorites) q = q.Where(s => App.Settings.Favorites.Contains(s.Id));
        q = _sort.SelectedIndex switch
        {
            1 => q.OrderBy(s => s.By).ThenBy(s => s.Title),
            2 => q.OrderBy(s => s.Stars).ThenBy(s => s.Title),
            3 => q.OrderBy(s => s.Seconds),
            _ => q.OrderBy(s => s.Title),
        };
        _list.SetItems(q);
        if (_list.Selected is null || !_list.Items.Contains(_list.Selected))
        {
            _list.Selected = _list.Items.Count > 0 ? _list.Items[0] : null;
            App.SelectedSong = _list.Selected;
        }
    }

    private void Random()
    {
        if (_list.Items.Count == 0) return;
        _list.Selected = _list.Items[_rng.Next(_list.Items.Count)];
        App.SelectedSong = _list.Selected;
        _list.ScrollToSelected();
    }

    private void Play()
    {
        if (App.SelectedSong is { } song) App.StartGame?.Invoke(song, App.Options.Clone());
    }

    private void ToggleFavorite(SongInfo s)
    {
        if (!App.Settings.Favorites.Remove(s.Id)) App.Settings.Favorites.Add(s.Id);
        App.Settings.Save();
        if (_onlyFavorites) Refresh();
    }

    public override void Update(UIContext ctx)
    {
        var input = ctx.Input;
        bool typing = ctx.Focus is not null;
        if (!Settings.IsOpen && !_modes.IsOpen)
        {
            if (input.Pressed(Keys.Down)) _list.Move(1);
            if (input.Pressed(Keys.Up)) _list.Move(-1);
            if (input.Pressed(Keys.Enter) && !typing) Play();
            if (input.Pressed(Keys.Tab)) _tab = 1 - _tab;
            // Heart click zone in the detail panel
            if (input.LeftPressed && App.SelectedSong is { } sel && new RectF(24 + 130, 64 + 156, 120, 30).Contains(ctx.Mouse) && ctx.Hot is null or Panel)
                ToggleFavorite(sel);
            if (input.LeftPressed && new RectF(24, 372, 100, 48).Contains(ctx.Mouse)) _tab = 0;
            if (input.LeftPressed && new RectF(24 + 100 + 20, 372, 130, 48).Contains(ctx.Mouse)) _tab = 1;
        }
        base.Update(ctx);
    }

    public override void Draw(Renderer2D r, UIContext ctx)
    {
        // Background: list column darker
        r.Rect(new RectF(0, 0, 1920, 1080), Colors.Background);
        DrawDetail(r);
        r.Rect(new RectF(0, 1080 - 80, 1920, 80), Colors.TopBar);
        base.Draw(r, ctx);
        if (ToastText.Length > 0 && ToastAlpha > 0)
        {
            r.PushOpacity(ToastAlpha);
            r.Text(ToastText, new RectF(0, 960, 1920, 40), 22, FontWeight.ExtraBold, Colors.Ink, HAlign.Center, VAlign.Middle);
            r.PopOpacity();
        }
    }

    private void DrawDetail(Renderer2D r)
    {
        var song = App.SelectedSong;
        // Slanted dark panel: polygon with a 64 px diagonal on the right
        Span<Vector2> poly = stackalloc Vector2[4]
        {
            new(0, 64), new(930, 64), new(930 - 64, 64 + 292), new(0, 64 + 292),
        };
        r.Polygon(poly, Colors.PanelDeep.Alpha(0.93f));

        // Tabs
        DrawTab(r, "Détails", new RectF(24, 372, 100, 48), _tab == 0);
        DrawTab(r, "Classement", new RectF(24 + 100 + 20, 372, 130, 48), _tab == 1);
        r.Text($"Modes : {App.Options.Summary()}", new RectF(24 + 900 - 420, 372, 420, 48), 15, FontWeight.ExtraBold, Colors.InkMuted, HAlign.Right, VAlign.Middle, true);

        if (song is null)
        {
            r.Text("Aucun morceau ne correspond à ces filtres.", new RectF(24, 580, 820, 40), 22, FontWeight.ExtraBold, Colors.InkMuted, HAlign.Center, VAlign.Middle);
            return;
        }
        var tone = ColorUtil.FromArgb(SongInfo.ToneFor(song.Stars));
        float x = 24, y = 64 + 16;
        string badge = song.Level.ToUpperInvariant();
        float bw = r.MeasureText(badge, 13, FontWeight.Black) + 24;
        r.RoundRect(new RectF(x, y, bw, 24), 12, Color.Black);
        r.Text(badge, new RectF(x, y, bw, 24), 13, FontWeight.Black, Colors.Ink, HAlign.Center, VAlign.Middle);
        r.Text(song.Title, new RectF(x, y + 34, 800, 46), 40, FontWeight.Black, Colors.Ink, HAlign.Left, VAlign.Middle, true);
        r.Text(song.By, new RectF(x, y + 80, 800, 26), 19, FontWeight.ExtraBold, Colors.InkMuted, HAlign.Left, VAlign.Middle, true);

        float sy = y + 124;
        int plays = App.Settings.PlayCounts.GetValueOrDefault(song.Id);
        bool fav = App.Settings.Favorites.Contains(song.Id);
        Stat(r, Icon.Play, plays.ToString(), x, sy, Colors.Ink);
        Stat(r, Icon.Heart, fav ? "Favori" : "Ajouter", x + 130, sy, fav ? Colors.RedSoft : Colors.Ink);
        Stat(r, Icon.Clock, song.FormatDuration(), x + 270, sy, Colors.Ink);
        Stat(r, Icon.Note, $"{song.Bpm} BPM", x + 390, sy, Colors.Ink);

        float py = sy + 36;
        var pill = new RectF(x, py, 96, 28);
        r.RoundRect(pill, 14, tone);
        Icons.Draw(r, Icon.Star, pill.X + 12, pill.CenterY - 8, 16, Colors.PanelDeep);
        r.Text(song.Stars.ToString("0.0"), new RectF(pill.X + 34, pill.Y, 60, pill.H), 17, FontWeight.Black, Colors.PanelDeep, HAlign.Left, VAlign.Middle);
        r.Text(song.Level, new RectF(x + 112, py, 200, 28), 17, FontWeight.Black, tone, HAlign.Left, VAlign.Middle);
        r.Text($"{song.Bars} mesures", new RectF(x + 300, py, 200, 28), 17, FontWeight.Black, Colors.InkMuted, HAlign.Left, VAlign.Middle);

        float my = py + 40;
        var metrics = new (string name, float v, Color c, string txt)[]
        {
            ("Notes", song.Notes / 2100f, Colors.Blue, song.Notes.ToString()),
            ("Accords", song.Chords / 320f, Colors.Purple, song.Chords.ToString()),
            ("Main gauche", song.LeftHandNotes / 850f, Colors.BlueLight, song.LeftHandNotes.ToString()),
            ("Main droite", song.RightHandNotes / 1250f, Colors.GreenBright, song.RightHandNotes.ToString()),
            ("Lecture", song.Reading / 10f, Colors.Yellow, $"{song.Reading}/10"),
            ("Rythme", song.Rhythm / 10f, Colors.Orange, $"{song.Rhythm}/10"),
            ("Écart", song.Span / 10f, Colors.RedSoft, $"{song.Span}/10"),
        };
        float mx = x;
        for (int i = 0; i < metrics.Length; i++)
        {
            if (i == 4) mx += 40;
            var m = metrics[i];
            r.RoundRect(new RectF(mx, my, 86, 5), 3, Colors.Track);
            r.RoundRect(new RectF(mx, my, MathF.Max(5, 86 * Math.Clamp(m.v, 0.02f, 1)), 5), 3, m.c);
            r.Text(m.name, new RectF(mx, my + 8, 100, 20), 14, FontWeight.ExtraBold, Colors.InkMuted, HAlign.Left, VAlign.Middle);
            r.Text(m.txt, new RectF(mx, my + 28, 100, 24), 17, FontWeight.Black, Colors.Ink, HAlign.Left, VAlign.Middle);
            mx += 96;
        }

        if (_tab == 1)
        {
            var box = new RectF(24, 440, 760, 200);
            r.RoundRect(box, 18, Colors.HudPanel.Alpha(0.94f), Colors.Border, 2);
            r.Text("Classement", new RectF(box.X + 24, box.Y + 16, 400, 30), 22, FontWeight.Black, Colors.Ink, HAlign.Left, VAlign.Middle);
            int best = App.Settings.BestScores.GetValueOrDefault(song.Id);
            r.Text(best > 0 ? $"Ton meilleur score : {best:N0}".Replace(',', ' ') : "Aucun score enregistré sur ce morceau.", new RectF(box.X + 24, box.Y + 60, 700, 30), 17, FontWeight.ExtraBold, Colors.InkMuted, HAlign.Left, VAlign.Middle);
            r.Text("Le classement en ligne arrive dans une prochaine version.", new RectF(box.X + 24, box.Y + 100, 700, 30), 16, FontWeight.Bold, Colors.InkMuted, HAlign.Left, VAlign.Middle);
        }
        else
        {
            var box = new RectF(24, 440, 760, 230);
            r.RoundRect(box, 18, Colors.HudPanel.Alpha(0.94f), Colors.Border, 2);
            r.Text("Ta progression", new RectF(box.X + 24, box.Y + 16, 400, 30), 22, FontWeight.Black, Colors.Ink, HAlign.Left, VAlign.Middle);
            int best = App.Settings.BestScores.GetValueOrDefault(song.Id);
            float p = Math.Clamp(best / 1_000_000f, 0, 1);
            Progress(r, box, 0, "Main gauche", p * 0.9f, Colors.BlueLight);
            Progress(r, box, 1, "Main droite", p * 0.95f, Colors.GreenBright);
            Progress(r, box, 2, "Les deux", p, Colors.Yellow);
            r.Text($"Réglage actuel : {App.Options.Summary()} · vitesse {App.Options.SpeedPercent} %", new RectF(box.X + 24, box.Bottom - 40, 700, 28), 15, FontWeight.ExtraBold, Colors.InkMuted, HAlign.Left, VAlign.Middle, true);
        }
    }

    private static void Progress(Renderer2D r, RectF box, int i, string name, float v, Color c)
    {
        float y = box.Y + 62 + i * 40;
        r.Text(name, new RectF(box.X + 24, y, 130, 28), 16, FontWeight.ExtraBold, Colors.Ink, HAlign.Left, VAlign.Middle);
        var bar = new RectF(box.X + 170, y + 6, box.W - 170 - 100, 16);
        r.RoundRect(bar, 8, Colors.Track, Colors.Border, 2);
        if (v > 0.001f) r.RoundRect(new RectF(bar.X, bar.Y, MathF.Max(16, bar.W * v), 16), 8, c);
        r.Text($"{(int)(v * 100)} %", new RectF(bar.Right + 12, y, 68, 28), 16, FontWeight.Black, c, HAlign.Right, VAlign.Middle);
    }

    private static void DrawTab(Renderer2D r, string text, RectF box, bool on)
    {
        r.Text(text, box, 17, FontWeight.Black, on ? Colors.Ink : Colors.InkMuted, HAlign.Center, VAlign.Middle);
        if (on) r.Rect(new RectF(box.X, box.Bottom - 4, box.W, 4), Colors.Blue);
    }

    private static void Stat(Renderer2D r, Icon icon, string text, float x, float y, Color c)
    {
        Icons.Draw(r, icon, x, y + 3, 22, c);
        r.Text(text, new RectF(x + 30, y, 100, 28), 17, FontWeight.Black, c, HAlign.Left, VAlign.Middle);
    }
}
