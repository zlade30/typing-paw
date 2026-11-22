using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace PawType
{
    /// <summary>
    /// The home screen's Play button, with Animals and Shop under it. Built at runtime for
    /// the same reason as the rest of the UI: a TMP label in scene YAML would need a font
    /// asset GUID that does not exist until TMP Essential Resources has been imported.
    ///
    /// Play is a big raised keycap, like the keyboard's keys, with a play mark beside its
    /// word. It breathes gently, a shine sweeps across it now and then, a warm glow pulses
    /// behind it, and it squashes down when pressed.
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

        [Header("Play button")]
        [SerializeField] string label = "PLAY";
        [SerializeField] float playFontSize = 76f;
        [SerializeField] Vector2 playSize = new Vector2(520f, 196f);
        [Tooltip("The keycap's face, top and bottom of its gradient, and the side under it.")]
        [SerializeField] Color playTop = new Color(0.64f, 0.88f, 0.38f, 1f);
        [SerializeField] Color playFace = new Color(0.40f, 0.73f, 0.18f, 1f);
        [SerializeField] Color playLip = new Color(0.22f, 0.48f, 0.08f, 1f);
        [SerializeField] Color playText = Color.white;
        [Tooltip("The rim round the word and the play mark's shadow.")]
        [SerializeField] Color playOutline = new Color(0.16f, 0.38f, 0.05f, 1f);
        [SerializeField] float playLipDepth = 12f;
        [SerializeField] float playCornerRadius = 44f;
        [Tooltip("The soft glow behind the button. Clear for none.")]
        [SerializeField] Color playGlow = new Color(1f, 0.93f, 0.6f, 0.55f);

        [Header("Play button motion")]
        [Tooltip("How much it grows and shrinks as it breathes.")]
        [SerializeField, Range(0f, 0.1f)] float breathe = 0.035f;
        [Tooltip("Seconds for one breath.")]
        [SerializeField] float breathTime = 1.8f;
        [Tooltip("Seconds between shines across it.")]
        [SerializeField] float shineEvery = 2.6f;
        [Tooltip("How far it squashes while held down.")]
        [SerializeField, Range(0f, 0.2f)] float pressSquash = 0.08f;

        MenuPages _pages;
        RectTransform _play;
        Image _glow;
        UiShine _shine;
        PressHold _hold;
        float _time, _shineAt, _squash;

        void Start()
        {
            UiFactory.WarnIfTmpMissing();
            if (playSlot == null)
            {
                Debug.LogError("[PawType] HomeScreenMenu has no playSlot assigned; no button will appear.", this);
                return;
            }

            BuildPlay();

            // Animals and Shop under Play, and the coin count.
            var canvas = playSlot.GetComponentInParent<Canvas>();
            if (canvas != null)
            {
                _pages = new MenuPages((RectTransform)canvas.rootCanvas.transform);
                _pages.BuildHome(playSlot, animalsScene, shopScene);
            }
        }

        void BuildPlay()
        {
            // The glow first, so it sits behind the button.
            if (playGlow.a > 0f)
            {
                _glow = UiFactory.Panel(playSlot, "PlayGlow", playGlow, PressShapes.Glow());
                _glow.type = Image.Type.Simple;
                _glow.raycastTarget = false;
                var g = _glow.rectTransform;
                g.anchorMin = g.anchorMax = g.pivot = new Vector2(0.5f, 0.5f);
                g.sizeDelta = new Vector2(playSize.x * 1.45f, playSize.y * 2.1f);
                g.anchoredPosition = Vector2.zero;
            }

            var cap = KeyArt.KeyCap(playTop, playFace, playLip, playLipDepth, playCornerRadius);
            var btn = UiFactory.KeyButton(playSlot, "PlayButton", label, playFontSize, Color.white, playText, cap);
            _play = (RectTransform)btn.transform;
            _play.anchorMin = _play.anchorMax = _play.pivot = new Vector2(0.5f, 0.5f);
            _play.sizeDelta = playSize;
            _play.anchoredPosition = Vector2.zero;
            btn.onClick.AddListener(Play);

            // The word and the play mark side by side on the face, above its side.
            var face = UiFactory.Rect(_play, "Face");
            face.anchorMin = Vector2.zero;
            face.anchorMax = Vector2.one;
            face.offsetMin = new Vector2(0f, KeyArt.FaceInset(playLipDepth));
            face.offsetMax = Vector2.zero;

            var text = btn.GetComponentInChildren<TMP_Text>();
            float icon = playFontSize * 0.78f, gap = playFontSize * 0.24f;
            float textW = 0f;
            if (text != null)
            {
                text.rectTransform.SetParent(face, false);
                text.fontStyle = FontStyles.Bold;
                text.textWrappingMode = TextWrappingModes.NoWrap;
                text.characterSpacing = 4f;
                text.outlineWidth = 0.22f;
                text.outlineColor = playOutline;
                textW = text.GetPreferredValues(text.text).x;
            }
            float total = icon + gap + textW;
            float left = -total * 0.5f;

            // The play mark, with a shadow under it like the word's rim.
            var shadow = MarkImage(face, "PlayMarkShadow", playOutline, icon);
            shadow.anchoredPosition = new Vector2(left + icon * 0.5f + 2f, -4f);
            var mark = MarkImage(face, "PlayMark", playText, icon);
            mark.anchoredPosition = new Vector2(left + icon * 0.5f, 0f);

            if (text != null)
            {
                var t = text.rectTransform;
                t.anchorMin = t.anchorMax = t.pivot = new Vector2(0.5f, 0.5f);
                t.sizeDelta = new Vector2(textW + 8f, playSize.y);
                t.anchoredPosition = new Vector2(left + icon + gap + textW * 0.5f, 2f);
            }

            _shine = UiShine.On(btn.targetGraphic);
            _hold = btn.gameObject.AddComponent<PressHold>();
            _shineAt = 0.8f;
        }

        static RectTransform MarkImage(RectTransform parent, string name, Color color, float size)
        {
            var img = UiFactory.Panel(parent, name, color, PressShapes.PlayMark());
            img.type = Image.Type.Simple;
            img.raycastTarget = false;
            var rt = img.rectTransform;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(size, size);
            return rt;
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            if (_pages != null) _pages.Tick(dt);
            if (_play == null) return;

            _time += dt;
            float breath = Mathf.Sin(_time * Mathf.PI * 2f / Mathf.Max(0.2f, breathTime));
            bool down = _hold != null && _hold.Down;
            _squash = Mathf.MoveTowards(_squash, down ? 1f : 0f, dt * 12f);
            float s = 1f + breathe * breath - pressSquash * _squash;
            // Pressed, it flattens a little more than it narrows, like a squeezed key.
            _play.localScale = new Vector3(s + pressSquash * 0.3f * _squash, s, 1f);

            if (_glow != null)
            {
                var c = playGlow;
                c.a = playGlow.a * (0.75f + 0.25f * breath);
                _glow.color = c;
                float g = 1f + breathe * 1.5f * breath;
                _glow.rectTransform.localScale = new Vector3(g, g, 1f);
            }

            if (_shine != null && shineEvery > 0f)
            {
                _shineAt -= dt;
                if (_shineAt <= 0f)
                {
                    _shine.Play(0.6f);
                    _shineAt = shineEvery;
                }
            }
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
