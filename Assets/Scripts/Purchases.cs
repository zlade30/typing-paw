using System;
using System.Collections.Generic;

namespace PawType
{
    /// <summary>
    /// Real-money purchases' link to the app stores.
    ///
    /// No store is wired in yet, so <see cref="Connected"/> is false and a restore answers
    /// <see cref="RestoreResult.NotConnected"/>. Once a store is added: make Connected say
    /// so, start the store's own restore in <see cref="Restore"/>, and pass the product ids
    /// it finds to <see cref="Restored"/>, which gives back whatever this player bought to
    /// keep. The rest of the game needs no change.
    /// </summary>
    public static class Purchases
    {
        public enum RestoreResult { NotConnected, NothingToRestore, Restored, Failed }

        /// <summary>Whether a store is wired in and can be asked.</summary>
        public static bool Connected
        {
            get { return false; }
        }

        /// <summary>
        /// Asks the store for this player's past purchases; <paramref name="done"/> hears how
        /// it went.
        /// </summary>
        public static void Restore(Action<RestoreResult> done)
        {
            if (!Connected)
            {
                if (done != null) done(RestoreResult.NotConnected);
                return;
            }
            // The store's restore call goes here. When it answers, call
            // done(Restored(ids) > 0 ? RestoreResult.Restored : RestoreResult.NothingToRestore),
            // or done(RestoreResult.Failed) if it could not be reached.
            if (done != null) done(RestoreResult.Failed);
        }

        /// <summary>
        /// Gives back every deal the store says this player owns that is bought once and
        /// kept; returns how many there were.
        /// </summary>
        public static int Restored(IEnumerable<string> productIds)
        {
            var shop = ShopCatalog.Load();
            if (shop == null || shop.deals == null || productIds == null) return 0;
            int count = 0;
            foreach (var id in productIds)
                foreach (var d in shop.deals)
                    if (d != null && d.productId == id && Restorable(d))
                    {
                        ShopAnimalGrid.Grant(d);
                        count++;
                    }
            return count;
        }

        /// <summary>
        /// A deal the stores can restore: bought once and kept, with nothing in it that is
        /// used up (coins, power-ups or picks are the stores' consumables and never return).
        /// Double Coins, Unlimited Saves, All Keyboards and Everything.
        /// </summary>
        public static bool Restorable(ShopCatalog.Deal d)
        {
            if (d == null || !d.oncePerPlayer || d.payment != ShopCatalog.Payment.RealMoney) return false;
            if (d.coins > 0 || d.animalPicks > 0 || d.keyboardPicks > 0) return false;
            if (d.powerUps != null)
                foreach (var c in d.powerUps) if (c != null && c.amount > 0) return false;
            return true;
        }
    }
}
