// Lights up a power-up key's icon in its own shape: a blurred, coloured copy of the
// icon's silhouette, drawn just behind the icon so it spreads out round it as a halo.
// No ring or disc texture of its own -- the glow is the icon's outline, softened.
//
// Behind rather than over, and blended rather than added: the keys are white, and
// light added to white is still white, so an additive glow on them only washed the
// icon out.
//
// The Image is made bigger than the icon by _Pad on every side so the halo has room,
// and the lookup is pulled back in by the same amount so the silhouette lines up with
// the icon in front of it. Vertex alpha is the strength: 0 draws nothing.
Shader "PawType/IconGlow"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        // How far the Image reaches past the icon on each side, as a share of the icon.
        _Pad ("Padding", Range(0,0.5)) = 0.25
        // Blur reach, in icon widths.
        _Radius ("Halo Radius", Range(0,0.4)) = 0.16
        _Halo ("Halo Strength", Range(0,4)) = 2.2

        _StencilComp ("Stencil Comparison", Float) = 8
        _Stencil ("Stencil ID", Float) = 0
        _StencilOp ("Stencil Operation", Float) = 0
        _StencilWriteMask ("Stencil Write Mask", Float) = 255
        _StencilReadMask ("Stencil Read Mask", Float) = 255
        _ColorMask ("Color Mask", Float) = 15
    }

    SubShader
    {
        Tags
        {
            "Queue" = "Transparent"
            "IgnoreProjector" = "True"
            "RenderType" = "Transparent"
            "PreviewType" = "Plane"
            "CanUseSpriteAtlas" = "True"
        }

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
            Name "Default"
        CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 2.0

            #include "UnityCG.cginc"
            #include "UnityUI.cginc"

            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT

            struct appdata_t
            {
                float4 vertex   : POSITION;
                float4 color    : COLOR;
                float2 texcoord : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct v2f
            {
                float4 vertex        : SV_POSITION;
                fixed4 color         : COLOR;
                float2 texcoord      : TEXCOORD0;
                float4 worldPosition : TEXCOORD1;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            sampler2D _MainTex;
            fixed4 _Color;
            float4 _ClipRect;
            float _Pad;
            float _Radius;
            float _Halo;

            v2f vert(appdata_t v)
            {
                v2f OUT;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(OUT);
                OUT.worldPosition = v.vertex;
                OUT.vertex = UnityObjectToClipPos(OUT.worldPosition);
                OUT.texcoord = v.texcoord;
                OUT.color = v.color * _Color;
                return OUT;
            }

            // The icon's coverage at uv, nothing outside its own square.
            float Cover(float2 uv)
            {
                float inside = step(0.0, uv.x) * step(uv.x, 1.0) * step(0.0, uv.y) * step(uv.y, 1.0);
                return tex2D(_MainTex, saturate(uv)).a * inside;
            }

            fixed4 frag(v2f IN) : SV_Target
            {
                float2 uv = (IN.texcoord - 0.5) * (1.0 + 2.0 * _Pad) + 0.5;

                // Three rings of eight taps, offset from each other: a cheap blur of the
                // silhouette that fades smoothly out to _Radius.
                float sum = Cover(uv) * 2.0;
                [unroll]
                for (int i = 0; i < 8; i++)
                {
                    float ang = i * 0.7853982;
                    float2 d = float2(cos(ang), sin(ang)) * _Radius;
                    float2 e = float2(cos(ang + 0.39), sin(ang + 0.39)) * _Radius;
                    sum += Cover(uv + d * 0.33) + Cover(uv + e * 0.66) + Cover(uv + d);
                }
                float halo = saturate(sum / 26.0 * _Halo);

                float a = halo * IN.color.a;

                #ifdef UNITY_UI_CLIP_RECT
                a *= UnityGet2DClipping(IN.worldPosition.xy, _ClipRect);
                #endif

                return fixed4(IN.color.rgb * a, a);
            }
        ENDCG
        }
    }
}
