using UnityEngine;
using System.Collections.Generic;

[System.Serializable]
public class DeviceFault
{
    public FaultType type = FaultType.Mechanical;

    [Tooltip("Plain language, used on the ticket and in dialogue. e.g. 'cracked screen'")]
    public string description = "broken";

    [Tooltip("Fault components to switch ON when this fault is chosen. Everything listed on OTHER faults gets switched off.")]
    public GameObject[] enableObjects;

    public int payout = 25;
}

public class DeviceDefinition : MonoBehaviour
{
    [Tooltip("Used in dialogue via the {device} token. e.g. 'pocket watch'")]
    public string displayName = "thing";

    [Tooltip("Stable episode marker for an explicitly featured request. Does not enroll random repairs in a story.")]
    public string storyEpisodeId = "";

    public DeviceFault[] faults;

    // ---------- the forgiving bench (14 Oct 2026; contracts §1). Prefab data, not save data. ----------

    [Tooltip("Set by Devices 2 once the prefab is baked at real size (the TD's guard).")]
    public bool realSize;

    [Tooltip("Where this device lies on the repair mat and where the bench's rest, old-parts tray and close-up camera go for it, " +
             "in the mat's millimetres (Art's frame: +x the player's right, +y away from him). Filled by Bench 7 (Systems' numbers) " +
             "and Bench 9 (the camera's).")]
    public BenchLayout benchLayout = new BenchLayout();

    [Tooltip("Where this device's dirt may lie, drawn job by job (D12 A, 7 Nov 2026; his N149: \"everyone's phone shouldn't have " +
             "gunk in the same places\"). Each place is on one surface, in the spot's parent's frame (x, z in metres); a spot keeps " +
             "its own height, turn and size. Empty: the presets for its surfaces (SpotPlaces). Prefab data, not save data.")]
    public SpotPlace[] spotPlaces = new SpotPlace[0];

    // ---------- the dirt's places, job by job (D12 A, 7 Nov 2026) ----------

