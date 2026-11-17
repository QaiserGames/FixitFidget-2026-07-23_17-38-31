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
// Her night (GraceNight has the times, and her night as she walks it): her armchair and the TV from 11 PM, the kettle at
// 11:35, back to her armchair with her tea at 11:50 (a moment at her front window on the way), up to bed at 12:50 (the TV and
// her lamp off, the hall and landing lights on and off along her way, her bedside lamp on, her bedroom door shut behind her),
// her lamp off at 1:20, a glass of water at 2:15 (her lamp, her door, the landing and hall lights, down to the sink and back),
// asleep again at 3:25. Thursdays she's out till 1:30 AM, comes home along the pavement and in at her front door, makes tea,
// and is in bed by 1:50. The street reads it all from her windows: the front window lit (the TV flickering through it), then
// a bedroom bay, then dark (NightHomes lights her bays as her bedside lamp says; her front window's curtains glow while the
// front room's lamp is on).
//
// Playtest 4 (10 Oct 2026; the veteran at 12:19 AM: "From the night overhead I can't pick out her window, or tell whether
// it's lit or dark"; the first hour: "at night the saffron house looks brown", no marker for her step): from the overhead
// her street wall is seen edge on, so her windows' light now falls where the camera does look, on her pavement. A porch
// light under the bay over her door, on all night every night (her house, her step and Barnaby on it); her front room's
// light out of her front window onto the pavement while her standard lamp is on, the TV's colour jumping in it; her
// bedroom's out of the bay while her bedside lamp is on (Fixit Fidget > Playtest 4 > Night > 1 puts the three lights in).
// They are outside her walls and none of them is one of her lamps: what she sees by (7 m lit, 3 m dark) is unchanged. And
// Listens: where a noise can be heard (inside her walls while she's home; since 16 Nov her stoop too, below), the only place the
// noise rings show (NoiseRings).
//
// Her body: the café's patron body in her own look, put in her house at nightfall the way the man at the bins is put in
// his dumpster (no brain, no navigation mesh: she walks her house's own ways, GraceHomeWays, with the café's walk, and sits in
// her armchair with the café's sit). In bed her body is put away and the slept-in quilt shows her.
//
// Her eyes and ears (only for Ace inside her house): she sees in a 110° cone, 7 m where it's lit and 3 m where it isn't,
// walls and furniture in the way (rays twice a second, at two points on Ace's capsule: its head and its chest, so a crouch
// behind anything 1.1 m tall hides Ace from more than about 1.5 m); watching TV, only the 60° toward the screen, at half
// the rate.
// She hears what Ace's steps already send (NightNoise: walking 4 m, sneaking 1 m), the rustle of taking something
// indoors (3 m), the creaky board and tread (one on her landing, one on her first flight) and her bedroom doors opened at a walk
// (5 m). Her mark (the "?" beside her head, NoticeMark) fills as GraceNight says: at a third "Hm?", she stops and looks where
// she noticed Ace; with it at half or more and Ace gone from her view she comes to look there (from a point that sees the
// place: round any cover in the way), looks round, and goes back to what she was doing; full, she has caught Ace ("Ace?! What
// on earth—", and the night ends on "Caught.": NightCycle.Caught). Asleep she sees nothing; a loud sound near her wakes her for
// 20 s: her lamp on, "Hello?", a look round from her bed.
//
// Her front window (12 Oct 2026; playtest 4's ★1, the veteran: "on the route a careful player takes ... there is no
// nerve"; the Producer's pick: "Grace sees out of her front window", her existing sight, no new rule). Her eyes reach
// outside her walls too: Ace in front of her house, within 7.5 m of her street wall, is looked at like Ace indoors (the
// same cone, rates and ranges), lit by her porch light and her front window's light on the pavement (LitOutside: a spot's
// pool, as her lamps' pools are read inside), with the same rays: her walls, the pier between her door and her window, her
// shut door and her two curtain panels block; the clear glass of her front window doesn't (the night gives the pane a
// collider of its own, by name: GraceHouse.FrontGlassName). The scene's geometry decides the rest, and it is narrow: the
// drapes leave a 0.94 m slot of clear glass, and her step itself is behind the pier. So on her way back from the kettle with
// her tea she stands at her front window a moment before she sits down (windowSeconds, about 8 s: 12:04-12:14 AM): the
// minutes the pavement in front of her door (1-3 m out, under her porch light) and the near road are watched. She looks out
// from the window's north end, by the drape, through the window's two clear middle lights, toward the pavement in front of her
// door and the road beyond it (StreetAhead, about 32° off straight out), and her 110° cone takes in the pavement from the north
// end of her bay to well past her door. Pressed against her door, Ace is out of her sight; out on the pavement in front of it,
// "Hm?" in about 0.7 s and caught in about 2 s standing, twice that crouched where the glass shows him. (By the geometry, a step
// back from her door the line from her eye to a crouched head meets her window's transom rail, about 1.3 m up, unless her eye
// is over about 1.75 m, and the line to a crouched chest meets the rail too or runs through her railing's bars: at her eye's
// usual 1.67-1.71 m a crouched Ace there is hidden, or glimpsed between the bars. About 2 m out the glass shows his head over
// the rail. The window lab, 1 Nov 2026.) Seen outside at "Hm?" she looks toward the window as she looks toward anything; past
// half she comes to the glass to look (her existing search, from her window); full, she says it from the glass, Ace held from
// the moment she saw him, and the night ends on "Caught." as inside (NightCycle.Caught, which says where she saw Ace from).
//
// Ace hides behind her furniture, crouched (playtest 3 session 5, 9 Oct 2026: "the hide buttons out"; the plan's cover: her
// sofa's back, her sideboard, the island, her bureau, the bedroom armchair, the box stacks), and opens her bedroom doors
// (BedroomDoorsZone: at a walk at once, with a creak; sneaking, slowly and quietly). The cupboard under the stairs and her
// wardrobe are no longer places to hide: a button that hides Ace got him caught. Hiding (HidingPlace, Hide, ComeOut) stays
// for a real closet with a door, if one ever comes; nothing makes a place to hide tonight.
//
// ROUND 4 (7 Nov 2026; his n7 pick a, a7, D13b A):
//   * At arm's length she notices Ace (D13b A, the integrator's question after clip r3943 of 1 Nov: she passed a metre from Ace,
//     side-on, and nothing happened), inside her cone or not, unless Ace is behind her and sneaking: an awake Grace with Ace
//     within ArmsLength of her, on her floor, nothing solid between, is looked at as if close up (her mark fills about 1 s lit,
//     3 s dark, half as fast sneaking or while the TV has her). Behind her (more than BehindFrom off her front) and sneaking,
//     she doesn't. Asleep she sees nothing, as before.
//   * The scare on the way out (NightScare has the rules): once a night Ace goes into her house, between taking the thing and
//     her door, a creak, the landing light, footsteps on the stairs: she comes down her stairs, looks down the stairwell, "Hello?",
//     listens, and goes back up; the light goes off about 10 s after the creak. A step of her routine (TheScare), like her glass
//     of water, so whatever she hears meanwhile pauses it and her ears and eyes decide the rest. The take is the rustle (Heard).
//     Her footsteps on the stairs are heard (the soft creak, ScareSteps) the whole way.
//   * When she catches Ace, why (the Caught card says it, NightCycle.Caught): she heard Ace (a sound brought her) or saw Ace,
//     and where (RoomOf: in her kitchen, on her stairs...); the night's record keeps it for her cold day (NightLedger.CaughtBy).
//
// HER NEW HOUSE (16 Nov 2026; the kit pass's tech design, claude/grace-house-kitpass-design-2026-11-16.md §1, §3, §6). His note
// of 15 Nov: "it should be wider or bigger, because its very constricted when i go inside the house ... remember everyones
// interior design of the houses should be open, so that ace can sneak around in the houses". Her house is now 8 x 14 m a floor
// on two floors, nine rooms, a set of its own off the street (GraceHouse.cell: her street door leads in with the night's blink).
// What that changed here, and why; what the player knows of her (her mark, "Hm?", her searches, the cups, the cover, the TV,
// the quilt, the scare's beat) is as it was:
//   * Her map is the plan's: she walks GraceHomeWays (her body kept 0.34 m clear of the walls and furniture, the stairs between
//     the floors) from and to GraceNight.Points (the plan's stations: her armchair, the kettle, her window, her bed, her front
//     door, the foot and top of the stairs; and her named points: the sink under the window, the TV's screen, her pillow, her
//     doors' middles, the scare's tread), at walkSpeed on the flat and stairsSpeed on the flights (the route's points carry their
//     height). Her old house's 29 spots and 33 ways (GraceHouseMap) are retired.
//   * Her hours are new (GraceNight: one cup of tea, bed at 12:50, water at 2:15), timed by these very walks.
//   * Her lamps are the plan's, by name (GraceHomeLamp: the glow follows the light), switched along her way as she steps from
//     room to room (WayLamps); lamps she never touches stay off (her hall's two pendants are on one switch). Lit is the
//     room's: a room is lit while one of its lamps is on (GraceHouse.RoomLit), per storey; on her stairs, the hall's or the
//     landing's (the stairwell is open between them).
//   * Her bedroom has two doors (a pair of leaves each: from the landing and from the photo room), her pillow 2.4 m from each:
//     opened at a walk, a creak she hears; sneaking, nothing. The photo room's stays shut all night (she doesn't use it; found
//     open as she goes back to bed, she shuts it too); the landing's stands open while she's up, is shut behind her at bedtime,
//     and opened and shut again for her water and the scare.
//   * A creaky board on her landing just outside her landing door (3.2 m from her pillow: a creak at a walk wakes her) and a
//     creaky tread on her first flight (the third from the bottom; 5.4 m from her pillow, just out of it), as her old house had
//     its creaky treads; a step that crosses either at any frame rate creaks (a quick step can't skip a 0.25 m tread at 15 fps).
//   * Her window watch: the street front is as it was, so at her window her eyes look out from the street front's own window,
//     in the street frame (GraceHouse.Street: her new house's plan laid out from her street door), through its clear glass or
//     her open door only (ThroughTheFrontWall: the street front's own geometry, whatever colliders it keeps tonight), with the
//     street's own colliders (her railing, her step), as they did before. The plan's window (her bay, 5.5 m along) stands 0.9 m
//     along from where the street front's window is, so her eye is shifted there (StreetEye). From anywhere else in her house
//     she never sees the street.
//   * Her ears reach across her front door only for what is done to the door itself (a knock, a lock pick: neither in the game
//     yet), heard where it would be in her house, just outside her front door (GraceHouse.StreetToCell: the two frames are
//     turned alike); a step on her stoop, the pavement and the street stay as calm as they were (her old house heard nothing
//     outside its walls).
//   * The scare (the design's call 5): she comes out of her bedroom, along her landing and two treads down her upper flight from
//     the top, and looks down the stairwell toward her front door: "Hello?" about 8.1 s after the creak, the landing light off at
//     the top about 10.5 s after it, as before (NightScare's numbers unchanged; to the half landing the light would go off 16 to
//     17 s after the creak).
//   * Thursdays her way home along the pavement is as it was, and it is one walk, never a move: drawn on the street, or in the
//     street's copy round her house while Ace is inside to see her come up her step and in at her front door (ComeHome).
//
// THE QA READ OF HER NIGHT (16 Nov 2026, later; claude/qa-grace-night-2026-11-16.md: 2 blockers, 5 majors, 7 minors, found by
// reading and by a probe of 37,786 places, before any play). What changed, each where it is noted in full:
//   * B1: she always arrives. A floor point beside the foot or the top of her stairs was routed as a point ON her stairs; she
//     stopped beside it for good, her search never ended and her night never ran again (GoTo, OnTheLine).
//   * B2: on the street her mark, "Hm?" and her caught line show at her street window or her street door (Speaker,
//     PlaceStreetVoice): they were pinned to her body, 900 m away in her house.
//   * M1: a step on her stoop isn't heard (HearsAt), and the street shows a faint light at her nets whenever a lamp is on
//     anywhere in her house (GraceHouse.NetsFaint): no more dark house with her up and about.
//   * M2: Thursday, above.
//   * M3: the scare has teeth: her eyes pass her balusters (Clear, GraceHouse.EyesPass), a walking step carries 6 m
//     (NightNoise), and "Hold still." goes when Ace leaves her house (TheScare's note has the numbers).
//   * M4: walking 6 m (NightNoise has the table and the reasons).
//   * M5: her hall's two pendants are on one switch (Lamp); lit stays the room's (Lit has why).
//   * m1 her shape at her nets follows her eyes (AtHerGlass); m3 a noise high in a ground-floor room is not "upstairs"
//     (LookFrom); m5 the pocket doors' leaf ends are solid and in the plan; m6 no list made a frame she walks (DoorInHerWay);
//     m7 the rules count one check a way (GraceRuleChecks). m2 is M1's faint light. m4 (bed 14 minutes late if Ace left her
//     photo room door open) is kept: her bay still shows her lamp on, so the street tells the truth.
//   * In her old house (GraceHouse.cell off: its rooms are switched off in the scene) she says so once and stays out of sight.
//
// While Ace is elsewhere nothing here costs more than her timeline and her walk. Nothing new allocates a frame: her ways are
// built once, at nightfall (GraceHomeWays: two floors' grids, a few tens of milliseconds), and a way is found once a walk.
// Built by Fixit Fidget > Night > Grace's new house (GraceHomeBuild), on her house's root beside GraceHouse.
// ---------------------------------------------------------------------------
[DisallowMultipleComponent]
[DefaultExecutionOrder(30)]   // after NightWalk (0) moves the clock on; before her body's look and city body (120, 150)
public sealed class GraceAtHome : MonoBehaviour
{
    [Header("Built by Fixit Fidget > Night > Grace's new house (GraceHomeBuild)")]
    public GraceHouse house;
    [Tooltip("Her look at night: her stand-in look by day (Character_BusinessWoman), a city look nobody else wears.")]
    public GameObject look;
    [Tooltip("The Lights of her lamps (the plan's \"her standard lamp\", \"her bedside lamp\", \"the landing light\", \"the kitchen light\"): " +
             "she switches the lamps themselves by their names (GraceHomeLamp), so their glow follows; these are for the reports and checks.")]
    public Light standardLamp, bedsideLamp, landingLight, kitchenLight;
    [Tooltip("The TV's light over the front room (the plan's lamp \"the TV\"; night only; it flickers while the TV is on).")]
    public Light tvLight;
    [Tooltip("The TV: its screen glows while it's on.")]
    public Renderer tv;
    [Tooltip("Her front window's curtains on the street front: they glow toward the street while the front room's lamp is on.")]
    public Renderer frontCurtains;
    public GameObject quiltMade, quiltAsleep;
    [Tooltip("Her old house's bedroom doors' hinges (west leaf / east leaf). Not set in her new house: her doors there are GraceHouse.Door.")]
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
    [Range(0f, 30f)] public float windowSeconds = GraceNight.WindowSeconds;

    [Header("Her pace")]
    [Range(.5f, 1.6f)] public float walkSpeed = GraceHomePlan.HerWalk;
    [Range(.3f, 1.2f)] public float stairsSpeed = GraceHomePlan.HerStairs;
    [Range(90f, 720f)] public float turnSpeed = GraceNight.TurnSpeed;

    [Header("Thursdays: home along the pavement")]
    [Tooltip("Her way home (world points, the far end first, ending on the pavement level with her door): from the corner the " +
             "dusty rose house's neighbour comes round (NightWalk), down the street side of the pavement, clear of the stoops' " +
             "railings and the signal post at her corner (the Thursday check walks it with a capsule her size). She appears at the " +
             "nearest point of it the camera can't see, timed to be at her door at 1:30.")]
    public Vector3[] wayHome = { new Vector3(-15.9f, -.02f, 19.4f), new Vector3(-15f, -.02f, 18f), new Vector3(-15f, -.02f, -3.6f) };

