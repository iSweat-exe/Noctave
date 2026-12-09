using System.Reflection;
using System.Text.Json;

namespace Noctave.Engine.Songs;

/// <summary>Song catalogue: bundled songs plus any .mid file found in the user's songs folder.</summary>
public sealed class SongLibrary
{
    private readonly List<SongInfo> _songs = new();
    private readonly Dictionary<string, Chart> _charts = new();

    public IReadOnlyList<SongInfo> Songs => _songs;

    public static SongLibrary Load(string? userSongsFolder = null)
    {
        var lib = new SongLibrary();
        using (var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("Noctave.Engine.Songs.songs.json")!)
        {
            var list = JsonSerializer.Deserialize<List<SongInfo>>(stream) ?? new();
            lib._songs.AddRange(list);
        }
        if (userSongsFolder is not null && Directory.Exists(userSongsFolder))
        {
            foreach (var file in Directory.EnumerateFiles(userSongsFolder, "*.mid").Concat(Directory.EnumerateFiles(userSongsFolder, "*.midi")))
            {
                try
                {
                    var chart = MidiFileParser.Parse(File.ReadAllBytes(file));
                    var info = DescribeImported(file, chart);
                    lib._songs.Add(info);
                    lib._charts[info.Id] = chart;
                }
                catch (Exception e) when (e is InvalidDataException or NotSupportedException or IOException or IndexOutOfRangeException)
                {
                    // A broken file must never prevent the game from starting.
                }
            }
        }
        return lib;
    }

    public Chart GetChart(SongInfo song)
    {
        if (_charts.TryGetValue(song.Id, out var cached)) return cached;
        Chart chart = BuiltInCharts.TryGet(song, out var real) ? real : ChartGenerator.Generate(song);
        _charts[song.Id] = chart;
        return chart;
    }

    private static SongInfo DescribeImported(string path, Chart chart)
    {
        var (lo, hi) = chart.Range();
        int lh = chart.Notes.Count(n => n.Hand == Hand.Left);
        double density = chart.Notes.Length / Math.Max(1.0, chart.DurationSeconds);
        double stars = Math.Round(Math.Clamp(1 + density / 3.0 + (hi - lo) / 36.0, 1, 5) * 2) / 2;
        return new SongInfo
        {
            Title = Path.GetFileNameWithoutExtension(path),
            By = "Import MIDI",
            Collection = "Importés",
            Level = stars < 2 ? "Débutant" : stars < 4 ? "Intermédiaire" : "Avancé",
            Stars = stars,
            Seconds = (int)Math.Round(chart.DurationSeconds),
            Bpm = (int)Math.Round(chart.Bpm),
            Bars = chart.Bars,
            Notes = chart.Notes.Length,
            Chords = chart.CountChords(),
            LeftHandNotes = lh,
            RightHandNotes = chart.Notes.Length - lh,
            Reading = (int)Math.Clamp(stars * 2, 1, 10),
            Rhythm = (int)Math.Clamp(stars * 2, 1, 10),
            Span = Math.Max(1, (hi - lo) / 12),
            FilePath = path,
        };
    }
}
