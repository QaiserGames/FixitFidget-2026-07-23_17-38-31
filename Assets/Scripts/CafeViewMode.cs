using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.EventSystems;
using Unity.Cinemachine;

// One optional walking-camera owner. Station, inspection and conversation
// cameras keep their existing higher priorities and their own look controls.
//
// By day the overhead camera circles a fixed point in the café. On a night walk
// (NightWalk calls FollowAce) it follows Ace instead, trailing a fifth of a
// second behind so the capsule's instant starts and stops don't jolt the view.
// It keeps the day's own tilt and zoom (Follow With Day Framing): the second
// playtest (29 Sept) found the closer, steeper night view felt like a different
// camera. Switched off, the night's own limits below apply (the 28 Sept framing).
// The café's cut-away walls then only give way when they hide Ace.
// FollowAce(false) puts the day's view back exactly as it was.
//
// Inside a house at night (the break-ins; GraceHouse calls EnterHouseView), the
// camera turns to look in from the street, like a doll's house with its front
// open, and zooms in closer than the café allows (House Distance Min/Max). The
// player can still orbit and zoom. ExitHouseView turns it back to the angle it
// had outside.
//
// THE NIGHT ZOOM (14 Oct 2026, decision 10; claude cinematics spec §4.3). His note: "when talking to the random guy in the
// dumpster, i can zoom up pretty close to ace which is awesome but when i walk towards to graces house ... the zoom
// INSTANTLY SHOOTS up ONLY if i try to zoom or touch the zoom button at all". The cause: leaving the bins put the limits
// back to 24-48 m while any camera input killed the turn back, leaving the distance at 8 m; the next zoom press clamped it
// to 24 m in one frame (240 m/s at his 15 fps). Now:
//   * outside at night, following Ace, the view may come in to Night Zoom Min (8 m) everywhere, not only round the back;
//   * a turn has two parts, the angle and the distance: orbiting or tilting cancels only the angle part, zooming only the
//     distance part, so steering can never strand the distance outside its limits;
//   * limits are never applied in one frame: a distance outside them eases back (smoothstep, never over 35 m/s);
//   * zoom input can't push the distance further out of range, and never yanks it in;
//   * leaving a house or the bins keeps a zoom he chose inside; a zoom the house view set by itself is undone;
//   * R3 eases home (the angle in 0.5 s), by day too.
//
// THE NIGHT'S FIRST VIEW (1 Nov 2026, his playtest, N065 at 15:13): "Why did I, the player, have to rotate the camera all the way
// just so that I know where Ace is?" Following Ace kept the day's heading, tilt and zoom, and the bins put Ace inside the café's
// back door, in its north-east corner: a day that ended looking from the east left the café's east wall between the camera and
// him, at the day's 34 m. Now the bins (NightZero) ask for OpenNightAt as they put him there, under the night's black: from
// above the camera looks at him from inside the room (its heading from the room's middle out to him, so the walls are behind
// him), steeper and closer (Night Opening Pitch and Distance); in first person he faces the door. Then the player's own control;
// R3's home and the morning's view stay the day's.
//
// THE HAND-BACK FROM A TALK (1 Nov 2026, his answer a2: straight after a talk a zoom "lags or freezes for a moment"; N070 at
// 17:02, "watch this: the moment I instantly try… oh, it didn't do it"). A talk's camera (the counter's, and on Night 0 the
// bins' reveal) handed back over the brain's default blend, EaseInOut 0.75 s. The overhead takes a zoom at once, but that blend
// shows only 5% of it 0.1 s in and 18% at 0.2 s, so for a moment the camera doesn't seem to answer (in first person the look is
// dropped until the blend is over). A talk now hands back over Hand Back Blend (Cinemachine's EaseIn: straight out of the talk,
// easing into the player's view, 0.5 s: about 23% at 0.1 s and 50% at 0.2 s; its fastest moment no faster than the old blend's).
// The first input in the two seconds after a talk is logged once ("[View] 0.31 s after the counter talk: a zoom ..."), so a lag
// that comes back says what it was.
[DefaultExecutionOrder(-100)]
[DisallowMultipleComponent]
public sealed class CafeViewMode : MonoBehaviour
{
    public CinemachineCamera isometricCamera;
    public CinemachineCamera firstPersonCamera;
    public Vector3 isometricFocus = new Vector3(0, .6f, 9);
    public Renderer bodyRenderer;
    [Tooltip("Only these authored wall pieces are cut away in an overhead view: above the sill they fade to a ghost when they are in the way.")]
    public Renderer[] cutawayWalls = System.Array.Empty<Renderer>();
    [Tooltip("Hanging fixture meshes hidden in the overhead view. Assign renderers, not lights.")]
    public Renderer[] overheadFixtures = System.Array.Empty<Renderer>();
    [Range(.02f, .3f)] public float lookSensitivity = .09f;
    [Range(1.3f, 1.9f)] public float eyeHeight = 1.65f;
    [Range(20, 60)] public float minimumDistance = 24;
    [Range(25, 80)] public float maximumDistance = 48;

    [Header("Controller")]
    [Tooltip("First-person turn speed at full right-stick deflection, degrees per second.")]
    [SerializeField, Range(60, 360)] private float padLookYawSpeed = 170f;
    [Tooltip("First-person look up/down speed at full right-stick deflection, degrees per second.")]
    [SerializeField, Range(40, 240)] private float padLookPitchSpeed = 110f;
    [SerializeField] private bool invertPadLookY;
    [Tooltip("Overhead orbit speed at full right-stick deflection, degrees per second.")]
    [SerializeField, Range(30, 240)] private float padOrbitSpeed = 110f;
    [Tooltip("Overhead tilt speed at full right-stick deflection, degrees per second.")]
    [SerializeField, Range(10, 120)] private float padTiltSpeed = 45f;
    [Tooltip("Overhead zoom speed on the triggers, metres per second.")]
    [SerializeField, Range(4, 60)] private float padZoomSpeed = 22f;

    [Header("Cut-away walls")]
    [Tooltip("The see-through shader (Fixit Fidget/Night see-through). Held here so a build keeps it; the walls and the night's buildings fade with it.")]
    [SerializeField] private Shader seeThroughShader;
    [Tooltip("How much of a cut-away wall stays solid in the overhead view, in metres: the window-sill height. Above it the wall fades.")]
    [SerializeField, Range(.3f, 1.6f)] private float cutawayHeight = .78f;
    [Tooltip("Over how many metres above the sill the wall feathers from solid to the ghost.")]
    [SerializeField, Range(.05f, 1.5f)] private float cutawayFeather = .45f;
    [Tooltip("How much of the wall above the sill is still drawn when it is out of the way: .2 is one dot in five.")]
    [SerializeField, Range(.05f, .6f)] private float cutawayGhost = .2f;
    [Tooltip("Seconds a wall takes to fade to its ghost, or back.")]
    [SerializeField, Range(0, 1)] private float cutawaySlideSeconds = .35f;
    [Tooltip("Seconds a wall waits, clearly out of the way, before it comes back. Stops it flickering at the edge.")]
    [SerializeField, Range(0, 2)] private float cutawayRiseDelay = .5f;
    [Tooltip("How much taller a lowered wall is treated when deciding whether it is clearly out of the way, in metres.")]
    [SerializeField, Range(0, 1.5f)] private float cutawayRiseMargin = .4f;

    [Header("Following Ace (the night walk)")]
    [Tooltip("Follow Ace with the café's own tilt and zoom (38-68°, Minimum/Maximum Distance), carrying on from the view the day left. Off: the night's own limits below (the 28 Sept framing: closer and steeper).")]
    [SerializeField] private bool followWithDayFraming = true;
    [Tooltip("Only with Follow With Day Framing off. Tilt limits while the overhead camera follows Ace outside, degrees. The café's own view uses 38-68.")]
    [SerializeField, Range(30, 89)] private float followPitchMin = 55f;
    [SerializeField, Range(30, 89)] private float followPitchMax = 80f;
    [Tooltip("Only with Follow With Day Framing off. Zoom limits while following Ace, metres from Ace. The café's own view uses Minimum/Maximum Distance.")]
    [SerializeField, Range(4, 80)] private float followDistanceMin = 12f;
    [SerializeField, Range(4, 80)] private float followDistanceMax = 34f;
    [Tooltip("Only with Follow With Day Framing off. Where following starts, and where R3 returns to: tilt in degrees, distance in metres.")]
    [SerializeField, Range(30, 89)] private float followStartPitch = 62f;
    [SerializeField, Range(4, 80)] private float followStartDistance = 20f;
    [Tooltip("How far the camera trails behind Ace, in seconds. Hides the capsule's instant starts and stops.")]
    [SerializeField, Range(0, 1)] private float followLag = .2f;
    [Tooltip("The point on Ace the camera looks at, metres above the feet.")]
    [SerializeField, Range(0, 2)] private float followHeight = 1f;
    [Tooltip("How close the overhead camera may zoom while it follows Ace outside at night (Follow With Day Framing on), metres " +
             "from Ace, everywhere he walks. A house view keeps its own House Distance Min. His note, 14 Oct: \"i can zoom up " +
             "pretty close to ace which is awesome\".")]
    [SerializeField, Range(4, 24)] private float nightZoomMin = 8f;

    [Header("Inside a house (the break-ins)")]
    [Tooltip("Zoom limits while Ace is inside a house and the camera looks in from the street, metres from Ace.")]
    [SerializeField, Range(4, 40)] private float houseDistanceMin = 8f;
    [SerializeField, Range(4, 40)] private float houseDistanceMax = 22f;
    [Tooltip("Seconds the camera takes to turn to the house's view, and back.")]
    [SerializeField, Range(0, 3)] private float houseTurnSeconds = .8f;

