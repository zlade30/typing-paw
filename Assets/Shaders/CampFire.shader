// A cartoon campfire drawn entirely in the fragment shader: a cluster of rising
// circles that are cream at the base, yellow through orange as they climb, dark red
// near the top, with grey puffs above and gold sparks thrown out sideways.
//
// Built on UI/Default rather than a URP shader: Canvas geometry comes from
// CanvasRenderer, which binds the sprite to _MainTex and expects the UI stencil/clip
// plumbing below, and a URP surface shader gets none of that.
//
// Two things make it read as drawn rather than as a particle blur. The circles have
// hard edges -- a blob is covered over the last tenth of its radius, not faded across
// half of it -- so overlaps stay visible as individual circles. And the smoke is
// composited over, while the flame is added: overlapping smoke has to stay grey, and
// overlapping flame has to get hotter. Summing both washes the smoke out to white.
//
// Output is premultiplied (the pass blends One OneMinusSrcAlpha), so the colour
// accumulator is already a contribution and never needs dividing by coverage.
//
// Cost: the blob counts are compile-time, so every per-blob constant folds away at
// unroll time, but the per-pixel work still runs once per blob. It is sized for one
// small quad, not for a full-screen effect.
Shader "PawType/CampFire"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)

        _NoiseTex ("Warp Noise", 2D) = "gray" {}
        _Intensity ("Intensity", Range(0,1)) = 1
        _Aspect ("Quad Aspect (h/w)", Float) = 1.375
        _Speed ("Speed", Float) = 1

        // The flame. _Life is how long a blob takes to cross _Rise, so the two together
        // set how fast the fire looks rather than either one alone.
        _Life ("Blob Life", Float) = 1.15
        _Rise ("Rise Height", Range(0.05,1)) = 0.90
        _BaseY ("Base Height", Range(0,0.5)) = 0.03
        _Spread ("Base Spread", Range(0,0.5)) = 0.33
        _Narrow ("Narrowing", Range(0,1)) = 0.18
        _Wobble ("Wobble", Range(0,0.2)) = 0.030
        _WobbleFreq ("Wobble Speed", Float) = 2.1

        // Churn. The sample point is swirled about the fire's base and then pushed
        // around by scrolling noise, so a blob's outline is licked and lobed instead of
        // perfectly round. It moves the lookup, never the blob centres -- deform the
        // centres and the cluster drifts apart.
        _TwirlStrength ("Warp Twirl", Range(0,8)) = 2.5
        _DistortScale ("Warp Noise Scale", Float) = 2.2
        _DistortStrength ("Warp Strength", Range(0,0.2)) = 0.025
        _DistortScroll ("Warp Scroll", Float) = 0.35
        _SmokeWarp ("Smoke Warp Share", Range(0,2)) = 0.6
        _BlobMin ("Blob Radius Min", Range(0.01,0.4)) = 0.14
        _BlobMax ("Blob Radius Max", Range(0.01,0.4)) = 0.21
        _BlobEdge ("Blob Edge Hardness", Range(0.3,0.99)) = 0.90
        // How much hotter a stack of blobs runs than a single one. The flame itself is
        // averaged, not summed -- summing 46 overlapping blobs clips the whole middle to
        // flat yellow and the colour ramp disappears -- so this is the only brightening,
        // and it is bounded.
        _AddStrength ("Stacking Heat", Range(0,2)) = 0.55

        _Cream ("Flame Core", Color) = (1.00,0.97,0.80,1)
        _Yellow ("Flame Mid", Color) = (1.00,0.78,0.22,1)
        _Orange ("Flame Outer", Color) = (1.00,0.42,0.05,1)
        _Red ("Flame Tip", Color) = (0.80,0.15,0.03,1)
        _ColorJitter ("Per-Blob Colour Jitter", Range(0,1)) = 0.34

        // The smoke.
        _SmokeLife ("Smoke Life", Float) = 1.9
        _SmokeY ("Smoke Start", Range(0,1)) = 0.78
        _SmokeRise ("Smoke Rise", Range(0.05,1)) = 0.24
        _SmokeSpread ("Smoke Spread", Range(0,0.5)) = 0.17
        _SmokeMin ("Smoke Radius Min", Range(0.01,0.4)) = 0.13
        _SmokeMax ("Smoke Radius Max", Range(0.01,0.4)) = 0.20
        _SmokeEdge ("Smoke Edge Hardness", Range(0.3,0.99)) = 0.88
        _SmokeColor ("Smoke Colour", Color) = (0.30,0.29,0.35,1)
        _SmokeAlpha ("Smoke Opacity", Range(0,1)) = 0.30

        // The ground glow the fire sits in.
        _GlowColor ("Glow Colour", Color) = (0.98,0.16,0.02,1)
        _GlowRx ("Glow Width", Range(0.01,0.8)) = 0.46
        _GlowRy ("Glow Height", Range(0.005,0.3)) = 0.030
        // Measured from the flame's base, not from the quad, because that base moves
        // when the layout is fitted. Pinned to the quad it ends up as a loose red disc
        // sitting below the fire.
        _GlowY ("Glow Offset From Base", Range(-0.2,0.4)) = 0.0
        _GlowStrength ("Glow Strength", Range(0,4)) = 2.2

        // Sparks.
        _SparkColor ("Spark Colour", Color) = (1.00,0.84,0.30,1)
        _SparkLen ("Spark Length", Range(0.01,0.4)) = 0.115
        _SparkWidth ("Spark Width", Range(0.001,0.03)) = 0.0055
        _SparkReach ("Spark Reach", Range(0.05,1)) = 0.50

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
        // Premultiplied. The fragment hands back a contribution, not a colour to be
        // scaled again by its own alpha.
        Blend One OneMinusSrcAlpha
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

            #define FIRE_BLOBS  40
            #define SMOKE_BLOBS 8
            #define SPARKS      4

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
            float4 _MainTex_ST;
            fixed4 _Color;
            fixed4 _TextureSampleAdd;
            float4 _ClipRect;

            float  _Intensity;
            float  _Aspect;
            float  _Speed;

            float  _Life;
            float  _Rise;
            float  _BaseY;
            float  _Spread;
            float  _Narrow;
            float  _Wobble;
            float  _WobbleFreq;
            float  _TwirlStrength;
            float  _DistortScale;
            float  _DistortStrength;
            float  _DistortScroll;
            float  _SmokeWarp;
            float  _BlobMin;
            float  _BlobMax;
            float  _BlobEdge;
            float  _AddStrength;

            fixed4 _Cream;
            fixed4 _Yellow;
            fixed4 _Orange;
            fixed4 _Red;
            float  _ColorJitter;

            float  _SmokeLife;
            float  _SmokeY;
            float  _SmokeRise;
            float  _SmokeSpread;
            float  _SmokeMin;
            float  _SmokeMax;
            float  _SmokeEdge;
            fixed4 _SmokeColor;
            float  _SmokeAlpha;

            fixed4 _GlowColor;
            float  _GlowRx;
            float  _GlowRy;
            float  _GlowY;
            float  _GlowStrength;

            fixed4 _SparkColor;
            float  _SparkLen;
            float  _SparkWidth;
            float  _SparkReach;

            // Every per-blob constant comes from here, and the loop bounds are compile
            // time, so after unrolling these are literals rather than work.
            float Hash(float n)
            {
                return frac(sin(n * 127.1 + 311.7) * 43758.5453);
            }

            // A blob's silhouette. Covered right out to _BlobEdge of the radius, which is
            // what keeps overlapping circles readable as circles.
            // The y term is multiplied by the aspect, not divided. A pixel offset is
            // (du*w, dv*h); for that to be a circle the metric has to be du^2 +
            // (dv*h/w)^2. Dividing applies the stretch twice over instead of cancelling
            // it, which is only mildly wrong on a near-square quad and badly wrong on one
            // shaped like the pile.
            float Disc(float2 uv, float2 c, float r, float hard, float aspect)
            {
                float2 p = float2(uv.x - c.x, (uv.y - c.y) * aspect);
                return 1.0 - smoothstep(r * hard, r, length(p));
            }

            // Unity's Twirl, about a centre: rotate by an angle that grows with radius,
            // so the middle barely turns and the outside sweeps round.
            float2 Twirl(float2 uv, float2 centre, float strength)
            {
                float2 d = uv - centre;
                float r = length(d);
                float a = atan2(d.y, d.x) + strength * r;
                return centre + float2(cos(a), sin(a)) * r;
            }

            // How far to push this pixel's lookup. Two noise reads off the twirled
            // coordinate give an x and a y, scrolling down so the churn rises.
            float2 Warp(float2 uv, float T)
            {
                float2 tw = Twirl(uv, float2(0.5, _BaseY), _TwirlStrength);
                float2 scroll = float2(0.0, T * _DistortScroll);
                float nx = tex2D(_NoiseTex, tw * _DistortScale - scroll).r;
                float ny = tex2D(_NoiseTex, tw * _DistortScale * 1.7
                                          + float2(0.37, 0.61) - scroll * 1.4).r;
                return (float2(nx, ny) * 2.0 - 1.0) * _DistortStrength;
            }

            // Cream only at the very base, then yellow, orange and a dark red tip.
            float3 FlameRamp(float t)
            {
                float3 c = lerp(_Cream.rgb,  _Yellow.rgb, saturate(t / 0.08));
                c        = lerp(c,           _Orange.rgb, saturate((t - 0.08) / 0.28));
                return     lerp(c,           _Red.rgb,    saturate((t - 0.62) / 0.38));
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
                float2 uv = IN.texcoord;
                float T = _Time.y * _Speed;
                float ar = max(0.01, _Aspect);

                // Everything below is laid out so no blob's circle crosses an edge. A
                // circle that does is cut off square, and a straight edge is the one
                // thing that gives away that a fire is being drawn on a quad. The margin
                // has to carry the per-blob radius jitter (up to 1.25x) and the warp,
                // which pushes the silhouette out by up to its own strength.
                float rU = _BlobMax * 1.25 + _DistortStrength;
                float rV = rU / ar;
                float baseY  = clamp(_BaseY, rV, 1.0 - rV);
                float rise   = min(_Rise, max(0.0, (1.0 - rV) - baseY));
                float spread = min(_Spread, max(0.0, 0.5 - rU));

                float sU = _SmokeMax + _DistortStrength * _SmokeWarp;
                float sV = sU / ar;
                float smokeY      = clamp(_SmokeY, sV, 1.0 - sV);
                float smokeRise   = min(_SmokeRise, max(0.0, (1.0 - sV) - smokeY));
                // Smoke drifts out to spread * 1.4 plus its own 0.045 of sway.
                float smokeSpread = min(_SmokeSpread, max(0.0, (0.5 - sU - 0.045) / 1.4));

                float2 warp = Warp(uv, T);
                float2 fuv = uv + warp;                   // flame
                float2 suv = uv + warp * _SmokeWarp;      // smoke, churned less

                // ---- smoke, behind everything, composited over itself ----
                float sa = 0.0;
                [unroll]
                for (int s = 0; s < SMOKE_BLOBS; s++)
                {
                    float ph = Hash(s * 2.3 + 7.1);
                    float t  = frac(T / _SmokeLife + ph);
                    float w  = smoothstep(0.0, 0.18, t) * (1.0 - smoothstep(0.55, 1.0, t));
                    float side = Hash(s * 5.9 + 0.7) * 2.0 - 1.0;
                    float2 c = float2(
                        0.5 + side * smokeSpread * (0.4 + t)
                            + 0.045 * sin((t * 1.6 + ph) * 6.2831853),
                        smokeY + t * smokeRise);
                    float r = lerp(_SmokeMin, _SmokeMax, t);
                    float cov = Disc(suv, c, r, _SmokeEdge, ar);
                    sa += (1.0 - sa) * cov * w * _SmokeAlpha;
                }
                float3 acc = _SmokeColor.rgb * sa;
                float a = sa;

                // ---- the ground glow the fire sits in ----
                float glowY = clamp(baseY + _GlowY, _GlowRy, 1.0 - _GlowRy);
                float2 gp = float2((uv.x - 0.5) / _GlowRx, (uv.y - glowY) / _GlowRy);
                float g = 1.0 - saturate(length(gp));
                g = g * g * _GlowStrength;
                acc += _GlowColor.rgb * g;
                a = saturate(a + g * 0.85);

                // ---- the flame ----
                // Gathered on its own and composited over the smoke, rather than added
                // into it. Added, a deep stack of blobs saturates and the fire turns into
                // one flat yellow slab with a thin coloured rim.
                float3 flameAcc = (float3)0.0;
                float  flameCover = 0.0;
                [unroll]
                for (int k = 0; k < FIRE_BLOBS; k++)
                {
                    // The R2 sequence: two multipliers from the plastic number, which
                    // is uniform in 2D. A golden-ratio pair is not -- 0.382 is 1 - 0.618,
                    // so age and position came out anti-correlated and the whole fire
                    // fell on a diagonal ribbon with the paper showing through beside it.
                    float ph = frac(k * 0.7548776662 + Hash(k * 1.7 + 0.3) * 0.10);
                    float t  = frac(T / _Life + ph);
                    float w  = smoothstep(0.0, 0.07, t) * (1.0 - smoothstep(0.74, 1.0, t));
                    float side = frac(k * 0.5698402909
                                      + Hash(k * 3.1 + 5.2) * 0.12) * 2.0 - 1.0;
                    float2 c = float2(
                        0.5 + side * spread * (1.0 - _Narrow * t)
                            + _Wobble * sin((t * _WobbleFreq + ph) * 6.2831853),
                        baseY + t * rise);
                    float r = lerp(_BlobMin, _BlobMax, smoothstep(0.0, 0.4, t))
                            * (0.75 + 0.5 * Hash(k * 8.3 + 4.4));
                    float f = Disc(fuv, c, r, _BlobEdge, ar) * w;

                    // Jittered per blob, so the cluster is not one flat ramp stop per
                    // height -- some sit back as dark red while their neighbours burn
                    // yellow, which is most of what stops it looking like a gradient.
                    float ct = saturate(t + (Hash(k * 6.1 + 3.3) - 0.35) * _ColorJitter);
                    flameAcc += FlameRamp(ct) * f;
                    flameCover += f;
                }

                float flameA = saturate(flameCover);
                // Dividing by the uncapped coverage averages the blobs that meet here, so
                // a lone blob keeps its own colour and a pile of them keeps the colour of
                // the pile instead of clipping. The heat is added back deliberately.
                float3 flameRgb = flameAcc / max(flameCover, 1.0);
                flameRgb *= 1.0 + saturate((flameCover - 1.0) * 0.5) * _AddStrength;

                acc = flameRgb * flameA + acc * (1.0 - flameA);
                a   = flameA + a * (1.0 - flameA);

                // ---- sparks thrown out sideways ----
                [unroll]
                for (int j = 0; j < SPARKS; j++)
                {
                    float ph = Hash(j * 9.3 + 1.1);
                    float t  = frac(T / (_Life * 1.5) + ph);
                    float ang = (Hash(j * 4.7 + 2.9) - 0.5) * 1.4
                              + ((j % 2) == 0 ? 1.05 : -1.05);
                    // Pulled in on both axes for the same reason: a spark sheared off
                    // mid-flight draws the quad's edge as clearly as the flame does.
                    float sr = _SparkWidth + 0.01;
                    float reachU = max(0.0, 0.5 - sr - 0.09 - _SparkLen * 0.5);
                    float reachV = max(0.0, (baseY + 0.10 - sr) / 0.75 - 0.09);
                    float dist = 0.09 + t * min(_SparkReach, min(reachU, reachV));
                    float2 p0 = float2(0.5 + sin(ang) * dist,
                                       baseY + 0.10 + cos(ang) * dist * 0.75 + t * 0.12);
                    float2 d  = float2(sin(ang), cos(ang)) * (_SparkLen * 0.5);

                    float h = saturate(dot(uv - p0, d) / max(dot(d, d), 1e-6));
                    float2 q = uv - p0 - d * h;
                    float dd = length(float2(q.x, q.y / ar));
                    float sp = (1.0 - smoothstep(_SparkWidth * 0.4, _SparkWidth, dd))
                             * (1.0 - smoothstep(0.30, 0.85, t))
                             * smoothstep(0.0, 0.10, t);
                    acc += _SparkColor.rgb * sp;
                    a = saturate(a + sp);
                }

                // Premultiplied, so the tint and the fade scale colour and coverage alike.
                acc *= _Intensity * IN.color.rgb * IN.color.a;
                a   *= _Intensity * IN.color.a;

                #ifdef UNITY_UI_CLIP_RECT
                float clip2d = UnityGet2DClipping(IN.worldPosition.xy, _ClipRect);
                acc *= clip2d;
                a   *= clip2d;
                #endif

                clip(a - 0.002);
                return half4(acc, a);
            }
        ENDCG
        }
    }
}
