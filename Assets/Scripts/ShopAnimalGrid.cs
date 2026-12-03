using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PawType
{
    /// <summary>
    /// The shop's shelves of cards, a page at a time, filling the rect it sits on: the
    /// animals, the keyboard themes, the power-up packs and the deals, one tab each.
    ///
    /// Every card is built the same way, as the power-up cards were designed: a coloured
    /// card, the name on a ribbon across the top (paws at its ends for animals, keyboards
    /// for keyboards), the item in the middle
    /// and the price (or Select / Selected) on a green button. An animal's card is its room,
    /// framed in its own colour; a keyboard's is its theme's colour with the real
    /// keyboard on it; a power-up's is its own art. The page dots are rebuilt to the page
    /// count and the arrows step through the pages.
    ///
    /// Tapping an owned animal or keyboard chooses it; tapping one that is for sale buys
    /// it if there are coins enough, or shakes its price if not. Tapping a power-up buys a
    /// pack of its charges.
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
        [Tooltip("Shaken along with the price when something cannot be afforded. Optional.")]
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
        [Tooltip("Tapping it shows the deals.")]
        [SerializeField] Tab dealsTab = new Tab();

        [Header("Layout")]
        [Tooltip("Cards across and down a page.")]
        [SerializeField, Range(1, 4)] int columns = 2;
        [SerializeField, Range(1, 4)] int rows = 2;
        [Tooltip("A card's width as designed; its height keeps the card art's shape, and the " +
                 "whole card is scaled to fit its share of the page.")]
        [SerializeField] float cardWidth = 320f;
        [SerializeField] float gap = 16f;
        [Tooltip("The space an animal stands in, as shares of the card down from its top: from " +
                 "under the ribbon to the middle of the button, which its desk tucks behind.")]
        [SerializeField, Range(0f, 1f)] float animalTop = 0.15f;
        [SerializeField, Range(0f, 1f)] float animalBottom = 0.86f;
        [Tooltip("How much of that space the animal fills.")]
        [SerializeField, Range(0.5f, 1.6f)] float animalFill = 0.95f;
        [Tooltip("Nudges the animal up (positive) or down, in card units.")]
        [SerializeField] float animalY = -6f;
        [Tooltip("The keyboard's size in the game, in canvas units. Each keyboard card builds the " +
                 "real keyboard at this size and shrinks it to fit, so it looks just as it will.")]
        [SerializeField] Vector2 keyboardSize = new Vector2(852f, 500f);

        [Header("Card look")]
        [Tooltip("The card, grey: it takes each card's colour.")]
        [SerializeField] Sprite cardBody;
        [Tooltip("The white light over a keyboard's card: the shine inside the rim and the sparkles.")]
        [SerializeField] Sprite cardLight;
        [Tooltip("The ribbon an animal's name sits on, a paw at each end.")]
        [SerializeField] Sprite animalRibbon;
        [Tooltip("The ribbon a keyboard's name sits on, a keyboard at each end.")]
        [SerializeField] Sprite keyboardRibbon;
        [Tooltip("The ribbon a deal's name sits on, a box at each end.")]
        [SerializeField] Sprite dealRibbon;
        [Tooltip("An animal's card colour is its soft catalog colour made this much richer.")]
        [SerializeField, Range(1f, 5f)] float cardColourRichness = 2.6f;
        [Tooltip("The card colour of a keyboard theme that has none (the original keyboard).")]
        [SerializeField] Color plainKeyboardColour = new Color(0.86f, 0.64f, 0.42f, 1f);
        [Tooltip("The border round the card in use, beside its check mark.")]
        [SerializeField] Color chosenOutline = new Color(0.45f, 0.74f, 0.22f, 1f);
        [Tooltip("Where the card's face starts inside its rim, in card units: left, bottom, right, top.")]
        [SerializeField] Vector4 faceInset = new Vector4(8f, 12f, 8f, 8f);
        [Tooltip("The face's corner radius, in card units.")]
        [SerializeField] float faceRadius = 28f;
        [Tooltip("Which part of an animal's room the card shows, top (0) to bottom (1).")]
        [SerializeField, Range(0f, 1f)] float roomFocus = 0.55f;
        [Tooltip("Multiplied over the room: below white darkens it so the animal stands out.")]
        [SerializeField] Color roomShade = new Color(0.86f, 0.86f, 0.86f, 1f);
        [SerializeField] Color nameColor = new Color(0.36f, 0.22f, 0.12f, 1f);
        [Tooltip("How much a card's name arches with its ribbon: the arc's radius, in card units. " +
                 "Smaller bends more; 0 keeps it straight.")]
        [SerializeField] float nameArc = 560f;
        [Tooltip("Nudges a card's name up (positive) from the middle of its ribbon's band, in card units.")]
        [SerializeField] float nameLift = 2f;
        [Tooltip("A power-up card's description: its largest size ...")]
        [SerializeField] float blurbSize = 28f;
        [Tooltip("... and the plate behind it, so it reads over the card's art. Clear for none.")]
        [SerializeField] Color blurbPlate = new Color(1f, 0.97f, 0.90f, 0.78f);
        [Tooltip("A ribbon fits its name: the least its middle (between its ends) may be, in card units ...")]
        [SerializeField] float ribbonMinMiddle = 60f;
        [Tooltip("... the room either side of the name inside it ...")]
        [SerializeField] float ribbonPadding = 18f;
        [Tooltip("... and the widest it may be, as a share of the card's width.")]
        [SerializeField, Range(0.3f, 1f)] float ribbonMaxWidth = 0.92f;
        [Tooltip("A deal's contents: the space they pile into, as shares of the card's width and height ...")]
        [SerializeField] Vector2 dealArea = new Vector2(0.86f, 0.35f);
        [Tooltip("... its middle, as a share of the card's height down from the top ...")]
        [SerializeField, Range(0f, 1f)] float dealAreaFromTop = 0.415f;
        [Tooltip("... the back row's height (paw, keyboard) and the front row's (power-ups, coins), " +
                 "as shares of that space; together over 1 so the rows overlap ...")]
        [SerializeField, Range(0.2f, 1f)] float dealBackHeight = 0.64f;
        [SerializeField, Range(0.2f, 1f)] float dealFrontHeight = 0.50f;
        [Tooltip("... how much each picture tucks behind the next, as a share of its width ...")]
        [SerializeField, Range(0f, 0.8f)] float dealBackOverlap = 0.24f;
        [SerializeField, Range(0f, 0.8f)] float dealFrontOverlap = 0.36f;
        [Tooltip("... and how far they tilt, in degrees.")]
        [SerializeField] float dealTilt = 8f;
        [Tooltip("The Save Point's icon in a deal, drawn this much bigger than the rest: its " +
                 "crystal is small inside its leaves and stone.")]
        [SerializeField, Range(1f, 2f)] float dealSavePointGrow = 1.3f;
        [Tooltip("The green button, greyed this much for an animal still to come.")]
        [SerializeField] Color soonTint = new Color(0.78f, 0.78f, 0.78f, 1f);
        [SerializeField] Color placeholderColor = new Color(0.80f, 0.66f, 0.54f, 1f);
        [SerializeField] Color brokeColor = new Color(0.86f, 0.27f, 0.30f, 1f);

        [Header("Themes screen")]
        [Tooltip("On for the Themes screen: only what the player owns, to choose from, and " +
                 "the Power-ups tab becomes Keyboard Sounds (the Deals tab is hidden).")]
        [SerializeField] bool themesMode;
        [SerializeField] string soundsTabLabel = "Keyboard Sounds";
        [Tooltip("The Keyboard Sounds tab's note and word: on the open tab, and on a closed one.")]
        [SerializeField] Color soundsTabOpen = Color.white;
        [SerializeField] Color soundsTabClosed = new Color(0.55f, 0.27f, 0.09f, 1f);
        [Tooltip("The round button in the middle of a sound's card that plays it.")]
        [SerializeField] float playButtonSize = 150f;

        [Header("Free picks")]
        [Tooltip("The strip above the cards that says what to do while picking (and what was " +
                 "unlocked after): its height and its words' size, in the panel's units.")]
        [SerializeField] float bannerHeight = 120f;
        [SerializeField] float bannerTextSize = 44f;
        [SerializeField] Color bannerPlate = new Color(1f, 0.97f, 0.90f, 0.95f);
#pragma warning disable 0414
        [Tooltip("In the Unity editor only: tapping a real-money deal gives it as if bought, to " +
                 "try the flow before the stores are set up. Never in a build.")]
        [SerializeField] bool testPurchasesInEditor = true;

        [Header("Daily pick and preview")]
        [Tooltip("The Deals tab's daily pick, an animal or keyboard not owned yet: this share off its price.")]
        [SerializeField, Range(0f, 0.9f)] float dailyPickDiscount = 0.3f;
        [Tooltip("The plate over a price the player cannot afford yet, saying how many coins to go.")]
        [SerializeField] Color toGoPlate = new Color(1f, 0.97f, 0.90f, 0.92f);
        [Tooltip("How wide the big card is when an item is tapped to look at before buying.")]
        [SerializeField] float previewWidth = 520f;
        [Tooltip("The dark over the shop behind the big card.")]
        [SerializeField] Color previewDim = new Color(0f, 0f, 0f, 0.95f);
#pragma warning restore 0414

        const string PowerUpArt = "PowerUps/";
        const string PowerUpCards = "PowerUps/Cards/";
        const string DealArt = "Deals/";
        const string SavePointName = "SavePoint";
        // The card art's height over its width.
        const float CardAspect = 435f / 370f;

        RectTransform _grid;
        int _page, _pages = 1, _perPage = 1, _cols = 1, _rows = 1;
        float _scale = 1f;
        Vector2 _card = new Vector2(320f, 376f);     // the card as built, before scaling
        Vector2 _cell;                               // each card's share of the page

        enum Shelf { Animals, Keyboards, PowerUps, Deals, Sounds }
        Shelf _shelf = Shelf.Animals;

        Vector2 _laidOutFor;
        bool _picking;              // choosing a free animal or keyboard owed from a deal
        string _pickCandidate;      // tapped once while picking; tapped again to confirm
        string _note;               // said in the banner after picking, until the tab changes
        bool _refreshing;
        RectTransform _shaking;
        TMP_Text _shakingLabel;
        float _shakeAge = 99f;

        /// <summary>
        /// The header (Back, the title banner and the coins) moves down together below a
        /// notch or Dynamic Island, which the banner would otherwise touch.
        /// </summary>
        void ClearNotch()
        {
            var canvas = GetComponentInParent<Canvas>();
            if (canvas == null) return;
            var root = (RectTransform)canvas.rootCanvas.transform;
            SafeArea.Clear(root, 8f, root.Find("BackButton") as RectTransform,
                           root.Find("TitleBanner") as RectTransform, root.Find("Coins") as RectTransform);
        }

        void Start()
        {
            ClearNotch();
            if (prevButton != null) GameAudio.TapOn(prevButton);
            if (prevButton != null) prevButton.onClick.AddListener(delegate { Turn(-1); });
            if (nextButton != null) GameAudio.TapOn(nextButton);
            if (nextButton != null) nextButton.onClick.AddListener(delegate { Turn(1); });
            if (animalsTab.button != null) GameAudio.TapOn(animalsTab.button);
            if (animalsTab.button != null) animalsTab.button.onClick.AddListener(delegate { Show(Shelf.Animals); });
            if (keyboardsTab.button != null) GameAudio.TapOn(keyboardsTab.button);
            if (keyboardsTab.button != null) keyboardsTab.button.onClick.AddListener(delegate { Show(Shelf.Keyboards); });
            if (powerUpsTab.button != null) GameAudio.TapOn(powerUpsTab.button);
            if (powerUpsTab.button != null)
                powerUpsTab.button.onClick.AddListener(delegate { Show(themesMode ? Shelf.Sounds : Shelf.PowerUps); });
            if (dealsTab.button != null) GameAudio.TapOn(dealsTab.button);
            if (dealsTab.button != null) dealsTab.button.onClick.AddListener(delegate { Show(Shelf.Deals); });
            if (themesMode)
            {
                if (dealsTab.button != null) dealsTab.button.gameObject.SetActive(false);
                SoundsTabFace();
            }
            Progress.Changed += Refresh;
            Purchases.Changed += Refresh;
            PaintTabs();
            Relayout();
        }

        void Show(Shelf shelf)
        {
            // A free pick is owed: it is made before anything else.
            if (_picking) return;
            _note = null;
            if (shelf == _shelf) { Refresh(); return; }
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
            Paint(powerUpsTab, _shelf == Shelf.PowerUps || _shelf == Shelf.Sounds);
            Paint(dealsTab, _shelf == Shelf.Deals);
            bool open = _shelf == Shelf.Sounds;
            if (_soundsNote != null) _soundsNote.color = open ? soundsTabOpen : soundsTabClosed;
            if (_soundsWord != null) _soundsWord.color = open ? soundsTabOpen : soundsTabClosed;
        }

        Image _soundsNote;
        TMP_Text _soundsWord;

        /// <summary>
        /// The Keyboard Sounds tab: the blank tab art, with a music note where the others
        /// have their picture and the name on its band, coloured as the tab is open or not.
        /// </summary>
        void SoundsTabFace()
        {
            if (powerUpsTab.button == null) return;
            var tab = (RectTransform)powerUpsTab.button.transform;
            _soundsNote = UiFactory.Panel(tab, "Note", soundsTabClosed, PressShapes.MusicNote());
            _soundsNote.type = Image.Type.Simple;
            _soundsNote.preserveAspect = true;
            _soundsNote.raycastTarget = false;
            var n = _soundsNote.rectTransform;
            n.anchorMin = new Vector2(0.33f, 0.47f);
            n.anchorMax = new Vector2(0.67f, 0.86f);
            n.offsetMin = n.offsetMax = Vector2.zero;

            var band = UiFactory.Rect(tab, "Name");
            // The band's whole width: the name is longer than the other tabs'.
            band.anchorMin = new Vector2(0.15f, 0.28f);
            band.anchorMax = new Vector2(0.85f, 0.43f);
            band.offsetMin = band.offsetMax = Vector2.zero;
            _soundsWord = UiFactory.Label(band, "Label", soundsTabLabel, 30f, soundsTabClosed);
            _soundsWord.fontStyle = FontStyles.Bold;
            _soundsWord.textWrappingMode = TextWrappingModes.NoWrap;
            _soundsWord.enableAutoSizing = true;
            _soundsWord.fontSizeMax = 30f;
            _soundsWord.fontSizeMin = 8f;
            _soundsWord.raycastTarget = false;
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
            Purchases.Changed -= Refresh;
        }

        void LateUpdate()
        {
            // The panel is sized by its own component as the screen settles; follow it.
            var size = ((RectTransform)transform).rect.size;
            if ((size - _laidOutFor).sqrMagnitude > 1f) Relayout();
            StepShake(Time.unscaledDeltaTime);
            StepPreview(Time.unscaledDeltaTime);
            StepItem(Time.unscaledDeltaTime);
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

            // A fixed grid: each card gets an equal share of the space, and keeps the card
            // art's shape, scaled as large as its share allows.
            _cols = Mathf.Max(1, columns);
            _rows = Mathf.Max(1, rows);
            _perPage = _cols * _rows;
            _card = new Vector2(cardWidth, cardWidth * CardAspect);
            Refresh();
        }

        /// <summary>Rebuilds the current page, the dots and the arrows from the catalogs.</summary>
        void Refresh()
        {
            // Granting and spending raise Progress.Changed, which lands back here; the
            // rebuild already under way covers it.
            if (_refreshing) return;
            _refreshing = true;
            try { Rebuild(); }
            finally { _refreshing = false; }
        }

        void Rebuild()
        {
            var size = ((RectTransform)transform).rect.size;
            if (size.x < 10f || size.y < 10f) return;
            var catalog = AnimalCatalog.Load();
            var shop = ShopCatalog.Load();

            // A free pick owed from a deal takes over the shop until it is made.
            var pick = PickShelf();
            _picking = pick.HasValue;
            if (_picking && _shelf != pick.Value) { _shelf = pick.Value; _page = 0; _pickCandidate = null; }
            PaintTabs();

            var items = ShelfItems(catalog, shop);
            int count = items.Count;
            _pages = Mathf.Max(1, Mathf.CeilToInt(count / (float)_perPage));
            _page = Mathf.Clamp(_page, 0, _pages - 1);

            if (_grid != null) Destroy(_grid.gameObject);
            _grid = UiFactory.Rect((RectTransform)transform, "Cards");
            _grid.anchorMin = _grid.anchorMax = new Vector2(0.5f, 0.5f);
            _grid.sizeDelta = Vector2.zero;
            _shaking = null;

            // The banner, when there is something to say, takes a strip off the top.
            string say = BannerText();
            float top = string.IsNullOrEmpty(say) ? 0f : bannerHeight + gap;
            if (top > 0f) Banner(say, new Vector2(size.x, bannerHeight), new Vector2(0f, size.y * 0.5f - bannerHeight * 0.5f));
            _cell = new Vector2((size.x - gap * (_cols - 1)) / _cols, (size.y - top - gap * (_rows - 1)) / _rows);
            _scale = Mathf.Max(0.1f, Mathf.Min(_cell.x / _card.x, _cell.y / _card.y));

            float cw = _cell.x, ch = _cell.y;
            int first = _page * _perPage;
            int onPage = Mathf.Min(_perPage, count - first);
            // Empty places at the end of a page (before the coin packs' page) hold no card.
            while (onPage > 0 && items[first + onPage - 1] == null) onPage--;
            // Centre the cards actually on this page, a short last page included.
            int usedRows = Mathf.Max(1, Mathf.CeilToInt(onPage / (float)_cols));
            float totalH = usedRows * ch + (usedRows - 1) * gap;
            float midY = -top * 0.5f;
            var current = AnimalChoice.Current;
            var currentKeys = KeyboardChoice.Current;
            var currentSound = KeySoundChoice.Current;
            for (int k = 0; k < onPage; k++)
            {
                int col = k % _cols, row = k / _cols;
                int inRow = Mathf.Min(_cols, onPage - row * _cols);
                float rowW = inRow * cw + (inRow - 1) * gap;
                var at = new Vector2(-rowW * 0.5f + cw * 0.5f + col * (cw + gap),
                                     midY + totalH * 0.5f - ch * 0.5f - row * (ch + gap));
                var item = items[first + k];
                if (item == null) continue;
                if (item is KeySound) SoundCard((KeySound)item, (KeySound)item == currentSound, at, shop);
                else if (item is DailyPick)
                {
                    var p = (DailyPick)item;
                    if (p.Animal != null) AnimalCard(p.Animal, false, at, p.Price, p.Tag);
                    else KeyboardCard(p.Keyboard, false, at, p.Price, p.Tag);
                }
                else if (item is ShopCatalog.Deal) DealCard((ShopCatalog.Deal)item, at);
                else if (item is ShopCatalog.PowerUpPack) PowerUpCard((ShopCatalog.PowerUpPack)item, at);
                else if (item is ShopCatalog.KeyboardTheme)
                {
                    var t = (ShopCatalog.KeyboardTheme)item;
                    KeyboardCard(t, t == currentKeys, at);
                }
                else if (item is AnimalCatalog.Animal)
                {
                    var a = (AnimalCatalog.Animal)item;
                    AnimalCard(a, a == current, at);
                }
            }
            if (count == 0 && _shelf == Shelf.Deals)
                EmptyShelf(string.IsNullOrEmpty(Progress.PickToday) ? "New deals are on their way!"
                                                                    : "You got today's pick! A new one comes tomorrow.",
                           new Vector2(0f, midY));

            RefreshDots();
            if (prevButton != null) prevButton.interactable = _page > 0;
            if (nextButton != null) nextButton.interactable = _page < _pages - 1;
        }

        /// <summary>
        /// What the open shelf shows, in order. While picking, only what can be picked:
        /// the animals or keyboards not owned yet. Deals already bought are gone.
        /// </summary>
        System.Collections.Generic.List<object> ShelfItems(AnimalCatalog catalog, ShopCatalog shop)
        {
            var items = new System.Collections.Generic.List<object>();
            if (themesMode)
            {
                // The Themes screen: only what is owned, to choose from; the sounds are those
                // of the keyboards owned, each once, in the catalog's order.
                if (_shelf == Shelf.Sounds)
                {
                    if (shop != null && shop.keyboards != null)
                        foreach (var t in shop.keyboards)
                            if (t != null && t.Owned && !items.Contains(t.keySound)) items.Add(t.keySound);
                }
                else if (_shelf == Shelf.Keyboards)
                {
                    if (shop != null && shop.keyboards != null)
                        foreach (var t in shop.keyboards) if (t != null && t.Owned) items.Add(t);
                }
                else if (catalog != null && catalog.animals != null)
                {
                    foreach (var a in catalog.animals) if (a != null && a.Owned && !a.Placeholder) items.Add(a);
                }
                return items;
            }
            if (_shelf == Shelf.Keyboards)
            {
                if (shop != null && shop.keyboards != null)
                    foreach (var t in shop.keyboards)
                        if (t != null && !(_picking && t.Owned)) items.Add(t);
            }
            else if (_shelf == Shelf.PowerUps)
            {
                // With unlimited Save Points, a pack of them would buy nothing.
                if (shop != null && shop.powerUps != null)
                    foreach (var p in shop.powerUps)
                        if (p != null && !(p.powerUp == SavePointName && Progress.UnlimitedSavePoints)) items.Add(p);
            }
            else if (_shelf == Shelf.Deals)
            {
                var pick = TodaysPick(catalog, shop);
                if (pick != null) items.Add(pick);
                if (shop != null && shop.deals != null)
                    foreach (var d in shop.deals)
                        if (d != null && !DealOwned(d) && !(Progress.UnlimitedSavePoints && OnlySavePoints(d))) items.Add(d);
                // The coin packs too, the same ones as on the Get Coins card, on a page of
                // their own after the deals: empty places (null) fill out the deals' last page.
                if (shop != null && shop.coinPacks != null)
                {
                    bool any = false;
                    foreach (var p in shop.coinPacks) if (p != null) any = true;
                    if (any)
                    {
                        while (_perPage > 1 && items.Count % _perPage != 0) items.Add(null);
                        foreach (var p in shop.coinPacks) if (p != null) items.Add(p);
                    }
                }
            }
            else if (catalog != null && catalog.animals != null)
            {
                foreach (var a in catalog.animals)
                    if (a != null && !(_picking && (a.Owned || a.Placeholder))) items.Add(a);
            }
            return items;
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

        // ------------------------------------------------------------------ an animal card

        /// <summary>
        /// An animal's card. <paramref name="price"/>, when given, is what it costs here (the
        /// daily pick's discount), and <paramref name="tag"/> goes on its corner. A price the
        /// player cannot afford yet says how many coins to go; tapping an animal not owned
        /// shows it big, to look at before buying.
        /// </summary>
        void AnimalCard(AnimalCatalog.Animal a, bool chosen, Vector2 at, int price = -1, string tag = null)
        {
            var rt = NewCard(a.id, at);
            var bg = AnimalFace(rt, a);
            if (_picking) { PickButton(rt, bg, Progress.AnimalKind, a.id); return; }

            int cost = price >= 0 ? price : a.Price;
            TMP_Text label;
            RectTransform pill;
            if (a.Placeholder) pill = ArtPill(rt, "Soon", -1, soonTint, out label);
            else if (chosen) pill = ArtPill(rt, "Selected", -1, Color.white, out label);
            else if (a.Owned) pill = ArtPill(rt, "Select", -1, Color.white, out label);
            else { pill = ArtPill(rt, null, cost, Color.white, out label); ToGo(rt, cost); }
            if (tag != null) CornerTag(rt, tag);

            if (chosen) ChosenMarks(rt);
            var animal = a;
            Clickable(rt, bg, delegate { Tapped(animal, cost, tag); });
        }

        /// <summary>The animal's card face: its colour, its room, the animal and its name.</summary>
        Image AnimalFace(RectTransform rt, AnimalCatalog.Animal a)
        {
            // The animal's colour is the card's rim; its room fills the card inside it.
            var bg = ColouredCard(rt, Richer(a.cardColor, cardColourRichness, 1f), null);
            var face = RoomFill(rt, a.room);

            // The animal between the ribbon and the button, its desk tucked behind the button.
            float top = Y(animalTop), bottom = Y(animalBottom);
            float tall = (top - bottom) * animalFill;
            var mid = new Vector2(0f, (top + bottom) * 0.5f + animalY);
            if (!a.Placeholder)
                Picture(face, "Animal", a.happy, new Vector2(_card.x * 0.92f, tall), mid, true);
            else
                Picture(face, "Animal", CardArt.Paw(), new Vector2(90f, 90f), mid, true).color = placeholderColor;

            NameRibbon(rt, animalRibbon, a.displayName, 0.088f, 0f);
            return bg;
        }

        void Tapped(AnimalCatalog.Animal a, int cost, string tag)
        {
            if (a.Placeholder) return;
            if (!a.Owned) { ShowItem(a, null, cost, tag); return; }
            AnimalChoice.Set(a.id);
            Refresh();
        }

        /// <summary>
        /// The card's face, inside its rim, filled with the animal's room: cropped to cover
        /// it, darkened a little so the animal stands out. Returns the face, clipped to its
        /// rounded shape, to put the animal in.
        /// </summary>
        RectTransform RoomFill(RectTransform card, Sprite room)
        {
            var face = UiFactory.Panel(card, "Face", Color.white, UiFactory.RoundedRect());
            face.type = Image.Type.Sliced;
            face.pixelsPerUnitMultiplier = 20f / faceRadius;
            face.raycastTarget = false;
            var frt = face.rectTransform;
            frt.anchorMin = Vector2.zero;
            frt.anchorMax = Vector2.one;
            frt.offsetMin = new Vector2(faceInset.x, faceInset.y);
            frt.offsetMax = new Vector2(-faceInset.z, -faceInset.w);
            face.gameObject.AddComponent<Mask>().showMaskGraphic = room == null;
            if (room == null) { face.color = new Color(1f, 1f, 1f, 0.35f); return frt; }

            var size = _card - new Vector2(faceInset.x + faceInset.z, faceInset.y + faceInset.w);
            float aspect = room.rect.width / Mathf.Max(1f, room.rect.height);
            Vector2 fill = size.x / size.y > aspect ? new Vector2(size.x, size.x / aspect)
                                                   : new Vector2(size.y * aspect, size.y);
            var img = Picture(frt, "Room", room, fill, Vector2.zero, false);
            img.rectTransform.anchoredPosition = new Vector2(0f, (roomFocus - 0.5f) * (fill.y - size.y));
            img.color = roomShade;
            return frt;
        }

        // ------------------------------------------------------------------ a keyboard card

        /// <summary>A keyboard's card; <paramref name="price"/> and <paramref name="tag"/> as for an animal's.</summary>
        void KeyboardCard(ShopCatalog.KeyboardTheme t, bool chosen, Vector2 at, int price = -1, string tag = null)
        {
            var rt = NewCard(t.id, at);
            var bg = KeyboardFace(rt, t);
            if (_picking) { PickButton(rt, bg, Progress.KeyboardKind, t.id); return; }

            int cost = price >= 0 ? price : t.Price;
            TMP_Text label;
            RectTransform pill;
            if (chosen) pill = ArtPill(rt, "Selected", -1, Color.white, out label);
            else if (t.Owned) pill = ArtPill(rt, "Select", -1, Color.white, out label);
            else { pill = ArtPill(rt, null, cost, Color.white, out label); ToGo(rt, cost); }
            if (tag != null) CornerTag(rt, tag);

            if (chosen) ChosenMarks(rt);
            var theme = t;
            Clickable(rt, bg, delegate { Tapped(theme, cost, tag); });
        }

        /// <summary>The keyboard's card face: its colour and light, the keyboard as in the game, its name.</summary>
        Image KeyboardFace(RectTransform rt, ShopCatalog.KeyboardTheme t)
        {
            var colour = t.cardColor.a > 0f ? Richer(t.cardColor, 1f, 0.95f) : plainKeyboardColour;
            var bg = ColouredCard(rt, colour, cardLight);

            // The keyboard as it looks in the game, between the ribbon and the button.
            float width = _card.x * 0.88f;
            // As wide as it fits; a framed one, taller, may use the height up to the button.
            GameKeyboard(rt, t, new Vector2(width, _card.y * 0.56f),
                         new Vector2(0f, Y(0.46f)));

            NameRibbon(rt, keyboardRibbon, string.IsNullOrEmpty(t.displayName) ? t.id : t.displayName, 0.088f, 0f);
            return bg;
        }

        void Tapped(ShopCatalog.KeyboardTheme t, int cost, string tag)
        {
            if (!t.Owned) { ShowItem(null, t, cost, tag); return; }
            KeyboardChoice.Set(t.id);        // brings its own key sound with it
            if (themesMode) Preview(t.keySound);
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
            var group = holder.gameObject.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false;

            var panel = holder.gameObject.AddComponent<Image>();
            panel.raycastTarget = false;
            var keyboard = holder.gameObject.AddComponent<OnScreenKeyboard>();
            keyboard.Build(t);
            // Shrunk to fit as built: a framed keyboard comes out taller than the plain one.
            var built = holder.rect.size;
            float s = Mathf.Min(size.x / Mathf.Max(1f, built.x), size.y / Mathf.Max(1f, built.y));
            holder.localScale = new Vector3(s, s, 1f);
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
            var rt = NewCard(p.powerUp, at);
            var bg = PowerUpFace(rt, p);
            TMP_Text label;
            ArtPill(rt, null, Mathf.Max(0, p.price), Color.white, out label);
            var pack = p;
            Clickable(rt, bg, delegate { ShowPowerUp(pack, false); });
        }

        /// <summary>A power-up's card face: its art, name, pack size and blurb, without the price.</summary>
        Image PowerUpFace(RectTransform rt, ShopCatalog.PowerUpPack p)
        {
            float w = _card.x, h = _card.y;
            var bg = rt.gameObject.AddComponent<Image>();
            bg.sprite = Resources.Load<Sprite>(PowerUpCards + p.powerUp + "Card");
            if (bg.sprite == null) bg = ColouredCard(rt, p.cardColor.a > 0f ? p.cardColor : plainKeyboardColour, cardLight);
            bg.raycastTarget = true;

            NameRibbon(rt, Resources.Load<Sprite>(PowerUpCards + p.powerUp + "Ribbon"),
                       PackName(p), 0.088f, p.nameFromTop);

            var icon = p.iconInCard ? null : Resources.Load<Sprite>(PowerUpCards + p.powerUp + "Icon");
            if (icon == null && !p.iconInCard) icon = Resources.Load<Sprite>(PowerUpArt + p.powerUp);
            if (icon != null) Picture(rt, "Icon", icon, new Vector2(w * 0.5f, h * 0.38f), new Vector2(0f, Y(0.41f)), true);

            // The pack size, on a tag pointing at the icon.
            if (p.amount > 1) CornerTag(rt, "\u00d7" + p.amount);

            Blurb(rt, p.blurb, p.cardColor);
            return bg;
        }

        static string PackName(ShopCatalog.PowerUpPack p)
        {
            return string.IsNullOrEmpty(p.displayName) ? p.powerUp : p.displayName;
        }

        /// <summary>
        /// A power-up tapped: its card big over the shop, as an animal's is, with Buy and its
        /// price, how many the player has, and an X. Buying keeps it open: the count goes up
        /// with a pop and "+5" rises over the card, so it is plain the coins bought something,
        /// and another pack is one more tap.
        /// </summary>
        void ShowPowerUp(ShopCatalog.PowerUpPack p, bool justBought)
        {
            RectTransform drt;
            float cardY, cardH;
            var card = PreviewCard(p.powerUp, out drt, out cardY, out cardH);
            if (card == null) return;
            var bg = PowerUpFace(card, p);
            bg.raycastTarget = true;   // a tap on the card itself does not close it

            int cost = Mathf.Max(0, p.price);
            int need = cost - Progress.Coins;
            var pillSize = new Vector2(_card.x * 0.66f, _card.x * 0.66f * 120f / 428f);
            var pack = p;
            Button buy;
            if (need <= 0)
                buy = UiFactory.PillButton(card, "Buy", UiFactory.Pill.Green, pillSize,
                                           cost.ToString("N0"), PowerUpCards + "Coin", delegate { BuyPowerUp(pack); });
            else
            {
                buy = UiFactory.PillButton(card, "Buy", UiFactory.Pill.Sand, pillSize,
                                           need.ToString("N0") + " more coins", PowerUpCards + "Coin", null);
                buy.interactable = false;
            }
            Place((RectTransform)buy.transform, pillSize, new Vector2(0f, Y(0.86f)));

            // How many the player has, on a plate under the card.
            float haveY = cardY - cardH * 0.5f - 52f;
            var plate = UiFactory.Panel(drt, "Have", bannerPlate, UiFactory.RoundedRect());
            plate.type = Image.Type.Sliced;
            plate.pixelsPerUnitMultiplier = 20f / 28f;
            plate.raycastTarget = false;
            Place(plate.rectTransform, new Vector2(previewWidth * 0.62f, 64f), new Vector2(0f, haveY));
            // The four power-ups also come free, a few each game, on top of these; Save
            // Points do not.
            string have = "You have " + Progress.Banked(p.powerUp).ToString("N0") +
                          (p.powerUp == SavePointName ? "" : " extra");
            _haveLabel = UiFactory.Label(plate.rectTransform, "Label", have, 32f, nameColor);
            _haveLabel.fontStyle = FontStyles.Bold;
            _haveLabel.textWrappingMode = TextWrappingModes.NoWrap;
            _havePlate = plate.rectTransform;

            PreviewClose(drt, haveY - 32f - 58f);
            if (!justBought) _itemAge = 0f;

            _boughtAge = 99f;
            if (justBought)
            {
                _itemAge = 99f;   // the card stays put; the count and the "+5" do the moving
                _boughtAge = 0f;
                var plus = UiFactory.Label(drt, "Plus", "+" + Mathf.Max(1, p.amount) + " " + PackName(p), 54f, Color.white);
                plus.fontStyle = FontStyles.Bold;
                plus.textWrappingMode = TextWrappingModes.NoWrap;
                plus.outlineWidth = 0.25f;
                plus.outlineColor = new Color32(90, 55, 25, 255);
                plus.raycastTarget = false;
                _plus = plus.rectTransform;
                Place(_plus, new Vector2(previewWidth, 80f), new Vector2(0f, cardY + cardH * 0.5f + 10f));
                _plusY = cardY + cardH * 0.5f + 10f;
            }
            StepItem(0f);
        }

        void BuyPowerUp(ShopCatalog.PowerUpPack p)
        {
            if (!Progress.Spend(Mathf.Max(0, p.price)))
            {
                GameAudio.Play(Sfx.Denied);
                if (coinCounter != null) coinCounter.Punch();
                return;
            }
            GameAudio.Play(Sfx.Coin);
            Progress.SetBanked(p.powerUp, Progress.Banked(p.powerUp) + Mathf.Max(1, p.amount));
            ShowPowerUp(p, true);
        }

        // ------------------------------------------------------------------ a deal card

        /// <summary>
        /// A deal: its colour's card, its name on the box ribbon, what's in it (its animals,
        /// keyboards, power-ups or coins, up to four of them), how much it saves, what it
        /// is in words, and its price. Paid in coins it can be bought now; paid with real
        /// money it buys through the store at the store's price once one is connected
        /// (<see cref="Purchases"/>), and shows its price greyed and SOON until then.
        /// </summary>
        void DealCard(ShopCatalog.Deal d, Vector2 at)
        {
            var rt = NewCard(d.id, at);
            var bg = ColouredCard(rt, d.cardColor, cardLight);
            NameRibbon(rt, dealRibbon, string.IsNullOrEmpty(d.displayName) ? d.id : d.displayName, 0.088f, 0f);
            DealContents(rt, d);

            bool owned = DealOwned(d);
            bool money = d.payment == ShopCatalog.Payment.RealMoney;
            // Real money is SOON until a store is connected; then the store's own price.
            bool store = money && Purchases.Connected;
            if (money && !store && !owned) CornerTag(rt, "SOON");
            else if (!owned && d.price > 0)
            {
                int value = DealValue(d);
                if (value > d.price)
                    CornerTag(rt, "-" + Mathf.RoundToInt(100f * (value - d.price) / value) + "%");
            }
            Blurb(rt, d.blurb, d.cardColor);

            TMP_Text label;
            RectTransform pill;
            if (owned) pill = ArtPill(rt, "Owned", -1, soonTint, out label);
            else if (store) pill = ArtPill(rt, Purchases.Price(d), -1, Color.white, out label);
            else if (money) pill = ArtPill(rt, string.IsNullOrEmpty(d.priceLabel) ? "Soon" : d.priceLabel, -1, soonTint, out label);
            else pill = ArtPill(rt, null, Mathf.Max(0, d.price), Color.white, out label);

            var deal = d;
            Clickable(rt, bg, delegate { Tapped(deal, pill, label); });
        }

        /// <summary>
        /// What's in a deal, drawn in the middle of its card as one snug pile: a paw for
        /// its animals and a keyboard for its keyboards along the back, overlapping, and
        /// its power-ups and coins in a tilted row overlapping each other in front of them.
        /// "NO ADS" stands in the back row for ad removal.
        /// </summary>
        void DealContents(RectTransform card, ShopCatalog.Deal d)
        {
            float w = _card.x, h = _card.y;
            var area = new Vector2(w * dealArea.x, h * dealArea.y);
            var centre = new Vector2(0f, Y(dealAreaFromTop));
            // A deal's own picture, when there is one (Resources/Deals/(id)Icon), stands for
            // all of it.
            var own = Resources.Load<Sprite>(DealArt + d.id + "Icon");
            if (own != null) { Picture(card, "DealIcon", own, area, centre, true); return; }

            var back = new System.Collections.Generic.List<Sprite>();
            var front = new System.Collections.Generic.List<Sprite>();
            if ((d.animals != null && d.animals.Length > 0) || d.animalPicks > 0)
                Add(back, Resources.Load<Sprite>(DealArt + "DealPaw"));
            if ((d.keyboards != null && d.keyboards.Length > 0) || d.keyboardPicks > 0)
                Add(back, Resources.Load<Sprite>(DealArt + "DealKeys"));
            if (d.unlimitedSavePoints)
            {
                var crystal = Resources.Load<Sprite>(PowerUpCards + SavePointName + "Icon");
                Add(back, crystal != null ? crystal : Resources.Load<Sprite>(PowerUpArt + SavePointName));
            }
            if (d.powerUps != null)
                foreach (var c in d.powerUps)
                {
                    if (c == null || c.amount <= 0) continue;
                    var icon = Resources.Load<Sprite>(PowerUpCards + c.powerUp + "Icon");
                    if (icon == null) icon = Resources.Load<Sprite>(PowerUpArt + c.powerUp);
                    Add(front, icon);
                }
            if (d.coins > 0 || d.doubleCoins)
            {
                var coin = Resources.Load<Sprite>(PowerUpCards + "Coin");
                Add(front, coin != null ? coin : CardArt.Coin());
            }
            // Words that stand in the back row: NO ADS for ad removal, x2 for Double Coins.
            string word = d.removesAds ? "NO\nADS" : d.doubleCoins ? "\u00d72" : null;
            bool noAds = word != null;
            if (back.Count == 0 && front.Count == 0 && !noAds) return;

            bool both = (back.Count > 0 || noAds) && front.Count > 0;
            float backH = area.y * (both ? dealBackHeight : 0.85f);
            float frontH = area.y * (both ? dealFrontHeight : 0.7f);
            float backY = both ? centre.y + (area.y - backH) * 0.5f : centre.y;
            float frontY = both ? centre.y - (area.y - frontH) * 0.5f : centre.y;

            // The back row: side by side, each tucked a little behind the next.
            if (back.Count > 0 || noAds)
            {
                var widths = new System.Collections.Generic.List<float>();
                foreach (var sp in back) widths.Add(backH * Aspect(sp));
                if (noAds) widths.Add(backH * 1.3f);
                float scale = Fit(widths, dealBackOverlap, area.x);
                float total = Row(widths, dealBackOverlap) * scale;
                float x = -total * 0.5f;
                for (int i = 0; i < widths.Count; i++)
                {
                    float wi = widths[i] * scale;
                    var at = new Vector2(x + wi * 0.5f, backY);
                    if (i < back.Count)
                        Tilt(Picture(card, "DealBack", back[i], new Vector2(wi, backH * scale), at, true).rectTransform,
                             i == 0 ? -dealTilt : dealTilt);
                    else WordLabel(card, d, word, new Vector2(wi, backH * scale), at);
                    x += wi * (1f - dealBackOverlap);
                }
            }

            // The front row: a fan of small icons, each overlapping the one before.
            if (front.Count > 0)
            {
                var widths = new System.Collections.Generic.List<float>();
                foreach (var sp in front) widths.Add(frontH * Aspect(sp));
                float scale = Fit(widths, dealFrontOverlap, area.x);
                float total = Row(widths, dealFrontOverlap) * scale;
                float x = -total * 0.5f;
                for (int i = 0; i < front.Count; i++)
                {
                    float wi = widths[i] * scale;
                    // A gentle arc, the middle ones a touch higher, alternately tilted.
                    float t = front.Count > 1 ? (float)i / (front.Count - 1) * 2f - 1f : 0f;
                    var at = new Vector2(x + wi * 0.5f, frontY + (1f - t * t) * frontH * 0.08f);
                    // The Save Point's picture is mostly leaves and stone around a small
                    // crystal, so it is drawn bigger to read as clearly as the rest; its
                    // foot stays on the row.
                    float grow = front[i].name.StartsWith(SavePointName) ? dealSavePointGrow : 1f;
                    var size = new Vector2(wi, frontH * scale) * grow;
                    at.y += (grow - 1f) * frontH * scale * 0.5f;
                    var img = Picture(card, "DealFront", front[i], size, at, true);
                    Tilt(img.rectTransform, (i % 2 == 0 ? -1f : 1f) * dealTilt * 0.8f + t * dealTilt * 0.6f);
                    x += wi * (1f - dealFrontOverlap);
                }
            }
        }

        static void Add(System.Collections.Generic.List<Sprite> list, Sprite s) { if (s != null) list.Add(s); }

        static float Aspect(Sprite s) { return s.rect.height > 0f ? s.rect.width / s.rect.height : 1f; }

        /// <summary>How wide a row of overlapping pictures is.</summary>
        static float Row(System.Collections.Generic.List<float> widths, float overlap)
        {
            float total = 0f;
            for (int i = 0; i < widths.Count; i++) total += i == widths.Count - 1 ? widths[i] : widths[i] * (1f - overlap);
            return total;
        }

        /// <summary>The shrink a row needs to fit across the card, or 1 if it fits.</summary>
        static float Fit(System.Collections.Generic.List<float> widths, float overlap, float room)
        {
            float total = Row(widths, overlap);
            return total > room ? room / total : 1f;
        }

        static void Tilt(RectTransform rt, float degrees) { rt.localRotation = Quaternion.Euler(0f, 0f, degrees); }

        void WordLabel(RectTransform card, ShopCatalog.Deal d, string text, Vector2 size, Vector2 at)
        {
            var rt = UiFactory.Rect(card, "DealWord");
            Place(rt, size, at);
            var l = UiFactory.Label(rt, "Label", text, text.Length <= 2 ? 96f : 54f, Color.white);
            // On its own lines only (NO\nADS), never wrapped; smaller if its box is narrow.
            l.textWrappingMode = TextWrappingModes.NoWrap;
            UiFactory.ShrinkToFit(l, 24f);
            l.fontStyle = FontStyles.Bold;
            l.lineSpacing = -20f;
            l.outlineWidth = 0.2f;
            l.outlineColor = Richer(d.cardColor, 1.6f, 0.35f);
        }

        /// <summary>
        /// A coin deal is owned once bought if it can be bought only once, or when all it
        /// gives is owned already: its unlocks (unlimited Save Points, Double Coins), its
        /// animals and its keyboards. One that gives anything used up is never owned.
        /// </summary>
        /// <summary>A deal that can be had once, and this player has.</summary>
        public static bool Owns(ShopCatalog.Deal d)
        {
            return d != null && d.oncePerPlayer && Progress.Owns(DealKind, d.id);
        }

        static bool DealOwned(ShopCatalog.Deal d)
        {
            if (d.oncePerPlayer && Progress.Owns(DealKind, d.id)) return true;
            bool unlocks = d.unlimitedSavePoints || d.doubleCoins;
            if ((d.unlimitedSavePoints && !Progress.UnlimitedSavePoints) || (d.doubleCoins && !Progress.DoubleCoins)) return false;
            // A deal of nothing but picks is done with once there is nothing left to pick.
            bool hasPowerUps = d.powerUps != null && d.powerUps.Length > 0;
            bool onlyPicks = (d.animalPicks > 0 || d.keyboardPicks > 0) && d.coins <= 0 && !d.removesAds &&
                             !hasPowerUps && !unlocks && (d.animals == null || d.animals.Length == 0) &&
                             (d.keyboards == null || d.keyboards.Length == 0);
            if (onlyPicks)
                return (d.animalPicks <= 0 || !AnyToPick(Shelf.Animals)) &&
                       (d.keyboardPicks <= 0 || !AnyToPick(Shelf.Keyboards));
            bool consumable = d.coins > 0 || d.removesAds || d.animalPicks > 0 || d.keyboardPicks > 0 || hasPowerUps;
            if (consumable) return false;
            var animals = AnimalCatalog.Load();
            var shop = ShopCatalog.Load();
            bool any = false;
            if (d.animals != null)
                foreach (var id in d.animals)
                {
                    var a = animals != null ? animals.Find(id) : null;
                    if (a == null) continue;
                    any = true;
                    if (!a.Owned) return false;
                }
            if (d.keyboards != null)
                foreach (var id in d.keyboards)
                {
                    var t = shop != null ? shop.FindKeyboard(id) : null;
                    if (t == null) continue;
                    any = true;
                    if (!t.Owned) return false;
                }
            return any || unlocks;
        }

        /// <summary>Whether all a deal gives is Save Points (no use once they are unlimited).</summary>
        static bool OnlySavePoints(ShopCatalog.Deal d)
        {
            if (d.powerUps == null || d.powerUps.Length == 0) return false;
            foreach (var c in d.powerUps) if (c != null && c.amount > 0 && c.powerUp != SavePointName) return false;
            return d.coins <= 0 && !d.unlimitedSavePoints && !d.doubleCoins && !d.removesAds &&
                   (d.animals == null || d.animals.Length == 0) && (d.keyboards == null || d.keyboards.Length == 0) &&
                   d.animalPicks <= 0 && d.keyboardPicks <= 0;
        }

        /// <summary>What a deal's contents cost bought one by one, in coins.</summary>
        static int DealValue(ShopCatalog.Deal d)
        {
            var animals = AnimalCatalog.Load();
            var shop = ShopCatalog.Load();
            float value = d.coins + (d.animalPicks + d.keyboardPicks) * (shop != null ? shop.pickCoins : 0);
            if (d.animals != null && animals != null)
                foreach (var id in d.animals) { var a = animals.Find(id); if (a != null) value += a.Price; }
            if (d.keyboards != null && shop != null)
                foreach (var id in d.keyboards) { var t = shop.FindKeyboard(id); if (t != null) value += t.Price; }
            if (d.powerUps != null && shop != null && shop.powerUps != null)
                foreach (var c in d.powerUps)
                    foreach (var pack in shop.powerUps)
                        if (pack != null && c != null && pack.powerUp == c.powerUp && pack.amount > 0)
                        {
                            value += (float)pack.price / pack.amount * c.amount;
                            break;
                        }
            return Mathf.RoundToInt(value);
        }

        void Tapped(ShopCatalog.Deal d, RectTransform pill, TMP_Text label)
        {
            if (DealOwned(d)) return;
            if (d.payment == ShopCatalog.Payment.RealMoney)
            {
#if UNITY_EDITOR
                // No store in the editor: give it as if bought, to try the flow.
                if (testPurchasesInEditor)
                {
                    Debug.Log("Shop: test purchase in the editor, nothing charged: " + d.id);
                    GiveDeal(d);
                    return;
                }
#endif
                if (Purchases.Connected)
                {
                    // The store takes it from here; what the deal holds is given before the
                    // answer comes back.
                    if (Purchases.Buying) return;
                    Purchases.Buy(d, delegate (Purchases.BuyResult result)
                    {
                        if (this == null) return;
                        if (result == Purchases.BuyResult.Bought)
                        {
                            GameAudio.Play(Sfx.SavePoint);
                            _note = null;
                            Refresh();
                        }
                        else if (result == Purchases.BuyResult.Failed)
                        {
                            GameAudio.Play(Sfx.Denied);
                            _shaking = pill; _shakingLabel = null; _shakeAge = 0f;
                        }
                    });
                    return;
                }
                // No store yet: the price only shakes.
                _shaking = pill; _shakingLabel = null; _shakeAge = 0f;
                return;
            }
            if (!Progress.Spend(Mathf.Max(0, d.price))) { Broke(pill, label); GameAudio.Play(Sfx.Denied); return; }
            GiveDeal(d);
        }

        /// <summary>
        /// Everything in a deal, once paid for: its animals and keyboards, its power-up
        /// charges and coins, and its free picks, owed until made. Then the shop opens on
        /// the first pick.
        /// </summary>
        void GiveDeal(ShopCatalog.Deal d)
        {
            GameAudio.Play(Sfx.SavePoint);
            Grant(d);
            _note = null;
            Refresh();
        }

        /// <summary>
        /// What a deal gives, without the shop's sound or refresh: for a purchase, and for
        /// one the store restores (<see cref="Purchases"/>).
        /// </summary>
        public static void Grant(ShopCatalog.Deal d)
        {
            if (d == null) return;
            if (d.animals != null)
                foreach (var id in d.animals) if (!Progress.Owns(Progress.AnimalKind, id)) Progress.Grant(Progress.AnimalKind, id);
            if (d.keyboards != null)
                foreach (var id in d.keyboards) if (!Progress.Owns(Progress.KeyboardKind, id)) Progress.Grant(Progress.KeyboardKind, id);
            if (d.powerUps != null)
                foreach (var c in d.powerUps)
                    if (c != null && c.amount > 0) Progress.SetBanked(c.powerUp, Progress.Banked(c.powerUp) + c.amount);
            if (d.coins > 0) Progress.AddCoins(d.coins);
            if (d.unlimitedSavePoints) Progress.SetUnlimitedSavePoints(true);
            if (d.doubleCoins) Progress.SetDoubleCoins(true);
            if (d.animalPicks > 0) Progress.SetPicksOwed(Progress.AnimalKind, Progress.PicksOwed(Progress.AnimalKind) + d.animalPicks);
            if (d.keyboardPicks > 0) Progress.SetPicksOwed(Progress.KeyboardKind, Progress.PicksOwed(Progress.KeyboardKind) + d.keyboardPicks);
            if (d.oncePerPlayer) Progress.Grant(DealKind, d.id);
        }

        // ------------------------------------------------------------------ free picks

        /// <summary>
        /// The shelf to pick from, if a free pick is owed: animals first, then keyboards.
        /// A pick owed when there is nothing left to pick turns into coins.
        /// </summary>
        Shelf? PickShelf()
        {
            // Free picks are made in the shop, not on the Themes screen.
            if (themesMode) return null;
            var shop = ShopCatalog.Load();
            int coins = shop != null ? Mathf.Max(0, shop.pickCoins) : 0;
            if (Progress.PicksOwed(Progress.AnimalKind) > 0)
            {
                if (AnyToPick(Shelf.Animals)) return Shelf.Animals;
                PicksToCoins(Progress.AnimalKind, coins, "animal");
            }
            if (Progress.PicksOwed(Progress.KeyboardKind) > 0)
            {
                if (AnyToPick(Shelf.Keyboards)) return Shelf.Keyboards;
                PicksToCoins(Progress.KeyboardKind, coins, "keyboard");
            }
            return null;
        }

        static bool AnyToPick(Shelf shelf)
        {
            if (shelf == Shelf.Animals)
            {
                var catalog = AnimalCatalog.Load();
                if (catalog == null || catalog.animals == null) return false;
                foreach (var a in catalog.animals) if (a != null && !a.Placeholder && !a.Owned) return true;
                return false;
            }
            var shop = ShopCatalog.Load();
            if (shop == null || shop.keyboards == null) return false;
            foreach (var t in shop.keyboards) if (t != null && !t.Owned) return true;
            return false;
        }

        void PicksToCoins(string kind, int each, string what)
        {
            int owed = Progress.PicksOwed(kind);
            Progress.SetPicksOwed(kind, 0);
            Progress.AddCoins(owed * each);
            _note = "You have every " + what + ", so here are " + (owed * each).ToString("N0") + " coins instead!";
        }

        /// <summary>
        /// The button on a card that can be picked: Pick, then Confirm once tapped (the
        /// card ringed), so one stray tap doesn't decide it.
        /// </summary>
        void PickButton(RectTransform card, Image bg, string kind, string id)
        {
            bool chosen = _pickCandidate == id;
            TMP_Text label;
            ArtPill(card, chosen ? "Confirm" : "Pick", -1, Color.white, out label);
            CornerTag(card, "FREE");
            if (chosen) ChosenMarks(card);
            Clickable(card, bg, delegate { Picked(kind, id); });
        }

        void Picked(string kind, string id)
        {
            if (_pickCandidate != id) { _pickCandidate = id; Refresh(); return; }
            _pickCandidate = null;
            int owed = Progress.PicksOwed(kind);
            if (owed <= 0) { Refresh(); return; }
            Progress.Grant(kind, id);
            if (kind == Progress.AnimalKind) AnimalChoice.Set(id);
            else KeyboardChoice.Set(id);
            Progress.SetPicksOwed(kind, owed - 1);
            if (Progress.PicksOwed(Progress.AnimalKind) == 0 && Progress.PicksOwed(Progress.KeyboardKind) == 0)
                _note = "Unlocked! Your picks are ready to play.";
            Refresh();
        }

        /// <summary>What the banner says now: what to pick, or what just happened. Null for no banner.</summary>
        string BannerText()
        {
            if (_picking)
            {
                string what = _shelf == Shelf.Animals ? "animal" : "keyboard";
                int left = Progress.PicksOwed(_shelf == Shelf.Animals ? Progress.AnimalKind : Progress.KeyboardKind);
                if (_pickCandidate != null) return "Tap Confirm to choose it";
                return left > 1 ? "Pick " + left + " free " + what + "s!" : "Pick your free " + what + "!";
            }
            return _note;
        }

        void Banner(string text, Vector2 size, Vector2 at)
        {
            var plate = UiFactory.Panel(_grid, "Banner", bannerPlate, UiFactory.RoundedRect());
            plate.type = Image.Type.Sliced;
            plate.pixelsPerUnitMultiplier = 20f / 28f;
            plate.raycastTarget = false;
            Place(plate.rectTransform, size, at);
            var l = UiFactory.Label(plate.rectTransform, "Label", text, bannerTextSize, nameColor);
            l.fontStyle = FontStyles.Bold;
            l.textWrappingMode = TextWrappingModes.Normal;
            l.enableAutoSizing = true;
            l.fontSizeMax = bannerTextSize;
            l.fontSizeMin = 20f;
            var lrt = l.rectTransform;
            lrt.anchorMin = Vector2.zero;
            lrt.anchorMax = Vector2.one;
            lrt.offsetMin = new Vector2(24f, 6f);
            lrt.offsetMax = new Vector2(-24f, -6f);
        }

        void EmptyShelf(string text, Vector2 at)
        {
            var rt = UiFactory.Rect(_grid, "Empty");
            Place(rt, new Vector2(((RectTransform)transform).rect.width * 0.8f, 200f), at);
            var l = UiFactory.Label(rt, "Label", text, bannerTextSize, nameColor);
            l.fontStyle = FontStyles.Bold;
            l.textWrappingMode = TextWrappingModes.Normal;
        }

        const string DealKind = "Deal";

        // ------------------------------------------------------------------ coins to go

        /// <summary>
        /// Over a price the player cannot afford yet, a small plate saying how many more
        /// coins it takes, so there is something to aim for.
        /// </summary>
        void ToGo(RectTransform card, int cost)
        {
            int need = cost - Progress.Coins;
            if (need <= 0) return;
            float w = _card.x;
            float pillH = w * 0.66f * 120f / 428f;
            var at = new Vector2(0f, Y(0.86f) + pillH * 0.5f + 20f);
            var plate = UiFactory.Panel(card, "ToGo", toGoPlate, UiFactory.RoundedRect());
            plate.type = Image.Type.Sliced;
            plate.pixelsPerUnitMultiplier = 20f / 16f;
            plate.raycastTarget = false;
            Place(plate.rectTransform, new Vector2(w * 0.52f, 34f), at);
            var l = UiFactory.Label(plate.rectTransform, "Label", need.ToString("N0") + " to go", 22f, nameColor);
            l.fontStyle = FontStyles.Bold;
            l.textWrappingMode = TextWrappingModes.NoWrap;
            UiFactory.ShrinkToFit(l, 14f, 8f);
        }

        // ------------------------------------------------------------------ the daily pick

        /// <summary>Today's discounted animal or keyboard on the Deals tab.</summary>
        class DailyPick
        {
            public AnimalCatalog.Animal Animal;
            public ShopCatalog.KeyboardTheme Keyboard;
            public int Price;
            public string Tag;
        }

        /// <summary>
        /// One animal or keyboard not owned yet, chosen from the date and kept all day, at
        /// <see cref="dailyPickDiscount"/> off. Null when there is nothing left to choose, or
        /// once today's has been bought.
        /// </summary>
        DailyPick TodaysPick(AnimalCatalog catalog, ShopCatalog shop)
        {
            if (themesMode || dailyPickDiscount <= 0f) return null;
            string chosen = Progress.PickToday;
            if (string.IsNullOrEmpty(chosen))
            {
                var choices = new System.Collections.Generic.List<string>();
                if (catalog != null && catalog.animals != null)
                    foreach (var a in catalog.animals)
                        if (a != null && !a.Placeholder && !a.Owned && a.Price > 0) choices.Add(Progress.AnimalKind + ":" + a.id);
                if (shop != null && shop.keyboards != null)
                    foreach (var t in shop.keyboards)
                        if (t != null && !t.Owned && t.Price > 0) choices.Add(Progress.KeyboardKind + ":" + t.id);
                if (choices.Count == 0) return null;
                uint day = (uint)(System.DateTime.Now.Year * 10000 + System.DateTime.Now.Month * 100 + System.DateTime.Now.Day);
                chosen = choices[(int)(unchecked(day * 2654435761u) % (uint)choices.Count)];
                Progress.SetPickToday(chosen);
            }
            int colon = chosen.IndexOf(':');
            if (colon < 0) return null;
            string kind = chosen.Substring(0, colon), id = chosen.Substring(colon + 1);
            var pick = new DailyPick();
            int full;
            if (kind == Progress.AnimalKind)
            {
                pick.Animal = catalog != null ? catalog.Find(id) : null;
                if (pick.Animal == null || pick.Animal.Owned) return null;
                full = pick.Animal.Price;
            }
            else
            {
                pick.Keyboard = shop != null ? shop.FindKeyboard(id) : null;
                if (pick.Keyboard == null || pick.Keyboard.Owned) return null;
                full = pick.Keyboard.Price;
            }
            pick.Price = Mathf.Max(10, Mathf.RoundToInt(full * (1f - dailyPickDiscount) / 10f) * 10);
            pick.Tag = "-" + Mathf.RoundToInt(dailyPickDiscount * 100f) + "%";
            return pick;
        }

        // ------------------------------------------------------------------ look before buying

        Image _itemDim;
        RectTransform _itemCard;
        float _itemAge = 99f;

        /// <summary>
        /// An animal or keyboard not owned yet, tapped: its card big over the shop, to look at,
        /// with Buy and its price on it (or how many coins it still takes), and an X under it.
        /// Buying it there chooses it too. A tap off the card closes it.
        /// </summary>
        void ShowItem(AnimalCatalog.Animal a, ShopCatalog.KeyboardTheme t, int cost, string tag)
        {
            RectTransform drt;
            float cardY, cardH;
            var card = PreviewCard(a != null ? a.id : t.id, out drt, out cardY, out cardH);
            if (card == null) return;
            var bg = a != null ? AnimalFace(card, a) : KeyboardFace(card, t);
            bg.raycastTarget = true;   // a tap on the card itself does not close it
            if (tag != null) CornerTag(card, tag);

            // Buy, on the card where its price sits on the small one: the price beside a coin,
            // or, short of coins, how many more it takes, greyed.
            int need = cost - Progress.Coins;
            var pillSize = new Vector2(_card.x * 0.66f, _card.x * 0.66f * 120f / 428f);
            Button buy;
            if (need <= 0)
                buy = UiFactory.PillButton(card, "Buy", UiFactory.Pill.Green, pillSize,
                                           cost.ToString("N0"), PowerUpCards + "Coin", delegate { BuyItem(a, t, cost); });
            else
            {
                buy = UiFactory.PillButton(card, "Buy", UiFactory.Pill.Sand, pillSize,
                                           need.ToString("N0") + " more coins", PowerUpCards + "Coin", null);
                buy.interactable = false;
            }
            Place((RectTransform)buy.transform, pillSize, new Vector2(0f, Y(0.86f)));

            PreviewClose(drt, cardY - cardH * 0.5f - 66f);
            _itemAge = 0f;
            StepItem(0f);
        }

        /// <summary>
        /// The dimmed layer over the shop and the empty big card on it, ready for a face. A
        /// tap off the card closes it. Null if there is no canvas.
        /// </summary>
        RectTransform PreviewCard(string name, out RectTransform drt, out float cardY, out float cardH)
        {
            CloseItem();
            drt = null; cardY = 90f; cardH = 0f;
            var canvas = GetComponentInParent<Canvas>();
            if (canvas == null) return null;
            var croot = (RectTransform)canvas.rootCanvas.transform;
            var dim = UiFactory.Panel(croot, "ItemPreview", previewDim, UiFactory.SolidRect());
            dim.raycastTarget = true;
            drt = dim.rectTransform;
            drt.anchorMin = Vector2.zero;
            drt.anchorMax = Vector2.one;
            drt.offsetMin = drt.offsetMax = Vector2.zero;
            drt.SetAsLastSibling();
            var own = dim.gameObject.AddComponent<Canvas>();
            own.overrideSorting = true;
            own.sortingOrder = 400;
            dim.gameObject.AddComponent<GraphicRaycaster>();
            var off = dim.gameObject.AddComponent<Button>();
            off.transition = Selectable.Transition.None;
            off.navigation = new Navigation { mode = Navigation.Mode.None };
            off.onClick.AddListener(CloseItem);
            _itemDim = dim;

            float s = previewWidth / Mathf.Max(1f, _card.x);
            cardH = _card.y * s;
            var card = UiFactory.Rect(drt, name);
            Place(card, _card, new Vector2(0f, cardY));
            _itemCard = card;
            _itemScale = s;
            return card;
        }

        /// <summary>The round X under the big card.</summary>
        void PreviewClose(RectTransform drt, float y)
        {
            var x = UiFactory.LoadIcon("Icons/PawClose");
            if (x == null) return;
            var close = UiFactory.ArtButton(drt, "Close", x, UiFactory.LoadIcon("Icons/PawClosePressed"));
            Place((RectTransform)close.transform, new Vector2(72f, 72f), new Vector2(0f, y));
            close.onClick.AddListener(CloseItem);
            GameAudio.TapOn(close);
        }

        float _itemScale = 1f;

        void BuyItem(AnimalCatalog.Animal a, ShopCatalog.KeyboardTheme t, int cost)
        {
            if (!Progress.Spend(Mathf.Max(0, cost))) { GameAudio.Play(Sfx.Denied); return; }
            GameAudio.Play(Sfx.Coin);
            CloseItem();
            if (a != null)
            {
                Progress.Grant(Progress.AnimalKind, a.id);
                AnimalChoice.Set(a.id);
            }
            else
            {
                Progress.Grant(Progress.KeyboardKind, t.id);
                KeyboardChoice.Set(t.id);
            }
            Refresh();
        }

        void CloseItem()
        {
            if (_itemDim != null) Destroy(_itemDim.gameObject);
            _itemDim = null;
            _itemCard = null;
            _haveLabel = null;
            _havePlate = null;
            _plus = null;
        }

        TMP_Text _haveLabel;
        RectTransform _havePlate;
        RectTransform _plus;
        float _plusY;
        float _boughtAge = 99f;

        /// <summary>The big card pops in, as the game's cards do.</summary>
        void StepItem(float dt)
        {
            if (_itemCard == null) return;
            _itemAge += dt;
            float t = Mathf.Clamp01(_itemAge / 0.3f);
            const float c = 1.6f;
            float k = t - 1f;
            float pop = Mathf.LerpUnclamped(0.7f, 1f, 1f + (c + 1f) * k * k * k + c * k * k);
            _itemCard.localScale = new Vector3(_itemScale * pop, _itemScale * pop, 1f);

            // Just bought: the count bounces and "+5" floats up and fades.
            if (_boughtAge > 1.2f) return;
            _boughtAge += dt;
            if (_havePlate != null)
            {
                float b = Mathf.Clamp01(_boughtAge / 0.35f);
                float bump = 1f + 0.28f * Mathf.Sin(b * Mathf.PI);
                _havePlate.localScale = new Vector3(bump, bump, 1f);
            }
            if (_plus != null)
            {
                float f = Mathf.Clamp01(_boughtAge / 1.2f);
                _plus.anchoredPosition = new Vector2(0f, _plusY + 70f * f);
                var l = _plus.GetComponent<TMP_Text>();
                if (l != null) l.alpha = f < 0.6f ? 1f : 1f - (f - 0.6f) / 0.4f;
            }
        }

        // ------------------------------------------------------------------ a key sound card

        /// <summary>
        /// A key sound, in the colour of the keyboard it comes with: the sound's name on the
        /// ribbon, a round play button in the middle to hear it, and Select / Selected.
        /// Choosing it plays it too.
        /// </summary>
        void SoundCard(KeySound sound, bool chosen, Vector2 at, ShopCatalog shop)
        {
            var theme = KeyboardFor(shop, sound);
            var rt = NewCard("Sound_" + sound, at);
            var colour = theme != null && theme.cardColor.a > 0f ? Richer(theme.cardColor, 1f, 0.95f) : plainKeyboardColour;
            var bg = ColouredCard(rt, colour, cardLight);

            // The play button, in the middle between the ribbon and Select.
            var cap = KeyArt.KeyCap(new Color(0.60f, 0.83f, 0.37f), new Color(0.43f, 0.71f, 0.25f),
                                    new Color(0.29f, 0.52f, 0.14f), 6f, playButtonSize * 0.5f);
            var play = UiFactory.Panel(rt, "Play", Color.white, cap);
            play.type = Image.Type.Sliced;
            play.raycastTarget = true;
            Place(play.rectTransform, new Vector2(playButtonSize, playButtonSize), new Vector2(0f, Y(0.5f)));
            var mark = UiFactory.Panel(play.rectTransform, "Mark", Color.white, CardArt.Triangle());
            mark.type = Image.Type.Simple;
            mark.raycastTarget = false;
            Place(mark.rectTransform, new Vector2(playButtonSize * 0.42f, playButtonSize * 0.42f),
                  new Vector2(playButtonSize * 0.04f, playButtonSize * 0.04f));
            var pb = play.gameObject.AddComponent<Button>();
            pb.targetGraphic = play;
            pb.navigation = new Navigation { mode = Navigation.Mode.None };
            var snd = sound;
            pb.onClick.AddListener(delegate { Preview(snd); });

            NameRibbon(rt, keyboardRibbon, SfxSynth.Name(sound), 0.088f, 0f);
            TMP_Text label;
            ArtPill(rt, chosen ? "Selected" : "Select", -1, Color.white, out label);
            if (chosen) ChosenMarks(rt);
            Clickable(rt, bg, delegate
            {
                KeySoundChoice.Set(snd);
                Preview(snd);
                Refresh();
            });
        }

        /// <summary>The keyboard a sound comes with: the first theme whose own sound it is.</summary>
        static ShopCatalog.KeyboardTheme KeyboardFor(ShopCatalog shop, KeySound sound)
        {
            if (shop == null || shop.keyboards == null) return null;
            foreach (var k in shop.keyboards) if (k != null && k.keySound == sound) return k;
            return null;
        }

        KeySound _previewSound;
        int _previewLeft;
        float _previewIn;

        /// <summary>Types a few keys in a sound, quickly, so it can be heard.</summary>
        void Preview(KeySound sound)
        {
            _previewSound = sound;
            _previewLeft = 4;
            _previewIn = 0f;
        }

        void StepPreview(float dt)
        {
            if (_previewLeft <= 0) return;
            _previewIn -= dt;
            if (_previewIn > 0f) return;
            GameAudio.PlayKey(_previewSound, false);
            _previewLeft--;
            _previewIn = 0.16f;
        }

        // ------------------------------------------------------------------ shared pieces

        /// <summary>A card's height from the top, as a share of it, in its own units.</summary>
        float Y(float fromTop) { return _card.y * 0.5f - fromTop * _card.y; }

        RectTransform NewCard(string name, Vector2 at)
        {
            var rt = UiFactory.Rect(_grid, name);
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = _card;
            rt.anchoredPosition = at;
            rt.localScale = new Vector3(_scale, _scale, 1f);
            return rt;
        }

        /// <summary>
        /// The coloured card: the body in this colour, its rim a soft shade of it, and over
        /// it the light, when given: the shine inside the rim and the sparkles.
        /// </summary>
        Image ColouredCard(RectTransform card, Color colour, Sprite light)
        {
            var bg = card.gameObject.GetComponent<Image>();
            if (bg == null) bg = card.gameObject.AddComponent<Image>();
            bg.sprite = cardBody != null ? cardBody : KeyArt.KeyCap(Color.white, Color.white, new Color(0.7f, 0.7f, 0.7f, 1f), 6f, 26f);
            bg.type = cardBody != null ? Image.Type.Simple : Image.Type.Sliced;
            bg.color = colour;
            bg.raycastTarget = true;
            if (light != null)
            {
                var glow = UiFactory.Panel(card, "Light", Color.white, light);
                glow.type = Image.Type.Simple;
                glow.raycastTarget = false;
                var grt = glow.rectTransform;
                grt.anchorMin = Vector2.zero;
                grt.anchorMax = Vector2.one;
                grt.offsetMin = grt.offsetMax = Vector2.zero;
            }
            return bg;
        }

        /// <summary>
        /// The name across the top: on the ribbon when there is one, else where the card's
        /// own art has room for it (<paramref name="nameFromTop"/>, a share down the card).
        /// A ribbon whose ends are marked in its sprite (its border) fits the name: its ends
        /// keep their size and its middle stretches or shrinks to the name's width, between
        /// <see cref="ribbonMinMiddle"/> and the card's width.
        /// </summary>
        void NameRibbon(RectTransform card, Sprite ribbon, string text, float ribbonFromTop, float nameFromTop)
        {
            float w = _card.x, h = _card.y;
            var ribbonAt = new Vector2(0f, Y(ribbonFromTop));
            Image rib = null;
            float capL = 0f, capR = 0f, ribH = 0f;
            bool fits = false;
            if (ribbon != null)
            {
                rib = Picture(card, "Ribbon", ribbon, new Vector2(w * 0.86f, h * 0.2f), ribbonAt, true);
                if (ribbon.border.x > 0f || ribbon.border.z > 0f)
                {
                    // The same height the ribbon had at its full width; its ends drawn at that scale.
                    ribH = Mathf.Min(h * 0.2f, w * 0.86f * ribbon.rect.height / Mathf.Max(1f, ribbon.rect.width));
                    float unitsPerPixel = ribH / Mathf.Max(1f, ribbon.rect.height);
                    rib.type = Image.Type.Sliced;
                    rib.preserveAspect = false;
                    rib.pixelsPerUnitMultiplier = 100f / (ribbon.pixelsPerUnit * unitsPerPixel);
                    capL = ribbon.border.x * unitsPerPixel;
                    capR = ribbon.border.z * unitsPerPixel;
                    fits = true;
                }
            }
            // On the middle of the ribbon's band, which sits above the picture's middle
            // when its ends hang below it.
            float bandRise = ribbon != null && rib != null ? BandRise(ribbon) * rib.rectTransform.rect.height : 0f;
            var nameAt = nameFromTop > 0f ? new Vector2(0f, Y(nameFromTop)) : ribbonAt + new Vector2(0f, bandRise + nameLift);
            var nameRt = UiFactory.Rect(card, "Name");
            Place(nameRt, new Vector2(w * 0.52f, 46f), nameAt);
            var name = UiFactory.Label(nameRt, "Label", text, 34f, nameColor);
            name.fontStyle = FontStyles.Bold;
            name.textWrappingMode = TextWrappingModes.NoWrap;

            if (fits)
            {
                // As wide as the name at full size, within bounds; the name then sits
                // between the ribbon's ends and shrinks only if the ribbon cannot grow.
                float textW = name.GetPreferredValues(text).x;
                float middle = Mathf.Max(ribbonMinMiddle, textW + ribbonPadding);
                float ribW = Mathf.Min(w * ribbonMaxWidth, capL + capR + middle);
                rib.rectTransform.sizeDelta = new Vector2(ribW, ribH);
                nameRt.sizeDelta = new Vector2(Mathf.Max(20f, ribW - capL - capR - 6f), 46f);
                nameAt = ribbonAt + new Vector2((capL - capR) * 0.5f, BandRise(ribbon) * ribH + nameLift);
                nameRt.anchoredPosition = nameAt;
            }

            name.enableAutoSizing = true;
            name.fontSizeMax = 34f;
            name.fontSizeMin = 16f;
            // Bent a little, following the ribbon's arch.
            if (nameArc > 1f) name.gameObject.AddComponent<CurvedText>().radius = nameArc;
        }

        /// <summary>
        /// How far the middle of a ribbon's band sits above the middle of its picture, as a
        /// share of the picture's height. A ribbon's sprite marks its band's middle with its
        /// pivot (UI images draw from their rect and ignore the pivot), measured down the
        /// picture's middle column, where only the band is.
        /// </summary>
        static float BandRise(Sprite ribbon)
        {
            return ribbon.rect.height > 0f ? ribbon.pivot.y / ribbon.rect.height - 0.5f : 0f;
        }

        /// <summary>A small tag near the card's top right, pointing at what's in it: the pack size, a saving.</summary>
        void CornerTag(RectTransform card, string text)
        {
            float w = _card.x, h = _card.y;
            var tagAt = new Vector2(w * 0.28f, Y(0.255f));
            var tagSprite = Resources.Load<Sprite>(PowerUpCards + "Tag");
            if (tagSprite != null) Picture(card, "Tag", tagSprite, new Vector2(w * 0.27f, h * 0.15f), tagAt, true);
            var tagRt = UiFactory.Rect(card, "TagText");
            Place(tagRt, new Vector2(w * 0.22f, h * 0.11f), tagAt + new Vector2(w * 0.014f, 1f));
            var tl = UiFactory.Label(tagRt, "Label", text, 30f, nameColor);
            tl.fontStyle = FontStyles.Bold;
            tl.textWrappingMode = TextWrappingModes.NoWrap;
            tl.enableAutoSizing = true;
            tl.fontSizeMax = 30f;
            tl.fontSizeMin = 16f;
        }

        /// <summary>
        /// A few words about the card on a soft cream plate, so they read over its art,
        /// in a deep shade of the card's colour.
        /// </summary>
        void Blurb(RectTransform card, string text, Color colour)
        {
            if (string.IsNullOrEmpty(text)) return;
            float w = _card.x, h = _card.y;
            var plateAt = new Vector2(0f, Y(0.685f));
            var plateSize = new Vector2(w * 0.86f, h * 0.175f);
            if (blurbPlate.a > 0f)
            {
                var plate = UiFactory.Panel(card, "BlurbPlate", blurbPlate, UiFactory.RoundedRect());
                plate.type = Image.Type.Sliced;
                plate.pixelsPerUnitMultiplier = 20f / 16f;
                plate.raycastTarget = false;
                Place(plate.rectTransform, plateSize, plateAt);
            }
            var bRt = UiFactory.Rect(card, "Blurb");
            Place(bRt, plateSize - new Vector2(16f, 8f), plateAt);
            var ink = colour.a > 0f ? Richer(colour, 1.8f, 0.24f) : nameColor;
            var b = UiFactory.Label(bRt, "Label", text, blurbSize, ink);
            b.fontStyle = FontStyles.Bold;
            b.textWrappingMode = TextWrappingModes.Normal;
            b.enableAutoSizing = true;
            b.fontSizeMax = blurbSize;
            b.fontSizeMin = 16f;
            b.lineSpacing = -14f;
        }

        /// <summary>
        /// The green button near the card's foot: a price beside a coin, or with
        /// <paramref name="price"/> below zero, the words alone.
        /// </summary>
        RectTransform ArtPill(RectTransform card, string text, int price, Color tint, out TMP_Text label)
        {
            float w = _card.x;
            var at = new Vector2(0f, Y(0.86f));
            var size = new Vector2(w * 0.66f, w * 0.66f * 120f / 428f);
            var sprite = Resources.Load<Sprite>(PowerUpCards + "Pill");
            RectTransform pill;
            if (sprite != null)
            {
                var img = Picture(card, "Pill", sprite, size, at, true);
                img.color = tint;
                pill = img.rectTransform;
            }
            else pill = UiFactory.Rect(card, "Pill");
            Place(pill, size, at);

            bool showPrice = price >= 0;
            label = UiFactory.Label(pill, "Label", showPrice ? price.ToString("N0") : text, showPrice ? 34f : 30f, Color.white);
            label.fontStyle = FontStyles.Bold;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.outlineWidth = 0.16f;
            label.outlineColor = tint == Color.white ? new Color(0.20f, 0.45f, 0.08f, 1f) : new Color(0.35f, 0.35f, 0.35f, 1f);
            var lrt = label.rectTransform;
            lrt.anchorMin = lrt.anchorMax = new Vector2(0.5f, 0.5f);
            if (!showPrice)
            {
                UiFactory.ShrinkToFit(label, 16f, 12f);
                lrt.sizeDelta = new Vector2(size.x - 20f, size.y);
                lrt.anchoredPosition = new Vector2(0f, 2f);
                return pill;
            }
            float coin = size.y * 0.78f, space = 8f;
            float textW = label.GetPreferredValues(label.text).x;
            float total = coin + space + textW;
            lrt.sizeDelta = new Vector2(textW + 6f, size.y);
            lrt.anchoredPosition = new Vector2(-total * 0.5f + coin + space + textW * 0.5f, 2f);
            var coinSprite = Resources.Load<Sprite>(PowerUpCards + "Coin");
            Picture(pill, "Coin", coinSprite != null ? coinSprite : CardArt.Coin(), new Vector2(coin, coin),
                    new Vector2(-total * 0.5f + coin * 0.5f, 1f), true);
            return pill;
        }

        /// <summary>The card in use: a green border round it and a check mark on its corner.</summary>
        void ChosenMarks(RectTransform card)
        {
            var ring = UiFactory.Panel(card, "Chosen", chosenOutline, UiFactory.RoundedRectOutline());
            ring.type = Image.Type.Sliced;
            ring.pixelsPerUnitMultiplier = 20f / 36f;
            ring.raycastTarget = false;
            var rrt = ring.rectTransform;
            rrt.anchorMin = Vector2.zero;
            rrt.anchorMax = Vector2.one;
            rrt.offsetMin = new Vector2(-5f, -5f);
            rrt.offsetMax = new Vector2(5f, 5f);
            Picture(card, "Check", CardArt.CheckBadge(), new Vector2(64f, 64f),
                    new Vector2(_card.x * 0.5f - 16f, _card.y * 0.5f - 14f), false);
        }

        void Clickable(RectTransform card, Image target, UnityEngine.Events.UnityAction onClick)
        {
            var btn = card.gameObject.AddComponent<Button>();
            btn.targetGraphic = target;
            var colors = btn.colors;
            colors.pressedColor = new Color(0.88f, 0.88f, 0.88f, 1f);
            btn.colors = colors;
            btn.navigation = new Navigation { mode = Navigation.Mode.None };
            btn.onClick.AddListener(onClick);
            GameAudio.TapOn(btn);
        }

        /// <summary>Not enough coins: the price shakes and the coin counter jolts.</summary>
        void Broke(RectTransform pill, TMP_Text label)
        {
            _shaking = pill;
            _shakingLabel = label;
            _shakeAge = 0f;
            if (coinCounter != null) coinCounter.Punch();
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
