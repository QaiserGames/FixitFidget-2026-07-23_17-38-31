using System;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

// ---------------------------------------------------------------------------
// ACE'S BODY (29 Sept 2026: claude/break-ins-spec.md section 8, calls 1, 6 and d, and the Sidekick Ace)
//
// Ace's own body is a Synty Sidekick character: "Ace", made in the Sidekick Character Creator (for now
// Mansoor's placeholder from the free Starter Pack; everyday clothes come with Modern Civilians). It plays
// the free animation library's idle, walk and run (Quaternius, CC0), re-imported as Humanoid so they fit
// this body, and its face lives (AceFace: blinks and small glances). Fixit Fidget > Night > Ace's body 4
// sets it up. Where the Sidekick files or those clips are missing, Ace wears the stand-in body instead:
// look 11, the green jacket (POLYGON City's Character_Male_Jacket, one of the walk-ins' looks, which
// leaves their pool while Ace wears it so Ace never meets a double; with the Sidekick body it goes back).
// Day and night since Mansoor's call on 29 Sept (By Day below); with By Day off, only at night and in the
// café lab (Fixit Fidget > Night > Ace's body 2 - Try it in the café). By day the cups and hands Ace
// carries still sit where the capsule held them (a known rough edge).
//
// How the stand-in moves: the way every café person is drawn. A hidden café rig (Quaternius Beach, CC0)
// plays its idle, walk or run, and the city look copies the rig bone by bone (PolygonNpcVisual). The
// Sidekick body plays its Humanoid clips on its own Animator. Either way the three clips are blended by
// how fast Ace really moves, each played at the rate that keeps its feet planted, with one stride phase
// shared by the walk and the run. The body stands on the floor under Ace (a ray down from the capsule's
// middle) and turns to face where Ace is going; it keeps that heading when Ace stops.
//
// Turning round (5 Oct 2026, Mansoor's report "he runs in a diagonal animation when I move the stick from up
// to down", and his call): the capsule reverses in a single frame, so the body used to swing round at a flat
// 720°/s with the run still playing, and for about 0.15 s after a quick flick Ace ran side-on. Now the body
// turns faster the further it has left to turn (Quick Turn: a full about-face in about 0.13 s, small steering
// as before), and while it is still well round (Pivot Angles) the legs leave the run for a quick step (Pivot
// Gait), so Ace never runs sideways. The capsule, and so the controls, are unchanged. Fixit Fidget > Night >
// Ace's body 6 measures it (AceTurnCheck), before and after.
//
// Sneaking (break-ins chunk B, 30 Sept): as Ace crouches (PlayerMovement.Crouch), the Sidekick body blends
// into the library's crouch clips (Crouch_Idle_Loop and Crouch_Fwd_Loop, Humanoid), the crouch walk at the
// rate that keeps its feet planted. Fixit Fidget > Night > Ace's body 5 fits them. The stand-in has no
// crouch clips, so it sneaks upright, just slowly.
//
// Only what you see changes. The collider is still the 1.0 m capsule (call 1), so the body stops
// about a third of a metre short of walls; walking, interacting and the cameras are untouched. The
// capsule's own mesh hides while the body is drawn; in first person and at a station the body hides,
// as the capsule does. Without the purchased art (a fresh clone of the public repository, which never
// has Synty files) or the clips, nothing changes: Ace stays the capsule.
//
// Close-ups (6 Oct 2026): a conversation at the counter, an item in hand and the counter's repair view are
// seen from where Ace stands, so the body hides in them too, and stays hidden while the camera pulls back
// out of one until it is a few metres off (Clear Of Camera). Since the body came (29 Sept), the
// conversation's camera behind the counter had been looking through the back of Ace's shirt.
//
// Over his shoulder (12 Oct 2026): a conversation begun from the overhead view is now seen from just behind Ace's shoulder
// (ConversationController, Skyrim's way), so the body stays drawn through it, turned to face them (FaceToward), and stays
// drawn as the view rises back. In first person the conversation is seen from his eyes, and the body hides as ever.
// ---------------------------------------------------------------------------
[DisallowMultipleComponent, DefaultExecutionOrder(120)]
public sealed class AceBody : MonoBehaviour
{
    /// <summary>Set by the editor for one Play session: wear the body by day too (the café lab).</summary>
    public const string LabKey = "FixitFidget.AceBody.CafeLab";

    [Header("Ace's own body, a Sidekick character: set by Fixit Fidget > Night > Ace's body 4")]
    [Tooltip("Ace, exported by the Sidekick Character Creator (Export Character as FBX: a Humanoid prefab). Missing: the stand-in body below.")]
    public GameObject sidekick;
    [Tooltip("Humanoid copies of the animation library's idle, walk and run (Assets/ThirdParty/Quaternius_UAL/Humanoid).")]
    public AnimationClip sidekickIdle, sidekickWalk, sidekickRun;
    [Tooltip("The Sidekick body's size (1 = as exported). The set-up step matches the café people's height.")]
    [Min(.1f)] public float sidekickScale = 1f;
    [Tooltip("Each clip's natural ground speed on the Sidekick body at scale 1, m/s: how fast its stance foot slides back.")]
    [Min(.1f)] public float sidekickWalkSpeed = 1.3f, sidekickRunSpeed = 3.5f;
    [Tooltip("Where in each clip (0-1) the left foot is furthest forward, so the walk and the run keep step while they blend.")]
    [Range(0f, 1f)] public float sidekickWalkLeftForward, sidekickRunLeftForward;
    [Tooltip("The Sidekick body's height standing, metres, as measured by the set-up step (for the reports).")]
    [Min(0f)] public float sidekickHeight;
    [Tooltip("Humanoid foot IK: the feet go where the clips put them (less sliding once the clips are fitted to this body).")]
    public bool sidekickFootIK = true;
    [Tooltip("The face lives: blinks and small glances (AceFace). Off: the eyes stay open and still; the jaw is held shut either way.")]
    public bool sidekickFace = true;
    [Tooltip("Bones of the Sidekick body brought to no size as it is put on. Each carries one piece the Character Creator hung on his outfit and nothing of the body itself, so the piece is gone and the exported character stays as he made it. hipAttachBack is the blade across the back of his hips (a café's owner wears no sword). His two hip pouches (hipAttach_l, hipAttach_r) stay. Empty: he wears everything.")]
    public string[] sidekickLeftOff = { "hipAttachBack" };

