using UnityEngine;
using UnityEngine.UI;

namespace PawType
{
    /// <summary>
    /// The parts of the screen a phone keeps for itself, in a canvas's own units: the notch,
    /// Dynamic Island or camera cut-out at the top, and the home bar at the bottom. Both are
    /// 0 in the editor and on phones without them.
    /// </summary>
    public static class SafeArea
    {
        /// <summary>How far below the screen's top edge the safe area starts.</summary>
        public static float Top(RectTransform canvas)
        {
            return ToCanvas(canvas, Screen.height - Screen.safeArea.yMax);
        }

        /// <summary>How far above the screen's bottom edge the safe area starts.</summary>
        public static float Bottom(RectTransform canvas)
        {
            return ToCanvas(canvas, Screen.safeArea.yMin);
        }

        /// <summary>
        /// Moves a row of top-anchored things down together, just enough that the highest
        /// of them sits margin below the notch. Nothing moves on a phone without one, or
        /// when they already clear it.
        /// </summary>
        public static void Clear(RectTransform canvas, float margin, params RectTransform[] row)
        {
            float top = Top(canvas);
            if (top <= 0f) return;
            float highest = float.MaxValue;   // the least distance from the canvas's top edge
            foreach (var rt in row)
            {
                if (rt == null || rt.anchorMin.y < 0.999f || rt.anchorMax.y < 0.999f) continue;
                highest = Mathf.Min(highest, -(rt.anchoredPosition.y + (1f - rt.pivot.y) * rt.sizeDelta.y));
            }
            if (highest == float.MaxValue) return;
            float drop = top + margin - highest;
            if (drop <= 0f) return;
            foreach (var rt in row)
                if (rt != null && rt.anchorMin.y >= 0.999f && rt.anchorMax.y >= 0.999f)
                    rt.anchoredPosition -= new Vector2(0f, drop);
        }

        /// <summary>
        /// Pixels to canvas units. The scale comes from the canvas's scaler and the screen,
        /// not the canvas's rect, which may not have settled yet in a scene's first frame.
        /// </summary>
        static float ToCanvas(RectTransform canvas, float pixels)
        {
            if (canvas == null || Screen.width <= 0 || Screen.height <= 0 || pixels <= 0f) return 0f;
            float scale = 0f;
            var scaler = canvas.GetComponent<CanvasScaler>();
            if (scaler != null && scaler.uiScaleMode == CanvasScaler.ScaleMode.ScaleWithScreenSize
                && scaler.screenMatchMode == CanvasScaler.ScreenMatchMode.MatchWidthOrHeight
                && scaler.referenceResolution.x > 0f && scaler.referenceResolution.y > 0f)
            {
                float w = Mathf.Log(Screen.width / scaler.referenceResolution.x, 2f);
                float h = Mathf.Log(Screen.height / scaler.referenceResolution.y, 2f);
                scale = Mathf.Pow(2f, Mathf.Lerp(w, h, scaler.matchWidthOrHeight));
            }
            else
            {
                var c = canvas.GetComponent<Canvas>();
                if (c != null) scale = c.scaleFactor;
            }
            return scale > 0f ? pixels / scale : 0f;
        }
    }
}
