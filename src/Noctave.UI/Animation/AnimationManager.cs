namespace Noctave.UI.Animation;

/// <summary>One-shot timed callbacks and fire-and-forget animations (screen transitions, toasts).</summary>
public sealed class AnimationManager
{
    private readonly List<(UIAnimation anim, Action<float>? onValue, Action? onDone)> _active = new();

    public void Run(UIAnimation animation, float target, float seconds, Action<float>? onValue = null, Action? onDone = null,
        EasingKind easing = EasingKind.EaseOutCubic)
    {
        animation.AnimateTo(target, seconds, easing);
        _active.Add((animation, onValue, onDone));
    }

    public void Update(float dt)
    {
        for (int i = _active.Count - 1; i >= 0; i--)
        {
            var (anim, onValue, onDone) = _active[i];
            float v = anim.Update(dt);
            onValue?.Invoke(v);
            if (!anim.IsRunning)
            {
                _active.RemoveAt(i);
                onDone?.Invoke();
            }
        }
    }
}
