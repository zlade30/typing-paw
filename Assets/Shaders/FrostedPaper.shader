// Ice creeping over a parchment. Unlike the burn, nothing is destroyed: the paper keeps
// its shape and its alpha, and the frost is a tint, a crystal vein pattern and a bright
// line along the advancing front.
//
// Built on UI/Default rather than a URP shader: canvas geometry comes from
// CanvasRenderer, which binds the sprite to _MainTex and expects the UI stencil and clip
// plumbing that a URP surface shader does not get.
//
// This runs on the word's own background image, which is 9-sliced, so UVs are piecewise
// across the quad rather than linear. The front still starts at the parchment's edges and
// works inward -- the corners are still 0 and 1 -- it simply advances at a different rate
// over the rolled ends than over the middle, which no one can see in a crystal pattern.
//
// _Freeze is the whole control: 0 is bare parchment, 1 is fully iced.
//
// _Silhouette is separate, for a coloured word turning into its power-up flame: it
// takes the parchment, frost and all, to one flat _SilColor across its own shape, the
// way something glows white before it changes into something else.
Shader "PawType/FrostedPaper"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)

        _NoiseTex ("Frost Noise", 2D) = "white" {}
        _NoiseScale ("Noise Scale", Float) = 2.4
        _NoiseOffset ("Noise Offset", Vector) = (0,0,0,0)

        _Freeze ("Freeze", Range(0,1)) = 0.0
        _EdgeBias ("Edge Bias", Range(0,1)) = 0.5
        _FrontSoft ("Front Softness", Range(0.01,0.6)) = 0.16

        _FrostColor ("Frost Colour", Color) = (0.80,0.91,1.0,1)
        _DeepColor ("Deep Ice Colour", Color) = (0.58,0.78,0.98,1)
        _FrostOpacity ("Frost Opacity", Range(0,1)) = 0.78

        _VeinScale ("Vein Scale", Float) = 7.0
        _VeinSharpness ("Vein Sharpness", Range(1,16)) = 7.0
        _VeinStrength ("Vein Strength", Range(0,1)) = 0.55

        _RimColor ("Front Colour", Color) = (0.95,0.99,1.0,1)
        _RimWidth ("Front Width", Range(0.002,0.04)) = 0.03
        _RimStrength ("Front Strength", Range(0,3)) = 1.1

        _SparkleScale ("Sparkle Scale", Float) = 22.0
        _SparkleThreshold ("Sparkle Threshold", Range(0.5,0.99)) = 0.87
        _SparkleStrength ("Sparkle Strength", Range(0,3)) = 1.3
        _SparkleSpeed ("Sparkle Speed", Float) = 5.0

        _Silhouette ("Silhouette", Range(0,1)) = 0
        _SilColor ("Silhouette Colour", Color) = (1,1,1,1)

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
            #pragma target 3.0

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
            float  _Freeze;
            float  _EdgeBias;
            float  _FrontSoft;
            fixed4 _FrostColor;
            fixed4 _DeepColor;
            float  _FrostOpacity;
            float  _VeinScale;
            float  _VeinSharpness;
            float  _VeinStrength;
            fixed4 _RimColor;
            float  _RimWidth;
            float  _RimStrength;
            float  _SparkleScale;
            float  _SparkleThreshold;
            float  _SparkleStrength;
            float  _SparkleSpeed;
            float  _Silhouette;
            fixed4 _SilColor;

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

                // Ice takes hold at the parchment's edges and works in, so the field is
                // lowest at the rim.
                float2 e = abs(IN.texcoord - 0.5) * 2.0;
                float rim = 1.0 - max(e.x, e.y);
                float n = tex2D(_NoiseTex, IN.texcoord * _NoiseScale + _NoiseOffset.xy).r;
                float f = n * (1.0 - _EdgeBias) + rim * _EdgeBias;

                // 0 leaves the parchment completely bare; 1 covers it.
                float b = lerp(-0.05, 1.05, _Freeze);
                float d = f - b;
                float ice = saturate(-d / _FrontSoft);

                // Ridged noise: folding it about its midpoint turns smooth blobs into
                // creases, and the power sharpens those into the thin branching lines
                // frost actually makes. Plain noise here reads as a cloud, not as crystal.
                float vn = tex2D(_NoiseTex, IN.texcoord * _VeinScale + _NoiseOffset.zw).r;
                float vein = pow(saturate(1.0 - abs(vn * 2.0 - 1.0)), _VeinSharpness);

                // The ice itself: paler where it is thin, bluer where it has built up.
                float3 frost = lerp(_FrostColor.rgb, _DeepColor.rgb, saturate(n * 1.2));
                frost = lerp(frost, _RimColor.rgb, vein * _VeinStrength);
                col.rgb = lerp(col.rgb, frost, ice * _FrostOpacity);

                // A bright line riding the edge of the spread, which is what makes it look
                // like it is growing rather than fading in.
                float front = saturate(1.0 - abs(d) / _RimWidth);
                col.rgb += _RimColor.rgb * front * front * _RimStrength;

                // Sparkle, only on ice that has formed.
                float sp = tex2D(_NoiseTex, IN.texcoord * _SparkleScale
                                            + float2(_Time.y * 0.021, -_Time.y * 0.013)).r;
                sp = smoothstep(_SparkleThreshold, 1.0, sp) * ice;
                sp *= 0.5 + 0.5 * sin(_Time.y * _SparkleSpeed + vn * 57.0);
                col.rgb += _RimColor.rgb * saturate(sp) * _SparkleStrength;

                // Last, so it flattens everything above into the one glowing shape.
                col.rgb = lerp(col.rgb, _SilColor.rgb, _Silhouette);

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
