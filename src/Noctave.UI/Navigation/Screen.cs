using Noctave.Framework.Graphics;
using Noctave.UI.Layout;

namespace Noctave.UI.Navigation;

/// <summary>A full-screen page (calibration, home, song list, game...). Owns an element tree.</summary>
public abstract class Screen
{
    public UIRoot Root { get; } = new();
    public ScreenManager? Manager { get; internal set; }
    protected AppServices App { get; }
    /// <summary>Background clear colour behind the screen (letterbox bars use this too).</summary>
    public virtual Microsoft.Xna.Framework.Color Background => Themes.Colors.Background;

    protected Screen(AppServices app) => App = app;

    public virtual void OnEnter() { }
    public virtual void OnLeave() { }

    /// <summary>Whether the screen handles Escape itself (so the manager does not navigate back).</summary>
    public virtual bool HandlesEscape => false;

    public virtual void Update(UIContext ctx)
    {
        Root.Update(ctx);
    }

    public virtual void Draw(Renderer2D r, UIContext ctx)
    {
        Root.Draw(r, ctx);
    }

    /// <summary>For screens that interleave their own drawing with the element tree.</summary>
    protected void DrawContentOnly(Renderer2D r, UIContext ctx) => Root.Content.Draw(r, ctx);

    protected void DrawOverlayOnly(Renderer2D r, UIContext ctx)
    {
        Root.Overlay.Draw(r, ctx);
        Root.DrawTooltipOnly(r, ctx);
    }
}
