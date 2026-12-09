using System.Diagnostics;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using Noctave.Engine.Gameplay;
using Noctave.Engine.Input;
using Noctave.Engine.Music;
using Noctave.Engine.Skins;
using Noctave.Engine.Songs;
using Noctave.Engine.Timing;
using Noctave.Framework.Graphics;
using Noctave.Framework.Text;
using Noctave.Game.Audio;
using Noctave.Game.Input;
using Noctave.Game.Rendering;
using Noctave.UI.Components;
using Noctave.UI.Layout;
using Noctave.UI.Navigation;
using Noctave.UI.Themes;

namespace Noctave.Game.Screens;

/// <summary>
/// The play screen: falling notes over a custom-drawn piano, skin-driven HUD, real-time judgement fed by timestamped
/// MIDI (or computer keyboard / mouse), countdown, pause menu and results.
/// </summary>
public sealed class GameplayScreen : Screen
{
    private readonly SongInfo _song;
    private readonly GameOptions _options;
    private readonly GameplaySession _session;
    private readonly Chart _chart;
    private readonly PianoKeyboard _keys;
    private readonly FallingNotesRenderer _notes;
    private readonly HitEffects _effects = new();
    private readonly HudState _hud = new();
    private readonly SkinDefinition _skin;
    private readonly PauseMenu _pause;
    private readonly ResultsPanel _results;
    private readonly Keys[] _heldComputerKeys = new Keys[0];
    private readonly Dictionary<Keys, int> _computerNotes = new();
    private readonly bool[] _computerDown = new bool[17];
    private readonly int _computerBase;
    private readonly SkinElement _keyboard;
    private readonly SkinElement? _hitline;
    private bool _finishedHandled;
    private float _judgeTimer, _timingTimer, _countdownPulse;
    private long _lastEvent;
    private int _lastCountdown = -1;

    public override Color Background => ColorUtil.FromArgb(SkinColor.Parse(_skin.Theme.Bg));
    public override bool HandlesEscape => true;
    public GameplaySession Session => _session;

    public GameplayScreen(AppServices app, SongInfo song, GameOptions options) : base(app)
    {
        _song = song;
        _options = options;
        _skin = app.CurrentSkin;
        _chart = app.Library.GetChart(song);
        var piano = app.Piano ?? PianoCalibration.Default;
        var layout = piano.CreateLayout();

        var clock = new SongClock(app.Audio.Clock) { InputOffset = app.Settings.InputOffsetMs / 1000.0 };
        var audio = new GatedAudioEngine(app.Audio) { PlayerSoundEnabled = () => app.Settings.PlayPianoSound };
        _session = new GameplaySession(song, _chart, layout, options, clock, audio);
        _session.Judged += OnJudged;
        _hud.PerfectWindow = options.IsOn("strict") ? 0.030f : 0.045f;
        _hud.GoodWindow = options.IsOn("strict") ? 0.090f : 0.150f;

        _keyboard = _skin.Find(SkinScreen.Game, "keyboard") ?? SkinFactory.DefaultGame().First(e => e.Id == "keyboard");
        _hitline = _skin.Find(SkinScreen.Game, "hitline");
        _notes = new FallingNotesRenderer(app.Settings.Notation);
        _notes.ApplyTheme(_skin.Theme);
        _effects.Intensity = _skin.Theme.Sparks switch { "Aucune" => 0, "Intenses" => 2, _ => 1 };

        _keys = Root.Content.Add(new PianoKeyboard
        {
            Layout = layout, Playable = true, Bounds = new RectF(_keyboard.X + 4, _keyboard.Y + 6, _keyboard.W - 8, _keyboard.H - 6),
            ShowLabels = app.Settings.ShowNoteNames, Notation = app.Settings.Notation, TopLine = Color.Transparent, Gap = 3,
        });
        _keys.NoteDown = m => PlayerNoteOn(m, 90, Stopwatch.GetTimestamp());
        _keys.NoteUp = PlayerNoteOff;

        // Computer keyboard base: the C closest to the middle of the first notes.
        int mid = _session.Notes.Length > 0 ? (int)_session.Notes.Take(32).Average(n => n.Midi) : 60;
        _computerBase = Math.Clamp(mid / 12 * 12 - 5, layout.Lo, Math.Max(layout.Lo, layout.Hi - 16));
        foreach (var (key, semi) in ComputerKeyboard.Map) _computerNotes[key] = semi;

        _pause = new PauseMenu(app, _session, _options) { Resume = Resume, Restart = Restart, Quit = Quit };
        _results = new ResultsPanel(app, _session, _song) { Retry = Restart, Back = Quit };
        Root.Overlay.Add(_pause);
        Root.Overlay.Add(_results);
    }