    [Header("Sneaking, the crouch (break-ins chunk B): set by Fixit Fidget > Night > Ace's body 5")]
    [Tooltip("Humanoid crouch clips for the Sidekick body: crouched and still, and walking crouched (Crouch_Idle_Loop, Crouch_Fwd_Loop from the Humanoid copy). Missing: sneaking is slow but upright.")]
    public AnimationClip sidekickCrouchIdle, sidekickCrouchWalk;
    [Tooltip("The crouch walk's natural ground speed on the Sidekick body at scale 1, m/s.")]
    [Min(.1f)] public float sidekickCrouchSpeed = 1f;
    [Tooltip("Where in the crouch walk (0-1) the left foot is furthest forward.")]
    [Range(0f, 1f)] public float sidekickCrouchLeftForward;
    [Tooltip("The Sidekick body's height crouched, metres, as measured by the set-up step. Grace's eyes aim at it (chunk C).")]
    [Min(0f)] public float sidekickCrouchHeight;

    [Header("The stand-in body (look 11), also the fallback: set by Fixit Fidget > Night > Ace's body 1")]
    [Tooltip("The city look (a prefab in Assets/Art/CityNeighbors/Prefabs). Missing, with no Sidekick body: Ace stays the capsule.")]
    public GameObject look;
    [Tooltip("The café rig the look copies (Assets/ThirdParty/Quaternius_ModularMen/Beach.fbx).")]
    public GameObject rig;
    [Tooltip("The rig's size. The café's people are 1.1.")]
    [Min(.1f)] public float rigScale = 1.1f;
    public AnimationClip idleClip, walkClip, runClip;
    [Tooltip("Each clip's natural ground speed on the rig at scale 1, m/s: how fast its stance foot slides back.")]
    [Min(.1f)] public float walkClipSpeed = 1.32f, runClipSpeed = 3.08f;
    [Tooltip("Where in each clip (0-1) the left foot is furthest forward, so the walk and the run keep step while they blend.")]
    [Range(0f, 1f)] public float walkLeftForward, runLeftForward = .38f;
    [Tooltip("The body's height standing, metres, as measured by the set-up step (for the reports).")]
    [Min(0f)] public float standingHeight;

    [Header("When")]
    [Tooltip("Wear the body by day too (the café). Off: only at night, and by day in the café lab.")]
    public bool byDay = true;

    [Header("Feel")]
    [Tooltip("Degrees a second the body turns toward where Ace is going, at least (Quick Turn makes big turns faster).")]
    [Range(90f, 1440f)] public float turnSpeed = 720f;
    [Tooltip("The further the body has left to turn, the faster it turns: each second it closes this many times the gap " +
             "(20: half of it in 0.035 s), never slower than Turn Speed. So a full about-face takes about 0.13 s, and small " +
             "steering stays at Turn Speed. 0: always Turn Speed (before 5 Oct 2026).")]
    [Range(0f, 40f)] public float quickTurn = 20f;
    [Tooltip("While the body swings round, the legs leave the run for a quick step, so Ace never runs sideways. Off: the run " +
             "plays through the swing (before 5 Oct 2026).")]
    public bool pivotStep = true;
    [Tooltip("Degrees between where the body faces and where Ace is going: past the first the legs start leaving the run, " +
             "past the second they only step. (25, 55): the run never shows more than about 36° off.")]
    public Vector2 pivotAngles = new Vector2(25f, 55f);
    [Tooltip("How fast the legs go while they step round, m/s: a brisk walk, under where the run starts (Run Blend).")]
    [Min(0f)] public float pivotGait = 1.2f;
    [Tooltip("Seconds over which the gait follows Ace's speed (idle, walk, run).")]
    [Range(.02f, .5f)] public float gaitSmoothing = .08f;
    [Tooltip("Speeds, m/s: from standing to walking.")]
    public Vector2 walkBlend = new Vector2(.15f, .6f);
    [Tooltip("Speeds, m/s: from walking to running.")]
    public Vector2 runBlend = new Vector2(2.2f, 3.4f);
    [Tooltip("Speeds, m/s: crouched, from still to walking.")]
    public Vector2 crouchBlend = new Vector2(.1f, .45f);
    [Tooltip("Seconds the feet take to follow the floor's height (a step up, the stairs).")]
    [Range(0f, .3f)] public float feetSmoothing = .05f;

    /// <summary>The body is on (by day and night, or as By Day says).</summary>
    public bool Worn { get; private set; }
    /// <summary>The body is on and drawn (not first person, not at a station, not in a close-up).</summary>
    public bool Drawn { get; private set; }
    /// <summary>The body on is the Sidekick Ace (else the stand-in, look 11).</summary>
    public bool WearsSidekick { get; private set; }
    /// <summary>Ace's horizontal speed as the gait sees it, m/s (smoothed).</summary>
    public float Speed => speed;
    /// <summary>How much of each standing clip is showing: idle, walk, run (they add up to 1 standing, less as Ace crouches).</summary>
    public Vector3 Gait => new Vector3(wIdle, wWalk, wRun);
    /// <summary>How much of the crouch clips is showing: crouched and still, crouch walking (they add up to how crouched Ace is).</summary>
    public Vector2 CrouchGait => new Vector2(wCrouchIdle, wCrouchWalk);
    /// <summary>The body on can crouch (the Sidekick body with its crouch clips; the stand-in can't).</summary>
    public bool CanCrouch => crouchIdleNow != null && crouchWalkNow != null;
    /// <summary>The crouch walk's playback rate right now (1 = as made).</summary>
    public float CrouchRate { get; private set; } = 1f;
    /// <summary>The body's height crouched, metres (measured by the set-up step; else about two thirds of standing).</summary>
    public float CrouchedHeight => WearsSidekick && sidekickCrouchHeight > .3f ? sidekickCrouchHeight : Height * .66f;
    /// <summary>The run clip's playback rate right now (1 = as made).</summary>
    public float RunRate { get; private set; } = 1f;
    /// <summary>While Ace moves: degrees between where the body faces and where Ace is going (0 standing).</summary>
    public float FacingError { get; private set; }
    /// <summary>How far the legs have left the run to step round while the body swings (0-1; see Pivot Angles).</summary>
    public float Pivot { get; private set; }
    /// <summary>The speed the legs move at, m/s: Speed, held down to Pivot Gait while the body swings round.</summary>
    public float GaitSpeed { get; private set; }
    /// <summary>The way the body faces, degrees (world yaw; the rig root's).</summary>
    public float BodyYaw => bodyYaw;
    /// <summary>Where the walk and the run are in their shared stride (0-1), for checks.</summary>
    public float StridePhase => phase;
    /// <summary>The floor was found under Ace this frame (else the feet are put at the capsule's bottom).</summary>
    public bool OnFloor { get; private set; }
    /// <summary>The body's height standing, metres (measured when it is put on).</summary>
    public float Height { get; private set; }
    /// <summary>The stand-in look's name (look 11).</summary>
    public string LookName => look != null ? look.name : "";
    /// <summary>Which body is on, for the reports: the Sidekick's name, or the stand-in look's.</summary>
    public string BodyName => WearsSidekick && sidekick != null ? sidekick.name + " (Sidekick)" : LookName;
    public Transform RigRoot => rigRoot;
    /// <summary>The stand-in's city look while the stand-in is on (null with the Sidekick body).</summary>
    public PolygonNpcVisual Visual => visual;
    /// <summary>The Sidekick face while the Sidekick body is on.</summary>
    public AceFace Face => face;

