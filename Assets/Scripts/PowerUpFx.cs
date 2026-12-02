using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PawType
{
    /// <summary>
    /// The big moment when a power-up fires, one of its own for each of the four, on a
    /// layer over everything in the game (but under Settings), made in code and never in
    /// the way of a tap.
    ///
    /// Every one starts the same way: the power-up's picture leaps from its key to the
    /// middle of the play area on a burst of rays, its name slams in under it, and a ring
    /// goes out. Then each does its own thing:
    ///   Fire:   a hot flash at the edges, embers streaming up, sparks, a shake.
    ///   Ice:    frost creeps in round the edges and stays while the words are frozen,
    ///           snow drifts down the whole time, and ice shards burst out.
    ///   Slash:  three huge claw gashes rip across the screen with a white flash, sparks
    ///           fly off them and the play area shakes hard.
    ///   Turtle: slow ripples roll out, the edges go mossy green while the words are slowed,
    ///           and leaves float lazily across.
    ///
    /// Display only: TypingGame decides that a power-up fired and calls <see cref="Play"/>.
    /// Runs on game time, so it stops with the game while Settings is open.
    /// </summary>
    public class PowerUpFx : MonoBehaviour
    {
        public enum Kind { Fire, Ice, Slash, Turtle }

        const float IconSize = 176f;
        const float RaysSize = 600f;
        const float WordSize = 64f;
        const float BadgeHeight = 100f;
        const float BadgeRadius = 50f;
        const float BadgeRim = 7f;
        const float FlyTime = 0.24f;        // the picture's leap from the key
        const float HoldUntil = 0.78f;      // then it pops away
        const float CalloutLife = 1.08f;
        const int ParticleCount = 160;
        const int RingCount = 14;
        const int FlightCount = 6;
        const int GashCount = 3;
        const float FrameIn = 4f;           // alpha per second the lasting frames ease at


        class Particle
        {
            public RectTransform Rt;
            public Image Img;
            public bool Live;
            public Vector2 Pos, Vel;
            public float Gravity, Drag, Age, Life, Rot, Spin, Size0, Size1, Aspect;
            public float Wobble, WobbleFreq, Phase, FadeIn, Alpha;
            public bool AlignToVelocity;
            public Color A, B;
        }

        class Ring
        {
            public RectTransform Rt;
            public Image Img;
            public bool Live;
            public Vector2 Pos;
            public float Age, Life, Size0, Size1, Alpha;
            public Color Color;
        }

        /// <summary>A charge just earned, on its way from its word to its pill.</summary>
        class Flight
        {
            public RectTransform Rt;
            public Image Glow, Icon;
            public bool Live;
            public Vector2 From, Ctrl;
            public RectTransform To;
            public float Age, Life, Trail;
            public Color Color;
            public Action<bool> Done;
        }

        class Gash
        {
            public RectTransform Rt;
            public Image Glow, Core;
            public float Delay;
        }

        RectTransform _root, _stage;
        RectTransform _back, _raysLayer, _partsLayer, _clawLayer, _front;
        readonly Flight[] _flights = new Flight[FlightCount];
        int _nextFlight;

        // Shake: the play area and what is drawn with it.
        RectTransform[] _shakers = new RectTransform[0];
        Vector2[] _shakeBase = new Vector2[0];
        float _shakeAge = 99f, _shakeLife, _shakeAmp;
        bool _shaking;

        // The whole-screen washes.
        Image _flash;
        float _flashAge = 99f, _flashLife, _flashPeak;
        Image _heat;
        float _heatAge = 99f;
        Image _frost;
        Func<bool> _frostWhile;
        float _frostAge = 99f;
        Image _moss;
        Func<bool> _mossWhile;
        float _mossAge = 99f;

        // The callout: picture, rays, name.
        RectTransform _iconRt, _raysRt, _wordRt;
        Image _icon, _rays;
        TMP_Text _word;
        Image _badgeFill;
        CanvasGroup _badgeGroup;
        Kind _kind;
        float _callAge = 99f;
        bool _arrived;
        Vector2 _from, _at;
        Color _color;

        Gash[] _gashes = new Gash[GashCount];
        float _clawAge = 99f;
        bool _sparked;

        readonly Particle[] _parts = new Particle[ParticleCount];
        int _nextPart;
        readonly Ring[] _rings = new Ring[RingCount];
        int _nextRing;
        float _snowClock, _leafClock;

        /// <summary>
        /// Makes the layer over everything on <paramref name="canvasRoot"/>. The pictures
        /// land in the middle of <paramref name="stage"/> (the play area), and it and the
        /// <paramref name="shakeWith"/> rects shake when a power-up hits hard.
        /// </summary>
        public static PowerUpFx Create(RectTransform canvasRoot, RectTransform stage,
                                       params RectTransform[] shakeWith)
        {
            // The canvas's last child, so it draws over the keyboard and the HUD; Settings
            // has a canvas of its own above it. Not a nested canvas of its own: TextMesh
            // Pro sizes its outlines from the canvas's camera, which a nested one lacks,
            // and the name came out soft and rimless. Nothing on it takes taps.
            var rt = UiFactory.Rect(canvasRoot, "PowerUpFx");
            rt.SetAsLastSibling();
            var fx = rt.gameObject.AddComponent<PowerUpFx>();
            fx.Build(rt, stage, shakeWith);
            return fx;
        }

        void Build(RectTransform root, RectTransform stage, RectTransform[] shakeWith)
        {
            _root = root;
            _stage = stage;

            // A rect inside another that shakes already would shake twice over.
            var list = new System.Collections.Generic.List<RectTransform>();
            if (stage != null) list.Add(stage);
            if (shakeWith != null)
                foreach (var r in shakeWith)
                {
                    if (r == null) continue;
                    bool inside = false;
                    foreach (var o in list) if (r != o && r.IsChildOf(o)) inside = true;
                    if (!inside && !list.Contains(r)) list.Add(r);
                }
            _shakers = list.ToArray();
            _shakeBase = new Vector2[_shakers.Length];

            _back = UiFactory.Rect(root, "Back");
            _raysLayer = UiFactory.Rect(root, "Rays");
            _partsLayer = UiFactory.Rect(root, "Particles");
            _clawLayer = UiFactory.Rect(root, "Claws");
            _front = UiFactory.Rect(root, "Front");

            _heat = Wash("Heat", FrameSprite());
            _frost = Wash("Frost", FrameSprite());
            _moss = Wash("Moss", FrameSprite());
            _flash = Wash("Flash", UiFactory.SolidRect());

            _raysRt = Centred(_raysLayer, "Burst", RaysSize, out _rays, Rays());

            for (int i = 0; i < ParticleCount; i++)
            {
                Image img;
                var prt = Centred(_partsLayer, "P" + i, 10f, out img, null);
                img.gameObject.SetActive(false);
                _parts[i] = new Particle { Rt = prt, Img = img };
            }

            for (int i = 0; i < GashCount; i++) _gashes[i] = MakeGash(i);

            for (int i = 0; i < RingCount; i++)
            {
                Image img;
                var rrt = Centred(_front, "Ring" + i, 10f, out img, UiFactory.FullRing());
                img.gameObject.SetActive(false);
                _rings[i] = new Ring { Rt = rrt, Img = img };
            }

            // Charges on their way to a pill: a glow in the power-up's colour, its picture on it.
            for (int i = 0; i < FlightCount; i++)
            {
                Image glow, icon;
                var frt = Centred(_front, "Gain" + i, 10f, out glow, UiFactory.Orb());
                var irt = Centred(frt, "Icon", 10f, out icon, null);
                irt.anchorMin = new Vector2(0.24f, 0.24f);
                irt.anchorMax = new Vector2(0.76f, 0.76f);
                irt.sizeDelta = Vector2.zero;
                icon.preserveAspect = true;
                frt.gameObject.SetActive(false);
                _flights[i] = new Flight { Rt = frt, Glow = glow, Icon = icon };
            }

            _iconRt = Centred(_front, "Icon", IconSize, out _icon, null);
            _icon.preserveAspect = true;

            // The name, white on a chunky pill of the power-up's colour with a cream rim
            // and the pack's outline, like the HUD's pills: it reads over anything.
            var rim = UiFactory.Panel(_front, "Badge", new Color(1f, 0.96f, 0.87f, 1f), UiFactory.RoundedRect());
            rim.pixelsPerUnitMultiplier = 20f / BadgeRadius;
            _wordRt = rim.rectTransform;
            _wordRt.anchorMin = _wordRt.anchorMax = new Vector2(0.5f, 0.5f);
            _wordRt.pivot = new Vector2(0.5f, 0.5f);
            _badgeGroup = rim.gameObject.AddComponent<CanvasGroup>();
            _badgeGroup.blocksRaycasts = false;
            _badgeGroup.interactable = false;
            var border = UiFactory.AddBorder(_wordRt, 5);
            border.pixelsPerUnitMultiplier = 20f / BadgeRadius;
            _badgeFill = UiFactory.Panel(_wordRt, "Fill", Color.white, UiFactory.RoundedRect());
            _badgeFill.pixelsPerUnitMultiplier = 20f / (BadgeRadius - BadgeRim);
            _badgeFill.rectTransform.offsetMin = new Vector2(BadgeRim, BadgeRim);
            _badgeFill.rectTransform.offsetMax = new Vector2(-BadgeRim, -BadgeRim);
            _word = UiFactory.Label(_badgeFill.rectTransform, "Word", "", WordSize, Color.white);
            _word.fontStyle = FontStyles.Bold;
            _word.textWrappingMode = TextWrappingModes.NoWrap;
            _word.characterSpacing = 4f;

            HideCallout();
        }

        Image Wash(string name, Sprite sprite)
        {
            var img = UiFactory.Panel(_back, name, Color.clear, sprite);
            img.type = Image.Type.Simple;
            img.enabled = false;
            return img;
        }

        static RectTransform Centred(RectTransform parent, string name, float size, out Image img, Sprite sprite)
        {
            var rt = UiFactory.Rect(parent, name);
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(size, size);
            img = rt.gameObject.AddComponent<Image>();
            img.sprite = sprite;
            img.type = Image.Type.Simple;
            img.raycastTarget = false;
            return rt;
        }

        Gash MakeGash(int i)
        {
            var rt = UiFactory.Rect(_clawLayer, "Gash" + i);
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0f, 0.5f);
            var g = new Gash { Rt = rt, Delay = i * 0.055f };
            g.Glow = GashImage(rt, "Glow", 1f);
            g.Core = GashImage(rt, "Core", 0.38f);
            rt.gameObject.SetActive(false);
            return g;
        }

        static Image GashImage(RectTransform parent, string name, float thickness)
        {
            var rt = UiFactory.Rect(parent, name);
            rt.anchorMin = new Vector2(0f, 0.5f - thickness * 0.5f);
            rt.anchorMax = new Vector2(1f, 0.5f + thickness * 0.5f);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = GashSprite();
            img.type = Image.Type.Filled;
            img.fillMethod = Image.FillMethod.Horizontal;
            img.fillOrigin = (int)Image.OriginHorizontal.Left;
            img.raycastTarget = false;
            return img;
        }

        // ------------------------------------------------------------------ play

        /// <summary>
        /// Fires the power-up's moment. <paramref name="fromKey"/> is the key it was
        /// pressed on (the picture leaps from there); <paramref name="lasting"/>, for Ice
        /// and Turtle, says whether the words are still frozen or slowed, and the frame
        /// round the screen stays until it says no.
        /// </summary>
        public void Play(Kind kind, RectTransform fromKey, Func<bool> lasting = null)
        {
            _kind = kind;
            _color = ColorOf(kind);
            FitAboveKeys(_heat.rectTransform);
            FitAboveKeys(_frost.rectTransform);
            FitAboveKeys(_moss.rectTransform);
            _at = StageCentre() + new Vector2(0f, StageSize().y * 0.06f);
            _from = fromKey != null ? Local(fromKey.TransformPoint(fromKey.rect.center)) : _at;
            _arrived = false;
            // Slash lands its claws first and the picture slams in just after.
            _callAge = kind == Kind.Slash ? -0.1f : 0f;

            _icon.sprite = PowerUpColors.Icon(kind.ToString());
            if (_icon.sprite == null && kind == Kind.Slash) _icon.sprite = UiFactory.ClawSlash();
            _word.text = WordFor(kind);
            _badgeFill.color = _color;
            _wordRt.sizeDelta = new Vector2(_word.GetPreferredValues(_word.text).x + 2f * (BadgeRim + 34f), BadgeHeight);
            _rays.color = Color.clear;

            switch (kind)
            {
                case Kind.Fire:
                    _heatAge = 0f;
                    Flash(new Color(1f, 0.62f, 0.22f), 0.32f, 0.35f);
                    Shake(13f, 0.4f);
                    break;
                case Kind.Ice:
                    _frostAge = 0f;
                    _frostWhile = lasting;
                    Flash(new Color(0.86f, 0.95f, 1f), 0.42f, 0.45f);
                    Shake(5f, 0.25f);
                    for (int i = 0; i < 34; i++) Snowflake(true);
                    _snowClock = 0f;
                    break;
                case Kind.Slash:
                    _clawAge = 0f;
                    _sparked = false;
                    LayGashes();
                    Flash(Color.white, 0.55f, 0.28f);
                    Shake(20f, 0.38f);
                    break;
                case Kind.Turtle:
                    _mossAge = 0f;
                    _mossWhile = lasting;
                    Flash(new Color(0.78f, 0.95f, 0.66f), 0.25f, 0.6f);
                    _leafClock = 0f;
                    break;
            }
        }

        // The edge frames run down the screen's sides and along its top, and fade out
        // before the keyboard: frost over the keys would be in the way of the very typing
        // it is buying time for.
        void FitAboveKeys(RectTransform rt)
        {
            var r = _root.rect;
            float bottom = StageCentre().y - StageSize().y * 0.5f;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(r.width, r.yMax - bottom);
            rt.anchoredPosition = new Vector2(r.center.x, (r.yMax + bottom) * 0.5f);
        }

        static string WordFor(Kind k)
        {
            switch (k)
            {
                case Kind.Fire: return "FLAME!";
                case Kind.Ice: return "FREEZE!";
                case Kind.Slash: return "SLASH!";
                default: return "SLOW!";
            }
        }

        static Color ColorOf(Kind k)
        {
            switch (k)
            {
                case Kind.Fire: return PowerUpColors.Fire;
                case Kind.Ice: return PowerUpColors.Ice;
                case Kind.Slash: return PowerUpColors.Slash;
                default: return PowerUpColors.Turtle;
            }
        }

        /// <summary>Puts everything away at once, for a level's end or the game's.</summary>
        public void Clear()
        {
            _callAge = _heatAge = _frostAge = _mossAge = _clawAge = _flashAge = 99f;
            _frostWhile = _mossWhile = null;
            HideCallout();
            _heat.enabled = _frost.enabled = _moss.enabled = _flash.enabled = false;
            for (int i = 0; i < GashCount; i++) _gashes[i].Rt.gameObject.SetActive(false);
            for (int i = 0; i < ParticleCount; i++) { _parts[i].Live = false; _parts[i].Img.gameObject.SetActive(false); }
            for (int i = 0; i < RingCount; i++) { _rings[i].Live = false; _rings[i].Img.gameObject.SetActive(false); }
            // A charge on its way to its pill keeps going: the word that ends a level
            // still lands its power-up. CancelGains stops them, for a new run.
            StopShake();
        }

        /// <summary>Drops every charge still flying, telling each listener it never landed.</summary>
        public void CancelGains()
        {
            for (int i = 0; i < FlightCount; i++) EndFlight(_flights[i], false);
        }

        // ------------------------------------------------------------------ a charge earned

        const float GainSize = 150f;

        /// <summary>
        /// A power-up charge was just earned at <paramref name="fromWorld"/>: a burst there,
        /// then its picture, glowing in its colour, arcs to <paramref name="to"/> trailing
        /// sparkles and bursts as it lands. <paramref name="done"/> hears true when it
        /// lands, false if it was cut short.
        /// </summary>
        public void Gain(Sprite icon, Color color, Vector3 fromWorld, RectTransform to, Action<bool> done)
        {
            if (to == null) { if (done != null) done(false); return; }
            var f = _flights[_nextFlight];
            _nextFlight = (_nextFlight + 1) % FlightCount;
            EndFlight(f, false);

            f.Live = true;
            f.From = Local(fromWorld);
            f.To = to;
            var end = Local(to.TransformPoint(to.rect.center));
            // A bend to one side, the way a tossed thing travels: always arching upward.
            var mid = (f.From + end) * 0.5f;
            var along = end - f.From;
            var side = new Vector2(-along.y, along.x).normalized;
            if (side.y < 0f) side = -side;
            f.Ctrl = mid + side * Mathf.Min(260f, along.magnitude * 0.3f);
            f.Age = 0f;
            f.Life = Mathf.Clamp(0.42f + along.magnitude / 4200f, 0.45f, 0.75f);
            f.Trail = 0f;
            f.Color = color;
            f.Done = done;
            var bright = Color.Lerp(color, Color.white, 0.3f);
            f.Glow.color = Color.Lerp(color, Color.white, 0.15f);
            f.Icon.sprite = icon;
            f.Icon.enabled = icon != null;
            f.Icon.color = Color.white;
            f.Rt.gameObject.SetActive(true);
            f.Rt.SetAsLastSibling();

            // Where the word was: a ring and a puff of sparkles.
            AddRing(f.From, 50f, 280f, 0.42f, bright, 1f);
            AddRing(f.From, 30f, 170f, 0.3f, Color.white, 0.9f, 0.04f);
            for (int i = 0; i < 10; i++) GainSpark(f.From, color, 280f, 620f, 46f);
            StepFlight(f, 0f);
        }

        void StepFlights(float dt)
        {
            for (int i = 0; i < FlightCount; i++)
                if (_flights[i].Live) StepFlight(_flights[i], dt);
        }

        void StepFlight(Flight f, float dt)
        {
            f.Age += dt;
            float u = Mathf.Clamp01(f.Age / f.Life);
            if (f.To == null) { EndFlight(f, false); return; }
            var end = Local(f.To.TransformPoint(f.To.rect.center));
            // Slow off the mark, fast into the pill.
            float e = Mathf.Lerp(u, u * u, 0.75f);
            float k = 1f - e;
            var pos = k * k * f.From + 2f * k * e * f.Ctrl + e * e * end;
            f.Rt.anchoredPosition = pos;
            // It jumps out big where the word was, and shrinks to the pill's size on the way.
            float s = u < 0.16f ? Mathf.Lerp(0.3f, 1.3f, u / 0.16f)
                                : Mathf.Lerp(1.3f, 0.6f, (u - 0.16f) / 0.84f);
            f.Rt.sizeDelta = new Vector2(GainSize * s, GainSize * s);
            f.Rt.localEulerAngles = new Vector3(0f, 0f, Mathf.Sin(f.Age * 14f) * 10f);

            // The trail.
            f.Trail += dt;
            while (f.Trail > 0.016f)
            {
                f.Trail -= 0.016f;
                // A soft tail in the power-up's colour, and sparkles shaken off it.
                var tail = Spawn(UiFactory.Orb());
                tail.Pos = pos;
                tail.Life = 0.34f;
                tail.Size0 = GainSize * 0.62f * s;
                tail.Size1 = 6f;
                tail.A = Color.Lerp(f.Color, Color.white, 0.2f);
                tail.B = f.Color;
                tail.A.a = tail.B.a = 0.7f;
                var p = Spawn(UiFactory.Sparkle());
                p.Pos = pos + UnityEngine.Random.insideUnitCircle * 26f;
                p.Vel = UnityEngine.Random.insideUnitCircle * 120f;
                p.Drag = 2f;
                p.Life = UnityEngine.Random.Range(0.35f, 0.6f);
                p.Size0 = UnityEngine.Random.Range(34f, 62f) * s;
                p.Size1 = 3f;
                p.Spin = UnityEngine.Random.Range(-360f, 360f);
                p.A = Color.white;
                p.B = Color.Lerp(f.Color, Color.white, 0.2f);
            }

            if (u < 1f) return;
            // Landed: rings off the pill and sparkles thrown out of it.
            var bright = Color.Lerp(f.Color, Color.white, 0.3f);
            AddRing(end, 50f, 300f, 0.48f, bright, 1f);
            AddRing(end, 30f, 190f, 0.34f, Color.white, 0.95f, 0.05f);
            for (int i = 0; i < 16; i++) GainSpark(end, f.Color, 320f, 760f, 54f);
            EndFlight(f, true);
        }

        void GainSpark(Vector2 at, Color color, float slow, float fast, float size)
        {
            var p = Spawn(UiFactory.Sparkle());
            float a = UnityEngine.Random.value * Mathf.PI * 2f;
            p.Pos = at;
            p.Vel = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * UnityEngine.Random.Range(slow, fast);
            p.Drag = 3.4f;
            p.Gravity = -260f;
            p.Life = UnityEngine.Random.Range(0.4f, 0.75f);
            p.Size0 = UnityEngine.Random.Range(size * 0.6f, size * 1.3f);
            p.Size1 = 3f;
            p.Spin = UnityEngine.Random.Range(-320f, 320f);
            p.A = Color.white;
            p.B = Color.Lerp(color, Color.white, 0.15f);
        }

        void EndFlight(Flight f, bool landed)
        {
            if (f == null || !f.Live) return;
            f.Live = false;
            f.Rt.gameObject.SetActive(false);
            var done = f.Done;
            f.Done = null;
            if (done != null) done(landed);
        }

        void Flash(Color c, float peak, float life)
        {
            _flash.color = new Color(c.r, c.g, c.b, 0f);
            _flashPeak = peak;
            _flashLife = life;
            _flashAge = 0f;
        }

        void Shake(float amp, float life)
        {
            if (!_shaking)
                for (int i = 0; i < _shakers.Length; i++)
                    if (_shakers[i] != null) _shakeBase[i] = _shakers[i].anchoredPosition;
            _shaking = true;
            _shakeAmp = amp;
            _shakeLife = life;
            _shakeAge = 0f;
        }

        void StopShake()
        {
            if (!_shaking) return;
            for (int i = 0; i < _shakers.Length; i++)
                if (_shakers[i] != null) _shakers[i].anchoredPosition = _shakeBase[i];
            _shaking = false;
        }

        void OnDisable()
        {
            StopShake();
        }

        // ------------------------------------------------------------------ update

        void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            StepShake(dt);
            StepWashes(dt);
            StepCallout(dt);
            StepClaws(dt);
            StepEmitters(dt);
            StepFlights(dt);
            StepParticles(dt);
            StepRings(dt);
        }

        void StepShake(float dt)
        {
            if (!_shaking) return;
            _shakeAge += dt;
            if (_shakeAge >= _shakeLife) { StopShake(); return; }
            float k = 1f - _shakeAge / _shakeLife;
            float amp = _shakeAmp * k * k;
            float t = _shakeAge * 38f;
            var off = new Vector2(Mathf.Sin(t * 1.13f) + Mathf.Sin(t * 2.71f) * 0.5f,
                                  Mathf.Cos(t * 0.97f) + Mathf.Sin(t * 2.29f) * 0.5f) * (amp / 1.5f);
            for (int i = 0; i < _shakers.Length; i++)
                if (_shakers[i] != null) _shakers[i].anchoredPosition = _shakeBase[i] + off;
        }

        void StepWashes(float dt)
        {
            // The flash: up in a blink, then away.
            _flashAge += dt;
            if (_flashAge < _flashLife)
            {
                float p = _flashAge / _flashLife;
                float a = p < 0.12f ? p / 0.12f : Mathf.Pow(1f - (p - 0.12f) / 0.88f, 2f);
                var c = _flash.color; c.a = a * _flashPeak; _flash.color = c;
                _flash.enabled = true;
            }
            else _flash.enabled = false;

            // Fire's heat: the edges flare orange and flicker as it dies down.
            _heatAge += dt;
            const float heatLife = 1.5f;
            if (_heatAge < heatLife)
            {
                float p = _heatAge / heatLife;
                float a = p < 0.08f ? p / 0.08f : Mathf.Pow(1f - (p - 0.08f) / 0.92f, 1.4f);
                a *= 0.85f + 0.15f * Mathf.Sin(_heatAge * 31f) * Mathf.Sin(_heatAge * 17f);
                var hot = Color.Lerp(new Color(1f, 0.78f, 0.25f), new Color(0.92f, 0.22f, 0.05f), p);
                hot.a = 0.9f * a;
                _heat.color = hot;
                _heat.enabled = true;
            }
            else _heat.enabled = false;

            StepFrame(_frost, ref _frostAge, _frostWhile, new Color(0.80f, 0.93f, 1f), 0.8f, dt);
            StepFrame(_moss, ref _mossAge, _mossWhile, new Color(0.50f, 0.80f, 0.36f), 0.6f, dt);
        }

        // A frame round the screen that stays while its power-up lasts: in quickly, and
        // gone softly once it ends.
        void StepFrame(Image img, ref float age, Func<bool> lasting, Color tint, float peak, float dt)
        {
            if (age >= 99f) { img.enabled = false; return; }
            age += dt;
            bool on = age < 0.9f || (lasting != null && lasting());
            float a = img.enabled ? img.color.a : 0f;
            float target = on ? peak : 0f;
            // A quick swell past its level as it lands, so it reads as arriving.
            if (age < 0.35f) target = peak * (1f + 0.25f * Mathf.Sin(age / 0.35f * Mathf.PI));
            a = Mathf.MoveTowards(a, target, (on ? FrameIn : FrameIn * 0.6f) * dt);
            tint.a = a;
            img.color = tint;
            img.enabled = a > 0.001f;
            if (!on && a <= 0f) age = 99f;
        }

        bool Lasting(Func<bool> f, float age) { return age < 99f && f != null && f(); }

        void HideCallout()
        {
            _iconRt.gameObject.SetActive(false);
            _raysRt.gameObject.SetActive(false);
            _wordRt.gameObject.SetActive(false);
        }

        void StepCallout(float dt)
        {
            if (_callAge >= CalloutLife) return;
            _callAge += dt;
            if (_callAge >= CalloutLife) { HideCallout(); return; }
            float t = _callAge;
            if (t < 0f) { HideCallout(); return; }

            _iconRt.gameObject.SetActive(true);
            Vector2 pos;
            float scale, rot = 0f;
            if (_kind == Kind.Slash)
            {
                // Slammed down from big, no leap.
                float p = Mathf.Clamp01(t / 0.14f);
                pos = _at;
                scale = Mathf.Lerp(2.3f, 1f, EaseOutCubic(p));
                rot = Mathf.Lerp(-28f, 0f, EaseOutBack(p));
            }
            else
            {
                float p = Mathf.Clamp01(t / FlyTime);
                // An arc, not a straight line: up first, then across.
                var mid = Vector2.Lerp(_from, _at, 0.5f) + new Vector2(0f, 120f);
                float e = EaseOutCubic(p);
                pos = Vector2.Lerp(Vector2.Lerp(_from, mid, e), Vector2.Lerp(mid, _at, e), e);
                scale = Mathf.LerpUnclamped(0.4f, 1f, EaseOutBack(p));
            }

            float arriveAt = _kind == Kind.Slash ? 0.06f : FlyTime * 0.92f;
            if (!_arrived && t >= arriveAt) { _arrived = true; Arrive(); }

            // Each holds itself its own way while it is up.
            float hold = Mathf.Clamp01((t - FlyTime) / 0.1f);
            switch (_kind)
            {
                case Kind.Fire:
                    scale *= 1f + hold * 0.06f * Mathf.Sin(t * 26f) * Mathf.Sin(t * 11f);
                    rot += hold * 4f * Mathf.Sin(t * 19f);
                    break;
                case Kind.Ice:
                    rot += hold * 5f * Mathf.Sin(t * 60f) * Mathf.Exp(-(t - FlyTime) * 6f);
                    break;
                case Kind.Slash:
                    scale *= 1f + hold * 0.04f * Mathf.Sin(t * 30f);
                    break;
                case Kind.Turtle:
                    rot += hold * 9f * Mathf.Sin(t * 3.2f);
                    pos.y += hold * 10f * Mathf.Sin(t * 3.2f + 1f);
                    break;
            }

            float alpha = 1f;
            if (t > HoldUntil)
            {
                float q = (t - HoldUntil) / (CalloutLife - HoldUntil);
                scale *= 1f + 0.55f * EaseOutCubic(q);
                alpha = 1f - q * q;
            }

            _iconRt.anchoredPosition = pos;
            _iconRt.localScale = Vector3.one * scale;
            _iconRt.localEulerAngles = new Vector3(0f, 0f, rot);
            _icon.color = new Color(1f, 1f, 1f, alpha);

            // The rays come up behind it as it lands and turn slowly (the turtle's,
            // more slowly still).
            float r = Mathf.Clamp01((t - arriveAt + 0.04f) / 0.18f);
            if (r > 0f)
            {
                _raysRt.gameObject.SetActive(true);
                _raysRt.anchoredPosition = _at;
                float spin = _kind == Kind.Turtle ? 14f : 70f;
                _raysRt.localEulerAngles = new Vector3(0f, 0f, -t * spin);
                _raysRt.localScale = Vector3.one * Mathf.Lerp(0.35f, 1f, EaseOutBack(r)) *
                                     (t > HoldUntil ? 1f + 0.3f * (t - HoldUntil) / (CalloutLife - HoldUntil) : 1f);
                var rc = Color.Lerp(_color, Color.white, 0.5f);
                rc.a = 0.62f * r * alpha;
                _rays.color = rc;
            }

            // The name slams in under the picture.
            float w = (t - arriveAt - 0.02f) / 0.16f;
            if (w > 0f)
            {
                _wordRt.gameObject.SetActive(true);
                float s = 1f + 0.8f * (1f - EaseOutCubic(Mathf.Clamp01(w)));
                if (t > HoldUntil) s *= 1f + 0.2f * (t - HoldUntil) / (CalloutLife - HoldUntil);
                _wordRt.anchoredPosition = _at + new Vector2(0f, -IconSize * 0.5f - BadgeHeight * 0.5f - 6f);
                _wordRt.localScale = Vector3.one * s;
                _wordRt.localEulerAngles = new Vector3(0f, 0f, _kind == Kind.Slash ? -4f : 0f);
                _badgeGroup.alpha = Mathf.Clamp01(w * 3f) * alpha;
            }
        }

        // The picture has landed: the ring goes out and each throws its own burst.
        void Arrive()
        {
            var light = Color.Lerp(_color, Color.white, 0.55f);
            switch (_kind)
            {
                case Kind.Fire:
                    AddRing(_at, IconSize * 0.4f, IconSize * 3.6f, 0.5f, new Color(1f, 0.85f, 0.45f), 0.95f);
                    for (int i = 0; i < 22; i++) FireSpark();
                    break;
                case Kind.Ice:
                    AddRing(_at, IconSize * 0.4f, IconSize * 3.8f, 0.55f, new Color(0.9f, 0.97f, 1f), 1f);
                    for (int i = 0; i < 18; i++) IceShard();
                    break;
                case Kind.Slash:
                    AddRing(_at, IconSize * 0.3f, IconSize * 4.2f, 0.4f, light, 1f);
                    break;
                case Kind.Turtle:
                    // Slow ripples, one after another.
                    for (int i = 0; i < 3; i++)
                        AddRing(_at, IconSize * 0.5f, IconSize * 5f, 1.9f, new Color(0.75f, 0.95f, 0.6f), 0.75f, i * 0.42f);
                    for (int i = 0; i < 14; i++) Leaf(true);
                    break;
            }
        }

        // ------------------------------------------------------------------ slash

        void LayGashes()
        {
            var size = StageSize();
            var c = StageCentre();
            // A right paw's swipe: from the top right down to the bottom left.
            var d = new Vector2(-1f, -0.7f).normalized;
            var nrm = new Vector2(-d.y, d.x);
            float len = Mathf.Max(_root.rect.width, 300f) * 1.2f;
            float[] offs = { -110f, 0f, 110f };
            float[] lens = { 0.82f, 1f, 0.86f };
            float[] thick = { 112f, 132f, 104f };
            float angle = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg;
            var glow = Color.Lerp(PowerUpColors.Slash, Color.white, 0.25f);
            for (int i = 0; i < GashCount; i++)
            {
                var g = _gashes[i];
                float l = len * lens[i];
                var mid = c + nrm * offs[i] + d * (i - 1) * 24f;
                g.Rt.anchoredPosition = mid - d * l * 0.5f;
                g.Rt.sizeDelta = new Vector2(l, thick[i]);
                g.Rt.localEulerAngles = new Vector3(0f, 0f, angle);
                g.Rt.localScale = Vector3.one;
                g.Glow.color = new Color(glow.r, glow.g, glow.b, 0.85f);
                g.Core.color = Color.white;
                g.Glow.fillAmount = g.Core.fillAmount = 0f;
                g.Rt.gameObject.SetActive(true);
            }
        }

        void StepClaws(float dt)
        {
            if (_clawAge >= 99f) return;
            _clawAge += dt;
            const float rip = 0.085f, hold = 0.42f, gone = 0.8f;
            bool any = false;
            for (int i = 0; i < GashCount; i++)
            {
                var g = _gashes[i];
                float t = _clawAge - g.Delay;
                if (t < 0f) { any = true; continue; }
                if (t >= gone) { g.Rt.gameObject.SetActive(false); continue; }
                any = true;
                float fill = EaseOutCubic(Mathf.Clamp01(t / rip));
                g.Glow.fillAmount = g.Core.fillAmount = fill;
                float fade = t > hold ? (t - hold) / (gone - hold) : 0f;
                // Thins and fades, the core going first so it cools from white to purple.
                g.Rt.localScale = new Vector3(1f, Mathf.Lerp(1f, 0.35f, fade), 1f);
                var gc = g.Glow.color; gc.a = 0.85f * (1f - fade); g.Glow.color = gc;
                g.Core.color = new Color(1f, 1f, 1f, Mathf.Clamp01(1f - fade * 1.6f));
            }
            if (!_sparked && _clawAge > 0.05f)
            {
                _sparked = true;
                for (int i = 0; i < GashCount; i++)
                    for (int k = 0; k < 10; k++) SlashSpark(_gashes[i]);
            }
            if (!any) _clawAge = 99f;
        }

        // ------------------------------------------------------------------ emitters

        void StepEmitters(float dt)
        {
            // Fire: embers stream up from the bottom of the play area for most of a second.
            if (_heatAge < 0.95f)
            {
                int want = Mathf.RoundToInt(dt * 70f + UnityEngine.Random.value * 0.6f);
                for (int i = 0; i < want; i++) Ember();
            }

            // Ice: snow keeps falling while the words are frozen.
            if (Lasting(_frostWhile, _frostAge) || _frostAge < 0.9f)
            {
                _snowClock += dt;
                while (_snowClock > 0.11f) { _snowClock -= 0.11f; Snowflake(false); }
            }

            // Turtle: leaves drift across while the words are slowed.
            if (Lasting(_mossWhile, _mossAge))
            {
                _leafClock += dt;
                while (_leafClock > 0.42f) { _leafClock -= 0.42f; Leaf(false); }
            }
        }

        void Ember()
        {
            var size = StageSize();
            var c = StageCentre();
            var p = Spawn(UiFactory.Orb());
            p.Pos = new Vector2(c.x + (UnityEngine.Random.value - 0.5f) * size.x,
                                c.y - size.y * 0.5f + UnityEngine.Random.Range(-20f, 60f));
            p.Vel = new Vector2(UnityEngine.Random.Range(-40f, 40f), UnityEngine.Random.Range(380f, 820f));
            p.Gravity = 260f;
            p.Drag = 0.4f;
            p.Life = UnityEngine.Random.Range(0.8f, 1.5f);
            p.Size0 = UnityEngine.Random.Range(12f, 30f);
            p.Size1 = 2f;
            p.Wobble = UnityEngine.Random.Range(20f, 70f);
            p.WobbleFreq = UnityEngine.Random.Range(3f, 7f);
            p.A = new Color(1f, 0.93f, 0.5f, 1f);
            p.B = new Color(0.9f, 0.2f, 0.04f, 1f);
            p.FadeIn = 0.06f;
        }

        void FireSpark()
        {
            var p = Spawn(UiFactory.Sparkle());
            float a = UnityEngine.Random.value * Mathf.PI * 2f;
            float s = UnityEngine.Random.Range(420f, 980f);
            p.Pos = _at;
            p.Vel = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * s;
            p.Gravity = -500f;
            p.Drag = 3.2f;
            p.Life = UnityEngine.Random.Range(0.45f, 0.8f);
            p.Size0 = UnityEngine.Random.Range(30f, 58f);
            p.Size1 = 4f;
            p.Spin = UnityEngine.Random.Range(-300f, 300f);
            p.A = new Color(1f, 0.97f, 0.7f, 1f);
            p.B = new Color(1f, 0.45f, 0.1f, 1f);
        }

        void IceShard()
        {
            var p = Spawn(ShardSprite());
            float a = UnityEngine.Random.value * Mathf.PI * 2f;
            float s = UnityEngine.Random.Range(520f, 1050f);
            p.Pos = _at;
            p.Vel = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * s;
            p.Gravity = -700f;
            p.Drag = 2.6f;
            p.Life = UnityEngine.Random.Range(0.55f, 0.95f);
            p.Size0 = UnityEngine.Random.Range(34f, 64f);
            p.Size1 = 10f;
            p.Aspect = 0.36f;
            p.AlignToVelocity = true;
            p.A = new Color(1f, 1f, 1f, 1f);
            p.B = new Color(0.55f, 0.82f, 1f, 1f);
        }

        void Snowflake(bool anywhere)
        {
            var size = StageSize();
            var c = StageCentre();
            var p = Spawn(SnowSprite());
            float top = c.y + size.y * 0.5f;
            p.Pos = new Vector2(c.x + (UnityEngine.Random.value - 0.5f) * size.x * 1.05f,
                                anywhere ? c.y + (UnityEngine.Random.value - 0.35f) * size.y
                                         : top + 30f);
            p.Vel = new Vector2(UnityEngine.Random.Range(-25f, 25f), -UnityEngine.Random.Range(70f, 150f));
            p.Life = UnityEngine.Random.Range(2.6f, 4.2f);
            p.Size0 = UnityEngine.Random.Range(18f, 46f);
            p.Size1 = p.Size0 * 0.85f;
            p.Spin = UnityEngine.Random.Range(-70f, 70f);
            p.Wobble = UnityEngine.Random.Range(14f, 40f);
            p.WobbleFreq = UnityEngine.Random.Range(1f, 2.2f);
            p.A = new Color(1f, 1f, 1f, 0.95f);
            p.B = new Color(0.82f, 0.93f, 1f, 0.9f);
            p.FadeIn = anywhere ? 0.3f : 0.15f;
        }

        void SlashSpark(Gash g)
        {
            var p = Spawn(UiFactory.Sparkle());
            float ang = g.Rt.localEulerAngles.z * Mathf.Deg2Rad;
            var d = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang));
            var nrm = new Vector2(-d.y, d.x);
            p.Pos = g.Rt.anchoredPosition + d * g.Rt.sizeDelta.x * UnityEngine.Random.Range(0.1f, 0.95f);
            p.Vel = nrm * UnityEngine.Random.Range(-520f, 520f) + d * UnityEngine.Random.Range(150f, 450f);
            p.Drag = 3.5f;
            p.Gravity = -300f;
            p.Life = UnityEngine.Random.Range(0.35f, 0.7f);
            p.Size0 = UnityEngine.Random.Range(22f, 46f);
            p.Size1 = 2f;
            p.Spin = UnityEngine.Random.Range(-400f, 400f);
            p.A = Color.white;
            p.B = Color.Lerp(PowerUpColors.Slash, Color.white, 0.35f);
        }

        void Leaf(bool burst)
        {
            var size = StageSize();
            var c = StageCentre();
            var p = Spawn(LeafSprite());
            if (burst)
            {
                float a = UnityEngine.Random.value * Mathf.PI * 2f;
                p.Pos = _at;
                p.Vel = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * UnityEngine.Random.Range(160f, 340f);
                p.Drag = 0.9f;
                p.Life = UnityEngine.Random.Range(2f, 3f);
            }
            else
            {
                p.Pos = new Vector2(c.x - size.x * 0.5f - 40f,
                                    c.y + (UnityEngine.Random.value - 0.3f) * size.y * 0.9f);
                p.Vel = new Vector2(UnityEngine.Random.Range(70f, 120f), UnityEngine.Random.Range(-20f, 10f));
                p.Life = UnityEngine.Random.Range(5f, 7f);
            }
            p.Gravity = -18f;
            p.Size0 = UnityEngine.Random.Range(30f, 50f);
            p.Size1 = p.Size0;
            p.Aspect = 1f;
            p.Rot = UnityEngine.Random.Range(0f, 360f);
            p.Spin = UnityEngine.Random.Range(-80f, 80f);
            p.Wobble = UnityEngine.Random.Range(20f, 45f);
            p.WobbleFreq = UnityEngine.Random.Range(0.8f, 1.6f);
            float g = UnityEngine.Random.value;
            p.A = Color.Lerp(new Color(0.55f, 0.82f, 0.3f), new Color(0.82f, 0.9f, 0.35f), g);
            p.B = p.A;
            p.FadeIn = 0.25f;
        }

        Particle Spawn(Sprite sprite)
        {
            // The next slot, oldest first when the pool is full.
            var p = _parts[_nextPart];
            _nextPart = (_nextPart + 1) % ParticleCount;
            p.Live = true;
            p.Img.sprite = sprite;
            p.Img.gameObject.SetActive(true);
            p.Age = 0f;
            p.Gravity = p.Drag = p.Rot = p.Spin = p.Wobble = p.WobbleFreq = p.FadeIn = 0f;
            p.Aspect = 1f;
            p.AlignToVelocity = false;
            p.Phase = UnityEngine.Random.value * 10f;
            p.Alpha = 1f;
            return p;
        }

        void StepParticles(float dt)
        {
            for (int i = 0; i < ParticleCount; i++)
            {
                var p = _parts[i];
                if (!p.Live) continue;
                p.Age += dt;
                if (p.Age >= p.Life) { p.Live = false; p.Img.gameObject.SetActive(false); continue; }
                float u = p.Age / p.Life;
                p.Vel *= Mathf.Exp(-p.Drag * dt);
                p.Vel.y += p.Gravity * dt;
                p.Pos += p.Vel * dt;
                p.Rot += p.Spin * dt;

                var pos = p.Pos;
                if (p.Wobble > 0f) pos.x += Mathf.Sin(p.Age * p.WobbleFreq * Mathf.PI * 2f + p.Phase) * p.Wobble;
                p.Rt.anchoredPosition = pos;

                float s = Mathf.Lerp(p.Size0, p.Size1, u);
                p.Rt.sizeDelta = new Vector2(s, s * p.Aspect);
                float rot = p.AlignToVelocity && p.Vel.sqrMagnitude > 1f
                    ? Mathf.Atan2(p.Vel.y, p.Vel.x) * Mathf.Rad2Deg : p.Rot;
                p.Rt.localEulerAngles = new Vector3(0f, 0f, rot);

                var col = Color.Lerp(p.A, p.B, u);
                float a = p.FadeIn > 0f ? Mathf.Clamp01(p.Age / p.FadeIn) : 1f;
                a *= 1f - Mathf.Pow(u, 3f);
                col.a *= a;
                p.Img.color = col;
            }
        }

        void AddRing(Vector2 pos, float from, float to, float life, Color color, float alpha, float delay = 0f)
        {
            var r = _rings[_nextRing];
            _nextRing = (_nextRing + 1) % RingCount;
            r.Live = true;
            r.Pos = pos;
            r.Age = -delay;
            r.Life = life;
            r.Size0 = from;
            r.Size1 = to;
            r.Color = color;
            r.Alpha = alpha;
            r.Img.gameObject.SetActive(false);
        }

        void StepRings(float dt)
        {
            for (int i = 0; i < RingCount; i++)
            {
                var r = _rings[i];
                if (!r.Live) continue;
                r.Age += dt;
                if (r.Age < 0f) continue;
                if (r.Age >= r.Life) { r.Live = false; r.Img.gameObject.SetActive(false); continue; }
                float u = r.Age / r.Life;
                r.Img.gameObject.SetActive(true);
                r.Rt.anchoredPosition = r.Pos;
                float s = Mathf.Lerp(r.Size0, r.Size1, EaseOutCubic(u));
                r.Rt.sizeDelta = new Vector2(s, s);
                var c = r.Color; c.a = r.Alpha * Mathf.Pow(1f - u, 1.5f);
                r.Img.color = c;
            }
        }

        // ------------------------------------------------------------------ geometry

        Vector2 Local(Vector3 world)
        {
            return _root.InverseTransformPoint(world);
        }

        Vector2 StageCentre()
        {
            if (_stage == null) return Vector2.zero;
            return Local(_stage.TransformPoint(_stage.rect.center));
        }

        Vector2 StageSize()
        {
            if (_stage == null) return _root.rect.size;
            var a = Local(_stage.TransformPoint(_stage.rect.min));
            var b = Local(_stage.TransformPoint(_stage.rect.max));
            return new Vector2(Mathf.Abs(b.x - a.x), Mathf.Abs(b.y - a.y));
        }

        static float EaseOutCubic(float x) { x = 1f - Mathf.Clamp01(x); return 1f - x * x * x; }

        static float EaseOutBack(float x)
        {
            const float c1 = 1.9f, c3 = c1 + 1f;
            x = Mathf.Clamp01(x) - 1f;
            return 1f + c3 * x * x * x + c1 * x * x;
        }

        // ------------------------------------------------------------------ art

        static Sprite _raysSprite, _snowSprite, _leafSprite, _shardSprite, _gashSprite, _frameSprite;

        /// <summary>
        /// The lasting edge frame: thick down both sides and along the top, its inner edge
        /// wavy so it reads as frost or moss creeping in rather than a border, and nothing
        /// at all along the bottom, where it meets the keyboard.
        /// </summary>
        static Sprite FrameSprite()
        {
            if (_frameSprite != null) return _frameSprite;
            _frameSprite = Make(128, 256, "PawType_EdgeFrame", (u, v) =>
            {
                float x = (u + 1f) * 0.5f, y = (v + 1f) * 0.5f;     // 0..1
                float side = Mathf.Min(x, 1f - x);
                float top = 1f - y;
                float waveS = 1f + 0.35f * Mathf.Sin(y * 37f) * Mathf.Sin(y * 13f + 1.3f);
                float waveT = 1f + 0.35f * Mathf.Sin(x * 29f + 0.7f) * Mathf.Sin(x * 11f);
                float a = Mathf.Max(1f - side / (0.14f * waveS), 1f - top / (0.08f * waveT));
                a = Smooth(a);
                return a * a * Smooth(y / 0.3f);
            });
            return _frameSprite;
        }

        static Sprite Make(int w, int h, string name, Func<float, float, float> alpha)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                name = name
            };
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    // -1..1 across each side.
                    float u = ((x + 0.5f) / w) * 2f - 1f, v = ((y + 0.5f) / h) * 2f - 1f;
                    float a = Mathf.Clamp01(alpha(u, v));
                    px[y * w + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(a * 255f));
                }
            tex.SetPixels32(px);
            tex.Apply(false, false);
            var s = Sprite.Create(tex, new Rect(0f, 0f, w, h), new Vector2(0.5f, 0.5f), 100f, 0,
                                  SpriteMeshType.FullRect);
            s.name = name;
            return s;
        }

        static float Smooth(float e) { e = Mathf.Clamp01(e); return e * e * (3f - 2f * e); }

        /// <summary>A sunburst: fourteen soft rays fading out from a bright middle.</summary>
        static Sprite Rays()
        {
            if (_raysSprite != null) return _raysSprite;
            _raysSprite = Make(256, 256, "PawType_Rays", (u, v) =>
            {
                float r = Mathf.Sqrt(u * u + v * v);
                if (r >= 1f) return 0f;
                float th = Mathf.Atan2(v, u);
                float ray = Smooth((Mathf.Cos(th * 14f) - 0.1f) / 0.6f);
                float fall = Mathf.Pow(1f - r, 1.3f);
                float core = Smooth(1f - r / 0.32f);
                return Mathf.Max(ray * fall, core * 0.85f);
            });
            return _raysSprite;
        }

        // Distance from p to the segment a-b.
        static float Seg(Vector2 p, Vector2 a, Vector2 b)
        {
            var ab = b - a;
            float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
            return (p - (a + ab * t)).magnitude;
        }

        /// <summary>A six-armed snowflake, each arm with two pairs of little branches.</summary>
        static Sprite SnowSprite()
        {
            if (_snowSprite != null) return _snowSprite;
            _snowSprite = Make(64, 64, "PawType_Snowflake", (u, v) =>
            {
                var p = new Vector2(u, v);
                float d = p.magnitude - 0.13f;
                for (int k = 0; k < 6; k++)
                {
                    float a = k * Mathf.PI / 3f;
                    var dir = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                    var side = new Vector2(-dir.y, dir.x);
                    d = Mathf.Min(d, Seg(p, Vector2.zero, dir * 0.9f));
                    var b1 = dir * 0.5f;
                    d = Mathf.Min(d, Seg(p, b1, b1 + (dir + side).normalized * 0.28f));
                    d = Mathf.Min(d, Seg(p, b1, b1 + (dir - side).normalized * 0.28f));
                    var b2 = dir * 0.72f;
                    d = Mathf.Min(d, Seg(p, b2, b2 + (dir + side).normalized * 0.16f));
                    d = Mathf.Min(d, Seg(p, b2, b2 + (dir - side).normalized * 0.16f));
                }
                return Smooth(1f - (d - 0.03f) / 0.06f);
            });
            return _snowSprite;
        }

        /// <summary>A leaf on the diagonal, with a paler line down its middle.</summary>
        static Sprite LeafSprite()
        {
            if (_leafSprite != null) return _leafSprite;
            _leafSprite = Make(64, 64, "PawType_Leaf", (u, v) =>
            {
                // Turned 45 degrees: x runs tip to stem.
                float x = (u + v) * 0.7071f, y = (v - u) * 0.7071f;
                if (Mathf.Abs(x) >= 0.95f) return 0f;
                float t = x / 0.95f;
                float half = 0.42f * Mathf.Pow(1f - t * t, 0.8f) * (1f - 0.18f * t);
                float edge = Smooth((half - Mathf.Abs(y)) / 0.06f);
                float rib = Mathf.Abs(y) < 0.025f && Mathf.Abs(t) < 0.85f ? 0.55f : 1f;
                return edge * rib;
            });
            return _leafSprite;
        }

        /// <summary>A diamond splinter, stretched long per particle.</summary>
        static Sprite ShardSprite()
        {
            if (_shardSprite != null) return _shardSprite;
            _shardSprite = Make(64, 64, "PawType_Shard", (u, v) =>
            {
                float d = Mathf.Abs(u) + Mathf.Abs(v);
                return Smooth((1f - d) / 0.12f);
            });
            return _shardSprite;
        }

        /// <summary>
        /// One claw gash: a long stroke, fattest a third of the way along and tapering to
        /// a point at each end, soft across its width.
        /// </summary>
        static Sprite GashSprite()
        {
            if (_gashSprite != null) return _gashSprite;
            _gashSprite = Make(512, 64, "PawType_Gash", (u, v) =>
            {
                float t = (u + 1f) * 0.5f;      // 0..1 along
                float k = t < 0.32f ? t / 0.32f : 1f - (t - 0.32f) / 0.68f;
                float half = Mathf.Pow(Mathf.Clamp01(k), 0.7f);
                if (half <= 0.01f) return 0f;
                float e = 1f - Mathf.Abs(v) / half;
                return Smooth(e / 0.55f);
            });
            return _gashSprite;
        }
    }
}
