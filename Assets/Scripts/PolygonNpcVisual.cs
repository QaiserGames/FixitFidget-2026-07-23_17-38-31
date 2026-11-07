using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// A presentation-only POLYGON City body for walk-ins, patrons and street
/// neighbours. The actor keeps everything it already had: its own skeleton and
/// Animator, navigation, interaction targets, patience bar and speech bubble.
/// This component only hides the actor's skinned renderers and makes the
/// purchased body copy the actor's animated skeleton, bone by bone.
///
/// WHY A BONE FOLLOWER AND NOT UNITY'S HUMANOID RETARGETING
/// The café's walk, idle and interact clips come from the Quaternius rig, whose
/// feet hang from the rig root (IK-style) and whose legs are not children of
/// the hips. Unity's Humanoid avatar cannot describe that hierarchy, so those
/// clips cannot be turned into humanoid clips. Both rigs share a T-pose,
/// though, so each frame the follower measures how far every source bone has
/// turned away from its T-pose (in the character's own space) and turns the
/// matching POLYGON bone by the same amount from its T-pose. Hierarchy
/// differences stop mattering, and whatever the actor does - walk, idle,
/// interact, a head turn - the new body does too.
///
/// SITTING
/// The two skeletons share a T-pose but not their proportions: the city bodies
/// have shorter legs and longer arms and torsos, and their leg roots sit below
/// their Hips bone where the Quaternius rig's sit well above it. Copying turns
/// (and the Hips bone's travel) is right for walking, but on a chair it sinks
/// the body into the seat and the floor and pushes it back through the
/// backrest. So while NpcSeating reports the actor as seated, the follower also
/// fits the body to the chair, blending in as the rig's hips come down:
///  * its hip joints go where the rig's hip joints are (the rig's are fitted to
///    the café's chairs by the sit bake and NpcSeating);
///  * each foot is planted where the rig's foot is (two-bone leg IK);
///  * a hand that rests on the rig's thigh rests on the body's own thigh
///    (two-bone arm IK), instead of hanging through the chair;
///  * its shoulders stay square. The rig's sit clips roll its collarbones
///    back, and copied onto these longer collarbones that swung each shoulder
///    joint about 12 cm behind and 6 cm below the collarbone: the arms sank
///    into the torso and, seen from the front or from the game camera, the
///    shoulders seemed to disappear. While seated each collarbone is turned so
///    its shoulder joint keeps the direction it has in the body's own T-pose
///    (relative to the chest), and the arm IK then reaches the lap from there.
///
/// FINGERS AND FACES (27 Sept 2026, with the Mixamo clips)
///  * The body's fingers copy the rig's the same way as the rest: thumb, index
///    finger, and the other three as one chain (the city bodies have one bone
///    chain for middle, ring and little finger; it follows the rig's middle
///    finger). Without it a thumbs-up, a point or a hand round a phone showed as
///    an open hand. Each is looked up under its own hand, whichever way the look
///    names them: "Thumb_01" on both hands (Unity calls the second one
///    "Thumb_01 1"), or "Thumb_01_L" / "Thumb_01_R".
///  * The phone at the ear: while someone is on a call (NpcBeats calls
///    <see cref="HoldPhoneToEar"/> every frame), the arm reaches so that the
///    phone in the hand lies against this body's own ear (measured on each look's
///    head mesh by Fixit Fidget > NPC > Mixamo 3). These bodies' heads are much
///    wider than the rig's and their arms longer, so neither copied turns (the
///    phone in front of the mouth) nor the rig's hand-to-head distance (the
///    phone across the face) put it there. A two-bone arm reach, as for the hands
///    on the thighs; the hand keeps its turn and nothing else moves.
///
/// Named regulars keep their authored appearance, or wear the stand-in look their
/// profile names (CustomerProfile.StandInLook, e.g. Grace until her own model
/// exists); nobody else wears a regular's stand-in look. When the purchased art is
/// missing (for example a fresh clone of the public repository, which never
/// contains Synty files) nothing changes and the original body stays visible.
///
/// DEALT, NOT HASHED (14 Oct 2026, NPC wave 2; the veteran playtester, 13 Oct: 8
/// of 10 in the same red shirt; his girlfriend: "it seems robotic"). The look was
/// a hash: patrons by (k+1) x 2654435761 / 1000 % 17, which walks the list in
/// near-steps of five (his Day 1: 14 patrons in 7 looks, three looks on 8 of
/// them), walk-ins by their name's FNV hash (4 of the 15 names in one coat, 5 of
/// them in the other sex's body). Now everyone else gets the look worn by the
/// fewest people in the café right now, from their name's sex when it has one
/// (<see cref="RegisterNameSexes"/>), ties at random; a look counts as worn from
/// the moment it is applied. The CC0 share is a plain roll, its five outfits dealt
/// the same way, and never for a woman's name: they are men's bodies (Quaternius'
/// Modular Men, Assets/Art/PlaceholderNeighbors/README.md). Optional palette
/// swaps (<see cref="paletteAlternates"/>, empty until the line-up allows them)
/// recolour a look's atlas, dealt the same way among people in the same look.
/// </summary>
[DisallowMultipleComponent, DefaultExecutionOrder(150)]
public sealed class PolygonNpcVisual : MonoBehaviour
{
    [Tooltip("Presentation-only bodies (prefabs built by Fixit Fidget > City pack). Missing entries are skipped.")]
    [SerializeField] private GameObject[] appearancePrefabs = Array.Empty<GameObject>();
    [Tooltip("Share of anonymous walk-ins that keep the body they already have (the CC0 placeholder looks).")]
    [SerializeField, Range(0f, 1f)] private float keepOriginalShare;
    [Tooltip("-1 picks a look from the walk-in's name; 0 or more always uses that look (street neighbours).")]
    [SerializeField] private int fixedAppearance = -1;
    [Tooltip("0 sizes the new body so its hips sit at the actor's hip height (same overall height).")]
    [SerializeField, Min(0f)] private float visualScale;
    [Tooltip("While the actor sits, fit the body to the chair (hip joints, planted feet, hands resting on the thighs) " +
             "instead of only copying turns, which would sink it into the seat and push it through the backrest.")]
    [SerializeField] private bool fitWhileSeated = true;
    [Tooltip("Height of a resting wrist above the centre line of the thigh it rests on, in the actor's own units " +
             "(thigh thickness plus the hand under the wrist).")]
    [SerializeField, Range(0f, .3f)] private float restingWristAboveThigh = .14f;
    [Tooltip("How much higher than the rig's hip joints this body's sit while seated, in the actor's own units. The " +
             "city bodies' thighs are thicker than the rig's, so at exactly the rig's height they sink into the seat.")]
    [SerializeField, Range(0f, .1f)] private float seatedHipLift = .025f;
    [Tooltip("While seated, how far each collarbone is turned back to its own T-pose direction relative to the chest " +
             "(0 = copy the rig's collarbones, 1 = square shoulders). The rig's sit clips roll the collarbones back, " +
             "which on these bodies pulls the shoulders into the torso.")]
    [SerializeField, Range(0f, 1f)] private float seatedShoulderSettle = .9f;
    [Tooltip("Copy the rig's fingers (thumb, index finger, and the other three as one chain). Off: open hands, as before.")]
    [SerializeField] private bool copyFingers = true;
    [Tooltip("On a phone call, reach so that the phone lies against this body's ear. Off: copy the turns only, which " +
             "carries the phone in front of the mouth on these longer arms.")]
    [SerializeField] private bool handsToFace = true;

    [Header("Palette swaps (NPC wave 2, step 6)")]
    [Tooltip("The atlas material, by name, that the alternates below replace on a dealt look's body (e.g. PolygonCity_01_A). " +
             "Set by Fixit Fidget > NPC > Wave 2 6b, only for an atlas the line-up found on the looks. Empty: no swaps.")]
    [SerializeField] private string paletteBase = "";
    [Tooltip("Alternate colourings of that atlas (Assets/Synty/PolygonCity/Materials/Alts). Each walk-in or patron in a look " +
             "drawn with it gets the colouring fewest people in the same look wear (the base counts as one). Strike off any " +
             "whose line-up photo turns skin or hair an unnatural colour. Empty: no swaps.")]
    [SerializeField] private Material[] paletteAlternates = Array.Empty<Material>();

    /// <summary>Whose body a name walks in wearing (14 Oct 2026, NPC wave 2): a woman's, a man's, or either.</summary>
    public enum NameSex { Any, Woman, Man }

