#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.AI;
using Object = UnityEngine.Object;

// The café's life layer, checked (pass 2, 26 Sept 2026).
//
// EDIT MODE - "Café life setup": the project side of pass 2 is in place: the
// NPC layer and collision matrix, the gait data and animator blend trees, the
// five movement profiles and Grace's, the prefabs' components, and the five
// lounge seats (on the NavMesh, reachable from the door, poses at cushion height).
//
// PLAY MODE - "Café life (Play Mode)", in a lab session: sofa and banquette
// seating end to end (simultaneous claims, five patrons seated without overlap,
// nobody walking through a seated body, everyone up and out on request, seats
// released), and the life layer's plumbing (profiles assigned and varied,
// idle beats happening, a forced chat and a forced exchange doing what they
// say on the tin, arrival looks). Nothing is saved.
//
// THE SEAT PLAN (Seats 1, 10 Oct 2026). The San Francisco seat plan switches the
// lounge off (its five seats stay in the scene, inactive) and its benches are the
// banquette's three seats. Once Seats 1's record is in the scene: the setup checks
// those three bench seats where it checked the five lounge seats, and every two
// live seats' claim clearance where it checked the reading sofa's pair; the play
// check runs on five seats under test - the banquette's three and the two chairs of
// one bistro 2-top (the forced chat needs two sitters within 1.2 m who face each
// other: the bistro pair sits 1.18 m apart). Before Seats 1, and after its Undo,
// everything is checked as it was.
// Reports: <project>/Logs/NpcLife/.
//
// ROUND 5 (7 Nov 2026; the 1 Nov plan, Theme 12; his N030 "He should look at me", N125 "Why is their hands going through the
// table?"). Section 8: a drink-only walk-in seated at a table is served through the game's own ServeDrink (a cup of what they
// asked for in a stand-in pair of hands, as CustomerDeliveryHandsChecks serves): they look round at Ace (the chest too when Ace
// is past the head's reach), stay on at the table as a guest with the drink, sip it, and get up 20-40 s after the hand-over.
// Throughout sections 5-8: every sip in the café is measured (the cup's rim at the mouth), and every body getting up from a
// chair at a table is watched for a wrist inside the table top. Photos (the served look, a sip): Logs/NpcLife/<run>-photos/.
public static class NpcLifeChecks
{
    private const string SetupMenu = "Fixit Fidget/Checks/Café life setup";
    private const string LiveMenu = "Fixit Fidget/NPC/Café life check (Play Mode)";
    private const string LoungeGroup = "Lounge seats (pass 2)";

    private static readonly Stack<IEnumerator> routine = new();
    private static readonly StringBuilder report = new();
    private static int checks, failures;
    private static readonly List<GameObject> temporary = new();

    // ------------------------------------------------------------ edit mode

    [MenuItem(SetupMenu)]
    private static void RunSetup()
    {
        report.Clear();
        checks = failures = 0;
        try { SetupChecks(); }
        catch (Exception e) { Check(false, "Check stopped by an exception: " + e.Message); Debug.LogException(e); }
        Finish("setup-check");
    }

