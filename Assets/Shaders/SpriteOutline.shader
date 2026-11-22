// An outline round a sprite, drawn on a quad a little bigger than the sprite and set
// behind it: where the sprite's alpha is within _Stroke of a pixel, the stroke colour;
// a further _Edge out, a thin rim in the edge colour, so the stroke reads on light and
// dark scenery alike. The sprite itself is not drawn here (it sits on top, as it is).
//
// _UVRect is the sprite's place in its texture (min x, min y, max x, max y); anything
// sampled outside it counts as clear. _Stroke and _Edge are radii in uv units, x and y
// apiece, so they stay round on a texture that isn't square. Premultiplied alpha, like
// Sprites/Default.
Shader "PawType/SpriteOutline"
{
    Properties
    {
        _MainTex ("Sprite Texture", 2D) = "white" {}
        _UVRect ("Sprite UV Rect", Vector) = (0,0,1,1)
        _StrokeColor ("Stroke Colour", Color) = (1,1,1,1)
        _Stroke ("Stroke Radius (uv)", Vector) = (0.01,0.01,0,0)
        _EdgeColor ("Edge Colour", Color) = (0.36,0.22,0.12,0.9)
        _Edge ("Edge Radius (uv, past the stroke)", Vector) = (0.003,0.003,0,0)
        _Alpha ("Alpha", Range(0,1)) = 1
    }

    SubShader
    {
        Tags
        {
            "Queue"="Transparent"
            "IgnoreProjector"="True"
            "RenderType"="Transparent"
            "PreviewType"="Plane"
        }

        Cull Off
        Lighting Off
        ZWrite Off
        Blend One OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct appdata
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            sampler2D _MainTex;
            float4 _UVRect;
            fixed4 _StrokeColor;
            float4 _Stroke;
            fixed4 _EdgeColor;
            float4 _Edge;
            float _Alpha;

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                return o;
            }

            // The sprite's alpha here; clear outside its rect.
            float A(float2 uv)
            {
                float inside = step(_UVRect.x, uv.x) * step(uv.x, _UVRect.z) *
                               step(_UVRect.y, uv.y) * step(uv.y, _UVRect.w);
                return tex2Dlod(_MainTex, float4(uv, 0, 0)).a * inside;
            }

            // The most alpha anywhere on a ring of this radius round uv (16 directions),
            // and on one half as wide, so thin parts (whiskers, ears) still get a stroke.
            float Ring(float2 uv, float2 r)
            {
                float m = 0;
                [unroll]
                for (int i = 0; i < 16; i++)
                {
                    float a = i * 0.39269908;   // 2 pi / 16
                    float2 d = float2(cos(a), sin(a));
                    m = max(m, A(uv + d * r));
                    m = max(m, A(uv + d * r * 0.5));
                }
                return m;
            }

            // The rim's ring: the full radius only, the stroke's already covers inside it.
            float Rim(float2 uv, float2 r)
            {
                float m = 0;
                [unroll]
                for (int i = 0; i < 16; i++)
                {
                    float a = i * 0.39269908 + 0.19634954;   // between the stroke's directions
                    m = max(m, A(uv + float2(cos(a), sin(a)) * r));
                }
                return m;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float self = A(i.uv);
                float stroke = max(self, Ring(i.uv, _Stroke.xy));
                float edge = max(stroke, Rim(i.uv, _Stroke.xy + _Edge.xy));
                // The stroke over the rim; premultiplied.
                float sa = stroke * _StrokeColor.a;
                float ea = edge * _EdgeColor.a * (1 - sa);
                fixed3 rgb = _StrokeColor.rgb * sa + _EdgeColor.rgb * ea;
                float alpha = (sa + ea) * _Alpha;
                return fixed4(rgb * _Alpha, alpha);
            }
            ENDCG
        }
    }
}