    [Header("The night's first view (1 Nov 2026)")]
    [Tooltip("At nightfall, from above (OpenNightAt): the tilt the camera turns to as it looks at Ace from inside the room, degrees. " +
             "Steeper than the day's usual 43-50, so the walls round his corner stay behind him. His note, 1 Nov: \"Why did I, " +
             "the player, have to rotate the camera all the way just so that I know where Ace is?\"")]
    [SerializeField, Range(38, 68)] private float nightOpeningPitch = 60f;
    [Tooltip("At nightfall, from above: how far from Ace, metres (the day's 24-48 m make him about 45 px tall at 1080p; 14 m about 110).")]
    [SerializeField, Range(8, 48)] private float nightOpeningDistance = 14f;
    [Tooltip("At nightfall, in first person: how far below level he looks, degrees, facing the door.")]
    [SerializeField, Range(-20, 30)] private float nightOpeningLook = 8f;

    PlayerInteractor interactor;
    ConversationController conversation;
    ItemInspector inspector;
    CounterRepairView counterRepair;
    CharacterController capsule;
    PlayerMovement movement;
    CinemachineBrain brain;
    bool firstPerson, pointerReleased, acceptingLook, bodyWasVisible;
    bool[] wallVisibility, fixtureVisibility;
    CutawayWall[] cuts;
    readonly HashSet<Renderer> cutawaySkip = new();
    float yaw, pitch = 8, isoYaw = 45, isoPitch = 50, isoDistance = 34;
    float homeIsoYaw = 45, homeIsoPitch = 50, homeIsoDistance = 34;
    int resumedAtFrame = -1;
    // Following Ace: the smoothed point the overhead camera looks at, and the
    // day's view to go back to.
    bool following;
    Vector3 followFocus, followVelocity;
    float dayIsoYaw, dayIsoPitch, dayIsoDistance, dayHomeYaw, dayHomePitch, dayHomeDistance;
    // Inside a house (the break-ins): the view to turn back to, and whether he zoomed while inside (then his zoom stays).
    bool inHouse, zoomedInside;
    float outsideYaw, outsidePitch, outsideDistance, outsideHomeYaw, outsideHomePitch, outsideHomeDistance;
    // A turn, in two parts (14 Oct): the angle (turn and tilt) over its own seconds, and the distance, eased (smoothstep) over
    // max(0.5 s, 1.5 x the gap / Limit Speed) so it never moves faster than Limit Speed. Orbit and tilt input cancel only the
    // angle part; zoom input only the distance part. The distance part also carries the limits' pull (KeepInLimits).
    bool turningAngle, turningDistance, zoomedThisFrame;
    float angleT, angleSeconds = .8f, distanceT, distanceSeconds = .5f;
    float turnFromYaw, turnFromPitch, turnToYaw, turnToPitch, turnFromDistance, turnToDistance;
    // The hand-back from a talk (1 Nov 2026): the brain's default blend lent for that one change (and its own to give back),
    // and what the first input after it is logged against.
    CinemachineBlendDefinition blendBefore, blendLent;
    bool blendIsLent;
    int blendLentFrame = -1;
    float talkEndedAt = -10f, worstFrameSinceTalk;
    string talkWhat = "";
    bool talkLogged = true;
    Vector3 talkFrom;
    // The night's first view (1 Nov 2026): the day's heading, tilt and distance it replaced, held for the way out of the café
    // while the camera hasn't been touched since; when Ace first stood outside (-1: inside).
    bool openingHeld;
    Vector3 openingFrom;
    float openingOutAt = -1f;

    /// <summary>The blend a talk's camera hands back over (1 Nov 2026): straight out of the talk, easing into the player's view.</summary>
    public static readonly CinemachineBlendDefinition HandBackBlend = new CinemachineBlendDefinition(CinemachineBlendDefinition.Styles.EaseIn, .5f);
    /// <summary>How long after a talk the first view input is logged ([View] ... after the ... talk), seconds of real time.</summary>
    public const float AfterTalkSeconds = 2f;

    /// <summary>The most a limit change, an eased turn or R3 moves the overhead camera's distance, metres a second (feel target T20).</summary>
    public const float LimitSpeed = 35f;
    /// <summary>
    /// The most of its own time an ease takes from any one frame, seconds (3/35: at most 3 m of a distance's ease in a frame, a
    /// hitch included; T20, restated 14 Oct). Its eases run on this clock: real time, each frame capped here. The night zoom lab
    /// times them by it (2 Nov 2026: a 1.6 s editor frame had counted in full against its 1.5 s bar).
    /// </summary>
    public const float LongestStep = 3f / LimitSpeed;
    /// <summary>The shortest distance ease, seconds (decision 10: "easing over about half a second").</summary>
    public const float DistanceEaseLeast = .5f;
    /// <summary>R3's angle part, seconds.</summary>
    public const float HomeTurnSeconds = .5f;
    // The tilt's own pull, should its limits ever move under it (today they don't: Follow With Day Framing is on).
    const float PitchLimitSpeed = 90f;

    public bool FirstPersonSelected => firstPerson;
    public bool WalkingFirstPerson => isActiveAndEnabled && firstPerson && !AtStation && !OverlayOwnsInput;
    public bool PointerReleased => pointerReleased;
    public bool CanChangeView => isActiveAndEnabled && !AtStation && !OverlayOwnsInput;
    // Built once per state, not once per frame: the HUD asks every frame, and the pad's line with its
    // labels was 0.3 KB of garbage a frame (30 Sept). The same string comes back until something changes.
    string hintCache = "";
    int hintKey = -1;
    public string ControlsHint
    {
        get
        {
            int key = (CanChangeView ? 1 : 0) | (PadInput.UsingPad ? 2 : 0) | (firstPerson ? 4 : 0) | (pointerReleased ? 8 : 0) | ((int)PadInput.Kind << 4);
            if (key == hintKey) return hintCache;
            hintKey = key;
            // Esc (Start on a pad) brings up the phone and pauses (PausePhone, playtest 3 session 3); it no longer frees
            // the cursor in first person, the phone does that while it's up.
            string pause = $"    {ControlHints.Pause}  Pause";
            hintCache = !CanChangeView ? "" : PadInput.UsingPad
                ? firstPerson ? $"{ControlHints.View}  Isometric" + pause
                    : $"{ControlHints.View}  First person    Right stick  Orbit    {ControlHints.Zoom}  Zoom" + pause
                : firstPerson
                    ? pointerReleased ? "Click to look around    V  Isometric" + pause : "V  Isometric" + pause
                    : "V  First person    Middle-drag  Orbit    Scroll  Zoom" + pause;
            return hintCache;
        }
    }
    public bool SuppressWalkingInteraction => WalkingFirstPerson
        && (pointerReleased || Time.frameCount <= resumedAtFrame || brain != null && brain.IsBlending);
    public bool SuppressWalkingMovement => WalkingFirstPerson && pointerReleased;
    public float MovementYaw => WalkingFirstPerson ? yaw : isoYaw;
    /// <summary>The overhead camera's turn, tilt and distance.</summary>
    public Vector3 OverheadAngle => new Vector3(isoYaw, isoPitch, isoDistance);
    /// <summary>The cut-away walls (null entries: walls that are never drawn).</summary>
    public IReadOnlyList<CutawayWall> CutawayWalls => cuts ?? System.Array.Empty<CutawayWall>();
    /// <summary>True while the overhead camera follows Ace (a night walk).</summary>
    public bool Following => following;
    /// <summary>True while Ace is inside a house and the camera looks in from the street (EnterHouseView).</summary>
    public bool InHouseView => inHouse;
    /// <summary>The point the overhead camera looks at: the café's centre by day, Ace (trailing) when following; while the café is
    /// arranged (7 Nov 2026), Arrange's (the room's middle, moving to the piece as the zoom comes in: ArrangeMode.ViewFocus).</summary>
    // 16 Nov 2026 (FX6): following, the aim may be moved from Ace for a stretch kept in frame (KeepInFrame; zero otherwise).
    public Vector3 OverheadFocus => following ? followFocus + frameOffset : ArrangeMode.FocusLent ? ArrangeMode.Instance.ViewFocus : isometricFocus;
    /// <summary>The overhead camera's limits right now: tilt min and max in degrees, distance min and max in metres
    /// (the café's own, and the night's own only while following with Follow With Day Framing off).</summary>
    public Vector4 OverheadLimits => new Vector4(PitchMin, PitchMax, DistanceMin, DistanceMax);
    /// <summary>Where the controller's R3 returns the overhead camera to: turn, tilt, distance.</summary>
    public Vector3 OverheadHome => new Vector3(homeIsoYaw, homeIsoPitch, homeIsoDistance);
    /// <summary>The overhead view is on screen: not first person, not a close-up at a station, a dialogue or an item.</summary>
    public bool OverheadShown => isActiveAndEnabled && OverheadPresentation;
    /// <summary>Ace's feet: the capsule's bottom (the player's origin is the capsule's centre).</summary>
    public Vector3 AceFeet => transform.position + Vector3.up * (capsule != null ? capsule.center.y - capsule.height * .5f : -1f);
    /// <summary>Ace is inside the café room (by position; the same room the café's own lights belong to).</summary>
    public bool AceInsideCafe => CafeDaylight.CafeInside.Contains(new Vector2(transform.position.x, transform.position.z));
    /// <summary>Ace is drawn: not in first person and not at a station (the capsule's rule, which AceBody follows).</summary>
    public bool ShowsAce => !AtStation && !firstPerson;
    /// <summary>
    /// A conversation begun from the overhead view, seen from just behind Ace's shoulder (ConversationController, 12 Oct): Ace's
    /// body is drawn in it (AceBody), though the overhead view itself is off the screen meanwhile.
    /// </summary>
    public bool TalkingOverShoulder => isActiveAndEnabled && !firstPerson && !AtStation
        && conversation != null && conversation.SeenOverShoulder
        && !(inspector != null && inspector.IsHoldingItem)
        && !(counterRepair != null && counterRepair.OwnsInput);
    /// <summary>Set by AceBody while Ace's stand-in body is drawn instead of the capsule: the capsule's mesh hides.</summary>
    public bool BodyStandsIn { get; set; }
    /// <summary>
    /// Ace is hidden in a cupboard or a wardrobe (break-ins chunk C, GraceAtHome): nothing of Ace is drawn (the body, the
    /// capsule, what's in Ace's hand), and the view can't be switched until Ace comes out; it stays where it is.
    /// </summary>
    public bool AceSetAside { get; set; }
    /// <summary>How close the view may come while following Ace outside at night (metres; checks).</summary>
    public float NightZoomMin => nightZoomMin;
    /// <summary>A turn's angle part is easing (EnterHouseView, ExitHouseView, R3).</summary>
    public bool AngleEasing => turningAngle;
    /// <summary>The distance is easing: a turn's distance part, R3's, or the limits' pull back into range.</summary>
    public bool DistanceEasing => turningDistance;
    /// <summary>1 Nov 2026: how many times a night has opened its first view on Ace (OpenNightAt), this session (labs).</summary>
    public int NightOpenings { get; private set; }
    /// <summary>1 Nov 2026: the brain's default blend is lent to a talk's hand-back right now (HandBackFromTalk; labs).</summary>
    public bool HandingBack => blendIsLent;
    /// <summary>1 Nov 2026: what the last hand-back from a talk was ("the counter talk", "the bins talk"), and when (real time).</summary>
    public string LastTalk => talkWhat;
    public float LastTalkEndedAt => talkEndedAt;
    // The night's own limits apply only while following with the day's framing switched off. Following with the day's
    // framing (the scene's setting), the night comes in to Night Zoom Min everywhere outside (14 Oct); a house view keeps
    // its own; by day nothing changes (24-48 m round the café's middle).
    bool NightFraming => following && !followWithDayFraming;
    float PitchMin => NightFraming ? followPitchMin : framedPitchMin > 0f ? framedPitchMin : 38f;
    // 14 Nov 2026 (the cart across the street): a framing may ask for a lower tilt than the café's 38 degrees (FrameOverhead).
    float framedPitchMin = -1f;
    float PitchMax => NightFraming ? followPitchMax : 68f;
    // 7 Nov 2026 (his N060 of 1 Nov, "how do I zoom in? There's no zooming in"; D2 A: "zoom to 10-12 m while arranging"): while the
    // café is arranged the overhead comes in to ArrangeMode.ZoomMin (10 m: a 25 cm cell about 40 px wide), its middle following
    // the piece (OverheadFocus); by day the 24 m stands. Leaving, the distance eases back into the day's limits (KeepInLimits).
    float DistanceMin => inHouse ? houseDistanceMin : NightFraming ? followDistanceMin : following ? nightZoomMin
                       : ArrangeMode.Active ? Mathf.Min(minimumDistance, ArrangeMode.ZoomMin) : minimumDistance;
    float DistanceMax => inHouse ? houseDistanceMax : NightFraming ? followDistanceMax : maximumDistance;
    Vector3 AceFocus => AceFeet + Vector3.up * followHeight;
    bool AtStation => interactor != null && interactor.IsAtStation;
    // The day intro (12 Oct 2026, Cinematics) owns the screen for its 6-8 s: the view takes no input meanwhile (no V, no look),
    // and the first delta after it is dropped as after any blend, so the player's own view comes back exactly where it was.
    // 24 Oct 2026 (Furniture): except while the café is arranged at closing (ArrangeMode): the world holds still (time scale 0)
    // and the recap is up, but the overhead orbits and zooms as by day.
    bool OverlayOwnsInput => !ArrangeMode.Active && (Time.timeScale <= 0 || DayClock.Instance != null && DayClock.Instance.RecapOwnsInput
        || conversation != null && conversation.InConversation || inspector != null && inspector.IsHoldingItem
        || counterRepair != null && counterRepair.OwnsInput || DayIntro.Playing
        || TitleScreen.Up);   // 26 Oct 2026 (Start screen): the title's own camera has the screen; no V, no look, no locked pointer
    // Pausing or opening the end-of-day recap does not change the camera's
    // presentation. Keep the cutaway consistent until a close-up owns it. The day intro's shots are
    // close-ups too (the storefront seen from the street wants its walls solid and its pendants hung).
    bool OverheadPresentation => !firstPerson && !AtStation
        && !(conversation != null && conversation.InConversation)
        && !(inspector != null && inspector.IsHoldingItem)
        && !(counterRepair != null && counterRepair.OwnsInput)
        && !(DayIntro.Playing && !(DayIntro.Instance != null && DayIntro.Instance.PullingOut));   // the walls open as the pull-out begins (QA, 13 Oct)

