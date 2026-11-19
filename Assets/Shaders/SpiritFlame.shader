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
        _Silhouette ("Silhouette", Range(0,1)) = 0
        _SilColor ("Silhouette Colour", Color) = (1,1,1,1)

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
            float _Silhouette;
            fixed4 _SilColor;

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

            fixed4 frag(v2f IN) : SV_Target
            {
                float t = _Time.y * _Speed + _Seed * 7.13;
                float x = (IN.texcoord.x - 0.5) * _Aspect;
                // Lifted a touch off the quad's bottom edge, so the halo under the base
                // is not cut off flat.
                float y = IN.texcoord.y * 1.03 - 0.03;
                const float aa = 0.006;

                // The main flame. Its centre line sways more the higher it gets, and its
                // width breathes, both off noise scrolling up the flame.
                float rise = smoothstep(0.1, 0.8, y);
                float sway = (N(y * 0.7 - t * 0.8, 0.13 + _Seed) - 0.5) * 2.0 * _Sway * rise;
                float pulse = 0.88 + 0.24 * N(y * 1.7 - t * 1.6, 0.57 + _Seed);
                float body = Cov(Width(y, 0.17, 0.165 * pulse, 0.84), abs(x - sway), aa);

                // Two smaller tongues either side, each on its own sway and height.
                float s1 = (N(y * 1.1 - t * 1.3, 0.31 + _Seed) - 0.5) * 2.8 * _Sway * smoothstep(0.1, 0.6, y);
                body = max(body, Cov(Width(y, 0.22, 0.07, 0.62 + 0.07 * sin(t * 5.0)),
                                     abs(x - (-0.085 + s1)), aa));
                float s2 = (N(y * 1.2 - t * 1.4, 0.79 + _Seed) - 0.5) * 2.8 * _Sway * smoothstep(0.1, 0.6, y);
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
                    float ph = frac(t * 0.9 + i / 3.0 + _Seed * 0.37);
                    float dy = 0.64 + ph * 0.33;
                    float dx = (N(i * 0.27 + _Seed, t * 0.2) - 0.5) * 0.2
                             + sin(ph * 3.0 + i * 2.0) * 0.025;
                    float r = 0.03 * (1.0 - 0.5 * ph);
                    float2 d = float2((x - dx) / r, (y - dy) / (r * 2.4));
                    float c = 1.0 - smoothstep(1.0 - aa / r, 1.0 + aa / r, length(d));
                    c *= smoothstep(0.0, 0.12, ph) * (1.0 - smoothstep(0.75, 1.0, ph));
                    drops = max(drops, c);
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