    /// <summary>
    /// Labs: the draw the next ApplyFault(int) in Play uses instead of a fresh one (0 = the authored places, n &gt; 0 = that
    /// draw); -1 (the default) lets the game draw. Put back to -1 when done.
    /// </summary>
    public static int LabSpotDraw = -1;
    /// <summary>The draw the last ApplyFault on this device used (0: the authored places).</summary>
    public int LastSpotDraw { get; private set; }
    static System.Random draws;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        LabSpotDraw = -1;
        draws = null;
    }

    /// <summary>A fresh draw for a new job: never 0 (that is the authored places). Its own generator, so drawing places takes
    /// nothing from Unity's Random (the faults, the customers and the jitter keep their sequences).</summary>
    static int NextDraw()
    {
        if (LabSpotDraw >= 0) return LabSpotDraw;
        if (draws == null) draws = new System.Random(System.Environment.TickCount ^ 0x2545F491);
        return draws.Next(1, int.MaxValue);
    }

    public DeviceFault GetFault(int index)
    {
        if (faults == null || faults.Length == 0) return null;
        return faults[Mathf.Clamp(index, 0, faults.Length - 1)];
    }

    public int RandomFaultIndex()
    {
        if (faults == null || faults.Length == 0) return 0;
        return Random.Range(0, faults.Length);
    }

    /// <summary>
    /// Switch on this fault's parts, switch off every other fault's parts. In Play its dirt lies at a fresh draw of its device's
    /// places (D12 A, 7 Nov 2026: a new job, new places); in the editor's checks (not playing) at the places the prefab authored,
    /// as always, so what they check doesn't move under them.
    /// </summary>
    public void ApplyFault(int index) => ApplyFault(index, Application.isPlaying ? NextDraw() : 0);

    /// <summary>The same, with the dirt at draw <paramref name="spotDraw"/>: 0 the authored places, any other number that draw
    /// (the same number, the same places: labs).</summary>
    public void ApplyFault(int index, int spotDraw)
    {
        if (faults == null || faults.Length == 0) return;

        index = Mathf.Clamp(index, 0, faults.Length - 1);
        var all = new HashSet<GameObject>();
        var selected = new HashSet<GameObject>();
        for (int i = 0; i < faults.Length; i++)
        {
            if (faults[i] == null || faults[i].enableObjects == null) continue;
            foreach (GameObject g in faults[i].enableObjects)
            {
                if (g == null) continue;
                all.Add(g);
                if (i == index) selected.Add(g);
            }
        }
        // The dirt goes to its places BEFORE it is switched on, so each spot wakes where it lies (its patch, its collider and
        // its mask are made in its Awake); an extra spot is cloned from its source while that is off (MakeExtra), so it too
        // wakes only once it is placed and told what it is (8 Nov 2026).
        List<GameObject> drawn = PlaceSpots(selected, spotDraw, faults[index]);
        // Shared objects must stay on if the chosen fault needs them, regardless
        // of where the other fault appears in the list.
        foreach (GameObject g in all) g.SetActive(selected.Contains(g));
        foreach (GameObject g in drawn) if (g != null) g.SetActive(true);
        RepairJob repair = GetComponent<RepairJob>();
        if (repair != null) repair.CaptureTasks();
    }

    /// <summary>
    /// THE SPOTS DRAWN PER JOB (D12 A; 8 Nov 2026, Round 6 E). The 1 Nov plan, Theme 10: "Per-customer variation: pick the spots
    /// from a set of 8-10 positions per device, random per job (data, S)"; his 7 Nov: "i just wanted more gunk on the items so
    /// that the player really uses the tools ... little small finger prints or small dust marks ... i would like more of it".
    /// Each of this fault's spots moves, on its own surface, to a place drawn for this job (BenchRules.DrawPlaces: every place
    /// different, the gaps kept); the count, the kinds, the tools, the sizes and the face each lies on stay the fault's own, so
    /// the card's steps, the flips and the work are the same, only where the dirt lies changes. Its dirt is drawn afresh too
    /// (GrimeSpot.Reseed: another patch, other prints). A spot with no places (Grace's camera: her story's lens and film path,
    /// the Bible's locked Day 1) stays where the prefab put it.
    /// <para>
    /// THE EXTRAS (8 Nov 2026). In Play, a gunked job (a Cleaning fault) carries 5-7 spots in all (BenchRules.GunkSpots, drawn
    /// per job): the authored ones and extras cloned from them, each a smaller print (the cloth's), a patch of dust or the caked
    /// grime of a seam or a port (the brush's), at a place of its own kind (GunkSet: the phone's glass, the watch's face, the
    /// camera's front face round her story's three, which stay fixed). The draw tries the job's count, then one fewer at a
    /// time, until the places hold them; draw 0 (the editor's checks, Bench 3's authored act) adds none, so what the editor's
    /// checks count is what the prefab holds. An extra is marked DrawnSpot and goes with the next draw; the grade counts every
    /// spot left, as it always did (RepairJob). Fix E2: an extra is of a kind its surface's own spots are whenever another
    /// surface of the job carries that kind (KeepTheOrder: the debris watch's crystal gets prints, never the movement's grit),
    /// so the drawn spots keep the job's steps and flips.
    /// </para>
    /// </summary>
    List<GameObject> PlaceSpots(HashSet<GameObject> selected, int spotDraw, DeviceFault fault)
    {
        LastSpotDraw = spotDraw;
        var made = new List<GameObject>();
        // the last draw's extras go (out of the hierarchy at once, so nothing counts them while they are destroyed)
        foreach (DrawnSpot old in GetComponentsInChildren<DrawnSpot>(true))
        {
            if (old == null) continue;
            old.gameObject.SetActive(false);
            old.transform.SetParent(null, false);
            Destroy(old.gameObject);
        }
        var bySurface = new Dictionary<string, List<GrimeSpot>>();
        var fixedOnFace = new List<GrimeSpot>();   // the camera's authored three: no surface, but the extras keep clear of them
        foreach (GameObject g in selected)
            foreach (GrimeSpot spot in g.GetComponentsInChildren<GrimeSpot>(true))
            {
                if (spot.GetComponent<DrawnSpot>() != null) continue;
                spot.PlaceAuthored();
                spot.Reseed(spotDraw == 0 ? 0 : Hash(spotDraw, spot.name));
                string surface = SpotPlaces.SurfaceOf(spot);
                if (surface.Length == 0) { fixedOnFace.Add(spot); continue; }
                if (spotDraw == 0) continue;
                if (!bySurface.TryGetValue(surface, out List<GrimeSpot> list)) bySurface[surface] = list = new List<GrimeSpot>();
                if (!list.Contains(spot)) list.Add(spot);
            }
        if (spotDraw == 0) return made;
        bool gunked = Application.isPlaying && fault != null && fault.type == FaultType.Cleaning;
        GunkSet set = gunked ? SpotPlaces.GunkSetFor(this, bySurface.Keys, fixedOnFace) : null;
        if (set != null && !bySurface.ContainsKey(set.surface)) bySurface[set.surface] = new List<GrimeSpot>();
        GunkExtra[] extrasKept = set != null ? KeepTheOrder(set, bySurface) : new GunkExtra[0];
        int authoredCount = 0;
        foreach (List<GrimeSpot> l in bySurface.Values) authoredCount += l.Count;
        authoredCount += fixedOnFace.Count;
        int wanted = set != null ? Mathf.Max(0, BenchRules.GunkSpots(Hash(spotDraw, "gunk count")) - authoredCount) : 0;
        wanted = Mathf.Min(wanted, extrasKept.Length);
        foreach (KeyValuePair<string, List<GrimeSpot>> pair in bySurface)
        {
            List<SpotPlace> places = PlacesOn(pair.Key);
            List<GrimeSpot> spots = pair.Value;
            bool extrasHere = set != null && set.surface == pair.Key;
            var x = new float[places.Count];
            var z = new float[places.Count];
            for (int j = 0; j < places.Count; j++) { x[j] = places[j].at.x; z[j] = places[j].at.y; }
            // the spots fixed on this face (no surface of their own), as obstacles in the places' frame
            var fx = new List<float>(); var fz = new List<float>(); var fr = new List<float>();
            if (extrasHere)
                foreach (GrimeSpot f in fixedOnFace)
                {
                    Vector3 local = f.transform.parent != null ? f.transform.parent.InverseTransformPoint(f.transform.position) : f.transform.position;
                    fx.Add(local.x); fz.Add(local.z); fr.Add(f.Radius);
                }
            for (int extras = extrasHere ? wanted : 0; extras >= 0; extras--)
            {
                int count = spots.Count + extras;
                if (count == 0) break;
                if (places.Count < count) continue;
                var radius = new float[count];
                var allowed = new bool[count * places.Count];
                for (int i = 0; i < spots.Count; i++)
                {
                    radius[i] = spots[i].Radius;
                    for (int j = 0; j < places.Count; j++) allowed[i * places.Count + j] = (places[j].roles & SpotRole.Big) != 0;
                }
                for (int e = 0; e < extras; e++)
                {
                    int i = spots.Count + e;
                    radius[i] = extrasKept[e].size * .5f;
                    for (int j = 0; j < places.Count; j++) allowed[i * places.Count + j] = (places[j].roles & extrasKept[e].wants) != 0;
                }
                var chosen = new int[count];
                if (!BenchRules.DrawPlaces(Hash(spotDraw, pair.Key), x, z, places.Count, radius, count, chosen, allowed, fx.ToArray(), fz.ToArray(), fr.ToArray(), fx.Count)) continue;
                for (int i = 0; i < spots.Count; i++) spots[i].PlaceAt(places[chosen[i]]);
                for (int e = 0; e < extras; e++)
                {
                    GameObject clone = MakeExtra(extrasKept[e], spots, fixedOnFace, places[chosen[spots.Count + e]], e + 1, spotDraw);
                    if (clone != null) made.Add(clone);
                }
                break;
            }
        }
        return made;
    }

    // THE EXTRAS KEEP THE JOB'S ORDER (Fix E2, 8 Nov 2026; Bench 8 on his Mac, bench8-report.txt:449-466: "Watch debris: the grit
    // brushed first, then the card asked for a flip before the crystal's wipe, and the wipe was done (brush seen, wipe MISSING)",
    // not finished, Rejected, with "Smudge_Crystal drawn 2 wasn't clean after 15 s of scrubbing" 21 times in each mouse run). The
    // debris watch's grit lies on the movement, its print on the crystal, and its extras went on the crystal's face: two of them
    // dirt (cloned from the crystal's smudge, told they were grime). The brush's step then spanned both faces, so the card never
    // said "flip" while the movement's grit was left (RepairChecklist: "under" only when all that is left is under), and the
    // hand brushed a face spot through the watch, which the rub never reaches (it faced the mat). The extras on a surface are
    // of the kinds its own spots are when the job's other kind lies on another surface: the debris watch's crystal gets its
    // prints (the cloth's step after the flip, as authored), the movement keeps its grit, and the job's order stays brush, flip,
    // wipe. The phone's glass, the thrift watch's face and the camera's front carry both kinds or are the job's only surface:
    // every extra stays.
    static GunkExtra[] KeepTheOrder(GunkSet set, Dictionary<string, List<GrimeSpot>> bySurface)
    {
        var kept = new List<GunkExtra>();
        foreach (GunkExtra extra in set.extras)
        {
            bool here = false, elsewhere = false;
            foreach (KeyValuePair<string, List<GrimeSpot>> pair in bySurface)
                foreach (GrimeSpot s in pair.Value)
                    if (s != null && s.What == extra.kind)
                    {
                        if (pair.Key == set.surface) here = true;
                        else elsewhere = true;
                    }
            if (here || !elsewhere) kept.Add(extra);
        }
        return kept.ToArray();
    }

    // An extra spot (8 Nov 2026): a clone of one of the fault's own spots of its kind (so it lies on the same surface, in the same
    // parent, with the same height), told its kind and look, sized and placed for this job, off until ApplyFault switches it on.
    GameObject MakeExtra(GunkExtra extra, List<GrimeSpot> onSurface, List<GrimeSpot> fixedOnFace, SpotPlace place, int number, int spotDraw)
    {
        GrimeSpot source = null;
        foreach (GrimeSpot s in onSurface) if (s != null && s.What == extra.kind) { source = s; break; }
        if (source == null) foreach (GrimeSpot s in fixedOnFace) if (s != null && s.What == extra.kind) { source = s; break; }
        if (source == null) foreach (GrimeSpot s in onSurface) if (s != null) { source = s; break; }
        if (source == null) foreach (GrimeSpot s in fixedOnFace) if (s != null) { source = s; break; }
        if (source == null) return null;
        bool wasActive = source.gameObject.activeSelf;
        source.gameObject.SetActive(false);                       // a clone of an object that is off wakes only when it is switched on
        GameObject clone = Instantiate(source.gameObject, source.transform.parent);
        source.gameObject.SetActive(wasActive);
        clone.name = source.name + " drawn " + number;
        clone.AddComponent<DrawnSpot>();
        GrimeSpot spot = clone.GetComponent<GrimeSpot>();
        spot.ConfigureDrawn(extra.kind, extra.look);
        Vector3 ps = source.transform.parent != null ? source.transform.parent.lossyScale : Vector3.one;
        Vector3 scale = source.transform.localScale;
        clone.transform.localScale = new Vector3(extra.size / Mathf.Max(1e-5f, Mathf.Abs(ps.x)), scale.y, extra.size / Mathf.Max(1e-5f, Mathf.Abs(ps.z)));
        clone.transform.localRotation = source.transform.localRotation;
        spot.Reseed(Hash(spotDraw, clone.name));
        spot.PlaceAt(place);
        return clone;
    }

    /// <summary>The places on <paramref name="surface"/>: this prefab's own when it has any for it, else the preset's.</summary>
    public List<SpotPlace> PlacesOn(string surface)
    {
        var found = new List<SpotPlace>();
        if (spotPlaces != null)
            foreach (SpotPlace p in spotPlaces)
                if (p != null && p.surface == surface) found.Add(p);
        if (found.Count == 0) found.AddRange(SpotPlaces.Preset(surface));
        return found;
    }

    static int Hash(int a, string b)
    {
        unchecked
        {
            int h = a * 486187739 + 7919;
            foreach (char c in b ?? "") h = h * 31 + c;
            return h == 0 ? 1 : h;
        }
    }

    /// <summary>The device's bench layout when it has one filled in, else the phone's (a device nobody laid out yet).</summary>
    public static BenchLayout LayoutOf(JobBase job)
    {
        DeviceDefinition definition = job != null ? job.GetComponent<DeviceDefinition>() : null;
        return definition != null && definition.benchLayout != null && definition.benchLayout.IsSet ? definition.benchLayout : BenchLayout.Fallback;
    }
}

