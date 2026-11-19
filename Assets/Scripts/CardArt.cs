using UnityEngine;

namespace PawType
{
    /// <summary>
    /// The level-clear card's art, drawn once in code: an arched green ribbon with folded,
    /// notched tails, a gold star, a plain circle and a play triangle. Each shape is a
    /// signed distance, so edges and outlines come out anti-aliased at any size, and each
    /// sprite is made on first use and kept.
    /// </summary>
    public static class CardArt
    {
        static Sprite _circle, _star, _ribbon, _triangle;

        // ---- the ribbon's geometry, in its texture's pixels -------------------------
        public const int RibbonW = 1024, RibbonH = 280;
        const float RibbonCx = 512f, ArcCy = -1700f, ArcOuter = 1930f, ArcInner = 1810f;
        const float BandHalfSpan = 360f;     // how far either side of the middle the band runs

        /// <summary>
        /// The radius of the band's centre line, as a share of the ribbon sprite's width,
        /// so text can be bent to follow it at whatever size the sprite is drawn.
        /// </summary>
        public static float RibbonCurve { get { return (ArcOuter + ArcInner) * 0.5f / RibbonW; } }

        /// <summary>Where the band's centre line crosses the middle, as a share of height.</summary>
        public static float RibbonMidline
        {
            get { return (ArcCy + (ArcOuter + ArcInner) * 0.5f) / RibbonH; }
        }

        public static Sprite Circle()
        {
            if (_circle != null) return _circle;
            const int n = 128;
            var px = new Color32[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float d = Mathf.Sqrt(Sq(x + 0.5f - n * 0.5f) + Sq(y + 0.5f - n * 0.5f)) - (n * 0.5f - 1f);
                    px[y * n + x] = new Color32(255, 255, 255, A(Cover(d)));
                }
            return _circle = Make(px, n, n, "PawType_Circle");
        }

        /// <summary>A rounded five-point star: orange rim, gold body, a pale inner star.</summary>
        public static Sprite Star()
        {
            if (_star != null) return _star;
            const int n = 256;
            var rim = new Color(0.90f, 0.55f, 0.07f, 1f);
            var body = new Color(1.00f, 0.76f, 0.12f, 1f);
            var inner = new Color(1.00f, 0.90f, 0.55f, 1f);
            var px = new Color32[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    var p = new Vector2(x + 0.5f - n * 0.5f, y + 0.5f - n * 0.5f - 4f);
                    float d = StarSdf(p, 112f, 0.52f) - 14f;
                    float di = StarSdf(p - new Vector2(0f, 6f), 58f, 0.52f) - 12f;
                    var c = Layer(Color.clear, rim, Cover(d));
                    c = Layer(c, body, Cover(d + 9f));
                    c = Layer(c, inner, Cover(di));
                    px[y * n + x] = c;
                }
            return _star = Make(px, n, n, "PawType_Star");
        }

        /// <summary>A rounded play triangle pointing right, white.</summary>
        public static Sprite Triangle()
        {
            if (_triangle != null) return _triangle;
            const int n = 64;
            var pts = new[] { new Vector2(14f, 8f), new Vector2(56f, 32f), new Vector2(14f, 56f) };
            var px = new Color32[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float d = Polygon(new Vector2(x + 0.5f, y + 0.5f), pts);
                    px[y * n + x] = new Color32(255, 255, 255, A(Cover(d)));
                }
            return _triangle = Make(px, n, n, "PawType_Triangle");
        }

