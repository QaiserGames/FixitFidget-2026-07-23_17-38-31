using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// ---------------------------------------------------------------------------
// THE GRIME LAYER: A DIRTY DEVICE LOOKS DIRTY ALL OVER, AND THE FIRST WIPE SWEEPS IT OFF (7 Nov 2026, Round 5 B2; his decision
// D12 A, approved on 1 Nov and unlocked by his picks of 6 Nov)
//
// His notes. 1 Nov (N020, 04:37): "I would prefer the dust to cover the entire camera just so that it feels better to use when
// cleaning" (again N035, N143, N149). 6 Nov (M08), Grace's camera: "I would prefer that the dust and the grime overall be
// entirely on the camera"; the thrift watch: "I would prefer to be dusty and grimy on the entirety of the watch."
//
// The 1 Nov plan's answer, which he chose (Theme 10, D12 A): "make it look everywhere, keep the work on spots. A grime layer
// over the whole body (a dull, dusty material) that the first wipe sweeps off in one stroke's wake, and 3-5 real spots where
// the work is. The device visibly goes from grubby to clean; the hands do the same amount." Whole-device dirt that takes 30 s
// to clean would cost every cleaning job (a repair is 17-89 s at the bench in a 7-minute day with a queue) and a storm-out at
// the counter; scripted dirt that reads whole is in reStory's spirit (physical-looking, scripted-behaving).
//
// WHAT IT IS. On any device with dirt on it (a GrimeSpot of its job awake and not clean: GrimeSpot.Awake makes this once per
// device), a coat of dust over every mesh of the device: a copy of each mesh, its big faces split until no edge is over 10 mm
// (so the sweep can run across a big flat glass), lying 0.12 mm out along each face (it never fights the surface for the pixel),
// mapped with BT_GrimeDust (Tools/Blender/draw_bench_dirt.py: a tiling cloud of dust with grit and lint, a 40 mm tile, box-
// projected in each part's own frame), tinted a warm grey and lit by URP's own Particles/Lit (the sun, the works lamp and the
// room light it exactly as they light the device, shadows too: a coat lit any other way would glow in the device's shadow),
// see-through, matte. Each frame it is drawn with Graphics.RenderMesh from here, with no GameObject of its own, so nothing else
// in the game counts it, outlines it, hands it over or measures it (BenchOutline, DeviceBounds, Juice's hand-over copy, the
// labs' renderer counts). Not on: the spots' own patches (they lie over it, one queue later), the job's tag, a fresh part on its
// pad (new, clean), the circuit board, a fault's other parts (switched off). Skipped and counted: a mesh that can't be read
// (Fixit Fidget > Bench > Bench outline 1 makes them readable; Bench 3 fails on one).
//
// THE SWEEP. The first wipe (the cloth or the brush held on the device and moved 2 mm: ItemInspector's binding calls Stroke
// each frame of it; or any dirt coming off a spot by any hand: GrimeSpot calls Touched) starts it: the path clears at once 14 mm
// either side, and the clear widens from the path at 0.22 m/s until the whole body is clean (BenchRules' wake: a 15 cm camera
// wiped at one end is clean at the other 0.6 s later), its front ragged by up to 0.05 s and fading over 0.12 s. Where the stroke
// goes in its first 0.35 s the wake goes first; then it spreads by itself. Dust puffs off the stroke (Juice.Dust) and one hiss
// (grime.scrub) goes with it; no new sound, no new cue (Bench 8 fails on the retired cloth.wipe). Then the coat is gone for good
// and its meshes freed. The spots stay: the work is theirs, unchanged.
// ---------------------------------------------------------------------------
[DefaultExecutionOrder(2000)]
public sealed class DeviceGrime : MonoBehaviour
{
    // ---- the look (checked on the review render, Tools/Blender/review_bench_dirt.py) ----

