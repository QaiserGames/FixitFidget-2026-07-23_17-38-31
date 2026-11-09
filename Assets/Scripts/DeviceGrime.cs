using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// ---------------------------------------------------------------------------
// THE DUST COAT: A DIRTY DEVICE WEARS ITS GUNK ALL OVER, AND IT COMES OFF ONLY WHERE A TOOL PASSES (8 Nov 2026, Round 6 E; his
// verdict of 7 Nov on Round 5's grime layer)
//
// His words (7 Nov): "when i was in first person mode, and i had the camera that had dust all over, it would lag off the
// camera, and when i rubbed the cloth for literally a second, it went away entirely, remember i just wanted more gunk on the
// items so that the player really uses the tools that we've given them. when we do little small finger prints or small dust
// marks, its nice, but i would like more of it, and for it to look better and for the game to better well optimized."
//
// WHAT WAS WRONG (Round 5's coat, read at 18013b9):
//   * THE LAG was a draw-order bug. The coat had no GameObject: it drew each coated mesh every frame from here (execution order
//     2000) with Graphics.RenderMesh and the renderer's matrix of THAT moment, while PlayerCarry (order 10000) moved the carried
//     device in its own LateUpdate and again just before rendering. So the coat drew with last frame's hand pose and the device
//     with this frame's: one frame behind, every frame Ace walked or turned with the dusty camera.
//   * THE SECOND OF CLOTH was by design: 2 mm of wipe began a wake that swept the whole body clean by itself in 0.7 s.
//   * THE COST: a split copy of every coated mesh (70,000-76,000 points a device) with per-point alpha re-uploaded every frame
//     of the sweep, one RenderMesh per mesh per camera, over the whole device.
//
// WHAT IT IS NOW:
//   * A REAL CHILD RENDERER PER COATED PART ("Dust coat", a DustCoat marker): the part's own mesh, shared (no copy, no vertex
//     alpha), drawn with one dust material (the hand-written "Fixit Fidget/Dust coat", URP-lit, in Assets/Art/Grime) one queue
//     after the surface, pushed 0.12 mm out along the normal in the vertex shader. Being a child of the part it moves with the
//     hand by construction: nothing here ever touches a transform, so the lag is gone whatever order anything runs in. What hid
//     the part (PlayerCarry, a lab's hidden frame) hides the coat: its renderer mirrors its part's enabled and forceRenderingOff.
//   * COVERAGE LIVES IN A SMALL BRICK PER PART (a Texture3D of 2-4 mm voxels in the part's own frame, R8: how much has been
//     wiped off), uploaded at most 30 times a second and only while a tool rubs. Every frame of the cloth or the brush on the
//     device (ItemInspector's binding, Wipe) rasterises a capsule from last frame's contact to this one's into the bricks it
//     reaches, with the spots' own chord-share rule (BenchRules.ChordShare: one full pass over a point takes a fixed share of
//     its dust at any frame rate or speed; a tool held still takes nothing), reaching StampHalfThickness along the contact's
//     normal so the back of an 8 mm phone stays dusty when its front is wiped. The brush takes BenchRules.CoatBrushShare of the
//     dust under its footprint a pass (dust is its job), the cloth CoatClothShare (it smears dust; slower). Nothing clears
//     outside the footprint; nothing spreads by itself.
//   * HOW MUCH IS LEFT, for the game and the labs: ~200 sample points per part, stratified over its triangles at build (its
//     own frame), each taking the same capsule maths on the CPU. Covered = the share still under more than half its dust. At
//     CleanAt or under, the coat fades out over FadeOutSeconds and its objects go.
//   * THE DEAD ZONE (Fix E2): a stroke stamps nothing until its contact has travelled 1 mm along the surface from where its
//     last stamp ended, then the whole way at once; its last sliver when it ends (WipeAt). A tool held still takes nothing.
//   * THE LOOK (Fix E2, 8 Nov 2026, on the director's review of run 1): three tiles he can replace (Assets/Art/Grime/Resources/
//     Grime: Dust_Fine the specks, 80 mm; Lint 80 mm; Grime_Tint the film's cloud, 60 mm), box-projected in the part's frame,
//     WEIGHTED BY WHAT THE PART IS MADE OF (SurfaceOf, WeightsOf): on glass a crisp sprinkle and almost no film (his target's
//     dirt on glass: the glass dark between the marks), on a hard body (a phone's rail, a case, chrome) a light film, on a soft
//     one (the camera's leather, a strap) the attic dust the director found believable. A tool THINS the specks and fades the
//     film where it passes (the shader says how).
//   * NOT COATED: a spot's patch, the job's tag, a fresh part on its pad, the circuit board, a fault's other parts, an outline
//     hull, a coat itself; and (Fix E3, the director's review of run 2: "Nothing on the rail") a hard part of a device that has
//     glass or leather (DustBearing: the phone's rail, back and screws, the camera's mechanism). Everything that measures or
//     outlines a device skips a DustCoat by component (DeviceBounds; the outline: a request to B).
//   * IF THE SHADER IS MISSING OR DIDN'T COMPILE: the coat draws with URP's Particles/Lit as Round 5's did and fades as a whole
//     by what's left (FallbackInUse: the dirt lab fails on it, so it never ships unseen).
// ---------------------------------------------------------------------------
[DefaultExecutionOrder(2000)]
public sealed class DeviceGrime : MonoBehaviour
{
    // ---- the look ----
    //
    // Fix E2 (8 Nov 2026; the director's review of run 1, §2a, Fail: "the glass is gone ... a grey-mauve frost (118,111,117)
    // against the target's dark blue glass (74,97,133) ... the bezel and frame are coated too ... the phone reads as one sand slab
    // ... the specks are finer and fainter, not more ... the prints have no ridges"; and "the camera's attic dust reads as
    // believable: keep it close to that, so the coat's weight must depend on the material"). Run 1 laid one coat on everything:
    // a dense haze carrying 1 px grain at 0.55. Now the coat is three layers whose weights depend on what the part is made of
    // (SurfaceOf, per part, through its property block):
    //   * THE FILM: a soft sand haze (the attic dust), thicker at the seams and the lower end: full on a soft body (leather, a
    //     strap), a quarter on a hard one (a phone's rail, a watch's case, chrome: a shift of at most about 15 levels), almost
    //     none on glass (the glass between the marks stays the glass: about 2 levels);
    //   * THE SPECKS: crisp motes, 2-3 px at the bench's close-up, about one per 10 x 10 px on glass (his target's sprinkle), a
    //     tool thins them (each goes at its own rank) rather than fading them all;
    //   * THE LINT: a few fibres.
    // His target (dirt-target-full.jpg) is dirt ON glass: the glass dark between the marks, specks, ridged prints, patches.
    //
    // Fix E3 (8 Nov 2026; the director's review of run 2, §3a, Drift: "The rail is tan and dotted ... about +20 over the
    // target's ... the target's rim and frame are clean. (Run 1's was +50; you halved it; finish it.)"; and "find out whether the
    // coat adds anything between the marks"):
    //   * NOTHING ON A HARD PART OF A DEVICE THAT HAS GLASS OR LEATHER (DustBearing): the dust that reads is on the glass and on a
    //     soft body; a phone's rail and back, the camera's mechanism, are left bare, as the target's frame is. A device that is all
    //     hard (the pocket watch: gold, enamel, steel, no glass of its own) keeps the hard body's light film, or it would wear no
    //     dust at all ("i would like more of it").
    //   * THE GLASS BETWEEN THE MARKS: the coat DID add something there. Run 2's lab read (82,91,117) with the coat and (71,85,114)
    //     without, +11,+6,+3, and a mock calibrated on run 2's frame (the scene blends in linear light, at about 1.35 x white on
    //     the bench) reproduces it from the film alone at 0.08 x 0.24: a whisper of film shows on a dark glass. His target has
    //     its own haze, +8,+5,+4 over its own bare glass (the left panel of dirt-before-target-wiped.jpg), up to +16 in its smear
    //     band; the film on glass is now 0.06 (the mock: +8,+5,+2), and the dirt lab's bar is the target's haze, not 6.
    //   * THE SPECKS AND THE LINT are the tiles' (draw_grime_tiles.py, Fix E3): faint 2-3 px squares and a fine sprinkle where run
    //     2 drew a starry sky, five thin fibres a tile where it drew fourteen.

