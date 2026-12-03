using System;
using System.Collections.Generic;
using UnityEngine;

namespace PawType
{
    /// <summary>
    /// The glow round the mascot that grows with the combo: nothing at the start of a
    /// streak, a thin rim after a few words, and a full blaze by the time the multiplier
    /// tops out. Each animal has its own: two colours, a way of moving and a little shape
    /// that rises from it, all set on its entry in the animal catalog. A broken combo puts
    /// it out.
    ///
    /// The glow hugs the animal's outline. That outline is read once per face from the
    /// sprite's own picture, shrunk and blurred into a small mask, and the AnimalAura
    /// shader draws everything from that mask on one quad behind the mascot. The shapes
    /// are a small pool of sprites, most behind the mascot and a few in front at its edges.
    ///
    /// Display only: TypingGame owns the combo and calls <see cref="SetCombo"/> and
    /// <see cref="Flare"/>. Added to the mascot at run time by <see cref="On"/>, so
    /// there is nothing to wire in the scene.
    /// </summary>
    public class AnimalAura : MonoBehaviour
    {
        [Header("Combo")]
        [Tooltip("The combo at which the first hint of the aura shows.")]
        [SerializeField] int showFrom = 3;
        [Tooltip("How strong that first hint is, as a share of the full aura ...")]
        [SerializeField, Range(0f, 0.6f)] float firstHint = 0.28f;
        [Tooltip("... and how it grows from there to full: below 1 it comes on early " +
                 "and levels off, at 1 it grows evenly.")]
        [SerializeField, Range(0.3f, 1f)] float growth = 0.6f;
        [Tooltip("How fast it swells to a new strength, and how fast it dies when the " +
                 "combo breaks, in strength per second.")]
        [SerializeField] float riseRate = 1.2f;
        [SerializeField] float fallRate = 3.5f;

        [Header("Glow")]
        [SerializeField, Range(0f, 1f)] float opacity = 0.9f;
        [Tooltip("How much the glow adds light to the room behind it rather than " +
                 "painting over it.")]
        [SerializeField, Range(0f, 1f)] float additive = 0.25f;
        [Tooltip("How long the flash on a step up of the multiplier lasts, in seconds.")]
        [SerializeField] float flareTime = 0.6f;

        [Header("Shapes")]
        [Tooltip("The most shapes in the air at once.")]
        [SerializeField] int maxMotes = 20;
        [Tooltip("Shapes a second at full strength. None rise below the strength after it.")]
        [SerializeField] float moteRate = 9f;
        [SerializeField, Range(0f, 1f)] float motesFrom = 0.2f;
        [Tooltip("A shape's size, as a share of the animal's height.")]
        [SerializeField] float moteSize = 0.1f;
        [Tooltip("How many burst out on a step up of the multiplier.")]
        [SerializeField] int flareMotes = 8;

        const string ShaderName = "PawType/AnimalAura";

        static readonly int MaskId = Shader.PropertyToID("_Mask");
        static readonly int NoiseId = Shader.PropertyToID("_Noise");
        static readonly int InnerId = Shader.PropertyToID("_Inner");
        static readonly int OuterId = Shader.PropertyToID("_Outer");
        static readonly int StrengthId = Shader.PropertyToID("_Strength");
        static readonly int FlareId = Shader.PropertyToID("_Flare");
        static readonly int AlphaId = Shader.PropertyToID("_Alpha");
        static readonly int AddId = Shader.PropertyToID("_Add");
        static readonly int ClockId = Shader.PropertyToID("_T");
        static readonly int AspectId = Shader.PropertyToID("_Aspect");
        static readonly int CentreId = Shader.PropertyToID("_Centre");
        static readonly int SpeedId = Shader.PropertyToID("_Speed");
        static readonly int NoiseScaleId = Shader.PropertyToID("_NoiseScale");
        static readonly int RiseId = Shader.PropertyToID("_Rise");
        static readonly int WobbleId = Shader.PropertyToID("_Wobble");
        static readonly int CloudId = Shader.PropertyToID("_Cloud");
        static readonly int RingsId = Shader.PropertyToID("_Rings");
        static readonly int RaysId = Shader.PropertyToID("_Rays");
        static readonly int RayCountId = Shader.PropertyToID("_RayCount");
        static readonly int TwinkleId = Shader.PropertyToID("_Twinkle");
        static readonly int RainbowId = Shader.PropertyToID("_Rainbow");

        /// <summary>One face's outline, blurred, and where it sits round the sprite.</summary>
        class Mask
        {
            public Texture2D Tex;
            /// <summary>The quad's rectangle in the mascot's own space, for an unflipped sprite.</summary>
            public Rect Region;
            /// <summary>The animal's middle, as a uv on the quad.</summary>
            public Vector2 Centre;
        }

