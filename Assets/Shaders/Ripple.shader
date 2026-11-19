// A water ripple through a UI image: rings travel out from its middle, bending the
// picture as they pass and lighting it with _RippleColor where they are, weaker the
// further they have gone. Used on a cleared power-up parchment and on the power-up key
// that takes its charge.
//
// _Ripple is the whole control: 0 and 1 are the image untouched, anything between is
// that far through the ripple. _Fade also fades the image out over the second half --
// the parchment, which is going; not the key, which stays.
//
// Rings are measured in the image's height, with _Aspect (width over height) keeping
// them round on a wide parchment. On a sliced image the uvs are piecewise, so the bend
// is a little stronger across the narrow ends than the middle, which a moving ripple
// hides. Straight alpha, like UI/Default, which this is built on.
Shader "PawType/Ripple"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)

        _Ripple ("Ripple", Range(0,1)) = 0
        _RippleColor ("Ripple Colour", Color) = (0.6,0.85,1,1)
        _Aspect ("Width / Height", Float) = 1
        // How far the picture is bent where a ring passes, in image heights.
        _Amp ("Bend", Range(0,0.1)) = 0.05
        _Freq ("Ring Frequency", Float) = 42
        _Width ("Ring Width", Range(0.02,0.4)) = 0.09
        _Rings ("Ring Count", Range(1,3)) = 3
        _Fade ("Fade Out", Range(0,1)) = 0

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
            fixed4 _TextureSampleAdd;
            float4 _ClipRect;
            float4 _MainTex_ST;

            float  _Ripple;
            fixed4 _RippleColor;
            float  _Aspect;
            float  _Amp;
            float  _Freq;
            float  _Width;
            float  _Rings;
            float  _Fade;

            v2f vert(appdata_t v)
            {
                v2f OUT;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(OUT);
                OUT.worldPosition = v.vertex;
                OUT.vertex = UnityObjectToClipPos(OUT.worldPosition);
                OUT.texcoord = TRANSFORM_TEX(v.texcoord, _MainTex);
                OUT.color = v.color * _Color;
                return OUT;
            }

            fixed4 frag(v2f IN) : SV_Target
            {
                float t = saturate(_Ripple);
                float on = step(0.0001, t) * step(t, 0.9999);

                // Round rings on any shape: across in image heights, centred.
                float2 p = (IN.texcoord - 0.5) * float2(_Aspect, 1.0);
                float r = length(p);
                float2 dir = r > 1e-4 ? p / r : float2(0.0, 0.0);
                // Far enough to clear the corners by the end.
                float reach = 0.5 * length(float2(_Aspect, 1.0)) * 1.25;

                float bend = 0.0, light = 0.0;
                [unroll]
                for (int i = 0; i < 3; i++)
                {
                    float use = step(i + 0.5, _Rings);
                    float front = (t * 1.35 - i * 0.2) * reach;
                    float d = r - front;
                    float env = exp(-(d * d) / (_Width * _Width)) * step(0.0, front) * use;
                    float wave = sin(d * _Freq);
                    bend += wave * env;
                    // Lit on the crests only, so each ring reads as a line on the water
                    // rather than a wash of colour.
                    light += env * smoothstep(0.35, 1.0, wave) * (1.0 - i * 0.25);
                }
                float fadeOut = 1.0 - t;
                bend *= _Amp * fadeOut * on;
                light *= fadeOut * on;

                float2 off = dir * bend / float2(_Aspect, 1.0);
                half4 col = (tex2D(_MainTex, IN.texcoord + off) + _TextureSampleAdd) * IN.color;
                col.rgb = lerp(col.rgb, _RippleColor.rgb, saturate(light * 0.9) * _RippleColor.a);
                col.a *= 1.0 - _Fade * smoothstep(0.45, 1.0, t) * on - _Fade * step(0.9999, t);

                #ifdef UNITY_UI_CLIP_RECT
                col.a *= UnityGet2DClipping(IN.worldPosition.xy, _ClipRect);
                #endif

                #ifdef UNITY_UI_ALPHACLIP
                clip(col.a - 0.001);
                #endif

                return col;
            }
        ENDCG
        }
    }
}
