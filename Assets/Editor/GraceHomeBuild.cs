#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

// ---------------------------------------------------------------------------
// GRACE'S NEW HOUSE, BUILT (16 Nov 2026; claude/grace-house-kitpass-design-2026-11-16.md §4)
//
// His note of 15 Nov 2026: "it should be wider or bigger, because its very constricted when i go inside the house ... remember
// everyones interior design of the houses should be open, so that ace can sneak around in the houses." The plan (Tools/claude/
// grace_house/house.py → GraceHomePlan) passed its grey block-out on his Mac (0125700); this builds the real house from it, a set
// of its own at (640, 0, -640) turned as her street front is (GraceHouse's Cell):
//   * the shell from the plan (GraceHomeShell): every wall cut round its doorways and windows, each face in its own room's finish,
//     split at 0.9 m for the house view's cut-away (GraceHouse.Wall: solid below, a ghost above while in the way), the skirting,
//     picture rail and cornice run along the real faces; floors and ceilings a room at a time (the stairwell open upstairs);
//   * the art by name (GraceHomeKit: the GHM_ pieces from the two Blender scripts, the GH_ furniture that still fits; a labelled
//     grey stand-in the plan's size where a piece hasn't landed); doorways, her bedroom's two pairs of doors and her front door
//     (GraceHomeDoor), the windows, the stairs and their rail, the furniture at the plan's places facing into its room, the
//     thirteen lamps (GraceHomeLamp: a light and the fitting's glow);
//   * colliders that are the plan's solids (walls, the furniture's footprints as walks.py walked them, the stairs as ramps, the
//     rail round the stairwell, the windows' glass);
//   * outside her windows, the street as it is: the buildings in front of and behind her street front copied (meshes only, no
//     colliders, no shadows) to the same places round the house, and the street's nearest lamps; behind her street door a short
//     dark hall (her door opens onto it; the blink is the way on);
//   * GraceHouse on the root (Cell on), its parts filled in.
// Menus (Fixit Fidget > Night):
//   * "Grace's new house 2 - Build it and photograph (nothing kept)": in a scene of its own, photographed (first person in every
//     room, the house view on each floor, at night by her lamps), then closed. Logs/Night/grace-home-<time>/.
//   * "Grace's new house 4 - Walk through it at night (lab, nothing kept)": a lab session at her door at 11 PM, the house built
//     into the playing scene only (her old rooms switched off for the session), Ace through her door, along every one of his ways,
//     and out again, photographed (GraceHomeWalkLab).
//   * "Grace's new house 3 - Put it in the scene" / "5 - Take it back out": the house into the scene for good (her old rooms
//     switched off, never deleted; Grace moved in), and the way back. Recorded for Undo.
// ---------------------------------------------------------------------------
static class GraceHomeBuild
{
    const string Menu = "Fixit Fidget/Night/";
    public const string Tag = "[Grace's new house] ";
    public const string RootName = "Grace's house (inside)", StreetHallName = "Grace's new house: the hall behind her street door";
    public static readonly Vector3 CellAt = new Vector3(640f, 0f, -640f);
    /// <summary>The walls' cut (metres above their floor): GraceHouse fades what's above it while it stands in the way.</summary>
    const float CutH = .9f;
    const float W = GraceHomePlan.W, D = GraceHomePlan.D, Up = GraceHomePlan.Up, Ceil0 = GraceHomePlan.Ceil0, Ceil1 = GraceHomePlan.Ceil1;
    const float ExtT = GraceHomePlan.ExtT, WallT = GraceHomePlan.WallT;

    public sealed class Built
    {
        public Transform root, ground, first, outside;
        public readonly List<GraceHouse.Wall> walls = new();
        public readonly List<GraceHouse.Piece> pieces = new();
        public readonly List<Renderer> ceilings = new();
        public readonly List<GraceHomeLamp> lamps = new();
        public readonly List<GraceHomeDoor> doors = new();
        public readonly List<string> standIns = new(), placed = new(), notes = new();
        public int copies, streetLights;
    }

    /// <summary>What the scene holds of her: her old rooms (GraceHouse with Cell off), her street front and its door.</summary>
    public sealed class Scene
    {
        public GraceHouse old;
        public Transform building;
        public StreetDoor door;
        public Quaternion rotation = Quaternion.identity;
        public GraceAtHome resident;
    }

    public static Scene Find()
    {
        var s = new Scene();
        foreach (GraceHouse h in Object.FindObjectsByType<GraceHouse>(FindObjectsInactive.Include))
            if (h != null && !h.cell && h.gameObject.scene.IsValid()) { s.old = h; break; }
        if (s.old != null)
        {
            s.building = s.old.house;
            s.door = s.old.door;
            s.rotation = s.old.transform.rotation;
            s.resident = s.old.GetComponent<GraceAtHome>();
        }
        return s;
    }

    // ================================================================== the build

    sealed class Ctx
    {
        public Built b;
        public GraceHomeKit.Manifest manifest;
        public Dictionary<string, Material> mats;
        public readonly HashSet<string> configured = new();
        public readonly SortedSet<string> unmapped = new();
        public StringBuilder report;
        public Material trim, ceiling, section, standIn, glass, glow;
        public readonly Dictionary<string, Material> finish = new();
        public Scene scene;
        // Wall faces by plane, for what hangs on them (her photos): storey, along x?, the face's plane, from, to, its entry.
        public readonly List<(int storey, bool fixedY, float t, float s0, float s1, int side, GraceHouse.Wall wall)> faces = new();
    }

    /// <summary>Builds the house under a new root at <paramref name="at"/> turned <paramref name="rotation"/>, in the active scene.</summary>
    public static Built Build(Vector3 at, Quaternion rotation, Scene scene, bool streetSide, StringBuilder report)
    {
        var c = new Ctx { b = new Built(), report = report, scene = scene };
        report.AppendLine("The art:");
        c.manifest = GraceHomeKit.ReadManifests(report);
        c.mats = GraceHomeKit.Materials(c.manifest, report);
        int made = 0, tex = 0;
        c.trim = Own("GHM_Trim", "F2EEE3", .45f, ref made, ref tex, c);
        c.ceiling = Own("GHM_Ceiling", "F1EDE5", .08f, ref made, ref tex, c);
        c.section = Own("GHM_Section", "4A4540", .1f, ref made, ref tex, c);
        c.standIn = Own("GHM_StandIn", "B9B2A6", .15f, ref made, ref tex, c);
        c.glass = Own("GHM_Glass_Clear", "B9D2DD40", .9f, ref made, ref tex, c);
        c.glow = Own("GHM_Glow_Warm", "FFE7C2", .3f, ref made, ref tex, c);

        var root = new GameObject(RootName);
        root.SetActive(false);   // its GraceHouse wakes with its parts filled in, not before
        root.transform.SetPositionAndRotation(at, rotation);
        c.b.root = root.transform;
        c.b.ground = Child(root.transform, "Ground floor");
        c.b.first = Child(root.transform, "First floor");
        c.b.outside = Child(root.transform, "Outside her windows (the street as it is: meshes only)");

        report.AppendLine();
        report.AppendLine("The house:");
        Floors(c);
        Walls(c);
        Openings(c);
        Stairs(c);
        Furniture(c);
        Lamps(c);
        if (scene.door != null) Backdrop(c, scene);
        else report.AppendLine("  no street door found: no street outside her windows");
        if (streetSide && scene.door != null && scene.building != null) StreetHall(c, scene);
        if (c.unmapped.Count > 0) report.AppendLine("  materials the models name that aren't made yet: " + string.Join(", ", c.unmapped));
        report.AppendLine($"  {c.b.placed.Count} pieces from the art, {c.b.standIns.Count} stand-ins" +
                          (c.b.standIns.Count > 0 ? ": " + string.Join(", ", c.b.standIns.Distinct()) : ""));
        foreach (string n in c.b.notes) report.AppendLine("  note: " + n);
        return c.b;
    }

    static Material Own(string name, string hex, float smooth, ref int made, ref int tex, Ctx c)
    {
        if (c.mats.TryGetValue(name, out Material m) && m != null) return m;
        m = GraceHomeKit.Make(name, hex, smooth, null, Vector2.one, ref made, ref tex);
        c.mats[name] = m;
        return m;
    }

    static Transform Child(Transform parent, string name)
    {
        var t = new GameObject(name).transform;
        t.SetParent(parent, false);
        return t;
    }

    static Transform StoreyOf(Ctx c, int storey) => storey == 0 ? c.b.ground : c.b.first;
    static float FloorOf(int storey) => storey == 0 ? 0f : Up;
    static float CeilingOf(int storey) => storey == 0 ? Ceil0 : Up + Ceil1;
    static Vector3 L(float x, float y, float z) => GraceHomeMesh.L(x, y, z);
    static Vector3 LD(float x, float y) => GraceHomeMesh.LD(x, y, 0f);
    static Quaternion Facing(float x, float y) => Quaternion.LookRotation(LD(x, y), Vector3.up);
    static Quaternion FacingDegrees(float degrees) => Facing(Mathf.Cos(degrees * Mathf.Deg2Rad), Mathf.Sin(degrees * Mathf.Deg2Rad));

    // ---- finishes: the plan's words (house.py's finishes) to materials ----

    static readonly Dictionary<string, (string hex, float smooth)> FinishColours = new()
    {
        ["boards"] = ("9A6A40", .35f), ["cream"] = ("EEE5CF", .08f), ["sage paper"] = ("A6B597", .1f), ["oxblood paper"] = ("6B2B2B", .1f),
        ["check tiles"] = ("D6CBB2", .4f), ["butter"] = ("EFD994", .08f), ["carpet"] = ("8F8299", .02f), ["blue paper"] = ("93A9C3", .1f),
        ["ochre"] = ("C9973F", .1f), ["white tiles"] = ("ECEAE4", .5f), ["mint tiles"] = ("A8D5C1", .55f), ["bare boards"] = ("B39A79", .15f),
        ["grey"] = ("9B958C", .08f),
    };

