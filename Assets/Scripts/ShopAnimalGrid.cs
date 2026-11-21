using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PawType
{
    /// <summary>
    /// The shop's animal cards, a page at a time, filling the rect it sits on.
    ///
    /// How many cards a page holds is worked out from the space: two across on a phone,
    /// more on a wider screen, and as many rows as fit. The page dots are rebuilt to the
    /// page count and the arrows step through the pages. Every card comes from the
    /// animal catalog, so an animal added there appears here; one without art yet shows
    /// a paw and "Soon", and cannot be bought.
    ///
    /// Tapping an owned animal chooses it; tapping one that is for sale buys it if there
    /// are coins enough, or shakes its price if not.
    /// </summary>
    public class ShopAnimalGrid : MonoBehaviour
    {
        [Header("Paging")]
        [SerializeField] Button prevButton;
        [SerializeField] Button nextButton;
        [Tooltip("Emptied and refilled with one dot per page.")]
        [SerializeField] RectTransform pageDots;
        [SerializeField] Sprite dotActive;
        [SerializeField] Sprite dotInactive;
        [SerializeField] float dotSpacing = 36f;

        [Header("Layout")]
        [Tooltip("A card as designed. Cards are scaled to fit the space, never above this.")]
        [SerializeField] Vector2 cardSize = new Vector2(320f, 250f);
        [SerializeField] float gap = 16f;
        [Tooltip("Shrink the cards rather than show fewer rows than this.")]
        [SerializeField] int minRows = 2;

        [Header("Card look")]
        [SerializeField] Color cardTop = new Color(1f, 0.98f, 0.95f, 1f);
        [SerializeField] Color cardFace = new Color(0.99f, 0.93f, 0.86f, 1f);
        [SerializeField] Color cardLip = new Color(0.90f, 0.79f, 0.67f, 1f);
        [SerializeField] Color chosenTop = new Color(0.95f, 0.99f, 0.88f, 1f);
        [SerializeField] Color chosenFace = new Color(0.89f, 0.96f, 0.78f, 1f);
        [SerializeField] Color chosenLip = new Color(0.60f, 0.80f, 0.36f, 1f);
        [SerializeField] Color chosenOutline = new Color(0.45f, 0.74f, 0.22f, 1f);
        [Tooltip("Every other card's border is its animal's colour, made this much richer " +
                 "(saturation times this) ...")]
        [SerializeField, Range(1f, 5f)] float borderRichness = 2.6f;
        [Tooltip("... and this much darker (brightness times this).")]
        [SerializeField, Range(0.3f, 1f)] float borderBrightness = 0.88f;
        [Tooltip("Which part of an animal's room the card shows, top (0) to bottom (1).")]
        [SerializeField, Range(0f, 1f)] float roomFocus = 0.55f;
        [Tooltip("How much of the card, from the bottom, fades to cream behind the price.")]
        [SerializeField, Range(0f, 1f)] float roomFadeHeight = 0.38f;
        [Tooltip("How much of the card, from the top, fades to cream behind the name.")]
        [SerializeField, Range(0f, 1f)] float roomTopFadeHeight = 0.3f;
        [Tooltip("Multiplied over the room: below white darkens it so the animal stands out.")]
        [SerializeField] Color roomShade = new Color(0.82f, 0.82f, 0.82f, 1f);
        [Tooltip("For an animal without a room: the glow behind it, its colour made this much richer.")]
        [SerializeField, Range(1f, 5f)] float glowRichness = 2.0f;
        [SerializeField] Color nameColor = new Color(0.36f, 0.22f, 0.12f, 1f);
        [SerializeField] Color pillTop = new Color(0.62f, 0.85f, 0.38f, 1f);
        [SerializeField] Color pillFace = new Color(0.45f, 0.73f, 0.25f, 1f);
        [SerializeField] Color pillLip = new Color(0.30f, 0.55f, 0.15f, 1f);
        [SerializeField] Color soonTop = new Color(0.90f, 0.88f, 0.85f, 1f);
        [SerializeField] Color soonFace = new Color(0.82f, 0.80f, 0.76f, 1f);
        [SerializeField] Color soonLip = new Color(0.64f, 0.61f, 0.56f, 1f);
        [SerializeField] Color placeholderColor = new Color(0.80f, 0.66f, 0.54f, 1f);
        [SerializeField] Color brokeColor = new Color(0.86f, 0.27f, 0.30f, 1f);

        const float PillLip = 4f;

        RectTransform _grid;
        int _page, _pages = 1, _perPage = 1, _cols = 1, _rows = 1;
        float _scale = 1f;
        Vector2 _laidOutFor;
        RectTransform _shaking;
        TMP_Text _shakingLabel;
        float _shakeAge = 99f;

        void Start()
        {
            if (prevButton != null) prevButton.onClick.AddListener(delegate { Turn(-1); });
            if (nextButton != null) nextButton.onClick.AddListener(delegate { Turn(1); });
            Progress.Changed += Refresh;
            Relayout();
        }

        void OnDestroy()
        {
            Progress.Changed -= Refresh;
        }

        void LateUpdate()
        {
            // The panel is sized by its own component as the screen settles; follow it.
            var size = ((RectTransform)transform).rect.size;
            if ((size - _laidOutFor).sqrMagnitude > 1f) Relayout();
            StepShake(Time.unscaledDeltaTime);
        }

        void Turn(int by)
        {
            int to = Mathf.Clamp(_page + by, 0, _pages - 1);
            if (to == _page) return;
            _page = to;
            Refresh();
        }

        // ------------------------------------------------------------------ layout

        void Relayout()
        {
            var size = ((RectTransform)transform).rect.size;
            _laidOutFor = size;
            if (size.x < 10f || size.y < 10f) return;

            // Two across at most the designed size, then however many more fit; rows to
            // fill the height, shrinking the cards if fewer than minRows would fit.
            float s = Mathf.Min(1f, (size.x - gap) / 2f / cardSize.x);
            int cols = Mathf.Max(1, Mathf.FloorToInt((size.x + gap) / (cardSize.x * s + gap)));
            int rows = Mathf.FloorToInt((size.y + gap) / (cardSize.y * s + gap));
            if (rows < minRows)
            {
                s = Mathf.Min(s, (size.y - gap * (minRows - 1)) / minRows / cardSize.y);
                cols = Mathf.Max(1, Mathf.FloorToInt((size.x + gap) / (cardSize.x * s + gap)));
                rows = minRows;
            }
            _scale = Mathf.Max(0.1f, s);
            _cols = cols;
            _rows = Mathf.Max(1, rows);
            _perPage = _cols * _rows;
            Refresh();
        }

        /// <summary>Rebuilds the current page, the dots and the arrows from the catalog.</summary>
        void Refresh()
        {
            var catalog = AnimalCatalog.Load();
            int count = catalog != null && catalog.animals != null ? catalog.animals.Length : 0;
            _pages = Mathf.Max(1, Mathf.CeilToInt(count / (float)_perPage));
            _page = Mathf.Clamp(_page, 0, _pages - 1);

            if (_grid != null) Destroy(_grid.gameObject);
            _grid = UiFactory.Rect((RectTransform)transform, "Cards");
            _grid.anchorMin = _grid.anchorMax = new Vector2(0.5f, 0.5f);
            _grid.sizeDelta = Vector2.zero;
            _shaking = null;

            float cw = cardSize.x * _scale, ch = cardSize.y * _scale;
            int first = _page * _perPage;
            int onPage = Mathf.Min(_perPage, count - first);
            // Centre the cards actually on this page, a short last page included.
            int usedRows = Mathf.Max(1, Mathf.CeilToInt(onPage / (float)_cols));
            float totalH = usedRows * ch + (usedRows - 1) * gap;
            var current = AnimalChoice.Current;
            for (int k = 0; k < onPage; k++)
            {
                int col = k % _cols, row = k / _cols;
                int inRow = Mathf.Min(_cols, onPage - row * _cols);
                float rowW = inRow * cw + (inRow - 1) * gap;
                float x = -rowW * 0.5f + cw * 0.5f + col * (cw + gap);
                float y = totalH * 0.5f - ch * 0.5f - row * (ch + gap);
                var a = catalog.animals[first + k];
                if (a == null) continue;
                Card(a, a == current, new Vector2(x, y));
            }

            RefreshDots();
            if (prevButton != null) prevButton.interactable = _page > 0;
            if (nextButton != null) nextButton.interactable = _page < _pages - 1;
        }

        void RefreshDots()
        {
            if (pageDots == null) return;
            for (int i = pageDots.childCount - 1; i >= 0; i--)
            {
                var c = pageDots.GetChild(i).gameObject;
                c.SetActive(false);
                Destroy(c);
            }
            for (int i = 0; i < _pages; i++)
            {
                var sprite = i == _page ? dotActive : dotInactive;
                if (sprite == null) continue;
                var img = UiFactory.Panel(pageDots, "Dot" + (i + 1), Color.white, sprite);
                img.type = Image.Type.Simple;
                img.raycastTarget = false;
                img.SetNativeSize();
                var rt = img.rectTransform;
                rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
                rt.anchoredPosition = new Vector2((i - (_pages - 1) * 0.5f) * dotSpacing, 0f);
            }
        }

        // ------------------------------------------------------------------ a card

        void Card(AnimalCatalog.Animal a, bool chosen, Vector2 at)
        {
            var rt = UiFactory.Rect(_grid, a.id);
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = cardSize;
            rt.anchoredPosition = at;
            rt.localScale = new Vector3(_scale, _scale, 1f);

            var bg = rt.gameObject.AddComponent<Image>();
            bg.sprite = chosen ? KeyArt.KeyCap(chosenTop, chosenFace, chosenLip, 6f, 26f)
                               : KeyArt.KeyCap(cardTop, cardFace, cardLip, 6f, 26f);
            bg.type = Image.Type.Sliced;
            bg.raycastTarget = true;

            // The soft colour behind the animal, then the animal (or a paw for now).
            if (a.room != null) Room(rt, a.room, chosen ? chosenFace : cardFace);
            else
            {
                var blob = Picture(rt, "Glow", CardArt.SoftDisc(), new Vector2(290f, 186f), new Vector2(0f, 40f), false);
                blob.color = Richer(a.cardColor, glowRichness, 1f);
            }
            // A border on every card: green on the chosen one, else the animal's own colour.
            {
                var edge = chosen ? chosenOutline : Richer(a.cardColor, borderRichness, borderBrightness);
                var ring = UiFactory.Panel(rt, "Outline", edge, UiFactory.RoundedRectOutline());
                ring.type = Image.Type.Sliced;
                ring.pixelsPerUnitMultiplier = 20f / 26f;
                ring.raycastTarget = false;
                var rrt = ring.rectTransform;
                rrt.anchorMin = Vector2.zero;
                rrt.anchorMax = Vector2.one;
                rrt.offsetMin = new Vector2(-3f, -3f);
                rrt.offsetMax = new Vector2(3f, 3f);
            }

            if (!a.Placeholder)
                Picture(rt, "Animal", a.happy, new Vector2(250f, 140f), new Vector2(0f, 4f), true);
            else
                Picture(rt, "Animal", CardArt.Paw(), new Vector2(90f, 90f), new Vector2(0f, 4f), true).color = placeholderColor;

            var nameRt = UiFactory.Rect(rt, "Name");
            Place(nameRt, new Vector2(240f, 44f), new Vector2(0f, 96f));
            var name = UiFactory.Label(nameRt, "Label", a.displayName, 32f, nameColor);
            name.fontStyle = FontStyles.Bold;
            name.textWrappingMode = TextWrappingModes.NoWrap;
            name.enableAutoSizing = true;
            name.fontSizeMax = 32f;
            name.fontSizeMin = 20f;

            // The pill: what tapping does.
            var pillAt = new Vector2(0f, -97f);
            var pillSize = new Vector2(220f, 58f);
            RectTransform pill;
            TMP_Text pillLabel;
            if (a.Placeholder) pill = Pill(rt, "Soon", soonTop, soonFace, soonLip, pillSize, pillAt, out pillLabel);
            else if (chosen) pill = Pill(rt, "Selected", pillTop, pillFace, pillLip, pillSize, pillAt, out pillLabel);
            else if (a.Owned) pill = Pill(rt, "Select", pillTop, pillFace, pillLip, pillSize, pillAt, out pillLabel);
            else pill = PricePill(rt, a.Price, pillSize, pillAt, out pillLabel);

            if (chosen)
                Picture(rt, "Check", CardArt.CheckBadge(), new Vector2(60f, 60f),
                        new Vector2(cardSize.x * 0.5f - 18f, cardSize.y * 0.5f - 14f), false);

            var btn = rt.gameObject.AddComponent<Button>();
            btn.targetGraphic = bg;
            var colors = btn.colors;
            colors.pressedColor = new Color(0.88f, 0.88f, 0.88f, 1f);
            btn.colors = colors;
            btn.navigation = new Navigation { mode = Navigation.Mode.None };
            var animal = a;
            btn.onClick.AddListener(delegate { Tapped(animal, pill, pillLabel); });
        }

        void Tapped(AnimalCatalog.Animal a, RectTransform pill, TMP_Text label)
        {
            if (a.Placeholder) return;
            if (!a.Owned)
            {
                if (!Progress.Spend(a.Price))
                {
                    _shaking = pill;
                    _shakingLabel = label;
                    _shakeAge = 0f;
                    return;
                }
                Progress.Grant(Progress.AnimalKind, a.id);   // raises Changed, which refreshes
            }
            AnimalChoice.Set(a.id);
            Refresh();
        }

        // ------------------------------------------------------------------ pieces

        RectTransform Pill(RectTransform parent, string text, Color top, Color face, Color lip,
                           Vector2 size, Vector2 at, out TMP_Text label)
        {
            var img = UiFactory.Panel(parent, "Pill", Color.white, KeyArt.KeyCap(top, face, lip, PillLip, 24f));
            img.type = Image.Type.Sliced;
            img.raycastTarget = false;
            Place(img.rectTransform, size, at);
            var faceRt = UiFactory.Rect(img.rectTransform, "Face");
            faceRt.anchorMin = Vector2.zero;
            faceRt.anchorMax = Vector2.one;
            faceRt.offsetMin = new Vector2(0f, KeyArt.FaceInset(PillLip));
            faceRt.offsetMax = Vector2.zero;
            label = UiFactory.Label(faceRt, "Label", text, 28f, Color.white);
            label.fontStyle = FontStyles.Bold;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            return img.rectTransform;
        }

        /// <summary>A green pill reading the price beside a coin.</summary>
        RectTransform PricePill(RectTransform parent, int price, Vector2 size, Vector2 at, out TMP_Text label)
        {
            var pill = Pill(parent, price.ToString("N0"), pillTop, pillFace, pillLip, size, at, out label);
            var face = (RectTransform)label.rectTransform.parent;
            const float coin = 36f, space = 8f;
            float textW = label.GetPreferredValues(label.text).x;
            float total = coin + space + textW;
            var lrt = label.rectTransform;
            lrt.anchorMin = lrt.anchorMax = new Vector2(0.5f, 0.5f);
            lrt.sizeDelta = new Vector2(textW + 4f, size.y);
            lrt.anchoredPosition = new Vector2(-total * 0.5f + coin + space + textW * 0.5f, 1f);
            var icon = Picture(face, "Coin", CardArt.Coin(), new Vector2(coin, coin),
                               new Vector2(-total * 0.5f + coin * 0.5f, 0f), false);
            icon.raycastTarget = false;
            return pill;
        }

        /// <summary>
        /// The animal's room behind it: cropped to fill the card inside its border, with a
        /// fade to the card's cream along the bottom so the name and price stay readable.
        /// </summary>
        void Room(RectTransform card, Sprite room, Color fadeTo)
        {
            // A rounded window inside the card's edge, above its lip, that clips the room.
            var window = UiFactory.Panel(card, "Room", Color.white, UiFactory.RoundedRect());
            window.type = Image.Type.Sliced;
            window.pixelsPerUnitMultiplier = 20f / 22f;
            window.raycastTarget = false;
            var wrt = window.rectTransform;
            wrt.anchorMin = Vector2.zero;
            wrt.anchorMax = Vector2.one;
            wrt.offsetMin = new Vector2(5f, 5f + KeyArt.FaceInset(6f));
            wrt.offsetMax = new Vector2(-5f, -5f);
            window.gameObject.AddComponent<Mask>().showMaskGraphic = false;

            // Cover the window, keeping the room's shape, showing the chosen band of it.
            Vector2 size = cardSize - new Vector2(10f, 10f + KeyArt.FaceInset(6f));
            float aspect = room.rect.width / Mathf.Max(1f, room.rect.height);
            Vector2 fill = size.x / size.y > aspect ? new Vector2(size.x, size.x / aspect)
                                                   : new Vector2(size.y * aspect, size.y);
            var img = Picture(wrt, "Picture", room, fill, Vector2.zero, false);
            img.rectTransform.anchoredPosition = new Vector2(0f, (roomFocus - 0.5f) * (fill.y - size.y));
            img.color = roomShade;

            // Cream fades: up from the bottom behind the price, down from the top behind the name.
            var fadeColor = new Color(fadeTo.r, fadeTo.g, fadeTo.b, 0.96f);
            var bottom = UiFactory.Panel(wrt, "FadeBottom", fadeColor, CardArt.VerticalFade());
            bottom.type = Image.Type.Simple;
            bottom.raycastTarget = false;
            var brt = bottom.rectTransform;
            brt.anchorMin = Vector2.zero;
            brt.anchorMax = new Vector2(1f, roomFadeHeight);
            brt.offsetMin = Vector2.zero;
            brt.offsetMax = Vector2.zero;

            var top = UiFactory.Panel(wrt, "FadeTop", fadeColor, CardArt.VerticalFade());
            top.type = Image.Type.Simple;
            top.raycastTarget = false;
            var trt = top.rectTransform;
            trt.anchorMin = new Vector2(0f, 1f - roomTopFadeHeight);
            trt.anchorMax = Vector2.one;
            trt.offsetMin = Vector2.zero;
            trt.offsetMax = Vector2.zero;
            trt.localScale = new Vector3(1f, -1f, 1f);     // the same fade, solid at the top
        }

        /// <summary>A colour with its saturation and brightness scaled, opaque.</summary>
        static Color Richer(Color c, float saturation, float brightness)
        {
            float h, sat, v;
            Color.RGBToHSV(c, out h, out sat, out v);
            var o = Color.HSVToRGB(h, Mathf.Clamp01(sat * saturation), Mathf.Clamp01(v * brightness));
            o.a = 1f;
            return o;
        }

        static Image Picture(RectTransform parent, string name, Sprite sprite, Vector2 size, Vector2 at, bool keepShape)
        {
            var img = UiFactory.Panel(parent, name, Color.white, sprite);
            img.type = Image.Type.Simple;
            img.preserveAspect = keepShape;
            img.raycastTarget = false;
            Place(img.rectTransform, size, at);
            return img;
        }

        static void Place(RectTransform rt, Vector2 size, Vector2 at)
        {
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = size;
            rt.anchoredPosition = at;
        }

        /// <summary>Not enough coins: the price wiggles and flashes red, then settles.</summary>
        void StepShake(float dt)
        {
            if (_shaking == null || _shakeAge > 0.6f) return;
            _shakeAge += dt;
            float k = Mathf.Clamp01(_shakeAge / 0.6f);
            _shaking.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(_shakeAge * 50f) * 6f * (1f - k));
            if (_shakingLabel != null) _shakingLabel.color = Color.Lerp(brokeColor, Color.white, k);
        }
    }
}