    /// <summary>The film's sand (sRGB) and, in A, its alpha on a soft body at weight 1 (the camera's leather: his "attic dust").</summary>
    public static readonly Color FilmTint = new Color(.70f, .67f, .61f, .24f);
    /// <summary>The specks' grey-white (sRGB) and, in A, their alpha at weight 1.</summary>
    public static readonly Color SpeckTint = new Color(.88f, .87f, .84f, .80f);
    /// <summary>The fallback's colour (URP's Particles/Lit stands in when the shader didn't compile): the film's sand.</summary>
    public static readonly Color DustTint = new Color(FilmTint.r, FilmTint.g, FilmTint.b, 1f);
    /// <summary>The film's alpha on a soft body at weight 1 (run 1 drew one coat at 0.55 over a denser tile on everything).</summary>
    public const float Coverage = .24f;

    /// <summary>What a coated part is made of, for the coat's weight (SurfaceOf): glass (and screens, lenses, crystals), a hard
    /// body (a rail, a case, chrome, paint), a soft one (leather, a strap, fabric, rubber).</summary>
    public enum Surface { Glass, Hard, Soft }

    /// <summary>The coat's weights on a surface: x the film, y the specks, z the lint, w the seams' brown (the shader's _Weights).
    /// Glass: a sparse sprinkle and a whisper of film (Fix E3: 0.06, his target's own haze; run 2's 0.08 read +11); hard: a light
    /// film and fewer specks, on an all-hard device only (DustBearing: a hard part beside glass or leather wears nothing); soft:
    /// the attic dust.</summary>
    public static Vector4 WeightsOf(Surface s) => s == Surface.Glass ? new Vector4(.06f, 1f, 1f, .15f)
        : s == Surface.Soft ? new Vector4(1f, 1.2f, 1f, 1f) : new Vector4(.25f, .45f, .6f, .3f);

    /// <summary>
    /// Keeps, of <paramref name="parts"/> (a device's coatable renderers), the ones that wear dust (Fix E3, the director's review
    /// of run 2: "Nothing on the rail: the target's rim and frame are clean"): when any of them is glass or soft, the hard ones go
    /// (a phone's rail and back, its screws, the camera's mechanism: dust reads on the glass and the leather, and a frame next to
    /// them reads clean); a device with no glass and no soft part (the pocket watch) keeps them all, with the hard body's light
    /// film. The labs ask the same (DirtCheck: one child renderer a part that wears dust).
    /// </summary>
    public static void DustBearing(List<Renderer> parts)
    {
        bool shows = false;
        foreach (Renderer r in parts) if (r != null && SurfaceOf(r) != Surface.Hard) { shows = true; break; }
        if (shows) parts.RemoveAll(r => r == null || SurfaceOf(r) == Surface.Hard);
    }

    static readonly string[] GlassWords = { "glass", "screen", "display", "lens", "crystal", "window", "finder" };
    static readonly string[] SoftWords = { "leather", "strap", "fabric", "felt", "rubber", "suede", "cloth" };

    /// <summary>
    /// What a part is made of, read off the part itself (no prefab data): SOFT when any of its materials says leather, a strap,
    /// fabric, felt, rubber, suede or cloth (the camera's leatherette body: HD_CamLeather; its strap); GLASS when its own name or
    /// its first material says glass, screen, display, lens, crystal, window or finder, or that material is see-through (URP's
    /// transparent surface, or a queue past the opaque ones: the phone's M_FreshGlass); HARD otherwise (the phone's rail and
    /// back, the watch's case, chrome and paint).
    /// </summary>
    public static Surface SurfaceOf(Renderer r)
    {
        if (r == null) return Surface.Hard;
        Material[] mats = r.sharedMaterials;
        foreach (Material m in mats) if (m != null && Says(m.name, SoftWords)) return Surface.Soft;
        if (Says(r.name, GlassWords)) return Surface.Glass;
        Material first = mats.Length > 0 ? mats[0] : null;
        if (first != null && (Says(first.name, GlassWords) || first.renderQueue > (int)RenderQueue.GeometryLast
            || first.HasProperty("_Surface") && first.GetFloat("_Surface") > .5f)) return Surface.Glass;
        return Surface.Hard;
    }

    static bool Says(string s, string[] words)
    {
        s = (s ?? "").ToLowerInvariant();
        foreach (string w in words) if (s.Contains(w)) return true;
        return false;
    }
    /// <summary>Dust is matte.</summary>
    public const float Smoothness = .10f;
    /// <summary>How far out along each face the coat lies, metres.</summary>
    public const float Push = .00012f;
    /// <summary>Drawn just after the device's own see-through parts (glass), just before its spots (GrimeSpot.Queue).</summary>
    public const int Queue = (int)RenderQueue.Transparent + 1;
    /// <summary>The coat's shader (Assets/Art/Grime/Resources/Grime/Dust coat.shader: in Resources so a build keeps it).</summary>
    public const string ShaderName = "Fixit Fidget/Dust coat";
    /// <summary>The three tiles in Resources (Tools/Blender/draw_grime_tiles.py draws the placeholders; his to replace).</summary>
    public const string DustResource = "Grime/Dust_Fine", LintResource = "Grime/Lint", GrimeResource = "Grime/Grime_Tint";

    // ---- the wipe ----

    /// <summary>At this share of its points still covered (or under) the coat is clean: it fades out and goes.</summary>
    public const float CleanAt = .05f;
    public const float FadeOutSeconds = .35f;
    /// <summary>A pass reaches this far along the contact's normal (metres): the front of an 8 mm phone, not its back.</summary>
    public const float StampHalfThickness = .004f;
    /// <summary>The bricks' voxels, metres (a part's longest side over 48, within these), at most this many a side.</summary>
    public const float VoxelMin = .002f, VoxelMax = .004f;
    public const int VoxelsMax = 64;
    /// <summary>Sample points per part (how much is left).</summary>
    public const int SamplePoints = 200;
    /// <summary>A brick is uploaded at most this often while it is rubbed (seconds).</summary>
    public const float UploadEvery = 1f / 30f;
    /// <summary>A coat is built a few parts a frame, within this many milliseconds.</summary>
    const float BuildBudgetMs = 2f;
    const float DirtCheckSeconds = .25f;

    sealed class Coat
    {
        public Renderer source;
        public MeshRenderer renderer;
        public DustCoat marker;
        public MaterialPropertyBlock block;
        public float scale;                  // metres per unit of the part's own frame
        // the brick (the part's frame): its min corner, its voxel (per axis), its counts, what's wiped (floats; bytes uploaded)
        public Texture3D brick;
        public Vector3 min, voxel;
        public int nx, ny, nz;
        public float[] wiped;
        public byte[] upload;
        public bool dirty;
        public float lastUploadAt = -1f;
        // the sample points (the part's frame) and how much dust each has lost (0..1)
        public Vector3[] points;
        public float[] taken;
        public int covered;                  // points still over half covered (kept up to date by the wipes)
        public bool approximate;             // the points lie on the mesh's box, not its triangles (an unreadable mesh)
        public Surface surface;              // what the part is made of: the coat's weights on it (Fix E2)
        // Call 3 (8 Nov 2026): which points the grade judges. A point faces up when its face looks along the device's own up
        // (the face it shows on the mat); it is in reach when a ray from above meets the device within StampHalfThickness of it
        // (measured once, in the close-up: null until then, every point facing up counting). A part counts when its dust reads
        // (glass or a soft body) and it isn't a strap trailing off the device.
        public bool[] facesUp, inReach;
        public bool judged;
    }

    readonly List<Coat> coats = new List<Coat>();

    /// <summary>The assets this device's coat owns (its wipe bricks), for the labs' census: dirt that has outlived its device is a
    /// leak; dirt a live device holds is not (9 Nov 2026: run 3's census read the thrift watch, alive in the café, as a leak).</summary>
    public void OwnedAssets(HashSet<UnityEngine.Object> into)
    {
        foreach (Coat c in coats) if (c != null && c.brick != null) into.Add(c.brick);
    }
    readonly List<Renderer> pending = new List<Renderer>();
    JobBase job;
    bool captured, gone, dirtSeen, fading;
    float nextDirtCheck, fadeFrom = -1f, nextPuffAt;
    bool heldPerfectBack;   // call 3: last frame's HoldsPerfect, for the regrade's edge
    bool wipedAll;          // 9 Nov 2026: WipeAll came before the coat was built (a lab's hand): a coat made later comes up wiped
    int quietChecks;
    // the device's box in its own frame (what the tiles gather toward), from its coatable parts at capture
    Bounds deviceBox;
    // The stroke under way (Fix E2: the dead zone), in the device's own frame, so the device budging or turning under the tool
    // is the tool's travel over it and a stroke's anchor stays on the device: where the last stamp ended (the anchor), the
    // contact last frame and its normal, the frame it was seen, the tool, and whether the stroke has stamped yet.
    Vector3 anchorLocal, lastLocal, lastNormalLocal;
    int lastContactFrame = -10;
    bool strokeLive, strokeStamped;
    ToolType strokeTool;

