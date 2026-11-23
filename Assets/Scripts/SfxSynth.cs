using System.Collections.Generic;
using UnityEngine;

namespace PawType
{
    /// <summary>What a keyboard theme's keys sound like when typed. Saved by number: add new ones at the end.</summary>
    public enum KeySound
    {
        Typewriter,     // Classic: a typewriter's clack
        FireIce,        // a crackle and an icy tink
        Wood,           // Forest: a wooden knock
        Water,          // Ocean: a water drop
        Twinkle,        // Starry Night: a tiny bell
        Blossom,        // Sakura: a soft plucked string
        Leaf,           // Autumn: a dry leaf's crunch
        Snow,           // Winter: a step in snow, with a frosty tink
        Laser,          // Space: a little laser
        Shell,          // Beach: a hollow shell's tock
        Bubble,         // Candy: a bubblegum pop
    }

    /// <summary>
    /// The sound effects, made in code the first time each is played: tones with pitch
    /// sweeps and decaying envelopes, and filtered noise, mixed into a short clip. Cosy and
    /// soft, to sit under the music; each is described where it is made.
    /// </summary>
    public static class SfxSynth
    {
        const int Rate = 44100;
        static readonly Dictionary<Sfx, AudioClip> Made = new Dictionary<Sfx, AudioClip>();

        enum Wave { Sine, Triangle, Soft }   // Soft: a rounded square, a few odd harmonics

        static readonly Dictionary<int, AudioClip> Keys = new Dictionary<int, AudioClip>();

        /// <summary>A typed key's sound for a keyboard theme; Backspace's is lower and duller.</summary>
        public static AudioClip GetKey(KeySound sound, bool backspace)
        {
            int id = (int)sound * 2 + (backspace ? 1 : 0);
            AudioClip clip;
            if (Keys.TryGetValue(id, out clip) && clip != null) return clip;
            var b = BuildKey(sound, backspace ? 0.72f : 1f, backspace ? 0.6f : 1f);
            clip = AudioClip.Create("Key_" + sound + (backspace ? "_Back" : ""), b.Length, 1, Rate, false);
            clip.SetData(b, 0);
            Keys[id] = clip;
            return clip;
        }

        /// <summary>A key sound's name, as the Themes screen shows it.</summary>
        public static string Name(KeySound sound)
        {
            switch (sound)
            {
                case KeySound.Typewriter: return "Typewriter";
                case KeySound.FireIce: return "Fire & Ice";
                case KeySound.Wood: return "Wood";
                case KeySound.Water: return "Water Drop";
                case KeySound.Twinkle: return "Twinkle";
                case KeySound.Blossom: return "Blossom";
                case KeySound.Leaf: return "Leaf";
                case KeySound.Snow: return "Snow";
                case KeySound.Laser: return "Laser";
                case KeySound.Shell: return "Shell";
                case KeySound.Bubble: return "Bubble";
            }
            return sound.ToString();
        }

        /// <summary>Whether a key sound is a note, so each press should land on a scale.</summary>
        public static bool IsTuned(KeySound sound)
        {
            return sound == KeySound.Twinkle || sound == KeySound.Blossom || sound == KeySound.Water;
        }

        const float KeyPeak = 0.7f;

