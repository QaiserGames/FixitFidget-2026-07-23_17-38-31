using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.AI;

// ---------------------------------------------------------------------------
// TALK TO ANYONE, AND WALTER'S CLUE (Round 6, 8 Nov 2026; Builder C). Fixit Fidget > NPC > Talk lab - ... (NeighbourSteps) starts a
// Day 2 lab session on the lab's own save (never his playtest save), the autopilot off: the lab is the player's hands.
//
// His 7 Nov words: "i have no idea why i can talk to certain customers and they all just tell me about grace. remember this should
// feel real and natural, where every npc actually is someone". What this proves, in the states he plays in (from above and in first
// person):
//   * nobody wears a "…" and nobody says a clue before the person who'd know it is here: Day 2's one clue (Walter's, the cups) is
//     untold while he isn't seated, and the retired lines deal nothing;
//   * every seated guest has a name (a nameless patron is dealt one when they sit) and a talk: from above, Ace facing them, the
//     prompt is "Talk to {name}" and the name is pinned over them; in first person, the crosshair on them, the name sits under it;
//   * press: they look round at Ace, their line is in the bubble as their name, about themselves (never Grace, the Officer, the man,
//     the cups, Walter); not offered again while the line is up; pressed again, another line while one is left;
//   * Walter walks in (the lab brings him in at once: CustomerSpawner.SpawnRegularNow; the game's own way is his Day 2 story visit,
//     which the lab checks is on the schedule), orders his tea, sits, is served, stays on as a guest; Ace faces him from above: "Talk
//     to Walter", "Walter" pinned; press: his clue in the bubble as Walter, the notebook learns the cups fact (overheard, under
//     Grace), the clue is told; press again: his own small talk, not the clue.
// Photos: talk-overhead.jpg, talk-first-person.jpg (the prompt and the name over a guest, in each view), talk-walter-overhead.jpg,
// talk-walter-clue.jpg (the bubble with his line). Report: Logs/NPC/talk-<time>/. The last console line: "[Talk check] All N checks
// passed." or "[Talk check] N of M checks FAILED. <folder>".
//
// AFTER RUN 1 (8 Nov 2026; Round 6 fix C2; the director's review §3 and §6). What this proves now, besides the above:
//   * the name from the roof is over the head, never on the person (run 1: "Dev" on his torso, "Walter" on his head): its foot over
//     the head point, their head under the plate, over their bar when they have one, and off Ace's head where sliding it keeps it
//     over them (NameOverTheHead); from the roof a thing in reach has no name over it, only people do (NoNameOverAThing);
//   * nobody repeats: every guest talked to draws from at least GuestGossip.LeastLines lines (run 1: Dev had one, and said it three
//     times), no line is said twice in the lab, and no line trails off in a "...";
//   * Walter's bubble has its tail under the plate's middle, pointing at him (run 1's photo hid it, dark on the dark window frame);
//   * a hold on a person fills a ring round the prompt's own button at the bottom, nothing beside them (HoldRingOnThePrompt: drawn
//     through HoldRing.OnPrompt over "Talk to {name}", since the talk takes no hold; the Day 1 guide lab holds the real "Hold to ask
//     Grace for quiet");
//   * in first person Ace stands IN FRONT of the guest (run 1 stood him behind Dev: "the photo shows his back and cannot show him
//     turning"): talk-first-person-name.jpg is the name under the crosshair and "Talk to {name}" before the press, talk-first-person.jpg
//     the press: they have turned to Ace and their line is in the bubble.
// Photos added: talk-hold-ring.jpg (the ring round the prompt's button), talk-first-person-name.jpg.
//
// AFTER RUN 2 (8 Nov 2026; Round 6 fix C3; the director's review §5 and his "look → name → talk"). What this proves now, besides:
//   * the name from the roof clears BOTH heads (run 2: "Hector" over Ace's head and shoulders, Ace straight behind him): the first
//     guest is faced from straight behind as the roof sees them (StraightBehind: the case that failed, every run), and the plate
//     overlaps neither Ace's head nor theirs; over their head (slid at most to its limit) or, where that can't clear Ace's, beside
//     their head, level with it (NameOverTheHead). Walter is faced from the room's side as before (his photo was a Match);
//   * in first person their line is never on their face (run 2: the bubble over Hector's eyes, its arrow pointing up at the clock):
//     before the press (their last line still up) and after it, the plate misses Barks' face box and three points of the head
//     projected here (the bone, the mouth, the eyes), its tail drawn and no arrow; beside the head its tail is at the head's side,
//     level with the mouth (OffTheFace).
// ---------------------------------------------------------------------------
public sealed class TalkCheck : PlayLab
{
    public const string PendingKey = "FixitFidget.NPC.TalkCheck";
    public const string WalterAssetPath = "Assets/Data/Regulars/Regular_Walter.asset";
    public const string NeighbourStep = "Fixit Fidget > NPC > The neighbour 1 - Make Walter's profile and add his Day 2 visit";

    protected override string Title => "Talk to anyone, and Walter's clue (Day 2) - play check";
    protected override string Tag => "[Talk check]";

#if UNITY_EDITOR
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void StartFromTheEditor()
    {
        if (PlayerPrefs.GetInt(PendingKey, 0) == 0) return;
        PlayerPrefs.DeleteKey(PendingKey);
        PlayerPrefs.Save();
        if (!CafeLab.Active)
        {
            Debug.LogWarning("[Talk check] The check was asked for outside a lab session; it only runs in the lab.");
            return;
        }
        var go = new GameObject("Talk check (this Play session only)");
        var check = go.AddComponent<TalkCheck>();
        check.folder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Logs", "NPC", $"talk-{DateTime.Now:yyyy-MM-dd_HHmmss}"));
    }
#endif

    PlayerCarry carry;
    PlayerInteractor player;
    FocusNameUI names;
    CafeViewMode view;
    GuestGossip gossip;
    bool forcedGuests, forcedGuestsWas;
    bool viewTaken, viewWasFirstPerson;
    CustomerSpawner heldSpawner;
    bool spawnerWas = true;
    CustomerBrain walterComing;          // Walter while he is still a customer (turned away by nobody)
    readonly List<string> heard = new List<string>();   // every line said in this lab, for "never the same line twice"
    bool keepRing;                                        // the staged hold's ring, drawn again each frame while this is on
    static readonly Collider[] overlapBuffer = new Collider[16];
    static readonly RaycastHit[] sightBuffer = new RaycastHit[48];   // (10 Nov 2026: 16 until triggers were counted too)

    protected override void Restore()
    {
        keepRing = false;
        HoldRing.Hide();
        if (forcedGuests) PatronSpawner.ForceOpeningGuests = forcedGuestsWas;
        forcedGuests = false;
        if (viewTaken && view != null && view.FirstPersonSelected != viewWasFirstPerson) view.SetFirstPerson(viewWasFirstPerson);
        viewTaken = false;
        if (heldSpawner != null) heldSpawner.enabled = spawnerWas;
        heldSpawner = null;
    }