        struct Mote
        {
            public bool Live;
            public Vector2 Pos, Vel;
            public float Age, Life, Size, Rot, Spin, SwayAmp, SwayFreq, SwayPhase;
            public Color Color;
        }

        SpriteRenderer _mascot;
        Transform _root;
        SpriteRenderer _glow;
        Material _mat;
        readonly Dictionary<Sprite, Mask> _masks = new Dictionary<Sprite, Mask>();
        Sprite _sprite;
        Mask _mask;

        Color _inner = new Color(1f, 0.95f, 0.55f, 1f), _outer = new Color(0.40f, 0.85f, 0.40f, 1f);
        AuraMotion _motion;
        AuraShape _shape;
        bool _spins;

        SpriteRenderer[] _moteRenderers;
        Mote[] _motes;
        float _spawnDue;

        float _target, _shown, _flare, _clock;

        /// <summary>
        /// The aura on this mascot, made if it has none yet and dressed for the chosen
        /// animal. Null if the mascot has no sprite to glow round.
        /// </summary>
        public static AnimalAura On(Component mascot)
        {
            if (mascot == null) return null;
            var sr = mascot.GetComponent<SpriteRenderer>();
            if (sr == null) return null;
            var aura = sr.GetComponent<AnimalAura>();
            if (aura == null) aura = sr.gameObject.AddComponent<AnimalAura>();
            aura.Init(sr);
            aura.SetLook(AnimalChoice.Current);
            return aura;
        }

        void Init(SpriteRenderer mascot)
        {
            if (_root != null) return;
            _mascot = mascot;

            var shader = Shader.Find(ShaderName);
            if (shader == null)
            {
                // Without its shader there is no aura; the game plays on without one.
                Debug.LogWarning("[PawType] " + ShaderName + " is missing: no aura.");
                enabled = false;
                return;
            }

            var rootGo = new GameObject("Aura");
            _root = rootGo.transform;
            _root.SetParent(mascot.transform, false);

            var glowGo = new GameObject("Glow");
            glowGo.transform.SetParent(_root, false);
            _glow = glowGo.AddComponent<SpriteRenderer>();
            _glow.sprite = AuraShapes.Quad();
            _mat = new Material(shader) { name = "AnimalAura (mascot)" };
            _mat.SetTexture(NoiseId, UiFactory.Noise());
            _glow.sharedMaterial = _mat;
            _glow.sortingLayerID = mascot.sortingLayerID;
            _glow.sortingOrder = mascot.sortingOrder - 2;
            _glow.enabled = false;

            _motes = new Mote[Mathf.Max(0, maxMotes)];
            _moteRenderers = new SpriteRenderer[_motes.Length];
            for (int i = 0; i < _motes.Length; i++)
            {
                var go = new GameObject("Mote" + i);
                go.transform.SetParent(_root, false);
                var r = go.AddComponent<SpriteRenderer>();
                r.sharedMaterial = mascot.sharedMaterial;
                r.sortingLayerID = mascot.sortingLayerID;
                // Most rise behind the animal; every third in front of it, at its edges.
                r.sortingOrder = mascot.sortingOrder + (i % 3 == 0 ? 1 : -1);
                r.enabled = false;
                _moteRenderers[i] = r;
            }
        }