    static bool labRequest;
    CafeViewMode view;
    CharacterController capsule;
    PlayerMovement movement;
    Transform rigRoot;
    PolygonNpcVisual visual;
    Renderer[] ownRenderers;
    AceFace face;
    PlayableGraph graph;
    AnimationMixerPlayable mixer;
    AnimationClipPlayable idle, walk, run, crouchIdle, crouchWalk;
    GameObject drawnInstance;
    bool drawnSet, sidekickFailed, standInFailed;
    // The clips of the body that's on, and their numbers (no crouch clips on the stand-in).
    AnimationClip idleNow, walkNow, runNow, crouchIdleNow, crouchWalkNow;
    float walkSpeedNow, runSpeedNow, walkLeftNow, runLeftNow, crouchSpeedNow, crouchLeftNow;
    Vector3 lastPosition;
    float speed, wIdle = 1f, wWalk, wRun, wCrouchIdle, wCrouchWalk, idleTime, phase, crouchIdleTime, crouchPhase, bodyYaw, feetY, feetVelocity;
    bool placed;
    // A scene turns Ace, standing still, to face whoever speaks (FaceToward); walking off cancels it.
    float faceYaw;
    bool facing;

    /// <summary>
    /// While Ace stands still, turn the body to face <paramref name="point"/> (the man at the bins, as a scene begins);
    /// with <paramref name="snap"/>, at once. Ace walking off cancels it; in first person the view decides, as ever.
    /// </summary>
    public void FaceToward(Vector3 point, bool snap = false)
    {
        Vector3 d = point - transform.position;
        d.y = 0f;
        if (d.sqrMagnitude < .01f) return;
        faceYaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
        facing = !snap;
        // At once (Ace put somewhere behind a fade: through a door).
        if (snap) bodyYaw = faceYaw;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ReadLabRequest()
    {
        labRequest = false;
#if UNITY_EDITOR
        if (PlayerPrefs.GetInt(LabKey, 0) == 1)
        {
            labRequest = true;
            PlayerPrefs.DeleteKey(LabKey);
            PlayerPrefs.Save();
        }
#endif
    }

    void Awake()
    {
        view = GetComponent<CafeViewMode>();
        capsule = GetComponent<CharacterController>();
        movement = GetComponent<PlayerMovement>();
    }

    // Look 11 leaves the walk-ins' pool while Ace wears it, by day too; with the Sidekick body it stays theirs.
    void OnEnable()
    {
        if (!SidekickReady) Reserve();
    }

    void OnDisable()
    {
        CustomerProfile.ReleaseStandInLook(this);
        TakeOff();
    }

    void OnDestroy() => TakeOff();

    void Reserve()
    {
        if (look != null) CustomerProfile.ReserveStandInLook(this, look.name);
    }

    bool SidekickReady => !sidekickFailed && sidekick != null && sidekickIdle != null && sidekickWalk != null && sidekickRun != null;
    bool StandInReady => !standInFailed && look != null && rig != null && idleClip != null && walkClip != null && runClip != null;

    bool Wanted
    {
        get
        {
            if (!Application.isPlaying || !SidekickReady && !StandInReady) return false;
            NightWalk night = NightWalk.Instance;
            return byDay || night != null && night.Active || labRequest && CafeLab.Active;
        }
    }

    void Update()
    {
        bool wanted = Wanted;
        if (wanted && !Worn) PutOn();
        else if (!wanted && Worn) TakeOff();
        if (Worn) Animate(Time.deltaTime);
    }

    void LateUpdate()
    {
        if (!Worn) return;
        Place(Time.deltaTime);
        ApplyLook(Time.deltaTime);   // 16 Nov 2026 (FX6): a look and a start, over the clips and before a hold
        posedFrame = Time.frameCount;
        if (holdAsked == Time.frameCount) ApplyHold();
        Draw(Shown());
    }

    // ------------------------------------------------------------------ a hold (the barrow's grips, 14 Nov 2026)
    //
    // The cart's morning opens with Ace pushing his barrow to its pitch (storyboard 1, frame 1; the build list: "Ace's hands
    // on the handles"). There is no pushing clip, so the arms are posed over the walk: each frame it is asked for, once the
    // clips have posed the body and the body stands where Ace is, each arm is bent at its elbow so the fist closes on its
    // place, the hand following the forearm. The Sidekick body on its own Humanoid arm bones; the stand-in through its city
    // look's reach (PolygonNpcVisual.ReachHand, the one a guest's sip uses). It lapses the frame it is not asked for.

    Transform[] armBones;   // the Sidekick's: upper arm, forearm, hand; left then right (null on the stand-in)
    readonly float[] palm = new float[2];
    readonly Vector3[] holdGoal = new Vector3[2];
    float holdWeight;
    int holdAsked = -1, posedFrame = -1;

    /// <summary>For the checks: how far each fist's middle was from its place when a hold was last applied on the Sidekick
    /// body, metres (-1: never).</summary>
    public float HoldGapLeft { get; private set; } = -1f;
    public float HoldGapRight { get; private set; } = -1f;
    /// <summary>For the checks: the Sidekick body's shoulder height over its feet and its reach from the shoulder to the
    /// fist's middle, metres, as it was put on (0: the stand-in, or no arm bones).</summary>
    public float ShoulderHeight { get; private set; }
    public float ArmReach { get; private set; }
    /// <summary>For the checks: frames a hold has been applied since the body was put on.</summary>
    public int HoldFrames { get; private set; }

    /// <summary>
    /// For this frame: both fists close on two places in the world (the left hand's, the right's), by
    /// <paramref name="weight"/> (0-1). Ask every frame the hold lasts, from Update or LateUpdate, in any order with this
    /// body's own.
    /// </summary>
    public void HoldWith(Vector3 left, Vector3 right, float weight)
    {
        holdGoal[0] = left;
        holdGoal[1] = right;
        holdWeight = Mathf.Clamp01(weight);
        holdAsked = Time.frameCount;
        if (posedFrame == Time.frameCount) ApplyHold();   // asked after this frame's pose was placed: now
    }

    void ApplyHold()
    {
        holdAsked = -1;
        if (holdWeight <= 0f || rigRoot == null) return;
        HoldFrames++;
        if (!WearsSidekick)
        {
            // The city look is asked for its wrist: a palm short of the place (the arm hangs to a barrow's grip).
            if (visual == null) return;
            for (int side = 0; side < 2; side++) visual.ReachHand(side == 0, holdGoal[side] + Vector3.up * .08f, holdWeight);
            return;
        }
        if (armBones == null) return;
        for (int side = 0; side < 2; side++)
        {
            Transform upper = armBones[side * 3], lower = armBones[side * 3 + 1], hand = armBones[side * 3 + 2];
            if (upper == null || lower == null || hand == null) continue;
            // The fist's middle is a palm past the wrist, along the forearm: the wrist stops that far short of the place.
            // Where "along the forearm" points is known only once the arm is bent, so it is bent twice: first as if the
            // forearm lay on the line from the shoulder, then with the wrist moved by what the fist missed by.
            Vector3 walked = hand.position;
            Vector3 back = upper.position - holdGoal[side];
            Vector3 wrist = holdGoal[side] + (back.sqrMagnitude > 1e-6f ? back.normalized : Vector3.up) * palm[side];
            // An elbow bends one way: behind the line from shoulder to hand, and a little out from the body (never kept
            // where the walk's swing has it: swung forward, that is an arm bent backwards).
            Vector3 elbowSide = -rigRoot.forward + rigRoot.right * (side == 0 ? -.35f : .35f);
            Vector3 fist = hand.position;
            for (int pass = 0; pass < 2; pass++)
            {
                BendArm(upper, lower, hand, Vector3.Lerp(walked, wrist, holdWeight), elbowSide);
                Vector3 along = hand.position - lower.position;
                fist = hand.position + (along.sqrMagnitude > 1e-8f ? along.normalized : Vector3.down) * palm[side];
                if (pass == 0 && holdWeight >= 1f) wrist += holdGoal[side] - fist;
            }
            float gap = Vector3.Distance(fist, holdGoal[side]);
            if (side == 0) HoldGapLeft = gap; else HoldGapRight = gap;
        }
    }

    // Two bones and a hand: the upper arm and the forearm turned so the wrist is at a place (or as near as the arm is long),
    // the elbow on the side asked for.
    static void BendArm(Transform upper, Transform lower, Transform hand, Vector3 wristGoal, Vector3 elbowSide)
    {
        Vector3 a = upper.position, b = lower.position, c = hand.position;
        float l1 = Vector3.Distance(a, b), l2 = Vector3.Distance(b, c);
        if (l1 < 1e-5f || l2 < 1e-5f) return;
        Vector3 toGoal = wristGoal - a;
        if (toGoal.sqrMagnitude < 1e-10f) return;
        float d = Mathf.Clamp(toGoal.magnitude, Mathf.Abs(l1 - l2) + 1e-4f, l1 + l2 - 1e-4f);
        Vector3 n = toGoal.normalized;
        Vector3 bend = elbowSide - Vector3.Dot(elbowSide, n) * n;
        if (bend.sqrMagnitude < 1e-8f) bend = (b - a) - Vector3.Dot(b - a, n) * n;
        if (bend.sqrMagnitude < 1e-8f) return;
        bend.Normalize();
        float x = (l1 * l1 - l2 * l2 + d * d) / (2f * d);
        float h = Mathf.Sqrt(Mathf.Max(0f, l1 * l1 - x * x));
        Vector3 elbow = a + n * x + bend * h;
        upper.rotation = Quaternion.FromToRotation(b - a, elbow - a) * upper.rotation;
        lower.rotation = Quaternion.FromToRotation(hand.position - lower.position, a + n * d - lower.position) * lower.rotation;
    }

    // The Sidekick's arms, by the Humanoid's own names for them, and how far past each wrist a fist's middle is.
    void BindArms(Animator animator)
    {
        armBones = new Transform[6];
        HumanBodyBones[] names =
        {
            HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftLowerArm, HumanBodyBones.LeftHand,
            HumanBodyBones.RightUpperArm, HumanBodyBones.RightLowerArm, HumanBodyBones.RightHand,
        };
        for (int i = 0; i < names.Length; i++) armBones[i] = animator.GetBoneTransform(names[i]);
        for (int side = 0; side < 2; side++)
        {
            Transform hand = armBones[side * 3 + 2];
            Transform knuckle = animator.GetBoneTransform(side == 0 ? HumanBodyBones.LeftMiddleProximal : HumanBodyBones.RightMiddleProximal);
            // Where the fingers begin (the middle finger's knuckle); with no finger bones, a hand's breadth.
            palm[side] = hand != null && knuckle != null ? Vector3.Distance(hand.position, knuckle.position) : .09f * rigRoot.lossyScale.y;
        }
        ShoulderHeight = ArmReach = 0f;
        if (armBones[0] == null || armBones[1] == null || armBones[2] == null) return;
        ShoulderHeight = armBones[0].position.y - rigRoot.position.y;
        ArmReach = Vector3.Distance(armBones[0].position, armBones[1].position) + Vector3.Distance(armBones[1].position, armBones[2].position) + palm[0];
    }

    // ------------------------------------------------------------------ a look and a start (16 Nov 2026, FX6)
    //
    // The scare's photos (his Mac, 16 Nov) had Ace stand as he was while a light came on up her stairs and she came down: the
    // audit's "no reaction" (FX6: "the night's scare is two lines of text ... with no light, no sound in the picture and no
    // reaction"). Now at the creak his shoulders jump and his head turns to the sound; it follows her while she's up and comes back
    // when her lights go off (GraceAtHome asks, every night: on later nights it is the tell that isn't the light). The body only,
    // posed after the clips as a hold is: the chest, the neck and the head turned toward a point (at most LookYawMost either side
    // of where he faces, LookUpMost up, LookDownMost down), and a start: the shoulders up and the chest back for a moment. His legs,
    // his capsule and his controls never change, and it shows only where the body is drawn (never in first person). The Sidekick
    // body only (its Humanoid bones); the stand-in, the fallback, keeps its clips.

    const float LookYawMost = 70f, LookUpMost = 40f, LookDownMost = 30f;   // degrees
    const float LookInSeconds = .15f, LookOutSeconds = .6f;               // a turn to a sound is quick, the turn back is not
    const float LookChestShare = .2f, LookNeckShare = .3f;                  // of the turn; the head takes the rest
    const float StartRise = .08f, StartHold = .1f, StartFall = .45f;        // seconds
    const float StartShoulders = 11f, StartChestBack = 6f;                  // degrees, at the start's height

    Transform chestBone, neckBone, headBone, leftShoulderBone, rightShoulderBone, leftUpperArmBone, rightUpperArmBone;
    Vector3 headForwardLocal = Vector3.forward;   // where the face looks, in the head bone's own space (as the body was put on)
    Vector3 lookPoint;
    float lookAsked, lookWeight, startedAt = -100f;
    int lookAskedFrame = -10;

    /// <summary>
    /// For this frame: the head (the neck and the chest a little with it) turns toward <paramref name="point"/> by
    /// <paramref name="weight"/> (0-1), eased in quickly and out slowly. Ask every frame the look lasts; it lapses the frame it isn't.
    /// </summary>
    public void LookToward(Vector3 point, float weight = 1f)
    {
        lookPoint = point;
        lookAsked = Mathf.Clamp01(weight);
        lookAskedFrame = Time.frameCount;
    }

    /// <summary>A start: the shoulders jump and the chest goes back for a moment (StartRise + StartHold + StartFall).</summary>
    public void Flinch()
    {
        startedAt = Time.time;
        Starts++;
    }

    /// <summary>For the checks: how much of a look is on now (0-1), and how many starts there have been.</summary>
    public float LookWeight => lookWeight;
    public int Starts { get; private set; }
    /// <summary>For the checks: how far a start is through its height now (0-1).</summary>
    public float StartNow => StartAt(Time.time - startedAt);
    /// <summary>For the checks: when the last start came (Time.time; far in the past when none has).</summary>
    public float LastStartAt => startedAt;
    /// <summary>For the checks: the head's place and where the face looks, as drawn (the Sidekick body; else Ace's own).</summary>
    public Vector3 HeadPoint => headBone != null ? headBone.position : transform.position + Vector3.up * 1.5f;
    public Vector3 HeadLooks => headBone != null ? headBone.rotation * headForwardLocal : rigRoot != null ? rigRoot.forward : transform.forward;

    static float StartAt(float t)
    {
        if (t < 0f || t > StartRise + StartHold + StartFall) return 0f;
        if (t < StartRise) return Smooth(t / StartRise);
        if (t < StartRise + StartHold) return 1f;
        return 1f - Smooth((t - StartRise - StartHold) / StartFall);
    }

    // The Sidekick's look bones, by the Humanoid's names (Upper Chest where the rig has one, else Chest), and where the face looks
    // in the head's own space: the body's forward, taken as it is put on (its bind pose faces it).
    void BindLook(Animator animator)
    {
        Transform Bone(HumanBodyBones b) => animator.GetBoneTransform(b);
        chestBone = Bone(HumanBodyBones.UpperChest);
        if (chestBone == null) chestBone = Bone(HumanBodyBones.Chest);
        neckBone = Bone(HumanBodyBones.Neck);
        headBone = Bone(HumanBodyBones.Head);
        leftShoulderBone = Bone(HumanBodyBones.LeftShoulder);
        rightShoulderBone = Bone(HumanBodyBones.RightShoulder);
        leftUpperArmBone = Bone(HumanBodyBones.LeftUpperArm);
        rightUpperArmBone = Bone(HumanBodyBones.RightUpperArm);
        headForwardLocal = headBone != null && rigRoot != null
            ? (Quaternion.Inverse(headBone.rotation) * rigRoot.forward).normalized : Vector3.forward;
        lookWeight = 0f;
        startedAt = -100f;
    }

    void UnbindLook()
    {
        chestBone = neckBone = headBone = leftShoulderBone = rightShoulderBone = leftUpperArmBone = rightUpperArmBone = null;
        lookWeight = 0f;
        startedAt = -100f;
    }

    // After the clips have posed the body and it stands where Ace is (LateUpdate, before a hold): the start, then the look.
    void ApplyLook(float dt)
    {
        bool asked = Time.frameCount - lookAskedFrame <= 1;
        float want = asked ? lookAsked : 0f;
        if (dt > 0f) lookWeight = Mathf.MoveTowards(lookWeight, want, dt / (want > lookWeight ? LookInSeconds : LookOutSeconds));
        float start = StartAt(Time.time - startedAt);
        if (!WearsSidekick || rigRoot == null || headBone == null || lookWeight <= 0f && start <= 0f) return;
        Vector3 facing = Vector3.ProjectOnPlane(rigRoot.forward, Vector3.up);
        if (facing.sqrMagnitude < 1e-6f) return;
        facing.Normalize();
        if (start > 0f)
        {
            // The chest back (its up leaning away from where he faces), the shoulders up (each collarbone's line toward the sky).
            if (chestBone != null && neckBone != null)
                TurnBone(chestBone, neckBone.position - chestBone.position, -facing, StartChestBack * start);
            if (leftShoulderBone != null && leftUpperArmBone != null)
                TurnBone(leftShoulderBone, leftUpperArmBone.position - leftShoulderBone.position, Vector3.up, StartShoulders * start);
            if (rightShoulderBone != null && rightUpperArmBone != null)
                TurnBone(rightShoulderBone, rightUpperArmBone.position - rightShoulderBone.position, Vector3.up, StartShoulders * start);
        }
        if (lookWeight <= 0f) return;
        // Where to look, kept within what a neck turns: so far either side of his facing, so far up or down.
        Vector3 to = lookPoint - headBone.position;
        Vector3 flat = Vector3.ProjectOnPlane(to, Vector3.up);
        if (to.sqrMagnitude < 1e-4f) return;
        float yaw = flat.sqrMagnitude > 1e-6f ? Mathf.Clamp(Vector3.SignedAngle(facing, flat, Vector3.up), -LookYawMost, LookYawMost) : 0f;
        float up = Mathf.Clamp(90f - Vector3.Angle(Vector3.up, to), -LookDownMost, LookUpMost);
        Vector3 across = Quaternion.AngleAxis(yaw, Vector3.up) * facing;
        Vector3 look = Quaternion.AngleAxis(-up, Vector3.Cross(Vector3.up, across).normalized) * across;
        Quaternion turn = Quaternion.FromToRotation(facing, look);
        float w = Smooth(lookWeight);
        if (chestBone != null) chestBone.rotation = Quaternion.Slerp(Quaternion.identity, turn, LookChestShare * w) * chestBone.rotation;
        if (neckBone != null) neckBone.rotation = Quaternion.Slerp(Quaternion.identity, turn, LookNeckShare * w) * neckBone.rotation;
        // The head: whatever is left between where its face looks now and the look, by the weight.
        Vector3 now = headBone.rotation * headForwardLocal;
        headBone.rotation = Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(now, look), w) * headBone.rotation;
    }

