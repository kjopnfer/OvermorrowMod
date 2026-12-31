matrix WorldViewProjection;
float2 uTexel;
float2 uMaskOffset;
float2 uMaskScale;
float3 uUnlit;
float2 uUnlitOpacity;
float4 uLowerEdge;
float uGrowth;
float uLevel;
float uCore;
float uWave;
float uFade;
float uSlabOffsetBias;

// Red is brightness, green is half the distance from the center.
sampler CrackTexture : register(s0);
sampler MaskTexture : register(s1);

struct VertexData
{
    float4 Position : POSITION0;
    float2 TexCoord : TEXCOORD0;
};

VertexData CrackVertex(VertexData input)
{
    VertexData output = input;
    output.Position = mul(input.Position, WorldViewProjection);
    return output;
}

float2 Crack(float2 uv)
{
    float2 crack = tex2D(CrackTexture, uv).rg;
    float away = crack.g * 2;
    float mask = tex2D(MaskTexture, uMaskOffset + uv * uMaskScale).a;
    float grown = step(0.01, crack.r) * step(away, uGrowth) * mask;
    float front = saturate((uGrowth - away) * 5);
    float wave = saturate(1 - abs(uWave - away) * 4) * 0.35 * uFade;
    float core = max(0, 0.4 - away) * 0.8 * uCore;
    return float2(grown, (crack.r * (uLevel + core) + wave) * front * grown);
}

float Beside(float2 uv, float texels)
{
    float2 right = float2(uTexel.x * texels, 0);
    float2 down = float2(0, uTexel.y * texels);
    return Crack(uv + right).y + Crack(uv - right).y + Crack(uv + down).y + Crack(uv - down).y;
}

float3 Shade(float lit)
{
    float3 color = uUnlit;
    color = lerp(color, float3(0.125, 0.29, 0.94), step(0.27, lit));
    color = lerp(color, float3(0.1, 0.55, 1), step(0.45, lit));
    color = lerp(color, float3(0.43, 0.85, 1), step(0.66, lit));
    color = lerp(color, float3(0.925, 0.99, 1), step(0.88, lit));
    return color;
}

float4 CrackPass(VertexData input) : COLOR0
{
    float2 uv = input.TexCoord;
    float2 here = Crack(uv);

    float around = Beside(uv, 1) * 0.16 + Beside(uv, 2) * 0.08;
    float away = saturate(tex2D(CrackTexture, uv).g * 2);
    float opacity = here.x * max(lerp(uUnlitOpacity.x, uUnlitOpacity.y, away), step(0.27, here.y));
    float4 edge = uLowerEdge * Crack(uv - float2(0, uTexel.y)).x * (1 - here.x);
    float3 color = Shade(here.y) * opacity + float3(0.1, 0.33, 1) * around;
    return (float4(color, opacity) + edge) * uFade;
}

// Red and green are the slab's shift, blue is half its shade, alpha is half the distance from the center.
float4 SlabPass(VertexData input) : COLOR0
{
    float2 uv = input.TexCoord;
    float4 slab = tex2D(CrackTexture, uv);
    float shown = step(0.01, slab.b) * step(slab.a * 2, uGrowth) * uFade;
    float2 shift = (round(slab.rg * 255) - uSlabOffsetBias) * uTexel;
    float4 tile = tex2D(MaskTexture, uMaskOffset + (uv - shift) * uMaskScale);
    return float4(tile.rgb * slab.b * 2, tile.a) * shown;
}

technique ChiselCracks
{
    pass Cracks
    {
        VertexShader = compile vs_3_0 CrackVertex();
        PixelShader = compile ps_3_0 CrackPass();
    }
}

technique FloorSlabs
{
    pass Slabs
    {
        VertexShader = compile vs_3_0 CrackVertex();
        PixelShader = compile ps_3_0 SlabPass();
    }
}
