using UnityEngine;
using UnityEngine.EventSystems;

namespace PawType
{
    /// <summary>Says whether a finger is down on this UI element, for press animations.</summary>
    public class PressHold : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        public bool Down { get; private set; }

        public void OnPointerDown(PointerEventData e) { Down = true; }
        public void OnPointerUp(PointerEventData e) { Down = false; }
        public void OnPointerExit(PointerEventData e) { Down = false; }
        void OnDisable() { Down = false; }
    }
}
