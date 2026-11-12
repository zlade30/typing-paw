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
        enum State { Idle, Playing, GameOver }

        [Header("Subsystems")]
        [SerializeField] OnScreenKeyboard keyboard;
        [SerializeField] TypedBuffer buffer;
        [SerializeField] WordSpawner spawner;
        [SerializeField] MistakeMeter meter;
        [Tooltip("Mascot that mirrors on every keypress. Optional.")]
        [SerializeField] AnimalFlipper animal;

        [Header("Panels")]
        [SerializeField] RectTransform levelPanel;
        [SerializeField] RectTransform scorePanel;
        [SerializeField] RectTransform hudButtons;
        [SerializeField] RectTransform gameOverPanel;

        [Header("Rules")]
        [Tooltip("Meter added each time a word reaches the keyboard. 0.2 = five drops ends the run.")]
        [SerializeField] float mistakePerWord = 0.2f;
        [SerializeField] float startDelay = 1f;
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
        [SerializeField] Color hudPanelColor = new Color(0.98f, 0.94f, 0.86f, 1f);
        [SerializeField] Color hudTextColor = new Color(0.36f, 0.26f, 0.20f, 1f);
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
            if (slash != null) slash.Build();
            // Keys exist only after keyboard.Build(), so the orb targets are resolved here.
            if (spawner != null && keyboard != null)
                spawner.SetCollectTargets(keyboard.GetPowerUpRect(firePowerUpName),
                                          keyboard.GetPowerUpRect(icePowerUpName));

            BuildHud();
            BuildGameOver();

            SetAllCharges();

            if (gameOverPanel != null) gameOverPanel.gameObject.SetActive(false);
            StartRun();
        }

        void Update()
        {
            if (_state != State.Playing) return;

            if (_startCountdown > 0f)
            {
                _startCountdown -= Time.deltaTime;
                if (_startCountdown <= 0f && spawner != null) spawner.Running = true;
            }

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

                SetFireCharges(_fireCharges - 1);
                return;
            }

            if (string.Equals(powerUp, icePowerUpName, StringComparison.Ordinal))
            {
                if (_iceCharges <= 0) return;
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
                int cut = spawner.SlashAll(_cuts);
                if (slash != null) slash.Play(_cuts);
                SetSlashCharges(_slashCharges - 1);

                if (cut <= 0) return;
                _score += cut * scorePerBurnedWord;
                if (_scoreLabel != null) _scoreLabel.text = "SCORE\n" + _score.ToString("N0");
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
            if (c < 'a' || c > 'z') return;

            if (animal != null) animal.Flip();
            buffer.Append(c);

            WordVariant cleared;
            if (spawner != null && spawner.TryClear(buffer.Value, out cleared))
            {
                OnWordCleared(cleared);
                buffer.Clear();
            }
            else if (autoClearOnDeadBuffer && spawner != null && !spawner.AnyActiveWordStartsWith(buffer.Value))
            {
                buffer.Clear();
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

        void OnWordCleared(WordVariant variant)
        {
            _score += 100;
            if (_scoreLabel != null) _scoreLabel.text = "SCORE\n" + _score.ToString("N0");

            // The charge is NOT banked here. A coloured word turns into an orb and flies
            // to its key; WordSpawner raises OrbArrived when it lands, and the number ticks
            // up then, so the count matches what the player sees.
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
            meter.Add(mistakePerWord);
            if (meter.IsFull) GameOver();
        }

        void GameOver()
        {
            _state = State.GameOver;
            if (spawner != null) spawner.Running = false;
            if (gameOverPanel != null) gameOverPanel.gameObject.SetActive(true);
        }

        public void Restart()
        {
            if (meter != null) meter.ResetMeter();
            if (slash != null) slash.StopAll();
            if (buffer != null) buffer.Clear();
            if (spawner != null) { spawner.SetTypedPrefix(""); spawner.ResetAll(); }
            if (animal != null) animal.ResetFacing();
            SetAllCharges();
            if (gameOverPanel != null) gameOverPanel.gameObject.SetActive(false);
            _score = 0;
            if (_scoreLabel != null) _scoreLabel.text = "SCORE\n0";
            StartRun();
        }

        void BuildHud()
        {
            if (levelPanel != null)
            {
                var img = levelPanel.GetComponent<Image>();
                if (img != null) UiFactory.Dress(img, hudPanelColor);
                UiFactory.AddBorder(levelPanel);
                _levelLabel = UiFactory.Label(levelPanel, "Label", "LEVEL\n" + _level, 26f, hudTextColor);
            }
            if (scorePanel != null)
            {
                var img = scorePanel.GetComponent<Image>();
                if (img != null) UiFactory.Dress(img, hudPanelColor);
                UiFactory.AddBorder(scorePanel);
                _scoreLabel = UiFactory.Label(scorePanel, "Label", "SCORE\n" + _score.ToString("N0"), 26f, hudTextColor);
            }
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
