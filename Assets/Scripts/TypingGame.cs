using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;
using TMPro;
using UnityEngine.SceneManagement;

namespace PawType
{
    /// <summary>
    /// Orchestrator and state machine. Both input sources — the on-screen keyboard and the
    /// optional hardware relay — funnel through HandleChar/HandleBackspace, so the
    /// game-over gate is enforced in exactly one place.
    /// </summary>
    public class TypingGame : MonoBehaviour
    {
        enum State { Idle, Playing, LevelUp, SavePrompt, GameOver }

        /// <summary>
        /// Everything one level changes. A table rather than a curve so the early levels
        /// can be tuned by hand where it matters most; levels past the end of the table
        /// extrapolate from its last row, so a run never hits a wall.
        /// </summary>
        [Serializable]
        public struct LevelSetup
        {
            [Tooltip("Score to earn WITHIN this level to advance.")]
            public int goal;
            public float fallSeconds;
            public float spawnInterval;
            public int maxWords;
            [Tooltip("Word banks this level draws from, inclusive.")]
            public int minTier, maxTier;
            public CaseStyle caseStyle;
            [Tooltip("Share of this level's words dressed in that case.")]
            [Range(0f, 1f)] public float caseChance;
            [Tooltip("How often a word spawns slow / normal / fast on this level. " +
                     "Proposed values from the spec, not balanced — normalised on use.")]
            public float slowWeight, normalWeight, fastWeight;
        }

        /// <summary>What a wrong keystroke does to the word in progress.</summary>
        public enum WrongKeyBehaviour { ResetWord, Ignore }

        [Header("Subsystems")]
        [SerializeField] OnScreenKeyboard keyboard;
        [SerializeField] TypedBuffer buffer;
        [SerializeField] WordSpawner spawner;
        [SerializeField] MistakeMeter meter;
        [Tooltip("The green bar opposite the LIMIT pile: points still needed this level.")]
        [SerializeField] GoalMeter goalMeter;
        [Tooltip("Points pops, the COMBO tile and its bursts. Optional.")]
        [SerializeField] ComboEffects comboFx;
        [Tooltip("Things sitting on the keyboard's top (the typed row): moved up as much as a " +
                 "theme's frame makes the keyboard taller, so they stay on it.")]
        [SerializeField] RectTransform[] onKeyboard = new RectTransform[0];
        [Tooltip("Things reaching up from the keyboard's top (the meters): their foot raised as " +
                 "much as a theme's frame makes the keyboard taller, their top kept.")]
        [SerializeField] RectTransform[] upFromKeyboard = new RectTransform[0];
        [Tooltip("Mascot that mirrors on every keypress. Optional.")]
        [SerializeField] AnimalFlipper animal;

        [Header("Panels")]
        [SerializeField] RectTransform levelPanel;
        [SerializeField] RectTransform scorePanel;
        [SerializeField] RectTransform hudButtons;
        [SerializeField] RectTransform gameOverPanel;
        [Tooltip("Full-screen panel shown between levels. Authored inactive.")]
        [SerializeField] RectTransform levelCardPanel;

        [Header("Levels")]
        [SerializeField]
        LevelSetup[] levels =
        {
            new LevelSetup { goal =  500, fallSeconds = 7.0f, spawnInterval = 2.40f, maxWords = 3, minTier = 0, maxTier = 0, caseStyle = CaseStyle.Lower  , caseChance = 0.0f, slowWeight = 0.70f, normalWeight = 0.30f, fastWeight = 0.00f },  // L1
            new LevelSetup { goal =  600, fallSeconds = 6.9f, spawnInterval = 2.36f, maxWords = 3, minTier = 0, maxTier = 0, caseStyle = CaseStyle.Lower  , caseChance = 0.0f, slowWeight = 0.70f, normalWeight = 0.30f, fastWeight = 0.00f },  // L2
            new LevelSetup { goal =  700, fallSeconds = 6.8f, spawnInterval = 2.32f, maxWords = 3, minTier = 0, maxTier = 0, caseStyle = CaseStyle.Lower  , caseChance = 0.0f, slowWeight = 0.70f, normalWeight = 0.30f, fastWeight = 0.00f },  // L3
            new LevelSetup { goal =  800, fallSeconds = 6.7f, spawnInterval = 2.28f, maxWords = 3, minTier = 0, maxTier = 0, caseStyle = CaseStyle.Lower  , caseChance = 0.0f, slowWeight = 0.70f, normalWeight = 0.30f, fastWeight = 0.00f },  // L4
            new LevelSetup { goal =  900, fallSeconds = 6.6f, spawnInterval = 2.24f, maxWords = 3, minTier = 0, maxTier = 0, caseStyle = CaseStyle.Lower  , caseChance = 0.0f, slowWeight = 0.70f, normalWeight = 0.30f, fastWeight = 0.00f },  // L5
            new LevelSetup { goal = 1000, fallSeconds = 6.5f, spawnInterval = 2.20f, maxWords = 3, minTier = 1, maxTier = 1, caseStyle = CaseStyle.Lower  , caseChance = 0.0f, slowWeight = 0.50f, normalWeight = 0.40f, fastWeight = 0.10f },  // L6
            new LevelSetup { goal = 1100, fallSeconds = 6.4f, spawnInterval = 2.16f, maxWords = 3, minTier = 1, maxTier = 1, caseStyle = CaseStyle.Lower  , caseChance = 0.0f, slowWeight = 0.50f, normalWeight = 0.40f, fastWeight = 0.10f },  // L7
            new LevelSetup { goal = 1200, fallSeconds = 6.3f, spawnInterval = 2.12f, maxWords = 3, minTier = 1, maxTier = 1, caseStyle = CaseStyle.Lower  , caseChance = 0.0f, slowWeight = 0.50f, normalWeight = 0.40f, fastWeight = 0.10f },  // L8
            new LevelSetup { goal = 1300, fallSeconds = 6.2f, spawnInterval = 2.08f, maxWords = 3, minTier = 1, maxTier = 1, caseStyle = CaseStyle.Lower  , caseChance = 0.0f, slowWeight = 0.50f, normalWeight = 0.40f, fastWeight = 0.10f },  // L9
            new LevelSetup { goal = 1400, fallSeconds = 6.1f, spawnInterval = 2.04f, maxWords = 3, minTier = 1, maxTier = 1, caseStyle = CaseStyle.Lower  , caseChance = 0.0f, slowWeight = 0.50f, normalWeight = 0.40f, fastWeight = 0.10f },  // L10
            new LevelSetup { goal = 1500, fallSeconds = 6.0f, spawnInterval = 2.00f, maxWords = 4, minTier = 1, maxTier = 1, caseStyle = CaseStyle.Lower  , caseChance = 0.0f, slowWeight = 0.30f, normalWeight = 0.40f, fastWeight = 0.30f },  // L11
            new LevelSetup { goal = 1600, fallSeconds = 5.9f, spawnInterval = 1.96f, maxWords = 4, minTier = 1, maxTier = 1, caseStyle = CaseStyle.Lower  , caseChance = 0.0f, slowWeight = 0.30f, normalWeight = 0.40f, fastWeight = 0.30f },  // L12
            new LevelSetup { goal = 1700, fallSeconds = 5.8f, spawnInterval = 1.92f, maxWords = 4, minTier = 1, maxTier = 1, caseStyle = CaseStyle.Lower  , caseChance = 0.0f, slowWeight = 0.30f, normalWeight = 0.40f, fastWeight = 0.30f },  // L13
            new LevelSetup { goal = 1800, fallSeconds = 5.7f, spawnInterval = 1.88f, maxWords = 4, minTier = 1, maxTier = 1, caseStyle = CaseStyle.Lower  , caseChance = 0.0f, slowWeight = 0.30f, normalWeight = 0.40f, fastWeight = 0.30f },  // L14
            new LevelSetup { goal = 1900, fallSeconds = 5.6f, spawnInterval = 1.84f, maxWords = 4, minTier = 1, maxTier = 1, caseStyle = CaseStyle.Lower  , caseChance = 0.0f, slowWeight = 0.30f, normalWeight = 0.40f, fastWeight = 0.30f },  // L15
            new LevelSetup { goal = 2000, fallSeconds = 5.5f, spawnInterval = 1.80f, maxWords = 4, minTier = 0, maxTier = 0, caseStyle = CaseStyle.Capital, caseChance = 1.0f, slowWeight = 0.25f, normalWeight = 0.35f, fastWeight = 0.40f },  // L16
            new LevelSetup { goal = 2100, fallSeconds = 5.4f, spawnInterval = 1.76f, maxWords = 4, minTier = 0, maxTier = 0, caseStyle = CaseStyle.Capital, caseChance = 1.0f, slowWeight = 0.25f, normalWeight = 0.35f, fastWeight = 0.40f },  // L17
            new LevelSetup { goal = 2200, fallSeconds = 5.3f, spawnInterval = 1.72f, maxWords = 4, minTier = 0, maxTier = 0, caseStyle = CaseStyle.Capital, caseChance = 1.0f, slowWeight = 0.25f, normalWeight = 0.35f, fastWeight = 0.40f },  // L18
            new LevelSetup { goal = 2300, fallSeconds = 5.2f, spawnInterval = 1.68f, maxWords = 4, minTier = 0, maxTier = 0, caseStyle = CaseStyle.Capital, caseChance = 1.0f, slowWeight = 0.25f, normalWeight = 0.35f, fastWeight = 0.40f },  // L19
            new LevelSetup { goal = 2400, fallSeconds = 5.1f, spawnInterval = 1.64f, maxWords = 4, minTier = 0, maxTier = 0, caseStyle = CaseStyle.Capital, caseChance = 1.0f, slowWeight = 0.25f, normalWeight = 0.35f, fastWeight = 0.40f },  // L20
            new LevelSetup { goal = 2500, fallSeconds = 5.0f, spawnInterval = 1.60f, maxWords = 5, minTier = 1, maxTier = 1, caseStyle = CaseStyle.Mixed  , caseChance = 1.0f, slowWeight = 0.20f, normalWeight = 0.35f, fastWeight = 0.45f },  // L21
            new LevelSetup { goal = 2600, fallSeconds = 4.9f, spawnInterval = 1.56f, maxWords = 5, minTier = 1, maxTier = 1, caseStyle = CaseStyle.Mixed  , caseChance = 1.0f, slowWeight = 0.20f, normalWeight = 0.35f, fastWeight = 0.45f },  // L22
            new LevelSetup { goal = 2700, fallSeconds = 4.8f, spawnInterval = 1.52f, maxWords = 5, minTier = 1, maxTier = 1, caseStyle = CaseStyle.Mixed  , caseChance = 1.0f, slowWeight = 0.20f, normalWeight = 0.35f, fastWeight = 0.45f },  // L23
            new LevelSetup { goal = 2800, fallSeconds = 4.7f, spawnInterval = 1.48f, maxWords = 5, minTier = 1, maxTier = 1, caseStyle = CaseStyle.Mixed  , caseChance = 1.0f, slowWeight = 0.20f, normalWeight = 0.35f, fastWeight = 0.45f },  // L24
            new LevelSetup { goal = 2900, fallSeconds = 4.6f, spawnInterval = 1.44f, maxWords = 5, minTier = 1, maxTier = 1, caseStyle = CaseStyle.Mixed  , caseChance = 1.0f, slowWeight = 0.20f, normalWeight = 0.35f, fastWeight = 0.45f },  // L25
        };

        [Header("Coin rewards")]
        [Tooltip("Coins for clearing a level: this many times the level's number.")]
        [SerializeField, Min(0)] int levelBonusPerLevel = 5;
        [Tooltip("A one-time bonus the first time a player ever clears every this-many-th level, " +
                 "up to the last one named here.")]
        [SerializeField, Min(0)] int milestoneEvery = 5;
        [SerializeField, Min(0)] int milestoneLast = 25;
        [SerializeField, Min(0)] int milestoneCoins = 200;

        [Header("Words")]
        [Tooltip("Each level's own words, one per line: Resources/(this)01, 02 and on. A level " +
                 "with no list draws from the spawner's tier banks.")]
        [SerializeField] string levelWordsPath = "Words/Level";
        [Tooltip("Past the last list, the levels go round the lists from this one on again.")]
        [SerializeField] int levelWordsLoopFrom = 16;

        [Header("Scoring")]
        [SerializeField] int scorePerWord = 100;
        [Tooltip("Words cleared in a row per step up the multiplier.")]
        [SerializeField] int comboStep = 5;
        [Tooltip("Added to the multiplier per step.")]
        [SerializeField] float comboBonus = 0.25f;
        [SerializeField] float comboMax = 3f;
        [Tooltip("Extra share of the score for clearing a word at the top of the play " +
                 "area rather than just above the keyboard.")]
        [SerializeField, Range(0f, 2f)] float heightBonus = 0.6f;

        [Header("Rules")]
        [Tooltip("Sheets the pile can take each level: each missed word adds one, and when it " +
                 "reaches the LIMIT sign the run ends, unless a Save Point carries it on.")]
        [FormerlySerializedAs("pileLimit")]
        [SerializeField] int pileLimit = 10;
        [Tooltip("Consecutive clears without a miss or a wrong key that take a sheet off the " +
                 "pile. Nothing comes off an empty pile.")]
        [FormerlySerializedAs("pileBonusEvery")]
        [SerializeField] int pileBonusEvery = 15;
        [Tooltip("Seconds a streak survives without a clear. Each clear refills it; it " +
                 "only runs down while there is a word on screen to type. 0 turns the " +
                 "time limit off.")]
        [SerializeField] float comboWindow = 3f;
        [Tooltip("A wrong key always breaks the combo. This decides whether it also throws " +
                 "away the letters already typed.")]
        [SerializeField] WrongKeyBehaviour wrongKey = WrongKeyBehaviour.ResetWord;
        [SerializeField] float startDelay = 1f;
        [Tooltip("Meter level at which the mascot drops its happy face. 0 disables the " +
                 "reaction entirely.")]
        [SerializeField, Range(0f, 1f)] float mascotPanicAt = 0.6f;
        [Tooltip("Clear the typed buffer automatically once no falling word starts with it, " +
                 "so one stray key does not strand the player in an unmatchable buffer.")]
        [SerializeField] bool autoClearOnDeadBuffer = true;

        [Header("Save Point")]
        [Tooltip("Name of the shop pack that lets a run carry on once the pile reaches the limit. " +
                 "Its icon is Resources/PowerUps/<name>.")]
        [SerializeField] string savePointName = "SavePoint";
        [Tooltip("Times a game may carry on by watching an ad on the Keep going? card, " +
                 "without a Save Point.")]
        [SerializeField, Min(0)] int adContinuesPerGame = 1;

        [Header("Fire power-up")]
        [Tooltip("Name of the power-up key that burns the mistake pile away.")]
        [SerializeField] string firePowerUpName = "Fire";
        [Tooltip("The word typed to use it.")]
        [SerializeField] string fireWord = "flame";
        [Tooltip("Charges banked at the start of a run.")]
        [SerializeField] int startingFireCharges = 3;

        [Header("Slash power-up")]
        [SerializeField] string slashPowerUpName = "Slash";
        [Tooltip("The word typed to use it.")]
        [SerializeField] string slashWord = "slash";
        [SerializeField] SlashEffect slash;
        [Tooltip("Charges banked at the start of a run. Nothing refills Slash during one " +
                 "— no parchment earns it the way red earns Fire — so this is the whole " +
                 "supply for the run.")]
        [SerializeField] int startingSlashCharges = 3;

        [Header("Turtle power-up")]
        [SerializeField] string turtlePowerUpName = "Turtle";
        [Tooltip("The word typed to use it.")]
        [SerializeField] string turtleWord = "slow";
        [Tooltip("Charges banked at the start of a run. As with Slash, nothing refills " +
                 "Turtle during one.")]
        [SerializeField] int startingTurtleCharges = 3;

        [Header("Ice power-up")]
        [SerializeField] string icePowerUpName = "Ice";
        [Tooltip("The word typed to use it.")]
        [SerializeField] string iceWord = "freeze";
        [SerializeField] int startingIceCharges = 3;

