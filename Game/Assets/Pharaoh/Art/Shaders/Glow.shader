Shader "Pharaoh/Glow"
{
    Properties
    {
        [HDR] _Color ("Color", Color) = (1, .5, .2, 1)
        _Sharpness ("Sharpness", Range(1, 8)) = 2.2
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent+1" "RenderPipeline" = "UniversalPipeline" }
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
            float4 _Color;
            float _Sharpness;
            CBUFFER_END

            Between Vertex(Input input) { return Billboard(input, false); }

            half4 Fragment(Between input) : SV_Target
            {
                float r = saturate(1 - length(input.uv - .5) * 2);
                float haze = .75 + .25 * Fbm(input.world.xz * .8 + input.world.y - _Time.y * .15);
                return half4(_Color.rgb * pow(r, _Sharpness) * haze, 1);
            }
            ENDHLSL
        }
    }
}