// ---------------------------------------------------------------------------
// A DEVICE'S PLACE AT THE BENCH (14 Oct 2026; systems-forgiving-bench.md §4.0.1, td-one-scale.md §5.2, blender-wave1.md §5
// step 3; the field names are contracts §1). Mat millimetres, Art's frame: +x the player's right, +y away from him, origin
// the mat's middle. Read when the close-up opens (ItemInspector.BeginInspection, BenchStage.BeginJob): the device lies at
// `rest`, the tool rest and the old-parts tray move to it, the close-up camera frames it. Prefab data, not save data.
// ---------------------------------------------------------------------------
[System.Serializable]
public class BenchLayout   // mat millimetres, Art's frame: +x the player's right, +y away from him
{
    public Vector2 rest;              // where the device lies (Systems §4.0.1)
    public float toolRestCentreX;     // Systems
    public float toolRestCentreY;     // the Blender lead; 0 for every device (the Producer's call 21)
    public Vector2 scrapTray;         // Systems
    public Vector2 cameraAim;         // the TD (§5.2); mat mm
    public float cameraDistance;      // the TD; metres. 0 = unset: the bench keeps the scene's framing
    public Vector2 closeAim;          // the TD (§5.3); mat mm
    public float fovClose;            // the TD; degrees at zoom 1. 0 = unset

