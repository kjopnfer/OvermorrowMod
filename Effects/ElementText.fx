sampler2D uImage0 : register(s0);

float2 uTexelSize;
float3 uFillLeft;
float3 uFillRight;
float3 uOutline;
float uOpacity;

static const float2 Directions[8] =
{
    float2(1, 0), float2(-1, 0), float2(0, 1), float2(0, -1),
    float2(0.707, 0.707), float2(-0.707, 0.707), float2(0.707, -0.707), float2(-0.707, -0.707)
};

float4 ElementText(float2 uv : TEXCOORD0, float4 sampleColor : COLOR0) : COLOR0
{
    float fill = tex2D(uImage0, uv).a;

    float outline = 0;
    [unroll] for (int i = 0; i < 8; i++)
        outline = max(outline, tex2D(uImage0, uv + Directions[i] * uTexelSize * 2).a);

    float2 shadowUV = uv - float2(1, 3) * uTexelSize;
    float shadow = (tex2D(uImage0, shadowUV).a + tex2D(uImage0, shadowUV + float2(2, 0) * uTexelSize).a + tex2D(uImage0, shadowUV - float2(2, 0) * uTexelSize).a) / 3;

    float3 fillColor = lerp(uFillLeft, uFillRight, smoothstep(0.15, 0.85, uv.x));

    float4 result = float4(0, 0, 0, 1) * shadow * 0.4;
    result = lerp(result, float4(uOutline, 1), outline);
    result = lerp(result, float4(fillColor, 1), fill);
    return result * uOpacity * sampleColor.a;
}

technique Technique1
{
    pass ElementTextPass
    {
        PixelShader = compile ps_2_0 ElementText();
    }
}