        [Header("First-time power-up demo")]
        [Tooltip("The first time a player starts a game, a card walks them through typing " +
                 "each power-up's word (all but the Save Point) before level 1 begins. " +
                 "Uses are free and score nothing; it cannot be skipped.")]
        [SerializeField] bool powerUpDemo = true;
        [Tooltip("During the walkthrough: seconds a word takes to fall the whole way. Every " +
                 "word is a slow one too, so it is gentler still. Level 1 is 7.")]
        [SerializeField] float demoFallSeconds = 12f;
        [Tooltip("During the walkthrough: seconds between words. Level 1 is 2.4.")]
        [SerializeField] float demoSpawnSeconds = 2.8f;

        [Header("Look")]
        [Tooltip("The LVL and SCORE numbers: brown, on a cream box like the pills'.")]
        [SerializeField] Color hudFigureColor = new Color(0.36f, 0.22f, 0.12f, 1f);
        [Tooltip("The box behind LVL and SCORE (COMBO's is on the combo effects): its colour, " +
                 "clear for none ...")]
        [SerializeField] Color hudBoxColor = new Color(1f, 0.97f, 0.91f, 0.96f);
        [Tooltip("... how far it reaches past the readout: left, bottom, right, top ...")]
        [SerializeField] Vector4 hudBoxPadding = new Vector4(14f, 2f, 8f, 2f);
        [Tooltip("... and its corners' radius.")]
        [SerializeField] float hudBoxRadius = 22f;
        [Tooltip("Coins and Settings in a row along the top right, each on a cream pill like " +
                 "the home screen's coins, fitted to what is on it: the pills' height (and " +
                 "widest a pill may grow) and colour ...")]
        [SerializeField] Vector2 hudPillSize = new Vector2(210f, 68f);
        [SerializeField] Color hudPillColor = new Color(1f, 0.97f, 0.91f, 0.96f);
        [Tooltip("... the room at each end of a pill, round its picture and words ...")]
        [SerializeField] float hudPillPadding = 14f;
        [Tooltip("... the row's place from that corner (its right end) ...")]
        [SerializeField] Vector2 hudPillsAt = new Vector2(-28f, -24f);
        [Tooltip("... the space between the pills ...")]
        [SerializeField] float hudPillGap = 14f;
        [Tooltip("... and how much the coins pill swells when a coin comes in.")]
        [SerializeField, Range(0f, 0.5f)] float hudCoinsPop = 0.15f;
        [Tooltip("Under Settings, a column of smaller pills, all as wide as the widest: the " +
                 "Save Points in the bank, then each power-up's charges. Their height and the " +
                 "space between them ...")]
        [SerializeField] float hudColumnHeight = 56f;
        [SerializeField] float hudColumnGap = 10f;
        [Tooltip("... whether the Save Points and the power-ups are shown ...")]
        [SerializeField] bool hudSavePoints = true;
        [SerializeField] bool hudPowerUps = true;
        [Tooltip("... and the Save Points' number colour, and its picture's size against the " +
                 "others' (the crystal is small inside its leaves). Each power-up's number is " +
                 "in its own colour, the same as on its key (PowerUpColors).")]
        [SerializeField] Color hudSavePointsTextColor = new Color(0.13f, 0.45f, 0.66f, 1f);
        [SerializeField, Range(0.5f, 1.5f)] float hudSavePointIconSize = 1.15f;
        [Tooltip("How big the \u221e of unlimited Save Points is, next to the text around it.")]
        [SerializeField, Range(1f, 2.5f)] float infinitySize = 1.6f;
        [Tooltip("The \"+1\" chip on the Keep going? card's ad buttons: one Save Point's worth a watch.")]
        [SerializeField] Vector2 adChipSize = new Vector2(124f, 52f);
        [Tooltip("The small LVL / SCORE words above each number.")]
        [SerializeField] Color hudCaptionColor = new Color(0.56f, 0.42f, 0.30f, 1f);
        [Tooltip("Thickness of the dark rim round the LVL and SCORE text.")]
        [SerializeField, Range(0f, 0.5f)] float hudOutline = 0.28f;
        [SerializeField] float hudCaptionSize = 20f;
        [Tooltip("The LVL and SCORE numbers' size. They shrink only when a number is too " +
                 "wide for the column.")]
        [SerializeField] float hudLevelSize = 64f;
        [SerializeField] float hudScoreSize = 56f;
        [SerializeField] Color hudButtonColor = new Color(0.90f, 0.86f, 0.79f, 1f);
        [Tooltip("Settings, on a pill like the coins' in the top right corner: its picture " +
                 "(Resources/Icons) and its word's colour and size. It pauses the game while " +
                 "Settings is open.")]
        [SerializeField] string hudSettingsIcon = "Icons/PawSettings";
        [Tooltip("How big the Settings and Back pictures are in their pills (1 fills the pill's height but for a little room).")]
        [SerializeField, Range(0.5f, 1.5f)] float hudBadgeIconSize = 1.1f;
        [SerializeField] Color hudSettingsTextColor = new Color(0.45f, 0.33f, 0.45f, 1f);
        [SerializeField] float hudSettingsTextSize = 30f;
        [Tooltip("The Back pill's picture, under Resources: it sits over LVL, in Settings' " +
                 "style, and takes the player home.")]
        [SerializeField] string hudBackIcon = "Icons/PawBack";
        [Tooltip("Room between the Back pill and the LVL box under it.")]
        [SerializeField] float hudBackGap = 12f;
        [Tooltip("The dark behind the level card, the Save Point card and the game over card. " +
                 "The project renders in linear colour, where a black overlay reads much lighter " +
                 "than its number: 0.95 darkens the game behind to about a quarter.")]
        [SerializeField] Color overlayDim = new Color(0f, 0f, 0f, 0.95f);
        [SerializeField] Color cardColor = new Color(0.98f, 0.94f, 0.86f, 1f);

        [Header("Level card")]
        [Tooltip("The card: cream, clouds along its top, bushes in its bottom corners. " +
                 "Nine-sliced, so it stretches without bending either.")]
        [SerializeField] Sprite cardSprite;
        [Tooltip("The arched green banner the title sits on.")]
        [SerializeField] Sprite cardRibbonSprite;
        [Tooltip("The gold star and its rays, over the banner.")]
        [SerializeField] Sprite cardStarSprite;
        [Tooltip("A stat tile. Nine-sliced.")]
        [SerializeField] Sprite cardTileSprite;
        [Tooltip("Multiplied over the card art: below white makes it a deeper, warmer cream. " +
                 "White leaves the art as drawn.")]
        [SerializeField] Color cardTint = new Color(0.96f, 0.92f, 0.87f, 1f);
        [Tooltip("The same over the stat tiles, a little lighter so they still stand off " +
                 "the card.")]
        [SerializeField] Color cardTileTint = new Color(0.98f, 0.95f, 0.91f, 1f);
        [Tooltip("The paper stack: the Cleared tiles' icon.")]
        [SerializeField] Sprite cardPaperSprite;
        [Tooltip("The Score tile's icon.")]
        [SerializeField] Sprite cardSmallStarSprite;
        [Tooltip("The next-level banner: hills, a path and a flag.")]
        [SerializeField] Sprite cardNextSprite;
        [Tooltip("The NEXT LEVEL tab over the banner.")]
        [SerializeField] Color cardTabColor = new Color(1f, 0.62f, 0.13f, 1f);
        [Tooltip("The dark rim round the white title on the ribbon.")]
        [SerializeField] Color cardTitleRimColor = new Color(0.20f, 0.42f, 0.08f, 1f);
        [Tooltip("The title on the ribbon and the words of the stats.")]
        [SerializeField] Color cardTextColor = new Color(0.36f, 0.22f, 0.12f, 1f);
        [Tooltip("The numbers in the stats, and the level on the hills banner. Accuracy " +
                 "uses it too while it is good.")]
        [SerializeField] Color cardValueColor = new Color(0.31f, 0.60f, 0.15f, 1f);
        [Tooltip("Accuracy (%) from which it shows in the value colour, green.")]
        [SerializeField, Range(0, 100)] int accuracyGoodAt = 80;
        [Tooltip("Accuracy (%) from which it shows orange. Below this it is red.")]
        [SerializeField, Range(0, 100)] int accuracyFairAt = 60;
        [SerializeField] Color accuracyFairColor = new Color(0.93f, 0.55f, 0.08f, 1f);
        [SerializeField] Color accuracyPoorColor = new Color(0.86f, 0.27f, 0.30f, 1f);

        [Header("Game over card")]
        [Tooltip("Shares the level card's body, tiles, banner and colours; these are its own.")]
        [SerializeField] Sprite overRibbonSprite;
        [Tooltip("The broken heart over the ribbon, and the strokes either side of it.")]
        [SerializeField] Sprite overHeartSprite;
        [SerializeField] Sprite overRaysLeftSprite;
        [SerializeField] Sprite overRaysRightSprite;
        [Tooltip("The dark rim round the white GAME OVER! on the red ribbon.")]
        [SerializeField] Color overTitleRimColor = new Color(0.55f, 0.10f, 0.14f, 1f);
        [Tooltip("Scene the Home button loads. Must be in Build Settings.")]
        [SerializeField] string homeSceneName = "HomeScreen";

        State _state = State.Idle;
        float _startCountdown;
        int _fireCharges;
        int _iceCharges;
        int _slashCharges;
        int _turtleCharges;
        TMP_Text _levelLabel;
        TMP_Text _scoreLabel;
        int _score;
        // Reused so a slash allocates nothing: it is pressed mid-run, repeatedly.
        readonly System.Collections.Generic.List<SlashCut> _cuts =
            new System.Collections.Generic.List<SlashCut>();
        int _level = 1;
        int _levelScore;
        int _goal;
        int _combo;
        // The glow round the mascot that grows with the combo. Made on the mascot in Start.
        AnimalAura _aura;
        float _comboTimer;
        int _cleared, _dropped, _keystrokes, _wrongKeys;
        // The same tallies across the whole run, for the game over card.
        int _runCleared, _runKeystrokes, _runWrongKeys;
        int _room;
        bool _wasBurning;
        TMP_Text _cardTitle, _statCleared, _statAccuracy, _statScore, _nextLevel, _cardNote;
        RectTransform _cardRoot, _cardStar, _cardButton;
        float _cardAge;
        TMP_Text _overCleared, _overAccuracy, _overScore, _overBest;
        RectTransform _coinsBox;
        TMP_Text _coinsLabel;
        Pill _coins, _settings, _saves;
        readonly List<Pill> _column = new List<Pill>();
        readonly Dictionary<string, Pill> _powerPills = new Dictionary<string, Pill>();
        int _coinsPaid;             // coins already paid out for this run's score
        int _runCoins;              // every coin this run has earned: score, level and milestone bonuses
        bool _runCoinsDoubled;      // the game over card's ad has doubled them
        TMP_Text _overCoins;
        UnityEngine.UI.Button _overDouble;
        float _coinPop = 99f;
        RectTransform _overRoot, _overHeart, _overRaysL, _overRaysR;
        float _overAge;
        RectTransform _saveRoot, _saveIcon;
        TMP_Text _saveHave, _saveText;
        Button _saveUse, _saveAd, _saveAdInstead;
        int _adContinues;           // ads watched this game to carry on
        float _saveAge;
        const string BestLevelKey = "PawType.BestLevel";

        // Measured off the ribbon art: the arc its band follows, as a share of the
        // sprite's width, and how far up the sprite the band's middle runs.
        const float RibbonArc = 2.05f, RibbonMidline = 0.66f;
        const float StatValueSize = 54f;

        void OnEnable()
        {
            if (keyboard != null)
            {
                keyboard.KeyPressed += HandleChar;
                keyboard.BackspacePressed += HandleBackspace;
                keyboard.PowerUpPressed += HandlePowerUp;
            }
            if (spawner != null)
            {
                spawner.WordReachedFloor += OnWordReachedFloor;
                spawner.OrbArrived += OnOrbArrived;
            }
        }

        void OnDisable()
        {
            // Never leave the game paused behind a scene change.
            Time.timeScale = 1f;
            if (keyboard != null)
            {
                keyboard.KeyPressed -= HandleChar;
                keyboard.BackspacePressed -= HandleBackspace;
                keyboard.PowerUpPressed -= HandlePowerUp;
            }
            if (spawner != null)
            {
                spawner.WordReachedFloor -= OnWordReachedFloor;
                spawner.OrbArrived -= OnOrbArrived;
            }
        }

        /// <summary>
        /// A theme's frame makes the keyboard taller than it was set up (its keys keep their
        /// size); what sits on its top moves up with it, before anything is built on it.
        /// </summary>
        void MakeRoomForKeyboard()
        {
            float rise = keyboard != null ? keyboard.Growth : 0f;
            if (rise <= 0.5f) return;
            var up = new Vector2(0f, rise);
            foreach (var rt in onKeyboard)
                if (rt != null) rt.anchoredPosition += up;
            foreach (var rt in upFromKeyboard)
                if (rt != null)
                {
                    rt.anchoredPosition += up;
                    rt.sizeDelta -= up;
                }
            Canvas.ForceUpdateCanvases();
        }

        void Start()
        {
            UiFactory.WarnIfTmpMissing();

            // The keyboard sizes its keys from its own rect, so the canvas must have been
            // laid out at least once before Build(). OnRectTransformDimensionsChange will
            // re-lay it if this is still stale.
            Canvas.ForceUpdateCanvases();

            // Explicit ordered init rather than relying on Awake order across components.
            if (keyboard != null) keyboard.Build();
            // Typing sounds as chosen: the keyboard's own sound unless another was picked.
            _keySound = KeySoundChoice.Current;
            MakeRoomForKeyboard();
            if (buffer != null)
            {
                buffer.Build();
                // The typed letters wear the keyboard theme's space-bar keycap.
                if (keyboard != null)
                {
                    Color capText, capOutline;
                    float capLip;
                    var cap = keyboard.TypedCap(out capText, out capOutline, out capLip);
                    buffer.SetCapLook(cap, capText, capOutline, capLip);
                }
            }
            if (spawner != null) spawner.Build();
            if (meter != null) meter.Build();
            // After the meter: it stands as tall as the meter does.
            if (goalMeter != null) goalMeter.Build();
            if (comboFx != null) comboFx.Build();
            _aura = AnimalAura.On(animal);
            if (slash != null) slash.Build();
            BuildHud();
            // Keys exist only after keyboard.Build(), and the pills only after BuildHud(),
            // so the orb targets are resolved here.
            if (spawner != null)
            {
                spawner.SetCollectTargets(PowerUpAnchor(firePowerUpName), PowerUpAnchor(icePowerUpName),
                                          PowerUpAnchor(slashPowerUpName), PowerUpAnchor(turtlePowerUpName));
                // On the HUD's pills, stacked in a column, the "+1" goes beside its pill.
                spawner.PlusBeside = keyboard == null || keyboard.GetPowerUpRect(firePowerUpName) == null;
            }
            BuildPowerUpFx();
            BuildGameOver();
            BuildLevelCard();

            SetAllCharges();
            ResetRunTallies();
            BeginLevel(1);

            if (gameOverPanel != null) gameOverPanel.gameObject.SetActive(false);
            StartRun();
            if (powerUpDemo && PlayerPrefs.GetInt(DemoDoneKey, 0) == 0) BeginDemo();
        }

        void Update()
        {
            StepCoinPop(Time.unscaledDeltaTime);
            StepPillPops(Time.unscaledDeltaTime);
            StepTimerBars();
            // Polled rather than pushed. The meter moves from several places — a word
            // landing, Fire burning the pile down over a second and a half, a level reset,
            // Retry — and a flag read once a frame catches all of them without every one
            // of those paths having to remember the mascot.
            // The burn owns the pile while it runs. When it lets go, push the real count
            // back so the picture and the rule agree again.
            if (meter != null)
            {
                bool burning = meter.IsBurningAway;
                if (_wasBurning && !burning) PushPile();
                _wasBurning = burning;
            }

            if (animal != null && meter != null && mascotPanicAt > 0f)
                animal.SetPanic(_state == State.Playing && meter.Value >= mascotPanicAt);
            // Polled like the mascot's face: the combo ends from several places.
            if (_aura != null) _aura.SetCombo(_combo, ComboAtMax());

            if (_state == State.LevelUp && _cardRoot != null) StepLevelCard(Time.unscaledDeltaTime);
            if (_state == State.GameOver && _overRoot != null) StepGameOver(Time.unscaledDeltaTime);
            if (_state == State.SavePrompt && _saveRoot != null) StepSavePrompt(Time.unscaledDeltaTime);
            if (_state != State.Playing) return;

            if (DemoActive) StepDemo(Time.deltaTime);

            if (_startCountdown > 0f)
            {
                _startCountdown -= Time.deltaTime;
                if (_startCountdown <= 0f && spawner != null) spawner.Running = true;
            }

            TickCombo();

        }