    /// <summary>
    /// Filled in: a tool rest at x 0 would lie on the device, so a layout whose rest is still at 0 has never been set (a prefab
    /// from before the forgiving bench, or one Bench 7 hasn't reached).
    /// </summary>
    public bool IsSet => toolRestCentreX != 0f;

    /// <summary>The TD's framing is filled in (Bench 9): the close-up places its camera from it.</summary>
    public bool HasFraming => cameraDistance > 0f;

    /// <summary>
    /// Art's three layouts (A1; Systems §4.0.1's table), with the Producer's call 21 (14 Oct, 11:30; the Blender lead's wave 2
    /// §2): at the TD's tighter framings a tool rest 60 mm toward Ace fell into U4 (bottom left) for the phone and the watch,
    /// so every rest is centred (y 0), and the phone's and the watch's old-parts trays move right, (-30, 133) -> (6, 133) and
    /// (-20, 107) -> (26, 107), clear of the centred rest. The camera's is unchanged.
    /// <para>
    /// THE WATCH'S TRAY OFF THE PAD (his playtest of 1 Nov 2026, N085 at 20:34, and his answer a3 the same day: "You see how
    /// there's this corner? ... this looks funny"; E1's B11). Call 21's watch tray, 160 x 90 mm at (26, 107), lay 16 x 22 mm over
    /// the new-part pad's far-left corner (the pad is x 90..170, y -82..84). It can't go up the mat (y 129 or more): its far rim
    /// would then stand in the top 64 px, under the tickets' band (UI/UX's zone U1, which T9 keeps every compartment out of), at
    /// the watch's close framing. So it moves left, to (0, 107), at the same height on screen as before, its rim 10 mm clear of
    /// the pad (16 px on screen at 1080p; at x 6 its rim still leaned over the pad's corner by 3 px), and the watch's tool rest
    /// moves left with it, -115 -> -141, keeping call 21's 6 mm between the rest and the tray. Bench 7 writes it onto the
    /// prefab (a re-run writes only what differs); Bench 5 checks the tray, the pad, the rest and the device clear of each other.
    /// </para>
    /// </summary>
    public static BenchLayout ForPhone => new BenchLayout { rest = new Vector2(-30f, -14f), toolRestCentreX = -135f, toolRestCentreY = 0f, scrapTray = new Vector2(6f, 133f) };
    public static BenchLayout ForCamera => new BenchLayout { rest = new Vector2(-82f, 0f), toolRestCentreX = -239f, toolRestCentreY = 0f, scrapTray = new Vector2(-5f, 115f) };
    public static BenchLayout ForWatch => new BenchLayout { rest = new Vector2(-20f, 0f), toolRestCentreX = -141f, toolRestCentreY = 0f, scrapTray = new Vector2(0f, 107f) };

