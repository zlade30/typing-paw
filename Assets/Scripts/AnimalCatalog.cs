using System;
using UnityEngine;

namespace PawType
{
    /// <summary>How an animal's aura moves. See <see cref="AnimalAura"/>.</summary>
    public enum AuraMotion
    {
        /// <summary>Tongues licking upward, quick.</summary>
        Flame,
        /// <summary>A slow, billowing cloud.</summary>
        Mist,
        /// <summary>A steady glow full of glints.</summary>
        Glitter,
        /// <summary>Bands rippling outward.</summary>
        Rings,
        /// <summary>Spokes of light turning round the animal.</summary>
        Rays,
        /// <summary>Flames in every colour, wheeling round.</summary>
        Rainbow,
    }

    /// <summary>The little shapes that rise from an animal's aura. Drawn by <see cref="AuraShapes"/>.</summary>
    public enum AuraShape
    {
        Sparkle, Bubble, Heart, Paw, Ember, Bone, Seed, Flower, Drop, Note,
        Cloud, Clover, Acorn, Bamboo, Diamond, Moon, Leaf, Hexagon, Star, Sun,
    }

    /// <summary>
    /// Every animal the player can pick, with its faces and its scenery. One asset,
    /// Resources/Animals, read by both scenes, so adding an animal is adding an entry here.
    /// </summary>
    [CreateAssetMenu(menuName = "Paw Type/Animal Catalog", fileName = "Animals")]
    public class AnimalCatalog : ScriptableObject
    {
        [Serializable]
        public class Animal
        {
            [Tooltip("Saved as the player's choice. Keep it stable once shipped.")]
            public string id;
            public string displayName;
            [Tooltip("The everyday face.")]
            public Sprite happy;
            [Tooltip("Shown while the pile is near the limit. Left empty, the face never changes.")]
            public Sprite sad;
            [Tooltip("The scenery behind the game. Left empty, its room is used instead.")]
            public Sprite background;
            [Tooltip("The animal's room, shown behind it on its shop card (and behind the game " +
                     "when it has no scenery of its own). Left empty, the card " +
                     "shows a soft glow in the card colour instead.")]
            public Sprite room;
            [Tooltip("0 makes this animal free and always owned. Any other value is a " +
                     "fallback: every animal for sale costs the catalog's one animal price.")]
            public int price;
            [Tooltip("The soft colour behind the animal on its shop card.")]
            public Color cardColor = new Color(1f, 0.86f, 0.80f, 1f);

            [Header("Aura")]
            [Tooltip("The glow round the animal as a combo builds: this colour by its " +
                     "body ...")]
            public Color auraInner = new Color(1f, 0.95f, 0.55f, 1f);
            [Tooltip("... and this one at the glow's fringe.")]
            public Color auraOuter = new Color(0.40f, 0.85f, 0.40f, 1f);
            [Tooltip("How the glow moves.")]
            public AuraMotion auraMotion = AuraMotion.Flame;
            [Tooltip("The little shapes that rise from it.")]
            public AuraShape auraShape = AuraShape.Sparkle;

            /// <summary>No art yet: shown as a placeholder, and not for sale.</summary>
            public bool Placeholder { get { return happy == null; } }

            public bool Owned { get { return price <= 0 || Progress.Owns(Progress.AnimalKind, id); } }

            /// <summary>What it costs in the shop: nothing if free; else the shared price if one
            /// is set, or its own.</summary>
            public int Price
            {
                get
                {
                    if (price <= 0) return 0;
                    var c = Load();
                    return c != null && c.animalPrice > 0 ? c.animalPrice : price;
                }
            }
        }

        [Tooltip("Used until the player picks one, and if their pick is no longer listed.")]
        public string defaultId = "Hedgehog";
        [Tooltip("One price, in coins, for every animal for sale. 0 lets each animal have its " +
                 "own price (cheap, standard and rare).")]
        public int animalPrice = 1000;
        public Animal[] animals = new Animal[0];

        const string ResourcePath = "Animals";
        static AnimalCatalog _loaded;

        public static AnimalCatalog Load()
        {
            if (_loaded == null) _loaded = Resources.Load<AnimalCatalog>(ResourcePath);
            return _loaded;
        }

        public Animal Find(string id)
        {
            if (animals == null) return null;
            for (int i = 0; i < animals.Length; i++)
                if (animals[i] != null && string.Equals(animals[i].id, id, StringComparison.Ordinal))
                    return animals[i];
            return null;
        }
    }

    /// <summary>
    /// The player's chosen animal, kept on the device. A chooser calls <see cref="Set"/>;
    /// the scenes read <see cref="Current"/> as they load.
    /// </summary>
    public static class AnimalChoice
    {
        const string Key = "PawType.Animal";

        public static string CurrentId
        {
            get
            {
                var catalog = AnimalCatalog.Load();
                string fallback = catalog != null ? catalog.defaultId : "Hedgehog";
                return PlayerPrefs.GetString(Key, fallback);
            }
        }

        /// <summary>
        /// The chosen animal, or the catalog's default if that is not listed or not owned.
        /// </summary>
        public static AnimalCatalog.Animal Current
        {
            get
            {
                var catalog = AnimalCatalog.Load();
                if (catalog == null) return null;
                var a = catalog.Find(CurrentId);
                if (a != null && a.Owned) return a;
                return catalog.Find(catalog.defaultId)
                       ?? (catalog.animals != null && catalog.animals.Length > 0 ? catalog.animals[0] : null);
            }
        }

        public static void Set(string id)
        {
            PlayerPrefs.SetString(Key, id);
            PlayerPrefs.Save();
        }
    }
}
