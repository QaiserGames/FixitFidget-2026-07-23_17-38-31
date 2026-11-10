using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// The life layer of one café NPC (pass 2): who they are as a mover (their
/// NpcMovementProfile), what their eyes do when nothing important is
/// happening, and the small things a person does while sitting or standing
/// about - shift their weight, glance at the door, look at a neighbour,
/// gesture once in a while, and mostly do nothing at all.
///
/// HOW IT FITS
///  * The brains still decide everything that matters. They tell this
///    component the SITUATION (queueing, ordering, waiting on a chair, walking
///    out) and, when Ace matters, where the head must look (<see cref="Focus"/>).
///    A brain focus always wins over anything ambient.
///  * <see cref="NpcAttentionDirector"/> (one per scene) coordinates the
///    things that involve two people - a glance returned, a short seated
///    conversation, heads turning when someone comes in - and calls
///    <see cref="Glance"/> / <see cref="Gesture"/> here. It also keeps the
///    counts the checks and recordings report.
///  * The body parts are driven through the components that already own them:
///    NpcLookAt (head), NpcPosture (spine), the Animator's Talking flag
///    (a seated hand gesture / the standing talk loop), NpcLocomotion (walk
///    speed and style) and PersonalSpace (body room). Nothing here moves feet.
///  * Whole-body beats (the Mixamo clips: idles, frustration, seated talk) are
///    NpcBeats'. Among its idle beats this component now and then asks it for
///    one (<see cref="Beat.Body"/>); a seated gesture uses its talking clips.
///    Without the clip library NpcBeats says no and everything is as before.
///
/// PACING. Everything ambient is timer-driven with random gaps, so people are
/// still most of the time and never move in unison: a beat every 5-14 seconds
/// for an average profile, scaled by the profile's idle frequency.
/// </summary>
[DisallowMultipleComponent]
[DefaultExecutionOrder(115)] // after the brains and NpcLocomotion (20), before NpcPosture (118) and NpcLookAt (120)
public sealed class NpcSocial : MonoBehaviour
{
    public enum Situation { None, Walking, Queue, Ordering, StandingWait, Seated, Leaving }
    // The event looks (12 Oct 2026): LeaverLook (the bell as someone goes out), StormLook (a storm-out watched),
    // FixedLook (a "Fixed!" at the bench), AceLook (Ace passing close), LookLaptop (a laptop patron at their screen).
    // LookRepair (14 Oct 2026, NPC wave 2): an owner watching their own device on the bench. Appended, so the others keep
    // their numbers.
    public enum Beat { None, Still, Posture, LookAround, LookCounter, LookMenu, LookPlayer, LookNeighbour, LookPasser, Gesture, Exchange, Chat, ArrivalLook, PassingGlance, Body,
                       LeaverLook, StormLook, FixedLook, AceLook, LookLaptop, LookRepair }

    [Tooltip("Where profiles come from when a spawner does not hand one over.")]
    [SerializeField] private NpcProfileLibrary library;
    [Tooltip("Ambient beats (glances, posture, gestures). Off = the brain's focus only, as in pass 1.")]
    [SerializeField] private bool ambient = true;
    [Tooltip("Where Ace's eyes are above his transform, metres.")]
    [SerializeField] private float aceEyeOffset = .65f;

    private static readonly int TalkingHash = Animator.StringToHash("Talking");
    private static readonly int StandingTalkHash = Animator.StringToHash("Standing Talk");
    private static readonly int IdleStyleHash = Animator.StringToHash("IdleStyle");

    private NpcLookAt lookAt;
    private NpcPosture posture;
    private NpcLocomotion locomotion;
    private NpcSeating seating;
    private PersonalSpace space;
    private Animator animator;
    private NavMeshAgent agent;
    private NpcBeats beats;
    private Transform head;
    private bool hasStandingTalk, hasTalking, animatorChecked;

    // Brain focus: set every frame by the brain while Ace has their attention.
    private bool brainFocus;
    private Transform brainTarget;
    private Vector3 brainOffset, brainPoint;
    private float brainWeight;

    // Ambient look: a glance with a start delay and an end.
    private Transform glanceTarget;
    private Vector3 glanceOffset, glancePoint;
    private float glanceFrom, glanceUntil, glanceWeight;
    // 10 Nov 2026: spoken to by Ace, his is the look until then (LookAtSpeaker): a table partner's held look and any ambient
    // glance wait until it is over.
    private float spokenToUntil = -1f;

