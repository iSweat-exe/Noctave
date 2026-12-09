using Noctave.Engine.Audio;
using Noctave.Engine.Gameplay;
using Noctave.Engine.Input;
using Noctave.Engine.Music;
using Noctave.Engine.Settings;
using Noctave.Engine.Skins;
using Noctave.Engine.Songs;

namespace Noctave.UI.Navigation;

/// <summary>Everything the screens need from the application. Created once by the host and passed down.</summary>
public sealed class AppServices
{
    public GameSettings Settings { get; set; } = new();
    public SongLibrary Library { get; set; } = SongLibrary.Load();
    public IAudioEngine Audio { get; set; } = new NullAudioEngine();
    public IMidiInput Midi { get; set; } = new NullMidiInput();
    public PianoCalibration? Piano { get; set; }
    public SkinFile Skins { get; set; } = SkinFile.Load();
    public SkinDefinition CurrentSkin => Skins.CurrentSkin;
    public string PlayerName { get; set; } = "Joueur";
    public string PlayerRank { get; set; } = "Débutant";

    /// <summary>Selected song/options carried between the song list, modes panel and the game.</summary>
    public SongInfo? SelectedSong { get; set; }
    public GameOptions Options { get; set; } = new();

    /// <summary>Raised by screens; implemented by the host.</summary>
    public Action<SongInfo, GameOptions>? StartGame { get; set; }
    public Action? Quit { get; set; }
    public Action? SettingsChanged { get; set; }
    public Action<string>? Toast { get; set; }

    public void ApplyAudioSettings()
    {
        Audio.MasterVolume = Settings.MasterVolume / 100f;
        Audio.MusicVolume = Settings.MusicVolume / 100f;
        Audio.MetronomeVolume = Settings.MetronomeVolume / 100f;
    }

    public void SaveSettings()
    {
        ApplyAudioSettings();
        Settings.Save();
        SettingsChanged?.Invoke();
    }
}
