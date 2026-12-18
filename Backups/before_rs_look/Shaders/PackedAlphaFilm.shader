// A film with its own transparency, for the UI: the film's top half is its picture (premultiplied
// by its alpha) and its bottom half that alpha, white where it is solid (PackedFilm makes them so,
// an H.264 film having no alpha of its own). Drawn premultiplied, so its soft edges stay clean,
// and faded by the vertex colour's alpha (a CanvasGroup's fade). Loaded by PackedFilm.
Shader "BoomSmash/PackedAlphaFilm"
{
    Properties
    {
        [PerRendererData] _MainTex ("Film", 2D) = "black" {}
        _StencilComp ("Stencil Comparison", Float) = 8
        _Stencil ("Stencil ID", Float) = 0
        _StencilOp ("Stencil Operation", Float) = 0
        _StencilWriteMask ("Stencil Write Mask", Float) = 255
        _StencilReadMask ("Stencil Read Mask", Float) = 255
        _ColorMask ("Color Mask", Float) = 15
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "PreviewType"="Plane" "CanBeUsedForSprites"="True" }
        Stencil
        {
            Ref [_Stencil]
            Comp [_StencilComp]
            Pass [_StencilOp]
            ReadMask [_StencilReadMask]
            WriteMask [_StencilWriteMask]
        }
        Cull Off
        Lighting Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend One OneMinusSrcAlpha
        ColorMask [_ColorMask]

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct appdata { float4 vertex : POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; fixed4 color : COLOR; float2 uv : TEXCOORD0; };

            sampler2D _MainTex;

            v2f vert (appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.color = v.color;
                o.uv = v.uv;
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                // uv.y runs up the film: its top half (the picture) is 0.5-1, its bottom (the alpha) 0-0.5.
                float2 top = float2(i.uv.x, 0.5 + i.uv.y * 0.5);
                float2 bottom = float2(i.uv.x, i.uv.y * 0.5);
                fixed3 rgb = tex2D(_MainTex, top).rgb;
                fixed a = tex2D(_MainTex, bottom).r;
                // H.264 leaves a little grain in the black: none where it is fully clear.
                a = saturate((a - 0.03) / 0.94);
                // The green screen it was cut from bleeds into its soft edges: there, green is held
                // to the brighter of red and blue (yellow, white and skin keep theirs, a green fringe
                // goes); solid parts (the grass on the plate) are left as they are.
                fixed edge = 1 - smoothstep(0.55, 0.98, a);
                rgb.g = lerp(rgb.g, min(rgb.g, max(rgb.r, rgb.b)), edge);
                // Smoke rising past the top of the film (the cannon's shot) is cut there by the
                // frame: grey-white smoke fades out over the film's top tenth instead, as if it
                // dissolved in the sky. Coloured things (a crown, the Wizard's hat) stay solid.
                fixed sat = max(rgb.r, max(rgb.g, rgb.b)) - min(rgb.r, min(rgb.g, rgb.b));
                fixed smoky = 1 - smoothstep(0.12, 0.3, sat);
                fixed topFade = smoothstep(1.0, 0.89, i.uv.y);
                a *= lerp(1, topFade, smoky);
                rgb = min(rgb, a);
                fixed fade = i.color.a;
                return fixed4(rgb * i.color.rgb * fade, a * fade);
            }
            ENDCG
        }
    }
}
