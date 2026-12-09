using Noctave.Engine.Audio;
using Noctave.Engine.Music;
using Noctave.Engine.Songs;
using Noctave.Engine.Timing;

namespace Noctave.Engine.Gameplay;

public enum SessionPhase
{
    Countdown,
    Playing,
    Paused,
    Finished,
}

/// <summary>
/// One play-through of a song: owns the note states, judges timestamped input against the audio-locked
/// <see cref="SongClock"/>, updates score/energy and drives app-played notes and the metronome.
/// Update() performs no allocation.
/// </summary>
public sealed class GameplaySession
{
    public const double CountdownSeconds = 3.0;
    public const double LeadInSeconds = 1.2;

    private readonly Chart _chart;
    private readonly IAudioEngine _audio;
    private readonly List<int> _autoActive = new(16);
    private readonly bool[] _pressed = new bool[128];
    private int _scanFrom;
    private long _lastBeat = -1;
    private readonly double _loopStart, _loopEnd;
    private readonly double _lastEnd;
    private readonly JudgementWindows _windows;

    public SongInfo Info { get; }
    public PianoLayout Layout { get; }
    public GameOptions Options { get; }
    public SongClock Clock { get; }
    public ScoreState Score { get; } = new();
    public PlayNote[] Notes { get; }
    public KeyboardFitResult Fit { get; }
    public SessionPhase Phase { get; private set; } = SessionPhase.Countdown;
    public double CountdownRemaining { get; private set; } = CountdownSeconds;
    public bool Failed { get; private set; }
    public bool WaitingForPlayer { get; private set; }
    public JudgeEvent LastEvent { get; private set; }
    public long EventCounter { get; private set; }
    public double TotalSeconds => _lastEnd;
    public double Progress => Math.Clamp(Clock.Position / Math.Max(0.001, _lastEnd), 0, 1);
    public double BeatPosition => Clock.Position / _chart.SecondsPerBeat;
    public int CurrentBar => Math.Max(1, (int)Math.Floor(BeatPosition / _chart.BeatsPerBar) + 1);
    public int TotalBars => Math.Max(1, (int)Math.Ceiling(_lastEnd / _chart.SecondsPerBeat / _chart.BeatsPerBar));
    public bool IsDemo => Options.IsOn("demo");
    public bool IsHidden => Options.IsOn("hidden");
    public bool IsTorch => Options.IsOn("torch");
    public bool IsMemory => Options.IsOn("memory");
    public bool GuideKeys => Options.IsOn("guide");
    public bool IsPressed(int midi) => (uint)midi < 128 && _pressed[midi];

    /// <summary>Raised for every judgement (note hit, miss, wrong key).</summary>
    public event Action<JudgeEvent>? Judged;

    public GameplaySession(SongInfo info, Chart chart, PianoLayout layout, GameOptions options, SongClock clock, IAudioEngine audio)
    {
        Info = info;
        _chart = chart;
        Layout = layout;
        Options = options;
        Clock = clock;
        _audio = audio;
        _windows = options.IsOn("strict") ? JudgementWindows.Strict : JudgementWindows.Standard;

        var source = PrepareNotes(chart, options);
        Fit = KeyboardFit.Fit(source, layout.Lo, layout.Hi);
        bool both = options.Hands == HandMode.Both;
        var list = new List<PlayNote>(source.Length);
        var rng = new Random(Info.Id.GetHashCode());
        Dictionary<int, int>? randomMap = options.IsOn("random") ? BuildRandomMap(source, layout, rng) : null;
        foreach (var n in source)
        {
            if (n.Hand == Hand.Left && Fit.LeftHandDropped) continue;
            int midi = n.Midi + (n.Hand == Hand.Right ? Fit.RightShift : Fit.LeftShift);
            if (options.IsOn("mirror")) midi = layout.Lo + layout.Hi - midi;
            if (options.IsOn("domaj") && NoteNames.IsBlack(midi)) midi--;
            if (randomMap is not null && randomMap.TryGetValue(n.Midi, out int r)) midi = r;
            if (!layout.Contains(midi)) continue;
            bool mine = !IsDemo && (both || (options.Hands == HandMode.RightOnly) == (n.Hand == Hand.Right));
            list.Add(new PlayNote
            {
                Midi = midi,
                Start = chart.ToSeconds(n.StartBeat),
                Length = Math.Max(0.08, chart.ToSeconds(n.LengthBeats)),
                Hand = n.Hand,
                Mine = mine,
            });
        }
        Notes = list.OrderBy(n => n.Start).ThenBy(n => n.Midi).ToArray();
        _lastEnd = Notes.Length == 0 ? 1 : Notes.Max(n => n.End) + 0.8;

        double spb = chart.SecondsPerBeat;
        _loopStart = (options.LoopStartBar - 1) * chart.BeatsPerBar * spb;
        _loopEnd = Math.Min(_lastEnd, options.LoopEndBar * chart.BeatsPerBar * spb);

        Score.TotalNotes = Notes.Count(n => n.Mine && (!options.Loop || (n.Start >= _loopStart && n.Start < _loopEnd)));
        Score.Multiplier = options.ScoreMultiplier();

        Clock.SetSpeed(options.SpeedPercent / 100.0);
        Clock.Seek(options.Loop ? _loopStart - LeadInSeconds : -LeadInSeconds);
        Clock.Pause();
    }