    // Source (Quaternius rig) bone -> POLYGON bone, parents before children.
    public static readonly string[] SourceBones =
    {
        "Hips", "Abdomen", "Torso", "Chest", "Neck", "Head",
        "Shoulder.L", "UpperArm.L", "LowerArm.L", "Wrist.L",
        "Shoulder.R", "UpperArm.R", "LowerArm.R", "Wrist.R",
        "UpperLeg.L", "LowerLeg.L", "Foot.L",
        "UpperLeg.R", "LowerLeg.R", "Foot.R",
    };
    public static readonly string[] TargetBones =
    {
        "Hips", "Spine_01", "Spine_02", "Spine_03", "Neck", "Head",
        "Clavicle_L", "Shoulder_L", "Elbow_L", "Hand_L",
        "Clavicle_R", "Shoulder_R", "Elbow_R", "Hand_R",
        "UpperLeg_L", "LowerLeg_L", "Ankle_L",
        "UpperLeg_R", "LowerLeg_R", "Ankle_R",
    };

    // Rig finger bone (plus ".L"/".R") -> city body finger bone. Joint for joint, measured in
    // the T-poses (Mixamo 3 prints them): the palm bone (1 / _01) and the three finger joints,
    // e.g. the rig's knuckle Index2 is 15.2 cm from the wrist and the body's IndexFinger_02
    // 15.1 cm. The city bodies' middle, ring and little fingers are one chain ("Finger"); it
    // follows the rig's middle finger.
    public static readonly (string rig, string body)[] FingerBones =
    {
        ("Thumb1", "Thumb_01"), ("Thumb2", "Thumb_02"), ("Thumb3", "Thumb_03"),
        ("Index1", "IndexFinger_01"), ("Index2", "IndexFinger_02"), ("Index3", "IndexFinger_03"), ("Index4", "IndexFinger_04"),
        ("Middle1", "Finger_01"), ("Middle2", "Finger_02"), ("Middle3", "Finger_03"), ("Middle4", "Finger_04"),
    };

    // Indexes into SourceBones / TargetBones.
    private const int Hips = 0, Chest = 3, Head = 5, ClavicleL = 6, UpperArmL = 7, LowerArmL = 8, WristL = 9,
        ClavicleR = 10, UpperArmR = 11, LowerArmR = 12, WristR = 13,
        UpperLegL = 14, LowerLegL = 15, FootL = 16, UpperLegR = 17, LowerLegR = 18, FootR = 19;

    // Every body in the scene (enabled), for dealing looks: who wears what right now.
    private static readonly List<PolygonNpcVisual> everyone = new List<PolygonNpcVisual>();
    // The names' sexes, as the CustomerSpawner registers them from its list beside its first names (the scene's data, his
    // sister's to correct). A name it doesn't list is Any.
    private static readonly Dictionary<string, NameSex> nameSexes = new Dictionary<string, NameSex>(StringComparer.OrdinalIgnoreCase);
    private GameObject instance;
    // The look worn, by name (lists differ between the Customer and Patron prefabs, so looks are compared by name), and
    // the palette: -1 the look's own colouring, else an index into paletteAlternates.
    private string activeLookName = "";
    private int activePalette = -1;
    private SkinnedMeshRenderer[] hiddenRenderers;
    private bool[] hiddenWasEnabled;
    private Animator sourceAnimator;
    private AnimatorCullingMode sourceCulling;
    private Transform[] source, target;
    private Quaternion[] sourceBind, targetBind;
    // T-pose positions: the actor's rig in the actor's space, the new body in its own (unscaled) space.
    private Vector3[] sourceBindPosition, targetBindPosition;
    private float hipsScale = 1f, bodyScale = 1f;
    // Fingers (optional: skipped where a body or the rig lacks them).
    private Transform[] fingerSource = Array.Empty<Transform>(), fingerTarget = Array.Empty<Transform>();
    private Quaternion[] fingerSourceBind = Array.Empty<Quaternion>(), fingerTargetBind = Array.Empty<Quaternion>();

    public int AppearanceCount => appearancePrefabs.Length;
    public int FixedAppearance => fixedAppearance;
    public float KeepOriginalShare => keepOriginalShare;
    public int ActiveAppearance { get; private set; } = -1;
    public string ActiveAppearanceName => instance != null ? appearancePrefabs[ActiveAppearance].name : "Original";
    /// <summary>The palette alternate this body wears (its material's name), or "" for the look's own colouring (checks).</summary>
    public string ActivePaletteName => activePalette >= 0 && activePalette < paletteAlternates.Length && paletteAlternates[activePalette] != null
        ? paletteAlternates[activePalette].name : "";
    /// <summary>The sex their name asks for (Any for patrons and names nobody listed): what the look was dealt from (checks).</summary>
    public NameSex DealtFor { get; private set; } = NameSex.Any;
    /// <summary>Whether a look's name makes it a woman's body ("Female" or "Woman" in it; all 17 city looks follow that naming).</summary>
    public static bool IsWomansLook(string lookName) =>
        !string.IsNullOrEmpty(lookName) && (lookName.Contains("Female") || lookName.Contains("Woman"));
    public GameObject VisualInstance => instance;
    /// <summary>
    /// Set by NpcSeating from the first step towards a chair until the NPC is back on its feet (and by the
    /// editor's sit tools). The chair fitting only blends in while this is on and the rig's hips are low.
    /// </summary>
    public bool Seated { get; set; }
    /// <summary>How much higher the body's hips sit than they would from copying alone, metres (0 standing).</summary>
    public float SeatedLift { get; private set; }
    /// <summary>Finger bones this body copies from the rig (0 without fingers), for checks.</summary>
    public int FingerCount => fingerTarget.Length;
    /// <summary>How far each hand was moved to put the phone at the ear in the last frame, 0-1 (left, right), for checks.</summary>
    public Vector2 HandsAtFace { get; private set; }
    /// <summary>After that reach, how far the phone's speaker is from its spot at the ear, metres (for checks).</summary>
    public float PhoneFromEar { get; private set; }

    // The phone at the ear, per hand (left, right): how much, where the ear is in the
    // head bone's space, where the phone's speaker is in the hand bone's space, and
    // half the phone's thickness in metres.
    private readonly float[] earWeight = new float[2];
    private readonly Vector3[] earInHead = new Vector3[2], phoneInHand = new Vector3[2];
    private readonly float[] phoneHalf = new float[2];

    /// <summary>
    /// For this frame: reach with the <paramref name="left"/> (or right) hand so that the phone's
    /// speaker (at <paramref name="speakerInHand"/> in the hand bone's space) lies against the ear
    /// at <paramref name="earInHeadBone"/> (in the head bone's space). NpcBeats calls it every
    /// frame of a call; it lapses when not called.
    /// </summary>
    public void HoldPhoneToEar(bool left, float weight, Vector3 earInHeadBone, Vector3 speakerInHand, float phoneHalfThickness)
    {
        int side = left ? 0 : 1;
        earWeight[side] = Mathf.Clamp01(weight);
        earInHead[side] = earInHeadBone;
        phoneInHand[side] = speakerInHand;
        phoneHalf[side] = Mathf.Max(0f, phoneHalfThickness);
    }

    /// <summary>This body's hand bone (Hand_L / Hand_R), or null without a city look. NpcBeats puts the phone in it.</summary>
    public Transform CityHand(bool left) => instance != null && target != null ? target[left ? WristL : WristR] : null;
    /// <summary>This body's head bone, or null without a city look (NpcCup: where the mouth is for a sip).</summary>
    public Transform CityHead => instance != null && target != null ? target[Head] : null;

    // ---------- the hand's reach for a sip, and the table kept clear (Round 5, 7 Nov 2026) ----------
    //
    // THE SIP (the 1 Nov plan, Theme 12: "Guests sit and drink"; the Café life lab's "the sip"). There is no drinking clip, so
    // NpcCup moves the hand: to the cup on the table, up to the mouth, back down. It asks here every frame of the sip (as NpcBeats
    // asks for the phone at the ear), a two-bone arm reach on this body's own arm, the hand keeping its turn; it lapses when not
    // asked.
    //
    // THE HANDS OFF THE TABLE (his N125 of 1 Nov, 30:16: "Why is their hands going through the table?"; Grace rising from a bistro
    // table, her hand into the top, F1789). NpcSeating tells this body where the table top in front of its seat is (TableTopAt) for
    // as long as it is in or getting out of the chair. A hand that would be inside the top's slab (within its outline and between
    // its surface and a hand's depth under it) rests on the top instead: a hand pushing on the table to stand up, never through it.
    // A hand under the table (in the lap) is left alone. With NpcSeating's way out of the chair (the body clear of the table as it
    // rises), this is the guard, not the whole fix.
    private readonly float[] reachWeight = new float[2];
    private readonly Vector3[] reachGoal = new Vector3[2];
    private bool tableKnown;
    private Bounds tableTop;
    private float tableTopY;

