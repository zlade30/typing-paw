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
        _NoiseScale ("Noise Scale", Float) = 2.5
        _NoiseOffset ("Noise Offset", Vector) = (0,0,0,0)
        // xy scales this sheet's UV into the pile's space, zw shifts it there.
        _PileMap ("Pile Map (scale.xy, offset.zw)", Vector) = (1,1,0,0)

        _Burn ("Burn", Range(0,1)) = 0.0
        _EdgeBias ("Front Sharpness", Range(0,1)) = 0.62
        _BurnEnds ("Burn From Both Ends", Range(0,1)) = 1

        // Bands outward from the cut: glow, then char, then scorch, then plain paper.
        _GlowWidth ("Glow Width", Range(0.002,0.3)) = 0.055
        _GlowFalloff ("Glow Falloff", Range(0.5,4)) = 1.7
        _GlowStrength ("Glow Strength", Range(0,1)) = 1
        _Emissive ("Glow Emission", Range(0,3)) = 0.55
        _GlowRed ("Glow Outer", Color) = (0.78,0.06,0.02,1)
        _GlowOrange ("Glow Mid", Color) = (1.0,0.33,0.03,1)
        _GlowYellow ("Glow Inner", Color) = (1.0,0.78,0.16,1)
        _GlowWhite ("Glow Core", Color) = (1.0,0.97,0.80,1)

        _CharWidth ("Char Width", Range(0.001,0.3)) = 0.021
        _CharStrength ("Char Strength", Range(0,1)) = 0.95
        _CharColor ("Char Colour", Color) = (0.07,0.05,0.05,1)

        _ScorchWidth ("Scorch Width", Range(0.001,0.4)) = 0.042
        _ScorchStrength ("Scorch Strength", Range(0,1)) = 0.45
        _ScorchColor ("Scorch Colour", Color) = (0.62,0.33,0.16,1)

        _EmberDepth ("Ember Depth", Range(0.002,0.3)) = 0.045
        _EmberThreshold ("Ember Threshold", Range(0.4,0.99)) = 0.70
        _EmberStrength ("Ember Strength", Range(0,3)) = 1.5
        _EmberScale ("Ember Scale", Float) = 14.0
        _EmberSpeed ("Ember Speed", Float) = 0.55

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
            float4 _PileMap;
            float  _Burn;
            float  _EdgeBias;
            float  _BurnEnds;
            float  _GlowWidth;
            float  _GlowFalloff;
            float  _GlowStrength;
            float  _Emissive;
            fixed4 _GlowRed;
            fixed4 _GlowOrange;
            fixed4 _GlowYellow;
            fixed4 _GlowWhite;
            float  _CharWidth;
            float  _CharStrength;
            fixed4 _CharColor;
            float  _ScorchWidth;
            float  _ScorchStrength;
            fixed4 _ScorchColor;
            float  _EmberDepth;
            float  _EmberThreshold;
            float  _EmberStrength;
            float  _EmberScale;
            float  _EmberSpeed;

            // This sheet's UV in the coordinates of the whole pile. Every sheet shares
            // one field, so the stack burns as a single object rather than as twenty that
            // happen to catch fire at once.
            float2 PileUV(float2 uv)
            {
                return uv * _PileMap.xy + _PileMap.zw;
            }

            // How far the fire has eaten at this point, in pile space. Low means burnt.
            // The height term makes the front sweep down from the top of the stack; the
            // noise is what keeps that front ragged instead of a ruled line.
            float BurnField(float2 puv)
            {
                float n = tex2D(_NoiseTex, puv * _NoiseScale + _NoiseOffset.xy).r;

                // The field is lowest where the fire starts. Top-down puts that at the
                // top; from both ends it is lowest at the top AND the bottom and highest
                // in the middle, so two fronts travel inward and meet at the centre.
                float fromTop  = 1.0 - puv.y;
                float fromEnds = 1.0 - abs(puv.y - 0.5) * 2.0;
                float start = lerp(fromTop, fromEnds, _BurnEnds);

                return n * (1.0 - _EdgeBias) + start * _EdgeBias;
            }

            // Distance from the burn front, measured across the pile rather than through
            // the field. The field's slope is not constant -- steep near the ends where
            // the height term leads, almost flat in the middle where only the noise does
            // -- so a band of fixed field width is a thin line in one place and a mushy
            // slab in another. Dividing by the local slope makes every band the same
            // width wherever the front happens to be, which is what lets one set of
            // numbers hold for the whole sweep.
            float BurnDistance(float2 puv, float b)
            {
                const float eps = 0.004;
                float f  = BurnField(puv);
                float gx = BurnField(puv + float2(eps, 0.0)) - f;
                float gy = BurnField(puv + float2(0.0, eps)) - f;
                // Clamped at both ends. Too low and a flat spot smears a band into a
                // blob; too high and a steep spot divides its way into the glow while the
                // front is still half a pile away -- which is what the stray embers
                // scattered over clean paper turned out to be.
                float g  = clamp(length(float2(gx, gy)) / eps, 0.25, 4.0);
                return (f - b) / g;
            }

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
                half4 tex = (tex2D(_MainTex, IN.texcoord) + _TextureSampleAdd) * IN.color;
                float2 puv = PileUV(IN.texcoord);

                // 0 leaves the pile completely untouched, 1 consumes it. _Burn sits at 0
                // until Fire is pressed, so both ends have to be set against the field's
                // measured range (0.11 to 0.93) and the widest the bands can get -- a
                // band's width times the gradient ceiling. Get the low end wrong and the
                // pile sits there faintly scorched before anything has happened.
                float b = lerp(-0.40, 0.98, _Burn);
                float d = BurnDistance(puv, b);

                if (d < 0.0)
                {
                    // Already burnt away. Embers rise out of the hole and fade with
                    // distance from the edge, so they read as thrown off the fire rather
                    // than as speckle on empty space.
                    float en = tex2D(_NoiseTex,
                                     float2(puv.x * _EmberScale + 0.11,
                                            puv.y * _EmberScale * 0.5 + 0.7
                                                - _Time.y * _EmberSpeed)).r;
                    float sp = smoothstep(_EmberThreshold, 1.0, en);
                    float fade = saturate(1.0 + d / max(0.001, _EmberDepth));
                    float e = sp * fade * fade;
                    clip(e - 0.01);

                    float3 ec = lerp(_GlowOrange.rgb, _GlowYellow.rgb, e) * _EmberStrength;
                    half4 ember = half4(ec, saturate(e * 1.6));
                    #ifdef UNITY_UI_CLIP_RECT
                    ember.a *= UnityGet2DClipping(IN.worldPosition.xy, _ClipRect);
                    #endif
                    return ember;
                }

                float3 paper = tex.rgb;

                // Scorch: a warm stain at the outer reach, so the burn does not end
                // abruptly against clean paper.
                float off = d - (_GlowWidth + _CharWidth);
                float sc = off > 0.0 ? saturate(1.0 - off / _ScorchWidth) : 1.0;
                sc *= sc * _ScorchStrength;
                paper *= lerp(float3(1.0, 1.0, 1.0), _ScorchColor.rgb, saturate(sc));

                // Char: the blackened ring, just outside the glow.
                float cz = saturate((d - _GlowWidth) / _CharWidth);
                float ch = d >= _GlowWidth ? 1.0 - cz : 1.0;
                ch = ch * ch * (3.0 - 2.0 * ch) * _CharStrength;
                paper = lerp(paper, _CharColor.rgb, ch);

                // The incandescent rim, hottest right at the cut: dull red at its outer
                // reach, through orange and yellow, to near-white at the edge itself. One
                // colour here would read as an outline drawn on the paper; it is the ramp
                // across the band that reads as something glowing hot.
                float gl = pow(saturate(1.0 - d / _GlowWidth), _GlowFalloff);
                float3 hot = lerp(_GlowRed.rgb, _GlowOrange.rgb, saturate(gl * 1.6));
                hot = lerp(hot, _GlowYellow.rgb, saturate(gl * 2.2 - 0.9));
                hot = lerp(hot, _GlowWhite.rgb, saturate(gl * 3.2 - 2.3));

                paper = lerp(paper, hot, gl * _GlowStrength);
                paper += hot * gl * _Emissive;

                half4 col = half4(paper, tex.a);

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
