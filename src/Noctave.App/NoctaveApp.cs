using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using Noctave.Audio;
using Noctave.Engine.Audio;
using Noctave.Engine.Core;
using Noctave.Engine.Gameplay;
using Noctave.Engine.Input;
using Noctave.Engine.Music;
using Noctave.Engine.Settings;
using Noctave.Engine.Songs;
using Noctave.Framework.Core;
using Noctave.Framework.Graphics;
using Noctave.Framework.Text;
using Noctave.Game.Screens;
using Noctave.Platform.Midi;
using Noctave.UI.Layout;
using Noctave.UI.Navigation;
using Noctave.UI.Screens;
using Noctave.UI.Themes;

namespace Noctave.App;

/// <summary>Composition root: wires settings, audio backend, MIDI backend and the screen stack onto the MonoGame host.</summary>
internal sealed class NoctaveApp : GameHost
{
    private readonly ScreenManager _screens = new();
    private readonly UIContext _ctx = new();
    private AppServices _app = null!;
    private IAudioEngine _audio = new NullAudioEngine();
    private IMidiInput _midi = new NullMidiInput();
    private double _time;

    public NoctaveApp() : base("Noctave")
    {
    }

    protected override Color LetterboxColor => _screens.Background;

    protected override void LoadApp(Renderer2D renderer)
    {
        var settings = GameSettings.Load();
        ApplyDisplay(settings.Fullscreen, settings.VSync, settings.FrameRateCap);

        try
        {
            var engine = new AudioEngine();
            engine.Start();
            _audio = engine;
        }
        catch (Exception e)
        {
            // No audio device: the game stays playable (silent).
            System.Diagnostics.Debug.WriteLine("Audio disabled: " + e.Message);
        }
        _midi = new WinMmMidiInput();
        _midi.Connect(settings.MidiDevice);

        _app = new AppServices
        {
            Settings = settings,
            Library = SongLibrary.Load(AppPaths.Songs),
            Audio = _audio,
            Midi = _midi,
            Piano = PianoStore.Load(),
            PlayerName = Environment.UserName,
        };
        _app.ApplyAudioSettings();
        _app.SettingsChanged = () => ApplyDisplay(_app.Settings.Fullscreen, _app.Settings.VSync, _app.Settings.FrameRateCap);
        _app.Quit = Exit;
        _app.StartGame = (song, options) => _screens.Push(new GameplayScreen(_app, song, options));

        MenuScreen.Factory = new ScreenFactory
        {
            Home = () => new HomeScreen(_app),
            Songs = () => new SongsScreen(_app),
            Skins = () => new SkinsScreen(_app),
            Calibration = () => new CalibrationScreen(_app, () => new HomeScreen(_app)),
        };

        Screen first = _app.Piano is null
            ? new CalibrationScreen(_app, () => new HomeScreen(_app))
            : new HomeScreen(_app);
        _screens.Push(first);
    }

    protected override void UpdateApp(double dt)
    {
        _time += dt;
        _ctx.Input = Input;
        _ctx.Renderer = Renderer;
        _ctx.Dt = (float)dt;
        _ctx.Time = _time;
        _ctx.Frame++;

        if ((Input.Alt && Input.Pressed(Keys.Enter)) || Input.Pressed(Keys.F11))
        {
            _app.Settings.Fullscreen = !IsFullscreen;
            _app.SaveSettings();
        }

        // The game screen drains MIDI itself; menus use it for calibration or just sound.
        if (_screens.Current is not GameplayScreen)
        {
            _midi.Poll();
            while (_midi.TryRead(out var m))
            {
                if (m.IsNoteOn)
                {
                    if (_screens.Current is CalibrationScreen cal) cal.PressFromMidi(m.Note);
                    else _audio.NoteOn(m.Note, m.Velocity);
                }
                else if (m.IsNoteOff) _audio.NoteOff(m.Note);
            }
        }

        _screens.Update(_ctx);
    }

    protected override void DrawApp(Renderer2D r)
    {
        _screens.Draw(r, _ctx);
        if (_app.Settings.ShowFps)
        {
            string text = $"{Stats.AverageFps:0} FPS · 1% low {Stats.OnePercentLowFps:0} · worst {Stats.WorstFrameMs:0.0} ms";
            r.Text(text, new RectF(1500, 1050, 410, 24), 14, FontWeight.ExtraBold, Colors.Yellow, HAlign.Right, VAlign.Middle);
        }
    }

    protected override void UnloadContent()
    {
        _audio.AllNotesOff();
        _midi.Dispose();
        _audio.Dispose();
        base.UnloadContent();
    }
}
