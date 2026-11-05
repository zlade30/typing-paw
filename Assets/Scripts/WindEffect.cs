using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PawType
{
    /// <summary>
    /// The Wind power-up: gusts sweep right to left and carry the mistake pile away.
    ///
    /// Lives on its own layer that is the FIRST child of the canvas, so everything it
    /// draws sits behind the falling words. Gusts cross the whole screen, and without
    /// that ordering they would wipe over the words the player is trying to read.
    /// </summary>
    public class WindEffect : MonoBehaviour
    {
        [Header("Art")]
        [SerializeField] Sprite windSprite;
        [SerializeField] Sprite paperSprite;

        [Header("Gusts")]
        [SerializeField] int gustCount = 5;
        [SerializeField] float gustWidth = 620f;
        [Tooltip("Seconds for one gust to cross the screen.")]
        [SerializeField] float gustTravel = 0.95f;
        [Tooltip("Spread of gust start times, so they arrive as a flurry not a wall.")]
        [SerializeField] float gustStagger = 0.33f;
        [Tooltip("How far a gust rides up and down on its way across.")]
        [SerializeField] float gustWaveAmplitude = 46f;
        [SerializeField] float gustWaveCycles = 1.6f;

        [Header("Paper")]
        [SerializeField] int maxPapers = 24;
        [SerializeField] float paperSize = 112f;
        [Tooltip("Seconds for a sheet to blow clear of the screen.")]
        [SerializeField] float paperFlight = 1.15f;
        [Tooltip("Spread of sheet departures. The top of the pile leaves first.")]
        [SerializeField] float paperStagger = 0.5f;
        [Tooltip("Sideways reach beyond the left edge, so nothing stops mid-screen.")]
        [SerializeField] float paperOvershoot = 360f;
        [Tooltip("How high a sheet lifts as it tumbles away.")]
        [SerializeField] float paperLift = 230f;
        [SerializeField] float paperSpinMin = 150f;
        [SerializeField] float paperSpinMax = 520f;

        class Flyer
        {
            public RectTransform Rt;
            public Image Img;
            public Vector2 Start;
            public float Delay, Life, Lift, Spin, Wave, Drift;
            public bool Active;
        }

        readonly List<Flyer> _gusts = new List<Flyer>();
        readonly List<Flyer> _papers = new List<Flyer>();
        RectTransform _rt;
        float _time = -1f;      // <0 means idle

        public bool Playing { get { return _time >= 0f; } }

        public void Build()
        {
            _rt = (RectTransform)transform;
            for (int i = 0; i < gustCount; i++) _gusts.Add(Make("Gust" + i, windSprite, gustWidth));
            for (int i = 0; i < maxPapers; i++) _papers.Add(Make("Paper" + i, paperSprite, paperSize));
        }

        Flyer Make(string name, Sprite sprite, float width)
        {
            var img = UiFactory.Panel(_rt, name, Color.white, sprite);
            img.type = Image.Type.Simple;
            img.preserveAspect = true;
            img.raycastTarget = false;
            var rt = (RectTransform)img.transform;
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            float h = (sprite != null && sprite.rect.width > 0f)
                ? width * (sprite.rect.height / sprite.rect.width) : width;
            rt.sizeDelta = new Vector2(width, h);
            rt.gameObject.SetActive(false);
            return new Flyer { Rt = rt, Img = img };
        }

        /// <summary>
        /// Blows the gusts across and carries the given sheets away. Positions come from
        /// the meter in world space, so the sheets appear exactly where the pile was.
        /// </summary>
        public void Play(List<Vector3> sheetWorldPositions)
        {
            if (_rt == null) return;

            float halfW = _rt.rect.width * 0.5f;
            float halfH = _rt.rect.height * 0.5f;

            for (int i = 0; i < _gusts.Count; i++)
            {
                var g = _gusts[i];
                float t = _gusts.Count > 1 ? i / (float)(_gusts.Count - 1) : 0.5f;
                g.Start = new Vector2(halfW + gustWidth * 0.6f, Mathf.Lerp(-halfH * 0.55f, halfH * 0.75f, t));
                g.Delay = Hash(i, 1) * gustStagger;
                g.Life = gustTravel * Mathf.Lerp(0.85f, 1.2f, Hash(i, 2));
                g.Wave = gustWaveAmplitude * Mathf.Lerp(0.6f, 1.4f, Hash(i, 3));
                g.Drift = 0f;
                g.Active = true;
                g.Rt.anchoredPosition = g.Start;
                g.Rt.gameObject.SetActive(true);
                SetAlpha(g.Img, 0f);
            }

            int n = sheetWorldPositions != null ? Mathf.Min(sheetWorldPositions.Count, _papers.Count) : 0;
            for (int i = 0; i < _papers.Count; i++)
            {
                var p = _papers[i];
                if (i >= n) { p.Active = false; p.Rt.gameObject.SetActive(false); continue; }

                // World -> this layer's local space, so a sheet starts exactly where it sat.
                Vector3 local = _rt.InverseTransformPoint(sheetWorldPositions[i]);
                p.Start = new Vector2(local.x, local.y);
                // The list arrives bottom-up, so invert: the top of the pile goes first.
                float order = n > 1 ? 1f - (i / (float)(n - 1)) : 0f;
                p.Delay = order * paperStagger;
                p.Life = paperFlight * Mathf.Lerp(0.85f, 1.15f, Hash(i, 4));
                p.Lift = paperLift * Mathf.Lerp(0.5f, 1.4f, Hash(i, 5));
                p.Spin = Mathf.Lerp(paperSpinMin, paperSpinMax, Hash(i, 6)) * (Hash(i, 7) < 0.5f ? -1f : 1f);
                p.Drift = Mathf.Lerp(0.85f, 1.3f, Hash(i, 8));
                p.Active = true;
                p.Rt.anchoredPosition = p.Start;
                p.Rt.localRotation = Quaternion.identity;
                p.Rt.gameObject.SetActive(true);
                SetAlpha(p.Img, 1f);
            }

            _time = 0f;
        }

        void Update()
        {
            if (_time < 0f) return;
            _time += Time.deltaTime;

            float halfW = _rt.rect.width * 0.5f;
            bool any = false;

            for (int i = 0; i < _gusts.Count; i++)
            {
                var g = _gusts[i];
                if (!g.Active) continue;
                float t = (_time - g.Delay) / g.Life;
                if (t < 0f) { any = true; continue; }
                if (t >= 1f) { g.Active = false; g.Rt.gameObject.SetActive(false); continue; }
                any = true;

                float x = Mathf.Lerp(g.Start.x, -halfW - gustWidth * 0.6f, t);
                float y = g.Start.y + Mathf.Sin(t * Mathf.PI * 2f * gustWaveCycles) * g.Wave;
                g.Rt.anchoredPosition = new Vector2(x, y);
                // Fade in and out so gusts arrive and leave rather than popping.
                SetAlpha(g.Img, Mathf.Sin(t * Mathf.PI));
            }

            for (int i = 0; i < _papers.Count; i++)
            {
                var p = _papers[i];
                if (!p.Active) continue;
                float t = (_time - p.Delay) / p.Life;
                if (t < 0f) { any = true; continue; }
                if (t >= 1f) { p.Active = false; p.Rt.gameObject.SetActive(false); continue; }
                any = true;

                // Leftward with an easing gust behind it, lifted on an arc and tumbling —
                // paper catches air rather than falling in a straight line.
                float ease = t * t * (3f - 2f * t);
                float x = p.Start.x - (halfW * 2f + paperOvershoot) * ease * p.Drift;
                float y = p.Start.y + Mathf.Sin(t * Mathf.PI) * p.Lift + Mathf.Sin(t * 9f) * 14f;
                p.Rt.anchoredPosition = new Vector2(x, y);
                p.Rt.localRotation = Quaternion.Euler(0f, 0f, p.Spin * t);
                SetAlpha(p.Img, t < 0.7f ? 1f : 1f - (t - 0.7f) / 0.3f);
            }

            if (!any) _time = -1f;
        }

        public void StopAll()
        {
            for (int i = 0; i < _gusts.Count; i++) { _gusts[i].Active = false; _gusts[i].Rt.gameObject.SetActive(false); }
            for (int i = 0; i < _papers.Count; i++) { _papers[i].Active = false; _papers[i].Rt.gameObject.SetActive(false); }
            _time = -1f;
        }

        static void SetAlpha(Image img, float a)
        {
            var c = img.color; c.a = Mathf.Clamp01(a); img.color = c;
        }

        /// <summary>Deterministic 0-1 noise, so a gust does not reshuffle between frames.</summary>
        static float Hash(int i, int salt)
        {
            float f = Mathf.Sin(i * 12.9898f + salt * 78.233f) * 43758.5453f;
            return f - Mathf.Floor(f);
        }
    }
}
