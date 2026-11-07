using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;

// ---------------------------------------------------------------------------
// GRACE AT HOME AT NIGHT (break-ins chunk C, 6 Oct 2026; claude/chunk-c-grace-at-home-plan.md, all as Mansoor took it;
// the numbers are claude/break-ins-spec.md §6's)
//
// His playtest: stealing her cups, "she just stays right at the door ... I faced right through her". The day visitor
// frozen in her doorway was fixed first (989f043); this is the rest: at night she is home, and the house is hers.
//
// Her night (GraceNight has the times): her armchair and the TV from 11 PM, the kettle at 11:35 and again at 12:30, up to
// bed at 1:20 (the TV and her lamp off, the landing light on the way up, her bedside lamp on, the doors shut behind her),
// her lamp off at 1:40, a glass of water at 2:40 (her lamp, the doors, the landing light, down to the sink and back), asleep
// again. Thursdays she's out till 1:30 AM, comes home along the pavement and in at her front door, makes tea, and is in
// bed by 1:50. The street reads it all from her windows: the front window lit (the TV flickering through it), then a
// bedroom bay, then dark (NightHomes lights her bays as her bedside lamp says; her front window's curtains glow while the
// front room's lamp is on).
//
// Playtest 4 (10 Oct 2026; the veteran at 12:19 AM: "From the night overhead I can't pick out her window, or tell whether
// it's lit or dark"; the first hour: "at night the saffron house looks brown", no marker for her step): from the overhead
// her street wall is seen edge on, so her windows' light now falls where the camera does look, on her pavement. A porch
// light under the bay over her door, on all night every night (her house, her step and Barnaby on it); her front room's
// light out of her front window onto the pavement while her standard lamp is on, the TV's colour jumping in it; her
// bedroom's out of the bay while her bedside lamp is on (Fixit Fidget > Playtest 4 > Night > 1 puts the three lights in).
// They are outside her walls and none of them is one of her lamps: what she sees by (7 m lit, 3 m dark) is unchanged. And
// Listens: where a noise can be heard (inside her walls while she's home), the only place the noise rings show (NoiseRings).
//
// Her body: the café's patron body in her own look, put in her house at nightfall the way the man at the bins is put in
// his dumpster (no brain, no navigation: she walks the house's set ways, GraceHouseMap, with the café's walk, and sits in
// her armchair with the café's sit). In bed her body is put away and the slept-in quilt shows her.
//
// Her eyes and ears (only for Ace inside her house): she sees in a 110° cone, 7 m where it's lit and 3 m where it isn't,
// walls and furniture in the way (rays twice a second, at two points on Ace's capsule: its head and its chest, so a crouch
// behind anything 1.1 m tall hides Ace from more than about 1.5 m); watching TV, only the 60° toward the screen, at half
// the rate.
// She hears what Ace's steps already send (NightNoise: walking 4 m, sneaking 1 m), the rustle of taking something
// indoors (3 m), the creaky treads (one on each flight) and her bedroom doors opened at a walk (5 m). Her mark (the "?"
// beside her head, NoticeMark) fills as GraceNight says: at a third "Hm?", she stops and looks where she noticed Ace;
// with it at half or more and Ace gone from her view she comes to look there (from a spot that sees the place: round any
// cover in the way), looks round, and goes back to what she was doing; full, she has caught Ace ("Ace?! What on earth—",
// and the night ends on "Caught.": NightCycle.Caught). Asleep she sees nothing; a loud sound near her wakes her for 20 s:
// her lamp on, "Hello?", a look round from her bed.
//
// Her front window (12 Oct 2026; playtest 4's ★1, the veteran: "on the route a careful player takes ... there is no
// nerve"; the Producer's pick: "Grace sees out of her front window", her existing sight, no new rule). Her eyes now reach
// outside her walls too: Ace in front of her house, within 7.5 m of her street wall, is looked at like Ace indoors (the
// same cone, rates and ranges), lit by her porch light and her front window's light on the pavement (LitOutside: a spot's
// pool, as her lamps' pools are read inside), with the same rays: her walls, the pier between her door and her window, her
// shut door and her two curtain panels block; the clear glass of her front window doesn't (the night gives the pane a
// collider of its own, by name: GraceHouse.FrontGlassName). The scene's geometry decides the rest, and it is narrow: from
// her armchair the window is 66°-145° off her TV (her TV slice is ±30°), the drapes leave a 0.94 m slot of clear glass
// (X 3.29-4.23), and her step itself is behind the pier (X 1.76-2.64) from everywhere in the room. In her old routine she
// faced the street for half a second a night. So on her way back from the kettle with her tea she now stands at her front
// window a moment before she sits down (windowSeconds, about 8 s: 11:49-11:59 PM and 12:44-12:54 AM): the minutes the
// pavement in front of her door (1-3 m out, under her porch light) and the near road are watched. She stands at the
// window's north end, by the drape (the map's spot, where her furniture leaves room), so straight out of it there is only
// the drape: she looks out through the window's two clear middle lights, toward the pavement in front of her door and the
// road beyond it (StreetAhead, about 32° off straight out), and her 110° cone takes in the pavement from the north end of
// her bay to well past her door. Pressed against her door, Ace is out of her sight; out on the pavement in front of it,
// "Hm?" in about 0.7 s and caught in about 2 s standing, twice that crouched where the glass shows him. (By the geometry, a
// step back from her door the line from her eye to a crouched head meets her window's transom rail, about 1.3 m up, unless
// her eye is over about 1.75 m, and the line to a crouched chest meets the rail too or runs through her railing's bars: at her
// eye's usual 1.67-1.71 m a crouched Ace there is hidden, or glimpsed between the bars. About 2 m out the glass shows his
// head over the rail. The window lab, 1 Nov 2026.) Her ears are unchanged (inside her walls only:
// her step is 4.0-4.3 m from her chair, at the very edge
// of a walking step's 4 m, so hearing it would be luck, not a rule). Seen outside at "Hm?" she looks toward the window as
// she looks toward anything; past half she comes to the glass to look (her existing search, from the window spot); full,
// she comes to the glass (or stays at her door), says it from there, Ace held from the moment she saw him, and the night
// ends on "Caught." as inside (NightCycle.Caught, which says where she saw Ace from).
//
// Ace hides behind her furniture, crouched (playtest 3 session 5, 9 Oct 2026: "the hide buttons out"; her breakfast bar and
// the boxes at the foot of her bed are the cover, claude/playtest-3-sessions-2-6-plan.md §6.1), and opens her bedroom doors
// (BedroomDoorsZone: at a walk at once, with a creak; sneaking, slowly and quietly). The cupboard under the stairs and her
// wardrobe are no longer places to hide: the wardrobe is 0.635 m deep, too shallow for Ace, and a button that hides Ace
// got him caught. Hiding (HidingPlace, Hide, ComeOut) stays for a real closet with a door, if one ever comes; nothing
// makes a place to hide tonight.
//
// ROUND 4 (7 Nov 2026; his n7 pick a, a7, D13b A):
//   * At arm's length she notices Ace (D13b A, the integrator's question after clip r3943 of 1 Nov: she passed a metre from Ace,
//     side-on, and nothing happened), inside her cone or not, unless Ace is behind her and sneaking: an awake Grace with Ace
//     within ArmsLength of her, on her floor, nothing solid between, is looked at as if close up (her mark fills about 1 s lit,
//     3 s dark, half as fast sneaking or while the TV has her). Behind her (more than BehindFrom off her front) and sneaking,
//     she doesn't. Asleep she sees nothing, as before.
//   * The scare on the way out (NightScare has the rules): once a night Ace goes into her house, between taking the thing and
//     her door, a creak, the landing light, footsteps on the stairs: she comes down to the half landing, looks down the
//     stairwell, "Hello?", listens, and goes back up; the light goes off about 10 s after the creak. A step of her routine
//     (TheScare), like her glass of water, so whatever she hears meanwhile pauses it and her ears and eyes decide the rest.
//     The take is the rustle (Heard). Her footsteps on the stairs are heard (the soft creak, ScareSteps) the whole way.
//   * When she catches Ace, why (the Caught card says it, NightCycle.Caught): she heard Ace (a sound brought her) or saw Ace,
//     and where (RoomOf: in her kitchen, on her stairs...); the night's record keeps it for her cold day (NightLedger.CaughtBy).
//
// While Ace is elsewhere nothing here costs more than her timeline and her walk. Nothing new allocates a frame.
// Built by Fixit Fidget > Night > Break-ins 6 - Put Grace at home (GraceAtHomeSteps), on her rooms' root beside GraceHouse.
// ---------------------------------------------------------------------------
[DisallowMultipleComponent]
[DefaultExecutionOrder(30)]   // after NightWalk (0) moves the clock on; before her body's look and city body (120, 150)
public sealed class GraceAtHome : MonoBehaviour
{
    [Header("Built by Fixit Fidget > Night > Break-ins 6 - Put Grace at home")]
    public GraceHouse house;
    [Tooltip("Her look at night: her stand-in look by day (Character_BusinessWoman), a city look nobody else wears.")]
    public GameObject look;
    public Light standardLamp, bedsideLamp, landingLight, kitchenLight;
    [Tooltip("The TV's light over the front room (night only; it flickers while the TV is on).")]
    public Light tvLight;
    [Tooltip("The TV: its screen glows while it's on.")]
    public Renderer tv;
    [Tooltip("Her front window's curtains: they glow toward the street while the front room's lamp is on.")]
    public Renderer frontCurtains;
    public GameObject quiltMade, quiltAsleep;
    [Tooltip("The bedroom doors' hinges (Bedroom door, west leaf / east leaf).")]
    public Transform westLeaf, eastLeaf;
    public float westClosedYaw = 0f, westOpenYaw = 175f, eastClosedYaw = 180f, eastOpenYaw = 5f;
    [Tooltip("Her armchair (GH_Armchair): she sits back into it, facing the TV.")]
    public Transform armchair;
    [Tooltip("What Break-ins 6 added to the scene (the TV's light, the slept-in quilt): taken out with her.")]
    [HideInInspector] public GameObject[] addedByStep = Array.Empty<GameObject>();

    [Header("Her house from the street (playtest 4: Fixit Fidget > Playtest 4 > Night > 1)")]
    [Tooltip("A downlight under the bay over her front door: on all night, every night, off by day. Her house, her step and " +
             "Barnaby on it read from the street. Not one of her lamps: she doesn't see by it.")]
    public Light porchLight;
    [Tooltip("Her front room's light falling out of her front window onto the pavement: on while her standard lamp is, the " +
             "TV's colour jumping in it while the TV is on. Not one of her lamps: she doesn't see by it.")]
    public Light frontSpill;
    [Tooltip("Her bedroom's light falling out of the bay onto the pavement: on while her bedside lamp is. Not one of her lamps.")]
    public Light bedroomSpill;

    [Header("Her front window (playtest 4's ★1, 12 Oct 2026)")]
    [Tooltip("On her way back from the kettle with her tea she stands at her front window this long (seconds) before she sits down, " +
             "looking out at the street: the minutes the pavement in front of her door is watched. 0: straight back to her chair, " +
             "and her eyes never rest on the street.")]
    [Range(0f, 30f)] public float windowSeconds = 8f;

    [Header("Her pace")]
    [Range(.5f, 1.6f)] public float walkSpeed = 1.2f;
    [Range(.3f, 1.2f)] public float stairsSpeed = .85f;
    [Range(90f, 720f)] public float turnSpeed = 320f;

    [Header("Thursdays: home along the pavement")]
    [Tooltip("Her way home (world points, the far end first, ending on the pavement level with her door): from the corner the " +
             "dusty rose house's neighbour comes round (NightWalk), down the street side of the pavement, clear of the stoops' " +
             "railings and the signal post at her corner (the Thursday check walks it with a capsule her size). She appears at the " +
             "nearest point of it the camera can't see, timed to be at her door at 1:30.")]
    public Vector3[] wayHome = { new Vector3(-15.9f, -.02f, 19.4f), new Vector3(-15f, -.02f, 18f), new Vector3(-15f, -.02f, -3.6f) };

    // ---- where things are, in plan metres (GraceHouseSteps; Tools/Blender/plan_v2.py AS_BUILT) ----
    static readonly Vector3 TvScreen = new Vector3(5.10f, 2.83f, .80f);
    static readonly Vector3 KettleTop = new Vector3(3.385f, .42f, 1.0f);
    static readonly Vector3 SinkTap = new Vector3(4.16f, .30f, 1.0f);
    static readonly Vector3 BedMiddle = new Vector3(4.41f, 3.28f, 2.95f);
    static readonly Vector3 DoorsMiddle = new Vector3(3.05f, 1.51f, 3.40f);
    static readonly Vector3 Pillow = new Vector3(5.05f, 3.28f, 3.15f);       // her eyes in bed (sat up a little)
    static readonly Vector3 RoomFromBed = new Vector3(3.0f, 2.2f, 3.2f);     // the way she looks from her bed
    static readonly Vector3 StoopFront = new Vector3(1.11f, 5.30f, 0f), StoopTop = new Vector3(1.11f, 4.55f, 0f);
    // The creaky treads: the upper flight's fourth (within 5 m of her pillow), the lower flight's third (just out of it).
    static readonly Vector3 UpperCreak = new Vector3(2.24f, .70f, 2.0f), LowerCreak = new Vector3(.70f, 2.00f, .60f);
    // The bedroom doorway, Ace's way through her doors: middle and size (X, Y, Z) in plan metres.
    static readonly Vector3 DoorwayMiddle = new Vector3(3.05f, 1.51f, 3.50f), DoorwaySize = new Vector3(1.40f, 1.60f, 2.2f);
    const float SoftCreak = 2.5f;          // a creaky tread under a sneaking foot: heard this far (not as far as her pillow)
    const float LookEvery = .5f;           // her eyes look twice a second
    // Where on Ace's capsule she looks: its head, this far under its top, and its chest, this much of its height up (1.8 and
    // 1.1 m standing, 0.8 and 0.55 m crouched: claude/playtest-3-sessions-2-6-plan.md §6.1).
    const float HeadUnderTop = .20f, ChestUp = .55f;
    // Coming to look: the spots within this of the place (metres, flat) that see it, a crouched head there (0.8 m) from a
    // standing eye (1.6 m) over whatever stands between.
    const float LookFromReach = 3.5f, StandingEye = 1.6f, CrouchedHead = .8f;
    const float InBedBeforeLampOff = 4f;   // seconds in bed before her lamp goes off, at the earliest
    /// <summary>
    /// Round 4 (D13b A): within this (metres, flat, on her floor) an awake Grace notices Ace whatever her cone, unless Ace is
    /// behind her (more than BehindFrom degrees off her front) and sneaking. A long arm's reach: her capsule and Ace's touch at
    /// about 0.6 m, so this is a step away.
    /// </summary>
    public const float ArmsLength = .9f, BehindFrom = 120f;
    // The scare: where she stops on her stairs (the half landing at the foot of the upper flight), and what she looks at from
    // there (the foot of the stairs, toward her front door); the gap between her footsteps on the stairs (seconds).
    static readonly Vector3 FootOfTheStairs = new Vector3(.72f, 3.05f, 0f);
    const float ScareStepEvery = .42f;
    static readonly GraceNight.Step[] OutAll = { new GraceNight.Step(23f, GraceNight.Act.Out) };

