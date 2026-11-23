using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace PawType
{
    /// <summary>
    /// The home screen's buttons: a big Play in the middle, and Themes, Shop and Watch Ads
    /// in a row under it, with a bubble over Watch Ads saying what the ads earn. The coin
    /// count sits top right with a + for the shop.
    ///
    /// The buttons are drawn art (Resources/Home), all cut from one sheet, so they are laid
    /// out as they sit on that sheet, scaled by <see cref="artScale"/>, around Play's middle,
    /// which is the play slot's middle. The art is blank; each button's icon (cut from the
    /// mock-up) and word are put on its face here, so the words can change. Every button squashes when pressed; Play also
    /// breathes and a shine sweeps across it now and then.
    ///
    /// Watch Ads plays a rewarded ad (see <see cref="RewardedAds"/>); every
    /// <see cref="adsPerSavePoint"/> ads watched bank one Save Point.
    /// </summary>
    public class HomeScreenMenu : MonoBehaviour
    {
        [Header("Scene refs")]
        [Tooltip("Empty container the buttons are built around: Play sits on its middle.")]
        [SerializeField] RectTransform playSlot;

        [Header("Behaviour")]
        [SerializeField] string sceneToLoad = "GameScreen";
        [Tooltip("What Themes opens: where the player chooses their animal, keyboard and key sound.")]
        [SerializeField] string themesScene = "Theme";
        [SerializeField] string shopScene = "Shop";

        [Header("Watch Ads")]
        [Tooltip("Ads to watch for one Save Point.")]
        [SerializeField, Min(1)] int adsPerSavePoint = 2;
        [SerializeField] string savePointName = "SavePoint";
        [SerializeField] Color bubbleText = new Color(0.45f, 0.23f, 0.07f, 1f);
        [Tooltip("The bubble's words; the bubble widens to fit them.")]
        [SerializeField] float bubbleWordsSize = 28f;

        [Header("Layout")]
        [Tooltip("Canvas units per pixel of the button art.")]
        [SerializeField] float artScale = 0.49f;
        [Tooltip("The Watch Ads bubble, bigger than the rest so its words read.")]
        [SerializeField] float bubbleScale = 1.2f;

        [Header("Logo")]
        [Tooltip("How much of the screen's width the logo may take.")]
        [SerializeField, Range(0.4f, 1f)] float logoWidth = 0.86f;
        [Tooltip("The gap between the logo and Play, in canvas units.")]
        [SerializeField] float logoClearance = 110f;
        [Tooltip("Room kept clear at the top of the screen, for the coin count and Settings.")]
        [SerializeField] float logoHeadroom = 240f;

        [Header("Settings")]
        [Tooltip("The Settings button under the coin count: its art, normal and pressed " +
                 "(Resources/Icons), size, and where it sits from the top right corner.")]
        [SerializeField] string settingsIcon = "Icons/C_Settings";
        [SerializeField] string settingsIconPressed = "Icons/CP_Settings";
        [SerializeField] float settingsSize = 84f;
        [SerializeField] Vector2 settingsFromCorner = new Vector2(28f, 116f);
        [SerializeField] float settingsCaptionSize = 24f;
        [Tooltip("The Sound and Music rows' icons (Resources/Icons), as on the game's buttons.")]
        [SerializeField] string soundIcon = "Icons/C_Sound";
        [SerializeField] string musicIcon = "Icons/C_NoteON1";

        [Header("Settings modal")]
        [Tooltip("The level card's art, so the modal matches the game's cards.")]
        [SerializeField] Sprite modalCard;
        [SerializeField] Sprite modalRibbon;
        [SerializeField] Vector2 modalSize = new Vector2(640f, 560f);
        [SerializeField] Color modalTint = new Color(0.96f, 0.92f, 0.87f, 1f);
        [SerializeField] Color modalTitleRim = new Color(0.20f, 0.42f, 0.08f, 1f);
        [SerializeField] Color modalTextColor = new Color(0.36f, 0.22f, 0.12f, 1f);
        [SerializeField] Color modalButton = new Color(0.43f, 0.71f, 0.25f, 1f);
        [SerializeField] Color modalDim = new Color(0f, 0f, 0f, 0.6f);

        [Header("Play button motion")]
        [Tooltip("How much it grows and shrinks as it breathes.")]
        [SerializeField, Range(0f, 0.1f)] float breathe = 0.03f;
        [Tooltip("Seconds for one breath.")]
        [SerializeField] float breathTime = 1.8f;
        [Tooltip("Seconds between shines across it.")]
        [SerializeField] float shineEvery = 2.6f;
        [Tooltip("How far a button squashes while held down.")]
        [SerializeField, Range(0f, 0.2f)] float pressSquash = 0.07f;

        // Where each piece sits on the art sheet (pixels, from its top left), and Play's middle.
        static readonly Rect PlayArt = new Rect(52f, 49f, 1434f, 458f);
        static readonly Rect ThemesArt = new Rect(2f, 645f, 538f, 267f);
        static readonly Rect ShopArt = new Rect(541f, 632f, 487f, 280f);
        static readonly Rect AdsArt = new Rect(1021f, 664f, 514f, 255f);
        static readonly Rect BubbleArt = new Rect(1123f, 500f, 407f, 192f);
        static readonly Vector2 BubbleTail = new Vector2(1188f, 688f);     // its tail's tip
        static readonly Vector2 PlayMiddle = new Vector2(769f, 278f);
        // In the bubble's art (pixels): the icon's size and middle, where the words start and
        // how tall their box is, and the room from where they end to the art's right edge
        // (padding, the round end, the rays).
        const float BubbleIcon = 80f, BubbleWordsLeft = 130f, BubbleWordsTop = 28f,
                    BubbleWordsHeight = 124f, BubbleWordsRight = 103f;
        static readonly Vector2 BubbleIconAt = new Vector2(78f, 92f);

        /// <summary>
        /// What a button shows on its face: an icon and a word beside it, centred together
        /// on the face's middle. Sizes are in the art's pixels.
        /// </summary>
        struct Face
        {
            public string Icon, Label;
            public Vector2 Middle;          // the face's middle, from the art's top left
            public float Width;             // how wide the face is; icon and word stay inside
            public float IconHeight, FontSize, Gap, OutlineWidth, LineSpacing;
            public Color Text, Outline;
        }

        static readonly Face PlayFace = new Face
        {
            Icon = "HomeIconPlay", Label = "Play", Middle = new Vector2(720f, 200f), Width = 1145f,
            IconHeight = 175f, FontSize = 230f, Gap = 48f,
            Text = new Color(0.13f, 0.4f, 0.04f), Outline = new Color(1f, 0.99f, 0.93f), OutlineWidth = 0.12f
        };
        static readonly Face ThemesFace = new Face
        {
            Icon = "HomeIconThemes", Label = "Themes", Middle = new Vector2(285f, 145f), Width = 465f,
            IconHeight = 118f, FontSize = 90f, Gap = 14f,
            Text = new Color(0.42f, 0.22f, 0.08f), Outline = new Color(1f, 0.97f, 0.9f), OutlineWidth = 0f
        };
        static readonly Face ShopFace = new Face
        {
            Icon = "HomeIconShop", Label = "Shop", Middle = new Vector2(238f, 153f), Width = 450f,
            IconHeight = 112f, FontSize = 96f, Gap = 16f,
            Text = Color.white, Outline = new Color(0.62f, 0.29f, 0.03f), OutlineWidth = 0.2f
        };
        static readonly Face AdsFace = new Face
        {
            Icon = "HomeIconAds", Label = "Watch\nAds", Middle = new Vector2(235f, 131f), Width = 445f,
            IconHeight = 138f, FontSize = 74f, Gap = 14f, LineSpacing = -22f,
            Text = Color.white, Outline = new Color(0.36f, 0.13f, 0.58f), OutlineWidth = 0.2f
        };

        class Pressable
        {
            public RectTransform Rt;
            public PressHold Hold;
            public float Squash;
            public bool Breathes;
        }

        MenuPages _pages;
        RectTransform _canvas, _bubble, _adsButton;
        UiShine _shine;
        readonly List<Pressable> _pressables = new List<Pressable>();
        float _time, _shineAt = 0.8f;
        TMP_Text _toast;
        float _toastAge = 99f;
        Vector2 _bubbleAt, _logoAt;
        RectTransform _logo;

        void Start()
        {
            UiFactory.WarnIfTmpMissing();
            if (playSlot == null)
            {
                Debug.LogError("[PawType] HomeScreenMenu has no playSlot assigned; no buttons will appear.", this);
                return;
            }
            var canvas = playSlot.GetComponentInParent<Canvas>();
            _canvas = canvas != null ? (RectTransform)canvas.rootCanvas.transform : playSlot;

            var play = ArtButton("PlayButton", "HomePlay", PlayArt, PlayFace, Play);
            if (play != null)
            {
                _pressables[_pressables.Count - 1].Breathes = true;
                _shine = UiShine.On(play.targetGraphic);
            }
            ArtButton("ThemesButton", "HomeThemes", ThemesArt, ThemesFace, delegate { Load(themesScene); });
            ArtButton("ShopButton", "HomeShop", ShopArt, ShopFace, delegate { Load(shopScene); });
            var ads = ArtButton("WatchAdsButton", "HomeWatchAds", AdsArt, AdsFace, WatchAd);
            if (ads != null) _adsButton = (RectTransform)ads.transform;
            BuildBubble();
            BuildLogo();

            // The coin count, top right, with its + for the shop, and Settings under it.
            if (canvas != null)
            {
                _pages = new MenuPages(_canvas);
                _pages.BuildHome(shopScene);
                BuildSettings();
            }
        }

        /// <summary>
        /// The game's logo above Play: as wide as <see cref="logoWidth"/> allows, smaller if
        /// the space between Play and the coin count is shorter than that.
        /// </summary>
        void BuildLogo()
        {
            var sprite = Resources.Load<Sprite>("Home/HomeLogo");
            if (sprite == null) return;
            var img = UiFactory.Panel(playSlot, "Logo", Color.white, sprite);
            img.type = Image.Type.Simple;
            img.preserveAspect = true;
            img.raycastTarget = false;
            _logo = img.rectTransform;
            _logo.anchorMin = _logo.anchorMax = new Vector2(0.5f, 0.5f);
            _logo.pivot = new Vector2(0.5f, 0f);

            float aspect = sprite.rect.width / Mathf.Max(1f, sprite.rect.height);
            float playTop = Place(PlayArt.center).y + PlayArt.height * 0.5f * artScale;
            float bottom = playTop + logoClearance;
            float roomHigh = Mathf.Max(100f, _canvas.rect.height * 0.5f - logoHeadroom - bottom);
            float w = Mathf.Max(300f, _canvas.rect.width) * logoWidth;
            float h = w / aspect;
            if (h > roomHigh) { h = roomHigh; w = h * aspect; }
            _logo.sizeDelta = new Vector2(w, h);
            _logoAt = new Vector2(0f, bottom);
            _logo.anchoredPosition = _logoAt;
            _logo.SetAsFirstSibling();
        }

        /// <summary>
        /// The Settings button, under the coin count, in the same art as the game's, with
        /// its name under it. It opens the Settings modal.
        /// </summary>
        void BuildSettings()
        {
            var normal = UiFactory.LoadIcon(settingsIcon);
            if (normal == null) return;
            var b = UiFactory.ArtButton(_canvas, "Settings", normal, UiFactory.LoadIcon(settingsIconPressed));
            var rt = (RectTransform)b.transform;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(1f, 1f);
            rt.sizeDelta = new Vector2(settingsSize, settingsSize);
            rt.anchoredPosition = new Vector2(-settingsFromCorner.x, -settingsFromCorner.y);
            b.onClick.AddListener(OpenSettings);
            GameAudio.TapOn(b);

            // Its name under it, so it reads as Settings and not just a gear.
            var caption = UiFactory.Label(rt, "Caption", "Settings", settingsCaptionSize, Color.white);
            caption.fontStyle = FontStyles.Bold;
            caption.alignment = TextAlignmentOptions.Center;
            caption.textWrappingMode = TextWrappingModes.NoWrap;
            caption.outlineWidth = 0.25f;
            caption.outlineColor = modalTextColor;
            caption.raycastTarget = false;
            var c = caption.rectTransform;
            c.anchorMin = c.anchorMax = new Vector2(0.5f, 0f);
            c.pivot = new Vector2(0.5f, 1f);
            c.sizeDelta = new Vector2(settingsSize * 2f, settingsCaptionSize * 1.4f);
            c.anchoredPosition = new Vector2(0f, 2f);
        }

        // ------------------------------------------------------------------ settings modal

        RectTransform _modal, _modalCard;
        Image _modalDimImage;
        float _modalAge = 99f;
        bool _modalOpen;

        void OpenSettings()
        {
            if (_modal == null) BuildSettingsModal();
            _modal.gameObject.SetActive(true);
            _modal.SetAsLastSibling();
            _modalOpen = true;
            _modalAge = 0f;
            StepModal(0f);
        }

        void CloseSettings()
        {
            _modalOpen = false;
            if (_modal != null) _modal.gameObject.SetActive(false);
        }

        /// <summary>
        /// The Settings modal, in the same dress as the game's level card: the cream card,
        /// the green ribbon with its title bent along it, and a green button in the
        /// CONTINUE button's style. Tapping outside the card closes it too.
        /// </summary>
        void BuildSettingsModal()
        {
            var dim = UiFactory.Panel(_canvas, "SettingsModal", modalDim, UiFactory.SolidRect());
            dim.raycastTarget = true;
            _modalDimImage = dim;
            _modal = dim.rectTransform;
            _modal.anchorMin = Vector2.zero;
            _modal.anchorMax = Vector2.one;
            _modal.offsetMin = _modal.offsetMax = Vector2.zero;
            var dimButton = dim.gameObject.AddComponent<Button>();
            dimButton.transition = Selectable.Transition.None;
            dimButton.navigation = new Navigation { mode = Navigation.Mode.None };
            dimButton.onClick.AddListener(CloseSettings);

            _modalCard = UiFactory.Rect(_modal, "Card");
            Centre(_modalCard, modalSize, Vector2.zero);
            Image body;
            if (modalCard != null)
            {
                body = UiFactory.Panel(_modalCard, "Body", modalTint, modalCard);
                body.type = Image.Type.Sliced;
            }
            else
            {
                body = UiFactory.Panel(_modalCard, "Body", modalTint);
                body.pixelsPerUnitMultiplier = 20f / 40f;
            }
            body.raycastTarget = true;     // a tap on the card itself does not close it
            Centre(body.rectTransform, modalSize, Vector2.zero);

            // The ribbon across the top, the title bent to follow it.
            const float ribbonW = 600f;
            float ribbonH = modalRibbon != null ? ribbonW * modalRibbon.rect.height / modalRibbon.rect.width : 170f;
            RectTransform ribbonRt = _modalCard;
            if (modalRibbon != null)
            {
                var ribbon = UiFactory.Panel(_modalCard, "Ribbon", Color.white, modalRibbon);
                ribbon.type = Image.Type.Simple;
                ribbon.raycastTarget = false;
                ribbonRt = ribbon.rectTransform;
                Centre(ribbonRt, new Vector2(ribbonW, ribbonH), new Vector2(0f, modalSize.y * 0.5f - 73f));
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
            title.outlineColor = modalTitleRim;
            title.gameObject.AddComponent<CurvedText>().radius = 2.05f * ribbonW;

            // Sound and Music, each a row with its icon, its name and an on/off switch.
            SettingRow("Sound", soundIcon, new Vector2(0f, 62f), GameSound.SoundOn,
                       delegate (bool on) { GameSound.SoundOn = on; });
            SettingRow("Music", musicIcon, new Vector2(0f, -52f), GameSound.MusicOn,
                       delegate (bool on) { GameSound.MusicOn = on; });

            // CLOSE: a green pill on a darker lip, inside a paler rim, as CONTINUE is.
            float by = -modalSize.y * 0.5f + 110f;
            var lip = UiFactory.Panel(_modalCard, "ButtonLip", new Color(0.30f, 0.53f, 0.15f, 1f));
            lip.pixelsPerUnitMultiplier = 20f / 52f;
            Centre(lip.rectTransform, new Vector2(340f, 104f), new Vector2(0f, by - 8f));
            var rim = UiFactory.Panel(_modalCard, "ButtonRim", new Color(0.70f, 0.87f, 0.45f, 1f));
            rim.pixelsPerUnitMultiplier = 20f / 56f;
            Centre(rim.rectTransform, new Vector2(340f, 104f), new Vector2(0f, by));
            var face = UiFactory.Panel(_modalCard, "Close", modalButton);
            face.pixelsPerUnitMultiplier = 20f / 44f;
            Centre(face.rectTransform, new Vector2(324f, 88f), new Vector2(0f, by));
            face.raycastTarget = true;
            var btn = face.gameObject.AddComponent<Button>();
            btn.targetGraphic = face;
            var colors = btn.colors;
            colors.pressedColor = new Color(0.85f, 0.85f, 0.85f, 1f);
            btn.colors = colors;
            btn.navigation = new Navigation { mode = Navigation.Mode.None };
            btn.onClick.AddListener(CloseSettings);
            GameAudio.TapOn(btn);
            var label = UiFactory.Label(face.rectTransform, "Label", "CLOSE", 42f, Color.white);
            UiFactory.ShrinkToFit(label, 22f, 24f);
            label.fontStyle = FontStyles.Bold;
            label.characterSpacing = 4f;
        }

        class Switch
        {
            public RectTransform Knob;
            public Image Track;
            public TMP_Text OnLabel, OffLabel;
            public bool Value;
            public float T;     // 0 off, 1 on, sliding between
        }

        readonly List<Switch> _switches = new List<Switch>();

        /// <summary>A row on the modal: an icon, a name, and an on/off switch for it.</summary>
        void SettingRow(string name, string icon, Vector2 at, bool value, Action<bool> set)
        {
            var row = UiFactory.Panel(_modalCard, name + "Row", new Color(1f, 0.97f, 0.91f, 1f));
            row.pixelsPerUnitMultiplier = 20f / 26f;
            row.raycastTarget = false;
            Centre(row.rectTransform, new Vector2(520f, 96f), at);
            var r = row.rectTransform;

            var sprite = UiFactory.LoadIcon(icon);
            if (sprite != null)
            {
                var i = UiFactory.Panel(r, "Icon", Color.white, sprite);
                i.type = Image.Type.Simple;
                i.preserveAspect = true;
                i.raycastTarget = false;
                Centre(i.rectTransform, new Vector2(72f, 72f), new Vector2(-206f, 0f));
            }
            var labelRt = UiFactory.Rect(r, "Name");
            Centre(labelRt, new Vector2(220f, 80f), new Vector2(-50f, 0f));
            var label = UiFactory.Label(labelRt, "Label", name, 40f, modalTextColor);
            label.fontStyle = FontStyles.Bold;
            label.alignment = TextAlignmentOptions.Left;

            // The switch: a pill track, green when on, with a white knob that slides.
            var sw = new Switch { Value = value, T = value ? 1f : 0f };
            var track = UiFactory.Panel(r, "Switch", modalButton);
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
            var shadowRt = shadow.rectTransform;

            var btn = track.gameObject.AddComponent<Button>();
            btn.targetGraphic = track;
            btn.transition = Selectable.Transition.None;
            btn.navigation = new Navigation { mode = Navigation.Mode.None };
            btn.onClick.AddListener(delegate
            {
                sw.Value = !sw.Value;
                if (set != null) set(sw.Value);
                GameAudio.Play(Sfx.Tap);
            });
            _switches.Add(sw);
            _knobShadows.Add(shadowRt);
            StepSwitches(0f);
        }

        readonly List<RectTransform> _knobShadows = new List<RectTransform>();

        static TMP_Text SwitchWord(RectTransform track, string word, float x)
        {
            var rt = UiFactory.Rect(track, word);
            Centre(rt, new Vector2(70f, 64f), new Vector2(x, 0f));
            var t = UiFactory.Label(rt, "Label", word, 24f, Color.white);
            t.fontStyle = FontStyles.Bold;
            t.raycastTarget = false;
            return t;
        }

        /// <summary>Slides each switch's knob towards its side, and fades its colour and words.</summary>
        void StepSwitches(float dt)
        {
            var off = new Color(0.74f, 0.70f, 0.64f, 1f);
            for (int i = 0; i < _switches.Count; i++)
            {
                var sw = _switches[i];
                sw.T = Mathf.MoveTowards(sw.T, sw.Value ? 1f : 0f, dt * 7f);
                float e = Mathf.SmoothStep(0f, 1f, sw.T);
                var at = new Vector2(Mathf.Lerp(-38f, 38f, e), 0f);
                sw.Knob.anchoredPosition = at;
                if (i < _knobShadows.Count) _knobShadows[i].anchoredPosition = at + new Vector2(0f, -4f);
                sw.Track.color = Color.Lerp(off, modalButton, e);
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

        /// <summary>The modal pops in as the game's cards do: a quick grow with an overshoot.</summary>
        void StepModal(float dt)
        {
            if (!_modalOpen || _modalCard == null) return;
            _modalAge += dt;
            float t = Mathf.Clamp01(_modalAge / 0.35f);
            const float c = 1.6f;
            float k = t - 1f;
            float s = Mathf.LerpUnclamped(0.7f, 1f, 1f + (c + 1f) * k * k * k + c * k * k);
            _modalCard.localScale = new Vector3(s, s, 1f);
            var d = modalDim;
            d.a *= Mathf.Clamp01(_modalAge / 0.2f);
            _modalDimImage.color = d;
        }

        Vector2 Place(Vector2 sheetPoint)
        {
            return new Vector2(sheetPoint.x - PlayMiddle.x, PlayMiddle.y - sheetPoint.y) * artScale;
        }

        Button ArtButton(string name, string art, Rect at, Face face, Action onClick)
        {
            var sprite = Resources.Load<Sprite>("Home/" + art);
            if (sprite == null)
            {
                Debug.LogError("[PawType] Missing home screen art Resources/Home/" + art, this);
                return null;
            }
            var img = UiFactory.Panel(playSlot, name, Color.white, sprite);
            img.type = Image.Type.Simple;
            img.raycastTarget = true;
            var rt = img.rectTransform;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = at.size * artScale;
            rt.anchoredPosition = Place(at.center);

            var btn = img.gameObject.AddComponent<Button>();
            btn.targetGraphic = img;
            var colors = btn.colors;
            colors.pressedColor = new Color(0.88f, 0.88f, 0.88f, 1f);
            colors.fadeDuration = 0.06f;
            btn.colors = colors;
            btn.navigation = new Navigation { mode = Navigation.Mode.None };
            if (onClick != null) btn.onClick.AddListener(delegate { onClick(); });
            GameAudio.TapOn(btn);

            _pressables.Add(new Pressable { Rt = rt, Hold = img.gameObject.AddComponent<PressHold>() });
            Dress(rt, at, face);
            return btn;
        }

        /// <summary>The button's icon and word, side by side, centred on its face.</summary>
        void Dress(RectTransform button, Rect at, Face face)
        {
            float k = artScale;
            var icon = Resources.Load<Sprite>("Home/" + face.Icon);
            float iconH = face.IconHeight * k;
            float iconW = icon != null ? iconH * icon.rect.width / Mathf.Max(1f, icon.rect.height) : 0f;

            var t = UiFactory.Label(button, "Label", face.Label, face.FontSize * k, face.Text);
            t.fontStyle = FontStyles.Bold;
            t.alignment = TextAlignmentOptions.Center;
            t.textWrappingMode = TextWrappingModes.NoWrap;
            t.lineSpacing = face.LineSpacing;
            t.raycastTarget = false;
            if (face.OutlineWidth > 0f)
            {
                t.outlineWidth = face.OutlineWidth;
                t.outlineColor = face.Outline;
            }
            var size = t.GetPreferredValues(t.text);
            float gap = icon != null ? face.Gap * k : 0f;
            float total = iconW + gap + size.x;

            // Too wide for the face: the icon and word shrink together until they fit, with
            // room to spare at the face's round ends.
            float room = face.Width * 0.8f * k;
            if (total > room)
            {
                float fit = room / total;
                t.fontSize *= fit;
                iconW *= fit;
                iconH *= fit;
                gap *= fit;
                size = t.GetPreferredValues(t.text);
                total = iconW + gap + size.x;
            }

            // The face's middle, from the button's centre.
            var middle = new Vector2(face.Middle.x - at.width * 0.5f, at.height * 0.5f - face.Middle.y) * k;
            float left = middle.x - total * 0.5f;

            if (icon != null)
            {
                var i = UiFactory.Panel(button, "Icon", Color.white, icon);
                i.type = Image.Type.Simple;
                i.preserveAspect = true;
                i.raycastTarget = false;
                var irt = i.rectTransform;
                irt.anchorMin = irt.anchorMax = irt.pivot = new Vector2(0.5f, 0.5f);
                irt.sizeDelta = new Vector2(iconW, iconH);
                irt.anchoredPosition = new Vector2(left + iconW * 0.5f, middle.y);
            }
            var trt = t.rectTransform;
            trt.anchorMin = trt.anchorMax = trt.pivot = new Vector2(0.5f, 0.5f);
            trt.sizeDelta = new Vector2(size.x + 8f, Mathf.Max(size.y, face.FontSize * k * 1.3f));
            trt.anchoredPosition = new Vector2(left + iconW + gap + size.x * 0.5f, middle.y);
            t.transform.SetAsLastSibling();
        }

        /// <summary>
        /// The bubble over Watch Ads: a Save Point and what the ads earn. As wide as its
        /// words need: only its plain middle stretches (the art's borders keep the tail,
        /// the round ends and the rays as drawn), so longer words never crowd its edge.
        /// </summary>
        void BuildBubble()
        {
            var sprite = Resources.Load<Sprite>("Home/HomeAdsBubble");
            if (sprite == null) return;
            float k = artScale * bubbleScale;
            var img = UiFactory.Panel(playSlot, "AdsBubble", Color.white, sprite);
            img.type = Image.Type.Sliced;
            // The borders are in the art's pixels; draw them at the bubble's scale.
            img.pixelsPerUnitMultiplier = 1f / Mathf.Max(0.01f, k);
            img.raycastTarget = false;
            _bubble = img.rectTransform;
            _bubble.anchorMin = _bubble.anchorMax = new Vector2(0.5f, 0.5f);

            var icon = Resources.Load<Sprite>("PowerUps/Cards/" + savePointName + "Icon");
            if (icon != null)
            {
                var i = UiFactory.Panel(_bubble, "SavePoint", Color.white, icon);
                i.type = Image.Type.Simple;
                i.preserveAspect = true;
                i.raycastTarget = false;
                var irt = i.rectTransform;
                irt.anchorMin = irt.anchorMax = new Vector2(0f, 1f);
                irt.pivot = new Vector2(0.5f, 0.5f);
                irt.sizeDelta = new Vector2(BubbleIcon, BubbleIcon) * k;
                irt.anchoredPosition = new Vector2(BubbleIconAt.x, -BubbleIconAt.y) * k;
            }

            var area = UiFactory.Rect(_bubble, "Words");
            area.anchorMin = area.anchorMax = new Vector2(0f, 1f);
            area.pivot = new Vector2(0f, 1f);
            var t = UiFactory.Label(area, "Label", "+1 Save Point\n<size=88%>per " + adsPerSavePoint +
                                    (adsPerSavePoint == 1 ? " Ad" : " Ads") + "</size>", bubbleWordsSize, bubbleText);
            t.fontStyle = FontStyles.Bold;
            t.alignment = TextAlignmentOptions.Center;
            t.textWrappingMode = TextWrappingModes.NoWrap;
            t.enableAutoSizing = false;
            t.lineSpacing = -8f;
            var trt = t.rectTransform;
            trt.anchorMin = Vector2.zero;
            trt.anchorMax = Vector2.one;
            trt.offsetMin = trt.offsetMax = Vector2.zero;

            // The words' width, in the art's pixels, decides the bubble's: the words start
            // after the icon and end a little short of the body's right end, past which
            // only the rays are drawn. It grows to the right of its tail; near the screen's
            // edge it slides left instead, its tail still over Watch Ads, and only if even
            // that is not room enough do the words get smaller.
            float half = Mathf.Max(300f, _canvas.rect.width * 0.5f) - 12f;
            float tailOffset = (BubbleTail.x - BubbleArt.x) * k;
            float wantTail = Place(BubbleTail).x;
            float minTail = Place(new Vector2(AdsArt.x + 60f, 0f)).x;
            float words = 0f, width = 0f, left = 0f;
            for (int pass = 0; pass < 2; pass++)
            {
                words = t.GetPreferredValues(t.text).x / k;
                width = Mathf.Max(BubbleArt.width, BubbleWordsLeft + words + BubbleWordsRight) * k;
                left = Mathf.Min(wantTail - tailOffset, half - width);
                left = Mathf.Max(left, minTail - tailOffset);
                float over = left + width - half;
                if (over <= 0.5f) break;
                t.fontSize *= Mathf.Max(0.5f, 1f - over / Mathf.Max(1f, words * k));
            }
            area.anchoredPosition = new Vector2(BubbleWordsLeft, -BubbleWordsTop) * k;
            area.sizeDelta = new Vector2(words, BubbleWordsHeight) * k;
            _bubble.pivot = Vector2.zero;
            _bubble.sizeDelta = new Vector2(width, BubbleArt.height * k);
            _bubbleAt = new Vector2(left, Place(BubbleTail).y);
            _bubble.anchoredPosition = _bubbleAt;
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            if (_pages != null) _pages.Tick(dt);
            _time += dt;
            float breath = Mathf.Sin(_time * Mathf.PI * 2f / Mathf.Max(0.2f, breathTime));

            foreach (var p in _pressables)
            {
                bool down = p.Hold != null && p.Hold.Down;
                p.Squash = Mathf.MoveTowards(p.Squash, down ? 1f : 0f, dt * 12f);
                float s = 1f + (p.Breathes ? breathe * breath : 0f) - pressSquash * p.Squash;
                // Squeezed, it flattens a little more than it narrows.
                p.Rt.localScale = new Vector3(s + pressSquash * 0.3f * p.Squash, s, 1f);
            }

            // The logo floats gently, slower than Play breathes.
            if (_logo != null)
            {
                _logo.anchoredPosition = _logoAt + new Vector2(0f, 5f * Mathf.Sin(_time * 1.3f));
                _logo.localRotation = Quaternion.Euler(0f, 0f, 0.8f * Mathf.Sin(_time * 0.9f));
            }

            // The bubble bobs gently, a beat behind Play's breath.
            if (_bubble != null)
                _bubble.anchoredPosition = _bubbleAt + new Vector2(0f, 4f * Mathf.Sin(_time * 2.4f));

            if (_shine != null && shineEvery > 0f)
            {
                _shineAt -= dt;
                if (_shineAt <= 0f)
                {
                    _shine.Play(0.6f);
                    _shineAt = shineEvery;
                }
            }

            StepToast(dt);
            StepModal(dt);
            StepSwitches(dt);
        }

        // ------------------------------------------------------------------ watch ads

        void WatchAd()
        {
            if (!RewardedAds.Available)
            {
                Toast("No ads right now. Try later!");
                return;
            }
            RewardedAds.Show(_canvas, delegate (bool watched)
            {
                if (!watched) return;
                int ads = Progress.AdsTowardSavePoint + 1;
                if (ads >= adsPerSavePoint)
                {
                    Progress.SetAdsTowardSavePoint(0);
                    Progress.SetBanked(savePointName, Progress.Banked(savePointName) + 1);
                    Toast("+1 Save Point!");
                    GameAudio.Play(Sfx.SavePoint);
                }
                else
                {
                    Progress.SetAdsTowardSavePoint(ads);
                    int left = adsPerSavePoint - ads;
                    Toast(left + (left == 1 ? " more ad" : " more ads") + " for a Save Point");
                    GameAudio.Play(Sfx.Orb);
                }
            });
        }

        /// <summary>A line that floats up from Watch Ads and fades.</summary>
        void Toast(string text)
        {
            if (_toast == null)
            {
                _toast = UiFactory.Label(playSlot, "Toast", "", 34f, Color.white);
                _toast.fontStyle = FontStyles.Bold;
                _toast.alignment = TextAlignmentOptions.Center;
                _toast.textWrappingMode = TextWrappingModes.NoWrap;
                _toast.outlineWidth = 0.25f;
                _toast.outlineColor = new Color(0.35f, 0.16f, 0.45f, 1f);
                _toast.raycastTarget = false;
                var rt = _toast.rectTransform;
                rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
                rt.sizeDelta = new Vector2(800f, 60f);
            }
            _toast.text = text;
            _toast.rectTransform.SetAsLastSibling();
            _toastAge = 0f;
            StepToast(0f);
        }

        void StepToast(float dt)
        {
            if (_toast == null) return;
            _toastAge += dt;
            const float life = 1.8f;
            float k = Mathf.Clamp01(_toastAge / life);
            _toast.gameObject.SetActive(k < 1f);
            if (k >= 1f) return;
            var from = _adsButton != null ? _adsButton.anchoredPosition : Vector2.zero;
            // Centred on the screen's width, so a long line never runs off its edge.
            _toast.rectTransform.anchoredPosition = new Vector2(0f, from.y + 110f + 70f * (1f - (1f - k) * (1f - k)));
            var c = _toast.color;
            c.a = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.6f, 1f, k));
            _toast.color = c;
        }

        void OnDestroy()
        {
            if (_pages != null) _pages.Dispose();
        }

        public void Play()
        {
            Load(sceneToLoad);
        }

        void Load(string scene)
        {
            // Loading by name only works if the scene is in Build Settings, and the failure
            // is otherwise a silent no-op.
            if (string.IsNullOrEmpty(scene) || !Application.CanStreamedLevelBeLoaded(scene))
            {
                Debug.LogError("[PawType] Scene \"" + scene + "\" is not in Build Settings, so it cannot be loaded.", this);
                return;
            }
            SceneManager.LoadScene(scene);
        }
    }
}