    static Material material, fallback;
    static bool materialLooked, fallbackInUse;
    static readonly List<DeviceGrime> live = new List<DeviceGrime>();
    static readonly List<Renderer> renderersBuffer = new List<Renderer>();
    static readonly List<GrimeSpot> spotsBuffer = new List<GrimeSpot>();
    static readonly List<Vector3> vertices = new List<Vector3>();
    static readonly List<int> triangles = new List<int>();
    static readonly List<Vector3> pointNormals = new List<Vector3>();
    static readonly List<float> areaBuffer = new List<float>();
    static readonly List<int> triBuffer = new List<int>();   // call 3: each sample point's face direction, while a part is made
    static readonly int WipeId = Shader.PropertyToID("_Wipe"), WipeMinId = Shader.PropertyToID("_WipeMin"), WipeScaleId = Shader.PropertyToID("_WipeScale"),
        ObjectScaleId = Shader.PropertyToID("_ObjectScale"), TileOffsetId = Shader.PropertyToID("_TileOffset"), DeviceUpId = Shader.PropertyToID("_DeviceUp"),
        DeviceMinId = Shader.PropertyToID("_DeviceMin"), DeviceSizeId = Shader.PropertyToID("_DeviceSize"), ToDeviceId = Shader.PropertyToID("_ToDevice"),
        FadeId = Shader.PropertyToID("_Fade"), BaseColorId = Shader.PropertyToID("_BaseColor"), WeightsId = Shader.PropertyToID("_Weights");

    /// <summary>Labs: every coat is left out of the frame (a photo with it and one without it, the difference its own).</summary>
    public static bool LabHidden;
    /// <summary>Wipes that took dust off any coat since the scene loaded (labs).</summary>
    public static int Wipes { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        LabHidden = false;
        Wipes = 0;
        Uploads = 0;
        LastWipeMs = WorstWipeMs = 0.0;
        live.Clear();
        materialLooked = false;
        fallbackInUse = false;
        material = null;
        fallback = null;
    }

    // ---------- the device's coat ----------

    /// <summary>The coat of <paramref name="device"/>, made if it has none (in Play only). A coat that went (wiped clean, or its
    /// fault had no dirt when it looked) wakes again: the device has dirt now.</summary>
    public static DeviceGrime Ensure(JobBase device)
    {
        if (device == null || !Application.isPlaying) return null;
        DeviceGrime g = device.GetComponent<DeviceGrime>();
        if (g == null) g = device.gameObject.AddComponent<DeviceGrime>();
        else if (g.gone) g.Revive();
        return g;
    }

    /// <summary>The coat of <paramref name="device"/>, or null.</summary>
    public static DeviceGrime Of(JobBase device) => device != null ? device.GetComponent<DeviceGrime>() : null;

    /// <summary>Every coat in the scene now (labs).</summary>
    public static IReadOnlyList<DeviceGrime> Live => live;

    /// <summary>
    /// ItemInspector's binding: the cloth or the brush pressed on <paramref name="device"/> this frame at <paramref name="world"/>,
    /// the surface's normal there <paramref name="normal"/>. The footprint sweeps from last frame's contact to this one's and
    /// takes the tool's share of the dust under it (nothing on the first frame of a stroke, nothing from a tool held still).
    /// Returns the share of the coat's points that lost dust this frame (0: nothing came off).
    /// </summary>
    public static float Wipe(JobBase device, Vector3 world, Vector3 normal, ToolType tool)
    {
        DeviceGrime g = Of(device);
        return g != null ? g.WipeAt(world, normal, tool) : 0f;
    }

    /// <summary>The labs' whole-coat hand: every point and every brick wiped clean at once (the coat then fades and goes).</summary>
    public static void WipeAll(JobBase device)
    {
        DeviceGrime g = Of(device);
        if (g == null || g.gone) return;
        if (g.FirstWipeAt < 0f) g.FirstWipeAt = Time.time;
        Wipes++;
        // 9 Nov 2026 (run 4's Bench 6, S4: the lab wiped the coat half a second after the close-up opened, before the coat had
        // captured and built, so the coat came up afterwards with its dust on and held Perfect back; the card's row stayed open):
        // a coat made from here on comes up wiped (Make), as the hand meant.
        g.wipedAll = true;
        foreach (Coat c in g.coats)
        {
            for (int i = 0; i < c.wiped.Length; i++) c.wiped[i] = 1f;
            for (int i = 0; i < c.taken.Length; i++) c.taken[i] = 1f;
            c.covered = 0;
            c.dirty = true;
        }
        g.coveredFrame = -1;
        g.shownFrame = -1;
    }

    // ---------- what the labs and the game read ----------

    /// <summary>The coat is on the device, built, and nothing has been wiped off it yet.</summary>
    public bool Whole => !gone && Built && coats.Count > 0 && FirstWipeAt < 0f;
    /// <summary>The coat is gone: wiped clean (faded out), or never needed (no dirt on the device).</summary>
    public bool Gone => gone;
    /// <summary>The coat is fading out (clean).</summary>
    public bool Fading => fading && !gone;
    /// <summary>Time.time of the first wipe that took dust off it (-1 before), and when the coat went (-1 while it is on).</summary>
    public float FirstWipeAt { get; private set; } = -1f;
    public float GoneAt { get; private set; } = -1f;
    /// <summary>Parts coated, parts still to coat, parts whose points lie on the mesh's box because the mesh can't be read
    /// (Fixit Fidget > Bench > Bench outline 1 makes them readable; the coat draws either way).</summary>
    public int Coats => coats.Count;
    public int Pending => pending.Count;
    public int Unreadable { get; private set; }
    /// <summary>Every part the coat will have is coated.</summary>
    public bool Built => captured && pending.Count == 0;
    /// <summary>Points sampled over all its parts (labs).</summary>
    public int Points { get { int n = 0; foreach (Coat c in coats) n += c.points.Length; return n; } }
    /// <summary>The coat can be drawn (its shader, or the fallback).</summary>
    public static bool CanDraw => Material != null;
    /// <summary>The shader the coat is drawn with ("" when none was found).</summary>
    public static string ShaderInUse => Material != null ? Material.shader.name : "";
    /// <summary>The coat's own shader didn't compile or wasn't found: URP's Particles/Lit stands in, fading as a whole (labs fail on it).</summary>
    public static bool FallbackInUse { get { Material m = Material; return m == null || fallbackInUse; } }
    /// <summary>The three tiles are the files (false: a stand-in drawn in code stands where a file is missing).</summary>
    public static bool TilesFromFiles => Dust != null && Lint != null && Grime != null && !Dust.name.Contains("stand-in") && !Lint.name.Contains("stand-in") && !Grime.name.Contains("stand-in");
    /// <summary>Uploads of bricks since the scene loaded (labs: at most 30 a second a part while rubbed).</summary>
    public static int Uploads { get; private set; }
    /// <summary>What the last frame of wiping cost on the CPU, and the worst since the scene loaded (milliseconds; labs).</summary>
    public static double LastWipeMs { get; private set; }
    public static double WorstWipeMs { get; private set; }
    static readonly System.Diagnostics.Stopwatch wipeWatch = new System.Diagnostics.Stopwatch();

    int coveredFrame = -1, shownFrame = -1;
    float coveredCache, dustLeftCache, shownLeftCache;
    int shownPoints, reachNext = -1;

    /// <summary>The share of the coat's points still under more than half their dust (1 whole, 0 gone): what "clean" is judged by.</summary>
    public float Covered
    {
        get
        {
            if (gone) return 0f;
            Measure();
            return coveredCache;
        }
    }

    /// <summary>The dust left on the coat, 1 whole .. 0 none: the mean over its points of what a tool hasn't taken (a pass
    /// that takes 40 % shows here at once; Covered moves only once a point is past half).</summary>
    public float DustLeft
    {
        get
        {
            if (gone) return 0f;
            Measure();
            return dustLeftCache;
        }
    }

    // ---------- call 3: Perfect needs the dust off (his decision, 8 Nov 2026) ----------
    //
    // The director's review of run 2 (§4): "'Fixed! · Perfect' lands on Grace's camera with every speck, lint hair and strap fleck
    // still on"; his answer: "Perfect needs it off". The repair is "Fixed!" when its faults are fixed, as before; the grade Perfect
    // also wants the dust mostly off (BenchRules.CoatPerfectAt, 15 % left), else the same finish is Good (JobBase.Grade), never
    // blocked. The dust judged is the dust a player sees and can reach: on the face the device shows on the mat (its points that
    // face the device's own up), where a brush can get to it from above (not under the lens, not down in the camera's well), on
    // the parts it reads on (glass and a soft body; a strap trailing off the device keeps its dust, Grace's "KEEP" strap; an
    // all-metal device's light film, the pocket watch's, is its look, never a reason to grade it down). Its cost: 9 brush passes
    // on the phone's glass, about 18 on Grace's camera's body and lens (Fix E3's report).

