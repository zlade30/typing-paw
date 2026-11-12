using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace PawType
{
    /// <summary>
    /// The lives pile, under the LIMIT sign. It is one picture of a stack of paper,
    /// revealed from the bottom as lives are spent: at full lives none of it shows, at
    /// none of them all of it does and the stack meets the sign.
    ///
    /// One image rather than a sheet per life on purpose. Ten copies of a sheet sprite
    /// stacked up read as ten copies of one object however they are sliced or spaced —
    /// the artwork is a drawn stack already, and repeating it fights the drawing instead
    /// of using it.
    ///
    /// Display only. TypingGame owns the life count and pushes it here, so the rule and
    /// the picture cannot drift apart.
    /// </summary>
    public class MistakeMeter : MonoBehaviour
    {
        [Header("Scene refs")]
        [Tooltip("The retired solid bar. Hidden on Build; the pile is the meter now.")]
        [SerializeField] RectTransform fill;

        [Header("Paper stack")]
        [Tooltip("One drawn stack of paper. It is revealed bottom-up, never repeated.")]
        [SerializeField] Sprite paperSprite;
        [Tooltip("Stack width as a share of the sign's width, so the sign overhangs it.")]
        [SerializeField, Range(0.1f, 1.5f)] float pileWidthScale = 0.95f;
        [Tooltip("Stretches the stack vertically. 1 keeps the artwork's own proportions; " +
                 "past about 2 the curled top sheet visibly elongates.")]
        [SerializeField, Range(0.5f, 3f)] float pileHeightScale = 1.8f;

        [Header("Limit sign")]
        [Tooltip("The gate the pile must not reach. Left empty, a lettered pill is used.")]
        [SerializeField] Sprite limitSprite;
        [Tooltip("Sign width relative to the meter column.")]
        [SerializeField] float signWidthScale = 1.27f;
        [Tooltip("Where the board's underside sits in the sprite, from its top. A full " +
                 "pile is lined up with this, so running out of lives meets the board.")]
        [SerializeField, Range(0.1f, 0.95f)] float signUnderside = 0.825f;
        [Tooltip("Nudge the sign up or down once you can see it.")]
        [SerializeField] float signLift;

        [Header("Burn")]
        [Tooltip("Gives the stack the BurntPaper shader so Fire can set it alight.")]
        [SerializeField] bool burntPaper = true;
        [Tooltip("How many times the noise repeats across the stack. Higher is a finer, " +
                 "lacier fire line.")]
        [SerializeField] float burnNoiseScale = 3f;
        [Tooltip("Seconds for the fire to travel the stack, top to bottom.")]
        [SerializeField] float burnAwayDuration = 1.2f;

        [Header("Look")]
        [SerializeField] string titleText = "LIVES";
        [SerializeField] float titleFontSize = 30f;
        [SerializeField] float readoutFontSize = 28f;
        [SerializeField] Color titleBgColor = new Color(0.38f, 0.28f, 0.22f, 1f);
        [SerializeField] Color titleTextColor = Color.white;
        [SerializeField] Color readoutTextColor = new Color(0.38f, 0.28f, 0.22f, 1f);
        [SerializeField] Sprite panelSprite;

        const string BurnShaderName = "PawType/BurntPaper";

        float _value;                 // 0 = full lives, 1 = none
        int _maxLives = 10;
        float _signW, _signH, _pileW, _pileH;
        Image _pile;
        Material _pileMat;
        TMP_Text _readout;
        bool _burningAway;
        float _burnAwayTime;

        public float Value { get { return _value; } }
        public bool IsFull { get { return _value >= 1f - 1e-4f; } }
        public bool IsBurningAway { get { return _burningAway; } }

        public void Build()
        {
            var rt = (RectTransform)transform;

            // The column was a slot for loose sheets to stack in. The stack is a drawn
            // object now and brings its own edges, so the slot behind it only boxes it in.
            var track = GetComponent<Image>();
            if (track != null) track.enabled = false;
            if (fill != null) fill.gameObject.SetActive(false);

            BuildPile(rt);
            if (limitSprite != null) BuildSign(rt); else BuildTitle(rt);
            BuildReadout(rt);

            Apply();
        }

        float PaperAspect()
        {
            return (paperSprite != null && paperSprite.rect.width > 0f)
                ? paperSprite.rect.height / paperSprite.rect.width : 0.8f;
        }

        float SignAspect()
        {
            return (limitSprite != null && limitSprite.rect.width > 0f)
                ? limitSprite.rect.height / limitSprite.rect.width : 1.257f;
        }

        void BuildPile(RectTransform track)
        {
            float trackW = track.rect.width;
            _signW = trackW * signWidthScale;
            _signH = _signW * SignAspect();

            // Sized from the sign, so the gate always overhangs what it caps.
            _pileW = _signW * pileWidthScale;
            _pileH = _pileW * PaperAspect() * Mathf.Max(0.05f, pileHeightScale);

            // The column follows the stack rather than the other way round.
            track.anchorMin = new Vector2(0.5f, 0f);
            track.anchorMax = new Vector2(0.5f, 0f);
            track.pivot = new Vector2(0.5f, 0f);
            track.sizeDelta = new Vector2(_pileW, _pileH);
            track.anchoredPosition = Vector2.zero;

            var img = UiFactory.Panel(track, "Pile", Color.white, paperSprite);
            // Filled upward from the bottom: the drawn stack simply shows more of itself.
            img.type = Image.Type.Filled;
            img.fillMethod = Image.FillMethod.Vertical;
            img.fillOrigin = (int)Image.OriginVertical.Bottom;
            img.fillAmount = 0f;
            img.preserveAspect = false;
            img.raycastTarget = false;
            _pile = img;

            if (!burntPaper) return;

            var shader = Shader.Find(BurnShaderName);
            if (shader == null)
            {
                Debug.LogWarning("MistakeMeter: " + BurnShaderName + " not found; the pile " +
                                 "will not burn. Add it to Always Included Shaders.", this);
                return;
            }
            _pileMat = new Material(shader);
            _pileMat.SetTexture("_NoiseTex", UiFactory.Noise());
            _pileMat.SetFloat("_NoiseScale", burnNoiseScale);
            _pileMat.SetFloat("_Burn", 0f);
            _pileMat.SetVector("_NoiseOffset", new Vector4(0.37f, 0.61f, 0.13f, 0.79f));
            // _PileMap stays at its identity default: there is one image now, so the burn
            // field already spans the whole pile with nothing to map between.
            img.material = _pileMat;
        }

        /// <summary>
        /// The gate, placed so the underside of its board lands on a full pile — that is
        /// what makes it a threshold rather than a decoration. Built after the stack so it
        /// draws over it, and whatever hangs below the board overlaps the top of the pile.
        /// </summary>
        void BuildSign(RectTransform track)
        {
            var img = UiFactory.Panel(track, "LimitSign", Color.white, limitSprite);
            img.type = Image.Type.Simple;
            img.preserveAspect = true;
            img.raycastTarget = false;

            var srt = (RectTransform)img.transform;
            srt.anchorMin = new Vector2(0.5f, 0f);
            srt.anchorMax = new Vector2(0.5f, 0f);
            srt.pivot = new Vector2(0.5f, 0f);
            srt.sizeDelta = new Vector2(_signW, _signH);
            srt.anchoredPosition = new Vector2(
                0f, _pileH - _signH * (1f - signUnderside) + signLift);
        }

        void BuildTitle(RectTransform track)
        {
            var title = UiFactory.Panel(track, "Title", titleBgColor, panelSprite);
            var trt = (RectTransform)title.transform;
            trt.anchorMin = new Vector2(0f, 1f);
            trt.anchorMax = new Vector2(1f, 1f);
            trt.pivot = new Vector2(0.5f, 0f);
            trt.sizeDelta = new Vector2(60f, 58f);
            trt.anchoredPosition = new Vector2(0f, 10f);
            UiFactory.Label(trt, "Label", titleText, titleFontSize, titleTextColor);
        }

        void BuildReadout(RectTransform track)
        {
            var readRt = UiFactory.Rect(track, "Readout");
            readRt.anchorMin = new Vector2(0f, 0f);
            readRt.anchorMax = new Vector2(1f, 0f);
            readRt.pivot = new Vector2(0.5f, 1f);
            readRt.sizeDelta = new Vector2(60f, 52f);
            readRt.anchoredPosition = new Vector2(0f, -8f);
            _readout = UiFactory.Label(readRt, "Label", "", readoutFontSize, readoutTextColor);
        }

        /// <summary>
        /// Shows a life count. Ignored while the pile is burning away: the burn drives the
        /// picture its own way and a push mid-animation would fight it for the same value.
        /// The count itself still moves, so the caller stays authoritative.
        /// </summary>
        public void SetLives(int lives, int max)
        {
            _maxLives = Mathf.Max(1, max);
            int clamped = Mathf.Clamp(lives, 0, _maxLives);
            _value = (float)(_maxLives - clamped) / _maxLives;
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
        /// Fire: the stack burns off and the lives come back. Returns false when there was
        /// nothing to burn, so the caller can decide whether that still costs a charge.
        /// </summary>
        public bool BurnAway()
        {
            if (_burningAway || _value <= 0f) return false;

            // Without the shader there is nothing to animate. Clearing outright beats
            // leaving the pile standing while the power-up appears to do nothing.
            if (_pileMat == null)
            {
                ResetMeter();
                return true;
            }

            _burnAwayTime = 0f;
            _burningAway = true;
            return true;
        }

        void Update()
        {
            if (!_burningAway) return;
            _burnAwayTime += Time.deltaTime;

            float t = Mathf.Clamp01(_burnAwayTime / Mathf.Max(0.01f, burnAwayDuration));
            _pileMat.SetFloat("_Burn", t);

            // Lives climb back as the stack goes, so the number matches the picture.
            if (_readout != null)
                _readout.text = Mathf.RoundToInt(_maxLives * (1f - _value * (1f - t))).ToString();

            if (t < 1f) return;

            _pileMat.SetFloat("_Burn", 0f);
            _burningAway = false;
            // Apply rather than zeroing: a word that landed mid-burn has already moved the
            // count, and that mistake should survive the power-up.
            Apply();
        }

        void CancelBurnAway()
        {
            if (!_burningAway) return;
            _burningAway = false;
            if (_pileMat != null) _pileMat.SetFloat("_Burn", 0f);
        }

        void OnDestroy()
        {
            // Created with new Material, so nothing else will collect it.
            if (_pileMat != null) Destroy(_pileMat);
        }

        void Apply()
        {
            if (_pile != null) _pile.fillAmount = Mathf.Clamp01(_value);
            if (_readout != null)
                _readout.text = Mathf.RoundToInt(_maxLives * (1f - _value)).ToString();
        }
    }
}