    /// <summary>The preset for a device kind ("phone", "camera", "watch"; anything else the phone's), as Bench 7 writes it.</summary>
    public static BenchLayout ForKind(string kind) => kind == "camera" ? ForCamera : kind == "watch" ? ForWatch : ForPhone;

    /// <summary>Same place (rest, tool rest, tray) as <paramref name="other"/>, within a hundredth of a millimetre; the camera fields aren't compared.</summary>
    public bool SamePlaceAs(BenchLayout other) =>
        other != null && (rest - other.rest).sqrMagnitude < 1e-4f && Mathf.Abs(toolRestCentreX - other.toolRestCentreX) < .01f
        && Mathf.Abs(toolRestCentreY - other.toolRestCentreY) < .01f && (scrapTray - other.scrapTray).sqrMagnitude < 1e-4f;

    /// <summary>A device nobody laid out yet lies where the phone does (the commonest shape at the bench).</summary>
    public static BenchLayout Fallback => ForPhone;

    /// <summary>Copies another layout's Systems fields (rest, tool rest, tray), keeping this one's camera fields.</summary>
    public void CopyPlaceFrom(BenchLayout other)
    {
        if (other == null) return;
        rest = other.rest;
        toolRestCentreX = other.toolRestCentreX;
        toolRestCentreY = other.toolRestCentreY;
        scrapTray = other.scrapTray;
    }

    public override string ToString() =>
        $"rest ({rest.x:0}, {rest.y:0}), tool rest ({toolRestCentreX:0}, {toolRestCentreY:0}), tray ({scrapTray.x:0}, {scrapTray.y:0}), " +
        (HasFraming ? $"camera aim ({cameraAim.x:0}, {cameraAim.y:0}) at {cameraDistance:0.000} m, close aim ({closeAim.x:0}, {closeAim.y:0}), fov close {fovClose:0.0}°" : "the scene's framing");
}

// ---------------------------------------------------------------------------
// A PLACE A SPOT OF DIRT MAY LIE (7 Nov 2026, Round 5 B2; his decision D12 A). On one surface of a device, in the spot's
// parent's frame: x and z in metres (the spot keeps its own height above that frame, so it stays on the surface it was
// authored on, its turn and its size). `part` is what dirt lying there is called (the hover's word: "Dial"), or "" to keep
// the spot's own name; a smudge keeps its own ("Crystal": grease is on the glass, whatever lies under it).
// ---------------------------------------------------------------------------
[System.Serializable]
public class SpotPlace
{
    [Tooltip("The surface (a spot's: SpotPlaces.SurfaceOf): \"phone glass\", \"watch face\", \"watch movement\", \"camera front\".")]
    public string surface = "";
    [Tooltip("The spot's middle in its parent's frame: x and z, metres. Its height (y) stays the spot's own unless Has Height says.")]
    public Vector2 at;
    [Tooltip("What dirt lying here is called (the hover's word), or empty to keep the spot's own name.")]
    public string part = "";
    [Tooltip("What may lie here (8 Nov 2026): a big authored spot, a print, the caked grime of a seam, a patch on the body.")]
    public SpotRole roles = SpotRole.Big;
    [Tooltip("The place says the spot's height too (y in its parent's frame, metres): an extra spot on a surface its source wasn't on.")]
    public bool hasHeight;
    public float height;

    public SpotPlace() { }

    public SpotPlace(string surface, float xMm, float zMm, string part = "", SpotRole roles = SpotRole.Big)
    {
        this.surface = surface;
        at = new Vector2(xMm / 1000f, zMm / 1000f);
        this.part = part ?? "";
        this.roles = roles;
    }

    /// <summary>A place with its own height (the camera's front face: its extras come from spots on the lens and the film path).</summary>
    public SpotPlace(string surface, float xMm, float yMm, float zMm, string part, SpotRole roles)
        : this(surface, xMm, zMm, part, roles)
    {
        hasHeight = true;
        height = yMm / 1000f;
    }

    public override string ToString() => $"{surface} ({at.x * 1000f:0.#}, {at.y * 1000f:0.#}) mm{(part.Length > 0 ? " \"" + part + "\"" : "")}{(roles != SpotRole.Big ? " [" + roles + "]" : "")}";
}

/// <summary>What a place may hold (8 Nov 2026): the big authored spots (the places Round 5 checked for 36 mm), a smaller print,
/// the caked grime of a seam or a port, a patch of dust on the body. A place may hold several kinds.</summary>
[System.Flags]
public enum SpotRole { Big = 1, Print = 2, Seam = 4, Body = 8 }

