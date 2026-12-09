using Microsoft.Xna.Framework;
using Noctave.Engine.Input;
using Noctave.Engine.Music;
using Noctave.Engine.Settings;
using Noctave.Framework.Graphics;
using Noctave.Framework.Text;
using Noctave.UI.Components;
using Noctave.UI.Layout;
using Noctave.UI.Navigation;
using Noctave.UI.Themes;

namespace Noctave.UI.Screens;

/// <summary>"Réglons ton piano": two key presses (highest then lowest) detect the keyboard size.</summary>
public sealed class CalibrationScreen : Screen
{
    private readonly CalibrationSession _session = new();
    private readonly PianoKeyboard _keys;
    private readonly Button _again, _confirm, _start, _recal;
    private readonly Func<Screen> _next;
    private bool _confirmed;
    private float _flash;

    public override Color Background => Colors.TopBar;

    public CalibrationScreen(AppServices app, Func<Screen> next) : base(app)
    {
        _next = next;
        _keys = Root.Content.Add(new PianoKeyboard
        {
            Bounds = new RectF(260 + 6, 541, 1388, 200), Layout = new PianoLayout(21, 108), Playable = true, DrawBed = true,
            TopLineThickness = 5, ShowLabels = false,
        });
        _keys.NoteDown = midi => Press(midi);
        var secondary = ButtonStyle.Action(Colors.TopBar, Colors.Border, Colors.Ink);
        secondary.Radius = 16; secondary.Border = Colors.Border; secondary.BorderWidth = 2; secondary.BandHeight = 0; secondary.Content = ButtonContent.Horizontal;
        secondary.LabelSize = 15;
        _again = Root.Content.Add(new Button { Label = "RECOMMENCER", Style = secondary, Bounds = new RectF(652, 812, 240, 60), Clicked = Reset });
        _recal = Root.Content.Add(new Button { Label = "RECALIBRER", Style = secondary, Bounds = new RectF(652, 812, 240, 60), Clicked = Reset });
        _confirm = Root.Content.Add(new Button { Label = "CONFIRMER LA CALIBRATION", Style = ConfirmStyle(), Bounds = new RectF(908, 812, 360, 60), Clicked = Confirm });
        _start = Root.Content.Add(new Button { Label = "COMMENCER", Style = ConfirmStyle(), Bounds = new RectF(908, 812, 360, 60), Clicked = Begin });
        _start.FillOverride = Colors.Green;
    }

    private static ButtonStyle ConfirmStyle()
    {
        var s = ButtonStyle.Action(Colors.Green, Colors.GreenShadow, Colors.OnGreenBright);
        s.Radius = 16; s.BandHeight = 4; s.LabelSize = 15; s.Content = ButtonContent.Horizontal;
        return s;
    }

    public override void OnEnter()
    {
        var existing = App.Piano;
        if (existing is not null) { _confirmed = true; }
    }

    /// <summary>Notes coming from the physical piano (MIDI) also drive the calibration.</summary>
    public void PressFromMidi(int midi)
    {
        _keys.SetDown(midi, true);
        Press(midi);
    }

    private void Press(int midi)
    {
        if (_confirmed) return;
        _session.Press(midi);
        _flash = 1;
        App.Audio.NoteOn(midi, 90);
    }

    private void Reset()
    {
        _session.Reset();
        _confirmed = false;
    }

    private void Confirm()
    {
        if (_session.Result is not { } res) return;
        App.Piano = res;
        PianoStore.Save(res);
        _confirmed = true;
    }

    private void Begin() => Manager?.ReplaceAll(_next());

    public override void Update(UIContext ctx)
    {
        var step = _session.Current;
        bool done = step == CalibrationSession.Step.Done;
        _again.Visible = !_confirmed && (done || _session.High is not null);
        _confirm.Visible = !_confirmed && done;
        _recal.Visible = _confirmed;
        _start.Visible = _confirmed;
        _again.Bounds = new RectF(652, 812, 240, 60);
        _confirm.Bounds = new RectF(908, 812, 360, 60);
        _confirm.Disabled = !done;
        _flash = MathF.Max(0, _flash - ctx.Dt * 3);

        base.Update(ctx);
    }

