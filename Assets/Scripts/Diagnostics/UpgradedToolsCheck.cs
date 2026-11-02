using System;
using System.Collections;
using System.IO;
using System.Linq;
using Unity.Cinemachine;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

// ---------------------------------------------------------------------------
// BOUGHT UPGRADES ON THE REST: A PLAY CHECK (2 Nov 2026, Round 2; his decision page of 1 Nov: "Upgrades show on the bench")
//
// His playtest of 1 Nov (N162, 38:55-42:08): "Let's buy a magnetic driver. Let's buy a wider brush. Let's buy it all. Let's buy
// it just to see how it would look in the game." On Day 4 the rest held the same four tools (F2416), and no lab had ever
// bought an upgrade and then looked at the bench. This one does, on a lab day at the bench's close-up (a phone on the mat):
//
//   * the models are there (Resources/BenchTools, one per level), each with a material per sub-mesh;
//   * nothing bought: the driver and the brush on the rest are their own models;
//   * each upgrade bought through UpgradeManager.Buy (the Shop's purchase; the Shop itself only sells at closing and saves
//     after, so the lab pays with its own money and saves nothing): at once, the same frame, the tool on the rest is its
//     level-1 model (the Magnetic Driver's red driver, the Wide Brush's wider brush), at home on its seat, picked and ringed by
//     a box that holds what is drawn (the brush's at least a fifth wider than the old one's), its working tip at its origin,
//     the brush still keyed to bend;
//   * still the same tool: picked up, its tip is exactly where the hand puts it (the grip); put down, it flies home to its seat
//     and keeps its look;
//   * bought while it is in the hand: the look waits, then changes as the tool lands on its seat, never mid-stroke;
//   * everything bought: the top levels' models, photographed from the overhead view's close-up and from first person's;
//   * not bought again (a level put back to 0, as a new game would have it): its own model, its own hover box and its own
//     solid, exactly as before.
// The levels and the money are put back after. Fixit Fidget > Bench > Bench 11 - Bought upgrades on the rest (lab, a check).
// Photos and report.txt go to Logs/UpgradedTools/check-<time>/. Nothing is saved in the scene; the lab's own save only.
// ---------------------------------------------------------------------------
public sealed class UpgradedToolsCheck : PlayLab
{
    public const string PendingKey = "FixitFidget.UpgradedToolsCheck";

    protected override string Title => "Bench 11 - bought upgrades on the rest";
    protected override string Tag => "[Upgraded tools check]";

#if UNITY_EDITOR
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void StartFromTheEditor()
    {
        if (PlayerPrefs.GetInt(PendingKey, 0) == 0) return;
        PlayerPrefs.DeleteKey(PendingKey);
        PlayerPrefs.Save();
        if (!CafeLab.Active)
        {
            Debug.LogWarning("[Upgraded tools check] Asked for outside a lab session; it only runs in the lab.");
            return;
        }
        var go = new GameObject("Upgraded tools check (this Play session only)");
        go.AddComponent<UpgradedToolsCheck>().folder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Logs", "UpgradedTools",
            $"check-{DateTime.Now:yyyy-MM-dd_HHmmss}"));
    }