    /// <summary>Call 3: the dust left on the face the device shows, where a brush can reach it, on the parts the grade judges (1
    /// whole .. 0 none; 0 when nothing is judged: no coat, a coat gone, an all-metal device's film).</summary>
    public float ShownDustLeft
    {
        get
        {
            if (gone) return 0f;
            MeasureShown();
            return shownLeftCache;
        }
    }

    /// <summary>Call 3: the points the grade judges now (labs).</summary>
    public int ShownPoints { get { if (gone) return 0; MeasureShown(); return shownPoints; } }

    /// <summary>Call 3: the reach of every judged point has been measured (in the close-up, the device face up); until then every
    /// point facing up counts.</summary>
    public bool ReachMeasured => reachNext < 0 && coats.Exists(c => c.judged && c.inReach != null);

    /// <summary>Call 3: this coat holds Perfect back: built, on, and more than BenchRules.CoatPerfectAt of the judged dust left.</summary>
    public bool HoldsPerfect => !gone && captured && Built && coats.Count > 0 && ShownDustLeft > BenchRules.CoatPerfectAt;

    /// <summary>Call 3: the device's dust coat holds its Perfect back (false with no coat: in edit mode, a clean device, a coat
    /// wiped under the line).</summary>
    public static bool HoldsPerfectBack(JobBase device)
    {
        DeviceGrime g = Of(device);
        return g != null && g.HoldsPerfect;
    }

    /// <summary>Call 3: the device wears a coat the grade judges at all (its dust on glass or a soft body): the card's dust row
    /// shows for it (BenchCards, a request).</summary>
    public static bool JudgesPerfect(JobBase device)
    {
        DeviceGrime g = Of(device);
        return g != null && !g.gone && g.Built && g.coats.Exists(c => c.judged);
    }

    void MeasureShown()
    {
        if (shownFrame == Time.frameCount) return;
        int n = 0;
        float left = 0f;
        foreach (Coat c in coats)
        {
            if (!c.judged || c.facesUp == null) continue;
            for (int i = 0; i < c.points.Length; i++)
            {
                if (!c.facesUp[i] || c.inReach != null && !c.inReach[i]) continue;
                n++;
                left += 1f - c.taken[i];
            }
        }
        shownPoints = n;
        shownLeftCache = n > 0 ? left / n : 0f;
        shownFrame = Time.frameCount;
    }

    // Which judged points a brush can reach (call 3): a ray from above, along the device's own up, meets the device's own solid
    // (not a spot's slab) within StampHalfThickness of the point, as the wipe's own contact is the pointer's physics ray meeting
    // the device (ItemInspector.OnTheDevice). Measured once, while the device lies face up in the bench's close-up (its colliders
    // are the bench's then), ReachChunk points a frame; a point whose ray meets nothing of the device counts (it is never easier).
    const int ReachChunk = 160;
    static readonly RaycastHit[] reachHits = new RaycastHit[16];

    void UpdateReach()
    {
        if (reachNext < 0 || !Built || coats.Count == 0) return;
        ItemInspector inspector = ItemInspector.Instance;
        if (inspector == null || job == null || inspector.FocusedItem != job || Vector3.Dot(transform.up, Vector3.up) < .85f) return;
        Vector3 up = transform.up;
        int done = 0, k = 0;
        foreach (Coat c in coats)
        {
            if (!c.judged || c.source == null) { k += c.points.Length; continue; }
            if (c.inReach == null) c.inReach = new bool[c.points.Length];
            Matrix4x4 m = c.source.localToWorldMatrix;
            for (int i = 0; i < c.points.Length; i++, k++)
            {
                if (k < reachNext) continue;
                if (done >= ReachChunk) { reachNext = k; return; }
                done++;
                if (!c.facesUp[i]) continue;
                Vector3 p = m.MultiplyPoint3x4(c.points[i]);
                int count = Physics.RaycastNonAlloc(p + up * .3f, -up, reachHits, .31f, ~0, QueryTriggerInteraction.Ignore);
                float nearest = float.PositiveInfinity;
                for (int h = 0; h < count; h++)
                {
                    Collider col = reachHits[h].collider;
                    if (col == null || !col.transform.IsChildOf(transform) || col.GetComponentInParent<GrimeSpot>() != null) continue;
                    nearest = Mathf.Min(nearest, Vector3.Dot(reachHits[h].point - p, up));
                }
                c.inReach[i] = float.IsPositiveInfinity(nearest) || nearest < StampHalfThickness;
            }
        }
        reachNext = -1;
        shownFrame = -1;
    }

    static readonly string[] TrailingWords = { "strap", "loop", "lanyard", "cord" };

    void Measure()
    {
        if (coveredFrame == Time.frameCount) return;
        int n = 0, k = 0;
        float taken = 0f;
        foreach (Coat c in coats)
        {
            n += c.points.Length;
            k += c.covered;
            for (int i = 0; i < c.taken.Length; i++) taken += c.taken[i];
        }
        coveredCache = n > 0 ? k / (float)n : 0f;
        dustLeftCache = n > 0 ? 1f - taken / n : 0f;
        coveredFrame = Time.frameCount;
    }

    /// <summary>
    /// Labs: the dust left (the mean of 1 - taken, 1 whole .. 0 none) on the points within (<paramref name="inside"/>) or beyond
    /// (<paramref name="inside"/> false: past 1.5 x the radius) a strip of radius <paramref name="radius"/> round the world
    /// segment a-b, in the slab StampHalfThickness either side of <paramref name="normal"/>'s plane through a (the face the
    /// tool was on); the strip's two ends (the footprint's round caps, where a pass is by nature partial) are left out of
    /// "inside": <paramref name="ends"/> metres at each end (Fix E2: the dirt lab passes the tool's whole radius, so every point it
    /// judges had the pass's full chord), or 8 % of the segment when it is negative (as before). <paramref name="counted"/> says
    /// how many points were judged.
    /// </summary>
    public float DustLeftAlong(Vector3 a, Vector3 b, Vector3 normal, float radius, bool inside, out int counted, float ends = -1f)
    {
        counted = 0;
        float left = 0f;
        normal = normal.sqrMagnitude > 1e-8f ? normal.normalized : Vector3.up;
        float length = Vector3.Distance(a, b);
        float cap = ends >= 0f ? Mathf.Clamp01(length > 1e-6f ? ends / length : 1f) : .08f;
        foreach (Coat c in coats)
        {
            if (c.source == null) continue;
            Matrix4x4 m = c.source.localToWorldMatrix;
            for (int i = 0; i < c.points.Length; i++)
            {
                Vector3 p = m.MultiplyPoint3x4(c.points[i]);
                if (Mathf.Abs(Vector3.Dot(p - a, normal)) > StampHalfThickness) continue;   // not the face the tool was on
                float d = BenchRules.SegmentDistance(p.x, p.y, p.z, a.x, a.y, a.z, b.x, b.y, b.z, out float along);
                bool within = d <= radius && along >= cap && along <= 1f - cap, beyond = d >= radius * 1.5f;
                if (inside ? !within : !beyond) continue;
                counted++;
                left += 1f - c.taken[i];
            }
        }
        return counted > 0 ? left / counted : 0f;
    }

    /// <summary>Labs: the coat's child renderers, each with the part it lies on.</summary>
    public void GetCoats(List<Renderer> coatRenderers, List<Renderer> sources)
    {
        coatRenderers.Clear();
        sources.Clear();
        foreach (Coat c in coats) { coatRenderers.Add(c.renderer); sources.Add(c.source); }
    }

    // ---------- the frame ----------

    void Awake() => job = GetComponent<JobBase>();
    void OnEnable() { if (!live.Contains(this)) live.Add(this); }
    void OnDisable() => live.Remove(this);
    void OnDestroy() => Free();

    void Revive()
    {
        gone = false;
        wipedAll = false;   // 9 Nov 2026: new dirt on a device whose coat had gone: a hand's old WipeAll doesn't reach it
        fading = false;
        fadeFrom = -1f;
        GoneAt = -1f;
        FirstWipeAt = -1f;
        captured = false;
        dirtSeen = false;
        quietChecks = 0;
        nextDirtCheck = 0f;
        Unreadable = 0;
        strokeLive = false;
        strokeStamped = false;
        Free();
    }

