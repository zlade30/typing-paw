using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PawType
{
    /// <summary>
    /// The modal that walks a first-time player through the power-ups, in Settings' dress
    /// (<see cref="SettingsModal.Look"/>): the dim, the cream card, the green ribbon with
    /// its title bent along it, and a pill button in CLOSE's style. It shows which one of
    /// how many, the power-up's picture, "Type FREEZE" and what it does, with SKIP; the
    /// last card says the player is set, with PLAY.
    ///
    /// It goes over every other part of the game screen; TypingGame lifts the falling
    /// words over it while it runs, since they are what the player is meant to watch. The
    /// dim stops above the typed letters, so the keyboard stays lit and takes taps.
    /// TypingGame decides what it says and when; this draws it, pops it in and fades it
    /// out, on game time so Settings pauses it.
    /// </summary>
    public class PowerUpCoach
    {
        /// <summary>SKIP or PLAY was pressed.</summary>
        public event Action ButtonPressed;

        static readonly Vector2 CardSize = new Vector2(640f, 600f);

        SettingsModal.Look _look;
        Color _skipColor;
        RectTransform _root, _keepClear, _card;
        Image _dim, _buttonFace;
        CanvasGroup _group;
        TMP_Text _title, _counter, _type, _word, _text, _buttonLabel;
        Image _icon;
        float _age;
        bool _showing;

        public RectTransform Root { get { return _root; } }

        /// <param name="canvasRoot">The game's canvas; the modal is its child.</param>
        /// <param name="keepClear">What must stay lit and tappable under it: the typed
        /// letters, and with them the keyboard below.</param>
        public static PowerUpCoach Create(RectTransform canvasRoot, SettingsModal.Look look,
                                          RectTransform keepClear, Color skipColor)
        {
            var c = new PowerUpCoach();
            c._look = look;
            c._keepClear = keepClear;
            c._skipColor = skipColor;
            c.Build(canvasRoot);
            return c;
        }

        void Build(RectTransform canvasRoot)
        {
            var look = _look;
            _root = UiFactory.Rect(canvasRoot, "PowerUpCoach");
            _group = _root.gameObject.AddComponent<CanvasGroup>();
            _group.alpha = 0f;
            _group.interactable = false;
            _group.blocksRaycasts = false;

            // The dim takes taps, so nothing under it can be pressed while a card is up.
            _dim = UiFactory.Panel(_root, "Dim", look.dim, UiFactory.SolidRect());
            _dim.raycastTarget = true;

            _card = UiFactory.Rect(_root, "Card");
            Centre(_card, CardSize, Vector2.zero);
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
            body.raycastTarget = true;
            Centre(body.rectTransform, CardSize, Vector2.zero);

            // The ribbon across the top, the title bent to follow it, as in Settings.
            const float ribbonW = 600f;
            float ribbonH = look.ribbon != null ? ribbonW * look.ribbon.rect.height / look.ribbon.rect.width : 170f;
            RectTransform ribbonRt = _card;
            if (look.ribbon != null)
            {
                var ribbon = UiFactory.Panel(_card, "Ribbon", Color.white, look.ribbon);
                ribbon.type = Image.Type.Simple;
                ribbon.raycastTarget = false;
                ribbonRt = ribbon.rectTransform;
                Centre(ribbonRt, new Vector2(ribbonW, ribbonH), new Vector2(0f, CardSize.y * 0.5f - 73f));
            }
            var titleRt = UiFactory.Rect(ribbonRt, "Title");
            titleRt.anchorMin = new Vector2(0f, 0.66f);
            titleRt.anchorMax = new Vector2(1f, 0.66f);
            titleRt.sizeDelta = new Vector2(0f, 100f);
            _title = UiFactory.Label(titleRt, "Label", "", 56f, Color.white);
            UiFactory.ShrinkToFit(_title, 28f, 60f);
            _title.fontStyle = FontStyles.Bold;
            _title.textWrappingMode = TextWrappingModes.NoWrap;
            _title.outlineWidth = 0.22f;
            _title.outlineColor = look.titleRim;
            _title.gameObject.AddComponent<CurvedText>().radius = 2.05f * ribbonW;

            var muted = look.textColor;
            muted.a = 0.7f;
            _counter = Text("Counter", 28f, muted, new Vector2(0f, 112f), new Vector2(400f, 40f));

            var iconRt = UiFactory.Rect(_card, "Icon");
            Centre(iconRt, new Vector2(160f, 160f), new Vector2(-170f, 14f));
            _icon = iconRt.gameObject.AddComponent<Image>();
            _icon.preserveAspect = true;
            _icon.raycastTarget = false;

            _type = Text("Type", 34f, look.textColor, new Vector2(80f, 54f), new Vector2(360f, 46f));
            _type.text = "Type";
            _word = Text("Word", 80f, Color.white, new Vector2(80f, -8f), new Vector2(370f, 96f));
            _word.fontStyle = FontStyles.Bold;
            _word.characterSpacing = 4f;
            _word.outlineWidth = 0.22f;
            _word.outlineColor = UiFactory.PackOutline;
            UiFactory.ShrinkToFit(_word, 36f);

            _text = Text("Text", 30f, look.textColor, new Vector2(0f, -96f), new Vector2(CardSize.x - 90f, 80f));
            _text.textWrappingMode = TextWrappingModes.Normal;
            UiFactory.ShrinkToFit(_text, 18f);

            // The button: a pill on a darker lip, inside a paler rim, as CLOSE is.
            float by = -CardSize.y * 0.5f + 110f;
            var lip = UiFactory.Panel(_card, "ButtonLip", new Color(0f, 0f, 0f, 0.22f));
            lip.pixelsPerUnitMultiplier = 20f / 52f;
            Centre(lip.rectTransform, new Vector2(340f, 104f), new Vector2(0f, by - 8f));
            var rim = UiFactory.Panel(_card, "ButtonRim", new Color(1f, 1f, 1f, 0.55f));
            rim.pixelsPerUnitMultiplier = 20f / 56f;
            Centre(rim.rectTransform, new Vector2(340f, 104f), new Vector2(0f, by));
            _buttonFace = UiFactory.Panel(_card, "Button", look.button);
            _buttonFace.pixelsPerUnitMultiplier = 20f / 44f;
            Centre(_buttonFace.rectTransform, new Vector2(324f, 88f), new Vector2(0f, by));
            _buttonFace.raycastTarget = true;
            var btn = _buttonFace.gameObject.AddComponent<Button>();
            btn.targetGraphic = _buttonFace;
            var colors = btn.colors;
            colors.pressedColor = new Color(0.85f, 0.85f, 0.85f, 1f);
            btn.colors = colors;
            btn.navigation = new Navigation { mode = Navigation.Mode.None };
            btn.onClick.AddListener(delegate
            {
                if (!_showing) return;
                var h = ButtonPressed;
                if (h != null) h();
            });
            GameAudio.TapOn(btn);
            _buttonLabel = UiFactory.Label(_buttonFace.rectTransform, "Label", "", 42f, Color.white);
            UiFactory.ShrinkToFit(_buttonLabel, 22f, 24f);
            _buttonLabel.fontStyle = FontStyles.Bold;
            _buttonLabel.characterSpacing = 4f;
        }

        /// <summary>
        /// Pops the modal in. With a picture it is a power-up card ("Type" and the word,
        /// in the power-up's colour); without one, a plain message. <paramref name="primary"/>
        /// gives the button Settings' green; otherwise it is the quieter SKIP colour.
        /// </summary>
        public void Show(string title, string counter, Sprite icon, string word, Color wordColor,
                         string text, string button, bool primary)
        {
            _title.text = title;
            _counter.text = counter;
            bool card = icon != null;
            _icon.sprite = icon;
            _icon.gameObject.SetActive(card);
            _type.gameObject.SetActive(card);
            _word.gameObject.SetActive(card);
            _word.text = word;
            _word.color = wordColor;
            // A plain message sits in the middle of the card, a little bigger.
            var trt = (RectTransform)_text.rectTransform.parent;
            trt.anchoredPosition = new Vector2(0f, card ? -96f : 30f);
            trt.sizeDelta = new Vector2(CardSize.x - 90f, card ? 80f : 200f);
            _text.fontSize = card ? 30f : 36f;
            _text.fontSizeMax = _text.fontSize;
            _text.text = text;
            _buttonLabel.text = button;
            _buttonFace.color = primary ? _look.button : _skipColor;

            FitDim();
            _showing = true;
            _age = 0f;
            _group.blocksRaycasts = true;
            _group.interactable = true;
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
            if (_showing || _group.alpha > 0f) FitDim();
            if (_showing)
            {
                _group.alpha = Mathf.Clamp01(_age / 0.16f);
                float t = Mathf.Clamp01(_age / 0.34f);
                // Out of a little less than full size, a touch past it, and back.
                float s = t < 1f ? Mathf.LerpUnclamped(0.8f, 1f, BackOut(t)) : 1f;
                _card.localScale = new Vector3(s, s, 1f);
            }
            else if (_group.alpha > 0f)
            {
                _group.alpha = Mathf.Max(0f, 1f - _age / 0.2f);
                float s = Mathf.Lerp(1f, 0.92f, Mathf.Clamp01(_age / 0.2f));
                _card.localScale = new Vector3(s, s, 1f);
            }
        }

        public void Destroy()
        {
            if (_root != null) UnityEngine.Object.Destroy(_root.gameObject);
            _root = null;
        }

        /// <summary>
        /// The dim runs from the top of the screen down to the top of the typed letters,
        /// and the card sits in the middle of it. Fitted every frame it shows, so a change
        /// of screen size or a keyboard that grows for its theme cannot leave it adrift.
        /// </summary>
        void FitDim()
        {
            var parent = (RectTransform)_root.parent;
            _root.anchorMin = Vector2.zero;
            _root.anchorMax = Vector2.one;
            _root.offsetMin = _root.offsetMax = Vector2.zero;
            float bottom = 0f;
            if (_keepClear != null)
            {
                var r = _keepClear.rect;
                Vector3 top = parent.InverseTransformPoint(_keepClear.TransformPoint(new Vector3(r.center.x, r.yMax, 0f)));
                bottom = Mathf.Clamp(top.y - parent.rect.yMin, 0f, parent.rect.height);
            }
            var d = _dim.rectTransform;
            d.anchorMin = Vector2.zero;
            d.anchorMax = Vector2.one;
            d.offsetMin = new Vector2(0f, bottom);
            d.offsetMax = Vector2.zero;
            float middle = bottom + (parent.rect.height - bottom) * 0.5f;
            _card.anchorMin = _card.anchorMax = new Vector2(0.5f, 0f);
            _card.anchoredPosition = new Vector2(0f, middle);
        }

        static float BackOut(float t)
        {
            const float k = 1.9f;
            t -= 1f;
            return t * t * ((k + 1f) * t + k) + 1f;
        }

        static void Centre(RectTransform rt, Vector2 size, Vector2 at)
        {
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = size;
            rt.anchoredPosition = at;
        }

        TMP_Text Text(string name, float size, Color color, Vector2 at, Vector2 box)
        {
            var rt = UiFactory.Rect(_card, name);
            Centre(rt, box, at);
            var t = UiFactory.Label(rt, "Label", "", size, color);
            t.textWrappingMode = TextWrappingModes.NoWrap;
            return t;
        }
    }
}
