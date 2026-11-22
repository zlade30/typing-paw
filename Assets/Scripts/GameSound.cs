using System;
using UnityEngine;

namespace PawType
{
    /// <summary>
    /// The player's sound and music choices, kept on the device (Settings on the home
    /// screen sets them). Anything that plays a sound effect checks <see cref="SoundOn"/>,
    /// and the music checks <see cref="MusicOn"/>; both hear <see cref="Changed"/> to stop
    /// or start straight away. Both are on until the player turns them off.
    /// </summary>
    public static class GameSound
    {
        const string SoundKey = "PawType.SoundOn";
        const string MusicKey = "PawType.MusicOn";

        /// <summary>Raised when either choice changes.</summary>
        public static event Action Changed;

        public static bool SoundOn
        {
            get { return PlayerPrefs.GetInt(SoundKey, 1) == 1; }
            set { Set(SoundKey, value); }
        }

        public static bool MusicOn
        {
            get { return PlayerPrefs.GetInt(MusicKey, 1) == 1; }
            set { Set(MusicKey, value); }
        }

        static void Set(string key, bool on)
        {
            PlayerPrefs.SetInt(key, on ? 1 : 0);
            PlayerPrefs.Save();
            var h = Changed;
            if (h != null) h();
        }
    }
}
