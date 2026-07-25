using UnityEngine;

/// <summary>
/// TEMPORARY on-screen debug UI for exercising the economy &amp; shop before the
/// production uGUI / UI Toolkit shop exists. Draws gold/level/XP, the five shop
/// slots (click to buy), reroll, buy-XP and a couple of cheat buttons, plus a
/// sell list of every champion currently on the bench/board.
/// </summary>
// TODO: delete once the production shop UI is built.
public class ShopDebugUI : MonoBehaviour
{
    [SerializeField]
    private ShopManager shop;

    [SerializeField]
    private PlayerEconomy economy;

    private void Awake()
    {
        if (shop == null)
            shop = FindFirstObjectByType<ShopManager>();
        if (economy == null)
            economy = FindFirstObjectByType<PlayerEconomy>();
    }

    private void OnGUI()
    {
        if (shop == null || economy == null)
            return;

        GUI.skin.label.fontSize = 15;
        GUI.skin.button.fontSize = 13;

        GUILayout.BeginArea(new Rect(10, 10, 820, 300), GUI.skin.box);

        // --- Economy header ---
        GUILayout.BeginHorizontal();
        GUILayout.Label($"Gold: {economy.Gold}", GUILayout.Width(120));
        GUILayout.Label($"Level: {economy.Level}", GUILayout.Width(90));
        GUILayout.Label(economy.IsMaxLevel ? "XP: MAX" : $"XP: {economy.Xp}/{economy.XpForNext}", GUILayout.Width(150));
        GUILayout.EndHorizontal();

        GUILayout.Space(4);

        // --- Shop slots (click to buy) ---
        GUILayout.BeginHorizontal();
        for (int i = 0; i < ShopManager.SlotCount; i++)
        {
            ChampionData unit = shop.GetSlot(i);
            string label = unit == null ? "—\n(empty)" : $"{unit.unitName}\n{unit.cost}g";

            GUI.enabled = unit != null && economy.CanAfford(unit.cost);
            if (GUILayout.Button(label, GUILayout.Width(150), GUILayout.Height(58)))
                shop.BuyUnit(i);
            GUI.enabled = true;
        }
        GUILayout.EndHorizontal();

        GUILayout.Space(4);

        // --- Actions ---
        GUILayout.BeginHorizontal();
        GUI.enabled = economy.CanAfford(shop.RerollCost);
        if (GUILayout.Button($"Reroll ({shop.RerollCost}g)", GUILayout.Height(30)))
            shop.Reroll();

        GUI.enabled = !economy.IsMaxLevel && economy.CanAfford(shop.BuyXpCost);
        if (GUILayout.Button($"Buy XP ({shop.BuyXpCost}g)", GUILayout.Height(30)))
            shop.BuyXp();
        GUI.enabled = true;

        // TODO: delete - debug cheats
        if (GUILayout.Button("+10 Gold [debug]", GUILayout.Height(30)))
            economy.AddGold(10);
        if (GUILayout.Button("+1 Level [debug]", GUILayout.Height(30)))
            economy.DebugLevelUp();
        GUILayout.EndHorizontal();

        GUILayout.Space(6);

        // --- Sell list ---
        GUILayout.Label("Champions (click to sell):");
        GUILayout.BeginHorizontal();
        Champion[] champs = FindObjectsByType<Champion>(FindObjectsSortMode.None);
        foreach (Champion champ in champs)
        {
            if (champ == null || champ.data == null)
                continue;
            if (GUILayout.Button($"Sell {champ.data.unitName} (+{champ.data.cost}g)", GUILayout.Height(26)))
            {
                shop.SellChampion(champ);
                break; // the list just changed; stop iterating this frame
            }
        }
        GUILayout.EndHorizontal();

        GUILayout.EndArea();
    }
}
