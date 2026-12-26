matrix WorldViewProjection;
float uTime;
float uSeed;
float uAge;
float uAlpha;
float uRim;

static const float3 Deep = float3(0.05, 0.45, 0.42);
static const float3 Cyan = float3(0.62, 1.0, 1.0);
static const float3 White = float3(1.0, 1.0, 1.0);
static const float3 Crimson = float3(0.76, 0.06, 0.23);

struct VertexData
{
    float4 Position : POSITION0;
    float2 TexCoord : TEXCOORD0;
};

VertexData MagicVertex(VertexData input)
{
    VertexData output = input;
    output.Position = mul(input.Position, WorldViewProjection);
    return output;
}

float Hash(float2 p)
{
    return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453);
}

float Noise(float2 p)
{
    float2 i = floor(p);
    float2 f = frac(p);
    f = f * f * (3.0 - 2.0 * f);
    return lerp(lerp(Hash(i), Hash(i + float2(1.0, 0.0)), f.x), lerp(Hash(i + float2(0.0, 1.0)), Hash(i + float2(1.0, 1.0)), f.x), f.y);
}

float Fbm(float2 p)
{
    float amplitude = 0.5;
    float result = 0.0;
    for (int i = 0; i < 4; i++)
    {
        result += amplitude * Noise(p);
        p *= 2.03;
        amplitude *= 0.5;
    }
    return result;
}

float4 Finish(float3 color, float alpha)
{
    alpha = saturate(alpha * uAlpha);
    return float4(color * alpha, 1.0);
}

float4 FlashPass(VertexData input) : COLOR0
{
    float2 q = input.TexCoord;
    float r = length(q);
    float angle = atan2(q.y, q.x);
    float n = Fbm(float2(angle * 1.5 + uSeed, r * 3.0 - uTime * 3.0));
    float rays = pow(abs(cos(angle * 2.0 + uTime * 3.0 + uSeed)), 16.0) * exp(-r * 3.0);
    float glow = exp(-r * r * 5.0);
    float core = exp(-r * r * 40.0);
    float3 color = lerp(Deep, Cyan, glow) + White * (core * 1.5 + rays);
    return Finish(color, glow * (0.5 + 0.6 * n) + core + rays * 0.8);
}

float4 RingPass(VertexData input) : COLOR0
{
    float2 q = input.TexCoord;
    float r = length(q);
    float angle = atan2(q.y, q.x);
    float n = Fbm(float2(angle * 3.0 + uSeed, uTime * 2.0 + r * 2.0));
    float d = (r - 0.82 + (n - 0.5) * 0.14) / 0.08;
    float band = exp(-d * d);
    float inner = (1.0 - smoothstep(0.0, 0.85, r)) * 0.3 * Fbm(q * 4.0 + uTime * 2.0);
    float3 color = lerp(Deep, Cyan, band) + White * pow(band, 3.0);
    return Finish(color, band + inner);
}

float4 BlastPass(VertexData input) : COLOR0
{
    float2 q = input.TexCoord;
    float r = length(q);
    float angle = atan2(q.y, q.x);
    float n = Fbm(float2(angle * 2.5 + uSeed, r * 4.0 - uTime * 6.0));
    float n2 = Fbm(q * 5.0 + float2(uTime * 3.0, uSeed));
    float edge = 0.55 + 0.4 * uAge;
    float ball = 1.0 - smoothstep(edge * 0.6, edge + (n - 0.5) * 0.35, r);
    float hollow = (1.0 - smoothstep(edge * 0.2, edge * 0.9, r)) * uAge;
    float core = exp(-r * r * (18.0 + 30.0 * uAge)) * (1.0 - uAge);
    float tendrils = pow(n2, 3.0) * ball * 2.0;
    float3 color = lerp(Cyan, Deep, smoothstep(0.0, edge, r)) + White * (core * 2.0 + tendrils * 0.5);
    color += Crimson * smoothstep(edge * 0.7, edge, r) * ball * 0.5 * uRim;
    return Finish(color, ball * (0.6 + 0.6 * n2) * (1.0 - hollow) + core);
}

float4 SlashPass(VertexData input) : COLOR0
{
    float u = input.TexCoord.x;
    float v = input.TexCoord.y;
    float rim = exp(-pow((1.0 - v) / 0.07, 2.0));
    float fill = smoothstep(0.0, 0.3, v) * (0.35 + 0.65 * v);
    float along = smoothstep(0.0, 0.5, u);
    float rimAlong = smoothstep(0.0, 0.35, u) * (0.4 + 0.6 * u);
    float3 color = lerp(Deep, Cyan, v) * fill * along * 0.9 + White * rim * rimAlong * 1.5;
    return float4(saturate(color * uAlpha), 1.0);
}

technique CeladonMagic
{
    pass Flash
    {
        VertexShader = compile vs_3_0 MagicVertex();
        PixelShader = compile ps_3_0 FlashPass();
    }
    pass Ring
    {
        VertexShader = compile vs_3_0 MagicVertex();
        PixelShader = compile ps_3_0 RingPass();
    }
    pass Blast
    {
        VertexShader = compile vs_3_0 MagicVertex();
        PixelShader = compile ps_3_0 BlastPass();
    }
    pass Slash
    {
        VertexShader = compile vs_3_0 MagicVertex();
        PixelShader = compile ps_3_0 SlashPass();
    }
}
