using Noctave.Engine.Songs;

namespace Noctave.Tests;

public class SongTests
{
    [Fact]
    public void LibraryContainsTheDesignSongs()
    {
        var lib = SongLibrary.Load();
        Assert.Equal(14, lib.Songs.Count);
        Assert.Contains(lib.Songs, s => s.Title == "Au clair de la lune");
    }

    [Fact]
    public void EverySongHasAPlayableChart()
    {
        var lib = SongLibrary.Load();
        foreach (var song in lib.Songs)
        {
            var chart = lib.GetChart(song);
            Assert.NotEmpty(chart.Notes);
            Assert.All(chart.Notes, n => Assert.InRange(n.Midi, 21, 108));
            Assert.True(chart.TotalBeats > 0);
        }
    }

    [Fact]
    public void GeneratedChartsAreDeterministic()
    {
        var song = SongLibrary.Load().Songs[^1];
        var a = ChartGenerator.Generate(song);
        var b = ChartGenerator.Generate(song);
        Assert.Equal(a.Notes.Length, b.Notes.Length);
        Assert.Equal(a.Notes.Select(n => n.Midi), b.Notes.Select(n => n.Midi));
    }

    [Fact]
    public void StandardMidiFileIsParsedIntoANoteChart()
    {
        // Format 0, 480 ticks/quarter, 90 BPM, two notes: C4 for one beat then E4 for two beats (right hand range).
        var bytes = new List<byte>();
        void Str(string s) => bytes.AddRange(System.Text.Encoding.ASCII.GetBytes(s));
        void U32(int v) { bytes.Add((byte)(v >> 24)); bytes.Add((byte)(v >> 16)); bytes.Add((byte)(v >> 8)); bytes.Add((byte)v); }
        void U16(int v) { bytes.Add((byte)(v >> 8)); bytes.Add((byte)v); }
        Str("MThd"); U32(6); U16(0); U16(1); U16(480);
        var track = new List<byte>();
        int tempo = 60_000_000 / 90;
        track.AddRange(new byte[] { 0x00, 0xFF, 0x51, 0x03, (byte)(tempo >> 16), (byte)(tempo >> 8), (byte)tempo });
        track.AddRange(new byte[] { 0x00, 0x90, 60, 100 });
        track.AddRange(new byte[] { 0x83, 0x60, 0x80, 60, 0 });          // delta 480
        track.AddRange(new byte[] { 0x00, 0x90, 64, 100 });
        track.AddRange(new byte[] { 0x87, 0x40, 0x80, 64, 0 });          // delta 960
        track.AddRange(new byte[] { 0x00, 0xFF, 0x2F, 0x00 });
        Str("MTrk"); U32(track.Count); bytes.AddRange(track);

        var chart = MidiFileParser.Parse(bytes.ToArray());
        Assert.Equal(90, chart.Bpm, 3);
        Assert.Equal(2, chart.Notes.Length);
        Assert.Equal(60, chart.Notes[0].Midi);
        Assert.Equal(1.0, chart.Notes[0].LengthBeats, 3);
        Assert.Equal(1.0, chart.Notes[1].StartBeat, 3);
        Assert.Equal(2.0, chart.Notes[1].LengthBeats, 3);
    }

    [Fact]
    public void GarbageIsNotAMidiFile() =>
        Assert.Throws<InvalidDataException>(() => MidiFileParser.Parse(new byte[] { 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15 }));
}
