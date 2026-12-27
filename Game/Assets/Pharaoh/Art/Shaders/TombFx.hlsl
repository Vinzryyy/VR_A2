#ifndef TOMB_FX_INCLUDED
#define TOMB_FX_INCLUDED
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

float Hash(float2 p) { p = frac(p * float2(123.34, 456.21)); p += dot(p, p + 45.32); return frac(p.x * p.y); }

float Noise(float2 p)
{
    float2 i = floor(p), f = frac(p);
    f = f * f * (3 - 2 * f);
    return lerp(lerp(Hash(i), Hash(i + float2(1, 0)), f.x), lerp(Hash(i + float2(0, 1)), Hash(i + 1), f.x), f.y);
}

float Fbm(float2 p) { return Noise(p) * .53 + Noise(p * 2.1 + 7.3) * .27 + Noise(p * 4.3 + 3.1) * .13 + Noise(p * 8.7) * .07; }

struct Input { float4 position : POSITION; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
struct Between { float4 position : SV_POSITION; float2 uv : TEXCOORD0; float3 world : TEXCOORD1; float seed : TEXCOORD2; };

// Turns a quad towards the camera. Upright keeps it standing, for flames.
Between Billboard(Input input, bool upright)
{
    UNITY_SETUP_INSTANCE_ID(input);
    Between output;
    float3 origin = TransformObjectToWorld(float3(0, 0, 0));
    float2 size = float2(length(TransformObjectToWorldDir(float3(1, 0, 0), false)), length(TransformObjectToWorldDir(float3(0, 1, 0), false)));
    float3 look = GetCameraPositionWS() - origin;
    if (upright) look.y = 0;
    look = normalize(look);
    float3 right = normalize(cross(look, float3(0, 1, 0)));
    float3 up = upright ? float3(0, 1, 0) : cross(right, look);
    output.world = origin + right * input.position.x * size.x + up * input.position.y * size.y;
    output.position = TransformWorldToHClip(output.world);
    output.uv = input.uv;
    output.seed = frac(dot(origin, float3(.37, .73, .19))) * 40;
    return output;
}
#endif