        /// <summary>Single entry point for the power-up keys.</summary>
        public void HandlePowerUp(string powerUp)
        {
            UsePowerUp(powerUp);
        }

        /// <summary>
        /// Uses a power-up; false when it could not (no charge, nothing to burn, already
        /// frozen or slowed), with the "no" sound. During the demo a use is free.
        /// </summary>
        bool UsePowerUp(string powerUp)
        {
            if (_state != State.Playing || spawner == null || SettingsModal.IsOpen) return false;
            bool free = DemoActive;

            if (string.Equals(powerUp, firePowerUpName, StringComparison.Ordinal))
            {
                if (_fireCharges <= 0 && !free) { GameAudio.Play(Sfx.Denied); return false; }

                // Fire is the mistake pile's power-up and nothing else. It no longer
                // touches the falling parchments — Slash cuts those — so an empty pile
                // means there is genuinely nothing to do and the charge is kept. The
                // player can see the pile, so this gives nothing away.
                if (meter == null || !meter.BurnAway()) { GameAudio.Play(Sfx.Denied); return false; }
                GameAudio.Play(Sfx.Fire);
                PowerUpMoment(PowerUpFx.Kind.Fire, firePowerUpName);

                // Burning the pile away resets it to the limit's full room. The count
                // moves now; the display catches up when the burn finishes, since
                // SetRoom deliberately ignores pushes while it is animating.
                _room = Mathf.Max(1, pileLimit);
                if (!free) SetFireCharges(_fireCharges - 1);
                return true;
            }

            if (string.Equals(powerUp, icePowerUpName, StringComparison.Ordinal))
            {
                if (_iceCharges <= 0 && !free) { GameAudio.Play(Sfx.Denied); return false; }
                // Also free, for the same reason as Slash: freezing stops the danger
                // line advancing without adding to the pile or costing the combo.
                if (!spawner.FreezeAll()) { GameAudio.Play(Sfx.Denied); return false; }   // already frozen; keep the charge
                GameAudio.Play(Sfx.Ice);
                PowerUpMoment(PowerUpFx.Kind.Ice, icePowerUpName, () => spawner != null && spawner.Frozen);
                if (!free) SetIceCharges(_iceCharges - 1);
                return true;
            }
            if (string.Equals(powerUp, slashPowerUpName, StringComparison.Ordinal))
            {
                if (_slashCharges <= 0 && !free) { GameAudio.Play(Sfx.Denied); return false; }
                GameAudio.Play(Sfx.Slash);
                PowerUpMoment(PowerUpFx.Kind.Slash, slashPowerUpName);

                // The blades swing whether or not anything was in the way. A slash that
                // visibly does nothing still reads as the power-up firing, where silence
                // reads as a broken button — and it spends the charge either way, so the
                // key cannot be used as a free "is anything falling?" probe.
                _cuts.Clear();
                // Deliberately free: a slash adds nothing to the pile and does not break the combo,
                // even though it clears the priority word without it being typed. The
                // spec assumed power-ups were absent from Text Mode and so says nothing
                // about them; this was decided, not overlooked. Charging for it is a
                // balance change, not a bug fix.
                int cut = spawner.SlashAll(_cuts);
                if (slash != null) slash.Play(_cuts);
                if (!free) SetSlashCharges(_slashCharges - 1);

                if (cut <= 0) return true;
                // Each cut word pays what typing it there and then would have: its
                // height bonus at the streak's current multiplier. It is a cleared word,
                // so it counts as one, but it neither builds nor breaks the streak.
                float mult = ComboMultiplier();
                int total = 0;
                for (int i = 0; i < _cuts.Count; i++)
                {
                    int points = WordPoints(mult, _cuts[i].Height01);
                    total += points;
                    _cleared++;
                    _runCleared++;
                    if (comboFx != null) comboFx.Points(_cuts[i].World, points);
                }
                AddScore(total);
                return true;
            }
            if (string.Equals(powerUp, turtlePowerUpName, StringComparison.Ordinal))
            {
                if (_turtleCharges <= 0 && !free) { GameAudio.Play(Sfx.Denied); return false; }
                if (!spawner.SlowAll()) { GameAudio.Play(Sfx.Denied); return false; }      // already slowed; keep the charge
                GameAudio.Play(Sfx.Turtle);
                PowerUpMoment(PowerUpFx.Kind.Turtle, turtlePowerUpName, () => spawner != null && spawner.Slowed);
                if (!free) SetTurtleCharges(_turtleCharges - 1);
                return true;
            }
            return false;
        }


        PowerUpFx _powerFx;

        /// <summary>The layer each power-up's big moment plays on, over the whole game.</summary>
        void BuildPowerUpFx()
        {
            if (spawner == null) return;
            var canvas = spawner.GetComponentInParent<Canvas>();
            if (canvas == null) return;
            _powerFx = PowerUpFx.Create((RectTransform)canvas.rootCanvas.transform,
                                        (RectTransform)spawner.transform,
                                        slash != null ? slash.transform as RectTransform : null,
                                        meter != null ? meter.transform as RectTransform : null);
        }

        void PowerUpMoment(PowerUpFx.Kind kind, string powerUp, Func<bool> lasting = null)
        {
            if (_powerFx == null) return;
            _powerFx.Play(kind, PowerUpAnchor(powerUp), lasting);
        }

        /// <summary>
        /// Where a power-up lives on screen: its key, or, with the power-up keys hidden,
        /// its pill in the corner. The charges fly to it and its big moment leaps from it.
        /// </summary>
        RectTransform PowerUpAnchor(string powerUp)
        {
            var key = keyboard != null ? keyboard.GetPowerUpRect(powerUp) : null;
            if (key != null) return key;
            Pill pill;
            return _powerPills.TryGetValue(powerUp, out pill) && pill != null ? pill.Box : null;
        }

        /// <summary>
        /// The power-up whose word is typed in full (either case), if it has a charge to
        /// spend; null otherwise. A falling word that starts the same way wins: "flame" does
        /// nothing while "flames" is still on its way down.
        /// </summary>
        string TypedPowerUp(string typed)
        {
            if (string.IsNullOrEmpty(typed)) return null;
            if (spawner != null && spawner.AnyActiveWordStartsWith(typed)) return null;
            foreach (var name in PowerUpNames())
                if (Offered(name) && string.Equals(typed, Word(name), StringComparison.OrdinalIgnoreCase))
                    return name;
            return null;
        }

        /// <summary>Whether the letters so far are on the way to a power-up's word.</summary>
        bool TypingPowerUp(string typed)
        {
            if (string.IsNullOrEmpty(typed)) return false;
            foreach (var name in PowerUpNames())
                if (Offered(name) && !string.IsNullOrEmpty(Word(name))
                    && Word(name).StartsWith(typed, StringComparison.OrdinalIgnoreCase))
                    return true;
            return false;
        }

        IEnumerable<string> PowerUpNames()
        {
            yield return firePowerUpName;
            yield return icePowerUpName;
            yield return slashPowerUpName;
            yield return turtlePowerUpName;
        }

        /// <summary>The word typed to use a power-up.</summary>
        IEnumerable<string> PowerUpWords()
        {
            foreach (var name in PowerUpNames())
            {
                var w = Word(name);
                if (!string.IsNullOrEmpty(w)) yield return w;
            }
        }

        /// <summary>
        /// The words for a level, one per line in Resources/(levelWordsPath)NN, 01 being
        /// level 1. Past the last list, the game goes round the lists from
        /// <c>levelWordsLoopFrom</c> on again. Null if there is no list for it.
        /// </summary>
        string[] LevelWords(int level)
        {
            if (string.IsNullOrEmpty(levelWordsPath)) return null;
            int count = 0;
            while (Resources.Load<TextAsset>(levelWordsPath + (count + 1).ToString("00")) != null) count++;
            if (count == 0) return null;
            int n = level;
            if (n > count)
            {
                int from = Mathf.Clamp(levelWordsLoopFrom, 1, count);
                n = from + (level - count - 1) % (count - from + 1);
            }
            var asset = Resources.Load<TextAsset>(levelWordsPath + n.ToString("00"));
            return asset != null ? asset.text.Split('\n') : null;
        }

        string Word(string powerUp)
        {
            if (powerUp == firePowerUpName) return fireWord;
            if (powerUp == icePowerUpName) return iceWord;
            if (powerUp == slashPowerUpName) return slashWord;
            if (powerUp == turtlePowerUpName) return turtleWord;
            return null;
        }

        int Charges(string powerUp)
        {
            if (powerUp == firePowerUpName) return _fireCharges;
            if (powerUp == icePowerUpName) return _iceCharges;
            if (powerUp == slashPowerUpName) return _slashCharges;
            if (powerUp == turtlePowerUpName) return _turtleCharges;
            return 0;
        }

        // ------------------------------------------------------------------ power-up demo

        const string DemoDoneKey = "PowerUpDemoDone";
        PowerUpCoach _coach;
        int _demoStep = -1;     // into DemoOrder; DemoOrder.Length is the "all set" card; -1 is off
        bool _demoAwaiting;     // a card is up, waiting for its word
        bool _demoDue;          // the card for _demoStep has yet to be shown
        float _demoWait;        // after a use, until the next card
        // The game screen's layers as they were before the walkthrough moved some up.
        readonly List<Transform> _demoOrder = new List<Transform>();

        bool DemoActive { get { return _demoStep >= 0; } }

        /// <summary>The four the demo walks through, in order. Flame last: it needs a pile.</summary>
        string[] DemoOrder
        {
            get { return new[] { icePowerUpName, turtlePowerUpName, slashPowerUpName, firePowerUpName }; }
        }

        /// <summary>
        /// Whether typing this power-up's word would use it: it has a charge, or, during
        /// the demo, it is the one the card is asking for (and only that one).
        /// </summary>
        bool Offered(string powerUp)
        {
            if (!DemoActive) return Charges(powerUp) > 0;
            var order = DemoOrder;
            return _demoAwaiting && _demoStep < order.Length && powerUp == order[_demoStep];
        }

        /// <summary>
        /// The first game only: before level 1 counts, a card asks for each power-up's
        /// word in turn, so the player sees what each one does. Words fall at level 1's
        /// pace; missing them costs nothing, uses are free and nothing is scored. It cannot
        /// be skipped or closed: each card goes only when its word is typed, and the last
        /// one with Play, after which the run starts afresh.
        /// </summary>
        void BeginDemo()
        {
            if (spawner == null) return;
            var area = spawner.transform;
            var canvasRoot = area.parent as RectTransform;
            if (canvasRoot == null) return;
            var look = SettingsModal.Look.Default;
            look.card = cardSprite;
            look.ribbon = cardRibbonSprite;
            _coach = PowerUpCoach.Create(canvasRoot, look,
                                         buffer != null ? (RectTransform)buffer.transform : null);
            _coach.ButtonPressed += EndDemo;
            // The modal's dim covers the whole game screen. Over it: the keyboard and the
            // typed letters (the player types on them), the falling words (what they are
            // meant to be watching) and the modal's button. Only for the walkthrough:
            // EndDemo puts every layer back where it was.
            _demoOrder.Clear();
            for (int i = 0; i < canvasRoot.childCount; i++)
            {
                var child = canvasRoot.GetChild(i);
                if (child != _coach.Root && child != _coach.TopLayer) _demoOrder.Add(child);
            }
            _coach.Root.SetAsLastSibling();
            if (buffer != null && buffer.transform.parent == canvasRoot) buffer.transform.SetAsLastSibling();
            if (keyboard != null && keyboard.transform.parent == canvasRoot)
            {
                keyboard.transform.SetAsLastSibling();
                // The key-press effects stay over the keys.
                var keyFx = canvasRoot.Find("KeyFxLayer");
                if (keyFx != null) keyFx.SetAsLastSibling();
            }
            area.SetAsLastSibling();
            _coach.TopLayer.SetAsLastSibling();
            // Level 1's words, falling gently: the player is reading cards, not racing.
            // Restart at the end puts level 1's own pace back.
            var t = SetupFor(1);
            spawner.ApplyDifficulty(demoFallSeconds, demoSpawnSeconds, t.maxWords, t.minTier, t.maxTier,
                                    t.caseStyle, t.caseChance, 1f, 0f, 0f);
            _demoStep = 0;
            _demoDue = true;
            _demoWait = 0f;
        }

        void ShowDemoStep()
        {
            var order = DemoOrder;
            if (_demoStep >= order.Length)
            {
                _demoAwaiting = false;
                _coach.Show("ALL SET!", "", null, "", Color.white,
                            "Type a power-up's word whenever you need it. The pills at the top " +
                            "show how many you have.", true);
                return;
            }

            string name = order[_demoStep];
            // Flame burns the pile of missed words, so it is given a few to burn.
            if (name == firePowerUpName)
            {
                _room = Mathf.Max(1, pileLimit - 3);
                PushPile();
            }
            var icon = PowerUpColors.Icon(name);
            if (icon == null && name == slashPowerUpName) icon = UiFactory.ClawSlash();
            _demoAwaiting = true;
            _coach.Show("POWER-UPS", (_demoStep + 1) + " of " + order.Length, icon,
                        (Word(name) ?? name).ToUpperInvariant(), PowerUpColors.For(name),
                        DemoText(name), false);
        }

        string DemoText(string powerUp)
        {
            if (powerUp == icePowerUpName) return "Freezes every falling word for a few seconds.";
            if (powerUp == turtlePowerUpName) return "Makes the words fall slowly for a while.";
            if (powerUp == slashPowerUpName) return "Cuts every word on screen at once.";
            if (powerUp == firePowerUpName) return "Burns away your pile of missed words.";
            return "";
        }

        /// <summary>The card's word was typed and the power-up fired.</summary>
        void DemoUsed()
        {
            _demoAwaiting = false;
            _coach.Hide();
            // Long enough to watch its moment play out before the next card.
            _demoWait = 2.4f;
            _demoStep++;
            _demoDue = true;
        }

        void StepDemo(float dt)
        {
            if (_coach != null) _coach.Step(dt);
            if (_demoAwaiting) return;
            _demoWait -= dt;
            if (_demoWait > 0f) return;
            if (!_demoDue) return;      // the "all set" card waits for Play
            // Freeze, Slow and Slash need words on screen to show what they do; Flame
            // works on the pile, so it does not wait.
            var order = DemoOrder;
            bool wantsWords = _demoStep < order.Length && order[_demoStep] != firePowerUpName;
            if (wantsWords && spawner != null && !spawner.AnyTypeable) return;
            _demoDue = false;
            ShowDemoStep();
        }

        /// <summary>Play on the last card: never shown again, and the real run starts.</summary>
        void EndDemo()
        {
            if (!DemoActive) return;
            PlayerPrefs.SetInt(DemoDoneKey, 1);
            PlayerPrefs.Save();
            _demoStep = -1;
            _demoAwaiting = false;
            if (_coach != null) { _coach.Destroy(); _coach = null; }
            for (int i = 0; i < _demoOrder.Count; i++)
                if (_demoOrder[i] != null) _demoOrder[i].SetSiblingIndex(i);
            _demoOrder.Clear();
            if (_powerFx != null) _powerFx.Clear();
            Restart();
        }

        void StartRun()
        {
            _state = State.Playing;
            _startCountdown = startDelay;
            if (spawner != null) spawner.Running = startDelay <= 0f;
        }

        /// <summary>Single entry point for every character, from any input source.</summary>
        KeySound _keySound;

