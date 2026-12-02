using System;
using UnityEngine;

namespace PawType
{
    /// <summary>
    /// What the player has earned and bought, kept on the device: coins, the animals and
    /// keyboards they own, and power-up charges banked from the shop. Everything that
    /// reads or writes these goes through here, so the keys live in one place.
    /// </summary>
    public static class Progress
    {
        public const string AnimalKind = "Animal";
        public const string KeyboardKind = "Keyboard";

        const string CoinsKey = "PawType.Coins";
        const string OwnedPrefix = "PawType.Owned.";
        const string BankPrefix = "PawType.Bank.";
        const string PickPrefix = "PawType.Pick.";
        const string AdsKey = "PawType.AdsTowardSavePoint";
        const string MilestoneKey = "PawType.MilestonePaid";
        const string DailyDayKey = "PawType.DailyDay";
        const string DailyStreakKey = "PawType.DailyStreak";
        const string AdCoinsDayKey = "PawType.AdCoinsDay";
        const string AdCoinsCountKey = "PawType.AdCoinsCount";
        const string PickDayKey = "PawType.PickDay";
        const string PickItemKey = "PawType.PickItem";
        const string UnlimitedSavesKey = "PawType.UnlimitedSavePoints";
        const string DoubleCoinsKey = "PawType.DoubleCoins";
        const string StartingGiftKey = "PawType.StartingSavePointsGiven";

        /// <summary>The bank name Save Points are kept under, as the game and shop use it.</summary>
        public const string SavePointName = "SavePoint";

        /// <summary>Raised after any change, so a coin counter on screen can follow.</summary>
        public static event Action Changed;

        public static int Coins { get { return Mathf.Max(0, PlayerPrefs.GetInt(CoinsKey, 0)); } }

        /// <summary>
        /// A new player starts with a few Save Points (the shop catalog's
        /// startingSavePoints), given once, the first time the game runs on this device.
        /// </summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void GiveStartingSavePoints()
        {
            if (PlayerPrefs.GetInt(StartingGiftKey, 0) == 1) return;
            var shop = ShopCatalog.Load();
            int n = shop != null ? shop.startingSavePoints : 3;
            if (n > 0) PlayerPrefs.SetInt(BankPrefix + SavePointName, Banked(SavePointName) + n);
            PlayerPrefs.SetInt(StartingGiftKey, 1);
            PlayerPrefs.Save();
        }

        public static void AddCoins(int amount)
        {
            if (amount <= 0) return;
            PlayerPrefs.SetInt(CoinsKey, Coins + amount);
            Save();
        }

        /// <summary>Takes the coins if there are enough; false, and nothing taken, if not.</summary>
        public static bool Spend(int amount)
        {
            if (amount < 0 || Coins < amount) return false;
            PlayerPrefs.SetInt(CoinsKey, Coins - amount);
            Save();
            return true;
        }

        public static bool Owns(string kind, string id)
        {
            return PlayerPrefs.GetInt(OwnedPrefix + kind + "." + id, 0) == 1;
        }

        public static void Grant(string kind, string id)
        {
            PlayerPrefs.SetInt(OwnedPrefix + kind + "." + id, 1);
            Save();
        }

        /// <summary>Charges bought in the shop and not yet used, for a power-up by name.</summary>
        public static int Banked(string powerUp)
        {
            return Mathf.Max(0, PlayerPrefs.GetInt(BankPrefix + powerUp, 0));
        }

        public static void SetBanked(string powerUp, int charges)
        {
            PlayerPrefs.SetInt(BankPrefix + powerUp, Mathf.Max(0, charges));
            Save();
        }

        /// <summary>
        /// Free picks still owed from a deal ("any animal you like"), by kind. Kept until
        /// used, so closing the game before picking loses nothing.
        /// </summary>
        public static int PicksOwed(string kind)
        {
            return Mathf.Max(0, PlayerPrefs.GetInt(PickPrefix + kind, 0));
        }

