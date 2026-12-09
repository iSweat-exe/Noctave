namespace Noctave.UI.Animation;

/// <summary>
/// A float that animates toward a target with an easing curve. Plain struct-like class so components can
/// hold one per property (hover, press, scroll…) without allocating per frame.
/// </summary>
public sealed class UIAnimation
{
    private float _from, _to;
    private float _elapsed, _duration;
    private EasingKind _easing = EasingKind.EaseOutCubic;

    public float Value { get; private set; }
    public bool IsRunning => _elapsed < _duration;

    public UIAnimation(float initial = 0) => Value = _from = _to = initial;

    public void Snap(float value)
    {
        Value = _from = _to = value;
        _elapsed = _duration = 0;
    }

    /// <summary>Starts a new animation unless it already heads for the same target.</summary>
    public void AnimateTo(float target, float seconds, EasingKind easing = EasingKind.EaseOutCubic)
    {
        if (MathF.Abs(target - _to) < 1e-4f) return;
        _from = Value;
        _to = target;
        _elapsed = 0;
        _duration = MathF.Max(seconds, 1e-4f);
        _easing = easing;
    }

    public float Update(float dt)
    {
        if (_elapsed >= _duration) { Value = _to; return Value; }
        _elapsed += dt;
        float t = Math.Min(1f, _elapsed / _duration);
        Value = _from + (_to - _from) * Easing.Apply(_easing, t);
        return Value;
    }
}
