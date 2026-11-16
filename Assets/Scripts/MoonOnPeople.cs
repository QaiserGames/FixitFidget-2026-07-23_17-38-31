using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// ---------------------------------------------------------------------------
// MOON ON PEOPLE (16 Nov 2026, Round 2, the night's look: "Ace readable in the dark"; the law: everything must look
// exceptional in first person and from the roof)
//
// What the sweeps found (night-look-sweep-2026-11-16_125629 and _131456, place E). Away from every lamp, in the café's
// moon shadow, Ace from the roof is luma 12 on a road of 14: there, and nobody would find him (his figure against the
// ground behind it: 1.1 to 1 with the night as it was, 1.0 to 1 on the darker street; 3 to 1 is the floor for a thing
// that must be made out). In Grace's dark hall he is a faint shape (her Thursday's photo t05b). The darker street did
// not make this hole, it made it deeper. The answer is not a brighter night: the people of the night keep a light of
// their own, as a film lights them (the set goes dark, the actor does not).
//
// How. No lamp is added. A lamp for him alone needs a light layer of its own, and the project's seven are all her rooms'
// (GraceHouse.LightLayerOf); a lamp without one lights the pavement round him, and in a game where lit means seen the
// ground under a hidden man must stay dark. So each body is handed its ambient light directly: what the place gives it
// (the light probes' answer where it stands: the night's own ambient), plus a moon kept for people: a soft blue from the
// view's side and above, with a share of it from every side (no face of a body falls under that floor). It is written as
// spherical harmonics on the body's own renderers (LightProbeUsage.CustomProvided: the engine reads unity_SHAr to
// unity_SHC from the renderer's property block; the third sweep proved it on his Mac: his upper quarter 8 without, 135
// with). Every lit shader samples it, Synty's graphs as URP's own. Nothing else in the picture changes, nothing is drawn
// twice, and no light is counted against the four a thing may take.
//
// A floor, not a wash. Where a lamp already lights a body the people's moon steps back (the third sweep's photos: under
// the bins' lamp it turned his warm-lit back a flat cool white, brighter than the man the shot is about). Each body's
// share goes from all of it with next to no lamp light on it (Step Back From) to none in a lamp's pool (Step Back To),
// eased over half a second. The lamp light is counted as URP counts it: every point and spot lamp that reaches the body,
// by its strength at that distance and inside its cone; a lamp whose light layers the body does not wear counts for
// nothing (her rooms' lamps light their own room), and neither does a lamp that casts shadows and cannot see the body.
//
// Who. Ace's body (AceBody's own renderers; what he carries is not his body and stays as the place lights it) and Grace's
// (GraceAtHome.Body: who can catch him must be seen as well as he is). Only while a night walk runs (NightWalk adds this
// as the night begins and takes it off as it ends); as it ends every renderer has its own probe usage back and no block.
// A renderer that already carries a property block of somebody else's is passed over (none of a body's does today).
//
// Strength: CafeDaylight.NightLook.People, the strength of that moon (0: none, the look as it was). The lead sets
// ChosenPeople from the sweep (NightLookSweep measures his figure against the ground behind it at each strength).
// ---------------------------------------------------------------------------
[DisallowMultipleComponent, DefaultExecutionOrder(500)]
public sealed class MoonOnPeople : MonoBehaviour
{
    /// <summary>The share of the people's moon that comes from every side.</summary>
    public const float FillShare = .35f;
    /// <summary>How high the people's moon stands over the view's side, degrees above level.</summary>
    public const float KeyHeight = 50f;
    /// <summary>Lamp light on a body (see LampLight): under this the people's moon is whole; from that on it is gone.</summary>
    public const float StepBackFrom = .1f, StepBackTo = .6f;
    const float LookEvery = .5f, LampsEvery = .1f, EaseSeconds = .5f, ChestHeight = 1.1f, OwnLightWithin = .6f;
    const int Ace = 0, Grace = 1, Bodies = 2;

