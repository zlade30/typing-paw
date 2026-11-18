using UnityEngine;
using UnityEngine.UI;

namespace PawType
{
    /// <summary>
    /// The ribbon a coloured word drains away along: a strip following a curve from the
    /// word to its power-up key. <see cref="Tail"/> and <see cref="Head"/> say which part
    /// of the curve it covers, so it can pour out of the word, reach the key, and then
    /// leave the word and run in after it. The PawType/DrainStream shader makes it read
    /// as liquid; this only builds the shape.
    ///
    /// Tapered from <see cref="WidthFrom"/> at the word to <see cref="WidthTo"/> at the
    /// key, with rounded ends, and uv.x measured in hundreds of canvas units along it so
    /// the shader's flow keeps the same scale whatever the stream's length.
    /// </summary>
    public class DrainStream : MaskableGraphic
    {
        const int Segments = 40;

        /// <summary>The curve, in this rect's local space: start, bend, end.</summary>
        public Vector2 From, Bend, To;
        /// <summary>The stretch of the curve that is drawn, 0 at the word, 1 at the key.</summary>
        public float Tail, Head;
        public float WidthFrom = 34f, WidthTo = 14f;

        public override Texture mainTexture { get { return s_WhiteTexture; } }

        Vector2 At(float s)
        {
            float r = 1f - s;
            return r * r * From + 2f * r * s * Bend + s * s * To;
        }

        Vector2 Slope(float s)
        {
            return 2f * (1f - s) * (Bend - From) + 2f * s * (To - Bend);
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            float tail = Mathf.Clamp01(Tail), head = Mathf.Clamp01(Head);
            if (head - tail < 0.002f) return;

            // Length of the whole curve, for the flow's scale and the round ends.
            float total = 0f;
            Vector2 prev = From;
            for (int i = 1; i <= 16; i++)
            {
                Vector2 p = At(i / 16f);
                total += Vector2.Distance(prev, p);
                prev = p;
            }
            float shown = Mathf.Max(1f, total * (head - tail));

            var c = (Color32)color;
            for (int i = 0; i <= Segments; i++)
            {
                float l = i / (float)Segments;
                float s = Mathf.Lerp(tail, head, l);
                Vector2 p = At(s);
                Vector2 dir = Slope(s);
                if (dir.sqrMagnitude < 1e-6f) dir = To - From;
                dir.Normalize();
                var n = new Vector2(-dir.y, dir.x);

                float w = Mathf.Lerp(WidthFrom, WidthTo, s);
                // Round both ends: over a half-width from each end, the width follows a
                // quarter circle down to nothing.
                float capLen = w * 0.5f;
                float fromTail = l * shown, fromHead = (1f - l) * shown;
                w *= Round(fromTail / capLen) * Round(fromHead / capLen);

                float u = s * total / 100f;
                vh.AddVert(p + n * (w * 0.5f), c, new Vector4(u, 1f));
                vh.AddVert(p - n * (w * 0.5f), c, new Vector4(u, 0f));
                if (i > 0)
                {
                    int b = i * 2;
                    vh.AddTriangle(b - 2, b - 1, b);
                    vh.AddTriangle(b - 1, b + 1, b);
                }
            }
        }

        static float Round(float x)
        {
            if (x >= 1f) return 1f;
            float k = 1f - Mathf.Clamp01(x);
            return Mathf.Sqrt(Mathf.Max(0f, 1f - k * k));
        }
    }
}
