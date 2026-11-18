using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace PawType
{
    /// <summary>
    /// What a combo looks like. Every cleared word throws its points up from where it
    /// was; a COMBO tile joins the HUD row once a streak gets going, punches on every
    /// clear and steps through yellow, green, magenta and purple as the multiplier
    /// climbs, with a bar under it draining towards the streak running out; each step up the multiplier flashes a ring and says so; a bonus life
    /// pops over the lives meter; and a broken streak shakes the tile, turns it red
    /// and drops it away.
    ///
    /// Display only, and all of it generated: TypingGame owns the combo and calls in.
    /// Lives on a full-screen layer drawn over the words, the meters and the HUD, but
    /// under the keyboard and the level card.
    /// </summary>
    public class ComboEffects : MonoBehaviour
    {
        [Header("Combo tile")]
        [Tooltip("Centre of the tile from the top-left corner, in line with the level " +
                 "and score tiles.")]
        [SerializeField] Vector2 tileCentre = new Vector2(426f, -64f);
        [SerializeField] Vector2 tileSize = new Vector2(140f, 80f);
        [Tooltip("The streak at which the tile appears. One word is not a combo.")]
        [SerializeField] int showFrom = 2;
        [SerializeField] float lipHeight = 8f;
        [Tooltip("The tile and the points step through these as the multiplier climbs, " +
                 "an equal share of the way to the maximum each; the last is the maximum. " +
                 "Steps, not a blend: halfway between two of these is mud.")]
        [SerializeField] Color[] heatColors =
        {
            new Color(1.00f, 0.84f, 0.24f, 1f),   // yellow
            new Color(0.42f, 0.80f, 0.36f, 1f),   // green
            new Color(0.93f, 0.34f, 0.74f, 1f),   // magenta
            new Color(0.58f, 0.37f, 0.88f, 1f),   // purple
        };
        [Tooltip("From this step on the tile's text is white rather than dark.")]
        [SerializeField] int lightTextFrom = 2;
        [SerializeField] Color darkTextColor = new Color(0.36f, 0.26f, 0.20f, 1f);
        [SerializeField] Color captionColor = new Color(0.45f, 0.33f, 0.44f, 1f);
        [Tooltip("The colour the tile turns as a streak breaks.")]
        [SerializeField] Color brokenColor = new Color(0.90f, 0.22f, 0.24f, 1f);
        [SerializeField] float captionSize = 18f;
        [SerializeField] float valueSize = 40f;
        [Tooltip("How much bigger the tile jumps on a clear, and on a step up.")]
        [SerializeField] float punch = 0.22f;
        [SerializeField] float milestonePunch = 0.45f;

        [Header("Timer bar")]
        [Tooltip("Under the tile: how far below it, how tall, and how far in from its " +
                 "sides.")]
        [SerializeField] float timerGap = 6f;
        [SerializeField] float timerHeight = 10f;
        [SerializeField] float timerInset = 8f;
        [SerializeField] Color timerBackColor = new Color(0.12f, 0.10f, 0.16f, 0.55f);
        [Tooltip("Below this share of the time left the bar flashes red.")]
        [SerializeField, Range(0f, 1f)] float timerWarnBelow = 0.3f;

        [Header("Points")]
        [SerializeField] float popRise = 90f;
        [SerializeField] float popDuration = 0.9f;
        [Tooltip("Points text size at the start of a streak; it grows with the streak.")]
        [SerializeField] float popSize = 34f;
        [SerializeField] float popSizePerCombo = 1f;
        [SerializeField] float popMaxSize = 54f;
        [SerializeField] Color lifeColor = new Color(1.00f, 0.42f, 0.48f, 1f);

        [Header("Step up")]
        [Tooltip("The ring is the combo's own colour. The flash inside it is that colour " +
                 "taken this far towards white, so it still reads as light.")]
        [SerializeField, Range(0f, 1f)] float flashWhiten = 0.35f;
        [SerializeField] float flashDuration = 0.5f;

        [Header("Break")]
        [SerializeField] float breakDuration = 0.65f;

        const int PoolSize = 10;

        class Pop
        {
            public RectTransform Rt;
            public TMP_Text Text;
            public Vector2 From;
            public float Age, Life, Rise, Peak;
            public Color Color;
            public bool Live;
        }

        RectTransform _layer;
        RectTransform _tile;
        CanvasGroup _tileGroup;
        Image _lip, _face, _glow, _halo, _flash;
        TMP_Text _caption, _value;
        RectTransform _timerFill;
        Image _timerFillImg;
        float _timer, _timerShown;
        readonly Pop[] _pops = new Pop[PoolSize];
        int _next;

        int _combo;
        float _heat;
        float _punchAge = 99f, _punchAmp;
        float _appearAge = 99f;
        float _flashAge = 99f;
        float _breakAge = -1f;
        bool _shown;
        float _time;

        public void Build()
        {
            _layer = (RectTransform)transform;

            for (int i = 0; i < PoolSize; i++)
            {
                var t = UiFactory.Label(_layer, "Pop" + i, "", popSize, Color.white);
                t.textWrappingMode = TextWrappingModes.NoWrap;
                // A dark rim, so white and yellow points stay readable over cream paper.
                t.outlineWidth = 0.22f;
                t.outlineColor = UiFactory.PackOutline;
                var rt = (RectTransform)t.transform;
                rt.anchorMin = rt.anchorMax = Vector2.zero;
                rt.pivot = new Vector2(0.5f, 0.5f);
                rt.sizeDelta = new Vector2(300f, 80f);
                t.gameObject.SetActive(false);
                _pops[i] = new Pop { Rt = rt, Text = t };
            }

            BuildTile();
            ResetCombo();
        }

        void BuildTile()
        {
            _tile = UiFactory.Rect(_layer, "ComboTile");
            _tile.anchorMin = _tile.anchorMax = new Vector2(0f, 1f);
            _tile.pivot = new Vector2(0.5f, 0.5f);
            _tile.sizeDelta = tileSize;
            _tile.anchoredPosition = tileCentre;
            _tileGroup = _tile.gameObject.AddComponent<CanvasGroup>();
            _tileGroup.blocksRaycasts = false;
            _tileGroup.interactable = false;

            // Behind the tile: a soft glow that breathes at the top multiplier, a ring
            // and a flash that burst out on each step up.
            _glow = Behind("Glow", UiFactory.Orb(), 1f);
            // Wide and short, and only a little wider than the tile: this layer draws
            // over the HUD, so a round glow would spill across the score tile beside it.
            _glow.rectTransform.sizeDelta = new Vector2(tileSize.x * 1.2f, tileSize.y * 1.9f);
            _halo = Behind("Halo", Halo(), 1f);
            _flash = Behind("Flash", UiFactory.Orb(), 1f);

            _lip = UiFactory.Panel(_tile, "Lip", Color.white);
            var face = UiFactory.Panel(_tile, "Face", Color.white);
            _face = face;
            ((RectTransform)face.transform).offsetMin = new Vector2(0f, lipHeight);
            UiFactory.AddBorder(_tile);

            var faceRt = (RectTransform)face.transform;
            _caption = UiFactory.Label(faceRt, "Caption", "COMBO", captionSize, captionColor);
            var capRt = (RectTransform)_caption.transform;
            capRt.anchorMin = new Vector2(0f, 0.60f);
            capRt.offsetMax = new Vector2(0f, -3f);
            _caption.characterSpacing = 6f;

            _value = UiFactory.Label(faceRt, "Value", "", valueSize, darkTextColor);
            ((RectTransform)_value.transform).anchorMax = new Vector2(1f, 0.68f);

            // The streak's clock, under the tile and part of it, so it punches, shakes
            // and fades with it.
            var back = UiFactory.Panel(_tile, "Timer", timerBackColor);
            back.pixelsPerUnitMultiplier = 40f / Mathf.Max(2f, timerHeight);
            var backRt = (RectTransform)back.transform;
            backRt.anchorMin = new Vector2(0f, 0f);
            backRt.anchorMax = new Vector2(1f, 0f);
            backRt.pivot = new Vector2(0.5f, 1f);
            backRt.offsetMin = new Vector2(timerInset, -timerGap - timerHeight);
            backRt.offsetMax = new Vector2(-timerInset, -timerGap);

            _timerFillImg = UiFactory.Panel(backRt, "Fill", Color.white);
            _timerFillImg.pixelsPerUnitMultiplier = 40f / Mathf.Max(2f, timerHeight - 4f);
            _timerFill = (RectTransform)_timerFillImg.transform;
            _timerFill.offsetMin = new Vector2(2f, 2f);
            _timerFill.offsetMax = new Vector2(-2f, -2f);
        }

        /// <summary>
        /// How much of the streak's time is left, 0 to 1. Pushed every frame; the bar
        /// drains with it and refills quickly rather than snapping when a word clears.
        /// </summary>
        public void SetTimer(float fraction)
        {
            _timer = Mathf.Clamp01(fraction);
        }

        Image Behind(string name, Sprite sprite, float scale)
        {
            var img = UiFactory.Panel(_tile, name, Color.clear, sprite);
            img.type = Image.Type.Simple;
            var rt = (RectTransform)img.transform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            float d = Mathf.Max(tileSize.x, tileSize.y) * scale;
            rt.sizeDelta = new Vector2(d, d);
            return img;
        }

        /// <summary>
        /// A word was cleared. <paramref name="heat"/> is how far the multiplier is
        /// towards its maximum, 0 to 1; <paramref name="stepUp"/> is set when this clear
        /// raised it, and <paramref name="multiplier"/> is what it rose to.
        /// </summary>
        public void Cleared(Vector3 worldPos, int points, int combo, float heat,
                            bool stepUp, float multiplier)
        {
            _combo = combo;
            _heat = Mathf.Clamp01(heat);

            float size = Mathf.Min(popMaxSize, popSize + popSizePerCombo * Mathf.Max(0, combo - 1));
            Spawn(ToLocal(worldPos), "+" + points.ToString("N0"), HeatColor(_heat),
                  size, popRise, popDuration);

            if (combo < showFrom) return;

            _breakAge = -1f;
            if (!_shown)
            {
                _shown = true;
                _appearAge = 0f;
                _timerShown = 0f;
                _tile.gameObject.SetActive(true);
            }
            _value.text = combo.ToString();
            _punchAge = 0f;
            _punchAmp = stepUp ? milestonePunch : punch;
            Recolour(_heat);

            if (stepUp)
            {
                _flashAge = 0f;
                // Below the timer bar, not over it.
                Spawn(TileCentreLocal() + new Vector2(0f, -tileSize.y * 0.5f - timerGap
                                                          - timerHeight - 30f),
                      "x" + multiplier.ToString("0.##") + " SCORE!", HeatColor(_heat),
                      popSize, 40f, popDuration * 1.3f);
            }
        }

        /// <summary>A life came back from the streak. Popped over the lives meter.</summary>
        public void BonusLife(Vector3 worldPos)
        {
            Spawn(ToLocal(worldPos), "+1 LIFE", lifeColor, popSize + 4f, popRise, popDuration * 1.4f);
        }

        /// <summary>The streak is over: shake the tile, grey it, drop it away.</summary>
        public void Broke()
        {
            _combo = 0;
            if (!_shown || _breakAge >= 0f) return;
            _breakAge = 0f;
        }

        /// <summary>Quietly back to no streak, as at the start of a level.</summary>
        public void ResetCombo()
        {
            _combo = 0;
            _heat = 0f;
            _shown = false;
            _breakAge = -1f;
            _flashAge = _punchAge = _appearAge = 99f;
            if (_tile != null) _tile.gameObject.SetActive(false);
        }

        void Update()
        {
            if (_layer == null) return;
            float dt = Time.deltaTime;
            _time += dt;

            for (int i = 0; i < _pops.Length; i++) StepPop(_pops[i], dt);
            if (_shown) { StepTile(dt); StepTimer(dt); }
        }

        void StepTile(float dt)
        {
            _punchAge += dt;
            _appearAge += dt;
            _flashAge += dt;

            // Pops in with an overshoot, then jumps on every clear.
            float appear = _appearAge < 0.22f ? Overshoot(_appearAge / 0.22f) : 1f;
            float k = Mathf.Clamp01(_punchAge / 0.25f);
            float s = appear * (1f + _punchAmp * (1f - k) * (1f - k));
            Vector2 pos = tileCentre;
            float alpha = 1f;

            if (_breakAge >= 0f)
            {
                _breakAge += dt;
                float b = _breakAge / Mathf.Max(0.05f, breakDuration);
                // Shakes for the first half, then sinks and fades.
                float shake = Mathf.Clamp01(1f - b * 2f);
                pos.x += Mathf.Sin(_breakAge * 70f) * 9f * shake;
                Recolour(_heat, Mathf.Clamp01(b * 3f));
                float drop = Mathf.Clamp01((b - 0.45f) / 0.55f);
                pos.y -= drop * drop * 30f;
                s *= 1f - 0.25f * drop;
                alpha = 1f - drop;
                if (b >= 1f)
                {
                    _shown = false;
                    _breakAge = -1f;
                    _tile.gameObject.SetActive(false);
                    return;
                }
            }

            _tile.anchoredPosition = pos;
            _tile.localScale = new Vector3(s, s, 1f);
            _tileGroup.alpha = alpha;

            // The step-up burst: a ring racing out and a flash, both gone in half a second.
            float f = Mathf.Clamp01(_flashAge / Mathf.Max(0.05f, flashDuration));
            bool flashing = f < 1f && _breakAge < 0f;
            var ring = HeatColor(_heat);
            SetBurst(_halo, ring, flashing, 0.7f + 1.5f * Ease(f), (1f - f) * 0.9f);
            SetBurst(_flash, Color.Lerp(ring, Color.white, flashWhiten), flashing,
                     0.8f + 0.9f * Ease(f), (1f - f) * (1f - f) * 0.8f);

            // At the top multiplier the tile glows and keeps glowing.
            float glow = _heat >= 0.999f && _breakAge < 0f
                ? 0.26f + 0.14f * Mathf.Sin(_time * 6f) : 0f;
            var gc = HeatColor(1f);
            gc.a = glow;
            _glow.color = gc;
        }

        void StepTimer(float dt)
        {
            // Frozen at whatever it showed while the tile breaks: it ran out, or a key
            // broke it, and either way the bar should say where it stopped.
            if (_breakAge >= 0f) return;
            _timerShown = _timer > _timerShown
                ? Mathf.MoveTowards(_timerShown, _timer, dt * 5f)
                : _timer;
            _timerFill.anchorMax = new Vector2(_timerShown, 1f);
            // A sliver narrower than its rounded ends would draw as a blob; hide it.
            _timerFillImg.enabled = _timerShown * (_tile.rect.width - timerInset * 2f) > 6f;

            var c = HeatColor(_heat);
            if (_timerShown < timerWarnBelow)
                c = Color.Lerp(c, brokenColor, 0.5f + 0.5f * Mathf.Sin(_time * 18f));
            _timerFillImg.color = c;
        }

        void SetBurst(Image img, Color c, bool on, float scale, float a)
        {
            c.a = on ? a : 0f;
            img.color = c;
            img.rectTransform.localScale = new Vector3(scale, scale, 1f);
        }

        void Recolour(float heat, float broken = 0f)
        {
            var face = Color.Lerp(HeatColor(heat), brokenColor, broken);
            _face.color = face;
            _lip.color = new Color(face.r * 0.80f, face.g * 0.78f, face.b * 0.80f, 1f);
            // Dark text on yellow and green, white on magenta, purple and red.
            float light = Step(heat) >= lightTextFrom ? 1f : broken;
            _value.color = Color.Lerp(darkTextColor, Color.white, light);
            _caption.color = Color.Lerp(captionColor, Color.white, light);
        }

        int Step(float heat)
        {
            int n = heatColors != null ? heatColors.Length : 0;
            if (n == 0) return 0;
            // The maximum is the last colour alone; everything below shares the rest.
            if (heat >= 0.999f) return n - 1;
            return Mathf.Clamp(Mathf.FloorToInt(heat * (n - 1)), 0, n - 2);
        }

        Color HeatColor(float heat)
        {
            if (heatColors == null || heatColors.Length == 0) return Color.white;
            return heatColors[Step(heat)];
        }

        void Spawn(Vector2 at, string text, Color color, float size, float rise, float life)
        {
            var p = _pops[_next];
            _next = (_next + 1) % _pops.Length;
            p.From = at;
            p.Age = 0f;
            p.Life = Mathf.Max(0.1f, life);
            p.Rise = rise;
            p.Color = color;
            p.Peak = 1.25f;
            p.Live = true;
            p.Text.text = text;
            p.Text.fontSize = size;
            p.Rt.SetAsLastSibling();
            p.Text.gameObject.SetActive(true);
            StepPop(p, 0f);
        }

        void StepPop(Pop p, float dt)
        {
            if (!p.Live) return;
            p.Age += dt;
            float k = p.Age / p.Life;
            if (k >= 1f)
            {
                p.Live = false;
                p.Text.gameObject.SetActive(false);
                return;
            }
            // Jumps out big, settles, drifts up and fades over the back half.
            float s = k < 0.12f ? Mathf.Lerp(0.4f, p.Peak, k / 0.12f)
                                : Mathf.Lerp(p.Peak, 1f, Mathf.Clamp01((k - 0.12f) / 0.18f));
            p.Rt.anchoredPosition = p.From + new Vector2(0f, p.Rise * Ease(k));
            p.Rt.localScale = new Vector3(s, s, 1f);
            var c = p.Color;
            c.a = 1f - Mathf.SmoothStep(0f, 1f, (k - 0.55f) / 0.45f);
            p.Text.color = c;
        }

        Vector2 ToLocal(Vector3 world)
        {
            Vector3 l = _layer.InverseTransformPoint(world);
            // Pops are anchored at the layer's bottom-left corner.
            return new Vector2(l.x - _layer.rect.xMin, l.y - _layer.rect.yMin);
        }

        Vector2 TileCentreLocal()
        {
            return new Vector2(tileCentre.x, _layer.rect.height + tileCentre.y);
        }

        static float Ease(float t)
        {
            t = Mathf.Clamp01(t);
            return 1f - (1f - t) * (1f - t) * (1f - t);
        }

        static float Overshoot(float t)
        {
            t = Mathf.Clamp01(t);
            const float c = 1.9f;
            float u = t - 1f;
            return 1f + (c + 1f) * u * u * u + c * u * u;
        }

        static Sprite _haloSprite;

        /// <summary>A plain, even ring -- UiFactory's arcs taper at their ends.</summary>
        static Sprite Halo()
        {
            if (_haloSprite != null) return _haloSprite;
            const int size = 128;
            const float radius = size * 0.42f, thick = 5f;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                name = "PawType_Halo"
            };
            var px = new Color32[size * size];
            float c = size * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = x + 0.5f - c, dy = y + 0.5f - c;
                    float d = Mathf.Abs(Mathf.Sqrt(dx * dx + dy * dy) - radius);
                    float a = Mathf.Clamp01(thick - d) / thick;
                    a = a * a * (3f - 2f * a);
                    px[y * size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(a * 255f));
                }
            }
            tex.SetPixels32(px);
            tex.Apply(false, false);
            _haloSprite = Sprite.Create(tex, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f),
                                        100f, 0, SpriteMeshType.FullRect);
            _haloSprite.name = "PawType_Halo";
            return _haloSprite;
        }
    }
}
