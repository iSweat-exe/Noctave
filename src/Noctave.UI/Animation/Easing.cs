namespace Noctave.UI.Animation;

public enum EasingKind
{
    Linear,
    EaseOutCubic,
    EaseInOutCubic,
    EaseOutBack,
    EaseOutQuint,
}

public static class Easing
{
    public static float Apply(EasingKind kind, float t)
    {
        t = Math.Clamp(t, 0f, 1f);
        switch (kind)
        {
            case EasingKind.EaseOutCubic: { float u = 1 - t; return 1 - u * u * u; }
            case EasingKind.EaseInOutCubic: return t < 0.5f ? 4 * t * t * t : 1 - MathF.Pow(-2 * t + 2, 3) / 2;
            case EasingKind.EaseOutBack:
            {
                const float c1 = 1.70158f, c3 = c1 + 1;
                float u = t - 1;
                return 1 + c3 * u * u * u + c1 * u * u;
            }
            case EasingKind.EaseOutQuint: { float u = 1 - t; return 1 - u * u * u * u * u; }
            default: return t;
        }
    }
}
