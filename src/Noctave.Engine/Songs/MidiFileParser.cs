using Noctave.Engine.Music;

namespace Noctave.Engine.Songs;

/// <summary>Minimal Standard MIDI File (format 0/1) reader that turns a .mid into a <see cref="Chart"/>.</summary>
public static class MidiFileParser
{
    private sealed record RawNote(int Midi, long StartTick, long EndTick, int Track);

    public static Chart Parse(byte[] data)
    {
        int p = 0;
        if (data.Length < 14 || ReadTag(data, ref p) != "MThd") throw new InvalidDataException("Not a MIDI file.");
        int headerLength = ReadInt32(data, ref p);
        int format = ReadInt16(data, ref p);
        int trackCount = ReadInt16(data, ref p);
        int division = ReadInt16(data, ref p);
        p += headerLength - 6;
        if ((division & 0x8000) != 0) throw new NotSupportedException("SMPTE time division is not supported.");
        _ = format;

        var raw = new List<RawNote>();
        double bpm = 120;
        bool bpmSet = false;
        int beatsPerBar = 4;

        for (int t = 0; t < trackCount && p + 8 <= data.Length; t++)
        {
            string tag = ReadTag(data, ref p);
            int length = ReadInt32(data, ref p);
            int end = Math.Min(data.Length, p + length);
            if (tag != "MTrk") { p = end; continue; }

            long tick = 0;
            int running = 0;
            var open = new Dictionary<int, long>();
            while (p < end)
            {
                tick += ReadVarLen(data, ref p);
                int status = data[p];
                if (status < 0x80) status = running; else p++;
                if (status == 0xFF)
                {
                    int type = data[p++];
                    int len = (int)ReadVarLen(data, ref p);
                    if (type == 0x51 && len == 3 && !bpmSet)
                    {
                        int micros = (data[p] << 16) | (data[p + 1] << 8) | data[p + 2];
                        bpm = 60_000_000.0 / micros;
                        bpmSet = true;
                    }
                    else if (type == 0x58 && len >= 2) beatsPerBar = Math.Max(1, (int)data[p]);
                    p += len;
                    continue;
                }
                if (status == 0xF0 || status == 0xF7)
                {
                    int len = (int)ReadVarLen(data, ref p);
                    p += len;
                    continue;
                }
                running = status;
                int kind = status & 0xF0, channel = status & 0x0F;
                int d1 = data[p++];
                int d2 = kind is 0xC0 or 0xD0 ? 0 : data[p++];
                int key = channel * 128 + d1;
                if (kind == 0x90 && d2 > 0) open[key] = tick;
                else if (kind == 0x80 || (kind == 0x90 && d2 == 0))
                {
                    if (open.Remove(key, out long start))
                        raw.Add(new RawNote(d1, start, tick, t));
                }
            }
            p = end;
        }

        if (raw.Count == 0) throw new InvalidDataException("The MIDI file contains no notes.");

        // Hand assignment: with two note-bearing tracks the lower one is the left hand, otherwise split at middle C.
        var tracks = raw.GroupBy(n => n.Track).Select(g => (track: g.Key, avg: g.Average(n => n.Midi))).OrderBy(x => x.avg).ToList();
        Func<RawNote, Hand> handOf = tracks.Count >= 2
            ? n => n.Track == tracks[0].track ? Hand.Left : Hand.Right
            : n => n.Midi < NoteNames.MiddleC ? Hand.Left : Hand.Right;

        var notes = raw.Select(n => new ChartNote(n.Midi, n.StartTick / (double)division,
            Math.Max(0.05, (n.EndTick - n.StartTick) / (double)division), handOf(n)));
        return new Chart(notes, bpm, beatsPerBar);
    }

    private static string ReadTag(byte[] d, ref int p)
    {
        var s = System.Text.Encoding.ASCII.GetString(d, p, 4);
        p += 4;
        return s;
    }

    private static int ReadInt32(byte[] d, ref int p)
    {
        int v = (d[p] << 24) | (d[p + 1] << 16) | (d[p + 2] << 8) | d[p + 3];
        p += 4;
        return v;
    }

    private static int ReadInt16(byte[] d, ref int p)
    {
        int v = (d[p] << 8) | d[p + 1];
        p += 2;
        return v;
    }

    private static long ReadVarLen(byte[] d, ref int p)
    {
        long v = 0;
        for (int i = 0; i < 4; i++)
        {
            byte b = d[p++];
            v = (v << 7) | (uint)(b & 0x7F);
            if ((b & 0x80) == 0) break;
        }
        return v;
    }
}
