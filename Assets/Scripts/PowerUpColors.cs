using UnityEngine;

namespace PawType
{
    /// <summary>
    /// Each power-up's own colour, for its count: on its pill in the game's corner and on
    /// its key, so the two always match.
    /// </summary>
    public static class PowerUpColors
    {
        public static readonly Color Fire = new Color(0.86f, 0.33f, 0.10f, 1f);
        public static readonly Color Ice = new Color(0.18f, 0.52f, 0.82f, 1f);
        public static readonly Color Slash = new Color(0.50f, 0.36f, 0.74f, 1f);
        public static readonly Color Turtle = new Color(0.27f, 0.55f, 0.18f, 1f);
        public static readonly Color Other = new Color(0.36f, 0.22f, 0.12f, 1f);

        /// <summary>The colour for a power-up by its name: Fire, Ice, Slash or Turtle.</summary>
        public static Color For(string powerUp)
        {
            switch (powerUp)
            {
                case "Fire": return Fire;
                case "Ice": return Ice;
                case "Slash": return Slash;
                case "Turtle": return Turtle;
                default: return Other;
            }
        }

        /// <summary>The power-up's picture: its card icon, else its plain one.</summary>
        public static Sprite Icon(string powerUp)
        {
            var s = Resources.Load<Sprite>("PowerUps/Cards/" + powerUp + "Icon");
            return s != null ? s : Resources.Load<Sprite>("PowerUps/" + powerUp);
        }
    }
}
