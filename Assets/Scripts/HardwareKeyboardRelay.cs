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
            char lower = char.ToLowerInvariant(c);
            if (lower < 'a' || lower > 'z') return;
            game.HandleChar(lower);
        }
    }
}
