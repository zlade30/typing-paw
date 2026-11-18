// The stream a coloured word drains away in, from the word to its power-up key.
//
// DrainStream builds the ribbon: a strip along a curve, already tapered and capped,
// with uv.x running along it in hundreds of canvas units and uv.y across it. This
// makes it read as liquid rather than as a painted band: two layers of noise scroll
// along it towards the key, the edges are ragged where the noise is low and wobble as
// it moves, the rim is darker than the middle, and a highlight streaks along one side.
//
// Built on UI/Default for the same reason as CampFire: Canvas geometry comes from
// CanvasRenderer and expects the UI stencil and clip plumbing below. Premultiplied out.
Shader "PawType/DrainStream"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _NoiseTex ("Flow Noise", 2D) = "gray" {}

        // Noise repeats per hundred canvas units along the stream, and how fast it runs.
        _FlowScale ("Flow Scale", Float) = 1.6
        _FlowSpeed ("Flow Speed", Float) = 2.6
        // How far into the stream its ragged edge can bite, as a share of half its width.
        _EdgeWobble ("Edge Wobble", Range(0,0.8)) = 0.45
        _EdgeSoft ("Edge Softness", Range(0.02,0.5)) = 0.14
        _RimDark ("Rim Darkening", Range(0,0.8)) = 0.35
        _Highlight ("Highlight", Range(0,1)) = 0.6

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
            #pragma target 2.0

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
            float _FlowScale;
            float _FlowSpeed;
            float _EdgeWobble;
            float _EdgeSoft;
            float _RimDark;
            float _Highlight;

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

            fixed4 frag(v2f IN) : SV_Target
            {
                float along = IN.texcoord.x;
                float side = IN.texcoord.y * 2.0 - 1.0;      // -1 .. 1 across
                float across = abs(side);
                float t = _Time.y * _FlowSpeed;

                // Two layers running at different rates, so the pattern churns as it
                // moves instead of sliding along as one rigid texture.
                float n1 = tex2D(_NoiseTex, float2(along * _FlowScale - t, IN.texcoord.y * 0.35)).r;
                float n2 = tex2D(_NoiseTex, float2(along * _FlowScale * 2.3 - t * 1.6 + 0.37,
                                                   IN.texcoord.y * 0.6 + 0.21)).r;

                // The ragged edge: low noise bites into the stream, high noise lets it
                // run to its full width.
                float edgeAt = 1.0 - _EdgeWobble * saturate(1.0 - (n1 * 1.3 + n2 * 0.4));
                float body = 1.0 - smoothstep(edgeAt - _EdgeSoft, edgeAt, across);

                // Darker at the rim than through the middle, and a light streak along the
                // upper side that breaks up as the noise passes.
                float3 rgb = IN.color.rgb * (1.0 - _RimDark * smoothstep(0.25, 1.0, across));
                float streak = 1.0 - smoothstep(0.0, 0.32, abs(side - 0.35));
                streak *= smoothstep(0.35, 0.75, n2);
                rgb = lerp(rgb, float3(1.0, 1.0, 1.0), streak * _Highlight);

                float a = body * IN.color.a;

                #ifdef UNITY_UI_CLIP_RECT
                a *= UnityGet2DClipping(IN.worldPosition.xy, _ClipRect);
                #endif

                clip(a - 0.002);
                return fixed4(rgb * a, a);
            }
        ENDCG
        }
    }
}
