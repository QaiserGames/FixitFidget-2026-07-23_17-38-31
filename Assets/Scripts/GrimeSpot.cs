using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// ---------------------------------------------------------------------------
// GRIME, AND SMUDGES ON GLASS (the bench, v2, 4b, 9 Oct 2026; the forgiving bench, 14 Oct 2026: specs/systems-forgiving-bench.md
// §4.4.4-4.4.5, §4.5)
//
// Dirt is A LAYER ON THE SURFACE. This object is a thin patch lying on the part (a disc the size the prefab gave the spot,
// following a lens's dome where it says so) carrying its own little dirt mask: a patch of dust, caked grime, or two or three
// fingerprints and a smear. The tool takes the dirt off WHERE IT TOUCHES. His playtest 5: "i also like how we ARE ALMOST
// THERE with how the grime and the dust looks and feels like" - the look stays; how it comes off is new.
//
// THE PRESS PASS (§4.4.4). The tool's footprint is a disc of clean radius r sweeping the segment from last frame's contact to
// this frame's. A speck within r of the segment loses start x strength x falloff x (the segment's chord through the speck's
// r-circle / the whole chord): one full pass over a speck takes exactly strength x falloff of what was painted there, at any
// frame rate, speed or zoom. (It used to depend on how many 6 px pieces of cursor travel fitted under the tool, so it changed
// with the screen and the zoom.)
//
// THE WIDTH (§4.4.5; 8 Nov 2026). Relative to the spot, not fixed metres (the old 4.8 mm brush cleaned the 2x camera and the
// 3x watch at a half and a third): the brush and the cloth 1.0 x the spot's radius (the brush was 0.75 until 8 Nov), never
// under 10 px on screen, never a core wider than the tool's contact (Wide Brush widens it). Calibrated on these masks with the
// clumsy hand's own strokes: a median of 3 strokes a spot, 4 at the 90th percentile.
//
// SMEAR FIRST (grease): a pass over a speck not yet smeared takes only 0.15 of the normal amount, whitens it toward a haze and
// draws it out along the stroke (alpha moved, not lost, so the grade stays honest); the passes after clear it. The prints turn
// to streaky haze, then go.
//
// THE FINISHER: past BenchRules.ArmAt (90 %; Fix E2, was 95) the spot is armed; it finishes once the footprint's middle has
// travelled FinishPathShare (0.3) of the spot's width over it (or a pad has rubbed it in place 0.4 s). At 97 % it finishes at
// once. Clean: the gleam and its chime on the same frame (the feel targets' T14), a sparkle, a rumble pulse, and it goes
// (RepairJob counts the spots that remain).
//
// WHAT'S LEFT (§4.5, PowerWash's dirt indicator): Flash lights the spot's dirt gold for 1.5 s with its faintest specks raised.
//
// Scrub(float) is the old whole-spot hand (the labs, the Day 1 guide, the editor's checks): it takes amount/health of the dirt
// off evenly, everywhere at once.
//
// THE BENCH'S DIRT (7 Nov 2026, Round 5 B2; his decision D12 A): a real print (ridges grown along a loop's or a whorl's field,
// on a mask of about 6.4 texels a millimetre, mipmapped), its place drawn job by job (DeviceDefinition.ApplyFault: PlaceAt and
// Reseed; PlaceAuthored puts it back), drawn one queue after the device's coat of dust (DeviceGrime).
//
// ROUND 6 E (8 Nov 2026; his 7 Nov verdict: "when we do little small finger prints or small dust marks, its nice, but i would
// like more of it, and for it to look better and for the game to better well optimized"):
//   * EVERY PICTURE IS A FILE HE CAN REPLACE (Assets/Art/Grime/Resources/Grime/): a print is one of Fingerprint_1..3.png laid
//     in its oval at its own turn; a patch of dust is Dust_Patch_1..2.png and caked grime (Look.Caked: a seam, a port) is
//     Grime_Caked_1..2.png, each at its own turn and flip. The code-painted blob and the .bytes atlas stay only as the stand-in
//     for a missing file (the labs say which is in use). The prints are faint ovals of thin white RIDGES with clear glass
//     between them (Fix E2, the director's review of run 1: Round 6 E's soft prints at .20 read as "milky ovals ... wiped
//     spots"): PrintAlpha .50 on the ridges' crests, the ridges 1.2 mm or more apart, so they read from the bench.
//   * GRADUAL: a pass at the footprint's core takes BenchRules.BrushStrength of the dust (65 %: Fix E2, was half; Bench 8's
//     clumsy hand on a pad took 4-6 strokes a spot) and on grease 0.65 x (0.15 x 0.5 + 0.5) = 37 % (ClothStrength, smeared
//     first); armed at 90 %: never a whole spot in one pass (BenchRules' self-check).
//   * LIGHT: one material per kind of dirt, shared; each spot's own mask and its gold go through a MaterialPropertyBlock; a
//     mask is uploaded at most 30 times a second (UploadEvery), the fade-out is the block's colour (no uploads), and the covers
//     a spot may lie under are read once, not found in the hierarchy every frame (CoveredBy).
//   * The coat is no longer told about dirt coming off a spot: it comes off only where a tool passes (DeviceGrime).
//
// FIX E3 (8 Nov 2026):
//   * NO STALL WHEN A DIRTY DEVICE ARRIVES (the production audit; his 7 Nov "for the game to better well optimized" and his
//     "random little stutters"). Every spot of a dirty device painted its mask in the frame the device was made (a print's mask
//     composes up to three prints at up to 192 texels: about 7 ms on a mono stand-in of the loops, a patch's about 2), and a
//     spot already awake in its prefab (Grace's camera's three) painted twice, once as it woke (the prefab's seed) and again when
//     the job's draw reseeded it (DeviceDefinition.ApplyFault, the same frame): 15-30 ms in one frame for a gunked phone or her
//     camera. Now a spot's first paint waits for its LateUpdate and takes a turn in a shared budget (PaintBudgetMs a frame, at
//     least one spot), a reseed before it only changes the seed (one paint, never two), and anything that reads the dirt before
//     then paints it at once (EnsurePainted). Until it is painted the spot draws a blank mask.
//   * NOTHING MADE THAT ITS ONDESTROY WON'T FREE: the normal reads a spot's facing without waking it (Unity calls OnDestroy
//     only on what was active once, so a mask and a patch mesh made for a spot that never became active, another fault's,
//     outlived its device); Flash on a spot that never woke does nothing.
//   * THE HELP GLOW IS THE OUTLINE'S LEMON-GOLD (his decision, 8 Nov: "Lemon-gold like the outline"; run 2's lit the prints
//     peach-cream, (234,228,214) by B2's model of the cafe's post chain): while Help shows what's left, the dirt's own colour
//     goes to black and its emission is FlashLemon, a scene-linear (3.09, 1.51, 0.17) that the chain (exposure +0.2, the Neutral
//     tonemapper, saturation 1.08) turns into (250,225,109) over the glass where the dirt is drawn at the flash's floor of 0.85
//     (dense dirt; the outline itself reads (250,225,105); a print's ridges at the bench's distance, about 0.6 covered, read
//     about (240,212,114)); the same 1.5 s, on demand.
//   * 9 Nov 2026 (the director's run 3: the lit prints read "egg-yolk, with an orange bloom fringe"): the emission's lemon needs
//     a red channel 2.6 times white, and bloom (threshold 1) hazes anything brighter than white. So the glow is drawn AFTER the
//     post chain now, as the bench outline is (Fix B2): each patch's renderer has a second material, "Fixit Fidget/Grime glow",
//     whose one pass lives under BenchOutlinePass's own LightMode; the pass draws it into the finished frame while any spot
//     flashes (AnyFlashing), exactly BenchOutline.GuideBand wherever the mask has dirt, no bloom, no tonemapper. The block
//     carries the flash's level (_GlowLevel); the dirt's own material stays as it is under it. The emission route is the
//     fallback while the pass isn't there (BenchOutlinePass.Ready false: no URP, an upscaled frame).
// ---------------------------------------------------------------------------
public class GrimeSpot : MonoBehaviour
{
    public enum Kind { Dirt, Smudge }
    /// <summary>What a patch of dirt looks like (8 Nov 2026): dust, or the caked grime of a seam or a port (darker, denser).</summary>
    public enum Look { Dust, Caked }

    [SerializeField] private Kind kind = Kind.Dirt;
    [SerializeField] private Look look = Look.Dust;
    [Tooltip("The old whole-spot health, kept for the prefabs and the labs' hand: Scrub(amount) takes amount/health of the dirt off evenly.")]
    [SerializeField] private float scrubHealth = 100f;
    [Tooltip("A curved surface under the patch (a lens): the sphere's radius in the parent's units; 0 = flat.")]
    [SerializeField, Min(0f)] private float domeRadius = 0f;
    [Tooltip("The share of the dirt that has to come off before the spot counts as clean (the last fleck can't hold the grade hostage).")]
    [SerializeField, Range(.8f, 1f)] private float cleanAt = .97f;
    [Tooltip("0: drawn from the object's name, so a spot looks the same every time the device is spawned.")]
    [SerializeField] private int seed = 0;

