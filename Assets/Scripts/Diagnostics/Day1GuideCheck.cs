using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

// ---------------------------------------------------------------------------
// DAY 1'S GUIDE - PLAY CHECK (playtest 4, 10 Oct 2026; a lab session only: Fixit Fidget > Playtest 4 > UI > 1 - Day 1
// guide - play check (lab, drives itself))
//
// A fresh Day 1 in the lab (the lab's own save; the playtest save is never used), the overhead view, the keyboard's words.
// It drives Grace's visit with the game's own calls (as the conversation check does) up to her camera on the bench, and
// photographs the cards, the names and the floor marker at each step, at 1920 x 1080:
//   1. the first screen: the goal on the card, "WASD Move · E Use" in the strip;
//   2. a step along the counter on Ace's own legs (a scripted stick, as the café lab walks him): the strip stays until he
//      has walked a few metres and used E; off the staff's side, "Go behind the counter." with THE FLOOR MARKER at the till's
//      stand (Day 1's first moment: below);
//   3. Grace at the counter: the talk card, her name pinned over her head (E's target), her patience bar over her at the
//      bar's size (UiPins.BarWidth x BarHeight: 72 x 9 px at BarScale 1.3), coloured by her patience; the card settles to
//      one line after ~6 s and comes back in full after ~10 s more;
//   4. in first person nothing is pinned (the crosshair has the name); a few metres more on foot; E for real (when the
//      Game view has the keyboard): the conversation, no card and no pins over it, the strip's movement words go; she's
//      heard and the camera taken;
//   5. the intake tray: the card says so, with the camera's picture and no button while the marker points ("Pick up Grace's
//      camera."), the marker across from her tray (the second moment);
//   6. picked up: "Camera to the bench." with the marker at the bench's stand (the third moment);
//   7. set down on the bench; 8. worked on: the card over the bottom prompt near the work, no pins, no job number, the
//      mouse's tools line; stepped back;
//   9. Grace frustrated (her patience set low): the impatience card once, her name over her; reassured, it goes;
//  10. the Officer, if he comes in within the check's time: his talk card ("Day 1 · The Officer"), his coffee's first
//      steps ("Make the coffee." with the marker at the drinks machine's stand, the fourth moment; the cup stack in its close-up).
// Playtest 4 run 2 (11 Oct): right after the pickup at the till, E won't give the camera straight back unfixed; a walk-in
// sent in at the door as the Officer sets off reaches the counter first, and the card names whoever E talks to (that
// walk-in, "The Officer is waiting too."); at the drinks machine the card stays on his coffee, not Grace's latte.
// 12-13 Oct (the findings' §4: the bar bigger, "not too big obviously but enough for it to feel good and look good"): the bar,
// the name over her head and her job's dot are measured against UiPins' one family (BarScale), never a number of their own;
// and three close-ups of her head (name, bar, dot) at three times a 1080p screen's size, for the Producer's eye on the size:
// 02b when her bar first shows, 05b with her job's colour beside it, 09b impatient (the bar low and red, her name pinned).
// Playtest 7 (19 Oct 2026): the first card says the goal (since 2 Nov 2026, Round 2's D11: the second café's chip and "Five
// stars for a second Ace's.", no "franchise"; the settled line wears no goal chip); the words carry the
// button as the icon contract's helper (ControlHints.Interact), never a spelled-out key; the line is 26 px and at most
// WordBudget.NowLine words once the card has settled; "Go behind the counter" follows the staff's side (the till, the bench,
// the back bar), never Ace standing there.
// 2 NOV 2026 (his decision D5 after the 1 Nov playtest: "One Now line (an icon and up to six words)"): the check holds, all
// through and at each step, every Now line at most six words (WordBudget.DayNowLine); and from above the sweat drop and the
// burst over Grace at Juice's overhead size (80 px) for its overhead life (2.4 s), photographed close (the reassured tick went on
// 8 Nov 2026, Round 6 fix C3: her line says it). (The ring on the thing the line named, the floor disc of 6 Nov and the pins,
// and every check of them, went on 8 Nov 2026: below.)
// 7 NOV 2026 (with Builder B's bench opening itself): set down, the bench opens itself (B's lines in step 7, as he wrote them: the
// Day 1 card stands aside, ○ steps back, then "E Work on the camera"). And (Builder D's N1 a: the selection starts where Ace looks
// now) with a cup in hand in the machine's close-up the line names his drink's button ("Look at the Coffee button.") while
// another nozzle is chosen and steps aside once his is (8 Nov 2026, fix C3: said once), never "✕ Place the cup under ..." beside
// the machine's own "✕ Pour ..." (12b).
//
// 8 NOV 2026 (Round 6; his verdict of 7 Nov after playing 195d12f: "god we went backwards ... we literally are doing a highlighted
// circle on everything and it looks so sooo ugly, all i wanted was that gta highlight ... only in the tutorial aspect of the game
// ... everything i say must LOOK exceptional on both first person and isometric"; his calls 1-3). Every mark is gone (GuideMark's
// ring and disc, the pins, the quiet rings) and this lab's checks of them with it. In their place THE FLOOR MARKER (FloorMarker), a
// gold ring on the floor under a column of light, a thing in the room, at Day 1's four moments and nowhere else. The targets
// (/root/r6/targets/marker-overhead.jpg, marker-first-person.jpg): a gold ring on the floor, a faint column with its top rim
// showing from the roof; a gold rim and a translucent column brighter at its edges, fading to nothing at the top, from the
// bench. At each moment, from above AND in first person (the view turned onto it; his law), the lab holds that the marker:
//   * stands at the right floor point (the till's stand; the staff side across from her tray; the bench's stand; the machine's
//     stand), the place's roof scale from above (FloorMarker.RoofScale, since Fix A3) and 1x in first person (the breath inside 0.97-1.03);
//   * is in the photo's pixels: inside its projected ellipse at least MarkerRimPixels (12 at 1080p) pixels of the ring's gold,
//     and a column above it, each gone with its own part undrawn (FloorMarker.LabHideDisc, LabHidden);
//   * is the one thing drawn: no ring of any kind on the screen (BenchRing is active only in the bench's close-up), no mark
//     canvas, and the Now line a picture and at most four words with no button while the marker points (DayOneGuideUI);
//   * goes as Ace arrives on it (his feet within 0.45 m): it pops out within 0.3 s with the one soft sound, the place is taught,
//     and it does not come back for the step, nor ever again for that place (named again off the staff's side: no marker);
//   * at the bench, goes the frame the close-up opens by itself (ItemInspector.CloseUpOpened) and shows in no frame of it;
//   * at the machine, is gone in the machine's close-up, where the line names the goal, "Pour Coffee for the Officer.";
//   * and by the lab's hand (FloorMarker.LabShow), the back shelf's and the thrift shelf's markers stand on walkable floor and
//     read in both views too (13-...: the first time each is named after Day 1).
// 8 NOV 2026 (Fix A2, after run 1's photos and the director's review of them): the ring is looked for as its own colour after the
// café's post chain (#F2C14E comes out about #D3B746), with the disc alone undrawn for a frame (FloorMarker.LabHideDisc), so the
// column's gold can't pass for it; the column is measured on its own (and how much it lifts what's behind it is noted: the
// director's "about 20 levels, not 80"); from above it draws through the counter (ZTest Always) and its ring is about 97 x 66 px;
// in first person 0.75 m off the bench's marker nothing of it is drawn (03c: never a wall across his view); the four-word rule
// counts the step's own words (not the day's goal, said once, nor a lead like "Grace's coming."); the arrival's 0.3 s pop-out is
// not "a marker elsewhere"; the goal is said once on the first screen (the HUD's plate, or the card); and Grace is framed for 03b.
// 8 NOV 2026 (Fix A3, after run 2's photos and the director's review of them, /root/r6/reports/director-run2.md §1; his call 2:
// "never on a person ... or a place already visited"; his approved size, "Radius 0.6 m, height 1.3 m"). The marker now stands
// back from where Ace stands to use the place onto floor the roof camera sees (FloorMarker.WhereItStands: its Stand is the line's
// floor point, its Point where it is drawn), at 1x and 1.3 m in both views, depth tested in both (ZTest LEqual: never drawn over a
// person), in the target's pale gold. So the lab holds, at each moment and view:
//   * its stand point is the line's; it stands back at most the place's MaxShift, where the roof's home pose sees at least 10 of
//     16 points of its rim (the tray 8: the device stays in reach, so its near arc may lie behind the counter);
//   * from the roof at its place's own scale (FloorMarker.RoofScale: the largest up to the target's 2.33x that keeps it whole on
//     floor the roof sees), its foot within 15 % of the model's size for that place (RoofModelPx: 40-42 px in this aisle; the
//     target's 97 px needs a ring 2.7 m across), 1.3 m tall in first person and the same factor taller from the roof;
//   * THE RING'S COLOUR AGAINST THE TARGET'S: the rim's pixels (the most ring-like on each radial where the ring shows) have a
//     median within RimTolerance (20 levels) of the target's, (228,201,123) from the roof and (224,199,126) in first person, and
//     the floor just inside the rim rises at least InsideLiftFromAbove (+35) in red from the roof (the target: +50 to +70), at
//     least InsideLiftFirstPerson (+18) in first person;
//   * THE SCREEN SHARE: in first person 0.75 m and 1.75 m off its middle (dirt/02's distance) nothing of it is drawn; and all
//     through, whenever it is drawn, the box round its rim and mouth on the screen is at most 15 % of it (measured here, not read);
//   * NO CHARACTER INSIDE THE RING: all through, whenever it is drawn (and not popping out as Ace arrives), nobody's feet (the
//     café's people, and Ace unless he is walking into it) stand inside its rim for three samples running (0.2 s) with it still
//     more than a third drawn (its fade for feet takes 0.25 s);
//   * ONCE, EVER, BY THE STEP (the production audit of run 2's Day 1: the tray's marker came back at 4:25 PM for a second
//     device): the camera taken from a step away teaches the tray with no arrival and no sound, and named again the tray gets no
//     marker; and at the end the marker came out at most once at each of Day 1's places (FloorMarker.CameOutAt). Fix A4 (run 3's
//     "the intake tray 2"): a coming-out is once a step; the lab's own "Hands full" (two cups) names no place, and the tray's step
//     that comes back after it is FloorMarker.ReturnsAt's, checked where it happens (HandsFullOnlyWithNoFreeHand);
//   * the thrift shelf's point and its marker at least 1.5 m from every station's stand point (bench3/00, dirt/05: it rang Ace
//     at the bench).
// Fix C3's requests (R1-R9, its report: the Now line steps aside while the prompt says its step; no reassured tick) are applied
// here as C3 wrote them; its R2 (the tray's words) is kept a step from the tray's point instead of on it (above).
// Eight photos, 01a-counter-overhead ... 04b-machine-first-person, each with a close zoom (-zoom.png, 3x) for the director's
// review against the targets. The repair itself is the bench's (Bench 3). Photos and report.txt go to Logs/UI/day1-guide-<time>/.
// Nothing is saved in the scene; the lab's save is the only file the game writes. Play mode ends by itself when it reports.
//
// 16 NOV 2026: AFTER THE CART (the ledger's hole 9; the lead's call: "what the cart taught counts as taught. What is new in the café
// is a room"). Fixit Fidget > Playtest 4 > UI > 1b - Day 1 guide after the cart - play check (lab, drives itself): the same Day 1,
// played the same way, on the café's first checkpoint as the keys write it after the cart's morning (TheCafeAfterTheCartsMorning:
// the game's own Spine.TheCafeAfterTheCart; the cart's lab checks the keys write that record). The one thing changed from the first
// mode is the cart's record in the save. It holds:
//   * the record: the cart's quest done, its coffees and repairs handed over, so the till and the first repair count as taught;
//   * the counter: off the staff's side the line names the counter ("Go behind the counter.") and its marker does not come out, from
//     above and in first person, at the first card and again with Grace waiting at the till (02c: what the lead looks at);
//   * the tray's, the bench's and the machine's markers come out once each, as in the first mode (02a, 02b: the tray's);
//   * the bench: no first repair's card (in its corner "Help" alone, no zoom's words), the outline on the tool; stuck past the
//     bench's own 12 s "what's left" fires by itself 0 times (1 in the first mode: both modes count it), and a press on Help still
//     lights what's left and names the zoom;
//   * counted at the end: the counter 0 (the line named it), the tray 1, the bench 1, the machine 1; the card for 0 repairs.
// Both modes print the same tag and end line. Its photos and report go to Logs/UI/day1-guide-after-the-cart-<time>/.
// ---------------------------------------------------------------------------
public sealed class Day1GuideCheck : PlayLab
{
    public const string PendingKey = "FixitFidget.Playtest4.Day1GuideCheck";
    /// <summary>16 Nov 2026: PendingKey's value for this lab started at the café (the first mode), and for the café's Day 1 after the
    /// cart (on the café's first checkpoint as the keys write it: TheCafeAfterTheCartsMorning).</summary>
    public const int AtTheCafeMode = 1, AfterTheCartMode = 2;
    /// <summary>This run is the café's Day 1 after the cart (AfterTheCartMode).</summary>
    public bool afterTheCart;

    protected override string Title => afterTheCart
        ? "Day 1's guide after the cart: what the cart taught counts as taught (the floor marker, the first repair's card) - play check"
        : "Day 1's guide: the cards, the floor marker, the names and the bars - play check";
    protected override string Tag => "[Day 1 guide check]";
    // 16 Nov 2026 (round 1; the ledger's hole 2): every label in its photos whole and said once, or a FAILED check naming it.
    protected override bool WordsHeldWhole => true;

#if UNITY_EDITOR
    // Asked for by the editor (Playtest4UISteps) for this lab Play session: start once the scene is up.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void StartFromTheEditor()
    {
        int asked = PlayerPrefs.GetInt(PendingKey, 0);
        if (asked == 0) return;
        PlayerPrefs.DeleteKey(PendingKey);
        PlayerPrefs.Save();
        if (!CafeLab.Active)
        {
            Debug.LogWarning("[Day 1 guide check] The check was asked for outside a lab session; it only runs in the lab.");
            return;
        }
        var go = new GameObject("Day 1 guide check (this Play session only)");
        var lab = go.AddComponent<Day1GuideCheck>();
        lab.afterTheCart = asked == AfterTheCartMode;
        lab.folder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Logs", "UI",
            $"day1-guide{(lab.afterTheCart ? "-after-the-cart" : "")}-{DateTime.Now:yyyy-MM-dd_HHmmss}"));
    }
