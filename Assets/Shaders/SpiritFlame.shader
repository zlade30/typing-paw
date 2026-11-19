// A cartoon spirit flame: a rounded base tapering to a flickering tip, two smaller
// tongues licking up beside it, a pale core, a soft halo, and droplets breaking off
// the tip and rising away. All of it drawn in the fragment shader from a plain quad.
//
// The quad's v runs from the base (0) to past the tip (1), u across it. The flame
// points along +v, so whoever places the quad points it by rotating it -- a coloured
// word's flame is turned to trail back from the power-up key it is flying to.
//
// Hard edges in three tones -- halo, body, core -- rather than a soft gradient, to
// match the game's cartoon look. Vertex colour is the flame's colour; the core is it
// taken towards white. Premultiplied out.
//
// _Silhouette flattens all of it to one _SilColor over the flame's own shape -- the
// glowing silhouette a parchment turns into before it is revealed as this flame.
//
// _Morph below 1 draws the change itself: one glowing silhouette whose shape runs from
// the parchment's (0) to the flame's (1). Both shapes are softened into fields and the
// field blended and cut at its midpoint, so the parchment draws in on itself as the
// flame rises out of the same body -- one shape changing, never two shapes swapping.
// For that the quad is bigger than either, and _FlameUV and _ScrollUV place each shape
// in it.
//
// _TailWave is for flight. A wave runs from the round of the flame -- the head, which
// leads -- down to the tip, growing as it goes, so the whole tail and its two tongues
// whip behind it like a streamer; and _DropRate sends the droplets off the tail faster,
// like exhaust. At 0 the flame only flickers in place. _ScrollSlice repeats the parchment's nine-slice, so at _Morph 0 this draws the
// same outline as the parchment Image it is taking over from.
Shader "PawType/SpiritFlame"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _NoiseTex ("Flicker Noise", 2D) = "gray" {}

        // The quad's width over its length, so the flame's round base stays round.
        _Aspect ("Width / Length", Float) = 0.5
        _Speed ("Flicker Speed", Float) = 1
        // Per flame, so two flames in the air at once do not flicker in step.
        _Seed ("Seed", Float) = 0
        // How far the tip sways from side to side, in flame lengths.
        _Sway ("Sway", Range(0,0.3)) = 0.13
        _Glow ("Halo Strength", Range(0,1)) = 0.35
        _CoreMix ("Core Paleness", Range(0,1)) = 0.55
        // How far the tail whips from side to side at its tip, in flame lengths.
        _TailWave ("Tail Wave", Range(0,0.3)) = 0
        // Waves along the flame's length, and how many pass down it a second.
        _TailFreq ("Tail Wave Count", Float) = 1.3
        _TailSpeed ("Tail Wave Speed", Float) = 3.2
        // Droplets breaking off the tip a second, roughly.
        _DropRate ("Droplet Rate", Float) = 0.9
        _Silhouette ("Silhouette", Range(0,1)) = 0
        _SilColor ("Silhouette Colour", Color) = (1,1,1,1)

        _Morph ("Parchment To Flame", Range(0,1)) = 1
        _ScrollTex ("Parchment", 2D) = "white" {}
        // Quad uv to each shape's own 0..1 box: (scale.xy, offset.xy). While morphing,
        // the flame's is taken from a point in canvas units off the quad's centre,
        // turned by _FlameRot first, so the flame forms already facing its target.
        _FlameUV ("Flame Placement", Vector) = (1,1,0,0)
        // While morphing: the flame's turn (cos, sin) and the quad's size in canvas units.
        _FlameRot ("Flame Turn (cos, sin, quad w, quad h)", Vector) = (1,0,1,1)
        _ScrollUV ("Parchment Placement", Vector) = (1,1,0,0)
        // The parchment's nine-slice across its width: left and right end widths in the
        // texture's u, then in the parchment box's own width.
        _ScrollSlice ("Parchment Slice", Vector) = (0,0,0,0)
        // How far its outline is softened, in the parchment box's own units.
        _ScrollSoft ("Parchment Softness", Vector) = (0.02,0.06,0,0)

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
            #pragma target 3.0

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

            sampler2D _NoiseTex;
            fixed4 _Color;
            float4 _ClipRect;
            float _Aspect;
            float _Speed;
            float _Seed;
            float _Sway;
            float _Glow;
            float _CoreMix;
            float _TailWave;
            float _TailFreq;
            float _TailSpeed;
            float _DropRate;
            float _Silhouette;
            fixed4 _SilColor;
            float _Morph;
            sampler2D _ScrollTex;
            float4 _FlameUV;
            float4 _FlameRot;
            float4 _ScrollUV;
            float4 _ScrollSlice;
            float4 _ScrollSoft;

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

            float N(float a, float b)
            {
                return tex2D(_NoiseTex, float2(a, b)).r;
            }

            // Half-width of a flame at height y: a rounded base whose widest point is
            // yc high and r wide, tapering to nothing at tip.
            float Width(float y, float yc, float r, float tip)
            {
                float below = (yc - y) / yc;
                float above = saturate((y - yc) / (tip - yc));
                return y < yc ? r * sqrt(saturate(1.0 - below * below))
                              : r * pow(1.0 - above, 1.3);
            }

            // Coverage of a flame of half-width w at distance d from its centre line.
            // Ramped in from zero rather than centred on it, so a width of nothing draws
            // nothing -- centred, every tip trailed a hairline off the end.
            float Cov(float w, float d, float aa)
            {
                return smoothstep(0.0, 2.0 * aa, w - d);
            }

            // The parchment's coverage at r, a point in its own 0..1 box, through the same
            // nine-slice the Image draws it with: the rolled ends keep their width and
            // only the middle stretches.
            float Parchment(float2 r)
            {
                float inside = step(0.0, r.x) * step(r.x, 1.0) * step(0.0, r.y) * step(r.y, 1.0);
                float buL = _ScrollSlice.x, buR = _ScrollSlice.y;
                float bqL = max(1e-4, _ScrollSlice.z), bqR = max(1e-4, _ScrollSlice.w);
                float u = r.x < bqL ? r.x / bqL * buL
                        : r.x > 1.0 - bqR ? 1.0 - (1.0 - r.x) / bqR * buR
                        : buL + (r.x - bqL) / max(1e-4, 1.0 - bqL - bqR) * (1.0 - buL - buR);
                return tex2D(_ScrollTex, float2(saturate(u), saturate(r.y))).a * inside;
            }

            // The parchment's outline softened into a field: a ring of taps round the
            // point, so the morph has a slope to cut rather than a cliff.
            float ParchmentField(float2 uv)
            {
                float2 r = uv * _ScrollUV.xy + _ScrollUV.zw;
                float sum = Parchment(r) * 2.0;
                [unroll]
                for (int i = 0; i < 8; i++)
                {
                    float ang = i * 0.7853982;
                    sum += Parchment(r + float2(cos(ang), sin(ang)) * _ScrollSoft.xy);
                }
                return sum / 10.0;
            }

            fixed4 frag(v2f IN) : SV_Target
            {
                float t = _Time.y * _Speed + _Seed * 7.13;
                bool morphing = _Morph < 0.999;
                float2 fp = IN.texcoord;
                if (morphing)
                {
                    // Into the flame's own frame: off the quad's centre in canvas units,
                    // then turned back by the flame's rotation.
                    float2 p = (IN.texcoord - 0.5) * _FlameRot.zw;
                    fp = float2(_FlameRot.x * p.x + _FlameRot.y * p.y,
                                -_FlameRot.y * p.x + _FlameRot.x * p.y);
                }
                float2 fuv = fp * _FlameUV.xy + _FlameUV.zw;
                float x = (fuv.x - 0.5) * _Aspect;
                // Lifted a touch off the quad's bottom edge, so the halo under the base
                // is not cut off flat.
                float y = fuv.y * 1.03 - 0.03;
                // Soft while it morphs: the edge becomes the slope the morph cuts.
                float aa = morphing ? 0.03 : 0.006;

                // The main flame. Its centre line sways more the higher it gets, and its
                // width breathes, both off noise scrolling up the flame.
                float rise = smoothstep(0.1, 0.8, y);
                // The tail's whip: a wave travelling from the head down to the tip, still at
                // the head and swinging widest at the tip.
                float whip = sin((y * _TailFreq - t * _TailSpeed) * 6.2831853)
                           * _TailWave * pow(saturate(y), 1.5);
                float sway = (N(y * 0.7 - t * 0.8, 0.13 + _Seed) - 0.5) * 2.0 * _Sway * rise
                           + whip;
                float pulse = 0.88 + 0.24 * N(y * 1.7 - t * 1.6, 0.57 + _Seed);
                float body = Cov(Width(y, 0.17, 0.165 * pulse, 0.84), abs(x - sway), aa);

                // Two smaller tongues either side, each on its own sway and height.
                float s1 = (N(y * 1.1 - t * 1.3, 0.31 + _Seed) - 0.5) * 2.8 * _Sway * smoothstep(0.1, 0.6, y)
                         + whip;
                body = max(body, Cov(Width(y, 0.22, 0.07, 0.62 + 0.07 * sin(t * 5.0)),
                                     abs(x - (-0.085 + s1)), aa));
                float s2 = (N(y * 1.2 - t * 1.4, 0.79 + _Seed) - 0.5) * 2.8 * _Sway * smoothstep(0.1, 0.6, y)
                         + whip;
                body = max(body, Cov(Width(y, 0.24, 0.065, 0.56 + 0.07 * sin(t * 4.3 + 1.7)),
                                     abs(x - (0.09 + s2)), aa));

                // The pale core, low in the flame.
                float core = Cov(Width(y, 0.15, 0.085 * pulse, 0.46), abs(x - sway * 0.6), aa);

                // The halo: the flame's outline grown and softened.
                float halo = saturate((Width(y, 0.17, 0.21, 0.82) - abs(x - sway)) / 0.08);

                // Droplets breaking off the tip and rising away, smaller as they go.
                float drops = 0.0;
                [unroll]
                for (int i = 0; i < 3; i++)
                {
                    float ph = frac(t * _DropRate + i / 3.0 + _Seed * 0.37);
                    float dy = 0.64 + ph * 0.33;
                    // Carried on the tail's whip where they leave it, so they stream off
                    // the end of it rather than out of thin air beside it.
                    float dx = (N(i * 0.27 + _Seed, t * 0.2) - 0.5) * 0.2
                             + sin(ph * 3.0 + i * 2.0) * 0.025
                             + sin((dy * _TailFreq - t * _TailSpeed) * 6.2831853)
                               * _TailWave * pow(dy, 1.5);
                    float r = 0.03 * (1.0 - 0.5 * ph);
                    float2 d = float2((x - dx) / r, (y - dy) / (r * 2.4));
                    float c = 1.0 - smoothstep(1.0 - aa / r, 1.0 + aa / r, length(d));
                    c *= smoothstep(0.0, 0.12, ph) * (1.0 - smoothstep(0.75, 1.0, ph));
                    drops = max(drops, c);
                }

                if (morphing)
                {
                    float field = lerp(ParchmentField(IN.texcoord), max(body, drops), _Morph);
                    float shape = smoothstep(0.42, 0.58, field);
                    float glowOut = smoothstep(0.08, 0.45, field) * 0.5 * (1.0 - shape);
                    float ma = (shape + glowOut) * IN.color.a;
                    #ifdef UNITY_UI_CLIP_RECT
                    ma *= UnityGet2DClipping(IN.worldPosition.xy, _ClipRect);
                    #endif
                    clip(ma - 0.002);
                    return fixed4(_SilColor.rgb * ma, ma);
                }

                float3 base = IN.color.rgb;
                float solid = max(body, drops);
                float glow = halo * _Glow * (1.0 - solid);
                float a = solid + glow;
                float3 rgb = base * a;
                rgb = lerp(rgb, lerp(base, float3(1.0, 1.0, 1.0), _CoreMix), core);
                rgb = lerp(rgb, _SilColor.rgb * a, _Silhouette);

                a *= IN.color.a;
                rgb *= IN.color.a;

                #ifdef UNITY_UI_CLIP_RECT
                float clip2d = UnityGet2DClipping(IN.worldPosition.xy, _ClipRect);
                a *= clip2d;
                rgb *= clip2d;
                #endif

                clip(a - 0.002);
                return fixed4(rgb, a);
            }
        ENDCG
        }
    }
}