    // ---- her front window, in plan metres, read from the scene and the house's meshes (12 Oct 2026) ----
    // The opening cut through her street wall (GraceHouseSteps; the lining's inside face at Y 4.02, the shell's outside face at
    // 4.11); the pane in front of the shell (Y 4.175-4.225: clear glass, hers to look through); its cream trim 10 cm deep in
    // front of the glass (Y 4.195-4.295): a 9 cm jamb each side, a 4.5 cm mullion up the middle, a 6.5 cm transom rail at
    // 1.3 m, which divide the window into four lights and block a grazing look along the wall; her two curtain panels (Break-ins
    // 1 and 5), hanging 0.5 m wide at each side at Y 4.22-4.24, which leave the two middle lights clear (X 3.29-3.74 and
    // 3.78-4.23); her door; her pavement's height.
    public const float StreetWallInside = 4.02f, StreetWallOutside = 4.11f, GlassY = 4.20f, TrimFrom = 4.195f, TrimTo = 4.295f, DrapesY = 4.23f;
    public const float WindowSouth = 2.635f, WindowNorth = 4.885f, WindowSill = .605f, WindowHead = 2.055f;
    public const float JambSouthFrom = 2.59f, JambSouthTo = 2.68f, JambNorthFrom = 4.84f, JambNorthTo = 4.93f;
    public const float MullionFrom = 3.738f, MullionTo = 3.783f, TransomFrom = 1.297f, TransomTo = 1.363f;
    public const float DrapeSouthFrom = 2.792f, DrapeSouthTo = 3.287f, DrapeNorthFrom = 4.233f, DrapeNorthTo = 4.728f, DrapeBottom = .655f, DrapeTop = 2.005f;
    public const float DoorSouth = .46f, DoorNorth = 1.76f, DoorHead = 2.19f;
    /// <summary>How far in front of her street wall Ace is hers to look at (metres); her eyes' own 7 m lit / 3 m dark do the rest.</summary>
    public const float OutsideReach = 7.5f;
    /// <summary>Her pavement, under her ground floor (plan metres).</summary>
    public const float Pavement = -.15f;
    /// <summary>
    /// What she looks at from her front window (plan metres): the road in front of her door. Her spot at the window is at
    /// its north end, behind the north drape (where her armchair, her sideboard and her coat stand leave room), so straight
    /// out of it there is only the drape; she looks out through the two clear middle lights, down toward her door, about 32°
    /// off straight out, and her 110° cone then reaches from the north end of her bay to well past her door (the pavement
    /// a pace from her door is 26-30° off her middle, 2 m out in front of it 20-22°, under her window 9-11°).
    /// </summary>
    public static readonly Vector3 StreetAhead = new Vector3(1.11f, 9.0f, 0f);
    // How long she may take to come to the glass when she has caught Ace outside before she says it from wherever she has
    // got to; and how far out her search looks from.
    const float CatchWalkLimit = 4f, LookFromReachOutside = 6f;

    public enum Mood { Calm, Looking, Searching, Woken, Caught }
    /// <summary>What the line she saw Ace along crossed: nothing (Ace indoors), the clear glass of her front window, her open
    /// doorway; or, for a line that would be blocked, the wall, the pier or a drape (ThroughTheFrontWall).</summary>
    public enum Through { Inside, Window, Door, Wall }
    enum Pose { Standing, SittingDown, Seated, StandingUp, InBed }
    enum Station { Away, Armchair, Kettle, InBed, Asleep }

