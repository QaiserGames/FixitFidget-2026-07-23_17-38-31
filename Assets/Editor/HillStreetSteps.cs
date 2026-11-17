#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;
using Shared = CafeRedesignShared;

// ---------------------------------------------------------------------------
// HILL 1: HOUSES UP THE HILL STREETS (16 Nov 2026, Round 2 part two, the ledger's hole 14; brief h4/hill-streets-brief.md)
//
// Every night starts at the café's back door, and from Back Street's two junctions the streets behind the night's road works climbed
// the hill as bare ramps between pale boxes ("Hill home 1" to "8", the art fix of 7 Nov that stood in for houses). It is a view, never
// walked: first person from the junctions at night, the roof by day. It must read as the street carrying on up a San Francisco hill.
//
//   off    the eight boxes: 30 - cafe redesign/Art fixes/Streets (art fixes a06, a16, a65)/Homes up the hill streets (a16).
//   in     under 15 - POLYGON City streets/Hill (the night's see-through never fades what is under "Hill"), one group:
//          * twelve houses, each one bay of POLYGON City's apartment kit (PolygonCityDressing.Building's grammar: the pivot is the
//            front corner of the bay, bays run along local -X, fronts face local +Z; a door module at the ground, one or two floors
//            over it, a roof), facing its street, each wearing one of the pack's twelve palettes on every part. Each stands on its
//            own level foot, at the pavement's height at its uphill end, on a foundation of the street's own stone ("Sidewalk
//            stone", as CafeStreetUpgrade.V3Shop's "Street block foundation") that reaches 0.3 m under the ground at its downhill
//            end: each house steps up a metre from its neighbour, nothing buried, nothing floating;
//          * four street trees (SM_Env_Tree_02, sized as the one on Back Street's north kerb) where the big terraces stand back;
//          * four lamp posts (SM_Prop_LightPole_Base_01), two a street, 0.4 m from the kerb, the arm over the road, each with the
//            night's lamp exactly as Night walk 1 gives the grid's poles (a night-only "Lamp (x, z)" with a spot light and a bulb);
//          * the night: every SM_Bld_ part of the houses joins NightWalk.buildingRenderers with a window pattern at its own index
//            in windowPatterns (NightWalkSteps.Pattern; where that would leave the part dark, house number mod 5, so every house
//            can light); the lamps join nightOnly, their lights lampLights.
//
// THE GROUND IS MEASURED. The two streets and the hill are meshes with no collider (CafeStreetUpgrade.FinishV4Backdrop, under
// 10 - cohesive neighborhood V4/V4 - distant street continuations, merged by material). Every height here is the highest of their
// triangles straight above or below the point (a vertical ray at their own vertices); only where no triangle lies under a point is
// the brief's formula used (the hill starts at z 37 and climbs 0.2 m a metre: pavement 0.2 (z - 37) - 0.02, bare ground - 0.23),
// and the report says which. Every piece is stood by its own box (its meshes' bounds, read after it is placed), never by a guess.
//
//   Fixit Fidget > Cafe redesign > Hill 1 0 - Check first (read-only)
//       Before the step: the survey (the ground under every spot, the pieces, the palettes, the night's lists, what stands near
//       each house's place). After it: every check of the step again, on the scene as it is (so an undo and a redo can be proved).
//   Fixit Fidget > Cafe redesign > Hill 1 1 - Stand the houses up the hill (scene)
//       Its last line: "[Hill 1 - Houses up the hill streets] DONE. All N checks passed. ..." or "... FAILED ...", "... REFUSED ...".
//   Fixit Fidget > Cafe redesign > Hill 1 1 - Undo (scene)
//       CafeRedesignShared's undo (everything made deleted, the boxes on again, the list entries out), then windowPatterns trimmed
//       to buildingRenderers again (the shared undo knows object lists, not the int list beside one): its last line
//       "[Hill 1 - Houses up the hill streets] UNDONE. The night's window lists line up again: N building parts, N window patterns."
//
// Everything runs through CafeRedesignShared.Step: the survey refuses with its reasons and changes nothing; one undo group and the
// record; the checks after (any FAIL puts everything back); the guards before and after; photos before and after; never saved.
// Report and photos: Logs/CafeRedesign/hill-1-<time>/.
// ---------------------------------------------------------------------------
internal static class HillStreetSteps
{
    public const string Title = "Hill 1 - Houses up the hill streets";
    const string Label = "hill-1";
    public const string GroupName = "Hill streets (houses, trees and lamps up the two hill streets)";
    const string MenuCheck = Shared.Menu + "Hill 1 0 - Check first (read-only)";
    const string MenuDo = Shared.Menu + "Hill 1 1 - Stand the houses up the hill (scene)";
    const string MenuUndo = Shared.Menu + "Hill 1 1 - Undo (scene)";

    // ================================================================== the table (every position, size and turn: change them here)

    enum Street { West, East }

    // One house: one bay of the apartment kit. stoopX: where its front's outermost edge (the door module's stoop, measured) stands,
    // 0.05 m behind the pavement's outer edge. zFrom: its downhill end; zTo: its uphill end (5 m of frontage). floors: the ground
    // and the floors over it. style: the kit's 1 to 3 (style 2 takes Door_02, the others Door_01, as Building does). palette: the
    // pack's PolygonCity_<palette>.mat in Materials/Alts, on every part.
    sealed class House
    {
        public readonly int number;
        public readonly Street street;
        public readonly string side;
        public readonly bool facesEast;
        public readonly float stoopX, zFrom, zTo;
        public readonly int floors, style;
        public readonly string palette, colour;

        public House(int number, Street street, string side, bool facesEast, float stoopX, float zFrom, float zTo, int floors, int style, string palette, string colour)
        {
            this.number = number; this.street = street; this.side = side; this.facesEast = facesEast; this.stoopX = stoopX;
            this.zFrom = zFrom; this.zTo = zTo; this.floors = floors; this.style = style; this.palette = palette; this.colour = colour;
        }

        public string Name => $"Hill house {number} - {street.ToString().ToLowerInvariant()} street, {side} side, faces {(facesEast ? "east" : "west")}";
        public float Toward => facesEast ? 1f : -1f;          // +x when its front faces east
        public float Yaw => facesEast ? 90f : 270f;            // the kit's fronts face local +Z
        public string Door => "SM_Bld_Apartment_Door_0" + (style == 2 ? 2 : 1);
        public string Floor => "SM_Bld_Apartment_0" + style;
        public string Roof => "SM_Bld_Apartment_Roof_0" + style;
    }

    static readonly House[] Houses =
    {
        //         #  street       side     faces east  stoop x  z from  z to    floors style palette  colour
        new House( 1, Street.West, "outer", true,  -17.25f, 46.65f, 51.65f, 3, 3, "04_A", "teal"),
        new House( 2, Street.West, "outer", true,  -17.25f, 58.70f, 63.70f, 2, 1, "03_C", "ochre"),
        new House( 3, Street.West, "outer", true,  -17.25f, 63.70f, 68.70f, 3, 2, "01_A", "brick"),
        new House( 4, Street.West, "outer", true,  -17.25f, 68.70f, 73.70f, 2, 3, "02_C", "olive"),
        new House( 5, Street.West, "inner", false,  -7.15f, 46.65f, 51.65f, 2, 1, "01_C", "brick, lighter"),
        new House( 6, Street.West, "inner", false,  -7.15f, 58.90f, 63.90f, 2, 2, "04_C", "sea green"),
        new House( 7, Street.East, "inner", true,    7.85f, 46.65f, 51.65f, 2, 2, "03_A", "tan, dark trim"),
        new House( 8, Street.East, "inner", true,    7.85f, 58.90f, 63.90f, 2, 3, "01_B", "brick"),
        new House( 9, Street.East, "outer", false,  17.95f, 46.65f, 51.65f, 3, 1, "02_B", "dark olive"),
        new House(10, Street.East, "outer", false,  17.95f, 58.70f, 63.70f, 2, 3, "04_B", "teal, darker"),
        new House(11, Street.East, "outer", false,  17.95f, 63.70f, 68.70f, 3, 1, "03_B", "ochre"),
        new House(12, Street.East, "outer", false,  17.95f, 68.70f, 73.70f, 2, 2, "01_A", "brick"),
    };

    // The two streets (CafeStreetUpgrade.FinishV4Backdrop): centre, asphalt, and the pavements on its west and east sides.
    sealed class Road
    {
        public readonly Street street;
        public readonly float centre, asphaltFrom, asphaltTo, westFrom, westTo, eastFrom, eastTo;
        public Road(Street street, float centre, float asphaltFrom, float asphaltTo, float westFrom, float westTo, float eastFrom, float eastTo)
        {
            this.street = street; this.centre = centre; this.asphaltFrom = asphaltFrom; this.asphaltTo = asphaltTo;
            this.westFrom = westFrom; this.westTo = westTo; this.eastFrom = eastFrom; this.eastTo = eastTo;
        }
        public bool OnPavement(float x) => x > westFrom && x < westTo || x > eastFrom && x < eastTo;
    }

    static readonly Road[] Roads =
    {
        //       street       centre   asphalt          west pavement    east pavement
        new Road(Street.West, -12.2f, -15.0f,  -9.4f,  -17.2f, -15.0f,  -9.4f,  -7.2f),
        new Road(Street.East,  12.9f,  10.1f,  15.7f,    7.9f,  10.1f,  15.7f,  17.9f),
    };

