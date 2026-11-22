using UnityEngine;
using UnityEngine.UI;

namespace PawType
{
    /// <summary>
    /// Puts an image on the shine-and-glitter material (PawType/UIShine) and drives it: a
    /// shine that sweeps across once when <see cref="Play"/> is called, and glitter that
    /// twinkles on it all the time, as much as <see cref="Glitter"/> says.
    ///
    /// The image's own vertices carry the controls (its second uv channel: where each
    /// vertex sits in the rect, the sweep, the glitter), so every image shares one material
    /// and they still batch. The material lives in Resources so the shader ships.
    /// </summary>
    [RequireComponent(typeof(Graphic))]
    public class UiShine : BaseMeshEffect
    {
        const string MaterialPath = "Materials/UIShine";
        static Material _shared;

        float _sweep = -1f;       // below 0: no shine
        float _sweepTime = 0.45f;
        float _delay;
        float _glitter;

        /// <summary>How much glitter twinkles on the image, 0 to 1.</summary>
        public float Glitter
        {
            get { return _glitter; }
            set
            {
                if (Mathf.Approximately(_glitter, value)) return;
                _glitter = value;
                if (graphic != null) graphic.SetVerticesDirty();
            }
        }

        /// <summary>The shared shine material, from Resources. Null if it is missing.</summary>
        public static Material Shared
        {
            get
            {
                if (_shared == null) _shared = Resources.Load<Material>(MaterialPath);
                return _shared;
            }
        }

        /// <summary>
        /// A copy of the shared material with its glitter in another colour, for a set of
        /// images that should sparkle in their own colour (one copy serves them all).
        /// </summary>
        public static Material WithGlitter(Color glitter)
        {
            if (Shared == null) return null;
            var m = new Material(Shared) { name = "UIShine (glitter)" };
            m.SetColor("_GlitterColor", glitter);
            return m;
        }

        /// <summary>Adds the effect to an image, on the shared material or the one given.</summary>
        public static UiShine On(Graphic g, float glitter = 0f, Material material = null)
        {
            if (g == null) return null;
            var s = g.GetComponent<UiShine>();
            if (s == null) s = g.gameObject.AddComponent<UiShine>();
            var m = material != null ? material : Shared;
            if (m != null) g.material = m;
            s._glitter = glitter;
            g.SetVerticesDirty();
            return s;
        }

        /// <summary>Sweeps the shine across once, over <paramref name="seconds"/>, after <paramref name="delay"/>.</summary>
        public void Play(float seconds = 0.45f, float delay = 0f)
        {
            _sweepTime = Mathf.Max(0.05f, seconds);
            _delay = Mathf.Max(0f, delay);
            _sweep = 0f;
            if (graphic != null) graphic.SetVerticesDirty();
        }

        protected override void OnEnable()
        {
            base.OnEnable();
            // The canvas must hand the second uv channel to the shader.
            var canvas = graphic != null ? graphic.canvas : null;
            if (canvas != null) canvas.additionalShaderChannels |= AdditionalCanvasShaderChannels.TexCoord1;
        }

        void Update()
        {
            if (_sweep < 0f) return;
            // At most a twentieth of a second a frame, so a hitch doesn't skip the shine.
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            if (_delay > 0f) { _delay -= dt; return; }
            _sweep += dt / _sweepTime;
            if (_sweep >= 1f) _sweep = -1f;
            if (graphic != null) graphic.SetVerticesDirty();
        }

        public override void ModifyMesh(VertexHelper vh)
        {
            if (!IsActive()) return;
            var r = ((RectTransform)transform).rect;
            float w = Mathf.Max(1f, r.width), h = Mathf.Max(1f, r.height);
            float sweep = _sweep < 0f || _delay > 0f ? -1f : _sweep;
            var v = new UIVertex();
            for (int i = 0; i < vh.currentVertCount; i++)
            {
                vh.PopulateUIVertex(ref v, i);
                v.uv1 = new Vector4((v.position.x - r.xMin) / w, (v.position.y - r.yMin) / h, sweep, _glitter);
                vh.SetUIVertex(v, i);
            }
        }
    }
}
