using Microsoft.Xna.Framework;
using Noctave.Framework.Graphics;
using Noctave.UI.Themes;

namespace Noctave.Game.Rendering;

/// <summary>Spark particles and key flashes spawned on hits. Fixed-size pool: nothing is allocated while playing.</summary>
public sealed class HitEffects
{
    private struct Spark
    {
        public float X, Y, Vx, Vy, Life, Max, Size;
        public Color Color;
    }

    private struct Flash
    {
        public float X, Y, W, Life;
        public Color Color;
    }

    private readonly Spark[] _sparks = new Spark[384];
    private readonly Flash[] _flashes = new Flash[48];
    private int _next, _nextFlash;
    private uint _seed = 0x9E3779B9;

    /// <summary>0 = none, 1 = light, 2 = intense (theme "Étincelles").</summary>
    public int Intensity { get; set; } = 1;

    private float Rand()
    {
        _seed ^= _seed << 13; _seed ^= _seed >> 17; _seed ^= _seed << 5;
        return (_seed & 0xFFFFFF) / (float)0x1000000;
    }

    public void Hit(float x, float y, float keyWidth, Color color, bool perfect)
    {
        _flashes[_nextFlash] = new Flash { X = x, Y = y, W = keyWidth, Life = 1, Color = color };
        _nextFlash = (_nextFlash + 1) % _flashes.Length;
        if (Intensity <= 0) return;
        int count = (Intensity == 1 ? 7 : 16) + (perfect ? 4 : 0);
        for (int i = 0; i < count; i++)
        {
            float a = -MathF.PI * (0.1f + 0.8f * Rand());
            float v = 180 + Rand() * (Intensity == 1 ? 280 : 460);
            _sparks[_next] = new Spark
            {
                X = x + (Rand() - 0.5f) * keyWidth * 0.8f, Y = y,
                Vx = MathF.Cos(a) * v * 0.6f, Vy = MathF.Sin(a) * v,
                Life = 0, Max = 0.35f + Rand() * 0.4f, Size = 3 + Rand() * 4, Color = color,
            };
            _next = (_next + 1) % _sparks.Length;
        }
    }

    public void Update(float dt)
    {
        for (int i = 0; i < _sparks.Length; i++)
        {
            ref var s = ref _sparks[i];
            if (s.Life >= s.Max) continue;
            s.Life += dt;
            s.Vy += 900 * dt;
            s.X += s.Vx * dt;
            s.Y += s.Vy * dt;
        }
        for (int i = 0; i < _flashes.Length; i++)
            if (_flashes[i].Life > 0) _flashes[i].Life = MathF.Max(0, _flashes[i].Life - dt * 3.2f);
    }

    public void Draw(Renderer2D r)
    {
        for (int i = 0; i < _flashes.Length; i++)
        {
            ref var f = ref _flashes[i];
            if (f.Life <= 0) continue;
            r.Glow(f.X, f.Y, f.W * (1.2f + (1 - f.Life) * 0.8f), 90 * f.Life + 20, Colors.Alpha(f.Color, 0.55f * f.Life), 2f);
        }
        for (int i = 0; i < _sparks.Length; i++)
        {
            ref var s = ref _sparks[i];
            if (s.Life >= s.Max) continue;
            float t = 1 - s.Life / s.Max;
            r.Circle(s.X, s.Y, s.Size * (0.4f + 0.6f * t), Colors.Alpha(s.Color, t));
        }
    }
}
