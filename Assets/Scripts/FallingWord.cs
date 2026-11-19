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

        /// <summary>
        /// The word exactly as it must be typed, capitals and all, and exactly as the
        /// label shows it. Display and required case were separate while every word drew
        /// in capitals but cleared on lowercase; once the case has to be typed they cannot
        /// disagree, so this is both.
        /// </summary>
        public string Word { get; private set; }

        /// <summary>Blue banks a freeze, red banks a flame, normal banks nothing.</summary>
        public WordVariant Variant;

        /// <summary>
        /// Order of arrival. The confirmed priority rule is oldest-first, and once words
        /// fall at different speeds a fast one overtakes a slow one — so "oldest" has to
        /// be recorded at spawn, not inferred from how far down the screen it is.
        /// </summary>
        public int SpawnSeq;

        /// <summary>
        /// This word's own time to cross the play area, fixed at spawn and never touched
        /// again: the spec requires a word keep its speed until it is cleared or missed.
        /// </summary>
        public float FallSeconds;

        /// <summary>Which tier that duration came from. Carried for tuning and tests.</summary>
        public SpeedTier Tier;

        /// <summary>
        /// Whether this is the word the player is meant to clear. Clearing any other costs
        /// a life, so it has to be visible — WordSpawner dims the rest.
        /// </summary>
        public bool IsPriority;

        /// <summary>
        /// Set when a coloured word is typed correctly: it gives itself up to a spirit flame
        /// that flies into its power-up key, and the charge is banked when it lands.
        /// WordSpawner drives it; this is only the state.
        /// </summary>
        public bool Collecting;
        public float CollectTime;
        public Vector3 CollectFrom;
        public Vector3 CollectTo;
        public Vector2 CollectSize;
        /// <summary>
        /// The halo behind the parchment as it glows into a flame. Lives in the play area
        /// beside the pill rather than in it, so it can draw behind the parchment; made
        /// the first time this pill is collected and reused after.
        /// </summary>
        public Image Glow;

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
            Label.text = word;
            // GetPreferredValues is valid immediately after assigning .text — no layout
            // rebuild needed, so the pill can be sized and positioned in the same frame.
            float w = UiFactory.PreferredWidth(Label);
            Rect.sizeDelta = new Vector2(w + padX * 2f, height);
        }
    }
}