        /// <summary>Dresses the aura for an animal: its colours, its motion and its shape.</summary>
        public void SetLook(AnimalCatalog.Animal animal)
        {
            if (_mat == null) return;
            if (animal != null)
            {
                _inner = animal.auraInner;
                _outer = animal.auraOuter;
                _motion = animal.auraMotion;
                _shape = animal.auraShape;
            }
            _mat.SetColor(InnerId, _inner);
            _mat.SetColor(OuterId, _outer);
            _mat.SetFloat(AlphaId, opacity);
            _mat.SetFloat(AddId, additive);

            // What each motion is, in the shader's terms.
            float speed = 0.5f, scale = 1.2f, rise = 0.2f, wobble = 0.05f;
            float cloud = 0f, rings = 0f, rays = 0f, rayCount = 12f, twinkle = 0f, rainbow = 0f;
            switch (_motion)
            {
                case AuraMotion.Flame:
                    speed = 0.62f; scale = 1.5f; rise = 0.26f; wobble = 0.07f;
                    break;
                case AuraMotion.Mist:
                    speed = 0.16f; scale = 0.9f; rise = 0.20f; wobble = 0.10f; cloud = 0.55f;
                    break;
                case AuraMotion.Glitter:
                    speed = 0.26f; scale = 1.3f; rise = 0.12f; wobble = 0.04f; twinkle = 1f;
                    break;
                case AuraMotion.Rings:
                    speed = 0.22f; scale = 1.1f; rise = 0.12f; wobble = 0.03f; rings = 1f;
                    break;
                case AuraMotion.Rays:
                    speed = 0.30f; scale = 1.2f; rise = 0.17f; wobble = 0.04f; rays = 1f; rayCount = 14f;
                    twinkle = 0.35f;
                    break;
                case AuraMotion.Rainbow:
                    speed = 0.50f; scale = 1.4f; rise = 0.22f; wobble = 0.06f; rainbow = 1f; twinkle = 0.5f;
                    break;
            }
            _mat.SetFloat(SpeedId, speed);
            _mat.SetFloat(NoiseScaleId, scale);
            _mat.SetFloat(RiseId, rise);
            _mat.SetFloat(WobbleId, wobble);
            _mat.SetFloat(CloudId, cloud);
            _mat.SetFloat(RingsId, rings);
            _mat.SetFloat(RaysId, rays);
            _mat.SetFloat(RayCountId, rayCount);
            _mat.SetFloat(TwinkleId, twinkle);
            _mat.SetFloat(RainbowId, rainbow);

            var sprite = AuraShapes.Get(_shape);
            _spins = AuraShapes.Spins(_shape);
            if (_moteRenderers != null)
                for (int i = 0; i < _moteRenderers.Length; i++) _moteRenderers[i].sprite = sprite;
        }

        /// <summary>
        /// The combo as it stands, and the combo at which the multiplier tops out (where
        /// the aura is at its fullest). Cheap to call every frame.
        /// </summary>
        public void SetCombo(int combo, int fullAt)
        {
            int from = Mathf.Max(1, showFrom);
            if (combo < from) { _target = 0f; return; }
            float span = Mathf.Max(1, fullAt - from);
            // The first word that counts already shows a rim, not nothing.
            float t = Mathf.Clamp01((combo - from) / span);
            _target = Mathf.Lerp(firstHint, 1f, Mathf.Pow(t, growth));
        }

        /// <summary>The multiplier stepped up: the aura flashes and throws out a burst of shapes.</summary>
        public void Flare()
        {
            if (_mat == null) return;
            _flare = 1f;
            for (int i = 0; i < flareMotes; i++) Spawn(true);
        }

        /// <summary>Out at once, with nothing left in the air. For a new run.</summary>
        public void Clear()
        {
            _target = _shown = _flare = 0f;
            if (_glow != null) _glow.enabled = false;
            if (_motes == null) return;
            for (int i = 0; i < _motes.Length; i++)
            {
                _motes[i].Live = false;
                _moteRenderers[i].enabled = false;
            }
        }

        void LateUpdate()
        {
            if (_mat == null || _mascot == null) return;
            float dt = Time.unscaledDeltaTime;
            _clock += dt;

            _shown = Mathf.MoveTowards(_shown, _target, (_target > _shown ? riseRate : fallRate) * dt);
            _flare = Mathf.MoveTowards(_flare, 0f, dt / Mathf.Max(0.05f, flareTime));

            bool on = _shown > 0.001f && _mascot.enabled && _mascot.sprite != null;
            if (on && _mascot.sprite != _sprite) UseMask(_mascot.sprite);
            on &= _mask != null;
            if (_glow.enabled != on) _glow.enabled = on;
            if (on)
            {
                // The mascot turns round on every keypress, by flipping its renderer:
                // the glow turns with it, about the same point.
                bool flip = _mascot.flipX;
                var c = _mask.Region.center;
                _glow.flipX = flip;
                _glow.transform.localPosition = new Vector3(flip ? -c.x : c.x, c.y, 0f);
                _glow.transform.localScale = new Vector3(_mask.Region.width, _mask.Region.height, 1f);
                _mat.SetFloat(StrengthId, _shown);
                _mat.SetFloat(FlareId, _flare);
                _mat.SetFloat(ClockId, _clock);
            }

            StepMotes(dt, on);
        }

        // ------------------------------------------------------------------ the outline

        void UseMask(Sprite sprite)
        {
            _sprite = sprite;
            if (!_masks.TryGetValue(sprite, out _mask))
            {
                _mask = BuildMask(sprite);
                _masks[sprite] = _mask;
            }
            if (_mask == null) return;
            _mat.SetTexture(MaskId, _mask.Tex);
            _mat.SetFloat(AspectId, _mask.Region.width / Mathf.Max(0.0001f, _mask.Region.height));
            _mat.SetVector(CentreId, _mask.Centre);
        }

