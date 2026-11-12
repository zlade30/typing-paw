using UnityEngine;
using UnityEngine.InputSystem;

namespace PawType
{
    /// <summary>
    /// Lets a physical keyboard drive the game in the Editor, so you can test without
    /// clicking 30 on-screen keys. It never touches the buffer directly — it calls the
    /// same TypingGame entry points the on-screen keyboard does, so the two cannot
    /// disagree about state and the game-over gate applies to both.
    /// </summary>
    public class HardwareKeyboardRelay : MonoBehaviour
    {
        [SerializeField] TypingGame game;
        [Tooltip("Optional. Only needed so a hardware capital can disarm an on-screen " +
                 "Shift that was left armed.")]
        [SerializeField] OnScreenKeyboard keyboard;
        [SerializeField] bool enableOnDesktopOnly = true;

        Keyboard _subscribed;

        void OnEnable()
        {
            if (enableOnDesktopOnly && !Application.isEditor && Application.isMobilePlatform) return;
            Subscribe(Keyboard.current);
        }

        void OnDisable()
        {
            // Non-negotiable: a dangling onTextInput subscription survives Play-mode exit
            // and then throws against a destroyed object.
            Unsubscribe();
        }

        void Update()
        {
            if (enableOnDesktopOnly && !Application.isEditor && Application.isMobilePlatform) return;

            // Re-resolve rather than trusting the cached device — it changes on hot-plug
            // and on focus loss.
            var kb = Keyboard.current;
            if (kb != _subscribed)
            {
                Unsubscribe();
                Subscribe(kb);
            }

            // Backspace is polled: delivery of '\b' through onTextInput is platform-dependent.
            if (kb != null && kb.backspaceKey.wasPressedThisFrame && game != null)
                game.HandleBackspace();
        }

        void Subscribe(Keyboard kb)
        {
            if (kb == null) return;
            kb.onTextInput += OnChar;
            _subscribed = kb;
        }

        void Unsubscribe()
        {
            if (_subscribed == null) return;
            _subscribed.onTextInput -= OnChar;
            _subscribed = null;
        }

        void OnChar(char c)
        {
            if (game == null) return;
            // Passed through with its case intact: onTextInput already reports the real
            // character, so a held physical Shift arrives as a capital on its own.
            char lower = char.ToLowerInvariant(c);
            if (lower < 'a' || lower > 'z') return;

            // An armed on-screen Shift would otherwise apply to this keystroke as well
            // and capitalise something the player typed in lower case.
            if (keyboard != null) keyboard.SetShift(false);
            game.HandleChar(c);
        }
    }
}