    void Awake()
    {
        interactor = GetComponent<PlayerInteractor>();
        conversation = GetComponent<ConversationController>();
        inspector = GetComponent<ItemInspector>();
        counterRepair = GetComponent<CounterRepairView>();
        capsule = GetComponent<CharacterController>();
        movement = GetComponent<PlayerMovement>();
        var main = Camera.main;
        brain = main != null ? main.GetComponent<CinemachineBrain>() : null;
        if (bodyRenderer == null) bodyRenderer = GetComponent<Renderer>();
        bodyWasVisible = bodyRenderer != null && bodyRenderer.enabled;
        wallVisibility = new bool[cutawayWalls.Length];
        for (int i = 0; i < cutawayWalls.Length; i++)
            wallVisibility[i] = cutawayWalls[i] != null && cutawayWalls[i].enabled;
        // Each drawn cut-away wall fades above the sill when it is in the way (see CutawayWall).
        SeeThroughMaterials.Provide(seeThroughShader);
        cuts = new CutawayWall[cutawayWalls.Length];
        for (int i = 0; i < cutawayWalls.Length; i++)
        {
            if (cutawayWalls[i] == null) continue;
            cutawaySkip.Add(cutawayWalls[i]);
            if (!wallVisibility[i]) continue;
            cuts[i] = new CutawayWall(cutawayWalls[i], cutawayHeight, cutawayFeather, cutawayGhost);
            if (!cuts[i].Fades) Debug.Log($"[View] {cutawayWalls[i].name} can't fade ({cuts[i].Problem}), so it hides in the overhead view instead.", cutawayWalls[i]);
        }
        foreach (Renderer fixture in overheadFixtures) if (fixture != null) cutawaySkip.Add(fixture);
        fixtureVisibility = new bool[overheadFixtures.Length];
        for (int i = 0; i < overheadFixtures.Length; i++)
            fixtureVisibility[i] = overheadFixtures[i] != null && overheadFixtures[i].enabled;
        if (isometricCamera != null)
        {
            isoYaw = isometricCamera.transform.eulerAngles.y;
            isoPitch = Mathf.DeltaAngle(0, isometricCamera.transform.eulerAngles.x);
            isoDistance = Mathf.Clamp(Vector3.Distance(isometricCamera.transform.position, isometricFocus), minimumDistance, maximumDistance);
        }
        // Where the controller's R3 returns the overhead view to.
        homeIsoYaw = isoYaw; homeIsoPitch = isoPitch; homeIsoDistance = isoDistance;
        // Let the authored walking camera face the cafe on first entry.
        yaw = firstPersonCamera != null ? firstPersonCamera.transform.eulerAngles.y : isoYaw;
        if (firstPersonCamera != null) firstPersonCamera.Priority = 0;
        if (firstPersonCamera != null) authoredFieldOfView = firstPersonCamera.Lens.FieldOfView;
        ApplyFieldOfView();
    }

    // THE FIELD OF VIEW (16 Nov 2026; Settings › Display; claude/six-answers-2026-11-16.md): the walking first-person camera's lens
    // follows the player's setting (up and down in degrees, 50-80; the scene's 65 the default). Only this camera: the talk, the bench,
    // the counter, the inspect, the drink station and the title keep their own framing. In a lab session the scene's own lens stays,
    // unless a check asks (GameSettings.FieldOfViewForNow), so a lab measures what it always has.
    float authoredFieldOfView = GameSettings.FieldOfViewDefault;

    /// <summary>The walking camera's lens as the setting (or a check) has it now.</summary>
    public void ApplyFieldOfView()
    {
        if (firstPersonCamera == null) return;
        firstPersonCamera.Lens.FieldOfView = GameSettings.FieldOfViewInForce ?? authoredFieldOfView;
    }

    /// <summary>The walking first-person camera's lens now (the checks).</summary>
    public float WalkingFieldOfView => firstPersonCamera != null ? firstPersonCamera.Lens.FieldOfView : 0f;

    /// <summary>Every walking view in the open scenes takes the field of view in force (the setting just changed).</summary>
    public static void ApplyFieldOfViewEverywhere()
    {
        foreach (CafeViewMode view in FindObjectsByType<CafeViewMode>(FindObjectsInactive.Exclude)) view.ApplyFieldOfView();
    }

    // THE WALLS, READIED AHEAD OF TIME (30 Sept 2026, the performance pass)
    // A wall going down for the first time used to search the scene for what hangs on it and make its
    // see-through copies in that very frame: with several walls at once (back from first person) that
    // was a 10 ms hitch in the build. Now the frames right after loading do it, the search first and
    // then one wall a frame, while nobody is looking.
    void Start() => StartCoroutine(PrepareCutawayWalls());

    System.Collections.IEnumerator PrepareCutawayWalls()
    {
        yield return null;
        if (cuts == null) yield break;
        CutawayWall.PrepareCandidates();
        for (int i = 0; i < cuts.Length; i++)
        {
            yield return null;
            if (cuts[i] != null && cuts[i].Wall != null) cuts[i].Prepare(transform, cutawaySkip);
        }
    }

    // Aim help in first person (AimAssist): the view's own state, and what it may draw the crosshair to this frame.
    readonly AimAssist.State aim = new AimAssist.State();
    readonly List<AimAssist.Target> aimTargets = new List<AimAssist.Target>(32);

    /// <summary>The first-person view's aim help as it goes (checks).</summary>
    public AimAssist.State Aim => aim;

