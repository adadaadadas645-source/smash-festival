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
        _Sheen ("Painted light on a flat face", Float) = 0
        _Edge ("How dark its rounded edges are, where it meets its neighbours", Float) = 0
        _Round ("1 for a round piece", Float) = 0
        _Swell ("How much a flat face swells", Float) = 0.5
        _Relief ("How far its drawing is raised", Float) = 1.6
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
            half _MatCap, _RimPower, _ShadeStrength, _Gloss, _Sparkle, _Vivid, _Bright, _Sheen, _Edge, _Round, _Swell, _Relief;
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

            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float3 normalWS : TEXCOORD1; float3 positionWS : TEXCOORD2; float3 normalOS : TEXCOORD3; };

            Varyings Vert(Attributes v)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(v);
                o.positionWS = TransformObjectToWorld(v.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.normalOS = v.normalOS;
                o.uv = TRANSFORM_TEX(v.uv, _BaseMap);
                return o;
            }

            half Tone(float2 uv) { return dot(SAMPLE_TEXTURE2D_BIAS(_BaseMap, sampler_BaseMap, uv, 1.5).rgb, half3(0.3, 0.59, 0.11)); }

            half4 Frag(Varyings i) : SV_Target
            {
                half3 n = normalize(i.normalWS);
                // The face's own right and up, in the world.
                float3 px = ddx(i.positionWS), py = ddy(i.positionWS);
                float2 ux = ddx(i.uv), uy = ddy(i.uv);
                half3 right = normalize(px * uy.y - py * ux.y + 1e-6), up = normalize(py * ux.x - px * uy.x + 1e-6);
                half turn = sign(ux.x * uy.y - ux.y * uy.x);
                right *= turn; up *= turn;
                // Round a can they follow its curve, not its flat little facets.
                if (_Round > 0.5 && abs(normalize(i.normalOS).y) < 0.95)
                {
                    up = normalize(TransformObjectToWorldDir(float3(0, 1, 0)));
                    half3 along = normalize(cross(up, n));
                    right = dot(along, right) < 0 ? -along : along;
                }
                half3 view = normalize(GetWorldSpaceViewDir(i.positionWS));
                Light light = GetMainLight(TransformWorldToShadowCoord(i.positionWS + n * 0.06)) /* off the surface, or it streaks itself */;

                half3 pic = LinearToSRGB(SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).rgb) * LinearToSRGB(_BaseColor.rgb);
                half lum = dot(pic, half3(0.22, 0.707, 0.071));
                pic = saturate((lerp(lum.xxx, pic, _Vivid) - 0.5) * 1.18 + 0.5);
                half3 vn = mul((float3x3)UNITY_MATRIX_V, n);
                half cap = dot(LinearToSRGB(SAMPLE_TEXTURE2D(_MatCapTex, sampler_MatCapTex, vn.xy * 0.49 + 0.5).rgb), half3(0.22, 0.707, 0.071));
                pic *= lerp(1.0, cap * 2.0, saturate(_MatCap * 0.9));

                // A piece throws no shadow on the faces the player looks at: it cut their pictures in two with a hard dark
                // edge. Only what faces up keeps a faint one, so pieces still sit on one another.
                half cast = lerp(1.0, smoothstep(0.2, 0.8, light.shadowAttenuation), 0.4 * smoothstep(0.5, 0.9, n.y));
                // And a side turned from the sun is only a little deeper in colour, never black.
                half lit = lerp(0.5, 1.0, smoothstep(-0.4, 0.4, dot(n, light.direction))) * cast;
                half3 tint = lerp(half3(1, 1, 1), _Shade.rgb * 1.7, saturate((1 - lit) * _ShadeStrength * 1.25));
                half3 ambient = n.y > 0 ? lerp(_BSHorizon.rgb, _BSSky.rgb, n.y) : lerp(_BSHorizon.rgb, _BSGround.rgb, -n.y);
                half3 c = pic * (0.95 * lerp(0.18, 1.0, lit) * _BSSun.rgb + ambient) * tint;
                half spec = pow(saturate(dot(n, normalize(light.direction + view))), 8 + _Gloss * 120) * _Gloss;
                c += spec * lit * 0.95 * _BSSun.rgb;
                // A face seen straight on takes one even light and looks dead: it is lit from its top left corner down, as a painter would.
                half2 face = frac(i.uv);
                c *= 1 + _Sheen * (face.y * 0.75 + (1 - face.x) * 0.25 - 0.5);
                c += _Sheen * 0.22 * lit * smoothstep(1.28, 1.36, face.y + (1 - face.x) * 0.55) * (1 - smoothstep(0.93, 0.97, max(face.y, 1 - face.x)));
                // Its rounded edges fall into shade, most of all underneath, so each piece stands apart from the next.
                half3 own = abs(normalize(i.normalOS));
                half flat = max(own.y, lerp(max(own.x, own.z), length(own.xz), _Round));
                c *= 1 - _Edge * saturate((1 - flat) * 3.4) * (n.y > 0.1 ? 0.45 : 1);
                half away = 1 - saturate(dot(n, view));
                c *= 1 - _Round * 0.42 * away * away * (1 - own.y); // and a round one turns away into shade at its sides
                c *= _Bright;
                // It stands in space: the light comes from above on the left, its face swells a little and what is drawn on it
                // is raised, so one side of every edge catches the light and the other falls away.
                const half3 key = half3(-0.47, 0.73, -0.5);
                half2 mid = frac(i.uv) - 0.5;
                half3 swell = n + (1 - _Round) * _Swell * (right * mid.x + up * mid.y);
                half t0 = Tone(i.uv);
                swell -= _Relief * (right * (Tone(i.uv + float2(0.014, 0)) - t0) + up * (Tone(i.uv + float2(0, 0.014)) - t0));
                half body = dot(normalize(swell), key) - 0.5;
                c *= 1 + (body > 0 ? 0.55 : lerp(0.8, 0.5, _Round)) * body;
                c += 0.5 * pow(saturate(dot(normalize(swell), normalize(key + view))), 40) * _Gloss;
                c += _Rim.rgb * _Rim.a * pow(1 - saturate(dot(n, view)), _RimPower) * 0.55;
                c += LinearToSRGB(SAMPLE_TEXTURE2D(_SparkleTex, sampler_SparkleTex, i.uv * 3).rgb).r * _Sparkle * cap * cap;
                // The brightest parts bend towards white instead of burning out, so their colour and drawing stay.
                c = min(c, 0.78 + 0.22 * (1 - exp(-max(c - 0.78, 0) / 0.22)));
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
