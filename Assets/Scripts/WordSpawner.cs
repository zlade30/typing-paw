using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PawType
{
    /// <summary>
    /// Spawns, falls and recycles the word pills. Owns a fixed pool so nothing is
    /// allocated after startup.
    /// </summary>
    public class WordSpawner : MonoBehaviour
    {
        public event Action<FallingWord> WordReachedFloor;

        [Header("Scene refs")]
        [Tooltip("The floor. A word that reaches this panel's top edge counts as a mistake.")]
        [SerializeField] RectTransform keyboardPanel;

        [Header("Words")]
        [Tooltip("No word may be a prefix of another — typing the short one would clear it " +
                 "and leave the long one untypable.")]
        [SerializeField]
        string[] words = { "cat", "dog", "paw", "type", "fuzzy", "quick", "jump", "hedge", "snack", "wiggle" };

        [Header("Difficulty")]
        [Tooltip("Seconds for a word to cross the play area. Used instead of units/second " +
                 "because the canvas scales with device aspect, so units/second would mean " +
                 "different difficulty on different phones.")]
        [SerializeField] float fallDurationSeconds = 6f;
        [SerializeField] float spawnInterval = 2f;
        [SerializeField] int maxSimultaneousWords = 4;
        [SerializeField] int poolSize = 8;
        [SerializeField] float floorOffset = 0f;
        [SerializeField] float spawnSidePadding = 24f;

        [Header("Look")]
        [SerializeField] float wordHeight = 96f;
        [SerializeField] float wordPadX = 36f;
        [SerializeField] float wordFontSize = 44f;
        [SerializeField] Color wordColor = new Color(0.98f, 0.94f, 0.86f, 1f);
        [SerializeField] Color wordTextColor = new Color(0.36f, 0.26f, 0.20f, 1f);
        [SerializeField] Sprite wordSprite;

        readonly Stack<FallingWord> _free = new Stack<FallingWord>();
        readonly List<FallingWord> _active = new List<FallingWord>();
        RectTransform _area;
        float _timer;
        int _next;

        public bool Running { get; set; }

        public void Build()
        {
            _area = (RectTransform)transform;
            for (int i = 0; i < poolSize; i++)
            {
                var w = CreatePill(i);
                w.gameObject.SetActive(false);
                _free.Push(w);
            }
        }

        FallingWord CreatePill(int index)
        {
            var img = UiFactory.Panel(_area, "Word" + index, wordColor, wordSprite);
            var rt = (RectTransform)img.transform;
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(200f, wordHeight);

            UiFactory.AddBorder(rt);

            var fw = rt.gameObject.AddComponent<FallingWord>();
            fw.Rect = rt;
            fw.Background = img;
            fw.Label = UiFactory.Label(rt, "Label", "", wordFontSize, wordTextColor);
            return fw;
        }

        /// <summary>Called by TypingGame when a run starts or restarts.</summary>
        public void ResetAll()
        {
            for (int i = _active.Count - 1; i >= 0; i--) Release(_active[i]);
            _active.Clear();
            _timer = 0f;
            _next = 0;
        }

        void Update()
        {
            if (!Running || _area == null) return;

            _timer += Time.deltaTime;
            if (_timer >= spawnInterval)
            {
                _timer -= spawnInterval;
                Spawn();
            }

            if (_active.Count == 0) return;

            float speed = _area.rect.height / Mathf.Max(0.01f, fallDurationSeconds);
            float floorY = FloorWorldY();

            // Backwards so a release mid-loop is safe.
            for (int i = _active.Count - 1; i >= 0; i--)
            {
                var w = _active[i];
                var p = w.Rect.anchoredPosition;
                p.y -= speed * Time.deltaTime;
                w.Rect.anchoredPosition = p;

                float bottom = w.Rect.TransformPoint(new Vector3(0f, w.Rect.rect.yMin, 0f)).y;
                if (bottom <= floorY)
                {
                    Release(w);
                    var h = WordReachedFloor;
                    if (h != null) h(w);
                }
            }
        }

        /// <summary>
        /// The floor in world space, read from the keyboard's own top edge every frame.
        /// Both operands come from live rects, so this stays correct on any aspect ratio —
        /// with CanvasScaler match 0.5 the canvas's local height is device-dependent and a
        /// hardcoded Y would be wrong somewhere.
        /// </summary>
        float FloorWorldY()
        {
            if (keyboardPanel == null)
                return _area.TransformPoint(new Vector3(0f, _area.rect.yMin, 0f)).y + floorOffset;
            return keyboardPanel.TransformPoint(new Vector3(0f, keyboardPanel.rect.yMax, 0f)).y + floorOffset;
        }

        void Spawn()
        {
            if (_free.Count == 0 || _active.Count >= maxSimultaneousWords) return;
            if (words == null || words.Length == 0) return;

            string word = NextWord();
            if (word == null) return;

            var w = _free.Pop();
            w.SetWord(word, wordPadX, wordHeight);

            float areaW = _area.rect.width;
            float halfW = w.Rect.sizeDelta.x * 0.5f;
            float min = spawnSidePadding + halfW;
            float max = areaW - spawnSidePadding - halfW;
            float x = max <= min ? areaW * 0.5f : UnityEngine.Random.Range(min, max);

            w.Rect.anchoredPosition = new Vector2(x, wordHeight * 0.5f);
            w.gameObject.SetActive(true);
            _active.Add(w);
        }

        /// <summary>Round-robins the list, skipping anything already on screen so a typed
        /// buffer never matches two pills at once.</summary>
        string NextWord()
        {
            for (int attempt = 0; attempt < words.Length; attempt++)
            {
                string candidate = words[_next];
                _next = (_next + 1) % words.Length;
                if (string.IsNullOrEmpty(candidate)) continue;
                if (IsActive(candidate)) continue;
                return candidate.ToLowerInvariant();
            }
            return null;
        }

        bool IsActive(string word)
        {
            for (int i = 0; i < _active.Count; i++)
                if (string.Equals(_active[i].Word, word, StringComparison.OrdinalIgnoreCase)) return true;
            return false;
        }

        /// <summary>Clears the lowest matching word, if any. Returns whether it cleared one.</summary>
        public bool TryClear(string buffer)
        {
            if (string.IsNullOrEmpty(buffer)) return false;

            FallingWord best = null;
            float bestY = float.MaxValue;
            for (int i = 0; i < _active.Count; i++)
            {
                var w = _active[i];
                if (!string.Equals(w.Word, buffer, StringComparison.Ordinal)) continue;
                float y = w.Rect.anchoredPosition.y;   // more negative = lower on screen
                if (y < bestY) { bestY = y; best = w; }
            }

            if (best == null) return false;
            Release(best);
            return true;
        }

        public bool AnyActiveWordStartsWith(string prefix)
        {
            if (string.IsNullOrEmpty(prefix)) return true;
            for (int i = 0; i < _active.Count; i++)
                if (_active[i].Word.StartsWith(prefix, StringComparison.Ordinal)) return true;
            return false;
        }

        void Release(FallingWord w)
        {
            w.gameObject.SetActive(false);
            _active.Remove(w);
            _free.Push(w);
        }

#if UNITY_EDITOR
        void OnValidate()
        {
            if (words == null) return;
            for (int i = 0; i < words.Length; i++)
            {
                if (string.IsNullOrEmpty(words[i])) continue;
                for (int j = 0; j < words.Length; j++)
                {
                    if (i == j || string.IsNullOrEmpty(words[j])) continue;
                    if (words[j].StartsWith(words[i], StringComparison.OrdinalIgnoreCase))
                    {
                        Debug.LogWarning("[PawType] Word list: \"" + words[i] + "\" is a prefix of \"" +
                                         words[j] + "\". Typing the short one clears it and leaves the " +
                                         "long one untypable.", this);
                    }
                }
            }
        }
#endif
    }
}
