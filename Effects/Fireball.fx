matrix WorldViewProjection;
float uTime;
float uSeed;

float uQuad;
float uSpin;
float uGhost;
float uFull;
float uCool;
float2 uVelocity;

float uLength;
float uHeatScale;

float uAge;
float uRotation;

float uProgress;
float uFlash;
float uRing;

sampler HeatTexture : register(s0);
sampler FireTexture : register(s1);
sampler SmokeTexture : register(s2);
sampler VortexTexture : register(s3);
sampler CoreTexture : register(s4);
sampler BurstTexture : register(s5);
sampler PuffTexture : register(s6);

struct VertexData
{
    float4 Position : POSITION0;
    float2 TexCoord : TEXCOORD0;
};

VertexData FlameVertex(VertexData input)
{
    VertexData output = input;
    output.Position = mul(input.Position, WorldViewProjection);
    return output;
}

float2 Rotate(float2 p, float angle)
{
    float c = cos(angle);
    float s = sin(angle);
    return float2(c * p.x - s * p.y, s * p.x + c * p.y);
}

float Ridge(float across)
{
    return 1 - abs(across * 2 - 1);
}

float MirrorAngle(float2 q, float shift)
{
    return abs(frac(atan2(q.y, q.x) / 6.2832 + 0.5 + shift) * 2 - 1);
}

float4 HeatColor(float heat)
{
    heat = saturate(heat);
    return float4(tex2D(HeatTexture, float2(heat, 0.5)).rgb * smoothstep(0, 0.35, heat), 1);
}

float4 BallPass(VertexData input) : COLOR0
{
    float2 q = input.TexCoord * uQuad;
    float d = length(q);
    float t = uTime;

    float around = MirrorAngle(q, uSpin * (d * 0.18 - t * 0.12));
    float flowIn = tex2D(FireTexture, float2(d * 0.55 + t * 1.1 + uSeed, 0.28 + 0.42 * around)).r;
    float body = tex2D(SmokeTexture, float2(d * 0.35 + t * 0.55 + uSeed * 0.37, 0.4 + 0.2 * around)).r;
    float arms = tex2D(VortexTexture, Rotate(q / 2.2, -uSpin * t * 2.6) * 0.5 + 0.5).r;
    float core = tex2D(CoreTexture, Rotate(q / 1.4, -uSpin * t * 3.4) * 0.5 + 0.5).r;

    float2 outward = q / max(d, 0.001);
    float speed = length(uVelocity);
    float back = speed > 0.001 ? max(0, dot(outward, -uVelocity / speed)) : 0;
    float edge = 0.95 + (body - 0.5) * 0.45 + back * back * min(speed, 1.6) * (0.6 + flowIn);
    float mask = 1 - smoothstep(edge * 0.45, edge, d);

    float heat = mask * (0.25 + flowIn * 0.7 + body * 0.3) + arms * 0.6 * (1 - smoothstep(0.5, 1.5, d)) + core * 0.8;
    heat *= (1 + uFull * 0.12 * sin(t * 14 + d * 9)) * (1 - uGhost * 0.5) * uCool;
    return HeatColor(heat);
}

float4 TrailPass(VertexData input) : COLOR0
{
    float age = input.TexCoord.x;
    float across = input.TexCoord.y;
    float dist = age * uLength;

    float wisp = tex2D(FireTexture, float2(dist * 0.9 - uTime * 1.4 + uSeed, across)).r;
    float near = tex2D(SmokeTexture, float2(dist * 1.2 - uTime * 1.3 + uSeed, 0.38 + across * 0.24 + (wisp - 0.3) * 0.05)).r;
    float heat = pow(Ridge(across), 0.8) * pow(1 - age, 0.8) * (0.3 + near * 0.8 + wisp * 0.6) * uHeatScale;
    return HeatColor(heat);
}

float4 PuffPass(VertexData input) : COLOR0
{
    float2 q = input.TexCoord;
    float shape = tex2D(PuffTexture, Rotate(q, uRotation) * 0.5 + 0.5).r;
    float body = tex2D(SmokeTexture, float2(q.x * 0.6 + uSeed + uAge * 0.8, 0.42 + q.y * 0.12)).r;
    float heat = shape * (0.6 + body * 0.8) * 1.9 * pow(1 - uAge, 0.9) - uAge * 0.35;
    return HeatColor(heat);
}

float4 BlastPass(VertexData input) : COLOR0
{
    float2 q = input.TexCoord * 1.15;
    float d = length(q);
    float p = uProgress;
    float grow = 1 - pow(1 - p, 3);

    float around = MirrorAngle(q, uSeed * 0.1);
    float flowOut = tex2D(FireTexture, float2(d * 0.8 - p * 2.2 + uSeed, 0.28 + 0.42 * around)).r;
    float body = tex2D(SmokeTexture, float2(d * 0.5 - p * 1.2 + uSeed * 0.5, 0.4 + 0.2 * around)).r;
    float burst = tex2D(BurstTexture, Rotate(q / max(grow * 1.1, 0.05), uSeed + p * 1.5) * 0.5 + 0.5).r;

    float edge = max(grow * (0.8 + (body - 0.5) * 0.4), 0.01);
    float mask = 1 - smoothstep(edge * 0.5, edge, d);
    float heat = (mask * (0.3 + flowOut * 0.75 + body * 0.4) + burst * 0.5) * (1 - p) * 1.35;
    heat += uFlash * (1 - smoothstep(0, 0.55, d));

    float ringOffset = (d - (0.2 + grow) - (body - 0.5) * 0.1) * 12;
    float ring = exp(-ringOffset * ringOffset) * uRing;
    float3 ringColor = tex2D(HeatTexture, float2(0.92, 0.5)).rgb * ring * 0.8;
    return HeatColor(heat) + float4(ringColor, 0);
}

technique Fireball
{
    pass Ball
    {
        VertexShader = compile vs_3_0 FlameVertex();
        PixelShader = compile ps_3_0 BallPass();
    }
    pass Trail
    {
        VertexShader = compile vs_3_0 FlameVertex();
        PixelShader = compile ps_3_0 TrailPass();
    }
    pass Puff
    {
        VertexShader = compile vs_3_0 FlameVertex();
        PixelShader = compile ps_3_0 PuffPass();
    }
    pass Blast
    {
        VertexShader = compile vs_3_0 FlameVertex();
        PixelShader = compile ps_3_0 BlastPass();
    }
}