        /// <summary>
        /// A key's sound: <paramref name="p"/> scales its pitch, <paramref name="bright"/> its
        /// brightness (Backspace is lower and duller).
        /// </summary>
        static float[] BuildKey(KeySound sound, float p, float bright)
        {
            switch (sound)
            {
                case KeySound.FireIce:
                {
                    // A crackle of flame and a tink of ice, together.
                    var b = Buffer(0.12f);
                    Crackle(b, 0f, 0.025f, 3, 0.9f, 101);
                    Noise(b, 0f, 0.03f, 0.5f, 3000f * bright, 1500f * bright, 0.001f, 0.008f, 102);
                    Tone(b, 0.004f, 0.1f, 3500f * p, 3400f * p, 0.35f, 0.001f, 0.03f, Wave.Sine);
                    return Finish(b, KeyPeak);
                }
                case KeySound.Wood:
                {
                    // A woodblock: two inharmonic partials, quick to die, on a click.
                    var b = Buffer(0.1f);
                    Tone(b, 0f, 0.09f, 820f * p, 790f * p, 0.8f, 0.001f, 0.022f, Wave.Sine);
                    Tone(b, 0f, 0.06f, 1960f * p, 1900f * p, 0.35f * bright, 0.001f, 0.012f, Wave.Sine);
                    Noise(b, 0f, 0.01f, 0.4f, 5000f * bright, 3000f, 0.0005f, 0.002f, 103);
                    return Finish(b, KeyPeak);
                }
                case KeySound.Water:
                {
                    // A drop: a quick upward bloop.
                    var b = Buffer(0.1f);
                    Tone(b, 0f, 0.07f, 380f * p, 1150f * p, 0.9f, 0.002f, 0.025f, Wave.Sine);
                    Tone(b, 0.01f, 0.05f, 1400f * p, 1700f * p, 0.15f * bright, 0.001f, 0.012f, Wave.Sine);
                    return Finish(b, KeyPeak);
                }
                case KeySound.Twinkle:
                {
                    // A tiny bell, bright and short.
                    var b = Buffer(0.22f);
                    Bell(b, 0f, 0.2f, C7 * p, 0.7f, 0.06f + 0.02f * bright);
                    Noise(b, 0f, 0.008f, 0.15f, 8000f * bright, 6000f, 0.0005f, 0.002f, 104);
                    return Finish(b, KeyPeak * 0.85f);
                }
                case KeySound.Blossom:
                {
                    // A soft pluck, like a koto string.
                    var b = Buffer(0.25f);
                    Tone(b, 0f, 0.24f, G5 * p, G5 * p, 0.7f, 0.001f, 0.07f, Wave.Triangle);
                    Tone(b, 0f, 0.12f, G5 * 2f * p, G5 * 2f * p, 0.3f * bright, 0.001f, 0.03f, Wave.Sine);
                    Noise(b, 0f, 0.006f, 0.25f, 6000f * bright, 4000f, 0.0003f, 0.0015f, 105);
                    return Finish(b, KeyPeak * 0.85f);
                }
                case KeySound.Leaf:
                {
                    // A dry crunch: a few crisp crackles close together.
                    var b = Buffer(0.07f);
                    Crackle(b, 0f, 0.045f, 5, 1f, 106);
                    Noise(b, 0f, 0.05f, 0.35f, 4500f * bright, 2500f * bright, 0.001f, 0.012f, 107);
                    return Finish(b, KeyPeak);
                }
                case KeySound.Snow:
                {
                    // Pressed snow, soft and grainy, with a frosty tink on top.
                    var b = Buffer(0.12f);
                    Noise(b, 0f, 0.06f, 0.7f, 1800f * bright, 900f * bright, 0.004f, 0.018f, 108);
                    Crackle(b, 0.003f, 0.04f, 4, 0.35f, 109);
                    Tone(b, 0.002f, 0.1f, 2800f * p, 2750f * p, 0.2f * bright, 0.001f, 0.025f, Wave.Sine);
                    return Finish(b, KeyPeak);
                }
                case KeySound.Laser:
                {
                    // A little "pew", sliding down.
                    var b = Buffer(0.09f);
                    Tone(b, 0f, 0.085f, 1900f * p, 420f * p, 0.7f, 0.001f, 0.04f, Wave.Soft);
                    return Finish(b, KeyPeak * 0.85f);
                }
                case KeySound.Shell:
                {
                    // A hollow tock with a hiss of surf.
                    var b = Buffer(0.1f);
                    Tone(b, 0f, 0.07f, 1150f * p, 1050f * p, 0.7f, 0.001f, 0.018f, Wave.Sine);
                    Tone(b, 0f, 0.05f, 2650f * p, 2500f * p, 0.25f * bright, 0.001f, 0.01f, Wave.Sine);
                    Noise(b, 0f, 0.06f, 0.15f, 6000f * bright, 3000f, 0.005f, 0.02f, 110);
                    return Finish(b, KeyPeak);
                }
                case KeySound.Bubble:
                {
                    // A bubblegum pop: a quick rising blip on a snap.
                    var b = Buffer(0.07f);
                    Tone(b, 0f, 0.05f, 300f * p, 950f * p, 0.9f, 0.001f, 0.015f, Wave.Sine);
                    Noise(b, 0.018f, 0.012f, 0.5f, 6000f * bright, 3000f, 0.0003f, 0.003f, 111);
                    return Finish(b, KeyPeak);
                }
                default:
                {
                    // A typewriter: the type bar's sharp strike, a second smaller clack as it
                    // lands, a woody thunk from the body, and a faint ring of metal.
                    var b = Buffer(0.12f);
                    Noise(b, 0f, 0.012f, 1f, 7000f * bright, 4000f * bright, 0.0003f, 0.003f, 112);
                    Noise(b, 0.011f, 0.01f, 0.55f, 5000f * bright, 3000f * bright, 0.0003f, 0.0025f, 113);
                    Tone(b, 0f, 0.06f, 190f * p, 120f * p, 0.7f, 0.001f, 0.016f, Wave.Sine);
                    Tone(b, 0f, 0.08f, 2350f * p, 2300f * p, 0.12f * bright, 0.001f, 0.02f, Wave.Sine);
                    Tone(b, 0f, 0.08f, 3420f * p, 3380f * p, 0.08f * bright, 0.001f, 0.015f, Wave.Sine);
                    return Finish(b, KeyPeak);
                }
            }
        }

