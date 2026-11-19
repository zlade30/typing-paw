using UnityEngine;

namespace PawType
{
    /// <summary>
    /// Shapes the level-clear card draws itself rather than taking from the card art: a
    /// rounded play triangle for the CONTINUE button. Drawn once from a signed distance,
    /// so its edges come out anti-aliased at any size, and kept.
    /// </summary>
    public static class CardArt
    {
        static Sprite _triangle;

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
    }
}
