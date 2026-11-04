using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace PawType
{
    /// <summary>
    /// One pooled word pill. Deliberately has no Update of its own — WordSpawner drives
    /// every active word in a single loop, which keeps the per-frame cost to one component
    /// rather than N.
    /// </summary>
    public class FallingWord : MonoBehaviour
    {
        public RectTransform Rect;
        public Image Background;
        public TMP_Text Label;

        /// <summary>The lowercase word this pill must be typed as.</summary>
        public string Word { get; private set; }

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
