using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Body language from the Mixamo clips (batch 1, wired 27 Sept 2026): the idles,
/// frustration, happy reactions, greetings and seated chat gestures the café's
/// people play on top of the café's own animation.
///
/// HOW IT PLAYS
///  * The customer animator has a second layer, "Beats" (Fixit Fidget > NPC >
///    Mixamo 3), with one state per clip. Its weight is 0 unless a beat is showing;
///    this component fades it in, holds it, and fades it out. The base layer keeps
///    running underneath, so whatever the café was doing (idling, sitting) is
///    exactly what the body returns to.
///  * A beat only shows while the body holds still: standing (Idle, Standing Talk)
///    for a standing clip, settled in a chair (Sitting, Sitting Talk) for a seated
///    one. The moment the base layer starts anything else - a walk, a step round,
///    the hand-over gesture, standing up - the beat fades out in 0.15 s. So no
///    brain has to remember to stop one: walking, sitting and being served always
///    win.
///  * The Mixamo clips never enter the public repository. The animator only holds
///    empty placeholders; the baked clips come from <see cref="NpcBeatLibrary"/>
///    in the git-ignored Mixamo folder, swapped in by a shared override controller
///    when a person is created. Without that asset this component does nothing and
///    everyone uses the café's own clips, exactly as before.
///
/// WHEN (the brains decide, this component picks the clip)
///  * Idle variety: <see cref="NpcSocial"/> asks for one now and then among its
///    other idle beats (<see cref="TryIdle"/>). Which clip depends on standing or
///    seated, the person's movement profile (Distracted people reach for their
///    phone) and, for customers, how much patience they have left - the same
///    number the patience bar shows: calm, restless, frustrated, furious.
///  * Patience: crossing into frustrated, and again into furious, plays one
///    frustration beat straight away (a head shake or a pout; tapping fingers or
///    an impatient shuffle in a chair; at the very end, the angry gesture).
///  * Reactions (<see cref="React"/>): CustomerBrain calls these where it used to
///    play the one "Interact" gesture for everything - a greeting when Ace comes
///    to serve them, a nod for a drink order, thanks when served, excitement for a
///    perfect repair, a shrug for a passable one, disappointment when turned away,
///    relief when reassured, anger when they storm out. The body follows the face
///    the portrait shows. When a reaction can't play (no library, or the body is
///    busy) the brain falls back to Interact as before.
///  * Seated chats: the attention director's speaker gestures with the seated
///    talking clips (<see cref="PlayTalk"/>); on a sofa the listener sometimes
///    laughs.
///
/// SEATS WITHOUT A TABLE. Mansoor's rule (27 Sept): "Sitting Laughing" and
/// "Sitting Thumbs Up" play only where there is no table in front to hit (the
/// sofas and the tub chair); "Sitting - Tapping Fingers" only where there is one
/// (the hand rests on it). "Seated Idle" is not used at all. The two leaning
/// clips wait for lean spots (Step C) and are never picked yet.
///
/// THE UPPER BODY WHILE WALKING (the NPC life pass, 12 Oct 2026). His diagnosis:
/// "beats only play when a body stands still". The animator now has a second
/// beats layer, "UpperBeats" (Fixit Fidget > NPC > Life 1): the same standing
/// clips behind an avatar mask from the spine up, so the legs stay the base
/// layer's walk (feet planted, NpcLocomotion) while the torso, arms and head
/// text, take a call, carry something or gesture. The brains ask for one as a
/// walk begins (<see cref="TryWalkingBeat"/>, <see cref="TryHoldingWalk"/>), and
/// a standing phone beat that would have been cut short when the person set off
/// moves to the upper layer instead and goes on (<see cref="Carried"/>). Only
/// standing clips that read on a moving body are allowed there (texting, the
/// call, holding, a nod, a head shake, the angry and dismissing gestures, a
/// friendly wave); seated clips and whole-body idles never. Without the layer
/// (Life 1 not run) everything is as before.
///
/// Presentation only: nothing here changes queue order, patience, orders, money
/// or the day.
/// </summary>
[DisallowMultipleComponent]
[DefaultExecutionOrder(-40)] // Awake before the other NPC components touch the animator
public sealed class NpcBeats : MonoBehaviour
{
    /// <summary>The clips by name (the library entry and animator state names).</summary>
    public static class Clip
    {
        public const string BreathingIdle = "Breathing Idle", WeightShift = "Weight Shift", LookingAround = "Looking Around",
            Bored = "Bored", Thinking = "Thinking", HoldingIdle = "Holding Idle", Texting = "Texting",
            PhoneCall = "Talking On A Cell Phone", Leaning = "Leaning", ShoulderLean = "One Shoulder Lean",
            HeadShake = "Annoyed Head Shake", Pouting = "Pouting", AngryGesture = "Angry Gesture", Dismissing = "Dismissing Gesture",
            Disappointed = "Disappointed", Shrugging = "Shrugging", Thankful = "Thankful", RelievedSigh = "Relieved Sigh",
            HappyIdle = "Happy Idle", HappyHand = "Happy Hand Gesture", Excited = "Excited", Laughing = "Laughing",
            Greeting = "Standing Greeting", NodYes = "Head Nod Yes";
        public const string SitBreathing = "Sitting Idle - Breathing", SitHandsOnThighs = "Sitting Idle - Hands On Thighs",
            SitLookAround = "Sitting - Looking Side To Side", SitTalking = "Sitting Talking", SitTalkShort = "Talking",
            SitLaughing = "Sitting Laughing", SitImpatient = "Sitting - Impatiently Waiting", SitTapping = "Sitting - Tapping Fingers",
            SitAngry = "Sitting Angry", SitThumbsUp = "Sitting Thumbs Up", Beckoning = "Beckoning";
        // Baked by Mixamo 1 from the sofa-only two with the back held upright, so the arms and head do the gesture without
        // leaning into a table (6 Oct 2026, Mansoor's playtest: everyone at a table reacted the same way). Wired by Mixamo 3.
        public const string SitThumbsUpUpright = "Sitting Thumbs Up (upright)", SitLaughingUpright = "Sitting Laughing (upright)";
    }

    /// <summary>What just happened, for <see cref="React"/>.</summary>
    public enum Moment
    {
        Greet,          // at the counter, next to be heard, Ace comes over to serve them (once a visit)
        Intake,         // the conversation opens and they say what they want
        AcceptedDrink,  // a drink order taken at the counter
        CallForDrink,   // someone waiting on a repair asks for a coffee across the room
        Served,         // a drink handed to them
        Returned,       // their repair handed back (by grade)
        Reassured,      // Ace reassured them
        LetDown,        // turned away at the counter, or the drink they wanted ran out
        StormOut,       // patience gone: they walk out
        LookAround,     // just come in: the pause to take the room in
    }

    public enum Kind { None, Idle, Reaction, Talk }
    public enum Mood { Calm, Restless, Frustrated, Furious }
    private enum Place { Any, Table, NoTable }

    [Tooltip("Play the Mixamo beats when the clip library is present. Off: the café's own clips only.")]
    [SerializeField] private bool beats = true;
    [Tooltip("How long an idle beat takes to blend in and out, seconds.")]
    [SerializeField, Range(.1f, .8f)] private float idleFade = .45f;
    [Tooltip("How long a reaction takes to blend in and out, seconds (a reaction starts sooner).")]
    [SerializeField, Range(.1f, .6f)] private float reactionFade = .25f;
    [Tooltip("How fast a beat gets out of the way when the body has something else to do (a walk, a step round, " +
             "standing up), seconds.")]
    [SerializeField, Range(.05f, .4f)] private float interruptFade = .15f;
    [Tooltip("Beats on a walking body through the UpperBeats layer (Fixit Fidget > NPC > Life 1), 12 Oct 2026. Off, or " +
             "without the layer: a beat stops when the body walks, as before.")]
    [SerializeField] private bool upperBody = true;
    [Tooltip("A phone-repair customer walking in with Holding Idle carries the city smartphone as their phone (the only " +
             "device prop there is; a watch or a camera in the hand waits for its own shell).")]
    [SerializeField] private bool holdingShowsPhone = true;

