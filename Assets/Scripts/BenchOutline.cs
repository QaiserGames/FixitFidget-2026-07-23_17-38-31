using System.Collections.Generic;
using UnityEngine;

// ---------------------------------------------------------------------------
// THE OUTLINE ROUND A PART AT THE BENCH (the bench, v2; claude/bench-spec-v2.md §2.1)
//
// (BenchOutline, not Outline: UnityEngine.UI has an Outline of its own, and the recap phone uses it.)
//
// BenchOutline.Set(part, true) draws a white line round every mesh under `part` (a screw, a cover, a tool in its stand):
// each renderer gets a hull child drawn with "Fixit Fidget/Bench outline" (back faces, pushed out along the normals).
// The hull uses a copy of the mesh whose normals are smoothed across shared positions, because the parts are flat
// shaded (split normals) and a hull pushed along split normals opens at every edge. Hulls are kept and switched, not
// rebuilt, so hovering costs nothing after the first time. It replaces the old highlight, which tinted one renderer's
// material (fine for a cylinder, wrong for a model with four materials).
//
// A hull is shown and hidden with Renderer.forceRenderingOff, never Renderer.enabled. PlayerCarry remembers every renderer's
// `enabled` when Ace picks a device up and sets it back while he carries it and when he puts it down: a line lit at the
// moment of the pickup (E in the close-up takes the device mid-repair) would be switched on again every frame of the carry,
// a line round a cover in the café that nothing would ever switch off. forceRenderingOff is ours alone. A hull's bounds are
// its part's own (the same mesh, the same place), so DeviceBounds measures the device the same with them.
//
// TWO LAYERS, KEPT APART (8 Nov 2026, Round 6):
//   * THE POINTER'S (Set): white under the cursor, gold while a hold is under way (Busy). The hover and the hold, input
//     feedback, as before: one hull per renderer of the part, BaseWidth per metre of distance, drawn in the scene.
//   * THE GUIDE'S (Glow): THE ONE OUTLINE, round the whole device or the suggested tool, driven by BenchGlow. His 7 Nov verdict:
//     "the highlighting of the items now is just terrible when working on the bench idk, its like we went backwards, i loved
//     the highlight of the overal item but i just wanted it to be more apparent, yet we went backwards", and his call 4 (7 Nov,
//     approved as recommended): "outline only, the 2 Nov look at twice the weight with a soft glow and a slow breath, on the
//     device and the suggested tool; nothing drawn on parts". The 2 Nov look is two tones, a dark ink line against the thing
//     and a warm band outside it (the TWO TONES of 19 Oct: the ink carries the line on the pale pad and the yellow cloth, the
//     band on the slate mat). Made apparent, it is drawn in layers of the same hull, from the thing's edge outward, in pixels
//     at 1080p, measured on the picture he approved (/root/r6/targets/bench-outline-target.jpg: the band reads 9-10 px and the
//     glow fades out over about 10 px beyond it; 2 Nov's band was 5-6 px with 3 px of ink):
//       - the MASK: the thing's own footprint goes into the stencil, so nothing of the outline ever lands on the thing itself.
//         This is what 7 Nov got wrong: every piece's hull showed its band wherever it lay over the device (the crack lines
//         painted gold, a thin band per piece, the rim filled). One footprint, one outline round the whole of it;
//       - the INK: 0 to InkPx (2 px), GuideInk, opaque;
//       - the BAND: InkPx to BandPx (11 px: 9 px of band, about twice 2 Nov's), GuideBand (below), its alpha breathing from
//         BreathLow (0.85) to 1 and back every BreathSeconds (2 s, UiClock): never a scale, never a pulse;
//       - the GLOW: GuideBand's light added beyond the band in GlowRings (12) rings a pixel wide, out to GlowPx (23 px), each
//         ring the approved picture's falloff at its pixel (ONE RAMP, below), breathing with the band. Each pixel takes one ring
//         only (the stencil), the narrowest that reaches it.
//     All the guide's layers on a device are drawn Pull (2 %) of the distance nearer the eye, so the band shows along the
//     device's near edge (on 2 Nov the hull's bottom face lay under the mat there) and still goes behind a tool in the hand. A
//     tool lying in its stand isn't depth-tested at all (OVER THE STAND, below). The widths are kept at any lens zoom and any
//     screen size (the shader works them out from the projection). They are the guide's alone: Set never shows them, Glow
//     never shows the pointer's line, and where the two meet the pointer's white stays white (it marks the stencil before the
//     guide's layers draw).
//
// THE COLOUR, AFTER THE POST CHAIN (8 Nov 2026, Fix B2 of Round 6). The director's review of run 1, the phone on the mat: "The
// band reads sand (212,188,128): hue 43°, saturation 40 %", within 5-8 levels of the 7 Nov band he rejected, where "the target's
// band is lemon-gold (255,232,114)" and 2 Nov's line, the one he loved, "amber (214,188,77)"; "His ask was 'more apparent'. This
// line is wider and paler." The fix asked: "Make the band read about (250,225,105) with blue at most 110: at least 2 Nov's
// saturation at the target's brightness." Run 1 drew GuideSoft in the scene and the café's post chain made it sand; nothing
// drawn in the scene gets past mustard or sand, and an HDR colour that would gets bloomed onto the device (BenchOutlinePass's
// header has the numbers). So the guide's layers are drawn after the post chain by BenchOutlinePass whenever it is there
// (BenchOutlinePass.Ready, asked every frame the outline shows; the shader's "OutlineAfterPost" pass), and what is set here is
// what is on the screen:
//   * the band is GuideBand, #FFE75E (255,231,94). Over the slate mat it reads (248,225,101) at the breath's middle, (255,231,94)
//     at its top and (240,220,107) at its bottom: hue 51°, saturation 59-63 % (2 Nov's amber measures 60-64 %, run 1's sand 40 %),
//     the brightness of the approved picture; over the grey stand, (249,226,98) at the middle. Its blue stays under 110 all
//     through the breath, and within 12 levels of (250,225,105) all through it. (The director's two numbers pull apart a
//     little: at red 250, 2 Nov's 64 % needs blue 90, 15 under 105. This sits between, 2 Nov's saturation at the breath's top.)
//   * the ink is GuideInk exactly, (87,65,31): through the chain it read about (89,72,36), the same line.
//   * where BenchOutlinePass isn't there (BenchOutline then draws in the scene's forward pass, as before this fix), the band is
//     GuideSoft as in run 1: the outline never goes missing, it only loses its colour to the chain.
//
// ONE RAMP (Fix B2). The director, zoomed in on run 1: "it is four flat rings of 2–4 px each, 13–26 levels apart. At play size it
// reads as a soft halo with faint banding. The target's glow is one smooth ramp." Measured on 53 lines across the approved
// picture's edges, its glow is the band's light added to the mat (fitted that way it is within 1-5 levels a pixel from the
// third pixel out; an alpha blend toward the band misses by up to 19), falling .40, .27, .21, .18, .15, .12, .10, .08, .06, .05,
// .04, .03, .02 of it a pixel. So each ring takes the fitted falloff at its pixel (.0735 e^-(j-1)/0.3 + .3263 e^-(j-1)/4.9 for
// ring j, the last two eased to two thirds and a third so the ramp ends without an edge): over the mat its rings step 21 levels
// after the band's own edge, then 10 at most, and 3 into the mat; the approved picture's own steps are 25, 13, 7, 6, 6 (it is a
// pixel at a time too). Bench 3 reads the glow as 8-10 px (it stops at a 24-level change); it reaches 23 px from the edge (run
// 1's reached 22), the last of it 8 and 3 levels over the mat.
//
// OVER THE STAND (Fix B2). In run 1's 02b-the-tool: "Where the stand's crossbar crosses the screwdriver's blade (right side, x
// ≈374–380, y ≈455–480), the band drops to 3 px for about 10 px of its length and a grey sliver sits over the ink." The rest's
// far bar is 9 mm tall and 3 mm thick and the blade lies sunk in its V notch, its top 0.6 mm under the bar's (bench_tools.py:
// FAR_BAR, REST_TOOLS): along the close-up's view the bar stands 10-20 mm in front of the band's hull, more than Pull's 9 mm.
// So a tool lying in its stand (BenchGlow outlines a tool only there) gets the same layers with no depth test and no depth
// written (StandMaterials). The mask still keeps every layer off the tool itself, its whole footprint, the part under the bar
// too: the band hugs the tool all round and runs over the bar, and the bar still crosses the blade. Nothing else stands in front
// of a tool in its stand from the close-up's camera (the device lies on the mat, a held tool hovers a few mm off what is under
// the cursor; one flying home passes through it for a moment). The device keeps its depth test: its band still goes behind a
// tool in the hand.
//
// THE OUTLINE CLOSES ONLY ON A READABLE MESH (7 Nov 2026, fix 3.10; his M59 "on the screwdriver specifically does not look
// good"): the hull's copy needs the mesh's data to smooth its normals; a mesh the kit imported without Read/Write is hulled as it
// is, and its line opens at every hard edge, in slivers. The kit's import makes every model the outline can touch readable
// (BlenderKitSteps.Configure, and Fixit Fidget › Bench › Bench outline 1 for the models already in his project); Bench 3 fails on
// any mesh under a tool or a device that still can't be read. (7 Nov's band sized to each piece, ThinBand and the island
// thickness in UV channel 7, came out on 8 Nov with the bands per piece: there is one band round the whole thing now.)
// ---------------------------------------------------------------------------
public static class BenchOutline
{
    public static readonly Color Hover = Color.white;
    public static readonly Color Busy = new Color(1f, .82f, .35f);       // a hold under way
    /// <summary>The guide's warm amber (#FFB238; 19 Oct, in place of the mint that vanished on the pale pad and the cloth): the
    /// HUD's "next" (the notebook's pins, the night's pointer). Never red: red reads as "wrong".</summary>
    public static readonly Color Guide = new Color(1f, .698f, .22f);
    /// <summary>The amber's bright end (#FFD27A): the one outline's band and glow when it is drawn in the scene, through the post
    /// chain (8 Nov 2026, Round 6; since Fix B2 only where BenchOutlinePass isn't there: the header says why).</summary>
    public static readonly Color GuideSoft = new Color(1f, .824f, .478f);
    /// <summary>The one outline's lemon-gold (#FFE75E: 255, 231, 94), its band and its glow, drawn after the post chain so the
    /// screen shows exactly this, blended by the breath (8 Nov 2026, Fix B2: the header says why).</summary>
    public static readonly Color GuideBand = new Color(1f, 231f / 255f, 94f / 255f);
    /// <summary>The dark line against the outlined thing: the skin's ink, warmed a quarter of the way toward the amber (about 70 %
    /// ink), so it reads as the band's own shadow, not a black ring.</summary>
    public static readonly Color GuideInk = Color.Lerp(UiSkin.Ink, Guide, .25f);
    /// <summary>"What's left" gold (PowerWash's yellow): the skin's gold, kept for anything that names it.</summary>
    public static readonly Color Left = UiSkin.Gold;
    /// <summary>The hover line's width, per metre from the camera (the shader's own default).</summary>
    public const float BaseWidth = .0035f;

