// D-0394, the dollhouse map: the house's own meshes drawn as a toy model. No lights of the scene: a fixed soft light, so
// every room reads the same whatever its lamps are doing. Everything above Cut (a world height) is not drawn: the
// ceilings and the tops of the walls come off, and a cut piece (Cap = 1) shows its inside in one flat colour. A piece
// drawn whole (Cap = 0) has its back faces lit like its front ones: a sheet of paper has two sides.
Shader "ShiftJam/MapToy"
{
    Properties
    {
        _BaseMap ("Texture", 2D) = "white" {}
        _BaseColor ("Colour", Color) = (1, 1, 1, 1)
        _MapCut ("Cut (world height)", Float) = 100000
        _MapTint ("Tint", Color) = (1, 1, 1, 1)
        _MapInside ("Cut face colour", Color) = (0.17, 0.12, 0.22, 1)
        _MapAlphaCut ("Alpha cut-out (0 = none)", Range(0, 1)) = 0
        _MapCap ("Back faces in the cut face colour (0 or 1)", Range(0, 1)) = 1
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }
        Pass
        {
            Name "MapToy"
            Tags { "LightMode" = "UniversalForward" }
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _BaseColor;
                float _MapCut;
                half4 _MapTint;
                half4 _MapInside;
                half _MapAlphaCut;
                half _MapCap;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float3 normalWS : TEXCOORD1; float3 positionWS : TEXCOORD2; };

            Varyings vert(Attributes input)
            {
                Varyings output;
                float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.positionWS = positionWS;
                output.positionCS = TransformWorldToHClip(positionWS);
                output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                return output;
            }

            half4 frag(Varyings input, FRONT_FACE_TYPE face : FRONT_FACE_SEMANTIC) : SV_Target
            {
                clip(_MapCut - input.positionWS.y);
                half4 colour = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv) * _BaseColor;
                clip(colour.a - _MapAlphaCut);
                half3 normal = normalize(input.normalWS);
                normal = IS_FRONT_VFACE(face, normal, -normal);
                half lit = saturate(dot(normal, normalize(half3(0.35, 0.85, -0.4))));
                half3 shaded = colour.rgb * lerp(0.56, 1.06, lit);
                half3 back = lerp(shaded, _MapInside.rgb, _MapCap);
                return half4(IS_FRONT_VFACE(face, shaded, back) * _MapTint.rgb, 1);
            }
            ENDHLSL
        }
    }
}