    // ---- where things are in her house (plan metres: x east, y toward the street, z up from the ground floor; GraceNight.Points
    // reads them from the plan) ----
    static Vector3 V((float x, float y, float h) p) => new Vector3(p.x, p.y, p.h);
    static readonly Vector3 ArmchairPoint = V(GraceNight.Points.Armchair), KettlePoint = V(GraceNight.Points.Kettle),
        SinkPoint = V(GraceNight.Points.Sink), WindowPoint = V(GraceNight.Points.Window), BedPoint = V(GraceNight.Points.Bed),
        StairFootPoint = V(GraceNight.Points.StairFoot), StairTopPoint = V(GraceNight.Points.StairTop),
        InsideTheFrontDoor = V(GraceNight.Points.InsideTheFrontDoor), ScarePoint = V(GraceNight.Points.TheScare);
    static readonly Vector3 TvScreen = V(GraceNight.Points.TvScreen), KettleTop = V(GraceNight.Points.KettleTop), SinkTap = V(GraceNight.Points.SinkTap);
    static readonly Vector3 BedMiddle = V(GraceNight.Points.BedMiddle), Pillow = V(GraceNight.Points.Pillow), RoomFromBed = V(GraceNight.Points.RoomFromBed);
    static readonly Vector3 LandingDoorMiddle = V(GraceNight.Points.LandingDoor), PhotoRoomDoorMiddle = V(GraceNight.Points.PhotoRoomDoor),
        FrontDoorMiddle = V(GraceNight.Points.FrontDoorMiddle);
    static readonly Vector3 CreakyBoard = V(GraceNight.Points.CreakyBoard), CreakyTread = V(GraceNight.Points.CreakyTread);
    /// <summary>Her body and the room her ways keep round it (metres): walks.py's, so the plan's walks are hers.</summary>
    const float Radius = GraceHomePlan.HerRadius + GraceHomePlan.WayMargin;
    // The creaky board and tread as boxes (half sizes, plan metres): the board across the landing (the landing is 1.26 m wide
    // there: Ace's middle is always on it) and a metre along it, so every way to her door crosses it; the tread its own 0.25 m
    // deep and the flight's width. Ace's feet within half a metre of their tops.
    static readonly Vector3 BoardHalf = new Vector3(.3f, .5f, .4f), TreadHalf = new Vector3(GraceHomePlan.Stair * .5f, .125f, .5f);
    const float SoftCreak = GraceNight.SoftCreakCarries;   // a creak under a sneaking foot: heard this far (not as far as her pillow)
    const float LookEvery = .5f;           // her eyes look twice a second
    // Where on Ace's capsule she looks: its head, this far under its top, and its chest, this much of its height up (1.8 and
    // 1.1 m standing, 0.8 and 0.55 m crouched: claude/playtest-3-sessions-2-6-plan.md §6.1).
    const float HeadUnderTop = .20f, ChestUp = .55f;
    // Coming to look: points within this of the place (metres, flat) that see it, a crouched head there (0.8 m) from a
    // standing eye (1.6 m) over whatever stands between; rings from a step away.
    const float LookFromReach = 3.5f, LookFromNearest = .8f, StandingEye = 1.6f, CrouchedHead = .8f;
    const float InBedBeforeLampOff = GraceNight.InBedBeforeLampOff;   // seconds in bed before her lamp goes off, at the earliest
    /// <summary>
    /// Round 4 (D13b A): within this (metres, flat, on her floor) an awake Grace notices Ace whatever her cone, unless Ace is
    /// behind her (more than BehindFrom degrees off her front) and sneaking. A long arm's reach: her capsule and Ace's touch at
    /// about 0.6 m, so this is a step away.
    /// </summary>
    public const float ArmsLength = .9f, BehindFrom = 120f;
    // Her doors on her way (a search through a shut door): she reaches for one this far from its line (metres), and stops for it
    // here if it isn't open yet: clear of its 0.6 m leaves whichever way they swing.
    const float DoorReach = 1.5f, DoorStandOff = .9f;
    // Her front door on a Thursday: she holds it open while she's this near it (the design's), for a second at most before she's
    // through.
    const float FrontDoorHold = 1.5f;
    /// <summary>Coming home on the street itself she leaves it once her street door has shut behind her (it takes 0.6 s; Ace may
    /// hold it): no longer than this (seconds). Coming home where Ace is inside to see it, she waits this far (metres) from her
    /// street wall for her front door to stand open.</summary>
    const float StreetDoorShutWait = 2.5f, FrontDoorStandOff = .34f;
    // At her window: she's at it within this of its station (metres, flat).
    const float AtTheWindowWithin = .35f;
    // The gap between her footsteps on the stairs in the scare (seconds).
    const float ScareStepEvery = .42f;
    static readonly GraceNight.Step[] OutAll = { new GraceNight.Step(23f, GraceNight.Act.Out) };

    // ---- her lamps and her doors, by the plan's names (GraceHomePlan.Lamps; GraceHomeDoor) ----
    /// <summary>The lamps her night switches (the plan's names). The house's others stay off: she doesn't go there at night.</summary>
    public const string StandardLampName = "her standard lamp", TvName = "the TV", HallLightName = "the hall light",
                        KitchenLightName = "the kitchen light", LandingLightName = "the landing light", BedsideLampName = "her bedside lamp";
    /// <summary>Her hall's second pendant, at its far end by the kitchen door: on the hall light's switch (Lamp).</summary>
    public const string BackHallLightName = "the back hall light";
    // The plan's rooms her lamps follow (GraceHomePlan.Rooms), and her stairs (no room of the plan's: between two).
    const string HallRoom = "Hall", FrontRoom = "Front room", KitchenRoom = "Kitchen", LandingRoom = "Landing", BedroomRoom = "Her bedroom",
                 DiningRoomRoom = "Dining room", PhotoRoomRoom = "Photo room", BathRoom = "Bath", BoxRoomRoom = "Box room", StairsRoom = "the stairs";

    // ---- her street front, in the street frame (12 Oct 2026, read from the scene and the house's meshes; 16 Nov, moved) ----
    // The street front is as it was (the design's call 2), so its numbers are the old house's, measured in its plan (X along West
    // Street from the south wall, Y from the back wall toward the street, z up: GraceHouseSteps), and moved into the street frame
    // (GraceHouse.Street: her new house's plan laid out from her street door) by where her street door's doorway stands in each:
    // X 1.11, Y 4.31 in the old plan (StreetDoorSteps' bay-window recipe puts the doorway's marker 0.20 m in front of the shell's
    // face, which is Y 4.11; the break-ins' widening left it where it was), StreetDoorX, StreetDoorY in the new. Heights are the
    // same in both (z 0 is the doorway's floor). The opening cut through her street wall (the lining's inside face at old Y 4.02,
    // the shell's outside face at 4.11); the pane in front of the shell (old Y 4.175-4.225: clear glass, hers to look through); its
    // cream trim 10 cm deep in front of the glass (old Y 4.195-4.295): a 9 cm jamb each side, a 4.5 cm mullion up the middle, a
    // 6.5 cm transom rail at 1.3 m, which divide the window into four lights and block a grazing look along the wall; her two
    // curtain panels (Break-ins 1 and 5), hanging 0.5 m wide at each side at old Y 4.22-4.24, which leave the two middle lights
    // clear; her door; her pavement's height.
    const float OldDoorX = 1.11f, OldDoorY = 4.31f;
    /// <summary>Her street door's doorway in the street frame: her front door's middle in her new house's plan (GraceHouse.FrontDoorX,
    /// the plan's 'f' gap) on its street wall's middle plane (GraceHouse.StreetFrame).</summary>
    public const float StreetDoorX = 1.1f, StreetDoorY = GraceHomePlan.D + GraceHomePlan.ExtT * .5f;
    /// <summary>The old house's plan metres to the street frame's: add these (FromTheOldPlan).</summary>
    public const float FromOldX = StreetDoorX - OldDoorX, FromOldY = StreetDoorY - OldDoorY;
    public const float StreetWallInside = 4.02f + FromOldY, StreetWallOutside = 4.11f + FromOldY, GlassY = 4.20f + FromOldY,
                       TrimFrom = 4.195f + FromOldY, TrimTo = 4.295f + FromOldY, DrapesY = 4.23f + FromOldY;
    public const float WindowSouth = 2.635f + FromOldX, WindowNorth = 4.885f + FromOldX, WindowSill = .605f, WindowHead = 2.055f;
    public const float JambSouthFrom = 2.59f + FromOldX, JambSouthTo = 2.68f + FromOldX, JambNorthFrom = 4.84f + FromOldX, JambNorthTo = 4.93f + FromOldX;
    public const float MullionFrom = 3.738f + FromOldX, MullionTo = 3.783f + FromOldX, TransomFrom = 1.297f, TransomTo = 1.363f;
    public const float DrapeSouthFrom = 2.792f + FromOldX, DrapeSouthTo = 3.287f + FromOldX, DrapeNorthFrom = 4.233f + FromOldX,
                       DrapeNorthTo = 4.728f + FromOldX, DrapeBottom = .655f, DrapeTop = 2.005f;
    public const float DoorSouth = .46f + FromOldX, DoorNorth = 1.76f + FromOldX, DoorHead = 2.19f;
    /// <summary>How far in front of her street wall Ace is hers to look at (metres); her eyes' own 7 m lit / 3 m dark do the rest.</summary>
    public const float OutsideReach = 7.5f;
    /// <summary>Her pavement, under her ground floor (metres: the same in both frames).</summary>
    public const float Pavement = -.15f;
    /// <summary>A point of the old house's plan (the street front's own numbers, the old labs' probe points) in the street frame.</summary>
    public static Vector3 FromTheOldPlan(float x, float y, float z = 0f) => new Vector3(x + FromOldX, y + FromOldY, z);
    /// <summary>
    /// What she looks at from her front window (the street frame): the road in front of her door. She looks out from the window's
    /// north end, behind the north drape (where her old house's furniture left room: the old map's spot "at her front window"), so
    /// straight out of it there is only the drape; she looks out through the two clear middle lights, down toward her door, about
    /// 32° off straight out, and her 110° cone then reaches from the north end of her bay to well past her door (the pavement a pace
    /// from her door is 26-30° off her middle, 2 m out in front of it 20-22°, under her window 9-11°).
    /// </summary>
    public static readonly Vector3 StreetAhead = FromTheOldPlan(1.11f, 9.0f);
    /// <summary>
    /// Where her eyes look out from at her window watch, on the street (the street frame): the old window spot, at the street front
    /// window's north end, 0.57 m behind its glass (12 Oct 2026). Her new house's window (the plan's station, in her bay) stands
    /// 0.9 m along her street wall from where the street front's window is, so her eye at it is shifted here (StreetEye): from the
    /// street frame's own image of the station she'd look out of the north wall's inside face, past the window's end.
    /// </summary>
    public static readonly Vector3 WindowSpotOnTheStreet = FromTheOldPlan(4.62f, 3.45f);
    // Her street door, for her way home (the street frame): the old map's "in her doorway" and "in the entry" (inside her door,
    // where the dark of the street front's hall hides her), and the foot and top of her front steps.
    static readonly Vector3 StreetDoorway = FromTheOldPlan(1.11f, 4.05f), InsideHerStreetDoor = FromTheOldPlan(1.11f, 3.35f);
    static readonly Vector3 StoopFront = FromTheOldPlan(1.11f, 5.30f), StoopTop = FromTheOldPlan(1.11f, 4.55f);
    // How long she may take to come to the glass when she has caught Ace outside before she says it from wherever she has
    // got to.
    const float CatchWalkLimit = 4f;

    public enum Mood { Calm, Looking, Searching, Woken, Caught }
    /// <summary>What the line she saw Ace along crossed: nothing (Ace indoors), the clear glass of her front window, her open
    /// doorway; or, for a line that would be blocked, the wall, the pier or a drape (ThroughTheFrontWall).</summary>
    public enum Through { Inside, Window, Door, Wall }
    enum Pose { Standing, SittingDown, Seated, StandingUp, InBed }
    enum Station { Away, Armchair, Kettle, InBed, Asleep }
    // What a walk of her routine switches as she steps from room to room (RoomChanged).
    enum WayLamps { None, Kitchen, ToBed, WaterDown, WaterUp, Home }

    public static GraceAtHome Instance { get; private set; }
    static bool saidOldHouse;
    static GraceHomeWays[] ways;
    // Her stairs' line (GraceHomeWays.Flights: the flights and the half landing), and the steps on and off it from the foot of her
    // stairs and to their top (the plan's stations), foot to top: her ways' grids keep 0.34 m clear of the flights, so the 0.4 m at
    // the foot and the 0.25 m at the top are on no floor's way, and she walks them along the line, as she walks the flights.
    static readonly (float x, float y, float h)[] Flight = StairsLine();
    static readonly (float x, float y, float h) FlightTop = GraceHomeWays.Flights()[GraceHomeWays.Flights().Length - 1];

    static (float x, float y, float h)[] StairsLine()
    {
        var line = new List<(float x, float y, float h)> { (GraceNight.Points.StairFoot.x, GraceNight.Points.StairFoot.y, 0f) };
        line.AddRange(GraceHomeWays.Flights());
        line.Add((GraceNight.Points.StairTop.x, GraceNight.Points.StairTop.y, GraceHomePlan.Up));
        return line.ToArray();
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        Instance = null;
        saidOldHouse = false;
    }

    /// <summary>Her ways round her house, both floors (built once: the plan doesn't change while the game runs).</summary>
    static GraceHomeWays[] Ways => ways ??= new[] { new GraceHomeWays(0), new GraceHomeWays(1) };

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
    /// How many looks her eyes have taken tonight (twice a second: LookEvery). SeesAce is what the last one found, so it is up
    /// to half a second old: a check that has just moved Ace waits for a look taken since before it reads it (16 Nov 2026: the
    /// lab's eyes trials read the look before, and called three hidden places seen in one frame).
    /// </summary>
    public int Looks { get; private set; }
    /// <summary>
    /// The last time she saw Ace (her look, twice a second): her eye as it was (on the street, at her window watch), and the point
    /// on Ace's capsule she saw it by (its head, or else its chest), world. For the checks: the cover check measures that very
    /// line against the cover as drawn (playtest 4: a line from 1.6 m straight over her feet isn't the one she looks along).
    /// </summary>
    public Vector3 SawFromEye { get; private set; }
    public Vector3 SawPoint { get; private set; }
    /// <summary>What that line crossed: nothing (Ace indoors), her front window's clear glass, or her open doorway.</summary>
    public Through SawThrough => sawThrough;
    /// <summary>Her last look saw Ace outside her walls (through her front window).</summary>
    public bool SeesOutside => seeing && seeingOutside;
    /// <summary>Looks (twice a second) that saw Ace outside her walls, this night.</summary>
    public int OutsideSightings { get; private set; }
    /// <summary>Catches of Ace outside her walls (through her window), this night.</summary>
    public int OutsideCatches { get; private set; }
    /// <summary>She stands at her front window with her tea, looking out (her routine's pause on the way back from the kettle).</summary>
    public bool AtTheWindow { get; private set; }
    /// <summary>She stands at her glass now, where her eyes reach the street (CanSeeOutside: her window watch, and when she has
    /// come to the glass for Ace caught outside). What the street shows of her (GraceHouse: her shape at her nets) follows this,
    /// not her routine's flag: that stayed up while a "Hm?" had walked her off to look (the QA read of 16 Nov, m1).</summary>
    public bool AtHerGlass => nightOn && !away && body != null && CanSeeOutside;
    /// <summary>How often her routine has brought her to her front window, this night.</summary>
    public int WindowLooks { get; private set; }
    /// <summary>She has caught Ace outside and is on her way to the glass to say it; the night ends once she has.</summary>
    public bool Catching => mood == Mood.Caught && catching;
    /// <summary>Ace's feet where she last saw Ace (world).</summary>
    public Vector3 LastSeenFeet => lastSeen;
    /// <summary>Where her eyes are now (world): her head bone a little forward, or her pillow in bed. For the checks.</summary>
    public Vector3 EyeNow => body == null ? (house != null ? W(Pillow) : transform.position) : Eye(out _, out _, out _);
    /// <summary>Where her eyes look out onto the street from now (world, on the street: her window watch's eye, StreetEye), for the
    /// checks, which work out from it what the glass should show her (ThroughTheFrontWall) before they put Ace there.</summary>
    public Vector3 WindowEyeNow => StreetEye(EyeNow);
    public bool TvOn => tvOn;
    /// <summary>Both her bedroom doors shut (and not opening). No doors built: true.</summary>
    public bool DoorsShut => IsShut(landingDoor) && IsShut(photoRoomDoor);
    /// <summary>Her way's bedroom door (the landing's) open (and not shutting). No door built: false.</summary>
    public bool DoorsOpen => landingDoor != null && landingDoor.IsOpen && landingDoor.Target > .5f;
    public bool AceHidden => hiddenIn != null;
    /// <summary>Ace's way through her landing door (BedroomDoorsZone); the photo room's is PhotoRoomDoorsZone.</summary>
    public BedroomDoorsZone DoorsZone => landingZone;
    public BedroomDoorsZone PhotoRoomDoorsZone => photoRoomZone;
    public Transform Body => body != null ? body.transform : null;
    /// <summary>Where she is (plan metres: her house's, x east, y toward the street, z up from the ground floor; on her Thursday's
    /// way home along the pavement, the street frame's).</summary>
    public Vector3 Feet => feet;
    /// <summary>The named point of her house she's at, or last reached (GraceNight.Points' names: "armchair", "kettle", "sink",
    /// "window", "bed", "front door", "stair top", "the scare"...); "" on the street or when she has come to look somewhere.</summary>
    public string At => pointName;
    /// <summary>Retired with her old house's map (GraceHouseMap's spots, 16 Nov 2026): always -1. Where she is: At, Feet.</summary>
    public int Spot => -1;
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
    public bool HoldStillShowing => scareOn && scareTeaching && LandingDarkAt < ScareStartedAt && house != null && house.Viewing;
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
    /// <summary>Retired with her old house's map (16 Nov 2026): always -1. Where she last came to look from: SearchedFromPoint.</summary>
    public int SearchedFrom => -1;
    /// <summary>Where she last came to look from (plan metres), or NaN before she has.</summary>
    public Vector3 SearchedFromPoint { get; private set; } = new Vector3(float.NaN, float.NaN, float.NaN);
    public string Why { get; private set; } = "";