    // Turns a bone so the line along it (from it to its child) leans toward a way, by so many degrees (in the world).
    static void TurnBone(Transform bone, Vector3 along, Vector3 toward, float degrees)
    {
        if (along.sqrMagnitude < 1e-8f || degrees <= 0f) return;
        Vector3 from = along.normalized, to = Vector3.RotateTowards(from, toward.normalized, degrees * Mathf.Deg2Rad, 0f);
        bone.rotation = Quaternion.FromToRotation(from, to) * bone.rotation;
    }

    /// <summary>
    /// 16 Nov 2026 (FX6): one render with the body drawn whatever the view (the "Caught." card's picture, CaughtPicture: first
    /// person hides it), put back as it was straight after.
    /// </summary>
    public void DrawnFor(Action render)
    {
        if (render == null) return;
        if (!Worn || Drawn) { render(); return; }
        Draw(true);
        try { render(); }
        finally { Draw(false); }
    }

    // ------------------------------------------------------------------ on and off

    void PutOn()
    {
        if (SidekickReady && PutOnSidekick()) return;
        if (StandInReady) PutOnStandIn();
    }

    // Ace's own body: the Sidekick prefab, its own Humanoid Animator playing the Humanoid clips.
    bool PutOnSidekick()
    {
        GameObject body = Instantiate(sidekick, transform);
        body.name = "Ace's body (" + sidekick.name + ", Sidekick)";
        Animator animator = body.GetComponentInChildren<Animator>(true);
        Avatar avatar = animator != null ? animator.avatar : null;
        if (avatar == null || !avatar.isValid || !avatar.isHuman)
        {
            Debug.LogWarning("[Ace's body] " + sidekick.name + " has no working Humanoid avatar, so Ace wears the stand-in body instead.");
            body.SetActive(false);
            Destroy(body);
            sidekickFailed = true;
            Reserve();
            return false;
        }
        rigRoot = body.transform;
        // The size the set-up step chose (the café people's height), whatever Ace's own scale.
        rigRoot.localScale = Vector3.one * (sidekickScale / Mathf.Max(.01f, transform.lossyScale.y));
        LeaveOff(rigRoot);
        // Nothing on the body takes part in the game: it is drawn and nothing else.
        foreach (Collider c in body.GetComponentsInChildren<Collider>(true)) Destroy(c);
        animator.runtimeAnimatorController = null;
        animator.applyRootMotion = false;
        animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;

        idleNow = sidekickIdle; walkNow = sidekickWalk; runNow = sidekickRun;
        walkSpeedNow = sidekickWalkSpeed; runSpeedNow = sidekickRunSpeed;
        walkLeftNow = sidekickWalkLeftForward; runLeftNow = sidekickRunLeftForward;
        // The crouch, both clips or neither (Ace's body 5 sets them).
        bool crouch = sidekickCrouchIdle != null && sidekickCrouchWalk != null;
        crouchIdleNow = crouch ? sidekickCrouchIdle : null;
        crouchWalkNow = crouch ? sidekickCrouchWalk : null;
        crouchSpeedNow = sidekickCrouchSpeed;
        crouchLeftNow = sidekickCrouchLeftForward;
        BuildGraph(animator, sidekickFootIK);
        BindArms(animator);
        BindLook(animator);

        ownRenderers = body.GetComponentsInChildren<Renderer>(true);
        // The face: blinks and glances, and in any case the jaw held shut (the clips have no jaw; see AceFace).
        face = body.AddComponent<AceFace>();
        face.lives = sidekickFace;
        if (!face.Bind(rigRoot, animator))
        {
            Destroy(face);
            face = null;
        }
        WearsSidekick = true;
        Height = sidekickHeight > 0f ? sidekickHeight : Tallness(ownRenderers);
        Wear();
        return true;
    }