    /// <summary>Dust's mask, a side, when its picture is missing (the look he liked, playtest 5); with the file it is the file's.</summary>
    public const int DirtTexels = 64;
    /// <summary>Grease's mask (7 Nov 2026): about this many texels a millimetre of the patch, so a print's ridges (0.45 mm or
    /// more apart) get 2.9 texels or more; between these sides.</summary>
    public const float SmudgeTexelsPerMm = 6.4f;
    public const int SmudgeTexelsMin = 96, SmudgeTexelsMax = 192;
    /// <summary>A print's ridges never closer than this (metres): a small print is the crop of a bigger one, not a shrunk one.
    /// Fix E2: 1.2 mm (was a real print's 0.45): the bench's close-up shows a phone at about 3 px a millimetre, so ridges 0.45 mm
    /// apart are 1.4 px and melt into a milky oval; his target's prints read by ridges about 4 px apart. A stylised print, as
    /// every print in a game seen from arm's length is.</summary>
    public const float MinRidgeMetres = .0012f;
    /// <summary>A print's grease at its thickest (the mask's alpha on a ridge's crest). 8 Nov 2026, Fix E2 (the director's review
    /// of run 1: "The prints have no ridges, even at 4x. They are milky ovals, paler than the haze round them, so at play size
    /// they read as wiped spots, the opposite of grease"; his target's faint ovals carry thin white ridge lines with clear glass
    /// between them): the files now draw only the ridges' crests, so a print is faint because its lines are thin, not because
    /// its grease is thin; at .50 a crest stands about 48 levels over the dark glass (the target's ridges: 40-60). Round 6 E drew
    /// .20 over a soft film and read as a milky oval.</summary>
    public const float PrintAlpha = .50f;
    /// <summary>Grease's colour (sRGB) when its picture is missing, and the smear's: a light grey, seen where the glass catches the
    /// light (Fix E2: the prints' own files are a cool white, the light a ridge catches).</summary>
    static readonly Color Grease = new Color(.82f, .83f, .84f);
    /// <summary>A patch narrower than this (metres) carries one print and a short smear; wider, two or three and the long one.</summary>
    public const float OnePrintBelow = .026f;
    /// <summary>The pictures in Resources (Tools/Blender/draw_grime_tiles.py draws the placeholders; his to replace).</summary>
    public const string PrintResource = "Grime/Fingerprint_", DustResource = "Grime/Dust_Patch_", CakedResource = "Grime/Grime_Caked_";
    public const int PrintFiles = 3, DustFiles = 2, CakedFiles = 2;
    /// <summary>The render queue: the device's coat of dust is drawn at Transparent + 1 (DeviceGrime), the spots just after it.</summary>
    public const int Queue = (int)RenderQueue.Transparent + 2;
    /// <summary>A mask is uploaded at most this often while it changes (seconds; 8 Nov 2026).</summary>
    public const float UploadEvery = 1f / 30f;
    const float Lift = .0003f;   // the patch sits this far off the surface, so it never fights the surface for the pixel
    /// <summary>Seconds after a smudge comes clean that its gleam sweeps: none now (T14: the gleam and its chime on the frame the
    /// spot is done; the cloth goes home by itself, so nothing covers it).</summary>
    public const float GleamAfter = 0f;
    /// <summary>"What's left"'s glow at its peak (Fix E3, his decision of 8 Nov: "Lemon-gold like the outline"): a SCENE-LINEAR
    /// emission (set as a vector: no colour-space conversion), with the dirt's own colour at black, so the cafe's post chain turns
    /// it into the outline's lemon-gold where the dirt is drawn at FlashFloor: (250,225,109) over the glass, the outline's own
    /// (250,225,105) (B2's model of the chain; run 2's UiSkin.Gold x 1.5 over a white print read peach-cream, (234,228,214)).</summary>
    static readonly Vector4 FlashLemon = new Vector4(3.092f, 1.506f, .166f, 1f);
    /// <summary>While Help shows what's left, every speck still there is drawn at this alpha at least (run 2: 0.6), so the
    /// lemon reads as the outline's and the tiniest is seen.</summary>
    public const float FlashFloor = .85f;
    /// <summary>Fix E3: the milliseconds of first paints the spots share a frame (at least one spot a frame).</summary>
    public const float PaintBudgetMs = 3f;

    public Kind What => kind;
    public Look Flavour => look;
    public ToolType Tool => kind == Kind.Smudge ? ToolType.Cloth : ToolType.Brush;
    public string DisplayName => kind == Kind.Smudge ? "Smudge" : "Grime";
    /// <summary>
    /// What the hover calls it (UI/UX §5.1 row 9 and §5.10 item 7: the part's name only, "Lens"): the part it lies on, read from
    /// its own name with the dirt's word taken out ("Lens grime" → "Lens", "Film-path grime" → "Film path", "Smudge_Crystal" →
    /// "Crystal", "Grime_Extra_Phone_2" → "Phone", "Grime_Extra_Phone_2 drawn 3" → "Phone"); the dirt's word when nothing is left.
    /// </summary>
    public string PartName
    {
        get
        {
            if (partName != null) return partName;
            string words = name.Replace('_', ' ').Replace('-', ' ');
            var kept = new System.Text.StringBuilder();
            foreach (string word in words.Split(' '))
            {
                string w = word.Trim();
                if (w.Length == 0) continue;
                string lower = w.ToLowerInvariant();
                if (lower == "grime" || lower == "smudge" || lower == "smudges" || lower == "dirt" || lower == "dust" || lower == "extra"
                    || lower == "drawn" || lower == "(clone)" || char.IsDigit(w[0])) continue;
                if (kept.Length > 0) kept.Append(' ');
                kept.Append(kept.Length == 0 ? char.ToUpperInvariant(w[0]) + w.Substring(1).ToLowerInvariant() : lower);
            }
            partName = kept.Length > 0 ? kept.ToString() : DisplayName;
            return partName;
        }
    }
    string partName;
    /// <summary>0 dirty .. 1 clean: the share of the dirt that has come off.</summary>
    public float Progress { get { EnsurePainted(); return total > 0f ? Mathf.Clamp01(cleared / total) : 0f; } }
    public bool IsClean => done;
    public float Health => scrubHealth;

    /// <summary>What the hover says with this tool in hand: nothing when it's the right tool (UI/UX §5.10 item 7: the hover is
    /// the spot's name), the tool it needs when it isn't.</summary>
    public string Prompt(ToolType inHand) => inHand == Tool ? "" : (kind == Kind.Smudge ? "Needs the cloth" : "Needs the brush");

    // For the labs: how many frames dirt came off under the tool, the passes made over it (a new pass at each contact and each
    // turn of the stroke), and the last point dirt came off.
    public int Strokes { get; private set; }
    public int Passes { get; private set; }
    public Vector3 LastTouch { get; private set; }
    /// <summary>When dirt (or grease) last came off it (Time.time), and whether it is armed for the finisher.</summary>
    public float LastCameOffAt { get; private set; } = -10f;
    public bool Armed => !done && Progress >= BenchRules.ArmAt;
    /// <summary>The spot's radius on the part (metres): the geometric mean of the patch's two scales.</summary>
    public float Radius => BenchRules.SpotRadius(Mathf.Abs(transform.lossyScale.x), Mathf.Abs(transform.lossyScale.z));
    /// <summary>The patch's own up (out of the surface, where the dirt shows), in the world. Which of its two faces that is
    /// is worked out as it wakes (LayThePatch), so a reader that comes first (the checklist built in the editor's checks, before
    /// any Awake) wakes it, as Contact and Pass do: the answer is the same whoever asks first (19 Oct, the watch's crystal).</summary>
    public Vector3 Normal
    {
        get
        {
            if (!awoke && !facingKnown) WorkOutFacing();   // Fix E3: never wakes it (no mask, no mesh made for a spot that may never be active)
            return (transform.up * facing).normalized;
        }
    }
    /// <summary>The patch's middle on the surface, in the world.</summary>
    public Vector3 Centre => awoke ? transform.TransformPoint(new Vector3(0f, surfaceY, 0f)) : transform.position;

    Texture2D mask;
    int texels = DirtTexels;      // this spot's mask, a side
    Color32[] pixels;
    float[] alpha, start, smear;   // the mask, as floats (the texture is its upload), as it was painted, and how smeared (grease)
    float total, cleared;          // dirt there was, dirt gone
    bool done, dirty, awoke;
    MeshRenderer patchRenderer;
    MaterialPropertyBlock block;
    Mesh patch;
    JobBase owner;
    float lastUploadAt = -1f;
    bool fromFile;                 // the mask came from the pictures in Resources (labs)
    // Where the prefab put it (its parent's frame) and the seed it gave its dirt, kept the first time a job's draw asks.
    Vector3 authoredLocal;
    bool authoredKnown, seedKnown;
    int authoredSeed;
    /// <summary>The place a job's draw gave it (null: where the prefab put it).</summary>
    public SpotPlace Place { get; private set; }
    /// <summary>The side of its mask, in texels (labs: grease is finer than dust).</summary>
    public int MaskTexels { get { EnsurePainted(); return texels; } }
    /// <summary>Its mask was composed from the pictures in Resources, not the stand-in painter (labs).</summary>
    public bool MaskFromFile { get { EnsurePainted(); return fromFile; } }
    float surfaceY, facing;       // in the object's unit space: where the patch lies, and which way it faces (+1 local up, -1 local down)
    float lastPuffAt, lastReportedProgress;
    Vector3 lastWorld;
    Vector2 lastDirection;
    bool hasLast;
    float pathOver, padRub;       // the finisher: the footprint's travel over the spot once armed; a pad's rub in place
    float flashFrom = -10f, flashSeconds;
    bool flashing;
    bool pendingPaint, facingKnown;   // Fix E3: the first paint waits its turn; the facing worked out without waking the spot
    static readonly int BaseMapId = Shader.PropertyToID("_BaseMap"), EmissionId = Shader.PropertyToID("_EmissionColor"), BaseColorId = Shader.PropertyToID("_BaseColor");
    static readonly int GlowLevelId = Shader.PropertyToID("_GlowLevel");

    // 9 Nov 2026: the last frame a spot's flash was drawn after the post chain, so BenchOutlinePass knows to run (AnyFlashing).
    static int flashingFrame = int.MinValue / 2;
    /// <summary>A spot's Help glow is on this frame or the last (BenchOutlinePass enqueues its pass for the glow's material while this holds).</summary>
    public static bool AnyFlashing => Time.frameCount - flashingFrame <= 1;