/// <summary>The extras a gunked job draws on a device (DeviceDefinition.PlaceSpots), in the order they are added.</summary>
public struct GunkExtra
{
    public GrimeSpot.Kind kind;
    public GrimeSpot.Look look;
    public float size;        // the patch's side, metres
    public SpotRole wants;    // the places it may take
    public GunkExtra(GrimeSpot.Kind kind, GrimeSpot.Look look, float sizeMm, SpotRole wants)
    {
        this.kind = kind; this.look = look; size = sizeMm / 1000f; this.wants = wants;
    }
}

/// <summary>A device's gunk: the surface its extras go on and the extras, first to last (2-4 of them are drawn).</summary>
public sealed class GunkSet
{
    public string surface;
    public GunkExtra[] extras;
}

/// <summary>The mark on a spot a job's draw cloned (DeviceDefinition): it goes with the next draw.</summary>
public sealed class DrawnSpot : MonoBehaviour { }

// ---------------------------------------------------------------------------
// THE DEVICES' PLACES FOR DIRT (7 Nov 2026, Round 5 B2; D12 A: "pick the spots from a set of 8-10 positions per device, random
// per job (data)"; 8 Nov 2026, Round 6 E: the extras' places and kinds). The presets a device uses when its prefab names none
// (DeviceDefinition.spotPlaces), as BenchLayout's ForPhone/ForWatch are Bench 7's. Each surface's places include the spots'
// authored ones (so today's layout is one of the draws), and every place was checked on the hero meshes themselves (bpy, the
// models' own geometry: Tools/Blender/hero_*.py):
//
//   phone glass     the gunked phone's three 36 mm spots (two grime, a smudge) on its front glass, 62.8 x 132.8 mm, top at
//                   +3.9 mm: the spots lie under "Screen" at its +2 mm, so x and z are the Screen's (the phone's own) frame.
//                   Ten BIG places over the whole glass, middles within x +-15 and z +-48 (a 36 mm spot may lean 1.6 mm onto the
//                   flush rail at most, as Bench 4's (15, 20) does); 32 different three-spot layouts. 8 Nov 2026: ten PRINT
//                   places for the extra 22 mm prints (within x +-20, z +-55: on the glass), clustered where a thumb holds the
//                   phone (its right side, lower half) and a few up the glass; six SEAM places for the 18 mm caked grime, at the
//                   glass's rim by the port (z -57) and the earpiece (z +57) and in its corners. A draw of 5-7 always fits (400
//                   seeds tried: Round 6 E's report).
//   watch face      the pocket watch's crystal (the debris fault's thumbprint, 15 mm) and the thrift watch's three (two 16.7 mm
//                   grime spots and the print), all at the crystal's plane over the dial (21.8 mm radius under a 22.2 mm
//                   bezel lip): middles within 14.6 mm of the centre, all over the dial; dirt there is the "Dial" (the thrift
//                   watch's "Bezel grime" never lay on the bezel: at r 12.5 mm it was over the dial); 27 layouts for three. The
//                   outer seven (r >= 10.5 mm) are the SEAM places for the thrift find's caked grime (10 mm, by the bezel); its
//                   extra prints (12 mm) and dust (13 mm) take any. A draw of five always fits, six about half the time, seven
//                   never: the find carries 5-6.
//   watch movement  the open movement under the back plate (16.7 mm spots facing the mat: the debris fault's one, the seized
//                   fault's two), each middle on the 3/4 plate's face (-3.83 mm; their edges may lie over the balance's or the
//                   barrel's bite, as the authored ones do), under the plate's 21.7 mm: the authored three (the one over the
//                   barrel's broken spring among them) and seven more; 27 layouts for two. No extras: not a cleaning job.
//   camera front    Grace's camera has no places for her story's three (her lens print, the film path and the film guide: the
//                   Bible's locked Day 1); they stay as authored, and the extras keep their gaps from them. Its extras lie on
//                   the body's front face (the face up on the mat, y 32 mm in the root's frame; the places are at 33.9 mm so a
//                   3.5 mm box's underside sits 0.15 mm over it), where it is flat leatherette: the strip between the lens and
//                   the well (x -3), and below the lens (z 15..32); the seam place hugs the lens housing's rim (its base at z 7,
//                   x -32). Mapped by ray casts over hero_camera.py's meshes at the prefab's v3 places (Round 6 E's report).
// ---------------------------------------------------------------------------
public static class SpotPlaces
{
    public const string PhoneGlass = "phone glass", WatchFace = "watch face", WatchMovement = "watch movement", CameraFront = "camera front";

