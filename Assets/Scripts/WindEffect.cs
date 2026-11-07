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
        [Tooltip("Optional. Left empty, gusts are drawn as generated streaks, which gives " +
                 "many thin trails of varying length instead of one repeated picture.")]
        [SerializeField] Sprite windSprite;
        [SerializeField] Sprite paperSprite;

        public enum GustStyle { Streak, Bow, Tornado }

        [Header("Gusts")]
        [Tooltip("Bow draws curled arcs that unspool into sweeps; Streak draws straight " +
                 "tapered trails.")]
        [SerializeField] GustStyle gustStyle = GustStyle.Bow;
        [Tooltip("How far a bow stretches horizontally as it unspools.")]
        [SerializeField] float bowStretch = 3.1f;
        [Tooltip("How flat a bow gets vertically by the end.")]
        [SerializeField, Range(0.2f, 1f)] float bowFlatten = 0.52f;
        [SerializeField] float bowSizeMin = 120f;
        [SerializeField] float bowSizeMax = 230f;
        [SerializeField] float bowSpinMin = -70f;
        [SerializeField] float bowSpinMax = 70f;

        [Header("Tornado")]
        [Tooltip("Length of the funnel from mouth to tip.")]
        [SerializeField] float tornadoLength = 560f;
        [Tooltip("Band height at the leading mouth, and at the trailing tip.")]
        [SerializeField] float tornadoMouth = 340f;
        [SerializeField] float tornadoTip = 30f;
        [Tooltip("Band width as a fraction of its height. Low values read as edge-on rings.")]
        [SerializeField, Range(0.15f, 1f)] float tornadoSquash = 0.32f;
        [Tooltip("Degrees per second each band turns. This is the spin.")]
        [SerializeField] float tornadoSpin = 520f;
        [Tooltip("Degrees of twist from mouth to tip, so the spin reads as a spiral " +
                 "running down the funnel rather than rings turning in step.")]
        [SerializeField] float tornadoTwist = 320f;
        [Tooltip("Seconds for the funnel to cross.")]
        [SerializeField] float tornadoTravel = 1.15f;
        [Tooltip("How far the funnel rides up and down as it goes.")]
        [SerializeField] float tornadoWave = 34f;
        [Tooltip("Shape of the taper. 1 is a straight cone; above 1 holds the width and " +
                 "then pinches near the tip, which is what reads as a funnel.")]
        [SerializeField, Range(0.5f, 3f)] float tornadoTaper = 0.85f;
        [SerializeField] int gustCount = 16;
        [SerializeField] float gustWidth = 240f;
        [Tooltip("Streak length range, when no wind sprite is assigned.")]
        [SerializeField] float streakLengthMin = 110f;
        [SerializeField] float streakLengthMax = 300f;
        [SerializeField] float streakThicknessMin = 4f;
        [SerializeField] float streakThicknessMax = 13f;
        [SerializeField] Color streakColorA = new Color(1f, 1f, 1f, 1f);
        [SerializeField] Color streakColorB = new Color(0.64f, 0.84f, 1f, 1f);
        [Tooltip("Peak opacity of a streak.")]
        [SerializeField, Range(0.1f, 1f)] float streakAlpha = 0.85f;
        [Tooltip("Seconds for one gust to cross the screen.")]
        [SerializeField] float gustTravel = 0.95f;
        [Tooltip("Spread of gust start times, so they arrive as a flurry not a wall.")]
        [SerializeField] float gustStagger = 0.33f;
        [Tooltip("How far a gust rides up and down on its way across.")]
        [SerializeField] float gustWaveAmplitude = 46f;
        [SerializeField] float gustWaveCycles = 1.2f;
        [Tooltip("Margin above and below the pile that gusts may spawn in. They are placed " +
                 "across the pile's own band, not the whole screen.")]
        [SerializeField] float gustBandPadding = 70f;
        [Tooltip("How far right of the pile a gust starts, so it sweeps onto it.")]
        [SerializeField] float gustEntryOffset = 130f;
        [Tooltip("How hard a gust banks into its path. 0 keeps it flat, 1 points it exactly " +
                 "along its velocity like a missile.")]
        [SerializeField, Range(0f, 1.5f)] float gustBank = 1f;
        [Tooltip("How quickly it settles into a new heading. Lower banks more lazily.")]
        [SerializeField] float gustBankSmoothing = 9f;
        [Tooltip("Second, faster ripple layered on the path so it is not a clean sine.")]
        [SerializeField] float gustWaveSecondary = 0.22f;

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
        [Tooltip("Strength of the gust pulse layered over the sheet's travel.")]
        [SerializeField, Range(0f, 0.35f)] float paperSurge = 0.13f;
        [Tooltip("How far a sheet flutters up and down as it goes.")]
        [SerializeField] float paperFlutter = 26f;
        [SerializeField] float paperFlutterRate = 11f;

        class Flyer
        {
            public RectTransform Rt;
            public RectTransform Ring;   // what actually turns; see MakeBand
            public Image Img;
            public Vector2 Start;
            public float Delay, Life, Lift, Spin, Wave, Drift;
            public float Progress;   // 0-1 along the flight, integrated so it never goes backwards
            public float Angle;      // smoothed bank, so it eases into turns
            public float Alpha;      // peak opacity for this one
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
            // No sprite assigned means the generated streak, which is the default look.
            // Tornado bands are arcs too — a partial ring spinning is what sells the
            // rotation, where a closed ring would look static however fast it turned.
            Sprite gustArt = windSprite != null ? windSprite
                : gustStyle == GustStyle.Streak ? UiFactory.Streak()
                : gustStyle == GustStyle.Tornado ? UiFactory.Ring()
                : UiFactory.Bow();
            for (int i = 0; i < gustCount; i++)
                _gusts.Add(gustStyle == GustStyle.Tornado
                    ? MakeBand("Band" + i, gustArt)
                    : Make("Gust" + i, gustArt, gustWidth));
            for (int i = 0; i < maxPapers; i++) _papers.Add(Make("Paper" + i, paperSprite, paperSize));
        }

        Flyer Make(string name, Sprite sprite, float width)
        {
            var img = UiFactory.Panel(_rt, name, Color.white, sprite);
            img.type = Image.Type.Simple;
            img.preserveAspect = false;   // thickness is set per instance
            img.raycastTarget = false;
            var rt = (RectTransform)img.transform;
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            float h = (sprite != null && sprite.rect.width > 0f)
                ? width * (sprite.rect.height / sprite.rect.width) : width;
            rt.sizeDelta = new Vector2(width, h);
            rt.gameObject.SetActive(false);
            return new Flyer { Rt = rt, Ring = rt, Img = img };
        }

        /// <summary>
        /// One ring of the funnel, built as two nodes on purpose: the outer one carries the
        /// squash that turns a circle into an edge-on ellipse, the inner one spins.
        /// Unity composes a transform as T*R*S, so doing both on one node would rotate the
        /// already-squashed arc — it would tumble end over end instead of turning about the
        /// funnel's axis. Parent-squash over child-spin applies them in the order needed.
        /// </summary>
        Flyer MakeBand(string name, Sprite sprite)
        {
            var holder = UiFactory.Rect(_rt, name);
            holder.anchorMin = new Vector2(0.5f, 0.5f);
            holder.anchorMax = new Vector2(0.5f, 0.5f);
            holder.pivot = new Vector2(0.5f, 0.5f);
            holder.sizeDelta = new Vector2(tornadoMouth, tornadoMouth);

            var img = UiFactory.Panel(holder, name + "Ring", Color.white, sprite);
            img.type = Image.Type.Simple;
            img.preserveAspect = false;
            img.raycastTarget = false;
            var inner = (RectTransform)img.transform;   // stretched to the holder by Rect()
            holder.gameObject.SetActive(false);
            return new Flyer { Rt = holder, Ring = inner, Img = img };
        }

        /// <summary>
        /// Blows the gusts across and carries the given sheets away. Positions come from
        /// the meter in world space, so the sheets appear exactly where the pile was.
        /// </summary>
        public void Play(List<Vector3> sheetWorldPositions)
        {
            if (_rt == null) return;

            float halfW = _rt.rect.width * 0.5f;

            // Work out the band the pile actually occupies, so the gusts appear on it
            // rather than sweeping the whole screen at arbitrary heights.
            int sheets = sheetWorldPositions != null ? sheetWorldPositions.Count : 0;
            float bandLo = 0f, bandHi = 0f, pileX = halfW * 0.5f;
            if (sheets > 0)
            {
                bandLo = float.MaxValue; bandHi = float.MinValue;
                float sumX = 0f;
                for (int i = 0; i < sheets; i++)
                {
                    Vector3 l = _rt.InverseTransformPoint(sheetWorldPositions[i]);
                    if (l.y < bandLo) bandLo = l.y;
                    if (l.y > bandHi) bandHi = l.y;
                    sumX += l.x;
                }
                pileX = sumX / sheets;
                bandLo -= gustBandPadding;
                bandHi += gustBandPadding;
            }

            float band0 = (bandLo + bandHi) * 0.5f;

            for (int i = 0; i < _gusts.Count; i++)
            {
                var g = _gusts[i];
                float t = _gusts.Count > 1 ? i / (float)(_gusts.Count - 1) : 0.5f;
                // Jitter the spacing so they are not evenly ruled across the band.
                float band = Mathf.Lerp(bandLo, bandHi, Mathf.Clamp01(t + (Hash(i, 9) - 0.5f) * 0.18f));
                // Each streak gets its own length, thickness, colour and opacity, so the
                // gust reads as many trails at different depths rather than copies.
                if (gustStyle == GustStyle.Tornado)
                {
                    // Bands belong to one funnel: no stagger, shared lifetime. Geometry is
                    // laid out each frame in Update so the whole thing moves as a unit.
                    float u = _gusts.Count > 1 ? i / (float)(_gusts.Count - 1) : 0f;
                    float hgt = Mathf.Lerp(tornadoMouth, tornadoTip, Mathf.Pow(u, tornadoTaper));
                    g.Rt.sizeDelta = new Vector2(hgt, hgt);
                    var tc = Color.Lerp(streakColorA, streakColorB, u);
                    tc.a = 0f; g.Img.color = tc;
                    // The tip is fainter, so the funnel fades out rather than stopping dead.
                    g.Alpha = streakAlpha * Mathf.Lerp(1f, 0.3f, u);
                    g.Wave = u;                       // position along the funnel
                    g.Delay = 0f;
                    g.Life = tornadoTravel;
                    g.Drift = 1f;
                    g.Start = new Vector2(pileX + gustEntryOffset, band0);
                    g.Progress = 0f;
                    g.Angle = 0f;
                    g.Rt.localScale = new Vector3(tornadoSquash, 1f, 1f);
                    g.Rt.localRotation = Quaternion.identity;
                    g.Ring.localRotation = Quaternion.identity;
                    g.Rt.anchoredPosition = g.Start;
                    g.Rt.gameObject.SetActive(true);
                    g.Active = true;
                    continue;
                }

                if (windSprite == null && gustStyle == GustStyle.Bow)
                {
                    float sz = Mathf.Lerp(bowSizeMin, bowSizeMax, Hash(i, 11));
                    g.Rt.sizeDelta = new Vector2(sz, sz);
                    var bc = Color.Lerp(streakColorA, streakColorB, Hash(i, 13));
                    bc.a = 0f; g.Img.color = bc;
                    g.Alpha = streakAlpha * Mathf.Lerp(0.6f, 1f, Hash(i, 14));
                    g.Spin = Mathf.Lerp(bowSpinMin, bowSpinMax, Hash(i, 16));
                    g.Wave = Hash(i, 17) * 360f;          // start angle of the curl
                    g.Drift = Mathf.Lerp(0.8f, 1.25f, Hash(i, 18));
                }
                else if (windSprite == null)
                {
                    float len = Mathf.Lerp(streakLengthMin, streakLengthMax, Hash(i, 11));
                    float thick = Mathf.Lerp(streakThicknessMin, streakThicknessMax, Hash(i, 12));
                    g.Rt.sizeDelta = new Vector2(len, thick);
                    var col = Color.Lerp(streakColorA, streakColorB, Hash(i, 13));
                    col.a = 0f;
                    g.Img.color = col;
                    g.Alpha = streakAlpha * Mathf.Lerp(0.55f, 1f, Hash(i, 14));
                }
                else g.Alpha = 1f;

                g.Start = new Vector2(pileX + gustEntryOffset + Hash(i, 15) * gustEntryOffset, band);
                g.Delay = Hash(i, 1) * gustStagger;
                g.Life = gustTravel * Mathf.Lerp(0.85f, 1.2f, Hash(i, 2));
                g.Wave = gustWaveAmplitude * Mathf.Lerp(0.6f, 1.4f, Hash(i, 3));
                g.Drift = 0f;
                g.Active = true;
                g.Angle = 0f;
                g.Rt.localScale = Vector3.one;
                g.Rt.localRotation = Quaternion.identity;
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
                p.Wave = Hash(i, 10) * Mathf.PI * 2f;   // phase, so sheets do not move in unison
                p.Progress = 0f;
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

                if (gustStyle == GustStyle.Tornado)
                {
                    float u = g.Wave;                                  // 0 at mouth, 1 at tip
                    float headX = Mathf.Lerp(g.Start.x, -halfW - tornadoLength, t);
                    // Bands trail behind the mouth, so the funnel keeps its shape as it flies.
                    float bx = headX + u * tornadoLength;
                    float by = g.Start.y + Mathf.Sin(t * Mathf.PI * 2f * gustWaveCycles) * tornadoWave
                                         + Mathf.Sin(u * Mathf.PI * 1.3f) * tornadoWave * 0.6f;
                    g.Rt.anchoredPosition = new Vector2(bx, by);
                    // Spin plus a twist along the length: the offset per band is what turns
                    // rings rotating in step into a spiral running down the funnel.
                    g.Ring.localRotation = Quaternion.Euler(
                        0f, 0f, _time * tornadoSpin + u * tornadoTwist);
                    SetAlpha(g.Img, Mathf.Sin(t * Mathf.PI) * g.Alpha);
                    continue;
                }

                float endX = -halfW - gustWidth * 0.6f;
                float span = g.Start.x - endX;
                float x = g.Start.x - span * t;

                // Two frequencies so the path is not a clean sine.
                float w1 = t * Mathf.PI * 2f * gustWaveCycles;
                float w2 = w1 * 2.7f + g.Drift;
                float y = g.Start.y + (Mathf.Sin(w1) + Mathf.Sin(w2) * gustWaveSecondary) * g.Wave;
                g.Rt.anchoredPosition = new Vector2(x, y);

                // Point it along its own velocity, so it flies its path instead of sliding
                // along flat. The sprite's nose is its left end, hence the negated vector:
                // travelling straight left then means no rotation at all.
                float vx = -span / g.Life;
                float vy = (Mathf.Cos(w1) * Mathf.PI * 2f * gustWaveCycles
                            + Mathf.Cos(w2) * Mathf.PI * 2f * gustWaveCycles * 2.7f * gustWaveSecondary)
                           * g.Wave / g.Life;
                if (gustStyle == GustStyle.Bow)
                {
                    // A bow starts as a tight curl and unspools into a trailing sweep as it
                    // travels — stretching the arc horizontally while it flattens vertically
                    // is what turns the loop into a streak.
                    float u = Mathf.Clamp01(t);
                    float sx = Mathf.Lerp(1f, g.Drift * bowStretch, u * u);
                    float sy = Mathf.Lerp(1f, bowFlatten, u);
                    g.Rt.localScale = new Vector3(sx, sy, 1f);
                    // Turn slowly as it unwinds, rather than banking to the path.
                    g.Rt.localRotation = Quaternion.Euler(0f, 0f, g.Wave + g.Spin * u);
                }
                else
                {
                    float target = Mathf.Atan2(-vy * gustBank, -vx) * Mathf.Rad2Deg;
                    // Eased, not snapped. The raw heading swings fast enough to judder; a
                    // gust should lean into a turn and come out of it.
                    g.Angle = Mathf.LerpAngle(g.Angle, target,
                                              1f - Mathf.Exp(-gustBankSmoothing * Time.deltaTime));
                    g.Rt.localRotation = Quaternion.Euler(0f, 0f, g.Angle);
                }
                // Fade in and out so gusts arrive and leave rather than popping.
                SetAlpha(g.Img, Mathf.Sin(t * Mathf.PI) * g.Alpha);
            }

            for (int i = 0; i < _papers.Count; i++)
            {
                var p = _papers[i];
                if (!p.Active) continue;
                float t = (_time - p.Delay) / p.Life;
                if (t < 0f) { any = true; continue; }
                if (t >= 1f) { p.Active = false; p.Rt.gameObject.SetActive(false); continue; }
                any = true;

                // Speed is integrated rather than the position being sampled from a curve.
                // Adding a surge straight onto an eased position makes the sheet drift back
                // toward the pile whenever the pulse turns negative; modulating a speed that
                // is always positive gives the same gusting without ever reversing.
                float v = 1.6f * (1f - t * 0.75f);                              // hard snatch, long tail
                float gustPulse = 1f + paperSurge * Mathf.Sin(t * Mathf.PI * 2f + p.Wave);
                p.Progress = Mathf.Min(1f, p.Progress + v * gustPulse * (Time.deltaTime / p.Life));
                float x = p.Start.x - (halfW * 2f + paperOvershoot) * p.Progress * p.Drift;

                // Lift peaks early and settles as the sheet loses the gust, with a flutter
                // that fades out — paper falling out of the air rather than tracing an arc.
                float lift = Mathf.Sin(t * Mathf.PI * 0.82f) * p.Lift;
                float flutter = Mathf.Sin(t * paperFlutterRate + p.Wave) * paperFlutter * (1f - t * 0.45f);
                p.Rt.anchoredPosition = new Vector2(x, p.Start.y + lift + flutter);

                // Tumble with a wobble on top, so it turns unevenly like a caught sheet.
                p.Rt.localRotation = Quaternion.Euler(0f, 0f,
                    p.Spin * t + Mathf.Sin(t * 7f + p.Wave) * 16f);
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
