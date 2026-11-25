using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace PawType
{
    /// <summary>
    /// The only file in this feature that names <see cref="TMP_Text"/>.
    /// Everything text-bearing is created here at runtime rather than authored in the
    /// scene, because a TMP label in scene YAML must reference a font asset GUID and no
    /// font exists in this project until "Window > TextMeshPro > Import TMP Essential
    /// Resources" has been run. Created from code, TMP resolves its own default font.
    ///
    /// Also generates the one rounded-rect sprite the whole UI tints, since the project
    /// has no UI art at all. Every caller can override it with a real sprite later.
    /// </summary>
    public static class UiFactory
    {
        public const int UiLayer = 5;

        /// <summary>
        /// Loaded from Resources, so every scene picks it up with nothing to wire. Google
        /// Sans Bold, cut from the variable font on Google Fonts (OFL, licence alongside)
        /// and trimmed to Latin and common symbols. Set this before the first label is
        /// built to use a different font.
        /// </summary>
        public static string DisplayFontResourcePath = "Fonts/GoogleSans-Bold";

        /// <summary>
        /// The outline colour sampled from the Garden cozy pack's buttons — (116, 85, 115).
        /// Shared so the generated borders match the icon artwork exactly.
        /// </summary>
        public static readonly Color PackOutline = new Color(116f/255f, 85f/255f, 115f/255f, 1f);

        static Sprite _rounded;
        static Sprite _outline;
        static Sprite _orb;
        static Sprite _streak;
        static Sprite _bow;
        static Sprite _ring;
        static Texture2D _noise;
        static Sprite _claw;
        static Sprite _vignette;
        static Sprite _solid;
        static TMP_FontAsset _fontAsset;
        static bool _fontResolved;

        /// <summary>Assign before the first label is built to override the bundled font.</summary>
        public static TMP_FontAsset FontOverride { get; set; }

        /// <summary>
        /// The display font. Built at runtime from the .ttf with
        /// TMP_FontAsset.CreateFontAsset, which produces a dynamic SDF atlas that
        /// rasterises glyphs on demand — so no Font Asset Creator pass is needed and the
        /// .ttf is the only thing in version control. Null falls back to TMP's default.
        /// </summary>
        public static TMP_FontAsset DisplayFont
        {
            get
            {
                if (FontOverride != null) return FontOverride;
                if (_fontResolved) return _fontAsset;
                _fontResolved = true;

                var ttf = Resources.Load<Font>(DisplayFontResourcePath);
                if (ttf == null)
                {
                    Debug.LogWarning("[PawType] No font at Resources/" + DisplayFontResourcePath +
                                     "; falling back to TMP's default.");
                    return null;
                }
                _fontAsset = TMP_FontAsset.CreateFontAsset(ttf);
                return _fontAsset;
            }
        }

        /// <summary>
        /// A white 9-sliced rounded rectangle, generated once and cached. Tint it per use
        /// via <see cref="Image.color"/>. Static-cached so a domain reload leaks at most
        /// one small texture.
        /// </summary>
        /// <summary>
        /// A radial darkening mask: clear in the middle, opaque into the corners. Drawn
        /// Simple, never sliced — the whole point is one smooth gradient across the screen,
        /// and a 9-slice would pin the gradient into a fixed border and flat-fill the rest.
        /// </summary>
        public static Sprite Vignette(int size = 256, float clearTo = 0.42f, float reach = 1.35f)
        {
            if (_vignette != null) return _vignette;

            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                name = "PawType_Vignette"
            };
            var px = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float nx = ((x + 0.5f) / size - 0.5f) * 2f;
                    float ny = ((y + 0.5f) / size - 0.5f) * 2f;
                    float d = Mathf.Clamp01(Mathf.Sqrt(nx * nx + ny * ny) / reach);
                    float a = Mathf.Clamp01((d - clearTo) / (1f - clearTo));
                    a = a * a * (3f - 2f * a);
                    px[y * size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(a * 255f));
                }
            }
            tex.SetPixels32(px);
            tex.Apply(false, false);
            _vignette = Sprite.Create(tex, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f),
                                      100f, 0, SpriteMeshType.FullRect);
            _vignette.name = "PawType_Vignette";
            return _vignette;
        }

        public static Sprite RoundedRect(int size = 64, int radius = 20)
        {
            if (_rounded != null) return _rounded;

            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                name = "PawType_RoundedRect"
            };

            var px = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    // Signed distance to a rounded rect: measure from the pixel centre to
                    // the nearest point on the inner (un-rounded) core, then feather one
                    // pixel for anti-aliasing.
                    float pxC = x + 0.5f;
                    float pyC = y + 0.5f;
                    float cx = Mathf.Clamp(pxC, radius, size - radius);
                    float cy = Mathf.Clamp(pyC, radius, size - radius);
                    float d = Mathf.Sqrt((pxC - cx) * (pxC - cx) + (pyC - cy) * (pyC - cy));
                    float a = Mathf.Clamp01(radius - d + 0.5f);
                    px[y * size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(a * 255f));
                }
            }

            tex.SetPixels32(px);
            tex.Apply(false, false);

            _rounded = Sprite.Create(
                tex,
                new Rect(0f, 0f, size, size),
                new Vector2(0.5f, 0.5f),
                100f,
                0,
                SpriteMeshType.FullRect,
                new Vector4(radius, radius, radius, radius));
            _rounded.name = "PawType_RoundedRect";
            return _rounded;
        }

        /// <summary>
        /// A white rounded-rect outline, transparent inside — the ring only. Sliced with
        /// the same corner border as RoundedRect, so it sits exactly on top of one at any
        /// size without the corners distorting.
        /// </summary>
        public static Sprite RoundedRectOutline(int size = 64, int radius = 20, int thickness = 5)
        {
            if (_outline != null) return _outline;

            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                name = "PawType_RoundedRectOutline"
            };

            var px = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float pxC = x + 0.5f, pyC = y + 0.5f;
                    float cx = Mathf.Clamp(pxC, radius, size - radius);
                    float cy = Mathf.Clamp(pyC, radius, size - radius);
                    float d = Mathf.Sqrt((pxC - cx) * (pxC - cx) + (pyC - cy) * (pyC - cy));
                    float sd = d - radius;                                  // <0 inside the shape
                    float outer = Mathf.Clamp01(-sd + 0.5f);                // the shape itself
                    float inner = Mathf.Clamp01(-(sd + thickness) + 0.5f);  // the shape inset by thickness
                    float a = Mathf.Clamp01(outer - inner);                 // the ring between them
                    px[y * size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(a * 255f));
                }
            }

            tex.SetPixels32(px);
            tex.Apply(false, false);

            _outline = Sprite.Create(tex, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f),
                                     100f, 0, SpriteMeshType.FullRect,
                                     new Vector4(radius, radius, radius, radius));
            _outline.name = "PawType_RoundedRectOutline";
            return _outline;
        }

        /// <summary>
        /// Lays the pack's outline over an element that already has a rounded fill. A
        /// separate untinted Image rather than baking both colours into one sprite, so each
        /// element keeps its own fill colour while sharing one border.
        /// </summary>
        public static Image AddBorder(RectTransform target, int thickness = 5)
        {
            var rt = Rect(target, "Border");
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = RoundedRectOutline(64, 20, thickness);
            img.type = Image.Type.Sliced;
            img.pixelsPerUnitMultiplier = 1f;
            img.color = PackOutline;
            img.raycastTarget = false;
            return img;
        }

        /// <summary>
        /// A soft glowing disc — solid core fading to nothing at the rim. White, so a
        /// tint gives it whatever colour the power-up needs.
        /// </summary>
        static Sprite _sparkle;

        /// <summary>
        /// A four-pointed sparkle: long thin rays crossing over a soft bright core. White,
        /// so a tint sets its colour.
        /// </summary>
        public static Sprite Sparkle(int size = 64)
        {
            if (_sparkle != null) return _sparkle;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                name = "PawType_Sparkle"
            };
            var px = new Color32[size * size];
            float r = size * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = Mathf.Abs(x + 0.5f - r) / r, dy = Mathf.Abs(y + 0.5f - r) / r;
                    // Rays thin out towards their tips; the core glows round the middle.
                    float rayX = Mathf.Clamp01(1f - dx) * Mathf.Clamp01(1f - dy / Mathf.Max(0.02f, 0.16f * (1f - dx)));
                    float rayY = Mathf.Clamp01(1f - dy) * Mathf.Clamp01(1f - dx / Mathf.Max(0.02f, 0.16f * (1f - dy)));
                    float core = Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dy * dy) / 0.32f);
                    float a = Mathf.Clamp01(Mathf.Max(Mathf.Max(rayX, rayY), core * core));
                    px[y * size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(a * 255f));
                }
            }
            tex.SetPixels32(px);
            tex.Apply(false, false);
            _sparkle = Sprite.Create(tex, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f),
                                     100f, 0, SpriteMeshType.FullRect);
            _sparkle.name = "PawType_Sparkle";
            return _sparkle;
        }

        public static Sprite Orb(int size = 64)
        {
            if (_orb != null) return _orb;

            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                name = "PawType_Orb"
            };
            var px = new Color32[size * size];
            float r = size * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = x + 0.5f - r, dy = y + 0.5f - r;
                    float d = Mathf.Sqrt(dx * dx + dy * dy) / r;     // 0 centre, 1 rim
                    float a = Mathf.Clamp01((1f - d) * 2.4f);        // solid core, soft edge
                    px[y * size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(a * 255f));
                }
            }
            tex.SetPixels32(px);
            tex.Apply(false, false);

            _orb = Sprite.Create(tex, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f),
                                 100f, 0, SpriteMeshType.FullRect);
            _orb.name = "PawType_Orb";
            return _orb;
        }

        /// <summary>
        /// A wind streak: a soft horizontal smear with a blunt head on the left and a long
        /// tail trailing right, faded at both ends and across its thickness. White, so a
        /// tint sets the colour. Drawn wide and thin, then stretched per instance.
        /// </summary>
        /// <summary>
        /// Tileable fBm value noise, used as the mask the burn shader eats along.
        /// Every octave's lattice divides the texture exactly and wraps at the seam, so
        /// the texture repeats without a visible join however far the shader scales it.
        /// </summary>
        public static Texture2D Noise(int size = 256, int octaves = 4, int baseCells = 4)
        {
            if (_noise != null) return _noise;

            var acc = new float[size * size];
            float amp = 1f, norm = 0f;
            for (int oct = 0; oct < octaves; oct++)
            {
                int cells = baseCells << oct;
                if (cells > size) break;
                var lat = new float[cells * cells];
                for (int i = 0; i < lat.Length; i++) lat[i] = Hash01(i, oct * 131 + 7);

                for (int y = 0; y < size; y++)
                {
                    float fy = y * cells / (float)size;
                    int y0 = (int)fy; float ty = fy - y0;
                    ty = ty * ty * (3f - 2f * ty);
                    int y1 = (y0 + 1) % cells;
                    for (int x = 0; x < size; x++)
                    {
                        float fx = x * cells / (float)size;
                        int x0 = (int)fx; float tx = fx - x0;
                        tx = tx * tx * (3f - 2f * tx);
                        int x1 = (x0 + 1) % cells;
                        float a = Mathf.Lerp(lat[y0 * cells + x0], lat[y0 * cells + x1], tx);
                        float b = Mathf.Lerp(lat[y1 * cells + x0], lat[y1 * cells + x1], tx);
                        acc[y * size + x] += Mathf.Lerp(a, b, ty) * amp;
                    }
                }
                norm += amp;
                amp *= 0.5f;
            }

            // Mipmapped and trilinear on purpose. The burn samples this across roughly
            // three repeats over a pile only ~170 device pixels wide, so it is minified
            // about five times; without mips that minification is what makes the scorch
            // look pixelated as it comes in.
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, true)
            {
                filterMode = FilterMode.Trilinear,
                wrapMode = TextureWrapMode.Repeat,
                name = "PawType_Noise"
            };
            var px = new Color32[size * size];
            for (int i = 0; i < px.Length; i++)
            {
                byte v = (byte)Mathf.RoundToInt(Mathf.Clamp01(acc[i] / norm) * 255f);
                px[i] = new Color32(v, v, v, 255);
            }
            tex.SetPixels32(px);
            tex.Apply(true, false);
            _noise = tex;
            return _noise;
        }

        /// <summary>Deterministic 0-1 noise. Same input, same value, every run.</summary>
        public static float Hash01(int i, int salt)
        {
            float v = Mathf.Sin(i * 12.9898f + salt * 78.233f) * 43758.5453f;
            return v - Mathf.Floor(v);
        }

        public static Sprite Streak(int w = 256, int h = 32)
        {
            if (_streak != null) return _streak;

            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                name = "PawType_Streak"
            };
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++)
            {
                // Across the thickness: solid down the spine, soft at the edges.
                float v = (y + 0.5f) / h;
                float cross = 1f - Mathf.Abs(v * 2f - 1f);
                cross = Mathf.Clamp01(cross);
                cross = cross * cross * (3f - 2f * cross);

                for (int x = 0; x < w; x++)
                {
                    // Along the length: rises fast at the head, trails away slowly, so it
                    // reads as motion rather than as a bar.
                    float u = (x + 0.5f) / w;
                    float head = Mathf.Clamp01(u / 0.10f);
                    float tail = 1f - Mathf.Clamp01((u - 0.18f) / 0.82f);
                    tail = tail * tail;
                    float a = Mathf.Clamp01(head * tail) * cross;
                    px[y * w + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(a * 255f));
                }
            }
            tex.SetPixels32(px);
            tex.Apply(false, false);

            _streak = Sprite.Create(tex, new Rect(0f, 0f, w, h), new Vector2(0.5f, 0.5f),
                                    100f, 0, SpriteMeshType.FullRect);
            _streak.name = "PawType_Streak";
            return _streak;
        }

        /// <summary>
        /// A wind bow: a thin arc of a circle that tapers to nothing at both ends, like a
        /// single brush stroke curled round. Stretch it horizontally and it unspools into a
        /// trailing sweep, which is how the curl-into-streak motion is built.
        /// </summary>
        /// <summary>
        /// An open C of a ring with a fat, soft stroke: one coil of the tornado. Open on
        /// purpose — a near-closed ring looks identical however fast it spins, so the gap
        /// travelling round is what the eye actually reads as rotation. Separate from
        /// <see cref="Bow"/>, whose hairline stroke all but vanishes once a band is
        /// squashed edge-on.
        /// </summary>
        public static Sprite Ring(int size = 256, float sweepDegrees = 200f, float thickness = 9f)
        {
            if (_ring != null) return _ring;
            _ring = Arc(size, sweepDegrees, thickness, "PawType_Ring");
            return _ring;
        }

        static Sprite _fullRing;

        /// <summary>A closed ring with a soft stroke, white: the ring a pressed key sends out.</summary>
        public static Sprite FullRing()
        {
            if (_fullRing != null) return _fullRing;
            _fullRing = Arc(256, 360f, 20f, "PawType_FullRing");
            return _fullRing;
        }

        public static Sprite Bow(int size = 256, float sweepDegrees = 300f, float thickness = 3.4f)
        {
            if (_bow != null) return _bow;
            _bow = Arc(size, sweepDegrees, thickness, "PawType_Bow");
            return _bow;
        }

        /// <summary>Shared arc rasteriser: a partial ring, soft across the stroke and
        /// tapering to nothing at both ends so it reads as a brush stroke.</summary>
        static Sprite Arc(int size, float sweepDegrees, float thickness, string name)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                name = name
            };
            var px = new Color32[size * size];
            float c = size * 0.5f;
            float radius = size * 0.40f;
            float sweep = sweepDegrees * Mathf.Deg2Rad;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = x + 0.5f - c, dy = y + 0.5f - c;
                    float d = Mathf.Abs(Mathf.Sqrt(dx * dx + dy * dy) - radius);
                    if (d > thickness) { px[y * size + x] = new Color32(255, 255, 255, 0); continue; }

                    // Across the stroke: solid centre, soft shoulders.
                    float across = 1f - d / thickness;
                    across = across * across * (3f - 2f * across);

                    // Along the stroke: nothing at either end, so it reads as a brush
                    // stroke rather than a ring with two cut ends.
                    float ang = Mathf.Atan2(dy, dx);
                    if (ang < 0f) ang += Mathf.PI * 2f;
                    if (ang > sweep) { px[y * size + x] = new Color32(255, 255, 255, 0); continue; }
                    float u = ang / sweep;
                    float along = Mathf.Pow(Mathf.Sin(u * Mathf.PI), 0.55f);

                    float a = Mathf.Clamp01(across * along);
                    px[y * size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(a * 255f));
                }
            }
            tex.SetPixels32(px);
            tex.Apply(false, false);

            var sp = Sprite.Create(tex, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f),
                                   100f, 0, SpriteMeshType.FullRect);
            sp.name = name;
            return sp;
        }

        /// <summary>Bare RectTransform child, stretched to its parent by default.</summary>
        public static RectTransform Rect(RectTransform parent, string name)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = UiLayer;
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            rt.localScale = Vector3.one;
            return rt;
        }

        /// <summary>A tinted rounded panel. Pass <paramref name="sprite"/> to use real art.</summary>
        /// <summary>
        /// A soft rounded box filling its parent, reaching past it by <paramref name="pad"/>
        /// (left, bottom, right, top), drawn behind the parent's other children. For the
        /// HUD readouts, so they read over any scenery. Taps go through it.
        /// </summary>
        public static Image BoxBehind(RectTransform parent, Color color, Vector4 pad, float radius)
        {
            var box = Panel(parent, "Box", color, RoundedRect());
            box.type = Image.Type.Sliced;
            box.pixelsPerUnitMultiplier = 20f / Mathf.Max(1f, radius);
            box.raycastTarget = false;
            var rt = box.rectTransform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(-pad.x, -pad.y);
            rt.offsetMax = new Vector2(pad.z, pad.w);
            rt.SetAsFirstSibling();
            return box;
        }

        public static Image Panel(RectTransform parent, string name, Color color, Sprite sprite = null)
        {
            var rt = Rect(parent, name);
            var img = rt.gameObject.AddComponent<Image>();
            Dress(img, color, sprite);
            return img;
        }

        /// <summary>Applies a sprite + colour to an Image that already exists (scene-authored ones).</summary>
        public static void Dress(Image img, Color color, Sprite sprite = null)
        {
            img.sprite = sprite != null ? sprite : RoundedRect();
            img.type = Image.Type.Sliced;
            img.pixelsPerUnitMultiplier = 1f;
            img.color = color;
            img.raycastTarget = false;
        }

        /// <summary>A centred label filling its parent.</summary>
        public static TMP_Text Label(RectTransform parent, string name, string text, float fontSize, Color color)
        {
            var rt = Rect(parent, name);
            var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
            var f = DisplayFont;
            if (f != null) t.font = f;
            t.text = text;
            t.fontSize = fontSize;
            t.color = color;
            t.alignment = TextAlignmentOptions.Center;
            t.overflowMode = TextOverflowModes.Overflow;
            t.enableAutoSizing = false;
            t.raycastTarget = false;
            return t;
        }

        /// <summary>
        /// A pressable key. Navigation is explicitly disabled: with EventSystem navigation
        /// on, Enter/Space would otherwise fire Submit on whichever Selectable happens to be
        /// selected and trigger an arbitrary key.
        /// </summary>
        public static Button KeyButton(RectTransform parent, string name, string glyph,
                                       float fontSize, Color bg, Color fg, Sprite sprite = null)
        {
            var rt = Rect(parent, name);
            var img = rt.gameObject.AddComponent<Image>();
            Dress(img, bg, sprite);
            img.raycastTarget = true;

            var btn = rt.gameObject.AddComponent<Button>();
            btn.targetGraphic = img;
            btn.transition = Selectable.Transition.ColorTint;
            var colors = btn.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = Color.white;
            colors.pressedColor = new Color(0.82f, 0.82f, 0.82f, 1f);
            colors.selectedColor = Color.white;
            colors.fadeDuration = 0.06f;
            btn.colors = colors;
            btn.navigation = new Navigation { mode = Navigation.Mode.None };

            // No border by default — the keyboard keys are meant to read flat. Callers that
            // want one (the Retry button) call AddBorder themselves.
            Label(rt, "Label", glyph, fontSize, fg);
            return btn;
        }

        /// <summary>
        /// A button drawn entirely from artwork — the sprite already contains both the
        /// button and its icon, so there is no generated background and no tint. Uses
        /// SpriteSwap so the pressed frame is the artist's own, not a darkened copy.
        /// </summary>
        /// <summary>The card buttons' colours, from the palette sheet. Every button is the same
        /// art (Resources/Buttons/Pill*); only its face's colour changes.</summary>
        public enum Pill { Lime, Green, Sand, Yellow, Orange, Cream, Rose, Red, Purple }

        /// <summary>The face colour of each, over the art's grey shading at its bright top.</summary>
        public static Color PillColour(Pill p)
        {
            switch (p)
            {
                case Pill.Lime: return new Color(0.841f, 0.923f, 0.220f);
                case Pill.Green: return new Color(0.578f, 0.829f, 0.100f);
                case Pill.Sand: return new Color(0.964f, 0.857f, 0.740f);
                case Pill.Yellow: return new Color(0.996f, 0.869f, 0.215f);
                case Pill.Orange: return new Color(1f, 0.719f, 0.199f);
                case Pill.Cream: return new Color(0.968f, 0.893f, 0.801f);
                case Pill.Rose: return new Color(0.996f, 0.597f, 0.562f);
                case Pill.Red: return new Color(0.996f, 0.398f, 0.375f);
                default: return new Color(0.881f, 0.717f, 0.904f);
            }
        }

        /// <summary>The word's colour on a pill: a deep shade of the pill's own colour.</summary>
        public static Color PillText(Pill p)
        {
            float h, s, v;
            Color.RGBToHSV(PillColour(p), out h, out s, out v);
            return Color.HSVToRGB(h, Mathf.Min(1f, s * 1.1f + 0.15f), 0.4f);
        }

        /// <summary>
        /// A card button: the glossy pill, <paramref name="size"/> big, its face in
        /// <paramref name="colour"/>, with <paramref name="word"/> on it in a deep shade of that
        /// colour, and an icon (a Resources path) before the word if one is given. It is one
        /// art in three layers, all 9-sliced: the cream rim, the face (grey shading, tinted),
        /// and the white shine on top. The round ends keep their shape at any size: they
        /// scale with its height and only the plain middle stretches. The face darkens while
        /// held, and its <see cref="PressHold"/> says when it is held down.
        /// </summary>
        public static Button PillButton(RectTransform parent, string name, Pill colour, Vector2 size,
                                        string word, string icon, System.Action onClick)
        {
            var rt = Rect(parent, name);
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = size;
            // The art's pixels-per-unit is its own height, so one unit is the art's height;
            // this multiplier makes that the button's height.
            var canvas = parent.GetComponentInParent<Canvas>();
            float refPpu = canvas != null ? canvas.rootCanvas.referencePixelsPerUnit : 100f;
            float k = refPpu / size.y;

            var rimArt = Resources.Load<Sprite>("Buttons/PillRim");
            var faceArt = Resources.Load<Sprite>("Buttons/PillFace");
            var shineArt = Resources.Load<Sprite>("Buttons/PillShine");
            bool hasArt = rimArt != null && faceArt != null;

            var rim = rt.gameObject.AddComponent<Image>();
            rim.raycastTarget = true;
            Image face;
            if (hasArt)
            {
                rim.sprite = rimArt;
                rim.type = Image.Type.Sliced;
                rim.pixelsPerUnitMultiplier = k;
                rim.color = Color.white;
                face = Layer(rt, "Face", faceArt, k, PillColour(colour));
                if (shineArt != null) Layer(rt, "Shine", shineArt, k, Color.white);
            }
            else
            {
                rim.sprite = RoundedRect();
                rim.type = Image.Type.Sliced;
                rim.color = PillColour(colour);
                face = rim;
            }

            var btn = rt.gameObject.AddComponent<Button>();
            btn.targetGraphic = face;
            btn.navigation = new Navigation { mode = Navigation.Mode.None };
            var colors = btn.colors;
            colors.highlightedColor = colors.selectedColor = Color.white;
            colors.pressedColor = new Color(0.85f, 0.85f, 0.85f, 1f);
            // Opaque, so a button made where taps are off (the walkthrough's card between
            // showings) is never left half see-through.
            colors.disabledColor = new Color(0.8f, 0.8f, 0.8f, 1f);
            btn.colors = colors;
            if (onClick != null) btn.onClick.AddListener(delegate { onClick(); });
            GameAudio.TapOn(btn);
            rt.gameObject.AddComponent<PressHold>();

            // The word, and the icon before it, centred together on the face: a little above
            // the middle, as the pill's darker lip is along its bottom.
            var t = Label(rt, "Label", word, size.y * 0.42f, hasArt ? PillText(colour) : Color.white);
            t.fontStyle = FontStyles.Bold;
            t.textWrappingMode = TextWrappingModes.NoWrap;
            t.raycastTarget = false;
            var art = string.IsNullOrEmpty(icon) ? null : Resources.Load<Sprite>(icon);
            float iconSize = art != null ? size.y * 0.62f : 0f;
            float gap = art != null ? size.y * 0.1f : 0f;
            // Too wide for the face (its round ends kept clear): the word gets smaller.
            float room = size.x - size.y * 0.8f - iconSize - gap;
            float textW = t.GetPreferredValues(word).x;
            if (textW > room)
            {
                t.fontSize *= room / textW;
                textW = t.GetPreferredValues(word).x;
            }
            float total = iconSize + gap + textW;
            float y = size.y * 0.04f;
            var trt = t.rectTransform;
            trt.anchorMin = trt.anchorMax = trt.pivot = new Vector2(0.5f, 0.5f);
            trt.sizeDelta = new Vector2(textW + 8f, size.y);
            trt.anchoredPosition = new Vector2(-total * 0.5f + iconSize + gap + textW * 0.5f, y);
            if (art != null)
            {
                var i = Panel(rt, "Icon", Color.white, art);
                i.type = Image.Type.Simple;
                i.preserveAspect = true;
                i.raycastTarget = false;
                var irt = i.rectTransform;
                irt.anchorMin = irt.anchorMax = irt.pivot = new Vector2(0.5f, 0.5f);
                irt.sizeDelta = Vector2.one * iconSize;
                irt.anchoredPosition = new Vector2(-total * 0.5f + iconSize * 0.5f, y);
            }
            return btn;
        }

        /// <summary>One of a pill button's layers: filling it, 9-sliced at its scale, not hit.</summary>
        static Image Layer(RectTransform parent, string name, Sprite sprite, float k, Color colour)
        {
            var img = Panel(parent, name, colour, sprite);
            img.type = Image.Type.Sliced;
            img.pixelsPerUnitMultiplier = k;
            img.raycastTarget = false;
            var r = img.rectTransform;
            r.anchorMin = Vector2.zero;
            r.anchorMax = Vector2.one;
            r.offsetMin = r.offsetMax = Vector2.zero;
            return img;
        }

        public static Button ArtButton(RectTransform parent, string name, Sprite normal, Sprite pressed)
        {
            var rt = Rect(parent, name);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = normal;
            img.type = Image.Type.Simple;
            img.preserveAspect = true;
            img.raycastTarget = true;
            img.color = Color.white;   // untinted: the art is already coloured

            var btn = rt.gameObject.AddComponent<Button>();
            btn.targetGraphic = img;
            btn.transition = Selectable.Transition.SpriteSwap;
            var st = btn.spriteState;
            st.highlightedSprite = normal;
            st.selectedSprite = normal;
            st.disabledSprite = normal;
            st.pressedSprite = pressed != null ? pressed : normal;
            btn.spriteState = st;
            btn.navigation = new Navigation { mode = Navigation.Mode.None };
            return btn;
        }

        /// <summary>
        /// A key-style button with an illustration inset on it, for art that is a picture
        /// rather than finished button art. The icon keeps its own colours.
        /// </summary>
        public static Button IconButton(RectTransform parent, string name, Sprite icon,
                                        Color bg, Sprite bgSprite = null, float iconInset = 0.12f)
        {
            var rt = Rect(parent, name);
            var img = rt.gameObject.AddComponent<Image>();
            Dress(img, bg, bgSprite);
            img.raycastTarget = true;

            var btn = rt.gameObject.AddComponent<Button>();
            btn.targetGraphic = img;
            btn.transition = Selectable.Transition.ColorTint;
            var colors = btn.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = Color.white;
            colors.pressedColor = new Color(0.82f, 0.82f, 0.82f, 1f);
            colors.selectedColor = Color.white;
            // Visibly greyed while disabled, so a power-up on cooldown reads as unavailable
            // rather than simply not responding.
            colors.disabledColor = new Color(0.55f, 0.55f, 0.55f, 0.6f);
            colors.fadeDuration = 0.06f;
            btn.colors = colors;
            btn.navigation = new Navigation { mode = Navigation.Mode.None };

            var irt = Rect(rt, "Icon");
            irt.anchorMin = new Vector2(iconInset, iconInset);
            irt.anchorMax = new Vector2(1f - iconInset, 1f - iconInset);
            irt.offsetMin = Vector2.zero;
            irt.offsetMax = Vector2.zero;
            var iimg = irt.gameObject.AddComponent<Image>();
            iimg.sprite = icon;
            iimg.type = Image.Type.Simple;
            iimg.preserveAspect = true;
            iimg.raycastTarget = false;
            return btn;
        }

        /// <summary>Loads a sprite from Resources, warning rather than failing silently.</summary>
        public static Sprite LoadIcon(string resourcePath, Sprite fallback = null)
        {
            var s = Resources.Load<Sprite>(resourcePath);
            if (s != null) return s;
            // A caller that brought its own art meant it; only a genuinely missing icon
            // with nothing to fall back on is worth a warning.
            if (fallback == null) Debug.LogWarning("[PawType] No sprite at Resources/" + resourcePath);
            return fallback;
        }

        /// <summary>
        /// Three tapered claw strokes: the Slash power-up key's fallback, used only if
        /// Resources/PowerUps/Slash (the sword art) is missing.
        /// </summary>
        /// <summary>
        /// A plain opaque square. Used as the shape of a stencil Mask, where RoundedRect
        /// would round the corners of the cut.
        /// </summary>
        public static Sprite SolidRect()
        {
            if (_solid != null) return _solid;
            var tex = new Texture2D(4, 4, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                name = "PawType_Solid"
            };
            var px = new Color32[16];
            for (int i = 0; i < px.Length; i++) px[i] = new Color32(255, 255, 255, 255);
            tex.SetPixels32(px);
            tex.Apply(false, false);
            _solid = Sprite.Create(tex, new Rect(0f, 0f, 4f, 4f), new Vector2(0.5f, 0.5f),
                                   100f, 0, SpriteMeshType.FullRect);
            _solid.name = "PawType_Solid";
            return _solid;
        }

        public static Sprite ClawSlash(int size = 128)
        {
            if (_claw != null) return _claw;

            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                name = "PawType_ClawSlash"
            };
            var px = new Color32[size * size];

            float c = size * 0.5f;
            // Direction of the swipe, and the perpendicular the three strokes sit along.
            Vector2 dir = new Vector2(0.66f, 0.75f).normalized;
            Vector2 nrm = new Vector2(-dir.y, dir.x);
            float[] offs = { -size * 0.21f, 0f, size * 0.21f };
            float[] half = { size * 0.27f, size * 0.34f, size * 0.26f };
            float thick = size * 0.045f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float a = 0f;
                    Vector2 pnt = new Vector2(x + 0.5f - c, y + 0.5f - c);
                    for (int k = 0; k < 3; k++)
                    {
                        Vector2 mid = nrm * offs[k];
                        Vector2 rel = pnt - mid;
                        float along = Vector2.Dot(rel, dir);
                        if (Mathf.Abs(along) > half[k]) continue;
                        float across = Mathf.Abs(Vector2.Dot(rel, nrm));

                        // Tapered to a point at both ends, so it reads as a claw mark
                        // rather than a capsule.
                        float u = along / half[k];
                        float w = thick * Mathf.Pow(1f - u * u, 0.65f);
                        if (w <= 0.01f || across > w) continue;

                        float e = 1f - across / w;
                        a = Mathf.Max(a, e * e * (3f - 2f * e));
                    }
                    px[y * size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(Mathf.Clamp01(a) * 255f));
                }
            }

            tex.SetPixels32(px);
            tex.Apply(false, false);
            _claw = Sprite.Create(tex, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f),
                                  100f, 0, SpriteMeshType.FullRect);
            _claw.name = "PawType_ClawSlash";
            return _claw;
        }

        /// <summary>Width the text wants, valid immediately after assigning .text.</summary>
        public static float PreferredWidth(TMP_Text t)
        {
            return t.GetPreferredValues().x;
        }

        /// <summary>
        /// Sets a label to <paramref name="maxSize"/>, shrinking it only as far as it takes
        /// to fit its rect's width, never below <paramref name="minSize"/>. Width only, on
        /// purpose: TMP's own auto-size also fits the line's height, and a rounded display
        /// font's line is far taller than its digits, so it shrank big numbers for room
        /// they did not need. Call after setting the text.
        /// </summary>
        /// <summary>
        /// Lets a label shrink, down to <paramref name="minSize"/>, whenever its text would
        /// not fit its box, keeping <paramref name="sideMargin"/> clear at either end so it
        /// never runs up against its neighbours. Its size as set is the most it grows to.
        /// TextMeshPro refits it each time the text changes, so a long number set later
        /// still fits.
        /// </summary>
        public static void ShrinkToFit(TMP_Text t, float minSize, float sideMargin = 0f)
        {
            if (t == null) return;
            t.enableAutoSizing = true;
            t.fontSizeMax = t.fontSize;
            t.fontSizeMin = Mathf.Min(minSize, t.fontSize);
            var m = t.margin;
            t.margin = new Vector4(sideMargin, m.y, sideMargin, m.w);
        }

        public static void FitWidth(TMP_Text t, float maxSize, float minSize)
        {
            if (t == null) return;
            t.fontSize = maxSize;
            float room = t.rectTransform.rect.width;
            if (room <= 1f) return;                     // not laid out yet; next set fixes it
            float want = t.GetPreferredValues(t.text).x;
            if (want > room) t.fontSize = Mathf.Max(minSize, maxSize * room / want);
        }

        /// <summary>
        /// True when TMP can actually render. False means the user has not run
        /// "Window > TextMeshPro > Import TMP Essential Resources" and every label in the
        /// game will be invisible — worth saying out loud rather than shipping a blank screen.
        /// </summary>
        public static bool WarnIfTmpMissing()
        {
            if (TMP_Settings.instance != null && TMP_Settings.defaultFontAsset != null) return true;
            Debug.LogError(
                "[PawType] TextMeshPro has no default font asset, so no text will render. " +
                "Run: Window > TextMeshPro > Import TMP Essential Resources.");
            return false;
        }
    }
}