    /// <summary>The dust's colour (sRGB): a warm grey, lighter than a dark device and darker than the watch's white enamel, so
    /// it dulls every one of them.</summary>
    public static readonly Color DustTint = new Color(.70f, .67f, .61f, 1f);
    /// <summary>The coat's alpha over the tile's own (the tile's mean is about 0.57): about a quarter of the surface's colour is
    /// the dust's, more where it drifts thick. (At a third, the review render's phone screen went the colour of sand and stopped
    /// reading as a screen; at this it reads as a dark screen under a film of dust.)</summary>
    public const float Coverage = .45f;
    /// <summary>Dust is matte.</summary>
    public const float Smoothness = .12f;
    /// <summary>What the dust tile covers on a device, metres.</summary>
    public const float TileMetres = .040f;
    /// <summary>How far out along each face the coat lies, metres.</summary>
    public const float Push = .00012f;
    /// <summary>The coat's big faces are split until no edge is longer than this (metres): the sweep's own grain. Its front fades
    /// over 26 mm (BenchRules: WakeSpeed x WakeFade), so 10 mm points draw it smooth. Counted on the hero meshes: at 5 mm the
    /// phone's coat was 275,000 points; at 10 mm, with the unsplit triangles' points shared, about 76,000 (the camera 70,000, the
    /// watch 40,000), what a sweep can afford a frame.</summary>
    public const float MaxEdge = .010f;
    /// <summary>Drawn just after the device's own see-through parts (glass), just before its spots (GrimeSpot.Queue).</summary>
    public const int Queue = (int)RenderQueue.Transparent + 1;
    /// <summary>The dust tile in Resources (Tools/Blender/draw_bench_dirt.py).</summary>
    public const string DustResource = "Bench/BT_GrimeDust";
    /// <summary>The sweep is over by then whatever its front says (a cap: no device on the bench is that long).</summary>
    public const float MaxSweepSeconds = 2f;

    const float BuildBudgetMs = 2f;
    const int MaxSplitDepth = 12;
    const int MaxVertices = 150000;
    const float DirtCheckSeconds = .25f;
    /// <summary>While the wake follows the stroke, it learns the path this often (seconds): a pass over every point of the coat
    /// each time, so not every frame; a stroke is straight over 50 ms.</summary>
    const float WakeEvery = .05f;

    sealed class Coat
    {
        public Renderer source;
        public Mesh mesh;
        public Vector3[] local;      // the coat's points in the source's own frame (pushed out)
        public Color32[] colours;    // white; alpha = how much dust is left there
        public float[] revealAt;     // when each point comes clean (Time.time); +infinity until a sweep reaches it
        public float[] ragged;       // each point's own roughness of the front, 0..1
    }

    readonly List<Coat> coats = new List<Coat>();
    readonly List<Renderer> pending = new List<Renderer>();
    JobBase job;
    bool captured, started, gone, dirtSeen;
    float startedAt = -1f, followUntil, cleanAt = float.PositiveInfinity, nextDirtCheck, nextPuffAt, lastWakeAt;
    int quietChecks;
    // the stroke under way, in the device's own frame: where it began, where the wake last learned it, the frame last seen
    Vector3 strokeFrom, wakeFrom;
    int lastContactFrame = -10;
    bool strokeLive;

    static Material material;
    static bool materialLooked;
    static Texture2D dust;
    static readonly List<DeviceGrime> live = new List<DeviceGrime>();
    static readonly List<Renderer> renderersBuffer = new List<Renderer>();
    static readonly List<GrimeSpot> spotsBuffer = new List<GrimeSpot>();
    static readonly List<Vector3> srcVertices = new List<Vector3>(), srcNormals = new List<Vector3>(), outPoints = new List<Vector3>(), outNormals = new List<Vector3>();
    static readonly List<int> srcTriangles = new List<int>(), outIndices = new List<int>();
    static int[] shared = new int[0];   // a source point's index in the coat being made (-1: not used yet)

    /// <summary>Labs: every coat is left out of the frame (a photo with it and one without it, the difference its own).</summary>
    public static bool LabHidden;
    /// <summary>Sweeps begun since the scene loaded (labs).</summary>
    public static int Sweeps { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        LabHidden = false;
        Sweeps = 0;
        live.Clear();
        materialLooked = false;   // a Play without a domain reload looks for the shader again if it found none
    }

    // ---------- the device's coat ----------

