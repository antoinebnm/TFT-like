using UnityEngine;

/// <summary>
/// Static cost-tier probability tables used by the shop when rolling units.
/// Rows are indexed by player level (1-10); columns are unit cost tiers (1-5),
/// expressed as percentages. Every row sums to 100.
/// </summary>
public static class ShopOdds
{
    public const int MinTier = 1;
    public const int MaxTier = 5;

    // [level][tierIndex] where tierIndex 0 == cost 1, ... 4 == cost 5.
    private static readonly int[][] OddsByLevel =
    {
        new[] { 0, 0, 0, 0, 0 }, // 0 - unused
        new[] { 100, 0, 0, 0, 0 }, // level 1
        new[] { 100, 0, 0, 0, 0 }, // level 2
        new[] { 75, 25, 0, 0, 0 }, // level 3
        new[] { 55, 30, 15, 0, 0 }, // level 4
        new[] { 45, 33, 20, 2, 0 }, // level 5
        new[] { 25, 40, 30, 5, 0 }, // level 6
        new[] { 19, 30, 35, 15, 1 }, // level 7
        new[] { 16, 20, 35, 25, 4 }, // level 8
        new[] { 9, 15, 30, 30, 16 }, // level 9
        new[] { 5, 10, 20, 40, 25 }, // level 10
    };

    /// <summary>Rolls a random cost tier (1-5) using the odds for the given level.</summary>
    public static int RollTier(int level)
    {
        level = Mathf.Clamp(level, 1, OddsByLevel.Length - 1);
        int[] row = OddsByLevel[level];

        int roll = Random.Range(0, 100); // 0-99 inclusive
        int cumulative = 0;
        for (int i = 0; i < row.Length; i++)
        {
            cumulative += row[i];
            if (roll < cumulative)
                return i + MinTier; // convert index -> 1-based tier
        }

        return MinTier; // safety fallback (only reachable if a row is malformed)
    }
}
