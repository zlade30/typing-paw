using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PawType
{
    /// <summary>
    /// The card the coin count's + opens: watch a short ad for coins, a few times a day,
    /// or go to the Shop. Dressed as the Settings modal: the cream card, the green ribbon
    /// with GET COINS bent along it, and an X to close; a tap off the card closes it too.
    /// Until the stores are set up there is nothing to buy coins with, so the ad is the
    /// way to more.
    /// </summary>
    public class GetCoinsModal : MonoBehaviour
    {
        public static bool IsOpen { get; private set; }

        SettingsModal.Look _look;
        Image _dim;
        RectTransform _card;
        float _age;
        int _coinsPerAd, _adsPerDay;
        Action _openShop;
        Button _ad;
        TMP_Text _adWord, _left;

        const float CloseSize = 72f, CloseAbove = 95f;

        /// <summary>
        /// Opens over <paramref name="canvas"/>. Each ad watched to the end pays
        /// <paramref name="coinsPerAd"/>, up to <paramref name="adsPerDay"/> a day;
        /// <paramref name="openShop"/> runs for the Shop button.
        /// </summary>
        public static GetCoinsModal Open(RectTransform canvas, SettingsModal.Look look, int coinsPerAd,
                                         int adsPerDay, Action openShop)
        {
            if (canvas == null || IsOpen) return null;
            var dim = UiFactory.Panel(canvas, "GetCoinsModal", look.dim, UiFactory.SolidRect());
            dim.raycastTarget = true;
            var rt = dim.rectTransform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            rt.SetAsLastSibling();
            var own = dim.gameObject.AddComponent<Canvas>();
            own.overrideSorting = true;
            own.sortingOrder = 500;
            dim.gameObject.AddComponent<GraphicRaycaster>();

            var m = dim.gameObject.AddComponent<GetCoinsModal>();
            m._look = look;
            m._dim = dim;
            m._coinsPerAd = Mathf.Max(0, coinsPerAd);
            m._adsPerDay = Mathf.Max(0, adsPerDay);
            m._openShop = openShop;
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

        void OnDestroy() { IsOpen = false; }

        void Build()
        {
            var look = _look;
            var size = new Vector2(look.size.x, 640f);
            var root = (RectTransform)transform;
            var dimButton = gameObject.AddComponent<Button>();
            dimButton.transition = Selectable.Transition.None;
            dimButton.navigation = new Navigation { mode = Navigation.Mode.None };
            dimButton.onClick.AddListener(Close);

            _card = UiFactory.Rect(root, "Card");
            Centre(_card, size, Vector2.zero);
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
            Centre(body.rectTransform, size, Vector2.zero);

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
                Centre(ribbonRt, new Vector2(ribbonW, ribbonH), new Vector2(0f, size.y * 0.5f - 73f));
            }
            var titleRt = UiFactory.Rect(ribbonRt, "Title");
            titleRt.anchorMin = new Vector2(0f, 0.66f);
            titleRt.anchorMax = new Vector2(1f, 0.66f);
            titleRt.sizeDelta = new Vector2(0f, 100f);
            var title = UiFactory.Label(titleRt, "Label", "GET COINS", 56f, Color.white);
            UiFactory.ShrinkToFit(title, 28f, 60f);
            title.fontStyle = FontStyles.Bold;
            title.textWrappingMode = TextWrappingModes.NoWrap;
            title.outlineWidth = 0.22f;
            title.outlineColor = look.titleRim;
            title.gameObject.AddComponent<CurvedText>().radius = 2.05f * ribbonW;

            // Watch an ad: what it pays, on the orange button, and how many are left today.
            var askRt = UiFactory.Rect(_card, "Ask");
            Centre(askRt, new Vector2(540f, 44f), new Vector2(0f, 140f));
            var ask = UiFactory.Label(askRt, "Label", Progress.AdsRemoved ? "No ads for you: just tap for coins" : "Watch a short ad for coins",
                                      30f, look.textColor);
            ask.fontStyle = FontStyles.Bold;
            UiFactory.ShrinkToFit(ask, 18f);

            _ad = UiFactory.PillButton(_card, "WatchAd", UiFactory.Pill.Orange, new Vector2(380f, 96f),
                                       "+" + _coinsPerAd + " coins", "Icons/PawAds", WatchAd);
            Centre((RectTransform)_ad.transform, new Vector2(380f, 96f), new Vector2(0f, 65f));
            _adWord = _ad.GetComponentInChildren<TMP_Text>();

            var leftRt = UiFactory.Rect(_card, "Left");
            Centre(leftRt, new Vector2(540f, 36f), new Vector2(0f, -10f));
            _left = UiFactory.Label(leftRt, "Label", "", 24f, look.textColor);
            UiFactory.ShrinkToFit(_left, 16f);

            // Or the Shop.
            if (_openShop != null)
            {
                var shop = UiFactory.PillButton(_card, "Shop", UiFactory.Pill.Green, new Vector2(380f, 96f),
                                                "Go to Shop", "Icons/PawShop", delegate { var go = _openShop; Close(); go(); });
                Centre((RectTransform)shop.transform, new Vector2(380f, 96f), new Vector2(0f, -85f));
            }

            // Close: the X alone, above the low middle of the grass.
            var x = string.IsNullOrEmpty(look.closeIcon) ? null : UiFactory.LoadIcon(look.closeIcon);
            if (x != null)
            {
                var close = UiFactory.ArtButton(_card, "Close", x, UiFactory.LoadIcon(look.closeIcon + "Pressed"));
                Centre((RectTransform)close.transform, Vector2.one * CloseSize, new Vector2(0f, -size.y * 0.5f + CloseAbove));
                close.onClick.AddListener(Close);
                GameAudio.TapOn(close);
            }
            ShowLeft();
        }

        /// <summary>The ad button and the line under it, as today's count and the ads allow.</summary>
        void ShowLeft()
        {
            int left = Mathf.Max(0, _adsPerDay - Progress.AdCoinsToday);
            bool can = RewardedAds.Available && left > 0;
            _ad.interactable = can;
            if (_adWord != null) _adWord.text = "+" + _coinsPerAd + " coins";
            if (_left == null) return;
            if (!RewardedAds.Available) _left.text = "No ads right now. Try later!";
            else if (left == 0) _left.text = "That's all for today. Come back tomorrow!";
            else _left.text = left + (Progress.AdsRemoved ? "" : left == 1 ? " ad" : " ads") + " left today";
        }

        void WatchAd()
        {
            if (!RewardedAds.Available || Progress.AdCoinsToday >= _adsPerDay) return;
            // Shown inside this card's own canvas, so the ad is drawn over it.
            RewardedAds.Show((RectTransform)transform, delegate (bool watched)
            {
                if (this == null || !watched) return;
                Progress.CountAdCoinsToday();
                Progress.AddCoins(_coinsPerAd);
                GameAudio.Play(Sfx.Coin);
                ShowLeft();
            });
        }

        void Update() { Step(Time.unscaledDeltaTime); }

        void Step(float dt)
        {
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
        }

        static void Centre(RectTransform rt, Vector2 size, Vector2 at)
        {
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = size;
            rt.anchoredPosition = at;
        }
    }
}
