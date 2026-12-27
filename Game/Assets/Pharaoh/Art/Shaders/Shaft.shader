Shader "Pharaoh/Shaft"
{
    Properties
    {
        [HDR] _Color ("Color", Color) = (.6, .55, .45, 1)
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" }
        Pass
        {
            Blend One One
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            #include "TombFx.hlsl"
            CBUFFER_START(UnityPerMaterial)
            float4 _Color;
            CBUFFER_END

            struct Corner { float4 position : POSITION; float3 normal : NORMAL; float2 uv : TEXCOORD0; };
            struct Ray { float4 position : SV_POSITION; float2 uv : TEXCOORD0; float3 world : TEXCOORD1; float3 normal : TEXCOORD2; };

            Ray Vertex(Corner input)
            {
                Ray output;
                output.world = TransformObjectToWorld(input.position.xyz);
                output.position = TransformWorldToHClip(output.world);
                output.normal = TransformObjectToWorldNormal(input.normal);
                output.uv = input.uv;
                return output;
            }

            half4 Fragment(Ray input) : SV_Target
            {
                float3 look = GetCameraPositionWS() - input.world;
                // Flat view only: looking up along the shaft must not make its sides vanish.
                float facing = abs(dot(normalize(input.normal.xz), normalize(look.xz + 1e-4)));
                float streaks = .55 + .9 * Fbm(float2(input.uv.x * 26, input.uv.y * .8 - _Time.y * .02));
                float height = smoothstep(0, .30, input.uv.y) * .75 + .25 * smoothstep(0, .05, input.uv.y);
                float near = smoothstep(.3, 3, length(look));
                return half4(_Color.rgb * pow(facing, 2.2) * streaks * height * near * .42, 1);
            }
            ENDHLSL
        }
    }
}
