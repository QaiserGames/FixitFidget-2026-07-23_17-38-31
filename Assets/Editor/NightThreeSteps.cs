using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

// NIGHT 3, THE CONES: THE STACK BY THE ROAD WORKS, HIS THIRD CORNER, THE SHELF'S PLACE (16 Nov 2026; the lead's brief and calls)
//
//   Fixit Fidget > Night > Night 3 1 - Put the cones by the road works and in his corner (Edit Mode)
//     Adds "26 - Night 3 (the cones)" under the café layout (a copy of Night 2 1's way):
//       * the cones: two spare POLYGON City cones (SM_Prop_Cone_01), one stacked on the other, standing in the road works' own line
//         at the south end of West Street (NightEdges' "1 - West street, south end"), one cone's gap past the last of the works'
//         three (which stay where they are: they are the works'). A NightTrophy for "street.cones" (taken outdoors, no sight test),
//         with a trigger to be found by and a solid box of its own: the works are night-only, and so is the stack (it goes on
//         NightWalk's night-only list, so by day the street is as it was);
//       * his cones: two cones on the pavement beside the trash can at the bins (NightZeroSet.cornerCones), switched off, one box
//         of collision for both; he sets them out on his line ("They're not police. Worse. Management.") the night Ace brings them;
//       * Ace's shelf: a place for the cones (the stack at 0.42 m tall, beside the gnome's place; NightShelfTake hands it back at
//         the street's size).
//     Running it again rebuilds all three. Run it again after Bins 1, Night 1 or Night walk 2 is run again (they rebuild the bins,
//     the shelf and the works from scratch). Photos (from the street at eye height and from the roof, both views) and notes go to
//     Logs/Night/night-three-setup-<time>/. Save the scene yourself once the diff is read.
//   ... > Night 3 1 - Take them out again
//   ... > Night 3 1 - Check the scene: what the step put in, where it stands and that it is clear of the works and the walks.
//   ... > Night 3 - Play from Day 3's recap (lab): by hand, from a made-up Day 3 (the gnome and the cups given).
//   ... > Night 3 - Play check (lab, drives itself): NightThreeCheck, Day 3's recap through Night 3 to Day 4's morning.
internal static class NightThreeSteps
{
    const string Tag = "[Night 3] ";
    const string Menu = "Fixit Fidget/Night/";
    const string LayoutRoot = "ACE'S CAFE - layout study 02";
    const string GroupName = "26 - Night 3 (the cones)";
    const string ConePath = "Assets/Synty/PolygonCity/Prefabs/Props/SM_Prop_Cone_01.prefab";
    const string ConeName = "SM_Prop_Cone_01";
    const string SiteName = "1 - West street, south end";
    const string StackName = "The cones (two spares by the road works, night only)";
    const string StackVisualName = "Two cones, stacked";
    const string CornerName = "His cones (what Ace has brought him)";
    const string ShelfCopyName = "The cones (on the shelf)";

    // NightEdges lays the south works out on a line along x at z -43 (its open ground x -20 to -7.25, the ground -0.28), its own
    // three cones 1.5 m apart from 4.5 m west of the line's middle, 0.95 m in from the barriers. The fall-back, should its cones
    // not be found by name: one cone's gap past the third, the stack's foot.
    static readonly Vector3 FallbackFoot = new Vector3(-12.125f, -.28f, -42.05f);
    // One empty cone's place between the works' last cone and the stack, so it reads as spares set aside, not the works' row.
    const float GapPlaces = 2f;
    // The top cone rides up on the one under it by this share of a cone's height (stacked cones nest).
    const float StackLift = .14f;
    // His cones: this far apart, and the first this far out from the trash can's side.
    const float CornerSpacing = .5f, CornerOff = .35f;
    // The shelf's copy: this tall, beside the gnome's place (the shelf's own frame: x -0.3, 0.115 m in from its face).
    const float ShelfTall = .42f;
    static readonly Vector3 ShelfPlace = new Vector3(-.3f, 0f, -.115f);

    // ================================================================== put it in the scene