#endif

    /// <summary>
    /// 16 Nov 2026 (the ledger's hole 9): the café's first checkpoint as the keys write it after the cart's one morning played
    /// through: the game's own Spine.TheCafeAfterTheCart, from the cart's save at his door (one morning; its five steps and its quest
    /// done; the morning as built, four coffees and two repairs handed over, claude/cart-morning-spec-2026-11-14.md §4; the till the
    /// cart's lab took on 15 Nov, $244). Its room is SaveData's own, as the first mode's is, so the two differ by the cart's record
    /// alone. The cart's lab checks that the keys write such a record (SpineLab, at his door and after the reload).
    /// </summary>
    public static SaveData TheCafeAfterTheCartsMorning()
    {
        var atHisDoor = new SaveData
        {
            chapter = Spine.Cart, day = 1, money = 244,
            quests = new QuestSaveData
            {
                doneSteps = new[] { Quests.StepPitch, Quests.StepCoffees, Quests.StepRepair, Quests.StepDeposit, Quests.StepHome },
                doneQuests = new[] { Quests.CartKeys },
                counterNames = new[] { Quests.CountCartDrinks, Quests.CountCartRepairs },
                counterValues = new[] { 4, 2 },
            },
        };
        return Spine.TheCafeAfterTheCart(atHisDoor);
    }

    const BindingFlags Any = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

    PlayerMovement movement;
    PlayerInteractor interactor;
    CafeViewMode view;
    PlayerCarry carry;
    ItemInspector inspector;
    ConversationController conversation;
    DayOneGuideUI guide;
    ShopUI shop;
    UiPins pins;
    MethodInfo setPad;
    bool padWas;

    protected override IEnumerator Run()
    {
        yield return Until(() => DayClock.Instance != null && DayClock.Instance.Day == 1 && DayClock.Instance.IsOpen
                                 && !DayClock.Instance.DayOver && Camera.main != null, 30f, "the lab opened on a fresh Day 1");
        if (!lastWait) yield break;
        movement = FindAnyObjectByType<PlayerMovement>();
        interactor = movement != null ? movement.GetComponent<PlayerInteractor>() : null;
        view = movement != null ? movement.GetComponent<CafeViewMode>() : null;
        carry = movement != null ? movement.GetComponent<PlayerCarry>() : null;
        inspector = movement != null ? movement.GetComponent<ItemInspector>() : null;
        conversation = movement != null ? movement.GetComponent<ConversationController>() : null;
        guide = FindAnyObjectByType<DayOneGuideUI>();
        shop = FindAnyObjectByType<ShopUI>();
        pins = UiPins.Ensure();   // 8 Nov 2026: made on first use (the "You" pin used to make it on Day 1's first frame; it is gone)
        Check(movement != null && interactor != null && view != null && carry != null && inspector != null && conversation != null,
            "Ace is in the scene, with his interactor, view, hands, bench and conversation");
        Check(guide != null && shop != null && pins != null, "the HUD has its guide, its controls strip and the pins over the café");
        if (movement == null || interactor == null || view == null || carry == null || inspector == null || conversation == null
            || guide == null || shop == null || pins == null) yield break;
        StartCoroutine(WatchTheQuietLine());   // 24 Oct 2026 (Days): the quiet moments' line, all through (judged at the end)
        StartCoroutine(WatchTheFirstRepairCard());   // 16 Nov 2026: the first repair's card, every frame (judged at the end)
        TheRecord();   // 16 Nov 2026: what this café was taught on a cart, from its save

        // The keyboard's words for the check (a pad touched in an earlier lab leaves its flag up), put back at the end.
        setPad = typeof(PadInput).GetProperty("UsingPad", BindingFlags.Static | BindingFlags.Public)?.GetSetMethod(true);
        padWas = PadInput.UsingPad;
        setPad?.Invoke(null, new object[] { false });
        if (view.FirstPersonSelected)
        {
            view.SetFirstPerson(false);
            yield return Seconds(1.5f);
        }
        yield return Seconds(.6f);
        Note($"the Game view is {Screen.width} x {Screen.height}; photos are saved at 1920 x 1080; the HUD's scale here is {HudScale():0.00}");

        // ---------- 1. the first screen ----------
        // 2 Nov 2026 (Round 2, his D11 "the goal as a picture"; N054 "What is franchising ... 12 or 13 or 14?"): the goal is a
        // second Ace's, its chip first (TheGoal; the words alone until the sheet carries the chip), no "franchise".
        // 8 Nov 2026 (Fix A2; the director's review of run 1, §6: "The goal said twice on one screen", the card and the HUD's plate
        // in 01a and 01b): the goal is said once on the first screen. While the HUD's plate says it (HudCorners.FranchiseLine), the
        // card says where to stand or who is on the way instead (DayOneGuideUI.HudSaysTheGoal); with no plate up, the card says it.
        // 16 Nov 2026 (the quest round): the HUD's plate is gone, so the card says it, from its first frame (the quest's chip names
        // the next star: HQ's ladder). The check keeps both arms: the plate must never come back as well as the card.
        yield return Until(() => guide.CardShowing && (guide.CardText.Contains(TheGoal.Words) || HudSaysTheGoal()), 15f,
            "the first card is up, and the goal is said");
        yield return Seconds(1.6f);   // the plate comes 0.6 s after the day opens; the card waits for it (DayOneGuideUI.HudGoalWait)
        string first = guide.CardText;
        // 8 Nov 2026 (integrator, run 2's one failure: the card read " Grace is on her way. " with no "Day 1 · Grace"): by the
        // time the HUD's plate is up the first card has been on screen past its 3 s in full (it came with the day, before the
        // lab's camera waits) and has settled to its one compact line, which never carries the title (DayOneGuideUI.Draw). The
        // title is asked of the full card only; the compact line is asked for its words.
        bool firstCompact = guide.CardCompact;
        bool hudGoal = HudSaysTheGoal();
        bool behindAtFirst = interactor.OnStaffSide || interactor.NearDrinks || interactor.IsAtBeverageStation;
        Check(hudGoal != first.Contains(TheGoal.Words),
            hudGoal ? $"the goal is said once on the first screen: by the HUD's plate (\"{HudCorners.Instance.FranchiseLine}\"), not again by the card (\"{Plain(first)}\")"
                    : $"the first card says the goal (\"{TheGoal.Words}.\"): the HUD's plate isn't up");
        Check((first.Contains("Day 1 · Grace") || firstCompact) && (hudGoal
                ? first.Contains(DayOneGuideUI.FirstNow("Grace", behindAtFirst)) && (behindAtFirst || first.Contains("Grace's coming"))
                : (first.Contains(DayOneGuideUI.FirstCard("Grace", true)) || first.Contains(DayOneGuideUI.FirstCard("Grace", false)))
                  && (first.Contains(DayOneGuideUI.FirstAlso("Grace", true)) || first.Contains(DayOneGuideUI.FirstAlso("Grace", false)))),
            $"...and who is on the way, in the guide's words: \"{Plain(first)}\"{(firstCompact ? " (the card settled to its compact line: no title by design)" : "")}");
        string goalChip = NoteIcons.Tag(TheGoal.Chip);
        bool chipWhereSaid = goalChip.Length == 0 || (hudGoal ? HudCorners.Instance.GoalChipShowing : first.Contains(goalChip));
        Check(!first.ToLowerInvariant().Contains("franchise") && chipWhereSaid && (goalChip.Length > 0 || !first.Contains(TheGoal.Chip)),
            goalChip.Length > 0 ? $"...the second café's picture before the goal ({TheGoal.Chip}, on the {(hudGoal ? "HUD's plate" : "card")}), and no \"franchise\""
                                : $"...no \"franchise\"; the sheet has no {TheGoal.Chip} yet, so the goal is words alone (no tag drawn as letters)");
        bool staffSide = interactor.OnStaffSide || interactor.NearDrinks || interactor.IsAtBeverageStation;
        Check(staffSide != first.Contains("behind the counter"),
            $"\"behind the counter\" only when Ace isn't on the staff's side already (he is{(staffSide ? "" : "n't")})");
        Check(Mathf.Abs(guide.LineSize - DayOneGuideUI.FullSize) < .01f && DayOneGuideUI.FullSize >= 24f && DayOneGuideUI.TitleSize >= 20f,
            $"the step is drawn at {guide.LineSize:0} px (the rule: at least 24; the title {DayOneGuideUI.TitleSize:0}, at least 20)");
        // 8 Nov 2026 (Round 6): no "You" over Ace, no pin of any kind on the first screen (his verdict of 7 Nov); the name alone, when
        // something is in reach.
        yield return Seconds(.5f);
        Check(NothingButTheName(out string drawnFirst), $"nothing is pinned or ringed on the first screen but the name of what's in reach ({drawnFirst})");
        // 20 Oct (builder T's strip): the walk key is an icon now, so the check compares against the same helper the strip uses.
        Check(DayOneGuideUI.MovementHintWanted && shop.ViewHint.Contains(ControlHints.Walk) && shop.ViewHint.Contains("Move") && shop.ViewHint.Contains("Use"),
            $"Day 1's controls strip says how to walk and use: \"{Plain(shop.ViewHint)}\"");
        yield return Photo1080("01-the-first-screen");

        // ---------- 2. a step along the counter (his own legs) ----------
        Transform till = interactor.CounterStation != null ? interactor.CounterStation.StandPoint : null;
        StationInteractable bench = StationInteractable.All.FirstOrDefault(s => s != null && s.IsWorkSurface && s.StandPoint != null);
        Check(till != null && bench != null, "the counter and the repair bench have stand points");
        if (till == null || bench == null) yield break;
        Vector3 along = bench.StandPoint.position - till.position;
        along.y = 0f;
        yield return WalkTo(till.position + along.normalized * 1.2f, 6f);
        yield return WalkTo(till.position, 6f);
        yield return Frames(3);
        Check(DayOneGuideUI.MovementHintWanted, "the strip's \"WASD Move · E Use\" stays until he has walked a few metres and used E");

        // ---------- 2b. Day 1's first moment: off the staff's side, "Go behind the counter." with the floor marker at the till's stand ----------
        // 16 Nov 2026 (the ledger's hole 9): after the cart, the line names the counter and its marker doesn't come out: the cart's one
        // marker taught where to stand.
        if (afterTheCart)
            yield return NoMarkerAtTheCounter("the first card", TheCustomersSide(), till, "01a-counter-overhead-no-marker", "01b-counter-first-person-no-marker", null);
        else yield return TheCounterMarker(till);

        // ---------- 3. Grace at the counter ----------
        CustomerBrain grace = null;
        yield return Until(() => (grace = FindRegular(GraceCameraEpisode.ProfileId)) != null, 60f, "Grace comes in");
        if (!lastWait) yield break;
        // The guide reads the café every 0.15 s: give it a look at her before judging its card and pin.
        yield return Seconds(.4f);
        if (!grace.CanHearIntake && !grace.CanDecide)
        {
            // 20 Oct: the first card says the goal now (2 Nov: "Five stars for a second Ace's." over "Grace is on her way."), and
            // settles to its one line ("Grace is on her way."); either way it hasn't jumped ahead while she walks in.
            Check(guide.CardText.Contains("is on her way") || guide.CardText.Contains("Grace's coming"),
                $"while she walks in, the card still says she's on her way (\"{Plain(guide.CardText)}\")");
            // 2 Nov 2026 (Round 2): the goal's picture is the full card's; the settled line is a step, and wears none.
            if (guide.CardCompact)
                Check(guide.NowChip != TheGoal.Chip && !guide.CardText.Contains(TheGoal.Chip),
                    $"...settled, the line is the step alone, no goal chip (\"{Plain(guide.NowText)}\", chip \"{guide.NowChip}\")");
        }
        yield return Until(() => grace == null || grace.CanHearIntake, 150f, "she reaches the counter");
        if (!lastWait || grace == null) yield break;
        // 16 Nov 2026 (the ledger's hole 9; what the lead looks at): after the cart, Grace waiting at the till and Ace off the staff's
        // side: the line names the counter for her, and no marker comes out there, from above and in first person.
        if (afterTheCart)
            yield return NoMarkerAtTheCounter("Grace at the till", BesideTheQueue(), till, "02c-grace-at-the-till-no-marker-overhead",
                "02c-grace-at-the-till-no-marker-first-person", grace);
        if (grace == null) yield break;
        if (!interactor.BehindCounter) PutAce(till.position, till.eulerAngles.y);
        string talk = DayOneGuideUI.TalkWords("Grace", false, false);
        // 8 Nov 2026 (Round 6 fix C3, SAID ONCE; the director's review of run 2, §7 item 7): from above behind the counter E talks to
        // her, so the prompt at the bottom says the step ("E Talk to Grace") and the card steps aside with those words.
        yield return Until(() => guide.SteppedAside && guide.AsideText.Contains(talk), 5f,
            $"the prompt says the step, and the card steps aside with \"{talk}\" (said once)");
        Check(!guide.CardShowing && (interactor.CurrentPrompt ?? "") == "Talk to Grace",
            $"...the prompt alone: \"{interactor.CurrentPrompt}\", no card");
        // 8 Nov 2026 (Round 6): a person is never a place: no marker for her, and nothing drawn on the screen but her name.
        Check(guide.PlaceKind == FloorMarker.Place.None && (FloorMarker.Instance == null || !FloorMarker.Instance.Showing),
            $"no floor marker for a person (the line's place: {guide.PlaceKind})");
        // The name fades in over an eighth of a second: judged once it has.
        yield return Await(() => pins.FocusShowing && pins.FocusText == "Grace", 1.5f);
        Check(pins.FocusShowing && pins.FocusText == "Grace", "her name is pinned over her head (what E talks to), one pin");
        Check(NothingButTheName(out string drawnAtTheCounter), $"...and nothing else is drawn round her: no ring, no pin ({drawnAtTheCounter})");
        Rect name = pins.FocusOnScreen;
        Vector3 head = Camera.main.WorldToScreenPoint(Barks.HeadPointOf(grace.transform));
        Check(name.yMin >= head.y - 1f && Mathf.Abs(name.center.x - head.x) < name.width, $"...above her head ({name.yMin:0} px up; her head point {head.y:0})");
        Check(Mathf.Abs(pins.FocusTextSize - UiSkin.Hud(UiPins.NameSize)) < .01f,   // 15 Nov 2026: the HUD's floor (UiSkin.Label)
            $"...her name at {pins.FocusTextSize:0} px, the bar's family ({UiPins.Family()})");
        float sf = PinsScale();
        bool barUp = pins.TryGetBar(grace.transform, out Rect bar, out Color colour, out bool dot);
        if (barUp)
        {
            Check(Mathf.Abs(bar.width - UiPins.BarWidth * sf) <= 1.5f && Mathf.Abs(bar.height - UiPins.BarHeight * sf) <= 1f,
                $"her patience bar is {bar.width / sf:0} x {bar.height / sf:0} px at 1080p ({bar.width:0} x {bar.height:0} on this screen; " +
                $"the rule is {UiPins.BarWidth:0} x {UiPins.BarHeight:0}, BarScale {UiPins.BarScale:0.0#})");
            Color want = UiPins.ColourAt(grace.PatienceFraction);
            Check(Mathf.Abs(colour.r - want.r) + Mathf.Abs(colour.g - want.g) + Mathf.Abs(colour.b - want.b) < .08f,
                $"...coloured by her patience ({grace.PatienceFraction:0.00})");
            Check(bar.yMax <= name.yMin + .5f, "...and under her name, never on it");
            Check(!dot, "no job colour beside it yet (nothing taken)");
        }
        else Check(false, "her patience bar is drawn over her (UiPins)");
        yield return Photo1080("02-grace-at-the-counter-name-and-bar");
        // Close on her head the moment her bar shows: her name over it, the bar under it (the Producer judges the size by eye).
        if (barUp) yield return CloseOnHead("02b-patience-bar-close", grace.transform);

        // In first person the name is the crosshair's (as it always was): nothing pinned, and (8 Nov 2026) no ring round her head.
        view.SetFirstPerson(true);
        yield return Seconds(1.6f);
        Check(!pins.FocusShowing, "in first person no name is pinned (the crosshair has it)");
        Check(NothingButTheName(out string drawnFirstPerson), $"...and nothing is drawn round her head in first person ({drawnFirstPerson})");
        // The card stays: settled to one line after ~6 s, back in full after ~10 s more with no progress. 8 Nov 2026 (Round 6 fix C3,
        // SAID ONCE): judged where the card is the step's, in first person with the view off her ("Look at Grace. [E] Talk."); from
        // above at the till the prompt says it and the card steps aside (above).
        LookAtPoint(movement.transform.position - movement.transform.forward * 4f + Vector3.up * 1.4f);
        string talkLookFirst = DayOneGuideUI.TalkWords("Grace", true, false);
        yield return Until(() => guide.CardShowing && guide.CardText.Contains(talkLookFirst), 3f,
            $"the view off her, the card says the step: \"{talkLookFirst}\"");
        yield return Until(() => guide.CardCompact, 9f, "after about six seconds the card settles to one line, still on screen");
        if (lastWait)
        {
            Check(Mathf.Abs(guide.LineSize - DayOneGuideUI.CompactSize) < .01f && DayOneGuideUI.CompactSize >= 24f,
                $"...the line at {guide.LineSize:0} px (the rule: at least 24; it was 18)");
            Check(!WordBudget.Over(guide.NowText, WordBudget.NowLine),
                $"...one step, within the Now line's budget (\"{Plain(guide.NowText)}\": {WordBudget.Report(guide.NowText, WordBudget.NowLine)})");
            yield return Photo1080("03-the-card-settled");
        }
        yield return Until(() => !guide.CardCompact && guide.CardReminding, 13f, "ten seconds more with no progress: back in full, once (a pulse, no sound)");
        if (lastWait) yield return Photo1080("04-the-card-back-in-full");
        // 8 Nov 2026 (Fix A2; the director's review of run 1, §6: "03b-grace-in-first-person-no-ring.jpg has no Grace in it, so it
        // proves nothing"): the view turned onto her first, her head a little over the middle of the frame, then judged and taken.
        LookAtPoint(Barks.HeadPointOf(grace.transform) - Vector3.up * .3f);
        yield return Seconds(.6f);
        Vector3 herHead = Camera.main != null ? Camera.main.WorldToScreenPoint(Barks.HeadPointOf(grace.transform)) : new Vector3(0f, 0f, -1f);
        Check(herHead.z > 0f && herHead.x > Screen.width * .25f && herHead.x < Screen.width * .75f && herHead.y > Screen.height * .3f && herHead.y < Screen.height * .9f,
            $"...turned onto her, she is in the frame (her head at {herHead.x:0}, {herHead.y:0} of {Screen.width} x {Screen.height})");
        Check(NothingButTheName(out string drawnOnHer), $"...and looking at her, nothing is drawn round her but her name ({drawnOnHer})");
        // 8 Nov 2026 (Round 6 fix C3, SAID ONCE; run 2's 03b: "Look at Grace. [E] Talk." over "E Talk to Grace"): looking at her, the
        // prompt says the step and the card steps aside.
        yield return Until(() => guide.SteppedAside && !guide.CardShowing && (interactor.CurrentPrompt ?? "") == "Talk to Grace", 1f,
            "looking at her, the prompt says the step, and the card steps aside (said once)");
        yield return Photo1080("03b-grace-in-first-person-no-ring");
        view.SetFirstPerson(false);
        yield return Seconds(1.6f);

        // A few metres more on foot, if he hasn't walked them yet (to the bench and back, behind the counter).
        if (guide.WalkedOnDayOne < DayOneGuideUI.WalkMetres)
        {
            yield return WalkTo(bench.StandPoint.position, 8f);
            yield return WalkTo(till.position, 8f);
            yield return Frames(3);
        }
        Check(guide.WalkedOnDayOne >= DayOneGuideUI.WalkMetres, $"Ace has walked {guide.WalkedOnDayOne:0.0} m on his own legs");
        if (!interactor.BehindCounter) PutAce(till.position, till.eulerAngles.y);
        yield return Seconds(.4f);

        // ---------- 4. E: the conversation ----------
        yield return PressKey(Key.E);
        bool realE = conversation.InConversation;
        if (!realE)
        {
            Note("the Game view did not have the keyboard: the conversation was opened directly (as E on her does)");
            conversation.Begin(grace);
        }
        yield return Frames(3);
        Check(conversation.InConversation, "E on her opens the conversation");
        Check(!guide.CardShowing && pins.AllHidden, "a conversation has the screen: no card, no pins");
        if (realE)
            Check(!DayOneGuideUI.MovementHintWanted,
                "walked a few metres and used E: the guide's movement words go (the strip keeps Move and Use every day)");
        else Note("E wasn't pressed for real, so the strip's movement words stay (they go after a real E)");
        conversation.Advance();
        yield return Until(() => conversation.RepliesShowing, 10f, "her request, then Ace's replies");
        if (!lastWait) yield break;
        // 16 Nov 2026 (round 1; the ledger's hole 7, Night0/15 and Talk/2-middle-b: a gold disc with a "G" though her picture exists):
        // in the talk she wears her own picture in the disc, the one answer every face asks (NotePhotos.PersonPicture), no letter.
        TheirPicture(grace, "Grace");
        yield return Photo1080("04c-grace-talking-her-picture");
        int take = conversation.Replies.ToList().FindIndex(r => r.Kind == ReplyKind.Accept);
        Check(take >= 0, $"a reply takes the job ({string.Join(" | ", conversation.ReplyTexts)})");
        if (take < 0) yield break;
        conversation.ChooseReply(take);
        yield return Until(() => grace == null || grace.WasAccepted, 3f, "Ace takes her camera");
        // ...and her ticket, born in the talk, wears the very same picture in its ring (one person, one picture).
        yield return SameFaceOnTheTicket(grace, "Grace");
        for (int i = 0; i < 8 && conversation.InConversation; i++)
        {
            conversation.Advance();
            yield return Seconds(.4f);
        }
        yield return Until(() => !conversation.InConversation, 12f, "the conversation closes");
        if (grace == null) yield break;

        // ---------- 5. the intake tray: Day 1's second moment ----------
        // Ace a step away from the counter BEFORE the camera comes out: standing on the tray's point already, the marker has nothing
        // to point at (the rule), and the moment couldn't be photographed.
        PutAce(bench.StandPoint.position, bench.StandPoint.eulerAngles.y);
        yield return Until(() => grace.ActiveJob != null, 10f, "her camera comes out on the intake tray");
        JobBase camera = grace != null ? grace.ActiveJob : null;
        if (camera == null) yield break;
        yield return Until(() => guide.CardText.Contains("Pick up Grace's camera"), 6f, "the card: pick her camera up (2 Nov 2026: six words, the device by one word)");
        Check(!guide.CardText.Contains("shelf") && !guide.CardText.Contains("Press ") && !guide.CardText.Contains("intake tray"),
            $"...in those words: \"{Plain(guide.CardText)}\"");
        Check(guide.PlaceKind == FloorMarker.Place.Tray, $"the Now line's place is the intake tray ({guide.PlaceKind})");
        // 8 Nov 2026 (Round 6): while the marker points, the line is the camera's picture and at most four words, no button (the
        // camera's own prompt says the button once Ace is there: one screen says a thing at most twice).
        Check(guide.MarkerWords && !guide.CardText.Contains(ControlHints.Interact) && WordBudget.Words(LineNow()) <= 4,
            $"...the marker's form: a picture and at most four words, no button (\"{Plain(LineNow())}\", {WordBudget.Words(LineNow())} words)");
        if (PadInput.IconsAvailable)
            Check(guide.NowChip == NoteIcons.ItemCamera, $"...wearing the camera's picture (\"{guide.NowChip}\")");
        Vector3 trayFloor = guide.FloorOf(FloorMarker.Place.Tray, camera);
        yield return MarkerAt("her camera on the tray: the tray", FloorMarker.Place.Tray, trayFloor, "02a-tray-overhead", "02b-tray-first-person");
        yield return HandsFullOnlyWithNoFreeHand(camera);
        bool tagged = false;
        if (pins.TryGetBar(grace.transform, out Rect waiting, out _, out tagged))
        {
            Check(tagged, "her bar has her job's colour beside it now (the ticket's tape, the device's tag)");
            if (tagged && pins.TryGetDot(grace.transform, out Rect jobDot))
                Check(Mathf.Abs(jobDot.width - UiPins.TagDot * sf) <= 1f && Mathf.Abs(jobDot.center.y - waiting.center.y) <= 1f
                      && jobDot.xMax <= waiting.xMin + .5f,
                    $"...a {jobDot.width / sf:0} px dot (the family's {UiPins.TagDot:0}), level with the bar, just left of it");
        }
        yield return Photo1080("05-the-intake-tray");
        if (tagged) yield return CloseOnHead("05b-patience-bar-close-her-job-colour", grace.transform);
        // 8 Nov 2026 (Fix A3; the production audit of run 2's Day 1, the autopilot at human speed: the tray's marker came back at
        // 4:25 PM for Malcom's phone after Grace's camera had used it at 10:22, since a place was taught only by Ace's feet on its
        // point, and the autopilot, or a player, takes the device from a step away). Ace a step from the tray's point, off the
        // marker's walk-in and its ring, the camera still in E's reach: the marker keeps pointing, and the line keeps its form (the
        // same words, no reword, no second tick) until the step moves on. (The arrival's pop is held at the counter, the bench and
        // the machine.) Fix C3's R2, kept here a step from the point (it stood on it): with the camera in E's reach its prompt says
        // the step and the line steps aside with the same words.
        string trayLine = Squeezed(LineNow());
        FloorMarker trayMarker = FloorMarker.Instance;
        Vector3 aStepAway = trayMarker != null && trayMarker.StepPlace == FloorMarker.Place.Tray ? AStepFromTheTray(trayMarker, camera) : Vector3.zero;
        Check(aStepAway != Vector3.zero,
            $"a step from the tray's point there is staff-side floor off the marker's walk-in and ring with the camera in E's reach ({(aStepAway != Vector3.zero ? $"{aStepAway.x:0.00}, {aStepAway.z:0.00}" : "none found")})");
        if (aStepAway != Vector3.zero) PutAce(aStepAway, YawTo(aStepAway, camera.transform.position));
        yield return Seconds(.4f);
        Check(trayMarker != null && trayMarker.StepPlace == FloorMarker.Place.Tray && !trayMarker.Arrived,
            $"...a step from it, the tray's marker still points (no arrival: {(trayMarker != null ? trayMarker.Arrivals : 0)} arrivals so far)");
        // 8 Nov 2026 (Round 6 fix C3, SAID ONCE): standing there with the camera in E's reach, its prompt says the step and the line
        // steps aside with the same words (they come back as they were, no reword, no tick, once the prompt leaves it).
        string trayNow = Squeezed(guide.SteppedAside ? guide.AsideText : LineNow());
        Check(guide.MarkerWords && trayNow == trayLine,
            $"...standing there, the line keeps its words until the step moves on (\"{trayNow}\"{(guide.SteppedAside ? $", aside for the prompt \"{interactor.CurrentPrompt}\"" : "")})");

        // ---------- 6. picked up, from a step away: Day 1's third moment ----------
        ItemInteractable item = camera.GetComponentInChildren<ItemInteractable>();
        Check(item != null, "the camera can be picked up");
        if (item == null) yield break;
        FloorMarker before = FloorMarker.Instance;
        int popsBefore = before != null ? before.Pops : 0;
        int arrivalsBefore = before != null ? before.Arrivals : 0, soundsBefore = before != null ? before.Sounds : 0, doneBefore = before != null ? before.StepsDone : 0;
        item.Interact(interactor);
        yield return Until(() => carry.Contains(camera), 3f, "Ace picks the camera up from a step away (as E on it does)");
        yield return Frames(3);
        // 8 Nov 2026 (Fix A3): its step done (the device off the tray), the tray is taught wherever Ace stood: no arrival, no sound.
        FloorMarker taken = FloorMarker.Instance;
        Check(FloorMarker.Taught(FloorMarker.Place.Tray) && taken != null && taken.StepsDone > doneBefore && taken.Arrivals == arrivalsBefore && taken.Sounds == soundsBefore,
            $"taken from a step away, the tray is taught by its step done, not by Ace's feet on its point: no arrival, no sound ({(taken != null ? taken.StepsDone - doneBefore : 0)} step(s) done, {(taken != null ? taken.Arrivals - arrivalsBefore : 0)} arrival(s), {(taken != null ? taken.Sounds - soundsBefore : 0)} sound(s))");
        Check(!FloorMarker.PointsAt(FloorMarker.Place.Tray, trayFloor),
            "...and named again (the audit's second device, Malcom's phone at 4:25 PM), the tray gets no marker: once, ever");
        // Back at the till, by her: E's checks there.
        PutAce(till.position, till.eulerAngles.y);
        // Grace is still within E's reach on her way to a seat: E must not give her the camera straight back unfixed (playtest
        // 4 run 2, the first hour's #2: "[E] Hand it back (Rejected)" under this very card, one press from "Never again").
        yield return Frames(3);
        string prompt = interactor.CurrentPrompt ?? "";
        Check(!grace.JobReady && !prompt.Contains("Hand it back") && !prompt.Contains("unfixed"),
            $"...and E won't give it straight back to her unfixed (the bottom line: \"{(prompt.Length > 0 ? prompt : "nothing")}\")");
        // Checklist v2 §5.7: on the carry step the intake tray doesn't offer it back either; the line shows only what's in hand.
        string bottom = shop.PromptLine;
        Check(!prompt.Contains(DropInteractable.IntakeTrayWords) && !prompt.Contains(DropInteractable.PutBackWords)
              && Plain(bottom).Contains("Grace's camera"),
            $"...nor does the intake tray (the line: \"{Plain(bottom)}\")");
        // 8 Nov 2026 (Round 6 fix C2; the director's §6: "In hand reunion film camera · Dirty Lens and Film Path", eight words): the
        // caption is the camera's picture and whose it is; no "In hand", no fault (the ticket carries it).
        Check(!Plain(bottom).Contains("In hand") && !Plain(bottom).Contains("Dirty") && (!PadInput.IconsAvailable || bottom.Contains("item_camera")),
            $"...the caption over the prompt is the camera's picture and \"Grace's camera\", no fault (\"{Plain(bottom)}\")");
        yield return Until(() => guide.CardText.Contains("to the bench"), 4f, "the card: take it to the bench");
        Check(guide.PlaceKind == FloorMarker.Place.Bench, $"...the Now line's place is the bench ({guide.PlaceKind})");
        // 8 Nov 2026 (Round 6): while the marker points at the bench, "Camera to the bench." with the camera's picture, no button.
        Check(guide.MarkerWords && guide.CardText.Contains("Camera to the bench.") && !guide.CardText.Contains(ControlHints.Interact),
            $"...the marker's form: \"{Plain(LineNow())}\" (a picture and four words, no button)");
        // (The mat's put-down mark, BenchGlow's, is Builder B's this round: his call 4, outline only. Nothing of it is read here.)
        FloorMarker after = FloorMarker.Instance;
        // 8 Nov 2026 (the integrator, run 1's photos): the real look needs the marker's own shader and the ring file; a fallback
        // draws a flat tube and a square, and the pixel checks below would blame the wrong thing.
        Check(FloorMarker.ShaderReport == "own/file", $"the marker draws with its own shader and the ring file (got \"{FloorMarker.ShaderReport}\")");
        Check(after != null && after.Pops == popsBefore + 1 && after.StepPlace == FloorMarker.Place.Bench,
            $"picked up, the marker came out at the bench ({(after != null ? after.Pops - popsBefore : 0)} time(s); at the {(after != null ? after.StepPlace.ToString() : "nothing")})");
        yield return MarkerAt("the camera in hand: the bench", FloorMarker.Place.Bench, bench.StandPoint.position, "03a-bench-overhead", "03b-bench-first-person");
        yield return NeverAcrossTheView(FloorMarker.Place.Bench);
        yield return Photo1080("06-carry-it-to-the-bench");

        // ---------- 7. on the bench ----------
        // "when the player is there, they just know automatically, hey, you're at the right location": on the marker, it pops out
        // with its one sound and stays gone while he's there.
        yield return Arrives("the bench", FloorMarker.Place.Bench, bench.StandPoint.position);
        PutAce(bench.StandPoint.position, bench.StandPoint.eulerAngles.y);
        yield return Frames(3);
        // 7 Nov 2026 (N4 a, with Builder B's bench opening itself). The nine lines from bench.Interact on are B's, from his report
        // (5.1), as he wrote them. Around them: every frame that close-up is up is read once it is drawn (WatchTheBenchOpen), for
        // the marker, from the landing frame on; and the marker must have heard it open (B's ItemInspector.CloseUpOpened).
        FloorMarker heard = FloorMarker.Instance;
        int heardBefore = heard != null ? heard.CloseUpsHeard : 0;
        benchFrames = benchFramesMarked = 0;
        watchingTheBench = true;
        StartCoroutine(WatchTheBenchOpen());
        bench.Interact(interactor);
        yield return Until(() => !carry.Contains(camera) && StationInteractable.BenchHolds(camera), 3f, "...and sets it down on the bench (as E there does)");
        // 7 Nov 2026 (N4 a, B): set down, the bench opens itself: no second press, and no Day 1 card over the bench's own.
        yield return Until(() => inspector.IsHoldingItem && inspector.FocusedItem == camera && ItemInspector.OpenedByItself, 1f, "the bench opens itself on her camera");
        Check(!guide.CardShowing, "...and the Day 1 card stands aside for the bench's card");
        // ○ steps back at once: the camera on the mat, and the card says the press that opens it again (a press still works).
        inspector.StepBack();
        yield return Until(() => !inspector.IsHoldingItem && StationInteractable.BenchHolds(camera), 1f, "○ steps back at once, the camera left on the mat");
        // 8 Nov 2026 (Round 6 fix C3, SAID ONCE): with the camera's own prompt up ("E Work on the reunion film camera") the card steps
        // aside with its step; with E on something else, the card says it.
        string workWords = $"{ControlHints.Interact} Work on the camera";
        yield return Until(() => guide.CardText.Contains(workWords) || guide.SteppedAside && guide.AsideText.Contains(workWords), 4f,
            "the step: E at the bench works on it (2 Nov 2026: four words)");
        bool cameraPrompt = interactor.Focused != null && interactor.Focused.GetComponentInParent<JobBase>() == camera;
        Check(cameraPrompt ? guide.SteppedAside && !guide.CardShowing : guide.CardShowing,
            $"...said once: {(cameraPrompt ? $"the camera's prompt \"{interactor.CurrentPrompt}\", the card aside" : $"the card (E is on \"{(interactor.Focused != null ? interactor.Focused.name : "nothing")}\")")}");
        watchingTheBench = false;
        Check(benchFrames > 0 && benchFramesMarked == 0,
            $"...over the close-up that opened by itself the marker showed in no frame, from its first ({benchFramesMarked} of {benchFrames} frames)");
        Check(heard != null && heard.CloseUpsHeard > heardBefore,
            $"...and the marker heard it open (ItemInspector.CloseUpOpened: {(heard != null ? heard.CloseUpsHeard - heardBefore : 0)} heard)");
        Check(FloorMarker.Taught(FloorMarker.Place.Bench) && (FloorMarker.Instance == null || !FloorMarker.Instance.Showing),
            "...the bench is taught, and Ace is at it: no marker under him");
        // 8 Nov 2026 (Round 6 fix C2; the director's §6: run 1's "Thrift" plate over the counter, the rejected "Drinks" pin's twin): from
        // the roof only people are named; the camera on the mat has no name over it (the prompt says what E does).
        yield return Seconds(.6f);
        // 8 Nov 2026 (integrator, run 3: it failed on "the pin: Grace" with E on Grace, who sits at the counter by the bench): the rule is
        // "only people are named from the roof", so a pin over the person E is on is right; the camera on the mat is never named.
        bool pinOnAPerson = interactor.Focused is CustomerInteractable;
        Check(!pins.FocusShowing || pinOnAPerson,
            $"nothing is named over the camera from the roof, only people are (the pin: \"{(pins.FocusShowing ? pins.FocusText : "none")}\"" +
            $"{(pins.FocusShowing && pinOnAPerson ? ", over the person E is on" : "")})");
        Check(NothingButTheName(out string drawnOnTheBench), $"...and nothing else is drawn over it: no pin, no ring ({drawnOnTheBench})");
        yield return Photo1080("07-on-the-bench");

        // ---------- 8. at the bench ----------
        Check(interactor.WorkOn(camera.GetComponentInChildren<ItemInteractable>()), "E on it at the bench brings it into the close-up");
        yield return Until(() => inspector.IsHoldingItem, 3f, "...the close-up is up");
        yield return Seconds(1.6f);
        // Checklist v2 §5.6: no guide card at the bench; the bench's own card names her and the step's tool (its outline, the one mark
        // there, is Builder B's lab's this round: his call 4).
        Check(!guide.CardShowing, "at the bench there is no guide card: the bench's card and the outline are the guide");
        Check(BenchCards.Showing && BenchCards.JobLine.StartsWith("Grace:"), $"...the bench's card names her: \"{BenchCards.JobLine}\" / \"{BenchCards.CurrentVerb}\"");
        Check(BenchCards.CurrentStep != null && BenchCards.CurrentStep.tool != null, "...and the step names its tool (the outline on it is Bench 3's to measure)");
        Check(pins.AllHidden, "no pins over the close-up");
        Check(FloorMarker.Instance == null || !FloorMarker.Instance.Showing, "no floor marker over the close-up (the bench's outline is the guide there)");
        JobMarker[] markers = FindObjectsByType<JobMarker>(FindObjectsInactive.Exclude);
        Check(markers.All(m => m.LabelText.Length == 0), $"no job number anywhere ({markers.Length} job tags up in the café)");
        Check(!markers.Any(m => m.TagShowing && m.GetComponentInParent<JobBase>(true) == inspector.FocusedItem), "no tag over the device on the mat");
        // 16 Nov 2026 (the ledger's hole 9): after the cart, the cart's first repair was the game's first: no first repair's card here.
        if (afterTheCart) yield return NoFirstRepairCard();
        else
        {
            // The close-up's controls are on their own card since 12 Oct (BenchCards), not the bottom prompt's tools line.
            // 20 Oct (builder B's card): the keys are icons from ControlHints, the words say what they do; no brackets.
            yield return Await(() => BenchCards.ControlsText.Contains("Drag a tool"), 2f);
            string controls = BenchCards.ControlsText;
            Check(controls.Contains(ControlHints.Use) && controls.Contains("Drag a tool") && controls.Contains(ControlHints.Cancel)
                  && controls.Contains(ControlHints.BenchHelp) && !controls.Contains("[") && BenchCards.ControlsShowing,
                $"the first repair's controls card, the mouse's icons with words: \"{Plain(controls)}\"");
            // 2 Nov 2026 (N037, N086 "What's left? ... What is the help button?"): one name for the button everywhere.
            Check(BenchCards.Plain(controls).Contains(BenchCards.HelpName) && !BenchCards.Plain(controls).Contains("What's left")
                  && BenchCards.Plain(BenchCards.HeldControlsText).Contains(BenchCards.HelpName) && !BenchCards.Plain(BenchCards.HeldControlsText).Contains("What's left"),
                $"...and the help key is called \"{BenchCards.HelpName}\" on the box and the held card alike");
        }
        yield return Photo1080("08-at-the-bench");
        // 16 Nov 2026 (the ledger's hole 9): stuck on it past the bench's own pulse, "what's left" by itself: once here, none after the cart.
        yield return StuckOnTheFirstRepair(grace);
        inspector.StepBack();
        yield return Until(() => !inspector.IsHoldingItem, 3f, "...and right-click with bare hands puts it down and steps back");
        yield return Seconds(1.4f);

        // ---------- 9. the first frustrated customer ----------
        yield return Impatience(grace);

        // ---------- 9b. "Let me focus" takes a hold (1 Nov 2026) ----------
        yield return FocusTakesAHold(grace);

        // ---------- 10. the Officer's coffee, if he comes in within the check's time ----------
        yield return TheOfficer(grace, till);

        // ---------- 10b. the stations after Day 1, by the lab's hand: the back shelf's and the thrift shelf's markers ----------
        yield return EveryPlace();

        // ---------- 10c. once, ever: a taught place named again gets no marker ----------
        yield return OnceEver(till);

        // ---------- 11. the quiet moments' line (24 Oct 2026; Designer P's §2.1 and §6.7), watched all through ----------
        Check(waitingWhileNeeded == 0, $"no waiting job on the Now line while anyone needed Ace ({waitingWhileNeeded} of {quietSamples} samples)");
        Check(findEarly == 0, $"the thrift find's line never came before Grace's visit was over ({findEarly} samples)");
        Check(quietBadWords == 0, $"every waiting job's line kept to {WordBudget.DayNowLine} words, the buttons as icons ({quietBadWords} over)");
        Note(quietSamples > 0 ? $"a waiting job was on the line in {quietSamples} samples (the last: \"{Plain(quietLast)}\")"
                              : "no waiting job came up while the check watched (Day 1's come once Grace's visit is over)");

        // ---------- 12. 2 Nov 2026 (D5), watched all through: six words a line; 8 Nov 2026: the marker's rules ----------
        Check(longLines.Count == 0, $"every Now line kept to {WordBudget.DayNowLine} words ({lineSamples} samples; over: {(longLines.Count == 0 ? "none" : string.Join(" | ", longLines))})");
        Check(markerWrongPlace == 0 && markerOverCloseUp == 0,
            $"the floor marker, pointing, was only ever at the place the Now line named ({markerWrongPlace} samples elsewhere; the first: {firstWrongPlace}) and never over a close-up ({markerOverCloseUp}); up in {markerSamples} samples ({markerLeaving} of them popping out as Ace arrived, the line moved on), " +
            $"it popped in {(FloorMarker.Instance != null ? FloorMarker.Instance.Pops : 0)} times (comings-out, returns for the same step and the lab's hand), Ace arrived on it {(FloorMarker.Instance != null ? FloorMarker.Instance.Arrivals : 0)} times, {(FloorMarker.Instance != null ? FloorMarker.Instance.Sounds : 0)} sounds in all");
        Check(markerLongLines.Count == 0 && markerButtonLines.Count == 0,
            $"while the marker pointed, every line was a picture and at most four words with no button ({markerLineSamples} samples; over: {(markerLongLines.Count == 0 ? "none" : string.Join(" | ", markerLongLines))}; with a button: {(markerButtonLines.Count == 0 ? "none" : string.Join(" | ", markerButtonLines))})");
        Check(ringSamples == 0, $"no ring of any kind was drawn on the screen outside the bench's close-up ({ringSamples} of {lineSamples} samples; the first: {firstRing})");
        // 8 Nov 2026 (Fix A3), watched all through: never a wall across his view, never round a person, never a place already visited.
        Check(shareOver == 0,
            $"whenever the floor marker was drawn, its share of the screen (the box round its rim and its mouth) was at most {FloorMarker.ShareGone * 100f:0} % ({shareSamples} samples; the most {shareMost * 100f:0.0} %; over: {shareOver}, the first: {firstShareOver})");
        Check(feetOver == 0,
            $"nobody's feet stood inside the drawn ring with it still drawn ({feetSamples} samples with feet inside it faded within 0.2 s; {feetOver} not; the first: {firstFeetOver})");
        var dayOne = new[] { FloorMarker.Place.Counter, FloorMarker.Place.Tray, FloorMarker.Place.Bench, FloorMarker.Place.Machine };
        string cameOut = string.Join(", ", dayOne.Select(place => $"the {Words(place)} {FloorMarker.CameOutAt(place)}"));
        // 8 Nov 2026 (Fix A4): its returns for the same step after a line that named no place (the lab's "Hands full") are said, not
        // counted: a coming-out is the marker appearing at a place for a step, once.
        string returns = string.Join(", ", dayOne.Where(place => FloorMarker.ReturnsAt(place) > 0).Select(place => $"the {Words(place)} {FloorMarker.ReturnsAt(place)}"));
        Check(dayOne.All(place => FloorMarker.CameOutAt(place) <= 1),
            $"on Day 1 the marker came out at most once at each place, never again at a place already visited (the production audit's tray at 4:25 PM; times out: {cameOut}; back for the same step after a line that named no place: {(returns.Length > 0 ? returns : "none")})");

        // ---------- 13. 16 Nov 2026 (the ledger's hole 9): what Day 1 taught, counted, by where the game began ----------
        Check(cardFor.Count == (afterTheCart ? 0 : 1),
            afterTheCart ? $"after the cart the first repair's card does not show again: it showed for {cardFor.Count} repair(s) ({cardFrames} frames; the cart's first repair had it)"
                         : $"started at the café the first repair's card showed for {cardFor.Count} repair(s), Grace's camera, the game's first ({cardFrames} frames)");
        if (afterTheCart)
        {
            int atCounter = FloorMarker.CameOutAt(FloorMarker.Place.Counter), atTray = FloorMarker.CameOutAt(FloorMarker.Place.Tray);
            int atBench = FloorMarker.CameOutAt(FloorMarker.Place.Bench), atMachine = FloorMarker.CameOutAt(FloorMarker.Place.Machine);
            Check(counterNamed > 0 && atCounter == 0,
                $"after the cart the counter's marker does not come out ({atCounter}), though the line named the counter in {counterNamed} samples");
            Check(atTray == 1 && atBench == 1 && atMachine == 1,
                $"...and the tray's, the bench's and the machine's come out once each ({atTray}, {atBench}, {atMachine}): new places in a room");
        }
    }

    // 24 Oct 2026 (Days): the Now line's waiting jobs, ten times a second while the check runs: never while anyone needs Ace,
    // never the find before the featured visit is over, every line within the budget with no button words.
    int quietSamples, waitingWhileNeeded, findEarly, quietBadWords;
    string quietLast = "";

    IEnumerator WatchTheQuietLine()
    {
        CustomerSpawner spawner = FindAnyObjectByType<CustomerSpawner>();
        while (this != null && isActiveAndEnabled)
        {
            Downtime.Job showing = DayOneGuideUI.ShowingWaitingJob;
            if (showing != Downtime.Job.None)
            {
                quietSamples++;
                if (!Downtime.NobodyNeedsAce) waitingWhileNeeded++;
                if (showing == Downtime.Job.Find && spawner != null && !spawner.FeaturedVisitOver) findEarly++;
                string line = guide != null ? guide.NowText : "";
                if (line.Length > 0)
                {
                    if (WordBudget.Over(line, WordBudget.DayNowLine) || line.Contains("[") || line.Contains("Press ")) quietBadWords++;
                    quietLast = line;
                }
            }
            WatchTheGrammar();
            yield return new WaitForSecondsRealtime(.1f);
        }
    }

    // 7 Nov 2026 (N4 a, with Builder B's bench opening itself): while step 7 asks, every frame the bench's close-up is up, read once
    // the frame is drawn (the marker places itself in LateUpdate, so the landing frame itself is read too): the floor marker there.
    // B: "A disc that hides on CloseUpOpened (or while ItemInspector.Working) never shows for a frame over the close-up." (The
    // marker does the same.)
    bool watchingTheBench;
    int benchFrames, benchFramesMarked;

    IEnumerator WatchTheBenchOpen()
    {
        var drawn = new WaitForEndOfFrame();
        while (watchingTheBench && this != null)
        {
            yield return drawn;
            if (!ItemInspector.Working) continue;
            benchFrames++;
            FloorMarker marker = FloorMarker.Instance;
            if (marker != null && marker.Showing) benchFramesMarked++;
        }
    }

    // 2 Nov 2026 (D5): every Now line at most six words (the step in full and the settled line alike). 8 Nov 2026 (Round 6): the
    // marker only ever at the place the line names and never over a close-up; while it points, the line a picture and at most four
    // words with no button; and no ring of any kind on the screen outside the bench's close-up.
    int lineSamples;
    readonly System.Collections.Generic.List<string> longLines = new(), markerLongLines = new(), markerButtonLines = new();
    int markerSamples, markerWrongPlace, markerOverCloseUp, markerLineSamples, ringSamples, markerLeaving;
    string firstRing = "none", firstWrongPlace = "none";

    void WatchTheGrammar()
    {
        // 16 Nov 2026 (the ledger's hole 9): the samples in which the drawn line named the counter (after the cart its marker must
        // still not have come out: judged at the end).
        if (guide != null && guide.CardShowing && guide.PlaceKind == FloorMarker.Place.Counter) counterNamed++;
        FloorMarker marker = FloorMarker.Instance;
        bool closeUp = inspector != null && inspector.IsHoldingItem || interactor != null && interactor.InCloseUp;
        if (marker != null && marker.Showing && !labHoldsTheMarker)
        {
            markerSamples++;
            // 8 Nov 2026 (Fix A2; run 1's "3 samples elsewhere", report.txt:244): the counter's arrival. Ace on the till's stand is
            // on the staff's side, so the line moves on (no place) the moment he gets there, while the marker pops out over its
            // 0.3 s (FloorMarker.Hide: mid pop-out the pop finishes, then it forgets): three 0.1 s samples. A marker popping out at
            // the place Ace has just reached is the arrival, not a marker elsewhere: only a pointing marker is held to the line's
            // place, and the first sample that isn't, if any, is named. (Fix A3: the marker's stand point is the line's; where it is
            // drawn stands back from it, FloorMarker.WhereItStands.)
            if (guide != null && !marker.Arrived && (marker.StepPlace != guide.PlaceKind || (marker.Stand - guide.PlacePoint).sqrMagnitude > .25f))
            {
                markerWrongPlace++;
                if (firstWrongPlace == "none")
                    firstWrongPlace = $"the marker at the {Words(marker.StepPlace)}, the line's place the {Words(guide.PlaceKind)} (\"{Plain(LineNow())}\") at {Time.realtimeSinceStartup - started:0.0} s";
            }
            if (marker.Arrived) markerLeaving++;
            if (closeUp) markerOverCloseUp++;
        }
        WatchTheMarker(marker);
        if (!closeUp && !NothingButTheName(out string drawn))
        {
            ringSamples++;
            if (firstRing == "none") firstRing = $"{drawn} at {Time.realtimeSinceStartup - started:0.0} s";
        }
        if (guide == null || !guide.CardShowing || guide.NightLine) return;
        lineSamples++;
        string line = guide.NowText;
        if (line.Length > 0 && WordBudget.Over(line, WordBudget.DayNowLine) && longLines.Count < 8 && !longLines.Contains(Plain(line))) longLines.Add(Plain(line));
        if (marker != null && marker.Showing && !labHoldsTheMarker && guide.MarkerWords && line.Length > 0)
        {
            markerLineSamples++;
            // 8 Nov 2026 (Fix A2; run 1's report.txt:245 failed on "Five stars for a second Ace's."): the rule is the step's. Day 1's
            // first card in full draws the day's goal as its line (its title, said once) with the place in its second line ("Go
            // behind the counter. Grace's coming."): there the step is that line's place, and who is coming is its lead, not counted.
            string step = MarkerStepWords(line, guide.CardText);
            if (WordBudget.Words(step) > 4 && markerLongLines.Count < 8 && !markerLongLines.Contains(Plain(step))) markerLongLines.Add(Plain(step));
            if (step.Contains(ControlHints.Interact) && markerButtonLines.Count < 8 && !markerButtonLines.Contains(Plain(step))) markerButtonLines.Add(Plain(step));
        }
    }

    // 8 Nov 2026 (Fix A3): whenever the marker is drawn and not popping out as Ace arrives (the lab's hand included), its share of
    // the screen as measured here (ShareOnScreen), the most seen, and the samples over FloorMarker.ShareGone (15 %): "never a wall
    // across his view"; and whose feet stand inside its drawn rim with it still more than a third drawn, three samples running
    // (0.2 s: its fade for feet takes 0.25 s, FloorMarker.FeetFadeSeconds): "never round a person".
    int shareSamples, shareOver, feetSamples, feetOver, feetRun;
    float shareMost;
    string firstShareOver = "none", firstFeetOver = "none";

    void WatchTheMarker(FloorMarker marker)
    {
        if (marker == null || !marker.Showing || marker.Arrived) { feetRun = 0; aceFromLast = -1f; return; }
        float share = ShareOnScreen(Camera.main, marker);
        shareSamples++;
        shareMost = Mathf.Max(shareMost, share);
        if (share > FloorMarker.ShareGone + .005f)
        {
            shareOver++;
            if (firstShareOver == "none") firstShareOver = $"{share * 100f:0} % at the {Words(marker.StepPlace)}'s at {Time.realtimeSinceStartup - started:0.0} s";
        }
        string inside = FeetInsideTheRing(marker);
        if (inside.Length == 0 || marker.Opacity <= .35f) { feetRun = 0; return; }
        feetSamples++;
        if (++feetRun < 3) return;
        feetOver++;
        if (firstFeetOver == "none") firstFeetOver = $"{inside} inside the {Words(marker.StepPlace)}'s ring, drawn at {marker.Opacity:0.00}, at {Time.realtimeSinceStartup - started:0.0} s";
    }

    // The words the marker's rule counts (8 Nov 2026, Fix A2): the line, its leads left out ("Grace's coming.", "Nina's on the way.",
    // "The Officer is waiting too."); and when the line is the day's goal (Day 1's first card in full: TheGoal, the day's title, said
    // once), not the goal but the card's second line, its own leads left out ("Go behind the counter.").
    static string MarkerStepWords(string line, string card)
    {
        string source = line;
        if (Squeezed(line).Contains(TheGoal.Words))
        {
            string[] lines = (card ?? "").Split('\n');
            source = lines.Length >= 3 ? lines[lines.Length - 1] : "";
        }
        var kept = new System.Text.StringBuilder();
        foreach (string sentence in System.Text.RegularExpressions.Regex.Split(source, @"(?<=[.!?])\s+"))
        {
            string plain = Squeezed(sentence);
            if (plain.Length == 0 || IsLead(plain)) continue;
            if (kept.Length > 0) kept.Append(' ');
            kept.Append(sentence.Trim());
        }
        return kept.ToString();
    }

    // Who is coming, on the way or waiting: a lead beside a step, never the step itself.
    static bool IsLead(string plain) => plain.EndsWith("'s coming.") || plain.EndsWith(" on the way.") || plain.EndsWith(" on her way.")
                                        || plain.EndsWith(" waiting too.") || plain == "On hold.";

    // The Now line as read now: its settled line, or the full card's words.
    string LineNow() => guide == null ? "" : guide.NowText.Length > 0 ? guide.NowText : guide.CardText;

    // Its words alone, the tags dropped and the spaces squeezed (two lines compare by their words, not their pictures).
    static string Squeezed(string rich) => System.Text.RegularExpressions.Regex.Replace(RecapPhone.Plain(rich ?? ""), @"\s+", " ").Trim();

    // 8 Nov 2026 (Round 6): nothing drawn on the screen but the name of what E acts on (and the bars, the badges, the HUD): no ring
    // of any kind (BenchRing, the screen ring the old marks were drawn with, is read by name: Builder B may delete it with BenchGlow
    // this round, and then there is none to find), no mark canvas of the old guide's or the waiting jobs'.
    static bool NothingButTheName(out string drawn)
    {
        var found = new System.Collections.Generic.List<string>();
        Type ringType = Type.GetType("BenchRing");
        if (ringType != null)
            foreach (UnityEngine.Object o in FindObjectsByType(ringType, FindObjectsInactive.Exclude, FindObjectsSortMode.None))
                if (o is Behaviour ring && ring.isActiveAndEnabled && ring.gameObject.activeInHierarchy)
                    found.Add(ring.transform.parent != null ? ring.transform.parent.name + "/" + ring.name : ring.name);
        foreach (Canvas canvas in FindObjectsByType<Canvas>(FindObjectsInactive.Exclude))
            if (canvas != null && canvas.enabled && (canvas.name.Contains("Guide mark") || canvas.name.Contains("Waiting jobs") || canvas.name.Contains("Day 1's pin")))
                found.Add("canvas " + canvas.name);
        drawn = found.Count == 0 ? "nothing but the name" : string.Join(", ", found);
        return found.Count == 0;
    }

    // Grace's patience set low (the lab's hand): the impatience card, once; reassured, it goes.
    IEnumerator Impatience(CustomerBrain grace)
    {
        FieldInfo left = typeof(CustomerBrain).GetField("patienceLeft", Any);
        if (grace == null || left == null || left.FieldType != typeof(float) || !grace.ShowsPatience)
        {
            Note("Grace's patience couldn't be set here (she isn't waiting, or the field is gone): the impatience card isn't checked");
            yield break;
        }
        if (DayOneGuideUI.ReassuredOnce)
        {
            Note("someone was already reassured this session: the impatience card has done its job and doesn't show");
            yield break;
        }
        float was = (float)left.GetValue(grace);
        float fraction = grace.PatienceFraction;
        float max = fraction > .001f ? was / fraction : 0f;
        if (max <= 0f)
        {
            Note("Grace's patience is empty: the impatience card isn't checked");
            yield break;
        }
        left.SetValue(grace, max * .2f);
        // 8 Nov 2026 (Round 6 fix C3, SAID ONCE): with E on her ("E Reassure": run 2's case, her name was E's target's) the prompt says
        // it and the card steps aside with its words; with E on something else, the card says it.
        yield return Until(() => guide.ImpatienceShowing || guide.SteppedAside && guide.AsideText.Contains(DayOneGuideUI.ReassureWords("Grace")), 3f,
            "someone waiting on Ace gets frustrated (the sweat drop): one card says what to do, or the prompt on her does");
        if (lastWait)
        {
            bool reassureAside = !guide.ImpatienceShowing;
            string text = reassureAside ? guide.AsideText : guide.CardText;
            Check((reassureAside ? (interactor.CurrentPrompt ?? "") == "Reassure" : text.Contains(DayOneGuideUI.ImpatientTitle))
                  && text.Contains(DayOneGuideUI.ReassureWords("Grace")),
                $"...in the guide's words: \"{Plain(text)}\"{(reassureAside ? $" (aside: the prompt says \"{interactor.CurrentPrompt}\")" : "")}");
            yield return Seconds(.4f);
            // 8 Nov 2026 (Round 6): the card carries her name; nothing is pinned over her for it (the name over a head is E's target's
            // alone), no ring, and no floor marker (a person is never a place).
            Note($"...the name on the screen now: \"{(pins.FocusShowing ? pins.FocusText : "none")}\" (E's target's; the card no longer pins hers)");
            Check(NothingButTheName(out string drawnImpatient) && (FloorMarker.Instance == null || !FloorMarker.Instance.Showing),
                $"...nothing is drawn over her for it: no pin, no ring, no floor marker ({drawnImpatient})");
            // (a4) her sweat drop from above is Juice's overhead size, for its overhead life (fix 2, 2 Nov 2026: measured first, the
            // drop popped the moment her patience fell, at the card).
            yield return Badge(grace.transform, "Drop", "her sweat drop");
            yield return Photo1080("09-getting-impatient");
            yield return CloseOnHead("09b-patience-bar-close-impatient", grace.transform);
            // Furious (under 12 %): the burst, the mark he could not see at F0282 (a4).
            left.SetValue(grace, max * .11f);
            yield return Badge(grace.transform, "Burst", "her burst");
            yield return CloseOnHead("09d-the-burst-close", grace.transform);
            grace.Reassure();   // what E beside her does (CustomerInteractable)
            yield return Until(() => DayOneGuideUI.ReassuredOnce && !guide.ImpatienceShowing, 3f, "reassured: the card goes, and won't come back this session");
            // 8 Nov 2026 (Round 6 fix C3; the director's review of run 2, §6 and §7 item 2: "the 'reassured' badge, a white disc about
            // 60 px across with a green rim and a tick", by her head in 09c): reassured, nothing pops over her; her line says it.
            yield return Seconds(.7f);
            string overHer = Juice.ShowingOver(grace.transform, out _, out string badgeNow, out _, out _) ? badgeNow : "nothing";
            Check(overHer != "Tick", $"reassured, no tick disc pops up over her (over her now: \"{overHer}\")");
            yield return CloseOnHead("09e-reassured-no-tick", grace.transform);
        }
        if (grace != null) left.SetValue(grace, was);   // as she was, so the rest isn't about her leaving
    }

    // ---------- 2 Nov 2026 (D5): the badges, the words ----------

    // A badge over `who` from above (a4): the one named, at Juice's overhead size and life, once its spring has settled.
    IEnumerator Badge(Transform who, string icon, string what)
    {
        string seen = "";
        yield return Await(() => Juice.ShowingOver(who, out _, out seen, out _, out _) && seen == icon, 2f);
        if (!lastWait)
        {
            Check(false, $"{what} pops up over them from above (saw \"{seen}\")");
            yield break;
        }
        yield return Seconds(.7f);   // the spring settles by 0.6 s
        bool up = Juice.ShowingOver(who, out _, out seen, out float size, out float life);
        float sf = HudScale();   // 15 Nov 2026: Juice's canvas is not drawn at the UI size (the pins' is), so the screen's own scale
        Check(up && seen == icon && Mathf.Abs(size / sf - Juice.EmoteSizeOverhead) <= 2f,
            $"{what}, from above, is {(up ? size / sf : 0f):0} px at 1080p (the rule: {Juice.EmoteSizeOverhead:0}; it was 58)");
        Check(up && life >= Juice.EmoteLifeOverhead - .01f, $"...and stays {life:0.0} s (the rule: {Juice.EmoteLifeOverhead:0.0}; it was 1.5)");
    }


    // The Officer comes in on Day 1 for a coffee (the game's first drink), at his authored time: a quarter of the day since
    // 14 Oct (specs/days-1-3.md §4.1: ≈ 1:52 of a 420 s day; it was .35 of 180 s). The lab moves the clock just past his time
    // (read from today's story visits) if it isn't there yet and makes room (walk-ins sent home), then waits a while for him.
    IEnumerator TheOfficer(CustomerBrain grace, Transform till)
    {
        DayClock clock = DayClock.Instance;
        float due = Mathf.Clamp01(OfficerArrivesAt() + .01f);
        if (clock != null && clock.NormalizedDay < due)
        {
            PropertyInfo remaining = typeof(DayClock).GetProperty("TimeRemaining", BindingFlags.Instance | BindingFlags.Public);
            float length = (float)(typeof(DayClock).GetField("dayLengthSeconds", Any)?.GetValue(clock) ?? 0f);
            if (remaining != null && length > 0f)
            {
                remaining.GetSetMethod(true)?.Invoke(clock, new object[] { length * (1f - due) });
                Note($"the clock moved on to the Officer's time, {due:0.00} of the day ({ShopUI.FormatHour(clock.CurrentHour)})");
            }
        }
        foreach (CustomerBrain c in FindObjectsByType<CustomerBrain>(FindObjectsInactive.Exclude))
            if (c != null && c != grace && (c.Identity == null || c.Identity.Profile == null))
            {
                Note($"a walk-in ({c.CustomerName}) was sent home to make room");
                c.ForceRemove();
            }
        CustomerBrain officer = null;
        // Once he's on his way (from the street, about 45 s), one walk-in goes in at the café's door: they reach the counter
        // first, so E talks to them first (PlayerInteractor.QueueHead), and the card has to say so (playtest 4 run 2, the first
        // hour's #3: "Day 1 · The Officer" for 52 s while E talked to Tomas). The lab's hand keeps them waiting till he's there.
        yield return Await(() => (officer = FindRegular(OfficerStory.ProfileId)) != null, 60f);
        CustomerBrain sentIn = null;
        if (officer != null && CafeLabDirector.Instance != null)
        {
            var before = new System.Collections.Generic.HashSet<CustomerBrain>(FindObjectsByType<CustomerBrain>(FindObjectsInactive.Exclude));
            CafeLabDirector.Instance.SendCustomersNow(1);
            foreach (CustomerBrain c in FindObjectsByType<CustomerBrain>(FindObjectsInactive.Exclude))
                if (c != null && !before.Contains(c) && (c.Identity == null || c.Identity.Profile == null)) sentIn = c;
            Note(sentIn != null ? $"a walk-in ({sentIn.CustomerName}) went in at the café's door as the Officer set off from the street"
                                : "no walk-in could be sent in at the door: the card following E to someone else may not be checked");
        }
        FieldInfo patienceLeft = typeof(CustomerBrain).GetField("patienceLeft", Any), queueMax = typeof(CustomerBrain).GetField("queueMax", Any);
        yield return Await(() =>
        {
            if (sentIn != null && !sentIn.IsLeaving && patienceLeft != null && queueMax != null && patienceLeft.FieldType == typeof(float))
                patienceLeft.SetValue(sentIn, queueMax.GetValue(sentIn));   // the lab's hand: they wait as long as it takes
            return (officer = FindRegular(OfficerStory.ProfileId)) != null && officer.CanHearIntake;
        }, 90f);
        if (!lastWait || officer == null)
        {
            Note("the Officer didn't reach the counter within the check's time: his cards aren't checked this run");
            yield break;
        }
        PutAce(till.position, till.eulerAngles.y);
        yield return Frames(4);
        // E talks to whoever has waited longest at the counter, and the card follows E: whoever reached the counter before
        // him is heard first, so the card names them, and the Officer as waiting too.
        CustomerInteractable head = interactor.QueueHead();
        CustomerBrain ahead = head != null ? head.Brain : null;
        if (ahead != null && ahead != officer)
        {
            // 8 Nov 2026 (Round 6 fix C3, SAID ONCE): E talks to them, so the prompt says the step ("E Talk to Malcolm") and the card
            // steps aside with it (its "The Officer is waiting too." with it).
            yield return Until(() => guide.SteppedAside && guide.AsideText.Contains("Talk to " + ahead.CustomerName), 5f,
                $"{ahead.CustomerName} reached the counter before him, so E talks to {ahead.CustomerName} first: the prompt says it, and the card steps aside with the same step");
            Check(interactor.CurrentPrompt != null && interactor.CurrentPrompt.Contains(ahead.CustomerName) && !guide.CardShowing,
                $"...and the bottom line says it alone: \"{interactor.CurrentPrompt}\"");
            yield return Photo1080("10a-heard-first-the-card-agrees");
            Note($"{ahead.CustomerName} was sent home, to leave the Officer first in line");
            ahead.ForceRemove();
            yield return Frames(4);
        }
        else Note("nobody reached the counter before the Officer this run: the card following E to someone else isn't checked");
        string talk = DayOneGuideUI.TalkWords("the Officer", false, true);
        // 8 Nov 2026 (Round 6 fix C3, SAID ONCE): E talks to him at the till, so the prompt says the step ("E Talk to the Officer") and
        // his card steps aside with it; the card follows him.
        yield return Until(() => guide.SteppedAside && guide.AsideText.Contains(talk) && guide.GuidedCustomer == officer, 5f,
            $"the Officer at the counter: his own step, said once, by the prompt (\"{talk}\" aside)");
        // 16 Nov 2026 (round 1, hole A3: the prompt read "Talk to Officer" under the card's "Talk to the Officer."): the prompt that
        // says his step says it in the card's words, as every prompt names a person (DayOneGuideUI.Called).
        Check((interactor.CurrentPrompt ?? "") == "Talk to the " + officer.CustomerName,
            $"...and the prompt says it in the card's words, \"Talk to the {officer.CustomerName}\": \"{interactor.CurrentPrompt}\"");
        // 7 Nov 2026 (run 4 on his Mac): the name fades in over an eighth of a second (UiPins.FadeRate), so four frames left it at the
        // edge of "showing"; waited for, up to a second.
        yield return Until(() => pins.FocusShowing && pins.FocusText == officer.CustomerName, 1f, "his name is pinned over him");
        yield return Photo1080("10-the-officer-at-the-counter");

        conversation.Begin(officer);
        yield return Frames(2);
        conversation.Advance();
        yield return Until(() => conversation.RepliesShowing, 10f, "his order, then Ace's replies");
        if (!lastWait) yield break;
        TheirPicture(officer, "the Officer");   // 16 Nov 2026 (round 1; hole 7): his own picture in the disc, as on his ticket
        int take = conversation.Replies.ToList().FindIndex(r => r.Kind == ReplyKind.Accept);
        if (take < 0) { Check(false, $"a reply takes his order ({string.Join(" | ", conversation.ReplyTexts)})"); yield break; }
        conversation.ChooseReply(take);
        yield return SameFaceOnTheTicket(officer, "the Officer");
        for (int i = 0; i < 8 && conversation.InConversation; i++)
        {
            conversation.Advance();
            yield return Seconds(.4f);
        }
        yield return Until(() => !conversation.InConversation, 12f, "...taken, and the conversation closes");
        // 8 Nov 2026 (Round 6): Day 1's fourth moment: the marker at the machine's stand, and while it points the line is the goal
        // with his drink's cup, "Make the coffee." (never "✕ Use the drinks machine." / "Go to the drinks machine.").
        string make = DayOneGuideUI.MakeWords(officer.WantedDrinkName);
        yield return Until(() => guide.CardText.Contains(make), 5f, $"the card: the goal with his drink's picture (\"{make}\")");
        Check(guide.PlaceKind == FloorMarker.Place.Machine, $"the Now line's place is the drinks machine ({guide.PlaceKind})");
        Check(guide.MarkerWords && !guide.CardText.Contains(ControlHints.Interact) && !guide.CardText.Contains("drinks machine"),
            $"...the marker's form: a picture and at most four words, no button, not \"Go to the drinks machine.\" (\"{Plain(LineNow())}\")");
        if (PadInput.IconsAvailable)
            Check(guide.NowChip == JobTicket.DrinkIconName(officer.WantedDrink), $"...wearing his drink's cup (\"{guide.NowChip}\")");
        StationInteractable drinks = interactor.DrinksStation;
        if (drinks != null && drinks.StandPoint != null)
            yield return MarkerAt("his coffee: the drinks machine", FloorMarker.Place.Machine, drinks.StandPoint.position, "04a-machine-overhead", "04b-machine-first-person");
        yield return Photo1080("11-his-coffee-the-drinks-machine");

        if (drinks == null || drinks.StandPoint == null) { Note("the drinks machine has no stand point here"); yield break; }
        yield return Arrives("the machine", FloorMarker.Place.Machine, drinks.StandPoint.position);
        PutAce(drinks.StandPoint.position, drinks.StandPoint.eulerAngles.y);
        yield return Frames(4);
        interactor.EnterStation(drinks);
        yield return Seconds(1.6f);
        // 8 Nov 2026 (Round 6 fix C3, SAID ONCE): in its close-up the machine's own line stands in the prompt's place; while it is on the
        // stack, or on nothing of the machine's (it says "Look at the cup stack to take a cup" then), the card steps aside with its step.
        string takeACup = "Take a cup from the stack";
        bool cupAside = guide.SteppedAside && guide.AsideText.Contains(takeACup);
        BeverageStation machineHere = FindAnyObjectByType<BeverageStation>();
        Check(interactor.IsAtBeverageStation && (guide.CardText.Contains(takeACup) || cupAside),
            $"in its close-up the step is to take a cup: \"{Plain(cupAside ? guide.AsideText : guide.CardText)}\"{(cupAside ? $" (aside: the machine's line says \"{Plain(machineHere != null ? machineHere.ActionText : "")}\")" : "")}");
        Check(FloorMarker.Instance == null || !FloorMarker.Instance.Showing, "no floor marker in the machine's close-up (the machine has its own light)");
        // Still his coffee: the card follows the order Ace just took (playtest 4 run 2, the first hour's #3: at the machine it
        // turned to "Day 1 · Grace" and her latte, which was on order too).
        bool latteOwed = grace != null && !grace.IsLeaving && grace.HasDrinkOrder;
        Check(guide.GuidedCustomer == officer && !guide.CardText.Contains("Day 1 · Grace") && !guide.CardText.Contains("Latte"),
            $"...his coffee's, not Grace's latte{(latteOwed ? " (her latte is on order too)" : " (her latte isn't on order this run)")}: the card follows the Officer");
        yield return Photo1080("12-at-the-drinks-machine");
        // 6 Nov 2026 (Round 3, Builder D's N1 a): a cup in hand, the selection starts where Ace looks, not on his drink.
        yield return HisDrinksCap(officer);
        interactor.ExitStation();
        yield return Seconds(1f);
    }

    // 6 Nov 2026 (Round 3, Builder D's N1 a: "I can only grab whatever she ordered. I would want there to be more freedom"). With an
    // empty cup in hand at the machine the Now line names the goal, never the button ("Pour Coffee for the Officer.", his drink's
    // picture before it: the machine's own line says "✕ Pour <whatever is selected>"). 8 Nov 2026: the ring that sat on his drink's
    // cap is gone with every ring; nothing is drawn over the close-up but the machine's own light.
    IEnumerator HisDrinksCap(CustomerBrain who)
    {
        BeverageCupSupply stack = FindObjectsByType<BeverageCupSupply>(FindObjectsInactive.Exclude).FirstOrDefault(supply => supply != null && !supply.discard && supply.IsAvailable);
        if (who == null || stack == null || carry == null || !carry.HasSpace)
        {
            Note("no cup could be taken here (no stack offering one, or no hand free): his drink's cap isn't checked");
            yield break;
        }
        stack.Interact(interactor);
        yield return Until(() => carry.Carried is DrinkJob cup && cup.IsEmpty, 3f, "a cup from the stack (as ✕ on it does)");
        if (!lastWait) yield break;
        // 8 Nov 2026 (Round 6 fix C3, SAID ONCE; the director's review of run 2, §7 item 7: "'Pour Coffee for the Officer.' and 'E Pour
        // Espresso' (12b-a-cup-in-hand), which also disagree"): the machine's line names the nozzle chosen. While that is another
        // drink's, the Now line names his drink's button ("Look at the Coffee button."; a pad: "Aim at"); once it is his, the machine's
        // line says "Pour Coffee" and the Now line steps aside. Never two drinks, never the pour said twice.
        string pour = DayOneGuideUI.PourWords(who.WantedDrinkName, DayOneGuideUI.Called(who));
        string toHisButton = $"{(PadInput.UsingPad ? "Aim" : "Look")} at the {who.WantedDrinkName} button.";
        yield return Until(() => guide.SteppedAside || guide.CardText.Contains(toHisButton) || guide.CardText.Contains(pour), 4f,
            "a cup in hand, the Now line and the machine's line agree");
        BeverageStation pourMachine = FindAnyObjectByType<BeverageStation>();
        string machineSays = pourMachine != null ? Plain(pourMachine.ActionText) : "";
        string nowSays = guide.CardShowing ? Plain(LineNow()) : "";
        bool chosenHis = machineSays.Contains("Pour " + who.WantedDrinkName);
        bool chosenOther = !chosenHis && machineSays.Contains("Pour ") && !machineSays.Contains("Pouring");
        Check(chosenHis ? guide.SteppedAside && nowSays.Length == 0
              : chosenOther ? nowSays.Contains(Plain(toHisButton)) && !nowSays.Contains(Plain(pour))
              : !nowSays.Contains("Pour ") || nowSays.Contains(who.WantedDrinkName),
            $"...said once, and never two drinks: the machine's line \"{machineSays}\", the Now line \"{(nowSays.Length > 0 ? nowSays : "(aside) " + Plain(guide.AsideText))}\"");
        Check(!guide.CardText.Contains("Place the cup under") && !WordBudget.Over(toHisButton, WordBudget.DayNowLine)
              && (!PadInput.IconsAvailable || !guide.CardShowing || guide.NowChip == JobTicket.DrinkIconName(who.WantedDrink)),
            $"...in at most {WordBudget.DayNowLine} words with his drink's picture (\"{guide.NowChip}\"), never \"✕ Place the cup under ...\" beside the machine's own \"✕ Pour ...\"");
        Check(NothingButTheName(out string drawnOverTheMachine) && (FloorMarker.Instance == null || !FloorMarker.Instance.Showing),
            $"...and nothing of the guide's is drawn over the close-up: no ring on his drink's cap, no floor marker ({drawnOverTheMachine})");
        yield return Photo1080("12b-a-cup-in-hand-no-ring");
        // The cup goes (the lab's hand), so the rest isn't about it.
        DrinkJob taken = carry.Carried as DrinkJob;
        carry.Consume();
        if (taken != null && taken.gameObject != null && !carry.Contains(taken)) Destroy(taken.gameObject);
        yield return Seconds(.4f);
    }

    protected override void Restore()
    {
        if (movement != null) movement.ScriptedInput = null;
        if (interactor != null && interactor.IsAtStation) interactor.ExitStation();
        if (inspector != null && inspector.IsHoldingItem) inspector.CancelInspection();
        if (conversation != null && conversation.InConversation) conversation.End();
        setPad?.Invoke(null, new object[] { padWas });
#if UNITY_EDITOR
        // Play mode ends by itself once the report is written (the editor's next update, after this frame's Finish).
        UnityEditor.EditorApplication.delayCall += () => UnityEditor.EditorApplication.isPlaying = false;
#endif
    }

    // ---------- the words match the hands (1 Nov 2026; verify q7) ----------

    // "Hands full. Set the item down or return your cup." showed with ONE cup in one hand (30:57-31:05: it sent him to the back
    // counter and back, 8.5 s, while "Pick up" worked all along: the line read IsCarrying, the pickup reads HasSpace). With her
    // camera on the intake tray: one cup in hand, the card still says to pick it up; two cups, "Hands full"; the cups go after.
    IEnumerator HandsFullOnlyWithNoFreeHand(JobBase camera)
    {
        GameObject cupPrefab = null;
        foreach (BeverageCupSupply supply in FindObjectsByType<BeverageCupSupply>(FindObjectsInactive.Exclude))
            if (supply != null && !supply.discard && supply.cupPrefab != null) { cupPrefab = supply.cupPrefab; break; }
        if (cupPrefab == null || carry == null || carry.Count != 0)
        {
            Note($"no cup to hand Ace (prefab {(cupPrefab != null ? cupPrefab.name : "none")}, {carry?.Count} in hand): \"Hands full\" with one cup isn't checked");
            yield break;
        }
        DrinkJob one = Instantiate(cupPrefab).GetComponent<DrinkJob>();
        if (one == null || !carry.TryPickUp(one))
        {
            if (one != null) Destroy(one.gameObject);
            Note("Ace couldn't take a cup: \"Hands full\" with one cup isn't checked");
            yield break;
        }
        yield return Seconds(.5f);   // the line is read again at once when the hands change, then every 0.15 s
        string oneCup = guide.CardText;
        Check(carry.Count == 1 && carry.HasSpace && oneCup.Contains("Pick up Grace's") && !oneCup.Contains("Hands full"),
            $"one cup in one hand, her camera on the tray: the card still says to pick it up, not \"Hands full\": \"{Plain(oneCup)}\"");
        // 8 Nov 2026 (Fix A4): "Hands full" names no place, so the tray's marker goes; its step's return after it is not a coming-out.
        int outBefore = FloorMarker.CameOutAt(FloorMarker.Place.Tray), backBefore = FloorMarker.ReturnsAt(FloorMarker.Place.Tray);
        DrinkJob two = Instantiate(cupPrefab).GetComponent<DrinkJob>();
        bool both = two != null && carry.TryPickUp(two);
        yield return Seconds(.5f);
        string twoCups = guide.CardText;
        Check(both && !carry.HasSpace && twoCups.Contains(DayOneGuideUI.HandsFullWords),
            $"two cups, no hand free: \"{Plain(twoCups)}\"");
        yield return Photo1080("05c-hands-full-only-with-no-free-hand");
        // The cups go (consumed from the hands, as the return tray would).
        for (int i = 0; i < 2 && carry.Count > 0; i++) carry.Consume();
        if (two != null && two.gameObject != null && !carry.Contains(two)) Destroy(two.gameObject);
        yield return Seconds(.4f);
        Check(carry.Count == 0 && guide.CardText.Contains("Pick up Grace's"), $"hands empty again: \"{Plain(guide.CardText)}\"");
        // 8 Nov 2026 (Fix A4, run 3's "the intake tray 2"): the tray's marker is back for the same step, not out a second time.
        FloorMarker backAgain = FloorMarker.Instance;
        int outNow = FloorMarker.CameOutAt(FloorMarker.Place.Tray), backNow = FloorMarker.ReturnsAt(FloorMarker.Place.Tray);
        Check(backAgain != null && backAgain.StepPlace == FloorMarker.Place.Tray && outNow == outBefore && backNow == backBefore + 1,
            $"...and the tray's marker is back for the same step, not a second coming-out (came out {outNow}, was {outBefore}; back {backNow - backBefore} time(s); at the {(backAgain != null ? backAgain.StepPlace.ToString() : "nothing")})");
    }

    // ---------- "Let me focus" takes a hold (1 Nov 2026; verify q1) ----------

    // An accidental ✕ on "Let me focus" at 03:47 of Day 1, while he carried her camera and mashed ✕ for "Set down", silenced
    // Grace's stories into Day 2's "You need quiet". Now the prompt reads "Hold to ask Grace for quiet", a tap takes nothing, and
    // a hold of ✕ (FocusHoldSeconds) fills a ring beside her head and takes it. Her story run is told to have spoken a line (the
    // lab's hand, through the run the game uses), so the prompt can come up; the pad's press leaves the keyboard's words in place.
    IEnumerator FocusTakesAHold(CustomerBrain grace)
    {
        if (grace == null || grace.IsLeaving || !grace.ShowsPatience) { Note("Grace isn't waiting: the hold for quiet isn't checked"); yield break; }
        CustomerStoryteller story = grace.GetComponent<CustomerStoryteller>();
        FieldInfo runField = typeof(CustomerStoryteller).GetField("run", Any);
        StorytellerRun run = story != null && runField != null ? runField.GetValue(story) as StorytellerRun : null;
        if (run == null) { Note("Grace has no story run here: the hold for quiet isn't checked"); yield break; }
        if (run.LinesSpoken == 0)
        {
            run.Tick(1000f, true);   // her first line falls due...
            run.MarkSpoken();        // ...and counts as told (the lab's hand; the bubble isn't needed for the prompt)
        }
        yield return Frames(2);
        if (!grace.CanRequestFocus)
        {
            Note($"Grace can't be asked for quiet here (lines spoken {run.LinesSpoken}, quiet {run.Quiet}, can tell a story {grace.CanTellStory}): the hold isn't checked");
            yield break;
        }
        // Beside her, with nothing in hand (her camera is on the bench), from above: E is hers. A seated guest has a table in
        // front and a chair behind, so the first of four sides from which E lands on her is the spot.
        CustomerInteractable her = grace.GetComponent<CustomerInteractable>();
        bool on = false;
        foreach (Vector3 side in new[] { grace.transform.forward, -grace.transform.right, grace.transform.right, -grace.transform.forward })
        {
            Vector3 spot = grace.transform.position + side * 1.1f;
            PutAce(spot, Quaternion.LookRotation(-side).eulerAngles.y);
            yield return Seconds(.3f);
            on = interactor.Focused == her;
            if (on) break;
        }
        string prompt = interactor.CurrentPrompt ?? "";
        Check(on && prompt == CustomerInteractable.FocusWords("Grace") && her != null && her.NeedsHold,
            $"beside Grace with a story told, the prompt says it takes a hold: \"{prompt}\" (it read \"Let me focus\", and a tap took it)");
        if (!on) { Note($"E isn't on Grace from here (on \"{(interactor.Focused != null ? interactor.Focused.name : "nothing")}\"): the hold isn't checked"); yield break; }
        PlugInPad("Day 1 guide check pad");
        yield return Frames(2);
        // A tap: nothing.
        yield return PadPress(GamepadButton.South);
        yield return Frames(3);
        Check(grace.CanRequestFocus && !run.Quiet, "a tap on it takes nothing: her stories go on");
        // A hold: the ring fills round the prompt's own button at the bottom (8 Nov 2026, Round 6 fix C2; run 1 drew it beside her head:
        // "a ring on a person is the first thing on his 7 Nov list"), then it takes, once.
        PadHold(new GamepadState().WithButton(GamepadButton.South));
        yield return Seconds(PlayerInteractor.FocusHoldSeconds * .5f);
        float midway = interactor.HoldProgress, ring = HoldRing.Fill;
        Check(midway > .2f && midway < .9f && ring > .2f && HoldRing.For == grace.transform && HoldRing.Who == null,
            $"halfway through the hold the ring round the prompt's button is filling, nothing beside her ({ring:P0}; the hold at {midway:P0})");
        Rect button = HoldRing.Glyph, ringRect = HoldRing.OnScreen;
        Check(HoldRing.OnThePrompt && button.width > 0f && ringRect.Contains(button.center) && button.yMax <= Screen.height * .3f,
            $"...round the button at the bottom of the screen (the button {button.xMin:0}-{button.xMax:0} x {button.yMin:0}-{button.yMax:0}, the ring {ringRect.width:0} px)");
        yield return Photo1080("09c-hold-to-ask-for-quiet");
        yield return Until(() => !grace.CanRequestFocus && run.Quiet, PlayerInteractor.FocusHoldSeconds + 1f, "held long enough, the request goes through: she goes quiet");
        PadRelease();
        yield return Frames(3);
        Check(HoldRing.Fill <= 0f, "the ring is gone");
        string after = interactor.CurrentPrompt ?? "";
        Check(!after.Contains("quiet"), $"the hold's words are gone with it: \"{after}\"");
        setPad?.Invoke(null, new object[] { false });   // the pad's press switched the words; the check keeps the keyboard's
    }

    // ---------- 8 Nov 2026 (Round 6): the floor marker at Day 1's four moments ----------
    //
    // His words (7 Nov): "all i wanted was that gta highlight where if a player dropped an item, the player knows where on the floor
    // they must be on ... only in the tutorial aspect of the game ... everything i say must LOOK exceptional on both first person and
    // isometric". The marker (FloorMarker) is for where Ace stands to use the place the Now line names, drawn (since Fix A3) a little
    // back from it on floor the roof sees; it is checked from above and in first person (the view turned onto it), on its spot, at
    // its size, and in the photo's pixels (the rim's colour inside its projected ellipse against the target's, the glow inside it,
    // the column above it, each gone with its part undrawn for one frame); it goes as Ace arrives on it, with its one sound, or as
    // its step is done wherever he stands, silently, and never comes back for that place.

    /// <summary>At 1080p, at least this many pixels of the rim's gold inside the marker's projected ellipse (the brief's bar).</summary>
    public const int MarkerRimPixels = 12;

    /// <summary>
    /// 8 Nov 2026 (Fix A3, the coordinator's follow-up): each place's ring from the roof as the model has it: the column's foot across
    /// at 1080p from the home pose at the place's roof scale (/root/r6g/reports/A3-model/scale.py, the front counter as its one
    /// renderer at 1.095 m, cafe_bar.py's "one piece"), and how far the photo may be from it. The till 1.05x; the rest 1x (the tray
    /// reach-limited; the machine 1.15x and 46.5 px only were the counter's lowered section its own renderer).
    /// </summary>
    static float RoofModelPx(FloorMarker.Place place) => place switch
    {
        FloorMarker.Place.Counter => 42.4f,
        FloorMarker.Place.Tray => 40.8f,
        FloorMarker.Place.Bench => 40.4f,
        FloorMarker.Place.Machine => 40.4f,
        FloorMarker.Place.BackShelf => 40.4f,
        FloorMarker.Place.ThriftShelf => 40.5f,
        _ => 40.4f,
    };
    public const float RoofPxTolerance = .15f;
    /// <summary>The roof scale the model's sizes (RoofModelPx) were worked out at, by place: the till 1.05x, the rest 1x.</summary>
    static float RoofModelScale(FloorMarker.Place place) => place == FloorMarker.Place.Counter ? 1.05f : 1f;
    /// <summary>How far a place's own roof scale in this scene may be from the model's and still be the model's ring (1.2: the
    /// drinks machine's 1.15x against the model's 1x).</summary>
    const float RoofScaleDrift = 1.2f;
    /// <summary>And at least this many pixels of the column that change when the marker is undrawn (a faint column: a low bar).</summary>
    public const int MarkerColumnPixels = 24;

    Vector3 awayFromTheCounter;   // the customers' side, a step back from the counter (2b)
    bool labHoldsTheMarker;        // EveryPlace has the marker in hand: the grammar watch leaves it be

    // Day 1's first moment: Ace off the staff's side, "Go behind the counter." with the marker at the till's stand; on it, it pops
    // out with its one sound and the counter is taught.
    IEnumerator TheCounterMarker(Transform till)
    {
        CounterQueue queue = FindAnyObjectByType<CounterQueue>();
        Transform slot = queue != null && queue.SlotCount > 0 ? queue.SlotPoint(0) : null;
        if (slot == null || till == null) { Note("no queue slot or till here: the counter's marker isn't checked"); yield break; }
        Vector3 back = slot.forward;
        back.y = 0f;
        if (back.sqrMagnitude < 1e-4f) back = Vector3.back;
        back.Normalize();
        awayFromTheCounter = slot.position - back * 1.6f;
        FloorMarker marker = FloorMarker.Instance;
        int pops = marker != null ? marker.Pops : 0;
        PutAce(awayFromTheCounter, YawTo(awayFromTheCounter, till.position));
        yield return Until(() => guide.PlaceKind == FloorMarker.Place.Counter, 4f, "off the staff's side, the Now line's place is the counter");
        if (!lastWait) { PutAce(till.position, till.eulerAngles.y); yield break; }
        Check(guide.CardText.Contains("Go behind the counter"), $"...in its words: \"{Plain(guide.CardText)}\" (four words, no button: the marker's form already)");
        yield return MarkerAt("\"Go behind the counter.\": the till's stand", FloorMarker.Place.Counter, till.position, "01a-counter-overhead", "01b-counter-first-person");
        marker = FloorMarker.Instance;
        Check(marker != null && marker.Pops == pops + 1, $"...it came out once, silently ({(marker != null ? marker.Pops - pops : 0)} time(s))");
        yield return Arrives("the counter", FloorMarker.Place.Counter, till.position);
        PutAce(till.position, till.eulerAngles.y);
        yield return Seconds(.4f);
    }

    // ---------- 16 Nov 2026 (the ledger's hole 9): the café's Day 1 after the cart ----------
    //
    // The lead's call: "What the cart taught counts as taught. What is new in the café is a room ... The counter's floor marker does
    // not come out on the café's Day 1 ... The first-repair card and the 'what's left' flash do not show again if the cart's first
    // repair was done. The bench's ordinary help (the outline on the tool to use, Help) stays, as on any day."

    int counterNamed;   // samples in which the drawn line named the counter (WatchTheGrammar)

    // The save this Day 1 booted from, as the café reads it (Spine.CartTaught: SaveManager restored the quests' record before any
    // Start). After the cart: the cart's quest done and what it handed over there, so the till and the first repair count as taught.
    // Started at the café: nothing handed over on a cart, so nothing was taught there.
    void TheRecord()
    {
        int drinks = Quests.Counter(Quests.CountCartDrinks), repairs = Quests.Counter(Quests.CountCartRepairs);
        bool till = Spine.CartTaught(Spine.CartLesson.TheTill), firstRepair = Spine.CartTaught(Spine.CartLesson.TheFirstRepair);
        bool teaching = Spine.FirstRepair(DayClock.Instance), counter = FloorMarker.Taught(FloorMarker.Place.Counter);
        if (afterTheCart)
            Check(Spine.InCafe && SaveManager.Instance != null && SaveManager.Instance.HasSave && Quests.Done(Quests.CartKeys) && Quests.CartMornings >= 1
                  && drinks > 0 && repairs > 0 && till && firstRepair && !teaching && counter,
                $"the café's Day 1 after the cart, from its checkpoint: the cart's quest done on record ({Quests.CartMornings} morning), {drinks} coffee(s) and " +
                $"{repairs} repair(s) handed over there, so the till and the first repair count as taught (the counter {(counter ? "taught" : "NOT taught")}; " +
                $"the first repair's teaching {(teaching ? "ON" : "off")})");
        else
            Check(drinks == 0 && repairs == 0 && !till && !firstRepair && teaching,
                $"a café that never saw the cart: nothing handed over there on record ({drinks}, {repairs}), so its Day 1 teaches it all " +
                $"(the first repair's teaching {(teaching ? "on" : "OFF")})");
    }

    // The customers' side, a step back from the counter's first place in the queue: the spot TheCounterMarker puts Ace on, kept as
    // awayFromTheCounter for the steps after it (OnceEver, AwayFrom). Zero without a queue.
    Vector3 TheCustomersSide()
    {
        CounterQueue queue = FindAnyObjectByType<CounterQueue>();
        Transform slot = queue != null && queue.SlotCount > 0 ? queue.SlotPoint(0) : null;
        if (slot == null) return Vector3.zero;
        Vector3 back = slot.forward;
        back.y = 0f;
        if (back.sqrMagnitude < 1e-4f) back = Vector3.back;
        back.Normalize();
        awayFromTheCounter = slot.position - back * 1.6f;
        return awayFromTheCounter;
    }

    // Off the staff's side with Grace waiting at the till and the aisle behind the counter in sight past her: back from the queue's
    // first place and to one side, on walkable floor, not behind the counter (the line names the counter only off it). The first
    // card's spot when there is none.
    Vector3 BesideTheQueue()
    {
        Vector3 fallback = awayFromTheCounter != Vector3.zero ? awayFromTheCounter : TheCustomersSide();
        CounterQueue queue = FindAnyObjectByType<CounterQueue>();
        Transform slot = queue != null && queue.SlotCount > 0 ? queue.SlotPoint(0) : null;
        if (slot == null) return fallback;
        Vector3 toCounter = slot.forward;
        toCounter.y = 0f;
        if (toCounter.sqrMagnitude < 1e-4f) return fallback;
        toCounter.Normalize();
        Vector3 side = Vector3.Cross(Vector3.up, toCounter);
        foreach (float across in new[] { 1.3f, -1.3f, 1.8f, -1.8f })
        {
            Vector3 at = slot.position - toCounter * 1.8f + side * across;
            if (!NavMesh.SamplePosition(at, out NavMeshHit hit, .3f, NavMesh.AllAreas)) continue;
            Vector3 on = new Vector3(hit.position.x, slot.position.y, hit.position.z);
            if (!interactor.IsBehindCounter(on)) return on;
        }
        return fallback;
    }

    // After the cart, Ace off the staff's side at `off`: the line names the counter in its own words ("Go behind the counter.") and
    // the counter's marker does not come out, from above or in first person (the view on where it would stand, and on `inView` at the
    // till when she is there); a photo of each view. Then back to the till.
    IEnumerator NoMarkerAtTheCounter(string when, Vector3 off, Transform till, string overheadPhoto, string firstPersonPhoto, CustomerBrain inView)
    {
        if (off == Vector3.zero || till == null)
        {
            Check(false, $"{when}: there is floor off the staff's side to stand on (no queue or till here: the counter isn't looked at)");
            yield break;
        }
        int outBefore = FloorMarker.CameOutAt(FloorMarker.Place.Counter);
        PutAce(off, YawTo(off, till.position));
        yield return Until(() => guide.PlaceKind == FloorMarker.Place.Counter, 4f, $"{when}: off the staff's side, the Now line's place is the counter");
        if (!lastWait) { PutAce(till.position, till.eulerAngles.y); yield break; }
        // Long enough for the marker to have come out, had it been going to (it pops in over FloorMarker.PopSeconds; the line is
        // read every 0.15 s), and for the overhead view to settle on where Ace now stands.
        yield return Seconds(1f);
        FloorMarker marker = FloorMarker.Instance;
        bool none = marker == null || !marker.Showing;
        int came = FloorMarker.CameOutAt(FloorMarker.Place.Counter) - outBefore;
        Check(none && came == 0 && FloorMarker.Taught(FloorMarker.Place.Counter) && !guide.MarkerWords && guide.CardText.Contains("Go behind the counter"),
            $"{when}: the line names the counter in its own words (\"{Plain(guide.CardText)}\") and the counter's marker does not come out " +
            $"({came} times; drawn now: {(none ? "nothing" : "the " + Words(marker.StepPlace) + "'s")}): the cart's one marker taught where to stand");
        Check(NothingButTheName(out string drawn), $"{when}: nothing else is drawn on the screen: no ring, no pin, no disc ({drawn})");
        yield return Photo1080(overheadPhoto);
        view.SetFirstPerson(true);
        yield return Seconds(1.6f);
        Vector3 where = FloorMarker.WhereItStands(FloorMarker.Place.Counter, till.position);
        if (inView != null) LookAtPoint(Vector3.Lerp(Barks.HeadPointOf(inView.transform), where, .5f));
        else AimAt(where);
        yield return Seconds(.6f);
        marker = FloorMarker.Instance;
        Check((marker == null || !marker.Showing) && FloorMarker.CameOutAt(FloorMarker.Place.Counter) == outBefore && guide.PlaceKind == FloorMarker.Place.Counter,
            $"{when}, first person, the view on where it would stand ({where.x:0.00}, {where.z:0.00}): no marker there either, the line still naming the counter");
        if (inView != null && Camera.main != null)
        {
            Vector3 head = Camera.main.WorldToScreenPoint(Barks.HeadPointOf(inView.transform));
            Check(head.z > 0f && head.x > 0f && head.x < Screen.width && head.y > 0f && head.y < Screen.height,
                $"...{inView.CustomerName} is in the frame, waiting at the till (her head at {head.x:0}, {head.y:0} of {Screen.width} x {Screen.height})");
        }
        yield return Photo1080(firstPersonPhoto);
        view.SetFirstPerson(false);
        yield return Seconds(1.6f);
        PutAce(till.position, till.eulerAngles.y);
        yield return Seconds(.4f);
    }

    // After the cart, the close-up on Grace's camera: no first repair's box; in its corner the bench's one hint, "Help", alone (the
    // zoom's words were the cart's first repair's to say: BenchCards.ZoomTipRule); and the outline on the step's tool, as on any day.
    IEnumerator NoFirstRepairCard()
    {
        yield return Await(() => BenchCards.HintShowing, 2f);
        string hint = BenchCards.HintText;
        // The zoom's reminder is for the first BenchCards.ZoomTipCloseUps close-ups since the scene loaded: this one is among them, so
        // its words missing here is the cart's doing, not the count's.
        int opened = inspector.CloseUpsOpened;
        Check(!BenchCards.ControlsShowing && BenchCards.HintShowing && Plain(hint) == Plain(BenchCards.HintWords()) && !BenchCards.ZoomTipShowing
              && opened <= BenchCards.ZoomTipCloseUps,
            $"after the cart the first repair's card does not show again: in its corner \"{Plain(hint)}\" alone, one line (no box, and no zoom's words on " +
            $"close-up {opened} since the scene loaded, where a game loaded would have them: the cart's first repair had them)");
        GameObject outlined = BenchGlow.Outlined;
        Check(BenchGlow.Count == 1 && outlined != null,
            $"...and the bench's own help stays, as on any day: the outline on {(outlined != null ? outlined.name : "nothing")}{(BenchGlow.GlowingTool != null ? " (the step's tool, in its stand)" : "")}");
    }

    // Stuck on her camera past the bench's own pulse (BenchCards.StuckPulseAfter on the card's own clock, no progress), "what's
    // left" fires by itself once on the game's first repair (T17: started at the café, Grace's camera is it) and never on a repair
    // after the cart's (the cart's was the first). Her patience is held where it was meanwhile (the lab's hand: the wait is the
    // lab's, not hers). After the cart, a press on Help still lights what's left and names the zoom, as on any day.
    IEnumerator StuckOnTheFirstRepair(CustomerBrain grace)
    {
        if (inspector == null || !inspector.IsHoldingItem) { Check(false, "the close-up on her camera is up to be stuck in"); yield break; }
        FieldInfo left = typeof(CustomerBrain).GetField("patienceLeft", Any);
        bool hold = grace != null && left != null && left.FieldType == typeof(float);
        float herPatience = hold ? (float)left.GetValue(grace) : 0f;
        int flashes = BenchWork.Flashes;
        float stuckFor = BenchCards.StuckPulseAfter + .5f;
        yield return Until(() =>
        {
            if (hold && grace != null && !grace.IsLeaving) left.SetValue(grace, herPatience);
            return BenchCards.StuckFor >= stuckFor;
        }, stuckFor + 4f, $"stuck on her camera, no progress for {stuckFor:0.0} s by the bench card's own clock (its pulse at {BenchCards.StuckPulseAfter:0} s)");
        int byItself = BenchWork.Flashes - flashes;
        Check(lastWait && byItself == (afterTheCart ? 0 : 1) && BenchCards.StuckFor < BenchCards.StuckControlsAfter,
            afterTheCart ? $"...after the cart \"what's left\" fires by itself {byItself} times: the first repair's flash doesn't show again (the cart's first repair had it)"
                         : $"...started at the café \"what's left\" fires by itself {byItself} time(s) on the game's first repair (T17: once)");
        if (!afterTheCart) yield break;
        PlugInPad("Day 1 guide check pad");
        yield return Frames(2);
        int before = BenchWork.Flashes;
        yield return PadPress(GamepadButton.Select);
        yield return Seconds(.5f);
        Check(BenchWork.Flashes == before + 1 && BenchCards.ZoomTipShowing && !BenchCards.ControlsShowing,
            $"...and a press on {BenchCards.HelpName} still lights what's left ({BenchWork.Flashes - before} flash) and names the zoom, as on any day (\"{Plain(BenchCards.HintText)}\")");
        yield return Photo1080("08b-help-pressed");
        setPad?.Invoke(null, new object[] { false });   // the pad's press switched the words; the check keeps the keyboard's
    }

    // Every frame drawn, the first repair's card (the short box over a close-up, neither held open nor the 20 s stuck box nor the
    // finished line): which jobs it showed for. Started at the café, Grace's camera (the game's first repair); after the cart, none.
    readonly HashSet<JobBase> cardFor = new HashSet<JobBase>();
    int cardFrames;

    IEnumerator WatchTheFirstRepairCard()
    {
        var drawn = new WaitForEndOfFrame();
        while (this != null && isActiveAndEnabled)
        {
            yield return drawn;
            JobBase on = inspector != null ? inspector.FocusedItem : null;
            if (on == null || !BenchCards.ControlsShowing || BenchCards.ControlsHeld || BenchCards.FinishedShowing
                || BenchCards.StuckFor >= BenchCards.StuckControlsAfter) continue;
            cardFrames++;
            cardFor.Add(on);
        }
    }

    // The marker at `place`, for the stand point `floor` (where Ace stands to use it): on the floor where the line puts it (since Fix
    // A3 stood back onto floor the roof sees), from above and in first person (the view turned onto it), at its size, in the pixels,
    // with a photo and a close zoom of each view. On it, it has gone (that's the point), so Ace is taken a few metres off it and its
    // walk-in first, and put back after.
    IEnumerator MarkerAt(string what, FloorMarker.Place place, Vector3 floor, string overheadPhoto, string firstPersonPhoto)
    {
        Vector3 aceWas = movement.transform.position;
        float yawWas = movement.transform.eulerAngles.y;
        bool moved = false;
        Vector3 middle = FloorMarker.WhereItStands(place, floor);
        if (FromSegment(aceWas, floor, middle) < 2.2f)
        {
            Vector3 to = AwayFrom(floor, middle);
            if (to != Vector3.zero) { PutAce(to, YawTo(to, middle)); moved = true; }
        }
        FloorMarker marker = null;
        yield return Await(() => (marker = FloorMarker.Instance) != null && marker.Showing && marker.StepPlace == place, 2f);
        if (lastWait) yield return Seconds(FloorMarker.PopSeconds + .15f);   // its pop in done: measured at its size
        bool up = marker != null && marker.Showing && marker.StepPlace == place;
        Check(up && Flat(marker.Stand - floor) < .25f,
            $"{what}: the floor marker is the {Words(place)}'s, for where Ace stands to use it ({(up ? $"its stand point {Flat(marker.Stand - floor):0.00} m off the line's" : marker != null && marker.Showing ? "it is the " + Words(marker.StepPlace) + "'s" : "no marker")})");
        if (up)
        {
            // 8 Nov 2026 (Fix A3; the director's review of run 2, §1: "the till's covers the very pixels of the screen disc he rejected
            // on 7 Nov"): stood back from the stand point, no further than keeps the place in reach, onto floor the roof sees.
            int wantSeen = place == FloorMarker.Place.Tray ? 8 : 10;
            Check(marker.Shift <= FloorMarker.MaxShift(place) + .01f && marker.SeenFromAbove >= wantSeen,
                $"...it stands {marker.Shift:0.00} m back from that point (at most {FloorMarker.MaxShift(place):0.0} m: the {Words(place)} stays in reach), where the roof's home pose sees {marker.SeenFromAbove} of {FloorMarker.RimSamples} points of its rim (at least {wantSeen}{(place == FloorMarker.Place.Tray ? ": the device's reach keeps it near the counter" : "")})");
            Note($"...its middle at {marker.Point.x:0.00}, {marker.Point.z:0.00}; the stand point at {marker.Stand.x:0.00}, {marker.Stand.z:0.00}");
            // 8 Nov 2026 (Fix A4, run 3's bench "0 of 16"): the search reads the scene as drawn, and says by name what it met there.
            Note($"...what the roof's sight met there: {FloorMarker.RoofNote(place, marker.Stand)}");
        }
        Check(NothingButTheName(out string drawn), $"{what}: nothing else is drawn on the screen: no ring, no pin, no disc ({drawn})");
        // 9 Nov 2026 (the director's run 3, 02a: "the camera's orange tag sits inside the ring"; "nothing of the HUD on the ring"):
        // while the marker points at a place for a job, that job's colour tag stands aside (JobMarker.Quiet, FloorMarker.PointsAtJob).
        if (up && place is FloorMarker.Place.Tray or FloorMarker.Place.Bench)
        {
            var tags = new List<string>();
            foreach (JobMarker tag in FindObjectsByType<JobMarker>(FindObjectsInactive.Exclude))
                if (tag != null && tag.TagShowing && tag.Job != null && FloorMarker.PointsAtJob(tag.Job)) tags.Add(tag.Job.name);
            Check(tags.Count == 0, $"...no colour tag of the job the marker points for is drawn while it points ({(tags.Count == 0 ? "none" : string.Join(", ", tags))}; run 3: the camera's tag inside the tray's ring)");
        }
        foreach (bool firstPerson in new[] { false, true })
        {
            if (firstPerson)
            {
                view.SetFirstPerson(true);
                yield return Seconds(1.6f);
                AimAt(up ? marker.Point : middle);
                yield return Seconds(.5f);
            }
            yield return MarkerInPixels(what, place, firstPerson ? "first person" : "from above", firstPerson ? firstPersonPhoto : overheadPhoto);
            if (firstPerson)
            {
                view.SetFirstPerson(false);
                yield return Seconds(1.6f);
            }
        }
        if (moved) PutAce(aceWas, yawWas);
        yield return Frames(3);
    }

    // The marker as drawn this frame, in one view: at its size (1x and 1.3 m in both views since Fix A3, the breath inside 3 %), with
    // the view's depth test (LEqual in both), its column's strength and its disc's intensity and glow, and in the photo: inside its
    // projected ellipse at least MarkerRimPixels pixels of the ring's own colour after the post chain, gone the next frame with the
    // disc alone undrawn (FloorMarker.LabHideDisc); the rim's median against the target's, and the glow just inside it; above it
    // the column, gone the frame after with the whole marker undrawn (FloorMarker.LabHidden), and how much it lifts what's behind
    // it (a note). From above, the ring about 40 px across. Then the photo and a close zoom of it.
    IEnumerator MarkerInPixels(string what, FloorMarker.Place place, string viewName, string photo)
    {
        yield return new WaitForEndOfFrame();
        FloorMarker marker = FloorMarker.Instance;
        Camera cam = Camera.main;
        bool on = marker != null && marker.Showing;
        Check(on, $"{what}, {viewName}: the marker is drawn");
        if (!on || cam == null) yield break;
        Vector3 s = cam.WorldToScreenPoint(marker.DrawnBase);
        float sf = HudScale();   // 15 Nov 2026: the marker is in the world, not on the HUD's canvas (drawn at the UI size since)
        bool onScreen = s.z > 0f && s.x >= 0f && s.x <= Screen.width && s.y >= 0f && s.y <= Screen.height;
        if (!onScreen)
        {
            Check(false, $"{what}, {viewName}: its middle is on the screen from here (it is at {s.x:0}, {s.y:0}, depth {s.z:0.0})");
            yield break;
        }
        bool overhead = view != null && view.OverheadShown;
        // 8 Nov 2026 (Fix A3, the coordinator's follow-up): from above, the place's own scale (FloorMarker.RoofScale), footprint and
        // column alike; in first person 1x.
        float wantScale = overhead ? marker.RoofScale : 1f;
        Check(marker.DrawnScale >= wantScale * (FloorMarker.BreathLow - .005f) && marker.DrawnScale <= wantScale * (FloorMarker.BreathHigh + .005f),
            $"...at its size: {marker.DrawnScale:0.000} ({(overhead ? $"the {Words(place)}'s roof scale {marker.RoofScale:0.00}x, its column as much taller" : "1x in first person")}, breathing 0.97-1.03)");
        // 8 Nov 2026 (Fix A3; the director: "a tall glass silo, not the low drum he approved"): his approved 1.3 m, times the place's
        // roof scale from above (the drum keeps its shape).
        float wantHeight = FloorMarker.Height * wantScale;
        Check(marker.DrawnHeight >= wantHeight * (FloorMarker.BreathLow - .005f) && marker.DrawnHeight <= wantHeight * (FloorMarker.BreathHigh + .005f),
            $"...the column {marker.DrawnHeight:0.00} m tall (his approved {FloorMarker.Height:0.0} m{(overhead ? $" x {marker.RoofScale:0.00}" : "")}, breathing; run 2's was 1.8 m, 2.5 m from above)");
        // 8 Nov 2026 (Fix A3; his call 2: "never on a person"): depth tested in both views (ZTest LEqual, 4), so a person in front of
        // it hides it; the column at the view's strength, the disc at the view's intensity and glow (the target's pale gold).
        float wantStrength = overhead ? FloorMarker.OverheadStrength : FloorMarker.FirstPersonStrength;
        float wantIntensity = overhead ? FloorMarker.OverheadIntensity : FloorMarker.FirstPersonIntensity;
        float wantGlow = overhead ? FloorMarker.OverheadGlow : FloorMarker.FirstPersonGlow;
        Check(Mathf.Abs(marker.ZTestNow - 4f) < .01f && Mathf.Abs(marker.DiscZTestNow - 4f) < .01f && Mathf.Abs(marker.StrengthNow - wantStrength) < .001f
              && Mathf.Abs(marker.IntensityNow - wantIntensity) < .001f && Mathf.Abs(marker.GlowNow - wantGlow) < .001f,
            $"...drawn behind what stands in front of it, a person included (ZTest LEqual: the disc's {marker.DiscZTestNow:0}, the column's {marker.ZTestNow:0}), its column at {marker.StrengthNow:0.00}, its disc at intensity {marker.IntensityNow:0.00} and glow power {marker.GlowNow:0.00} (wanted 4, {wantStrength:0.00}, {wantIntensity:0.00}, {wantGlow:0.00})");
        Note($"...it stands {marker.Lift * 100f:0.0} cm over its floor point, on the floor's top under its disc (the staff zone's inset and a mat: about 2.9; the bare floor: 0)");
        if (!marker.TryGetScreenEllipse(out Vector2 c, out float hw, out float hh))
        {
            Check(false, $"{what}, {viewName}: the marker's disc projects onto the screen");
            yield break;
        }
        float inside = hw > 0f && hh > 0f ? Mathf.Pow((s.x - c.x) / hw, 2f) + Mathf.Pow((s.y - c.y) / hh, 2f) : 99f;
        Check(inside <= .25f, $"...on its spot: its middle is {Mathf.Sqrt(inside):0.00} of the way from the ellipse's middle to its rim (middle {c.x:0}, {c.y:0}; its point {s.x:0}, {s.y:0}; half {hw:0} x {hh:0} px)");
        // 8 Nov 2026 (Fix A3, the coordinator's follow-up: "the target picture is the contract"): from the roof its foot at the place's
        // own scale, within RoofPxTolerance of the model's size for the place (RoofModelPx). A2's 2.33x everywhere was 93-99 px and lay
        // on the counters; the target's about 97 x 66 needs a ring 2.7 m across, and the aisle the roof sees is 1.2 m deep.
        if (overhead)
        {
            // 10 Nov 2026: the model's size is for the model's own roof scale at the place (RoofModelScale: the till 1.05x, the rest
            // 1x); where the scene's own pieces give a place another (the drinks machine draws at 1.15x here: the counter's lowered
            // section is its own renderer in this scene, the model's "only were"), the model's size goes with it. Compared flat, the
            // machine's 46.5 px stood 15.1 % over the model's 40.4 against a 15 % allowance, so the ring's own breath (3 % either
            // way) decided the check: it passed on 9 Nov at 46.2 px and failed on 10 Nov at 47.6, with nothing about the marker changed.
            // (Only as far as RoofScaleDrift either way: a ring at A2's 2.33x still fails here, as it should.)
            float wantPx = RoofModelPx(place) * Mathf.Clamp(marker.RoofScale / RoofModelScale(place), 1f / RoofScaleDrift, RoofScaleDrift), acrossPx = 2f * hw / sf;
            Check(Mathf.Abs(acrossPx - wantPx) <= wantPx * RoofPxTolerance,
                $"...from the roof its foot is {acrossPx:0.0} x {2f * hh / sf:0.0} px at 1080p at the {Words(place)}'s roof scale {marker.RoofScale:0.00}x (the model's {wantPx:0.0} px, within {RoofPxTolerance * 100f:0} %; the target's about 97 x 66)");
        }
        // Three frames: as it is; the next with the disc alone undrawn (the ring's own pixels, the column still there); the next
        // with the whole marker undrawn (the column's own pixels).
        Texture2D withIt = ScreenCapture.CaptureScreenshotAsTexture();
        Texture2D withoutDisc = null, withoutIt = null;
        FloorMarker.LabHideDisc = true;
        try
        {
            yield return null;
            yield return new WaitForEndOfFrame();
            withoutDisc = ScreenCapture.CaptureScreenshotAsTexture();
        }
        finally { FloorMarker.LabHideDisc = false; }
        FloorMarker.LabHidden = true;
        try
        {
            yield return null;
            yield return new WaitForEndOfFrame();
            withoutIt = ScreenCapture.CaptureScreenshotAsTexture();
        }
        finally { FloorMarker.LabHidden = false; }
        Color ringColour = RingOnScreen(overhead);
        Color target = overhead ? TargetRimFromAbove : TargetRimFirstPerson;
        int gold = 0, column = 0, lifted = 0;
        float liftSum = 0f, liftMax = 0f;
        var seen = new System.Collections.Generic.List<string>();
        var rims = new System.Collections.Generic.List<Color>();
        var insideLifts = new System.Collections.Generic.List<float>();
        try
        {
            float sx = withIt.width / (float)Mathf.Max(1, Screen.width), sy = withIt.height / (float)Mathf.Max(1, Screen.height);
            // 8 Nov 2026 (Fix A2): the ring looked for as its own colour after the café's post chain (RingOnScreen) and as the disc's own
            // doing: along 24 radials, from 0.7 to 1.08 of the way out, a pixel counts when, against the same pixel with the disc alone
            // undrawn, it has gone at least RingShare of the way to the ring's colour (TowardRing). Fix A3: on each radial where the
            // ring shows, its most ring-like pixel is the rim's (their median against the target's), and the floor just inside the
            // rim (0.55 to 0.78 of the way out) is the glow's (its rise in red against the same pixel with the disc undrawn).
            for (int i = 0; i < 24; i++)
            {
                float t = i * Mathf.PI * 2f / 24f;
                Vector2 dir = new Vector2(Mathf.Cos(t) * hw, Mathf.Sin(t) * hh);
                Color best = Color.black;
                float bestShare = float.MinValue;
                bool ringHere = false;
                for (float k = .7f; k <= 1.08f; k += .02f)
                {
                    Vector2 at = c + dir * k;
                    int x = Mathf.Clamp(Mathf.RoundToInt(at.x * sx), 0, withIt.width - 1), y = Mathf.Clamp(Mathf.RoundToInt(at.y * sy), 0, withIt.height - 1);
                    Color px = withIt.GetPixel(x, y);
                    bool ring = TowardRing(px, withoutDisc.GetPixel(x, y), ringColour, out float share);
                    if (share > bestShare) { bestShare = share; best = px; }
                    if (ring) { gold++; ringHere = true; }
                }
                if (i % 6 == 0) seen.Add("#" + ColorUtility.ToHtmlStringRGB(best));
                if (!ringHere) continue;
                rims.Add(best);
                for (float k = .55f; k <= .78f; k += .04f)
                {
                    Vector2 at = c + dir * k;
                    int x = Mathf.Clamp(Mathf.RoundToInt(at.x * sx), 0, withIt.width - 1), y = Mathf.Clamp(Mathf.RoundToInt(at.y * sy), 0, withIt.height - 1);
                    insideLifts.Add((withIt.GetPixel(x, y).r - withoutDisc.GetPixel(x, y).r) * 255f);
                }
            }
            // The column: the box from the disc's middle up to the column's drawn top, as wide as the disc; pixels that change
            // between the frame with the column (the disc alone undrawn) and the frame with nothing.
            Vector3 topWorld = marker.DrawnBase + Vector3.up * marker.DrawnHeight;
            Vector3 top = cam.WorldToScreenPoint(topWorld);
            if (top.z > 0f)
            {
                float yLow = Mathf.Min(c.y, top.y), yHigh = Mathf.Max(c.y, top.y);
                for (float y = yLow; y <= yHigh; y += 2f)
                    for (float x = c.x - hw; x <= c.x + hw; x += 2f)
                    {
                        float dy = (y - c.y) / Mathf.Max(1f, hh), dx = (x - c.x) / Mathf.Max(1f, hw);
                        if (dx * dx + dy * dy <= 1.1f) continue;   // the disc's own ellipse: counted above
                        int px = Mathf.Clamp(Mathf.RoundToInt(x * sx), 0, withIt.width - 1), py = Mathf.Clamp(Mathf.RoundToInt(y * sy), 0, withIt.height - 1);
                        Color withColumn = withoutDisc.GetPixel(px, py), bare = withoutIt.GetPixel(px, py);
                        float d = Diff(withColumn, bare);
                        if (d >= .03f) column++;
                        // How much it lifts what is behind it (the director's measure: "about 20 levels, not 80"), in levels of 255.
                        float lift = ((withColumn.r + withColumn.g + withColumn.b) - (bare.r + bare.g + bare.b)) / 3f * 255f;
                        if (lift >= 1f) { lifted++; liftSum += lift; liftMax = Mathf.Max(liftMax, lift); }
                    }
            }
        }
        finally
        {
            Destroy(withIt);
            if (withoutDisc != null) Destroy(withoutDisc);
            if (withoutIt != null) Destroy(withoutIt);
        }
        int want = Mathf.CeilToInt(MarkerRimPixels * sf);
        // The disc is depth tested in both views (Fix A3): where something stands between the eye and its rim (the counter, seen from
        // the customers' side: 01b) it is hidden by design, and the column above is what reads.
        int inSight = RimPointsInSight(cam, marker);
        if (inSight >= 4)
        {
            Check(gold >= want,
                $"...in the photo: {gold} pixels of the ring's own colour (#{ColorUtility.ToHtmlStringRGB(ringColour)} after the post chain) inside its ellipse, each gone with the disc alone undrawn ({want} wanted at this size; the most ring-like at {string.Join(", ", seen)}; {inSight} of {RimPoints} points of its rim in sight)");
            // 8 Nov 2026 (Fix A3; the director's review of run 2: ours "a darker mustard line, (204,180,85) at its rim with +9 to +16 in
            // red inside it"; the target "pale gold, median (228,201,123), brightest (242,218,144) ... a warm glow just inside the rim
            // that lifts the floor by +50 to +70 in red"): THE RING'S COLOUR AGAINST THE TARGET'S.
            if (rims.Count >= 3)
            {
                Color rim = MedianOf(rims);
                int dr = Mathf.RoundToInt(Mathf.Abs(rim.r - target.r) * 255f), dg = Mathf.RoundToInt(Mathf.Abs(rim.g - target.g) * 255f), db = Mathf.RoundToInt(Mathf.Abs(rim.b - target.b) * 255f);
                Check(Mathf.Max(dr, Mathf.Max(dg, db)) <= RimTolerance,
                    $"...its rim against the target's: the median of {rims.Count} radials' rim pixels {Rgb(rim)}, the target's {Rgb(target)} {viewName} ({dr}, {dg}, {db} levels off; {RimTolerance} allowed; run 2's was (204,180,85))");
            }
            else Note($"...too few radials show the ring ({rims.Count}) to take its rim's median against the target's");
            if (insideLifts.Count >= 6)
            {
                insideLifts.Sort();
                float rise = insideLifts[insideLifts.Count / 2];
                float wantRise = overhead ? InsideLiftFromAbove : InsideLiftFirstPerson;
                Check(rise >= wantRise,
                    $"...and the floor just inside its rim rises {rise:+0;-0} in red with the disc drawn (the median of {insideLifts.Count} pixels; at least +{wantRise:0} {viewName}; the target's +50 to +70 from the roof, run 2's +9 to +16): a warm glow, not a hole");
            }
        }
        else
            Note($"...its ring is behind what stands in front of it from here ({inSight} of {RimPoints} points of its rim in sight): hidden by design, the column above it reads; {gold} ring pixels found");
        Check(column >= Mathf.CeilToInt(MarkerColumnPixels * sf),
            $"...and the column above it: {column} pixels change with the column undrawn ({Mathf.CeilToInt(MarkerColumnPixels * sf)} wanted; a faint column of light, brighter at its edges)");
        Note($"...the column lifts what is behind it by {(lifted > 0 ? liftSum / lifted : 0f):0} levels on average, {liftMax:0} at most, over {lifted} pixels (the director's number for first person: about 20 over a dark cabinet, not 80)");
        Note($"...its share of the screen: {ShareOnScreen(cam, marker) * 100f:0.0} % (drawn in full to {FloorMarker.ShareFull * 100f:0} %, gone at {FloorMarker.ShareGone * 100f:0} %)");
        if (photo != null)
        {
            yield return Photo1080(photo);
            yield return CloseOnMarker(photo + "-zoom", c, hw, hh);
        }
    }

    // 8 Nov 2026 (Fix A2; the director's review of run 1, §1c and §2d: in the bench and dirt labs Ace stood inside a marker, past its
    // 0.45 m but within its wall, and the wall sliced a 20-40 px pale arc across his view). Fix A3 (the director's review of run 2,
    // dirt/02: "Ace stands 1.5-2 m from the thrift point and the column covers the left 40 % of the screen"): in first person,
    // looking straight at the marker 0.75 m off its middle and again 1.75 m off it (off its walk-in, outside its rim: it hasn't
    // popped and no feet are in it), nothing of it is drawn: its share of the screen is past FloorMarker.ShareGone (15 %). Then back
    // where he was, and it comes back for the arrival.
    IEnumerator NeverAcrossTheView(FloorMarker.Place place)
    {
        FloorMarker marker = FloorMarker.Instance;
        if (marker == null || marker.StepPlace != place || marker.Arrived) { Note($"the {Words(place)}'s marker isn't pointing: \"never across the view\" isn't checked"); yield break; }
        Vector3 aceWas = movement.transform.position;
        float yawWas = movement.transform.eulerAngles.y;
        Vector3 middle = marker.Point, stand = marker.Stand;
        view.SetFirstPerson(true);
        yield return Seconds(1.6f);
        foreach (float metres in new[] { .75f, 1.75f })
        {
            Vector3 near = OffTheMarker(middle, stand, metres, aceWas);
            if (near == Vector3.zero) { Note($"no walkable floor {metres:0.00} m off the {Words(place)}'s marker and its walk-in: \"never across the view\" isn't checked there"); continue; }
            PutAce(near, YawTo(near, middle));
            yield return Seconds(.6f);
            AimAt(middle);
            yield return Seconds(.4f);
            Camera cam = Camera.main;
            Vector3 eye = cam != null ? cam.transform.position - middle : Vector3.zero;
            eye.y = 0f;
            Check(marker.StepPlace == place && !marker.Arrived && !marker.Showing && marker.ShareFade <= 0f,
                $"in first person {metres:0.00} m off the {Words(place)}'s marker (the eye {eye.magnitude:0.00} m off its middle, off its walk-in: it hasn't popped): nothing of it is drawn, no wall across his view (its share of the screen {marker.ScreenShare * 100f:0} %, gone from {FloorMarker.ShareGone * 100f:0} %; {(marker.Arrived ? "it popped" : "still pointing")})");
            yield return Photo1080(metres < 1f ? $"03c-{Slug(place)}-near-first-person-no-wall" : $"03d-{Slug(place)}-a-step-back-first-person-no-wall");
        }
        view.SetFirstPerson(false);
        PutAce(aceWas, yawWas);
        yield return Seconds(1.6f);
        yield return Await(() => marker.Showing, 2f);
    }

    // Ace arrives on the marker at `floor`: it pops out within 0.3 s with its one sound, the place is taught, and it stays gone.
    IEnumerator Arrives(string what, FloorMarker.Place place, Vector3 floor)
    {
        FloorMarker marker = FloorMarker.Instance;
        int sounds = marker != null ? marker.Sounds : 0, arrivals = marker != null ? marker.Arrivals : 0;
        bool wasUp = marker != null && marker.Showing && marker.StepPlace == place;
        PutAce(floor, movement.transform.eulerAngles.y);
        yield return Until(() => (marker = FloorMarker.Instance) != null && marker.Arrived, 1f, $"standing on it, Ace has arrived at {what} (his feet within {FloorMarker.ArriveRadius:0.00} m)");
        yield return Until(() => (marker = FloorMarker.Instance) != null && !marker.Showing, FloorMarker.ArriveSeconds + .4f, $"...the marker pops out within {FloorMarker.ArriveSeconds:0.0} s");
        Check(marker != null && marker.Arrivals == arrivals + 1 && (!wasUp || marker.Sounds == sounds + 1),
            $"...once, with its one soft sound ({(marker != null ? marker.Arrivals - arrivals : 0)} arrival(s), {(marker != null ? marker.Sounds - sounds : 0)} sound(s))");
        Check(FloorMarker.Taught(place), $"...and {what} is taught: once, ever");
        yield return Seconds(.5f);
        Check(FloorMarker.Instance == null || !FloorMarker.Instance.Showing, "...and it stays gone while he's there");
    }

    // The stations named after Day 1, by the lab's hand (FloorMarker.LabShow): the back shelf and the thrift shelf. Each one's floor
    // point is on the walkable floor, and its marker reads from above and in first person.
    IEnumerator EveryPlace()
    {
        FloorMarker marker = FloorMarker.Ensure();
        if (marker == null) { Check(false, "the floor marker can be made"); yield break; }
        labHoldsTheMarker = true;
        foreach (FloorMarker.Place p in new[] { FloorMarker.Place.BackShelf, FloorMarker.Place.ThriftShelf })
        {
            Vector3 floor = guide.FloorOf(p);
            bool walkable = floor != Vector3.zero && NavMesh.SamplePosition(floor, out NavMeshHit _, .5f, NavMesh.AllAreas);
            Check(walkable, $"the {Words(p)}: its marker's point is on the walkable floor ({(floor == Vector3.zero ? "none found" : $"{floor.x:0.00}, {floor.y:0.00}, {floor.z:0.00}")})");
            if (!walkable) continue;
            Vector3 middle = FloorMarker.WhereItStands(p, floor);
            // 8 Nov 2026 (Fix A3; the director's review of run 2: on the thrift step the marker "rings Ace at the bench", bench3/00 and
            // dirt/05): the thrift shelf's point, and the marker drawn for it, at least 1.5 m from every station's stand point.
            if (p == FloorMarker.Place.ThriftShelf)
            {
                float nearest = float.MaxValue, nearestDrawn = float.MaxValue;
                string nearestName = "none";
                foreach (StationInteractable station in StationInteractable.All)
                {
                    if (station == null || station.StandPoint == null) continue;
                    float d = Flat(station.StandPoint.position - floor), dm = Flat(station.StandPoint.position - middle);
                    if (Mathf.Min(d, dm) < Mathf.Min(nearest, nearestDrawn)) nearestName = station.name;
                    nearest = Mathf.Min(nearest, d);
                    nearestDrawn = Mathf.Min(nearestDrawn, dm);
                }
                Check(nearest >= 1.5f && nearestDrawn >= 1.5f,
                    $"the thrift shelf's point stands {nearest:0.00} m from the nearest station's stand point, its marker {nearestDrawn:0.00} m ({nearestName}; at least 1.5 m each: never round Ace at work)");
            }
            // Off it first: on it the marker would have nothing to point at.
            Vector3 to = FromSegment(movement.transform.position, floor, middle) < 2.2f ? AwayFrom(floor, middle) : Vector3.zero;
            if (to != Vector3.zero) PutAce(to, YawTo(to, middle));
            marker.LabShow(p, floor);
            yield return MarkerAt($"the {Words(p)} (the lab's hand)", p, floor, $"13-marker-at-the-{Slug(p)}-overhead", $"13-marker-at-the-{Slug(p)}-first-person");
            marker.LabRelease();
        }
        labHoldsTheMarker = false;
    }

    // Once, ever: the counter was taught at Day 1's first moment; off the staff's side again, the line says "Go behind the counter."
    // and no marker comes.
    IEnumerator OnceEver(Transform till)
    {
        if (till == null || awayFromTheCounter == Vector3.zero || !FloorMarker.Taught(FloorMarker.Place.Counter))
        {
            Note("the counter wasn't taught this run: \"once, ever\" isn't checked");
            yield break;
        }
        if (interactor.IsAtStation) interactor.ExitStation();
        if (inspector.IsHoldingItem) inspector.CancelInspection();
        yield return Seconds(.6f);
        PutAce(awayFromTheCounter, YawTo(awayFromTheCounter, till.position));
        // The line names the counter only while somebody is to be served (a customer at the till or on the way): a quiet café says
        // something else, and then this isn't the moment to check it.
        yield return Await(() => guide.PlaceKind == FloorMarker.Place.Counter, 6f);
        if (!lastWait)
        {
            Note($"off the staff's side again the line names no counter (\"{Plain(LineNow())}\": nobody to serve now): \"once, ever\" isn't checked");
            PutAce(till.position, till.eulerAngles.y);
            yield break;
        }
        yield return Seconds(.6f);
        Check(FloorMarker.Taught(FloorMarker.Place.Counter) && (FloorMarker.Instance == null || !FloorMarker.Instance.Showing) && !guide.MarkerWords,
            $"off the staff's side again the line names the counter (\"{Plain(LineNow())}\") and no marker comes: " +
            (afterTheCart ? "the counter was taught on the cart (its save says so)" : "the counter was taught at Day 1's first moment (once, ever)"));
        yield return Photo1080("14-the-counter-named-again-no-marker");
        PutAce(till.position, till.eulerAngles.y);
        yield return Frames(3);
    }

    static string Words(FloorMarker.Place p) => p switch
    {
        FloorMarker.Place.Counter => "counter",
        FloorMarker.Place.Tray => "intake tray",
        FloorMarker.Place.Bench => "bench",
        FloorMarker.Place.Machine => "drinks machine",
        FloorMarker.Place.BackShelf => "back shelf",
        FloorMarker.Place.ThriftShelf => "thrift shelf",
        _ => "nowhere",
    };

    static string Slug(FloorMarker.Place p) => Words(p).Replace(' ', '-');

    // 8 Nov 2026 (Fix A2; the integrator's read of run 1: "make the rim test look for the ring's own colour after the game's post
    // chain"). The ring's colour as the café's post chain draws it, worked out the way the chain does it (SampleSceneProfile, LDR
    // grading: post exposure +0.2 EV, URP's Neutral tonemapper, the clamp, saturation +8 around URP's luminance, sRGB). Fix A3: the
    // ring's hue (#FFC76D) at the view's intensity, an HDR colour past 1 (FloorMarker.OverheadIntensity, FirstPersonIntensity): it
    // comes out about (235,210,134) from the roof and (229,202,124) in first person (A2's #F2C14E at 1 came out (211,183,70)).
    static Color RingOnScreen(bool overhead) => AfterThePostChain(FloorMarker.RingHue, overhead ? FloorMarker.OverheadIntensity : FloorMarker.FirstPersonIntensity);

    /// <summary>A pixel counts as the ring when it has gone at least this share of the way from the same pixel without the disc to
    /// the ring's colour (the ring's solid core does on any floor, dark or pale; the column, there in both frames, never does).</summary>
    public const float RingShare = .55f;

    /// <summary>8 Nov 2026 (Fix A3): the target's rim (the director's measures of /root/r6/targets/marker-overhead.jpg and
    /// marker-first-person.jpg), how far the median of ours may be from it in any channel (levels of 255), and how far the floor just
    /// inside the rim must rise in red with the disc drawn (the target's +50 to +70 from the roof; the model: +48 from the roof, +29
    /// in first person).</summary>
    static readonly Color TargetRimFromAbove = new Color32(228, 201, 123, 255), TargetRimFirstPerson = new Color32(224, 199, 126, 255);
    public const int RimTolerance = 20;
    public const float InsideLiftFromAbove = 35f, InsideLiftFirstPerson = 18f;

    static Color AfterThePostChain(Color srgb, float intensity = 1f)
    {
        Color lin = srgb.linear;
        float e = Mathf.Pow(2f, .2f) * intensity;
        Vector3 x = new Vector3(Mathf.Clamp01(Neutral(lin.r * e)), Mathf.Clamp01(Neutral(lin.g * e)), Mathf.Clamp01(Neutral(lin.b * e)));
        float luma = .2126729f * x.x + .7151522f * x.y + .0721750f * x.z;
        Vector3 grey = new Vector3(luma, luma, luma);
        x = grey + 1.08f * (x - grey);
        return new Color(Mathf.LinearToGammaSpace(Mathf.Clamp01(x.x)), Mathf.LinearToGammaSpace(Mathf.Clamp01(x.y)), Mathf.LinearToGammaSpace(Mathf.Clamp01(x.z)), 1f);
    }

    // URP's Neutral tonemapper (Color.hlsl, NeutralTonemap: white level 5.3, white clip 1).
    static float NeutralCurve(float x)
    {
        const float a = .2f, b = .29f, c = .24f, d = .272f, e = .02f, f = .3f;
        return (x * (a * x + c * b) + d * e) / (x * (a * x + b) + d * f) - e / f;
    }

    static float Neutral(float x)
    {
        float white = 1f / NeutralCurve(5.3f);
        return NeutralCurve(x * white) * white;
    }

    // The pixel with the disc (`drawn`) against the same pixel with the disc alone undrawn (`bare`): how far it has gone toward the
    // ring's colour `ring` (share, 0 to 1 along the line between them), and whether that is the ring: at least RingShare of the way,
    // near that line (the chain bends it a little: within 0.08), on a floor not already of the ring's colour (0.12 or more away).
    static bool TowardRing(Color drawn, Color bare, Color ring, out float share)
    {
        var p = new Vector3(drawn.r, drawn.g, drawn.b);
        var b = new Vector3(bare.r, bare.g, bare.b);
        var g = new Vector3(ring.r, ring.g, ring.b);
        Vector3 toRing = g - b, moved = p - b;
        float span = toRing.magnitude;
        share = span > 1e-4f ? Vector3.Dot(moved, toRing) / (span * span) : 0f;
        float off = (moved - toRing * share).magnitude;
        return span >= .12f && share >= RingShare && off <= .08f;
    }

    static float Diff(Color a, Color b) => (Mathf.Abs(a.r - b.r) + Mathf.Abs(a.g - b.g) + Mathf.Abs(a.b - b.b)) / 3f;

    // The median of each channel (8 Nov 2026, Fix A3: the rim's colour against the target's), and a colour as levels of 255.
    static Color MedianOf(System.Collections.Generic.List<Color> colours)
    {
        float Mid(Func<Color, float> channel)
        {
            var values = colours.Select(channel).OrderBy(v => v).ToList();
            return values.Count == 0 ? 0f : values[values.Count / 2];
        }
        return new Color(Mid(k => k.r), Mid(k => k.g), Mid(k => k.b), 1f);
    }

    static string Rgb(Color c) => $"({Mathf.RoundToInt(c.r * 255f)},{Mathf.RoundToInt(c.g * 255f)},{Mathf.RoundToInt(c.b * 255f)})";

    // How many of RimPoints points round the ring (at its rim, FloorMarker.RimMiddle of the disc, just over it) the eye sees with
    // nothing solid in between (8 Nov 2026, Fix A2): from the customers' side the counter hides them all. Ace's own colliders (the
    // eye is at the top of his capsule) and triggers never count. Since Fix A3 asked from the roof too (it is depth tested there).
    const int RimPoints = 12;

    int RimPointsInSight(Camera cam, FloorMarker marker)
    {
        if (cam == null || marker == null) return 0;
        Vector3 eye = cam.transform.position;
        Vector3 middle = marker.DrawnBase + Vector3.up * (FloorMarker.AboveFloor + .01f);
        float r = FloorMarker.RimMiddle * FloorMarker.DiscRadius * marker.DrawnScale;
        Transform ace = movement != null ? movement.transform : null;
        int seen = 0;
        for (int i = 0; i < RimPoints; i++)
        {
            float t = i * Mathf.PI * 2f / RimPoints;
            Vector3 to = middle + new Vector3(Mathf.Cos(t), 0f, Mathf.Sin(t)) * r - eye;
            float d = to.magnitude;
            if (d < .1f) continue;
            bool blocked = false;
            foreach (RaycastHit hit in Physics.RaycastAll(eye, to / d, d - .05f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                if (ace == null || !hit.collider.transform.IsChildOf(ace)) { blocked = true; break; }
            if (!blocked) seen++;
        }
        return seen;
    }

    // Somewhere well off a marker (it goes at 0.45 m of its walk-in, the line from the stand point `floor` to its middle: at least
    // 1.5 m off that line), from the places a lab puts Ace: the customers' side first (off the staff's side, so a counter step keeps
    // naming the counter), then the till, the bench, the machine.
    Vector3 AwayFrom(Vector3 floor, Vector3 middle)
    {
        var spots = new System.Collections.Generic.List<Vector3>();
        if (awayFromTheCounter != Vector3.zero) spots.Add(awayFromTheCounter);
        foreach (StationInteractable s in new[] { interactor.CounterStation, interactor.BenchStation, interactor.DrinksStation })
            if (s != null && s.StandPoint != null) spots.Add(s.StandPoint.position);
        foreach (Vector3 spot in spots)
            if (FromSegment(spot, floor, middle) >= 1.5f) return spot;
        return Vector3.zero;
    }

    // How far a point is from the segment a-b, flat (8 Nov 2026, Fix A3: the marker's walk-in, FloorMarker's arrival line).
    static float FromSegment(Vector3 p, Vector3 a, Vector3 b)
    {
        Vector2 q = new Vector2(p.x, p.z), from = new Vector2(a.x, a.z), to = new Vector2(b.x, b.z);
        Vector2 ab = to - from;
        float t = ab.sqrMagnitude > 1e-6f ? Mathf.Clamp01(Vector2.Dot(q - from, ab) / ab.sqrMagnitude) : 0f;
        return (q - (from + ab * t)).magnitude;
    }

    // `metres` off the marker's middle on the walkable floor, at least 0.25 m beyond its arrival off its walk-in (8 Nov 2026, Fix A3:
    // the eye that close without popping it), the way back toward where Ace was first, then round.
    static Vector3 OffTheMarker(Vector3 middle, Vector3 stand, float metres, Vector3 aceWas)
    {
        Vector3 back = aceWas - middle;
        back.y = 0f;
        Vector3 toward = back.sqrMagnitude > 1e-4f ? back.normalized : Vector3.back;
        for (int i = 0; i < 16; i++)
        {
            float turn = (i % 2 == 0 ? 1f : -1f) * ((i + 1) / 2) * 22.5f;
            Vector3 at = middle + Quaternion.Euler(0f, turn, 0f) * toward * metres;
            if (FromSegment(at, stand, middle) < FloorMarker.ArriveRadius + .25f) continue;
            if (NavMesh.SamplePosition(at, out NavMeshHit _, .1f, NavMesh.AllAreas)) return new Vector3(at.x, middle.y, at.z);
        }
        return Vector3.zero;
    }

    // A step from the tray's point (8 Nov 2026, Fix A3: the audit's "from a step away"): the staff's side along the counter either
    // side of where Ace stands for the tray, off the marker's walk-in and its ring by a quarter metre, the device within 2 m (E reaches
    // 2.2 m from above).
    Vector3 AStepFromTheTray(FloorMarker marker, JobBase device)
    {
        Vector3 stand = marker.Stand, middle = marker.Point;
        Transform tillStand = interactor.CounterStation != null ? interactor.CounterStation.StandPoint : null;
        Vector3 along = tillStand != null ? tillStand.right : Vector3.right;
        along.y = 0f;
        if (along.sqrMagnitude < 1e-6f) along = Vector3.right;
        along.Normalize();
        foreach (float d in new[] { .8f, -.8f, 1.1f, -1.1f, .6f, -.6f })
        {
            if (!NavMesh.SamplePosition(stand + along * d, out NavMeshHit hit, .3f, NavMesh.AllAreas)) continue;
            Vector3 at = new Vector3(hit.position.x, stand.y, hit.position.z);
            if (FromSegment(at, stand, middle) < FloorMarker.ArriveRadius + .25f) continue;
            if (Flat(at - middle) < FloorMarker.RimOuter + .25f) continue;
            if (device == null || Flat(at - device.transform.position) > 2f) continue;
            if (!interactor.IsBehindCounter(at)) continue;
            return at;
        }
        return Vector3.zero;
    }

    // The marker's share of the screen as drawn (8 Nov 2026, Fix A3: measured here from where it stands, its scale and its height,
    // not read from FloorMarker): the box round its rim and its mouth, clamped to the screen, over the screen; 1 when the camera
    // stands in it or part of it is behind the eye.
    static float ShareOnScreen(Camera cam, FloorMarker marker)
    {
        if (cam == null || marker == null) return 0f;
        Vector3 foot = marker.DrawnBase;
        float r = FloorMarker.Radius * marker.DrawnScale, h = marker.DrawnHeight;
        if (Flat(cam.transform.position - foot) < r + .3f) return 1f;
        float x0 = float.MaxValue, y0 = float.MaxValue, x1 = float.MinValue, y1 = float.MinValue;
        for (int i = 0; i < 16; i++)
        {
            float t = i * Mathf.PI * 2f / 16f;
            Vector3 round = new Vector3(Mathf.Cos(t), 0f, Mathf.Sin(t)) * r;
            foreach (float up in new[] { 0f, h })
            {
                Vector3 p = cam.WorldToScreenPoint(foot + round + Vector3.up * up);
                if (p.z <= cam.nearClipPlane) return 1f;
                x0 = Mathf.Min(x0, p.x); x1 = Mathf.Max(x1, p.x);
                y0 = Mathf.Min(y0, p.y); y1 = Mathf.Max(y1, p.y);
            }
        }
        float w = cam.pixelWidth, hgt = cam.pixelHeight;
        if (w < 1f || hgt < 1f) return 0f;
        return Mathf.Clamp01((Mathf.Clamp(x1, 0f, w) - Mathf.Clamp(x0, 0f, w)) * (Mathf.Clamp(y1, 0f, hgt) - Mathf.Clamp(y0, 0f, hgt)) / (w * hgt));
    }

    // Whose feet stand inside the marker's drawn rim (8 Nov 2026, Fix A3: his call 2, "never on a person"): the café's people by
    // name, and Ace unless he is walking into it (closing on its middle faster than FloorMarker.WalkingIn, between samples).
    float aceFromLast = -1f, aceSampledAt;

    string FeetInsideTheRing(FloorMarker marker)
    {
        float rim = FloorMarker.RimOuter * marker.DrawnScale;
        var who = new System.Collections.Generic.List<string>();
        foreach (NpcLocomotion someone in NpcLocomotion.All)
            if (someone != null && someone.isActiveAndEnabled && Flat(someone.transform.position - marker.Point) < rim) who.Add(someone.name);
        if (movement != null)
        {
            float from = Flat(movement.transform.position - marker.Point), now = Time.realtimeSinceStartup;
            bool walkingIn = aceFromLast >= 0f && now > aceSampledAt && (aceFromLast - from) / (now - aceSampledAt) > FloorMarker.WalkingIn;
            aceFromLast = from;
            aceSampledAt = now;
            if (from < rim && !walkingIn) who.Add("Ace");
        }
        return string.Join(", ", who);
    }

    // First person: the view turned onto a floor point, a little under the middle of the screen.
    void AimAt(Vector3 floor)
    {
        Camera cam = Camera.main;
        if (cam == null) return;
        Vector3 d = floor - cam.transform.position;
        float flat = new Vector2(d.x, d.z).magnitude;
        float yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
        float down = Mathf.Atan2(-d.y, Mathf.Max(.1f, flat)) * Mathf.Rad2Deg;
        view.LookTo(yaw, down - 8f);
    }

    // First person: the view turned straight onto a point (8 Nov 2026, Fix A2: Grace framed for 03b).
    void LookAtPoint(Vector3 at)
    {
        Camera cam = Camera.main;
        if (cam == null) return;
        Vector3 d = at - cam.transform.position;
        float flat = new Vector2(d.x, d.z).magnitude;
        view.LookTo(Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, Mathf.Atan2(-d.y, Mathf.Max(.1f, flat)) * Mathf.Rad2Deg);
    }

    // The HUD's plate says the goal now (its Day 1 hint: HudCorners.FranchiseLine), 8 Nov 2026 (Fix A2).
    static bool HudSaysTheGoal() => HudCorners.Instance != null && HudCorners.Instance.FranchiseLine.Contains(TheGoal.Words);

    static float Flat(Vector3 v)
    {
        v.y = 0f;
        return v.magnitude;
    }

    static float YawTo(Vector3 from, Vector3 to)
    {
        Vector3 d = to - from;
        d.y = 0f;
        return d.sqrMagnitude > 1e-6f ? Quaternion.LookRotation(d).eulerAngles.y : 0f;
    }

    // A close look at the marker (the director's review reads it against the targets' zooms): a 16:9 window round its middle, at
    // least 2.6 of its half width across, saved at 3x as a PNG (no JPEG smear on a rim), cut and enlarged as CloseOnHead does.
    IEnumerator CloseOnMarker(string name, Vector2 centre, float halfWidth, float halfHeight)
    {
        yield return new WaitForEndOfFrame();
        Texture2D shot = ScreenCapture.CaptureScreenshotAsTexture();
        Texture2D big = null;
        try
        {
            float sx = shot.width / (float)Mathf.Max(1, Screen.width), sy = shot.height / (float)Mathf.Max(1, Screen.height);
            float sf = PinsScale();
            float wide = Mathf.Max(CloseWidth * sf, 2.6f * halfWidth, 2.6f * halfHeight * 16f / 9f);
            int w = Mathf.Clamp(Mathf.RoundToInt(wide * sx), 8, shot.width);
            int h = Mathf.Clamp(Mathf.RoundToInt(wide * 9f / 16f * sy), 8, shot.height);
            int x = Mathf.Clamp(Mathf.RoundToInt(centre.x * sx) - w / 2, 0, shot.width - w);
            int y = Mathf.Clamp(Mathf.RoundToInt(centre.y * sy) - h / 2, 0, shot.height - h);
            Color[] cut = shot.GetPixels(x, y, w, h);
            int bw = Mathf.RoundToInt(w / sx * CloseZoom), bh = Mathf.RoundToInt(h / sy * CloseZoom);
            var pixels = new Color[bw * bh];
            for (int j = 0; j < bh; j++)
            {
                float fy = Mathf.Clamp((j + .5f) * h / bh - .5f, 0f, h - 1f);
                int y0 = (int)fy, y1 = Mathf.Min(y0 + 1, h - 1);
                float ty = fy - y0;
                for (int i = 0; i < bw; i++)
                {
                    float fx = Mathf.Clamp((i + .5f) * w / bw - .5f, 0f, w - 1f);
                    int x0 = (int)fx, x1 = Mathf.Min(x0 + 1, w - 1);
                    float tx = fx - x0;
                    Color low = Color.Lerp(cut[y0 * w + x0], cut[y0 * w + x1], tx), high = Color.Lerp(cut[y1 * w + x0], cut[y1 * w + x1], tx);
                    pixels[j * bw + i] = Color.Lerp(low, high, ty);
                }
            }
            big = new Texture2D(bw, bh, TextureFormat.RGB24, false);
            big.SetPixels(pixels);
            big.Apply();
            photos++;
            File.WriteAllBytes(Path.Combine(folder, name + ".png"), big.EncodeToPNG());
            Note($"{name}.png: the marker close up at {CloseZoom:0}x a 1080p screen ({wide / sf:0} px of the screen across)");
        }
        finally
        {
            if (big != null) Destroy(big);
            Destroy(shot);
        }
    }

    // ---------- helpers ----------

    // The Officer's authored time today (DayDefinition.storyVisits, read at the counter), or .35 (the old Day 1) if none.
    static float OfficerArrivesAt()
    {
        CustomerSpawner spawner = FindAnyObjectByType<CustomerSpawner>();
        DayDefinition today = spawner != null ? spawner.Today : null;
        if (today != null && DayClock.Instance != null)
            foreach (StoryVisit visit in today.StoryVisitsOn(DayClock.Instance.Day))
                if (visit != null && visit.who != null && visit.who.PersistentId == OfficerStory.ProfileId) return visit.arrivesAt;
        return .35f;
    }

    static CustomerBrain FindRegular(string id)
    {
        foreach (CustomerBrain brain in FindObjectsByType<CustomerBrain>(FindObjectsInactive.Exclude))
            if (brain != null && brain.Identity != null && brain.Identity.Profile != null && brain.Identity.Profile.PersistentId == id)
                return brain;
        return null;
    }

    // Ace walks there with his own controller (a scripted stick, as the café lab walks him), or as far as he gets.
    IEnumerator WalkTo(Vector3 to, float seconds)
    {
        float until = Time.realtimeSinceStartup + seconds;
        while (Time.realtimeSinceStartup < until)
        {
            Vector3 d = to - movement.transform.position;
            d.y = 0f;
            if (d.magnitude < .35f) break;
            float yaw = view.isActiveAndEnabled ? view.MovementYaw : 45f;
            Vector3 local = Quaternion.Euler(0f, -yaw, 0f) * d.normalized;
            movement.ScriptedInput = new Vector2(local.x, local.z);
            yield return null;
        }
        movement.ScriptedInput = null;
        yield return Frames(2);
    }

    void PutAce(Vector3 at, float yaw)
    {
        var controller = movement.GetComponent<CharacterController>();
        at.y = movement.transform.position.y;
        bool was = controller != null && controller.enabled;
        if (controller != null) controller.enabled = false;
        movement.transform.SetPositionAndRotation(at, Quaternion.Euler(0f, yaw, 0f));
        if (controller != null) controller.enabled = was;
    }

    // A key pressed and let go the way a player does it, when the Game view has the keyboard.
    static IEnumerator PressKey(Key key)
    {
        if (!Application.isFocused || Keyboard.current == null) yield break;
        InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState(key));
        yield return null;
        yield return null;
        InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState());
        yield return null;
    }

    // The HUD canvas's scale on this screen (1920 x 1080 reference, half width half height).
    static float HudScale() => Mathf.Sqrt(Screen.width / 1920f * (Screen.height / 1080f));

    float PinsScale()
    {
        Canvas canvas = pins != null ? pins.GetComponentInChildren<Canvas>() : null;
        return canvas != null && canvas.scaleFactor > 0f ? canvas.scaleFactor : HudScale();
    }

    static string Plain(string rich) => Short(RecapPhone.Plain(rich ?? ""));

    // A close look at one head, for the Producer's eye on the bar's size (the findings' §4): 320 x 180 px of a 1080p screen
    // round the head point (the bar just under it and the face under that, the name and Day 1's pin over it, room for a
    // badge), saved three times as large as a 1080p screen shows it, as a PNG (no JPEG smear on a 9 px bar). Cut from the
    // screenshot the way AceTurnCheck cuts its close-ups; enlarged here on the CPU, smoothly, so the colours pass through as
    // they were drawn. Nothing when the head is off the screen.
    const float CloseWidth = 320f, CloseBelow = 70f, CloseAbove = 110f, CloseZoom = 3f;

    IEnumerator CloseOnHead(string name, Transform who)
    {
        yield return new WaitForEndOfFrame();
        Camera cam = Camera.main;
        if (who == null || cam == null) yield break;
        Vector3 head = cam.WorldToScreenPoint(Barks.HeadPointOf(who));
        if (head.z <= 0f || head.x < 0f || head.x > Screen.width || head.y < 0f || head.y > Screen.height)
        {
            Note($"{name}: the head isn't on the screen, so no close-up");
            yield break;
        }
        Texture2D shot = ScreenCapture.CaptureScreenshotAsTexture();
        ReviewScreen.Scan(shot, folder, name);   // Review 2: the words in this photo, measured (reads the shot only; never throws)
        Texture2D big = null;
        try
        {
            float sx = shot.width / (float)Mathf.Max(1, Screen.width), sy = shot.height / (float)Mathf.Max(1, Screen.height);
            float sf = PinsScale();
            int w = Mathf.Clamp(Mathf.RoundToInt(CloseWidth * sf * sx), 8, shot.width);
            int h = Mathf.Clamp(Mathf.RoundToInt((CloseBelow + CloseAbove) * sf * sy), 8, shot.height);
            int x = Mathf.Clamp(Mathf.RoundToInt(head.x * sx) - w / 2, 0, shot.width - w);
            int y = Mathf.Clamp(Mathf.RoundToInt((head.y - CloseBelow * sf) * sy), 0, shot.height - h);
            Color[] cut = shot.GetPixels(x, y, w, h);
            int bw = Mathf.RoundToInt(CloseWidth * CloseZoom), bh = Mathf.RoundToInt((CloseBelow + CloseAbove) * CloseZoom);
            var pixels = new Color[bw * bh];
            for (int j = 0; j < bh; j++)
            {
                float fy = Mathf.Clamp((j + .5f) * h / bh - .5f, 0f, h - 1f);
                int y0 = (int)fy, y1 = Mathf.Min(y0 + 1, h - 1);
                float ty = fy - y0;
                for (int i = 0; i < bw; i++)
                {
                    float fx = Mathf.Clamp((i + .5f) * w / bw - .5f, 0f, w - 1f);
                    int x0 = (int)fx, x1 = Mathf.Min(x0 + 1, w - 1);
                    float tx = fx - x0;
                    Color low = Color.Lerp(cut[y0 * w + x0], cut[y0 * w + x1], tx), high = Color.Lerp(cut[y1 * w + x0], cut[y1 * w + x1], tx);
                    pixels[j * bw + i] = Color.Lerp(low, high, ty);
                }
            }
            big = new Texture2D(bw, bh, TextureFormat.RGB24, false);
            big.SetPixels(pixels);
            big.Apply();
            photos++;
            File.WriteAllBytes(Path.Combine(folder, name + ".png"), big.EncodeToPNG());
            Note($"{name}.png: her head close up at {CloseZoom:0}x a 1080p screen ({UiPins.Family()})");
        }
        finally
        {
            if (big != null) Destroy(big);
            Destroy(shot);
        }
    }

    // 16 Nov 2026 (round 1; the ledger's hole 7): in the talk, a person with a picture of their own (Grace, the Officer) wears it in
    // the disc, the notebook's picture of them (NotePhotos.PersonPicture: no profile of theirs has a drawn face yet), no letter over
    // it; a walk-in keeps their letter (the conversation lab's three).
    void TheirPicture(CustomerBrain who, string called)
    {
        ConversationUI talk = FindAnyObjectByType<ConversationUI>();
        string key = who != null ? NotePhotos.PersonKey(who.CustomerName) : NoteSubjects.Someone;
        Sprite drawn = talk != null ? talk.PortraitShown : null;
        Check(talk != null && key != NoteSubjects.Someone && drawn != null && talk.DiscLetter.Length == 0,
            $"in the talk {called} wears their own picture in the disc (\"{(drawn != null ? drawn.name : "none: a letter disc")}\"; the notebook's \"{key}\"), " +
            $"no letter over it (\"{(talk != null ? talk.DiscLetter : "")}\")");
    }

    // ...and the ticket born in that talk wears the very same picture in its ring (one person, one picture), read off both.
    IEnumerator SameFaceOnTheTicket(CustomerBrain who, string called)
    {
        TicketRailUI rail = FindAnyObjectByType<TicketRailUI>();
        JobTicket ticket = null;
        float by = Time.realtimeSinceStartup + 2f;
        while (Time.realtimeSinceStartup < by)
        {
            ticket = rail != null && who != null ? rail.Tickets.FirstOrDefault(t => t != null && t.Target == who) : null;
            if (ticket != null) break;
            yield return null;
        }
        ConversationUI talk = FindAnyObjectByType<ConversationUI>();
        Sprite inTalk = talk != null ? talk.PortraitShown : null, onTicket = ticket != null ? ticket.FaceShown : null;
        bool drawnFaces = who != null && who.Identity != null && who.Identity.Portrait != null;   // a profile's own faces change with the mood
        Check(ticket != null && onTicket != null && (inTalk == null || drawnFaces || inTalk == onTicket),
            $"{called}'s ticket wears the same picture in its ring (\"{(onTicket != null ? onTicket.name : "none")}\"" +
            (inTalk != null ? $"; the talk's \"{inTalk.name}\")" : "; the talk had closed)"));
    }

    // A photo at 1920 x 1080 (the screen's, resampled when the Game view is another size): what a 1080p player sees.
    IEnumerator Photo1080(string name)
    {
        yield return new WaitForEndOfFrame();
        Texture2D shot = ScreenCapture.CaptureScreenshotAsTexture();
        // Review 2: the words in this photo, measured (reads the shot only; never throws). 16 Nov 2026 (round 1): every label whole
        // as drawn and said once, or a FAILED check naming it (the café's first ticket read "Coffee…").
        WordsWholeAndOnce(name, ReviewScreen.Scan(shot, folder, name));
        Texture2D save = shot;
        if (shot.width != 1920 || shot.height != 1080)
        {
            RenderTexture target = RenderTexture.GetTemporary(1920, 1080, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear);   // the screenshot is already encoded: pass its bytes through (sRGB here washed the photos out)
            Graphics.Blit(shot, target);
            RenderTexture was = RenderTexture.active;
            RenderTexture.active = target;
            save = new Texture2D(1920, 1080, TextureFormat.RGB24, false);
            save.ReadPixels(new Rect(0f, 0f, 1920f, 1080f), 0, 0);
            save.Apply();
            RenderTexture.active = was;
            RenderTexture.ReleaseTemporary(target);
        }
        photos++;
        File.WriteAllBytes(Path.Combine(folder, name + ".jpg"), save.EncodeToJPG(90));
        if (save != shot) Destroy(save);
        Destroy(shot);
    }
}