    /// <summary>The coat of <paramref name="device"/>, made if it has none (in Play only). A coat that never swept (its fault had
    /// no dirt when it looked) wakes again: the device has dirt now.</summary>
    public static DeviceGrime Ensure(JobBase device)
    {
        if (device == null || !Application.isPlaying) return null;
        DeviceGrime g = device.GetComponent<DeviceGrime>();
        if (g == null) g = device.gameObject.AddComponent<DeviceGrime>();
        else if (g.gone && !g.started) g.Revive();
        return g;
    }

    /// <summary>The coat of <paramref name="device"/>, or null.</summary>
    public static DeviceGrime Of(JobBase device) => device != null ? device.GetComponent<DeviceGrime>() : null;

    /// <summary>Every coat in the scene now (labs).</summary>
    public static IReadOnlyList<DeviceGrime> Live => live;

    /// <summary>ItemInspector's binding: the cloth or the brush pressed on <paramref name="device"/> at <paramref name="world"/>
    /// this frame. Once the stroke has moved WipeTravel on it, the sweep begins; while it follows, the wake goes where it goes.</summary>
    public static void Stroke(JobBase device, Vector3 world)
    {
        DeviceGrime g = Of(device);
        if (g != null) g.StrokeAt(world);
    }

    /// <summary>Dirt came off one of <paramref name="device"/>'s spots at <paramref name="world"/> (any hand): the sweep begins
    /// there if no wipe has begun it.</summary>
    public static void Touched(JobBase device, Vector3 world)
    {
        DeviceGrime g = Of(device);
        if (g != null) g.Begin(world, world);
    }

    // ---------- what the labs read ----------

    /// <summary>The coat is on the device and drawn: dirt on it, at least one mesh coated, no sweep begun.</summary>
    public bool Whole => !gone && !started && dirtSeen && coats.Count > 0;
    /// <summary>The sweep is under way.</summary>
    public bool Sweeping => started && !gone;
    /// <summary>The coat is gone: swept off, or never needed (no dirt on the device).</summary>
    public bool Gone => gone;
    /// <summary>Time.time the sweep began (-1 before it), and when the coat went (-1 while it is on).</summary>
    public float StartedAt => startedAt;
    public float GoneAt { get; private set; } = -1f;
    /// <summary>Meshes coated, meshes still to coat, meshes left bare because they can't be read.</summary>
    public int Coats => coats.Count;
    public int Pending => pending.Count;
    public int Unreadable { get; private set; }
    /// <summary>Every mesh the coat will have is coated.</summary>
    public bool Built => captured && pending.Count == 0;
    /// <summary>The coat can be drawn: its shader is in (URP's Particles/Lit, else Particles/Simple Lit).</summary>
    public static bool CanDraw => Material != null;
    /// <summary>The shader the coat is drawn with ("" when none was found).</summary>
    public static string ShaderName => Material != null ? Material.shader.name : "";
    /// <summary>The dust tile is the file (false: the stand-in drawn here, until Tools/Blender/draw_bench_dirt.py's file is in).</summary>
    public static bool DustFromFile => Dust != null && !Dust.name.Contains("stand-in");

    /// <summary>The share of the coat's points still under more than half their dust (1 whole, 0 gone).</summary>
    public float Covered
    {
        get
        {
            if (gone) return 0f;
            int n = 0, k = 0;
            foreach (Coat c in coats)
                foreach (Color32 col in c.colours) { n++; if (col.a > 127) k++; }
            return n > 0 ? k / (float)n : 0f;
        }
    }

    // ---------- the frame ----------

    void Awake() => job = GetComponent<JobBase>();
    void OnEnable() { if (!live.Contains(this)) live.Add(this); }
    void OnDisable() => live.Remove(this);
    void OnDestroy() => Free();

    void Revive()
    {
        gone = false;
        GoneAt = -1f;
        captured = false;
        dirtSeen = false;
        quietChecks = 0;
        nextDirtCheck = 0f;
        Free();
    }