    /// <summary>Mask uploads since the scene loaded (labs: at most 30 a second a spot while it is rubbed).</summary>
    public static int Uploads { get; private set; }
    /// <summary>What the last press pass cost on the CPU, and the worst since the scene loaded (milliseconds; labs).</summary>
    public static double LastPassMs { get; private set; }
    public static double WorstPassMs { get; private set; }
    static readonly System.Diagnostics.Stopwatch passWatch = new System.Diagnostics.Stopwatch();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        Uploads = 0;
        LastPassMs = WorstPassMs = 0.0;
        dustMaterial = null;
        greaseMaterial = null;
        pictures.Clear();
        picturesLooked.Clear();
        blank = null;
        paintFrame = -1;
        paintSpentMs = 0.0;
        Painted = 0;
    }

    // ---------- Fix E3: the first paint, in a shared budget ----------

    static Texture2D blank;
    static int paintFrame = -1;
    static double paintSpentMs;
    static readonly System.Diagnostics.Stopwatch paintWatch = new System.Diagnostics.Stopwatch();
    /// <summary>Masks painted since the scene loaded (labs: one a spot, never two at its device's arrival).</summary>
    public static int Painted { get; private set; }
    /// <summary>The longest first paint (milliseconds; labs).</summary>
    public static double WorstPaintMs { get; private set; }
    /// <summary>How often THIS spot's mask was painted (labs: one at its device's arrival, never two; counted per spot so another
    /// device's spots painting in the same window, the café's thrift watch in run 3, don't inflate a job's count).</summary>
    public int Paints { get; private set; }

    /// <summary>A mask with nothing on it: what a spot draws until its first paint (a 1 x 1 clear texel).</summary>
    static Texture2D Blank
    {
        get
        {
            if (blank != null) return blank;
            blank = new Texture2D(1, 1, TextureFormat.RGBA32, false) { name = "Grime blank (runtime, shared)", hideFlags = HideFlags.HideAndDontSave };
            blank.SetPixel(0, 0, new Color(0f, 0f, 0f, 0f));
            blank.Apply(false, false);
            return blank;
        }
    }

    /// <summary>Fix E3: the spot's mask painted now if it still waits for its first paint (anything that reads the dirt asks this
    /// first; a spot that never woke has nothing to paint).</summary>
    void EnsurePainted()
    {
        if (!pendingPaint || !awoke) return;
        pendingPaint = false;
        paintWatch.Restart();
        Paint();
        paintWatch.Stop();
        double ms = paintWatch.Elapsed.TotalMilliseconds;
        if (paintFrame == Time.frameCount) paintSpentMs += ms;
        if (ms > WorstPaintMs) WorstPaintMs = ms;
    }

    // This frame's budget for first paints has room (at least one spot a frame).
    static bool PaintTurn()
    {
        if (paintFrame != Time.frameCount) { paintFrame = Time.frameCount; paintSpentMs = 0.0; }
        return paintSpentMs < PaintBudgetMs;
    }

    private void Awake()
    {
        if (awoke) return;
        awoke = true;
        owner = GetComponentInParent<JobBase>();
        LayThePatch();
        if (Application.isPlaying)
        {
            // Fix E3: the first paint waits for this spot's LateUpdate and a turn in the frame's budget (EnsurePainted, PaintTurn);
            // the job's draw usually reseeds it in this same frame, so it paints once, with the job's seed. A blank mask till then.
            pendingPaint = true;
            if (block != null && patchRenderer != null) { block.SetTexture(BaseMapId, Blank); patchRenderer.SetPropertyBlock(block); }
        }
        else Paint();
        // A device with dirt on it looks dirty all over (D12 A; his 7 Nov "dust all over"): its coat of dust, made once per device.
        if (Application.isPlaying && owner != null) DeviceGrime.Ensure(owner);
    }

    private void OnEnable() { if (!awoke) Awake(); }

    // ---------- its place, job by job (D12 A, 7 Nov 2026; DeviceDefinition.ApplyFault) ----------

    /// <summary>Where the prefab put it, in its parent's frame (kept the first time anything asks or moves it).</summary>
    public Vector3 AuthoredLocal
    {
        get
        {
            if (!authoredKnown) { authoredLocal = transform.localPosition; authoredKnown = true; }
            return authoredLocal;
        }
    }

    /// <summary>Back where the prefab put it, under its own name.</summary>
    public void PlaceAuthored()
    {
        Vector3 home = AuthoredLocal;
        if (transform.localPosition != home) transform.localPosition = home;
        Place = null;
        partName = null;
    }

    /// <summary>
    /// To <paramref name="place"/> on its surface: its middle to the place's x and z in its parent's frame, its height, turn and
    /// size its own (so it stays on the surface it was authored on) unless the place says a height (an extra spot on another
    /// surface: 8 Nov 2026); dirt takes the place's part name if it has one (grease keeps its own: it is on the glass). Before
    /// it wakes, so its patch, its collider and its mask are made there.
    /// </summary>
    public void PlaceAt(SpotPlace place)
    {
        if (place == null) { PlaceAuthored(); return; }
        Vector3 home = AuthoredLocal;
        transform.localPosition = new Vector3(place.at.x, place.hasHeight ? place.height : home.y, place.at.y);
        Place = place;
        partName = kind == Kind.Dirt && !string.IsNullOrEmpty(place.part) ? place.part : null;
    }

    /// <summary>Its dirt drawn again from <paramref name="newSeed"/> (0: the prefab's own, as it always was): another blob, other
    /// prints. Only while none has come off; a spot already awake is repainted at once.</summary>
    public void Reseed(int newSeed)
    {
        if (!seedKnown) { authoredSeed = seed; seedKnown = true; }
        int target = newSeed == 0 ? authoredSeed : newSeed;
        if (seed == target || cleared > 0f || done) return;
        seed = target;
        if (!awoke || pendingPaint) return;   // Fix E3: not painted yet: it paints once, with this seed
        Remove(mask);
        mask = null;
        Paint();
    }

    // ---------- the patch: a disc on the surface, facing out, the size the prefab gave the spot ----------

    // The prefab authored each spot as a flat sphere or cube lying ON its surface: the box face toward the device's middle
    // is where the surface is, and the dirt shows on the other side. The disc goes on that face, a hair off it; a dome's
    // radius bends it down toward the edge (a lens). The collider becomes a thin slab over the disc, on the visible side.
    // Which face of the authored box lies on the surface, and which way the dirt shows (Fix E3: its own method, so the normal can
    // be read without waking the spot).
    void WorkOutFacing()
    {
        JobBase job = GetComponentInParent<JobBase>(true);
        Vector3 centre = job != null ? job.transform.position : transform.parent != null ? transform.parent.position : transform.position - transform.up * .01f;
        float toward = Vector3.Dot(centre - transform.position, transform.up);
        surfaceY = toward >= 0f ? .5f : -.5f;    // the box face toward the device
        facing = -Mathf.Sign(surfaceY);          // the dirt shows away from it
        facingKnown = true;
    }

    void LayThePatch()
    {
        WorkOutFacing();
        Vector3 s = transform.lossyScale;
        float sx = Mathf.Max(1e-5f, Mathf.Abs(s.x)), sy = Mathf.Max(1e-5f, Mathf.Abs(s.y)), sz = Mathf.Max(1e-5f, Mathf.Abs(s.z));
        float lift = Lift / sy;
        // a lens's dome: the drop below the apex at a world distance d from the centre is R - sqrt(R^2 - d^2)
        float R = domeRadius > 0f && transform.parent != null ? domeRadius * Mathf.Max(1e-5f, Mathf.Abs(transform.parent.lossyScale.y)) : 0f;   // the parent's units into metres

        const int rings = 4, segments = 36;
        var verts = new Vector3[1 + rings * segments];
        var uvs = new Vector2[verts.Length];
        var norms = new Vector3[verts.Length];
        Vector3 n = Vector3.up * facing;
        verts[0] = new Vector3(0f, surfaceY + facing * lift, 0f);
        uvs[0] = new Vector2(.5f, .5f);
        norms[0] = n;
        for (int r = 1; r <= rings; r++)
        {
            float u = .5f * r / rings;
            for (int i = 0; i < segments; i++)
            {
                float a = i / (float)segments * Mathf.PI * 2f;
                float x = Mathf.Cos(a) * u, z = Mathf.Sin(a) * u;
                float drop = 0f;
                if (R > 0f)
                {
                    float d = Mathf.Sqrt(x * sx * x * sx + z * sz * z * sz);
                    drop = (R - Mathf.Sqrt(Mathf.Max(0f, R * R - d * d))) / sy;
                }
                int k = 1 + (r - 1) * segments + i;
                verts[k] = new Vector3(x, surfaceY + facing * (lift - drop), z);
                uvs[k] = new Vector2(x + .5f, z + .5f);
                norms[k] = n;
            }
        }
        var tris = new List<int>(rings * segments * 6);
        for (int i = 0; i < segments; i++)
        {
            int j = (i + 1) % segments;
            Wind(tris, 0, 1 + i, 1 + j);
        }
        for (int r = 1; r < rings; r++)
            for (int i = 0; i < segments; i++)
            {
                int j = (i + 1) % segments;
                int a = 1 + (r - 1) * segments + i, b = 1 + (r - 1) * segments + j, c = 1 + r * segments + i, d = 1 + r * segments + j;
                Wind(tris, a, c, d);
                Wind(tris, a, d, b);
            }
        patch = new Mesh { name = name + " (dirt)", hideFlags = HideFlags.HideAndDontSave };
        patch.vertices = verts;
        patch.uv = uvs;
        patch.normals = norms;
        patch.triangles = tris.ToArray();
        patch.RecalculateBounds();

        var mf = GetComponent<MeshFilter>();
        if (mf == null) mf = gameObject.AddComponent<MeshFilter>();
        mf.sharedMesh = patch;
        var mr = GetComponent<MeshRenderer>();
        if (mr == null) mr = gameObject.AddComponent<MeshRenderer>();
        mr.shadowCastingMode = ShadowCastingMode.Off;
        mr.receiveShadows = true;
        // 8 Nov 2026: one material per kind, shared; what is this spot's own (its mask, its gold, its fade) goes through its block.
        // 9 Nov 2026: and the Help glow's material beside it (the patch has one submesh, so the second material draws the same
        // patch again, in BenchOutlinePass's pass after the post chain and nowhere else: its one pass is under that LightMode).
        Material glow = GlowMaterial;
        mr.sharedMaterials = glow != null ? new[] { SharedMaterial(kind), glow } : new[] { SharedMaterial(kind) };
        patchRenderer = mr;
        block = new MaterialPropertyBlock();
        block.SetColor(EmissionId, Color.black);
        block.SetColor(BaseColorId, Color.white);
        block.SetFloat(GlowLevelId, 0f);
        mr.SetPropertyBlock(block);

        // The hover's collider: a thin slab over the patch, on the visible side (the old box filled the whole authored
        // thickness, so the tool's tip rode millimetres above the dirt).
        var box = GetComponent<BoxCollider>();
        if (box == null)
        {
            foreach (Collider old in GetComponents<Collider>()) Remove(old);
            box = gameObject.AddComponent<BoxCollider>();
        }
        float slab = Mathf.Min(.3f, Mathf.Max(.08f, .0012f / sy));   // 1.2 mm, and never thicker than the authored box's near third
        box.center = new Vector3(0f, surfaceY + facing * slab * .5f, 0f);
        box.size = new Vector3(1f, slab, 1f);
    }

    // Faces wound to face `facing` (local up for +1).
    void Wind(List<int> tris, int a, int b, int c)
    {
        if (facing > 0f) { tris.Add(a); tris.Add(c); tris.Add(b); }
        else { tris.Add(a); tris.Add(b); tris.Add(c); }
    }

    // ---------- the materials: one per kind, shared by every spot (8 Nov 2026) ----------

    static Material dustMaterial, greaseMaterial, glowMaterial;
    static bool glowLooked;

    /// <summary>
    /// 9 Nov 2026: the Help glow's material, one for every spot ("Fixit Fidget/Grime glow": one pass under BenchOutlinePass's
    /// LightMode, drawn after the post chain while a spot flashes); null when the shader isn't in the build (the emission's lemon
    /// is drawn instead). Its colour is the outline's own, BenchOutline.GuideBand.
    /// </summary>
    public static Material GlowMaterial
    {
        get
        {
            if (glowMaterial != null || glowLooked) return glowMaterial;
            glowLooked = true;
            Shader glow = Shader.Find("Fixit Fidget/Grime glow");
            if (glow == null) return null;
            glowMaterial = new Material(glow) { name = "Bench dirt's Help glow (runtime, shared)", hideFlags = HideFlags.HideAndDontSave };
            glowMaterial.SetColor("_Color", BenchOutline.GuideBand);
            glowMaterial.SetFloat("_Floor", FlashFloor);
            glowMaterial.SetFloat(GlowLevelId, 0f);
            return glowMaterial;
        }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetGlowStatics()
    {
        // A Play session without a domain reload keeps statics: the materials are HideAndDontSave and gone with the last session.
        glowMaterial = null;
        glowLooked = false;
        flashingFrame = int.MinValue / 2;
    }

    /// <summary>The spots' material for a kind of dirt (labs): a transparent lit surface, its texture each spot's own mask
    /// (through the block); dust is matte, grease has a sheen; the gold of "what's left" is its emission.</summary>
    public static Material SharedMaterial(Kind kind)
    {
        bool grease = kind == Kind.Smudge;
        Material m = grease ? greaseMaterial : dustMaterial;
        if (m != null) return m;
        Shader lit = Shader.Find("Universal Render Pipeline/Lit");
        m = new Material(lit) { name = (grease ? "Bench grease" : "Bench dirt") + " (runtime, shared)", hideFlags = HideFlags.HideAndDontSave };
        m.SetFloat("_Surface", 1f);
        m.SetFloat("_Blend", 0f);
        m.SetOverrideTag("RenderType", "Transparent");
        m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
        m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
        m.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
        m.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
        m.SetFloat("_ZWrite", 0f);
        m.SetFloat("_AlphaClip", 0f);
        m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        m.DisableKeyword("_ALPHAPREMULTIPLY_ON");
        // the gold of "what's left" is an emission each spot sets through its block (black until then: nothing glows)
        m.EnableKeyword("_EMISSION");
        m.SetColor("_EmissionColor", Color.black);
        m.SetShaderPassEnabled("DepthOnly", false);
        m.SetShaderPassEnabled("SHADOWCASTER", false);
        // 7 Nov 2026 (D12 A): just after the device's coat of dust (DeviceGrime, Transparent + 1), so a spot lies on top of it.
        m.renderQueue = Queue;
        m.SetColor("_BaseColor", Color.white);
        // 7 Nov 2026 (his M16, "it looks fake"; E3 #5): grease is a rough film on smooth glass, scattering the light it catches,
        // not a second mirror on it (0.82 drew the print as a shiny sticker).
        m.SetFloat("_Smoothness", grease ? .42f : .05f);
        m.SetFloat("_Metallic", 0f);
        if (grease) greaseMaterial = m; else dustMaterial = m;
        return m;
    }

    // ---------- the mask, composed from the pictures ----------

    void Paint()
    {
        Painted++;   // Fix E3 (labs): one paint a spot at its device's arrival, never two
        Paints++;
        // Grease is finer than dust (7 Nov 2026): a print's ridges need about 6.4 texels a millimetre; mipmapped, so from the
        // bench's distance they melt into the haze a real print is, and show at the zoom. Dust's mask is its picture's own side.
        bool grease = kind == Kind.Smudge;
        Picture patchPicture = grease ? null : PictureFor(kind, look, seed != 0 ? seed : name.GetHashCode());
        texels = grease ? SmudgeTexels(PatchMillimetres) : patchPicture != null ? patchPicture.side : DirtTexels;
        mask = new Texture2D(texels, texels, TextureFormat.RGBA32, grease)
        {
            name = name + " (mask)", wrapMode = TextureWrapMode.Clamp, filterMode = grease ? FilterMode.Trilinear : FilterMode.Bilinear,
            hideFlags = HideFlags.HideAndDontSave
        };
        pixels = new Color32[texels * texels];
        alpha = new float[texels * texels];
        var rng = new System.Random(seed != 0 ? seed : name.GetHashCode());
        fromFile = false;
        if (grease) PaintSmudge(rng);
        else if (patchPicture != null) { PaintPatch(rng, patchPicture); fromFile = true; }
        else PaintDirt(rng);
        // the faintest texels (the blob's feathered edge, under 5%) don't count: they can't be seen, so they must never be
        // what stands between the player and "clean"
        for (int i = 0; i < alpha.Length; i++) if (alpha[i] < .05f) alpha[i] = 0f;
        start = (float[])alpha.Clone();
        smear = new float[alpha.Length];
        total = 0f;
        for (int i = 0; i < alpha.Length; i++) total += alpha[i];
        cleared = 0f;
        Upload(true);
        if (block != null && patchRenderer != null) { block.SetTexture(BaseMapId, mask); patchRenderer.SetPropertyBlock(block); }
    }

    /// <summary>The patch's width in millimetres (the mean of its two sides).</summary>
    float PatchMillimetres => 500f * (Mathf.Abs(transform.lossyScale.x) + Mathf.Abs(transform.lossyScale.z));

    /// <summary>Grease's mask side for a patch this wide: SmudgeTexelsPerMm, a multiple of 8, within 96..192.</summary>
    public static int SmudgeTexels(float patchMillimetres)
        => Mathf.Clamp(Mathf.CeilToInt(Mathf.Max(0f, patchMillimetres) * SmudgeTexelsPerMm / 8f) * 8, SmudgeTexelsMin, SmudgeTexelsMax);

    // A patch of dust or caked grime from its picture (8 Nov 2026): the picture laid over the whole patch at its own turn and
    // flip (so two patches from one file never read as twins), its colour and its density as drawn.
    void PaintPatch(System.Random rng, Picture pic)
    {
        float rot = Rnd(rng) * Mathf.PI * 2f, flip = Rnd(rng) < .5f ? -1f : 1f;
        float cs = Mathf.Cos(rot), sn = Mathf.Sin(rot);
        for (int y = 0; y < texels; y++)
            for (int x = 0; x < texels; x++)
            {
                float u = (x + .5f) / texels - .5f, v = (y + .5f) / texels - .5f;
                float tu = (u * cs + v * sn) * flip, tv = -u * sn + v * cs;
                Color c = pic.Sample(tu + .5f, tv + .5f);
                Set(x, y, c, c.a);
            }
    }

    // Dust, with no picture: a blob with an irregular edge, thicker and darker in its middle, with grain and a scatter of flecks.
    void PaintDirt(System.Random rng)
    {
        float p1 = Rnd(rng) * 6.28f, p2 = Rnd(rng) * 6.28f, p3 = Rnd(rng) * 6.28f;
        float ox = Rnd(rng) * 100f, oy = Rnd(rng) * 100f, ox2 = Rnd(rng) * 100f, oy2 = Rnd(rng) * 100f;
        bool caked = look == Look.Caked;
        Color thin = caked ? new Color(.33f, .27f, .20f) : new Color(.50f, .45f, .38f), thick = caked ? new Color(.20f, .16f, .12f) : new Color(.30f, .26f, .21f);
        for (int y = 0; y < texels; y++)
            for (int x = 0; x < texels; x++)
            {
                float u = (x + .5f) / texels - .5f, v = (y + .5f) / texels - .5f;
                float r = Mathf.Sqrt(u * u + v * v), t = Mathf.Atan2(v, u);
                float edge = .44f + .035f * Mathf.Sin(2f * t + p1) + .03f * Mathf.Sin(3f * t + p2) + .02f * Mathf.Sin(5f * t + p3);
                float inside = Smooth(edge, edge - (caked ? .06f : .14f), r);                      // 1 well inside, 0 at the edge
                float n = Mathf.PerlinNoise(u * 5.5f + ox, v * 5.5f + oy) * .6f + Mathf.PerlinNoise(u * 13f + ox2, v * 13f + oy2) * .4f;
                float grain = Smooth(.3f, .72f, n);
                float a = caked ? inside * (.72f + .23f * grain) : inside * (.35f + .65f * grain) * .9f;
                Color c = Color.Lerp(thin, thick, grain * inside);
                Set(x, y, c, a);
            }
        // flecks: little darker specks, some outside the blob's thinning edge
        int flecks = 26 + (int)(Rnd(rng) * 10);
        for (int i = 0; i < flecks; i++)
        {
            float cx = (Rnd(rng) - .5f) * .92f, cy = (Rnd(rng) - .5f) * .92f;
            if (cx * cx + cy * cy > .22f) continue;
            float fr = .012f + Rnd(rng) * .022f;
            Blot(cx, cy, fr, new Color(.26f, .22f, .18f), .85f);
        }
    }

    // Grease (7 Nov 2026; his M16: "The fingerprint also doesn't look good. It looks fake."): real prints and a smear, a warm
    // haze that shows where the glass catches the light. The LAYOUT is the one the strokes were calibrated on (the same count,
    // ovals, sizes and places on a wide patch, the same smear): two or three prints at their own turn, each a picture
    // (Fingerprint_1..3) cropped by its oval as a fingertip touching at an angle is, its ridges never closer than
    // MinRidgeMetres. A narrow patch (an extra print, 8 Nov 2026) carries one print, bigger, and a shorter smear.
    void PaintSmudge(System.Random rng)
    {
        float patchMm = Mathf.Max(1f, PatchMillimetres);
        bool one = PatchMillimetres < OnePrintBelow * 1000f;
        int prints = one ? 1 : 2 + (Rnd(rng) < .5f ? 1 : 0);
        for (int i = 0; i < prints; i++)
        {
            float cx = (Rnd(rng) - .5f) * (one ? .2f : .5f), cy = (Rnd(rng) - .5f) * (one ? .2f : .5f);
            float rot = Rnd(rng) * Mathf.PI, flip = Rnd(rng) < .5f ? -1f : 1f;
            float ra = (one ? .22f : .13f) + Rnd(rng) * .05f, rb = ra * (1.25f + Rnd(rng) * .25f);
            int which = rng.Next(PrintCount);
            Picture print = PrintPicture(which);
            // The print's square laid over its oval: the picture's print fills an oval 0.45 of its square tall, so the square spans
            // rb / 0.45 of the patch, but never so little that its ridges close under MinRidgeMetres (a small print is a crop of a
            // bigger one, as a fingertip touching at an angle leaves, never a shrunk one).
            float span = Mathf.Max(rb / .45f, MinRidgeMetres * 1000f / PrintRidgeShare / patchMm);
            float cs = Mathf.Cos(rot), sn = Mathf.Sin(rot);
            for (int y = 0; y < texels; y++)
                for (int x = 0; x < texels; x++)
                {
                    float u = (x + .5f) / texels - .5f - cx, v = (y + .5f) / texels - .5f - cy;
                    float tu = u * cs + v * sn, tv = -u * sn + v * cs;
                    float ex = tu / ra, ey = tv / rb;
                    float d = Mathf.Sqrt(ex * ex + ey * ey);
                    if (d > 1.05f) continue;
                    float inside = Smooth(1.02f, .82f, d);
                    Color g = PrintAt(print, which, .5f + flip * tu / span, .5f + tv / span);
                    float a = inside * g.a * PrintAlpha;
                    if (a > .002f) Add(x, y, g, a);
                }
        }
        fromFile = PrintsLoaded;
        // the smear: a thick bent stroke across, its grease drawn out in streaks along it (a finger dragged over the glass)
        float reach = one ? .22f : .38f;
        float sx0 = -reach + Rnd(rng) * .1f, sy0 = (Rnd(rng) - .5f) * .4f, sx1 = reach - .02f - Rnd(rng) * .1f, sy1 = (Rnd(rng) - .5f) * .4f, sag = (Rnd(rng) - .5f) * .3f;
        float streakPhase = Rnd(rng) * 100f;
        for (int y = 0; y < texels; y++)
            for (int x = 0; x < texels; x++)
            {
                float u = (x + .5f) / texels - .5f, v = (y + .5f) / texels - .5f;
                float k = Mathf.Clamp01((u - sx0) / Mathf.Max(1e-4f, sx1 - sx0));
                float cy = Mathf.Lerp(sy0, sy1, k) + sag * 4f * k * (1f - k);
                float d = Mathf.Abs(v - cy);
                float along = Smooth(0f, .08f, k) * Smooth(1f, .92f, k);
                float streak = .30f + .70f * Mathf.PerlinNoise(50f + streakPhase + (v - cy) * patchMm * 1.6f, 50f + k * 1.5f);
                float a = Smooth(.075f, .03f, d) * along * .14f * streak;
                if (a > .003f) Add(x, y, Grease, a);
            }
        // the rim: grease fades toward the patch's edge, never stopping at a ruled circle
        for (int y = 0; y < texels; y++)
            for (int x = 0; x < texels; x++)
            {
                float u = (x + .5f) / texels - .5f, v = (y + .5f) / texels - .5f;
                alpha[y * texels + x] *= Smooth(.5f, .42f, Mathf.Sqrt(u * u + v * v));
            }
    }

    // ---------- the pictures (Assets/Art/Grime/Resources/Grime, drawn by Tools/Blender/draw_grime_tiles.py; his to replace) ----------

    /// <summary>A picture's pixels on the CPU (a mask is composed from them), read once per file.</summary>
    sealed class Picture
    {
        public int side;
        public Color32[] px;
        public Color Sample(float u, float v)
        {
            if (u <= 0f || v <= 0f || u >= 1f || v >= 1f) return Color.clear;
            float fx = u * side - .5f, fy = v * side - .5f;
            int x0 = Mathf.Clamp(Mathf.FloorToInt(fx), 0, side - 1), y0 = Mathf.Clamp(Mathf.FloorToInt(fy), 0, side - 1);
            int x1 = Mathf.Min(x0 + 1, side - 1), y1 = Mathf.Min(y0 + 1, side - 1);
            float tx = Mathf.Clamp01(fx - x0), ty = Mathf.Clamp01(fy - y0);
            Color a = px[y0 * side + x0], b = px[y0 * side + x1], c = px[y1 * side + x0], d = px[y1 * side + x1];
            return Color.Lerp(Color.Lerp(a, b, tx), Color.Lerp(c, d, tx), ty);
        }
    }

    static readonly Dictionary<string, Picture> pictures = new Dictionary<string, Picture>();
    static readonly HashSet<string> picturesLooked = new HashSet<string>();
    /// <summary>The prints' ridges are this share of a print's square apart (16 of its 256 texels: Fix E2's files,
    /// Tools/Blender/draw_grime_tiles.py RIDGE_PERIOD).</summary>
    const float PrintRidgeShare = 16f / 256f;

    /// <summary>A picture from Resources by its resource name, or null when the file isn't there (looked for once).</summary>
    static Picture Load(string resource)
    {
        if (pictures.TryGetValue(resource, out Picture ready)) return ready;
        if (picturesLooked.Contains(resource)) return null;
        picturesLooked.Add(resource);
        var t = Resources.Load<Texture2D>(resource);
        if (t == null) return null;
        Color32[] px = ReadPixels(t);
        if (px == null || px.Length != t.width * t.height || t.width != t.height) return null;
        var p = new Picture { side = t.width, px = px };
        pictures[resource] = p;
        return p;
    }

    // The file's pixels: straight off a readable import (Assets/Editor/GrimeTextureImport marks the folder readable), else
    // read back through a render texture once (a few milliseconds, the first time only), so a file dropped in with any import
    // settings still composes a mask.
    static Color32[] ReadPixels(Texture2D t)
    {
        try
        {
            if (t.isReadable) return t.GetPixels32();
            RenderTexture rt = RenderTexture.GetTemporary(t.width, t.height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            RenderTexture was = RenderTexture.active;
            Graphics.Blit(t, rt);
            RenderTexture.active = rt;
            var copy = new Texture2D(t.width, t.height, TextureFormat.RGBA32, false, false);
            copy.ReadPixels(new Rect(0f, 0f, t.width, t.height), 0, 0);
            copy.Apply(false);
            RenderTexture.active = was;
            RenderTexture.ReleaseTemporary(rt);
            Color32[] px = copy.GetPixels32();
            Remove(copy);
            return px;
        }
        catch (System.Exception e)
        {
            Debug.LogWarning($"[Grime] couldn't read {t.name}'s pixels ({e.Message}): the stand-in painter draws this spot.");
            return null;
        }
    }

    /// <summary>How many print files are in (1 with none: the haze stands in).</summary>
    static int PrintCount
    {
        get
        {
            int n = 0;
            for (int i = 1; i <= PrintFiles; i++) if (Load(PrintResource + i) != null) n++;
            return Mathf.Max(1, n);
        }
    }

    /// <summary>The prints are the files (labs: a print is a real print, not the haze that stands in without them).</summary>
    public static bool PrintsLoaded
    {
        get
        {
            for (int i = 1; i <= PrintFiles; i++) if (Load(PrintResource + i) != null) return true;
            return false;
        }
    }

    /// <summary>The patches' pictures are in (labs): the dust patches and the caked grime.</summary>
    public static bool PatchesLoaded => Load(DustResource + "1") != null && Load(CakedResource + "1") != null;

    static Picture PrintPicture(int which)
    {
        int found = 0;
        for (int i = 1; i <= PrintFiles; i++)
        {
            Picture p = Load(PrintResource + i);
            if (p == null) continue;
            if (found == which) return p;
            found++;
        }
        return null;
    }

    static Picture PictureFor(Kind kind, Look look, int seed)
    {
        if (kind == Kind.Smudge) return null;
        string prefix = look == Look.Caked ? CakedResource : DustResource;
        int files = look == Look.Caked ? CakedFiles : DustFiles;
        int first = Mathf.Abs(seed % files) + 1;
        for (int k = 0; k < files; k++)
        {
            Picture p = Load(prefix + ((first - 1 + k) % files + 1));
            if (p != null) return p;
        }
        return null;
    }

    /// <summary>The grease of print <paramref name="which"/> at (u, v) in its square (0..1, bilinear; its colour and its alpha);
    /// clear outside it. With no file, a soft haze of noise (never rings) in the grease's colour.</summary>
    static Color PrintAt(Picture print, int which, float u, float v)
    {
        if (u <= 0f || v <= 0f || u >= 1f || v >= 1f) return Color.clear;
        if (print == null) return new Color(Grease.r, Grease.g, Grease.b, .35f + .3f * Mathf.PerlinNoise(u * 9f + which * 17f, v * 9f));
        return print.Sample(u, v);
    }

    void Blot(float cx, float cy, float r, Color c, float strength)
    {
        int x0 = Mathf.Max(0, (int)((cx - r + .5f) * texels) - 1), x1 = Mathf.Min(texels - 1, (int)((cx + r + .5f) * texels) + 1);
        int y0 = Mathf.Max(0, (int)((cy - r + .5f) * texels) - 1), y1 = Mathf.Min(texels - 1, (int)((cy + r + .5f) * texels) + 1);
        for (int y = y0; y <= y1; y++)
            for (int x = x0; x <= x1; x++)
            {
                float u = (x + .5f) / texels - .5f - cx, v = (y + .5f) / texels - .5f - cy;
                float d = Mathf.Sqrt(u * u + v * v);
                float a = Smooth(r, r * .4f, d) * strength;
                if (a > .003f) Add(x, y, c, a);
            }
    }

    void Set(int x, int y, Color c, float a)
    {
        int i = y * texels + x;
        alpha[i] = Mathf.Clamp01(a);
        pixels[i] = new Color32((byte)(c.r * 255f), (byte)(c.g * 255f), (byte)(c.b * 255f), 255);
    }

    void Add(int x, int y, Color c, float a)
    {
        int i = y * texels + x;
        float before = alpha[i];
        float after = Mathf.Clamp01(before + a * (1f - before));
        if (after <= 0f) return;
        // the colour mixes toward the new layer by how much it adds
        float w = before > 0f ? a * (1f - before) / after : 1f;
        Color32 p = pixels[i];
        pixels[i] = new Color32((byte)Mathf.Lerp(p.r, c.r * 255f, w), (byte)Mathf.Lerp(p.g, c.g * 255f, w), (byte)Mathf.Lerp(p.b, c.b * 255f, w), 255);
        alpha[i] = after;
    }

    static float Smooth(float from, float to, float x)
    {
        float t = Mathf.Clamp01((x - from) / (to - from));
        return t * t * (3f - 2f * t);
    }

    static float Rnd(System.Random rng) => (float)rng.NextDouble();

    // The mask's texels to the texture: at most 30 times a second while it changes (8 Nov 2026), at once when `force` says
    // (a repaint, the gold's first frame).
    void Upload(bool force = false)
    {
        if (!force && Time.unscaledTime - lastUploadAt < UploadEvery) return;
        // While "what's left" flashes, every speck still there shows at FlashFloor at least (Fix E3: 0.85, was 0.6), so the
        // tiniest is seen and the lemon reads as the outline's.
        for (int i = 0; i < alpha.Length; i++)
        {
            float a = Mathf.Clamp01(alpha[i]);
            if (flashing && a > .02f) a = Mathf.Max(a, FlashFloor);
            pixels[i].a = (byte)(a * 255f);
        }
        mask.SetPixels32(pixels);
        mask.Apply(mask.mipmapCount > 1, false);   // grease's mipmaps follow its mask (7 Nov 2026)
        dirty = false;
        lastUploadAt = Time.unscaledTime;
        Uploads++;
    }

    private void LateUpdate()
    {
        // Fix E3: the first paint, in the frame's shared budget (no frame pays for a whole device's masks at its arrival).
        if (pendingPaint && PaintTurn()) EnsurePainted();
        if (flashing && block != null && patchRenderer != null)
        {
            float t = Time.unscaledTime - flashFrom;
            // Fix E3 (his decision, "Lemon-gold like the outline"): the emission is the lemon (scene-linear, set as a vector: no
            // colour-space conversion), and the dirt's own colour goes to black under it as it rises (white again as it eases out,
            // so the dirt never reads black at the end), so what shows is the lemon alone.
            float k = Mathf.Clamp01(FlashLevel(t) / 1.5f);
            // 9 Nov 2026: after the post chain when BenchOutlinePass is there (the outline's exact lemon, no bloom: the glow's
            // material reads _GlowLevel and the mask); the emission's lemon only while it isn't.
            bool afterPost = glowMaterial != null && BenchOutlinePass.Ready;
            if (afterPost)
            {
                block.SetColor(EmissionId, Color.black);
                block.SetColor(BaseColorId, Color.white);
                block.SetFloat(GlowLevelId, k);
                flashingFrame = Time.frameCount;
            }
            else
            {
                block.SetVector(EmissionId, FlashLemon * k);
                block.SetColor(BaseColorId, new Color(1f - k, 1f - k, 1f - k, 1f));
                block.SetFloat(GlowLevelId, 0f);
            }
            if (t >= flashSeconds)
            {
                flashing = false;
                block.SetColor(EmissionId, Color.black);
                block.SetColor(BaseColorId, Color.white);
                block.SetFloat(GlowLevelId, 0f);
                dirty = true;          // the true mask again
            }
            patchRenderer.SetPropertyBlock(block);
        }
        if (dirty) Upload();
    }

    // ---------- the press pass, where the tool touches (§4.4.4) ----------

    /// <summary>
    /// The clean radius of <paramref name="tool"/> on this spot (metres, §4.4.5): the brush and the cloth 1.0 x the spot's radius
    /// (Wide Brush widens both), never under 10 px on screen at the spot's depth, never a core wider than the tool's contact.
    /// <paramref name="reach"/> widens it as Wide Brush does, the floor too (a pad's rub: BenchRules.PadRubReach).
    /// </summary>
    public float CleanRadius(ToolType tool, Camera cam, float reach = 1f)
    {
        reach = Mathf.Max(1f, reach);
        float upgrade = (UpgradeManager.Instance != null ? UpgradeManager.Instance.ScrubSpeedMultiplier : 1f) * reach;
        float floor = 0f;
        if (cam != null && !cam.orthographic)
        {
            float depth = Mathf.Max(.05f, Vector3.Dot(Centre - cam.transform.position, cam.transform.forward));
            floor = BenchRules.CleanFloorPx * reach * 2f * depth * Mathf.Tan(cam.fieldOfView * .5f * Mathf.Deg2Rad) / 1080f;
        }
        return BenchRules.CleanRadius(Radius, tool == ToolType.Cloth, upgrade, floor);
    }

    /// <summary>The point where a ray meets the spot's surface plane (the rub's contact: a tiny spot and a 15 fps jump both
    /// behave), or false when the ray runs along it.</summary>
    public bool Contact(Ray ray, out Vector3 point)
    {
        if (!awoke) Awake();
        var plane = new Plane(Normal, Centre);
        if (plane.Raycast(ray, out float enter) && enter > 0f) { point = ray.GetPoint(enter); return true; }
        point = Centre;
        return false;
    }

    /// <summary>True when a footprint of radius <paramref name="radius"/> at <paramref name="contact"/> overlaps the patch.</summary>
    public bool Under(Vector3 contact, float radius)
    {
        Vector2 p = PatchPoint(contact);
        Vector3 s = transform.lossyScale;
        float rx = Mathf.Abs(s.x) * .5f + radius, rz = Mathf.Abs(s.z) * .5f + radius;
        return p.x * p.x / (rx * rx) + p.y * p.y / (rz * rz) <= 1f;
    }

    /// <summary>
    /// One frame of the tool pressed on the spot: its footprint (a disc of <paramref name="radius"/>) sweeps from last frame's
    /// contact to <paramref name="contact"/> (the ray on the spot's plane), and takes the dirt along it (the press pass). True
    /// when dirt actually came off this frame (the caller sounds, rumbles and animates on that).
    /// </summary>
    public bool Pass(Vector3 contact, float radius)
    {
        if (!awoke) Awake();
        EnsurePainted();
        if (done || total <= 0f) return false;
        Vector3 from = hasLast && (lastWorld - contact).sqrMagnitude < .0025f ? lastWorld : contact;   // a jump across the bench is not a stroke
        bool newStroke = !hasLast;
        lastWorld = contact;
        hasLast = true;
        Vector2 a = PatchPoint(from), b = PatchPoint(contact);
        Vector2 ab = b - a;
        float length = ab.magnitude;
        if (length < 1e-6f) return false;
        // A new pass at a new contact, and at each turn of the stroke (the labs count the strokes a spot took).
        Vector2 dir = ab / length;
        if (newStroke || lastDirection != Vector2.zero && Vector2.Dot(dir, lastDirection) < -.2f) Passes++;
        lastDirection = dir;
        float strength = kind == Kind.Smudge ? BenchRules.ClothStrength : BenchRules.BrushStrength;
        passWatch.Restart();
        float removed = Erase(a, b, radius, strength);
        passWatch.Stop();
        LastPassMs = passWatch.Elapsed.TotalMilliseconds;
        if (LastPassMs > WorstPassMs) WorstPassMs = LastPassMs;
        // The finisher (§4.4.5): armed past ArmAt, it counts the footprint's travel over the spot.
        if (Armed) pathOver += TravelOverSpot(a, b);
        bool came = removed > total * .0012f;
        if (removed > 0f)
        {
            cleared += removed;
            dirty = true;
        }
        if (came)
        {
            Strokes++;
            LastTouch = contact;
            LastCameOffAt = Time.time;
            float now = Time.time;
            // Dust puffs where the brush lifts some, with its grains (grime.scrub: "dirt is coming off here"). The cloth's own
            // sound is its rub loop now (BenchFeel); cloth.wipe a frame is retired (Audio §7.3).
            if (kind == Kind.Dirt && now - lastPuffAt > .09f && Application.isPlaying) { lastPuffAt = now; Juice.Dust(contact); Sfx.Play("grime.scrub", contact); }
        }
        ReportProgress();
        if (Progress >= cleanAt) Clean(false);
        else if (Armed && BenchRules.Finished(pathOver, 2f * Radius, padRub)) Clean(false);
        return came;
    }

    /// <summary>A pad rubbing in place over the spot this frame (the stick held still): counts toward the finisher.</summary>
    public void RubInPlace(float seconds)
    {
        EnsurePainted();
        if (done || !Armed) return;
        padRub += Mathf.Max(0f, seconds);
        if (BenchRules.Finished(pathOver, 2f * Radius, padRub)) Clean(false);
    }

    /// <summary>The old stroke: the dirt under the tip from the last frame's point to <paramref name="at"/> (the labs' and older
    /// callers'; travel is ignored but for none at all). It is the press pass at the brush's or the cloth's clean radius.</summary>
    public bool Scrub(Vector3 at, float travelPixels)
    {
        if (!awoke) Awake();
        EnsurePainted();
        if (travelPixels <= 0f) { lastWorld = at; hasLast = true; return false; }
        return Pass(at, CleanRadius(Tool, Camera.main));
    }

    /// <summary>The stroke is over (the button let go, or the tool left the spot): the next press starts a new path.</summary>
    public void EndStroke()
    {
        hasLast = false;
        lastDirection = Vector2.zero;
    }

    /// <summary>
    /// A stroke that comes onto the spot from outside it: its path starts where the tool was the frame before, so the
    /// strip it crossed coming on is taken too. At a low frame rate the cursor lands well inside the spot in one frame,
    /// and a stroke that started there left that strip's dirt (9 Oct night: Bench 3 with Unity behind other windows left
    /// the brushed spot at 93 %, all of it along one side). Only the patch's own texels are touched, so the part of the
    /// path outside the spot takes nothing.
    /// </summary>
    public void StrokeFrom(Vector3 from)
    {
        lastWorld = from;
        hasLast = true;
    }

    // A world point on the patch, in metres across it from its middle (x along its local x, y along its local z).
    Vector2 PatchPoint(Vector3 world)
    {
        Vector3 s = transform.lossyScale;
        Vector3 p = transform.InverseTransformPoint(world);
        return new Vector2(p.x * Mathf.Abs(s.x), p.z * Mathf.Abs(s.z));
    }

    // The length of a segment (patch metres) that lies over the spot's disc.
    float TravelOverSpot(Vector2 a, Vector2 b)
    {
        Vector2 ab = b - a;
        float length = ab.magnitude;
        if (length < 1e-7f) return 0f;
        Vector2 dir = ab / length;
        float along = Vector2.Dot(-a, dir);
        float d = Mathf.Abs(dir.x * -a.y - dir.y * -a.x);
        return BenchRules.ChordShare(along, d, Radius, length) * 2f * Mathf.Sqrt(Mathf.Max(0f, Radius * Radius - d * d));
    }

    // The press pass along one segment (patch metres): each speck within r of it loses start x strength x falloff x its chord
    // share (BenchRules.ChordShare), grease smearing first. Returns the dirt removed (alpha, summed). The smear's blur moves
    // alpha from speck to speck along the stroke; it never removes any.
    float Erase(Vector2 a, Vector2 b, float radius, float strength)
    {
        Vector3 s = transform.lossyScale;
        float sx = Mathf.Max(1e-5f, Mathf.Abs(s.x)), sz = Mathf.Max(1e-5f, Mathf.Abs(s.z));
        Vector2 ab = b - a;
        float length = ab.magnitude;
        Vector2 dir = ab / Mathf.Max(1e-7f, length);
        float minX = Mathf.Min(a.x, b.x) - radius, maxX = Mathf.Max(a.x, b.x) + radius;
        float minZ = Mathf.Min(a.y, b.y) - radius, maxZ = Mathf.Max(a.y, b.y) + radius;
        int x0 = Mathf.Max(0, Mathf.FloorToInt((minX / sx + .5f) * texels)), x1 = Mathf.Min(texels - 1, Mathf.CeilToInt((maxX / sx + .5f) * texels));
        int y0 = Mathf.Max(0, Mathf.FloorToInt((minZ / sz + .5f) * texels)), y1 = Mathf.Min(texels - 1, Mathf.CeilToInt((maxZ / sz + .5f) * texels));
        if (x0 > x1 || y0 > y1) return 0f;
        // The smear's blur pulls from a sixty-fourth of the patch back along the stroke's main direction (one texel of the 64 it
        // was tuned on; grease's finer mask steps as many of its own, 7 Nov 2026, so the smear draws out as far as it did).
        int step = Mathf.Max(1, Mathf.RoundToInt(texels / (float)DirtTexels));
        int bx = Mathf.Abs(dir.x) >= Mathf.Abs(dir.y) ? (dir.x > 0f ? -step : step) : 0;
        int by = bx == 0 ? (dir.y > 0f ? -step : step) : 0;
        bool greasy = kind == Kind.Smudge;
        float removed = 0f;
        for (int y = y0; y <= y1; y++)
        {
            float pz = ((y + .5f) / texels - .5f) * sz;
            for (int x = x0; x <= x1; x++)
            {
                int i = y * texels + x;
                if (start[i] <= 0f) continue;
                float px = ((x + .5f) / texels - .5f) * sx;
                float rx = px - a.x, rz = pz - a.y;
                float along = rx * dir.x + rz * dir.y;
                float d = Mathf.Abs(rx * dir.y - rz * dir.x);
                float share = BenchRules.ChordShare(along, d, radius, length);
                if (share <= 0f) continue;
                float w = BenchRules.Falloff(d, radius) * share;
                if (w <= 0f) continue;
                float smearing = 0f, cleaning = w;
                if (greasy && smear[i] < 1f)
                {
                    BenchRules.SmearSplit(smear[i], w, out smearing, out cleaning);
                    smear[i] = Mathf.Min(1f, smear[i] + BenchRules.SmearGain * smearing);
                    if (smearing > 0f) Smear(i, x + bx, y + by, smearing);
                }
                float before = alpha[i];
                if (before <= 0f) continue;
                float after = Mathf.Max(0f, before - start[i] * BenchRules.Removed(strength, smearing, cleaning));
                if (after < .01f) after = 0f;
                alpha[i] = after;
                removed += before - after;
            }
        }
        return removed;
    }

    // Grease smeared: the speck whitens toward a haze (30 % over the whole smear), and its alpha is drawn out along the stroke
    // with the speck behind it (moved, not lost: the grade counts what came off, never what was spread).
    const float HazeR = 158f, HazeG = 148f, HazeB = 132f;   // 26 Oct 2026 (Art fixes) a26: the smeared grease's colour

    void Smear(int i, int bx, int by, float amount)
    {
        float k = Mathf.Clamp01(.3f * BenchRules.SmearGain * amount);
        Color32 p = pixels[i];
        // 26 Oct 2026 (Art fixes) a26: the haze is a see-through grey-brown, not near-white (242, 245, 247). The art audit, 23 Oct:
        // "one leftover smudge is a flat white cloud with a fuzzy edge. It looks like a sticker, while the rest of the dirt looks
        // real." White at the same opacity reads as paint on the dark glass; a warm grey-brown at it reads as grease you see through.
        pixels[i] = new Color32((byte)Mathf.Lerp(p.r, HazeR, k), (byte)Mathf.Lerp(p.g, HazeG, k), (byte)Mathf.Lerp(p.b, HazeB, k), 255);
        if (bx < 0 || bx >= texels || by < 0 || by >= texels) return;
        int j = by * texels + bx;
        if (start[j] <= 0f) return;
        float flow = .4f * Mathf.Clamp01(BenchRules.SmearGain * amount) * (alpha[j] - alpha[i]) * .5f;
        alpha[i] += flow;
        alpha[j] -= flow;
    }

    // Progress for the stuck timer: an event every 2 % (BenchWork, throttled).
    void ReportProgress()
    {
        if (Progress - lastReportedProgress < .02f) return;
        lastReportedProgress = Progress;
        JobBase job = GetComponentInParent<JobBase>();
        if (job != null) BenchWork.NoteProgress(job);
    }

    // ---------- under a cover (§4.6) ----------

    /// <summary>
    /// The cover of its job that lies over it now (seated or popped): the one that lists it as a fault beneath, or else the one
    /// whose box, grown inward by half its thickness, holds the spot's middle. Null when nothing covers it (or its cover is off).
    /// The picker, the glow and "what's left" never reach a spot under a cover. 8 Nov 2026: the job's covers are read once
    /// (they are its prefab's; none is added in Play), not found in the hierarchy every frame by every spot.
    /// </summary>
    public RemovablePart CoveredBy
    {
        get
        {
            if (covers == null)
            {
                JobBase job = GetComponentInParent<JobBase>();
                covers = job != null ? job.GetComponentsInChildren<RemovablePart>(true) : System.Array.Empty<RemovablePart>();
            }
            if (covers.Length == 0) return null;
            Vector3 middle = Centre;
            RemovablePart byGeometry = null;
            foreach (RemovablePart cover in covers)
            {
                if (cover == null || !cover.isActiveAndEnabled || cover.IsRemoved) continue;
                foreach (GameObject f in cover.FaultsBeneath) if (f == gameObject) return cover;
                if (byGeometry == null && Encloses(cover, middle)) byGeometry = cover;
            }
            return byGeometry;
        }
    }

    RemovablePart[] covers;

    // The cover's box, grown inward (away from its outside) by half its thickness, holds the point.
    static bool Encloses(RemovablePart cover, Vector3 world)
    {
        var box = cover.GetComponent<BoxCollider>();
        Vector3 centre = box != null ? box.center : Vector3.zero, size = box != null ? box.size : Vector3.one;
        Vector3 local = cover.transform.InverseTransformPoint(world) - centre;
        Vector3 inward = cover.transform.InverseTransformDirection(-cover.Outward).normalized;
        // The thin axis is the one most along the inward direction: the box grows that way by half its thickness (§4.6).
        Vector3 half = size * .5f;
        int thin = Mathf.Abs(inward.x) >= Mathf.Abs(inward.y) && Mathf.Abs(inward.x) >= Mathf.Abs(inward.z) ? 0 : Mathf.Abs(inward.y) >= Mathf.Abs(inward.z) ? 1 : 2;
        float grow = Mathf.Abs(half[thin]);      // half the thickness
        float lo = -Mathf.Abs(half[thin]), hi = Mathf.Abs(half[thin]);
        if (inward[thin] > 0f) hi += grow; else lo -= grow;
        for (int k = 0; k < 3; k++)
        {
            float v = local[k];
            if (k == thin) { if (v < lo || v > hi) return false; }
            else if (Mathf.Abs(v) > Mathf.Abs(half[k])) return false;
        }
        return true;
    }

    // ---------- what's left (§4.5: PowerWash's dirt indicator) ----------

    /// <summary>
    /// Lights the spot's dirt the outline's lemon-gold for <paramref name="seconds"/> (Fix E3): its faintest specks raised to be seen (alpha FlashFloor at least
    /// where there's any), the gold rising over 0.1 s, held to 0.5 s, easing out; only the dirt glows (its own alpha carries it).
    /// A second call restarts it. Unscaled time (a pause doesn't stop it).
    /// </summary>
    public void Flash(float seconds = 1.5f)
    {
        if (!awoke) return;   // Fix E3: never wakes a spot (it was never active: nothing of it is seen)
        EnsurePainted();
        if (done || block == null) return;
        flashFrom = Time.unscaledTime;
        flashSeconds = Mathf.Max(.6f, seconds);
        flashing = true;
        Upload(true);
    }

    /// <summary>The flash's gold now, 0..1.5 (labs).</summary>
    public float Flashed => flashing ? FlashLevel(Time.unscaledTime - flashFrom) : 0f;

    /// <summary>The assets this spot owns (its mask and its patch mesh), for the labs' census (DeviceGrime.OwnedAssets).</summary>
    public void OwnedAssets(HashSet<UnityEngine.Object> into)
    {
        if (mask != null) into.Add(mask);
        if (patch != null) into.Add(patch);
    }

    float FlashLevel(float t)
    {
        if (t < 0f || t >= flashSeconds) return 0f;
        if (t < .1f) return 1.5f * t / .1f;
        if (t < .5f) return 1.5f;
        float k = (t - .5f) / Mathf.Max(.01f, flashSeconds - .5f);
        return 1.5f * (1f - k) * (1f - k);
    }

    /// <summary>The middle of the dirt still drawn (its alpha-weighted centre, in the world): where a player's eye goes when
    /// a spot is half clean (the clumsy hand aims half its strokes there). The patch's middle when nothing is drawn.</summary>
    public Vector3 DirtLeftCentre
    {
        get
        {
            EnsurePainted();
            if (alpha == null || done) return Centre;
            float sx = 0f, sz = 0f, w = 0f;
            for (int y = 0; y < texels; y++)
                for (int x = 0; x < texels; x++)
                {
                    float a = alpha[y * texels + x];
                    if (a <= .02f) continue;
                    sx += ((x + .5f) / texels - .5f) * a;
                    sz += ((y + .5f) / texels - .5f) * a;
                    w += a;
                }
            return w > 0f ? transform.TransformPoint(new Vector3(sx / w, surfaceY, sz / w)) : Centre;
        }
    }

    /// <summary>What dirt is left, for the labs: how many texels still carry some, and where on the patch (texel box).</summary>
    public string Remaining()
    {
        EnsurePainted();
        if (alpha == null) return "unpainted";
        int n = 0, x0 = texels, x1 = -1, y0 = texels, y1 = -1;
        float left = 0f;
        for (int y = 0; y < texels; y++)
            for (int x = 0; x < texels; x++)
            {
                float a = alpha[y * texels + x];
                if (a <= .02f) continue;
                n++; left += a;
                x0 = Mathf.Min(x0, x); x1 = Mathf.Max(x1, x); y0 = Mathf.Min(y0, y); y1 = Mathf.Max(y1, y);
            }
        if (n == 0) return "nothing left";
        // a 16 x 16 map of what is left (0-9 tenths of the dirt painted there), top row first (each cell a sixteenth of the
        // mask a side, whatever its texels)
        var map = new System.Text.StringBuilder();
        for (int my = 15; my >= 0; my--)
        {
            map.Append('\n');
            for (int mx = 0; mx < 16; mx++)
            {
                float a = 0f, s0 = 0f;
                for (int y = my * texels / 16; y < (my + 1) * texels / 16; y++)
                    for (int x = mx * texels / 16; x < (mx + 1) * texels / 16; x++) { a += alpha[y * texels + x]; s0 += start[y * texels + x]; }
                map.Append(s0 <= .01f ? '.' : (char)('0' + Mathf.Clamp(Mathf.RoundToInt(9f * a / s0), 0, 9)));
            }
        }
        return $"{n} texels ({left / Mathf.Max(1e-6f, total):P1} of the dirt) in x {x0}..{x1}, y {y0}..{y1} of {texels}{map}";
    }

    /// <summary>
    /// Labs (Fix E2): the share of what was painted within <paramref name="radius"/> metres of the segment a-b (world, laid on
    /// the patch's plane; only the texels whose foot lies between a and b) that has come off, 0..1: the footprint's core of one
    /// pass, where the rule says what a pass takes (BenchRules: the cloth's first pass on grease 37 %, the brush's 65 %).
    /// <paramref name="counted"/> says how many texels were judged.
    /// </summary>
    public float ProgressAlong(Vector3 a, Vector3 b, float radius, out int counted)
    {
        counted = 0;
        if (!awoke) Awake();
        EnsurePainted();
        if (start == null || alpha == null) return 0f;
        Vector2 pa = PatchPoint(a), pb = PatchPoint(b), ab = pb - pa;
        float length = ab.magnitude;
        if (length < 1e-6f) return 0f;
        Vector2 dir = ab / length;
        Vector3 s = transform.lossyScale;
        float sx = Mathf.Max(1e-5f, Mathf.Abs(s.x)), sz = Mathf.Max(1e-5f, Mathf.Abs(s.z));
        float painted = 0f, off = 0f;
        for (int y = 0; y < texels; y++)
        {
            float pz = ((y + .5f) / texels - .5f) * sz;
            for (int x = 0; x < texels; x++)
            {
                int i = y * texels + x;
                if (start[i] <= 0f) continue;
                float px = ((x + .5f) / texels - .5f) * sx;
                float rx = px - pa.x, rz = pz - pa.y;
                float along = rx * dir.x + rz * dir.y;
                if (along < 0f || along > length) continue;
                if (Mathf.Abs(rx * dir.y - rz * dir.x) > radius) continue;
                counted++;
                painted += start[i];
                off += start[i] - Mathf.Max(0f, alpha[i]);
            }
        }
        return painted > 0f ? Mathf.Clamp01(off / painted) : 0f;
    }

    // ---------- the labs' hand: the whole spot at once ----------

    /// <summary>Takes amount/health of the dirt off evenly, everywhere (the old API: the labs, the Day 1 guide, the editor's
    /// checks): ten strokes of health/10 clean a spot, as they always did.</summary>
    public void Scrub(float amount)
    {
        if (!awoke) Awake();
        EnsurePainted();
        if (done || total <= 0f) return;
        float f = Mathf.Clamp01(amount / Mathf.Max(1f, scrubHealth));
        if (f <= 0f) return;
        float removed = 0f;
        for (int i = 0; i < alpha.Length; i++)
        {
            float before = alpha[i];
            if (before <= 0f) continue;
            float after = Mathf.Max(0f, before - start[i] * f);
            if (after < .01f) after = 0f;
            alpha[i] = after;
            removed += before - after;
        }
        cleared += removed;
        dirty = true;
        if (Application.isPlaying) Sfx.Play(kind == Kind.Smudge ? "cloth.wipe" : "grime.scrub", transform.position);
        if (Progress >= cleanAt) Clean(true);   // the hand that cleans a whole spot is a lab's or the guide's: gone at once, no fade to wait through
    }

    // ---------- clean ----------

    void Clean(bool instant)
    {
        if (done) return;
        done = true;
        // Fix E3: a spot cleaned while Help lights it lets the lemon go at once (its fade-out rides on the same colour).
        if (flashing && block != null)
        {
            flashing = false;
            block.SetColor(EmissionId, Color.black);
            block.SetColor(BaseColorId, Color.white);
            block.SetFloat(GlowLevelId, 0f);
            if (patchRenderer != null) patchRenderer.SetPropertyBlock(block);
        }
        Vector3 at = transform.position;
        if (Application.isPlaying)
        {
            Juice.Sparkle(at);
            if (kind == Kind.Smudge)
            {
                // The gleam sweeps the glass, across the patch and a little beyond, the way the player sees it, with its chime on
                // the same frame (T14). The cloth goes home by itself after its last spot (ToolPickup), so it sweeps clear glass.
                Camera cam = Camera.main;
                Vector3 across = cam != null ? Vector3.ProjectOnPlane(cam.transform.right, transform.up).normalized : transform.right;
                float half = Mathf.Max(Mathf.Abs(transform.lossyScale.x), Mathf.Abs(transform.lossyScale.z)) * .9f;
                Juice.Gleam(at - across * half, at + across * half, GleamAfter);
                Sfx.Play("cloth.gleam", at);
            }
            else Sfx.Play("grime.clean", at);
            BenchFeel.Pulse(.20f, .50f, .12f);
            JobBase job = GetComponentInParent<JobBase>();
            if (job != null) BenchWork.NoteTargetDone(job, this);
            if (instant || !gameObject.activeInHierarchy) Destroy(gameObject);
            else StartCoroutine(FadeAndGo());
        }
        else
        {
            // the editor's checks: gone at once (no frames to fade over)
            DestroyImmediate(gameObject);
        }
    }

    // The last of the dirt fades out through the block's colour (no mask uploads: 8 Nov 2026), then the spot goes.
    IEnumerator FadeAndGo()
    {
        var box = GetComponent<Collider>();
        if (box != null) box.enabled = false;
        if (dirty) Upload(true);
        for (float t = 0f; t < 1f; t += Time.deltaTime / .28f)
        {
            if (block != null && patchRenderer != null)
            {
                block.SetColor(BaseColorId, new Color(1f, 1f, 1f, 1f - t));
                patchRenderer.SetPropertyBlock(block);
            }
            yield return null;
        }
        Destroy(gameObject);
    }

    private void OnDestroy()
    {
        Remove(mask);
        Remove(patch);
    }

    static void Remove(Object o)
    {
        if (o == null) return;
        if (Application.isPlaying) Destroy(o); else DestroyImmediate(o);
    }

#if UNITY_EDITOR
    /// <summary>The build steps' hand on the private fields.</summary>
    public void Configure(Kind what, float dome = 0f)
    {
        kind = what;
        domeRadius = dome;
    }
#endif

    /// <summary>A drawn extra spot's hand on the private fields (DeviceDefinition, in Play, before it wakes): its kind, its look,
    /// no dome (the authored lens print keeps its own).</summary>
    public void ConfigureDrawn(Kind what, Look how)
    {
        kind = what;
        look = how;
        domeRadius = 0f;
        partName = null;
    }
}
