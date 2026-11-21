using TMPro;
using UnityEngine;

namespace PawType
{
    /// <summary>
    /// Text placed in the scene by hand: put this on an empty rect and it fills the rect
    /// with a label in the game's font when the scene starts. Labels are made at runtime
    /// because the game's font is turned into a TextMeshPro font as the game runs, so a
    /// label saved in the scene would have no font asset to point at.
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public class RuntimeLabel : MonoBehaviour
    {
        [SerializeField] string text = "Label";
        [SerializeField] float fontSize = 48f;
        [SerializeField] Color color = Color.white;
        [SerializeField] bool bold = true;
        [Tooltip("Outline thickness, 0 to 1. 0 is none.")]
        [SerializeField, Range(0f, 1f)] float outlineWidth = 0f;
        [SerializeField] Color outlineColor = Color.black;
        [Tooltip("Bend the text along an arc this far below it, as on a ribbon. 0 keeps it straight.")]
        [SerializeField] float curveRadius = 0f;

        TMP_Text _label;

        /// <summary>The label, once made: change its text from code through this.</summary>
        public TMP_Text Label { get { return _label; } }

        void Awake()
        {
            _label = UiFactory.Label((RectTransform)transform, "Text", text, fontSize, color);
            _label.fontStyle = bold ? FontStyles.Bold : FontStyles.Normal;
            _label.textWrappingMode = TextWrappingModes.NoWrap;
            if (outlineWidth > 0f)
            {
                _label.outlineWidth = outlineWidth;
                _label.outlineColor = outlineColor;
            }
            if (curveRadius > 1f) _label.gameObject.AddComponent<CurvedText>().radius = curveRadius;
        }
    }
}
