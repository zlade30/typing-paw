using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PawType
{
    /// <summary>
    /// The Slash power-up's blade strokes. Lives on its own layer directly after PlayArea
    /// in the canvas, so the strokes cross in front of the falling parchments — behind
    /// them they would be hidden by the very things they are cutting.
    ///
    /// The strokes are only the flourish. Cutting the words in two is WordSpawner's job;
    /// this draws over the top of it and the two are started together.
    /// </summary>
    public class SlashEffect : MonoBehaviour
    {
        [Header("Art")]
        [Tooltip("Optional. Left empty, the strokes are generated tapered streaks.")]
        [SerializeField] Sprite slashSprite;

        [Header("Strokes")]
        [SerializeField] int slashCount = 3;
        [SerializeField] float slashThickness = 15f;
        [SerializeField] Color slashColorA = Color.white;
        [SerializeField] Color slashColorB = new Color(0.82f, 0.93f, 1f, 1f);
        [SerializeField, Range(0.1f, 1f)] float slashAlpha = 0.95f;
        [Tooltip("Seconds for one stroke to travel across the play area.")]
        [SerializeField] float cutSeconds = 0.11f;
        [Tooltip("Seconds it then takes to fade out.")]
        [SerializeField] float fadeSeconds = 0.2f;
        [Tooltip("Delay between strokes, so they land as a flurry rather than together.")]
        [SerializeField] float stagger = 0.055f;
        [Tooltip("How far a stroke tilts off horizontal. Kept small: the cut through a " +
                 "word is horizontal, and a steeply tilted blade visibly disagrees with it.")]
        [SerializeField] float tiltDegrees = 5f;
        [Tooltip("Share of the area's height the strokes are spread across.")]
        [SerializeField, Range(0.1f, 1f)] float bandSpread = 0.6f;
        [Tooltip("How far past each edge a stroke runs, so it never stops on screen.")]
        [SerializeField] float overshoot = 120f;

        class Blade
        {
            public RectTransform Rt;
            public Image Img;
            public float Delay, Y, Tilt, Span;
            public bool RightToLeft;
            public bool Active;
        }

        readonly List<Blade> _blades = new List<Blade>();
        RectTransform _rt;
        float _time = -1f;      // <0 means idle

        public bool Playing { get { return _time >= 0f; } }

        public void Build()
        {
            _rt = (RectTransform)transform;
            Sprite art = slashSprite != null ? slashSprite : UiFactory.Streak();

            for (int i = 0; i < slashCount; i++)
            {
                var img = UiFactory.Panel(_rt, "Slash" + i, Color.white, art);
                img.type = Image.Type.Simple;
                img.preserveAspect = false;
                img.raycastTarget = false;

                var rt = (RectTransform)img.transform;
                rt.anchorMin = new Vector2(0.5f, 0.5f);
                rt.anchorMax = new Vector2(0.5f, 0.5f);
                rt.sizeDelta = new Vector2(10f, slashThickness);
                rt.gameObject.SetActive(false);

                _blades.Add(new Blade { Rt = rt, Img = img });
            }
        }

        /// <summary>Swings the blades across. Safe to call again mid-swing; it restarts.</summary>
        public void Play()
        {
            if (_rt == null) return;

            float halfW = _rt.rect.width * 0.5f;
            float halfH = _rt.rect.height * 0.5f;
            float span = halfW * 2f + overshoot * 2f;

            for (int i = 0; i < _blades.Count; i++)
            {
                var g = _blades[i];
                float u = _blades.Count > 1 ? i / (float)(_blades.Count - 1) : 0.5f;

                // Spread across the middle of the area rather than the whole of it: the
                // words cluster there, and a stroke along the very top cuts nothing.
                g.Y = Mathf.Lerp(-halfH * bandSpread, halfH * bandSpread, u)
                      + (UiFactory.Hash01(i, 5) - 0.5f) * 40f;
                g.Tilt = (UiFactory.Hash01(i, 11) - 0.5f) * 2f * tiltDegrees;
                g.Delay = i * stagger;
                g.Span = span;
                // Alternating directions read as a flurry of swipes; all one way reads as
                // a single object sliding past.
                g.RightToLeft = (i % 2) == 1;

                var col = Color.Lerp(slashColorA, slashColorB, UiFactory.Hash01(i, 17));
                col.a = 0f;
                g.Img.color = col;

                // Pivot at the trailing end, so growing the width draws the stroke out
                // from where the swipe began instead of expanding about its middle.
                g.Rt.pivot = new Vector2(g.RightToLeft ? 1f : 0f, 0.5f);
                g.Rt.sizeDelta = new Vector2(0f, slashThickness);
                g.Rt.localRotation = Quaternion.Euler(0f, 0f, g.Tilt);
                g.Rt.anchoredPosition = new Vector2(g.RightToLeft ? halfW + overshoot
                                                                  : -halfW - overshoot, g.Y);
                g.Rt.gameObject.SetActive(true);
                g.Active = true;
            }

            _time = 0f;
        }

        void Update()
        {
            if (_time < 0f) return;
            _time += Time.deltaTime;

            bool any = false;
            for (int i = 0; i < _blades.Count; i++)
            {
                var g = _blades[i];
                if (!g.Active) continue;

                float t = _time - g.Delay;
                if (t < 0f) { any = true; continue; }
                if (t >= cutSeconds + fadeSeconds)
                {
                    g.Active = false;
                    g.Rt.gameObject.SetActive(false);
                    continue;
                }
                any = true;

                // Draw out fast and ease into the far edge, which is what makes it read as
                // a swipe rather than a bar being stretched.
                float cut = Mathf.Clamp01(t / Mathf.Max(0.001f, cutSeconds));
                float eased = 1f - (1f - cut) * (1f - cut) * (1f - cut);
                g.Rt.sizeDelta = new Vector2(g.Span * eased, slashThickness);

                // It holds at full brightness while it travels, then goes.
                float fade = Mathf.Clamp01((t - cutSeconds) / Mathf.Max(0.001f, fadeSeconds));
                var c = g.Img.color;
                c.a = slashAlpha * (1f - fade * fade);
                g.Img.color = c;
            }

            if (!any) _time = -1f;
        }

        public void StopAll()
        {
            for (int i = 0; i < _blades.Count; i++)
            {
                _blades[i].Active = false;
                _blades[i].Rt.gameObject.SetActive(false);
            }
            _time = -1f;
        }
    }
}
