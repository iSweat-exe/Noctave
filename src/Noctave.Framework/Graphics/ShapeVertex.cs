using System.Runtime.InteropServices;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Noctave.Framework.Graphics;

/// <summary>Vertex of a shape quad. All shape parameters ride along the vertices so shapes batch freely.</summary>
[StructLayout(LayoutKind.Sequential)]
public struct ShapeVertex : IVertexType
{
    public Vector3 Position;
    public Color Fill;
    public Color Border;
    public Color Band;
    public Vector2 Local;
    public Vector4 Size;    // half w, half h, radius, border width
    public Vector4 Params;  // skew, type, band height, glow exponent

    public static readonly VertexDeclaration Declaration = new(
        new VertexElement(0, VertexElementFormat.Vector3, VertexElementUsage.Position, 0),
        new VertexElement(12, VertexElementFormat.Color, VertexElementUsage.Color, 0),
        new VertexElement(16, VertexElementFormat.Color, VertexElementUsage.Color, 1),
        new VertexElement(20, VertexElementFormat.Color, VertexElementUsage.Color, 2),
        new VertexElement(24, VertexElementFormat.Vector2, VertexElementUsage.TextureCoordinate, 0),
        new VertexElement(32, VertexElementFormat.Vector4, VertexElementUsage.TextureCoordinate, 1),
        new VertexElement(48, VertexElementFormat.Vector4, VertexElementUsage.TextureCoordinate, 2));

    VertexDeclaration IVertexType.VertexDeclaration => Declaration;
}
