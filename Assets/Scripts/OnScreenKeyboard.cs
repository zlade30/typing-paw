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
        [SerializeField] string backspaceGlyph = "del";
        [SerializeField] string spaceGlyph = "space";

        [Header("Power-ups (flank the space bar)")]
        [SerializeField] string[] powerUpsLeft = { "Fire", "Ice" };
        [SerializeField] string[] powerUpsRight = { "Slash", "Turtle" };
        [SerializeField] string powerUpResourcePrefix = "PowerUps/";
        [SerializeField] Color powerUpKeyColor = Color.white;
        [Tooltip("Each power-up key's background is Resources/<prefix><name><this>, a 9-sliced " +
                 "tile, so it stretches to the key's height. Missing → the plain key sprite.")]
        [SerializeField] string powerUpTileSuffix = "Tile";
        [Tooltip("How far the icon sits in from the key's edges, as a share of its width. " +
                 "Matches where the art sat in the tile it was cut from.")]
        [SerializeField, Range(0f, 0.4f)] float powerUpIconInset = 0.105f;
        [SerializeField] Color chargeTextColor = new Color(0.27f, 0.20f, 0.16f, 1f);

        [Header("Metrics (reference units)")]
        [SerializeField] float sidePadding = 8f;
        [SerializeField] float topPadding = 16f;
        [SerializeField] float bottomPadding = 32f;
        [SerializeField] float keyGap = 13f;
        [SerializeField] float rowGap = 24f;
        [SerializeField] float modifierWidthMul = 1.58f;
        [SerializeField] float keyFontSize = 38f;

        [Header("Colours")]
        [SerializeField] Color panelColor = new Color(0.84f, 0.82f, 0.78f, 1f);
        [SerializeField] Color letterKeyColor = Color.white;
        [SerializeField] Color specialKeyColor = new Color(0.72f, 0.70f, 0.67f, 1f);
        [SerializeField] Color keyTextColor = new Color(0.27f, 0.20f, 0.16f, 1f);
        [SerializeField] Sprite keySprite;

        readonly List<Key> _keys = new List<Key>();
        readonly Dictionary<string, Button> _powerUpButtons = new Dictionary<string, Button>();
        readonly Dictionary<string, TMPro.TMP_Text> _powerUpCharges = new Dictionary<string, TMPro.TMP_Text>();
        bool _built;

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
                if (img != null) img.color = on ? shiftArmedColor : specialKeyColor;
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
            if (_powerUpButtons.TryGetValue(name, out b) && b != null) b.interactable = on;
        }

        /// <summary>
        /// Shows how many uses are banked and greys the key out at zero, so the player can
        /// see what a coloured word earned them.
        /// </summary>
        public void SetPowerUpCharges(string name, int charges)
        {
            TMPro.TMP_Text t;
            if (_powerUpCharges.TryGetValue(name, out t) && t != null)
            {
                t.text = charges > 0 ? charges.ToString() : "";
                t.gameObject.SetActive(charges > 0);
            }
            SetPowerUpInteractable(name, charges > 0);
        }

        public void Build()
        {
            var rt = (RectTransform)transform;

            var panel = GetComponent<Image>();
            if (panel != null) UiFactory.Dress(panel, panelColor);

            for (int i = rt.childCount - 1; i >= 0; i--) Destroy(rt.GetChild(i).gameObject);
            _keys.Clear();
            _powerUpButtons.Clear();
            _powerUpCharges.Clear();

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

            _built = true;
            Layout();
        }

        void AddLetter(RectTransform parent, char c, int row, int slot)
        {
            char lower = char.ToLowerInvariant(c);
            var btn = UiFactory.KeyButton(parent, "Key_" + lower, lower.ToString(),
                                          keyFontSize, letterKeyColor, keyTextColor, keySprite);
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
            _keys.Add(new Key { Rt = (RectTransform)btn.transform, Kind = Kind.Letter, Row = row, Slot = slot });
        }

        void AddSpecial(RectTransform parent, Kind kind, string glyph, int row, int slot)
        {
            var btn = UiFactory.KeyButton(parent, "Key_" + kind, glyph,
                                          keyFontSize * 0.62f, specialKeyColor, keyTextColor, keySprite);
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

        void AddPowerUp(RectTransform parent, string name, Kind kind, int slot)
        {
            var tile = Resources.Load<Sprite>(powerUpResourcePrefix + name + powerUpTileSuffix);
            var btn = UiFactory.IconButton(parent, "PowerUp_" + name,
                                           UiFactory.LoadIcon(powerUpResourcePrefix + name,
                                                              name == "Slash" ? UiFactory.ClawSlash() : null),
                                           powerUpKeyColor, tile != null ? tile : keySprite,
                                           tile != null ? powerUpIconInset : 0.12f);
            string captured = name;
            btn.onClick.AddListener(delegate
            {
                var h = PowerUpPressed;
                if (h != null) h(captured);
            });
            // Charge badge in the corner. Starts hidden; TypingGame drives it.
            var brt = (RectTransform)btn.transform;
            var badge = UiFactory.Rect(brt, "Charges");
            badge.anchorMin = new Vector2(0.42f, 0f);
            badge.anchorMax = new Vector2(1f, 0.42f);
            badge.offsetMin = Vector2.zero;
            badge.offsetMax = Vector2.zero;
            var ct = UiFactory.Label(badge, "Label", "", keyFontSize * 0.72f, chargeTextColor);
            // Auto-sized because a two-digit count is nearly twice as wide as a one-digit
            // one, and the badge is a corner of a key, not a field that can grow.
            ct.enableAutoSizing = true;
            ct.fontSizeMax = keyFontSize * 0.72f;
            ct.fontSizeMin = keyFontSize * 0.42f;
            ct.gameObject.SetActive(false);
            _powerUpCharges[name] = ct;

            _powerUpButtons[name] = btn;
            _keys.Add(new Key { Rt = brt, Kind = kind, Row = 3, Slot = slot });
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

            float kw = (w - 2f * sidePadding - 9f * keyGap) / 10f;
            float kh = (h - topPadding - bottomPadding - 3f * rowGap) / 4f;
            float modW = kw * modifierWidthMul;

            int row1Count = letterRows.Length > 1 ? letterRows[1].Length : 0;
            int row2Count = letterRows.Length > 2 ? letterRows[2].Length : 0;
            float row1X0 = (w - (row1Count * kw + Mathf.Max(0, row1Count - 1) * keyGap)) * 0.5f;
            float row2X0 = (w - (row2Count * kw + Mathf.Max(0, row2Count - 1) * keyGap)) * 0.5f;

            // Row 3: [power-ups] [space fills the gap] [power-ups], flush to both margins.
            int nL = powerUpsLeft.Length, nR = powerUpsRight.Length;
            float leftBlock = nL > 0 ? nL * kw + nL * keyGap : 0f;              // includes trailing gap
            float rightBlock = nR > 0 ? nR * kw + nR * keyGap : 0f;             // includes leading gap
            float spaceX = sidePadding + leftBlock;
            float spaceW = Mathf.Max(kw, w - 2f * sidePadding - leftBlock - rightBlock);
            float rightFirstX = w - sidePadding - nR * kw - Mathf.Max(0, nR - 1) * keyGap;

            for (int i = 0; i < _keys.Count; i++)
            {
                Key k = _keys[i];
                float y = topPadding + k.Row * (kh + rowGap);
                float x;
                float kwThis = kw;

                switch (k.Kind)
                {
                    case Kind.Letter:
                        if (k.Row == 0) x = sidePadding + k.Slot * (kw + keyGap);
                        else if (k.Row == 1) x = row1X0 + k.Slot * (kw + keyGap);
                        else x = row2X0 + k.Slot * (kw + keyGap);
                        break;
                    case Kind.Shift:
                        x = sidePadding; kwThis = modW; break;
                    case Kind.Backspace:
                        kwThis = modW; x = w - sidePadding - modW; break;
                    case Kind.PowerUpLeft:
                        x = sidePadding + k.Slot * (kw + keyGap); break;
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
