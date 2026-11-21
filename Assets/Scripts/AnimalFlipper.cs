using UnityEngine;

namespace PawType
{
    /// <summary>
    /// Mirrors the mascot horizontally on every keypress, alternating each time, so the
    /// animal visibly reacts as you type.
    /// </summary>
    public class AnimalFlipper : MonoBehaviour
    {
        [Tooltip("Left empty, the SpriteRenderer on this object is used.")]
        [SerializeField] SpriteRenderer target;

        [Tooltip("Fall back to negating localScale.x when there is no SpriteRenderer — " +
                 "lets this work on a UI Image or a parent holding several sprites.")]
        [SerializeField] bool useScaleFallback = true;

        [Header("Reaction")]
        [Tooltip("Normal face. Left empty, whatever the renderer starts with is used, so " +
                 "wiring only the panic pose is enough.")]
        [SerializeField] Sprite calmSprite;
        [Tooltip("Shown while the mistake meter is high. Left empty, the face never changes.")]
        [SerializeField] Sprite panicSprite;

        SpriteRenderer _sr;
        bool _resolved;
        bool _panic;

        void Awake()
        {
            Resolve();
        }

        void Resolve()
        {
            if (_resolved) return;
            _sr = target != null ? target : GetComponent<SpriteRenderer>();
            // Whatever is already on the renderer is the calm face unless one was named,
            // so the reaction works with only the panic pose wired.
            if (calmSprite == null && _sr != null) calmSprite = _sr.sprite;
            _resolved = true;
        }

        /// <summary>Flips to the opposite facing. Call once per keypress.</summary>
        public void Flip()
        {
            Resolve();

            if (_sr != null)
            {
                // flipX rather than scale: it leaves the transform untouched, so child
                // objects and any positioning logic are unaffected.
                _sr.flipX = !_sr.flipX;
                return;
            }

            if (!useScaleFallback) return;
            var s = transform.localScale;
            s.x = -s.x;
            transform.localScale = s;
        }

        /// <summary>
        /// Swaps between the calm and worried faces. Cheap to call every frame: it only
        /// touches the renderer when the state actually turns over.
        /// </summary>
        public void SetPanic(bool on)
        {
            Resolve();
            if (_panic == on) return;
            _panic = on;
            if (_sr == null) return;

            var want = on ? panicSprite : calmSprite;
            if (want != null) _sr.sprite = want;
        }

        /// <summary>
        /// Gives the mascot another animal's faces, keeping its current mood: the face it
        /// shows switches at once. Null panic means that animal's face never changes.
        /// </summary>
        public void SetFaces(Sprite calm, Sprite panic)
        {
            Resolve();
            calmSprite = calm;
            panicSprite = panic;
            if (_sr == null) return;
            var want = _panic && panicSprite != null ? panicSprite : calmSprite;
            if (want != null) _sr.sprite = want;
        }

        /// <summary>Back to the original facing. Used when a run restarts.</summary>
        public void ResetFacing()
        {
            Resolve();
            SetPanic(false);

            if (_sr != null) { _sr.flipX = false; return; }
            if (!useScaleFallback) return;
            var s = transform.localScale;
            s.x = Mathf.Abs(s.x);
            transform.localScale = s;
        }
    }
}
