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

        enum Shelf { Animals, Keyboards, PowerUps, Deals }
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
            if (dealsTab.button != null) dealsTab.button.onClick.AddListener(delegate { Show(Shelf.Deals); });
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
            Paint(dealsTab, _shelf == Shelf.Deals);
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

            // A fixed grid: each card gets an equal share of the space, and keeps the card
            // art's shape, scaled as large as its share allows.
            _cols = Mathf.Max(1, columns);
            _rows = Mathf.Max(1, rows);
            _perPage = _cols * _rows;
            _cell = new Vector2((size.x - gap * (_cols - 1)) / _cols, (size.y - gap * (_rows - 1)) / _rows);
            _card = new Vector2(cardWidth, cardWidth * CardAspect);
            _scale = Mathf.Max(0.1f, Mathf.Min(_cell.x / _card.x, _cell.y / _card.y));
            Refresh();
        }

        /// <summary>Rebuilds the current page, the dots and the arrows from the catalogs.</summary>
        void Refresh()
        {
            var catalog = AnimalCatalog.Load();
            var shop = ShopCatalog.Load();
            int count;
            if (_shelf == Shelf.Keyboards) count = shop != null && shop.keyboards != null ? shop.keyboards.Length : 0;
            else if (_shelf == Shelf.PowerUps) count = shop != null && shop.powerUps != null ? shop.powerUps.Length : 0;
            else if (_shelf == Shelf.Deals) count = shop != null && shop.deals != null ? shop.deals.Length : 0;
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
                var at = new Vector2(-rowW * 0.5f + cw * 0.5f + col * (cw + gap),
                                     totalH * 0.5f - ch * 0.5f - row * (ch + gap));
                if (_shelf == Shelf.Deals)
                {
                    var deal = shop.deals[first + k];
                    if (deal != null) DealCard(deal, at);
                }
                else if (_shelf == Shelf.PowerUps)
                {
                    var pack = shop.powerUps[first + k];
                    if (pack != null) PowerUpCard(pack, at);
                }
                else if (_shelf == Shelf.Keyboards)
                {
                    var t = shop.keyboards[first + k];
                    if (t != null) KeyboardCard(t, t == currentKeys, at);
                }
                else
                {
                    var a = catalog.animals[first + k];
                    if (a != null) AnimalCard(a, a == current, at);
                }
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

        // ------------------------------------------------------------------ an animal card

        void AnimalCard(AnimalCatalog.Animal a, bool chosen, Vector2 at)
        {
            var rt = NewCard(a.id, at);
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

            TMP_Text label;
            RectTransform pill;
            if (a.Placeholder) pill = ArtPill(rt, "Soon", -1, soonTint, out label);
            else if (chosen) pill = ArtPill(rt, "Selected", -1, Color.white, out label);
            else if (a.Owned) pill = ArtPill(rt, "Select", -1, Color.white, out label);
            else pill = ArtPill(rt, null, a.Price, Color.white, out label);

            if (chosen) ChosenMarks(rt);
            var animal = a;
            Clickable(rt, bg, delegate { Tapped(animal, pill, label); });
        }

        void Tapped(AnimalCatalog.Animal a, RectTransform pill, TMP_Text label)
        {
            if (a.Placeholder) return;
            if (!a.Owned)
            {
                if (!Progress.Spend(a.Price)) { Broke(pill, label); return; }
                Progress.Grant(Progress.AnimalKind, a.id);   // raises Changed, which refreshes
            }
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

        void KeyboardCard(ShopCatalog.KeyboardTheme t, bool chosen, Vector2 at)
        {
            var rt = NewCard(t.id, at);
            var colour = t.cardColor.a > 0f ? Richer(t.cardColor, 1f, 0.95f) : plainKeyboardColour;
            var bg = ColouredCard(rt, colour, cardLight);

            // The keyboard as it looks in the game, between the ribbon and the button.
            float width = _card.x * 0.88f;
            GameKeyboard(rt, t, new Vector2(width, width * keyboardSize.y / Mathf.Max(1f, keyboardSize.x)),
                         new Vector2(0f, Y(0.46f)));

            NameRibbon(rt, keyboardRibbon, string.IsNullOrEmpty(t.displayName) ? t.id : t.displayName, 0.088f, 0f);

            TMP_Text label;
            RectTransform pill;
            if (chosen) pill = ArtPill(rt, "Selected", -1, Color.white, out label);
            else if (t.Owned) pill = ArtPill(rt, "Select", -1, Color.white, out label);
            else pill = ArtPill(rt, null, t.Price, Color.white, out label);

            if (chosen) ChosenMarks(rt);
            var theme = t;
            Clickable(rt, bg, delegate { Tapped(theme, pill, label); });
        }

        void Tapped(ShopCatalog.KeyboardTheme t, RectTransform pill, TMP_Text label)
        {
            if (!t.Owned)
            {
                if (!Progress.Spend(t.Price)) { Broke(pill, label); return; }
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
            var rt = NewCard(p.powerUp, at);
            var bg = rt.gameObject.AddComponent<Image>();
            bg.sprite = Resources.Load<Sprite>(PowerUpCards + p.powerUp + "Card");
            if (bg.sprite == null) bg = ColouredCard(rt, p.cardColor.a > 0f ? p.cardColor : plainKeyboardColour, cardLight);
            bg.raycastTarget = true;

            NameRibbon(rt, Resources.Load<Sprite>(PowerUpCards + p.powerUp + "Ribbon"),
                       string.IsNullOrEmpty(p.displayName) ? p.powerUp : p.displayName, 0.088f, p.nameFromTop);

            var icon = p.iconInCard ? null : Resources.Load<Sprite>(PowerUpCards + p.powerUp + "Icon");
            if (icon == null && !p.iconInCard) icon = Resources.Load<Sprite>(PowerUpArt + p.powerUp);
            if (icon != null) Picture(rt, "Icon", icon, new Vector2(w * 0.5f, h * 0.38f), new Vector2(0f, Y(0.41f)), true);

            // The pack size, on a tag pointing at the icon.
            if (p.amount > 1) CornerTag(rt, "\u00d7" + p.amount);

            Blurb(rt, p.blurb, p.cardColor);

            TMP_Text label;
            var pill = ArtPill(rt, null, Mathf.Max(0, p.price), Color.white, out label);
            var pack = p;
            Clickable(rt, bg, delegate { Tapped(pack, pill, label); });
        }

        void Tapped(ShopCatalog.PowerUpPack p, RectTransform pill, TMP_Text label)
        {
            if (!Progress.Spend(Mathf.Max(0, p.price))) { Broke(pill, label); return; }
            Progress.SetBanked(p.powerUp, Progress.Banked(p.powerUp) + Mathf.Max(1, p.amount));
        }

        // ------------------------------------------------------------------ a deal card

        /// <summary>
        /// A deal: its colour's card, its name on the box ribbon, what's in it (its animals,
        /// keyboards, power-ups or coins, up to four of them), how much it saves, what it
        /// is in words, and its price. Paid in coins it can be bought now; paid with real
        /// money it shows its price greyed and SOON until the stores are set up.
        /// </summary>
        void DealCard(ShopCatalog.Deal d, Vector2 at)
        {
            var rt = NewCard(d.id, at);
            var bg = ColouredCard(rt, d.cardColor, cardLight);
            NameRibbon(rt, dealRibbon, string.IsNullOrEmpty(d.displayName) ? d.id : d.displayName, 0.088f, 0f);
            DealContents(rt, d);

            bool owned = DealOwned(d);
            bool money = d.payment == ShopCatalog.Payment.RealMoney;
            if (money && !owned) CornerTag(rt, "SOON");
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
            var back = new System.Collections.Generic.List<Sprite>();
            var front = new System.Collections.Generic.List<Sprite>();
            if (d.animals != null && d.animals.Length > 0) Add(back, Resources.Load<Sprite>(DealArt + "DealPaw"));
            if (d.keyboards != null && d.keyboards.Length > 0) Add(back, Resources.Load<Sprite>(DealArt + "DealKeys"));
            if (d.powerUps != null)
                foreach (var c in d.powerUps)
                {
                    if (c == null || c.amount <= 0) continue;
                    var icon = Resources.Load<Sprite>(PowerUpCards + c.powerUp + "Icon");
                    if (icon == null) icon = Resources.Load<Sprite>(PowerUpArt + c.powerUp);
                    Add(front, icon);
                }
            if (d.coins > 0)
            {
                var coin = Resources.Load<Sprite>(PowerUpCards + "Coin");
                Add(front, coin != null ? coin : CardArt.Coin());
            }
            bool noAds = d.removesAds;
            if (back.Count == 0 && front.Count == 0 && !noAds) return;

            float w = _card.x, h = _card.y;
            var area = new Vector2(w * dealArea.x, h * dealArea.y);
            var centre = new Vector2(0f, Y(dealAreaFromTop));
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
                    else NoAdsLabel(card, d, new Vector2(wi, backH * scale), at);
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

        void NoAdsLabel(RectTransform card, ShopCatalog.Deal d, Vector2 size, Vector2 at)
        {
            var rt = UiFactory.Rect(card, "NoAds");
            Place(rt, size, at);
            var l = UiFactory.Label(rt, "Label", "NO\nADS", 54f, Color.white);
            l.fontStyle = FontStyles.Bold;
            l.lineSpacing = -20f;
            l.outlineWidth = 0.2f;
            l.outlineColor = Richer(d.cardColor, 1.6f, 0.35f);
        }

        /// <summary>
        /// A coin deal is owned once bought if it can be bought only once, or when it
        /// gives nothing but animals and keyboards and they are all owned already.
        /// </summary>
        static bool DealOwned(ShopCatalog.Deal d)
        {
            if (d.oncePerPlayer && Progress.Owns(DealKind, d.id)) return true;
            bool consumable = d.coins > 0 || d.removesAds || (d.powerUps != null && d.powerUps.Length > 0);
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
            return any;
        }

        /// <summary>What a deal's contents cost bought one by one, in coins.</summary>
        static int DealValue(ShopCatalog.Deal d)
        {
            var animals = AnimalCatalog.Load();
            var shop = ShopCatalog.Load();
            float value = d.coins;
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
            // Real-money deals wait on the stores; until then the price only shakes.
            if (d.payment == ShopCatalog.Payment.RealMoney) { _shaking = pill; _shakingLabel = null; _shakeAge = 0f; return; }
            if (!Progress.Spend(Mathf.Max(0, d.price))) { Broke(pill, label); return; }

            if (d.animals != null)
                foreach (var id in d.animals) if (!Progress.Owns(Progress.AnimalKind, id)) Progress.Grant(Progress.AnimalKind, id);
            if (d.keyboards != null)
                foreach (var id in d.keyboards) if (!Progress.Owns(Progress.KeyboardKind, id)) Progress.Grant(Progress.KeyboardKind, id);
            if (d.powerUps != null)
                foreach (var c in d.powerUps)
                    if (c != null && c.amount > 0) Progress.SetBanked(c.powerUp, Progress.Banked(c.powerUp) + c.amount);
            if (d.coins > 0) Progress.AddCoins(d.coins);
            if (d.oncePerPlayer) Progress.Grant(DealKind, d.id);
            Refresh();
        }

        const string DealKind = "Deal";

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