    /// <summary>A D-pad step in first person (PlayerInteractor): the view glides to look at <paramref name="point"/>.</summary>
    public void StepAimTo(Vector3 point) => aim.StepTo(point);

    /// <summary>
    /// Ace is walking (1 Nov 2026, the aim help's context): the walking keys or the left stick ask for it, or his legs are
    /// still carrying him (the commanded velocity, flat). A stride past the tables is never an aim.
    /// </summary>
    public bool Walking
    {
        get
        {
            if (movement == null) return false;
            if (movement.WalkIntent.sqrMagnitude > .01f) return true;
            Vector3 v = movement.CommandedVelocity;
            v.y = 0f;
            return v.sqrMagnitude > .0025f;
        }
    }

    /// <summary>Where Ace's eyes are (the first-person camera's place): the conversation is seen from here (12 Oct).</summary>
    public Vector3 EyePoint => Eye;

    // Where the first-person eye is (as RefreshCameraPose puts it).
    Vector3 Eye
    {
        get
        {
            float floorOffset = capsule != null ? capsule.center.y - capsule.height * .5f : -1;
            float crouchDrop = movement != null ? movement.EyeDrop : 0f;
            return transform.position + Vector3.up * (floorOffset + eyeHeight - crouchDrop);
        }
    }

    void Update()
    {
        if (counterRepair == null) counterRepair = GetComponent<CounterRepairView>();
        var keyboard = Keyboard.current;
        var mouse = Mouse.current;
        if (!Application.isFocused || !CanChangeView) { acceptingLook = false; aim.Reset(); return; }
        // V, or the controller's View / Share / Minus button.
        // 24 Oct 2026 (Furniture): no first person while arranging the café (it's placed from the overhead).
        if ((keyboard != null && keyboard.vKey.wasPressedThisFrame || PadInput.Pressed(PadButton.Select)) && !AceSetAside && !ArrangeMode.Active)
        {
            SetFirstPerson(!firstPerson);
            return;
        }
        // A hitch must not turn one held stick into a huge jump.
        float padDelta = Mathf.Min(Time.unscaledDeltaTime, .1f);
        if (firstPerson)
        {
            if (pointerReleased)
            {
                bool clickResume = mouse != null && mouse.leftButton.wasPressedThisFrame && !PointerOverUI();
                // A controller never needs a free cursor: touching a stick resumes looking.
                bool padResume = PadInput.UsingPad
                    && (PadInput.RightStick != Vector2.zero || PadInput.LeftStick != Vector2.zero);
                if (clickResume || padResume)
                { pointerReleased = false; resumedAtFrame = Time.frameCount; RefreshCursor(); }
                acceptingLook = false;
                return;
            }
            if (brain != null && brain.IsBlending)
            {
                // 1 Nov 2026 (his answer a2): a look straight after a talk, dropped here while the view blends back, is logged.
                NoteAfterTalk(LookInput(mouse), "a look, dropped while the view blends back", -1f);
                acceptingLook = false; aim.Reset(); return;
            }
            // Ignore the first delta after a blend, cursor lock or focus change.
            if (!acceptingLook) { acceptingLook = true; return; }
            // The mouse turns the view by the distance it travelled, untouched by the aim help. The player's look
            // sensitivity and invert Y (GameSettings, the phone's Settings) apply on top of the view's own.
            Vector2 delta = mouse != null ? mouse.delta.ReadValue() * lookSensitivity * GameSettings.LookScale : Vector2.zero;
            yaw = Mathf.Repeat(yaw + delta.x, 360);
            pitch = Mathf.Clamp(pitch - delta.y * GameSettings.YSign, -75, 75);
            // The stick is a turn RATE (degrees per second), unlike the mouse's
            // travelled distance, so it is scaled by frame time (and by the player's pad look speed).
            Vector2 stick = PadInput.Curved(PadInput.RightStick);
            float padLook = GameSettings.PadLookScale;
            Vector2 turn = stick == Vector2.zero ? Vector2.zero
                : new Vector2(stick.x * padLookYawSpeed * padLook * padDelta,
                    -stick.y * padLookPitchSpeed * padLook * padDelta * (invertPadLookY ? -1f : 1f) * GameSettings.YSign);
            if (AimAssist.Active && interactor != null)
            {
                // Aim help (a pad only; playtest 3): slower over a target, drawn toward its middle while turning, settled
                // onto it when the stick lets go, and the D-pad's steps (PlayerInteractor asks: StepAimTo).
                // 1 Nov 2026 (his D1, N042 "if I'm walking right here, I don't want it to just get locked"): the help is told
                // whether Ace is walking (the thumb's ask, or his legs still moving) and whether he stands at a station; walking
                // it does nothing, and only at a station does letting go settle (AimAssist.State.SetContext).
                bool moving = stick != Vector2.zero;
                aim.SetContext(Walking, interactor.AtAStation);
                if (aim.WantsTargets(moving)) interactor.AimTargets(aimTargets);
                else aimTargets.Clear();
                Vector2 view = AimAssist.Steer(Eye, new Vector2(yaw, pitch), turn, stick.magnitude, padDelta, aimTargets, aim);
                yaw = Mathf.Repeat(view.x, 360);
                pitch = Mathf.Clamp(view.y, -75, 75);
            }
            else
            {
                aim.Reset();
                yaw = Mathf.Repeat(yaw + turn.x, 360);
                pitch = Mathf.Clamp(pitch + turn.y, -75, 75);
            }
            transform.rotation = Quaternion.Euler(0, yaw, 0);
        }
        else
        {
            // 1 Nov 2026 (his answer a2): what this frame's input did, for the first input after a talk (NoteAfterTalk).
            float distanceWas = isoDistance;
            bool steered = false, zoomed = false;
            if (mouse != null && !PointerOverUI())
            {
                if (mouse.middleButton.isPressed)
                {
                    Vector2 delta = mouse.delta.ReadValue();
                    if (delta != Vector2.zero) { turningAngle = false; steered = true; }   // steering ends the angle part only: the distance eases on
                    isoYaw = InArc(isoYaw + delta.x * .18f * GameSettings.LookScale);
                    isoPitch = Mathf.Clamp(isoPitch + delta.y * .12f * GameSettings.LookScale * GameSettings.YSign, PitchMin, PitchMax);
                }
                float scroll = mouse.scroll.ReadValue().y;
                if (Mathf.Abs(scroll) > .01f && !Barks.Choosing) { Zoom(-Mathf.Clamp(scroll / 120f, -3, 3) * 1.6f); zoomed = true; }   // 20 Oct: while a reply is being chosen the wheel moves the highlight, as by day
            }
            // Controller: right stick orbits and tilts, triggers zoom (RT in,
            // LT out), R3 eases back to the authored overhead angle.
            Vector2 orbit = PadInput.Curved(PadInput.RightStick, 1.4f);
            if (orbit != Vector2.zero)
            {
                turningAngle = false;   // the angle part only (14 Oct): the stick he steers with while walking can't strand the distance
                steered = true;
                isoYaw = InArc(isoYaw + orbit.x * padOrbitSpeed * GameSettings.PadLookScale * padDelta);
                isoPitch = Mathf.Clamp(isoPitch - orbit.y * padTiltSpeed * GameSettings.PadLookScale * padDelta * GameSettings.YSign, PitchMin, PitchMax);
            }
            float zoom = PadInput.RightTrigger - PadInput.LeftTrigger;
            if (Mathf.Abs(zoom) > .01f) { Zoom(-zoom * padZoomSpeed * padDelta); zoomed = true; }
            bool home = PadInput.Pressed(PadButton.RightStickPress);
            if (home) GoHome();
            NoteAfterTalk(zoomed || steered, zoomed ? "a zoom" : "an orbit", distanceWas);
            if (zoomed || steered || home) openingHeld = false;   // 1 Nov 2026: his own view from here on (ReturnFromOpening)
        }
    }

    // Zoom input (the wheel, the triggers): it cancels the distance part of a turn and skips this frame's pull. Clamped to the
    // limits widened to include where the distance is now (14 Oct): it can't push the distance further out of range and never
    // pulls it in. The old hard clamp here was the snap: 8 m to 24 m in one frame the moment he touched a trigger.
    void Zoom(float change)
    {
        zoomedThisFrame = true;
        turningDistance = false;
        if (inHouse) zoomedInside = true;
        float lo = Mathf.Min(DistanceMin, isoDistance), hi = Mathf.Max(DistanceMax, isoDistance);
        isoDistance = Mathf.Clamp(isoDistance + change, lo, hi);
    }

    // R3: home, eased (14 Oct; by day too, so the controller's re-centre reads as one camera language with the house turns).
    // Outside at night home is the day's home that FollowAce carried over; in a house view, the house's own.
    void GoHome() => TurnTo(homeIsoYaw, Mathf.Clamp(homeIsoPitch, PitchMin, PitchMax), Mathf.Clamp(homeIsoDistance, DistanceMin, DistanceMax), HomeTurnSeconds);

    /// <summary>
    /// Turns the overhead camera to a given angle (the same limits as orbiting by
    /// hand). For play-mode checks and scripted views; the player's own orbit
    /// simply continues from here.
    /// </summary>
    public void OrbitTo(float yawDegrees, float pitchDegrees, float distance)
    {
        // A hard set, as before (labs and scripted views): no ease, both parts of any turn ended.
        turningAngle = turningDistance = false;
        openingHeld = false;   // 1 Nov 2026: whoever set it has the view now (the night's first view isn't taken back)
        isoYaw = InArc(yawDegrees);
        isoPitch = Mathf.Clamp(pitchDegrees, PitchMin, PitchMax);
        isoDistance = Mathf.Clamp(distance, DistanceMin, DistanceMax);
        RefreshCameraPose();
    }

    // 10 Nov 2026 (the spine; CartChapter): the overhead orbit can be kept to an arc either side of a bearing (the cart is seen
    // from the street: from behind the shop its roof hides it). A half arc of 180 or more is the whole turn, as the café's is.
    float yawArcCentre, yawArcHalf = 360f;

