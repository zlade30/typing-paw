using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PawType
{
    /// <summary>
    /// The custom on-screen keyboard.
    ///
    /// RULE: nothing in this feature may use InputField, TMP_InputField or
    /// TouchScreenKeyboard. Those are the only two things that open the device's own soft
    /// keyboard, and the requirement is that it never appears. There is no switch to flip
    /// — avoiding those types IS the mechanism.
    ///
    /// Keys are positioned by arithmetic rather than layout groups. The mock needs
    /// non-uniform widths (shift, backspace, 123, space, enter) and a centred middle row;
    /// a HorizontalLayoutGroup can express that, but then every measurement needs a
    /// ForceRebuildLayoutImmediate first and flexible-width rounding drifts. Arithmetic is
    /// deterministic and measurable in the same frame.
    /// </summary>
    public class OnScreenKeyboard : MonoBehaviour
    {
        enum Kind { Letter, Shift, Backspace, Space, PowerUpLeft, PowerUpRight }

        struct Key
        {
            public RectTransform Rt;
            public Kind Kind;
            public int Row;
            public int Slot;   // index within the row's letter or power-up block
        }

        public event Action<char> KeyPressed;

        /// <summary>
        /// One-shot Shift: armed by a tap, spent by the next letter. Caps lock is
        /// deliberately absent — on a touch keyboard a sticky modifier you cannot see the
        /// state of at a glance is how you end up typing a whole word in the wrong case.
        /// </summary>
        public bool ShiftArmed { get { return _shift; } }

        bool _shift;
        Button _shiftButton;
        readonly List<TMPro.TMP_Text> _letterLabels = new List<TMPro.TMP_Text>();
        readonly List<char> _letterChars = new List<char>();
        public event Action BackspacePressed;
        /// <summary>Raised with the power-up's name. Nothing listens yet.</summary>
        public event Action<string> PowerUpPressed;

        [Header("Letters")]
        [SerializeField] string[] letterRows = { "qwertyuiop", "asdfghjkl", "zxcvbnm" };

        [Header("Non-letter glyphs")]
        [Tooltip("TMP's default font atlas is ASCII-only, so arrow/backspace symbols would " +
                 "render as missing-glyph boxes. Paste real glyphs once a font that has them is in.")]
        [SerializeField] string shiftGlyph = "shift";
        [Tooltip("Shift key's colour while it is armed for the next letter.")]
        [SerializeField] Color shiftArmedColor = new Color(0.98f, 0.84f, 0.45f, 1f);
        [SerializeField] Color shiftArmedLip = new Color(0.85f, 0.62f, 0.22f, 1f);
        [SerializeField] string backspaceGlyph = "del";
        [SerializeField] string spaceGlyph = "space";

        [Header("Power-ups (flank the space bar)")]
        [Tooltip("Off: no power-up keys, the space bar runs the whole row, and a power-up " +
                 "is used by typing its word instead (flame, freeze, slash, slow).")]
        [SerializeField] bool showPowerUpKeys = false;
        [SerializeField] string[] powerUpsLeft = { "Fire", "Ice" };
        [SerializeField] string[] powerUpsRight = { "Slash", "Turtle" };
        [Tooltip("A power-up key with no charges left: how faded it is.")]
        [SerializeField, Range(0f, 1f)] float powerUpEmptyAlpha = 0.45f;

        [Header("Metrics (reference units)")]
        [SerializeField] float sidePadding = 8f;
        [SerializeField] float topPadding = 16f;
        [SerializeField] float bottomPadding = 32f;
        [SerializeField] float keyGap = 13f;
        [SerializeField] float rowGap = 24f;
        [SerializeField] float modifierWidthMul = 1.58f;
        [SerializeField] float keyFontSize = 38f;

        [Header("Colours")]
        [SerializeField] Color panelColor = new Color(0.949f, 0.867f, 0.776f, 1f);
        [SerializeField] Color letterKeyColor = new Color(0.992f, 0.922f, 0.859f, 1f);
        [SerializeField] Color letterKeyLip = new Color(0.824f, 0.671f, 0.525f, 1f);
        [Tooltip("Shift and del. They wear the space bar's colours now, so these only matter " +
                 "where a key sprite replaces the drawn caps.")]
        [SerializeField] Color specialKeyColor = new Color(0.961f, 0.769f, 0.631f, 1f);
        [SerializeField] Color specialKeyLip = new Color(0.839f, 0.596f, 0.431f, 1f);
        [SerializeField] Color specialTextColor = new Color(0.557f, 0.337f, 0.220f, 1f);
        [Tooltip("The space bar's face runs from the top colour to this one.")]
        [SerializeField] Color spaceKeyTop = new Color(0.690f, 0.839f, 0.310f, 1f);
        [SerializeField] Color spaceKeyColor = new Color(0.533f, 0.773f, 0.184f, 1f);
        [SerializeField] Color spaceKeyLip = new Color(0.310f, 0.576f, 0.106f, 1f);
        [SerializeField] Color spaceTextColor = new Color(0.99f, 1f, 0.97f, 1f);
        [SerializeField] Color keyTextColor = new Color(0.294f, 0.137f, 0.016f, 1f);
        [Tooltip("Replaces the drawn keycap on letter and special keys when set (tinted by " +
                 "the key colours); also the power-up keys' fallback background.")]
        [SerializeField] Sprite keySprite;

        [Header("Keycaps (reference units)")]
        [Tooltip("Depth of the darker band under each key's face.")]
        [SerializeField] float keyLip = 5.5f;
        [SerializeField] float spaceLip = 7f;
        [SerializeField] float keyCornerRadius = 14f;

        [Header("Press effects")]
        [Tooltip("A pressed key shines, sends a ring out from it and gives off its theme's " +
                 "burst: sparkles, leaves, snow and so on, chosen per theme in the shop " +
                 "catalog. Off for none.")]
        [SerializeField] bool pressEffects = true;
        [Tooltip("How many pieces a burst has, against its theme's usual.")]
        [SerializeField, Range(0f, 2f)] float pressAmount = 1f;
        [Tooltip("How big the pieces are, against their theme's usual.")]
        [SerializeField, Range(0.3f, 2f)] float pressSize = 1f;
        [Tooltip("How far the pieces fly, against their theme's usual.")]
        [SerializeField, Range(0.3f, 2f)] float pressDistance = 1f;
        [Tooltip("How long a burst lasts, against its theme's usual.")]
        [SerializeField, Range(0.3f, 2f)] float pressDuration = 1f;
        [Tooltip("How strong the ring is; its colour is the theme's.")]
        [SerializeField, Range(0f, 1f)] float pressRingAlpha = 0.9f;

        readonly List<Key> _keys = new List<Key>();
        readonly Dictionary<char, RectTransform> _letterKeys = new Dictionary<char, RectTransform>();
        RectTransform _backspaceKey;
        RectTransform _fx;                       // the press bursts, over the keys

        KeyPressFx _press;                       // the theme's bursts, drawn in _fx
        KeyPressStyle _pressStyle;
        Color[] _pressColors;
        readonly Dictionary<string, Button> _powerUpButtons = new Dictionary<string, Button>();
        bool _built;
        Sprite _specialCap, _shiftArmedCap;
        Sprite _frame;                 // the chosen theme's frame, drawn behind the keys
        Sprite _frameArt;              // the same art, cut so only its plain middle stretches
        RectTransform _frameRt;        // where it is drawn, behind the keys
        Image _frameImage;
        bool _fitting;                 // the panel's height is being set: no refit from inside it
        static readonly Dictionary<Sprite, Sprite> _cutFrames = new Dictionary<Sprite, Sprite>();
        Vector4 _keysArea;             // where the keys sit in it: left, top, right, bottom
        float _seat;                   // where its solid top starts, as a share down from its top
        float _plainHeight = -1f;      // the panel's height as set up, before any frame grew it
        Color _typedTop, _typedFace, _typedLip, _typedText;   // clear: the space bar's

        /// <summary>
        /// How far below the panel's top edge the keyboard's visible surface starts, in the
        /// panel's units. Zero for the plain panel; with a theme's frame, the strip above
        /// its solid top only holds decorations, so things standing on the keyboard stand
        /// lower.
        /// </summary>
        public float SurfaceDrop
        {
            get
            {
                if (_frameArt == null) return 0f;
                return _seat * _frameArt.rect.height * FrameScale(((RectTransform)transform).rect.width);
            }
        }

        /// <summary>
        /// How much taller than its set-up height the panel is, in its units: what a theme's
        /// frame added round the keys. Zero for the plain keyboard.
        /// </summary>
        public float Growth
        {
            get { return _plainHeight > 0f ? ((RectTransform)transform).rect.height - _plainHeight : 0f; }
        }

        /// <summary>
        /// The space bar's keycap as built for the theme in use, its text colour and lip:
        /// the typed letters above the keyboard wear it, so each theme's row matches its
        /// keyboard. Null when the keys use a plain key sprite instead of drawn caps.
        /// </summary>
        public Sprite TypedCap(out Color text, out Color outline, out float lipUnits)
        {
            bool own = _typedFace.a > 0f;
            var face = own ? _typedFace : spaceKeyColor;
            var top = own && _typedTop.a > 0f ? _typedTop : (own ? Color.Lerp(face, Color.white, 0.25f) : spaceKeyTop);
            var lip = own && _typedLip.a > 0f ? _typedLip : (own ? Color.Lerp(face, Color.black, 0.35f) : spaceKeyLip);
            text = own && _typedText.a > 0f ? _typedText : spaceTextColor;
            outline = Color.Lerp(lip, Color.black, 0.45f);
            lipUnits = spaceLip;
            return Cap(face, lip, spaceLip, top);
        }

        /// <summary>Where a power-up key sits, so collected orbs know what to fly to.</summary>
        /// <summary>
        /// Arms or disarms Shift, and shows it: the key tints, and every letter cap
        /// switches case. The caps matter — this game asks the player to type a case, so
        /// a keyboard that always reads the same whatever the modifier is doing would be
        /// hiding the one thing they need to see.
        /// </summary>
        public void SetShift(bool on)
        {
            if (_shift == on) return;
            _shift = on;

            for (int i = 0; i < _letterLabels.Count; i++)
            {
                if (_letterLabels[i] == null) continue;
                _letterLabels[i].text = on
                    ? char.ToUpperInvariant(_letterChars[i]).ToString()
                    : _letterChars[i].ToString();
            }

            if (_shiftButton != null)
            {
                var img = _shiftButton.GetComponent<Image>();
                if (img == null) { }
                else if (keySprite != null) img.color = on ? shiftArmedColor : spaceKeyColor;
                else img.sprite = on ? _shiftArmedCap : _specialCap;
            }
        }

        public RectTransform GetPowerUpRect(string name)
        {
            Button b;
            if (_powerUpButtons.TryGetValue(name, out b) && b != null) return (RectTransform)b.transform;
            return null;
        }

        /// <summary>Greys a power-up key out, e.g. when it has no charges.</summary>
        public void SetPowerUpInteractable(string name, bool on)
        {
            Button b;
            if (!_powerUpButtons.TryGetValue(name, out b) || b == null) return;
            b.interactable = on;
            // Greyed by the button's disabled tint, and faded as a whole, count and all.
            var g = b.GetComponent<CanvasGroup>();
            if (g != null) g.alpha = on ? 1f : powerUpEmptyAlpha;
        }

        /// <summary>
        /// Greys the key out at zero charges. The count itself shows on the power-up's pill
        /// in the game's corner.
        /// </summary>
        public void SetPowerUpCharges(string name, int charges)
        {
            SetPowerUpInteractable(name, charges > 0);
        }

        public void Build()
        {
            Build(KeyboardChoice.Current);
        }

        /// <summary>
        /// Builds the keys dressed in this theme rather than the chosen one. The shop
        /// uses it to show each theme exactly as it looks in the game.
        /// </summary>
        public void Build(ShopCatalog.KeyboardTheme theme)
        {
            var rt = (RectTransform)transform;
            ApplyTheme(theme);
            FitHeight(rt);

            var panel = GetComponent<Image>();
            if (panel != null)
            {
                if (_frame != null)
                {
                    // The theme's frame is drawn behind the keys, on its own (see AddFrame).
                    panel.sprite = null;
                    panel.type = Image.Type.Simple;
                    panel.color = Color.clear;
                }
                else UiFactory.Dress(panel, panelColor);
            }

            for (int i = rt.childCount - 1; i >= 0; i--) Destroy(rt.GetChild(i).gameObject);
            _frameRt = null;
            _frameImage = null;
            if (_frame != null) AddFrame(rt);
            _keys.Clear();
            _powerUpButtons.Clear();
            _letterLabels.Clear();
            _letterChars.Clear();
            _letterKeys.Clear();
            _press = null;
            _backspaceKey = null;
            _shift = false;
            // Shift and del wear the space bar's colours.
            _specialCap = Cap(spaceKeyColor, spaceKeyLip, keyLip, spaceKeyTop);
            _shiftArmedCap = Cap(shiftArmedColor, shiftArmedLip, keyLip);

            // Row 0 and 1 — plain letters.
            for (int row = 0; row < 2 && row < letterRows.Length; row++)
            {
                string line = letterRows[row];
                for (int i = 0; i < line.Length; i++) AddLetter(rt, line[i], row, i);
            }

            // Row 2 — shift, letters, backspace.
            AddSpecial(rt, Kind.Shift, shiftGlyph, 2, -1);
            if (letterRows.Length > 2)
            {
                string line = letterRows[2];
                for (int i = 0; i < line.Length; i++) AddLetter(rt, line[i], 2, i);
            }
            AddSpecial(rt, Kind.Backspace, backspaceGlyph, 2, -1);

            // Row 3 — power-ups flanking the space bar. 123, globe and return were removed:
            // single words are typed and submit happens automatically on match.
            if (showPowerUpKeys)
                for (int i = 0; i < powerUpsLeft.Length; i++) AddPowerUp(rt, powerUpsLeft[i], Kind.PowerUpLeft, i);
            AddSpecial(rt, Kind.Space, spaceGlyph, 3, -1);
            if (showPowerUpKeys)
                for (int i = 0; i < powerUpsRight.Length; i++) AddPowerUp(rt, powerUpsRight[i], Kind.PowerUpRight, i);

            // The keys can shine; the bursts draw over them all.
            if (pressEffects)
            {
                foreach (var k in _keys) UiShine.On(k.Rt.GetComponent<Image>(), 0f);
                _fx = UiFactory.Rect(rt, "PressFx");
                _fx.anchorMin = Vector2.zero;
                _fx.anchorMax = Vector2.one;
                _fx.offsetMin = _fx.offsetMax = Vector2.zero;
                _fx.SetAsLastSibling();
                // The theme's deeper colour (its typed letters' lip), so the ring shows
                // on pale keys too.
                var deep = _typedLip.a > 0f ? _typedLip : spaceKeyLip;
                _press = new KeyPressFx(_fx, _pressStyle, deep, _pressColors, new KeyPressFx.Tuning
                {
                    Amount = pressAmount, Size = pressSize, Reach = pressDistance,
                    Duration = pressDuration, RingAlpha = pressRingAlpha
                });
            }

            _built = true;
            Layout();
        }

        // ------------------------------------------------------------------ press effects

        /// <summary>The key for this letter flashes its press effect (from screen or a hardware keyboard).</summary>
        public void PlayPress(char c)
        {
            RectTransform key;
            if (_letterKeys.TryGetValue(char.ToLowerInvariant(c), out key)) PlayPress(key);
        }

        public void PlayBackspacePress()
        {
            if (_backspaceKey != null) PlayPress(_backspaceKey);
        }

        /// <summary>A shine across the key, a ring out from it, and its theme's burst.</summary>
        void PlayPress(RectTransform key)
        {
            if (!pressEffects || _press == null || key == null) return;
            var shine = key.GetComponent<UiShine>();
            if (shine != null) shine.Play(0.32f);
            var size = key.rect.size;
            // Keys hang from the panel's top left, as the burst layer's children do.
            _press.Play(key.anchoredPosition + new Vector2(size.x * 0.5f, -size.y * 0.5f),
                        Mathf.Max(size.x, size.y));
        }

        void Update()
        {
            // A long frame (a hitch, or loading) moves the bursts on no more than a
            // twentieth of a second, so one never vanishes before it is seen.
            if (_press != null) _press.Update(Mathf.Min(Time.unscaledDeltaTime, 0.05f));
        }


        void AddLetter(RectTransform parent, char c, int row, int slot)
        {
            char lower = char.ToLowerInvariant(c);
            var btn = CapButton(parent, "Key_" + lower, lower.ToString(), keyFontSize,
                                letterKeyColor, Cap(letterKeyColor, letterKeyLip, keyLip),
                                keyTextColor, keyLip);
            char captured = lower;   // capture before the closure
            btn.onClick.AddListener(delegate
            {
                // The keyboard applies the shift and emits the finished character, so
                // everything downstream receives one char and never has to know about
                // modifier state.
                var h = KeyPressed;
                if (h != null) h(_shift ? char.ToUpperInvariant(captured) : captured);
                if (_shift) SetShift(false);
            });

            var lbl = btn.GetComponentInChildren<TMPro.TMP_Text>();
            if (lbl != null) { _letterLabels.Add(lbl); _letterChars.Add(lower); }
            _letterKeys[lower] = (RectTransform)btn.transform;
            _keys.Add(new Key { Rt = (RectTransform)btn.transform, Kind = Kind.Letter, Row = row, Slot = slot });
        }

        void AddSpecial(RectTransform parent, Kind kind, string glyph, int row, int slot)
        {
            Button btn;
            if (kind == Kind.Space)
            {
                btn = CapButton(parent, "Key_" + kind, glyph, keyFontSize * 0.85f, spaceKeyColor,
                                Cap(spaceKeyColor, spaceKeyLip, spaceLip, spaceKeyTop),
                                spaceTextColor, spaceLip);
            }
            else
            {
                // Just the icon, centred on the face, in the space bar's colours.
                btn = CapButton(parent, "Key_" + kind, "", keyFontSize * 0.62f, spaceKeyColor,
                                _specialCap, spaceTextColor, keyLip);
                var label = btn.GetComponentInChildren<TMPro.TMP_Text>();
                var face = label != null ? (RectTransform)label.rectTransform.parent : (RectTransform)btn.transform;
                if (label != null) label.gameObject.SetActive(false);
                var icon = UiFactory.Rect(face, "Icon");
                icon.anchorMin = new Vector2(0.2f, 0.2f);
                icon.anchorMax = new Vector2(0.8f, 0.8f);
                icon.offsetMin = Vector2.zero;
                icon.offsetMax = Vector2.zero;
                var img = icon.gameObject.AddComponent<Image>();
                img.sprite = kind == Kind.Shift ? KeyArt.ShiftArrow() : KeyArt.Backspace();
                img.preserveAspect = true;
                img.color = spaceTextColor;
                img.raycastTarget = false;
            }
            var keyRt = (RectTransform)btn.transform;
            if (kind == Kind.Backspace) _backspaceKey = keyRt;
            // Space does nothing but show it was pressed; shift's own press shows here
            // too. Letters and delete show theirs when the game takes the keystroke.
            if (kind == Kind.Space || kind == Kind.Shift)
                btn.onClick.AddListener(delegate { PlayPress(keyRt); });
            if (kind == Kind.Backspace)
            {
                btn.onClick.AddListener(delegate
                {
                    var h = BackspacePressed;
                    if (h != null) h();
                });
            }
            if (kind == Kind.Shift)
            {
                _shiftButton = btn;
                btn.onClick.AddListener(delegate { SetShift(!_shift); });
            }
            // Space is deliberately inert: it animates on press and does nothing.
            _keys.Add(new Key { Rt = (RectTransform)btn.transform, Kind = kind, Row = row, Slot = slot });
        }

        /// <summary>
        /// Takes a bought keyboard theme's colours. The original theme keeps whatever is
        /// set on this component, so tuning the look in the Inspector still works.
        /// </summary>
        void ApplyTheme(ShopCatalog.KeyboardTheme t)
        {
            _frame = null;
            _frameArt = null;
            _typedTop = _typedFace = _typedLip = _typedText = Color.clear;
            _pressStyle = KeyPressStyle.Sparkles;
            _pressColors = null;
            if (t != null)
            {
                _pressStyle = t.pressStyle;
                _pressColors = t.pressColors;
                _typedTop = t.typedTop;
                _typedFace = t.typedFace;
                _typedLip = t.typedLip;
                _typedText = t.typedText;
            }
            if (t == null || t.keepSceneColours) return;
            _frame = t.frame;
            _keysArea = t.keysArea;
            _seat = t.seat;
            // A frame with no open middle to speak of cannot hold the keys: plain panel.
            if (_frame != null && (_keysArea.z - _keysArea.x < 0.05f || _keysArea.w - _keysArea.y < 0.05f))
                _frame = null;
            _frameArt = _frame != null ? CutFrame(_frame, _keysArea) : null;
            panelColor = t.panel;
            letterKeyColor = t.letterFace;
            letterKeyLip = t.letterLip;
            keyTextColor = t.keyText;
            specialKeyColor = t.specialFace;
            specialKeyLip = t.specialLip;
            specialTextColor = t.specialText;
            spaceKeyTop = t.spaceTop;
            spaceKeyColor = t.spaceFace;
            spaceKeyLip = t.spaceLip;
            spaceTextColor = t.spaceText;
        }

        /// <summary>The drawn keycap for these colours; null when a key sprite overrides it.</summary>
        Sprite Cap(Color face, Color lip, float lipUnits, Color? top = null)
        {
            if (keySprite != null) return null;
            Color faceTop = top ?? Color.Lerp(face, Color.white, 0.08f);
            return KeyArt.KeyCap(faceTop, face, lip, lipUnits, keyCornerRadius);
        }

        /// <summary>
        /// A key on a raised cap. The cap carries its own colours, so the Image is left
        /// white (and only the press darkens it); the label sits on the face, above the lip.
        /// With a key sprite set, falls back to that sprite tinted the key's colour.
        /// </summary>
        Button CapButton(RectTransform parent, string name, string glyph, float size,
                         Color face, Sprite cap, Color text, float lipUnits)
        {
            if (cap == null)
                return UiFactory.KeyButton(parent, name, glyph, size, face, text, keySprite);
            var btn = UiFactory.KeyButton(parent, name, glyph, size, Color.white, text, cap);
            var label = btn.GetComponentInChildren<TMPro.TMP_Text>();
            if (label != null)
            {
                var faceRt = UiFactory.Rect((RectTransform)btn.transform, "Face");
                faceRt.anchorMin = Vector2.zero;
                faceRt.anchorMax = Vector2.one;
                faceRt.offsetMin = new Vector2(0f, KeyArt.FaceInset(lipUnits));
                faceRt.offsetMax = Vector2.zero;
                label.rectTransform.SetParent(faceRt, false);
            }
            return btn;
        }

        /// <summary>
        /// A power-up key, on the same cap as the letters, its picture centred on the face.
        /// Its charges show on its pill in the game's corner, not on the key; with none left
        /// the key is greyed out and faded.
        /// </summary>
        void AddPowerUp(RectTransform parent, string name, Kind kind, int slot)
        {
            var btn = CapButton(parent, "PowerUp_" + name, "", keyFontSize,
                                letterKeyColor, Cap(letterKeyColor, letterKeyLip, keyLip),
                                keyTextColor, keyLip);
            var colors = btn.colors;
            colors.disabledColor = new Color(0.72f, 0.72f, 0.72f, 1f);
            btn.colors = colors;
            var brt = (RectTransform)btn.transform;
            var label = btn.GetComponentInChildren<TMPro.TMP_Text>();
            var face = label != null ? (RectTransform)label.rectTransform.parent : brt;
            if (label != null) label.gameObject.SetActive(false);

            var sprite = PowerUpColors.Icon(name);
            if (sprite == null && name == "Slash") sprite = UiFactory.ClawSlash();
            if (sprite != null)
            {
                var icon = UiFactory.Rect(face, "Icon");
                icon.anchorMin = new Vector2(0.16f, 0.16f);
                icon.anchorMax = new Vector2(0.84f, 0.84f);
                icon.offsetMin = icon.offsetMax = Vector2.zero;
                var img = icon.gameObject.AddComponent<Image>();
                img.sprite = sprite;
                img.preserveAspect = true;
                img.raycastTarget = false;
            }

            string captured = name;
            btn.onClick.AddListener(delegate
            {
                PlayPress(brt);
                var h = PowerUpPressed;
                if (h != null) h(captured);
            });

            btn.gameObject.AddComponent<CanvasGroup>();
            _powerUpButtons[name] = btn;
            _keys.Add(new Key { Rt = brt, Kind = kind, Row = 3, Slot = slot });
        }

        /// <summary>
        /// The home bar's height when the keyboard stands on the screen's foot: the
        /// keyboard grows by however much its bottom margin falls short of it, so the bottom
        /// row sits above the bar at its usual size. Zero in the editor and on phones
        /// without a home bar.
        /// </summary>
        float HomeBar()
        {
            var rt = (RectTransform)transform;
            if (rt.anchorMax.y > 0.001f || rt.pivot.y > 0.001f || Mathf.Abs(rt.anchoredPosition.y) > 0.5f) return 0f;
            var canvas = GetComponentInParent<Canvas>();
            return canvas != null ? SafeArea.Bottom((RectTransform)canvas.rootCanvas.transform) : 0f;
        }

        // ------------------------------------------------------------------ a theme's frame
        //
        // The keys of every keyboard stand exactly where the plain one's do: same size, same
        // gaps, same distance from the screen's edges. A theme's frame is drawn behind them
        // and never squeezed or pulled out of shape. Its art is scaled evenly until its open
        // middle is as wide as the keys' block, so its side borders fall off the screen's
        // edges; its decorated top stands above the top row and its bottom border lies under
        // the space bar. Only the plain middle band is stretched, and only in height, to
        // reach from one to the other.

        /// <summary>
        /// The frame's art cut into three bands (top border, open middle, bottom border) at
        /// the edges of its keys' area, so that drawn sliced only the middle stretches.
        /// </summary>
        static Sprite CutFrame(Sprite frame, Vector4 area)
        {
            Sprite cut;
            if (_cutFrames.TryGetValue(frame, out cut) && cut != null) return cut;
            var tex = frame.texture;
            var r = frame.rect;
            if (r.xMax > tex.width + 0.5f || r.yMax > tex.height + 0.5f) r = new Rect(0f, 0f, tex.width, tex.height);
            // Borders are left, bottom, right, top.
            var border = new Vector4(0f, (1f - area.w) * r.height, 0f, area.y * r.height);
            cut = Sprite.Create(tex, r, new Vector2(0.5f, 0.5f), frame.pixelsPerUnit, 0, SpriteMeshType.FullRect, border);
            cut.name = frame.name + " (cut)";
            _cutFrames[frame] = cut;
            return cut;
        }

        /// <summary>Panel units per pixel of the frame's art, at this panel width.</summary>
        float FrameScale(float w)
        {
            if (_frameArt == null) return 1f;
            float open = (_keysArea.z - _keysArea.x) * _frameArt.rect.width;
            return open > 1f && w > 1f ? Mathf.Max(0.01f, (w - 2f * sidePadding) / open) : 1f;
        }

        /// <summary>How tall the frame's top border stands above the keys, in panel units.</summary>
        float FrameTop(float w)
        {
            return _frameArt != null ? _keysArea.y * _frameArt.rect.height * FrameScale(w) : 0f;
        }

        /// <summary>
        /// The frame's picture, behind the keys. It is wider than the panel, so it is drawn
        /// inside a mask the panel's size: nothing of it spills over a shop card's edge.
        /// </summary>
        void AddFrame(RectTransform rt)
        {
            var clip = UiFactory.Rect(rt, "Frame");
            clip.anchorMin = Vector2.zero;
            clip.anchorMax = Vector2.one;
            clip.offsetMin = clip.offsetMax = Vector2.zero;
            clip.gameObject.AddComponent<RectMask2D>();
            clip.SetAsFirstSibling();

            _frameRt = UiFactory.Rect(clip, "Art");
            _frameImage = _frameRt.gameObject.AddComponent<Image>();
            _frameImage.sprite = _frameArt;
            _frameImage.type = Image.Type.Sliced;
            _frameImage.fillCenter = true;
            _frameImage.color = Color.white;
            _frameImage.raycastTarget = false;
        }

        /// <summary>Lays the frame round the keys' block; see the note above.</summary>
        void PlaceFrame(float w, float h, float padB)
        {
            if (_frameRt == null || _frameArt == null) return;
            float s = FrameScale(w);
            float fw = _frameArt.rect.width * s;
            float foot = (1f - _keysArea.w) * _frameArt.rect.height * s;
            // Its bottom border lies under the keys' bottom margin, running off the screen's
            // foot where it is deeper than that; where the margin is the deeper (a home bar),
            // the frame stands on the foot and its middle makes up the difference.
            float bottom = Mathf.Min(0f, padB - foot);
            _frameRt.anchorMin = _frameRt.anchorMax = Vector2.zero;
            _frameRt.pivot = Vector2.zero;
            _frameRt.anchoredPosition = new Vector2(sidePadding - _keysArea.x * fw, bottom);
            _frameRt.sizeDelta = new Vector2(fw, h - bottom);
            // Sliced borders are drawn at the art's own size; this makes that size the scale
            // the rest of it is drawn at.
            _frameImage.pixelsPerUnitMultiplier = 1f / Mathf.Max(0.0001f, s * _frameImage.pixelsPerUnit);
        }

        /// <summary>
        /// The keys keep the plain keyboard's places, measured up from the screen's foot. A
        /// theme's frame stands its top border above them, so the panel grows taller by
        /// just that much, less the plain panel's own top margin. It grows up from its foot,
        /// and what stands on its top (the animal, the words' floor) rises with it. Either
        /// way it also grows by whatever clears the home bar.
        /// </summary>
        void FitHeight(RectTransform rt)
        {
            if (_plainHeight < 0f) _plainHeight = rt.rect.height;
            if (_plainHeight <= 1f) return;
            float height = _plainHeight + Mathf.Max(0f, HomeBar() - bottomPadding);
            if (_frameArt != null && rt.rect.width > 1f)
                height += FrameTop(rt.rect.width) - topPadding;
            if (Mathf.Abs(rt.rect.height - height) > 0.5f)
            {
                _fitting = true;
                rt.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, height);
                _fitting = false;
            }
        }

        /// <summary>
        /// Positions every key from the panel's live rect, so dragging the panel in the
        /// Inspector — or a resolution/orientation change — re-lays the keyboard.
        /// </summary>
        public void Layout()
        {
            if (!_built || _keys.Count == 0) return;

            var rt = (RectTransform)transform;
            float w = rt.rect.width;
            float h = rt.rect.height;
            if (w <= 1f || h <= 1f) return;   // canvas not sized yet; OnRectTransformDimensionsChange will retry

            // The same margins for every keyboard. A theme's frame only swaps the top one
            // for its own top border, which the panel has grown taller to hold.
            float padL = sidePadding, padR = sidePadding, padT = topPadding, padB = Mathf.Max(bottomPadding, HomeBar());
            float gapY = rowGap;
            if (_frameArt != null)
            {
                padT = FrameTop(w);
                PlaceFrame(w, h, padB);
            }
            float innerW = w - padL - padR;

            float kw = (innerW - 9f * keyGap) / 10f;
            float kh = (h - padT - padB - 3f * gapY) / 4f;
            float modW = kw * modifierWidthMul;

            int row1Count = letterRows.Length > 1 ? letterRows[1].Length : 0;
            int row2Count = letterRows.Length > 2 ? letterRows[2].Length : 0;
            float row1X0 = padL + (innerW - (row1Count * kw + Mathf.Max(0, row1Count - 1) * keyGap)) * 0.5f;
            float row2X0 = padL + (innerW - (row2Count * kw + Mathf.Max(0, row2Count - 1) * keyGap)) * 0.5f;

            // Row 3: [power-ups] [space fills the gap] [power-ups], flush to both margins.
            int nL = showPowerUpKeys ? powerUpsLeft.Length : 0;
            int nR = showPowerUpKeys ? powerUpsRight.Length : 0;
            float leftBlock = nL > 0 ? nL * kw + nL * keyGap : 0f;              // includes trailing gap
            float rightBlock = nR > 0 ? nR * kw + nR * keyGap : 0f;             // includes leading gap
            float spaceX = padL + leftBlock;
            float spaceW = Mathf.Max(kw, innerW - leftBlock - rightBlock);
            float rightFirstX = w - padR - nR * kw - Mathf.Max(0, nR - 1) * keyGap;

            for (int i = 0; i < _keys.Count; i++)
            {
                Key k = _keys[i];
                float y = padT + k.Row * (kh + gapY);
                float x;
                float kwThis = kw;

                switch (k.Kind)
                {
                    case Kind.Letter:
                        if (k.Row == 0) x = padL + k.Slot * (kw + keyGap);
                        else if (k.Row == 1) x = row1X0 + k.Slot * (kw + keyGap);
                        else x = row2X0 + k.Slot * (kw + keyGap);
                        break;
                    case Kind.Shift:
                        x = padL; kwThis = modW; break;
                    case Kind.Backspace:
                        kwThis = modW; x = w - padR - modW; break;
                    case Kind.PowerUpLeft:
                        x = padL + k.Slot * (kw + keyGap); break;
                    case Kind.PowerUpRight:
                        x = rightFirstX + k.Slot * (kw + keyGap); break;
                    default: // Space
                        x = spaceX; kwThis = spaceW; break;
                }

                // Anchored to the panel's top-left so every number above reads as
                // "distance from the top-left corner", the way the mock is read.
                k.Rt.anchorMin = new Vector2(0f, 1f);
                k.Rt.anchorMax = new Vector2(0f, 1f);
                k.Rt.pivot = new Vector2(0f, 1f);
                k.Rt.sizeDelta = new Vector2(kwThis, kh);
                k.Rt.anchoredPosition = new Vector2(x, -y);
            }
        }

        protected void OnRectTransformDimensionsChange()
        {
            if (!_built || _fitting) return;
            // A frame's top border is as tall as the panel's width makes it.
            if (_frameArt != null) FitHeight((RectTransform)transform);
            Layout();
        }

#if UNITY_EDITOR
        void OnValidate()
        {
            if (Application.isPlaying && _built) Layout();
        }
#endif
    }
}
