using UnityEngine;
using UnityEngine.UI;

namespace PawType
{
    /// <summary>
    /// Dims and cools the scenery so the parchments read against it. The background art is
    /// the same warm cream the parchments are, so at full brightness a falling word has
    /// almost no contrast with the sky behind it.
    ///
    /// Two parts, both on the background canvas and so underneath everything the player
    /// interacts with: the background image itself is tinted down and towards blue, which
    /// separates the scenery from the parchments by hue as well as by brightness, and this
    /// object lays a vignette over it to pull the eye in off the corners.
    ///
    /// Self-initialising rather than built by TypingGame: it owns one image, touches no
    /// gameplay, and lives on a different canvas.
    /// </summary>
    [RequireComponent(typeof(Image))]
    public class BackgroundLight : MonoBehaviour
    {
        [Tooltip("Tint applied to the background art. Below white it dims; cooler than " +
                 "white also pushes the scenery away from the parchment's warm cream.")]
        [SerializeField] Image background;
        [SerializeField] Color backgroundTint = new Color(0.74f, 0.78f, 0.86f, 1f);

        [Tooltip("Darkening into the corners. Alpha is the strength at the very corner; " +
                 "the middle of the screen is left clear.")]
        [SerializeField] Color vignetteColor = new Color(0.05f, 0.07f, 0.12f, 0.30f);

        void Awake()
        {
            if (background != null) background.color = backgroundTint;

            var img = GetComponent<Image>();
            img.sprite = UiFactory.Vignette();
            img.type = Image.Type.Simple;
            img.color = vignetteColor;
            img.raycastTarget = false;   // it covers the screen; it must never eat a tap
        }
    }
}