    void LateUpdate()
    {
        if (gone) return;
        if (job == null) job = GetComponent<JobBase>();
        float now = Time.time;
        if (!captured && now >= nextDirtCheck)
        {
            nextDirtCheck = now + DirtCheckSeconds;
            dirtSeen = HasDirt();
            // No dirt on it (its fault switched every spot off, or a hand cleaned them all before it looked): no coat.
            if (dirtSeen) { quietChecks = 0; Capture(); }
            else if (++quietChecks >= 2) { Finish(); return; }
        }
        if (!captured) return;
        if (pending.Count > 0) Build();
        UpdateReach();   // call 3: once, in the close-up, a chunk a frame
        // Call 3 (9 Nov 2026): the dust wiped under the line AFTER "Fixed! · Good" (run 3's photo 16: a spotless camera under a
        // "Good" stamp): the grade is Perfect now (JobBase.Grade reads HoldsPerfect live), so the stamp comes down again as Perfect.
        bool holds = HoldsPerfect;
        if (heldPerfectBack && !holds && job != null && job.IsFinished && job.FaultGrade == JobGrade.Perfect) Juice.Regraded(job);
        heldPerfectBack = holds;
        // The tool lifted (no contact for more than two frames: a stroke survives one missed frame, as it always did): its last
        // sliver, then it closes (the dead zone, WipeAt).
        if (strokeLive && Time.frameCount - lastContactFrame > 2) EndStroke();
        float fade = 1f;
        if (fading)
        {
            fade = 1f - Mathf.Clamp01((now - fadeFrom) / FadeOutSeconds);
            if (fade <= 0f) { Finish(); return; }
        }
        else if (Built && coats.Count > 0 && FirstWipeAt >= 0f && Covered <= CleanAt)
        {
            fading = true;
            fadeFrom = now;
        }
        bool fb = FallbackInUse;
        float unscaled = Time.unscaledTime;
        for (int i = 0; i < coats.Count; i++)
        {
            Coat c = coats[i];
            if (c.source == null || c.renderer == null) { coats.RemoveAt(i--); continue; }
            // What hides the part hides the coat (PlayerCarry in the close-up, a lab's hidden frame); it never moves anything.
            c.renderer.enabled = c.source.enabled;
            c.renderer.forceRenderingOff = c.source.forceRenderingOff || LabHidden;
            bool blockChanged = false;
            if (c.dirty && unscaled - c.lastUploadAt >= UploadEvery)
            {
                UploadBrick(c);
                c.lastUploadAt = unscaled;
                c.dirty = false;
                Uploads++;
            }
            if (fading || fb)
            {
                // The fallback has no brick: the whole coat thins by what's left (and both fade out at the end).
                float a = fade * (fb ? Mathf.Clamp01(Covered / Mathf.Max(CleanAt, .5f)) : 1f);
                if (fb) c.block.SetColor(BaseColorId, new Color(DustTint.r, DustTint.g, DustTint.b, Coverage * a));
                else c.block.SetFloat(FadeId, a);
                blockChanged = true;
            }
            if (blockChanged) c.renderer.SetPropertyBlock(c.block);
        }
    }

    // A spot of this device's dirt is awake and not clean.
    bool HasDirt()
    {
        GetComponentsInChildren(false, spotsBuffer);
        bool any = false;
        foreach (GrimeSpot s in spotsBuffer) if (s != null && !s.IsClean) { any = true; break; }
        spotsBuffer.Clear();
        return any;
    }

    // ---------- the coat, made ----------

    void Capture()
    {
        captured = true;
        pending.Clear();
        GetComponentsInChildren(false, renderersBuffer);
        bool boxed = false;
        foreach (Renderer r in renderersBuffer)
        {
            if (!Coatable(r)) continue;
            pending.Add(r);
            // the device's box in its own frame, from every coatable part, bare ones too (the tiles gather toward its edges and
            // corners: the seam along the frame is the glass's edge beside the rail)
            MeshFilter f = r.GetComponent<MeshFilter>();
            Bounds b = f.sharedMesh.bounds;
            Matrix4x4 m = transform.worldToLocalMatrix * r.localToWorldMatrix;
            for (int i = 0; i < 8; i++)
            {
                Vector3 corner = new Vector3((i & 1) == 0 ? b.min.x : b.max.x, (i & 2) == 0 ? b.min.y : b.max.y, (i & 4) == 0 ? b.min.z : b.max.z);
                Vector3 p = m.MultiplyPoint3x4(corner);
                if (!boxed) { deviceBox = new Bounds(p, Vector3.zero); boxed = true; } else deviceBox.Encapsulate(p);
            }
        }
        renderersBuffer.Clear();
        if (!boxed) deviceBox = new Bounds(Vector3.zero, Vector3.one * .1f);
        // Fix E3: only the parts that wear dust get a coat (a hard part beside glass or leather wears nothing: the rail).
        DustBearing(pending);
        reachNext = 0;   // call 3: the judged points' reach is measured in the close-up, from the first
        // Nothing to coat yet (its parts hidden: carried while the close-up is up): looked at again with the next dirt check.
        if (pending.Count == 0) captured = false;
    }

    /// <summary>What the coat lies on: the device's own meshes, switched on, drawn; not a spot's patch, the job's tag, a fresh
    /// part (new and clean), the circuit board, an outline's hull, a text, or a coat.</summary>
    public static bool Coatable(Renderer r)
    {
        if (!(r is MeshRenderer) || !r.enabled || r.shadowCastingMode == ShadowCastingMode.ShadowsOnly) return false;
        if (r.GetComponent<DustCoat>() != null || r.GetComponent<BenchOutlineHull>() != null || r.GetComponent<TMPro.TMP_Text>() != null) return false;
        if (r.GetComponentInParent<GrimeSpot>(true) != null || r.GetComponentInParent<JobMarker>(true) != null) return false;
        if (r.GetComponentInParent<LoosePart>(true) != null || r.GetComponentInParent<CircuitPuzzle>(true) != null) return false;
        MeshFilter f = r.GetComponent<MeshFilter>();
        return f != null && f.sharedMesh != null;
    }

    // A few parts a frame (2 ms at most), so a device landing on the tray costs no hitch.
    void Build()
    {
        float until = Time.realtimeSinceStartup + BuildBudgetMs / 1000f;
        while (pending.Count > 0)
        {
            Renderer r = pending[pending.Count - 1];
            pending.RemoveAt(pending.Count - 1);
            Coat c = Make(r);
            if (c != null)
            {
                if (wipedAll)
                {
                    // WipeAll came before this coat existed (above): it is wiped as it is made.
                    for (int i = 0; i < c.wiped.Length; i++) c.wiped[i] = 1f;
                    for (int i = 0; i < c.taken.Length; i++) c.taken[i] = 1f;
                    c.covered = 0;
                    c.dirty = true;
                }
                coats.Add(c);
            }
            if (Time.realtimeSinceStartup >= until) break;
        }
    }