        // Room left round the sprite for the glow, as shares of its longer side: flames
        // climb, so most of it is above.
        const float PadSide = 0.30f, PadTop = 0.42f, PadBottom = 0.10f;
        // How far the outline's glow spreads, as a share of the sprite's longer side.
        const float Spread = 0.087f;
        const int MaskHeight = 112;

        /// <summary>
        /// Reads a sprite's outline into a small blurred mask. The picture itself is not
        /// readable, so it is drawn small into a render texture and read back from there.
        /// </summary>
        static Mask BuildMask(Sprite sprite)
        {
            var tex = sprite.texture;
            if (tex == null) return null;
            Rect tr;
            Vector2 trOffset;
            try { tr = sprite.textureRect; trOffset = sprite.textureRectOffset; }
            catch (Exception) { return null; }   // tightly packed in an atlas: no outline to read

            // The whole texture, shrunk so the sprite's longer side is about 160 pixels.
            float shrink = Mathf.Min(1f, 160f / Mathf.Max(1f, Mathf.Max(tr.width, tr.height)));
            int tw = Mathf.Max(1, Mathf.RoundToInt(tex.width * shrink));
            int th = Mathf.Max(1, Mathf.RoundToInt(tex.height * shrink));
            var rt = RenderTexture.GetTemporary(tw, th, 0, RenderTextureFormat.ARGB32);
            var before = RenderTexture.active;
            Graphics.Blit(tex, rt);
            RenderTexture.active = rt;
            var copy = new Texture2D(tw, th, TextureFormat.RGBA32, false);
            copy.ReadPixels(new Rect(0, 0, tw, th), 0, 0);
            RenderTexture.active = before;
            RenderTexture.ReleaseTemporary(rt);
            var px = copy.GetPixels32();
            Destroy(copy);

            // The mask covers the sprite's rectangle and the room round it, in the
            // sprite's own pixels with its bottom-left corner at zero.
            float w = sprite.rect.width, h = sprite.rect.height, side = Mathf.Max(w, h);
            float x0 = -PadSide * side, x1 = w + PadSide * side;
            float y0 = -PadBottom * side, y1 = h + PadTop * side;
            int gh = MaskHeight;
            int gw = Mathf.Max(8, Mathf.RoundToInt(gh * (x1 - x0) / (y1 - y0)));
            float cell = (y1 - y0) / gh;

            var a = new float[gw * gh];
            for (int gy = 0; gy < gh; gy++)
            {
                float sy = y0 + (gy + 0.5f) * cell - trOffset.y;
                if (sy < 0f || sy >= tr.height) continue;
                int ty = Mathf.Clamp((int)((tr.y + sy) * shrink), 0, th - 1);
                for (int gx = 0; gx < gw; gx++)
                {
                    float sx = x0 + (gx + 0.5f) * (x1 - x0) / gw - trOffset.x;
                    if (sx < 0f || sx >= tr.width) continue;
                    int tx = Mathf.Clamp((int)((tr.x + sx) * shrink), 0, tw - 1);
                    a[gy * gw + gx] = px[ty * tw + tx].a / 255f;
                }
            }

            // Three box blurs make a smooth bell: 1 well inside the animal, about a half
            // at its edge, and gone a little way out.
            int radius = Mathf.Max(1, Mathf.RoundToInt(Spread * side / cell));
            var b = new float[a.Length];
            for (int pass = 0; pass < 3; pass++)
            {
                BoxBlur(a, b, gw, gh, radius, true);
                BoxBlur(b, a, gw, gh, radius, false);
            }

            var mask = new Texture2D(gw, gh, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                name = "AuraMask " + sprite.name
            };
            var outPx = new Color32[a.Length];
            for (int i = 0; i < a.Length; i++)
            {
                byte v = (byte)Mathf.RoundToInt(Mathf.Clamp01(a[i]) * 255f);
                outPx[i] = new Color32(v, v, v, 255);
            }
            mask.SetPixels32(outPx);
            mask.Apply(false, true);

            float ppu = Mathf.Max(0.0001f, sprite.pixelsPerUnit);
            var pivot = sprite.pivot;
            return new Mask
            {
                Tex = mask,
                Region = Rect.MinMaxRect((x0 - pivot.x) / ppu, (y0 - pivot.y) / ppu,
                                         (x1 - pivot.x) / ppu, (y1 - pivot.y) / ppu),
                Centre = new Vector2((w * 0.5f - x0) / (x1 - x0), (h * 0.45f - y0) / (y1 - y0)),
            };
        }