    // What Ace doesn't wear (the audit of 8 Nov, MA2: "Ace wears a sword"). A piece the Character Creator hangs on an outfit is
    // skinned whole to one bone of its own: measured on his exported body on 16 Nov, the blade across the back of his hips is
    // 250 vertices, every one with its whole weight on hipAttachBack, in 488 faces of which none is shared with the body. So
    // that bone at no size is the piece gone: nothing of his file is changed, and a new export from the Character Creator
    // still works. The clips are Humanoid and move no such bone, so it stays as set.
    void LeaveOff(Transform root)
    {
        LeftOff = 0;
        if (sidekickLeftOff == null || sidekickLeftOff.Length == 0) return;
        foreach (Transform bone in root.GetComponentsInChildren<Transform>(true))
            if (System.Array.IndexOf(sidekickLeftOff, bone.name) >= 0) { bone.localScale = Vector3.zero; LeftOff++; }
    }

    /// <summary>How many of the bones in <see cref="sidekickLeftOff"/> were found on the body that's on, and brought to no size (the labs' check).</summary>
    public int LeftOff { get; private set; }

    // The stand-in: a hidden café rig plays the café clips; look 11 copies it bone by bone.
    void PutOnStandIn()
    {
        GameObject body = Instantiate(rig, transform);
        body.name = "Ace's body (the café rig, hidden; the city look copies it)";
        rigRoot = body.transform;
        // The café people's size in the world, whatever Ace's own scale.
        rigRoot.localScale = Vector3.one * (rigScale / Mathf.Max(.01f, transform.lossyScale.y));
        // Nothing on the body takes part in the game: it is drawn and nothing else.
        foreach (Collider c in body.GetComponentsInChildren<Collider>(true)) Destroy(c);
        Animator animator = body.GetComponentInChildren<Animator>(true);
        if (animator == null) animator = body.AddComponent<Animator>();
        animator.runtimeAnimatorController = null;
        animator.applyRootMotion = false;
        animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;

        idleNow = idleClip; walkNow = walkClip; runNow = runClip;
        walkSpeedNow = walkClipSpeed; runSpeedNow = runClipSpeed;
        walkLeftNow = walkLeftForward; runLeftNow = runLeftForward;
        crouchIdleNow = crouchWalkNow = null;   // the café rig has no crouch: the stand-in sneaks upright
        BuildGraph(animator, false);

        visual = body.AddComponent<PolygonNpcVisual>();
        visual.EveryFrame = true;   // Ace is always posed: the café people take turns at high frame rates, Ace never
        visual.Configure(new[] { look }, 0f, 0, 0f);
        if (!visual.ApplyAppearance(0))
        {
            Debug.LogWarning("[Ace's body] The look " + look.name + " couldn't copy the café rig; Ace stays the capsule.");
            standInFailed = true;
            TakeOff();
            return;
        }
        Reserve();   // already kept unless the Sidekick body was meant to be on
        WearsSidekick = false;
        Height = standingHeight > 0f ? standingHeight
            : Tallness(visual.VisualInstance != null ? visual.VisualInstance.GetComponentsInChildren<Renderer>(true) : null);
        Wear();
    }

