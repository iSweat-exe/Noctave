using Microsoft.Xna.Framework;
using Noctave.Framework.Graphics;
using Noctave.Framework.Input;
using Noctave.UI.Animation;

namespace Noctave.UI.Layout;

/// <summary>Per-frame state shared by all elements: input, renderer, pointer ownership, focus.</summary>
public sealed class UIContext
{
    public InputState Input { get; set; } = null!;
    public Renderer2D Renderer { get; set; } = null!;
    public AnimationManager Animations { get; } = new();
    public float Dt { get; set; }
    public double Time { get; set; }
    public UIElement? Hot { get; set; }
    public UIElement? Active { get; set; }
    public UIElement? Focus { get; set; }
    public string? TooltipText { get; set; }
    public Vector2 Mouse => Input.Mouse;
    public long Frame { get; set; }

    public Action<string>? Toast { get; set; }

    public bool IsHot(UIElement e) => Hot == e && (Active is null || Active == e);
    public bool IsPressed(UIElement e) => Active == e && Hot == e && Input.LeftDown;
}