    public static GraceAtHome Instance { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() => Instance = null;

    // ---- for checks and reports ----
    public bool NightOn => nightOn;
    public bool Home => nightOn && body != null && !away;
    public bool Away => !nightOn || away;
    public bool InBed => pose == Pose.InBed;
    public bool Seated => pose == Pose.Seated;
    public bool Asleep => Home && station == Station.Asleep && pose == Pose.InBed && mood != Mood.Woken;
    public bool WatchingTv => Home && pose == Pose.Seated && station == Station.Armchair && tvOn && mood == Mood.Calm;
    public bool Walking => walkingNow;
    public bool OnTheStreet => street;
    public Mood Now => mood;
    public float Mark => mark;
    public bool SeesAce => seeing;
    /// <summary>
    /// The last time she saw Ace (her look, twice a second): her eye as it was, and the point on Ace's capsule she saw it by
    /// (its head, or else its chest), world. For the checks: the cover check measures that very line against her bar as
    /// drawn (playtest 4: a line from 1.6 m straight over her feet isn't the one she looks along).
    /// </summary>
    public Vector3 SawFromEye { get; private set; }
    public Vector3 SawPoint { get; private set; }
    /// <summary>What that line crossed: nothing (Ace indoors), her front window's clear glass, or her open doorway.</summary>
    public Through SawThrough => sawThrough;
    /// <summary>Her last look saw Ace outside her walls (through her front window or her open door).</summary>
    public bool SeesOutside => seeing && seeingOutside;
    /// <summary>Looks (twice a second) that saw Ace outside her walls, this night.</summary>
    public int OutsideSightings { get; private set; }
    /// <summary>Catches of Ace outside her walls (through her window or her door), this night.</summary>
    public int OutsideCatches { get; private set; }
    /// <summary>She stands at her front window with her tea, looking out (her routine's pause on the way back from the kettle).</summary>
    public bool AtTheWindow { get; private set; }
    /// <summary>How often her routine has brought her to her front window, this night.</summary>
    public int WindowLooks { get; private set; }
    /// <summary>She has caught Ace outside and is on her way to the glass (or her door) to say it; the night ends once she has.</summary>
    public bool Catching => mood == Mood.Caught && catching;
    /// <summary>Ace's feet where she last saw Ace (world).</summary>
    public Vector3 LastSeenFeet => lastSeen;
    /// <summary>Where her eyes are now (world): her head bone a little forward, or her pillow in bed. For the checks, which work
    /// out from it what the glass should show her (ThroughTheFrontWall) before they put Ace there.</summary>
    public Vector3 EyeNow => body == null ? (house != null ? W(Pillow) : transform.position) : Eye(out _, out _, out _);
    public bool TvOn => tvOn;
    public bool DoorsShut => doors <= 0f && doorsTo <= 0f;
    public bool DoorsOpen => doors >= 1f && doorsTo >= 1f;
    public bool AceHidden => hiddenIn != null;
    public BedroomDoorsZone DoorsZone => doorsZone;
    public Transform Body => body != null ? body.transform : null;
    /// <summary>Where she is (plan metres: X north, Y to the street, Z up).</summary>
    public Vector3 Feet => feet;
    /// <summary>The house spot she's at or last passed (GraceHouseMap), or -1.</summary>
    public int Spot => lastSpot;
    public GraceNight.Act Step => plan != null && stepNow >= 0 && stepNow < plan.Length ? plan[stepNow].act : GraceNight.Act.Out;
    public bool Thursday => plan == GraceNight.Thursday;
    public int Notices { get; private set; }
    public int Searches { get; private set; }
    public int Wakes { get; private set; }
    public int Hides { get; private set; }
    public int Creaks { get; private set; }
    public int CreakyOpens { get; private set; }
    public int QuietOpens { get; private set; }
    public int SoundsHeard { get; private set; }
    public int Catches { get; private set; }
    /// <summary>Round 4 (D13b A): looks that saw Ace at arm's length outside her cone, this night.</summary>
    public int ArmsLengthNotices { get; private set; }
    /// <summary>Round 4: the scare on the way out is playing now (from the creak until she's back in bed).</summary>
    public bool ScareOn => scareOn;
    /// <summary>Scares played this night, and whether the one playing (or the last) was the teaching one ("Hold still.").</summary>
    public int ScaresTonight { get; private set; }
    public bool ScareTeaching => scareTeaching;
    /// <summary>When the scare's creak came, when the landing light went on, and when off (Time.time; -1 not yet).</summary>
    public float ScareStartedAt { get; private set; } = -1f;
    public float LandingLitAt { get; private set; } = -1f;
    public float LandingDarkAt { get; private set; } = -1f;
    /// <summary>The first scare's Now line is up: from the creak until the landing light goes off (NightCycle.NowLine).</summary>
    public bool HoldStillShowing => scareOn && scareTeaching && LandingDarkAt < ScareStartedAt;
    /// <summary>When Ace took a thing in her house tonight (the rustle; Time.time), or -1.</summary>
    public float TookAt => tookAt;
    /// <summary>When the scare is due tonight (Time.time), or -1: none due (nothing taken yet, or it has played).</summary>
    public float ScareDueAt => scareAt;
    /// <summary>The last catch: whether a sound brought her (the card says she heard Ace), and the room she saw Ace in.</summary>
    public bool CaughtHeard { get; private set; }
    public string CaughtRoom { get; private set; } = "";
    public NoiseKind LastHeard { get; private set; }
    /// <summary>What woke her last (asleep, a loud sound near her).</summary>
    public NoiseKind WokeTo { get; private set; }
    public float SearchedNearest { get; private set; } = float.MaxValue;
    /// <summary>The spot she last came to look from (GraceHouseMap), or -1.</summary>
    public int SearchedFrom { get; private set; } = -1;
    public string Why { get; private set; } = "";

    // ---- the night ----
    bool nightOn, away, street, outAllNight;
    GraceNight.Step[] plan;
    int stepNow = -1, stepDone = -1, jumpsSeen;
    float hour;
    Station station = Station.Away;
    Mood mood = Mood.Calm;
    readonly Stack<IEnumerator> routine = new Stack<IEnumerator>();
    readonly Stack<IEnumerator> search = new Stack<IEnumerator>();

    // ---- her body ----
    GameObject body;
    Animator animator;
    PolygonNpcVisual visual;
    NpcLookAt lookAt;
    NpcBeats beats;
    NpcPosture spine;
    NpcSeating seating;
    NpcLocomotion locomotion;
    Transform voice;
    Renderer[] bodyParts = Array.Empty<Renderer>();
    GameObject partsOf;
    bool bodyDrawn = true, hasWalkRate, hasWalking, hasSeated;
    static readonly int IsWalkingHash = Animator.StringToHash("IsWalking");
    static readonly int WalkRateHash = Animator.StringToHash("WalkRate");
    static readonly int SeatedHash = Animator.StringToHash("Seated");
    static readonly int SittingState = Animator.StringToHash("Sitting");
    static readonly int IdleState = Animator.StringToHash("CharacterArmature|Idle");

    // ---- the mover (plan metres) ----
    Vector3 feet, segmentFrom, seatFeet;
    float yaw, seatYaw, walkChange;
    readonly List<Vector3> route = new List<Vector3>();
    readonly List<int> routeSpots = new List<int>();
    readonly List<int> pathBuffer = new List<int>();
    int lastSpot = -1, goal = -1;
    bool held, walkingNow, walkingShown, turning, herOnUpper, herOnLower;
    Vector3 turnTo;
    Pose pose = Pose.Standing;
    float poseT, poseSeconds;
    Vector3 poseFrom, poseTo;
    float inBedSince;

    // ---- her eyes and ears ----
    float mark, seeRate, nextLook, lastNoticed = -10f, lastSoundAt = -10f, lookUntil, wokenUntil, lastBark = -10f;
    bool seeing, seeingOutside, catching;
    Through sawThrough;
    Vector3 noticePoint, lastSeen;
    // A look out of her window crosses the glass, a drape, the pier's boxes, the shell and whatever stands on the pavement:
    // room for all of them (a full buffer would drop a hit and let her see through something).
    static readonly RaycastHit[] Hits = new RaycastHit[32];
    Light[] lamps = Array.Empty<Light>();
    Light[] outsideLights = Array.Empty<Light>();   // her porch light and her front window's light on the pavement
    // Caught outside: the beat (she comes to the glass, says it) runs on its own while her mood is Caught, Ace held meanwhile.
    readonly Stack<IEnumerator> beat = new Stack<IEnumerator>();
    readonly object caughtHold = new object();
    bool holdingAce;

    // ---- Ace ----
    PlayerMovement ace;
    Transform aceT;
    CharacterController aceController;
    CafeViewMode view;
    HidingPlace hiddenIn;
    BedroomDoorsZone doorsZone;
    float hiddenSince;
    bool aceOnUpper, aceOnLower;
    readonly object doorsHold = new object();

    // ---- the scare on the way out (Round 4) ----
    // Its own random numbers (when a later night's scare comes), never UnityEngine.Random: the day's customers come from that.
    static readonly System.Random ScareRng = new System.Random();
    bool scareOn, scareDone, scareClosed, scareTeaching;
    float scareAt = -1f, tookAt = -1f, nextScareStep;

    // ---- the house ----
    float doors = 1f, doorsTo = 1f, doorsRate = 1f;
    bool aceAtDoors;
    Collider[] leafColliders = Array.Empty<Collider>();
    bool tvOn;
    float tvLevel = 1f, tvTarget = 1f, tvNext, tvBase = 1f;
    bool tvBaseKnown;
    Color tvColour = new Color(.55f, .7f, 1f);
    Material tvScreenOwn, tvScreenLit;
    int tvSlot = -1;
    SfxLoop tvSound;
    Material[] curtainsLit, curtainsDark;
    bool curtainsGlow = true;
    bool holdingFrontDoor;
    float liveSince;
    // Her front window's light on the pavement as the step set it (the TV's flicker moves around it, and back).
    float frontSpillBase = -1f;
    Color frontSpillColour = Color.white;

    static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

    // ================================================================== lifecycle

    void OnEnable()
    {
        Instance = this;
        if (house == null) house = GetComponent<GraceHouse>();
        // Her house's upstairs rooms follow her lamps, not the night's guess (NightHomes).
        if (house != null && house.house != null) NightHomes.Drive(house.house, 1, false);
        lamps = new[] { standardLamp, bedsideLamp, landingLight, kitchenLight, tvLight };
        outsideLights = new[] { porchLight, frontSpill };
    }

    void OnDisable()
    {
        if (nightOn) EndNight();
        if (house != null && house.house != null) NightHomes.StopDriving(house.house);
        if (Instance == this) Instance = null;
    }

    void Update()
    {
        NightWalk night = NightWalk.Instance;
        bool on = night != null && night.Active && house != null;
        if (on && !nightOn) BeginNight(night);
        else if (!on && nightOn) EndNight();
        if (!nightOn) return;
        hour = night.Hour;
        if (night.Jumps != jumpsSeen)
        {
            jumpsSeen = night.Jumps;
            Settle(hour);
        }
        float dt = Time.deltaTime;
        if (dt <= 0f) return;
        Sense(dt);
        WatchForTheScare();
        RunRoutine();
        if (catching) Advance(beat);   // caught outside: she comes to the glass and says it
        Move(dt);
        ScareSteps();
        SwingDoors(dt);
        Flicker(dt);
        Creak();
        Hidden();
        Show();
    }

    /// <summary>A lab sends her out for the night (the walk check: nobody home, so Ace can walk every room).</summary>
    public void OutAllNight(string why)
    {
        outAllNight = true;
        Why = why ?? "";
        if (!nightOn) return;
        plan = OutAll;
        Settle(hour);
    }

    void BeginNight(NightWalk night)
    {
        nightOn = true;
        liveSince = Time.time + .5f;
        FindAce();
        int day = DayClock.Instance != null ? DayClock.Instance.Day : 0;
        plan = outAllNight ? OutAll : GraceNight.For(day);
        lamps = new[] { standardLamp, bedsideLamp, landingLight, kitchenLight, tvLight };
        outsideLights = new[] { porchLight, frontSpill };
        if (plan != OutAll && !MakeBody())
        {
            Why = "no body to put in her house (the patron prefab is missing): she's out tonight";
            plan = OutAll;
        }
        MakeVoice();
        MakeZones();
        leafColliders = LeafColliders();
        RememberCurtains();
        FindTheScreen();
        if (frontSpill != null && frontSpillBase < 0f)
        {
            frontSpillBase = frontSpill.intensity;
            frontSpillColour = frontSpill.color;
        }
        NightNoise.Made += Heard;
        jumpsSeen = night.Jumps;
        hour = night.Hour;
        mark = 0f;
        mood = Mood.Calm;
        seeingOutside = catching = false;
        OutsideSightings = OutsideCatches = WindowLooks = 0;
        AtTheWindow = false;
        beat.Clear();
        ResetTheScare();
        Settle(hour);
        Debug.Log($"[Grace at home] {Weekdays.Label(day)}, the night: " + (plan == OutAll ? "she's out all night" + (Why.Length > 0 ? $" ({Why})" : "")
            : plan == GraceNight.Thursday ? "her Thursday (" + GraceNight.Describe(plan) + ")"
            : "her usual night (" + GraceNight.Describe(plan) + ")") +
            $". Now ({GraceNight.Clock(hour)}): {Doing}. From the street: {Outside()}. Her front window: {WindowHours()}.");
    }

    void EndNight()
    {
        nightOn = false;
        NightNoise.Made -= Heard;
        if (hiddenIn != null) ComeOut(false);
        if (aceAtDoors) { aceAtDoors = false; PlayerMovement.Release(doorsHold); }
        ReleaseFrontDoor();
        foreach (Light l in lamps) if (l != null) l.enabled = false;
        SetTv(false, false);
        OutsideLights();   // the night is over: the porch light and her windows' light on the pavement off
        if (tvLight != null && tvBaseKnown) tvLight.intensity = tvBase;
        if (house != null && house.house != null) NightHomes.Drive(house.house, 1, false);
        RestoreCurtains();
        Quilt(false);
        doors = doorsTo = 1f;
        ApplyDoors();
        foreach (Collider c in leafColliders) if (c != null) c.enabled = true;
        RemoveZones();
        if (body != null) Destroy(body);
        body = null;
        if (voice != null) Destroy(voice.gameObject);
        voice = null;
        NoticeMark.Hide();
        if (tvScreenLit != null) Destroy(tvScreenLit);
        tvScreenLit = null;
        routine.Clear();
        search.Clear();
        beat.Clear();
        // Caught outside, Ace was held from the moment she saw him; the night over, he's free (the morning finds him home).
        if (holdingAce) { PlayerMovement.Release(caughtHold); holdingAce = false; }
        catching = false;
        AtTheWindow = false;
        ResetTheScare();
        mood = Mood.Calm;
        mark = 0f;
        away = true;
        street = false;
        outAllNight = false;
        pose = Pose.Standing;
        station = Station.Away;
        plan = null;
    }

    // ================================================================== her body

    // The café's patron body, made inside a switched-off holder so nothing of the café's wakes up in it (no brain, no
    // navigation agent off the navigation mesh, no café glances), in her look; under her rooms' root, so the house's
    // shell and floors never count it as theirs.
    bool MakeBody()
    {
        if (body != null) return true;
        PatronSpawner spawner = FindAnyObjectByType<PatronSpawner>();
        GameObject prefab = spawner != null ? spawner.PatronPrefab : null;
        if (prefab == null) return false;
        var holder = new GameObject("(Grace, getting ready for the night)");
        holder.SetActive(false);
        body = Instantiate(prefab, holder.transform);
        body.name = "Grace, at home (while the night runs)";
        foreach (NavMeshAgent agent in body.GetComponentsInChildren<NavMeshAgent>(true)) agent.enabled = false;
        foreach (Collider c in body.GetComponentsInChildren<Collider>(true)) c.enabled = false;
        foreach (MonoBehaviour brain in new MonoBehaviour[] { body.GetComponent<CustomerBrain>(), body.GetComponent<PatronBrain>() })
            if (brain != null) brain.enabled = false;
        // Her look, not a walk-in's outfit; and nobody's glances or personal space (they'd steer her head and body).
        NpcVisualVariants outfits = body.GetComponent<NpcVisualVariants>();
        if (outfits != null) outfits.enabled = false;
        NpcSocial social = body.GetComponent<NpcSocial>();
        if (social != null) social.enabled = false;
        PersonalSpace space = body.GetComponent<PersonalSpace>();
        if (space != null) space.enabled = false;
        visual = body.GetComponent<PolygonNpcVisual>();
        if (visual != null && look != null) visual.Configure(new[] { look }, 0f, 0, 0f);
        body.transform.SetParent(transform, false);
        Destroy(holder);
        foreach (MonoBehaviour gone in new MonoBehaviour[] { body.GetComponent<CustomerBrain>(), body.GetComponent<PatronBrain>(), outfits, social, space })
            if (gone != null) Destroy(gone);
        foreach (Interactable talk in body.GetComponents<Interactable>()) Destroy(talk);
        foreach (PatienceBar bar in body.GetComponentsInChildren<PatienceBar>(true)) bar.gameObject.SetActive(false);
        foreach (Transform child in body.transform)
            if (child.name == "SpeechBubble") child.gameObject.SetActive(false);
        animator = body.GetComponentInChildren<Animator>();
        if (animator != null) animator.applyRootMotion = false;
        hasWalkRate = hasWalking = hasSeated = false;
        if (animator != null && animator.runtimeAnimatorController != null)
            foreach (AnimatorControllerParameter p in animator.parameters)
            {
                if (p.nameHash == WalkRateHash) hasWalkRate = true;
                if (p.nameHash == IsWalkingHash) hasWalking = true;
                if (p.nameHash == SeatedHash) hasSeated = true;
            }
        lookAt = body.GetComponent<NpcLookAt>();
        if (lookAt == null) lookAt = body.AddComponent<NpcLookAt>();
        beats = body.GetComponent<NpcBeats>();
        spine = body.GetComponent<NpcPosture>();
        seating = body.GetComponent<NpcSeating>();
        locomotion = body.GetComponent<NpcLocomotion>();
        bodyParts = Array.Empty<Renderer>();
        partsOf = null;
        bodyDrawn = true;
        WorkOutTheSeat();
        return true;
    }

    // Her voice in bed (her body put away): over the middle of her pillow. Barks pins a line with nothing drawn under it
    // 2.15 m over the point it's given (as the man's voice in his bin).
    void MakeVoice()
    {
        if (voice != null) return;
        var go = new GameObject("Grace's voice, in bed (while the night runs)");
        go.transform.SetParent(transform, false);
        voice = go.transform;
        voice.position = W(new Vector3(Pillow.x, Pillow.y, 2.40f + .62f)) + Vector3.up * (.45f - 2.15f);
    }

    // Where she sits: the café's own sum (NpcSeating.Placement) for a seat at the armchair's cushion, facing the TV.
    void WorkOutTheSeat()
    {
        Vector3 standAt = SpotAt(GraceHouseMap.Armchair);
        seatFeet = standAt;
        seatYaw = YawToward(standAt, TvScreen);
        if (armchair == null) return;
        Vector3 cushion = armchair.TransformPoint(new Vector3(0f, .45f, .095f));
        Vector3 screen = W(TvScreen);
        float floor = W(Vector3.zero).y;
        if (seating != null)
        {
            seating.Placement(cushion, screen, W(standAt), floor, out Vector3 at, out Quaternion facing);
            seatFeet = house.Plan(at);
            seatYaw = facing.eulerAngles.y;
        }
        else
        {
            Vector3 toScreen = screen - cushion;
            toScreen.y = 0f;
            seatFeet = house.Plan(cushion + toScreen.normalized * .26f);
            seatFeet.z = 0f;
        }
    }

    // Drawn, or not: away, in bed (the quilt shows her), or upstairs while the house hides its first floor (Ace downstairs,
    // looking in from the street). The city body's own parts, looked up again whenever its look changes.
    void Show()
    {
        if (body == null) { NoticeMark.Hide(); return; }
        bool drawn = !away && pose != Pose.InBed && !(house.FirstFloorHidden && feet.z > 1.8f);
        GameObject instance = visual != null ? visual.VisualInstance : null;
        if (instance != partsOf || bodyParts.Length == 0)
        {
            partsOf = instance;
            bodyParts = body.GetComponentsInChildren<Renderer>(true);
            bodyDrawn = !drawn;   // apply below
        }
        if (drawn != bodyDrawn)
        {
            bodyDrawn = drawn;
            foreach (Renderer r in bodyParts) if (r != null) r.forceRenderingOff = !drawn;
        }
        // Her head: toward what caught her eye or ear, while it has; the animation's own otherwise.
        if (lookAt != null)
        {
            bool looking = mood != Mood.Calm && pose != Pose.InBed;
            if (looking) lookAt.LookAt(mood == Mood.Caught && aceT != null ? aceT.position + Vector3.up * .6f : noticePoint + Vector3.up * 1.1f, 1f);
            else lookAt.Clear();
        }
        NoticeMark.Show(Speaker, away || street ? 0f : mark);
    }

    /// <summary>Where her lines and her mark are pinned: her body, or her pillow while she's in bed.</summary>
    public Transform Speaker => pose == Pose.InBed || body == null ? voice : body.transform;

    // ================================================================== her night

    void RunRoutine()
    {
        if (mood != Mood.Calm || plan == null) return;
        if (routine.Count == 0) routine.Push(Night());
        Advance(routine);
    }

    // One frame of a stack of steps (a step may hand over to another by yielding it).
    // A step may also empty or restart its own stack while it runs: the caught beat's last line (SayItAndEnd) clears the beat it
    // is the last step of, and EndNight and Settle clear all three. Then the step that just ran is no longer the one on top
    // (the stack is empty, or a new step is there), so it is left alone this frame: popping it anyway threw "Stack empty" at the
    // end of every catch through her window or her door (since 12 Oct; the window lab, 1 Nov 2026, once a logged error failed
    // a lab), and a new step would have lost its turn or been handed the old one's.
    static void Advance(Stack<IEnumerator> steps)
    {
        for (int guard = 0; steps.Count > 0 && guard < 32; guard++)
        {
            IEnumerator step = steps.Peek();
            bool more;
            try { more = step.MoveNext(); }
            catch (Exception e)
            {
                Debug.LogException(e);
                steps.Clear();
                return;
            }
            if (steps.Count == 0 || !object.ReferenceEquals(steps.Peek(), step)) return;   // the step changed its own stack (above)
            if (!more) { steps.Pop(); continue; }
            if (step.Current is IEnumerator nested) { steps.Push(nested); continue; }
            return;   // a frame's wait
        }
    }

    IEnumerator Night()
    {
        while (true)
        {
            int i = GraceNight.Now(plan, hour);
            if (i != stepDone)
            {
                stepNow = i;
                yield return Do(plan[i].act);
                stepDone = i;
                continue;
            }
            if (!AtStation()) yield return BackToStation();
            yield return null;
        }
    }

    IEnumerator Do(GraceNight.Act act)
    {
        switch (act)
        {
            case GraceNight.Act.Out: AtStationNow(Station.Away); break;
            case GraceNight.Act.Sit: yield return GoSit(); break;
            case GraceNight.Act.Tea: yield return GoMakeTea(); break;
            case GraceNight.Act.Bed: yield return GoToBed(); break;
            case GraceNight.Act.Sleep: yield return FallAsleep(); break;
            case GraceNight.Act.Water: yield return GetWater(); break;
            case GraceNight.Act.ComeHome: yield return ComeHome(); break;
        }
    }

    IEnumerator GoSit()
    {
        // On her way back from the kettle with her tea (not at nightfall, not after a look round): a moment at her front window.
        bool withHerTea = station == Station.Kettle && pose == Pose.Standing && !away;
        station = Station.Armchair;
        if (pose == Pose.InBed) GetOutOfBed();
        Lamp(standardLamp, true);
        if (withHerTea && windowSeconds > 0f) yield return AtHerWindow();
        yield return SitInHerChair();
        Lamp(kitchenLight, false);   // already off: it goes off behind her as she leaves the kitchen (Passed)
        SetTv(true, true);
    }

    // With her tea, she stands at her front window and looks out at the street before she sits down (playtest 4's ★1, 12 Oct
    // 2026): the minutes the pavement in front of her door is watched. Her existing walk and her existing eyes; the only thing
    // new is where she stops. A "Hm?" meanwhile pauses the routine where it is (RunRoutine) and resumes it after.
    IEnumerator AtHerWindow()
    {
        yield return GoTo(GraceHouseMap.FrontWindow);
        yield return Face(W(StreetAhead));
        WindowLooks++;
        AtTheWindow = true;
        float until = Time.time + windowSeconds;
        while (Time.time < until) yield return null;
        AtTheWindow = false;
    }

    /// <summary>
    /// The hours her routine brings her to her front window ("11:49-11:59 PM and 12:44-12:54 AM"), by the night's clock: each
    /// Sit step after a Tea step (GraceNight.WindowPauses), the walk from the kettle (about 3 s), then Window Seconds there.
    /// "never" when she doesn't (a Thursday, or Window Seconds 0).
    /// </summary>
    public string WindowHours()
    {
        float[] pauses = GraceNight.WindowPauses(plan ?? GraceNight.Usual);
        if (pauses.Length == 0 || windowSeconds <= 0f) return "never";
        float perSecond = HoursPerSecond;
        var text = new System.Text.StringBuilder();
        for (int i = 0; i < pauses.Length; i++)
        {
            float from = pauses[i] + 3f * perSecond, to = from + windowSeconds * perSecond;
            if (i > 0) text.Append(i == pauses.Length - 1 ? " and " : ", ");
            text.Append(GraceNight.Clock(from)).Append('-').Append(GraceNight.Clock(to));
        }
        return text.ToString();
    }

    IEnumerator SitInHerChair()
    {
        while (pose != Pose.Seated)
        {
            if (pose == Pose.Standing)
            {
                if (lastSpot != GraceHouseMap.Armchair || route.Count > 0) yield return GoTo(GraceHouseMap.Armchair);
                else
                {
                    yield return Face(W(TvScreen));
                    SitDown();
                }
            }
            yield return null;
        }
    }

    IEnumerator GoMakeTea()
    {
        station = Station.Kettle;
        yield return IntoTheKitchen(GraceHouseMap.Kettle);
        yield return Face(W(KettleTop));
        Sfx.Play("grace.kettle", W(KettleTop));
        if (spine != null) spine.Sway(1.2f, 6f);
    }

    // On her way to a spot in her kitchen: the kitchen light goes on as she steps into the kitchen (when the next spot on
    // her way is in it), as anyone's would at the switch by the door, not once she's at the worktop.
    IEnumerator IntoTheKitchen(int spot)
    {
        IEnumerator going = GoTo(spot);
        while (going.MoveNext())
        {
            if (!Lit(kitchenLight) && routeSpots.Count > 0 && InTheKitchen(routeSpots[0])) Lamp(kitchenLight, true);
            yield return going.Current;
        }
        Lamp(kitchenLight, true);
    }

    static bool InTheKitchen(int spot) =>
        spot == GraceHouseMap.Kettle || spot == GraceHouseMap.Kitchen || spot == GraceHouseMap.Sink || spot == GraceHouseMap.Fridge
        || spot == GraceHouseMap.CupboardCorner;

    // As she passes a spot on her way: out of the kitchen on her routine and not on her way to the kettle, its light goes
    // off behind her (going to look where she heard something leaves it on: she's coming back).
    void Passed(int spot)
    {
        if (spot >= 0 && mood == Mood.Calm && station != Station.Kettle && !InTheKitchen(spot) && Lit(kitchenLight)) Lamp(kitchenLight, false);
    }

    IEnumerator GoToBed()
    {
        station = Station.InBed;
        if (pose == Pose.InBed) yield break;
        if (pose == Pose.Seated || pose == Pose.SittingDown) SetTv(false, true);
        yield return GoTo(GraceHouseMap.FootOfStairs);
        Lamp(kitchenLight, false);   // already off if she came from the kettle (Passed)
        SetTv(false, true);
        Lamp(landingLight, true);
        Lamp(standardLamp, false);
        yield return GoTo(GraceHouseMap.LandingUpstairs);
        if (!DoorsOpen)
        {
            yield return Face(W(DoorsMiddle));
            SwingTheDoors(true, .8f, true);
            while (!DoorsOpen) yield return null;
        }
        yield return GoTo(GraceHouseMap.InsideBedroomDoor);
        Lamp(bedsideLamp, true);
        Lamp(landingLight, false);
        yield return Face(W(DoorsMiddle));
        SwingTheDoors(false, 1.1f, true);
        while (!DoorsShut) yield return null;
        yield return GoTo(GraceHouseMap.Bedside);
        yield return Face(W(BedMiddle));
        GetInBed();
    }

    IEnumerator FallAsleep()
    {
        station = Station.Asleep;
        if (pose != Pose.InBed)
        {
            station = Station.InBed;
            yield return GoToBed();
            station = Station.Asleep;
        }
        while (Time.time - inBedSince < InBedBeforeLampOff) yield return null;
        Lamp(bedsideLamp, false);
    }

    IEnumerator GetWater()
    {
        station = Station.InBed;
        if (pose == Pose.InBed)
        {
            Lamp(bedsideLamp, true);
            float sitUp = Time.time + 1.2f;
            while (Time.time < sitUp) yield return null;
            GetOutOfBed();
        }
        yield return GoTo(GraceHouseMap.InsideBedroomDoor);
        if (!DoorsOpen)
        {
            yield return Face(W(DoorsMiddle));
            SwingTheDoors(true, .9f, true);
            while (!DoorsOpen) yield return null;
        }
        Lamp(landingLight, true);
        yield return IntoTheKitchen(GraceHouseMap.Sink);
        yield return Face(W(SinkTap));
        Sfx.Play("grace.tap", W(SinkTap));
        float drinking = Time.time + 4f;
        while (Time.time < drinking) yield return null;
        yield return GoTo(GraceHouseMap.InsideBedroomDoor);   // the kitchen light goes off behind her (Passed)
        Lamp(kitchenLight, false);
        Lamp(landingLight, false);
        yield return Face(W(DoorsMiddle));
        SwingTheDoors(false, 1.1f, true);
        while (!DoorsShut) yield return null;
        yield return GoTo(GraceHouseMap.Bedside);
        yield return Face(W(BedMiddle));
        GetInBed();
    }

    // Thursdays: along the pavement from up the street, up her steps, in at her front door at 1:30 (it opens for her as for
    // anyone coming home), through to the kitchen and the kettle. Until she has to set off she's out of sight; she appears at
    // the nearest point of her way home the camera can't see, never in view (at once if the clock has been moved on).
    IEnumerator ComeHome()
    {
        station = Station.Kettle;
        if (away)
        {
            int segment = WhereSheComesFrom(out Vector3 from, out float seconds);
            while (hour < GraceNight.ThursdayHome - seconds * HoursPerSecond)
            {
                yield return null;
                segment = WhereSheComesFrom(out from, out seconds);
            }
            BuildTheWayHome(from, segment);
            SetOffFrom = from;
            away = false;
            street = true;
            pose = Pose.Standing;
            Quilt(false);
            while (route.Count > 0 || street)
            {
                HoldTheFrontDoor();
                if (route.Count == 0) street = false;
                yield return null;
            }
            ReleaseFrontDoor();
        }
        street = false;
        yield return IntoTheKitchen(GraceHouseMap.Kettle);
        yield return Face(W(KettleTop));
        Sfx.Play("grace.kettle", W(KettleTop));
        if (spine != null) spine.Sway(1.2f, 6f);
    }

    // Where on her way home she appears: the nearest point of it, from her steps outward a metre at a time, that the camera
    // can't see (the far end if it sees all of it); which stretch of the way that is, and the seconds from there to inside her
    // door at her pace (a second for the door).
    int WhereSheComesFrom(out Vector3 from, out float seconds)
    {
        int last = wayHome != null ? wayHome.Length - 1 : -1;
        if (last < 0)
        {
            from = W(StoopFront);
            seconds = StoopWay(from) / Mathf.Max(.1f, walkSpeed) + 1f;
            return -1;
        }
        from = wayHome[0];
        int segment = 0;
        bool found = false;
        for (int k = last - 1; k >= 0 && !found; k--)
        {
            Vector3 a = wayHome[k], b = wayHome[k + 1];   // walked from a to b
            float length = Vector3.Distance(a, b);
            for (float back = 0f; back <= length + .01f; back += 1f)
            {
                Vector3 p = Vector3.MoveTowards(b, a, back);
                if (InView(p)) continue;
                from = p;
                segment = k;
                found = true;
                break;
            }
        }
        if (last == 0) segment = -1;
        float way = 0f;
        Vector3 at = from;
        for (int i = segment + 1; i <= last; i++)
        {
            way += Vector3.Distance(at, wayHome[i]);
            at = wayHome[i];
        }
        seconds = (way + StoopWay(at)) / Mathf.Max(.1f, walkSpeed) + 1f;
        return segment;
    }

    // From the pavement in front of her steps, up them and in at her door.
    float StoopWay(Vector3 from) =>
        Vector3.Distance(from, W(StoopFront)) + Vector3.Distance(W(StoopFront), W(StoopTop)) + Vector3.Distance(W(StoopTop), SpotWorld(GraceHouseMap.Doorway))
        + Vector3.Distance(SpotWorld(GraceHouseMap.Doorway), SpotWorld(GraceHouseMap.Entry));

    Vector3 SpotWorld(int spot) => W(SpotAt(spot));

    static float HoursPerSecond
    {
        get
        {
            NightWalk walk = NightWalk.Instance;
            return walk != null && walk.HoursPerSecond > 0f ? walk.HoursPerSecond : 1f / 48f;
        }
    }

    /// <summary>Thursdays: where she appeared on her way home (for the checks).</summary>
    public Vector3 SetOffFrom { get; private set; }

    /// <summary>The foot of her front steps (world): where her way home leaves the pavement.</summary>
    public Vector3 StepsFront => house != null ? W(StoopFront) : Vector3.zero;

    void BuildTheWayHome(Vector3 from, int segment)
    {
        route.Clear();
        routeSpots.Clear();
        feet = house.Plan(Ground(from));
        segmentFrom = feet;
        for (int i = segment + 1; wayHome != null && i < wayHome.Length; i++) AddFree(house.Plan(Ground(wayHome[i])), -1);
        AddFree(house.Plan(Ground(W(StoopFront))), -1);
        AddFree(house.Plan(Ground(W(StoopTop))), -1);
        AddFree(SpotAt(GraceHouseMap.Doorway), GraceHouseMap.Doorway);
        AddFree(SpotAt(GraceHouseMap.Entry), GraceHouseMap.Entry);
        goal = GraceHouseMap.Entry;
        lastSpot = -1;
        yaw = route.Count > 0 ? YawToward(feet, route[0]) : yaw;
        Place();
    }

    void AddFree(Vector3 plan, int spot)
    {
        route.Add(plan);
        routeSpots.Add(spot);
    }

    // Her front door opens for her as she comes up to it, and stays open until she's in (StreetDoor holds; at 1:30 AM
    // nobody else is using it).
    void HoldTheFrontDoor()
    {
        StreetDoor door = house != null ? house.door : null;
        if (door == null || body == null) return;
        Vector3 at = body.transform.position - door.DoorwayPoint;
        at.y = 0f;
        bool near = at.magnitude < 2.4f && feet.y > SpotAt(GraceHouseMap.Entry).y - .3f;
        if (near) { door.Hold(this, .4f); holdingFrontDoor = true; }
        else ReleaseFrontDoor();
    }

    void ReleaseFrontDoor()
    {
        if (!holdingFrontDoor) return;
        holdingFrontDoor = false;
        if (house != null && house.door != null) house.door.Release(this);
    }

    // ---------------------------------------------------------------- where each step leaves her

    bool AtStation()
    {
        switch (station)
        {
            case Station.Away: return true;
            case Station.Armchair: return pose == Pose.Seated;
            case Station.Kettle: return pose == Pose.Standing && lastSpot == GraceHouseMap.Kettle && route.Count == 0;
            default: return pose == Pose.InBed;
        }
    }

    // After a look round elsewhere: back to what she was doing.
    IEnumerator BackToStation()
    {
        switch (station)
        {
            case Station.Armchair:
                yield return SitInHerChair();
                break;
            case Station.Kettle:
                yield return GoTo(GraceHouseMap.Kettle);
                yield return Face(W(KettleTop));
                break;
            case Station.InBed:
            case Station.Asleep:
                yield return GoTo(GraceHouseMap.Bedside);
                yield return Face(W(BedMiddle));
                GetInBed();
                break;
        }
    }

    // A jump in the clock (a check's SetHour, the night's start): where the step under way leaves her, at once.
    void Settle(float h)
    {
        routine.Clear();
        search.Clear();
        AtTheWindow = false;
        if (scareOn) { scareOn = false; LandingDarkAt = Time.time; }   // a jump in the clock ends the scare where it was
        // Caught outside and still on her way to the glass: she says it from where she is, and the night ends.
        if (catching) SayItAndEnd();
        if (plan == null) return;
        int i = GraceNight.Now(plan, h);
        stepNow = stepDone = i;
        bool usual = plan == GraceNight.Usual;
        switch (plan[i].act)
        {
            case GraceNight.Act.Out: AtStationNow(Station.Away); break;
            case GraceNight.Act.Sit: AtStationNow(Station.Armchair); break;
            case GraceNight.Act.Tea: AtStationNow(Station.Kettle, usual); break;
            case GraceNight.Act.ComeHome:
                // Before 1:30 she's still out (on her way: ComeHome brings her from out of sight); after, in at the kettle.
                if (h < GraceNight.ThursdayHome)
                {
                    AtStationNow(Station.Away);
                    stepDone = i - 1;
                }
                else AtStationNow(Station.Kettle, false);
                break;
            case GraceNight.Act.Bed:
            case GraceNight.Act.Water: AtStationNow(Station.InBed); break;
            case GraceNight.Act.Sleep: AtStationNow(Station.Asleep); break;
        }
        if (mood != Mood.Caught) mood = Mood.Calm;
        mark = mood == Mood.Caught ? 1f : 0f;
        held = false;
    }

    void AtStationNow(Station s, bool frontRoomLit = true)
    {
        station = s;
        route.Clear();
        routeSpots.Clear();
        goal = -1;
        turning = false;
        street = false;
        ReleaseFrontDoor();
        bool live = Time.time >= liveSince;
        if (spine != null) spine.Sway(0f);
        switch (s)
        {
            case Station.Away:
                away = true;
                StandNow(GraceHouseMap.Entry);
                Lights(false, false, false, false, false);
                SetTv(false, false);
                DoorsNow(true);
                Quilt(false);
                lastSpot = -1;
                break;
            case Station.Armchair:
                away = false;
                SeatNow();
                Lights(true, false, false, false, live);
                SetTv(true, false);
                DoorsNow(true);
                Quilt(false);
                break;
            case Station.Kettle:
                away = false;
                StandNow(GraceHouseMap.Kettle);
                yaw = YawToward(feet, KettleTop);
                Lights(frontRoomLit, false, false, true, live);
                SetTv(frontRoomLit, false);
                DoorsNow(true);
                Quilt(false);
                break;
            case Station.InBed:
            case Station.Asleep:
                away = false;
                StandNow(GraceHouseMap.Bedside);
                pose = Pose.InBed;
                inBedSince = Time.time - InBedBeforeLampOff;
                Lights(false, s == Station.InBed, false, false, live);
                SetTv(false, false);
                DoorsNow(false);
                Quilt(true);
                break;
        }
        Windows();
        Place();
    }

    void Lights(bool standard, bool bedside, bool landing, bool kitchen, bool click)
    {
        Lamp(standardLamp, standard, click);
        Lamp(bedsideLamp, bedside, click);
        Lamp(landingLight, landing, click);
        Lamp(kitchenLight, kitchen, click);
    }

    // ================================================================== moving her

    Vector3 SpotAt(int i)
    {
        GraceHouseMap.Spot s = GraceHouseMap.Spots[i];
        return new Vector3(s.X, s.Y, s.Z);
    }

    Vector3 W(Vector3 plan) => house.World(plan.x, plan.y, plan.z);

    // World yaw from one plan point toward another.
    float YawToward(Vector3 fromPlan, Vector3 toPlan)
    {
        Vector3 d = W(toPlan) - W(fromPlan);
        d.y = 0f;
        return d.sqrMagnitude < 1e-6f ? yaw : Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
    }

    void StandNow(int spot)
    {
        if (pose != Pose.Standing && animator != null && animator.isActiveAndEnabled)
        {
            if (hasSeated) animator.SetBool(SeatedHash, false);
            if (animator.HasState(0, IdleState)) animator.Play(IdleState, 0, 0f);
        }
        if (visual != null) visual.Seated = false;
        pose = Pose.Standing;
        feet = segmentFrom = SpotAt(spot);
        lastSpot = spot;
    }

    void SeatNow()
    {
        StandNow(GraceHouseMap.Armchair);
        feet = seatFeet;
        yaw = seatYaw;
        pose = Pose.Seated;
        if (visual != null) visual.Seated = true;
        if (animator != null && animator.isActiveAndEnabled)
        {
            if (hasSeated) animator.SetBool(SeatedHash, true);
            if (animator.HasState(0, SittingState)) animator.Play(SittingState, 0, 0f);
        }
    }

    // On her way to a spot of the house, from wherever she is (a spot, or partway between two).
    IEnumerator GoTo(int spot)
    {
        while (true)
        {
            if (pose == Pose.Seated) StandUp();
            else if (pose == Pose.InBed) GetOutOfBed();
            else if (pose == Pose.Standing)
            {
                if (route.Count == 0 && lastSpot == spot) yield break;
                if (goal != spot || route.Count == 0) Route(spot);
            }
            yield return null;
        }
    }

    // The shortest way to a spot: from the last spot she passed, or the one she was heading for, whichever is shorter
    // from where she stands (she's always on a straight way between the two).
    void Route(int spot)
    {
        int next = routeSpots.Count > 0 ? routeSpots[0] : -1;
        int from = -1;
        float best = float.MaxValue;
        foreach (int start in new[] { lastSpot, next })
        {
            if (start < 0) continue;
            float d = Vector3.Distance(feet, SpotAt(start)) + GraceHouseMap.PathLength(start, spot);
            if (d < best) { best = d; from = start; }
        }
        if (from < 0) from = GraceHouseMap.Nearest(feet.x, feet.y, feet.z);
        route.Clear();
        routeSpots.Clear();
        goal = spot;
        if (from < 0 || !GraceHouseMap.Path(from, spot, pathBuffer)) return;
        segmentFrom = feet;
        foreach (int s in pathBuffer)
        {
            if (route.Count == 0 && Vector3.Distance(SpotAt(s), feet) < .02f) { lastSpot = s; continue; }
            route.Add(SpotAt(s));
            routeSpots.Add(s);
        }
    }

    IEnumerator Face(Vector3 worldPoint)
    {
        Vector3 d = worldPoint - (body != null ? body.transform.position : W(feet));
        d.y = 0f;
        if (d.sqrMagnitude < 1e-4f) yield break;
        turnTo = worldPoint;
        turning = true;
        while (turning) yield return null;
    }

    void SitDown()
    {
        if (pose != Pose.Standing) return;
        pose = Pose.SittingDown;
        poseT = 0f;
        poseSeconds = seating != null && seating.Data != null ? seating.Data.enterLength : 1.3f;
        poseFrom = feet;
        poseTo = seatFeet;
        if (animator != null && hasSeated) animator.SetBool(SeatedHash, true);
        if (visual != null) visual.Seated = true;
        Sfx.Play("chair.sit", W(feet), .6f);
    }

    void StandUp()
    {
        if (pose != Pose.Seated) return;
        pose = Pose.StandingUp;
        poseT = 0f;
        poseSeconds = seating != null && seating.Data != null ? seating.Data.exitLength : 1.03f;
        poseFrom = feet;
        poseTo = SpotAt(GraceHouseMap.Armchair);
        if (animator != null && hasSeated) animator.SetBool(SeatedHash, false);
        Sfx.Play("chair.stand", W(feet), .6f);
    }

    void GetInBed()
    {
        pose = Pose.InBed;
        inBedSince = Time.time;
        route.Clear();
        routeSpots.Clear();
        goal = -1;
        lastSpot = GraceHouseMap.Bedside;
        Quilt(true);
        Sfx.Play("grace.bed", W(BedMiddle), .7f);
    }

    void GetOutOfBed()
    {
        if (pose != Pose.InBed) return;
        StandNow(GraceHouseMap.Bedside);
        yaw = YawToward(BedMiddle, feet);
        // Placeholder until a quilt thrown back: the made one shows while she's up (the slept-in one has her in it).
        Quilt(false);
        Sfx.Play("grace.bed", W(BedMiddle), .7f);
        Place();
    }

    void Move(float dt)
    {
        if (body == null) return;
        walkingNow = false;
        float speedNow = 0f;
        switch (pose)
        {
            case Pose.SittingDown:
            case Pose.StandingUp:
                poseT += dt / Mathf.Max(.1f, poseSeconds);
                float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(poseT));
                feet = Vector3.Lerp(poseFrom, poseTo, k);
                yaw = Mathf.MoveTowardsAngle(yaw, seatYaw, turnSpeed * dt);
                if (poseT >= 1f)
                {
                    if (pose == Pose.SittingDown) pose = Pose.Seated;
                    else
                    {
                        pose = Pose.Standing;
                        if (visual != null) visual.Seated = false;
                        lastSpot = GraceHouseMap.Armchair;
                        segmentFrom = feet;
                    }
                }
                break;
            case Pose.Standing:
                // Caught outside she walks to the glass to say it (catching); caught indoors, or stopped by a "Hm?", she stands.
                bool wait = (held || mood == Mood.Caught) && !catching || street && AceInTheWay();
                if (!wait && route.Count > 0)
                {
                    float speed = Mathf.Abs(route[0].z - segmentFrom.z) > .3f ? stairsSpeed : walkSpeed;
                    float left = speed * dt;
                    for (int guard = 0; left > 0f && route.Count > 0 && guard < 4; guard++)
                    {
                        Vector3 target = route[0];
                        Vector3 delta = target - feet;
                        float distance = delta.magnitude;
                        if (distance <= left)
                        {
                            feet = target;
                            left -= distance;
                            lastSpot = routeSpots[0];
                            segmentFrom = target;
                            route.RemoveAt(0);
                            routeSpots.RemoveAt(0);
                            Passed(lastSpot);
                            if (lastSpot >= 0 && lastSpot == GraceHouseMap.Doorway) street = false;
                            continue;
                        }
                        feet += delta / distance * left;
                        left = 0f;
                    }
                    if (route.Count > 0) yaw = Mathf.MoveTowardsAngle(yaw, YawToward(feet, route[0]), 420f * dt);
                    walkingNow = true;
                    speedNow = speed;
                    if (route.Count == 0) goal = goal >= 0 && lastSpot == goal ? goal : -1;
                    HerCreaks();
                }
                else if (turning)
                {
                    Vector3 d = turnTo - body.transform.position;
                    d.y = 0f;
                    float want = d.sqrMagnitude > 1e-6f ? Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg : yaw;
                    yaw = Mathf.MoveTowardsAngle(yaw, want, turnSpeed * dt);
                    if (Mathf.Abs(Mathf.DeltaAngle(yaw, want)) < 2f) turning = false;
                }
                break;
        }
        Animate(walkingNow, speedNow, dt);
        Place();
    }