    static Material Finish(Ctx c, string word)
    {
        if (string.IsNullOrEmpty(word)) return c.standIn;
        if (c.finish.TryGetValue(word, out Material f)) return f;
        if (c.manifest.finishes.TryGetValue(word, out string name) && c.mats.TryGetValue(name, out Material m) && m != null)
            return c.finish[word] = m;
        (string hex, float smooth) = FinishColours.TryGetValue(word, out var fc) ? fc : ("B9B2A6", .1f);
        int made = 0, tex = 0;
        m = GraceHomeKit.Make("GHM_Finish_" + Safe(word), hex, smooth, null, Vector2.one, ref made, ref tex);
        return c.finish[word] = m;
    }

    static (string floor, string walls) FinishesOf(string room)
    {
        foreach (var f in GraceHomePlan.Finishes) if (f.room == room) return (f.floor, f.walls);
        return ("boards", "cream");
    }

    static string Safe(string s)
    {
        var b = new StringBuilder();
        foreach (string w in s.Split(' ', '-', '\'', '(', ')', ','))
            if (w.Length > 0) b.Append(char.ToUpperInvariant(w[0])).Append(w.Substring(1));
        return b.ToString();
    }

    // ================================================================== floors and ceilings

    static IEnumerable<(float x0, float y0, float x1, float y1)> Minus((float x0, float y0, float x1, float y1) r, (float x0, float y0, float x1, float y1) hole)
    {
        if (hole.x1 <= r.x0 || hole.x0 >= r.x1 || hole.y1 <= r.y0 || hole.y0 >= r.y1) { yield return r; yield break; }
        float hx0 = Mathf.Max(r.x0, hole.x0), hx1 = Mathf.Min(r.x1, hole.x1), hy0 = Mathf.Max(r.y0, hole.y0), hy1 = Mathf.Min(r.y1, hole.y1);
        if (hy0 > r.y0) yield return (r.x0, r.y0, r.x1, hy0);
        if (hy1 < r.y1) yield return (r.x0, hy1, r.x1, r.y1);
        if (hx0 > r.x0) yield return (r.x0, hy0, hx0, hy1);
        if (hx1 < r.x1) yield return (hx1, hy0, r.x1, hy1);
    }

    static void Floors(Ctx c)
    {
        var hole = GraceHomePlan.Void;
        int rooms = 0;
        foreach (var room in GraceHomePlan.Rooms)
        {
            var (floorWord, _) = FinishesOf(room.name);
            Material floor = Finish(c, floorWord);
            float z = FloorOf(room.storey);
            var rect = (room.x0, room.y0, room.x1, room.y1);
            var floorRects = room.storey == 1 ? Minus(rect, hole).ToList() : new List<(float, float, float, float)> { rect };
            var ceilRects = room.storey == 0 ? Minus(rect, hole).ToList() : new List<(float, float, float, float)> { rect };
            var fm = new GraceHomeMesh();
            foreach (var r in floorRects) fm.Flat(r.Item1, r.Item2, r.Item3, r.Item4, z, true, floor);
            var fo = fm.Make($"Floor: {room.name}", StoreyOf(c, room.storey), castShadows: false);
            foreach (var r in floorRects)
                Solid(fo.transform, r.Item1, r.Item2, z - (room.storey == 0 ? .2f : GraceHomePlan.Slab), r.Item3, r.Item4, z);
            var cm = new GraceHomeMesh();
            foreach (var r in ceilRects) cm.Flat(r.Item1, r.Item2, r.Item3, r.Item4, CeilingOf(room.storey), false, c.ceiling);
            var co = cm.Make($"Ceiling: {room.name}", StoreyOf(c, room.storey));
            if (co.TryGetComponent(out Renderer cr)) c.b.ceilings.Add(cr);
            rooms++;
        }
        // The slab's edge round the stairwell (seen from the stairs), and the roof over everything upstairs (casts the moon's shadow).
        var edge = new GraceHomeMesh();
        edge.WallFace(false, hole.x1, hole.y0, hole.y1, Ceil0, Up, -1, c.ceiling);
        edge.WallFace(true, hole.y0, hole.x0, hole.x1, Ceil0, Up, 1, c.ceiling);
        edge.WallFace(true, hole.y1, hole.x0, hole.x1, Ceil0, Up, -1, c.ceiling);
        edge.Make("The floor's edge round the stairwell", c.b.ground);
        var roof = new GraceHomeMesh();
        roof.Box(-ExtT, -ExtT, Up + Ceil1, W + ExtT, D + ExtT, Up + Ceil1 + .25f, c.section, nz: false);
        var ro = roof.Make("The roof (shadow only)", c.b.first);
        if (ro.TryGetComponent(out MeshRenderer rr)) rr.shadowCastingMode = ShadowCastingMode.ShadowsOnly;
        c.report.AppendLine($"  floors and ceilings: {rooms} rooms, the stairwell open upstairs");
    }

    // ================================================================== walls

    // A gap's piece, decided before the walls are cut (a wall with a real frame in a doorway gets no reveal of its own there).
    static string GapModel(char kind, float width, int storey, bool exterior, bool fixedY, float at)
    {
        switch (kind)
        {
            case 'f': return "GHM_FrontDoor";
            case 'b': return "GHM_BackDoor";
            case 'r': return "GHM_BedroomDoors";
            case 'p': return "GHM_PocketDoors";
            case 'd': return width < 1.3f ? "GHM_Doorway_1.2" : "GHM_Doorway_1.4";
            case 'w':
                if (exterior && fixedY && at > D - .01f) return storey == 0 ? "GHM_BayWindow_G" : "GHM_BayWindow_U";
                return width < 1.1f ? "GHM_Sash_1.0" : "GHM_Sash_1.2";
            default: return null;
        }
    }

    static void Walls(Ctx c)
    {
        int entries = 0, wi = 0;
        foreach (var w in GraceHomePlan.Walls)
        {
            wi++;
            int st = w.storey;
            // An outside wall on the ground floor stands on inside up to the floor above (3.2 m), not just to the ceiling (3.0): over the
            // stairwell, where there's no ceiling, its inside face would otherwise stop short and the street would show through.
            float floor = FloorOf(st), top = w.exterior && st == 0 ? Up : CeilingOf(st), cut = floor + CutH, doorHead = floor + (st == 0 ? GraceHomePlan.DoorH0 : GraceHomePlan.DoorH1);
            float sill = floor + GraceHomePlan.Sill, head = floor + GraceHomePlan.WindowHead;
            float t0, t1;
            if (w.exterior) { bool low = w.at < .01f; t0 = low ? -ExtT : w.at; t1 = low ? 0f : w.at + ExtT; }
            else { t0 = w.at - WallT * .5f; t1 = w.at + WallT * .5f; }
            float a0 = w.from, a1 = w.to;
            if (w.exterior && w.fixedY) { if (a0 < .01f) a0 = -ExtT; if (a1 > W - .01f) a1 = W + ExtT; }
            // The exterior walls' outside face runs on up past the ceiling, through the floor between, to the next storey.
            float outerTop = w.exterior ? (st == 0 ? Up : Up + Ceil1 + .25f) : top;

            // Where the wall changes: its ends, its gaps' sides, the rooms' corners on either side.
            var cuts = new SortedSet<float> { a0, a1 };
            foreach (var g in w.gaps) { cuts.Add(g.from); cuts.Add(g.to); }
            foreach (var r in GraceHomePlan.Rooms)
            {
                if (r.storey != st) continue;
                foreach (float e in w.fixedY ? new[] { r.x0, r.x1 } : new[] { r.y0, r.y1 })
                    if (e > a0 + .01f && e < a1 - .01f) cuts.Add(e);
            }
            var list = cuts.Where(s => s >= a0 - 1e-4f && s <= a1 + 1e-4f).ToList();

            string RoomOn(float s, float t) => w.fixedY ? GraceHouse.RoomAt(st, Mathf.Clamp(s, 0f, W), t) : GraceHouse.RoomAt(st, t, Mathf.Clamp(s, 0f, D));
            bool outsideLow = w.exterior && w.at < .01f;    // the outside is on the low side (back, west)
            var spans = new List<(float s0, float s1, char kind, string roomA, string roomB)>();
            for (int i = 0; i + 1 < list.Count; i++)
            {
                float s0 = list[i], s1 = list[i + 1], mid = (s0 + s1) * .5f;
                if (s1 - s0 < .005f) continue;
                char kind = ' ';
                foreach (var g in w.gaps) if (mid > g.from && mid < g.to) kind = g.kind;
                string ra = w.exterior && outsideLow ? "" : RoomOn(mid, t0 - .06f);
                string rb = w.exterior && !outsideLow ? "" : RoomOn(mid, t1 + .06f);
                spans.Add((s0, s1, kind, ra, rb));
            }
            // One wall entry for each run with the same rooms on either side (a face is one room's), for the house view's fade.
            int k = 0;
            while (k < spans.Count)
            {
                int e = k;
                while (e + 1 < spans.Count && spans[e + 1].roomA == spans[k].roomA && spans[e + 1].roomB == spans[k].roomB) e++;
                BuildWallEntry(c, w, st, spans.GetRange(k, e - k + 1), t0, t1, floor, top, outerTop, cut, doorHead, sill, head, outsideLow, wi);
                entries++;
                k = e + 1;
            }
        }
        c.report.AppendLine($"  walls: {GraceHomePlan.Walls.Length} as planned, {entries} faces for the house view, cut at {CutH:0.0} m");
    }

