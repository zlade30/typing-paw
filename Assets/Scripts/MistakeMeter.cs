using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace PawType
{
    /// <summary>
    /// The lives pile. One sheet is one life: the stack grows as lives are lost, and a
    /// full pile means none left. It is a display only — TypingGame owns the life count
    /// and pushes it here, so the rule and the picture cannot drift apart.
    /// </summary>
    public class MistakeMeter : MonoBehaviour
    {
        [Header("Scene refs")]
        [SerializeField] RectTransform fill;

        [Header("Paper stack")]
        [Tooltip("One sheet of parchment. The meter piles these up as mistakes land.")]
        [SerializeField] Sprite paperSprite;
        [Tooltip("Sheets in a full pile. One per life, so this is the life count.")]
        [SerializeField] int paperCount = 10;
        [Tooltip("Fine-tune on the width the sign's posts allow. 1 means exactly the gap.")]
        [SerializeField] float paperWidthScale = 1f;
        [Tooltip("Gap between sheets as a share of a sheet's own height. Below 1 they " +
                 "overlap, which is what makes it read as a stack rather than a ladder.")]
        [SerializeField, Range(0.3f, 1.2f)] float sheetSpacing = 0.95f;
        [Tooltip("Bottom share of the paper sprite used for the sheets below the top of " +
                 "the stack. The sprite is itself a little stack — a pale top surface over " +
                 "layered edges — and repeating the whole thing ten times reads as ten " +
                 "copies of one object. Measured: the edges start 52% down.")]
        [SerializeField, Range(0.1f, 1f)] float sheetSliceKeep = 0.48f;
        [Tooltip("Stretches each sheet vertically. The sheets are cut to the sign's width, " +
                 "so this is the only way to a taller pile that does not open gaps between " +
                 "them — it reads as thicker paper rather than as floating sheets.")]
        [SerializeField, Range(0.5f, 3f)] float sheetHeightScale = 2.5f;

        [Header("Limit sign")]
        [Tooltip("The gate the pile must not reach. Left empty, the old title pill is used.")]
        [SerializeField] Sprite limitSprite;
        [Tooltip("Sign width relative to the meter column.")]
        [SerializeField] float signWidthScale = 1.27f;
        [Tooltip("How wide a sheet may be, as a share of the sign's width. Measured off " +
                 "the artwork so the sign's board overhangs the stack it caps.")]
        [SerializeField, Range(0.1f, 1f)] float signSheetSpan = 0.72f;
        [Tooltip("Where the board's underside sits in the sprite, from its top. The pile's " +
                 "full height is lined up with this, so a full pile meets the board.")]
        [SerializeField, Range(0.1f, 0.95f)] float signUnderside = 0.825f;
        [Tooltip("Nudge the sign up or down once you can see it.")]
        [SerializeField] float signLift;
        [Tooltip("Sideways wobble per sheet, in units, so the pile is not a perfect column.")]
        [SerializeField] float paperJitterX = 5f;
        [Tooltip("Tilt per sheet, in degrees.")]
        [SerializeField] float paperJitterAngle = 2.5f;

        [Header("Burn")]
        [Tooltip("Gives the sheets the BurntPaper shader so Fire can set them alight. " +
                 "The pile sits unburnt until then; off leaves plain paper with no burn " +
                 "at all.")]
        [SerializeField] bool burntPaper = true;
        [Tooltip("How many times the noise repeats across the whole pile. Higher is a " +
                 "finer, lacier fire line.")]
        [SerializeField] float burnNoiseScale = 3f;
        [Tooltip("Seconds for the fire to travel the whole pile, top to bottom, when Fire " +
                 "takes it.")]
        [SerializeField] float burnAwayDuration = 1.2f;

        [Header("Look")]
        [SerializeField] string titleText = "LIVES";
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
        int _maxLives = 10;
        float _signW, _signH, _pileH;
        float _sheetW, _sliceH, _capH;
        Image[] _paperImages;
        Sprite _sliceSprite;
        TMP_Text _readout;
        RectTransform[] _papers;
        Material[] _paperMaterials;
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

            if (limitSprite != null)
            {
                // The sign says LIMIT itself, so the lettered pill would only repeat it.
                BuildSign(rt);
            }
            else
            {
                var title = UiFactory.Panel(rt, "Title", titleBgColor, panelSprite);
                var trt = (RectTransform)title.transform;
                trt.anchorMin = new Vector2(0f, 1f);
                trt.anchorMax = new Vector2(1f, 1f);
                trt.pivot = new Vector2(0.5f, 0f);
                trt.sizeDelta = new Vector2(60f, 58f);
                trt.anchoredPosition = new Vector2(0f, 10f);
                UiFactory.Label(trt, "Label", titleText, titleFontSize, titleTextColor);
            }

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

            MapSheetsToPile(shown);
            _burnAwayCount = shown;
            _burnAwayTime = 0f;
            _burningAway = true;
            return true;
        }

        /// <summary>
        /// Gives every visible sheet the transform from its own UV into the pile's, so one
        /// burn field spans the stack. Without it each sheet runs its own copy of the field
        /// and you get twenty little fires instead of one front.
        ///
        /// The sheets are tilted a couple of degrees each, which this ignores; at that
        /// angle the seam between two sheets moves by well under a pixel.
        /// </summary>
        void MapSheetsToPile(int shown)
        {
            float xMin = float.MaxValue, xMax = float.MinValue;
            float yMin = float.MaxValue, yMax = float.MinValue;
            for (int i = 0; i < shown; i++)
            {
                Vector2 p = _papers[i].anchoredPosition;
                Vector2 sz = _papers[i].sizeDelta;
                xMin = Mathf.Min(xMin, p.x - sz.x * 0.5f);
                xMax = Mathf.Max(xMax, p.x + sz.x * 0.5f);
                yMin = Mathf.Min(yMin, p.y);
                yMax = Mathf.Max(yMax, p.y + sz.y);
            }
            float pileW = Mathf.Max(1f, xMax - xMin);
            float pileH = Mathf.Max(1f, yMax - yMin);

            for (int i = 0; i < shown; i++)
            {
                if (_paperMaterials[i] == null) continue;
                Vector2 p = _papers[i].anchoredPosition;
                Vector2 sz = _papers[i].sizeDelta;
                _paperMaterials[i].SetVector("_PileMap", new Vector4(
                    sz.x / pileW,
                    sz.y / pileH,
                    (p.x - sz.x * 0.5f - xMin) / pileW,
                    (p.y - yMin) / pileH));
            }
        }

        void Update()
        {
            if (!_burningAway) return;
            _burnAwayTime += Time.deltaTime;

            // One value for the whole stack. The front sweeps top to bottom because the
            // field itself carries the height, not because the sheets are staggered.
            float t = Mathf.Clamp01(_burnAwayTime / Mathf.Max(0.01f, burnAwayDuration));
            for (int i = 0; i < _burnAwayCount; i++)
                if (_paperMaterials[i] != null) _paperMaterials[i].SetFloat("_Burn", t);

            // Tick the readout down with the front, so the number matches the pile.
            if (_readout != null)
            {
                int left = Mathf.CeilToInt(_burnAwayCount * (1f - t));
                _readout.text = Mathf.RoundToInt(
                    _maxLives * (1f - left / (float)_papers.Length)).ToString();
            }

            if (t < 1f) return;

            RestoreBurn();
            _burningAway = false;
            // Subtract what burned rather than zeroing, so a word that landed mid-burn
            // still counts against the player.
            _value = Mathf.Clamp01(_value - _burnAwayCount / (float)_papers.Length);
            Apply();
        }

        /// <summary>Puts every sheet back to unburnt, ready to be stacked again.</summary>
        void RestoreBurn()
        {
            if (_paperMaterials == null) return;
            for (int i = 0; i < _paperMaterials.Length; i++)
                if (_paperMaterials[i] != null) _paperMaterials[i].SetFloat("_Burn", 0f);
        }

        void CancelBurnAway()
        {
            if (!_burningAway) return;
            _burningAway = false;
            RestoreBurn();
        }

        /// <summary>
        /// Shows a life count. Ignored while the pile is burning away: the burn drives the
        /// stack down its own way, and a push mid-animation would fight it for the same
        /// value. The caller re-pushes once the burn ends.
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

        void BuildPapers(RectTransform track)
        {
            _papers = new RectTransform[Mathf.Max(1, paperCount)];
            _paperMaterials = new Material[_papers.Length];
            _paperImages = new Image[_papers.Length];

            // Resolved once. Shader.Find returns null in a player if the shader is not in
            // Always Included Shaders, so a miss falls back to plain paper rather than
            // rendering the pile in magenta.
            Shader burnShader = burntPaper ? Shader.Find(BurnShaderName) : null;
            Texture2D burnNoise = burnShader != null ? UiFactory.Noise() : null;
            if (burntPaper && burnShader == null)
                Debug.LogWarning("MistakeMeter: " + BurnShaderName + " not found; the pile " +
                                 "will render unburnt. Add it to Always Included Shaders.");

            float trackW = track.rect.width;

            // The sheets are sized from the sign, not from the column: the sign decides
            // how wide a sheet may be, and the column is then sized to the pile. Doing it
            // the other way round left the stack wider than the thing capping it.
            _signW = trackW * signWidthScale;
            _signH = _signW * SignAspect();
            float w = _signW * signSheetSpan * paperWidthScale;

            // Height follows the sprite's own proportions, so a sheet never looks squashed.
            float aspect = (paperSprite != null && paperSprite.rect.width > 0f)
                ? paperSprite.rect.height / paperSprite.rect.width
                : 0.218f;
            // Two heights: the top of the stack shows the whole sheet, everything under
            // it shows only its edges, because that is all you would see of a sheet with
            // another one lying on top.
            _sheetW = w;
            _capH = w * aspect * Mathf.Max(0.05f, sheetHeightScale);
            _sliceH = _capH * Mathf.Clamp01(sheetSliceKeep);
            _sliceSprite = BottomSlice(paperSprite, Mathf.Clamp01(sheetSliceKeep));

            float step = _sliceH * Mathf.Max(0.05f, sheetSpacing);
            // The pile grows by one slice per life, and is capped once by a whole sheet.
            _pileH = step * (_papers.Length - 1) + _capH;

            // The column follows the stack. Sized from the track's own height instead, ten
            // narrow sheets would sit far apart up a mostly empty panel.
            track.anchorMin = new Vector2(0.5f, 0f);
            track.anchorMax = new Vector2(0.5f, 0f);
            track.pivot = new Vector2(0.5f, 0f);
            track.sizeDelta = new Vector2(trackW, _pileH);
            track.anchoredPosition = Vector2.zero;

            for (int i = 0; i < _papers.Length; i++)
            {
                var img = UiFactory.Panel(track, "Paper" + i, Color.white, paperSprite);
                img.type = Image.Type.Simple;
                // Off deliberately. The rect is already computed from the sprite's own
                // aspect, so this was a no-op — but left on it would letterbox the sheet
                // inside the taller rect instead of stretching it, and sheetHeightScale
                // would silently do nothing at all.
                img.preserveAspect = false;
                var prt = (RectTransform)img.transform;
                prt.anchorMin = new Vector2(0.5f, 0f);
                prt.anchorMax = new Vector2(0.5f, 0f);
                prt.pivot = new Vector2(0.5f, 0f);
                prt.sizeDelta = new Vector2(w, _sliceH);
                _paperImages[i] = img;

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

                    // Unburnt. Nothing scorches the pile on its own — only Fire does.
                    mat.SetFloat("_Burn", 0f);
                    // Shared by every sheet, not varied per sheet: the burn field is one
                    // field over the whole pile, and a different offset per sheet would
                    // break the fire line wherever two sheets meet.
                    mat.SetVector("_NoiseOffset", new Vector4(0.37f, 0.61f, 0.13f, 0.79f));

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

        /// <summary>
        /// The bottom <paramref name="keep"/> of a sprite, as a sprite of its own. Only
        /// the rect is different — it points at the same texture, so nothing is copied and
        /// the texture does not need to be readable.
        /// </summary>
        static Sprite BottomSlice(Sprite src, float keep)
        {
            if (src == null || keep >= 0.999f) return src;
            var r = src.rect;
            // Sprite rects count upward from the texture's bottom, so the bottom slice
            // starts where the sprite does.
            var slice = Sprite.Create(src.texture,
                                      new Rect(r.x, r.y, r.width, r.height * keep),
                                      new Vector2(0.5f, 0.5f), src.pixelsPerUnit,
                                      0, SpriteMeshType.FullRect);
            slice.name = src.name + "_Edge";
            return slice;
        }

        float SignAspect()
        {
            return (limitSprite != null && limitSprite.rect.width > 0f)
                ? limitSprite.rect.height / limitSprite.rect.width
                : 1.257f;
        }

        /// <summary>
        /// The gate, placed so its board's underside lands exactly on a full pile — that
        /// is what makes it a threshold rather than a decoration. Built after the sheets
        /// so it draws over them, and the posts flank the top of the stack.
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
            // Board underside is signUnderside down from the sprite's top, so it is
            // (1 - signUnderside) up from its bottom. Whatever hangs below it — legs, a
            // stalk — then overlaps the top of the stack, which is what makes the sign
            // look like it is standing on the pile rather than floating over it.
            srt.anchoredPosition = new Vector2(
                0f, _pileH - _signH * (1f - signUnderside) + signLift);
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
                    if (!on || _paperImages[i] == null) continue;

                    // Whichever sheet is currently on top shows its whole self; the rest
                    // show edges only. Which one that is moves as the pile grows.
                    bool cap = i == shown - 1;
                    var want = cap ? paperSprite : _sliceSprite;
                    if (_paperImages[i].sprite != want)
                    {
                        _paperImages[i].sprite = want;
                        _papers[i].sizeDelta = new Vector2(_sheetW, cap ? _capH : _sliceH);
                    }
                }
            }
            // Derived from the fill rather than stored, so the number always agrees with
            // the stack on screen — including part-way through a burn.
            if (_readout != null)
                _readout.text = Mathf.RoundToInt(_maxLives * (1f - _value)).ToString();
        }
    }
}
