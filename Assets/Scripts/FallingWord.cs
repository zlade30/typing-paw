using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace PawType
{
    /// <summary>
    /// Which parchment a word rides in on. Clearing a coloured one banks a charge of the
    /// matching power-up; a normal one just scores.
    /// </summary>
    public enum WordVariant { Normal, Blue, Red }

    /// <summary>
    /// One pooled word pill. Deliberately has no Update of its own — WordSpawner drives
    /// every active word in a single loop, which keeps the per-frame cost to one component
    /// rather than N.
    /// </summary>
    public class FallingWord : MonoBehaviour
    {
        public RectTransform Rect;
        public Image Background;
        public Image Border;
        public TMP_Text Label;

        /// <summary>The lowercase word this pill must be typed as.</summary>
        public string Word { get; private set; }

        /// <summary>Blue banks a freeze, red banks a flame, normal banks nothing.</summary>
        public WordVariant Variant;

        /// <summary>
        /// Set by the Fire power-up. A burning word stops falling, is no longer typeable,
        /// and cannot trigger the floor — it just plays out and releases.
        /// WordSpawner drives the animation; this is only the state.
        /// </summary>
        public bool Burning;
        public float BurnTime;

        /// <summary>
        /// Set when a coloured word is typed correctly: it glows, collapses into an orb and
        /// flies to its power-up key, which is where the charge is actually banked.
        /// WordSpawner drives it; this is only the state.
        /// </summary>
        public bool Collecting;
        public float CollectTime;
        public Vector3 CollectFrom;
        public Vector3 CollectTo;
        public Vector2 CollectSize;

        /// <summary>Overlay that plays the burn frames. Hidden until the word is ignited.</summary>
        public Image Burn;

        /// <summary>
        /// Frost overlay, drawn under the label so a frozen word stays readable — frozen
        /// words still have to be typed.
        /// </summary>
        public Image Frost;

        /// <summary>
        /// Green pulse shown while the Turtle power-up is slowing the fall. Also under the
        /// label, for the same reason.
        /// </summary>
        public Image Slow;

        public void SetWord(string word, float padX, float height)
        {
            Word = word;
            Label.text = word.ToUpperInvariant();
            // GetPreferredValues is valid immediately after assigning .text — no layout
            // rebuild needed, so the pill can be sized and positioned in the same frame.
            float w = UiFactory.PreferredWidth(Label);
            Rect.sizeDelta = new Vector2(w + padX * 2f, height);
        }
    }
}
