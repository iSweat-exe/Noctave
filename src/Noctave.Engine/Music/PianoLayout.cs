namespace Noctave.Engine.Music;

/// <summary>Geometry of one key, expressed in "white key widths" from the left edge of the keyboard.</summary>
public readonly record struct KeyGeometry(int Midi, bool IsBlack, float X, float Width);

/// <summary>
/// Layout of a keyboard between two MIDI notes. Black keys are 62% as wide as white keys
/// and centred on the boundary (offset -31%), exactly like the design.
/// </summary>
public sealed class PianoLayout
{
    public const float BlackWidthRatio = 0.62f;
    public const float BlackOffsetRatio = 0.31f;

    private readonly KeyGeometry[] _keys;

    public int Lo { get; }
    public int Hi { get; }
    public int WhiteCount { get; }
    public ReadOnlySpan<KeyGeometry> Keys => _keys;

    public PianoLayout(int lo, int hi)
    {
        if (hi < lo) (lo, hi) = (hi, lo);
        // Extend to full white keys so that no black key is dangling on an edge.
        if (NoteNames.IsBlack(lo)) lo--;
        if (NoteNames.IsBlack(hi)) hi++;
        Lo = lo;
        Hi = hi;
        _keys = new KeyGeometry[hi - lo + 1];
        int white = 0;
        for (int m = lo; m <= hi; m++)
        {
            bool black = NoteNames.IsBlack(m);
            _keys[m - lo] = black
                ? new KeyGeometry(m, true, white - BlackOffsetRatio, BlackWidthRatio)
                : new KeyGeometry(m, false, white, 1f);
            if (!black) white++;
        }
        WhiteCount = white;
    }

    public bool Contains(int midi) => midi >= Lo && midi <= Hi;

    public KeyGeometry Get(int midi) => _keys[midi - Lo];

    /// <summary>Horizontal span (0..1 of the keyboard width) of a key.</summary>
    public (float x, float w) Normalized(int midi)
    {
        var k = Get(midi);
        return (k.X / WhiteCount, k.Width / WhiteCount);
    }

    /// <summary>Key under a normalised x/y position (y: 0 top .. 1 bottom). Black keys cover the upper 63%.</summary>
    public int HitTest(float nx, float ny, float blackHeight = 0.63f)
    {
        if (nx < 0 || nx > 1 || ny < 0 || ny > 1) return -1;
        float x = nx * WhiteCount;
        if (ny <= blackHeight)
        {
            foreach (var k in _keys)
                if (k.IsBlack && x >= k.X && x < k.X + k.Width) return k.Midi;
        }
        foreach (var k in _keys)
            if (!k.IsBlack && x >= k.X && x < k.X + 1f) return k.Midi;
        return -1;
    }
}

/// <summary>Standard keyboard sizes used by the design ("Jeu · 25 touches" ... "88 touches").</summary>
public readonly record struct KeyboardPreset(int Keys, int Lo, int Hi, int DisplayHeight)
{
    public static readonly KeyboardPreset K25 = new(25, 48, 72, 300);   // C3-C5
    public static readonly KeyboardPreset K37 = new(37, 48, 84, 280);   // C3-C6
    public static readonly KeyboardPreset K49 = new(49, 36, 84, 250);   // C2-C6
    public static readonly KeyboardPreset K61 = new(61, 36, 96, 230);   // C2-C7
    public static readonly KeyboardPreset K76 = new(76, 28, 103, 210);  // E1-G7
    public static readonly KeyboardPreset K88 = new(88, 21, 108, 200);  // A0-C8

    public static readonly KeyboardPreset[] All = { K25, K37, K49, K61, K76, K88 };

    /// <summary>Display height of the keyboard (px at 1080p) for an arbitrary key count.</summary>
    public static int HeightFor(int keyCount) =>
        keyCount <= 30 ? 300 : keyCount <= 43 ? 280 : keyCount <= 55 ? 250 : keyCount <= 68 ? 230 : keyCount <= 82 ? 210 : 200;
}
