using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Noctave.Framework.Text;

namespace Noctave.Framework.Graphics;

public enum HAlign { Left, Center, Right }
public enum VAlign { Top, Middle, Bottom }

/// <summary>
/// Immediate-mode 2D renderer for the whole application. Everything is laid out in a virtual 1920×1080 space
/// that is scaled to the window (letterboxed). Shapes go through <see cref="ShapeBatch"/> (SDF shader, antialiased
/// with fwidth); text and images go through MonoGame's <see cref="SpriteBatch"/>. The two are flushed in draw order.
/// </summary>
public sealed class Renderer2D : IDisposable
{
    public const int DesignWidth = 1920;
    public const int DesignHeight = 1080;

    private enum Mode { None, Shapes, Sprites }

    private readonly GraphicsDevice _device;
    private readonly SpriteBatch _sprites;
    private readonly ShapeBatch? _shapes;
    private readonly FontLibrary _fonts;
    private readonly Texture2D _pixel;
    private readonly RasterizerState _scissor = new() { CullMode = CullMode.None, ScissorTestEnable = true, MultiSampleAntiAlias = true };
    private readonly List<RectF> _clips = new();
    private readonly List<float> _opacities = new();
    private readonly List<Matrix3x2Like> _transforms = new();
    private Mode _mode;
    private Matrix _spriteMatrix;
    private Matrix _projection;
    private int _viewW, _viewH;

    public float Scale { get; private set; } = 1;
    public float OffsetX { get; private set; }
    public float OffsetY { get; private set; }
    public float Opacity { get; private set; } = 1;
    public Matrix3x2Like Transform { get; private set; } = Matrix3x2Like.Identity;
    public FontLibrary Fonts => _fonts;
    public bool UsesShaders => _shapes is not null;
    public int DrawCalls => _drawCalls + (_shapes?.DrawCalls ?? 0);
    public int ShapeCount => _shapes?.ShapeCount ?? 0;
    private int _drawCalls;

    public Renderer2D(GraphicsDevice device, Effect? shapeEffect, FontLibrary fonts)
    {
        _device = device;
        _fonts = fonts;
        _sprites = new SpriteBatch(device);
        _shapes = shapeEffect is null ? null : new ShapeBatch(device, shapeEffect);
        _pixel = new Texture2D(device, 1, 1);
        _pixel.SetData(new[] { Color.White });
    }

    // ------------------------------------------------------------------ frame

    public void Begin(Color letterboxColor)
    {
        var pp = _device.PresentationParameters;
        _viewW = pp.BackBufferWidth;
        _viewH = pp.BackBufferHeight;
        Scale = MathF.Min(_viewW / (float)DesignWidth, _viewH / (float)DesignHeight);
        OffsetX = MathF.Floor((_viewW - DesignWidth * Scale) * 0.5f);
        OffsetY = MathF.Floor((_viewH - DesignHeight * Scale) * 0.5f);
        _device.Viewport = new Viewport(0, 0, _viewW, _viewH);
        _device.Clear(letterboxColor);

        _spriteMatrix = Matrix.CreateScale(Scale, Scale, 1f) * Matrix.CreateTranslation(OffsetX, OffsetY, 0f);
        _projection = new Matrix(
            2f * Scale / _viewW, 0, 0, 0,
            0, -2f * Scale / _viewH, 0, 0,
            0, 0, 1, 0,
            2f * OffsetX / _viewW - 1f, 1f - 2f * OffsetY / _viewH, 0, 1);

        _clips.Clear();
        _opacities.Clear();
        _transforms.Clear();
        Opacity = 1;
        Transform = Matrix3x2Like.Identity;
        _shapes?.SetTransform(Transform);
        _shapes?.ResetStats();
        _drawCalls = 0;
        _mode = Mode.None;
        _clips.Add(new RectF(0, 0, DesignWidth, DesignHeight));
        ApplyClip();
    }

