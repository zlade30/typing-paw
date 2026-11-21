using UnityEngine;

namespace PawType
{
    /// <summary>
    /// Stretches a bottom-anchored panel up to a line on a background picture, so the
    /// panel meets the same spot in the art on every screen shape. The background fills
    /// the screen by cropping, and how much it crops depends on the screen's shape, so a
    /// panel sized as a share of the screen would stop short of the spot on one phone
    /// and cover it on another.
    ///
    /// Runs in the Editor too, so the panel shows its real height while laying things
    /// out around it.
    /// </summary>
    [ExecuteAlways]
    [RequireComponent(typeof(RectTransform))]
    public class PanelTopToArt : MonoBehaviour
    {
        [Tooltip("The background picture whose line the panel's top meets.")]
        [SerializeField] RectTransform art;
        [Tooltip("Where the panel's top goes, as a share of the picture's height from its " +
                 "top: 0 is the top edge of the art, 1 the bottom.")]
        [SerializeField, Range(0f, 1f)] float artLine = 0.36f;
        [Tooltip("Gap between the screen's bottom edge and the panel.")]
        [SerializeField] float bottomMargin = 44f;

        readonly Vector3[] _corners = new Vector3[4];

        void LateUpdate()
        {
            Fit();
        }

        void Fit()
        {
            if (art == null) return;
            var rt = (RectTransform)transform;
            var parent = rt.parent as RectTransform;
            if (parent == null) return;

            // Corners: 0 bottom-left, 1 top-left, 2 top-right, 3 bottom-right.
            art.GetWorldCorners(_corners);
            Vector3 line = Vector3.Lerp(_corners[1], _corners[0], artLine);
            float top = parent.InverseTransformPoint(line).y;
            float bottom = parent.rect.yMin + bottomMargin;
            float height = Mathf.Max(0f, top - bottom);

            // Hung from the bottom edge, stretched across, as tall as the line allows.
            var min = new Vector2(rt.anchorMin.x, 0f);
            var max = new Vector2(rt.anchorMax.x, 0f);
            if (rt.anchorMin != min) rt.anchorMin = min;
            if (rt.anchorMax != max) rt.anchorMax = max;
            if (rt.pivot.y != 0f) rt.pivot = new Vector2(rt.pivot.x, 0f);

            var pos = new Vector2(rt.anchoredPosition.x, bottomMargin);
            var size = new Vector2(rt.sizeDelta.x, height);
            // Only touched when it moves, so the scene is not marked changed every frame.
            if ((rt.anchoredPosition - pos).sqrMagnitude > 0.0001f) rt.anchoredPosition = pos;
            if ((rt.sizeDelta - size).sqrMagnitude > 0.0001f) rt.sizeDelta = size;
        }
    }
}
