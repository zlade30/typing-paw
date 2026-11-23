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
        [Tooltip("Gap between key rows when a keyboard theme's frame is shown: tighter, as the " +
                 "frame's border takes some of the height.")]
        [SerializeField] float framedRowGap = 12f;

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
        readonly Dictionary<string, TMPro.TMP_Text> _powerUpCharges = new Dictionary<string, TMPro.TMP_Text>();
        bool _built;
        Sprite _specialCap, _shiftArmedCap;
        Sprite _frame;                 // the chosen theme's frame, drawn behind the keys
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
            get { return _frame != null ? _seat * ((RectTransform)transform).rect.height : 0f; }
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
        /// Shows how many uses are banked and greys the key out at zero, so the player can
        /// see what a coloured word earned them.
        /// </summary>
        public void SetPowerUpCharges(string name, int charges)
        {
            TMPro.TMP_Text t;
            if (_powerUpCharges.TryGetValue(name, out t) && t != null)
                t.text = Mathf.Max(0, charges).ToString();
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
                    // The theme's frame fills the keyboard; the keys sit in its open middle.
                    panel.sprite = _frame;
                    panel.type = Image.Type.Simple;
                    panel.preserveAspect = false;
                    panel.color = Color.white;
                }
                else UiFactory.Dress(panel, panelColor);
            }

            for (int i = rt.childCount - 1; i >= 0; i--) Destroy(rt.GetChild(i).gameObject);
            _keys.Clear();
            _powerUpButtons.Clear();
            _powerUpCharges.Clear();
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
            for (int i = 0; i < powerUpsLeft.Length; i++) AddPowerUp(rt, powerUpsLeft[i], Kind.PowerUpLeft, i);
            AddSpecial(rt, Kind.Space, spaceGlyph, 3, -1);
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
        /// A power-up key, on the same cap as the letters: its picture on the face, and its
        /// charges in the corner in the power-up's own colour (as on its pill in the game's
        /// corner). With none left it shows 0 and is greyed out and faded.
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
                icon.anchorMin = new Vector2(0.1f, 0.24f);
                icon.anchorMax = new Vector2(0.76f, 0.92f);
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

            // The count in the bottom right corner, bold in the power-up's colour. TypingGame drives it.
            var badge = UiFactory.Rect(face, "Charges");
            badge.anchorMin = new Vector2(0.38f, 0f);
            badge.anchorMax = new Vector2(0.97f, 0.46f);
            badge.offsetMin = badge.offsetMax = Vector2.zero;
            var ct = UiFactory.Label(badge, "Label", "0", keyFontSize * 0.7f, PowerUpColors.For(name));
            ct.fontStyle = TMPro.FontStyles.Bold;
            ct.alignment = TMPro.TextAlignmentOptions.BottomRight;
            ct.outlineWidth = 0.2f;
            ct.outlineColor = letterKeyColor;
            // Auto-sized because a two-digit count is nearly twice as wide as a one-digit
            // one, and the badge is a corner of a key, not a field that can grow.
            ct.enableAutoSizing = true;
            ct.fontSizeMax = keyFontSize * 0.7f;
            ct.fontSizeMin = keyFontSize * 0.42f;
            _powerUpCharges[name] = ct;

            btn.gameObject.AddComponent<CanvasGroup>();
            _powerUpButtons[name] = btn;
            _keys.Add(new Key { Rt = brt, Kind = kind, Row = 3, Slot = slot });
        }

        /// <summary>
        /// A theme's frame takes room round the keys for its border and decorations, so the
        /// panel grows taller by just that much: the keys keep the height they have on the
        /// plain keyboard. The panel grows up from its foot, and what stands on its top (the
        /// animal, the words' floor) rises with it. The plain keyboard goes back to the height
        /// it was set up with.
        /// </summary>
        void FitHeight(RectTransform rt)
        {
            if (_plainHeight < 0f) _plainHeight = rt.rect.height;
            if (_plainHeight <= 1f) return;
            float height = _plainHeight;
            float share = _keysArea.w - _keysArea.y;
            if (_frame != null && share > 0.05f)
            {
                // The keys' height on the plain keyboard, and the frame tall enough that its
                // open middle holds four rows of them.
                float key = (_plainHeight - topPadding - bottomPadding - 3f * rowGap) / 4f;
                height = (4f * key + 3f * framedRowGap) / share;
            }
            if (Mathf.Abs(rt.rect.height - height) > 0.5f)
                rt.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, height);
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

            // Margins: the panel's own, or, with a theme's frame, its open middle.
            float padL = sidePadding, padR = sidePadding, padT = topPadding, padB = bottomPadding;
            float gapY = rowGap;
            if (_frame != null)
            {
                padL = _keysArea.x * w;
                padT = _keysArea.y * h;
                padR = (1f - _keysArea.z) * w;
                padB = (1f - _keysArea.w) * h;
                gapY = framedRowGap;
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
            int nL = powerUpsLeft.Length, nR = powerUpsRight.Length;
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
            if (_built) Layout();
        }

#if UNITY_EDITOR
        void OnValidate()
        {
            if (Application.isPlaying && _built) Layout();
        }
#endif
    }
}