    void BuildGraph(Animator animator, bool footIK)
    {
        graph = PlayableGraph.Create("Ace's body");
        graph.SetTimeUpdateMode(DirectorUpdateMode.GameTime);
        mixer = AnimationMixerPlayable.Create(graph, CanCrouch ? 5 : 3);
        idle = Clip(idleNow, 0, footIK);
        walk = Clip(walkNow, 1, footIK);
        run = Clip(runNow, 2, footIK);
        if (CanCrouch)
        {
            crouchIdle = Clip(crouchIdleNow, 3, footIK);
            crouchWalk = Clip(crouchWalkNow, 4, footIK);
        }
        AnimationPlayableOutput output = AnimationPlayableOutput.Create(graph, "Ace's body", animator);
        output.SetSourcePlayable(mixer);
        graph.Play();
    }

    AnimationClipPlayable Clip(AnimationClip clip, int port, bool footIK)
    {
        AnimationClipPlayable playable = AnimationClipPlayable.Create(graph, clip);
        playable.SetApplyFootIK(footIK);
        playable.SetSpeed(0);   // their times are set by hand each frame (the café run doesn't loop by itself)
        graph.Connect(playable, 0, mixer, port);
        return playable;
    }

    // Both bodies from here on: stand where Ace is, facing Ace's way, drawn or hidden as the capsule would be.
    void Wear()
    {
        lastPosition = transform.position;
        speed = 0f;
        wIdle = 1f;
        wWalk = wRun = wCrouchIdle = wCrouchWalk = 0f;
        bodyYaw = transform.eulerAngles.y;
        placed = false;
        drawnInstance = null;
        drawnSet = false;
        Worn = true;
        if (view != null) view.BodyStandsIn = true;
        Place(0f);
        afterCloseUp = false;
        Draw(Shown());
    }

