using System.Runtime;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using Noctave.Framework.Graphics;
using Noctave.Framework.Input;
using Noctave.Framework.Text;

namespace Noctave.Framework.Core;

/// <summary>
/// MonoGame (DirectX 11) host: window, device setup, renderer, input snapshot, frame pacing.
/// The application derives from it and implements <see cref="LoadApp"/>, <see cref="UpdateApp"/> and <see cref="DrawApp"/>.
/// </summary>
public abstract class GameHost : Game
{
    private readonly GraphicsDeviceManager _graphics;
    private readonly FramePacer _pacer = new();
    private readonly FrameStats _stats = new();
    private Renderer2D? _renderer;

    protected GameHost(string title)
    {
        _graphics = new GraphicsDeviceManager(this)
        {
            GraphicsProfile = GraphicsProfile.HiDef,
            PreferredBackBufferWidth = 1600,
            PreferredBackBufferHeight = 900,
            PreferMultiSampling = true,
            SynchronizeWithVerticalRetrace = false,
            HardwareModeSwitch = false,
        };
        Window.Title = title;
        Window.AllowUserResizing = true;
        IsMouseVisible = true;
        IsFixedTimeStep = false;      // update + draw as fast as the pacer allows
        InactiveSleepTime = TimeSpan.FromMilliseconds(50);
        Content.RootDirectory = "Content";
        Window.TextInput += (_, e) => Input.OnTextInput(e.Character);
    }

    public InputState Input { get; } = new();
    public Renderer2D Renderer => _renderer ?? throw new InvalidOperationException("Renderer not ready.");
    public FrameStats Stats => _stats;
    public int FrameRateCap { get; private set; }
    public bool VSync => _graphics.SynchronizeWithVerticalRetrace;
    public bool IsFullscreen => _graphics.IsFullScreen;

    /// <summary>Colour of the bars around the 16:9 virtual canvas.</summary>
    protected virtual Color LetterboxColor => Color.Black;

    /// <summary>Directory containing the Nunito TTF files.</summary>
    protected virtual string FontDirectory => Path.Combine(AppContext.BaseDirectory, "assets", "fonts");

    public void ApplyDisplay(bool fullscreen, bool vsync, int fpsCap)
    {
        if (fullscreen != _graphics.IsFullScreen)
        {
            if (fullscreen)
            {
                _graphics.PreferredBackBufferWidth = GraphicsAdapter.DefaultAdapter.CurrentDisplayMode.Width;
                _graphics.PreferredBackBufferHeight = GraphicsAdapter.DefaultAdapter.CurrentDisplayMode.Height;
            }
            else
            {
                _graphics.PreferredBackBufferWidth = 1600;
                _graphics.PreferredBackBufferHeight = 900;
            }
            _graphics.IsFullScreen = fullscreen;
        }
        _graphics.SynchronizeWithVerticalRetrace = vsync;
        _graphics.ApplyChanges();
        FrameRateCap = fpsCap;
        _pacer.SetTarget(vsync ? 0 : fpsCap);
    }

    protected override void Initialize()
    {
        GCSettings.LatencyMode = GCLatencyMode.SustainedLowLatency;
        base.Initialize();
    }

    protected override void LoadContent()
    {
        Effect? effect = null;
        try
        {
            effect = Content.Load<Effect>("SdfShape");
        }
        catch (Exception e) when (e is ContentLoadException or FileNotFoundException or DirectoryNotFoundException)
        {
            // Without the compiled shader the renderer degrades to plain rectangles instead of crashing.
            System.Diagnostics.Debug.WriteLine("SdfShape effect missing: " + e.Message);
        }
        var fonts = new FontLibrary(GraphicsDevice, FontDirectory);
        _renderer = new Renderer2D(GraphicsDevice, effect, fonts);
        LoadApp(_renderer);
        base.LoadContent();
    }

    protected override void Update(GameTime gameTime)
    {
        var r = Renderer;
        Input.Update(r.Scale, r.OffsetX, r.OffsetY);
        UpdateApp(gameTime.ElapsedGameTime.TotalSeconds);
        base.Update(gameTime);
    }

    protected override void Draw(GameTime gameTime)
    {
        _stats.Add(gameTime.ElapsedGameTime.TotalSeconds);
        var r = Renderer;
        r.Begin(LetterboxColor);
        DrawApp(r);
        r.End();
        base.Draw(gameTime);
        _pacer.Wait();
    }

    protected abstract void LoadApp(Renderer2D renderer);
    protected abstract void UpdateApp(double dt);
    protected abstract void DrawApp(Renderer2D renderer);

    protected override void UnloadContent()
    {
        _renderer?.Fonts.Dispose();
        _renderer?.Dispose();
        base.UnloadContent();
    }
}