        public void HandleChar(char c)
        {
            if (_state != State.Playing || buffer == null || SettingsModal.IsOpen || PowerUpInfoModal.IsOpen) return;
            // Either case now: the case is part of the word, so a capital is a real
            // keystroke rather than something to normalise away.
            if ((c < 'a' || c > 'z') && (c < 'A' || c > 'Z')) return;

            if (animal != null) animal.Flip();
            if (keyboard != null) keyboard.PlayPress(c);
            GameAudio.PlayKey(_keySound, false);
            _keystrokes++;
            _runKeystrokes++;
            buffer.Append(c);

            ClearInfo cleared;
            if (spawner != null && spawner.TryClear(buffer.Value, out cleared))
            {
                OnWordCleared(cleared);
                buffer.Clear();
            }
            else if (TypedPowerUp(buffer.Value) != null)
            {
                // A power-up's word typed in full uses it, the way its key used to.
                string powerUp = TypedPowerUp(buffer.Value);
                buffer.Clear();
                if (UsePowerUp(powerUp) && DemoActive) DemoUsed();
            }
            else
            {
                // Counted wrong whether or not the buffer is set to clear itself, so the
                // accuracy on the level card does not change meaning with a tunable.
                // Letters on the way to a power-up's word are not wrong.
                bool dead = spawner != null && buffer.Value.Length > 0
                            && !spawner.AnyActiveWordStartsWith(buffer.Value)
                            && !TypingPowerUp(buffer.Value);
                if (dead)
                {
                    _wrongKeys++;
                    _runWrongKeys++;
                    GameAudio.Play(Sfx.Wrong);
                    BreakCombo();       // the spec breaks the combo on incorrect input
                    if (wrongKey == WrongKeyBehaviour.ResetWord || autoClearOnDeadBuffer)
                        buffer.Reject();    // flashes, shakes and drops the letters
                    else
                        buffer.Wobble();    // the wrong letter stays, and shakes
                }
            }

            // After the clearing, not before: the board should light up the letters that
            // are still standing, which is only known once this keystroke has settled.
            if (spawner != null) spawner.SetTypedPrefix(buffer.Value);
        }

        public void HandleBackspace()
        {
            if (_state != State.Playing || buffer == null || SettingsModal.IsOpen || PowerUpInfoModal.IsOpen) return;
            if (animal != null) animal.Flip();
            if (keyboard != null) keyboard.PlayBackspacePress();
            GameAudio.PlayKey(_keySound, true);
            buffer.Backspace();
            if (spawner != null) spawner.SetTypedPrefix(buffer.Value);
        }

        void OnWordCleared(ClearInfo info)
        {
            _cleared++;
            _runCleared++;

            // Out of order: the word was not the one marked to clear. It adds a sheet to
            // the pile and costs the combo, and scores nothing — clearing the wrong word should not pay.
            // Never happens under the default policy, where any word may be cleared.
            if (!info.WasPriority)
            {
                BreakCombo();
                AddToPile();
                return;
            }

            float before = ComboMultiplier();
            _combo++;
            _comboTimer = comboWindow;
            float multiplier = ComboMultiplier();
            // The word's chime climbs a little with the streak; a bigger multiplier adds a run.
            GameAudio.Play(Sfx.Word, 1f, 1f + Mathf.Min(_combo - 1, 10) * 0.025f);
            if (multiplier > before) GameAudio.Play(Sfx.ComboUp, 0.8f);
            if (multiplier > before && _aura != null) _aura.Flare();
            // Every 15th in a row takes a sheet off the pile, if there is one.
            bool bonus = pileBonusEvery > 0 && _combo % pileBonusEvery == 0 && TakeFromPile();

            // Typed early and typed accurately both pay: height rewards reacting to a word
            // near the top, the combo rewards not dropping any.
            int points = WordPoints(multiplier, info.Height01);

            // Before AddScore: reaching the goal there puts the level card up, and the
            // points that got there should still be seen going in.
            if (comboFx != null)
            {
                float heat = comboMax > 1f ? Mathf.Clamp01((multiplier - 1f) / (comboMax - 1f)) : 0f;
                comboFx.Cleared(info.WorldPos, points, _combo, heat, multiplier > before, multiplier);
                if (bonus && meter != null)
                {
                    var mrt = (RectTransform)meter.transform;
                    comboFx.PileBonus(mrt.TransformPoint(mrt.rect.center));
                }
            }
            AddScore(points);

            // The charge is NOT banked here. WordSpawner raises OrbArrived as a coloured
            // word is cleared, and the count moves as its picture lands on the pill.
        }

        void AddToPile()
        {
            _room = Mathf.Max(0, _room - 1);
            PushPile();
            if (_room > 0) return;
            // A Save Point in the bank: offer it before the run ends.
            if (_saveRoot != null && (Progress.UnlimitedSavePoints || Progress.Banked(savePointName) > 0 || AdContinue))
                OfferSavePoint();
            else GameOver();
        }

        // ------------------------------------------------------------------ save point

        void OfferSavePoint()
        {
            _state = State.SavePrompt;
            if (_powerFx != null) _powerFx.Clear();
            if (spawner != null) { spawner.Running = false; spawner.SetTypedPrefix(""); }
            if (buffer != null) buffer.Clear();
            BreakCombo();
            int have = Progress.Banked(savePointName);
            bool unlimited = Progress.UnlimitedSavePoints;
            if (_saveHave != null)
                _saveHave.text = unlimited ? "You have " + Infinity() : "You have " + have.ToString("N0");
            if (_saveText != null)
                _saveText.text = unlimited || have > 0 ? "Use a Save Point to carry on with the limit reset."
                                                       : "Watch a short ad to carry on with the limit reset.";
            // Continue when there is a Save Point, the ad under it; with none, the ad in its place.
            bool canUse = unlimited || have > 0;
            if (_saveUse != null) _saveUse.gameObject.SetActive(canUse);
            if (_saveAd != null) _saveAd.gameObject.SetActive(canUse && AdContinue);
            if (_saveAdInstead != null) _saveAdInstead.gameObject.SetActive(!canUse && AdContinue);
            if (_overRoot != null) _overRoot.gameObject.SetActive(false);
            _saveRoot.gameObject.SetActive(true);
            if (gameOverPanel != null) gameOverPanel.gameObject.SetActive(true);
            _saveAge = 0f;
            StepSavePrompt(0f);
        }

        /// <summary>
        /// Spends a Save Point and carries the run on where it stopped: same level, same
        /// score, the screen cleared of words and the pile reset.
        /// </summary>
        void UseSavePoint()
        {
            if (_state != State.SavePrompt) return;
            // Unlimited: nothing is taken from the bank.
            if (!Progress.UnlimitedSavePoints)
            {
                int have = Progress.Banked(savePointName);
                if (have <= 0) return;
                Progress.SetBanked(savePointName, have - 1);
            }
            UpdateSavePoints();
            ContinueRun();
        }

        /// <summary>
        /// Whether the Keep going? card offers an ad: none is needed with unlimited Save
        /// Points, one must be there to show, and only so many are allowed a game.
        /// </summary>
        bool AdContinue
        {
            get { return !Progress.UnlimitedSavePoints && RewardedAds.Available && _adContinues < adContinuesPerGame; }
        }

        /// <summary>An ad; watched to the end, the run carries on as a Save Point would carry it.</summary>
        void WatchAdToContinue()
        {
            if (_state != State.SavePrompt || !AdContinue) return;
            var canvas = gameOverPanel != null ? gameOverPanel.GetComponentInParent<Canvas>() : null;
            if (canvas == null) return;
            RewardedAds.Show((RectTransform)canvas.rootCanvas.transform, delegate (bool watched)
            {
                if (!watched || _state != State.SavePrompt) return;
                _adContinues++;
                ContinueRun();
            });
        }

        /// <summary>The run carries on where it stopped: same level, same score, the screen
        /// cleared of words and the pile reset.</summary>
        void ContinueRun()
        {
            GameAudio.Play(Sfx.SavePoint);

            if (gameOverPanel != null) gameOverPanel.gameObject.SetActive(false);
            if (slash != null) slash.StopAll();
            if (buffer != null) buffer.Clear();
            if (spawner != null) { spawner.SetTypedPrefix(""); spawner.ResetAll(); }
            if (meter != null) meter.ResetMeter();
            _room = Mathf.Max(1, pileLimit);
            PushPile();
            if (keyboard != null) keyboard.SetShift(false);
            StartRun();
        }

        void DeclineSavePoint()
        {
            if (_state != State.SavePrompt) return;
            if (_saveRoot != null) _saveRoot.gameObject.SetActive(false);
            if (_overRoot != null) _overRoot.gameObject.SetActive(true);
            GameOver();
        }

        /// <summary>True when a sheet actually came off the pile, rather than it being empty.</summary>
        bool TakeFromPile()
        {
            if (_room >= pileLimit) return false;
            _room++;
            PushPile();
            return true;
        }

        /// <summary>
        /// Runs the streak's clock down and breaks it at zero. Paused while nothing can be
        /// typed -- between spawns, say -- since a streak cannot be kept up then.
        /// </summary>
        void TickCombo()
        {
            bool timed = comboWindow > 0f;
            if (_combo > 0 && timed && (spawner == null || spawner.AnyTypeable))
            {
                _comboTimer -= Time.deltaTime;
                if (_comboTimer <= 0f) BreakCombo();
            }
            if (comboFx != null)
                comboFx.SetTimer(_combo <= 0 ? 0f : timed ? _comboTimer / comboWindow : 1f);
        }

        /// <summary>The combo at which the multiplier tops out: where the aura is at its fullest.</summary>
        int ComboAtMax()
        {
            if (comboStep <= 0 || comboBonus <= 0f) return 1;
            return Mathf.Max(1, Mathf.CeilToInt((comboMax - 1f) / comboBonus) * comboStep);
        }

        void BreakCombo()
        {
            if (_combo > 0 && comboFx != null) comboFx.Broke();
            if (_combo >= 5) GameAudio.Play(Sfx.ComboBreak);
            _combo = 0;
        }

        void PushPile()
        {
            if (meter != null) meter.SetRoom(_room, pileLimit);
        }

        /// <summary>A cleared word's score: base, height bonus, then the streak.</summary>
        int WordPoints(float multiplier, float height01)
        {
            return Mathf.RoundToInt(scorePerWord * multiplier * (1f + heightBonus * height01));
        }

        float ComboMultiplier()
        {
            if (comboStep <= 0) return 1f;
            return Mathf.Min(comboMax, 1f + (_combo / comboStep) * comboBonus);
        }

        /// <summary>
        /// The only place score moves. Level progress rides on the same call, so a level
        /// cannot be advanced past without the score that earned it being counted.
        /// </summary>
        void AddScore(int points)
        {
            // Nothing scored in the demo: no coins, and no level ending half way through it.
            if (points <= 0 || DemoActive) return;
            _score += points;
            _levelScore += points;
            PayCoins();
            UpdateHud();
            if (_state == State.Playing && _goal > 0 && _levelScore >= _goal) FinishLevel();
        }

        /// <summary>
        /// The score pays out in coins as it grows, one for every <c>pointsPerCoin</c>
        /// points: each lands in the bank straight away and the coins box in the corner
        /// counts it in with a little pop. Nothing is left to pay at the end of the run.
        /// </summary>

        void PayCoins()
        {
            var shop = ShopCatalog.Load();
            int perCoin = shop != null ? Mathf.Max(1, shop.pointsPerCoin) : 84;
            int earned = _score / perCoin;
            if (earned <= _coinsPaid) return;
            int gain = CoinsEarned(earned - _coinsPaid);
            Progress.AddCoins(gain);
            _runCoins += gain;
            GameAudio.Play(Sfx.Coin, 0.8f);
            _coinsPaid = earned;
            UpdateCoins();
            _coinPop = 0f;
        }

        /// <summary>Coins earned in play: twice as many once Double Coins is bought.</summary>
        static int CoinsEarned(int coins) { return Progress.DoubleCoins ? coins * 2 : coins; }

        void UpdateCoins()
        {
            if (_coinsLabel == null) return;
            _coinsLabel.text = Progress.Coins.ToString("N0");
            FitPill(_coins);
        }

        /// <summary>The coins box swells a little and settles each time a coin comes in.</summary>
        void StepCoinPop(float dt)
        {
            if (_coinsBox == null || _coinPop > 1f) return;
            _coinPop += dt / 0.3f;
            float k = Mathf.Clamp01(_coinPop);
            float s = 1f + hudCoinsPop * Mathf.Sin(k * Mathf.PI) * (1f - k * 0.3f);
            _coinsBox.localScale = new Vector3(s, s, 1f);
        }

        /// <summary>
        /// A coloured word was cleared at <paramref name="from"/>: its charge is banked at
        /// once (it can be spent straight away), and its picture flies from the word to its
        /// pill. The pill's count, pop, ripple and "+1" wait for it to land, so the player
        /// sees where the new one came from.
        /// </summary>
        void OnOrbArrived(WordVariant variant, Vector3 from)
        {
            string powerUp = variant == WordVariant.Blue ? icePowerUpName
                           : variant == WordVariant.Red ? firePowerUpName
                           : variant == WordVariant.Purple ? slashPowerUpName
                           : variant == WordVariant.Green ? turtlePowerUpName : null;
            if (powerUp == null) return;

            var target = PowerUpAnchor(powerUp);
            bool fly = _powerFx != null && target != null;
            if (fly) _inFlight[powerUp] = Flying(powerUp) + 1;

            if (variant == WordVariant.Blue) SetIceCharges(_iceCharges + 1);
            else if (variant == WordVariant.Red) SetFireCharges(_fireCharges + 1);
            else if (variant == WordVariant.Purple) SetSlashCharges(_slashCharges + 1);
            else SetTurtleCharges(_turtleCharges + 1);

            if (!fly)
            {
                GameAudio.Play(Sfx.Orb);
                if (spawner != null) spawner.ChargeLanded(variant);
                return;
            }
            var icon = target.Find("Icon") as RectTransform;
            string name = powerUp;
            var v = variant;
            _powerFx.Gain(PowerUpColors.Icon(powerUp), PowerUpColors.For(powerUp), from,
                          icon != null ? icon : target, delegate (bool landed)
            {
                _inFlight[name] = Mathf.Max(0, Flying(name) - 1);
                ShowCharges(name, ChargesOf(name));
                if (!landed) return;        // cut short (the level ended): just the count
                GameAudio.Play(Sfx.Orb);
                if (spawner != null) spawner.ChargeLanded(v);
                _pillPop[name] = 0f;
            });
        }

        /// <summary>Charges earned whose picture is still on its way to the pill.</summary>
        readonly Dictionary<string, int> _inFlight = new Dictionary<string, int>();
        readonly Dictionary<string, float> _pillPop = new Dictionary<string, float>();
        readonly List<string> _popping = new List<string>();

        int Flying(string powerUp)
        {
            int n;
            return _inFlight.TryGetValue(powerUp, out n) ? n : 0;
        }

        int ChargesOf(string powerUp)
        {
            if (powerUp == firePowerUpName) return _fireCharges;
            if (powerUp == icePowerUpName) return _iceCharges;
            if (powerUp == slashPowerUpName) return _slashCharges;
            if (powerUp == turtlePowerUpName) return _turtleCharges;
            return 0;
        }

        [Tooltip("How much a power-up's pill swells as a new charge lands in it.")]
        [SerializeField, Range(0f, 0.6f)] float hudChargePop = 0.32f;

        /// <summary>A pill swells and settles as a charge lands in it.</summary>
        void StepPillPops(float dt)
        {
            if (_pillPop.Count == 0) return;
            _popping.Clear();
            foreach (var k in _pillPop.Keys) _popping.Add(k);
            foreach (var k in _popping)
            {
                float age = _pillPop[k] + dt / 0.38f;
                Pill pill;
                if (_powerPills.TryGetValue(k, out pill) && pill != null && pill.Box != null)
                {
                    float t = Mathf.Clamp01(age);
                    float s = 1f + hudChargePop * Mathf.Sin(t * Mathf.PI) * (1f - t * 0.35f);
                    pill.Box.localScale = new Vector3(s, s, 1f);
                }
                if (age >= 1f) _pillPop.Remove(k); else _pillPop[k] = age;
            }
        }

