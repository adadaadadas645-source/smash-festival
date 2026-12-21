// Jump Rush's race sea: the sea picture comes alive below its horizon (moving light webs, swell, sun glints), every float
// that lies on it gets a ring of foam and small waves round its foot, and where someone falls in the water rings spread out.
// Floats and splashes are given in the picture's own 0..1 coordinates; sizes in the picture's height.
Shader "BoomSmash/JumpTrackSea"
{
    Properties
    {
        [PerRendererData] _MainTex ("Picture", 2D) = "white" {}
        _WaterTex ("Light, slope x, slope z", 2D) = "black" {}
        _T ("Time", Float) = 0
        _Horizon ("Where the water starts (0 bottom, 1 top)", Float) = 0.755
        _Aspect ("Picture width / height", Float) = 0.46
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

            #define FLOATS 22
            #define SPLASHES 6

            struct appdata { float4 vertex : POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; fixed4 color : COLOR; float2 uv : TEXCOORD0; float4 local : TEXCOORD1; };

            sampler2D _MainTex, _WaterTex;
            float4 _ClipRect;
            float _T, _Horizon, _Aspect;
            float4 _Floats[FLOATS];     // x, y, half width (in picture heights), strength (0 = none)
            float4 _Splashes[SPLASHES];  // x, y, time it fell in, size (0 = none)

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
                // Long rollers coming in from the horizon toward the eye, with the old chop over them.
                return 0.45 * sin(p.y * 9.0 + p.x * 1.2 + t * 2.4)
                     + 0.25 * sin(p.x * 4.0 + p.y * 7.0 + t * 1.5)
                     + 0.18 * sin(p.x * -7.0 + p.y * 5.0 + t * 2.1 + 1.0)
                     + 0.12 * sin(p.x * 3.0 - p.y * 13.0 + t * 2.9);
            }

            // From a point on the water to another, in picture heights, the far side squeezed as the sea lies flat.
            float2 Apart(float2 uv, float2 at, float size)
            {
                float2 d = uv - at;
                d.x *= _Aspect;
                d.y *= 2.5;
                return d / max(size, 0.001);
            }

            fixed4 frag (v2f i) : SV_Target
            {
                fixed4 pic = tex2D(_MainTex, i.uv);
                float3 col = pic.rgb;
                float water = smoothstep(_Horizon + 0.004, _Horizon - 0.02, i.uv.y);
                if (water > 0.004)
                {
                    float depth = max(_Horizon - i.uv.y, 0.015);
                    float near = saturate(depth / max(_Horizon, 0.01));
                    float2 P = float2((i.uv.x - 0.5) * _Aspect / depth, 1.0 / depth) * 0.42;

                    float2 s1 = tex2D(_WaterTex, P * 0.55 + float2(0.036, 0.058) * _T).gb * 2.0 - 1.0;
                    float2 s2 = tex2D(_WaterTex, P.yx * 0.8 + float2(-0.050, 0.032) * _T).bg * 2.0 - 1.0;
                    float2 slope = s1 + s2;
                    float foam = 0.0;

                    // Foam and small waves round the foot of each float.
                    [unroll] for (int f = 0; f < FLOATS; f++)
                    {
                        float4 o = _Floats[f];
                        if (o.w > 0.0)
                        {
                        float2 d = Apart(i.uv, o.xy, o.z);
                        float r = length(d);
                        float2 dir = d / max(r, 0.001);
                        float out1 = smoothstep(0.82, 1.0, r) * saturate(1.0 - (r - 1.0) / 1.1);
                        float wave = sin(r * 16.0 - _T * 3.6 + f * 1.7) * out1 * out1;
                        slope += dir * wave * 1.4 * o.w;
                        float rim = smoothstep(0.78, 0.98, r) * smoothstep(1.3, 1.0, r);
                        float lace = 0.55 + 0.45 * sin(atan2(d.y, d.x) * 9.0 + _T * 1.8 + f) * sin(r * 22.0 - _T * 2.4);
                        foam += rim * lace * o.w;
                        }
                    }

                    // Where someone fell in: a white burst of foam, then rings running out and fading.
                    [unroll] for (int s = 0; s < SPLASHES; s++)
                    {
                        float4 o = _Splashes[s];
                        float age = _T - o.z;
                        if (o.w > 0.0 && age >= 0.0 && age <= 2.6)
                        {
                        float2 d = Apart(i.uv, o.xy, o.w);
                        float r = length(d);
                        float2 dir = d / max(r, 0.001);
                        float life = 1.0 - age / 2.6;
                        float R1 = 0.25 + age * 1.15, R2 = age * 0.7;
                        float e1 = (r - R1) / 0.11, e2 = (r - R2) / 0.09;
                        float ring1 = exp(-e1 * e1);
                        float ring2 = exp(-e2 * e2) * step(0.15, age);
                        slope += dir * (ring1 + ring2 * 0.7) * life * 2.2;
                        foam += (ring1 * 0.9 + ring2 * 0.6) * life * life;
                        foam += smoothstep(0.55 + age * 0.6, 0.0, r) * saturate(1.0 - age * 1.6) * 1.4;
                        }
                    }

                    float swell = Swell(P, _T);
                    float rollPhase = P.y * 9.0 + P.x * 1.2 + _T * 2.4;
                    slope += float2(0.0, cos(rollPhase)) * 0.9;
                    float2 q = P + slope * 0.035;
                    float a = tex2D(_WaterTex, q * 0.95 + float2(0.050, 0.040) * _T).r;
                    float b = tex2D(_WaterTex, float2(q.x * 0.8 + q.y * 0.6, q.y * 0.8 - q.x * 0.6) * 0.85 + float2(-0.056, 0.046) * _T).r;
                    float web = min(a, b) * 1.55 + (a + b) * 0.22;

                    float2 uv = i.uv + float2(slope.x, slope.y * 0.5) * 0.010 * near;
                    uv.y = min(uv.y, _Horizon - 0.004);
                    float3 w = tex2D(_MainTex, uv).rgb;
                    float shade = 0.5 + 0.5 * swell;
                    w *= lerp(0.84, 1.16, shade) + slope.y * 0.10;
                    w += smoothstep(0.75, 1.0, sin(rollPhase)) * 0.10 * near; // a lighter crest on each roller
                    w += web * lerp(0.55, 1.05, shade) * float3(0.30, 0.62, 0.60) * lerp(0.55, 1.0, near);
                    float glint = smoothstep(0.62, 1.15, web + slope.x * 0.3 + shade * 0.35) * lerp(1.0, 0.35, near);
                    w += glint * float3(0.85, 0.96, 1.0) * 0.8;
                    w = lerp(w, float3(0.97, 1.0, 1.0), saturate(foam) * 0.85);
                    col = lerp(col, w, water);
                }
                fixed alpha = pic.a * i.color.a;
                #ifdef UNITY_UI_CLIP_RECT
                alpha *= UnityGet2DClipping(i.local.xy, _ClipRect);
                #endif
                return fixed4(col * i.color.rgb, alpha);
            }
            ENDCG
        }
    }
}