    Coat Make(Renderer r)
    {
        if (r == null) return null;
        MeshFilter filter = r.GetComponent<MeshFilter>();
        Mesh mesh = filter != null ? filter.sharedMesh : null;
        if (mesh == null) return null;
        Material mat = Material;
        if (mat == null) return null;
        Vector3 s = r.transform.lossyScale;
        float scale = Mathf.Max(1e-5f, (Mathf.Abs(s.x) + Mathf.Abs(s.y) + Mathf.Abs(s.z)) / 3f);   // its units in metres
        // A device carried from above is drawn up to 7x its size (PlayerCarry.overheadLength): the part's units in REAL metres
        // are what the tiles and the footprints need, so the carry's factor comes off (its real size as it was picked up).
        PlayerCarry hands = PlayerCarry.Current;
        if (hands != null && job != null && hands.Contains(job))
        {
            Vector3 real = hands.CarriedSize(job);
            float realLongest = Mathf.Max(real.x, Mathf.Max(real.y, real.z));
            if (realLongest > 1e-5f && DeviceBounds.TryGet(gameObject, out Bounds now))
            {
                float nowLongest = Mathf.Max(now.size.x, Mathf.Max(now.size.y, now.size.z));
                scale /= Mathf.Max(1f, nowLongest / realLongest);
            }
        }
        var coat = new Coat { source = r, scale = scale };

        // The child renderer: the part's mesh again, in the dust material, moving with the part by construction.
        var go = new GameObject("Dust coat") { hideFlags = HideFlags.DontSave, layer = r.gameObject.layer };
        go.transform.SetParent(r.transform, false);
        go.transform.localPosition = Vector3.zero;
        go.transform.localRotation = Quaternion.identity;
        go.transform.localScale = Vector3.one;
        coat.marker = go.AddComponent<DustCoat>();
        coat.marker.Source = r;
        coat.marker.Owner = this;
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        var mr = go.AddComponent<MeshRenderer>();
        int subMeshes = Mathf.Max(1, mesh.subMeshCount);
        var materials = new Material[subMeshes];
        for (int i = 0; i < subMeshes; i++) materials[i] = mat;
        mr.sharedMaterials = materials;
        mr.shadowCastingMode = ShadowCastingMode.Off;
        mr.receiveShadows = true;
        mr.lightProbeUsage = r.lightProbeUsage;
        mr.reflectionProbeUsage = ReflectionProbeUsage.Off;
        mr.motionVectorGenerationMode = MotionVectorGenerationMode.Object;
        coat.renderer = mr;

        // The brick over the part's box (a voxel of margin: only the part's own surface is ever sampled), 2-4 mm voxels, at most
        // 64 a side: the phone's glass (62.8 x 132.8 mm, 2.8 mm voxels) is about 25 x 50 x 3 voxels, a screw 2 x 2 x 2.
        Bounds b = mesh.bounds;
        float longest = Mathf.Max(b.size.x, Mathf.Max(b.size.y, b.size.z)) * scale;
        float voxelMetres = Mathf.Clamp(longest / 48f, VoxelMin, VoxelMax);
        float v = voxelMetres / scale;
        float pad = v;
        Vector3 min = b.min - Vector3.one * pad, size = b.size + Vector3.one * (2f * pad);
        coat.nx = Mathf.Clamp(Mathf.CeilToInt(size.x / v), 2, VoxelsMax);
        coat.ny = Mathf.Clamp(Mathf.CeilToInt(size.y / v), 2, VoxelsMax);
        coat.nz = Mathf.Clamp(Mathf.CeilToInt(size.z / v), 2, VoxelsMax);
        coat.voxel = new Vector3(size.x / coat.nx, size.y / coat.ny, size.z / coat.nz);
        coat.min = min;
        coat.wiped = new float[coat.nx * coat.ny * coat.nz];
        coat.upload = new byte[coat.wiped.Length];
        coat.brick = new Texture3D(coat.nx, coat.ny, coat.nz, TextureFormat.R8, false)
        {
            name = r.name + " (wipe brick)", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, hideFlags = HideFlags.HideAndDontSave
        };
        coat.brick.SetPixelData(coat.upload, 0);
        coat.brick.Apply(false, false);

        // The sample points: stratified over the triangles by area (a readable mesh), else over the box's faces.
        pointNormals.Clear();
        if (mesh.isReadable) SamplePointsOnTriangles(mesh, coat);
        else { SamplePointsOnBox(b, coat); coat.approximate = true; Unreadable++; }
        coat.taken = new float[coat.points.Length];
        coat.covered = coat.points.Length;
        // Call 3: which points face the device's own up (the face it shows on the mat), and whether the part counts for the grade
        // (its dust reads: glass or a soft body, not a strap trailing off it, nor an all-metal device's film).
        Vector3 deviceUp = r.transform.InverseTransformDirection(transform.up).normalized;
        coat.facesUp = new bool[coat.points.Length];
        for (int i = 0; i < coat.points.Length && i < pointNormals.Count; i++) coat.facesUp[i] = Vector3.Dot(pointNormals[i], deviceUp) > BenchRules.CoatFacesUp;
        pointNormals.Clear();
        Surface made = SurfaceOf(r);
        coat.judged = made != Surface.Hard && !Says(r.name, TrailingWords);

        // What the shader needs of this part: its brick, its scale, its own tile offset, the device's up and box in its frame.
        var block = new MaterialPropertyBlock();
        var rng = new System.Random(r.GetEntityId().GetHashCode());   // Unity 6.5: GetInstanceID is an error now
        block.SetTexture(WipeId, coat.brick);
        block.SetVector(WipeMinId, new Vector4(min.x, min.y, min.z, 0f));
        block.SetVector(WipeScaleId, new Vector4(1f / size.x, 1f / size.y, 1f / size.z, 0f));
        block.SetFloat(ObjectScaleId, scale);
        block.SetVector(TileOffsetId, new Vector4((float)rng.NextDouble(), (float)rng.NextDouble(), 0f, 0f));
        Vector3 up = r.transform.InverseTransformDirection(transform.up);
        block.SetVector(DeviceUpId, new Vector4(up.x, up.y, up.z, 0f));
        block.SetVector(DeviceMinId, new Vector4(deviceBox.min.x, deviceBox.min.y, deviceBox.min.z, 0f));
        block.SetVector(DeviceSizeId, new Vector4(Mathf.Max(deviceBox.size.x, 1e-4f), Mathf.Max(deviceBox.size.y, 1e-4f), Mathf.Max(deviceBox.size.z, 1e-4f), 0f));
        block.SetMatrix(ToDeviceId, transform.worldToLocalMatrix * r.localToWorldMatrix);
        block.SetFloat(FadeId, 1f);
        // What the part is made of sets the coat's weights on it (Fix E2: glass a sprinkle, a hard body a light film, leather the
        // attic dust); the fallback, which has one colour, takes the film's share of it.
        coat.surface = SurfaceOf(r);
        Vector4 weights = WeightsOf(coat.surface);
        block.SetVector(WeightsId, weights);
        if (fallbackInUse) block.SetColor(BaseColorId, new Color(DustTint.r, DustTint.g, DustTint.b, Coverage * Mathf.Max(weights.x, .2f)));
        mr.SetPropertyBlock(block);
        coat.block = block;
        return coat;
    }

    /// <summary>Labs: each coated part and what it was taken to be made of ("Glass: glass, Body: hard, ...").</summary>
    public string Surfaces()
    {
        var parts = new List<string>();
        foreach (Coat c in coats) if (c.source != null) parts.Add($"{c.source.name}: {c.surface.ToString().ToLowerInvariant()}");
        return string.Join(", ", parts);
    }

    /// <summary>Labs: what the coat on <paramref name="part"/> was taken to be made of (Hard when it has no coat).</summary>
    public Surface SurfaceOfCoated(Renderer part)
    {
        foreach (Coat c in coats) if (c.source == part) return c.surface;
        return Surface.Hard;
    }

    // Stratified over the triangles by area: a point for each of SamplePoints equal shares of the area, placed in its triangle
    // by a low-discrepancy pair (no clumps, no gaps), in the part's own units.
    static void SamplePointsOnTriangles(Mesh mesh, Coat coat)
    {
        mesh.GetVertices(vertices);
        // Fix E3 (the production audit): the build's lists are kept and reused (they were made new for every part of every dirty
        // device: a camera's body is thousands of triangles of garbage at each arrival).
        List<float> areas = areaBuffer;
        List<int> tris = triBuffer;
        areas.Clear();
        tris.Clear();
        float total = 0f;
        for (int sub = 0; sub < mesh.subMeshCount; sub++)
        {
            if (mesh.GetTopology(sub) != MeshTopology.Triangles) continue;
            mesh.GetTriangles(triangles, sub);
            for (int t = 0; t + 2 < triangles.Count; t += 3)
            {
                int a = triangles[t], b = triangles[t + 1], c = triangles[t + 2];
                if (a >= vertices.Count || b >= vertices.Count || c >= vertices.Count) continue;
                float area = Vector3.Cross(vertices[b] - vertices[a], vertices[c] - vertices[a]).magnitude * .5f;
                if (!(area > 0f)) continue;
                tris.Add(a); tris.Add(b); tris.Add(c);
                total += area;
                areas.Add(total);
            }
        }
        int n = Mathf.Min(SamplePoints, Mathf.Max(1, areas.Count * 4));
        if (areas.Count == 0 || !(total > 0f)) { SamplePointsOnBox(mesh.bounds, coat); return; }
        coat.points = new Vector3[n];
        int k = 0;
        for (int i = 0; i < n; i++)
        {
            float target = (i + .5f) / n * total;
            while (k < areas.Count - 1 && areas[k] < target) k++;
            Vector3 a = vertices[tris[k * 3]], b = vertices[tris[k * 3 + 1]], c = vertices[tris[k * 3 + 2]];
            float u = Frac(i * .6180339887f + .11f), v = Frac(i * .4142135624f + .37f);
            float su = Mathf.Sqrt(u);
            coat.points[i] = a * (1f - su) + b * (su * (1f - v)) + c * (su * v);
            pointNormals.Add(Vector3.Cross(b - a, c - a).normalized);   // call 3: which way its face looks (the winding's outward)
        }
        vertices.Clear();
        triangles.Clear();
    }

    static float Frac(float x) => x - Mathf.Floor(x);

