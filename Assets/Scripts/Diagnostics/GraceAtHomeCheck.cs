using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using TMPro;
using UnityEngine;

// ---------------------------------------------------------------------------
// GRACE AT HOME, CHECKED (break-ins chunk C, 6 Oct 2026; a lab session only: Fixit Fidget > Night > Break-ins 7 ...;
// claude/chunk-c-grace-at-home-plan.md §9). REWRITTEN 16 NOV 2026 FOR HER NEW HOUSE.
//
// Her new house (claude/grace-house-kitpass-design-2026-11-16.md) is 8 x 14 m a floor on two floors, a set of its own off the
// street at (640, 0, -640): her street door leads into it by the night's blink (GraceHouse.cell). Every number of the old lab
// assumed her street front and her rooms shared one frame (the kit pass's maps, C, "the structural trap"); here a street point
// comes from her street door (GraceHouse.Street: the street frame; the old window lab's probe points through
// GraceAtHome.FromTheOldPlan), a house point from GraceHouse.World (the cell), and her named points from GraceNight.Points. The
// session has her house as it ships: the scene's own, or a copy of its prefab for the session (GraceHomeLab, asked for by the
// menu). Ace goes in and out as a player does, by E on her stoop and the blink; inside, the lab puts him at its places (each one
// vetted against the plan: clear of the walls and furniture for his body, and where it says so, out of her sight behind a wall,
// a floor or her back, or in the dark), and the camera is put with him when a move crosses between the street and the house (it
// would otherwise fly 900 m: CafeViewMode.WarpToAce). She is never moved by hand.
//
// Five modes (GraceAtHomeSteps), each ending "[Grace at home check] All N checks passed." or "N of M checks FAILED.":
//   * Night (Day 5, a Friday): her hours, read from her plan walked (GraceNight.Usual and GraceNight.Walk: one cup of tea, at the
//     kettle 11:49, her window watch 12:04-12:14, her armchair 12:18, bed at 12:50 and in it 1:18, her lamp off 1:23, her water at
//     2:15 and back in bed 3:22, her lamp off 3:27; no second cup), each in a band of two minutes of the night's clock (1.6 s:
//     her clips' own lengths against GraceNight's, her turn as she arrives, a frame at 15 fps); where she is (GraceAtHome.At, the
//     plan's names, and her feet on the plan); her lamps by name and the rooms they light (GraceHouse.RoomLit), the order she
//     switches them along her way, recorded frame by frame; her bedroom's two doors; what the street sees (her curtains, her nets,
//     her shape at her window watch, her bays, her porch light). Then her eyes and ears in Ace's company: sneaking behind her
//     armchair (not heard), walking there (heard, and behind her: not seen), the rings, nothing drawn on the street but her stoop;
//     her cover (the sofa); at her kettle the rustle of her cups beside her, and her eyes (lit 7 m, dark 3 m, by room and storey;
//     through a doorway; never through a wall or a floor: two of the house's own lamps are switched by the lab for the lit half of
//     the trial, said where it happens); asleep, her creaky board and tread, her bedroom doors quietly and at a walk; on her way to
//     bed her stoop calm and her hall light showing at the street, and QA's strip at the foot of her stairs (she comes to look, gets
//     there, is calm again); and caught in her front room, the card, the morning.
//   * Thursday (Day 4): out, home along the pavement, in at her street door at 1:30, moved into her house only once it has shut
//     behind her (never seen to vanish: the camera's rays to her are blocked, and a photo), outside her front door while it's shut;
//     it opens and she walks in; the kettle 1:44, bed 1:50 and in it 2:21, her lamp off 2:26, no water. Then home again with Ace
//     standing in her hall where the blink leaves him: the seconds to her "Hm?" and to Caught.
//   * Front window: her window watch (12:04-12:14), her eye on the street (GraceAtHome.WindowEyeNow), the street front's geometry,
//     the old lab's probes moved into the street frame, her shape behind her nets from the street (exactly while she stands there;
//     gone when she walks off to look: QA's m1), her "Hm?", her mark and her caught line on screen at her street window (QA's B2),
//     caught through her window.
//   * Cover (also Break-ins 8): the plan's cover pieces; the sofa from her armchair: crouched behind it she doesn't see Ace when
//     she looks right at it, standing she does; two steps there and she comes to look from a point that sees round it
//     (GraceAtHome.SearchedFromPoint), never through it; the sofa fades for the house view while it stands between the camera and
//     Ace. (Woken in bed there is no cover piece between her pillow and the floor she sees, so the old trial behind the boxes is
//     not in her new house: said in the report.)
//   * The scare (Night 2, a Tuesday): Ace beside her at her kettle (noticed at arm's length) and behind her (not); asleep, her cups
//     taken, the first scare held still in her kitchen; then three more as on later nights with Ace in her dining room, her front
//     room and her hall beyond the stair foot. Each: she stops two treads down her upper flight (GraceNight.Points.TheScare, 2.84 m
//     up, never lower), the landing light and her hall light on, off together about 10.5 s after the creak (NightScare: 8 to 12);
//     with her hall lit she doesn't see him in the kitchen, the dining room or the front room, and does see him in her hall
//     beyond the stair foot, where she catches him: the card ("Grace saw Ace in her hall."), the morning, her cold visit. Before that
//     catch: QA's strip on her landing by the top of her stairs (she comes to look from the tread, gets there, is calm again, the scare
//     ends), and a scare that teaches walked out of ("Hold still." goes once Ace is out of her house: QA's M3).
//
// Rewritten again the same night against QA's read (claude/qa-grace-night-2026-11-16.md) and the lead's calls on it, for her house AS
// IT WILL BE: asserted first, the cell, her own plan (her Why empty) and her speeds (walk 1.2, stairs 0.85, turn 320, window 8 s); the
// clock jumped only while she is calm (a jump clears a search and would hide QA's B1); her stoop calm (M1); a walk's reach read from
// NightNoise (6 m: M4), QA's table printed; both hall pendants on one switch (M5); a noise upstairs only above Up - 0.5 (m3: the
// rustle at her kettle is looked for on her kitchen floor); the street never dark while she's up, counted frame by frame (M1, m2).
//
// Photos (the game's own cameras: the house view and first person) and report.txt go to Logs/Night/grace-at-home-<mode>-<time>/.
// The lab save is the only file written (by the game); nothing in the scene changes. A warning or an error logged while it runs
// fails it (LabConsole).
// ---------------------------------------------------------------------------
[DefaultExecutionOrder(10000)]   // its LateUpdate after GraceHouse's: the camera put with Ace the frame a move crosses the door
public sealed class GraceAtHomeCheck : MonoBehaviour
{
    public const string PendingKey = "FixitFidget.GraceAtHome.Check";
    public enum Mode { Night = 1, Thursday = 2, Cover = 3, Window = 4, Scare = 5 }

    public Mode mode = Mode.Night;
    public string folder;

    const BindingFlags Any = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

    readonly StringBuilder report = new StringBuilder();
    int checks, failures, photos;
    float started;
    bool lastWait;

    PlayerMovement movement;
    PlayerInteractor interactor;
    CafeViewMode view;
    CharacterController capsule;
    GraceHouse house;
    GraceAtHome grace;
    NightWalk night;
    SaveManager saves;
    // Where the lab put Ace at the start (her pavement, 2.4 m out from her street door), and where Ace waits between trials:
    // across the street from her door, beyond her eyes' reach from her window (GraceAtHome.OutsideReach) and nowhere she hears.
    Vector3 pavement, away;
    // She stands at her front window this long for this lab (her own watch is 8 s; the probes need longer), put back after.
    float windowSecondsBefore = -1f;
    // The lamps the lab switches for its trials of her eyes (never hers): switched back off when the trial is done, and at the end.
    readonly List<string> lampsSwitchedByTheLab = new List<string>();
    int warpFrames;

    // ---- the plan's metres of the places the lab stands Ace (her new house; each vetted against the plan: his body clear of the
    // walls and furniture, and out of her sight where it says so) ----
    // Her hall by the front room's doorway (the hall wall's doorway y 11.3-12.7): dark, behind her while she watches TV, 80° off her
    // view at her window; and straight across from that doorway, where Ace sets off into her front room.
    static readonly Vector2 HallPost = new Vector2(1.75f, 11.5f), HallByTheFrontRoom = new Vector2(1.75f, 12.0f);
    // Her dining room's far corner: behind her at the kettle and at the sink, the kitchen's wall between, dark.
    static readonly Vector2 DiningPost = new Vector2(6.9f, 5.1f);
    // Upstairs in her photo room: behind her headboard and its wall while she's in bed.
    static readonly Vector2 PhotoRoomPost = new Vector2(5.0f, 6.5f);
    // Behind her armchair along her bay: well within a walk's reach of her ear, never in her sight (her head turns at most 72° seated). The
    // walk back is a metre (to BayMiddle): over in under 0.6 s at a walk, so her ears count it once (GraceNight.SoundGap) and she
    // only looks round.
    static readonly Vector2 BayWest = new Vector2(3.5f, 13.45f), BayEast = new Vector2(5.0f, 13.45f), BayMiddle = new Vector2(4.0f, 13.45f);
    // In front of the counter under her cups' cupboard (GraceHomePlan.Cupboards' "cups", x 5.8-6.5), 1.45 m beside her at the kettle.
    static readonly Vector2 AtHerCupboard = new Vector2(6.15f, 1.2f);
    // The kitchen's way into the dining room (its doorway x 2.9-4.3 at y 4.5), and either side of it; the dining room's far corner
    // behind the kitchen's wall; the bath above the kitchen.
    static readonly Vector2 ByTheKitchenDoorway = new Vector2(3.6f, 4.0f), InTheKitchen = new Vector2(3.6f, 3.9f), ThroughTheDoorway = new Vector2(3.6f, 5.2f);
    static readonly Vector3 InTheBathAbove = new Vector3(4.0f, 2.6f, GraceHomePlan.Up);
    // Her landing (the creaky board just outside her landing door, 3.16 m from her pillow), and her first flight's foot and half landing
    // (the creaky tread between, 5.42 m from her pillow; the half landing 5.11 m).
    static readonly Vector2 LandingSouth = new Vector2(1.76f, 8.6f), LandingNorth = new Vector2(1.76f, 10.35f), AtHerLandingDoor = new Vector2(2.0f, 10.0f);
    // Up her first flight as far as 9.3 m (0.96 m up, 5.2 m from her pillow): past the tread. Sneaking: a walking step carries 6 m since
    // 16 Nov (QA's M4, the lead's call after the probe's table), and her whole first flight is within that of her pillow (its foot 5.9 m).
    static readonly Vector2 StairFootHall = new Vector2(.55f, 11.3f), UpTheFlight = new Vector2(.55f, 9.3f);
    const float UpTheFlightZ = .96f;
    // Her hall beside her stairs (no cupboard under them in her new house).
    static readonly Vector2 BesideHerStairs = new Vector2(1.75f, 9.0f);
    // The scare's three places: her hall beyond the stair foot (seen from two treads down with her hall lit), her dining room and her
    // front room by their doorways from the hall (the floor between, and dark).
    static readonly Vector2 HallBeyondTheStairFoot = new Vector2(1.2f, 11.4f), DiningByTheHall = new Vector2(3.0f, 6.7f), FrontRoomByTheHall = new Vector2(3.0f, 12.0f);
    // From her hall into her front room, behind the sofa, round its south end and to the front of her armchair, in her lamplight.
    static readonly Vector2[] IntoHerFrontRoom = { new Vector2(3.12f, 12.0f), new Vector2(3.12f, 10.0f), new Vector2(5.6f, 10.0f), new Vector2(6.6f, 10.6f), new Vector2(6.6f, 11.6f) };

    // Her hours in a band of this many minutes of the night's clock (48 s an hour: 1.6 s), and why.
    const float BandMinutes = 2f;
    const string BandWhy = "two minutes of the night's clock, 1.6 s: her sitting clips' own lengths against GraceNight's, her turn as she arrives, a frame at 15 fps";

#if UNITY_EDITOR
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void StartFromTheEditor()
    {
        int asked = PlayerPrefs.GetInt(PendingKey, 0);
        if (asked == 0) return;
        PlayerPrefs.DeleteKey(PendingKey);
        PlayerPrefs.Save();
        if (!CafeLab.Active)
        {
            Debug.LogWarning("[Grace at home check] The check was asked for outside a lab session; it only runs in the lab.");
            return;
        }
        var go = new GameObject("Grace at home check (this Play session only)");
        var check = go.AddComponent<GraceAtHomeCheck>();
        check.mode = (Mode)asked;
        string name = check.mode == Mode.Thursday ? "thursday" : check.mode == Mode.Cover ? "cover" : check.mode == Mode.Window ? "window"
            : check.mode == Mode.Scare ? "scare" : "night";
        check.folder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Logs", "Night", $"grace-at-home-{name}-{DateTime.Now:yyyy-MM-dd_HHmmss}"));
    }
#endif

    IEnumerator Start()
    {
        started = Time.realtimeSinceStartup;
        if (string.IsNullOrEmpty(folder))
            folder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Logs", "Night", $"grace-at-home-{DateTime.Now:yyyy-MM-dd_HHmmss}"));
        Directory.CreateDirectory(folder);
        report.AppendLine($"Grace at home - {(mode == Mode.Thursday ? "her Thursday" : mode == Mode.Cover ? "her cover" : mode == Mode.Window ? "her front window" : mode == Mode.Scare ? "the scare on the way out" : "her night, her eyes and her ears")} (a lab session, her new house)");
        report.AppendLine(DateTime.Now.ToString("yyyy-MM-dd HH:mm"));
        report.AppendLine();
        Debug.Log($"[Grace at home check] Running: a few minutes. Hands off the mouse and keyboard until it reports. {folder}");

        var steps = new Stack<IEnumerator>();
        steps.Push(Run());
        while (steps.Count > 0)
        {
            IEnumerator step = steps.Peek();
            bool more;
            try { more = step.MoveNext(); }
            catch (Exception e)
            {
                Check(false, "the check ran to its end (it stopped: " + e.Message + ")");
                Debug.LogException(e);
                break;
            }
            if (!more) { steps.Pop(); continue; }
            if (step.Current is IEnumerator nested) { steps.Push(nested); continue; }
            yield return step.Current;
        }
        Finish();
    }

