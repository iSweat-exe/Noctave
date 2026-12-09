using Microsoft.Xna.Framework;
using Noctave.Engine.Gameplay;
using Noctave.Framework.Graphics;
using Noctave.Framework.Text;
using Noctave.UI.Animation;
using Noctave.UI.Components;
using Noctave.UI.Layout;
using Noctave.UI.Navigation;
using Noctave.UI.Themes;

namespace Noctave.Game.Screens;

/// <summary>Pause overlay: resume / restart / quit plus quick speed, hand and note-name options.</summary>
public sealed class PauseMenu : UIContainer
{
    private readonly UIAnimation _in = new();
    private readonly GameplaySession _session;
    private readonly GameOptions _options;
    private readonly Slider _speed;
    private readonly Toggle _names, _wait;
    private bool _open;

    public Action? Resume { get; set; }
    public Action? Restart { get; set; }
    public Action? Quit { get; set; }

    public PauseMenu(AppServices app, GameplaySession session, GameOptions options)
    {
        _session = session;
        _options = options;
        Bounds = new RectF(0, 0, 1920, 1080);
        BlocksInput = true;
        Visible = false;
        const float px = 660, pw = 600;
        _speed = Add(new Slider { Min = 25, Max = 200, Step = 5, Value = options.SpeedPercent, Fill = Colors.Blue, Bounds = new RectF(px + 40, 478, pw - 80, 36) });
        _speed.Changed = v =>
        {
            options.SpeedPercent = (int)v;
            session.Clock.SetSpeed(v / 100.0);
            session.Score.Multiplier = options.ScoreMultiplier();
        };
        _names = Add(new Toggle { Value = options.ShowNames, Bounds = new RectF(px + pw - 40 - 60, 530, 60, 44) });
        _names.Changed = v => options.ShowNames = v;
        _wait = Add(new Toggle { Value = options.Wait, Bounds = new RectF(px + pw - 40 - 60, 584, 60, 44) });
        _wait.Changed = v => { options.Wait = v; session.Score.Multiplier = options.ScoreMultiplier(); };
        Add(new Button { Label = "Reprendre", Icon = Icon.Play, Style = ButtonStyle.Action(Colors.Green, Colors.GreenShadow, Colors.OnGreenBright), Bounds = new RectF(px + 40, 650, pw - 80, 56), Clicked = () => Resume?.Invoke() });
        Add(new Button { Label = "Recommencer", Icon = Icon.Repeat, Style = ButtonStyle.Action(Colors.Blue, Colors.BlueShadow, Colors.BlueInk), Bounds = new RectF(px + 40, 716, (pw - 96) / 2, 52), Clicked = () => Restart?.Invoke() });
        Add(new Button { Label = "Quitter", Icon = Icon.Close, Style = ButtonStyle.Action(Colors.Red, Colors.RedShadow, ColorUtil.Hex("#2b0505")), Bounds = new RectF(px + 40 + (pw - 96) / 2 + 16, 716, (pw - 96) / 2, 52), Clicked = () => Quit?.Invoke() });
    }

    public void Show()
    {
        _open = true;
        Visible = true;
        _speed.Value = _options.SpeedPercent;
        _names.Value = _options.ShowNames;
        _wait.Value = _options.Wait;
        _in.Snap(0);
        _in.AnimateTo(1, 0.14f, EasingKind.EaseOutCubic);
    }

    public void Hide() { _open = false; Visible = false; }

    public override void Update(UIContext ctx)
    {
        if (!_open) return;
        _in.Update(ctx.Dt);
        base.Update(ctx);
    }

    public override void Draw(Renderer2D r, UIContext ctx)
    {
        if (!_open) return;
        float t = _in.Value;
        r.PushOpacity(t);
        r.Rect(Rect, Colors.Alpha(ColorUtil.Hex("#0b1015"), 0.82f));
        const float px = 660, pw = 600;
        var panel = new RectF(px, 300 + (1 - t) * 16, pw, 500);
        r.RoundRect(new RectF(panel.X, panel.Y + 6, panel.W, panel.H), 24, Colors.Border);
        r.RoundRect(panel, 24, Colors.Panel, Colors.Border, 2);
        r.Text("Pause", new RectF(panel.X, panel.Y + 28, panel.W, 60), 48, FontWeight.Black, Colors.Ink, HAlign.Center, VAlign.Middle);
        r.Text($"{_session.Info.Title} · {_session.Info.By}", new RectF(panel.X + 30, panel.Y + 96, panel.W - 60, 28), 17, FontWeight.ExtraBold, Colors.InkMuted, HAlign.Center, VAlign.Middle, true);
        r.Text($"Score {_session.Score.Score:N0}".Replace(',', ' ') + $" · Combo max {_session.Score.MaxCombo}", new RectF(panel.X + 30, panel.Y + 130, panel.W - 60, 28), 17, FontWeight.Black, Colors.Yellow, HAlign.Center, VAlign.Middle);
        r.Text("Vitesse", new RectF(700, 440, 300, 28), 17, FontWeight.ExtraBold, Colors.Ink, HAlign.Left, VAlign.Middle);
        r.Text($"{_options.SpeedPercent} %", new RectF(1260 - 40 - 140, 440, 140, 28), 17, FontWeight.Black, Colors.BlueLight, HAlign.Right, VAlign.Middle);
        r.Text("Noms des notes", new RectF(700, 530, 400, 44), 17, FontWeight.ExtraBold, Colors.Ink, HAlign.Left, VAlign.Middle);
        r.Text("Attendre la bonne note", new RectF(700, 584, 400, 44), 17, FontWeight.ExtraBold, Colors.Ink, HAlign.Left, VAlign.Middle);
        base.Draw(r, ctx);
        r.PopOpacity();
    }
}
