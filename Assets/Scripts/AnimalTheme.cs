using UnityEngine;
using UnityEngine.UI;

namespace PawType
{
    /// <summary>
    /// Dresses a scene for the chosen animal as it loads: the mascot's faces, and the
    /// scenery behind everything. Whatever is wired in the scene stays when the animal
    /// has no art for that part, so a half-finished animal still shows something.
    /// </summary>
    public class AnimalTheme : MonoBehaviour
    {
        [Tooltip("The mascot. Left empty, the SpriteRenderer on this object.")]
        [SerializeField] SpriteRenderer mascot;
        [Tooltip("Swaps the mascot to its sad face when the pile nears the limit. Optional.")]
        [SerializeField] AnimalFlipper flipper;
        [SerializeField] Image background;
        [Tooltip("Keeps the scenery covering the screen; matched to the new art's shape.")]
        [SerializeField] AspectRatioFitter backgroundFitter;
        [Tooltip("Off to show only the animal's scenery, with no mascot in it (the home screen).")]
        [SerializeField] bool showMascot = true;

        void Awake()
        {
            Apply(AnimalChoice.Current);
        }

        /// <summary>Puts an animal on screen now. A chooser can call this to preview.</summary>
        public void Apply(AnimalCatalog.Animal animal)
        {
            if (mascot == null) mascot = GetComponent<SpriteRenderer>();
            if (mascot != null && !showMascot) mascot.enabled = false;
            if (animal == null) return;

            if (animal.happy != null)
            {
                if (mascot != null) mascot.sprite = animal.happy;
                if (flipper != null) flipper.SetFaces(animal.happy, animal.sad);
            }

            // Its own scenery, or else its room (the scene on its shop card), so the game
            // always plays in the chosen animal's place.
            var scenery = animal.background != null ? animal.background : animal.room;
            if (scenery != null && background != null)
            {
                background.sprite = scenery;
                if (backgroundFitter != null)
                {
                    var r = scenery.rect;
                    backgroundFitter.aspectRatio = r.width / Mathf.Max(1f, r.height);
                }
            }
        }
    }
}