        public static AudioClip Get(Sfx sfx)
        {
            AudioClip clip;
            if (Made.TryGetValue(sfx, out clip) && clip != null) return clip;
            var b = Build(sfx);
            if (b == null) return null;
            clip = AudioClip.Create("Sfx_" + sfx, b.Length, 1, Rate, false);
            clip.SetData(b, 0);
            Made[sfx] = clip;
            return clip;
        }

        // Note frequencies used below.
        const float C4 = 261.63f, E4 = 329.63f, G4 = 392f, G3 = 196f, C5 = 523.25f, E5 = 659.25f,
                    G5 = 783.99f, B5 = 987.77f, C6 = 1046.5f, E6 = 1318.5f, G6 = 1568f, C7 = 2093f,
                    E7 = 2637f, G7 = 3136f;

        static float[] Build(Sfx sfx)
        {
            switch (sfx)
            {
                case Sfx.Wrong:
                {
                    // A gentle "bonk": a falling triangle tone over a thud.
                    var b = Buffer(0.22f);
                    Tone(b, 0f, 0.2f, 230f, 150f, 0.8f, 0.004f, 0.07f, Wave.Triangle);
                    Tone(b, 0.0f, 0.12f, 115f, 80f, 0.5f, 0.002f, 0.04f, Wave.Sine);
                    Noise(b, 0f, 0.05f, 0.3f, 900f, 400f, 0.001f, 0.015f, 13);
                    return Finish(b, 0.45f);
                }
                case Sfx.Word:
                {
                    // A pop that rises, then a little bell: a word done.
                    var b = Buffer(0.4f);
                    Tone(b, 0f, 0.07f, 520f, 1050f, 0.6f, 0.002f, 0.03f, Wave.Sine);
                    Bell(b, 0.045f, 0.34f, E6, 0.5f, 0.12f);
                    return Finish(b, 0.5f);
                }
                case Sfx.ComboUp:
                {
                    // A quick rising run: the streak paying more.
                    var b = Buffer(0.45f);
                    Bell(b, 0f, 0.2f, C6, 0.5f, 0.07f);
                    Bell(b, 0.06f, 0.2f, E6, 0.5f, 0.07f);
                    Bell(b, 0.12f, 0.3f, G6, 0.6f, 0.12f);
                    return Finish(b, 0.5f);
                }
                case Sfx.ComboBreak:
                {
                    // A soft "womp" falling away.
                    var b = Buffer(0.35f);
                    Tone(b, 0f, 0.32f, 520f, 210f, 0.7f, 0.01f, 0.12f, Wave.Triangle);
                    return Finish(b, 0.38f);
                }
                case Sfx.Coin:
                {
                    // Two quick notes, the second ringing: coins in.
                    var b = Buffer(0.4f);
                    Tone(b, 0f, 0.07f, B5, B5, 0.5f, 0.002f, 0.2f, Wave.Soft);
                    Tone(b, 0.07f, 0.32f, E6, E6, 0.5f, 0.002f, 0.12f, Wave.Soft);
                    return Finish(b, 0.42f);
                }
                case Sfx.Orb:
                {
                    // A bright blip up, with a sparkle: a charge collected.
                    var b = Buffer(0.3f);
                    Tone(b, 0f, 0.09f, G6, C7, 0.5f, 0.002f, 0.05f, Wave.Sine);
                    Bell(b, 0.06f, 0.22f, E7, 0.35f, 0.08f);
                    return Finish(b, 0.4f);
                }
                case Sfx.Fire:
                {
                    // A whoosh of flame swelling up, with crackles and a low rumble.
                    var b = Buffer(0.8f);
                    NoiseSwell(b, 0f, 0.75f, 0.9f, 500f, 4200f, 1400f, 21);
                    Tone(b, 0f, 0.7f, 95f, 60f, 0.35f, 0.08f, 0.3f, Wave.Sine);
                    Crackle(b, 0.05f, 0.65f, 26, 0.5f, 22);
                    return Finish(b, 0.6f);
                }
                case Sfx.Ice:
                {
                    // Crystal chimes tumbling down, over a cold hiss.
                    var b = Buffer(0.8f);
                    float[] notes = { G7, E7, C7, G6, E6 };
                    for (int i = 0; i < notes.Length; i++)
                        Bell(b, i * 0.055f, 0.55f, notes[i], 0.35f, 0.16f);
                    Noise(b, 0f, 0.5f, 0.12f, 7000f, 5000f, 0.05f, 0.2f, 31);
                    return Finish(b, 0.5f);
                }
                case Sfx.Slash:
                {
                    // A blade's swish, high to low, and a faint ring of steel.
                    var b = Buffer(0.32f);
                    NoiseSwell(b, 0f, 0.22f, 1f, 7500f, 2500f, 700f, 41);
                    Tone(b, 0.03f, 0.28f, 2600f, 2500f, 0.12f, 0.002f, 0.08f, Wave.Sine);
                    return Finish(b, 0.55f);
                }
                case Sfx.Turtle:
                {
                    // Everything slowing down: a wobbly tone sliding low.
                    var b = Buffer(0.7f);
                    Tone(b, 0f, 0.68f, 620f, 170f, 0.7f, 0.01f, 0.35f, Wave.Triangle, 7f, 0.035f);
                    return Finish(b, 0.45f);
                }
                case Sfx.Denied:
                {
                    // A short, dull double blip: nothing to do.
                    var b = Buffer(0.2f);
                    Tone(b, 0f, 0.07f, 300f, 280f, 0.6f, 0.003f, 0.03f, Wave.Triangle);
                    Tone(b, 0.09f, 0.08f, 250f, 230f, 0.6f, 0.003f, 0.03f, Wave.Triangle);
                    return Finish(b, 0.32f);
                }
                case Sfx.Drop:
                {
                    // A soft thud on the floor.
                    var b = Buffer(0.3f);
                    Tone(b, 0f, 0.25f, 120f, 55f, 0.9f, 0.002f, 0.08f, Wave.Sine);
                    Noise(b, 0f, 0.08f, 0.35f, 600f, 300f, 0.001f, 0.02f, 51);
                    return Finish(b, 0.55f);
                }
                case Sfx.SavePoint:
                {
                    // A shining run up: saved.
                    var b = Buffer(0.9f);
                    float[] notes = { C6, E6, G6, C7, E7 };
                    for (int i = 0; i < notes.Length; i++)
                        Bell(b, i * 0.07f, 0.55f, notes[i], 0.45f, 0.18f);
                    Noise(b, 0.2f, 0.5f, 0.08f, 8000f, 6000f, 0.05f, 0.2f, 61);
                    return Finish(b, 0.5f);
                }
                case Sfx.LevelClear:
                {
                    // A little fanfare: up the chord, then the top note held with a shimmer.
                    var b = Buffer(1.3f);
                    float[] notes = { C5, E5, G5 };
                    for (int i = 0; i < notes.Length; i++)
                    {
                        Tone(b, i * 0.11f, 0.16f, notes[i], notes[i], 0.5f, 0.005f, 0.12f, Wave.Soft);
                        Tone(b, i * 0.11f, 0.16f, notes[i] * 2f, notes[i] * 2f, 0.15f, 0.005f, 0.08f, Wave.Sine);
                    }
                    Tone(b, 0.33f, 0.9f, C6, C6, 0.5f, 0.01f, 0.45f, Wave.Soft, 5.5f, 0.006f);
                    Tone(b, 0.33f, 0.9f, G5, G5, 0.3f, 0.01f, 0.45f, Wave.Triangle);
                    Tone(b, 0.33f, 0.9f, E5, E5, 0.25f, 0.01f, 0.45f, Wave.Triangle);
                    Bell(b, 0.4f, 0.8f, C7, 0.2f, 0.3f);
                    return Finish(b, 0.55f);
                }
                case Sfx.GameOver:
                {
                    // Down the chord, slowly, ending on a low wobble: the run is over.
                    var b = Buffer(1.5f);
                    float[] notes = { G4, E4, C4 };
                    for (int i = 0; i < notes.Length; i++)
                        Tone(b, i * 0.22f, 0.3f, notes[i], notes[i] * 0.98f, 0.55f, 0.01f, 0.2f, Wave.Triangle);
                    Tone(b, 0.66f, 0.8f, G3, G3 * 0.94f, 0.6f, 0.02f, 0.4f, Wave.Triangle, 5f, 0.012f);
                    return Finish(b, 0.5f);
                }
                case Sfx.Tap:
                {
                    // A soft wooden pop for menu buttons.
                    var b = Buffer(0.09f);
                    Tone(b, 0f, 0.08f, 900f, 500f, 0.8f, 0.001f, 0.025f, Wave.Sine);
                    Noise(b, 0f, 0.02f, 0.25f, 3000f, 2000f, 0.0005f, 0.004f, 71);
                    return Finish(b, 0.4f);
                }
            }
            return null;
        }

