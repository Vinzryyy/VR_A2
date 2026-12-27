Shader "Pharaoh/Sky"
{
    Properties
    {
        [HDR] _Color ("Color", Color) = (5, 4.6, 4, 1)
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" }
        Pass
        {
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            #include "TombFx.hlsl"
            CBUFFER_START(UnityPerMaterial)
            float4 _Color;
            CBUFFER_END

            float4 Vertex(Input input) : SV_POSITION { return TransformObjectToHClip(input.position.xyz); }
            half4 Fragment() : SV_Target { return half4(_Color.rgb, 1); }
            ENDHLSL
        }
    }
}
