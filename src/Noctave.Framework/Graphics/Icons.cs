using Microsoft.Xna.Framework;

namespace Noctave.Framework.Graphics;

public enum Icon
{
    Gear, Home, Note, Trophy, Heart, Star, Play, Pause, ChevronLeft, ChevronRight, ChevronDown, ChevronUp,
    Search, Midi, Clock, Users, Check, Close, Target, Palette, Power, Sliders, Volume, Piano, Gamepad,
    Monitor, Globe, Keyboard, Dice, Repeat, Download, Eye, Trash, Copy,
}

/// <summary>
/// Small vector icon set drawn from SDF primitives and flat polygons (no image assets), in a unit box.
/// Style matches the design's solid 26 px icons.
/// </summary>
public static class Icons
{
    public static void Draw(Renderer2D r, Icon icon, float x, float y, float size, Color c)
    {
        float k = size;
        Vector2 P(float u, float v) => new(x + u * k, y + v * k);
        float T(float t) => t * k;
        void Disc(float u, float v, float rad) => r.Circle(x + u * k, y + v * k, rad * k, c);
        void Ring(float u, float v, float rad, float stroke) => r.Ring(x + u * k, y + v * k, rad * k, stroke * k, c);
        void Ln(float u0, float v0, float u1, float v1, float th) => r.Line(P(u0, v0), P(u1, v1), th * k, c);
        void Poly(params (float u, float v)[] pts)
        {
            Span<Vector2> s = stackalloc Vector2[pts.Length];
            for (int i = 0; i < pts.Length; i++) s[i] = P(pts[i].u, pts[i].v);
            r.Polygon(s, c);
        }
        void Box(float u, float v, float w, float h, float rad) => r.RoundRect(new RectF(x + u * k, y + v * k, w * k, h * k), rad * k, c);
        void BoxRing(float u, float v, float w, float h, float rad, float stroke) =>
            r.RoundRect(new RectF(x + u * k, y + v * k, w * k, h * k), rad * k, Color.Transparent, c, stroke * k);
        void Arc(float u, float v, float rad, float a0, float a1, float th)
        {
            const int steps = 14;
            Vector2 prev = default;
            for (int i = 0; i <= steps; i++)
            {
                float a = MathHelper.ToRadians(a0 + (a1 - a0) * i / steps);
                var p = P(u + MathF.Cos(a) * rad, v + MathF.Sin(a) * rad);
                if (i > 0) r.Line(prev, p, th * k, c);
                prev = p;
            }
        }

        switch (icon)
        {
            case Icon.Gear:
                for (int i = 0; i < 8; i++)
                {
                    float a = i * MathF.PI / 4;
                    Ln(0.5f + MathF.Cos(a) * 0.3f, 0.5f + MathF.Sin(a) * 0.3f, 0.5f + MathF.Cos(a) * 0.44f, 0.5f + MathF.Sin(a) * 0.44f, 0.16f);
                }
                Ring(0.5f, 0.5f, 0.3f, 0.13f);
                break;
            case Icon.Home:
                Poly((0.06f, 0.52f), (0.5f, 0.1f), (0.94f, 0.52f), (0.82f, 0.52f), (0.5f, 0.22f), (0.18f, 0.52f));
                Poly((0.2f, 0.5f), (0.5f, 0.24f), (0.8f, 0.5f), (0.8f, 0.9f), (0.6f, 0.9f), (0.6f, 0.62f), (0.4f, 0.62f), (0.4f, 0.9f), (0.2f, 0.9f));
                break;
            case Icon.Note:
                Disc(0.28f, 0.78f, 0.15f); Disc(0.74f, 0.7f, 0.15f);
                Ln(0.4f, 0.78f, 0.4f, 0.22f, 0.1f); Ln(0.86f, 0.7f, 0.86f, 0.14f, 0.1f);
                Poly((0.4f, 0.17f), (0.91f, 0.07f), (0.91f, 0.27f), (0.4f, 0.37f));
                break;
            case Icon.Trophy:
                Poly((0.24f, 0.1f), (0.76f, 0.1f), (0.7f, 0.5f), (0.58f, 0.64f), (0.42f, 0.64f), (0.3f, 0.5f));
                Arc(0.2f, 0.28f, 0.12f, 90, 270, 0.07f); Arc(0.8f, 0.28f, 0.12f, -90, 90, 0.07f);
                Box(0.44f, 0.6f, 0.12f, 0.2f, 0.02f); Box(0.28f, 0.8f, 0.44f, 0.1f, 0.04f);
                break;
            case Icon.Heart:
                Disc(0.3f, 0.34f, 0.22f); Disc(0.7f, 0.34f, 0.22f);
                Poly((0.09f, 0.42f), (0.5f, 0.9f), (0.91f, 0.42f), (0.5f, 0.3f));
                break;
            case Icon.Star:
            {
                Span<Vector2> pts = stackalloc Vector2[10];
                for (int i = 0; i < 10; i++)
                {
                    float a = -MathF.PI / 2 + i * MathF.PI / 5, rad = i % 2 == 0 ? 0.5f : 0.22f;
                    pts[i] = P(0.5f + MathF.Cos(a) * rad, 0.54f + MathF.Sin(a) * rad);
                }
                r.Polygon(pts, c);
                break;
            }
            case Icon.Play: Poly((0.22f, 0.1f), (0.88f, 0.5f), (0.22f, 0.9f)); break;
            case Icon.Pause: Box(0.2f, 0.12f, 0.2f, 0.76f, 0.04f); Box(0.6f, 0.12f, 0.2f, 0.76f, 0.04f); break;
            case Icon.ChevronLeft: Ln(0.64f, 0.14f, 0.3f, 0.5f, 0.14f); Ln(0.3f, 0.5f, 0.64f, 0.86f, 0.14f); break;
            case Icon.ChevronRight: Ln(0.36f, 0.14f, 0.7f, 0.5f, 0.14f); Ln(0.7f, 0.5f, 0.36f, 0.86f, 0.14f); break;
            case Icon.ChevronDown: Ln(0.14f, 0.36f, 0.5f, 0.7f, 0.14f); Ln(0.5f, 0.7f, 0.86f, 0.36f, 0.14f); break;
            case Icon.ChevronUp: Ln(0.14f, 0.64f, 0.5f, 0.3f, 0.14f); Ln(0.5f, 0.3f, 0.86f, 0.64f, 0.14f); break;
            case Icon.Search: Ring(0.42f, 0.42f, 0.28f, 0.12f); Ln(0.64f, 0.64f, 0.9f, 0.9f, 0.14f); break;
            case Icon.Midi:
                Ring(0.5f, 0.5f, 0.42f, 0.1f);
                Disc(0.5f, 0.24f, 0.06f); Disc(0.24f, 0.44f, 0.06f); Disc(0.76f, 0.44f, 0.06f); Disc(0.32f, 0.7f, 0.06f); Disc(0.68f, 0.7f, 0.06f);
                break;
            case Icon.Clock: Ring(0.5f, 0.5f, 0.42f, 0.1f); Ln(0.5f, 0.5f, 0.5f, 0.24f, 0.09f); Ln(0.5f, 0.5f, 0.7f, 0.58f, 0.09f); break;
            case Icon.Users:
                Disc(0.38f, 0.3f, 0.17f); Box(0.1f, 0.54f, 0.56f, 0.36f, 0.18f);
                Disc(0.72f, 0.34f, 0.13f); Box(0.62f, 0.56f, 0.3f, 0.3f, 0.14f);
                break;
            case Icon.Check: Ln(0.12f, 0.54f, 0.4f, 0.8f, 0.14f); Ln(0.4f, 0.8f, 0.9f, 0.2f, 0.14f); break;
            case Icon.Close: Ln(0.18f, 0.18f, 0.82f, 0.82f, 0.14f); Ln(0.82f, 0.18f, 0.18f, 0.82f, 0.14f); break;
            case Icon.Target: Ring(0.5f, 0.5f, 0.42f, 0.09f); Ring(0.5f, 0.5f, 0.24f, 0.09f); Disc(0.5f, 0.5f, 0.09f); break;
            case Icon.Palette:
                Ring(0.5f, 0.5f, 0.42f, 0.1f);
                Disc(0.34f, 0.4f, 0.07f); Disc(0.55f, 0.3f, 0.07f); Disc(0.7f, 0.5f, 0.07f); Disc(0.4f, 0.65f, 0.07f);
                break;
            case Icon.Power: Arc(0.5f, 0.54f, 0.34f, -60, 240, 0.13f); Ln(0.5f, 0.1f, 0.5f, 0.5f, 0.13f); break;
            case Icon.Sliders:
                Ln(0.1f, 0.25f, 0.9f, 0.25f, 0.09f); Ln(0.1f, 0.5f, 0.9f, 0.5f, 0.09f); Ln(0.1f, 0.75f, 0.9f, 0.75f, 0.09f);
                Disc(0.34f, 0.25f, 0.12f); Disc(0.68f, 0.5f, 0.12f); Disc(0.44f, 0.75f, 0.12f);
                break;
            case Icon.Volume:
                Poly((0.1f, 0.38f), (0.3f, 0.38f), (0.52f, 0.18f), (0.52f, 0.82f), (0.3f, 0.62f), (0.1f, 0.62f));
                Arc(0.52f, 0.5f, 0.2f, -45, 45, 0.09f); Arc(0.52f, 0.5f, 0.36f, -45, 45, 0.09f);
                break;
            case Icon.Piano:
                BoxRing(0.08f, 0.16f, 0.84f, 0.68f, 0.1f, 0.09f);
                Box(0.3f, 0.2f, 0.1f, 0.34f, 0.02f); Box(0.6f, 0.2f, 0.1f, 0.34f, 0.02f);
                Ln(0.5f, 0.55f, 0.5f, 0.84f, 0.07f);
                break;
            case Icon.Gamepad:
                Box(0.06f, 0.26f, 0.88f, 0.5f, 0.24f);
                break;
            case Icon.Monitor: BoxRing(0.08f, 0.14f, 0.84f, 0.56f, 0.08f, 0.09f); Ln(0.5f, 0.7f, 0.5f, 0.86f, 0.09f); Ln(0.28f, 0.88f, 0.72f, 0.88f, 0.09f); break;
            case Icon.Globe: Ring(0.5f, 0.5f, 0.42f, 0.09f); BoxRing(0.3f, 0.08f, 0.4f, 0.84f, 0.2f, 0.08f); Ln(0.08f, 0.5f, 0.92f, 0.5f, 0.08f); break;
            case Icon.Keyboard:
                BoxRing(0.06f, 0.2f, 0.88f, 0.6f, 0.1f, 0.09f);
                for (int i = 0; i < 4; i++) Box(0.2f + i * 0.17f, 0.36f, 0.09f, 0.09f, 0.02f);
                Box(0.28f, 0.58f, 0.44f, 0.09f, 0.02f);
                break;
            case Icon.Dice:
                BoxRing(0.1f, 0.1f, 0.8f, 0.8f, 0.16f, 0.1f);
                Disc(0.32f, 0.32f, 0.07f); Disc(0.68f, 0.68f, 0.07f); Disc(0.5f, 0.5f, 0.07f); Disc(0.68f, 0.32f, 0.07f); Disc(0.32f, 0.68f, 0.07f);
                break;
            case Icon.Repeat:
                Arc(0.5f, 0.5f, 0.34f, -150, 100, 0.1f); Poly((0.68f, 0.06f), (0.92f, 0.3f), (0.64f, 0.34f));
                break;
            case Icon.Download: Ln(0.5f, 0.1f, 0.5f, 0.62f, 0.12f); Poly((0.24f, 0.46f), (0.76f, 0.46f), (0.5f, 0.76f)); Box(0.14f, 0.84f, 0.72f, 0.09f, 0.03f); break;
            case Icon.Trash:
                Ln(0.18f, 0.26f, 0.82f, 0.26f, 0.1f); Ln(0.4f, 0.14f, 0.6f, 0.14f, 0.1f);
                Ln(0.27f, 0.32f, 0.31f, 0.86f, 0.1f); Ln(0.73f, 0.32f, 0.69f, 0.86f, 0.1f); Ln(0.31f, 0.86f, 0.69f, 0.86f, 0.1f);
                Ln(0.43f, 0.42f, 0.44f, 0.74f, 0.08f); Ln(0.57f, 0.42f, 0.56f, 0.74f, 0.08f);
                break;
            case Icon.Copy:
                Ln(0.14f, 0.32f, 0.62f, 0.32f, 0.1f); Ln(0.14f, 0.32f, 0.14f, 0.86f, 0.1f); Ln(0.14f, 0.86f, 0.62f, 0.86f, 0.1f); Ln(0.62f, 0.32f, 0.62f, 0.86f, 0.1f);
                Ln(0.36f, 0.14f, 0.86f, 0.14f, 0.1f); Ln(0.86f, 0.14f, 0.86f, 0.68f, 0.1f); Ln(0.36f, 0.14f, 0.36f, 0.3f, 0.1f); Ln(0.7f, 0.68f, 0.86f, 0.68f, 0.1f);
                break;
            case Icon.Eye: Arc(0.5f, 0.78f, 0.5f, 225, 315, 0.1f); Arc(0.5f, 0.22f, 0.5f, 45, 135, 0.1f); Disc(0.5f, 0.5f, 0.16f); break;
        }
    }

    public static void Draw(Renderer2D r, Icon icon, RectF box, Color c) =>
        Draw(r, icon, box.CenterX - MathF.Min(box.W, box.H) * 0.5f, box.CenterY - MathF.Min(box.W, box.H) * 0.5f, MathF.Min(box.W, box.H), c);
}