    protected override IEnumerator Run()
    {
        // Day 2's settled guests at the open, as the game seats them (asked before the lab's first frame yields: PatronSpawner reads
        // it on the day's first frame).
        forcedGuestsWas = PatronSpawner.ForceOpeningGuests;
        PatronSpawner.ForceOpeningGuests = true;
        forcedGuests = true;

        yield return Until(() => DayClock.Instance != null && DayClock.Instance.IsOpen && !DayClock.Instance.DayOver
                                 && PlayerCarry.Current != null && CafeLabDirector.Instance != null, 30f, "the lab's day is open");
        if (!lastWait) yield break;
        carry = PlayerCarry.Current;
        player = carry.GetComponent<PlayerInteractor>();
        view = player != null ? player.GetComponent<CafeViewMode>() : null;
        names = FindAnyObjectByType<FocusNameUI>();
        Check(player != null && view != null, "Ace is in the café, with his view");
        Check(!CafeLabDirector.Instance.Autopilot, "the autopilot is off: the lab is the player's hands");
        Check(DayClock.Instance.Day == 2, $"it is Day 2 (Walter's day; it is Day {DayClock.Instance.Day})");
        if (player == null || view == null) yield break;

        // ---------- the clue waits for the person who'd know ----------
        yield return Until(() => GuestGossip.Instance != null, 5f, "GuestGossip is in the café (CustomerSpawner adds it)");
        yield return Frames(3);   // its morning runs in its first Update of the day
        gossip = GuestGossip.Instance;
        if (gossip == null) yield break;
        Note($"today's clues untold: [{string.Join(", ", gossip.Untold)}]");
        Check(gossip.Untold.Count == 1 && gossip.Untold[0] == NotebookEntries.GossipGraceCups,
            $"Day 2 has one clue to tell, Walter's (gossip.grace.cups), and nothing in the retired lines' slots ({gossip.Untold.Count} untold; " +
            "the Day 2 asset's gossip list is Days G's data)");
        Check(NotebookEntries.GossipTable.All(g => NotebookEntries.IsDealt(g) == (!g.retired && g.by.Length > 0)) && NotebookEntries.GossipTable.Count(NotebookEntries.IsDealt) == 1,
            "of the four lines in the table only Walter's is ever dealt (a line with no \"by\" never is)");

        // ---------- the schedule: his visit is the game's own way in ----------
        CustomerSpawner spawner = FindAnyObjectByType<CustomerSpawner>();
        CustomerProfile walter = null;
        DayDefinition day2 = spawner != null ? spawner.AuthoredDay(2) : null;
        if (day2 != null)
            foreach (StoryVisit v in day2.StoryVisitsOn(2))
                if (v != null && v.who != null && v.who.PersistentId == NotebookEntries.GraceNeighbourId) walter = v.who;
        Check(walter != null, $"Day 2's schedule brings Walter in mid-morning (a story visit by {NotebookEntries.GraceNeighbourId}; run {NeighbourStep} if not)");
        if (walter != null)
        {
            StoryVisit visit = day2.StoryVisitsOn(2).First(v => v != null && v.who == walter);
            Check(visit.arrivesAt >= .25f && visit.arrivesAt <= .4f, $"...at about a third of the day ({visit.arrivesAt:0.00})");
            Check(walter.primaryVisitKind == RegularVisitKind.DrinkOnly && walter.preferredDrink != null
                  && string.Equals(walter.preferredDrink.drinkName, "Tea", StringComparison.OrdinalIgnoreCase)
                  && walter.preferredWaitKind == WaitingSpot.SpotKind.Seat,
                $"...for a tea, at a table ({walter.primaryVisitKind}, {(walter.preferredDrink != null ? walter.preferredDrink.drinkName : "no drink")}, {walter.preferredWaitKind})");
        }
#if UNITY_EDITOR
        if (walter == null) walter = UnityEditor.AssetDatabase.LoadAssetAtPath<CustomerProfile>(WalterAssetPath);
#endif
        Regulars.Regular card = Regulars.ById(NotebookEntries.GraceNeighbourId);
        Check(card != null && card.visits && card.drinkSeconds >= 45f, "Walter's card says he visits, and sits about a minute over his tea");

        // ---------- the room: guests with names and talks, nobody with a clue ----------
        PatronSpawner.SeatOpeningGuestsNow();
        yield return Until(() => Seated().Any(), 25f, "a guest is seated (Day 2's settled guests at the open, or a walk-in given 25 s to come in and sit)");
        if (!lastWait) yield break;
        yield return Seconds(GuestGossip.LookEvery + .2f);
        gossip.DealNow();
        List<PatronBrain> guests = Seated().ToList();
        Note($"seated: {guests.Count} guest(s): {string.Join(", ", guests.Select(g => GuestGossip.NameOf(g) + (g.SettledGuest ? " (settled)" : "")))}");
        Check(gossip.Holding == 0 && gossip.Untold.Count == 1, "nobody holds the clue while Walter isn't here: it stays untold");
        Check(guests.All(g => gossip.HasSmallTalk(g)), $"every seated guest wears a talk ({guests.Count(g => gossip.HasSmallTalk(g))} of {guests.Count})");
        Check(guests.All(g => Regulars.IsNamed(GuestGossip.NameOf(g))), "every seated guest has a name, none \"Customer\"");
        Check(guests.Select(g => GuestGossip.NameOf(g)).Distinct(StringComparer.OrdinalIgnoreCase).Count() == guests.Count, "...and no two the same");
        Check(guests.All(g => g.StayedForDrink || HasProfile(g) || Regulars.ByName(GuestGossip.NameOf(g)) == null),
            "a dealt name is never a regular's (Malcolm, Nina... are who they are; a patron is nobody on the list)");
        Check(FindObjectsByType<GossipChat>(FindObjectsInactive.Exclude).All(c => c.GossipId.Length == 0), "no talk in the room carries a clue yet");

        // ---------- from above: look at a guest, their name shows, press, they speak ----------
        PatronBrain guest = guests.OrderBy(g => g.StayedForDrink ? 1 : 0).First();
        string guestName = GuestGossip.NameOf(guest);
        if (view.FirstPersonSelected) { viewTaken = true; viewWasFirstPerson = true; view.SetFirstPerson(false); yield return AfterBlend(); }
        // 8 Nov 2026 (fix C3): from straight behind them as the roof sees it, run 2's case ("Hector" on Ace's head and shoulders).
        yield return FaceFromAbove(guest.transform, true);
        GossipChat talk = player.Focused as GossipChat;
        Check(talk != null && talk.Guest == guest, $"from above, facing {guestName} a step away, E is their talk ({Describe(player.Focused)})");
        Check(player.CurrentPrompt == GossipChat.PromptFor(guestName) && player.CurrentPrompt.StartsWith("Talk to ", StringComparison.Ordinal),
            $"...the prompt is \"Talk to {guestName}\" (it reads \"{player.CurrentPrompt}\")");
        Check(names != null && names.PinnedName == guestName && names.PinnedOver == guest.transform,
            $"...and their name is pinned over them (\"{(names != null ? names.PinnedName : "no FocusNameUI")}\")");
        yield return NameOverTheHead(guest.transform, guestName);
        yield return Photo("talk-overhead");
        yield return HoldRingOnThePrompt(guest.transform, guestName);
        if (talk == null || talk.Guest != guest) talk = gossip.SmallTalkChat(guest);   // the press itself, when E wasn't theirs
        if (talk == null) { Check(false, $"{guestName} has a talk to press"); yield break; }
        int pool = gossip.LinesAvailable(guest);
        Check(pool >= GuestGossip.LeastLines,
            $"{guestName} draws from {pool} lines (at least {GuestGossip.LeastLines}: their own, their kind's, then the shared ones; run 1's Dev had 1)");
        yield return Said(guest, talk, "from above", null);

        // Pressed again (once their line is down): another line while one is left, never the same twice.
        yield return Until(() => talk != null && talk.IsAvailable, Downtime.ChatSeconds + 1f, "...their talk is offered again once the line is down");
        if (lastWait)
        {
            string before = gossip.LastSmallTalk;
            yield return Said(guest, talk, "from above, again", null);
            Check(gossip.LastSmallTalk != before, $"...another line, not the same ({pool} to draw from): \"{Short(gossip.LastSmallTalk)}\"");
        }

        // ---------- every other seated guest's name from the roof, Ace straight behind them (10 Nov 2026) ----------
        // Which guest the lab meets first is not the same from run to run, and a seat can have an edge of its own: at the
        // banquette's upper table "Jonah" sat on Ace's head (FocusNameUI's second pass). So every seat in the room, every run.
        foreach (PatronBrain other in guests.Where(g => g != null && g != guest))
        {
            string otherName = GuestGossip.NameOf(other);
            yield return FaceFromAbove(other.transform, true);
            if (names == null || names.PinnedOver != other.transform || names.PinnedName != otherName)
            {
                Note($"from straight behind {otherName} E isn't theirs ({Describe(player.Focused)}): their name's place from the roof wasn't checked");
                continue;
            }
            yield return NameOverTheHead(other.transform, otherName);
        }

        // ---------- in first person: the crosshair on them, the name under it ----------
        if (!viewTaken) { viewTaken = true; viewWasFirstPerson = view.FirstPersonSelected; }
        view.SetFirstPerson(true);
        yield return AfterBlend();
        if (view.WalkingFirstPerson)
        {
            // In front of them (8 Nov 2026, Round 6 fix C2; the director's §3b: run 1 stood Ace behind Dev, so the photo showed his back
            // and could not show him turning).
            Vector3 chest = guest.transform.position + Vector3.up * GuestGossip.ChestHeight;
            yield return AimFromTheEye(guest.transform, chest);
            GossipChat under = player.Focused as GossipChat;
            Check(under != null && under.Guest == guest, $"in first person, the crosshair on {guestName}, E is their talk ({Describe(player.Focused)})");
            Check(player.FocusName == guestName && player.CurrentPrompt == GossipChat.PromptFor(guestName),
                $"...the name under the crosshair is theirs (\"{player.FocusName}\"), the prompt \"{player.CurrentPrompt}\"");
            float facing = Mathf.Abs(Bearing(guest.transform, player.transform.position));
            Check(facing <= 80f, $"...Ace stands in front of them, so their face is in view ({facing:0}° off their facing; run 1: behind them)");
            // 8 Nov 2026 (fix C3): run 2's name photo had their last line's bubble over the forehead and eyes.
            OffTheFace(guest.transform, guestName, "in first person, before the press (their last line, if still up)");
            yield return Photo("talk-first-person-name");
            if (under != null)
            {
                yield return Until(() => under.IsAvailable, Downtime.ChatSeconds + 1f, "...offered (their last line down)");
                // Pressed: they turn to Ace and say a line; the photo once the look has landed (the turn, their face, the bubble).
                if (lastWait) yield return Said(guest, under, "in first person", null, "talk-first-person", true);
            }
        }
        else Note("no walking first person here: the first-person half isn't checked");
        view.SetFirstPerson(false);
        yield return AfterBlend();

        // ---------- mid-chat with their table partner, spoken to, they still look round (10 Nov 2026) ----------
        yield return MidChatLook(guest, guestName, talk, guests);

        // ---------- Walter: in, tea, a table, and the clue as himself ----------
        if (walter == null || spawner == null)
        {
            Check(false, $"Walter's profile is there to bring him in ({WalterAssetPath}; run {NeighbourStep})");
            yield break;
        }
        yield return TurnAwayEveryone(6f);   // the counter clear for him
        walterComing = spawner.SpawnRegularNow(walter);
        Check(walterComing != null, "the spawner brings Walter in now (SpawnRegularNow)");
        if (walterComing == null) yield break;
        heldSpawner = spawner;
        spawnerWas = spawner.enabled;
        spawner.enabled = false;   // nobody else walks in while he's served (Restore puts it back)
        yield return WaitTurningAway(() => walterComing.CanHearIntake, 45f, "Walter reaches the counter");
        if (!lastWait) yield break;
        Check(walterComing.CustomerName == NotebookEntries.GraceNeighbourName, $"he is {walterComing.CustomerName}");
        walterComing.HearIntake();
        yield return Frames(2);
        Check(walterComing.CanAcceptJob && walterComing.WantedDrink != null && string.Equals(walterComing.WantedDrink.drinkName, "Tea", StringComparison.OrdinalIgnoreCase),
            $"he orders his tea ({(walterComing.WantedDrink != null ? walterComing.WantedDrink.drinkName : "nothing")}; the café can make it)");
        if (!walterComing.CanAcceptJob) yield break;
        walterComing.AcceptJob();
        NpcSeating seating = walterComing.GetComponent<NpcSeating>();
        yield return WaitTurningAway(() => seating != null && seating.IsSeated && walterComing.Identity != null, 40f, "he takes a table seat and sits");
        if (!lastWait) yield break;
        yield return Seconds(1f);

        // His tea, made by a stand-in pair of hands (as the café-life lab makes a drink), handed over by the game's own ServeDrink.
        var host = new GameObject("Talk check - the tea's hands");
        host.SetActive(false);
        var hands = new GameObject("Hands");
        hands.transform.SetParent(host.transform, false);
        var teaHands = hands.AddComponent<PlayerCarry>();
        teaHands.SetCapacity(2);
        var cupObject = new GameObject("His tea");
        cupObject.transform.SetParent(host.transform, false);
        var tea = cupObject.AddComponent<DrinkJob>();
        tea.SetDrink(walterComing.WantedDrink, true);
        bool inHand = teaHands.TryPickUp(tea);
        GameObject body = walterComing.gameObject;
        string thanks = walterComing.ServeDrink(teaHands);
        Check(inHand && walterComing.IsLingering, $"served at his table, he thanks Ace and stays on with the tea (\"{Short(thanks)}\")");
        PatronBrain walterGuest = null;
        yield return Until(() => body != null && (walterGuest = body.GetComponent<PatronBrain>()) != null && walterGuest.StayedForDrink && body.GetComponent<CustomerBrain>() == null,
            8f, "a guest at his table now (his customer's brain gone), as any served guest");
        Destroy(host);
        if (!lastWait || walterGuest == null) yield break;
        yield return Seconds(GuestGossip.LookEvery + .2f);
        gossip.DealNow();
        Check(gossip.Holds(walterGuest) && gossip.LineOf(walterGuest) == NotebookEntries.GossipGraceCups,
            $"the clue is dealt to him and nobody else ({gossip.Holding} holder(s); his line \"{gossip.LineOf(walterGuest)}\")");
        Check(GuestGossip.IsPerson(walterGuest, NotebookEntries.GraceNeighbourId), "he IS Walter (his profile's id)");
        Check(walterGuest.LeavesAtDay < 0f, "he stays on by the clock, about a minute (not until a share of the day)");

        yield return FaceFromAbove(walterGuest.transform);
        GossipChat clue = player.Focused as GossipChat;
        Check(clue != null && clue.Guest == walterGuest && clue.GossipId == NotebookEntries.GossipGraceCups,
            $"from above, facing Walter, E is his talk, the clue's ({Describe(player.Focused)})");
        Check(player.CurrentPrompt == "Talk to Walter", $"...the prompt is \"Talk to Walter\" (it reads \"{player.CurrentPrompt}\")");
        Check(names != null && names.PinnedName == "Walter", $"...and \"Walter\" is pinned over him (\"{(names != null ? names.PinnedName : "")}\")");
        yield return NameOverTheHead(walterGuest.transform, "Walter");
        yield return Photo("talk-walter-overhead");
        if (clue == null) yield break;
        Notebook book = SaveManager.Instance != null ? SaveManager.Instance.Notebook : null;
        bool knewBefore = book != null && book.Knows(NotebookEntries.GossipGraceCups);
        int chatsBefore = Downtime.Today.chats;
        int pagesBefore = Sfx.Requested("notebook.page");
        clue.Interact(player);
        yield return Seconds(.3f);
        string expected = NotebookEntries.GossipFor(NotebookEntries.GossipGraceCups).line;
        Barks.TryGetShown(walterGuest.transform, out Barks.Shown said);
        Check(said.text == expected, $"he says his clue in the bubble: \"{said.text}\"");
        // 8 Nov 2026 (Round 6 fix C2; the director's §3c: "it has no tail or name, so from the roof it reads close to a HUD caption"). The
        // plate has a tail; in run 1's photo it was drawn (a frame diff found a 15 x 8 px triangle under the plate's middle) but dark on
        // the dark window frame. Here the tail is checked as Barks draws it: under the plate's middle, its tip over his head point.
        Check(said.tail && !said.clamped && Mathf.Abs(said.tip.x - said.anchor.x) <= 2f && said.tip.y >= said.anchor.y - 1f,
            $"...the bubble's tail points down at him (tail {(said.tail ? "drawn" : "NOT drawn")}, its tip {said.tip.x - said.anchor.x:0} px across " +
            $"and {said.tip.y - said.anchor.y:0} px up from his head point; clamped {said.clamped})");
        Note($"his bubble: a {said.band.width:0} x {said.band.height:0} px plate (Barks' width, unchanged this round), its foot {said.band.yMin - said.anchor.y:0} px over his head point");
        Check(!expected.StartsWith("Walter", StringComparison.Ordinal) && gossip.LastSpeaker == "Walter",
            $"...as himself, no introduction (the speaker is \"{gossip.LastSpeaker}\")");
        NotebookFactData fact = book != null ? book.Find(NotebookEntries.GossipGraceCups) : null;
        Check(fact != null && fact.source == Notebook.Sources.Overheard && fact.text.IndexOf("top shelf", StringComparison.OrdinalIgnoreCase) >= 0
              && NoteSubjects.KeyOf(fact) == NoteSubjects.Grace,
            $"the notebook learns the cups fact under Grace, overheard (\"{(fact != null ? fact.text : "")}\")");
        Check(knewBefore || Sfx.Requested("notebook.page") > pagesBefore, "...with the page sound");
        Check(gossip.LastTold == NotebookEntries.GossipGraceCups && !gossip.Untold.Contains(NotebookEntries.GossipGraceCups) && !gossip.Holds(walterGuest),
            "the clue is told: nothing left to deal today");
        Check(Downtime.Today.chats == chatsBefore + 1, "one chat counted");
        Check(!ConversationController.AnyOpen && (ItemInspector.Instance == null || !ItemInspector.Instance.IsHoldingItem),
            "no conversation and no camera: Ace is free at once");
        yield return LooksAtAce(walterGuest.transform, "Walter");
        yield return Photo("talk-walter-clue");

        // Pressed again: his own small talk, not the clue.
        GossipChat his = null;
        yield return Until(() => (his = gossip.SmallTalkChat(walterGuest)) != null && his.IsAvailable, Downtime.ChatSeconds + 1.5f, "his talk is back once the line is down");
        if (lastWait)
        {
            yield return Said(walterGuest, his, "Walter again", card);
            string own = gossip.LastSmallTalk;
            bool beat = card != null && card.thread.Contains(own);
            Check(own != expected && card != null && (card.talk.Contains(own) || beat),
                $"...his own words, not the clue ({(beat ? "his thread's first beat: his first visit, counted by his profile" : "his small talk")}): \"{Short(own)}\"");
        }

        // ---------- everyone else: their own line, never Grace, never the same line twice ----------
        int others = 0;
        foreach (PatronBrain other in Seated().Where(g => g != walterGuest && g != guest).Take(3).ToList())
        {
            GossipChat theirs = gossip.SmallTalkChat(other);
            if (theirs == null) continue;
            yield return FaceFromAbove(other.transform);
            yield return Until(() => theirs.IsAvailable, 1f, $"{GuestGossip.NameOf(other)}'s talk is offered");
            if (!lastWait) continue;
            int theirPool = gossip.LinesAvailable(other);
            Check(theirPool >= GuestGossip.LeastLines, $"...{GuestGossip.NameOf(other)} draws from {theirPool} lines (at least {GuestGossip.LeastLines})");
            yield return Said(other, theirs, "from above", null);
            others++;
        }
        Note($"{others} other guest(s) talked to");
        // 8 Nov 2026 (Round 6 fix C2): every pool holds at least three lines now, so no repeat is allowed at all (run 1 allowed Dev's two).
        int repeats = heard.Count - heard.Distinct(StringComparer.Ordinal).Count();
        Check(repeats == 0, $"no line was said twice in this lab ({heard.Count} lines heard, {repeats} repeat(s); run 1: Dev's one line three times)");
        Check(heard.All(l => !Regulars.TrailsOff(l)), "...and none trails off in a \"...\" (run 1: \"Oh! Hi. I'm just... having a coffee.\")");
        Check(heard.All(l => Regulars.CardFault(l).Length == 0), "no line said names Grace, the Officer, the man, the bins, the cups, a bed, a film or Walter");

        // ---------- from the roof, a thing in reach is never named (Round 6 fix C2: run 1's "Thrift" plate over the counter) ----------
        yield return NoNameOverAThing();
    }

    // ---------- the press, and what follows ----------

    // Pressed: the bubble carries their line as their name; they look round at Ace; the talk isn't offered while the line is up.
    // `photo` (8 Nov 2026): taken once the look has been measured, about 1.8 s after the press, the look still on Ace (it holds
    // GuestGossip.LookSeconds, 2.5 s) and the line still in the bubble.
    IEnumerator Said(PatronBrain who, GossipChat talk, string how, Regulars.Regular card, string photo = null, bool byTheFace = false)
    {
        string name = GuestGossip.NameOf(who);
        int chatsBefore = Downtime.Today.chats;
        talk.Interact(player);
        yield return Seconds(.3f);
        Barks.TryGetShown(who.transform, out Barks.Shown shown);
        string line = gossip.LastSmallTalk;
        Check(shown.text.Length > 0 && shown.text == line, $"{how}: {name} says a line in the bubble: \"{Short(shown.text)}\"");
        Check(gossip.LastSpeaker == name, $"...said as {name} (the speaker is \"{gossip.LastSpeaker}\")");
        Check(Regulars.CardFault(line).Length == 0 && Regulars.Words(line) <= Regulars.TalkWords,
            $"...about themselves, within the bubble's budget ({Regulars.Words(line)} words)");
        Check(Downtime.Today.chats == chatsBefore + 1, "...one chat counted");
        Check(!talk.IsAvailable, "...and not offered again while the line is up");
        if (card != null) Check(card.talk.Contains(line) || card.thread.Contains(line) || line == card.longWait, $"...one of {card.name}'s own card's lines");
        heard.Add(line);
        yield return LooksAtAce(who.transform, name);
        // 8 Nov 2026 (fix C3): in first person, the line where the turn can be seen: never on the face (OffTheFace).
        if (byTheFace) OffTheFace(who.transform, name, $"{how}, after the press");
        if (!string.IsNullOrEmpty(photo)) yield return Photo(photo);
    }

    // 10 Nov 2026: the lab's run of that morning met Dolores mid-chat with the guest across her table, and she never turned (the
    // look 90 degrees off Ace, the chest still, three presses running): the director's chat holds a pair's eyes on each other
    // every frame, so the glance at Ace was taken back the frame after it was asked for. Whether the first guest is mid-chat when
    // the lab reaches them is the director's dice, so the lab makes it so: a chat between the guest and whoever sits nearest,
    // then the press. Spoken to, Ace's is the look for its seconds (NpcSocial.LookAtSpeaker), then the chat's again.
    IEnumerator MidChatLook(PatronBrain first, string firstName, GossipChat firstTalk, List<PatronBrain> guests)
    {
        // Whoever has someone seated within 2.5 m (a table partner): the lab's own guest if they do, else the first pair in the room
        // (which guest the lab meets first is not the same from run to run, and some sit alone).
        PatronBrain guest = null, partner = null;
        float apart = 99f;
        foreach (PatronBrain g in new[] { first }.Concat(guests.Where(x => x != first)))
        {
            if (g == null || g.GetComponent<NpcSocial>() == null) continue;
            PatronBrain near = guests.Where(o => o != null && o != g && o.GetComponent<NpcSocial>() != null)
                .OrderBy(o => (o.transform.position - g.transform.position).sqrMagnitude).FirstOrDefault();
            float far = near != null ? (near.transform.position - g.transform.position).magnitude : 99f;
            if (far > 2.5f) continue;
            guest = g; partner = near; apart = far;
            break;
        }
        if (guest == null)
        {
            Note("nobody in the room has someone seated within 2.5 m to be mid-chat with: the mid-chat look wasn't checked");
            yield break;
        }
        string guestName = GuestGossip.NameOf(guest);
        GossipChat talk = guest == first ? firstTalk : gossip.SmallTalkChat(guest);
        NpcSocial me = guest.GetComponent<NpcSocial>(), them = partner.GetComponent<NpcSocial>();
        if (talk == null) { Check(false, $"{guestName} has a talk to press (mid-chat)"); yield break; }
        if (guest != first)
        {
            // Ace a step from them, in their view (the look at him is measured from where he stands).
            Vector3 feet = InFrontOf(guest.transform, 1.5f, guest.transform.position + Vector3.up * GuestGossip.ChestHeight);
            Vector3 toward = guest.transform.position - feet;
            toward.y = 0f;
            PutAce(feet, Quaternion.LookRotation(toward.normalized).eulerAngles.y);
            yield return Frames(4);
        }
        yield return Until(() => talk != null && talk.IsAvailable, Downtime.ChatSeconds + 1f, $"...{guestName}'s talk is offered (before the mid-chat press)");
        if (!lastWait) yield break;
        if (!me.InChat) NpcAttentionDirector.ForceChat(me, them);
        yield return Seconds(.6f);
        if (!me.InChat)
        {
            Note($"no chat could be started between {guestName} and {GuestGossip.NameOf(partner)} ({apart:0.0} m apart; one of them busy): the mid-chat look wasn't checked");
            yield break;
        }
        Note($"{guestName} is mid-chat with {GuestGossip.NameOf(partner)}, {apart:0.0} m away (the director holds their eyes on each other)");
        yield return Said(guest, talk, "mid-chat with their table partner", null);
        Check(me.LookingAtSpeaker || !me.InChat, $"...and Ace's is still the look a second and a half on ({GuestGossip.LookSeconds:0.0} s in all), the chat waiting");
    }

    // Spoken to, they look round at Ace within a second and a half (the head on him within 15 degrees, or the chest turning).
    IEnumerator LooksAtAce(Transform who, string name)
    {
        NpcLookAt look = who.GetComponentInChildren<NpcLookAt>();
        float error = 999f, chest = 0f;
        float until = Time.time + 1.5f;
        while (Time.time < until && who != null)
        {
            if (look != null)
            {
                float bearing = Bearing(who, player.transform.position);
                if (look.Looking) error = Mathf.Min(error, Mathf.Abs(Mathf.DeltaAngle(look.TargetYaw, bearing)));
                chest = Mathf.Max(chest, Mathf.Abs(look.ChestYaw));
            }
            yield return null;
        }
        Check(look != null && (error <= 15f || chest >= 3f), $"{name} looks round at Ace when spoken to (the look {(error < 999f ? $"{error:0}°" : "never")} off him; the chest {chest:0}°)");
    }

    static float Bearing(Transform from, Vector3 to)
    {
        Vector3 d = to - from.position;
        d.y = 0f;
        return Vector3.SignedAngle(from.forward, d, Vector3.up);
    }

    // ---------- standing by people ----------

    static bool HasProfile(Component who)
    {
        CustomerIdentity identity = who != null ? who.GetComponent<CustomerIdentity>() : null;
        return identity != null && identity.Profile != null;
    }

    // Where Ace stands to talk to a seated person: a step from them on the room's side (toward the till, as a player walks up),
    // never in their table.
    Vector3 BesideThem(Transform person, float metres)
    {
        Transform till = player.CounterStation != null ? player.CounterStation.StandPoint : null;
        Vector3 side = (till != null ? till.position : player.transform.position) - person.position;
        side.y = 0f;
        if (side.sqrMagnitude < 1e-4f) { side = person.forward; side.y = 0f; }
        if (side.sqrMagnitude < 1e-4f) side = Vector3.back;
        side.Normalize();
        return new Vector3(person.position.x, person.position.y, person.position.z) + side * metres;
    }

    // 8 Nov 2026 (fix C3; the director's review of run 2: "Ace stands straight behind him, so the plate sits on Ace's head and
    // shoulders"): where Ace stands to be straight behind a seated person as the roof camera sees them: a step from them away from the
    // camera (his head then right over theirs on the screen), on walkable floor clear of tables and chairs, a little round either side
    // when straight back is taken. The room's side (BesideThem) only when none will do (noted).
    Vector3 StraightBehind(Transform person, float metres)
    {
        Camera eye = Camera.main;
        Vector3 away = eye != null ? eye.transform.forward : Vector3.forward;
        away.y = 0f;
        if (away.sqrMagnitude < 1e-4f) return BesideThem(person, metres);
        away.Normalize();
        foreach (float distance in new[] { metres, metres + .3f, metres - .2f })
            foreach (float angle in new[] { 0f, 12f, -12f, 25f, -25f })
            {
                Vector3 feet = person.position + Quaternion.Euler(0f, angle, 0f) * away * distance;
                if (!NavMesh.SamplePosition(feet, out NavMeshHit floor, .3f, NavMesh.AllAreas)) continue;
                if (!FreeFloor(floor.position, person)) continue;
                return floor.position;
            }
        Note($"nowhere free straight behind {GuestGossip.NameOf(person)} as the roof sees them: Ace stands on the room's side");
        return BesideThem(person, metres);
    }

    // From above: Ace a step from a seated person, his body facing them (the facing rule reads the body's yaw), then a moment for E
    // to be worked out again. 8 Nov 2026 (fix C3): `straightBehind`, from straight behind them as the roof camera sees it (run 2's case:
    // Ace's head right over theirs on the screen), else from the room's side as before.
    IEnumerator FaceFromAbove(Transform person, bool straightBehind = false)
    {
        Vector3 feet = straightBehind ? StraightBehind(person, 1.3f) : BesideThem(person, 1.3f);
        Vector3 toward = person.position - feet;
        toward.y = 0f;
        PutAce(feet, Quaternion.LookRotation(toward.normalized).eulerAngles.y);
        AceBody body = player.GetComponent<AceBody>();
        if (body != null) body.FaceToward(person.position, true);
        yield return Frames(4);
        yield return AfterBlend();
        yield return Seconds(.4f);
    }

    // In first person: Ace a step and a half in front of them (InFrontOf), the view turned onto the point.
    IEnumerator AimFromTheEye(Transform person, Vector3 point)
    {
        Vector3 feet = InFrontOf(person, 1.5f, point);
        Vector3 toward = person.position - feet;
        toward.y = 0f;
        PutAce(feet, Quaternion.LookRotation(toward.normalized).eulerAngles.y);
        yield return Frames(4);
        yield return AfterBlend();
        Vector2 a = AimAssist.Angles(view.EyePoint, point);
        view.LookTo(a.x, a.y);
        yield return Frames(4);
        yield return Seconds(.3f);
    }

    // 8 Nov 2026 (Round 6 fix C2; the director's §3b: run 1 stood Ace behind Dev, "so the photo shows his back and cannot show him
    // turning"): where Ace stands to talk to a seated person in first person: in front of them, within their view (their facing, up to
    // 75 degrees either side), on walkable floor clear of tables and chairs, nothing solid between his eyes and their chest. The room's
    // side as before (BesideThem) only when nowhere in front will do (noted).
    const float EyeHeight = 1.55f;

    Vector3 InFrontOf(Transform person, float metres, Vector3 chest)
    {
        Vector3 facing = person.forward;
        facing.y = 0f;
        if (facing.sqrMagnitude < 1e-4f) return BesideThem(person, metres);
        facing.Normalize();
        foreach (float distance in new[] { metres, metres + .3f, metres - .2f, metres + .6f })
            foreach (float angle in new[] { 0f, 25f, -25f, 50f, -50f, 75f, -75f })
            {
                Vector3 feet = person.position + Quaternion.Euler(0f, angle, 0f) * facing * distance;
                if (!NavMesh.SamplePosition(feet, out NavMeshHit floor, .3f, NavMesh.AllAreas)) continue;
                feet = floor.position;
                if (!FreeFloor(feet, person) || !InSight(feet + Vector3.up * EyeHeight, chest, person)) continue;
                return feet;
            }
        Note($"nowhere free in front of {GuestGossip.NameOf(person)}: Ace stands on the room's side (the first-person photos may show their back)");
        return BesideThem(person, metres);
    }

    // Ace's body fits on these feet: nothing solid in his capsule's room (spheres up its height, the floor under them left out) but
    // himself and the person he talks to.
    bool FreeFloor(Vector3 feet, Transform person)
    {
        CharacterController cc = player.GetComponent<CharacterController>();
        float radius = cc != null ? cc.radius : .3f, height = cc != null ? cc.height : 1.8f;
        for (float up = radius + .08f; up <= Mathf.Max(radius + .08f, height - radius) + .001f; up += Mathf.Max(.1f, radius))
        {
            int n = Physics.OverlapSphereNonAlloc(feet + Vector3.up * up, radius, overlapBuffer, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                Transform hit = overlapBuffer[i].transform;
                if (hit.IsChildOf(player.transform) || hit.IsChildOf(person)) continue;
                return false;
            }
        }
        return true;
    }

    // Nothing solid between his eyes and their chest (his own body and theirs aside), and nothing else the crosshair would pick on
    // the way. 10 Nov 2026: the crosshair takes the nearest thing to use along its ray, a trigger included (someone's talk is a
    // 0.55 m sphere round their chest), and this looked at solid things only: with the lab's guest on the banquette, "in front of
    // them" was past their table partner, the ray to Yolanda's chest ran through Dev's talk, and E was Dev's (5 checks fell with it).
    bool InSight(Vector3 eye, Vector3 chest, Transform person)
    {
        Vector3 d = chest - eye;
        float far = d.magnitude;
        if (far < .01f) return true;
        int n = Physics.RaycastNonAlloc(eye, d / far, sightBuffer, far, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide);
        for (int i = 0; i < n; i++)
        {
            Collider c = sightBuffer[i].collider;
            Transform hit = c.transform;
            if (hit.IsChildOf(player.transform) || hit.IsChildOf(person)) continue;
            if (c.isTrigger && c.GetComponentInParent<Interactable>() == null) continue;   // a zone: the crosshair passes through it
            return false;
        }
        return true;
    }

    // ---------- the name from the roof (8 Nov 2026, Round 6 fix C2; the director's §3a) ----------

    // Run 1: "The name sits on the person, not above them" ("Dev" on his torso, "Walter" on his head and the window frame; on Day 1
    // Grace's name on her bar). Its foot is over the head point, their head under the plate, it is over their bar when they have one.
    // Run 2 (8 Nov 2026, fix C3): "From the roof the guest's name lands on Ace when he stands behind them ... The plate must clear both
    // heads." It overlaps neither his head nor theirs, ever: over their head (slid at most to its limit), or, where sliding can't clear
    // his, beside their head, level with it and next to it, off their bar.
    IEnumerator NameOverTheHead(Transform who, string name)
    {
        UiPins pins = UiPins.Instance;
        yield return Await(() => pins != null && pins.FocusShowing && pins.FocusDrawnText == name, 1.5f);
        Camera eye = Camera.main;
        if (pins == null || !pins.FocusShowing || eye == null) { Check(false, $"...{name}'s name is drawn from above (UiPins)"); yield break; }
        yield return Frames(6);   // the slide, if any, eases into place
        yield return Seconds(.35f);   // 8 Nov 2026 (fix C3): and the drop beside their head (600 px a second: under a fifth of a second)
        float sf = PinsScale();
        Rect plate = pins.FocusOnScreen;
        Vector3 head = eye.WorldToScreenPoint(Barks.HeadPointOf(who));
        Rect ace = AceHeadOnScreen(eye), theirs = HeadOnScreen(who, eye);
        bool besideThem = names != null && names.PinnedBeside;
        Check(!plate.Overlaps(ace) && !plate.Overlaps(theirs),
            $"...{name}'s name clears both heads: Ace's ({Box(ace)}) and {name}'s ({Box(theirs)}); the plate {Box(plate)}, " +
            (besideThem ? "beside their head" : $"over it, slid {pins.FocusSlide / sf:0} px") + " (run 2: on Ace's head and shoulders)");
        // 9 Nov 2026 (the director's run 3: "Gus" slid 16 px and its end sat 6 px from Ace's head at the same height, "beside Ace's head
        // as much as over Gus"): clear of his head by a readable margin, 12 px at 1080p (FocusNameUI.SlideGap is 14).
        float room = RoomBetween(plate, ace);
        Check(room >= 12f * sf, $"...and clear of Ace's head by {room / sf:0} px at 1080p (12 or more: run 3's 6 read as his name as much as theirs)");
        if (besideThem)
        {
            float near = plate.center.x < theirs.center.x ? theirs.xMin - plate.xMax : plate.xMin - theirs.xMax;
            Check(plate.center.y >= theirs.yMin && plate.center.y <= theirs.yMax && near >= 0f && near <= 40f * sf,
                $"...beside {name}'s head, level with it: its middle {(plate.center.y - theirs.center.y) / sf:0} px from their head's, " +
                $"{near / sf:0} px from its side (sliding couldn't clear Ace's head; dropped {pins.FocusDrop / sf:0} px)");
            Note($"the name is on {name}'s {(plate.center.x < theirs.center.x ? "left" : "right")}, Ace's head on their {(ace.center.x < theirs.center.x ? "left" : "right")} on the screen");
        }
        else
        {
            // Its foot is drawn 6 px over the head point (UiPins.HeadGap); a frame later a seated head may have moved a pixel, hence the
            // pixel's grace (run 1's hung plate had its foot 40-odd px UNDER the head point).
            Check(plate.yMin >= head.y - 1f * sf,
                $"...over {name}'s head, never on them: the plate's foot {(plate.yMin - head.y) / sf:0} px over the head point at 1080p (run 1 hung it on the chest)");
            float off = plate.center.x - head.x, limit = plate.width * .5f - 10f * sf;
            Check(Mathf.Abs(off) <= limit + 1f * sf,
                $"...their head under the plate ({off / sf:0} px from its middle; slid {pins.FocusSlide / sf:0} px to clear Ace's head)");
        }
        if (pins.TryGetBar(who, out Rect bar, out _, out _))
            Check(!plate.Overlaps(bar) && (besideThem || bar.yMax <= plate.yMin + .5f), "...and never on their patience bar");
    }

    static float PinsScale() => Mathf.Sqrt(Mathf.Max(.1f, Screen.width / 1920f) * Mathf.Max(.1f, Screen.height / 1080f));

    // The clear room between two rectangles on the screen (pixels): the larger of the horizontal and the vertical gap, 0 when they overlap.
    static float RoomBetween(Rect a, Rect b)
    {
        float dx = Mathf.Max(a.xMin - b.xMax, b.xMin - a.xMax), dy = Mathf.Max(a.yMin - b.yMax, b.yMin - a.yMax);
        return Mathf.Max(0f, Mathf.Max(dx, dy));
    }

    // Ace's head on the screen, from his head point down to his collar (FocusNameUI's own measure, without its gap).
    Rect AceHeadOnScreen(Camera eye) => HeadBox(player.transform, eye, .42f, .16f);

    // 8 Nov 2026 (fix C3): a guest's head the same way, from their head point down to their chin (FocusNameUI's TheirHead measures).
    static Rect HeadOnScreen(Transform who, Camera eye) => HeadBox(who, eye, .36f, .15f);

    static Rect HeadBox(Transform who, Camera eye, float down, float halfWidth)
    {
        Vector3 top = Barks.HeadPointOf(who);
        Vector3 t = eye.WorldToScreenPoint(top), c = eye.WorldToScreenPoint(top - Vector3.up * down);
        Vector3 s = eye.WorldToScreenPoint(top + eye.transform.right * halfWidth);
        float half = Mathf.Abs(s.x - t.x);
        return Rect.MinMaxRect(Mathf.Min(t.x, c.x) - half, Mathf.Min(t.y, c.y), Mathf.Max(t.x, c.x) + half, Mathf.Max(t.y, c.y));
    }

    // ---------- in first person, never on the face (8 Nov 2026, fix C3; the director's review of run 2, §5) ----------

    // Run 2: "The new line's bubble (x 728-1285, y 185-265) lies in the same place, over his eyes ... The turn to Ace can't be seen."
    // The line sits over their head or beside it, never on the face: the plate misses Barks' own box of the face, and, as a check on
    // that box, three points of the head projected here (the head bone, the mouth, the eyes); its tail is drawn and it has no arrow;
    // beside the head, the tail's tip is at the head's side, level with the mouth.
    void OffTheFace(Transform who, string name, string when)
    {
        if (!Barks.TryGetShown(who, out Barks.Shown s) || s.alpha < .05f) { Note($"{when}: no line of {name}'s is up"); return; }
        Camera eye = Camera.main;
        if (eye == null) return;
        float sf = PinsScale();
        float clearance = Barks.Instance != null ? Barks.Instance.headClearance : .32f;
        Vector3 bone = Barks.HeadPointOf(who) - Vector3.up * clearance;   // the head point less its clearance: the head bone
        int under = 0;
        foreach (float up in new[] { 0f, .05f, .15f })
        {
            Vector3 p = eye.WorldToScreenPoint(bone + Vector3.up * up);
            if (p.z > 0f && s.band.Contains(new Vector2(p.x, p.y))) under++;
        }
        Check(s.face.width > 0f && !s.band.Overlaps(s.face) && under == 0,
            $"{when}: {name}'s line sits {SideWords(s.side)}, never on the face (the plate {Box(s.band)}; the face {Box(s.face)}; " +
            $"{under} of the 3 head points under the plate; run 2: over Hector's eyes)");
        Check(s.tail && !s.clamped && !s.arrow, $"...its tail drawn and no arrow (tail {s.tail}, clamped {s.clamped}, arrow {s.arrow}; run 2's arrow pointed up at the clock)");
        if (s.side == Barks.Side.LeftOf || s.side == Barks.Side.RightOf)
        {
            float edge = s.side == Barks.Side.LeftOf ? s.face.xMin : s.face.xMax;
            Check(Mathf.Abs(s.tip.y - s.aim.y) <= 1f && Mathf.Abs(s.tip.x - edge) <= 8f * sf && s.aim.y >= s.face.yMin && s.aim.y <= s.face.yMax,
                $"...its tail at the side of the head, level with the mouth (the tip at {s.tip.x:0}, {s.tip.y:0}; the head's side at {edge:0})");
        }
        else if (s.side == Barks.Side.Under)
            Check(Mathf.Abs(s.tip.x - s.aim.x) <= 1f && s.tip.y <= s.face.yMin + 1f, $"...its tail up at the chin (the tip at {s.tip.x:0}, {s.tip.y:0})");
        else
            Check(Mathf.Abs(s.tip.x - s.anchor.x) <= 2f && s.tip.y >= s.anchor.y - 1f, $"...its tail down at the head (the tip {s.tip.y - s.anchor.y:0} px over the head point)");
    }

    static string SideWords(Barks.Side side) => side switch
    {
        Barks.Side.LeftOf => "beside the head, on its left",
        Barks.Side.RightOf => "beside the head, on its right",
        Barks.Side.Under => "under the chin",
        _ => "over the head",
    };

    // ---------- the hold's ring (8 Nov 2026, Round 6 fix C2; the director's §6: "a ring fills beside Grace's head") ----------

    // A hold on a person fills a ring round the prompt's own button at the bottom, never beside them. The talk takes no hold, so the
    // ring is drawn through the call a person's hold makes (HoldRing.OnPrompt), half full, over "Talk to {name}"; the Day 1 guide lab
    // holds the real one ("Hold to ask Grace for quiet", its photo 09c). The interactor hides the ring every frame no hold is under
    // way, so the lab draws it again each frame (KeepTheRing) while it looks and photographs.
    IEnumerator HoldRingOnThePrompt(Transform who, string name)
    {
        keepRing = true;
        StartCoroutine(KeepTheRing(who));
        yield return null;
        yield return new WaitForEndOfFrame();
        Rect glyph = HoldRing.Glyph, ring = HoldRing.OnScreen;
        Camera eye = Camera.main;
        Vector3 head = eye != null ? eye.WorldToScreenPoint(Barks.HeadPointOf(who)) : Vector3.zero;
        float sf = PinsScale();
        Check(HoldRing.OnThePrompt && HoldRing.Who == null && HoldRing.For == who && glyph.width > 0f,
            $"a hold on {name} fills a ring round the prompt's own button (found at {Box(glyph)}), nothing beside them");
        Check(ring.Contains(glyph.center) && ring.width > glyph.width && glyph.yMax <= Screen.height * .3f,
            $"...centred on the button at the bottom of the screen (the ring {Box(ring)}, {ring.width / sf:0} px at 1080p)");
        Check(!ring.Overlaps(new Rect(head.x - 80f * sf, head.y - 80f * sf, 160f * sf, 160f * sf)),
            $"...and nowhere near {name}'s head ({head.x:0}, {head.y:0})");
        yield return Photo("talk-hold-ring");
        keepRing = false;
        yield return null;
        HoldRing.Hide();
    }

    IEnumerator KeepTheRing(Transform who)
    {
        while (keepRing && who != null)
        {
            HoldRing.OnPrompt(who, .5f);
            yield return null;
        }
    }

    static string Box(Rect r) => $"{r.xMin:0}-{r.xMax:0} x {r.yMin:0}-{r.yMax:0}";

    // ---------- from the roof, names over people only (8 Nov 2026, Round 6 fix C2; the director's §6: run 1's "Thrift" plate) ----------

    // Ace at each station's stand point from above; the first time E is on a thing (no person), nothing is pinned over it.
    IEnumerator NoNameOverAThing()
    {
        foreach (StationInteractable station in StationInteractable.All.ToList())
        {
            if (station == null || station.StandPoint == null) continue;
            PutAce(station.StandPoint.position, station.StandPoint.eulerAngles.y);
            yield return Frames(4);
            yield return Seconds(.5f);
            Interactable thing = player.Focused;
            if (thing == null || thing is GossipChat || thing.GetComponent<CustomerBrain>() != null) continue;
            UiPins pins = UiPins.Instance;
            Check(names != null && names.PinnedName.Length == 0 && (pins == null || !pins.FocusShowing),
                $"from above, E on a thing ({Describe(thing)}, the prompt \"{player.CurrentPrompt}\"): no name over it, only people are named from the roof");
            yield break;
        }
        Note("from above no thing came into E's reach at a station's stand point: the names-over-things rule isn't checked here");
    }

    // Ace with his FEET on a point (his origin is his middle; a seated person's transform is on the floor).
    void PutAce(Vector3 feet, float yaw)
    {
        CharacterController cc = player.GetComponent<CharacterController>();
        float below = cc != null ? cc.center.y - cc.height * .5f : -1f;
        Vector3 at = feet;
        at.y = feet.y - below + .02f;
        CafeLabDirector.Instance.MoveAce(at, yaw);
    }

    IEnumerator AfterBlend()
    {
        yield return Frames(3);
        CinemachineBrain brain = Camera.main != null ? Camera.main.GetComponent<CinemachineBrain>() : null;
        yield return Await(() => brain == null || !brain.IsBlending, 4f);
        yield return Frames(3);
    }

    // ---------- the room ----------

    static IEnumerable<PatronBrain> Seated()
    {
        GameObject theMan = LodgerDay.Instance != null ? LodgerDay.Instance.Visitor : null;
        foreach (PatronBrain p in FindObjectsByType<PatronBrain>(FindObjectsInactive.Exclude))
            if (p != null && p.isActiveAndEnabled && p.IsSeated && !p.IsLeaving && (theMan == null || p.gameObject != theMan)) yield return p;
    }

    // Everyone at the counter but Walter is heard and turned away (the game's own refusal), so nobody waits on Ace.
    void TurnAway()
    {
        foreach (CustomerBrain c in FindObjectsByType<CustomerBrain>(FindObjectsInactive.Exclude))
        {
            if (c == null || !c.isActiveAndEnabled || c.IsLeaving || c == walterComing) continue;
            if (c.CanHearIntake) c.HearIntake();
            if (c.CanRefuse) c.RefuseJob();
        }
    }

    IEnumerator TurnAwayEveryone(float seconds)
    {
        float until = Time.realtimeSinceStartup + seconds;
        while (Time.realtimeSinceStartup < until)
        {
            TurnAway();
            yield return null;
        }
    }

    IEnumerator WaitTurningAway(Func<bool> condition, float seconds, string what)
    {
        float until = Time.realtimeSinceStartup + seconds;
        while (!Safe(condition) && Time.realtimeSinceStartup < until)
        {
            TurnAway();
            yield return null;
        }
        lastWait = Safe(condition);
        Check(lastWait, what + (lastWait ? "" : $" (gave up after {seconds:0} s)"));
    }

    static string Describe(Interactable it) => it == null ? "nothing" : $"{it.GetType().Name} \"{it.Prompt}\"";
}