    // Different start and stop thresholds with a short hold, so the walk clip doesn't flicker at a corner (as NpcJourney).
    void Animate(bool walking, float speed, float dt)
    {
        if (animator == null || !animator.isActiveAndEnabled) return;
        if (hasWalkRate && walking)
        {
            float clip = locomotion != null ? locomotion.ClipSpeed : 1.35f;
            animator.SetFloat(WalkRateHash, Mathf.Clamp(speed / Mathf.Max(.3f, clip), .6f, 1.7f));
        }
        if (walking == walkingShown) { walkChange = 0f; return; }
        walkChange += dt;
        if (walkChange < (walking ? .05f : .12f)) return;
        walkingShown = walking;
        walkChange = 0f;
        if (hasWalking) animator.SetBool(IsWalkingHash, walking);
        if (spine != null && walking) spine.Sway(0f);
    }

    void Place()
    {
        if (body == null || house == null) return;
        body.transform.SetPositionAndRotation(W(feet), Quaternion.Euler(0f, yaw, 0f));
    }

    // On the street (Thursday), she waits for Ace to step out of her way rather than walk through.
    bool AceInTheWay()
    {
        if (aceT == null || route.Count == 0) return false;
        Vector3 here = W(feet), ahead = W(route[0]);
        Vector3 d = ahead - here;
        d.y = 0f;
        Vector3 probe = here + (d.sqrMagnitude > 1e-4f ? d.normalized * .7f : Vector3.zero);
        Vector3 a = aceT.position - probe;
        a.y = 0f;
        // Ace's capsule with its skin (0.385 since playtest 3) and about her own half-width.
        return a.magnitude < PlayerMovement.BodyRadius + .25f;
    }