    public override void OnEnter()
    {
        App.Audio.Start();
        ResetHud();
    }

    public override void OnLeave()
    {
        App.Audio.AllNotesOff();
        _session.Judged -= OnJudged;
    }

    private void ResetHud()
    {
        _hud.Title = _song.Title;
        _hud.Subtitle = $"{_song.By} · {_song.Level} · ★ {_song.Stars:0.0}".Replace('.', ',');
        _hud.ActiveModCodes.Clear();
        foreach (var m in ModCatalog.All)
            if (_options.IsOn(m.Id)) _hud.ActiveModCodes.Add(m.Code);
        _hud.Board.Clear();
        _hud.Board.Add(("Léa", 412300, false));
        _hud.Board.Add((App.PlayerName, 0, true));
        _hud.Board.Add(("Max", 301120, false));
        _hud.Board.Add(("Noé", 255400, false));
        _hud.Board.Add(("Zoé", 198000, false));
    }

    private void Resume()
    {
        _session.Resume();
        _pause.Hide();
    }

    private void Restart()
    {
        _session.Restart();
        _notes.Reset();
        _keys.ClearKeys();
        _finishedHandled = false;
        _results.Hide();
        _pause.Hide();
        _lastCountdown = -1;
    }

    private void Quit()
    {
        App.Audio.AllNotesOff();
        Manager?.Pop();
    }

    // ---------------------------------------------------------------- input

    private void PlayerNoteOn(int midi, int velocity, long ticks)
    {
        if (_session.Phase == SessionPhase.Paused || _session.Phase == SessionPhase.Finished) return;
        _keys.SetDown(midi, true, HandColor(midi));
        _session.NoteOn(midi, ApplyVelocity(velocity), ticks);
    }

    private void PlayerNoteOff(int midi)
    {
        _keys.SetDown(midi, false);
        _session.NoteOff(midi);
    }

    private int ApplyVelocity(int v)
    {
        // Sensitivity 50 = linear; lower flattens the curve, higher exaggerates it.
        float s = App.Settings.VelocitySensitivity / 50f;
        float x = Math.Clamp(v / 127f, 0, 1);
        return Math.Clamp((int)(MathF.Pow(x, 1f / MathF.Max(0.25f, s)) * 127f), 1, 127);
    }

    private Color HandColor(int midi) => midi < 60 ? _notes.Left : _notes.Right;

    private void PumpMidi()
    {
        App.Midi.Poll();
        while (App.Midi.TryRead(out var m))
        {
            if (m.IsNoteOn) PlayerNoteOn(m.Note, m.Velocity, m.Ticks);
            else if (m.IsNoteOff) PlayerNoteOff(m.Note);
            else if (m.IsSustain) App.Audio.SustainPedal(m.Data2 >= 64);
        }
    }

    private void PumpComputerKeys(UIContext ctx)
    {
        var input = ctx.Input;
        if (ctx.Focus is not null) return;
        foreach (var (key, semi) in ComputerKeyboard.Map)
        {
            int midi = _computerBase + semi;
            if (!_session.Layout.Contains(midi)) continue;
            if (input.Pressed(key)) PlayerNoteOn(midi, 96, Stopwatch.GetTimestamp());
            if (input.Released(key)) PlayerNoteOff(midi);
        }
    }

    // ---------------------------------------------------------------- events

    private void OnJudged(JudgeEvent e)
    {
        _lastEvent = _session.EventCounter;
        if (e.WrongKey)
        {
            _hud.JudgementText = "Mauvaise note";
            _hud.JudgementColor = Colors.Red;
            _judgeTimer = 0.7f;
            return;
        }
        switch (e.Judgement)
        {
            case Judgement.Perfect: _hud.JudgementText = "Parfait !"; _hud.JudgementColor = Colors.GreenBright; break;
            case Judgement.Good: _hud.JudgementText = "Bien"; _hud.JudgementColor = Colors.Blue; break;
            default: _hud.JudgementText = "Raté"; _hud.JudgementColor = Colors.Red; break;
        }
        _judgeTimer = 0.75f;
        _hud.ComboPulse = 1;
        if (e.Judgement != Judgement.Miss)
        {
            _hud.TimingOffset = (float)(e.ErrorMs / 1000.0);
            _timingTimer = 1.3f;
            var key = _keys.KeyRect(e.Midi);
            _effects.Hit(key.CenterX, _keyboard.Y, key.W, e.Midi < 60 ? _notes.Left : _notes.Right, e.Judgement == Judgement.Perfect);
        }
    }

    // ---------------------------------------------------------------- update

