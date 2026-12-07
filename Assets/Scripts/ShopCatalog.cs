using System;
using UnityEngine;

namespace PawType
{
    /// <summary>
    /// What the shop sells besides animals (those live in the animal catalog with their
    /// art): keyboard colour themes and packs of power-up charges. One asset,
    /// Resources/Shop, so prices and themes are tuned in the Inspector.
    /// </summary>
    [CreateAssetMenu(menuName = "Paw Type/Shop Catalog", fileName = "Shop")]
    public class ShopCatalog : ScriptableObject
    {
        [Serializable]
        public class KeyboardTheme
        {
            public string id;
            public string displayName;
            [Tooltip("0 is free and always owned.")]
            public int price;
            [Tooltip("Use the colours set on the keyboard in the game scene, as built. " +
                     "For the original look, so tuning it there keeps working.")]
            public bool keepSceneColours;
            public Color panel = new Color(0.949f, 0.867f, 0.776f, 1f);
            public Color letterFace = new Color(0.992f, 0.922f, 0.859f, 1f);
            public Color letterLip = new Color(0.824f, 0.671f, 0.525f, 1f);
            public Color keyText = new Color(0.294f, 0.137f, 0.016f, 1f);
            public Color specialFace = new Color(0.961f, 0.769f, 0.631f, 1f);
            public Color specialLip = new Color(0.839f, 0.596f, 0.431f, 1f);
            public Color specialText = new Color(0.557f, 0.337f, 0.220f, 1f);
            public Color spaceTop = new Color(0.690f, 0.839f, 0.310f, 1f);
            public Color spaceFace = new Color(0.533f, 0.773f, 0.184f, 1f);
            public Color spaceLip = new Color(0.310f, 0.576f, 0.106f, 1f);
            public Color spaceText = new Color(0.99f, 1f, 0.97f, 1f);
            [Tooltip("Drawn behind the keys in the game, filling the keyboard. Left empty, the " +
                     "keyboard is the plain panel colour.")]
            public Sprite frame;
            [Tooltip("Where the keys sit inside the frame, as shares of it: left, top, right, " +
                     "bottom (top and bottom measured down from the frame's top).")]
            public Vector4 keysArea = new Vector4(0.05f, 0.25f, 0.95f, 0.905f);
            [Tooltip("Where the frame's solid top starts under the animal, as a share of its " +
                     "height down from the frame's top. The animal stands there, not on the " +
                     "see-through strip above it that only holds the corner decorations.")]
            [Range(0f, 0.5f)] public float seat;
            [Tooltip("The theme's colour, taken from its frame: its shop card's border. Left " +
                     "clear, the card keeps the shop's plain border.")]
            public Color cardColor = Color.clear;
            [Tooltip("The letters typed above the keyboard, as keycaps in the theme's own " +
                     "colours: the face's top and bottom, the lip under it, and the letter " +
                     "(outlined in a dark shade of the lip). Left clear, they wear the space " +
                     "bar's colours.")]
            public Color typedTop = Color.clear;
            public Color typedFace = Color.clear;
            public Color typedLip = Color.clear;
            public Color typedText = Color.clear;
            [Tooltip("What its keys give off when pressed: sparkles, paw prints, leaves, snow " +
                     "and so on, each with its own shapes, colours and motion.")]
            public KeyPressStyle pressStyle = KeyPressStyle.Sparkles;
            [Tooltip("Colours for the pressed keys' pieces instead of the style's own. Left " +
                     "empty, the style's own.")]
            public Color[] pressColors = new Color[0];
            [Tooltip("What its keys sound like when typed: Classic is a typewriter; the others " +
                     "match their theme (wood, water drops, bells, a laser...).")]
            public KeySound keySound = KeySound.Typewriter;

            public bool Owned { get { return price <= 0 || Progress.Owns(Progress.KeyboardKind, id); } }

            /// <summary>What it costs: nothing if free; else the shop's one keyboard price if
            /// one is set, or its own.</summary>
            public int Price
            {
                get
                {
                    if (price <= 0) return 0;
                    var c = Load();
                    return c != null && c.keyboardPrice > 0 ? c.keyboardPrice : price;
                }
            }
        }