    /// <summary>The orbit's arc: its middle bearing and how far either side the view may turn (degrees; 180 or more: all the way round).</summary>
    public Vector2 OverheadArc => new Vector2(yawArcCentre, yawArcHalf);

    float InArc(float yawDegrees) => yawArcHalf >= 180f
        ? Mathf.Repeat(yawDegrees, 360f)
        : Mathf.Repeat(yawArcCentre + Mathf.Clamp(Mathf.DeltaAngle(yawArcCentre, yawDegrees), -yawArcHalf, yawArcHalf), 360f);

    /// <summary>
    /// 10 Nov 2026 (the spine; CartChapter): the overhead view framed on another place than the café's middle: what it looks
    /// at, how close and how far it may go, and where it stands now, which is also where R3 brings it back to; and, if asked,
    /// how far either side of that bearing the orbit may turn (<paramref name="yawArc"/>, degrees; left out: all the way round).
    /// The café's own framing is the scene's, and comes back with the scene's reload. A cut (set as the scene comes in, under black).
    /// </summary>
    public void FrameOverhead(Vector3 focus, float distanceMin, float distanceMax, float yawDegrees, float pitchDegrees, float distance, float yawArc = 360f, float lowestPitch = -1f)
    {
        isometricFocus = focus;
        framedPitchMin = lowestPitch;   // (the cart looks across a street at the shop: a lower tilt keeps its door in the picture)
        minimumDistance = Mathf.Max(4f, distanceMin);
        maximumDistance = Mathf.Max(minimumDistance + 1f, distanceMax);
        turningAngle = turningDistance = false;
        openingHeld = false;
        yawArcCentre = Mathf.Repeat(yawDegrees, 360f);
        yawArcHalf = Mathf.Max(1f, yawArc);
        isoYaw = homeIsoYaw = Mathf.Repeat(yawDegrees, 360f);
        isoPitch = homeIsoPitch = Mathf.Clamp(pitchDegrees, PitchMin, PitchMax);
        isoDistance = homeIsoDistance = Mathf.Clamp(distance, DistanceMin, DistanceMax);
        RefreshCameraPose();
    }

    /// <summary>14 Nov 2026 (the cart): what the overhead view looks at moves (the barrow rolling to its pitch; Ace crossing to
    /// his shop at dusk); its bearing, tilt and distance stay the player's.</summary>
    public void MoveOverheadFocus(Vector3 focus)
    {
        isometricFocus = focus;
        RefreshCameraPose();
    }

    /// <summary>
    /// Turns the walking (first-person) view to a heading and tilt. For play-mode checks
    /// and scripted views; the player's own mouse or stick carries on from here.
    /// </summary>
    public void LookTo(float yawDegrees, float pitchDegrees)
    {
        yaw = Mathf.Repeat(yawDegrees, 360);
        pitch = Mathf.Clamp(pitchDegrees, -75, 75);
        if (firstPerson) transform.rotation = Quaternion.Euler(0, yaw, 0);
        RefreshCameraPose();
    }

    /// <summary>
    /// The night walk's overhead camera: on, it follows Ace with the same orbit and zoom
    /// controls. With Follow With Day Framing (the default) the tilt, the zoom and R3's home
    /// carry on from the day's view; without it, following starts closer and steeper, within
    /// the night's own limits. Off, the day's view comes back exactly as it was left. Safe to
    /// call twice.
    /// </summary>
    public void FollowAce(bool on)
    {
        if (on == following) return;
        openingHeld = false;   // 1 Nov 2026: a night's first view belongs to that night
        openingOutAt = -1f;
        if (on)
        {
            dayIsoYaw = isoYaw; dayIsoPitch = isoPitch; dayIsoDistance = isoDistance;
            dayHomeYaw = homeIsoYaw; dayHomePitch = homeIsoPitch; dayHomeDistance = homeIsoDistance;
            turningAngle = turningDistance = false;   // a cut under the night's curtain: whatever the day was easing is over
            following = true;
            // Keep the heading, so the streets stay the way round they were. With the day's
            // framing the tilt and the zoom carry on too: only what the camera looks at changes.
            if (!followWithDayFraming)
            {
                // The night's own framing; R3 comes back here.
                isoPitch = homeIsoPitch = Mathf.Clamp(followStartPitch, followPitchMin, followPitchMax);
                isoDistance = homeIsoDistance = Mathf.Clamp(followStartDistance, followDistanceMin, followDistanceMax);
            }
            followFocus = AceFocus;
            followVelocity = Vector3.zero;
        }
        else
        {
            // The night is over: the day's view comes back, whatever the house view was doing. A cut, under the morning's
            // curtain (NightWalk.End), never an ease.
            inHouse = false;
            zoomedInside = false;
            turningAngle = turningDistance = false;
            following = false;
            isoYaw = dayIsoYaw; isoPitch = dayIsoPitch; isoDistance = dayIsoDistance;
            homeIsoYaw = dayHomeYaw; homeIsoPitch = dayHomePitch; homeIsoDistance = dayHomeDistance;
        }
        RefreshCameraPose();
    }

    /// <summary>
    /// Ace has walked into a house (the break-ins): turn the overhead camera to the given angle over House Turn
    /// Seconds (yaw and tilt in degrees, distance in metres from Ace), and allow closer zoom (House Distance Min/Max).
    /// R3 comes back to this view. Only while following Ace; safe to call twice.
    /// </summary>
    public void EnterHouseView(float yawDegrees, float pitchDegrees, float distance)
    {
        if (!following || inHouse) return;
        // Where the view was going, if it was still on its way back from the last house (so a quick in-and-out doesn't
        // remember a half-way distance as "outside").
        outsideYaw = turningAngle ? turnToYaw : isoYaw;
        outsidePitch = turningAngle ? turnToPitch : isoPitch;
        outsideDistance = turningDistance ? turnToDistance : isoDistance;
        outsideHomeYaw = homeIsoYaw; outsideHomePitch = homeIsoPitch; outsideHomeDistance = homeIsoDistance;
        inHouse = true;
        zoomedInside = false;
        homeIsoYaw = Mathf.Repeat(yawDegrees, 360);
        homeIsoPitch = Mathf.Clamp(pitchDegrees, PitchMin, PitchMax);
        homeIsoDistance = Mathf.Clamp(distance, DistanceMin, DistanceMax);
        TurnTo(homeIsoYaw, homeIsoPitch, homeIsoDistance, houseTurnSeconds);
    }

    /// <summary>
    /// Ace has walked out again: turn back to the angle from before EnterHouseView. The distance goes back too, unless he
    /// zoomed while inside: a zoom he chose stays (14 Oct; "it stays in this close view which is cool"), a zoom the house view
    /// set by itself is undone. Safe to call twice.
    /// </summary>
    public void ExitHouseView()
    {
        if (!inHouse) return;
        inHouse = false;
        homeIsoYaw = outsideHomeYaw; homeIsoPitch = outsideHomePitch; homeIsoDistance = outsideHomeDistance;
        float distance = zoomedInside ? isoDistance : outsideDistance;
        zoomedInside = false;
        TurnTo(outsideYaw, Mathf.Clamp(outsidePitch, PitchMin, PitchMax), Mathf.Clamp(distance, DistanceMin, DistanceMax), houseTurnSeconds);
    }

    /// <summary>
    /// 16 Nov 2026 (Grace's new house is a set of its own: claude/grace-house-kitpass-design-2026-11-16.md §3): Ace has just been
    /// put somewhere far, under the night's black (the blink through her front door). The follow view is where he is now, not on its
    /// way there (Follow Lag's ease would fly the camera 900 m over the city), and a turn under way (the house view's own, just
    /// begun) ends where it was going: a cut, so the first frame of light is the view the player keeps.
    /// </summary>
    public void WarpToAce()
    {
        followFocus = AceFocus;
        followVelocity = Vector3.zero;
        frameOffset = frameOffsetVelocity = keepWanted = Vector3.zero;   // a cut: no aim moved for a stretch carries over (FX6)
        keepShare = 0f;
        if (turningAngle) { isoYaw = Mathf.Repeat(turnToYaw, 360f); isoPitch = turnToPitch; turningAngle = false; }
        if (turningDistance) { isoDistance = turnToDistance; turningDistance = false; }
        RefreshCameraPose();
    }

    // ---------- keeping a stretch of the world in frame (16 Nov 2026, FX6: the scare in the picture) ----------
    //
    // The scare lab's photo 24c (his Mac, 16 Nov, 13:36): Ace in Grace's hall by her front door, she came two treads down her
    // stairs and stopped at the very top of the screen, under the clock window; her "Hello?" was pushed below the window with its
    // tail pointing into it, a voice from the clock. While a beat asks for a stretch of the world to be kept in frame (GraceAtHome:
    // from her feet on the tread she stops on to the point her line is pinned to over her head, from the creak until her lights go
    // off), the view from above moves its aim from Ace toward it by as little as puts it inside the picture's free part (under the
    // HUD's top pieces with room for a line, over the controls line, clear of the sides), with Ace still inside it; where it is in
    // frame already, not at all. Only the aim moves: the angle and the distance stay the player's, and first person never moves by
    // itself. Asked every frame; the frame it isn't asked for, the aim eases back to Ace.

    /// <summary>The most of the way from Ace's aim toward the stretch the aim may go (a share of the way).</summary>
    const float FrameShareMost = .6f;
    /// <summary>Seconds the aim takes to move over, and to come back.</summary>
    const float FrameInSeconds = .8f, FrameOutSeconds = 1f;
    /// <summary>Kept clear, in reference pixels (1080 high): under the HUD's lowest top piece, room for a line over a head; at the
    /// bottom, the controls line; at the sides.</summary>
    const float FrameLineRoom = 96f, FrameBottom = 130f, FrameSide = 60f;
    /// <summary>Where Barks and the mark pin a line, over the point they are given (metres): Ace's own line over his feet.</summary>
    const float LineOverFeet = 2.15f;

