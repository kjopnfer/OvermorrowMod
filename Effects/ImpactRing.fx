matrix WorldViewProjection;
float uProgress;
float uSeed;
float uBrightness;
float uWhiteHeat;
float uFade;
float3 uDeep;
float3 uBright;

sampler NoiseTexture : register(s0);

static const float FinalRadius = 0.72;

struct VertexData
{
    float4 Position : POSITION0;
    float2 TexCoord : TEXCOORD0;
};

VertexData RingVertex(VertexData input)
{
    VertexData output = input;
    output.Position = mul(input.Position, WorldViewProjection);
    return output;
}

float4 RingPass(VertexData input) : COLOR0
{
    float2 uv = input.TexCoord * 2 - 1;
    float r = length(uv);
    float turn = atan2(uv.y, uv.x) / 6.28318;
    float grow = 1 - pow(1 - uProgress, 3);
    float width = lerp(0.095, 0.014, uProgress) * min(1, grow * 2.5 + 0.01);
    float across = (r - FinalRadius * grow) / width;

    float flow = tex2D(NoiseTexture, float2(turn * 4 + uSeed + uProgress * 0.9, 0.5 + across * 0.22)).r;
    float surge = tex2D(NoiseTexture, float2(turn * 2 - uSeed - uProgress * 0.6, 0.5 - across * 0.18)).r;
    float energy = smoothstep(0.2, 0.7, flow * 0.6 + surge * 0.6);

    float soft = 0.012 / width;
    float band = 1 - smoothstep(1 - soft, 1 + soft, abs(across));
    float core = 1 - smoothstep(0.05 + 0.14 * energy, 0.2 + 0.3 * energy, abs(across - 0.25 + (flow - 0.5) * 0.35));
    float glow = exp(-max(0, abs(across) - 1) * width * 22) * 0.4;

    float lit = (1 - smoothstep(0.1, 1, abs(across))) * (0.25 + 0.75 * energy) * uBrightness;
    float3 body = lerp(uDeep, uBright * 0.85, lit);
    float3 hot = lerp(body, float3(1, 1, 1), core * (0.5 + 0.5 * energy) * uWhiteHeat);
    float3 color = lerp(uDeep * glow, hot, band);
    color *= uFade * (1 - smoothstep(0.88, 1, r));
    return float4(color, max(color.r, max(color.g, color.b)));
}

technique ImpactRing
{
    pass Ring
    {
        VertexShader = compile vs_3_0 RingVertex();
        PixelShader = compile ps_3_0 RingPass();
    }
}