    // Beats and their pacing.
    private float nextBeatAt, beatUntil;
    private Beat beat = Beat.None;
    private bool postureHeld;
    private float nextTalkAt;
    private float talkUntil = -1f;
    private bool talkingSet;
    private float nextPasserScanAt, lastPasserGlanceAt;
    private Transform lastPasser;
    private float lastArrivalLookAt = -99f;
    private float lastPlayerGlanceAt = -99f;
    private float lastAceGlanceAt = -99f;

    private Situation situation;
    private float situationSince;

    public NpcMovementProfile Profile { get; private set; }
    public string ProfileName => Profile != null ? Profile.Name : "-";
    public Beat CurrentBeat => Time.time < beatUntil || Time.time < glanceUntil ? beat : Beat.None;
    public bool BrainHasFocus => brainFocus;
    /// <summary>Eyes on Ace right now - the brain's doing (being served, a delivery, a look as he comes over) or a glance of their own.</summary>
    public bool LookingAtPlayer => (brainFocus && brainTarget != null && NpcAttentionDirector.Player != null && brainTarget == NpcAttentionDirector.Player)
                                   || CurrentBeat == Beat.LookPlayer;
    public NpcAttentionDirector.ChatSession Chat { get; internal set; }
    public bool InChat => Chat != null && Chat.Active;
    public float LastExchangeAt { get; internal set; } = -99f;
    public float LastChatEndedAt { get; internal set; } = -99f;
    /// <summary>When this person last turned their head to an event (the bell, a storm-out, a Fixed!): the director's cooldown.</summary>
    public float LastEventLookAt { get; internal set; } = -99f;
    /// <summary>The person they came in with (a pair), or null.</summary>
    public NpcSocial Companion { get; internal set; }
    /// <summary>Something of theirs to look at while seated (a laptop patron's screen), or null.</summary>
    public Transform Prop { get; set; }
    /// <summary>
    /// Their own device while Ace works on it (on the bench, or in his hands there), or null: CustomerBrain sets it while they
    /// wait (14 Oct 2026, NPC wave 2). Many of their idle looks go to it (LookRepair), seated or standing.
    /// </summary>
    public Transform Watching { get; set; }
    public NpcLookAt LookAt => lookAt;
    public NpcSeating Seating => seating;
    public NpcBeats Beats => beats;

    /// <summary>What this person is doing, as their brain sees it. Set by CustomerBrain / PatronBrain.</summary>
    public Situation Current
    {
        get => situation;
        set
        {
            if (situation == value) return;
            situation = value;
            situationSince = Time.time;
            // A new situation starts quiet: no beat straight away, no glance carried over.
            // An idle body beat stops too (a reaction carries on: thanks as they get up to go), except a phone or a hold
            // that can go on on a walking body as they set off (NpcBeats carries it to the upper layer, 12 Oct 2026).
            beat = Beat.None;
            beatUntil = 0f;
            glanceUntil = 0f;
            spokenToUntil = -1f;
            bool setsOff = value == Situation.Walking || value == Situation.Leaving;
            if (beats != null && !(setsOff && beats.CanCarry)) beats.StopIdle();
            nextBeatAt = Time.time + FirstGap();
            if (talkingSet && value != Situation.Ordering && value != Situation.Seated) SetTalking(false);
            if (posture != null)
            {
                bool standing = value == Situation.Queue || value == Situation.StandingWait;
                posture.Sway(standing && Profile != null ? Profile.standingSway : 0f, Random.Range(6f, 9.5f));
                if (!standing && value != Situation.Seated) { posture.Relax(); postureHeld = false; }
            }
        }
    }

    /// <summary>Roughly where the eyes are, for other people to look at.</summary>
    public Vector3 EyePoint => head != null ? head.position : transform.position + Vector3.up * (1.55f * transform.lossyScale.y);
    public Transform HeadTransform => head;

    private void Awake()
    {
        lookAt = GetComponent<NpcLookAt>();
        if (lookAt == null) lookAt = gameObject.AddComponent<NpcLookAt>();
        posture = GetComponent<NpcPosture>();
        if (posture == null) posture = gameObject.AddComponent<NpcPosture>();
        locomotion = GetComponent<NpcLocomotion>();
        seating = GetComponent<NpcSeating>();
        space = GetComponent<PersonalSpace>();
        agent = GetComponent<NavMeshAgent>();
        animator = GetComponentInChildren<Animator>();
        beats = GetComponent<NpcBeats>();
        if (seating != null) seating.ExternalChat = true;   // this component and the director own the seated talk flag
        nextBeatAt = Time.time + FirstGap();
    }

    private void OnEnable() => NpcAttentionDirector.Register(this);

