using System.Collections.Generic;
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

        [Header("Paper stack")]
        [Tooltip("One sheet of parchment. The meter piles these up as mistakes land.")]
        [SerializeField] Sprite paperSprite;
        [Tooltip("How many sheets make 100%. Each one is a step of 1/count.")]
        [SerializeField] int paperCount = 20;
        [Tooltip("Sheet width relative to the track, so the pile spills over its edges a little.")]
        [SerializeField] float paperWidthScale = 1.3f;
        [Tooltip("Sideways wobble per sheet, in units, so the pile is not a perfect column.")]
        [SerializeField] float paperJitterX = 5f;
        [Tooltip("Tilt per sheet, in degrees.")]
        [SerializeField] float paperJitterAngle = 2.5f;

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
        RectTransform[] _papers;

        public float Value { get { return _value; } }
        public bool IsFull { get { return _value >= 1f - 1e-4f; } }

        public void Build()
        {
            var rt = (RectTransform)transform;

            var track = GetComponent<Image>();
            if (track != null) UiFactory.Dress(track, trackColor, panelSprite);

            // The old solid fill is retired — the pile is the level now.
            if (fill != null) fill.gameObject.SetActive(false);
            BuildPapers(rt);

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

        /// <summary>
        /// Empties the pile and hands back where each visible sheet was, in world space, so
        /// the wind can carry those exact sheets off rather than spawning new ones somewhere
        /// approximate. Bottom-up order; the caller decides which end leaves first.
        /// </summary>
        public List<Vector3> SweepAway()
        {
            var positions = new List<Vector3>();
            if (_papers != null)
            {
                for (int i = 0; i < _papers.Length; i++)
                    if (_papers[i].gameObject.activeSelf) positions.Add(_papers[i].position);
            }
            _value = 0f;
            Apply();
            return positions;
        }

        void BuildPapers(RectTransform track)
        {
            _papers = new RectTransform[Mathf.Max(1, paperCount)];

            float trackW = track.rect.width;
            float trackH = track.rect.height;
            float w = trackW * paperWidthScale;
            // Height follows the sprite's own proportions, so a sheet never looks squashed.
            float aspect = (paperSprite != null && paperSprite.rect.width > 0f)
                ? paperSprite.rect.height / paperSprite.rect.width
                : 0.218f;
            float h = w * aspect;
            float step = trackH / _papers.Length;

            for (int i = 0; i < _papers.Length; i++)
            {
                var img = UiFactory.Panel(track, "Paper" + i, Color.white, paperSprite);
                img.type = Image.Type.Simple;
                img.preserveAspect = true;
                var prt = (RectTransform)img.transform;
                prt.anchorMin = new Vector2(0.5f, 0f);
                prt.anchorMax = new Vector2(0.5f, 0f);
                prt.pivot = new Vector2(0.5f, 0f);
                prt.sizeDelta = new Vector2(w, h);

                // Deterministic wobble: the pile looks hand-stacked but does not reshuffle
                // every time the meter changes.
                float n1 = Mathf.Sin(i * 12.9898f) * 43758.5453f;
                float n2 = Mathf.Sin(i * 78.233f) * 12345.6789f;
                prt.anchoredPosition = new Vector2((n1 - Mathf.Floor(n1) - 0.5f) * 2f * paperJitterX, i * step);
                prt.localRotation = Quaternion.Euler(0f, 0f, (n2 - Mathf.Floor(n2) - 0.5f) * 2f * paperJitterAngle);

                prt.gameObject.SetActive(false);
                _papers[i] = prt;
            }
        }

        void Apply()
        {
            // The level is how many sheets are on the pile. Ceil so the very first mistake
            // puts a sheet down rather than registering as nothing.
            if (_papers != null)
            {
                int shown = Mathf.Clamp(Mathf.CeilToInt(_value * _papers.Length), 0, _papers.Length);
                for (int i = 0; i < _papers.Length; i++)
                {
                    bool on = i < shown;
                    if (_papers[i].gameObject.activeSelf != on) _papers[i].gameObject.SetActive(on);
                }
            }
            if (_readout != null) _readout.text = Mathf.RoundToInt(_value * 100f) + "%";
        }
    }
}
