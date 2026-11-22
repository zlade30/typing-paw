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
    ///
    /// The Keyboards tab swaps the shelf for the keyboard themes in the shop catalog, each
    /// card showing the theme's real keyboard, built as the game builds it; buying and choosing work the same way, and the
    /// chosen theme dresses the keyboard in the game.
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
        [Tooltip("Shaken along with the price when an animal cannot be afforded. Optional.")]
        [SerializeField] CoinCounter coinCounter;

        [System.Serializable]
        public class Tab
        {
            public Button button;
            public Sprite active;
            public Sprite inactive;
        }

        [Header("Tabs")]
        [Tooltip("Tapping it shows the animals.")]
        [SerializeField] Tab animalsTab = new Tab();
        [Tooltip("Tapping it shows the keyboards.")]
        [SerializeField] Tab keyboardsTab = new Tab();
        [Tooltip("Tapping it shows the power-up packs.")]
        [SerializeField] Tab powerUpsTab = new Tab();

        [Header("Keyboard cards")]
        [Tooltip("Keyboard cards across a page; as many rows as fit below each other.")]
        [SerializeField, Range(1, 3)] int keyboardColumns = 2;
        [SerializeField, Range(1, 5)] int maxKeyboardRows = 3;
        [Tooltip("The keyboard's size in the game, in canvas units. Each card builds the real " +
                 "keyboard at this size and shrinks it to fit, so it looks just as it will.")]
        [SerializeField] Vector2 keyboardSize = new Vector2(852f, 500f);
        [Tooltip("Border of a keyboard card not in use whose theme has no card colour (the original keyboard).")]
        [SerializeField] Color keyboardOutline = new Color(0.80f, 0.62f, 0.45f, 1f);

        [Header("Layout")]
        [Tooltip("Cards across and down a page.")]
        [SerializeField, Range(1, 4)] int columns = 2;
        [SerializeField, Range(1, 4)] int rows = 2;
        [Tooltip("A card's width as designed, and the shortest and tallest it may be. Its " +
                 "height follows the shape of the space, so on a tall phone the cards are tall; " +
                 "the whole card is then scaled to fill its share of the page.")]
        [SerializeField] float cardWidth = 320f;
        [SerializeField] float minCardHeight = 250f;
        [SerializeField] float maxCardHeight = 460f;
        [SerializeField] float gap = 16f;
        [Tooltip("How much of the space between the name and the price the animal fills. Above " +
                 "1 lets its ears reach the name band and its typewriter tuck behind the price.")]
        [SerializeField, Range(0.5f, 1.6f)] float animalFill = 0.95f;
        [Tooltip("Nudges the animal up (positive) or down, in card units.")]
        [SerializeField] float animalY = -6f;

        [Header("Card look")]
        [Tooltip("The card's tile, 9-sliced. Left empty, cards are a drawn keycap in the colours below.")]
        [SerializeField] Sprite cardTile;
        [Tooltip("How finely the tile's corners are drawn: higher makes them smaller.")]
        [SerializeField] float cardTileScale = 2.2f;
        [Tooltip("The tile's rim: where its white face starts, in from the left, bottom, " +
                 "right and top. An animal's room fills inside this.")]
        [SerializeField] Vector4 tileInset = new Vector4(7f, 12f, 7f, 7f);
        [Tooltip("The tile's tint on the card in use.")]
        [SerializeField] Color chosenTint = new Color(0.86f, 0.96f, 0.74f, 1f);

        [Header("Glass (animal and keyboard cards)")]
        [Tooltip("Draw the cards as glass: a see-through tile, a shine across the top and a bright rim.")]
        [SerializeField] bool glass = true;
        [Tooltip("How solid the tile is: 0 is clear, 1 is the plain white tile.")]
        [SerializeField, Range(0f, 1f)] float glassAlpha = 0.55f;
        [Tooltip("How bright the shine across the top is.")]
        [SerializeField, Range(0f, 1f)] float sheenStrength = 0.45f;
        [Tooltip("The bright line just inside the card's edge.")]
        [SerializeField] Color rimColor = new Color(1f, 1f, 1f, 0.85f);
        [Tooltip("How solid the band behind an animal's name is.")]
        [SerializeField, Range(0f, 1f)] float bandAlpha = 0.72f;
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
        [Tooltip("Height of the solid cream band across the top of the room, behind the name.")]
        [SerializeField] float nameBandHeight = 52f;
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
        Vector2 _card = new Vector2(320f, 250f);     // the card as built, before scaling
        Vector2 _cell;                               // each card's share of the page

        // The pill sits clear of the card's bottom edge and its lip.
        const float NameFromTop = 29f, PillFromBottom = 44f, PillHeight = 58f;
        const float PreviewInset = 12f, PreviewGap = 8f;

        enum Shelf { Animals, Keyboards, PowerUps }
        Shelf _shelf = Shelf.Animals;

        Vector2 _laidOutFor;
        RectTransform _shaking;
        TMP_Text _shakingLabel;
        float _shakeAge = 99f;

        void Start()
        {
            if (prevButton != null) prevButton.onClick.AddListener(delegate { Turn(-1); });
            if (nextButton != null) nextButton.onClick.AddListener(delegate { Turn(1); });
            if (animalsTab.button != null) animalsTab.button.onClick.AddListener(delegate { Show(Shelf.Animals); });
            if (keyboardsTab.button != null) keyboardsTab.button.onClick.AddListener(delegate { Show(Shelf.Keyboards); });
            if (powerUpsTab.button != null) powerUpsTab.button.onClick.AddListener(delegate { Show(Shelf.PowerUps); });
            Progress.Changed += Refresh;
            PaintTabs();
            Relayout();
        }

        void Show(Shelf shelf)
        {
            if (shelf == _shelf) return;
            _shelf = shelf;
            _page = 0;
            PaintTabs();
            Relayout();
        }

        /// <summary>The open tab shows its raised art, the others their resting art.</summary>
        void PaintTabs()
        {
            Paint(animalsTab, _shelf == Shelf.Animals);
            Paint(keyboardsTab, _shelf == Shelf.Keyboards);
            Paint(powerUpsTab, _shelf == Shelf.PowerUps);
        }

        static void Paint(Tab tab, bool open)
        {
            if (tab.button == null) return;
            var img = tab.button.targetGraphic as Image;
            var sprite = open ? tab.active : tab.inactive;
            if (img != null && sprite != null) img.sprite = sprite;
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

            if (_shelf == Shelf.Keyboards)
            {
                // Keyboard cards keep the picture's shape, so their height is set by their
                // width: fill the width, then fit as many rows as the height allows.
                _cols = Mathf.Max(1, keyboardColumns);
                float cellW = (size.x - gap * (_cols - 1)) / _cols;
                _card = new Vector2(cardWidth, KeyboardCardHeight());
                _scale = Mathf.Max(0.1f, cellW / _card.x);
                float rowH = _card.y * _scale;
                _rows = Mathf.Clamp(Mathf.FloorToInt((size.y + gap) / (rowH + gap)), 1, Mathf.Max(1, maxKeyboardRows));
                if (rowH > size.y) { _scale = Mathf.Max(0.1f, size.y / _card.y); rowH = size.y; }
                _perPage = _cols * _rows;
                _cell = new Vector2(_card.x * _scale, rowH);
                Refresh();
                return;
            }

            // A fixed grid: each card gets an equal share of the space. Its height follows
            // that share's shape, within bounds, then the card scales to fill it.
            _cols = Mathf.Max(1, columns);
            _rows = Mathf.Max(1, rows);
            _perPage = _cols * _rows;
            _cell = new Vector2((size.x - gap * (_cols - 1)) / _cols, (size.y - gap * (_rows - 1)) / _rows);
            float h = Mathf.Clamp(cardWidth * _cell.y / Mathf.Max(1f, _cell.x), minCardHeight, maxCardHeight);
            _card = new Vector2(cardWidth, h);
            // Power-up cards are drawn art, so they keep its shape rather than the space's.
            if (_shelf == Shelf.PowerUps) _card = new Vector2(cardWidth, cardWidth * PowerUpCardAspect);
            _scale = Mathf.Max(0.1f, Mathf.Min(_cell.x / _card.x, _cell.y / _card.y));
            Refresh();
        }

        /// <summary>Rebuilds the current page, the dots and the arrows from the catalog.</summary>
        void Refresh()
        {
            var catalog = AnimalCatalog.Load();
            var shop = ShopCatalog.Load();
            int count;
            if (_shelf == Shelf.Keyboards) count = shop != null && shop.keyboards != null ? shop.keyboards.Length : 0;
            else if (_shelf == Shelf.PowerUps) count = shop != null && shop.powerUps != null ? shop.powerUps.Length : 0;
            else count = catalog != null && catalog.animals != null ? catalog.animals.Length : 0;
            _pages = Mathf.Max(1, Mathf.CeilToInt(count / (float)_perPage));
            _page = Mathf.Clamp(_page, 0, _pages - 1);

            if (_grid != null) Destroy(_grid.gameObject);
            _grid = UiFactory.Rect((RectTransform)transform, "Cards");
            _grid.anchorMin = _grid.anchorMax = new Vector2(0.5f, 0.5f);
            _grid.sizeDelta = Vector2.zero;
            _shaking = null;

            float cw = _cell.x, ch = _cell.y;
            int first = _page * _perPage;
            int onPage = Mathf.Min(_perPage, count - first);
            // Centre the cards actually on this page, a short last page included.
            int usedRows = Mathf.Max(1, Mathf.CeilToInt(onPage / (float)_cols));
            float totalH = usedRows * ch + (usedRows - 1) * gap;
            var current = AnimalChoice.Current;
            var currentKeys = KeyboardChoice.Current;
            for (int k = 0; k < onPage; k++)
            {
                int col = k % _cols, row = k / _cols;
                int inRow = Mathf.Min(_cols, onPage - row * _cols);
                float rowW = inRow * cw + (inRow - 1) * gap;
                float x = -rowW * 0.5f + cw * 0.5f + col * (cw + gap);
                float y = totalH * 0.5f - ch * 0.5f - row * (ch + gap);
                if (_shelf == Shelf.PowerUps)
                {
                    var pack = shop.powerUps[first + k];
                    if (pack != null) PowerUpCard(pack, new Vector2(x, y));
                    continue;
                }
                if (_shelf == Shelf.Keyboards)
                {
                    var t = shop.keyboards[first + k];
                    if (t != null) KeyboardCard(t, t == currentKeys, new Vector2(x, y));
                    continue;
                }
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
            rt.sizeDelta = _card;
            rt.anchoredPosition = at;
            rt.localScale = new Vector3(_scale, _scale, 1f);

            var bg = CardBase(rt, chosen);

            // The soft colour behind the animal, then the animal (or a paw for now).
            if (a.room != null) Room(rt, a.room, BandColor(chosen));
            else
            {
                var blob = Picture(rt, "Glow", CardArt.SoftDisc(), new Vector2(_card.x - 30f, AnimalHeight() + 10f),
                                   new Vector2(0f, AnimalCentre()), false);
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
                Picture(rt, "Animal", a.happy, new Vector2(_card.x - 20f, AnimalHeight()), new Vector2(0f, AnimalCentre()), true);
            else
                Picture(rt, "Animal", CardArt.Paw(), new Vector2(90f, 90f), new Vector2(0f, AnimalCentre()), true).color = placeholderColor;
            GlassOver(rt);

            var nameRt = UiFactory.Rect(rt, "Name");
            Place(nameRt, new Vector2(240f, 44f), new Vector2(0f, _card.y * 0.5f - NameFromTop));
            var name = UiFactory.Label(nameRt, "Label", a.displayName, 32f, nameColor);
            name.fontStyle = FontStyles.Bold;
            name.textWrappingMode = TextWrappingModes.NoWrap;
            name.enableAutoSizing = true;
            name.fontSizeMax = 32f;
            name.fontSizeMin = 20f;

            // The pill: what tapping does.
            var pillAt = new Vector2(0f, -_card.y * 0.5f + PillFromBottom);
            var pillSize = new Vector2(220f, PillHeight);
            RectTransform pill;
            TMP_Text pillLabel;
            if (a.Placeholder) pill = Pill(rt, "Soon", soonTop, soonFace, soonLip, pillSize, pillAt, out pillLabel);
            else if (chosen) pill = Pill(rt, "Selected", pillTop, pillFace, pillLip, pillSize, pillAt, out pillLabel);
            else if (a.Owned) pill = Pill(rt, "Select", pillTop, pillFace, pillLip, pillSize, pillAt, out pillLabel);
            else pill = PricePill(rt, a.Price, pillSize, pillAt, out pillLabel);

            if (chosen)
                Picture(rt, "Check", CardArt.CheckBadge(), new Vector2(60f, 60f),
                        new Vector2(_card.x * 0.5f - 18f, _card.y * 0.5f - 14f), false);

            var btn = rt.gameObject.AddComponent<Button>();
            btn.targetGraphic = bg;
            var colors = btn.colors;
            colors.pressedColor = new Color(0.88f, 0.88f, 0.88f, 1f);
            btn.colors = colors;
            btn.navigation = new Navigation { mode = Navigation.Mode.None };
            var animal = a;
            btn.onClick.AddListener(delegate { Tapped(animal, pill, pillLabel); });
        }

        /// <summary>The open space between the name band and the price, on this card.</summary>
        float OpenTop() { return _card.y * 0.5f - nameBandHeight; }
        float OpenBottom() { return -_card.y * 0.5f + PillFromBottom + PillHeight * 0.5f; }

        float AnimalHeight()
        {
            return Mathf.Min(_card.x - 20f, (OpenTop() - OpenBottom()) * animalFill);
        }

        float AnimalCentre()
        {
            return (OpenTop() + OpenBottom()) * 0.5f + animalY;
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
                    if (coinCounter != null) coinCounter.Punch();
                    return;
                }
                Progress.Grant(Progress.AnimalKind, a.id);   // raises Changed, which refreshes
            }
            AnimalChoice.Set(a.id);
            Refresh();
        }

        // ------------------------------------------------------------------ a keyboard card

        float PreviewHeight() { return (cardWidth - 2f * PreviewInset) * keyboardSize.y / Mathf.Max(1f, keyboardSize.x); }

        /// <summary>The name band, the picture, then room for the price below it.</summary>
        float KeyboardCardHeight()
        {
            return nameBandHeight + PreviewGap + PreviewHeight() + PreviewGap + PillFromBottom + PillHeight * 0.5f;
        }

        void KeyboardCard(ShopCatalog.KeyboardTheme t, bool chosen, Vector2 at)
        {
            var rt = UiFactory.Rect(_grid, t.id);
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = _card;
            rt.anchoredPosition = at;
            rt.localScale = new Vector3(_scale, _scale, 1f);

            var bg = CardBase(rt, chosen);

            // The keyboard as it looks in the game, between the name and the price.
            var size = new Vector2(_card.x - 2f * PreviewInset, PreviewHeight());
            var centre = new Vector2(0f, _card.y * 0.5f - nameBandHeight - PreviewGap - size.y * 0.5f);
            GameKeyboard(rt, t, size, centre);
            GlassOver(rt);

            // Green on the one in use, as with the animals; else the theme's own colour.
            var edge = chosen ? chosenOutline
                     : t.cardColor.a > 0f ? Richer(t.cardColor, 1f, borderBrightness) : keyboardOutline;
            var ring = UiFactory.Panel(rt, "Outline", edge, UiFactory.RoundedRectOutline());
            ring.type = Image.Type.Sliced;
            ring.pixelsPerUnitMultiplier = 20f / 26f;
            ring.raycastTarget = false;
            var rrt = ring.rectTransform;
            rrt.anchorMin = Vector2.zero;
            rrt.anchorMax = Vector2.one;
            rrt.offsetMin = new Vector2(-3f, -3f);
            rrt.offsetMax = new Vector2(3f, 3f);

            var nameRt = UiFactory.Rect(rt, "Name");
            Place(nameRt, new Vector2(_card.x - 90f, 44f), new Vector2(0f, _card.y * 0.5f - NameFromTop));
            var name = UiFactory.Label(nameRt, "Label", string.IsNullOrEmpty(t.displayName) ? t.id : t.displayName, 32f, nameColor);
            name.fontStyle = FontStyles.Bold;
            name.textWrappingMode = TextWrappingModes.NoWrap;
            name.enableAutoSizing = true;
            name.fontSizeMax = 32f;
            name.fontSizeMin = 20f;

            var pillAt = new Vector2(0f, -_card.y * 0.5f + PillFromBottom);
            var pillSize = new Vector2(220f, PillHeight);
            RectTransform pill;
            TMP_Text pillLabel;
            if (chosen) pill = Pill(rt, "Selected", pillTop, pillFace, pillLip, pillSize, pillAt, out pillLabel);
            else if (t.Owned) pill = Pill(rt, "Select", pillTop, pillFace, pillLip, pillSize, pillAt, out pillLabel);
            else pill = PricePill(rt, t.Price, pillSize, pillAt, out pillLabel);

            if (chosen)
                Picture(rt, "Check", CardArt.CheckBadge(), new Vector2(60f, 60f),
                        new Vector2(_card.x * 0.5f - 18f, _card.y * 0.5f - 14f), false);

            var btn = rt.gameObject.AddComponent<Button>();
            btn.targetGraphic = bg;
            var colors = btn.colors;
            colors.pressedColor = new Color(0.88f, 0.88f, 0.88f, 1f);
            btn.colors = colors;
            btn.navigation = new Navigation { mode = Navigation.Mode.None };
            var theme = t;
            btn.onClick.AddListener(delegate { Tapped(theme, pill, pillLabel); });
        }

        void Tapped(ShopCatalog.KeyboardTheme t, RectTransform pill, TMP_Text label)
        {
            if (!t.Owned)
            {
                if (!Progress.Spend(t.Price))
                {
                    _shaking = pill;
                    _shakingLabel = label;
                    _shakeAge = 0f;
                    if (coinCounter != null) coinCounter.Punch();
                    return;
                }
                Progress.Grant(Progress.KeyboardKind, t.id);   // raises Changed, which refreshes
            }
            KeyboardChoice.Set(t.id);
            Refresh();
        }

        /// <summary>
        /// The theme's keyboard as the game builds it, frame, keys and all, at the game's
        /// size, shrunk to fit the card. Taps go through it to the card.
        /// </summary>
        void GameKeyboard(RectTransform card, ShopCatalog.KeyboardTheme t, Vector2 size, Vector2 at)
        {
            var holder = UiFactory.Rect(card, "Keyboard");
            Place(holder, keyboardSize, at);
            float s = Mathf.Min(size.x / Mathf.Max(1f, keyboardSize.x), size.y / Mathf.Max(1f, keyboardSize.y));
            holder.localScale = new Vector3(s, s, 1f);
            var group = holder.gameObject.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false;

            var panel = holder.gameObject.AddComponent<Image>();
            panel.raycastTarget = false;
            var keyboard = holder.gameObject.AddComponent<OnScreenKeyboard>();
            keyboard.Build(t);
        }

        // ------------------------------------------------------------------ a power-up card

        /// <summary>
        /// A pack of charges, drawn from its own card art: the themed card, its name on the
        /// ribbon, its icon with the pack size tagged beside it, what it does, and the price
        /// on the green button. Each pack's pieces are Resources/PowerUps/Cards/<name>Card,
        /// <name>Ribbon and <name>Icon (the key's icon when there is no card icon); the tag,
        /// button and coin are shared. Tapping buys it if there are coins enough; the
        /// charges go to the bank the game draws on.
        /// </summary>
        void PowerUpCard(ShopCatalog.PowerUpPack p, Vector2 at)
        {
            float w = _card.x, h = _card.y;
            var rt = UiFactory.Rect(_grid, p.powerUp);
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = _card;
            rt.anchoredPosition = at;
            rt.localScale = new Vector3(_scale, _scale, 1f);

            var bg = rt.gameObject.AddComponent<Image>();
            bg.sprite = Resources.Load<Sprite>(PowerUpCards + p.powerUp + "Card");
            if (bg.sprite == null) bg.sprite = KeyArt.KeyCap(cardTop, cardFace, cardLip, 6f, 26f);
            bg.type = bg.sprite.border.sqrMagnitude > 0f ? Image.Type.Sliced : Image.Type.Simple;
            bg.raycastTarget = true;

            // Measured off the design, as shares of the card down from its top.
            float Y(float fromTop) { return h * 0.5f - fromTop * h; }

            var ribbonSprite = Resources.Load<Sprite>(PowerUpCards + p.powerUp + "Ribbon");
            var ribbonAt = new Vector2(0f, Y(0.088f));
            if (ribbonSprite != null) Picture(rt, "Ribbon", ribbonSprite, new Vector2(w * 0.82f, h * 0.2f), ribbonAt, true);
            var nameAt = p.nameFromTop > 0f ? new Vector2(0f, Y(p.nameFromTop)) : ribbonAt + new Vector2(0f, 3f);
            var nameRt = UiFactory.Rect(rt, "Name");
            Place(nameRt, new Vector2(w * 0.52f, 46f), nameAt);
            var name = UiFactory.Label(nameRt, "Label", string.IsNullOrEmpty(p.displayName) ? p.powerUp : p.displayName, 36f, nameColor);
            name.fontStyle = FontStyles.Bold;
            name.textWrappingMode = TextWrappingModes.NoWrap;
            name.enableAutoSizing = true;
            name.fontSizeMax = 36f;
            name.fontSizeMin = 18f;

            var icon = p.iconInCard ? null : Resources.Load<Sprite>(PowerUpCards + p.powerUp + "Icon");
            if (icon == null && !p.iconInCard) icon = Resources.Load<Sprite>(PowerUpArt + p.powerUp);
            if (icon != null) Picture(rt, "Icon", icon, new Vector2(w * 0.5f, h * 0.38f), new Vector2(0f, Y(0.41f)), true);

            // The pack size, on a tag pointing at the icon.
            if (p.amount > 1)
            {
                var tagAt = new Vector2(w * 0.28f, Y(0.255f));
                var tagSprite = Resources.Load<Sprite>(PowerUpCards + "Tag");
                if (tagSprite != null) Picture(rt, "Tag", tagSprite, new Vector2(w * 0.27f, h * 0.15f), tagAt, true);
                var tagRt = UiFactory.Rect(rt, "Amount");
                Place(tagRt, new Vector2(w * 0.22f, h * 0.11f), tagAt + new Vector2(w * 0.014f, 1f));
                var tl = UiFactory.Label(tagRt, "Label", "\u00d7" + p.amount, 30f, nameColor);
                tl.fontStyle = FontStyles.Bold;
                tl.textWrappingMode = TextWrappingModes.NoWrap;
            }

            // What it does, in a darker shade of the card's own colour.
            if (!string.IsNullOrEmpty(p.blurb))
            {
                var bRt = UiFactory.Rect(rt, "Blurb");
                Place(bRt, new Vector2(w * 0.86f, h * 0.16f), new Vector2(0f, Y(0.68f)));
                var ink = p.cardColor.a > 0f ? Richer(p.cardColor, 1.6f, 0.32f) : nameColor;
                var b = UiFactory.Label(bRt, "Label", p.blurb, 23f, ink);
                b.fontStyle = FontStyles.Bold;
                b.textWrappingMode = TextWrappingModes.Normal;
                b.enableAutoSizing = true;
                b.fontSizeMax = 23f;
                b.fontSizeMin = 15f;
                b.lineSpacing = -10f;
            }

            // The price on the green button, the coin beside it.
            var pillSprite = Resources.Load<Sprite>(PowerUpCards + "Pill");
            var pillAt = new Vector2(0f, Y(0.86f));
            var pillSize = new Vector2(w * 0.66f, w * 0.66f * 120f / 428f);
            RectTransform pill;
            if (pillSprite != null)
            {
                var pi = Picture(rt, "Pill", pillSprite, pillSize, pillAt, true);
                pill = pi.rectTransform;
            }
            else pill = UiFactory.Rect(rt, "Pill");
            Place(pill, pillSize, pillAt);
            var price = UiFactory.Label(pill, "Label", Mathf.Max(0, p.price).ToString("N0"), 34f, Color.white);
            price.fontStyle = FontStyles.Bold;
            price.textWrappingMode = TextWrappingModes.NoWrap;
            price.outlineWidth = 0.16f;
            price.outlineColor = new Color(0.20f, 0.45f, 0.08f, 1f);
            float coin = pillSize.y * 0.78f, space = 8f;
            float textW = price.GetPreferredValues(price.text).x;
            float total = coin + space + textW;
            var prt = price.rectTransform;
            prt.anchorMin = prt.anchorMax = new Vector2(0.5f, 0.5f);
            prt.sizeDelta = new Vector2(textW + 6f, pillSize.y);
            prt.anchoredPosition = new Vector2(-total * 0.5f + coin + space + textW * 0.5f, 2f);
            var coinSprite = Resources.Load<Sprite>(PowerUpCards + "Coin");
            Picture(pill, "Coin", coinSprite != null ? coinSprite : CardArt.Coin(), new Vector2(coin, coin),
                    new Vector2(-total * 0.5f + coin * 0.5f, 1f), true);

            var btn = rt.gameObject.AddComponent<Button>();
            btn.targetGraphic = bg;
            var colors = btn.colors;
            colors.pressedColor = new Color(0.88f, 0.88f, 0.88f, 1f);
            btn.colors = colors;
            btn.navigation = new Navigation { mode = Navigation.Mode.None };
            var pack = p;
            var shakeLabel = price;
            btn.onClick.AddListener(delegate { Tapped(pack, pill, shakeLabel); });
        }

        const string PowerUpArt = "PowerUps/";
        const string PowerUpCards = "PowerUps/Cards/";
        // The card art's height over its width.
        const float PowerUpCardAspect = 435f / 370f;

        void Tapped(ShopCatalog.PowerUpPack p, RectTransform pill, TMP_Text label)
        {
            if (!Progress.Spend(Mathf.Max(0, p.price)))
            {
                _shaking = pill;
                _shakingLabel = label;
                _shakeAge = 0f;
                if (coinCounter != null) coinCounter.Punch();
                return;
            }
            // Raises Changed, which refreshes the page and its "You have".
            Progress.SetBanked(p.powerUp, Progress.Banked(p.powerUp) + Mathf.Max(1, p.amount));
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
        /// A card's base: the shop's tile, tinted green on the one in use, 9-sliced so its
        /// rounded corners keep their shape on a card of any height. Without the tile, the
        /// drawn keycap.
        /// </summary>
        Image CardBase(RectTransform card, bool chosen)
        {
            var bg = card.gameObject.AddComponent<Image>();
            if (cardTile != null)
            {
                bg.sprite = cardTile;
                var tint = chosen ? chosenTint : Color.white;
                if (glass) tint.a = glassAlpha;
                bg.color = tint;
                bg.pixelsPerUnitMultiplier = cardTileScale;
            }
            else
            {
                bg.sprite = chosen ? KeyArt.KeyCap(chosenTop, chosenFace, chosenLip, 6f, 26f)
                                   : KeyArt.KeyCap(cardTop, cardFace, cardLip, 6f, 26f);
            }
            bg.type = Image.Type.Sliced;
            bg.raycastTarget = true;
            return bg;
        }

        /// <summary>
        /// The glass over a card's picture: a shine across its top, clipped to the tile's
        /// shape, and a bright rim just inside its edge.
        /// </summary>
        void GlassOver(RectTransform card)
        {
            if (!glass || cardTile == null) return;
            var clip = UiFactory.Panel(card, "Glass", Color.white, cardTile);
            clip.type = Image.Type.Sliced;
            clip.pixelsPerUnitMultiplier = cardTileScale;
            clip.raycastTarget = false;
            var crt = clip.rectTransform;
            crt.anchorMin = Vector2.zero;
            crt.anchorMax = Vector2.one;
            crt.offsetMin = crt.offsetMax = Vector2.zero;
            clip.gameObject.AddComponent<Mask>().showMaskGraphic = false;

            var sheen = UiFactory.Panel(crt, "Sheen", new Color(1f, 1f, 1f, sheenStrength), CardArt.GlassSheen());
            sheen.type = Image.Type.Simple;
            sheen.raycastTarget = false;
            var srt = sheen.rectTransform;
            srt.anchorMin = Vector2.zero;
            srt.anchorMax = Vector2.one;
            srt.offsetMin = srt.offsetMax = Vector2.zero;

            var rim = UiFactory.Panel(card, "Rim", rimColor, UiFactory.RoundedRectOutline());
            rim.type = Image.Type.Sliced;
            rim.pixelsPerUnitMultiplier = 20f / 22f;
            rim.raycastTarget = false;
            var rrt = rim.rectTransform;
            rrt.anchorMin = Vector2.zero;
            rrt.anchorMax = Vector2.one;
            rrt.offsetMin = new Vector2(3f, 3f);
            rrt.offsetMax = new Vector2(-3f, -3f);
        }

        /// <summary>The solid band behind an animal's name: the card's own face colour.</summary>
        Color BandColor(bool chosen)
        {
            if (cardTile != null)
            {
                var c = chosen ? chosenTint : Color.white;
                if (glass) c.a = bandAlpha;
                return c;
            }
            return chosen ? chosenFace : cardFace;
        }

        /// <summary>How far in from the card's edges its open face starts: left, bottom, right, top.</summary>
        Vector4 WindowInset()
        {
            if (cardTile != null) return tileInset;
            float lip = KeyArt.FaceInset(6f);
            return new Vector4(5f, 5f + lip, 5f, 5f);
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
            var inset = WindowInset();   // left, bottom, right, top
            window.pixelsPerUnitMultiplier = cardTile != null ? 20f / 18f : 20f / 22f;
            window.raycastTarget = false;
            var wrt = window.rectTransform;
            wrt.anchorMin = Vector2.zero;
            wrt.anchorMax = Vector2.one;
            wrt.offsetMin = new Vector2(inset.x, inset.y);
            wrt.offsetMax = new Vector2(-inset.z, -inset.w);
            window.gameObject.AddComponent<Mask>().showMaskGraphic = false;

            // Cover the window, keeping the room's shape, showing the chosen band of it.
            Vector2 size = _card - new Vector2(inset.x + inset.z, inset.y + inset.w);
            float aspect = room.rect.width / Mathf.Max(1f, room.rect.height);
            Vector2 fill = size.x / size.y > aspect ? new Vector2(size.x, size.x / aspect)
                                                   : new Vector2(size.y * aspect, size.y);
            var img = Picture(wrt, "Picture", room, fill, Vector2.zero, false);
            img.rectTransform.anchoredPosition = new Vector2(0f, (roomFocus - 0.5f) * (fill.y - size.y));
            img.color = roomShade;

            // A solid band of the card's cream across the top, for the name to sit on.
            var band = UiFactory.Panel(wrt, "NameBand", fadeTo, UiFactory.SolidRect());
            band.type = Image.Type.Simple;
            band.raycastTarget = false;
            var trt = band.rectTransform;
            // Measured from the card's top edge; the window starts its inset below it.
            trt.anchorMin = new Vector2(0f, 1f);
            trt.anchorMax = Vector2.one;
            trt.offsetMin = new Vector2(0f, -(nameBandHeight - inset.w));
            trt.offsetMax = Vector2.zero;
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
