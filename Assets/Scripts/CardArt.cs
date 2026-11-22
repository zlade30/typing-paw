using UnityEngine;

namespace PawType
{
    /// <summary>
    /// Shapes the level-clear card draws itself rather than taking from the card art: a
    /// rounded play triangle for the CONTINUE button, and a target with an arrow in it
    /// for the Accuracy tile. Drawn once from signed distances, so their edges come out
    /// anti-aliased at any size, and kept.
    /// </summary>
    public static class CardArt
    {
        static Sprite _triangle, _target, _coin, _disc, _paw, _check, _sheen;


        /// <summary>
        /// A white disc that fades out towards its edge: tinted, the soft colour behind an
        /// animal on its shop card. Stretch it to an ellipse with its rect.
        /// </summary>
        public static Sprite SoftDisc()
        {
            if (_disc != null) return _disc;
            const int n = 128;
            var px = new Color32[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float r = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(64f, 64f)) / 64f;
                    float a = Mathf.Clamp01((1f - r) / 0.45f);
                    a = a * a * (3f - 2f * a);
                    px[y * n + x] = new Color(1f, 1f, 1f, a);
                }
            return _disc = Make(px, n, "PawType_SoftDisc");
        }

        /// <summary>
        /// The shine on a pane of glass, white: bright in the top-left, ending in a soft
        /// diagonal edge a little under halfway down, with a faint second streak below it.
        /// Tint and stretch it over a card; mask it to the card's shape.
        /// </summary>
        public static Sprite GlassSheen()
        {
            if (_sheen != null) return _sheen;
            const int n = 128;
            var px = new Color32[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float u = (x + 0.5f) / n, down = 1f - (y + 0.5f) / n;
                    float t = down + 0.32f * u;                       // the slant of the edge
                    float main = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.40f, 0.47f, t));
                    main *= Mathf.Lerp(1f, 0.55f, Mathf.Clamp01(t / 0.45f));  // brightest at the top
                    float streak = Mathf.Clamp01(1f - Mathf.Abs(t - 0.56f) / 0.025f) * 0.45f;
                    float a = Mathf.Clamp01(main + streak);
                    px[y * n + x] = new Color(1f, 1f, 1f, a);
                }
            return _sheen = Make(px, n, "PawType_GlassSheen");
        }

        /// <summary>A paw print, white: an animal's place on a card until its art exists.</summary>
        public static Sprite Paw()
        {
            if (_paw != null) return _paw;
            const int n = 128;
            var px = new Color32[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    var p = new Vector2(x + 0.5f, y + 0.5f);
                    // The pad: an ellipse a little wider than tall, low in the middle.
                    var q = new Vector2((p.x - 64f) / 1.2f, p.y - 42f);
                    float pad = q.magnitude - 26f;
                    float toes = Mathf.Min(
                        Mathf.Min(Vector2.Distance(p, new Vector2(26f, 74f)), Vector2.Distance(p, new Vector2(50f, 96f))),
                        Mathf.Min(Vector2.Distance(p, new Vector2(78f, 96f)), Vector2.Distance(p, new Vector2(102f, 74f)))) - 14f;
                    px[y * n + x] = new Color(1f, 1f, 1f, Cov(Mathf.Min(pad, toes)));
                }
            return _paw = Make(px, n, "PawType_Paw");
        }

        /// <summary>A green disc in a white ring with a white tick: the chosen card's badge.</summary>
        public static Sprite CheckBadge()
        {
            if (_check != null) return _check;
            const int n = 96;
            var ring = Color.white;
            var green = new Color(0.40f, 0.72f, 0.20f, 1f);
            var greenLow = new Color(0.30f, 0.60f, 0.13f, 1f);
            var c0 = new Vector2(48f, 48f);
            var px = new Color32[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    var p = new Vector2(x + 0.5f, y + 0.5f);
                    float r = Vector2.Distance(p, c0);
                    var c = Color.clear;
                    c = Over(c, ring, Cov(r - 45f));
                    c = Over(c, Color.Lerp(greenLow, green, Mathf.Clamp01((p.y - 14f) / 68f)), Cov(r - 38f));
                    // The tick, y up: down to its corner, then up to the right.
                    float tick = Mathf.Min(Segment(p, new Vector2(29f, 50f), new Vector2(43f, 35f)),
                                           Segment(p, new Vector2(43f, 35f), new Vector2(68f, 62f))) - 6f;
                    c = Over(c, Color.white, Cov(tick));
                    px[y * n + x] = c;
                }
            return _check = Make(px, n, "PawType_CheckBadge");
        }

        static float Segment(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 ab = b - a;
            float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
            return Vector2.Distance(p, a + ab * t);
        }

        /// <summary>Deep amber, for a coin count beside the coin: readable on cream.</summary>
        public static readonly Color CoinTextColor = new Color(0.80f, 0.47f, 0.04f, 1f);

        /// <summary>
        /// A gold coin with a paw stamped in it: a darker rim, a raised face, a shine on
        /// its upper left. The shop's currency, drawn rather than imported.
        /// </summary>
        public static Sprite Coin()
        {
            if (_coin != null) return _coin;
            const int n = 96;
            var rim = new Color(0.86f, 0.55f, 0.08f, 1f);
            var face = new Color(1f, 0.80f, 0.22f, 1f);
            var faceLow = new Color(0.98f, 0.70f, 0.14f, 1f);
            var paw = new Color(0.88f, 0.58f, 0.10f, 1f);
            var c0 = new Vector2(48f, 48f);
            var px = new Color32[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    var p = new Vector2(x + 0.5f, y + 0.5f);
                    float r = Vector2.Distance(p, c0);
                    var c = Color.clear;
                    c = Over(c, rim, Cov(r - 45f));
                    c = Over(c, Color.Lerp(faceLow, face, Mathf.Clamp01((p.y - 10f) / 76f)), Cov(r - 37f));
                    // The paw: a pad and four toes, stamped a shade darker.
                    float pad = Vector2.Distance(new Vector2((p.x - 48f) / 1.25f + 48f, p.y), new Vector2(48f, 38f)) - 11f;
                    float toes = Mathf.Min(
                        Mathf.Min(Vector2.Distance(p, new Vector2(32f, 55f)), Vector2.Distance(p, new Vector2(43f, 62f))),
                        Mathf.Min(Vector2.Distance(p, new Vector2(54f, 62f)), Vector2.Distance(p, new Vector2(65f, 55f)))) - 6f;
                    c = Over(c, paw, Cov(Mathf.Min(pad, toes)));
                    // Shine, upper left.
                    float shine = Vector2.Distance(p, new Vector2(33f, 66f)) - 7f;
                    c = Over(c, new Color(1f, 1f, 1f, 0.55f), Cov(shine) * Cov(r - 37f));
                    px[y * n + x] = c;
                }
            return _coin = Make(px, n, "PawType_Coin");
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
                    byte a = (byte)Mathf.RoundToInt(Mathf.Clamp01(0.5f - d) * 255f);
                    px[y * n + x] = new Color32(255, 255, 255, a);
                }
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                name = "PawType_Triangle"
            };
            tex.SetPixels32(px);
            tex.Apply(false, true);
            _triangle = Sprite.Create(tex, new Rect(0f, 0f, n, n), new Vector2(0.5f, 0.5f), 100f,
                                      0, SpriteMeshType.FullRect);
            _triangle.name = "PawType_Triangle";
            return _triangle;
        }

        /// <summary>
        /// A red and white target with an arrow stuck in its middle, flights up to the
        /// right -- the Accuracy tile's icon, drawn to sit with the card art's soft style.
        /// </summary>
        public static Sprite Target()
        {
            if (_target != null) return _target;
            const int n = 160;
            var red = new Color(0.93f, 0.30f, 0.30f, 1f);
            var redDark = new Color(0.78f, 0.20f, 0.22f, 1f);
            var white = new Color(1f, 0.97f, 0.93f, 1f);
            var shaft = new Color(0.45f, 0.30f, 0.24f, 1f);
            var c0 = new Vector2(72f, 72f);
            var px = new Color32[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    var p = new Vector2(x + 0.5f, y + 0.5f);
                    float r = Vector2.Distance(p, c0);
                    var c = Color.clear;
                    c = Over(c, redDark, Cov(r - 64f));
                    c = Over(c, red, Cov(r - 59f));
                    c = Over(c, white, Cov(r - 46f));
                    c = Over(c, red, Cov(r - 34f));
                    c = Over(c, white, Cov(r - 22f));
                    c = Over(c, red, Cov(r - 11f));

                    // The arrow: a shaft from the middle out to the upper right, and its
                    // flights, two red vanes either side of the shaft's end.
                    Vector2 a = c0, b = new Vector2(138f, 138f);
                    Vector2 ab = b - a, ap = p - a;
                    float t = Mathf.Clamp01(Vector2.Dot(ap, ab) / ab.sqrMagnitude);
                    float ds = Vector2.Distance(p, a + ab * t) - 4.5f;
                    c = Over(c, shaft, Cov(ds));
                    var tail = new Vector2(138f, 138f);
                    var vane1 = new[] { tail + new Vector2(-24f, -6f), tail + new Vector2(-4f, -4f),
                                        tail + new Vector2(10f, -20f), tail + new Vector2(-12f, -24f) };
                    var vane2 = new[] { tail + new Vector2(-6f, -24f), tail + new Vector2(-4f, -4f),
                                        tail + new Vector2(-20f, 10f), tail + new Vector2(-24f, -12f) };
                    float dv = Mathf.Min(Polygon(p, vane1), Polygon(p, vane2)) - 3f;
                    c = Over(c, red, Cov(dv));
                    px[y * n + x] = c;
                }
            return _target = Make(px, n, "PawType_Target");
        }

        internal static float Cov(float d) { return Mathf.Clamp01(0.5f - d); }

        internal static Color Over(Color under, Color c, float a)
        {
            float outA = a + under.a * (1f - a);
            if (outA <= 1e-5f) return Color.clear;
            var rgb = ((Vector4)c * a + (Vector4)under * under.a * (1f - a)) / outA;
            return new Color(rgb.x, rgb.y, rgb.z, outA);
        }

        static Sprite Make(Color32[] px, int n, string name)
        {
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                name = name
            };
            tex.SetPixels32(px);
            tex.Apply(false, true);
            var sp = Sprite.Create(tex, new Rect(0f, 0f, n, n), new Vector2(0.5f, 0.5f), 100f,
                                   0, SpriteMeshType.FullRect);
            sp.name = name;
            return sp;
        }

        /// <summary>Signed distance to a simple polygon: negative inside.</summary>
        internal static float Polygon(Vector2 p, Vector2[] v)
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
    }
}
