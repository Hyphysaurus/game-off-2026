// D-0576, the toy box's pictures (UI/PixelStage): a model drawn four times too fine on a magenta ground becomes pixels.
// Pass 0: each 4 x 4 block is one pixel: the mean of what covers it, in a few shades; mostly ground = nothing there.
// Pass 1: a one-pixel ink line round it.
Shader "ShiftJam/PixelToy"
{
    Properties
    {
        _MainTex ("Picture", 2D) = "black" {}
        _Ink ("Outline", Color) = (0.039, 0.031, 0.071, 1)
        _Shades ("Shades a channel", Range(4, 64)) = 16
        _Share ("Share of a block that must be covered", Range(0, 1)) = 0.4
    }
    SubShader
    {
        Cull Off ZWrite Off ZTest Always

        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            sampler2D _MainTex; float4 _MainTex_TexelSize; float _Shades, _Share;

            float4 frag(v2f_img i) : SV_Target
            {
                float2 corner = floor(i.uv * _MainTex_TexelSize.zw * 0.25) * 4.0 + 0.5;
                float3 sum = 0; float covered = 0;
                for (int y = 0; y < 4; y++)
                    for (int x = 0; x < 4; x++)
                    {
                        float3 c = tex2Dlod(_MainTex, float4((corner + float2(x, y)) * _MainTex_TexelSize.xy, 0, 0)).rgb;
                        float3 off = abs(c - float3(1, 0, 1));
                        float there = max(off.r, max(off.g, off.b)) > 0.02 ? 1.0 : 0.0;
                        sum += c * there; covered += there;
                    }
                if (covered < 16.0 * _Share || covered < 1.0) return 0;
                float3 colour = sum / covered;
                #ifndef UNITY_COLORSPACE_GAMMA
                colour = LinearToGammaSpace(colour);
                #endif
                colour = floor(saturate(colour) * _Shades + 0.5) / _Shades;
                #ifndef UNITY_COLORSPACE_GAMMA
                colour = GammaToLinearSpace(colour);
                #endif
                return float4(colour, 1);
            }
            ENDCG
        }

        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex; float4 _MainTex_TexelSize; float4 _Ink;

            float4 frag(v2f_img i) : SV_Target
            {
                float4 c = tex2D(_MainTex, i.uv);
                if (c.a > 0.5) return c;
                float2 p = _MainTex_TexelSize.xy;
                float near = max(max(tex2D(_MainTex, i.uv + float2(p.x, 0)).a, tex2D(_MainTex, i.uv - float2(p.x, 0)).a),
                                 max(tex2D(_MainTex, i.uv + float2(0, p.y)).a, tex2D(_MainTex, i.uv - float2(0, p.y)).a));
                return near > 0.5 ? float4(_Ink.rgb, 1) : float4(0, 0, 0, 0);
            }
            ENDCG
        }
    }
}
