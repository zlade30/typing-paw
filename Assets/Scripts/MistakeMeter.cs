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

        [Header("Burn")]
        [Tooltip("Chars the stacked sheets with the BurntPaper shader. Off leaves plain paper.")]
        [SerializeField] bool burntPaper = true;
        [Tooltip("How far the burn has eaten into the bottom sheet — it has been on the " +
                 "pile longest, so it is the most charred.")]
        [SerializeField, Range(0f, 1f)] float burnBottom = 0.34f;
        [Tooltip("How far it has eaten into the newest sheet on top.")]
        [SerializeField, Range(0f, 1f)] float burnTop = 0.08f;
        [Tooltip("Spread either side of that ramp, so the pile is not a clean gradient.")]
        [SerializeField] float burnJitter = 0.06f;
        [Tooltip("How many times the noise repeats across a sheet. Higher is a finer, " +
                 "lacier burn edge.")]
        [SerializeField] float burnNoiseScale = 2.2f;
        [Tooltip("Seconds for one sheet to go from its resting char to nothing when Fire " +
                 "takes the pile.")]
        [SerializeField] float burnAwayDuration = 0.55f;
        [Tooltip("Delay between sheets as the fire climbs the pile, bottom first.")]
        [SerializeField] float burnAwayStagger = 0.045f;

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

        const string BurnShaderName = "PawType/BurntPaper";

        float _value;
        TMP_Text _readout;
        RectTransform[] _papers;
        Material[] _paperMaterials;
        float[] _burnRest;          // the char each sheet sits at when nothing is happening
        bool _burningAway;
        float _burnAwayTime;
        int _burnAwayCount;

        public float Value { get { return _value; } }
        public bool IsFull { get { return _value >= 1f - 1e-4f; } }
        public bool IsBurningAway { get { return _burningAway; } }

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

        /// <summary>
        /// Fire: the pile burns off bottom-up and the meter lands on zero. Returns false
        /// when there was nothing to burn, so the caller can decide whether that still
        /// costs a charge.
        /// </summary>
        public bool BurnAway()
        {
            if (_burningAway || _papers == null) return false;
            int shown = Mathf.Clamp(Mathf.CeilToInt(_value * _papers.Length), 0, _papers.Length);
            if (shown <= 0) return false;

            // Without the shader there is no burn to animate. Clearing the pile outright
            // beats leaving it standing while the power-up appears to do nothing.
            if (_paperMaterials == null || _paperMaterials[0] == null)
            {
                ResetMeter();
                return true;
            }

            _burnAwayCount = shown;
            _burnAwayTime = 0f;
            _burningAway = true;
            return true;
        }

        void Update()
        {
            if (!_burningAway) return;
            _burnAwayTime += Time.deltaTime;

            int left = 0;
            for (int i = 0; i < _burnAwayCount; i++)
            {
                var mat = _paperMaterials[i];
                if (mat == null) continue;
                // Staggered from the bottom, so the fire climbs the pile rather than
                // every sheet dissolving at once.
                float t = (_burnAwayTime - i * burnAwayStagger)
                          / Mathf.Max(0.01f, burnAwayDuration);
                if (t < 1f) left++;
                if (t < 0f) continue;
                mat.SetFloat("_Burn", Mathf.Lerp(_burnRest[i], 1f, Mathf.Clamp01(t)));
            }

            // Tick the readout down with the sheets, so the number matches the pile.
            if (_readout != null)
                _readout.text = Mathf.RoundToInt(left / (float)_papers.Length * 100f) + "%";

            if (left > 0) return;

            RestoreBurn();
            _burningAway = false;
            // Subtract what burned rather than zeroing, so a word that landed mid-burn
            // still counts against the player.
            _value = Mathf.Clamp01(_value - _burnAwayCount / (float)_papers.Length);
            Apply();
        }

        /// <summary>Puts every sheet back to its resting char, ready to be stacked again.</summary>
        void RestoreBurn()
        {
            if (_paperMaterials == null) return;
            for (int i = 0; i < _paperMaterials.Length; i++)
                if (_paperMaterials[i] != null) _paperMaterials[i].SetFloat("_Burn", _burnRest[i]);
        }

        void CancelBurnAway()
        {
            if (!_burningAway) return;
            _burningAway = false;
            RestoreBurn();
        }

        public void Add(float amount)
        {
            _value = Mathf.Clamp01(_value + amount);
            // Mid-burn, re-stacking sheets would fight the animation, so the display waits.
            // The value itself is still live, so IsFull keeps ending the run on time.
            if (_burningAway) return;
            Apply();
        }

        public void ResetMeter()
        {
            CancelBurnAway();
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
            CancelBurnAway();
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
            _paperMaterials = new Material[_papers.Length];
            _burnRest = new float[_papers.Length];

            // Resolved once. Shader.Find returns null in a player if the shader is not in
            // Always Included Shaders, so a miss falls back to plain paper rather than
            // rendering the pile in magenta.
            Shader burnShader = burntPaper ? Shader.Find(BurnShaderName) : null;
            Texture2D burnNoise = burnShader != null ? UiFactory.Noise() : null;
            if (burntPaper && burnShader == null)
                Debug.LogWarning("MistakeMeter: " + BurnShaderName + " not found; the pile " +
                                 "will render unburnt. Add it to Always Included Shaders.");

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

                if (burnShader != null)
                {
                    // One material per sheet: each needs its own burn amount, and a
                    // MaterialPropertyBlock does not reach a CanvasRenderer.
                    var mat = new Material(burnShader);
                    mat.SetTexture("_NoiseTex", burnNoise);
                    mat.SetFloat("_NoiseScale", burnNoiseScale);

                    // The bottom of the pile has been smouldering longest, so the char
                    // fades out towards the sheet that landed most recently.
                    float u = _papers.Length > 1 ? i / (float)(_papers.Length - 1) : 0f;
                    float amt = Mathf.Lerp(burnBottom, burnTop, u)
                                + (UiFactory.Hash01(i, 23) - 0.5f) * 2f * burnJitter;
                    _burnRest[i] = Mathf.Clamp01(amt);
                    mat.SetFloat("_Burn", _burnRest[i]);
                    // A different patch of noise each, so no two sheets char identically.
                    mat.SetVector("_NoiseOffset",
                        new Vector4(UiFactory.Hash01(i, 41), UiFactory.Hash01(i, 59), 0f, 0f));

                    img.material = mat;
                    _paperMaterials[i] = mat;
                }

                prt.gameObject.SetActive(false);
                _papers[i] = prt;
            }
        }

        void OnDestroy()
        {
            // These are created with new Material, so nothing else will collect them.
            if (_paperMaterials == null) return;
            for (int i = 0; i < _paperMaterials.Length; i++)
                if (_paperMaterials[i] != null) Destroy(_paperMaterials[i]);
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