        void SetFireCharges(int n)
        {
            _fireCharges = Mathf.Max(0, n);
            SpendBank(firePowerUpName, _fireCharges);
            if (keyboard != null) keyboard.SetPowerUpCharges(firePowerUpName, _fireCharges);
            ShowCharges(firePowerUpName, _fireCharges);
        }

        void SetIceCharges(int n)
        {
            _iceCharges = Mathf.Max(0, n);
            SpendBank(icePowerUpName, _iceCharges);
            if (keyboard != null) keyboard.SetPowerUpCharges(icePowerUpName, _iceCharges);
            ShowCharges(icePowerUpName, _iceCharges);
        }

        void SetSlashCharges(int n)
        {
            _slashCharges = Mathf.Max(0, n);
            SpendBank(slashPowerUpName, _slashCharges);
            if (keyboard != null) keyboard.SetPowerUpCharges(slashPowerUpName, _slashCharges);
            ShowCharges(slashPowerUpName, _slashCharges);
        }

        void SetTurtleCharges(int n)
        {
            _turtleCharges = Mathf.Max(0, n);
            SpendBank(turtlePowerUpName, _turtleCharges);
            if (keyboard != null) keyboard.SetPowerUpCharges(turtlePowerUpName, _turtleCharges);
            ShowCharges(turtlePowerUpName, _turtleCharges);
        }

        /// <summary>
        /// Stocks all four keys. SetPowerUpCharges also drives each key's interactable
        /// state, so this is the only place a run's keys need enabling.
        /// </summary>
        void SetAllCharges()
        {
            // Charges bought in the shop ride on top of the free ones.
            SetFireCharges(startingFireCharges + Progress.Banked(firePowerUpName));
            SetIceCharges(startingIceCharges + Progress.Banked(icePowerUpName));
            SetSlashCharges(startingSlashCharges + Progress.Banked(slashPowerUpName));
            SetTurtleCharges(startingTurtleCharges + Progress.Banked(turtlePowerUpName));
        }

        /// <summary>
        /// Bought charges are the last spent: the bank only shrinks once a key's count
        /// drops below it, so a run that never dips into them keeps them for the next.
        /// </summary>
        static void SpendBank(string powerUp, int charges)
        {
            int bank = Progress.Banked(powerUp);
            if (bank > charges) Progress.SetBanked(powerUp, charges);
        }

        void OnWordReachedFloor(FallingWord w)
        {
            if (_state != State.Playing || meter == null) return;
            // The demo cannot be lost: a missed word just falls away.
            if (DemoActive) { GameAudio.Play(Sfx.Drop); return; }
            _dropped++;
            GameAudio.Play(Sfx.Drop);
            BreakCombo();        // the whole point of a combo is that a drop costs it
            AddToPile();
        }

        void GameOver()
        {
            _state = State.GameOver;
            if (_powerFx != null) _powerFx.Clear();
            GameAudio.Play(Sfx.GameOver);
            if (spawner != null) spawner.Running = false;
            SaveBestLevel(_level);

            int acc = _runKeystrokes > 0
                ? Mathf.RoundToInt(100f * (_runKeystrokes - _runWrongKeys) / _runKeystrokes) : 100;
            if (_overCleared != null)
                _overCleared.text = _runCleared.ToString("N0") + Unit(_runCleared == 1 ? "word" : "words");
            if (_overAccuracy != null)
            {
                _overAccuracy.text = acc + "%";
                _overAccuracy.color = AccuracyColor(acc);
            }
            if (_overScore != null) _overScore.text = _score.ToString("N0") + Unit("pts");
            if (_overBest != null) _overBest.text = "Level " + BestLevel();
            ShowRunCoins();

            if (_saveRoot != null) _saveRoot.gameObject.SetActive(false);
            if (_overRoot != null) _overRoot.gameObject.SetActive(true);
            if (gameOverPanel != null) gameOverPanel.gameObject.SetActive(true);
            _overAge = 0f;
            if (_overRoot != null) StepGameOver(0f);
            InstallTracking.GameEnded();
        }

        /// <summary>The game over card's coin row, and its ad button while the coins can be doubled.</summary>
        void ShowRunCoins()
        {
            if (_overCoins != null)
                _overCoins.text = "+" + _runCoins.ToString("N0") + (_runCoins == 1 ? " coin" : " coins") + " this game";
            if (_overDouble != null)
            {
                // Once used it stays, greyed, saying so, rather than leaving a gap.
                _overDouble.gameObject.SetActive((RewardedAds.Available || _runCoinsDoubled) && _runCoins > 0);
                _overDouble.interactable = !_runCoinsDoubled;
                var label = _overDouble.GetComponentInChildren<TMP_Text>();
                if (label != null) label.text = _runCoinsDoubled ? "Doubled!" : "Double coins";
            }
        }

        /// <summary>Plays an ad; watched to the end, the coins this game earned are paid again.</summary>
        void DoubleRunCoins()
        {
            if (_runCoinsDoubled || _runCoins <= 0) return;
            var canvas = gameOverPanel != null ? gameOverPanel.GetComponentInParent<Canvas>() : null;
            if (canvas == null) return;
            RewardedAds.Show((RectTransform)canvas.rootCanvas.transform, delegate (bool watched)
            {
                if (!watched || _runCoinsDoubled) return;
                Progress.AddCoins(_runCoins);
                _runCoins *= 2;
                _runCoinsDoubled = true;
                GameAudio.Play(Sfx.Coin);
                UpdateCoins();
                _coinPop = 0f;
                ShowRunCoins();
            });
        }

        void ResetRunTallies()
        {
            _runCleared = _runKeystrokes = _runWrongKeys = 0;
        }

        /// <summary>The highest level ever reached, across runs and sessions.</summary>
        static int BestLevel()
        {
            return Mathf.Max(1, PlayerPrefs.GetInt(BestLevelKey, 1));
        }

        static void SaveBestLevel(int level)
        {
            if (level <= BestLevel()) return;
            PlayerPrefs.SetInt(BestLevelKey, level);
            PlayerPrefs.Save();
        }

        void GoHome()
        {
            // Loading by name only works for a scene in Build Settings; say so rather
            // than fail silently.
            if (!Application.CanStreamedLevelBeLoaded(homeSceneName))
            {
                Debug.LogError("[PawType] Scene \"" + homeSceneName + "\" is not in Build Settings.");
                return;
            }
            SceneManager.LoadScene(homeSceneName);
        }

        public void Restart()
        {
            if (levelCardPanel != null) levelCardPanel.gameObject.SetActive(false);
            if (meter != null) meter.ResetMeter();
            if (slash != null) slash.StopAll();
            if (buffer != null) buffer.Clear();
            if (spawner != null) { spawner.SetTypedPrefix(""); spawner.ResetAll(); }
            if (animal != null) animal.ResetFacing();
            if (_powerFx != null) _powerFx.CancelGains();   // none left flying into the new run
            SetAllCharges();
            if (_saveRoot != null) _saveRoot.gameObject.SetActive(false);
            if (gameOverPanel != null) gameOverPanel.gameObject.SetActive(false);
            _score = 0;
            _coinsPaid = 0;
            _adContinues = 0;
            _runCoins = 0;
            _runCoinsDoubled = false;
            ResetRunTallies();
            BeginLevel(1);
            StartRun();
        }

        /// <summary>
        /// Reads a level's settings, extrapolating past the end of the authored table so
        /// a good run never reaches a level that does not exist.
        /// </summary>
        LevelSetup SetupFor(int level)
        {
            if (levels == null || levels.Length == 0)
            {
                return new LevelSetup
                {
                    goal = 500, fallSeconds = 7f, spawnInterval = 2.4f, maxWords = 3,
                    minTier = 0, maxTier = 0, caseStyle = CaseStyle.Lower, caseChance = 0f,
                    slowWeight = 0.7f, normalWeight = 0.3f, fastWeight = 0f
                };
            }

            if (level <= levels.Length) return levels[level - 1];

            // A struct, so this is a copy and the authored last row is not written over.
            // Only the numbers extrapolate. Word length and casing stay at the level-25
            // rules, because the spec's level 26+ ideas — apostrophes, hyphens, digits —
            // are explicitly not approved and must not appear by accident.
            LevelSetup t = levels[levels.Length - 1];
            int extra = level - levels.Length;
            t.goal += 150 * extra;
            t.fallSeconds = Mathf.Max(2.6f, t.fallSeconds - 0.08f * extra);
            t.spawnInterval = Mathf.Max(1.1f, t.spawnInterval - 0.02f * extra);
            // Drifts towards the spec's 40+ weighting of 10 / 25 / 65.
            float k = Mathf.Clamp01(extra / 15f);
            t.slowWeight = Mathf.Lerp(t.slowWeight, 0.10f, k);
            t.normalWeight = Mathf.Lerp(t.normalWeight, 0.25f, k);
            t.fastWeight = Mathf.Lerp(t.fastWeight, 0.65f, k);
            return t;
        }

        /// <summary>
        /// Puts the board into a level: pushes its difficulty, clears the meter and the
        /// per-level tallies. Does not start the run — callers do, so this is equally
        /// usable from a fresh start and from a level-up.
        /// </summary>
        void BeginLevel(int level)
        {
            _level = Mathf.Max(1, level);
            SaveBestLevel(_level);
            var t = SetupFor(_level);
            _goal = t.goal;
            _levelScore = 0;
            _combo = 0;
            // A new level starts a new streak without the old one visibly breaking.
            if (comboFx != null) comboFx.ResetCombo();
            _cleared = _dropped = _keystrokes = _wrongKeys = 0;

            if (spawner != null)
            {
                spawner.ApplyDifficulty(t.fallSeconds, t.spawnInterval, t.maxWords,
                                        t.minTier, t.maxTier, t.caseStyle, t.caseChance,
                                        t.slowWeight, t.normalWeight, t.fastWeight);
                // The level's own words, if it has a list; the tier banks otherwise.
                spawner.SetReserved(PowerUpWords());
                var words = LevelWords(_level);
                if (words != null) spawner.SetWords(words);
            }
            // Completing a level resets the pile, and so does starting one.
            _room = Mathf.Max(1, pileLimit);
            if (meter != null) meter.ResetMeter();
            PushPile();
            if (keyboard != null) keyboard.SetShift(false);
            UpdateHud();
        }

        void FinishLevel()
        {
            _state = State.LevelUp;
            if (_powerFx != null) _powerFx.Clear();
            GameAudio.Play(Sfx.LevelClear);
            if (spawner != null) spawner.Running = false;
            if (buffer != null) buffer.Clear();
            if (spawner != null) spawner.SetTypedPrefix("");

            if (_cardTitle != null) _cardTitle.text = "LEVEL " + _level + " CLEAR!";
            var next = SetupFor(_level + 1);
            int acc = _keystrokes > 0
                ? Mathf.RoundToInt(100f * (_keystrokes - _wrongKeys) / _keystrokes) : 100;
            if (_statCleared != null)
                _statCleared.text = _cleared.ToString("N0") + Unit(_cleared == 1 ? "word" : "words");
            if (_statAccuracy != null)
            {
                _statAccuracy.text = acc + "%";
                _statAccuracy.color = AccuracyColor(acc);
            }
            if (_statScore != null) _statScore.text = _levelScore.ToString("N0") + Unit("pts");
            if (_nextLevel != null) _nextLevel.text = "Level " + (_level + 1);

            // Clearing a level pays: its number times the bonus, and the first time a
            // milestone level is ever cleared, the milestone's coins on top.
            int bonus = CoinsEarned(Mathf.Max(0, levelBonusPerLevel) * _level);
            int milestone = 0;
            if (milestoneEvery > 0 && _level % milestoneEvery == 0 && _level <= milestoneLast
                && _level > Progress.MilestonePaid)
            {
                milestone = CoinsEarned(milestoneCoins);
                Progress.SetMilestonePaid(_level);
            }
            if (bonus + milestone > 0)
            {
                Progress.AddCoins(bonus + milestone);
                _runCoins += bonus + milestone;
                GameAudio.Play(Sfx.Coin, 0.8f);
                UpdateCoins();
                _coinPop = 0f;
            }

            if (_cardNote != null)
            {
                string coins = bonus > 0
                    ? "<color=#" + ColorUtility.ToHtmlStringRGB(CardArt.CoinTextColor) + "><b>+" + bonus.ToString("N0") + " coins</b></color>"
                    : "";
                if (milestone > 0)
                    coins += (coins.Length > 0 ? "  \u00b7  " : "") + "<b>+" + milestone.ToString("N0") +
                             " for clearing level " + _level + "!</b>";
                // The one change the player cannot see coming by looking at the board.
                string note = "";
                if (next.caseStyle != SetupFor(_level).caseStyle && next.caseChance > 0f)
                    note = next.caseStyle == CaseStyle.Capital
                        ? "Some words now start with a capital."
                        : "Some words now mix upper and lower case.";
                _cardNote.text = coins + (coins.Length > 0 && note.Length > 0 ? "\n" : "") + note;
            }
            _cardAge = 0f;
            if (_cardRoot != null) StepLevelCard(0f);
            if (levelCardPanel != null) levelCardPanel.gameObject.SetActive(true);
        }

        void NextLevel()
        {
            if (levelCardPanel != null) levelCardPanel.gameObject.SetActive(false);
            if (spawner != null) spawner.ResetAll();
            if (buffer != null) buffer.Clear();
            BeginLevel(_level + 1);
            StartRun();
        }

        void UpdateHud()
        {
            // Just the numbers: the captions are their own labels, and the points still
            // needed this level are on the GOAL bar.
            if (_scoreLabel != null)
            {
                _scoreLabel.text = _score.ToString("N0");
                UiFactory.FitWidth(_scoreLabel, hudScoreSize, hudScoreSize * 0.4f);
            }
            if (_levelLabel != null)
            {
                _levelLabel.text = _level.ToString();
                UiFactory.FitWidth(_levelLabel, hudLevelSize, hudLevelSize * 0.4f);
            }
            if (goalMeter != null) goalMeter.SetProgress(_levelScore, _goal);
        }

        /// <summary>One count on a cream pill: its box, its words, and how wide it wants to be.</summary>
        class Pill
        {
            public RectTransform Box;
            public TMP_Text Label;
            public float Height, Wants;
            public RectTransform Timer, TimerFill;   // a power-up that lasts: how long is left
        }

        /// <summary>
        /// Where the top row of pills goes: hudPillsAt, lowered below a notch or Dynamic
        /// Island so nothing sits under it. LVL, SCORE and COMBO move down with it.
        /// </summary>
        Vector2 PillsAt
        {
            get
            {
                var parent = PillParent;
                var canvas = parent != null ? parent.GetComponentInParent<Canvas>() : null;
                float top = canvas != null ? SafeArea.Top((RectTransform)canvas.rootCanvas.transform) : 0f;
                return hudPillsAt - new Vector2(0f, top);
            }
        }

        RectTransform PillParent
        {
            get
            {
                return hudButtons != null ? hudButtons.parent as RectTransform
                     : scorePanel != null ? scorePanel.parent as RectTransform : null;
            }
        }

        /// <summary>
        /// The coins in the bank, top right beside Settings, on the same cream pill as the
        /// home screen's. Under Settings, a column: the Save Points in the bank, then the
        /// four power-ups' charges.
        /// </summary>
        void BuildCoinsBox()
        {
            var parent = PillParent;
            if (parent == null) return;
            _coins = HudPill(parent, "CoinsPill", CardArt.Coin(), 1f, 1f, CardArt.CoinTextColor, hudPillSize.y);
            _coinsBox = _coins.Box;
            _coinsLabel = _coins.Label;
            UpdateCoins();

            if (hudSavePoints)
            {
                var sprite = Resources.Load<Sprite>("PowerUps/Cards/" + savePointName + "Icon");
                if (sprite == null) sprite = Resources.Load<Sprite>("PowerUps/" + savePointName);
                _saves = HudPill(parent, "SavePointsPill", sprite, 1f, hudSavePointIconSize,
                                 hudSavePointsTextColor, hudColumnHeight);
                _column.Add(_saves);
                UpdateSavePoints();
            }
            if (hudPowerUps)
            {
                PowerPill(parent, firePowerUpName, _fireCharges);
                PowerPill(parent, icePowerUpName, _iceCharges);
                PowerPill(parent, slashPowerUpName, _slashCharges);
                PowerPill(parent, turtlePowerUpName, _turtleCharges);
            }
        }

