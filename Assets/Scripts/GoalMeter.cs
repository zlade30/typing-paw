using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace PawType
{
    /// <summary>
    /// The level goal, on the other side of the screen from the lives pile: a green bar
    /// that fills as the level's score climbs, under a GOAL sign that counts down the
    /// points still needed. Full bar, zero on the sign, next level.
    ///
    /// Stands at the same height as the lives meter and on the same floor, so the two
    /// read as a pair framing the play area -- what you are working towards on the left,
    /// what you can afford to lose on the right.
    ///
    /// Display only. TypingGame owns the score and the goal and pushes both here.
    /// </summary>
    public class GoalMeter : MonoBehaviour
    {
        [Header("Size")]
        [Tooltip("Stand as tall as this meter does. Built after it, so its size is known.")]
        [SerializeField] MistakeMeter matchHeightOf;
        [Tooltip("Height above the floor when there is no meter to match.")]
        [SerializeField] float fallbackHeight = 640f;

        [Header("Bar")]
        [SerializeField] float barWidth = 46f;
        [Tooltip("The empty part of the bar.")]
        [SerializeField] Color trackColor = new Color(0.10f, 0.20f, 0.11f, 0.85f);
        [SerializeField] Color fillColor = new Color(0.42f, 0.80f, 0.34f, 1f);
        [Tooltip("A highlight down the left of the fill, so it reads as a rounded tube " +
                 "rather than a flat strip.")]
        [SerializeField] Color shineColor = new Color(1f, 1f, 1f, 0.28f);
        [Tooltip("Gap between the bar's outline and the green inside it.")]
        [SerializeField] float fillInset = 7f;
        [Tooltip("How quickly the fill catches up with the score. Higher is snappier.")]
        [SerializeField] float fillSpeed = 8f;

        [Header("Sign")]
        [SerializeField] string signText = "GOAL";
        [Tooltip("Wider than the bar, so it caps it the way the LIMIT sign caps the pile.")]
        [SerializeField] Vector2 signSize = new Vector2(104f, 82f);
        [Tooltip("How far the sign comes down over the top of the bar.")]
        [SerializeField] float signOverlap = 14f;
        [SerializeField] Color signColor = new Color(0.27f, 0.58f, 0.26f, 1f);
        [SerializeField] Color signTextColor = Color.white;
        [SerializeField] float signTitleSize = 22f;
        [SerializeField] float signNumberSize = 32f;

        [Header("Backdrop")]
        [Tooltip("The same dark plate the lives meter stands on.")]
        [SerializeField] bool backdrop = true;
        [SerializeField] Color backdropColor = new Color(0.09f, 0.07f, 0.12f, 0.58f);
        [Tooltip("Margin around the bar, x then y. The sign overhangs it on purpose.")]
        [SerializeField] Vector2 backdropPadding = new Vector2(14f, 10f);

        RectTransform _mask;
        TMP_Text _label;
        float _innerH;
        float _shown, _target;
        int _remaining = -1;

        public void Build()
        {
            var rt = (RectTransform)transform;
            float height = matchHeightOf != null && matchHeightOf.StandHeight > 0f
                ? matchHeightOf.StandHeight : fallbackHeight;

            float barTop = Mathf.Max(barWidth, height - signSize.y + signOverlap);

            if (backdrop)
            {
                var plate = UiFactory.Panel(rt, "Backdrop", backdropColor);
                Place((RectTransform)plate.transform, barWidth + backdropPadding.x * 2f,
                      height + backdropPadding.y * 2f, -backdropPadding.y);
            }

            var track = UiFactory.Panel(rt, "Bar", trackColor);
            var trackRt = (RectTransform)track.transform;
            Place(trackRt, barWidth, barTop, 0f);

            // The fill is the full height of the bar all the time, and a mask over it
            // grows from the bottom. Resizing the fill itself would squash its rounded
            // ends into a smear while it is short.
            _innerH = Mathf.Max(0f, barTop - fillInset * 2f);
            _mask = UiFactory.Rect(trackRt, "FillMask");
            _mask.anchorMin = new Vector2(0f, 0f);
            _mask.anchorMax = new Vector2(1f, 0f);
            _mask.pivot = new Vector2(0.5f, 0f);
            _mask.offsetMin = new Vector2(fillInset, fillInset);
            _mask.offsetMax = new Vector2(-fillInset, fillInset);
            _mask.gameObject.AddComponent<RectMask2D>();

            var fill = UiFactory.Panel(_mask, "Fill", fillColor);
            // Half the corner radius: the fill is narrower than the bar, and the bar's
            // corners on a strip this thin would meet in the middle.
            fill.pixelsPerUnitMultiplier = 2f;
            var fillRt = (RectTransform)fill.transform;
            fillRt.anchorMin = new Vector2(0f, 0f);
            fillRt.anchorMax = new Vector2(1f, 0f);
            fillRt.pivot = new Vector2(0.5f, 0f);
            fillRt.offsetMin = Vector2.zero;
            fillRt.offsetMax = Vector2.zero;
            fillRt.sizeDelta = new Vector2(0f, _innerH);

            var shine = UiFactory.Panel(fillRt, "Shine", shineColor);
            shine.pixelsPerUnitMultiplier = 4f;
            var shineRt = (RectTransform)shine.transform;
            shineRt.anchorMin = new Vector2(0.14f, 0f);
            shineRt.anchorMax = new Vector2(0.38f, 1f);
            shineRt.offsetMin = new Vector2(0f, 8f);
            shineRt.offsetMax = new Vector2(0f, -8f);

            UiFactory.AddBorder(trackRt);

            // Last, so it draws over the top of the bar it caps.
            var sign = UiFactory.Panel(rt, "GoalSign", signColor);
            var signRt = (RectTransform)sign.transform;
            Place(signRt, signSize.x, signSize.y, height - signSize.y);
            UiFactory.AddBorder(signRt);
            _label = UiFactory.Label(signRt, "Label", "", signNumberSize, signTextColor);
            _label.lineSpacing = -18f;

            _shown = _target = 0f;
            ApplyFill();
            ShowRemaining(0);
        }

        /// <summary>
        /// Shows how far through its goal the level is. A drop -- a new level starting --
        /// empties the bar at once; a gain fills towards it, so a word's points are seen
        /// going in.
        /// </summary>
        public void SetProgress(int levelScore, int goal)
        {
            _target = goal > 0 ? Mathf.Clamp01((float)levelScore / goal) : 0f;
            if (_target < _shown) { _shown = _target; ApplyFill(); }
            ShowRemaining(goal > 0 ? Mathf.Max(0, goal - levelScore) : 0);
        }

        void Update()
        {
            if (_mask == null || Mathf.Approximately(_shown, _target)) return;
            _shown = Mathf.Lerp(_shown, _target, 1f - Mathf.Exp(-fillSpeed * Time.deltaTime));
            if (Mathf.Abs(_target - _shown) < 0.002f) _shown = _target;
            ApplyFill();
        }

        void ApplyFill()
        {
            if (_mask == null) return;
            _mask.sizeDelta = new Vector2(_mask.sizeDelta.x, _innerH * _shown);
        }

        void ShowRemaining(int points)
        {
            if (_label == null || points == _remaining) return;
            _remaining = points;
            _label.text = "<size=" + signTitleSize + ">" + signText + "</size>\n"
                          + points.ToString("N0");
        }

        /// <summary>Centred on the column, bottom-anchored at <paramref name="y"/>.</summary>
        static void Place(RectTransform rt, float w, float h, float y)
        {
            rt.anchorMin = new Vector2(0.5f, 0f);
            rt.anchorMax = new Vector2(0.5f, 0f);
            rt.pivot = new Vector2(0.5f, 0f);
            rt.sizeDelta = new Vector2(w, h);
            rt.anchoredPosition = new Vector2(0f, y);
        }
    }
}
