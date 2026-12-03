using System;
using System.Text;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace PawType
{
    /// <summary>
    /// The row of letter tiles above the keyboard, and the sole owner of what the player
    /// has typed so far. Tiles are pre-created once and shown/hidden, so a keystroke
    /// allocates nothing.
    ///
    /// The tiles dress as keycaps in the keyboard theme's space-bar colours (handed over
    /// with <see cref="SetCapLook"/>), so each theme's row matches its keyboard. A letter
    /// pops up out of the keyboard as it is typed; a wrong word is rejected with a red
    /// flash and a shake, then its letters tumble down and fade, while the row itself is
    /// already empty and ready for the next keystroke.
    /// </summary>
    public class TypedBuffer : MonoBehaviour
    {
        [Header("Look")]
        [SerializeField] int maxTiles = 14;
        [Tooltip("Space kept clear at each end of the row when tiles are shrunk to fit.")]
        [SerializeField] float rowPadding = 24f;
        [SerializeField] float tileWidth = 84f;
        [SerializeField] float tileHeight = 100f;
        [SerializeField] float tileGap = 14f;
        [SerializeField] float tileFontSize = 48f;
        [Tooltip("The plain tile, used until the keyboard hands over its theme's keycap.")]
        [SerializeField] Color tileColor = new Color(0.21f, 0.42f, 0.45f, 1f);
        [SerializeField] Color tileTextColor = Color.white;
        [SerializeField] Sprite tileSprite;
        [Tooltip("The rim round each letter on a keycap, in a dark shade of the cap's lip.")]
        [SerializeField, Range(0f, 0.4f)] float letterOutline = 0.16f;

        [Header("Typing a letter")]
        [Tooltip("How long a new letter takes to pop up into place, in seconds ...")]
        [SerializeField, Range(0.05f, 0.6f)] float popTime = 0.2f;
        [Tooltip("... how far below its place it starts, in canvas units ...")]
        [SerializeField] float popRise = 34f;
        [Tooltip("... and how far past full size it swells before settling.")]
        [SerializeField, Range(0f, 0.6f)] float popOvershoot = 0.22f;

        [Tooltip("A shine sweeps across each new letter as it pops up, taking this long ...")]
        [SerializeField, Range(0.1f, 1.2f)] float shineTime = 0.45f;
        [Tooltip("... and glitter twinkles on the letters, this much (0 for none).")]
        [SerializeField, Range(0f, 1f)] float tileGlitter = 0.7f;

        [Header("A wrong word")]
        [Tooltip("How long the rejected letters take to go, in seconds ...")]
        [SerializeField, Range(0.1f, 1.5f)] float rejectTime = 0.55f;
        [Tooltip("... the colour they flash ...")]
        [SerializeField] Color rejectColor = new Color(0.93f, 0.27f, 0.30f, 1f);
        [Tooltip("... how far the row shakes side to side ...")]
        [SerializeField] float rejectShake = 16f;
        [Tooltip("... and how far the letters fall as they fade.")]
        [SerializeField] float rejectDrop = 90f;

        readonly StringBuilder _sb = new StringBuilder(16);
        RectTransform[] _tiles;
        Image[] _images;
        TMP_Text[] _labels;
        UiShine[] _shines;
        Material _glitterMat;
        float[] _age;                 // seconds since each tile appeared
        float[] _restX;               // each tile's place along the row
        string _value = string.Empty;
        int _shownBefore;

        // The rejected letters: copies of the tiles as they were, animating out on their
        // own while the real row carries on.
        RectTransform _ghostRow;
        CanvasGroup _ghostGroup;
        RectTransform[] _ghosts;
        Image[] _ghostImages;
        TMP_Text[] _ghostLabels;
        Vector2[] _ghostAt;
        int _ghostCount;
        float _rejectAge = 99f;
        Color _tileTint, _textTint;
        Color _outline = new Color(0f, 0f, 0f, 0.6f);

        // A wrong letter left standing: the last tile shakes and flashes.
        int _wobbleTile = -1;
        float _wobbleAge = 99f;

        /// <summary>What has been typed, lowercase. Cached so matching allocates nothing.</summary>
        public string Value { get { return _value; } }

        public event Action<string> Changed;

        public void Build()
        {
            var rt = (RectTransform)transform;
            _tiles = new RectTransform[maxTiles];
            _images = new Image[maxTiles];
            _labels = new TMP_Text[maxTiles];
            _shines = new UiShine[maxTiles];
            _age = new float[maxTiles];
            _restX = new float[maxTiles];
            _tileTint = tileColor;
            _textTint = tileTextColor;

            _ghostRow = UiFactory.Rect(rt, "Rejected");
            _ghostGroup = _ghostRow.gameObject.AddComponent<CanvasGroup>();
            _ghostGroup.blocksRaycasts = false;
            _ghostGroup.interactable = false;
            _ghosts = new RectTransform[maxTiles];
            _ghostImages = new Image[maxTiles];
            _ghostLabels = new TMP_Text[maxTiles];
            _ghostAt = new Vector2[maxTiles];

            for (int i = 0; i < maxTiles; i++)
            {
                MakeTile(rt, "Tile" + i, out _tiles[i], out _images[i], out _labels[i]);
                _shines[i] = UiShine.On(_images[i], tileGlitter);
                _tiles[i].gameObject.SetActive(false);
                _age[i] = 99f;
                MakeTile(_ghostRow, "Ghost" + i, out _ghosts[i], out _ghostImages[i], out _ghostLabels[i]);
                _ghosts[i].gameObject.SetActive(false);
            }
            // The real row draws over the rejected letters falling away behind it.
            _ghostRow.SetAsFirstSibling();

            Refresh();
        }

        void MakeTile(RectTransform parent, string name, out RectTransform trt, out Image img, out TMP_Text label)
        {
            img = UiFactory.Panel(parent, name, tileColor, tileSprite);
            img.raycastTarget = false;
            trt = (RectTransform)img.transform;
            trt.anchorMin = new Vector2(0.5f, 0.5f);
            trt.anchorMax = new Vector2(0.5f, 0.5f);
            trt.pivot = new Vector2(0.5f, 0.5f);
            trt.sizeDelta = new Vector2(tileWidth, tileHeight);
            // The letter sits on the cap's face, above its lip.
            var face = UiFactory.Rect(trt, "Face");
            face.anchorMin = Vector2.zero;
            face.anchorMax = Vector2.one;
            face.offsetMin = Vector2.zero;
            face.offsetMax = Vector2.zero;
            label = UiFactory.Label(face, "Label", "", tileFontSize, tileTextColor);
            label.fontStyle = FontStyles.Bold;
        }

        /// <summary>
        /// Dresses the tiles as keycaps: the keyboard theme's space-bar cap and its text
        /// colour, with the letter on the cap's face above its lip. A null cap keeps the
        /// plain tile.
        /// </summary>
        public void SetCapLook(Sprite cap, Color text, Color outline, float lipUnits)
        {
            if (_tiles == null || cap == null) return;
            _tileTint = Color.white;
            _textTint = text;
            _outline = outline;
            // The letters glitter in their own colour: it shows on the cap, pale or dark.
            if (_glitterMat != null) Destroy(_glitterMat);
            _glitterMat = UiShine.WithGlitter(text);
            for (int i = 0; i < maxTiles; i++)
            {
                Dress(_images[i], _labels[i], cap, lipUnits);
                if (_glitterMat != null) UiShine.On(_images[i], tileGlitter, _glitterMat);
                Dress(_ghostImages[i], _ghostLabels[i], cap, lipUnits);
            }
        }

        void Dress(Image img, TMP_Text label, Sprite cap, float lipUnits)
        {
            img.sprite = cap;
            img.type = Image.Type.Sliced;
            img.pixelsPerUnitMultiplier = 1f;
            img.color = _tileTint;
            label.color = _textTint;
            // A thin dark rim, so a light letter holds on a light cap.
            label.outlineWidth = letterOutline;
            label.outlineColor = _outline;
            var face = (RectTransform)label.transform.parent;
            face.offsetMin = new Vector2(0f, KeyArt.FaceInset(lipUnits));
        }

        public void Append(char c)
        {
            _sb.Append(c);
            Refresh();
        }

        public void Backspace()
        {
            if (_sb.Length == 0) return;
            _sb.Length = _sb.Length - 1;
            Refresh();
        }

        public void Clear()
        {
            if (_sb.Length == 0) return;
            _sb.Length = 0;
            Refresh();
        }

        /// <summary>
        /// Clears a wrong word with a show: its letters flash red, shake, then fall and
        /// fade. The row is empty at once, so typing goes straight on.
        /// </summary>
        public void Reject()
        {
            if (_sb.Length == 0) return;
            int shown = Mathf.Min(_sb.Length, maxTiles);
            if (_ghosts != null)
            {
                for (int i = 0; i < maxTiles; i++)
                {
                    bool on = i < shown;
                    _ghosts[i].gameObject.SetActive(on);
                    if (!on) continue;
                    _ghosts[i].sizeDelta = _tiles[i].sizeDelta;
                    _ghostAt[i] = _tiles[i].anchoredPosition;
                    _ghosts[i].anchoredPosition = _ghostAt[i];
                    _ghosts[i].localScale = Vector3.one;
                    _ghosts[i].localRotation = Quaternion.identity;
                    _ghostLabels[i].text = _labels[i].text;
                    _ghostLabels[i].fontSize = _labels[i].fontSize;
                }
                _ghostCount = shown;
                _rejectAge = 0f;
                _ghostGroup.alpha = 1f;
            }
            _wobbleTile = -1;
            Clear();
        }

        /// <summary>A wrong letter that stays in the row: it shakes and flashes red.</summary>
        public void Wobble()
        {
            if (_sb.Length == 0 || _tiles == null) return;
            _wobbleTile = Mathf.Min(_sb.Length, maxTiles) - 1;
            _wobbleAge = 0f;
        }

        void Refresh()
        {
            _value = _sb.ToString();
            if (_tiles == null) return;

            // Value keeps the real string even past maxTiles, so matching still works;
            // only the visible tiles are clamped.
            int shown = Mathf.Min(_sb.Length, maxTiles);
            float natural = shown * tileWidth + Mathf.Max(0, shown - 1) * tileGap;

            // Shrink to fit rather than running off the screen. At the authored size a row
            // of 10 is already wider than the 852-unit canvas, so any long word overflows
            // without this — and the scale keeps it correct for any word length.
            float avail = ((RectTransform)transform).rect.width - 2f * rowPadding;
            float k = (avail > 1f && natural > avail) ? avail / natural : 1f;
            float tw = tileWidth * k, tg = tileGap * k, th = tileHeight * k;

            float total = shown * tw + Mathf.Max(0, shown - 1) * tg;
            float startX = -total * 0.5f + tw * 0.5f;

            for (int i = 0; i < maxTiles; i++)
            {
                bool on = i < shown;
                if (_tiles[i].gameObject.activeSelf != on) _tiles[i].gameObject.SetActive(on);
                if (!on) { _age[i] = 99f; continue; }
                // A tile that wasn't showing before this keystroke is the new letter.
                if (i >= _shownBefore)
                {
                    _age[i] = 0f;
                    // The shine crosses it as it lands.
                    if (_shines[i] != null) _shines[i].Play(shineTime, popTime * 0.5f);
                }
                _tiles[i].sizeDelta = new Vector2(tw, th);
                _restX[i] = startX + i * (tw + tg);
                _tiles[i].anchoredPosition = new Vector2(_restX[i], 0f);
                _labels[i].fontSize = tileFontSize * k;
                // Shown exactly as typed: the case is part of the word, so a tile showing
                // a capital for a lowercase keystroke would hide a mistake.
                _labels[i].text = _sb[i].ToString();
                _images[i].color = _tileTint;
                _labels[i].color = _textTint;
                Pose(i);
            }
            _shownBefore = shown;
            if (_wobbleTile >= shown) _wobbleTile = -1;

            var handler = Changed;
            if (handler != null) handler(_value);
        }

        void Update()
        {
            if (_tiles == null) return;
            float dt = Time.unscaledDeltaTime;
            for (int i = 0; i < _shownBefore; i++)
            {
                if (_age[i] > popTime && i != _wobbleTile) continue;
                _age[i] += dt;
                Pose(i);
            }
            if (_wobbleTile >= 0)
            {
                _wobbleAge += dt;
                if (_wobbleAge > rejectTime * 0.6f) { _wobbleTile = -1; Refresh(); }
            }
            StepReject(dt);
        }

        /// <summary>A tile's pop-in (rising, swelling past full size, settling) and any wobble.</summary>
        void Pose(int i)
        {
            var t = _tiles[i];
            float k = Mathf.Clamp01(_age[i] / Mathf.Max(0.01f, popTime));
            float rise = (1f - EaseOut(k)) * -popRise;
            float s = k >= 1f ? 1f : Mathf.LerpUnclamped(0.35f, 1f, EaseOutBack(k, popOvershoot * 8f));
            t.anchoredPosition = new Vector2(_restX[i], rise);
            t.localScale = new Vector3(s, s, 1f);
            t.localRotation = Quaternion.identity;

            if (i == _wobbleTile)
            {
                float w = Mathf.Clamp01(_wobbleAge / (rejectTime * 0.6f));
                float shake = Mathf.Sin(_wobbleAge * 55f) * rejectShake * (1f - w);
                t.anchoredPosition = new Vector2(_restX[i] + shake * 0.6f, rise);
                t.localRotation = Quaternion.Euler(0f, 0f, shake * 0.5f);
                _images[i].color = Color.Lerp(Color.Lerp(_tileTint, rejectColor, 0.75f), _tileTint, w);
            }
        }

        /// <summary>The rejected letters: a red flash and a shake, then they fall and fade.</summary>
        void StepReject(float dt)
        {
            if (_ghostRow == null || _rejectAge > rejectTime) return;
            _rejectAge += dt;
            float k = Mathf.Clamp01(_rejectAge / rejectTime);
            // First 40%: shake in place, red. Then: fall, tip over, fade.
            float shakeK = Mathf.Clamp01(k / 0.4f);
            float fallK = Mathf.Clamp01((k - 0.3f) / 0.7f);
            float shake = Mathf.Sin(_rejectAge * 60f) * rejectShake * (1f - shakeK);
            var red = Color.Lerp(_tileTint, rejectColor, 0.8f);
            for (int i = 0; i < _ghostCount; i++)
            {
                var g = _ghosts[i];
                // Each letter goes a touch after the one before, so they spill rather
                // than drop as a block.
                float lag = Mathf.Clamp01(fallK * 1.25f - i * 0.04f);
                float drop = lag * lag * rejectDrop;
                float tip = (i % 2 == 0 ? -1f : 1f) * (10f + i * 3f) * lag;
                g.anchoredPosition = _ghostAt[i] + new Vector2(shake + tip * 0.6f, -drop);
                g.localRotation = Quaternion.Euler(0f, 0f, tip);
                float s = 1f - 0.25f * lag;
                g.localScale = new Vector3(s, s, 1f);
                _ghostImages[i].color = red;
                _ghostLabels[i].color = Color.white;
            }
            _ghostGroup.alpha = 1f - Mathf.Clamp01((k - 0.35f) / 0.65f);
            if (k >= 1f)
            {
                for (int i = 0; i < maxTiles; i++) _ghosts[i].gameObject.SetActive(false);
                _ghostCount = 0;
            }
        }

        static float EaseOut(float x) { return 1f - (1f - x) * (1f - x) * (1f - x); }

        static float EaseOutBack(float x, float c1)
        {
            float c3 = c1 + 1f;
            float y = x - 1f;
            return 1f + c3 * y * y * y + c1 * y * y;
        }
    }
}