    static void BuildWallEntry(Ctx c, (int storey, bool fixedY, float at, float from, float to, (float from, float to, char kind)[] gaps, bool exterior) w,
        int st, List<(float s0, float s1, char kind, string roomA, string roomB)> spans, float t0, float t1, float floor, float top, float outerTop,
        float cut, float doorHead, float sill, float head, bool outsideLow, int wallIndex)
    {
        string roomA = spans[0].roomA, roomB = spans[0].roomB;
        string name = $"Wall {(st == 0 ? "down" : "up")} {(w.fixedY ? "y" : "x")} {w.at:0.##} ({(roomA.Length > 0 ? roomA : "outside")} | {(roomB.Length > 0 ? roomB : "outside")}) {spans[0].s0:0.##}-{spans[spans.Count - 1].s1:0.##}";
        Transform parent = StoreyOf(c, st);
        var lower = new GraceHomeMesh();
        var upper = new GraceHomeMesh();
        var skirting = new GraceHomeMesh();
        var mouldings = new GraceHomeMesh();
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);

        Material FaceMat(string room, float z0)
        {
            if (room.Length == 0) return c.section;
            var (_, walls) = FinishesOf(room);
            // The bath is tiled to 1.2 m, cream above (a Victorian bathroom); every other room is one finish to the ceiling.
            if (room == "Bath" && z0 >= floor + 1.2f - .001f) return Finish(c, "cream");
            return Finish(c, walls);
        }

        void Face(int side, float s0, float s1, float z0, float z1, string room)
        {
            float t = side < 0 ? t0 : t1;
            // Split at the cut (house view) and, in the bath, at the tiles' top.
            var heights = new List<float> { z0, z1 };
            if (cut > z0 && cut < z1) heights.Add(cut);
            if (room == "Bath" && floor + 1.2f > z0 && floor + 1.2f < z1) heights.Add(floor + 1.2f);
            heights.Sort();
            for (int i = 0; i + 1 < heights.Count; i++)
            {
                float h0 = heights[i], h1 = heights[i + 1];
                (h1 <= cut + 1e-4f ? lower : upper).WallFace(w.fixedY, t, s0, s1, h0, h1, side, FaceMat(room, h0));
            }
        }

        foreach (var span in spans)
        {
            float s0 = span.s0, s1 = span.s1;
            // The heights the wall stands in this span: solid, over a door, under and over a window, or nothing.
            var ranges = new List<(float z0, float z1)>();
            switch (span.kind)
            {
                case ' ': ranges.Add((floor, top)); break;
                case 'w': ranges.Add((floor, sill)); ranges.Add((head, top)); break;
                case 'o': break;
                default: ranges.Add((doorHead, top)); break;
            }
            foreach (var (z0, z1) in ranges)
            {
                if (!(w.exterior && outsideLow)) Face(-1, s0, s1, z0, z1, roomA);
                if (!(w.exterior && !outsideLow)) Face(1, s0, s1, z0, z1, roomB);
                // The cut's top, seen from above when the wall's top is a ghost.
                if (z0 < cut && z1 > cut) lower.Box(Lo(w.fixedY, s0, t0), LoY(w.fixedY, s0, t0), cut - .002f, Hi(w.fixedY, s1, t1), HiY(w.fixedY, s1, t1), cut, c.section,
                                                    false, false, false, false, false, true);
            }
            if (w.exterior)
            {
                // The outside face: the section colour (the house view's cut walls read as walls, not as rooms), up through the floor between.
                int side = outsideLow ? -1 : 1;
                foreach (var (z0, z1) in ranges)
                {
                    float zTop = z1 >= top - .001f ? outerTop : z1;
                    Face(side, s0, s1, z0, zTop, "");
                }
            }
            // The skirting on each face where the wall meets the floor; the picture rail and cornice on each face where it stands that high.
            foreach (int side in new[] { -1, 1 })
            {
                string room = side < 0 ? roomA : roomB;
                if (room.Length == 0) continue;
                float t = side < 0 ? t0 : t1;
                if (span.kind == ' ' || span.kind == 'w') skirting.Run(w.fixedY, t, s0, s1, side, floor, GraceHomeMesh.Skirting, c.trim);
                if (span.kind == ' ' && room != "Kitchen" && room != "Bath")
                    mouldings.Run(w.fixedY, t, s0, s1, side, floor + (st == 0 ? 2.3f : 2.15f), GraceHomeMesh.PictureRail, c.trim);
                if (span.kind != 'o') mouldings.Run(w.fixedY, t, s0, s1, side, CeilingOf(st), GraceHomeMesh.Cornice, c.trim);
            }
            // Colliders: the wall where it stands, the glass across a window, a shut back door across its gap.
            foreach (var (z0, z1) in ranges) WallSolid(go.transform, w.fixedY, s0, s1, t0, t1, z0, z1);
            if (span.kind == 'w') WallSolid(go.transform, w.fixedY, s0, s1, t0, t1, sill, head);
            if (span.kind == 'b') WallSolid(go.transform, w.fixedY, s0, s1, t0, t1, floor, doorHead);
        }
        // The reveals (the wall's thickness at a doorway or window), where no art lines the gap.
        foreach (var g in w.gaps)
        {
            bool inEntry = spans.Any(sp => sp.s0 >= g.from - 1e-3f && sp.s1 <= g.to + 1e-3f);
            if (!inEntry || g.kind == 'o' || spans[0].s0 > g.from + 1e-3f) continue;   // each gap's reveal once, by the entry that starts with it
            string model = GapModel(g.kind, g.to - g.from, st, w.exterior, w.fixedY, w.at);
            if (model != null && GraceHomeKit.Model(model, c.mats, c.configured, c.unmapped) != null) continue;
            float z0 = g.kind == 'w' ? sill : floor, z1 = g.kind == 'w' ? head : doorHead;
            foreach (float s in new[] { g.from, g.to })
            {
                int dir = s == g.from ? 1 : -1;   // the jamb faces into the gap
                if (w.fixedY) lower.Box(s - .0005f, t0, z0, s + .0005f, t1, Mathf.Min(z1, cut), c.trim, dir < 0, dir > 0, false, false, false, false);
                else lower.Box(t0, s - .0005f, z0, t1, s + .0005f, Mathf.Min(z1, cut), c.trim, false, false, dir < 0, dir > 0, false, false);
                if (z1 > cut)
                {
                    if (w.fixedY) upper.Box(s - .0005f, t0, cut, s + .0005f, t1, z1, c.trim, dir < 0, dir > 0, false, false, false, false);
                    else upper.Box(t0, s - .0005f, cut, t1, s + .0005f, z1, c.trim, false, false, dir < 0, dir > 0, false, false);
                }
            }
            // The head's underside and (a window's) the sill's top.
            if (w.fixedY) upper.Flat(g.from, t0, g.to, t1, z1, false, c.trim); else upper.Flat(t0, g.from, t1, g.to, z1, false, c.trim);
            if (g.kind == 'w') { if (w.fixedY) lower.Flat(g.from, t0, g.to, t1, z0, true, c.trim); else lower.Flat(t0, g.from, t1, g.to, z0, true, c.trim); }
        }