    private void OnDisable()
    {
        NpcAttentionDirector.Unregister(this);
        if (talkingSet) SetTalking(false);
    }

    // ------------------------------------------------------------ profile

    /// <summary>
    /// Picks and applies a profile: the identity's authored one, else a stable
    /// one for a regular (same every visit), else a weighted roll.
    /// </summary>
    public NpcMovementProfile AssignProfile(CustomerIdentity identity)
    {
        NpcMovementProfile chosen = null;
        if (identity != null && identity.Profile != null)
        {
            chosen = identity.Profile.movementProfile;
            if (chosen == null && library != null) chosen = library.ForKey(identity.Profile.PersistentId);
        }
        if (chosen == null && library != null) chosen = library.Roll();
        ApplyProfile(chosen);
        return chosen;
    }

    public void ApplyProfile(NpcMovementProfile profile)
    {
        Profile = profile;
        if (profile == null) return;
        if (locomotion == null) locomotion = GetComponent<NpcLocomotion>();
        if (locomotion != null)
        {
            locomotion.ApplyProfile(profile);
            // Who they are over the profile (12 Oct 2026): a Rushed customer hurries from the street in, an Impatient
            // one is brisk, whatever walk their movement profile rolled. The brains add the mood of each leg.
            locomotion.SetPersonGait(PersonGait(out float pace), pace);
        }
        if (space == null) space = GetComponent<PersonalSpace>();
        if (space != null) space.ExtraRadius = profile.personalSpace;
        CheckAnimator();
        if (animator != null && animator.runtimeAnimatorController != null && HasParameter(IdleStyleHash))
            animator.SetFloat(IdleStyleHash, (int)profile.idleStyle);
    }

    // The walk the person's sort asks for, from the walk-in archetype's name (CustomerArchetype.archetypeName: the
    // scene's five are Cheerful, Impatient, Chatty, Rushed, Sentimental). Regulars and patrons keep their profile's.
    private NpcLocomotion.Gait PersonGait(out float pace)
    {
        pace = 1f;
        CustomerIdentity identity = GetComponent<CustomerIdentity>();
        string sort = identity != null && !identity.IsRegular && identity.Archetype != null ? identity.Archetype.archetypeName : null;
        if (string.IsNullOrEmpty(sort)) return NpcLocomotion.Gait.Profile;
        if (sort.IndexOf("Rushed", System.StringComparison.OrdinalIgnoreCase) >= 0) return NpcLocomotion.Gait.Hurry;
        if (sort.IndexOf("Impatient", System.StringComparison.OrdinalIgnoreCase) >= 0) { pace = 1.05f; return NpcLocomotion.Gait.Brisk; }
        return NpcLocomotion.Gait.Profile;
    }

    /// <summary>
    /// A small sit-up in the chair (the back straightens for a moment) as the head turns to something: seated people
    /// looking up at the door or the bench. Relaxes with the next posture beat.
    /// </summary>
    public void SitUp(float delay = 0f)
    {
        if (posture == null || situation != Situation.Seated) return;
        posture.Shift(-3f, Random.Range(-1.5f, 1.5f), 0f, Mathf.Clamp(.45f + delay, .3f, 1.2f));
        postureHeld = true;
    }

    // ------------------------------------------------------------ brain focus

    /// <summary>The brain wants the head on <paramref name="target"/> this frame (Ace at the counter, a delivery).</summary>
    public void Focus(Transform target, Vector3 offset, float weight)
    {
        brainFocus = target != null;
        brainTarget = target;
        brainOffset = offset;
        brainWeight = weight;
    }

    public void Focus(Vector3 point, float weight)
    {
        brainFocus = true;
        brainTarget = null;
        brainPoint = point;
        brainWeight = weight;
    }

    public void ClearFocus() => brainFocus = false;

    // ------------------------------------------------------------ ambient requests

    /// <summary>Look at <paramref name="target"/> for <paramref name="seconds"/>, starting after <paramref name="delay"/>.</summary>
    public void Glance(Transform target, Vector3 offset, float seconds, float weight = .85f, float delay = 0f, Beat kind = Beat.LookNeighbour)
    {
        if (target == null) return;
        if (Time.time < spokenToUntil) return;   // spoken to by Ace: nothing ambient takes the look from him (LookAtSpeaker)
        glanceTarget = target;
        glanceOffset = offset;
        glanceWeight = Mathf.Clamp01(weight);
        glanceFrom = Time.time + Mathf.Max(0f, delay);
        glanceUntil = glanceFrom + Mathf.Max(.2f, seconds);
        beat = kind;
        beatUntil = glanceUntil;
        NpcAttentionDirector.Count(kind);
    }

