using UnityEngine;

namespace PawType
{
    /// <summary>
    /// A sticker-style outline round the mascot, so it stands out from the scenery behind
    /// it: a white stroke with a thin dark rim outside it. Drawn as one quad just behind
    /// the mascot's sprite, a little bigger than it, whose shader traces the sprite's edge
    /// (PawType/SpriteOutline), so it follows any animal and its sad face, and flips with it.
    /// </summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public class MascotStroke : MonoBehaviour
    {
        [Tooltip("The stroke's colour and its width, in the sprite's own pixels.")]
        [SerializeField] Color strokeColor = Color.white;
        [SerializeField, Range(0f, 60f)] float strokeWidth = 16f;
        [Tooltip("A thin rim just outside the stroke, so it shows on light scenery too: its " +
                 "colour (clear for none) and width, in the sprite's pixels.")]
        [SerializeField] Color edgeColor = new Color(0.36f, 0.22f, 0.12f, 0.85f);
        [SerializeField, Range(0f, 30f)] float edgeWidth = 5f;
        [Tooltip("PawType/SpriteOutline. Referenced here so it is built into the game.")]
        [SerializeField] Shader outlineShader;

        const string ShaderName = "PawType/SpriteOutline";

        SpriteRenderer _sr;
        MeshRenderer _outline;
        MeshFilter _filter;
        Material _mat;
        Mesh _mesh;
        Sprite _for;
        float _builtStroke = -1f, _builtEdge = -1f;

        void Start()
        {
            _sr = GetComponent<SpriteRenderer>();
            var shader = outlineShader != null ? outlineShader : Shader.Find(ShaderName);
            if (shader == null)
            {
                Debug.LogWarning("MascotStroke: shader " + ShaderName + " not found; no outline.");
                enabled = false;
                return;
            }
            _mat = new Material(shader);
            var go = new GameObject("Outline");
            go.transform.SetParent(transform, false);
            _filter = go.AddComponent<MeshFilter>();
            _outline = go.AddComponent<MeshRenderer>();
            _outline.sharedMaterial = _mat;
            _outline.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            _outline.receiveShadows = false;
            _mesh = new Mesh { name = "MascotOutline" };
            _filter.sharedMesh = _mesh;
            LateUpdate();
        }

        void LateUpdate()
        {
            if (_outline == null || _sr == null) return;
            var sprite = _sr.sprite;
            bool show = sprite != null && _sr.enabled && (strokeWidth > 0f || edgeWidth > 0f);
            _outline.enabled = show;
            if (!show) return;

            if (sprite != _for || strokeWidth != _builtStroke || edgeWidth != _builtEdge) Rebuild(sprite);

            // Just behind the mascot, flipped with it (a flip mirrors about its pivot).
            _outline.sortingLayerID = _sr.sortingLayerID;
            _outline.sortingOrder = _sr.sortingOrder - 1;
            _outline.transform.localScale = new Vector3(_sr.flipX ? -1f : 1f, _sr.flipY ? -1f : 1f, 1f);
            _mat.SetColor("_StrokeColor", strokeColor);
            _mat.SetColor("_EdgeColor", edgeColor);
            _mat.SetFloat("_Alpha", _sr.color.a);
        }

        /// <summary>The quad round this sprite, padded for the outline, and its uvs.</summary>
        void Rebuild(Sprite sprite)
        {
            _for = sprite;
            _builtStroke = strokeWidth;
            _builtEdge = edgeWidth;
            var tex = sprite.texture;
            float ppu = sprite.pixelsPerUnit;
            Rect r = sprite.textureRect;
            float pad = strokeWidth + edgeWidth + 2f;   // in pixels

            // The sprite's rect in its local space, from its pivot.
            var min = -sprite.pivot / ppu;
            var size = sprite.rect.size / ppu;
            float p = pad / ppu;
            var lo = min - new Vector2(p, p);
            var hi = min + size + new Vector2(p, p);

            var uvMin = new Vector2((r.xMin - pad) / tex.width, (r.yMin - pad) / tex.height);
            var uvMax = new Vector2((r.xMax + pad) / tex.width, (r.yMax + pad) / tex.height);

            _mesh.Clear();
            _mesh.vertices = new[]
            {
                new Vector3(lo.x, lo.y, 0f), new Vector3(lo.x, hi.y, 0f),
                new Vector3(hi.x, hi.y, 0f), new Vector3(hi.x, lo.y, 0f)
            };
            _mesh.uv = new[]
            {
                new Vector2(uvMin.x, uvMin.y), new Vector2(uvMin.x, uvMax.y),
                new Vector2(uvMax.x, uvMax.y), new Vector2(uvMax.x, uvMin.y)
            };
            _mesh.triangles = new[] { 0, 1, 2, 0, 2, 3 };
            _mesh.RecalculateBounds();

            _mat.mainTexture = tex;
            _mat.SetVector("_UVRect", new Vector4(r.xMin / tex.width, r.yMin / tex.height,
                                                  r.xMax / tex.width, r.yMax / tex.height));
            _mat.SetVector("_Stroke", new Vector4(strokeWidth / tex.width, strokeWidth / tex.height, 0f, 0f));
            _mat.SetVector("_Edge", new Vector4(edgeWidth / tex.width, edgeWidth / tex.height, 0f, 0f));
        }

        void OnDestroy()
        {
            if (_mat != null) Destroy(_mat);
            if (_mesh != null) Destroy(_mesh);
        }
    }
}
