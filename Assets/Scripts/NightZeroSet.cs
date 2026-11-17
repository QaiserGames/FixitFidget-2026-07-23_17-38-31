using System;
using System.Collections.Generic;
using UnityEngine;

// ---------------------------------------------------------------------------
// THE BINS BEHIND THE CAFÉ: WHERE NIGHT 0 HAPPENS (6 Oct 2026; claude/the-man-at-the-bins-story.md)
//
// Put in the scene by Fixit Fidget > Night > Bins 1 (NightZeroSteps): the café's back door, a dumpster with two
// lids on Back Street against the café's back wall (POLYGON City's Skip_02, its lids cut free to lift), a lamp on
// the wall beside it (lit at night), a trash can at its other end (his corner: what Ace brings him stands on its lid),
// and a camera for the moment the lid lifts. This component holds what the night's code needs from it; nothing here
// runs by day except keeping his look for him (nobody else in the city wears it).
//
// Placed by hand? Move the whole group (this object) and everything moves with it; Bins 1 never moves it back.
// ---------------------------------------------------------------------------
[DisallowMultipleComponent]
public sealed class NightZeroSet : MonoBehaviour
{
    public static NightZeroSet Instance { get; private set; }

    [Header("The back door")]
    [Tooltip("Just inside the café's back door, facing it: where Ace stands with the bin bag on Night 0.")]
    public Transform insideDoor;
    [Tooltip("Just outside it on Back Street, facing away from the door: where Ace comes out.")]
    public Transform outsideDoor;

    [Header("The dumpster")]
    [Tooltip("Where Ace stands to put the bag in (in front of the near half).")]
    public Transform binSpot;
    [Tooltip("The near lid's hinge: it lifts for the bag. Turns about its own x axis.")]
    public Transform nearLid;
    [Tooltip("The far lid's hinge: it lifts when he stands up under it.")]
    public Transform farLid;
    [Tooltip("Degrees a lid turns about its hinge's x axis to stand open. The hinges are on the dumpster's high back edge, " +
             "against the wall, with the lids sloping down to the front (their +z): a negative turn lifts the front edge. " +
             "-104 leaves a lid just short of upright, clear of the wall.")]
    public float lidOpen = -104f;
    [Tooltip("Where he stands inside the far half (his feet on the dumpster's floor), facing the street.")]
    public Transform inside;
    [Tooltip("Where Ace stands to hand him something (in front of the far half).")]
    public Transform giveSpot;

    [Header("The lamp over the bins (night only)")]
    public Light lamp;

    [Header("The moment the lid lifts")]
    [Tooltip("A Cinemachine camera, switched off: switched on for the lid's moment, the view blends to it and back.")]
    public GameObject revealCamera;
    [Tooltip("The overhead view while Ace is round the back (CafeViewMode's house view): turn, tilt and distance.")]
    public float viewYaw = 205f, viewPitch = 46f, viewDistance = 14f;
    [Tooltip("Within this many metres of the dumpster (outside the café) the camera looks at the bins from the street.")]
    public float viewRadius = 8f;

    [Header("His corner: what Ace has brought him")]
    [Tooltip("Barnaby on the trash can's lid, at night once Ace has given him the gnome. Switched off in the scene.")]
    public GameObject cornerGnome;
    [Tooltip("Degrees the corner gnome turns from facing the alley to facing the street when he sets it down.")]
    public float gnomeTurn = 180f;
    [Tooltip("Grace's four cups on the crate beside the trash can, at night once Ace has given him the cups (he sets them out " +
             "one by one: each child is a cup). Switched off in the scene. Fixit Fidget > Night > Night 2 1 puts them in.")]
    public GameObject cornerCups;
    [Tooltip("The crate his cups stand on (by day too: a box by the bins).")]
    public GameObject crate;
    [Tooltip("The two spare cones Ace brought him from the road works, at night once Ace has given them to him: set out on his line, " +
             "one by one (each child is a cone). Switched off in the scene. Fixit Fidget > Night > Night 3 1 puts them in (16 Nov 2026).")]
    public GameObject cornerCones;