        [Serializable]
        public class PowerUpPack
        {
            [Tooltip("The power-up's name: Fire, Ice, Slash, Turtle, or SavePoint (used after game over). " +
                     "Its art is Resources/PowerUps/<name>, on <name>Tile if there is one.")]
            public string powerUp;
            public string displayName;
            [Tooltip("Charges the pack adds to the bank.")]
            public int amount = 5;
            public int price = 100;
            [Tooltip("What it does, in a few words, for its shop card.")]
            public string blurb;
            [Tooltip("Its theme colour: the words on its shop card are a dark shade of it.")]
            public Color cardColor = Color.clear;
            [Tooltip("Its card art already has its icon painted in, so none is drawn over it.")]
            public bool iconInCard;
            [Tooltip("Where its name sits on its card, as a share of the card's height down " +
                     "from the top. 0 is the usual place, on the ribbon.")]
            [Range(0f, 0.5f)] public float nameFromTop;
        }

        [Serializable]
        public class Charges
        {
            [Tooltip("Fire, Ice, Slash, Turtle or SavePoint.")]
            public string powerUp;
            public int amount = 5;
        }

        /// <summary>How a deal is paid for.</summary>
        public enum Payment { Coins, RealMoney }

        /// <summary>
        /// A deal on the Deals tab: a bundle of animals, keyboards, power-ups and coins, or
        /// ad removal, paid in coins or (once the stores are set up) real money.
        /// </summary>
        [Serializable]
        public class Deal
        {
            public string id;
            public string displayName;
            [Tooltip("What's in it, in a few words, for its shop card.")]
            public string blurb;
            public Payment payment = Payment.Coins;
            [Tooltip("Paid in coins: what it costs.")]
            public int price;
            [Tooltip("Paid with real money: the price shown, e.g. $1.99, until the store says it.")]
            public string priceLabel;
            [Tooltip("Paid with real money: its product id in the App Store and Google Play.")]
            public string productId;
            [Tooltip("Animals it gives, by id.")]
            public string[] animals = new string[0];
            [Tooltip("Keyboard themes it gives, by id.")]
            public string[] keyboards = new string[0];
            [Tooltip("Animals the player picks for themselves, from those they don't own yet.")]
            public int animalPicks;
            [Tooltip("Keyboards the player picks for themselves, from those they don't own yet.")]
            public int keyboardPicks;
            [Tooltip("Power-up charges it adds to the bank.")]
            public Charges[] powerUps = new Charges[0];
            [Tooltip("Coins it gives.")]
            public int coins;
            [Tooltip("Turns ads off for good.")]
            public bool removesAds;
            [Tooltip("Save Points without end: one is always there when a run would end, and using it takes nothing.")]
            public bool unlimitedSavePoints;
            [Tooltip("Every coin earned in play counts twice, for good.")]
            public bool doubleCoins;
            [Tooltip("Can be bought only once.")]
            public bool oncePerPlayer;
            [Tooltip("Its card's colour.")]
            public Color cardColor = new Color(0.95f, 0.6f, 0.25f, 1f);
        }

        [Tooltip("Points of score per coin earned at the end of a run.")]
        public int pointsPerCoin = 84;
        public string defaultKeyboard = "Classic";
        [Tooltip("One price, in coins, for every keyboard for sale. 0 lets each keyboard have " +
                 "its own price (cheap, standard and rare).")]
        public int keyboardPrice = 1000;
        public KeyboardTheme[] keyboards = new KeyboardTheme[0];
        public PowerUpPack[] powerUps = new PowerUpPack[0];
        [Tooltip("The Deals tab, in order.")]
        public Deal[] deals = new Deal[0];
        [Tooltip("Coins for real money, on the Get Coins card and on a page of their own at the end of the Deals tab: each its coins, price label and product id. " +
                 "Its picture is Resources/Deals/(id)Icon when there is one.")]
        public Deal[] coinPacks = new Deal[0];
        [Tooltip("Coins given for a free pick when the player already owns everything it could be.")]
        public int pickCoins = 1000;
        [Tooltip("Save Points every new player starts with, given once the first time the game runs.")]
        public int startingSavePoints = 3;

        [Header("Stores (RevenueCat)")]
        [Tooltip("RevenueCat's public SDK key for the App Store (starts appl_). Made to ship in " +
                 "the app. Empty: real-money deals show SOON on iPhone.")]
        public string revenueCatAppleKey;
        [Tooltip("RevenueCat's public SDK key for Google Play (starts goog_). Made to ship in " +
                 "the app. Empty: real-money deals show SOON on Android.")]
        public string revenueCatGoogleKey;

