using UnityEngine;
using UnityEngine.SceneManagement;

namespace PawType
{
    /// <summary>
    /// The home screen's Play button. Built at runtime for the same reason as the rest of
    /// the UI: a TMP label in scene YAML would need a font asset GUID that does not exist
    /// until TMP Essential Resources has been imported.
    /// </summary>
    public class HomeScreenMenu : MonoBehaviour
    {
        [Header("Scene refs")]
        [Tooltip("Empty container the button is built inside, so you can position it by dragging.")]
        [SerializeField] RectTransform playSlot;

        [Header("Behaviour")]
        [SerializeField] string sceneToLoad = "GameScreen";
        [Tooltip("Scenes the Animals and Shop buttons load. Must be in Build Settings.")]
        [SerializeField] string animalsScene = "Animals";
        [SerializeField] string shopScene = "Shop";

        [Header("Look")]
        [SerializeField] string label = "PLAY";
        [SerializeField] float fontSize = 52f;
        [SerializeField] Vector2 buttonSize = new Vector2(420f, 140f);
        [SerializeField] Color buttonColor = new Color(0.90f, 0.35f, 0.29f, 1f);
        [SerializeField] Color textColor = Color.white;
        [SerializeField] Sprite buttonSprite;

        MenuPages _pages;

        void Start()
        {
            UiFactory.WarnIfTmpMissing();
            if (playSlot == null)
            {
                Debug.LogError("[PawType] HomeScreenMenu has no playSlot assigned; no button will appear.", this);
                return;
            }

            var btn = UiFactory.KeyButton(playSlot, "PlayButton", label, fontSize,
                                          buttonColor, textColor, buttonSprite);
            var rt = (RectTransform)btn.transform;
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = buttonSize;
            rt.anchoredPosition = Vector2.zero;
            btn.onClick.AddListener(Play);

            // Animals and Shop under Play, and the coin count.
            var canvas = playSlot.GetComponentInParent<Canvas>();
            if (canvas != null)
            {
                _pages = new MenuPages((RectTransform)canvas.rootCanvas.transform);
                _pages.BuildHome(playSlot, animalsScene, shopScene);
            }
        }

        void Update()
        {
            if (_pages != null) _pages.Tick(Time.unscaledDeltaTime);
        }

        void OnDestroy()
        {
            if (_pages != null) _pages.Dispose();
        }

        public void Play()
        {
            // Loading by name only works if the scene is in Build Settings, and the failure
            // is otherwise a silent no-op.
            if (!Application.CanStreamedLevelBeLoaded(sceneToLoad))
            {
                Debug.LogError("[PawType] Scene \"" + sceneToLoad +
                               "\" is not in Build Settings, so it cannot be loaded.", this);
                return;
            }
            SceneManager.LoadScene(sceneToLoad);
        }
    }
}