    static readonly SpotPlace[] Phone =
    {
        new SpotPlace(PhoneGlass, 15f, 20f), new SpotPlace(PhoneGlass, -14f, 2f), new SpotPlace(PhoneGlass, 2f, -24f),   // Bench 4's
        new SpotPlace(PhoneGlass, -12f, 44f), new SpotPlace(PhoneGlass, 12f, 34f), new SpotPlace(PhoneGlass, -13f, -40f),
        new SpotPlace(PhoneGlass, 13f, -44f), new SpotPlace(PhoneGlass, 13f, -8f), new SpotPlace(PhoneGlass, -12f, -22f),
        new SpotPlace(PhoneGlass, 0f, 48f),
        // the extra prints: a thumb's cluster on the right, lower half; a few up the glass (8 Nov 2026)
        new SpotPlace(PhoneGlass, 20f, -30f, "", SpotRole.Print), new SpotPlace(PhoneGlass, 20f, -8f, "", SpotRole.Print),
        new SpotPlace(PhoneGlass, 20f, 14f, "", SpotRole.Print), new SpotPlace(PhoneGlass, 19f, 36f, "", SpotRole.Print),
        new SpotPlace(PhoneGlass, -20f, 46f, "", SpotRole.Print), new SpotPlace(PhoneGlass, -20f, -44f, "", SpotRole.Print),
        new SpotPlace(PhoneGlass, -17f, -2f, "", SpotRole.Print), new SpotPlace(PhoneGlass, 8f, 56f, "", SpotRole.Print),
        new SpotPlace(PhoneGlass, -8f, -58f, "", SpotRole.Print), new SpotPlace(PhoneGlass, 0f, 30f, "", SpotRole.Print),
        // the caked grime: the glass's rim by the port and the earpiece, and its corners
        new SpotPlace(PhoneGlass, 0f, -57f, "Port", SpotRole.Seam), new SpotPlace(PhoneGlass, 0f, 57f, "Earpiece", SpotRole.Seam),
        new SpotPlace(PhoneGlass, 22f, -50f, "Rim", SpotRole.Seam), new SpotPlace(PhoneGlass, -22f, 50f, "Rim", SpotRole.Seam),
        new SpotPlace(PhoneGlass, -22f, -52f, "Rim", SpotRole.Seam), new SpotPlace(PhoneGlass, 22f, 52f, "Rim", SpotRole.Seam),
    };

    static readonly SpotPlace[] Face =
    {
        new SpotPlace(WatchFace, 4f, -3.33f, "Dial", SpotRole.Big | SpotRole.Print), new SpotPlace(WatchFace, -11f, 6f, "Dial", SpotRole.Big | SpotRole.Seam | SpotRole.Print), new SpotPlace(WatchFace, 4f, 14f, "Dial", SpotRole.Big | SpotRole.Seam | SpotRole.Print),   // the print's, Thrift 1's two
        new SpotPlace(WatchFace, -4f, -12f, "Dial", SpotRole.Big | SpotRole.Seam | SpotRole.Print), new SpotPlace(WatchFace, 11f, -8f, "Dial", SpotRole.Big | SpotRole.Seam | SpotRole.Print), new SpotPlace(WatchFace, 12f, 6f, "Dial", SpotRole.Big | SpotRole.Seam | SpotRole.Print),
        new SpotPlace(WatchFace, -12f, -5f, "Dial", SpotRole.Big | SpotRole.Seam | SpotRole.Print), new SpotPlace(WatchFace, -6f, 13f, "Dial", SpotRole.Big | SpotRole.Seam | SpotRole.Print), new SpotPlace(WatchFace, 8f, 2f, "Dial", SpotRole.Big | SpotRole.Print),
        new SpotPlace(WatchFace, -2f, -4f, "Dial", SpotRole.Big | SpotRole.Print),
    };

    static readonly SpotPlace[] Movement =
    {
        new SpotPlace(WatchMovement, 10f, 6.67f, "Movement"), new SpotPlace(WatchMovement, -16.1f, 10.8f, "Movement"),
        new SpotPlace(WatchMovement, -5f, 3.67f, "Movement"),                                                          // the authored three
        new SpotPlace(WatchMovement, -4f, -12f, "Movement"), new SpotPlace(WatchMovement, 6f, -10f, "Movement"),
        new SpotPlace(WatchMovement, 12f, -4f, "Movement"), new SpotPlace(WatchMovement, -12f, -2f, "Movement"),
        new SpotPlace(WatchMovement, -8f, 14f, "Movement"), new SpotPlace(WatchMovement, 0f, 0f, "Movement"),
        new SpotPlace(WatchMovement, -14f, 6f, "Movement"),
    };

    // The camera's front face (the root's frame, y the height: 32 mm face + a 3.5 mm box's half + 0.15 mm).
    const float CameraFaceY = 33.9f;
    static readonly SpotPlace[] Camera =
    {
        new SpotPlace(CameraFront, -40f, CameraFaceY, 24f, "Body", SpotRole.Body), new SpotPlace(CameraFront, -22f, CameraFaceY, 26f, "Body", SpotRole.Body),
        new SpotPlace(CameraFront, -4f, CameraFaceY, 30f, "Body", SpotRole.Body), new SpotPlace(CameraFront, -3f, CameraFaceY, -20f, "Body", SpotRole.Body),
        new SpotPlace(CameraFront, -46f, CameraFaceY, 32f, "Body", SpotRole.Body),
        new SpotPlace(CameraFront, -32f, CameraFaceY, 15f, "Lens ring", SpotRole.Seam),
    };