    void LateUpdate()
    {
        if (gone) return;
        if (job == null) job = GetComponent<JobBase>();
        float now = Time.time;
        if (!started && now >= nextDirtCheck)
        {
            nextDirtCheck = now + DirtCheckSeconds;
            dirtSeen = HasDirt();
            // No dirt on it (its fault switched every spot off, or a hand cleaned them all without wiping): no coat.
            if (dirtSeen) quietChecks = 0;
            else if (++quietChecks >= 2) { Finish(); return; }
        }
        if (!dirtSeen && !started) return;   // nothing on it to coat (yet): no coat made, none drawn
        if (!captured) Capture();
        if (pending.Count > 0)
        {
            if (started) pending.Clear();   // a mesh not coated yet when the sweep began stays bare: the sweep has passed it
            else Build();
        }
        if (started) Sweep(now);
        if (gone || LabHidden) return;
        Draw();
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
        foreach (Renderer r in renderersBuffer) if (Coatable(r)) pending.Add(r);
        renderersBuffer.Clear();
    }

    /// <summary>What the coat lies on: the device's own meshes, switched on, drawn; not a spot's patch, the job's tag, a fresh
    /// part (new and clean), the circuit board, an outline's hull or a text.</summary>
    public static bool Coatable(Renderer r)
    {
        if (!(r is MeshRenderer) || !r.enabled || r.shadowCastingMode == ShadowCastingMode.ShadowsOnly) return false;
        if (r.GetComponent<BenchOutlineHull>() != null || r.GetComponent<TMPro.TMP_Text>() != null) return false;
        if (r.GetComponentInParent<GrimeSpot>(true) != null || r.GetComponentInParent<JobMarker>(true) != null) return false;
        if (r.GetComponentInParent<LoosePart>(true) != null || r.GetComponentInParent<CircuitPuzzle>(true) != null) return false;
        MeshFilter f = r.GetComponent<MeshFilter>();
        return f != null && f.sharedMesh != null;
    }

    // A few meshes a frame (2 ms at most), so a device landing on the tray costs no hitch.
    void Build()
    {
        float until = Time.realtimeSinceStartup + BuildBudgetMs / 1000f;
        while (pending.Count > 0)
        {
            Renderer r = pending[pending.Count - 1];
            pending.RemoveAt(pending.Count - 1);
            Coat c = Make(r);
            if (c != null) coats.Add(c);
            if (Time.realtimeSinceStartup >= until) break;
        }
    }