        // ------------------------------------------------------------------ the parts

        static float[] Buffer(float seconds)
        {
            return new float[Mathf.CeilToInt(seconds * Rate)];
        }

        /// <summary>
        /// A tone gliding from <paramref name="f0"/> to <paramref name="f1"/> Hz: it rises
        /// over <paramref name="attack"/> seconds and dies away with time constant
        /// <paramref name="decay"/>; optional vibrato (rate Hz, depth as a share of pitch).
        /// </summary>
        static void Tone(float[] b, float at, float len, float f0, float f1, float amp,
                         float attack, float decay, Wave wave, float vibRate = 0f, float vibDepth = 0f)
        {
            int start = (int)(at * Rate), n = (int)(len * Rate);
            double phase = 0;
            for (int i = 0; i < n && start + i < b.Length; i++)
            {
                float t = i / (float)Rate;
                float k = n > 1 ? i / (float)(n - 1) : 0f;
                float f = Mathf.Lerp(f0, f1, k);
                if (vibRate > 0f) f *= 1f + vibDepth * Mathf.Sin(2f * Mathf.PI * vibRate * t);
                phase += f / Rate;
                float p = (float)(phase - System.Math.Floor(phase));
                float s;
                switch (wave)
                {
                    case Wave.Triangle: s = 1f - 4f * Mathf.Abs(p - 0.5f); break;
                    case Wave.Soft:
                        float a = 2f * Mathf.PI * p;
                        s = (Mathf.Sin(a) + Mathf.Sin(3f * a) / 3f + Mathf.Sin(5f * a) / 5f) * 0.85f;
                        break;
                    default: s = Mathf.Sin(2f * Mathf.PI * p); break;
                }
                b[start + i] += s * amp * Envelope(t, len, attack, decay);
            }
        }

