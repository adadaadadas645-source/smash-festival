// Jump Rush's sunny tropical sea: live animated ripples, caustic light webs, sun glints,
// and concentric water rings spreading from the floating prize island. Outside _MaskTex the sky stays untouched.
Shader "BoomSmash/JumpSeaWater"
{
    Properties
    {
        [PerRendererData] _MainTex ("Picture", 2D) = "white" {}
        _MaskTex ("Water mask", 2D) = "black" {}
        _WaterTex ("Light, slope x, slope z", 2D) = "black" {}
        _T ("Time", Float) = 0
        _Island ("Floating Island (px, py, width, 0)", Vector) = (543, 820, 480, 0)
        _StencilComp ("Stencil Comparison", Float) = 8
        _Stencil ("Stencil ID", Float) = 0
        _StencilOp ("Stencil Operation", Float) = 0
        _StencilWriteMask ("Stencil Write Mask", Float) = 255
        _StencilReadMask ("Stencil Read Mask", Float) = 255
        _ColorMask ("Color Mask", Float) = 15
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "PreviewType"="Plane" "CanUseSpriteAtlas"="False" }
        Stencil { Ref [_Stencil] Comp [_StencilComp] Pass [_StencilOp] ReadMask [_StencilReadMask] WriteMask [_StencilWriteMask] }
        Cull Off
        Lighting Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha
        ColorMask [_ColorMask]

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
            #include "UnityCG.cginc"
            #include "UnityUI.cginc"

            struct appdata { float4 vertex : POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; fixed4 color : COLOR; float2 uv : TEXCOORD0; float4 local : TEXCOORD1; };

            sampler2D _MainTex, _MaskTex, _WaterTex;
            float4 _ClipRect, _Island;
            float _T;

            v2f vert (appdata v)
            {
                v2f o;
                o.local = v.vertex;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.color = v.color;
                o.uv = v.uv;
                return o;
            }

            float Swell(float2 p, float t)
            {
                return 0.5 * sin(p.x * 4.0 + p.y * 7.0 + t * 1.5)
                     + 0.3 * sin(p.x * -7.0 + p.y * 5.0 + t * 2.1 + 1.0)
                     + 0.2 * sin(p.x * 3.0 - p.y * 13.0 + t * 2.9);
            }

            float2 Rings(float2 px, float4 obj)
            {
                float2 d = (px - obj.xy) / max(obj.z, 1.0);
                d.y *= 2.8;
                float r = length(d);
                float fade = smoothstep(0.38, 0.56, r) * saturate(1.0 - (r - 0.48) / 0.85);
                float w = sin(r * 20.0 - _T * 4.4) * fade * fade;
                return w * d / max(r, 0.001);
            }

            fixed4 frag (v2f i) : SV_Target
            {
                fixed4 pic = tex2D(_MainTex, i.uv);
                float water = tex2D(_MaskTex, i.uv).r;
                float3 col = pic.rgb;
                if (water > 0.004)
                {
                    float2 px = float2(i.uv.x * 1086.0, (1.0 - i.uv.y) * 1448.0);
                    float D = max(px.y - 460.0, 64.0);
                    float near = saturate(D / 988.0);
                    float2 P = float2((px.x - 543.0) / D, 920.0 / D);

                    float2 s1 = tex2D(_WaterTex, P * 0.55 + float2(0.021, 0.034) * _T).gb * 2.0 - 1.0;
                    float2 s2 = tex2D(_WaterTex, P.yx * 0.8 + float2(-0.030, 0.019) * _T).bg * 2.0 - 1.0;
                    float2 rings = Rings(px, _Island);
                    float2 slope = s1 + s2 + rings * 1.65;
                    float swell = Swell(P, _T);

                    float2 q = P + slope * 0.035;
                    float a = tex2D(_WaterTex, q * 0.95 + float2(0.030, 0.022) * _T).r;
                    float b = tex2D(_WaterTex, float2(q.x * 0.8 + q.y * 0.6, q.y * 0.8 - q.x * 0.6) * 0.85 + float2(-0.034, 0.027) * _T).r;
                    float web = min(a, b) * 1.55 + (a + b) * 0.22;

                    float2 uv = i.uv + float2(slope.x, slope.y * 0.5) * 0.009 * near;
                    float3 w = lerp(pic.rgb, tex2D(_MainTex, uv).rgb, tex2D(_MaskTex, uv).r);
                    float shade = 0.5 + 0.5 * swell;
                    w *= lerp(0.84, 1.15, shade) + slope.y * 0.14;
                    w += web * lerp(0.75, 1.25, shade) * float3(0.32, 0.68, 0.64);
                    // Bright daytime tropical sun glints across wave crests
                    float glint = smoothstep(0.58, 1.15, web + slope.x * 0.32 + shade * 0.35) * lerp(0.85, 0.32, near);
                    w += glint * float3(0.85, 0.96, 1.0);
                    // Sparkling foam ripples spreading from the floating prize island
                    w += saturate(rings.y + rings.x * 0.4) * float3(0.42, 0.58, 0.58);
                    col = lerp(col, w, water);
                }
                fixed alpha = i.color.a;
                #ifdef UNITY_UI_CLIP_RECT
                alpha *= UnityGet2DClipping(i.local.xy, _ClipRect);
                #endif
                return fixed4(col * i.color.rgb, alpha);
            }
            ENDCG
        }
    }
}
