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

        /// <summary>Raised after any change, so a coin counter on screen can follow.</summary>
        public static event Action Changed;

        public static int Coins { get { return Mathf.Max(0, PlayerPrefs.GetInt(CoinsKey, 0)); } }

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

        static void Save()
        {
            PlayerPrefs.Save();
            var h = Changed;
            if (h != null) h();
        }
    }
}