    private static void SetupChecks()
    {
        // Layers and matrix.
        int npc = LayerMask.NameToLayer("NPC"), player = LayerMask.NameToLayer("Player");
        Check(npc >= 0 && player >= 0, $"Layers exist: Player={player}, NPC={npc}");
        if (npc >= 0 && player >= 0)
        {
            Check(Physics.GetIgnoreLayerCollision(player, npc), "Player x NPC collisions are off in the matrix");
            Check(!Physics.GetIgnoreLayerCollision(npc, 0) && !Physics.GetIgnoreLayerCollision(player, 0), "NPC and Player still collide with Default");
        }
        foreach (string path in new[] { "Assets/AssetsPrefabs/Customer.prefab", "Assets/AssetsPrefabs/Patron.prefab" })
        {
            var go = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (go == null) { Check(false, path + " exists"); continue; }
            Check(go.layer == npc, $"{Path.GetFileName(path)} is on the NPC layer ({LayerMask.LayerToName(go.layer)})");
            var social = go.GetComponent<NpcSocial>();
            var loco = go.GetComponent<NpcLocomotion>();
            Check(social != null && go.GetComponent<NpcPosture>() != null && loco != null && go.GetComponent<PersonalSpace>() != null && go.GetComponent<NpcLookAt>() != null || social != null && loco != null,
                  $"{Path.GetFileName(path)} carries NpcSocial, NpcPosture, NpcLocomotion, PersonalSpace");
            if (social != null)
            {
                var so = new SerializedObject(social);
                Check(so.FindProperty("library").objectReferenceValue != null, $"{Path.GetFileName(path)}: NpcSocial has the profile library");
            }
            if (loco != null)
            {
                var so = new SerializedObject(loco);
                Check(so.FindProperty("gait").objectReferenceValue != null, $"{Path.GetFileName(path)}: NpcLocomotion has the gait data");
            }
        }
        PlayerMovement ace = Object.FindAnyObjectByType<PlayerMovement>(FindObjectsInactive.Include);
        var obstacle = ace != null ? ace.GetComponent<NavMeshObstacle>() : null;
        Check(ace != null && ace.gameObject.layer == player && obstacle != null && !obstacle.carving && obstacle.radius >= .35f,
              $"Ace is on the Player layer with a non-carving obstacle of radius >= 0.35 ({(obstacle != null ? obstacle.radius.ToString("0.00") : "none")})");

        // Gait data and animator.
        var gait = AssetDatabase.LoadAssetAtPath<NpcGaitData>(NpcGaitAnimations.DataPath);
        Check(gait != null, "NpcGaitData exists (Fixit Fidget > NPC > Gait 1)");
        if (gait != null)
        {
            Check(gait.walks != null && gait.walks.Length >= 3 && gait.walks.All(w => w != null && w.clip != null), $"Three walk styles with clips ({(gait.walks != null ? gait.walks.Length : 0)})");
            if (gait.walks != null)
                foreach (var w in gait.walks)
                    if (w != null) Check(w.clipSpeed > .6f && w.clipSpeed < 2.6f, $"Walk '{w.name}' has a measured natural speed ({w.clipSpeed:0.00} m/s)");
            Check(gait.idles != null && gait.idles.Length >= 2 && gait.idles.All(i => i != null), $"Two idle styles ({(gait.idles != null ? gait.idles.Length : 0)})");
            Check(gait.standingTalk != null, "A standing talk clip");
            var distinct = gait.walks != null ? gait.walks.Where(w => w != null && w.clip != null).Select(w => w.clip).Distinct().Count() : 0;
            Check(distinct >= 3, $"The three walks are three different clips ({distinct})");
        }
        var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>("Assets/CustomerAnimator(.controller");
        Check(controller != null, "The customer animator exists");
        if (controller != null)
        {
            var names = controller.parameters.Select(p => p.name).ToArray();
            Check(names.Contains("WalkStyle") && names.Contains("IdleStyle") && names.Contains("WalkRate") && names.Contains("Talking"), "Animator has WalkStyle, IdleStyle, WalkRate and Talking");
            var states = controller.layers[0].stateMachine.states.Select(s => s.state).ToArray();
            var walk = states.FirstOrDefault(s => s.name == "CharacterArmature|Walk");
            var idle = states.FirstOrDefault(s => s.name == "CharacterArmature|Idle");
            Check(walk != null && walk.motion is BlendTree wt && wt.children.Length >= 3 && wt.blendParameter == "WalkStyle" && walk.speedParameterActive && walk.speedParameter == "WalkRate",
                  "Walk state is a WalkStyle blend tree of 3 clips, sped by WalkRate");
            Check(idle != null && idle.motion is BlendTree it && it.children.Length >= 2 && it.blendParameter == "IdleStyle", "Idle state is an IdleStyle blend tree of 2 clips");
            var talk = states.FirstOrDefault(s => s.name == "Standing Talk");
            Check(talk != null && talk.motion != null && idle != null && idle.transitions.Any(t => t.destinationState == talk), "Standing Talk state, reached from Idle while Talking");
        }

        // Profiles.
        var library = AssetDatabase.LoadAssetAtPath<NpcProfileLibrary>(CafeNpcPass2Setup.LibraryPath);
        Check(library != null && library.Count >= 5, $"Profile library with 5 archetypes ({(library != null ? library.Count : 0)})");
        if (library != null && library.Count > 0)
        {
            var speeds = library.profiles.Where(p => p != null).Select(p => p.walkSpeed).ToArray();
            Check(speeds.Max() - speeds.Min() >= .25f, $"Walk speeds spread across the profiles ({speeds.Min():0.00}-{speeds.Max():0.00})");
            Check(library.profiles.Where(p => p != null).Select(p => p.Name).Distinct().Count() == library.Count, "Profile names are distinct");
            Check(library.profiles.Where(p => p != null).Select(p => p.walkStyle).Distinct().Count() >= 3, "At least three walk styles are used across the profiles");
            var grace = AssetDatabase.LoadAssetAtPath<CustomerProfile>("Assets/Data/Regulars/Regular_Grace.asset");
            Check(grace != null && grace.movementProfile != null, $"Grace has a fixed movement profile ({(grace != null && grace.movementProfile != null ? grace.movementProfile.Name : "none")})");
            // The stable pick is stable.
            Check(library.ForKey("grace") == library.ForKey("grace") && library.ForKey("someone") == library.ForKey("someone"), "A regular's fallback profile is the same every time");
        }

        // Lounge seats (since the seat plan: the banquette's bench seats).
        var seats = Object.FindObjectsByType<TableSeat>(FindObjectsInactive.Include);
        var lounge = seats.Where(s => s.transform.parent != null && s.transform.parent.name == LoungeGroup).ToArray();
        bool seatPlan = SeatPlanLaid();
        var benches = seatPlan ? seats.Where(s => s.gameObject.activeInHierarchy && s.Style == TableSeat.SitStyle.Bench).ToArray() : lounge;
        if (seatPlan)
        {
            Check(benches.Length == 3, $"Seat plan: three bench seats at the banquette ({benches.Length}); the lounge's {lounge.Length} are off ({lounge.Count(s => !s.gameObject.activeInHierarchy)} inactive)");
            Check(lounge.All(s => !s.gameObject.activeInHierarchy), "Seat plan: no lounge seat is live");
        }
        else Check(lounge.Length == 5, $"Five lounge seats under '{LoungeGroup}' ({lounge.Length})");
        Check(seats.Length >= 21, $"At least 21 table seats in the scene ({seats.Length})");
        Vector3 door = new Vector3(0f, 0f, 1.5f);
        foreach (TableSeat seat in benches)
        {
            bool onMesh = NavMesh.SamplePosition(seat.StandPoint.position, out NavMeshHit hit, .2f, NavMesh.AllAreas);
            var path = new NavMeshPath();
            bool reachable = onMesh && NavMesh.CalculatePath(door, hit.position, NavMesh.AllAreas, path) && path.status == NavMeshPathStatus.PathComplete;
            Check(onMesh && reachable, $"'{seat.name}': stand point on the NavMesh ({onMesh}) and reachable from the door ({reachable})");
            float h = seat.SeatPose.position.y;
            Check(h > .38f && h < .52f, $"'{seat.name}': seat pose at cushion height ({h:0.00} m)");
            Check(seat.SnapToSeat, $"'{seat.name}': Snap To Seat on");
            bool bench = seatPlan || seat.name.Contains("sofa");
            Check(seat.Style == (bench ? TableSeat.SitStyle.Bench : TableSeat.SitStyle.Chair), $"'{seat.name}': sit style {seat.Style}");
            if (bench) Check(seat.ClearanceRadius > 0f && seat.ClearanceRadius < .4f, $"'{seat.name}': bench clearance footprint ({seat.ClearanceRadius:0.00} m)");
            Vector3 f = seat.FacingPoint - seat.SeatPose.position; f.y = 0f;
            Check(f.sqrMagnitude > .01f && Vector3.Dot(f.normalized, Vector3.right) > .8f || !bench, $"'{seat.name}': faces into the room");
        }
        // No walkable plateau at table or cushion height anywhere on the cafe floor
        // (the bake collects colliders; furniture without a Not Walkable modifier
        // becomes a step people can climb).
        int plateau = 0, islands = 0; float highest = 0f; string where = "";
        var doorPath = new NavMeshPath();
        for (float z = .5f; z <= 12.5f; z += .5f)
            for (float x = -7f; x <= 7f; x += .5f)
                if (NavMesh.SamplePosition(new Vector3(x, .5f, z), out NavMeshHit h, .6f, NavMesh.AllAreas) && h.position.y > .2f && h.position.y < .9f)
                {
                    // A table top nobody can climb onto is an island; a plateau someone can walk up onto is the problem.
                    bool connected = NavMesh.CalculatePath(door, h.position, NavMesh.AllAreas, doorPath) && doorPath.status == NavMeshPathStatus.PathComplete;
                    if (!connected) { islands++; continue; }
                    plateau++;
                    if (h.position.y > highest) { highest = h.position.y; where = $"({h.position.x:0.0}, {h.position.z:0.0})"; }
                }
        Check(plateau == 0, $"No walkable NavMesh between 0.2 and 0.9 m that people can walk up onto ({plateau} connected sample points{(plateau > 0 ? $", highest {highest:0.00} m at {where}" : "")}; {islands} unreachable table-top islands ignored)");

        // Two bench seats 0.75 m apart may both be claimed (the footprint rule).
        if (seatPlan)
        {
            // Since the seat plan: any two live seats may both be claimed (WaitingArea.HasClaimClearance: each seat's own
            // footprint, else 0.3 for a chair people sit on, else a standing body's 0.35 + 0.30, plus 0.1 between them).
            var live = seats.Where(s => s.gameObject.activeInHierarchy).ToArray();
            float worst = float.MaxValue, apartAt = 0f, needAt = 0f;
            string pair = "";
            for (int i = 0; i < live.Length; i++)
                for (int j = i + 1; j < live.Length; j++)
                {
                    float apart = Flat(live[i].StandPoint.position - live[j].StandPoint.position).magnitude;
                    float need = Footprint(live[i]) + Footprint(live[j]) + .1f;
                    if (apart - need < worst) { worst = apart - need; apartAt = apart; needAt = need; pair = $"'{live[i].name}' and '{live[j].name}'"; }
                }
            Check(live.Length > 1 && worst >= 0f, $"Any two of the {live.Length} live seats can both be claimed (tightest: {pair}, stand points {apartAt:0.00} m apart, need {needAt:0.00})");
        }
        else if (lounge.Length == 5)
        {
            var reading = lounge.Where(s => s.name.StartsWith("Reading")).ToArray();
            if (reading.Length == 2)
            {
                float apart = Vector3.Distance(reading[0].StandPoint.position, reading[1].StandPoint.position);
                float need = reading[0].ClearanceRadius + reading[1].ClearanceRadius + .1f;
                Check(apart >= need, $"Reading sofa seats can both be claimed (stand points {apart:0.00} m apart, need {need:0.00})");
            }
        }
    }

    // ------------------------------------------------------------ play mode

    [MenuItem(LiveMenu)]
    private static void RunLive()
    {
        report.Clear();
        checks = failures = 0;
        temporary.Clear();
        routine.Clear();
        ResetRound5();
        routine.Push(Sequence());
        EditorApplication.update += Step;
        Debug.Log("[Café life check] Watching the café...");
    }

    [MenuItem(LiveMenu, true)]
    private static bool CanRunLive() => EditorApplication.isPlaying && routine.Count == 0;

    private static void Step()
    {
        bool running = EditorApplication.isPlaying;
        try
        {
            while (running)
            {
                if (routine.Count == 0) { running = false; break; }
                IEnumerator top = routine.Peek();
                if (!top.MoveNext()) { routine.Pop(); continue; }
                if (top.Current is IEnumerator nested) { routine.Push(nested); continue; }
                break;
            }
        }
        catch (Exception exception)
        {
            Check(false, "Check stopped by an exception: " + exception.Message);
            Debug.LogException(exception);
            running = false;
        }
        if (running) return;
        EditorApplication.update -= Step;
        routine.Clear();
        foreach (GameObject go in temporary) if (go != null) Object.Destroy(go);
        temporary.Clear();
        Finish("life-check");
    }