        void PowerPill(RectTransform parent, string powerUp, int charges)
        {
            var pill = HudPill(parent, powerUp + "Pill", PowerUpColors.Icon(powerUp), 1f, 1f,
                               PowerUpColors.For(powerUp), hudColumnHeight);
            _column.Add(pill);
            _powerPills[powerUp] = pill;
            // A tap on the pill pauses the game and says what the power-up does.
            var img = pill.Box.GetComponent<Image>();
            img.raycastTarget = true;
            var btn = pill.Box.gameObject.AddComponent<Button>();
            btn.targetGraphic = img;
            var colors = btn.colors;
            colors.pressedColor = new Color(0.85f, 0.85f, 0.85f, 1f);
            btn.colors = colors;
            btn.navigation = new Navigation { mode = Navigation.Mode.None };
            string tapped = powerUp;
            btn.onClick.AddListener(delegate { OpenPowerUpInfo(tapped); });
            GameAudio.TapOn(btn);
            // Freeze and Slow last a while: a bar in their colour behind the icon and count,
            // full when used and draining as they run out, so the player can see one is on
            // (and why typing it again does nothing until it ends).
            if (powerUp == icePowerUpName || powerUp == turtlePowerUpName) TimerBar(pill, PowerUpColors.For(powerUp));
            ShowCharges(powerUp, charges);
        }

        [Tooltip("How strongly a running power-up's bar shows in its pill.")]
        [SerializeField, Range(0f, 1f)] float hudTimerAlpha = 0.6f;
        const float TimerInset = 3f;

        /// <summary>
        /// The bar: a pill of the power-up's colour, the pill's shape inside its rim, cut off
        /// on the right by a mask that shrinks as the time runs out.
        /// </summary>
        void TimerBar(Pill pill, Color colour)
        {
            var mask = UiFactory.Rect(pill.Box, "Timer");
            mask.SetAsFirstSibling();
            mask.anchorMin = new Vector2(0f, 0f);
            mask.anchorMax = new Vector2(0f, 1f);
            mask.pivot = new Vector2(0f, 0.5f);
            mask.offsetMin = new Vector2(TimerInset, TimerInset);
            mask.offsetMax = new Vector2(TimerInset, -TimerInset);
            mask.gameObject.AddComponent<RectMask2D>();
            colour.a = hudTimerAlpha;
            var fill = UiFactory.Panel(mask, "Fill", colour);
            fill.type = Image.Type.Sliced;
            fill.pixelsPerUnitMultiplier = 20f / Mathf.Max(1f, (pill.Height - 2f * TimerInset) * 0.5f);
            fill.raycastTarget = false;
            var f = fill.rectTransform;
            f.anchorMin = new Vector2(0f, 0f);
            f.anchorMax = new Vector2(0f, 1f);
            f.pivot = new Vector2(0f, 0.5f);
            f.offsetMin = f.offsetMax = Vector2.zero;
            pill.Timer = mask;
            pill.TimerFill = f;
            mask.gameObject.SetActive(false);
        }

        /// <summary>Each running power-up's bar, as long as the time it has left.</summary>
        void StepTimerBars()
        {
            if (spawner == null) return;
            ShowTimer(icePowerUpName, spawner.FreezeLeft);
            ShowTimer(turtlePowerUpName, spawner.SlowLeft);
        }

        void ShowTimer(string powerUp, float left)
        {
            Pill pill;
            if (!_powerPills.TryGetValue(powerUp, out pill) || pill == null || pill.Timer == null) return;
            bool on = left > 0f;
            if (pill.Timer.gameObject.activeSelf != on) pill.Timer.gameObject.SetActive(on);
            if (!on) return;
            float full = Mathf.Max(0f, pill.Box.rect.width - 2f * TimerInset);
            pill.TimerFill.sizeDelta = new Vector2(full, pill.TimerFill.sizeDelta.y);
            pill.Timer.sizeDelta = new Vector2(full * left, pill.Timer.sizeDelta.y);
        }

        /// <summary>A power-up's pill shows its charges, the same count as its key.</summary>
        void ShowCharges(string powerUp, int charges)
        {
            Pill pill;
            if (!_powerPills.TryGetValue(powerUp, out pill)) return;
            // One still flying to the pill is counted when it lands.
            pill.Label.text = Mathf.Max(0, charges - Flying(powerUp)).ToString("N0");
            FitPill(pill);
        }

        /// <summary>
        /// A count on a cream pill, as on the home screen: a picture at the left end and the
        /// bold number beside it, with <see cref="hudPillPadding"/> clear at both ends.
        /// <paramref name="fill"/> is how much of the sprite the picture covers (a gear with
        /// room round it is less than 1), so the visible picture is what gets the room;
        /// <paramref name="size"/> sizes it against the coin.
        /// </summary>
        Pill HudPill(RectTransform parent, string name, Sprite sprite, float fill, float size,
                     Color textColor, float height)
        {
            var img = UiFactory.Panel(parent, name, hudPillColor);
            img.type = Image.Type.Sliced;
            img.pixelsPerUnitMultiplier = 20f / Mathf.Max(1f, height * 0.5f);
            img.raycastTarget = false;
            var box = img.rectTransform;
            box.anchorMin = box.anchorMax = new Vector2(1f, 1f);
            box.pivot = new Vector2(1f, 1f);
            box.sizeDelta = new Vector2(hudPillSize.x, height);
            box.anchoredPosition = PillsAt;

            // The picture, as tall as the pill allows with a little room above and below.
            float icon = Mathf.Min(height * (52f / 68f) * size, height - 6f);
            if (sprite != null)
            {
                var pic = UiFactory.Panel(box, "Icon", Color.white, sprite);
                pic.type = Image.Type.Simple;
                pic.preserveAspect = true;
                pic.raycastTarget = false;
                var irt = pic.rectTransform;
                irt.anchorMin = irt.anchorMax = new Vector2(0f, 0.5f);
                irt.pivot = new Vector2(0.5f, 0.5f);
                irt.sizeDelta = Vector2.one * icon / Mathf.Clamp(fill, 0.1f, 1f);
                irt.anchoredPosition = new Vector2(hudPillPadding + icon * 0.5f, 0f);
            }

            var lrt = UiFactory.Rect(box, "Amount");
            lrt.anchorMin = Vector2.zero;
            lrt.anchorMax = Vector2.one;
            lrt.offsetMin = new Vector2(hudPillPadding + icon + 8f, 0f);
            lrt.offsetMax = new Vector2(-hudPillPadding, 0f);
            float textSize = height * (36f / 68f);
            var l = UiFactory.Label(lrt, "Label", "0", textSize, textColor);
            l.fontStyle = FontStyles.Bold;
            l.alignment = TextAlignmentOptions.Center;
            l.textWrappingMode = TextWrappingModes.NoWrap;
            return new Pill { Box = box, Label = l, Height = height, Wants = hudPillSize.x };
        }

        /// <summary>Works out how wide a pill wants to be for its picture and words, then lays them all out.</summary>
        void FitPill(Pill pill)
        {
            if (pill == null) return;
            var area = (RectTransform)pill.Label.transform.parent;
            float words = pill.Label.GetPreferredValues(pill.Label.text).x;
            float sides = area.offsetMin.x - area.offsetMax.x;
            pill.Wants = Mathf.Min(Mathf.Max(pill.Height * 1.8f, sides + words + 4f), hudPillSize.x * 2f);
            LayOutPills();
        }

        /// <summary>
        /// Coins and Settings in a row from the top right corner, Settings in the corner;
        /// under Settings, the column, every pill in it as wide as the widest and their
        /// right ends lined up. Run whenever a pill's width changes.
        /// </summary>
        void LayOutPills()
        {
            // Settings in the top-right corner; Coins in the middle of the top row.
            if (_settings != null)
            {
                _settings.Box.sizeDelta = new Vector2(_settings.Wants, _settings.Height);
                _settings.Box.anchoredPosition = PillsAt;
            }
            if (_coins != null)
            {
                var c = _coins.Box;
                c.anchorMin = c.anchorMax = c.pivot = new Vector2(0.5f, 1f);
                c.sizeDelta = new Vector2(_coins.Wants, _coins.Height);
                c.anchoredPosition = new Vector2(0f, PillsAt.y);
            }

            float wide = 0f;
            foreach (var pill in _column) wide = Mathf.Max(wide, pill.Wants);
            float y = PillsAt.y - hudPillSize.y - hudPillGap;
            foreach (var pill in _column)
            {
                pill.Box.sizeDelta = new Vector2(wide, pill.Height);
                pill.Box.anchoredPosition = new Vector2(hudPillsAt.x, y);
                y -= pill.Height + hudColumnGap;
            }
        }

        void UpdateSavePoints()
        {
            if (_saves == null) return;
            _saves.Label.text = Progress.UnlimitedSavePoints ? Infinity() : Progress.Banked(savePointName).ToString("N0");
            FitPill(_saves);
        }

        /// <summary>The \u221e of unlimited Save Points, drawn bigger than the text around it.</summary>
        string Infinity()
        {
            return "<size=" + Mathf.RoundToInt(infinitySize * 100f) + "%>\u221e</size>";
        }

        /// <summary>
        /// A level or score readout: a small caption over a big number, left-aligned in
        /// the column down the top left, on a soft dark box with the text's own dark rim,
        /// so it reads whatever scenery is behind it. The number shrinks rather than spill
        /// out of the column into the play area.
        /// </summary>
        TMP_Text HudTile(RectTransform panel, string caption, float valueSize)
        {
            var img = panel.GetComponent<Image>();
            if (img != null) img.enabled = false;
            if (hudBoxColor.a > 0f) UiFactory.BoxBehind(panel, hudBoxColor, hudBoxPadding, hudBoxRadius);

            var cap = UiFactory.Label(panel, "Caption", caption, hudCaptionSize, hudCaptionColor);
            var capRt = (RectTransform)cap.transform;
            capRt.anchorMin = new Vector2(0f, 0.72f);
            capRt.anchorMax = new Vector2(1f, 1f);
            cap.alignment = TextAlignmentOptions.Left;
            cap.characterSpacing = 6f;
            Rim(cap);

            var val = UiFactory.Label(panel, "Value", "", valueSize, hudFigureColor);
            var valRt = (RectTransform)val.transform;
            valRt.anchorMin = new Vector2(0f, 0f);
            valRt.anchorMax = new Vector2(1f, 0.78f);
            val.alignment = TextAlignmentOptions.Left;
            val.textWrappingMode = TextWrappingModes.NoWrap;
            // Sized by UiFactory.FitWidth whenever the number changes.
            Rim(val);
            return val;
        }

        void Rim(TMP_Text t)
        {
            t.fontStyle = FontStyles.Bold;
            t.outlineWidth = hudOutline;
            t.outlineColor = UiFactory.PackOutline;
        }

        /// <summary>
        /// Settings, on a pill in the top right corner beside the Save Points: the gear and
        /// its name, opening the same Settings modal as the home screen's, with the game
        /// paused while it is open.
        /// </summary>
        void BuildSettings()
        {
            var parent = PillParent;
            if (parent == null) return;
            // The old row of icons is gone; Settings takes its place.
            if (hudButtons != null) hudButtons.gameObject.SetActive(false);
            // The gear sprite has room round it: it covers about half its square.
            _settings = HudPill(parent, "SettingsPill", UiFactory.LoadIcon(hudSettingsIcon), 1f,
                                hudBadgeIconSize, hudSettingsTextColor, hudPillSize.y);
            var box = _settings.Box;
            _settings.Label.text = "Settings";
            _settings.Label.fontSize = hudSettingsTextSize;
            FitPill(_settings);

            // The whole pill is the button, and gives a little as it is pressed.
            var pill = box.GetComponent<Image>();
            pill.raycastTarget = true;
            var btn = box.gameObject.AddComponent<Button>();
            btn.targetGraphic = pill;
            var colors = btn.colors;
            colors.pressedColor = new Color(0.85f, 0.85f, 0.85f, 1f);
            btn.colors = colors;
            btn.navigation = new Navigation { mode = Navigation.Mode.None };
            btn.onClick.AddListener(OpenSettings);
            GameAudio.TapOn(btn);
        }

        void OpenSettings()
        {
            if (SettingsModal.IsOpen) return;
            var root = transform as RectTransform;
            var canvas = hudButtons != null ? hudButtons.GetComponentInParent<Canvas>() : GetComponentInParent<Canvas>();
            if (canvas != null) root = (RectTransform)canvas.rootCanvas.transform;
            var look = SettingsModal.Look.Default;
            look.card = cardSprite;
            look.ribbon = cardRibbonSprite;
            // Everything that moves on game time stops until Settings closes.
            Time.timeScale = 0f;
            SettingsModal.Open(root, look, delegate { Time.timeScale = 1f; });
        }

        /// <summary>
        /// A power-up's pill was tapped: the game pauses under a card saying what it does,
        /// how to use it, how many there are and where more come from. Only while playing:
        /// over the level card, Keep Going or the walkthrough it does nothing.
        /// </summary>
        void OpenPowerUpInfo(string powerUp)
        {
            if (_state != State.Playing || DemoActive || SettingsModal.IsOpen || PowerUpInfoModal.IsOpen) return;
            var root = transform as RectTransform;
            var canvas = hudButtons != null ? hudButtons.GetComponentInParent<Canvas>() : GetComponentInParent<Canvas>();
            if (canvas != null) root = (RectTransform)canvas.rootCanvas.transform;
            var look = SettingsModal.Look.Default;
            look.card = cardSprite;
            look.ribbon = cardRibbonSprite;
            var icon = PowerUpColors.Icon(powerUp);
            if (icon == null && powerUp == slashPowerUpName) icon = UiFactory.ClawSlash();
            var info = new PowerUpInfoModal.Info
            {
                Word = Word(powerUp) ?? powerUp,
                Icon = icon,
                Colour = PowerUpColors.For(powerUp),
                Does = PowerUpDoes(powerUp),
                MoreFrom = PowerUpMoreFrom(powerUp),
                Charges = Charges(powerUp),
            };
            // Everything that moves on game time stops until the card closes.
            Time.timeScale = 0f;
            PowerUpInfoModal.Open(root, look, info, delegate { Time.timeScale = 1f; });
        }

        string PowerUpDoes(string powerUp)
        {
            if (powerUp == icePowerUpName) return "Freezes every falling word for a few seconds.";
            if (powerUp == turtlePowerUpName) return "Makes the words fall slowly for a while.";
            if (powerUp == slashPowerUpName) return "Cuts every word on screen at once.";
            if (powerUp == firePowerUpName) return "Burns away your pile of missed words and resets the limit.";
            return "";
        }

        string PowerUpMoreFrom(string powerUp)
        {
            if (powerUp == icePowerUpName) return "Clear blue words to earn more, or get them in the Shop.";
            if (powerUp == firePowerUpName) return "Clear red words to earn more, or get them in the Shop.";
            if (powerUp == slashPowerUpName) return "Clear purple words to earn more, or get them in the Shop.";
            if (powerUp == turtlePowerUpName) return "Clear green words to earn more, or get them in the Shop.";
            return "Get more in the Shop.";
        }

        void BuildHud()
        {
            if (levelPanel != null) _levelLabel = HudTile(levelPanel, "LVL", hudLevelSize);
            if (scorePanel != null) _scoreLabel = HudTile(scorePanel, "SCORE", hudScoreSize);
            BuildCoinsBox();
            BuildSettings();
            BuildBack();
        }

        Pill _back;

