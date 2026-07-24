using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Builds and drives the in-game shop HUD entirely from code (no prefab wiring).
/// Flat "command-deck" aesthetic: a translucent charcoal bar pinned to the
/// bottom of the screen with a gold/level/XP cluster, five cost-tier-coloured
/// unit cards, and reroll / buy-XP actions. Refreshes reactively from
/// <see cref="ShopManager.OnShopChanged"/> and <see cref="PlayerEconomy.OnChanged"/>.
/// </summary>
[DisallowMultipleComponent]
public class ShopUI : MonoBehaviour
{
    /// <summary>Set in Awake; lets the drag handler query the sell zone without wiring.</summary>
    public static ShopUI Instance { get; private set; }

    [SerializeField]
    private ShopManager shop;

    [SerializeField]
    private PlayerEconomy economy;

    #region Palette
    private static readonly Color BarColor = new(0.06f, 0.07f, 0.09f, 0.94f);
    private static readonly Color CardColor = new(0.12f, 0.13f, 0.16f, 1f);
    private static readonly Color SlotEmptyColor = new(0.09f, 0.10f, 0.12f, 1f);
    private static readonly Color GoldColor = new(1f, 0.82f, 0.25f, 1f);
    private static readonly Color TextColor = new(0.92f, 0.94f, 0.96f, 1f);
    private static readonly Color MutedColor = new(0.55f, 0.58f, 0.63f, 1f);
    private static readonly Color XpColor = new(0.30f, 0.72f, 0.95f, 1f);
    private static readonly Color XpTrackColor = new(0.18f, 0.19f, 0.22f, 1f);

    /// <summary>TFT-style rarity colours keyed by unit cost (1-5).</summary>
    private static Color TierColor(int cost) =>
        cost switch
        {
            1 => new Color(0.62f, 0.65f, 0.69f),
            2 => new Color(0.12f, 0.72f, 0.33f),
            3 => new Color(0.09f, 0.44f, 0.88f),
            4 => new Color(0.71f, 0.29f, 0.88f),
            5 => new Color(1f, 0.69f, 0.07f),
            _ => Color.gray,
        };
    #endregion

    private TMP_FontAsset font;

    // Dynamic elements refreshed at runtime.
    private TMP_Text goldLabel;
    private TMP_Text levelLabel;
    private TMP_Text xpLabel;
    private RectTransform xpFill;
    private Button rerollButton;
    private Button buyXpButton;
    private Card[] cards;

    private RectTransform bar;
    private GameObject sellOverlay;
    private TMP_Text sellLabel;

    private void Awake()
    {
        Instance = this;
        if (shop == null)
            shop = FindFirstObjectByType<ShopManager>();
        if (economy == null)
            economy = FindFirstObjectByType<PlayerEconomy>();
    }

    private void Start()
    {
        if (shop == null || economy == null)
        {
            Debug.LogError("ShopUI: missing ShopManager or PlayerEconomy in scene.");
            enabled = false;
            return;
        }

        font = TMP_Settings.defaultFontAsset;
        EnsureEventSystem();
        BuildUI();

        shop.OnShopChanged += RefreshShop;
        economy.OnChanged += RefreshEconomy;
        ChampionDragHandler.OnDragBegan += EnterSellMode;
        ChampionDragHandler.OnDragEnded += ExitSellMode;

        RefreshShop();
        RefreshEconomy();
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
        if (shop != null)
            shop.OnShopChanged -= RefreshShop;
        if (economy != null)
            economy.OnChanged -= RefreshEconomy;
        ChampionDragHandler.OnDragBegan -= EnterSellMode;
        ChampionDragHandler.OnDragEnded -= ExitSellMode;
    }