    // A mesh that can't be read: its points lie on its box's six faces (Bench outline 1 makes the devices readable).
    static void SamplePointsOnBox(Bounds b, Coat coat)
    {
        int per = SamplePoints / 6;
        coat.points = new Vector3[per * 6];
        int k = 0;
        for (int face = 0; face < 6; face++)
            for (int i = 0; i < per; i++)
            {
                float u = Frac(i * .6180339887f + .05f), v = Frac(i * .4142135624f + .29f);
                Vector3 p = b.min;
                int axis = face / 2;
                bool high = (face & 1) == 1;
                for (int ax = 0; ax < 3; ax++)
                {
                    if (ax == axis) p[ax] = high ? b.max[ax] : b.min[ax];
                    else p[ax] = b.min[ax] + b.size[ax] * (ax == (axis + 1) % 3 ? u : v);
                }
                coat.points[k++] = p;
                Vector3 normal = Vector3.zero;
                normal[axis] = high ? 1f : -1f;
                pointNormals.Add(normal);   // call 3: the box face's own direction
            }
    }

    void UploadBrick(Coat c)
    {
        float[] w = c.wiped;
        byte[] u = c.upload;
        for (int i = 0; i < w.Length; i++) u[i] = (byte)(Mathf.Clamp01(w[i]) * 255f + .5f);
        c.brick.SetPixelData(u, 0);
        c.brick.Apply(false, false);
    }

    // ---------- the wipe ----------

    // THE DEAD ZONE (Fix E2, 8 Nov 2026; run 1: "the cloth held still on the device two seconds", 100 % -> 98.4 %; Bench 3,
    // 98.6 -> 97.8 %). Until now every frame stamped a capsule from last frame's contact to this one's, so a contact that twitched
    // a fraction of a millimetre (a mouse's tremor, a hop between the glass and a spot's plane 0.3 mm above it, a pose re-derived
    // a hair differently) earned its share every frame, with nothing moving the eye could see. Now the stroke keeps an ANCHOR,
    // where its last stamp ended: nothing is stamped until the contact is BenchRules.CoatDeadZone (1 mm) from it ALONG THE SURFACE,
    // and then the whole way from the anchor is stamped at once (accumulated, never dropped: a slow stroke keeps its full share,
    // and chord shares add up exactly along a straight path). The stroke's last sliver is stamped when it ends if it is
    // CoatMinSegment (0.3 mm) or more and the stroke stamped before (EndStroke): a tool that never moved a millimetre takes
    // nothing. (What run 1's two "still" holds actually were is the labs': each was a pad held still within reach of a spot,
    // which RUBS IN PLACE by design, the tool's tip orbiting 5-6 mm, ItemInspector.Rub; the dirt lab and Bench 3 now hold still
    // where nothing is in reach, and let go before they wait. Fix E2's report has the numbers.)
    float WipeAt(Vector3 world, Vector3 normal, ToolType tool)
    {
        if (gone || !captured || coats.Count == 0) return 0f;
        int frame = Time.frameCount;
        if (frame == lastContactFrame) return 0f;
        if (normal.sqrMagnitude < 1e-8f) normal = Vector3.up;
        normal.Normalize();
        Transform me = transform;
        Vector3 local = me.InverseTransformPoint(world);
        bool goingOn = strokeLive && strokeTool == tool && frame - lastContactFrame <= 2
                       && (world - me.TransformPoint(lastLocal)).sqrMagnitude < .0025f;   // a jump across the bench is not a stroke
        if (!goingOn)
        {
            EndStroke();   // the stroke before (a gap, a jump, another tool): its last sliver, if it moved
            strokeLive = true;
            strokeStamped = false;
            strokeTool = tool;
            anchorLocal = local;
            lastLocal = local;
            lastNormalLocal = me.InverseTransformDirection(normal);
            lastContactFrame = frame;
            return 0f;
        }
        lastContactFrame = frame;
        lastLocal = local;
        lastNormalLocal = me.InverseTransformDirection(normal);
        Vector3 anchor = me.TransformPoint(anchorLocal);
        Vector3 move = world - anchor;
        if (!BenchRules.StampNow(BenchRules.AlongSurface(move.x, move.y, move.z, normal.x, normal.y, normal.z), false, strokeStamped)) return 0f;
        float took = StampSegment(anchor, world, normal, tool);
        anchorLocal = local;
        strokeStamped = true;
        return took;
    }

    // The stroke is over (the tool lifted: no contact for more than two frames, LateUpdate; or a new stroke began): the way from
    // the anchor to its last contact is stamped if it is CoatMinSegment or more and the stroke stamped before, then it closes.
    void EndStroke()
    {
        if (!strokeLive) return;
        strokeLive = false;
        if (gone || !captured || coats.Count == 0) return;
        Transform me = transform;
        Vector3 anchor = me.TransformPoint(anchorLocal), last = me.TransformPoint(lastLocal);
        Vector3 normal = me.TransformDirection(lastNormalLocal);
        if (normal.sqrMagnitude < 1e-8f) normal = Vector3.up;
        normal.Normalize();
        Vector3 move = last - anchor;
        if (!BenchRules.StampNow(BenchRules.AlongSurface(move.x, move.y, move.z, normal.x, normal.y, normal.z), true, strokeStamped)) return;
        StampSegment(anchor, last, normal, strokeTool);
        anchorLocal = lastLocal;
    }

    // One stamp: the footprint's pass from `from` to `to` (world) on every coat it reaches, the segment laid in the surface's plane
    // at `from` (its part along the normal taken out, so a hop in depth adds no length to the pass). Returns the share of the
    // coat's points that lost dust.
    float StampSegment(Vector3 from, Vector3 to, Vector3 normal, ToolType tool)
    {
        Vector3 world = to - normal * Vector3.Dot(to - from, normal);
        bool cloth = tool == ToolType.Cloth;
        float radius = cloth ? BenchRules.CoatClothRadius : BenchRules.CoatBrushRadius;
        float share = cloth ? BenchRules.CoatClothShare : BenchRules.CoatBrushShare;
        if ((world - from).sqrMagnitude < 1e-10f) return 0f;
        float took = 0f;
        int points = 0;
        wipeWatch.Restart();
        for (int i = 0; i < coats.Count; i++)
        {
            Coat c = coats[i];
            if (c.source == null) continue;
            Bounds wb = c.source.bounds;
            wb.Expand(radius * 2f);
            if (!wb.Contains(from) && !wb.Contains(world) && !wb.IntersectRay(new Ray(from, world - from))) continue;
            took += Stamp(c, from, world, normal, radius, share);
            points += c.points.Length;
        }
        wipeWatch.Stop();
        LastWipeMs = wipeWatch.Elapsed.TotalMilliseconds;
        if (LastWipeMs > WorstWipeMs) WorstWipeMs = LastWipeMs;
        if (took > 0f)
        {
            if (FirstWipeAt < 0f) FirstWipeAt = Time.time;
            Wipes++;
            coveredFrame = -1;
            shownFrame = -1;
            // Dust puffs off the brush where it lifts some (its own cue is the rub loop: BenchFeel; no new sound).
            if (!cloth && Time.time >= nextPuffAt) { Juice.Dust(world); nextPuffAt = Time.time + .09f; }
        }
        return points > 0 ? took / points : 0f;
    }

    // One pass of the footprint (a capsule from a to b, world) into a part's brick and its points, in the part's own frame:
    // each voxel and point within the radius and StampHalfThickness of the contact's plane loses share x falloff x its chord
    // share of this segment (BenchRules: summed over a straight path's frames that is exactly one pass). Returns how much the
    // points lost (each capped at 1).
    float Stamp(Coat c, Vector3 aWorld, Vector3 bWorld, Vector3 normalWorld, float radiusMetres, float share)
    {
        Transform t = c.source.transform;
        Vector3 a = t.InverseTransformPoint(aWorld), b = t.InverseTransformPoint(bWorld);
        Vector3 n = t.InverseTransformDirection(normalWorld);
        if (n.sqrMagnitude < 1e-10f) n = Vector3.up;
        n.Normalize();
        float r = radiusMetres / c.scale, halfT = StampHalfThickness / c.scale;
        Vector3 ab = b - a;
        float len = ab.magnitude;
        if (len < 1e-7f) return 0f;
        Vector3 dir = ab / len;
        float lost = 0f;
        // the points
        for (int i = 0; i < c.points.Length; i++)
        {
            float w = Weight(c.points[i], a, dir, len, n, r, halfT) * share;
            if (w <= 0f) continue;
            float before = c.taken[i], after = Mathf.Min(1f, before + w);
            if (after == before) continue;
            c.taken[i] = after;
            lost += after - before;
            if (before < .5f && after >= .5f) c.covered--;
        }
        // the brick, over the capsule's box
        Vector3 lo = Vector3.Min(a, b) - Vector3.one * r, hi = Vector3.Max(a, b) + Vector3.one * r;
        int x0 = Mathf.Clamp(Mathf.FloorToInt((lo.x - c.min.x) / c.voxel.x), 0, c.nx - 1), x1 = Mathf.Clamp(Mathf.CeilToInt((hi.x - c.min.x) / c.voxel.x), 0, c.nx - 1);
        int y0 = Mathf.Clamp(Mathf.FloorToInt((lo.y - c.min.y) / c.voxel.y), 0, c.ny - 1), y1 = Mathf.Clamp(Mathf.CeilToInt((hi.y - c.min.y) / c.voxel.y), 0, c.ny - 1);
        int z0 = Mathf.Clamp(Mathf.FloorToInt((lo.z - c.min.z) / c.voxel.z), 0, c.nz - 1), z1 = Mathf.Clamp(Mathf.CeilToInt((hi.z - c.min.z) / c.voxel.z), 0, c.nz - 1);
        bool any = false;
        for (int z = z0; z <= z1; z++)
            for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                {
                    Vector3 p = new Vector3(c.min.x + (x + .5f) * c.voxel.x, c.min.y + (y + .5f) * c.voxel.y, c.min.z + (z + .5f) * c.voxel.z);
                    float w = Weight(p, a, dir, len, n, r, halfT) * share;
                    if (w <= 0f) continue;
                    int k = (z * c.ny + y) * c.nx + x;
                    c.wiped[k] = Mathf.Min(1f, c.wiped[k] + w);
                    any = true;
                }
        if (any) c.dirty = true;
        return lost;
    }

