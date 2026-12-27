Shader "Pharaoh/Sign"
{
    Properties
    {
        [NoScaleOffset] _Signs ("Signs", 2D) = "black" {}
        [HDR] _Color ("Color", Color) = (2, 1.2, .4, 1)
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" }
        Pass
        {
            Blend SrcAlpha One
            ZWrite Off
            Offset -1, -1
            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            #include "TombFx.hlsl"
            TEXTURE2D(_Signs);
            SAMPLER(sampler_Signs);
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
                float shape = SAMPLE_TEXTURE2D(_Signs, sampler_Signs, input.uv).r;
                float pulse = .8 + .2 * sin(_Time.y * 1.6 + input.world.x);
                return half4(_Color.rgb * pulse, shape * _Color.a);
            }
            ENDHLSL
        }
    }
}
