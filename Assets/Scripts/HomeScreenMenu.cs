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
        [SerializeField] string settingsIcon = "Icons/PawSettings";
        [SerializeField] string settingsIconPressed = "Icons/PawSettingsPressed";
        [SerializeField] float settingsSize = 84f;
        [SerializeField] Vector2 settingsFromCorner = new Vector2(28f, 116f);
        [SerializeField] float settingsCaptionSize = 24f;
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
            Text = Color.white, Outline = new Color(0.62f, 0.29f, 0.03f), OutlineWidth = 0.2f
        };
        static readonly Face AdsFace = new Face
        {
            Icon = "Icons/PawAds", Label = "Watch\nAds", Middle = new Vector2(235f, 131f), Width = 445f,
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
        RectTransform _daily;
        CanvasGroup _dailyGroup;
        float _dailyAge = 99f;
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
            var themes = ArtButton("ThemesButton", "HomeThemes", ThemesArt, ThemesFace, delegate { Load(themesScene); });
            var shop = ArtButton("ShopButton", "HomeShop", ShopArt, ShopFace, delegate { Load(shopScene); });
            if (Progress.UnlimitedSavePoints)
            {
                // Watch Ads only earns Save Points, which are unlimited here: no button, and
                // Themes and Shop slide over to sit centred where the row of three was.
                float rowMiddle = (ThemesArt.center.x + AdsArt.center.x) * 0.5f;
                float pairMiddle = (ThemesArt.center.x + ShopArt.center.x) * 0.5f;
                var by = new Vector2((rowMiddle - pairMiddle) * artScale, 0f);
                if (themes != null) ((RectTransform)themes.transform).anchoredPosition += by;
                if (shop != null) ((RectTransform)shop.transform).anchoredPosition += by;
            }
            else
            {
                var ads = ArtButton("WatchAdsButton", "HomeWatchAds", AdsArt, AdsFace, WatchAd);
                if (ads != null) _adsButton = (RectTransform)ads.transform;
            }
            BuildBubble();
            BuildLogo();

            // The coin count, top right, with its + for the shop, and Settings under it.
            if (canvas != null)
            {
                _pages = new MenuPages(_canvas);
                _pages.BuildHome(OpenGetCoins);
                BuildSettings();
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
        /// The Settings button, under the coin count, with its name under it. It opens the
        /// Settings modal (shared with the game: <see cref="SettingsModal"/>).
        /// </summary>
        void BuildSettings()
        {
            SettingsModal.MakeButton(_canvas, settingsIcon, settingsIconPressed, settingsSize,
                                     settingsCaptionSize, settingsFromCorner, modalTextColor, OpenSettings);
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

        /// <summary>
        /// The bubble over Watch Ads: a Save Point and what the ads earn. As wide as its
        /// words need: only its plain middle stretches (the art's borders keep the tail,
        /// the round ends and the rays as drawn), so longer words never crowd its edge.
        /// </summary>
        void BuildBubble()
        {
            // With unlimited Save Points, ads towards one would earn nothing.
            if (Progress.UnlimitedSavePoints) return;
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