    void TakeOff()
    {
        if (graph.IsValid()) graph.Destroy();
        if (rigRoot != null)
        {
            // PolygonNpcVisual takes its city look with it; the Sidekick body takes its face.
            if (Application.isPlaying) Destroy(rigRoot.gameObject); else DestroyImmediate(rigRoot.gameObject);
        }
        rigRoot = null;
        visual = null;
        ownRenderers = null;
        armBones = null;
        UnbindLook();
        face = null;
        crouchIdleNow = crouchWalkNow = null;
        drawnInstance = null;
        drawnSet = false;
        bool wasWorn = Worn;
        Worn = Drawn = WearsSidekick = false;
        if (wasWorn && view != null) view.BodyStandsIn = false;
    }

    /// <summary>
    /// The body's own renderers as Ace wears it now: the Sidekick body's, or the stand-in's city look's; none while he is
    /// the capsule. What he carries is not among them. (16 Nov 2026: MoonOnPeople lights them at night.)
    /// </summary>
    public void BodyRenderers(System.Collections.Generic.List<Renderer> into)
    {
        if (into == null || !Worn) return;
        if (WearsSidekick)
        {
            if (ownRenderers != null)
                foreach (Renderer r in ownRenderers)
                    if (r != null) into.Add(r);
            return;
        }
        GameObject instance = visual != null ? visual.VisualInstance : null;
        if (instance != null) into.AddRange(instance.GetComponentsInChildren<Renderer>(true));
    }

    static float Tallness(Renderer[] renderers)
    {
        if (renderers == null) return 0f;
        bool any = false;
        Bounds b = default;
        foreach (Renderer r in renderers)
        {
            if (r == null) continue;
            if (!any) { b = r.bounds; any = true; }
            else b.Encapsulate(r.bounds);
        }
        return any ? b.size.y : 0f;
    }

    // ------------------------------------------------------------------ the gait

    void Animate(float dt)
    {
        Vector3 now = transform.position;
        Vector3 moved = now - lastPosition;
        lastPosition = now;
        moved.y = 0f;
        float distance = moved.magnitude;
        float raw = dt > 1e-5f ? distance / dt : 0f;
        if (distance > 3f) raw = 0f;   // a lab putting Ace somewhere, not a step
        if (dt > 0f) speed = Mathf.Lerp(speed, raw, 1f - Mathf.Exp(-dt / gaitSmoothing));

        // Facing: toward where Ace is going; in first person, where Ace looks.
        bool firstPerson = view != null && view.FirstPersonSelected;
        if (firstPerson) bodyYaw = transform.eulerAngles.y;
        if (raw > .3f && distance <= 3f && !firstPerson)
        {
            facing = false;
            float toward = Mathf.Atan2(moved.x, moved.z) * Mathf.Rad2Deg;
            // At least Turn Speed; and the further there is to go, the faster: Quick Turn times the gap a second, as
            // an exponential, so a turn takes the same time at 60 fps as at 240.
            float left = Mathf.Abs(Mathf.DeltaAngle(bodyYaw, toward));
            float step = Mathf.Max(turnSpeed * dt, left * (1f - Mathf.Exp(-quickTurn * dt)));
            bodyYaw = Mathf.MoveTowardsAngle(bodyYaw, toward, step);
            FacingError = Mathf.Abs(Mathf.DeltaAngle(bodyYaw, toward));
        }
        else
        {
            FacingError = 0f;
            // Turning to face someone, standing: unhurried, like a person who has just been spoken to.
            if (facing && !firstPerson)
            {
                float left = Mathf.Abs(Mathf.DeltaAngle(bodyYaw, faceYaw));
                float step = Mathf.Max(turnSpeed * .5f * dt, left * (1f - Mathf.Exp(-8f * dt)));
                bodyYaw = Mathf.MoveTowardsAngle(bodyYaw, faceYaw, step);
                if (left <= step) facing = false;
            }
        }

        // The legs go at Ace's speed; but while the body is still swinging round (a stick flicked from up to down:
        // the capsule has already turned back), they leave the run for a quick step, so Ace never runs sideways.
        Pivot = pivotStep ? Smooth(Mathf.InverseLerp(pivotAngles.x, Mathf.Max(pivotAngles.x + 1f, pivotAngles.y), FacingError)) : 0f;
        float gait = Mathf.Lerp(speed, Mathf.Min(speed, pivotGait), Pivot);
        GaitSpeed = gait;

        // Which clips: standing, walking, running; and, as Ace crouches (sneaking), crouched and still or
        // crouch walking instead. The stand-in has no crouch clips, so it sneaks upright.
        float crouched = CanCrouch && movement != null ? movement.Crouch : 0f;
        float moving = Smooth(Mathf.InverseLerp(walkBlend.x, walkBlend.y, gait));
        float running = Smooth(Mathf.InverseLerp(runBlend.x, runBlend.y, gait));
        float stalking = Smooth(Mathf.InverseLerp(crouchBlend.x, crouchBlend.y, gait));
        float upright = 1f - crouched;
        wIdle = upright * (1f - moving);
        wWalk = upright * moving * (1f - running);
        wRun = upright * moving * running;
        wCrouchIdle = crouched * (1f - stalking);
        wCrouchWalk = crouched * stalking;

        // One stride phase for both, so the feet keep step while they blend: each clip at the rate that
        // keeps its stance foot planted at this speed.
        float scale = rigRoot != null ? rigRoot.lossyScale.y : 1f;
        float walkRate = Mathf.Clamp(gait / Mathf.Max(.1f, walkSpeedNow * scale), .6f, 1.8f);
        RunRate = Mathf.Clamp(gait / Mathf.Max(.1f, runSpeedNow * scale), .7f, 1.6f);
        float stepping = wWalk + wRun;
        float cycles = stepping > 1e-3f
            ? (wWalk * walkRate / walkNow.length + wRun * RunRate / runNow.length) / stepping
            : walkRate / walkNow.length;
        phase = Mathf.Repeat(phase + dt * cycles, 1f);
        idleTime = Mathf.Repeat(idleTime + dt, idleNow.length);

        idle.SetTime(idleTime);
        walk.SetTime(Mathf.Repeat(phase + walkLeftNow, 1f) * walkNow.length);
        run.SetTime(Mathf.Repeat(phase + runLeftNow, 1f) * runNow.length);
        mixer.SetInputWeight(0, wIdle);
        mixer.SetInputWeight(1, wWalk);
        mixer.SetInputWeight(2, wRun);
        if (!CanCrouch) return;

        // The crouch walk keeps its own stride phase, at the rate that keeps its stance foot planted.
        CrouchRate = Mathf.Clamp(gait / Mathf.Max(.1f, crouchSpeedNow * scale), .5f, 2f);
        crouchPhase = Mathf.Repeat(crouchPhase + dt * CrouchRate / crouchWalkNow.length, 1f);
        crouchIdleTime = Mathf.Repeat(crouchIdleTime + dt, crouchIdleNow.length);
        crouchIdle.SetTime(crouchIdleTime);
        crouchWalk.SetTime(Mathf.Repeat(crouchPhase + crouchLeftNow, 1f) * crouchWalkNow.length);
        mixer.SetInputWeight(3, wCrouchIdle);
        mixer.SetInputWeight(4, wCrouchWalk);
    }