    private static ChartNote[] PrepareNotes(Chart chart, GameOptions options)
    {
        IEnumerable<ChartNote> notes = chart.Notes;
        if (options.IsOn("melody"))
            notes = notes.Where(n => n.Hand == Hand.Right);
        if (options.IsOn("melody") || options.IsOn("single"))
        {
            // Keep only the highest note of every chord.
            var kept = new List<ChartNote>();
            foreach (var group in notes.GroupBy(n => (n.Hand, Math.Round(n.StartBeat, 4))))
                kept.Add(group.OrderByDescending(n => n.Midi).First());
            notes = kept;
        }
        return notes.OrderBy(n => n.StartBeat).ToArray();
    }

    private static Dictionary<int, int> BuildRandomMap(ChartNote[] notes, PianoLayout layout, Random rng)
    {
        var distinct = notes.Select(n => n.Midi).Distinct().OrderBy(m => m).ToList();
        var targets = distinct.OrderBy(_ => rng.Next()).ToList();
        var map = new Dictionary<int, int>();
        for (int i = 0; i < distinct.Count; i++) map[distinct[i]] = targets[i];
        return map;
    }

    // ---------------------------------------------------------------- control

    public void Pause()
    {
        if (Phase is SessionPhase.Playing or SessionPhase.Countdown)
        {
            Clock.Pause();
            _audio.AllNotesOff();
            _resumeTo = Phase;
            Phase = SessionPhase.Paused;
        }
    }

    private SessionPhase _resumeTo = SessionPhase.Playing;

    public void Resume()
    {
        if (Phase != SessionPhase.Paused) return;
        Phase = _resumeTo;
        if (Phase == SessionPhase.Playing) Clock.Resume();
    }

    public void Restart()
    {
        foreach (var n in Notes)
        {
            n.Result = Judgement.None; n.ErrorMs = 0; n.Held = false; n.AutoOn = false; n.AutoOff = false;
        }
        Array.Clear(_pressed);
        _autoActive.Clear();
        _audio.AllNotesOff();
        Score.Reset();
        Failed = false;
        WaitingForPlayer = false;
        _scanFrom = 0;
        _lastBeat = -1;
        CountdownRemaining = CountdownSeconds;
        Clock.Seek(Options.Loop ? _loopStart - LeadInSeconds : -LeadInSeconds);
        Clock.Pause();
        Phase = SessionPhase.Countdown;
        EventCounter++;
    }

    // ---------------------------------------------------------------- update

    public void Update(double dt)
    {
        switch (Phase)
        {
            case SessionPhase.Countdown:
                CountdownRemaining -= dt;
                if (CountdownRemaining <= 0)
                {
                    CountdownRemaining = 0;
                    Phase = SessionPhase.Playing;
                    Clock.Resume();
                }
                return;
            case SessionPhase.Playing:
                break;
            default:
                return;
        }

        double pos = Clock.Position;

        if (Options.Loop && pos >= _loopEnd)
        {
            WrapLoop();
            pos = Clock.Position;
        }

        // Wait mode: freeze on the first pending note until the player hits it.
        WaitingForPlayer = false;
        if (Options.Wait && !IsDemo)
        {
            for (int i = _scanFrom; i < Notes.Length; i++)
            {
                var n = Notes[i];
                if (n.Start > pos) break;
                if (n.Mine && !n.IsJudged)
                {
                    if (Clock.Hold(n.Start)) WaitingForPlayer = true;
                    pos = Clock.Position;
                    break;
                }
            }
        }

        // Misses: notes that passed their window without being hit.
        double missLimit = _windows.GoodMs / 1000.0 * Clock.Speed;
        if (!Options.Wait)
        {
            for (int i = _scanFrom; i < Notes.Length; i++)
            {
                var n = Notes[i];
                if (n.Start + missLimit >= pos) break;
                if (n.Mine && !n.IsJudged) Register(n, Judgement.Miss, _windows.GoodMs, n.Midi, wrong: false);
            }
        }
        while (_scanFrom < Notes.Length)
        {
            var done = Notes[_scanFrom];
            if (!(done.Mine ? done.IsJudged : done.End < pos - 0.5)) break;
            _scanFrom++;
        }

        UpdateAutoPlay(pos);
        UpdateMetronome(pos);

        if (!Failed && Score.IsEmpty && !Options.IsOn("nofail"))
            Finish(failed: true);
        else if (pos >= _lastEnd)
            Finish(failed: false);
    }