        /// <summary>
        /// Back: a pill in Settings' style in the top-left corner, in the top row with Coins
        /// and Settings, its left edge on LVL's box. LVL, SCORE and COMBO move down together
        /// just enough to clear it. It takes the player home, as the game-over card's Home
        /// does. Under the walkthrough's dim it cannot be pressed.
        /// </summary>
        void BuildBack()
        {
            var parent = PillParent;
            if (parent == null) return;
            _back = HudPill(parent, "BackPill", UiFactory.LoadIcon(hudBackIcon), 1f,
                            hudBadgeIconSize, hudSettingsTextColor, hudPillSize.y);
            _back.Label.text = "Back";
            _back.Label.fontSize = hudSettingsTextSize;
            FitPill(_back);

            var box = _back.Box;
            var pill = box.GetComponent<Image>();
            pill.raycastTarget = true;
            var btn = box.gameObject.AddComponent<Button>();
            btn.targetGraphic = pill;
            var colors = btn.colors;
            colors.pressedColor = new Color(0.85f, 0.85f, 0.85f, 1f);
            btn.colors = colors;
            btn.navigation = new Navigation { mode = Navigation.Mode.None };
            btn.onClick.AddListener(GoHome);
            GameAudio.TapOn(btn);

            // In line with LVL's box on the left, and with the top row.
            float left = 0f, boxTop = float.NaN;
            if (levelPanel != null)
            {
                var c = new Vector3[4];
                levelPanel.GetWorldCorners(c);
                Vector3 bl = parent.InverseTransformPoint(c[0]), tl = parent.InverseTransformPoint(c[1]);
                left = bl.x - hudBoxPadding.x - parent.rect.xMin;
                boxTop = tl.y + hudBoxPadding.w;
            }
            box.anchorMin = box.anchorMax = box.pivot = new Vector2(0f, 1f);
            box.sizeDelta = new Vector2(_back.Wants, _back.Height);
            box.anchoredPosition = new Vector2(left, PillsAt.y);

            // The column under it moves down by however much it would overlap.
            if (float.IsNaN(boxTop)) return;
            float backBottom = parent.rect.yMax + PillsAt.y - _back.Height;
            float drop = boxTop - (backBottom - hudBackGap);
            if (drop <= 0f) return;
            var by = new Vector2(0f, -drop);
            levelPanel.anchoredPosition += by;
            if (scorePanel != null) scorePanel.anchoredPosition += by;
            if (comboFx != null) comboFx.ShiftTile(by);
        }

        /// <summary>
        /// Between-level card. Same shape as the game-over card on purpose — the two are
        /// read in the same place and mean the same kind of pause.
        /// </summary>
        /// <summary>
        /// The level-clear card, from the card art: the cream card with its clouds and
        /// bushes, the arched ribbon with the title bent along it, the gold star over it,
        /// two pills of stats, the paper stack in the bushes, and a green CONTINUE button
        /// made here to match.
        /// </summary>
        void BuildLevelCard()
        {
            if (levelCardPanel == null) return;

            // The panel is saved switched off, and a TMP label under it is not set up
            // until it has been switched on: giving one an outline before that throws,
            // which stopped Start() halfway and left the game never starting. On while
            // it is built, off again at the end, all in one frame, so nothing shows.
            levelCardPanel.gameObject.SetActive(true);

            var dim = levelCardPanel.GetComponent<Image>();
            if (dim != null)
            {
                UiFactory.Dress(dim, overlayDim);
                dim.raycastTarget = true;   // swallows clicks on the keyboard underneath
            }

            // Everything on one root, so the card can pop in as one piece.
            _cardRoot = UiFactory.Rect(levelCardPanel, "Card");
            Place(_cardRoot, new Vector2(700f, 870f), Vector2.zero);

            // The body runs a little further down than the content, so CONTINUE sits clear
            // above the bushes in its bottom corners.
            var body = Art(_cardRoot, "Body", cardSprite, new Vector2(700f, 870f + LevelCardGrassRoom),
                           new Vector2(0f, -LevelCardGrassRoom * 0.5f));
            if (body != null)
            {
                body.type = Image.Type.Sliced;
                body.color = cardTint;
            }
            else UiFactory.Dress(UiFactory.Panel(_cardRoot, "Body", cardColor), cardColor);

            // The ribbon across the top, the white title bent to follow it.
            const float ribbonW = 640f;
            var ribbon = Art(_cardRoot, "Ribbon", cardRibbonSprite,
                             new Vector2(ribbonW, Height(cardRibbonSprite, ribbonW, 182f)),
                             new Vector2(0f, 362f));
            var titleRt = UiFactory.Rect(ribbon != null ? ribbon.rectTransform : _cardRoot, "Title");
            titleRt.anchorMin = new Vector2(0f, RibbonMidline);
            titleRt.anchorMax = new Vector2(1f, RibbonMidline);
            titleRt.sizeDelta = new Vector2(0f, 100f);
            _cardTitle = UiFactory.Label(titleRt, "Label", "LEVEL 1 CLEAR!", 56f, Color.white);
            UiFactory.ShrinkToFit(_cardTitle, 28f, 60f);
            _cardTitle.fontStyle = FontStyles.Bold;
            _cardTitle.textWrappingMode = TextWrappingModes.NoWrap;
            _cardTitle.outlineWidth = 0.22f;
            _cardTitle.outlineColor = cardTitleRimColor;
            _cardTitle.gameObject.AddComponent<CurvedText>().radius = RibbonArc * ribbonW;

            // The star, with its rays, over the ribbon.
            var star = Art(_cardRoot, "Star", cardStarSprite,
                           new Vector2(290f, Height(cardStarSprite, 290f, 152f)), new Vector2(0f, 500f));
            _cardStar = star != null ? star.rectTransform : UiFactory.Rect(_cardRoot, "Star");

            // The stats: three tiles, each an icon over a caption over the number.
            _statCleared = StatTile(_cardRoot, new Vector2(-225f, 158f), "Cleared", cardValueColor,
                                    Icon(cardPaperSprite, new Vector2(110f, 82f)));
            _statAccuracy = StatTile(_cardRoot, new Vector2(0f, 158f), "Accuracy", cardValueColor,
                                     Icon(CardArt.Target(), new Vector2(88f, 88f)));
            _statScore = StatTile(_cardRoot, new Vector2(225f, 158f), "Score", cardValueColor,
                                  Icon(cardSmallStarSprite, new Vector2(86f, 82f)));

            // The next level: the banner of hills and a flag, an orange tab over it.
            const float nextW = 620f;
            var next = Art(_cardRoot, "Next", cardNextSprite,
                           new Vector2(nextW, Height(cardNextSprite, nextW, 174f)), new Vector2(0f, -72f));
            var nextParent = next != null ? next.rectTransform : _cardRoot;
            var nlRt = UiFactory.Rect(nextParent, "Level");
            nlRt.anchorMin = new Vector2(0.18f, 0.12f);
            nlRt.anchorMax = new Vector2(0.92f, 0.78f);
            _nextLevel = UiFactory.Label(nlRt, "Label", "Level 2", 54f, cardValueColor);
            UiFactory.ShrinkToFit(_nextLevel, 26f, 6f);
            _nextLevel.fontStyle = FontStyles.Bold;
            _nextLevel.outlineWidth = 0.18f;
            _nextLevel.outlineColor = Color.white;
            Sparkle(nextParent, new Vector2(0.80f, 0.48f));

            var tab = UiFactory.Panel(_cardRoot, "Tab", cardTabColor);
            Rounded(tab, 27f);
            Place(tab.rectTransform, new Vector2(250f, 54f), new Vector2(0f, 11f));
            var tabShine = UiFactory.Panel(tab.rectTransform, "Shine", new Color(1f, 1f, 1f, 0.22f));
            Rounded(tabShine, 20f);
            tabShine.rectTransform.anchorMin = new Vector2(0f, 0.5f);
            tabShine.rectTransform.offsetMin = new Vector2(8f, 0f);
            tabShine.rectTransform.offsetMax = new Vector2(-8f, -5f);
            var tabText = UiFactory.Label(tab.rectTransform, "Label", "NEXT LEVEL", 30f, Color.white);
            UiFactory.ShrinkToFit(tabText, 16f, 14f);
            tabText.fontStyle = FontStyles.Bold;
            tabText.characterSpacing = 4f;

            // The coins the level paid, and a note on what the next level changes.
            var noteRt = UiFactory.Rect(_cardRoot, "Note");
            Place(noteRt, new Vector2(620f, 52f), new Vector2(0f, -183f));
            _cardNote = UiFactory.Label(noteRt, "Label", "", 26f, cardTextColor);
            _cardNote.richText = true;
            _cardNote.lineSpacing = -8f;
            UiFactory.ShrinkToFit(_cardNote, 16f);

            // Continue: the green card button.
            var cont = UiFactory.PillButton(_cardRoot, "Continue", UiFactory.Pill.Green,
                                            new Vector2(400f, 120f), "Continue", null, NextLevel);
            _cardButton = (RectTransform)cont.transform;
            Place(_cardButton, new Vector2(400f, 120f), new Vector2(0f, -266f));

            levelCardPanel.gameObject.SetActive(false);
        }

        static float Height(Sprite s, float width, float fallback)
        {
            return s != null ? width * s.rect.height / s.rect.width : fallback;
        }

        struct TileIcon { public Sprite Sprite; public Vector2 Size; }

        static TileIcon Icon(Sprite s, Vector2 size) { return new TileIcon { Sprite = s, Size = size }; }

        /// <summary>
        /// A stat tile: its icon at the top, a brown caption, and the number under it in
        /// green. Returns the number's label; a unit after it goes in at a smaller size.
        /// </summary>
        TMP_Text StatTile(RectTransform parent, Vector2 at, string caption, Color valueColor,
                          TileIcon icon)
        {
            var tile = cardTileSprite != null
                ? UiFactory.Panel(parent, caption, cardTileTint, cardTileSprite)
                : UiFactory.Panel(parent, caption, new Color(0.99f, 0.93f, 0.85f, 1f));
            tile.type = Image.Type.Sliced;
            tile.raycastTarget = false;
            if (cardTileSprite == null) Rounded(tile, 30f);
            Place(tile.rectTransform, new Vector2(200f, 206f), at);

            if (icon.Sprite != null) Art(tile.rectTransform, "Icon", icon.Sprite, icon.Size, new Vector2(0f, 48f));

            var capRt = UiFactory.Rect(tile.rectTransform, "Caption");
            Place(capRt, new Vector2(190f, 40f), new Vector2(0f, -10f));
            var cap = UiFactory.Label(capRt, "Label", caption, 30f, cardTextColor);
            UiFactory.ShrinkToFit(cap, 16f, 8f);
            cap.fontStyle = FontStyles.Bold;

            var valRt = UiFactory.Rect(tile.rectTransform, "Value");
            Place(valRt, new Vector2(190f, 64f), new Vector2(0f, -60f));
            var val = UiFactory.Label(valRt, "Label", "", StatValueSize, valueColor);
            // "12,450 pts" is wider than a tile: it shrinks to fit, clear of the tile's edges.
            UiFactory.ShrinkToFit(val, 20f, 14f);
            val.fontStyle = FontStyles.Bold;
            val.textWrappingMode = TextWrappingModes.NoWrap;
            return val;
        }

        /// <summary>Green while accuracy is good, orange when it slips, red when it is poor.</summary>
        Color AccuracyColor(int percent)
        {
            if (percent >= accuracyGoodAt) return cardValueColor;
            if (percent >= accuracyFairAt) return accuracyFairColor;
            return accuracyPoorColor;
        }

        static string Unit(string unit)
        {
            return " <size=60%>" + unit + "</size>";
        }

        /// <summary>Three short yellow strokes fanning out, as a sparkle.</summary>
        static void Sparkle(RectTransform parent, Vector2 anchor)
        {
            float[] angles = { 30f, 0f, -30f };
            for (int i = 0; i < 3; i++)
            {
                var s = UiFactory.Panel(parent, "Sparkle", new Color(1f, 0.82f, 0.18f, 1f));
                Rounded(s, 5f);
                var rt = s.rectTransform;
                rt.anchorMin = rt.anchorMax = anchor;
                rt.pivot = new Vector2(0f, 0.5f);
                rt.sizeDelta = new Vector2(24f, 9f);
                float a = angles[i] * Mathf.Deg2Rad;
                rt.anchoredPosition = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 14f;
                rt.localRotation = Quaternion.Euler(0f, 0f, angles[i]);
            }
        }

        /// <summary>A piece of card art, or nothing when the sprite is missing.</summary>
        const float LevelCardGrassRoom = 40f;

        Image Art(RectTransform parent, string name, Sprite sprite, Vector2 size, Vector2 at)
        {
            if (sprite == null) return null;
            var img = UiFactory.Panel(parent, name, Color.white, sprite);
            img.type = Image.Type.Simple;
            img.raycastTarget = false;
            Place(img.rectTransform, size, at);
            return img;
        }

        /// <summary>
        /// The card pops in: the whole of it with a small overshoot, then the star drops in
        /// with a twist, and the button keeps breathing to be pressed.
        /// </summary>
        void StepLevelCard(float dt)
        {
            _cardAge += dt;
            float s = Pop(_cardAge / 0.35f, 0.7f);
            _cardRoot.localScale = new Vector3(s, s, 1f);

            float st = Mathf.Clamp01((_cardAge - 0.15f) / 0.4f);
            float ss = Pop(st, 0f);
            _cardStar.localScale = new Vector3(ss, ss, 1f);
            _cardStar.localRotation = Quaternion.Euler(0f, 0f, (1f - st) * (1f - st) * -25f);

            float b = 1f + 0.025f * Mathf.Sin(Mathf.Max(0f, _cardAge - 0.6f) * 4f);
            _cardButton.localScale = new Vector3(b, b, 1f);
        }

        /// <summary>From <paramref name="from"/> to 1 with an overshoot, t from 0 to 1.</summary>
        static float Pop(float t, float from)
        {
            t = Mathf.Clamp01(t);
            const float c = 1.6f;
            float k = t - 1f;
            float e = 1f + (c + 1f) * k * k * k + c * k * k;
            return Mathf.LerpUnclamped(from, 1f, e);
        }

        /// <summary>Centred on its parent's middle, <paramref name="size"/> big, at <paramref name="at"/>.</summary>
        static void Place(RectTransform rt, Vector2 size, Vector2 at)
        {
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = size;
            rt.anchoredPosition = at;
        }

        /// <summary>
        /// A UiFactory rounded rect with its corners at <paramref name="radius"/>: the
        /// sprite's corners are 20 pixels, so the multiplier scales them to fit.
        /// </summary>
        static void Rounded(Image img, float radius)
        {
            img.pixelsPerUnitMultiplier = 20f / Mathf.Max(1f, radius);
        }