        /// <summary>
        /// The banner: an arched band, lighter along its top, with a darker tail folded
        /// behind each end, notched at the tip, all with a deep green outline.
        /// </summary>
        public static Sprite Ribbon()
        {
            if (_ribbon != null) return _ribbon;
            int w = RibbonW, h = RibbonH;
            var outline = new Color(0.33f, 0.56f, 0.17f, 1f);
            var band = new Color(0.62f, 0.81f, 0.33f, 1f);
            var shine = new Color(0.78f, 0.90f, 0.50f, 1f);
            var shade = new Color(0.51f, 0.72f, 0.25f, 1f);
            var tail = new Color(0.50f, 0.72f, 0.25f, 1f);
            var fold = new Color(0.36f, 0.58f, 0.18f, 1f);
            const float edge = 6f;

            // The band's ends, where the tails and folds tuck in under it.
            float endBottomY = Mathf.Sqrt(Sq(ArcInner) - Sq(BandHalfSpan)) + ArcCy;
            float x0 = RibbonCx - BandHalfSpan;
            float tailTop = endBottomY + 58f, tailBottom = endBottomY - 56f;
            var leftTail = new[]
            {
                new Vector2(x0 + 60f, tailTop), new Vector2(18f, tailTop),
                new Vector2(70f, (tailTop + tailBottom) * 0.5f), new Vector2(18f, tailBottom),
                new Vector2(x0 + 60f, tailBottom)
            };
            var leftFold = new[]
            {
                new Vector2(x0 + 4f, endBottomY + 30f), new Vector2(x0 + 60f, endBottomY + 30f),
                new Vector2(x0 + 60f, tailBottom)
            };
            var rightTail = Mirror(leftTail);
            var rightFold = Mirror(leftFold);

            float thetaMax = Mathf.Asin(BandHalfSpan / ArcOuter);
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    var p = new Vector2(x + 0.5f, y + 0.5f);
                    var c = Color.clear;

                    float dt = Mathf.Min(Polygon(p, leftTail), Polygon(p, rightTail)) - 4f;
                    c = Outlined(c, tail, outline, dt, edge);
                    float df = Mathf.Min(Polygon(p, leftFold), Polygon(p, rightFold)) - 2f;
                    c = Layer(c, fold, Cover(df));

                    // The band: an annulus sector, cut off square at its ends along the
                    // radius, so its ends meet the folds cleanly.
                    var q = new Vector2(p.x - RibbonCx, p.y - ArcCy);
                    float r = q.magnitude;
                    float theta = Mathf.Abs(Mathf.Atan2(q.x, q.y));
                    float dRad = Mathf.Abs(r - (ArcOuter + ArcInner) * 0.5f) - (ArcOuter - ArcInner) * 0.5f;
                    float dAng = r * Mathf.Sin(Mathf.Min(theta - thetaMax, 0.5f));
                    float db = Mathf.Max(dRad, dAng) - 6f;
                    c = Outlined(c, band, outline, db, edge);
                    // A pale stripe along its top and a shade along its bottom, inside the
                    // outline, so it reads as a curved band rather than a flat strip.
                    float inside = Cover(db + edge);
                    float top = Cover(Mathf.Abs(r - (ArcOuter - 26f)) - 10f) * inside;
                    float bottom = Cover(Mathf.Abs(r - (ArcInner + 20f)) - 10f) * inside;
                    c = Layer(c, shine, top * 0.9f);
                    c = Layer(c, shade, bottom * 0.7f);

                    px[y * w + x] = c;
                }
            return _ribbon = Make(px, w, h, "PawType_Ribbon");
        }

        // ---- distance helpers ---------------------------------------------------------

        static Vector2[] Mirror(Vector2[] pts)
        {
            var m = new Vector2[pts.Length];
            for (int i = 0; i < pts.Length; i++) m[i] = new Vector2(RibbonW - pts[i].x, pts[i].y);
            return m;
        }

        /// <summary>Signed distance to a simple polygon: negative inside.</summary>
        static float Polygon(Vector2 p, Vector2[] v)
        {
            float d = Vector2.SqrMagnitude(p - v[0]);
            float s = 1f;
            for (int i = 0, j = v.Length - 1; i < v.Length; j = i, i++)
            {
                Vector2 e = v[j] - v[i], w = p - v[i];
                Vector2 b = w - e * Mathf.Clamp01(Vector2.Dot(w, e) / Vector2.Dot(e, e));
                d = Mathf.Min(d, Vector2.Dot(b, b));
                bool c1 = p.y >= v[i].y, c2 = p.y < v[j].y, c3 = e.x * w.y > e.y * w.x;
                if ((c1 && c2 && c3) || (!c1 && !c2 && !c3)) s = -s;
            }
            return s * Mathf.Sqrt(d);
        }

        /// <summary>Signed distance to a five-point star of outer radius r.</summary>
        static float StarSdf(Vector2 p, float r, float innerRatio)
        {
            var pts = new Vector2[10];
            for (int i = 0; i < 10; i++)
            {
                float a = Mathf.PI * 0.5f + i * Mathf.PI / 5f;
                float rr = (i & 1) == 0 ? r : r * innerRatio;
                pts[i] = new Vector2(Mathf.Cos(a) * rr, Mathf.Sin(a) * rr);
            }
            return Polygon(p, pts);
        }

        static float Cover(float d) { return Mathf.Clamp01(0.5f - d); }
        static float Sq(float v) { return v * v; }
        static byte A(float a) { return (byte)Mathf.RoundToInt(Mathf.Clamp01(a) * 255f); }

        /// <summary>Paints <paramref name="c"/> over <paramref name="under"/> at coverage a.</summary>
        static Color Layer(Color under, Color c, float a)
        {
            float outA = a + under.a * (1f - a);
            if (outA <= 1e-5f) return Color.clear;
            var rgb = ((Vector4)c * a + (Vector4)under * under.a * (1f - a)) / outA;
            return new Color(rgb.x, rgb.y, rgb.z, outA);
        }

        /// <summary>A shape of distance d, its fill ringed by an outline <paramref name="w"/> wide.</summary>
        static Color Outlined(Color under, Color fill, Color line, float d, float w)
        {
            var inner = Color.Lerp(line, fill, Cover(d + w));
            return Layer(under, inner, Cover(d));
        }

        static Sprite Make(Color32[] px, int w, int h, string name)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                name = name
            };
            tex.SetPixels32(px);
            tex.Apply(false, true);
            var sp = Sprite.Create(tex, new Rect(0f, 0f, w, h), new Vector2(0.5f, 0.5f), 100f,
                                   0, SpriteMeshType.FullRect);
            sp.name = name;
            return sp;
        }
    }
}