        /// <summary>A bell: a tone with a bright, quicker-fading overtone.</summary>
        static void Bell(float[] b, float at, float len, float f, float amp, float decay)
        {
            Tone(b, at, len, f, f, amp, 0.002f, decay, Wave.Sine);
            Tone(b, at, len, f * 2.76f, f * 2.76f, amp * 0.25f, 0.001f, decay * 0.4f, Wave.Sine);
        }

        /// <summary>Noise through a low-pass whose cutoff glides from c0 to c1 Hz.</summary>
        static void Noise(float[] b, float at, float len, float amp, float c0, float c1,
                          float attack, float decay, int seed)
        {
            var rng = new System.Random(seed);
            int start = (int)(at * Rate), n = (int)(len * Rate);
            float y = 0f;
            for (int i = 0; i < n && start + i < b.Length; i++)
            {
                float t = i / (float)Rate;
                float k = n > 1 ? i / (float)(n - 1) : 0f;
                float a = Coefficient(Mathf.Lerp(c0, c1, k));
                float x = (float)(rng.NextDouble() * 2.0 - 1.0);
                y += a * (x - y);
                b[start + i] += y * amp * Envelope(t, len, attack, decay);
            }
        }

        /// <summary>
        /// Noise that swells and fades (a whoosh), its cutoff gliding c0 → cPeak at the
        /// middle → c1, so it brightens as it passes.
        /// </summary>
        static void NoiseSwell(float[] b, float at, float len, float amp, float c0, float cPeak, float c1, int seed)
        {
            var rng = new System.Random(seed);
            int start = (int)(at * Rate), n = (int)(len * Rate);
            float y = 0f, y2 = 0f;
            for (int i = 0; i < n && start + i < b.Length; i++)
            {
                float k = n > 1 ? i / (float)(n - 1) : 0f;
                float c = k < 0.4f ? Mathf.Lerp(c0, cPeak, k / 0.4f) : Mathf.Lerp(cPeak, c1, (k - 0.4f) / 0.6f);
                float a = Coefficient(c);
                float x = (float)(rng.NextDouble() * 2.0 - 1.0);
                y += a * (x - y);
                y2 += a * (y - y2);
                float env = Mathf.Sin(Mathf.PI * Mathf.Pow(k, 0.7f));
                b[start + i] += y2 * 2f * amp * env * env;
            }
        }

