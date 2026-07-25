using System;
using UnityEngine;

/// <summary>
/// Drives the shop: rolling units from the <see cref="UnitPool"/> using
/// level-based <see cref="ShopOdds"/>, buying units onto the bench, selling
/// them back, rerolling for gold, and buying XP. Raises
/// <see cref="OnShopChanged"/> whenever the offered slots change.
/// </summary>
public class ShopManager : MonoBehaviour
{
    public const int SlotCount = 5;

    [Header("Costs")]
    [SerializeField]
    private int rerollCost = 2;

    [SerializeField]
    private int buyXpCost = 4;

    [SerializeField]
    private int buyXpAmount = 4;

    [Header("References (auto-found if left empty)")]
    [SerializeField]
    private PlayerEconomy economy;

    [SerializeField]
    private UnitPool pool;

    [SerializeField]
    private ChampionSpawner spawner;

    [SerializeField]
    private GridManager gridManager;

    /// <summary>Units currently offered; a null entry is an empty/sold slot.</summary>
    private readonly ChampionData[] slots = new ChampionData[SlotCount];

    /// <summary>Raised whenever the offered slots change (roll, reroll, buy).</summary>
    public event Action OnShopChanged;

    public PlayerEconomy Economy => economy;
    public int RerollCost => rerollCost;
    public int BuyXpCost => buyXpCost;

    public ChampionData GetSlot(int index) => (index >= 0 && index < SlotCount) ? slots[index] : null;

    private void Awake()
    {
        if (economy == null)
            economy = FindFirstObjectByType<PlayerEconomy>();
        if (pool == null)
            pool = FindFirstObjectByType<UnitPool>();
        if (spawner == null)
            spawner = FindFirstObjectByType<ChampionSpawner>();
        if (gridManager == null)
            gridManager = FindFirstObjectByType<GridManager>();
    }

    private void Start()
    {
        RollFree(); // populate the opening shop for free
    }

    #region Rolling
    /// <summary>Rerolls the shop, charging <see cref="RerollCost"/>. Returns false if unaffordable.</summary>
    public bool Reroll()
    {
        if (economy == null || !economy.CanAfford(rerollCost))
            return false;

        economy.SpendGold(rerollCost);
        RollFree();
        return true;
    }

    /// <summary>Refills every slot without charging (opening roll / level-up refresh).</summary>
    public void RollFree()
    {
        if (pool == null)
        {
            Debug.LogError("ShopManager: no UnitPool assigned.");
            return;
        }

        // Return any unsold units to the pool before drawing a fresh row.
        for (int i = 0; i < SlotCount; i++)
        {
            if (slots[i] != null)
            {
                pool.Return(slots[i]);
                slots[i] = null;
            }
        }

        int level = economy != null ? economy.Level : 1;
        for (int i = 0; i < SlotCount; i++)
        {
            int tier = ShopOdds.RollTier(level);
            slots[i] = DrawWithFallback(tier); // null if the whole pool is empty
        }

        OnShopChanged?.Invoke();
    }

    /// <summary>Draws the requested tier, falling back to lower tiers if it is exhausted.</summary>
    private ChampionData DrawWithFallback(int tier)
    {
        for (int t = tier; t >= ShopOdds.MinTier; t--)
        {
            ChampionData unit = pool.Draw(t);
            if (unit != null)
                return unit;
        }
        return null;
    }
    #endregion

    #region Buy / Sell
    /// <summary>
    /// Buys the unit in <paramref name="index"/>: verifies gold and bench space,
    /// spawns it, then charges gold and empties the slot. Returns false on failure
    /// without spending anything.
    /// </summary>
    public bool BuyUnit(int index)
    {
        if (index < 0 || index >= SlotCount)
            return false;

        ChampionData unit = slots[index];
        if (unit == null)
            return false;

        if (economy == null || !economy.CanAfford(unit.cost))
            return false;

        if (spawner == null)
        {
            Debug.LogError("ShopManager: no ChampionSpawner assigned.");
            return false;
        }

        if (gridManager != null && gridManager.GetFirstAvailableBenchTile() == null)
        {
            Debug.Log("Bench full - cannot buy.");
            return false;
        }

        if (!spawner.SpawnChampion(unit))
        {
            Debug.Log("Spawn failed - purchase cancelled.");
            return false;
        }

        economy.SpendGold(unit.cost);
        slots[index] = null; // the copy was already removed from the pool on Draw
        OnShopChanged?.Invoke();
        return true;
    }

    /// <summary>Sells a champion: refunds gold and returns its copy to the pool.</summary>
    public bool SellChampion(Champion champ)
    {
        if (champ == null || champ.data == null)
            return false;

        ChampionData data = champ.data;
        int refund = data.cost; // 1-star sell value == buy cost

        if (!champ.SellChampion())
            return false;

        pool?.Return(data);
        economy?.AddGold(refund);
        return true;
    }
    #endregion

    #region XP
    /// <summary>Buys a fixed chunk of XP for gold. Returns false if maxed or unaffordable.</summary>
    public bool BuyXp()
    {
        if (economy == null || economy.IsMaxLevel || !economy.CanAfford(buyXpCost))
            return false;

        economy.SpendGold(buyXpCost);
        economy.AddXp(buyXpAmount);
        return true;
    }
    #endregion
}
