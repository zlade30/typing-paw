using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace PawType
{
    /// <summary>
    /// What a phone needs that the editor never shows: 60 frames a second (phones default to
    /// 30), and Android's Back. Back presses what the player could press themselves: the
    /// topmost Close, else a scene's Back button, else Settings in a game (which pauses).
    /// With nothing to go back to on Home, Android's own Back sends the app to the background.
    /// </summary>
    public class MobilePlatform : MonoBehaviour
    {
        const int FrameRate = 60;

        static MobilePlatform _instance;

        // Android's Back arrives as Escape through the Input System. An action, not
        // escapeKey.wasPressedThisFrame: Back goes down and up at once, often inside one
        // frame, and only an action sees every press.
        InputAction _back;
        bool _backPressed;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Boot()
        {
            Application.targetFrameRate = FrameRate;
            if (_instance != null) return;
            var go = new GameObject("MobilePlatform");
            DontDestroyOnLoad(go);
            _instance = go.AddComponent<MobilePlatform>();
        }

        void OnEnable()
        {
            _back = new InputAction("Back", InputActionType.Button, "<Keyboard>/escape");
            _back.performed += OnBackPressed;
            _back.Enable();
        }

        void OnDisable()
        {
            if (_back == null) return;
            _back.performed -= OnBackPressed;
            _back.Dispose();
            _back = null;
        }

        // Handled in Update, not here, so it acts on the frame's settled UI.
        void OnBackPressed(InputAction.CallbackContext context) { _backPressed = true; }

        void Update()
        {
            if (!_backPressed) return;
            _backPressed = false;
            if (!Back()) LeaveApp();
        }

        /// <summary>Does what Back means on the current screen; false when nothing does.</summary>
        public static bool Back()
        {
            var close = Topmost("Close");
            if (close != null) { close.onClick.Invoke(); return true; }

            foreach (var sb in Object.FindObjectsByType<SceneButton>(FindObjectsInactive.Exclude))
            {
                var b = sb.GetComponent<Button>();
                if (Reachable(b)) { b.onClick.Invoke(); return true; }
            }

            var settings = Topmost("SettingsPill");
            if (settings != null && Time.timeScale > 0f) { settings.onClick.Invoke(); return true; }
            return false;
        }

        /// <summary>The reachable button of that name nearest the player, or null.</summary>
        static Button Topmost(string name)
        {
            foreach (var b in Object.FindObjectsByType<Button>(FindObjectsInactive.Exclude))
                if (b.name == name && Reachable(b)) return b;
            return null;
        }

        /// <summary>
        /// True when a tap on the button's middle would reach it: active, interactable and
        /// not under a dim or another card. Only the top card's Close passes this.
        /// </summary>
        static bool Reachable(Button b)
        {
            if (b == null || !b.isActiveAndEnabled || !b.IsInteractable()) return false;
            var es = EventSystem.current;
            if (es == null) return false;
            var rt = (RectTransform)b.transform;
            var canvas = b.GetComponentInParent<Canvas>();
            if (canvas == null) return false;
            var cam = canvas.rootCanvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.rootCanvas.worldCamera;
            var at = RectTransformUtility.WorldToScreenPoint(cam, rt.TransformPoint(rt.rect.center));
            var hits = new System.Collections.Generic.List<RaycastResult>();
            es.RaycastAll(new PointerEventData(es) { position = at }, hits);
            if (hits.Count == 0) return false;
            var top = hits[0].gameObject;
            return top != null && (top == b.gameObject || top.transform.IsChildOf(b.transform));
        }

        static void LeaveApp()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            if (SceneManager.GetActiveScene().name != "HomeScreen") return;
            try
            {
                using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                using (var activity = player.GetStatic<AndroidJavaObject>("currentActivity"))
                    activity.Call<bool>("moveTaskToBack", true);
            }
            catch (System.Exception e) { Debug.LogWarning("[PawType] Back could not leave the app: " + e.Message); }
#endif
        }
    }
}