    public void Glance(Vector3 point, float seconds, float weight = .8f, float delay = 0f, Beat kind = Beat.LookAround)
    {
        if (Time.time < spokenToUntil) return;   // (as above)
        glanceTarget = null;
        glancePoint = point;
        glanceWeight = Mathf.Clamp01(weight);
        glanceFrom = Time.time + Mathf.Max(0f, delay);
        glanceUntil = glanceFrom + Mathf.Max(.2f, seconds);
        beat = kind;
        beatUntil = glanceUntil;
        NpcAttentionDirector.Count(kind);
    }

    /// <summary>
    /// 10 Nov 2026 (his N030: "He should look at me"): spoken to by Ace, they look round at him for <paramref name="seconds"/>
    /// whatever else is going on. A guest mid-chat with their table partner never turned: the director's chat holds their eyes
    /// on each other every frame (HoldLook), so the glance at Ace was taken back the frame after it was asked for (the Talk
    /// lab met it on 10 Nov, the first time its guest was mid-chat: the look 90 degrees off him, the chest still). Until the
    /// seconds are up the partner's hold, the chat's look-aways and any ambient glance leave the look alone; then they carry on.
    /// </summary>
    public void LookAtSpeaker(Transform speaker, Vector3 offset, float seconds)
    {
        if (speaker == null) return;
        spokenToUntil = -1f;
        Glance(speaker, offset, seconds, 1f, 0f, Beat.LookPlayer);
        spokenToUntil = glanceUntil;
    }

    /// <summary>Spoken to by Ace and still looking round at him (LookAtSpeaker): the checks.</summary>
    public bool LookingAtSpeaker => Time.time < spokenToUntil;

    /// <summary>Keep an ambient look alive this frame (a conversation partner); call every frame.</summary>
    public void HoldLook(Transform target, Vector3 offset, float weight, Beat kind)
    {
        if (Time.time < spokenToUntil) return;   // spoken to by Ace: the partner's look waits (LookAtSpeaker)
        glanceTarget = target;
        glanceOffset = offset;
        glanceWeight = Mathf.Clamp01(weight);
        if (Time.time >= glanceUntil) glanceFrom = Time.time;
        glanceUntil = Time.time + .25f;
        beat = kind;
        beatUntil = glanceUntil;
    }

    public void StopGlance()
    {
        if (Time.time < spokenToUntil) return;   // spoken to by Ace: a chat's look-away doesn't end it (LookAtSpeaker)
        glanceUntil = 0f;
        if (Time.time < beatUntil) beatUntil = Time.time;
    }

    /// <summary>
    /// Turn the upper body a little towards <paramref name="point"/> (a chat
    /// partner beside you on a sofa): the head alone cannot reach someone at
    /// your shoulder, and people turn their torso to talk. A few degrees only.
    /// </summary>
    public void LeanTowards(Vector3 point, float maxTwist = 8f)
    {
        if (posture == null) return;
        Vector3 to = point - transform.position;
        to.y = 0f;
        if (to.sqrMagnitude < 1e-4f) return;
        float bearing = Vector3.SignedAngle(transform.forward, to, Vector3.up);
        // Twist towards them (left is +), lean in slightly.
        posture.Shift(2f, Mathf.Clamp(-bearing * .12f, -maxTwist, maxTwist), Mathf.Clamp(-bearing * .04f, -2.5f, 2.5f), Random.Range(.9f, 1.4f));
        postureHeld = true;
    }

    public void RelaxPosture()
    {
        if (posture == null) return;
        posture.Relax(Random.Range(1f, 1.8f));
        postureHeld = false;
    }

    /// <summary>A short animated gesture: the seated talk loop on a chair, the standing talk loop on foot (when wired).</summary>
    public bool Gesture(float seconds)
    {
        bool seated = seating != null && seating.IsSeated;
        // In a chair, the Mixamo talking clips when they are there (NpcBeats). While
        // another of its beats is showing (a laugh), no gesture this time.
        if (seated && beats != null && beats.Ready)
        {
            if (beats.PlayTalk(seconds))
            {
                NpcAttentionDirector.Count(Beat.Gesture);
                return true;
            }
            if (beats.Playing) return false;
        }
        CheckAnimator();
        if (!hasTalking) return false;
        if (!seated && !hasStandingTalk) return false;
        if (!seated && locomotion != null && locomotion.IsMoving) return false;
        SetTalking(true);
        talkUntil = Time.time + Mathf.Clamp(seconds, .8f, 12f);
        NpcAttentionDirector.Count(Beat.Gesture);
        return true;
    }