        static void BoxBlur(float[] src, float[] dst, int w, int h, int r, bool horizontal)
        {
            int n = horizontal ? w : h, lines = horizontal ? h : w;
            int step = horizontal ? 1 : w;
            float norm = 1f / (2 * r + 1);
            for (int line = 0; line < lines; line++)
            {
                int start = horizontal ? line * w : line;
                float sum = 0f;
                for (int i = -r; i <= r; i++)
                    if (i >= 0 && i < n) sum += src[start + i * step];
                for (int i = 0; i < n; i++)
                {
                    dst[start + i * step] = sum * norm;
                    int drop = i - r, add = i + r + 1;
                    if (drop >= 0) sum -= src[start + drop * step];
                    if (add < n) sum += src[start + add * step];
                }
            }
        }

        // ------------------------------------------------------------------ the shapes

        void StepMotes(float dt, bool on)
        {
            if (_motes == null || _motes.Length == 0) return;

            if (on && _shown >= motesFrom)
            {
                float rate = moteRate * Mathf.InverseLerp(motesFrom, 1f, _shown);
                _spawnDue += rate * dt;
                while (_spawnDue >= 1f) { _spawnDue -= 1f; Spawn(false); }
            }
            else _spawnDue = 0f;

            // A combo that has just broken takes its shapes with it, quickly.
            float hurry = _target <= 0f ? 3f : 1f;
            for (int i = 0; i < _motes.Length; i++)
            {
                if (!_motes[i].Live) continue;
                var m = _motes[i];
                m.Age += dt * hurry;
                var r = _moteRenderers[i];
                if (m.Age >= m.Life)
                {
                    m.Live = false;
                    _motes[i] = m;
                    r.enabled = false;
                    continue;
                }
                m.Pos += m.Vel * dt;
                float u = m.Age / m.Life;
                float sway = Mathf.Sin(m.SwayPhase + m.Age * m.SwayFreq);
                float grow = Mathf.Clamp01(u / 0.15f);
                // Pops in a little past its size, then settles and thins as it goes.
                float size = m.Size * (grow < 1f ? grow * (1.25f - 0.25f * grow) : Mathf.Lerp(1f, 0.7f, (u - 0.15f) / 0.85f));
                float alpha = Mathf.Clamp01(u / 0.12f) * Mathf.Clamp01((1f - u) / 0.45f);
                var t = r.transform;
                t.localPosition = new Vector3(m.Pos.x + sway * m.SwayAmp, m.Pos.y, 0f);
                t.localScale = new Vector3(size, size, 1f);
                t.localRotation = Quaternion.Euler(0f, 0f, _spins ? m.Rot + m.Spin * m.Age : m.Rot + sway * 10f);
                var c = m.Color;
                c.a = alpha;
                r.color = c;
                _motes[i] = m;
            }
        }

        void Spawn(bool burst)
        {
            if (_motes == null || _mascot == null || _mascot.sprite == null) return;
            int slot = -1;
            for (int i = 0; i < _motes.Length; i++)
                if (!_motes[i].Live) { slot = i; if (!burst || UnityEngine.Random.value < 0.5f) break; }
            if (slot < 0) return;

            var b = _mascot.sprite.bounds;      // the mascot's own space
            float w = b.size.x, h = b.size.y;
            bool front = _moteRenderers[slot].sortingOrder > _mascot.sortingOrder;
            var m = new Mote { Live = true };
            if (burst)
            {
                // Out from round the animal's middle, every way but down.
                float ang = UnityEngine.Random.Range(-20f, 200f) * Mathf.Deg2Rad;
                var dir = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang));
                m.Pos = (Vector2)b.center + new Vector2(dir.x * w * 0.36f, dir.y * h * 0.34f);
                m.Vel = dir * h * UnityEngine.Random.Range(0.35f, 0.6f);
                m.Life = UnityEngine.Random.Range(0.7f, 1.0f);
            }
            else
            {
                // In front only at the edges, so a shape never crosses the animal's face.
                float x = front
                    ? (UnityEngine.Random.value < 0.5f ? -1f : 1f) * UnityEngine.Random.Range(0.40f, 0.58f)
                    : UnityEngine.Random.Range(-0.58f, 0.58f);
                m.Pos = new Vector2(b.center.x + x * w, b.min.y + UnityEngine.Random.Range(0.08f, 0.8f) * h);
                m.Vel = new Vector2(UnityEngine.Random.Range(-0.04f, 0.04f) * w,
                                    UnityEngine.Random.Range(0.20f, 0.40f) * h);
                m.Life = UnityEngine.Random.Range(1.1f, 1.8f);
            }
            m.Size = h * moteSize * UnityEngine.Random.Range(0.7f, 1.3f) * (front ? 0.8f : 1f)
                     * (0.8f + 0.3f * _shown);
            m.SwayAmp = w * UnityEngine.Random.Range(0.01f, 0.035f);
            m.SwayFreq = UnityEngine.Random.Range(2f, 4.5f);
            m.SwayPhase = UnityEngine.Random.Range(0f, 6.28f);
            if (_spins)
            {
                m.Rot = UnityEngine.Random.Range(0f, 360f);
                m.Spin = UnityEngine.Random.Range(40f, 140f) * (UnityEngine.Random.value < 0.5f ? -1f : 1f);
            }
            else m.Rot = UnityEngine.Random.Range(-14f, 14f);