        [Header("Ads (AdMob)")]
        [Tooltip("AdMob's rewarded ad unit id for Android (ca-app-pub-.../...). Empty: no ads " +
                 "on Android. The app ids are in Assets > Google Mobile Ads > Settings.")]
        public string adMobAndroidRewardedId;
        [Tooltip("AdMob's rewarded ad unit id for iPhone (ca-app-pub-.../...). Empty: no ads on iPhone.")]
        public string adMobIosRewardedId;

        [Header("Install tracking (Meta, TikTok)")]
        [Tooltip("The Meta app's App ID (developers.facebook.com > the app > App settings > Basic). " +
                 "One app for both phones. Empty, or no client token: no Meta install tracking.")]
        public string metaAppId;
        [Tooltip("The Meta app's Client Token (App settings > Advanced > Security). Made to ship in the app.")]
        public string metaClientToken;
        [Tooltip("TikTok Events Manager > the Android app: its TikTok App ID. Empty, or no app " +
                 "secret: no TikTok install tracking on Android.")]
        public string tikTokAndroidAppId;
        [Tooltip("TikTok Events Manager > the Android app: its App Secret. Made to ship in the app.")]
        public string tikTokAndroidAppSecret;
        [Tooltip("TikTok Events Manager > the iOS app: its TikTok App ID. Empty, or no app secret: " +
                 "no TikTok install tracking on iPhone.")]
        public string tikTokIosAppId;
        [Tooltip("TikTok Events Manager > the iOS app: its App Secret. Made to ship in the app.")]
        public string tikTokIosAppSecret;

        const string ResourcePath = "Shop";
        static ShopCatalog _loaded;

        public static ShopCatalog Load()
        {
            if (_loaded == null) _loaded = Resources.Load<ShopCatalog>(ResourcePath);
            return _loaded;
        }

        public KeyboardTheme FindKeyboard(string id)
        {
            if (keyboards == null) return null;
            for (int i = 0; i < keyboards.Length; i++)
                if (keyboards[i] != null && string.Equals(keyboards[i].id, id, StringComparison.Ordinal))
                    return keyboards[i];
            return null;
        }
    }

    /// <summary>The keyboard theme in use, kept on the device.</summary>
    public static class KeyboardChoice
    {
        const string Key = "PawType.Keyboard";

        public static string CurrentId
        {
            get
            {
                var c = ShopCatalog.Load();
                return PlayerPrefs.GetString(Key, c != null ? c.defaultKeyboard : "Classic");
            }
        }

        /// <summary>The chosen theme if it is owned; otherwise the default.</summary>
        public static ShopCatalog.KeyboardTheme Current
        {
            get
            {
                var c = ShopCatalog.Load();
                if (c == null) return null;
                var t = c.FindKeyboard(CurrentId);
                if (t != null && t.Owned) return t;
                return c.FindKeyboard(c.defaultKeyboard);
            }
        }

        /// <summary>
        /// Puts this theme on the keyboard, and its own key sound with it; the player can
        /// pick another sound afterwards (<see cref="KeySoundChoice"/>).
        /// </summary>
        public static void Set(string id)
        {
            PlayerPrefs.SetString(Key, id);
            var c = ShopCatalog.Load();
            var t = c != null ? c.FindKeyboard(id) : null;
            if (t != null) KeySoundChoice.Set(t.keySound);
            PlayerPrefs.Save();
        }
    }

    /// <summary>
    /// The sound typed keys make, kept on the device. Choosing a keyboard sets it to that
    /// keyboard's own sound; the player can then choose any other on the Themes screen.
    /// Until anything is chosen, it is the keyboard in use's own sound.
    /// </summary>
    public static class KeySoundChoice
    {
        const string Key = "PawType.KeySound";

        public static KeySound Current
        {
            get
            {
                var t = KeyboardChoice.Current;
                int own = t != null ? (int)t.keySound : 0;
                int v = PlayerPrefs.GetInt(Key, own);
                return System.Enum.IsDefined(typeof(KeySound), v) ? (KeySound)v : (KeySound)own;
            }
        }

        public static void Set(KeySound sound)
        {
            PlayerPrefs.SetInt(Key, (int)sound);
            PlayerPrefs.Save();
        }
    }
}
