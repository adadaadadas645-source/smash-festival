// The painted place behind the table, set back behind the pieces as Royal Smash's is: a touch out of focus, its ground
// a shade below the pieces, the corners falling off.
Shader "BoomSmash/Backdrop"
{
    Properties
    {
        [PerRendererData] _MainTex ("Picture", 2D) = "white" {}
        _Horizon ("Where the ground begins, from the bottom of the picture", Float) = 0.47
        _Ground ("Brightness of the ground", Float) = 0.88
        _Focus ("Out of focus, in shares of the width", Float) = 0.0016
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            float4 _MainTex_TexelSize;
            float _Horizon, _Focus, _Ground;
            struct A { float4 p : POSITION; float2 uv : TEXCOORD0; };
            struct V { float4 p : SV_POSITION; float2 uv : TEXCOORD0; float2 at : TEXCOORD1; };
            V Vert(A v)
            {
                V o;
                o.p = TransformObjectToHClip(v.p.xyz);
                o.uv = v.uv;
                o.at = o.p.xy / o.p.w;
                return o;
            }
            half3 Pic(float2 uv) { return SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv).rgb; }
            half4 Frag(V i) : SV_Target
            {
                half ground = smoothstep(_Horizon + 0.02, _Horizon - 0.10, i.uv.y);
                float2 r = float2(1, _MainTex_TexelSize.z * _MainTex_TexelSize.y) * _Focus * (1 - ground * 0.7);
                half3 c = Pic(i.uv) * 0.2
                    + (Pic(i.uv + float2(r.x, 0)) + Pic(i.uv - float2(r.x, 0)) + Pic(i.uv + float2(0, r.y)) + Pic(i.uv - float2(0, r.y))) * 0.12
                    + (Pic(i.uv + r) + Pic(i.uv - r) + Pic(i.uv + float2(r.x, -r.y)) + Pic(i.uv + float2(-r.x, r.y))) * 0.08;
                c = LinearToSRGB(c);
                half lum = dot(c, half3(0.22, 0.707, 0.071));
                c = lerp(lum.xxx, c, lerp(1.0, 0.94, ground));
                c *= lerp(1.0, _Ground, ground);
                half edge = saturate(length(i.at * float2(0.62, 0.56)) - 0.35);
                c *= 1 - edge * edge * 0.6;
                return half4(SRGBToLinear(saturate(c)), 1);
            }
            ENDHLSL
        }
    }
}
