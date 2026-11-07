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
        // its mask are made in its Awake).
        PlaceSpots(selected, spotDraw);
        // Shared objects must stay on if the chosen fault needs them, regardless
        // of where the other fault appears in the list.
        foreach (GameObject g in all) g.SetActive(selected.Contains(g));
        RepairJob repair = GetComponent<RepairJob>();
        if (repair != null) repair.CaptureTasks();
    }

    /// <summary>
    /// THE SPOTS DRAWN PER JOB (D12 A). The 1 Nov plan, Theme 10: "Per-customer variation: pick the spots from a set of 8-10
    /// positions per device, random per job (data, S)". Each of this fault's spots moves, on its own surface, to a place drawn
    /// for this job (BenchRules.DrawPlaces: every place different, the gaps kept); the count, the kinds, the tools, the sizes and
    /// the face each lies on stay the fault's own, so the card's steps, the flips and the work are the same, only where the
    /// dirt lies changes. Its dirt is drawn afresh too (GrimeSpot.Reseed: another blob, other prints). A spot with no places
    /// (Grace's camera: her story's lens and film path, the Bible's locked Day 1) stays where the prefab put it.
    /// </summary>
    void PlaceSpots(HashSet<GameObject> selected, int spotDraw)
    {
        LastSpotDraw = spotDraw;
        var bySurface = new Dictionary<string, List<GrimeSpot>>();
        foreach (GameObject g in selected)
            foreach (GrimeSpot spot in g.GetComponentsInChildren<GrimeSpot>(true))
            {
                spot.PlaceAuthored();
                spot.Reseed(spotDraw == 0 ? 0 : Hash(spotDraw, spot.name));
                string surface = SpotPlaces.SurfaceOf(spot);
                if (spotDraw == 0 || surface.Length == 0) continue;
                if (!bySurface.TryGetValue(surface, out List<GrimeSpot> list)) bySurface[surface] = list = new List<GrimeSpot>();
                if (!list.Contains(spot)) list.Add(spot);
            }
        foreach (KeyValuePair<string, List<GrimeSpot>> pair in bySurface)
        {
            List<SpotPlace> places = PlacesOn(pair.Key);
            List<GrimeSpot> spots = pair.Value;
            if (places.Count < spots.Count) continue;
            var x = new float[places.Count];
            var z = new float[places.Count];
            for (int j = 0; j < places.Count; j++) { x[j] = places[j].at.x; z[j] = places[j].at.y; }
            var radius = new float[spots.Count];
            for (int i = 0; i < spots.Count; i++) radius[i] = spots[i].Radius;
            var chosen = new int[spots.Count];
            if (!BenchRules.DrawPlaces(Hash(spotDraw, pair.Key), x, z, places.Count, radius, spots.Count, chosen)) continue;
            for (int i = 0; i < spots.Count; i++) spots[i].PlaceAt(places[chosen[i]]);
        }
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
    [Tooltip("The surface (a spot's: SpotPlaces.SurfaceOf): \"phone glass\", \"watch face\", \"watch movement\".")]
    public string surface = "";
    [Tooltip("The spot's middle in its parent's frame: x and z, metres. Its height (y) stays the spot's own.")]
    public Vector2 at;
    [Tooltip("What dirt lying here is called (the hover's word), or empty to keep the spot's own name.")]
    public string part = "";

    public SpotPlace() { }

    public SpotPlace(string surface, float xMm, float zMm, string part = "")
    {
        this.surface = surface;
        at = new Vector2(xMm / 1000f, zMm / 1000f);
        this.part = part ?? "";
    }

    public override string ToString() => $"{surface} ({at.x * 1000f:0.#}, {at.y * 1000f:0.#}) mm{(part.Length > 0 ? " \"" + part + "\"" : "")}";
}