    public void StopGesture()
    {
        if (beats != null) beats.StopTalk();
        if (talkingSet) SetTalking(false);
    }

    /// <summary>Only the animator's talk loop off (NpcBeats, as a beat starts on top of it).</summary>
    public void StopTalkLoop()
    {
        if (talkingSet) SetTalking(false);
    }

    /// <summary>A laugh (NpcBeats): standing anywhere, seated only where there is no table in front. False without the clips.</summary>
    public bool Laugh()
    {
        if (beats == null || !beats.PlayLaugh()) return false;
        beat = Beat.Body;
        beatUntil = Time.time + beats.Remaining;
        NpcAttentionDirector.Count(Beat.Body);
        return true;
    }

    /// <summary>A friendly hand gesture while standing (NpcBeats). False without the clips.</summary>
    public bool Friendly()
    {
        if (beats == null || !beats.PlayFriendly()) return false;
        beat = Beat.Body;
        beatUntil = Time.time + beats.Remaining;
        NpcAttentionDirector.Count(Beat.Body);
        return true;
    }

    public void Nod(float amplitude = 8f, int count = 1)
    {
        if (lookAt != null) lookAt.Nod(amplitude * Random.Range(.8f, 1.2f), count, Random.Range(.45f, .65f));
    }

    /// <summary>Free for something the director wants (a returned glance, a chat, a look at the door).</summary>
    public bool Available(bool allowMidBeat = false)
    {
        if (!isActiveAndEnabled || !ambient || brainFocus || InChat) return false;
        if (situation != Situation.Seated && situation != Situation.StandingWait && situation != Situation.Queue) return false;
        if (seating != null && seating.Busy && !seating.IsSeated) return false;   // stepping to or from a chair
        if (!allowMidBeat && Time.time < beatUntil && beat != Beat.Posture && beat != Beat.Still) return false;
        return true;
    }

    public bool IsWalkingAbout => situation == Situation.Walking || situation == Situation.Leaving;

    /// <summary>Whether <paramref name="point"/> is in front of this person (head reach plus a margin).</summary>
    public bool CanSee(Vector3 point, float maxAngle = 95f)
    {
        Vector3 to = point - transform.position;
        to.y = 0f;
        return to.sqrMagnitude > 1e-4f && Vector3.Angle(transform.forward, to) <= maxAngle;
    }

    // ------------------------------------------------------------ each frame

    private void Update()
    {
        if (talkingSet && talkUntil > 0f && Time.time >= talkUntil) SetTalking(false);
        if (!ambient || Profile == null && library == null) return;
        if (InChat) return;   // the director runs the conversation

        switch (situation)
        {
            case Situation.Walking:
            case Situation.Leaving:
                PassingGlances();
                break;
            case Situation.Ordering:
                OrderingGestures();
                break;
            case Situation.Queue:
            case Situation.StandingWait:
            case Situation.Seated:
                if (!brainFocus) NoticePassers();
                IdleBeats();
                break;
        }
    }

    private void LateUpdate()
    {
        if (lookAt == null) return;
        if (brainFocus)
        {
            if (brainTarget != null) lookAt.LookAt(brainTarget, brainOffset, brainWeight);
            else lookAt.LookAt(brainPoint, brainWeight);
            return;
        }
        if (Time.time >= glanceFrom && Time.time < glanceUntil)
        {
            if (glanceTarget != null) lookAt.LookAt(glanceTarget, glanceOffset, glanceWeight);
            else lookAt.LookAt(glancePoint, glanceWeight);
            return;
        }
        lookAt.Clear();
    }

    // ------------------------------------------------------------ idle beats (seated, waiting, queueing)

    private float FirstGap() => Random.Range(2f, 6f) / Mathf.Max(.4f, Profile != null ? Profile.idleFrequency : 1f);

    private float Gap()
    {
        float f = Profile != null ? Profile.idleFrequency : 1f;
        float baseGap = situation == Situation.Queue ? Random.Range(4f, 10f) : Random.Range(5f, 14f);
        return baseGap / Mathf.Max(.4f, f);
    }

    private float Dur(float min, float max) => Random.Range(min, max) * (Profile != null ? Profile.idleDuration : 1f);

    private void IdleBeats()
    {
        if (Time.time < beatUntil) return;
        if (beat != Beat.None && beat != Beat.Still)
        {
            // The beat just ended: quiet again for a while.
            beat = Beat.Still;
            nextBeatAt = Time.time + Gap();
            return;
        }
        if (Time.time < nextBeatAt) return;
        if (brainFocus) { nextBeatAt = Time.time + 2f; return; }   // Ace has their attention; try later
        PickBeat();
    }

