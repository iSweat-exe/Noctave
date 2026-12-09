using System.Text.Json.Serialization;

namespace Noctave.Engine.Songs;

/// <summary>Catalogue entry shown in the song list and the "Morceau choisi" panel.</summary>
public sealed class SongInfo
{
    [JsonPropertyName("title")] public string Title { get; set; } = "";
    [JsonPropertyName("by")] public string By { get; set; } = "";
    [JsonPropertyName("coll")] public string Collection { get; set; } = "";
    [JsonPropertyName("level")] public string Level { get; set; } = "Débutant";
    [JsonPropertyName("stars")] public double Stars { get; set; }
    [JsonPropertyName("sec")] public int Seconds { get; set; }
    [JsonPropertyName("bpm")] public int Bpm { get; set; }
    [JsonPropertyName("bars")] public int Bars { get; set; }
    [JsonPropertyName("notes")] public int Notes { get; set; }
    [JsonPropertyName("chords")] public int Chords { get; set; }
    [JsonPropertyName("lh")] public int LeftHandNotes { get; set; }
    [JsonPropertyName("rh")] public int RightHandNotes { get; set; }
    [JsonPropertyName("read")] public int Reading { get; set; }
    [JsonPropertyName("rhythm")] public int Rhythm { get; set; }
    [JsonPropertyName("span")] public int Span { get; set; }

    /// <summary>Set for songs imported from a .mid file.</summary>
    [JsonIgnore] public string? FilePath { get; set; }

    [JsonIgnore] public string Id => $"{Title}|{By}";

    /// <summary>Difficulty colour used by the list rows, from the design (#89e219 → #ff6b6b).</summary>
    public static uint ToneFor(double stars) =>
        stars < 2 ? 0xFF89E219 : stars < 3 ? 0xFF1CB0F6 : stars < 4 ? 0xFFFFC800 : stars < 4.8 ? 0xFFFF9600 : 0xFFFF6B6B;

    public string FormatDuration()
    {
        int s = Seconds;
        return $"{s / 60}:{s % 60:00}";
    }
}
