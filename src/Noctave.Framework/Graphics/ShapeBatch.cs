using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Noctave.Framework.Graphics;

public enum ShapeKind : byte
{
    RoundRect = 0,
    Glow = 1,
    Solid = 2,
}

/// <summary>Everything needed to draw one SDF shape.</summary>
public struct ShapeStyle
{
    public RectF Rect;
    public float Radius;
    public Color Fill;
    public Color FillBottom;      // vertical gradient: Fill (top) → FillBottom
    public bool Gradient;
    public Color Border;
    public float BorderWidth;
    public Color Band;
    public float BandHeight;      // inset bottom "depth" strip, like `inset 0 -Npx 0 colour`
    public float SkewDegrees;     // horizontal shear (tilted menu tiles)
    public float GlowExponent;

    public static ShapeStyle Solid(RectF rect, Color fill, float radius = 0) =>
        new() { Rect = rect, Fill = fill, FillBottom = fill, Radius = radius };
}

/// <summary>
/// Batches shape quads (rounded rects, circles, glows, polygons) and draws them with the SDF effect in a
/// single draw call per flush. Vertex data is written into a pre-allocated array: no per-shape allocation.
/// </summary>
public sealed class ShapeBatch
{
    private const int MaxQuads = 4096;

    private readonly GraphicsDevice _device;
    private readonly ShapeVertex[] _vertices = new ShapeVertex[MaxQuads * 4];
    private readonly short[] _indices = new short[MaxQuads * 6];
    private readonly Effect _effect;
    private readonly EffectParameter _matrix;
    private int _quadCount;
    private Matrix3x2Like _transform = Matrix3x2Like.Identity;

    public ShapeBatch(GraphicsDevice device, Effect effect)
    {
        _device = device;
        _effect = effect;
        _matrix = effect.Parameters["MatrixTransform"];
        for (int i = 0; i < MaxQuads; i++)
        {
            int v = i * 4, k = i * 6;
            _indices[k] = (short)v; _indices[k + 1] = (short)(v + 1); _indices[k + 2] = (short)(v + 2);
            _indices[k + 3] = (short)v; _indices[k + 4] = (short)(v + 2); _indices[k + 5] = (short)(v + 3);
        }
    }

    public int DrawCalls { get; private set; }
    public int ShapeCount { get; private set; }

    public void ResetStats() { DrawCalls = 0; ShapeCount = 0; }

    public void SetTransform(Matrix3x2Like t) => _transform = t;

    public void Begin(Matrix projection)
    {
        _matrix.SetValue(projection);
        _quadCount = 0;
    }

    public void Flush()
    {
        if (_quadCount == 0) return;
        _device.BlendState = BlendState.AlphaBlend; // premultiplied output from the shader
        _device.DepthStencilState = DepthStencilState.None;
        _device.SamplerStates[0] = SamplerState.LinearClamp;
        foreach (var pass in _effect.CurrentTechnique.Passes)
        {
            pass.Apply();
            _device.DrawUserIndexedPrimitives(PrimitiveType.TriangleList, _vertices, 0, _quadCount * 4, _indices, 0, _quadCount * 2, ShapeVertex.Declaration);
        }
        DrawCalls++;
        _quadCount = 0;
    }

    /// <summary>Draws a rounded rectangle (with optional border, band, gradient, skew).</summary>
    public void Draw(in ShapeStyle s)
    {
        var r = s.Rect;
        if (r.W <= 0 || r.H <= 0) return;
        float margin = 1.5f; // room for the antialiased edge
        float skew = MathF.Tan(s.SkewDegrees * (MathF.PI / 180f));
        float hx = r.W * 0.5f, hy = r.H * 0.5f;
        float skewExtent = MathF.Abs(skew) * (hy + margin);
        float ex = hx + margin + skewExtent, ey = hy + margin;
        float cx = r.CenterX, cy = r.CenterY;
        var size = new Vector4(hx, hy, MathF.Min(s.Radius, MathF.Min(hx, hy)), s.BorderWidth);
        var prm = new Vector4(skew, (float)ShapeKind.RoundRect, s.BandHeight, 0);
        Color top = s.Fill, bottom = s.Gradient ? s.FillBottom : s.Fill;
        Quad(cx, cy, ex, ey, size, prm, top, bottom, s.Border, s.Band);
    }

    /// <summary>Soft glow: alpha = (1 - distance)^exponent over an ellipse.</summary>
    public void Glow(float cx, float cy, float rx, float ry, Color color, float exponent = 2f)
    {
        if (rx <= 0 || ry <= 0) return;
        Quad(cx, cy, rx, ry, new Vector4(rx, ry, 0, 0), new Vector4(0, (float)ShapeKind.Glow, 0, exponent), color, color, color, color);
    }