            // The aura's colours, lifted towards white so a shape reads against the glow.
            var c = _motion == AuraMotion.Rainbow
                ? Color.HSVToRGB(UnityEngine.Random.value, 0.55f, 1f)
                : Color.Lerp(_inner, _outer, UnityEngine.Random.value);
            m.Color = Color.Lerp(c, Color.white, UnityEngine.Random.Range(0.25f, 0.55f));
            _motes[slot] = m;
            _moteRenderers[slot].enabled = true;
            var col = m.Color;
            col.a = 0f;
            _moteRenderers[slot].color = col;
        }

        void OnDestroy()
        {
            // Made with new, so nothing else will collect them.
            if (_mat != null) Destroy(_mat);
            foreach (var kv in _masks)
                if (kv.Value != null && kv.Value.Tex != null) Destroy(kv.Value.Tex);
            _masks.Clear();
        }
    }

    /// <summary>
    /// The little shapes an aura throws up, each drawn once in white so a tint colours
    /// it. Small and simple on purpose: on screen one is about the size of a key's letter.
    /// </summary>
    public static class AuraShapes
    {
        const int Size = 64;
        static readonly Dictionary<AuraShape, Sprite> Made = new Dictionary<AuraShape, Sprite>();
        static Sprite _quad;

        /// <summary>A plain white square one unit across, for the glow's quad.</summary>
        public static Sprite Quad()
        {
            if (_quad != null) return _quad;
            var tex = new Texture2D(4, 4, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                name = "PawType_AuraQuad"
            };
            var px = new Color32[16];
            for (int i = 0; i < px.Length; i++) px[i] = new Color32(255, 255, 255, 255);
            tex.SetPixels32(px);
            tex.Apply(false, true);
            _quad = Sprite.Create(tex, new Rect(0f, 0f, 4f, 4f), new Vector2(0.5f, 0.5f), 4f, 0, SpriteMeshType.FullRect);
            _quad.name = "PawType_AuraQuad";
            return _quad;
        }

        /// <summary>Whether a shape tumbles as it rises (a leaf) or stays upright (a heart).</summary>
        public static bool Spins(AuraShape shape)
        {
            switch (shape)
            {
                case AuraShape.Sparkle:
                case AuraShape.Bone:
                case AuraShape.Seed:
                case AuraShape.Flower:
                case AuraShape.Leaf:
                case AuraShape.Hexagon:
                case AuraShape.Star:
                case AuraShape.Sun:
                    return true;
                default:
                    return false;
            }
        }

        public static Sprite Get(AuraShape shape)
        {
            Sprite s;
            if (Made.TryGetValue(shape, out s) && s != null) return s;
            if (shape == AuraShape.Sparkle) s = UiFactory.Sparkle();
            else if (shape == AuraShape.Ember) s = UiFactory.Orb();
            else s = Draw(shape);
            Made[shape] = s;
            return s;
        }

        static Sprite Draw(AuraShape shape)
        {
            var tex = new Texture2D(Size, Size, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                name = "PawType_Aura" + shape
            };
            var px = new Color32[Size * Size];
            const int Sub = 4;      // samples a side per pixel, for smooth edges
            for (int y = 0; y < Size; y++)
            {
                for (int x = 0; x < Size; x++)
                {
                    float sum = 0f;
                    for (int sy = 0; sy < Sub; sy++)
                    {
                        for (int sx = 0; sx < Sub; sx++)
                        {
                            // -1 to 1 across the picture, up being up, with a thin clear rim.
                            float u = ((x + (sx + 0.5f) / Sub) / Size * 2f - 1f) * 1.06f;
                            float v = ((y + (sy + 0.5f) / Sub) / Size * 2f - 1f) * 1.06f;
                            sum += Alpha(shape, u, v);
                        }
                    }
                    px[y * Size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(Mathf.Clamp01(sum / (Sub * Sub)) * 255f));
                }
            }
            tex.SetPixels32(px);
            tex.Apply(false, true);
            var s = Sprite.Create(tex, new Rect(0f, 0f, Size, Size), new Vector2(0.5f, 0.5f), Size, 0, SpriteMeshType.FullRect);
            s.name = tex.name;
            return s;
        }

        static bool Disc(float x, float y, float cx, float cy, float r)
        {
            float dx = x - cx, dy = y - cy;
            return dx * dx + dy * dy < r * r;
        }

        static bool Oval(float x, float y, float cx, float cy, float rx, float ry)
        {
            float dx = (x - cx) / rx, dy = (y - cy) / ry;
            return dx * dx + dy * dy < 1f;
        }

        /// <summary>A blade: a pointed lens from (ax, ay) to (bx, by), this wide at its middle.</summary>
        static bool Blade(float x, float y, float ax, float ay, float bx, float by, float width)
        {
            float lx = bx - ax, ly = by - ay;
            float len = Mathf.Sqrt(lx * lx + ly * ly);
            lx /= len; ly /= len;
            float u = (x - ax) * lx + (y - ay) * ly;
            if (u < 0f || u > len) return false;
            float v = Mathf.Abs(-(x - ax) * ly + (y - ay) * lx);
            return v < width * Mathf.Sin(Mathf.PI * u / len);
        }

        /// <summary>A star with this many points: inside its outline or not.</summary>
        static bool StarShape(float x, float y, int points, float outer, float inner)
        {
            float r = Mathf.Sqrt(x * x + y * y);
            if (r < inner) return true;
            if (r > outer) return false;
            float seg = Mathf.PI / points;                               // half a point
            float ang = Mathf.Atan2(x, y);                               // 0 straight up
            ang = Mathf.Abs(Mathf.Repeat(ang + seg, 2f * seg) - seg);    // 0 at a tip, seg in a notch
            // The edge runs straight from the tip (outer, 0) to the notch (inner, seg).
            float tx = outer, ty = 0f;
            float nx = inner * Mathf.Cos(seg), ny = inner * Mathf.Sin(seg);
            float px = r * Mathf.Cos(ang), py = r * Mathf.Sin(ang);
            return (nx - tx) * (py - ty) - (ny - ty) * (px - tx) > 0f;
        }

        static bool Hex(float x, float y, float r)
        {
            x = Mathf.Abs(x); y = Mathf.Abs(y);
            return Mathf.Max(x * 0.866f + y * 0.5f, y) < r;
        }

        static float Alpha(AuraShape shape, float x, float y)
        {
            switch (shape)
            {
                case AuraShape.Bubble:
                {
                    float r = Mathf.Sqrt(x * x + y * y);
                    if (r > 0.92f) return 0f;
                    if (r > 0.76f) return 1f;                               // the skin
                    if (Disc(x, y, -0.32f, 0.36f, 0.17f)) return 0.95f;     // the shine
                    return 0.22f;                                           // the air inside
                }
                case AuraShape.Heart:
                {
                    float hx = x * 1.22f, hy = y * 1.22f + 0.22f;
                    float q = hx * hx + hy * hy - 1f;
                    return q * q * q - hx * hx * hy * hy * hy < 0f ? 1f : 0f;
                }
                case AuraShape.Paw:
                    return Oval(x, y, 0f, -0.34f, 0.50f, 0.42f)
                        || Disc(x, y, -0.62f, 0.10f, 0.20f) || Disc(x, y, 0.62f, 0.10f, 0.20f)
                        || Disc(x, y, -0.24f, 0.54f, 0.22f) || Disc(x, y, 0.24f, 0.54f, 0.22f) ? 1f : 0f;
                case AuraShape.Bone:
                    return (Mathf.Abs(x) < 0.56f && Mathf.Abs(y) < 0.15f)
                        || Disc(Mathf.Abs(x), Mathf.Abs(y), 0.60f, 0.20f, 0.27f) ? 1f : 0f;
                case AuraShape.Seed:
                    // A sunflower seed: two arcs meeting in a point at each end, striped.
                    if (!(Disc(x, y, 0.55f, 0f, 0.98f) && Disc(x, y, -0.55f, 0f, 0.98f))) return 0f;
                    return Mathf.Abs(x) < 0.05f ? 0.45f : 1f;
                case AuraShape.Flower:
                {
                    if (Disc(x, y, 0f, 0f, 0.20f)) return 0.4f;             // its eye
                    for (int i = 0; i < 5; i++)
                    {
                        float a = (90f + i * 72f) * Mathf.Deg2Rad;
                        if (Disc(x, y, Mathf.Cos(a) * 0.50f, Mathf.Sin(a) * 0.50f, 0.34f)) return 1f;
                    }
                    return 0f;
                }
                case AuraShape.Drop:
                    if (Disc(x, y, 0f, -0.30f, 0.52f)) return 1f;
                    return y > -0.30f && y < 0.90f && Mathf.Abs(x) < 0.50f * (0.90f - y) / 1.20f ? 1f : 0f;
                case AuraShape.Note:
                    // A quaver: its head, its stem and its flag.
                    if (Oval(x, y, -0.22f, -0.56f, 0.34f, 0.25f)) return 1f;
                    if (x > 0.02f && x < 0.14f && y > -0.56f && y < 0.82f) return 1f;
                    if (x >= 0.14f && x < 0.56f)
                    {
                        float top = 0.82f - (x - 0.14f) * 1.05f;
                        if (y < top && y > top - 0.26f) return 1f;
                    }
                    return 0f;
                case AuraShape.Cloud:
                    return Disc(x, y, -0.44f, -0.12f, 0.34f) || Disc(x, y, -0.06f, 0.14f, 0.44f)
                        || Disc(x, y, 0.44f, -0.08f, 0.36f)
                        || (Mathf.Abs(x) < 0.46f && y > -0.46f && y < 0f) ? 1f : 0f;
                case AuraShape.Clover:
                    if (Disc(x, y, 0f, 0.46f, 0.33f) || Disc(x, y, -0.40f, -0.02f, 0.33f)
                        || Disc(x, y, 0.40f, -0.02f, 0.33f) || Disc(x, y, 0f, 0.10f, 0.20f)) return 1f;
                    return Mathf.Abs(x - (y + 0.3f) * 0.18f) < 0.06f && y > -0.88f && y < 0f ? 1f : 0f;
                case AuraShape.Acorn:
                    // The nut below, its cap above with a clear line between, and a stalk.
                    if (y < 0.10f && Oval(x, y, 0f, 0.02f, 0.46f, 0.84f)) return 1f;
                    if (y > 0.17f && Oval(x, y, 0f, 0.17f, 0.60f, 0.46f)) return 1f;
                    return Mathf.Abs(x) < 0.07f && y >= 0.55f && y < 0.90f ? 1f : 0f;
                case AuraShape.Bamboo:
                    return Blade(x, y, 0f, -0.86f, 0f, 0.90f, 0.19f)
                        || Blade(x, y, 0f, -0.86f, -0.78f, 0.42f, 0.17f)
                        || Blade(x, y, 0f, -0.86f, 0.78f, 0.42f, 0.17f) ? 1f : 0f;
                case AuraShape.Diamond:
                    if (Mathf.Abs(x) / 0.62f + Mathf.Abs(y) / 0.90f >= 1f) return 0f;
                    // One facet catches the light.
                    return x < 0f && y > 0f ? 1f : 0.72f;
                case AuraShape.Moon:
                    return Disc(x, y, -0.06f, 0f, 0.84f) && !Disc(x, y, 0.36f, 0.16f, 0.70f) ? 1f : 0f;
                case AuraShape.Leaf:
                {
                    // Along the diagonal, with its midrib cut into it.
                    float u = (x + y) * 0.7071f, v = (y - x) * 0.7071f;
                    if (u < -0.92f || u > 0.92f) return 0f;
                    float half = 0.44f * Mathf.Sin(Mathf.PI * (u + 0.92f) / 1.84f);
                    if (Mathf.Abs(v) >= half) return 0f;
                    return Mathf.Abs(v) < 0.035f && u < 0.7f ? 0.4f : 1f;
                }
                case AuraShape.Hexagon:
                    // A plate of a turtle's shell: a rim round a smaller plate.
                    if (!Hex(x, y, 0.84f)) return 0f;
                    if (!Hex(x, y, 0.62f)) return 1f;
                    return Hex(x, y, 0.42f) ? 1f : 0.25f;
                case AuraShape.Star:
                    return StarShape(x, y, 5, 0.94f, 0.42f) ? 1f : 0f;
                case AuraShape.Sun:
                {
                    if (Disc(x, y, 0f, 0f, 0.44f)) return 1f;
                    float r = Mathf.Sqrt(x * x + y * y);
                    if (r < 0.58f || r > 0.94f) return 0f;
                    float seg = Mathf.PI / 4f;
                    float ang = Mathf.Abs(Mathf.Repeat(Mathf.Atan2(x, y) + seg * 0.5f, seg) - seg * 0.5f);
                    // Each ray tapers to its tip.
                    return ang * r < 0.11f * (0.98f - r) / 0.36f + 0.02f ? 1f : 0f;
                }
            }
            return 0f;
        }
    }
}