// ---------------------------------------------------------------------------
// THE DEVICES' PLACES FOR DIRT (7 Nov 2026, Round 5 B2; D12 A: "pick the spots from a set of 8-10 positions per device, random
// per job (data)"). The presets a device uses when its prefab names none (DeviceDefinition.spotPlaces), as BenchLayout's
// ForPhone/ForWatch are Bench 7's. Each surface's places include the spots' authored ones (so today's layout is one of the
// draws), and every place was checked on the hero meshes themselves (bpy, the models' own geometry: Tools/Blender/hero_*.py):
//
//   phone glass     the gunked phone's three 36 mm spots (two grime, a smudge) on its front glass, 62.8 x 132.8 mm, top at
//                   +3.9 mm: the spots lie under "Screen" at its +2 mm, so x and z are the Screen's (the phone's own) frame.
//                   Ten places over the whole glass, middles within x +-15 and z +-48 (a 36 mm spot may lean 1.6 mm onto the
//                   flush rail at most, as Bench 4's (15, 20) does); 32 different three-spot layouts.
//   watch face      the pocket watch's crystal (the debris fault's thumbprint, 15 mm) and the thrift watch's three (two 16.7 mm
//                   grime spots and the print), all at the crystal's plane over the dial (21.8 mm radius under a 22.2 mm
//                   bezel lip): middles within 14.6 mm of the centre, all over the dial; dirt there is the "Dial" (the thrift
//                   watch's "Bezel grime" never lay on the bezel: at r 12.5 mm it was over the dial); 27 layouts for three.
//   watch movement  the open movement under the back plate (16.7 mm spots facing the mat: the debris fault's one, the seized
//                   fault's two), each middle on the 3/4 plate's face (-3.83 mm; their edges may lie over the balance's or the
//                   barrel's bite, as the authored ones do), under the plate's 21.7 mm: the authored three (the one over the
//                   barrel's broken spring among them) and seven more; 27 layouts for two.
//
// Grace's camera has none: her lens and film path are her story's (the Bible's locked Day 1), so its spots stay as authored.
// ---------------------------------------------------------------------------
public static class SpotPlaces
{
    public const string PhoneGlass = "phone glass", WatchFace = "watch face", WatchMovement = "watch movement";

    static readonly SpotPlace[] Phone =
    {
        new SpotPlace(PhoneGlass, 15f, 20f), new SpotPlace(PhoneGlass, -14f, 2f), new SpotPlace(PhoneGlass, 2f, -24f),   // Bench 4's
        new SpotPlace(PhoneGlass, -12f, 44f), new SpotPlace(PhoneGlass, 12f, 34f), new SpotPlace(PhoneGlass, -13f, -40f),
        new SpotPlace(PhoneGlass, 13f, -44f), new SpotPlace(PhoneGlass, 13f, -8f), new SpotPlace(PhoneGlass, -12f, -22f),
        new SpotPlace(PhoneGlass, 0f, 48f),
    };

    static readonly SpotPlace[] Face =
    {
        new SpotPlace(WatchFace, 4f, -3.33f, "Dial"), new SpotPlace(WatchFace, -11f, 6f, "Dial"), new SpotPlace(WatchFace, 4f, 14f, "Dial"),   // the print's, Thrift 1's two
        new SpotPlace(WatchFace, -4f, -12f, "Dial"), new SpotPlace(WatchFace, 11f, -8f, "Dial"), new SpotPlace(WatchFace, 12f, 6f, "Dial"),
        new SpotPlace(WatchFace, -12f, -5f, "Dial"), new SpotPlace(WatchFace, -6f, 13f, "Dial"), new SpotPlace(WatchFace, 8f, 2f, "Dial"),
        new SpotPlace(WatchFace, -2f, -4f, "Dial"),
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

    /// <summary>The preset's places on a surface (copies: a caller may keep them).</summary>
    public static IEnumerable<SpotPlace> Preset(string surface)
    {
        SpotPlace[] set = surface == PhoneGlass ? Phone : surface == WatchFace ? Face : surface == WatchMovement ? Movement : null;
        if (set == null) yield break;
        foreach (SpotPlace p in set) yield return new SpotPlace { surface = p.surface, at = p.at, part = p.part };
    }

    /// <summary>Every surface the presets know.</summary>
    public static readonly string[] Surfaces = { PhoneGlass, WatchFace, WatchMovement };

    /// <summary>
    /// The surface a spot lies on, by its name (the names the bench's code and the editor steps find them by: Bench 4's
    /// Grime_Extra_Phone_1..3 and Smudge_Crystal, Thrift 1's Bezel grime and Dial dust, the movement's Movement grime and the
    /// fault expansion's Grime_Extra_Watch_1..2), or "" for a spot that stays where it was authored (Grace's lens and film path).
    /// </summary>
    public static string SurfaceOf(GrimeSpot spot)
    {
        if (spot == null) return "";
        string n = spot.name.Replace("(Clone)", "").Trim();
        if (n.StartsWith("Grime_Extra_Phone")) return PhoneGlass;
        if (n == "Smudge_Crystal" || n == "Bezel grime" || n == "Dial dust") return WatchFace;
        if (n == "Movement grime" || n.StartsWith("Grime_Extra_Watch")) return WatchMovement;
        return "";
    }
}
