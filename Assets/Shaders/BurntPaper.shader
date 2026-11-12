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
        _NoiseScale ("Noise Scale", Float) = 3.0
        _NoiseOffset ("Noise Offset", Vector) = (0,0,0,0)
        // xy scales this sheet's UV into the pile's space, zw shifts it there.
        _PileMap ("Pile Map (scale.xy, offset.zw)", Vector) = (1,1,0,0)

        _Burn ("Burn", Range(0,1)) = 0.0
        _EdgeBias ("Front Sharpness", Range(0,1)) = 0.62
        _CharWidth ("Char Width", Range(0.001,0.5)) = 0.09
        _ScorchWidth ("Scorch Width", Range(0.001,1.0)) = 0.18
        _CharColor ("Char Colour", Color) = (0.09,0.07,0.06,1)
        _ScorchColor ("Scorch Colour", Color) = (0.62,0.33,0.16,1)
        _ScorchStrength ("Scorch Strength", Range(0,1)) = 0.85

        _EmberColor ("Flame Tip Colour", Color) = (0.92,0.12,0.02,1)
        _HotColor ("Flame Base Colour", Color) = (1.0,0.78,0.22,1)
        _CoreColor ("Flame Core Colour", Color) = (1.0,0.98,0.88,1)
        _FlameRise ("Flame Rise", Range(0.005,0.5)) = 0.13
        _FlameScale ("Flame Noise Scale", Float) = 3.5
        _FlameStretch ("Flame Noise Stretch", Range(0.05,1)) = 0.35
        _FlameSpeed ("Flame Speed", Float) = 0.9
        _FlameStrength ("Flame Glow Strength", Range(0,4)) = 2.2
        _FlameAlpha ("Flame Opacity", Range(0,1)) = 1.0
        _Flicker ("Flicker Speed", Float) = 9.0

        _SmokeColor ("Smoke Colour", Color) = (0.26,0.23,0.22,1)
        _SmokeDepth ("Smoke Depth", Range(0.01,0.6)) = 0.16
        _SmokeStrength ("Smoke Strength", Range(0,1)) = 0.46
        _SmokeScale ("Smoke Noise Scale", Float) = 2.2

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
            float  _CharWidth;
            float  _ScorchWidth;
            fixed4 _CharColor;
            fixed4 _ScorchColor;
            float  _ScorchStrength;
            fixed4 _EmberColor;
            fixed4 _HotColor;
            fixed4 _CoreColor;
            fixed4 _SmokeColor;
            float  _SmokeDepth;
            float  _SmokeStrength;
            float  _SmokeScale;
            float  _FlameRise;
            float  _FlameScale;
            float  _FlameStretch;
            float  _FlameSpeed;
            float  _FlameStrength;
            float  _FlameAlpha;
            float  _Flicker;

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
                return n * (1.0 - _EdgeBias) + (1.0 - puv.y) * _EdgeBias;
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

                // Mapped so 0 leaves the pile completely untouched -- no scorch, no char,
                // no flame -- and 1 consumes it. It sits at 0 until Fire is pressed, so the
                // zero point has to clear the widest band, which is the scorch.
                float2 puv = PileUV(IN.texcoord);
                float b = lerp(-(_ScorchWidth + 0.05), 1.05, _Burn);
                float d = BurnField(puv) - b;

                // ---- the sheet itself ----
                float3 paper = tex.rgb;

                // Scorch: a warm stain reaching well ahead of the char, so the burn does
                // not end abruptly against clean paper.
                float scorch = 1.0 - saturate(d / _ScorchWidth);
                scorch *= scorch;
                paper *= lerp(float3(1.0, 1.0, 1.0), _ScorchColor.rgb,
                              saturate(scorch * _ScorchStrength));

                // Char: blackened paper just behind the fire.
                float charT = saturate(d / _CharWidth);
                paper = lerp(_CharColor.rgb, paper, smoothstep(0.0, 1.0, charT));

                float paperA = tex.a * step(0.0, d);

                // ---- flame ----
                // Fire burns upward, so a tongue only exists above paper that is still
                // alight. Without that test the glow haloes the cut in every direction at
                // once and reads as a coloured outline, not as flame.
                // Its own noise, squashed vertically so features come out as long
                // upright wisps, and scrolling down the sheet so the tongues appear to rise.
                float2 fuv = puv * float2(_FlameScale, _FlameScale * _FlameStretch)
                             + _NoiseOffset.zw;
                fuv.y -= _Time.y * _FlameSpeed;
                float fn = tex2D(_NoiseTex, fuv).r;

                // This column's tongue height. The spread is what breaks a flat band of
                // glow into separate licks.
                float rise = _FlameRise * (0.35 + 1.5 * fn);

                // March downward for the nearest surviving paper. Measuring the gap in UV
                // like this is the only way to get a flame height in pixels: these sheets
                // are about five times wider than they are tall, so the same step in UV is
                // worth a few pixels vertically and many horizontally, and a flame sized
                // in field units came out three pixels tall.
                // Accumulated rather than taken as a hard nearest-hit: a yes/no test at
                // six steps gives the flame six possible heights and it bands visibly.
                // Softening each sample and summing them gives a continuous falloff.
                float lick = 0.0;
                [unroll]
                for (int k = 1; k <= 6; k++)
                {
                    float sd = BurnField(puv - float2(0.0, rise * (k / 6.0))) - b;
                    lick += saturate(sd * 60.0) * (1.0 / 6.0);
                }

                float flame = lick * step(d, 0.0);        // only where the sheet is gone
                flame *= 0.78 + 0.22 * sin(_Time.y * _Flicker + fn * 31.0);
                flame = saturate(flame);

                // Deep red at the tip, through yellow at the base, to white-hot where a
                // tongue is thickest. Two stops read as a glowing crack; the third is what
                // makes it look alight.
                float3 flameRgb = lerp(_EmberColor.rgb, _HotColor.rgb, saturate(flame * 1.8));
                flameRgb = lerp(flameRgb, _CoreColor.rgb, saturate((flame - 0.72) * 3.6));
                // Alpha falls away faster than the colour does. A long tail held at
                // middling alpha turns into a dark smear over what is behind the pile;
                // fading it out instead keeps the tips reading as light.
                float flameA = saturate(pow(flame, 1.4) * _FlameAlpha);

                // Smoke standing above the fire and thinning as it rises. Taken from the
                // field distance rather than a second march: a march saturates a few
                // pixels up and lays a flat grey slab where a plume should be.
                float sn = tex2D(_NoiseTex,
                                 float2(puv.x * _SmokeScale + 0.5,
                                        puv.y * _SmokeScale * 0.4 + 0.2
                                        - _Time.y * _FlameSpeed * 1.7)).r;
                float smoke = saturate(1.0 - (-d) / max(0.001, _SmokeDepth)) * step(d, 0.0);
                smoke = pow(smoke, 1.5) * (1.0 - flame) * _SmokeStrength * (0.3 + sn);
                smoke = saturate(smoke);

                // ---- composite ----
                // In the gap the flame sits over the smoke; where the sheet survives the
                // flame lights it instead of replacing it.
                float gapA = max(flameA, smoke);
                float3 gapRgb = lerp(_SmokeColor.rgb, flameRgb,
                                     gapA > 0.0001 ? saturate(flameA / gapA) : 0.0);

                float3 rgb = lerp(gapRgb, paper, paperA);
                rgb += flameRgb * flame * _FlameStrength * paperA;
                float a = max(paperA, gapA);

                half4 col = half4(rgb, a);

                #ifdef UNITY_UI_CLIP_RECT
                col.a *= UnityGet2DClipping(IN.worldPosition.xy, _ClipRect);
                #endif

                clip(col.a - 0.003);

                #ifdef UNITY_UI_ALPHACLIP
                clip(col.a - 0.001);
                #endif

                return col;
            }
        ENDCG
        }
    }
}
