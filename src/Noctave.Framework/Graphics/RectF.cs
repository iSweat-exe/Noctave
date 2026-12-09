using Microsoft.Xna.Framework;

namespace Noctave.Framework.Graphics;

/// <summary>Float rectangle in virtual (1920×1080) UI space.</summary>
public readonly record struct RectF(float X, float Y, float W, float H)
{
    public float Right => X + W;
    public float Bottom => Y + H;
    public float CenterX => X + W * 0.5f;
    public float CenterY => Y + H * 0.5f;
    public Vector2 Center => new(CenterX, CenterY);
    public bool IsEmpty => W <= 0 || H <= 0;

    public bool Contains(float px, float py) => px >= X && px < X + W && py >= Y && py < Y + H;
    public bool Contains(Vector2 p) => Contains(p.X, p.Y);

    public RectF Inflate(float dx, float dy) => new(X - dx, Y - dy, W + 2 * dx, H + 2 * dy);
    public RectF Inflate(float d) => Inflate(d, d);
    public RectF Offset(float dx, float dy) => new(X + dx, Y + dy, W, H);
    public RectF Deflate(float l, float t, float r, float b) => new(X + l, Y + t, W - l - r, H - t - b);

    public RectF Intersect(RectF o)
    {
        float x = MathF.Max(X, o.X), y = MathF.Max(Y, o.Y);
        float r = MathF.Min(Right, o.Right), b = MathF.Min(Bottom, o.Bottom);
        return r <= x || b <= y ? new RectF(x, y, 0, 0) : new RectF(x, y, r - x, b - y);
    }

    public bool Intersects(RectF o) => X < o.Right && Right > o.X && Y < o.Bottom && Bottom > o.Y;
}