        /// <summary>Little pops scattered through a stretch: a fire's crackle.</summary>
        static void Crackle(float[] b, float at, float len, int pops, float amp, int seed)
        {
            var rng = new System.Random(seed);
            for (int p = 0; p < pops; p++)
            {
                float when = at + (float)rng.NextDouble() * len;
                float f = 1500f + (float)rng.NextDouble() * 2500f;
                Noise(b, when, 0.012f, amp * (0.4f + (float)rng.NextDouble() * 0.6f), f, f * 0.5f,
                      0.0005f, 0.003f, seed + p + 1);
            }
        }

        static float Coefficient(float cutoff)
        {
            return 1f - Mathf.Exp(-2f * Mathf.PI * cutoff / Rate);
        }

        /// <summary>Up over the attack, then down by the decay, and to silence at the end.</summary>
        static float Envelope(float t, float len, float attack, float decay)
        {
            float up = attack > 0f ? Mathf.Clamp01(t / attack) : 1f;
            float down = Mathf.Exp(-Mathf.Max(0f, t - attack) / Mathf.Max(0.001f, decay));
            float tail = Mathf.Clamp01((len - t) / 0.005f);   // no click at the cut
            return up * down * tail;
        }

        /// <summary>Scales the mix so its loudest moment is <paramref name="peak"/>.</summary>
        static float[] Finish(float[] b, float peak)
        {
            float max = 0f;
            for (int i = 0; i < b.Length; i++) max = Mathf.Max(max, Mathf.Abs(b[i]));
            if (max <= 0f) return b;
            float g = peak / max;
            for (int i = 0; i < b.Length; i++) b[i] *= g;
            return b;
        }
    }
}
