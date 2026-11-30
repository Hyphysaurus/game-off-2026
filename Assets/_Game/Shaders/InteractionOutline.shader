Shader "ShiftJam/InteractionOutline"
{
    Properties
    {
        _OutlineColor ("Outline colour", Color) = (1, 0.78, 0.18, 1)
        _OutlinePixels ("Outline width in pixels", Range(0, 12)) = 4.5
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent+1" }
        Pass
        {
            Name "InteractionOutline"
            Tags { "LightMode" = "SRPDefaultUnlit" }
            Cull Front
            ZWrite Off
            ZTest LEqual
            Blend SrcAlpha OneMinusSrcAlpha

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
            half4 _OutlineColor;
            float _OutlinePixels;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
            };

            struct Varyings { float4 positionCS : SV_POSITION; };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
                float3 normalWS = TransformObjectToWorldNormal(input.normalOS);
                float4 clip = TransformWorldToHClip(positionWS);
                float3 normalVS = TransformWorldToViewDir(normalWS);
                float2 direction = mul((float2x2)UNITY_MATRIX_P, normalVS.xy);
                // Normalize in pixel space before going back to clip space: the edge stays equally thick in both
                // directions and at either player size. Original depth is kept, so furniture still occludes it.
                float2 pixelDirection = direction * _ScaledScreenParams.xy;
                pixelDirection *= rsqrt(max(dot(pixelDirection, pixelDirection), 0.000001));
                clip.xy += pixelDirection * (2.0 * _OutlinePixels / _ScaledScreenParams.xy) * clip.w;
                output.positionCS = clip;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target { return _OutlineColor; }
            ENDHLSL
        }
    }
    FallBack Off
}