    static readonly int SHAr = Shader.PropertyToID("unity_SHAr"), SHAg = Shader.PropertyToID("unity_SHAg"), SHAb = Shader.PropertyToID("unity_SHAb");
    static readonly int SHBr = Shader.PropertyToID("unity_SHBr"), SHBg = Shader.PropertyToID("unity_SHBg"), SHBb = Shader.PropertyToID("unity_SHBb");
    static readonly int SHC = Shader.PropertyToID("unity_SHC");

    struct Lit
    {
        public Renderer renderer;
        public LightProbeUsage was;
        public int body;
    }

    readonly List<Lit> lit = new List<Lit>();
    readonly List<Renderer> found = new List<Renderer>(), foundHers = new List<Renderer>();
    readonly HashSet<Renderer> passed = new HashSet<Renderer>();
    readonly float[] share = { 1f, 1f }, lampLight = new float[Bodies];
    readonly bool[] here = new bool[Bodies];
    readonly Vector3[] chest = new Vector3[Bodies];
    readonly Transform[] root = new Transform[Bodies];
    readonly uint[] wears = { 1u, 1u };
    Light[] lamps = System.Array.Empty<Light>();
    MaterialPropertyBlock block;
    AceBody ace;
    CafeViewMode view;
    CafeDaylight daylight;
    Transform eye;
    float lookedAt = -10f, lampsAt = -10f;

    public static MoonOnPeople Instance { get; private set; }
    /// <summary>The renderers lit by the people's moon now.</summary>
    public int Renderers => lit.Count;
    /// <summary>Renderers of a body left as they were: they carried a property block of somebody else's.</summary>
    public int PassedOver => passed.Count;
    /// <summary>The lamp light counted on Ace's body now, and the share of the people's moon he has (1: all of it).</summary>
    public float AceLampLight => lampLight[Ace];
    public float AceShare => share[Ace];
    /// <summary>The same for Grace's body (while she has one).</summary>
    public float HerLampLight => lampLight[Grace];
    public float HerShare => share[Grace];

    /// <summary>For reports.</summary>
    public string Describe() =>
        $"the moon on people {Mathf.Max(0f, CafeDaylight.NightLook.People):0.00}: {lit.Count} renderers lit" +
        (passed.Count > 0 ? $", {passed.Count} passed over (a block of their own)" : "") +
        (here[Ace] ? $"; lamp light on Ace {lampLight[Ace]:0.00}, his share {share[Ace]:P0}" : "; Ace has no body on") +
        (here[Grace] ? $"; lamp light on Grace {lampLight[Grace]:0.00}, her share {share[Grace]:P0}" : "");

    void Awake() => Instance = this;

    /// <summary>The night begins: NightWalk calls it. Safe to call twice.</summary>
    public void Begin()
    {
        block ??= new MaterialPropertyBlock();
        ace = FindAnyObjectByType<AceBody>();
        view = FindAnyObjectByType<CafeViewMode>();
        daylight = FindAnyObjectByType<CafeDaylight>();
        lookedAt = lampsAt = -10f;
        share[Ace] = share[Grace] = 1f;
    }

    /// <summary>The night ends: every body as the place lights it again.</summary>
    public void End()
    {
        for (int i = lit.Count - 1; i >= 0; i--) GiveBack(lit[i]);
        lit.Clear();
        passed.Clear();
        here[Ace] = here[Grace] = false;
        lookedAt = lampsAt = -10f;   // the next time it is wanted, it looks at once
    }

    /// <summary>
    /// A lab changed the strength or moved a body at once: look again now and let each share be where its lamp light puts it,
    /// without the half second's ease (a photo taken three frames on must not catch it on the way).
    /// </summary>
    public void Settle()
    {
        lookedAt = lampsAt = -10f;
        settle = true;
    }
    bool settle;

    void OnDisable() => End();

    void OnDestroy()
    {
        End();
        if (Instance == this) Instance = null;
    }

