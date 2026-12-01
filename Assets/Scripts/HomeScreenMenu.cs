using System;
using System.Collections.Generic;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace PawType
{
    /// <summary>
    /// The home screen's buttons: a big Play in the middle, and Themes, Shop and Settings
    /// in a row under it. The coin count sits top right with a + for the Get Coins card.
    ///
    /// The buttons are drawn art (Resources/Home), all cut from one sheet, so they are laid
    /// out as they sit on that sheet, scaled by <see cref="artScale"/>, around Play's middle,
    /// which is the play slot's middle. The art is blank; each button's icon (cut from the
    /// mock-up) and word are put on its face here, so the words can change. Every button squashes when pressed; Play also
    /// breathes and a shine sweeps across it now and then.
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

        [Header("Daily reward")]
        [Tooltip("Coins for the first visit each day; each day in a row adds the step, up to the last day.")]
        [SerializeField, Min(0)] int dailyCoins = 50;
        [SerializeField, Min(0)] int dailyStreakStep = 10;
        [SerializeField, Min(1)] int dailyStreakDays = 7;

        [Header("Get Coins")]
        [Tooltip("The coin count's + opens a card: an ad for this many coins, this many times a day.")]
        [SerializeField, Min(0)] int adCoins = 50;
        [SerializeField, Min(0)] int adCoinsPerDay = 3;
        [Tooltip("The dark over the home screen behind the Get Coins card.")]
        [SerializeField] Color getCoinsDim = new Color(0f, 0f, 0f, 0.95f);

        [Header("Layout")]
        [Tooltip("Canvas units per pixel of the button art.")]
        [SerializeField] float artScale = 0.49f;

        [Header("Logo")]
        [Tooltip("How much of the screen's width the logo may take.")]
        [SerializeField, Range(0.4f, 1f)] float logoWidth = 0.86f;
        [Tooltip("The gap between the logo and Play, in canvas units.")]
        [SerializeField] float logoClearance = 110f;
        [Tooltip("Room kept clear at the top of the screen, for the coin count.")]
        [SerializeField] float logoHeadroom = 240f;

        [Header("Settings")]
        [Tooltip("The Sound and Music rows' icons (Resources/Icons): each has one for on and one for off.")]
        [SerializeField] string soundIcon = "Icons/PawSoundOn";
        [SerializeField] string soundOffIcon = "Icons/PawSoundOff";
        [SerializeField] string musicIcon = "Icons/PawMusicOn";
        [SerializeField] string musicOffIcon = "Icons/PawMusicOff";

        [Header("Settings modal")]
        [Tooltip("The level card's art, so the modal matches the game's cards.")]
        [SerializeField] Sprite modalCard;
        [SerializeField] Sprite modalRibbon;
        [SerializeField] Vector2 modalSize = new Vector2(640f, 560f);
        [SerializeField] Color modalTint = new Color(0.96f, 0.92f, 0.87f, 1f);
        [SerializeField] Color modalTitleRim = new Color(0.20f, 0.42f, 0.08f, 1f);
        [SerializeField] Color modalTextColor = new Color(0.36f, 0.22f, 0.12f, 1f);
        [SerializeField] Color modalButton = new Color(0.43f, 0.71f, 0.25f, 1f);
        [SerializeField] Color modalDim = new Color(0f, 0f, 0f, 0.95f);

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
        // Settings sits where the sheet's Watch Ads button was; its art is HomeSettings.
        static readonly Rect SettingsArt = new Rect(1021f, 664f, 514f, 255f);
        static readonly Vector2 PlayMiddle = new Vector2(769f, 278f);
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
            Icon = "Icons/PawPlay", Label = "Play", Middle = new Vector2(720f, 200f), Width = 1145f,
            IconHeight = 230f, FontSize = 230f, Gap = 48f,
            Text = new Color(0.13f, 0.4f, 0.04f), Outline = new Color(1f, 0.99f, 0.93f), OutlineWidth = 0.12f
        };
        static readonly Face ThemesFace = new Face
        {
            Icon = "Icons/PawThemes", Label = "Themes", Middle = new Vector2(285f, 145f), Width = 465f,
            IconHeight = 140f, FontSize = 90f, Gap = 14f,
            Text = new Color(0.42f, 0.22f, 0.08f), Outline = new Color(1f, 0.97f, 0.9f), OutlineWidth = 0f
        };
        static readonly Face ShopFace = new Face
        {
            Icon = "Icons/PawShop", Label = "Shop", Middle = new Vector2(238f, 153f), Width = 450f,
            IconHeight = 165f, FontSize = 96f, Gap = 16f,
            Text = new Color(0.42f, 0.22f, 0.08f), Outline = new Color(1f, 0.97f, 0.9f), OutlineWidth = 0f
        };
        static readonly Face SettingsFace = new Face
        {
            Icon = "Icons/PawSettings", Label = "Settings", Middle = new Vector2(242f, 138f), Width = 440f,
            IconHeight = 128f, FontSize = 80f, Gap = 14f,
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
        RectTransform _canvas;
        UiShine _shine;
        readonly List<Pressable> _pressables = new List<Pressable>();
        float _time, _shineAt = 0.8f;
        RectTransform _daily;
        CanvasGroup _dailyGroup;
        float _dailyAge = 99f;
        Vector2 _logoAt;
        RectTransform _logo;
        Vector2 _logoFor;       // the canvas size the logo was last sized for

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
            ArtButton("SettingsButton", "HomeSettings", SettingsArt, SettingsFace, OpenSettings);
            BuildLogo();

            // The coin count, top right, with its + for the Get Coins card.
            if (canvas != null)
            {
                _pages = new MenuPages(_canvas);
                _pages.BuildHome(OpenGetCoins);
            }
            ClaimDaily();
        }

        /// <summary>
        /// The first time the home screen opens on a day, coins: <see cref="dailyCoins"/>, and
        /// <see cref="dailyStreakStep"/> more for each day in a row before it, up to day
        /// <see cref="dailyStreakDays"/>. A missed day starts the streak again.
        /// </summary>
        void ClaimDaily()
        {
            var today = DateTime.Now.Date;
            string key = today.ToString("yyyyMMdd", CultureInfo.InvariantCulture);
            string last = Progress.DailyDay;
            if (last == key) return;
            DateTime lastDay;
            bool inARow = DateTime.TryParseExact(last, "yyyyMMdd", CultureInfo.InvariantCulture,
                                                 DateTimeStyles.None, out lastDay)
                          && lastDay == today.AddDays(-1);
            int streak = inARow ? Progress.DailyStreak + 1 : 1;
            int day = Mathf.Min(streak, dailyStreakDays);
            int coins = dailyCoins + dailyStreakStep * (day - 1);
            Progress.SetDaily(key, streak);
            if (coins <= 0) return;
            Progress.AddCoins(coins);
            GameAudio.Play(Sfx.Coin);
            DailyBanner(coins, streak);
        }

        /// <summary>
        /// The daily reward's banner: a cream card with a coin, under the logo, saying what was
        /// paid and the streak. It pops in, stays a few seconds and fades.
        /// </summary>
        void DailyBanner(int coins, int streak)
        {
            if (_canvas == null) return;
            var card = UiFactory.Panel(_canvas, "DailyReward", new Color(1f, 0.97f, 0.91f, 0.97f));
            card.pixelsPerUnitMultiplier = 20f / 40f;
            card.raycastTarget = false;
            _daily = card.rectTransform;
            _daily.anchorMin = _daily.anchorMax = new Vector2(0.5f, 1f);
            _daily.pivot = new Vector2(0.5f, 0.5f);
            _daily.sizeDelta = new Vector2(560f, 116f);
            _daily.anchoredPosition = new Vector2(0f, -dailyBannerFromTop);
            _dailyGroup = card.gameObject.AddComponent<CanvasGroup>();
            _dailyGroup.blocksRaycasts = false;

            var coin = UiFactory.Panel(_daily, "Coin", Color.white, CardArt.Coin());
            coin.type = Image.Type.Simple;
            coin.preserveAspect = true;
            coin.raycastTarget = false;
            var crt = coin.rectTransform;
            crt.anchorMin = crt.anchorMax = new Vector2(0f, 0.5f);
            crt.sizeDelta = new Vector2(78f, 78f);
            crt.anchoredPosition = new Vector2(64f, 0f);

            var words = UiFactory.Rect(_daily, "Words");
            words.anchorMin = Vector2.zero;
            words.anchorMax = Vector2.one;
            words.offsetMin = new Vector2(112f, 8f);
            words.offsetMax = new Vector2(-24f, -8f);
            string brown = ColorUtility.ToHtmlStringRGB(modalTextColor);
            string gold = ColorUtility.ToHtmlStringRGB(CardArt.CoinTextColor);
            var t = UiFactory.Label(words, "Label",
                "<color=#" + brown + ">Daily reward: </color><color=#" + gold + ">+" + coins.ToString("N0") + " coins</color>\n" +
                "<size=70%><color=#" + brown + ">" + (streak > 1 ? "Day " + streak + " in a row!" : "Come back tomorrow for more!") + "</color></size>",
                36f, Color.white);
            t.fontStyle = FontStyles.Bold;
            t.richText = true;
            t.alignment = TextAlignmentOptions.Left;
            t.lineSpacing = -6f;
            UiFactory.ShrinkToFit(t, 18f);
            _dailyAge = 0f;
            StepDaily(0f);
        }

        [Tooltip("How far below the top of the screen the daily reward's banner sits.")]
        [SerializeField] float dailyBannerFromTop = 330f;

        void StepDaily(float dt)
        {
            if (_daily == null) return;
            _dailyAge += dt;
            const float pop = 0.35f, stay = 3.2f, fade = 0.5f;
            if (_dailyAge >= pop + stay + fade)
            {
                Destroy(_daily.gameObject);
                _daily = null;
                return;
            }
            float t = Mathf.Clamp01(_dailyAge / pop);
            const float c = 1.6f;
            float k = t - 1f;
            float s = Mathf.LerpUnclamped(0.6f, 1f, 1f + (c + 1f) * k * k * k + c * k * k);
            _daily.localScale = new Vector3(s, s, 1f);
            _dailyGroup.alpha = Mathf.Clamp01(_dailyAge / 0.15f) * (1f - Mathf.Clamp01((_dailyAge - pop - stay) / fade));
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
            _logo.SetAsFirstSibling();
            SizeLogo();
        }

        /// <summary>
        /// The logo as wide as the screen allows and no taller than the room above Play.
        /// Run again whenever the canvas changes size: just after a scene loads it may not
        /// have its final size yet.
        /// </summary>
        void SizeLogo()
        {
            if (_logo == null) return;
            var sprite = _logo.GetComponent<Image>().sprite;
            if (sprite == null) return;
            _logoFor = _canvas.rect.size;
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
        }

        /// <summary>The Get Coins card, dressed as the Settings modal.</summary>
        void OpenGetCoins()
        {
            if (GetCoinsModal.IsOpen || SettingsModal.IsOpen) return;
            var look = SettingsModal.Look.Default;
            look.card = modalCard;
            look.ribbon = modalRibbon;
            look.size = modalSize;
            look.tint = modalTint;
            look.titleRim = modalTitleRim;
            look.textColor = modalTextColor;
            look.button = modalButton;
            look.dim = getCoinsDim;
            GetCoinsModal.Open(_canvas, look, adCoins, adCoinsPerDay, delegate { Load(shopScene); });
        }

        void OpenSettings()
        {
            if (SettingsModal.IsOpen) return;
            var look = SettingsModal.Look.Default;
            look.card = modalCard;
            look.ribbon = modalRibbon;
            look.size = modalSize;
            look.tint = modalTint;
            look.titleRim = modalTitleRim;
            look.textColor = modalTextColor;
            look.button = modalButton;
            look.dim = modalDim;
            look.soundIcon = soundIcon;
            look.soundOffIcon = soundOffIcon;
            look.musicIcon = musicIcon;
            look.musicOffIcon = musicOffIcon;
            SettingsModal.Open(_canvas, look);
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
            DressFace(button, at, face, artScale);
        }

        /// <summary>An art button's icon and word, centred together on its face; <paramref name="k"/>
        /// takes the art's pixels to canvas units.</summary>
        static void DressFace(RectTransform button, Rect at, Face face, float k)
        {
            // A bare name is in Resources/Home; a path (Icons/...) is from Resources itself.
            var icon = Resources.Load<Sprite>(face.Icon.Contains("/") ? face.Icon : "Home/" + face.Icon);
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

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            if (_pages != null) _pages.Tick(dt);
            StepDaily(dt);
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
                if (_canvas != null && _canvas.rect.size != _logoFor) SizeLogo();
                _logo.anchoredPosition = _logoAt + new Vector2(0f, 5f * Mathf.Sin(_time * 1.3f));
                _logo.localRotation = Quaternion.Euler(0f, 0f, 0.8f * Mathf.Sin(_time * 0.9f));
            }

            if (_shine != null && shineEvery > 0f)
            {
                _shineAt -= dt;
                if (_shineAt <= 0f)
                {
                    _shine.Play(0.6f);
                    _shineAt = shineEvery;
                }
            }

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
