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
    /// other two make one word the one to clear and charge a life for clearing any
    /// other; they are kept from the spec but are not in use.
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
        /// Raised when a collected orb reaches its key. The charge is banked here rather
        /// than on the keystroke, so the number ticks up as the orb lands.
        /// </summary>
        public event Action<WordVariant> OrbArrived;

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
                 "dim the rest, and charge a life for clearing out of turn.")]
        [SerializeField] PriorityPolicy priorityPolicy = PriorityPolicy.AnyWord;
        [Tooltip("How much a word that is NOT the priority one is dimmed. Unused under " +
                 "Any Word, where nothing is dimmed.")]
        [SerializeField, Range(0.2f, 1f)] float nonPriorityDim = 0.55f;

        [Header("Danger line")]
        [Tooltip("Draws the line a word must not cross. It is placed from the same " +
                 "measurement the miss test uses, so the two cannot drift apart.")]
        [SerializeField] bool showDangerLine = true;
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
        [Tooltip("Chance a spawning word is blue, then red. The rest are normal.")]
        [SerializeField, Range(0f, 0.5f)] float blueWordChance = 0.18f;
        [SerializeField, Range(0f, 0.5f)] float redWordChance = 0.18f;
        [Tooltip("Text on a plain parchment.")]
        [SerializeField] Color wordTextColor = new Color(0.36f, 0.22f, 0.12f, 1f);
        [Tooltip("Text on a blue parchment — the ones that bank a freeze.")]
        [SerializeField] Color blueTextColor = new Color(0.11f, 0.29f, 0.56f, 1f);
        [Tooltip("Text on a red parchment — the ones that bank a flame.")]
        [SerializeField] Color redTextColor = new Color(0.60f, 0.15f, 0.08f, 1f);
        [Tooltip("Letters already typed, on a plain parchment. Each of these three is the " +
                 "parchment's own hue at full strength, so the typed part lights up " +
                 "without leaving the paper's palette.")]
        [SerializeField] Color matchTextColor = new Color(0.79f, 0.53f, 0.05f, 1f);
        [Tooltip("Letters already typed, on a blue parchment.")]
        [SerializeField] Color matchBlueTextColor = new Color(0.02f, 0.43f, 0.82f, 1f);
        [Tooltip("Letters already typed, on a red parchment.")]
        [SerializeField] Color matchRedTextColor = new Color(0.82f, 0.27f, 0.02f, 1f);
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
        [Tooltip("Seconds the spirit flame takes to fly from the word to its power-up " +
                 "key. The charge lands as it does.")]
        [SerializeField] float collectDuration = 0.55f;
        [Tooltip("Seconds the parchment takes to evolve into the flame before it sets " +
                 "off: it glows into a white silhouette, the silhouette changes shape " +
                 "from the parchment into the flame, and a flash reveals the flame.")]
        [SerializeField] float transformTime = 0.9f;
        [Tooltip("The flame's width and length, in reference units.")]
        [SerializeField] Vector2 flameSize = new Vector2(84f, 168f);
        [Tooltip("How far the flame's path curves out sideways on its way to the key, in " +
                 "reference units. Its head stays aimed at the key all the way, like a " +
                 "homing missile's.")]
        [SerializeField] float flameArc = 80f;
        [Tooltip("How far the tail whips from side to side in flight, in flame lengths, " +
                 "at its slowest and at full speed.")]
        [SerializeField] Vector2 flameTailWave = new Vector2(0.06f, 0.12f);
        [Tooltip("Droplets thrown off the tail a second in flight, roughly.")]
        [SerializeField] float flameDropRate = 2.4f;
        [Tooltip("How brightly the key's icon glows as the flame comes in. The flame " +
                 "landing, which banks the charge, flares it fully.")]
        [SerializeField, Range(0f, 1f)] float keyGlow = 0.55f;
        [Tooltip("Colour of the flame and the glow, from a blue word and from a red one.")]
        [SerializeField] Color blueOrbColor = new Color(0.30f, 0.80f, 1f, 1f);
        [SerializeField] Color redOrbColor = new Color(1f, 0.55f, 0.20f, 1f);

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

        /// <summary>Slows every falling word. False if a slow is already running.</summary>
        public bool SlowAll()
        {
            if (_slowTimer > 0f) return false;
            _slowTimer = slowDuration;
            return true;
        }
        RectTransform _fireTarget, _iceTarget;

        const string FlameShaderName = "PawType/SpiritFlame";
        const string GlowShaderName = "PawType/IconGlow";

        /// <summary>One coloured word's flame, from the moment it clears to the charge.</summary>
        class Wisp
        {
            public Image Img;
            public Material Mat;
            public Image Flash;         // the burst as the flame is revealed
            public RectTransform Target;
            public Vector3 From;        // the flame's base when it sets off
            public Vector3 Word;        // the parchment's centre
            public Vector2 WordSize;
            public Vector2 MorphQuad;   // big enough for the parchment and the flame both
            public float Aim;           // its turn, in degrees, facing the key from the word
            public Vector4 Slice;       // the parchment's ends: left, right in u; in canvas units
            public float Age;
            public WordVariant Variant;
            public bool Live;
        }

        readonly List<Wisp> _wisps = new List<Wisp>();
        RectTransform _flameLayer;
        Shader _flameShader;
        Material _glowMat;
        bool _glowMissing;
        /// <summary>How far a glow reaches past what it lights, as a share of its size.</summary>
        const float GlowPad = 0.35f;

        /// <summary>The IconGlow material, shared by the keys and the parchments.</summary>
        Material GlowMaterial()
        {
            if (_glowMat != null || _glowMissing) return _glowMat;
            var shader = Shader.Find(GlowShaderName);
            if (shader == null)
            {
                _glowMissing = true;
                Debug.LogWarning("[PawType] " + GlowShaderName + " not found; power-up keys " +
                                 "and parchments will not glow.");
                return null;
            }
            _glowMat = new Material(shader);
            _glowMat.SetFloat("_Pad", GlowPad);
            return _glowMat;
        }

        /// <summary>The light on a power-up key's icon while a stream pours into it.</summary>
        class KeyGlow
        {
            public Image Img;
            public float Flash = 99f;
            public float Level;
        }

        readonly KeyGlow _fireGlow = new KeyGlow(), _iceGlow = new KeyGlow();

        /// <summary>Where collected orbs fly to. Set by TypingGame once the keyboard exists.</summary>
        public void SetCollectTargets(RectTransform fire, RectTransform ice)
        {
            _fireTarget = fire;
            _iceTarget = ice;
            _fireGlow.Img = BuildGlow(fire, redOrbColor);
            _iceGlow.Img = BuildGlow(ice, blueOrbColor);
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

        readonly List<string> _pool = new List<string>();   // the tiers this level draws from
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
            _matchHex = new string[3];
            _matchHex[(int)WordVariant.Normal] = ColorUtility.ToHtmlStringRGB(matchTextColor);
            _matchHex[(int)WordVariant.Blue] = ColorUtility.ToHtmlStringRGB(matchBlueTextColor);
            _matchHex[(int)WordVariant.Red] = ColorUtility.ToHtmlStringRGB(matchRedTextColor);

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

            if (showDangerLine)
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

            BuildFlameLayer();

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

        void RebuildPool(int minTier, int maxTier)
        {
            _pool.Clear();
            _next = 0;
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
                    if (!string.IsNullOrEmpty(word)) _pool.Add(word.ToLowerInvariant());
                }
            }
        }

        /// <summary>Called by TypingGame when a run starts or restarts.</summary>
        public void ResetAll()
        {
            for (int i = _active.Count - 1; i >= 0; i--) Release(_active[i]);
            _active.Clear();
            ClearShards();
            ClearFlames();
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
            // Also ahead of it: a flame is carrying a charge, and clearing the level's
            // last word with a coloured one should still bank it.
            StepFlames(Time.deltaTime);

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
            if (roll < blueWordChance) w.Variant = WordVariant.Blue;
            else if (roll < blueWordChance + redWordChance) w.Variant = WordVariant.Red;
            else w.Variant = WordVariant.Normal;
            // All three share the same dimensions and 9-slice border, so swapping the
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
        /// buffer never matches two pills at once.</summary>
        string NextWord()
        {
            if (_pool.Count == 0) return null;
            for (int attempt = 0; attempt < _pool.Count; attempt++)
            {
                string candidate = _pool[_next];
                _next = (_next + 1) % _pool.Count;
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

        bool StartCollect(FallingWord w)
        {
            var target = w.Variant == WordVariant.Red ? _fireTarget : _iceTarget;
            if (target == null || _flameLayer == null) return false;
            w.Collecting = true;
            w.CollectTime = 0f;
            ApplyLabel(w);          // drops the highlight before the fade starts
            w.CollectFrom = w.Rect.position;
            w.CollectTo = Centre(target);
            w.CollectSize = w.Rect.sizeDelta;
            LightParchment(w, w.Variant == WordVariant.Red ? redOrbColor : blueOrbColor);
            Launch(w, target);
            return true;
        }

        // ---- The evolution ---------------------------------------------------------
        // One clock, k from 0 to 1 over transformTime, read by both the parchment and
        // the flame:
        //   0.00 - 0.25  the parchment glows up into a flat white silhouette of itself
        //   0.25 - 0.75  that silhouette changes shape, one way, into the flame's: drawn
        //                by the flame's shader in its morph mode, which picks up exactly
        //                where the parchment Image leaves off
        //   0.72 - 0.95  a flash over the last of the change
        //   0.80 - 1.00  the flame's own colours come through

        const float EvolveGlowEnd = 0.25f, EvolveMorphEnd = 0.75f;
        /// <summary>The parchment's swell as it glows; the morph starts from this size.</summary>
        const float EvolveSwell = 1.04f;

        Color SilhouetteColor(WordVariant v)
        {
            var flame = v == WordVariant.Red ? redOrbColor : blueOrbColor;
            return Color.Lerp(Color.white, flame, 0.2f);
        }

        /// <summary>
        /// The parchment's part: it glows up into a white silhouette of itself, then is
        /// gone, handed over to the flame's shader, which draws that same silhouette and
        /// carries on changing its shape.
        /// </summary>
        void StepCollect(FallingWord w)
        {
            w.CollectTime += Time.deltaTime;
            float k = Mathf.Clamp01(w.CollectTime / Mathf.Max(0.05f, transformTime));
            if (k >= EvolveGlowEnd) { Release(w); return; }

            var sil = SilhouetteColor(w.Variant);
            float glow = Mathf.SmoothStep(0f, 1f, k / EvolveGlowEnd);
            if (w.Frost != null)
            {
                w.Frost.SetColor("_SilColor", sil);
                w.Frost.SetFloat("_Silhouette", glow);
            }
            else
            {
                // Without the shader all it can do is tint; it cannot go brighter.
                w.Background.color = Color.Lerp(wordColor, sil, glow);
            }

            var lc = TextColorFor(w.Variant);
            lc.a = 1f - Mathf.Clamp01(k / 0.2f);
            w.Label.color = lc;

            float swell = Mathf.Lerp(1f, EvolveSwell, glow);
            w.Rect.localScale = new Vector3(swell, swell, 1f);

            if (w.Glow != null)
            {
                var grt = w.Glow.rectTransform;
                grt.anchoredPosition = w.Rect.anchoredPosition;
                grt.localScale = w.Rect.localScale;
                var gc = SilhouetteColor(w.Variant);
                gc.a = glow * 0.9f;
                w.Glow.color = gc;
            }
        }

        /// <summary>
        /// A halo of the parchment's own outline, in the play area just behind it -- the
        /// parchment is its pill's own root Image, so nothing inside the pill can draw
        /// behind it. Kept on the word and reused.
        /// </summary>
        void LightParchment(FallingWord w, Color flame)
        {
            var mat = GlowMaterial();
            if (mat == null) return;
            if (w.Glow == null)
            {
                var img = UiFactory.Panel(_area, w.name + "Glow", Color.clear, w.Background.sprite);
                img.raycastTarget = false;
                img.material = mat;
                w.Glow = img;
            }
            var g = w.Glow;
            g.sprite = w.Background.sprite;
            g.type = Image.Type.Simple;
            g.preserveAspect = false;
            var rt = g.rectTransform;
            rt.anchorMin = w.Rect.anchorMin;
            rt.anchorMax = w.Rect.anchorMax;
            rt.pivot = w.Rect.pivot;
            rt.sizeDelta = w.Rect.sizeDelta * (1f + 2f * GlowPad);
            rt.anchoredPosition = w.Rect.anchoredPosition;
            rt.localScale = Vector3.one;
            rt.SetSiblingIndex(w.Rect.GetSiblingIndex());
            var c = flame;
            c.a = 0f;
            g.color = c;
            g.enabled = true;
        }

        /// <summary>
        /// Above the keyboard, so the flame is seen going into its key rather than
        /// disappearing under the keyboard's panel on the way.
        /// </summary>
        void BuildFlameLayer()
        {
            var parent = keyboardPanel != null ? keyboardPanel.parent as RectTransform
                                               : _area.parent as RectTransform;
            if (parent == null) return;
            _flameLayer = UiFactory.Rect(parent, "FlameLayer");
            if (keyboardPanel != null && keyboardPanel.parent == parent)
                _flameLayer.SetSiblingIndex(keyboardPanel.GetSiblingIndex() + 1);
            else
                _flameLayer.SetAsLastSibling();

            _flameShader = Shader.Find(FlameShaderName);
            if (_flameShader == null)
                Debug.LogWarning("[PawType] " + FlameShaderName + " not found; coloured " +
                                 "words will fly to their key as a plain shape.");
        }

        /// <summary>
        /// The glow on a key's icon: a copy of the icon through the IconGlow shader, just
        /// behind the icon so its blurred, coloured silhouette spreads out round it. Made
        /// bigger than the icon so the halo has room.
        /// </summary>
        Image BuildGlow(RectTransform key, Color color)
        {
            if (key == null) return null;
            var icon = key.Find("Icon") as RectTransform;
            var iconImg = icon != null ? icon.GetComponent<Image>() : null;
            if (iconImg == null || iconImg.sprite == null) return null;

            if (GlowMaterial() == null) return null;
            const float pad = GlowPad;
            // A sibling of the icon, just before it: over the key's face, under the icon.
            // Anchored past the icon's own anchors rather than offset by its measured
            // size, which may not be laid out yet; this way it always tracks the icon.
            var rt = UiFactory.Rect(key, "Glow");
            Vector2 lo = icon.anchorMin, hi = icon.anchorMax, span = hi - lo;
            rt.anchorMin = lo - span * pad;
            rt.anchorMax = hi + span * pad;
            rt.offsetMin = icon.offsetMin;
            rt.offsetMax = icon.offsetMax;
            rt.SetSiblingIndex(icon.GetSiblingIndex());
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = iconImg.sprite;
            img.type = Image.Type.Simple;
            img.preserveAspect = iconImg.preserveAspect;
            img.raycastTarget = false;
            img.material = GlowMaterial();
            var c = color;
            c.a = 0f;
            img.color = c;
            img.enabled = false;
            return img;
        }

        /// <summary>
        /// A key's centre in world space. The keyboard places its keys by their top-left
        /// corner, so the transform's own position is that corner, not the key.
        /// </summary>
        static Vector3 Centre(RectTransform rt)
        {
            return rt.TransformPoint(rt.rect.center);
        }

        void Launch(FallingWord w, RectTransform target)
        {
            Wisp f = null;
            for (int i = 0; i < _wisps.Count; i++)
                if (!_wisps[i].Live) { f = _wisps[i]; break; }
            if (f == null)
            {
                var img = UiFactory.Panel(_flameLayer, "Flame" + _wisps.Count, Color.white,
                                          UiFactory.SolidRect());
                img.type = Image.Type.Simple;
                img.raycastTarget = false;
                var rt = img.rectTransform;
                rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
                // Pivoted at the round of its base: it flies base-first, and it is the
                // base that has to arrive in the key.
                rt.pivot = new Vector2(0.5f, 0.2f);
                f = new Wisp { Img = img };
                if (_flameShader != null)
                {
                    // One each, so every flame flickers on its own seed.
                    f.Mat = new Material(_flameShader);
                    f.Mat.SetTexture("_NoiseTex", UiFactory.Noise());
                    img.material = f.Mat;
                }
                // After the flame, so it bursts over it at the moment of change.
                var flash = UiFactory.Panel(_flameLayer, "Flash" + _wisps.Count, Color.clear,
                                            UiFactory.Orb());
                flash.type = Image.Type.Simple;
                flash.raycastTarget = false;
                flash.rectTransform.anchorMin = flash.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
                flash.rectTransform.pivot = new Vector2(0.5f, 0.5f);
                flash.enabled = false;
                f.Flash = flash;
                _wisps.Add(f);
            }

            f.Target = target;
            f.Word = w.Rect.TransformPoint(w.Rect.rect.center);
            f.WordSize = w.CollectSize;
            // Room for the parchment at its swell and the flame at full size, plus the
            // silhouette's glow round both.
            f.MorphQuad = new Vector2(
                Mathf.Max(w.CollectSize.x * EvolveSwell, flameSize.x) + 60f,
                Mathf.Max(w.CollectSize.y * 1.2f, flameSize.y) + 50f);
            f.Slice = SliceOf(w.Background);
            f.Aim = AimAt(f.Word, target);
            f.From = BaseAt(f, 1f, flameSize.y);
            f.Age = 0f;
            f.Variant = w.Variant;
            f.Live = true;
            f.Img.color = w.Variant == WordVariant.Red ? redOrbColor : blueOrbColor;
            f.Img.rectTransform.sizeDelta = flameSize;
            if (f.Mat != null)
            {
                f.Mat.SetFloat("_Aspect", flameSize.x / Mathf.Max(1f, flameSize.y));
                f.Mat.SetFloat("_Seed", UnityEngine.Random.value * 10f);
                f.Mat.SetColor("_SilColor", SilhouetteColor(w.Variant));
                f.Mat.SetFloat("_Silhouette", 1f);
                f.Mat.SetFloat("_Morph", 0f);
                f.Mat.SetFloat("_TailWave", 0f);
                f.Mat.SetFloat("_DropRate", 0.9f);
                if (w.Background.sprite != null)
                    f.Mat.SetTexture("_ScrollTex", w.Background.sprite.texture);
            }
            f.Img.rectTransform.localScale = Vector3.zero;
            f.Img.enabled = true;
            PlaceIgnite(f, 0f);
        }

        /// <summary>
        /// The flame's turn, in degrees, that puts its head -- the round of it -- facing
        /// the key from <paramref name="from"/>, its tail (+y) pointing straight away.
        /// </summary>
        static float AimAt(Vector3 from, RectTransform target)
        {
            Vector3 aim = Centre(target) - from;
            return Mathf.Atan2(aim.y, aim.x) * Mathf.Rad2Deg + 90f;
        }

        /// <summary>
        /// Where the flame's base stands for a flame <paramref name="length"/> long,
        /// <paramref name="k"/> of the way through the evolution: placed so the flame,
        /// already turned to face its key, is centred where the parchment was, then
        /// lifting a little off it at the end.
        /// </summary>
        Vector3 BaseAt(Wisp f, float k, float length)
        {
            Vector3 tail = Quaternion.Euler(0f, 0f, f.Aim) * Vector3.up;
            float lift = 14f * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.85f, 1f, k));
            float scale = _area.lossyScale.y;
            return f.Word - tail * (0.3f * length * scale) + Vector3.up * (lift * scale);
        }

        /// <summary>
        /// The flame's part of the evolution. Nothing while the parchment glows; then one
        /// white silhouette in the morph quad, its shape running from the parchment's to
        /// the flame's; then the flame proper, still white, its colours coming through
        /// under the flash with a little pop.
        /// </summary>
        void PlaceIgnite(Wisp f, float k)
        {
            var rt = f.Img.rectTransform;
            var c = f.Img.color;

            if (k < EvolveGlowEnd)
            {
                c.a = 0f;
                f.Img.color = c;
            }
            else if (k < EvolveMorphEnd)
            {
                // Without the shader there is no morph to draw; the flash covers the gap.
                c.a = f.Mat != null ? 1f : 0f;
                f.Img.color = c;
                if (f.Mat != null) PlaceMorph(f, k);
            }
            else
            {
                float reveal = Mathf.InverseLerp(EvolveMorphEnd, 0.95f, k);
                float size = 1f + 0.15f * Mathf.Sin(reveal * Mathf.PI);
                rt.pivot = new Vector2(0.5f, 0.2f);
                rt.sizeDelta = flameSize;
                rt.position = BaseAt(f, k, flameSize.y * size);
                rt.localScale = new Vector3(size, size, 1f);
                rt.rotation = Quaternion.Euler(0f, 0f, f.Aim);
                c.a = 1f;
                f.Img.color = c;
                if (f.Mat != null)
                {
                    f.Mat.SetFloat("_Morph", 1f);
                    f.Mat.SetFloat("_TailWave", 0f);
                    f.Mat.SetFloat("_DropRate", 0.9f);
                    f.Mat.SetVector("_FlameUV", new Vector4(1f, 1f, 0f, 0f));
                    f.Mat.SetFloat("_Silhouette",
                                   1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.8f, 1f, k)));
                }
            }

            // The flash: swells in over the last of the change and bursts out after it.
            if (f.Flash != null)
            {
                float into = Mathf.InverseLerp(0.68f, 0.78f, k);
                float outOf = Mathf.InverseLerp(0.78f, 0.95f, k);
                float a = k < 0.78f ? into * into : (1f - outOf) * (1f - outOf);
                bool on = a > 0.003f;
                if (f.Flash.enabled != on) f.Flash.enabled = on;
                if (on)
                {
                    float d = flameSize.y * (0.8f + 1.8f * Mathf.InverseLerp(0.68f, 0.95f, k));
                    var frt = f.Flash.rectTransform;
                    frt.position = f.Word;
                    frt.sizeDelta = new Vector2(d, d);
                    var fc = SilhouetteColor(f.Variant);
                    fc.a = a * 0.95f;
                    f.Flash.color = fc;
                }
            }
        }

        /// <summary>
        /// The silhouette mid-change. The quad sits on the parchment's centre and holds
        /// both shapes: the parchment, which starts exactly where the Image left off and
        /// draws in towards the flame's width, and the flame, which grows into its full
        /// size; the shader blends one into the other by <c>_Morph</c>.
        /// </summary>
        void PlaceMorph(Wisp f, float k)
        {
            float m = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.3f, EvolveMorphEnd, k));
            float draw = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(EvolveGlowEnd, 0.7f, k));

            Vector2 q = f.MorphQuad;
            var scroll = new Vector2(
                Mathf.Lerp(f.WordSize.x * EvolveSwell, flameSize.x * 0.9f, draw),
                Mathf.Lerp(f.WordSize.y * EvolveSwell, f.WordSize.y * 1.1f, draw));
            Vector2 flame = flameSize * Mathf.Lerp(0.8f, 1f, m);

            var rt = f.Img.rectTransform;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = q;
            rt.position = f.Word;
            rt.localScale = Vector3.one;
            rt.rotation = Quaternion.identity;

            f.Mat.SetFloat("_Morph", m);
            // The flame takes shape already facing its key: the shader turns its frame
            // by the flame's aim before placing it in the quad.
            float rad = f.Aim * Mathf.Deg2Rad;
            f.Mat.SetVector("_FlameRot", new Vector4(Mathf.Cos(rad), Mathf.Sin(rad), q.x, q.y));
            f.Mat.SetVector("_FlameUV", new Vector4(1f / Mathf.Max(1f, flame.x),
                                                    1f / Mathf.Max(1f, flame.y), 0.5f, 0.5f));
            f.Mat.SetVector("_ScrollUV", Centred(q, scroll));
            // The rolled ends keep their width, as a sliced Image's do, until the
            // parchment is narrower than the two of them together.
            float fit = Mathf.Min(1f, scroll.x / Mathf.Max(1f, f.Slice.z + f.Slice.w));
            f.Mat.SetVector("_ScrollSlice", new Vector4(f.Slice.x, f.Slice.y,
                f.Slice.z * fit / scroll.x, f.Slice.w * fit / scroll.x));
            f.Mat.SetVector("_ScrollSoft", new Vector4(6f / scroll.x, 6f / scroll.y, 0f, 0f));
        }

        /// <summary>
        /// A sliced Image's left and right ends: in the texture's u, and in canvas units
        /// as the Image draws them.
        /// </summary>
        static Vector4 SliceOf(Image img)
        {
            var sp = img != null ? img.sprite : null;
            if (sp == null || sp.texture == null) return Vector4.zero;
            float refPpu = img.canvas != null ? img.canvas.referencePixelsPerUnit : 100f;
            float ppu = sp.pixelsPerUnit / refPpu * Mathf.Max(0.01f, img.pixelsPerUnitMultiplier);
            float texW = sp.texture.width;
            return new Vector4(sp.border.x / texW, sp.border.z / texW,
                               sp.border.x / ppu, sp.border.z / ppu);
        }

        /// <summary>Maps the quad's uv onto a box of <paramref name="box"/> centred in it.</summary>
        static Vector4 Centred(Vector2 quad, Vector2 box)
        {
            float sx = quad.x / Mathf.Max(1f, box.x), sy = quad.y / Mathf.Max(1f, box.y);
            return new Vector4(sx, sy, -(sx - 1f) * 0.5f, -(sy - 1f) * 0.5f);
        }

        /// <summary>
        /// Evolves out of its parchment, then flies to its key like a homing missile: the
        /// round of the flame is the head and stays aimed at the key, while the tail whips
        /// out behind it, stretched at speed and drawn in as it reaches the key. Nothing
        /// here reads the word, which may already be back in the pool.
        /// </summary>
        void StepFlames(float dt)
        {
            float fly = Mathf.Max(0.05f, collectDuration);
            bool fireNear = false, iceNear = false;

            for (int i = 0; i < _wisps.Count; i++)
            {
                var f = _wisps[i];
                if (!f.Live) continue;
                f.Age += dt;

                if (f.Age < transformTime)
                {
                    PlaceIgnite(f, f.Age / Mathf.Max(0.01f, transformTime));
                    continue;
                }

                float u = Mathf.Clamp01((f.Age - transformTime) / fly);
                if (f.Target == null || u >= 1f)
                {
                    f.Live = false;
                    f.Img.enabled = false;
                    if (f.Flash != null) f.Flash.enabled = false;
                    Flare(f.Target);
                    var h = OrbArrived;
                    if (h != null) h(f.Variant);
                    continue;
                }
                if (u > 0.55f)
                {
                    if (f.Target == _fireTarget) fireNear = true;
                    else if (f.Target == _iceTarget) iceNear = true;
                }
                PlaceFlame(f, u);
            }

            StepGlow(_fireGlow, fireNear, redOrbColor, dt);
            StepGlow(_iceGlow, iceNear, blueOrbColor, dt);
        }

        /// <summary>Puts a flame <paramref name="u"/> of the way along its flight.</summary>
        void PlaceFlame(Wisp f, float u)
        {
            Vector3 from = f.From, to = Centre(f.Target);
            Vector3 dir = to - from;
            var side = new Vector3(-dir.y, dir.x, 0f).normalized;
            // Bowed away from the middle of the board, so it swings out and round.
            float bow = Vector3.Dot(side, from - _area.position) >= 0f ? 1f : -1f;
            Vector3 bend = (from + to) * 0.5f + side * (bow * flameArc * _area.lossyScale.x);

            // Picks up speed as it goes, as if the key were pulling it in.
            float s = u * (0.3f + 0.7f * u);
            float r = 1f - s;
            Vector3 pos = r * r * from + 2f * r * s * bend + s * s * to;

            float speed = Mathf.Sin(u * Mathf.PI);
            float drawIn = Mathf.Lerp(1f, 0.3f, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.82f, 1f, u)));
            float len = drawIn * (1f + 0.35f * speed);
            float wid = drawIn * (1f - 0.15f * speed);

            var rt = f.Img.rectTransform;
            rt.pivot = new Vector2(0.5f, 0.2f);
            rt.sizeDelta = flameSize;
            rt.position = pos;
            rt.localScale = new Vector3(wid, len, 1f);
            var c = f.Img.color;
            c.a = 1f;
            f.Img.color = c;
            if (f.Mat != null)
            {
                f.Mat.SetFloat("_Silhouette", 0f);
                f.Mat.SetFloat("_Morph", 1f);
                f.Mat.SetVector("_FlameUV", new Vector4(1f, 1f, 0f, 0f));
            }
            if (f.Flash != null && f.Flash.enabled) f.Flash.enabled = false;
            // The flame points along +y; turn that to face back the way it came, so the
            // base leads and the tip trails.
            // The head -- the round of the flame -- aimed at the key at every moment, like
            // a missile's, and its tail pointing straight back away from it. It formed
            // facing the key, so there is no turn to make as it sets off. Right on top of
            // the key there is no direction left to aim along, so it keeps the last one.
            Vector3 aim = to - pos;
            float ang = aim.sqrMagnitude < 1f * _area.lossyScale.x * _area.lossyScale.x
                ? rt.eulerAngles.z
                : Mathf.Atan2(aim.y, aim.x) * Mathf.Rad2Deg + 90f;
            rt.rotation = Quaternion.Euler(0f, 0f, ang);

            // The tail whips harder the faster it is going, and throws droplets off fast.
            if (f.Mat != null)
            {
                f.Mat.SetFloat("_TailWave", Mathf.Lerp(flameTailWave.x, flameTailWave.y, speed));
                f.Mat.SetFloat("_DropRate", flameDropRate);
            }
        }

        static float Overshoot(float t)
        {
            t = Mathf.Clamp01(t);
            const float c = 1.7f;
            float k = t - 1f;
            return 1f + (c + 1f) * k * k * k + c * k * k;
        }

        void Flare(RectTransform key)
        {
            if (key == _fireTarget) _fireGlow.Flash = 0f;
            else if (key == _iceTarget) _iceGlow.Flash = 0f;
        }

        /// <summary>
        /// Rising as a flame comes in, a flare as the charge lands, then fades.
        /// The level eases rather than jumps, so the icon warms up and cools down.
        /// </summary>
        void StepGlow(KeyGlow g, bool pouring, Color color, float dt)
        {
            if (g.Img == null) return;
            g.Flash += dt;
            float flare = g.Flash < 0.45f ? 1f - g.Flash / 0.45f : 0f;
            float target = Mathf.Max(pouring ? keyGlow : 0f, flare * flare);
            g.Level = Mathf.MoveTowards(g.Level, target, dt * (target > g.Level ? 8f : 3f));

            bool on = g.Level > 0.003f;
            if (g.Img.enabled != on) g.Img.enabled = on;
            if (!on) return;
            // Vertex alpha is the shader's strength; a little flicker while it pours.
            float flicker = pouring ? 0.9f + 0.1f * Mathf.Sin(Time.time * 23f) : 1f;
            var c = color;
            c.a = Mathf.Clamp01(g.Level * flicker);
            g.Img.color = c;
        }

        void ClearFlames()
        {
            for (int i = 0; i < _wisps.Count; i++)
            {
                _wisps[i].Live = false;
                _wisps[i].Img.enabled = false;
                if (_wisps[i].Flash != null) _wisps[i].Flash.enabled = false;
            }
            _fireGlow.Flash = _iceGlow.Flash = 99f;
            _fireGlow.Level = _iceGlow.Level = 0f;
            if (_fireGlow.Img != null) _fireGlow.Img.enabled = false;
            if (_iceGlow.Img != null) _iceGlow.Img.enabled = false;
        }

        Sprite SpriteFor(WordVariant v)
        {
            if (v == WordVariant.Blue && blueWordSprite != null) return blueWordSprite;
            if (v == WordVariant.Red && redWordSprite != null) return redWordSprite;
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
                        Length = w.Rect.sizeDelta.x * 1.9f + 160f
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
                if (_active[i].Frost != null) Destroy(_active[i].Frost);
            foreach (var w in _free)
                if (w.Frost != null) Destroy(w.Frost);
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
                w.Frost.SetFloat("_Silhouette", 0f);
            }
            if (w.Slow != null) { w.Slow.enabled = false; w.Slow.sprite = null; }
            if (w.Border != null) w.Border.color = UiFactory.PackOutline;
            if (w.Glow != null) w.Glow.enabled = false;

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
