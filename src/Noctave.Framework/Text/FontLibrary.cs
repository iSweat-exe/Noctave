using System.Runtime.InteropServices;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StbTrueTypeSharp;

namespace Noctave.Framework.Text;

public enum FontWeight
{
    SemiBold = 0,
    Bold = 1,
    ExtraBold = 2,
    Black = 3,
}

/// <summary>A baked glyph in an atlas page.</summary>
public readonly struct Glyph
{
    public readonly int Page;
    public readonly Rectangle Source;
    public readonly int OffsetX, OffsetY;
    public readonly float Advance;

    public Glyph(int page, Rectangle source, int ox, int oy, float advance)
    {
        Page = page; Source = source; OffsetX = ox; OffsetY = oy; Advance = advance;
    }
}

/// <summary>One TrueType file loaded for rasterisation with stb_truetype.</summary>
internal sealed unsafe class FontFace : IDisposable
{
    private readonly byte[] _data;
    private GCHandle _pin;
    private readonly StbTrueType.stbtt_fontinfo _info = new();

    public float AscentUnits, DescentUnits;

    public FontFace(byte[] data)
    {
        _data = data;
        _pin = GCHandle.Alloc(_data, GCHandleType.Pinned);
        fixed (byte* p = _data)
        {
            if (StbTrueType.stbtt_InitFont(_info, p, 0) == 0) throw new InvalidDataException("Invalid TrueType font.");
        }
        int a, d, g;
        StbTrueType.stbtt_GetFontVMetrics(_info, &a, &d, &g);
        AscentUnits = a;
        DescentUnits = d;
    }

    public float Scale(float pixelHeight) => StbTrueType.stbtt_ScaleForPixelHeight(_info, pixelHeight);

    public bool HasGlyph(int codepoint) => StbTrueType.stbtt_FindGlyphIndex(_info, codepoint) != 0;

    public float Advance(int codepoint, float scale)
    {
        int adv, lsb;
        StbTrueType.stbtt_GetCodepointHMetrics(_info, codepoint, &adv, &lsb);
        return adv * scale;
    }

    public byte[]? Rasterize(int codepoint, float scale, out int w, out int h, out int ox, out int oy)
    {
        int x0, y0, x1, y1;
        StbTrueType.stbtt_GetCodepointBitmapBox(_info, codepoint, scale, scale, &x0, &y0, &x1, &y1);
        w = x1 - x0;
        h = y1 - y0;
        ox = x0;
        oy = y0;
        if (w <= 0 || h <= 0) return null;
        var bitmap = new byte[w * h];
        fixed (byte* p = bitmap)
            StbTrueType.stbtt_MakeCodepointBitmap(_info, p, w, h, w, scale, scale, codepoint);
        return bitmap;
    }

    public void Dispose()
    {
        if (_pin.IsAllocated) _pin.Free();
    }
}

/// <summary>
/// Loads the four Nunito weights and lazily bakes glyphs per pixel size into shelf-packed atlas pages.
/// Glyphs are stored premultiplied (white × coverage) so SpriteBatch can tint them cheaply.
/// </summary>
public sealed class FontLibrary : IDisposable
{
    private const int PageSize = 2048;

    private readonly GraphicsDevice _device;
    private readonly FontFace[] _faces = new FontFace[4];
    private readonly Dictionary<long, Glyph> _glyphs = new(2048);
    private readonly List<Texture2D> _pages = new();
    private int _shelfX, _shelfY, _shelfH;

    public FontLibrary(GraphicsDevice device, string fontDirectory)
    {
        _device = device;
        string[] files = { "Nunito-SemiBold.ttf", "Nunito-Bold.ttf", "Nunito-ExtraBold.ttf", "Nunito-Black.ttf" };
        for (int i = 0; i < files.Length; i++)
        {
            string path = Path.Combine(fontDirectory, files[i]);
            _faces[i] = new FontFace(File.ReadAllBytes(path));
        }
        NewPage();
    }

    public IReadOnlyList<Texture2D> Pages => _pages;

    private void NewPage()
    {
        _pages.Add(new Texture2D(_device, PageSize, PageSize, false, SurfaceFormat.Color));
        _shelfX = _shelfY = _shelfH = 1;
    }

    /// <summary>Distance from the top of the line box to the baseline, for a given pixel size.</summary>
    public float Ascent(FontWeight w, float pixelSize) => _faces[(int)w].AscentUnits * _faces[(int)w].Scale(pixelSize);

    public float Descent(FontWeight w, float pixelSize) => -_faces[(int)w].DescentUnits * _faces[(int)w].Scale(pixelSize);

    public float LineHeight(FontWeight w, float pixelSize) => Ascent(w, pixelSize) + Descent(w, pixelSize);

    /// <summary>Maps characters the font lacks to close substitutes (♯ → #).</summary>
    public static int MapCodepoint(char c) => c switch
    {
        '♯' => '#',
        '♭' => 'b',
        ' ' => ' ',
        _ => c,
    };

    public Glyph Get(FontWeight weight, int pixelSize, int codepoint)
    {
        long key = ((long)(int)weight << 48) | ((long)pixelSize << 32) | (uint)codepoint;
        if (_glyphs.TryGetValue(key, out var g)) return g;

        var face = _faces[(int)weight];
        float scale = face.Scale(pixelSize);
        if (!face.HasGlyph(codepoint)) codepoint = '?';
        float advance = face.Advance(codepoint, scale);
        var bitmap = face.Rasterize(codepoint, scale, out int w, out int h, out int ox, out int oy);
        if (bitmap is null)
        {
            g = new Glyph(0, Rectangle.Empty, 0, 0, advance);
            _glyphs[key] = g;
            return g;
        }

        if (_shelfX + w + 1 > PageSize) { _shelfX = 1; _shelfY += _shelfH + 1; _shelfH = 0; }
        if (_shelfY + h + 1 > PageSize) NewPage();
        _shelfH = Math.Max(_shelfH, h);

        var pixels = new Color[w * h];
        for (int i = 0; i < pixels.Length; i++)
        {
            byte a = bitmap[i];
            pixels[i] = new Color(a, a, a, a); // premultiplied white
        }
        var rect = new Rectangle(_shelfX, _shelfY, w, h);
        _pages[^1].SetData(0, rect, pixels, 0, pixels.Length);
        _shelfX += w + 1;

        g = new Glyph(_pages.Count - 1, rect, ox, oy, advance);
        _glyphs[key] = g;
        return g;
    }

    public float Measure(string text, FontWeight weight, int pixelSize, float letterSpacing = 0)
    {
        float width = 0;
        foreach (char c in text) width += Get(weight, pixelSize, MapCodepoint(c)).Advance + letterSpacing;
        return width;
    }

    public void Dispose()
    {
        foreach (var f in _faces) f?.Dispose();
        foreach (var p in _pages) p.Dispose();
    }
}
