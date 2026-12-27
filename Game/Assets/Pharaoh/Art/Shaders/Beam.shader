Shader "Pharaoh/Beam"
{
    Properties
    {
        [HDR] _Color ("Color", Color) = (3.4, 2.3, .9, 1)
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

            Between Vertex(Input input)
            {
                Between output;
                output.world = TransformObjectToWorld(input.position.xyz);
                output.position = TransformWorldToHClip(output.world);
                output.uv = input.uv;
                output.seed = 0;
                return output;
            }

            half4 Fragment(Between input) : SV_Target
            {
                float across = 1 - abs(input.uv.y * 2 - 1);
                float dust = .55 + .75 * Fbm(input.world.xz * 2.2 + _Time.y * .12);
                float light = pow(across, 6) * 1.2 + pow(across, 1.6) * .22 * dust;
                return half4(_Color.rgb * light, 1);
            }
            ENDHLSL
        }
    }
}
