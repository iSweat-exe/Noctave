using Microsoft.Xna.Framework;
using Noctave.Framework.Graphics;
using Noctave.UI.Layout;
using Noctave.UI.Themes;

namespace Noctave.UI.Components;

/// <summary>Rounded container with fill, optional border, depth band and clipping.</summary>
public class Panel : UIContainer
{
    public Color Fill { get; set; } = Colors.Panel;
    public Color Border { get; set; } = Color.Transparent;
    public float BorderWidth { get; set; }
    public float Radius { get; set; } = 16;
    public Color Band { get; set; } = Color.Transparent;
    public float BandHeight { get; set; }
    public float SkewDegrees { get; set; }

    protected override void DrawBackground(Renderer2D r, UIContext ctx)
    {
        if (Fill.A == 0 && BorderWidth <= 0) return;
        r.Shape(new ShapeStyle
        {
            Rect = Rect, Radius = Radius, Fill = Fill, FillBottom = Fill, Border = Border, BorderWidth = BorderWidth,
            Band = Band, BandHeight = BandHeight, SkewDegrees = SkewDegrees,
        });
    }
}
