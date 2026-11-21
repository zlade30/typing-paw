using UnityEngine;

namespace PawType
{
    /// <summary>
    /// A menu scene's builder: put on the scene's canvas, it fills the screen with the
    /// Animals or the Shop page when the scene loads. Back returns to the home scene.
    /// </summary>
    public class MenuScreen : MonoBehaviour
    {
        [Tooltip("Which screen this scene is.")]
        [SerializeField] MenuPages.Screen screen = MenuPages.Screen.Shop;
        [Tooltip("Scene the Back button loads. Must be in Build Settings.")]
        [SerializeField] string homeScene = "HomeScreen";

        MenuPages _pages;

        void Start()
        {
            UiFactory.WarnIfTmpMissing();
            var canvas = GetComponentInParent<Canvas>();
            var root = canvas != null ? (RectTransform)canvas.rootCanvas.transform : (RectTransform)transform;
            _pages = new MenuPages(root);
            _pages.BuildScreen(screen, homeScene);
        }

        void Update()
        {
            if (_pages != null) _pages.Tick(Time.unscaledDeltaTime);
        }

        void OnDestroy()
        {
            if (_pages != null) _pages.Dispose();
        }
    }
}