    private void PickBeat()
    {
        float look = Profile != null ? Profile.lookTendency : .5f;
        float gesture = Profile != null ? Profile.gestureLikelihood : .4f;
        float shy = Profile != null ? Profile.shyness : 0f;
        bool seated = situation == Situation.Seated;
        bool queue = situation == Situation.Queue;

        // Weighted choice among what fits the situation.
        float wPosture = seated ? 30f : 12f;
        float wAround = queue ? 20f : 22f;
        float wCounter = queue ? 0f : 12f;
        float wMenu = queue ? 26f : 0f;
        float wPlayer = (queue ? 26f : 12f) * (.4f + look);
        float wNeighbour = 14f * (1f - shy * .7f) * (.5f + look);
        float wGesture = seated ? 9f * gesture : 0f;
        // A whole-body beat (NpcBeats): an idle clip, or frustration when patience is low.
        float wBody = beats != null && beats.Ready ? (seated ? 18f : 22f) * BodyUrge() : 0f;
        // Their own screen (a laptop patron): most of their looks go there, as a working person's do.
        float wProp = seated && Prop != null ? 60f : 0f;
        // Their own repair on the bench (14 Oct 2026, NPC wave 2; "it seems robotic"): 45 seated, 30 standing, against a
        // pool of about 100-150, so roughly a third of their looks, 3-7 s each, as the laptop's are. Only where they can
        // see it (LookPointBeat): someone with their back to the bench doesn't crane round.
        float wRepair = Watching != null && (seated || situation == Situation.StandingWait) ? (seated ? 45f : 30f) : 0f;
        float wStill = 10f;
        float total = wPosture + wAround + wCounter + wMenu + wPlayer + wNeighbour + wGesture + wBody + wProp + wRepair + wStill;
        float r = Random.value * total;
        bool done;
        if ((r -= wRepair) <= 0f) done = LookPointBeat(Watching != null ? Watching.position + Vector3.up * .05f : (Vector3?)null, Beat.LookRepair, 3f, 7f, .9f);
        else if ((r -= wProp) <= 0f) done = LookPointBeat(Prop != null ? Prop.position + Vector3.up * .08f : (Vector3?)null, Beat.LookLaptop, 3f, 7f, .9f);
        else if ((r -= wBody) <= 0f) done = BodyBeat();
        else if ((r -= wPosture) <= 0f) done = PostureBeat(seated);
        else if ((r -= wAround) <= 0f) done = LookAroundBeat();
        else if ((r -= wCounter) <= 0f) done = LookPointBeat(NpcAttentionDirector.CounterPoint, Beat.LookCounter, 1.4f, 3f, .8f);
        else if ((r -= wMenu) <= 0f)
        {
            done = LookPointBeat(NpcAttentionDirector.MenuPoint, Beat.LookMenu, 2f, 4.5f, .85f);
            // Reading the menu board, sometimes with a hand to the chin (NpcBeats).
            if (done && beats != null && Random.value < .35f && beats.TryThinking())
                beatUntil = glanceUntil = Mathf.Max(glanceUntil, Time.time + beats.Remaining);
        }
        else if ((r -= wPlayer) <= 0f) done = LookPlayerBeat(queue);
        else if ((r -= wNeighbour) <= 0f) done = LookNeighbourBeat();
        else if ((r -= wGesture) <= 0f) done = seated && Gesture(Dur(1.6f, 2.8f));
        else done = false;

        if (done) return;
        // Nothing fitted (nobody near, target behind): stay still a little longer.
        beat = Beat.Still;
        NpcAttentionDirector.Count(Beat.Still);
        nextBeatAt = Time.time + Gap() * .6f;
    }

    // Low patience shows more often in the body; a calm person mostly stays still.
    private float BodyUrge()
    {
        switch (beats.CurrentMood())
        {
            case NpcBeats.Mood.Frustrated: return 1.6f;
            case NpcBeats.Mood.Furious: return 2f;
            default: return 1f;
        }
    }

    private bool BodyBeat()
    {
        if (beats == null || !beats.TryIdle(situation)) return false;
        beat = Beat.Body;
        beatUntil = Time.time + beats.Remaining;
        NpcAttentionDirector.Count(Beat.Body);
        return true;
    }

