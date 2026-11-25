using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace PawType
{
    /// <summary>
    /// The menu screens: choosing an animal, and the shop (animals, keyboards, power-up
    /// packs), each in a scene of its own, plus the home screen's buttons that lead to
    /// them. Built at runtime like the rest of the UI: a back button, a title and the coin
    /// count across the top. Lists are rebuilt whenever something is bought or chosen,
    /// so every button always shows the current state.
    /// </summary>
    public class MenuPages
    {
        /// <summary>Which screen a menu scene shows.</summary>
        public enum Screen { Animals, Shop }

        enum Tab { Animals, Keyboards, PowerUps }

        struct Style
        {
            public Color Top, Face, Lip, Text;
            public Style(Color top, Color face, Color lip, Color text) { Top = top; Face = face; Lip = lip; Text = text; }
        }

        static readonly Color PageColor = new Color(0.97f, 0.92f, 0.85f, 1f);
        static readonly Color TextColor = new Color(0.36f, 0.22f, 0.12f, 1f);
        static readonly Color SubTextColor = new Color(0.56f, 0.42f, 0.30f, 1f);
        static readonly Style Card = new Style(new Color(1f, 0.99f, 0.97f), new Color(1f, 0.96f, 0.91f),
                                               new Color(0.86f, 0.73f, 0.58f), TextColor);
        static readonly Style Green = new Style(new Color(0.60f, 0.83f, 0.37f), new Color(0.43f, 0.71f, 0.25f),
                                                new Color(0.29f, 0.52f, 0.14f), Color.white);
        static readonly Style Orange = new Style(new Color(1f, 0.75f, 0.34f), new Color(1f, 0.62f, 0.13f),
                                                 new Color(0.80f, 0.43f, 0.05f), Color.white);
        static readonly Style Cream = new Style(new Color(1f, 0.95f, 0.89f), new Color(0.99f, 0.92f, 0.84f),
                                                new Color(0.82f, 0.67f, 0.52f), TextColor);
        static readonly Style Grey = new Style(new Color(0.90f, 0.88f, 0.85f), new Color(0.84f, 0.82f, 0.78f),
                                               new Color(0.64f, 0.61f, 0.56f), new Color(0.45f, 0.42f, 0.38f));
        static readonly Color Broke = new Color(0.86f, 0.27f, 0.30f, 1f);
        const float ButtonLip = 6f;

        readonly RectTransform _canvas;
        RectTransform _animalsBody, _shopBody;
        string _homeScene = "HomeScreen";
        readonly List<TMP_Text> _coinLabels = new List<TMP_Text>();
        readonly List<RectTransform> _coinPills = new List<RectTransform>();
        Tab _tab = Tab.Animals;
        float _punch = 99f;

        public MenuPages(RectTransform canvas)
        {
            _canvas = canvas;
        }

        // ------------------------------------------------------------------ building

        /// <summary>
        /// The home screen's coin count, top right, with a + that opens
        /// <paramref name="shopScene"/>. The buttons are the home screen's own.
        /// </summary>
        public void BuildHome(string shopScene)
        {
            if (_canvas == null) return;
            CoinPill(_canvas, delegate { Load(shopScene); });
            Progress.Changed += RefreshCoins;
            RefreshCoins();
        }

        /// <summary>
        /// A menu scene's whole content: the chosen screen, full-screen, with Back loading
        /// <paramref name="homeScene"/>.
        /// </summary>
        public void BuildScreen(Screen screen, string homeScene)
        {
            if (_canvas == null) return;
            _homeScene = homeScene;
            if (screen == Screen.Animals)
            {
                Page("AnimalsPage", "Choose Your Animal", out _animalsBody);
                FillAnimals();
            }
            else
            {
                Page("ShopPage", "Shop", out _shopBody);
                FillShop();
            }
            Progress.Changed += RefreshCoins;
            RefreshCoins();
        }

        /// <summary>Loads a scene by name, saying so if it is missing from Build Settings.</summary>
        static void Load(string scene)
        {
            if (string.IsNullOrEmpty(scene) || !Application.CanStreamedLevelBeLoaded(scene))
            {
                Debug.LogError("[PawType] Scene \"" + scene + "\" is not in Build Settings, so it cannot be loaded.");
                return;
            }
            SceneManager.LoadScene(scene);
        }

        public void Dispose()
        {
            Progress.Changed -= RefreshCoins;
        }

        /// <summary>A full-screen page: header with back, title and coins; a body below.</summary>
        RectTransform Page(string name, string title, out RectTransform body)
        {
            var page = UiFactory.Rect(_canvas, name);
            Stretch(page);
            var bg = page.gameObject.AddComponent<Image>();
            bg.sprite = UiFactory.SolidRect();
            bg.color = PageColor;
            bg.raycastTarget = true;     // the home screen underneath must not take taps

            var header = UiFactory.Rect(page, "Header");
            header.anchorMin = new Vector2(0f, 1f);
            header.anchorMax = new Vector2(1f, 1f);
            header.pivot = new Vector2(0.5f, 1f);
            header.sizeDelta = new Vector2(0f, 170f);
            header.anchoredPosition = Vector2.zero;

            var back = CapButton(header, "Back", "Back", 32f, new Vector2(150f, 84f), Vector2.zero, Cream,
                                 delegate { Load(_homeScene); });
            var brt = (RectTransform)back.transform;
            brt.anchorMin = brt.anchorMax = new Vector2(0f, 0.5f);
            brt.pivot = new Vector2(0f, 0.5f);
            brt.anchoredPosition = new Vector2(28f, -10f);

            var titleRt = UiFactory.Rect(header, "Title");
            titleRt.anchorMin = new Vector2(0.5f, 0f);
            titleRt.anchorMax = new Vector2(0.5f, 1f);
            // Between Back and the coin count, which take the header's two ends.
            titleRt.sizeDelta = new Vector2(360f, 0f);
            titleRt.anchoredPosition = new Vector2(0f, -10f);
            var t = UiFactory.Label(titleRt, "Label", title, 48f, TextColor);
            t.fontStyle = FontStyles.Bold;
            t.textWrappingMode = TextWrappingModes.NoWrap;
            t.enableAutoSizing = true;
            t.fontSizeMax = 48f;
            t.fontSizeMin = 26f;

            CoinPill(header).anchoredPosition = new Vector2(-28f, -10f);

            body = UiFactory.Rect(page, "Body");
            Stretch(body);
            body.offsetMax = new Vector2(0f, -170f);
            return page;
        }

        /// <summary>The coin count: a coin and the number, on a cream pill, top right.</summary>
        RectTransform CoinPill(RectTransform parent, Action onPlus = null)
        {
            var pill = UiFactory.Panel(parent, "Coins", new Color(1f, 0.97f, 0.91f, 0.96f));
            Rounded(pill, 34f);
            pill.raycastTarget = false;
            var rt = pill.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(1f, 1f);
            rt.sizeDelta = new Vector2(210f, 68f);
            rt.anchoredPosition = new Vector2(-28f, -36f);
            if (parent != _canvas)
            {
                rt.anchorMin = rt.anchorMax = new Vector2(1f, 0.5f);
                rt.pivot = new Vector2(1f, 0.5f);
            }

            var coin = Icon(rt, CardArt.Coin(), new Vector2(52f, 52f));
            coin.anchorMin = coin.anchorMax = new Vector2(0f, 0.5f);
            coin.pivot = new Vector2(0f, 0.5f);
            coin.anchoredPosition = new Vector2(10f, 0f);

            var lrt = UiFactory.Rect(rt, "Amount");
            Stretch(lrt);
            lrt.offsetMin = new Vector2(70f, 0f);
            lrt.offsetMax = new Vector2(onPlus != null ? -76f : -16f, 0f);
            var l = UiFactory.Label(lrt, "Label", "0", 36f, CardArt.CoinTextColor);
            l.fontStyle = FontStyles.Bold;
            l.alignment = TextAlignmentOptions.Right;
            l.textWrappingMode = TextWrappingModes.NoWrap;
            l.enableAutoSizing = true;
            l.fontSizeMax = 36f;
            l.fontSizeMin = 20f;
            _coinLabels.Add(l);
            _coinPills.Add(rt);

            if (onPlus != null)
            {
                // A green + on the pill's right end, for more coins: the icon pack's
                // Icons/PawAdd, or a round green key with a + on it without it.
                rt.sizeDelta = new Vector2(rt.sizeDelta.x + 60f, rt.sizeDelta.y);
                pill.raycastTarget = false;
                var addIcon = UiFactory.LoadIcon("Icons/PawAdd");
                Button plus;
                if (addIcon != null)
                {
                    plus = UiFactory.ArtButton(rt, "More", addIcon, UiFactory.LoadIcon("Icons/PawAddPressed"));
                    ((RectTransform)plus.transform).sizeDelta = new Vector2(52f, 52f);
                    plus.onClick.AddListener(delegate { onPlus(); });
                    GameAudio.TapOn(plus);
                }
                else
                {
                    plus = CapButton(rt, "More", "+", 44f, new Vector2(56f, 56f), Vector2.zero, Green, onPlus);
                    plus.image.sprite = KeyArt.KeyCap(Green.Top, Green.Face, Green.Lip, ButtonLip, 25f);
                }
                var prt = (RectTransform)plus.transform;
                prt.anchorMin = prt.anchorMax = new Vector2(1f, 0.5f);
                prt.pivot = new Vector2(1f, 0.5f);
                prt.anchoredPosition = new Vector2(-8f, 0f);
            }
            return rt;
        }

        // ------------------------------------------------------------------ the animals page

        void FillAnimals()
        {
            Clear(_animalsBody);
            var catalog = AnimalCatalog.Load();
            if (catalog == null || catalog.animals == null) return;

            var current = AnimalChoice.Current;
            // Only the animals already owned: this page chooses among them, buying is
            // the shop's, and it has no paging for all twenty.
            int i = -1;
            foreach (var a in catalog.animals)
            {
                if (a == null || a.Placeholder || !a.Owned) continue;
                i++;
                float x = (i % 2 == 0 ? -1f : 1f) * 196f;
                float y = -300f - (i / 2) * 520f;
                var card = CapPanel(_animalsBody, a.id, Card, new Vector2(370f, 480f), 34f, 10f);
                TopAnchor(card, new Vector2(x, y));

                var face = Icon(card, a.happy, new Vector2(280f, 280f));
                face.anchoredPosition = new Vector2(0f, 62f);
                // A locked animal shows as a silhouette until it is bought.
                if (!a.Owned) face.GetComponent<Image>().color = new Color(0.30f, 0.22f, 0.18f, 0.85f);

                var nameRt = UiFactory.Rect(card, "Name");
                Place(nameRt, new Vector2(340f, 56f), new Vector2(0f, -112f));
                var n = UiFactory.Label(nameRt, "Label", a.displayName, 40f, TextColor);
                UiFactory.ShrinkToFit(n, 20f, 8f);
                n.fontStyle = FontStyles.Bold;

                var animal = a;
                Vector2 at = new Vector2(0f, -184f), size = new Vector2(260f, 88f);
                if (!a.Owned)
                    PriceButton(card, a.Price, size, at, delegate { BuyAnimal(animal); FillAnimals(); });
                else if (current == a)
                    CapButton(card, "Selected", "Selected", 34f, size, at, Grey, null);
                else
                    CapButton(card, "Select", "Select", 34f, size, at, Green, delegate { UseAnimal(animal); FillAnimals(); });
            }
        }

        // ------------------------------------------------------------------ the shop

        void FillShop()
        {
            Clear(_shopBody);

            var tabs = UiFactory.Rect(_shopBody, "Tabs");
            TopAnchor(tabs, new Vector2(0f, -70f));
            tabs.sizeDelta = new Vector2(780f, 90f);
            TabButton(tabs, Tab.Animals, "Animals", -262f);
            TabButton(tabs, Tab.Keyboards, "Keyboards", 0f);
            TabButton(tabs, Tab.PowerUps, "Power-ups", 262f);

            if (_tab == Tab.Animals) FillShopAnimals();
            else if (_tab == Tab.Keyboards) FillShopKeyboards();
            else FillShopPowerUps();
        }

        void TabButton(RectTransform parent, Tab tab, string label, float x)
        {
            var t = tab;
            CapButton(parent, label, label, 32f, new Vector2(248f, 84f), new Vector2(x, 0f),
                      _tab == tab ? Orange : Cream, delegate { _tab = t; FillShop(); });
        }

        void FillShopAnimals()
        {
            var catalog = AnimalCatalog.Load();
            if (catalog == null || catalog.animals == null) return;
            var current = AnimalChoice.Current;
            int row = 0;
            foreach (var a in catalog.animals)
            {
                if (a == null) continue;
                var animal = a;
                var r = Row(row++, a.displayName, !a.Owned ? "A new friend to play with" :
                                                current == a ? "Your animal" : "Owned");
                var face = Icon(r, a.happy, new Vector2(140f, 140f));
                face.anchoredPosition = new Vector2(-300f, 6f);
                RowAction(r, a.Owned, current == a, a.Price,
                          delegate { BuyAnimal(animal); FillShop(); },
                          delegate { UseAnimal(animal); FillShop(); });
            }
        }

        void FillShopKeyboards()
        {
            var shop = ShopCatalog.Load();
            if (shop == null || shop.keyboards == null) return;
            var current = KeyboardChoice.Current;
            int row = 0;
            foreach (var k in shop.keyboards)
            {
                if (k == null) continue;
                var theme = k;
                var r = Row(row++, k.displayName, current == k ? "On your keyboard" : "Keyboard colours");
                KeyboardSwatch(r, k, new Vector2(-300f, 6f));
                RowAction(r, k.Owned, current == k, k.Price,
                          delegate
                          {
                              if (Progress.Spend(theme.Price))
                              {
                                  Progress.Grant(Progress.KeyboardKind, theme.id);
                                  KeyboardChoice.Set(theme.id);
                              }
                              else NotEnough();
                              FillShop();
                          },
                          delegate { KeyboardChoice.Set(theme.id); FillShop(); });
            }
        }

        void FillShopPowerUps()
        {
            var shop = ShopCatalog.Load();
            if (shop == null || shop.powerUps == null) return;
            int row = 0;
            foreach (var p in shop.powerUps)
            {
                if (p == null) continue;
                var pack = p;
                int banked = Progress.Banked(p.powerUp);
                var r = Row(row++, p.displayName + " +" + p.amount,
                            "Extra charges every run" + (banked > 0 ? "  ·  " + banked + " banked" : ""));
                var tile = Resources.Load<Sprite>("PowerUps/" + p.powerUp + "Tile");
                var icon = Resources.Load<Sprite>("PowerUps/" + p.powerUp);
                if (tile != null)
                {
                    var bg = UiFactory.Panel(r, "Tile", Color.white, tile);
                    bg.type = Image.Type.Sliced;
                    bg.raycastTarget = false;
                    Place(bg.rectTransform, new Vector2(120f, 120f), new Vector2(-300f, 6f));
                }
                if (icon != null)
                {
                    var ic = Icon(r, icon, new Vector2(96f, 96f));
                    ic.anchoredPosition = new Vector2(-300f, 6f);
                }
                PriceButton(r, p.price, new Vector2(210f, 88f), new Vector2(268f, 6f), delegate
                {
                    if (Progress.Spend(pack.price))
                        Progress.SetBanked(pack.powerUp, Progress.Banked(pack.powerUp) + pack.amount);
                    else NotEnough();
                    FillShop();
                });
            }
        }

        /// <summary>One shop row: a raised card with a name and a line under it.</summary>
        RectTransform Row(int index, string title, string subtitle)
        {
            var r = CapPanel(_shopBody, title, Card, new Vector2(780f, 176f), 30f, 8f);
            TopAnchor(r, new Vector2(0f, -220f - index * 198f));

            var tRt = UiFactory.Rect(r, "Name");
            Place(tRt, new Vector2(330f, 54f), new Vector2(-30f, 34f));
            var t = UiFactory.Label(tRt, "Label", title, 38f, TextColor);
            UiFactory.ShrinkToFit(t, 20f);
            t.fontStyle = FontStyles.Bold;
            t.alignment = TextAlignmentOptions.Left;
            t.textWrappingMode = TextWrappingModes.NoWrap;

            var sRt = UiFactory.Rect(r, "Detail");
            Place(sRt, new Vector2(330f, 40f), new Vector2(-30f, -18f));
            var s = UiFactory.Label(sRt, "Label", subtitle, 24f, SubTextColor);
            s.alignment = TextAlignmentOptions.Left;
            s.textWrappingMode = TextWrappingModes.NoWrap;
            s.enableAutoSizing = true;
            s.fontSizeMax = 24f;
            s.fontSizeMin = 16f;
            return r;
        }

        /// <summary>Buy while not owned; then Use, or a grey In use for the one in use.</summary>
        void RowAction(RectTransform row, bool owned, bool inUse, int price, Action buy, Action use)
        {
            Vector2 at = new Vector2(268f, 6f), size = new Vector2(210f, 88f);
            if (!owned) PriceButton(row, price, size, at, buy);
            else if (inUse) CapButton(row, "InUse", "In use", 32f, size, at, Grey, null);
            else CapButton(row, "Use", "Use", 34f, size, at, Green, use);
        }

        /// <summary>A few keys in a theme's colours, on its panel colour: what it will look like.</summary>
        void KeyboardSwatch(RectTransform parent, ShopCatalog.KeyboardTheme k, Vector2 at)
        {
            var panel = UiFactory.Panel(parent, "Swatch", k.panel);
            Rounded(panel, 18f);
            panel.raycastTarget = false;
            Place(panel.rectTransform, new Vector2(176f, 132f), at);
            var prt = panel.rectTransform;
            SwatchKey(prt, "a", new Vector2(-46f, 26f), new Vector2(64f, 56f),
                      Color.Lerp(k.letterFace, Color.white, 0.08f), k.letterFace, k.letterLip, k.keyText);
            SwatchKey(prt, "b", new Vector2(28f, 26f), new Vector2(64f, 56f),
                      Color.Lerp(k.letterFace, Color.white, 0.08f), k.letterFace, k.letterLip, k.keyText);
            SwatchKey(prt, "", new Vector2(0f, -32f), new Vector2(150f, 50f), k.spaceTop, k.spaceFace, k.spaceLip, k.spaceText);
        }

        static void SwatchKey(RectTransform parent, string glyph, Vector2 at, Vector2 size,
                              Color top, Color face, Color lip, Color text)
        {
            var img = UiFactory.Panel(parent, "Key", Color.white, KeyArt.KeyCap(top, face, lip, 4f, 10f));
            img.type = Image.Type.Sliced;
            img.raycastTarget = false;
            Place(img.rectTransform, size, at);
            if (string.IsNullOrEmpty(glyph)) return;
            var face2 = UiFactory.Rect(img.rectTransform, "Face");
            Stretch(face2);
            face2.offsetMin = new Vector2(0f, KeyArt.FaceInset(4f));
            var l = UiFactory.Label(face2, "Label", glyph, 30f, text);
            UiFactory.ShrinkToFit(l, 16f, 6f);
            l.fontStyle = FontStyles.Bold;
        }

        // ------------------------------------------------------------------ buying

        void BuyAnimal(AnimalCatalog.Animal a)
        {
            if (!Progress.Spend(a.Price)) { NotEnough(); return; }
            Progress.Grant(Progress.AnimalKind, a.id);
            UseAnimal(a);
        }

        static void UseAnimal(AnimalCatalog.Animal a)
        {
            AnimalChoice.Set(a.id);
            // The home screen's own mascot and scenery change with it, at once.
            var theme = UnityEngine.Object.FindAnyObjectByType<AnimalTheme>();
            if (theme != null) theme.Apply(a);
        }

        /// <summary>Not enough coins: the coin counts shake and flash red.</summary>
        void NotEnough()
        {
            _punch = 0f;
        }

        void RefreshCoins()
        {
            string s = Progress.Coins.ToString("N0");
            for (int i = 0; i < _coinLabels.Count; i++)
                if (_coinLabels[i] != null) _coinLabels[i].text = s;
        }

        /// <summary>Runs the not-enough shake. Call once a frame.</summary>
        public void Tick(float dt)
        {
            if (_punch > 0.6f) return;
            _punch += dt;
            float k = Mathf.Clamp01(_punch / 0.6f);
            // A wiggle and a swell that both die away, so the pill ends exactly as it was.
            float wiggle = Mathf.Sin(_punch * 50f) * 7f * (1f - k);
            float swell = 1f + 0.12f * Mathf.Sin(k * Mathf.PI);
            var col = Color.Lerp(Broke, CardArt.CoinTextColor, k);
            for (int i = 0; i < _coinPills.Count; i++)
            {
                if (_coinPills[i] == null) continue;
                _coinPills[i].localRotation = Quaternion.Euler(0f, 0f, wiggle);
                _coinPills[i].localScale = new Vector3(swell, swell, 1f);
                if (_coinLabels[i] != null) _coinLabels[i].color = col;
            }
        }

        // ------------------------------------------------------------------ pieces

        /// <summary>
        /// A raised button: a keycap face on its lip, a label on the face. A null action
        /// makes it a plain, unpressable badge.
        /// </summary>
        Button CapButton(RectTransform parent, string name, string text, float fontSize, Vector2 size,
                         Vector2 at, Style st, Action onClick)
        {
            var cap = KeyArt.KeyCap(st.Top, st.Face, st.Lip, ButtonLip, Mathf.Min(26f, size.y * 0.32f));
            var btn = UiFactory.KeyButton(parent, name, text, fontSize, Color.white, st.Text, cap);
            var rt = (RectTransform)btn.transform;
            Place(rt, size, at);
            var label = btn.GetComponentInChildren<TMP_Text>();
            if (label != null)
            {
                var face = UiFactory.Rect(rt, "Face");
                Stretch(face);
                face.offsetMin = new Vector2(0f, KeyArt.FaceInset(ButtonLip));
                label.rectTransform.SetParent(face, false);
                label.fontStyle = FontStyles.Bold;
                label.textWrappingMode = TextWrappingModes.NoWrap;
            }
            if (onClick != null)
            {
                btn.onClick.AddListener(delegate { onClick(); });
                GameAudio.TapOn(btn);
            }
            else btn.interactable = false;
            // A disabled button keeps its own grey rather than Unity's faded tint.
            var colors = btn.colors;
            colors.disabledColor = Color.white;
            btn.colors = colors;
            return btn;
        }

        /// <summary>An orange Buy button reading the price beside a coin.</summary>
        void PriceButton(RectTransform parent, int price, Vector2 size, Vector2 at, Action onClick)
        {
            var btn = CapButton(parent, "Buy", price.ToString("N0"), 34f, size, at, Orange, onClick);
            var label = btn.GetComponentInChildren<TMP_Text>();
            if (label == null) return;
            var face = (RectTransform)label.rectTransform.parent;
            const float coin = 40f, gap = 8f;
            float textW = label.GetPreferredValues(label.text).x;
            float total = coin + gap + textW;
            var lrt = label.rectTransform;
            lrt.anchorMin = lrt.anchorMax = new Vector2(0.5f, 0.5f);
            lrt.pivot = new Vector2(0.5f, 0.5f);
            lrt.sizeDelta = new Vector2(textW + 4f, size.y);
            lrt.anchoredPosition = new Vector2(-total * 0.5f + coin + gap + textW * 0.5f, 2f);
            var icon = Icon(face, CardArt.Coin(), new Vector2(coin, coin));
            icon.anchoredPosition = new Vector2(-total * 0.5f + coin * 0.5f, 0f);
        }

        /// <summary>A raised, unpressable panel in a cap style: the cards and rows.</summary>
        static RectTransform CapPanel(RectTransform parent, string name, Style st, Vector2 size,
                                      float radius, float lip)
        {
            var img = UiFactory.Panel(parent, name, Color.white, KeyArt.KeyCap(st.Top, st.Face, st.Lip, lip, radius));
            img.type = Image.Type.Sliced;
            img.raycastTarget = false;
            Place(img.rectTransform, size, Vector2.zero);
            return img.rectTransform;
        }

        static RectTransform Icon(RectTransform parent, Sprite sprite, Vector2 size)
        {
            var img = UiFactory.Panel(parent, "Icon", Color.white, sprite);
            img.type = Image.Type.Simple;
            img.preserveAspect = true;
            img.raycastTarget = false;
            Place(img.rectTransform, size, Vector2.zero);
            return img.rectTransform;
        }

        static void Rounded(Image img, float radius)
        {
            img.type = Image.Type.Sliced;
            img.pixelsPerUnitMultiplier = 20f / Mathf.Max(1f, radius);
        }

        static void Clear(RectTransform rt)
        {
            for (int i = rt.childCount - 1; i >= 0; i--)
            {
                var c = rt.GetChild(i).gameObject;
                c.SetActive(false);     // gone this frame; Destroy lands at its end
                UnityEngine.Object.Destroy(c);
            }
        }

        static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        /// <summary>Hangs from its parent's top edge, centred across, at <paramref name="at"/>.</summary>
        static void TopAnchor(RectTransform rt, Vector2 at)
        {
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = at;
        }

        static void Place(RectTransform rt, Vector2 size, Vector2 at)
        {
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = size;
            rt.anchoredPosition = at;
        }
    }
}