    // One street tree on the outer pavement in front of each terrace end (where the big terraces stand back).
    static readonly (Street street, float x, float z, string where)[] Trees =
    {
        (Street.West, -16.4f, 43.2f, "west street, in front of hill terrace -38's end"),
        (Street.West, -16.4f, 55.2f, "west street, in front of upper terrace -38's end"),
        (Street.East,  17.1f, 43.2f, "east street, in front of hill terrace 20's end"),
        (Street.East,  17.1f, 55.2f, "east street, in front of upper terrace 20's end"),
    };

    // Two lamps a street, 0.4 m from the kerb, the arm over the road.
    static readonly (Street street, string side, float x, float z)[] Lamps =
    {
        (Street.West, "inner", -9.0f, 44f),
        (Street.West, "outer", -15.4f, 61f),
        (Street.East, "inner", 9.7f, 44f),
        (Street.East, "outer", 16.1f, 61f),
    };

    // ---- the rules (each with its reason) ----
    const float HillFrom = 37f, Rise = .2f;                        // the brief: the hill starts at z 37 and climbs 0.2 m a metre
    const float PavementOver = -.02f, GroundOver = -.23f;          // the formula, only where no mesh lies under a point
    const float PavementProbe = .5f;    // a house's foot is the pavement this far out in front of its stoop, at its uphill end
    const float FoundationBelow = .3f;  // the foundation reaches this far under the ground at the house's downhill end (the brief)
    const float FootSlack = .05f;       // a foot this close to the pavement's height stands on it (the brief)
    const float CornerIn = .05f;        // the rays down beside a downhill corner start this far inside the house's footprint
    const float RowOverlap = .35f;      // two houses side by side in a row may share this much of their party line: the kit's own
                                        // trim (a floor module is up to 0.14 m and a roof 0.15 m wider than its 5 m bay, each side)
    const float ArmClear = 4f;          // over the asphalt only a lamp's arm, and only this high (the day's cars pass under it)
    const float PoleFootHalf = .17f;    // the pole's base, from its own box (prefabs.txt): its foot is the pavement at its uphill edge
    const float TreeFootHalf = .2f;     // a trunk's half width: its foot is the pavement at its uphill edge
    const float FrontSlab = 1f;         // the door module's front: its vertices within 1 m of its street side, against its back's
    const float FrontRatio = 2f;        // ...the front (door, frame, stoop) carries at least twice the back's
    const float Eye = 1.63f;            // the brief's eye height for its photos
    const float CloseBy = 1.5f;         // the survey names what stands within this of a house's place

    // ---- where things are (paths under the café's root) ----
    const string HillPath = "15 - POLYGON City streets/Hill";
    const string OldHomesPath = "30 - cafe redesign/Art fixes/Streets (art fixes a06, a16, a65)/Homes up the hill streets (a16)";
    const string GroundPath = "10 - cohesive neighborhood V4/V4 - distant street continuations";
    const string ReferenceTreePath = "15 - POLYGON City streets/Street furniture/Curb - rear street, north/SM_Env_Tree_02";
    const string Bld = "Assets/Synty/PolygonCity/Prefabs/Buildings/";
    const string Prop = "Assets/Synty/PolygonCity/Prefabs/Props/";
    const string Env = "Assets/Synty/PolygonCity/Prefabs/Environments/";
    const string AtlasFolder = "Assets/Synty/PolygonCity/Materials/Alts/";
    const string StreetPalette = "Assets/Playtests/AcesCafeLayout/Street palette.asset";
    const string Stone = "Sidewalk stone";
    const string Tree = "SM_Env_Tree_02", Pole = "SM_Prop_LightPole_Base_01";
    static readonly Regex Atlas = new Regex(@"^PolygonCity_0[1-4]_[ABC]$");

    // ---- the night's lamp (NightWalkSteps.SetUp, lines 96 to 132) ----
    const float LampAngle = 116f, LampInner = 60f, LampRange = 14f, LampIntensity = 40f;

    // ================================================================== menus

    [MenuItem(MenuCheck)]
    static void CheckFirst() => Shared.Check(Title, Label + "-check", Survey);

    [MenuItem(MenuDo)]
    static void StandTheHousesUp()
    {
        counted = failed = 0;
        changeRan = false;
        bool before = RecordInScene();
        Shared.Step(Title, Label, Survey, Change, Photos, guards: true, rebake: false, roomPhotos: false);
        bool after = RecordInScene();
        string tag = "[" + Title + "] ";
        if (before) return;   // "Already done in this scene" is the shared step's own last line
        if (after) Debug.Log($"{tag}DONE. All {counted} checks passed. Not saved: look at the photos (Logs/CafeRedesign/{Label}-<time>/), then save the scene.");
        else if (changeRan)
            Debug.LogError(failed > 0
                ? $"{tag}FAILED (nothing half-done was kept). {failed} of {counted} checks FAILED: see Logs/CafeRedesign/{Label}-last.txt."
                : $"{tag}FAILED (nothing half-done was kept). All {counted} checks passed, but a guard got worse: see Logs/CafeRedesign/{Label}-last.txt.");
        else Debug.LogError($"{tag}REFUSED (nothing was changed): the survey's reasons are in the message above and in Logs/CafeRedesign/{Label}-last.txt.");
    }

    [MenuItem(MenuUndo)]
    static void TakeThemDown()
    {
        Trim trim = TrimPlan();
        Shared.UndoStep(Title, Label, rebake: false);
        if (trim != null) TrimPatterns(trim);
    }

    [MenuItem(MenuCheck, true)]
    [MenuItem(MenuDo, true)]
    [MenuItem(MenuUndo, true)]
    static bool NotPlaying() => !EditorApplication.isPlayingOrWillChangePlaymode;

    // ================================================================== what the survey finds (kept for the change and the photos)

    sealed class Plan
    {
        public Transform hill, oldHomes;
        public NightWalk walk;
        public Ground ground;
        public float treeScale;
        public readonly Dictionary<string, GameObject> prefabs = new Dictionary<string, GameObject>();
        public readonly Dictionary<string, Material> palettes = new Dictionary<string, Material>();
        public Material stone;
    }

    static Plan plan;
    static int counted, failed;
    static bool changeRan;

    static void C(Shared.Run run, bool ok, string text)
    {
        counted++;
        if (!ok) failed++;
        run.Check(ok, text);
    }

    // ================================================================== the survey

    static void Survey(Shared.Run run)
    {
        plan = null;
        var p = new Plan();
        p.hill = Shared.Need(run, HillPath);
        p.walk = Walk(run);
        p.ground = new Ground(GroundFilters(run));
        run.Info($"The ground: {p.ground.Renderers} mesh(es) under '{GroundPath}' read ({p.ground.Triangles} triangles: {string.Join(", ", p.ground.Names)})" +
                 (p.ground.unreadable.Count > 0 ? $"; unreadable: {string.Join(", ", p.ground.unreadable)}" : "") + ".");

        if (Shared.Done(run, Title))
        {
            // After the step (and after an undo and a redo): every check of the step, on the scene as it is.
            Transform group = p.hill.Find(GroupName);
            run.Require(group != null, $"The step's record is on the café's root but '{HillPath}/{GroupName}' is missing.");
            LoadAssets(run, p);
            plan = p;
            run.Line();
            run.Line("The step is done in this scene: its checks, on the scene as it is:");
            StateChecks(run, p, group, null);
            return;
        }

        run.Require(p.hill.Find(GroupName) == null, $"'{HillPath}/{GroupName}' is already there without the step's record: take it out (or undo) first.");
        p.oldHomes = Shared.Need(run, OldHomesPath);
        run.Info($"The eight boxes: '{OldHomesPath}' ({(p.oldHomes.gameObject.activeSelf ? "on" : "already off")}, " +
                 $"{p.oldHomes.GetComponentsInChildren<Renderer>(true).Length} renderer(s)): switched off by the step, never deleted.");
        LoadAssets(run, p);
        run.Info($"The night's lists: {p.walk.buildingRenderers.Length} building part(s), {p.walk.windowPatterns.Length} window pattern(s)" +
                 (p.walk.buildingRenderers.Length == p.walk.windowPatterns.Length ? " (they line up)." :
                  $" (they don't line up: the step gives the {Math.Max(0, p.walk.buildingRenderers.Length - p.walk.windowPatterns.Length)} part(s) without one pattern -1, dark, as the night already reads them)."));
        if (p.walk.windowPatterns.Length > p.walk.buildingRenderers.Length)
            run.Require(false, $"NightWalk.windowPatterns ({p.walk.windowPatterns.Length}) is longer than buildingRenderers ({p.walk.buildingRenderers.Length}): rebuild the night (Night walk 1) before this step.");
        run.Info($"Lamps the night lights now: {p.walk.lampLights.Length}; night-only objects: {p.walk.nightOnly.Length}.");

        // The ground under every spot.
        foreach (House h in Houses)
        {
            float foot = Height(p, h.stoopX + h.Toward * PavementProbe, h.zTo, PavementOver, out string footFrom);
            float low = Height(p, h.stoopX - h.Toward * 1f, h.zFrom, GroundOver, out string lowFrom);
            run.Info($"House {h.number} ({h.street} street, {h.side} side): its foot {F(foot)} (the pavement at its uphill end, z {F(h.zTo, "0.00")}, {footFrom}); " +
                     $"the ground at its downhill end {F(low)} ({lowFrom}): a foundation about {F(foot - low + FoundationBelow, "0.00")} m deep.");
        }
        foreach (var t in Trees)
        {
            Road road = RoadOf(t.street);
            run.Require(road.OnPavement(t.x), $"The tree at ({F(t.x, "0.0")}, {F(t.z, "0.0")}) isn't on a pavement of the {t.street} street.");
            run.Info($"Tree ({t.where}): its foot {F(Height(p, t.x, t.z + TreeFootHalf, PavementOver, out string from))} ({from}).");
        }
        foreach (var l in Lamps)
        {
            Road road = RoadOf(l.street);
            run.Require(road.OnPavement(l.x), $"The lamp at ({F(l.x, "0.0")}, {F(l.z, "0.0")}) isn't on a pavement of the {l.street} street.");
            run.Info($"Lamp post ({l.street} street, {l.side} side, {F(l.x, "0.0")}, {F(l.z, "0.0")}): its foot {F(Height(p, l.x, l.z + PoleFootHalf, PavementOver, out string from))} ({from}).");
        }

        // What stands near each house's place: a house's place, roughly (its stoop line to the deepest module's back, its 5 m and
        // the kit's trim, its foundation to its roof), must not cross a building that is there. The exact boxes are checked after.
        List<(string name, Bounds box)> standing = Standing(p.hill, null);
        run.Info($"Buildings standing under '{HillPath}': {standing.Count}.");
        foreach (House h in Houses)
        {
            float foot = Height(p, h.stoopX + h.Toward * PavementProbe, h.zTo, PavementOver, out _);
            float low = Height(p, h.stoopX - h.Toward * 1f, h.zFrom, GroundOver, out _);
            float depth = Depth(p, h);
            float x0 = h.stoopX - h.Toward * depth, x1 = h.stoopX;
            Bounds place = MinMax(new Vector3(Mathf.Min(x0, x1), low - FoundationBelow, h.zFrom - .15f),
                                  new Vector3(Mathf.Max(x0, x1), foot + 3f * h.floors + .8f, h.zTo + .15f));
            var near = standing.Select(s => (s.name, gap: Gap3(place, s.box), cross: Crossing(place, s.box))).OrderBy(s => s.gap).ToList();
            var crossing = near.Where(s => s.cross).ToList();
            if (crossing.Count > 0) run.Check(false, $"House {h.number}'s place ({BoxText(place)}) crosses {string.Join(", ", crossing.Select(s => s.name))}: the design can't stand there.");
            else
            {
                var close = near.Where(s => s.gap < CloseBy).ToList();
                run.Info($"House {h.number}'s place ({BoxText(place)}): " +
                         (near.Count == 0 ? "nothing standing." : $"nearest {near[0].name}, {F(near[0].gap, "0.00")} m" +
                          (close.Count > 1 ? $" (also within {F(CloseBy, "0.0")} m: {string.Join(", ", close.Skip(1).Select(s => s.name + " " + F(s.gap, "0.00") + " m"))})" : "") + "."));
            }
        }
        plan = p;
    }