    Coat Make(Renderer r)
    {
        if (r == null) return null;
        MeshFilter filter = r.GetComponent<MeshFilter>();
        Mesh src = filter != null ? filter.sharedMesh : null;
        if (src == null) return null;
        if (!src.isReadable) { Unreadable++; return null; }
        src.GetVertices(srcVertices);
        src.GetNormals(srcNormals);
        bool normals = srcNormals.Count == srcVertices.Count;
        Vector3 s = r.transform.lossyScale;
        float scale = Mathf.Max(1e-5f, (Mathf.Abs(s.x) + Mathf.Abs(s.y) + Mathf.Abs(s.z)) / 3f);   // its units in metres
        float maxEdge = MaxEdge / scale, push = Push / scale, perTile = scale / TileMetres;
        outPoints.Clear();
        outNormals.Clear();
        outIndices.Clear();
        // A triangle that needs no split keeps the source's own shared points (a detailed part costs what it costs to draw);
        // only the big faces are split, into points of their own.
        if (shared.Length < srcVertices.Count) shared = new int[srcVertices.Count];
        for (int i = 0; i < srcVertices.Count; i++) shared[i] = -1;
        float limit = maxEdge * maxEdge;
        for (int sub = 0; sub < src.subMeshCount; sub++)
        {
            if (src.GetTopology(sub) != MeshTopology.Triangles) continue;
            src.GetTriangles(srcTriangles, sub);
            for (int t = 0; t + 2 < srcTriangles.Count && outPoints.Count < MaxVertices; t += 3)
            {
                int a = srcTriangles[t], b = srcTriangles[t + 1], c = srcTriangles[t + 2];
                Vector3 pa = srcVertices[a], pb = srcVertices[b], pc = srcVertices[c];
                Vector3 face = Vector3.Cross(pb - pa, pc - pa);
                face = face.sqrMagnitude > 1e-20f ? face.normalized : Vector3.up;
                Vector3 na = normals ? srcNormals[a] : face, nb = normals ? srcNormals[b] : face, nc = normals ? srcNormals[c] : face;
                if (Mathf.Max((pa - pb).sqrMagnitude, Mathf.Max((pb - pc).sqrMagnitude, (pc - pa).sqrMagnitude)) <= limit)
                {
                    outIndices.Add(Shared(a, pa, na));
                    outIndices.Add(Shared(b, pb, nb));
                    outIndices.Add(Shared(c, pc, nc));
                }
                else Split(pa, pb, pc, na, nb, nc, maxEdge, 0);
            }
        }
        srcVertices.Clear();
        srcNormals.Clear();
        srcTriangles.Clear();
        int n = outPoints.Count;
        if (n < 3 || outIndices.Count < 3) return null;
        var coat = new Coat { source = r, local = new Vector3[n], colours = new Color32[n], revealAt = new float[n], ragged = new float[n] };
        var normalsOut = new Vector3[n];
        var uvs = new Vector2[n];
        // each part's dust lies its own way (a part never shows the tile at the same place as its neighbour)
        var rng = new System.Random(r.GetEntityId().GetHashCode());   // Unity 6.5: GetInstanceID is an error now
        var offset = new Vector2((float)rng.NextDouble(), (float)rng.NextDouble());
        for (int i = 0; i < n; i++)
        {
            Vector3 nrm = outNormals[i].sqrMagnitude > 1e-12f ? outNormals[i].normalized : Vector3.up;
            Vector3 p = outPoints[i];
            coat.local[i] = p + nrm * push;
            normalsOut[i] = nrm;
            uvs[i] = BoxUV(p, nrm) * perTile + offset;
            coat.colours[i] = new Color32(255, 255, 255, 255);
            coat.revealAt[i] = float.PositiveInfinity;
            // the front's roughness, coherent over about a centimetre (a ragged edge, not salt and pepper)
            float mm = scale * 1000f;
            coat.ragged[i] = Mathf.PerlinNoise(50f + (p.x + .7f * p.y) * mm * .09f, 50f + (p.z - .4f * p.y) * mm * .09f);
        }
        var mesh = new Mesh { name = r.name + " (grime coat)", hideFlags = HideFlags.HideAndDontSave };
        if (n > 65000) mesh.indexFormat = IndexFormat.UInt32;
        mesh.vertices = coat.local;
        mesh.normals = normalsOut;
        mesh.uv = uvs;
        mesh.colors32 = coat.colours;
        mesh.triangles = outIndices.ToArray();
        mesh.RecalculateBounds();
        mesh.MarkDynamic();
        coat.mesh = mesh;
        outPoints.Clear();
        outNormals.Clear();
        outIndices.Clear();
        return coat;
    }

    // A source point the coat shares between the triangles that need no split (its first use adds it).
    static int Shared(int index, Vector3 p, Vector3 n)
    {
        if (shared[index] < 0)
        {
            shared[index] = outPoints.Count;
            outPoints.Add(p);
            outNormals.Add(n);
        }
        return shared[index];
    }

    // A triangle split along its longest edge until no edge is longer than maxEdge (the winding kept), into points of its own.
    static void Split(Vector3 a, Vector3 b, Vector3 c, Vector3 na, Vector3 nb, Vector3 nc, float maxEdge, int depth)
    {
        float ab = (a - b).sqrMagnitude, bc = (b - c).sqrMagnitude, ca = (c - a).sqrMagnitude;
        float longest = Mathf.Max(ab, Mathf.Max(bc, ca));
        if (longest <= maxEdge * maxEdge || depth >= MaxSplitDepth || outPoints.Count >= MaxVertices)
        {
            int k = outPoints.Count;
            outPoints.Add(a); outPoints.Add(b); outPoints.Add(c);
            outNormals.Add(na); outNormals.Add(nb); outNormals.Add(nc);
            outIndices.Add(k); outIndices.Add(k + 1); outIndices.Add(k + 2);
            return;
        }
        if (ab >= bc && ab >= ca)
        {
            Vector3 m = (a + b) * .5f, nm = Middle(na, nb);
            Split(a, m, c, na, nm, nc, maxEdge, depth + 1);
            Split(m, b, c, nm, nb, nc, maxEdge, depth + 1);
        }
        else if (bc >= ca)
        {
            Vector3 m = (b + c) * .5f, nm = Middle(nb, nc);
            Split(a, b, m, na, nb, nm, maxEdge, depth + 1);
            Split(a, m, c, na, nm, nc, maxEdge, depth + 1);
        }
        else
        {
            Vector3 m = (c + a) * .5f, nm = Middle(nc, na);
            Split(a, b, m, na, nb, nm, maxEdge, depth + 1);
            Split(m, b, c, nm, nb, nc, maxEdge, depth + 1);
        }
    }