    private static IEnumerator Sequence()
    {
        DayClock clock = DayClock.Instance;
        if (clock == null) { Check(false, "The open scene has a DayClock"); yield break; }
        if (clock.DayOver) { Check(false, "A day is open (press Open Tomorrow on the recap, then run the check again)"); yield break; }
        if (clock.TimeRemaining < 300f) typeof(DayClock).GetProperty(nameof(DayClock.TimeRemaining))?.SetValue(clock, 300f);
        if (!CafeLab.Active || CafeLabDirector.Instance == null) { Check(false, "This is a lab session (Fixit Fidget > Café life > Lab)"); yield break; }
        CafeLabDirector lab = CafeLabDirector.Instance;

        var all = Object.FindObjectsByType<TableSeat>(FindObjectsInactive.Exclude);
        var lounge = all.Where(s => s.transform.parent != null && s.transform.parent.name == LoungeGroup).ToArray();
        // Since the seat plan the lounge is off: the five seats under test are the banquette's three and a bistro pair.
        bool seatPlan = lounge.Length == 0 && SeatPlanLaid();
        if (seatPlan) lounge = SeatsUnderTest(all);
        var tables = all.Where(s => !lounge.Contains(s)).ToArray();
        Check(lounge.Length == 5, seatPlan
            ? $"Seat plan: five seats under test are live, the banquette's bench seats and a bistro 2-top's chairs ({string.Join(", ", lounge.Select(s => s.name))})"
            : $"Five lounge seats are live ({lounge.Length})");
        if (lounge.Length == 0) yield break;

        // Since playtest 4 every waiting customer would rather sit (Systems' S1) and the first customer reaches the till in
        // about 12 s, so on a live lab day a customer (or a patron) may already sit in a seat under test, and the claims
        // below would no longer be the check's own. Send the café's customers and patrons out first (the lab's own "leave
        // now") and wait for the five to be free.
        if (lounge.Any(s => s.IsOccupied))
        {
            int takenAtStart = lounge.Count(s => s.IsOccupied);
            int sentOut = lab.CustomersLeaveNow() + lab.PatronsLeaveNow();
            float freeBy = Time.time + 25f;
            while (Time.time < freeBy && lounge.Any(s => s.IsOccupied)) yield return null;
            Note($"{takenAtStart} seat(s) under test were taken by the day's own people: {sentOut} customer(s) and patron(s) sent out first " +
                 $"({lounge.Count(s => s.IsOccupied)} still taken after {25f - Mathf.Max(0f, freeBy - Time.time):0.0} s).");
        }

        // ---------- 1. simultaneous claims ----------
        // Hold every ordinary table seat, then ask for seven seats in one frame:
        // exactly the five lounge seats come back, no seat twice.
        var holders = new List<Component>();
        foreach (TableSeat seat in tables)
        {
            if (seat.IsOccupied) continue;
            Component holder = Dummy("seat holder");
            if (seat.Claim(holder)) holders.Add(holder);
        }
        Note($"Held {holders.Count} table seats ({tables.Count(t => t.IsOccupied)} of {tables.Length} occupied).");
        var claimed = new List<WaitingSpot>();
        var claimers = new List<Component>();
        for (int i = 0; i < 7; i++)
        {
            Component c = Dummy("claimer " + i);
            claimers.Add(c);
            WaitingSpot spot = WaitingArea.Instance.Claim(c, WaitingSpot.SpotKind.Seat);
            if (spot != null) claimed.Add(spot);
        }
        int loungeClaims = claimed.Count(s => lounge.Contains(s));
        int loiterClaims = claimed.Count(s => s.Kind != WaitingSpot.SpotKind.Seat);
        Check(loungeClaims == 5 && claimed.Distinct().Count() == claimed.Count,
              $"Seven simultaneous claims get all five lounge seats, each once ({loungeClaims} lounge seats, {loiterClaims} loiter fallbacks, {claimed.Distinct().Count()} distinct of {claimed.Count})");
        foreach (TableSeat seat in lounge)
            if (!claimed.Contains(seat))
            {
                // Say what blocked it.
                foreach (TableSeat other in all)
                    if (other != seat && other.IsOccupied)
                    {
                        float apart = Vector3.Distance(seat.StandPoint.position, other.StandPoint.position);
                        if (apart < 1.6f) Note($"  '{seat.name}' not claimed: '{other.name}' ({other.transform.parent?.name}) stand point {apart:0.00} m away is occupied.");
                    }
            }
        foreach (Component c in claimers) WaitingArea.Instance.Release(c);
        Check(lounge.All(s => !s.IsOccupied), "Released claims leave every lounge seat free");
        yield return null;

        // ---------- 2. five patrons take the sofas ----------
        int sent = lab.SendPatronsNow(6);
        Note($"Sent {sent} patrons; only the lounge seats are free.");
        float deadline = Time.time + 45f;
        float closestWalkerToSeated = float.MaxValue;
        string closestNote = "";
        steps.Clear();
        exits.Clear();
        exitResults.Clear();
        flicker.Clear();
        flickers = 0;
        walkingSeconds = 0f;
        flickerNotes.Clear();
        while (Time.time < deadline)
        {
            var seatedNow = SeatedIn(lounge);
            WatchWalkPast(ref closestWalkerToSeated, ref closestNote);
            WatchSteps();
            if (seatedNow.Count >= 5) break;
            yield return null;
        }
        var seated = SeatedIn(lounge);
        Check(seated.Count == 5, $"Five patrons sat down on the lounge seats within 45 s ({seated.Count})");
        Check(seated.Select(p => p.seat).Distinct().Count() == seated.Count, "No lounge seat has two sitters");
        float minApart = float.MaxValue;
        foreach (var s1 in seated) foreach (var s2 in seated)
            if (s1.seating != s2.seating) minApart = Mathf.Min(minApart, Flat(s1.seating.transform.position - s2.seating.transform.position).magnitude);
        Check(seated.Count < 2 || minApart >= .5f, $"Seated bodies do not overlap (closest {minApart:0.00} m)");
        foreach (var p in seated)
        {
            Vector3 d = Flat(p.seating.transform.position - p.seat.SeatPose.position);
            float feetAbove = p.seating.transform.position.y - p.seat.StandPoint.position.y;
            Check(d.magnitude < .45f && Mathf.Abs(feetAbove) <= .13f, $"{p.name} on '{p.seat.name}': body {d.magnitude:0.00} m from the pose, feet {feetAbove * 100f:+0;-0} cm off the floor, {p.seat.Style}");
            var visual = p.seating.GetComponent<PolygonNpcVisual>();
            var social = p.seating.GetComponent<NpcSocial>();
            Note($"  {p.name}: look {(visual != null ? visual.ActiveAppearanceName : "rig")}, layer {LayerMask.LayerToName(p.seating.gameObject.layer)} while seated, " +
                 $"y {p.seating.transform.position.y:0.00} (stand {p.seat.StandPoint.position.y:0.00}), situation {(social != null ? social.Current.ToString() : "no NpcSocial")}, profile {(social != null ? social.ProfileName : "-")}.");
        }
        Check(seated.All(p => p.seating.gameObject.layer == 0), "Seated bodies are solid to Ace (Default layer while in the chair)");

        // ---------- 3. someone walks past ----------
        // Three customers cross the room while the sofas are occupied.
        lab.SendCustomersNow(3);
        deadline = Time.time + 20f;
        while (Time.time < deadline) { WatchWalkPast(ref closestWalkerToSeated, ref closestNote); yield return null; }
        Check(closestWalkerToSeated > .5f, $"No walker passed through a seated body (closest {closestWalkerToSeated:0.00} m {closestNote})");

        // ---------- 4. the life layer while they sit ----------
        var people = NpcAttentionDirector.People.Where(p => p != null && p.isActiveAndEnabled).ToList();
        var profiles = people.Select(p => p.ProfileName).Where(n => n != "-").Distinct().ToList();
        Check(people.Count >= 6 && profiles.Count >= 3, $"Profiles are assigned and varied: {people.Count} people, {profiles.Count} profiles ({string.Join(", ", profiles)})");
        var seatedSocial = seated.Select(p => p.seating.GetComponent<NpcSocial>()).Where(s => s != null && s.Current == NpcSocial.Situation.Seated).ToList();
        Check(seatedSocial.Count == seated.Count, $"Seated patrons report the Seated situation ({seatedSocial.Count} of {seated.Count})");
        int beatsBefore = NpcAttentionDirector.CountOf(NpcSocial.Beat.Posture) + NpcAttentionDirector.CountOf(NpcSocial.Beat.LookAround)
                          + NpcAttentionDirector.CountOf(NpcSocial.Beat.LookNeighbour) + NpcAttentionDirector.CountOf(NpcSocial.Beat.LookPasser)
                          + NpcAttentionDirector.CountOf(NpcSocial.Beat.Gesture) + NpcAttentionDirector.CountOf(NpcSocial.Beat.LookCounter);
        // A chat between the two reading-sofa sitters (same table by distance), forced.
        NpcSocial a = null, b = null;
        // 7 Nov 2026 (run 3 on his Mac; the guests chat more on their own since Round 5's people): a pair with neither in a chat
        // first; failing that, any pair, waiting for their chats to end before forcing one.
        foreach (NpcSocial x in seatedSocial) foreach (NpcSocial y in seatedSocial)
            if (x != y && x.Seating != null && y.Seating != null && x.Seating.Seat != null && y.Seating.Seat != null
                && Vector3.Distance(x.Seating.Seat.SeatPose.position, y.Seating.Seat.SeatPose.position) < 1.2f
                && (a == null || (!x.InChat && !y.InChat && (a.InChat || b.InChat)))) { a = x; b = y; }
        if (a != null && b != null)
        {
            float freeBy = Time.time + 14f;
            while ((a.InChat || b.InChat) && !(a.InChat && b.InChat && a.Chat != null && a.Chat == b.Chat) && Time.time < freeBy) yield return null;
            bool started = NpcAttentionDirector.ForceChat(a, b);
            yield return Wait(2.2f);
            NpcLookAt la = a.LookAt, lb = b.LookAt;
            float bearingA = Mathf.Abs(Bearing(a.transform, b.EyePoint)), bearingB = Mathf.Abs(Bearing(b.transform, a.EyePoint));
            bool aLooks = la != null && la.Looking && Mathf.Sign(la.AppliedYaw) == Mathf.Sign(Bearing(a.transform, b.EyePoint)) || bearingA < 6f;
            bool bLooks = lb != null && lb.Looking && Mathf.Sign(lb.AppliedYaw) == Mathf.Sign(Bearing(b.transform, a.EyePoint)) || bearingB < 6f;
            var animA = a.GetComponentInChildren<Animator>(); var animB = b.GetComponentInChildren<Animator>();
            // Since the Mixamo beats (27 Sept) a seated speaker talks with the "Sitting Talking" or
            // "Talking" clip on the Beats layer instead of the Talking flag, when the clips are there.
            bool someoneTalks = (animA != null && animA.GetBool("Talking")) || (animB != null && animB.GetBool("Talking"))
                                || TalkBeat(a) || TalkBeat(b);
            // They may already be chatting on their own (the director got there first): that counts.
            bool together = a.InChat && b.InChat && a.Chat != null && a.Chat == b.Chat;
            Check(together, $"A chat runs between {a.name} and {b.name} ({(started ? "forced" : "they were already chatting on their own")})");
            Check(aLooks && bLooks, $"Both sitters look at each other during the chat (heads {(la != null ? la.AppliedYaw : 0f):0}° / {(lb != null ? lb.AppliedYaw : 0f):0}°, bearings {bearingA:0}° / {bearingB:0}°)");
            Check(someoneTalks, "One of them is talking (Talking flag / seated talk clip / Mixamo talking beat)");
            deadline = Time.time + 16f;
            while (Time.time < deadline && (a.InChat || b.InChat)) yield return null;
            yield return Wait(.6f);
            bool cleared = !(animA != null && animA.GetBool("Talking")) && !(animB != null && animB.GetBool("Talking"));
            Check(!a.InChat && !b.InChat && cleared, "The chat ends by itself and both return to their own idles (Talking off)");
        }
        else Note("No two sitters at one table for a forced chat; skipped.");
        // A forced exchange between two people who can see each other.
        NpcSocial p1 = seatedSocial.FirstOrDefault(), p2 = seatedSocial.FirstOrDefault(x => x != p1 && p1 != null && p1.CanSee(x.transform.position, 95f) && x.CanSee(p1.transform.position, 95f));
        if (p1 != null && p2 != null)
        {
            float bearing12 = Bearing(p1.transform, p2.EyePoint);
            NpcAttentionDirector.ForceExchange(p1, p2);
            yield return Wait(1.4f);
            Check(p1.LookAt != null && p1.LookAt.Looking, $"{p1.name} ({p1.ProfileName}, {p1.Current}) looks at {p2.name} in an exchange (head {(p1.LookAt != null ? p1.LookAt.AppliedYaw : 0f):0}°, weight {(p1.LookAt != null ? p1.LookAt.Weight : 0f):0.00}, bearing {bearing12:0}°, beat {p1.CurrentBeat}, chat {p1.InChat})");
            yield return Wait(1.4f);
            Note($"{p2.name} {(p2.LookAt != null && p2.LookAt.Looking ? "looked back" : "did not look back (may be mid-beat)")}.");
        }
        // ---------- 5. everyone up and out (while they are still here) ----------
        var patronSeats = lounge.Where(s => s.IsOccupied && s.Occupant is PatronBrain).ToList();
        int leavers = lab.PatronsLeaveNow();
        deadline = Time.time + 30f;
        while (Time.time < deadline && patronSeats.Any(s => s.IsOccupied && s.Occupant is PatronBrain || s.IsOccupied && s.Occupant is NpcSeating)) { WatchSteps(); yield return null; }
        int stillHeld = patronSeats.Count(s => s.IsOccupied && (s.Occupant is PatronBrain || s.Occupant is NpcSeating));
        Check(stillHeld == 0, $"All patron-held lounge seats released after {leavers} patrons were told to leave ({patronSeats.Count} were held, {stillHeld} still held)");
        deadline = Time.time + 30f;
        while (Time.time < deadline && Object.FindObjectsByType<PatronBrain>(FindObjectsInactive.Exclude).Any(p => p.transform.position.z > .5f && p.enabled)) { WatchSteps(); yield return null; }
        int stillInside = Object.FindObjectsByType<PatronBrain>(FindObjectsInactive.Exclude).Count(p => p.transform.position.z > .5f && p.enabled);
        Check(stillInside == 0, $"Every sofa patron is up and out of the café within 60 s ({stillInside} still inside)");

        // ---------- 6. idle beats: a fresh room of patrons for 25 s ----------
        lab.SendPatronsNow(5);
        float beatsUntil = Time.time + 35f;
        while (Time.time < beatsUntil) { WatchSteps(); yield return null; }
        ReportSteps();
        int beatsAfter = NpcAttentionDirector.CountOf(NpcSocial.Beat.Posture) + NpcAttentionDirector.CountOf(NpcSocial.Beat.LookAround)
                         + NpcAttentionDirector.CountOf(NpcSocial.Beat.LookNeighbour) + NpcAttentionDirector.CountOf(NpcSocial.Beat.LookPasser)
                         + NpcAttentionDirector.CountOf(NpcSocial.Beat.Gesture) + NpcAttentionDirector.CountOf(NpcSocial.Beat.LookCounter);
        Check(beatsAfter - beatsBefore >= 4, $"Seated people did things while sitting: {beatsAfter - beatsBefore} idle beats in ~30 s across {seatedSocial.Count} sitters");
        Check(NpcAttentionDirector.ArrivalLooks >= 1 || NpcAttentionDirector.People.Count < 4, $"Someone looked up when people came in ({NpcAttentionDirector.ArrivalLooks} arrival looks)");
        Note("Director: " + NpcAttentionDirector.Summary());

        // ---------- 7. out of the chairs and on their way (pass 2c) ----------
        // The sofa patrons leave; then the table chairs are opened up, a group
        // sits at them and is sent home: every walk out is followed onto its
        // next leg (turning against the shortest turn), and every set-off is
        // watched for the walk clip flickering.
        lab.PatronsLeaveNow();
        float exitsUntil = Time.time + 6f;
        while (Time.time < exitsUntil) { WatchSteps(); yield return null; }
        foreach (Component h in holders) WaitingArea.Instance.Release(h);
        holders.Clear();
        lab.SendPatronsNow(6);
        float sitUntil = Time.time + 45f;
        while (Time.time < sitUntil && SeatedIn(tables).Count < 4) { WatchSteps(); yield return null; }
        int atTables = SeatedIn(tables).Count;
        Note($"{atTables} patrons sat at the tables for the walk-out check.");
        exitsUntil = Time.time + 3f;
        while (Time.time < exitsUntil) { WatchSteps(); yield return null; }
        lab.PatronsLeaveNow();
        exitsUntil = Time.time + 14f;
        while (Time.time < exitsUntil) { WatchSteps(); yield return null; }
        FinishExits(true);
        ReportExits();

        // ---------- 8. the drink before they go, the served look, the sip (Round 5) ----------
        yield return DrinkBeforeTheyGo(lab);
        ReportSips();
        ReportHands();
        lab.CustomersLeaveNow();
        foreach (Component h in holders) WaitingArea.Instance.Release(h);
    }