    // Standing clips that read on a walking body (the upper layer): a phone, a hold, a nod or a shake of the head, the
    // storm-out's gestures and a wave. Whole-body idles (a weight shift, bored) and anything seated never go there.
    private static readonly HashSet<string> Carryable = new(System.StringComparer.Ordinal)
    {
        Clip.Texting, Clip.PhoneCall, Clip.HoldingIdle, Clip.NodYes, Clip.HeadShake, Clip.AngryGesture, Clip.Dismissing, Clip.HappyHand,
    };

    // How long each clip plays (seconds; 0 = its own length) and where. Loops play
    // a stretch of themselves from a random point; reactions play from the start.
    private readonly struct Use
    {
        public readonly float min, max;
        public readonly bool loop;
        public readonly Place place;
        public Use(float min, float max, bool loop, Place place = Place.Any) { this.min = min; this.max = max; this.loop = loop; this.place = place; }
    }

    private static readonly Dictionary<string, Use> Uses = new()
    {
        // standing idles
        [Clip.BreathingIdle] = new Use(6f, 9.9f, true),
        [Clip.WeightShift] = new Use(5.5f, 9.4f, true),
        [Clip.LookingAround] = new Use(0f, 0f, false),
        [Clip.Bored] = new Use(6f, 10.7f, true),
        [Clip.Thinking] = new Use(0f, 0f, false),
        [Clip.HoldingIdle] = new Use(4f, 6f, true),
        [Clip.Texting] = new Use(7f, 14f, true),
        [Clip.PhoneCall] = new Use(8f, 16f, true),
        [Clip.HappyIdle] = new Use(2.9f, 5.8f, true),
        // standing one-offs
        [Clip.HeadShake] = new Use(0f, 0f, false),
        [Clip.Pouting] = new Use(0f, 0f, false),
        [Clip.AngryGesture] = new Use(0f, 0f, false),
        [Clip.Dismissing] = new Use(0f, 0f, false),
        [Clip.Disappointed] = new Use(0f, 0f, false),
        [Clip.Shrugging] = new Use(0f, 0f, false),
        [Clip.Thankful] = new Use(0f, 0f, false),
        [Clip.RelievedSigh] = new Use(0f, 0f, false),
        [Clip.HappyHand] = new Use(0f, 0f, false),
        [Clip.Excited] = new Use(4f, 4f, false),
        [Clip.Laughing] = new Use(3.5f, 4.5f, false),
        [Clip.Greeting] = new Use(0f, 0f, false),
        [Clip.NodYes] = new Use(0f, 0f, false),
        // seated
        [Clip.SitBreathing] = new Use(4.3f, 8.6f, true),
        [Clip.SitHandsOnThighs] = new Use(5f, 9f, true),
        [Clip.SitLookAround] = new Use(4f, 8f, true),
        [Clip.SitTalking] = new Use(0f, 0f, true),
        [Clip.SitTalkShort] = new Use(0f, 0f, true),
        [Clip.SitLaughing] = new Use(3.5f, 4.5f, false, Place.NoTable),
        [Clip.SitImpatient] = new Use(5f, 7f, true),
        [Clip.SitTapping] = new Use(4.8f, 9.6f, true, Place.Table),
        [Clip.SitAngry] = new Use(0f, 0f, false),
        [Clip.SitThumbsUp] = new Use(0f, 0f, false, Place.NoTable),
        [Clip.Beckoning] = new Use(0f, 0f, false),
        [Clip.SitThumbsUpUpright] = new Use(0f, 0f, false),
        [Clip.SitLaughingUpright] = new Use(3.5f, 4.5f, false),
    };

    // Base-layer states in which a beat may show.
    private static readonly int IdleState = Animator.StringToHash("CharacterArmature|Idle");
    private static readonly int WalkState = Animator.StringToHash("CharacterArmature|Walk");
    private static readonly int StandingTalkState = Animator.StringToHash("Standing Talk");
    private static readonly int SittingState = Animator.StringToHash("Sitting");
    private static readonly int SittingTalkState = Animator.StringToHash("Sitting Talk");
    private static readonly int RestHash = Animator.StringToHash(NpcBeatLibrary.RestState);

    // ---------- shared: the library and one override controller per base controller