    static Vector3 Middle(Vector3 p, Vector3 q)
    {
        Vector3 m = p + q;
        return m.sqrMagnitude > 1e-12f ? m.normalized : p;
    }

    // The dust laid on by the face's own direction (a box projection in the part's frame, in its units).
    static Vector2 BoxUV(Vector3 p, Vector3 n)
    {
        float ax = Mathf.Abs(n.x), ay = Mathf.Abs(n.y), az = Mathf.Abs(n.z);
        if (ax >= ay && ax >= az) return new Vector2(p.z, p.y);
        if (ay >= az) return new Vector2(p.x, p.z);
        return new Vector2(p.x, p.y);
    }

    // ---------- the sweep ----------

    void StrokeAt(Vector3 world)
    {
        if (gone) return;
        int frame = Time.frameCount;
        if (frame == lastContactFrame) return;
        Vector3 here = transform.InverseTransformPoint(world);
        bool goingOn = strokeLive && frame - lastContactFrame <= 2;   // the same stroke as the frame before
        lastContactFrame = frame;
        if (!goingOn)
        {
            strokeLive = true;
            strokeFrom = here;
            wakeFrom = here;
            return;
        }
        if (!started)
        {
            // A wipe, not a tap: the stroke has moved on the device.
            Vector3 from = transform.TransformPoint(strokeFrom);
            if ((world - from).magnitude >= BenchRules.WipeTravel) Begin(from, world);
            return;
        }
        float now = Time.time;
        if (gone || now > followUntil || now - lastWakeAt < WakeEvery) return;
        // The path since the wake last learned it, as one segment: where the stroke goes in the first moments, the wake goes first.
        Wake(transform.TransformPoint(wakeFrom), world, now);
        wakeFrom = here;
        lastWakeAt = now;
        if (now >= nextPuffAt) { Juice.Dust(world); nextPuffAt = now + .09f; }
    }

    void Begin(Vector3 from, Vector3 to)
    {
        if (gone || started || !dirtSeen) return;
        started = true;
        Sweeps++;
        startedAt = Time.time;
        followUntil = startedAt + BenchRules.WakeFollow;
        wakeFrom = transform.InverseTransformPoint(to);
        lastWakeAt = startedAt;
        Wake(from, to, startedAt);
        // The dust comes off where the hand is: a puff and one hiss (the brush's dust sound; no new cue).
        Juice.Dust(to);
        Sfx.Play("grime.scrub", to);
        nextPuffAt = startedAt + .09f;
    }

    // The path from a to b (world) passed at `born`: every point of the coat learns when the wake reaches it.
    void Wake(Vector3 a, Vector3 b, float born)
    {
        foreach (Coat c in coats)
        {
            if (c.source == null) continue;
            Matrix4x4 m = c.source.localToWorldMatrix;
            for (int i = 0; i < c.local.Length; i++)
            {
                Vector3 p = m.MultiplyPoint3x4(c.local[i]);
                float d = BenchRules.SegmentDistance(p.x, p.y, p.z, a.x, a.y, a.z, b.x, b.y, b.z, out _);
                float at = BenchRules.WakeRevealAt(d, born, c.ragged[i]);
                if (at < c.revealAt[i]) c.revealAt[i] = at;
            }
        }
    }

    void Sweep(float now)
    {
        if (now > followUntil && float.IsPositiveInfinity(cleanAt))
            cleanAt = Mathf.Min(LatestReveal() + BenchRules.WakeFade, startedAt + MaxSweepSeconds);
        foreach (Coat c in coats)
        {
            bool changed = false;
            for (int i = 0; i < c.colours.Length; i++)
            {
                byte a = (byte)(255f * BenchRules.WakeCover(now, c.revealAt[i]) + .5f);
                if (c.colours[i].a == a) continue;
                c.colours[i].a = a;
                changed = true;
            }
            if (changed && c.mesh != null) c.mesh.colors32 = c.colours;
        }
        if (now >= cleanAt || now >= startedAt + MaxSweepSeconds) Finish();
    }

