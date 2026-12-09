// Noctave SDF shape shader.
// Every UI shape (rounded rectangles, pills, circles, skewed tiles, borders, inset "depth" bands, glows) is a
// single quad whose coverage is computed from a signed distance field in the pixel shader. Edge antialiasing uses
// fwidth() of the distance, so edges stay exactly one pixel wide at any scale, rotation or DPI.

#if OPENGL
    #define SV_POSITION POSITION
    #define VS_SHADERMODEL vs_3_0
    #define PS_SHADERMODEL ps_3_0
#else
    #define VS_SHADERMODEL vs_4_0
    #define PS_SHADERMODEL ps_4_0
#endif

float4x4 MatrixTransform;

struct VSInput
{
    float4 Position : POSITION0;
    float4 Fill     : COLOR0;
    float4 Border   : COLOR1;
    float4 Band     : COLOR2;
    float2 Local    : TEXCOORD0; // pixel position relative to the shape centre
    float4 Size     : TEXCOORD1; // half width, half height, corner radius, border width
    float4 Params   : TEXCOORD2; // skew (x shift per y), type, band height, glow exponent
};

struct VSOutput
{
    float4 Position : SV_POSITION;
    float4 Fill     : COLOR0;
    float4 Border   : COLOR1;
    float4 Band     : COLOR2;
    float2 Local    : TEXCOORD0;
    float4 Size     : TEXCOORD1;
    float4 Params   : TEXCOORD2;
};

VSOutput MainVS(in VSInput input)
{
    VSOutput output;
    output.Position = mul(float4(input.Position.xyz, 1.0), MatrixTransform);
    output.Fill = input.Fill;
    output.Border = input.Border;
    output.Band = input.Band;
    output.Local = input.Local;
    output.Size = input.Size;
    output.Params = input.Params;
    return output;
}

float RoundRectSdf(float2 p, float2 halfSize, float radius)
{
    float2 q = abs(p) - halfSize + radius;
    return min(max(q.x, q.y), 0.0) + length(max(q, 0.0)) - radius;
}

float4 MainPS(VSOutput input) : COLOR0
{
    // All derivative instructions are evaluated before any branch: fwidth() inside divergent control flow is illegal in HLSL.
    float2 p = input.Local;
    p.x -= input.Params.x * p.y;

    float2 halfSize = input.Size.xy;
    float radius = min(input.Size.z, min(halfSize.x, halfSize.y));
    float borderWidth = input.Size.w;
    float bandHeight = input.Params.z;

    float d = RoundRectSdf(p, halfSize, radius);
    float aa = max(fwidth(d), 0.0001);
    float coverage = saturate(0.5 - d / aa);

    float py = max(fwidth(p.y), 0.0001);
    float bandMask = saturate(0.5 + (p.y - (halfSize.y - bandHeight)) / py) * step(0.0001, bandHeight);

    float inner = RoundRectSdf(p, halfSize - borderWidth, max(radius - borderWidth, 0.0));
    float innerAa = max(fwidth(inner), 0.0001);
    float borderMask = saturate(0.5 + inner / innerAa) * step(0.0001, borderWidth);

    float type = input.Params.y;
    float4 color = input.Fill;

    // type 2: flat polygon (icons). Edges are smoothed by MSAA.
    if (type > 1.5)
    {
        return float4(color.rgb * color.a, color.a);
    }

    // type 1: soft elliptical glow
    if (type > 0.5)
    {
        float2 e = input.Local / max(input.Size.xy, float2(0.0001, 0.0001));
        float falloff = saturate(1.0 - length(e));
        float a = pow(falloff, max(input.Params.w, 0.01)) * color.a;
        return float4(color.rgb * a, a);
    }

    // type 0: rounded rectangle, optionally skewed (parallelogram), with border and bottom band.
    color = lerp(color, input.Band, bandMask * input.Band.a);
    color = lerp(color, input.Border, borderMask * input.Border.a);

    float alpha = color.a * coverage;
    return float4(color.rgb * alpha, alpha);
}

technique SdfShape
{
    pass P0
    {
        VertexShader = compile VS_SHADERMODEL MainVS();
        PixelShader = compile PS_SHADERMODEL MainPS();
    }
}
