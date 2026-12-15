matrix WorldViewProjection;
float uTime;
float uMotion;

sampler SmokeTexture : register(s0);
sampler FireTexture : register(s1);
sampler TongueTexture : register(s2);
sampler HeatTexture : register(s3);

struct VertexData
{
    float4 Position : POSITION0;
    float4 Color : COLOR0;
    float3 TexCoord : TEXCOORD0;
};

VertexData TrailVertex(VertexData input)
{
    VertexData output = input;
    output.Position = mul(input.Position, WorldViewProjection);
    return output;
}

float Ridge(float across)
{
    return 1 - abs(across * 2 - 1);
}

float BodyNoise(float dist, float across, float age)
{
    float wisp = tex2D(FireTexture, float2(dist * 0.9 - uTime * 1.4, across)).r;
    float2 drift = float2(0, (wisp - 0.3) * (0.04 + age * 0.12) * uMotion);
    float near = tex2D(SmokeTexture, float2(dist * 1.2 - uTime * 1.3, 0.1 + across * 0.8) + drift).r;
    float far = tex2D(SmokeTexture, float2(dist * 0.8 - uTime * 0.8 + 0.5, 0.9 - across * 0.8) + drift).r;
    return (near + far) * 0.425;
}

static const float TongueCount = 16;

float Tongues(float x, float time)
{
    float spacing = tex2D(SmokeTexture, float2((x * 0.7 + time * 0.6 * uMotion) * 0.07, 0.6)).r;
    x += (spacing - 0.5) * 1.8;

    float3 tongue = tex2D(TongueTexture, float2(x / TongueCount, 0.5)).rgb;
    float lobe = tongue.r;
    float phase = tongue.g * 6.283;
    float rate = (14 + 8 * tongue.b) * (0.5 + 0.5 * uMotion);

    float breathe = 0.5 + 0.5 * sin(time * rate + phase);
    float depth = min(0.55 * uMotion, 0.9);
    return (1 - depth + depth * breathe) * lobe;
}

float4 GlowPass(VertexData input) : COLOR0
{
    float3 color = float3(0.36, 0.2, 0.68) * pow(Ridge(input.TexCoord.y), 1.5) * (1 - input.TexCoord.x) * 0.55;
    return float4(color * input.Color.a, 1);
}

float4 BodyPass(VertexData input) : COLOR0
{
    float age = input.TexCoord.x;
    float across = input.TexCoord.y;
    float dist = input.TexCoord.z;

    float body = BodyNoise(dist, across, age);
    float flicker = 1 - 0.25 * uMotion + 0.6 * uMotion * tex2D(SmokeTexture, float2(dist * 1.5 - uTime * 0.7 * uMotion, 0.35)).r;
    float outer = 0.42 * (1 - Tongues(dist * 6 + across * across * 4 - uTime * 4 * uMotion, uTime) * flicker);
    float inner = 1 - 0.3 * (1 - Tongues(dist * 5 + (1 - across) * (1 - across) * 3 - uTime * 3.2 * uMotion + 31, uTime + 11) * flicker);
    float flameRidge = smoothstep(0, 0.9, 1 - abs((across - outer) / (inner - outer) * 2 - 1));

    float heat = saturate(flameRidge * pow(1 - age, 0.8) * (0.3 + body * 1.3));
    float3 color = tex2D(HeatTexture, float2(heat, 0.5)).rgb * smoothstep(0, 0.45, heat) * 1.1;
    return float4(color * input.Color.a, 1);
}

float4 CorePass(VertexData input) : COLOR0
{
    float age = input.TexCoord.x;
    float body = BodyNoise(input.TexCoord.z, input.TexCoord.y, age);
    float brightness = smoothstep(0.3, 0.75, Ridge(input.TexCoord.y) * pow(1 - age, 1.3) * (0.3 + body * 1.2));
    return float4(float3(0.9, 0.84, 1.0) * brightness * 0.5 * input.Color.a, 1);
}

technique Flame
{
    pass Glow
    {
        VertexShader = compile vs_2_0 TrailVertex();
        PixelShader = compile ps_2_0 GlowPass();
    }
    pass Body
    {
        VertexShader = compile vs_3_0 TrailVertex();
        PixelShader = compile ps_3_0 BodyPass();
    }
    pass Core
    {
        VertexShader = compile vs_2_0 TrailVertex();
        PixelShader = compile ps_2_0 CorePass();
    }
}
