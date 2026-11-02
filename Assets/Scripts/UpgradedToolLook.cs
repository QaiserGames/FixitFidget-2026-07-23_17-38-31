using System.Collections.Generic;
using UnityEngine;

// ---------------------------------------------------------------------------
// A BOUGHT TOOL UPGRADE, ON THE REST (2 Nov 2026, Round 2; his decision page of 1 Nov: "Upgrades show on the bench")
//
// His playtest of 1 Nov (N162, 38:55-42:08): "Let's buy a magnetic driver. Let's buy a wider brush. Let's buy it all. Let's buy
// it just to see how it would look in the game." He bought the Magnetic Driver and the Wide Brush twice, went to the bench on
// Day 4, and the rest held the same four tools as before (F2416). A purchase he can't see is a purchase that changed nothing
// for him. So each tool upgrade is a different tool on the rest, one model per level:
//
//   * the Magnetic Driver (UpgradeType.ScrewSpeed): a red driver with black pads and a screw-holder sleeve of ring magnets
//     above its tip, one ring a level: the stronger the hold, the faster the screws (BT_ScrewdriverMagnetic_1..3);
//   * the Wide Brush (UpgradeType.ScrubSpeed): a flat wash brush 1.35 and 1.6 times the old one's width on a walnut handle,
//     as its clean reaches 1.3 and 1.6 times as far (BT_BrushWide_1..2).
//
// Built by Tools/Blender/bench_tools_upgraded.py so each lies in its old tool's seat on both bars of the rest at the same pose
// (measured: within 0.01 mm), its origin the working tip. So ToolPickup swaps only the model (its mesh and materials, the box
// it is picked and ringed by, its solid), never the tool's place, its grip or its rules. The models are in
// Resources/BenchTools and are found by name, so nothing in the scene changes; a model that isn't there leaves the old tool on
// the rest (a note in the Console, once). The model names are the looks' identity: never rename them.
//
// The other upgrades have no tool on the rest and change what they always did (a tray at the till, a bench slot, the
// machine's speed, the restock).
// ---------------------------------------------------------------------------
public static class UpgradedToolLook
{
    /// <summary>Where the models are (Resources/BenchTools).</summary>
    public const string Folder = "BenchTools";

    // Which upgrade shows on which tool, its models' name (+ the level) and how many levels have a model of their own.
    static readonly (ToolType tool, UpgradeType upgrade, string prefix, int levels)[] Looks =
    {
        (ToolType.Screwdriver, UpgradeType.ScrewSpeed, "BT_ScrewdriverMagnetic_", 3),
        (ToolType.Brush, UpgradeType.ScrubSpeed, "BT_BrushWide_", 2),
    };

    static readonly Dictionary<string, (Mesh mesh, Material[] materials)> loaded = new Dictionary<string, (Mesh, Material[])>();
    static readonly HashSet<string> missing = new HashSet<string>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        // A Play session without a domain reload keeps statics: load again, note again.
        loaded.Clear();
        missing.Clear();
    }

    /// <summary>The upgrade that shows on this tool, if one does.</summary>
    public static bool UpgradeFor(ToolType tool, out UpgradeType upgrade)
    {
        foreach (var look in Looks)
            if (look.tool == tool) { upgrade = look.upgrade; return true; }
        upgrade = default;
        return false;
    }

    /// <summary>The level of this tool's upgrade owned now (the highest of its type), 0 for none or no UpgradeManager.</summary>
    public static int LevelFor(ToolType tool)
    {
        if (!UpgradeFor(tool, out UpgradeType upgrade) || UpgradeManager.Instance == null) return 0;
        return UpgradeManager.Instance.HighestLevel(upgrade);
    }

    /// <summary>The model for this tool at this level: null at level 0 or on a tool no upgrade shows on; a level past the last
    /// model shows the last.</summary>
    public static string ModelName(ToolType tool, int level)
    {
        if (level <= 0) return null;
        foreach (var look in Looks)
            if (look.tool == tool) return look.prefix + Mathf.Min(level, look.levels);
        return null;
    }

    /// <summary>
    /// The model to show for this tool at this level, and its mesh and materials (loaded once): the level's own, else the
    /// highest level below it that is there (a model not imported yet leaves the one before it). False when none is there.
    /// </summary>
    public static bool TryFind(ToolType tool, int level, out string name, out Mesh mesh, out Material[] materials)
    {
        name = null;
        mesh = null;
        materials = null;
        foreach (var look in Looks)
        {
            if (look.tool != tool) continue;
            for (int l = Mathf.Min(level, look.levels); l >= 1; l--)
                if (TryLoad(look.prefix + l, out mesh, out materials)) { name = look.prefix + l; return true; }
            return false;
        }
        return false;
    }

    /// <summary>One model's mesh and its materials, from Resources/BenchTools (its first renderer's), loaded once.</summary>
    public static bool TryLoad(string name, out Mesh mesh, out Material[] materials)
    {
        mesh = null;
        materials = null;
        if (string.IsNullOrEmpty(name)) return false;
        if (loaded.TryGetValue(name, out var found)) { mesh = found.mesh; materials = found.materials; return true; }
        if (missing.Contains(name)) return false;
        GameObject model = Resources.Load<GameObject>(Folder + "/" + name);
        Renderer renderer = model != null ? model.GetComponentInChildren<Renderer>(true) : null;
        if (renderer is SkinnedMeshRenderer skinned) mesh = skinned.sharedMesh;
        else if (renderer != null)
        {
            MeshFilter filter = renderer.GetComponent<MeshFilter>();
            if (filter != null) mesh = filter.sharedMesh;
        }
        if (mesh == null)
        {
            missing.Add(name);
            // A note, not a warning (a warning fails a lab): the old tool stays on the rest until the model is imported.
            Debug.Log($"[Upgraded tools] {name} isn't in Resources/{Folder} yet: the rest shows the tool before it. " +
                      "Fixit Fidget > Bench > Bench tools 2 imports and checks the models.");
            return false;
        }
        materials = renderer.sharedMaterials;
        loaded[name] = (mesh, materials);
        return true;
    }
}
