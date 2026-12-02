using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace PawType
{
    /// <summary>
    /// Spawns, falls and recycles the word pills. Owns a fixed pool so nothing is
    /// allocated after startup.
    /// </summary>
    /// <summary>One difficulty tier's worth of words. A class, not a bare string[], so
    /// the tiers show as separate folds in the Inspector instead of one flat list.</summary>
    [Serializable]
    public class WordBank
    {
        public string[] words;
    }

    /// <summary>How a level dresses the words it spawns. The player types what they see.</summary>
    public enum CaseStyle { Lower, Capital, Mixed }

    /// <summary>How fast one word falls. Chosen per word at spawn, never changed after.</summary>
    public enum SpeedTier { Slow, Normal, Fast }

    /// <summary>
    /// Which falling word the player is meant to clear next. AnyWord, the default, has
    /// no such word: every word on screen can be typed in any order at no cost. The
    /// other two make one word the one to clear and add a sheet to the pile for clearing
    /// any other; they are kept from the spec but are not in use.
    /// </summary>
    // AnyWord is last so the values already serialized for the other two keep meaning
    // what they did.
    public enum PriorityPolicy { OldestSpawned, NearestDangerLine, AnyWord }

    /// <summary>What a cleared word was worth knowing about.</summary>
    public struct ClearInfo
    {
        public WordVariant Variant;
        /// <summary>
        /// False when the player cleared a word that was not the one to clear. Always
        /// true under <see cref="PriorityPolicy.AnyWord"/>, where every word is.
        /// </summary>
        public bool WasPriority;
        /// <summary>0 just above the keyboard, 1 at the top of the play area.</summary>
        public float Height01;
        /// <summary>Where the word was, in world space, for effects to start from.</summary>
        public Vector3 WorldPos;
    }

    public class WordSpawner : MonoBehaviour
    {
        public event Action<FallingWord> WordReachedFloor;

        /// <summary>
        /// Raised as a coloured word is cleared, with where the word was (a world point):
        /// the charge is earned, and the game flies it from there to its power-up. The
        /// listener calls <see cref="ChargeLanded"/> when it gets there.
        /// </summary>
        public event Action<WordVariant, Vector3> OrbArrived;

        /// <summary>
        /// The charge has reached its power-up: the key or pill ripples and its "+1" pops.
        /// </summary>
        public void ChargeLanded(WordVariant variant)
        {
            RippleKey(RippleFor(variant));
        }

        /// <summary>
        /// The power-ups are a column of pills, one above the other, rather than keys: the
        /// "+1" pops out to the left of its pill, clear of the pill above.
        /// </summary>
        public bool PlusBeside { get; set; }

        [Header("Scene refs")]
        [Tooltip("The floor. A word that reaches this panel's top edge counts as a mistake.")]
        [SerializeField] RectTransform keyboardPanel;

        [Header("Words")]
        [Tooltip("Word banks by difficulty tier: 0 is shortest. A level draws from a range " +
                 "of tiers. No word may be a prefix of another ACROSS ALL BANKS — typing " +
                 "the short one would clear it and leave the long one untypable.")]
        [SerializeField]
        WordBank[] banks =
        {
            // Tier 0 — 3 to 5 letters, for levels 1-5 and 16-20.
            new WordBank { words = new[] {
                "ask", "bud", "cog", "dim", "elk", "fog", "gum", "hop", "ivy", "jam",
                "keg", "lid", "mug", "nap", "oak", "pod", "rug", "sly", "tub", "urn",
                "van", "wig", "yak", "zip",
                "brisk", "dewy", "frost", "jade", "murk", "quilt", "vouch", "zesty" } },
            // Tier 1 — 5 to 8 letters, for levels 6-15 and 21-25.
            new WordBank { words = new[] {
                "amber", "crisp", "drift", "flint", "gloss", "prowl", "shard", "tulip",
                "bramble", "thicket", "whisker", "juniper",
                "gallop", "timber", "hazard", "velvet", "jigsaw", "plunge", "quartz",
                "rhythm", "sphinx", "wobble", "cactus", "fondue", "muzzle", "oxygen",
                "quagmire", "blizzard", "puzzling", "hazelnut", "jubilant", "vexation",
                "windmill", "scramble", "twilight", "firewood", "knapsack", "mosquito" } },
        };

        [Header("Difficulty")]
        [Tooltip("Seconds for a word to cross the play area. Used instead of units/second " +
                 "because the canvas scales with device aspect, so units/second would mean " +
                 "different difficulty on different phones.")]
        [SerializeField] float fallDurationSeconds = 6f;
        [Tooltip("Multipliers on the level's base fall time. Above 1 is slower. Exact " +
                 "velocities are an open question in the spec, so they live here.")]
        [SerializeField] float slowTierMul = 1.45f;
        [SerializeField] float normalTierMul = 1f;
        [SerializeField] float fastTierMul = 0.68f;
        [Tooltip("Which word counts as the one to clear. Any Word lets the player type " +
                 "whatever is on screen in any order. The other two single out one word, " +
                 "dim the rest, and add a sheet to the pile for clearing out of turn.")]
        [SerializeField] PriorityPolicy priorityPolicy = PriorityPolicy.AnyWord;
        [Tooltip("How much a word that is NOT the priority one is dimmed. Unused under " +
                 "Any Word, where nothing is dimmed.")]
        [SerializeField, Range(0.2f, 1f)] float nonPriorityDim = 0.55f;

        [Header("Danger line")]
        [Tooltip("Draws the red line a word must not cross. Off: the line is not drawn, " +
                 "though words are still missed at the same place. When drawn, it is placed " +
                 "from the same measurement the miss test uses, so the two cannot drift apart.")]
        // A new name on purpose: the old showDangerLine was saved as on in the scene, and
        // the line is now hidden unless someone turns it back on here.
        [SerializeField] bool drawDangerLine = false;
        [SerializeField] Color dangerLineColor = new Color(0.86f, 0.26f, 0.22f, 0.75f);
        [SerializeField] float dangerLineThickness = 5f;
        [SerializeField] float spawnInterval = 2f;
        [SerializeField] int maxSimultaneousWords = 4;
        [SerializeField] int poolSize = 8;
        [SerializeField] float floorOffset = 0f;
        [SerializeField] float spawnSidePadding = 24f;

        [Header("Look")]
        [SerializeField] float wordHeight = 96f;
        [Tooltip("Padding each side of the text. Must clear the scroll's rolled ends " +
                 "(~33 units at the current import) or long words run under them.")]
        [SerializeField] float wordPadX = 52f;
        [SerializeField] float wordFontSize = 44f;
        [Tooltip("White leaves the scroll artwork untinted.")]
        [SerializeField] Color wordColor = Color.white;
        [Tooltip("Blue parchment. Clearing one banks a freeze. A separate sprite rather " +
                 "than a tint: Image.color multiplies, and the cream scroll's blue channel " +
                 "is its lowest, so no tint can make it read as blue.")]
        [SerializeField] Sprite blueWordSprite;
        [Tooltip("Red parchment. Clearing one banks a flame.")]
        [SerializeField] Sprite redWordSprite;
        [Tooltip("Purple parchment. Clearing one banks a slash.")]
        [SerializeField] Sprite purpleWordSprite;
        [Tooltip("Green parchment. Clearing one banks a slow.")]
        [SerializeField] Sprite greenWordSprite;
        [Tooltip("Chance a spawning word is blue, red, purple or green. The rest are normal.")]
        [SerializeField, Range(0f, 0.5f)] float blueWordChance = 0.03f;
        [SerializeField, Range(0f, 0.5f)] float redWordChance = 0.03f;
        [SerializeField, Range(0f, 0.5f)] float purpleWordChance = 0.03f;
        [SerializeField, Range(0f, 0.5f)] float greenWordChance = 0.03f;
        [Tooltip("Text on a plain parchment.")]
        [SerializeField] Color wordTextColor = new Color(0.36f, 0.22f, 0.12f, 1f);
        [Tooltip("Text on a blue parchment — the ones that bank a freeze.")]
        [SerializeField] Color blueTextColor = new Color(0.11f, 0.29f, 0.56f, 1f);
        [Tooltip("Text on a red parchment — the ones that bank a flame.")]
        [SerializeField] Color redTextColor = new Color(0.60f, 0.15f, 0.08f, 1f);
        [Tooltip("Text on a purple parchment — the ones that bank a slash.")]
        [SerializeField] Color purpleTextColor = new Color(0.38f, 0.16f, 0.60f, 1f);
        [Tooltip("Text on a green parchment — the ones that bank a slow.")]
        [SerializeField] Color greenTextColor = new Color(0.13f, 0.40f, 0.12f, 1f);
        [Tooltip("Letters already typed, on a plain parchment. Each of these three is the " +
                 "parchment's own hue at full strength, so the typed part lights up " +
                 "without leaving the paper's palette.")]
        [SerializeField] Color matchTextColor = new Color(0.79f, 0.53f, 0.05f, 1f);
        [Tooltip("Letters already typed, on a blue parchment.")]
        [SerializeField] Color matchBlueTextColor = new Color(0.02f, 0.43f, 0.82f, 1f);
        [Tooltip("Letters already typed, on a red parchment.")]
        [SerializeField] Color matchRedTextColor = new Color(0.82f, 0.27f, 0.02f, 1f);
        [Tooltip("Letters already typed, on a purple parchment.")]
        [SerializeField] Color matchPurpleTextColor = new Color(0.58f, 0.20f, 0.88f, 1f);
        [Tooltip("Letters already typed, on a green parchment.")]
        [SerializeField] Color matchGreenTextColor = new Color(0.16f, 0.58f, 0.08f, 1f);
        [Tooltip("The scroll. Sliced, so the rolled ends stay put and only the parchment " +
                 "stretches as a word gets longer.")]
        [SerializeField] Sprite wordSprite;

        [Header("Slash")]
        [Tooltip("Halves in flight at once. Two per word, so this caps how many words one " +
                 "slash can cut.")]
        [SerializeField] int shardPool = 16;
        [Tooltip("Seconds for a cut half to drift apart and fade.")]
        [SerializeField] float shardFade = 0.4f;
        [Tooltip("How far the halves separate across the cut.")]
        [SerializeField] float shardSeparation = 34f;
        [Tooltip("How far they slide along the cut, which is what sells a blade rather " +
                 "than something pulled apart.")]
        [SerializeField] float shardSlide = 26f;
        [Tooltip("How far both halves sink while they fade.")]
        [SerializeField] float shardDrop = 40f;
        [Tooltip("How far the cut tilts off horizontal, either way. Each word draws its " +
                 "own angle from this, so no two are cut alike.")]
        [SerializeField] float cutAngleSpread = 42f;
        [Tooltip("How fast a half tumbles as it falls away, in degrees per second.")]
        [SerializeField] float shardSpin = 110f;


        [Header("Freeze (Ice power-up)")]
        [Tooltip("How long the words stay held.")]
        [SerializeField] float freezeDuration = 4.12f;
        [Tooltip("Seconds for the ice to spread over a parchment. It then holds until the " +
                 "freeze ends and is dropped outright — no thaw.")]
        [SerializeField] float freezeSpreadSeconds = 0.55f;

        [Header("Collect (coloured words)")]
        [Tooltip("Seconds a cleared coloured parchment ripples away for.")]
        [SerializeField] float collectDuration = 0.5f;
        [Tooltip("Seconds the power-up key ripples for as it takes the charge.")]
        [SerializeField] float keyRippleDuration = 0.6f;
        [Tooltip("How much the key's icon swells as the charge lands.")]
        [SerializeField] float keyPunch = 0.15f;
        [Tooltip("The \"+1\" that pops up above the key as the charge lands: its size, how " +
                 "far it rises, and how long it lasts. Another charge while it shows counts " +
                 "it up instead of starting over.")]
        [SerializeField] float plusSize = 42f;
        [SerializeField] float plusRise = 60f;
        [SerializeField] float plusDuration = 0.85f;
        [Tooltip("Colour of the ripple's rings, on a blue parchment and its key, and on a " +
                 "red one and its key.")]
        [SerializeField] Color blueRippleColor = new Color(0.55f, 0.85f, 1f, 1f);
        [SerializeField] Color redRippleColor = new Color(1f, 0.62f, 0.35f, 1f);
        [SerializeField] Color purpleRippleColor = new Color(0.82f, 0.62f, 1f, 1f);
        [SerializeField] Color greenRippleColor = new Color(0.62f, 0.95f, 0.52f, 1f);

        [Header("Slow (Turtle power-up)")]
        [Tooltip("How long the fall stays slowed.")]
        [SerializeField] float slowDuration = 6f;
        [Tooltip("Fall speed while slowed, as a fraction of normal.")]
        [SerializeField, Range(0.1f, 0.9f)] float slowFactor = 0.4f;
        [SerializeField] Color slowPulseColor = new Color(0.44f, 0.86f, 0.36f, 1f);
        [Tooltip("Pulses per second of the green glow.")]
        [SerializeField] float slowPulseRate = 1.6f;
        [SerializeField, Range(0f, 1f)] float slowPulseMin = 0.14f;
        [SerializeField, Range(0f, 1f)] float slowPulseMax = 0.55f;

        const string FrostShaderName = "PawType/FrostedPaper";
        string _prefix = "";
        string[] _matchHex;     // indexed by WordVariant
        Shader _frostShader;
        float _freezeTimer;
        float _slowTimer;

        /// <summary>True while the Turtle power-up is holding the fall back.</summary>
        public bool Slowed { get { return _slowTimer > 0f; } }

        /// <summary>How much of the slow is still to run: 1 just used, 0 when not slowed.</summary>
        public float SlowLeft { get { return slowDuration > 0f ? Mathf.Clamp01(_slowTimer / slowDuration) : 0f; } }

        /// <summary>How much of the freeze is still to run: 1 just used, 0 when not frozen.</summary>
        public float FreezeLeft { get { return freezeDuration > 0f ? Mathf.Clamp01(_freezeTimer / freezeDuration) : 0f; } }

        /// <summary>Slows every falling word. False if a slow is already running.</summary>
        public bool SlowAll()
        {
            if (_slowTimer > 0f) return false;
            _slowTimer = slowDuration;
            return true;
        }
        RectTransform _fireTarget, _iceTarget, _slashTarget, _turtleTarget;

        const string RippleShaderName = "PawType/Ripple";
        Shader _rippleShader;

        /// <summary>A power-up key rippling as it takes a charge.</summary>
        class KeyRipple
        {
            public Image Face, Icon;
            public Material FaceMat, IconMat;     // the ripple, made the first time
            public Material FaceWas, IconWas;     // what they had before, put back after
            public Color Color;
            public float Age = 99f;
            public TMP_Text Plus;                 // the "+1" above the key
            public float PlusAge = 99f;
            public int PlusCount;
        }

        /// <summary>
        /// Above the keyboard, so the "+1" over a key is not drawn under the keys. Built
        /// once, beside the keyboard's panel.
        /// </summary>
        RectTransform _keyFxLayer;

        readonly KeyRipple _fireRipple = new KeyRipple(), _iceRipple = new KeyRipple(),
                           _slashRipple = new KeyRipple(), _turtleRipple = new KeyRipple();

        KeyRipple[] AllRipples { get { return new[] { _fireRipple, _iceRipple, _slashRipple, _turtleRipple }; } }

        /// <summary>
        /// The power-up keys a coloured word's charge goes to. Set by TypingGame once the
        /// keyboard exists.
        /// </summary>
        public void SetCollectTargets(RectTransform fire, RectTransform ice, RectTransform slash, RectTransform turtle)
        {
            _fireTarget = fire;
            _iceTarget = ice;
            _slashTarget = slash;
            _turtleTarget = turtle;
            FindKey(_fireRipple, fire, redRippleColor);
            FindKey(_iceRipple, ice, blueRippleColor);
            FindKey(_slashRipple, slash, purpleRippleColor);
            FindKey(_turtleRipple, turtle, greenRippleColor);
        }

        /// <summary>Where a coloured word's charge goes, and the ripple that marks it landing.</summary>
        RectTransform TargetFor(WordVariant v)
        {
            switch (v)
            {
                case WordVariant.Red: return _fireTarget;
                case WordVariant.Blue: return _iceTarget;
                case WordVariant.Purple: return _slashTarget;
                case WordVariant.Green: return _turtleTarget;
                default: return null;
            }
        }

        KeyRipple RippleFor(WordVariant v)
        {
            switch (v)
            {
                case WordVariant.Red: return _fireRipple;
                case WordVariant.Purple: return _slashRipple;
                case WordVariant.Green: return _turtleRipple;
                default: return _iceRipple;
            }
        }

        /// <summary>True while the Ice power-up is holding the words in place.</summary>
        public bool Frozen { get { return _freezeTimer > 0f; } }

        /// <summary>
        /// Whether anything on the board can be typed right now -- a word that is falling
        /// rather than already cleared and flying off.
        /// </summary>
        public bool AnyTypeable
        {
            get
            {
                for (int i = 0; i < _active.Count; i++)
                    if (!_active[i].Collecting) return true;
                return false;
            }
        }

        readonly List<string> _pool = new List<string>();   // the words this level draws from
        readonly List<string> _reserved = new List<string>(); // the power-up words: never falling words
        bool _shuffled;                                       // the pool is reshuffled each time round
        readonly System.Random _rng = new System.Random();
        CaseStyle _caseStyle = CaseStyle.Lower;
        float _caseChance;
        float _slowW = 0.7f, _normalW = 0.3f, _fastW;
        RectTransform _dangerLine;
        int _seq;

        /// <summary>
        /// The word the player is meant to clear. Null when nothing is falling, and always
        /// null under <see cref="PriorityPolicy.AnyWord"/>.
        /// </summary>
        public FallingWord Priority { get; private set; }

        readonly Stack<FallingWord> _free = new Stack<FallingWord>();
        readonly List<FallingWord> _active = new List<FallingWord>();

        /// <summary>
        /// One half of a slashed word. The mask is the half; the art and label inside it
        /// are the whole word, shifted so the mask reveals just this half. Clipping rather
        /// than redrawing is what cuts the text as cleanly as the parchment.
        /// </summary>
        class Shard
        {
            public RectTransform Rt;        // pivot: carries position and tumble
            public RectTransform Mask;      // the half-plane, rotated to the cut
            public RectTransform Inner;     // the whole word, upright under the mask
            public CanvasGroup Group;
            public Image Img;
            public TMP_Text Label;
            public Vector2 From, Drift;
            public float Time, Spin;
            public bool Active;
        }

        readonly Stack<Shard> _freeShards = new Stack<Shard>();
        readonly List<Shard> _liveShards = new List<Shard>();
        RectTransform _area;
        float _timer;
        int _next;

        public bool Running { get; set; }

        public void Build()
        {
            _area = (RectTransform)transform;

            // Resolved once. A miss leaves Frost null on every pill and the Ice power-up
            // still holds the words — it simply does not ice them — rather than rendering
            // the whole board magenta.
            // Cached: the highlight tag is rebuilt on every keystroke, and these do not
            // change between them.
            _matchHex = new string[5];
            _matchHex[(int)WordVariant.Normal] = ColorUtility.ToHtmlStringRGB(matchTextColor);
            _matchHex[(int)WordVariant.Blue] = ColorUtility.ToHtmlStringRGB(matchBlueTextColor);
            _matchHex[(int)WordVariant.Red] = ColorUtility.ToHtmlStringRGB(matchRedTextColor);
            _matchHex[(int)WordVariant.Purple] = ColorUtility.ToHtmlStringRGB(matchPurpleTextColor);
            _matchHex[(int)WordVariant.Green] = ColorUtility.ToHtmlStringRGB(matchGreenTextColor);

            _frostShader = Shader.Find(FrostShaderName);
            if (_frostShader == null)
                Debug.LogWarning("[PawType] " + FrostShaderName + " not found; words will " +
                                 "freeze without the frost. Add it to Always Included Shaders.");

            for (int i = 0; i < poolSize; i++)
            {
                var w = CreatePill(i);
                w.gameObject.SetActive(false);
                _free.Push(w);
            }

            if (drawDangerLine)
            {
                // First child, so it draws behind every word rather than across them.
                var img = UiFactory.Panel(_area, "DangerLine", dangerLineColor,
                                          UiFactory.SolidRect());
                img.type = Image.Type.Simple;
                img.raycastTarget = false;
                _dangerLine = (RectTransform)img.transform;
                _dangerLine.anchorMin = new Vector2(0f, 1f);
                _dangerLine.anchorMax = new Vector2(1f, 1f);
                _dangerLine.pivot = new Vector2(0.5f, 0.5f);
                _dangerLine.sizeDelta = new Vector2(0f, dangerLineThickness);
            }

            for (int i = 0; i < shardPool; i++) _freeShards.Push(CreateShard(i));

            var fxParent = keyboardPanel != null ? keyboardPanel.parent as RectTransform
                                                 : _area.parent as RectTransform;
            if (fxParent != null)
            {
                _keyFxLayer = UiFactory.Rect(fxParent, "KeyFxLayer");
                if (keyboardPanel != null && keyboardPanel.parent == fxParent)
                    _keyFxLayer.SetSiblingIndex(keyboardPanel.GetSiblingIndex() + 1);
                else
                    _keyFxLayer.SetAsLastSibling();
            }

            _rippleShader = Shader.Find(RippleShaderName);
            if (_rippleShader == null)
                Debug.LogWarning("[PawType] " + RippleShaderName + " not found; coloured " +
                                 "words will fade without rippling.");

            // Tier 0 until a level says otherwise, so the spawner works standalone.
            if (_pool.Count == 0) RebuildPool(0, 0);
        }

        /// <summary>
        /// Three nested nodes, and each one earns its place.
        ///
        /// Pivot carries the half's position and its tumble. Mask is a stencil Mask
        /// rotated to the cut, covering the half-plane on one side of it — a RectMask2D
        /// cannot do this job, because it clips to a screen-aligned rectangle and so can
        /// only ever cut horizontally or vertically, however the shard is turned. Content
        /// holds the whole word, counter-rotated so it still reads upright under an angled
        /// mask, and it is inside the mask so the text is cut as cleanly as the parchment.
        /// </summary>
        Shard CreateShard(int index)
        {
            var rt = UiFactory.Rect(_area, "Shard" + index);
            // Same anchoring as a word pill, so a word's anchoredPosition can be handed
            // straight over without converting anything.
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(200f, wordHeight);
            var group = rt.gameObject.AddComponent<CanvasGroup>();
            group.interactable = false;
            group.blocksRaycasts = false;

            var maskImg = UiFactory.Panel(rt, "Half", Color.white, UiFactory.SolidRect());
            maskImg.type = Image.Type.Simple;
            maskImg.raycastTarget = false;
            var mask = (RectTransform)maskImg.transform;
            mask.anchorMin = new Vector2(0.5f, 0.5f);
            mask.anchorMax = new Vector2(0.5f, 0.5f);
            mask.pivot = new Vector2(0.5f, 0.5f);
            var m = mask.gameObject.AddComponent<Mask>();
            m.showMaskGraphic = false;

            var img = UiFactory.Panel(mask, "Art", wordColor, wordSprite);
            img.type = Image.Type.Sliced;
            img.raycastTarget = false;
            var inner = (RectTransform)img.transform;
            inner.anchorMin = new Vector2(0.5f, 0.5f);
            inner.anchorMax = new Vector2(0.5f, 0.5f);
            inner.pivot = new Vector2(0.5f, 0.5f);
            inner.sizeDelta = new Vector2(200f, wordHeight);

            var label = UiFactory.Label(inner, "Label", "", wordFontSize, wordTextColor);
            label.raycastTarget = false;

            rt.gameObject.SetActive(false);
            return new Shard { Rt = rt, Mask = mask, Inner = inner, Group = group,
                               Img = img, Label = label };
        }

        FallingWord CreatePill(int index)
        {
            var img = UiFactory.Panel(_area, "Word" + index, wordColor, wordSprite);
            var rt = (RectTransform)img.transform;
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(200f, wordHeight);

            // No generated outline here: the scroll artwork brings its own edge, and a plum
            // ring over it would read as a box around a scroll. Border stays null, which the
            // burn animation already tolerates.
            var fw = rt.gameObject.AddComponent<FallingWord>();
            fw.Rect = rt;
            fw.Background = img;

            if (_frostShader != null)
            {
                // One material per pill: each needs its own _Freeze and its own patch of
                // noise, and a MaterialPropertyBlock does not reach a CanvasRenderer.
                var fm = new Material(_frostShader);
                fm.SetTexture("_NoiseTex", UiFactory.Noise());
                fm.SetFloat("_Freeze", 0f);
                fm.SetVector("_NoiseOffset", new Vector4(
                    UiFactory.Hash01(index, 13), UiFactory.Hash01(index, 37),
                    UiFactory.Hash01(index, 53), UiFactory.Hash01(index, 67)));
                img.material = fm;
                fw.Frost = fm;
            }

            // Green pulse, also before the label so the word stays readable through it.
            var srt = UiFactory.Rect(rt, "Slow");
            var simg = srt.gameObject.AddComponent<Image>();
            simg.type = Image.Type.Sliced;
            simg.pixelsPerUnitMultiplier = 1f;
            simg.raycastTarget = false;
            simg.enabled = false;
            fw.Slow = simg;

            fw.Label = UiFactory.Label(rt, "Label", "", wordFontSize, wordTextColor);

            return fw;
        }

        /// <summary>
        /// Everything a level changes about the board, pushed in one call so a level-up is
        /// a single hand-off rather than six separate setters that could be half-applied.
        /// </summary>
        public void ApplyDifficulty(float fallSeconds, float spawnSeconds, int maxWords,
                                    int minTier, int maxTier, CaseStyle style, float caseChance,
                                    float slowWeight, float normalWeight, float fastWeight)
        {
            // Normalised here rather than trusted: the table is hand-authored and a row
            // that does not add to 1 would quietly bias every spawn on that level.
            float sum = Mathf.Max(0.0001f, slowWeight + normalWeight + fastWeight);
            _slowW = slowWeight / sum;
            _normalW = normalWeight / sum;
            _fastW = fastWeight / sum;

            fallDurationSeconds = Mathf.Max(0.5f, fallSeconds);
            spawnInterval = Mathf.Max(0.25f, spawnSeconds);
            // Never past the pool: a word with no pill to live in would simply not spawn,
            // and the level would quietly be easier than it was authored to be.
            maxSimultaneousWords = Mathf.Clamp(maxWords, 1, poolSize);
            _caseStyle = style;
            _caseChance = Mathf.Clamp01(caseChance);
            RebuildPool(minTier, maxTier);
        }

        /// <summary>
        /// The words the player types to use a power-up. No falling word may be one of them,
        /// start with one, be the start of one, or share its first four letters: typing it
        /// would set the power-up off, or the power-up would be typed through it.
        /// </summary>
        public void SetReserved(IEnumerable<string> words)
        {
            _reserved.Clear();
            if (words == null) return;
            foreach (var w in words)
                if (!string.IsNullOrEmpty(w)) _reserved.Add(w.Trim().ToLowerInvariant());
        }

        public bool IsReserved(string word)
        {
            word = word.ToLowerInvariant();
            foreach (var r in _reserved)
            {
                if (word.StartsWith(r, StringComparison.Ordinal) || r.StartsWith(word, StringComparison.Ordinal))
                    return true;
                int n = Mathf.Min(4, Mathf.Min(word.Length, r.Length));
                if (n == 4 && string.CompareOrdinal(word, 0, r, 0, 4) == 0) return true;
            }
            return false;
        }

        /// <summary>
        /// The level's own list of words, in place of the tier banks: a fresh shuffle, then
        /// every word once before any comes round again (reshuffled). Blank lines, repeats,
        /// reserved words and any word that is the start of another are left out, the last
        /// with a warning, as typing the short one would leave the long one untypable.
        /// </summary>
        public void SetWords(IList<string> words)
        {
            _pool.Clear();
            _next = 0;
            if (words != null)
                foreach (var raw in words)
                {
                    if (string.IsNullOrEmpty(raw)) continue;
                    string w = raw.Trim().ToLowerInvariant();
                    if (w.Length == 0 || _pool.Contains(w)) continue;
                    if (IsReserved(w))
                    {
                        Debug.LogWarning("[PawType] Word list: \"" + w + "\" clashes with a power-up word; left out.", this);
                        continue;
                    }
                    string clash = null;
                    foreach (var p in _pool)
                        if (p.StartsWith(w, StringComparison.Ordinal) || w.StartsWith(p, StringComparison.Ordinal)) { clash = p; break; }
                    if (clash != null)
                    {
                        Debug.LogWarning("[PawType] Word list: \"" + w + "\" and \"" + clash + "\" start the same way; \"" + w + "\" left out.", this);
                        continue;
                    }
                    _pool.Add(w);
                }
            _shuffled = true;
            Shuffle();
        }

        void Shuffle()
        {
            for (int i = _pool.Count - 1; i > 0; i--)
            {
                int j = _rng.Next(i + 1);
                var t = _pool[i]; _pool[i] = _pool[j]; _pool[j] = t;
            }
        }

        void RebuildPool(int minTier, int maxTier)
        {
            _pool.Clear();
            _next = 0;
            _shuffled = false;
            if (banks == null || banks.Length == 0) return;

            int lo = Mathf.Clamp(minTier, 0, banks.Length - 1);
            int hi = Mathf.Clamp(maxTier, lo, banks.Length - 1);
            for (int t = lo; t <= hi; t++)
            {
                if (banks[t] == null || banks[t].words == null) continue;
                for (int i = 0; i < banks[t].words.Length; i++)
                {
                    string word = banks[t].words[i];
                    // Banked lowercase; the case a word is shown in is decided per spawn.
                    if (!string.IsNullOrEmpty(word) && !IsReserved(word)) _pool.Add(word.ToLowerInvariant());
                }
            }
        }

        /// <summary>Called by TypingGame when a run starts or restarts.</summary>
        public void ResetAll()
        {
            for (int i = _active.Count - 1; i >= 0; i--) Release(_active[i]);
            _active.Clear();
            ClearShards();
            ClearKeyRipples();
            _timer = 0f;
            _freezeTimer = 0f;
            _slowTimer = 0f;
            _next = 0;
        }

        void Update()
        {
            // Ahead of the Running check on purpose: a slash landing on the same frame the
            // run ends should still finish falling apart rather than freezing mid-air.
            if (_liveShards.Count > 0) StepShards(Time.deltaTime);
            // Also ahead of it: the key's ripple should finish, and put the key back as it
            // was, even when the run has just ended.
            StepKeyRipples(Time.deltaTime);

            if (!Running || _area == null) return;

            if (_freezeTimer > 0f)
            {
                _freezeTimer -= Time.deltaTime;
                // No thaw: the frost is dropped outright and the scroll is as it was.
                if (_freezeTimer <= 0f) { _freezeTimer = 0f; ClearFrost(); }
            }

            // Read AFTER the tick, not before. Captured beforehand, the frame on which the
            // freeze expires still counts as frozen, so the loop below re-enables the frost
            // ClearFrost just removed — and from the next frame nothing touches it again,
            // leaving every word iced over permanently.
            if (_slowTimer > 0f)
            {
                _slowTimer -= Time.deltaTime;
                if (_slowTimer <= 0f) { _slowTimer = 0f; ClearSlow(); }
            }

            bool frozen = _freezeTimer > 0f;
            bool slowed = _slowTimer > 0f;

            if (!frozen)
            {
                // Spawning pauses with the falling, or words would stack up at the top
                // unable to descend.
                _timer += Time.deltaTime;
                if (_timer >= spawnInterval)
                {
                    _timer -= spawnInterval;
                    Spawn();
                }
            }

            if (_active.Count == 0) return;

            // How far the ice has spread, shared by every word on the board.
            float frost = frozen
                ? Mathf.Clamp01((freezeDuration - _freezeTimer)
                                / Mathf.Max(0.01f, freezeSpreadSeconds))
                : 0f;

            // One pulse value for the whole board, so the words breathe together rather
            // than each flickering on its own phase.
            float pulse = slowed
                ? Mathf.Lerp(slowPulseMin, slowPulseMax,
                             0.5f + 0.5f * Mathf.Sin(Time.time * slowPulseRate * Mathf.PI * 2f))
                : 0f;

            float areaH = _area.rect.height;
            float floorY = FloorWorldY();

            if (_dangerLine != null)
            {
                // Positioned from floorY itself rather than from its own constant, so the
                // line the player sees is literally the line the miss test uses.
                float localY = _area.InverseTransformPoint(new Vector3(0f, floorY, 0f)).y;
                _dangerLine.anchoredPosition = new Vector2(0f, localY - _area.rect.yMax);
            }

            // Backwards so a release mid-loop is safe.
            for (int i = _active.Count - 1; i >= 0; i--)
            {
                var w = _active[i];

                if (w.Collecting)
                {
                    // Already cleared and on its way out: no falling, no floor, no freeze.
                    StepCollect(w);
                    continue;
                }

                if (frozen)
                {
                    // Held in place: no descent and no floor test, so a word sitting at the
                    // edge cannot register as a miss while it is frozen. Set every frame
                    // rather than once, so a word spawned mid-freeze ices over too.
                    if (w.Frost != null) w.Frost.SetFloat("_Freeze", frost);
                    continue;
                }

                if (slowed && w.Slow != null)
                {
                    // Match the word's own parchment, so the glow sits exactly on its
                    // silhouette whichever variant it is.
                    w.Slow.enabled = true;
                    w.Slow.sprite = w.Background.sprite;
                    var sc = slowPulseColor; sc.a = pulse; w.Slow.color = sc;
                }

                // Per word, from the tier it was given at spawn.
                float speed = areaH / Mathf.Max(0.01f, w.FallSeconds);
                if (slowed) speed *= slowFactor;

                var p = w.Rect.anchoredPosition;
                p.y -= speed * Time.deltaTime;
                w.Rect.anchoredPosition = p;

                float bottom = w.Rect.TransformPoint(new Vector3(0f, w.Rect.rect.yMin, 0f)).y;
                if (bottom <= floorY)
                {
                    Release(w);
                    var h = WordReachedFloor;
                    if (h != null) h(w);
                }
            }

            ResolvePriority();
        }

        /// <summary>
        /// The floor in world space, read from the keyboard's own top edge every frame.
        /// Both operands come from live rects, so this stays correct on any aspect ratio —
        /// with CanvasScaler match 0.5 the canvas's local height is device-dependent and a
        /// hardcoded Y would be wrong somewhere.
        /// </summary>
        float FloorWorldY()
        {
            if (keyboardPanel == null)
                return _area.TransformPoint(new Vector3(0f, _area.rect.yMin, 0f)).y + floorOffset;
            return keyboardPanel.TransformPoint(new Vector3(0f, keyboardPanel.rect.yMax, 0f)).y + floorOffset;
        }

        void Spawn()
        {
            if (_free.Count == 0 || _active.Count >= maxSimultaneousWords) return;
            if (_pool.Count == 0) return;

            string word = NextWord();
            if (word == null) return;

            var w = _free.Pop();
            w.SetWord(word, wordPadX, wordHeight);
            w.SpawnSeq = _seq++;
            w.Tier = RollTier();
            w.FallSeconds = fallDurationSeconds * TierMultiplier(w.Tier);

            float roll = UnityEngine.Random.value;
            if ((roll -= blueWordChance) < 0f) w.Variant = WordVariant.Blue;
            else if ((roll -= redWordChance) < 0f) w.Variant = WordVariant.Red;
            else if ((roll -= purpleWordChance) < 0f) w.Variant = WordVariant.Purple;
            else if ((roll -= greenWordChance) < 0f) w.Variant = WordVariant.Green;
            else w.Variant = WordVariant.Normal;
            // All the parchments share the same dimensions and 9-slice border, so swapping the
            // sprite does not disturb the stretching.
            w.Background.sprite = SpriteFor(w.Variant);

            float areaW = _area.rect.width;
            float halfW = w.Rect.sizeDelta.x * 0.5f;
            float min = spawnSidePadding + halfW;
            float max = areaW - spawnSidePadding - halfW;
            float x = max <= min ? areaW * 0.5f : UnityEngine.Random.Range(min, max);

            // Assume not priority. ResolvePriority runs later this frame and promotes it
            // if it is; its change-guard means nothing would re-apply the dim otherwise.
            w.IsPriority = false;
            ApplyLabel(w);
            SetDim(w, true);

            w.Rect.anchoredPosition = new Vector2(x, wordHeight * 0.5f);
            w.gameObject.SetActive(true);
            _active.Add(w);
        }

        Color TextColorFor(WordVariant v)
        {
            if (v == WordVariant.Blue) return blueTextColor;
            if (v == WordVariant.Red) return redTextColor;
            if (v == WordVariant.Purple) return purpleTextColor;
            if (v == WordVariant.Green) return greenTextColor;
            return wordTextColor;
        }

        /// <summary>
        /// Colours a word for its variant and marks up the part of it already typed.
        /// A rich-text span rather than a second label, so the highlighted letters stay in
        /// the same text run and cannot drift out of line as the word grows.
        /// </summary>
        void ApplyLabel(FallingWord w)
        {
            if (w.Label == null || w.Word == null) return;
            // Alpha carries the dim: ApplyLabel runs on every keystroke, so setting the
            // colour flat here would undo the non-priority dim a keystroke later.
            var lc = TextColorFor(w.Variant);
            lc.a = w.IsPriority ? 1f : nonPriorityDim;
            w.Label.color = lc;

            int n = _matchHex == null ? 0 : _prefix.Length;
            // A collecting word fades out as one piece; a coloured span inside it would
            // keep its own alpha and hang there after the rest had gone.
            if (n <= 0 || w.Collecting || n > w.Word.Length
                || !w.Word.StartsWith(_prefix, StringComparison.Ordinal))
            {
                w.Label.text = w.Word;
                return;
            }

            w.Label.text = "<color=#" + _matchHex[(int)w.Variant] + ">"
                           + w.Word.Substring(0, n) + "</color>" + w.Word.Substring(n);
        }

        /// <summary>
        /// Tells the board what has been typed so far, so every word the buffer still
        /// matches shows which of its letters are already in.
        /// </summary>
        public void SetTypedPrefix(string prefix)
        {
            string p = prefix ?? "";
            if (string.Equals(p, _prefix, StringComparison.Ordinal)) return;
            _prefix = p;
            for (int i = 0; i < _active.Count; i++) ApplyLabel(_active[i]);
        }

        /// <summary>Round-robins the list, skipping anything already on screen so a typed
        /// buffer never matches two pills at once. A level's own list is reshuffled each
        /// time it comes back round to the start.</summary>
        string NextWord()
        {
            if (_pool.Count == 0) return null;
            for (int attempt = 0; attempt < _pool.Count; attempt++)
            {
                string candidate = _pool[_next];
                _next = (_next + 1) % _pool.Count;
                if (_next == 0 && _shuffled) Shuffle();
                if (IsActive(candidate)) continue;
                return Cased(candidate);
            }
            return null;
        }

        SpeedTier RollTier()
        {
            float r = UnityEngine.Random.value;
            if (r < _slowW) return SpeedTier.Slow;
            if (r < _slowW + _normalW) return SpeedTier.Normal;
            return SpeedTier.Fast;
        }

        float TierMultiplier(SpeedTier t)
        {
            if (t == SpeedTier.Slow) return Mathf.Max(0.05f, slowTierMul);
            if (t == SpeedTier.Fast) return Mathf.Max(0.05f, fastTierMul);
            return Mathf.Max(0.05f, normalTierMul);
        }

        /// <summary>
        /// Picks the word to clear and dims the rest. Run every frame, not just on spawn
        /// and release: words fall at different speeds now, so a fast one can overtake a
        /// slow one and move the priority without anything spawning or clearing.
        /// </summary>
        void ResolvePriority()
        {
            // No word singled out: all of them count as the one to clear, so none is
            // dimmed and clearing any of them is never out of turn.
            bool any = priorityPolicy == PriorityPolicy.AnyWord;

            FallingWord best = null;
            for (int i = 0; i < _active.Count; i++)
            {
                var w = _active[i];
                if (any || w.Collecting) continue;   // Collecting: cleared, on its way out
                if (best == null) { best = w; continue; }

                bool better;
                if (priorityPolicy == PriorityPolicy.NearestDangerLine)
                {
                    float wy = w.Rect.anchoredPosition.y;
                    float by = best.Rect.anchoredPosition.y;
                    // Ties broken on arrival order, so the choice is never arbitrary
                    // between two words that happen to be level.
                    better = wy < by || (wy == by && w.SpawnSeq < best.SpawnSeq);
                }
                else better = w.SpawnSeq < best.SpawnSeq;

                if (better) best = w;
            }

            Priority = best;
            for (int i = 0; i < _active.Count; i++)
            {
                var w = _active[i];
                bool on = any || w == best;
                if (w.IsPriority == on) continue;
                w.IsPriority = on;
                SetDim(w, !on);
            }
        }

        void SetDim(FallingWord w, bool dim)
        {
            float k = dim ? nonPriorityDim : 1f;
            if (w.Background != null)
            {
                var c = wordColor;
                w.Background.color = new Color(c.r * k, c.g * k, c.b * k, c.a);
            }
            if (w.Label != null)
            {
                var lc = w.Label.color;
                lc.a = dim ? nonPriorityDim : 1f;
                w.Label.color = lc;
            }
        }

        /// <summary>
        /// Dresses a banked lowercase word in this level's case. Rolled once, here, and
        /// never again: a word whose capitals moved while it fell would be unplayable.
        /// </summary>
        string Cased(string word)
        {
            if (_caseStyle == CaseStyle.Lower || word.Length == 0) return word;
            if (UnityEngine.Random.value >= _caseChance) return word;

            if (_caseStyle == CaseStyle.Capital)
                return char.ToUpperInvariant(word[0]) + word.Substring(1);

            var chars = word.ToCharArray();
            bool anyUpper = false, anyLower = false;
            for (int i = 0; i < chars.Length; i++)
            {
                if (UnityEngine.Random.value < 0.5f)
                {
                    chars[i] = char.ToUpperInvariant(chars[i]);
                    anyUpper = true;
                }
                else anyLower = true;
            }
            // A roll that came out all one case is not mixed, and the level would be
            // quietly easier than it claims. Force the one that is missing.
            if (!anyUpper)
            {
                int i = UnityEngine.Random.Range(0, chars.Length);
                chars[i] = char.ToUpperInvariant(chars[i]);
            }
            else if (!anyLower)
            {
                int i = UnityEngine.Random.Range(0, chars.Length);
                chars[i] = char.ToLowerInvariant(chars[i]);
            }
            return new string(chars);
        }

        bool IsActive(string word)
        {
            for (int i = 0; i < _active.Count; i++)
                if (string.Equals(_active[i].Word, word, StringComparison.OrdinalIgnoreCase)) return true;
            return false;
        }

        /// <summary>
        /// A coloured word is cleared: its parchment ripples away where it is, and its
        /// charge sets off for its power-up, which ripples as it lands.
        /// </summary>
        bool StartCollect(FallingWord w)
        {
            var target = TargetFor(w.Variant);
            if (target == null) return false;
            w.Collecting = true;
            w.CollectTime = 0f;
            ApplyLabel(w);          // drops the highlight before the fade starts

            if (_rippleShader != null)
            {
                // Its own, so two parchments rippling at once are at their own points.
                if (w.RippleMat == null) w.RippleMat = new Material(_rippleShader);
                var m = w.RippleMat;
                m.SetColor("_RippleColor", RippleColor(w.Variant));
                m.SetFloat("_Aspect", w.Rect.rect.width / Mathf.Max(1f, w.Rect.rect.height));
                m.SetFloat("_Fade", 1f);
                m.SetFloat("_Ripple", 0.0001f);
                w.Background.material = m;
            }

            // The power-up's own ripple and "+1" wait for the charge to fly there.
            var h = OrbArrived;
            if (h != null) h(w.Variant, w.Rect.TransformPoint(w.Rect.rect.center));
            else ChargeLanded(w.Variant);
            return true;
        }

        Color RippleColor(WordVariant v)
        {
            switch (v)
            {
                case WordVariant.Red: return redRippleColor;
                case WordVariant.Purple: return purpleRippleColor;
                case WordVariant.Green: return greenRippleColor;
                default: return blueRippleColor;
            }
        }

        /// <summary>The parchment rippling away: a small swell, the rings, a fade.</summary>
        void StepCollect(FallingWord w)
        {
            w.CollectTime += Time.deltaTime;
            float t = Mathf.Clamp01(w.CollectTime / Mathf.Max(0.05f, collectDuration));

            float s = 1f + 0.06f * Mathf.Sin(Mathf.Clamp01(t / 0.4f) * Mathf.PI);
            w.Rect.localScale = new Vector3(s, s, 1f);

            var lc = TextColorFor(w.Variant);
            lc.a = 1f - Mathf.Clamp01(t / 0.25f);
            w.Label.color = lc;

            if (w.Background.material == w.RippleMat && w.RippleMat != null)
            {
                w.RippleMat.SetFloat("_Ripple", Mathf.Min(t, 0.9999f));
            }
            else
            {
                // No shader: it fades, which is all it can do.
                var bc = wordColor;
                bc.a *= 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.4f, 1f, t));
                w.Background.color = bc;
            }

            if (t >= 1f) Release(w);
        }

        void FindKey(KeyRipple k, RectTransform key, Color color)
        {
            k.Color = color;
            k.Face = key != null ? key.GetComponent<Image>() : null;
            var icon = key != null ? key.Find("Icon") : null;
            k.Icon = icon != null ? icon.GetComponent<Image>() : null;
        }

        /// <summary>Starts a key rippling: its face and its icon, each through the shader.</summary>
        void RippleKey(KeyRipple k)
        {
            ShowPlus(k);
            if (_rippleShader == null) return;
            if (k.Age < keyRippleDuration) StopKeyRipple(k);    // restart, from as it was
            k.FaceWas = Own(k.Face);
            k.IconWas = Own(k.Icon);
            k.FaceMat = Prepare(k.FaceMat, k.Face, k.Color, 0.04f);
            k.IconMat = Prepare(k.IconMat, k.Icon, k.Color, 0.06f);
            if (k.Face != null) k.Face.material = k.FaceMat;
            if (k.Icon != null) k.Icon.material = k.IconMat;
            k.Age = 0f;
        }

        /// <summary>An Image's own material, or null when it is on the UI default.</summary>
        static Material Own(Image img)
        {
            if (img == null) return null;
            var m = img.material;
            return m == img.defaultMaterial ? null : m;
        }

        Material Prepare(Material m, Image img, Color color, float bend)
        {
            if (img == null) return m;
            if (m == null) m = new Material(_rippleShader);
            var r = img.rectTransform.rect;
            m.SetColor("_RippleColor", color);
            m.SetFloat("_Aspect", r.width / Mathf.Max(1f, r.height));
            m.SetFloat("_Amp", bend);
            m.SetFloat("_Fade", 0f);
            m.SetFloat("_Ripple", 0.0001f);
            return m;
        }

        void StepKeyRipples(float dt)
        {
            foreach (var k in AllRipples)
            {
                StepKeyRipple(k, dt);
                StepPlus(k, dt);
            }
        }

        /// <summary>
        /// Pops the key's "+1", or counts it up if the last one is still showing -- two
        /// quick charges read as "+2" rather than one "+1" stamped over another.
        /// </summary>
        void ShowPlus(KeyRipple k)
        {
            if (_keyFxLayer == null || k.Face == null) return;
            if (k.Plus == null)
            {
                var t = UiFactory.Label(_keyFxLayer, "Plus", "", plusSize, k.Color);
                t.fontStyle = FontStyles.Bold;
                t.textWrappingMode = TextWrappingModes.NoWrap;
                // The same dark rim as the combo's points, so it reads over the keys.
                t.outlineWidth = 0.3f;
                t.outlineColor = UiFactory.PackOutline;
                var rt = t.rectTransform;
                rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
                rt.pivot = new Vector2(0.5f, 0f);
                rt.sizeDelta = new Vector2(160f, plusSize * 1.4f);
                k.Plus = t;
            }
            k.PlusCount = k.PlusAge < plusDuration * 0.6f ? k.PlusCount + 1 : 1;
            k.Plus.text = "+" + k.PlusCount;
            k.Plus.fontSize = plusSize;
            k.PlusAge = 0f;
            k.Plus.gameObject.SetActive(true);
            StepPlus(k, 0f);
        }

        /// <summary>Jumps out big, settles, drifts up off the top of the key and fades.</summary>
        void StepPlus(KeyRipple k, float dt)
        {
            if (k.Plus == null || !k.Plus.gameObject.activeSelf) return;
            k.PlusAge += dt;
            float t = k.PlusAge / Mathf.Max(0.05f, plusDuration);
            if (t >= 1f) { k.Plus.gameObject.SetActive(false); return; }

            var key = k.Face.rectTransform;
            float rise = plusRise * (1f - (1f - t) * (1f - t) * (1f - t));
            var rt = k.Plus.rectTransform;
            if (PlusBeside)
            {
                // Out of the pill's left end, drifting further left.
                Vector3 left = key.TransformPoint(new Vector3(key.rect.xMin, key.rect.center.y, 0f));
                rt.pivot = new Vector2(1f, 0.5f);
                k.Plus.alignment = TextAlignmentOptions.Right;
                rt.position = left + Vector3.left * ((10f + rise * 0.6f) * _area.lossyScale.x);
            }
            else
            {
                Vector3 top = key.TransformPoint(new Vector3(key.rect.center.x, key.rect.yMax, 0f));
                rt.pivot = new Vector2(0.5f, 0f);
                rt.position = top + Vector3.up * ((4f + rise) * _area.lossyScale.y);
            }
            float s = t < 0.12f ? Mathf.Lerp(0.4f, 1.3f, t / 0.12f)
                                : Mathf.Lerp(1.3f, 1f, Mathf.Clamp01((t - 0.12f) / 0.18f));
            rt.localScale = new Vector3(s, s, 1f);
            var c = k.Color;
            c.a = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.55f, 1f, t));
            k.Plus.color = c;
        }

        void StepKeyRipple(KeyRipple k, float dt)
        {
            float dur = Mathf.Max(0.05f, keyRippleDuration);
            if (k.Age >= dur) return;
            k.Age += dt;
            float t = Mathf.Clamp01(k.Age / dur);
            if (t >= 1f) { StopKeyRipple(k); return; }

            if (k.FaceMat != null) k.FaceMat.SetFloat("_Ripple", t);
            if (k.IconMat != null) k.IconMat.SetFloat("_Ripple", t);
            // The icon swells as the charge lands, then settles.
            if (k.Icon != null)
            {
                float s = 1f + keyPunch * Mathf.Sin(Mathf.Clamp01(t / 0.35f) * Mathf.PI);
                k.Icon.rectTransform.localScale = new Vector3(s, s, 1f);
            }
        }

        void StopKeyRipple(KeyRipple k)
        {
            k.Age = 99f;
            if (k.Face != null) k.Face.material = k.FaceWas;
            if (k.Icon != null)
            {
                k.Icon.material = k.IconWas;
                k.Icon.rectTransform.localScale = Vector3.one;
            }
        }

        void ClearKeyRipples()
        {
            foreach (var k in AllRipples)
            {
                if (k.Age < 99f) StopKeyRipple(k);
                k.PlusAge = 99f;
                k.PlusCount = 0;
                if (k.Plus != null) k.Plus.gameObject.SetActive(false);
            }
        }

        Sprite SpriteFor(WordVariant v)
        {
            if (v == WordVariant.Blue && blueWordSprite != null) return blueWordSprite;
            if (v == WordVariant.Red && redWordSprite != null) return redWordSprite;
            if (v == WordVariant.Purple && purpleWordSprite != null) return purpleWordSprite;
            if (v == WordVariant.Green && greenWordSprite != null) return greenWordSprite;
            return wordSprite;
        }

        /// <summary>
        /// Clears the lowest matching word, if any. Reports which parchment it was so the
        /// caller can bank the matching charge.
        /// </summary>
        public bool TryClear(string buffer, out ClearInfo info)
        {
            info = new ClearInfo();
            if (string.IsNullOrEmpty(buffer)) return false;

            FallingWord best = null;
            float bestY = float.MaxValue;
            for (int i = 0; i < _active.Count; i++)
            {
                var w = _active[i];
                if (w.Collecting) continue;                // already cleared and flying off
                if (!string.Equals(w.Word, buffer, StringComparison.Ordinal)) continue;
                float y = w.Rect.anchoredPosition.y;   // more negative = lower on screen
                if (y < bestY) { bestY = y; best = w; }
            }

            if (best == null) return false;
            info.Variant = best.Variant;
            info.WasPriority = best.IsPriority;
            info.Height01 = HeightOf(best);
            info.WorldPos = best.Rect.TransformPoint(best.Rect.rect.center);

            // A coloured word does not vanish — it glows, becomes an orb and flies to its
            // key, banking the charge when it lands. If there is no key to fly to, fall
            // back to clearing it outright rather than stranding it mid-animation.
            if (info.Variant == WordVariant.Normal || !StartCollect(best)) Release(best);
            return true;
        }

        /// <summary>
        /// Where a word sits between the floor and the top of the play area, 0 to 1.
        /// Measured in world space off the same floor the miss test uses, so "just above
        /// the keyboard" means the same thing to the score as it does to the meter.
        /// </summary>
        float HeightOf(FallingWord w)
        {
            float floorY = FloorWorldY();
            float topY = _area.TransformPoint(new Vector3(0f, _area.rect.yMax, 0f)).y;
            float span = topY - floorY;
            if (span <= 1f) return 0f;
            return Mathf.Clamp01((w.Rect.position.y - floorY) / span);
        }

        public bool AnyActiveWordStartsWith(string prefix)
        {
            if (string.IsNullOrEmpty(prefix)) return true;
            for (int i = 0; i < _active.Count; i++)
            {
                if (_active[i].Collecting) continue;
                if (_active[i].Word.StartsWith(prefix, StringComparison.Ordinal)) return true;
            }
            return false;
        }

        /// <summary>
        /// Sets every falling word alight. Returns how many were ignited, so the caller can
        /// score them. Words already burning are skipped.
        /// </summary>
        /// <summary>
        /// The Slash power-up. Every falling word is cut in two and the halves fall away.
        /// Returns how many were caught. A word already flying to a power-up key is left
        /// alone — it has been earned and is on its way to being banked.
        /// </summary>
        public int SlashAll(List<SlashCut> cuts)
        {
            int n = 0;
            // Backwards: Release takes the word out of _active as we go.
            for (int i = _active.Count - 1; i >= 0; i--)
            {
                var w = _active[i];
                if (w.Collecting) continue;
                if (_freeShards.Count < 2) break;     // out of halves; leave the rest falling

                // Its own angle, from the word's position rather than a counter, so the
                // same word cut twice looks the same and no two on screen match.
                float h = UiFactory.Hash01(Mathf.RoundToInt(w.Rect.anchoredPosition.x
                                                            + w.Rect.anchoredPosition.y), 29);
                float angle = (h - 0.5f) * 2f * cutAngleSpread;

                if (cuts != null)
                {
                    cuts.Add(new SlashCut
                    {
                        World = w.Rect.position,
                        Angle = angle,
                        // Long enough to run clear past the parchment at either end, so the
                        // stroke never looks like it stopped inside the thing it cut.
                        Length = w.Rect.sizeDelta.x * 1.9f + 160f,
                        Height01 = HeightOf(w)
                    });
                }

                CutInTwo(w, angle);
                Release(w);
                n++;
            }
            return n;
        }

        void CutInTwo(FallingWord w, float angleDegrees)
        {
            Vector2 at = w.Rect.anchoredPosition;
            Vector2 size = w.Rect.sizeDelta;

            float a = angleDegrees * Mathf.Deg2Rad;
            // Along the cut, and across it.
            Vector2 dir = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
            Vector2 nrm = new Vector2(-dir.y, dir.x);

            // The mask has to cover everything on its side of the line whatever the angle,
            // so it is squared off at the word's diagonal.
            float reach = new Vector2(size.x, size.y).magnitude;

            for (int k = 0; k < 2; k++)
            {
                float side = k == 0 ? 1f : -1f;
                var s = _freeShards.Pop();

                s.Rt.sizeDelta = size;
                s.Rt.anchoredPosition = at;
                s.Rt.localRotation = Quaternion.identity;

                // Half-plane: a big square pushed off the line by half its own size, so
                // one edge lies exactly along the cut.
                Vector2 off = nrm * (side * reach * 0.5f);
                s.Mask.sizeDelta = new Vector2(reach, reach);
                s.Mask.localRotation = Quaternion.Euler(0f, 0f, angleDegrees);
                s.Mask.anchoredPosition = off;

                // Undo the mask's rotation and offset, so the word sits where it was and
                // still reads upright under an angled cut.
                s.Inner.sizeDelta = size;
                s.Inner.localRotation = Quaternion.Euler(0f, 0f, -angleDegrees);
                s.Inner.anchoredPosition = Quaternion.Euler(0f, 0f, -angleDegrees) * (-off);

                // Carry the word's own look over, so a blue or red parchment stays itself.
                s.Img.sprite = w.Background.sprite != null ? w.Background.sprite : wordSprite;
                s.Img.color = w.Background.color;
                s.Img.enabled = true;
                s.Label.text = w.Label.text;
                s.Label.color = w.Label.color;

                // Apart across the cut, and in opposite directions along it — both now
                // relative to the cut rather than to the screen.
                s.Drift = nrm * side * shardSeparation + dir * side * shardSlide;
                s.Spin = side * shardSpin * Mathf.Lerp(0.6f, 1.4f, UiFactory.Hash01(k, 31));
                s.From = at;
                s.Time = 0f;
                s.Group.alpha = 1f;
                s.Rt.gameObject.SetActive(true);
                s.Active = true;
                _liveShards.Add(s);
            }
        }

        void StepShards(float dt)
        {
            for (int i = _liveShards.Count - 1; i >= 0; i--)
            {
                var s = _liveShards[i];
                s.Time += dt;
                float t = s.Time / Mathf.Max(0.01f, shardFade);
                if (t >= 1f)
                {
                    s.Active = false;
                    s.Rt.gameObject.SetActive(false);
                    _liveShards.RemoveAt(i);
                    _freeShards.Push(s);
                    continue;
                }

                // Flies out fast and slows, the way a cut piece leaves the blade.
                float e = 1f - (1f - t) * (1f - t);
                s.Rt.anchoredPosition = s.From + s.Drift * e
                                        - new Vector2(0f, shardDrop * t * t);
                // The tumble is on the pivot, so the mask turns with the piece and the cut
                // edge stays where the blade put it.
                s.Rt.localRotation = Quaternion.Euler(0f, 0f, s.Spin * s.Time);
                // Holds, then goes quickly, so the cut is legible before it disappears.
                s.Group.alpha = 1f - t * t;
            }
        }

        void ClearShards()
        {
            for (int i = _liveShards.Count - 1; i >= 0; i--)
            {
                var s = _liveShards[i];
                s.Active = false;
                s.Rt.gameObject.SetActive(false);
                _freeShards.Push(s);
            }
            _liveShards.Clear();
        }

        /// <summary>
        /// Holds every falling word in place for a spell. Returns false if a freeze is
        /// already running, so the caller does not spend a charge on a no-op.
        /// </summary>
        public bool FreezeAll()
        {
            if (_freezeTimer > 0f) return false;
            _freezeTimer = freezeDuration;
            return true;
        }

        void ClearSlow()
        {
            for (int i = 0; i < _active.Count; i++)
            {
                var sl = _active[i].Slow;
                if (sl != null) { sl.enabled = false; sl.sprite = null; }
            }
        }

        void OnDestroy()
        {
            // Created with new Material, one per pill, so nothing else will collect them.
            for (int i = 0; i < _active.Count; i++)
            {
                if (_active[i].Frost != null) Destroy(_active[i].Frost);
                if (_active[i].RippleMat != null) Destroy(_active[i].RippleMat);
            }
            foreach (var w in _free)
            {
                if (w.Frost != null) Destroy(w.Frost);
                if (w.RippleMat != null) Destroy(w.RippleMat);
            }
            foreach (var k in AllRipples)
            {
                if (k.FaceMat != null) Destroy(k.FaceMat);
                if (k.IconMat != null) Destroy(k.IconMat);
            }
        }

        void ClearFrost()
        {
            for (int i = 0; i < _active.Count; i++)
            {
                var w = _active[i];
                if (w.Frost != null) w.Frost.SetFloat("_Freeze", 0f);
                if (w.Background != null) w.Background.enabled = true;
            }
        }

        void Release(FallingWord w)
        {
            // This pill goes back in the pool and will be reused, so anything an effect
            // left set would leak into the next word.
            w.Collecting = false;
            w.CollectTime = 0f;
            w.Rect.localScale = Vector3.one;
            w.Background.enabled = true;
            w.Background.color = wordColor;
            w.Background.sprite = wordSprite;
            w.Variant = WordVariant.Normal;
            w.IsPriority = false;
            w.SpawnSeq = 0;
            w.FallSeconds = fallDurationSeconds;
            w.Label.color = wordTextColor;
            if (w.Label != null && w.Word != null) w.Label.text = w.Word;
            if (w.Frost != null)
            {
                w.Frost.SetFloat("_Freeze", 0f);
            }
            if (w.Slow != null) { w.Slow.enabled = false; w.Slow.sprite = null; }
            if (w.Border != null) w.Border.color = UiFactory.PackOutline;
            if (w.Background.material != w.Frost && w.Background.material == w.RippleMat)
                w.Background.material = w.Frost;

            w.gameObject.SetActive(false);
            _active.Remove(w);
            _free.Push(w);
        }

#if UNITY_EDITOR
        void OnValidate()
        {
            if (banks == null) return;
            var all = new List<string>();
            for (int b = 0; b < banks.Length; b++)
                if (banks[b] != null && banks[b].words != null)
                    all.AddRange(banks[b].words);
            var words = all.ToArray();

            // Across every bank, not just within one: a level that draws two tiers at once
            // would otherwise pair a short word with a long one that starts the same way.
            for (int i = 0; i < words.Length; i++)
            {
                if (string.IsNullOrEmpty(words[i])) continue;
                for (int j = 0; j < words.Length; j++)
                {
                    if (i == j || string.IsNullOrEmpty(words[j])) continue;
                    if (words[j].StartsWith(words[i], StringComparison.OrdinalIgnoreCase))
                    {
                        Debug.LogWarning("[PawType] Word list: \"" + words[i] + "\" is a prefix of \"" +
                                         words[j] + "\". Typing the short one clears it and leaves the " +
                                         "long one untypable.", this);
                    }
                }
            }
        }
#endif
    }
}