    private bool PostureBeat(bool seated)
    {
        if (posture == null) return false;
        beat = Beat.Posture;
        beatUntil = Time.time + .5f;
        NpcAttentionDirector.Count(Beat.Posture);
        if (postureHeld && Random.value < .45f)
        {
            posture.Relax(Random.Range(.8f, 1.6f));
            postureHeld = false;
            return true;
        }
        float lean = seated ? Random.Range(-3.5f, 4.5f) : Random.Range(-1.5f, 2f);
        float twist = Random.Range(-4f, 4f);
        float tilt = seated ? Random.Range(-3f, 3f) : Random.Range(-2.5f, 2.5f);
        // A rarer, bigger beat: sitting back (a small stretch) or leaning in on the elbows.
        if (seated && Random.value < .2f) lean = Random.value < .5f ? -6f : 6f;
        posture.Shift(lean, twist, tilt, Random.Range(.7f, 1.5f));
        postureHeld = true;
        return true;
    }

    private bool LookAroundBeat()
    {
        // Somewhere in the room, off to one side: a window, a table, the door.
        float yaw = Random.Range(-70f, 70f) * (Random.value < .5f ? 1f : -1f);
        Vector3 dir = Quaternion.Euler(0f, yaw, 0f) * transform.forward;
        Vector3 point = EyePoint + dir * Random.Range(3f, 7f) + Vector3.up * Random.Range(-.4f, .2f);
        Glance(point, Dur(1.4f, 3.2f), Random.Range(.55f, .85f), 0f, Beat.LookAround);
        return true;
    }

    private bool LookPointBeat(Vector3? point, Beat kind, float min, float max, float weight)
    {
        if (!point.HasValue || !CanSee(point.Value, 100f)) return false;
        Glance(point.Value, Dur(min, max), weight, 0f, kind);
        return true;
    }

    private bool LookPlayerBeat(bool queue)
    {
        Transform ace = NpcAttentionDirector.Player;
        if (ace == null) return false;
        Vector3 to = ace.position - transform.position;
        to.y = 0f;
        float range = queue ? 6f : 8f;
        if (to.magnitude > range || !CanSee(ace.position, 105f)) return false;
        if (Time.time - lastPlayerGlanceAt < 6f) return false;
        lastPlayerGlanceAt = Time.time;
        Glance(ace, Vector3.up * aceEyeOffset, Dur(1.4f, 3f), queue ? .9f : .8f, 0f, Beat.LookPlayer);
        return true;
    }

    private bool LookNeighbourBeat()
    {
        NpcSocial other = NpcAttentionDirector.Nearest(this, 4.5f, 95f, false);
        if (other == null) return false;
        float delay = Profile != null ? Profile.reactionDelay * .5f : 0f;
        Glance(other.HeadTransform != null ? other.HeadTransform : other.transform, other.HeadTransform != null ? Vector3.zero : Vector3.up * 1.55f,
            Dur(1.2f, 2.4f), .75f, delay, Beat.LookNeighbour);
        NpcAttentionDirector.NoticedNeighbour(this, other);
        return true;
    }

    // Someone walking past a person who is sitting or standing: a brief look. Ace passing close counts first
    // (12 Oct 2026: he is the one person everyone in the café has an eye on), with his own cooldown.
    private void NoticePassers()
    {
        if (Time.time < nextPasserScanAt || Time.time < beatUntil) return;
        nextPasserScanAt = Time.time + .7f;
        float look = Profile != null ? Profile.lookTendency : .5f;
        if (NoticeAcePassing(look)) return;
        if (Time.time - lastPasserGlanceAt < 7f) return;
        NpcSocial passer = NpcAttentionDirector.NearestWalker(this, 2.8f, 90f);
        if (passer == null || passer.transform == lastPasser && Time.time - lastPasserGlanceAt < 15f) return;
        if (Random.value > look * .5f) { lastPasserGlanceAt = Time.time - 5f; return; }   // not this one; look again soon
        lastPasser = passer.transform;
        lastPasserGlanceAt = Time.time;
        float delay = Profile != null ? Profile.reactionDelay : .2f;
        Glance(passer.HeadTransform != null ? passer.HeadTransform : passer.transform, passer.HeadTransform != null ? Vector3.zero : Vector3.up * 1.55f,
            Dur(1f, 1.9f), .7f, delay, Beat.LookPasser);
    }

