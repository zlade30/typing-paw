// A UI image with a shine sweeping across it and glitter twinkling on it, for the
// typed letters and the keyboard's keys. Built on UI/Default (stencil, clip rect, alpha
// clip), so it works under masks and with the image's own colour.
//
// Each image drives it through its second uv channel, written by the UiShine component:
// xy is where the pixel sits in the image's rect (0..1 across, 0..1 up), z is how far
// the shine has swept (0 to 1; outside that, no shine), w is how much glitter shows.
// One material serves every image, so they still batch. The canvas must pass TEXCOORD1
// (UiShine turns that on).
//
// The shine is a soft diagonal band of _ShineColor; the glitter is a sparse grid of
// little four-pointed stars, each twinkling on its own clock, painted in _GlitterColor.
// Both stay inside the picture's alpha.
Shader "PawType/UIShine"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)

        _ShineColor ("Shine Colour", Color) = (1,1,1,0.75)
        _ShineWidth ("Shine Width", Range(0.05,0.8)) = 0.28
        _ShineSlant ("Shine Slant", Range(-2,2)) = 0.6
        _GlitterColor ("Glitter Colour", Color) = (1,1,1,1)
        _GlitterGrid ("Glitter Cells (x, y)", Vector) = (3,3,0,0)
        _GlitterSpeed ("Glitter Speed", Float) = 2.2
        _GlitterSize ("Glitter Size", Range(0.05,0.9)) = 0.5

        _StencilComp ("Stencil Comparison", Float) = 8
        _Stencil ("Stencil ID", Float) = 0
        _StencilOp ("Stencil Operation", Float) = 0
        _StencilWriteMask ("Stencil Write Mask", Float) = 255
        _StencilReadMask ("Stencil Read Mask", Float) = 255
        _ColorMask ("Color Mask", Float) = 15
        [Toggle(UNITY_UI_ALPHACLIP)] _UseUIAlphaClip ("Use Alpha Clip", Float) = 0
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
        Blend SrcAlpha OneMinusSrcAlpha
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
            #pragma multi_compile_local _ UNITY_UI_ALPHACLIP

            struct appdata_t
            {
                float4 vertex   : POSITION;
                float4 color    : COLOR;
                float2 texcoord : TEXCOORD0;
                float4 shine    : TEXCOORD1;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct v2f
            {
                float4 vertex        : SV_POSITION;
                fixed4 color         : COLOR;
                float2 texcoord      : TEXCOORD0;
                float4 worldPosition : TEXCOORD1;
                float4 shine         : TEXCOORD2;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            sampler2D _MainTex;
            fixed4 _Color;
            fixed4 _TextureSampleAdd;
            float4 _ClipRect;
            float4 _MainTex_ST;

            fixed4 _ShineColor;
            float  _ShineWidth;
            float  _ShineSlant;
            fixed4 _GlitterColor;
            float4 _GlitterGrid;
            float  _GlitterSpeed;
            float  _GlitterSize;

            v2f vert(appdata_t v)
            {
                v2f OUT;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(OUT);
                OUT.worldPosition = v.vertex;
                OUT.vertex = UnityObjectToClipPos(OUT.worldPosition);
                OUT.texcoord = TRANSFORM_TEX(v.texcoord, _MainTex);
                OUT.color = v.color * _Color;
                OUT.shine = v.shine;
                return OUT;
            }

            float Hash(float2 p)
            {
                return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453);
            }

            fixed4 frag(v2f IN) : SV_Target
            {
                half4 color = (tex2D(_MainTex, IN.texcoord) + _TextureSampleAdd) * IN.color;

                float2 p = IN.shine.xy;
                float sweep = IN.shine.z;
                float glitter = IN.shine.w;

                // The shine: a soft diagonal band crossing from left to right.
                float along = p.x + (p.y - 0.5) * _ShineSlant;
                float centre = lerp(-_ShineWidth - 0.3, 1.3 + _ShineWidth, sweep);
                float band = saturate(1.0 - abs(along - centre) / _ShineWidth);
                band *= band * step(0.0001, sweep) * step(sweep, 0.9999);

                // The glitter: one star per cell, off-centre, twinkling on its own clock.
                float2 g = p * _GlitterGrid.xy;
                float2 cell = floor(g);
                float h = Hash(cell);
                float2 at = float2(Hash(cell + 17.3), Hash(cell + 41.9)) * 0.6 + 0.2;
                float2 d = (frac(g) - at) / _GlitterSize;
                float twinkle = saturate(sin(_Time.y * _GlitterSpeed * (0.6 + h) + h * 40.0) * 1.8 - 0.7);
                float star = saturate(1.0 - length(d) * 2.2)
                           + saturate(1.0 - abs(d.x) * 9.0) * saturate(1.0 - abs(d.y) * 1.1)
                           + saturate(1.0 - abs(d.y) * 9.0) * saturate(1.0 - abs(d.x) * 1.1);
                star = saturate(star) * twinkle * glitter * step(0.45, h + 0.3);

                // The shine adds light; the glitter is painted over in its own colour, so
                // it shows on a pale cap as well as a dark one.
                color.rgb += _ShineColor.rgb * band * _ShineColor.a;
                color.rgb = lerp(color.rgb, _GlitterColor.rgb, saturate(star * _GlitterColor.a));

                #ifdef UNITY_UI_CLIP_RECT
                color.a *= UnityGet2DClipping(IN.worldPosition.xy, _ClipRect);
                #endif

                #ifdef UNITY_UI_ALPHACLIP
                clip(color.a - 0.001);
                #endif

                return color;
            }
        ENDCG
        }
    }
}
