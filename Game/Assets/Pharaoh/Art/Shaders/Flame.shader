Shader "Pharaoh/Flame"
{
    Properties
    {
        [HDR] _Core ("Core", Color) = (6, 3.6, 1.2, 1)
        [HDR] _Edge ("Edge", Color) = (3, .5, .06, 1)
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
            #pragma multi_compile_instancing
            #include "TombFx.hlsl"
            CBUFFER_START(UnityPerMaterial)
            float4 _Core, _Edge;
            CBUFFER_END

            Between Vertex(Input input) { return Billboard(input, true); }

            half4 Fragment(Between input) : SV_Target
            {
                float t = _Time.y + input.seed;
                float2 uv = input.uv;
                float bend = (Fbm(float2(input.seed, uv.y * 1.6 - t * 1.5)) - .5) * uv.y * .9;
                float x = (uv.x - .5 + bend) * 2;
                float lick = Fbm(float2(x * 2.4 + input.seed, uv.y * 2.6 - t * 2.3));
                float width = .62 * sqrt(saturate(uv.y * 7)) * pow(saturate(1 - uv.y), .75);
                float body = 1 - abs(x) / max(width, .001);
                float flame = saturate(body * 1.5 + (lick - .55) * 1.9 * saturate(uv.y * 2.2));
                flame *= smoothstep(1, .72, uv.y) * smoothstep(0, .05, uv.y);
                float core = smoothstep(.45, 1, flame) * (1 - uv.y * .8);
                return half4(lerp(_Edge.rgb, _Core.rgb, core) * smoothstep(.02, .55, flame), 1);
            }
            ENDHLSL
        }
    }
}