    static float Smooth(float t) => t * t * (3f - 2f * t);

    // ------------------------------------------------------------------ where it stands

    void Place(float dt)
    {
        if (rigRoot == null) return;
        Vector3 middle = capsule != null ? transform.TransformPoint(capsule.center) : transform.position;
        float half = capsule != null ? capsule.height * .5f * transform.lossyScale.y : 1f;
        float floor = middle.y - half - (capsule != null ? capsule.skinWidth : 0f);
        // The floor under the capsule's middle (the ray starts inside Ace's own collider, which it ignores).
        OnFloor = Physics.Raycast(middle, Vector3.down, out RaycastHit hit, half + 1f, Physics.DefaultRaycastLayers,
            QueryTriggerInteraction.Ignore);
        if (OnFloor) floor = hit.point.y;
        if (!placed || dt <= 0f || feetSmoothing <= 0f || Mathf.Abs(floor - feetY) > .6f)
        {
            feetY = floor;
            feetVelocity = 0f;
            placed = true;
        }
        else feetY = Mathf.SmoothDamp(feetY, floor, ref feetVelocity, feetSmoothing, Mathf.Infinity, dt);
        rigRoot.SetPositionAndRotation(new Vector3(middle.x, feetY, middle.z), Quaternion.Euler(0f, bodyYaw, 0f));
    }

    // How far the camera has to be from the body before it is drawn again after a close-up, metres (the
    // overhead view is never nearer than 8 m, inside a house).
    const float ClearOfCamera = 3f;
    // A close-up has had the screen, and the camera may still be pulling back out of it.
    bool afterCloseUp;
    // The last frame a conversation was seen from just behind Ace's shoulder (12 Oct).
    int shoulderShotFrame = -10;
    Transform viewCamera;

    // Drawn only while the overhead view is on screen: not in first person, at a station or in a close-up
    // (CafeViewMode.OverheadShown), and not until the camera is clear of the body after one.
    bool Shown()
    {
        if (view == null) return true;
        // Hidden in a cupboard or a wardrobe (GraceAtHome): set aside, and back the moment Ace comes out.
        if (view.AceSetAside) return false;
        // A conversation seen from just behind his shoulder (12 Oct): he's in the picture. In the frame it closes in (the
        // conversation still owns that frame) he stays drawn, as the view rises from his shoulder; never a close-up's hiding.
        if (view.TalkingOverShoulder) { shoulderShotFrame = Time.frameCount; return true; }
        if (Time.frameCount - shoulderShotFrame <= 1) return true;
        if (!(view.isActiveAndEnabled ? view.OverheadShown : view.ShowsAce))
        {
            afterCloseUp = true;
            return false;
        }
        if (!afterCloseUp) return true;
        if (viewCamera == null && Camera.main != null) viewCamera = Camera.main.transform;
        Vector3 middle = rigRoot != null ? rigRoot.position + Vector3.up * (Height > 0f ? Height * .6f : 1.2f) : transform.position;
        if (viewCamera != null && (viewCamera.position - middle).sqrMagnitude < ClearOfCamera * ClearOfCamera) return false;
        afterCloseUp = false;
        return true;
    }

    // Drawn, or hidden (first person, a station, a close-up): the body's own renderers (the Sidekick's, or the city look's).
    void Draw(bool show)
    {
        if (WearsSidekick)
        {
            if (!drawnSet || show != Drawn)
            {
                if (ownRenderers != null)
                    foreach (Renderer r in ownRenderers)
                        if (r != null) r.enabled = show;
                if (face != null) face.enabled = show;   // no blinking while nobody can see it
                drawnSet = true;
            }
            Drawn = show;
            return;
        }
        GameObject instance = visual != null ? visual.VisualInstance : null;
        if (instance != drawnInstance || show != Drawn)
        {
            if (instance != null)
                foreach (Renderer r in instance.GetComponentsInChildren<Renderer>(true)) r.enabled = show;
            drawnInstance = instance;
        }
        Drawn = show && instance != null;
    }
}