    /// <summary>The one outline's layers, in pixels at 1080p from the outlined thing's edge outward (8 Nov 2026, his call 4,
    /// measured on bench-outline-target.jpg): the ink to InkPx, the band to BandPx, the glow to GlowPx.</summary>
    public const float InkPx = 2f, BandPx = 11f, GlowPx = 23f;
    /// <summary>The breath (8 Nov 2026): the band's alpha from BreathLow to 1 and back, once every BreathSeconds.</summary>
    public const float BreathLow = .85f, BreathSeconds = 2f;
    /// <summary>The guide's layers on a device are drawn this share of the distance nearer the eye (depth only; the header says
    /// why).</summary>
    public const float Pull = .02f;
    /// <summary>The glow's rings, a pixel wide each at 1080p, from BandPx out to GlowPx (Fix B2: one ramp, not four steps).</summary>
    public const int GlowRings = 12;
    // Each ring's share of GuideBand's light: ring j (1-based) covers BandPx + j - 1 to BandPx + j px, the approved picture's
    // falloff at its pixel (the header: ONE RAMP).
    static readonly float[] GlowStrengths = { .400f, .269f, .217f, .177f, .144f, .118f, .096f, .078f, .064f, .052f, .028f, .011f };

    /// <summary>Labs (Fix B2): at 0 to 1 the breath holds there (the band's alpha) instead of BenchGlow's, for photos and colour
    /// reads at a known point of it (the director's colours are at its middle, (BreathLow + 1) / 2); below 0, off. Put back to
    /// -1 by whoever set it.</summary>
    public static float LabBreath = -1f;