    // ---- the night ----
    bool nightOn, away, street, outAllNight, homecoming;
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
    Transform voice, streetVoice;
    bool noticedOutside;
    Renderer[] bodyParts = Array.Empty<Renderer>();
    GameObject partsOf;
    bool bodyDrawn = true, hasWalkRate, hasWalking, hasSeated;
    static readonly int IsWalkingHash = Animator.StringToHash("IsWalking");
    static readonly int WalkRateHash = Animator.StringToHash("WalkRate");
    static readonly int SeatedHash = Animator.StringToHash("Seated");
    static readonly int SittingState = Animator.StringToHash("Sitting");
    static readonly int IdleState = Animator.StringToHash("CharacterArmature|Idle");

    // ---- the mover (plan metres: in her house; on her Thursday's way home, the street frame) ----
    Vector3 feet, segmentFrom, seatFeet, feetBefore;
    float yaw, seatYaw, walkChange;
    readonly List<Vector3> route = new List<Vector3>();
    Vector3 goal;
    bool hasGoal;
    string goalName = "", pointName = "";
    bool held, walkingNow, walkingShown, turning, saidNoWay;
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
    Light[] outsideLights = Array.Empty<Light>();   // her porch light and her front window's light on the pavement
    // Caught outside: the beat (she comes to the glass, says it) runs on its own while her mood is Caught, Ace held meanwhile.
    readonly Stack<IEnumerator> beat = new Stack<IEnumerator>();
    readonly object caughtHold = new object();
    bool holdingAce;

    // ---- Ace ----
    PlayerMovement ace;
    AceBody aceBody;   // 16 Nov 2026 (FX6): his body turns to the scare's sounds (StageTheScare)
    Transform aceT;
    CharacterController aceController;
    CafeViewMode view;
    HidingPlace hiddenIn;
    BedroomDoorsZone landingZone, photoRoomZone;
    float hiddenSince;
    Vector3 aceFeetBefore;
    bool aceFeetKnown, aceOnBoard, aceOnTread, herOnBoard, herOnTread;
    readonly object doorsHold = new object();

    // ---- the scare on the way out (Round 4) ----
    // Its own random numbers (when a later night's scare comes), never UnityEngine.Random: the day's customers come from that.
    static readonly System.Random ScareRng = new System.Random();
    bool scareOn, scareDone, scareClosed, scareTeaching;
    float scareAt = -1f, tookAt = -1f, nextScareStep;