        void BuildGameOver()
        {
            if (gameOverPanel == null) return;
            // On while built, as the level card is: a TMP label that has never been on
            // throws when given an outline.
            gameOverPanel.gameObject.SetActive(true);

            var dim = gameOverPanel.GetComponent<Image>();
            if (dim != null)
            {
                UiFactory.Dress(dim, overlayDim);
                dim.raycastTarget = true;   // swallows clicks on the keyboard underneath
            }

            const float cardW = 700f, cardH = 920f;
            // The body runs this much further down than the content, so the bushes in
            // its bottom corners sit below the buttons rather than behind them.
            const float grassRoom = 130f;
            // Everything over the coin row sits this much higher than it did on the 800 card.
            const float lift = 60f;
            _overRoot = UiFactory.Rect(gameOverPanel, "Card");
            Place(_overRoot, new Vector2(cardW, cardH), Vector2.zero);

            var body = Art(_overRoot, "Body", cardSprite, new Vector2(cardW, cardH + grassRoom),
                           new Vector2(0f, -grassRoom * 0.5f));
            if (body != null)
            {
                body.type = Image.Type.Sliced;
                body.color = cardTint;
            }
            else
            {
                var plain = UiFactory.Panel(_overRoot, "Body", cardColor);
                UiFactory.Dress(plain, cardColor);
                Place(plain.rectTransform, new Vector2(cardW, cardH + grassRoom),
                      new Vector2(0f, -grassRoom * 0.5f));
            }

            // The red ribbon, GAME OVER! bent along it.
            const float ribbonW = 600f;
            var ribbon = Art(_overRoot, "Ribbon", overRibbonSprite,
                             new Vector2(ribbonW, Height(overRibbonSprite, ribbonW, 170f)),
                             new Vector2(0f, 300f + lift));
            var titleRt = UiFactory.Rect(ribbon != null ? ribbon.rectTransform : _overRoot, "Title");
            titleRt.anchorMin = new Vector2(0f, RibbonMidline);
            titleRt.anchorMax = new Vector2(1f, RibbonMidline);
            titleRt.sizeDelta = new Vector2(0f, 100f);
            var title = UiFactory.Label(titleRt, "Label", "GAME OVER!", 58f, Color.white);
            UiFactory.ShrinkToFit(title, 28f, 60f);
            title.fontStyle = FontStyles.Bold;
            title.textWrappingMode = TextWrappingModes.NoWrap;
            title.outlineWidth = 0.22f;
            title.outlineColor = overTitleRimColor;
            title.gameObject.AddComponent<CurvedText>().radius = RibbonArc * ribbonW;

            // The broken heart over the ribbon, a burst of strokes either side.
            var heart = Art(_overRoot, "Heart", overHeartSprite,
                            new Vector2(190f, Height(overHeartSprite, 190f, 143f)), new Vector2(0f, 425f + lift));
            _overHeart = heart != null ? heart.rectTransform : UiFactory.Rect(_overRoot, "Heart");
            var raysL = Art(_overRoot, "RaysLeft", overRaysLeftSprite,
                            new Vector2(50f, Height(overRaysLeftSprite, 50f, 80f)), new Vector2(-140f, 432f + lift));
            var raysR = Art(_overRoot, "RaysRight", overRaysRightSprite,
                            new Vector2(52f, Height(overRaysRightSprite, 52f, 80f)), new Vector2(140f, 432f + lift));
            _overRaysL = raysL != null ? raysL.rectTransform : null;
            _overRaysR = raysR != null ? raysR.rectTransform : null;

            // The run's stats, on the level card's tiles.
            _overCleared = StatTile(_overRoot, new Vector2(-215f, 78f + lift), "Cleared", cardValueColor,
                                    Icon(cardPaperSprite, new Vector2(110f, 82f)));
            _overAccuracy = StatTile(_overRoot, new Vector2(0f, 78f + lift), "Accuracy", cardValueColor,
                                     Icon(CardArt.Target(), new Vector2(88f, 88f)));
            _overScore = StatTile(_overRoot, new Vector2(215f, 78f + lift), "Score", cardValueColor,
                                  Icon(cardSmallStarSprite, new Vector2(86f, 82f)));

            // Best level: the hills banner, an orange tab over it.
            const float bestW = 590f;
            float bestH = Height(cardNextSprite, bestW, 166f);
            const float bestTop = -54f + lift;
            var best = Art(_overRoot, "Best", cardNextSprite, new Vector2(bestW, bestH),
                           new Vector2(0f, bestTop - bestH * 0.5f));
            var bestParent = best != null ? best.rectTransform : _overRoot;
            var blRt = UiFactory.Rect(bestParent, "Level");
            blRt.anchorMin = new Vector2(0.18f, 0.12f);
            blRt.anchorMax = new Vector2(0.92f, 0.78f);
            _overBest = UiFactory.Label(blRt, "Label", "Level 1", 54f, cardValueColor);
            UiFactory.ShrinkToFit(_overBest, 26f, 6f);
            _overBest.fontStyle = FontStyles.Bold;
            _overBest.outlineWidth = 0.18f;
            _overBest.outlineColor = Color.white;
            Sparkle(bestParent, new Vector2(0.80f, 0.48f));

            var tab = UiFactory.Panel(_overRoot, "Tab", cardTabColor);
            Rounded(tab, 27f);
            Place(tab.rectTransform, new Vector2(230f, 54f), new Vector2(0f, bestTop));
            var tabShine = UiFactory.Panel(tab.rectTransform, "Shine", new Color(1f, 1f, 1f, 0.22f));
            Rounded(tabShine, 20f);
            tabShine.rectTransform.anchorMin = new Vector2(0f, 0.5f);
            tabShine.rectTransform.offsetMin = new Vector2(8f, 0f);
            tabShine.rectTransform.offsetMax = new Vector2(-8f, -5f);
            var tabText = UiFactory.Label(tab.rectTransform, "Label", "Best Level", 32f, Color.white);
            UiFactory.ShrinkToFit(tabText, 16f, 14f);
            tabText.fontStyle = FontStyles.Bold;

            // The coins this game earned, and an ad to double them.
            float coinsY = bestTop - bestH - 34f;
            var coinsRt = UiFactory.Rect(_overRoot, "Coins");
            Place(coinsRt, new Vector2(600f, 48f), new Vector2(0f, coinsY));
            _overCoins = UiFactory.Label(coinsRt, "Label", "", 34f, CardArt.CoinTextColor);
            _overCoins.fontStyle = FontStyles.Bold;
            UiFactory.ShrinkToFit(_overCoins, 18f);
            _overDouble = UiFactory.PillButton(_overRoot, "DoubleCoins", UiFactory.Pill.Orange,
                                               new Vector2(400f, 88f), "Double coins", "Icons/PawAds", DoubleRunCoins);
            Place((RectTransform)_overDouble.transform, new Vector2(400f, 88f), new Vector2(0f, coinsY - 80f));

            // The two buttons: Play Again in green, Home in yellow.
            const float buttonsY = -362f;
            var again = UiFactory.PillButton(_overRoot, "PlayAgain", UiFactory.Pill.Green,
                                             new Vector2(300f, 100f), "Play Again", "Icons/PawReplay", Restart);
            Place((RectTransform)again.transform, new Vector2(300f, 100f), new Vector2(-152f, buttonsY));
            var home = UiFactory.PillButton(_overRoot, "Home", UiFactory.Pill.Yellow,
                                            new Vector2(250f, 100f), "Home", "Icons/PawHome", GoHome);
            Place((RectTransform)home.transform, new Vector2(250f, 100f), new Vector2(160f, buttonsY));

            BuildSavePrompt();
            gameOverPanel.gameObject.SetActive(false);
        }

        /// <summary>
        /// The card offered when the pile reaches the limit and a Save Point is banked: KEEP
        /// GOING? on the ribbon, the crystal under it, how many are left, and Continue or No thanks. Shares the game
        /// over card's dim and body.
        /// </summary>
        void BuildSavePrompt()
        {
            const float cardW = 640f, cardH = 800f, grassRoom = 110f;
            _saveRoot = UiFactory.Rect(gameOverPanel, "SavePoint");
            Place(_saveRoot, new Vector2(cardW, cardH), Vector2.zero);

            var body = Art(_saveRoot, "Body", cardSprite, new Vector2(cardW, cardH + grassRoom),
                           new Vector2(0f, -grassRoom * 0.5f));
            if (body != null)
            {
                body.type = Image.Type.Sliced;
                body.color = cardTint;
            }
            else
            {
                var plain = UiFactory.Panel(_saveRoot, "Body", cardColor);
                UiFactory.Dress(plain, cardColor);
                Place(plain.rectTransform, new Vector2(cardW, cardH + grassRoom),
                      new Vector2(0f, -grassRoom * 0.5f));
            }

            // The ribbon across the top, KEEP GOING? bent along it, as the level card's title.
            const float ribbonW = 600f, ribbonY = cardH * 0.5f - 73f;
            var ribbon = Art(_saveRoot, "Ribbon", cardRibbonSprite,
                             new Vector2(ribbonW, Height(cardRibbonSprite, ribbonW, 170f)),
                             new Vector2(0f, ribbonY));
            var titleRt = UiFactory.Rect(ribbon != null ? ribbon.rectTransform : _saveRoot, "Title");
            if (ribbon != null)
            {
                titleRt.anchorMin = new Vector2(0f, RibbonMidline);
                titleRt.anchorMax = new Vector2(1f, RibbonMidline);
                titleRt.sizeDelta = new Vector2(0f, 100f);
            }
            else Place(titleRt, new Vector2(560f, 70f), new Vector2(0f, ribbonY));
            var title = UiFactory.Label(titleRt, "Label", "KEEP GOING?", 56f, Color.white);
            UiFactory.ShrinkToFit(title, 28f, 60f);
            title.fontStyle = FontStyles.Bold;
            title.textWrappingMode = TextWrappingModes.NoWrap;
            title.outlineWidth = 0.22f;
            title.outlineColor = cardTitleRimColor;
            if (ribbon != null) title.gameObject.AddComponent<CurvedText>().radius = RibbonArc * ribbonW;

            // Down the card under the ribbon: the paw crystal from its shop card (the plain
            // icon if that's missing), the text, how many are left, and the buttons.
            const float iconY = ribbonY - 185f, textY = iconY - 145f, haveY = textY - 69f,
                        buttonsY = textY - 150f;
            var crystal = Resources.Load<Sprite>("PowerUps/Cards/" + savePointName + "Icon");
            var icon = Art(_saveRoot, "Icon", crystal != null ? crystal : Resources.Load<Sprite>("PowerUps/" + savePointName),
                           new Vector2(190f, 190f), new Vector2(0f, iconY));
            if (icon != null) icon.preserveAspect = true;
            _saveIcon = icon != null ? icon.rectTransform : UiFactory.Rect(_saveRoot, "Icon");

            var textRt = UiFactory.Rect(_saveRoot, "Text");
            Place(textRt, new Vector2(520f, 80f), new Vector2(0f, textY));
            var text = _saveText = UiFactory.Label(textRt, "Label", "Use a Save Point to carry on with the limit reset.",
                                       30f, cardTextColor);
            text.textWrappingMode = TextWrappingModes.Normal;
            UiFactory.ShrinkToFit(text, 16f);

            var haveRt = UiFactory.Rect(_saveRoot, "Have");
            Place(haveRt, new Vector2(400f, 48f), new Vector2(0f, haveY));
            // A set size, not shrunk to fit: the bigger \u221e makes its line taller and
            // would shrink the whole line.
            _saveHave = UiFactory.Label(haveRt, "Label", "You have 1", 36f, hudSavePointsTextColor);
            _saveHave.textWrappingMode = TextWrappingModes.NoWrap;
            _saveHave.overflowMode = TextOverflowModes.Overflow;
            _saveHave.fontStyle = FontStyles.Bold;

            var use = _saveUse = UiFactory.PillButton(_saveRoot, "Continue", UiFactory.Pill.Green,
                                           new Vector2(260f, 96f), "Continue", null, UseSavePoint);
            Place((RectTransform)use.transform, new Vector2(260f, 96f), new Vector2(-138f, buttonsY));
            var no = UiFactory.PillButton(_saveRoot, "NoThanks", UiFactory.Pill.Red,
                                          new Vector2(260f, 96f), "No thanks", null, DeclineSavePoint);
            Place((RectTransform)no.transform, new Vector2(260f, 96f), new Vector2(138f, buttonsY));

            // Or an ad: watched to the end, the game carries on without a Save Point.
            _saveAd = UiFactory.PillButton(_saveRoot, "WatchAd", UiFactory.Pill.Orange,
                                           new Vector2(400f, 88f), "Watch an ad", "Icons/PawAds", WatchAdToContinue);
            Place((RectTransform)_saveAd.transform, new Vector2(400f, 88f), new Vector2(0f, buttonsY - 130f));
            PlusOneChip(_saveAd, crystal, false);
            // With no Save Point to use, the ad takes Continue's place beside No thanks.
            _saveAdInstead = UiFactory.PillButton(_saveRoot, "WatchAdInstead", UiFactory.Pill.Orange,
                                                  new Vector2(260f, 96f), "Watch ad", "Icons/PawAds", WatchAdToContinue);
            Place((RectTransform)_saveAdInstead.transform, new Vector2(260f, 96f), new Vector2(-138f, buttonsY));
            // Its chip goes under it: "You have 0" is just above.
            PlusOneChip(_saveAdInstead, crystal, true);

            _saveRoot.gameObject.SetActive(false);
        }


        /// <summary>
        /// A small chip on a button's top-right corner (or bottom-right, when something sits
        /// just above), a Save Point crystal and "+1": what watching the ad is worth. It
        /// doesn't take taps; the button under it does.
        /// </summary>
        void PlusOneChip(Button button, Sprite crystal, bool below)
        {
            if (button == null) return;
            var rim = UiFactory.Panel((RectTransform)button.transform, "PlusOne", hudSavePointsTextColor,
                                      UiFactory.RoundedRect());
            rim.type = Image.Type.Sliced;
            rim.pixelsPerUnitMultiplier = 20f / Mathf.Max(1f, adChipSize.y * 0.5f);
            rim.raycastTarget = false;
            var chip = rim.rectTransform;
            chip.anchorMin = chip.anchorMax = new Vector2(1f, below ? 0f : 1f);
            chip.pivot = new Vector2(1f, 0.5f);
            chip.sizeDelta = adChipSize;
            chip.anchoredPosition = new Vector2(-6f, 0f);

            const float edge = 3f;
            var fill = UiFactory.Panel(chip, "Fill", Color.white, UiFactory.RoundedRect());
            fill.type = Image.Type.Sliced;
            fill.pixelsPerUnitMultiplier = 20f / Mathf.Max(1f, adChipSize.y * 0.5f - edge);
            fill.raycastTarget = false;
            var frt = fill.rectTransform;
            frt.anchorMin = Vector2.zero;
            frt.anchorMax = Vector2.one;
            frt.offsetMin = new Vector2(edge, edge);
            frt.offsetMax = new Vector2(-edge, -edge);

            float icon = adChipSize.y * 0.85f;
            if (crystal != null)
            {
                var pic = UiFactory.Panel(chip, "Icon", Color.white, crystal);
                pic.preserveAspect = true;
                pic.raycastTarget = false;
                var irt = pic.rectTransform;
                irt.anchorMin = irt.anchorMax = new Vector2(0f, 0.5f);
                irt.pivot = new Vector2(0.5f, 0.5f);
                irt.sizeDelta = Vector2.one * icon;
                irt.anchoredPosition = new Vector2(10f + icon * 0.5f, 0f);
            }
            var lrt = UiFactory.Rect(chip, "Amount");
            lrt.anchorMin = Vector2.zero;
            lrt.anchorMax = Vector2.one;
            lrt.offsetMin = new Vector2(crystal != null ? 10f + icon : 8f, 0f);
            lrt.offsetMax = new Vector2(-8f, 0f);
            var l = UiFactory.Label(lrt, "Label", "+1", adChipSize.y * 0.66f, hudSavePointsTextColor);
            l.fontStyle = FontStyles.Bold;
            l.alignment = TextAlignmentOptions.Center;
            l.textWrappingMode = TextWrappingModes.NoWrap;
            l.raycastTarget = false;
        }

        /// <summary>The Save Point card pops in and its icon bobs gently while it waits.</summary>
        void StepSavePrompt(float dt)
        {
            _saveAge += dt;
            float s = Pop(_saveAge / 0.35f, 0.7f);
            _saveRoot.localScale = new Vector3(s, s, 1f);
            if (_saveIcon == null) return;
            float t = Mathf.Max(0f, _saveAge - 0.2f);
            float bob = Pop(Mathf.Clamp01(t / 0.35f), 0f);
            _saveIcon.localScale = new Vector3(bob, bob, 1f);
            _saveIcon.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * 2.4f) * 4f);
        }

        /// <summary>
        /// The game over card drops in: the card pops, the heart lands with a wobble a
        /// beat later, and the strokes beside it flick out once it has.
        /// </summary>
        void StepGameOver(float dt)
        {
            _overAge += dt;
            float s = Pop(_overAge / 0.35f, 0.7f);
            _overRoot.localScale = new Vector3(s, s, 1f);

            float ht = Mathf.Clamp01((_overAge - 0.15f) / 0.4f);
            float hs = Pop(ht, 0f);
            _overHeart.localScale = new Vector3(hs, hs, 1f);
            // A wobble that dies away: the heart shaking at being broken.
            float wob = Mathf.Max(0f, _overAge - 0.15f);
            _overHeart.localRotation = Quaternion.Euler(0f, 0f,
                Mathf.Sin(wob * 22f) * 9f * Mathf.Exp(-wob * 3.5f));

            float rt = Pop(Mathf.Clamp01((_overAge - 0.45f) / 0.3f), 0f);
            if (_overRaysL != null) _overRaysL.localScale = new Vector3(rt, rt, 1f);
            if (_overRaysR != null) _overRaysR.localScale = new Vector3(rt, rt, 1f);
        }
    }
}