        GameObject lo = lower.Make("Below the cut", go.transform);
        GameObject hi = upper.Make("Above the cut", go.transform);
        GameObject sk = skirting.Make("Skirting", go.transform, castShadows: false);
        GameObject mo = mouldings.Make("Picture rail and cornice", go.transform, castShadows: false);
        Vector3 outward = Vector3.zero;
        if (w.exterior) outward = w.fixedY ? LD(0f, outsideLow ? -1f : 1f) : LD(outsideLow ? -1f : 1f, 0f);
        var hanging = new List<Renderer>();
        if (mo.TryGetComponent(out Renderer mor)) hanging.Add(mor);
        var wall = new GraceHouse.Wall
        {
            name = name, storey = st, lower = lo.GetComponent<Renderer>(), upper = hi.transform, perimeter = w.exterior, outward = outward,
            hanging = hanging.ToArray(),
        };
        c.b.walls.Add(wall);
        foreach (int side in new[] { -1, 1 })
        {
            string room = side < 0 ? roomA : roomB;
            if (room.Length == 0) continue;
            c.faces.Add((st, w.fixedY, side < 0 ? t0 : t1, spans[0].s0, spans[spans.Count - 1].s1, side, wall));
        }
    }

    static float Lo(bool fixedY, float s, float t) => fixedY ? s : t;
    static float LoY(bool fixedY, float s, float t) => fixedY ? t : s;
    static float Hi(bool fixedY, float s, float t) => fixedY ? s : t;
    static float HiY(bool fixedY, float s, float t) => fixedY ? t : s;

    static void WallSolid(Transform parent, bool fixedY, float s0, float s1, float t0, float t1, float z0, float z1)
    {
        if (z1 - z0 < .01f || s1 - s0 < .01f) return;
        if (fixedY) Solid(parent, s0, t0, z0, s1, t1, z1); else Solid(parent, t0, s0, z0, t1, s1, z1);
    }

    /// <summary>A box collider in plan metres under parent (a child of its own, in the root's space).</summary>
    static BoxCollider Solid(Transform parent, float x0, float y0, float z0, float x1, float y1, float z1, string name = "Solid")
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        // parent's local space is the root's (every group sits at the root's origin, unturned)
        var box = go.AddComponent<BoxCollider>();
        Vector3 a = L(x0, y0, z0), b = L(x1, y1, z1);
        box.center = (a + b) * .5f;
        box.size = new Vector3(Mathf.Abs(a.x - b.x), Mathf.Abs(a.y - b.y), Mathf.Abs(a.z - b.z));
        return box;
    }

    // ================================================================== the openings: doors and windows

    static void Openings(Ctx c)
    {
        foreach (var w in GraceHomePlan.Walls)
            foreach (var g in w.gaps)
            {
                if (g.kind == 'o') continue;
                int st = w.storey;
                float floor = FloorOf(st), width = g.to - g.from, s = (g.from + g.to) * .5f;
                bool outsideLow = w.exterior && w.at < .01f;
                float mid = w.exterior ? (outsideLow ? -ExtT * .5f : w.at + ExtT * .5f) : w.at;
                float inner = w.exterior ? (outsideLow ? 0f : w.at) : w.at;
                bool window = g.kind == 'w';
                float t = window ? inner : mid;
                // Which way its front faces: a window into its room; a door into the room its leaves open into.
                Vector2 into = w.fixedY ? new Vector2(0f, outsideLow ? 1f : -1f) : new Vector2(outsideLow ? 1f : -1f, 0f);
                if (!w.exterior)
                {
                    // her bedroom doors open into her bedroom; frames face the room at the higher side
                    string hiRoom = w.fixedY ? GraceHouse.RoomAt(st, s, w.at + .3f) : GraceHouse.RoomAt(st, w.at + .3f, s);
                    string loRoom = w.fixedY ? GraceHouse.RoomAt(st, s, w.at - .3f) : GraceHouse.RoomAt(st, w.at - .3f, s);
                    bool toHigh = g.kind != 'r' || hiRoom == "Her bedroom" || loRoom != "Her bedroom";
                    into = w.fixedY ? new Vector2(0f, toHigh ? 1f : -1f) : new Vector2(toHigh ? 1f : -1f, 0f);
                }
                Vector3 at = w.fixedY ? L(s, t, floor) : L(t, s, floor);
                Quaternion facing = Facing(into.x, into.y);
                string modelName = GapModel(g.kind, width, st, w.exterior, w.fixedY, w.at);
                GameObject model = GraceHomeKit.Model(modelName, c.mats, c.configured, c.unmapped);
                Transform parent = StoreyOf(c, st);
                GameObject piece;
                string what = $"{modelName} ({(st == 0 ? "down" : "up")}, {(w.fixedY ? "y" : "x")} {w.at:0.##}, {g.from:0.##}-{g.to:0.##})";
                if (model != null)
                {
                    piece = GraceHomeKit.Instantiate(model, parent);
                    piece.transform.localPosition = at;
                    piece.transform.localRotation = facing * model.transform.localRotation;
                    c.b.placed.Add(modelName);
                }
                else
                {
                    piece = StandInOpening(c, parent, g.kind, width, st, at, facing, window);
                    c.b.standIns.Add(modelName);
                }
                piece.name = what;
                if (g.kind == 'f' || g.kind == 'r')
                {
                    string doorName = g.kind == 'f' ? GraceHomeDoor.Front : w.fixedY ? GraceHomeDoor.BedroomFromPhotoRoom : GraceHomeDoor.BedroomFromLanding;
                    var d = MakeDoor(piece, doorName, g.kind == 'f' ? 95f : 100f, c.b.root.TransformDirection(LD(into.x, into.y)));
                    d.planMiddle = new Vector3(w.fixedY ? s : w.at, w.fixedY ? w.at : s, floor);
                    d.width = width;
                    d.startOpen = g.kind == 'f' ? 0f : 1f;   // her bedroom doors open until she shuts them at bedtime (GraceAtHome)
                    c.b.doors.Add(d);
                }
                // What hangs over a window (nets, curtains) fades with its wall's top; so does a window's upper frame.
                if (window) Hang(c, st, w.fixedY, inner, s, into, piece.GetComponentsInChildren<Renderer>(true));
            }
    }

    // A door's leaves (children named Leaf, Leaf_L, Leaf_R, or a stand-in's), each turned the way that takes it into the room in
    // front, solid while still (a box round each leaf's own mesh).
    static GraceHomeDoor MakeDoor(GameObject piece, string doorName, float angle, Vector3 front)
    {
        // The leaves: children named Leaf..., not counting a leaf's own parts (a knob named Leaf_L_Knob turns with its leaf).
        var named = piece.GetComponentsInChildren<Transform>(true).Where(t => t != piece.transform && t.name.StartsWith("Leaf", StringComparison.Ordinal)).ToList();
        var leaves = named.Where(t => !named.Any(o => o != t && t.IsChildOf(o))).ToList();
        var d = piece.AddComponent<GraceHomeDoor>();
        d.doorName = doorName;
        d.leaves = leaves.ToArray();
        var turns = new float[leaves.Count];
        for (int i = 0; i < leaves.Count; i++)
        {
            Transform leaf = leaves[i];
            Quaternion rest = leaf.localRotation;
            Vector3 up = leaf.parent.InverseTransformDirection(Vector3.up);
            float best = angle, bestGo = float.MinValue;
            foreach (float sign in new[] { 1f, -1f })
            {
                leaf.localRotation = Quaternion.AngleAxis(sign * angle, up) * rest;
                float go = Vector3.Dot(Centre(leaf) - piece.transform.position, front);
                if (go > bestGo) { bestGo = go; best = sign * angle; }
            }
            leaf.localRotation = rest;
            turns[i] = best;
            if (leaf.GetComponentInChildren<Collider>() == null)
            {
                Bounds b = LocalBounds(leaf);
                if (b.size.sqrMagnitude > 1e-6f)
                {
                    var box = leaf.gameObject.AddComponent<BoxCollider>();
                    box.center = b.center;
                    box.size = b.size;
                }
            }
        }
        d.openTurn = turns;
        return d;
    }

    static Vector3 Centre(Transform t)
    {
        var rs = t.GetComponentsInChildren<Renderer>(true);
        if (rs.Length == 0) return t.position;
        Bounds b = rs[0].bounds;
        foreach (Renderer r in rs) b.Encapsulate(r.bounds);
        return b.center;
    }

    // A leaf's bounds in its own space (its meshes', through their transforms).
    static Bounds LocalBounds(Transform leaf)
    {
        bool any = false;
        var result = new Bounds();
        foreach (MeshFilter f in leaf.GetComponentsInChildren<MeshFilter>(true))
        {
            if (f.sharedMesh == null) continue;
            Bounds mb = f.sharedMesh.bounds;
            Matrix4x4 m = leaf.worldToLocalMatrix * f.transform.localToWorldMatrix;
            for (int i = 0; i < 8; i++)
            {
                Vector3 p = m.MultiplyPoint3x4(mb.center + Vector3.Scale(mb.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1)));
                if (!any) { result = new Bounds(p, Vector3.zero); any = true; } else result.Encapsulate(p);
            }
        }
        return result;
    }

    // A stand-in for a door or window that hasn't landed: a frame of the plan's size; leaves on hinges for her doors.
    static GameObject StandInOpening(Ctx c, Transform parent, char kind, float width, int st, Vector3 at, Quaternion facing, bool window)
    {
        var go = new GameObject("stand-in");
        go.transform.SetParent(parent, false);
        go.transform.localPosition = at;
        go.transform.localRotation = facing;
        float h = window ? GraceHomePlan.WindowHead : st == 0 ? GraceHomePlan.DoorH0 : GraceHomePlan.DoorH1;
        float z0 = window ? GraceHomePlan.Sill : 0f;
        // Architraves both sides (or a window's frame), in the piece's own space: x across, y up, z out to the front.
        var m = new GraceHomeMesh();
        float half = width * .5f, a = .07f, depth = window ? .1f : WallT * .5f + .02f;
        foreach (float side in window ? new[] { 1f } : new[] { 1f, -1f })
        {
            float z = side * depth;
            BoxLocal(m, -half - a, z0, z - .01f, -half, h, z + .01f, c.trim);
            BoxLocal(m, half, z0, z - .01f, half + a, h, z + .01f, c.trim);
            BoxLocal(m, -half - a, h, z - .01f, half + a, h + a, z + .01f, c.trim);
        }
        if (window)
        {
            BoxLocal(m, -half - .05f, z0 - .03f, -.02f, half + .05f, z0, .12f, c.trim);   // the sill board
            var g = new GraceHomeMesh();
            BoxLocal(g, -half, z0, -.01f, half, h, .01f, c.glass);
            g.Make("Glass", go.transform, castShadows: false);
        }
        m.Make("Frame", go.transform);
        if (kind == 'f' || kind == 'r' || kind == 'b')
        {
            int n = kind == 'b' ? 1 : 2;
            float lw = width / n;
            for (int i = 0; i < n; i++)
            {
                var hinge = new GameObject(n == 1 ? "Leaf" : i == 0 ? "Leaf_L" : "Leaf_R").transform;
                hinge.SetParent(go.transform, false);
                float hx = i == 0 ? -half : half;
                hinge.localPosition = new Vector3(hx, 0f, 0f);
                var lm = new GraceHomeMesh();
                float x0 = i == 0 ? 0f : -lw, x1 = i == 0 ? lw : 0f;
                BoxLocal(lm, x0 + .003f, .01f, -.02f, x1 - .003f, h - .01f, .02f, c.standIn);
                lm.Make("Panel (stand-in)", hinge);
            }
        }
        return go;
    }

    // A box in a piece's own space (x across, y up, z to the front): GraceHomeMesh works in plan metres, so the piece's local axes
    // are passed through its L(): plan x = -local x, plan y = local z, plan z = local y.
    static void BoxLocal(GraceHomeMesh m, float x0, float y0, float z0, float x1, float y1, float z1, Material mat) =>
        m.Box(-x1, z0, y0, -x0, z1, y1, mat);

    // ================================================================== the stairs

    static void Stairs(Ctx c)
    {
        var first = GraceHomePlan.FirstFlight;
        var second = GraceHomePlan.SecondFlight;
        var landing = GraceHomePlan.HalfLanding;
        float sw = GraceHomePlan.Stair;
        bool any = false;
        foreach (string name in new[] { "GHM_Stairs", "GHM_StairRail" })
        {
            GameObject model = GraceHomeKit.Model(name, c.mats, c.configured, c.unmapped);
            if (model == null) { c.b.standIns.Add(name); continue; }
            // Plan-frame pieces: modelled where they stand in the plan, so they go in at the root unmoved (their import's own turn kept).
            GameObject piece = GraceHomeKit.Instantiate(model, name == "GHM_Stairs" ? c.b.ground : c.b.first);
            piece.transform.localPosition = model.transform.localPosition;
            piece.transform.localRotation = model.transform.localRotation;
            c.b.placed.Add(name);
            any = true;
        }
        if (!any || GraceHomeKit.Model("GHM_Stairs", c.mats, c.configured, c.unmapped) == null)
        {
            // Stand-in treads, the half landing, and the rail round the stairwell (the block-out's, in the house's trim).
            var m = new GraceHomeMesh();
            Material wood = Finish(c, "boards");
            foreach (var t in first) m.Box(0f, t.y0, 0f, sw, t.y1, t.top, wood);
            m.Box(0f, landing.y0, 0f, sw, landing.y1, landing.top, wood);
            foreach (var t in second) m.Box(0f, t.y0, landing.top, sw, t.y1, t.top, wood);
            m.Box(0f, second[second.Length - 1].y0, 0f, sw, landing.y1, landing.top, c.trim);   // the closed side under the upper flight
            m.Make("Stairs (stand-in)", c.b.ground);
        }
        if (GraceHomeKit.Model("GHM_StairRail", c.mats, c.configured, c.unmapped) == null)
        {
            var v = GraceHomePlan.Void;
            var r = new GraceHomeMesh();
            r.Box(v.x1, v.y0 + .25f, Up, v.x1 + .06f, v.y1 + .06f, Up + .95f, c.trim);
            r.Box(v.x0, v.y1, Up, v.x1, v.y1 + .06f, Up + .95f, c.trim);
            r.Make("Rail round the stairwell (stand-in)", c.b.first);
        }
        // Colliders (always ours): the flights as ramps through the middle of their steps, the half landing, what's under them, the
        // closed side along the hall passage and the rail round the stairwell upstairs.
        var solids = Child(c.b.ground, "The stairs' solids");
        float r0 = first[0].top * .5f, slope0 = first[0].top / (first[0].y1 - first[0].y0);
        float y0a = first[0].y1 + r0 / slope0, y0b = first[0].y1 - (landing.top - r0) / slope0;
        Ramp(solids, "First flight", sw, y0a, 0f, y0b, landing.top);
        float rise1 = second[0].top - landing.top, run1 = second[0].y1 - second[0].y0, slope1 = rise1 / run1;
        float y1a = landing.y0 + (rise1 * .5f) / slope1, y1b = landing.y0 - (Up - landing.top - rise1 * .5f) / slope1;
        Ramp(solids, "Second flight", sw, y1a, landing.top, y1b, Up);
        Solid(solids, 0f, landing.y0, 0f, sw, landing.y1, landing.top, "Half landing");
        Solid(solids, 0f, second[second.Length - 1].y0, 0f, sw, landing.y0, landing.top - .05f, "Under the upper flight");
        Solid(solids, sw, second[second.Length - 1].y0, 0f, sw + .06f, first[0].y1, Up + .95f, "The stairs' side (the hall passage)");
        var hole = GraceHomePlan.Void;
        Solid(solids, hole.x0, hole.y1, Up, hole.x1 + .06f, hole.y1 + .06f, Up + .95f, "The rail across the stairwell's end");
        c.report.AppendLine($"  stairs: 8 + 9 risers, ramps at {Mathf.Atan(slope0) * Mathf.Rad2Deg:0.0} and {Mathf.Atan(slope1) * Mathf.Rad2Deg:0.0} degrees");
    }

    // A ramp collider from (y0, z0) to (y1, z1) across x 0..width (its top on the line).
    static void Ramp(Transform parent, string name, float width, float y0, float z0, float y1, float z1)
    {
        var go = new GameObject(name + " (ramp)");
        go.transform.SetParent(parent, false);
        Vector3 a = L(width * .5f, y0, z0), b = L(width * .5f, y1, z1);
        Vector3 along = b - a;
        Vector3 up = Vector3.Cross(along, Vector3.Cross(Vector3.up, along)).normalized;
        if (up.y < 0f) up = -up;
        go.transform.localPosition = (a + b) * .5f - up * .05f;
        go.transform.localRotation = Quaternion.LookRotation(along.normalized, up);
        var box = go.AddComponent<BoxCollider>();
        box.size = new Vector3(width, .1f, along.magnitude);
    }

    // ================================================================== furniture

    // Each piece of the plan: the model(s) it is (the new GHM_ first, then the old house's GH_), how many side by side along its
    // footprint, and the way its front faces (plan degrees: 0 east, 90 toward the street; the plan's furniture is listed in order).
    static readonly Dictionary<string, (string[] models, int count, float facing)> Pieces = new()
    {
        ["TV cabinet"] = (new[] { "GH_TVCabinet" }, 1, 180f),
        ["TV"] = (new[] { "GH_TV" }, 1, 180f),
        ["her armchair"] = (new[] { "GH_Armchair" }, 1, -50f),
        ["the sofa"] = (new[] { "GHM_Sofa", "GH_Sofa" }, 1, 0f),
        ["coffee table"] = (new[] { "GHM_CoffeeTable", "GH_CoffeeTable" }, 1, 0f),
        ["bookcase"] = (new[] { "GHM_Bookcase" }, 1, 90f),
        ["dining table"] = (new[] { "GHM_DiningTable" }, 1, 90f),
        ["chair"] = (new[] { "GHM_DiningChair" }, 1, float.NaN),            // toward the table
        ["sideboard"] = (new[] { "GH_Sideboard" }, 2, 180f),
        ["fridge"] = (new[] { "GH_Fridge" }, 1, 90f),
        ["the island"] = (new[] { "GHM_Island", "GH_KitchenIsland" }, 1, 270f),
        ["stool"] = (new[] { "GHM_Stool" }, 1, 270f),
        ["coat stand"] = (new[] { "GH_CoatStand" }, 1, 0f),
        ["bed"] = (new[] { "GHM_Bed", "GH_Bed" }, 1, 90f),
        ["bedside table"] = (new[] { "GH_BedsideTable" }, 1, 90f),
        ["her bedside table"] = (new[] { "GH_BedsideTable" }, 1, 90f),
        ["blanket chest"] = (new[] { "GHM_BlanketChest" }, 1, 90f),
        ["wardrobe"] = (new[] { "GH_Wardrobe" }, 2, 0f),
        ["dressing table"] = (new[] { "GH_DressingTable" }, 1, 180f),
        ["bedroom armchair"] = (new[] { "GH_Armchair" }, 1, 225f),
        ["bureau"] = (new[] { "GHM_Bureau" }, 1, 180f),
        ["reading chair"] = (new[] { "GH_Armchair" }, 1, -30f),
        ["bath"] = (new[] { "GHM_Bath" }, 1, 90f),
        ["basin"] = (new[] { "GHM_Basin" }, 1, 90f),
        ["WC"] = (new[] { "GHM_WC" }, 1, 270f),
        ["boxes"] = (new[] { "GHM_Boxes_A", "GHM_Boxes_B", "GHM_Boxes_C" }, 1, float.NaN),  // by order, each its own
    };

    static void Furniture(Ctx c)
    {
        int boxes = 0;
        Transform solids0 = Child(c.b.ground, "The furniture's solids"), solids1 = Child(c.b.first, "The furniture's solids");
        // The kitchen along the back wall: a plan-frame piece (the counter, sink, cooker, the wall cupboards with the cups' door).
        GameObject run = GraceHomeKit.Model("GHM_KitchenRun", c.mats, c.configured, c.unmapped);
        if (run != null)
        {
            GameObject k = GraceHomeKit.Instantiate(run, c.b.ground);
            k.transform.localPosition = run.transform.localPosition;
            k.transform.localRotation = run.transform.localRotation;
            c.b.placed.Add("GHM_KitchenRun");
        }
        else
        {
            var m = new GraceHomeMesh();
            foreach (var f in GraceHomePlan.Furniture) if (f.name == "counter") m.Box(f.x0, f.y0, 0f, f.x1, f.y1, f.height, c.standIn);
            foreach (var cb in GraceHomePlan.Cupboards) m.Box(cb.x0, cb.y0, GraceHomePlan.CupboardFrom, cb.x1, cb.y1, GraceHomePlan.CupboardTo, cb.cups ? Finish(c, "oxblood paper") : c.standIn);
            m.Make("Kitchen run (stand-in)", c.b.ground);
            c.b.standIns.Add("GHM_KitchenRun");
        }
        foreach (var f in GraceHomePlan.Furniture)
        {
            if (f.name == "counter" || f.name == "headboard") continue;
            float floor = FloorOf(f.storey);
            Transform solids = f.storey == 0 ? solids0 : solids1;
            Solid(solids, f.x0, f.y0, floor, f.x1, f.y1, floor + f.height, f.name);
            if (!Pieces.TryGetValue(f.name, out var spec)) { c.b.notes.Add($"no art listed for the plan's '{f.name}'"); spec = (new string[0], 1, 90f); }
            string modelName = spec.models.Length == 0 ? null : f.name == "boxes" ? spec.models[Mathf.Min(boxes++, spec.models.Length - 1)] : null;
            GameObject model = null;
            if (modelName != null) model = GraceHomeKit.Model(modelName, c.mats, c.configured, c.unmapped);
            else foreach (string n in spec.models) { model = GraceHomeKit.Model(n, c.mats, c.configured, c.unmapped); if (model != null) { modelName = n; break; } }
            if (modelName == null && spec.models.Length > 0) modelName = spec.models[0];
            float cx = (f.x0 + f.x1) * .5f, cy = (f.y0 + f.y1) * .5f, facing = spec.facing;
            if (float.IsNaN(facing))
            {
                if (f.name == "chair")
                {
                    var table = GraceHomePlan.Furniture.First(t => t.name == "dining table");
                    facing = cy < (table.y0 + table.y1) * .5f ? 90f : 270f;
                }
                else facing = f.name == "boxes" && cx > 6.9f && cy > 2f ? 180f : 90f;
            }
            float z = floor + (f.name == "TV" ? .5f : 0f);   // the TV stands on its cabinet
            Quaternion turn = FacingDegrees(facing);
            var parts = new List<Renderer>();
            string label = $"{f.name} ({modelName ?? "no model"})";
            var holder = new GameObject(f.name);
            holder.transform.SetParent(StoreyOf(c, f.storey), false);
            if (model != null)
            {
                // Two side by side along the footprint's long side (her sideboards end to end, her two wardrobes).
                bool alongX = f.x1 - f.x0 >= f.y1 - f.y0;
                for (int i = 0; i < spec.count; i++)
                {
                    float frac = (i + .5f) / spec.count;
                    float px = alongX ? Mathf.Lerp(f.x0, f.x1, frac) : cx, py = alongX ? cy : Mathf.Lerp(f.y0, f.y1, frac);
                    GameObject g = GraceHomeKit.Instantiate(model, holder.transform);
                    g.transform.localPosition = L(px, py, z);
                    g.transform.localRotation = turn * model.transform.localRotation;
                    parts.AddRange(g.GetComponentsInChildren<Renderer>(true));
                }
                c.b.placed.Add(modelName);
                // A piece far from its plan size is said (the plan or the art may want changing).
                Bounds b = new Bounds(parts.Count > 0 ? parts[0].bounds.center : Vector3.zero, Vector3.zero);
                foreach (Renderer r in parts) b.Encapsulate(r.bounds);
                float planH = f.height - (f.name == "TV" ? .5f : 0f);
                if (planH > .2f && Mathf.Abs(b.size.y - planH) > Mathf.Max(.15f, planH * .2f))
                    c.b.notes.Add($"{label}: {b.size.y:0.00} m tall, the plan says {planH:0.00}");
            }
            else
            {
                var m = new GraceHomeMesh();
                m.Box(f.x0 + .01f, f.y0 + .01f, z, f.x1 - .01f, f.y1 - .01f, floor + f.height, c.standIn);
                GameObject s = m.Make($"{f.name} (stand-in: {modelName ?? "no model"})", holder.transform);
                parts.AddRange(s.GetComponentsInChildren<Renderer>(true));
                c.b.standIns.Add(modelName ?? f.name);
            }
            holder.name = label;
            c.b.pieces.Add(new GraceHouse.Piece { name = f.name, storey = f.storey, parts = parts.ToArray() });
        }
        // Her photos on the photo room's east wall (Night 4's wall): fade with that wall's top.
        // GH_Frame_L: her old house's wall frame (a 0.28 x 0.36 m photo, 0.36 x 0.44 framed), its origin the bottom middle of its back.
        GameObject frame = GraceHomeKit.Model("GH_Frame_L", c.mats, c.configured, c.unmapped);
        var photos = new List<Renderer>();
        var holderP = new GameObject("Her photos").transform;
        holderP.SetParent(c.b.first, false);
        foreach (var p in GraceHomePlan.Photos)
        {
            float py = (p.y0 + p.y1) * .5f;
            if (frame != null)
            {
                // A hung piece's origin is the bottom middle of its back (Tools/Blender/README): on the wall, at the photo's foot.
                GameObject g = GraceHomeKit.Instantiate(frame, holderP);
                g.transform.localPosition = L(W, py, Up + (GraceHomePlan.PhotoFrom + GraceHomePlan.PhotoTo) * .5f - .22f);
                g.transform.localRotation = FacingDegrees(180f) * frame.transform.localRotation;
                photos.AddRange(g.GetComponentsInChildren<Renderer>(true));
            }
            else
            {
                var m = new GraceHomeMesh();
                m.Box(p.x0, p.y0, Up + GraceHomePlan.PhotoFrom, p.x1, p.y1, Up + GraceHomePlan.PhotoTo, c.section);
                photos.AddRange(m.Make("Photo (stand-in)", holderP).GetComponentsInChildren<Renderer>(true));
            }
        }
        if (frame == null) c.b.standIns.Add("GH_Frame_L");
        Hang(c, 1, false, W, 6.6f, new Vector2(-1f, 0f), photos.ToArray());
        c.report.AppendLine($"  furniture: {GraceHomePlan.Furniture.Length} as planned, each solid to its footprint and height");
    }

    // Things on a wall's face above the cut fade with that face's top (GraceHouse.Wall.hanging).
    static void Hang(Ctx c, int storey, bool fixedY, float t, float s, Vector2 into, Renderer[] renderers)
    {
        if (renderers.Length == 0) return;
        foreach (var f in c.faces)
        {
            if (f.storey != storey || f.fixedY != fixedY || Mathf.Abs(f.t - t) > .2f || s < f.s0 - .01f || s > f.s1 + .01f) continue;
            float faceInto = f.side;
            float want = fixedY ? into.y : into.x;
            if (Mathf.Sign(want) != Mathf.Sign(faceInto)) continue;
            f.wall.hanging = f.wall.hanging.Concat(renderers).ToArray();
            return;
        }
    }

    // ================================================================== lamps

    static void Lamps(Ctx c)
    {
        // The old house's lamps set the light's colour and strength (what he has seen and approved), by kind.
        GraceAtHome old = c.scene.resident;
        Light Like(string kind) => old == null ? null : kind switch
        {
            "standard" => old.standardLamp,
            "bedside" or "desk" => old.bedsideLamp,
            "landing" or "pendant" => old.landingLight != null ? old.landingLight : old.kitchenLight,
            "tv" => old.tvLight,
            _ => old.kitchenLight,
        };
        var holder = new Dictionary<int, Transform>();
        foreach (var l in GraceHomePlan.Lamps)
        {
            if (!holder.ContainsKey(l.storey)) holder[l.storey] = Child(StoreyOf(c, l.storey), "Her lamps");
            float floor = FloorOf(l.storey);
            var go = new GameObject("Lamp: " + l.name);
            go.transform.SetParent(holder[l.storey], false);
            go.transform.localPosition = L(l.x, l.y, floor);
            bool ceilingFitting = l.kind == "pendant" || l.kind == "ceiling" || l.kind == "landing";
            string modelName = LampModel(c, l.name, l.kind);
            GameObject model = l.kind == "tv" ? null : GraceHomeKit.Model(modelName, c.mats, c.configured, c.unmapped);
            var glow = new List<Renderer>();
            Vector3 lightAt = new Vector3(0f, l.height, 0f);
            if (model != null)
            {
                GameObject g = GraceHomeKit.Instantiate(model, go.transform);
                float z = ceilingFitting ? CeilingOf(l.storey) - floor : l.kind == "bedside" ? .6f : l.kind == "desk" ? 1.0f : l.kind == "strip" ? GraceHomePlan.CupboardFrom : 0f;
                g.transform.localPosition = new Vector3(0f, z, 0f);
                g.transform.localRotation = model.transform.localRotation;
                foreach (Transform t in g.GetComponentsInChildren<Transform>(true))
                    if (t.name.StartsWith("Glow", StringComparison.Ordinal) && t.TryGetComponent(out Renderer r)) glow.Add(r);
                if (c.manifest.pieces.TryGetValue(modelName, out var entry))
                {
                    Vector3 la = GraceHomeKit.Vec3(entry, "light_at", new Vector3(float.NaN, 0f, 0f));
                    if (!float.IsNaN(la.x)) lightAt = new Vector3(-la.x, z + la.z, -la.y);   // Blender (x, y, z) → Unity (-x, z, -y)
                }
                c.b.placed.Add(modelName);
            }
            else if (l.kind != "tv" && l.kind != "standard" && l.kind != "bedside")
            {
                // A stand-in bulb where the light is (the standard and bedside lamps are the old house's GH_ models, placed below).
                var bulb = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                Object.DestroyImmediate(bulb.GetComponent<Collider>());
                bulb.name = "Glow (stand-in bulb)";
                bulb.transform.SetParent(go.transform, false);
                bulb.transform.localPosition = lightAt;
                bulb.transform.localScale = Vector3.one * (l.kind == "strip" ? .06f : .16f);
                var r = bulb.GetComponent<Renderer>();
                r.sharedMaterial = c.glow;
                glow.Add(r);
                c.b.standIns.Add(modelName);
            }
            if (model == null && (l.kind == "standard" || l.kind == "bedside"))
            {
                GameObject gh = GraceHomeKit.Model(l.kind == "standard" ? "GH_StandardLamp" : "GH_BedsideLamp", c.mats, c.configured, c.unmapped);
                if (gh != null)
                {
                    GameObject g = GraceHomeKit.Instantiate(gh, go.transform);
                    g.transform.localPosition = new Vector3(0f, l.kind == "bedside" ? .6f : 0f, 0f);
                    g.transform.localRotation = gh.transform.localRotation;
                    c.b.placed.Add(gh.name);
                }
                else c.b.standIns.Add(l.kind == "standard" ? "GH_StandardLamp" : "GH_BedsideLamp");
            }
            var lightGo = new GameObject("Light");
            lightGo.transform.SetParent(go.transform, false);
            lightGo.transform.localPosition = lightAt;
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Point;
            Light like = Like(l.kind);
            light.color = like != null ? like.color : l.kind == "tv" ? new Color(.62f, .74f, 1f) : new Color(1f, .76f, .5f);
            light.intensity = like != null ? like.intensity : l.kind == "tv" ? .8f : 1.4f;
            light.range = l.kind switch { "standard" => 5.5f, "bedside" => 3.6f, "desk" => 3.6f, "strip" => 2.6f, "tv" => 4.5f, _ => 6.5f };
            light.shadows = l.kind == "standard" || l.kind == "landing" ? LightShadows.Soft : LightShadows.None;
            light.renderMode = LightRenderMode.Auto;
            light.enabled = false;
            var lamp = go.AddComponent<GraceHomeLamp>();
            lamp.lampName = l.name;
            lamp.storey = l.storey;
            lamp.room = l.room;
            lamp.source = light;
            lamp.glow = glow.ToArray();
            c.b.lamps.Add(lamp);
        }
        c.report.AppendLine($"  lamps: {c.b.lamps.Count} (shadows from her standard lamp and the landing light){(old != null ? ", their light as her old house's" : "")}");
    }

    // A lamp's model: the arch manifest's piece whose "lamp" is this lamp; else GHM_Lamp_<Name> from the plan's words.
    static string LampModel(Ctx c, string lampName, string kind)
    {
        foreach (var p in c.manifest.pieces)
            if (GraceHomeKit.Str(p.Value, "lamp", null) == lampName) return p.Key;
        if (kind == "standard") return "GH_StandardLamp";
        if (kind == "bedside") return "GH_BedsideLamp";
        string words = lampName;
        foreach (string lead in new[] { "the ", "her " }) if (words.StartsWith(lead, StringComparison.Ordinal)) words = words.Substring(lead.Length);
        return "GHM_Lamp_" + Safe(words);
    }

    // ================================================================== outside her windows

    // The street as it is, copied round the house: every mesh within reach of her street front (in the street frame) that stands
    // clear of her house's own footprint and walls (her street front's own walls are where the house is), placed the same way
    // round the house: what she sees from her bay, and what Ace sees out of her front door as it opens.
    static void Backdrop(Ctx c, Scene scene)
    {
        Quaternion turn = c.b.root.rotation;
        Vector3 streetOrigin = scene.door.DoorwayPoint - turn * new Vector3(-GraceHouse.FrontDoorX, 0f, D + ExtT * .5f);
        Vector3 shift = c.b.root.position - streetOrigin;
        Quaternion toPlan = Quaternion.Inverse(turn);
        Vector3 Plan(Vector3 world) { Vector3 s = toPlan * (world - streetOrigin); return new Vector3(-s.x, s.z, s.y); }
        var lod0 = new HashSet<Renderer>();
        var inLods = new HashSet<Renderer>();
        foreach (LODGroup g in Object.FindObjectsByType<LODGroup>(FindObjectsInactive.Exclude))
        {
            LOD[] lods = g.GetLODs();
            for (int i = 0; i < lods.Length; i++)
                foreach (Renderer r in lods[i].renderers) { if (r == null) continue; inLods.Add(r); if (i == 0) lod0.Add(r); }
        }
        int copies = 0;
        foreach (MeshRenderer r in Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Exclude))
        {
            if (copies >= 4000) break;
            if (r == null || !r.enabled || r.transform.IsChildOf(c.b.root)) continue;
            if (inLods.Contains(r) && !lod0.Contains(r)) continue;
            if (r.GetComponentInParent<PlayerMovement>() != null || r.GetComponentInParent<Animator>() != null || r.GetComponentInParent<Canvas>() != null) continue;
            if (scene.old != null && r.transform.IsChildOf(scene.old.transform)) continue;
            if (scene.building != null && r.transform.IsChildOf(scene.building)) continue;   // her own street front: the house is where it is
            var filter = r.GetComponent<MeshFilter>();
            if (filter == null || filter.sharedMesh == null) continue;
            Bounds wb = r.bounds;
            Vector3 p0 = Plan(wb.min), p1 = Plan(wb.max);
            float x0 = Mathf.Min(p0.x, p1.x), x1 = Mathf.Max(p0.x, p1.x), y0 = Mathf.Min(p0.y, p1.y), y1 = Mathf.Max(p0.y, p1.y), z0 = Mathf.Min(p0.z, p1.z);
            if (x1 < -25f || x0 > W + 25f || y1 < -25f || y0 > D + 45f || z0 > 30f) continue;          // out of her windows' reach
            bool touchesHouse = x1 > -ExtT - .1f && x0 < W + ExtT + .1f && y1 > -ExtT - .1f && y0 < D + ExtT + .05f && z0 < Up + Ceil1;
            if (touchesHouse) continue;
            if (wb.size.x > 120f || wb.size.z > 120f) continue;                                            // the city's own ground: a plane of ours below
            var go = new GameObject(r.name);
            go.transform.SetParent(c.b.outside, true);
            go.transform.SetPositionAndRotation(r.transform.position + shift, r.transform.rotation);
            go.transform.localScale = Vector3.Scale(r.transform.lossyScale, Inverse(c.b.outside.lossyScale));
            go.AddComponent<MeshFilter>().sharedMesh = filter.sharedMesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterials = r.sharedMaterials;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;
            copies++;
        }
        // The ground round the house (the city's own is one big plane), just under her floors.
        var ground = new GraceHomeMesh();
        ground.Flat(-30f, -30f, W + 30f, D + 50f, -.03f, true, c.section);
        ground.Make("The ground round her house", c.b.outside, castShadows: false);
        // The street's nearest lamps (their light through her bay), no shadows.
        var lights = new List<Light>();
        foreach (Light l in Object.FindObjectsByType<Light>(FindObjectsInactive.Exclude))
        {
            if (l == null || l.type == LightType.Directional || l.transform.IsChildOf(c.b.root)) continue;
            if (scene.old != null && l.transform.IsChildOf(scene.old.transform)) continue;
            Vector3 p = Plan(l.transform.position);
            if (p.y > D + .6f && p.y < D + 18f && p.x > -10f && p.x < W + 10f && p.z < 10f) lights.Add(l);
        }
        foreach (Light l in lights.OrderBy(l => (Plan(l.transform.position) - new Vector3(W * .5f, D, 0f)).sqrMagnitude).Take(4))
        {
            var go = new GameObject("Street light: " + l.name);
            go.transform.SetParent(c.b.outside, true);
            go.transform.SetPositionAndRotation(l.transform.position + shift, l.transform.rotation);
            var nl = go.AddComponent<Light>();
            nl.type = l.type;
            nl.color = l.color;
            nl.intensity = l.intensity;
            nl.range = l.range;
            nl.spotAngle = l.spotAngle;
            nl.shadows = LightShadows.None;
            c.b.streetLights++;
        }
        c.b.copies = copies;
        c.report.AppendLine($"  outside her windows: {copies} meshes of the street copied round the house, {c.b.streetLights} street lights");
    }

    static Vector3 Inverse(Vector3 s) => new Vector3(1f / Mathf.Max(1e-4f, s.x), 1f / Mathf.Max(1e-4f, s.y), 1f / Mathf.Max(1e-4f, s.z));

    // Behind her street door, a short dark hall (in the street frame, under her street front): her door opens onto it, and the
    // blink takes Ace on into the house before he's two steps in. Its floor and walls are solid (her old rooms are switched off).
    static void StreetHall(Ctx c, Scene scene)
    {
        Transform old = scene.building.Find(StreetHallName);
        if (old != null) Object.DestroyImmediate(old.gameObject);
        var go = new GameObject(StreetHallName);
        go.transform.SetParent(scene.building, true);
        Quaternion turn = c.b.root.rotation;
        Vector3 origin = scene.door.DoorwayPoint - turn * new Vector3(-GraceHouse.FrontDoorX, 0f, D + ExtT * .5f);
        go.transform.SetPositionAndRotation(origin, turn);
        var gap = GraceHouse.FrontDoorGap;
        float y0 = D - 1.4f, y1 = D + ExtT * .5f, x0 = gap.from, x1 = gap.to, top = 2.6f;
        var m = new GraceHomeMesh();
        m.Flat(x0, y0, x1, y1, 0f, true, Finish(c, "boards"));
        m.WallFace(false, x0, y0, y1, 0f, top, 1, Finish(c, "cream"));
        m.WallFace(false, x1, y0, y1, 0f, top, -1, Finish(c, "cream"));
        m.WallFace(true, y0, x0, x1, 0f, top, 1, c.section);
        m.Flat(x0, y0, x1, y1, top, false, c.ceiling);
        m.Make("Hall (dark)", go.transform, castShadows: true);
        Solid(go.transform, x0 - .2f, y0 - .2f, -.2f, x1 + .2f, y1, 0f, "Floor");
        Solid(go.transform, x0 - .2f, y0, 0f, x0, y1, top, "Wall");
        Solid(go.transform, x1, y0, 0f, x1 + .2f, y1, top, "Wall");
        Solid(go.transform, x0, y0 - .2f, 0f, x1, y0, top, "Back");
        c.report.AppendLine("  her street door opens onto a short dark hall (1.4 m, solid)");
    }

    // ================================================================== GraceHouse on the root

    public static GraceHouse Wire(Built b, Scene scene)
    {
        var house = b.root.gameObject.AddComponent<GraceHouse>();
        GraceHouse old = scene.old;
        if (old != null)
        {
            // Her door, the view's angles and the door's reaches as he's played them; the view stands back further for a house this size.
            house.houseYaw = old.houseYaw;
            house.housePitch = old.housePitch;
            house.slideSeconds = old.slideSeconds;
            house.riseDelay = old.riseDelay;
            house.ghost = old.ghost;
            house.feather = old.feather;
            house.doorReach = old.doorReach;
            house.doorInside = old.doorInside;
            house.doorOutside = old.doorOutside;
            house.doorwayDepth = old.doorwayDepth;
            house.letInFor = old.letInFor;
        }
        house.houseDistance = 16f;
        house.cell = true;
        house.house = scene.building;
        house.door = scene.door;
        house.groundFloor = b.ground;
        house.firstFloor = b.first;
        house.ceilings = b.ceilings.ToArray();
        house.walls = b.walls.ToArray();
        house.furniture = b.pieces.ToArray();
        house.lamps = b.lamps.ToArray();
        house.doors = b.doors.ToArray();
        house.nightLights = b.lamps.Select(l => l.source).Where(l => l != null).ToArray();
        house.firstFloorAt = Up;
        // The inside box and the stairs, in the root's own space (-x, z, y).
        house.insideX = new Vector2(-W - .25f, .25f);
        house.insideZ = new Vector2(-.25f, D);
        house.stairsX = new Vector2(-GraceHomePlan.Stair - .05f, .02f);
        house.stairsZ = new Vector2(GraceHomePlan.Void.y0 - .05f, GraceHomePlan.FirstFlight[0].y1 + .15f);
        return house;
    }

    // ================================================================== menu 2: build and photograph (nothing kept)

    [MenuItem(Menu + "Grace's new house 2 - Build it and photograph (nothing kept)")]
    static void BuildAndPhotograph()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        var report = new StringBuilder();
        string folder = Path.Combine("Logs", "Night", "grace-home-" + DateTime.Now.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture));
        Directory.CreateDirectory(folder);
        report.AppendLine("GRACE'S NEW HOUSE: BUILT AND PHOTOGRAPHED (nothing kept) " + DateTime.Now.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture));
        Scene scene = Find();
        UnityEngine.SceneManagement.Scene open = SceneManager.GetActiveScene();
        UnityEngine.SceneManagement.Scene temp = default;
        var sunsOff = new List<Light>();
        Color ambient = RenderSettings.ambientLight;
        AmbientMode ambientMode = RenderSettings.ambientMode;
        int problems = 0;
        try
        {
            if (scene.old == null) report.AppendLine("(no old GraceHouse in the open scene: turned as the world is, no street outside)");
            temp = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            SceneManager.SetActiveScene(temp);
            Built b = Build(CellAt, scene.old != null ? scene.rotation : Quaternion.identity, scene, false, report);
            b.root.gameObject.SetActive(true);
            foreach (GraceHomeLamp l in b.lamps) l.Set(true);
            foreach (GraceHomeDoor d in b.doors) d.SetNow(d.doorName == GraceHomeDoor.Front ? 0f : 1f);
            // Night for the photos: the open scene's suns off, a dim blue fill, her lamps on.
            foreach (Light l in Object.FindObjectsByType<Light>(FindObjectsInactive.Exclude))
                if (l.enabled && l.type == LightType.Directional && l.gameObject.scene != temp) { l.enabled = false; sunsOff.Add(l); }
            var moonGo = new GameObject("Moon (photos)");
            var moon = moonGo.AddComponent<Light>();
            moon.type = LightType.Directional;
            moon.color = new Color(.55f, .62f, .85f);
            moon.intensity = .18f;
            moon.shadows = LightShadows.Soft;
            moonGo.transform.rotation = Quaternion.Euler(50f, b.root.eulerAngles.y + 150f, 0f);
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(.07f, .08f, .11f);
            problems += Photos(b, folder, report);
        }
        catch (Exception e)
        {
            problems++;
            report.AppendLine("PROBLEM: " + e.Message);
            Debug.LogException(e);
        }
        finally
        {
            foreach (Light l in sunsOff) if (l != null) l.enabled = true;
            RenderSettings.ambientMode = ambientMode;
            RenderSettings.ambientLight = ambient;
            if (temp.IsValid())
            {
                if (open.IsValid()) SceneManager.SetActiveScene(open);
                EditorSceneManager.CloseScene(temp, true);
            }
        }
        report.AppendLine();
        report.AppendLine(problems == 0 ? "PASS" : problems + " problem(s)");
        File.WriteAllText(Path.Combine(folder, "report.txt"), report.ToString());
        string line = Tag + (problems == 0 ? "Build and photos: PASS. " : $"Build and photos: FAILED, {problems} problem(s). ") + folder + "\n" + report;
        if (problems == 0) Debug.Log(line); else Debug.LogError(line);
    }

    // Photos: first person in each room (1.65 m eye, the game's 65 degree lens), the house view over each floor, from the street side.
    static int Photos(Built b, string folder, StringBuilder report)
    {
        int n = 0, failed = 0;
        Transform root = b.root;
        Vector3 W3(float x, float y, float z) => root.TransformPoint(L(x, y, z));
        void Shot(string name, Vector3 eye, Vector3 at, float fov, Action before = null, Action after = null)
        {
            before?.Invoke();
            if (!Capture(Path.Combine(folder, $"{++n:00}-{name}.png"), eye, at, fov, 1600, 1000)) failed++;
            after?.Invoke();
        }
        float eye = 1.65f, up = Up + eye;
        Shot("fp-front-door-into-the-hall", W3(1.1f, 13.2f, eye), W3(1.0f, 8f, 1.2f), 65f);
        Shot("fp-foot-of-the-stairs", W3(1.6f, 11.6f, eye), W3(.5f, 7.8f, 2.6f), 65f);
        Shot("fp-front-room-from-the-hall-door", W3(2.9f, 12.0f, eye), W3(7.2f, 12.4f, 1.0f), 65f);
        Shot("fp-front-room-from-her-armchair", W3(6.5f, 13.0f, 1.2f), W3(3.6f, 9.8f, 1.1f), 65f);
        Shot("fp-dining-room-through-the-pocket-doors", W3(4.8f, 10.4f, eye), W3(5.3f, 5.0f, 1.0f), 65f);
        Shot("fp-kitchen-from-the-dining-room", W3(3.6f, 5.4f, eye), W3(5.5f, .4f, 1.4f), 65f);
        Shot("fp-kitchen-at-the-kettle", W3(4.7f, 1.6f, eye), W3(6.15f, .25f, 1.9f), 65f);
        Shot("fp-hall-passage-by-the-stairs", W3(1.8f, 4.0f, eye), W3(1.7f, 12.5f, 1.2f), 65f);
        Shot("fp-landing-at-the-stair-top", W3(1.7f, 4.6f, up), W3(1.6f, 10.4f, Up + 1.2f), 65f);
        Shot("fp-half-landing-down-to-her-door", W3(.55f, 8.0f, GraceHomePlan.HalfLanding.top + 1.6f), W3(1.1f, 14f, .9f), 65f);
        Shot("fp-her-bedroom-from-the-landing-door", W3(2.9f, 10.0f, up), W3(6.5f, 12.5f, Up + .8f), 65f);
        Shot("fp-her-bedroom-from-the-bay", W3(5.5f, 13.2f, up), W3(4.8f, 9.4f, Up + .9f), 65f);
        Shot("fp-photo-room-her-wall", W3(3.4f, 6.6f, up), W3(7.9f, 6.7f, Up + 1.4f), 65f);
        Shot("fp-bath", W3(4.1f, 4.0f, up), W3(3.4f, .6f, Up + 1.0f), 65f);
        Shot("fp-box-room", W3(6.3f, 4.0f, up), W3(6.5f, .8f, Up + .8f), 65f);
        // The house view (his isometric law): from the street side and above, 52 degrees, the floor above hidden, ceilings off.
        Renderer[] ceilings = b.ceilings.ToArray();
        Renderer[] firstFloor = b.first.GetComponentsInChildren<Renderer>(true);
        Renderer[] streetSide = b.walls.Where(w => w.perimeter && Vector3.Dot(w.outward, Vector3.forward) > .5f).SelectMany(w => new[] { w.upper.GetComponent<Renderer>() }.Concat(w.hanging)).ToArray();
        void Hide(IEnumerable<Renderer> rs, bool hide) { foreach (Renderer r in rs) if (r != null) r.forceRenderingOff = hide; }
        Vector3 Orbit(Vector3 focus, float yawFromStreet, float pitch, float distance)
        {
            Vector3 toStreet = root.TransformDirection(LD(0f, 1f));
            Vector3 dir = Quaternion.AngleAxis(yawFromStreet, Vector3.up) * toStreet;
            return focus + (dir * Mathf.Cos(pitch * Mathf.Deg2Rad) + Vector3.up * Mathf.Sin(pitch * Mathf.Deg2Rad)) * distance;
        }
        Vector3 g = W3(W * .5f, D * .55f, 0f), f = W3(W * .5f, D * .55f, Up);
        Shot("house-view-ground-floor", Orbit(g, 25f, 52f, 19f), g, 40f, () => { Hide(ceilings, true); Hide(firstFloor, true); Hide(streetSide, true); }, () => { Hide(ceilings, false); Hide(firstFloor, false); Hide(streetSide, false); });
        Shot("house-view-upstairs", Orbit(f, 25f, 52f, 19f), f, 40f, () => { Hide(ceilings, true); Hide(streetSide, true); }, () => { Hide(ceilings, false); Hide(streetSide, false); });
        Shot("house-view-ground-floor-close-front-room", Orbit(W3(5f, 11.5f, 0f), 30f, 52f, 11f), W3(5f, 11.5f, 0f), 40f, () => { Hide(ceilings, true); Hide(firstFloor, true); Hide(streetSide, true); }, () => { Hide(ceilings, false); Hide(firstFloor, false); Hide(streetSide, false); });
        report.AppendLine();
        report.AppendLine($"Photos: {n - failed} of {n} in {folder}");
        return failed;
    }

    static bool Capture(string path, Vector3 eye, Vector3 at, float fov, int width, int height)
    {
        var go = new GameObject("Grace's new house: camera") { hideFlags = HideFlags.HideAndDontSave };
        var cam = go.AddComponent<Camera>();
        cam.enabled = false;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(.05f, .06f, .09f);
        cam.nearClipPlane = .05f;
        cam.farClipPlane = 400f;
        cam.fieldOfView = fov;
        cam.allowHDR = true;
        var data = cam.GetUniversalAdditionalCameraData();
        data.renderPostProcessing = true;
        data.renderShadows = true;
        data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
        data.antialiasingQuality = AntialiasingQuality.High;
        var rt = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 };
        var texture = new Texture2D(width, height, TextureFormat.RGB24, false);
        RenderTexture previous = RenderTexture.active;
        try
        {
            go.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(at - eye, Vector3.up));
            cam.aspect = width / (float)height;
            cam.targetTexture = rt;
            cam.Render();
            RenderTexture.active = rt;
            texture.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            texture.Apply();
            File.WriteAllBytes(path, texture.EncodeToPNG());
            return true;
        }
        catch (Exception e)
        {
            Debug.LogWarning(Tag + "a photo failed (" + Path.GetFileName(path) + "): " + e.Message);
            return false;
        }
        finally
        {
            RenderTexture.active = previous;
            cam.targetTexture = null;
            Object.DestroyImmediate(go);
            Object.DestroyImmediate(rt);
            Object.DestroyImmediate(texture);
        }
    }

    [MenuItem(Menu + "Grace's new house 2 - Build it and photograph (nothing kept)", true)]
    static bool CanBuild() => !EditorApplication.isPlayingOrWillChangePlaymode;
}
#endif
