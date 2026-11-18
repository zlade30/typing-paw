using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace PawType
{
    /// <summary>
    /// The level goal, on the other side of the screen from the lives pile: a green bar
    /// that fills as the level's score climbs, standing under the GOAL mushroom the way
    /// the pile stands under the LIMIT one, with the points still needed shown above
    /// it. Full bar, zero to go, next level.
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
        [Tooltip("The GOAL mushroom. Left empty, a lettered pill stands in for it.")]
        [SerializeField] Sprite goalSprite;
        [Tooltip("Sign width when there is no meter to match. Otherwise it is as wide " +
                 "as the LIMIT sign.")]
        [SerializeField] float fallbackSignWidth = 140f;
        [Tooltip("Where the board's underside sits in the sprite, from its top. The bar " +
                 "runs up behind the sign's base to here, so it reads as the sign's post.")]
        [SerializeField, Range(0.1f, 0.95f)] float signUnderside = 0.8f;
        [Tooltip("Nudge the sign up or down once you can see it.")]
        [SerializeField] float signLift;
        [Tooltip("The pill used when there is no sprite, and the points counter.")]
        [SerializeField] Color signColor = new Color(0.27f, 0.58f, 0.26f, 1f);
        [SerializeField] Color signTextColor = Color.white;

        [Header("Points to go")]
        [Tooltip("Above the sign, rather than under the bar like the lives count: the " +
                 "keyboard draws over anything below the floor.")]
        [SerializeField] float counterHeight = 50f;
        [SerializeField] float counterGap = 6f;
        [Tooltip("The number's size when it fits. A longer number shrinks to fit beside " +
                 "the caption rather than running over it or out of the box.")]
        [SerializeField] float counterFontSize = 30f;
        [Tooltip("The smallest the number will shrink to.")]
        [SerializeField] float counterMinFontSize = 16f;
        [SerializeField] string counterCaption = "to go";
        [SerializeField] float counterCaptionSize = 18f;
        [Tooltip("Space kept clear inside each end of the box.")]
        [SerializeField] float counterPadding = 12f;
        [Tooltip("Space between the number and the caption.")]
        [SerializeField] float counterSpacing = 5f;

        [Header("Backdrop")]
        [Tooltip("The same dark plate the lives meter stands on.")]
        [SerializeField] bool backdrop = true;
        [SerializeField] Color backdropColor = new Color(0.09f, 0.07f, 0.12f, 0.58f);
        [Tooltip("Margin around the bar, x then y. The sign overhangs it on purpose.")]
        [SerializeField] Vector2 backdropPadding = new Vector2(14f, 10f);

        RectTransform _mask;
        TMP_Text _counter, _caption;
        float _counterW;
        float _innerH;
        float _shown, _target;
        int _remaining = -1;

        public void Build()
        {
            var rt = (RectTransform)transform;
            bool matched = matchHeightOf != null && matchHeightOf.StandHeight > 0f;
            float height = matched ? matchHeightOf.StandHeight : fallbackHeight;

            // The same width as the LIMIT sign, and its top at the same height, so the
            // two mushrooms face each other across the play area as a pair.
            float signW = matched && matchHeightOf.SignWidth > 0f
                ? matchHeightOf.SignWidth : fallbackSignWidth;
            float signH = goalSprite != null && goalSprite.rect.width > 0f
                ? signW * goalSprite.rect.height / goalSprite.rect.width
                : signW * 0.6f;
            float signY = height - signH + signLift;

            // The bar runs on up behind the sign's base, so it reads as the post the
            // sign stands on. Its fill stops where the base starts: anything above that
            // is hidden, and the last points of a level have to be seen going in.
            float barTop = Mathf.Max(barWidth, goalSprite != null
                ? signY + signH * (1f - signUnderside)
                : signY + signH * 0.5f);
            float fillTop = Mathf.Clamp(signY, barWidth, barTop);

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
            _innerH = Mathf.Max(0f, fillTop - fillInset);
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

            // After the bar, so its base covers the top of it.
            if (goalSprite != null)
            {
                var img = UiFactory.Panel(rt, "GoalSign", Color.white, goalSprite);
                img.type = Image.Type.Simple;
                img.preserveAspect = true;
                Place((RectTransform)img.transform, signW, signH, signY);
            }
            else
            {
                var pill = UiFactory.Panel(rt, "GoalSign", signColor);
                var pillRt = (RectTransform)pill.transform;
                Place(pillRt, signW, signH, signY);
                UiFactory.AddBorder(pillRt);
                UiFactory.Label(pillRt, "Label", "GOAL", 30f, signTextColor);
            }

            var count = UiFactory.Panel(rt, "PointsToGo", signColor);
            var countRt = (RectTransform)count.transform;
            Place(countRt, signW, counterHeight, height + counterGap);
            UiFactory.AddBorder(countRt);
            // Two labels, not one with a size tag: the number has to shrink on its own
            // while the caption stays readable, and neither may run into the other.
            _counterW = signW;
            _counter = Inline(countRt, "Value", counterFontSize);
            _caption = Inline(countRt, "Caption", counterCaptionSize);
            _caption.text = counterCaption;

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
            if (_counter == null || points == _remaining) return;
            _remaining = points;
            _counter.text = points.ToString("N0");
            LayOutCounter();
        }

        /// <summary>
        /// Shrinks the number until it and the caption fit side by side inside the box,
        /// then centres the pair. Measured from the font, so it holds for any number.
        /// </summary>
        void LayOutCounter()
        {
            _counter.fontSize = counterFontSize;
            float numW = _counter.GetPreferredValues().x;
            float capW = _caption.GetPreferredValues().x;
            float room = _counterW - counterPadding * 2f - counterSpacing - capW;
            if (numW > room && numW > 0f)
            {
                float size = Mathf.Max(counterMinFontSize, counterFontSize * room / numW);
                _counter.fontSize = size;
                numW *= size / counterFontSize;
            }

            // Both labels sit on one baseline, dropped so the number's digits are centred
            // in the box whatever size it ended up.
            float baseline = -_counter.fontSize * 0.3f;
            float left = -(numW + counterSpacing + capW) * 0.5f;
            PlaceInline((RectTransform)_counter.transform, left, numW, baseline);
            PlaceInline((RectTransform)_caption.transform, left + numW + counterSpacing, capW, baseline);
        }

        TMP_Text Inline(RectTransform parent, string name, float size)
        {
            var t = UiFactory.Label(parent, name, "", size, signTextColor);
            t.alignment = TextAlignmentOptions.BaselineLeft;
            t.textWrappingMode = TextWrappingModes.NoWrap;
            var rt = (RectTransform)t.transform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0f, 0.5f);
            return t;
        }

        /// <summary>Puts a label's left edge at <paramref name="x"/> from the box's centre.</summary>
        static void PlaceInline(RectTransform rt, float x, float w, float baseline)
        {
            // Generously tall: with baseline alignment the rect's middle is the baseline,
            // and a rect shorter than the glyphs would only matter for clipping, which
            // these labels do not do.
            rt.sizeDelta = new Vector2(w + 2f, 80f);
            rt.anchoredPosition = new Vector2(x, baseline);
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