    Vector3 keepLow, keepHigh, keepWanted, frameOffset, frameOffsetVelocity;
    int keepAskedFrame = -10;
    float keepShare;
    bool keepLogged;
    readonly List<Rect> framePieces = new List<Rect>();

    /// <summary>
    /// For this frame: keep the stretch from <paramref name="low"/> to <paramref name="high"/> (someone's feet, and the point their
    /// line is pinned to over their head) in the view from above, its aim moved from Ace by as little as that takes and Ace kept in
    /// the picture. Ask every frame it should last; the frame it isn't asked, the aim eases back to Ace. Nothing in first person.
    /// </summary>
    public void KeepInFrame(Vector3 low, Vector3 high)
    {
        keepLow = low;
        keepHigh = high;
        keepAskedFrame = Time.frameCount;
    }

    /// <summary>For the checks: a stretch is asked to be kept in frame (this frame or the last).</summary>
    public bool KeepingInFrame => Time.frameCount - keepAskedFrame <= 1;
    /// <summary>For the checks: how far the aim is moved from Ace now for a stretch kept in frame (metres).</summary>
    public Vector3 FrameOffset => frameOffset;
    /// <summary>For the checks: how far the aim would go to keep the stretch in frame, last worked out (metres; 0: in frame).</summary>
    public float FrameWanted => keepWanted.magnitude;

    // Each frame, before the pose: what the stretch wants worked out while it is asked for, the share eased toward 1 (asked) or 0,
    // and the move itself smoothed so no frame steps (the wanted move changes with Ace's walk and the player's orbit).
    void StepKeepInFrame(float dt)
    {
        // Paused (the pause phone), the beat that asks is paused too and stops asking: the aim holds where it is.
        if (Time.timeScale <= 0f) return;
        bool asked = following && !firstPerson && KeepingInFrame;
        if (asked) keepWanted = WantedFrameOffset(followFocus);
        keepShare = Mathf.MoveTowards(keepShare, asked ? 1f : 0f, dt / (asked ? FrameInSeconds : FrameOutSeconds));
        Vector3 target = keepWanted * Mathf.SmoothStep(0f, 1f, keepShare);
        frameOffset = Vector3.SmoothDamp(frameOffset, target, ref frameOffsetVelocity, .12f, Mathf.Infinity, Mathf.Max(dt, 1e-4f));
        if (keepShare <= 0f && frameOffset.sqrMagnitude < 1e-6f)
        {
            frameOffset = frameOffsetVelocity = keepWanted = Vector3.zero;
            keepLogged = false;
        }
        if (asked && !keepLogged && keepWanted.sqrMagnitude > .01f)
        {
            keepLogged = true;
            Debug.Log($"[View] Keeping a stretch in frame from above: the aim moves {keepWanted.magnitude:0.00} m from Ace toward it " +
                      $"(its middle {Vector3.Distance(followFocus, (keepLow + keepHigh) * .5f):0.0} m away).");
        }
    }

    // The least share of the way from the aim to the stretch's middle that puts both its ends inside the picture's free part; cut
    // back to the most that keeps Ace's feet and his line's point inside too, should that come first (Ace is the player). Moving the
    // aim along that line moves each point on the screen along a straight line (toward the middle for the stretch, away from it for
    // Ace), so each test changes once along the way: a halving search finds each share.
    Vector3 WantedFrameOffset(Vector3 aim)
    {
        if (isometricCamera == null || Screen.width <= 0 || Screen.height <= 0) return Vector3.zero;
        Rect free = FreePart();
        if (free.width <= 0f || free.height <= 0f) return Vector3.zero;
        Quaternion angle = Quaternion.Euler(isoPitch, isoYaw, 0);
        float tanHalf = Mathf.Tan(.5f * Mathf.Clamp(isometricCamera.Lens.FieldOfView, 1f, 170f) * Mathf.Deg2Rad);
        float aspect = (float)Screen.width / Screen.height;
        Vector3 towards = (keepLow + keepHigh) * .5f - aim;
        Vector3 aceLow = AceFeet + Vector3.up * .1f, aceHigh = AceFeet + Vector3.up * LineOverFeet;
        bool In(float share, Vector3 point)
        {
            Vector3 eye = aim + towards * share - angle * Vector3.forward * isoDistance;
            Vector3 c = Quaternion.Inverse(angle) * (point - eye);
            if (c.z < .2f) return false;
            var s = new Vector2((c.x / (c.z * tanHalf * aspect) * .5f + .5f) * Screen.width, (c.y / (c.z * tanHalf) * .5f + .5f) * Screen.height);
            return free.Contains(s);
        }
        bool Stretch(float share) => In(share, keepLow) && In(share, keepHigh);
        bool Ace(float share) => In(share, aceLow) && In(share, aceHigh);
        if (Stretch(0f)) return Vector3.zero;
        float wanted = FrameShareMost;
        if (Stretch(FrameShareMost))
        {
            float lo = 0f, hi = FrameShareMost;
            for (int i = 0; i < 14; i++) { float mid = (lo + hi) * .5f; if (Stretch(mid)) hi = mid; else lo = mid; }
            wanted = Mathf.Min(FrameShareMost, hi + .02f);
        }
        if (!Ace(wanted))
        {
            if (!Ace(0f)) return Vector3.zero;
            float lo = 0f, hi = wanted;
            for (int i = 0; i < 14; i++) { float mid = (lo + hi) * .5f; if (Ace(mid)) lo = mid; else hi = mid; }
            wanted = lo;
        }
        return towards * wanted;
    }

    // The picture's free part, screen pixels from the bottom left: under the HUD's lowest top piece (the clock window) with room for
    // a line over a head, over the controls line, clear of the sides.
    Rect FreePart()
    {
        float w = Screen.width, h = Screen.height, scale = h / 1080f;
        float top = h - 92f * scale;   // Barks' own top reserve, with no HUD up
        framePieces.Clear();
        if (HudCorners.TopPieces(framePieces))
            foreach (Rect piece in framePieces) top = Mathf.Min(top, piece.yMin);
        top -= FrameLineRoom * scale;
        return Rect.MinMaxRect(FrameSide * scale, FrameBottom * scale, w - FrameSide * scale, top);
    }

    // ---------- the night's first view (1 Nov 2026; see the header) ----------

    /// <summary>
    /// The night's first view: Ace has just been put at <paramref name="spot"/> (NightZero: inside the café's back door), under the
    /// night's black. From above, the camera looks at him from inside the room (heading from the room's middle out to him),
    /// at Night Opening Pitch and Distance; in first person he faces the spot's way (the door), Night Opening Look below level.
    /// Both are set, so V shows him either way. A cut, then the player's own control; R3's home stays the day's, and
    /// FollowAce(false) still brings the day's view back in the morning. His note, 1 Nov (N065): "Why did I, the player, have
    /// to rotate the camera all the way just so that I know where Ace is?"
    /// </summary>
    public void OpenNightAt(Transform spot)
    {
        if (spot == null) return;
        Vector3 at = spot.position;
        Vector3 outward = new Vector3(at.x - isometricFocus.x, 0f, at.z - isometricFocus.z);
        float heading = outward.sqrMagnitude > .01f ? Mathf.Atan2(outward.x, outward.z) * Mathf.Rad2Deg : spot.eulerAngles.y;
        turningAngle = turningDistance = false;   // a cut under the black: whatever was easing is over
        // The day's framing (FollowAce kept it), for the way out of the café: see ReturnFromOpening.
        if (!openingHeld) openingFrom = new Vector3(isoYaw, isoPitch, isoDistance);
        openingHeld = following;
        openingOutAt = -1f;
        isoYaw = Mathf.Repeat(heading, 360f);
        isoPitch = Mathf.Clamp(nightOpeningPitch, PitchMin, PitchMax);
        isoDistance = Mathf.Clamp(nightOpeningDistance, DistanceMin, DistanceMax);
        // He was moved, not walked: the point the camera follows is on him at once (no trail across the room behind the black).
        if (following)
        {
            followFocus = AceFocus;
            followVelocity = Vector3.zero;
        }
        // First person: the way the spot faces (Ace was turned to it), looking a little down.
        yaw = Mathf.Repeat(spot.eulerAngles.y, 360f);
        pitch = Mathf.Clamp(nightOpeningLook, -75f, 75f);
        if (firstPerson) transform.rotation = Quaternion.Euler(0, yaw, 0);
        acceptingLook = false;   // the first look after the black is dropped, as after any change of view
        aim.Reset();
        NightOpenings++;
        RefreshCameraPose();
    }

    // The night's first view is for finding Ace in the room. Out of the café with the camera untouched since (no orbit, zoom or
    // R3), the day's heading, tilt and distance come back, as following Ace keeps them (the streets the way round they were;
    // his 29 Sept call: the closer, steeper night view "felt like a different camera"). Into the bins' or a house's view
    // already: that view comes back to the day's framing when it ends. Otherwise after a moment outside (a blink through the
    // back door lands him by the bins, whose view takes over within a quarter second), over R3's half-second turn.
    void ReturnFromOpening()
    {
        if (!following) { openingHeld = false; return; }
        if (AceInsideCafe) { openingOutAt = -1f; return; }
        if (openingOutAt < 0f) openingOutAt = Time.unscaledTime;
        float dayPitch = Mathf.Clamp(openingFrom.y, PitchMin, PitchMax);
        if (inHouse)
        {
            outsideYaw = openingFrom.x;
            outsidePitch = dayPitch;
            outsideDistance = openingFrom.z;
            openingHeld = false;
            return;
        }
        if (Time.unscaledTime - openingOutAt < .4f) return;
        openingHeld = false;
        TurnTo(openingFrom.x, dayPitch, Mathf.Clamp(openingFrom.z, DistanceMin, DistanceMax), HomeTurnSeconds);
    }

