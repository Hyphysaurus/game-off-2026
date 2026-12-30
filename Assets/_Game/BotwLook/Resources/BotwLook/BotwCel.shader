// URP port of "BotW Inspired Cel Shader" by atsaturn (MIT)
// https://godotshaders.com/shader/botw-inspired-cel-shader/
Shader "BotwLook/Cel"
{
    Properties
    {
        _BaseMap ("Texture", 2D) = "white" {}
        _BaseColor ("Color", Color) = (1,1,1,1)
        _ShadowColor ("Shadow color", Color) = (0.55,0.52,0.75,1)
        _BandPosition ("Band position", Range(-1,1)) = 0
        _BandSoftness ("Band softness", Range(0.001,0.5)) = 0.02
        _Ambient ("Ambient fill", Range(0,2)) = 0.5
        _EmissionMap ("Glow map", 2D) = "white" {}
        [HDR] _Glow ("Own glow", Color) = (0,0,0,1)
        _Cutoff ("Cutout", Range(0,1)) = 0.5
        _SoftFrom ("Bright end: softens from", Range(0.2,4)) = 0.8
        _SoftRoom ("Bright end: goes this far past it", Range(0.05,4)) = 0.6
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }
        Pass
        {
            Name "Forward"
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            TEXTURE2D(_EmissionMap); SAMPLER(sampler_EmissionMap);
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST, _BaseColor, _ShadowColor, _Glow;
                float _BandPosition, _BandSoftness, _Ambient, _Cutoff, _SoftFrom, _SoftRoom;
            CBUFFER_END

            struct A { float4 pos : POSITION; float3 n : NORMAL; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 cs : SV_POSITION; float2 uv : TEXCOORD0; float3 ws : TEXCOORD1; float3 n : TEXCOORD2; float fog : TEXCOORD3; UNITY_VERTEX_OUTPUT_STEREO };

            V vert (A i)
            {
                V o; UNITY_SETUP_INSTANCE_ID(i); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                VertexPositionInputs p = GetVertexPositionInputs(i.pos.xyz);
                o.cs = p.positionCS; o.ws = p.positionWS;
                o.n = TransformObjectToWorldNormal(i.n);
                o.uv = TRANSFORM_TEX(i.uv, _BaseMap);
                o.fog = ComputeFogFactor(p.positionCS.z);
                return o;
            }

            float Band (float3 n, float3 l) { return smoothstep(-_BandSoftness, _BandSoftness, dot(n, l) - _BandPosition); }

            half4 frag (V i) : SV_Target
            {
                half4 tex = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv) * _BaseColor;
                clip(tex.a - _Cutoff);
                float3 n = normalize(i.n);

                Light sun = GetMainLight(TransformWorldToShadowCoord(i.ws));
                float cast = smoothstep(0.4, 0.6, sun.shadowAttenuation);
                float lit = Band(n, sun.direction) * cast;
                // the fill only reaches the shaded step, or white clothes burn out in the sun
                float3 light = lerp(_ShadowColor.rgb * sun.color + SampleSH(n) * _Ambient, sun.color, lit);

                #if defined(_ADDITIONAL_LIGHTS)
                InputData inputData = (InputData)0;
                inputData.positionWS = i.ws;
                inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.cs);
                uint count = GetAdditionalLightsCount();
                #if USE_CLUSTER_LIGHT_LOOP
                [loop] for (uint li = 0; li < min(URP_FP_DIRECTIONAL_LIGHTS_COUNT, MAX_VISIBLE_LIGHTS); li++)
                {
                    Light d = GetAdditionalLight(li, i.ws);
                    light += d.color * d.distanceAttenuation * d.shadowAttenuation * Band(n, d.direction);
                }
                #endif
                LIGHT_LOOP_BEGIN(count)
                    Light lamp = GetAdditionalLight(lightIndex, i.ws);
                    // a lamp has two steps too, and wraps a little so the far side is not black
                    float side = lerp(0.35, 1.0, Band(n, lamp.direction));
                    light += lamp.color * lamp.distanceAttenuation * lamp.shadowAttenuation * side;
                LIGHT_LOOP_END
                #endif

                // the bright end rolls off and keeps its colour: sun on a yellow shirt is three times white here. What is darker than Soft From stays as it was.
                float3 body = tex.rgb * light;
                float most = max(body.r, max(body.g, body.b)), past = max(0.0, most - _SoftFrom);
                body *= (min(most, _SoftFrom) + _SoftRoom * (1.0 - exp(-past / _SoftRoom))) / max(most, 0.0001);

                float3 color = body + SAMPLE_TEXTURE2D(_EmissionMap, sampler_EmissionMap, i.uv).rgb * _Glow.rgb;
                color = MixFog(color, i.fog);
                return half4(color, 1);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/SHADOWCASTER"
        UsePass "Universal Render Pipeline/Lit/DEPTHONLY"
        UsePass "Universal Render Pipeline/Lit/DEPTHNORMALS"
    }
}
