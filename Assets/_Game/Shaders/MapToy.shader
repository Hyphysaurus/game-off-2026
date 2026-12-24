// D-0394, the dollhouse map: the house's own meshes drawn as a toy model. No lights of the scene: a fixed soft light, so
// every room reads the same whatever its lamps are doing. Everything above Cut (a world height) is not drawn: the
// ceilings and the tops of the walls come off, and a cut piece (Cap = 1) shows its inside in one flat colour. A piece
// drawn whole (Cap = 0) has its back faces lit like its front ones: a sheet of paper has two sides.
// D-0403: front faces and back faces are two passes. The back faces (a cut wall's inside) are drawn pushed back in depth
// (Offset), so where one lies flush with another piece's front face (a window sill or frame set into a wall, at the cut)
// the front face always wins: before, the two tied in depth and showed as dark flickering stripes (z-fighting).
// D-0554: a cut wall's inside is drawn AT the cut, as a flat lid: the back face seen through the open top takes the depth of
// the cut's plane along the same ray. All lids lie in one plane in one colour, so walls, frames and blinds that stand inside
// one another no longer show through each other as speckles and teeth along the wall tops.
// URP draws both passes for Graphics.RenderMesh: UniversalForward and SRPDefaultUnlit are both in its opaque pass.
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
        HLSLINCLUDE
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

        /// The piece's colour under the fixed light, `normal` facing the camera; clipped above the cut and by alpha.
        half3 Shade(Varyings input, half3 normal)
        {
            clip(_MapCut - input.positionWS.y);
            half4 colour = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv) * _BaseColor;
            clip(colour.a - _MapAlphaCut);
            half lit = saturate(dot(normal, normalize(half3(0.35, 0.85, -0.4))));
            return colour.rgb * lerp(0.56, 1.06, lit);
        }

        half4 fragFront(Varyings input) : SV_Target
        {
            return half4(Shade(input, normalize(input.normalWS)) * _MapTint.rgb, 1);
        }

        half4 fragBack(Varyings input, out float depth : SV_Depth) : SV_Target
        {
            half3 shaded = Shade(input, -normalize(input.normalWS));
            // a sheet of paper: a hair behind its own front face, as the Offset did
            float own = input.positionCS.z, slope = fwidth(own) + 1e-7;
            #if UNITY_REVERSED_Z
            depth = own - slope;
            #else
            depth = own + slope;
            #endif
            float3 eye = GetCameraPositionWS(), ray = input.positionWS - eye;
            if (_MapCap > 0.5 && eye.y > _MapCut && ray.y < -1e-4)
            {
                float4 lid = TransformWorldToHClip(eye + ray * ((_MapCut + 0.8 - eye.y) / ray.y));   // a hair over the cut: sills and rims that end right at it stay under the lid
                depth = lid.z / lid.w;
            }
            return half4(lerp(shaded, _MapInside.rgb, _MapCap) * _MapTint.rgb, 1);
        }
        ENDHLSL

        Pass
        {
            Name "MapToy"
            Tags { "LightMode" = "UniversalForward" }
            Cull Back

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment fragFront
            ENDHLSL
        }

        Pass
        {
            Name "MapToyBack"
            Tags { "LightMode" = "SRPDefaultUnlit" }
            Cull Front

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment fragBack
            ENDHLSL
        }
    }
}