    // Ace walking past within arm's reach or two: a look as he goes by, most of the time, every nine seconds at most.
    private bool NoticeAcePassing(float look)
    {
        if (Time.time - lastAceGlanceAt < 9f) return false;
        Transform ace = NpcAttentionDirector.Player;
        if (ace == null || NpcAttentionDirector.PlayerSpeed < .5f) return false;
        Vector3 to = ace.position - transform.position;
        to.y = 0f;
        if (to.magnitude > 1.9f || !CanSee(ace.position, 105f)) return false;
        if (Random.value > .45f + look * .5f) { lastAceGlanceAt = Time.time - 5f; return false; }   // not this time; again soon
        lastAceGlanceAt = lastPlayerGlanceAt = Time.time;
        float delay = Profile != null ? Profile.reactionDelay * .6f : .1f;
        Glance(ace, Vector3.up * aceEyeOffset, Dur(.9f, 1.6f), .8f, delay, Beat.AceLook);
        return true;
    }

    // A walker glancing at someone they pass, or at Ace.
    private void PassingGlances()
    {
        if (Time.time < nextPasserScanAt) return;
        nextPasserScanAt = Time.time + .6f;
        if (Time.time < glanceUntil || brainFocus) return;
        if (Time.time - lastPasserGlanceAt < 8f) return;
        float look = Profile != null ? Profile.lookTendency : .5f;
        float shy = Profile != null ? Profile.shyness : 0f;
        Transform ace = NpcAttentionDirector.Player;
        if (ace != null && Time.time - lastPlayerGlanceAt > 12f)
        {
            Vector3 to = ace.position - transform.position;
            to.y = 0f;
            if (to.magnitude < 3f && CanSee(ace.position, 70f) && Random.value < look * .6f)
            {
                lastPlayerGlanceAt = lastPasserGlanceAt = Time.time;
                Glance(ace, Vector3.up * aceEyeOffset, Dur(.9f, 1.5f), .75f, 0f, Beat.PassingGlance);
                return;
            }
        }
        NpcSocial other = NpcAttentionDirector.Nearest(this, 2.6f, 70f, true);
        if (other == null || other.transform == lastPasser) return;
        if (Random.value > look * (1f - shy * .6f) * .5f) { lastPasserGlanceAt = Time.time - 6f; return; }
        lastPasser = other.transform;
        lastPasserGlanceAt = Time.time;
        Glance(other.HeadTransform != null ? other.HeadTransform : other.transform, other.HeadTransform != null ? Vector3.zero : Vector3.up * 1.55f,
            Dur(.9f, 1.4f), .7f, 0f, Beat.PassingGlance);
    }

    // At the counter, talking to Ace: the standing talk loop in short bursts.
    private void OrderingGestures()
    {
        if (Time.time < nextTalkAt) return;
        if (talkingSet) return;
        if (beats != null && beats.Playing) { nextTalkAt = Time.time + 1f; return; }   // a greeting or a reaction first
        float gesture = Profile != null ? Profile.gestureLikelihood : .4f;
        nextTalkAt = Time.time + Random.Range(4f, 8f);
        if (Time.time - situationSince < .4f) { nextTalkAt = Time.time + .4f; return; }
        if (Random.value < .35f + gesture * .5f) Gesture(Random.Range(1.8f, 3.2f));
    }

    // ------------------------------------------------------------ animator

    private void CheckAnimator()
    {
        if (animatorChecked) return;
        if (animator == null) animator = GetComponentInChildren<Animator>();
        if (animator == null || animator.runtimeAnimatorController == null || !animator.isInitialized) return;
        animatorChecked = true;
        hasTalking = HasParameter(TalkingHash);
        hasStandingTalk = animator.HasState(0, StandingTalkHash);
    }

    private bool HasParameter(int hash)
    {
        if (animator == null) return false;
        foreach (AnimatorControllerParameter p in animator.parameters) if (p.nameHash == hash) return true;
        return false;
    }

    private void SetTalking(bool on)
    {
        talkingSet = on;
        if (!on) talkUntil = -1f;
        if (animator != null && animator.isActiveAndEnabled && hasTalking) animator.SetBool(TalkingHash, on);
    }

    private void Start()
    {
        if (lookAt != null) head = lookAt.HeadBone;
        CheckAnimator();
        // A café person's profile from the moment they exist, not from the door (12 Oct 2026): the spawners set the
        // identity before Start, and the brains only roll a profile at Init, which comes after the walk in from the
        // street. Rolled here, the street walk already has their walk (a Rushed customer hurries in from the car park).
        // The brains keep whatever was rolled (they only roll when there is none).
        if (Profile == null && library != null)
        {
            CustomerIdentity identity = GetComponent<CustomerIdentity>();
            bool known = identity != null && (identity.IsRegular || identity.Archetype != null);   // set up by the spawner already
            if (known && GetComponent<CustomerBrain>() != null || GetComponent<PatronBrain>() != null) AssignProfile(identity);
        }
    }
}