    // The pass's weight at a point: its chord share of this segment inside the footprint's circle (in the contact's plane),
    // the footprint's falloff, and a soft cut along the normal (the far face of a thin part is out of reach).
    static float Weight(Vector3 p, Vector3 a, Vector3 dir, float len, Vector3 n, float r, float halfT)
    {
        Vector3 rel = p - a;
        float dn = Vector3.Dot(rel, n);
        float adn = Mathf.Abs(dn);
        if (adn >= halfT) return 0f;
        Vector3 inPlane = rel - n * dn;
        float along = Vector3.Dot(inPlane, dir);
        float d = (inPlane - dir * along).magnitude;
        if (d >= r) return 0f;
        float share = BenchRules.ChordShare(along, d, r, len);
        if (share <= 0f) return 0f;
        float thin = adn <= halfT * .5f ? 1f : 1f - (adn - halfT * .5f) / (halfT * .5f);
        return BenchRules.Falloff(d, r) * share * thin;
    }

    // ---------- clean, and gone ----------

    void Finish()
    {
        gone = true;
        fading = false;
        GoneAt = Time.time;
        Free();
    }

    void Free()
    {
        foreach (Coat c in coats)
        {
            if (c.brick != null) Destroy(c.brick);
            if (c.marker != null && c.marker.gameObject != null) Destroy(c.marker.gameObject);
        }
        coats.Clear();
        pending.Clear();
        coveredFrame = -1;
        shownFrame = -1;
        reachNext = -1;
    }

    // ---------- the material ----------

    static Material Material
    {
        get
        {
            if (material != null || materialLooked) return material;
            materialLooked = true;
            Shader shader = Shader.Find(ShaderName);
            if (shader != null && shader.isSupported)
            {
                var m = new Material(shader) { name = "Dust coat (runtime)", hideFlags = HideFlags.HideAndDontSave };
                m.SetTexture("_DustTex", Dust);
                m.SetTexture("_LintTex", Lint);
                m.SetTexture("_GrimeTex", Grime);
                m.SetColor("_SpeckTint", SpeckTint);
                m.SetColor("_FilmTint", FilmTint);
                m.SetFloat("_Smoothness", Smoothness);
                m.SetFloat("_Push", Push);
                m.renderQueue = Queue;
                material = m;
                fallbackInUse = false;
                return material;
            }
            Debug.LogWarning($"[Dust coat] the shader \"{ShaderName}\" is {(shader == null ? "missing (Assets/Art/Grime/Resources/Grime/Dust coat.shader)" : "not supported here: it didn't compile")}: URP's Particles/Lit stands in, fading as a whole.");
            material = Fallback;
            fallbackInUse = material != null;
            return material;
        }
    }

    // Round 5's material: URP's lit particle shader set up see-through, matte, receiving shadows, with the dust tile alone.
    static Material Fallback
    {
        get
        {
            if (fallback != null) return fallback;
            Shader shader = Shader.Find("Universal Render Pipeline/Particles/Lit");
            if (shader == null) shader = Shader.Find("Universal Render Pipeline/Particles/Simple Lit");
            if (shader == null) return null;
            var m = new Material(shader) { name = "Dust coat (fallback, runtime)", hideFlags = HideFlags.HideAndDontSave };
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_Blend", 0f);
            m.SetOverrideTag("RenderType", "Transparent");
            m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
            m.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_ZWrite", 0f);
            m.SetFloat("_Cull", (float)CullMode.Back);
            m.SetFloat("_AlphaClip", 0f);
            m.SetFloat("_ColorMode", 0f);
            m.SetFloat("_ReceiveShadows", 1f);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            foreach (string k in new[] { "_ALPHAPREMULTIPLY_ON", "_ALPHAMODULATE_ON", "_ALPHATEST_ON", "_RECEIVE_SHADOWS_OFF", "_SOFTPARTICLES_ON",
                                         "_FADING_ON", "_DISTORTION_ON", "_FLIPBOOKBLENDING_ON", "_COLOROVERLAY_ON", "_COLORCOLOR_ON",
                                         "_COLORADDSUBDIFF_ON", "_EMISSION", "_NORMALMAP", "_METALLICSPECGLOSSMAP" })
                m.DisableKeyword(k);
            m.SetShaderPassEnabled("DepthOnly", false);
            m.SetShaderPassEnabled("DepthNormals", false);
            m.SetShaderPassEnabled("SHADOWCASTER", false);
            m.SetColor("_BaseColor", new Color(DustTint.r, DustTint.g, DustTint.b, Coverage));
            m.SetFloat("_Smoothness", Smoothness);
            m.SetFloat("_Metallic", 0f);
            m.SetTexture("_BaseMap", Dust);
            m.renderQueue = Queue;
            fallback = m;
            return fallback;
        }
    }

    static Texture2D dust, lintTex, grimeTex;

    static Texture2D Dust => dust != null ? dust : (dust = LoadTile(DustResource, .75f));
    static Texture2D Lint => lintTex != null ? lintTex : (lintTex = LoadTile(LintResource, 0f));
    static Texture2D Grime => grimeTex != null ? grimeTex : (grimeTex = LoadTile(GrimeResource, .5f));

    // A tile from Resources, or a soft cloud drawn here at `standInAlpha` until the file is in (0: nothing), so the coat is never missing.
    static Texture2D LoadTile(string resource, float standInAlpha)
    {
        var t = Resources.Load<Texture2D>(resource);
        if (t != null) return t;
        const int n = 64;
        var made = new Texture2D(n, n, TextureFormat.RGBA32, true)
        {
            name = resource + " (stand-in)", wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear, hideFlags = HideFlags.HideAndDontSave
        };
        var px = new Color32[n * n];
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float u = x / (float)n, v = y / (float)n;
                float cloud = .6f * Seamless(u, v, 5f) + .4f * Seamless(u, v, 13f);
                px[y * n + x] = new Color32(255, 255, 255, (byte)(255f * Mathf.Clamp01(standInAlpha * (.4f + .6f * cloud))));
            }
        made.SetPixels32(px);
        made.Apply(true);
        return made;
    }

    // Perlin noise that tiles over the unit square (four samples blended across it).
    static float Seamless(float u, float v, float f)
    {
        float a = Mathf.PerlinNoise(100f + u * f, 100f + v * f), b = Mathf.PerlinNoise(100f + (u - 1f) * f, 100f + v * f);
        float c = Mathf.PerlinNoise(100f + u * f, 100f + (v - 1f) * f), d = Mathf.PerlinNoise(100f + (u - 1f) * f, 100f + (v - 1f) * f);
        return a * (1f - u) * (1f - v) + b * u * (1f - v) + c * (1f - u) * v + d * u * v;
    }
}

/// <summary>
/// The marker on a coat's child renderer (DeviceGrime makes one per coated part). Everything that counts, measures, outlines
/// or copies a device's renderers skips a renderer with this on it: the coat is the part's dust, not a part.
/// </summary>
public sealed class DustCoat : MonoBehaviour
{
    /// <summary>The part this coat lies on (the coat is its child).</summary>
    public Renderer Source;
    /// <summary>The device's coat this belongs to.</summary>
    public DeviceGrime Owner;
}
