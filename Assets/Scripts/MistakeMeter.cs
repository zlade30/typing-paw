using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace PawType
{
    /// <summary>
    /// The vertical LIMIT bar. Fills when a falling word reaches the keyboard; at 100%
    /// the run is over. Wrong keypresses deliberately cost nothing.
    /// </summary>
    public class MistakeMeter : MonoBehaviour
    {
        [Header("Scene refs")]
        [SerializeField] RectTransform fill;

        [Header("Look")]
        [SerializeField] string titleText = "LIMIT";
        [SerializeField] float titleFontSize = 30f;
        [SerializeField] float readoutFontSize = 28f;
        [SerializeField] Color trackColor = new Color(0.86f, 0.82f, 0.74f, 1f);
        [SerializeField] Color fillColor = new Color(0.90f, 0.35f, 0.29f, 1f);
        [SerializeField] Color titleBgColor = new Color(0.38f, 0.28f, 0.22f, 1f);
        [SerializeField] Color titleTextColor = Color.white;
        [SerializeField] Color readoutTextColor = new Color(0.38f, 0.28f, 0.22f, 1f);
        [SerializeField] Sprite panelSprite;

        float _value;
        TMP_Text _readout;

        public float Value { get { return _value; } }
        public bool IsFull { get { return _value >= 1f - 1e-4f; } }

        public void Build()
        {
            var rt = (RectTransform)transform;

            var track = GetComponent<Image>();
            if (track != null) UiFactory.Dress(track, trackColor, panelSprite);

            if (fill != null)
            {
                var fimg = fill.GetComponent<Image>();
                if (fimg != null) UiFactory.Dress(fimg, fillColor, panelSprite);
                fill.anchorMin = new Vector2(0f, 0f);
                fill.pivot = new Vector2(0.5f, 0f);
                fill.offsetMin = Vector2.zero;
                fill.offsetMax = Vector2.zero;
            }

            // Title pill sits above the track.
            var title = UiFactory.Panel(rt, "Title", titleBgColor, panelSprite);
            var trt = (RectTransform)title.transform;
            trt.anchorMin = new Vector2(0f, 1f);
            trt.anchorMax = new Vector2(1f, 1f);
            trt.pivot = new Vector2(0.5f, 0f);
            trt.sizeDelta = new Vector2(60f, 58f);
            trt.anchoredPosition = new Vector2(0f, 10f);
            UiFactory.Label(trt, "Label", titleText, titleFontSize, titleTextColor);

            // Percentage readout below the track.
            var readRt = UiFactory.Rect(rt, "Readout");
            readRt.anchorMin = new Vector2(0f, 0f);
            readRt.anchorMax = new Vector2(1f, 0f);
            readRt.pivot = new Vector2(0.5f, 1f);
            readRt.sizeDelta = new Vector2(60f, 52f);
            readRt.anchoredPosition = new Vector2(0f, -8f);
            _readout = UiFactory.Label(readRt, "Label", "0%", readoutFontSize, readoutTextColor);

            Apply();
        }

        public void Add(float amount)
        {
            _value = Mathf.Clamp01(_value + amount);
            Apply();
        }

        public void ResetMeter()
        {
            _value = 0f;
            Apply();
        }

        void Apply()
        {
            // Drives the fill's anchor rather than Image.fillAmount: Image.Type.Filled
            // ignores the 9-slice border, which would render this rounded bar as a sharp
            // rectangle. Moving the anchor keeps the corners.
            if (fill != null) fill.anchorMax = new Vector2(1f, _value);
            if (_readout != null) _readout.text = Mathf.RoundToInt(_value * 100f) + "%";
        }
    }
}
