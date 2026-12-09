using Microsoft.Xna.Framework;
using Noctave.Engine.Gameplay;
using Noctave.Engine.Songs;
using Noctave.Framework.Graphics;
using Noctave.Framework.Text;
using Noctave.UI.Animation;
using Noctave.UI.Components;
using Noctave.UI.Layout;
using Noctave.UI.Navigation;
using Noctave.UI.Themes;

namespace Noctave.Game.Screens;

/// <summary>End-of-song summary: grade, score, accuracy, judgement counts and combo.</summary>
public sealed class ResultsPanel : UIContainer
{
    private readonly UIAnimation _in = new();
    private readonly GameplaySession _session;
    private readonly SongInfo _song;
    private readonly AppServices _app;
    private bool _open;
    private float _count;

    public Action? Retry { get; set; }
    public Action? Back { get; set; }

    public ResultsPanel(AppServices app, GameplaySession session, SongInfo song)
    {
        _app = app; _session = session; _song = song;
        Bounds = new RectF(0, 0, 1920, 1080);
        BlocksInput = true;
        Visible = false;
        Add(new Button { Label = "Rejouer", Icon = Icon.Repeat, Style = ButtonStyle.Skewed(Colors.Green, Colors.GreenShadow, Colors.OnGreenBright), Bounds = new RectF(1920 / 2f + 20, 870, 320, 68), Clicked = () => Retry?.Invoke() });
        Add(new Button { Label = "Retour", Icon = Icon.ChevronLeft, Style = ButtonStyle.Skewed(Colors.Tile, Colors.TileShadow, Colors.Ink), Bounds = new RectF(1920 / 2f - 340, 870, 320, 68), Clicked = () => Back?.Invoke() });
    }

    public void Show()
    {
        _open = true; Visible = true; _count = 0;
        _in.Snap(0);
        _in.AnimateTo(1, 0.3f, EasingKind.EaseOutCubic);
    }

    public void Hide() { _open = false; Visible = false; }

    public override void Update(UIContext ctx)
    {
        if (!_open) return;
        _in.Update(ctx.Dt);
        _count = MathF.Min(1, _count + ctx.Dt / 1.2f);
        base.Update(ctx);
    }

    public override void Draw(Renderer2D r, UIContext ctx)
    {
        if (!_open) return;
        float t = _in.Value;
        var sc = _session.Score;
        r.PushOpacity(t);
        r.Rect(Rect, Colors.Alpha(ColorUtil.Hex("#0b1015"), 0.9f));
        string title = _session.Failed ? "Morceau raté" : "Morceau terminé";
        r.Text(title, new RectF(0, 70, 1920, 64), 48, FontWeight.Black, _session.Failed ? Colors.Red : Colors.Ink, HAlign.Center, VAlign.Middle);
        r.Text($"{_song.Title} · {_song.By}", new RectF(0, 136, 1920, 30), 20, FontWeight.ExtraBold, Colors.InkMuted, HAlign.Center, VAlign.Middle);

        string grade = _session.Failed ? "D" : sc.Grade();
        var gc = grade switch { "S" => Colors.Yellow, "A" => Colors.GreenBright, "B" => Colors.Blue, "C" => Colors.Orange, _ => Colors.Red };
        float gs = 260 * (0.85f + 0.15f * t);
        r.Text(grade, new RectF(260, 200, 420, 340), gs, FontWeight.Black, Colors.HudDeep, HAlign.Center, VAlign.Middle);
        r.Text(grade, new RectF(260, 188, 420, 340), gs, FontWeight.Black, gc, HAlign.Center, VAlign.Middle);

        int shown = (int)(sc.Score * Easing.Apply(EasingKind.EaseOutCubic, _count));
        r.Text(SkinHud.Format(shown), new RectF(700, 210, 960, 100), 88, FontWeight.Black, Colors.Ink, HAlign.Left, VAlign.Middle);
        r.Text($"{sc.Accuracy:0.00} % de précision".Replace('.', ','), new RectF(700, 316, 960, 40), 26, FontWeight.Black, Colors.Yellow, HAlign.Left, VAlign.Middle);

        var rows = new (string label, string v, Color c)[]
        {
            ("Parfait", sc.Perfect.ToString(), Colors.GreenBright), ("Bien", sc.Good.ToString(), Colors.Blue),
            ("Raté", sc.Miss.ToString(), Colors.Red), ("Combo max", $"{sc.MaxCombo}×", Colors.Ink),
        };
        for (int i = 0; i < rows.Length; i++)
        {
            var box = new RectF(700 + i * 240, 390, 224, 110);
            r.RoundRect(box, 18, Colors.HudPanel, Colors.HudLine, 2);
            r.Text(rows[i].label, new RectF(box.X, box.Y + 14, box.W, 28), 17, FontWeight.ExtraBold, Colors.InkMuted, HAlign.Center, VAlign.Middle);
            r.Text(rows[i].v, new RectF(box.X, box.Y + 44, box.W, 56), 44, FontWeight.Black, rows[i].c, HAlign.Center, VAlign.Middle);
        }
        var o = _session.Options;
        string rank = o.IsRanked ? "Score classé" : "Non classé (modes actifs)";
        r.Text($"{o.Summary()} · Vitesse {o.SpeedPercent} % · Score ×{o.ScoreMultiplier():0.00} · {rank}",
            new RectF(0, 560, 1920, 30), 18, FontWeight.ExtraBold, o.IsRanked ? Colors.GreenBright : Colors.Orange, HAlign.Center, VAlign.Middle);
        int best = _app.Settings.BestScores.GetValueOrDefault(_song.Id);
        r.Text(best > 0 ? $"Meilleur score : {SkinHud.Format(best)}" : "", new RectF(0, 600, 1920, 30), 18, FontWeight.ExtraBold, Colors.InkMuted, HAlign.Center, VAlign.Middle);
        base.Draw(r, ctx);
        r.PopOpacity();
    }
}