    public override void Update(UIContext ctx)
    {
        float dt = ctx.Dt;
        var input = ctx.Input;

        PumpMidi();
        if (_session.Phase != SessionPhase.Paused) PumpComputerKeys(ctx);

        if (input.Pressed(Keys.Escape) || input.Pressed(Keys.Space) && _session.Phase != SessionPhase.Finished && ctx.Focus is null)
        {
            if (_session.Phase == SessionPhase.Paused) Resume();
            else if (_session.Phase is SessionPhase.Playing or SessionPhase.Countdown) { _session.Pause(); _pause.Show(); }
            else if (_session.Phase == SessionPhase.Finished && input.Pressed(Keys.Escape)) Quit();
        }
        // Click on the HUD pause button (skin element)
        if (input.LeftPressed && _skin.Find(SkinScreen.Game, "pause") is { Hidden: false } pb
            && new RectF(pb.X, pb.Y, pb.W, pb.H).Contains(ctx.Mouse) && _session.Phase is SessionPhase.Playing or SessionPhase.Countdown)
        {
            _session.Pause();
            _pause.Show();
        }

        _session.Update(dt);

        if (_session.Phase == SessionPhase.Finished && !_finishedHandled)
        {
            _finishedHandled = true;
            int score = _session.Score.Score;
            string id = _song.Id;
            App.Settings.PlayCounts[id] = App.Settings.PlayCounts.GetValueOrDefault(id) + 1;
            if (_options.IsRanked && score > App.Settings.BestScores.GetValueOrDefault(id)) App.Settings.BestScores[id] = score;
            App.Settings.Save();
            _results.Show();
        }

        // Light keys for app-played notes too (they are "demonstrated" to the player).
        SyncAutoKeys();
        UpdateHud(dt);
        _effects.Update(dt);
        if (_session.Phase == SessionPhase.Countdown)
        {
            int n = (int)Math.Ceiling(_session.CountdownRemaining);
            if (n != _lastCountdown) { _lastCountdown = n; _countdownPulse = 1; if (n > 0) App.Audio.Click(n == 3); }
        }
        _countdownPulse = MathF.Max(0, _countdownPulse - dt * 2.5f);
        base.Update(ctx);
    }

    private void SyncAutoKeys()
    {
        var notes = _session.Notes;
        double pos = _session.Clock.Position;
        // Only keys that the app plays (not mine) are mirrored here; the player's keys are set by input.
        for (int i = 0; i < notes.Length; i++)
        {
            var n = notes[i];
            if (n.Start > pos + 0.05) break;
            if (n.Mine) continue;
            bool on = n.AutoOn && !n.AutoOff;
            if (on != _keys.IsDown(n.Midi) && !_session.IsPressed(n.Midi)) _keys.SetDown(n.Midi, on, Colors.Alpha(HandColor(n.Midi), 0.9f));
        }
    }

    private void UpdateHud(float dt)
    {
        var sc = _session.Score;
        _hud.Progress = (float)_session.Progress;
        _hud.Energy = (float)(sc.Energy / 100.0);
        _hud.Score = sc.Score;
        _hud.Accuracy = (float)(sc.Accuracy / 100.0);
        _hud.Combo = sc.Combo;
        _hud.Perfect = sc.Perfect; _hud.Good = sc.Good; _hud.Miss = sc.Miss;
        double pos = Math.Max(0, _session.Clock.Position), total = _session.TotalSeconds;
        _hud.Position = $"Mesure {Math.Min(_session.CurrentBar, _session.TotalBars)} / {_session.TotalBars} · {Clock(pos)} / {Clock(total)}";
        _judgeTimer = MathF.Max(0, _judgeTimer - dt);
        _timingTimer = MathF.Max(0, _timingTimer - dt);
        _hud.JudgementAlpha = Math.Clamp(_judgeTimer / 0.3f, 0, 1);
        _hud.TimingAlpha = Math.Clamp(_timingTimer / 0.5f, 0, 1);
        _hud.ComboPulse = MathF.Max(0, _hud.ComboPulse - dt * 6);
        // Live leaderboard: the player's row tracks their score and re-sorts.
        for (int i = 0; i < _hud.Board.Count; i++)
            if (_hud.Board[i].me) _hud.Board[i] = (_hud.Board[i].name, sc.Score, true);
        _hud.Board.Sort((a, b) => b.score.CompareTo(a.score));
    }

    private static string Clock(double seconds)
    {
        int s = (int)Math.Max(0, seconds);
        return $"{s / 60}:{s % 60:00}";
    }

    // ---------------------------------------------------------------- draw