    public void End()
    {
        Flush();
        _device.ScissorRectangle = new Rectangle(0, 0, _viewW, _viewH);
    }

    public void Flush()
    {
        switch (_mode)
        {
            case Mode.Shapes: _shapes!.Flush(); break;
            case Mode.Sprites: _sprites.End(); _drawCalls++; break;
        }
        _mode = Mode.None;
    }

    private void EnsureShapes()
    {
        if (_mode == Mode.Shapes) return;
        Flush();
        _shapes!.Begin(_projection);
        _mode = Mode.Shapes;
    }

    private void EnsureSprites()
    {
        if (_mode == Mode.Sprites) return;
        Flush();
        _sprites.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.LinearClamp, DepthStencilState.None, _scissor, null, _spriteMatrix);
        _mode = Mode.Sprites;
    }

    // ------------------------------------------------------------------ state stacks

    public void PushClip(RectF rect)
    {
        var current = _clips[^1];
        _clips.Add(current.Intersect(TransformRect(rect)));
        ApplyClip();
    }

    public void PopClip()
    {
        if (_clips.Count > 1) _clips.RemoveAt(_clips.Count - 1);
        ApplyClip();
    }

    private RectF TransformRect(RectF r)
    {
        if (Transform.IsIdentity) return r;
        var a = Transform.Apply(r.X, r.Y);
        var b = Transform.Apply(r.Right, r.Bottom);
        return new RectF(MathF.Min(a.X, b.X), MathF.Min(a.Y, b.Y), MathF.Abs(b.X - a.X), MathF.Abs(b.Y - a.Y));
    }

    private void ApplyClip()
    {
        Flush();
        var c = _clips[^1];
        int x = Math.Clamp((int)MathF.Floor(OffsetX + c.X * Scale), 0, _viewW);
        int y = Math.Clamp((int)MathF.Floor(OffsetY + c.Y * Scale), 0, _viewH);
        int r = Math.Clamp((int)MathF.Ceiling(OffsetX + c.Right * Scale), 0, _viewW);
        int b = Math.Clamp((int)MathF.Ceiling(OffsetY + c.Bottom * Scale), 0, _viewH);
        _device.ScissorRectangle = new Rectangle(x, y, Math.Max(0, r - x), Math.Max(0, b - y));
        _device.RasterizerState = _scissor;
    }

    public void PushOpacity(float o)
    {
        _opacities.Add(Opacity);
        Opacity *= Math.Clamp(o, 0, 1);
    }

    public void PopOpacity()
    {
        if (_opacities.Count == 0) return;
        Opacity = _opacities[^1];
        _opacities.RemoveAt(_opacities.Count - 1);
    }

    public void PushTransform(Matrix3x2Like local)
    {
        _transforms.Add(Transform);
        Transform = local * Transform;
        _shapes?.SetTransform(Transform);
    }

    public void PopTransform()
    {
        if (_transforms.Count == 0) return;
        Transform = _transforms[^1];
        _transforms.RemoveAt(_transforms.Count - 1);
        _shapes?.SetTransform(Transform);
    }

    private Color Mul(Color c) => Opacity >= 0.999f ? c : c.WithAlpha(Opacity);

    // ------------------------------------------------------------------ shapes

    public void Shape(in ShapeStyle style)
    {
        var s = style;
        s.Fill = Mul(s.Fill);
        s.FillBottom = Mul(s.FillBottom);
        s.Border = Mul(s.Border);
        s.Band = Mul(s.Band);
        if (_shapes is null) { FallbackRect(s.Rect, s.Fill); return; }
        EnsureShapes();
        _shapes.Draw(s);
    }

    public void Rect(RectF r, Color color) =>
        Shape(new ShapeStyle { Rect = r, Fill = color, FillBottom = color });

    public void RoundRect(RectF r, float radius, Color color) =>
        Shape(new ShapeStyle { Rect = r, Radius = radius, Fill = color, FillBottom = color });

    public void RoundRect(RectF r, float radius, Color fill, Color border, float borderWidth) =>
        Shape(new ShapeStyle { Rect = r, Radius = radius, Fill = fill, FillBottom = fill, Border = border, BorderWidth = borderWidth });

    /// <summary>Rounded rectangle with the design's inset bottom "depth" strip (e.g. <c>inset 0 -10px 0 #46515b</c>).</summary>
    public void RoundRectBand(RectF r, float radius, Color fill, Color band, float bandHeight) =>
        Shape(new ShapeStyle { Rect = r, Radius = radius, Fill = fill, FillBottom = fill, Band = band, BandHeight = bandHeight });

    public void Pill(RectF r, Color color) => RoundRect(r, MathF.Min(r.W, r.H) * 0.5f, color);

    public void Circle(float cx, float cy, float radius, Color color) =>
        RoundRect(new RectF(cx - radius, cy - radius, radius * 2, radius * 2), radius, color);

    public void Ring(float cx, float cy, float radius, float stroke, Color color) =>
        Shape(new ShapeStyle
        {
            Rect = new RectF(cx - radius, cy - radius, radius * 2, radius * 2), Radius = radius,
            Fill = Color.Transparent, FillBottom = Color.Transparent, Border = color, BorderWidth = stroke,
        });

    public void VerticalGradient(RectF r, float radius, Color top, Color bottom) =>
        Shape(new ShapeStyle { Rect = r, Radius = radius, Fill = top, FillBottom = bottom, Gradient = true });

    public void Glow(float cx, float cy, float rx, float ry, Color color, float exponent = 2f)
    {
        if (_shapes is null) return;
        EnsureShapes();
        var p = Transform.Apply(cx, cy);
        _shapes.Glow(p.X, p.Y, rx, ry, Mul(color), exponent);
    }

    public void Polygon(ReadOnlySpan<Vector2> points, Color color)
    {
        if (_shapes is null) return;
        EnsureShapes();
        _shapes.Polygon(points, Mul(color));
    }

    public void Line(Vector2 a, Vector2 b, float thickness, Color color)
    {
        Vector2 d = b - a;
        float len = d.Length();
        if (len < 0.001f) return;
        Vector2 n = new Vector2(-d.Y, d.X) / len * (thickness * 0.5f);
        Span<Vector2> quad = stackalloc Vector2[] { a + n, b + n, b - n, a - n };
        Polygon(quad, color);
    }

    private void FallbackRect(RectF r, Color c)
    {
        EnsureSprites();
        _sprites.Draw(_pixel, new Rectangle((int)r.X, (int)r.Y, (int)r.W, (int)r.H), Premultiply(c));
    }

    // ------------------------------------------------------------------ images

    public void Image(Texture2D texture, RectF dest, Color tint)
    {
        EnsureSprites();
        _sprites.Draw(texture, new Rectangle((int)dest.X, (int)dest.Y, (int)dest.W, (int)dest.H), Premultiply(Mul(tint)));
    }

    private static Color Premultiply(Color c) => c.A == 255 ? c : new Color(c.R * c.A / 255, c.G * c.A / 255, c.B * c.A / 255, (int)c.A);

    // ------------------------------------------------------------------ text

    public int DeviceSize(float size) => Math.Max(5, (int)MathF.Round(size * Scale));

    public float MeasureText(string text, float size, FontWeight weight = FontWeight.Bold, float letterSpacing = 0)
    {
        if (string.IsNullOrEmpty(text)) return 0;
        int px = DeviceSize(size);
        return _fonts.Measure(text, weight, px, letterSpacing * Scale) / Scale;
    }

    /// <summary>Height of one line box (ascent + descent) in virtual units.</summary>
    public float LineHeight(float size, FontWeight weight = FontWeight.Bold) =>
        _fonts.LineHeight(weight, DeviceSize(size)) / Scale;

    public void Text(string text, float x, float y, float size, FontWeight weight, Color color, float letterSpacing = 0)
        => Text(text, new RectF(x, y, 0, 0), size, weight, color, HAlign.Left, VAlign.Top, false, letterSpacing);

    /// <summary>Draws a single line of text aligned inside <paramref name="box"/> (top of the line box = CSS content area).</summary>
    public void Text(string text, RectF box, float size, FontWeight weight, Color color,
        HAlign hAlign = HAlign.Left, VAlign vAlign = VAlign.Middle, bool ellipsis = false, float letterSpacing = 0)
    {
        if (string.IsNullOrEmpty(text) || color.A == 0 || Opacity <= 0.001f) return;

        // Transform: translation and uniform scale are honoured for text; rotation applies to shapes only.
        float tScale = 1f;
        if (!Transform.IsIdentity)
        {
            var o = Transform.Apply(0, 0);
            var ux = Transform.Apply(1, 0);
            tScale = MathF.Sqrt((ux.X - o.X) * (ux.X - o.X) + (ux.Y - o.Y) * (ux.Y - o.Y));
            var topLeft = Transform.Apply(box.X, box.Y);
            box = new RectF(topLeft.X, topLeft.Y, box.W * tScale, box.H * tScale);
            size *= tScale;
        }

        int px = DeviceSize(size);
        float spacing = letterSpacing * Scale;
        float width = _fonts.Measure(text, weight, px, spacing);
        float maxWidth = box.W * Scale;
        if (ellipsis && box.W > 0 && width > maxWidth)
        {
            text = Truncate(text, weight, px, maxWidth, spacing);
            width = _fonts.Measure(text, weight, px, spacing);
        }

        float ascent = _fonts.Ascent(weight, px), lineH = _fonts.LineHeight(weight, px);
        float devX = OffsetX + box.X * Scale;
        float devY = OffsetY + box.Y * Scale;
        float boxW = box.W * Scale, boxH = box.H * Scale;
        devX += hAlign switch { HAlign.Center => (boxW - width) * 0.5f, HAlign.Right => boxW - width, _ => 0 };
        devY += vAlign switch { VAlign.Middle => (boxH - lineH) * 0.5f, VAlign.Bottom => boxH - lineH, _ => 0 };

        float penX = MathF.Round(devX);
        float baseline = MathF.Round(devY + ascent);
        var tint = Premultiply(Mul(color));
        var pages = _fonts.Pages;

        EnsureSprites();
        float inv = 1f / Scale;
        foreach (char ch in text)
        {
            var g = _fonts.Get(weight, px, FontLibrary.MapCodepoint(ch));
            if (g.Source.Width > 0)
            {
                // Device-pixel aligned position → virtual coordinates (SpriteBatch applies Scale + Offset).
                float vx = (penX + g.OffsetX - OffsetX) * inv;
                float vy = (baseline + g.OffsetY - OffsetY) * inv;
                _sprites.Draw(pages[g.Page], new Vector2(vx, vy), g.Source, tint, 0f, Vector2.Zero, inv, SpriteEffects.None, 0f);
            }
            penX += g.Advance + spacing;
        }
    }

    private string Truncate(string text, FontWeight weight, int px, float maxWidth, float spacing)
    {
        const string ellipsisText = "…";
        float ell = _fonts.Measure(ellipsisText, weight, px, spacing);
        float w = 0;
        int i = 0;
        for (; i < text.Length; i++)
        {
            float adv = _fonts.Get(weight, px, FontLibrary.MapCodepoint(text[i])).Advance + spacing;
            if (w + adv + ell > maxWidth) break;
            w += adv;
        }
        return text[..i].TrimEnd() + ellipsisText;
    }

    public void Dispose()
    {
        _sprites.Dispose();
        _pixel.Dispose();
        _scissor.Dispose();
    }
}
