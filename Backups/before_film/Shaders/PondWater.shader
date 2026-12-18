// The Duck Race's pond: its picture, with the water of it alive. Light bent by the waves plays on the
// water in the picture's own perspective, a swell runs through it, rings spread from the ducks, and the
// two lane ropes float on it between them. Outside the water (_MaskTex) the picture is left as it is.
Shader "BoomSmash/PondWater"
{
    Properties
    {
        [PerRendererData] _MainTex ("Picture", 2D) = "white" {}
        _MaskTex ("Water mask", 2D) = "black" {}
        _WaterTex ("Light, slope x, slope z", 2D) = "black" {}
        _T ("Time", Float) = 0
        _Lane ("Rope offset per depth", Float) = 0.25
        _Duck0 ("Duck", Vector) = (0,0,0,0)
        _Duck1 ("Duck", Vector) = (0,0,0,0)
        _Duck2 ("Duck", Vector) = (0,0,0,0)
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
            float4 _ClipRect, _Duck0, _Duck1, _Duck2;
            float _T, _Lane;

            v2f vert (appdata v)
            {
                v2f o;
                o.local = v.vertex;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.color = v.color;
                o.uv = v.uv;
                return o;
            }

            // The swell at a point of the water (BSUICup.Swell is the same, for the ducks).
            float Swell(float2 p, float t)
            {
                return 0.5 * sin(p.x * 4.0 + p.y * 7.0 + t * 1.5)
                     + 0.3 * sin(p.x * -7.0 + p.y * 5.0 + t * 2.1 + 1.0)
                     + 0.2 * sin(p.x * 3.0 - p.y * 13.0 + t * 2.9);
            }

            // Rings spreading from a duck (xy its water line in picture pixels, z its width there).
            float2 Rings(float2 px, float4 duck)
            {
                float2 d = (px - duck.xy) / max(duck.z, 1.0);
                d.y *= 2.6;
                float r = length(d);
                float fade = smoothstep(0.42, 0.6, r) * saturate(1.0 - (r - 0.5) / 0.85);
                float w = sin(r * 21.0 - _T * 4.6) * fade * fade;
                return w * d / max(r, 0.001);
            }

            fixed4 frag (v2f i) : SV_Target
            {
                fixed4 pic = tex2D(_MainTex, i.uv);
                float water = tex2D(_MaskTex, i.uv).r;
                float3 col = pic.rgb;
                if (water > 0.004)
                {
                    float2 px = float2(i.uv.x * 1312.0, (1.0 - i.uv.y) * 1199.0);
                    float D = max(px.y - 275.0, 60.0);       // the picture's horizon is at 275
                    float near = D / 924.0;
                    float2 P = float2((px.x - 656.0) / D, 900.0 / D);

                    float2 s1 = tex2D(_WaterTex, P * 0.55 + float2(0.021, 0.034) * _T).gb * 2.0 - 1.0;
                    float2 s2 = tex2D(_WaterTex, P.yx * 0.8 + float2(-0.030, 0.019) * _T).bg * 2.0 - 1.0;
                    float2 rings = Rings(px, _Duck0) + Rings(px, _Duck1) + Rings(px, _Duck2);
                    float2 slope = s1 + s2 + rings * 1.6;
                    float swell = Swell(P, _T);

                    // Two light webs sliding over one another: where both are lit the light gathers,
                    // so the lines join, break and wander as they do on a pool's floor.
                    float2 q = P + slope * 0.035;
                    float a = tex2D(_WaterTex, q * 0.95 + float2(0.030, 0.022) * _T).r;
                    float b = tex2D(_WaterTex, float2(q.x * 0.8 + q.y * 0.6, q.y * 0.8 - q.x * 0.6) * 0.85 + float2(-0.034, 0.027) * _T).r;
                    float web = min(a, b) * 1.5 + (a + b) * 0.20;

                    float2 uv = i.uv + float2(slope.x, slope.y * 0.5) * 0.010 * near;
                    float3 w = lerp(pic.rgb, tex2D(_MainTex, uv).rgb, tex2D(_MaskTex, uv).r);
                    float shade = 0.5 + 0.5 * swell;
                    w *= lerp(0.80, 1.16, shade) + slope.y * 0.16;
                    w += web * lerp(0.75, 1.25, shade) * float3(0.30, 0.62, 0.55);
                    // The evening sun catches the crests, more of them far away, in a path per lane.
                    float lane = 0.5 + 0.5 * cos(P.x / max(_Lane, 0.05) * 3.14159);
                    float glint = smoothstep(0.55, 1.15, web + slope.x * 0.35 + shade * 0.35) * (0.25 + 0.75 * lane) * lerp(1.0, 0.35, near);
                    w += glint * float3(0.95, 0.66, 0.22);
                    w += saturate(rings.y + rings.x * 0.4) * float3(0.30, 0.42, 0.40);

                    // The lane ropes: a string of round floats, rising and falling along the swell.
                    for (int k = 0; k < 2; k++)
                    {
                        float side = k == 0 ? -1.0 : 1.0;
                        float2 R = float2(side * _Lane, P.y);
                        float lift = Swell(R, _T);
                        float sway = (0.5 * sin(P.y * 5.0 + _T * 1.1 + k * 2.0) + 0.5 * lift) * 0.010;
                        float x = (P.x - side * _Lane - sway) / 0.030;   // -1..1 across the rope
                        float along = P.y * 10.0 + lift * 0.10;
                        float cell = frac(along) * 2.0 - 1.0;
                        float plump = sqrt(saturate(1.0 - pow(abs(cell), 4.0))) * 0.34 + 0.66;
                        float u = x / plump;

                        // Its shadow in the water, broken by the waves, and the water's line of light along it.
                        float sh = x - 0.75 + slope.x * 0.5;
                        w *= 1.0 - 0.42 * exp(-sh * sh * 0.75);
                        float rim = abs(abs(x + slope.x * 0.25) - 1.22);
                        w += exp(-rim * rim * 40.0) * (0.10 + 0.38 * shade) * float3(0.40, 0.55, 0.52);

                        float aa = max(fwidth(u), 0.001);
                        float body = saturate((1.0 - abs(u)) / aa + 0.5);
                        float blue = step(1.0, fmod(floor(along), 2.0));
                        float3 paint = lerp(float3(0.90, 0.80, 0.68), float3(0.012, 0.085, 0.66), blue);
                        float nz = sqrt(saturate(1.0 - u * u));
                        float lit = 0.22 + 0.90 * saturate(dot(float2(u, nz), float2(-0.42, 0.91)));
                        paint *= lit * lerp(0.42, 1.0, saturate((1.0 - abs(cell)) * 3.5));
                        paint += smoothstep(0.80, 1.0, 1.0 - abs(u + 0.38)) * (1.0 - cell * cell) * 0.55;
                        // Wet below: the pond's colour climbs its sides and flickers there.
                        paint = lerp(paint, w, smoothstep(0.74, 1.0, abs(u) + slope.x * 0.10) * 0.55);
                        paint *= 0.94 + 0.12 * shade;
                        w = lerp(w, paint, body);
                    }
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
