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
        [Tooltip("Scales all three sections together. 1 keeps the artwork's proportions: " +
                 "the stack reaches its height by repeating the middle, not by stretching.")]
        [SerializeField, Range(0.5f, 3f)] float pileHeightScale = 1f;
        [Tooltip("Middle bands in a full pile. One per life.")]
        [SerializeField] int pileCapacity = 10;
        [Tooltip("Rows from the sprite's top that are the fixed top sheet. Measured: the " +
                 "curled sheet ends at row 507 of 976.")]
        [SerializeField] int topSectionPixels = 507;
        [Tooltip("Rows that repeat. This band begins and ends on a shadow line between " +
                 "sheets, so tiling it seams where a layer boundary already is.")]
        [SerializeField] int middleSectionPixels = 188;
        [Tooltip("Repeats of the middle band per life, so the stack can reach from the " +
                 "ground up to the sign without stretching the sheets. Raising " +
                 "pileHeightScale instead makes each sheet taller but no wider, which " +
                 "distorts the drawing; this just lays down more of them.")]
        [SerializeField] int layersPerLife = 2;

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
        [Tooltip("Seconds the fire takes to swallow the stack.")]
        [SerializeField] float burnAwayDuration = 1.2f;

        [Header("Camp fire")]
        [Tooltip("Draws a fire over the pile for as long as Fire is burning it away. " +
                 "The burn shader chars the paper; this is the flame standing in front " +
                 "of it, and neither one knows about the other.")]
        [SerializeField] bool campFire = true;
        [Tooltip("Fire width relative to the pile. Over 1 so the flame overhangs the " +
                 "edges rather than looking contained by them.")]
        [SerializeField] float fireWidthScale = 1.2f;
        [Tooltip("Fire height relative to the stack as it currently stands. Over 1 so " +
                 "the flames lick past the top sheet instead of stopping flat on it.")]
        [SerializeField] float fireHeightScale = 1.08f;
        [Tooltip("Nudge the fire up or down against the base of the pile.")]
        [SerializeField] float fireLift = -6f;
        [Tooltip("When the paper fades out under the fire, as a fraction of the burn.")]
        [SerializeField] Vector2 paperFadeWindow = new Vector2(0.15f, 0.62f);

        [Header("Backdrop")]
        [Tooltip("A dark plate behind the pile and the LIMIT sign, so both read against " +
                 "whatever the background happens to be.")]
        [SerializeField] bool backdrop = true;
        [Tooltip("Low alpha: it is there to sit the pile and the sign on, not to box " +
                 "them in.")]
        [SerializeField] Color backdropColor = new Color(0.09f, 0.07f, 0.12f, 0.58f);
        [Tooltip("Margin around the pile and sign, x then y.")]
        [SerializeField] Vector2 backdropPadding = new Vector2(16f, 10f);

        [Header("Look")]
        [SerializeField] string titleText = "LIVES";
        [SerializeField] float titleFontSize = 30f;
        [SerializeField] float readoutFontSize = 28f;
        [SerializeField] Color titleBgColor = new Color(0.38f, 0.28f, 0.22f, 1f);
        [SerializeField] Color titleTextColor = Color.white;
        [SerializeField] Color readoutTextColor = new Color(0.38f, 0.28f, 0.22f, 1f);
        [SerializeField] Sprite panelSprite;

        const string FireShaderName = "PawType/CampFire";

        float _value;                 // 0 = full lives, 1 = none
        int _maxLives = 10;
        float _signW, _signH, _pileW, _pileH;
        float _topH, _midH, _botH;
        Image _top, _bottom;
        Image[] _mids;
        Image _fire;
        Material _fireMat;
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
            // Built here because it is sized from BuildPile's measurements, then sent to
            // the back of the track so it draws behind everything it is backing.
            if (backdrop) BuildBackdrop(rt);
            // Last, so the flame draws over the pile and the sign both.
            if (campFire) BuildFire(rt);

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

            int srcW = paperSprite != null ? Mathf.RoundToInt(paperSprite.rect.width) : 1;
            int srcH = paperSprite != null ? Mathf.RoundToInt(paperSprite.rect.height) : 1;
            int topPx = Mathf.Clamp(topSectionPixels, 1, srcH - 2);
            int midPx = Mathf.Clamp(middleSectionPixels, 1, srcH - topPx - 1);
            int botPx = srcH - topPx - midPx;

            // One drawn unit per source pixel, so the three sections keep their drawn
            // proportions whatever the stack is scaled to.
            float scale = (_pileW / srcW) * Mathf.Max(0.05f, pileHeightScale);
            _topH = topPx * scale;
            _midH = midPx * scale;
            _botH = botPx * scale;

            int cap = Mathf.Max(1, pileCapacity) * Mathf.Max(1, layersPerLife);
            _pileH = _botH + cap * _midH + _topH;

            track.anchorMin = new Vector2(0.5f, 0f);
            track.anchorMax = new Vector2(0.5f, 0f);
            track.pivot = new Vector2(0.5f, 0f);
            track.sizeDelta = new Vector2(_pileW, _pileH);
            track.anchoredPosition = Vector2.zero;

            // Sprite rects count up from the texture's bottom, so the top of the picture
            // is the highest rect and the base is the lowest.
            var r = paperSprite != null ? paperSprite.rect : new Rect(0f, 0f, 1f, 1f);
            Sprite topSpr = Slice(r.x, r.y + botPx + midPx, srcW, topPx, "Top");
            Sprite midSpr = Slice(r.x, r.y + botPx, srcW, midPx, "Mid");
            Sprite botSpr = Slice(r.x, r.y, srcW, botPx, "Base");

            _bottom = Section(track, "Base", botSpr, _botH, 0f);
            _mids = new Image[cap];
            for (int i = 0; i < cap; i++)
                _mids[i] = Section(track, "Layer" + i, midSpr, _midH, _botH + i * _midH);
            // Parked at full height; Apply moves it to wherever the stack currently ends.
            _top = Section(track, "TopSheet", topSpr, _topH, _botH + cap * _midH);
        }

        /// <summary>A horizontal band of a sprite, sharing its texture.</summary>
        Sprite Slice(float x, float y, int w, int h, string name)
        {
            if (paperSprite == null) return null;
            var sp = Sprite.Create(paperSprite.texture, new Rect(x, y, w, h),
                                   new Vector2(0.5f, 0.5f), paperSprite.pixelsPerUnit,
                                   0, SpriteMeshType.FullRect);
            sp.name = paperSprite.name + "_" + name;
            return sp;
        }

        /// <summary>
        /// One band of the stack, bottom-anchored at <paramref name="y"/>. Plain paper:
        /// the fire is drawn in front of the stack now, not into it, so no band needs a
        /// material of its own.
        /// </summary>
        Image Section(RectTransform track, string name, Sprite sprite, float h, float y)
        {
            var img = UiFactory.Panel(track, name, Color.white, sprite);
            img.type = Image.Type.Simple;
            img.preserveAspect = false;
            img.raycastTarget = false;

            var rt = (RectTransform)img.transform;
            rt.anchorMin = new Vector2(0.5f, 0f);
            rt.anchorMax = new Vector2(0.5f, 0f);
            rt.pivot = new Vector2(0.5f, 0f);
            rt.sizeDelta = new Vector2(_pileW, h);
            rt.anchoredPosition = new Vector2(0f, y);

            img.gameObject.SetActive(false);
            return img;
        }

        /// <summary>
        /// A dark plate behind the pile and the sign. Both are bottom-anchored to the
        /// track, so one rect from the floor to the top of the sign covers them.
        ///
        /// Not the old track Image switched back on: that was a slot the width of the
        /// column with the pile sitting inside it, which boxed the stack in. This is
        /// wider than both and sits behind them.
        /// </summary>
        void BuildBackdrop(RectTransform track)
        {
            float top = limitSprite != null
                ? _pileH + _signH * signUnderside + signLift
                : _pileH;

            var img = UiFactory.Panel(track, "Backdrop", backdropColor);
            var rt = (RectTransform)img.transform;
            rt.anchorMin = new Vector2(0.5f, 0f);
            rt.anchorMax = new Vector2(0.5f, 0f);
            rt.pivot = new Vector2(0.5f, 0f);
            rt.sizeDelta = new Vector2(Mathf.Max(_pileW, _signW) + backdropPadding.x * 2f,
                                       top + backdropPadding.y * 2f);
            rt.anchoredPosition = new Vector2(0f, -backdropPadding.y);
            rt.SetAsFirstSibling();
        }

        /// <summary>
        /// The flame that stands in front of the pile while it burns. One quad: the
        /// shader draws the whole fire, so there is nothing to pool and no particles to
        /// step. It is wider than the pile on purpose -- a fire that stops exactly at the
        /// paper's edge reads as a texture on the paper rather than as something burning.
        /// </summary>
        void BuildFire(RectTransform track)
        {
            var shader = Shader.Find(FireShaderName);
            if (shader == null)
            {
                Debug.LogWarning("MistakeMeter: " + FireShaderName + " not found; the " +
                                 "pile will char without a flame over it.");
                return;
            }

            // Sized in FitFire, against the stack as it stands when Fire is pressed.
            float w = _pileW * Mathf.Max(0.01f, fireWidthScale);
            float h = _pileH * Mathf.Max(0.01f, fireHeightScale);

            _fire = UiFactory.Panel(track, "CampFire", Color.white, UiFactory.SolidRect());
            _fire.type = Image.Type.Simple;
            _fire.preserveAspect = false;
            _fire.raycastTarget = false;

            var rt = (RectTransform)_fire.transform;
            rt.anchorMin = new Vector2(0.5f, 0f);
            rt.anchorMax = new Vector2(0.5f, 0f);
            rt.pivot = new Vector2(0.5f, 0f);
            rt.sizeDelta = new Vector2(w, h);
            rt.anchoredPosition = new Vector2(0f, fireLift);

            _fireMat = new Material(shader);
            // The warp reads the same tileable noise the burn uses. Without it the
            // blobs stay perfect circles and the cluster reads as machinery.
            _fireMat.SetTexture("_NoiseTex", UiFactory.Noise());
            // The shader works in UV space, which is square; without this the blobs come
            // out as ellipses on any quad that is not.
            _fireMat.SetFloat("_Aspect", h / Mathf.Max(0.01f, w));
            _fireMat.SetFloat("_Intensity", 0f);
            _fire.material = _fireMat;

            _fire.gameObject.SetActive(false);
        }

        /// <summary>
        /// Matches the fire to the stack as it currently stands, so it covers the paper
        /// whether that is ten sheets or one. The shader lays the fire out in UV, so the
        /// quad's shape is the fire's shape and _Aspect has to follow it.
        /// </summary>
        void FitFire()
        {
            if (_fire == null) return;

            int bands = Mathf.Clamp(Mathf.RoundToInt(_value * _maxLives)
                                    * Mathf.Max(1, layersPerLife), 0,
                                    _mids != null ? _mids.Length : 0);
            float curH = _botH + bands * _midH + _topH;

            float w = _pileW * Mathf.Max(0.01f, fireWidthScale);
            float h = curH * Mathf.Max(0.01f, fireHeightScale);

            var rt = (RectTransform)_fire.transform;
            rt.sizeDelta = new Vector2(w, h);
            rt.anchoredPosition = new Vector2(0f, fireLift);
            if (_fireMat != null) _fireMat.SetFloat("_Aspect", h / Mathf.Max(0.01f, w));
        }

        /// <summary>
        /// Fades the paper out under the fire. The stack has to go while the flames are
        /// at full strength -- let it outlast them and the pile reappears from behind a
        /// dying fire, which reads as the power-up failing.
        /// </summary>
        void SetPileAlpha(float a)
        {
            if (_bottom != null) Tint(_bottom, a);
            if (_mids != null)
                for (int i = 0; i < _mids.Length; i++) Tint(_mids[i], a);
            if (_top != null) Tint(_top, a);
        }

        static void Tint(Image img, float a)
        {
            if (img == null) return;
            var c = img.color;
            c.a = a;
            img.color = c;
        }

        /// <summary>
        /// Swells in, holds, and dies back, so the flame is not still burning over paper
        /// that is no longer there.
        /// </summary>
        void SetFire(float t, bool lit)
        {
            if (_fire == null) return;

            if (!lit)
            {
                if (_fire.gameObject.activeSelf) _fire.gameObject.SetActive(false);
                return;
            }

            if (!_fire.gameObject.activeSelf) _fire.gameObject.SetActive(true);
            float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / 0.18f))
                    * (1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((t - 0.72f) / 0.28f)));
            if (_fireMat != null) _fireMat.SetFloat("_Intensity", k);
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

            // Without the fire there is nothing to animate. Clearing outright beats
            // leaving the pile standing while the power-up appears to do nothing.
            if (_fire == null)
            {
                ResetMeter();
                return true;
            }

            FitFire();
            _burnAwayTime = 0f;
            _burningAway = true;
            return true;
        }

        void Update()
        {
            if (!_burningAway) return;
            _burnAwayTime += Time.deltaTime;

            float t = Mathf.Clamp01(_burnAwayTime / Mathf.Max(0.01f, burnAwayDuration));
            SetFire(t, true);

            float a = Mathf.Max(0.0001f, paperFadeWindow.y - paperFadeWindow.x);
            SetPileAlpha(1f - Mathf.SmoothStep(0f, 1f, (t - paperFadeWindow.x) / a));

            // Lives climb back as the stack goes, so the number matches the picture.
            if (_readout != null)
                _readout.text = Mathf.RoundToInt(_maxLives * (1f - _value * (1f - t))).ToString();

            if (t < 1f) return;

            SetFire(0f, false);
            SetPileAlpha(1f);
            _burningAway = false;
            // Apply rather than zeroing: a word that landed mid-burn has already moved the
            // count, and that mistake should survive the power-up.
            Apply();
        }

        void CancelBurnAway()
        {
            if (!_burningAway) return;
            _burningAway = false;
            SetFire(0f, false);
            SetPileAlpha(1f);
        }

        void OnDestroy()
        {
            // Created with new Material, so nothing else will collect it.
            if (_fireMat != null) Destroy(_fireMat);
        }

        void Apply()
        {
            if (_mids != null)
            {
                // layersPerLife bands per life spent. At none the stack is not there at
                // all, rather than a base and a top sheet sitting on nothing.
                int bands = Mathf.Clamp(Mathf.RoundToInt(_value * _maxLives)
                                        * Mathf.Max(1, layersPerLife), 0, _mids.Length);
                bool any = bands > 0;

                if (_bottom != null) _bottom.gameObject.SetActive(any);
                for (int i = 0; i < _mids.Length; i++)
                    if (_mids[i] != null) _mids[i].gameObject.SetActive(i < bands);

                if (_top != null)
                {
                    _top.gameObject.SetActive(any);
                    // The top sheet rides on whatever the stack currently is.
                    ((RectTransform)_top.transform).anchoredPosition =
                        new Vector2(0f, _botH + bands * _midH);
                }

            }

            if (_readout != null)
                _readout.text = Mathf.RoundToInt(_maxLives * (1f - _value)).ToString();
        }
    }
}