    // The ground under a point (the night's solid pavement and her steps), looked for from just above it: the bay over her
    // door is 2.4 m up, and a ray from higher would land on it. The point itself when nothing is there.
    static Vector3 Ground(Vector3 at)
    {
        if (Physics.Raycast(at + Vector3.up * .6f, Vector3.down, out RaycastHit hit, 2.5f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            return hit.point;
        return at;
    }

    /// <summary>In the game camera's view (with a margin), at the feet or the head: somewhere she mustn't appear out of nowhere.</summary>
    public static bool InView(Vector3 point)
    {
        Camera cam = Camera.main;
        if (cam == null) return false;
        for (int i = 0; i < 2; i++)
        {
            Vector3 v = cam.WorldToViewportPoint(point + Vector3.up * (i == 0 ? .1f : 1.8f));
            if (v.z > 0f && v.x > -.03f && v.x < 1.03f && v.y > -.03f && v.y < 1.03f) return true;
        }
        return false;
    }

    // ================================================================== her lamps, the TV, the windows, the quilt

    void Lamp(Light l, bool on, bool click = true)
    {
        if (l == null || l.enabled == on) return;
        l.enabled = on;
        if (click && nightOn && Time.time >= liveSince) Sfx.Play("grace.lamp", l.transform.position, .5f);
        Windows();
    }

    // The street reads her lamps: a bedroom bay lit while her bedside lamp is on (NightHomes), her front window's curtains
    // glowing while the front room's lamp is on (and the real rooms behind its clear glass, lit or dark).
    void Windows()
    {
        if (house != null && house.house != null) NightHomes.Drive(house.house, 1, bedsideLamp != null && bedsideLamp.enabled);
        bool glow = standardLamp == null || standardLamp.enabled;
        if (frontCurtains != null && curtainsLit != null && glow != curtainsGlow)
        {
            // Only over what was put on them here: if anything else has changed them since, they're left as they are.
            if (Same(frontCurtains.sharedMaterials, glow ? curtainsDark : curtainsLit))
                frontCurtains.sharedMaterials = glow ? curtainsLit : curtainsDark;
            curtainsGlow = glow;
        }
        OutsideLights();
    }

    // Her house from the street (playtest 4): the porch light all night, every night (out on a Thursday too: left on for
    // coming home); her front window's light on the pavement while her standard lamp is on; her bedroom's while her bedside
    // lamp is. Off whenever the night isn't running.
    void OutsideLights()
    {
        bool front = nightOn && Lit(standardLamp), bedroom = nightOn && Lit(bedsideLamp);
        if (porchLight != null && porchLight.enabled != nightOn) porchLight.enabled = nightOn;
        if (bedroomSpill != null && bedroomSpill.enabled != bedroom) bedroomSpill.enabled = bedroom;
        if (frontSpill != null && frontSpill.enabled != front) frontSpill.enabled = front;
        if (!front || !tvOn) SteadySpill();
    }

    // Her front window's light as the step set it (the TV off, or the window dark).
    void SteadySpill()
    {
        if (frontSpill == null || frontSpillBase < 0f) return;
        frontSpill.intensity = frontSpillBase;
        frontSpill.color = frontSpillColour;
    }

    /// <summary>What the street sees of her house's own lights now (reports).</summary>
    public string Outside() =>
        $"porch light {(porchLight == null ? "not built" : porchLight.enabled ? "on" : "off")}, " +
        $"her front window's light on the pavement {(frontSpill == null ? "not built" : frontSpill.enabled ? "on" : "off")}, " +
        $"her bedroom's {(bedroomSpill == null ? "not built" : bedroomSpill.enabled ? "on" : "off")}";

    static bool Same(Material[] a, Material[] b)
    {
        if (a == null || b == null || a.Length != b.Length) return false;
        for (int i = 0; i < a.Length; i++) if (a[i] != b[i]) return false;
        return true;
    }

    void RememberCurtains()
    {
        curtainsLit = curtainsDark = null;
        curtainsGlow = true;
        if (frontCurtains == null) return;
        Material[] lit = frontCurtains.sharedMaterials;
        // Break-ins 5 split them: the faces toward the street wear the glow (the first half), the faces into the room plain
        // fabric (the second half). Dark: the fabric on both.
        if (lit.Length < 2 || lit.Length % 2 != 0) return;
        int half = lit.Length / 2;
        var dark = new Material[lit.Length];
        for (int i = 0; i < lit.Length; i++) dark[i] = i < half ? lit[i + half] : lit[i];
        curtainsLit = lit;
        curtainsDark = dark;
    }

    void RestoreCurtains()
    {
        if (frontCurtains != null && curtainsDark != null && Same(frontCurtains.sharedMaterials, curtainsDark)) frontCurtains.sharedMaterials = curtainsLit;
        curtainsGlow = true;
        curtainsLit = curtainsDark = null;
    }

    void FindTheScreen()
    {
        tvSlot = -1;
        tvScreenOwn = null;
        if (tv == null) return;
        Material[] m = tv.sharedMaterials;
        for (int i = 0; i < m.Length; i++)
            if (m[i] != null && m[i].name.StartsWith("GH_TV_Screen", StringComparison.Ordinal)) { tvSlot = i; tvScreenOwn = m[i]; break; }
        if (tvLight != null && !tvBaseKnown)
        {
            tvBase = tvLight.intensity > 0f ? tvLight.intensity : 1f;
            tvBaseKnown = true;
        }
    }

    void SetTv(bool on, bool click)
    {
        if (tvOn == on && (on || tvLight == null || !tvLight.enabled)) return;
        tvOn = on;
        if (!on) SteadySpill();
        if (tvLight != null) tvLight.enabled = on;
        if (tv != null && tvSlot >= 0)
        {
            if (on && tvScreenLit == null && tvScreenOwn != null)
            {
                tvScreenLit = new Material(tvScreenOwn) { name = "GH_TV_Screen (on, while the night runs)", hideFlags = HideFlags.DontSave };
                tvScreenLit.EnableKeyword("_EMISSION");
            }
            Material[] m = tv.sharedMaterials;
            if (tvSlot < m.Length)
            {
                m[tvSlot] = on && tvScreenLit != null ? tvScreenLit : tvScreenOwn;
                tv.sharedMaterials = m;
            }
        }
        if (on)
        {
            if (tvSound == null || !tvSound.Alive) tvSound = Sfx.LoopAt("grace.tv", W(TvScreen), .5f);
        }
        else if (tvSound != null) { tvSound.Stop(.4f); tvSound = null; }
        if (click && nightOn && Time.time >= liveSince) Sfx.Play("grace.lamp", W(TvScreen), .4f);
    }

    // A television: the light jumps as the picture cuts, a little bluer or whiter each time (as the street's TV rooms).
    void Flicker(float dt)
    {
        if (!tvOn) return;
        float now = Time.time;
        if (now >= tvNext)
        {
            tvTarget = UnityEngine.Random.Range(.35f, 1f);
            tvNext = now + (UnityEngine.Random.value < .2f ? UnityEngine.Random.Range(.05f, .15f) : UnityEngine.Random.Range(.3f, 1.6f));
            tvColour = Color.Lerp(new Color(.55f, .7f, 1f), new Color(.75f, .8f, .9f), UnityEngine.Random.value);
        }
        tvLevel = Mathf.MoveTowards(tvLevel, tvTarget, dt * 12f);
        if (tvLight != null)
        {
            tvLight.intensity = tvBase * tvLevel;
            tvLight.color = tvColour;
        }
        if (tvScreenLit != null) tvScreenLit.SetColor(EmissionColorId, tvColour * (.6f + .9f * tvLevel));
        // Her front window on the pavement: the lamp's warm light with the TV's colour jumping in it (the spec's "the front
        // room flickers while the TV is on", read from above).
        if (frontSpill != null && frontSpill.enabled && frontSpillBase >= 0f)
        {
            frontSpill.color = Color.Lerp(frontSpillColour, tvColour, .35f * tvLevel);
            frontSpill.intensity = frontSpillBase * (.8f + .3f * tvLevel);
        }
    }

    void Quilt(bool asleep)
    {
        if (quiltMade != null && quiltMade.activeSelf == asleep) quiltMade.SetActive(!asleep);
        if (quiltAsleep != null && quiltAsleep.activeSelf != asleep) quiltAsleep.SetActive(asleep);
    }

    // ================================================================== her bedroom doors

    Collider[] LeafColliders()
    {
        var list = new List<Collider>();
        foreach (Transform hinge in new[] { westLeaf, eastLeaf })
            if (hinge != null) list.AddRange(hinge.GetComponentsInChildren<Collider>(true));
        return list.ToArray();
    }

    void DoorsNow(bool open)
    {
        doors = doorsTo = open ? 1f : 0f;
        ApplyDoors();
    }

    void SwingTheDoors(bool open, float seconds, bool hers)
    {
        doorsTo = open ? 1f : 0f;
        doorsRate = 1f / Mathf.Max(.1f, seconds);
        if (hers) Sfx.Play("grace.door", W(DoorsMiddle), .6f);
    }

    void SwingDoors(float dt)
    {
        if (!Mathf.Approximately(doors, doorsTo))
        {
            doors = Mathf.MoveTowards(doors, doorsTo, dt * doorsRate);
            ApplyDoors();
        }
        else if (aceAtDoors)
        {
            aceAtDoors = false;
            PlayerMovement.Release(doorsHold);
        }
        // A leaf is solid only while it stands still, and never into Ace (it swings through the room, where Ace may stand).
        bool still = Mathf.Approximately(doors, doorsTo);
        foreach (Collider c in leafColliders)
        {
            if (c == null) continue;
            bool want = still && !(aceController != null && aceController.enabled && c.bounds.Intersects(aceController.bounds));
            if (c.enabled != want) c.enabled = want;
        }
    }

    void ApplyDoors()
    {
        float e = Mathf.SmoothStep(0f, 1f, doors);
        if (westLeaf != null) westLeaf.localRotation = Quaternion.Euler(0f, Mathf.Lerp(westClosedYaw, westOpenYaw, e), 0f);
        if (eastLeaf != null) eastLeaf.localRotation = Quaternion.Euler(0f, Mathf.Lerp(eastClosedYaw, eastOpenYaw, e), 0f);
    }

    /// <summary>Ace can open the doors: shut and still, Ace in the doorway (either side), nothing else going on.</summary>
    public bool CanOpenDoors(BedroomDoorsZone zone) =>
        nightOn && DoorsShut && !aceAtDoors && hiddenIn == null && mood != Mood.Caught && aceT != null && zone != null && zone.Holds(aceT.position);

    /// <summary>
    /// E in the doorway: at a walk the doors swing open at once and creak (heard 5 m away: her bed is nearer than that);
    /// sneaking, Ace eases them open over about 2 s, quietly. Ace stands still while they swing.
    /// </summary>
    public void AceOpensTheDoors()
    {
        if (!CanOpenDoors(doorsZone)) return;
        bool quietly = ace != null && ace.Sneaking;
        doorsTo = 1f;
        doorsRate = 1f / (quietly ? 2f : .6f);
        aceAtDoors = true;
        PlayerMovement.Hold(doorsHold);
        Vector3 at = W(DoorsMiddle);
        if (quietly)
        {
            QuietOpens++;
            Sfx.Play("night.door.soft", at, .35f);
        }
        else
        {
            CreakyOpens++;
            Sfx.Play("night.door.creak", at);
            NightNoise.Make(at, NoiseKind.Door);
        }
    }

    // ================================================================== the places in her house (made while the night runs)

    // Her bedroom doors, for Ace. No places to hide since session 5 (cover instead: see the top of this file).
    void MakeZones()
    {
        RemoveZones();
        doorsZone = MakeZone<BedroomDoorsZone>("Ace's way through her bedroom doors (while the night runs)", DoorwayMiddle, DoorwaySize);
        doorsZone.home = this;
    }

    // A trigger at a place of her house: its middle and size in plan metres, turned with the house.
    T MakeZone<T>(string name, Vector3 middle, Vector3 size) where T : Component
    {
        var go = new GameObject(name) { hideFlags = PlaySessionLeftovers.RuntimeFlags };
        go.SetActive(false);
        go.transform.SetPositionAndRotation(W(middle), transform.rotation);
        var box = go.AddComponent<BoxCollider>();
        box.isTrigger = true;
        box.size = new Vector3(size.x, size.z, size.y);   // the rooms' own space is (-X, z, Y)
        T zone = go.AddComponent<T>();
        go.SetActive(true);
        return zone;
    }

    void RemoveZones()
    {
        if (doorsZone != null) Destroy(doorsZone.gameObject);
        doorsZone = null;
    }

    // ================================================================== Ace hiding (no place offers it since session 5; kept for a real closet)

    /// <summary>Ace can hide here: standing in front of it, not hidden already, not caught.</summary>
    public bool CanHide(HidingPlace place) =>
        nightOn && place != null && hiddenIn == null && mood != Mood.Caught && !aceAtDoors && aceT != null && place.Holds(aceT.position);

    /// <summary>
    /// E at a place to hide: Ace's body and capsule are set aside (the view stays where it is) and a note says how to come
    /// out. If her mark was past a third, she comes to where she last saw or heard Ace.
    /// </summary>
    public void Hide(HidingPlace place)
    {
        if (!CanHide(place)) return;
        hiddenIn = place;
        hiddenSince = Time.unscaledTime;
        Hides++;
        PlayerMovement.Hold(this);
        if (aceController != null) aceController.enabled = false;
        if (view != null) view.AceSetAside = true;
        seeing = false;
        Sfx.Play("night.hide", place.transform.position, .6f);
        NightCycle.Note($"Hidden in {place.what}. {ControlHints.Interact} Come out", 9999f);   // 20 Oct: the key is an icon, no brackets
        if (mark > GraceNight.Third && CanSearch && mood != Mood.Searching) StartSearch(noticePoint);
    }

    /// <summary>Ace comes out (E again, or the night ending: the morning finds Ace at home, whole).</summary>
    public void ComeOut() => ComeOut(true);

    void ComeOut(bool sound)
    {
        if (hiddenIn == null) return;
        HidingPlace was = hiddenIn;
        hiddenIn = null;
        if (aceController != null) aceController.enabled = true;
        if (view != null) view.AceSetAside = false;
        PlayerMovement.Release(this);
        NightCycle.ClearNote();
        if (sound) Sfx.Play("night.unhide", was.transform.position, .6f);
    }

    void Hidden()
    {
        if (hiddenIn == null) return;
        bool nightGoesOn = NightCycle.Instance == null || NightCycle.Instance.Now == NightCycle.Phase.Night;
        if (!nightGoesOn) { ComeOut(false); return; }
        if (Time.unscaledTime - hiddenSince < .35f) return;
        Keyboard keys = Keyboard.current;
        bool pressed = Application.isFocused && keys != null && keys.eKey.wasPressedThisFrame || PadInput.Pressed(PadButton.South);
        if (pressed) ComeOut(true);
    }

    // ================================================================== the scare on the way out (Round 4, 7 Nov 2026)

    void ResetTheScare()
    {
        scareOn = scareDone = scareClosed = scareTeaching = false;
        scareAt = tookAt = -1f;
        ScaresTonight = 0;
        ScareStartedAt = LandingLitAt = LandingDarkAt = -1f;
    }

    // Once a night, between the take (the rustle: Heard) and her door: due a moment after the take (NightScare.DelayFor: soon the
    // first time, at a random moment on later nights), it plays when it can (NightScare.CanPlay: she's in bed and calm, Ace
    // still inside). Ace out of her house first: not tonight.
    void WatchForTheScare()
    {
        if (scareDone || scareClosed || tookAt < 0f || house == null) return;
        NightLedger ledger = SaveManager.Instance != null ? SaveManager.Instance.Night : null;
        int before = ledger != null ? ledger.Scares : 0;
        if (scareAt < 0f) scareAt = tookAt + NightScare.DelayFor(before, ScareRng);
        if (!house.Viewing)
        {
            // Out of her house with it before the moment came: no scare tonight.
            if (Time.time > tookAt + .5f) scareClosed = true;
            return;
        }
        if (Time.time < scareAt) return;
        if (!NightScare.CanPlay(Home, pose == Pose.InBed, mood == Mood.Calm && !catching, house.Viewing)) return;
        StartTheScare(NightScare.Teaching(before));
    }

    void StartTheScare(bool teaching)
    {
        scareDone = true;
        scareOn = true;
        scareTeaching = teaching;
        ScaresTonight++;
        ScareStartedAt = Time.time;
        LandingLitAt = LandingDarkAt = -1f;
        NightLedger ledger = SaveManager.Instance != null ? SaveManager.Instance.Night : null;
        if (ledger != null) ledger.Scared();
        // A step of her routine, on top of whatever her night is waiting on (her lamp going off, sleep): it pauses as anything
        // she does pauses when she hears something, and her night goes on under it once it's done.
        if (routine.Count == 0) routine.Push(Night());
        routine.Push(TheScare());
        Debug.Log($"[Grace at home] The scare on the way out at {GraceNight.Clock(hour)}{(teaching ? " (the first: the Now line says \"" + NightScare.HoldStill + "\")" : "")}: " +
                  $"{Doing}; Ace {(house != null && view != null ? RoomOf(view.AceFeet) : "?")}.");
    }

    /// <summary>
    /// A lab plays the scare now, as on another night (once a night otherwise): true if she could (in bed and calm, Ace inside
    /// her house). Never in the game.
    /// </summary>
    public bool ScareNowForLab(bool teaching)
    {
        if (scareOn || house == null || !NightScare.CanPlay(Home, pose == Pose.InBed, mood == Mood.Calm && !catching, house.Viewing)) return false;
        StartTheScare(teaching);
        return true;
    }

    // A creak (she sits up in bed, her lamp on), her doors, the landing light, footsteps down the upper flight to the half
    // landing; there she faces down the stairwell toward her front door, "Hello?", and listens; then back up, the landing light
    // off at the top (about LightOffAfter after the creak), her doors shut behind her, back to bed. Her lamp goes off a moment
    // after if she was asleep before it.
    IEnumerator TheScare()
    {
        bool wasAsleep = station == Station.Asleep;
        if (pose == Pose.InBed)
        {
            Lamp(bedsideLamp, true);
            Sfx.Play("grace.bed", W(BedMiddle), .9f);
            float sitUp = Time.time + NightScare.SitUpSeconds;
            while (Time.time < sitUp) yield return null;
            GetOutOfBed();
        }
        yield return GoTo(GraceHouseMap.InsideBedroomDoor);
        if (!DoorsOpen)
        {
            yield return Face(W(DoorsMiddle));
            SwingTheDoors(true, .6f, true);
            while (!DoorsOpen) yield return null;
        }
        Lamp(landingLight, true);
        LandingLitAt = Time.time;
        yield return GoTo(GraceHouseMap.UpperFlightFoot);
        yield return Face(W(FootOfTheStairs));
        NightLines lines = NightLines.Current;
        Say(lines != null ? lines.FindLine("grace.notice.03")?.text : null, "Hello?");
        // Long enough that the light goes off on time once she has walked back up (the upper flight and the top of the stairs).
        float walkBack = GraceHouseMap.Length(GraceHouseMap.UpperFlightFoot, GraceHouseMap.UpperFlightTop) / Mathf.Max(.1f, stairsSpeed)
                         + GraceHouseMap.Length(GraceHouseMap.UpperFlightTop, GraceHouseMap.TopOfStairs) / Mathf.Max(.1f, walkSpeed);
        float listenUntil = Time.time + NightScare.ListenFor(Time.time - ScareStartedAt, walkBack);
        while (Time.time < listenUntil) yield return null;
        yield return GoTo(GraceHouseMap.TopOfStairs);
        Lamp(landingLight, false);
        LandingDarkAt = Time.time;
        yield return GoTo(GraceHouseMap.InsideBedroomDoor);
        yield return Face(W(DoorsMiddle));
        SwingTheDoors(false, 1.1f, true);
        while (!DoorsShut) yield return null;
        yield return GoTo(GraceHouseMap.Bedside);
        yield return Face(W(BedMiddle));
        GetInBed();
        scareOn = false;
        if (wasAsleep)
        {
            while (Time.time - inBedSince < InBedBeforeLampOff) yield return null;
            Lamp(bedsideLamp, false);
        }
    }

    // Her footsteps while the scare plays and she walks (the stairs and her landing: an old house's boards), the soft creak
    // every ScareStepEvery seconds: the player hears her coming down and going back up. Only the sound: she makes no noise
    // anyone listens for.
    void ScareSteps()
    {
        if (!scareOn || !walkingNow || pose != Pose.Standing || feet.z < .1f || Time.time < nextScareStep) return;
        nextScareStep = Time.time + ScareStepEvery;
        Sfx.Play("night.stair.creak.soft", W(feet), .45f);
    }

    /// <summary>
    /// The room a point of her house is in, as the night's record keeps it (NightThings.Cold: kitchen, front room, hall,
    /// stairs, landing, bedroom; in front of her house, her door or her window): where she saw Ace (plan metres from the world).
    /// </summary>
    public string RoomOf(Vector3 world)
    {
        if (house == null) return "";
        Vector3 p = house.Plan(world);
        if (p.y > StreetWallInside) return p.x >= DoorSouth - .3f && p.x <= DoorNorth + .3f ? NightThings.Cold.Door : NightThings.Cold.Window;
        if (p.z > .15f && p.z < 2.2f) return NightThings.Cold.Stairs;
        if (p.z >= 2.2f) return p.y < 1.46f ? NightThings.Cold.Landing : NightThings.Cold.Bedroom;
        if (p.x < 1.46f) return NightThings.Cold.Hall;                       // the entry, the foot of the stairs
        if (p.y < 2.06f && p.x > 2.6f) return NightThings.Cold.Kitchen;
        if (p.y < 2.6f && p.x <= 2.6f) return NightThings.Cold.Hall;         // the pocket by the cupboard under the stairs
        return NightThings.Cold.FrontRoom;
    }

    // ================================================================== the creaky treads

    void Creak()
    {
        if (view == null || hiddenIn != null || house == null) return;
        Vector3 f = house.Plan(view.AceFeet);
        bool upper = OnUpperCreak(f), lower = OnLowerCreak(f);
        if (upper && !aceOnUpper) Creaked(UpperCreak);
        if (lower && !aceOnLower) Creaked(LowerCreak);
        aceOnUpper = upper;
        aceOnLower = lower;
    }

    static bool OnUpperCreak(Vector3 f) => Mathf.Abs(f.x - UpperCreak.x) < .13f && Mathf.Abs(f.y - UpperCreak.y) < .7f && Mathf.Abs(f.z - UpperCreak.z) < .5f;
    static bool OnLowerCreak(Vector3 f) => Mathf.Abs(f.y - LowerCreak.y) < .13f && Mathf.Abs(f.x - LowerCreak.x) < .7f && Mathf.Abs(f.z - LowerCreak.z) < .5f;

    // Under Ace: heard 5 m away at a walk (her pillow is 4 m from the upper one), 2.5 m under a sneaking foot.
    void Creaked(Vector3 tread)
    {
        bool soft = ace != null && ace.Sneaking;
        Vector3 at = W(tread);
        Creaks++;
        Sfx.Play(soft ? "night.stair.creak.soft" : "night.stair.creak", at, soft ? .5f : 1f);
        NightNoise.Make(at, soft ? SoftCreak : NightNoise.CreakyStairRadius, NoiseKind.CreakyStair);
    }

    // Under her own feet: the same board, only the sound (once the files are in, the player hears her on the stairs).
    void HerCreaks()
    {
        bool upper = OnUpperCreak(feet), lower = OnLowerCreak(feet);
        if (upper && !herOnUpper || lower && !herOnLower) Sfx.Play("night.stair.creak.soft", W(feet), .6f);
        herOnUpper = upper;
        herOnLower = lower;
    }

    // ================================================================== her eyes and ears

    bool CanNotice => Home && !street;
    bool CanSee => CanNotice && !Asleep;
    bool CanSearch => Home && !street && pose != Pose.InBed;

    void Sense(float dt)
    {
        if (mood == Mood.Caught) return;
        float now = Time.time;
        if (now >= nextLook)
        {
            nextLook = now + LookEvery;
            Look();
        }
        if (seeing)
        {
            mark = GraceNight.Seen(mark, seeRate, dt);
            lastNoticed = now;
            noticePoint = lastSeen;
        }
        else if (now - lastNoticed > GraceNight.DrainAfter) mark = GraceNight.Drained(mark, dt);
        if (GraceNight.Caught(mark) && CanNotice) { Catch(); return; }

        switch (mood)
        {
            case Mood.Calm:
                if (mark >= GraceNight.Third && CanNotice) StartLooking();
                break;
            case Mood.Looking:
                if (seeing) lookUntil = Mathf.Max(lookUntil, now + .5f);
                if (now < lookUntil) break;
                if (mark >= GraceNight.SearchFrom && CanSearch) StartSearch(noticePoint);
                else if (mark < GraceNight.Third * .75f) BackToCalm();
                else lookUntil = now + .25f;
                break;
            case Mood.Searching:
                Advance(search);
                if (search.Count == 0) BackToCalm();
                break;
            case Mood.Woken:
                if (now >= wokenUntil && mark < GraceNight.Third * .75f)
                {
                    BackToCalm();
                    if (station == Station.Asleep && pose == Pose.InBed) Lamp(bedsideLamp, false);
                }
                break;
        }
    }

    void BackToCalm()
    {
        mood = Mood.Calm;
        held = false;
        search.Clear();
    }

    // "Hm?": she stops, and looks where she noticed Ace (her head; standing, she turns to face it if it's behind her).
    void StartLooking()
    {
        mood = Mood.Looking;
        lookUntil = Time.time + GraceNight.LookSeconds;
        held = true;
        Notices++;
        Say(Barks.PoolLine("grace", "grace.notice"), "Hm?");
        Sfx.Play("grace.notice", Speaker != null ? Speaker.position : W(feet), .7f);
        if (pose == Pose.Standing && body != null)
        {
            Vector3 d = noticePoint - body.transform.position;
            d.y = 0f;
            if (d.sqrMagnitude > 1e-4f && Vector3.Angle(body.transform.forward, d) > 70f)
            {
                turnTo = noticePoint;
                turning = true;
            }
        }
    }

    // She comes to look where she last saw or heard Ace, from the spot of her house nearest the place that sees it
    // (LookFrom: cover hides Ace from a glance, not from someone who walks round it), and goes back to what she was doing.
    // A place outside her walls (seen through her front window): from the spot that sees it through the glass, as far as 6 m
    // (her window spot is 3.6 m from the pavement in front of her door); if nothing inside sees it, she comes to her front
    // door (the entry, inside, the door shut) and looks from there.
    void StartSearch(Vector3 point)
    {
        mood = Mood.Searching;
        held = false;
        Searches++;
        bool outside = !Inside(point);
        SearchedFrom = LookFrom(house.Plan(point), outside ? LookFromReachOutside : LookFromReach, out bool sees);
        if (outside && !sees) SearchedFrom = GraceHouseMap.Entry;
        search.Clear();
        search.Push(Search(point, SearchedFrom));
    }

    // There: she faces the place and looks round.
    IEnumerator Search(Vector3 point, int spot)
    {
        if (spot < 0) yield break;
        yield return GoTo(spot);
        SearchedNearest = Mathf.Min(SearchedNearest, Vector3.Distance(W(feet), point));
        yield return Face(point);
        if (beats != null) beats.PlayClip(NpcBeats.Clip.LookingAround, GraceNight.SearchSeconds);
        float until = Time.time + GraceNight.SearchSeconds;
        while (Time.time < until) yield return null;
    }

    /// <summary>
    /// Where she'd come to look at a place from (plan metres): the spot nearest it, on its floor and within 3.5 m, from
    /// which a crouched Ace's head there (0.8 m up) is in plain sight of a standing eye (1.6 m: nothing solid between); the
    /// nearest spot on its floor if none sees it; -1 if there is none.
    /// </summary>
    public int LookFrom(Vector3 plan) => LookFrom(plan, LookFromReach, out _);

    // The same, within <paramref name="reach"/> metres (flat); <paramref name="sees"/> says whether the spot found sees the place
    // or is only the nearest one.
    int LookFrom(Vector3 plan, float reach, out bool sees)
    {
        int best = -1;
        float bestDistance = float.MaxValue;
        Vector3 target = W(plan) + Vector3.up * CrouchedHead;
        GraceHouseMap.Spot[] spots = GraceHouseMap.Spots;
        for (int i = 0; i < spots.Length; i++)
        {
            GraceHouseMap.Spot s = spots[i];
            if (Mathf.Abs(s.Z - plan.z) > 1f) continue;
            float dx = s.X - plan.x, dy = s.Y - plan.y;
            float d = Mathf.Sqrt(dx * dx + dy * dy);
            if (d > reach || d >= bestDistance) continue;
            if (!Clear(W(new Vector3(s.X, s.Y, s.Z + StandingEye)), target)) continue;
            best = i;
            bestDistance = d;
        }
        sees = best >= 0;
        return best >= 0 ? best : GraceHouseMap.Nearest(plan.x, plan.y, plan.z);
    }

    // Asleep, a loud sound near her: her lamp on, "Hello?", and a look round from her bed for 20 s.
    void Wake(Vector3 at)
    {
        mood = Mood.Woken;
        wokenUntil = Time.time + GraceNight.WakeSeconds;
        Wakes++;
        Lamp(bedsideLamp, true);
        mark = GraceNight.Heard(mark);
        lastSoundAt = lastNoticed = Time.time;
        noticePoint = at;
        NightLines lines = NightLines.Current;
        Say(lines != null ? lines.FindLine("grace.notice.03")?.text : null, "Hello?");
        Sfx.Play("grace.woken", W(Pillow), .7f);
    }

    void Heard(NightNoiseEvent noise)
    {
        // Round 4: taking something indoors rustles (NightTrophy): that is the take, heard or not, and the scare's clock starts.
        if (nightOn && house != null && noise.kind == NoiseKind.Rustle && Inside(noise.position) && tookAt < 0f) tookAt = Time.time;
        if (!nightOn || body == null || away || street || mood == Mood.Caught || house == null) return;
        if (!Inside(noise.position)) return;
        if (!noise.HeardAt(Ear())) return;
        if (Asleep)
        {
            if (!Loud(noise.kind)) return;
            WokeTo = noise.kind;
            Wake(noise.position);
            return;
        }
        float now = Time.time;
        if (!seeing) noticePoint = noise.position;
        lastNoticed = now;
        if (mood == Mood.Woken) wokenUntil = now + GraceNight.WakeSeconds;
        if (now - lastSoundAt < GraceNight.SoundGap) return;
        lastSoundAt = now;
        SoundsHeard++;
        LastHeard = noise.kind;
        mark = GraceNight.Heard(mark);
    }

    static bool Loud(NoiseKind kind) =>
        kind == NoiseKind.Step || kind == NoiseKind.CreakyStair || kind == NoiseKind.Door || kind == NoiseKind.Knock || kind == NoiseKind.LockPick;

    /// <summary>
    /// Whether a noise made at <paramref name="at"/> is one she could hear: she's home (not out, not on her way home along the
    /// pavement), awake or asleep, and it's made inside her walls (Heard takes no other). Where the noise rings show
    /// (NoiseRings, playtest 4): a ring on her stoop or the street would draw a sound nobody hears.
    /// </summary>
    public bool Listens(Vector3 at) => nightOn && body != null && !away && !street && mood != Mood.Caught && house != null && Inside(at);

    // Twice a second: can she see Ace? Two points on Ace's capsule, its head and its chest (since session 5: until then two
    // points on the drawn body, still 1.09 m up crouched, so nothing 1 m tall could hide Ace), from her eyes: in her view,
    // within her range for the light where Ace is, and nothing solid between. Since 12 Oct Ace outside her walls too, in
    // front of her house (InFront), while she's downstairs and not in bed: the same eyes, lit by her outside lights, through
    // her front window's glass or her open door, and never through a wall, the pier, a drape or a shut door (Clear).
    void Look()
    {
        seeing = false;
        seeingOutside = false;
        seeRate = 0f;
        if (!CanSee || aceT == null || view == null || hiddenIn != null) return;
        Vector3 aceFeet = view.AceFeet;
        bool inside = Inside(aceFeet + Vector3.up * .5f);
        if (!inside && !(CanSeeOutside && InFront(aceFeet))) return;
        Vector3 eye = Eye(out Vector3 forward, out float half, out bool tvHasHer);
        float tall = AceTall;
        bool sneaking = ace != null && ace.Sneaking;
        NightTorch torchNow = NightWalk.Instance != null ? NightWalk.Instance.Torch : null;
        bool torch = torchNow != null && torchNow.On;
        Vector3 flatForward = new Vector3(forward.x, 0f, forward.z);
        for (int k = 0; k < 2; k++)
        {
            Vector3 point = aceFeet + Vector3.up * (k == 0 ? tall - HeadUnderTop : tall * ChestUp);
            Vector3 to = point - eye;
            float distance = to.magnitude;
            Vector3 flat = new Vector3(to.x, 0f, to.z);
            float off = flat.sqrMagnitude > 1e-6f && flatForward.sqrMagnitude > 1e-6f ? Vector3.Angle(flatForward, flat) : 0f;
            bool lit = inside ? Lit(point) : LitOutside(point);
            float rate = GraceNight.SeeRate(lit, distance, GraceNight.Range(lit, torch), off, half, sneaking, torch, tvHasHer);
            if (rate <= 0f || !Clear(eye, point)) continue;
            if (!seeing)
            {
                SawFromEye = eye;
                SawPoint = point;
                sawThrough = inside ? Through.Inside : ThroughTheFrontWall(house.Plan(eye), house.Plan(point), out _, out _);
            }
            seeing = true;
            seeRate = Mathf.Max(seeRate, rate);
        }
        // Round 4 (D13b A: "an awake Grace notices Ace at arm's length unless he's behind her and sneaking"): out of her cone,
        // or past what her eyes reach for the light, Ace within arm's length on her floor is still noticed, close up.
        if (!seeing && inside) AtArmsLength(eye, aceFeet, tall, sneaking, tvHasHer);
        if (seeing)
        {
            lastSeen = aceFeet;
            seeingOutside = !inside;
            if (!inside) OutsideSightings++;
        }
    }

    // D13b A: Ace within ArmsLength of her (flat, on her floor), nothing solid between her eyes and Ace's head or chest, and not
    // behind her while sneaking: she notices, at the close-up rate (lit, or the dark's slower one), half as fast sneaking or
    // while the TV has her, as any look does (GraceNight.SeeRate's factors). Her body's front decides behind; in bed, the way she
    // looks from her pillow.
    void AtArmsLength(Vector3 eye, Vector3 aceFeet, float tall, bool sneaking, bool tvHasHer)
    {
        if (house == null) return;
        Vector3 her = pose == Pose.InBed ? W(Pillow) : body != null ? body.transform.position : W(feet);
        Vector3 d = aceFeet - her;
        float rise = Mathf.Abs(d.y);
        d.y = 0f;
        if (rise > 1.2f || d.magnitude > ArmsLength) return;
        Vector3 front = pose == Pose.InBed ? W(RoomFromBed) - W(Pillow) : body != null ? body.transform.forward : Vector3.forward;
        front.y = 0f;
        float off = front.sqrMagnitude > 1e-6f && d.sqrMagnitude > 1e-6f ? Vector3.Angle(front, d) : 0f;
        if (off > BehindFrom && sneaking) return;
        Vector3 point = aceFeet + Vector3.up * tall * ChestUp, head = aceFeet + Vector3.up * (tall - HeadUnderTop);
        bool clear = Clear(eye, head);
        if (!clear) { clear = Clear(eye, point); }
        else point = head;
        if (!clear) return;
        bool lit = Lit(point);
        float rate = 1f / (lit ? GraceNight.CloseSeconds : GraceNight.EdgeSeconds);
        if (sneaking) rate *= GraceNight.SneakFactor;
        if (tvHasHer) rate *= GraceNight.TvFactor;
        SawFromEye = eye;
        SawPoint = point;
        sawThrough = Through.Inside;
        seeing = true;
        seeRate = Mathf.Max(seeRate, rate);
        ArmsLengthNotices++;
    }

    // Downstairs and up (in her chair or on her feet), she can look out; in bed, or upstairs, she can't (the bays are over her bed
    // and her landing, and she looks round her room from her pillow).
    bool CanSeeOutside => pose != Pose.InBed && feet.z < 1.8f;

    /// <summary>
    /// A point outside her walls that her eyes may reach: in front of her house, from her street wall out to Outside Reach
    /// (the pavement and the near road, not the far side of the street), along her frontage and a little beyond it, at street
    /// level (plan metres; the world is turned into them here).
    /// </summary>
    public bool InFront(Vector3 world)
    {
        Vector3 p = house.Plan(world);
        return p.y > StreetWallInside && p.y < StreetWallInside + OutsideReach && p.x > -1.5f && p.x < 7f && p.z > -1f && p.z < 2.6f;
    }

    /// <summary>
    /// Where a straight line from an eye inside her front room to a point outside gets through her street wall (plan metres):
    /// through the clear glass of her front window (Window: in at the opening through the wall, past the trim's jambs, mullion
    /// and transom rail, between the drapes), through her doorway (Door: seen through only while her door stands open), or not
    /// at all (Wall: the wall, the pier between her door and her window, the frame, a drape). <paramref name="crossX"/> and
    /// <paramref name="crossZ"/> say where it meets the wall's inside face, and <paramref name="blockedBy"/> names what stopped
    /// it. Pure geometry, for the checks and the reports; her eyes use the rays (Clear), which agree with it.
    /// </summary>
    public static Through ThroughTheFrontWall(Vector3 eyePlan, Vector3 pointPlan, out float crossX, out float crossZ, out string blockedBy)
    {
        crossX = crossZ = float.NaN;
        blockedBy = "the wall";
        float dy = pointPlan.y - eyePlan.y;
        if (Mathf.Abs(dy) < 1e-4f) return Through.Wall;
        Vector2 At(float y)
        {
            float t = (y - eyePlan.y) / dy;
            return new Vector2(eyePlan.x + (pointPlan.x - eyePlan.x) * t, eyePlan.z + (pointPlan.z - eyePlan.z) * t);
        }
        float tIn = (StreetWallInside - eyePlan.y) / dy;
        if (tIn < 0f || tIn > 1f) return Through.Wall;
        Vector2 inside = At(StreetWallInside), outside = At(StreetWallOutside);
        crossX = inside.x;
        crossZ = inside.y;
        bool opening = inside.x >= WindowSouth && inside.x <= WindowNorth && inside.y >= WindowSill && inside.y <= WindowHead
                       && outside.x >= WindowSouth && outside.x <= WindowNorth && outside.y >= WindowSill && outside.y <= WindowHead;
        if (!opening)
        {
            if (inside.x >= DoorSouth && inside.x <= DoorNorth && inside.y >= 0f && inside.y <= DoorHead
                && outside.x >= DoorSouth && outside.x <= DoorNorth && outside.y >= 0f && outside.y <= DoorHead) return Through.Door;
            blockedBy = inside.x > DoorNorth && inside.x < WindowSouth ? "the pier" : "the wall";
            return Through.Wall;
        }
        // The trim, 10 cm deep: a line meets it if at any depth it is within a jamb, the mullion or the transom rail.
        for (int k = 0; k <= 4; k++)
        {
            Vector2 p = At(Mathf.Lerp(TrimFrom, TrimTo, k * .25f));
            bool withinFrame = p.x >= JambSouthFrom && p.x <= JambNorthTo;
            if (p.x >= JambSouthFrom && p.x <= JambSouthTo || p.x >= JambNorthFrom && p.x <= JambNorthTo) { blockedBy = "the window's jamb"; return Through.Wall; }
            if (p.x >= MullionFrom && p.x <= MullionTo) { blockedBy = "the window's mullion"; return Through.Wall; }
            if (withinFrame && p.y >= TransomFrom && p.y <= TransomTo) { blockedBy = "the window's transom rail"; return Through.Wall; }
        }
        Vector2 d = At(DrapesY);
        if (d.y >= DrapeBottom && d.y <= DrapeTop && (d.x >= DrapeSouthFrom && d.x <= DrapeSouthTo || d.x >= DrapeNorthFrom && d.x <= DrapeNorthTo))
        {
            blockedBy = d.x < MullionFrom ? "the south drape" : "the north drape";
            return Through.Wall;
        }
        blockedBy = "";
        return Through.Window;
    }

    /// <summary>The same, without the name of what blocked.</summary>
    public static Through ThroughTheFrontWall(Vector3 eyePlan, Vector3 pointPlan, out float crossX, out float crossZ) =>
        ThroughTheFrontWall(eyePlan, pointPlan, out crossX, out crossZ, out _);

    /// <summary>Ace's capsule's height now, metres: 2.0 standing, 1.0 crouched, between while crouching or standing up.</summary>
    float AceTall => ace != null && aceT != null ? ace.CapsuleHeight * Mathf.Abs(aceT.lossyScale.y) : PlayerMovement.StandingHeight;

    /// <summary>Where on Ace she looks, now (world): the capsule's head and chest (for checks and reports).</summary>
    public void AceSightPoints(out Vector3 head, out Vector3 chest)
    {
        Vector3 aceFeet = view != null ? view.AceFeet : aceT != null ? aceT.position : Vector3.zero;
        float tall = AceTall;
        head = aceFeet + Vector3.up * (tall - HeadUnderTop);
        chest = aceFeet + Vector3.up * tall * ChestUp;
    }

    // Her eyes, which way they look, and how wide: from her pillow in bed (a look round the room); in her armchair with the
    // TV on and nothing on her mind, the slice toward the screen; otherwise her head's way (seated, the head turns no
    // further than a neck does; standing, she turns).
    Vector3 Eye(out Vector3 forward, out float half, out bool tvHasHer)
    {
        tvHasHer = false;
        if (pose == Pose.InBed)
        {
            Vector3 pillow = W(Pillow);
            forward = W(RoomFromBed) - pillow;
            half = 80f;
            return pillow;
        }
        Transform b = body.transform;
        Transform head = lookAt != null ? lookAt.HeadBone : null;
        bool sat = pose == Pose.Seated || pose == Pose.SittingDown;
        Vector3 eye = head != null ? head.position + b.forward * .08f : b.position + Vector3.up * (sat ? 1.35f : 1.85f);
        forward = b.forward;
        if (WatchingTv)
        {
            tvHasHer = true;
            half = GraceNight.TvCone * .5f;
            return eye;
        }
        half = GraceNight.Cone * .5f;
        if (mood != Mood.Calm)
        {
            Vector3 want = (mood == Mood.Caught && aceT != null ? aceT.position : noticePoint) - b.position;
            want.y = 0f;
            if (want.sqrMagnitude > 1e-4f)
            {
                float turn = Vector3.SignedAngle(b.forward, want, Vector3.up);
                float neck = sat ? 72f : 180f;
                forward = Quaternion.AngleAxis(Mathf.Clamp(turn, -neck, neck), Vector3.up) * b.forward;
            }
        }
        return eye;
    }

    Vector3 Ear()
    {
        if (pose == Pose.InBed || body == null) return W(Pillow);
        Transform head = lookAt != null ? lookAt.HeadBone : null;
        return head != null ? head.position : body.transform.position + Vector3.up * 1.7f;
    }

    // Lit where Ace is: one of her lights on and near (its reach, less a little: the edge of a lamp's pool is dark), on
    // that floor.
    bool Lit(Vector3 point)
    {
        foreach (Light l in lamps)
        {
            if (l == null || !l.enabled || !l.gameObject.activeInHierarchy) continue;
            Vector3 d = point - l.transform.position;
            if (Mathf.Abs(d.y) > 2.2f) continue;
            float reach = l.range * (l == tvLight ? .6f : .8f);
            if (d.sqrMagnitude < reach * reach) return true;
        }
        return false;
    }

    // Lit where Ace is outside: in the pool of her porch light or her front window's light on the pavement (a spot: within its
    // cone and its reach, less a little, as her lamps' pools inside). Her bedroom's light on the pavement doesn't count: it's
    // on while she's in bed, when she doesn't look out. The street's own lamps don't either: what she sees by is hers.
    bool LitOutside(Vector3 point)
    {
        foreach (Light l in outsideLights)
        {
            if (l == null || !l.enabled || !l.gameObject.activeInHierarchy) continue;
            Vector3 d = point - l.transform.position;
            float m = d.magnitude, reach = l.range * .8f;
            if (m < 1e-4f || m >= reach) continue;
            if (l.type == LightType.Spot && Vector3.Angle(l.transform.forward, d) > l.spotAngle * .5f) continue;
            return true;
        }
        return false;
    }

    /// <summary>Whether her porch light or her front window's light lights a point outside now (for the checks).</summary>
    public bool LitByHerOutsideLights(Vector3 point) => LitOutside(point);

    /// <summary>
    /// Her rays from an eye to a point (world), as her looks use them (Clear): nothing solid between but Ace's own capsule, her
    /// own body and her front window's clear glass. For the checks, which try a place against her eye a little higher and lower
    /// before they put Ace there (the window lab's crouched trial, 1 Nov 2026: the glass's frame and her railing are solid).
    /// </summary>
    public bool LineClear(Vector3 eye, Vector3 point) => Clear(eye, point);

    /// <summary>
    /// Whether her eyes, as they are this moment (where her eye is, which way she looks, how wide), could take in a point
    /// outside, by the geometry alone: in front of her house, through the clear glass or her open doorway (ThroughTheFrontWall),
    /// inside her cone, and within her reach for how her outside lights light it (no torch). <paramref name="why"/> says what
    /// rules it out, or how it's seen. For the checks and the reports: her eyes themselves use the rays (Look), which agree.
    /// </summary>
    public bool CouldSeeOutside(Vector3 world, out float offAxis, out float distance, out string why)
    {
        offAxis = 0f;
        distance = 0f;
        if (house == null) { why = "no house"; return false; }
        if (!CanSeeOutside) { why = pose == Pose.InBed ? "she's in bed" : "she's upstairs"; return false; }
        if (!InFront(world)) { why = "not in front of her house, within her reach"; return false; }
        Vector3 eye = Eye(out Vector3 forward, out float half, out _);
        Through through = ThroughTheFrontWall(house.Plan(eye), house.Plan(world), out _, out _, out string blockedBy);
        if (through != Through.Window && through != Through.Door) { why = blockedBy; return false; }
        if (through == Through.Door && (house.door == null || house.door.OpenAmount < .3f)) { why = "her door, shut"; return false; }
        Vector3 to = world - eye;
        distance = to.magnitude;
        Vector3 flat = new Vector3(to.x, 0f, to.z), flatForward = new Vector3(forward.x, 0f, forward.z);
        offAxis = flat.sqrMagnitude > 1e-6f && flatForward.sqrMagnitude > 1e-6f ? Vector3.Angle(flatForward, flat) : 0f;
        if (offAxis > half) { why = $"{offAxis:0}° off where she looks (she sees ±{half:0}°)"; return false; }
        bool lit = LitOutside(world);
        float range = GraceNight.Range(lit, false);
        if (distance > range) { why = $"{distance:0.0} m off, {(lit ? "lit" : "in the dark")}: beyond her {range:0} m"; return false; }
        why = $"through {(through == Through.Window ? "the glass" : "her open door")}, {offAxis:0}° off where she looks (±{half:0}°), {distance:0.0} m, {(lit ? "lit by her outside lights" : "in the dark")}";
        return true;
    }

    // Nothing solid between her eyes and the point but Ace's own capsule (her own body is never solid), and her front window's
    // clear glass (by night a collider of its own, named by its scene path: she looks through it, as anyone does; her curtain
    // panels keep theirs: fabric).
    bool Clear(Vector3 from, Vector3 to)
    {
        Vector3 d = to - from;
        float length = d.magnitude;
        if (length < .01f) return true;
        int n = Physics.RaycastNonAlloc(from, d / length, Hits, length, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < n; i++)
        {
            Collider c = Hits[i].collider;
            if (c == null) continue;
            if (aceT != null && c.transform.IsChildOf(aceT)) continue;
            if (body != null && c.transform.IsChildOf(body.transform)) continue;
            if (c.name.EndsWith(GraceHouse.FrontGlassName, StringComparison.Ordinal)) continue;
            return false;
        }
        return true;
    }

    // In her house: inside its walls, from the cellar of the ground floor to the top of the first.
    bool Inside(Vector3 world)
    {
        Vector3 p = house.Plan(world);
        return p.x > -.05f && p.x < 5.47f && p.y > -.05f && p.y < 4.07f && p.z > -.6f && p.z < 5f;
    }

    // Full: she has caught Ace. "Ace?! What on earth—", and the night ends on "Caught." (NightCycle.Caught: the placeholder
    // until getting caught has its own chunk; whatever Ace took tonight goes back). Caught outside (through her front window
    // or her open door, 12 Oct 2026), the moment needs a beat that reads: Ace is held where she saw him, she comes to the
    // glass (or stays at her door) and says it from there, then the night ends the same way.
    void Catch()
    {
        bool outside = seeingOutside;
        // Round 4: why, for the Caught card and her cold day. She heard Ace when a sound brought her (she was looking round at
        // it, or had come to look) and it was recent; where is the room she saw Ace in (RoomOf).
        CaughtHeard = !outside && SoundsHeard > 0 && Time.time - lastSoundAt < 8f && (mood == Mood.Searching || mood == Mood.Looking);
        CaughtRoom = outside ? (sawThrough == Through.Door ? NightThings.Cold.Door : NightThings.Cold.Window) : RoomOf(lastSeen);
        mood = Mood.Caught;
        mark = 1f;
        held = true;
        Catches++;
        if (outside)
        {
            CaughtOutside();
            return;
        }
        if (pose == Pose.Standing && aceT != null)
        {
            turnTo = aceT.position;
            turning = true;
        }
        Say(Barks.PoolLine("grace", "grace.caught"), "Ace?! What on earth—", 3f, force: true);
        Sfx.Play2D("grace.caught");
        bool ended = NightCycle.Instance != null && NightCycle.Instance.Caught(NightCycle.WhereSeen(CaughtRoom), CaughtHeard, CaughtRoom);
        Debug.Log($"[Grace at home] She caught Ace at {GraceNight.Clock(hour)} ({Doing}); " +
                  (ended ? "the night ends on \"Caught.\"" : "no night cycle to end the night (a lab without one)") + ".");
    }

    void CaughtOutside()
    {
        OutsideCatches++;
        // Held from the moment she saw him, as the night cycle holds him indoors; free again when the night is put away.
        if (!holdingAce) { PlayerMovement.Hold(caughtHold); holdingAce = true; }
        Sfx.Play2D("grace.caught");
        catching = true;
        beat.Clear();
        beat.Push(ComeToTheGlass());
        Debug.Log($"[Grace at home] She saw Ace outside at {GraceNight.Clock(hour)} ({Doing}), through her " +
                  (sawThrough == Through.Door ? "open door" : "front window") + ": she comes to say it.");
    }

    // She stands (if she was sitting) and comes to her front window, or to her entry if she saw Ace through her open door, faces
    // him and says it; a few seconds at most, then she says it from wherever she has got to. Her walk is her own (Move lets her
    // walk while catching); Ace can't move.
    IEnumerator ComeToTheGlass()
    {
        int spot = sawThrough == Through.Door ? GraceHouseMap.Entry : GraceHouseMap.FrontWindow;
        float limit = Time.time + CatchWalkLimit;
        IEnumerator go = GoTo(spot);
        while (Time.time < limit && go.MoveNext()) yield return null;
        if (aceT != null)
        {
            IEnumerator face = Face(aceT.position);
            while (Time.time < limit + 1f && face.MoveNext()) yield return null;
        }
        SayItAndEnd();
    }

    // The end of the beat: her line from where she stands, and the night ends on "Caught.", saying where she saw Ace from.
    // Called as the last line of the beat itself (ComeToTheGlass, run by Advance(beat)) and from Settle (a jump in the clock
    // mid-beat): either way the beat is over, so it is cleared here; Advance leaves a stack its step has cleared alone.
    void SayItAndEnd()
    {
        if (!catching) return;
        catching = false;
        beat.Clear();
        turning = false;
        Say(Barks.PoolLine("grace", "grace.caught"), "Ace?! What on earth—", 3f, force: true);
        string where = sawThrough == Through.Door ? "from her front door" : "from her front window";
        bool ended = NightCycle.Instance != null && NightCycle.Instance.Caught(where, false, CaughtRoom);
        // No night cycle to end the night (a lab without one): Ace isn't left standing held.
        if (!ended && holdingAce) { PlayerMovement.Release(caughtHold); holdingAce = false; }
        Debug.Log($"[Grace at home] She caught Ace {where} at {GraceNight.Clock(hour)} ({Doing}); " +
                  (ended ? "the night ends on \"Caught.\"" : "no night cycle to end the night (a lab without one)") + ".");
    }

    // A line from her (over her head; from her pillow in bed). Not twice within a moment, unless it must be said (caught).
    void Say(string line, string fallback, float seconds = 0f, bool force = false)
    {
        string text = string.IsNullOrWhiteSpace(line) ? fallback : line;
        if (Speaker == null || !force && Time.time - lastBark < .8f) return;
        lastBark = Time.time;
        Barks.Say(Speaker, "grace", text, seconds);
    }

    void FindAce()
    {
        if (ace != null) return;
        ace = FindAnyObjectByType<PlayerMovement>();
        if (ace == null) return;
        aceT = ace.transform;
        aceController = ace.GetComponent<CharacterController>();
        view = ace.GetComponent<CafeViewMode>();
    }

    // ================================================================== reports

    /// <summary>What she's doing, in a few words (reports, the checks' notes).</summary>
    public string Doing
    {
        get
        {
            if (!nightOn) return "not at night";
            if (away) return outAllNight ? "out all night" : "out (her house dark)";
            if (street) return "on her way home along the pavement";
            if (mood == Mood.Caught) return catching ? "has caught Ace outside, coming to say it" : "has caught Ace";
            if (mood == Mood.Woken) return "woken, her lamp on, looking round from her bed";
            if (mood == Mood.Searching) return "come to look where she noticed Ace";
            if (mood == Mood.Looking) return "stopped to look (\"Hm?\")";
            if (AtTheWindow && pose == Pose.Standing && route.Count == 0) return "at her front window with her tea, looking out";
            switch (pose)
            {
                case Pose.Seated: return tvOn ? "in her armchair, watching TV" : "in her armchair";
                case Pose.SittingDown: return "sitting down in her armchair";
                case Pose.StandingUp: return "getting up from her armchair";
                case Pose.InBed: return station == Station.Asleep ? (bedsideLamp != null && bedsideLamp.enabled ? "in bed, about to turn her lamp off" : "asleep") : "in bed, her lamp on";
            }
            if (route.Count > 0) return $"walking ({Step}), to {(goal >= 0 ? GraceHouseMap.Spots[goal].name : "the next spot")}";
            return lastSpot >= 0 ? GraceHouseMap.Spots[lastSpot].name : "standing";
        }
    }

    /// <summary>Which of her lights are on (reports).</summary>
    public string LightsNow()
    {
        var on = new List<string>();
        if (standardLamp != null && standardLamp.enabled) on.Add("the standard lamp");
        if (tvOn) on.Add("the TV");
        if (kitchenLight != null && kitchenLight.enabled) on.Add("the kitchen light");
        if (landingLight != null && landingLight.enabled) on.Add("the landing light");
        if (bedsideLamp != null && bedsideLamp.enabled) on.Add("her bedside lamp");
        return on.Count == 0 ? "all dark" : string.Join(", ", on);
    }

    public bool Lit(Light l) => l != null && l.enabled;
    public bool FrontWindowGlows => curtainsLit == null || curtainsGlow;

    public string Describe() =>
        $"Grace at home: {Doing} at {GraceNight.Clock(hour)} ({(plan == null ? "no night" : plan == GraceNight.Thursday ? "her Thursday" : plan == OutAll ? "out all night" : "her usual night")}, " +
        $"step {stepNow}: {Step}); lights: {LightsNow()}; her bedroom doors {(DoorsShut ? "shut" : DoorsOpen ? "open" : "swinging")}; " +
        $"her mark {mark:0.00}{(seeing ? seeingOutside ? " (she sees Ace outside)" : " (she sees Ace)" : "")}; noticed {Notices}, came to look {Searches}, woken {Wakes}, heard {SoundsHeard}, " +
        $"creaks {Creaks}, doors opened {CreakyOpens} creaking and {QuietOpens} quietly, Ace hid {Hides}, caught {Catches} ({OutsideCatches} outside); " +
        $"her front window: at it {WindowLooks} time(s) ({WindowHours()}), {OutsideSightings} look(s) saw Ace outside; from the street: {Outside()}.";
}
