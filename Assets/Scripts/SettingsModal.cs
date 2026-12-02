using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PawType
{
    /// <summary>
    /// Settings: a gear button with its name under it, and the modal it opens, with Sound
    /// and Music switches (<see cref="GameSound"/>). The home screen and the game share it,
    /// so both look the same.
    ///
    /// The modal is in the level card's dress: the cream card, the green ribbon with
    /// SETTINGS bent along it, and an X under the rows to close it. Tapping
    /// outside the card closes it too. It runs on unscaled time, so it still animates
    /// while the game is paused under it.
    /// </summary>
    public class SettingsModal : MonoBehaviour
    {
        /// <summary>How the button and modal look; each screen passes its own art.</summary>
        [Serializable]
        public struct Look
        {
            public Sprite card;
            public Sprite ribbon;
            public Vector2 size;
            public Color tint;
            public Color titleRim;
            public Color textColor;
            public Color button;
            public Color dim;
            public string soundIcon;
            public string soundOffIcon;     // shown while Sound is off; none keeps soundIcon
            public string musicIcon;
            public string musicOffIcon;     // shown while Music is off; none keeps musicIcon
            public string closeIcon;        // the X that closes it ("Pressed" added: held)

            public static Look Default
            {
                get
                {
                    return new Look
                    {
                        size = new Vector2(640f, 560f),
                        tint = new Color(0.96f, 0.92f, 0.87f, 1f),
                        titleRim = new Color(0.20f, 0.42f, 0.08f, 1f),
                        textColor = new Color(0.36f, 0.22f, 0.12f, 1f),
                        button = new Color(0.43f, 0.71f, 0.25f, 1f),
                        dim = new Color(0f, 0f, 0f, 0.95f),
                        soundIcon = "Icons/PawSoundOn",
                        soundOffIcon = "Icons/PawSoundOff",
                        musicIcon = "Icons/PawMusicOn",
                        musicOffIcon = "Icons/PawMusicOff",
                        closeIcon = "Icons/PawClose",
                    };
                }
            }
        }

        /// <summary>True while a Settings modal is showing.</summary>
        public static bool IsOpen { get; private set; }

        Look _look;
        RectTransform _card;

        Image _dim;
        float _age;
        Action _closed;

        // ------------------------------------------------------------------ the button

        /// <summary>
        /// The Settings button: the gear in the game's button art, with "Settings" under
        /// it. Placed by its top right corner, <paramref name="fromCorner"/> in from the
        /// parent's top right corner.
        /// </summary>
        public static Button MakeButton(RectTransform parent, string icon, string iconPressed, float size,
                                        float captionSize, Vector2 fromCorner, Color captionRim, Action onClick)
        {
            var normal = UiFactory.LoadIcon(icon);
            if (parent == null || normal == null) return null;
            var b = UiFactory.ArtButton(parent, "Settings", normal, UiFactory.LoadIcon(iconPressed));
            var rt = (RectTransform)b.transform;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(1f, 1f);
            rt.sizeDelta = new Vector2(size, size);
            rt.anchoredPosition = new Vector2(-fromCorner.x, -fromCorner.y);
            if (onClick != null) b.onClick.AddListener(delegate { onClick(); });
            GameAudio.TapOn(b);

            // Its name under it, so it reads as Settings and not just a gear.
            var caption = UiFactory.Label(rt, "Caption", "Settings", captionSize, Color.white);
            caption.fontStyle = FontStyles.Bold;
            caption.alignment = TextAlignmentOptions.Center;
            caption.textWrappingMode = TextWrappingModes.NoWrap;
            caption.outlineWidth = 0.25f;
            caption.outlineColor = captionRim;
            caption.raycastTarget = false;
            var c = caption.rectTransform;
            c.anchorMin = c.anchorMax = new Vector2(0.5f, 0f);
            c.pivot = new Vector2(0.5f, 1f);
            c.sizeDelta = new Vector2(size * 2f, captionSize * 1.4f);
            c.anchoredPosition = new Vector2(0f, 2f);
            return b;
        }

        // ------------------------------------------------------------------ the modal

        /// <summary>
        /// Opens the modal over <paramref name="canvas"/>; <paramref name="closed"/> hears
        /// when it is closed.
        /// </summary>
        public static SettingsModal Open(RectTransform canvas, Look look, Action closed = null)
        {
            if (canvas == null) return null;
            var dim = UiFactory.Panel(canvas, "SettingsModal", look.dim, UiFactory.SolidRect());
            dim.raycastTarget = true;
            var rt = dim.rectTransform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            rt.SetAsLastSibling();
            // Drawn over everything, including anything on a canvas of its own (the game's
            // keyboard), and taking every tap while it shows.
            var own = dim.gameObject.AddComponent<Canvas>();
            own.overrideSorting = true;
            own.sortingOrder = 500;
            dim.gameObject.AddComponent<GraphicRaycaster>();

            var m = dim.gameObject.AddComponent<SettingsModal>();
            m._look = look;
            m._dim = dim;
            m._closed = closed;
            m.Build();
            IsOpen = true;
            m.Step(0f);
            return m;
        }

        public void Close()
        {
            if (this == null) return;
            IsOpen = false;
            Destroy(gameObject);
        }

        void OnDestroy()
        {
            IsOpen = false;
            var c = _closed;
            _closed = null;
            if (c != null) c();
        }

        void Build()
        {
            // Room under the switches for Restore Purchases, and for Ad Privacy where the
            // player has choices about ads to get back to (Europe).
            _privacy = RewardedAds.PrivacyChoicesNeeded;
            _look.size.y += Room;
            var look = _look;
            var root = (RectTransform)transform;
            var dimButton = gameObject.AddComponent<Button>();
            dimButton.transition = Selectable.Transition.None;
            dimButton.navigation = new Navigation { mode = Navigation.Mode.None };
            dimButton.onClick.AddListener(Close);

            _card = UiFactory.Rect(root, "Card");
            Centre(_card, look.size, Vector2.zero);
            Image body;
            if (look.card != null)
            {
                body = UiFactory.Panel(_card, "Body", look.tint, look.card);
                body.type = Image.Type.Sliced;
            }
            else
            {
                body = UiFactory.Panel(_card, "Body", look.tint);
                body.pixelsPerUnitMultiplier = 20f / 40f;
            }
            body.raycastTarget = true;     // a tap on the card itself does not close it
            Centre(body.rectTransform, look.size, Vector2.zero);

            // The ribbon across the top, the title bent to follow it.
            const float ribbonW = 600f;
            float ribbonH = look.ribbon != null ? ribbonW * look.ribbon.rect.height / look.ribbon.rect.width : 170f;
            RectTransform ribbonRt = _card;
            if (look.ribbon != null)
            {
                var ribbon = UiFactory.Panel(_card, "Ribbon", Color.white, look.ribbon);
                ribbon.type = Image.Type.Simple;
                ribbon.raycastTarget = false;
                ribbonRt = ribbon.rectTransform;
                Centre(ribbonRt, new Vector2(ribbonW, ribbonH), new Vector2(0f, look.size.y * 0.5f - 73f));
            }
            var titleRt = UiFactory.Rect(ribbonRt, "Title");
            titleRt.anchorMin = new Vector2(0f, 0.66f);
            titleRt.anchorMax = new Vector2(1f, 0.66f);
            titleRt.sizeDelta = new Vector2(0f, 100f);
            var title = UiFactory.Label(titleRt, "Label", "SETTINGS", 56f, Color.white);
            UiFactory.ShrinkToFit(title, 28f, 60f);
            title.fontStyle = FontStyles.Bold;
            title.textWrappingMode = TextWrappingModes.NoWrap;
            title.outlineWidth = 0.22f;
            title.outlineColor = look.titleRim;
            title.gameObject.AddComponent<CurvedText>().radius = 2.05f * ribbonW;

            // Sound and Music, each a row with its icon, its name and an on/off switch.
            float up = Room * 0.5f;
            Row("Sound", look.soundIcon, look.soundOffIcon, new Vector2(0f, 62f + up), GameSound.SoundOn,
                delegate (bool on) { GameSound.SoundOn = on; });
            Row("Music", look.musicIcon, look.musicOffIcon, new Vector2(0f, -52f + up), GameSound.MusicOn,
                delegate (bool on) { GameSound.MusicOn = on; });

            // Restore Purchases, under the switches: the stores ask for it, for whatever was
            // bought once and kept (a new phone, the game installed again).
            var restore = UiFactory.PillButton(_card, "RestorePurchases", UiFactory.Pill.Sand,
                                               RestoreSize, RestoreWord, null, Restore);
            Centre((RectTransform)restore.transform, RestoreSize, new Vector2(0f, -52f + up - 110f));
            _restoreLabel = restore.GetComponentInChildren<TMP_Text>();
            // Its results can run longer than its name: they shrink into the same room.
            if (_restoreLabel != null) UiFactory.ShrinkToFit(_restoreLabel, 18f);

            // Ad Privacy: Google's own window of choices about ads, opened again.
            if (_privacy)
            {
                var privacy = UiFactory.PillButton(_card, "AdPrivacy", UiFactory.Pill.Sand,
                                                   RestoreSize, "Ad Privacy", null, RewardedAds.ShowPrivacyChoices);
                Centre((RectTransform)privacy.transform, RestoreSize, new Vector2(0f, -52f + up - 110f - PrivacyRoom));
            }

            // Close: the X alone, under the rows, standing just above the low middle of the
            // grass, clear of the bushes either side. A tap off the card closes it too.
            var x = string.IsNullOrEmpty(look.closeIcon) ? null : UiFactory.LoadIcon(look.closeIcon);
            if (x != null)
            {
                var close = UiFactory.ArtButton(_card, "Close", x, UiFactory.LoadIcon(look.closeIcon + "Pressed"));
                Centre((RectTransform)close.transform, Vector2.one * CloseSize,
                       new Vector2(0f, -look.size.y * 0.5f + CloseAbove));
                close.onClick.AddListener(Close);
                GameAudio.TapOn(close);
            }
        }

        // The X's size, and how far its middle sits above the card's bottom edge: the grass
        // there is about 40 high in the middle, and rises to about 150 in the corners.
        const float CloseSize = 72f, CloseAbove = 95f;

        // How much taller the card is for Restore Purchases, and the button itself.
        const float RestoreRoom = 110f;
        // And for Ad Privacy under it, when it is there.
        const float PrivacyRoom = 100f;
        bool _privacy;
        float Room { get { return RestoreRoom + (_privacy ? PrivacyRoom : 0f); } }
        static readonly Vector2 RestoreSize = new Vector2(420f, 84f);
        const string RestoreWord = "Restore Purchases";
        TMP_Text _restoreLabel;
        float _restoreShown = -1f;      // seconds the result has been on the button; -1 none

        /// <summary>
        /// Asks the store for past purchases; the button says how it went for a moment,
        /// then reads Restore Purchases again.
        /// </summary>
        void Restore()
        {
            if (_restoreShown >= 0f) return;
            SayOnRestore("Restoring\u2026");
            Purchases.Restore(delegate (Purchases.RestoreResult result)
            {
                if (this == null) return;
                switch (result)
                {
                    case Purchases.RestoreResult.Restored: SayOnRestore("Purchases restored!"); GameAudio.Play(Sfx.SavePoint); break;
                    case Purchases.RestoreResult.NothingToRestore: SayOnRestore("Nothing to restore"); break;
                    case Purchases.RestoreResult.NotConnected: SayOnRestore("Store not ready yet"); break;
                    default: SayOnRestore("Couldn\u2019t reach the store"); break;
                }
            });
        }

        void SayOnRestore(string words)
        {
            if (_restoreLabel != null) _restoreLabel.text = words;
            _restoreShown = 0f;
        }

        class Switch
        {
            public RectTransform Knob, Shadow;
            public Image Track;
            public TMP_Text OnLabel, OffLabel;
            public bool Value;
            public float T;     // 0 off, 1 on, sliding between
        }

        readonly List<Switch> _switches = new List<Switch>();

        /// <summary>A row on the modal: an icon, a name, and an on/off switch for it. With an
        /// <paramref name="offIcon"/>, the icon changes to it while the switch is off.</summary>
        void Row(string name, string icon, string offIcon, Vector2 at, bool value, Action<bool> set)
        {
            var row = UiFactory.Panel(_card, name + "Row", new Color(1f, 0.97f, 0.91f, 1f));
            row.pixelsPerUnitMultiplier = 20f / 26f;
            row.raycastTarget = false;
            Centre(row.rectTransform, new Vector2(520f, 96f), at);
            var r = row.rectTransform;

            var sprite = UiFactory.LoadIcon(icon);
            var offSprite = string.IsNullOrEmpty(offIcon) ? null : UiFactory.LoadIcon(offIcon);
            if (offSprite == null) offSprite = sprite;
            Image iconImage = null;
            if (sprite != null)
            {
                var i = UiFactory.Panel(r, "Icon", Color.white, value ? sprite : offSprite);
                iconImage = i;
                i.type = Image.Type.Simple;
                i.preserveAspect = true;
                i.raycastTarget = false;
                Centre(i.rectTransform, new Vector2(72f, 72f), new Vector2(-206f, 0f));
            }
            var labelRt = UiFactory.Rect(r, "Name");
            Centre(labelRt, new Vector2(220f, 80f), new Vector2(-50f, 0f));
            var label = UiFactory.Label(labelRt, "Label", name, 40f, _look.textColor);
            label.fontStyle = FontStyles.Bold;
            label.alignment = TextAlignmentOptions.Left;

            // The switch: a pill track, green when on, with a white knob that slides.
            var sw = new Switch { Value = value, T = value ? 1f : 0f };
            var track = UiFactory.Panel(r, "Switch", _look.button);
            track.pixelsPerUnitMultiplier = 20f / 32f;
            track.raycastTarget = true;
            Centre(track.rectTransform, new Vector2(140f, 64f), new Vector2(174f, 0f));
            sw.Track = track;
            sw.OnLabel = SwitchWord(track.rectTransform, "ON", -26f);
            sw.OffLabel = SwitchWord(track.rectTransform, "OFF", 24f);
            var shadow = UiFactory.Panel(track.rectTransform, "KnobShadow", new Color(0f, 0f, 0f, 0.18f));
            shadow.pixelsPerUnitMultiplier = 20f / 26f;
            shadow.raycastTarget = false;
            var knob = UiFactory.Panel(track.rectTransform, "Knob", Color.white);
            knob.pixelsPerUnitMultiplier = 20f / 26f;
            knob.raycastTarget = false;
            // The shadow was made first, so it is drawn under the knob; it follows it.
            Centre(knob.rectTransform, new Vector2(52f, 52f), Vector2.zero);
            Centre(shadow.rectTransform, new Vector2(52f, 52f), new Vector2(0f, -4f));
            sw.Knob = knob.rectTransform;
            sw.Shadow = shadow.rectTransform;

            var btn = track.gameObject.AddComponent<Button>();
            btn.targetGraphic = track;
            btn.transition = Selectable.Transition.None;
            btn.navigation = new Navigation { mode = Navigation.Mode.None };
            btn.onClick.AddListener(delegate
            {
                sw.Value = !sw.Value;
                if (iconImage != null) iconImage.sprite = sw.Value ? sprite : offSprite;
                if (set != null) set(sw.Value);
                GameAudio.Play(Sfx.Tap);
            });
            _switches.Add(sw);
        }

        static TMP_Text SwitchWord(RectTransform track, string word, float x)
        {
            var rt = UiFactory.Rect(track, word);
            Centre(rt, new Vector2(70f, 64f), new Vector2(x, 0f));
            var t = UiFactory.Label(rt, "Label", word, 24f, Color.white);
            t.fontStyle = FontStyles.Bold;
            t.raycastTarget = false;
            return t;
        }

        void Update()
        {
            Step(Time.unscaledDeltaTime);
        }

        void Step(float dt)
        {
            // A restore's result stays on its button a moment, then the button reads as before.
            if (_restoreShown >= 0f)
            {
                _restoreShown += dt;
                if (_restoreShown > 2.5f)
                {
                    _restoreShown = -1f;
                    if (_restoreLabel != null) _restoreLabel.text = RestoreWord;
                }
            }

            // The card pops in as the game's cards do: a quick grow with an overshoot.
            _age += dt;
            float t = Mathf.Clamp01(_age / 0.35f);
            const float c = 1.6f;
            float k = t - 1f;
            float s = Mathf.LerpUnclamped(0.7f, 1f, 1f + (c + 1f) * k * k * k + c * k * k);
            if (_card != null) _card.localScale = new Vector3(s, s, 1f);
            var d = _look.dim;
            d.a *= Mathf.Clamp01(_age / 0.2f);
            if (_dim != null) _dim.color = d;

            // Each switch's knob slides to its side; its colour and words fade across.
            var off = new Color(0.74f, 0.70f, 0.64f, 1f);
            foreach (var sw in _switches)
            {
                sw.T = Mathf.MoveTowards(sw.T, sw.Value ? 1f : 0f, dt * 7f);
                float e = Mathf.SmoothStep(0f, 1f, sw.T);
                var at = new Vector2(Mathf.Lerp(-38f, 38f, e), 0f);
                sw.Knob.anchoredPosition = at;
                sw.Shadow.anchoredPosition = at + new Vector2(0f, -4f);
                sw.Track.color = Color.Lerp(off, _look.button, e);
                SetAlpha(sw.OnLabel, e);
                SetAlpha(sw.OffLabel, 1f - e);
            }
        }

        static void SetAlpha(TMP_Text t, float a)
        {
            var c = t.color;
            c.a = a;
            t.color = c;
        }

        static void Centre(RectTransform rt, Vector2 size, Vector2 at)
        {
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = size;
            rt.anchoredPosition = at;
        }
    }
}
