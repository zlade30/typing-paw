using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PawType
{
    /// <summary>
    /// The player's coins: a cream pill with the paw coin and the count, kept current as
    /// coins are earned or spent. Put it on an empty rect; it draws itself in that rect
    /// when the scene starts. <see cref="Punch"/> shakes it red, for a purchase that
    /// cannot be afforded.
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public class CoinCounter : MonoBehaviour
    {
        [SerializeField] Color pillColor = new Color(1f, 0.97f, 0.91f, 0.97f);
        [SerializeField] Color edgeColor = new Color(0.88f, 0.68f, 0.38f, 1f);
        [SerializeField] float fontSize = 34f;
        [Tooltip("The pill widens to fit the number, between these widths; past the widest the " +
                 "number shrinks instead. It grows from the side away from its pivot.")]
        [SerializeField] float minWidth = 120f;
        [SerializeField] float maxWidth = 220f;
        [SerializeField] Color brokeColor = new Color(0.86f, 0.27f, 0.30f, 1f);

        TMP_Text _amount;
        RectTransform _pill;
        float _height;
        const float TextPadRight = 16f;
        float _punch = 99f;

        void Awake()
        {
            var rt = (RectTransform)transform;
            float h = Mathf.Max(20f, rt.rect.height);
            _height = h;

            var bg = UiFactory.Panel(rt, "Pill", pillColor);
            Round(bg, h * 0.5f);
            Stretch(bg.rectTransform);
            _pill = bg.rectTransform;

            var edge = UiFactory.Panel(_pill, "Edge", edgeColor, UiFactory.RoundedRectOutline());
            edge.type = Image.Type.Sliced;
            edge.pixelsPerUnitMultiplier = 20f / Mathf.Max(1f, h * 0.5f);
            edge.raycastTarget = false;
            Stretch(edge.rectTransform);

            var coin = UiFactory.Panel(_pill, "Coin", Color.white, CardArt.Coin());
            coin.type = Image.Type.Simple;
            coin.preserveAspect = true;
            coin.raycastTarget = false;
            var crt = coin.rectTransform;
            crt.anchorMin = crt.anchorMax = new Vector2(0f, 0.5f);
            crt.pivot = new Vector2(0f, 0.5f);
            crt.sizeDelta = new Vector2(h - 12f, h - 12f);
            crt.anchoredPosition = new Vector2(6f, 0f);

            var lrt = UiFactory.Rect(_pill, "Amount");
            Stretch(lrt);
            lrt.offsetMin = new Vector2(h, 0f);
            lrt.offsetMax = new Vector2(-TextPadRight, 0f);
            _amount = UiFactory.Label(lrt, "Label", "0", fontSize, CardArt.CoinTextColor);
            UiFactory.ShrinkToFit(_amount, fontSize * 0.5f);
            _amount.fontStyle = FontStyles.Bold;
            _amount.alignment = TextAlignmentOptions.Right;
            _amount.textWrappingMode = TextWrappingModes.NoWrap;

            Progress.Changed += Refresh;
            Refresh();
        }

        void OnDestroy()
        {
            Progress.Changed -= Refresh;
        }

        void Refresh()
        {
            if (_amount == null) return;
            _amount.text = Progress.Coins.ToString("N0");

            // Widen the pill to fit the number at full size; past the widest allowed, keep
            // that width and shrink the number to fit it.
            _amount.fontSize = fontSize;
            float textW = _amount.GetPreferredValues(_amount.text).x;
            float want = _height + textW + TextPadRight + 4f;
            float width = Mathf.Clamp(want, minWidth, maxWidth);
            var rt = (RectTransform)transform;
            rt.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, width);
            if (want > maxWidth)
                _amount.fontSize = Mathf.Max(fontSize * 0.5f, fontSize * (width - _height - TextPadRight - 4f) / textW);
        }

        /// <summary>Not enough coins: a wiggle and a red flash that settle back.</summary>
        public void Punch()
        {
            _punch = 0f;
        }

        void Update()
        {
            if (_pill == null || _punch > 0.6f) return;
            _punch += Time.unscaledDeltaTime;
            float k = Mathf.Clamp01(_punch / 0.6f);
            _pill.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(_punch * 50f) * 6f * (1f - k));
            float swell = 1f + 0.1f * Mathf.Sin(k * Mathf.PI);
            _pill.localScale = new Vector3(swell, swell, 1f);
            if (_amount != null) _amount.color = Color.Lerp(brokeColor, CardArt.CoinTextColor, k);
        }

        static void Round(Image img, float radius)
        {
            img.type = Image.Type.Sliced;
            img.pixelsPerUnitMultiplier = 20f / Mathf.Max(1f, radius);
            img.raycastTarget = false;
        }

        static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }
    }
}
