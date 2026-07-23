using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// The shared champion pool. Holds a finite number of copies of each unit,
/// grouped by cost tier. Rolling the shop <see cref="Draw"/>s copies out;
/// selling or rerolling <see cref="Return"/>s them. Draws are weighted by the
/// number of remaining copies, so heavily-bought units get rarer.
/// </summary>
public class UnitPool : MonoBehaviour
{
    [Tooltip("Every champion that can appear in the shop (drag the ChampionData assets here).")]
    [SerializeField]
    private ChampionData[] allUnits;

    /// <summary>Copies of EACH unit that exist, indexed by cost tier (index 0 unused).</summary>
    private static readonly int[] CopiesPerTier = { 0, 29, 22, 18, 12, 10 };

    private readonly Dictionary<ChampionData, int> counts = new();
    private readonly Dictionary<int, List<ChampionData>> byTier = new();

    private void Awake() => BuildPool();

    private void BuildPool()
    {
        counts.Clear();
        byTier.Clear();

        if (allUnits == null)
        {
            Debug.LogWarning("UnitPool: no units assigned; the shop will be empty.");
            return;
        }

        foreach (ChampionData unit in allUnits)
        {
            if (unit == null)
                continue;

            int tier = Mathf.Clamp(unit.cost, ShopOdds.MinTier, ShopOdds.MaxTier);
            counts[unit] = CopiesPerTier[tier];

            if (!byTier.TryGetValue(tier, out List<ChampionData> list))
            {
                list = new List<ChampionData>();
                byTier[tier] = list;
            }
            list.Add(unit);
        }
    }

    /// <summary>Whether any unit of the given tier still has copies left.</summary>
    public bool HasTier(int tier)
    {
        if (!byTier.TryGetValue(tier, out List<ChampionData> list))
            return false;
        foreach (ChampionData unit in list)
            if (counts[unit] > 0)
                return true;
        return false;
    }

    /// <summary>
    /// Draws one random unit of the given tier, weighted by remaining copies,
    /// and removes it from the pool. Returns null if the tier is exhausted.
    /// </summary>
    public ChampionData Draw(int tier)
    {
        if (!byTier.TryGetValue(tier, out List<ChampionData> list))
            return null;

        int total = 0;
        foreach (ChampionData unit in list)
            total += counts[unit];
        if (total <= 0)
            return null;

        int roll = Random.Range(0, total);
        foreach (ChampionData unit in list)
        {
            roll -= counts[unit];
            if (roll < 0)
            {
                counts[unit]--;
                return unit;
            }
        }

        return null;
    }

    /// <summary>Returns one copy of a unit to the pool (on sell or reroll).</summary>
    public void Return(ChampionData unit)
    {
        if (unit == null)
            return;
        if (counts.ContainsKey(unit))
            counts[unit]++;
        else
            counts[unit] = 1; // safety: unit was not registered at build time
    }
}
