// A sheet of paper eaten away by fire: the burn creeps in from the edges, leaves a
// charred rim and a live ember line at the boundary.
//
// Built on UI/Default rather than a URP Lit/ShaderGraph shader on purpose. Canvas
// geometry comes from CanvasRenderer, which binds the sprite to _MainTex and expects
// the UI stencil/clip plumbing below; a URP surface shader gets none of that. A CG
// pass with UnityUI.cginc is what UI/Default itself does and it compiles fine under
// URP — it simply opts out of SRP batching, which is irrelevant for 20 quads.
//
// _Burn is the whole control: 0 is a pristine sheet, 1 is fully consumed.
Shader "PawType/BurntPaper"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)

        _NoiseTex ("Burn Noise", 2D) = "white" {}
        _NoiseScale ("Noise Scale", Float) = 2.0
        _NoiseOffset ("Noise Offset", Vector) = (0,0,0,0)

        _Burn ("Burn", Range(0,1)) = 0.3
        _EdgeBias ("Edge Bias", Range(0,1)) = 0.45
        _CharWidth ("Char Width", Range(0.001,0.5)) = 0.17
        _EmberWidth ("Ember Width", Range(0.001,0.3)) = 0.045
        _CharColor ("Char Colour", Color) = (0.09,0.07,0.06,1)
        _EmberColor ("Ember Colour", Color) = (1.0,0.46,0.12,1)
        _EmberStrength ("Ember Strength", Range(0,4)) = 1.3
        _Flicker ("Flicker Speed", Float) = 9.0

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
            sampler2D _NoiseTex;
            fixed4 _Color;
            fixed4 _TextureSampleAdd;
            float4 _ClipRect;
            float4 _MainTex_ST;

            float  _NoiseScale;
            float4 _NoiseOffset;
            float  _Burn;
            float  _EdgeBias;
            float  _CharWidth;
            float  _EmberWidth;
            fixed4 _CharColor;
            fixed4 _EmberColor;
            float  _EmberStrength;
            float  _Flicker;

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
                half4 col = (tex2D(_MainTex, IN.texcoord) + _TextureSampleAdd) * IN.color;

                // Where the fire has reached. Noise alone chars the middle of the sheet as
                // readily as its rim, which is not how paper burns, so the distance to the
                // nearest edge is mixed in and the burn eats inward.
                // rim is 1 at the middle of the sheet and 0 at its border, so mixing it
                // in makes the border the first thing to go and the burn eats inward.
                float2 e = abs(IN.texcoord - 0.5) * 2.0;
                float rim = 1.0 - max(e.x, e.y);
                float n = tex2D(_NoiseTex, IN.texcoord * _NoiseScale + _NoiseOffset.xy).r;
                float f = n * (1.0 - _EdgeBias) + rim * _EdgeBias;

                // Mapped so 0 leaves the sheet untouched — not merely lightly charred —
                // and 1 consumes it completely.
                float b = lerp(-(_CharWidth + 0.05), 1.05, _Burn);
                float d = f - b;

                clip(d);

                // Char rim, then the paper's own colour further in.
                float charT = saturate(d / _CharWidth);
                col.rgb = lerp(_CharColor.rgb, col.rgb, smoothstep(0.0, 1.0, charT));

                // Live ember on the cut line. The flicker is driven off the noise so
                // neighbouring points pulse out of step instead of the whole rim blinking.
                float ember = 1.0 - saturate(d / _EmberWidth);
                ember *= 0.72 + 0.28 * sin(_Time.y * _Flicker + n * 37.0);
                col.rgb += _EmberColor.rgb * saturate(ember) * _EmberStrength;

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