        public static void SetPicksOwed(string kind, int picks)
        {
            PlayerPrefs.SetInt(PickPrefix + kind, Mathf.Max(0, picks));
            Save();
        }

        /// <summary>Ads watched towards the next Save Point (Watch Ads on the home screen).</summary>
        public static int AdsTowardSavePoint { get { return Mathf.Max(0, PlayerPrefs.GetInt(AdsKey, 0)); } }

        public static void SetAdsTowardSavePoint(int ads)
        {
            PlayerPrefs.SetInt(AdsKey, Mathf.Max(0, ads));
            Save();
        }

        /// <summary>The highest level whose one-time clearing bonus has been paid; 0 if none.</summary>
        public static int MilestonePaid { get { return Mathf.Max(0, PlayerPrefs.GetInt(MilestoneKey, 0)); } }

        public static void SetMilestonePaid(int level)
        {
            PlayerPrefs.SetInt(MilestoneKey, Mathf.Max(0, level));
            Save();
        }

        /// <summary>The day (yyyyMMdd, the device's own date) the daily reward was last
        /// collected, and how many days in a row that has been. Empty and 0 if never.</summary>
        public static string DailyDay { get { return PlayerPrefs.GetString(DailyDayKey, ""); } }
        public static int DailyStreak { get { return Mathf.Max(0, PlayerPrefs.GetInt(DailyStreakKey, 0)); } }

        public static void SetDaily(string day, int streak)
        {
            PlayerPrefs.SetString(DailyDayKey, day);
            PlayerPrefs.SetInt(DailyStreakKey, Mathf.Max(0, streak));
            Save();
        }

        static string Today { get { return DateTime.Now.ToString("yyyyMMdd", System.Globalization.CultureInfo.InvariantCulture); } }

        /// <summary>Ads watched for coins today (the Get Coins card), 0 on a new day.</summary>
        public static int AdCoinsToday
        {
            get { return PlayerPrefs.GetString(AdCoinsDayKey, "") == Today ? Mathf.Max(0, PlayerPrefs.GetInt(AdCoinsCountKey, 0)) : 0; }
        }

        public static void CountAdCoinsToday()
        {
            int n = AdCoinsToday + 1;
            PlayerPrefs.SetString(AdCoinsDayKey, Today);
            PlayerPrefs.SetInt(AdCoinsCountKey, n);
            Save();
        }

        /// <summary>The shop's discounted pick for today, as "kind:id"; empty if none is chosen yet today.</summary>
        public static string PickToday
        {
            get { return PlayerPrefs.GetString(PickDayKey, "") == Today ? PlayerPrefs.GetString(PickItemKey, "") : ""; }
        }

        public static void SetPickToday(string item)
        {
            PlayerPrefs.SetString(PickDayKey, Today);
            PlayerPrefs.SetString(PickItemKey, item ?? "");
            PlayerPrefs.Save();
        }

        /// <summary>
        /// Whether the Unlimited Saves deal is bought: a Save Point is always there to carry a
        /// run on, and using one takes nothing from the bank.
        /// </summary>
        public static bool UnlimitedSavePoints { get { return PlayerPrefs.GetInt(UnlimitedSavesKey, 0) == 1; } }

        public static void SetUnlimitedSavePoints(bool on)
        {
            PlayerPrefs.SetInt(UnlimitedSavesKey, on ? 1 : 0);
            Save();
        }

        /// <summary>Whether the Double Coins deal is bought: every coin earned in play counts twice.</summary>
        public static bool DoubleCoins { get { return PlayerPrefs.GetInt(DoubleCoinsKey, 0) == 1; } }

        public static void SetDoubleCoins(bool on)
        {
            PlayerPrefs.SetInt(DoubleCoinsKey, on ? 1 : 0);
            Save();
        }

        static void Save()
        {
            PlayerPrefs.Save();
            var h = Changed;
            if (h != null) h();
        }
    }
}