    public override void Draw(Renderer2D r, UIContext ctx)
    {
        r.Rect(new RectF(0, 0, 1920, 1080), Colors.TopBar);
        r.Text("Noctave", new RectF(48, 34, 300, 48), 32, FontWeight.Black, Colors.Green, HAlign.Left, VAlign.Middle);

        bool connected = App.Midi.State == MidiConnectionState.Connected;
        string status = connected ? $"Piano MIDI connecté · {App.Midi.DeviceName}" : "Aucun piano MIDI détecté";
        float cw = r.MeasureText(status, 15, FontWeight.ExtraBold) + 18 + 20 + 10 + 4;
        var chip = new RectF(1920 - 48 - cw, 36, cw, 48);
        r.RoundRect(chip, 14, Color.Transparent, Colors.Border, 2);
        r.Circle(chip.X + 18 + 5, chip.CenterY, 5, connected ? Colors.Green : Colors.Orange);
        r.Text(status, new RectF(chip.X + 38, chip.Y, chip.W - 40, chip.H), 15, FontWeight.ExtraBold, Colors.Ink, HAlign.Left, VAlign.Middle);

        r.Text("Réglons ton piano", new RectF(260, 205, 1400, 58), 48, FontWeight.Black, Colors.Ink, HAlign.Center, VAlign.Middle);
        r.Text("Deux notes suffisent pour détecter sa taille. L’écran de jeu s’adaptera tout seul.",
            new RectF(260, 268, 1400, 28), 19, FontWeight.Bold, Colors.InkMuted, HAlign.Center, VAlign.Middle);

        var nt = App.Settings.Notation;
        var step = _session.Current;
        DrawStep(r, 0, "1", "Touche la plus à droite", _session.High is { } h ? NoteNames.LabelWithOctave(h, nt) : "En attente", step == CalibrationSession.Step.High, _session.High is not null);
        DrawStep(r, 1, "2", "Touche la plus à gauche", _session.Low is { } l ? NoteNames.LabelWithOctave(l, nt) : "En attente", step == CalibrationSession.Step.Low, _session.Low is not null);
        string size = _session.Result is { } res ? $"{res.Size} touches" : _confirmed && App.Piano is { } p ? $"{p.Size} touches" : "—";
        DrawStep(r, 2, "3", "Taille détectée", size, step == CalibrationSession.Step.Done && !_confirmed, _confirmed);

        string title, sub;
        if (_confirmed)
        {
            title = "Piano calibré";
            sub = App.Piano is { } cp ? $"Clavier de {cp.Size} touches : de {cp.Describe(nt)}." : "";
        }
        else if (step == CalibrationSession.Step.High) { title = "Appuie sur la touche la plus à droite →"; sub = "Joue la note la plus aiguë de ton clavier."; }
        else if (step == CalibrationSession.Step.Low) { title = "Appuie sur la touche la plus à gauche ←"; sub = "Joue la note la plus grave de ton clavier."; }
        else { title = $"{_session.Result!.Size} touches détectées"; sub = "Confirme pour enregistrer cette taille de clavier."; }
        r.Text(title, new RectF(260, 412, 1400, 36), 28, FontWeight.Black, Colors.Ink, HAlign.Center, VAlign.Middle);
        r.Text(sub, new RectF(260, 453, 1400, 24), 17, FontWeight.Bold, Colors.InkMuted, HAlign.Center, VAlign.Middle);
        if (_session.Error.Length > 0 && !_confirmed)
            r.Text(_session.Error, new RectF(260, 488, 1400, 22), 15, FontWeight.ExtraBold, ColorUtil.Hex("#ff9c9c"), HAlign.Center, VAlign.Middle);

        base.Draw(r, ctx);
        r.Text("Maquette : clique sur ce clavier pour simuler la touche jouée sur ton piano.", new RectF(260, 769, 1400, 22), 14, FontWeight.Bold, Colors.InkMuted, HAlign.Center, VAlign.Middle);
    }

    private void DrawStep(Renderer2D r, int index, string num, string caption, string value, bool active, bool done)
    {
        float w = (1400 - 24) / 3f;
        var box = new RectF(260 + index * (w + 12), 317, w, 70);
        var border = done ? Colors.Green : active ? Colors.Blue : Colors.Border;
        var fill = done ? Colors.Alpha(Colors.Green, 0.12f) : active ? Colors.PanelRaised : Color.Transparent;
        r.RoundRect(box, 14, fill, border, 2);
        r.RoundRect(new RectF(box.X + 16, box.CenterY - 14, 28, 28), 8, Colors.PanelDeep);
        r.Text(num, new RectF(box.X + 16, box.CenterY - 14, 28, 28), 14, FontWeight.Black, Colors.Ink, HAlign.Center, VAlign.Middle);
        r.Text(caption, new RectF(box.X + 54, box.Y + 12, box.W - 60, 20), 14, FontWeight.ExtraBold, Colors.InkMuted, HAlign.Left, VAlign.Middle);
        r.Text(value, new RectF(box.X + 54, box.Y + 33, box.W - 60, 24), 17, FontWeight.Black, Colors.Ink, HAlign.Left, VAlign.Middle);
    }
}
