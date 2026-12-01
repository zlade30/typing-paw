using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PawType
{
    /// <summary>
    /// What a power-up does and how to use it, opened by tapping its pill in the game. In
    /// Settings' dress (<see cref="SettingsModal.Look"/>): the cream card and the green
    /// ribbon with the power-up's word on it; under it, its picture beside "Type FREEZE",
    /// what it does, how to use it, how many there are and where more come from. The X, a
    /// tap off the card or Android's Back closes it. The game pauses while it shows, so it
    /// runs on unscaled time.
    /// </summary>
    public class PowerUpInfoModal : MonoBehaviour
    {
        /// <summary>Everything the card says about one power-up.</summary>
        public struct Info
        {
            public string Word;         // what is typed: "freeze"
            public Sprite Icon;
            public Color Colour;        // the power-up's own colour, for its word
            public string Does;         // what it does, in a sentence
            public string MoreFrom;     // where more come from, in a sentence
            public int Charges;
            public bool Unlimited;
        }

        /// <summary>True while one is showing.</summary>
        public static bool IsOpen { get; private set; }

        const float CardW = 640f, CardH = 820f;
        // The X's size, and how far its middle sits above the card's bottom edge (as on
        // Settings: clear of the grass in the card art's corners).
        const float CloseSize = 72f, CloseAbove = 95f;

        SettingsModal.Look _look;
        Info _info;
        RectTransform _card;
        Image _dim;
        float _age;
        Action _closed;

        /// <summary>Opens the card over <paramref name="canvas"/>; <paramref name="closed"/>
        /// hears when it is closed.</summary>
        public static PowerUpInfoModal Open(RectTransform canvas, SettingsModal.Look look, Info info,
                                            Action closed = null)
        {
            if (canvas == null) return null;
            var dim = UiFactory.Panel(canvas, "PowerUpInfoModal", look.dim, UiFactory.SolidRect());
            dim.raycastTarget = true;
            var rt = dim.rectTransform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            rt.SetAsLastSibling();
            // Over everything, the keyboard's own canvas included, and taking every tap.
            var own = dim.gameObject.AddComponent<Canvas>();
            own.overrideSorting = true;
            own.sortingOrder = 500;
            dim.gameObject.AddComponent<GraphicRaycaster>();

            var m = dim.gameObject.AddComponent<PowerUpInfoModal>();
            m._look = look;
            m._info = info;
            m._dim = dim;
            m._closed = closed;
            m.Build();
            IsOpen = true;
            m.Step(0f);
            return m;
        }

        public void Close()
        {
            if (this == null) return;
            IsOpen = false;
            Destroy(gameObject);
        }

        void OnDestroy()
        {
            IsOpen = false;
            var c = _closed;
            _closed = null;
            if (c != null) c();
        }

        void Build()
        {
            var look = _look;
            var info = _info;
            var root = (RectTransform)transform;
            var dimButton = gameObject.AddComponent<Button>();
            dimButton.transition = Selectable.Transition.None;
            dimButton.navigation = new Navigation { mode = Navigation.Mode.None };
            dimButton.onClick.AddListener(Close);

            _card = UiFactory.Rect(root, "Card");
            Centre(_card, new Vector2(CardW, CardH), Vector2.zero);
            Image body;
            if (look.card != null)
            {
                body = UiFactory.Panel(_card, "Body", look.tint, look.card);
                body.type = Image.Type.Sliced;
            }
            else
            {
                body = UiFactory.Panel(_card, "Body", look.tint);
                body.pixelsPerUnitMultiplier = 20f / 40f;
            }
            body.raycastTarget = true;     // a tap on the card itself does not close it
            Centre(body.rectTransform, new Vector2(CardW, CardH), Vector2.zero);

            // The ribbon across the top, the power-up's word bent along it.
            string word = (info.Word ?? "").ToUpperInvariant();
            const float ribbonW = 600f;
            float ribbonH = look.ribbon != null ? ribbonW * look.ribbon.rect.height / look.ribbon.rect.width : 170f;
            RectTransform ribbonRt = _card;
            if (look.ribbon != null)
            {
                var ribbon = UiFactory.Panel(_card, "Ribbon", Color.white, look.ribbon);
                ribbon.type = Image.Type.Simple;
                ribbon.raycastTarget = false;
                ribbonRt = ribbon.rectTransform;
                Centre(ribbonRt, new Vector2(ribbonW, ribbonH), new Vector2(0f, CardH * 0.5f - 73f));
            }
            var titleRt = UiFactory.Rect(ribbonRt, "Title");
            titleRt.anchorMin = new Vector2(0f, 0.66f);
            titleRt.anchorMax = new Vector2(1f, 0.66f);
            titleRt.sizeDelta = new Vector2(0f, 100f);
            var title = UiFactory.Label(titleRt, "Label", "POWER-UP", 56f, Color.white);
            UiFactory.ShrinkToFit(title, 28f, 60f);
            title.fontStyle = FontStyles.Bold;
            title.textWrappingMode = TextWrappingModes.NoWrap;
            title.outlineWidth = 0.22f;
            title.outlineColor = look.titleRim;
            title.gameObject.AddComponent<CurvedText>().radius = 2.05f * ribbonW;

            // Its picture, and beside it "Type" over the word, in the power-up's colour.
            float top = CardH * 0.5f;
            if (info.Icon != null)
            {
                var icon = UiFactory.Panel(_card, "Icon", Color.white, info.Icon);
                icon.type = Image.Type.Simple;
                icon.preserveAspect = true;
                icon.raycastTarget = false;
                Centre(icon.rectTransform, new Vector2(170f, 170f), new Vector2(-165f, top - 270f));
            }
            var type = Text("Type", "Type", 36f, look.textColor, new Vector2(85f, top - 228f), new Vector2(330f, 50f));
            type.alignment = TextAlignmentOptions.Center;
            var big = Text("Word", word, 92f, info.Colour, new Vector2(85f, top - 298f), new Vector2(340f, 100f));
            big.fontStyle = FontStyles.Bold;
            big.alignment = TextAlignmentOptions.Center;
            big.textWrappingMode = TextWrappingModes.NoWrap;
            UiFactory.ShrinkToFit(big, 48f, 92f);

            // What it does, then how to use it.
            var does = Text("Does", info.Does, 32f, look.textColor, new Vector2(0f, top - 415f), new Vector2(CardW - 90f, 90f));
            does.textWrappingMode = TextWrappingModes.Normal;
            UiFactory.ShrinkToFit(does, 22f, 32f);
            var how = Text("How", "Type <b>" + word + "</b> on the keyboard whenever words are falling. Each use spends one.",
                           27f, Faded(look.textColor), new Vector2(0f, top - 492f), new Vector2(CardW - 110f, 80f));
            how.textWrappingMode = TextWrappingModes.Normal;
            UiFactory.ShrinkToFit(how, 20f, 27f);

            // How many there are, and where more come from.
            string have = info.Unlimited ? "∞" : info.Charges.ToString("N0");
            var count = Text("Have", "You have <b>" + have + "</b>", 34f, info.Colour,
                             new Vector2(0f, top - 560f), new Vector2(CardW - 90f, 46f));
            count.textWrappingMode = TextWrappingModes.NoWrap;
            if (!string.IsNullOrEmpty(info.MoreFrom))
            {
                var more = Text("More", info.MoreFrom, 26f, Faded(look.textColor),
                                new Vector2(0f, top - 610f), new Vector2(CardW - 130f, 66f));
                more.textWrappingMode = TextWrappingModes.Normal;
                UiFactory.ShrinkToFit(more, 20f, 26f);
            }

            // Close: the X under the words, above the low middle of the grass.
            var x = string.IsNullOrEmpty(look.closeIcon) ? null : UiFactory.LoadIcon(look.closeIcon);
            if (x != null)
            {
                var close = UiFactory.ArtButton(_card, "Close", x, UiFactory.LoadIcon(look.closeIcon + "Pressed"));
                Centre((RectTransform)close.transform, Vector2.one * CloseSize,
                       new Vector2(0f, -CardH * 0.5f + CloseAbove));
                close.onClick.AddListener(Close);
                GameAudio.TapOn(close);
            }
        }

        TMP_Text Text(string name, string words, float size, Color colour, Vector2 at, Vector2 box)
        {
            var rt = UiFactory.Rect(_card, name);
            Centre(rt, box, at);
            var t = UiFactory.Label(rt, "Label", words, size, colour);
            t.alignment = TextAlignmentOptions.Center;
            t.raycastTarget = false;
            return t;
        }

        static Color Faded(Color c)
        {
            c.a *= 0.78f;
            return c;
        }

        void Update()
        {
            Step(Time.unscaledDeltaTime);
        }

        void Step(float dt)
        {
            // The card pops in as Settings does: a quick grow with an overshoot.
            _age += dt;
            float t = Mathf.Clamp01(_age / 0.35f);
            const float c = 1.6f;
            float k = t - 1f;
            float s = Mathf.LerpUnclamped(0.7f, 1f, 1f + (c + 1f) * k * k * k + c * k * k);
            if (_card != null) _card.localScale = new Vector3(s, s, 1f);
            var d = _look.dim;
            d.a *= Mathf.Clamp01(_age / 0.2f);
            if (_dim != null) _dim.color = d;
        }

        static void Centre(RectTransform rt, Vector2 size, Vector2 at)
        {
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = size;
            rt.anchoredPosition = at;
        }
    }
}
