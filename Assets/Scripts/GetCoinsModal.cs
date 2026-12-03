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
            // An ad can finish loading, or run out, while the card is open.
            RewardedAds.Changed += m.ShowLeft;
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
            RewardedAds.Changed -= ShowLeft;
        }

        void Build()
        {
            var look = _look;
            var shopData = ShopCatalog.Load();
            var packs = shopData != null && shopData.coinPacks != null ? shopData.coinPacks : new ShopCatalog.Deal[0];
            bool hasPacks = packs.Length > 0;
            // Taller with coin packs: a heading and two rows of them between the ad and the Shop.
            var size = new Vector2(look.size.x, hasPacks ? 1060f : 640f);
            float top = size.y * 0.5f;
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
            Centre(askRt, new Vector2(540f, 44f), new Vector2(0f, top - 180f));
            var ask = UiFactory.Label(askRt, "Label", "Watch a short ad for coins", 30f, look.textColor);
            ask.fontStyle = FontStyles.Bold;
            UiFactory.ShrinkToFit(ask, 18f);

            _ad = UiFactory.PillButton(_card, "WatchAd", UiFactory.Pill.Orange, new Vector2(380f, 96f),
                                       "+" + _coinsPerAd + " coins", "Icons/PawAds", WatchAd);
            Centre((RectTransform)_ad.transform, new Vector2(380f, 96f), new Vector2(0f, top - 255f));
            _adWord = _ad.GetComponentInChildren<TMP_Text>();

            var leftRt = UiFactory.Rect(_card, "Left");
            Centre(leftRt, new Vector2(540f, 36f), new Vector2(0f, top - 330f));
            _left = UiFactory.Label(leftRt, "Label", "", 24f, look.textColor);
            UiFactory.ShrinkToFit(_left, 16f);

            // Coin packs, for real money, two by two.
            float shopBelow = 405f;
            if (hasPacks)
            {
                var headRt = UiFactory.Rect(_card, "PacksHeading");
                Centre(headRt, new Vector2(540f, 40f), new Vector2(0f, top - 395f));
                var head = UiFactory.Label(headRt, "Label", "Or get a coin pack", 30f, look.textColor);
                head.fontStyle = FontStyles.Bold;
                UiFactory.ShrinkToFit(head, 18f);
                const float tileW = 270f, tileH = 170f, gap = 16f;
                for (int i = 0; i < Mathf.Min(4, packs.Length); i++)
                {
                    float px = (i % 2 == 0 ? -1f : 1f) * (tileW + gap) * 0.5f;
                    float py = top - 520f - (i / 2) * (tileH + gap);
                    PackTile(packs[i], new Vector2(tileW, tileH), new Vector2(px, py));
                }
                shopBelow = 861f;
            }

            // Or the Shop.
            if (_openShop != null)
            {
                var shop = UiFactory.PillButton(_card, "Shop", UiFactory.Pill.Green, new Vector2(380f, 96f),
                                                "Go to Shop", "Icons/PawShop", delegate { var go = _openShop; Close(); go(); });
                Centre((RectTransform)shop.transform, new Vector2(380f, 96f), new Vector2(0f, top - shopBelow));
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

        /// <summary>
        /// A coin pack: its picture (Resources/Deals/(id)Icon, else the coin), how many coins,
        /// its name, and its price on the button. Paid with real money: once a store is
        /// connected (<see cref="Purchases"/>) the button buys it at the store's price; until
        /// then it is tagged SOON. In the editor a tap gives the coins, to try the flow.
        /// </summary>
        void PackTile(ShopCatalog.Deal pack, Vector2 size, Vector2 at)
        {
            var plate = UiFactory.Panel(_card, pack.id, new Color(1f, 0.95f, 0.86f, 1f), UiFactory.RoundedRect());
            plate.type = Image.Type.Sliced;
            plate.pixelsPerUnitMultiplier = 20f / 26f;
            plate.raycastTarget = false;
            var rt = plate.rectTransform;
            Centre(rt, size, at);

            var art = Resources.Load<Sprite>("Deals/" + pack.id + "Icon");
            if (art == null) art = CardArt.Coin();
            var icon = UiFactory.Panel(rt, "Icon", Color.white, art);
            icon.type = Image.Type.Simple;
            icon.preserveAspect = true;
            icon.raycastTarget = false;
            Centre(icon.rectTransform, new Vector2(84f, 84f), new Vector2(-size.x * 0.5f + 58f, 24f));

            var amountRt = UiFactory.Rect(rt, "Coins");
            Centre(amountRt, new Vector2(size.x - 120f, 44f), new Vector2(46f, 42f));
            var amount = UiFactory.Label(amountRt, "Label", pack.coins.ToString("N0"), 36f, CardArt.CoinTextColor);
            amount.fontStyle = FontStyles.Bold;
            amount.alignment = TextAlignmentOptions.Left;
            UiFactory.ShrinkToFit(amount, 18f);
            var nameRt = UiFactory.Rect(rt, "Name");
            Centre(nameRt, new Vector2(size.x - 120f, 32f), new Vector2(46f, 6f));
            var name = UiFactory.Label(nameRt, "Label", string.IsNullOrEmpty(pack.displayName) ? pack.id : pack.displayName, 24f, _look.textColor);
            name.alignment = TextAlignmentOptions.Left;
            UiFactory.ShrinkToFit(name, 14f);

            // Green, as the coin packs' price buttons are on the Shop's Deals tab.
            var price = UiFactory.PillButton(rt, "Price", UiFactory.Pill.Green, new Vector2(size.x - 40f, 58f),
                                             string.IsNullOrEmpty(Purchases.Price(pack)) ? "Soon" : Purchases.Price(pack), null,
                                             delegate { BuyPack(pack); });
            Centre((RectTransform)price.transform, new Vector2(size.x - 40f, 58f), new Vector2(0f, -size.y * 0.5f + 40f));

            if (Purchases.Connected) return;
            var tagRt = UiFactory.Rect(rt, "Soon");
            Centre(tagRt, new Vector2(70f, 26f), new Vector2(size.x * 0.5f - 44f, size.y * 0.5f - 18f));
            var tag = UiFactory.Label(tagRt, "Label", "SOON", 18f, new Color(0.62f, 0.5f, 0.38f, 1f));
            tag.fontStyle = FontStyles.Bold;
        }

        void BuyPack(ShopCatalog.Deal pack)
        {
#if UNITY_EDITOR
            // No store in the editor: give it as if bought, to try the flow.
            Debug.Log("Get Coins: test purchase in the editor, nothing charged: " + pack.id);
            Progress.AddCoins(Mathf.Max(0, pack.coins));
            GameAudio.Play(Sfx.Coin);
#else
            if (Purchases.Connected)
            {
                Purchases.Buy(pack, delegate (Purchases.BuyResult result)
                {
                    if (result == Purchases.BuyResult.Bought) GameAudio.Play(Sfx.Coin);
                    else if (result == Purchases.BuyResult.Failed) GameAudio.Play(Sfx.Denied);
                });
                return;
            }
            // No store yet.
            GameAudio.Play(Sfx.Denied);
#endif
        }

        /// <summary>The ad button and the line under it, as today's count and the ads allow.</summary>
        void ShowLeft()
        {
            int left = Mathf.Max(0, _adsPerDay - Progress.AdCoinsToday);
            bool can = RewardedAds.Available && left > 0;
            _ad.interactable = can;
            if (_adWord != null) _adWord.text = "+" + _coinsPerAd + " coins";
            if (_left == null) return;
            if (left == 0) _left.text = "That's all for today. Come back tomorrow!";
            else if (RewardedAds.Loading) _left.text = "Getting an ad ready\u2026";
            else if (!RewardedAds.Available) _left.text = "No ads right now. Try later!";
            else _left.text = left + (left == 1 ? " ad" : " ads") + " left today";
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
