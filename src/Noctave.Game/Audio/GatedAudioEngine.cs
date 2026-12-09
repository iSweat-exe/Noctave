using Noctave.Engine.Audio;
using Noctave.Engine.Timing;

namespace Noctave.Game.Audio;

/// <summary>Wraps the audio engine so the player's own keys can be silenced ("Jouer le son du piano" off) while the app's notes keep playing.</summary>
public sealed class GatedAudioEngine : IAudioEngine
{
    private readonly IAudioEngine _inner;
    public Func<bool> PlayerSoundEnabled { get; set; } = () => true;

    public GatedAudioEngine(IAudioEngine inner) => _inner = inner;

    public bool IsRunning => _inner.IsRunning;
    public IClockSource Clock => _inner.Clock;
    public double OutputLatency => _inner.OutputLatency;
    public float MasterVolume { get => _inner.MasterVolume; set => _inner.MasterVolume = value; }
    public float MusicVolume { get => _inner.MusicVolume; set => _inner.MusicVolume = value; }
    public float MetronomeVolume { get => _inner.MetronomeVolume; set => _inner.MetronomeVolume = value; }

    public void NoteOn(int midi, int velocity, bool demo = false)
    {
        if (!demo && !PlayerSoundEnabled()) return;
        _inner.NoteOn(midi, velocity, demo);
    }

    public void NoteOff(int midi) => _inner.NoteOff(midi);
    public void SustainPedal(bool down) => _inner.SustainPedal(down);
    public void AllNotesOff() => _inner.AllNotesOff();
    public void Click(bool accent) => _inner.Click(accent);
    public void Start() => _inner.Start();
    public void Dispose() { /* the wrapped engine is owned by the application */ }
}