    /// <summary>The preset's places on a surface (copies: a caller may keep them).</summary>
    public static IEnumerable<SpotPlace> Preset(string surface)
    {
        SpotPlace[] set = surface == PhoneGlass ? Phone : surface == WatchFace ? Face : surface == WatchMovement ? Movement : surface == CameraFront ? Camera : null;
        if (set == null) yield break;
        foreach (SpotPlace p in set) yield return new SpotPlace { surface = p.surface, at = p.at, part = p.part, roles = p.roles, hasHeight = p.hasHeight, height = p.height };
    }

    /// <summary>Every surface the presets know.</summary>
    public static readonly string[] Surfaces = { PhoneGlass, WatchFace, WatchMovement, CameraFront };

    // The extras a gunked job adds (8 Nov 2026), first to last: prints for the cloth, a patch and the caked grime for the brush.
    static readonly GunkExtra[] PhoneExtras =
    {
        new GunkExtra(GrimeSpot.Kind.Smudge, GrimeSpot.Look.Dust, 22f, SpotRole.Big | SpotRole.Print),
        new GunkExtra(GrimeSpot.Kind.Dirt, GrimeSpot.Look.Caked, 18f, SpotRole.Seam),
        new GunkExtra(GrimeSpot.Kind.Smudge, GrimeSpot.Look.Dust, 22f, SpotRole.Big | SpotRole.Print),
        new GunkExtra(GrimeSpot.Kind.Dirt, GrimeSpot.Look.Dust, 28f, SpotRole.Big),
    };
    static readonly GunkExtra[] WatchExtras =
    {
        new GunkExtra(GrimeSpot.Kind.Smudge, GrimeSpot.Look.Dust, 12f, SpotRole.Big | SpotRole.Print),
        new GunkExtra(GrimeSpot.Kind.Dirt, GrimeSpot.Look.Caked, 10f, SpotRole.Seam),
        new GunkExtra(GrimeSpot.Kind.Smudge, GrimeSpot.Look.Dust, 12f, SpotRole.Big | SpotRole.Print),
        new GunkExtra(GrimeSpot.Kind.Dirt, GrimeSpot.Look.Dust, 13f, SpotRole.Big),
    };
    static readonly GunkExtra[] CameraExtras =
    {
        new GunkExtra(GrimeSpot.Kind.Dirt, GrimeSpot.Look.Caked, 14f, SpotRole.Seam),
        new GunkExtra(GrimeSpot.Kind.Dirt, GrimeSpot.Look.Dust, 16f, SpotRole.Body),
        new GunkExtra(GrimeSpot.Kind.Dirt, GrimeSpot.Look.Dust, 16f, SpotRole.Body),
        new GunkExtra(GrimeSpot.Kind.Dirt, GrimeSpot.Look.Dust, 14f, SpotRole.Body),
    };

    /// <summary>
    /// The gunk a cleaning job on <paramref name="device"/> draws: by the surfaces its spots are on (the phone's glass, the
    /// watch's face), or the camera's front for a device whose name says camera and whose spots are fixed. Null: no extras.
    /// </summary>
    public static GunkSet GunkSetFor(DeviceDefinition device, IEnumerable<string> surfaces, List<GrimeSpot> fixedSpots)
    {
        foreach (string s in surfaces)
        {
            if (s == PhoneGlass) return new GunkSet { surface = PhoneGlass, extras = PhoneExtras };
            if (s == WatchFace) return new GunkSet { surface = WatchFace, extras = WatchExtras };
        }
        string name = device != null && device.displayName != null ? device.displayName.ToLowerInvariant() : "";
        if (fixedSpots != null && fixedSpots.Count > 0 && name.Contains("camera")) return new GunkSet { surface = CameraFront, extras = CameraExtras };
        return null;
    }

    /// <summary>
    /// The surface a spot lies on, by its name (the names the bench's code and the editor steps find them by: Bench 4's
    /// Grime_Extra_Phone_1..3 and Smudge_Crystal, Thrift 1's Bezel grime and Dial dust, the movement's Movement grime and the
    /// fault expansion's Grime_Extra_Watch_1..2; a drawn extra carries its source's name and " drawn N"), or "" for a spot that
    /// stays where it was authored (Grace's lens and film path).
    /// </summary>
    public static string SurfaceOf(GrimeSpot spot)
    {
        if (spot == null) return "";
        string n = BaseName(spot.name);
        if (n.StartsWith("Grime_Extra_Phone")) return PhoneGlass;
        if (n == "Smudge_Crystal" || n == "Bezel grime" || n == "Dial dust") return WatchFace;
        if (n == "Movement grime" || n.StartsWith("Grime_Extra_Watch")) return WatchMovement;
        return "";
    }

    /// <summary>A spot's name without "(Clone)" and without a drawn extra's " drawn N".</summary>
    public static string BaseName(string name)
    {
        string n = (name ?? "").Replace("(Clone)", "").Trim();
        int drawn = n.LastIndexOf(" drawn ", System.StringComparison.Ordinal);
        if (drawn > 0) n = n.Substring(0, drawn).Trim();
        return n;
    }
}