    [MenuItem(Menu + "Night 3 1 - Put the cones by the road works and in his corner (Edit Mode)")]
    static void SetUp()
    {
        var report = new StringBuilder("Night 3 1 - put the cones by the road works and in his corner\n"
            + DateTime.Now.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture) + "\n\n");
        try
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Edit Mode only.");
            CityPackChecks.RequireScene();
            GameObject layout = Layout();
            NightZeroSet set = CityPackChecks.InScene<NightZeroSet>().FirstOrDefault();
            if (set == null) throw new InvalidOperationException("The bins aren't in the scene (Bins 1 - Put the back door and the bins behind the café).");
            if (set.cornerGnome == null) throw new InvalidOperationException("His corner on the trash can isn't on the bins' set (Bins 1).");
            TrophyShelf shelf = CityPackChecks.InScene<TrophyShelf>().FirstOrDefault();
            if (shelf == null) throw new InvalidOperationException("Ace's trophy shelf isn't in the scene (Night 1 - Put Grace's gnome and Ace's trophy shelf in the scene).");
            NightWalk walk = layout.GetComponentInChildren<NightWalk>(true);
            if (walk == null) throw new InvalidOperationException("There is no night walk in the scene (Night walk 1).");
            Transform site = Site(layout);
            if (site == null) throw new InvalidOperationException($"The road works at the south end of West Street (\"{SiteName} ...\" under \"{NightEdges.WorksName}\") " +
                                                                  "aren't in the scene (Night walk 2 - Build the edges).");
            var conePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(ConePath);
            if (conePrefab == null) throw new InvalidOperationException($"POLYGON City's cone isn't in the project ({ConePath}).");

            Undo.IncrementCurrentGroup();
            int undoGroup = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName("Night 3 1 - the cones");
            TakeOutOld(layout, set, shelf, walk, report);

