using System.Collections.Generic;
using UnityEngine;

namespace PawType
{
    /// <summary>
    /// The keyboard's drawn parts: a raised keycap (a face sitting on a darker lip, with a
    /// soft shadow under it) and the shift and backspace icons. Drawn once per colour set
    /// from signed distances, so edges are anti-aliased, and kept.
    /// </summary>
    public static class KeyArt
    {
        /// <summary>Texels per UI unit. A 100-PPU canvas reads 200 PPU as 2 texels a unit.</summary>
        const float TexelsPerUnit = 2f;
        /// <summary>The shadow's drop below the lip, in units.</summary>
        public const float ShadowUnits = 2f;

        static readonly Dictionary<string, Sprite> _caps = new Dictionary<string, Sprite>();
        static Sprite _shift, _backspace;

        /// <summary>
        /// How far up from a cap's bottom edge its face starts: the lip plus the shadow.
        /// Labels and icons centre on the face, above this.
        /// </summary>
        public static float FaceInset(float lipUnits) { return lipUnits + ShadowUnits; }

        /// <summary>
        /// A 9-sliced raised keycap. <paramref name="faceTop"/> to <paramref name="face"/> is
        /// the face's gradient, top to bottom; <paramref name="lip"/> is the band of side
        /// showing under it. The face has a light line along its top and bottom edges, the
        /// way a rounded cap catches light.
        /// </summary>
        public static Sprite KeyCap(Color faceTop, Color face, Color lip, float lipUnits, float radiusUnits)
        {
            string id = ColorUtility.ToHtmlStringRGBA(faceTop) + ColorUtility.ToHtmlStringRGBA(face) +
                        ColorUtility.ToHtmlStringRGBA(lip) + lipUnits.ToString("F2") + radiusUnits.ToString("F2");
            Sprite cached;
            if (_caps.TryGetValue(id, out cached) && cached != null) return cached;

            int r = Mathf.Max(4, Mathf.RoundToInt(radiusUnits * TexelsPerUnit));
            int l = Mathf.Max(1, Mathf.RoundToInt(lipUnits * TexelsPerUnit));
            int s = Mathf.RoundToInt(ShadowUnits * TexelsPerUnit);
            int bl = r + 2, bt = r + 2, bb = r + l + s + 2;       // slice borders
            int w = 2 * bl + 8, h = bt + bb + 24;

            var rimTop = Color.Lerp(faceTop, Color.white, 0.45f);
            var rimBottom = Color.Lerp(faceTop, Color.white, 0.3f);
            var shadow = new Color(lip.r * 0.7f, lip.g * 0.7f, lip.b * 0.7f, 1f);
            float faceY0 = s + l;                                  // y-up: face bottom edge
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    var p = new Vector2(x + 0.5f, y + 0.5f);
                    float dShadow = Box(p, 0f, 0f, w, h - s, r);
                    float dLip = Box(p, 0f, s, w, h, r);
                    float dFace = Box(p, 0f, faceY0, w, h, r);

                    var c = Color.clear;
                    c = CardArt.Over(c, shadow, 0.35f * Mathf.Clamp01(0.5f - dShadow / 3f));
                    c = CardArt.Over(c, lip, CardArt.Cov(dLip));
                    float t = Mathf.Clamp01((p.y - faceY0) / (h - faceY0));
                    var fc = Color.Lerp(face, faceTop, t);
                    // Light lines just inside the face's edge: top and bottom halves only.
                    float edge = Mathf.Clamp01(1f - (-dFace - 1f) / 2.5f);
                    if (p.y > h - r) fc = Color.Lerp(fc, rimTop, edge);
                    else if (p.y < faceY0 + r) fc = Color.Lerp(fc, rimBottom, edge);
                    c = CardArt.Over(c, fc, CardArt.Cov(dFace));
                    px[y * w + x] = c;
                }

            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                name = "PawType_KeyCap"
            };
            tex.SetPixels32(px);
            tex.Apply(false, true);
            var sp = Sprite.Create(tex, new Rect(0f, 0f, w, h), new Vector2(0.5f, 0.5f),
                                   100f * TexelsPerUnit, 0, SpriteMeshType.FullRect,
                                   new Vector4(bl, bb, bl, bt));
            sp.name = "PawType_KeyCap";
            _caps[id] = sp;
            return sp;
        }

        /// <summary>A rounded up-arrow, white, for Shift.</summary>
        public static Sprite ShiftArrow()
        {
            if (_shift != null) return _shift;
            const int n = 64;
            var pts = new[] { new Vector2(32f, 57f), new Vector2(57f, 32f), new Vector2(43f, 32f),
                              new Vector2(43f, 9f), new Vector2(21f, 9f), new Vector2(21f, 32f),
                              new Vector2(7f, 32f) };
            var px = new Color32[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float d = CardArt.Polygon(new Vector2(x + 0.5f, y + 0.5f), pts) - 3f;
                    px[y * n + x] = new Color(1f, 1f, 1f, CardArt.Cov(d));
                }
            return _shift = Make(px, n, n, "PawType_ShiftArrow");
        }

        /// <summary>A backspace key outline with an X in it, white.</summary>
        public static Sprite Backspace()
        {
            if (_backspace != null) return _backspace;
            const int w = 72, h = 56;
            var pts = new[] { new Vector2(8f, 28f), new Vector2(26f, 48f), new Vector2(64f, 48f),
                              new Vector2(64f, 8f), new Vector2(26f, 8f) };
            var c0 = new Vector2(44f, 28f);
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    var p = new Vector2(x + 0.5f, y + 0.5f);
                    float outline = Mathf.Abs(CardArt.Polygon(p, pts) - 2f) - 3.5f;
                    float cross = Mathf.Min(Segment(p, c0 + new Vector2(-8f, -8f), c0 + new Vector2(8f, 8f)),
                                            Segment(p, c0 + new Vector2(-8f, 8f), c0 + new Vector2(8f, -8f))) - 3.5f;
                    px[y * w + x] = new Color(1f, 1f, 1f, CardArt.Cov(Mathf.Min(outline, cross)));
                }
            return _backspace = Make(px, w, h, "PawType_Backspace");
        }

        /// <summary>Signed distance to a rounded box spanning (x0,y0)-(x1,y1).</summary>
        static float Box(Vector2 p, float x0, float y0, float x1, float y1, float r)
        {
            var c = new Vector2((x0 + x1) * 0.5f, (y0 + y1) * 0.5f);
            var half = new Vector2((x1 - x0) * 0.5f - r, (y1 - y0) * 0.5f - r);
            var q = new Vector2(Mathf.Abs(p.x - c.x) - half.x, Mathf.Abs(p.y - c.y) - half.y);
            return new Vector2(Mathf.Max(q.x, 0f), Mathf.Max(q.y, 0f)).magnitude
                   + Mathf.Min(Mathf.Max(q.x, q.y), 0f) - r;
        }

        static float Segment(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 ab = b - a;
            float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
            return Vector2.Distance(p, a + ab * t);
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