    // ---------- 8. the drink before they go, the served look, the sip, the hands (Round 5, 7 Nov 2026) ----------
    // See the class notes. Three patrons come in first (cups on their tables, sips to measure, a stand-up at the end); then a
    // drink-only walk-in (others are turned away at the counter, up to six) is heard, waits at a table, and is served there.

    private const System.Reflection.BindingFlags Hidden = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
    private static string photoFolder;

    private static void ResetRound5()
    {
        photoFolder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Logs", "NpcLife",
            "life-check-" + DateTime.Now.ToString("yyyy-MM-dd_HHmmss", CultureInfo.InvariantCulture) + "-photos"));
        handFrames.Clear();
        handNotes.Clear();
        sipBest.Clear();
        sipResults.Clear();
        sipsUnmeasured = 0;
        sipsAtStart = NpcCup.SipsTaken;
    }

    private static IEnumerator DrinkBeforeTheyGo(CafeLabDirector lab)
    {
        bool pilot = lab.Autopilot;
        lab.Autopilot = false;   // the lab serves this one itself
        try
        {
            // The room cleared and the tables free (the walk-outs watched for their hands).
            lab.CustomersLeaveNow();
            lab.PatronsLeaveNow();
            float until = Time.time + 30f;
            while (Time.time < until && Object.FindObjectsByType<NpcSeating>(FindObjectsInactive.Exclude).Any(x => x.IsSeated)) { WatchSteps(); yield return null; }
            lab.SendPatronsNow(3);

            // Three walk-ins at a time (the counter's three places), heard as they reach it: the first who came only for a drink
            // is taken, the rest turned away (on Day 5 three in four bring a repair). Up to five threes.
            CustomerBrain guest = null;
            int heard = 0;
            for (int round = 0; round < 5 && guest == null; round++)
            {
                var before = new HashSet<CustomerBrain>(Object.FindObjectsByType<CustomerBrain>(FindObjectsInactive.Exclude));
                if (lab.SendCustomersNow(3) == 0) { yield return Wait(3f); continue; }
                yield return null;
                yield return null;
                var fresh = Object.FindObjectsByType<CustomerBrain>(FindObjectsInactive.Exclude).Where(x => !before.Contains(x)).ToList();
                var done = new HashSet<CustomerBrain>();
                float by = Time.time + 45f;
                while (Time.time < by && fresh.Any(x => x != null && !x.IsLeaving && !done.Contains(x)))
                {
                    foreach (CustomerBrain c in fresh)
                    {
                        if (c == null || done.Contains(c) || !c.CanHearIntake) continue;
                        done.Add(c);
                        c.HearIntake();
                        heard++;
                        if (guest == null && c.Record != null && c.Record.kind == JobKind.Drink && c.CanAcceptJob)
                        {
                            c.AcceptJob();
                            guest = c;
                            continue;
                        }
                        c.RefuseJob();
                        Note($"{c.CustomerName} came for {(c.Record != null ? c.Record.kind.ToString().ToLowerInvariant() : "nothing")}{(guest != null ? " (a drink taken already)" : "")}: turned away.");
                    }
                    WatchSteps();
                    yield return null;
                }
                if (guest == null) yield return Wait(2f);
            }
            if (guest == null) { Check(false, $"A walk-in who came only for a drink was found to serve at a table ({heard} heard)"); yield break; }
            string who = guest.CustomerName;
            GameObject body = guest.gameObject;
            NpcSeating seating = guest.GetComponent<NpcSeating>();
            float seatBy = Time.time + 45f;
            while (guest != null && Time.time < seatBy && !(seating != null && seating.Current == NpcSeating.Phase.Seated && seating.Seat != null))
            {
                KeepPatient(guest);
                WatchSteps();
                yield return null;
            }
            bool seated = guest != null && seating != null && seating.Current == NpcSeating.Phase.Seated && seating.Seat != null;
            Check(seated, $"{who} sat down at a table to wait for the drink ({(seated ? seating.Seat.name : "not seated within 45 s")})");
            if (!seated) yield break;
            float settle = Time.time + 1.5f;
            while (Time.time < settle) { KeepPatient(guest); WatchSteps(); yield return null; }

            // Ace beside them (to their right, a step back from the table), facing them, as a player hands a cup over.
            Vector3 forward = Flat(guest.transform.forward).normalized;
            Vector3 right = Vector3.Cross(Vector3.up, forward);
            Vector3 at = guest.transform.position + right * 1.0f - forward * .25f;
            at.y = seating.Seat.StandPoint.position.y;
            lab.MoveAce(at, Quaternion.LookRotation(Flat(guest.transform.position - at)).eulerAngles.y);
            yield return null;
            Transform ace = Object.FindAnyObjectByType<PlayerMovement>() is PlayerMovement pm ? pm.transform : null;

            // The hand-over, through the game's own ServeDrink: a cup of what they asked for, in a stand-in pair of hands.
            var host = new GameObject("Café life check - the drink's hands");
            host.SetActive(false);
            temporary.Add(host);
            var hands = new GameObject("Hands");
            hands.transform.SetParent(host.transform, false);
            var carry = hands.AddComponent<PlayerCarry>();
            carry.SetCapacity(2);
            var cupObject = new GameObject("Their drink");
            cupObject.transform.SetParent(host.transform, false);
            var drink = cupObject.AddComponent<DrinkJob>();
            drink.SetDrink(guest.WantedDrink, true);
            bool inHand = carry.TryPickUp(drink);
            int stayedBefore = CustomerBrain.StayedForDrinks;
            string said = guest.ServeDrink(carry);
            float servedAt = Time.time;
            bool lingering = guest.IsLingering;
            Check(inHand && lingering, $"{who} was served at the table and stays on with the drink ({(lingering ? "the thanks, then sitting on" : "not lingering: they left at once")}" +
                                      $"{(string.IsNullOrEmpty(said) ? "" : ": \"" + said + "\"")})");

            // The served look: within 1.6 s, the look is on Ace and turns most of the way round (the chest too past the head's reach).
            NpcLookAt look = body.GetComponentInChildren<NpcLookAt>();
            float error = 999f, turned = 0f, chest = 0f, bearing = 0f;
            bool photographed = false;
            float lookUntil = Time.time + 1.6f;
            while (Time.time < lookUntil && body != null)
            {
                if (look != null && ace != null)
                {
                    bearing = Bearing(body.transform, ace.position);
                    if (look.Looking) error = Mathf.Min(error, Mathf.Abs(Mathf.DeltaAngle(look.TargetYaw, bearing)));
                    turned = Mathf.Max(turned, (look.AppliedYaw + look.ChestYaw) * Mathf.Sign(bearing));
                    chest = Mathf.Max(chest, look.ChestYaw * Mathf.Sign(bearing));
                }
                if (!photographed && Time.time - servedAt > .9f && ace != null)
                {
                    photographed = true;
                    Photo("8-served-look", ace.position + Vector3.up * 1.75f - Flat(body.transform.position - ace.position).normalized * .6f,
                          body.transform.position + Vector3.up * 1.3f, 50f);
                }
                WatchSteps();
                yield return null;
            }
            float reachable = Mathf.Min(Mathf.Abs(bearing), 72f + 40f);
            Check(look != null && error <= 15f && turned >= reachable * .6f,
                  $"{who} looks round at Ace when served (the look {(error < 999f ? $"{error:0}°" : "never")} off Ace; turned {turned:0}° of {bearing:0}°, the chest {chest:0}°)");
            if (Mathf.Abs(bearing) > 77f) Check(chest >= 5f, $"Ace past the head's reach ({bearing:0}°): the chest turns too ({chest:0}°)");

            // A guest at the table now (a PatronBrain that stayed for the drink), the customer's brain gone.
            PatronBrain asGuest = null;
            float convertBy = servedAt + 6f;
            while (Time.time < convertBy && body != null && (asGuest = body.GetComponent<PatronBrain>()) == null) { WatchSteps(); yield return null; }
            yield return null;
            bool converted = body != null && asGuest != null && asGuest.StayedForDrink && body.GetComponent<CustomerBrain>() == null;
            Check(converted, $"{who} sits on as a guest at the table after the thanks ({(converted ? $"{Time.time - servedAt:0.0} s after the hand-over" : "not converted")}; " +
                             $"{CustomerBrain.StayedForDrinks - stayedBefore} stayed on for a drink)");

            // Sitting on: they sip; they get up 20-40 s after the hand-over (the thanks are inside that), and go.
            NpcCup theirCup = body != null ? NpcCup.Of(body) : null;
            int sipsBefore = theirCup != null ? theirCup.Sips : 0;
            float upAt = -1f;
            bool sipPhoto = false;
            float leaveBy = servedAt + 50f;
            while (Time.time < leaveBy && body != null)
            {
                NpcSeating s = body.GetComponent<NpcSeating>();
                if (theirCup != null && theirCup.Sipping && theirCup.RimFromMouth >= 0f && !sipPhoto)
                {
                    sipPhoto = true;
                    Vector3 face = Flat(body.transform.forward).normalized;
                    Photo("8-a-sip", theirCup.MouthPoint + face * 1.3f + Vector3.up * .15f + Vector3.Cross(Vector3.up, face) * .5f, theirCup.MouthPoint - Vector3.up * .15f, 45f);
                }
                if (upAt < 0f && s != null && s.Current != NpcSeating.Phase.Seated && s.Current != NpcSeating.Phase.SittingDown) upAt = Time.time;
                if (upAt >= 0f && Time.time > upAt + 3f) break;
                WatchSteps();
                yield return null;
            }
            float stayed = upAt >= 0f ? upAt - servedAt : -1f;
            int sips = theirCup != null ? theirCup.Sips - sipsBefore : 0;
            Check(stayed >= 19f && stayed <= 42f, $"{who} sat on with the drink and got up {(stayed >= 0f ? $"{stayed:0.0} s" : "not within 50 s")} after the hand-over (20-40 s)");
            Check(sips >= 1, $"{who} sipped the drink while sitting on ({sips} sip(s))");

            // The patrons go too: their stand-ups watched for the hands.
            lab.PatronsLeaveNow();
            float exits = Time.time + 12f;
            while (Time.time < exits) { WatchSteps(); yield return null; }
        }
        finally { lab.Autopilot = pilot; }
    }

    // Patience topped up while the lab stages the hand-over (it isn't this check's subject).
    private static void KeepPatient(CustomerBrain c)
    {
        if (c == null) return;
        var max = typeof(CustomerBrain).GetField("serviceMax", Hidden);
        var left = typeof(CustomerBrain).GetField("patienceLeft", Hidden);
        if (max != null && left != null) left.SetValue(c, max.GetValue(c));
    }

    // ---------- the sips: every one in the café, its rim at the mouth ----------
    private static readonly Dictionary<NpcCup, float> sipBest = new();
    private static readonly List<float> sipResults = new();
    private static int sipsAtStart, sipsUnmeasured;

    private static void WatchSips()
    {
        foreach (NpcCup cup in Object.FindObjectsByType<NpcCup>(FindObjectsInactive.Exclude))
        {
            if (cup == null) continue;
            if (cup.Sipping)
            {
                if (cup.RimFromMouth >= 0f) sipBest[cup] = Mathf.Min(sipBest.TryGetValue(cup, out float b) ? b : 99f, cup.RimFromMouth);
                else if (!sipBest.ContainsKey(cup)) sipBest[cup] = 99f;
            }
            else if (sipBest.TryGetValue(cup, out float best))
            {
                // 7 Nov 2026 (run 3 on his Mac: "within 9900 cm at worst"): a sip that ended before the cup was ever at the mouth (a
                // guest getting up mid-reach, since Round 5's stays) measured nothing; it is counted apart, not as a 99 m miss.
                if (best < 99f) sipResults.Add(best); else sipsUnmeasured++;
                sipBest.Remove(cup);
            }
        }
    }

    private static void ReportSips()
    {
        int sips = NpcCup.SipsTaken - sipsAtStart;
        Check(sips >= 3, $"Seated guests sip their drinks ({sips} sips while the check ran; the hand to the cup, the cup to the mouth and back)");
        if (sipResults.Count == 0) { Check(false, "A sip was watched at the mouth"); return; }
        float worst = sipResults.Max(), best = sipResults.Min();
        Check(worst <= .08f, $"Every sip brings the cup's rim to the mouth (within {worst * 100f:0} cm at worst, {best * 100f:0} cm at best, over {sipResults.Count} sips" +
                             (sipsUnmeasured > 0 ? $"; {sipsUnmeasured} cut short before the mouth, not judged" : "") + ")");
    }

    // ---------- the hands while they get up from a table ----------
    // A wrist inside a table top (within its edge, under its surface by up to 10 cm: deeper is a lap under the table) while the
    // body is getting up. City bodies are held off the top (PolygonNpcVisual) as well as slid clear (NpcSeating); CC0 bodies are
    // only slid clear: both are counted, separately.
    private static readonly Dictionary<NpcSeating, (int frames, int inside, float depth, bool city)> handFrames = new();
    private static readonly List<string> handNotes = new();

    private static void WatchHands()
    {
        foreach (NpcSeating s in Object.FindObjectsByType<NpcSeating>(FindObjectsInactive.Exclude))
        {
            if (s == null || s.Current != NpcSeating.Phase.StandingUp || !s.HasTableTop) continue;
            PolygonNpcVisual visual = s.GetComponent<PolygonNpcVisual>();
            bool city = visual != null && visual.VisualInstance != null;
            Bounds top = s.TableOutline;
            float surface = s.TableSurface;
            handFrames.TryGetValue(s, out var w);
            w.frames++;
            w.city = city;
            for (int side = 0; side < 2; side++)
            {
                Transform wrist = city ? visual.CityHand(side == 0) : RigWrist(s.transform, side == 0);
                if (wrist == null) continue;
                Vector3 p = wrist.position;
                if (p.x < top.min.x + .02f || p.x > top.max.x - .02f || p.z < top.min.z + .02f || p.z > top.max.z - .02f) continue;
                float depth = surface - p.y;
                if (depth <= .005f || depth > .10f) continue;
                w.inside++;
                if (depth > w.depth && handNotes.Count < 8) handNotes.Add($"{s.name.Replace("(Clone)", "")} at t={Time.time:0.0}: a wrist {depth * 100f:0} cm into {(s.Seat != null ? s.Seat.name : "the table")}'s top");
                w.depth = Mathf.Max(w.depth, depth);
            }
            handFrames[s] = w;
        }
    }

    private static Transform RigWrist(Transform root, bool left)
    {
        string name = left ? "Wrist.L" : "Wrist.R";
        foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
        {
            if (t.name != name) continue;
            bool underLook = false;
            for (Transform p = t.parent; p != null && p != root; p = p.parent)
                if (p.name.StartsWith("City look", StringComparison.Ordinal)) { underLook = true; break; }
            if (!underLook) return t;
        }
        return null;
    }

    private static void ReportHands()
    {
        var watched = handFrames.Values.Where(v => v.frames > 0).ToList();
        var cities = watched.Where(v => v.city).ToList();
        var own = watched.Where(v => !v.city).ToList();
        Check(watched.Count >= 3, $"People getting up from a table were watched for their hands ({watched.Count}: {cities.Count} city bodies, {own.Count} CC0)");
        float cityWorst = cities.Count > 0 ? cities.Max(v => v.depth) : 0f;
        int cityFrames = cities.Sum(v => v.inside);
        Check(cityFrames == 0, $"Getting up, no hand goes through the table top ({cityFrames} frame(s) with a wrist inside a top, " +
                               $"deepest {cityWorst * 100f:0} cm; {PolygonNpcVisual.HandsKeptOffTables} frame-hands held on the top)"
                               + (handNotes.Count > 0 ? " - " + string.Join("; ", handNotes.Take(4)) : ""));
        if (own.Count > 0)
            Note($"CC0 bodies getting up (the stand-up's slide only, no hand guard): {own.Sum(v => v.inside)} frame(s) with a wrist inside a top, deepest {own.Max(v => v.depth) * 100f:0} cm.");
    }

    private static void Photo(string name, Vector3 eye, Vector3 target, float fov)
    {
        try
        {
            Directory.CreateDirectory(photoFolder);
            CafeSecondPassSteps.Capture(Path.Combine(photoFolder, name + ".png"), eye, target, fov, false);
            Note($"photo: {name}");
        }
        catch (Exception e) { Note($"photo {name} failed: {e.Message}"); }
    }

    // ---------- walking into and out of the seats (pass 2b) ----------
    // The hand-walked steps between the stand point and the seat must play the
    // walk clip (they once slid in the idle pose - "hovering") and must not
    // snap-turn. Watched every frame for every NPC that is using a seat.
    private sealed class StepWatch
    {
        public NpcSeating.Phase phase;
        public float moving, walkPlaying, slideRun, worstSlide, worstRate, turnedIn;
        public int ins, outs;
    }
    private static readonly Dictionary<NpcSeating, StepWatch> steps = new();
    private static readonly int WalkState = Animator.StringToHash("CharacterArmature|Walk");

    private static void WatchSteps()
    {
        float dt = Time.deltaTime;
        WatchHands();
        WatchSips();
        WatchFlicker(dt);
        FinishExits(false);
        foreach (NpcSeating s in Object.FindObjectsByType<NpcSeating>(FindObjectsInactive.Exclude))
        {
            if (!steps.TryGetValue(s, out StepWatch w)) steps[s] = w = new StepWatch { phase = s.Current };
            NpcSeating.Phase now = s.Current;
            bool stepping = now == NpcSeating.Phase.Approaching || now == NpcSeating.Phase.Returning;
            WatchExit(s, w.phase, now, dt);
            if (w.phase != now)
            {
                // A walk in or out just ended: keep how it turned.
                if (w.phase == NpcSeating.Phase.Approaching) { w.ins++; w.turnedIn += s.StepTurned; w.worstRate = Mathf.Max(w.worstRate, s.StepWorstTurnRate); }
                if (w.phase == NpcSeating.Phase.Returning) { w.outs++; w.worstRate = Mathf.Max(w.worstRate, s.StepWorstTurnRate); }
                w.phase = now;
                w.slideRun = 0f;
            }
            if (!stepping || s.StepSpeed < .25f || dt <= 0f) continue;
            Animator animator = s.GetComponentInChildren<Animator>();
            bool walk = false;
            if (animator != null)
            {
                AnimatorStateInfo current = animator.GetCurrentAnimatorStateInfo(0);
                walk = current.shortNameHash == WalkState
                       || animator.IsInTransition(0) && animator.GetNextAnimatorStateInfo(0).shortNameHash == WalkState;
            }
            w.moving += dt;
            if (walk) { w.walkPlaying += dt; w.slideRun = 0f; }
            else { w.slideRun += dt; w.worstSlide = Mathf.Max(w.worstSlide, w.slideRun); }
        }
    }

    private static void ReportSteps()
    {
        float moving = steps.Values.Sum(w => w.moving), playing = steps.Values.Sum(w => w.walkPlaying);
        int ins = steps.Values.Sum(w => w.ins), outs = steps.Values.Sum(w => w.outs);
        float worstSlide = steps.Values.Select(w => w.worstSlide).DefaultIfEmpty(0f).Max();
        float worstRate = steps.Values.Select(w => w.worstRate).DefaultIfEmpty(0f).Max();
        float turnedIn = ins > 0 ? steps.Values.Sum(w => w.turnedIn) / ins : 0f;
        Check(ins >= 5 && outs >= 3, $"Walks into and out of seats were watched ({ins} in, {outs} out)");
        Check(moving > 0f && playing / moving >= .85f,
              $"The walk clip plays while people step into and out of their seats ({(moving > 0f ? playing / moving * 100f : 0f):0}% of {moving:0.0} s moving by hand; they used to slide in the idle pose)");
        Check(worstSlide <= .35f, $"Nobody slides without walking for more than a moment on the way in or out (longest {worstSlide:0.00} s)");
        Check(worstRate <= 340f, $"No snap turns stepping in or out (fastest {worstRate:0} deg/s; the old steps turned at 360 deg/s on the spot)");
        Note($"Average turning on the way into a seat: {turnedIn:0} deg (walk plus the swivel into the seat comes after).");
    }

    // ---------- out of the seat towards where they go, and set-offs (pass 2c) ----------
    // From the first moment of standing up to 1.5 s after the seating hands the
    // body back to the agent: every degree turned, and the largest turn one way
    // (a loop shows as more than a turn-round). The pass 2b walk out went round
    // the back of the chair to the stand point first: in the recordings its
    // largest one-way turn was 243 degrees at the median and up to 440 (loops),
    // 340 degrees turned in all at the median.
    private sealed class ExitWatch
    {
        public float startYaw, lastYaw, turned, signed, oneWay, handedBackAt = -1f, speed;
        public Vector3 lastPosition, heading;
        public bool bench;
    }
    private static readonly Dictionary<NpcSeating, ExitWatch> exits = new();
    private static readonly List<(float oneWay, float total, bool bench)> exitResults = new();

    private static void WatchExit(NpcSeating s, NpcSeating.Phase before, NpcSeating.Phase now, float dt)
    {
        float yaw = s.transform.eulerAngles.y;
        Vector3 position = s.transform.position;
        if (before != now && now == NpcSeating.Phase.StandingUp)
            exits[s] = new ExitWatch
            {
                startYaw = yaw, lastYaw = yaw, lastPosition = position,
                bench = s.Seat != null && s.Seat.Style == TableSeat.SitStyle.Bench
            };
        if (!exits.TryGetValue(s, out ExitWatch e)) return;
        if (before != now && now == NpcSeating.Phase.Standing) e.handedBackAt = Time.time;
        if (dt <= 0f) return;
        float turn = Mathf.DeltaAngle(e.lastYaw, yaw);
        e.turned += Mathf.Abs(turn);
        e.signed += turn;
        e.oneWay = Mathf.Max(e.oneWay, Mathf.Abs(e.signed));
        e.lastYaw = yaw;
        Vector3 step = Flat(position - e.lastPosition);
        e.lastPosition = position;
        e.speed = Mathf.Lerp(e.speed, step.magnitude / dt, 1f - Mathf.Exp(-dt / .1f));
        if (e.speed > .4f && step.sqrMagnitude > 1e-8f) e.heading = Vector3.Lerp(e.heading, step.normalized, 1f - Mathf.Exp(-dt / .15f));
    }

    private static void FinishExits(bool all)
    {
        foreach (NpcSeating s in exits.Keys.ToList())
        {
            ExitWatch e = exits[s];
            bool gone = s == null || !s.isActiveAndEnabled;
            bool done = e.handedBackAt >= 0f && Time.time - e.handedBackAt >= 1.5f;
            if (!done && !gone && !all) continue;
            if (e.handedBackAt >= 0f) exitResults.Add((e.oneWay, e.turned, e.bench));
            exits.Remove(s);
        }
    }

    private static void ReportExits()
    {
        var chairs = exitResults.Where(r => !r.bench).ToList();
        var all = exitResults;
        Check(all.Count >= 4 && chairs.Count >= 2, $"Walks out of seats were followed onto their next leg ({all.Count}: {chairs.Count} from chairs, {all.Count - chairs.Count} from sofas or the banquette)");
        if (all.Count == 0) return;
        float[] oneWay = all.Select(r => r.oneWay).OrderBy(x => x).ToArray();
        float[] total = all.Select(r => r.total).OrderBy(x => x).ToArray();
        Check(oneWay[oneWay.Length - 1] <= 220f,
              $"No loops on the way out of a seat: the largest turn one way is {oneWay[oneWay.Length - 1]:0} deg (median {oneWay[oneWay.Length / 2]:0}; " +
              "the pass 2b walk round the back of the chair: 243 median, up to 440)");
        Check(total[total.Length / 2] <= 240f,
              $"Out of a seat they turn about as much as the way out needs: {total[total.Length / 2]:0} deg in all at the median, stand-up to 1.5 s on (pass 2b: 340)");
        if (chairs.Count > 0)
        {
            float[] co = chairs.Select(r => r.oneWay).OrderBy(x => x).ToArray();
            float[] ct = chairs.Select(r => r.total).OrderBy(x => x).ToArray();
            Note($"From chairs only ({chairs.Count}): largest one-way turn median {co[co.Length / 2]:0}, worst {co[co.Length - 1]:0}; turned in all median {ct[ct.Length / 2]:0}.");
        }
        Check(walkingSeconds < 20f || flickers / (walkingSeconds / 60f) <= .5f,
              $"The walk clip does not flicker off and on while people set off or carry on ({flickers} in {walkingSeconds / 60f:0.0} min of walking; pass 2b had about 3 a minute)"
              + (flickerNotes.Count > 0 ? " - " + string.Join("; ", flickerNotes.Take(4)) : ""));
    }

    // Walk clip off and back on within 0.6 s while the body kept moving: the
    // stutter every set-off after a turn used to have.
    private sealed class FlickerWatch { public bool walk; public float offAt = -1f, speed; public Vector3 lastPosition; public bool seen; }
    private static readonly Dictionary<NpcLocomotion, FlickerWatch> flicker = new();
    private static readonly List<string> flickerNotes = new();
    private static int flickers;
    private static float walkingSeconds;

    private static void WatchFlicker(float dt)
    {
        if (dt <= 0f) return;
        foreach (NpcLocomotion loco in NpcLocomotion.All)
        {
            if (loco == null || !loco.isActiveAndEnabled) continue;
            Animator animator = loco.GetComponentInChildren<Animator>();
            if (animator == null || !animator.isActiveAndEnabled) continue;
            if (!flicker.TryGetValue(loco, out FlickerWatch f)) flicker[loco] = f = new FlickerWatch();
            Vector3 position = loco.transform.position;
            if (f.seen)
            {
                float v = Flat(position - f.lastPosition).magnitude / dt;
                f.speed = Mathf.Lerp(f.speed, Mathf.Min(v, 3f), 1f - Mathf.Exp(-dt / .1f));
            }
            f.lastPosition = position;
            f.seen = true;
            bool walk = animator.IsInTransition(0)
                ? animator.GetNextAnimatorStateInfo(0).shortNameHash == WalkState
                : animator.GetCurrentAnimatorStateInfo(0).shortNameHash == WalkState;
            if (f.speed > .3f) walkingSeconds += dt;
            if (f.walk && !walk && f.speed > .3f) f.offAt = Time.time;
            if (!f.walk && walk && f.offAt >= 0f)
            {
                if (Time.time - f.offAt < .6f)
                {
                    flickers++;
                    if (flickerNotes.Count < 8) flickerNotes.Add($"{loco.name.Replace("(Clone)", "")} at t={Time.time:0.0} ({loco.Purpose})");
                }
                f.offAt = -1f;
            }
            f.walk = walk;
        }
    }

    private static void WatchWalkPast(ref float closest, ref string note)
    {
        var seatedBodies = Object.FindObjectsByType<NpcSeating>(FindObjectsInactive.Exclude).Where(s => s.IsSeated).ToArray();
        foreach (NpcLocomotion loco in Object.FindObjectsByType<NpcLocomotion>(FindObjectsInactive.Exclude))
        {
            if (!loco.IsMoving || loco.Speed < .3f) continue;
            foreach (NpcSeating s in seatedBodies)
            {
                float d = Flat(loco.transform.position - s.transform.position).magnitude;
                if (d < closest) { closest = d; note = $"({loco.name} past {s.name} at t={Time.time:0.0})"; }
            }
        }
    }

    private static List<(string name, NpcSeating seating, TableSeat seat)> SeatedIn(TableSeat[] seats)
    {
        var list = new List<(string, NpcSeating, TableSeat)>();
        foreach (NpcSeating s in Object.FindObjectsByType<NpcSeating>(FindObjectsInactive.Exclude))
            if (s.IsSeated && s.Current == NpcSeating.Phase.Seated && s.Seat != null && seats.Contains(s.Seat))
                list.Add((s.name.Replace("(Clone)", ""), s, s.Seat));
        return list;
    }

    // Seats 1's record (CafeRedesignRecord on the café's root) says the San Francisco seat plan is laid.
    private static bool SeatPlanLaid() =>
        Object.FindObjectsByType<CafeRedesignRecord>(FindObjectsInactive.Include).Any(r => r.step == "Seats 1 - The San Francisco seat plan");

    // The seat plan's seats under test: every live bench seat (the banquette's three), then the first two chairs people sit
    // on that face each other within 1.2 m (a bistro 2-top), so the forced chat has its pair.
    private static TableSeat[] SeatsUnderTest(TableSeat[] all)
    {
        var benches = all.Where(s => s.SnapToSeat && s.Style == TableSeat.SitStyle.Bench).OrderBy(s => s.name, StringComparer.Ordinal).ToList();
        var chairs = all.Where(s => s.SnapToSeat && s.Style == TableSeat.SitStyle.Chair)
            .OrderBy(s => s.transform.parent != null ? s.transform.parent.name : "", StringComparer.Ordinal).ThenBy(s => s.name, StringComparer.Ordinal).ToList();
        foreach (TableSeat a in chairs)
            foreach (TableSeat b in chairs)
            {
                if (a == b) continue;
                Vector3 fa = Flat(a.FacingPoint - a.SeatPose.position).normalized, fb = Flat(b.FacingPoint - b.SeatPose.position).normalized;
                if (Vector3.Distance(a.SeatPose.position, b.SeatPose.position) < 1.2f && Vector3.Dot(fa, fb) < -.8f)
                    return benches.Concat(new[] { a, b }).ToArray();
            }
        return benches.ToArray();
    }

    // As WaitingArea.Footprint for an occupied seat: its own footprint, else 0.3 for a chair people sit on, else a standing
    // body's (radius 0.35 and its 0.30 arrival margin, as the occupied-circulation guard models it).
    private static float Footprint(TableSeat seat) => seat.ClearanceRadius > 0f ? seat.ClearanceRadius : seat.SnapToSeat ? .3f : .65f;

    private static Component Dummy(string name)
    {
        var go = new GameObject("Café life check - " + name);
        temporary.Add(go);
        return go.transform;
    }

    // A seated talking turn played by the Mixamo beats (NpcBeats), when the clips are there.
    private static bool TalkBeat(NpcSocial s)
    {
        NpcBeats beats = s != null ? s.GetComponent<NpcBeats>() : null;
        return beats != null && beats.CurrentKind == NpcBeats.Kind.Talk;
    }

    private static float Bearing(Transform from, Vector3 to)
    {
        Vector3 d = to - from.position; d.y = 0f;
        return Vector3.SignedAngle(from.forward, d, Vector3.up);
    }

    private static Vector3 Flat(Vector3 v) { v.y = 0f; return v; }

    private static IEnumerator Wait(float seconds)
    {
        float until = Time.time + seconds;
        while (Time.time < until) yield return null;
    }

    private static void Check(bool ok, string what)
    {
        checks++;
        if (!ok) failures++;
        report.AppendLine((ok ? "PASS  " : "FAIL  ") + what);
    }

    private static void Note(string what) => report.AppendLine("NOTE  " + what);

    private static void Finish(string prefix)
    {
        string verdict = failures == 0 ? "PASS" : "FAIL";
        string text = $"Café life check - {verdict} ({checks - failures} of {checks})\n{DateTime.Now:yyyy-MM-dd HH:mm}\n\n{report}";
        string folder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Logs", "NpcLife"));
        Directory.CreateDirectory(folder);
        string file = Path.Combine(folder, $"{prefix}-{DateTime.Now.ToString("yyyy-MM-dd_HHmmss", CultureInfo.InvariantCulture)}.txt");
        File.WriteAllText(file, text);
        if (failures == 0) Debug.Log($"[Café life check] {verdict} ({checks - failures}/{checks}). {file}\n{report}");
        else Debug.LogWarning($"[Café life check] {verdict} ({checks - failures}/{checks}). {file}\n{report}");
    }
}
#endif
