// Royal Smash's look for the pieces (its SmashStylizedMatCap), for URP: one soft band between light and shade, the shade
// falling to a colour of its own, a studio reflection, a light rim. Worked out in gamma space, where its values were set.
Shader "BoomSmash/ItemToon"
{
    Properties
    {
        _BaseMap ("Picture", 2D) = "white" {}
        _BaseColor ("Colour", Color) = (1,1,1,1)
        _MatCapTex ("MatCap", 2D) = "gray" {}
        _MatCap ("MatCap strength", Float) = 0.3
        _Rim ("Rim (A: strength)", Vector) = (1,1,1,0.2)
        _RimPower ("Rim tightness", Float) = 3
        _Shade ("Shade colour", Vector) = (0.45,0.42,0.6,1)
        _ShadeStrength ("Shade strength", Float) = 0.5
        _Gloss ("Gloss", Float) = 0.4
        _SparkleTex ("Sparkle", 2D) = "black" {}
        _Sparkle ("Sparkle strength", Float) = 0
        _Vivid ("Saturation", Float) = 1.3
        _Bright ("Brightness", Float) = 0.88
        _FaceShadow ("How much of a shadow shows on an upright face", Float) = 0.45
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
        #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
        half4 _BSSun, _BSSky, _BSHorizon, _BSGround; // the level's light (BSGameplayArt.LightTheStage)
        TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
        TEXTURE2D(_MatCapTex); SAMPLER(sampler_MatCapTex);
        TEXTURE2D(_SparkleTex); SAMPLER(sampler_SparkleTex);
        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST;
            half4 _BaseColor;
            half4 _Rim;
            half4 _Shade;
            half _MatCap, _RimPower, _ShadeStrength, _Gloss, _Sparkle, _Vivid, _Bright, _FaceShadow;
        CBUFFER_END
        struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_instancing

            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float3 normalWS : TEXCOORD1; float3 positionWS : TEXCOORD2; };

            Varyings Vert(Attributes v)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(v);
                o.positionWS = TransformObjectToWorld(v.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.uv = TRANSFORM_TEX(v.uv, _BaseMap);
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                half3 n = normalize(i.normalWS);
                half3 view = normalize(GetWorldSpaceViewDir(i.positionWS));
                Light light = GetMainLight(TransformWorldToShadowCoord(i.positionWS + n * 0.05)) /* off the surface, or it streaks itself */;

                // The picture, sharp as it was painted, richer by a third.
                half3 pic = LinearToSRGB(SAMPLE_TEXTURE2D_BIAS(_BaseMap, sampler_BaseMap, i.uv, -0.5).rgb) * LinearToSRGB(_BaseColor.rgb);
                half lum = dot(pic, half3(0.22, 0.707, 0.071));
                pic = saturate((lerp(lum.xxx, pic, _Vivid) - 0.5) * 1.18 + 0.5);
                half3 vn = mul((float3x3)UNITY_MATRIX_V, n);
                half cap = dot(LinearToSRGB(SAMPLE_TEXTURE2D(_MatCapTex, sampler_MatCapTex, vn.xy * 0.49 + 0.5).rgb), half3(0.22, 0.707, 0.071));
                pic *= lerp(1.0, cap * 2.0, saturate(_MatCap * 0.9));

                // One clean band from light to shade; the sun's shadows fall through it, softer on what faces the player.
                half ramp = smoothstep(-0.075, 0.275, dot(n, light.direction));
                half cast = lerp(1.0, smoothstep(0.1, 0.9, light.shadowAttenuation), lerp(_FaceShadow, 1.0, smoothstep(0.4, 0.9, n.y)));
                half lit = ramp * cast;
                half3 tint = lerp(half3(1, 1, 1), _Shade.rgb * 1.7, saturate((1 - lit) * _ShadeStrength * 1.25));
                half3 ambient = n.y > 0 ? lerp(_BSHorizon.rgb, _BSSky.rgb, n.y) : lerp(_BSHorizon.rgb, _BSGround.rgb, -n.y);
                half3 sun = 0.95 * _BSSun.rgb;
                half3 c = pic * (sun * lerp(0.18, 1.0, lit) + ambient) * tint;
                c += sun * lit * lit * pow(saturate(dot(n, normalize(light.direction + view))), 8 + _Gloss * 120) * _Gloss;
                c *= _Bright;
                c += _Rim.rgb * _Rim.a * pow(1 - saturate(dot(n, view)), _RimPower) * 0.55;
                c += LinearToSRGB(SAMPLE_TEXTURE2D(_SparkleTex, sampler_SparkleTex, i.uv * 3).rgb).r * _Sparkle * cap * cap;
                return half4(SRGBToLinear(saturate(c)), 1);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode"="ShadowCaster" }
            ColorMask 0
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            float3 _LightDirection;
            float4 Vert(Attributes v) : SV_POSITION
            {
                float4 p = TransformWorldToHClip(ApplyShadowBias(TransformObjectToWorld(v.positionOS.xyz), TransformObjectToWorldNormal(v.normalOS), _LightDirection));
                #if UNITY_REVERSED_Z
                    p.z = min(p.z, UNITY_NEAR_CLIP_VALUE);
                #else
                    p.z = max(p.z, UNITY_NEAR_CLIP_VALUE);
                #endif
                return p;
            }
            half4 Frag() : SV_Target { return 0; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode"="DepthOnly" }
            ColorMask R
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            float4 Vert(Attributes v) : SV_POSITION { return TransformObjectToHClip(v.positionOS.xyz); }
            half4 Frag() : SV_Target { return 0; }
            ENDHLSL
        }
    }
}
