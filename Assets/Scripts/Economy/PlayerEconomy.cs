using System;
using UnityEngine;

/// <summary>
/// Tracks the player's economy: gold, experience and level (1-10).
/// Raises <see cref="OnChanged"/> whenever a value changes so UI can refresh
/// without polling. This is pure data + rules and has no scene dependencies.
/// </summary>
public class PlayerEconomy : MonoBehaviour
{
    public const int MaxLevel = 10;

    [Header("Starting State")]
    [SerializeField]
    private int startingGold = 20;

    [SerializeField]
    [Range(1, MaxLevel)]
    private int startingLevel = 1;

    /// <summary>
    /// XP required to advance FROM a given level to the next one.
    /// Indexed by current level (index 0 is unused, index 10 is max = no next).
    /// </summary>
    private static readonly int[] XpToNextLevel =
    {
        0, // 0 - unused
        2, // 1 -> 2
        2, // 2 -> 3
        6, // 3 -> 4
        10, // 4 -> 5
        20, // 5 -> 6
        36, // 6 -> 7
        48, // 7 -> 8
        76, // 8 -> 9
        84, // 9 -> 10
        0, // 10 - max level
    };

    public int Gold { get; private set; }
    public int Level { get; private set; }
    public int Xp { get; private set; }

    /// <summary>Raised after any change to gold, XP or level.</summary>
    public event Action OnChanged;

    /// <summary>XP needed to reach the next level, or 0 when already max.</summary>
    public int XpForNext => IsMaxLevel ? 0 : XpToNextLevel[Level];
    public bool IsMaxLevel => Level >= MaxLevel;

    private void Awake()
    {
        Gold = Mathf.Max(0, startingGold);
        Level = Mathf.Clamp(startingLevel, 1, MaxLevel);
        Xp = 0;
    }

    public bool CanAfford(int amount) => Gold >= amount;

    /// <summary>Adds (or, with a negative value, removes) gold, clamped at 0.</summary>
    public void AddGold(int amount)
    {
        if (amount == 0)
            return;
        Gold = Mathf.Max(0, Gold + amount);
        OnChanged?.Invoke();
    }

    /// <summary>Spends gold if affordable. Returns false (and changes nothing) otherwise.</summary>
    public bool SpendGold(int amount)
    {
        if (amount < 0 || Gold < amount)
            return false;
        Gold -= amount;
        OnChanged?.Invoke();
        return true;
    }

    /// <summary>Grants XP and rolls over into level-ups until max level.</summary>
    public void AddXp(int amount)
    {
        if (amount <= 0 || IsMaxLevel)
            return;

        Xp += amount;
        while (!IsMaxLevel && Xp >= XpToNextLevel[Level])
        {
            Xp -= XpToNextLevel[Level];
            Level++;
        }

        if (IsMaxLevel)
            Xp = 0;

        OnChanged?.Invoke();
    }

    // TODO: delete - debug helper to instantly jump a full level.
    public void DebugLevelUp()
    {
        if (IsMaxLevel)
            return;
        Level++;
        Xp = 0;
        OnChanged?.Invoke();
    }
}