    static NightWalk Walk(Shared.Run run)
    {
        NightWalk[] walks = run.Cafe.GetComponentsInChildren<NightWalk>(true);
        run.Require(walks.Length == 1, $"One NightWalk under the café's root (Night walk 1's group): found {walks.Length}.");
        return walks[0];
    }

    static IEnumerable<MeshFilter> GroundFilters(Shared.Run run)
    {
        Transform g = Shared.Need(run, GroundPath);
        return g.GetComponentsInChildren<MeshFilter>(false).Where(f =>
        {
            if (f.sharedMesh == null) return false;
            MeshRenderer r = f.GetComponent<MeshRenderer>();
            return r != null && r.enabled;
        });
    }

    static void LoadAssets(Shared.Run run, Plan p)
    {
        var names = new HashSet<string>();
        foreach (House h in Houses) { names.Add(Bld + h.Door); names.Add(Bld + h.Floor); names.Add(Bld + h.Roof); }
        names.Add(Env + Tree);
        names.Add(Prop + Pole);
        foreach (string path in names)
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(path + ".prefab");
            run.Require(asset != null, $"Missing purchased prefab {path}.prefab (POLYGON City).");
            p.prefabs[path] = asset;
        }
        foreach (string code in Houses.Select(h => h.palette).Distinct())
        {
            var m = AssetDatabase.LoadAssetAtPath<Material>(AtlasFolder + "PolygonCity_" + code + ".mat");
            run.Require(m != null, $"Missing palette {AtlasFolder}PolygonCity_{code}.mat.");
            p.palettes[code] = m;
            Texture albedo = m.HasProperty("_Albedo_Map") ? m.GetTexture("_Albedo_Map") : null;
            if (albedo == null || !albedo.name.StartsWith("PolygonCity_", StringComparison.Ordinal))
                run.Info($"Palette {m.name}: its albedo is '{(albedo != null ? albedo.name : "none")}', not the pack's atlas: the night won't light windows in it (NightWalk.IsCityAtlas).");
        }
        p.stone = AssetDatabase.LoadAllAssetsAtPath(StreetPalette).OfType<Material>().FirstOrDefault(m => m.name == Stone);
        run.Require(p.stone != null, $"'{Stone}' isn't in {StreetPalette}.");
        Transform reference = Shared.Find(run, ReferenceTreePath);
        p.treeScale = reference != null ? reference.lossyScale.x : 1.527f;
        run.Info(reference != null
            ? $"The street trees are sized as '{ReferenceTreePath}': x{F(p.treeScale)}."
            : $"'{ReferenceTreePath}' wasn't found: the trees are sized x1.527 (its size in the scene file of 16 Nov).");
    }

    // A house's depth from its stoop line back: the deepest of its modules' own boxes (the prefab assets, read before anything is placed).
    static float Depth(Plan p, House h)
    {
        float deepest = 0f;
        foreach (string module in new[] { h.Door, h.Floor, h.Roof })
        {
            Bounds b = AssetBox(p.prefabs[Bld + module]);
            deepest = Mathf.Max(deepest, b.size.z);
        }
        return deepest;
    }

    // ================================================================== the change

    static void Change(Shared.Run run)
    {
        changeRan = true;
        Plan p = plan;
        if (p == null) throw new InvalidOperationException("The survey didn't finish.");
        Transform group = Shared.Group(run, p.hill, GroupName);
        HillStreets marker = Shared.AddComponent<HillStreets>(run, group.gameObject);
        Shared.SwitchOff(run, p.oldHomes.gameObject, "the eight boxes that stood in for houses (art fix a16, 7 Nov); Hill 1's houses stand there now");

        // The night's lists as they are, to prove after that nothing that was there was touched.
        var before = new Lists { renderers = (Renderer[])p.walk.buildingRenderers.Clone(), patterns = (int[])p.walk.windowPatterns.Clone() };

        // ---- the houses
        Transform housesGroup = Shared.Group(run, group, "Houses");
        var houses = new List<Transform>();
        var parts = new List<Renderer>();
        var patterns = new List<int>();
        foreach (House h in Houses)
        {
            Transform house = StandHouse(run, p, housesGroup, h);
            houses.Add(house);
            foreach (Renderer r in house.GetComponentsInChildren<Renderer>(true))
            {
                if (!IsBuildingPart(r)) continue;
                GameObject root = PrefabUtility.GetNearestPrefabInstanceRoot(r.gameObject);
                int pattern = NightWalkSteps.Pattern(root.transform.position);
                if (pattern < 0)
                {
                    pattern = h.number % 5;
                    Shared.Note(run, $"House {h.number}'s {root.name}: the city's pattern would leave it dark; window pattern {pattern} (its house number mod 5) instead.");
                }
                parts.Add(r);
                patterns.Add(pattern);
            }
        }

        // ---- the trees
        Transform treesGroup = Shared.Group(run, group, "Street trees");
        var trees = new List<Transform>();
        foreach (var t in Trees) trees.Add(StandTree(run, p, treesGroup, t));

        // ---- the lamps
        Transform postsGroup = Shared.Group(run, group, "Lamp posts");
        Transform headsGroup = Shared.Group(run, group, "Street lamps (night only)");
        Material bulb = NightWalkSteps.BulbMaterial();
        var lamps = new List<GameObject>();
        foreach (var l in Lamps) lamps.Add(StandLamp(run, p, postsGroup, headsGroup, l, bulb));

        // ---- the night's lists
        foreach (Renderer r in parts) Shared.AddToList(run, p.walk, "buildingRenderers", r, "a hill house's part: the night lights its windows (Hill 1)");
        WritePatterns(run, p.walk, parts, patterns, before);
        foreach (GameObject lamp in lamps)
        {
            Shared.AddToList(run, p.walk, "nightOnly", lamp, "a hill street's lamp head, on at night only (Hill 1)");
            Shared.AddToList(run, p.walk, "lampLights", lamp.GetComponent<Light>(), "a hill street's lamp (Hill 1)");
        }

        // ---- the marker
        marker.houses = houses.ToArray();
        marker.parts = parts.ToArray();
        marker.lamps = lamps.ToArray();
        marker.trees = trees.ToArray();
        EditorUtility.SetDirty(marker);
        Physics.SyncTransforms();
        Shared.Note(run, $"Stood up: {houses.Count} houses ({parts.Count} building parts), {trees.Count} trees, {lamps.Count} lamp posts with their night lamps.");

        run.Line();
        run.Line("The checks, on the scene as it now is:");
        counted = failed = 0;
        StateChecks(run, p, group, before);
    }

    // One house: built at the kit's own grammar (every module on the bay's pivot, each on the one under it), turned to face its
    // street, then moved by its door module's own box: its front to the stoop line, its middle to the slot's middle, its bottom to
    // the pavement's height at its uphill end. Then its foundation.
    static Transform StandHouse(Shared.Run run, Plan p, Transform parent, House h)
    {
        var root = new GameObject(h.Name);
        root.transform.SetParent(parent, false);
        Shared.Made(run, root);
        root.transform.SetPositionAndRotation(new Vector3(h.stoopX, 0f, (h.zFrom + h.zTo) * .5f), Quaternion.Euler(0f, h.Yaw, 0f));
        Material palette = p.palettes[h.palette];

        var modules = new List<(string label, string prefab)> { ("Ground", h.Door) };
        for (int f = 1; f < h.floors; f++) modules.Add(("Floor " + f, h.Floor));
        modules.Add(("Roof", h.Roof));
        float y = 0f;
        GameObject ground = null;
        foreach (var (label, prefab) in modules)
        {
            GameObject go = Put(run, p.prefabs[Bld + prefab], root.transform, label + " - " + prefab);
            go.transform.localPosition = new Vector3(0f, y, 0f);
            go.transform.localRotation = Quaternion.identity;
            RecordInstance(go.transform);
            Recolour(go, palette);
            y = LocalBox(go.transform, root.transform).max.y;   // the next module stands on this one's top
            if (ground == null) ground = go;
        }

        // Stand it by its door module's own box.
        Bounds door = MeshBox(ground.transform);
        float front = h.facesEast ? door.max.x : door.min.x;
        root.transform.position += new Vector3(h.stoopX - front, 0f, (h.zFrom + h.zTo) * .5f - door.center.z);
        door = MeshBox(ground.transform);
        float foot = Height(p, h.stoopX + h.Toward * PavementProbe, door.max.z, PavementOver, out string footFrom);
        root.transform.position += new Vector3(0f, foot - door.min.y, 0f);

        // The foundation: under the ground floor and the floors over it (with its stoop), from the foot down to FoundationBelow
        // under the lowest ground at its downhill end.
        Bounds body = MeshBox(root.transform, t => !t.name.StartsWith("Roof", StringComparison.Ordinal));
        door = MeshBox(ground.transform);
        float low = float.PositiveInfinity;
        var lows = new List<string>();
        foreach (float x in new[] { body.min.x + CornerIn, body.max.x - CornerIn })
        {
            float g = Height(p, x, body.min.z + CornerIn, GroundOver, out string from);
            lows.Add($"{F(g)} at x {F(x, "0.00")} ({from})");
            low = Mathf.Min(low, g);
        }
        float bottom = low - FoundationBelow;
        var stone = GameObject.CreatePrimitive(PrimitiveType.Cube);
        Object.DestroyImmediate(stone.GetComponent<Collider>());
        stone.name = "Foundation";
        stone.transform.SetPositionAndRotation(new Vector3(body.center.x, (door.min.y + bottom) * .5f, body.center.z), Quaternion.identity);
        stone.transform.localScale = new Vector3(body.size.x, door.min.y - bottom, body.size.z);
        stone.transform.SetParent(root.transform, true);
        var mr = stone.GetComponent<MeshRenderer>();
        mr.sharedMaterial = p.stone;
        GameObjectUtility.SetStaticEditorFlags(stone, StaticEditorFlags.BatchingStatic);
        Shared.Made(run, stone);

        Bounds all = MeshBox(root.transform);
        run.Info($"House {h.number} ({h.colour}, {h.floors} floor(s), style {h.style}): {BoxText(all)}; its foot {F(door.min.y)} " +
                 $"({footFrom} at z {F(door.max.z, "0.00")}); its foundation down to {F(bottom)} (the ground at its downhill end: {string.Join("; ", lows)}).");
        return root.transform;
    }

    // A street tree, sized as Back Street's, turned so its crown leans away from the road, its foot on the pavement.
    static Transform StandTree(Shared.Run run, Plan p, Transform parent, (Street street, float x, float z, string where) t)
    {
        Road road = RoadOf(t.street);
        GameObject go = Put(run, p.prefabs[Env + Tree], parent, $"Street tree ({F(t.x, "0.0")}, {F(t.z, "0.0")})");
        go.transform.localScale = Vector3.one * p.treeScale;
        float bestYaw = 0f, bestClear = float.NegativeInfinity;
        for (int k = 0; k < 24; k++)
        {
            float yaw = k * 15f;
            go.transform.SetPositionAndRotation(new Vector3(t.x, 0f, t.z), Quaternion.Euler(0f, yaw, 0f));
            Bounds b = MeshBox(go.transform);
            float clear = Mathf.Max(road.asphaltFrom - b.max.x, b.min.x - road.asphaltTo);   // > 0: off the asphalt by that much
            if (clear > bestClear + 1e-4f) { bestClear = clear; bestYaw = yaw; }
        }
        float foot = Height(p, t.x, t.z + TreeFootHalf, PavementOver, out string from);
        go.transform.SetPositionAndRotation(new Vector3(t.x, foot, t.z), Quaternion.Euler(0f, bestYaw, 0f));
        RecordInstance(go.transform);
        run.Info($"Tree ({t.where}): turned {F(bestYaw, "0")}°, its crown {F(bestClear, "0.00")} m off the asphalt; its foot {F(foot)} ({from}).");
        return go.transform;
    }

    // A lamp post: its arm measured (as Night walk 1 does: the box's middle from the pivot) and turned over the road; then the
    // night's lamp at the head of the arm, exactly as Night walk 1 makes the grid's.
    static GameObject StandLamp(Shared.Run run, Plan p, Transform posts, Transform heads, (Street street, string side, float x, float z) l, Material bulb)
    {
        Road road = RoadOf(l.street);
        GameObject pole = Put(run, p.prefabs[Prop + Pole], posts, $"{Pole} ({F(l.x, "0.0")}, {F(l.z, "0.0")})");
        pole.transform.SetPositionAndRotation(new Vector3(l.x, 0f, l.z), Quaternion.identity);
        Bounds b0 = MeshBox(pole.transform);
        float armHeading = Heading(new Vector3(b0.center.x - l.x, 0f, b0.center.z - l.z));
        float wanted = road.centre > l.x ? 90f : 270f;
        float foot = Height(p, l.x, l.z + PoleFootHalf, PavementOver, out string from);
        pole.transform.SetPositionAndRotation(new Vector3(l.x, foot, l.z), Quaternion.Euler(0f, wanted - armHeading, 0f));
        RecordInstance(pole.transform);

        Bounds b = MeshBox(pole.transform);
        Vector3 pivot = pole.transform.position;
        Vector3 arm = new Vector3(b.center.x - pivot.x, 0f, b.center.z - pivot.z);
        Vector3 head = NightWalkSteps.LampHead(pole, pivot, b, out float headBottom);
        head.y = headBottom - .05f;
        var lamp = new GameObject($"Lamp ({F(pivot.x, "0.0")}, {F(pivot.z, "0.0")})");
        lamp.transform.SetParent(heads, false);
        lamp.transform.SetPositionAndRotation(head, Quaternion.LookRotation(Vector3.down, arm.magnitude > .3f ? arm.normalized : Vector3.forward));
        var light = lamp.AddComponent<Light>();
        light.type = LightType.Spot;
        light.spotAngle = LampAngle;
        light.innerSpotAngle = LampInner;
        light.range = LampRange;
        light.intensity = LampIntensity;
        light.color = NightWalkSteps.LampColour;
        light.shadows = LightShadows.None;
        light.renderMode = LightRenderMode.ForcePixel;
        var glow = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        glow.name = "Bulb";
        Object.DestroyImmediate(glow.GetComponent<Collider>());
        glow.transform.SetParent(lamp.transform, false);
        glow.transform.localPosition = Vector3.zero;
        glow.transform.localScale = new Vector3(.36f, .36f, .08f);
        var mr = glow.GetComponent<MeshRenderer>();
        mr.sharedMaterial = bulb;
        mr.shadowCastingMode = ShadowCastingMode.Off;
        mr.receiveShadows = false;
        lamp.SetActive(false);
        Shared.Made(run, lamp);
        run.Info($"Lamp post ({l.street} street, {l.side} side): turned {F(pole.transform.eulerAngles.y, "0")}° (its arm measured at {F(armHeading, "0")}° unturned), " +
                 $"its foot {F(foot)} ({from}); its night lamp '{lamp.name}' at {V(head)}.");
        return lamp;
    }

    // windowPatterns made exactly as long as buildingRenderers; each new part's pattern at its own index. An old part without a
    // pattern (the lists didn't line up before) gets -1, dark, which is what the night already read for it.
    static void WritePatterns(Shared.Run run, NightWalk walk, List<Renderer> parts, List<int> patterns, Lists before)
    {
        var so = new SerializedObject(walk);
        SerializedProperty rends = so.FindProperty("buildingRenderers");
        SerializedProperty pats = so.FindProperty("windowPatterns");
        if (rends == null || pats == null) throw new InvalidOperationException("NightWalk has no buildingRenderers or windowPatterns.");
        int n = rends.arraySize, had = pats.arraySize;
        pats.arraySize = n;
        for (int i = had; i < n; i++) pats.GetArrayElementAtIndex(i).intValue = -1;
        var index = new Dictionary<Object, int>();
        for (int i = 0; i < n; i++)
        {
            Object o = rends.GetArrayElementAtIndex(i).objectReferenceValue;
            if (o != null && !index.ContainsKey(o)) index[o] = i;
        }
        for (int k = 0; k < parts.Count; k++)
        {
            if (!index.TryGetValue(parts[k], out int i)) throw new InvalidOperationException($"{Shared.PathOf(parts[k].transform)} didn't go into buildingRenderers.");
            pats.GetArrayElementAtIndex(i).intValue = patterns[k];
        }
        so.ApplyModifiedProperties();   // recorded in the step's undo group
        run.Info($"The night's lists: buildingRenderers {before.renderers.Length} -> {n}, windowPatterns {had} -> {n}; each new part's pattern at its own index.");
    }

    // ================================================================== the checks (the scene as it is)

    sealed class Lists { public Renderer[] renderers; public int[] patterns; }

    static void StateChecks(Shared.Run run, Plan p, Transform group, Lists before)
    {
        HillStreets marker = group.GetComponent<HillStreets>();
        if (marker == null) { C(run, false, $"the group '{GroupName}' carries its marker (HillStreets)"); return; }
        Physics.SyncTransforms();

        // ---- twelve houses, each as the kit builds a house
        var standing = Standing(p.hill, group);
        var houses = new List<(House h, Transform t, Transform ground, Transform foundation, Bounds box, Bounds door)>();
        int stand = 0;
        var notes = new List<string>();
        foreach (House h in Houses)
        {
            Transform t = marker.houses.FirstOrDefault(x => x != null && x.name.StartsWith($"Hill house {h.number} - ", StringComparison.Ordinal));
            if (t == null || !t.gameObject.activeInHierarchy) { notes.Add($"house {h.number} missing"); continue; }
            Transform ground = Child(t, "Ground - "), roof = Child(t, "Roof - "), foundation = Child(t, "Foundation");
            int floors = t.Cast<Transform>().Count(c => c.name.StartsWith("Floor ", StringComparison.Ordinal) && Source(c.gameObject).StartsWith("SM_Bld_Apartment_0", StringComparison.Ordinal));
            bool ok = ground != null && Source(ground.gameObject).StartsWith("SM_Bld_Apartment_Door_0", StringComparison.Ordinal)
                      && roof != null && Source(roof.gameObject).StartsWith("SM_Bld_Apartment_Roof_0", StringComparison.Ordinal)
                      && foundation != null && floors == h.floors - 1;
            if (!ok) { notes.Add($"house {h.number}: ground {(ground != null ? Source(ground.gameObject) : "none")}, {floors} floor(s) over it, roof {(roof != null ? Source(roof.gameObject) : "none")}, foundation {(foundation != null ? "yes" : "none")}"); continue; }
            stand++;
            houses.Add((h, t, ground, foundation, MeshBox(t), MeshBox(ground)));
        }
        C(run, stand == Houses.Length && marker.houses.Length == Houses.Length,
          $"twelve houses stand: {stand} of {Houses.Length}, each a door module, its floor(s) and a roof of the kit on a foundation (the marker lists {marker.houses.Length})" +
          (notes.Count > 0 ? ": " + string.Join("; ", notes) : ""));

        foreach (var x in houses)
        {
            House h = x.h;
            Road road = Roads.OrderBy(r => Mathf.Abs(r.centre - x.box.center.x)).First();
            float s = Mathf.Sign(road.centre - x.box.center.x);

            // Its front faces its street: the door module's own mesh, its street side against its back.
            var (frontCount, backCount) = FrontAndBack(x.ground, s);
            float frontEdge = s > 0f ? x.door.max.x : x.door.min.x;
            C(run, frontCount >= FrontRatio * backCount && frontCount > 0,
              $"house {h.number}'s front faces the {road.street} street ({(s > 0f ? "east" : "west")}): its door module has {frontCount} vertices within {F(FrontSlab, "0.0")} m of its street side " +
              $"and {backCount} within {F(FrontSlab, "0.0")} m of its back ({F(FrontRatio, "0")}x or more); its front edge at x {F(frontEdge)} (the table's stoop line {F(h.stoopX, "0.00")})");

            // Its foot: the pavement in front of it, at its uphill end.
            float pavement = Height(p, frontEdge + s * PavementProbe, x.door.max.z, PavementOver, out string from);
            C(run, Mathf.Abs(x.door.min.y - pavement) <= FootSlack,
              $"house {h.number}'s foot {F(x.door.min.y)} is the pavement's height at its uphill end {F(pavement)} (x {F(frontEdge + s * PavementProbe, "0.00")}, z {F(x.door.max.z, "0.00")}, {from}) within {F(FootSlack, "0.00")} m: {F(Mathf.Abs(x.door.min.y - pavement))}");

            // Its foundation reaches the ground at its downhill end: a ray down beside each downhill corner meets the foundation's
            // top at the foot, and the ground there is above the foundation's bottom.
            MeshFilter stoneFilter = x.foundation.GetComponent<MeshFilter>();
            Bounds stone = MeshBox(x.foundation);
            Bounds body = MeshBox(x.t, c => !c.name.StartsWith("Roof", StringComparison.Ordinal) && !c.name.StartsWith("Foundation", StringComparison.Ordinal));
            bool covers = stone.min.x <= body.min.x + .02f && stone.max.x >= body.max.x - .02f && stone.min.z <= body.min.z + .02f && stone.max.z >= body.max.z - .02f;
            var said = new List<string>();
            bool reaches = covers;
            foreach (float cx in new[] { body.min.x + CornerIn, body.max.x - CornerIn })
            {
                float cz = body.min.z + CornerIn, from0 = x.door.min.y + .5f;
                float? top = TopBelow(stoneFilter, cx, cz, from0);
                float? earth = p.ground.Top(cx, cz, from0, out string what);
                bool onStone = top.HasValue && (!earth.HasValue || top.Value >= earth.Value) && Mathf.Abs(top.Value - x.door.min.y) <= FootSlack;
                float g = earth ?? Height(p, cx, cz, GroundOver, out what);
                bool buried = stone.min.y <= g - FootSlack;
                reaches &= onStone && buried;
                said.Add($"x {F(cx, "0.00")}: the first thing down is {(onStone ? $"the foundation at {F(top.Value)}" : top.HasValue ? $"the foundation at {F(top.Value)} (not at the foot)" : "not the foundation")}, the ground {F(g)} ({what}) {(buried ? "is above" : "is NOT above")} its bottom {F(stone.min.y)}");
            }
            C(run, reaches, $"house {h.number}'s foundation covers its footprint{(covers ? "" : " (it does NOT)")} and reaches the ground at its downhill end (z {F(body.min.z + CornerIn, "0.00")}): {string.Join("; ", said)}");

            // Nothing crosses it.
            var others = new List<(string name, Bounds box, bool row)>();
            foreach (var y in houses)
                if (y.t != x.t)
                {
                    float yFront = Mathf.Sign(Roads.OrderBy(r => Mathf.Abs(r.centre - y.box.center.x)).First().centre - y.box.center.x) > 0f ? y.door.max.x : y.door.min.x;
                    others.Add(($"house {y.h.number}", y.box, Mathf.Abs(yFront - frontEdge) < .1f));
                }
            foreach (var b in standing) others.Add((b.name, b.box, false));
            var crossing = new List<string>();
            var rows = new List<string>();
            string nearest = "nothing";
            float nearestGap = float.PositiveInfinity;
            foreach (var o in others)
            {
                float gap = Gap3(x.box, o.box);
                if (!Crossing(x.box, o.box))
                {
                    if (gap < nearestGap) { nearestGap = gap; nearest = o.name; }
                    continue;
                }
                float oz = Mathf.Min(x.box.max.z, o.box.max.z) - Mathf.Max(x.box.min.z, o.box.min.z);
                if (o.row && oz <= RowOverlap) rows.Add($"{o.name} beside it in the row ({F(oz, "0.00")} m of party line)");
                else crossing.Add($"{o.name} ({BoxText(o.box)})");
            }
            C(run, crossing.Count == 0,
              $"house {h.number}'s box ({BoxText(x.box)}) crosses no other house and no building that was there: " +
              (crossing.Count > 0 ? "it crosses " + string.Join(", ", crossing) : $"nearest {nearest}, {F(nearestGap, "0.00")} m") +
              (rows.Count > 0 ? "; it shares " + string.Join(", ", rows) : ""));

            // Its palette on every part.
            Material want = p.palettes.TryGetValue(h.palette, out Material m) ? m : null;
            var wrong = new List<string>();
            int partsSeen = 0;
            foreach (Renderer r in x.t.GetComponentsInChildren<Renderer>(true).Where(IsBuildingPart))
            {
                partsSeen++;
                Material[] mats = r.sharedMaterials;
                int atlas = 0;
                foreach (Material mat in mats)
                {
                    if (mat == null || !Atlas.IsMatch(mat.name)) continue;
                    atlas++;
                    if (mat != want) wrong.Add($"{r.name} wears {mat.name}");
                }
                if (atlas == 0) wrong.Add($"{r.name} wears none of the pack's palettes");
            }
            C(run, want != null && wrong.Count == 0 && partsSeen == h.floors + 1,
              $"house {h.number}'s {partsSeen} part(s) all wear PolygonCity_{h.palette} ({h.colour})" + (wrong.Count > 0 ? ": " + string.Join(", ", wrong) : ""));

            // Building's own rule: it neither shades the café's room by day nor stands in the orbit camera's way.
            Vector2[] footprint = CityPackChecks.Footprint(x.box);
            string shade = CityPackChecks.ShadowIntrusion(footprint, x.box.max.y);
            float camera = CityPackChecks.CameraClearanceHeight(footprint);
            C(run, shade == null && x.box.max.y <= camera,
              $"house {h.number} (top {F(x.box.max.y, "0.00")}) keeps the café's room out of its shadow (9:30 to 17:00){(shade != null ? $": NOT at {shade}" : "")} and stays under the orbit camera's lowest pass ({F(camera, "0.0")})");
        }

        // ---- nothing new on the asphalt, but a lamp's arm above ArmClear
        var onAsphalt = new List<string>();
        var over = new List<string>();
        foreach (MeshRenderer r in group.GetComponentsInChildren<MeshRenderer>(false).Where(q => q.enabled))
        {
            MeshFilter f = r.GetComponent<MeshFilter>();
            if (f == null || f.sharedMesh == null) continue;
            Bounds b = r.bounds;
            foreach (Road road in Roads)
            {
                if (b.max.x <= road.asphaltFrom + .01f || b.min.x >= road.asphaltTo - .01f) continue;
                Vector3[] v = WorldVertices(f);
                if (v == null) { onAsphalt.Add($"{Shared.PathOf(r.transform)} (its mesh can't be read)"); continue; }
                float lowest = float.PositiveInfinity;
                foreach (Vector3 w in v)
                {
                    if (w.x <= road.asphaltFrom || w.x >= road.asphaltTo) continue;
                    lowest = Mathf.Min(lowest, w.y - Height(p, w.x, w.z, PavementOver, out _));
                }
                if (float.IsPositiveInfinity(lowest)) continue;
                string what = $"{Shared.PathOf(r.transform)} over the {road.street} street's asphalt, {F(lowest, "0.00")} m up at its lowest";
                if (lowest > ArmClear) over.Add(what); else onAsphalt.Add(what);
            }
        }
        C(run, onAsphalt.Count == 0,
          $"nothing new stands on the asphalt of either street (x {F(Roads[0].asphaltFrom, "0.0")}..{F(Roads[0].asphaltTo, "0.0")}, {F(Roads[1].asphaltFrom, "0.0")}..{F(Roads[1].asphaltTo, "0.0")}) " +
          $"but a lamp's arm more than {F(ArmClear, "0")} m up" + (onAsphalt.Count > 0 ? ": " + string.Join("; ", onAsphalt) : "") +
          (over.Count > 0 ? "; overhead: " + string.Join("; ", over) : ""));

        // ---- the old boxes off
        Transform old = Shared.Find(run, OldHomesPath);
        C(run, old != null && !old.gameObject.activeSelf, $"the eight boxes are off ('{OldHomesPath}': {(old == null ? "not found" : old.gameObject.activeSelf ? "ON" : "off")})");

        // ---- the trees
        int treesOk = 0;
        var treeSaid = new List<string>();
        foreach (Transform t in marker.trees)
        {
            if (t == null || !t.gameObject.activeInHierarchy) { treeSaid.Add("a tree is missing"); continue; }
            Bounds b = MeshBox(t);
            Road road = Roads.FirstOrDefault(r => r.OnPavement(t.position.x));
            float pavement = Height(p, t.position.x, t.position.z, PavementOver, out string from);
            bool ok = road != null && Source(t.gameObject) == Tree && Mathf.Abs(b.min.y - pavement) <= FootSlack + Rise * TreeFootHalf;
            if (ok) treesOk++;
            treeSaid.Add($"({F(t.position.x, "0.0")}, {F(t.position.z, "0.0")}) on {(road != null ? road.street + " street's pavement" : "NO pavement")}, foot {F(b.min.y)} against the pavement {F(pavement)} ({from})");
        }
        C(run, treesOk == Trees.Length && marker.trees.Length == Trees.Length,
          $"four street trees stand on their pavements, each foot within {F(FootSlack + Rise * TreeFootHalf, "0.00")} m of the pavement under its trunk: {treesOk} of {Trees.Length} ({string.Join("; ", treeSaid)})");

        // ---- the night's lists
        NightWalk walk = p.walk;
        Renderer[] rends = walk.buildingRenderers;
        int[] pats = walk.windowPatterns;
        var at = new Dictionary<Renderer, int>();
        for (int i = 0; i < rends.Length; i++) if (rends[i] != null && !at.ContainsKey(rends[i])) at[rends[i]] = i;
        int listed = 0, patterned = 0;
        var missing = new List<string>();
        foreach (Renderer r in marker.parts)
        {
            if (r == null) { missing.Add("a part is gone"); continue; }
            if (!at.TryGetValue(r, out int i)) { missing.Add($"{Shared.PathOf(r.transform)} not in buildingRenderers"); continue; }
            listed++;
            if (i < pats.Length && pats[i] >= 0 && pats[i] <= 4) patterned++;
            else missing.Add($"{Shared.PathOf(r.transform)} has pattern {(i < pats.Length ? pats[i].ToString() : "none")} at index {i}");
        }
        int houseParts = houses.Sum(x => x.t.GetComponentsInChildren<Renderer>(true).Count(IsBuildingPart));
        C(run, rends.Length == pats.Length && listed == marker.parts.Length && patterned == marker.parts.Length && houseParts == marker.parts.Length && marker.parts.Length > 0,
          $"the night's lists line up: buildingRenderers {rends.Length}, windowPatterns {pats.Length}; all {houseParts} building parts of the houses are listed ({marker.parts.Length} in the marker, {listed} in buildingRenderers), " +
          $"each with a window pattern 0 to 4 at its own index ({patterned})" + (missing.Count > 0 ? ": " + string.Join("; ", missing.Take(8)) : ""));
        if (before != null)
        {
            int changed = 0;
            var which = new List<string>();
            for (int i = 0; i < before.renderers.Length; i++)
            {
                bool same = i < rends.Length && rends[i] == before.renderers[i]
                            && i < pats.Length && pats[i] == (i < before.patterns.Length ? before.patterns[i] : -1);
                if (same) continue;
                changed++;
                if (which.Count < 5) which.Add($"index {i}");
            }
            C(run, changed == 0,
              $"the {before.renderers.Length} building parts that were listed before keep their places and their patterns (compared one by one, before and after): {changed} changed" +
              (which.Count > 0 ? " (" + string.Join(", ", which) + ")" : ""));
        }

        // ---- the lamps
        var nightOnly = new HashSet<GameObject>(walk.nightOnly.Where(g => g != null));
        var lampLights = new HashSet<Light>(walk.lampLights.Where(l => l != null));
        Transform posts = group.Find("Lamp posts");
        var poles = posts != null ? posts.Cast<Transform>().ToList() : new List<Transform>();
        int lampsOk = 0, west = 0, east = 0;
        var lampSaid = new List<string>();
        foreach (GameObject lamp in marker.lamps)
        {
            if (lamp == null) { lampSaid.Add("a lamp is gone"); continue; }
            Light light = lamp.GetComponent<Light>();
            Vector3 head = lamp.transform.position;
            Transform pole = poles.OrderBy(q => Flat(q.position - head).magnitude).FirstOrDefault();
            Road road = pole != null ? Roads.FirstOrDefault(r => r.OnPavement(pole.position.x)) : null;
            bool overIt = road != null && head.x > road.asphaltFrom && head.x < road.asphaltTo && head.y - Height(p, head.x, head.z, PavementOver, out _) > ArmClear;
            bool lightOk = light != null && light.type == LightType.Spot && Mathf.Approximately(light.spotAngle, LampAngle) && Mathf.Approximately(light.range, LampRange)
                           && Mathf.Approximately(light.intensity, LampIntensity) && light.color == NightWalkSteps.LampColour && light.shadows == LightShadows.None;
            bool ok = !lamp.activeSelf && nightOnly.Contains(lamp) && light != null && lampLights.Contains(light) && lightOk && overIt;
            if (ok) { lampsOk++; if (road.street == Street.West) west++; else east++; }
            lampSaid.Add($"{lamp.name}: {(lamp.activeSelf ? "ON" : "off")}, {(nightOnly.Contains(lamp) ? "in" : "NOT in")} nightOnly, its light {(light != null && lampLights.Contains(light) ? "in" : "NOT in")} lampLights" +
                         $"{(lightOk ? "" : " (its light isn't the night's lamp)")}, its head {V(head)} {(overIt ? $"over the {road.street} street's asphalt" : "NOT over its street's asphalt")}");
        }
        C(run, lampsOk == Lamps.Length && marker.lamps.Length == Lamps.Length && west == 2 && east == 2,
          $"four lamps, two a street ({west} west, {east} east), each listed in nightOnly with its light in lampLights (a spot, {F(LampAngle, "0")}°, range {F(LampRange, "0")}, intensity {F(LampIntensity, "0")}, no shadows), " +
          $"each off in Edit Mode, each head over its own street's asphalt: {lampsOk} of {Lamps.Length} ({string.Join("; ", lampSaid)})");
    }

    // ================================================================== the undo's second half: windowPatterns trimmed

    sealed class Trim { public NightWalk walk; public List<Renderer> keep = new List<Renderer>(); public List<int> patterns = new List<int>(); public int had; }

    // Read before the shared undo runs: which entries of buildingRenderers are this step's (its record's list entries), and the
    // patterns of every other entry, in order.
    static Trim TrimPlan()
    {
        try
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return null;
            GameObject cafe = SceneManager.GetActiveScene().GetRootGameObjects().FirstOrDefault(g => g.name == Shared.CafeRootName);
            if (cafe == null) return null;
            CafeRedesignRecord record = Shared.RecordOf(cafe.transform, Title);
            if (record == null) return null;
            NightWalk walk = cafe.GetComponentsInChildren<NightWalk>(true).FirstOrDefault();
            if (walk == null) return null;
            var mine = new HashSet<Object>(record.listed.Where(l => l.owner == walk && l.field == "buildingRenderers" && l.item != null).Select(l => l.item));
            var trim = new Trim { walk = walk, had = walk.windowPatterns.Length };
            for (int i = 0; i < walk.buildingRenderers.Length; i++)
            {
                Renderer r = walk.buildingRenderers[i];
                if (r != null && mine.Contains(r)) continue;
                trim.keep.Add(r);
                trim.patterns.Add(i < walk.windowPatterns.Length ? walk.windowPatterns[i] : -1);
            }
            return trim;
        }
        catch (Exception e)
        {
            Debug.LogWarning("[" + Title + "] Couldn't read the night's lists before the undo: " + e.Message);
            return null;
        }
    }

    static void TrimPatterns(Trim trim)
    {
        string tag = "[" + Title + "] ";
        GameObject cafe = SceneManager.GetActiveScene().GetRootGameObjects().FirstOrDefault(g => g.name == Shared.CafeRootName);
        if (cafe == null || Shared.RecordOf(cafe.transform, Title) != null || trim.walk == null) return;   // the undo didn't happen
        NightWalk walk = trim.walk;
        Renderer[] now = walk.buildingRenderers;
        bool same = now.Length == trim.keep.Count;
        for (int i = 0; same && i < now.Length; i++) same = now[i] == trim.keep[i];
        int[] patterns;
        if (same) patterns = trim.patterns.ToArray();
        else
        {
            // Someone else changed the list meanwhile: each entry keeps the pattern its renderer had before the undo, in order.
            var queue = new Dictionary<Renderer, Queue<int>>();
            for (int i = 0; i < trim.keep.Count; i++)
            {
                Renderer r = trim.keep[i];
                if (r == null) continue;
                if (!queue.TryGetValue(r, out Queue<int> q)) queue[r] = q = new Queue<int>();
                q.Enqueue(trim.patterns[i]);
            }
            patterns = now.Select(r => r != null && queue.TryGetValue(r, out Queue<int> q) && q.Count > 0 ? q.Dequeue() : -1).ToArray();
        }
        Undo.RecordObject(walk, Title + " - Undo");
        walk.windowPatterns = patterns;
        EditorUtility.SetDirty(walk);
        EditorSceneManager.MarkSceneDirty(walk.gameObject.scene);
        if (walk.buildingRenderers.Length == walk.windowPatterns.Length)
            Debug.Log($"{tag}UNDONE. The night's window lists line up again: {walk.buildingRenderers.Length} building parts, {walk.windowPatterns.Length} window patterns " +
                      $"(windowPatterns {trim.had} -> {walk.windowPatterns.Length}{(same ? "" : "; the list had changed since the step, so each part kept its own pattern")}). Save the scene.");
        else
            Debug.LogError($"{tag}The undo's lists do NOT line up: {walk.buildingRenderers.Length} building parts, {walk.windowPatterns.Length} window patterns.");
    }

    static bool RecordInScene()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return false;
        GameObject cafe = SceneManager.GetActiveScene().GetRootGameObjects().FirstOrDefault(g => g.name == Shared.CafeRootName);
        return cafe != null && Shared.RecordOf(cafe.transform, Title) != null;
    }

    // ================================================================== photos (before and after)

    static void Photos(Shared.Run run)
    {
        Plan p = plan;
        float fov = WorldScout.WalkingFov;
        // Up each street from its junction, at eye height (the brief's spots; the Night 0 lab takes the same by night).
        Shared.Photo(run, "01-up-west-street-from-the-junction", new Vector3(-12.2f, Eye, 23.5f), new Vector3(-12.2f, 6f, 65f), fov);
        Shared.Photo(run, "02-up-east-street-from-the-junction", new Vector3(12.9f, Eye, 23.5f), new Vector3(12.9f, 6f, 65f), fov);
        // Each street from 9 m up at its foot (the scout's hill-crest-and-flanks frames).
        Shared.Photo(run, "03-west-street-from-9m-at-its-foot", new Vector3(-12.2f, 9f, 31f), new Vector3(-12.2f, 8f, 72f), 60f);
        Shared.Photo(run, "04-east-street-from-9m-at-its-foot", new Vector3(12.9f, 9f, 31f), new Vector3(12.9f, 8f, 72f), 60f);
        // The hill from the roof (as the plan's 28).
        Shared.Photo(run, "05-the-hill-from-the-roof", new Vector3(0f, 26f, 8f), new Vector3(0f, 6f, 58f), 60f);
        Shared.GameCameraPhoto(run, "06-game-camera");
        // Each street's houses from the side: from the far pavement at z 60, looking across.
        foreach (Road road in Roads)
        {
            string name = road.street.ToString().ToLowerInvariant();
            float westSide = (road.westFrom + road.westTo) * .5f, eastSide = (road.eastFrom + road.eastTo) * .5f;
            float y = (p != null ? Height(p, eastSide, 60f, PavementOver, out _) : Rise * (60f - HillFrom) + PavementOver) + Eye;
            Shared.Photo(run, $"07-{name}-street-west-side-from-across", new Vector3(eastSide, y, 60f), new Vector3(westSide - 4f, y + 1.5f, 61f), 70f);
            Shared.Photo(run, $"08-{name}-street-east-side-from-across", new Vector3(westSide, y, 60f), new Vector3(eastSide + 4f, y + 1.5f, 57f), 70f);
        }
    }

    // ================================================================== placing a purchased piece (as PolygonCityDressing.Put does)

    // Decorative only: no physics, lights, particles or scripts; static for batching. Registered with the step's record.
    static GameObject Put(Shared.Run run, GameObject prefab, Transform parent, string name)
    {
        var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
        if (go == null) throw new InvalidOperationException($"{prefab.name} couldn't be placed.");
        Shared.Made(run, go);
        go.name = name;
        foreach (Collider c in go.GetComponentsInChildren<Collider>(true)) { c.enabled = false; RecordObject(c); }
        foreach (Light l in go.GetComponentsInChildren<Light>(true)) { l.enabled = false; RecordObject(l); }
        foreach (ParticleSystem ps in go.GetComponentsInChildren<ParticleSystem>(true)) { ps.gameObject.SetActive(false); RecordObject(ps.gameObject); }
        foreach (MonoBehaviour m in go.GetComponentsInChildren<MonoBehaviour>(true)) if (m != null) { m.enabled = false; RecordObject(m); }
        foreach (Transform t in go.GetComponentsInChildren<Transform>(true))
        {
            GameObjectUtility.SetStaticEditorFlags(t.gameObject, StaticEditorFlags.BatchingStatic);
            RecordObject(t.gameObject);
        }
        RecordObject(go);
        return go;
    }

    // Every slot wearing one of the pack's palettes takes this one.
    static void Recolour(GameObject go, Material palette)
    {
        foreach (Renderer r in go.GetComponentsInChildren<Renderer>(true))
        {
            Material[] mats = r.sharedMaterials;
            bool changed = false;
            for (int i = 0; i < mats.Length; i++)
                if (mats[i] != null && Atlas.IsMatch(mats[i].name) && mats[i] != palette) { mats[i] = palette; changed = true; }
            if (!changed) continue;
            r.sharedMaterials = mats;
            RecordObject(r);
        }
    }

    static void RecordInstance(Transform t) => RecordObject(t);

    static void RecordObject(Object o)
    {
        if (PrefabUtility.IsPartOfPrefabInstance(o)) PrefabUtility.RecordPrefabInstancePropertyModifications(o);
    }

    // The night's own test for a building part (NightWalkSteps.SetUp): its nearest prefab root comes from an SM_Bld_ prefab.
    static bool IsBuildingPart(Renderer r)
    {
        if (r == null || r is ParticleSystemRenderer) return false;
        GameObject root = PrefabUtility.GetNearestPrefabInstanceRoot(r.gameObject);
        return root != null && Source(root).StartsWith("SM_Bld_", StringComparison.Ordinal);
    }

    static string Source(GameObject go)
    {
        GameObject src = go != null ? PrefabUtility.GetCorrespondingObjectFromSource(go) : null;
        return src != null ? src.name : "";
    }

    static Transform Child(Transform t, string prefix)
    {
        foreach (Transform c in t) if (c.name.StartsWith(prefix, StringComparison.Ordinal)) return c;
        return null;
    }

    // ================================================================== reading the scene

    // The buildings standing under Hill (each direct child but this step's group, by its active renderers' bounds).
    static List<(string name, Bounds box)> Standing(Transform hill, Transform skip)
    {
        var list = new List<(string, Bounds)>();
        foreach (Transform child in hill)
        {
            if (child == skip || child.name == GroupName || !child.gameObject.activeInHierarchy) continue;
            Renderer[] rs = child.GetComponentsInChildren<Renderer>(false).Where(r => r.enabled && !(r is ParticleSystemRenderer)).ToArray();
            if (rs.Length == 0) continue;
            Bounds b = rs[0].bounds;
            foreach (Renderer r in rs) b.Encapsulate(r.bounds);
            list.Add((child.name, b));
        }
        return list;
    }

    // Its door module's vertices: how many lie within FrontSlab of the side toward the street (s = +1 east, -1 west), and how many
    // within FrontSlab of the side away from it.
    static (int front, int back) FrontAndBack(Transform module, float s)
    {
        var points = new List<float>();
        foreach (MeshFilter f in module.GetComponentsInChildren<MeshFilter>(false))
        {
            Vector3[] v = WorldVertices(f);
            if (v != null) points.AddRange(v.Select(w => w.x * s));
        }
        if (points.Count == 0) return (0, 0);
        float max = points.Max(), min = points.Min();
        return (points.Count(q => q > max - FrontSlab), points.Count(q => q < min + FrontSlab));
    }

    // The highest of one mesh's triangles straight under (x, z) at or below fromY, or null.
    static float? TopBelow(MeshFilter f, float x, float z, float fromY)
    {
        if (f == null || f.sharedMesh == null) return null;
        Vector3[] v = WorldVertices(f);
        if (v == null) return null;
        float? best = null;
        Mesh m = f.sharedMesh;
        for (int s = 0; s < m.subMeshCount; s++)
        {
            if (m.GetTopology(s) != MeshTopology.Triangles) continue;
            int[] t = m.GetTriangles(s);
            for (int i = 0; i + 2 < t.Length; i += 3)
                if (Ground.YAt(v[t[i]], v[t[i + 1]], v[t[i + 2]], x, z, out float y) && y <= fromY + 1e-4f && (!best.HasValue || y > best.Value)) best = y;
        }
        return best;
    }

    static Vector3[] WorldVertices(MeshFilter f)
    {
        Mesh m = f != null ? f.sharedMesh : null;
        if (m == null) return null;
        Vector3[] v;
        try { v = m.vertices; }
        catch (Exception) { return null; }
        if (v == null || v.Length != m.vertexCount) return null;
        Matrix4x4 toWorld = f.transform.localToWorldMatrix;
        for (int i = 0; i < v.Length; i++) v[i] = toWorld.MultiplyPoint3x4(v[i]);
        return v;
    }

    // The ground's height at (x, z): the highest triangle of the street meshes there, or the formula (fallbackOver: the surface's
    // height over the asphalt line, -0.02 a pavement, -0.23 bare ground) where none lies under the point.
    static float Height(Plan p, float x, float z, float fallbackOver, out string from)
    {
        from = null;
        float? y = p != null && p.ground != null ? p.ground.Top(x, z, float.PositiveInfinity, out from) : null;
        if (y.HasValue) { from = "measured on '" + from + "'"; return y.Value; }
        from = "the formula: no street mesh under it";
        return z <= HillFrom ? fallbackOver : Rise * (z - HillFrom) + fallbackOver;
    }

    // The street meshes as triangles in world space, read once (their meshes have no collider: a vertical ray at their vertices).
    sealed class Ground
    {
        struct Tri { public Vector3 a, b, c; public float x0, x1, z0, z1; public int name; }

        readonly List<Tri> tris = new List<Tri>();
        readonly List<string> names = new List<string>();
        public readonly List<string> unreadable = new List<string>();
        public int Renderers { get; private set; }
        public int Triangles => tris.Count;
        public IEnumerable<string> Names => names;

        public Ground(IEnumerable<MeshFilter> filters)
        {
            foreach (MeshFilter f in filters)
            {
                Vector3[] v = WorldVertices(f);
                if (v == null) { unreadable.Add(Shared.PathOf(f.transform)); continue; }
                Renderers++;
                int name = names.Count;
                names.Add(f.name);
                Mesh m = f.sharedMesh;
                for (int s = 0; s < m.subMeshCount; s++)
                {
                    if (m.GetTopology(s) != MeshTopology.Triangles) continue;
                    int[] t = m.GetTriangles(s);
                    for (int i = 0; i + 2 < t.Length; i += 3)
                    {
                        Vector3 a = v[t[i]], b = v[t[i + 1]], c = v[t[i + 2]];
                        tris.Add(new Tri
                        {
                            a = a, b = b, c = c, name = name,
                            x0 = Mathf.Min(a.x, Mathf.Min(b.x, c.x)), x1 = Mathf.Max(a.x, Mathf.Max(b.x, c.x)),
                            z0 = Mathf.Min(a.z, Mathf.Min(b.z, c.z)), z1 = Mathf.Max(a.z, Mathf.Max(b.z, c.z)),
                        });
                    }
                }
            }
        }

        // The highest surface straight under (x, z) at or below fromY, and the name of its mesh; null where there is none.
        public float? Top(float x, float z, float fromY, out string what)
        {
            what = null;
            float? best = null;
            foreach (Tri t in tris)
            {
                if (x < t.x0 - 1e-4f || x > t.x1 + 1e-4f || z < t.z0 - 1e-4f || z > t.z1 + 1e-4f) continue;
                if (!YAt(t.a, t.b, t.c, x, z, out float y) || y > fromY + 1e-4f) continue;
                if (!best.HasValue || y > best.Value) { best = y; what = names[t.name]; }
            }
            return best;
        }

        // A triangle's height over (x, z), when (x, z) lies inside it seen from above (a vertical face has none).
        public static bool YAt(Vector3 a, Vector3 b, Vector3 c, float x, float z, out float y)
        {
            y = 0f;
            float d = (b.z - c.z) * (a.x - c.x) + (c.x - b.x) * (a.z - c.z);
            if (Mathf.Abs(d) < 1e-9f) return false;
            float u = ((b.z - c.z) * (x - c.x) + (c.x - b.x) * (z - c.z)) / d;
            float v = ((c.z - a.z) * (x - c.x) + (a.x - c.x) * (z - c.z)) / d;
            float w = 1f - u - v;
            const float e = -1e-5f;
            if (u < e || v < e || w < e) return false;
            y = u * a.y + v * b.y + w * c.y;
            return true;
        }
    }

    // ================================================================== geometry

    // The world box of a piece's meshes (active, drawn), its mesh bounds through its transforms. keep: which of root's children
    // (each mesh by the child of root it is under) count; null, all.
    static Bounds MeshBox(Transform root, Func<Transform, bool> keep = null)
    {
        bool any = false;
        var result = new Bounds();
        foreach (MeshFilter f in root.GetComponentsInChildren<MeshFilter>(false))
        {
            if (f.sharedMesh == null) continue;
            MeshRenderer r = f.GetComponent<MeshRenderer>();
            if (r == null || !r.enabled) continue;
            if (keep != null && !keep(TopChild(root, f.transform))) continue;
            Bounds b = Transformed(f.sharedMesh.bounds, f.transform.localToWorldMatrix);
            if (!any) { result = b; any = true; }
            else result.Encapsulate(b);
        }
        return any ? result : new Bounds(root.position, Vector3.zero);
    }

    // The child of root that t is under (t itself when it is one; root when t is root).
    static Transform TopChild(Transform root, Transform t)
    {
        Transform x = t;
        while (x != null && x.parent != root && x != root) x = x.parent;
        return x ?? t;
    }

    // A piece's meshes' box in another transform's space.
    static Bounds LocalBox(Transform piece, Transform space)
    {
        bool any = false;
        var result = new Bounds();
        foreach (MeshFilter f in piece.GetComponentsInChildren<MeshFilter>(false))
        {
            if (f.sharedMesh == null) continue;
            Bounds b = Transformed(f.sharedMesh.bounds, space.worldToLocalMatrix * f.transform.localToWorldMatrix);
            if (!any) { result = b; any = true; }
            else result.Encapsulate(b);
        }
        return result;
    }

    // A prefab asset's meshes' box in its own root's space.
    static Bounds AssetBox(GameObject asset)
    {
        bool any = false;
        var result = new Bounds();
        foreach (MeshFilter f in asset.GetComponentsInChildren<MeshFilter>(true))
        {
            if (f.sharedMesh == null) continue;
            Bounds b = Transformed(f.sharedMesh.bounds, asset.transform.worldToLocalMatrix * f.transform.localToWorldMatrix);
            if (!any) { result = b; any = true; }
            else result.Encapsulate(b);
        }
        return result;
    }

    static Bounds Transformed(Bounds b, Matrix4x4 m)
    {
        Vector3 lo = Vector3.positiveInfinity, hi = Vector3.negativeInfinity;
        for (int i = 0; i < 8; i++)
        {
            var corner = new Vector3((i & 1) == 0 ? b.min.x : b.max.x, (i & 2) == 0 ? b.min.y : b.max.y, (i & 4) == 0 ? b.min.z : b.max.z);
            Vector3 w = m.MultiplyPoint3x4(corner);
            lo = Vector3.Min(lo, w);
            hi = Vector3.Max(hi, w);
        }
        return MinMax(lo, hi);
    }

    static Bounds MinMax(Vector3 min, Vector3 max)
    {
        var b = new Bounds();
        b.SetMinMax(min, max);
        return b;
    }

    // Two boxes cross when they overlap by more than a centimetre on every axis.
    static bool Crossing(Bounds a, Bounds b) =>
        Mathf.Min(a.max.x, b.max.x) - Mathf.Max(a.min.x, b.min.x) > .01f &&
        Mathf.Min(a.max.y, b.max.y) - Mathf.Max(a.min.y, b.min.y) > .01f &&
        Mathf.Min(a.max.z, b.max.z) - Mathf.Max(a.min.z, b.min.z) > .01f;

    // The gap between two boxes (0 when they touch or cross).
    static float Gap3(Bounds a, Bounds b)
    {
        float dx = Mathf.Max(0f, Mathf.Max(a.min.x - b.max.x, b.min.x - a.max.x));
        float dy = Mathf.Max(0f, Mathf.Max(a.min.y - b.max.y, b.min.y - a.max.y));
        float dz = Mathf.Max(0f, Mathf.Max(a.min.z - b.max.z, b.min.z - a.max.z));
        return Mathf.Sqrt(dx * dx + dy * dy + dz * dz);
    }

    static Road RoadOf(Street street) => Roads.First(r => r.street == street);
    static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);
    static float Heading(Vector3 v) => Mathf.Repeat(Mathf.Atan2(v.x, v.z) * Mathf.Rad2Deg, 360f);
    static string F(float f, string format = "0.000") => Shared.F(f, format);
    static string V(Vector3 v) => Shared.V(v);
    static string BoxText(Bounds b) => Shared.BoundsText(b);
}
#endif
