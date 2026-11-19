using UnityEngine;
using TMPro;

namespace PawType
{
    /// <summary>
    /// Bends a TextMeshPro label along an arc, each letter lowered and turned to follow
    /// it, so a title can sit on an arched ribbon. The arc's centre is straight below the
    /// label's middle, <see cref="radius"/> away.
    ///
    /// Re-applied every frame it is shown: TMP rebuilds its mesh whenever anything about
    /// the label changes -- the text, the canvas, being switched on -- and any rebuild
    /// would otherwise straighten it out again. It is one short label on a modal, so the
    /// cost is nothing.
    /// </summary>
    [RequireComponent(typeof(TMP_Text))]
    public class CurvedText : MonoBehaviour
    {
        [Tooltip("Radius of the arc, in the label's own units. Bigger is flatter.")]
        public float radius = 1400f;

        TMP_Text _text;

        void Awake()
        {
            _text = GetComponent<TMP_Text>();
        }

        void LateUpdate()
        {
            if (_text == null || radius <= 1f) return;
            _text.ForceMeshUpdate();
            var info = _text.textInfo;
            for (int i = 0; i < info.characterCount; i++)
            {
                var ch = info.characterInfo[i];
                if (!ch.isVisible) continue;
                int mi = ch.materialReferenceIndex, vi = ch.vertexIndex;
                var verts = info.meshInfo[mi].vertices;

                // Where along the arc this letter sits, from its middle.
                Vector3 mid = (verts[vi] + verts[vi + 2]) * 0.5f;
                float ang = mid.x / radius;
                float drop = radius - Mathf.Cos(ang) * radius;
                var turn = Quaternion.Euler(0f, 0f, -ang * Mathf.Rad2Deg);
                var to = new Vector3(Mathf.Sin(ang) * radius, mid.y - drop, 0f);
                for (int k = 0; k < 4; k++)
                    verts[vi + k] = turn * (verts[vi + k] - mid) + to;
            }
            for (int m = 0; m < info.meshInfo.Length; m++)
            {
                var mesh = info.meshInfo[m].mesh;
                if (mesh == null) continue;
                mesh.vertices = info.meshInfo[m].vertices;
                _text.UpdateGeometry(mesh, m);
            }
        }
    }
}
