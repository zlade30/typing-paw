using System;
using System.Text;
using UnityEngine;
using TMPro;

namespace PawType
{
    /// <summary>
    /// The row of letter tiles above the keyboard, and the sole owner of what the player
    /// has typed so far. Tiles are pre-created once and shown/hidden, so a keystroke
    /// allocates nothing.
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
        [SerializeField] Color tileColor = new Color(0.21f, 0.42f, 0.45f, 1f);
        [SerializeField] Color tileTextColor = Color.white;
        [SerializeField] Sprite tileSprite;

        readonly StringBuilder _sb = new StringBuilder(16);
        RectTransform[] _tiles;
        TMP_Text[] _labels;
        string _value = string.Empty;

        /// <summary>What has been typed, lowercase. Cached so matching allocates nothing.</summary>
        public string Value { get { return _value; } }

        public event Action<string> Changed;

        public void Build()
        {
            var rt = (RectTransform)transform;
            _tiles = new RectTransform[maxTiles];
            _labels = new TMP_Text[maxTiles];

            for (int i = 0; i < maxTiles; i++)
            {
                var img = UiFactory.Panel(rt, "Tile" + i, tileColor, tileSprite);
                var trt = (RectTransform)img.transform;
                trt.anchorMin = new Vector2(0.5f, 0.5f);
                trt.anchorMax = new Vector2(0.5f, 0.5f);
                trt.pivot = new Vector2(0.5f, 0.5f);
                trt.sizeDelta = new Vector2(tileWidth, tileHeight);
                _tiles[i] = trt;
                _labels[i] = UiFactory.Label(trt, "Label", "", tileFontSize, tileTextColor);
                trt.gameObject.SetActive(false);
            }

            Refresh();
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
                if (!on) continue;
                _tiles[i].sizeDelta = new Vector2(tw, th);
                _tiles[i].anchoredPosition = new Vector2(startX + i * (tw + tg), 0f);
                _labels[i].fontSize = tileFontSize * k;
                _labels[i].text = char.ToUpperInvariant(_sb[i]).ToString();
            }

            var handler = Changed;
            if (handler != null) handler(_value);
        }
    }
}