    IEnumerator Run()
    {
        yield return Until(() => NightWalk.Instance != null && NightWalk.Instance.Active && GraceHouse.Instance != null
                                 && GraceAtHome.Instance != null && GraceAtHome.Instance.NightOn, 15f, "the night is on, with Grace's house and Grace at home");
        if (!lastWait) yield break;
        night = NightWalk.Instance;
        house = GraceHouse.Instance;
        grace = GraceAtHome.Instance;
        saves = SaveManager.Instance;
        movement = FindAnyObjectByType<PlayerMovement>();
        interactor = movement != null ? movement.GetComponent<PlayerInteractor>() : null;
        view = movement != null ? movement.GetComponent<CafeViewMode>() : null;
        capsule = movement != null ? movement.GetComponent<CharacterController>() : null;
        Check(movement != null && interactor != null && view != null && capsule != null && saves != null, "Ace and the save manager are in the scene");
        if (movement == null || interactor == null || view == null || capsule == null || saves == null) yield break;
        // Her new house, a set of its own: the scene's (Grace's new house 5) or a copy of its prefab for the session (GraceHomeLab).
        Check(house.cell && grace.house == house && house.door != null,
            $"her house is her new one, a set of its own off the street (\"{house.name}\", its street door {(house.door != null ? "found" : "MISSING")}; " +
            $"{(house.cell ? "the cell" : "NOT the cell: her old rooms")}); Grace at home runs on it");
        if (!house.cell || house.door == null) yield break;
        // QA's "assert first" (16 Nov): her plan is her own (not sent out for the night), and her speeds are the ones every sum here
        // and in her rules assumes (the scene step copies them from her old component: GraceHomeScene).
        Check(grace.Why.Length == 0, $"her plan tonight is her own, not \"out all night\" (her Why: \"{grace.Why}\")");
        Check(Mathf.Abs(grace.walkSpeed - GraceHomePlan.HerWalk) < .001f && Mathf.Abs(grace.stairsSpeed - GraceHomePlan.HerStairs) < .001f
              && Mathf.Abs(grace.turnSpeed - GraceNight.TurnSpeed) < .01f && Mathf.Abs(grace.windowSeconds - GraceNight.WindowSeconds) < .001f,
            $"her speeds are her rules' (walk {grace.walkSpeed:0.00} m/s, the rules' {GraceHomePlan.HerWalk:0.00}; stairs {grace.stairsSpeed:0.00}, " +
            $"{GraceHomePlan.HerStairs:0.00}; turn {grace.turnSpeed:0}°/s, {GraceNight.TurnSpeed:0}; at her window {grace.windowSeconds:0.0} s, {GraceNight.WindowSeconds:0})");
        if (view.FirstPersonSelected) view.SetFirstPerson(false);
        yield return Seconds(1.5f);   // the lab puts Ace at her door; the camera arrives
        pavement = view.AceFeet;
        away = Ground(WS(GraceAtHome.StreetDoorX, GraceAtHome.StreetWallInside + GraceAtHome.OutsideReach + .5f, GraceAtHome.Pavement));
        int day = DayClock.Instance != null ? DayClock.Instance.Day : 0;
        Check(grace.look != null, $"her look is set ({(grace.look != null ? grace.look.name : "none: POLYGON City isn't on this machine?")})");
        WhatHerHouseGivesHer();
        Note(grace.Describe());
        StartRecording();
        if (mode == Mode.Thursday) yield return HerThursday(day);
        else if (mode == Mode.Cover) yield return HerCover(true);
        else if (mode == Mode.Window) yield return HerWindow(day);
        else if (mode == Mode.Scare) yield return TheScare(day);
        else
        {
            TheCupsWayTable();
            yield return HerNight(day);
            yield return HerEyesAndEars();
            yield return Caught(day);
        }
    }

    // What her night uses, from her new house: the plan's lamps by name, her doors, her TV, her quilts, her armchair, her nets.
    void WhatHerHouseGivesHer()
    {
        var missing = new List<string>();
        foreach (var l in GraceHomePlan.Lamps) if (house.Lamp(l.name) == null) missing.Add($"the lamp \"{l.name}\"");
        foreach (string d in new[] { GraceHomeDoor.Front, GraceHomeDoor.BedroomFromLanding, GraceHomeDoor.BedroomFromPhotoRoom })
            if (house.Door(d) == null) missing.Add($"the door \"{d}\"");
        if (grace.tv == null) missing.Add("her TV");
        if (grace.quiltMade == null) missing.Add("her made quilt");
        if (grace.quiltAsleep == null) missing.Add("her shape asleep");
        if (grace.armchair == null) missing.Add("her armchair");
        if (house.StreetNets == null) missing.Add("her nets at her street window");
        Check(missing.Count == 0, $"her new house gives her night what it uses: the plan's {GraceHomePlan.Lamps.Length} lamps by name, her front door and her " +
                                  $"bedroom's two doors, her TV, her quilts, her armchair, her nets{(missing.Count > 0 ? "; MISSING: " + string.Join(", ", missing) : "")}");
        Check(GraceNight.Points.Missing.Count == 0, "her named points are all the plan's (GraceNight.Points)" +
                                                    (GraceNight.Points.Missing.Count > 0 ? ": not in the plan: " + string.Join(", ", GraceNight.Points.Missing) : ""));
    }

    // QA's table (M4), printed by the lab: from each of her stations, how much of her open ground floor a walking step is heard from (a
    // 10 cm grid, her furniture left out; her ears' rule: the straight distance to her ear, through walls and floors), and of the cups'
    // way (the plan's "the hall to the cups", from inside her front door) how many metres are heard and how many in her sight: her eyes'
    // rule with that station's lamps (7 m in a lit room, 3 m dark; her cone; her own rays against the house's solids, to Ace's head).
    // Her ear and eye: seated about 1.3 m up, standing 1.6 m, in bed her pillow. Numbers for the report, not checks.
    void TheCupsWayTable()
    {
        var way = GraceHomePlan.AceWays.First(w => w.name == "the hall to the cups").points.Where(p => p.y < GraceHomePlan.D).ToArray();
        float Toward((float x, float y, float h) a, (float x, float y, float h) b) => Mathf.Atan2(b.y - a.y, b.x - a.x) * Mathf.Rad2Deg;
        var k = GraceNight.Points.Kettle;
        var sk = GraceNight.Points.Sink;
        var sc = GraceNight.Points.TheScare;
        var stations = new (string name, Vector3 eye, float facing, float half, string[] lit)[]
        {
            ("in her armchair, the TV on", new Vector3(6.45f, 12.9f, 1.3f), Toward((6.45f, 12.9f, 0f), GraceNight.Points.TvScreen), GraceNight.TvCone * .5f, new[] { "Front room" }),
            ("at her window", new Vector3(GraceNight.Points.Window.x, GraceNight.Points.Window.y, 1.6f), GraceNight.WindowLook, GraceNight.Cone * .5f, new[] { "Front room" }),
            ("at the kettle", new Vector3(k.x, k.y, 1.6f), Toward(k, GraceNight.Points.KettleTop), GraceNight.Cone * .5f, new[] { "Kitchen", "Front room" }),
            ("at the sink, her water", new Vector3(sk.x, sk.y, 1.6f), Toward(sk, GraceNight.Points.SinkTap), GraceNight.Cone * .5f, new[] { "Kitchen", "Hall" }),
            ("in bed", V(GraceNight.Points.Pillow), Toward(GraceNight.Points.Pillow, GraceNight.Points.RoomFromBed), 80f, new string[0]),
            // The scare: two treads down her upper flight, her hall lights on, looking toward her front door (the way is Ace's way out).
            ("on the scare's tread, her hall lights on", new Vector3(sc.x, sc.y, sc.h + 1.6f), Toward(sc, GraceNight.Points.FrontDoorMiddle), GraceNight.Cone * .5f, new[] { "Hall" }),
        };
        float reach = NightNoise.WalkRadius;
        var table = new StringBuilder($"QA's table (M4), a walking step carrying {reach:0.0} m: ");
        foreach (var st in stations)
        {
            int open = 0, heardFloor = 0;
            for (float x = .05f; x < GraceHomePlan.W; x += .1f)
                for (float y = .05f; y < GraceHomePlan.D; y += .1f)
                {
                    bool inFurniture = false;
                    foreach (var f in GraceHomePlan.Furniture)
                        if (f.storey == 0 && x >= f.x0 && x <= f.x1 && y >= f.y0 && y <= f.y1) { inFurniture = true; break; }
                    if (inFurniture) continue;
                    open++;
                    if (Vector3.Distance(st.eye, new Vector3(x, y, 0f)) <= reach) heardFloor++;
                }
            float heardM = 0f, seenM = 0f, length = 0f;
            for (int i = 0; i + 1 < way.Length; i++)
            {
                Vector2 a = new Vector2(way[i].x, way[i].y), b = new Vector2(way[i + 1].x, way[i + 1].y);
                float leg = Vector2.Distance(a, b);
                length += leg;
                for (float d = 0f; d < leg; d += .05f)
                {
                    Vector2 q = Vector2.MoveTowards(a, b, d);
                    float piece = Mathf.Min(.05f, leg - d);
                    if (Vector3.Distance(st.eye, new Vector3(q.x, q.y, 0f)) <= reach) heardM += piece;
                    Vector3 head = new Vector3(q.x, q.y, PlayerMovement.StandingHeight - .2f);
                    string room = GraceHouse.RoomAt(0, q.x, q.y);
                    float range = Array.IndexOf(st.lit, room) >= 0 ? GraceNight.LitRange : GraceNight.DarkRange;
                    float off = Mathf.Abs(Mathf.DeltaAngle(st.facing, Mathf.Atan2(q.y - st.eye.y, q.x - st.eye.x) * Mathf.Rad2Deg));
                    if (Vector3.Distance(st.eye, head) <= range && off <= st.half && grace.LineClear(W(st.eye), W(head))) seenM += piece;
                }
            }
            table.Append($"{st.name}: {100f * heardFloor / Mathf.Max(1, open):0.0}% of her open ground floor hears it; of the cups' way ({length:0.0} m) {heardM:0.0} m heard, {seenM:0.0} m seen. ");
        }
        Note(table.ToString().TrimEnd());
    }

    // ================================================================== her usual night

    static float At(GraceNight.Act act, int nth = 0) => GraceNight.At(GraceNight.Usual, act, nth);
    // A quarter of an hour after her plan's lamp-off step (1:20): her lamp is off (1:23), well before her glass of water.
    static float Asleep => At(GraceNight.Act.Sleep) + .25f;
    // Her plan walked (GraceNight.Walk, at her pace and the night's own speed: what her routine does): the nth step of an act.
    GraceNight.Walked[] walked = Array.Empty<GraceNight.Walked>();
    float SecondsAnHour => 1f / Mathf.Max(1e-4f, night.HoursPerSecond);

    GraceNight.Walked Walked(GraceNight.Act act, int nth = 0)
    {
        foreach (GraceNight.Walked w in walked)
            if (w.act == act && nth-- == 0) return w;
        return new GraceNight.Walked(act, -1f, -1f, -1f);
    }

    IEnumerator HerNight(int day)
    {
        Check(day == 5 && Weekdays.Name(day) == "Friday" && !grace.Thursday, $"Day {day} is a {Weekdays.Name(day)}: her usual night");
        yield return Until(() => HudClock().Contains("Friday night"), 3f, $"the HUD names the night (\"{HudClock()}\")");
        Note("her plan: " + GraceNight.Describe(GraceNight.Usual));
        float tea = At(GraceNight.Act.Tea), secondTea = At(GraceNight.Act.Tea, 1), sit = At(GraceNight.Act.Sit, 1), bed = At(GraceNight.Act.Bed),
              sleep = At(GraceNight.Act.Sleep), water = At(GraceNight.Act.Water), sleepAgain = At(GraceNight.Act.Sleep, 1);
        Check(tea > 0f && secondTea < 0f && sit > tea && bed > sit && sleep > bed && water > sleep && sleepAgain > water,
            $"her plan (GraceNight.Usual): one cup of tea ({Clock(tea)}; no second cup), back to her armchair with it ({Clock(sit)}), bed ({Clock(bed)}), " +
            $"her lamp off ({Clock(sleep)}), her glass of water ({Clock(water)}), asleep again ({Clock(sleepAgain)})");
        walked = GraceNight.Walk(GraceNight.Usual, SecondsAnHour, grace.walkSpeed, grace.stairsSpeed, grace.windowSeconds);
        GraceNight.Walked wTea = Walked(GraceNight.Act.Tea), wSit = Walked(GraceNight.Act.Sit, 1), wBed = Walked(GraceNight.Act.Bed),
                          wSleep = Walked(GraceNight.Act.Sleep), wWater = Walked(GraceNight.Act.Water), wSleepAgain = Walked(GraceNight.Act.Sleep, 1);
        Note($"her plan walked (GraceNight.Walk, {SecondsAnHour:0} s an hour): at the kettle {Clock(wTea.done)}; at her window {Clock(wSit.windowFrom)}-{Clock(wSit.windowTo)}, " +
             $"in her armchair {Clock(wSit.done)}; in bed {Clock(wBed.done)}, her lamp off {Clock(wSleep.start)}; her water {Clock(wWater.start)} and back in bed " +
             $"{Clock(wWater.done)} ({(wWater.done - wWater.start) * SecondsAnHour:0} s), her lamp off {Clock(wSleepAgain.start)}");

        // The way in isn't offered while something is in Ace's hand (playtest 4, N5); her door says why (1 Nov).
        yield return TheWayInWhileCarrying();

        // ---- 11 PM: her armchair and the TV ----
        Jump(23.05f);
        yield return Seconds(.6f);
        Check(grace.Home && grace.Seated && grace.WatchingTv && grace.At == GraceNight.Points.ArmchairName,
            $"11 PM: in her armchair, watching TV ({grace.Doing}; at \"{grace.At}\", her feet at plan {P(grace.Feet)})");
        CheckLamps("11 PM", GraceAtHome.StandardLampName, GraceAtHome.TvName);
        Check(grace.FrontWindowGlows && NetsLit() && Bays() == 0 && !house.HerShapeAtTheWindow,
            $"from the street: her front window lit (her curtains glowing, her nets lit by her front room: {NetsGlow()}), no shape of hers at it, her bedroom bays dark ({Bays()} of {BaysAll()} lit)");
        CheckOutside("11 PM, the TV on", porch: true, front: true, bedroom: false);
        Check(grace.quiltMade != null && grace.quiltAsleep != null && grace.quiltMade.activeSelf && !grace.quiltAsleep.activeSelf
              && grace.DoorsOpen && IsShut(GraceHomeDoor.BedroomFromPhotoRoom),
            $"her bed made; her bedroom's door from the landing open ({DoorNow(GraceHomeDoor.BedroomFromLanding)}), the one from her photo room shut ({DoorNow(GraceHomeDoor.BedroomFromPhotoRoom)})");
        yield return Photo("01-11pm-from-the-street-the-tv-on");
        yield return HerHouseFromTheStreet("a", "she's up, the TV on");
        yield return InsidePhoto("01b-11pm-her-armchair-the-house-view", Cell(HallPost), true);
        PutAce(away);
        Note($"her front window is watched {grace.WindowHours()} (GraceAtHome.windowSeconds {grace.windowSeconds:0.0} s at the glass)");

        // ---- 11:35: her tea; at the kettle 11:49 ----
        Jump(tea - .033f);
        yield return Seconds(.3f);
        Check(grace.Seated, $"{Clock(tea - .033f)}: still in her armchair");
        int from = timeline.Count;
        yield return Until(() => grace.At == GraceNight.Points.KettleName && !grace.Walking && !grace.Seated, 25f, $"{Clock(tea)}: up, and to the kettle");
        CheckHour($"{Clock(tea)}: up and to the kettle (her walk {GraceNight.Seconds(GraceNight.WalkToTheKettle):0.0} s): at it", HourOf("at: " + GraceNight.Points.KettleName, from), wTea.done);
        Check(Near(grace.Feet, GraceNight.Points.Kettle), $"...standing at her kettle's station (her feet at plan {P(grace.Feet)}; the plan's {P(V(GraceNight.Points.Kettle))})");
        CheckLamps("at the kettle", GraceAtHome.StandardLampName, GraceAtHome.TvName, GraceAtHome.KitchenLightName);
        Moment? kitchenOn = First("on: " + GraceAtHome.KitchenLightName, from);
        Check(kitchenOn.HasValue && kitchenOn.Value.room == NightThings.Cold.Kitchen,
            $"...the kitchen light on as she stepped into the kitchen ({(kitchenOn.HasValue ? Clock(kitchenOn.Value.hour) + ", in her " + kitchenOn.Value.room : "never")})");
        night.ClockHeld = true;   // a photo while she stands there (the clock waits; her next step is from 11:50 whatever the wait)
        yield return InsidePhoto("02-1149-at-the-kettle-the-house-view", Cell(DiningPost), false);
        night.ClockHeld = false;

        // ---- 11:50: back with her tea, her window watch on the way (12:04-12:14), her armchair 12:18 ----
        int fromSit = timeline.Count;
        yield return HerWindowWatch("with her tea", "02b-1204-at-her-window", wSit);
        yield return Until(() => grace.Seated && grace.Step == GraceNight.Act.Sit && grace.At == GraceNight.Points.ArmchairName, 30f, "then back in her armchair with her tea");
        CheckHour("back in her armchair", HourOf("seated", fromSit), wSit.done);
        CheckLamps("back in her armchair", GraceAtHome.StandardLampName, GraceAtHome.TvName);
        Moment? kitchenOff = First("off: " + GraceAtHome.KitchenLightName, fromSit);
        Check(kitchenOff.HasValue && kitchenOff.Value.room != NightThings.Cold.Kitchen,
            $"...the kitchen light went off behind her as she left the kitchen ({(kitchenOff.HasValue ? Clock(kitchenOff.Value.hour) + ", in her " + kitchenOff.Value.room : "never")})");

        // ---- 12:50: up to bed; in it 1:18; her lamp off 1:23 ----
        Jump(bed - .03f);
        yield return Seconds(.3f);
        from = timeline.Count;
        bool landingSwung = false, photoRoomStayedShut = true;
        float until = Time.realtimeSinceStartup + 45f;
        GraceHomeDoor landing = house.Door(GraceHomeDoor.BedroomFromLanding), photoRoom = house.Door(GraceHomeDoor.BedroomFromPhotoRoom);
        while (Time.realtimeSinceStartup < until && !(grace.InBed && grace.DoorsShut))
        {
            if (landing != null && landing.Moving && landing.Target < .5f) landingSwung = true;
            if (photoRoom != null && !photoRoom.IsShut) photoRoomStayedShut = false;
            yield return null;
        }
        Check(grace.InBed && grace.DoorsShut, $"{Clock(bed)}: up her stairs, her door shut behind her, into bed ({grace.Doing}, at {Clock()})");
        // Her lamp goes off 4 s (real) after she's in bed: the photos below may take that long, so her lamp-off is read from the
        // record from the moment she got into bed.
        int inBed = IndexOf("into bed", from);
        CheckHour($"up to bed at {Clock(bed)} (her walk {GraceNight.Seconds(GraceNight.WalkUpToBed):0.0} s, her door shut behind her): in bed", HourOf("into bed", from), wBed.done);
        Check(landingSwung && photoRoomStayedShut, $"her door from the landing swung shut behind her; the one from her photo room stayed shut ({DoorNow(GraceHomeDoor.BedroomFromPhotoRoom)})");
        CheckBedtimeLamps(from);
        CheckLamps("in bed", GraceAtHome.BedsideLampName);
        Check(grace.quiltMade != null && grace.quiltAsleep != null && grace.quiltAsleep.activeSelf && !grace.quiltMade.activeSelf,
            "her shape asleep shows her in bed (her body put away)");
        Check(!grace.FrontWindowGlows && !NetsLit() && Bays() > 0, $"from the street: her front window dark (her nets {NetsGlow()}), a bedroom bay lit ({Bays()} of {BaysAll()})");
        CheckOutside("in bed, her lamp on", porch: true, front: false, bedroom: true);
        yield return Photo("03-bedtime-her-bedroom-lit-from-the-street");
        yield return InsidePhoto("03b-in-bed-her-lamp-on-the-house-view", Cell(PhotoRoomPost, 1), false);
        yield return Until(() => grace.Asleep && !house.LampOn(GraceAtHome.BedsideLampName), 20f, "then her lamp off: asleep");
        CheckHour($"her lamp off ({GraceNight.InBedBeforeLampOff:0} s in bed at the soonest, from her plan's {Clock(sleep)})", HourOf("off: " + GraceAtHome.BedsideLampName, inBed), wSleep.start);
        CheckLamps("asleep");
        yield return Seconds(.3f);
        Check(Bays() == 0 && !grace.FrontWindowGlows && !NetsLit(), "from the street: her house dark");
        CheckOutside("asleep", porch: true, front: false, bedroom: false);
        night.ClockHeld = true;   // the photos while she sleeps (her water is at 2:15, an hour on)
        yield return Photo("04-asleep-her-house-dark");
        yield return HerHouseFromTheStreet("c", "she's asleep, only her porch light on");
        yield return InsidePhoto("04b-asleep-the-house-view", Cell(PhotoRoomPost, 1), false);
        night.ClockHeld = false;

        // ---- 2:15: a glass of water; back in bed 3:22, her lamp off 3:27 ----
        Jump(water - .05f);
        yield return Seconds(.3f);
        Check(grace.Asleep, $"{Clock(water - .05f)}: asleep");
        from = timeline.Count;
        yield return Until(() => grace.At == GraceNight.Points.SinkName && !grace.Walking, 60f, $"{Clock(water)}: her lamp, out of bed, her door, down her stairs to the sink");
        Check(Near(grace.Feet, GraceNight.Points.Sink), $"...at her sink's station (her feet at plan {P(grace.Feet)}; the plan's {P(V(GraceNight.Points.Sink))})");
        CheckLamps("at the sink", GraceAtHome.BedsideLampName, GraceAtHome.LandingLightName, GraceAtHome.HallLightName, BackHallLightName, GraceAtHome.KitchenLightName);
        CheckOutside("up for her water (her bedside lamp left on)", porch: true, front: false, bedroom: true);
        Check(HourOf("on: " + GraceAtHome.BedsideLampName, from) > 0f && Mathf.Abs((HourOf("on: " + GraceAtHome.BedsideLampName, from) - wWater.start) * 60f) <= BandMinutes,
            $"her lamp on at {Clock(HourOf("on: " + GraceAtHome.BedsideLampName, from))} (her plan: {Clock(wWater.start)}): her bedroom bay lights up at the hour");
        yield return InsidePhoto("05-0215-a-glass-of-water-the-house-view", Cell(DiningPost), false);
        yield return HerHouseFromTheStreet("b", "she's up for her water, her bedside lamp on");
        yield return Until(() => grace.InBed && grace.DoorsShut && grace.Step == GraceNight.Act.Water, 60f, "back up her stairs, her door shut, into bed");
        CheckHour($"her water ({(wWater.done - wWater.start) * SecondsAnHour:0} s in all: her walk {GraceNight.Seconds(GraceNight.WalkForWater):0} s, her door both ways, the drink): back in bed",
            HourOf("into bed", from), wWater.done);
        CheckWaterLamps(from);
        int backInBed = IndexOf("into bed", from);
        yield return Until(() => grace.Asleep && !house.LampOn(GraceAtHome.BedsideLampName), 20f, $"and asleep again (her lamp off at {Clock()})");
        CheckHour("her lamp off again", HourOf("off: " + GraceAtHome.BedsideLampName, backInBed), wSleepAgain.start);
    }

    // Her window watch on her way back from the kettle with her tea (12 Oct, playtest 4's ★1; 16 Nov, her new house): she stops at
    // her window's station in her bay, faces out as the street front's window looks (GraceAtHome.StreetAhead), stands there about
    // Window Seconds, then goes on to her armchair. From the street her shape shows behind her nets meanwhile.
    IEnumerator HerWindowWatch(string what, string photo, GraceNight.Walked plan)
    {
        int looks = grace.WindowLooks, from = timeline.Count;
        bool shapeEarly = false;
        yield return Until(() =>
        {
            if (house.HerShapeAtTheWindow && !grace.AtHerGlass) shapeEarly = true;
            return grace.AtTheWindow && grace.WindowLooks > looks;
        }, 30f, $"on her way back {what} she stops at her window");
        if (!lastWait) yield break;
        Check(!shapeEarly, "her shape didn't show behind her nets before she stood at her glass (QA's m1: exactly while her eyes reach the street, GraceAtHome.AtHerGlass)");
        CheckHour("at her window", HourOf("at her window", from), plan.windowFrom);
        bool facing = FacesTheStreet(out float off, out float fromStraightOut);
        Check(grace.At == GraceNight.Points.WindowName && Near(grace.Feet, GraceNight.Points.Window) && !grace.Walking && !grace.Seated && facing,
            $"at her window's station (her feet at plan {P(grace.Feet)}), facing out the way the street front's window looks ({off:0}° off it; {fromStraightOut:0}° off straight out): {grace.Doing}");
        yield return Seconds(.5f);
        Check(house.HerShapeAtTheWindow && NetsLit(), $"from the street her shape shows behind her nets, lit by her front room ({NetsGlow()})");
        if (photo != null)
        {
            // From across the street (where Ace waits), first person: her shape against her lit nets.
            if (house.StreetNets != null) yield return FirstPersonPhoto(photo + "-her-shape-behind-her-nets-from-the-street", house.StreetNets.bounds.center);
            yield return InsidePhoto(photo + "-the-house-view", Cell(HallByTheFrontRoom), false);
        }
        yield return Until(() => !grace.AtTheWindow, grace.windowSeconds + 8f, "...and after a moment she turns from it");
        CheckHour("she leaves her window", HourOf("from her window", from), plan.windowTo);
        yield return Until(() => !house.HerShapeAtTheWindow, 1f, "...and her shape is gone from behind her nets as she steps away (a step, and its fade)");
    }

    // Her body faces the way the street front's window looks out (GraceAtHome.StreetAhead from WindowSpotOnTheStreet, in the street
    // frame: the house is turned as the street is, so the way is the same in both); within 10° counts. And how far that is off
    // straight out (toward her door's side: about 32°), for the report.
    bool FacesTheStreet(out float off, out float fromStraightOut)
    {
        off = 180f;
        fromStraightOut = 0f;
        if (grace.Body == null) return false;
        Vector3 spot = WS(GraceAtHome.WindowSpotOnTheStreet.x, GraceAtHome.WindowSpotOnTheStreet.y);
        Vector3 toTheRoad = Flat(WS(GraceAtHome.StreetAhead.x, GraceAtHome.StreetAhead.y) - spot).normalized;
        Vector3 outward = Flat(WS(GraceAtHome.WindowSpotOnTheStreet.x, GraceAtHome.WindowSpotOnTheStreet.y + 1f) - spot).normalized;
        off = Vector3.Angle(Flat(grace.Body.forward), toTheRoad);
        fromStraightOut = Vector3.Angle(Flat(grace.Body.forward), outward);
        return off < 10f;
    }

    // On her way to bed, in the order she switches them (her lamps as she steps from room to room, GraceAtHome's WayLamps): the TV off
    // as she gets up, her standard lamp off as she leaves the front room and the hall light on as she steps into her hall, the landing
    // light on and the hall light off as she reaches her stairs, her bedside lamp on and the landing light off as she steps into her bedroom.
    // Her hall switch works both hall pendants (16 Nov, the lead's call on QA's M5: the hall is drawn lit where her eyes count it
    // lit): the hall light and the back hall light go on and off together.
    const string BackHallLightName = "the back hall light";

    bool Together(Moment? a, Moment? b) => a.HasValue && b.HasValue && Mathf.Abs(a.Value.time - b.Value.time) < .05f;

    void CheckBedtimeLamps(int from)
    {
        Moment? tvOff = First("off: " + GraceAtHome.TvName, from), standardOff = First("off: " + GraceAtHome.StandardLampName, from),
                hallOn = First("on: " + GraceAtHome.HallLightName, from), landingOn = First("on: " + GraceAtHome.LandingLightName, from),
                hallOff = First("off: " + GraceAtHome.HallLightName, from), bedsideOn = First("on: " + GraceAtHome.BedsideLampName, from),
                landingOff = First("off: " + GraceAtHome.LandingLightName, from),
                backHallOn = First("on: " + BackHallLightName, from), backHallOff = First("off: " + BackHallLightName, from);
        bool all = tvOff.HasValue && standardOff.HasValue && hallOn.HasValue && landingOn.HasValue && hallOff.HasValue && bedsideOn.HasValue && landingOff.HasValue;
        bool order = all && tvOff.Value.time <= standardOff.Value.time + .01f && Mathf.Abs(standardOff.Value.time - hallOn.Value.time) < .05f
                     && hallOn.Value.time < landingOn.Value.time && Mathf.Abs(landingOn.Value.time - hallOff.Value.time) < .05f
                     && landingOn.Value.time < bedsideOn.Value.time && Mathf.Abs(bedsideOn.Value.time - landingOff.Value.time) < .05f
                     && Together(hallOn, backHallOn) && Together(hallOff, backHallOff);
        bool rooms = all && hallOn.Value.room == NightThings.Cold.Hall && (landingOn.Value.room == NightThings.Cold.Hall || landingOn.Value.room == NightThings.Cold.Stairs)
                     && bedsideOn.Value.room == NightThings.Cold.Bedroom;
        Check(order && rooms, "on her way to bed her lamps went, in order: " + Lamps(from, "into bed") +
                              " (expected: the TV off as she got up; her standard lamp off and the hall light on as she stepped into her hall; the landing light on " +
                              "and the hall light off at her stairs; her bedside lamp on and the landing light off as she stepped into her bedroom; the back hall " +
                              "light with the hall light each time, one switch)");
    }

    // Down for her water and back: her bedside lamp on as she sits up, the landing light on as she comes out of her door, the hall
    // light on as she starts down her stairs, the kitchen light as she steps into the kitchen; back up, each off behind her (the kitchen
    // light as she leaves it, the hall light at her stairs, the landing light as she steps into her bedroom), her bedside lamp left on.
    void CheckWaterLamps(int from)
    {
        Moment? bedsideOn = First("on: " + GraceAtHome.BedsideLampName, from), landingOn = First("on: " + GraceAtHome.LandingLightName, from),
                hallOn = First("on: " + GraceAtHome.HallLightName, from), kitchenOn = First("on: " + GraceAtHome.KitchenLightName, from),
                kitchenOff = First("off: " + GraceAtHome.KitchenLightName, from), hallOff = First("off: " + GraceAtHome.HallLightName, from),
                landingOff = First("off: " + GraceAtHome.LandingLightName, from),
                backHallOn = First("on: " + BackHallLightName, from), backHallOff = First("off: " + BackHallLightName, from);
        bool all = bedsideOn.HasValue && landingOn.HasValue && hallOn.HasValue && kitchenOn.HasValue && kitchenOff.HasValue && hallOff.HasValue && landingOff.HasValue;
        bool order = all && bedsideOn.Value.time < landingOn.Value.time && landingOn.Value.time < hallOn.Value.time && hallOn.Value.time < kitchenOn.Value.time
                     && kitchenOn.Value.time < kitchenOff.Value.time && kitchenOff.Value.time < hallOff.Value.time && hallOff.Value.time < landingOff.Value.time
                     && Together(hallOn, backHallOn) && Together(hallOff, backHallOff);
        bool rooms = all && kitchenOn.Value.room == NightThings.Cold.Kitchen && kitchenOff.Value.room != NightThings.Cold.Kitchen && landingOff.Value.room == NightThings.Cold.Bedroom;
        Check(order && rooms && house.LampOn(GraceAtHome.BedsideLampName), "down for her water and back her lamps went, in order: " + Lamps(from, "into bed") +
              " (expected: her bedside lamp on; the landing light; the hall light at her stairs; the kitchen light into the kitchen; the kitchen light off leaving it, " +
              "the hall light off at her stairs, the landing light off into her bedroom; her bedside lamp still on; the back hall light with the hall light)");
    }

    // Her lamps by the plan's names: these on, every other off (the plan's thirteen; those she never touches stay off), and the
    // rooms they light (GraceHouse.RoomLit: her eyes' 7 m lit, 3 m dark, per room and storey). The TV's lamp is her TV.
    void CheckLamps(string when, params string[] on)
    {
        var want = new HashSet<string>(on);
        var wrong = new List<string>();
        foreach (var l in GraceHomePlan.Lamps)
        {
            bool now = house.LampOn(l.name);
            if (now != want.Contains(l.name)) wrong.Add($"{l.name} {(now ? "ON" : "off")}");
        }
        bool tv = grace.TvOn == want.Contains(GraceAtHome.TvName);
        Check(wrong.Count == 0 && tv, $"{when}: her lamps on: {LampsOn()}; the rooms lit: {RoomsLit()}" +
                                      (wrong.Count > 0 || !tv ? $" (NOT as her night has them: {string.Join(", ", wrong)}{(tv ? "" : $"; the TV {(grace.TvOn ? "on" : "off")}")})" : ""));
    }

    string LampsOn()
    {
        var list = GraceHomePlan.Lamps.Where(l => house.LampOn(l.name)).Select(l => l.name).ToList();
        return list.Count == 0 ? "none" : string.Join(", ", list);
    }

    string RoomsLit()
    {
        var list = GraceHomePlan.Rooms.Select(r => (r.storey, r.name)).Distinct().Where(r => house.RoomLit(r.storey, r.name))
            .Select(r => r.name + (r.storey == 1 ? " (upstairs)" : "")).ToList();
        return list.Count == 0 ? "none" : string.Join(", ", list);
    }

    // A line of hers on screen now: up and not faded, the barks' canvas showing, and where it is (for the report).
    void CheckBarkDrawn(string what)
    {
        Barks.Shown shown = default;
        bool up = grace.Speaker != null && Barks.TryGetShown(grace.Speaker, out shown);
        Check(up && shown.alpha > .5f && !Barks.Hidden,
            $"{what} is on screen (\"{shown.text}\": alpha {shown.alpha:0.00}, its band at {shown.band.center.x:0}, {shown.band.center.y:0} px" +
            $"{(shown.clamped ? ", clamped to the screen's edge" : "")}; barks hidden: {Barks.Hidden}; lines up: {Barks.Showing})");
    }

    // ================================================================== her house from the street (playtest 4)

    // Her house's own lights outside her walls (Fixit Fidget > Playtest 4 > Night > 1; on her street front, taken by her new house as it
    // wakes): the porch light all night; her front window's light on the pavement with her standard lamp; her bedroom's with her
    // bedside lamp. None of them is one of her lamps (what she sees by is unchanged).
    void CheckOutside(string when, bool porch, bool front, bool bedroom)
    {
        if (grace.porchLight == null || grace.frontSpill == null || grace.bedroomSpill == null)
        {
            Check(false, $"{when}: her porch light and her windows' light on the pavement are in the scene (run Fixit Fidget > Playtest 4 > " +
                         "Night > 1 - Her window and her porch light (scene), and save)");
            return;
        }
        Check(grace.porchLight.enabled == porch && grace.frontSpill.enabled == front && grace.bedroomSpill.enabled == bedroom,
            $"{when}, from the street: {grace.Outside()}");
        Light[] hers = { grace.standardLamp, grace.bedsideLamp, grace.landingLight, grace.kitchenLight, grace.tvLight };
        Check(Array.IndexOf(hers, grace.porchLight) < 0 && Array.IndexOf(hers, grace.frontSpill) < 0 && Array.IndexOf(hers, grace.bedroomSpill) < 0,
            "none of them is one of her lamps: she sees Ace by her own lamps only (7 m lit, 3 m dark)");
    }

    // Her house as the street sees it, photographed twice: from the night's overhead camera at the player's own framing (Ace on the
    // road in front of her house, so it's never between the camera and Ace and never turns see-through), and in first person from
    // there, looking at her front. Then Ace and the camera go back as they were.
    IEnumerator HerHouseFromTheStreet(string letter, string what)
    {
        Vector3 outward = house.door.Outward;
        Vector3 road = Ground(house.door.DoorwayPoint + outward * 7.5f + Vector3.Cross(Vector3.up, outward) * 1.2f);
        Vector3 back = view.AceFeet;
        bool wasInside = house.InCell(back);
        Vector3 angle = view.OverheadAngle;
        PutAce(road);
        yield return Frames(2);
        Vector3 home = view.OverheadHome;
        view.OrbitTo(home.x, home.y, home.z);
        yield return Seconds(1.2f);   // the camera catches up with Ace
        Note($"her house ({what}), from the overhead at the player's framing (turn {home.x:0}°, tilt {home.y:0}°, {home.z:0} m), Ace on the road " +
             $"{Flat(road - house.door.DoorwayPoint).magnitude:0.0} m out from her door; {grace.Outside()}; her nets {NetsGlow()}");
        string look = letter == "a" ? "lit" : letter == "b" ? "bedroom-lit" : "dark";
        yield return Photo($"16{letter}-her-house-from-the-overhead-{look}");
        yield return FirstPersonPhoto($"17{letter}-her-house-from-the-street-first-person-{look}", house.door.DoorwayPoint + Vector3.up * 2.4f);
        PutAce(back);
        yield return Frames(2);
        if (!wasInside) view.OrbitTo(angle.x, angle.y, angle.z);
        yield return Seconds(.6f);
    }

    // N5 (playtest 4; the first-hour playtester, Night 1 11:24 PM: "[E] Let yourself in" at her step with Barnaby in hand while
    // the note said to bring him back): on her stoop the way in is offered; with something in Ace's hand it isn't; once the
    // hand is empty, it is again. Playtest 1 Nov (observe-B #7; his answer a8, "keep the rule, and say why at the door"): and her
    // door says why. Walking up to it while she's up: "Her lights are still on." (the way in still offered); walking up to it with
    // Barnaby in hand: "Hands full: Barnaby goes to the man first." Her street door is as it was: the street side of her new house.
    IEnumerator TheWayInWhileCarrying()
    {
        Vector3 outward = house.door.Outward;
        Vector3 stoop = Ground(house.door.DoorwayPoint + outward * 1.0f);
        // The pavement a few steps out from her door, beyond her stoop: where Ace walks up to it from.
        Vector3 street = Ground(house.door.DoorwayPoint + outward * 2.6f);
        PutAce(street);
        yield return Seconds(.4f);
        int linesBefore = house.DoorLines;
        yield return Walk(new List<Vector3> { stoop }, .2f, $"up to her door from the pavement while she's up ({grace.Doing}; her lamps on: {LampsOn()})");
        yield return Until(() => house.DoorLines > linesBefore && house.DoorLine == GraceHouse.LightsOnLine, 2f,
            $"her door says \"{GraceHouse.LightsOnLine}\" (it said \"{house.DoorLine}\")");
        Check(house.ResidentUp && grace.Home && !grace.Asleep, $"...because she is up ({grace.Doing})");
        yield return Until(() => NightCycle.NoteShowing == GraceHouse.LightsOnLine, 8f, "...a note on screen");
        yield return Until(() => house.AceOnStoop && house.DoorPromptShown && interactor.CurrentPrompt == house.DoorPrompt, 3f,
            $"on her stoop, empty-handed, the way in is still offered: the door still opens (\"{interactor.CurrentPrompt}\")");
        yield return Photo("00a-her-lights-are-still-on");
        NightCarry carry = NightCarry.Ensure();
        NightTrophy gnome = FindObjectsByType<NightTrophy>(FindObjectsInactive.Include).FirstOrDefault(t => t.thingId == NightThings.GraceGnome);
        GameObject prop = gnome != null && gnome.visual != null ? gnome.visual : null;
        GameObject stand = null;
        if (prop == null)
        {
            stand = GameObject.CreatePrimitive(PrimitiveType.Cube);
            stand.name = "Something to carry (the check's)";
            stand.transform.localScale = Vector3.one * .25f;
            stand.SetActive(false);
            prop = stand;
        }
        int linesAtTaking = house.DoorLines;
        Check(carry != null && carry.Hold(prop, NightThings.GraceGnome) != null && carry.Holding, "Barnaby in Ace's hand, on her stoop (as on Night 1, after the deal)");
        yield return Seconds(.3f);
        Check(!house.DoorPromptShown && interactor.CurrentPrompt != house.DoorPrompt,
            $"with Barnaby in hand her step doesn't offer the way in: the errand's way wins (the prompt: \"{interactor.CurrentPrompt}\")");
        Check(house.DoorLines == linesAtTaking, $"taking him on her stoop, her door says nothing (it said \"{house.DoorLine}\")");
        yield return Photo("00-barnaby-in-hand-at-her-door-no-way-in");
        NightThing gnomeThing = NightThings.GnomeOfGrace;
        string gnomeName = saves.Notebook != null && saves.Notebook.Knows(gnomeThing.id) ? gnomeThing.name : gnomeThing.unknownName;
        string handsFull = LodgerStory.Door(LodgerStory.FindFavour(NightThings.GraceGnome), gnomeName);
        PutAce(street);
        yield return Seconds(.4f);
        linesBefore = house.DoorLines;
        yield return Walk(new List<Vector3> { stoop }, .2f, "back up to her door with Barnaby in hand");
        yield return Until(() => house.DoorLines > linesBefore && house.DoorLine == handsFull, 2f,
            $"her door says \"{handsFull}\" (it said \"{house.DoorLine}\")");
        Check(handsFull.StartsWith("Hands full: ", StringComparison.Ordinal) && handsFull.EndsWith(" goes to the man first.", StringComparison.Ordinal)
              && !house.DoorPromptShown,
            "...the favour's own words, and still no way in while he's in hand (his answer a8: keep the rule, say why)");
        yield return Until(() => NightCycle.NoteShowing == handsFull, 10f, "...a note on screen (after any note already up)");
        yield return Photo("00b-hands-full-at-her-door");
        if (carry != null) carry.Drop();
        if (stand != null) Destroy(stand);
        yield return Until(() => house.DoorPromptShown && interactor.CurrentPrompt == house.DoorPrompt, 3f, "his hand empty, the way in is offered again");
        PutAce(away);
        yield return Seconds(.4f);
    }

    // ================================================================== her eyes and ears

    IEnumerator HerEyesAndEars()
    {
        NightThing cups = NightThings.CupsOfGrace;
        NightTrophy trophy = FindObjectsByType<NightTrophy>(FindObjectsInactive.Include).FirstOrDefault(t => t.thingId == cups.id);
        // Round 4 (7 Nov 2026; his n7 pick a, "the thing is not in plain sight"): at nightfall her good cups go into her kitchen's wall
        // cupboard (in her new house the middle one past the cooker: GraceHouse.CupsShelf), and their box off her worktop.
        Vector3 cupsAt = trophy != null ? house.Plan(trophy.transform.position) : Vector3.zero;
        Check(trophy != null && !trophy.Taken && house.GoodCupsPutAway && Vector3.Distance(cupsAt, house.CupsShelf) < .05f,
            $"her cups are put away for the night: her kitchen's wall cupboard (plan {P(cupsAt)}; its shelf {P(house.CupsShelf)}); " +
            (house.BoxPutAway ? "the box off her worktop" : "no box stands on her new kitchen's worktop to put away"));

        // ---- 11:09, in her armchair with the TV: the clock waits while Ace tries her ears and her cover ----
        Jump(23.15f);
        yield return Seconds(.6f);
        night.ClockHeld = true;
        Check(grace.Seated && grace.WatchingTv, $"{Clock()}: in her armchair, the TV on ({grace.Doing})");
        movement.ScriptedSneak = true;
        int noticesBefore = grace.Notices;
        yield return InThroughHerDoor("sneaking, while she watches TV");
        Check(grace.Notices == noticesBefore && grace.Mark < .05f && grace.WatchingTv,
            $"in through her street door and her front door, sneaking: she hasn't noticed ({grace.Doing}; her mark {grace.Mark:0.00})");

        // ---- the noise rings (playtest 4): sneaking against walking, behind her chair; nothing on the street but her stoop ----
        yield return TheRings();

        // ---- her cover (playtest 3 session 5): the sofa ----
        yield return HerCover(false);
        night.ClockHeld = false;

        // ---- 11:49, at her kettle: the rustle of her cups beside her; her eyes ----
        yield return AtHerKettle(trophy);

        // ---- asleep: her creaky board and tread; her bedroom doors ----
        yield return AsleepUpstairs();

        // ---- 12:50, on her way to bed: her stoop calm, her hall light at the street, QA's strip at the foot of her stairs ----
        yield return HerWayToBed();
    }

    // The veteran: "nothing on screen says how loud or how lit Ace is". Inside her walls while she's home, each sound Ace makes is a ring
    // on the floor at the radius it carries (NoiseRings); nowhere else (her stoop is calm: QA's M1). Sneaking behind her armchair along
    // her bay: rings of a metre, and she hears nothing; walking back: a walk's rings (6 m since QA's M4) reaching her chair, "Hm?", and
    // she looks round, but he's behind her (her head turns at most 72° in her armchair): not seen.
    IEnumerator TheRings()
    {
        NoiseRings rings = night.Rings;
        Check(rings != null, "the night draws noise rings (NightWalk: NoiseRings)");
        if (rings == null) yield break;
        bool feet = saves.Night.Knows(LodgerStory.Feet);
        float sneakR = LodgerStory.StepReach(NightNoise.SneakRadius, feet), walkR = LodgerStory.StepReach(NightNoise.WalkRadius, feet);
        int notices = grace.Notices, sneaks = rings.ShownByKind[(int)NoiseKind.SneakStep], walks = rings.ShownByKind[(int)NoiseKind.Step];
        movement.ScriptedSneak = true;
        PutAce(Cell(BayWest));
        yield return Seconds(.8f);
        Note($"behind her armchair along her bay: plan {P(BayWest)} to {P(BayEast)}, {Vector3.Distance(Cell(BayWest), Ear()):0.0} to {Vector3.Distance(Cell(BayEast), Ear()):0.0} m from her ear");
        yield return Walk(new List<Vector3> { Cell(BayEast) }, .25f, "sneaking behind her armchair along her bay",
            shootWhen: () => rings.Up > 0 && rings.LastKind == NoiseKind.SneakStep, shoot: "18a-rings-sneaking-behind-her");
        int sneaksNow = rings.ShownByKind[(int)NoiseKind.SneakStep] - sneaks;
        Check(sneaksNow > 0 && rings.ShownByKind[(int)NoiseKind.Step] == walks && Mathf.Approximately(rings.LastRadius, sneakR),
            $"sneaking, each step a ring of {sneakR:0.0} m on her floor ({sneaksNow} drawn)");
        Check(grace.Notices == notices && grace.Mark < .05f && grace.WatchingTv, $"...that never reaches her: she hears nothing (her mark {grace.Mark:0.00}; {grace.Doing})");

        // Walking back the same way: a walk's rings, reaching her chair.
        movement.ScriptedSneak = false;
        yield return Until(() => movement.CapsuleHeight > 1.95f, 2f, "Ace stands up");
        yield return Walk(new List<Vector3> { Cell(BayMiddle) }, .2f, $"walking back a metre the same way (at {movement.WalkSpeed:0.0} m/s)",
            shootWhen: () => rings.Up > 0 && rings.LastKind == NoiseKind.Step, shoot: "18b-rings-walking-behind-her");
        int walksNow = rings.ShownByKind[(int)NoiseKind.Step] - walks;
        Check(walksNow > 0 && Mathf.Approximately(rings.LastRadius, walkR),
            $"walking, rings of {walkR:0.0} m, {walkR / Mathf.Max(.01f, sneakR):0.#} times a sneak's ({walksNow} drawn, at most one every {NoiseRings.StepEvery:0.00} s)");
        yield return Until(() => grace.Notices > notices && grace.LastHeard == NoiseKind.Step, 1.5f, $"...reaching her chair: she hears Ace walk (\"Hm?\"; {grace.Doing})");
        bool seen = false;
        float watch = Time.realtimeSinceStartup + 1.5f;
        while (Time.realtimeSinceStartup < watch) { seen |= grace.SeesAce; yield return null; }
        Check(!seen && grace.Catches == 0, $"...she looks round, but he's behind her: she doesn't see him (her mark {grace.Mark:0.00})");

        // Out on her pavement nobody hears a thing, so nothing is drawn; up her steps to her door, the same: her stoop is calm, as in
        // her old house (16 Nov, the lead's call on QA's M1: a step on her stoop or doorstep isn't heard across her front door).
        PutAce(pavement);
        yield return Seconds(.8f);
        int shown = rings.Shown, notHeard = rings.NotHeard;
        Vector3 along = -Vector3.Cross(Vector3.up, house.door.Outward);
        yield return Walk(new List<Vector3> { pavement + along * 2.5f, pavement }, .4f, "walking along her pavement and back");
        Check(rings.Shown == shown && rings.NotHeard > notHeard,
            $"on her pavement, walking: no ring ({rings.NotHeard - notHeard} step(s) nobody could hear); the street stays calm");
        shown = rings.Shown;
        notHeard = rings.NotHeard;
        int heard = grace.SoundsHeard;
        // Up her steps to her door and back a pace: more than a stride of her stoop, so a step of Ace's lands there wherever his
        // strides fall.
        Vector3 doorstep = Ground(house.door.DoorwayPoint + house.door.Outward * .5f);
        yield return Walk(new List<Vector3> { doorstep, Ground(house.door.DoorwayPoint + house.door.Outward * 1.2f) }, .2f, "up her steps to her door, and back a pace");
        Check(rings.Shown == shown && rings.NotHeard > notHeard && grace.SoundsHeard == heard && !grace.Listens(doorstep),
            $"up her steps to her door and back, walking: her stoop is calm, as in her old house: no ring, nobody hears ({rings.NotHeard - notHeard} step(s) " +
            $"nobody could hear; heard {grace.SoundsHeard - heard})");
        yield return Until(() => grace.Now == GraceAtHome.Mood.Calm && grace.Mark < .3f, 20f, $"she settles ({grace.Doing})");
        yield return Until(() => grace.Seated && grace.WatchingTv, 20f, "back to her TV");
        Note(rings.Describe());
    }

    // At her kettle (11:49; the clock waits): taking her cups at the cupboard beside her rustles (3 m): she hears it, "Hm?". Then her
    // eyes: a step at the kitchen's way into her dining room turns her to face it; then Ace standing in her lit kitchen 2.9 m off (seen:
    // lit, 7 m), through the doorway in her dark dining room 4.1 m off (not seen: dark, 3 m), the same with the dining room lit (seen,
    // through the doorway), in her lit dining room behind the kitchen's wall (not seen), and in her lit bath upstairs above the kitchen
    // (not seen: the floor). The dining room's light and the bath's are the house's own lamps, switched by the lab for those trials (she
    // never lights them at night) and off again after; everything else is as her night has it.
    IEnumerator AtHerKettle(NightTrophy trophy)
    {
        PutAce(away);
        float tea = At(GraceNight.Act.Tea);
        Jump(tea - .033f);
        yield return Until(() => grace.At == GraceNight.Points.KettleName && !grace.Walking && !grace.Seated && grace.Body != null, 25f, $"{Clock(tea)}: at her kettle");
        if (!lastWait) yield break;
        night.ClockHeld = true;
        yield return Seconds(.6f);
        // ---- the rustle ----
        movement.ScriptedSneak = true;
        int notices = grace.Notices, heard = grace.SoundsHeard;
        PutAce(Cell(AtHerCupboard));
        yield return Until(() => movement.CapsuleHeight < 1.05f && capsule.isGrounded, 2f, "Ace at her cupboard, crouched, a step and a half beside her");
        yield return Seconds(.8f);
        Check(grace.Notices == notices && grace.Mark < .05f,
            $"beside her at her cupboard ({Flat(Cell(AtHerCupboard) - grace.Body.position).magnitude:0.00} m: out of her view, beyond arm's length {GraceAtHome.ArmsLength:0.0} m), sneaking: she hasn't noticed ({grace.Doing})");
        yield return Until(() => interactor.CurrentPrompt.StartsWith("Take ", StringComparison.Ordinal), 3f, $"the cups are offered (\"{interactor.CurrentPrompt}\")");
        // He steps out of her sight before any sound is made: round her kitchen's wall into her dark dining room, crouched and
        // still (DiningPost, the post her kettle's photos are taken from; the house view stays on, so the photo below shows her
        // kitchen). Two sounds a step and a half beside her in her lit kitchen and she turns and sees him there (the play run of
        // 16 Nov: caught in under a second, her eyes doing their job, and the night over). So her ears are tried with the lab's
        // own noises and nobody at the cupboard, and the take comes after, below.
        int catchesBefore = grace.Catches;
        PutAce(Cell(DiningPost));
        yield return Seconds(.6f);
        // QA's m3 (the lead's call: a noise is upstairs only above Up - 0.5): a step at her cupboard, then a rustle where the cups
        // are, in the wall cupboard 1.9 m up, on her ground floor. Her mark to a half: she comes to look on her kitchen floor
        // (never up in her box room), gets there and is calm again (QA's B1), the clock never jumped meanwhile.
        Vector3 shelfNoise = trophy != null ? trophy.transform.position + Vector3.up * .1f : W(house.CupsShelf);
        float toHer = Vector3.Distance(shelfNoise, Ear());
        int searches = grace.Searches;
        NightNoise.Make(Cell(AtHerCupboard), NoiseKind.Step);
        yield return Until(() => grace.Notices > notices && grace.Now != GraceAtHome.Mood.Calm, 1.5f, $"a step at her cupboard ({NightNoise.WalkRadius:0} m a walk carries): \"Hm?\"");
        Check(Barks.TryGetShown(grace.Speaker, out Barks.Shown said) && said.text.Length > 0, $"she says it (\"{(said.text ?? "")}\")");
        yield return Seconds(.3f);
        CheckBarkDrawn("her \"Hm?\"");
        yield return Seconds(.5f);
        heard = grace.SoundsHeard;
        NightNoise.Make(shelfNoise, NoiseKind.Rustle);
        yield return Until(() => grace.SoundsHeard > heard, 1f, $"a rustle in her cupboard, and she hears it ({NightNoise.RustleRadius:0} m: her ear is {toHer:0.0} m from its shelf)");
        Check(grace.LastHeard == NoiseKind.Rustle && grace.Mark >= GraceNight.SearchFrom - .01f, $"the rustle on top of the step: her mark to a half ({grace.Mark:0.00})");
        NoiseRings rings = night.Rings;
        if (rings != null && rings.ShownByKind[(int)NoiseKind.Rustle] > 0)
        {
            float reach = Vector3.Distance(rings.LastCentre, Ear());
            Check(rings.LastKind == NoiseKind.Rustle && Mathf.Approximately(rings.LastRadius, NightNoise.RustleRadius) && reach <= NightNoise.RustleRadius + .3f,
                $"the rustle drawn as a ring of {rings.LastRadius:0.0} m, reaching her at her kettle ({reach:0.0} m from it to about her ear): the ring is why she heard");
        }
        else Check(false, $"the rustle is drawn as a ring (playtest 4: {(rings != null ? rings.Describe() : "no rings tonight")})");
        yield return Photo("07-the-rustle-hm");
        yield return Until(() => grace.Searches > searches, 4f, $"she comes to look ({grace.Doing})");
        float lookedFrom = Time.time;
        Vector3 from = grace.SearchedFromPoint;
        Check(!float.IsNaN(from.z) && from.z < GraceHomePlan.Up - .5f && GraceHouse.RoomAt(0, from.x, from.y) == "Kitchen",
            $"she means to look from her kitchen floor, plan {P(from)} (the rustle was {(trophy != null ? house.Plan(trophy.transform.position).z : 0f):0.00} m up, on her ground floor: QA's m3)");
        yield return Until(() => grace.Now == GraceAtHome.Mood.Calm, 15f, $"nobody there: she's calm again ({grace.Doing})");
        Note($"calm again {Time.time - lookedFrom:0.0} s after she set off to look");
        yield return Until(() => grace.Mark < .05f, 10f, $"her mark gone ({grace.Mark:0.00})");
        yield return Until(() => grace.At == GraceNight.Points.KettleName && !grace.Walking, 20f, $"back at her kettle ({grace.Doing})");
        Check(grace.Catches == catchesBefore && grace.Now == GraceAtHome.Mood.Calm,
            $"...and Ace round the wall in her dark dining room (plan {P(DiningPost)}) was never seen ({grace.Doing})");

        // ---- the take, as a player gets away with it: crouched beside her, E, and out of her sight before she has turned ----
        movement.ScriptedSneak = true;
        PutAce(Cell(AtHerCupboard));
        yield return Until(() => movement.CapsuleHeight < 1.05f && capsule.isGrounded, 2f, "Ace back at her cupboard, crouched");
        yield return Until(() => interactor.CurrentPrompt.StartsWith("Take ", StringComparison.Ordinal), 3f, $"the cups are offered (\"{interactor.CurrentPrompt}\")");
        heard = grace.SoundsHeard;
        Press();
        yield return Until(() => grace.SoundsHeard > heard, 1f, $"taking them rustles, and she hears it ({NightNoise.RustleRadius:0} m: her ear is {toHer:0.0} m from her cupboard's shelf)");
        PutAce(away);   // gone before she has turned to the sound
        Check(trophy != null && trophy.Taken, "the cups are Ace's (on the shelf, in the ledger)");
        yield return Until(() => grace.Now == GraceAtHome.Mood.Calm && grace.Mark < .05f, 15f, $"one sound and nobody there when she looks: she settles ({grace.Doing})");
        Check(grace.Catches == catchesBefore, "...and never saw who took them");
        yield return Until(() => grace.At == GraceNight.Points.KettleName && !grace.Walking, 20f, $"at her kettle still ({grace.Doing})");
        movement.ScriptedSneak = false;

        // ---- her eyes ----
        NightNoise.Make(Cell(ByTheKitchenDoorway), NoiseKind.Step);
        notices = grace.Notices;
        yield return Until(() => grace.Notices > notices, 1f, $"a step at the kitchen's way into her dining room ({Vector3.Distance(Cell(ByTheKitchenDoorway), Ear()):0.0} m from her ear): \"Hm?\", she turns to face it");
        yield return Until(() => grace.Now == GraceAtHome.Mood.Calm && grace.Mark < .05f, 12f, $"nobody there: she settles, facing it ({grace.Doing})");
        float facing = Facing(Cell(ThroughTheDoorway));
        Note($"she faces {facing:0}° off the way through the kitchen's doorway into her dining room");
        yield return SeenAt("standing in her lit kitchen by its way into the dining room", Cell(InTheKitchen), true, "08a-eyes-lit-kitchen-seen");
        yield return SeenAt("standing in her dark dining room, through the kitchen's doorway", Cell(ThroughTheDoorway), false, "08b-eyes-dark-dining-room-not-seen");
        SwitchLamp("the dining room light", true);
        yield return SeenAt("standing in her dining room, through the kitchen's doorway, the dining room lit", Cell(ThroughTheDoorway), true, "08c-eyes-through-the-doorway-lit-seen");
        yield return SeenAt("standing in her lit dining room behind the kitchen's wall", Cell(DiningPost), false, "08d-eyes-behind-the-wall-not-seen");
        SwitchLamp("the dining room light", false);
        SwitchLamp("the bath light", true);
        yield return SeenAt("standing in her lit bath upstairs, above her kitchen", Cell(new Vector2(InTheBathAbove.x, InTheBathAbove.y), 1), false, "08e-eyes-through-the-floor-not-seen");
        SwitchLamp("the bath light", false);
        PutAce(away);
        night.ClockHeld = false;
        yield return Seconds(.5f);
    }

    // Ace at a place while she stands as she is: seen or not within a second and a half (three of her looks), as her eyes' rule says
    // (the light where he is by room and storey, 7 m lit and 3 m dark, her view, nothing solid between); seen, he's put away at once
    // so her mark never passes a third.
    IEnumerator SeenAt(string what, Vector3 at, bool shouldSee, string photo)
    {
        int notices = grace.Notices, catches = grace.Catches;
        PutAce(at);
        yield return Until(() => movement.CapsuleHeight > 1.95f && capsule.isGrounded, 2f, "Ace standing there");
        Vector3 head = at + Vector3.up * (PlayerMovement.StandingHeight - .2f);
        string lit = LitThere(at);
        float distance = Vector3.Distance(grace.EyeNow, head), off = Facing(at);
        // Her eyes look twice a second, and SeesAce is what the last look found: only a look taken since Ace stood here answers
        // (16 Nov 2026: read at once, the look before, at Ace in her lit kitchen, called the next three places seen in one frame).
        // Three looks of hers, then; a moment more allowed for the first to come round.
        int lookedBefore = grace.Looks;
        bool seen = false;
        float watch = Time.realtimeSinceStartup + 2.2f;
        while (Time.realtimeSinceStartup < watch && !seen && grace.Looks < lookedBefore + 3)
        {
            seen = grace.Looks > lookedBefore && grace.SeesAce;
            if (!seen) yield return null;
        }
        if (!seen && grace.Looks > lookedBefore) seen = grace.SeesAce;
        int looksTaken = grace.Looks - lookedBefore;
        // Seen, he's put out of her house at once (her mark fills while she sees him: a photo frame could fill it); unseen, the photo
        // shows him where he stood.
        if (seen) PutAce(away);
        else if (photo != null) yield return Photo(photo);
        Check(seen == shouldSee && grace.Catches == catches,
            $"{what} (plan {P(house.Plan(at))}; {distance:0.0} m from her eye, {off:0}° off her front, {lit}): {(seen ? "SEEN" : "not seen")} " +
            $"(her rule: {(shouldSee ? "seen" : "not seen")}; {looksTaken} look(s) of hers since he stood there; her mark {grace.Mark:0.00}" +
            $"{(seen ? "; no photo: he was moved out at once" : "")})");
        if (!seen) Check(looksTaken >= 2, $"...her eyes looked at least twice while he stood there ({looksTaken} look(s))");
        if (!seen) PutAce(away);
        yield return Until(() => grace.Now == GraceAtHome.Mood.Calm && grace.Mark < .05f, 12f, $"she settles ({grace.Doing})");
        if (grace.Notices > notices) Note($"(\"Hm?\" {grace.Notices - notices} time(s) meanwhile)");
    }

    // How a point of her house is lit for her eyes: its room on its storey (GraceHouse.RoomLit); and where the picture parts from that
    // (GraceHouse.LitAt, at chest height: a lamp of the room on, the place out of its reach), said so.
    string LitThere(Vector3 world)
    {
        Vector3 p = house.Plan(world);
        int storey = p.z > GraceHomePlan.Up - .5f ? 1 : 0;
        string room = GraceHouse.RoomAt(storey, p.x, p.y);
        bool lit = room.Length > 0 && house.RoomLit(storey, room);
        bool drawn = lit && house.LitAt(storey, room, world + Vector3.up * 1.2f);
        return $"her {room}{(storey == 1 ? " upstairs" : "")} {(lit ? drawn ? "lit" : "lit (dim in the picture there: past her lamp's reach)" : "dark")}";
    }

    void SwitchLamp(string name, bool on)
    {
        bool ok = house.SetLamp(name, on);
        if (on && ok && !lampsSwitchedByTheLab.Contains(name)) lampsSwitchedByTheLab.Add(name);
        if (!on) lampsSwitchedByTheLab.Remove(name);
        Note($"(the lab switches {name} {(on ? "on" : "off")}{(ok ? "" : ": NO SUCH LAMP")}: a trial of her eyes; she never lights it at night)");
    }

    // Asleep (1:35; the clock waits): her creaky board outside her landing door (3.16 m from her pillow) sneaking: a soft creak (2.5 m),
    // and she sleeps on; her creaky tread on her first flight sneaking (5.42 m from her pillow): it creaks a little, she sleeps on (at a
    // walk his own steps there would wake her: a walk carries 6 m); walking on her landing she wakes (his step 3.2 m from her pillow, or
    // the board's creak, whichever comes first), her lamp on, "Hello?", and 20 s later asleep again; her bedroom doors eased open
    // sneaking (she sleeps on), and opened at a walk (the creak, 2.5 m from her pillow, wakes her).
    IEnumerator AsleepUpstairs()
    {
        PutAce(away);
        Jump(Asleep);
        yield return Seconds(.6f);
        night.ClockHeld = true;
        Check(grace.Asleep && grace.DoorsShut, $"{Clock(Asleep)}: asleep, both her bedroom doors shut ({grace.Doing})");
        int wakes = grace.Wakes, creaks = grace.Creaks;
        Vector3 pillow = W(V(GraceNight.Points.Pillow));
        // Sneaking over the board and back.
        movement.ScriptedSneak = true;
        PutAce(Cell(LandingSouth, 1));
        yield return Until(() => movement.CapsuleHeight < 1.05f && capsule.isGrounded, 2f, "Ace crouched on her landing");
        yield return Walk(new List<Vector3> { Cell(LandingNorth, 1), Cell(LandingSouth, 1) }, .2f, "sneaking along her landing over the creaky board outside her door, and back");
        yield return Seconds(1f);
        Check(grace.Creaks > creaks && grace.Wakes == wakes && grace.Asleep,
            $"sneaking, the board creaks only a little ({GraceNight.SoftCreakCarries:0.0} m; it's {Vector3.Distance(W(V(GraceNight.Points.CreakyBoard)), pillow):0.00} m from her pillow): she sleeps on ({grace.Creaks - creaks} creak(s))");
        // The tread, below her, still sneaking.
        creaks = grace.Creaks;
        PutAce(Cell(StairFootHall));
        yield return Until(() => movement.CapsuleHeight < 1.05f && capsule.isGrounded, 2f, "Ace crouched at the foot of her stairs");
        yield return Walk(new List<Vector3> { W(UpTheFlight.x, UpTheFlight.y, UpTheFlightZ), Cell(StairFootHall) }, .3f,
            "up her first flight over the creaky tread and back down, sneaking");
        yield return Seconds(1f);
        float footFromPillow = Vector3.Distance(W(V(GraceNight.Points.StairFoot)), pillow);
        Check(grace.Creaks > creaks && grace.Wakes == wakes && grace.Asleep,
            $"sneaking, the tread creaks only a little ({grace.Creaks - creaks} time(s); {GraceNight.SoftCreakCarries:0.0} m, and it's " +
            $"{Vector3.Distance(W(V(GraceNight.Points.CreakyTread)), pillow):0.00} m from her pillow): she sleeps on (at a walk his own steps there would wake her: the foot of her " +
            $"stairs is {footFromPillow:0.0} m from her pillow, and a walk carries {NightNoise.WalkRadius:0} m)");
        // Walking on her landing.
        movement.ScriptedSneak = false;
        creaks = grace.Creaks;
        PutAce(Cell(LandingSouth, 1));
        yield return Seconds(.8f);
        yield return Walk(new List<Vector3> { Cell(LandingNorth, 1) }, .2f, "walking along her landing to her door", giveUp: () => grace.Wakes > wakes);
        yield return Until(() => grace.Wakes > wakes && grace.Now == GraceAtHome.Mood.Woken, 2f, "walking on her landing wakes her");
        Check((grace.WokeTo == NoiseKind.Step || grace.WokeTo == NoiseKind.CreakyStair) && house.LampOn(GraceAtHome.BedsideLampName),
            $"...woken by {(grace.WokeTo == NoiseKind.Step ? $"his step (a walk carries {NightNoise.WalkRadius:0} m; her landing by her door is 3.2 m from her pillow)" : "the board's creak (5 m)")}: her lamp on");
        Check(Barks.Showing > 0, "she says \"Hello?\"");
        yield return Seconds(.4f);
        CheckBarkDrawn("her \"Hello?\" from her pillow");
        yield return Photo("10-walking-on-her-landing-wakes-her");
        Check(grace.Catches == 0 && !grace.SeesAce, "her doors shut: she doesn't see Ace on her landing from her bed");
        PutAce(away);
        yield return Until(() => grace.Asleep && !house.LampOn(GraceAtHome.BedsideLampName), 26f, $"{GraceNight.WakeSeconds:0} s later, nobody seen, her lamp goes off again");
        Check(grace.Catches == 0, "she never saw Ace");

        // ---- her bedroom doors ----
        Jump(Asleep + .02f);
        yield return Seconds(.4f);
        movement.ScriptedSneak = true;   // sneaking, E eases them open
        PutAce(Cell(AtHerLandingDoor, 1));
        yield return Seconds(.8f);
        yield return Until(() => interactor.CurrentPrompt == "Open the doors", 2f, $"on her landing at her door, shut: \"Open the doors\" (\"{interactor.CurrentPrompt}\")");
        int quiet = grace.QuietOpens, creaky = grace.CreakyOpens;
        wakes = grace.Wakes;
        Press();
        yield return Until(() => grace.DoorsOpen, 4f, "sneaking, Ace eases her door open");
        Check(grace.QuietOpens == quiet + 1 && grace.Wakes == wakes && grace.Asleep, "quietly: she sleeps on");
        yield return Photo("11-her-door-eased-open");
        Jump(Asleep + .04f);
        yield return Seconds(.5f);
        Check(grace.DoorsShut && grace.Asleep, "(the clock moved on: her doors shut again, she's asleep)");
        movement.ScriptedSneak = false;
        yield return Seconds(.5f);
        yield return Until(() => interactor.CurrentPrompt == "Open the doors", 2f, "at a walk, \"Open the doors\" again");
        Press();
        yield return Until(() => grace.CreakyOpens > creaky, 1f, "at a walk her door swings open at once, and creaks");
        yield return Until(() => grace.Wakes > wakes, 1f, $"the creak wakes her ({Vector3.Distance(W(V(GraceNight.Points.LandingDoor)), pillow):0.0} m from her pillow; a door carries {GraceNight.CreakCarries:0} m)");
        Check(grace.WokeTo == NoiseKind.Door, $"woken by her door ({grace.WokeTo})");
        yield return Until(() => grace.DoorsOpen, 1.5f, "her door open");
        PutAce(away);   // out of her sight before she has a proper look
        yield return Seconds(.5f);
        Check(grace.Catches == 0, $"Ace gone before she saw enough (her mark {grace.Mark:0.00})");
        night.ClockHeld = false;
        yield return Until(() => grace.Now != GraceAtHome.Mood.Woken, 26f, $"she settles ({grace.Doing})");
    }

    // On her way to bed (12:50), Ace outside. (1) His walk up and down her steps while she crosses her hall isn't heard (16 Nov, the lead's
    // call on QA's M1: her stoop is calm, as in her old house). (2) While she's up her house is never dark from the street (the same
    // call): in her hall her hall light shows faintly on her nets. (3) On her first flight, two steps at the foot of her stairs, by the
    // strip of floor QA's B1 names (Ace noticed at (0.43, 11.43): she means to look from about (0.99, 10.86)): she comes to look, gets
    // there, looks round, is calm again within a stated time, and goes on up to bed. The clock is never jumped between her "Hm?" and her
    // calm again.
    IEnumerator HerWayToBed()
    {
        PutAce(away);
        float bed = At(GraceNight.Act.Bed);
        Jump(bed - .03f);
        yield return Seconds(.3f);
        Vector3 up = Ground(house.door.DoorwayPoint + house.door.Outward * .5f), down = Ground(house.door.DoorwayPoint + house.door.Outward * 1.3f);
        PutAce(down);
        movement.ScriptedSneak = false;
        Check(!grace.Listens(up) && !grace.Listens(down), "her stoop and her doorstep are calm: nothing there is hers to hear (QA's M1, the lead's call)");
        yield return Until(() => grace.Walking && grace.Step == GraceNight.Act.Bed, 6f, $"{Clock(bed)}: she gets up to go to bed");
        int heard = grace.SoundsHeard, notices = grace.Notices;
        bool toward = true, inHerHall = false, lightInHall = false;
        string glowThen = "";
        bool OnHerStairsYet()
        {
            if (HerRoom() == NightThings.Cold.Hall)
            {
                inHerHall = true;
                if (StreetShowsLight()) { lightInHall = true; glowThen = NetsGlow(); }
            }
            return grace.Feet.z > .3f || grace.InBed;
        }
        float stop = Time.realtimeSinceStartup + 25f;
        while (Time.realtimeSinceStartup < stop && !OnHerStairsYet())
        {
            yield return Walk(new List<Vector3> { toward ? up : down }, .15f, toward ? "up her steps to her door" : "back down a pace", giveUp: OnHerStairsYet);
            toward = !toward;
        }
        movement.ScriptedInput = Vector2.zero;
        Check(inHerHall && grace.SoundsHeard == heard && grace.Notices == notices,
            $"walking up and down her steps while she crossed her hall: not heard (heard {grace.SoundsHeard - heard}, \"Hm?\" {grace.Notices - notices}; she was in her hall: {inHerHall})");
        Check(lightInHall, $"while she crossed her hall her house showed light from the street (her hall light on her nets: {(glowThen.Length > 0 ? glowThen : NetsGlow())}; QA's M1, m2)");

        // ---- QA's B1: the strip at the foot of her stairs ----
        PutAce(away);
        yield return Until(() => grace.Feet.z > .3f && grace.Feet.z < 1.4f, 6f, $"she's on her first flight ({grace.Doing})");
        if (!lastWait) yield break;
        yield return SheComesToLook(new Vector3(.43f, 11.43f, 0f), new Vector2(.99f, 10.86f), "at the foot of her stairs, by the strip of floor QA's B1 names", 12f);
        yield return Until(() => grace.InBed, 60f, $"then, nobody there, on up to bed ({grace.Doing})");
    }

    // Two steps at a place of her house, 0.8 s apart (her ears count sounds 0.6 s apart: a third, then a half): "Hm?", then she comes to
    // look (GraceAtHome.StartSearch). QA's B1: she must get there and be calm again, every time; the lab waits for it, never jumping the
    // clock meanwhile. Where she means to look from is reported against QA's probe (qaFrom); where her walk ended, against that point (the
    // lead's fix: a walk with no route left ends where she stands); and she is calm again within calmWithin seconds of the second step.
    IEnumerator SheComesToLook(Vector3 noisePlan, Vector2? qaFrom, string what, float calmWithin, Action eachFrame = null)
    {
        int notices = grace.Notices, searches = grace.Searches;
        Vector3 at = W(noisePlan);
        NightNoise.Make(at, NoiseKind.Step);
        yield return Until(() => grace.Notices > notices, 1.5f, $"a step {what} (plan {P(noisePlan)}, {Vector3.Distance(at, Ear()):0.0} m from her ear): \"Hm?\"");
        yield return Seconds(.8f);
        NightNoise.Make(at, NoiseKind.Step);
        float second = Time.time;
        yield return Until(() => grace.Searches > searches, 4f, $"a second step there: she comes to look (her mark {grace.Mark:0.00}; {grace.Doing})");
        if (!lastWait) yield break;
        Vector3 from = grace.SearchedFromPoint;
        Note($"she means to look from plan {P(from)}" + (qaFrom.HasValue ? $" (QA's probe: {P(qaFrom.Value)}, {new Vector2(from.x - qaFrom.Value.x, from.y - qaFrom.Value.y).magnitude:0.00} m from it)" : ""));
        Vector3 stood = grace.Feet;
        float until = Time.realtimeSinceStartup + calmWithin + 10f;
        while (Time.realtimeSinceStartup < until && grace.Now == GraceAtHome.Mood.Searching)
        {
            if (!grace.Walking) stood = grace.Feet;
            eachFrame?.Invoke();
            yield return null;
        }
        float calmAfter = Time.time - second;
        Check(grace.Now == GraceAtHome.Mood.Calm && calmAfter <= calmWithin,
            $"...she got there, looked round and was calm again {calmAfter:0.0} s after the second step (within {calmWithin:0} s: her walk, a turn, her look round " +
            $"of {GraceNight.SearchSeconds:0} s); her walk ended at plan {P(stood)}, {Flat(W(stood) - W(from)).magnitude:0.00} m from where she meant to look ({grace.Doing})");
    }

    // The street shows light: her front window's curtains, her nets (faintly is enough: her hall and kitchen lamps since the lead's call
    // on QA's M1), or a bedroom bay.
    bool StreetShowsLight() => grace.FrontWindowGlows || house.StreetNets != null && house.StreetNetsGlow.maxColorComponent > .005f || Bays() > 0;

    // ================================================================== her cover (playtest 3 session 5, 9 Oct 2026)

    // The plan's cover pieces (GraceHomePlan.Furniture, kind "cover": 0.9 to 1 m, they hide a crouched Ace): the sofa, the sideboard, the
    // island, the bedroom armchair, her bureau, the boxes. The sofa from her armchair (11:09, the TV on, the clock waiting): its back is
    // cover. Ace crouched hugging it: a step there, "Hm?", her head turns to look right at the place, and she doesn't see him; standing
    // there she does; two steps there and she comes to look from a point that sees the place (SearchedFromPoint), round the sofa's end,
    // and sees him from there along a line that clears the sofa. The house view: the sofa fades while it stands between the camera and Ace.
    const string SofaName = "the sofa";
    static readonly Vector2 BehindTheSofa = new Vector2(3.3f, 11.5f), SouthOfTheSofa = new Vector2(4.2f, 9.9f);

    IEnumerator HerCover(bool alone)
    {
        var cover = GraceHomePlan.Furniture.Where(f => f.kind == "cover").ToList();
        Check(cover.Count > 0 && cover.Any(f => f.name == SofaName), "her plan's cover pieces: " + string.Join(", ", cover.Select(f => $"{f.name} ({f.height:0.00} m{(f.storey == 1 ? ", upstairs" : "")})")));
        var sofa = cover.FirstOrDefault(f => f.name == SofaName);
        Check(house.furniture.Any(p => p != null && p.name == SofaName), $"her sofa is one of her furniture that fades in the house view ({house.furniture.Length} pieces listed)");
        Note("woken in bed she has no cover piece between her pillow and the floor she sees (the bedroom armchair stands in its corner by the walls): " +
             "the old trial behind the boxes at her bed's foot is not in her new house");
        if (alone)
        {
            Jump(23.15f);
            yield return Seconds(.6f);
            night.ClockHeld = true;
            movement.ScriptedSneak = true;
            yield return InThroughHerDoor("sneaking, while she watches TV");
        }
        Check(grace.Seated && grace.WatchingTv, $"{Clock()}: in her armchair, the TV on ({grace.Doing})");

        // ---- no place offers to hide Ace ----
        movement.ScriptedSneak = true;
        PutAce(Cell(BesideHerStairs));
        yield return Seconds(.5f);
        Check(!interactor.CurrentPrompt.StartsWith("Hide", StringComparison.Ordinal),
            $"in her hall beside her stairs nothing offers to hide Ace (her new house has no cupboard under them; the prompt: \"{interactor.CurrentPrompt}\")");

        // ---- crouched behind the sofa: she looks right at the place and doesn't see Ace ----
        PutAce(Cell(BehindTheSofa));
        yield return Until(() => movement.CapsuleHeight < 1.05f && capsule.isGrounded, 2f, "Ace crouched behind her sofa's back");
        Vector3 at = house.Plan(view.AceFeet);
        Note($"Ace's capsule {movement.CapsuleHeight:0.00} m tall, at plan {P(at)}; the sofa {sofa.x0:0.00}-{sofa.x1:0.00} x {sofa.y0:0.00}-{sofa.y1:0.00}, {sofa.height:0.00} m tall");
        grace.AceSightPoints(out Vector3 head, out Vector3 chest);
        float feet = view.AceFeet.y;
        Check(Mathf.Abs(head.y - feet - .80f) < .03f && Mathf.Abs(chest.y - feet - .55f) < .03f,
            $"her eyes aim at Ace's capsule: its head {head.y - feet:0.00} m and its chest {chest.y - feet:0.00} m up (crouched: 0.80 and 0.55)");
        int notices = grace.Notices;
        NightNoise.Make(view.AceFeet, NoiseKind.Step);
        yield return Until(() => grace.Notices > notices && grace.Now == GraceAtHome.Mood.Looking, 1f, "a step behind the sofa: \"Hm?\", and she looks round at it");
        bool seenCrouched = false, photographed = false;
        float peak = 0f;
        float until = Time.realtimeSinceStartup + 1.8f;
        while (Time.realtimeSinceStartup < until)
        {
            if (grace.SeesAce) seenCrouched = true;
            peak = Mathf.Max(peak, grace.Mark);
            if (!photographed && Time.realtimeSinceStartup > until - 1f)
            {
                photographed = true;
                Note($"the place is {FacingLook(view.AceFeet):0}° off where she looks (her head turned: at most 72° from her body seated; she sees ±{GraceNight.Cone * .5f:0}°)");
                yield return Photo("08-cover-crouched-behind-her-sofa");
            }
            yield return null;
        }
        Check(!seenCrouched && peak < GraceNight.Third + .05f,
            $"she looks right at the place from her armchair and doesn't see Ace crouched behind the sofa (her mark at most {peak:0.00}: the step's third, nothing seen)");

        // ---- standing up there, she sees Ace over it ----
        yield return Until(() => grace.Now == GraceAtHome.Mood.Calm, 8f, $"she settles ({grace.Doing})");
        movement.ScriptedSneak = false;
        yield return Until(() => movement.CapsuleHeight > 1.95f, 2f, "Ace stands up behind the sofa");
        NightNoise.Make(view.AceFeet, NoiseKind.Step);
        bool seen = false;
        until = Time.realtimeSinceStartup + 2.5f;
        while (Time.realtimeSinceStartup < until && !seen)
        {
            if (grace.SeesAce) seen = true;
            else yield return null;
        }
        float markSeen = grace.Mark;
        if (seen) yield return Photo("09-cover-standing-she-sees-ace");
        PutAce(away);
        Check(seen && grace.Catches == 0, $"standing there, she sees Ace over the sofa (her mark {markSeen:0.00})");
        yield return Until(() => grace.Now == GraceAtHome.Mood.Calm && grace.Mark < .3f, 30f, $"Ace gone, she settles ({grace.Doing})");
        yield return Until(() => grace.Seated && grace.At == GraceNight.Points.ArmchairName, 30f, $"back in her armchair ({grace.Doing})");

        // ---- two steps behind the sofa: she comes to look, round its end, and sees Ace from there ----
        movement.ScriptedSneak = true;
        PutAce(Cell(BehindTheSofa));
        yield return Until(() => movement.CapsuleHeight < 1.05f && capsule.isGrounded, 2f, "Ace crouched behind the sofa again");
        int searches = grace.Searches;
        Vector3 place = view.AceFeet;
        NightNoise.Make(place, NoiseKind.Step);
        yield return Seconds(.8f);
        NightNoise.Make(place, NoiseKind.Step);
        yield return Until(() => grace.Searches > searches, 4f, $"two steps there: she comes to look (her mark {grace.Mark:0.00}; {grace.Doing})");
        Vector3 from = grace.SearchedFromPoint;
        bool seesFromThere = !float.IsNaN(from.x) && grace.LineClear(W(from.x, from.y, from.z + 1.6f), W(at.x, at.y, at.z + .8f));
        Check(!float.IsNaN(from.x) && Flat(W(from) - place).magnitude <= 3.6f && seesFromThere,
            $"she means to look from plan {P(from)} ({Flat(W(from) - place).magnitude:0.0} m from the place): a standing eye there sees a crouched head at the place (her rays: {(seesFromThere ? "clear" : "BLOCKED")})");
        bool sawRound = false;
        Vector3 sawFrom = Vector3.zero, eyePlan = Vector3.zero, aimPlan = Vector3.zero;
        until = Time.realtimeSinceStartup + 25f;
        while (Time.realtimeSinceStartup < until && grace.Now == GraceAtHome.Mood.Searching && !sawRound)
        {
            if (grace.SeesAce)
            {
                sawRound = true;
                sawFrom = grace.Feet;
                eyePlan = house.Plan(grace.SawFromEye);
                aimPlan = house.Plan(grace.SawPoint);
            }
            else yield return null;
        }
        if (sawRound) yield return Photo("09b-cover-she-comes-round-the-sofa");
        PutAce(away);
        // The line she saw Ace along (her eye as it was, in front of her head; the point on Ace she saw him by) against the sofa as
        // drawn, its footprint from the floor to its top: past its end, or over it, never into it.
        float clear = Clearance(eyePlan, eyePlan.z, new Vector2(aimPlan.x, aimPlan.y), aimPlan.z, sofa.x0, sofa.y0, sofa.x1, sofa.y1, sofa.height);
        bool roundIt = sawRound && clear >= 0f;
        string by = aimPlan.z > .7f ? "head" : "chest";
        Check(sawRound && roundIt && grace.Catches == 0,
            $"walking round, she sees Ace behind the sofa from plan ({sawFrom.x:0.00}, {sawFrom.y:0.00}) (her eye at ({eyePlan.x:0.00}, " +
            $"{eyePlan.y:0.00}), {eyePlan.z:0.00} m up; Ace's {by}, {aimPlan.z:0.00} m up): " +
            $"{(sawRound ? roundIt ? $"the sofa not between them (the line clears it by {clear * 100f:0.0} cm)" : $"THROUGH the sofa ({-clear * 100f:0.0} cm into it)" : "never")}");
        yield return Until(() => grace.Now == GraceAtHome.Mood.Calm && grace.Mark < .3f, 30f, $"Ace gone, she settles ({grace.Doing})");
        yield return Until(() => grace.Seated && grace.At == GraceNight.Points.ArmchairName, 30f, $"back in her armchair ({grace.Doing})");

        // ---- the house view: the sofa fades while it stands between the camera and Ace ----
        movement.ScriptedSneak = true;
        PutAce(Cell(BehindTheSofa));
        yield return Until(() => house.Viewing && movement.CapsuleHeight < 1.05f, 3f, "Ace in her house, crouched behind her sofa");
        // The house view turned to look across the sofa at him from her TV's side (west, along the plan's -x), as the player can orbit.
        Vector3 west = Flat(W(0f, 0f) - W(1f, 0f));
        Vector3 angle = view.OverheadAngle;
        view.OrbitTo(Mathf.Atan2(west.x, west.z) * Mathf.Rad2Deg, house.housePitch, house.houseDistance);
        yield return Until(() => house.Faded(SofaName), 3f, "the house view turned to look across the sofa at him: it fades between the camera and Ace");
        Note($"{house.FurnitureFaded} piece(s) of her furniture faded now");
        yield return Seconds(.5f);
        yield return Photo("09c-cover-the-sofa-fades-for-the-camera");
        PutAce(Cell(SouthOfTheSofa));
        yield return Until(() => !house.Faded(SofaName), 3f, "past its south end Ace is in plain view from there: the sofa comes back");
        view.OrbitTo(angle.x, angle.y, angle.z);
        PutAce(away);
        movement.ScriptedSneak = false;
        if (alone) night.ClockHeld = false;
        yield return Seconds(.5f);
    }

    // How close a line (plan metres, from fromUp metres up to toUp) comes to a piece as drawn: its footprint from the floor to its top.
    // Positive: it clears the piece by that much, past its end or over it; negative: it goes that deep into it (the lesser of how far
    // under its top and how far inside its footprint).
    static float Clearance(Vector3 from, float fromUp, Vector2 to, float toUp, float x0, float y0, float x1, float y1, float top)
    {
        float least = float.MaxValue;
        for (int i = 0; i <= 400; i++)
        {
            float t = i / 400f;
            float x = from.x + (to.x - from.x) * t, y = from.y + (to.y - from.y) * t, up = fromUp + (toUp - fromUp) * t;
            float dx = Mathf.Max(Mathf.Max(x0 - x, 0f), x - x1), dy = Mathf.Max(Mathf.Max(y0 - y, 0f), y - y1);
            float flat = Mathf.Sqrt(dx * dx + dy * dy), over = Mathf.Max(0f, up - top);
            float c = flat > 0f || up >= top
                ? Mathf.Sqrt(flat * flat + over * over)
                : -Mathf.Min(top - up, Mathf.Min(Mathf.Min(x - x0, x1 - x), Mathf.Min(y - y0, y1 - y)));
            least = Mathf.Min(least, c);
        }
        return least;
    }

    // How far (degrees, flat) a point is off the way her body faces; and off where her eyes look now (her head turned to what she noticed).
    float Facing(Vector3 point)
    {
        if (grace.Body == null) return -1f;
        Vector3 d = Flat(point - grace.Body.position);
        return d.sqrMagnitude < 1e-6f ? 0f : Vector3.Angle(Flat(grace.Body.forward), d);
    }

    float FacingLook(Vector3 point)
    {
        if (grace.Body == null) return -1f;
        Vector3 d = Flat(point - grace.EyeNow);
        Vector3 look = grace.Seated ? Flat(point - grace.Body.position) : Flat(grace.Body.forward);
        // Seated, her head turns toward what she noticed, at most 72° from her body: the look is her body's way turned that far.
        if (grace.Seated)
        {
            float turn = Mathf.Clamp(Vector3.SignedAngle(Flat(grace.Body.forward), look, Vector3.up), -72f, 72f);
            look = Quaternion.AngleAxis(turn, Vector3.up) * Flat(grace.Body.forward);
        }
        return d.sqrMagnitude < 1e-6f ? 0f : Vector3.Angle(look, d);
    }

    // ================================================================== caught

    // 11:09, in her armchair with the TV: Ace walks in from her hall, behind the sofa and round to the front of her armchair in her
    // lamplight. She hears his steps (a walk carries 6 m), looks round and sees him: "Ace?! What on earth—", "Caught.", the card says
    // she heard him and found him in her front room, still up; the night ends, the cups go back to her cupboard, the morning is cold.
    IEnumerator Caught(int day)
    {
        NightThing cups = NightThings.CupsOfGrace;
        NightTrophy trophy = FindObjectsByType<NightTrophy>(FindObjectsInactive.Include).FirstOrDefault(t => t.thingId == cups.id);
        NightLedger ledger = saves.Night;
        Check(ledger.HasTrophy(cups.id) && trophy != null && trophy.Taken, "before: Ace has her cups (taken earlier tonight, at her kettle)");
        PutAce(away);
        Jump(23.15f);
        yield return Seconds(.6f);
        Check(grace.Seated && grace.WatchingTv, $"{Clock()}: in her chair, the TV on ({grace.Doing})");
        movement.ScriptedSneak = false;
        PutAce(Cell(HallByTheFrontRoom));
        yield return Seconds(.6f);
        Check(grace.Now == GraceAtHome.Mood.Calm && grace.WatchingTv && grace.Mark < .05f,
            $"in her hall across from her front room's doorway (dark, behind her): she hasn't noticed ({grace.Doing}; her mark {grace.Mark:0.00})");
        int heardBefore = grace.SoundsHeard, noticedBefore = grace.Notices;
        float from = Time.realtimeSinceStartup, hmAt = -1f, caughtAt = -1f;
        bool Watch()
        {
            if (hmAt < 0f && grace.Notices > noticedBefore) hmAt = Time.realtimeSinceStartup;
            if (caughtAt < 0f && grace.Catches > 0) caughtAt = Time.realtimeSinceStartup;
            return grace.Catches > 0;
        }
        yield return Walk(IntoHerFrontRoom.Select(p => Cell(p)).ToList(), .3f, "walking into her front room, behind the sofa and round to the front of her armchair, in her lamplight",
            giveUp: Watch);
        yield return Until(Watch, 4f, "she hears Ace's steps, looks round and sees him: her mark fills");
        Note($"caught {Time.realtimeSinceStartup - from:0.0} s after Ace set off from her hall; she heard {grace.SoundsHeard - heardBefore} step(s) " +
             $"and looked round {grace.Notices - noticedBefore} time(s) first");
        if (hmAt > 0f && caughtAt > 0f) Note($"from her \"Hm?\" to \"Caught.\": {caughtAt - hmAt:0.00} s (Ace walking, close, in her lamplight)");
        Check(Barks.TryGetShown(grace.Speaker, out Barks.Shown said) && said.text.StartsWith("Ace?!", StringComparison.Ordinal), $"\"{(said.text ?? "")}\"");
        yield return Photo("12-caught-what-on-earth");
        yield return Until(() => NightCycle.Instance != null && NightCycle.Instance.LastEnding == "caught" && Caption() == "Caught.", 4f,
            $"the screen goes dark on \"Caught.\" (\"{Caption()}\")");
        string room = grace.CaughtRoom;
        Check(NightCycle.Instance.LastCaughtStillUp && room == NightThings.Cold.FrontRoom
              && NightCycle.Instance.CaughtWords == NightCycle.CaughtLine(NightCycle.WhereSeen(room), true, grace.CaughtHeard)
              && NightCycle.Instance.CaughtWords.StartsWith(grace.CaughtHeard ? "Grace heard Ace and found him" : "Grace was still up", StringComparison.Ordinal),
            $"...and says why: \"{NightCycle.Instance.CaughtWords}\" ({(grace.CaughtHeard ? "she heard him first" : "she saw him")}, {NightCycle.WhereSeen(room)})");
        Check(grace.CaughtHeard, "...she heard his steps before she saw him (walking, in her lamplight)");
        TheCardShowsWhatSheSaw(NightCycle.WhereSeen(room), false);
        yield return Seconds(.3f);
        yield return Photo("13-the-caught-card");
        yield return Until(() => NightCycle.Instance.CardWaiting, 2f, "the card holds, waiting for a press");
        yield return Seconds(1.5f);
        Check(NightCycle.Instance.CardWaiting && Caption() == "Caught.", "...and is still up a moment later (nobody pressed)");
        if (DayClock.Instance != null) DayClock.Instance.LabCloseQuietly();
        NightCycle.Instance.GoOn();
        yield return Until(() => !night.Active, 6f, "and the night ends there");
        Check(!ledger.HasTrophy(cups.id) && trophy.visual != null && trophy.visual.activeSelf && !saves.Notebook.Knows(cups.id + ".taken")
              && Vector3.Distance(house.Plan(trophy.transform.position), house.CupsShelf) < .05f,
            "what Ace took tonight went back: off the shelf, back in her cupboard, crossed out of the notebook");
        Check(ledger.HasTrophy(NightThings.GraceGnome), "Barnaby, taken on an earlier night, stays on Ace's shelf");
        yield return Until(() => NightCycle.Instance.Now == NightCycle.Phase.Day && !PlayerMovement.Held, 12f, "the morning: Ace free to move");
        int today = DayClock.Instance != null ? DayClock.Instance.Day : 0;
        Check(today == day + 1, $"the morning is the next day (Day {today} after Night {day})");
        yield return Until(() => HudNamesTheDay(today), 3f, $"the HUD names the day (\"{Weekdays.Label(today)}\", or short: \"{HudWindow.Shorter(Weekdays.Label(today))}\")");
        Note($"the HUD's clock reads \"{HudClock().Replace("\n", " / ")}\"");
        yield return Seconds(.5f);
        yield return Photo("14-the-morning-after-the-hud");
        yield return TheMorningAfter(day, room, false);
    }

    // The morning after a catch (Round 4, 7 Nov 2026; his D13 A): the save keeps who caught Ace, which night and where; today, and only
    // today, her visit is cold. With herVisit, she comes in (her day's featured regular) and her visit is checked: the line that says why
    // first, then her order, nothing more; taking it gets a word.
    IEnumerator TheMorningAfter(int caughtNight, string room, bool herVisit)
    {
        NightLedger ledger = saves.Night;
        int today = DayClock.Instance != null ? DayClock.Instance.Day : 0;
        Check(ledger.ColdWho == GraceCameraEpisode.ProfileId && ledger.ColdNight == caughtNight && ledger.ColdWhere == room
              && ledger.ColdFor(GraceCameraEpisode.ProfileId, today) && !ledger.ColdFor(GraceCameraEpisode.ProfileId, today + 1),
            $"the record: Grace caught Ace on Night {ledger.ColdNight}, {NightCycle.WhereSeen(ledger.ColdWhere)}; today, Day {today}, her visit is cold, and only today");
        SaveData disk = null;
        try { disk = SaveCheckpointStorage.Read(Path.Combine(Application.persistentDataPath, CafeLab.SaveFileName)); }
        catch (Exception e) { Note("could not read the lab save: " + e.Message); }
        Check(disk != null && disk.day == today && disk.night != null && disk.night.coldWho == GraceCameraEpisode.ProfileId && disk.night.coldNight == caughtNight
              && disk.night.coldWhere == room, "...and the morning's save keeps it");
        string why = NightThings.Cold.Why(room);
        Note($"her cold visit opens \"{why}\"; her tip is {NightThings.Cold.Tip:0%} of what it would be");
        if (!herVisit) yield break;
        CustomerBrain her = null;
        yield return Until(() => (her = FindRegular(GraceCameraEpisode.ProfileId)) != null, 60f, $"Grace comes in on Day {today}, her day");
        if (!lastWait || her == null) yield break;
        Check(her.Identity != null && her.Identity.ColdToday, "...and her visit is cold (she caught Ace last night)");
        yield return Until(() => her == null || her.CanHearIntake, 150f, "she reaches the counter");
        if (!lastWait || her == null) yield break;
        ConversationController talk = movement.GetComponent<ConversationController>();
        if (talk == null) { Check(false, "Ace can talk to her (ConversationController)"); yield break; }
        talk.Begin(her);
        yield return null;
        string line = talk.CurrentLine ?? "";
        string[] beats = line.Split('\n');
        Check(beats.Length == 2 && beats[0] == why && beats[1].StartsWith("Just ", StringComparison.Ordinal) && beats[1].Length <= 90,
            $"her first words say why, then her order, nothing more: \"{line.Replace("\n", " / ")}\"");
        yield return Seconds(1f);
        yield return Photo("25-her-cold-day");
        yield return Until(() => talk.RepliesShowing, 15f, "Ace's replies come up");
        if (!lastWait) yield break;
        talk.ChooseReply(0);
        yield return null;
        Check(talk.CurrentLine == NightThings.Cold.Accepted, $"taking it gets a word: \"{talk.CurrentLine}\" (no news, no story)");
        Note($"her tip multiplier today: {her.Identity.TipMultiplier:0.00} (a cold day halves it)");
        yield return Until(() => !talk.InConversation, 15f, "the conversation closes");
    }

    CustomerBrain FindRegular(string id)
    {
        foreach (CustomerBrain brain in FindObjectsByType<CustomerBrain>(FindObjectsInactive.Exclude))
            if (brain != null && brain.Identity != null && brain.Identity.Profile != null && brain.Identity.Profile.PersistentId == id)
                return brain;
        return null;
    }

    // ================================================================== the scare on the way out (Round 4, 7 Nov 2026; 16 Nov, her new house)

    // His a7 ("a real scare now and then: a light switches on, footsteps on the stairs"), his n7 pick a, D13b A and D13 A, on Night 2.
    IEnumerator TheScare(int day)
    {
        NightThing cups = NightThings.CupsOfGrace;
        NightTrophy trophy = FindObjectsByType<NightTrophy>(FindObjectsInactive.Include).FirstOrDefault(t => t.thingId == cups.id);
        NightLedger ledger = saves.Night;
        Check(day == 2 && !grace.Thursday, $"Night {day}, a {Weekdays.Name(day)}: her usual night ({GraceNight.Describe(GraceNight.Usual)})");
        Check(trophy != null && !trophy.Taken && house.GoodCupsPutAway && Vector3.Distance(house.Plan(trophy.transform.position), house.CupsShelf) < .05f,
            "her cups are put away in her kitchen's wall cupboard tonight");
        if (trophy == null) yield break;
        Vector3 scare = V(GraceNight.Points.TheScare);
        Note($"the scare's tread: two treads down her upper flight, plan {P(scare)} (her landing at {GraceHomePlan.Up:0.0} m, the half landing at {GraceHomePlan.HalfLanding.top:0.0} m); " +
             $"NightScare: the creak, her lamp, {NightScare.SitUpSeconds:0.0} s, her door ({GraceNight.OpenForTheScare:0.0} s), the landing light, her hall light at the top of her stairs, " +
             $"\"Hello?\", the lights off {NightScare.LightOffAfter:0.0} s after the creak ({NightScare.LightOffFrom:0}-{NightScare.LightOffBy:0})");

        // ---- D13b: at her kettle, a pace behind her (not noticed), then a pace beside her (noticed at arm's length) ----
        float tea = At(GraceNight.Act.Tea);
        PutAce(away);
        Jump(tea - .033f);
        yield return Until(() => grace.At == GraceNight.Points.KettleName && !grace.Walking && !grace.Seated && grace.Body != null, 25f,
            $"{Clock(tea)}: she's at her kettle, the kitchen light on");
        if (!lastWait) yield break;
        night.ClockHeld = true;   // she stays at her kettle while Ace stands by her
        yield return Seconds(.6f);
        Transform her = grace.Body;
        Vector3 forward = Flat(her.forward).normalized, side = Vector3.Cross(Vector3.up, forward).normalized;
        Vector3 feet = her.position, behind = feet - forward * .6f, beside = feet + side * .6f;
        // The sink's side (her new kitchen's sink is west of her kettle, at the plan's lower x): clear floor along the counter.
        if (house.Plan(feet - side * .6f).x < house.Plan(beside).x) beside = feet - side * .6f;
        movement.ScriptedSneak = true;
        int notices = grace.Notices, arms = grace.ArmsLengthNotices;
        PutAce(behind);
        yield return Seconds(2.5f);
        Check(grace.Notices == notices && grace.ArmsLengthNotices == arms && grace.Mark < .05f,
            $"a pace behind her at her kettle (plan {P(house.Plan(behind))}), sneaking: she doesn't notice (her mark {grace.Mark:0.00}; {grace.Doing})");
        yield return Photo("20-a-pace-behind-her-at-the-kettle");
        float from = Time.realtimeSinceStartup;
        PutAce(beside);
        while (grace.Notices == notices && Time.realtimeSinceStartup - from < 3f) yield return null;
        float took = Time.realtimeSinceStartup - from;
        Check(grace.Notices > notices && grace.ArmsLengthNotices > arms,
            $"a pace beside her (plan {P(house.Plan(beside))}), sneaking, out of her eyes' cone: at arm's length she notices (\"Hm?\" {took:0.0} s after; {grace.ArmsLengthNotices - arms} look(s) at arm's length)");
        yield return Photo("21-a-pace-beside-her-hm");
        PutAce(away);
        night.ClockHeld = false;
        yield return Until(() => grace.Now == GraceAtHome.Mood.Calm && grace.Mark < .05f, 25f, $"Ace gone, she settles ({grace.Doing})");
        Check(grace.Catches == 0, "...never caught");

        // ---- asleep: the cups from her cupboard, and the first scare, held still in her kitchen ----
        Jump(Asleep);
        yield return Seconds(.6f);
        night.ClockHeld = true;   // the scares come on her one night's sleep (her water is at 2:15)
        Check(grace.Asleep && grace.DoorsShut, $"{Clock(Asleep)}: asleep, her doors shut ({grace.Doing})");
        PutAce(Cell(AtHerCupboard));
        yield return Seconds(.6f);
        yield return Until(() => interactor.CurrentPrompt.StartsWith("Take ", StringComparison.Ordinal), 3f, $"at her cupboard the cups are offered (\"{interactor.CurrentPrompt}\")");
        int scaresBefore = ledger.Scares, noticed = grace.Notices, sounds = grace.SoundsHeard;
        Press();
        yield return null;
        yield return null;
        Check(trophy.Taken && scaresBefore == 0 && grace.TookAt > 0f && grace.Asleep, "E took them; she sleeps on (a rustle doesn't wake her), and the scare's clock starts");
        yield return Until(() => grace.ScareOn, NightScare.FirstDelay + 3f, "a moment after the take: a creak upstairs, her lamp on (the first scare)");
        if (!lastWait) yield break;
        Check(grace.ScareTeaching && ledger.Scares == scaresBefore + 1 && house.LampOn(GraceAtHome.BedsideLampName), $"...the first: it teaches; the record counts it ({ledger.Scares})");
        yield return Until(() => NightCycle.NowLine == NightScare.HoldStill, 2f, $"the Now line says \"{NightScare.HoldStill}\"");
        yield return ScarePlays("the first, Ace holding still at her cupboard in her kitchen", false, "22-hold-still-the-landing-light", noticed, sounds);
        Check(NightCycle.NowLine != NightScare.HoldStill, $"the lights off, the Now line moves on (\"{NightCycle.NowLine}\")");
        yield return Photo("23-the-landing-dark-again");

        // ---- later scares (no "Hold still."), Ace standing in her dining room, her front room, then her hall beyond the stair foot ----
        foreach (var (where, place, photo) in new[] { ("in her dining room by its doorway from her hall", DiningByTheHall, "24a-the-scare-ace-in-her-dining-room"),
                                                      ("in her front room by its doorway from her hall", FrontRoomByTheHall, "24b-the-scare-ace-in-her-front-room") })
        {
            yield return Until(() => grace.Asleep && !house.LampOn(GraceAtHome.BedsideLampName) && grace.DoorsShut, 15f, $"asleep again, her lamp off, her doors shut ({grace.Doing})");
            movement.ScriptedSneak = false;
            PutAce(Cell(place));
            yield return Until(() => movement.CapsuleHeight > 1.95f && capsule.isGrounded, 2f, "Ace standing there");
            yield return Seconds(.3f);
            noticed = grace.Notices;
            sounds = grace.SoundsHeard;
            Check(grace.ScareNowForLab(false), $"a scare as on a later night, Ace standing {where} (a lab may start one; once a night otherwise)");
            yield return null;
            Check(grace.ScareOn && !grace.ScareTeaching && NightCycle.NowLine != NightScare.HoldStill, "...and nothing says what to do this time");
            yield return ScarePlays($"Ace standing {where}", false, photo, noticed, sounds);
        }
        // ---- 16 Nov 2026 (FX6, call C; claude/fx6-scare-plan-2026-11-16.md): the scare in first person, as a player in first person
        // meets it, the view held where he looks: crouched at her cupboard facing it ("Hold still.", as on a first night, where he
        // held still at 22), and standing in her dining room by its doorway, facing the tread she stops on (where he stood at 24a).
        // The photos are the call: do the light and her line say it without words? ----
        foreach (var (where, place, photo, teaching, crouched, look, stepsPhoto) in new[] {
                     ("crouched at her cupboard, in first person, facing it", AtHerCupboard, "22b-the-scare-first-person-at-her-cupboard", true, true,
                      trophy.transform.position, "22c-her-steps-first-person-at-her-cupboard"),
                     ("standing in her dining room by its doorway from her hall, in first person, facing her stairs", DiningByTheHall,
                      "24e-the-scare-first-person-toward-her-stairs", false, false, W(scare) + Vector3.up * 1.5f, "24f-her-steps-first-person-toward-her-stairs") })
        {
            yield return Until(() => grace.Asleep && !house.LampOn(GraceAtHome.BedsideLampName) && grace.DoorsShut, 15f, $"asleep again, her lamp off, her doors shut ({grace.Doing})");
            movement.ScriptedSneak = crouched;
            PutAce(Cell(place));
            yield return Until(() => (crouched ? movement.CapsuleHeight < 1.05f : movement.CapsuleHeight > 1.95f) && capsule.isGrounded, 2f,
                $"Ace {(crouched ? "crouched" : "standing")} there");
            yield return Seconds(.3f);
            noticed = grace.Notices;
            sounds = grace.SoundsHeard;
            Check(grace.ScareNowForLab(teaching), $"a scare {(teaching ? "that teaches" : "as on a later night")}, Ace {where}");
            yield return null;
            yield return ScarePlays($"Ace {where}", false, photo, noticed, sounds, look, stepsPhoto);
        }
        // ---- QA's B1 on her stairs: two steps on her landing by the top of her stairs while she stands two treads down (Ace in her dark
        // dining room, the floor between): she comes to look from the top of her stairs, gets there, and is calm again; the scare ends ----
        yield return Until(() => grace.Asleep && !house.LampOn(GraceAtHome.BedsideLampName) && grace.DoorsShut, 15f, $"asleep again ({grace.Doing})");
        movement.ScriptedSneak = false;
        PutAce(Cell(DiningByTheHall));
        yield return Until(() => movement.CapsuleHeight > 1.95f && capsule.isGrounded, 2f, "Ace standing in her dining room");
        yield return Seconds(.3f);
        Check(grace.ScareNowForLab(false), "a scare as on a later night, Ace in her dining room");
        yield return Until(() => grace.At == GraceNight.Points.ScareName && !grace.Walking, 15f, $"she stops two treads down her upper flight ({grace.Doing})");
        yield return Seconds(.4f);
        yield return SheComesToLook(new Vector3(.43f, 4.22f, GraceHomePlan.Up), new Vector2(.43f, 5.02f),
            "on her landing by the top of her stairs, by the strip of floor QA's B1 names", 12f);
        yield return Until(() => !grace.ScareOn && grace.InBed, 30f, $"then the scare ends: her lights off, she's back in bed ({grace.Doing})");

        // ---- QA's M3: a scare that teaches ("Hold still."), and Ace leaves her house instead: the line goes once he's out, while the
        // scare still plays. He creeps out from her front room, four metres of her hall at its street end, out of what she sees from her
        // stairs and too soft to hear. (Walking out from her kitchen is not tried in play: since 16 Nov she hears a walking step on 7.6 m
        // of that way and sees 5.3 m of it through her balusters, so it can end the night; the table below prints what it costs.) ----
        yield return Until(() => grace.Asleep && !house.LampOn(GraceAtHome.BedsideLampName) && grace.DoorsShut, 15f, $"asleep again ({grace.Doing})");
        movement.ScriptedSneak = true;
        PutAce(Cell(FrontRoomByTheHall));
        yield return Until(() => movement.CapsuleHeight < 1.05f && capsule.isGrounded, 2f, "Ace crouched in her front room by its doorway from her hall");
        yield return Seconds(.3f);
        Check(grace.ScareNowForLab(true), "a scare that teaches, as on Ace's first night");
        yield return Until(() => NightCycle.NowLine == NightScare.HoldStill, 2f, $"the Now line says \"{NightScare.HoldStill}\"");
        int heardOut = grace.SoundsHeard, noticedOut = grace.Notices;
        float creepFrom = Time.time;
        yield return Walk(new List<Vector3> { Cell(new Vector2(2.0f, 12.5f)) }, .25f, "creeping out of her front room into her hall instead", giveUp: () => grace.Catches > 0);
        if (grace.Catches == 0) yield return OutThroughHerFrontDoor("sneaking, during the scare");
        Note($"creeping out during the scare: {Time.time - creepFrom:0.0} s from her front room to her stoop; she heard {grace.SoundsHeard - heardOut} step(s), " +
             $"\"Hm?\" {grace.Notices - noticedOut} time(s), caught {grace.Catches}");
        yield return Until(() => NightCycle.NowLine != NightScare.HoldStill, 1.5f, $"\"{NightScare.HoldStill}\" goes from the Now line once Ace is out of her house (QA's M3, the lead's call)");
        Check(grace.ScareOn && grace.Catches == 0 && grace.Notices == noticedOut,
            $"...while the scare still plays (she never knew: heard {grace.SoundsHeard - heardOut}, \"Hm?\" {grace.Notices - noticedOut}): the line went because he left, not because it ended");
        yield return Until(() => !grace.ScareOn && grace.InBed && grace.Now == GraceAtHome.Mood.Calm, 45f, $"she's calm again and back in bed ({grace.Doing})");
        yield return Until(() => grace.Asleep && !house.LampOn(GraceAtHome.BedsideLampName), 15f, $"asleep again ({grace.Doing})");
        movement.ScriptedSneak = true;
        yield return InThroughHerDoor("sneaking, back in for the last scare");
        // Put there still crouched, and only then stood up: the metre from where the blink left him is short enough to count as a
        // step, and a walking one there (5.6 m from her pillow, a walk carries 6 m) woke her before the scare (the play run of 16 Nov).
        PutAce(Cell(HallBeyondTheStairFoot));
        yield return Seconds(.4f);
        movement.ScriptedSneak = false;
        yield return Until(() => movement.CapsuleHeight > 1.95f && capsule.isGrounded, 2f, "Ace standing in her hall beyond the stair foot");
        Check(grace.Asleep && grace.Now == GraceAtHome.Mood.Calm, $"...and she sleeps on (he crept there and stood up: {grace.Doing})");
        yield return Seconds(.3f);
        noticed = grace.Notices;
        sounds = grace.SoundsHeard;
        Check(grace.ScareNowForLab(false), "a scare as on a later night, Ace standing in her hall beyond the stair foot");
        yield return ScarePlays("Ace standing in her hall beyond the stair foot", true, "24c-the-scare-she-sees-ace-in-her-hall", noticed, sounds);
        yield return Until(() => grace.Catches > 0, 8f, "she keeps looking, and catches him there");
        if (!lastWait) yield break;
        string room = grace.CaughtRoom;
        Check(room == NightThings.Cold.Hall && !grace.CaughtHeard, $"...seen, not heard, {NightCycle.WhereSeen(room)}");
        yield return Until(() => NightCycle.Instance != null && NightCycle.Instance.LastEnding == "caught" && Caption() == "Caught.", 4f,
            $"the screen goes dark on \"Caught.\" (\"{Caption()}\")");
        Check(!NightCycle.Instance.LastCaughtStillUp && NightCycle.Instance.CaughtWords == NightCycle.CaughtLine(NightCycle.WhereSeen(room), false, false)
              && NightCycle.Instance.CaughtWords.StartsWith("Grace saw Ace in her hall", StringComparison.Ordinal),
            $"the card says why: \"{NightCycle.Instance.CaughtWords}\"");
        TheCardShowsWhatSheSaw(NightCycle.WhereSeen(room), true);
        yield return Seconds(.3f);
        yield return Photo("24d-the-caught-card-she-saw-you");
        yield return Until(() => NightCycle.Instance.CardWaiting, 2f, "the card holds, waiting for a press");
        night.ClockHeld = false;
        if (DayClock.Instance != null) DayClock.Instance.LabCloseQuietly();   // 7 Nov 2026: the staged night's day closes, so the morning is Day 3, hers
        NightCycle.Instance.GoOn();
        yield return Until(() => !night.Active, 6f, "and the night ends there");
        Check(!ledger.HasTrophy(cups.id) && trophy.visual != null && trophy.visual.activeSelf, "the cups went back to her cupboard");
        yield return Until(() => NightCycle.Instance.Now == NightCycle.Phase.Day && !PlayerMovement.Held, 12f, "the morning: Ace free to move");
        Check(DayClock.Instance != null && DayClock.Instance.Day == day + 1, $"the morning is the next day (Day {(DayClock.Instance != null ? DayClock.Instance.Day : 0)} after Night {day})");
        yield return Seconds(.5f);
        yield return TheMorningAfter(day, room, true);
    }

    // One scare as it plays (NightScare, GraceAtHome.TheScare), from the creak: her landing door, the landing light, along her landing to
    // the top of her stairs where her hall light goes on too, two treads down her upper flight (never lower), "Hello?", and (unless she has
    // caught sight of Ace: seesHim) back up, both lights off together about 10.5 s after the creak, her doors shut, back to bed. What Ace is
    // doing (holding still somewhere) is the caller's; here: whether she saw or heard him.
    IEnumerator ScarePlays(string what, bool seesHim, string photo, int noticed, int sounds, Vector3? firstPersonAt = null, string stepsPhoto = null)
    {
        float creak = grace.ScareStartedAt;
        int from = timeline.Count;
        StartCoroutine(WatchHerSteps(creak));   // 17 Nov 2026 (FX6, call C): her steps as the mark draws them, the whole scare long
        // 16 Nov 2026 (FX6, call C): played in first person, as a player in first person meets it, the view held where he looks.
        bool firstPerson = false;
        if (firstPersonAt.HasValue)
        {
            firstPerson = view.SetFirstPerson(true);
            Check(firstPerson, $"{what}: in first person");
            Vector3 d = firstPersonAt.Value - view.EyePoint;
            view.LookTo(Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, -Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg);
        }
        yield return HeTurnsToTheSound(what, creak);
        yield return Until(() => grace.LandingLitAt > 0f && house.LampOn(GraceAtHome.LandingLightName), 6f, $"{what}: her door, and the landing light switches on");
        yield return Until(() => house.LampOn(GraceAtHome.HallLightName) && house.LampOn(BackHallLightName), 10f,
            "...at the top of her stairs her hall lights go on too (both pendants, one switch: QA's M5)");
        yield return Until(() => grace.Feet.z > .3f && grace.Feet.z < GraceHomePlan.Up - .1f, 8f, $"her steps on her stairs: she comes down ({grace.Doing})");
        float most = 0f, lowest = 9f, saw = -1f, atTread = -1f;
        Vector3 stoodAt = Vector3.zero;
        bool photographed = false, stepsPhotographed = false;
        float giveUp = Time.realtimeSinceStartup + NightScare.LightOffBy + 8f;
        // Seeing him, she may catch sight of him on her way down the two treads (her hall lit from the top of her stairs): the watch
        // goes on until she's at the tread too, or has caught him.
        while (Time.realtimeSinceStartup < giveUp && (seesHim ? (saw < 0f || atTread < 0f || !photographed) && grace.Catches == 0 : grace.LandingDarkAt < creak))
        {
            most = Mathf.Max(most, grace.Mark);
            if (grace.ScareOn && grace.Feet.z > .3f) lowest = Mathf.Min(lowest, grace.Feet.z);
            if (atTread < 0f && grace.At == GraceNight.Points.ScareName) { atTread = Time.time - creak; stoodAt = grace.Feet; }
            if (saw < 0f && grace.SeesAce) saw = Time.time - creak;
            if (!photographed && atTread > 0f && Time.time - creak > atTread + .4f)
            {
                photographed = true;
                HerLineReads(what, firstPerson);   // 16 Nov 2026 (FX6, call A)
                yield return Photo(photo);
                continue;
            }
            // 17 Nov 2026 (FX6, call C): in first person, a frame of her steps as she comes down out of sight (HerSteps).
            if (firstPerson && stepsPhoto != null && !stepsPhotographed && atTread < 0f && HerSteps.Drawn > .8f)
            {
                stepsPhotographed = true;
                yield return Photo(stepsPhoto);
                continue;
            }
            yield return null;
        }
        Vector3 scare = V(GraceNight.Points.TheScare);
        Check(atTread > 0f && Near(stoodAt, GraceNight.Points.TheScare, .1f) && Mathf.Abs(lowest - scare.z) < .03f,
            $"she stops two treads down her upper flight (at plan {P(stoodAt)}; the plan's {P(scare)}), {lowest:0.00} m up at the lowest and never lower " +
            $"(the half landing is {GraceHomePlan.HalfLanding.top:0.00} m up), looking down her stairwell toward her front door");
        // "Hello?" there about 8.1 s after the creak (the Systems lead's figure: her walk from her bed to the top of her stairs at her walk
        // and two treads at her stairs' pace, after sitting up and opening her door); the band ±1.5 s (her turns, her door's swing, a frame).
        Check(atTread > 6.5f && atTread < 9.6f, $"...she reaches it {atTread:0.0} s after the creak (about 8.1 s: sat up {NightScare.SitUpSeconds:0.0} s, her door {GraceNight.OpenForTheScare:0.0} s, " +
                                               $"her landing to her stairs at {grace.walkSpeed:0.00} m/s, two treads at {grace.stairsSpeed:0.00} m/s; ±1.5 s)");
        if (seesHim)
        {
            Check(stepsMost < .01f, $"{what}: from above her steps are never drawn (she is in the picture; the mark at most {stepsMost:0.00})");
            Check(saw > 0f && house.LampOn(GraceAtHome.HallLightName),
                $"with her hall lit she sees Ace in her hall beyond the stair foot ({saw:0.0} s after the creak{(atTread > 0f && saw < atTread ? ", on her way down to the tread" : "")}; " +
                $"{Vector3.Distance(grace.EyeNow, view.AceFeet + Vector3.up * 1.8f):0.0} m from her eye to his head)");
            yield break;
        }
        float lit = grace.LandingDarkAt - creak;
        Moment? hallOff = First("off: " + GraceAtHome.HallLightName, from);
        bool together = hallOff.HasValue && Mathf.Abs(hallOff.Value.time - grace.LandingDarkAt) < .1f;
        Check(grace.LandingDarkAt >= creak && lit >= NightScare.LightOffFrom && lit <= NightScare.LightOffBy && lit <= 11.5f && !house.LampOn(GraceAtHome.LandingLightName)
              && !house.LampOn(GraceAtHome.HallLightName) && !house.LampOn(BackHallLightName) && together,
            $"the landing light and her hall lights go off together {lit:0.0} s after the creak ({NightScare.LightOffFrom:0}-{NightScare.LightOffBy:0}, NightScare's {NightScare.LightOffAfter:0.0}; " +
            "the design's rule: by 11.5 s, or she stops a tread higher), she back up her stairs");
        Check(grace.Notices == noticed && grace.SoundsHeard == sounds && grace.Catches == 0 && most < GraceNight.Third,
            $"{what}: she never saw or heard him, never said \"Hm?\" (her mark at most {most:0.00})");
        // 17 Nov 2026 (FX6, call C): in first person her steps were seen while she walked out of sight, and gone while she spoke;
        // from above, never (she is in the picture).
        if (firstPerson)
            Check(stepsMost > .8f && stepsWhileSpeaking < .05f && (stepsAtEdge || stepsByHerFeet) && (stepsPhoto == null || stepsPhotographed),
                $"{what}: her steps are seen while she walks out of sight (the mark at most {stepsMost:0.00}; " +
                $"{(stepsAtEdge ? "at the screen's edge with its arrow" : "")}{(stepsAtEdge && stepsByHerFeet ? ", and " : "")}{(stepsByHerFeet ? "where her feet are" : "")}), " +
                $"and gone while she speaks (at most {stepsWhileSpeaking:0.00}){(stepsPhotographed ? "; photo " + stepsPhoto : "")}");
        else
            Check(stepsMost < .01f, $"{what}: from above her steps are never drawn (she is in the picture; the mark at most {stepsMost:0.00})");
        // 16 Nov 2026 (FX6, calls A and B): the lights off, his head comes back and the view's aim is back on him.
        AceBody body = view.GetComponent<AceBody>();
        yield return Until(() => (body == null || body.LookWeight < .02f) && view.FrameOffset.magnitude < .05f, 2.5f,
            $"{what}: the lights off, Ace's head comes back and the view's aim is back on him");
        yield return Until(() => !grace.ScareOn && grace.InBed, 15f, "she's back in bed");
        if (firstPerson)
        {
            view.SetFirstPerson(false);
            yield return Seconds(.7f);
        }
    }

    // 17 Nov 2026 (FX6, call C): her steps as the mark drew them through one scare, from the creak until her lights go off (or the
    // scare ends): how bright at most, whether at the screen's edge with its arrow or where her feet were, and how bright while her
    // line was up (it should have gone: nothing said twice).
    float stepsMost, stepsWhileSpeaking;
    bool stepsAtEdge, stepsByHerFeet;

    IEnumerator WatchHerSteps(float creak)
    {
        stepsMost = stepsWhileSpeaking = 0f;
        stepsAtEdge = stepsByHerFeet = false;
        while (grace != null && grace.ScareOn && grace.ScareStartedAt == creak && grace.LandingDarkAt < creak)
        {
            float drawn = HerSteps.Drawn;
            stepsMost = Mathf.Max(stepsMost, drawn);
            if (drawn > .5f)
            {
                if (HerSteps.AtTheEdge) stepsAtEdge = true;
                else stepsByHerFeet = true;
            }
            if (Barks.TryGetShown(grace.Speaker, out Barks.Shown said) && said.alpha > .5f) stepsWhileSpeaking = Mathf.Max(stepsWhileSpeaking, drawn);
            yield return null;
        }
    }

    // 16 Nov 2026 (FX6, call B; claude/fx6-scare-plan-2026-11-16.md): at the creak Ace starts (his shoulders, his chest) and his head
    // turns to the sound, toward her, as far as a neck turns (AceBody.LookToward: 70° either side of where he faces). Asked of the
    // Sidekick body, the one he wears; the stand-in keeps its clips.
    IEnumerator HeTurnsToTheSound(string what, float creak)
    {
        AceBody body = view.GetComponent<AceBody>();
        if (body == null || !body.Worn || !body.WearsSidekick)
        {
            Note($"{what}: Ace's start and his look not checked ({(body == null || !body.Worn ? "no body on" : "the stand-in body")}: the Sidekick body's only)");
            yield break;
        }
        while (Time.time < creak + .45f) yield return null;
        Vector3 toHer = grace.EyeNow - body.HeadPoint;
        Vector3 facing = Quaternion.Euler(0f, body.BodyYaw, 0f) * Vector3.forward;
        float was = Vector3.Angle(facing, toHer), now = Vector3.Angle(body.HeadLooks, toHer);
        Check(Mathf.Abs(body.LastStartAt - creak) < .3f && body.LookWeight > .95f && (now < 30f || now < was - 15f),
            $"{what}: at the creak Ace starts ({body.LastStartAt - creak:0.00} s after it) and his head turns to the sound: it looks {now:0}° from her " +
            $"(his body faces {was:0}° from her; a neck turns 70° at most)");
    }

    // 16 Nov 2026 (FX6, call A): her "Hello?" where it can be read. From above: over her, its tail to her, clear of the clock window,
    // with Ace still in the picture (the view keeps her tread in frame, moving its aim as little as that takes: CafeViewMode.KeepInFrame).
    // In first person: on screen (by her, or at the edge with its arrow toward her), and the view never moved by itself.
    void HerLineReads(string what, bool firstPerson)
    {
        bool shown = Barks.TryGetShown(grace.Speaker, out Barks.Shown said) && said.alpha > .5f;
        var pieces = new List<Rect>();
        HudCorners.TopPieces(pieces);
        bool clearOfHud = shown && !pieces.Any(p => said.band.Overlaps(p));
        AceBody body = view.GetComponent<AceBody>();
        Camera cam = Camera.main;
        Vector3 head = cam != null ? cam.WorldToScreenPoint(body != null && body.Worn ? body.HeadPoint : view.AceFeet + Vector3.up * 1.7f) : Vector3.zero;
        bool aceOn = head.z > 0f && head.x > 0f && head.x < Screen.width && head.y > 0f && head.y < Screen.height;
        string move = $"the aim moved {view.FrameOffset.magnitude:0.00} m for it (wanted {view.FrameWanted:0.00} m)";
        if (firstPerson)
        {
            Check(shown && view.FrameOffset.sqrMagnitude < 1e-4f,
                $"{what}: her \"{(shown ? said.text : "")}\" is on screen ({(!shown ? "not up" : said.clamped ? "at the edge, its arrow toward her" : "by her")}), and the view never moved by itself ({move})");
            return;
        }
        Check(shown && !said.clamped && said.tail && clearOfHud && aceOn,
            $"{what}: from above her \"{(shown ? said.text : "")}\" is over her, its tail to her, clear of the clock window, and Ace is in the picture ({move}; " +
            $"{(shown ? $"clamped {said.clamped}, tail {said.tail}, clear of the HUD {clearOfHud}" : "her line isn't up")}; Ace's head at {(int)head.x}, {(int)head.y})");
    }

    // 16 Nov 2026 (FX6, call D): the card is what she saw: her eye's picture of Ace (CaughtPicture), light enough to read on the dark,
    // the time on its foot, and under it what went back, by its picture. Its photo is the card's own (13, 24d, w06, t06).
    const float PictureLightAtLeast = .03f;

    void TheCardShowsWhatSheSaw(string where, bool tookSomething)
    {
        NightCycle cycle = NightCycle.Instance;
        Texture picture = cycle != null ? cycle.CardPicture : null;
        float light = MeanLight(picture);
        Check(picture != null && light > PictureLightAtLeast,
            $"the card shows what she saw {where}: her eye's picture of Ace ({(picture != null ? $"{picture.width} x {picture.height}, its light {light:0.000}, at least {PictureLightAtLeast:0.00}" : "none: " + (cycle != null ? cycle.CardPictureWhy : "no night cycle"))})");
        Check(cycle != null && cycle.CardPictureFoot.Length > 0 && cycle.CardPictureFoot.StartsWith(cycle.LastCaughtClock, StringComparison.Ordinal),
            $"...its foot says when (\"{(cycle != null ? cycle.CardPictureFoot : "")}\")");
        if (tookSomething)
            Check(cycle != null && cycle.CardShown.Contains("<sprite") && cycle.CardShown.Contains("goes back"),
                $"...and under it what goes back, by its picture (\"{(cycle != null ? cycle.CardShown.Replace("\n", " / ") : "")}\")");
    }

    // A picture's mean light (0 black to 1 white, by its luminance), read from a small copy of it.
    static float MeanLight(Texture picture)
    {
        if (!(picture is RenderTexture full)) return 0f;
        const int w = 64, h = 48;
        RenderTexture small = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGB32);
        RenderTexture before = RenderTexture.active;
        var read = new Texture2D(w, h, TextureFormat.RGBA32, false);
        try
        {
            Graphics.Blit(full, small);
            RenderTexture.active = small;
            read.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            read.Apply();
            float sum = 0f;
            foreach (Color c in read.GetPixels()) sum += .2126f * c.r + .7152f * c.g + .0722f * c.b;
            return sum / (w * h);
        }
        finally
        {
            RenderTexture.active = before;
            RenderTexture.ReleaseTemporary(small);
            Destroy(read);
        }
    }

    // ================================================================== her front window (playtest 4's ★1, 12 Oct 2026; her window watch, 16 Nov)

    // The old window lab's places, in her street front's old plan (X along West Street from the south wall, Y from the old back wall,
    // z up from her doorway's floor), moved into the street frame by GraceAtHome.FromTheOldPlan: her street front is as it was. On her
    // step at her door (z 0): the one place in front of her house her window can't show her (the jamb and the pier), where a careful
    // player waits. Where Ace stands to take Barnaby (1.5 m out, the door's north half). Under her window where its light lands (behind
    // the north drape from the glass). 2 m out in front of her door. The pavement a step back from her door (1.0-1.6 m out), seen through
    // one of the window's two middle lights: which of these the glass shows her depends on her exact eye, so the lab picks one against her
    // eye as it stands there (SeenSpot).
    static readonly Vector2 OnHerStep = new Vector2(1.11f, 4.78f), BarnabySpot = new Vector2(1.73f, 5.55f), UnderHerWindow = new Vector2(3.76f, 5.70f),
        InFrontOfHerDoor = new Vector2(1.11f, 6.20f);
    static readonly Vector2[] AStepBack = { new Vector2(1.20f, 5.50f), new Vector2(1.11f, 5.60f), new Vector2(1.35f, 5.45f), new Vector2(1.00f, 5.70f), new Vector2(1.50f, 5.40f), new Vector2(1.25f, 5.80f) };
    const float OnHerStepZ = 0f, Standing = 1.8f;
    // Crouched (1 Nov 2026): where on Ace's capsule her eyes look, 1.0 m tall; the pavement in front of her door, near to far, across
    // her door; how far over and under her eye as sampled her rays must still reach him there (her head sways); his feet on the ground
    // there, or up to 6 cm over it (the capsule's skin).
    const float CrouchedHead = .80f, CrouchedChest = .55f, EyeSway = .03f;
    static readonly float[] FeetLifts = { 0f, .03f, .06f };
    static readonly float[] CrouchedOut = { 5.50f, 5.60f, 5.70f, 5.80f, 5.90f, 6.00f, 6.10f, 6.20f, 6.30f, 6.40f };
    static readonly float[] CrouchedAcross = { 1.11f, .95f, .80f, 1.30f, 1.50f };

    IEnumerator HerWindow(int day)
    {
        Check(day == 5 && !grace.Thursday, $"Day {day} is a {Weekdays.Name(day)}: her usual night");
        Note("her plan: " + GraceNight.Describe(GraceNight.Usual) + $"; her front window is watched {grace.WindowHours()}");
        walked = GraceNight.Walk(GraceNight.Usual, SecondsAnHour, grace.walkSpeed, grace.stairsSpeed, GraceNight.WindowSeconds);
        GraceNight.Walked wSit = Walked(GraceNight.Act.Sit, 1);
        Check(GraceNight.WindowPauses(GraceNight.Usual).Length == 1 && wSit.windowFrom > 0f && GraceNight.Seconds(GraceNight.WalkWithHerTea) > 0f,
            $"her window watch is one of her plan's: on her way back from the kettle with her tea, at her window's station in her bay (plan {P(V(GraceNight.Points.Window))}), " +
            $"{Clock(wSit.windowFrom)}-{Clock(wSit.windowTo)} by her plan walked");

        // ---- the street front's geometry, in numbers (ThroughTheFrontWall): from the glass, by the old map's eye, moved into the street frame ----
        Vector3 atTheGlass = GraceAtHome.FromTheOldPlan(4.62f, 3.60f, 1.60f);
        GraceAtHome.Through step = GraceAtHome.ThroughTheFrontWall(atTheGlass, NewPoint(OnHerStep, OnHerStepZ + Standing), out float stepX, out _, out string stepBy);
        GraceAtHome.Through under = GraceAtHome.ThroughTheFrontWall(atTheGlass, NewPoint(UnderHerWindow, GraceAtHome.Pavement + Standing), out _, out _, out string underBy);
        Check(step == GraceAtHome.Through.Wall, $"from the glass her step is out of sight: {stepBy} (the line meets her wall's inside face at x {stepX:0.00})");
        Check(under == GraceAtHome.Through.Wall, $"from the glass the pavement right under her window is out of sight: {underBy}");
        Note(Bands(atTheGlass));

        // ---- 11:10, in her armchair with the TV: Ace in front of her door under the porch light, and nothing ----
        Jump(23.17f);
        yield return Seconds(.6f);
        Check(grace.Seated && grace.WatchingTv, $"11:10: in her armchair, the TV on ({grace.Doing})");
        movement.ScriptedSneak = false;
        PutAce(OldStreet(BarnabySpot, GraceAtHome.Pavement));
        yield return Seconds(.5f);
        grace.AceSightPoints(out Vector3 head, out Vector3 chest);
        Check(grace.InFront(view.AceFeet), "Ace in front of her door, 1.5 m out (where Barnaby is taken from): in front of her house, within her reach");
        Check(grace.LitByHerOutsideLights(chest), $"...under her porch light (his chest lit{(grace.LitByHerOutsideLights(head) ? ", his head too" : "; his head at the pool's edge")})");
        grace.CouldSeeOutside(chest, out _, out _, out string notNow);
        Check(!grace.CouldSeeOutside(chest, out _, out _, out _) && notNow.Contains("window"),
            $"in her new house she sees the street only at her window watch: from her armchair, \"{notNow}\"");
        float peak = 0f;
        bool seen = false;
        float until = Time.realtimeSinceStartup + 3f;
        while (Time.realtimeSinceStartup < until)
        {
            if (grace.SeesOutside) seen = true;
            peak = Mathf.Max(peak, grace.Mark);
            yield return null;
        }
        Check(!seen && peak < .05f, $"while she watches TV she sees nothing outside: her mark {peak:0.00} after 3 s");
        Check(NetsLit() && !house.HerShapeAtTheWindow, $"from the street: her nets lit by her front room ({NetsGlow()}), no shape of hers behind them");
        if (house.StreetNets != null) yield return FirstPersonPhoto("w01-1110-her-nets-lit-she-watches-tv", house.StreetNets.bounds.center);
        else yield return Photo("w01-1110-ace-at-her-door-she-watches-tv");

        // ---- 12:04: back from the kettle she comes to her window; Ace pressed to her door is out of her sight ----
        PutAce(OldStreet(OnHerStep, OnHerStepZ));
        windowSecondsBefore = grace.windowSeconds;
        grace.windowSeconds = 60f;   // long enough for the probes below; put back at the end
        float tea = At(GraceNight.Act.Tea), sit = GraceNight.WindowPauses(GraceNight.Usual)[0];
        Jump(sit - .03f);
        yield return Seconds(.3f);
        Check(grace.At == GraceNight.Points.KettleName && !grace.Seated, $"{Clock(sit - .03f)}: at the kettle with her tea since {Clock(tea)} ({grace.Doing})");
        int looks = grace.WindowLooks, from = timeline.Count;
        yield return Until(() => grace.AtTheWindow && grace.WindowLooks > looks, 30f, $"{Clock(sit)}: she comes back and stops at her window");
        if (!lastWait) yield break;
        CheckHour("at her window", HourOf("at her window", from), wSit.windowFrom);
        bool facing = FacesTheStreet(out float off, out float fromStraightOut);
        Check(facing && grace.At == GraceNight.Points.WindowName, $"at her window, facing out the way the street front's window looks ({off:0}° off it; {fromStraightOut:0}° off straight out, toward her door) at {Clock()}");
        Vector3 eye = house.Plan(grace.WindowEyeNow);
        Note($"her eye on the street (GraceAtHome.WindowEyeNow): plan ({eye.x:0.00}, {eye.y:0.00}), {eye.z:0.00} m up, in the street frame (the old map's spot moved: {P(GraceAtHome.WindowSpotOnTheStreet)}); " + Bands(eye));
        yield return Seconds(.5f);
        Check(house.HerShapeAtTheWindow && NetsLit(), $"from the street her shape shows behind her nets ({NetsGlow()})");
        // Her cone from there (±55°, standing, calm): the pavement a pace from her door is well inside it.
        float worst = 0f;
        Vector3 eyeWorld = grace.WindowEyeNow;
        Vector3 her = Flat(WS(GraceAtHome.StreetAhead.x, GraceAtHome.StreetAhead.y) - WS(GraceAtHome.WindowSpotOnTheStreet.x, GraceAtHome.WindowSpotOnTheStreet.y));
        foreach (Vector2 c in AStepBack) worst = Mathf.Max(worst, Vector3.Angle(her, Flat(OldStreet(c, 0f) - eyeWorld)));
        Check(worst < GraceNight.Cone * .5f - 15f, $"the pavement a pace from her door is inside her cone from there (at most {worst:0}° off where she looks; she sees ±{GraceNight.Cone * .5f:0}°)");
        yield return Photo("w02-1204-her-shape-at-her-window-ace-on-her-step");
        peak = 0f;
        seen = false;
        until = Time.realtimeSinceStartup + 2f;
        while (Time.realtimeSinceStartup < until)
        {
            if (grace.SeesOutside) seen = true;
            peak = Mathf.Max(peak, grace.Mark);
            yield return null;
        }
        GraceAtHome.ThroughTheFrontWall(eye, NewPoint(OnHerStep, OnHerStepZ + Standing), out _, out _, out stepBy);
        Check(!seen && peak < .05f, $"Ace pressed to her door, on her step: out of her sight from the glass ({(stepBy.Length > 0 ? stepBy : "the geometry says otherwise")}; her mark {peak:0.00})");

        // ---- a step back from her door: seen through one of the window's middle lights; "Hm?"; the nervous player steps back up ----
        Vector2 back = SeenSpot(eye, out string light);
        Note($"a step back from her door, seen through {light}: old plan ({back.x:0.00}, {back.y:0.00})");
        yield return SeenFromHerWindow(back, false, "standing a step back from her door", "w03-hm-from-her-window");
        // ---- crouched in front of her door, where the glass shows him: seen too, at half the rate (sneaking) ----
        yield return Seconds(.5f);
        yield return SampleHerEye(.8f);
        Note("crouched where the standing trial stood, " + CrouchedThere(back));
        Vector2 low = CrouchedSpot(out string lowHow);
        Note(lowHow);
        yield return SeenFromHerWindow(low, true, $"crouched in front of her door, {low.y + GraceAtHome.FromOldY - GraceAtHome.StreetWallOutside:0.0} m out", null);
        Check(rateStanding > 0f && rateCrouched > 0f && rateCrouched < rateStanding * .7f,
            $"crouched, her mark fills slower ({rateCrouched:0.00}/s against {rateStanding:0.00}/s standing), not never: where her glass shows a crouched Ace, " +
            "she sees him at the sneak's half rate");
        // ---- two more places against the geometry (her eye as it is): under her window; 2 m out in front of her door ----
        yield return WhereSheCanSee(UnderHerWindow, "under her window, where her window's light lands");
        yield return WhereSheCanSee(InFrontOfHerDoor, "2 m out in front of her door's middle");

        // ---- QA's m1: two steps in her hall while she stands at her window: she walks off to look, and her shape goes from her nets ----
        Check(grace.AtTheWindow && house.HerShapeAtTheWindow, $"she's at her window, her shape behind her nets ({grace.Doing})");
        Vector3 station = W(V(GraceNight.Points.Window));
        float offSince = -1f;
        bool shapeWhileOff = false;
        // Ace is pressed to her door on her step all the while (WhereSheCanSee left him there), the one place outside the design
        // calls out of her sight from the glass. 16 Nov 2026: as she turned to the step in her hall her head came 15 to 25 cm
        // back from the glass, a grazing line slipped past her window's jamb, and she caught him (ThroughTheFrontWall, since
        // mended; the Night rules hold her whole step hidden from every eye she can have at her window). So this trial counts
        // her looks at the street too.
        int streetLooks = grace.OutsideSightings, streetCatches = grace.OutsideCatches;
        yield return SheComesToLook(new Vector3(HallByTheFrontRoom.x, HallByTheFrontRoom.y, 0f), null, "in her hall by her front room's doorway", 15f, () =>
        {
            bool off = grace.Body != null && Flat(grace.Body.position - station).magnitude > .6f;
            if (off && offSince < 0f) offSince = Time.time;
            if (off && Time.time - offSince > .6f && house.HerShapeAtTheWindow) shapeWhileOff = true;
        });
        Check(offSince > 0f && !shapeWhileOff, $"...she walked off from her window to look, and her shape went from her nets meanwhile (QA's m1; she was off it from {(offSince > 0f ? "her search" : "never")})");
        Check(grace.OutsideSightings == streetLooks && grace.OutsideCatches == streetCatches && night != null && night.Active,
            $"...and Ace, pressed to her door on her step all the while, was never seen from her window whichever way she turned " +
            $"({grace.OutsideSightings - streetLooks} look(s) saw him, {grace.OutsideCatches - streetCatches} catch(es); the night goes on)");
        // Her window watch again for the catch: the clock back to 11:48 (she's calm), back from the kettle to her window.
        Jump(sit - .03f);
        yield return Seconds(.3f);
        looks = grace.WindowLooks;
        yield return Until(() => grace.AtTheWindow && grace.WindowLooks > looks, 30f, "the clock back to 11:48, she comes back from the kettle to her window again");
        if (!lastWait) yield break;
        yield return Seconds(.6f);

        // ---- staying a step back from her door: caught, her line from the glass, the night ends ----
        Check(grace.AtTheWindow && grace.Now == GraceAtHome.Mood.Calm, $"she's still at her window ({grace.Doing})");
        movement.ScriptedSneak = false;
        PutAce(OldStreet(back, GraceAtHome.Pavement));
        // In first person, looking at her window: what the player sees of her at the glass (her shape behind her nets).
        if (view.SetFirstPerson(true))
        {
            Vector3 toGlass = Flat((house.StreetNets != null ? house.StreetNets.bounds.center : eyeWorld) - movement.transform.position);
            view.LookTo(Mathf.Atan2(toGlass.x, toGlass.z) * Mathf.Rad2Deg, -4f);
        }
        int notices = grace.Notices, catches = grace.Catches;
        float since = Time.realtimeSinceStartup, hmAt = -1f, caughtAt = -1f, heldAt = -1f;
        yield return Until(() =>
        {
            if (hmAt < 0f && grace.Notices > notices) hmAt = Time.realtimeSinceStartup;
            if (heldAt < 0f && PlayerMovement.Held) heldAt = Time.realtimeSinceStartup;
            if (caughtAt < 0f && grace.Catches > catches) caughtAt = Time.realtimeSinceStartup;
            return grace.Catches > catches;
        }, 8f, "standing a step back from her door while she's at her window, Ace is seen and caught");
        if (!lastWait) yield break;
        Check(grace.OutsideCatches == 1 && grace.SawThrough == GraceAtHome.Through.Window, $"...through her front window (she saw him through: {grace.SawThrough})");
        Check(PlayerMovement.Held && heldAt >= 0f && heldAt - caughtAt < .1f, "Ace is held from the moment she saw him");
        Note($"\"Hm?\" {hmAt - since:0.00} s after he stood there, caught {caughtAt - since:0.00} s after (from \"Hm?\" to caught {caughtAt - hmAt:0.00} s), standing, under her porch light, from the glass");
        yield return Until(() => Barks.TryGetShown(grace.Speaker, out Barks.Shown said) && said.text.StartsWith("Ace?!", StringComparison.Ordinal), 6f,
            "she says it from the glass (\"Ace?! What on earth—\")");
        Check(grace.At == GraceNight.Points.WindowName && !grace.Walking, $"...standing at her window ({grace.Doing})");
        string caughtTell = AtHerStreetWindow("her caught line", false, out bool caughtOk);
        Check(caughtOk, $"...and it is on screen at her street window, in first person (QA's B2): {caughtTell}");
        yield return Seconds(.3f);
        yield return Photo("w05-caught-from-her-window-first-person");
        yield return Until(() => NightCycle.Instance != null && NightCycle.Instance.LastEnding == "caught" && Caption() == "Caught.", 6f,
            $"the screen goes dark on \"Caught.\" (\"{Caption()}\")");
        Check(NightCycle.Instance != null && NightCycle.Instance.LastCaughtWhere == "from her front window",
            $"the card says where she saw Ace from (\"{(NightCycle.Instance != null ? NightCycle.Instance.LastCaughtWhere : "")}\")");
        Check(NightCycle.Instance != null && NightCycle.Instance.LastCaughtStillUp && NightCycle.Instance.CaughtWords.StartsWith("Grace was still up", StringComparison.Ordinal),
            $"...and that she was still up (\"{(NightCycle.Instance != null ? NightCycle.Instance.CaughtWords : "")}\")");
        TheCardShowsWhatSheSaw("from her front window", false);
        yield return Seconds(.3f);
        yield return Photo("w06-the-caught-card");
        yield return Until(() => NightCycle.Instance.CardWaiting, 2f, "the card holds, waiting for a press (playtest 7)");
        NightCycle.Instance.GoOn();
        yield return Until(() => !night.Active, 6f, "and the night ends there");
        yield return Until(() => NightCycle.Instance.Now == NightCycle.Phase.Day && !PlayerMovement.Held, 8f, "the morning: Ace free to move");
        if (view.FirstPersonSelected) view.SetFirstPerson(false);
        int today = DayClock.Instance != null ? DayClock.Instance.Day : 0;
        yield return Until(() => HudNamesTheDay(today), 3f, $"the HUD names the day (\"{Weekdays.Label(today)}\", or short: \"{HudWindow.Shorter(Weekdays.Label(today))}\")");
        yield return Seconds(.5f);
        yield return Photo("w07-the-morning-after");
    }

    float rateStanding, rateCrouched;

    // A place on the pavement a step back from her door that her eyes as they are could take in (the first of a few candidates
    // CouldSeeOutside allows for a standing head or chest: through the glass, inside her cone, within her reach), and which light it is
    // seen through; the first candidate if none is (the check that follows then says so). Old plan points; eyePlan in the street frame.
    Vector2 SeenSpot(Vector3 eyePlan, out string light)
    {
        foreach (Vector2 c in AStepBack)
        {
            bool head = grace.CouldSeeOutside(OldStreet(c, GraceAtHome.Pavement + Standing), out _, out _, out _);
            bool chest = grace.CouldSeeOutside(OldStreet(c, GraceAtHome.Pavement + 1.1f), out _, out _, out _);
            if (!head && !chest) continue;
            GraceAtHome.ThroughTheFrontWall(eyePlan, NewPoint(c, GraceAtHome.Pavement + (head ? Standing : 1.1f)), out float x, out _);
            light = x < GraceAtHome.MullionFrom ? "the south light of her window" : "the north light of her window";
            return c;
        }
        light = "none of the lights (by the geometry and her cone)";
        return AStepBack[0];
    }

    // Her eye at the glass over a moment (world, on the street: WindowEyeNow): its lowest and its highest. Her breath and her head sway
    // it a few centimetres, and a crouched Ace's lines pass that close to her window's transom rail.
    Vector3 eyeLowest, eyeHighest;

    IEnumerator SampleHerEye(float seconds)
    {
        eyeLowest = eyeHighest = grace.WindowEyeNow;
        float until = Time.realtimeSinceStartup + seconds;
        while (Time.realtimeSinceStartup < until)
        {
            Vector3 e = grace.WindowEyeNow;
            if (e.y < eyeLowest.y) eyeLowest = e;
            if (e.y > eyeHighest.y) eyeHighest = e;
            yield return null;
        }
    }

    // Where in front of her door a crouched Ace is in her sight from her window (1 Nov 2026): the nearest of the places near to far across
    // her door that her eyes as they are take in (CouldSeeOutside, his head or chest) and to which her own rays (GraceAtHome.LineClear: the
    // glass's frame, her railing, anything solid) reach his head or chest from every eye between her lowest and highest of a moment ago and
    // Eye Sway beyond, his feet on the ground or a little over it; else the place they reach from the most of those tries.
    Vector2 CrouchedSpot(out string how)
    {
        Vector3 lowEye = eyeLowest + Vector3.down * EyeSway, highEye = eyeHighest + Vector3.up * EyeSway;
        string eyes = $"her eye {house.Plan(eyeLowest).z:0.00}-{house.Plan(eyeHighest).z:0.00} m up a moment ago, tried " +
                      $"{house.Plan(lowEye).z:0.00}-{house.Plan(highEye).z:0.00}";
        Vector2 best = AStepBack[0];
        int tries = 5 * FeetLifts.Length, bestReached = -1, bestByHead = 0, nearer = 0;
        foreach (float y in CrouchedOut)
            foreach (float x in CrouchedAcross)
            {
                var at = new Vector2(x, y);
                Vector3 ground = OldStreet(at, GraceAtHome.Pavement);
                if (house.Plan(ground).z > GraceAtHome.Pavement + .25f) continue;   // something stands there
                nearer++;
                if (!grace.CouldSeeOutside(ground + Vector3.up * CrouchedHead, out _, out _, out _)
                    && !grace.CouldSeeOutside(ground + Vector3.up * CrouchedChest, out _, out _, out _)) continue;
                int reached = 0, byHead = 0;
                for (int i = 0; i <= 4; i++)
                {
                    Vector3 e = Vector3.Lerp(lowEye, highEye, i * .25f);
                    foreach (float lift in FeetLifts)
                    {
                        Vector3 f = ground + Vector3.up * lift;
                        bool h = grace.LineClear(e, f + Vector3.up * CrouchedHead);
                        if (h) byHead++;
                        if (h || grace.LineClear(e, f + Vector3.up * CrouchedChest)) reached++;
                    }
                }
                if (reached == tries)
                {
                    how = $"crouched, old plan ({x:0.00}, {y:0.00}), {y + GraceAtHome.FromOldY - GraceAtHome.StreetWallOutside:0.0} m out in front of her door: her rays reach him there " +
                          $"from all {tries} tries ({eyes}; his head from {byHead}); {nearer - 1} nearer place(s) not in her sight from all of them";
                    return at;
                }
                if (reached > bestReached) { bestReached = reached; bestByHead = byHead; best = at; }
            }
        how = $"no place in front of her door that her rays reach a crouched Ace from all {tries} tries ({eyes}); the most, " +
              $"old plan ({best.x:0.00}, {best.y:0.00}), from {Mathf.Max(0, bestReached)} (his head from {bestByHead}): the trial runs there";
        return best;
    }

    // From her eye now (on the street), a crouched Ace at a place on the pavement: what the glass's geometry says of the lines to his head
    // and his chest, and whether her rays get through (for the report: the place the 1 Nov trial used).
    string CrouchedThere(Vector2 at)
    {
        Vector3 eye = grace.WindowEyeNow, ground = OldStreet(at, GraceAtHome.Pavement);
        return $"old plan ({at.x:0.00}, {at.y:0.00}), from her eye {house.Plan(eye).z:0.00} m up: to his head " +
               $"{Line(eye, ground + Vector3.up * CrouchedHead)}; to his chest {Line(eye, ground + Vector3.up * CrouchedChest)}";
    }

    // The same for Ace where he is now, at his capsule's own head and chest (a trial that saw nothing).
    string WhatHidHim()
    {
        Vector3 eye = grace.WindowEyeNow;
        grace.AceSightPoints(out Vector3 head, out Vector3 chest);
        return $"to his head {Line(eye, head)}; to his chest {Line(eye, chest)}";
    }

    // One line from her eye on the street: what the glass's frame or a drape blocks it with (ThroughTheFrontWall), or, through the glass,
    // whether her cone, her reach and her outside lights take the point in (CouldSeeOutside, her eye as it is); and her rays.
    string Line(Vector3 eye, Vector3 point)
    {
        GraceAtHome.ThroughTheFrontWall(house.Plan(eye), house.Plan(point), out _, out float crossZ, out string by);
        grace.CouldSeeOutside(point, out _, out _, out string why);
        return $"{(by.Length > 0 ? by : why)} (the line at her wall's inside face {crossZ:0.00} m up), " +
               $"her rays {(grace.LineClear(eye, point) ? "through" : "blocked")}";
    }

    // What the glass shows an eye at eyePlan (the street frame) of the pavement in front of her house: the bands of x seen at a few distances
    // out from her wall, for a standing head (for the report). The distances are the old lab's, moved into the street frame.
    string Bands(Vector3 eyePlan)
    {
        var text = new StringBuilder("from there a standing head is seen through the glass at: ");
        foreach (float yOld in new[] { 4.78f, 5.3f, 5.6f, 6.2f, 7.0f })
        {
            float y = yOld + GraceAtHome.FromOldY;
            float first = float.NaN, last = float.NaN;
            var bands = new List<string>();
            for (float x = -1f + GraceAtHome.FromOldX; x <= 6.5f + GraceAtHome.FromOldX; x += .05f)
            {
                bool seenHere = GraceAtHome.ThroughTheFrontWall(eyePlan, new Vector3(x, y, (yOld < 5f ? 0f : GraceAtHome.Pavement) + Standing), out _, out _) == GraceAtHome.Through.Window;
                if (seenHere && float.IsNaN(first)) first = x;
                if (seenHere) last = x;
                if (!seenHere && !float.IsNaN(first)) { bands.Add($"{first:0.00}-{last:0.00}"); first = float.NaN; }
            }
            if (!float.IsNaN(first)) bands.Add($"{first:0.00}-{last:0.00}");
            text.Append($"{y - GraceAtHome.StreetWallOutside:0.0} m out x {(bands.Count > 0 ? string.Join(", ", bands) : "nothing")}; ");
        }
        return text.ToString().TrimEnd(' ', ';') + $" (her door spans x {GraceAtHome.DoorSouth:0.00}-{GraceAtHome.DoorNorth:0.00}, the window x {GraceAtHome.WindowSouth:0.00}-{GraceAtHome.WindowNorth:0.00})";
    }

    // Ace at a point outside (the old plan's) while she stands at her window: is he seen, how fast does her mark fill, does "Hm?" come; and
    // at "Hm?" (or after 2.5 s) the nervous player steps back onto her step against her door, out of her sight, and she loses him.
    IEnumerator SeenFromHerWindow(Vector2 at, bool crouched, string what, string photoAtHm)
    {
        Check(grace.AtTheWindow && grace.Now == GraceAtHome.Mood.Calm, $"she's at her window, calm ({grace.Doing})");
        float clear = Time.realtimeSinceStartup + 4f;
        while (Time.realtimeSinceStartup < clear && grace.SeesOutside) yield return null;
        int notices = grace.Notices, catches = grace.Catches, sightings = grace.OutsideSightings;
        movement.ScriptedSneak = crouched;
        PutAce(OldStreet(at, GraceAtHome.Pavement));
        if (crouched) yield return Until(() => movement.CapsuleHeight < 1.05f && capsule.isGrounded, 2f, "Ace crouched there");
        else yield return Until(() => movement.CapsuleHeight > 1.95f, 2f, "Ace standing there");
        float from = Time.realtimeSinceStartup, seenAt = -1f, hmAt = -1f, markAtHm = 0f, peak = 0f;
        float eyeLow = float.MaxValue, eyeHigh = float.MinValue;
        bool lit = false;
        Vector3 sawFrom = Vector3.zero, sawAt = Vector3.zero;
        float watch = crouched ? 6f : 2.5f;
        while (Time.realtimeSinceStartup - from < watch)
        {
            float eyeUp = house.Plan(grace.WindowEyeNow).z;
            eyeLow = Mathf.Min(eyeLow, eyeUp);
            eyeHigh = Mathf.Max(eyeHigh, eyeUp);
            if (seenAt < 0f && grace.SeesOutside)
            {
                seenAt = Time.realtimeSinceStartup;
                sawFrom = house.Plan(grace.SawFromEye);
                sawAt = house.Plan(grace.SawPoint);
                lit = grace.LitByHerOutsideLights(grace.SawPoint);
            }
            peak = Mathf.Max(peak, grace.Mark);
            if (grace.Notices > notices) { hmAt = Time.realtimeSinceStartup; markAtHm = grace.Mark; break; }
            yield return null;
        }
        string missed = seenAt > 0f ? "" : $"never, in {watch:0} s: her eye {eyeLow:0.00}-{eyeHigh:0.00} m up; " + WhatHidHim();
        if (hmAt > 0f && !crouched)
        {
            yield return Seconds(.25f);
            string tell = AtHerStreetWindow("at her \"Hm?\"", true, out bool tellOk);
            Check(tellOk && !PlayerMovement.Held, $"...her \"Hm?\" and her mark are on screen at her street window before he is held (QA's B2, the lead's call): {tell}");
        }
        if (hmAt > 0f && photoAtHm != null) yield return Photo(photoAtHm);
        PutAce(OldStreet(OnHerStep, OnHerStepZ));
        float rate = hmAt > 0f && hmAt - seenAt > .05f ? markAtHm / (hmAt - seenAt) : seenAt > 0f ? peak / Mathf.Max(.05f, Time.realtimeSinceStartup - seenAt) : 0f;
        if (crouched) rateCrouched = rate; else rateStanding = rate;
        Check(seenAt > 0f && grace.OutsideSightings > sightings && grace.SawThrough == GraceAtHome.Through.Window,
            seenAt > 0f
                ? $"{what}: she sees Ace through the glass {seenAt - from:0.00} s after he's there (her eye at plan ({sawFrom.x:0.00}, {sawFrom.y:0.00}), " +
                  $"{sawFrom.z:0.00} m up; Ace's {(sawAt.z - GraceAtHome.Pavement > (crouched ? .7f : 1.5f) ? "head" : "chest")} at ({sawAt.x:0.00}, {sawAt.y:0.00}), " +
                  $"{sawAt.z - GraceAtHome.Pavement:0.00} m over the pavement, {(lit ? "lit by her outside lights" : "in the dark")})"
                : $"{what}: she sees Ace through the glass ({missed})");
        if (!crouched)
            Check(hmAt > 0f, $"...\"Hm?\" {(hmAt > 0f ? hmAt - seenAt : 0f):0.00} s after she first saw him (her mark {markAtHm:0.00} then: about {rate:0.00} a second, " +
                             $"so full in about {(rate > 0f ? 1f / rate : 0f):0.0} s)");
        else
            Check(seenAt > 0f && peak > 0f, seenAt > 0f
                ? $"...crouched, her mark rises while he's there (about {rate:0.00} a second: \"Hm?\" " +
                  (hmAt > 0f ? $"{hmAt - seenAt:0.0} s after she saw him" : $"would come in about {(rate > 0f ? GraceNight.Third / rate : 0f):0.0} s") +
                  $", full in about {(rate > 0f ? 1f / rate : 0f):0.0} s; a step back lets her lose him)"
                : $"...crouched, her mark rises while he's there (it stayed at {peak:0.00}: she never saw him)");
        Check(grace.Catches == catches, "...and not caught: the nervous player stepped back against her door at her \"Hm?\"");
        yield return Until(() => grace.Now == GraceAtHome.Mood.Calm && grace.Mark < .3f, 20f, $"against her door, out of her sight, she loses him ({grace.Doing})");
        Check(grace.Catches == catches && grace.AtTheWindow, $"...still at her window, nobody caught ({grace.Doing})");
        movement.ScriptedSneak = false;
    }

    // A point outside (the old plan's) against the geometry, with her eyes as they are: whether she sees Ace standing there from her window
    // within 1.5 s, and whether CouldSeeOutside (the glass and its frame, the drapes, her cone, her reach) says she should; Ace steps back
    // against her door before her mark passes a third.
    IEnumerator WhereSheCanSee(Vector2 at, string what)
    {
        PutAce(OldStreet(at, GraceAtHome.Pavement));
        yield return null;
        bool head = grace.CouldSeeOutside(view.AceFeet + Vector3.up * Standing, out _, out _, out string headWhy);
        bool chest = grace.CouldSeeOutside(view.AceFeet + Vector3.up * 1.1f, out _, out _, out string chestWhy);
        bool shouldSee = head || chest;
        bool seen = false;
        float from = Time.realtimeSinceStartup;
        while (Time.realtimeSinceStartup - from < 1.5f && grace.Mark < .3f)
        {
            if (grace.SeesOutside) seen = true;
            yield return null;
        }
        PutAce(OldStreet(OnHerStep, OnHerStepZ));
        Check(seen == shouldSee, $"{what}: {(seen ? "seen" : "not seen")} from her window; her eyes as they are say {(shouldSee ? $"they should ({(head ? headWhy : chestWhy)})" : $"not (his head: {headWhy}; his chest: {chestWhy})")}");
        yield return Until(() => grace.Now == GraceAtHome.Mood.Calm && grace.Mark < .3f, 12f, $"she settles ({grace.Doing})");
    }

    // QA's B2 (the lead's call: while what she notices is outside her house, her mark, "Hm?" and her caught line show at her street window
    // for a sighting): measured on the screen, against where her street window is on it (NoticeMark.Drawn alone is above zero when the
    // mark is pinned 900 m off in her house). Near: within three tenths of the screen's height of her nets' middle.
    string AtHerStreetWindow(string what, bool wantMark, out bool ok)
    {
        ok = false;
        Camera cam = Camera.main;
        if (cam == null || house.StreetNets == null) return what + ": no camera or no nets to measure against";
        Vector3 w = cam.WorldToScreenPoint(house.StreetNets.bounds.center);
        var screen = new Rect(0f, 0f, Screen.width, Screen.height);
        float near = Screen.height * .3f;
        bool line = Barks.TryGetShown(grace.Speaker, out Barks.Shown b) && b.alpha > .5f;
        bool lineNear = line && w.z > 0f && screen.Contains(b.band.center) && Vector2.Distance(b.anchor, w) < near;
        bool mark = NoticeMark.Drawn > .02f;
        Vector2 m = NoticeMark.OnScreen;
        bool markNear = mark && w.z > 0f && screen.Contains(m) && Vector2.Distance(m, w) < near;
        ok = lineNear && (!wantMark || markNear);
        return $"{what}: her line {(line ? $"\"{b.text}\" at ({b.anchor.x:0}, {b.anchor.y:0}) px" : "NOT up")}; her mark {(mark ? $"at ({m.x:0}, {m.y:0}) px, drawn {NoticeMark.Drawn:0.00}" : "not drawn")}; " +
               $"her street window at ({w.x:0}, {w.y:0}) px{(w.z > 0f ? "" : ", behind the camera")}; within {near:0} px counts";
    }

    // An old plan point (the street front's) in the street frame's plan metres, and in the world (on the ground under it).
    static Vector3 NewPoint(Vector2 old, float z) => GraceAtHome.FromTheOldPlan(old.x, old.y, z);

    Vector3 OldStreet(Vector2 old, float z)
    {
        Vector3 p = GraceAtHome.FromTheOldPlan(old.x, old.y, z);
        Vector3 w = WS(p.x, p.y, p.z);
        if (Mathf.Abs(z - GraceAtHome.Pavement) < .01f || Mathf.Abs(z - OnHerStepZ) < .01f) return Ground(w);
        return w;
    }

    // ================================================================== her Thursday

    IEnumerator HerThursday(int day)
    {
        Check(day == 4 && Weekdays.IsThursday(day) && grace.Thursday, $"Day {day} is a {Weekdays.Name(day)}: her odd night");
        // 17 Nov 2026: the sill shortens a night's name that has no room beside the hour ("Thu night", HudWindow.Shorter: the sill
        // fix of 16 Nov); either is the night named.
        yield return Until(() => HudClock().Contains("Thursday night") || HudClock().Contains("Thu night"), 3f, $"the HUD names the night (\"{HudClock()}\")");
        walked = GraceNight.Walk(GraceNight.Thursday, SecondsAnHour, grace.walkSpeed, grace.stairsSpeed, grace.windowSeconds);
        GraceNight.Walked wHome = Walked(GraceNight.Act.ComeHome), wBed = Walked(GraceNight.Act.Bed), wSleep = Walked(GraceNight.Act.Sleep);
        Note($"her Thursday: {GraceNight.Describe(GraceNight.Thursday)}; walked: in at her door {Clock(wHome.start)}, at the kettle {Clock(wHome.done)}, in bed {Clock(wBed.done)}, " +
             $"her lamp off {Clock(wSleep.start)}");
        Jump(23.1f);
        yield return Seconds(.6f);
        Check(grace.Away && !grace.Home, $"11 PM: she's out ({grace.Doing})");
        CheckLamps("11 PM, out");
        Check(!grace.FrontWindowGlows && !NetsLit() && Bays() == 0, "from the street: her house dark");
        CheckOutside("11 PM, out (her porch light left on for coming home)", porch: true, front: false, bedroom: false);
        yield return Photo("t01-thursday-11pm-her-house-dark");

        // Her way home, walked first by a capsule her size: nothing solid on it (the night's exact collision is on).
        CheckTheWayHome();

        // Ace waits by her door, at the kerb (in the middle of the pavement he'd be in her way, and she'd wait for him to step aside):
        // on her way from 1:00, she appears only where the camera can't see, walks into view along the pavement, and is in at her door at
        // about 1:30. She is never moved (QA's M2, as the lead built it on 16 Nov): her way home is one walk in the plan's own points,
        // drawn where the camera is.
        Vector3 kerb = Ground(house.door.DoorwayPoint + house.door.Outward * 3.8f);
        PutAce(kerb);
        Jump(25.02f);
        yield return Seconds(.5f);
        Check(grace.Away && !grace.OnTheStreet, $"1:01: on her way, but not yet in sight ({grace.Doing})");
        yield return Until(() => grace.OnTheStreet, 25f, "she sets off along the pavement when she has to, to be home at 1:30");
        Vector3 setOff = grace.SetOffFrom;
        Check(!GraceAtHome.InView(setOff), $"she appeared where the camera can't see, {Flat(setOff - house.door.DoorwayPoint).magnitude:0.0} m from her door ({Where(setOff)}, at {Clock()})");
        yield return Until(() => grace.Body != null && GraceAtHome.InView(grace.Body.position), 25f, "and walks into view along the pavement");
        yield return Seconds(.4f);
        yield return Photo("t02-along-the-pavement");
        // Ace out here on the street: her street door opens for her, she goes in, and she leaves the street only once it has shut
        // behind her; in her house she is then at the very point of the plan her walk left her at, a pace inside her front door.
        bool streetDoorOpened = false, photographed = false;
        float inAt = -1f, streetDoorThen = -1f;
        Vector3 lastOnTheStreet = Vector3.zero, lastFeetOnTheStreet = Vector3.zero, firstInHouse = Vector3.zero;
        string hidden = "";
        GraceHomeDoor front = house.Door(GraceHomeDoor.Front);
        float until = Time.realtimeSinceStartup + 50f;
        while (Time.realtimeSinceStartup < until && !(grace.At == GraceNight.Points.KettleName && !grace.Walking))
        {
            if (house.door != null && house.door.IsOpen && grace.Body != null && grace.OnTheStreet && Flat(grace.Body.position - house.door.DoorwayPoint).magnitude < 2.5f)
                streetDoorOpened = true;
            if (grace.OnTheStreet && grace.Body != null) { lastOnTheStreet = grace.Body.position; lastFeetOnTheStreet = grace.Feet; }
            if (inAt < 0f && !grace.OnTheStreet && !grace.Away)
            {
                inAt = night.Hour;
                firstInHouse = grace.Feet;
                streetDoorThen = house.door != null ? house.door.OpenAmount : -1f;
                hidden = HiddenFromTheCamera(lastOnTheStreet);
            }
            if (!photographed && inAt > 0f)
            {
                photographed = true;
                yield return Photo("t03-in-at-her-door-gone-from-the-street");
                continue;
            }
            yield return null;
        }
        Check(inAt > 0f && Mathf.Abs(inAt - GraceNight.ThursdayHome) * 60f <= 3f, $"in at her door at {(inAt > 0f ? Clock(inAt) : "?")} (the plan: {Clock(GraceNight.ThursdayHome)}; within ±3 min, " +
            "2.4 s: she sets off from wherever the camera can't see, and her street door shuts behind her first)");
        Check(streetDoorOpened, "her street door opened for her");
        Check(inAt > 0f && streetDoorThen >= 0f && streetDoorThen <= .01f && hidden.StartsWith("hidden", StringComparison.Ordinal),
            $"she left the street only once her street door had shut behind her ({streetDoorThen:0.00} open as she went: QA's M2), never seen to vanish: her last place " +
            $"on the street, inside it ({Flat(lastOnTheStreet - house.door.DoorwayPoint).magnitude:0.00} m in), {hidden} (look at photo t03)");
        Check(inAt > 0f && (firstInHouse - lastFeetOnTheStreet).magnitude < .05f && firstInHouse.y < GraceHomePlan.D - .5f && Mathf.Abs(firstInHouse.x - GraceHouse.FrontDoorX) < .35f,
            $"in her house she is where her walk left her, a pace inside her front door (plan {P(firstInHouse)}; her feet were last at {P(lastFeetOnTheStreet)} on the street, " +
            $"the same point of the plan, {(firstInHouse - lastFeetOnTheStreet).magnitude:0.00} m apart): never moved, and nobody in her house to see her come");
        CheckHour($"through to the kettle (her walk {GraceNight.Seconds(GraceNight.WalkHomeOnThursday):0.0} s)", HourOf("at: " + GraceNight.Points.KettleName, 0), wHome.done);
        CheckLamps("tea, Thursday", GraceAtHome.KitchenLightName);
        Moment? hallOn = First("on: " + GraceAtHome.HallLightName, 0), hallOff = First("off: " + GraceAtHome.HallLightName, 0),
                backOn = First("on: " + BackHallLightName, 0), backOff = First("off: " + BackHallLightName, 0);
        Check(hallOn.HasValue && hallOff.HasValue && hallOn.Value.time < hallOff.Value.time && hallOff.Value.room != NightThings.Cold.Hall && Together(hallOn, backOn) && Together(hallOff, backOff),
            $"she switched her hall lights on as she came in and off behind her as she went through, both pendants together ({(hallOn.HasValue ? Clock(hallOn.Value.hour) : "never")} " +
            $"to {(hallOff.HasValue ? Clock(hallOff.Value.hour) + ", in her " + hallOff.Value.room : "never")})");
        yield return Until(() => (house.door == null || house.door.IsClosed) && (front == null || front.IsShut), 4f, "her doors shut behind her");
        yield return InsidePhoto("t04-thursday-tea-the-house-view", Cell(DiningPost), false);

        int from = timeline.Count;
        Jump(25.81f);
        yield return Until(() => grace.InBed && grace.DoorsShut, 40f, $"1:50: up to bed ({grace.Doing})");
        CheckHour("1:50: up to bed: in it", HourOf("into bed", from), wBed.done);
        int inBed = IndexOf("into bed", from);
        yield return Until(() => grace.Asleep && !house.LampOn(GraceAtHome.BedsideLampName), 20f, $"asleep, her lamp off ({Clock()})");
        CheckHour("her lamp off", HourOf("off: " + GraceAtHome.BedsideLampName, inBed), wSleep.start);
        Check(GraceNight.At(GraceNight.Thursday, GraceNight.Act.Water) < 0f, "her Thursday has no glass of water");
        Jump(26.62f);
        yield return Seconds(6f);
        Check(grace.Asleep && grace.Step == GraceNight.Act.Sleep && !house.LampOn(GraceAtHome.BedsideLampName), $"{Clock()} comes and goes: asleep, no water on a Thursday ({grace.Doing})");
        yield return InsidePhoto("t05-thursday-asleep-the-house-view", Cell(PhotoRoomPost, 1), false);

        // ---- QA's M2 from inside: Ace standing where the blink leaves him (1.6 m inside her front door) as she comes home ----
        // She is drawn in the street's copy round her house: she appears where the camera can't see, comes along the pavement and up
        // her step, her front door opens for her as she comes within its reach, and from there she is home, her eyes and ears hers:
        // she sees Ace in her hall through her open door, her mark filling over her head on her step, and never walks into him.
        PutAce(Cell(new Vector2(GraceHouse.FrontDoorX, GraceHomePlan.D - 1.6f)));
        yield return Until(() => house.Viewing && movement.CapsuleHeight > 1.95f, 3f, "Ace standing in her hall where the blink leaves him");
        Jump(25.02f);
        yield return Seconds(.5f);
        int notices = grace.Notices, catches = grace.Catches;
        Check(front == null || front.IsShut, "her front door is shut, Ace in her hall behind it");
        yield return Until(() => grace.OnTheStreet && grace.Body != null, 40f, $"she sets off for home again ({grace.Doing})");
        if (!lastWait) yield break;
        Vector3 firstDrawn = grace.Body.position;
        float fromHerStreetDoor = house.door != null ? Flat(firstDrawn - house.door.DoorwayPoint).magnitude : -1f;
        Check(!GraceAtHome.InView(firstDrawn) && fromHerStreetDoor > 100f,
            $"she appears where the camera can't see, outside her house (in the street's copy round it: {Flat(firstDrawn - Cell(new Vector2(GraceHouse.FrontDoorX, GraceHomePlan.D))).magnitude:0.0} m " +
            $"from her front door, {fromHerStreetDoor:0} m from the street itself)");
        float openedAt = -1f, homeAt = -1f, hmAt = -1f, caughtAt = -1f, nearest = float.MaxValue, feetAtOpen = 0f, feetAtHome = 0f;
        bool seenToAppear = false, shot = false;
        Vector3 was = firstDrawn;
        float limit = Time.realtimeSinceStartup + 60f;
        while (Time.realtimeSinceStartup < limit && caughtAt < 0f)
        {
            if (grace.Body != null)
            {
                Vector3 now = grace.Body.position;
                // A jump of her body while the camera has it in view would be her seen to be moved.
                if ((now - was).magnitude > .6f && (GraceAtHome.InView(now) || GraceAtHome.InView(was))) seenToAppear = true;
                was = now;
                nearest = Mathf.Min(nearest, Flat(now - movement.transform.position).magnitude);
            }
            if (openedAt < 0f && front != null && front.OpenAmount > .5f) { openedAt = Time.time; feetAtOpen = grace.Feet.y; }
            if (homeAt < 0f && !grace.OnTheStreet && !grace.Away) { homeAt = Time.time; feetAtHome = grace.Feet.y; }
            if (hmAt < 0f && grace.Notices > notices) hmAt = Time.time;
            if (caughtAt < 0f && grace.Catches > catches) caughtAt = Time.time;
            if (!shot && openedAt > 0f && Time.time - openedAt > .3f)
            {
                shot = true;
                yield return Photo("t05b-she-comes-up-her-step-her-door-open-ace-in-her-hall");
                continue;
            }
            yield return null;
        }
        Check(!seenToAppear, "she was never moved in the camera's sight: one walk, from out of view to her door");
        Check(openedAt > 0f && feetAtOpen > GraceHomePlan.D, $"her front door opened for her while she was still outside it (her feet at plan y {feetAtOpen:0.00}; her street wall is at {GraceHomePlan.D:0.00})");
        Check(homeAt > 0f && feetAtHome > GraceHomePlan.D, $"she was home, her eyes and ears hers, from her own step (her feet at plan y {feetAtHome:0.00}), before she was through her door");
        Check(caughtAt > 0f && hmAt > 0f && hmAt <= caughtAt, "she saw Ace in her hall through her open door (\"Hm?\" first), and caught him");
        Check(nearest > .55f, $"she never walked into Ace: the nearest their middles came was {nearest:0.00} m");
        Note($"Ace where the blink leaves him: \"Hm?\" {(hmAt > 0f && openedAt > 0f ? hmAt - openedAt : -1f):0.0} s and Caught {(caughtAt > 0f && openedAt > 0f ? caughtAt - openedAt : -1f):0.0} s " +
             "after her front door opened (QA's probe of her old entry, set down in her hall: 0.3 s and 1.0 s)");
        yield return Until(() => NightCycle.Instance != null && NightCycle.Instance.LastEnding == "caught" && Caption() == "Caught.", 4f, $"the screen goes dark on \"Caught.\" (\"{Caption()}\")");
        Note($"the card: \"{(NightCycle.Instance != null ? NightCycle.Instance.CaughtWords : "")}\"");
        TheCardShowsWhatSheSaw("as she came in", false);
        yield return Photo("t06-caught-as-she-came-in");
        yield return Until(() => NightCycle.Instance.CardWaiting, 2f, "the card holds, waiting for a press");
        NightCycle.Instance.GoOn();
        yield return Until(() => !night.Active, 6f, "and the night ends there");
    }

    // Whether the camera could see her at a point (her head and her middle): out of its view, or every line from it blocked by something
    // solid (her street front: the wall over her door, its hall's ceiling, her door). "hidden: ..." or "SEEN: ...".
    string HiddenFromTheCamera(Vector3 at)
    {
        Camera cam = Camera.main;
        if (cam == null) return "hidden: no camera";
        if (!GraceAtHome.InView(at)) return "hidden: out of the camera's view";
        // Her chest and her head decide (1.0 and 1.6 m up): the lines are tried against the street front's solids, and the picture's
        // walls are whole where a solid has a gap (the first play run of 16 Nov: from the roof view the line to her shins, 0.3 m up
        // and a metre inside her shut street door, met nothing solid, while the photo shows her house front unbroken). Her shins'
        // line is reported.
        var open = new List<string>();
        string low = "";
        foreach (float up in new[] { .3f, 1f, 1.6f })
        {
            Vector3 p = at + Vector3.up * up, c = cam.transform.position;
            if (!Physics.Linecast(c, p, out RaycastHit hit, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) || (hit.point - p).sqrMagnitude < .05f * .05f)
            {
                if (up < .5f) low = "; the line to her shins (0.3 m up) meets no solid: a gap in the solids, not in the picture";
                else open.Add($"{up:0.0} m up");
            }
        }
        return open.Count == 0 ? "hidden: the camera's lines to her chest and her head (1.0, 1.6 m up) meet her street front first" + low
                               : "SEEN: the camera's line reaches her at " + string.Join(", ", open);
    }

    // Her way home walked by a capsule her size (0.22 m, from the knee to the head) every quarter metre: nothing solid on it but the
    // pavement underfoot, with the night's exact collision on (lamp posts, planters, steps, bins).
    void CheckTheWayHome()
    {
        Vector3[] way = grace.wayHome != null && grace.wayHome.Length > 0 ? grace.wayHome.Append(grace.StepsFront).ToArray() : grace.wayHome;
        var names = new HashSet<string>();
        var hits = new List<string>();
        var found = new Collider[16];
        int samples = 0;
        float length = 0f;
        for (int k = 0; way != null && k + 1 < way.Length; k++)
        {
            float stretch = Vector3.Distance(way[k], way[k + 1]);
            length += stretch;
            for (float d = 0f; d <= stretch + .01f; d += .25f)
            {
                Vector3 p = Vector3.MoveTowards(way[k], way[k + 1], d);
                float ground = Physics.Raycast(p + Vector3.up * .8f, Vector3.down, out RaycastHit under, 1.6f, ~0, QueryTriggerInteraction.Ignore)
                    ? under.point.y : p.y;
                int n = Physics.OverlapCapsuleNonAlloc(new Vector3(p.x, ground + .45f, p.z), new Vector3(p.x, ground + 1.55f, p.z), .22f, found, ~0,
                    QueryTriggerInteraction.Ignore);
                samples++;
                for (int i = 0; i < n; i++)
                {
                    Collider c = found[i];
                    if (c == null || c.transform.IsChildOf(movement.transform) || grace.Body != null && c.transform.IsChildOf(grace.Body)) continue;
                    if (!names.Add(c.name)) continue;
                    Bounds b = c.bounds;
                    hits.Add($"'{c.name}' at {Where(p)} (its bounds x {b.min.x:0.00} to {b.max.x:0.00}, z {b.min.z:0.00} to {b.max.z:0.00}, " +
                             $"y {b.min.y:0.00} to {b.max.y:0.00}; clear across the pavement at {ClearAcross(p, ground)})");
                }
            }
        }
        Check(samples > 0 && hits.Count == 0, $"her way home along the pavement is clear for someone her size ({samples} points over {length:0.0} m)" +
                                              (hits.Count > 0 ? ": " + string.Join("; ", hits.Take(6)) : ""));
        for (int k = 0; way != null && k + 1 < way.Length; k++)
        {
            float stretch = Vector3.Distance(way[k], way[k + 1]);
            for (float d = 0f; d <= stretch + .01f; d += 1f)
            {
                Vector3 p = Vector3.MoveTowards(way[k], way[k + 1], d);
                float ground = Physics.Raycast(p + Vector3.up * .8f, Vector3.down, out RaycastHit under, 1.6f, ~0, QueryTriggerInteraction.Ignore)
                    ? under.point.y : p.y;
                Note($"the pavement at z {p.z:0.0} (ground {ground:0.00}): clear for her at {ClearAcross(p, ground)}");
            }
        }
    }

    // Where across the pavement (x, every 10 cm within 1.2 m of the point) someone her size could pass the point.
    string ClearAcross(Vector3 p, float ground)
    {
        var found = new Collider[16];
        var clear = new List<string>();
        float runFrom = float.NaN, last = float.NaN;
        for (float dx = -1.2f; dx <= 1.2001f; dx += .1f)
        {
            float x = p.x + dx;
            int n = Physics.OverlapCapsuleNonAlloc(new Vector3(x, ground + .45f, p.z), new Vector3(x, ground + 1.55f, p.z), .22f, found, ~0,
                QueryTriggerInteraction.Ignore);
            bool free = true;
            for (int i = 0; i < n && free; i++)
            {
                Collider c = found[i];
                if (c == null || c.transform.IsChildOf(movement.transform) || grace.Body != null && c.transform.IsChildOf(grace.Body)) continue;
                free = false;
            }
            if (free && float.IsNaN(runFrom)) runFrom = x;
            if (free) last = x;
            if (!free && !float.IsNaN(runFrom)) { clear.Add($"{runFrom:0.0} to {last:0.0}"); runFrom = float.NaN; }
        }
        if (!float.IsNaN(runFrom)) clear.Add($"{runFrom:0.0} to {last:0.0}");
        return clear.Count > 0 ? "x " + string.Join(", ", clear) : "nowhere within 1.2 m";
    }

    // ================================================================== her night, recorded frame by frame

    // What she does and switches, each frame (LateUpdate, whatever the steps are waiting on or photographing): her lamps by name, the
    // point she's at, in and out of bed, seated, at her window; with the night's hour, the game's time and the room her feet are in
    // (GraceAtHome.RoomOf's words: kitchen, hall, stairs, landing, bedroom...). The checks read her hours and her switches from it.
    struct Moment
    {
        public float hour, time;
        public string what, room;
    }

    readonly List<Moment> timeline = new List<Moment>();
    bool recording;
    bool[] lampWas = Array.Empty<bool>();
    string atWas = "";
    bool inBedWas, seatedWas, windowWas;

    void StartRecording()
    {
        lampWas = new bool[GraceHomePlan.Lamps.Length];
        for (int i = 0; i < lampWas.Length; i++) lampWas[i] = house.LampOn(GraceHomePlan.Lamps[i].name);
        atWas = grace.At;
        inBedWas = grace.InBed;
        seatedWas = grace.Seated;
        windowWas = grace.AtTheWindow;
        recording = true;
    }

    void LateUpdate()
    {
        if (warpFrames > 0 && view != null)
        {
            warpFrames--;
            view.WarpToAce();
        }
        Record();
    }

    void Record()
    {
        if (!recording || grace == null || house == null || night == null || !grace.NightOn) return;
        string room = HerRoom();
        for (int i = 0; i < lampWas.Length; i++)
        {
            bool on = house.LampOn(GraceHomePlan.Lamps[i].name);
            if (on == lampWas[i]) continue;
            lampWas[i] = on;
            Add((on ? "on: " : "off: ") + GraceHomePlan.Lamps[i].name, room);
        }
        if (grace.At != atWas) { atWas = grace.At; if (atWas.Length > 0) Add("at: " + atWas, room); }
        if (grace.InBed != inBedWas) { inBedWas = grace.InBed; Add(inBedWas ? "into bed" : "out of bed", room); }
        if (grace.Seated != seatedWas) { seatedWas = grace.Seated; Add(seatedWas ? "seated" : "up from her armchair", room); }
        if (grace.AtTheWindow != windowWas) { windowWas = grace.AtTheWindow; Add(windowWas ? "at her window" : "from her window", room); }
        // The lead's call on QA's M1 and m2: while she's up in her house, the street always shows light (her nets: bright for her
        // front room's lamps, faint for a lamp on anywhere else in her house; her bedroom's bay for her bedside lamp). Timed frame by
        // frame, inside her walls: the longest stretch of a dark street is what counts (a window follows its lamp a frame late).
        if (grace.Home && !grace.Asleep && !grace.OnTheStreet && grace.Feet.y < GraceHomePlan.D)
        {
            upFrames++;
            if (!StreetShowsLight())
            {
                darkUpFrames++;
                darkUpNow += Time.unscaledDeltaTime;
                if (darkUpNow > darkUpLongest)
                {
                    darkUpLongest = darkUpNow;
                    longestDarkUp = $"{Clock(night.Hour)}, {grace.Doing}; her lamps on: {LampsOn()}";
                }
            }
            else darkUpNow = 0f;
        }
        else darkUpNow = 0f;
    }

    int upFrames, darkUpFrames;
    float darkUpNow, darkUpLongest;
    string longestDarkUp = "";

    void Add(string what, string room) => timeline.Add(new Moment { hour = night.Hour, time = Time.time, what = what, room = room });

    string HerRoom()
    {
        if (grace.Away) return "out";
        if (grace.OnTheStreet) return "the street";
        return grace.RoomOf(W(grace.Feet));
    }

    // The first moment of a kind from a place in the record (an index: the clock jumps back between the lab's trials).
    Moment? First(string what, int from)
    {
        // The record is written in LateUpdate and a step reads it in the frame the thing happened, before that: bring it up to
        // this moment first (the first play run of 16 Nov read "at her window at never" in the frame she got there).
        Record();
        for (int i = Mathf.Max(0, from); i < timeline.Count; i++) if (timeline[i].what == what) return timeline[i];
        return null;
    }

    float HourOf(string what, int from) => First(what, from)?.hour ?? -1f;

    // Where in the record the first moment of a kind from a place is (the record's end if it hasn't come).
    int IndexOf(string what, int from)
    {
        Record();
        for (int i = Mathf.Max(0, from); i < timeline.Count; i++) if (timeline[i].what == what) return i;
        return timeline.Count;
    }

    // Her switches from a place in the record up to the first of a moment (for the report): "11:51 PM off: the kitchen light (dining room)".
    string Lamps(int from, string upTo)
    {
        var list = new List<string>();
        for (int i = Mathf.Max(0, from); i < timeline.Count; i++)
        {
            Moment m = timeline[i];
            if (m.what.StartsWith("on: ", StringComparison.Ordinal) || m.what.StartsWith("off: ", StringComparison.Ordinal)) list.Add($"{Clock(m.hour)} {m.what} ({m.room})");
            if (m.what == upTo && i > from) break;
        }
        return list.Count == 0 ? "none" : string.Join("; ", list);
    }

    // The clock moved by the lab (NightWalk.SetHour), only while she's calm: a jump clears a search and ends a scare
    // (GraceAtHome.Settle), so one between her "Hm?" and her being calm again would hide a fault (QA's B1). A jump asked for
    // while she isn't calm is a failed check of the lab itself.
    int jumps;
    void Jump(float hour)
    {
        jumps++;
        if (grace != null && grace.NightOn && grace.Now != GraceAtHome.Mood.Calm)
            Check(false, $"the lab moves the clock only while she is calm (jump {jumps}, to {Clock(hour)}, with her {grace.Now}: {grace.Doing})");
        night.SetHour(hour);
    }

    // Her hour for a moment of her night against her plan walked (GraceNight.Walk), in the band.
    void CheckHour(string what, float measured, float planned)
    {
        float off = (measured - planned) * 60f;
        Check(measured > 0f && planned > 0f && Mathf.Abs(off) <= BandMinutes,
            $"{what} at {(measured > 0f ? Clock(measured) : "never")} (her plan walked: {(planned > 0f ? Clock(planned) : "?")}; {off:+0.0;-0.0;0.0} min; the band ±{BandMinutes:0} min, {BandWhy})");
    }

    // ================================================================== moving Ace

    // The house (the cell) and the street frame, in plan metres; the plan's points; a place of the plan on its floor.
    Vector3 W(float x, float y, float z = 0f) => house.World(x, y, z);
    Vector3 W(Vector3 plan) => house.World(plan.x, plan.y, plan.z);
    Vector3 WS(float x, float y, float z = 0f) => house.Street(x, y, z);
    static Vector3 V((float x, float y, float h) p) => new Vector3(p.x, p.y, p.h);
    Vector3 Cell(Vector2 plan, int storey = 0) => house.World(plan.x, plan.y, storey == 0 ? 0f : GraceHomePlan.Up);

    // Within a few centimetres of a named point of hers (flat, on its floor).
    static bool Near(Vector3 feet, (float x, float y, float h) point, float within = .06f) =>
        Mathf.Abs(feet.z - point.h) < .5f && new Vector2(feet.x - point.x, feet.y - point.y).magnitude <= within;

    static string P(Vector3 plan) => $"({plan.x:0.00}, {plan.y:0.00}, {plan.z:0.00})";
    static string P(Vector2 plan) => $"({plan.x:0.00}, {plan.y:0.00})";

    // Her ear now (her head, or her pillow in bed: GraceAtHome's), approximately: her eye.
    Vector3 Ear() => grace.EyeNow;

    // Ace at a point (his feet), standing on it. A move between the street and her house puts the camera with him (it would fly 900 m).
    void PutAce(Vector3 feet)
    {
        bool wasInside = house.InCell(movement.transform.position);
        bool was = capsule.enabled;
        capsule.enabled = false;
        float lift = capsule.height * .5f - capsule.center.y + .05f;
        movement.transform.position = feet + Vector3.up * lift;
        capsule.enabled = was;
        movement.ClearInput();
        if (wasInside != house.InCell(feet)) warpFrames = 3;
    }

    // E on her stoop and in through her street door, as a player does: the night's blink puts Ace just inside her front door in her
    // house, the house view on, the camera with him at once. From wherever on the street Ace is.
    IEnumerator InThroughHerDoor(string how)
    {
        if (house.InCell(view.AceFeet)) yield break;
        Vector3 stoop = Ground(house.door.DoorwayPoint + house.door.Outward * 1.0f);
        yield return Walk(new List<Vector3> { Ground(house.door.DoorwayPoint + house.door.Outward * 2.4f), stoop }, .25f, "to her stoop");
        yield return Until(() => house.AceOnStoop && house.DoorPromptShown && interactor.CurrentPrompt == house.DoorPrompt, 4f, $"on her stoop the way in is offered (\"{interactor.CurrentPrompt}\")");
        int letIns = house.LetIns, blinks = house.BlinksIn;
        Press();
        yield return Until(() => house.LetIns > letIns, 1f, "E: her street door opens for Ace");
        Vector3 inside = house.door.DoorwayPoint - house.door.Outward * 1.2f;
        float t0 = Time.realtimeSinceStartup;
        while (house.BlinksIn == blinks && Time.realtimeSinceStartup - t0 < 10f)
        {
            Steer(inside);
            yield return null;
        }
        movement.ScriptedInput = Vector2.zero;
        Check(house.BlinksIn > blinks, $"in through her street door, {how}: the blink takes Ace into her house ({house.BlinksIn - blinks} blink(s))");
        yield return Until(() => !NightCycle.Blinking, 3f, "the blink over");
        yield return Frames(3);
        Check(house.InCell(view.AceFeet) && house.Viewing && Near(house.Plan(view.AceFeet), (GraceHouse.FrontDoorX, GraceHomePlan.D - 1.6f, 0f), .5f),
            $"just inside her front door in her house (plan {P(house.Plan(view.AceFeet))}), the house view on");
    }

    // Out as a player goes: up to her front door from inside (it opens as he comes to it) and into it; the blink puts him on her stoop.
    IEnumerator OutThroughHerFrontDoor(string how)
    {
        int outs = house.BlinksOut;
        yield return Walk(new List<Vector3> { Cell(new Vector2(GraceHouse.FrontDoorX, GraceHomePlan.D - 1.0f)) }, .25f, $"to her front door, {how}");
        Vector3 beyond = W(GraceHouse.FrontDoorX, GraceHomePlan.D + .6f);
        float t0 = Time.realtimeSinceStartup;
        while (house.BlinksOut == outs && Time.realtimeSinceStartup - t0 < 8f)
        {
            Steer(beyond);
            yield return null;
        }
        movement.ScriptedInput = Vector2.zero;
        Check(house.BlinksOut > outs, $"out through her front door, {how}: the blink puts Ace on her stoop ({house.BlinksOut - outs} blink(s))");
        yield return Until(() => !NightCycle.Blinking, 3f, "the blink over");
        yield return Frames(3);
        Check(!house.InCell(view.AceFeet) && house.AceOnStoop, $"on her stoop, {Flat(view.AceFeet - house.door.DoorwayPoint).magnitude:0.0} m out from her street door");
    }

    // The way a player steers: a direction on screen, turned by the camera's yaw.
    void Steer(Vector3 target)
    {
        Vector3 to = Flat(target - movement.transform.position);
        if (to.sqrMagnitude < 1e-6f) { movement.ScriptedInput = Vector2.zero; return; }
        Vector3 local = Quaternion.Euler(0f, -view.MovementYaw, 0f) * to.normalized;
        movement.ScriptedInput = new Vector2(local.x, local.z);
    }

    // shootWhen / shoot (playtest 4): a photo on the way, the first frame shootWhen holds (a ring up), Ace still walking.
    IEnumerator Walk(List<Vector3> points, float radius, string what, Func<bool> giveUp = null, Func<bool> shootWhen = null, string shoot = null)
    {
        bool shot = shoot == null;
        for (int i = 0; i < points.Count; i++)
        {
            Vector3 target = points[i];
            float deadline = Time.realtimeSinceStartup + 12f;
            bool reached = false;
            while (Time.realtimeSinceStartup < deadline)
            {
                if (giveUp != null && Safe(giveUp)) { movement.ScriptedInput = Vector2.zero; yield break; }
                Vector3 p = movement.transform.position;
                Vector2 to = new Vector2(target.x - p.x, target.z - p.z);
                if (to.magnitude <= radius) { reached = true; break; }
                Steer(target);
                if (!shot && shootWhen != null && Safe(shootWhen))
                {
                    shot = true;
                    yield return Photo(shoot);
                    continue;
                }
                yield return null;
            }
            movement.ScriptedInput = Vector2.zero;
            if (!reached)
            {
                Check(false, $"{what}: stuck short of {Where(target)} (at {Where(movement.transform.position)})");
                yield break;
            }
        }
        Note(what);
        if (!shot) Note($"(no photo '{shoot}': what it waited for never showed on the way)");
    }

    void Press() => movement.SendMessage("OnInteract", SendMessageOptions.DontRequireReceiver);

    // The ground under a world point (the night's solid pavement, her steps), looked for from just above it.
    static Vector3 Ground(Vector3 at)
    {
        if (Physics.Raycast(at + Vector3.up * 2f, Vector3.down, out RaycastHit hit, 4f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            at.y = hit.point.y;
        return at;
    }

    // ================================================================== photos

    // A photo of her in her house from the house view, Ace standing at a post out of her sight (vetted against her plan: behind a wall, a
    // floor or her back, and in the dark), and in first person looking at her if asked; then Ace goes back where he was.
    IEnumerator InsidePhoto(string name, Vector3 post, bool firstPerson)
    {
        Vector3 back = view.AceFeet;
        int notices = grace.Notices;
        float mark = grace.Mark;
        bool sneaking = movement.ScriptedSneak == true;
        PutAce(post);
        yield return Seconds(1.2f);
        yield return Photo(name);
        if (firstPerson && grace.Body != null) yield return FirstPersonPhoto(name + "-first-person", grace.Body.position + Vector3.up * 1.2f);
        Check(grace.Notices == notices && grace.Mark <= mark + .02f && grace.Catches == 0,
            $"{name}: Ace at the photo's post (plan {P(house.Plan(post))}, {LitThere(post)}) was out of her sight and hearing (her mark {grace.Mark:0.00}; {grace.Doing})");
        PutAce(back);
        movement.ScriptedSneak = sneaking;
        yield return Seconds(.4f);
    }

    // First person (V), looking at a point, a moment for the view to settle, a photo, and back to the view as it was.
    IEnumerator FirstPersonPhoto(string name, Vector3 target)
    {
        if (!view.SetFirstPerson(true)) { Check(false, $"Ace can look in first person ({name})"); yield break; }
        Vector3 d = target - view.EyePoint;
        view.LookTo(Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, -Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg);
        yield return Seconds(1.1f);
        yield return Photo(name);
        view.SetFirstPerson(false);
        yield return Seconds(.7f);
    }

    IEnumerator Photo(string name)
    {
        yield return new WaitForEndOfFrame();
        Texture2D shot = ScreenCapture.CaptureScreenshotAsTexture();
        ReviewScreen.Scan(shot, folder, name);   // Review 2: the words in this photo, measured (reads the shot only; never throws)
        photos++;
        File.WriteAllBytes(Path.Combine(folder, name + ".jpg"), shot.EncodeToJPG(88));
        Destroy(shot);
        report.AppendLine($"{Time.realtimeSinceStartup - started,6:0.0}s  photo {name}.jpg ({(view != null && view.FirstPersonSelected ? "first person" : house != null && house.Viewing ? "the house view" : "the street's view")})");
    }

    // ================================================================== what's on screen

    int Bays() => night.Homes != null ? night.Homes.LitOn(house.house, 1) : -1;
    int BaysAll() => night.Homes != null ? night.Homes.RoomsOn(house.house, 1) : -1;
    bool NetsLit() => house.StreetNets != null && house.StreetNetsGlow.maxColorComponent > .05f;
    string NetsGlow()
    {
        Color c = house.StreetNetsGlow;
        return house.StreetNets == null ? "no nets" : $"glow {c.r:0.00}, {c.g:0.00}, {c.b:0.00}";
    }

    bool IsShut(string door) => house.Door(door) == null || house.Door(door).IsShut;

    string DoorNow(string name)
    {
        GraceHomeDoor d = house.Door(name);
        return d == null ? "not built" : d.Moving ? "swinging" : d.IsShut ? "shut" : d.IsOpen ? "open" : "ajar";
    }

    string Clock() => GraceNight.Clock(night.Hour);
    static string Clock(float hour) => GraceNight.Clock(hour);

    // By day the clock is under the HUD's sign (HudCorners, playtest 3 session 3); at night it's the clock line, top right.
    // The HUD's window writes a long weekday short when its sill is narrow ("Sat · Day 6": HudWindow.Shorter); either names the day.
    bool HudNamesTheDay(int day)
    {
        string line = HudClock(), label = Weekdays.Label(day);
        return line.Contains(label) || line.Contains(HudWindow.Shorter(label));
    }

    string HudClock()
    {
        if (HudCorners.Instance != null && HudCorners.Instance.Showing) return HudCorners.Instance.ClockLine;
        ShopUI hud = FindAnyObjectByType<ShopUI>();
        TMP_Text clock = Field<TMP_Text>(hud, "clockText");
        return clock != null && clock.gameObject.activeInHierarchy ? clock.text ?? "" : "";
    }

    string Caption()
    {
        TMP_Text title = Field<TMP_Text>(NightCycle.Instance, "title");
        return title != null ? title.text ?? "" : "";
    }

    static T Field<T>(object owner, string name) where T : class
    {
        if (owner == null) return null;
        for (Type type = owner.GetType(); type != null; type = type.BaseType)
        {
            FieldInfo field = type.GetField(name, Any);
            if (field != null) return field.GetValue(owner) as T;
        }
        return null;
    }

    // ================================================================== plumbing

    IEnumerator Until(Func<bool> condition, float seconds, string what)
    {
        float until = Time.realtimeSinceStartup + seconds;
        while (!Safe(condition) && Time.realtimeSinceStartup < until) yield return null;
        lastWait = Safe(condition);
        Check(lastWait, what + (lastWait ? "" : $" (gave up after {seconds:0} s; {(grace != null ? grace.Doing : "")})"));
    }

    static bool Safe(Func<bool> condition)
    {
        try { return condition(); }
        catch (Exception) { return false; }
    }

    static IEnumerator Seconds(float seconds)
    {
        float until = Time.realtimeSinceStartup + seconds;
        while (Time.realtimeSinceStartup < until) yield return null;
    }

    static IEnumerator Frames(int count)
    {
        int target = Time.frameCount + count;
        while (Time.frameCount < target) yield return null;
    }

    void Check(bool ok, string what)
    {
        checks++;
        if (!ok) failures++;
        report.AppendLine($"{Time.realtimeSinceStartup - started,6:0.0}s  {(ok ? "PASS" : "FAIL")}  {what}");
    }

    void Note(string what) => report.AppendLine($"{Time.realtimeSinceStartup - started,6:0.0}s  note  {what}");

    static string Where(Vector3 p) => $"({p.x:0.00}, {p.z:0.00})";
    static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);

    void Finish()
    {
        recording = false;
        if (upFrames > 0)
            Check(darkUpLongest < .25f, $"while she was up in her house ({upFrames} frames) it was never dark from the street for a quarter of a second " +
                                        $"({darkUpFrames} dark frame(s), the longest stretch {darkUpLongest:0.00} s{(longestDarkUp.Length > 0 ? ": " + longestDarkUp : "")}; " +
                                        "QA's M1 and m2, the lead's call)");
        if (movement != null) { movement.ScriptedInput = null; movement.ScriptedSneak = null; }
        if (night != null) night.ClockHeld = false;
        if (grace != null && windowSecondsBefore >= 0f) grace.windowSeconds = windowSecondsBefore;
        if (house != null) foreach (string lamp in lampsSwitchedByTheLab.ToArray()) house.SetLamp(lamp, false);
        lampsSwitchedByTheLab.Clear();
        // The lab rule (1 Nov 2026): a warning or an error logged while the check ran fails it (LabConsole; the engine's notes pass).
        if (console != null)
        {
            Check(console.Clean, console.Verdict());
            foreach (string line in console.Lines()) Note("console: " + line);
        }
        report.AppendLine();
        report.AppendLine("Her night as it happened (the frame-by-frame record):");
        foreach (Moment m in timeline) report.AppendLine($"  {Clock(m.hour),9}  {m.what} ({m.room})");
        report.AppendLine();
        if (grace != null) report.AppendLine(grace.Describe());
        if (NightCycle.Instance != null) report.AppendLine(NightCycle.Instance.Describe());
        if (night != null && night.Homes != null) report.AppendLine(night.Homes.Describe(night.Hour));
        report.AppendLine($"{checks} checks, {failures} failed; {photos} photos; {Time.realtimeSinceStartup - started:0} s.");
        string text = report.ToString();
        try { File.WriteAllText(Path.Combine(folder, "report.txt"), text); }
        catch (Exception e) { Debug.LogWarning("[Grace at home check] Could not write the report: " + e.Message); }
        if (failures == 0) Debug.Log($"[Grace at home check] All {checks} checks passed. {folder}\n{text}");
        else Debug.LogError($"[Grace at home check] {failures} of {checks} checks FAILED. {folder}\n{text}");
        Destroy(gameObject);
    }

    // The lab rule (1 Nov 2026, LabConsole): every warning and error logged while the check runs is heard, from the start.
    LabConsole console;
    void OnEnable() { if (console == null) console = new LabConsole("[Grace at home check]"); }

    void OnDestroy()
    {
        if (movement != null) { movement.ScriptedInput = null; movement.ScriptedSneak = null; }
        if (console != null) { console.Dispose(); console = null; }
    }
}