    // ---------- the hand-back from a talk (1 Nov 2026; see the header) ----------

    /// <summary>
    /// A talk's camera hands back to the player's view this frame (its priority dropped, or it was switched off: ConversationController.End,
    /// NightZero's reveal at the end of the deal; both in Update, before the brain's LateUpdate takes the change): the brain takes
    /// this one change over Hand Back Blend, then has its own default again from the next frame. The first view input in the next
    /// After Talk Seconds is logged once. <paramref name="what"/> names it for that line ("the counter talk").
    /// </summary>
    public void HandBackFromTalk(string what)
    {
        if (brain == null)
        {
            Camera found = Camera.main;
            brain = found != null ? found.GetComponent<CinemachineBrain>() : null;
        }
        if (brain != null)
        {
            if (!blendIsLent) blendBefore = brain.DefaultBlend;
            blendLent = HandBackBlend;
            brain.DefaultBlend = blendLent;
            blendIsLent = true;
            blendLentFrame = Time.frameCount;
        }
        Camera main = Camera.main;
        talkFrom = main != null ? main.transform.position : Vector3.zero;   // the talk's camera, as the brain last placed it
        talkEndedAt = Time.unscaledTime;
        talkWhat = string.IsNullOrEmpty(what) ? "a talk" : what;
        talkLogged = false;
        worstFrameSinceTalk = 0f;
    }

    // In LateUpdate, before the brain's own (this runs at -100): the brain's default back the frame after the hand-back (the brain
    // took the change in that frame's LateUpdate), so whatever opens next (the counter phone opens the frame after a talk) has the
    // brain's own; and only if nobody else changed it meanwhile (DayIntro lends its own 0 s cut the same way, for its first frame).
    void GiveBlendBack()
    {
        if (!blendIsLent || Time.frameCount <= blendLentFrame) return;
        if (brain != null && SameBlend(brain.DefaultBlend, blendLent)) brain.DefaultBlend = blendBefore;
        blendIsLent = false;
    }

    static bool SameBlend(CinemachineBlendDefinition a, CinemachineBlendDefinition b) => a.Style == b.Style && Mathf.Approximately(a.Time, b.Time);

    static bool LookInput(Mouse mouse) => mouse != null && mouse.delta.ReadValue() != Vector2.zero || PadInput.RightStick != Vector2.zero;

    // The first view input after a talk, once: how long after, what it was and where, how far the screen had come back from the
    // talk's camera to the player's (1 is all the way), the distance before and after (a zoom), and the slowest frame since the
    // talk (a hitch would be a "freeze"). His answer a2 ("it lags or freezes for a moment"): if it comes back, this says which.
    void NoteAfterTalk(bool input, string what, float distanceWas)
    {
        if (!input || talkLogged) return;
        talkLogged = true;
        float since = Time.unscaledTime - talkEndedAt;
        if (since > AfterTalkSeconds) return;
        Camera main = Camera.main;
        CinemachineCamera live = firstPerson ? firstPersonCamera : isometricCamera;
        string way = "?";
        if (main != null && live != null)
        {
            float whole = Vector3.Distance(talkFrom, live.transform.position);
            float left = Vector3.Distance(main.transform.position, live.transform.position);
            way = (whole > .05f ? Mathf.Clamp01(1f - left / whole) * 100f : 100f).ToString("0") + "%";
        }
        string framing = firstPerson ? "first person"
            : $"from above{(inHouse ? ", a house or the bins' view" : following ? ", following Ace" : "")}, {DistanceMin:0}-{DistanceMax:0} m";
        string zoomWords = distanceWas >= 0f ? $"; the distance {distanceWas:0.0} m to {isoDistance:0.0} m" : "";
        Debug.Log($"[View] {since:0.00} s after {talkWhat}: {what} ({framing}); the screen {way} of the way back from the talk's camera" +
                  $"{(brain != null && brain.IsBlending ? ", still blending" : "")}{zoomWords}; the slowest frame since {worstFrameSinceTalk * 1000f:0} ms.");
    }

    // A turn in two parts: the angle over its own seconds (0: at once, as before), the distance eased (EaseDistance).
    void TurnTo(float yawDegrees, float pitchDegrees, float distance, float seconds)
    {
        turnFromYaw = isoYaw; turnFromPitch = isoPitch;
        turnToYaw = Mathf.Repeat(yawDegrees, 360f); turnToPitch = pitchDegrees;
        angleT = 0f;
        angleSeconds = seconds;
        turningAngle = seconds > 0f;
        if (!turningAngle) { isoYaw = turnToYaw; isoPitch = turnToPitch; }
        EaseDistance(distance);
    }

    // The distance part: from where it is, smoothstep over max(0.5 s, 1.5 x the gap / Limit Speed). Smoothstep's steepest
    // slope is 1.5, so the camera never moves faster than Limit Speed (35 m/s); a gap up to 11.7 m takes the half second.
    // Closed form from the ease's own elapsed time (rule 8: his Mac runs at 15-20 fps), never a stepped spring.
    void EaseDistance(float target)
    {
        float gap = Mathf.Abs(target - isoDistance);
        if (gap < .001f) { isoDistance = target; turningDistance = false; return; }
        turnFromDistance = isoDistance;
        turnToDistance = target;
        distanceT = 0f;
        distanceSeconds = Mathf.Max(DistanceEaseLeast, 1.5f * gap / LimitSpeed);
        turningDistance = true;
    }

    void StepTurn(float dt)
    {
        if (turningAngle)
        {
            angleT = Mathf.MoveTowards(angleT, 1f, dt / Mathf.Max(.01f, angleSeconds));
            float t = Mathf.SmoothStep(0f, 1f, angleT);
            isoYaw = Mathf.Repeat(Mathf.LerpAngle(turnFromYaw, turnToYaw, t), 360);
            isoPitch = Mathf.Lerp(turnFromPitch, turnToPitch, t);
            if (angleT >= 1f) turningAngle = false;
        }
        if (turningDistance)
        {
            distanceT = Mathf.MoveTowards(distanceT, 1f, dt / Mathf.Max(.01f, distanceSeconds));
            isoDistance = Mathf.Lerp(turnFromDistance, turnToDistance, Mathf.SmoothStep(0f, 1f, distanceT));
            if (distanceT >= 1f) turningDistance = false;
        }
    }

    // Limits are never applied in one frame (14 Oct, decision 10): a distance outside them, by whatever way it got there,
    // eases back into them as a distance part of its own; one already easing toward a place the limits now forbid is aimed
    // at the limit instead, from where it is (never a jump). A frame with zoom input skips this, so the two never stack.
    void KeepInLimits(float dt)
    {
        if (!zoomedThisFrame)
        {
            float lo = DistanceMin, hi = DistanceMax;
            if (turningDistance)
            {
                if (turnToDistance < lo - .001f || turnToDistance > hi + .001f) EaseDistance(Mathf.Clamp(turnToDistance, lo, hi));
            }
            else if (isoDistance < lo - .001f || isoDistance > hi + .001f) EaseDistance(Mathf.Clamp(isoDistance, lo, hi));
        }
        if (!turningAngle && (isoPitch < PitchMin - .001f || isoPitch > PitchMax + .001f))
            isoPitch = Mathf.MoveTowards(isoPitch, Mathf.Clamp(isoPitch, PitchMin, PitchMax), PitchLimitSpeed * dt);
    }

    // Public so the existing scene recipe and play-mode validation can use the
    // same transition as V; this never forces an exit from a repair or dialog.
    public bool SetFirstPerson(bool enabled)
    {
        if (!CanChangeView || enabled && firstPersonCamera == null || !enabled && isometricCamera == null) return false;
        firstPerson = enabled;
        pointerReleased = false;
        acceptingLook = false;
        resumedAtFrame = Time.frameCount;
        if (firstPerson) transform.rotation = Quaternion.Euler(0, yaw, 0);
        RefreshCameraPose();
        RefreshCursor();
        return true;
    }

    void LateUpdate()
    {
        // Following Ace: trail the capsule by followLag seconds (critically damped, so it
        // settles without overshoot). Paused, it holds still.
        if (following)
            followFocus = followLag <= 0f ? AceFocus
                : Vector3.SmoothDamp(followFocus, AceFocus, ref followVelocity, followLag, Mathf.Infinity, Time.deltaTime);
        // Real time (the pause phone can't strand a turn half way), with a hitch capped as the intro caps it: after a long
        // frame the ease carries on from where it was rather than leaping to its end. The cap is 3/35 s (T20, restated 14 Oct):
        // at most 3 m of the distance's ease in any frame, a hitch included; 15 fps is unchanged.
        float dt = Mathf.Min(Time.unscaledDeltaTime, LongestStep);
        StepTurn(dt);
        KeepInLimits(dt);
        StepKeepInFrame(dt);
        zoomedThisFrame = false;
        // 1 Nov 2026 (a2): the brain's own blend back once it has taken a talk's hand-back; the slowest frame since the talk.
        GiveBlendBack();
        if (!talkLogged) worstFrameSinceTalk = Mathf.Max(worstFrameSinceTalk, Time.unscaledDeltaTime);
        // 1 Nov 2026 (N065): out of the café with the night's first view untouched, the day's framing comes back.
        if (openingHeld) ReturnFromOpening();
        RefreshCameraPose();
        RefreshCursor();
        if (bodyRenderer != null)
            bodyRenderer.enabled = bodyWasVisible && !AtStation && !firstPerson && !BodyStandsIn && !AceSetAside;
        RefreshCutawayWalls();
        RefreshOverheadFixtures();
    }

