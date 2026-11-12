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

        /// <summary>
        /// Soft dark shape behind and below the parchment. The background art is the same
        /// warm cream as the parchment, so without this a falling word has no edge against
        /// it; the shadow is what gives it one.
        /// </summary>
        public Image Shadow;

        /// <summary>Warm halo behind the parchment, so it reads as lit rather than flat.</summary>
        public Image Glow;

        public Image Background;
        public Image Border;
        public TMP_Text Label;

        /// <summary>The lowercase word this pill must be typed as.</summary>
        public string Word { get; private set; }

        /// <summary>
        /// What the label shows, before any highlight markup. Kept so the typed prefix can
        /// be re-marked on every keystroke without upper-casing the word again.
        /// </summary>
        public string Upper { get; private set; }

        /// <summary>Blue banks a freeze, red banks a flame, normal banks nothing.</summary>
        public WordVariant Variant;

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

        /// <summary>
        /// This pill's own FrostedPaper material, on the background image. Frost is a
        /// material rather than an overlay so it ices the parchment itself, and because
        /// it sits on the background it stays under the label — a frozen word still has
        /// to be typed, so it has to stay readable.
        ///
        /// Null when the shader could not be found, which every caller has to tolerate.
        /// </summary>
        public Material Frost;

        /// <summary>
        /// Green pulse shown while the Turtle power-up is slowing the fall. Also under the
        /// label, for the same reason.
        /// </summary>
        public Image Slow;

        public void SetWord(string word, float padX, float height)
        {
            Word = word;
            Upper = word.ToUpperInvariant();
            Label.text = Upper;
            // GetPreferredValues is valid immediately after assigning .text — no layout
            // rebuild needed, so the pill can be sized and positioned in the same frame.
            float w = UiFactory.PreferredWidth(Label);
            Rect.sizeDelta = new Vector2(w + padX * 2f, height);
        }
    }
}