    public override void Draw(Renderer2D r, UIContext ctx)
    {
        var theme = _skin.Theme;
        var bg = ColorUtil.FromArgb(SkinColor.Parse(theme.Bg));
        r.Rect(new RectF(0, 0, 1920, 1080), bg);
        DrawLanes(r);

        float hitY = _keyboard.Y;
        bool names = _options.ShowNames || _options.IsOn("names");
        _notes.Draw(r, _session, _keys, 0, hitY, names);
        if (_session.IsTorch) DrawTorch(r, hitY);

        // Hit line
        if (_hitline is { Hidden: false } hl)
        {
            SkinHud.Begin(r, hl);
            r.Rect(new RectF(hl.X, hl.Y, hl.W, hl.H), ColorUtil.FromArgb(SkinColor.Parse(theme.Line)));
            SkinHud.End(r);
        }
        if (!_keyboard.Hidden)
        {
            SkinHud.Begin(r, _keyboard);
            r.RoundRect(new RectF(_keyboard.X, _keyboard.Y, _keyboard.W, _keyboard.H), 0, Colors.PianoBed);
            SkinHud.End(r);
        }
        // Piano keys (element of the tree, also handles mouse play)
        _keys.Alpha = _keyboard.O / 100f;
        _keys.Visible = !_keyboard.Hidden;
        DrawGuides(r);
        base.DrawContentOnly(r, ctx);

        _effects.Draw(r);

        foreach (var e in _skin.Game)
        {
            if (e.Hidden || !SkinHud.IsHudElement(e.Type)) continue;
            SkinHud.Begin(r, e);
            SkinHud.Draw(r, e, _hud, theme);
            SkinHud.End(r);
        }

        if (_session.WaitingForPlayer && _session.Phase == SessionPhase.Playing)
            r.Text("En attente de la bonne note…", new RectF(0, hitY - 90, 1920, 40), 22, FontWeight.ExtraBold, Colors.Alpha(Colors.Ink, 0.8f), HAlign.Center, VAlign.Middle);
        if (_session.Phase == SessionPhase.Countdown) DrawCountdown(r);

        base.DrawOverlayOnly(r, ctx);
    }

    private void DrawLanes(Renderer2D r)
    {
        var layout = _session.Layout;
        float u = _keys.Bounds.W / layout.WhiteCount;
        float x0 = _keys.Bounds.X;
        float h = _keyboard.Y;
        int i = 0;
        foreach (var k in layout.Keys)
        {
            if (k.IsBlack) continue;
            if (i % 2 == 0) r.Rect(new RectF(x0 + k.X * u, 0, u, h), Colors.Alpha(Color.White, 0.022f));
            if (NoteNames.PitchClass(k.Midi) == 0) r.Rect(new RectF(x0 + k.X * u - 1, 0, 2, h), Colors.GameOctaveLine);
            i++;
        }
    }

    private void DrawGuides(Renderer2D r)
    {
        if (!_session.GuideKeys || _session.Phase != SessionPhase.Playing) return;
        foreach (var k in _session.Layout.Keys)
            if (_session.IsNextExpected(k.Midi))
            {
                var kr = _keys.KeyRect(k.Midi);
                r.RoundRect(new RectF(kr.X, kr.Y, kr.W - 3, kr.H), 6, Colors.Alpha(Colors.Yellow, 0.35f));
            }
    }

    private void DrawTorch(Renderer2D r, float hitY)
    {
        // Narrow the view: darken everything above a band around the hit line.
        r.VerticalGradient(new RectF(0, 0, 1920, hitY - 330), 0, Colors.Alpha(bgBlack, 0.97f), Colors.Alpha(bgBlack, 0.97f));
        r.VerticalGradient(new RectF(0, hitY - 330, 1920, 330), 0, Colors.Alpha(bgBlack, 0.97f), Colors.Alpha(bgBlack, 0));
    }

    private static readonly Color bgBlack = new(11, 16, 21);

    private void DrawCountdown(Renderer2D r)
    {
        int n = (int)Math.Ceiling(_session.CountdownRemaining);
        if (n <= 0) return;
        float size = 180 * (1 + _countdownPulse * 0.25f);
        r.PushOpacity(0.6f + 0.4f * _countdownPulse);
        r.Text(n.ToString(), new RectF(0, 300, 1920, 220), size, FontWeight.Black, Colors.Ink, HAlign.Center, VAlign.Middle);
        r.PopOpacity();
        r.Text("Prépare-toi", new RectF(0, 520, 1920, 40), 24, FontWeight.ExtraBold, Colors.InkMuted, HAlign.Center, VAlign.Middle);
        if (_session.Fit.Adapted)
            r.Text(_session.Fit.Describe(), new RectF(0, 562, 1920, 30), 17, FontWeight.Bold, Colors.Yellow, HAlign.Center, VAlign.Middle);
    }
}