    void LateUpdate()
    {
        float strength = Mathf.Max(0f, CafeDaylight.NightLook.People);
        NightWalk walk = NightWalk.Instance;
        if (strength <= 0f || walk == null || !walk.Active)
        {
            if (lit.Count > 0) End();
            settle = false;
            return;
        }
        float now = Time.unscaledTime;
        if (now - lookedAt > LookEvery)
        {
            lookedAt = now;
            Look();
        }
        if (lit.Count == 0) { settle = false; return; }
        if (now - lampsAt > LampsEvery)
        {
            lampsAt = now;
            for (int b = 0; b < Bodies; b++) lampLight[b] = here[b] && Place(b) ? LampLight(chest[b], wears[b], root[b]) : 0f;
        }
        for (int b = 0; b < Bodies; b++)
        {
            float want = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(StepBackFrom, StepBackTo, lampLight[b]));
            share[b] = settle ? want : Mathf.MoveTowards(share[b], want, Time.unscaledDeltaTime / EaseSeconds);
        }
        settle = false;

        block ??= new MaterialPropertyBlock();
        Color moon = (daylight != null ? daylight.moonColor : new Color(.62f, .72f, 1f)).linear;
        Vector3 toMoon = TowardThePeoplesMoon();
        for (int i = 0; i < lit.Count; i++)
        {
            Renderer r = lit[i].renderer;
            if (r == null || !r.enabled) continue;
            float s = strength * share[lit[i].body];
            SphericalHarmonicsL2 sh = WhatThePlaceGives(r);
            if (s > 0f)
            {
                sh.AddAmbientLight(moon * (s * FillShare));
                sh.AddDirectionalLight(toMoon, moon, s);
            }
            var c = new SHCoefficients(sh);
            r.GetPropertyBlock(block);
            block.SetVector(SHAr, c.SHAr);
            block.SetVector(SHAg, c.SHAg);
            block.SetVector(SHAb, c.SHAb);
            block.SetVector(SHBr, c.SHBr);
            block.SetVector(SHBg, c.SHBg);
            block.SetVector(SHBb, c.SHBb);
            block.SetVector(SHC, c.SHC);
            r.SetPropertyBlock(block);
        }
    }

    // The ambient light the place gives a body there: the light probes' answer, which is the scene's own ambient where no
    // probe is baked (and, should the answer come back empty while the scene has ambient light, the ambient probe itself).
    static SphericalHarmonicsL2 WhatThePlaceGives(Renderer r)
    {
        LightProbes.GetInterpolatedProbe(r.bounds.center, r, out SphericalHarmonicsL2 sh);
        if (sh[0, 0] == 0f && sh[1, 0] == 0f && sh[2, 0] == 0f) sh = RenderSettings.ambientProbe;
        return sh;
    }

    // From a body toward the people's moon: the view's own side (so it falls on what the player sees), KeyHeight up.
    Vector3 TowardThePeoplesMoon()
    {
        if (eye == null && Camera.main != null) eye = Camera.main.transform;
        Vector3 back = eye != null ? -eye.forward : Vector3.back;
        back.y = 0f;
        if (back.sqrMagnitude < 1e-4f) return Vector3.up;
        float height = KeyHeight * Mathf.Deg2Rad;
        return (back.normalized * Mathf.Cos(height) + Vector3.up * Mathf.Sin(height)).normalized;
    }

    // Where a body's chest is now, whose it is, and the light layers it wears (its first renderer's).
    bool Place(int body)
    {
        Transform t = null;
        Vector3 feet = default;
        if (body == Ace)
        {
            if (ace == null) return false;
            t = ace.transform;
            feet = view != null ? view.AceFeet : t.position;
        }
        else
        {
            GraceAtHome grace = GraceAtHome.Instance;
            t = grace != null ? grace.Body : null;
            if (t == null) return false;
            feet = t.position;
        }
        root[body] = t;
        chest[body] = feet + Vector3.up * ChestHeight;
        wears[body] = 1u;
        for (int i = 0; i < lit.Count; i++)
            if (lit[i].body == body && lit[i].renderer != null) { wears[body] = lit[i].renderer.renderingLayerMask; break; }
        return true;
    }

    /// <summary>
    /// The lamp light falling on a body at a place: the sum, over every point and spot lamp that is on, of its strength there
    /// as URP counts it (intensity by the luminance of its colour, over the distance squared, eased to nothing at its range;
    /// a spot's cone between its inner and outer angles). 0: none; about 1: a lamp's pool. A lamp counts for nothing when the
    /// body does not wear one of its light layers, when it sits on the body itself (a torch in the hand), or when it casts
    /// shadows and something stands between it and the body.
    /// </summary>
    float LampLight(Vector3 at, uint layers, Transform whose)
    {
        float sum = 0f;
        foreach (Light l in lamps)
        {
            if (l == null || !l.isActiveAndEnabled || l.intensity <= 0f) continue;
            if (l.type != LightType.Point && l.type != LightType.Spot) continue;
            if (((uint)l.renderingLayerMask & layers) == 0u) continue;
            Vector3 from = l.transform.position;
            Vector3 to = at - from;
            float d2 = to.sqrMagnitude, range = l.range;
            if (d2 >= range * range || d2 < OwnLightWithin * OwnLightWithin) continue;
            float ratio = d2 / (range * range);
            float fade = Mathf.Clamp01(1f - ratio * ratio);
            float strength = l.intensity * Luminance(l.color.linear) * fade * fade / Mathf.Max(d2, .01f);
            if (l.type == LightType.Spot)
            {
                float cos = Vector3.Dot(l.transform.forward, to) / Mathf.Sqrt(d2);
                float outer = Mathf.Cos(l.spotAngle * .5f * Mathf.Deg2Rad), inner = Mathf.Cos(l.innerSpotAngle * .5f * Mathf.Deg2Rad);
                float cone = Mathf.Clamp01((cos - outer) / Mathf.Max(1e-4f, inner - outer));
                strength *= cone * cone;
            }
            if (strength < .005f) continue;
            // In its shadow: something stands in the way well short of the body (0.8 m: the body's own capsule, what it leans on).
            if (l.shadows != LightShadows.None && Physics.Linecast(from, at, out RaycastHit hit, ~0, QueryTriggerInteraction.Ignore)
                && hit.distance < Mathf.Sqrt(d2) - .8f && (whose == null || !hit.transform.IsChildOf(whose)))
                continue;
            sum += strength;
        }
        return sum;
    }

    static float Luminance(Color linear) => .2126f * linear.r + .7152f * linear.g + .0722f * linear.b;

    // Who is there now: Ace's body as he wears it, and Grace's; and the night's lamps. Twice a second.
    void Look()
    {
        found.Clear();
        foundHers.Clear();
        if (ace == null) ace = FindAnyObjectByType<AceBody>();
        if (view == null) view = FindAnyObjectByType<CafeViewMode>();
        if (ace != null) ace.BodyRenderers(found);
        GraceAtHome grace = GraceAtHome.Instance;
        Transform hers = grace != null && grace.isActiveAndEnabled ? grace.Body : null;
        if (hers != null)
            foreach (Renderer r in hers.GetComponentsInChildren<Renderer>(true)) foundHers.Add(r);
        lamps = FindObjectsByType<Light>(FindObjectsInactive.Exclude);

        for (int i = lit.Count - 1; i >= 0; i--)
        {
            Renderer r = lit[i].renderer;
            if (r != null && (lit[i].body == Ace ? found : foundHers).Contains(r)) continue;
            GiveBack(lit[i]);
            lit.RemoveAt(i);
        }
        Take(found, Ace);
        Take(foundHers, Grace);
        here[Ace] = found.Count > 0;
        here[Grace] = foundHers.Count > 0;
    }

    void Take(List<Renderer> of, int body)
    {
        foreach (Renderer r in of)
        {
            if (r == null || !(r is SkinnedMeshRenderer || r is MeshRenderer) || passed.Contains(r) || Holds(r)) continue;
            if (r.HasPropertyBlock()) { passed.Add(r); continue; }
            lit.Add(new Lit { renderer = r, was = r.lightProbeUsage, body = body });
            r.lightProbeUsage = LightProbeUsage.CustomProvided;
        }
    }

    bool Holds(Renderer r)
    {
        for (int i = 0; i < lit.Count; i++) if (lit[i].renderer == r) return true;
        return false;
    }

    static void GiveBack(Lit l)
    {
        if (l.renderer == null) return;
        l.renderer.lightProbeUsage = l.was;
        l.renderer.SetPropertyBlock(null);
    }
}
