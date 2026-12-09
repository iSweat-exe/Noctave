using Noctave.Engine.Timing;

namespace Noctave.Engine.Audio;

/// <summary>
/// Audio services needed by the game. Everything here must be safe to call from the game thread and
/// never block: the implementation hands commands to its own real-time thread.
/// </summary>
public interface IAudioEngine : IDisposable
{
    bool IsRunning { get; }

    /// <summary>Clock derived from the audio device; falls back to a Stopwatch when no device is available.</summary>
    IClockSource Clock { get; }

    /// <summary>Estimated output latency in seconds.</summary>
    double OutputLatency { get; }

    float MasterVolume { get; set; }
    float MusicVolume { get; set; }
    float MetronomeVolume { get; set; }

    /// <summary>Plays a piano note. <paramref name="demo"/> notes (played by the app) use the music volume.</summary>
    void NoteOn(int midi, int velocity, bool demo = false);

    void NoteOff(int midi);

    void SustainPedal(bool down);

    void AllNotesOff();

    void Click(bool accent);

    void Start();
}

public sealed class NullAudioEngine : IAudioEngine
{
    private readonly StopwatchClockSource _clock = new();
    public bool IsRunning => false;
    public IClockSource Clock => _clock;
    public double OutputLatency => 0;
    public float MasterVolume { get; set; } = 1;
    public float MusicVolume { get; set; } = 1;
    public float MetronomeVolume { get; set; } = 1;
    public void NoteOn(int midi, int velocity, bool demo = false) { }
    public void NoteOff(int midi) { }
    public void SustainPedal(bool down) { }
    public void AllNotesOff() { }
    public void Click(bool accent) { }
    public void Start() { }
    public void Dispose() { }
}
