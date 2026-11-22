using UnityEngine;

namespace PawType
{
    /// <summary>
    /// Keeps the mascot standing on the keyboard: the bottom of its sprite on the
    /// keyboard's top edge, whatever the screen's shape. The keyboard is a fixed height
    /// at the bottom of the screen, so on a taller or shorter phone its top moves, and a
    /// mascot placed at a fixed point would float above it or sink into it.
    ///
    /// Measured from the sprite itself every frame, so a different animal, or the sad
    /// face swapping in, still lands its feet in the same place. Only the height is
    /// managed: the mascot stays wherever it is put across the screen.
    /// </summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public class MascotAnchor : MonoBehaviour
    {
        [Tooltip("The on-screen keyboard's panel. Its top edge is what the mascot stands on.")]
        [SerializeField] RectTransform keyboardPanel;
        [Tooltip("World units between the keyboard's top and the sprite's bottom. Negative " +
                 "tucks the mascot's feet down behind the keyboard's edge.")]
        [SerializeField] float gap = 0f;

        SpriteRenderer _sr;
        OnScreenKeyboard _keyboard;

        void Awake()
        {
            _sr = GetComponent<SpriteRenderer>();
            if (keyboardPanel != null) _keyboard = keyboardPanel.GetComponent<OnScreenKeyboard>();
        }

        void LateUpdate()
        {
            if (keyboardPanel == null || _sr == null || _sr.sprite == null) return;
            // A themed keyboard's frame has a see-through strip along its top for its
            // decorations; stand on the solid part below it, not on thin air.
            float drop = _keyboard != null ? _keyboard.SurfaceDrop : 0f;
            float top = keyboardPanel.TransformPoint(new Vector3(0f, keyboardPanel.rect.yMax - drop, 0f)).y;
            // How far the sprite's bottom sits below the object's position, at its scale.
            float below = transform.position.y - _sr.bounds.min.y;
            var p = transform.position;
            float want = top + gap + below;
            if (Mathf.Abs(p.y - want) < 0.0001f) return;
            p.y = want;
            transform.position = p;
        }
    }
}
