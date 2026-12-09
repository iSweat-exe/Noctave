using Noctave.Engine.Core;
using Noctave.Engine.Gameplay;
using Noctave.Engine.Music;

namespace Noctave.Engine.Settings;

/// <summary>User settings, one property per control of the "Réglages" panel.</summary>
public sealed class GameSettings
{
    // Général
    public string Language { get; set; } = "Français";
    public bool Use24HourClock { get; set; } = true;

    // Piano MIDI
    public string? MidiDevice { get; set; }
    public int VelocitySensitivity { get; set; } = 50;

    // Audio
    public int MasterVolume { get; set; } = 80;
    public int MusicVolume { get; set; } = 70;
    public int MetronomeVolume { get; set; } = 50;
    public bool PlayPianoSound { get; set; } = true;

    // Jeu
    public int DefaultSpeedPercent { get; set; } = 100;
    public HandMode DefaultHands { get; set; } = HandMode.Both;
    public NoteNotation Notation { get; set; } = NoteNotation.French;
    public bool ShowNoteNames { get; set; } = true;
    public bool WaitForNote { get; set; } = true;
    public bool LoopByDefault { get; set; }
    /// <summary>Audio + input latency compensation, in milliseconds (can be negative).</summary>
    public int InputOffsetMs { get; set; }

    // Affichage
    public bool Fullscreen { get; set; }
    public bool ShowFps { get; set; }
    public bool VSync { get; set; }
    public int FrameRateCap { get; set; } = 240;

    // En ligne
    public bool AppearOffline { get; set; }
    public bool ReceiveInvites { get; set; } = true;

    public string CurrentSkin { get; set; } = "default";

    // Library
    public List<string> Favorites { get; set; } = new();
    public Dictionary<string, int> PlayCounts { get; set; } = new();
    public Dictionary<string, int> BestScores { get; set; } = new();

    public static GameSettings Load() => JsonStore.Load<GameSettings>(AppPaths.Settings) ?? new GameSettings();

    public void Save() => JsonStore.Save(AppPaths.Settings, this);

    public GameOptions CreateOptions() => new()
    {
        SpeedPercent = DefaultSpeedPercent,
        Hands = DefaultHands,
        ShowNames = ShowNoteNames,
        Wait = WaitForNote,
        Loop = LoopByDefault,
    };
}

public static class PianoStore
{
    public static PianoCalibration? Load()
    {
        var stored = JsonStore.Load<StoredPiano>(AppPaths.Piano);
        return stored is { Lo: >= 21, Hi: <= 108 } s && s.Hi - s.Lo + 1 >= PianoCalibration.MinKeys
            ? new PianoCalibration(s.Lo, s.Hi)
            : null;
    }

    public static void Save(PianoCalibration piano) =>
        JsonStore.Save(AppPaths.Piano, new StoredPiano { Lo = piano.Lo, Hi = piano.Hi });

    private sealed class StoredPiano
    {
        public int Lo { get; set; }
        public int Hi { get; set; }
    }
}