    // ---- the house ----
    GraceHomeDoor landingDoor, photoRoomDoor, aceDoor;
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
    bool holdingStreetDoor;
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
        outsideLights = new[] { porchLight, frontSpill };
    }

    void OnDisable()
    {
        if (nightOn) EndNight();
        if (house != null && house.house != null) NightHomes.StopDriving(house.house);
        if (Instance == this) Instance = null;
    }

    // Her old rooms, a moment into a night they sit out: with her new house in the scene too (a lab plays it there before it is
    // put in for good) nothing is wrong, and it is a plain line; a warning only when there is no new house to play her night in.
    // Never said at all if her old rooms were switched off meanwhile (this never runs then).
    void SayOldHouse()
    {
        if (sayOldHouseAt < 0f || Time.time < sayOldHouseAt) return;
        sayOldHouseAt = -1f;
        if (saidOldHouse) return;
        saidOldHouse = true;
        bool newHouseHere = false;
        foreach (GraceAtHome other in FindObjectsByType<GraceAtHome>())
            if (other != this && other.house != null && other.house.cell) { newHouseHere = true; break; }
        if (newHouseHere) Debug.Log("[Grace at home] Her old rooms stay out of tonight: her new house is in the scene, and her night runs there.");
        else Debug.LogWarning("[Grace at home] Her house here is the old one (GraceHouse.cell is off): her night runs in her new house only " +
                              "(Fixit Fidget > Night > Grace's new house), so she stays out of sight tonight.");
    }

    float sayOldHouseAt = -1f;

    void Update()
    {
        NightWalk night = NightWalk.Instance;
        bool on = night != null && night.Active && house != null;
        if (on && !nightOn) BeginNight(night);
        else if (!on && nightOn) EndNight();
        if (!nightOn) return;
        SayOldHouse();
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
        feetBefore = feet;
        Move(dt);
        ScareSteps();
        StageTheScare();
        HerCreaks();
        Doors();
        HoldHerFrontDoor();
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
        outsideLights = new[] { porchLight, frontSpill };
        if (plan != OutAll && !house.cell)
        {
            // Her old house's rooms are switched off in the scene (her new house is a set of its own): nothing here walks them.
            Why = "her old house (GraceHouse.cell is off): she lives in her new house now";
            plan = OutAll;
            // Said a moment into the night, not now (SayOldHouse): a lab puts her new house into the playing scene as Play begins
            // and switches her old rooms off, a frame or two after a night that starts at once has begun here.
            if (!saidOldHouse && sayOldHouseAt < 0f) sayOldHouseAt = Time.time + 1.5f;
        }
        if (plan != OutAll && !MakeBody())
        {
            Why = "no body to put in her house (the patron prefab is missing): she's out tonight";
            plan = OutAll;
        }
        // Her ways (both floors' grids, a few tens of milliseconds) at nightfall, not on her first walk.
        if (plan != OutAll && Ways == null) plan = OutAll;
        MakeVoice();
        FindHerDoors();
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
        seeingOutside = catching = homecoming = noticedOutside = false;
        aceFeetKnown = false;
        saidNoWay = false;
        OutsideSightings = OutsideCatches = WindowLooks = 0;
        AtTheWindow = false;
        beat.Clear();
        ResetTheScare();
        // Every lamp of her house off before her night lights the ones it uses (lamps she never touches stay off).
        AllHerLampsOff();
        Settle(hour);
        feetBefore = feet;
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
        if (aceAtDoors) { aceAtDoors = false; aceDoor = null; PlayerMovement.Release(doorsHold); }
        ReleaseTheStreetDoor();
        homecoming = false;
        AllHerLampsOff();
        foreach (Light l in new[] { standardLamp, bedsideLamp, landingLight, kitchenLight, tvLight }) if (l != null) l.enabled = false;
        SetTv(false, false);
        OutsideLights();   // the night is over: the porch light and her windows' light on the pavement off
        if (tvLight != null && tvBaseKnown) tvLight.intensity = tvBase;
        if (house != null && house.house != null) NightHomes.Drive(house.house, 1, false);
        RestoreCurtains();
        Quilt(false);
        // By day her doors stand as the house was built (nobody walks in it by day).
        foreach (GraceHomeDoor d in new[] { landingDoor, photoRoomDoor }) if (d != null) d.SetNow(d.startOpen);
        foreach (Collider c in leafColliders) if (c != null) c.enabled = true;
        RemoveZones();
        if (body != null) Destroy(body);
        body = null;
        if (voice != null) Destroy(voice.gameObject);
        voice = null;
        if (streetVoice != null) Destroy(streetVoice.gameObject);
        streetVoice = null;
        noticedOutside = false;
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
    // navigation agent off the navigation mesh, no café glances), in her look; under her house's root, so the house's
    // floors never count it as theirs.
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
        voice.position = W(new Vector3(Pillow.x, Pillow.y, GraceHomePlan.Up + .62f)) + Vector3.up * (.45f - 2.15f);
        if (streetVoice == null)
        {
            var onTheStreet = new GameObject("Grace's voice, at her street front (while the night runs)");
            onTheStreet.transform.SetParent(transform, false);
            streetVoice = onTheStreet.transform;
        }
    }

    // Where she sits: the café's own sum (NpcSeating.Placement) for a seat at the armchair's cushion, facing the TV.
    void WorkOutTheSeat()
    {
        Vector3 standAt = ArmchairPoint;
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

    // Drawn, or not: away, in bed (the quilt shows her), or on her upstairs floor while the house hides it (Ace downstairs,
    // looking in from the street; on her stairs she's drawn, with them). The city body's own parts, looked up again whenever
    // its look changes.
    void Show()
    {
        if (body == null) { NoticeMark.Hide(); return; }
        bool drawn = !away && pose != Pose.InBed && !(!street && house.FirstFloorHidden && feet.z > GraceHomePlan.Up - .1f);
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
            if (looking) lookAt.LookAt(mood == Mood.Caught && aceT != null ? Toward(aceT.position) + Vector3.up * .6f : Toward(noticePoint) + Vector3.up * 1.1f, 1f);
            else lookAt.Clear();
        }
        NoticeMark.Show(Speaker, away || street ? 0f : mark);
    }

    /// <summary>Where her lines and her mark are pinned: her body, or her pillow while she's in bed; and while what she has noticed
    /// is outside her house, a point on the street at her window (or her street door), where Ace can see it. Her body is in her
    /// house, off the street (16 Nov 2026): pinned to it, her "?", her "Hm?" and "Ace?! What on earth—" never showed to an Ace on
    /// the pavement, and he was caught at her window watch with no tell (the QA read of 16 Nov, B2). As it was in her old house:
    /// the "?" fills at her glass, "Hm?" pops there.</summary>
    public Transform Speaker => noticedOutside && streetVoice != null ? streetVoice : pose == Pose.InBed || body == null ? voice : body.transform;

    // Her voice at her street front, placed where her eyes are on the street (her window watch's eye) or at her street door (she
    // saw Ace through it, open). Barks and the mark pin 2.15 m over the point they are given.
    void PlaceStreetVoice()
    {
        if (streetVoice == null || house == null) return;
        bool door = sawThrough == Through.Door && house.door != null;
        Vector3 head = door ? house.door.DoorwayPoint + Vector3.up * 1.6f : WindowEyeNow;
        streetVoice.position = head + Vector3.up * (.45f - 2.15f);
    }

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
        Lamp(StandardLampName, true);
        if (withHerTea && windowSeconds > 0f) yield return AtHerWindow();
        yield return SitInHerChair();
        Lamp(KitchenLightName, false);   // already off: it goes off behind her as she leaves the kitchen
        SetTv(true, true);
    }

    // With her tea, she stands at her front window and looks out at the street before she sits down (playtest 4's ★1, 12 Oct
    // 2026): the minutes the pavement in front of her door is watched. Her existing walk and her existing eyes; the only thing
    // new is where she stops. A "Hm?" meanwhile pauses the routine where it is (RunRoutine) and resumes it after. She faces the
    // way the street front's window looks (its spot to the road in front of her door): the two frames are turned alike.
    IEnumerator AtHerWindow()
    {
        yield return Walk(WindowPoint, GraceNight.Points.WindowName, WayLamps.Kitchen);
        yield return Face(W(feet + (StreetAhead - WindowSpotOnTheStreet)));
        WindowLooks++;
        AtTheWindow = true;
        float until = Time.time + windowSeconds;
        while (Time.time < until) yield return null;
        AtTheWindow = false;
    }

    /// <summary>
    /// The hours her routine brings her to her front window ("12:04 AM-12:14 AM"), by the night's clock: each Sit step after a
    /// Tea step (GraceNight.WindowPauses), once she has walked there from the kettle (her real walk: GraceNight.WindowWatches, at
    /// her pace and the night's speed), then Window Seconds there. "never" when she doesn't (a Thursday, or Window Seconds 0).
    /// </summary>
    public string WindowHours()
    {
        var watches = GraceNight.WindowWatches(plan ?? GraceNight.Usual, 1f / HoursPerSecond, walkSpeed, stairsSpeed, windowSeconds);
        if (watches.Length == 0) return "never";
        var text = new System.Text.StringBuilder();
        for (int i = 0; i < watches.Length; i++)
        {
            if (i > 0) text.Append(i == watches.Length - 1 ? " and " : ", ");
            text.Append(GraceNight.Clock(watches[i].from)).Append('-').Append(GraceNight.Clock(watches[i].to));
        }
        return text.ToString();
    }

    IEnumerator SitInHerChair()
    {
        while (pose != Pose.Seated)
        {
            if (pose == Pose.Standing)
            {
                if (!AtPoint(ArmchairPoint) || route.Count > 0) yield return Walk(ArmchairPoint, GraceNight.Points.ArmchairName, WayLamps.Kitchen);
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
        yield return Walk(KettlePoint, GraceNight.Points.KettleName, WayLamps.Kitchen);
        Lamp(KitchenLightName, true);   // on as she stepped into the kitchen; on whatever her way
        yield return Face(W(KettleTop));
        Sfx.Play("grace.kettle", W(KettleTop));
        if (spine != null) spine.Sway(1.2f, 6f);
    }

    IEnumerator GoToBed()
    {
        station = Station.InBed;
        if (pose == Pose.InBed) yield break;
        if (pose == Pose.Seated || pose == Pose.SittingDown) SetTv(false, true);   // the TV off as she gets up
        yield return Walk(BedPoint, GraceNight.Points.BedName, WayLamps.ToBed);
        // Whatever her way switched (a "Hm?" on it can leave a room's change unmet): downstairs dark, her bedside lamp on.
        Lamp(KitchenLightName, false);
        Lamp(StandardLampName, false);
        SetTv(false, true);
        Lamp(HallLightName, false);
        Lamp(LandingLightName, false);
        Lamp(BedsideLampName, true);
        yield return ShutHerDoors();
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
        Lamp(BedsideLampName, false);
    }

    IEnumerator GetWater()
    {
        station = Station.InBed;
        if (pose == Pose.InBed)
        {
            Lamp(BedsideLampName, true);
            float sitUp = Time.time + GraceNight.SitUpForWater;
            while (Time.time < sitUp) yield return null;
            GetOutOfBed();
        }
        yield return HerDoor(true, GraceNight.OpenForWater);
        Lamp(LandingLightName, true);
        yield return Walk(SinkPoint, GraceNight.Points.SinkName, WayLamps.WaterDown);
        Lamp(KitchenLightName, true);
        yield return Face(W(SinkTap));
        Sfx.Play("grace.tap", W(SinkTap));
        float drinking = Time.time + GraceNight.DrinkSeconds;
        while (Time.time < drinking) yield return null;
        yield return Walk(BedPoint, GraceNight.Points.BedName, WayLamps.WaterUp);   // her lamps off behind her as she goes
        Lamp(KitchenLightName, false);
        Lamp(HallLightName, false);
        Lamp(LandingLightName, false);
        yield return ShutHerDoors();
        yield return Face(W(BedMiddle));
        GetInBed();
    }

    // Thursdays: along the pavement from up the street, up her steps and in at her door at 1:30, her hall light on, through to the
    // kitchen and the kettle. Until she has to set off she's out of sight; she appears at the nearest point of her way home the
    // camera can't see, never in view (at once if the clock has been moved on).
    //
    // 16 Nov 2026, later (the QA read, M2): she is never moved. Her way home is one walk in the street frame's own points, which
    // are her house's plan carried out through her door (her stoop at y about 14.3 to 15.1, the pavement beyond), and she is DRAWN
    // where the camera is (Drawn): on the street itself, where her street door opens for her and she leaves the street only once
    // it has shut behind her (StreetDoor's own rule for anyone going in); or, while Ace is in her house, in the copy of the street
    // that stands round it, where she comes along the pavement and up her step, her front door opens for her, and she walks in
    // (as a player inside her old house saw her come up to the door and walk in). The two can't be seen together, and Ace goes
    // from one to the other only through the night's blink, so nobody sees her change places. Before, she stopped inside her
    // street door, let it go, and half a second later was set down in her hall: gone from the street with the door still part
    // open, and in her hall out of nothing, on top of Ace if he stood there.
    //
    // On the street she is blind and deaf, as she has always been (Ace may be out there: a neighbour on the pavement is nobody
    // to catch), and waits for Ace in her way. On her own step with Ace in her house she is home (OnHerStep): her eyes and ears
    // are hers from there, so an Ace standing in her hall as her door opens is seen as anyone would see him, with her mark
    // filling over her head in the doorway; and she still never walks through him (AtHerDoorComingIn).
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
            while (route.Count > 0 && !OnHerStep)
            {
                HoldTheStreetDoor();
                HoldHerFrontDoorComingIn();
                yield return null;
            }
            if (route.Count > 0)
            {
                // On her own step, Ace in her house: she is home. The rest of the same walk takes her in at her front door (it
                // opens for her: HoldHerFrontDoor; she waits for it, and for Ace in her way: Move).
                ReleaseTheStreetDoor();
                street = false;
                homecoming = true;
                while (route.Count > 0)
                {
                    if (feet.y < GraceHomePlan.D - .05f) Lamp(HallLightName, true);   // over her threshold: the switch by her door
                    yield return null;
                }
            }
            else if (!DrawnInHerHouse)
            {
                // In at her door on the street itself: she stands in the dark of the street front's hall and lets her street door
                // go, and leaves the street only once it has shut behind her (a moment longer if Ace holds it; if he goes in
                // through it, the blink takes him, and she is in her hall behind him).
                ReleaseTheStreetDoor();
                StreetDoor streetDoor = house.door;
                float shutBy = Time.time + StreetDoorShutWait;
                while (streetDoor != null && !streetDoor.IsClosed && Time.time < shutBy && !DrawnInHerHouse) yield return null;
            }
            ReleaseTheStreetDoor();
            street = false;       // in her hall, a pace inside her front door, where her walk left her: her eyes and ears are hers
            homecoming = true;    // her front door stays open for her until she has walked on (HoldHerFrontDoor)
            route.Clear();
            hasGoal = false;
            segmentFrom = feet;
            pointName = "";
            Place();
            Lamp(HallLightName, true);   // she switches on her hall light as she comes in
        }
        street = false;
        yield return Walk(KettlePoint, GraceNight.Points.KettleName, WayLamps.Home);
        homecoming = false;
        Lamp(KitchenLightName, true);
        Lamp(HallLightName, false);
        yield return Face(W(KettleTop));
        Sfx.Play("grace.kettle", W(KettleTop));
        if (spine != null) spine.Sway(1.2f, 6f);
    }

    // Where on her way home she appears: the nearest point of it, from her steps outward a metre at a time, that the camera
    // can't see (the far end if it sees all of it); which stretch of the way that is, and the seconds from there to inside her
    // street door at her pace (a second for her doors: the street door shutting behind her, her front door opening for her).
    int WhereSheComesFrom(out Vector3 from, out float seconds)
    {
        int last = wayHome != null ? wayHome.Length - 1 : -1;
        if (last < 0)
        {
            from = WS(StoopFront);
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
                if (InView(SeenAt(p))) continue;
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

    // A point of the street, where the camera would see her at it: there, or in the street's copy round her house while Ace is
    // in it (Drawn).
    Vector3 SeenAt(Vector3 onTheStreet) => house != null && house.cell && house.Viewing ? house.StreetToCell(onTheStreet) : onTheStreet;

    // From the pavement in front of her steps, up them and in at her street door (the street frame's points, in the world).
    float StoopWay(Vector3 from) =>
        Vector3.Distance(from, WS(StoopFront)) + Vector3.Distance(WS(StoopFront), WS(StoopTop)) + Vector3.Distance(WS(StoopTop), WS(StreetDoorway))
        + Vector3.Distance(WS(StreetDoorway), WS(InsideHerStreetDoor));

    static float HoursPerSecond
    {
        get
        {
            NightWalk walk = NightWalk.Instance;
            return walk != null && walk.HoursPerSecond > 0f ? walk.HoursPerSecond : 1f / GraceNight.SecondsAnHour;
        }
    }

    /// <summary>Thursdays: where she appeared on her way home (for the checks).</summary>
    public Vector3 SetOffFrom { get; private set; }

    /// <summary>The foot of her front steps (world, on the street): where her way home leaves the pavement.</summary>
    public Vector3 StepsFront => house != null ? WS(StoopFront) : Vector3.zero;

    // Her way home in the street frame (her feet in it while she's on the street): the rest of the pavement, her steps, her
    // street door's doorway and the dark just inside it.
    void BuildTheWayHome(Vector3 from, int segment)
    {
        route.Clear();
        feet = house.Plan(Ground(from));
        segmentFrom = feet;
        for (int i = segment + 1; wayHome != null && i < wayHome.Length; i++) route.Add(house.Plan(Ground(wayHome[i])));
        route.Add(house.Plan(Ground(WS(StoopFront))));
        route.Add(house.Plan(Ground(WS(StoopTop))));
        route.Add(StreetDoorway);
        route.Add(InsideHerStreetDoor);
        goal = InsideHerStreetDoor;
        hasGoal = true;
        goalName = pointName = "";
        yaw = route.Count > 0 ? YawToward(feet, route[0]) : yaw;
        Place();
    }

    // Her street door opens for her as she comes up to it, and stays open until she's in (StreetDoor holds; at 1:30 AM
    // nobody else is using it).
    void HoldTheStreetDoor()
    {
        StreetDoor door = house != null ? house.door : null;
        if (door == null || body == null) return;
        Vector3 at = body.transform.position - door.DoorwayPoint;
        at.y = 0f;
        bool near = street && !DrawnInHerHouse && at.magnitude < 2.4f;
        if (near) { door.Hold(this, .4f); holdingStreetDoor = true; }
        else ReleaseTheStreetDoor();
    }

    void ReleaseTheStreetDoor()
    {
        if (!holdingStreetDoor) return;
        holdingStreetDoor = false;
        if (house != null && house.door != null) house.door.Release(this);
    }

    // Home on a Thursday, through her front door in her house: she holds it open while she's within FrontDoorHold of it
    // (GraceHouse swings it for her, as it does for Ace coming to it from inside), and lets it shut behind her.
    void HoldHerFrontDoor()
    {
        if (!homecoming || house == null || street) return;
        Vector3 d = feet - FrontDoorMiddle;
        d.z = 0f;
        if (d.magnitude < FrontDoorHold && feet.z < .5f) house.HoldFrontDoor();
    }

    // Coming up to it from outside, where Ace is in her house to see it (Drawn): it opens for her from the same reach.
    void HoldHerFrontDoorComingIn()
    {
        if (!street || !DrawnInHerHouse || house == null) return;
        Vector3 d = feet - FrontDoorMiddle;
        d.z = 0f;
        if (d.magnitude < FrontDoorHold) house.HoldFrontDoor();
    }

    // And she waits for it, a short step back from it (its leaves swing in, away from her), until it stands open.
    bool FrontDoorInHerWay()
    {
        if (!DrawnInHerHouse || route.Count == 0 || house == null) return false;
        GraceHomeDoor front = house.Door(GraceHomeDoor.Front);
        if (front == null || front.IsOpen) return false;
        float face = GraceHomePlan.D + GraceHomePlan.ExtT;   // her street wall's outer face
        return feet.y > face && route[0].y < feet.y && feet.y - face < FrontDoorStandOff;
    }

    // On her way home, come to her own front door where Ace is in her house (Drawn): from the reach her door opens for her at
    // (FrontDoorHold), she is home. Further than Ace in her way can stop her from (he can stand no nearer the street than her
    // doorway, and she stops 1.3 m short of him): she is never held up blind in front of an Ace standing in her open door.
    bool OnHerStep
    {
        get
        {
            if (!street || !DrawnInHerHouse) return false;
            Vector3 d = feet - FrontDoorMiddle;
            d.z = 0f;
            return d.magnitude < FrontDoorHold;
        }
    }

    // Home, and still at her front door (on her step, or in her doorway): she waits there for her door, and for Ace in her way.
    bool AtHerDoorComingIn => homecoming && !street && feet.z < .5f && feet.y > GraceHomePlan.D - 1f;

    // ---------------------------------------------------------------- where each step leaves her

    bool AtStation()
    {
        switch (station)
        {
            case Station.Away: return true;
            case Station.Armchair: return pose == Pose.Seated;
            case Station.Kettle: return pose == Pose.Standing && AtPoint(KettlePoint) && route.Count == 0;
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
                yield return Walk(KettlePoint, GraceNight.Points.KettleName, WayLamps.Kitchen);
                yield return Face(W(KettleTop));
                break;
            case Station.InBed:
            case Station.Asleep:
                yield return Walk(BedPoint, GraceNight.Points.BedName, WayLamps.Kitchen);
                yield return ShutHerDoors();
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
        if (scareOn) { scareOn = false; LandingDarkAt = Time.time; Lamp(HallLightName, false, false); }   // a jump in the clock ends the scare where it was
        // Caught outside and still on her way to the glass: she says it from where she is, and the night ends.
        if (catching) SayItAndEnd();
        homecoming = false;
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
        hasGoal = false;
        turning = false;
        street = false;
        ReleaseTheStreetDoor();
        bool live = Time.time >= liveSince;
        if (spine != null) spine.Sway(0f);
        switch (s)
        {
            case Station.Away:
                away = true;
                StandNow(InsideTheFrontDoor, GraceNight.Points.FrontDoorName);
                Lights(false, false, false, false, false);
                SetTv(false, false);
                DoorsNow(true);
                Quilt(false);
                pointName = "";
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
                StandNow(KettlePoint, GraceNight.Points.KettleName);
                yaw = YawToward(feet, KettleTop);
                Lights(frontRoomLit, false, false, true, live);
                SetTv(frontRoomLit, false);
                DoorsNow(true);
                Quilt(false);
                break;
            case Station.InBed:
            case Station.Asleep:
                away = false;
                StandNow(BedPoint, GraceNight.Points.BedName);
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

    // Her lamps as a station leaves them; the hall light is only ever on while she's on her way through her hall.
    void Lights(bool standard, bool bedside, bool landing, bool kitchen, bool click)
    {
        Lamp(StandardLampName, standard, click);
        Lamp(BedsideLampName, bedside, click);
        Lamp(LandingLightName, landing, click);
        Lamp(KitchenLightName, kitchen, click);
        Lamp(HallLightName, false, click);
    }

    // ================================================================== moving her

    // Plan metres to the world: her house's frame (GraceHouse.World), or the street frame (GraceHouse.Street) for her Thursday's
    // way home and her street front; her feet in whichever she's in.
    Vector3 W(Vector3 plan) => house.World(plan.x, plan.y, plan.z);
    Vector3 WS(Vector3 plan) => house.Street(plan.x, plan.y, plan.z);
    // Where she is drawn. In her house, her plan's own place. On her way home (street) she walks the street frame's points: on the
    // street itself, or, while Ace is in her house (GraceHouse.Viewing: he went in by the blink, and can't see the street from
    // there), in the copy of the street that stands round her house, which is the same points in her house's own frame
    // (GraceHouse.StreetToCell is that shift). See ComeHome.
    bool DrawnInHerHouse => !street || house != null && house.cell && house.Viewing;
    Vector3 Drawn(Vector3 plan) => DrawnInHerHouse ? W(plan) : WS(plan);
    Vector3 FeetWorld => Drawn(feet);

    // World yaw from one plan point toward another (both in the same frame: the two are turned alike).
    float YawToward(Vector3 fromPlan, Vector3 toPlan)
    {
        Vector3 d = W(toPlan) - W(fromPlan);
        d.y = 0f;
        return d.sqrMagnitude < 1e-6f ? yaw : Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
    }

    static int StoreyOf(Vector3 plan) => plan.z > GraceHomePlan.Up * .5f ? 1 : 0;

    // At a point of her house: on it (within 2 cm, flat) and on its floor.
    bool AtPoint(Vector3 point)
    {
        if (street) return false;
        Vector3 d = feet - point;
        return Mathf.Abs(d.z) < .5f && d.x * d.x + d.y * d.y < .02f * .02f;
    }

    void StandNow(Vector3 point, string name)
    {
        if (pose != Pose.Standing && animator != null && animator.isActiveAndEnabled)
        {
            if (hasSeated) animator.SetBool(SeatedHash, false);
            if (animator.HasState(0, IdleState)) animator.Play(IdleState, 0, 0f);
        }
        if (visual != null) visual.Seated = false;
        pose = Pose.Standing;
        feet = segmentFrom = point;
        pointName = name ?? "";
    }

    void SeatNow()
    {
        StandNow(ArmchairPoint, GraceNight.Points.ArmchairName);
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

    // On her way to a point of her house, from wherever she is (a point, partway along a way, or on her stairs).
    IEnumerator GoTo(Vector3 target, string name)
    {
        while (true)
        {
            if (pose == Pose.Seated) StandUp();
            else if (pose == Pose.InBed) GetOutOfBed();
            else if (pose == Pose.Standing)
            {
                if (route.Count == 0 && AtPoint(target))
                {
                    pointName = name ?? "";
                    yield break;
                }
                if (!hasGoal || (goal - target).sqrMagnitude > 1e-4f || route.Count == 0)
                {
                    RouteTo(target, name);
                    // No way further (the route came back empty) and she isn't there: her walk ends where she stands. Her night
                    // never stands still for want of a way (the QA read of 16 Nov, B1: an empty route was planned again every
                    // frame for the rest of the night, her search never ended and her routine never ran again).
                    if (route.Count == 0 && !AtPoint(target))
                    {
                        pointName = "";
                        yield break;
                    }
                }
            }
            yield return null;
        }
    }

    // One of her routine's walks: GoTo, and as she steps from one room into another, the lamps that walk switches (WayLamps).
    IEnumerator Walk(Vector3 target, string name, WayLamps lamps)
    {
        string goalRoom = RoomKey(target), was = RoomKey(feet);
        IEnumerator going = GoTo(target, name);
        while (going.MoveNext())
        {
            string now = RoomKey(feet);
            if (now != was) { RoomChanged(lamps, was, now, goalRoom); was = now; }
            yield return going.Current;
        }
        string last = RoomKey(feet);
        if (last != was) RoomChanged(lamps, was, last, goalRoom);
    }

    // Her lamps along her way (16 Nov 2026; the brief: "as before but in the bigger house"): the kitchen light on as she steps
    // into the kitchen on her way to it and off behind her as she leaves it for anywhere else; going up to bed, her standard lamp
    // and the TV off as she leaves the front room, the hall light on as she steps into the hall, the landing light on and the
    // hall light off as she reaches the stairs (the switches at their foot), her bedside lamp on and the landing light off as she
    // steps into her bedroom; down for her water the hall light on as she starts down her stairs (the landing light is on already)
    // and the kitchen light as she steps into the kitchen, and on the way back each off behind her; home on a Thursday the hall
    // lights off as the kitchen's comes on, and from the kettle to bed the kitchen's off as her hall's come on (never a dark
    // house between two of her lamps). A walk to look where she heard or saw something switches nothing:
    // she's coming back (as her old kitchen light did).
    void RoomChanged(WayLamps lamps, string from, string to, string goalRoom)
    {
        switch (lamps)
        {
            case WayLamps.Kitchen:
                if (to == KitchenRoom && goalRoom == KitchenRoom) Lamp(KitchenLightName, true);
                if (from == KitchenRoom && goalRoom != KitchenRoom) Lamp(KitchenLightName, false);
                break;
            case WayLamps.ToBed:
                // The kitchen's light goes off once her hall's is on (on a Thursday her way from the kettle crosses her dining
                // room: off behind her at the kitchen's door, she walked it in the dark, and her house showed no light from
                // the street for two seconds with her up; the play lab of 16 Nov).
                if (from == FrontRoom) { Lamp(StandardLampName, false); SetTv(false, true); }
                if (to == HallRoom) { Lamp(HallLightName, true); Lamp(KitchenLightName, false); }
                if (to == StairsRoom) { Lamp(LandingLightName, true); Lamp(HallLightName, false); }
                if (to == BedroomRoom) { Lamp(BedsideLampName, true); Lamp(LandingLightName, false); }
                break;
            case WayLamps.WaterDown:
                if (to == StairsRoom) Lamp(HallLightName, true);   // the switch at the top of her stairs, as at their foot
                if (to == KitchenRoom) Lamp(KitchenLightName, true);
                break;
            case WayLamps.WaterUp:
                if (from == KitchenRoom) Lamp(KitchenLightName, false);
                if (to == StairsRoom) Lamp(HallLightName, false);
                if (to == BedroomRoom) Lamp(LandingLightName, false);
                break;
            case WayLamps.Home:
                // Her hall's lights go off once the kitchen's is on (the same dark dining room between them).
                if (to == KitchenRoom) { Lamp(KitchenLightName, true); Lamp(HallLightName, false); }
                break;
        }
    }

    // The room of the plan a point of her house is in (GraceHouse.RoomAt, on its storey), or her stairs (between two); "" on the
    // street.
    string RoomKey(Vector3 plan)
    {
        if (street) return "";
        if (OnTheFlights(plan)) return StairsRoom;
        int storey = StoreyOf(plan);
        return GraceHouse.RoomAt(storey, plan.x, plan.y);
    }

    // On her stairs' line (from the foot of her stairs to their top, the flights and the half landing between: her feet follow it).
    static bool OnTheFlights(Vector3 p) =>
        p.x > -.05f && p.x < GraceHomePlan.Stair + .05f && p.y > Flight[Flight.Length - 1].y - .005f && p.y < Flight[0].y + .005f
        && p.z > -.05f && p.z < GraceHomePlan.Up + .05f;

    // On her stairs' line itself (flat, within less than the 2 cm AtPoint asks, and at its height): a tread she stands on, the
    // scare's. A floor point by the foot or the top of her stairs lies inside OnTheFlights' box and is NOT on her stairs (the QA
    // read of 16 Nov, B1: she walked to the line beside such a point, was never "at" it, and stood there for good). The lead's
    // probe of 16 Nov, with this and GoTo's end: from 13 places of hers, to every suspect place and one in nine of the other
    // 37,786 on both floors, and to 728 on her stairs, she arrives every time and no walk ends short (at 6 cm, 274 ended 2 to
    // 6 cm short of a goal that near the line).
    static bool OnTheLine(Vector3 p)
    {
        if (!OnTheFlights(p)) return false;
        Vector3 on = LineAt(p.y);
        return Mathf.Abs(p.x - on.x) < .019f && Mathf.Abs(p.z - on.z) < .12f;
    }

    // The point of her stairs' line at y (its x and its height there).
    static Vector3 LineAt(float y)
    {
        for (int i = 1; i < Flight.Length; i++)
        {
            var a = Flight[i - 1];
            var b = Flight[i];
            if (y > a.y || y < b.y) continue;
            float t = Mathf.Abs(a.y - b.y) < 1e-4f ? 1f : (a.y - y) / (a.y - b.y);
            return new Vector3(a.x + (b.x - a.x) * t, y, a.h + (b.h - a.h) * t);
        }
        var end = y > Flight[0].y ? Flight[0] : Flight[Flight.Length - 1];
        return new Vector3(end.x, y, end.h);
    }

    // A point onto her route, unless it's where the route already is.
    void AddPoint(Vector3 p)
    {
        if (route.Count == 0 ? (p - feet).sqrMagnitude > 1e-6f : (p - route[route.Count - 1]).sqrMagnitude > 1e-6f) route.Add(p);
    }

    // Her way to a point of her house (GraceHomeWays, both floors and the stairs between): the corners she walks through, her
    // own start left out. From her stairs she walks on along them to the end on her goal's side first, and a point on her stairs
    // (the scare's tread) is reached along them from the end on her side. With no way (a plan bug), straight there: her night
    // never stands still for want of one.
    void RouteTo(Vector3 target, string name)
    {
        route.Clear();
        goal = target;
        goalName = name ?? "";
        hasGoal = true;
        segmentFrom = feet;
        Vector3 at = feet;
        // From her own step (home on a Thursday with Ace inside: ComeHome), in at her front door first, to the pace inside it her
        // walk home ends at: her ways are inside her walls, and a way asked for from outside them would be a straight line.
        if (!street && at.z < .5f && at.y > GraceHomePlan.D - .02f)
        {
            at = InsideHerStreetDoor;
            AddPoint(at);
        }
        bool fromStairs = OnTheLine(at), toStairs = OnTheLine(target);
        if (fromStairs && toStairs)
        {
            AlongTheFlight(at.y, target.y);
            return;
        }
        if (fromStairs)
        {
            bool up = StoreyOf(target) == 1;
            AlongTheFlight(at.y, up ? Flight[Flight.Length - 1].y : Flight[0].y);
            at = up ? StairTopPoint : StairFootPoint;
            AddPoint(at);
        }
        int fromStorey = StoreyOf(at);
        if (toStairs)
        {
            bool fromTop = fromStorey == 1;
            AddWay(fromStorey, at, fromTop ? StairTopPoint : StairFootPoint);
            AlongTheFlight(fromTop ? Flight[Flight.Length - 1].y : Flight[0].y, target.y);
            return;
        }
        AddWay(fromStorey, at, target);
    }

    // Along her stairs' line from one y to another: its corners between, then the point at the far y.
    void AlongTheFlight(float fromY, float toY)
    {
        if (fromY > toY)
        {
            for (int i = 0; i < Flight.Length; i++)
                if (Flight[i].y < fromY - 1e-3f && Flight[i].y > toY + 1e-3f) AddPoint(new Vector3(Flight[i].x, Flight[i].y, Flight[i].h));
        }
        else
        {
            for (int i = Flight.Length - 1; i >= 0; i--)
                if (Flight[i].y > fromY + 1e-3f && Flight[i].y < toY - 1e-3f) AddPoint(new Vector3(Flight[i].x, Flight[i].y, Flight[i].h));
        }
        AddPoint(LineAt(toY));
    }

    // Her way between two points of her house on floors (GraceHomeWays.Route), added to her route.
    void AddWay(int fromStorey, Vector3 from, Vector3 to)
    {
        List<(int storey, float x, float y, float h)> way = GraceHomeWays.Route(Ways, fromStorey, from.x, from.y, StoreyOf(to), to.x, to.y, Radius);
        if (way == null)
        {
            if (!saidNoWay)
            {
                saidNoWay = true;
                Debug.LogWarning($"[Grace at home] No way for her from plan ({from.x:0.00}, {from.y:0.00}) to ({to.x:0.00}, {to.y:0.00}) " +
                                 $"({(goalName.Length > 0 ? goalName : "a look")}): she walks straight there. Her ways: GraceHomeWays; the plan: GraceHomePlan.");
            }
            route.Add(to);
            return;
        }
        Vector3 last = route.Count > 0 ? route[route.Count - 1] : from;
        foreach (var p in way)
        {
            var point = new Vector3(p.x, p.y, p.h);
            if ((point - last).sqrMagnitude < 1e-6f) continue;
            route.Add(point);
            last = point;
        }
        if (route.Count == 0 || (route[route.Count - 1] - to).sqrMagnitude > 1e-6f) route.Add(to);
    }

    // A point to face (world) as she is: in her own frame. A point on the street while she's in her house: through her window, as
    // her eyes look at it from the street front's (StreetEye); a noise heard across her front door, where it is in her house. A
    // point in her house while she's on the street: where it is on the street.
    Vector3 Toward(Vector3 world)
    {
        if (house == null || !house.cell) return world;
        bool inHouse = house.InCell(world);
        if (street) return inHouse ? house.CellToStreet(world) : world;
        if (inHouse) return world;
        if (body != null && CanSeeOutside) return body.transform.position + (world - StreetEye(EyePoint()));
        return house.StreetToCell(world);
    }

    IEnumerator Face(Vector3 worldPoint)
    {
        Vector3 d = worldPoint - (body != null ? body.transform.position : FeetWorld);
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
        poseSeconds = seating != null && seating.Data != null ? seating.Data.enterLength : GraceNight.SitDownSeconds;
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
        poseSeconds = seating != null && seating.Data != null ? seating.Data.exitLength : GraceNight.StandUpSeconds;
        poseFrom = feet;
        poseTo = ArmchairPoint;
        if (animator != null && hasSeated) animator.SetBool(SeatedHash, false);
        Sfx.Play("chair.stand", W(feet), .6f);
    }

    void GetInBed()
    {
        pose = Pose.InBed;
        inBedSince = Time.time;
        route.Clear();
        hasGoal = false;
        pointName = GraceNight.Points.BedName;
        Quilt(true);
        Sfx.Play("grace.bed", W(BedMiddle), .7f);
    }

    void GetOutOfBed()
    {
        if (pose != Pose.InBed) return;
        StandNow(BedPoint, GraceNight.Points.BedName);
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
                        pointName = GraceNight.Points.ArmchairName;
                        segmentFrom = feet;
                    }
                }
                break;
            case Pose.Standing:
                // Caught outside she walks to the glass to say it (catching); caught indoors, or stopped by a "Hm?", she stands;
                // on the street she waits for Ace to step out of her way; at one of her doors she waits for it to open.
                bool wait = (held || mood == Mood.Caught) && !catching
                            || (street || AtHerDoorComingIn) && (AceInTheWay() || FrontDoorInHerWay()) || DoorInHerWay();
                if (!wait && route.Count > 0)
                {
                    float speed = StairsPace(segmentFrom, route[0]) ? stairsSpeed : walkSpeed;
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
                            segmentFrom = target;
                            route.RemoveAt(0);
                            if (route.Count > 0 && StairsPace(segmentFrom, route[0]) != (speed == stairsSpeed)) break;   // her pace changes there
                            continue;
                        }
                        feet += delta / distance * left;
                        left = 0f;
                    }
                    if (route.Count > 0) yaw = Mathf.MoveTowardsAngle(yaw, YawToward(feet, route[0]), 420f * dt);
                    walkingNow = true;
                    speedNow = speed;
                    if (route.Count == 0 && hasGoal && (feet - goal).sqrMagnitude < 1e-4f) pointName = goalName;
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

    // A stretch of her way at her stairs' pace: in her house, one up or down a flight (steeper than a ramp anyone walks at their
    // walk: the half landing and the steps on and off the flights are at her walk, as GraceNight.StairsSeconds times them); on the
    // street, as before her new house, a rise of more than 0.3 m (her stoop's steps are at her walk).
    bool StairsPace(Vector3 from, Vector3 to)
    {
        float dz = Mathf.Abs(to.z - from.z), flat = new Vector2(to.x - from.x, to.y - from.y).magnitude;
        return street ? dz > .3f : dz > .05f && dz > .3f * flat;
    }

    // One of her bedroom doors ahead of her, shut or not yet open (a search through the photo room's, or a door Ace left
    // swinging): as she comes to it she reaches for it and it swings open at her pace; at its stand-off she waits for it. Her
    // routine opens her landing door itself before she sets out (HerDoor), so this is for the ways it doesn't plan.
    bool DoorInHerWay()
    {
        if (street || route.Count == 0) return false;
        for (int which = 0; which < 2; which++)   // her two bedroom doors, without a list made each frame she walks (the QA read, m6)
        {
            GraceHomeDoor door = which == 0 ? landingDoor : photoRoomDoor;
            if (door == null || door.IsOpen) continue;
            Vector3 middle = door == landingDoor ? LandingDoorMiddle : PhotoRoomDoorMiddle;
            float width = door == landingDoor ? GraceNight.Points.LandingDoorWidth : GraceNight.Points.PhotoRoomDoorWidth;
            bool alongX = door == photoRoomDoor;   // the photo room's door is on a wall along x; the landing's on one along y
            if (!Crosses(feet, route[0], middle, width, alongX, out float off)) continue;
            if (off > DoorReach) continue;
            if (door.Target < .5f)
            {
                door.Open(GraceNight.OpenForWater);
                Sfx.Play("grace.door", W(middle + Vector3.forward * 1f), .6f);
            }
            if (off > DoorStandOff) return false;
            turnTo = W(middle);
            Vector3 d = turnTo - body.transform.position;
            d.y = 0f;
            if (d.sqrMagnitude > 1e-6f) yaw = Mathf.MoveTowardsAngle(yaw, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, turnSpeed * Time.deltaTime);
            return true;
        }
        return false;
    }

    // Whether a step from a to b (plan, upstairs) goes through a doorway (its middle, its width, its wall along x or along y), and
    // how far a is from the doorway's line (metres).
    static bool Crosses(Vector3 a, Vector3 b, Vector3 middle, float width, bool wallAlongX, out float off)
    {
        off = float.MaxValue;
        if (StoreyOf(a) != 1 || StoreyOf(b) != 1) return false;
        float sa = wallAlongX ? a.y - middle.y : a.x - middle.x, sb = wallAlongX ? b.y - middle.y : b.x - middle.x;
        if (sa * sb > 0f || Mathf.Abs(sa - sb) < 1e-5f) return false;
        float t = sa / (sa - sb);
        float along = wallAlongX ? a.x + (b.x - a.x) * t - middle.x : a.y + (b.y - a.y) * t - middle.y;
        if (Mathf.Abs(along) > width * .5f + .05f) return false;
        off = Mathf.Abs(sa);
        return true;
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
        body.transform.SetPositionAndRotation(FeetWorld, Quaternion.Euler(0f, yaw, 0f));
    }

    // On her way home (Thursday), she waits for Ace to step out of her way rather than walk through: on the street, and at her
    // front door in her house if that is where he is (he stands where she will step).
    bool AceInTheWay()
    {
        if (aceT == null || route.Count == 0) return false;
        Vector3 here = FeetWorld, ahead = Drawn(route[0]);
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

    // One of her lamps by the plan's name (GraceHomeLamp: its light and its glow), with the click of its switch.
    //
    // Her hall has two pendants, 10 m apart in a hall 14 m long, and one switch works both (the QA read of 16 Nov, M5: she
    // switched only the one by her front door, her eyes took the whole hall as lit, and a still Ace by the kitchen door, 10 m from
    // that lamp in a hall drawn dark, was seen from 6 m). One click.
    void Lamp(string name, bool on, bool click = true)
    {
        GraceHomeLamp lamp = house != null ? house.Lamp(name) : null;
        if (name == HallLightName && house != null)
        {
            GraceHomeLamp far = house.Lamp(BackHallLightName);
            if (far != null && far.On != on) far.Set(on);
        }
        if (lamp == null || lamp.On == on) return;
        lamp.Set(on);
        if (click && nightOn && Time.time >= liveSince) Sfx.Play("grace.lamp", lamp.transform.position, .5f);
        Windows();
    }

    bool LampOn(string name) => house != null && house.LampOn(name);

    // The night over (or begun): every lamp of her house off, those she never touches too.
    void AllHerLampsOff()
    {
        if (house == null) return;
        foreach (GraceHomeLamp l in house.lamps) if (l != null && l.On) l.Set(false);
    }

    // The street reads her lamps: a bedroom bay lit while her bedside lamp is on (NightHomes), her front window's curtains
    // glowing while the front room's lamp is on.
    void Windows()
    {
        if (house != null && house.house != null) NightHomes.Drive(house.house, 1, LampOn(BedsideLampName));
        bool glow = LampOn(StandardLampName);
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
        bool front = nightOn && LampOn(StandardLampName), bedroom = nightOn && LampOn(BedsideLampName);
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

    // The TV: its lamp (the plan's "the TV": the front room is lit by it), its light, its screen and its sound.
    void SetTv(bool on, bool click)
    {
        if (tvOn == on && (on || (tvLight == null || !tvLight.enabled) && !LampOn(TvName))) return;
        tvOn = on;
        if (!on) SteadySpill();
        GraceHomeLamp lamp = house != null ? house.Lamp(TvName) : null;
        if (lamp != null && lamp.On != on) lamp.Set(on);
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

    // Her bedroom's two doors, by the house's names (GraceHomeDoor: a pair of leaves each).
    void FindHerDoors()
    {
        landingDoor = house != null ? house.Door(GraceHomeDoor.BedroomFromLanding) : null;
        photoRoomDoor = house != null ? house.Door(GraceHomeDoor.BedroomFromPhotoRoom) : null;
    }

    static bool IsShut(GraceHomeDoor door) => door == null || door.IsShut && door.Target < .5f;

    // The leaves' own colliders (solid only while still: GraceHomeDoor), so that none is ever solid inside Ace (Doors).
    Collider[] LeafColliders()
    {
        var list = new List<Collider>();
        foreach (GraceHomeDoor door in new[] { landingDoor, photoRoomDoor })
        {
            if (door == null) continue;
            foreach (Transform leaf in door.leaves)
                if (leaf != null)
                    foreach (Collider c in leaf.GetComponentsInChildren<Collider>(true))
                        if (!c.isTrigger) list.Add(c);
        }
        return list.ToArray();
    }

    // Where a station leaves her doors: the landing's open while she's up or out (she's coming up later), shut in bed; the photo
    // room's shut all night (she doesn't use it at night; Ace's loop through it opens it).
    void DoorsNow(bool landingOpen)
    {
        if (landingDoor != null) landingDoor.SetNow(landingOpen ? 1f : 0f);
        if (photoRoomDoor != null) photoRoomDoor.SetNow(0f);
    }

    // At her bedside (1.2 m from her landing door: clear of its leaves whichever way they swing) she turns to it and swings it
    // open (her water, the scare) or shut behind her (bedtime, back to bed), at her pace, its sound hers (never a noise she
    // hears: her own door), and waits for it, a moment at most past its swing. No door built: nothing to wait for.
    IEnumerator HerDoor(bool open, float seconds)
    {
        GraceHomeDoor door = landingDoor;
        if (door == null) yield break;
        if (open ? door.IsOpen && door.Target > .5f : door.IsShut && door.Target < .5f) yield break;
        yield return Face(W(LandingDoorMiddle));
        if (open) door.Open(seconds); else door.Shut(seconds);
        Sfx.Play("grace.door", W(LandingDoorMiddle + Vector3.forward * 1f), .6f);
        float until = Time.time + seconds + 1f;
        while (Time.time < until && (open ? !door.IsOpen : !door.IsShut)) yield return null;
    }

    // Back in her bedroom for the night (bedtime, after her water, after the scare): her landing door shut behind her from her
    // bedside (HerDoor), and her bedroom's other pair, from the photo room, if it stands open (she doesn't use it at night: Ace,
    // or her own look round, opened it): she goes over to it, shuts it, and comes back to her bedside. Both pairs shut behind
    // her at bedtime, as her one pair was in her old house.
    IEnumerator ShutHerDoors()
    {
        yield return HerDoor(false, GraceNight.ShutBehindHer);
        GraceHomeDoor other = photoRoomDoor;
        if (other == null || IsShut(other)) yield break;
        // On her bedroom's side of it, clear of its leaves (DoorStandOff), where she fits.
        var near = Ways[1].Nearest(PhotoRoomDoorMiddle.x, PhotoRoomDoorMiddle.y + DoorStandOff, Radius, 1f);
        Vector3 front = near.HasValue ? new Vector3(near.Value.x, near.Value.y, GraceHomePlan.Up)
                                      : PhotoRoomDoorMiddle + new Vector3(0f, DoorStandOff, 0f);
        yield return GoTo(front, "");
        yield return Face(W(PhotoRoomDoorMiddle));
        other.Shut(GraceNight.ShutBehindHer);
        Sfx.Play("grace.door", W(PhotoRoomDoorMiddle + Vector3.forward * 1f), .6f);
        float until = Time.time + GraceNight.ShutBehindHer + 1f;
        while (Time.time < until && !other.IsShut) yield return null;
        yield return GoTo(BedPoint, GraceNight.Points.BedName);
    }

    // Every frame: Ace is let go once the door he opened stands still; and a leaf is never solid inside Ace (it swings through
    // the room, where Ace may stand: GraceHomeDoor makes it solid when it stops, and it waits until he's clear).
    void Doors()
    {
        if (aceAtDoors && (aceDoor == null || !aceDoor.Moving))
        {
            aceAtDoors = false;
            aceDoor = null;
            PlayerMovement.Release(doorsHold);
        }
        foreach (Collider c in leafColliders)
        {
            if (c == null) continue;
            GraceHomeDoor door = c.GetComponentInParent<GraceHomeDoor>();
            if (door != null && door.Moving) continue;   // a moving leaf is never solid (GraceHomeDoor)
            bool want = !(aceController != null && aceController.enabled && c.bounds.Intersects(aceController.bounds));
            if (c.enabled != want) c.enabled = want;
        }
    }

    /// <summary>Ace can open a pair of her doors: shut and still, Ace in its doorway (either side), nothing else going on.</summary>
    public bool CanOpenDoors(BedroomDoorsZone zone) =>
        nightOn && zone != null && IsShut(DoorOf(zone)) && DoorOf(zone) != null && !aceAtDoors && hiddenIn == null && mood != Mood.Caught
        && aceT != null && zone.Holds(aceT.position);

    GraceHomeDoor DoorOf(BedroomDoorsZone zone) => zone == null ? null : zone == landingZone ? landingDoor : zone == photoRoomZone ? photoRoomDoor : null;

    /// <summary>
    /// E in a doorway of hers: at a walk the doors swing open at once and creak (heard 5 m away: her pillow is 2.4 m from each);
    /// sneaking, Ace eases them open over about 2 s, quietly. Ace stands still while they swing.
    /// </summary>
    public void AceOpensTheDoors()
    {
        BedroomDoorsZone zone = CanOpenDoors(landingZone) ? landingZone : CanOpenDoors(photoRoomZone) ? photoRoomZone : null;
        if (zone == null) return;
        GraceHomeDoor door = DoorOf(zone);
        bool quietly = ace != null && ace.Sneaking;
        door.Open(quietly ? 2f : .6f);
        aceDoor = door;
        aceAtDoors = true;
        PlayerMovement.Hold(doorsHold);
        Vector3 at = W((door == landingDoor ? LandingDoorMiddle : PhotoRoomDoorMiddle) + Vector3.forward * 1f);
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

    // Her bedroom doors, for Ace: a trigger over each doorway, 0.8 m each side of its line, its doorway's width, 2.2 m high. No
    // places to hide since session 5 (cover instead: see the top of this file).
    void MakeZones()
    {
        RemoveZones();
        if (landingDoor != null)
        {
            landingZone = MakeZone<BedroomDoorsZone>("Ace's way through her bedroom door from the landing (while the night runs)",
                LandingDoorMiddle + Vector3.forward * 1.1f, new Vector3(1.6f, GraceNight.Points.LandingDoorWidth, 2.2f));
            landingZone.home = this;
        }
        if (photoRoomDoor != null)
        {
            photoRoomZone = MakeZone<BedroomDoorsZone>("Ace's way through her bedroom door from the photo room (while the night runs)",
                PhotoRoomDoorMiddle + Vector3.forward * 1.1f, new Vector3(GraceNight.Points.PhotoRoomDoorWidth, 1.6f, 2.2f));
            photoRoomZone.home = this;
        }
    }

    // A trigger at a place of her house: its middle and size in plan metres (x, y, z), turned with the house.
    T MakeZone<T>(string name, Vector3 middle, Vector3 size) where T : Component
    {
        var go = new GameObject(name) { hideFlags = PlaySessionLeftovers.RuntimeFlags };
        go.SetActive(false);
        go.transform.SetPositionAndRotation(W(middle), transform.rotation);
        var box = go.AddComponent<BoxCollider>();
        box.isTrigger = true;
        box.size = new Vector3(size.x, size.z, size.y);   // the house's own space is (-x, z, y)
        T zone = go.AddComponent<T>();
        go.SetActive(true);
        return zone;
    }

    void RemoveZones()
    {
        if (landingZone != null) Destroy(landingZone.gameObject);
        if (photoRoomZone != null) Destroy(photoRoomZone.gameObject);
        landingZone = photoRoomZone = null;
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

    // A creak (she sits up in bed, her lamp on), her landing door, the landing light, footsteps along her landing and two treads
    // down her upper flight from the top (GraceNight.Points.TheScare; the design's call 5: footsteps on the stairs, his a7, and the
    // light off on time; to the half landing it would go off 16 to 17 s after the creak); there she faces down the stairwell
    // toward her front door, "Hello?", and listens; then back up, the landing light off at the top (about LightOffAfter after the
    // creak), her doors shut behind her, back to bed. Her lamp goes off a moment after if she was asleep before it.
    IEnumerator TheScare()
    {
        bool wasAsleep = station == Station.Asleep;
        if (pose == Pose.InBed)
        {
            Lamp(BedsideLampName, true);
            Sfx.Play("grace.bed", W(BedMiddle), .9f);
            if (aceBody != null) aceBody.Flinch();   // 16 Nov 2026 (FX6): Ace starts at the creak (StageTheScare turns his head)
            float sitUp = Time.time + NightScare.SitUpSeconds;
            while (Time.time < sitUp) yield return null;
            GetOutOfBed();
        }
        yield return HerDoor(true, GraceNight.OpenForTheScare);
        Lamp(LandingLightName, true);
        LandingLitAt = Time.time;
        // At the top of her stairs she switches her hall lights on too (the two-way switch at a stair's head; both pendants are on
        // it, so the one by the kitchen door comes on a few steps from where Ace took the cups), and off again as she goes back.
        // The lead's call of 16 Nov on this file's flag: two treads down in a house this size she stands 4.4 m above a dark hall,
        // where her eyes reach 3 m, so the scare had teeth only on her stairs. His a7: "a light switches on".
        //
        // What that gave, measured (the QA read of 16 Nov, M3, and the lead's probe after it). With her stairs' side a wall to
        // her eyes she saw 1.1 m2 at the stair foot and none of Ace's way out, and heard none of it (a step carried 4 m; her ear is
        // 4.5 m over the hall floor): "Hold still." was advice nobody needed. Now her eyes pass her balusters as the player's do
        // (GraceHouse.EyesPass) and a walking step carries 6 m (NightNoise): from the tread she sees the stair foot and a strip of
        // the hall passage beside her stairs (2.8 m2; 5.3 m of his 16.2 m way from the cups to her door; a standing Ace there is
        // caught in 1.8 s at the soonest) and hears a walking step on 7.6 m of that way. So "Hold still." is the truth: he waits
        // out of the hall, as he waited behind her breakfast bar, or creeps. Nothing new decides (her eyes, her ears and her
        // lamps as built); NightScare's numbers are as they were.
        yield return GoTo(StairTopPoint, GraceNight.Points.StairTopName);
        Lamp(HallLightName, true);
        yield return GoTo(ScarePoint, GraceNight.Points.ScareName);
        yield return Face(W(FrontDoorMiddle));
        NightLines lines = NightLines.Current;
        Say(lines != null ? lines.FindLine("grace.notice.03")?.text : null, "Hello?");
        // Long enough that the light goes off on time once she has walked back up (the flight to its top, and on to the top of
        // her stairs on the landing).
        Vector3 flightTop = new Vector3(FlightTop.x, FlightTop.y, FlightTop.h);
        float walkBack = Vector3.Distance(ScarePoint, flightTop) / Mathf.Max(.1f, stairsSpeed)
                         + Vector3.Distance(flightTop, StairTopPoint) / Mathf.Max(.1f, walkSpeed);
        float listenUntil = Time.time + NightScare.ListenFor(Time.time - ScareStartedAt, walkBack);
        while (Time.time < listenUntil) yield return null;
        yield return GoTo(StairTopPoint, GraceNight.Points.StairTopName);
        Lamp(HallLightName, false);
        Lamp(LandingLightName, false);
        LandingDarkAt = Time.time;
        yield return GoTo(BedPoint, GraceNight.Points.BedName);
        yield return ShutHerDoors();
        yield return Face(W(BedMiddle));
        GetInBed();
        scareOn = false;
        if (wasAsleep)
        {
            while (Time.time - inBedSince < InBedBeforeLampOff) yield return null;
            Lamp(BedsideLampName, false);
        }
    }

    // 16 Nov 2026 (FX6, the scare in the picture; claude/fx6-scare-plan-2026-11-16.md). From the creak until her lights go off:
    // Ace's body turns to the sound, her, wherever she is (her bed, her landing, her stairs: AceBody.LookToward; he started at the
    // creak, TheScare), every night, so a later night's scare, which says nothing, still shows him hear it; and the view from above
    // keeps the tread she stops on in frame, from her feet to the point her line is pinned to (CafeViewMode.KeepInFrame: no move
    // where it's in frame already, the least that does it where it isn't, never in first person). The photo it answers: the lab's
    // 24c (16 Nov), Ace in her hall by her front door, she stopped under the clock window and her "Hello?" was pushed under it.
    // Nothing she sees, hears or does changes: her eyes, her ears and NightScare's numbers are as they were.
    void StageTheScare()
    {
        if (!scareOn || house == null || LandingDarkAt >= ScareStartedAt) return;
        if (aceBody != null) aceBody.LookToward(EyeNow);
        if (view != null && house.Viewing)
        {
            Vector3 tread = W(ScarePoint);
            view.KeepInFrame(tread, tread + Vector3.up * LineOverFeet);
        }
    }

    /// <summary>Where a line is pinned over someone's feet, at most (Barks pins it at the head bone plus its clearance; her voices
    /// 2.15 m over the point they're given): the top of the stretch the view keeps in frame (StageTheScare).</summary>
    const float LineOverFeet = 2.15f;

    // Her footsteps while the scare plays and she walks (the stairs and her landing: an old house's boards), the soft creak
    // every ScareStepEvery seconds: the player hears her coming down and going back up. Only the sound: she makes no noise
    // anyone listens for.
    void ScareSteps()
    {
        if (!scareOn || !walkingNow || pose != Pose.Standing || feet.z < .1f || Time.time < nextScareStep) return;
        nextScareStep = Time.time + ScareStepEvery;
        Sfx.Play("night.stair.creak.soft", FeetWorld, .45f);
        // 17 Nov 2026 (FX6 call C): the step seen where it's heard, in first person while she's out of sight (HerSteps).
        HerSteps.Step(body != null ? body.transform : transform, FeetWorld);
    }

    /// <summary>
    /// The room a point of her house is in, as the night's record keeps it (NightThings.Cold: kitchen, front room, dining room,
    /// hall, stairs, landing, bedroom, photo room, bathroom, box room; in front of her house, her door or her window): where she
    /// saw Ace (the plan's rooms, GraceHouse.RoomAt, by the world point).
    /// </summary>
    public string RoomOf(Vector3 world)
    {
        if (house == null) return "";
        Vector3 p = house.Plan(world);
        if (!house.InCell(world)) return p.x >= DoorSouth - .3f && p.x <= DoorNorth + .3f ? NightThings.Cold.Door : NightThings.Cold.Window;
        if (InTheStairwell(p) && p.z < GraceHomePlan.Up - .1f) return NightThings.Cold.Stairs;
        int storey = StoreyOf(p);
        switch (GraceHouse.RoomAt(storey, p.x, p.y))
        {
            case HallRoom: return NightThings.Cold.Hall;
            case FrontRoom: return NightThings.Cold.FrontRoom;
            case DiningRoomRoom: return NightThings.Cold.DiningRoom;
            case KitchenRoom: return NightThings.Cold.Kitchen;
            case LandingRoom: return NightThings.Cold.Landing;
            case BedroomRoom: return NightThings.Cold.Bedroom;
            case PhotoRoomRoom: return NightThings.Cold.PhotoRoom;
            case BathRoom: return NightThings.Cold.Bathroom;
            case BoxRoomRoom: return NightThings.Cold.BoxRoom;
            default: return "";
        }
    }

    // Over her stairs (the stairwell's footprint, the plan's Void, from just over the hall floor to upstairs' ceiling).
    static bool InTheStairwell(Vector3 p) =>
        p.x >= 0f && p.x <= GraceHomePlan.Stair && p.y >= GraceHomePlan.Void.y0 && p.y <= GraceHomePlan.Void.y1
        && p.z > .1f && p.z < GraceHomePlan.Up + GraceHomePlan.Ceil1;

    // ================================================================== the creaky board and tread

    // Ace's feet crossing the board or the tread since the last frame (the line between, so a quick step at a low frame rate can't
    // skip a 0.25 m tread), from off it: a creak.
    void Creak()
    {
        if (view == null || hiddenIn != null || house == null || !house.cell) { aceFeetKnown = false; return; }
        Vector3 world = view.AceFeet;
        if (!house.InCell(world)) { aceFeetKnown = false; aceOnBoard = aceOnTread = false; return; }
        Vector3 f = house.Plan(world);
        if (!aceFeetKnown || (f - aceFeetBefore).sqrMagnitude > 1.5f * 1.5f) aceFeetBefore = f;   // just in (the blink): nothing crossed
        bool board = Crosses(aceFeetBefore, f, CreakyBoard + new Vector3(0f, 0f, .1f), BoardHalf);
        bool tread = Crosses(aceFeetBefore, f, CreakyTread, TreadHalf);
        if (board && !aceOnBoard) Creaked(CreakyBoard);
        if (tread && !aceOnTread) Creaked(CreakyTread);
        aceOnBoard = Within(f, CreakyBoard + new Vector3(0f, 0f, .1f), BoardHalf);
        aceOnTread = Within(f, CreakyTread, TreadHalf);
        aceFeetBefore = f;
        aceFeetKnown = true;
    }

    // Whether a step from a to b crosses a box (its middle, its half sizes): the segment against the box's three slabs.
    static bool Crosses(Vector3 a, Vector3 b, Vector3 middle, Vector3 half)
    {
        float t0 = 0f, t1 = 1f;
        for (int k = 0; k < 3; k++)
        {
            float start = a[k], d = b[k] - a[k], lo = middle[k] - half[k], hi = middle[k] + half[k];
            if (Mathf.Abs(d) < 1e-6f)
            {
                if (start < lo || start > hi) return false;
                continue;
            }
            float u0 = (lo - start) / d, u1 = (hi - start) / d;
            if (u0 > u1) { float swap = u0; u0 = u1; u1 = swap; }
            t0 = Mathf.Max(t0, u0);
            t1 = Mathf.Min(t1, u1);
            if (t0 > t1) return false;
        }
        return true;
    }

    static bool Within(Vector3 p, Vector3 middle, Vector3 half) =>
        Mathf.Abs(p.x - middle.x) <= half.x && Mathf.Abs(p.y - middle.y) <= half.y && Mathf.Abs(p.z - middle.z) <= half.z;

    // Under Ace: heard 5 m away at a walk (her pillow is 3.2 m from the board, 5.4 m from the tread), 2.5 m under a sneaking foot.
    void Creaked(Vector3 where)
    {
        bool soft = ace != null && ace.Sneaking;
        Vector3 at = W(where);
        Creaks++;
        Sfx.Play(soft ? "night.stair.creak.soft" : "night.stair.creak", at, soft ? .5f : 1f);
        NightNoise.Make(at, soft ? SoftCreak : NightNoise.CreakyStairRadius, NoiseKind.CreakyStair);
    }

    // Under her own feet: the same board and tread, only the sound (the player hears her on them).
    void HerCreaks()
    {
        if (street || body == null) return;
        bool board = Crosses(feetBefore, feet, CreakyBoard + new Vector3(0f, 0f, .1f), BoardHalf);
        bool tread = Crosses(feetBefore, feet, CreakyTread, TreadHalf);
        if (board && !herOnBoard || tread && !herOnTread) Sfx.Play("night.stair.creak.soft", FeetWorld, .6f);
        herOnBoard = Within(feet, CreakyBoard + new Vector3(0f, 0f, .1f), BoardHalf);
        herOnTread = Within(feet, CreakyTread, TreadHalf);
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
            Looks++;
            Look();
        }
        if (seeing)
        {
            mark = GraceNight.Seen(mark, seeRate, dt);
            lastNoticed = now;
            noticePoint = lastSeen;
        }
        else if (now - lastNoticed > GraceNight.DrainAfter) mark = GraceNight.Drained(mark, dt);
        if (mark <= 0f && mood == Mood.Calm) noticedOutside = false;   // her mark is empty: the next thing she notices says where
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
                    if (station == Station.Asleep && pose == Pose.InBed) Lamp(BedsideLampName, false);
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

    // 16 Nov 2026 (round 1b; her Thursday's lab, the fifth run of the day): coming home she switches her hall light on a step over
    // her threshold (ComeHome), and a "Hm?" stops her where she is. When she noticed Ace from her doorstep a moment before that
    // step, the light never came on: she caught him in a house dark from the street for four seconds, against the rule that her
    // house is never dark while she is up (the QA read's M1 and m2); whether it happened hung on a frame. The switch is by her
    // door: noticing something in her dark hall as she comes in, she switches it on first.
    void LightHerHallAtHerDoor()
    {
        if (AtHerDoorComingIn) Lamp(HallLightName, true);
    }

    // "Hm?": she stops, and looks where she noticed Ace (her head; standing, she turns to face it if it's behind her).
    void StartLooking()
    {
        LightHerHallAtHerDoor();
        mood = Mood.Looking;
        lookUntil = Time.time + GraceNight.LookSeconds;
        held = true;
        Notices++;
        Say(Barks.PoolLine("grace", "grace.notice"), "Hm?");
        Sfx.Play("grace.notice", Speaker != null ? Speaker.position : FeetWorld, .7f);
        if (pose == Pose.Standing && body != null)
        {
            Vector3 toward = Toward(noticePoint);
            Vector3 d = toward - body.transform.position;
            d.y = 0f;
            if (d.sqrMagnitude > 1e-4f && Vector3.Angle(body.transform.forward, d) > 70f)
            {
                turnTo = toward;
                turning = true;
            }
        }
    }

    // She comes to look where she last saw or heard Ace, from the point of her house nearest the place that sees it
    // (LookFrom: cover hides Ace from a glance, not from someone who walks round it), and goes back to what she was doing.
    // A place on the street (seen through her front window): from her window, the one place her eyes reach the street from. A
    // noise heard across her front door (on her stoop, at her door): from just inside it, the door shut.
    void StartSearch(Vector3 point)
    {
        mood = Mood.Searching;
        held = false;
        Searches++;
        Vector3 from;
        string name = "";
        if (!house.InCell(point)) { from = WindowPoint; name = GraceNight.Points.WindowName; }
        else if (!Inside(point)) { from = InsideTheFrontDoor; name = GraceNight.Points.FrontDoorName; }
        else LookFrom(house.Plan(point), out from);
        SearchedFromPoint = from;
        search.Clear();
        search.Push(Search(point, from, name));
    }

    // There: she faces the place and looks round.
    IEnumerator Search(Vector3 point, Vector3 from, string name)
    {
        yield return GoTo(from, name);
        SearchedNearest = Mathf.Min(SearchedNearest, Vector3.Distance(FeetWorld, Toward(point)));
        yield return Face(Toward(point));
        if (beats != null) beats.PlayClip(NpcBeats.Clip.LookingAround, GraceNight.SearchSeconds);
        float until = Time.time + GraceNight.SearchSeconds;
        while (Time.time < until) yield return null;
    }

    /// <summary>
    /// Where she'd come to look at a place of her house from (plan metres, on its floor): the point nearest it, from a step away
    /// (0.8 m) out to 3.5 m in rings, where she fits (her ways' room round her body) and a standing eye (1.6 m) has a crouched Ace's
    /// head there (0.8 m up) in plain sight (nothing solid between), the nearer to her of two at the same distance. False when no
    /// such point sees it: then the nearest point to it she fits at.
    /// </summary>
    public bool LookFrom(Vector3 plan, out Vector3 from)
    {
        from = plan;
        if (house == null) return false;
        // The floor the place stands on: upstairs only from upstairs' floor up (less half a metre, as Lit cuts). By the half-way
        // height a noise high in a ground-floor room was taken for one upstairs (the QA read of 16 Nov, m3: the cups' rustle, made
        // 2 m up in her wall cupboard, sent her out of her kitchen and up to her box room to look).
        int storey = plan.z > GraceHomePlan.Up - .5f ? 1 : 0;
        float floor = storey == 0 ? 0f : GraceHomePlan.Up;
        GraceHomeWays floorWays = Ways[storey];
        Vector3 target = W(new Vector3(plan.x, plan.y, plan.z + CrouchedHead));
        for (float ring = LookFromNearest; ring <= LookFromReach + 1e-3f; ring += .45f)
        {
            bool found = false;
            float best = float.MaxValue;
            for (int k = 0; k < 16; k++)
            {
                float a = k * Mathf.PI / 8f;
                float x = plan.x + ring * Mathf.Cos(a), y = plan.y + ring * Mathf.Sin(a);
                if (!floorWays.Fits(x, y, Radius)) continue;
                if (!Clear(W(new Vector3(x, y, floor + StandingEye)), target)) continue;
                float d = (x - feet.x) * (x - feet.x) + (y - feet.y) * (y - feet.y);
                if (d >= best) continue;
                best = d;
                from = new Vector3(x, y, floor);
                found = true;
            }
            if (found) return true;
        }
        (float x, float y)? near = floorWays.Nearest(plan.x, plan.y, Radius, LookFromReach);
        from = near.HasValue ? new Vector3(near.Value.x, near.Value.y, floor) : new Vector3(plan.x, plan.y, floor);
        return false;
    }

    // Asleep, a loud sound near her: her lamp on, "Hello?", and a look round from her bed for 20 s.
    void Wake(Vector3 at)
    {
        mood = Mood.Woken;
        wokenUntil = Time.time + GraceNight.WakeSeconds;
        Wakes++;
        Lamp(BedsideLampName, true);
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
        if (!HearsAt(noise.position, noise.kind, out Vector3 at)) return;
        if ((Ear() - at).sqrMagnitude > noise.radius * noise.radius) return;
        noticedOutside = false;   // a sound in her house: her "Hm?" is hers again, where she is
        if (Asleep)
        {
            if (!Loud(noise.kind)) return;
            WokeTo = noise.kind;
            Wake(at);
            return;
        }
        float now = Time.time;
        if (!seeing) noticePoint = at;
        lastNoticed = now;
        if (mood == Mood.Woken) wokenUntil = now + GraceNight.WakeSeconds;
        if (now - lastSoundAt < GraceNight.SoundGap) return;
        lastSoundAt = now;
        SoundsHeard++;
        LastHeard = noise.kind;
        mark = GraceNight.Heard(mark);
    }

    // Where she hears a noise made at a world point: in her house where it is (inside her walls); outside it, at her street door
    // (AtHerDoor: her stoop, her doorstep, the dark just inside it), where it would be in her house, at her front door (the
    // design's §3, "a noise near her street front (the knock 5 m, the lock pick 4 m, steps on her stoop) is heard at its cell
    // place": GraceHouse.StreetToCell, the two frames turned alike). Nowhere else: the pavement and the street stay as calm as
    // they always were (her old house heard nothing outside its walls; mapped in from the pavement in front of her front room, a
    // walking step would reach her armchair, 1.8 m from her street wall, and the street would be hers to hear).
    //
    // 16 Nov 2026, later (the QA read, M1): a STEP on her stoop is not heard. Her stoop is where the player stands to read her
    // house, and in her old house a step there was never heard; heard across her door, a player who went in as her front room
    // went dark was noticed from her hall and caught as the blink lifted, with no tell the street could show. So only what is done
    // to her door itself passes it (a knock, a lock pick: neither is in the game yet); steps, like the pavement, stay calm.
    bool HearsAt(Vector3 world, NoiseKind kind, out Vector3 at)
    {
        at = world;
        if (house == null) return false;
        if (Inside(world)) return true;
        if (kind != NoiseKind.Knock && kind != NoiseKind.LockPick) return false;
        if (!house.cell || house.InCell(world) || !AtHerDoor(world)) return false;
        at = house.StreetToCell(world);
        return true;
    }

    // Her street door, outside her house (the street frame): her stoop and her doorstep (out to 1.6 m in front of her street
    // wall, her steps' foot 1.2 m out), the dark just inside it, and her door's width with half a metre each side.
    bool AtHerDoor(Vector3 world)
    {
        Vector3 p = house.Plan(world);
        return p.x > DoorSouth - .5f && p.x < DoorNorth + .5f && p.y > GraceHomePlan.D - 1.6f && p.y < StreetWallOutside + 1.6f
               && p.z > -1f && p.z < 2.6f;
    }

    static bool Loud(NoiseKind kind) =>
        kind == NoiseKind.Step || kind == NoiseKind.CreakyStair || kind == NoiseKind.Door || kind == NoiseKind.Knock || kind == NoiseKind.LockPick;

    /// <summary>
    /// Whether a step made at <paramref name="at"/> is one she could hear: she's home (not out, not on her way home along the
    /// pavement), awake or asleep, and it's made inside her walls (Heard takes no other step: her stoop, like the pavement, is
    /// calm). Where the noise rings show (NoiseRings, playtest 4): a ring anywhere else would draw a sound nobody hears.
    /// </summary>
    public bool Listens(Vector3 at) => nightOn && body != null && !away && !street && mood != Mood.Caught && house != null && HearsAt(at, NoiseKind.Step, out _);

    // Twice a second: can she see Ace? Two points on Ace's capsule, its head and its chest (since session 5: until then two
    // points on the drawn body, still 1.09 m up crouched, so nothing 1 m tall could hide Ace), from her eyes: in her view,
    // within her range for the light where Ace is, and nothing solid between. Ace outside her walls too, in front of her house
    // (InFront), at her window watch only: the same eyes on the street (StreetEye), lit by her outside lights, through her
    // front window's glass, and never through a wall, the pier, a drape or a shut door (Clear).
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
        if (!inside) eye = StreetEye(eye);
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
            if (rate <= 0f) continue;
            // Outside, the street front's own geometry first (its wall, the pier, the window's frame, her drapes, her shut door:
            // ThroughTheFrontWall), then the rays: the street front is her old house's, its rooms switched off (16 Nov 2026), so
            // whatever colliders it keeps tonight, she looks out through its clear glass or her open door only, as she always did.
            Through through = inside ? Through.Inside : ThroughTheFrontWall(house.Plan(eye), house.Plan(point), out _, out _);
            if (!inside && through != Through.Window && !(through == Through.Door && house.door != null && house.door.OpenAmount >= .3f)) continue;
            if (!Clear(eye, point)) continue;
            if (!seeing)
            {
                SawFromEye = eye;
                SawPoint = point;
                sawThrough = through;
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
            noticedOutside = !inside;
            if (!inside) { OutsideSightings++; PlaceStreetVoice(); }
        }
    }

    // D13b A: Ace within ArmsLength of her (flat, on her floor), nothing solid between her eyes and Ace's head or chest, and not
    // behind her while sneaking: she notices, at the close-up rate (lit, or the dark's slower one), half as fast sneaking or
    // while the TV has her, as any look does (GraceNight.SeeRate's factors). Her body's front decides behind; in bed, the way she
    // looks from her pillow.
    void AtArmsLength(Vector3 eye, Vector3 aceFeet, float tall, bool sneaking, bool tvHasHer)
    {
        if (house == null) return;
        Vector3 her = pose == Pose.InBed ? W(Pillow) : body != null ? body.transform.position : FeetWorld;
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

    // She sees the street only from her window (the design's §3, her window watch): standing at it, in her house. In bed, upstairs
    // or anywhere else downstairs her eyes never reach it.
    bool CanSeeOutside
    {
        get
        {
            if (house == null || !house.cell || street || pose != Pose.Standing) return false;
            Vector3 d = feet - WindowPoint;
            return Mathf.Abs(d.z) < .5f && d.x * d.x + d.y * d.y < AtTheWindowWithin * AtTheWindowWithin;
        }
    }

    // Her eye at her window watch on the street (world): her eye in her house moved into the street frame by the shift from the
    // plan's window to the street front's window spot (WindowSpotOnTheStreet), its height as it is. The same direction in both.
    Vector3 StreetEye(Vector3 eyeInHouse)
    {
        if (house == null || !house.cell) return eyeInHouse;
        Vector3 p = house.Plan(eyeInHouse);
        Vector3 shift = WindowSpotOnTheStreet - new Vector3(WindowPoint.x, WindowPoint.y, 0f);
        return house.Street(p.x + shift.x, p.y + shift.y, p.z);
    }

    /// <summary>
    /// A point outside her walls that her eyes may reach (from her window): in front of her house on the street, from her street
    /// wall out to Outside Reach (the pavement and the near road, not the far side of the street), along her frontage and a little
    /// beyond it, at street level (the street frame's plan metres; the world is turned into them here).
    /// </summary>
    public bool InFront(Vector3 world)
    {
        if (house == null || house.cell && house.InCell(world)) return false;
        Vector3 p = house.Plan(world);
        return p.y > StreetWallInside && p.y < StreetWallInside + OutsideReach && p.x > -1.5f + FromOldX && p.x < 7f + FromOldX && p.z > -1f && p.z < 2.6f;
    }

    /// <summary>
    /// Where a straight line from an eye behind her street front's window to a point outside gets through her street wall (the
    /// street frame's plan metres): through the clear glass of her front window (Window: in at the opening through the wall, past
    /// the trim's jambs, mullion and transom rail, between the drapes), through her doorway (Door: seen through only while her
    /// door stands open), or not at all (Wall: the wall, the pier between her door and her window, the frame, a drape).
    /// <paramref name="crossX"/> and <paramref name="crossZ"/> say where it meets the wall's inside face, and
    /// <paramref name="blockedBy"/> names what stopped it. Pure geometry, for the checks and the reports; her eyes use the rays
    /// (Clear), which agree with it.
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
        // The trim, 10 cm deep, the glass in it between its jambs: a line gets through only if all the way through that depth it
        // stays between the jambs and clear of the mullion and the transom rail. Exact for a straight line (across and up both
        // run evenly with depth), so nothing thin is stepped over.
        // 16 Nov 2026: five samples of the depth and a test for "inside a jamb" let a grazing line through that had left the
        // opening at the wall's outside face and was already past the jamb's outer edge by the trim. Her doorstep was seen
        // "through the window" from an eye 15 to 25 cm back from where she usually holds it, and most of her step from
        // somewhere within 25 cm of it (the window lab: she turned to a step in her hall and caught an Ace pressed to her door,
        // the one place the design calls out of her sight from the glass). Now her whole step, from her door out to 0.65 m
        // from her wall, is hidden from every eye she can have at her window (the Night rules hold it to that).
        Vector2 trimIn = At(TrimFrom), trimOut = At(TrimTo);
        float acrossFrom = Mathf.Min(trimIn.x, trimOut.x), acrossTo = Mathf.Max(trimIn.x, trimOut.x);
        float upFrom = Mathf.Min(trimIn.y, trimOut.y), upTo = Mathf.Max(trimIn.y, trimOut.y);
        if (acrossFrom <= JambSouthTo || acrossTo >= JambNorthFrom) { blockedBy = "the window's jamb"; return Through.Wall; }
        if (acrossFrom <= MullionTo && acrossTo >= MullionFrom) { blockedBy = "the window's mullion"; return Through.Wall; }
        if (upFrom <= TransomTo && upTo >= TransomFrom) { blockedBy = "the window's transom rail"; return Through.Wall; }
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
        bool sat = pose == Pose.Seated || pose == Pose.SittingDown;
        Vector3 eye = EyePoint();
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
            Vector3 want = Toward(mood == Mood.Caught && aceT != null ? aceT.position : noticePoint) - b.position;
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

    // Where her eyes are (world), whatever they look at: her pillow in bed, her head bone a little forward, or her height. On its
    // own because Toward needs it to say where a point of the street lies for her at her window, and Eye needs Toward to say which
    // way she looks at what she has noticed: asked of each other they never came back (16 Nov 2026: the window lab's first "Hm?"
    // at an Ace on her pavement, in her new house, was a stack overflow).
    Vector3 EyePoint()
    {
        if (body == null || pose == Pose.InBed) return house != null ? W(Pillow) : transform.position;
        Transform b = body.transform;
        Transform head = lookAt != null ? lookAt.HeadBone : null;
        bool sat = pose == Pose.Seated || pose == Pose.SittingDown;
        return head != null ? head.position + b.forward * .08f : b.position + Vector3.up * (sat ? 1.35f : 1.85f);
    }

    Vector3 Ear()
    {
        if (pose == Pose.InBed || body == null) return W(Pillow);
        Transform head = lookAt != null ? lookAt.HeadBone : null;
        return head != null ? head.position : body.transform.position + Vector3.up * 1.7f;
    }

    // Lit where Ace is (her eyes: 7 m in a lit room, 3 m in a dark one): a room of the plan is lit while one of its lamps is on
    // (GraceHouse.RoomLit), the room the seen point is in on its own storey (her old house's 2.2 m from a lamp, now a storey); over
    // her stairs, the hall's light or the landing's (the stairwell is open from one to the other).
    //
    // 16 Nov 2026, later (the QA read, M5: "lit is the room's, the light is the lamp's"). Of its two fixes the lead took the
    // first: her hall, the one room far longer than a lamp's reach, has both its pendants on its switch (Lamp), so it is drawn
    // lit where her eyes say it is. The second (lit only within a lamp's reach) was tried and put back: it made the west half of
    // her own lit front room dark to her eyes (Ace standing up behind her sofa, 3.5 m from her armchair, went unseen: the cover
    // lab's trial), and "the room's lamp is on" is a rule a player can learn where a circle he can't see is not. What it leaves:
    // the far corners of a room on one small lamp are lit for her and dim in the picture (her bedroom on her bedside lamp; the
    // bay tells the street her lamp is on). GraceHouse.LitAt says where the two part, for the labs' reports.
    bool Lit(Vector3 world)
    {
        if (house == null || !house.InCell(world)) return false;
        Vector3 p = house.Plan(world);
        if (InTheStairwell(p)) return house.RoomLit(0, HallRoom) || house.RoomLit(1, LandingRoom);
        int storey = p.z > GraceHomePlan.Up - .5f ? 1 : 0;
        string room = GraceHouse.RoomAt(storey, p.x, p.y);
        return room.Length > 0 && house.RoomLit(storey, room);
    }

    // Lit where Ace is outside: in the pool of her porch light or her front window's light on the pavement (a spot: within its
    // cone and its reach, less a little, as her lamps' pools were read). Her bedroom's light on the pavement doesn't count: it's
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
    /// Whether her eyes, as they are this moment (at her window watch: her eye on the street, which way she looks, how wide),
    /// could take in a point outside, by the geometry alone: in front of her house, through the clear glass or her open doorway
    /// (ThroughTheFrontWall), inside her cone, and within her reach for how her outside lights light it (no torch).
    /// <paramref name="why"/> says what rules it out, or how it's seen. For the checks and the reports: her eyes themselves use
    /// the rays (Look), which agree.
    /// </summary>
    public bool CouldSeeOutside(Vector3 world, out float offAxis, out float distance, out string why)
    {
        offAxis = 0f;
        distance = 0f;
        if (house == null) { why = "no house"; return false; }
        if (!CanSeeOutside) { why = pose == Pose.InBed ? "she's in bed" : "she isn't at her window"; return false; }
        if (!InFront(world)) { why = "not in front of her house, within her reach"; return false; }
        Vector3 eye = StreetEye(Eye(out Vector3 forward, out float half, out _));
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
            // Her stairs' balusters and the rail round her stairwell: solid to Ace, open to her eyes, as they are to the player's
            // (GraceHouse.EyesPass; the build names those solids).
            if (c.name.EndsWith(GraceHouse.EyesPass, StringComparison.Ordinal)) continue;
            return false;
        }
        return true;
    }

    // In her house: inside its walls (the plan's 8 x 14 m footprint), from below the ground floor to upstairs' ceiling.
    bool Inside(Vector3 world)
    {
        if (house == null || !house.cell || !house.InCell(world)) return false;
        Vector3 p = house.Plan(world);
        return p.x > -.05f && p.x < GraceHomePlan.W + .05f && p.y > -.05f && p.y < GraceHomePlan.D + .05f
               && p.z > -.6f && p.z < GraceHomePlan.Up + GraceHomePlan.Ceil1 + .2f;
    }

    // Full: she has caught Ace. "Ace?! What on earth—", and the night ends on "Caught." (NightCycle.Caught: the placeholder
    // until getting caught has its own chunk; whatever Ace took tonight goes back). Caught outside (through her front window,
    // 12 Oct 2026), the moment needs a beat that reads: Ace is held where she saw him, she comes to the glass and says it from
    // there, then the night ends the same way.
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
        LightHerHallAtHerDoor();
        if (pose == Pose.Standing && aceT != null)
        {
            turnTo = Toward(aceT.position);
            turning = true;
        }
        Say(Barks.PoolLine("grace", "grace.caught"), "Ace?! What on earth—", 3f, force: true);
        Sfx.Play2D("grace.caught");
        // 16 Nov 2026 (FX6): the card shows what she saw, from her eye now (NightCycle.Caught: CaughtPicture).
        bool ended = NightCycle.Instance != null && NightCycle.Instance.Caught(NightCycle.WhereSeen(CaughtRoom), CaughtHeard, CaughtRoom, EyeNow, AceMiddle);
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

    // She comes to her front window (she is at it: her window watch is the one place she sees the street from; inside her front
    // door had she seen Ace through it), faces him and says it; a few seconds at most, then she says it from wherever she has got
    // to. Her walk is her own (Move lets her walk while catching); Ace can't move.
    IEnumerator ComeToTheGlass()
    {
        bool door = sawThrough == Through.Door;
        Vector3 spot = door ? InsideTheFrontDoor : WindowPoint;
        float limit = Time.time + CatchWalkLimit;
        IEnumerator go = GoTo(spot, door ? GraceNight.Points.FrontDoorName : GraceNight.Points.WindowName);
        while (Time.time < limit && go.MoveNext()) yield return null;
        if (aceT != null)
        {
            IEnumerator face = Face(Toward(aceT.position));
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
        // 16 Nov 2026 (FX6): the card shows what she saw, from where her eyes were on the street (her window, or her open door).
        bool door = sawThrough == Through.Door && house != null && house.door != null;
        Vector3 from = door ? house.door.DoorwayPoint + Vector3.up * 1.6f : PastHerWindow(WindowEyeNow, AceMiddle);
        bool ended = NightCycle.Instance != null && NightCycle.Instance.Caught(where, false, CaughtRoom, from, AceMiddle);
        // No night cycle to end the night (a lab without one): Ace isn't left standing held.
        if (!ended && holdingAce) { PlayerMovement.Release(caughtHold); holdingAce = false; }
        Debug.Log($"[Grace at home] She caught Ace {where} at {GraceNight.Clock(hour)} ({Doing}); " +
                  (ended ? "the night ends on \"Caught.\"" : "no night cycle to end the night (a lab without one)") + ".");
    }

    // 17 Nov 2026 (the scare lab's w06: her window's mullion and the bay's frame stood across Ace in the card's picture). From her
    // window the picture is taken on her line to Ace just past her window's glass and its outside trim, so the window's own frame
    // isn't in it; her eye where the line doesn't cross the glass.
    Vector3 PastHerWindow(Vector3 eye, Vector3 at)
    {
        if (house == null) return eye;
        Vector3 e = house.Plan(eye), a = house.Plan(at);
        float dy = a.y - e.y, length = Vector3.Distance(eye, at);
        if (Mathf.Abs(dy) < 1e-4f || length < .5f) return eye;
        float t = (GlassY - e.y) / dy;
        if (t <= 0f || t >= .8f) return eye;
        return Vector3.Lerp(eye, at, t + .25f / length);
    }

    // Ace's middle, for the Caught card's picture to look at (16 Nov 2026, FX6; 17 Nov: his middle, not his chest, so the lens that
    // fits him from his feet to over his head is centred on him): over his feet as the view knows them, else his capsule.
    Vector3 AceMiddle => view != null ? view.AceFeet + Vector3.up * .95f : aceT != null ? aceT.position : transform.position;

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
        aceBody = ace.GetComponent<AceBody>();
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
                case Pose.InBed: return station == Station.Asleep ? (LampOn(BedsideLampName) ? "in bed, about to turn her lamp off" : "asleep") : "in bed, her lamp on";
            }
            if (route.Count > 0) return $"walking ({Step}), to {(goalName.Length > 0 ? "the " + goalName : "look somewhere")}";
            return pointName.Length > 0 ? "at the " + pointName : "standing";
        }
    }

    /// <summary>Which of her lights are on (reports).</summary>
    public string LightsNow()
    {
        var on = new List<string>();
        if (LampOn(StandardLampName)) on.Add("the standard lamp");
        if (tvOn) on.Add("the TV");
        if (LampOn(HallLightName)) on.Add("the hall light");
        if (LampOn(KitchenLightName)) on.Add("the kitchen light");
        if (LampOn(LandingLightName)) on.Add("the landing light");
        if (LampOn(BedsideLampName)) on.Add("her bedside lamp");
        return on.Count == 0 ? "all dark" : string.Join(", ", on);
    }

    public bool Lit(Light l) => l != null && l.enabled;
    public bool FrontWindowGlows => curtainsLit == null || curtainsGlow;

    // A door of hers in a word (reports).
    static string DoorNow(GraceHomeDoor d) => d == null ? "not built" : d.Moving ? "swinging" : d.IsShut ? "shut" : d.IsOpen ? "open" : "ajar";

    public string Describe() =>
        $"Grace at home: {Doing} at {GraceNight.Clock(hour)} ({(plan == null ? "no night" : plan == GraceNight.Thursday ? "her Thursday" : plan == OutAll ? "out all night" : "her usual night")}, " +
        $"step {stepNow}: {Step}); lights: {LightsNow()}; her bedroom doors: from the landing {DoorNow(landingDoor)}, from the photo room {DoorNow(photoRoomDoor)}; " +
        $"her mark {mark:0.00}{(seeing ? seeingOutside ? " (she sees Ace outside)" : " (she sees Ace)" : "")}; noticed {Notices}, came to look {Searches}, woken {Wakes}, heard {SoundsHeard}, " +
        $"creaks {Creaks}, doors opened {CreakyOpens} creaking and {QuietOpens} quietly, Ace hid {Hides}, caught {Catches} ({OutsideCatches} outside); " +
        $"her front window: at it {WindowLooks} time(s) ({WindowHours()}), {OutsideSightings} look(s) saw Ace outside; from the street: {Outside()}.";
}