    #region Build
    private void BuildUI()
    {
        // --- Canvas ---
        var canvasGo = new GameObject("ShopCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvasGo.transform.SetParent(transform, false);
        var canvas = canvasGo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;
        var scaler = canvasGo.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        // --- Bottom bar ---
        bar = NewRect("ShopBar", canvasGo.transform);
        bar.anchorMin = bar.anchorMax = new Vector2(0.5f, 0f);
        bar.pivot = new Vector2(0.5f, 0f);
        bar.anchoredPosition = new Vector2(0, 22);
        bar.sizeDelta = new Vector2(1240, 156);
        AddImage(bar, BarColor);
        AddAccentStrip(bar);

        BuildInfoCluster(bar);
        BuildCards(bar);
        BuildRerollButton(bar);
        BuildSellOverlay(bar);
    }

    /// <summary>Full-bar red overlay shown while dragging a champion; drop here to sell.</summary>
    private void BuildSellOverlay(RectTransform bar)
    {
        RectTransform overlay = NewRect("SellOverlay", bar);
        overlay.anchorMin = Vector2.zero;
        overlay.anchorMax = Vector2.one;
        overlay.offsetMin = overlay.offsetMax = Vector2.zero;
        Image bg = AddImage(overlay, new Color(0.65f, 0.11f, 0.13f, 0.92f));
        bg.raycastTarget = false;

        sellLabel = NewText("SellLabel", overlay, "SELL", 40, Color.white, TextAlignmentOptions.Center);
        sellLabel.fontStyle = FontStyles.Bold;
        sellLabel.rectTransform.anchorMin = Vector2.zero;
        sellLabel.rectTransform.anchorMax = Vector2.one;
        sellLabel.rectTransform.offsetMin = sellLabel.rectTransform.offsetMax = Vector2.zero;

        sellOverlay = overlay.gameObject;
        sellOverlay.SetActive(false);
    }

    /// <summary>Left cluster: gold, level, XP bar and the buy-XP button.</summary>
    private void BuildInfoCluster(RectTransform bar)
    {
        RectTransform cluster = NewRect("Info", bar);
        cluster.anchorMin = cluster.anchorMax = new Vector2(0f, 0.5f);
        cluster.pivot = new Vector2(0f, 0.5f);
        cluster.anchoredPosition = new Vector2(24, 0);
        cluster.sizeDelta = new Vector2(220, 130);

        // Gold
        goldLabel = NewText("Gold", cluster, "0", 34, GoldColor, TextAlignmentOptions.Left);
        Place(goldLabel.rectTransform, new Vector2(0, 40), new Vector2(220, 42));
        goldLabel.fontStyle = FontStyles.Bold;

        // Level
        levelLabel = NewText("Level", cluster, "Lv 1", 22, TextColor, TextAlignmentOptions.Left);
        Place(levelLabel.rectTransform, new Vector2(0, 2), new Vector2(120, 28));

        // XP track + fill
        RectTransform track = NewRect("XpTrack", cluster);
        Place(track, new Vector2(0, -28), new Vector2(220, 16));
        AddImage(track, XpTrackColor);
        xpFill = NewRect("XpFill", track);
        xpFill.anchorMin = new Vector2(0, 0);
        xpFill.anchorMax = new Vector2(1, 1);
        xpFill.offsetMin = xpFill.offsetMax = Vector2.zero;
        AddImage(xpFill, XpColor);
        xpLabel = NewText("XpText", track, "0/2", 13, TextColor, TextAlignmentOptions.Center);
        xpLabel.rectTransform.anchorMin = Vector2.zero;
        xpLabel.rectTransform.anchorMax = Vector2.one;
        xpLabel.rectTransform.offsetMin = xpLabel.rectTransform.offsetMax = Vector2.zero;

        // Buy XP button
        buyXpButton = NewButton("BuyXp", cluster, $"Buy XP\n{shop.BuyXpCost}g", new Color(0.18f, 0.22f, 0.30f, 1f));
        Place((RectTransform)buyXpButton.transform, new Vector2(0, -74), new Vector2(150, 44));
        buyXpButton.onClick.AddListener(() => shop.BuyXp());
    }

    private void BuildCards(RectTransform bar)
    {
        RectTransform container = NewRect("Cards", bar);
        container.anchorMin = container.anchorMax = new Vector2(0.5f, 0.5f);
        container.pivot = new Vector2(0.5f, 0.5f);
        container.anchoredPosition = new Vector2(40, 0);
        container.sizeDelta = new Vector2(820, 132);
        var layout = container.gameObject.AddComponent<HorizontalLayoutGroup>();
        layout.spacing = 12;
        layout.childAlignment = TextAnchor.MiddleCenter;
        layout.childControlWidth = false;
        layout.childControlHeight = false;
        layout.childForceExpandWidth = false;
        layout.childForceExpandHeight = false;

        cards = new Card[ShopManager.SlotCount];
        for (int i = 0; i < cards.Length; i++)
            cards[i] = BuildCard(container, i);
    }

    private Card BuildCard(RectTransform parent, int index)
    {
        var card = new Card();

        Button button = NewButton("Card", parent, string.Empty, CardColor);
        var le = button.gameObject.AddComponent<LayoutElement>();
        le.preferredWidth = 148;
        le.preferredHeight = 128;
        ((RectTransform)button.transform).sizeDelta = new Vector2(148, 128);
        int captured = index;
        button.onClick.AddListener(() => shop.BuyUnit(captured));
        card.button = button;
        card.background = button.targetGraphic as Image;

        RectTransform root = (RectTransform)button.transform;

        // Tier accent bar along the top edge.
        card.tierBar = NewRect("Tier", root);
        card.tierBar.anchorMin = new Vector2(0, 1);
        card.tierBar.anchorMax = new Vector2(1, 1);
        card.tierBar.pivot = new Vector2(0.5f, 1);
        card.tierBar.sizeDelta = new Vector2(0, 6);
        card.tierBar.anchoredPosition = Vector2.zero;
        card.tierImage = AddImage(card.tierBar, Color.gray);

        card.nameLabel = NewText("Name", root, "", 20, TextColor, TextAlignmentOptions.Center);
        Place(card.nameLabel.rectTransform, new Vector2(0, 26), new Vector2(140, 30));
        card.nameLabel.fontStyle = FontStyles.Bold;

        card.traitLabel = NewText("Traits", root, "", 13, MutedColor, TextAlignmentOptions.Center);
        Place(card.traitLabel.rectTransform, new Vector2(0, -4), new Vector2(140, 40));
        card.traitLabel.textWrappingMode = TextWrappingModes.NoWrap;

        card.costLabel = NewText("Cost", root, "", 22, GoldColor, TextAlignmentOptions.Center);
        Place(card.costLabel.rectTransform, new Vector2(0, -44), new Vector2(140, 28));
        card.costLabel.fontStyle = FontStyles.Bold;

        return card;
    }

    private void BuildRerollButton(RectTransform bar)
    {
        rerollButton = NewButton("Reroll", bar, $"Reroll\n{shop.RerollCost}g", new Color(0.16f, 0.30f, 0.24f, 1f));
        var rt = (RectTransform)rerollButton.transform;
        rt.anchorMin = rt.anchorMax = new Vector2(1f, 0.5f);
        rt.pivot = new Vector2(1f, 0.5f);
        rt.anchoredPosition = new Vector2(-24, 0);
        rt.sizeDelta = new Vector2(130, 96);
        rerollButton.onClick.AddListener(() => shop.Reroll());
    }

    /// <summary>A subtle gradient-free accent line along the top of the bar.</summary>
    private void AddAccentStrip(RectTransform bar)
    {
        RectTransform strip = NewRect("Accent", bar);
        strip.anchorMin = new Vector2(0, 1);
        strip.anchorMax = new Vector2(1, 1);
        strip.pivot = new Vector2(0.5f, 1);
        strip.sizeDelta = new Vector2(0, 3);
        strip.anchoredPosition = Vector2.zero;
        AddImage(strip, new Color(0.30f, 0.72f, 0.95f, 0.55f));
    }
    #endregion

    #region Refresh
    private void RefreshShop()
    {
        if (cards == null)
            return;

        for (int i = 0; i < cards.Length; i++)
        {
            Card card = cards[i];
            ChampionData unit = shop.GetSlot(i);

            if (unit == null)
            {
                card.cost = 0;
                card.nameLabel.text = string.Empty;
                card.traitLabel.text = string.Empty;
                card.costLabel.text = string.Empty;
                card.tierImage.color = new Color(0, 0, 0, 0);
                card.background.color = SlotEmptyColor;
                card.button.interactable = false;
                continue;
            }

            card.cost = unit.cost;
            card.nameLabel.text = unit.unitName;
            card.traitLabel.text = unit.traits != null ? string.Join("  ·  ", unit.traits) : string.Empty;
            card.costLabel.text = $"{unit.cost}g";
            card.tierImage.color = TierColor(unit.cost);
            card.background.color = CardColor;
        }

        RefreshCardAffordability();
    }

    private void RefreshEconomy()
    {
        goldLabel.text = economy.Gold.ToString();
        levelLabel.text = $"Lv {economy.Level}";
        xpLabel.text = economy.IsMaxLevel ? "MAX" : $"{economy.Xp}/{economy.XpForNext}";

        float frac = economy.IsMaxLevel ? 1f : (economy.XpForNext > 0 ? (float)economy.Xp / economy.XpForNext : 0f);
        xpFill.anchorMax = new Vector2(Mathf.Clamp01(frac), 1f);

        rerollButton.interactable = economy.CanAfford(shop.RerollCost);
        buyXpButton.interactable = !economy.IsMaxLevel && economy.CanAfford(shop.BuyXpCost);

        RefreshCardAffordability();
    }

    private void RefreshCardAffordability()
    {
        if (cards == null)
            return;
        foreach (Card card in cards)
            card.button.interactable = card.cost > 0 && economy.CanAfford(card.cost);
    }
    #endregion

    #region Sell zone
    private void EnterSellMode(Champion champ)
    {
        if (sellOverlay == null)
            return;
        int refund = (champ != null && champ.data != null) ? champ.data.cost : 0;
        sellLabel.text = $"SELL  +{refund}g";
        sellOverlay.SetActive(true);
    }

    private void ExitSellMode(Champion champ)
    {
        if (sellOverlay != null)
            sellOverlay.SetActive(false);
    }

    /// <summary>True when the screen point falls over the shop bar (the sell drop zone).</summary>
    public bool IsPointerOverSellZone(Vector2 screenPos)
    {
        return bar != null && RectTransformUtility.RectangleContainsScreenPoint(bar, screenPos, null);
    }

    /// <summary>Sells a champion through the shop (refund gold + return copy to the pool).</summary>
    public bool SellChampion(Champion champ) => shop != null && shop.SellChampion(champ);
    #endregion

    #region UI helpers
    private static RectTransform NewRect(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return (RectTransform)go.transform;
    }

    private static void Place(RectTransform rt, Vector2 anchoredPos, Vector2 size)
    {
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = anchoredPos;
        rt.sizeDelta = size;
    }

    private static Image AddImage(RectTransform rt, Color color)
    {
        var img = rt.gameObject.AddComponent<Image>();
        img.color = color;
        return img;
    }

    private TMP_Text NewText(
        string name,
        Transform parent,
        string content,
        float size,
        Color color,
        TextAlignmentOptions align
    )
    {
        RectTransform rt = NewRect(name, parent);
        var text = rt.gameObject.AddComponent<TextMeshProUGUI>();
        if (font != null)
            text.font = font;
        text.text = content;
        text.fontSize = size;
        text.color = color;
        text.alignment = align;
        text.raycastTarget = false;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.overflowMode = TextOverflowModes.Ellipsis;
        return text;
    }

    private Button NewButton(string name, Transform parent, string label, Color color)
    {
        RectTransform rt = NewRect(name, parent);
        Image bg = AddImage(rt, color);
        var button = rt.gameObject.AddComponent<Button>();
        button.targetGraphic = bg;

        // Colour transition gives free hover/press/disabled feedback.
        var colors = button.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color(1.12f, 1.12f, 1.12f, 1f);
        colors.pressedColor = new Color(0.85f, 0.85f, 0.85f, 1f);
        colors.disabledColor = new Color(0.5f, 0.5f, 0.5f, 0.6f);
        colors.fadeDuration = 0.08f;
        button.colors = colors;

        if (!string.IsNullOrEmpty(label))
        {
            TMP_Text text = NewText("Label", rt, label, 18, TextColor, TextAlignmentOptions.Center);
            text.rectTransform.anchorMin = Vector2.zero;
            text.rectTransform.anchorMax = Vector2.one;
            text.rectTransform.offsetMin = text.rectTransform.offsetMax = Vector2.zero;
        }
        return button;
    }

    private void EnsureEventSystem()
    {
        if (FindFirstObjectByType<EventSystem>() != null)
            return;
        var go = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
        go.transform.SetParent(transform, false);
    }
    #endregion

    /// <summary>Holds the live UI references for one shop slot.</summary>
    private class Card
    {
        public Button button;
        public Image background;
        public RectTransform tierBar;
        public Image tierImage;
        public TMP_Text nameLabel;
        public TMP_Text traitLabel;
        public TMP_Text costLabel;
        public int cost;
    }
}
