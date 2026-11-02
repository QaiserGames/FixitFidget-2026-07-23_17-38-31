using System.Collections.Generic;
using UnityEngine;

public class UpgradeManager : MonoBehaviour
{
    public static UpgradeManager Instance { get; private set; }

    [SerializeField] private UpgradeDefinition[] catalogue;

    public UpgradeDefinition[] Catalogue => catalogue;

    private readonly Dictionary<UpgradeDefinition, int> owned = new();

    /// <summary>
    /// A level changed: bought (Buy) or restored (SetLevel: a save loading, a lab). 2 Nov 2026 (Round 2; his playtest N162: "Let's
    /// buy it just to see how it would look in the game", and the bench looked the same the next day): the tools on the bench's
    /// rest listen, and show the model of the level owned (ToolPickup, UpgradedToolLook). Each listener is called on its own and
    /// a failing one is logged, never thrown: a purchase must still save (UpgradeShopUI.TryBuy saves after Buy returns).
    /// </summary>
    public event System.Action LevelsChanged;

    private void Awake()
    {
        Instance = this;
    }

    public int LevelOf(UpgradeDefinition def)
    {
        if (def == null) return 0;
        return owned.TryGetValue(def, out int level) ? level : 0;
    }

    /// <summary>The highest level owned of any upgrade of this type, 0 for none (what the bench's rest shows: UpgradedToolLook).</summary>
    public int HighestLevel(UpgradeType type)
    {
        int best = 0;
        if (catalogue == null) return best;
        foreach (UpgradeDefinition def in catalogue)
            if (def != null && def.type == type) best = Mathf.Max(best, LevelOf(def));
        return best;
    }

    public bool IsMaxed(UpgradeDefinition def) => def != null && LevelOf(def) >= def.MaxLevel;

    public bool CanAfford(UpgradeDefinition def)
    {
        if (def == null || IsMaxed(def)) return false;
        if (ShopEconomy.Instance == null) return false;
        return ShopEconomy.Instance.Money >= def.CostAt(LevelOf(def));
    }

    public bool Buy(UpgradeDefinition def)
    {
        if (!CanAfford(def)) return false;

        int cost = def.CostAt(LevelOf(def));
        ShopEconomy.Instance.AddMoney(-cost);
        owned[def] = LevelOf(def) + 1;
        Announce();
        return true;
    }

    // ---------- save / load ----------

    // Restore one upgrade to a saved level. Clamped to the definition's max,
    // in case a later patch reduced the level cap.
    public void SetLevel(UpgradeDefinition def, int level)
    {
        if (def == null) return;
        int was = LevelOf(def);
        owned[def] = Mathf.Clamp(level, 0, def.MaxLevel);
        if (owned[def] != was) Announce();
    }

    // Each listener on its own (the event's doc says why).
    private void Announce()
    {
        if (LevelsChanged == null) return;
        foreach (System.Delegate listener in LevelsChanged.GetInvocationList())
        {
            try { ((System.Action)listener)(); }
            catch (System.Exception e) { Debug.LogException(e, this); }
        }
    }

    // Find a definition by its asset name — the identity used in save files.
    public UpgradeDefinition FindByName(string assetName)
    {
        if (catalogue == null) return null;
        foreach (UpgradeDefinition def in catalogue)
            if (def != null && def.name == assetName) return def;
        return null;
    }

    // ---------- what the rest of the game asks ----------

    private float TotalValue(UpgradeType type)
    {
        float total = 0f;
        if (catalogue == null) return total;

        foreach (UpgradeDefinition def in catalogue)
        {
            if (def == null || def.type != type) continue;
            total += def.valuePerLevel * LevelOf(def);
        }
        return total;
    }

    public float BrewTimeMultiplier  => Mathf.Max(0.25f, 1f - TotalValue(UpgradeType.BrewSpeed));
    public float ScrewTimeMultiplier => Mathf.Max(0.25f, 1f - TotalValue(UpgradeType.ScrewSpeed));
    public float ScrubSpeedMultiplier => 1f + TotalValue(UpgradeType.ScrubSpeed);

    public int ExtraBenchSlots => Mathf.RoundToInt(TotalValue(UpgradeType.BenchCapacity));
    public int ExtraShelfSlots => Mathf.RoundToInt(TotalValue(UpgradeType.ShelfCapacity));
    public int ExtraRestock    => Mathf.RoundToInt(TotalValue(UpgradeType.RestockSize));
}
