using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace PawType
{
    /// <summary>Loads a scene when its Button is pressed: Back, Home and the like.</summary>
    [RequireComponent(typeof(Button))]
    public class SceneButton : MonoBehaviour
    {
        [Tooltip("Scene to load. It must be in Build Settings.")]
        [SerializeField] string sceneName = "HomeScreen";

        void Awake()
        {
            GetComponent<Button>().onClick.AddListener(Load);
        }

        public void Load()
        {
            // Loading by name fails silently for a scene missing from Build Settings.
            if (!Application.CanStreamedLevelBeLoaded(sceneName))
            {
                Debug.LogError("[PawType] Scene \"" + sceneName + "\" is not in Build Settings, so it cannot be loaded.", this);
                return;
            }
            SceneManager.LoadScene(sceneName);
        }
    }
}
