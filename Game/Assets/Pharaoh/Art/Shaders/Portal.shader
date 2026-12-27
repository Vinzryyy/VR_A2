Shader "Pharaoh/Portal"
{
    Properties
    {
        [HDR] _Inner ("Inner", Color) = (4, 6, 8, 1)
        [HDR] _Outer ("Outer", Color) = (.2, 1.1, 2.4, 1)
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" }
        Pass
        {
            Blend One OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            #include "TombFx.hlsl"
            CBUFFER_START(UnityPerMaterial)
            float4 _Inner, _Outer;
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
                float2 p = input.uv * 2 - 1;
                float r = length(p), a = atan2(p.y, p.x);
                float twist = a + 3.2 / (r + .35) + _Time.y * .8;
                float2 q = float2(cos(twist), sin(twist)) * r;
                float swirl = Fbm(q * 3.2 + _Time.y * .15);
                float arms = smoothstep(.35, .75, swirl);
                float edge = smoothstep(1, .90, r + (Fbm(float2(a * 2, _Time.y * .7)) - .5) * .10);
                float rim = smoothstep(.70, .92, r) * edge;
                float heart = pow(saturate(1 - r * 1.25), 2.2);
                float3 color = _Outer.rgb * (arms * .9 + .08) + _Inner.rgb * (heart * 1.1 + rim * .45 * arms);
                return half4(color * edge, edge * .92);
            }
            ENDHLSL
        }
    }
}