    /// <summary>
    /// For this frame: the <paramref name="left"/> (or right) hand reaches its wrist to <paramref name="wristGoal"/> (world), by
    /// <paramref name="weight"/> (0-1). NpcCup calls it every frame of a sip; it lapses when not called. Nothing without a city look.
    /// </summary>
    public void ReachHand(bool left, Vector3 wristGoal, float weight)
    {
        int side = left ? 0 : 1;
        reachWeight[side] = Mathf.Clamp01(weight);
        reachGoal[side] = wristGoal;
    }

    /// <summary>The table top in front of the seat (NpcSeating, while in or getting out of a chair): its outline and its surface.</summary>
    public void TableTopAt(Bounds outline, float surfaceY)
    {
        tableKnown = true;
        tableTop = outline;
        tableTopY = surfaceY;
    }

    /// <summary>No table in front any more (NpcSeating, back on their feet).</summary>
    public void NoTableTop() => tableKnown = false;

    /// <summary>For the checks: hands kept out of the table top since the session began (frames x hands).</summary>
    public static int HandsKeptOffTables { get; private set; }
    /// <summary>For the checks: frames a sip reach was applied on this body.</summary>
    public int ReachFrames { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetKept() => HandsKeptOffTables = 0;

    private void ReachHands()
    {
        for (int side = 0; side < 2; side++)
        {
            float w = reachWeight[side];
            reachWeight[side] = 0f;   // asked for again next frame while the sip lasts
            if (w <= 0f) continue;
            Transform shoulder = target[side == 0 ? UpperArmL : UpperArmR], elbow = target[side == 0 ? LowerArmL : LowerArmR];
            Transform hand = target[side == 0 ? WristL : WristR];
            if (shoulder == null || elbow == null || hand == null) continue;
            Quaternion handTurn = hand.rotation;
            SolveTwoBone(shoulder, elbow, hand, Vector3.Lerp(hand.position, reachGoal[side], w), -transform.forward);
            hand.rotation = handTurn;
            ReachFrames++;
        }
    }

    private void KeepHandsOffTheTable()
    {
        if (!tableKnown || !Seated) return;
        float unit = Mathf.Max(1e-4f, transform.lossyScale.y);
        float margin = .045f * unit, depth = .08f * unit;
        for (int side = 0; side < 2; side++)
        {
            Transform shoulder = target[side == 0 ? UpperArmL : UpperArmR], elbow = target[side == 0 ? LowerArmL : LowerArmR];
            Transform hand = target[side == 0 ? WristL : WristR];
            if (shoulder == null || elbow == null || hand == null) continue;
            Vector3 at = hand.position;
            if (at.x < tableTop.min.x - margin || at.x > tableTop.max.x + margin || at.z < tableTop.min.z - margin || at.z > tableTop.max.z + margin) continue;
            if (at.y >= tableTopY + margin || at.y < tableTopY - depth) continue;   // over the top already, or under it (a lap)
            Quaternion handTurn = hand.rotation;
            SolveTwoBone(shoulder, elbow, hand, new Vector3(at.x, tableTopY + margin, at.z), -transform.forward);
            hand.rotation = handTurn;
            HandsKeptOffTables++;
        }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        everyone.Clear();
        nameSexes.Clear();
    }

    private void OnEnable() { if (!everyone.Contains(this)) everyone.Add(this); }
    private void OnDisable() => everyone.Remove(this);

    /// <summary>
    /// The walk-in names' sexes (14 Oct 2026, NPC wave 2): the CustomerSpawner registers its list beside its first names each
    /// morning. Named walk-ins are then dealt only their own sex's looks (and a woman's name never the CC0 men's bodies). A
    /// name with no entry, or entries missing: Any.
    /// </summary>
    public static void RegisterNameSexes(string[] names, NameSex[] sexes)
    {
        if (names == null) return;
        for (int i = 0; i < names.Length; i++)
        {
            if (string.IsNullOrWhiteSpace(names[i])) continue;
            nameSexes[names[i].Trim()] = sexes != null && i < sexes.Length ? sexes[i] : NameSex.Any;
        }
    }

    /// <summary>The sex a walk-in's name asks for (<see cref="RegisterNameSexes"/>), Any when nobody listed it.</summary>
    public static NameSex SexOfName(string name) =>
        !string.IsNullOrWhiteSpace(name) && nameSexes.TryGetValue(name.Trim(), out NameSex sex) ? sex : NameSex.Any;

    /// <summary>Names registered so far (checks).</summary>
    public static int NameSexesKnown => nameSexes.Count;

    public void Configure(GameObject[] choices, float keepOriginal, int fixedIndex, float scale = 0f)
    {
        appearancePrefabs = choices ?? Array.Empty<GameObject>();
        keepOriginalShare = Mathf.Clamp01(keepOriginal);
        fixedAppearance = fixedIndex;
        visualScale = Mathf.Max(0f, scale);
    }

    // 26 Oct 2026 (Art fixes) a01, "a second person inside each customer" (the art audit, 23 Oct: "a blonde woman in a red coat is
    // drawn inside every customer you serve"; his answer: "if it is a problem, then fix it"). The cause: the actor's own CC0
    // walk-in outfits (NpcVisualVariants) switch one outfit's renderers on in their Start. The notes below assumed that Start
    // runs before this one; Unity doesn't promise the order of two scripts' Start on one object, and when it ran after, the
    // outfit came back on over the city look: two bodies on one skeleton, moving together (the city look is scaled to the
    // rig's hips, so its hair and sleeves stick out round the smaller CC0 body). Now the outfits are quietened once this
    // body has been dealt (a city look on, or the CC0 share's outfit picked), whichever Start runs first, and LateUpdate
    // keeps the hidden body hidden while a look is on. The same game code runs in the labs and in play: a game bug,
    // seen mostly up close (first person at the till and the repair bar), so he rarely met it from the overhead.
    private void QuietOutfits()
    {
        NpcVisualVariants outfits = GetComponent<NpcVisualVariants>();
        if (outfits != null) outfits.enabled = false;   // its Start (if it hasn't run) never runs; the renderers stay as dealt
    }

    // 26 Oct 2026 (Art fixes) a04, "seated customers lose their heads" (the art audit: "from the side the hard-hat man has no head;
    // from the front he has it"; his answer: "if that is an issue that you notice, definitely fix it"). It is real: each body part
    // (head, hat, torso, legs) is its own skinned mesh, culled by a box fitted to that part in the standing pose and carried by
    // its root bone. Seated, the head drops about half a metre below its standing box, so a camera close enough to frame only
    // the head and shoulders (the walking first person, about 2 m) can have the box off screen while the head is on it: Unity
    // skips the head. Each part's box now covers the whole body plus a margin (computed once, from the parts' own boxes, so it
    // costs nothing per frame), instead of ticking Update When Offscreen (which would skin every hidden body every frame).
    internal static void WidenBounds(IList<SkinnedMeshRenderer> parts, float margin)
    {
        if (parts == null) return;
        bool any = false;
        Bounds all = default;
        var corner = new Vector3[8];
        foreach (SkinnedMeshRenderer part in parts)
        {
            if (part == null || part.sharedMesh == null) continue;
            Transform space = part.rootBone != null ? part.rootBone : part.transform;
            Corners(part.localBounds, corner);
            for (int c = 0; c < 8; c++)
            {
                Vector3 world = space.TransformPoint(corner[c]);
                if (!any) { all = new Bounds(world, Vector3.zero); any = true; }
                else all.Encapsulate(world);
            }
        }
        if (!any) return;
        all.Expand(margin * 2f);
        Corners(all, corner);
        foreach (SkinnedMeshRenderer part in parts)
        {
            if (part == null || part.sharedMesh == null) continue;
            Transform space = part.rootBone != null ? part.rootBone : part.transform;
            var local = new Bounds(space.InverseTransformPoint(corner[0]), Vector3.zero);
            for (int c = 1; c < 8; c++) local.Encapsulate(space.InverseTransformPoint(corner[c]));
            part.localBounds = local;
        }
    }

    private static void Corners(Bounds b, Vector3[] into)
    {
        Vector3 min = b.min, max = b.max;
        for (int c = 0; c < 8; c++)
            into[c] = new Vector3((c & 1) == 0 ? min.x : max.x, (c & 2) == 0 ? min.y : max.y, (c & 4) == 0 ? min.z : max.z);
    }

    // How far beyond the whole body each part's culling box reaches (metres, world): a seated lean and a reach to the table.
    private const float CullMargin = .35f;

    private void Start()
    {
        // 26 Oct 2026 (Art fixes) a04: the actor's own body parts (the CC0 outfits), before any look is dealt.
        WidenBounds(GetComponentsInChildren<SkinnedMeshRenderer>(true), CullMargin);
        // Spawners assign identity immediately after Instantiate, before Start.
        CustomerIdentity identity = GetComponent<CustomerIdentity>();
        if (identity != null && identity.IsRegular)
        {
            // A regular wears only the stand-in look their profile names, if it names one.
            int own = OwnLook(identity);
            if (own >= 0 && ApplyAppearance(own)) QuietOutfits();   // 26 Oct 2026 (Art fixes) a01
            return;
        }
        if (fixedAppearance >= 0)
        {
            if (ApplyAppearance(SkipStandIns(fixedAppearance))) QuietOutfits();   // street neighbours: their own look, as before (a01: quietened)
            return;
        }
        if (appearancePrefabs.Length == 0) return;
        // Dealt (14 Oct 2026, NPC wave 2): see the class notes. Their name's sex, when it has one (patrons: Any).
        string name = identity != null ? identity.DisplayName : null;
        DealtFor = !string.IsNullOrEmpty(name) && name != "Customer" ? SexOfName(name) : NameSex.Any;
        // The CC0 share keeps the actor's own body: a plain roll now (it was the hash's thousandths), never for a woman's
        // name (the CC0 bodies are men's), its outfit dealt as the looks are.
        if (DealtFor != NameSex.Woman && UnityEngine.Random.value < keepOriginalShare)
        {
            DealOwnOutfit();
            QuietOutfits();   // 26 Oct 2026 (Art fixes) a01: its own Start would re-pick by name hash over the dealt outfit
            return;
        }
        int index = DealLook(DealtFor);
        if (index < 0) { DealOwnOutfit(); QuietOutfits(); return; }   // no city look to wear (the purchased art missing): an outfit, dealt
        if (!ApplyAppearance(index)) return;
        QuietOutfits();   // 26 Oct 2026 (Art fixes) a01
        DealPalette();
    }

    // The look worn by the fewest people in the café right now (customers and patrons, by look name), among the looks
    // this person may wear: never a regular's stand-in, and their name's sex when it has one (Any when no look has it).
    // Ties at random. -1 when there is no look to wear.
    //
    // BY COLOUR FIRST (Round 5, 7 Nov 2026; his N140 of 1 Nov: "Everyone just wears red. It's like a redded-up place."). With the
    // colours measured (NpcLookColours: Fixit Fidget › NPC › Looks 1 reads every look in every palette from rendered pixels), the
    // look and its palette are dealt together: the colour fewest people in the café wear right now, then the look fewest wear,
    // then the palette fewest wear in that look; ties at random. The bar (the NPC looks lab): no more than 3 of 10 in one colour.
    // Without the table, as before.
    private int DealLook(NameSex sex)
    {
        Dictionary<string, int> worn = WornLooks();
        chosenPalette = null;
        NpcLookColours colours = NpcLookColours.Current;
        if (colours != null)
        {
            Dictionary<string, int> hues = WornColours(colours);
            int byColour = PickByColour(sex, worn, hues, colours);
            if (byColour < 0 && sex != NameSex.Any) byColour = PickByColour(NameSex.Any, worn, hues, colours);
            if (byColour >= 0) return byColour;
            chosenPalette = null;
        }
        int pick = PickLeastWorn(sex, worn);
        if (pick < 0 && sex != NameSex.Any) pick = PickLeastWorn(NameSex.Any, worn);
        return pick;
    }

    // Round 5: the palette dealt together with the look (its material's name; "" the look's own colouring), or null: DealPalette
    // picks as before.
    private string chosenPalette;

    private int PickByColour(NameSex sex, Dictionary<string, int> worn, Dictionary<string, int> hues, NpcLookColours colours)
    {
        int pick = -1, ties = 0;
        string pickPalette = null;
        long best = long.MaxValue;
        for (int i = 0; i < appearancePrefabs.Length; i++)
        {
            GameObject look = appearancePrefabs[i];
            if (look == null) continue;
            string lookName = look.name;
            if (CustomerProfile.IsStandInLook(lookName)) continue;
            if (sex != NameSex.Any && IsWomansLook(lookName) != (sex == NameSex.Woman)) continue;
            worn.TryGetValue(lookName, out int lookWorn);
            // 7 Nov 2026 (run 3 on his Mac, Life 4: "20 patrons in 15 looks, no look on more than 2 (most: CC0 Worker x4)"): the colour
            // ruled outright, so a family with one look dealt that look to everyone of that colour. A look two already wear costs
            // more than any colour imbalance: it comes round a third time only when every look this person may wear does.
            long repeat = lookWorn >= 2 ? 1000000000L : 0L;
            bool measured = false;
            foreach (NpcLookColours.Entry e in colours.PalettesOf(lookName))
            {
                string palette = e.palette ?? "";
                if (palette.Length > 0 && AlternateIndex(palette) < 0) continue;   // a palette these prefabs don't carry
                measured = true;
                hues.TryGetValue(e.family ?? "", out int hueWorn);
                Consider(repeat + (long)hueWorn * 1000000L + lookWorn * 1000L + PaletteWorn(lookName, palette), i, palette);
            }
            // Not measured (a look added since Looks 1 ran): its own colouring, counted with the other unknowns.
            if (!measured)
            {
                hues.TryGetValue("", out int unknown);
                Consider(repeat + (long)unknown * 1000000L + lookWorn * 1000L + PaletteWorn(lookName, ""), i, "");
            }
        }
        chosenPalette = pick >= 0 ? pickPalette : null;
        return pick;

        void Consider(long score, int index, string palette)
        {
            if (score < best) { best = score; pick = index; pickPalette = palette; ties = 1; }
            else if (score == best && UnityEngine.Random.Range(0, ++ties) == 0) { pick = index; pickPalette = palette; }
        }
    }

    // Round 5: the colours worn right now by people in the café, by family (as measured; "" for a look the table doesn't know).
    private Dictionary<string, int> WornColours(NpcLookColours colours)
    {
        var hues = new Dictionary<string, int>(StringComparer.Ordinal);
        foreach (PolygonNpcVisual other in everyone)
        {
            if (other == null || other == this || !other.InTheCafe) continue;
            string family = FamilyNow(other, colours);
            hues.TryGetValue(family, out int n);
            hues[family] = n + 1;
        }
        return hues;
    }

    /// <summary>Round 5: the colour family this body wears now, as measured (NpcLookColours), or "" when unknown.</summary>
    public static string FamilyNow(PolygonNpcVisual who, NpcLookColours colours)
    {
        if (who == null || colours == null) return "";
        return who.instance != null ? colours.FamilyOf(who.activeLookName, who.ActivePaletteName) : colours.FamilyOf(OwnOutfitKey(who), "");
    }

    // How many people in the café wear this look in this palette now.
    private int PaletteWorn(string lookName, string palette)
    {
        int n = 0;
        foreach (PolygonNpcVisual other in everyone)
            if (other != null && other != this && other.instance != null && other.InTheCafe && other.activeLookName == lookName
                && other.ActivePaletteName == (palette ?? "")) n++;
        return n;
    }

    // The palette alternate with this material name on these prefabs, or -1.
    private int AlternateIndex(string materialName)
    {
        if (string.IsNullOrEmpty(materialName) || paletteAlternates == null) return -1;
        for (int i = 0; i < paletteAlternates.Length; i++)
            if (paletteAlternates[i] != null && paletteAlternates[i].name == materialName) return i;
        return -1;
    }

    private int PickLeastWorn(NameSex sex, Dictionary<string, int> worn)
    {
        int pick = -1, fewest = int.MaxValue, ties = 0;
        for (int i = 0; i < appearancePrefabs.Length; i++)
        {
            GameObject look = appearancePrefabs[i];
            if (look == null) continue;
            string lookName = look.name;
            if (CustomerProfile.IsStandInLook(lookName)) continue;
            if (sex != NameSex.Any && IsWomansLook(lookName) != (sex == NameSex.Woman)) continue;
            worn.TryGetValue(lookName, out int n);
            if (n < fewest) { fewest = n; pick = i; ties = 1; }
            else if (n == fewest && UnityEngine.Random.Range(0, ++ties) == 0) pick = i;   // an even chance among the ties
        }
        return pick;
    }

    // The looks worn right now by people in the café (anyone with a customer's or a patron's brain), by name; also the
    // CC0 outfits of those who kept their own body, by their outfit's label, under "CC0/".
    private Dictionary<string, int> WornLooks()
    {
        var worn = new Dictionary<string, int>(StringComparer.Ordinal);
        foreach (PolygonNpcVisual other in everyone)
        {
            if (other == null || other == this || !other.InTheCafe) continue;
            string key = other.instance != null ? other.activeLookName : OwnOutfitKey(other);
            if (string.IsNullOrEmpty(key)) continue;
            worn.TryGetValue(key, out int n);
            worn[key] = n + 1;
        }
        return worn;
    }

    // Someone in the café: a customer or a patron (street neighbours, Ace's body and Grace at home have neither).
    private bool InTheCafe => GetComponent<CustomerBrain>() != null || GetComponent<PatronBrain>() != null;

    private static string OwnOutfitKey(PolygonNpcVisual who)
    {
        NpcVisualVariants outfits = who.GetComponent<NpcVisualVariants>();
        return outfits != null && outfits.ActiveAppearance >= 0 ? "CC0/" + outfits.ActiveAppearanceName : "";
    }

    // The CC0 share: the actor keeps its own body, in the outfit fewest people who kept theirs wear (NpcVisualVariants
    // may already have shown one by its own rule in its Start: this deals over it, and Start then quietens it so a Start
    // that runs later can't deal over this; 26 Oct 2026, Art fixes a01).
    private void DealOwnOutfit()
    {
        NpcVisualVariants outfits = GetComponent<NpcVisualVariants>();
        if (outfits == null || !outfits.enabled || outfits.AppearanceCount == 0) return;
        Dictionary<string, int> worn = WornLooks();
        // Round 5: by colour first when the colours are measured (as DealLook), then the outfit fewest wear.
        NpcLookColours colours = NpcLookColours.Current;
        Dictionary<string, int> hues = colours != null ? WornColours(colours) : null;
        int pick = -1, ties = 0;
        long fewest = long.MaxValue;
        for (int i = 0; i < outfits.AppearanceCount; i++)
        {
            // Playtest 1 Nov 2026 (Deshawn in "the guy that's in the bin"'s suit): never an outfit that looks like a kept look
            // (CustomerProfile.IsKeptOutfit: the CC0 "Suit" while the man at the bins' look is his alone). Skipped here, not
            // only refused by NpcVisualVariants, so the even spread is over the outfits that can be worn.
            if (outfits.IsKept(i)) continue;
            string key = "CC0/" + outfits.LabelOf(i);
            worn.TryGetValue(key, out int n);
            int hue = 0;
            if (hues != null) hues.TryGetValue(colours.FamilyOf(key, ""), out hue);
            long score = (long)hue * 1000L + n;
            if (score < fewest) { fewest = score; pick = i; ties = 1; }
            else if (score == fewest && UnityEngine.Random.Range(0, ++ties) == 0) pick = i;
        }
        if (pick >= 0) outfits.ApplyAppearance(pick);
    }

    // Palette swaps (step 6): when this look's body is drawn with the palette's base atlas, the colouring fewest people
    // in the same look wear (the look's own counts as one choice). Nothing when no alternates are allowed.
    //
    // Round 5: the palette dealt with the look by colour (chosenPalette) when the colours are measured; and an alternate may
    // name its own base atlas before "__" (Looks 2 names its recolours "PolygonCity_01_A__Navy", and could recolour another
    // pack's atlas the same way): it replaces that material, on a body drawn with it. The pack's own alternates (14 Oct) have no
    // "__": they replace Palette Base, as before.
    private void DealPalette()
    {
        activePalette = -1;
        string chosen = chosenPalette;
        chosenPalette = null;
        if (instance == null || paletteAlternates == null || paletteAlternates.Length == 0) return;
        if (chosen != null)
        {
            int at = AlternateIndex(chosen);
            if (at >= 0 && Wears(BaseOf(paletteAlternates[at]))) Recolour(at);
            return;   // "" (its own colouring), or one it can't wear: as it is
        }
        var worn = new int[paletteAlternates.Length + 1];   // [0] the look's own colouring, [i + 1] alternate i
        foreach (PolygonNpcVisual other in everyone)
            if (other != null && other != this && other.instance != null && other.InTheCafe && other.activeLookName == activeLookName)
                worn[Mathf.Clamp(other.activePalette + 1, 0, worn.Length - 1)]++;
        int pick = -1, fewest = int.MaxValue, ties = 0;
        for (int i = 0; i < worn.Length; i++)
        {
            if (i > 0 && (paletteAlternates[i - 1] == null || !Wears(BaseOf(paletteAlternates[i - 1])))) continue;
            if (worn[i] < fewest) { fewest = worn[i]; pick = i; ties = 1; }
            else if (worn[i] == fewest && UnityEngine.Random.Range(0, ++ties) == 0) pick = i;
        }
        if (pick <= 0) return;
        Recolour(pick - 1);
    }

    // Alternate <paramref name="index"/> in place of its base atlas on this body.
    private void Recolour(int index)
    {
        Material alternate = paletteAlternates[index];
        string baseName = BaseOf(alternate);
        foreach (SkinnedMeshRenderer part in visibleParts)
        {
            if (part == null) continue;
            Material[] materials = part.sharedMaterials;
            bool changed = false;
            for (int m = 0; m < materials.Length; m++)
                if (materials[m] != null && materials[m].name == baseName) { materials[m] = alternate; changed = true; }
            if (changed) part.sharedMaterials = materials;
        }
        activePalette = index;
    }

    /// <summary>Round 5: the atlas an alternate replaces: its name before "__" (Looks 2's recolours), else Palette Base.</summary>
    public string BaseOf(Material alternate)
    {
        if (alternate == null) return paletteBase;
        string n = alternate.name;
        int cut = n.IndexOf("__", StringComparison.Ordinal);
        return cut > 0 ? n.Substring(0, cut) : paletteBase;
    }

    // This body is drawn with a material of this name.
    private bool Wears(string materialName)
    {
        if (string.IsNullOrEmpty(materialName)) return false;
        foreach (SkinnedMeshRenderer part in visibleParts)
            if (part != null && Array.Exists(part.sharedMaterials, m => m != null && m.name == materialName)) return true;
        return false;
    }

    /// <summary>Round 5: the palette alternates these prefabs carry (the colour step and the labs).</summary>
    public IReadOnlyList<Material> PaletteAlternates => paletteAlternates;
    /// <summary>Round 5: the atlas the pack's own alternates replace (the colour step).</summary>
    public string PaletteBase => paletteBase;

    // A regular's own stand-in look in this list (CustomerProfile.StandInLook), or -1.
    private int OwnLook(CustomerIdentity identity) =>
        identity != null && identity.Profile != null ? LookIndex(identity.Profile.StandInLook) : -1;

    private int LookIndex(string lookName)
    {
        if (string.IsNullOrEmpty(lookName)) return -1;
        for (int i = 0; i < appearancePrefabs.Length; i++)
            if (appearancePrefabs[i] != null && appearancePrefabs[i].name == lookName) return i;
        return -1;
    }

    // Walk-ins, patrons and street neighbours never wear a regular's stand-in look, so
    // the regular stays recognisable: they get the next look along instead.
    private int SkipStandIns(int index)
    {
        int count = appearancePrefabs.Length;
        if (index < 0 || index >= count) return index;
        for (int step = 0; step < count; step++)
        {
            int i = (index + step) % count;
            GameObject look = appearancePrefabs[i];
            if (look == null || !CustomerProfile.IsStandInLook(look.name)) return i;
        }
        return index;
    }

    /// <summary>Swaps in look <paramref name="index"/>. Returns false (and changes nothing) when it can't.</summary>
    public bool ApplyAppearance(int index)
    {
        CustomerIdentity identity = GetComponent<CustomerIdentity>();
        if (identity != null && identity.IsRegular && index != OwnLook(identity)) return false;
        if (index < 0 || index >= appearancePrefabs.Length || appearancePrefabs[index] == null) return false;
        RemoveAppearance();

        var renderers = new List<SkinnedMeshRenderer>(GetComponentsInChildren<SkinnedMeshRenderer>(true));
        Skin[] sourceSkins = ReadSkins(renderers);
        if (!BindSkeleton(transform, sourceSkins, SourceBones, out source, out sourceBind, out sourceBindPosition)) return false;

        instance = Instantiate(appearancePrefabs[index], transform, false);
        instance.name = "City look - " + appearancePrefabs[index].name;
        // Editor previews and photos must never write the body into the scene file.
        if (!Application.isPlaying)
            foreach (Transform part in instance.GetComponentsInChildren<Transform>(true)) part.gameObject.hideFlags = HideFlags.DontSave;
        instance.transform.localPosition = Vector3.zero;
        instance.transform.localRotation = Quaternion.identity;
        instance.transform.localScale = Vector3.one;
        foreach (Animator animator in instance.GetComponentsInChildren<Animator>(true)) animator.enabled = false;
        var visualRenderers = new List<SkinnedMeshRenderer>(instance.GetComponentsInChildren<SkinnedMeshRenderer>(true));
        Skin[] targetSkins = ReadSkins(visualRenderers);
        if (!BindSkeleton(instance.transform, targetSkins, TargetBones, out target, out targetBind, out targetBindPosition)
            || targetBindPosition[Hips].y < 1e-3f || sourceBindPosition[Hips].y < 1e-3f)
        {
            DestroyInstance();
            return false;
        }
        BindFingers(sourceSkins, targetSkins);
        visibleParts = visualRenderers.ToArray();
        // Bind poses are in each root's own units, so sizing the body afterwards
        // leaves them valid; hipsScale converts the actor's hip sway into them.
        float scale = visualScale > 0f ? visualScale : sourceBindPosition[Hips].y / targetBindPosition[Hips].y;
        instance.transform.localScale = Vector3.one * scale;
        hipsScale = 1f / scale;
        bodyScale = scale;

        hiddenRenderers = renderers.ToArray();
        hiddenWasEnabled = new bool[hiddenRenderers.Length];
        for (int i = 0; i < hiddenRenderers.Length; i++)
        {
            hiddenWasEnabled[i] = hiddenRenderers[i].enabled;
            hiddenRenderers[i].enabled = false;
        }
        // Invisible skinned meshes would otherwise let the source Animator stop
        // writing bones, freezing the new body mid-stride.
        sourceAnimator = GetComponentInChildren<Animator>(true);
        if (sourceAnimator != null && sourceAnimator.gameObject.GetComponentInParent<PolygonNpcVisual>() == this
            && !sourceAnimator.transform.IsChildOf(instance.transform))
        {
            sourceCulling = sourceAnimator.cullingMode;
            sourceAnimator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        }
        else sourceAnimator = null;
        ActiveAppearance = index;
        activeLookName = appearancePrefabs[index].name;   // worn from this moment (the dealing counts it)
        activePalette = -1;
        Follow();
        WidenBounds(visibleParts, CullMargin);   // 26 Oct 2026 (Art fixes) a04: posed once, so the box is the body's as worn
        return true;
    }

    // WHY A BODY ISN'T ALWAYS POSED EVERY FRAME (30 Sept 2026, the performance pass)
    //
    // Posing is ~40 bone turns a body, and with a full café it cost 0.9 ms of every frame on the main thread
    // (the performance check). Two things cost nothing to see: a body nobody can see (not in any camera's
    // view, not even its shadow) isn't posed at all; and above about Max Follow Rate frames a second the
    // bodies take turns, each posed every other (or third) frame. At 240 fps each body is still posed 120
    // times a second, which the eye can't tell from 240, and the café's people cost half. The body moves
    // with its actor every frame either way (it is the actor's child); only the pose waits a frame. Ace's own
    // stand-in body is posed every frame (Every Frame).
    [Tooltip("Above this many frames a second, bodies take turns being posed (each at least this often). 0: every body every frame.")]
    [SerializeField, Range(0f, 240f)] private float maxFollowRate = 120f;
    /// <summary>Pose every frame whatever the rate, and even when unseen (Ace's own body).</summary>
    public bool EveryFrame { get; set; }
    /// <summary>For checks: frames this body was posed, and frames it wasn't (unseen, or its turn skipped).</summary>
    public int FollowedFrames { get; private set; }
    public int SkippedFrames { get; private set; }
    private SkinnedMeshRenderer[] visibleParts = Array.Empty<SkinnedMeshRenderer>();
    private static int followTurns;
    private readonly int followTurn = followTurns++;

    private void LateUpdate()
    {
        // 26 Oct 2026 (Art fixes) a01: while a look is on, the actor's own body stays hidden, whatever switched a part back on.
        if (instance != null && hiddenRenderers != null)
            for (int i = 0; i < hiddenRenderers.Length; i++)
                if (hiddenRenderers[i] != null && hiddenRenderers[i].enabled) hiddenRenderers[i].enabled = false;
        if (!EveryFrame && instance != null && Application.isPlaying)
        {
            bool seen = false;
            for (int i = 0; i < visibleParts.Length; i++)
                if (visibleParts[i] != null && visibleParts[i].isVisible) { seen = true; break; }
            float dt = Time.smoothDeltaTime;
            int turns = maxFollowRate > 0f && dt > 1e-5f ? Mathf.Clamp(Mathf.RoundToInt(1f / (dt * maxFollowRate)), 1, 3) : 1;
            if (!seen || turns > 1 && (Time.frameCount + followTurn) % turns != 0)
            {
                SkippedFrames++;
                return;
            }
        }
        FollowedFrames++;
        Follow();
    }

    /// <summary>Poses the new body from the actor's skeleton. Public for editor line-ups.</summary>
    public void Follow()
    {
        SeatedLift = 0f;
        if (instance == null || source == null || target == null) return;
        Quaternion inverseRoot = Quaternion.Inverse(transform.rotation);
        Quaternion visualRoot = instance.transform.rotation;
        if (source[Hips] != null && target[Hips] != null)
        {
            Vector3 now = transform.InverseTransformPoint(source[Hips].position);
            target[Hips].position = instance.transform.TransformPoint(targetBindPosition[Hips] + (now - sourceBindPosition[Hips]) * hipsScale);
        }
        for (int i = 0; i < source.Length; i++)
        {
            if (source[i] == null || target[i] == null) continue;
            Quaternion turned = inverseRoot * source[i].rotation * Quaternion.Inverse(sourceBind[i]);
            target[i].rotation = visualRoot * turned * targetBind[i];
        }
        float seated = SeatedWeight();
        if (seated > 0f) FitToChair(seated);
        HandsAtFace = handsToFace ? new Vector2(PhoneToEar(0), PhoneToEar(1)) : Vector2.zero;
        earWeight[0] = earWeight[1] = 0f;   // asked for again next frame while the call lasts
        ReachHands();             // Round 5: a sip's reach (NpcCup), after the seated fit, so it starts from the hand at rest
        KeepHandsOffTheTable();   // Round 5: last, so nothing above leaves a hand in the table top
        // Fingers last: world turns, so whatever moved the hands above they end up right.
        for (int i = 0; i < fingerTarget.Length; i++)
        {
            if (fingerSource[i] == null || fingerTarget[i] == null) continue;
            Quaternion turned = inverseRoot * fingerSource[i].rotation * Quaternion.Inverse(fingerSourceBind[i]);
            fingerTarget[i].rotation = visualRoot * turned * fingerTargetBind[i];
        }
    }

    // The arm reaches so that the phone in the hand lies against the ear, just
    // outside it (half the phone's thickness out from the side of the head).
    // Returns the weight used.
    private float PhoneToEar(int side)
    {
        float w = earWeight[side];
        if (w <= 0f) return 0f;
        Transform shoulder = target[side == 0 ? UpperArmL : UpperArmR], elbow = target[side == 0 ? LowerArmL : LowerArmR];
        Transform hand = target[side == 0 ? WristL : WristR], head = target[Head];
        if (shoulder == null || elbow == null || hand == null || head == null) return 0f;
        Vector3 ear = head.TransformPoint(earInHead[side]);
        // The head's own right, from its turn away from the T-pose.
        Vector3 right = head.rotation * Quaternion.Inverse(instance.transform.rotation * targetBind[Head]) * instance.transform.right;
        Vector3 outward = side == 1 ? right : -right;
        Vector3 phoneGoal = ear + outward * (phoneHalf[side] + .004f * transform.lossyScale.y);
        Vector3 goal = hand.position + (phoneGoal - hand.TransformPoint(phoneInHand[side]));
        Quaternion handTurn = hand.rotation;
        SolveTwoBone(shoulder, elbow, hand, Vector3.Lerp(hand.position, goal, w), -transform.forward);
        hand.rotation = handTurn;
        PhoneFromEar = Vector3.Distance(hand.TransformPoint(phoneInHand[side]), phoneGoal);
        return w;
    }

    // 0 while standing or walking, rising to 1 as the rig's hip joints come
    // down towards a seat (they end at about half their standing height).
    private float SeatedWeight()
    {
        if (!fitWhileSeated || !Seated) return 0f;
        if (source[UpperLegL] == null || source[UpperLegR] == null || target[UpperLegL] == null || target[UpperLegR] == null) return 0f;
        float standing = (sourceBindPosition[UpperLegL].y + sourceBindPosition[UpperLegR].y) * .5f;
        if (standing < 1e-3f) return 0f;
        float now = transform.InverseTransformPoint((source[UpperLegL].position + source[UpperLegR].position) * .5f).y;
        float t = Mathf.InverseLerp(standing * .9f, standing * .62f, now);
        return t * t * (3f - 2f * t);
    }

    private void FitToChair(float weight)
    {
        // Hip joints onto the rig's, which sit a thigh's thickness above the seat
        // (plus a little, for this body's thicker thighs).
        Vector3 rigHips = (source[UpperLegL].position + source[UpperLegR].position) * .5f
                        + transform.up * (seatedHipLift * transform.lossyScale.y);
        Vector3 bodyHips = (target[UpperLegL].position + target[UpperLegR].position) * .5f;
        Vector3 shift = (rigHips - bodyHips) * weight;
        target[Hips].position += shift;
        SeatedLift = Vector3.Dot(shift, transform.up);

        PlantFoot(UpperLegL, LowerLegL, FootL, weight);
        PlantFoot(UpperLegR, LowerLegR, FootR, weight);
        SettleShoulder(ClavicleL, UpperArmL, LowerArmL, WristL, weight);
        SettleShoulder(ClavicleR, UpperArmR, LowerArmR, WristR, weight);
        RestHand(UpperArmL, LowerArmL, WristL, UpperLegL, LowerLegL, weight);
        RestHand(UpperArmR, LowerArmR, WristR, UpperLegR, LowerLegR, weight);
    }

    // Turn the collarbone (swing only) so the shoulder joint lies in the direction
    // it has in this body's T-pose, measured from the chest as it is now. The arm
    // is the collarbone's child and would swing with it, so it is solved back to
    // reach the hand it had: gestures keep their place (and stay off the table),
    // and RestHand then moves a resting hand onto the lap from there.
    private void SettleShoulder(int clavicle, int upperArm, int lowerArm, int wrist, float weight)
    {
        float w = weight * seatedShoulderSettle;
        Transform collar = target[clavicle], shoulder = target[upperArm], chest = target[Chest];
        Transform elbow = target[lowerArm], hand = target[wrist];
        if (w <= 0f || collar == null || shoulder == null || chest == null || elbow == null || hand == null) return;
        Vector3 now = shoulder.position - collar.position;
        if (now.sqrMagnitude < 1e-10f) return;
        Quaternion bodyRoot = instance.transform.rotation;
        // How far the chest has turned from its own T-pose, in world space.
        Quaternion chestTurn = chest.rotation * Quaternion.Inverse(bodyRoot * targetBind[Chest]);
        Vector3 want = chestTurn * (bodyRoot * (targetBindPosition[upperArm] - targetBindPosition[clavicle]));
        if (want.sqrMagnitude < 1e-10f) return;
        Vector3 handBefore = hand.position;
        Quaternion handTurn = hand.rotation;
        Quaternion swing = Quaternion.FromToRotation(now, want);
        collar.rotation = Quaternion.Slerp(Quaternion.identity, swing, w) * collar.rotation;
        SolveTwoBone(shoulder, elbow, hand, handBefore, -transform.forward);
        hand.rotation = handTurn;
    }

    // The body's ankle goes over the rig's foot (which stands on the floor):
    // the rig's foot bone plus the T-pose offset from it to this body's ankle,
    // turned with the foot. The foot keeps the turn it copied.
    private void PlantFoot(int upperLeg, int lowerLeg, int foot, float weight)
    {
        Transform hip = target[upperLeg], knee = target[lowerLeg], ankle = target[foot];
        if (hip == null || knee == null || ankle == null || source[foot] == null) return;
        Quaternion turned = Quaternion.Inverse(transform.rotation) * source[foot].rotation * Quaternion.Inverse(sourceBind[foot]);
        Vector3 offset = turned * (targetBindPosition[foot] * bodyScale - sourceBindPosition[foot]);
        Vector3 goal = transform.TransformPoint(transform.InverseTransformPoint(source[foot].position) + offset);
        Quaternion footTurn = ankle.rotation;
        SolveTwoBone(hip, knee, ankle, Vector3.Lerp(ankle.position, goal, weight), transform.forward);
        ankle.rotation = footTurn;
    }

    // When the rig's wrist lies on its thigh (a hand resting on the lap), put
    // this body's wrist on the same spot of its own thigh, lifted by the thigh's
    // thickness. Gestures (wrist well away from the thigh) are left as copied.
    private void RestHand(int upperArm, int lowerArm, int wrist, int upperLeg, int lowerLeg, float weight)
    {
        Transform shoulder = target[upperArm], elbow = target[lowerArm], hand = target[wrist];
        Transform bodyHip = target[upperLeg], bodyKnee = target[lowerLeg];
        if (shoulder == null || elbow == null || hand == null || bodyHip == null || bodyKnee == null) return;
        if (source[wrist] == null || source[upperLeg] == null || source[lowerLeg] == null) return;
        float unit = Mathf.Max(1e-4f, transform.lossyScale.y);
        Vector3 up = transform.up;

        Vector3 rigHip = source[upperLeg].position, rigThigh = source[lowerLeg].position - rigHip, rigWrist = source[wrist].position;
        if (rigThigh.sqrMagnitude < 1e-8f) return;
        float along = Mathf.Clamp01(Vector3.Dot(rigWrist - rigHip, rigThigh) / rigThigh.sqrMagnitude);
        Vector3 rigOnThigh = rigHip + rigThigh * along;
        float resting = Mathf.InverseLerp(.24f, .16f, Vector3.Distance(rigWrist, rigOnThigh) / unit);
        float w = weight * resting * resting * (3f - 2f * resting);
        if (w <= 0f) return;
        ThighFrame(rigThigh, up, out _, out Vector3 rigSide);
        float sideways = Vector3.Dot(rigWrist - rigOnThigh, rigSide);

        Vector3 thigh = bodyKnee.position - bodyHip.position;
        if (thigh.sqrMagnitude < 1e-8f) return;
        ThighFrame(thigh, up, out Vector3 lift, out Vector3 side);
        Vector3 goal = bodyHip.position + thigh * Mathf.Clamp(along, .2f, .85f)
                     + lift * (restingWristAboveThigh * unit) + side * sideways;
        Quaternion handTurn = hand.rotation;
        SolveTwoBone(shoulder, elbow, hand, Vector3.Lerp(hand.position, goal, w), -transform.forward);
        hand.rotation = handTurn;
    }

    // "Up" square to the thigh (towards the sky) and "sideways" square to both.
    private static void ThighFrame(Vector3 thigh, Vector3 up, out Vector3 lift, out Vector3 side)
    {
        Vector3 axis = thigh.normalized;
        lift = up - Vector3.Dot(up, axis) * axis;
        lift = lift.sqrMagnitude > 1e-8f ? lift.normalized : up;
        side = Vector3.Cross(lift, axis);
    }

    // Two-bone IK: bend at the middle joint so the end reaches the goal, keeping
    // the middle joint on the side it already bends towards.
    internal static void SolveTwoBone(Transform upper, Transform middle, Transform end, Vector3 goal, Vector3 fallbackBend)
    {
        Vector3 a = upper.position, b = middle.position, c = end.position;
        float l1 = Vector3.Distance(a, b), l2 = Vector3.Distance(b, c);
        if (l1 < 1e-5f || l2 < 1e-5f) return;
        Vector3 toGoal = goal - a;
        float d = Mathf.Clamp(toGoal.magnitude, Mathf.Abs(l1 - l2) + 1e-4f, l1 + l2 - 1e-4f);
        Vector3 n = toGoal.sqrMagnitude > 1e-10f ? toGoal.normalized : (c - a).normalized;
        Vector3 bend = (b - a) - Vector3.Dot(b - a, n) * n;
        if (bend.sqrMagnitude < 1e-8f) bend = fallbackBend - Vector3.Dot(fallbackBend, n) * n;
        if (bend.sqrMagnitude < 1e-8f) return;
        bend.Normalize();
        float x = (l1 * l1 - l2 * l2 + d * d) / (2f * d);
        float h = Mathf.Sqrt(Mathf.Max(0f, l1 * l1 - x * x));
        Vector3 joint = a + n * x + bend * h;
        upper.rotation = Quaternion.FromToRotation(b - a, joint - a) * upper.rotation;
        Vector3 reached = end.position;
        middle.rotation = Quaternion.FromToRotation(reached - middle.position, a + n * d - middle.position) * middle.rotation;
    }

    // The fingers: each rig finger bone and the body's, looked up under their own hand
    // (the body's finger names are the same on both hands), with their T-poses.
    private void BindFingers(Skin[] sourceSkins, Skin[] targetSkins)
    {
        var from = new List<Transform>();
        var to = new List<Transform>();
        var fromBind = new List<Quaternion>();
        var toBind = new List<Quaternion>();
        if (copyFingers)
            for (int side = 0; side < 2; side++)
            {
                Transform rigHand = source[side == 0 ? WristL : WristR], bodyHand = target[side == 0 ? WristL : WristR];
                if (rigHand == null || bodyHand == null) continue;
                // Each hand's bones by name, read once (a Transform's name is a fresh string each time it's read).
                Dictionary<string, Transform> rigFingers = Under(rigHand), bodyFingers = Under(bodyHand);
                string suffix = side == 0 ? ".L" : ".R";
                foreach (var (rig, body) in FingerBones)
                {
                    rigFingers.TryGetValue(rig + suffix, out Transform a);
                    Transform b = FindFinger(bodyFingers, body, side == 0 ? "L" : "R");
                    if (a == null || b == null) continue;
                    if (!BindOne(transform, sourceSkins, a, out Quaternion aBind) || !BindOne(instance.transform, targetSkins, b, out Quaternion bBind)) continue;
                    from.Add(a); to.Add(b); fromBind.Add(aBind); toBind.Add(bBind);
                }
            }
        fingerSource = from.ToArray();
        fingerTarget = to.ToArray();
        fingerSourceBind = fromBind.ToArray();
        fingerTargetBind = toBind.ToArray();
    }

    // A body's finger bone under its hand: "Thumb_01", "Thumb_01 1" (Unity's name for a
    // repeated name) or "Thumb_01_L" / "Thumb_01_R".
    private static Transform FindFinger(Dictionary<string, Transform> hand, string boneName, string side)
    {
        if (hand.TryGetValue(boneName, out Transform exact)) return exact;
        if (hand.TryGetValue(boneName + "_" + side, out Transform sided)) return sided;
        return hand.TryGetValue(boneName + " 1", out Transform repeated) ? repeated : null;
    }

    // Every bone under <node> by name; where a name repeats, the first met depth-first (children in order, each
    // with its own children before the next), as a search from the top would find it.
    private static Dictionary<string, Transform> Under(Transform node)
    {
        var map = new Dictionary<string, Transform>();
        AddUnder(node, map);
        return map;
    }

    private static void AddUnder(Transform node, Dictionary<string, Transform> map)
    {
        for (int i = 0; i < node.childCount; i++)
        {
            Transform child = node.GetChild(i);
            string childName = child.name;
            if (!map.ContainsKey(childName)) map.Add(childName, child);
            AddUnder(child, map);
        }
    }

    // One bone's T-pose turn in <root>'s space, from the first skinned mesh that uses it.
    private static bool BindOne(Transform root, Skin[] skins, Transform bone, out Quaternion bind)
    {
        foreach (Skin skin in skins)
        {
            int b = Array.IndexOf(skin.bones, bone);
            if (b < 0 || b >= skin.poses.Length) continue;
            bind = (root.worldToLocalMatrix * skin.renderer.transform.localToWorldMatrix * skin.poses[b].inverse).rotation;
            return true;
        }
        bind = Quaternion.identity;
        return false;
    }

    // WHAT A SKINNED MESH KNOWS ABOUT ITS SKELETON, READ ONCE (30 Sept 2026, the performance pass)
    // Unity's renderer.bones, mesh.bindposes and every Transform's name each hand back a fresh copy. Binding a
    // body used to read them per bone looked up (and names inside a lambda), about 0.4 MB of garbage every
    // time someone walked in. Now each renderer's bones and their names are read once per body, and each mesh's
    // bind poses once per Play session (they're part of the asset).
    private readonly struct Skin
    {
        public readonly SkinnedMeshRenderer renderer;
        public readonly Transform[] bones;
        public readonly string[] names;
        public readonly Matrix4x4[] poses;

        public Skin(SkinnedMeshRenderer renderer, Transform[] bones, string[] names, Matrix4x4[] poses)
        {
            this.renderer = renderer;
            this.bones = bones;
            this.names = names;
            this.poses = poses;
        }
    }

    private static readonly Dictionary<Mesh, Matrix4x4[]> BindPoseCache = new Dictionary<Mesh, Matrix4x4[]>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetBindPoseCache() => BindPoseCache.Clear();

    private static Skin[] ReadSkins(List<SkinnedMeshRenderer> renderers)
    {
        var skins = new List<Skin>(renderers.Count);
        foreach (SkinnedMeshRenderer renderer in renderers)
        {
            if (renderer == null || renderer.sharedMesh == null) continue;
            Transform[] bones = renderer.bones;
            var names = new string[bones.Length];
            for (int i = 0; i < bones.Length; i++) names[i] = bones[i] != null ? bones[i].name : null;
            skins.Add(new Skin(renderer, bones, names, BindPoses(renderer.sharedMesh)));
        }
        return skins.ToArray();
    }

    // In Play Mode a mesh's bind poses are read once and kept (the asset doesn't change while playing); in the
    // editor's line-ups they're read fresh, since a model can be re-imported between two of them.
    private static Matrix4x4[] BindPoses(Mesh mesh)
    {
        if (!Application.isPlaying) return mesh.bindposes;
        if (!BindPoseCache.TryGetValue(mesh, out Matrix4x4[] poses)) BindPoseCache[mesh] = poses = mesh.bindposes;
        return poses;
    }

    public void RemoveAppearance()
    {
        if (hiddenRenderers != null)
            for (int i = 0; i < hiddenRenderers.Length; i++)
                if (hiddenRenderers[i] != null) hiddenRenderers[i].enabled = hiddenWasEnabled[i];
        hiddenRenderers = null;
        if (sourceAnimator != null) sourceAnimator.cullingMode = sourceCulling;
        sourceAnimator = null;
        DestroyInstance();
        source = target = null;
        fingerSource = fingerTarget = Array.Empty<Transform>();
        fingerSourceBind = fingerTargetBind = Array.Empty<Quaternion>();
        ActiveAppearance = -1;
        activeLookName = "";
        activePalette = -1;
    }

    private void OnDestroy() => RemoveAppearance();

    private void DestroyInstance()
    {
        if (instance == null) return;
        instance.SetActive(false);
        if (Application.isPlaying) Destroy(instance); else DestroyImmediate(instance);
        instance = null;
    }

    // T-pose of each named bone, in <root>'s space, taken from the skinned
    // meshes' bind poses - exact regardless of what pose the rig is in now.
    private static bool BindSkeleton(Transform root, Skin[] skins, string[] names,
        out Transform[] bones, out Quaternion[] bind, out Vector3[] bindPosition)
    {
        bones = new Transform[names.Length];
        bind = new Quaternion[names.Length];
        bindPosition = new Vector3[names.Length];
        int found = 0;
        for (int n = 0; n < names.Length; n++)
        {
            foreach (Skin skin in skins)
            {
                int b = Array.IndexOf(skin.names, names[n]);
                if (b < 0 || b >= skin.poses.Length || skin.bones[b] == null) continue;
                Matrix4x4 model = root.worldToLocalMatrix * skin.renderer.transform.localToWorldMatrix * skin.poses[b].inverse;
                bones[n] = skin.bones[b];
                bind[n] = model.rotation;
                bindPosition[n] = model.GetColumn(3);
                found++;
                break;
            }
        }
        // Hips, spine, arms and legs must all be present for a faithful copy.
        return found == names.Length;
    }
}
