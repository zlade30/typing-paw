using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PawType
{
    /// <summary>
    /// The modal that walks a first-time player through the power-ups, in Settings' dress
    /// (<see cref="SettingsModal.Look"/>): the dim, the cream card, the green ribbon with
    /// its title bent along it. A power-up card shows which one of how many, its picture,
    /// "Type FREEZE" and what it does; it has no button, and nothing closes it but typing
    /// the word. The last card says the player is set, with a green Play button.
    ///
    /// It is in two layers. The dim goes over every other part of the game screen, and
    /// TypingGame lifts the falling words over it while the walkthrough runs, since they
    /// are what the player is meant to watch. The card and its button are on a layer of
    /// their own over the words, so the words pass behind the card and never cover what
    /// it says. The dim covers the whole screen;
    /// TypingGame lifts the keyboard and typed letters over it too, so they stay lit and
    /// take taps, and the card sits in the room above them. TypingGame decides what it says
    /// and when; this draws it, pops it in and fades it out, on game time so Settings
    /// pauses it.
    /// </summary>
    public class PowerUpCoach
    {
        /// <summary>Play was pressed.</summary>
        public event Action ButtonPressed;

        // Heights: the power-up card has more lines but no button. Both leave the bottom
        // ~170 to the card art's grass, which nothing is written over.
        const float CardW = 640f, CardH = 690f;
        const float ButtonW = 360f;
        // The home screen's Play motion: a slow breath, a shine now and then, a squash
        // while held.
        const float Breathe = 0.03f, BreathTime = 1.8f, ShineEvery = 2.6f, PressSquash = 0.07f;

        SettingsModal.Look _look;
        RectTransform _root, _top, _keepClear, _card, _cardTop;
        Image _dim;
        CanvasGroup _group, _topGroup;
        GameObject _button;
        RectTransform _play;
        PressHold _hold;
        UiShine _shine;
        float _squash, _shineAt;
        TMP_Text _title, _counter, _type, _word, _text;
        Image _icon;
        float _age;
        bool _showing;

        /// <summary>The dim, under the falling words.</summary>
        public RectTransform Root { get { return _root; } }

        /// <summary>The card and its button, over the falling words: the words show on the
        /// dim but pass behind the card, so its words are never covered.</summary>
        public RectTransform TopLayer { get { return _top; } }

        /// <param name="canvasRoot">The game's canvas; both layers are its children.</param>
        /// <param name="keepClear">What the card must stay above: the typed letters, and
        /// with them the keyboard below.</param>
        public static PowerUpCoach Create(RectTransform canvasRoot, SettingsModal.Look look,
                                          RectTransform keepClear)
        {
            var c = new PowerUpCoach();
            c._look = look;
            c._keepClear = keepClear;
            c.Build(canvasRoot);
            return c;
        }

        void Build(RectTransform canvasRoot)
        {
            var look = _look;
            _root = Layer(canvasRoot, "PowerUpCoach", out _group);

            // The dim takes taps, so nothing under it can be pressed while a card is up,
            // and pressing it does nothing: the walkthrough cannot be closed.
            _dim = UiFactory.Panel(_root, "Dim", look.dim, UiFactory.SolidRect());
            _dim.raycastTarget = true;

            _card = UiFactory.Rect(_root, "Card");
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

            // Everything but the button hangs from the card's top edge, laid out as on a
            // full-height card, so a card without a button only loses room at the bottom.
            var content = UiFactory.Rect(_card, "Content");
            content.anchorMin = content.anchorMax = new Vector2(0.5f, 1f);
            content.pivot = new Vector2(0.5f, 0.5f);
            content.sizeDelta = new Vector2(CardW, CardH);
            content.anchoredPosition = new Vector2(0f, -CardH * 0.5f);

            // The ribbon across the top, the title bent to follow it, as in Settings.
            const float ribbonW = 600f;
            float ribbonH = look.ribbon != null ? ribbonW * look.ribbon.rect.height / look.ribbon.rect.width : 170f;
            RectTransform ribbonRt = content;
            if (look.ribbon != null)
            {
                var ribbon = UiFactory.Panel(content, "Ribbon", Color.white, look.ribbon);
                ribbon.type = Image.Type.Simple;
                ribbon.raycastTarget = false;
                ribbonRt = ribbon.rectTransform;
                Centre(ribbonRt, new Vector2(ribbonW, ribbonH), new Vector2(0f, CardH * 0.5f - 73f));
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
            _counter = Text(content, "Counter", 28f, muted, new Vector2(0f, Y(205f)), new Vector2(400f, 40f));

            var iconRt = UiFactory.Rect(content, "Icon");
            Centre(iconRt, new Vector2(160f, 160f), new Vector2(-170f, Y(325f)));
            _icon = iconRt.gameObject.AddComponent<Image>();
            _icon.preserveAspect = true;
            _icon.raycastTarget = false;

            _type = Text(content, "Type", 34f, look.textColor, new Vector2(80f, Y(284f)), new Vector2(360f, 46f));
            _type.text = "Type";
            _word = Text(content, "Word", 80f, Color.white, new Vector2(80f, Y(350f)), new Vector2(370f, 96f));
            _word.fontStyle = FontStyles.Bold;
            _word.characterSpacing = 4f;
            _word.outlineWidth = 0.22f;
            _word.outlineColor = UiFactory.PackOutline;
            UiFactory.ShrinkToFit(_word, 36f);

            _text = Text(content, "Text", 30f, look.textColor, new Vector2(0f, Y(470f)), new Vector2(CardW - 90f, 80f));
            _text.textWrappingMode = TextWrappingModes.Normal;
            UiFactory.ShrinkToFit(_text, 18f);

            // The top layer, over the falling words: the card itself, then a twin of it,
            // kept on it every frame, holding only the button: the green card button, as on
            // the game's other cards.
            _top = Layer(canvasRoot, "PowerUpCoachButton", out _topGroup);
            _card.SetParent(_top, false);
            _cardTop = UiFactory.Rect(_top, "Card");
            var button = UiFactory.Rect(_cardTop, "Button");
            button.anchorMin = button.anchorMax = new Vector2(0.5f, 0f);
            button.pivot = new Vector2(0.5f, 0.5f);
            button.sizeDelta = new Vector2(ButtonW, 130f);
            // High enough that the button clears the grass in the card's bottom corners.
            button.anchoredPosition = new Vector2(0f, 232f);
            _button = button.gameObject;
            var play = UiFactory.PillButton(button, "Play", UiFactory.Pill.Green, new Vector2(ButtonW, 116f),
                                            "Play", null, delegate
            {
                if (!_showing) return;
                var h = ButtonPressed;
                if (h != null) h();
            });
            if (play != null)
            {
                _play = (RectTransform)play.transform;
                _hold = play.GetComponent<PressHold>();
                _shine = UiShine.On(play.targetGraphic);
            }
        }

        /// <summary>
        /// Pops the modal in. With a picture it is a power-up card ("Type" and the word,
        /// in the power-up's colour); without one, a plain message. <paramref name="play"/>
        /// gives it the Play button; without it the card is shorter.
        /// </summary>
        public void Show(string title, string counter, Sprite icon, string word, Color wordColor,
                         string text, bool play)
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
            trt.anchoredPosition = new Vector2(0f, card ? Y(470f) : Y(280f));
            trt.sizeDelta = new Vector2(CardW - 90f, card ? 80f : 200f);
            _text.fontSize = card ? 30f : 36f;
            _text.fontSizeMax = _text.fontSize;
            _text.text = text;

            _button.SetActive(play);
            _shineAt = 0.8f;
            var size = new Vector2(CardW, CardH);
            _card.sizeDelta = size;
            _cardTop.sizeDelta = size;

            _showing = true;
            _age = 0f;
            Fit();
            SetTaps(true);
            Step(0f);
        }

        public void Hide()
        {
            if (!_showing) return;
            _showing = false;
            _age = 0f;
            SetTaps(false);
        }

        public void Step(float dt)
        {
            if (_root == null) return;
            _age += dt;
            float alpha = _group.alpha, s = 1f;
            if (_showing)
            {
                alpha = Mathf.Clamp01(_age / 0.16f);
                float t = Mathf.Clamp01(_age / 0.34f);
                // Out of a little less than full size, a touch past it, and back.
                s = t < 1f ? Mathf.LerpUnclamped(0.8f, 1f, BackOut(t)) : 1f;
            }
            else if (alpha > 0f)
            {
                alpha = Mathf.Max(0f, 1f - _age / 0.2f);
                s = Mathf.Lerp(1f, 0.92f, Mathf.Clamp01(_age / 0.2f));
            }
            _group.alpha = _topGroup.alpha = alpha;
            _card.localScale = _cardTop.localScale = new Vector3(s, s, 1f);
            if (alpha > 0f) Fit();
            StepPlay(dt);
        }

        public void Destroy()
        {
            if (_root != null) UnityEngine.Object.Destroy(_root.gameObject);
            if (_top != null) UnityEngine.Object.Destroy(_top.gameObject);
            _root = _top = null;
        }

        /// <summary>Play moves as it does on the home screen.</summary>
        void StepPlay(float dt)
        {
            if (_play == null || !_button.activeInHierarchy) return;
            float breath = Mathf.Sin(_age * Mathf.PI * 2f / BreathTime);
            bool down = _hold != null && _hold.Down;
            _squash = Mathf.MoveTowards(_squash, down ? 1f : 0f, dt * 12f);
            float s = 1f + Breathe * breath - PressSquash * _squash;
            // Squeezed, it flattens a little more than it narrows.
            _play.localScale = new Vector3(s + PressSquash * 0.3f * _squash, s, 1f);
            if (_shine != null && _showing)
            {
                _shineAt -= dt;
                if (_shineAt <= 0f)
                {
                    _shine.Play(0.6f);
                    _shineAt = ShineEvery;
                }
            }
        }

        void SetTaps(bool on)
        {
            _group.blocksRaycasts = _group.interactable = on;
            _topGroup.blocksRaycasts = _topGroup.interactable = on;
        }

        /// <summary>
        /// The dim covers the whole screen. The card sits in the middle of the room between
        /// the top of the typed letters and the top of the screen, its button's twin on it. Fitted
        /// every frame it shows, so a change of screen size or a keyboard that grows for
        /// its theme cannot leave it adrift.
        /// </summary>
        void Fit()
        {
            var parent = (RectTransform)_root.parent;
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
            d.offsetMin = d.offsetMax = Vector2.zero;
            var at = new Vector2(0f, bottom + (parent.rect.height - bottom) * 0.5f);
            foreach (var c in new[] { _card, _cardTop })
            {
                c.anchorMin = c.anchorMax = new Vector2(0.5f, 0f);
                c.pivot = new Vector2(0.5f, 0.5f);
                c.anchoredPosition = at;
            }
        }

        static RectTransform Layer(RectTransform parent, string name, out CanvasGroup group)
        {
            var rt = UiFactory.Rect(parent, name);
            group = rt.gameObject.AddComponent<CanvasGroup>();
            group.alpha = 0f;
            group.interactable = false;
            group.blocksRaycasts = false;
            return rt;
        }

        /// <summary>A spot <paramref name="belowTop"/> under the card's top edge, in the
        /// content's centred coordinates.</summary>
        static float Y(float belowTop) { return CardH * 0.5f - belowTop; }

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

        static TMP_Text Text(RectTransform parent, string name, float size, Color color, Vector2 at, Vector2 box)
        {
            var rt = UiFactory.Rect(parent, name);
            Centre(rt, box, at);
            var t = UiFactory.Label(rt, "Label", "", size, color);
            t.textWrappingMode = TextWrappingModes.NoWrap;
            return t;
        }
    }
}