    [Header("What's carried and worn")]
    [Tooltip("The bin bag Ace carries out (POLYGON City's SM_Prop_TrashBag_03).")]
    public GameObject bag;
    [Tooltip("The bag's size in Ace's hand (it is a café's kitchen bag, not a skip bag).")]
    [Range(.2f, 1f)] public float bagScale = .55f;
    [Tooltip("His look: a city look nobody else wears (Character_BusinessMan_Suit: the other fixer, in a slept-in suit).")]
    public GameObject look;

    /// <summary>Something Bins 2 moved to give the back door room: where it was, and where it went (to put it back).</summary>
    [Serializable]
    public struct Moved
    {
        public Transform what;
        public Vector3 wasPosition;
        public Quaternion wasRotation;
        public Vector3 putAt;
    }

    // Bins 2's record (Fixit Fidget > Night > Bins 2): what moved round the back door, and the window sill it cut short (the
    // sill's own mesh, to put back). Bins 1 - Take them out again reads it. Nothing at run time uses it.
    [HideInInspector] public Moved[] cornerMoved = Array.Empty<Moved>();
    [HideInInspector] public MeshFilter sill;
    [HideInInspector] public Mesh sillWas;

    /// <summary>The middle of the dumpster on the ground (where the bins view centres): between the lids, level with his spot.</summary>
    public Vector3 Bins => nearLid != null && farLid != null && inside != null
        ? new Vector3((nearLid.position.x + farLid.position.x) * .5f, transform.position.y, inside.position.z)
        : transform.position;

    void OnEnable()
    {
        Instance = this;
        // Nobody else in the city wears his look: walk-ins, patrons and street neighbours skip it (as a regular's).
        if (look != null) CustomerProfile.ReserveStandInLook(this, look.name);
    }

    void OnDisable()
    {
        UnshadeLids();
        if (Instance == this) Instance = null;
        CustomerProfile.ReleaseStandInLook(this);
    }

    /// <summary>A lid's turn about its hinge: 0 shut, 1 open.</summary>
    public void SetLid(Transform hinge, float open)
    {
        if (hinge == null) return;
        open = Mathf.Clamp01(open);
        if (hinge == farLid) farOpen = open;
        else if (hinge == nearLid) nearOpen = open;
        hinge.localRotation = Quaternion.Euler(open * lidOpen, 0f, 0f);
    }

    /// <summary>How open a lid is (0 shut, 1 open), as SetLid last left it.</summary>
    public float LidOpen(Transform hinge) => hinge == farLid ? farOpen : hinge == nearLid ? nearOpen : 0f;

    float farOpen, nearOpen;

    // ---------- the lids' colour at night (16 Nov 2026, Round 2: the lid blew out to white under the wall lamp) ----------

    /// <summary>
    /// The lids' colour at night, times their material's own (1 = as the model is). The shipped look: half (16 Nov 2026, the
    /// sweep's second and fourth runs): under the lamp at its own strength the lids' brightest pixel is 215 of 255 where it was
    /// 252 with 12% of them blown; x0.6 holds by two levels only (233), x0.4 is a duller lid than it need be (191).
    /// </summary>
    public const float ChosenLidShade = .5f;
    /// <summary>The lids' shade tonight (a lab may try others for one Play session; put back at every Play).</summary>
    public static float LidShade = ChosenLidShade;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() => LidShade = ChosenLidShade;

    static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
    static readonly int LegacyColor = Shader.PropertyToID("_Color");

    struct LidWas { public Renderer renderer; public Material[] materials; }
    readonly List<LidWas> lidsWere = new List<LidWas>();
    readonly List<(Material copy, Color baseColor, Color legacy)> lidCopies = new List<(Material copy, Color baseColor, Color legacy)>();

