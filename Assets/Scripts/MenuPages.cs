using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PawType
{
    /// <summary>
    /// The home screen's coin count: a coin and the number on a cream pill, top right,
    /// with a + for the Get Coins card. Built at runtime like the rest of the UI, and kept
    /// up to date whenever the coins change.
    /// </summary>
    public class MenuPages
    {
        struct Style
        {
            public Color Top, Face, Lip, Text;
            public Style(Color top, Color face, Color lip, Color text) { Top = top; Face = face; Lip = lip; Text = text; }
        }

        static readonly Style Green = new Style(new Color(0.60f, 0.83f, 0.37f), new Color(0.43f, 0.71f, 0.25f),
                                                new Color(0.29f, 0.52f, 0.14f), Color.white);
        const float ButtonLip = 6f;

        readonly RectTransform _canvas;
        readonly List<TMP_Text> _coinLabels = new List<TMP_Text>();

        public MenuPages(RectTransform canvas)
        {
            _canvas = canvas;
        }

        /// <summary>
        /// The coin count, top right, with a + that runs <paramref name="onPlus"/> (the Get
        /// Coins card).
        /// </summary>
        public void BuildHome(Action onPlus)
        {
            if (_canvas == null) return;
            CoinPill(_canvas, onPlus);
            Progress.Changed += RefreshCoins;
            RefreshCoins();
        }

        public void Dispose()
        {
            Progress.Changed -= RefreshCoins;
        }

        /// <summary>The coin count: a coin and the number, on a cream pill, top right.</summary>
        RectTransform CoinPill(RectTransform parent, Action onPlus = null)
        {
            var pill = UiFactory.Panel(parent, "Coins", new Color(1f, 0.97f, 0.91f, 0.96f));
            Rounded(pill, 34f);
            pill.raycastTarget = false;
            var rt = pill.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(1f, 1f);
            rt.sizeDelta = new Vector2(210f, 68f);
            // Below a notch or Dynamic Island, which would otherwise sit beside it.
            var root = parent.GetComponentInParent<Canvas>();
            float top = parent == _canvas && root != null ? SafeArea.Top((RectTransform)root.rootCanvas.transform) : 0f;
            rt.anchoredPosition = new Vector2(-28f, -36f - top);
            if (parent != _canvas)
            {
                rt.anchorMin = rt.anchorMax = new Vector2(1f, 0.5f);
                rt.pivot = new Vector2(1f, 0.5f);
            }

            var coin = Icon(rt, CardArt.Coin(), new Vector2(52f, 52f));
            coin.anchorMin = coin.anchorMax = new Vector2(0f, 0.5f);
            coin.pivot = new Vector2(0f, 0.5f);
            coin.anchoredPosition = new Vector2(10f, 0f);

            var lrt = UiFactory.Rect(rt, "Amount");
            Stretch(lrt);
            lrt.offsetMin = new Vector2(70f, 0f);
            lrt.offsetMax = new Vector2(onPlus != null ? -76f : -16f, 0f);
            var l = UiFactory.Label(lrt, "Label", "0", 36f, CardArt.CoinTextColor);
            l.fontStyle = FontStyles.Bold;
            l.alignment = TextAlignmentOptions.Right;
            l.textWrappingMode = TextWrappingModes.NoWrap;
            l.enableAutoSizing = true;
            l.fontSizeMax = 36f;
            l.fontSizeMin = 20f;
            _coinLabels.Add(l);

            if (onPlus != null)
            {
                // A green + on the pill's right end, for more coins: the icon pack's
                // Icons/PawAdd, or a round green key with a + on it without it.
                rt.sizeDelta = new Vector2(rt.sizeDelta.x + 60f, rt.sizeDelta.y);
                pill.raycastTarget = false;
                var addIcon = UiFactory.LoadIcon("Icons/PawAdd");
                Button plus;
                if (addIcon != null)
                {
                    plus = UiFactory.ArtButton(rt, "More", addIcon, UiFactory.LoadIcon("Icons/PawAddPressed"));
                    ((RectTransform)plus.transform).sizeDelta = new Vector2(52f, 52f);
                    plus.onClick.AddListener(delegate { onPlus(); });
                    GameAudio.TapOn(plus);
                }
                else
                {
                    plus = CapButton(rt, "More", "+", 44f, new Vector2(56f, 56f), Vector2.zero, Green, onPlus);
                    plus.image.sprite = KeyArt.KeyCap(Green.Top, Green.Face, Green.Lip, ButtonLip, 25f);
                }
                var prt = (RectTransform)plus.transform;
                prt.anchorMin = prt.anchorMax = new Vector2(1f, 0.5f);
                prt.pivot = new Vector2(1f, 0.5f);
                prt.anchoredPosition = new Vector2(-8f, 0f);
            }
            return rt;
        }

        void RefreshCoins()
        {
            string s = Progress.Coins.ToString("N0");
            for (int i = 0; i < _coinLabels.Count; i++)
                if (_coinLabels[i] != null) _coinLabels[i].text = s;
        }

        // ------------------------------------------------------------------ pieces

        /// <summary>
        /// A raised button: a keycap face on its lip, a label on the face. A null action
        /// makes it a plain, unpressable badge.
        /// </summary>
        Button CapButton(RectTransform parent, string name, string text, float fontSize, Vector2 size,
                         Vector2 at, Style st, Action onClick)
        {
            var cap = KeyArt.KeyCap(st.Top, st.Face, st.Lip, ButtonLip, Mathf.Min(26f, size.y * 0.32f));
            var btn = UiFactory.KeyButton(parent, name, text, fontSize, Color.white, st.Text, cap);
            var rt = (RectTransform)btn.transform;
            Place(rt, size, at);
            var label = btn.GetComponentInChildren<TMP_Text>();
            if (label != null)
            {
                var face = UiFactory.Rect(rt, "Face");
                Stretch(face);
                face.offsetMin = new Vector2(0f, KeyArt.FaceInset(ButtonLip));
                label.rectTransform.SetParent(face, false);
                label.fontStyle = FontStyles.Bold;
                label.textWrappingMode = TextWrappingModes.NoWrap;
            }
            if (onClick != null)
            {
                btn.onClick.AddListener(delegate { onClick(); });
                GameAudio.TapOn(btn);
            }
            else btn.interactable = false;
            // A disabled button keeps its own grey rather than Unity's faded tint.
            var colors = btn.colors;
            colors.disabledColor = Color.white;
            btn.colors = colors;
            return btn;
        }

        static RectTransform Icon(RectTransform parent, Sprite sprite, Vector2 size)
        {
            var img = UiFactory.Panel(parent, "Icon", Color.white, sprite);
            img.type = Image.Type.Simple;
            img.preserveAspect = true;
            img.raycastTarget = false;
            Place(img.rectTransform, size, Vector2.zero);
            return img.rectTransform;
        }

        static void Rounded(Image img, float radius)
        {
            img.type = Image.Type.Sliced;
            img.pixelsPerUnitMultiplier = 20f / Mathf.Max(1f, radius);
        }

        static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        static void Place(RectTransform rt, Vector2 size, Vector2 at)
        {
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = size;
            rt.anchoredPosition = at;
        }
    }
}