#endif

    const string Phone = "Assets/AssetsPrefabs/PhoneRepair.prefab";
    static readonly Color JobColour = new Color(.95f, .55f, .2f, 1f);

    PlayerMovement movement;
    PlayerInteractor interactor;
    CafeViewMode view;
    PlayerCarry carry;
    ItemInspector inspector;
    CustomerSpawner spawner;
    bool spawnerWas = true, viewTouched, firstPersonWas;
    StationInteractable bench;
    UpgradeManager upgrades;
    UpgradeDefinition driverDef, brushDef;
    int driverWas = -1, brushWas = -1, moneyWas = -1;
    ToolPickup driver, brush;
    GameObject device;
    JobBase job;

    protected override IEnumerator Run()
    {
        yield return Until(() => DayClock.Instance != null && !DayClock.Instance.DayOver && DayClock.Instance.IsOpen && Camera.main != null,
            30f, "the lab's day is open");
        if (!lastWait) yield break;
        movement = FindAnyObjectByType<PlayerMovement>();
        interactor = movement != null ? movement.GetComponent<PlayerInteractor>() : null;
        view = movement != null ? movement.GetComponent<CafeViewMode>() : null;
        carry = movement != null ? movement.GetComponent<PlayerCarry>() : null;
        inspector = movement != null ? movement.GetComponent<ItemInspector>() : null;
        spawner = FindAnyObjectByType<CustomerSpawner>();
        Check(movement != null && interactor != null && view != null && carry != null && inspector != null, "Ace is in the scene");
        if (interactor == null || view == null || carry == null || inspector == null) yield break;
        if (spawner != null) { spawnerWas = spawner.enabled; spawner.enabled = false; }
        foreach (CustomerBrain c in FindObjectsByType<CustomerBrain>(FindObjectsInactive.Exclude)) Destroy(c.gameObject);
        bench = StationInteractable.All.FirstOrDefault(s => s != null && s.IsWorkSurface && s.StandPoint != null);
        upgrades = UpgradeManager.Instance;
        Check(bench != null && BenchStage.Instance != null && upgrades != null && ShopEconomy.Instance != null,
            "the bench and its stage, the upgrades and the till are in the scene");
        if (bench == null || BenchStage.Instance == null || upgrades == null || ShopEconomy.Instance == null) yield break;
        driverDef = Def(UpgradeType.ScrewSpeed);
        brushDef = Def(UpgradeType.ScrubSpeed);
        driver = RestTool(ToolType.Screwdriver);
        brush = RestTool(ToolType.Brush);
        Check(driverDef != null && brushDef != null && driver != null && brush != null,
            $"the Shop sells the Magnetic Driver and the Wide Brush ({Name(driverDef)}, {Name(brushDef)}), and the rest holds a modelled driver and brush");
        if (driverDef == null || brushDef == null || driver == null || brush == null) yield break;
        driverWas = upgrades.LevelOf(driverDef);
        brushWas = upgrades.LevelOf(brushDef);
        moneyWas = ShopEconomy.Instance.Money;
        Note($"As the check began: Magnetic Driver level {driverWas}, Wide Brush level {brushWas}, ${moneyWas} in the till.");

        // The models, one per level.
        foreach ((ToolType tool, UpgradeDefinition def) in new[] { (ToolType.Screwdriver, driverDef), (ToolType.Brush, brushDef) })
            for (int level = 1; level <= def.MaxLevel; level++)
            {
                string model = UpgradedToolLook.ModelName(tool, level);
                bool there = UpgradedToolLook.TryLoad(model, out Mesh mesh, out Material[] materials);
                Check(there && materials != null && materials.Length == mesh.subMeshCount && materials.All(m => m != null),
                    $"{def.upgradeName} level {level}: its model {model} is in Resources/{UpgradedToolLook.Folder}" +
                    (there ? $" ({mesh.subMeshCount} sub-meshes, {materials.Length} materials)" : " (NOT: run Fixit Fidget > Bench > Bench tools 2)"));
            }

        // Nothing bought (a new game).
        upgrades.SetLevel(driverDef, 0);
        upgrades.SetLevel(brushDef, 0);
        yield return Frames(2);
        Mesh driverOwn = driver.ShownMesh, brushOwn = brush.ShownMesh;
        Bounds driverBox = driver.RestBox, brushBox = brush.RestBox;
        Bounds driverSolid = Solid(driver), brushSolid = Solid(brush);
        Check(driver.LookShown == null && brush.LookShown == null && driverOwn != null && brushOwn != null && !IsModel(driverOwn) && !IsModel(brushOwn),
            $"nothing bought: the driver and the brush on the rest are their own models ({MeshName(driver)}, {MeshName(brush)})");

        // The close-up on a phone, from the overhead view.
        yield return OpenCloseUp(false);
        if (job == null) yield break;
        yield return Photo("1-nothing-bought");

        // Bought, one each: the rest changes at once.
        Buy(driverDef, driver, 1);
        yield return Frames(2);
        yield return Photo("2-magnetic-driver-bought");
        Buy(brushDef, brush, 1);
        float wasWide = brushBox.size.x, nowWide = brush.RestBox.size.x;
        Check(nowWide >= wasWide * 1.2f, $"the Wide Brush is picked by a box at least a fifth wider than the old brush's ({nowWide * 1000f:0.0} mm across against {wasWide * 1000f:0.0})");
        yield return Frames(2);
        yield return Photo("3-wide-brush-bought");

        // Still the same tools: the grip and the flight home.
        yield return Grip(driver);
        yield return Grip(brush);

        // Bought while in the hand: the look waits for it to land.
        driver.SetSelected(true);
        yield return Frames(2);
        string inHand = driver.LookShown;
        bool bought = BuyNow(driverDef);
        Check(bought && driver.LookPending && driver.LookShown == inHand,
            $"the Magnetic Driver's level 2 bought while the driver is in the hand: its look waits ({inHand} still)");
        driver.SetSelected(false);
        yield return Await(() => !driver.Returning, 2f);
        yield return Frames(2);
        string level2 = UpgradedToolLook.ModelName(ToolType.Screwdriver, 2);
        bool landedHome = AtHome(driver, out string off);   // first, so 'off' is set whatever the other two say (CS0165)
        Check(!driver.LookPending && driver.LookShown == level2 && landedHome,
            $"...and as it lands on its seat it shows {level2} ({driver.LookShown ?? "its own"}; {off})");

        // Everything bought.
        int guard = 0;
        while (!upgrades.IsMaxed(driverDef) && guard++ < 8) BuyNow(driverDef);
        while (!upgrades.IsMaxed(brushDef) && guard++ < 16) BuyNow(brushDef);
        yield return Frames(2);
        Looks(driver, driverDef.MaxLevel, "everything bought");
        Looks(brush, brushDef.MaxLevel, "everything bought");
        yield return Photo("4-everything-overhead");

        // From first person: the same close-up, opened from the other view.
        inspector.CancelInspection();
        yield return AfterBlend();
        yield return OpenCloseUp(true);
        if (inspector.IsHoldingItem)
        {
            Looks(driver, driverDef.MaxLevel, "everything bought, from first person");
            Looks(brush, brushDef.MaxLevel, "everything bought, from first person");
            yield return Photo("5-everything-first-person");
        }

        // Not bought again (a level put back to 0, as a new game has it): their own models, boxes and solids exactly.
        upgrades.SetLevel(driverDef, 0);
        upgrades.SetLevel(brushDef, 0);
        yield return Frames(2);
        bool ownAgain = driver.ShownMesh == driverOwn && brush.ShownMesh == brushOwn && driver.LookShown == null && brush.LookShown == null;
        bool boxesAgain = Same(driver.RestBox, driverBox) && Same(brush.RestBox, brushBox) && Same(Solid(driver), driverSolid) && Same(Solid(brush), brushSolid);
        Check(ownAgain && boxesAgain && AtHome(driver, out _) && AtHome(brush, out _),
            $"not bought again (a new game): the old driver and brush are back, their hover boxes and solids exactly as before{(boxesAgain ? "" : " (NOT the same boxes)")}");
        yield return Photo("6-not-bought-again");

        inspector.CancelInspection();
        yield return AfterBlend();
    }

    // ---------- the steps ----------

    UpgradeDefinition Def(UpgradeType type) =>
        upgrades.Catalogue != null ? upgrades.Catalogue.FirstOrDefault(d => d != null && d.type == type && d.MaxLevel > 0) : null;

    static ToolPickup RestTool(ToolType type) =>
        FindObjectsByType<ToolPickup>(FindObjectsInactive.Exclude).FirstOrDefault(t => t != null && t.tool == type && !t.IsStandIn);

    static string Name(UpgradeDefinition def) => def != null ? $"{def.name}, {def.MaxLevel} levels" : "missing";

    // One purchase at the Shop's price, the lab paying: the money in and straight out again (UpgradeManager.Buy takes it).
    bool BuyNow(UpgradeDefinition def)
    {
        if (upgrades.IsMaxed(def)) return false;
        ShopEconomy.Instance.AddMoney(def.CostAt(upgrades.LevelOf(def)));
        return upgrades.Buy(def);
    }

    // Bought, and looked at in the same frame: the rest changes at once (UpgradeManager.LevelsChanged).
    void Buy(UpgradeDefinition def, ToolPickup tool, int level)
    {
        int before = upgrades.LevelOf(def);
        bool bought = BuyNow(def);
        Check(bought && upgrades.LevelOf(def) == before + 1, $"{def.upgradeName} bought at the Shop's price (level {before} to {upgrades.LevelOf(def)})");
        Looks(tool, level, def.upgradeName + " bought, the same frame");
    }

    // What the rest shows for a tool at a level: its model, at home on its seat, picked by a box holding what's drawn, its tip at
    // its origin; the brush still bends.
    void Looks(ToolPickup tool, int level, string label)
    {
        string want = UpgradedToolLook.ModelName(tool.tool, level);
        Mesh expected = null;
        bool found = want != null && UpgradedToolLook.TryLoad(want, out expected, out _);
        Mesh shown = tool.ShownMesh;
        bool model = want == null ? tool.LookShown == null && !IsModel(shown) : found && tool.LookShown == want && shown == expected;
        bool home = AtHome(tool, out string off);
        bool holds = HoldsDrawn(tool, out string sticks);
        bool tip = shown != null && Mathf.Abs(shown.bounds.min.y) < .001f;
        Check(model && home && holds && tip,
            $"{label}: the {tool.displayName} on the rest is {want ?? "its own model"} ({MeshName(tool)}); at home on its seat ({off}); " +
            $"picked by a box that holds what's drawn{(holds ? "" : " (NOT: " + sticks + ")")}; its working tip at its origin " +
            $"({(shown != null ? (shown.bounds.min.y * 1000f).ToString("0.0") : "?")} mm)");
        if (tool.tool == ToolType.Brush) Check(tool.BendKeyFound, $"{label}: the brush it shows bends (its Bend key)");
    }

    // Picked up and put down: the tip where the hand puts it, then home to its seat with the same look.
    IEnumerator Grip(ToolPickup tool)
    {
        Camera cam = Camera.main;
        string look = tool.LookShown;
        Vector3 at = FocusNameUI.TopOf(job.gameObject);
        tool.SetSelected(true);
        yield return Frames(1);
        tool.HoldAt(at, Vector3.up, cam, true, false, Time.deltaTime);
        float off = (tool.transform.position - at).magnitude;
        Check(tool.InHand && off < .0002f, $"the {tool.displayName} ({look ?? "its own"}) in the hand: its working tip is where the hand puts it ({off * 1000f:0.00} mm off)");
        yield return Frames(1);
        tool.SetSelected(false);
        yield return Await(() => !tool.Returning, 2f);
        yield return Frames(1);
        Check(AtHome(tool, out string where) && tool.LookShown == look, $"put down, it flies home to its seat and keeps its look ({tool.LookShown ?? "its own"}; {where})");
    }

    IEnumerator OpenCloseUp(bool firstPerson)
    {
        if (device == null)
        {
            device = Make(Phone, out job);
            if (device == null || job == null) yield break;
            yield return Frames(2);
            carry.TryPickUp(job);
            PutAce(bench.StandPoint.position, bench.StandPoint.eulerAngles.y);
            yield return Seconds(.8f);
            bench.Interact(interactor);
            Check(StationInteractable.BenchHolds(job), "a phone set down on the bench");
            yield return Seconds(.6f);
        }
        if (!viewTouched) { viewTouched = true; firstPersonWas = view.FirstPersonSelected; }
        view.SetFirstPerson(firstPerson);
        yield return AfterBlend();
        bool opened = inspector.BeginInspection(job);
        Check(opened, $"the close-up opens on it from {(firstPerson ? "first person" : "the overhead view")}");
        if (!opened) yield break;
        yield return AfterBlend();
        yield return Seconds(1.1f);   // past the close-up's half-second re-measure
    }

    GameObject Make(string path, out JobBase made)
    {
        made = null;
        GameObject prefab = null;
#if UNITY_EDITOR
        prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
#endif
        if (prefab == null) { Check(false, "loads " + path); return null; }
        GameObject go = Instantiate(prefab, bench.StandPoint.position + Vector3.up * 1.2f, Quaternion.identity);
        var definition = go.GetComponent<DeviceDefinition>();
        made = go.GetComponent<JobBase>();
        DeviceFault fault = definition != null ? definition.GetFault(0) : null;
        if (definition == null || made == null || fault == null) { Check(false, path + " has a definition, a job and a first fault"); return go; }
        definition.ApplyFault(0);
        made.Configure(new Job
        {
            kind = JobKind.Repair, devicePrefab = prefab, deviceName = definition.displayName, faultIndex = 0,
            faultType = fault.type, faultDescription = fault.description, payout = fault.payout, number = 1, color = JobColour
        });
        return go;
    }

    void PutAce(Vector3 at, float yaw)
    {
        var cc = movement.GetComponent<CharacterController>();
        at.y = movement.transform.position.y;
        bool was = cc != null && cc.enabled;
        if (cc != null) cc.enabled = false;
        movement.transform.SetPositionAndRotation(at, Quaternion.Euler(0f, yaw, 0f));
        if (cc != null) cc.enabled = was;
        view.LookTo(yaw, 10f);
    }

    IEnumerator AfterBlend()
    {
        yield return Frames(3);
        CinemachineBrain brain = Camera.main != null ? Camera.main.GetComponent<CinemachineBrain>() : null;
        yield return Await(() => brain == null || !brain.IsBlending, 4f);
        yield return Frames(3);
    }

    // ---------- measures ----------

    static bool IsModel(Mesh mesh)
    {
        if (mesh == null) return false;
        foreach (ToolType tool in new[] { ToolType.Screwdriver, ToolType.Brush })
            for (int level = 1; level <= 3; level++)
                if (UpgradedToolLook.TryLoad(UpgradedToolLook.ModelName(tool, level), out Mesh m, out _) && m == mesh) return true;
        return false;
    }

    static string MeshName(ToolPickup tool) => tool.ShownMesh != null ? tool.ShownMesh.name : "no mesh";

    static bool AtHome(ToolPickup tool, out string off)
    {
        Pose home = tool.HomePose;
        float d = (tool.transform.position - home.position).magnitude, a = Quaternion.Angle(tool.transform.rotation, home.rotation);
        off = $"{d * 1000f:0.00} mm, {a:0.00}° from its seat";
        return !tool.InHand && !tool.Returning && d < .0005f && a < .5f;
    }

    // The tool's pick box (RestBox, its own frame at home, 2 mm round) holds every corner of each mesh it draws.
    static bool HoldsDrawn(ToolPickup tool, out string sticks)
    {
        sticks = "";
        Bounds box = tool.RestBox;
        box.Expand(.004f);
        Quaternion unturn = Quaternion.Inverse(tool.transform.rotation);
        foreach (Renderer r in tool.GetComponentsInChildren<Renderer>())
        {
            if (!DeviceBounds.Counts(r) || r.GetComponent<BenchOutlineHull>() != null) continue;
            MeshFilter filter = r.GetComponent<MeshFilter>();
            Mesh mesh = r is SkinnedMeshRenderer skinned ? skinned.sharedMesh : filter != null ? filter.sharedMesh : null;
            if (mesh == null) continue;
            Bounds b = mesh.bounds;
            for (int i = 0; i < 8; i++)
            {
                Vector3 corner = b.center + Vector3.Scale(b.extents, new Vector3((i & 1) == 0 ? -1f : 1f, (i & 2) == 0 ? -1f : 1f, (i & 4) == 0 ? -1f : 1f));
                Vector3 local = unturn * (r.transform.TransformPoint(corner) - tool.transform.position);
                if (!box.Contains(local)) { sticks = $"{r.name}'s corner at ({local.x * 1000f:0}, {local.y * 1000f:0}, {local.z * 1000f:0}) mm"; return false; }
            }
        }
        return true;
    }

    static Bounds Solid(ToolPickup tool)
    {
        BoxCollider box = tool.GetComponent<BoxCollider>();
        return box != null ? new Bounds(box.center, box.size) : default;
    }

    static bool Same(Bounds a, Bounds b) => (a.center - b.center).magnitude < 1e-5f && (a.size - b.size).magnitude < 1e-5f;

    protected override void Restore()
    {
        if (upgrades != null)
        {
            if (driverDef != null && driverWas >= 0) upgrades.SetLevel(driverDef, driverWas);
            if (brushDef != null && brushWas >= 0) upgrades.SetLevel(brushDef, brushWas);
        }
        if (moneyWas >= 0 && ShopEconomy.Instance != null) ShopEconomy.Instance.SetMoney(moneyWas);
        if (driver != null && driver.InHand) driver.SetSelected(false);
        if (brush != null && brush.InHand) brush.SetSelected(false);
        if (inspector != null && inspector.IsHoldingItem) inspector.CancelInspection();
        if (job != null) foreach (DropSpot spot in FindObjectsByType<DropSpot>()) spot.Release(job);
        if (device != null) Destroy(device);
        if (viewTouched && view != null) view.SetFirstPerson(firstPersonWas);
        if (spawner != null) spawner.enabled = spawnerWas;
    }
}