    /// <summary>The renderers of both lids (under their hinges).</summary>
    public void LidRenderers(List<Renderer> into)
    {
        into.Clear();
        foreach (Transform hinge in new[] { nearLid, farLid })
            if (hinge != null) into.AddRange(hinge.GetComponentsInChildren<Renderer>(true));
    }

    /// <summary>
    /// The lids at LidShade: the first time, their renderers get copies of their materials (never the assets: the dumpster's
    /// atlas is shared with the city), then the copies' base colour is the original's times the shade. At 1 with no copies yet,
    /// nothing is made. NightZero calls it as the bins open; UnshadeLids puts the originals back.
    /// </summary>
    public void ShadeLids()
    {
        float shade = Mathf.Max(0f, LidShade);
        if (lidCopies.Count == 0)
        {
            if (Mathf.Approximately(shade, 1f)) return;
            var renderers = new List<Renderer>();
            LidRenderers(renderers);
            var made = new Dictionary<Material, Material>();
            foreach (Renderer r in renderers)
            {
                if (r == null) continue;
                Material[] originals = r.sharedMaterials;
                var copies = (Material[])originals.Clone();
                for (int i = 0; i < copies.Length; i++)
                {
                    Material m = originals[i];
                    if (m == null) continue;
                    if (!made.TryGetValue(m, out Material copy))
                    {
                        copy = new Material(m) { name = m.name + " (the lid at night)", hideFlags = HideFlags.DontSave };
                        made.Add(m, copy);
                        lidCopies.Add((copy, m.HasProperty(BaseColor) ? m.GetColor(BaseColor) : Color.white,
                            m.HasProperty(LegacyColor) ? m.GetColor(LegacyColor) : Color.white));
                    }
                    copies[i] = copy;
                }
                lidsWere.Add(new LidWas { renderer = r, materials = originals });
                r.sharedMaterials = copies;
            }
        }
        foreach (var lid in lidCopies)
        {
            if (lid.copy == null) continue;
            Color b = lid.baseColor, l = lid.legacy;
            if (lid.copy.HasProperty(BaseColor)) lid.copy.SetColor(BaseColor, new Color(b.r * shade, b.g * shade, b.b * shade, b.a));
            if (lid.copy.HasProperty(LegacyColor)) lid.copy.SetColor(LegacyColor, new Color(l.r * shade, l.g * shade, l.b * shade, l.a));
        }
    }

    /// <summary>The lids' own materials back, the copies gone (the bins' night is over, or the set goes).</summary>
    public void UnshadeLids()
    {
        foreach (LidWas was in lidsWere)
            if (was.renderer != null) was.renderer.sharedMaterials = was.materials;
        foreach (var lid in lidCopies)
            if (lid.copy != null) Destroy(lid.copy);
        lidsWere.Clear();
        lidCopies.Clear();
    }

    /// <summary>For reports: how the lids are shaded now.</summary>
    public string DescribeLids() => lidCopies.Count == 0 ? "the lids as the model is (no copies)"
        : $"the lids shaded x{LidShade:0.00} ({lidCopies.Count} material copies, on {lidsWere.Count} renderers; property {(lidCopies[0].copy != null && lidCopies[0].copy.HasProperty(BaseColor) ? "_BaseColor" : "_Color")})";

    public string Describe() =>
        $"The bins: back door {(insideDoor != null && outsideDoor != null ? "set" : "MISSING")}, dumpster lids {(nearLid != null && farLid != null ? "set" : "MISSING")}, " +
        $"lamp {(lamp != null ? "set" : "none")}, reveal camera {(revealCamera != null ? "set" : "none")}, corner gnome {(cornerGnome != null ? "set" : "none")}, " +
        $"corner cups {(cornerCups != null ? cornerCups.transform.childCount + " on the crate" : "none (Night 2 1)")}, " +
        $"corner cones {(cornerCones != null ? cornerCones.transform.childCount + " by the bins" : "none (Night 3 1)")}, " +
        $"bag {(bag != null ? bag.name : "none")}, his look {(look != null ? look.name : "none")}.";
}
