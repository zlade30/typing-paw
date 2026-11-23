using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PawType
{
    /// <summary>
    /// What a keyboard theme's keys give off when pressed. Set per theme in the shop
    /// catalog. The numbers are saved, so add new styles at the end only.
    /// </summary>
    public enum KeyPressStyle
    {
        Sparkles,       // gold and theme-coloured four-pointed sparkles
        Paws,           // paw prints stepping out, with a few gold sparkles
        FireAndIce,     // embers rising and ice shards falling
        Leaves,         // green leaves fluttering down
        AutumnLeaves,   // orange, red and yellow leaves fluttering down
        Bubbles,        // bubbles wobbling up
        Stars,          // five-pointed stars twinkling out
        Petals,         // blossom petals drifting down
        Snow,           // snowflakes drifting down
        Stardust,       // streaks of starlight shooting out
        Splash,         // water droplets splashing up and falling
        Confetti,       // candy confetti flipping down, and hearts
    }

    /// <summary>
    /// The bursts a keyboard's pressed keys give off: a ring spreading from the key, and
    /// pieces flying out in the theme's style (see <see cref="KeyPressStyle"/>), each with
    /// its own shape, colours and way of moving. Pooled; driven by the keyboard's Update.
    /// </summary>
    public class KeyPressFx
    {
        /// <summary>The keyboard's own tuning, over every style.</summary>
        public struct Tuning
        {
            public float Amount, Size, Reach, Duration, RingAlpha;
        }

        // One kind of piece in a style.
        class Piece
        {
            public Func<Sprite> Sprite;
            public Color[] Colors;          // a clear one means the theme's colour
            public int Count = 5;
            public float Size = 40f, SizeJitter = 0.3f;
            public float Speed = 400f, Drag = 6f;   // canvas units a second; slowing per second
            public Vector2 Gravity;                 // canvas units a second, each second (up is +)
            public float Aim = 90f, Spread = 360f;  // the way they fly out, in degrees
            public float Sway, SwayRate = 5f;       // side to side
            public float Spin = 200f;               // degrees a second, either way
            public float FlipRate;                  // turning over, like a leaf or confetti
            public bool Twinkle;
            public bool AlongPath;                  // faces the way it flies
            public float Stretch = 1f;              // width over height
            public bool FaceOut;                    // faces away from the key, and stays so
            public float Life = 0.45f, EndScale = 0.5f, FadeFrom = 0.55f;
        }

        class Bit
        {
            public RectTransform Rt;
            public Image Img;
            public Piece Kind;
            public Vector2 Pos, Vel;
            public float Size, Phase, Spin, Turn, Life;
            public Color Color;
        }

        class Burst
        {
            public RectTransform Root;
            public Image Ring;
            public Bit[] Bits;
            public float KeyWidth, Life, Age = 99f;
        }

        const int MaxBursts = 8;
        const float RingLife = 0.42f;

        readonly RectTransform _layer;
        readonly Piece[] _style;
        readonly Color _theme;
        readonly Color[] _colors;
        readonly Tuning _tune;
        readonly List<Burst> _bursts = new List<Burst>();

        /// <param name="layer">Where the bursts are drawn: over the keys, hung from the top left like them.</param>
        /// <param name="theme">The theme's colour: the ring's, and the pieces' where their style says so.</param>
        /// <param name="colors">Colours for every piece instead of the style's own; empty for its own.</param>
        public KeyPressFx(RectTransform layer, KeyPressStyle style, Color theme, Color[] colors, Tuning tune)
        {
            _layer = layer;
            _style = StyleFor(style);
            _theme = theme;
            _colors = colors != null && colors.Length > 0 ? colors : null;
            _tune = tune;
        }

        /// <summary>A burst from a key centred here, this big.</summary>
        public void Play(Vector2 at, float keyWidth)
        {
            var b = NextBurst();
            b.Root.anchoredPosition = at;
            b.KeyWidth = keyWidth;
            b.Life = RingLife * _tune.Duration;
            int at0 = 0;
            foreach (var kind in _style)
            {
                int n = CountOf(kind);
                for (int j = 0; j < n; j++)
                {
                    var bit = b.Bits[at0 + j];
                    float angle = kind.Aim + ((j + UnityEngine.Random.value * 0.8f) / n - 0.5f) * kind.Spread;
                    var dir = new Vector2(Mathf.Cos(angle * Mathf.Deg2Rad), Mathf.Sin(angle * Mathf.Deg2Rad));
                    bit.Pos = dir * keyWidth * 0.15f;
                    bit.Vel = dir * kind.Speed * _tune.Reach * UnityEngine.Random.Range(0.7f, 1.1f);
                    bit.Size = kind.Size * _tune.Size * (1f + (UnityEngine.Random.value * 2f - 1f) * kind.SizeJitter);
                    bit.Phase = UnityEngine.Random.value * Mathf.PI * 2f;
                    bit.Spin = UnityEngine.Random.Range(-1f, 1f) * kind.Spin;
                    bit.Turn = kind.FaceOut ? angle - 90f : UnityEngine.Random.value * 360f;
                    bit.Life = kind.Life * _tune.Duration * UnityEngine.Random.Range(0.85f, 1.1f);
                    var palette = _colors ?? kind.Colors;
                    var c = palette[UnityEngine.Random.Range(0, palette.Length)];
                    bit.Color = c.a <= 0f ? _theme : c;
                    b.Life = Mathf.Max(b.Life, bit.Life);
                }
                at0 += n;
            }
            b.Age = 0f;
            b.Root.gameObject.SetActive(true);
            b.Root.SetAsLastSibling();
            Step(b, 0f);
        }

        /// <summary>Moves every burst on; the keyboard calls it each frame.</summary>
        public void Update(float dt)
        {
            for (int i = 0; i < _bursts.Count; i++)
            {
                var b = _bursts[i];
                if (b.Age >= b.Life) continue;
                b.Age += dt;
                Step(b, dt);
            }
        }

        int CountOf(Piece kind)
        {
            return Mathf.Max(0, Mathf.RoundToInt(kind.Count * _tune.Amount));
        }

        Burst NextBurst()
        {
            Burst oldest = null;
            foreach (var b in _bursts)
            {
                if (b.Age >= b.Life) return b;
                if (oldest == null || b.Age > oldest.Age) oldest = b;
            }
            if (_bursts.Count >= MaxBursts && oldest != null) return oldest;

            var nb = new Burst();
            nb.Root = UiFactory.Rect(_layer, "Burst");
            nb.Root.anchorMin = nb.Root.anchorMax = new Vector2(0f, 1f);
            nb.Root.sizeDelta = Vector2.zero;
            nb.Ring = Picture(nb.Root, "Ring", UiFactory.FullRing());
            var bits = new List<Bit>();
            foreach (var kind in _style)
            {
                int n = CountOf(kind);
                for (int j = 0; j < n; j++)
                {
                    var img = Picture(nb.Root, "Piece", kind.Sprite());
                    bits.Add(new Bit { Img = img, Rt = img.rectTransform, Kind = kind });
                }
            }
            nb.Bits = bits.ToArray();
            _bursts.Add(nb);
            return nb;
        }

        static Image Picture(RectTransform parent, string name, Sprite sprite)
        {
            var img = UiFactory.Panel(parent, name, Color.white, sprite);
            img.type = Image.Type.Simple;
            img.raycastTarget = false;
            img.rectTransform.anchorMin = img.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            return img;
        }

        void Step(Burst b, float dt)
        {
            if (b.Age >= b.Life) { b.Root.gameObject.SetActive(false); return; }

            float rk = Mathf.Clamp01(b.Age / (RingLife * _tune.Duration));
            float ease = 1f - (1f - rk) * (1f - rk);
            float ring = b.KeyWidth * Mathf.Lerp(0.7f, 1.7f, ease);
            b.Ring.rectTransform.sizeDelta = new Vector2(ring, ring);
            var rc = _theme;
            rc.a = _tune.RingAlpha * (1f - rk);
            b.Ring.color = rc;

            foreach (var bit in b.Bits)
            {
                var kind = bit.Kind;
                if (b.Age >= bit.Life)
                {
                    if (bit.Img.enabled) bit.Img.enabled = false;
                    continue;
                }
                if (!bit.Img.enabled) bit.Img.enabled = true;

                bit.Vel += kind.Gravity * _tune.Reach * dt;
                bit.Vel *= Mathf.Exp(-kind.Drag * dt);
                bit.Pos += bit.Vel * dt;

                float k = b.Age / bit.Life;
                float pop = k < 0.12f ? EaseOutBack(k / 0.12f) : 1f;
                float scale = pop * Mathf.Lerp(1f, kind.EndScale, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.12f, 1f, k)));
                float size = bit.Size * scale;
                bit.Rt.sizeDelta = new Vector2(size * kind.Stretch, size);

                float sway = kind.Sway * Mathf.Sin(bit.Phase + b.Age * kind.SwayRate);
                bit.Rt.anchoredPosition = bit.Pos + new Vector2(sway, 0f);

                float turn = kind.AlongPath
                    ? Mathf.Atan2(bit.Vel.y, bit.Vel.x) * Mathf.Rad2Deg
                    : bit.Turn + bit.Spin * b.Age;
                bit.Rt.localRotation = Quaternion.Euler(0f, 0f, turn);
                float flip = kind.FlipRate > 0f ? Mathf.Cos(bit.Phase + b.Age * kind.FlipRate) : 1f;
                bit.Rt.localScale = new Vector3(flip, 1f, 1f);

                float a = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(kind.FadeFrom, 1f, k));
                if (kind.Twinkle) a *= 0.55f + 0.45f * Mathf.Sin(bit.Phase * 3f + b.Age * 28f);
                var c = bit.Color;
                c.a *= a;
                bit.Img.color = c;
            }
        }

        static float EaseOutBack(float x)
        {
            const float c1 = 1.70158f, c3 = c1 + 1f;
            float t = x - 1f;
            return 1f + c3 * t * t * t + c1 * t * t;
        }

        // ------------------------------------------------------------------ the styles

        static readonly Color Theme = Color.clear;
        static readonly Color Gold = new Color(1f, 0.82f, 0.25f, 1f);
        static readonly Color White = Color.white;

        static Color C(float r, float g, float b) { return new Color(r, g, b, 1f); }

        static Piece[] StyleFor(KeyPressStyle style)
        {
            switch (style)
            {
                case KeyPressStyle.Paws:
                    return new[]
                    {
                        new Piece { Sprite = PressShapes.Paw, Colors = new[] { C(0.5f, 0.3f, 0.15f), Theme },
                                    Count = 4, Size = 50f, SizeJitter = 0.15f, Speed = 340f, Drag = 5.5f,
                                    FaceOut = true, Spin = 0f, Life = 0.65f, EndScale = 0.85f, FadeFrom = 0.5f },
                        new Piece { Sprite = () => UiFactory.Sparkle(), Colors = new[] { Gold },
                                    Count = 3, Size = 38f, Speed = 260f, Drag = 5f, Spin = 240f,
                                    Life = 0.45f, EndScale = 0.3f },
                    };
                case KeyPressStyle.FireAndIce:
                    return new[]
                    {
                        new Piece { Sprite = PressShapes.Glow,
                                    Colors = new[] { C(1f, 0.5f, 0.05f), C(1f, 0.75f, 0.15f), C(0.95f, 0.3f, 0.02f) },
                                    Count = 6, Size = 64f, SizeJitter = 0.35f, Speed = 260f, Drag = 4f,
                                    Gravity = new Vector2(0f, 420f), Aim = 90f, Spread = 200f,
                                    Sway = 14f, SwayRate = 11f, Spin = 0f, Twinkle = true,
                                    Life = 0.65f, EndScale = 0.25f },
                        new Piece { Sprite = PressShapes.Shard,
                                    Colors = new[] { C(0.45f, 0.8f, 1f), C(0.8f, 0.94f, 1f), C(0.25f, 0.6f, 1f) },
                                    Count = 4, Size = 46f, SizeJitter = 0.3f, Speed = 320f, Drag = 5f,
                                    Gravity = new Vector2(0f, -320f), Spin = 320f,
                                    Life = 0.6f, EndScale = 0.6f },
                    };
                case KeyPressStyle.Leaves:
                case KeyPressStyle.AutumnLeaves:
                    var leafColors = style == KeyPressStyle.Leaves
                        ? new[] { C(0.33f, 0.62f, 0.18f), C(0.52f, 0.76f, 0.24f), C(0.22f, 0.46f, 0.14f) }
                        : new[] { C(0.93f, 0.45f, 0.1f), C(0.82f, 0.24f, 0.08f), C(0.96f, 0.72f, 0.2f), C(0.6f, 0.32f, 0.12f) };
                    return new[]
                    {
                        new Piece { Sprite = PressShapes.Leaf, Colors = leafColors,
                                    Count = 5, Size = 56f, SizeJitter = 0.25f, Speed = 300f, Drag = 5f,
                                    Gravity = new Vector2(0f, -170f), Aim = 90f, Spread = 260f,
                                    Sway = 26f, SwayRate = 6f, Spin = 140f, FlipRate = 9f,
                                    Life = 0.85f, EndScale = 0.9f, FadeFrom = 0.6f },
                    };
                case KeyPressStyle.Bubbles:
                    return new[]
                    {
                        new Piece { Sprite = PressShapes.Bubble,
                                    Colors = new[] { White, C(0.62f, 0.9f, 1f), C(0.35f, 0.78f, 1f) },
                                    Count = 6, Size = 48f, SizeJitter = 0.5f, Speed = 210f, Drag = 4f,
                                    Gravity = new Vector2(0f, 280f), Aim = 90f, Spread = 220f,
                                    Sway = 10f, SwayRate = 13f, Spin = 0f,
                                    Life = 0.8f, EndScale = 1.15f, FadeFrom = 0.8f },
                    };
                case KeyPressStyle.Stars:
                    return new[]
                    {
                        new Piece { Sprite = PressShapes.Star,
                                    Colors = new[] { C(1f, 0.76f, 0.15f), C(1f, 0.88f, 0.4f), C(1f, 0.65f, 0.1f) },
                                    Count = 5, Size = 54f, SizeJitter = 0.4f, Speed = 380f, Drag = 5.5f,
                                    Spin = 110f, Twinkle = true, Life = 0.65f, EndScale = 0.45f },
                        new Piece { Sprite = () => UiFactory.Sparkle(), Colors = new[] { White, C(1f, 0.85f, 0.35f) },
                                    Count = 3, Size = 36f, Speed = 240f, Drag = 5f, Spin = 200f,
                                    Twinkle = true, Life = 0.5f, EndScale = 0.3f },
                    };
                case KeyPressStyle.Petals:
                    return new[]
                    {
                        new Piece { Sprite = PressShapes.Petal,
                                    Colors = new[] { C(0.96f, 0.46f, 0.66f), C(1f, 0.62f, 0.78f), C(0.86f, 0.3f, 0.54f) },
                                    Count = 6, Size = 46f, SizeJitter = 0.3f, Speed = 280f, Drag = 4.5f,
                                    Gravity = new Vector2(0f, -150f), Aim = 90f, Spread = 260f,
                                    Sway = 30f, SwayRate = 4.5f, Spin = 170f, FlipRate = 7f,
                                    Life = 0.9f, EndScale = 0.9f, FadeFrom = 0.6f },
                    };
                case KeyPressStyle.Snow:
                    return new[]
                    {
                        new Piece { Sprite = PressShapes.Snowflake,
                                    Colors = new[] { C(0.42f, 0.62f, 0.9f), C(0.62f, 0.8f, 1f), C(0.15f, 0.45f, 0.88f) },
                                    Count = 6, Size = 46f, SizeJitter = 0.45f, Speed = 240f, Drag = 4f,
                                    Gravity = new Vector2(0f, -130f), Aim = 90f, Spread = 280f,
                                    Sway = 20f, SwayRate = 3.5f, Spin = 70f,
                                    Life = 0.95f, EndScale = 0.8f, FadeFrom = 0.6f },
                    };
                case KeyPressStyle.Stardust:
                    return new[]
                    {
                        new Piece { Sprite = PressShapes.Glow,
                                    Colors = new[] { C(0.3f, 0.9f, 1f), C(0.85f, 0.45f, 1f), C(1f, 0.85f, 0.35f) },
                                    Count = 7, Size = 28f, SizeJitter = 0.35f, Speed = 700f, Drag = 5.5f,
                                    AlongPath = true, Stretch = 3f, Life = 0.5f, EndScale = 0.4f },
                        new Piece { Sprite = () => UiFactory.Sparkle(), Colors = new[] { C(0.3f, 0.9f, 1f), C(0.85f, 0.45f, 1f) },
                                    Count = 3, Size = 44f, Speed = 280f, Drag = 5f, Spin = 200f,
                                    Twinkle = true, Life = 0.55f, EndScale = 0.3f },
                    };
                case KeyPressStyle.Splash:
                    return new[]
                    {
                        new Piece { Sprite = PressShapes.Drop,
                                    Colors = new[] { C(0f, 0.6f, 0.7f), C(0.25f, 0.78f, 0.86f), C(0.55f, 0.9f, 0.95f) },
                                    Count = 7, Size = 40f, SizeJitter = 0.4f, Speed = 560f, Drag = 1.5f,
                                    Gravity = new Vector2(0f, -1700f), Aim = 90f, Spread = 130f,
                                    AlongPath = true, Stretch = 1f, Life = 0.6f, EndScale = 0.7f, FadeFrom = 0.6f },
                    };
                case KeyPressStyle.Confetti:
                    return new[]
                    {
                        new Piece { Sprite = PressShapes.Confetti,
                                    Colors = new[] { C(1f, 0.42f, 0.68f), C(0.4f, 0.86f, 0.72f), C(1f, 0.84f, 0.28f),
                                                     C(0.68f, 0.52f, 1f), C(0.42f, 0.72f, 1f) },
                                    Count = 7, Size = 38f, SizeJitter = 0.25f, Speed = 430f, Drag = 4f,
                                    Gravity = new Vector2(0f, -520f), Aim = 90f, Spread = 230f,
                                    Sway = 12f, SwayRate = 7f, Spin = 420f, FlipRate = 14f,
                                    Life = 0.8f, EndScale = 1f, FadeFrom = 0.65f },
                        new Piece { Sprite = PressShapes.Heart, Colors = new[] { C(1f, 0.42f, 0.68f), C(1f, 0.62f, 0.8f) },
                                    Count = 2, Size = 48f, SizeJitter = 0.2f, Speed = 230f, Drag = 5f,
                                    Gravity = new Vector2(0f, 120f), Aim = 90f, Spread = 160f,
                                    Spin = 40f, Life = 0.7f, EndScale = 0.8f },
                    };
                default:
                    return new[]
                    {
                        new Piece { Sprite = () => UiFactory.Sparkle(), Colors = new[] { Gold, Theme },
                                    Count = 6, Size = 46f, SizeJitter = 0.3f, Speed = 420f, Drag = 6f,
                                    Spin = 240f, Life = 0.42f, EndScale = 0.4f },
                    };
            }
        }
    }

    /// <summary>
    /// Small shapes drawn once in code (white, so they can be any colour): the key-press
    /// pieces, and the music note on the Keyboard Sounds tab.
    /// Each is a shape's distance field, smoothed over a pixel at its edge.
    /// </summary>
    public static class PressShapes
    {
        const int Size = 96;
        static readonly Dictionary<string, Sprite> Made = new Dictionary<string, Sprite>();

        public static Sprite Paw()
        {
            return Make("Paw", (p, px) =>
            {
                float d = Ellipse(p, new Vector2(0f, -0.32f), new Vector2(0.46f, 0.38f));
                d = Mathf.Min(d, Circle(p, new Vector2(-0.62f, 0.2f), 0.19f));
                d = Mathf.Min(d, Circle(p, new Vector2(-0.23f, 0.56f), 0.2f));
                d = Mathf.Min(d, Circle(p, new Vector2(0.23f, 0.56f), 0.2f));
                d = Mathf.Min(d, Circle(p, new Vector2(0.62f, 0.2f), 0.19f));
                return Fill(d, px);
            });
        }

        public static Sprite Glow()
        {
            return Make("Glow", (p, px) =>
            {
                float r = p.magnitude;
                float soft = Mathf.Pow(Mathf.Clamp01(1f - r), 1.2f);
                float core = Mathf.Clamp01((0.5f - r) / 0.12f);
                return Mathf.Clamp01(Mathf.Max(soft, core));
            });
        }

        public static Sprite Shard()
        {
            return Make("Shard", (p, px) =>
            {
                float d = (Mathf.Abs(p.x) / 0.36f + Mathf.Abs(p.y) / 0.95f - 1f) * 0.33f;
                // One face lit, one in shade.
                return Fill(d, px) * (p.x < 0f ? 1f : 0.72f);
            });
        }

        public static Sprite Leaf()
        {
            return Make("Leaf", (p, px) =>
            {
                var q = p - new Vector2(0f, 0.08f);
                float d = Mathf.Max(Circle(q, new Vector2(0.45f, 0f), 0.95f), Circle(q, new Vector2(-0.45f, 0f), 0.95f));
                d = Mathf.Min(d, Segment(p, new Vector2(0f, -0.7f), new Vector2(0f, -0.98f)) - 0.05f);
                float a = Fill(d, px);
                // The midrib, a little see-through.
                if (Mathf.Abs(p.x) < 0.035f && p.y > -0.6f && p.y < 0.75f) a *= 0.55f;
                return a;
            });
        }

        public static Sprite Bubble()
        {
            return Make("Bubble", (p, px) =>
            {
                float r = p.magnitude;
                float rim = Fill(Mathf.Abs(r - 0.8f) - 0.1f, px);
                float inside = r < 0.8f ? 0.25f : 0f;
                float shine = Fill(Ellipse(p, new Vector2(-0.34f, 0.36f), new Vector2(0.2f, 0.13f)), px);
                return Mathf.Max(rim, Mathf.Max(inside, shine));
            });
        }

        public static Sprite Star()
        {
            return Make("Star", (p, px) => Fill(Star5(p + new Vector2(0f, 0.08f), 0.92f, 0.45f) - 0.04f, px));
        }

        public static Sprite Petal()
        {
            return Make("Petal", (p, px) =>
            {
                // An egg, narrow at the bottom, with a notch at its top.
                float t = 0.5f + 0.5f * Mathf.Clamp01((p.y + 0.88f) / 1.76f);
                float d = (new Vector2(p.x / (0.66f * t), p.y / 0.9f).magnitude - 1f) * 0.45f;
                d = Mathf.Max(d, -(Circle(p, new Vector2(0f, 0.98f), 0.24f)));
                return Fill(d, px);
            });
        }

        public static Sprite Snowflake()
        {
            return Make("Snowflake", (p, px) =>
            {
                float d = Circle(p, Vector2.zero, 0.16f);
                for (int i = 0; i < 6; i++)
                {
                    float a = i * Mathf.PI / 3f + Mathf.PI / 2f;
                    var dir = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                    d = Mathf.Min(d, Segment(p, Vector2.zero, dir * 0.88f) - 0.075f);
                    var m = dir * 0.52f;
                    for (int s = -1; s <= 1; s += 2)
                    {
                        float b = a + s * 0.9f;
                        var bd = new Vector2(Mathf.Cos(b), Mathf.Sin(b));
                        d = Mathf.Min(d, Segment(p, m, m + bd * 0.28f) - 0.06f);
                    }
                }
                return Fill(d, px);
            });
        }

        /// <summary>A drop flying right: round at its front, its tail trailing left.</summary>
        public static Sprite Drop()
        {
            return Make("Drop", (p, px) =>
            {
                float d = Circle(p, new Vector2(0.32f, 0f), 0.55f);
                if (p.x > -0.95f && p.x < 0.32f)
                {
                    float w = 0.55f * Mathf.Pow((p.x + 0.95f) / 1.27f, 1.25f);
                    d = Mathf.Min(d, (Mathf.Abs(p.y) - w) * 0.8f);
                }
                return Fill(d, px);
            });
        }

        public static Sprite Confetti()
        {
            return Make("Confetti", (p, px) =>
            {
                var b = new Vector2(0.3f, 0.62f);
                var q = new Vector2(Mathf.Abs(p.x) - b.x, Mathf.Abs(p.y) - b.y);
                float d = new Vector2(Mathf.Max(q.x, 0f), Mathf.Max(q.y, 0f)).magnitude
                          + Mathf.Min(Mathf.Max(q.x, q.y), 0f) - 0.08f;
                return Fill(d, px);
            });
        }

        public static Sprite Heart()
        {
            return Make("Heart", (p, px) =>
            {
                var h = p * 0.62f + new Vector2(0f, 0.55f);
                h.x = Mathf.Abs(h.x);
                float d;
                if (h.y + h.x > 1f)
                    d = (h - new Vector2(0.25f, 0.75f)).magnitude - Mathf.Sqrt(2f) / 4f;
                else
                {
                    float m = 0.5f * Mathf.Max(h.x + h.y, 0f);
                    d = Mathf.Sqrt(Mathf.Min((h - new Vector2(0f, 1f)).sqrMagnitude, (h - new Vector2(m, m)).sqrMagnitude))
                        * Mathf.Sign(h.x - h.y);
                }
                return Fill(d / 0.62f, px);
            });
        }

        /// <summary>A music note (♪): a round head, its stem, and a flag.</summary>
        public static Sprite MusicNote()
        {
            return Make("MusicNote", (p, px) =>
            {
                // The head, tilted, low on the left.
                var q = p - new Vector2(-0.22f, -0.58f);
                float c = Mathf.Cos(0.38f), sn = Mathf.Sin(0.38f);
                q = new Vector2(c * q.x + sn * q.y, -sn * q.x + c * q.y);
                float d = Ellipse(q, Vector2.zero, new Vector2(0.34f, 0.25f));
                // The stem up from its right side, and the flag curling off the top.
                d = Mathf.Min(d, Segment(p, new Vector2(0.09f, -0.5f), new Vector2(0.09f, 0.82f)) - 0.08f);
                d = Mathf.Min(d, Segment(p, new Vector2(0.09f, 0.82f), new Vector2(0.42f, 0.46f)) - 0.08f);
                d = Mathf.Min(d, Segment(p, new Vector2(0.42f, 0.46f), new Vector2(0.38f, 0.14f)) - 0.07f);
                return Fill(d, px);
            });
        }

        // ------------------------------------------------------------------ drawing

        static Sprite Make(string name, Func<Vector2, float, float> alpha)
        {
            Sprite s;
            if (Made.TryGetValue(name, out s) && s != null) return s;
            var tex = new Texture2D(Size, Size, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                name = "PawType_Press" + name
            };
            var px = new Color32[Size * Size];
            float pixel = 2f / Size;
            for (int y = 0; y < Size; y++)
            {
                for (int x = 0; x < Size; x++)
                {
                    var p = new Vector2((x + 0.5f) * pixel - 1f, (y + 0.5f) * pixel - 1f);
                    float a = Mathf.Clamp01(alpha(p, pixel));
                    px[y * Size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(a * 255f));
                }
            }
            tex.SetPixels32(px);
            tex.Apply(false, false);
            s = Sprite.Create(tex, new Rect(0f, 0f, Size, Size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
            s.name = "PawType_Press" + name;
            Made[name] = s;
            return s;
        }

        static float Fill(float d, float pixel)
        {
            return Mathf.Clamp01(0.5f - d / pixel);
        }

        static float Circle(Vector2 p, Vector2 c, float r)
        {
            return (p - c).magnitude - r;
        }

        static float Ellipse(Vector2 p, Vector2 c, Vector2 r)
        {
            var q = p - c;
            return (new Vector2(q.x / r.x, q.y / r.y).magnitude - 1f) * Mathf.Min(r.x, r.y);
        }

        static float Segment(Vector2 p, Vector2 a, Vector2 b)
        {
            var pa = p - a;
            var ba = b - a;
            float h = Mathf.Clamp01(Vector2.Dot(pa, ba) / Vector2.Dot(ba, ba));
            return (pa - ba * h).magnitude;
        }

        /// <summary>A five-pointed star, point up: r its reach, rf how deep its dips (Inigo Quilez's).</summary>
        static float Star5(Vector2 p, float r, float rf)
        {
            var k1 = new Vector2(0.809016994375f, -0.587785252292f);
            var k2 = new Vector2(-k1.x, k1.y);
            p.x = Mathf.Abs(p.x);
            p -= 2f * Mathf.Max(Vector2.Dot(k1, p), 0f) * k1;
            p -= 2f * Mathf.Max(Vector2.Dot(k2, p), 0f) * k2;
            p.x = Mathf.Abs(p.x);
            p.y -= r;
            var ba = rf * new Vector2(-k1.y, k1.x) - new Vector2(0f, 1f);
            float h = Mathf.Clamp(Vector2.Dot(p, ba) / Vector2.Dot(ba, ba), 0f, r);
            return (p - ba * h).magnitude * Mathf.Sign(p.y * ba.x - p.x * ba.y);
        }
    }
}