    /// <summary>Flat convex polygon as a triangle fan (used for vector icons).</summary>
    public void Polygon(ReadOnlySpan<Vector2> points, Color color)
    {
        for (int i = 1; i + 1 < points.Length; i++) Triangle(points[0], points[i], points[i + 1], color);
    }

    public void Triangle(Vector2 a, Vector2 b, Vector2 c, Color color)
    {
        // Degenerate quad: (a, b, c, c).
        if (_quadCount == MaxQuads) Flush();
        int i = _quadCount * 4;
        var size = Vector4.Zero;
        var prm = new Vector4(0, (float)ShapeKind.Solid, 0, 0);
        Write(i, a, color, Vector2.Zero, size, prm);
        Write(i + 1, b, color, Vector2.Zero, size, prm);
        Write(i + 2, c, color, Vector2.Zero, size, prm);
        Write(i + 3, c, color, Vector2.Zero, size, prm);
        _quadCount++;
        ShapeCount++;
    }

    private void Quad(float cx, float cy, float ex, float ey, Vector4 size, Vector4 prm, Color top, Color bottom, Color border, Color band)
    {
        if (_quadCount == MaxQuads) Flush();
        int i = _quadCount * 4;
        Vector2 p0 = _transform.Apply(cx - ex, cy - ey), p1 = _transform.Apply(cx + ex, cy - ey);
        Vector2 p2 = _transform.Apply(cx + ex, cy + ey), p3 = _transform.Apply(cx - ex, cy + ey);
        // Local coordinates are relative to the centre and stay unrotated so the SDF stays exact.
        Set(i, p0, top, border, band, new Vector2(-ex, -ey), size, prm);
        Set(i + 1, p1, top, border, band, new Vector2(ex, -ey), size, prm);
        Set(i + 2, p2, bottom, border, band, new Vector2(ex, ey), size, prm);
        Set(i + 3, p3, bottom, border, band, new Vector2(-ex, ey), size, prm);
        _quadCount++;
        ShapeCount++;
    }

    private void Set(int i, Vector2 p, Color fill, Color border, Color band, Vector2 local, Vector4 size, Vector4 prm)
    {
        ref var v = ref _vertices[i];
        v.Position = new Vector3(p, 0);
        v.Fill = fill; v.Border = border; v.Band = band;
        v.Local = local; v.Size = size; v.Params = prm;
    }

    private void Write(int i, Vector2 p, Color c, Vector2 local, Vector4 size, Vector4 prm)
    {
        Set(i, _transform.Apply(p.X, p.Y), c, c, c, local, size, prm);
    }
}

/// <summary>Affine 2D transform (2×3) applied on the CPU to shape corners.</summary>
public readonly struct Matrix3x2Like
{
    public readonly float M11, M12, M21, M22, Tx, Ty;

    public Matrix3x2Like(float m11, float m12, float m21, float m22, float tx, float ty)
    {
        M11 = m11; M12 = m12; M21 = m21; M22 = m22; Tx = tx; Ty = ty;
    }

    public static readonly Matrix3x2Like Identity = new(1, 0, 0, 1, 0, 0);

    public static Matrix3x2Like Translation(float x, float y) => new(1, 0, 0, 1, x, y);

    public bool IsIdentity => M11 == 1 && M12 == 0 && M21 == 0 && M22 == 1 && Tx == 0 && Ty == 0;

    public Vector2 Apply(float x, float y) => new(M11 * x + M21 * y + Tx, M12 * x + M22 * y + Ty);

    /// <summary>Scale by <paramref name="scale"/> and rotate by <paramref name="degrees"/> around a pivot.</summary>
    public static Matrix3x2Like ScaleRotateAround(float px, float py, float scale, float degrees)
    {
        float r = degrees * (MathF.PI / 180f), c = MathF.Cos(r) * scale, s = MathF.Sin(r) * scale;
        // x' = c*(x-px) - s*(y-py) + px ; y' = s*(x-px) + c*(y-py) + py
        return new Matrix3x2Like(c, s, -s, c, px - c * px + s * py, py - s * px - c * py);
    }

    public static Matrix3x2Like operator *(Matrix3x2Like a, Matrix3x2Like b) => new(
        a.M11 * b.M11 + a.M21 * b.M12, a.M12 * b.M11 + a.M22 * b.M12,
        a.M11 * b.M21 + a.M21 * b.M22, a.M12 * b.M21 + a.M22 * b.M22,
        a.M11 * b.Tx + a.M21 * b.Ty + a.Tx, a.M12 * b.Tx + a.M22 * b.Ty + a.Ty);
}
