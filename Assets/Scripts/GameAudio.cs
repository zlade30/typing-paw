using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace PawType
{
    /// <summary>The game's sound effects (made in code by <see cref="SfxSynth"/>).</summary>
    public enum Sfx
    {
        Key,            // a letter typed
        Backspace,
        Wrong,          // a letter that fits no falling word
        Word,           // a word cleared
        ComboUp,        // the combo's multiplier went up
        ComboBreak,     // a good combo lost
        Coin,           // coins earned
        Orb,            // a power-up charge collected
        Fire,
        Ice,
        Slash,
        Turtle,
        Denied,         // a power-up with nothing to do, or no charges
        Drop,           // a word reached the floor
        SavePoint,      // a Save Point used, or earned
        LevelClear,
        GameOver,
        Tap,            // a menu button
    }

    /// <summary>
    /// Music and sound effects, from one object that lives across every scene, made the
    /// first time the game starts (nothing to place in a scene).
    ///
    /// The music (Resources/Audio/TypingPawMusic) loops without a break from scene to
    /// scene: loud on the home screen and the other menus, quieter in the game so the
    /// effects and the player's concentration come first; it glides between the two as
    /// the scene changes. Settings' Sound and Music switches (<see cref="GameSound"/>)
    /// silence the effects and fade the music out and back.
    /// </summary>
    public class GameAudio : MonoBehaviour
    {
        // How loud the music is: on the menus, and in the game.
        public const float MenuMusicVolume = 1f;
        public const float GameMusicVolume = 0.3f;
        const string GameScene = "GameScreen";
        const string MusicPath = "Audio/TypingPawMusic";
        const float MusicFade = 0.8f;       // seconds to glide to a new volume
        const float EffectsVolume = 0.85f;
        const int Voices = 10;              // effects that can sound at once

        static GameAudio _instance;
        AudioSource _music;
        AudioSource[] _voices;
        int _next;
        float _musicTarget;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Boot()
        {
            if (_instance != null) return;
            var go = new GameObject("GameAudio");
            DontDestroyOnLoad(go);
            _instance = go.AddComponent<GameAudio>();
        }

        void Awake()
        {
            _music = gameObject.AddComponent<AudioSource>();
            _music.loop = true;
            _music.playOnAwake = false;
            _music.spatialBlend = 0f;
            _music.priority = 0;
            _music.volume = 0f;
            _music.clip = Resources.Load<AudioClip>(MusicPath);

            _voices = new AudioSource[Voices];
            for (int i = 0; i < Voices; i++)
            {
                var v = gameObject.AddComponent<AudioSource>();
                v.playOnAwake = false;
                v.spatialBlend = 0f;
                _voices[i] = v;
            }

            SceneManager.activeSceneChanged += OnSceneChanged;
            GameSound.Changed += OnSettingsChanged;
            AimMusic(SceneManager.GetActiveScene());
            // The first scene opens with the music already at its level, not fading in.
            _music.volume = _musicTarget;
            if (_music.clip != null && GameSound.MusicOn) _music.Play();
        }

        void OnDestroy()
        {
            SceneManager.activeSceneChanged -= OnSceneChanged;
            GameSound.Changed -= OnSettingsChanged;
        }

        void OnSceneChanged(Scene from, Scene to)
        {
            AimMusic(to);
        }

        void OnSettingsChanged()
        {
            AimMusic(SceneManager.GetActiveScene());
            if (GameSound.MusicOn && _music.clip != null && !_music.isPlaying) _music.Play();
        }

        void AimMusic(Scene scene)
        {
            if (!GameSound.MusicOn) { _musicTarget = 0f; return; }
            _musicTarget = scene.name == GameScene ? GameMusicVolume : MenuMusicVolume;
        }

        void Update()
        {
            if (_music.clip == null) return;
            float step = Time.unscaledDeltaTime / MusicFade;
            _music.volume = Mathf.MoveTowards(_music.volume, _musicTarget, step);
            // Turned off: once faded out, stop decoding it.
            if (_musicTarget <= 0f && _music.volume <= 0f && _music.isPlaying) _music.Pause();
            else if (_musicTarget > 0f && !_music.isPlaying) _music.UnPause();
        }

        /// <summary>Plays an effect, unless Sound is off in Settings.</summary>
        public static void Play(Sfx sfx, float volume = 1f, float pitch = 1f)
        {
            if (_instance == null || !GameSound.SoundOn) return;
            var clip = SfxSynth.Get(sfx);
            if (clip == null) return;
            _instance.Voice(clip, volume, pitch);
        }

        /// <summary>Makes a menu button click when pressed.</summary>
        public static void TapOn(Button button)
        {
            if (button != null) button.onClick.AddListener(delegate { Play(Sfx.Tap); });
        }

        void Voice(AudioClip clip, float volume, float pitch)
        {
            // A free voice, or else the one that started longest ago.
            AudioSource v = null;
            for (int i = 0; i < _voices.Length; i++)
            {
                var c = _voices[(_next + i) % _voices.Length];
                if (!c.isPlaying) { v = c; break; }
            }
            if (v == null) v = _voices[_next];
            _next = (_next + 1) % _voices.Length;
            v.clip = clip;
            v.volume = Mathf.Clamp01(volume * EffectsVolume);
            v.pitch = Mathf.Clamp(pitch, 0.25f, 3f);
            v.Play();
        }
    }
}