    private void Finish(bool failed)
    {
        Failed = failed;
        Phase = SessionPhase.Finished;
        Clock.Pause();
        _audio.AllNotesOff();
    }

    private void WrapLoop()
    {
        foreach (var n in Notes)
        {
            if (n.Start >= _loopStart && n.Start < _loopEnd)
            {
                n.Result = Judgement.None; n.ErrorMs = 0; n.Held = false; n.AutoOn = false; n.AutoOff = false;
            }
        }
        _autoActive.Clear();
        _audio.AllNotesOff();
        _scanFrom = 0;
        _lastBeat = -1;
        Clock.Seek(_loopStart - LeadInSeconds);
    }

    private void UpdateAutoPlay(double pos)
    {
        for (int i = 0; i < Notes.Length; i++)
        {
            var n = Notes[i];
            if (n.Start > pos) break;
            if (!n.Mine && !n.AutoOn && pos < n.End + 0.2)
            {
                n.AutoOn = true;
                _audio.NoteOn(n.Midi, 72, demo: true);
                _autoActive.Add(i);
                _pressed[n.Midi] = true;
            }
        }
        for (int k = _autoActive.Count - 1; k >= 0; k--)
        {
            var n = Notes[_autoActive[k]];
            if (pos >= n.End)
            {
                _audio.NoteOff(n.Midi);
                _pressed[n.Midi] = false;
                n.AutoOff = true;
                _autoActive.RemoveAt(k);
            }
        }
    }

    private void UpdateMetronome(double pos)
    {
        if (!Options.Metronome || pos < 0) return;
        long beat = (long)Math.Floor(pos / _chart.SecondsPerBeat);
        if (beat != _lastBeat)
        {
            _lastBeat = beat;
            _audio.Click(beat % _chart.BeatsPerBar == 0);
        }
    }

    // ---------------------------------------------------------------- input

    /// <summary>Player pressed a key. <paramref name="stopwatchTicks"/> is when the event actually happened (MIDI timestamp).</summary>
    public void NoteOn(int midi, int velocity, long stopwatchTicks)
    {
        if ((uint)midi >= 128) return;
        _pressed[midi] = true;
        _audio.NoteOn(midi, velocity);
        if (Phase != SessionPhase.Playing || IsDemo) return;

        double t = Clock.PositionAt(stopwatchTicks);
        double speed = Clock.Speed;
        PlayNote? best = null;
        double bestAbs = double.MaxValue;
        double windowSec = (Options.Wait ? 0.25 : _windows.GoodMs / 1000.0) * speed;
        for (int i = _scanFrom; i < Notes.Length; i++)
        {
            var n = Notes[i];
            if (n.Start - windowSec > t) break;
            if (!n.Mine || n.IsJudged || n.Midi != midi) continue;
            double d = Math.Abs(t - n.Start);
            if (d <= windowSec && d < bestAbs) { best = n; bestAbs = d; }
        }

        if (best is null)
        {
            Score.WrongKey(Options.IsOn("nofail"));
            if (Options.IsOn("sudden")) Score.Register(Judgement.Miss, false);
            Raise(new JudgeEvent(Judgement.Miss, 0, midi, t, WrongKey: true));
            return;
        }

        double errMs = (t - best.Start) / speed * 1000.0;
        var j = Options.Wait ? Judgement.Perfect : _windows.Classify(Math.Abs(errMs));
        if (Options.IsOn("perfect") && j != Judgement.Perfect) j = Judgement.Miss;
        best.Held = true;
        Register(best, j, errMs, midi, wrong: false);
    }

    public void NoteOff(int midi)
    {
        if ((uint)midi >= 128) return;
        _pressed[midi] = false;
        _audio.NoteOff(midi);
        for (int i = _scanFrom; i < Notes.Length; i++)
            if (Notes[i].Held && Notes[i].Midi == midi) Notes[i].Held = false;
    }

    private void Register(PlayNote n, Judgement j, double errMs, int midi, bool wrong)
    {
        n.Result = j;
        n.ErrorMs = errMs;
        Score.Register(j, Options.IsOn("nofail"));
        if (j == Judgement.Miss && Options.IsOn("sudden")) Score.Register(Judgement.Miss, false);
        Raise(new JudgeEvent(j, errMs, midi, Clock.Position, wrong));
    }

    private void Raise(JudgeEvent e)
    {
        LastEvent = e;
        EventCounter++;
        Judged?.Invoke(e);
    }

    /// <summary>The next unjudged notes (for guided keys): midi of the first pending note and of others starting with it.</summary>
    public bool IsNextExpected(int midi)
    {
        double pos = Clock.Position;
        for (int i = _scanFrom; i < Notes.Length; i++)
        {
            var n = Notes[i];
            if (!n.Mine || n.IsJudged) continue;
            if (n.Start > pos + 1.5) return false;
            if (n.Midi == midi) return true;
        }
        return false;
    }
}