            var group = new GameObject(GroupName);
            Undo.RegisterCreatedObjectUndo(group, "Night 3 group");
            group.transform.SetParent(layout.transform, false);
            group.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);

            // ---------- the stack, in the works' line, one cone's gap past their last ----------
            (Vector3 foot, Vector3 along, string how) = StackFoot(site);
            report.AppendLine("The works: " + how);
            var stack = new GameObject(StackName);
            stack.transform.SetParent(group.transform, false);
            stack.transform.SetPositionAndRotation(foot, Quaternion.LookRotation(along, Vector3.up));
            GameObject visual = Stack(stack.transform, StackVisualName, conePrefab);
            Bounds stackB = BoundsOf(visual);
            var reach = stack.AddComponent<BoxCollider>();
            reach.isTrigger = true;
            reach.center = stack.transform.InverseTransformPoint(stackB.center);
            reach.size = new Vector3(1f, Mathf.Max(.8f, stackB.size.y), 1f);
            var solid = stack.AddComponent<BoxCollider>();
            solid.center = stack.transform.InverseTransformPoint(stackB.center);
            solid.size = Rotated(stackB.size, stack.transform.rotation);
            var trophy = stack.AddComponent<NightTrophy>();
            trophy.thingId = LodgerStory.Cones;
            trophy.visual = visual;
            trophy.needsSight = false;
            // Night only, as the works are: by day the street is as it was (NightWalk switches it on at nightfall, off at dawn).
            Undo.RecordObject(walk, "Night 3 1 - night only");
            walk.nightOnly = walk.nightOnly.Where(g => g != null).Append(stack).Distinct().ToArray();
            EditorUtility.SetDirty(walk);
            stack.SetActive(false);
            report.AppendLine($"The cones: two {ConeName} stacked ({F(stackB.size.x)} x {F(stackB.size.y)} x {F(stackB.size.z)} m), their foot at {V(foot)}, " +
                              $"in the works' line; a trigger to be found by ({F(reach.size.x)} x {F(reach.size.y)} x {F(reach.size.z)} m) and a solid box of their own. " +
                              $"Night only: on NightWalk's night-only list ({walk.nightOnly.Length} objects), switched off in the scene.");
            report.AppendLine(ClearOfTheWorks(site, stackB));

            // ---------- his cones, beside the trash can (off) ----------
            Bounds canB = TrashCanBounds(set, set.cornerGnome.transform.position);
            float side = Mathf.Sign(canB.center.x - set.Bins.x);
            if (Mathf.Approximately(side, 0f)) side = 1f;
            var corner = new GameObject(CornerName);
            corner.transform.SetParent(group.transform, false);
            float ground = canB.min.y;
            corner.transform.SetPositionAndRotation(new Vector3(canB.center.x + side * (canB.extents.x + CornerOff), ground, canB.center.z), Quaternion.identity);
            for (int i = 0; i < 2; i++)
            {
                GameObject cone = Piece(corner.transform, $"Cone {i + 1}", conePrefab);
                cone.transform.localPosition = new Vector3(side * i * CornerSpacing, 0f, 0f);
                cone.transform.localRotation = Quaternion.Euler(0f, 20f + i * 47f, 0f);
                Bounds coneB = BoundsOf(cone);
                cone.transform.position += new Vector3(0f, ground + .002f - coneB.min.y, 0f);
            }
            Bounds cornerB = BoundsOf(corner);
            var cornerSolid = corner.AddComponent<BoxCollider>();
            cornerSolid.center = corner.transform.InverseTransformPoint(cornerB.center);
            cornerSolid.size = cornerB.size;
            corner.SetActive(false);
            Undo.RecordObject(set, "Night 3 1 - his cones");
            set.cornerCones = corner;
            EditorUtility.SetDirty(set);
            report.AppendLine($"His cones: two {ConeName} on the pavement beside the trash can (the can x {F(canB.min.x)} to {F(canB.max.x)}; the cones x {F(cornerB.min.x)} " +
                              $"to {F(cornerB.max.x)}, z {F(cornerB.min.z)} to {F(cornerB.max.z)}), one box of collision for both, switched off until he sets them out.");
            report.AppendLine(ClearOfTheWalks(cornerB, set));

            // ---------- Ace's shelf: a place for the cones ----------
            GameObject copy = Stack(shelf.transform, ShelfCopyName, conePrefab);
            Undo.RegisterCreatedObjectUndo(copy, "Night 3 1 - the cones' place on the shelf");
            copy.transform.localRotation = Quaternion.identity;
            Bounds full = BoundsOf(copy);
            float scale = ShelfTall / Mathf.Max(.01f, full.size.y);
            copy.transform.localScale = Vector3.one * scale;
            Vector3 place = shelf.transform.TransformPoint(ShelfPlace);
            SitOn(copy, new Vector3(place.x, shelf.transform.position.y, place.z), place);
            copy.SetActive(false);
            Undo.RecordObject(shelf, "Night 3 1 - the shelf's slots");
            shelf.slots = shelf.slots.Where(s => s != null && s.thingId != LodgerStory.Cones)
                .Append(new TrophyShelf.Slot { thingId = LodgerStory.Cones, shown = copy }).ToArray();
            EditorUtility.SetDirty(shelf);
            report.AppendLine($"Ace's shelf: a place for the cones at {V(BoundsOf(copy).center)}, at {F(scale)}x ({F(ShelfTall)} m tall), beside the gnome's place, " +
                              $"hidden until the ledger puts them there. The shelf now has {shelf.slots.Length} places.");

            Undo.CollapseUndoOperations(undoGroup);
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());

            // ---------- photos, by day light, with the night's pieces switched on for them ----------
            string folder = LogFolder("night-three-setup");
            var works = site.parent != null ? site.parent.gameObject : site.gameObject;
            bool worksWere = works.activeSelf;
            var nightGroup = works.transform.parent != null ? works.transform.parent.gameObject : null;
            bool nightWas = nightGroup != null && nightGroup.activeSelf;
            stack.SetActive(true);
            corner.SetActive(true);
            copy.SetActive(true);
            works.SetActive(true);
            if (nightGroup != null) nightGroup.SetActive(true);
            try
            {
                Vector3 s0 = stackB.center;
                Vector3 back = -along.normalized;
                // Eye height from the street (as first person sees it), and from the roof (the overhead view's own tilt).
                NightWalkSteps.Capture(Path.Combine(folder, "1-the-stack-eye-height.png"), s0 + new Vector3(0f, 0f, 3.2f) + Vector3.up * 1.2f + back * .8f, s0, 55f, false);
                NightWalkSteps.Capture(Path.Combine(folder, "2-the-stack-from-the-roof.png"), s0 + new Vector3(4f, 11f, 9f), s0, 45f, true);
                Vector3 k = cornerB.center;
                NightWalkSteps.Capture(Path.Combine(folder, "3-his-cones-eye-height.png"), k + new Vector3(.6f, 1.15f, 3.2f), k + Vector3.up * .25f, 55f, false);
                NightWalkSteps.Capture(Path.Combine(folder, "4-his-corner-from-the-roof.png"), new Vector3(3.6f, 9f, 28f), new Vector3(3.4f, .6f, 19f), 45f, true);
                Vector3 c0 = shelf.transform.position + new Vector3(0f, .2f, -.12f);
                NightWalkSteps.Capture(Path.Combine(folder, "5-shelf-with-the-cones.png"), new Vector3(c0.x + .25f, 1.7f, 15.3f), c0, 50f, false);
            }
            finally
            {
                stack.SetActive(false);
                corner.SetActive(false);
                copy.SetActive(false);
                works.SetActive(worksWere);
                if (nightGroup != null) nightGroup.SetActive(nightWas);
            }
            report.AppendLine();
            report.AppendLine("Photos: 1-2 the stack by the south works (eye height, the roof), 3-4 his cones by the trash can (as after Night 3), 5 Ace's shelf with the cones.");
            report.AppendLine("The scene changed: read the diff, then save it (Ctrl+S). Edit > Undo takes it all out again. Then Night 3 1 - Check the scene.");
            File.WriteAllText(Path.Combine(folder, "report.txt"), report.ToString());
            Selection.activeGameObject = stack;
            Debug.Log(Tag + "Put the cones by the road works, in his corner and on the shelf. " + folder + "\n" + report);
        }
        catch (Exception e)
        {
            Debug.LogError(Tag + "Putting the cones in FAILED: " + e.Message + "\n" + report + "\n" + e);
        }
    }

    [MenuItem(Menu + "Night 3 1 - Take them out again")]
    static void TakeOut()
    {
        var report = new StringBuilder();
        try
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Edit Mode only.");
            CityPackChecks.RequireScene();
            GameObject layout = Layout();
            Undo.IncrementCurrentGroup();
            int undoGroup = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName("Night 3 1 - take them out");
            TakeOutOld(layout, CityPackChecks.InScene<NightZeroSet>().FirstOrDefault(), CityPackChecks.InScene<TrophyShelf>().FirstOrDefault(),
                layout.GetComponentInChildren<NightWalk>(true), report);
            Undo.CollapseUndoOperations(undoGroup);
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            Debug.Log(Tag + "Took the cones, his cones and the cones' place on the shelf out (Edit > Undo puts them back).\n" + report);
        }
        catch (Exception e) { Debug.LogError(Tag + "FAILED: " + e.Message); }
    }

    static void TakeOutOld(GameObject layout, NightZeroSet set, TrophyShelf shelf, NightWalk walk, StringBuilder report)
    {
        Transform old = layout.transform.Find(GroupName);
        if (walk != null && walk.nightOnly.Any(g => g == null || old != null && g.transform.IsChildOf(old)))
        {
            Undo.RecordObject(walk, "Night 3 1 - night only");
            walk.nightOnly = walk.nightOnly.Where(g => g != null && (old == null || !g.transform.IsChildOf(old))).ToArray();
            EditorUtility.SetDirty(walk);
        }
        if (old != null)
        {
            Undo.DestroyObjectImmediate(old.gameObject);
            report.AppendLine("Took the old group out first (it is rebuilt from scratch).");
        }
        if (set != null && set.cornerCones != null)
        {
            Undo.RecordObject(set, "Night 3 1 - his cones");
            set.cornerCones = null;
            EditorUtility.SetDirty(set);
        }
        if (shelf != null)
        {
            Transform copy = shelf.transform.Find(ShelfCopyName);
            if (copy != null) Undo.DestroyObjectImmediate(copy.gameObject);
            if (shelf.slots.Any(s => s != null && s.thingId == LodgerStory.Cones))
            {
                Undo.RecordObject(shelf, "Night 3 1 - the shelf's slots");
                shelf.slots = shelf.slots.Where(s => s != null && s.thingId != LodgerStory.Cones).ToArray();
                EditorUtility.SetDirty(shelf);
            }
        }
    }

    // ================================================================== check the scene

    [MenuItem(Menu + "Night 3 1 - Check the scene")]
    static void CheckScene()
    {
        var report = new StringBuilder("Night 3 1 - check the scene\n");
        int checks = 0, failures = 0;
        void Check(bool ok, string what)
        {
            checks++;
            if (!ok) failures++;
            report.AppendLine((ok ? "PASS  " : "FAIL  ") + what);
        }
        try
        {
            CityPackChecks.RequireScene();
            GameObject layout = Layout();
            Transform group = layout.transform.Find(GroupName);
            Check(group != null, $"\"{GroupName}\" is in the scene (Night 3 1)");
            NightTrophy[] trophies = CityPackChecks.InScene<NightTrophy>().Where(t => t.thingId == LodgerStory.Cones).ToArray();
            Check(trophies.Length == 1, $"one stack of cones to take ({trophies.Length})");
            NightTrophy trophy = trophies.FirstOrDefault();
            NightWalk walk = layout.GetComponentInChildren<NightWalk>(true);
            Transform site = Site(layout);
            Check(site != null, $"the south works are in the scene (\"{SiteName}\", Night walk 2)");
            if (trophy != null)
            {
                Collider[] colliders = trophy.GetComponents<Collider>();
                Check(trophy.visual != null && trophy.visual.activeSelf && trophy.visual.GetComponentsInChildren<Renderer>(true).Length >= 2,
                    "the stack's two cones are its visual");
                Check(colliders.Any(c => c.isTrigger && c.enabled) && colliders.Any(c => !c.isTrigger && c.enabled),
                    "a trigger to be found by, and a solid box of its own (the works' collision is the works')");
                Check(!trophy.needsSight && trophy.gameObject.layer == 0, "taken outdoors (no sight test), on the Default layer");
                Check(walk != null && walk.nightOnly.Contains(trophy.gameObject) && !trophy.gameObject.activeSelf,
                    "night only, as the works are: on NightWalk's night-only list, off in the scene");
                if (site != null)
                {
                    List<Transform> works = WorksCones(site);
                    Check(works.Count == 3, $"the works' own three cones still stand ({works.Count})");
                    Bounds b = BoundsOf(trophy.visual);
                    float nearest = works.Count == 0 ? 99f : works.Min(c => Vector2.Distance(new Vector2(c.position.x, c.position.z), new Vector2(b.center.x, b.center.z)));
                    Check(nearest >= 1.2f && nearest <= 4f, $"the stack stands apart from the works' cones, by their line ({F(nearest)} m from the nearest)");
                    Check(Mathf.Abs(b.min.y - (works.Count > 0 ? works.Min(c => BoundsOf(c.gameObject).min.y) : FallbackFoot.y)) < .1f,
                        $"on the same ground as the works' cones (its foot at {F(b.min.y)} m)");
                }
            }
            NightZeroSet set = CityPackChecks.InScene<NightZeroSet>().FirstOrDefault();
            Check(set != null && set.cornerCones != null && set.cornerCones.transform.childCount == 2 && !set.cornerCones.activeSelf,
                "his corner has two cones, switched off (he sets them out the night Ace brings them)");
            if (set != null && set.cornerCones != null)
            {
                bool all = true;
                set.cornerCones.SetActive(true);
                try { report.AppendLine("  " + ClearOfTheWalks(BoundsOf(set.cornerCones), set)); }
                finally { set.cornerCones.SetActive(false); }
                foreach (Transform cone in set.cornerCones.transform) all &= cone.gameObject.activeSelf;
                Check(all && set.cornerCones.GetComponent<BoxCollider>() != null, "both cones stand in it, with one box of collision");
            }
            TrophyShelf shelf = CityPackChecks.InScene<TrophyShelf>().FirstOrDefault();
            TrophyShelf.Slot slot = shelf != null ? shelf.slots.FirstOrDefault(s => s != null && s.thingId == LodgerStory.Cones) : null;
            Check(slot != null && slot.shown != null && !slot.shown.activeSelf, "Ace's shelf has a place for the cones, empty in the scene");
            foreach (NightThing thing in NightThings.All)
                Check(shelf != null && shelf.slots.Any(s => s != null && s.thingId == thing.id && s.shown != null), $"the shelf has a place for {thing.name}");
        }
        catch (Exception e) { Check(false, "the check ran to its end (" + e.Message + ")"); }
        report.AppendLine($"{checks} checks, {failures} failed.");
        if (failures == 0) Debug.Log(Tag + $"Scene check: all {checks} passed.\n" + report);
        else Debug.LogError(Tag + $"Scene check: {failures} of {checks} FAILED.\n" + report);
    }

    // ================================================================== the labs

    [MenuItem(Menu + "Night 3 - Play from Day 3's recap (lab)")]
    static void PlayFromTheRecap() => StartLab(false);

    [MenuItem(Menu + "Night 3 - Play check (lab, drives itself)")]
    static void PlayCheck() => StartLab(true);

    [MenuItem(Menu + "Night 3 1 - Put the cones by the road works and in his corner (Edit Mode)", true)]
    [MenuItem(Menu + "Night 3 1 - Take them out again", true)]
    [MenuItem(Menu + "Night 3 - Play from Day 3's recap (lab)", true)]
    [MenuItem(Menu + "Night 3 - Play check (lab, drives itself)", true)]
    static bool CanPlay() => !EditorApplication.isPlayingOrWillChangePlaymode;

    static void StartLab(bool check)
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        try
        {
            CityPackChecks.RequireScene();
            if (Layout().transform.Find(GroupName) == null)
                Debug.LogWarning(Tag + "The cones aren't in the scene yet (Night 3 1): he'll have nothing to ask for, and the night is quiet.");
        }
        catch (Exception e)
        {
            Debug.LogError(Tag + e.Message);
            return;
        }
        string path = Path.Combine(Application.persistentDataPath, CafeLab.SaveFileName);
        SaveCheckpointStorage.Write(path, DayThreeRecap());
        PlayerPrefs.SetInt(CafeLab.PendingKey, 1);
        PlayerPrefs.SetInt(CafeLab.AutopilotKey, 0);
        if (check) PlayerPrefs.SetInt(NightThreeCheck.PendingKey, 1);
        else PlayerPrefs.DeleteKey(NightThreeCheck.PendingKey);
        PlayerPrefs.DeleteKey(NightZeroCheck.PendingKey);
        PlayerPrefs.DeleteKey(NightOneCheck.PendingKey);
        PlayerPrefs.DeleteKey(NightTwoCheck.PendingKey);
        PlayerPrefs.Save();
        Debug.Log(Tag + (check
            ? "Night 3 play check: it drives itself from Day 3's recap to Day 4's morning (a few minutes). Keep the Game view in front and leave the mouse and keyboard alone."
            : "Night 3 lab: Day 3's recap, after Night 2 (the gnome and the cups given, Nerve and Soft feet). Its button leads into Night 3: " +
              "the bins, his verdict, and the cones (by the road works at the south end of West Street).")
            + $" Test save {path}; your playtest save is not used.");
        // Her new house as it ships (16 Nov 2026), as the Night 2 lab has it: the way to the works passes her street front.
        GraceHomeLab.UseTheNewHouseNextPlay();
        EditorApplication.EnterPlaymode();
    }

    /// <summary>
    /// A made-up Day 3, after Night 2 (NightTwoSteps.DayTwoRecap, and Night 2 as its play check plays it): the cups given (Soft feet;
    /// her cups faced on Day 3, held; the officer's question asked that day, kept), and his next favour the cones, not asked yet. A
    /// save from before the cones were in the game: his first pages without the parking page (it comes with the cones' ask).
    /// </summary>
    internal static SaveData DayThreeRecap()
    {
        SaveData data = NightTwoSteps.DayTwoRecap(0);
        data.day = 3;
        data.money = 214;
        data.recap = new RecapSaveData
        {
            day = 3, peopleServed = 5, ordersCompleted = 5, repairs = 1, drinks = 4, perfect = 1, tips = 4, earned = 83,
            closingTill = 214, elapsedSeconds = 360f,
        };
        RegularMemoryData grace = data.regularMemories[0];
        grace.visits = 3;
        grace.lastSeenDay = 3;
        RegularMemoryData officer = data.regularMemories.Length > 1 ? data.regularMemories[1] : null;
        if (officer != null)
        {
            officer.visits = 2;
            officer.lastSeenDay = 3;
        }
        var facts = data.notebook.Where(f => f != null && f.id != "lodger.page.parking").ToList();
        void Add(NotebookFactData fact, int day)
        {
            if (fact == null || facts.Any(f => f.id == fact.id)) return;
            fact.day = day;
            facts.Add(fact);
        }
        Add(NightThings.Mentioned(NightThings.CupsOfGrace, NotebookEntries.GraceName), 2);
        Add(NightThings.Taken(NightThings.CupsOfGrace, NotebookEntries.GraceName, forHim: true), 2);
        OfficerStory.Question asked = OfficerStory.Find("officer.description");
        if (asked != null) Add(OfficerStory.Asked(asked, OfficerStory.DefaultName), 3);
        data.notebook = facts.ToArray();
        data.night = new NightSaveData
        {
            nights = 2,
            trophies = new[] { NightThings.GraceGnome, NightThings.GraceCups },
            deeds = new[]
            {
                new NightDeedData { thing = NightThings.GraceGnome, owner = GraceCameraEpisode.ProfileId, night = 1, faced = true, cracked = false, facedDay = 2 },
                new NightDeedData { thing = NightThings.GraceCups, owner = GraceCameraEpisode.ProfileId, night = 2, faced = true, cracked = false, facedDay = 3 },
            },
            metHim = true,
            warmth = 2,   // two replies tonight, +1 each, stay under the cap (NightSaveData.MaxWarmth 5)
            lessons = new[] { LodgerStory.Nerve, LodgerStory.Feet },
            given = new[] { NightThings.GraceGnome, NightThings.GraceCups },
            favour = LodgerStory.Cones,
            askedOn = 0,
            lastAsked = 0,
            skips = 0,
            questions = asked != null ? new[] { new QuestionData { id = asked.id, who = OfficerStory.ProfileId, day = 3, cracked = false } } : new QuestionData[0],
            scares = 1,
            nerveGrown = true,
        };
        return data;
    }

    // A check request that never became a Play session must not make the next lab session a check.
    [InitializeOnLoadMethod]
    static void ClearStaleCheckRequest()
    {
        if (!EditorApplication.isPlayingOrWillChangePlaymode && PlayerPrefs.HasKey(NightThreeCheck.PendingKey))
        {
            PlayerPrefs.DeleteKey(NightThreeCheck.PendingKey);
            PlayerPrefs.Save();
        }
    }

    // ================================================================== helpers

    // The south works' site (NightEdges): "1 - West street, south end (a burst water main)" under the works' root.
    static Transform Site(GameObject layout) => layout.GetComponentsInChildren<Transform>(true)
        .FirstOrDefault(t => t.name.StartsWith(SiteName, StringComparison.Ordinal) && t.parent != null && t.parent.name == NightEdges.WorksName);

    // The works' own cones at that site (POLYGON City's SM_Prop_Cone_01, named as the prefab), in the order of their line.
    static List<Transform> WorksCones(Transform site) => site.GetComponentsInChildren<Transform>(true)
        .Where(t => t.parent == site && t.name.StartsWith(ConeName, StringComparison.Ordinal)).ToList();

    // Where the stack's foot goes: in the works' cones' own line, one empty place past the last of them toward the street's middle
    // (the line's middle, where the barriers' row is centred), at their ground. The direction along their line, and how it was found.
    static (Vector3 foot, Vector3 along, string how) StackFoot(Transform site)
    {
        List<Transform> cones = WorksCones(site);
        if (cones.Count >= 2)
        {
            Vector3 a = cones[0].position, b = cones[cones.Count - 1].position;
            Vector3 along = Flat(b - a);
            if (along.sqrMagnitude < 1e-4f) along = Vector3.right;
            along.Normalize();
            float spacing = Flat(b - a).magnitude / (cones.Count - 1);
            // Toward the middle of the street end: the site's barriers' middle (every renderer under it, the cones' row included).
            Bounds all = BoundsOf(site.gameObject);
            Vector3 middle = all.center;
            // The works' last cone is the end of their row nearer that middle (16 Nov 2026, his Mac's first run: the test was the
            // wrong way round, took the far end, and stood the stack on the works' third cone; the scene check said so).
            Transform last = Mathf.Abs(Vector3.Dot(Flat(middle - b), along)) <= Mathf.Abs(Vector3.Dot(Flat(middle - a), along)) ? cones[cones.Count - 1] : cones[0];
            Vector3 dir = Vector3.Dot(Flat(middle - last.position), along) >= 0f ? along : -along;
            float ground = cones.Min(c => BoundsOf(c.gameObject).min.y);
            Vector3 foot = new Vector3(last.position.x, ground, last.position.z) + dir * spacing * GapPlaces;
            return (foot, dir, $"found {cones.Count} of its cones by name ({string.Join(", ", cones.Select(c => V(c.position)))}), {F(spacing)} m apart; " +
                               $"the stack goes {F(spacing * GapPlaces)} m on from {V(last.position)}, toward the street end's middle ({V(middle)})");
        }
        return (FallbackFoot, Vector3.right, $"NOTE: its cones were not found by name ({cones.Count}): the stack goes where NightEdges' numbers put one cone's gap past them, {V(FallbackFoot)}");
    }

    // Two cones, the top one riding up on the one under it, as the cone prefab imports, with nothing to collide.
    static GameObject Stack(Transform parent, string name, GameObject conePrefab)
    {
        var stack = new GameObject(name);
        stack.transform.SetParent(parent, false);
        stack.transform.localPosition = Vector3.zero;
        stack.transform.localRotation = Quaternion.identity;
        GameObject under = Piece(stack.transform, "Cone (under)", conePrefab);
        GameObject over = Piece(stack.transform, "Cone (on top)", conePrefab);
        Bounds b = BoundsOf(under);
        float rise = b.min.y - stack.transform.position.y;
        under.transform.localPosition += new Vector3(0f, -rise, 0f);
        over.transform.localPosition = under.transform.localPosition + new Vector3(0f, b.size.y * StackLift, 0f);
        over.transform.localRotation = Quaternion.Euler(0f, 23f, 0f);
        return stack;
    }

    // The model as it imports (its own inner turn and size kept), under <paramref name="parent"/>, with nothing to collide.
    static GameObject Piece(Transform parent, string name, GameObject model)
    {
        var go = (GameObject)PrefabUtility.InstantiatePrefab(model, parent);
        go.name = name;
        go.transform.localPosition = Vector3.zero;
        go.transform.localRotation = Quaternion.identity;
        foreach (Collider c in go.GetComponentsInChildren<Collider>(true)) c.enabled = false;
        return go;
    }

    // Moves <paramref name="go"/> so the bottom of what's drawn sits at <paramref name="at"/>'s height, centred over <paramref name="centre"/>.
    static void SitOn(GameObject go, Vector3 at, Vector3 centre)
    {
        Bounds b = BoundsOf(go);
        go.transform.position += new Vector3(centre.x - b.center.x, at.y + .002f - b.min.y, centre.z - b.center.z);
    }

    // The trash can's bounds: the renderers near his corner (the can and its lid), on the bins' set (Night 2 1's way).
    static Bounds TrashCanBounds(NightZeroSet set, Vector3 corner)
    {
        Renderer[] near = set.GetComponentsInChildren<Renderer>(true)
            .Where(r => !r.transform.IsChildOf(set.cornerGnome.transform) && (set.cornerCups == null || !r.transform.IsChildOf(set.cornerCups.transform))
                        && (set.crate == null || !r.transform.IsChildOf(set.crate.transform))
                        && Vector2.Distance(new Vector2(r.bounds.center.x, r.bounds.center.z), new Vector2(corner.x, corner.z)) < .6f && r.bounds.size.y > .1f).ToArray();
        if (near.Length == 0) return new Bounds(new Vector3(corner.x, .5f, corner.z), new Vector3(.74f, 1f, .74f));
        Bounds b = near[0].bounds;
        foreach (Renderer r in near) b.Encapsulate(r.bounds);
        return b;
    }

    // Night 2 1's measure: the rear lane walker's turn, where Ace hands him things, where Ace bins the bag; and his crate.
    static string ClearOfTheWalks(Bounds b, NightZeroSet set)
    {
        float Away(Vector3 p) => Mathf.Max(0f, Mathf.Max(Mathf.Abs(p.x - b.center.x) - b.extents.x, Mathf.Abs(p.z - b.center.z) - b.extents.z));
        string give = set.giveSpot != null ? F(Away(set.giveSpot.position)) : "?", bin = set.binSpot != null ? F(Away(set.binSpot.position)) : "?";
        string crate = "no crate";
        if (set.crate != null)
        {
            Bounds c = BoundsOf(set.crate);
            float gap = Mathf.Max(0f, Mathf.Max(Mathf.Abs(c.center.x - b.center.x) - c.extents.x - b.extents.x, Mathf.Abs(c.center.z - b.center.z) - c.extents.z - b.extents.z));
            crate = $"his crate {F(gap)} m";
        }
        return $"Clear of: the rear lane walker's turn {F(Away(new Vector3(1.6f, 0f, 19f)))} m, where Ace hands him things {give} m, " +
               $"where Ace bins the bag {bin} m, {crate} (Ace is 0.5 m round; a walker about 0.3).";
    }

    // The stack against the works: how far from their barriers' row and from their own cones.
    static string ClearOfTheWorks(Transform site, Bounds stack)
    {
        List<Transform> cones = WorksCones(site);
        float nearest = cones.Count == 0 ? -1f : cones.Min(c => Vector2.Distance(new Vector2(c.position.x, c.position.z), new Vector2(stack.center.x, stack.center.z)));
        Renderer[] barriers = site.GetComponentsInChildren<Renderer>(true).Where(r => r.gameObject.name.IndexOf("Barrier", StringComparison.OrdinalIgnoreCase) >= 0).ToArray();
        float toBarrier = barriers.Length == 0 ? -1f : barriers.Min(r => Vector3.Distance(r.bounds.ClosestPoint(stack.center), stack.center));
        return $"Against the works: {F(nearest)} m from the nearest of their own cones, {F(toBarrier)} m from their barriers ({barriers.Length} barrier pieces found).";
    }

    static GameObject Layout()
    {
        GameObject layout = SceneManager.GetActiveScene().GetRootGameObjects().FirstOrDefault(g => g.name == LayoutRoot);
        if (layout == null) throw new InvalidOperationException($"\"{LayoutRoot}\" is not in the open scene.");
        return layout;
    }

    static Bounds BoundsOf(GameObject go)
    {
        Renderer[] rs = go.GetComponentsInChildren<Renderer>(true).Where(r => !(r is ParticleSystemRenderer)).ToArray();
        if (rs.Length == 0) return new Bounds(go.transform.position, Vector3.zero);
        Bounds b = rs[0].bounds;
        foreach (Renderer r in rs) b.Encapsulate(r.bounds);
        return b;
    }

    // A world size seen from a turned object (a box collider's size), its axes swapped back as needed.
    static Vector3 Rotated(Vector3 worldSize, Quaternion turn)
    {
        Vector3 x = turn * Vector3.right;
        bool swapped = Mathf.Abs(x.z) > Mathf.Abs(x.x);
        return swapped ? new Vector3(worldSize.z, worldSize.y, worldSize.x) : worldSize;
    }

    static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);

    static string LogFolder(string what)
    {
        string folder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Logs", "Night",
            what + "-" + DateTime.Now.ToString("yyyy-MM-dd_HHmmss", CultureInfo.InvariantCulture)));
        Directory.CreateDirectory(folder);
        return folder;
    }

    static string F(float v) => v.ToString("0.00", CultureInfo.InvariantCulture);
    static string V(Vector3 v) => $"({F(v.x)}, {F(v.y)}, {F(v.z)})";
}
