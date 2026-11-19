using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace PawType
{
    /// <summary>
    /// Orchestrator and state machine. Both input sources — the on-screen keyboard and the
    /// optional hardware relay — funnel through HandleChar/HandleBackspace, so the
    /// game-over gate is enforced in exactly one place.
    /// </summary>
    public class TypingGame : MonoBehaviour
    {
        enum State { Idle, Playing, LevelUp, GameOver }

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
        [Tooltip("The green bar opposite the lives meter: points still needed this level.")]
        [SerializeField] GoalMeter goalMeter;
        [Tooltip("Points pops, the COMBO tile and its bursts. Optional.")]
        [SerializeField] ComboEffects comboFx;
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
        [Tooltip("Lives at the start of every level. A full pile is none left.")]
        [SerializeField] int livesPerLevel = 10;
        [Tooltip("Consecutive clears without a miss or a wrong key per bonus life. Capped " +
                 "at the level's starting lives.")]
        [SerializeField] int comboLifeEvery = 15;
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

        [Header("Fire power-up")]
        [Tooltip("Name of the power-up key that burns the mistake pile away.")]
        [SerializeField] string firePowerUpName = "Fire";
        [Tooltip("Charges banked at the start of a run.")]
        [SerializeField] int startingFireCharges = 10;
        [Tooltip("Score per parchment removed by a power-up. Those add no mistake.")]
        [SerializeField] int scorePerBurnedWord = 50;

        [Header("Slash power-up")]
        [SerializeField] string slashPowerUpName = "Slash";
        [SerializeField] SlashEffect slash;
        [Tooltip("Charges banked at the start of a run. Nothing refills Slash during one " +
                 "— no parchment earns it the way red earns Fire — so this is the whole " +
                 "supply for the run.")]
        [SerializeField] int startingSlashCharges = 10;

        [Header("Turtle power-up")]
        [SerializeField] string turtlePowerUpName = "Turtle";
        [Tooltip("Charges banked at the start of a run. As with Slash, nothing refills " +
                 "Turtle during one.")]
        [SerializeField] int startingTurtleCharges = 10;

        [Header("Ice power-up")]
        [SerializeField] string icePowerUpName = "Ice";
        [SerializeField] int startingIceCharges = 10;

        [Header("Look")]
        [SerializeField] Color hudTextColor = new Color(0.36f, 0.26f, 0.20f, 1f);
        [Tooltip("The LVL and SCORE numbers. No box behind them: light text with a heavy " +
                 "dark rim reads over the sky, the paper and the dark alike.")]
        [SerializeField] Color hudFigureColor = Color.white;
        [Tooltip("The small LVL / SCORE words above each number.")]
        [SerializeField] Color hudCaptionColor = new Color(0.98f, 0.94f, 0.86f, 1f);
        [Tooltip("Thickness of the dark rim round the LVL and SCORE text.")]
        [SerializeField, Range(0f, 0.5f)] float hudOutline = 0.28f;
        [SerializeField] float hudCaptionSize = 20f;
        [Tooltip("The LVL and SCORE numbers' size. They shrink only when a number is too " +
                 "wide for the column.")]
        [SerializeField] float hudLevelSize = 64f;
        [SerializeField] float hudScoreSize = 56f;
        [SerializeField] Color hudButtonColor = new Color(0.90f, 0.86f, 0.79f, 1f);
        [Tooltip("Icon names, left to right. Any icon in Resources/Icons works.")]
        [SerializeField] string[] hudIcons = { "Sound", "NoteON1", "Settings" };
        [Tooltip("Button style. Swap both to Icons/G_ and Icons/GP_ for the grass buttons.")]
        [SerializeField] string hudIconPrefix = "Icons/C_";
        [SerializeField] string hudIconPressedPrefix = "Icons/CP_";
        [SerializeField] float hudButtonSize = 80f;
        [Tooltip("Space between the HUD buttons. Lower packs them tighter.")]
        [SerializeField] float hudButtonGap = 10f;
        [SerializeField] Color dimColor = new Color(0f, 0f, 0f, 0.6f);
        [SerializeField] Color cardColor = new Color(0.98f, 0.94f, 0.86f, 1f);

        [Header("Level card")]
        [Tooltip("The paper stack sitting in the bushes at the card's bottom corner.")]
        [SerializeField] Sprite cardPaperSprite;
        [Tooltip("The paler panel inside the card.")]
        [SerializeField] Color cardInnerColor = new Color(1f, 0.97f, 0.91f, 1f);
        [Tooltip("The title on the ribbon and the words of the stats.")]
        [SerializeField] Color cardTextColor = new Color(0.36f, 0.22f, 0.12f, 1f);
        [Tooltip("The numbers in the stats.")]
        [SerializeField] Color cardValueColor = new Color(0.31f, 0.60f, 0.15f, 1f);
        [SerializeField] Color cardPillColor = new Color(0.97f, 0.88f, 0.78f, 1f);
        [SerializeField] Color cardButtonColor = new Color(0.43f, 0.71f, 0.25f, 1f);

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
        float _comboTimer;
        int _cleared, _dropped, _keystrokes, _wrongKeys;
        int _lives;
        bool _wasBurning;
        TMP_Text _cardTitle, _statCleared, _statAccuracy, _statNext, _statPoints, _cardNote;
        RectTransform _cardRoot, _cardStar, _cardButton;
        Image[] _cardRays;
        float _cardAge;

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

        void Start()
        {
            UiFactory.WarnIfTmpMissing();

            // The keyboard sizes its keys from its own rect, so the canvas must have been
            // laid out at least once before Build(). OnRectTransformDimensionsChange will
            // re-lay it if this is still stale.
            Canvas.ForceUpdateCanvases();

            // Explicit ordered init rather than relying on Awake order across components.
            if (keyboard != null) keyboard.Build();
            if (buffer != null) buffer.Build();
            if (spawner != null) spawner.Build();
            if (meter != null) meter.Build();
            // After the meter: it stands as tall as the meter does.
            if (goalMeter != null) goalMeter.Build();
            if (comboFx != null) comboFx.Build();
            if (slash != null) slash.Build();
            // Keys exist only after keyboard.Build(), so the orb targets are resolved here.
            if (spawner != null && keyboard != null)
                spawner.SetCollectTargets(keyboard.GetPowerUpRect(firePowerUpName),
                                          keyboard.GetPowerUpRect(icePowerUpName));

            BuildHud();
            BuildGameOver();
            BuildLevelCard();

            SetAllCharges();
            BeginLevel(1);

            if (gameOverPanel != null) gameOverPanel.gameObject.SetActive(false);
            StartRun();
        }

        void Update()
        {
            // Polled rather than pushed. The meter moves from several places — a word
            // landing, Fire burning the pile down over a second and a half, a level reset,
            // Retry — and a flag read once a frame catches all of them without every one
            // of those paths having to remember the mascot.
            // The burn owns the pile while it runs. When it lets go, push the real count
            // back so the picture and the rule agree again.
            if (meter != null)
            {
                bool burning = meter.IsBurningAway;
                if (_wasBurning && !burning) PushLives();
                _wasBurning = burning;
            }

            if (animal != null && meter != null && mascotPanicAt > 0f)
                animal.SetPanic(_state == State.Playing && meter.Value >= mascotPanicAt);

            if (_state == State.LevelUp && _cardRoot != null) StepLevelCard(Time.unscaledDeltaTime);
            if (_state != State.Playing) return;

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
            if (_state != State.Playing || spawner == null) return;

            if (string.Equals(powerUp, firePowerUpName, StringComparison.Ordinal))
            {
                if (_fireCharges <= 0) return;

                // Fire is the mistake pile's power-up and nothing else. It no longer
                // touches the falling parchments — Slash cuts those — so an empty pile
                // means there is genuinely nothing to do and the charge is kept. The
                // player can see the pile, so this gives nothing away.
                if (meter == null || !meter.BurnAway()) return;

                // The pile is the lives, so burning it away is getting them back. The
                // count goes up now; the display catches up when the burn finishes, since
                // SetLives deliberately ignores pushes while it is animating.
                _lives = Mathf.Max(1, livesPerLevel);
                SetFireCharges(_fireCharges - 1);
                return;
            }

            if (string.Equals(powerUp, icePowerUpName, StringComparison.Ordinal))
            {
                if (_iceCharges <= 0) return;
                // Also free, for the same reason as Slash: freezing stops the danger
                // line advancing without costing a life or the combo.
                if (!spawner.FreezeAll()) return;   // already frozen; keep the charge
                SetIceCharges(_iceCharges - 1);
                return;
            }
            if (string.Equals(powerUp, slashPowerUpName, StringComparison.Ordinal))
            {
                if (_slashCharges <= 0) return;

                // The blades swing whether or not anything was in the way. A slash that
                // visibly does nothing still reads as the power-up firing, where silence
                // reads as a broken button — and it spends the charge either way, so the
                // key cannot be used as a free "is anything falling?" probe.
                _cuts.Clear();
                // Deliberately free: a slash costs no life and does not break the combo,
                // even though it clears the priority word without it being typed. The
                // spec assumed power-ups were absent from Text Mode and so says nothing
                // about them; this was decided, not overlooked. Charging for it is a
                // balance change, not a bug fix.
                int cut = spawner.SlashAll(_cuts);
                if (slash != null) slash.Play(_cuts);
                SetSlashCharges(_slashCharges - 1);

                if (cut <= 0) return;
                AddScore(cut * scorePerBurnedWord);
                return;
            }
            if (string.Equals(powerUp, turtlePowerUpName, StringComparison.Ordinal))
            {
                if (_turtleCharges <= 0) return;
                if (!spawner.SlowAll()) return;      // already slowed; keep the charge
                SetTurtleCharges(_turtleCharges - 1);
                return;
            }
        }


        void StartRun()
        {
            _state = State.Playing;
            _startCountdown = startDelay;
            if (spawner != null) spawner.Running = startDelay <= 0f;
        }

        /// <summary>Single entry point for every character, from any input source.</summary>
        public void HandleChar(char c)
        {
            if (_state != State.Playing || buffer == null) return;
            // Either case now: the case is part of the word, so a capital is a real
            // keystroke rather than something to normalise away.
            if ((c < 'a' || c > 'z') && (c < 'A' || c > 'Z')) return;

            if (animal != null) animal.Flip();
            _keystrokes++;
            buffer.Append(c);

            ClearInfo cleared;
            if (spawner != null && spawner.TryClear(buffer.Value, out cleared))
            {
                OnWordCleared(cleared);
                buffer.Clear();
            }
            else
            {
                // Counted wrong whether or not the buffer is set to clear itself, so the
                // accuracy on the level card does not change meaning with a tunable.
                bool dead = spawner != null && buffer.Value.Length > 0
                            && !spawner.AnyActiveWordStartsWith(buffer.Value);
                if (dead)
                {
                    _wrongKeys++;
                    BreakCombo();       // the spec breaks the combo on incorrect input
                    if (wrongKey == WrongKeyBehaviour.ResetWord || autoClearOnDeadBuffer)
                        buffer.Clear();
                }
            }

            // After the clearing, not before: the board should light up the letters that
            // are still standing, which is only known once this keystroke has settled.
            if (spawner != null) spawner.SetTypedPrefix(buffer.Value);
        }

        public void HandleBackspace()
        {
            if (_state != State.Playing || buffer == null) return;
            if (animal != null) animal.Flip();
            buffer.Backspace();
            if (spawner != null) spawner.SetTypedPrefix(buffer.Value);
        }

        void OnWordCleared(ClearInfo info)
        {
            _cleared++;

            // Out of order: the word was not the one marked to clear. It costs a life and
            // the combo, and scores nothing — clearing the wrong word should not pay.
            // Never happens under the default policy, where any word may be cleared.
            if (!info.WasPriority)
            {
                BreakCombo();
                LoseLife();
                return;
            }

            float before = ComboMultiplier();
            _combo++;
            _comboTimer = comboWindow;
            float multiplier = ComboMultiplier();
            // Every 15th in a row buys a life back, never above the level's starting ten.
            bool life = comboLifeEvery > 0 && _combo % comboLifeEvery == 0 && GainLife();

            // Typed early and typed accurately both pay: height rewards reacting to a word
            // near the top, the combo rewards not dropping any.
            int points = Mathf.RoundToInt(
                scorePerWord * multiplier * (1f + heightBonus * info.Height01));

            // Before AddScore: reaching the goal there puts the level card up, and the
            // points that got there should still be seen going in.
            if (comboFx != null)
            {
                float heat = comboMax > 1f ? Mathf.Clamp01((multiplier - 1f) / (comboMax - 1f)) : 0f;
                comboFx.Cleared(info.WorldPos, points, _combo, heat, multiplier > before, multiplier);
                if (life && meter != null)
                {
                    var mrt = (RectTransform)meter.transform;
                    comboFx.BonusLife(mrt.TransformPoint(mrt.rect.center));
                }
            }
            AddScore(points);

            // The charge is NOT banked here. WordSpawner raises OrbArrived as a coloured
            // word's key ripples to take it, so the count moves with what the player sees.
        }

        void LoseLife()
        {
            _lives = Mathf.Max(0, _lives - 1);
            PushLives();
            if (_lives <= 0) GameOver();
        }

        /// <summary>True when a life was actually given back, rather than capped.</summary>
        bool GainLife()
        {
            if (_lives >= livesPerLevel) return false;
            _lives++;
            PushLives();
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

        void BreakCombo()
        {
            if (_combo > 0 && comboFx != null) comboFx.Broke();
            _combo = 0;
        }

        void PushLives()
        {
            if (meter != null) meter.SetLives(_lives, livesPerLevel);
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
            if (points <= 0) return;
            _score += points;
            _levelScore += points;
            UpdateHud();
            if (_state == State.Playing && _goal > 0 && _levelScore >= _goal) FinishLevel();
        }

        void OnOrbArrived(WordVariant variant)
        {
            if (variant == WordVariant.Blue) SetIceCharges(_iceCharges + 1);
            else if (variant == WordVariant.Red) SetFireCharges(_fireCharges + 1);
        }

        void SetFireCharges(int n)
        {
            _fireCharges = Mathf.Max(0, n);
            if (keyboard != null) keyboard.SetPowerUpCharges(firePowerUpName, _fireCharges);
        }

        void SetIceCharges(int n)
        {
            _iceCharges = Mathf.Max(0, n);
            if (keyboard != null) keyboard.SetPowerUpCharges(icePowerUpName, _iceCharges);
        }

        void SetSlashCharges(int n)
        {
            _slashCharges = Mathf.Max(0, n);
            if (keyboard != null) keyboard.SetPowerUpCharges(slashPowerUpName, _slashCharges);
        }

        void SetTurtleCharges(int n)
        {
            _turtleCharges = Mathf.Max(0, n);
            if (keyboard != null) keyboard.SetPowerUpCharges(turtlePowerUpName, _turtleCharges);
        }

        /// <summary>
        /// Stocks all four keys. SetPowerUpCharges also drives each key's interactable
        /// state, so this is the only place a run's keys need enabling.
        /// </summary>
        void SetAllCharges()
        {
            SetFireCharges(startingFireCharges);
            SetIceCharges(startingIceCharges);
            SetSlashCharges(startingSlashCharges);
            SetTurtleCharges(startingTurtleCharges);
        }

        void OnWordReachedFloor(FallingWord w)
        {
            if (_state != State.Playing || meter == null) return;
            _dropped++;
            BreakCombo();        // the whole point of a combo is that a drop costs it
            LoseLife();
        }

        void GameOver()
        {
            _state = State.GameOver;
            if (spawner != null) spawner.Running = false;
            if (gameOverPanel != null) gameOverPanel.gameObject.SetActive(true);
        }

        public void Restart()
        {
            if (levelCardPanel != null) levelCardPanel.gameObject.SetActive(false);
            if (meter != null) meter.ResetMeter();
            if (slash != null) slash.StopAll();
            if (buffer != null) buffer.Clear();
            if (spawner != null) { spawner.SetTypedPrefix(""); spawner.ResetAll(); }
            if (animal != null) animal.ResetFacing();
            SetAllCharges();
            if (gameOverPanel != null) gameOverPanel.gameObject.SetActive(false);
            _score = 0;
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
            var t = SetupFor(_level);
            _goal = t.goal;
            _levelScore = 0;
            _combo = 0;
            // A new level starts a new streak without the old one visibly breaking.
            if (comboFx != null) comboFx.ResetCombo();
            _cleared = _dropped = _keystrokes = _wrongKeys = 0;

            if (spawner != null)
                spawner.ApplyDifficulty(t.fallSeconds, t.spawnInterval, t.maxWords,
                                        t.minTier, t.maxTier, t.caseStyle, t.caseChance,
                                        t.slowWeight, t.normalWeight, t.fastWeight);
            // Completing a level replenishes lives, and so does starting one.
            _lives = Mathf.Max(1, livesPerLevel);
            if (meter != null) meter.ResetMeter();
            PushLives();
            if (keyboard != null) keyboard.SetShift(false);
            UpdateHud();
        }

        void FinishLevel()
        {
            _state = State.LevelUp;
            if (spawner != null) spawner.Running = false;
            if (buffer != null) buffer.Clear();
            if (spawner != null) spawner.SetTypedPrefix("");

            if (_cardTitle != null) _cardTitle.text = "LEVEL " + _level + " CLEAR!";
            var next = SetupFor(_level + 1);
            int acc = _keystrokes > 0
                ? Mathf.RoundToInt(100f * (_keystrokes - _wrongKeys) / _keystrokes) : 100;
            if (_statCleared != null)
                _statCleared.text = "Cleared: " + CardValue(_cleared.ToString())
                                    + (_cleared == 1 ? " word" : " words");
            if (_statAccuracy != null) _statAccuracy.text = "Accuracy: " + CardValue(acc + "%");
            if (_statNext != null) _statNext.text = "Next Level: " + CardValue((_level + 1).ToString());
            if (_statPoints != null) _statPoints.text = CardValue(next.goal.ToString("N0")) + " points";
            if (_cardNote != null)
            {
                // The one change the player cannot see coming by looking at the board.
                string note = "";
                if (next.caseStyle != SetupFor(_level).caseStyle && next.caseChance > 0f)
                    note = next.caseStyle == CaseStyle.Capital
                        ? "Some words now start with a capital."
                        : "Some words now mix upper and lower case.";
                _cardNote.text = note;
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

        /// <summary>
        /// A level or score readout: a small caption over a big number, left-aligned in
        /// the column down the top left. No box -- the text carries its own dark rim so
        /// it stays readable whatever is behind it -- and the number shrinks rather than
        /// spill out of the column into the play area.
        /// </summary>
        TMP_Text HudTile(RectTransform panel, string caption, float valueSize)
        {
            var img = panel.GetComponent<Image>();
            if (img != null) img.enabled = false;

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

        void BuildHud()
        {
            if (levelPanel != null) _levelLabel = HudTile(levelPanel, "LVL", hudLevelSize);
            if (scorePanel != null) _scoreLabel = HudTile(scorePanel, "SCORE", hudScoreSize);
            if (hudButtons != null)
            {
                for (int i = 0; i < hudIcons.Length; i++)
                {
                    var b = UiFactory.ArtButton(hudButtons, "HudButton_" + hudIcons[i],
                                                UiFactory.LoadIcon(hudIconPrefix + hudIcons[i]),
                                                UiFactory.LoadIcon(hudIconPressedPrefix + hudIcons[i]));
                    var rt = (RectTransform)b.transform;
                    // Anchored from the right so the row stays flush to the margin
                    // whatever the size and gap are set to.
                    rt.anchorMin = new Vector2(1f, 0.5f);
                    rt.anchorMax = new Vector2(1f, 0.5f);
                    rt.pivot = new Vector2(1f, 0.5f);
                    rt.sizeDelta = new Vector2(hudButtonSize, hudButtonSize);
                    int fromRight = hudIcons.Length - 1 - i;
                    rt.anchoredPosition = new Vector2(-fromRight * (hudButtonSize + hudButtonGap), 0f);
                }
            }
        }

        /// <summary>
        /// Between-level card. Same shape as the game-over card on purpose — the two are
        /// read in the same place and mean the same kind of pause.
        /// </summary>
        /// <summary>
        /// The level-clear card: a puffy cream card under an arched green ribbon with the
        /// title on it and a gold star over it, two split pills of stats, a green CONTINUE
        /// button, and bushes along the bottom with the paper stack in them. All of it
        /// built here from generated shapes (CardArt) and the game's own paper art.
        /// </summary>
        void BuildLevelCard()
        {
            if (levelCardPanel == null) return;

            var dim = levelCardPanel.GetComponent<Image>();
            if (dim != null)
            {
                UiFactory.Dress(dim, dimColor);
                dim.raycastTarget = true;   // swallows clicks on the keyboard underneath
            }

            // Everything on one root, so the card can pop in as one piece.
            _cardRoot = UiFactory.Rect(levelCardPanel, "Card");
            Place(_cardRoot, new Vector2(690f, 620f), Vector2.zero);

            // A soft shadow under the card, then puffs of cloud along its top, then the
            // card itself and a paler panel inside it.
            var shadow = UiFactory.Panel(_cardRoot, "Shadow", new Color(0f, 0f, 0f, 0.22f));
            Rounded(shadow, 64f);
            shadow.rectTransform.offsetMin = new Vector2(0f, -14f);
            shadow.rectTransform.offsetMax = new Vector2(0f, -14f);
            foreach (var puff in new[] { new Vector3(-282f, 250f, 82f), new Vector3(-190f, 292f, 60f),
                                         new Vector3(282f, 250f, 82f), new Vector3(190f, 292f, 60f) })
            {
                var c = UiFactory.Panel(_cardRoot, "Cloud", cardColor, CardArt.Circle());
                c.type = Image.Type.Simple;
                Place(c.rectTransform, Vector2.one * puff.z * 2f, new Vector2(puff.x, puff.y));
            }
            var body = UiFactory.Panel(_cardRoot, "Body", cardColor);
            Rounded(body, 64f);
            var inner = UiFactory.Panel(body.rectTransform, "Inner", cardInnerColor);
            Rounded(inner, 46f);
            inner.rectTransform.offsetMin = new Vector2(22f, 22f);
            inner.rectTransform.offsetMax = new Vector2(-22f, -22f);

            // Hills and bushes along the bottom, cut to the card's rounded shape.
            var clip = UiFactory.Panel(body.rectTransform, "Clip", Color.white);
            Rounded(clip, 64f);
            clip.gameObject.AddComponent<Mask>().showMaskGraphic = false;
            var hill = new Color(0.73f, 0.86f, 0.46f, 1f);
            var bush = new Color(0.55f, 0.76f, 0.30f, 1f);
            foreach (var h in new[] { new Vector3(-270f, -330f, 130f), new Vector3(-60f, -372f, 150f),
                                      new Vector3(170f, -352f, 140f), new Vector3(330f, -318f, 110f),
                                      new Vector3(60f, -330f, 92f) })
                Blob(clip.rectTransform, hill, h);
            foreach (var h in new[] { new Vector3(-335f, -292f, 66f), new Vector3(-215f, -318f, 58f),
                                      new Vector3(225f, -298f, 64f), new Vector3(330f, -282f, 56f),
                                      new Vector3(40f, -338f, 60f), new Vector3(120f, -346f, 62f),
                                      new Vector3(-110f, -348f, 56f) })
                Blob(clip.rectTransform, bush, h);
            if (cardPaperSprite != null)
            {
                var paper = UiFactory.Panel(body.rectTransform, "Paper", Color.white, cardPaperSprite);
                paper.type = Image.Type.Simple;
                paper.preserveAspect = true;
                Place(paper.rectTransform, new Vector2(150f, 120f), new Vector2(-250f, -236f));
            }

            // The ribbon across the top, the title bent to follow it.
            var ribbon = UiFactory.Panel(_cardRoot, "Ribbon", Color.white, CardArt.Ribbon());
            ribbon.type = Image.Type.Simple;
            float ribbonW = 780f;
            Place(ribbon.rectTransform,
                  new Vector2(ribbonW, ribbonW * CardArt.RibbonH / CardArt.RibbonW), new Vector2(0f, 205f));
            var titleRt = UiFactory.Rect(ribbon.rectTransform, "Title");
            titleRt.anchorMin = new Vector2(0f, CardArt.RibbonMidline);
            titleRt.anchorMax = new Vector2(1f, CardArt.RibbonMidline);
            titleRt.sizeDelta = new Vector2(0f, 100f);
            _cardTitle = UiFactory.Label(titleRt, "Label", "LEVEL 1 CLEAR!", 58f, cardTextColor);
            _cardTitle.fontStyle = FontStyles.Bold;
            _cardTitle.textWrappingMode = TextWrappingModes.NoWrap;
            _cardTitle.gameObject.AddComponent<CurvedText>().radius = CardArt.RibbonCurve * ribbonW;

            // The star over the ribbon, with four short rays.
            var star = UiFactory.Panel(_cardRoot, "Star", Color.white, CardArt.Star());
            star.type = Image.Type.Simple;
            _cardStar = star.rectTransform;
            Place(_cardStar, new Vector2(150f, 150f), new Vector2(0f, 322f));
            _cardRays = new Image[4];
            float[] rayAngles = { 35f, 58f, 122f, 145f };
            for (int i = 0; i < 4; i++)
            {
                var ray = UiFactory.Panel(_cardRoot, "Ray", new Color(1f, 0.80f, 0.18f, 1f));
                Rounded(ray, 7f);
                float a = rayAngles[i] * Mathf.Deg2Rad;
                Place(ray.rectTransform, new Vector2(14f, 40f),
                      new Vector2(0f, 322f) + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 108f);
                ray.rectTransform.localRotation = Quaternion.Euler(0f, 0f, rayAngles[i] - 90f);
                _cardRays[i] = ray;
            }
            star.rectTransform.SetAsLastSibling();

            // The stats: two pills, each split in two by a thin line.
            StatPill(new Vector2(0f, 38f), out _statCleared, out _statAccuracy);
            StatPill(new Vector2(0f, -60f), out _statNext, out _statPoints);
            var noteRt = UiFactory.Rect(_cardRoot, "Note");
            Place(noteRt, new Vector2(600f, 40f), new Vector2(0f, -122f));
            _cardNote = UiFactory.Label(noteRt, "Label", "", 24f, cardTextColor);

            // CONTINUE: a green pill on a darker lip, inside a paler rim, with a play mark.
            var lip = UiFactory.Panel(_cardRoot, "ButtonLip", new Color(0.30f, 0.53f, 0.15f, 1f));
            Rounded(lip, 52f);
            Place(lip.rectTransform, new Vector2(430f, 112f), new Vector2(0f, -206f));
            var rim = UiFactory.Panel(_cardRoot, "ButtonRim", new Color(0.70f, 0.87f, 0.45f, 1f));
            Rounded(rim, 56f);
            Place(rim.rectTransform, new Vector2(430f, 112f), new Vector2(0f, -198f));
            var face = UiFactory.Panel(_cardRoot, "Continue", cardButtonColor);
            Rounded(face, 48f);
            _cardButton = face.rectTransform;
            Place(_cardButton, new Vector2(414f, 96f), new Vector2(0f, -198f));
            face.raycastTarget = true;
            var btn = face.gameObject.AddComponent<Button>();
            btn.targetGraphic = face;
            var colors = btn.colors;
            colors.pressedColor = new Color(0.85f, 0.85f, 0.85f, 1f);
            btn.colors = colors;
            btn.navigation = new Navigation { mode = Navigation.Mode.None };
            btn.onClick.AddListener(NextLevel);

            var label = UiFactory.Label(_cardButton, "Label", "CONTINUE", 44f, Color.white);
            label.fontStyle = FontStyles.Bold;
            label.characterSpacing = 4f;
            float textW = label.GetPreferredValues("CONTINUE").x;
            const float playSize = 34f, gap = 18f;
            float total = textW + gap + playSize;
            var lrt = label.rectTransform;
            lrt.anchorMin = lrt.anchorMax = new Vector2(0.5f, 0.5f);
            lrt.sizeDelta = new Vector2(textW + 4f, 96f);
            lrt.anchoredPosition = new Vector2(-total * 0.5f + textW * 0.5f, 2f);
            var play = UiFactory.Panel(_cardButton, "Play", Color.white, CardArt.Triangle());
            play.type = Image.Type.Simple;
            play.raycastTarget = false;
            Place(play.rectTransform, Vector2.one * playSize,
                  new Vector2(total * 0.5f - playSize * 0.5f, 0f));

            levelCardPanel.gameObject.SetActive(false);
        }

        /// <summary>
        /// The card pops in: the whole of it with a small overshoot, then the star drops in
        /// spinning, its rays after it, and the button keeps breathing to be pressed.
        /// </summary>
        void StepLevelCard(float dt)
        {
            _cardAge += dt;
            float s = Pop(_cardAge / 0.35f, 0.7f);
            _cardRoot.localScale = new Vector3(s, s, 1f);

            float st = Mathf.Clamp01((_cardAge - 0.15f) / 0.4f);
            float ss = Pop(st, 0f);
            _cardStar.localScale = new Vector3(ss, ss, 1f);
            _cardStar.localRotation = Quaternion.Euler(0f, 0f, (1f - st) * (1f - st) * -40f);
            float ra = Mathf.Clamp01((_cardAge - 0.4f) / 0.25f);
            if (_cardRays != null)
                foreach (var r in _cardRays)
                {
                    var c = r.color;
                    c.a = ra;
                    r.color = c;
                }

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

        string CardValue(string v)
        {
            return "<size=42><color=#" + ColorUtility.ToHtmlStringRGB(cardValueColor) + ">"
                   + v + "</color></size>";
        }

        void StatPill(Vector2 at, out TMP_Text left, out TMP_Text right)
        {
            var pill = UiFactory.Panel(_cardRoot, "Stats", cardPillColor);
            Rounded(pill, 42f);
            Place(pill.rectTransform, new Vector2(600f, 84f), at);
            var line = UiFactory.Panel(pill.rectTransform, "Divider", new Color(0.85f, 0.68f, 0.52f, 1f),
                                       UiFactory.SolidRect());
            line.type = Image.Type.Simple;
            Place(line.rectTransform, new Vector2(3f, 44f), Vector2.zero);
            left = StatLabel(pill.rectTransform, 0f, 0.5f);
            right = StatLabel(pill.rectTransform, 0.5f, 1f);
        }

        TMP_Text StatLabel(RectTransform pill, float from, float to)
        {
            var rt = UiFactory.Rect(pill, "Stat");
            rt.anchorMin = new Vector2(from, 0f);
            rt.anchorMax = new Vector2(to, 1f);
            var t = UiFactory.Label(rt, "Label", "", 30f, cardTextColor);
            t.textWrappingMode = TextWrappingModes.NoWrap;
            return t;
        }

        void Blob(RectTransform parent, Color color, Vector3 circle)
        {
            var b = UiFactory.Panel(parent, "Bush", color, CardArt.Circle());
            b.type = Image.Type.Simple;
            Place(b.rectTransform, Vector2.one * circle.z * 2f, new Vector2(circle.x, circle.y));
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

            var dim = gameOverPanel.GetComponent<Image>();
            if (dim != null)
            {
                UiFactory.Dress(dim, dimColor);
                dim.raycastTarget = true;   // swallows clicks on the keyboard underneath
            }

            var card = UiFactory.Panel(gameOverPanel, "Card", cardColor);
            var crt = (RectTransform)card.transform;
            crt.anchorMin = new Vector2(0.5f, 0.5f);
            crt.anchorMax = new Vector2(0.5f, 0.5f);
            crt.pivot = new Vector2(0.5f, 0.5f);
            crt.sizeDelta = new Vector2(600f, 380f);
            crt.anchoredPosition = Vector2.zero;

            var titleRt = UiFactory.Rect(crt, "Title");
            titleRt.anchorMin = new Vector2(0f, 1f);
            titleRt.anchorMax = new Vector2(1f, 1f);
            titleRt.pivot = new Vector2(0.5f, 1f);
            titleRt.sizeDelta = new Vector2(0f, 140f);
            titleRt.anchoredPosition = new Vector2(0f, -40f);
            UiFactory.Label(titleRt, "Label", "GAME OVER", 64f, hudTextColor);

            var retry = UiFactory.KeyButton(crt, "Retry", "RETRY", 40f,
                                            new Color(0.90f, 0.35f, 0.29f, 1f), Color.white);
            var rrt = (RectTransform)retry.transform;
            rrt.anchorMin = new Vector2(0.5f, 0f);
            rrt.anchorMax = new Vector2(0.5f, 0f);
            rrt.pivot = new Vector2(0.5f, 0f);
            rrt.sizeDelta = new Vector2(320f, 110f);
            rrt.anchoredPosition = new Vector2(0f, 50f);
            UiFactory.AddBorder(rrt);   // a panel button, not a keyboard key
            retry.onClick.AddListener(Restart);
        }
    }
}