    float LatestReveal()
    {
        float latest = startedAt;
        foreach (Coat c in coats)
            foreach (float at in c.revealAt)
                if (!float.IsPositiveInfinity(at) && at > latest) latest = at;
        return latest;
    }

    void Finish()
    {
        gone = true;
        GoneAt = Time.time;
        Free();
    }

    void Free()
    {
        foreach (Coat c in coats) if (c.mesh != null) Destroy(c.mesh);
        coats.Clear();
        pending.Clear();
    }

    // ---------- the draw ----------

    void Draw()
    {
        Material mat = Material;
        if (mat == null) return;
        var rp = new RenderParams(mat) { shadowCastingMode = ShadowCastingMode.Off, receiveShadows = true };
        for (int i = 0; i < coats.Count; i++)
        {
            Coat c = coats[i];
            Renderer r = c.source;
            if (r == null || c.mesh == null || !r.enabled || r.forceRenderingOff || !r.gameObject.activeInHierarchy) continue;
            rp.layer = r.gameObject.layer;
            Graphics.RenderMesh(rp, c.mesh, 0, r.localToWorldMatrix);
        }
    }

    // URP's own lit particle shader (it takes the coat's per-point alpha from the mesh's colours, and lights it as URP/Lit lights
    // the device), set up see-through as GrimeSpot sets URP/Lit: alpha blended, no depth written, matte, receiving shadows.
    static Material Material
    {
        get
        {
            if (material != null || materialLooked) return material;
            materialLooked = true;
            Shader shader = Shader.Find("Universal Render Pipeline/Particles/Lit");
            if (shader == null) shader = Shader.Find("Universal Render Pipeline/Particles/Simple Lit");
            if (shader == null) return null;
            var m = new Material(shader) { name = "Bench grime coat (runtime)", hideFlags = HideFlags.HideAndDontSave };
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
            m.SetFloat("_SoftParticlesEnabled", 0f);
            m.SetFloat("_CameraFadingEnabled", 0f);
            m.SetFloat("_DistortionEnabled", 0f);
            m.SetFloat("_FlipbookBlending", 0f);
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
            material = m;
            return material;
        }
    }

    static Texture2D Dust
    {
        get
        {
            if (dust != null) return dust;
            dust = Resources.Load<Texture2D>(DustResource);
            if (dust == null) dust = StandInDust();
            return dust;
        }
    }

    // Until BT_GrimeDust is in: a soft tiling cloud drawn here (no grit, no lint), so the coat is never missing.
    static Texture2D StandInDust()
    {
        const int n = 128;
        var t = new Texture2D(n, n, TextureFormat.RGBA32, true)
        {
            name = "Bench grime dust (stand-in)", wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear, hideFlags = HideFlags.HideAndDontSave
        };
        var px = new Color32[n * n];
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float u = x / (float)n, v = y / (float)n;
                float cloud = .6f * Seamless(u, v, 5f) + .4f * Seamless(u, v, 13f);
                px[y * n + x] = new Color32(255, 255, 255, (byte)(255f * Mathf.Clamp01(.30f + .48f * cloud)));
            }
        t.SetPixels32(px);
        t.Apply(true);
        return t;
    }

    // Perlin noise that tiles over the unit square (four samples blended across it).
    static float Seamless(float u, float v, float f)
    {
        float a = Mathf.PerlinNoise(100f + u * f, 100f + v * f), b = Mathf.PerlinNoise(100f + (u - 1f) * f, 100f + v * f);
        float c = Mathf.PerlinNoise(100f + u * f, 100f + (v - 1f) * f), d = Mathf.PerlinNoise(100f + (u - 1f) * f, 100f + (v - 1f) * f);
        return a * (1f - u) * (1f - v) + b * u * (1f - v) + c * (1f - u) * v + d * u * v;
    }
}
