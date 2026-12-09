using Microsoft.Xna.Framework.Input;
using Noctave.Framework.Graphics;
using Noctave.UI.Components;
using Noctave.UI.Layout;
using Noctave.UI.Overlays;

namespace Noctave.UI.Navigation;

/// <summary>Base of the menu screens: top navigation bar, settings drawer, Ctrl+O shortcut and toast line.</summary>
public abstract class MenuScreen : Screen
{
    protected NavigationBar Bar { get; }
    protected SettingsOverlay Settings { get; }
    /// <summary>Factories used by the bar; assigned by the host so screens stay decoupled.</summary>
    public static ScreenFactory Factory { get; set; } = null!;

    protected string ToastText { get; set; } = "";
    private float _toastTime;

    protected MenuScreen(AppServices app, string active) : base(app)
    {
        Bar = new NavigationBar(app) { Active = active };
        Bar.OpenSettings = () => Settings!.Toggle();
        Bar.OpenMidi = () => Settings!.Toggle(1);
        Bar.GoHome = () => { if (active != "home") Manager?.ReplaceAll(Factory.Home()); };
        Bar.GoTrain = () => { if (active != "home") Manager?.ReplaceAll(Factory.Home()); Factory.OpenTrainMenu?.Invoke(); };
        Bar.GoSongs = () => { if (active != "songs") Manager?.Push(Factory.Songs()); };
        Bar.GoRanked = () => Toast("Classement en ligne : bientôt disponible");
        Bar.GoSkins = () => { if (active != "skins") Manager?.Push(Factory.Skins()); };
        Bar.GoFriends = () => Toast("Amis : bientôt disponible");
        Settings = new SettingsOverlay(app) { RecalibrateRequested = () => Manager?.ReplaceAll(Factory.Calibration()) };
    }

    /// <summary>Call after adding the screen's own content so the bar and drawer end on top.</summary>
    protected void AttachChrome()
    {
        Root.Content.Add(Bar);
        Root.Content.Add(Settings);
    }

    public void Toast(string text)
    {
        ToastText = text;
        _toastTime = 2.6f;
    }

    public override bool HandlesEscape => Settings.IsOpen;

    public override void Update(UIContext ctx)
    {
        var input = ctx.Input;
        if (input.Ctrl && input.Pressed(Keys.O)) Settings.Toggle();
        if (Settings.IsOpen && input.Pressed(Keys.Escape) && ctx.Focus is null) Settings.Close();
        Bar.SettingsOpen = Settings.IsOpen;
        if (_toastTime > 0) _toastTime -= ctx.Dt;
        ctx.Toast = Toast;
        base.Update(ctx);
    }

    protected float ToastAlpha => Math.Clamp(_toastTime * 2, 0, 1);
}

/// <summary>Creates screens on demand so they can navigate to each other without direct references.</summary>
public sealed class ScreenFactory
{
    public Func<Screen> Home { get; set; } = null!;
    public Func<Screen> Songs { get; set; } = null!;
    public Func<Screen> Skins { get; set; } = null!;
    public Func<Screen> Calibration { get; set; } = null!;
    public Action? OpenTrainMenu { get; set; }
}
