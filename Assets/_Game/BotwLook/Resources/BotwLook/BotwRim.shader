// URP port of the rim pass of "BotW Inspired Cel Shader" by atsaturn (MIT)
// https://godotshaders.com/shader/botw-inspired-cel-shader/
Shader "BotwLook/Rim"
{
    Properties
    {
        _BaseMap ("Texture", 2D) = "white" {}
        _BaseColor ("Color", Color) = (1,1,1,1)
        _RimAmount ("Amount", Range(0,4)) = 1.2
        _RimWidth ("Width in pixels at 1080p", Range(0,10)) = 4
        _RimMeters ("Most width in meters", Range(0.001,0.1)) = 0.012
        _RimWhite ("White mix", Range(0,1)) = 0.25
        _DepthGap ("Depth gap", Range(0,1)) = 0.06
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "Queue"="Transparent-10" }
        Pass
        {
            Name "Rim"
            Tags { "LightMode"="UniversalForward" }
            Blend One One
            ZWrite Off
            ZTest LEqual
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"

            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST, _BaseColor;
                float _RimAmount, _RimWidth, _RimMeters, _RimWhite, _DepthGap;
            CBUFFER_END

            struct A { float4 pos : POSITION; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 cs : SV_POSITION; float2 uv : TEXCOORD0; float eye : TEXCOORD1; UNITY_VERTEX_OUTPUT_STEREO };

            V vert (A i)
            {
                V o; UNITY_SETUP_INSTANCE_ID(i); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                VertexPositionInputs p = GetVertexPositionInputs(i.pos.xyz);
                o.cs = p.positionCS; o.eye = -p.positionVS.z;
                o.uv = TRANSFORM_TEX(i.uv, _BaseMap);
                return o;
            }

            // one over the distance is a straight line across a flat face, on every graphics API
            float Near (float2 uv) { return 1.0 / LinearEyeDepth(SampleSceneDepth(uv), _ZBufferParams); }

            float Edge (float2 uv, float2 side, float depth)
            {
                float b = Near(uv - side), z = Near(uv + side);
                float expected = min(max(depth * 2.0 - b, 0.00001), depth);
                float value = smoothstep(_DepthGap * 0.3, _DepthGap, 1.0 / z - 1.0 / expected);
                // corners keep going down, edges drop only once
                float next = Near(uv + side * 2.0);
                return value * step((z - next) * 2.0, depth - z);
            }

            half4 frag (V i) : SV_Target
            {
                float2 uv = GetNormalizedScreenSpaceUV(i.cs);
                float pixel = 1.0 / _ScaledScreenParams.y;
                float farWidth = _RimMeters * abs(UNITY_MATRIX_P[1][1]) * 0.5 / i.eye;
                float width = min(_RimWidth / 1080.0, farWidth);
                float2 size = float2(_ScaledScreenParams.y / _ScaledScreenParams.x, 1.0) * max(width, pixel);
                float2 outside = 0;
                for (int k = 0; k < 8; k++)
                {
                    float2 side; sincos(k * TWO_PI / 8.0, side.y, side.x);
                    outside += side * Edge(uv, side * size, 1.0 / i.eye);
                }
                float rim = smoothstep(0.4, 1.1, length(outside)) * min(width / pixel, 1.0);
                clip(rim - 0.01);

                // screen direction of the edge, leaned toward the viewer, in world space
                float3 nv = normalize(float3(outside.x, outside.y * -_ProjectionParams.x, 0.0001));
                nv.z += 0.5;
                float3 n = normalize(mul((float3x3)UNITY_MATRIX_I_V, normalize(nv)));
                Light sun = GetMainLight();
                float facing = smoothstep(-0.3, 0.5, dot(n, sun.direction));
                half3 tex = (SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv) * _BaseColor).rgb;
                half3 base = lerp(tex, 1.0, _RimWhite);
                return half4(base * sun.color * facing * rim * _RimAmount / 3.14159, 1);
            }
            ENDHLSL
        }
    }
}
