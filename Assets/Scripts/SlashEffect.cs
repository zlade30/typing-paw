using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PawType
{
    /// <summary>
    /// Where one blade stroke has to land: the centre of the parchment it cuts, in world
    /// space because the spawner and the slash layer are different rects, and the angle of
    /// the cut so the drawn stroke lies along it exactly.
    /// </summary>
    public struct SlashCut
    {
        public Vector3 World;
        public float Angle;
        public float Length;
        /// <summary>The cut word's height, 0 at the keyboard to 1 at the top, for scoring.</summary>
        public float Height01;
    }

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
        [Tooltip("Strokes swung when nothing was falling. With parchments on screen there " +
                 "is one stroke per parchment instead, through it, along its cut.")]
        [SerializeField] int idleSlashCount = 3;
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
            public Vector2 Center;
            public float Delay, Angle, Span;
            public bool Active;
        }

        readonly List<Blade> _blades = new List<Blade>();
        RectTransform _rt;
        float _time = -1f;      // <0 means idle

        public bool Playing { get { return _time >= 0f; } }

        public void Build()
        {
            _rt = (RectTransform)transform;
            for (int i = 0; i < idleSlashCount; i++) _blades.Add(MakeBlade(i));
        }

        Blade MakeBlade(int index)
        {
            Sprite art = slashSprite != null ? slashSprite : UiFactory.Streak();
            var img = UiFactory.Panel(_rt, "Slash" + index, Color.white, art);
            img.type = Image.Type.Simple;
            img.preserveAspect = false;
            img.raycastTarget = false;

            var rt = (RectTransform)img.transform;
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            // Pivot at the trailing end, so growing the width draws the stroke out from
            // where the swipe began instead of expanding about its middle.
            rt.pivot = new Vector2(0f, 0.5f);
            rt.sizeDelta = new Vector2(10f, slashThickness);
            rt.gameObject.SetActive(false);
            return new Blade { Rt = rt, Img = img };
        }

        /// <summary>
        /// Swings a blade through each parchment that was cut, along the line it was cut
        /// on. With nothing in the way it falls back to a few sweeps across the middle, so
        /// the key still visibly fires. Safe to call again mid-swing; it restarts.
        /// </summary>
        public void Play(List<SlashCut> cuts)
        {
            if (_rt == null) return;

            int n = (cuts != null && cuts.Count > 0) ? cuts.Count : idleSlashCount;
            while (_blades.Count < n) _blades.Add(MakeBlade(_blades.Count));

            float halfW = _rt.rect.width * 0.5f;
            float halfH = _rt.rect.height * 0.5f;

            for (int i = 0; i < _blades.Count; i++)
            {
                var g = _blades[i];
                if (i >= n)
                {
                    g.Active = false;
                    g.Rt.gameObject.SetActive(false);
                    continue;
                }

                if (cuts != null && cuts.Count > 0)
                {
                    var cut = cuts[i];
                    g.Center = _rt.InverseTransformPoint(cut.World);
                    // Half the strokes run the other way down the same line, so a flurry
                    // does not all sweep from one side.
                    g.Angle = cut.Angle + ((i % 2 == 1) ? 180f : 0f);
                    g.Span = cut.Length;
                }
                else
                {
                    float u = n > 1 ? i / (float)(n - 1) : 0.5f;
                    g.Center = new Vector2((UiFactory.Hash01(i, 7) - 0.5f) * 80f,
                                           Mathf.Lerp(-halfH * bandSpread, halfH * bandSpread, u));
                    g.Angle = (UiFactory.Hash01(i, 11) - 0.5f) * 2f * tiltDegrees
                              + ((i % 2 == 1) ? 180f : 0f);
                    g.Span = halfW * 2f + overshoot * 2f;
                }

                g.Delay = i * stagger;

                var col = Color.Lerp(slashColorA, slashColorB, UiFactory.Hash01(i, 17));
                col.a = 0f;
                g.Img.color = col;

                float a = g.Angle * Mathf.Deg2Rad;
                Vector2 dir = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                g.Rt.localRotation = Quaternion.Euler(0f, 0f, g.Angle);
                g.Rt.sizeDelta = new Vector2(0f, slashThickness);
                // Started back along its own line, so that as it draws out it passes
                // through the parchment rather than beginning at it.
                g.Rt.anchoredPosition = g.Center - dir * (g.Span * 0.5f);
                g.Rt.gameObject.SetActive(true);
                g.Active = true;
            }

            _time = 0f;
        }

        public void Play() { Play(null); }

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
