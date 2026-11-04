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

        SpriteRenderer _sr;
        bool _resolved;

        void Awake()
        {
            Resolve();
        }

        void Resolve()
        {
            if (_resolved) return;
            _sr = target != null ? target : GetComponent<SpriteRenderer>();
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

        /// <summary>Back to the original facing. Used when a run restarts.</summary>
        public void ResetFacing()
        {
            Resolve();

            if (_sr != null) { _sr.flipX = false; return; }
            if (!useScaleFallback) return;
            var s = transform.localScale;
            s.x = Mathf.Abs(s.x);
            transform.localScale = s;
        }
    }
}