    // The stencil bits (URP leaves the values 1, 2, 4 and 8 to its users): InsideBit, the outlined thing's footprint (the mask); DrawnBit, a pixel
    // the outline (or the pointer's line) has coloured. (One URP option takes the same two: LOD cross-fade's "2x2 Stencil"
    // dithering. The café's pipeline assets use blue noise; were that switched, a cross-fading model would stencil the bench.)
    const int InsideBit = 8, DrawnBit = 4;
    // The draw order: the pointer's line, the mask, the ink, the band, then the glow's rings, narrowest first (opaque queue, after
    // the bench's own geometry, before anything see-through, when drawn in the scene; the same order after the post chain).
    const int PointerQueue = 2003, MaskQueue = 2004, InkQueue = 2005, BandQueue = 2006, GlowQueue = 2007;
    // A renderer's guide layers: the mask, the ink, the band, the glow's rings.
    const int LayerCount = 3 + GlowRings;
    // The scene's forward pass: what URP draws with the opaque geometry (the shader's "Outline").
    const string ScenePass = "UniversalForward";

    static readonly int ColourId = Shader.PropertyToID("_Color");
    static readonly int WidthId = Shader.PropertyToID("_Width");
    static readonly int XRayId = Shader.PropertyToID("_XRay");

    // ------------------------------------------------------------------ state

    // One part's pointer line: a hull per renderer under it (beside the renderer it outlines).
    sealed class Lines
    {
        public readonly List<MeshRenderer> hulls = new List<MeshRenderer>();
        public readonly List<Renderer> sources = new List<Renderer>();
        public bool pointer;
        public Color pointerColour = Hover;
        public float pointerWidth = 1f;
        public bool pointerXRay;
        // What was last put on the hulls, so an unchanged call costs nothing.
        public bool shownOn;
        public Color shownColour;
        public float shownWidth = -1f;
        public bool shownXRay;
    }

