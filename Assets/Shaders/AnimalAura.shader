// The glow round the mascot that grows with the combo. Drawn on a plain quad behind the
// animal by AnimalAura, which hands over _Mask: the animal's outline, blurred, so the red
// channel is 1 inside it and falls away to 0 a little way out. Everything here is that
// one soft shape, pushed about:
//
//   _Strength  how far the combo has come (0 none, 1 the most). The glow reaches further
//              out and burns brighter as it rises.
//   _Rise      tongues: the outline's glow carried upward by an uneven, moving amount.
//   _Wobble    how far those tongues sway side to side.
//   _Cloud     how much moving noise eats holes in it (mist).
//   _Rings     bands travelling outward from the outline.
//   _Rays      spokes round the animal: the glow reaches further along each.
//   _Twinkle   glints coming and going in it.
//   _Rainbow   the colours wheel round the animal instead of running inner to outer.
//
// _T is the clock, in real seconds, so the aura keeps moving while the game is slowed.
// Premultiplied, and partly additive (_Add): it lights the room behind it a little
// rather than only painting over it.
Shader "PawType/AnimalAura"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Mask ("Outline (blurred)", 2D) = "black" {}
        _Noise ("Noise", 2D) = "gray" {}
        _Inner ("Inner Colour", Color) = (1,0.95,0.55,1)
        _Outer ("Outer Colour", Color) = (0.4,0.85,0.4,1)
        _Strength ("Strength", Range(0,1)) = 0
        _Flare ("Flare", Range(0,1)) = 0
        _Alpha ("Opacity", Range(0,1)) = 0.9
        _Add ("Additive", Range(0,1)) = 0.25
        _T ("Clock", Float) = 0
        _Aspect ("Width / Height", Float) = 1
        _Centre ("Animal Centre (uv)", Vector) = (0.5,0.4,0,0)
        _Speed ("Speed", Float) = 0.5
        _NoiseScale ("Noise Scale", Float) = 1.2
        _Rise ("Rise", Range(0,0.5)) = 0.2
        _Wobble ("Wobble", Range(0,0.2)) = 0.05
        _Cloud ("Cloud", Range(0,1)) = 0
        _Rings ("Rings", Range(0,1)) = 0
        _Rays ("Rays", Range(0,1)) = 0
        _RayCount ("Ray Count", Float) = 12
        _Twinkle ("Twinkle", Range(0,1)) = 0
        _Rainbow ("Rainbow", Range(0,1)) = 0
    }

    SubShader
    {
        Tags
        {
            "Queue" = "Transparent"
            "IgnoreProjector" = "True"
            "RenderType" = "Transparent"
            "PreviewType" = "Plane"
        }

        Cull Off
        Lighting Off
        ZWrite Off
        Blend One OneMinusSrcAlpha

        Pass
        {
            Name "Default"
        CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 2.0

            #include "UnityCG.cginc"

            struct appdata_t
            {
                float4 vertex   : POSITION;
                float2 texcoord : TEXCOORD0;
            };

            struct v2f
            {
                float4 vertex   : SV_POSITION;
                float2 uv       : TEXCOORD0;
            };

            sampler2D _Mask;
            sampler2D _Noise;
            fixed4 _Inner;
            fixed4 _Outer;
            float _Strength;
            float _Flare;
            float _Alpha;
            float _Add;
            float _T;
            float _Aspect;
            float4 _Centre;
            float _Speed;
            float _NoiseScale;
            float _Rise;
            float _Wobble;
            float _Cloud;
            float _Rings;
            float _Rays;
            float _RayCount;
            float _Twinkle;
            float _Rainbow;

            v2f vert(appdata_t v)
            {
                v2f OUT;
                OUT.vertex = UnityObjectToClipPos(v.vertex);
                OUT.uv = v.texcoord;
                return OUT;
            }

            fixed3 Hue(float h)
            {
                fixed3 c = abs(frac(h + fixed3(0.0, 2.0 / 3.0, 1.0 / 3.0)) * 6.0 - 3.0) - 1.0;
                return saturate(c);
            }

            fixed4 frag(v2f IN) : SV_Target
            {
                float s = saturate(_Strength);
                float2 uv = IN.uv;
                // Noise is laid out square, whatever the quad's shape.
                float2 q = float2(uv.x * _Aspect, uv.y) * _NoiseScale;
                float t = _T * _Speed;
                float n1 = tex2D(_Noise, q + float2(0.13, -t)).r;
                float n2 = tex2D(_Noise, q * 1.9 + float2(0.71, -t * 1.6)).r;

                // The outline's own glow, and the same glow fetched from lower down by a
                // moving amount: what is below shows up here, which is a tongue rising.
                float m0 = tex2D(_Mask, uv).r;
                float lift = _Rise * (0.35 + 0.65 * s);
                float2 d1 = float2((n1 - 0.5) * _Wobble, -lift * (0.3 + n2));
                float2 d2 = float2((n2 - 0.5) * _Wobble * 1.6, -lift * 1.8 * n1);
                float m1 = tex2D(_Mask, uv + d1).r;
                float m2 = tex2D(_Mask, uv + d2).r;
                float m = max(m0, max(m1 * 0.92, m2 * 0.75));

                // Round the animal, for the spokes and the colour wheel.
                float2 c = (uv - _Centre.xy) * float2(_Aspect, 1.0);
                float ang = atan2(c.y, c.x);
                float ray = 0.5 + 0.5 * sin(ang * _RayCount + t * 1.3);
                ray *= 0.6 + 0.4 * sin(ang * (_RayCount * 0.5 + 1.0) - t * 0.7);

                // How faint a part of the outline's glow still shows: the stronger the
                // combo, the further out. Spokes let it reach further along each.
                float lo = lerp(0.36, 0.05, s) + (1.0 - ray) * _Rays * 0.11 * (0.4 + 0.6 * s);
                lo = max(0.02, lo - _Flare * 0.04);
                float a = smoothstep(lo, lo + 0.20, m);

                // Mist: moving noise thins it. Rings: bands walking outward.
                a *= lerp(1.0, saturate(n1 * 1.9 - 0.15 + m0 * 0.6), _Cloud);
                float band = 0.5 + 0.5 * sin((m * 5.0 + t * 2.2) * 6.2832);
                a *= lerp(1.0, 0.30 + 0.70 * band, _Rings * (1.0 - smoothstep(0.55, 0.8, m)));

                // Inner colour by the body, outer at the fringe, a white-hot rim at the
                // outline itself once the combo is well along.
                float k = smoothstep(lo, 0.62, m);
                fixed3 col = lerp(_Outer.rgb, _Inner.rgb, k * k);
                fixed3 wheel = Hue(ang / 6.2832 + t * 0.25 + m0 * 0.35);
                col = lerp(col, lerp(wheel, fixed3(1.0, 1.0, 1.0), k * k * 0.55), _Rainbow);
                col = lerp(col, fixed3(1.0, 1.0, 1.0), smoothstep(0.5, 0.9, m0) * (0.15 + 0.25 * s));

                // Glints.
                float glint = tex2D(_Noise, q * 5.3 + float2(t * 0.45, -t * 0.3)).r;
                glint = smoothstep(0.70, 0.88, glint) * _Twinkle;
                col += glint * 0.6;
                a = saturate(a * (1.0 + glint * 0.8));

                // Nothing at the very start of a combo, and never a hard edge where the
                // quad ends.
                float edge = smoothstep(0.0, 0.06, uv.x) * smoothstep(1.0, 0.94, uv.x)
                           * smoothstep(1.0, 0.92, uv.y) * smoothstep(0.0, 0.04, uv.y);
                float breathe = 0.92 + 0.08 * sin(_T * 2.4);
                a *= _Alpha * edge * breathe * smoothstep(0.0, 0.10, s) * (0.8 + 0.2 * s);
                a = saturate(a * (1.0 + _Flare * 0.6));
                col = saturate(col + _Flare * 0.25);

                return fixed4(col * a, a * (1.0 - _Add));
            }
        ENDCG
        }
    }
}
