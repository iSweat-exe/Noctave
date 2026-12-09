using Microsoft.Xna.Framework;
using Noctave.Framework.Graphics;
using Noctave.UI.Animation;
using Noctave.UI.Layout;

namespace Noctave.UI.Navigation;

/// <summary>Screen stack with a short fade + slide transition (design: fast, 180 ms).</summary>
public sealed class ScreenManager
{
    private readonly Stack<Screen> _stack = new();
    private Screen? _outgoing;
    private Screen? _pending;
    private bool _pendingPop;
    private readonly UIAnimation _t = new(1);
    private float _slide = 1;

    public Screen? Current => _stack.Count > 0 ? _stack.Peek() : null;
    public bool IsTransitioning => _outgoing is not null || _t.IsRunning;

    public Color Background => Current?.Background ?? Themes.Colors.Background;

    public void Push(Screen screen) => Begin(screen, false, 1);

    public void Replace(Screen screen)
    {
        if (_stack.Count > 0) _stack.Pop().OnLeave();
        Begin(screen, false, 0);
    }

    public void ReplaceAll(Screen screen)
    {
        while (_stack.Count > 0) _stack.Pop().OnLeave();
        Begin(screen, false, 0);
    }

    public void Pop()
    {
        if (_stack.Count <= 1) return;
        var leaving = _stack.Pop();
        leaving.OnLeave();
        _outgoing = leaving;
        _slide = -1;
        _t.Snap(0);
        _t.AnimateTo(1, 0.18f, EasingKind.EaseOutCubic);
        Current!.Manager = this;
        Current.OnEnter();
    }

    private void Begin(Screen screen, bool pop, float slide)
    {
        _outgoing = Current;
        screen.Manager = this;
        _stack.Push(screen);
        screen.OnEnter();
        _slide = slide;
        _t.Snap(0);
        _t.AnimateTo(1, 0.18f, EasingKind.EaseOutCubic);
        if (_outgoing is null) _t.Snap(1);
    }

    public void Update(UIContext ctx)
    {
        _t.Update(ctx.Dt);
        if (_outgoing is not null && !_t.IsRunning) _outgoing = null;
        var cur = Current;
        if (cur is null) return;
        // Only the incoming screen receives input while transitioning, and not during the first frames.
        if (_t.Value > 0.35f || _outgoing is null) cur.Update(ctx);
        if (ctx.Input.Pressed(Microsoft.Xna.Framework.Input.Keys.Escape) && !cur.HandlesEscape && ctx.Focus is null)
            Pop();
    }

    public void Draw(Renderer2D r, UIContext ctx)
    {
        var cur = Current;
        if (cur is null) return;
        float t = _t.Value;
        if (_outgoing is not null && t < 1)
        {
            r.PushOpacity(1 - t);
            r.PushTransform(Matrix3x2Like.Translation(-_slide * 40 * t, 0));
            _outgoing.Draw(r, ctx);
            r.PopTransform();
            r.PopOpacity();
            r.PushOpacity(t);
            r.PushTransform(Matrix3x2Like.Translation(_slide * 40 * (1 - t), 0));
            cur.Draw(r, ctx);
            r.PopTransform();
            r.PopOpacity();
        }
        else cur.Draw(r, ctx);
    }
}