    private static NpcBeatLibrary library;
    private static bool libraryLoaded;
    private static readonly Dictionary<RuntimeAnimatorController, AnimatorOverrideController> overrides = new();
    private static readonly Dictionary<RuntimeAnimatorController, HashSet<string>> slotted = new();
    private static readonly Dictionary<TableSeat, bool> tableInFront = new();
    private static readonly Dictionary<string, int> started = new();
    private static int interruptions, reactions, carried, upperStarts;
    // The last two reactions anyone in the café played: less likely again straight away, so two tables served one after
    // the other don't do the same thing.
    private static readonly string[] roomRecent = new string[2];
    private static int roomNext;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        library = null;
        libraryLoaded = false;
        overrides.Clear();
        slotted.Clear();
        tableInFront.Clear();
        started.Clear();
        interruptions = reactions = carried = upperStarts = 0;
        roomRecent[0] = roomRecent[1] = null;
        roomNext = 0;
    }

    /// <summary>The clip library, or null on a copy of the project without the Mixamo folder.</summary>
    public static NpcBeatLibrary Library
    {
        get
        {
            if (!libraryLoaded)
            {
                libraryLoaded = true;
                library = Resources.Load<NpcBeatLibrary>(NpcBeatLibrary.ResourceName);
            }
            return library;
        }
    }

    /// <summary>For the checks and recordings: how often each clip has started this session.</summary>
    public static IReadOnlyDictionary<string, int> Started => started;
    /// <summary>For the checks: beats cut short because the body had something else to do.</summary>
    public static int Interruptions => interruptions;
    /// <summary>For the checks: reactions played in place of the old Interact gesture.</summary>
    public static int Reactions => reactions;
    /// <summary>For the checks: standing beats that moved to the upper layer as the body set off, instead of stopping.</summary>
    public static int Carried => carried;
    /// <summary>For the checks: beats started on the upper layer (on a walking body).</summary>
    public static int UpperStarts => upperStarts;

    // ---------- this person

    private Animator animator;
    private NpcSocial social;
    private NpcSeating seating;
    private NpcLocomotion locomotion;
    private NpcPosture posture;
    private PolygonNpcVisual visual;
    private CustomerBrain customer;
    private HashSet<string> available;
    private int layer = -1;
    private bool ready;
    // The upper-body layer (Life 1), -1 without it; whether the beat showing plays there; and the layer a beat moved
    // off (a carry-over from the whole-body layer), fading out while the new one fades in.
    private int upperLayer = -1;
    private bool onUpper;
    private int leavingLayer = -1;
    private float leavingWeight, leavingFade = .25f;
    // Holding Idle with the phone: placed in the hand nearer the chest once the pose has blended in.
    private bool pendingHoldPhone;
    private NpcBeatLibrary.Hand holdPhoneHand = NpcBeatLibrary.Hand.None;

    private NpcBeatLibrary.Entry current;
    private Kind kind;
    private bool stopping;
    private float weight, fadeFor, stopFade, endsAt, startedAt;
    private readonly string[] recent = new string[3];
    private int recentNext;
    private GameObject phone;
    private Transform rigRoot;
    // The phone as held: its speaker (near its top end) in the hand bone's space and half its
    // thickness (for the ear).
    private Vector3 phoneSpeakerInHand;
    private float phoneHalfThickness;
    private Transform phoneHand;

    private bool greeted, frustratedShown, furiousShown;
    private Mood pendingMood = Mood.Calm;
    private float pendingUntil, pleasedUntil;
    // A reaction asked for while the body was still finishing a small move (a turn
    // on the spot, the last step of a stop): played as soon as it holds still.
    private string queuedClip;
    private Kind queuedKind;
    private float queuedSeconds, queuedUntil;
    private readonly List<(string name, float weight)> candidates = new(16);

    /// <summary>The library and the animator's Beats layer are both here: beats can play.</summary>
    public bool Ready => ready && layer >= 0 && animator != null && animator.isActiveAndEnabled;
    /// <summary>A beat is showing (or fading out).</summary>
    public bool Playing => current != null;
    /// <summary>A reaction is showing and has not started to fade: the brain should not walk off yet.</summary>
    public bool Reacting => current != null && kind == Kind.Reaction && !stopping;
    public Kind CurrentKind => current != null ? kind : Kind.None;
    public string CurrentName => current != null ? current.name : "";
    /// <summary>How much of the beat is showing, 0-1 (the layer weight).</summary>
    public float Shown => weight * weight * (3f - 2f * weight);
    /// <summary>Seconds until the beat has faded out.</summary>
    public float Remaining => current == null ? 0f : Mathf.Max(0f, (stopping ? 0f : endsAt - Time.time)) + (stopping ? weight * stopFade : 0f);
    /// <summary>The phone in their hand right now, if any (for checks and photos).</summary>
    public GameObject Phone => phone != null && phone.activeSelf ? phone : null;
    public NpcBeatLibrary.Hand PhoneHand => current == null ? NpcBeatLibrary.Hand.None
        : current.phoneHand != NpcBeatLibrary.Hand.None ? current.phoneHand : holdPhoneHand;
    /// <summary>The animator has the upper-body layer (Fixit Fidget > NPC > Life 1) and it is in use here.</summary>
    public bool HasUpperLayer => Ready && upperBody && upperLayer >= 0;
    /// <summary>The beat showing plays on the upper-body layer (the legs are the walk's).</summary>
    public bool OnUpperLayer => current != null && onUpper;
    /// <summary>The beat showing can go on while the body walks (it is on the upper layer, or will move there as they set off).</summary>
    public bool CanCarry => current != null && !stopping && HasUpperLayer && !current.seated && Carryable.Contains(current.name);
    public int UpperLayer => upperLayer;

    private void Awake()
    {
        animator = GetComponentInChildren<Animator>();
        social = GetComponent<NpcSocial>();
        seating = GetComponent<NpcSeating>();
        locomotion = GetComponent<NpcLocomotion>();
        posture = GetComponent<NpcPosture>();
        visual = GetComponent<PolygonNpcVisual>();
        customer = GetComponent<CustomerBrain>();
        if (!beats || animator == null) return;
        NpcBeatLibrary lib = Library;
        if (lib == null || lib.entries == null || lib.entries.Length == 0) return;

        RuntimeAnimatorController own = animator.runtimeAnimatorController;
        if (own == null) return;
        AnimatorOverrideController shared = SharedOverride(own, lib, out available);
        if (shared == null) return;
        if (own != shared)
        {
            // Swapping controllers resets the parameters: carry them over.
            var saved = SaveParameters(animator);
            animator.runtimeAnimatorController = shared;
            RestoreParameters(animator, saved);
        }
        ready = true;
        rigRoot = animator.transform;
        // Known now if the animator is already running; otherwise on the first Update.
        if (animator.isInitialized) FindLayers();
    }

    // The two beats layers: the whole-body one (Mixamo 3) and, when Life 1 has run, the upper-body one.
    private void FindLayers()
    {
        layer = animator.GetLayerIndex(NpcBeatLibrary.LayerName);
        if (layer >= 0) animator.SetLayerWeight(layer, 0f);
        upperLayer = animator.GetLayerIndex(NpcBeatLibrary.UpperLayerName);
        if (upperLayer >= 0) animator.SetLayerWeight(upperLayer, 0f);
    }

    private void OnDisable()
    {
        if (current != null) Finish();
    }

    private void OnDestroy()
    {
        if (phone != null) Destroy(phone);
    }

    // ------------------------------------------------------------ the shared override

    // One override controller per base controller, shared by everyone: the
    // placeholder clips ("Beat slot - Thankful") are swapped for the baked clips.
    private static AnimatorOverrideController SharedOverride(RuntimeAnimatorController own, NpcBeatLibrary lib, out HashSet<string> names)
    {
        names = null;
        if (overrides.TryGetValue(own, out AnimatorOverrideController cached))
        {
            if (cached != null) names = slotted[own];
            return cached;
        }
        // Already one of ours (a person copied from another at run time).
        foreach (var pair in overrides)
            if (pair.Value != null && pair.Value == own) { names = slotted[pair.Key]; return pair.Value; }

        var aoc = new AnimatorOverrideController(own) { name = own.name + " (beats)" };
        var pairs = new List<KeyValuePair<AnimationClip, AnimationClip>>(aoc.overridesCount);
        aoc.GetOverrides(pairs);
        var filled = new HashSet<string>(System.StringComparer.Ordinal);
        for (int i = 0; i < pairs.Count; i++)
        {
            AnimationClip slot = pairs[i].Key;
            if (slot == null || !slot.name.StartsWith(NpcBeatLibrary.SlotPrefix, System.StringComparison.Ordinal)) continue;
            NpcBeatLibrary.Entry entry = lib.Find(slot.name.Substring(NpcBeatLibrary.SlotPrefix.Length));
            if (entry == null || entry.clip == null) continue;
            pairs[i] = new KeyValuePair<AnimationClip, AnimationClip>(slot, entry.clip);
            filled.Add(entry.name);
        }
        if (filled.Count == 0)
        {
            // The animator has no Beats layer yet (Mixamo 3 not run): nothing to do.
            Destroy(aoc);
            overrides[own] = null;
            return null;
        }
        aoc.ApplyOverrides(pairs);
        overrides[own] = aoc;
        slotted[own] = filled;
        names = filled;
        return aoc;
    }

    private static List<(AnimatorControllerParameter p, float f, int i, bool b)> SaveParameters(Animator a)
    {
        var list = new List<(AnimatorControllerParameter, float, int, bool)>();
        if (!a.isActiveAndEnabled || !a.isInitialized || a.runtimeAnimatorController == null) return list;
        foreach (AnimatorControllerParameter p in a.parameters)
        {
            switch (p.type)
            {
                case AnimatorControllerParameterType.Float: list.Add((p, a.GetFloat(p.nameHash), 0, false)); break;
                case AnimatorControllerParameterType.Int: list.Add((p, 0f, a.GetInteger(p.nameHash), false)); break;
                case AnimatorControllerParameterType.Bool: list.Add((p, 0f, 0, a.GetBool(p.nameHash))); break;
            }
        }
        return list;
    }

    private static void RestoreParameters(Animator a, List<(AnimatorControllerParameter p, float f, int i, bool b)> saved)
    {
        if (saved.Count == 0 || !a.isActiveAndEnabled) return;
        foreach (var s in saved)
        {
            switch (s.p.type)
            {
                case AnimatorControllerParameterType.Float: a.SetFloat(s.p.nameHash, s.f); break;
                case AnimatorControllerParameterType.Int: a.SetInteger(s.p.nameHash, s.i); break;
                case AnimatorControllerParameterType.Bool: a.SetBool(s.p.nameHash, s.b); break;
            }
        }
    }

    // ------------------------------------------------------------ asking for beats

    /// <summary>
    /// An idle beat for someone standing about or sitting (NpcSocial asks). Picks
    /// from what suits the situation, their profile and their patience; false when
    /// nothing fits or the body is busy.
    /// </summary>
    public bool TryIdle(NpcSocial.Situation situation)
    {
        if (!Ready || current != null || queuedClip != null) return false;
        bool seated = situation == NpcSocial.Situation.Seated;
        if (seated != SettledInChair) return false;
        if (!seated && situation != NpcSocial.Situation.Queue && situation != NpcSocial.Situation.StandingWait) return false;
        Mood mood = CurrentMood();
        candidates.Clear();
        if (seated) SeatedPool(mood);
        else StandingPool(mood, situation == NpcSocial.Situation.Queue);
        string pick = Pick();
        return pick != null && PlayUse(pick, Kind.Idle);
    }

    /// <summary>At the menu board: a hand to the chin while reading it.</summary>
    public bool TryThinking()
    {
        if (!Ready || current != null || queuedClip != null || SettledInChair) return false;
        return PlayUse(Clip.Thinking, Kind.Idle);
    }

    /// <summary>
    /// A walk is beginning (the brains): now and then the person walks it texting, or on a call (a Distracted person
    /// far more often than others), on the upper-body layer while the legs walk. <paramref name="legSeconds"/> is
    /// about how long the walk lasts; the beat is cut to fit. False when nothing plays (no layer, no clips, dice).
    /// </summary>
    public bool TryWalkingBeat(float legSeconds, float chanceScale = 1f)
    {
        if (!HasUpperLayer || current != null || queuedClip != null || SettledInChair) return false;
        if (legSeconds < 3f) return false;
        bool distracted = Is("Distracted");
        float chance = (distracted ? .45f : .09f) * chanceScale;
        if (Random.value > chance) return false;
        bool call = CanCall && Random.value < (distracted ? .3f : .2f);
        string clip = call ? Clip.PhoneCall : Clip.Texting;
        float seconds = Mathf.Min(legSeconds - .8f, Random.Range(6f, 12f));
        return PlayUse(clip, Kind.Idle, seconds, 0f, true);
    }

    /// <summary>
    /// A repair customer walking in with their device (the brains, at the door): Holding Idle on the upper-body layer
    /// for the walk, with the city smartphone in the hand when the device is a phone (the one device prop there is;
    /// nothing in the hand otherwise, so it is only asked for phone customers). False when it can't play.
    /// </summary>
    public bool TryHoldingWalk(float legSeconds)
    {
        if (!HasUpperLayer || current != null || queuedClip != null || SettledInChair || legSeconds < 2.5f) return false;
        if (!HoldsPhone()) return false;
        return PlayUse(Clip.HoldingIdle, Kind.Idle, Mathf.Max(2f, legSeconds + 1.5f), 0f, true);
    }

    /// <summary>
    /// One clip by name on the upper-body layer, now (checks and tools): it plays on a walking or a standing body, the
    /// legs the base layer's. False without the layer or for a clip that may not play there.
    /// </summary>
    public bool PlayUpper(string clip, float seconds = 0f) => HasUpperLayer && Carryable.Contains(clip) && PlayUse(clip, Kind.Reaction, seconds, 0f, true);

    // A phone-repair customer (not the counter's Human fault) with the smartphone prop in the library: Holding Idle
    // carries it as their phone.
    private bool HoldsPhone()
    {
        if (!holdingShowsPhone || customer == null || customer.Record == null || customer.IsCounterRepair) return false;
        if (customer.Record.kind != JobKind.Repair || Library == null || Library.phone == null) return false;
        string device = customer.Record.deviceName ?? "";
        if (device.IndexOf("phone", System.StringComparison.OrdinalIgnoreCase) < 0 && customer.Record.devicePrefab != null)
            device = customer.Record.devicePrefab.name;
        return device.IndexOf("phone", System.StringComparison.OrdinalIgnoreCase) >= 0;
    }

    /// <summary>A reaction to something that just happened (see <see cref="Moment"/>). False: nothing played; the caller keeps its old gesture.</summary>
    public bool React(Moment moment, PortraitExpression face = PortraitExpression.Neutral, JobGrade grade = JobGrade.Good, float seconds = 0f)
    {
        // The badge over their head says it whether or not a clip can play (6 Oct: Juice).
        Emote(moment, grade);
        if (!Ready) return false;
        bool seated = SettledInChair;
        bool noTable = seated && !TableInFront(seating.Seat);
        bool played = false;
        switch (moment)
        {
            case Moment.Greet:
                if (seated || greeted) return false;
                greeted = true;   // once a visit, whether or not the body could do it now
                played = PlayUse(Clip.Greeting, Kind.Reaction);
                break;

            case Moment.Intake:
                if (seated) return false;
                if (face == PortraitExpression.Impatient) played = PlayUse(Shy ? Clip.Pouting : Clip.HeadShake, Kind.Reaction);
                else if (!greeted) { greeted = true; played = PlayUse(Clip.Greeting, Kind.Reaction); }
                else if (face == PortraitExpression.Happy) played = PlayUse(Clip.HappyHand, Kind.Reaction);
                break;   // otherwise the café's own gesture, as before

            case Moment.AcceptedDrink:
                if (!seated) played = PlayUse(Clip.NodYes, Kind.Reaction, 1.8f);
                break;

            case Moment.CallForDrink:
                // On foot they turn to Ace first (CustomerBrain), so the wave may wait for the turn.
                played = seated ? PlayUse(Clip.Beckoning, Kind.Reaction) : PlayUse(Clip.Greeting, Kind.Reaction, 3f, 2.5f);
                break;

            case Moment.Served:
                played = seated ? HappySeated(noTable, big: false) : HappyStanding(big: false);
                if (played) pleasedUntil = Time.time + 25f;
                if (seated && social != null) social.Nod(7f);
                break;

            case Moment.Returned:
                played = Returned(grade, seated, noTable);
                if (seated && grade >= JobGrade.Good && social != null) social.Nod(7f);
                if (played && grade >= JobGrade.Good) pleasedUntil = Time.time + 25f;
                break;

            case Moment.Reassured:
                if (!seated) played = PlayUse(Clip.RelievedSigh, Kind.Reaction);
                else if (social != null) social.Nod(6f);
                if (played) frustratedShown = furiousShown = false;
                break;

            case Moment.LetDown:
                if (!seated) played = PlayUse(Easygoing ? Clip.Shrugging : Clip.Disappointed, Kind.Reaction);
                break;

            case Moment.StormOut:
                // Whatever they were doing, this wins (Play cross-fades over it).
                played = seated ? PlayUse(Clip.SitAngry, Kind.Reaction)
                                : PlayUse(Shy || Easygoing ? Clip.Dismissing : Clip.AngryGesture, Kind.Reaction);
                break;

            case Moment.LookAround:
                if (!seated) played = PlayUse(Clip.LookingAround, Kind.Idle, seconds);
                break;
        }
        if (played && moment != Moment.LookAround) reactions++;
        return played;
    }

    private bool Returned(JobGrade grade, bool seated, bool noTable)
    {
        switch (grade)
        {
            case JobGrade.Perfect:
                return seated ? HappySeated(noTable, big: true) : HappyStanding(big: true);
            case JobGrade.Good:
                return seated ? HappySeated(noTable, big: false) : HappyStanding(big: false);
            case JobGrade.Passable:
                return !seated && PlayUse(Clip.Shrugging, Kind.Reaction);
            default:   // Rejected: it goes home unfixed
                if (seated) return PatienceNow() < .3f && PlayUse(Clip.SitAngry, Kind.Reaction);
                return PlayUse(Shy ? Clip.Pouting : Clip.Disappointed, Kind.Reaction);
        }
    }

    // A happy reaction (served, or a good repair back): one of a few, picked so that a person never does their last one again
    // and the room is less likely to see the same one twice running (6 Oct 2026, Mansoor's playtest: "a lot of people have the
    // same emotion or emote when they are given their product back or their coffee ... they just do like a little leaning in
    // the chair"). At a table the sofa's thumbs up and laugh would lean into it: their upright versions play there instead.
    private bool HappySeated(bool noTable, bool big)
    {
        candidates.Clear();
        if (noTable)
        {
            AddReaction(Clip.SitThumbsUp, 3f);
            AddReaction(Clip.SitLaughing, big ? 3f : 1f);
            AddReaction(Clip.SitTalkShort, 1.5f);
        }
        else
        {
            AddReaction(Clip.SitThumbsUpUpright, 3f);
            AddReaction(Clip.SitLaughingUpright, big ? 2.5f : .8f);
            AddReaction(Clip.SitTalkShort, 1.5f);
            AddReaction(Clip.SitTalking, 1.2f);
        }
        string pick = Pick();
        if (pick == null) return false;
        if (pick == Clip.SitTalking) return Play(pick, 2.6f, Kind.Reaction, Random.Range(0f, .85f));
        return pick == Clip.SitTalkShort ? PlayUse(pick, Kind.Reaction, 2.4f) : PlayUse(pick, Kind.Reaction);
    }

    private bool HappyStanding(bool big)
    {
        candidates.Clear();
        if (big)
        {
            AddReaction(Clip.Excited, 3f);
            AddReaction(Clip.HappyHand, 1f);
            AddReaction(Clip.Thankful, 1f);
        }
        else
        {
            AddReaction(Clip.Thankful, 3f);
            AddReaction(Clip.HappyHand, 2f);
            AddReaction(Clip.NodYes, 1f);
        }
        string pick = Pick();
        return pick != null && PlayUse(pick, Kind.Reaction);
    }

    // As Add, and less likely again when someone in the room has just done it.
    private void AddReaction(string clip, float w)
    {
        for (int i = 0; i < roomRecent.Length; i++) if (roomRecent[i] == clip) w *= .35f;
        Add(clip, w);
    }

    // The badge over their head for what just happened (Juice): a cup for a drink, a heart for a perfect repair, a star for a
    // good one, dots for so-so or let down, a grey cloud for unfixed, an angry burst walking out.
    // NO TICK WHEN REASSURED (8 Nov 2026, after run 2; Round 6 fix C3). The director's review, §6: by Grace's head during the hold
    // for quiet (09c) "the 'reassured' badge, a white disc about 60 px across with a green rim and a tick ... still up for 2.4 s
    // from the press before", beside her name and her bubble; §7 lists it with the things "drawn on the screen with no target". His
    // words of 7 Nov: "we literally are doing a highlighted circle on everything and it looks so sooo ugly". The brief: the tick
    // "as a picture inside the bubble, or nothing, never a ringed disc beside a person". Nothing: her own line says it ("That helps,
    // dear. I can wait."), her patience bar rises, and she sighs or nods (Beat, Moment.Reassured); a picture inside the bubble
    // would be Barks' shared look, which this fix leaves alone.
    private void Emote(Moment moment, JobGrade grade)
    {
        switch (moment)
        {
            case Moment.Served: Juice.Emote(transform, Juice.Icon.Cup); break;
            case Moment.Returned:
                Juice.Emote(transform, grade == JobGrade.Perfect ? Juice.Icon.Heart : grade == JobGrade.Good ? Juice.Icon.Star
                    : grade == JobGrade.Passable ? Juice.Icon.Dots : Juice.Icon.Cloud);
                break;
            case Moment.Reassured: Juice.Unemote(transform); break;   // 8 Nov 2026: no badge; 9 Nov: the burst or drop goes with the mood
            case Moment.LetDown: Juice.Emote(transform, Juice.Icon.Dots); break;
            case Moment.StormOut: Juice.Emote(transform, Juice.Icon.Burst); break;
        }
    }

    /// <summary>
    /// A seated turn in a conversation (the attention director's speaker): the
    /// short talking clip for a quick turn, the long one (from a random point) for
    /// a longer turn. False when not settled in a chair.
    /// </summary>
    public bool PlayTalk(float seconds)
    {
        if (!Ready || !SettledInChair) return false;
        if (current != null && kind != Kind.Talk && kind != Kind.Idle) return false;
        seconds = Mathf.Clamp(seconds, 1.2f, 12f);
        string clip = seconds <= 3.5f ? Clip.SitTalkShort : Clip.SitTalking;
        float from = clip == Clip.SitTalking ? Random.Range(0f, .85f) : Random.Range(0f, .3f);
        return Play(clip, seconds, Kind.Talk, from);
    }

    /// <summary>A laugh: seated only where there is no table in front (a sofa, the tub chair); standing anywhere.</summary>
    public bool PlayLaugh()
    {
        if (!Ready || CurrentMood() >= Mood.Frustrated) return false;
        if (current != null && kind == Kind.Reaction) return false;
        bool seated = SettledInChair;
        if (seated && TableInFront(seating.Seat)) return false;
        return PlayUse(seated ? Clip.SitLaughing : Clip.Laughing, Kind.Reaction);
    }

    /// <summary>A friendly hand gesture while standing (the other half of a shared laugh).</summary>
    public bool PlayFriendly()
    {
        if (!Ready || SettledInChair || current != null || CurrentMood() >= Mood.Frustrated) return false;
        return PlayUse(Clip.HappyHand, Kind.Reaction);
    }

    /// <summary>
    /// One clip by name, now (checks and tools), under the same rules as everything
    /// else: the body must hold still, and seated clips keep to their seats. Seconds
    /// 0 = its usual length.
    /// </summary>
    public bool PlayClip(string clip, float seconds = 0f) => Ready && PlayUse(clip, Kind.Reaction, seconds);

    /// <summary>Stop whatever is showing, blending out over <paramref name="fade"/> seconds.</summary>
    public void Stop(float fade = .3f)
    {
        if (current == null || stopping) return;
        stopping = true;
        stopFade = Mathf.Max(.05f, fade);
    }

    /// <summary>Stop an idle beat (they have something to attend to); reactions and talk carry on.</summary>
    public void StopIdle(float fade = .35f)
    {
        if (current != null && kind == Kind.Idle) Stop(fade);
    }

    /// <summary>Stop a seated talking turn (the director's turn is over).</summary>
    public void StopTalk(float fade = .4f)
    {
        if (current != null && kind == Kind.Talk) Stop(fade);
    }

    // ------------------------------------------------------------ pools

    private void StandingPool(Mood mood, bool queue)
    {
        bool distracted = Is("Distracted");
        bool warm = Is("Social") || Is("Relaxed");
        float phoneLike = distracted ? 4f : .6f;
        bool pleased = Time.time < pleasedUntil;
        switch (mood)
        {
            case Mood.Calm:
                Add(Clip.BreathingIdle, 3f);
                Add(Clip.WeightShift, Is("Relaxed") ? 4f : 2.5f);
                Add(Clip.LookingAround, 1f + LookTendency * 2f);
                Add(Clip.Texting, 1.5f * phoneLike);
                if (CanCall) Add(Clip.PhoneCall, .5f * phoneLike);
                Add(Clip.HappyIdle, (warm ? 1.2f : .4f) + (pleased ? 3f : 0f));
                if (queue && customer != null && customer.CanHearIntake && customer.Record != null && customer.Record.kind == JobKind.Repair)
                    Add(Clip.HoldingIdle, 1.2f);
                break;
            case Mood.Restless:
                Add(Clip.Bored, 4f);
                Add(Clip.WeightShift, 3f);
                Add(Clip.LookingAround, 2f);
                Add(Clip.Texting, 1f * phoneLike);
                Add(Clip.Pouting, 1f);
                Add(Clip.BreathingIdle, 1f);
                break;
            case Mood.Frustrated:
                Add(Clip.HeadShake, 3f);
                Add(Clip.Pouting, 3f);
                Add(Clip.Bored, 2f);
                Add(Clip.WeightShift, 1f);
                Add(Clip.LookingAround, 1f);
                break;
            default:
                // Furious. The angry gesture is kept for the walk-out itself (StormOut), so
                // it plays once, as the last thing they do.
                Add(Clip.HeadShake, 3f);
                Add(Clip.Pouting, 1.5f);
                Add(Clip.Bored, 1f);
                break;
        }
    }

    private void SeatedPool(Mood mood)
    {
        bool table = TableInFront(seating.Seat);
        // At a laptop (a laptop patron, 12 Oct): the quiet idles only, no fingers tapped on the table it stands on.
        // Typing comes with batch 2.
        if (social != null && social.Prop != null)
        {
            Add(Clip.SitBreathing, 3f);
            Add(Clip.SitLookAround, .6f + LookTendency);
            return;
        }
        switch (mood)
        {
            case Mood.Calm:
                Add(Clip.SitBreathing, 3f);
                Add(Clip.SitHandsOnThighs, 3f);
                Add(Clip.SitLookAround, 1f + LookTendency * 2f);
                break;
            case Mood.Restless:
                Add(Clip.SitLookAround, 3f);
                Add(Clip.SitImpatient, 2f);
                if (table) Add(Clip.SitTapping, 2f);
                Add(Clip.SitHandsOnThighs, 1f);
                Add(Clip.SitBreathing, 1f);
                break;
            case Mood.Frustrated:
                Add(Clip.SitImpatient, 4f);
                if (table) Add(Clip.SitTapping, 3f);
                Add(Clip.SitLookAround, 2f);
                break;
            default:
                // Furious. Sitting Angry is kept for the walk-out itself (StormOut).
                Add(Clip.SitImpatient, 3f);
                if (table) Add(Clip.SitTapping, 2f);
                Add(Clip.SitLookAround, 1f);
                break;
        }
    }

    private void Add(string clip, float w)
    {
        if (w <= 0f || !Has(clip) || !PlaceAllows(clip)) return;
        // The last few beats this person played are less likely again straight away.
        for (int i = 0; i < recent.Length; i++) if (recent[i] == clip) w *= i == (recentNext + recent.Length - 1) % recent.Length ? .1f : .45f;
        candidates.Add((clip, w));
    }

    private string Pick()
    {
        float total = 0f;
        foreach (var c in candidates) total += c.weight;
        if (total <= 0f) return null;
        float r = Random.value * total;
        foreach (var c in candidates)
            if ((r -= c.weight) <= 0f) return c.name;
        return candidates[candidates.Count - 1].name;
    }

    private bool PlaceAllows(string clip)
    {
        if (!Uses.TryGetValue(clip, out Use use) || use.place == Place.Any) return true;
        if (!SettledInChair) return false;
        bool table = TableInFront(seating.Seat);
        return use.place == Place.Table ? table : !table;
    }

    // ------------------------------------------------------------ patience

    private float PatienceNow() => customer != null && customer.ShowsPatience ? customer.PatienceFraction : 1f;

    /// <summary>Calm, restless, frustrated or furious, from the patience bar (patrons are always calm).</summary>
    public Mood CurrentMood()
    {
        float p = PatienceNow();
        if (p < .12f) return Mood.Furious;
        if (p < .3f) return Mood.Frustrated;
        // A hurried person gets restless sooner, a relaxed one later.
        float urgency = social != null && social.Profile != null ? social.Profile.urgency : .5f;
        return p < Mathf.Lerp(.45f, .65f, urgency) ? Mood.Restless : Mood.Calm;
    }

    // Crossing into frustrated, and again into furious, shows at once: one beat each
    // (again only after patience has come back up - served, reassured - and gone down again).
    private void WatchPatience()
    {
        if (customer == null) return;
        if (!customer.ShowsPatience) { pendingUntil = 0f; return; }
        float p = customer.PatienceFraction;
        if (p > .45f) frustratedShown = false;
        if (p > .25f) furiousShown = false;
        if (p < .12f && !furiousShown)
        {
            furiousShown = frustratedShown = true; pendingMood = Mood.Furious; pendingUntil = Time.time + 6f;
            Juice.Emote(transform, Juice.Icon.Burst);
        }
        else if (p < .3f && !frustratedShown)
        {
            frustratedShown = true; pendingMood = Mood.Frustrated; pendingUntil = Time.time + 6f;
            Juice.Emote(transform, Juice.Icon.Drop);
        }
        if (Time.time >= pendingUntil) return;
        if (current != null && kind != Kind.Idle) return;
        if (social != null && social.BrainHasFocus) return;   // Ace is right there with them
        bool seated = SettledInChair;
        candidates.Clear();
        // One step at a time: a sulk when they get frustrated, a head shake when they get
        // furious. The angry gesture (standing or seated) is kept for the walk-out itself,
        // a few seconds later: playing it here too showed it twice in a row (the 27 Sept
        // recording).
        if (seated)
        {
            Add(Clip.SitImpatient, 1f);
            if (TableInFront(seating.Seat)) Add(Clip.SitTapping, 1f);
        }
        else if (pendingMood == Mood.Furious)
        {
            Add(Clip.HeadShake, Shy ? 1f : 2f);
            Add(Clip.Pouting, Shy ? 2f : .5f);
        }
        else
        {
            Add(Clip.Pouting, 2f);
            if (!Shy) Add(Clip.HeadShake, 1f);
        }
        string pick = Pick();
        if (pick == null) { pendingUntil = 0f; return; }
        // An idle gives way to it (Play cross-fades from one to the other).
        if (PlayUse(pick, Kind.Reaction)) pendingUntil = 0f;
    }

    // ------------------------------------------------------------ playing

    // waitFor: how long a reaction may wait for the body to hold still (the end of a
    // stop, a turn on the spot) before it is dropped. upper: on the upper-body layer
    // (a walking body), where nothing waits.
    private bool PlayUse(string clip, Kind as_, float seconds = 0f, float waitFor = 1.2f, bool upper = false)
    {
        if (!Uses.TryGetValue(clip, out Use use)) use = new Use(0f, 0f, false);
        NpcBeatLibrary.Entry e = Entry(clip);
        if (e == null) return false;
        float length = Mathf.Max(.1f, e.clip.length);
        float from = 0f;
        float duration;
        if (seconds > 0f) duration = seconds;
        else if (use.loop)
        {
            float scale = social != null && social.Profile != null ? social.Profile.idleDuration : 1f;
            duration = Mathf.Clamp(Random.Range(use.min, use.max) * scale, use.min * .8f, use.max * 1.2f);
            // Long loops start anywhere, so two people never text in step.
            if (length > duration + 1f) from = Random.Range(0f, 1f - duration / length);
        }
        else duration = use.max > 0f ? Mathf.Min(length, Random.Range(use.min, use.max)) : length;
        if (upper) return Play(clip, duration, as_, from, true);
        if (Play(clip, duration, as_, from)) return true;
        // Standing, not walking anywhere, just finishing a turn or a stop: the
        // reaction waits a moment for the body instead of being lost.
        if (as_ != Kind.Idle && !e.seated && AboutToStandStill)
        {
            queuedClip = clip;
            queuedKind = as_;
            queuedSeconds = duration;
            queuedUntil = Time.time + waitFor;
            return true;
        }
        if (clip == Clip.LookingAround && AboutToStandStill)
        {
            queuedClip = clip;
            queuedKind = as_;
            queuedSeconds = duration;
            queuedUntil = Time.time + 1f;
            return true;
        }
        return false;
    }

    // Not seated or sitting down, and slow enough that the stop (or the turn on the
    // spot) is nearly over.
    private bool AboutToStandStill => Ready && (seating == null || !seating.Busy)
        && (locomotion == null || locomotion.Speed < .9f) && (locomotion == null || !locomotion.IsMoving);

    private bool Play(string clip, float seconds, Kind as_, float fromFraction, bool upper = false)
    {
        NpcBeatLibrary.Entry e = Entry(clip);
        if (e == null) return false;
        bool useUpper = upper && HasUpperLayer && !e.seated && Carryable.Contains(e.name);
        if (useUpper ? !UpperAllowed() : !StillFor(e.seated)) return false;
        if (!PlaceAllows(clip)) return false;
        float length = Mathf.Max(.1f, e.clip.length);
        float start = Mathf.Clamp01(fromFraction) * length;
        int hash = Animator.StringToHash(e.name);
        int target = useUpper ? upperLayer : layer;
        if (current != null && weight > .02f && onUpper != useUpper)
        {
            // Changing layers: the one left fades out while the new one fades in.
            leavingLayer = onUpper ? upperLayer : layer;
            leavingWeight = Shown;
            leavingFade = .25f;
            animator.PlayInFixedTime(hash, target, start);
        }
        // Over another beat that is still showing on the same layer: cross-fade from it, never snap.
        else if (current != null && weight > .02f) animator.CrossFadeInFixedTime(hash, .3f, target, start);
        else animator.PlayInFixedTime(hash, target, start);
        queuedClip = null;
        onUpper = useUpper;
        if (useUpper) upperStarts++;

        current = e;
        kind = as_;
        stopping = false;
        startedAt = Time.time;
        endsAt = Time.time + Mathf.Max(.5f, seconds);
        fadeFor = as_ == Kind.Idle ? idleFade : reactionFade;
        // The café's own talk loop (a seated or standing gesture) stops underneath,
        // so the body returns to a calm idle when the beat fades out.
        if (social != null) social.StopTalkLoop();
        ShowPhone(e);
        recent[recentNext] = clip;
        recentNext = (recentNext + 1) % recent.Length;
        if (as_ == Kind.Reaction)
        {
            roomRecent[roomNext] = clip;
            roomNext = (roomNext + 1) % roomRecent.Length;
        }
        started.TryGetValue(clip, out int n);
        started[clip] = n + 1;
        return true;
    }

    // A standing beat that reads on a walking body moves to the upper layer at the same moment of the clip as the body
    // sets off (texting as they walk away from the counter), instead of being cut short. False: nothing to carry.
    private bool CarryToUpper()
    {
        if (current == null || onUpper || !HasUpperLayer || current.seated || !Carryable.Contains(current.name) || !UpperAllowed()) return false;
        float length = Mathf.Max(.1f, current.clip.length);
        AnimatorStateInfo info = animator.GetCurrentAnimatorStateInfo(layer);
        float at = Mathf.Repeat(info.normalizedTime, 1f) * length;
        animator.PlayInFixedTime(Animator.StringToHash(current.name), upperLayer, at);
        // The whole-body layer gives the legs back to the walk as fast as an interruption would have.
        leavingLayer = layer;
        leavingWeight = Shown;
        leavingFade = interruptFade;
        onUpper = true;
        carried++;
        return true;
    }

    // The upper layer may show: the person is on their feet (not getting into or out of a chair) and the base layer is
    // standing, walking or the standing talk loop (not the hand-over gesture, not a sit).
    private bool UpperAllowed()
    {
        if (!HasUpperLayer || animator == null || !animator.isActiveAndEnabled) return false;
        if (seating != null && seating.Busy) return false;
        AnimatorStateInfo now = animator.GetCurrentAnimatorStateInfo(0);
        if (!UpperState(now.shortNameHash)) return false;
        if (animator.IsInTransition(0) && !UpperState(animator.GetNextAnimatorStateInfo(0).shortNameHash)) return false;
        return true;
    }

    private static bool UpperState(int hash) => hash == IdleState || hash == WalkState || hash == StandingTalkState;

    private void Update()
    {
        if (!ready) return;
        if (layer < 0)
        {
            if (animator == null || !animator.isInitialized) return;
            FindLayers();
            if (layer < 0) { ready = false; return; }
        }
        if (current != null && !stopping)
        {
            bool allowed = onUpper ? UpperAllowed() : StillFor(current.seated);
            if (!allowed)
            {
                // Setting off with the phone out: the beat goes on on the upper layer instead of stopping.
                if (!CarryToUpper()) { interruptions++; Stop(interruptFade); }
            }
            else if (Time.time >= endsAt - fadeFor) Stop(fadeFor);
        }
        float want = current != null && !stopping ? 1f : 0f;
        float span = want > weight ? fadeFor : stopFade;
        weight = Mathf.MoveTowards(weight, want, Time.deltaTime / Mathf.Max(.05f, span));
        float shown = Shown;
        if (animator.isActiveAndEnabled)
        {
            int showing = onUpper && upperLayer >= 0 ? upperLayer : layer;
            animator.SetLayerWeight(showing, shown);
            if (leavingLayer >= 0 && leavingLayer != showing)
            {
                leavingWeight = Mathf.MoveTowards(leavingWeight, 0f, Time.deltaTime / Mathf.Max(.05f, leavingFade));
                animator.SetLayerWeight(leavingLayer, leavingWeight);
                if (leavingWeight <= 0f) { animator.Play(RestHash, leavingLayer, 0f); leavingLayer = -1; }
            }
            else if (leavingLayer >= 0) leavingLayer = -1;
        }
        if (posture != null) posture.Hush = shown;
        // Holding Idle as a phone customer: the phone goes into the hand nearer the chest once the pose has blended in.
        if (pendingHoldPhone && current != null && shown > .9f) PlaceHoldPhone();
        // On a call a city body holds the phone against its own ear (PolygonNpcVisual).
        if (visual != null && current != null && current.name == Clip.PhoneCall && Phone != null && phoneHand != null
            && visual.VisualInstance != null && Library.TryGetEars(visual.ActiveAppearanceName, out Vector3 earL, out Vector3 earR))
        {
            bool left = current.phoneHand == NpcBeatLibrary.Hand.Left;
            visual.HoldPhoneToEar(left, shown, left ? earL : earR, phoneSpeakerInHand, phoneHalfThickness);
        }
        if (current != null && stopping && weight <= 0f) Finish();
        if (queuedClip != null)
        {
            if (Time.time > queuedUntil) queuedClip = null;
            else if (Entry(queuedClip) is NpcBeatLibrary.Entry q && StillFor(q.seated)) Play(queuedClip, queuedSeconds, queuedKind, 0f);
        }
        WatchPatience();
    }

    private void Finish()
    {
        current = null;
        kind = Kind.None;
        stopping = false;
        weight = 0f;
        pendingHoldPhone = false;
        holdPhoneHand = NpcBeatLibrary.Hand.None;
        if (animator != null && animator.isActiveAndEnabled)
        {
            if (layer >= 0)
            {
                animator.SetLayerWeight(layer, 0f);
                animator.Play(RestHash, layer, 0f);
            }
            if (upperLayer >= 0)
            {
                animator.SetLayerWeight(upperLayer, 0f);
                animator.Play(RestHash, upperLayer, 0f);
            }
        }
        onUpper = false;
        leavingLayer = -1;
        leavingWeight = 0f;
        if (posture != null) posture.Hush = 0f;
        HidePhone();
    }

    // The body is doing nothing else: standing still (Idle or the standing talk
    // loop) for a standing beat, settled in the chair for a seated one.
    private bool StillFor(bool seatedBeat)
    {
        if (animator == null || !animator.isActiveAndEnabled || layer < 0) return false;
        if (seatedBeat)
        {
            if (!SettledInChair) return false;
        }
        else
        {
            if (seating != null && seating.Busy) return false;
            // Not while turning on the spot either: the feet stepping round, or still well
            // off the facing it was given (turning to Ace to call for a drink).
            if (locomotion != null && (locomotion.Speed > .3f || locomotion.SteppingRound || locomotion.FacingLeft > 20f)) return false;
        }
        AnimatorStateInfo now = animator.GetCurrentAnimatorStateInfo(0);
        if (!StillState(now.shortNameHash, seatedBeat)) return false;
        if (animator.IsInTransition(0) && !StillState(animator.GetNextAnimatorStateInfo(0).shortNameHash, seatedBeat)) return false;
        return true;
    }

    private static bool StillState(int hash, bool seated) =>
        seated ? hash == SittingState || hash == SittingTalkState : hash == IdleState || hash == StandingTalkState;

    private bool SettledInChair => seating != null && seating.Current == NpcSeating.Phase.Seated && seating.Seat != null;

    private bool Has(string clip) => available != null && available.Contains(clip) && Library != null && Library.Find(clip)?.clip != null;

    private NpcBeatLibrary.Entry Entry(string clip)
    {
        if (!Ready || !Has(clip)) return null;
        return Library.Find(clip);
    }

    // A call needs a body whose ears are known (the city looks; see PolygonNpcVisual.HoldPhoneToEar).
    private bool CanCall => visual != null && visual.VisualInstance != null && Library != null
                            && Library.TryGetEars(visual.ActiveAppearanceName, out _, out _);

    private bool Is(string profileName) => social != null && social.Profile != null
        && string.Equals(social.Profile.Name, profileName, System.StringComparison.OrdinalIgnoreCase);
    private bool Shy => social != null && social.Profile != null && social.Profile.shyness > .5f;
    private bool Easygoing => social != null && social.Profile != null && (social.Profile.urgency < .3f || social.Profile.sociability > .8f);
    private float LookTendency => social != null && social.Profile != null ? social.Profile.lookTendency : .5f;

    // ------------------------------------------------------------ seats

    /// <summary>
    /// Is there a table in front of this seat, at table height? A café chair's cup
    /// goes on the table in front of it; a sofa's goes beside the sitter or on the
    /// low lounge table. Worked out once per seat.
    /// </summary>
    public static bool TableInFront(TableSeat seat)
    {
        if (seat == null) return false;
        if (tableInFront.TryGetValue(seat, out bool known)) return known;
        Transform pose = seat.SeatPose;
        Vector3 facing = seat.FacingPoint - pose.position;
        Vector3 toCup = seat.CupSpot.position - pose.position;
        float rise = toCup.y;
        facing.y = toCup.y = 0f;
        bool table = rise > .15f && toCup.magnitude < 1.1f && toCup.sqrMagnitude > 1e-4f
                     && (facing.sqrMagnitude < 1e-4f || Vector3.Angle(facing, toCup) < 60f);
        tableInFront[seat] = table;
        return table;
    }

    // ------------------------------------------------------------ the phone

    // POLYGON City's smartphone in the hand the clip holds it in: its long side along
    // the fingers, its back on the palm, the screen facing away from it (as the
    // Step A photos). Placed once when the beat starts, then carried by the hand.
    private void ShowPhone(NpcBeatLibrary.Entry e)
    {
        NpcBeatLibrary lib = Library;
        pendingHoldPhone = false;
        holdPhoneHand = NpcBeatLibrary.Hand.None;
        if (e.phoneHand == NpcBeatLibrary.Hand.None)
        {
            // Holding Idle as a phone customer: the hand nearer the chest is known once the pose has blended in (Update).
            if (e.name == Clip.HoldingIdle && HoldsPhone() && lib != null && lib.phone != null) { pendingHoldPhone = true; HidePhone(); return; }
            HidePhone();
            return;
        }
        if (lib == null || lib.phone == null) { HidePhone(); return; }
        PlacePhone(e.phoneHand == NpcBeatLibrary.Hand.Left ? "L" : "R");
    }

    // Holding Idle with the phone: into whichever hand the pose holds nearer the chest (the clip was baked with empty
    // hands; batch 1's library only names a hand for the two phone clips).
    private void PlaceHoldPhone()
    {
        pendingHoldPhone = false;
        Transform chest = RigBone("Chest"), left = RigBone("Wrist.L"), right = RigBone("Wrist.R");
        if (chest == null || left == null || right == null) return;
        bool useLeft = Vector3.Distance(left.position, chest.position) < Vector3.Distance(right.position, chest.position) - .02f;
        holdPhoneHand = useLeft ? NpcBeatLibrary.Hand.Left : NpcBeatLibrary.Hand.Right;
        PlacePhone(useLeft ? "L" : "R");
    }

    private void PlacePhone(string s)
    {
        NpcBeatLibrary lib = Library;
        if (lib == null || lib.phone == null) { HidePhone(); return; }
        Transform wrist = RigBone("Wrist." + s), middle = RigBone("Middle2." + s), index = RigBone("Index2." + s), pinky = RigBone("Pinky2." + s);
        if (wrist == null || middle == null || index == null || pinky == null) return;
        Transform hand = visual != null && visual.VisualInstance != null ? visual.CityHand(s == "L") : null;
        if (hand == null) hand = wrist;

        if (phone == null)
        {
            phone = Instantiate(lib.phone);
            phone.name = "Phone (" + name + ")";
            foreach (Collider c in phone.GetComponentsInChildren<Collider>(true)) Destroy(c);
            foreach (Rigidbody r in phone.GetComponentsInChildren<Rigidbody>(true)) Destroy(r);
        }
        phone.transform.SetParent(null, false);
        phone.transform.localScale = lib.phone.transform.localScale;
        phone.SetActive(true);
        MeshFilter filter = phone.GetComponentInChildren<MeshFilter>();
        if (filter == null || filter.sharedMesh == null) return;

        Vector3 along = (middle.position - wrist.position).normalized;
        Vector3 across = (index.position - pinky.position).normalized;
        Vector3 palm = (s == "R" ? Vector3.Cross(along, across) : Vector3.Cross(across, along)).normalized;
        Bounds bounds = filter.sharedMesh.bounds;
        Vector3 size = bounds.size;
        int longAxis = size.x >= size.y && size.x >= size.z ? 0 : (size.y >= size.z ? 1 : 2);
        int thinAxis = size.x <= size.y && size.x <= size.z ? 0 : (size.y <= size.z ? 1 : 2);
        Quaternion meshToRoot = Quaternion.Inverse(phone.transform.rotation) * filter.transform.rotation;
        Vector3 longLocal = meshToRoot * Axis(longAxis);
        Vector3 screenLocal = meshToRoot * Axis(thinAxis);
        phone.transform.rotation = Quaternion.LookRotation(along, palm) * Quaternion.Inverse(Quaternion.LookRotation(longLocal, screenLocal));
        float scale = filter.transform.lossyScale.x;
        float reach = Vector3.Distance(wrist.position, middle.position) * .75f;
        Vector3 centre = hand.position + along * reach + palm * (size[thinAxis] * scale * .5f + .012f * transform.lossyScale.y);
        phone.transform.position += centre - filter.transform.TransformPoint(bounds.center);
        phone.transform.SetParent(hand, true);
        phoneHand = hand;
        // The speaker: most of the way from the phone's centre to its top (the end towards the fingertips).
        phoneSpeakerInHand = hand.InverseTransformPoint(filter.transform.TransformPoint(bounds.center) + along * (size[longAxis] * scale * .5f * .65f));
        phoneHalfThickness = size[thinAxis] * scale * .5f;
    }

    private void HidePhone()
    {
        if (phone == null) return;
        // From OnDisable while the body itself is being switched off (Play mode ending, a lab ending its session) Unity
        // refuses to re-parent: "Cannot set the parent of the GameObject 'Phone (Customer(Clone))' while activating or
        // deactivating the parent GameObject 'Hand_R'" (11 Oct, at the end of the Day 1 guide lab). It goes with the body
        // then: hidden where it is (ShowPhone puts it in the hand again whenever it's next wanted).
        if (gameObject.activeInHierarchy) phone.transform.SetParent(transform, false);
        phone.SetActive(false);
    }

    private static Vector3 Axis(int i) => i == 0 ? Vector3.right : i == 1 ? Vector3.up : Vector3.forward;

    // The rig's own bone (never the city look's copy).
    private Transform RigBone(string boneName)
    {
        Transform skip = visual != null && visual.VisualInstance != null ? visual.VisualInstance.transform : null;
        return Find(rigRoot != null ? rigRoot : transform, boneName, skip);
    }

    private static Transform Find(Transform node, string boneName, Transform skip)
    {
        if (node == skip || node.name.StartsWith("City look", System.StringComparison.Ordinal)) return null;
        if (node.name == boneName) return node;
        for (int i = 0; i < node.childCount; i++)
        {
            Transform hit = Find(node.GetChild(i), boneName, skip);
            if (hit != null) return hit;
        }
        return null;
    }
}