    void RefreshCameraPose()
    {
        if (firstPersonCamera != null)
        {
            // Player origin is at the capsule centre, not its feet. Crouched (sneaking), the eye drops with Ace's head
            // (the capsule crouches with it from 7 Oct, its feet kept where they are, so the floor stays where it was).
            firstPersonCamera.transform.SetPositionAndRotation(Eye, Quaternion.Euler(pitch, yaw, 0));
            firstPersonCamera.Priority = firstPerson ? 15 : 0;
        }
        if (isometricCamera != null)
        {
            Quaternion angle = Quaternion.Euler(isoPitch, isoYaw, 0);
            isometricCamera.transform.SetPositionAndRotation(OverheadFocus - angle * Vector3.forward * isoDistance, angle);
        }
    }

    void RefreshCursor()
    {
        bool locked = Application.isFocused && !OverlayOwnsInput && (AtStation || firstPerson && !pointerReleased);
        CursorLockMode mode = locked ? CursorLockMode.Locked : CursorLockMode.None;
        if (Cursor.lockState != mode) { Cursor.lockState = mode; acceptingLook = false; }
        // With a controller in hand the mouse arrow is only clutter; views that
        // need a pointer draw the controller's own cursor (PadCursor).
        Cursor.visible = !locked && !PadInput.UsingPad;
    }

    // A wall that hides the room from the overhead camera fades to a ghost above
    // the sill instead of vanishing (CutawayWall). It goes as soon as it is in
    // the way, and only comes back once it has been clearly out of the way
    // (with a margin) for a moment, so it never flickers at the edge.
    void RefreshCutawayWalls()
    {
        if (cuts == null || isometricCamera == null) return;
        Vector3 origin = isometricCamera.transform.position;
        bool overhead = OverheadPresentation;
        // Following Ace outside, a café wall only gives way when it hides Ace (the room
        // behind it is closed and empty); inside, the day's rule shows the room.
        bool aceOutside = following && !AceInsideCafe;
        float dt = Time.unscaledDeltaTime;
        foreach (CutawayWall cut in cuts)
        {
            if (cut == null || cut.Wall == null) continue;
            Bounds full = cut.FullBounds;
            bool blocks = overhead && (aceOutside ? BlocksAce(full, origin) : BlocksInterior(full, origin));
            bool nearly = blocks;
            if (!nearly && overhead && cut.GoingDown)
            {
                Bounds taller = full;
                taller.SetMinMax(full.min, full.max + Vector3.up * cutawayRiseMargin);
                nearly = aceOutside ? BlocksAce(taller, origin) : BlocksInterior(taller, origin);
            }
            cut.Step(overhead, blocks, nearly, dt, cutawaySlideSeconds, cutawayRiseDelay, transform, cutawaySkip);
        }
    }

    // Sightlines to Ace's knees, middle and head.
    bool BlocksAce(Bounds wall, Vector3 origin)
    {
        Vector3 feet = AceFeet;
        return BlocksSightline(wall, origin, feet + Vector3.up * .4f)
            || BlocksSightline(wall, origin, feet + Vector3.up * 1f)
            || BlocksSightline(wall, origin, feet + Vector3.up * 1.7f);
    }

    bool BlocksInterior(Bounds wall, Vector3 origin)
    {
        // A camera being outside a wall does not mean that wall obscures the
        // room: the view may clear its top or its end. Test finite sightlines
        // to the room centre and three points just inside this wall instead.
        // The edge probes keep occupied perimeter seats readable when orbiting.
        Vector3 target = wall.center;
        target.y = isometricFocus.y + .55f;
        bool normalX = wall.size.x < wall.size.z;
        float inward = normalX ? isometricFocus.x - wall.center.x : isometricFocus.z - wall.center.z;
        float direction = inward < 0 ? -1 : 1;
        Vector3 along;
        if (normalX)
        {
            target.x += direction * (wall.extents.x + 1.25f);
            along = Vector3.forward * Mathf.Max(0, wall.extents.z - 1.25f);
        }
        else
        {
            target.z += direction * (wall.extents.z + 1.25f);
            along = Vector3.right * Mathf.Max(0, wall.extents.x - 1.25f);
        }
        return BlocksSightline(wall, origin, isometricFocus)
            || BlocksSightline(wall, origin, target)
            || BlocksSightline(wall, origin, target - along)
            || BlocksSightline(wall, origin, target + along)
            // 7 Nov 2026: arranging close up, the wall between the camera and the piece gives way too (the view's middle moved).
            || ArrangeMode.FocusLent && BlocksSightline(wall, origin, ArrangeMode.Instance.ViewFocus);
    }

    static bool BlocksSightline(Bounds wall, Vector3 origin, Vector3 target)
    {
        Vector3 segment = target - origin;
        float length = segment.magnitude;
        return length > .01f && wall.IntersectRay(new Ray(origin, segment / length), out float hitDistance)
            && hitDistance < length - .02f;
    }

    void RefreshOverheadFixtures()
    {
        if (fixtureVisibility == null) return;
        bool overhead = OverheadPresentation;
        for (int i = 0; i < Mathf.Min(overheadFixtures.Length, fixtureVisibility.Length); i++)
            if (overheadFixtures[i] != null)
                overheadFixtures[i].enabled = fixtureVisibility[i] && !overhead;
    }

    // ---------- one render as the roof's home view shows the café (29 Nov 2026, "the café is the baby": CafeAlbum) ----------

    /// <summary>
    /// One render by <paramref name="camera"/> (a camera of the caller's own, switched off, its target set) of the café as the
    /// roof's home view shows it, whatever is on the screen now: first person, a view turned to look from behind, a zoom. The
    /// camera is put where R3 brings the roof camera home (the day's home turn, tilt and distance round the café's middle) with
    /// the roof camera's own lens. For that one render the ceiling's pieces are not drawn (Overhead Fixtures: the roof view hides
    /// them, first person hangs them, and from above they would lie across the room), a wall that has faded to its ghost is drawn
    /// whole (its see-through copy with every dot kept), and Ace's body is drawn (AceBody.DrawnFor: first person hides it). All
    /// of it is put back exactly as it was before this returns, so nothing the player sees changes. Returns how many ceiling
    /// pieces were hanging and were kept out of the render (0 when the roof view is on screen: they are hidden already), or -1
    /// when nothing was rendered (no camera given, or the scene has no roof camera).
    /// </summary>
    public int RenderFromTheRoofAtHome(Camera camera)
    {
        if (camera == null || isometricCamera == null) return -1;
        // Home is the day's own while the night follows Ace (FollowAce kept it; a house view changes homeIso*).
        float homeYaw = following ? dayHomeYaw : homeIsoYaw, homePitch = following ? dayHomePitch : homeIsoPitch;
        float homeDistance = following ? dayHomeDistance : homeIsoDistance;
        Quaternion angle = Quaternion.Euler(homePitch, homeYaw, 0);
        camera.transform.SetPositionAndRotation(isometricFocus - angle * Vector3.forward * homeDistance, angle);
        camera.fieldOfView = Mathf.Clamp(isometricCamera.Lens.FieldOfView, 1f, 170f);
        int keptOut = 0;
        var forcedOff = new bool[overheadFixtures.Length];
        for (int i = 0; i < overheadFixtures.Length; i++)
        {
            Renderer fixture = overheadFixtures[i];
            if (fixture == null) continue;
            forcedOff[i] = fixture.forceRenderingOff;
            if (fixture.enabled && !fixture.forceRenderingOff && fixture.gameObject.activeInHierarchy) keptOut++;
            fixture.forceRenderingOff = true;
        }
        if (cuts != null)
            foreach (CutawayWall cut in cuts) ShowCutForARender(cut, 1f);
        try
        {
            AceBody body = GetComponent<AceBody>();
            if (body != null) body.DrawnFor(camera.Render);
            else camera.Render();
        }
        finally
        {
            if (cuts != null)
                foreach (CutawayWall cut in cuts) ShowCutForARender(cut, cut != null ? cut.Keep : 1f);
            for (int i = 0; i < overheadFixtures.Length; i++)
                if (overheadFixtures[i] != null) overheadFixtures[i].forceRenderingOff = forcedOff[i];
        }
        return keptOut;
    }

    // A wall wearing its see-through copy (down, or on its way): how much of it above the sill is drawn, set as CutawayWall sets
    // it (SeeThroughMaterials.Show on the wall and on what hangs on it). A wall as built, or one that hides instead of fading,
    // is left alone.
    static void ShowCutForARender(CutawayWall cut, float keep)
    {
        if (cut == null || cut.Wall == null || !cut.Fades || !cut.Worn) return;
        SeeThroughMaterials.Show(cut.Wall, keep, cut.SillTop, cut.GhostFrom);
        foreach (Renderer decor in cut.Decor) SeeThroughMaterials.Show(decor, keep, cut.SillTop, cut.GhostFrom);
    }

    static bool PointerOverUI() => EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
    void OnApplicationFocus(bool focused) { acceptingLook = false; if (!focused) { Cursor.lockState = CursorLockMode.None; Cursor.visible = true; } }
    void OnDisable()
    {
        // 1 Nov 2026: a talk's hand-back blend never outlives the view (the brain has its own default back).
        if (blendIsLent && brain != null && SameBlend(brain.DefaultBlend, blendLent)) brain.DefaultBlend = blendBefore;
        blendIsLent = false;
        if (firstPersonCamera != null) firstPersonCamera.Priority = 0;
        if (bodyRenderer != null) bodyRenderer.enabled = bodyWasVisible;
        if (cuts != null)
            foreach (CutawayWall cut in cuts) cut?.Restore();
        if (wallVisibility != null)
            for (int i = 0; i < Mathf.Min(cutawayWalls.Length, wallVisibility.Length); i++)
                if (cutawayWalls[i] != null) cutawayWalls[i].enabled = wallVisibility[i];
        if (fixtureVisibility != null)
            for (int i = 0; i < Mathf.Min(overheadFixtures.Length, fixtureVisibility.Length); i++)
                if (overheadFixtures[i] != null) overheadFixtures[i].enabled = fixtureVisibility[i];
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    void OnDestroy()
    {
        if (cuts == null) return;
        foreach (CutawayWall cut in cuts) cut?.Dispose();
        cuts = null;
    }
}
