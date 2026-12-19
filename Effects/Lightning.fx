matrix WorldViewProjection;
float uTime;
float3 uCore;
float3 uMid;
float3 uEdge;

sampler ElectricityTexture : register(s0);

struct VertexData
{
    float4 Position : POSITION0;
    float3 TexCoord : TEXCOORD0;
};

VertexData LightningVertex(VertexData input)
{
    VertexData output = input;
    output.Position = mul(input.Position, WorldViewProjection);
    return output;
}

float3 Shade(float d, float crawl)
{
    float falloff = max(1 - d, 0.0001);
    float body = pow(falloff, 2.5) * crawl;
    float core = (1 - smoothstep(0, 0.22, d)) * (0.6 + 0.4 * crawl);
    return uEdge * body + uMid * pow(falloff, 5) * crawl * 1.2 + uCore * core;
}

float4 BoltPass(VertexData input) : COLOR0
{
    float u = input.TexCoord.x;
    float v = input.TexCoord.y;

    float a = tex2D(ElectricityTexture, float2(u / 90 - uTime * 2, 0.5 + v * 0.45)).r;
    float b = tex2D(ElectricityTexture, float2(u / 140 + uTime * 1.1, 0.5 - v * 0.35)).r;
    float crawl = 0.3 + 1.6 * a + 1.6 * a * b;

    return float4(Shade(abs(v), crawl) * input.TexCoord.z, 1);
}

float4 GlowPass(VertexData input) : COLOR0
{
    return float4(Shade(length(input.TexCoord.xy), 1) * input.TexCoord.z, 1);
}

float4 OrbPass(VertexData input) : COLOR0
{
    float2 uv = input.TexCoord.xy;
    float d = length(uv);
    float angle = atan2(uv.y, uv.x);
    float falloff = max(1 - d, 0.0001);

    float swirl = 0.5 + 0.25 * sin(3 * angle + 5 * uTime + 9 * d) + 0.25 * sin(5 * angle - 3 * uTime);
    float halo = pow(falloff, 2.2) * (0.7 + 0.6 * swirl * smoothstep(0.2, 0.6, d));
    float3 color = uEdge * halo * 0.9 + uMid * pow(falloff, 3.5) * 1.1 + uCore * (1 - smoothstep(0, 0.45, d));

    return float4(color * input.TexCoord.z, 1);
}

technique Lightning
{
    pass Bolt
    {
        VertexShader = compile vs_3_0 LightningVertex();
        PixelShader = compile ps_3_0 BoltPass();
    }
    pass Glow
    {
        VertexShader = compile vs_3_0 LightningVertex();
        PixelShader = compile ps_3_0 GlowPass();
    }
    pass Orb
    {
        VertexShader = compile vs_3_0 LightningVertex();
        PixelShader = compile ps_3_0 OrbPass();
    }
}