    // One thing's guide outline: per renderer under it, its layers (mask, ink, band, glow rings), each a hull of its own.
    sealed class GuideHulls
    {
        public readonly List<Renderer> sources = new List<Renderer>();
        public readonly List<MeshRenderer[]> layers = new List<MeshRenderer[]>();
        public bool on;
        public float scannedAt = -10f;
        // A tool lying in its stand: its layers are StandMaterials, drawn over the stand's bars (the header: OVER THE STAND).
        public bool overStand;
    }

    static Material material;                    // the pointer's
    static Material[] guideMaterials;            // the guide's layers on a device, in LayerCount order: depth-tested, pulled
    static Material[] standMaterials;            // the same on a tool in its stand: no depth test, no depth written
    static bool afterPost, modeSet;              // where the guide's layers draw: after the post chain, or in the scene
    static int guideFrame = -1;                  // the last frame an outline was on (BenchOutlinePass reads it)
    static MaterialPropertyBlock block;
    static readonly Dictionary<Mesh, Mesh> smoothed = new Dictionary<Mesh, Mesh>();
    static readonly Dictionary<GameObject, Lines> targets = new Dictionary<GameObject, Lines>();
    static readonly Dictionary<GameObject, GuideHulls> guides = new Dictionary<GameObject, GuideHulls>();
    static readonly List<GameObject> gone = new List<GameObject>();
    static readonly List<Renderer> found = new List<Renderer>();
    static float breathAlpha = 1f;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        // A Play session without a domain reload keeps statics: last session's hulls went with its scene.
        smoothed.Clear();
        targets.Clear();
        guides.Clear();
        material = null;
        guideMaterials = null;
        standMaterials = null;
        afterPost = false;
        modeSet = false;
        guideFrame = -1;
        block = null;
        breathAlpha = 1f;
        LabBreath = -1f;
    }

    // ------------------------------------------------------------------ the pointer's layer (the hover, a hold)

    /// <summary>Draws the white outline round everything under <paramref name="target"/>, or takes it away.</summary>
    public static void Set(GameObject target, bool on) => Set(target, on, Hover, 1f, false);

    public static void Set(GameObject target, bool on, Color colour) => Set(target, on, colour, 1f, false);

    /// <summary>
    /// The pointer's line: <paramref name="colour"/>, <paramref name="widthScale"/> times the hover's width, dashed where
    /// hidden when <paramref name="xray"/>. Drawn before the guide's outline: where they meet, the pointer's colour stays.
    /// </summary>
    public static void Set(GameObject target, bool on, Color colour, float widthScale, bool xray)
    {
        Lines lines = For(target, on);
        if (lines == null) return;
        lines.pointer = on;
        if (on)
        {
            lines.pointerColour = colour;
            lines.pointerWidth = widthScale;
            lines.pointerXRay = xray;
        }
        Apply(lines);
    }

    /// <summary>The pointer's line is on <paramref name="target"/> (hovered or held).</summary>
    public static bool PointerOn(GameObject target) => target != null && targets.TryGetValue(target, out Lines lines) && lines.pointer;

    // ------------------------------------------------------------------ the guide's layer: the one outline (BenchGlow)

    /// <summary>
    /// The one outline round the whole of <paramref name="target"/> (every readable mesh under it now, as one footprint: the
    /// header), or off. Called every frame while it is on: pieces that left the thing since (a screw in its cup, the cover in
    /// its well) lose their part of it, pieces that came back or joined it (the fresh part seated) get theirs (looked for
    /// twice a second), and nothing is allocated once its hulls are made.
    /// </summary>
    public static void Glow(GameObject target, bool on)
    {
        if (target == null) return;
        if (!guides.TryGetValue(target, out GuideHulls guide))
        {
            if (!on) return;
            TidyGuides();
            guide = new GuideHulls();
            // A tool lying in its stand is outlined over the stand, never under its bars (the header: OVER THE STAND).
            guide.overStand = target.GetComponent<ToolPickup>() != null;
            guides[target] = guide;
        }
        if (on)
        {
            guideFrame = Time.frameCount;
            UseMode();
            if (Time.unscaledTime - guide.scannedAt >= .5f) Scan(target, guide);
        }
        guide.on = on;
        Transform root = target.transform;
        for (int i = 0; i < guide.sources.Count; i++)
        {
            Renderer source = guide.sources[i];
            // A piece shown and on the thing now: switched off (a fault's other parts, a carried device's hidden pieces) or
            // gone from under it (unparented to its cup, the well or the tray) has no outline of its own.
            bool shown = on && source != null && source.enabled && !source.forceRenderingOff
                         && source.gameObject.activeInHierarchy && source.transform.IsChildOf(root);
            MeshRenderer[] set = guide.layers[i];
            for (int k = 0; k < set.Length; k++)
            {
                MeshRenderer hull = set[k];
                if (hull != null && hull.forceRenderingOff == shown) hull.forceRenderingOff = !shown;
            }
        }
    }

    /// <summary>The breath this frame (BenchGlow, from UiClock): the band's alpha, BreathLow to 1; the glow follows it. While
    /// LabBreath is 0 to 1, that instead.</summary>
    public static void Breathe(float alpha)
    {
        if (LabBreath >= 0f) alpha = LabBreath;
        alpha = Mathf.Clamp(alpha, 0f, 1f);
        if ((guideMaterials == null && standMaterials == null) || Mathf.Approximately(alpha, breathAlpha)) { breathAlpha = alpha; return; }
        breathAlpha = alpha;
        SetBreath(guideMaterials, alpha);
        SetBreath(standMaterials, alpha);
    }

    /// <summary>The band's alpha now (labs).</summary>
    public static float BreathAlpha => breathAlpha;

    /// <summary>Whether <paramref name="target"/>'s one outline is on now (labs).</summary>
    public static bool Glowing(GameObject target) => target != null && guides.TryGetValue(target, out GuideHulls guide) && guide.on;

    /// <summary>An outline is on this frame (BenchOutlinePass queues itself on the camera only then).</summary>
    public static bool GuideShowing => guideFrame == Time.frameCount;

    /// <summary>The guide's layers draw after the post chain now, in GuideBand exactly (labs; false: in the scene, through the
    /// chain, in GuideSoft).</summary>
    public static bool DrawnAfterPost => afterPost;

    /// <summary>The hulls are children of the part's renderers: when a part's mesh changes, throw them away (both layers').</summary>
    public static void Forget(GameObject target)
    {
        if (target == null) return;
        if (targets.TryGetValue(target, out Lines lines))
        {
            foreach (MeshRenderer hull in lines.hulls) if (hull != null) Object.Destroy(hull.gameObject);
            targets.Remove(target);
        }
        if (guides.TryGetValue(target, out GuideHulls guide))
        {
            foreach (MeshRenderer[] set in guide.layers)
                foreach (MeshRenderer hull in set) if (hull != null) Object.Destroy(hull.gameObject);
            guides.Remove(target);
        }
    }

    // ------------------------------------------------------------------ drawing the pointer's line

    static Lines For(GameObject target, bool create)
    {
        if (target == null) return null;
        if (targets.TryGetValue(target, out Lines lines)) return lines;
        if (!create) return null;
        Tidy();
        lines = Build(target);
        targets[target] = lines;
        return lines;
    }

    static void Apply(Lines lines)
    {
        bool on = lines.pointer;
        Color colour = lines.pointerColour;
        float width = lines.pointerWidth;
        bool xray = lines.pointerXRay;
        bool changed = on != lines.shownOn || on && (colour != lines.shownColour || !Mathf.Approximately(width, lines.shownWidth) || xray != lines.shownXRay);
        lines.shownOn = on;
        lines.shownColour = colour;
        lines.shownWidth = width;
        lines.shownXRay = xray;
        if (on)
        {
            if (block == null) block = new MaterialPropertyBlock();
            block.Clear();
            block.SetColor(ColourId, colour);
            block.SetFloat(WidthId, BaseWidth * Mathf.Max(.1f, width));
            block.SetFloat(XRayId, xray ? 1f : 0f);
        }
        for (int i = 0; i < lines.hulls.Count; i++)
        {
            MeshRenderer hull = lines.hulls[i];
            Renderer source = lines.sources[i];
            if (hull == null) continue;
            // A part's mesh switched off (a fault's other parts, a carried device's hidden pieces) has no line of its own.
            bool shown = on && source != null && source.enabled && source.gameObject.activeInHierarchy;
            bool wasHidden = hull.forceRenderingOff;
            if (wasHidden == shown) hull.forceRenderingOff = !shown;
            // A hull coming back (its part shown again) gets the look too, not the last one it had.
            if (shown && (changed || wasHidden)) hull.SetPropertyBlock(block);
        }
    }

    static Lines Build(GameObject target)
    {
        var lines = new Lines();
        found.Clear();
        // Inactive pieces too: one shown later (a fresh part presented on its pad) is outlined from the hulls made now.
        target.GetComponentsInChildren(true, found);
        foreach (Renderer source in found)
        {
            if (!Hullable(source, out Mesh mesh)) continue;
            lines.hulls.Add(Hull("Outline (bench)", source, mesh, PointerMaterial));
            lines.sources.Add(source);
        }
        found.Clear();
        return lines;
    }

    // ------------------------------------------------------------------ building the guide's outline

    // The renderers under the thing now that have no layers yet get theirs (inactive pieces too: one shown later is outlined from
    // the layers made now). A renderer that left keeps its layers, hidden while it is away (Glow).
    static void Scan(GameObject target, GuideHulls guide)
    {
        guide.scannedAt = Time.unscaledTime;
        found.Clear();
        target.GetComponentsInChildren(true, found);
        Material[] layers = guide.overStand ? StandMaterials : GuideMaterials;
        foreach (Renderer source in found)
        {
            if (guide.sources.Contains(source) || !Hullable(source, out Mesh mesh)) continue;
            // A dirt spot is a patch lying on the device, not its shape: its mask would cut a notch in the band wherever a patch
            // overhangs an edge (and its band layers draw nothing: a one-sided patch has no back to show).
            if (source.GetComponent<GrimeSpot>() != null) continue;
            var set = new MeshRenderer[LayerCount];
            for (int k = 0; k < LayerCount; k++) set[k] = Hull(LayerName(k), source, mesh, layers[k]);
            guide.sources.Add(source);
            guide.layers.Add(set);
        }
        found.Clear();
        for (int i = guide.sources.Count - 1; i >= 0; i--)
        {
            if (guide.sources[i] != null) continue;
            // Its renderer was destroyed (a scrapped part), and its layers with it (they were its children).
            guide.sources.RemoveAt(i);
            guide.layers.RemoveAt(i);
        }
    }

    static string LayerName(int k) => k switch
    {
        0 => "Outline (bench guide, mask)",
        1 => "Outline (bench guide, ink)",
        2 => "Outline (bench guide, band)",
        _ => "Outline (bench guide, glow " + (k - 2) + ")",
    };

    // ------------------------------------------------------------------ what gets a hull

    /// <summary>
    /// The renderers the outline draws a hull for, and their meshes: a mesh renderer (or the skinned one of a keyed model), not a
    /// hull itself, not under a job tag, not a text, not a dust coat. One rule for the outline, the labs (Bench 3: every one of
    /// them must be readable, or its line opens at every edge) and the editor's Bench outline 1 (which makes their models readable).
    /// </summary>
    public static bool Hullable(Renderer source, out Mesh mesh)
    {
        mesh = null;
        if (source == null || source.GetComponent<BenchOutlineHull>() != null) return false;
        // Not a job tag nor a text (DeviceBounds' rule): the whole device's outline is round the device, not its tag.
        if (source.GetComponentInParent<JobMarker>(true) != null || source.GetComponent<TMPro.TMP_Text>() != null) return false;
        // 8 Nov 2026 (Round 6, E's dirt): a dust coat is a child renderer sharing its mesh's own shape, the dust on it, not a
        // piece of the device. Looked for by its type's name, so this file reads the same whether or not E's DustCoat is in the
        // build.
        if (IsDustCoat(source)) return false;
        // The brush and the held cloth have keys since 14 Oct: Unity draws them with a SkinnedMeshRenderer and no MeshFilter
        // (the imports builder's 5.1). Only mesh renderers get a hull, never a sprite, a line or particles.
        if (source is SkinnedMeshRenderer skinned) mesh = skinned.sharedMesh;
        else if (source is MeshRenderer) { MeshFilter filter = source.GetComponent<MeshFilter>(); if (filter != null) mesh = filter.sharedMesh; }
        return mesh != null;
    }

    static readonly List<MonoBehaviour> behaviours = new List<MonoBehaviour>();

    static bool IsDustCoat(Renderer source)
    {
        source.GetComponents(behaviours);
        bool coat = false;
        foreach (MonoBehaviour b in behaviours)
            if (b != null && b.GetType().Name == "DustCoat") { coat = true; break; }
        behaviours.Clear();
        return coat;
    }

    /// <summary>Every mesh the outline would draw round under <paramref name="target"/> (inactive pieces too), into
    /// <paramref name="into"/> (cleared first; each mesh once).</summary>
    public static void OutlinedMeshes(GameObject target, List<Mesh> into)
    {
        into.Clear();
        if (target == null) return;
        var renderers = new List<Renderer>();
        target.GetComponentsInChildren(true, renderers);
        foreach (Renderer r in renderers)
            if (Hullable(r, out Mesh mesh) && !into.Contains(mesh)) into.Add(mesh);
    }

    /// <summary>The hull's copy of <paramref name="source"/> is a smoothed copy (the source was readable), so its line closes
    /// (labs).</summary>
    public static bool Measured(Mesh source) => source != null && smoothed.TryGetValue(source, out Mesh hull) && hull != null && hull != source;

    // One hull renderer beside a source renderer: its smoothed mesh in `layer`, hidden until it is asked for.
    static MeshRenderer Hull(string name, Renderer source, Mesh mesh, Material layer)
    {
        var go = new GameObject(name);
        go.hideFlags = HideFlags.HideAndDontSave | HideFlags.NotEditable;
        go.layer = source.gameObject.layer;
        go.transform.SetParent(source.transform, false);
        go.transform.localPosition = Vector3.zero;
        go.transform.localRotation = Quaternion.identity;
        go.transform.localScale = Vector3.one;
        go.AddComponent<BenchOutlineHull>();
        Mesh hullMesh = Smoothed(mesh);
        go.AddComponent<MeshFilter>().sharedMesh = hullMesh;
        var renderer = go.AddComponent<MeshRenderer>();
        int subMeshes = Mathf.Max(1, hullMesh.subMeshCount);
        var materials = new Material[subMeshes];
        for (int i = 0; i < subMeshes; i++) materials[i] = layer;
        renderer.sharedMaterials = materials;
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        renderer.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
        renderer.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
        // Enabled for good; shown and hidden by forceRenderingOff (the header says why).
        renderer.forceRenderingOff = true;
        renderer.enabled = true;
        return renderer;
    }

    // ------------------------------------------------------------------ the materials

    static Shader OutlineShader
    {
        get
        {
            Shader shader = Shader.Find("Fixit Fidget/Bench outline");
            if (shader == null) shader = Shader.Find("Universal Render Pipeline/Unlit");   // a wrong but visible fallback
            return shader;
        }
    }

    // The pointer's line: the shader's own defaults (back faces, depth tested and written, opaque), marking DrawnBit where it
    // draws so the guide's layers leave its pixels alone; drawn first, always in the scene (never after the post chain: its white
    // is the hover's look as it always was).
    static Material PointerMaterial
    {
        get
        {
            if (material != null) return material;
            material = new Material(OutlineShader) { name = "Bench outline (runtime)", hideFlags = HideFlags.HideAndDontSave };
            material.SetColor(ColourId, Hover);
            Stencil(material, DrawnBit, 255, DrawnBit, UnityEngine.Rendering.CompareFunction.Always, UnityEngine.Rendering.StencilOp.Replace);
            material.SetShaderPassEnabled(BenchOutlinePass.LightMode, false);
            material.renderQueue = PointerQueue;
            return material;
        }
    }

    // The guide's layers (the header): on a device, and on a tool in its stand.
    static Material[] GuideMaterials => guideMaterials ??= MakeGuide(false);
    static Material[] StandMaterials => standMaterials ??= MakeGuide(true);

    // The mask, the ink, the band, the glow's rings. `overStand`: none of them depth-tested or writing depth (the header: OVER
    // THE STAND); otherwise the band and the ink are depth-tested and written, the glow tested, all of them pulled.
    static Material[] MakeGuide(bool overStand)
    {
        BenchOutlinePass.Hook();
        Shader shader = OutlineShader;
        var layers = new Material[LayerCount];
        string place = overStand ? ", over the stand" : "";

        // The mask: the thing's own shape (no push, no pull), its whole footprint whatever is in front of it, both faces; no
        // colour, no depth.
        Material mask = Layer(shader, "mask" + place, MaskQueue, 0f, 0f, Color.clear);
        mask.SetFloat("_Cull", (float)UnityEngine.Rendering.CullMode.Off);
        mask.SetFloat("_ZTest", (float)UnityEngine.Rendering.CompareFunction.Always);
        mask.SetFloat("_ZWrite", 0f);
        mask.SetFloat("_ColorMask", 0f);
        Stencil(mask, InsideBit, 255, InsideBit, UnityEngine.Rendering.CompareFunction.Always, UnityEngine.Rendering.StencilOp.Replace);
        layers[0] = mask;

        // The ink and the band: back faces, depth tested and written; the band's alpha breathes.
        layers[1] = Layer(shader, "ink" + place, InkQueue, InkPx, Pull, GuideInk);
        Material band = Layer(shader, "band" + place, BandQueue, BandPx, Pull, GuideBand);
        band.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
        band.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        layers[2] = band;

        // The glow: light added (its alpha the ring's share of the band's colour), no depth written, narrowest ring first, each a
        // pixel wider than the last.
        for (int k = 0; k < GlowRings; k++)
        {
            float edge = BandPx + (k + 1) * (GlowPx - BandPx) / GlowRings;
            Material glow = Layer(shader, "glow " + (k + 1) + place, GlowQueue + k, edge, Pull, GuideBand);
            glow.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            glow.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.One);
            glow.SetFloat("_ZWrite", 0f);
            layers[3 + k] = glow;
        }

        if (overStand)
            for (int k = 1; k < LayerCount; k++)
            {
                layers[k].SetFloat("_ZTest", (float)UnityEngine.Rendering.CompareFunction.Always);
                layers[k].SetFloat("_ZWrite", 0f);
            }

        // Where they draw (the scene's pass, or after the post chain) and their colours now.
        ApplyMode(layers);
        return layers;
    }

    // One guide layer: pushed out WidthPx at 1080p, pulled `pull` of the distance toward the eye, drawn only where neither
    // InsideBit nor DrawnBit is set and setting DrawnBit (Invert on a bit the test just found clear), the x-ray pass off.
    static Material Layer(Shader shader, string name, int queue, float widthPx, float pull, Color colour)
    {
        var m = new Material(shader) { name = "Bench outline, guide " + name + " (runtime)", hideFlags = HideFlags.HideAndDontSave };
        m.SetColor(ColourId, colour);
        m.SetFloat(WidthId, 0f);
        m.SetFloat("_WidthPx", widthPx);
        m.SetFloat("_Pull", pull);
        m.SetFloat(XRayId, 0f);
        Stencil(m, 0, InsideBit | DrawnBit, DrawnBit, UnityEngine.Rendering.CompareFunction.Equal, UnityEngine.Rendering.StencilOp.Invert);
        m.SetShaderPassEnabled("SRPDefaultUnlit", false);
        m.renderQueue = queue;
        return m;
    }

    static void Stencil(Material m, int reference, int readMask, int writeMask, UnityEngine.Rendering.CompareFunction test, UnityEngine.Rendering.StencilOp pass)
    {
        m.SetFloat("_StencilRef", reference);
        m.SetFloat("_StencilReadMask", readMask);
        m.SetFloat("_StencilWriteMask", writeMask);
        m.SetFloat("_StencilComp", (float)test);
        m.SetFloat("_StencilPass", (float)pass);
    }

    // Where the guide's layers draw from this frame on: after the post chain while BenchOutlinePass is there for the main camera,
    // in the scene's forward pass otherwise (the header: THE COLOUR). Asked every frame an outline shows; switches only on a
    // change.
    static void UseMode()
    {
        bool want = BenchOutlinePass.Ready;
        if (modeSet && want == afterPost) return;
        afterPost = want;
        modeSet = true;
        ApplyMode(guideMaterials);
        ApplyMode(standMaterials);
    }

    // One set of layers into the current mode: exactly one of the shader's two outline passes on (the hidden pass stays off), and
    // the mode's colour on the band and the glow.
    static void ApplyMode(Material[] layers)
    {
        if (layers == null) return;
        foreach (Material m in layers)
        {
            if (m == null) continue;
            m.SetShaderPassEnabled(ScenePass, !afterPost);
            m.SetShaderPassEnabled(BenchOutlinePass.LightMode, afterPost);
        }
        SetBreath(layers, breathAlpha);
    }

    // The breath on a set of shared layers: the band's alpha, and the glow's strengths times the same, in the mode's colour
    // (GuideBand after the post chain, GuideSoft in the scene).
    static void SetBreath(Material[] layers, float alpha)
    {
        if (layers == null || layers.Length < LayerCount) return;
        Color colour = afterPost ? GuideBand : GuideSoft;
        if (layers[2] != null) layers[2].SetColor(ColourId, new Color(colour.r, colour.g, colour.b, alpha));
        for (int k = 0; k < GlowRings; k++)
            if (layers[3 + k] != null) layers[3 + k].SetColor(ColourId, new Color(colour.r, colour.g, colour.b, GlowStrengths[k] * alpha));
    }

    // ------------------------------------------------------------------ the hull's mesh

    // A copy of the mesh with one normal per position (the average of the faces that meet there), so the hull stays closed on a
    // flat-shaded part, and its triangles in one sub-mesh (a hull has one material: one draw a layer, not one a sub-mesh). Shared
    // across parts and layers that share a mesh.
    static Mesh Smoothed(Mesh source)
    {
        if (smoothed.TryGetValue(source, out Mesh ready) && ready != null) return ready;
        Mesh copy;
        if (!source.isReadable)
        {
            copy = source;      // can't read it (an imported mesh without Read/Write): the hull uses the mesh as it is
        }
        else
        {
            copy = Object.Instantiate(source);
            copy.name = source.name + " (outline)";
            copy.hideFlags = HideFlags.HideAndDontSave;
            Vector3[] vertices = copy.vertices;
            Vector3[] normals = copy.normals;
            if (normals == null || normals.Length != vertices.Length) { copy.RecalculateNormals(); normals = copy.normals; }
            var sums = new Dictionary<Vector3, Vector3>(vertices.Length);
            for (int i = 0; i < vertices.Length; i++)
            {
                Vector3 key = Key(vertices[i]);
                sums[key] = sums.TryGetValue(key, out Vector3 n) ? n + normals[i] : normals[i];
            }
            for (int i = 0; i < vertices.Length; i++)
            {
                Vector3 n = sums[Key(vertices[i])];
                normals[i] = n.sqrMagnitude > 1e-12f ? n.normalized : normals[i];
            }
            copy.normals = normals;
            if (copy.subMeshCount > 1)
            {
                var triangles = new List<int>();
                for (int s = 0; s < copy.subMeshCount; s++)
                    if (copy.GetTopology(s) == MeshTopology.Triangles) triangles.AddRange(copy.GetTriangles(s));
                copy.subMeshCount = 1;
                copy.SetTriangles(triangles, 0);
            }
        }
        smoothed[source] = copy;
        return copy;
    }

    static Vector3 Key(Vector3 v) => new Vector3(Mathf.Round(v.x * 1e5f), Mathf.Round(v.y * 1e5f), Mathf.Round(v.z * 1e5f));

    static void Tidy()
    {
        gone.Clear();
        foreach (var pair in targets) if (pair.Key == null) gone.Add(pair.Key);
        foreach (GameObject g in gone) targets.Remove(g);
        gone.Clear();
    }

    static void TidyGuides()
    {
        gone.Clear();
        foreach (var pair in guides) if (pair.Key == null) gone.Add(pair.Key);
        foreach (GameObject g in gone) guides.Remove(g);
        gone.Clear();
    }
}

/// <summary>Marks a hull child so the outline never outlines its own outline.</summary>
public sealed class BenchOutlineHull : MonoBehaviour { }
