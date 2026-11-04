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

        static Sprite _rounded;

        /// <summary>
        /// A white 9-sliced rounded rectangle, generated once and cached. Tint it per use
        /// via <see cref="Image.color"/>. Static-cached so a domain reload leaks at most
        /// one small texture.
        /// </summary>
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

            Label(rt, "Label", glyph, fontSize, fg);
            return btn;
        }

        /// <summary>Width the text wants, valid immediately after assigning .text.</summary>
        public static float PreferredWidth(TMP_Text t)
        {
            return t.GetPreferredValues().x;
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
