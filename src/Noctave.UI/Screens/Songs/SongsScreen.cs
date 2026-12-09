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
    private readonly Button _favFilter, _modesChip;
    private readonly Dropdown _scope, _rankSort;
    private readonly ModesPanel _modes;
    private bool _onlyFavorites;
    private int _tab;
    private readonly Random _rng = new();

    private static readonly string[] SortNames = { "Titre", "Compositeur", "Difficulté", "Durée" };

    public SongsScreen(AppServices app) : base(app, "songs")
    {
        _list = Root.Content.Add(new SongListView { Bounds = new RectF(955, 268, 955, 1000 - 268) });
        _list.IsFavorite = s => App.Settings.Favorites.Contains(s.Id);
        _list.Picked = s => App.SelectedSong = s;
        _list.Activated = s => Play();

        _search = Root.Content.Add(new TextField
        {
            Placeholder = "Rechercher un morceau…", Size = 23, TrailingIcon = Icon.Search,
            Bounds = new RectF(991, 72, 965 - 36 - 40, 40),
        });
        _search.Changed = _ => Refresh();

        _difficulty = Root.Content.Add(new Slider
        {
            Min = 0, Max = 5, Step = 0.5f, Value = 0, TrackHeight = 14, ShowFill = false,
            TrackGradient = new[] { Colors.Blue, Colors.Green, Colors.Yellow, Colors.Orange, Colors.Red, Colors.PurpleShadow },
            Bounds = new RectF(1120, 154, 584, 48),
        });
        _difficulty.Changed = _ => Refresh();

        _favFilter = Root.Content.Add(new Button
        {
            Label = "Mes favoris", Icon = Icon.Heart,
            Style = new ButtonStyle { Fill = Colors.BlueLight, Band = Colors.Blue, BandHeight = 4, Ink = Colors.BlueInk, Radius = 14, LabelSize = 15, IconSize = 18, Gap = 8, Content = ButtonContent.Horizontal },
            Bounds = new RectF(1751, 154, 145, 48),
            Clicked = () => { _onlyFavorites = !_onlyFavorites; Refresh(); },
        });

        _sort = Root.Content.Add(new Dropdown { Compact = true, Label = "Trier", Options = SortNames, Bounds = new RectF(955, 212, 208, 48), ItemHeight = 46, PopupMinWidth = 190, Changed = (_, _) => Refresh() });
        _level = Root.Content.Add(new Dropdown { Compact = true, Label = "Niveau", Options = new[] { "Tous", "Débutant", "Intermédiaire", "Avancé" }, Bounds = new RectF(1175, 212, 230, 48), ItemHeight = 46, PopupMinWidth = 200, Changed = (_, _) => Refresh() });
        var colls = new List<string> { "Tous les morceaux" };
        colls.AddRange(App.Library.Songs.Select(s => s.Collection).Where(c => !string.IsNullOrEmpty(c)).Distinct());
        _collection = Root.Content.Add(new Dropdown { Compact = true, Label = "Collection", Options = colls, Bounds = new RectF(1417, 212, 285, 48), ItemHeight = 46, PopupMinWidth = 260, Changed = (_, _) => Refresh() });

        // Classement tab: scope / sort selectors (visible on that tab only)
        _scope = Root.Content.Add(new Dropdown { Compact = true, Label = "Portée", Options = new[] { "Mondial", "Amis", "Pays" }, Bounds = new RectF(307, 372, 209, 48), ItemHeight = 46, PopupMinWidth = 200, Visible = false });
        _rankSort = Root.Content.Add(new Dropdown { Compact = true, Label = "Trier", Options = new[] { "Score", "Précision", "Date" }, Bounds = new RectF(526, 372, 184, 48), ItemHeight = 46, PopupMinWidth = 180, Visible = false });
        _modesChip = Root.Content.Add(new Button
        {
            Label = "Modes : 0",
            Style = new ButtonStyle { Fill = Colors.PanelRaised, Band = Colors.TileShadow, BandHeight = 4, Radius = 14, Border = Colors.Border, BorderWidth = 2, LabelSize = 15, Content = ButtonContent.Horizontal },
            Bounds = new RectF(720, 372, 144, 48), Visible = false, Clicked = () => _modes!.Open(),
        });

        // Bottom bar: skewed purple "Retour", three dark tabs with coloured underline, big round "Jouer"
        float by = 1002;
        Root.Content.Add(new Button { Label = "Retour", Icon = Icon.ChevronLeft, Style = ButtonStyle.Skewed(Colors.Purple, Colors.PurpleShadow, Colors.PurpleInk), Bounds = new RectF(22, by, 290, 64), Clicked = () => Manager?.Pop() });
        Root.Content.Add(BottomTab("Modes", Icon.Sliders, Colors.GreenBright, 376, () => _modes!.Open()));
        Root.Content.Add(BottomTab("Aléatoire", Icon.Dice, Colors.Blue, 536, Random));
        Root.Content.Add(BottomTab("Options", Icon.Gear, Colors.Purple, 696, () => Settings.Toggle(3)));
        Root.Content.Add(new Button
        {
            Label = "Jouer", Icon = Icon.Play,
            Style = new ButtonStyle { Fill = Colors.Green, Band = Colors.GreenShadow, BandHeight = 12, Radius = 105, Border = Color.White, BorderWidth = 8, Ink = Colors.OnGreenBright, LabelSize = 30, IconSize = 64, Gap = 6, Content = ButtonContent.Vertical },
            Bounds = new RectF(1682, 846, 210, 210), Clicked = Play,
        });

        _modes = new ModesPanel(app);
        AttachChrome();
        Root.Content.Add(_modes);
        Refresh();
        App.SelectedSong ??= _list.Items.Count > 0 ? _list.Items[0] : null;
        _list.Selected = App.SelectedSong;
        _list.ScrollToSelected();
    }

    private static Button BottomTab(string label, Icon icon, Color accent, float x, Action click) => new()
    {
        Label = label, Icon = icon,
        Style = new ButtonStyle { Fill = Colors.PanelRaised, Band = accent, BandHeight = 8, Ink = Colors.Ink, IconInk = accent, Radius = 14, SkewDegrees = -10, LabelSize = 16, IconSize = 24, Gap = 6, Content = ButtonContent.Vertical },
        Bounds = new RectF(x, 984, 150, 96), Clicked = click,
    };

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
            if (input.LeftPressed && App.SelectedSong is { } sel && new RectF(147, 190, 120, 32).Contains(ctx.Mouse) && ctx.Hot is null or Panel)
                ToggleFavorite(sel);
            if (input.LeftPressed && new RectF(24, 372, 67, 48).Contains(ctx.Mouse)) _tab = 0;
            if (input.LeftPressed && new RectF(111, 372, 104, 48).Contains(ctx.Mouse)) _tab = 1;
        }
        _scope.Visible = _rankSort.Visible = _modesChip.Visible = _tab == 1;
        _modesChip.Label = $"Modes : {App.Options.ActiveIds().Count()}";
        base.Update(ctx);
    }

    // Decorative falling notes behind the screen (x, y, h, colour), all 64 px wide.
    private static readonly (float x, float y, float h, Color c)[] Decor =
    {
        (120, 380, 190, Colors.NoteLeft), (300, 640, 90, Colors.NoteLeft), (470, 430, 120, Colors.Purple),
        (640, 760, 150, Colors.GreenBright), (760, 330, 260, Colors.GreenBright), (910, 560, 100, Colors.Orange),
        (60, 820, 110, Colors.NoteLeftSharp), (980, 90, 130, Colors.NoteLeft), (820, 840, 80, Colors.Yellow),
        (380, 900, 130, Colors.GreenBright),
    };

    public override void Draw(Renderer2D r, UIContext ctx)
    {
        r.Rect(new RectF(0, 0, 1920, 1080), Colors.Background);
        foreach (var d in Decor)
            r.RoundRectBand(new RectF(d.x, d.y, 64, d.h), 18, d.c.Alpha(0.35f), Color.Black.Alpha(0.12f), 10);
        DrawDetail(r);

        // Search field + difficulty strip (right column header)
        DrawLeftRounded(r, new RectF(955, 72, 965, 72), 18, Colors.PanelRaised.Alpha(0.96f));
        r.Text($"{_list.Items.Count} morceaux", new RectF(989, 115, 200, 22), 13, FontWeight.Black, Colors.Yellow, HAlign.Left, VAlign.Middle);
        r.RoundRect(new RectF(955, 154, 784, 48), 14, Colors.TopBar);
        r.Text("Difficulté min.", new RectF(971, 154, 150, 48), 14, FontWeight.Black, Colors.Ink, HAlign.Left, VAlign.Middle);
        r.Text(_difficulty.Value.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture).Replace('.', ','), new RectF(1081, 154, 40, 48), 14, FontWeight.Black, Colors.BlueLight, HAlign.Left, VAlign.Middle);
        r.Text("∞", new RectF(1706, 154, 24, 48), 20, FontWeight.Black, Colors.Ink, HAlign.Center, VAlign.Middle);

        r.Rect(new RectF(0, 1000, 1920, 80), Colors.TopBar);
        base.Draw(r, ctx);
        if (ToastText.Length > 0 && ToastAlpha > 0)
        {
            r.PushOpacity(ToastAlpha);
            r.Text(ToastText, new RectF(0, 960, 1920, 40), 22, FontWeight.ExtraBold, Colors.Ink, HAlign.Center, VAlign.Middle);
            r.PopOpacity();
        }
    }

    private static void DrawLeftRounded(Renderer2D r, RectF box, float radius, Color fill)
    {
        r.PushClip(box);
        r.RoundRect(new RectF(box.X, box.Y, box.W + radius * 2, box.H), radius, fill);
        r.PopClip();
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
        DrawTab(r, "Détails", new RectF(24, 372, 67, 48), _tab == 0);
        DrawTab(r, "Classement", new RectF(111, 372, 104, 48), _tab == 1);

        if (song is null)
        {
            r.Text("Aucun morceau ne correspond à ces filtres.", new RectF(24, 580, 820, 40), 22, FontWeight.ExtraBold, Colors.InkMuted, HAlign.Center, VAlign.Middle);
            return;
        }
        var tone = ColorUtil.FromArgb(SongInfo.ToneFor(song.Stars));
        float x = 24, y = 80;
        string badge = (string.IsNullOrEmpty(song.Collection) ? song.Level : song.Collection).ToUpperInvariant();
        float bw = r.MeasureText(badge, 13, FontWeight.Black) + 24;
        r.RoundRect(new RectF(x, y, bw, 22), 11, Color.Black);
        r.Text(badge, new RectF(x, y, bw, 22), 13, FontWeight.Black, Colors.Ink, HAlign.Center, VAlign.Middle);
        r.Text(song.Title, new RectF(x, 108, 800, 54), 40, FontWeight.Black, Colors.Ink, HAlign.Left, VAlign.Middle, true);
        r.Text(song.By, new RectF(x, 158, 800, 26), 19, FontWeight.ExtraBold, Colors.InkMuted, HAlign.Left, VAlign.Middle, true);

        float sy = 195;
        int plays = App.Settings.PlayCounts.GetValueOrDefault(song.Id);
        bool fav = App.Settings.Favorites.Contains(song.Id);
        Stat(r, Icon.Play, plays == 1 ? "1 partie" : $"{plays} partie", x, sy, Colors.Ink);
        Stat(r, Icon.Heart, fav ? "Favori" : "Ajouter", x + 122, sy, fav ? Colors.RedSoft : Colors.Ink);
        Stat(r, Icon.Clock, song.FormatDuration(), x + 244, sy, Colors.Ink);
        Stat(r, Icon.Note, $"{song.Bpm} BPM", x + 339, sy, Colors.Ink);

        float py = 228;
        var pill = new RectF(x, py, 71, 29);
        r.RoundRect(pill, 14.5f, tone);
        Icons.Draw(r, Icon.Star, pill.X + 10, pill.CenterY - 8, 16, Colors.PanelDeep);
        r.Text(song.Stars.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture).Replace('.', ','), new RectF(pill.X + 34, pill.Y, 36, pill.H), 17, FontWeight.Black, Colors.PanelDeep, HAlign.Left, VAlign.Middle);
        r.Text(song.Level, new RectF(107, py, 200, 29), 17, FontWeight.Black, tone, HAlign.Left, VAlign.Middle);
        r.Text($"{song.Bars} mesures", new RectF(197, py, 200, 29), 17, FontWeight.Black, Colors.InkMuted, HAlign.Left, VAlign.Middle);

        float my = 269;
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
            r.RoundRect(new RectF(mx, my, 86, 5), 2.5f, Colors.Track);
            r.RoundRect(new RectF(mx, my, MathF.Max(5, 86 * Math.Clamp(m.v, 0.02f, 1)), 5), 2.5f, Colors.GreenBright);
            r.Text(m.name, new RectF(mx, my + 13, 100, 19), 14, FontWeight.ExtraBold, Colors.InkMuted, HAlign.Left, VAlign.Middle);
            r.Text(m.txt, new RectF(mx, my + 32, 100, 23), 17, FontWeight.Black, Colors.Ink, HAlign.Left, VAlign.Middle);
            mx += 96;
        }

        if (_tab == 1)
        {
            // Empty leaderboard: info bubble + message, centred in the left column.
            const string msg = "Aucun score pour ce morceau pour le moment.";
            float mw = r.MeasureText(msg, 22, FontWeight.ExtraBold);
            float cx = 24 + 820 / 2f;
            float left = cx - (mw + 46) / 2;
            r.Circle(left + 14, 647, 14, Colors.Ink);
            r.Text("!", new RectF(left, 633, 28, 28), 20, FontWeight.Black, Colors.Background, HAlign.Center, VAlign.Middle);
            r.Text(msg, new RectF(left + 46, 632, mw + 4, 30), 22, FontWeight.ExtraBold, Colors.Ink, HAlign.Left, VAlign.Middle);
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
        if (on) r.RoundRect(new RectF(box.X, box.Bottom - 4, box.W, 4), 2, Colors.Blue);
    }

    private static void Stat(Renderer2D r, Icon icon, string text, float x, float y, Color c)
    {
        Icons.Draw(r, icon, x + 2, y + 1, 20, c);
        r.Text(text, new RectF(x + 28, y, 110, 23), 17, FontWeight.Black, c, HAlign.Left, VAlign.Middle);
    }
}
