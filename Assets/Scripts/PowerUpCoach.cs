using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PawType
{
    /// <summary>
    /// The card that walks a first-time player through the power-ups: which one of how
    /// many, its picture, "Type FREEZE" and what it does, with a Skip. It sits at the top
    /// of the play area, behind the falling words: they enter right there, and the player
    /// has to see them to see what each power-up does. TypingGame decides what it says and when;
    /// this only draws it, pops it in and fades it out, on game time so Settings pauses it.
    /// </summary>
    public class PowerUpCoach
    {
        public event Action SkipPressed;

        const float CardW = 600f, CardH = 300f;

        RectTransform _root, _card;
        CanvasGroup _group;
        Image _icon;
        TMP_Text _header, _type, _word, _text;
        GameObject _skip;
        float _age;
        bool _showing;

        public bool Visible { get { return _showing; } }

        public static PowerUpCoach Create(RectTransform stage, Color cardColor, Color textColor,
                                          Color skipColor)
        {
            var c = new PowerUpCoach();
            c.Build(stage, cardColor, textColor, skipColor);
            return c;
        }

        void Build(RectTransform stage, Color cardColor, Color textColor, Color skipColor)
        {
            _root = UiFactory.Rect(stage, "PowerUpCoach");
            _root.anchorMin = _root.anchorMax = new Vector2(0.5f, 1f);
            _root.pivot = new Vector2(0.5f, 1f);
            _root.sizeDelta = new Vector2(CardW, CardH);
            _root.anchoredPosition = new Vector2(0f, -24f);
            _group = _root.gameObject.AddComponent<CanvasGroup>();
            _group.alpha = 0f;
            _group.interactable = false;
            _group.blocksRaycasts = false;

            // The card scales from its centre for the pop, so it sits inside the root.
            _card = UiFactory.Rect(_root, "Card");
            _card.anchorMin = Vector2.zero;
            _card.anchorMax = Vector2.one;
            _card.offsetMin = _card.offsetMax = Vector2.zero;
            var body = UiFactory.Panel(_card, "Body", cardColor, UiFactory.RoundedRect(64, 28));
            Fill(body.rectTransform);
            body.pixelsPerUnitMultiplier = 0.6f;
            UiFactory.AddBorder(body.rectTransform, 5);

            _header = Text(_card, "Header", 26f, new Color(textColor.r, textColor.g, textColor.b, 0.75f),
                           new Vector2(0f, -38f), new Vector2(CardW - 260f, 40f));

            var iconRt = UiFactory.Rect(_card, "Icon");
            Top(iconRt, new Vector2(130f, 130f), new Vector2(-196f, -158f));
            _icon = iconRt.gameObject.AddComponent<Image>();
            _icon.preserveAspect = true;
            _icon.raycastTarget = false;

            _type = Text(_card, "Type", 32f, textColor, new Vector2(60f, -104f), new Vector2(380f, 44f));
            _type.text = "Type";
            _word = Text(_card, "Word", 76f, Color.white, new Vector2(60f, -166f), new Vector2(390f, 90f));
            _word.fontStyle = FontStyles.Bold;
            _word.characterSpacing = 4f;
            _word.outlineWidth = 0.22f;
            _word.outlineColor = UiFactory.PackOutline;
            UiFactory.ShrinkToFit(_word, 36f);

            _text = Text(_card, "Text", 28f, textColor, new Vector2(0f, -250f), new Vector2(CardW - 70f, 70f));
            _text.textWrappingMode = TextWrappingModes.Normal;
            UiFactory.ShrinkToFit(_text, 18f);

            // Skip, in the top-right corner: a small pill, the only thing here that takes taps.
            var skip = UiFactory.Panel(_card, "Skip", skipColor, UiFactory.RoundedRect(64, 30));
            skip.raycastTarget = true;
            Top(skip.rectTransform, new Vector2(116f, 52f), new Vector2(CardW * 0.5f - 82f, -38f));
            var skipLabel = UiFactory.Label(skip.rectTransform, "Label", "Skip", 26f, Color.white);
            skipLabel.fontStyle = FontStyles.Bold;
            var btn = skip.gameObject.AddComponent<Button>();
            btn.targetGraphic = skip;
            btn.navigation = new Navigation { mode = Navigation.Mode.None };
            btn.onClick.AddListener(delegate
            {
                var h = SkipPressed;
                if (h != null) h();
            });
            GameAudio.TapOn(btn);
            _skip = skip.gameObject;
        }

        /// <summary>Pops the card in with new words. A null icon hides the picture.</summary>
        public void Show(string header, string word, Color wordColor, Sprite icon, string text,
                         bool skippable)
        {
            _header.text = header;
            _word.text = word;
            _word.color = wordColor;
            _type.gameObject.SetActive(icon != null);
            _icon.sprite = icon;
            _icon.gameObject.SetActive(icon != null);
            // Without a picture, the word takes the whole width. Its box is the label's
            // parent; the label itself just fills it.
            var wrt = (RectTransform)_word.rectTransform.parent;
            wrt.anchoredPosition = new Vector2(icon != null ? 60f : 0f, icon != null ? -166f : -140f);
            wrt.sizeDelta = new Vector2(icon != null ? 390f : CardW - 60f, 90f);
            _text.text = text;
            _skip.SetActive(skippable);
            _group.blocksRaycasts = skippable;
            _group.interactable = skippable;
            _showing = true;
            _age = 0f;
            _root.SetAsFirstSibling();
            Step(0f);
        }

        public void Hide()
        {
            if (!_showing) return;
            _showing = false;
            _age = 0f;
            _group.blocksRaycasts = false;
            _group.interactable = false;
        }

        public void Step(float dt)
        {
            if (_root == null) return;
            _age += dt;
            // Kept behind everything else on the play area, the words above all.
            _root.SetAsFirstSibling();
            if (_showing)
            {
                float t = Mathf.Clamp01(_age / 0.32f);
                _group.alpha = Mathf.Clamp01(_age / 0.14f);
                // Out of nothing, a little past full size, and back.
                float s = t < 1f ? Mathf.LerpUnclamped(0.82f, 1f, BackOut(t)) : 1f;
                _card.localScale = new Vector3(s, s, 1f);
            }
            else if (_group.alpha > 0f)
            {
                _group.alpha = Mathf.Max(0f, 1f - _age / 0.18f);
                float s = Mathf.Lerp(1f, 0.92f, Mathf.Clamp01(_age / 0.18f));
                _card.localScale = new Vector3(s, s, 1f);
            }
        }

        public void Destroy()
        {
            if (_root != null) UnityEngine.Object.Destroy(_root.gameObject);
            _root = null;
        }

        static float BackOut(float t)
        {
            const float k = 1.9f;
            t -= 1f;
            return t * t * ((k + 1f) * t + k) + 1f;
        }

        static void Fill(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
        }

        /// <summary>Placed from the card's top centre: x across, y down (negative).</summary>
        static void Top(RectTransform rt, Vector2 size, Vector2 at)
        {
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = size;
            rt.anchoredPosition = at;
        }

        static TMP_Text Text(RectTransform parent, string name, float size, Color color, Vector2 at, Vector2 box)
        {
            var rt = UiFactory.Rect(parent, name);
            Top(rt, box, at);
            var t = UiFactory.Label(rt, "Label", "", size, color);
            t.textWrappingMode = TextWrappingModes.NoWrap;
            return t;
        }
    }
}
