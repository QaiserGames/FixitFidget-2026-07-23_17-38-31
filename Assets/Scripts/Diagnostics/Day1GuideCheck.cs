using System;
using System.Collections;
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
// photographs the cards and the pins at each step, at 1920 x 1080:
//   1. the first screen: "You're Ace. ..." on the card, "You" over Ace, "WASD Move · E Use" in the strip;
//   2. a step along the counter on Ace's own legs (a scripted stick, as the café lab walks him): "You" goes; the strip
//      stays until he has walked a few metres and used E;
//   3. Grace at the counter: the talk card, her name pinned over her head (E's target), her patience bar over her at the
//      bar's size (UiPins.BarWidth x BarHeight: 72 x 9 px at BarScale 1.3), coloured by her patience; the card settles to
//      one line after ~6 s and comes back in full after ~10 s more;
//   4. in first person nothing is pinned (the crosshair has the name); a few metres more on foot; E for real (when the
//      Game view has the keyboard): the conversation, no card and no pins over it, the strip's movement words go; she's
//      heard and the camera taken;
//   5. the intake tray: the card says so ("✕ Pick up Grace's camera." since 2 Nov), and Day 1's pin says "Tray" over the camera;
//   6. picked up: "✕ Set the camera on the bench.", the pin over the bench;
//   7. set down on the bench; 8. worked on: the card over the bottom prompt near the work, no pins, no job number, the
//      mouse's tools line; stepped back;
//   9. Grace frustrated (her patience set low): the impatience card once, with her pin; reassured, it goes;
//  10. the Officer, if he comes in within the check's time: his talk card ("Day 1 · The Officer"), his coffee's first
//      steps (the drinks machine on the back bar, "Drinks" pinned over it, the cup stack in its close-up).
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
// 2 NOV 2026 (his decision D5 after the 1 Nov playtest: "One Now line (an icon and up to six words) plus one mark on the thing
// it names; nothing else bounces"; his answer a4: the overhead marks are hard to see). The check now holds, all through and at
// each step: every Now line at most six words (WordBudget.DayNowLine); every pin an icon and one word (a drink's own name
// excepted); the one mark (GuideMark) on the thing the line names, measured in pixels in both views (the camera on the tray,
// Grace's head, the mat while the camera is carried, the machine), only one at a time, hidden at the bench; the destination lit
// while carrying (the mat's mark in the world and the ring over it; Grace while her fixed camera would be in hand is the
// Stations lab's); the pins still; and from above the sweat drop, the burst and the tick over Grace at Juice's overhead size
// (80 px) for its overhead life (2.4 s), photographed close.
// 6 NOV 2026 (his pick N4 a: "Rings on things, discs on the floor at places, and the bench opens itself"; M07: "just highlight on
// the floor where the player should have to go so that when the player is there, they just know automatically, hey, you're at
// the right location"). The check now also holds the FLOOR DISC (GuideMark): off the staff's side, "Go behind the counter." puts
// it at the till's stand with no ring (02c); her camera on the tray puts it on the staff's side across from her tray (05e);
// carried, at the bench's stand, with the ring on the mat, the two landing on one sound (06c); at the bench it brightens and
// goes; set down, the bench opens itself (Builder B's lines in step 7, as he wrote them: the Day 1 card stands aside, ○ steps
// back, then "E Work on the camera") and in no frame of that close-up, the landing frame included, does the guide's disc or
// ring show, and the mark hears it open (ItemInspector.CloseUpOpened: so this lab needs B's branch merged); the
// Officer's coffee puts it at the machine's stand (11c), gone when Ace is there and in the machine's close-up; and, by the lab's
// hand, every place's disc (the back shelf and the thrift shelf too) sits on walkable floor (13-...). Each from above and in
// first person (the view turned onto it), on its spot, at screen size, and in the photo's pixels (its amber rim at four points);
// all through, the disc is only ever at the place the line names and never over a close-up. And (Builder D's N1 a: the selection
// starts where Ace looks now) with a cup in hand in the machine's close-up the line names the goal, "Pour Coffee for the Officer.",
// never "✕ Place the cup under ..." beside the machine's own "✕ Pour ...", and the ring is on his drink's cap there (12b).
// The repair itself is the bench's (Bench 3). Photos and report.txt go to Logs/UI/day1-guide-<time>/. Nothing is saved in
// the scene; the lab's save is the only file the game writes. Play mode ends by itself when it reports.
// ---------------------------------------------------------------------------
public sealed class Day1GuideCheck : PlayLab
{
    public const string PendingKey = "FixitFidget.Playtest4.Day1GuideCheck";

    protected override string Title => "Day 1's guide: the cards, the pins, the names and the bars - play check";
    protected override string Tag => "[Day 1 guide check]";

#if UNITY_EDITOR
    // Asked for by the editor (Playtest4UISteps) for this lab Play session: start once the scene is up.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void StartFromTheEditor()
    {
        if (PlayerPrefs.GetInt(PendingKey, 0) == 0) return;
        PlayerPrefs.DeleteKey(PendingKey);
        PlayerPrefs.Save();
        if (!CafeLab.Active)
        {
            Debug.LogWarning("[Day 1 guide check] The check was asked for outside a lab session; it only runs in the lab.");
            return;
        }
        var go = new GameObject("Day 1 guide check (this Play session only)");
        go.AddComponent<Day1GuideCheck>().folder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Logs", "UI",
            $"day1-guide-{DateTime.Now:yyyy-MM-dd_HHmmss}"));
    }
#endif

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
        pins = UiPins.Instance;
        Check(movement != null && interactor != null && view != null && carry != null && inspector != null && conversation != null,
            "Ace is in the scene, with his interactor, view, hands, bench and conversation");
        Check(guide != null && shop != null && pins != null, "the HUD has its guide, its controls strip and the pins over the café");
        if (movement == null || interactor == null || view == null || carry == null || inspector == null || conversation == null
            || guide == null || shop == null || pins == null) yield break;
        StartCoroutine(WatchTheQuietLine());   // 24 Oct 2026 (Days): the quiet moments' line, all through (judged at the end)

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
        yield return Until(() => guide.CardShowing && guide.CardText.Contains(TheGoal.Words), 15f,
            $"the first card says the goal (\"{TheGoal.Words}.\")");
        string first = guide.CardText;
        Check(first.Contains("Day 1 · Grace") && (first.Contains(DayOneGuideUI.FirstCard("Grace", true)) || first.Contains(DayOneGuideUI.FirstCard("Grace", false)))
              && (first.Contains(DayOneGuideUI.FirstAlso("Grace", true)) || first.Contains(DayOneGuideUI.FirstAlso("Grace", false))),
            $"...and who is on the way, in the guide's words: \"{Plain(first)}\"");
        string goalChip = NoteIcons.Tag(TheGoal.Chip);
        Check(!first.ToLowerInvariant().Contains("franchise") && (goalChip.Length > 0 ? first.Contains(goalChip) : !first.Contains(TheGoal.Chip)),
            goalChip.Length > 0 ? $"...the second café's picture before the goal ({TheGoal.Chip}), and no \"franchise\""
                                : $"...no \"franchise\"; the sheet has no {TheGoal.Chip} yet, so the goal is words alone (no tag drawn as letters)");
        bool staffSide = interactor.OnStaffSide || interactor.NearDrinks || interactor.IsAtBeverageStation;
        Check(staffSide != first.Contains("behind the counter"),
            $"\"behind the counter\" only when Ace isn't on the staff's side already (he is{(staffSide ? "" : "n't")})");
        Check(Mathf.Abs(guide.LineSize - DayOneGuideUI.FullSize) < .01f && DayOneGuideUI.FullSize >= 24f && DayOneGuideUI.TitleSize >= 20f,
            $"the step is drawn at {guide.LineSize:0} px (the rule: at least 24; the title {DayOneGuideUI.TitleSize:0}, at least 20)");
        // 2 Nov 2026 (the merged run): at 0.7 s "You" was still fading in (alpha 0.00) and up a moment later ("You" goes once
        // Ace moves passed, so it had been up before the walk); 26 Oct's afternoon run missed it the same way. A fade isn't a
        // fault: the check gives it a second to come up, as a player's first look would.
        yield return Until(() => pins.SelfShowing && pins.SelfText == DayOneGuideUI.SelfWords, 1f, "\"You\" is pinned over Ace");
        // 26 Oct 2026 (integration): why not, when it isn't (his Mac's afternoon run missed it once; the morning's passed).
        if (!(pins.SelfShowing && pins.SelfText == DayOneGuideUI.SelfWords))
        {
            CafeViewMode overheadView = interactor != null ? interactor.GetComponent<CafeViewMode>() : null;
            bool overhead = overheadView != null && overheadView.OverheadShown;
            Note($"...why not: its words \"{pins.SelfText}\", its alpha {pins.SelfAlpha:0.00}, the intro playing {UiPins.DayIntroPlaying}, " +
                 $"the overhead shown {overhead}, Ace at {(interactor != null ? interactor.transform.position : Vector3.zero)}");
        }
        // 20 Oct (builder T's strip): the walk key is an icon now, so the check compares against the same helper the strip uses.
        Check(DayOneGuideUI.MovementHintWanted && shop.ViewHint.Contains(ControlHints.Walk) && shop.ViewHint.Contains("Move") && shop.ViewHint.Contains("Use"),
            $"Day 1's controls strip says how to walk and use: \"{Plain(shop.ViewHint)}\"");
        yield return Photo1080("01-the-first-screen");

        // ---------- 2. a step along the counter (his own legs): "You" goes ----------
        Transform till = interactor.CounterStation != null ? interactor.CounterStation.StandPoint : null;
        StationInteractable bench = StationInteractable.All.FirstOrDefault(s => s != null && s.IsWorkSurface && s.StandPoint != null);
        Check(till != null && bench != null, "the counter and the repair bench have stand points");
        if (till == null || bench == null) yield break;
        bool youWasUp = pins.SelfShowing;
        Vector3 along = bench.StandPoint.position - till.position;
        along.y = 0f;
        yield return WalkTo(till.position + along.normalized * 1.2f, 6f);
        yield return WalkTo(till.position, 6f);
        yield return Frames(3);
        if (youWasUp) Check(!pins.SelfShowing, $"\"You\" goes once Ace moves (he walked {guide.WalkedOnDayOne:0.0} m)");
        Check(DayOneGuideUI.MovementHintWanted, "the strip's \"WASD Move · E Use\" stays until he has walked a few metres and used E");

        // ---------- 2b. 6 Nov 2026 (N4 a): off the staff's side, "Go behind the counter." with the disc at the till's stand ----------
        yield return TheCounterDisc(till);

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
            Check((guide.CardText.Contains("is on her way") || guide.CardText.Contains("Grace's coming")) && (guide.PinWho == grace.transform || !interactor.OnStaffSide),
                $"while she walks in, the card still says she's on her way, with the pin over her (or on the counter, away from it) (\"{Plain(guide.CardText)}\")");
            // 2 Nov 2026 (Round 2): the goal's picture is the full card's; the settled line is a step, and wears none.
            if (guide.CardCompact)
                Check(guide.NowChip != TheGoal.Chip && !guide.CardText.Contains(TheGoal.Chip),
                    $"...settled, the line is the step alone, no goal chip (\"{Plain(guide.NowText)}\", chip \"{guide.NowChip}\")");
        }
        yield return Until(() => grace == null || grace.CanHearIntake, 150f, "she reaches the counter");
        if (!lastWait || grace == null) yield break;
        if (!interactor.BehindCounter) PutAce(till.position, till.eulerAngles.y);
        string talk = DayOneGuideUI.TalkWords("Grace", false, false);
        yield return Until(() => guide.CardText.Contains(talk), 5f, $"the card: \"{talk}\"");
        Check(guide.PinLabel == "Grace" && guide.PinWho == grace.transform, "Day 1's pin is on Grace");
        // The name fades in as the guide's pin fades out (an eighth of a second each): judged once they have, not mid-way
        // (11 Oct: one run of three judged it 4 frames in, both pins still crossing).
        yield return Await(() => pins.FocusShowing && pins.FocusText == "Grace" && !pins.GuideShowing, 1.5f);
        Check(pins.FocusShowing && pins.FocusText == "Grace" && !pins.GuideShowing,
            "her name is pinned over her head (what E talks to), one pin: the guide's own stands aside for the name");
        Rect name = pins.FocusOnScreen;
        Vector3 head = Camera.main.WorldToScreenPoint(Barks.HeadPointOf(grace.transform));
        Check(name.yMin >= head.y - 1f && Mathf.Abs(name.center.x - head.x) < name.width, $"...above her head ({name.yMin:0} px up; her head point {head.y:0})");
        Check(Mathf.Abs(pins.FocusTextSize - UiPins.NameSize) < .01f,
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

        // The card stays: settled to one line after ~6 s, back in full after ~10 s more with no progress.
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

        // In first person the name is the crosshair's (as it always was): nothing pinned; the mark is on her in both views (2 Nov).
        yield return MarkOn("Grace at the counter", grace.transform, null, null, "03b-the-mark-on-grace");
        view.SetFirstPerson(true);
        yield return Seconds(1.6f);
        Check(!pins.FocusShowing, "in first person no name is pinned (the crosshair has it)");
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
        int take = conversation.Replies.ToList().FindIndex(r => r.Kind == ReplyKind.Accept);
        Check(take >= 0, $"a reply takes the job ({string.Join(" | ", conversation.ReplyTexts)})");
        if (take < 0) yield break;
        conversation.ChooseReply(take);
        yield return Until(() => grace == null || grace.WasAccepted, 3f, "Ace takes her camera");
        for (int i = 0; i < 8 && conversation.InConversation; i++)
        {
            conversation.Advance();
            yield return Seconds(.4f);
        }
        yield return Until(() => !conversation.InConversation, 12f, "the conversation closes");
        if (grace == null) yield break;

        // ---------- 5. the intake tray ----------
        yield return Until(() => grace.ActiveJob != null, 10f, "her camera comes out on the intake tray");
        JobBase camera = grace != null ? grace.ActiveJob : null;
        if (camera == null) yield break;
        yield return Until(() => guide.CardText.Contains($"{ControlHints.Interact} Pick up Grace's camera"), 6f, "the card: pick her camera up (2 Nov 2026: six words, the device by one word)");
        Check(!guide.CardText.Contains("shelf") && !guide.CardText.Contains("Press ") && !guide.CardText.Contains("intake tray"),
            $"...in those words, the button as its icon: \"{Plain(guide.CardText)}\"");
        // 26 Oct 2026 (Icons on notes): a guided step with its button's icon wears no note chip (never two icons in one line).
        Check(guide.NowChip == "", $"...and no note chip (\"{guide.NowChip}\")");
        Check(guide.PinLabel == FocusNameUI.TrayName && guide.PinWho == null
              && (guide.PinPoint - FocusNameUI.TopOf(camera.gameObject)).magnitude < .6f, $"Day 1's pin says \"{FocusNameUI.TrayName}\", over the camera on it");
        if (PadInput.IconsAvailable)
            Check(guide.PinIcon == NoteIcons.ItemCamera, $"...wearing the camera's picture (\"{guide.PinIcon}\"): an icon and one word");
        PutAce(bench.StandPoint.position, bench.StandPoint.eulerAngles.y);   // a step away: nothing in reach, so the pin shows alone
        yield return Seconds(.6f);
        Check(pins.GuideShowing && pins.GuideText == FocusNameUI.TrayName, "...on screen, from across the café");
        // 2 Nov 2026 (D5): the one mark sits on the camera, from above and in first person.
        yield return MarkOn("the camera on the tray", null, camera.transform, null, "05d-the-mark-on-the-camera");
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
        // 6 Nov 2026 (N4 a): the tray as a place: the disc on the counter's staff side, across from her camera's tray.
        Check(guide.PlaceKind == GuideMark.Place.Tray, $"the Now line's place is the intake tray (\"{Plain(guide.NowText)}\": {guide.PlaceKind})");
        yield return DiscAt("her camera on the tray: the tray", GuideMark.Place.Tray, guide.FloorOf(GuideMark.Place.Tray, camera), "05e-the-disc-at-the-tray");

        // ---------- 6. picked up ----------
        PutAce(till.position, till.eulerAngles.y);
        yield return Frames(3);
        ItemInteractable item = camera.GetComponentInChildren<ItemInteractable>();
        Check(item != null, "the camera can be picked up");
        if (item == null) yield break;
        // 6 Nov 2026 (N4 a): the mark's sounds before the pickup (the ring to the mat and the disc to the bench land together).
        GuideMark before = GuideMark.Instance;
        int soundsBefore = before != null ? before.Sounds : 0, popsBefore = before != null ? before.Pops : 0, discsBefore = before != null ? before.DiscPops : 0;
        item.Interact(interactor);
        yield return Until(() => carry.Contains(camera), 3f, "Ace picks the camera up (as E on it does)");
        // Grace is still within E's reach on her way to a seat: E must not give her the camera straight back unfixed (playtest
        // 4 run 2, the first hour's #2: "[E] Hand it back (Rejected)" under this very card, one press from "Never again").
        yield return Frames(3);
        string prompt = interactor.CurrentPrompt ?? "";
        Check(!grace.JobReady && !prompt.Contains("Hand it back") && !prompt.Contains("unfixed"),
            $"...and E won't give it straight back to her unfixed (the bottom line: \"{(prompt.Length > 0 ? prompt : "nothing")}\")");
        // Checklist v2 §5.7: on the carry step the intake tray doesn't offer it back either; the line shows only "In hand".
        Check(!prompt.Contains(DropInteractable.IntakeTrayWords) && !prompt.Contains(DropInteractable.PutBackWords)
              && Plain(shop.PromptLine).Contains("In hand"),
            $"...nor does the intake tray (the line: \"{Plain(shop.PromptLine)}\")");
        yield return Until(() => guide.CardText.Contains($"{ControlHints.Interact} Set the camera on the bench"), 4f, "the card: set it on the bench (2 Nov 2026: six words)");
        Check(guide.PinLabel == FocusNameUI.BenchName, $"Day 1's pin: \"{FocusNameUI.BenchName}\"");
        yield return Seconds(.6f);
        Check(pins.GuideShowing && pins.GuideText == FocusNameUI.BenchName, "...over the bench, where it is from the counter");
        // 2 Nov 2026 (D5; N034 "we need to know where exactly to put it down"): the destination lights while carrying: the
        // camera's own place on the mat is marked in the world (BenchGlow) and the one ring on the screen sits on it.
        Check(BenchGlow.PutDownShowing, "carried, the camera's place on the mat is marked in the world (BenchGlow's put-down mark)");
        // 6 Nov 2026 (N4 a; M07 "So we then know where the bench is rather than just saying bench"): a disc on the floor where Ace
        // stands at the bench, the ring on the mat; the two came out on the same change, with one sound.
        GuideMark after = GuideMark.Instance;
        if (after != null)
            Check(after.DiscPops == discsBefore + 1 && after.Sounds - soundsBefore == after.Pops - popsBefore,
                $"picked up, the disc came out at the bench with the ring's landing: {after.Sounds - soundsBefore} sound(s) for {after.Pops - popsBefore} ring landing(s) and {after.DiscPops - discsBefore} disc (one change, one sound)");
        Check(guide.PlaceKind == GuideMark.Place.Bench, $"...the Now line's place is the bench ({guide.PlaceKind})");
        yield return DiscAt("the camera in hand: the bench", GuideMark.Place.Bench, bench.StandPoint.position, "06c-the-disc-at-the-bench");
        yield return MarkOn("the camera's place on the mat", null, null, BenchGlow.PutDownPoint, "06b-the-mark-on-the-mat");
        yield return Photo1080("06-carry-it-to-the-bench");

        // ---------- 7. on the bench ----------
        PutAce(bench.StandPoint.position, bench.StandPoint.eulerAngles.y);
        yield return Frames(3);
        // 6 Nov 2026 (N4 a): "when the player is there, they just know automatically, hey, you're at the right location": on the
        // disc, it brightens once and goes, and stays gone while he's there.
        GuideMark there = GuideMark.Instance;
        yield return Await(() => there != null && there.DiscArrived && !there.DiscShowing, 1.5f);
        Check(there != null && there.DiscArrived && !there.DiscShowing && there.DiscArrivals > 0,
            $"standing at the bench, the disc has done its job: it brightened and went ({(there != null ? there.DiscArrivals : 0)} arrival(s))");
        // 7 Nov 2026 (N4 a, with Builder B's bench opening itself). The nine lines from bench.Interact on are B's, from his report
        // (5.1), as he wrote them. Around them: every frame that close-up is up is read once it is drawn (WatchTheBenchOpen), for
        // the guide's disc and ring, from the landing frame on; and the mark must have heard it open (B's ItemInspector.CloseUpOpened).
        GuideMark heard = GuideMark.Instance;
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
        yield return Until(() => guide.CardText.Contains($"{ControlHints.Interact} Work on the camera"), 4f, "the card: E at the bench works on it (2 Nov 2026: four words)");
        watchingTheBench = false;
        Check(benchFrames > 0 && benchFramesMarked == 0,
            $"...over the close-up that opened by itself nothing of the guide's showed, from its first frame: no disc, no ring ({benchFramesMarked} of {benchFrames} frames)");
        Check(heard != null && heard.CloseUpsHeard > heardBefore,
            $"...and the mark heard it open (ItemInspector.CloseUpOpened: {(heard != null ? heard.CloseUpsHeard - heardBefore : 0)} heard)");
        Check(guide.PlaceKind == GuideMark.Place.Bench && (GuideMark.Instance == null || !GuideMark.Instance.DiscShowing),
            "...the place is still the bench, and Ace is at it: no disc under him");
        Check(!BenchGlow.PutDownShowing, "set down, the mark on the mat is gone");
        yield return MarkOn("the camera on the bench", null, camera.transform, null, "07b-the-mark-on-the-bench");
        // Within a second (15 Oct: four frames at 15 fps caught the green pin giving way to the name as it faded in).
        for (float until = Time.realtimeSinceStartup + 1f; !(pins.FocusShowing || pins.GuideShowing) && Time.realtimeSinceStartup < until;) yield return null;
        Check(pins.FocusShowing || pins.GuideShowing, $"a pin over it says what it is (\"{(pins.FocusShowing ? pins.FocusText : pins.GuideText)}\")");
        Check(!(pins.FocusShowing && pins.GuideShowing && pins.FocusOnScreen.Overlaps(pins.GuideOnScreen)),
            $"...one pin, not two on each other (the name \"{pins.FocusText}\"{(pins.GuideShowing ? ", the green pin \"" + pins.GuideText + "\"" : "")})");
        yield return Photo1080("07-on-the-bench");

        // ---------- 8. at the bench ----------
        Check(interactor.WorkOn(camera.GetComponentInChildren<ItemInteractable>()), "E on it at the bench brings it into the close-up");
        yield return Until(() => inspector.IsHoldingItem, 3f, "...the close-up is up");
        yield return Seconds(1.6f);
        // Checklist v2 §5.6: no guide card at the bench; the bench's own card names her and the step's tool glows.
        Check(!guide.CardShowing, "at the bench there is no guide card: the bench's card and the glow are the guide");
        Check(BenchCards.Showing && BenchCards.JobLine.StartsWith("Grace:"), $"...the bench's card names her: \"{BenchCards.JobLine}\" / \"{BenchCards.CurrentVerb}\"");
        Check(BenchGlow.GlowingTool != null && BenchCards.CurrentStep != null && BenchGlow.GlowingTool.tool == BenchCards.CurrentStep.tool,
            $"...and the step's tool glows in its stand ({(BenchGlow.GlowingTool != null ? BenchGlow.GlowingTool.displayName : "nothing glows")})");
        Check(BenchGlow.SeatRinged && BenchGlow.RingsShowing >= 1, $"...with the beacon on the screen at its seat ({BenchGlow.RingsShowing} rings)");
        Check(pins.AllHidden, "no pins over the close-up");
        Check(GuideMark.Instance == null || !GuideMark.Instance.Showing, "no guide mark over the close-up (the bench's glow is the mark there)");
        Check(GuideMark.Instance == null || !GuideMark.Instance.DiscShowing, "no floor disc over the close-up (6 Nov 2026: it goes when the close-up opens)");
        JobMarker[] markers = FindObjectsByType<JobMarker>(FindObjectsInactive.Exclude);
        Check(markers.All(m => m.LabelText.Length == 0), $"no job number anywhere ({markers.Length} job tags up in the café)");
        Check(!markers.Any(m => m.TagShowing && m.GetComponentInParent<JobBase>(true) == inspector.FocusedItem), "no tag over the device on the mat");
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
        yield return Photo1080("08-at-the-bench");
        inspector.StepBack();
        yield return Until(() => !inspector.IsHoldingItem, 3f, "...and right-click with bare hands puts it down and steps back");
        yield return Seconds(1.4f);

        // ---------- 9. the first frustrated customer ----------
        yield return Impatience(grace);

        // ---------- 9b. "Let me focus" takes a hold (1 Nov 2026) ----------
        yield return FocusTakesAHold(grace);

        // ---------- 10. the Officer's coffee, if he comes in within the check's time ----------
        yield return TheOfficer(grace, till);

        // ---------- 10b. 6 Nov 2026 (N4 a): every place's disc, by the lab's hand (the back shelf and the thrift shelf too) ----------
        yield return EveryPlace();

        // ---------- 11. the quiet moments' line (24 Oct 2026; Designer P's §2.1 and §6.7), watched all through ----------
        Check(waitingWhileNeeded == 0, $"no waiting job on the Now line while anyone needed Ace ({waitingWhileNeeded} of {quietSamples} samples)");
        Check(findEarly == 0, $"the thrift find's line never came before Grace's visit was over ({findEarly} samples)");
        Check(quietBadWords == 0, $"every waiting job's line kept to {WordBudget.DayNowLine} words, the buttons as icons ({quietBadWords} over)");
        Note(quietSamples > 0 ? $"a waiting job was on the line in {quietSamples} samples (the last: \"{Plain(quietLast)}\")"
                              : "no waiting job came up while the check watched (Day 1's come once Grace's visit is over)");

        // ---------- 12. 2 Nov 2026 (D5), watched all through: six words a line, one word a pin, one mark ----------
        Check(longLines.Count == 0, $"every Now line kept to {WordBudget.DayNowLine} words ({lineSamples} samples; over: {(longLines.Count == 0 ? "none" : string.Join(" | ", longLines))})");
        Check(longPins.Count == 0, $"every pin was an icon and one word ({pinSamples} samples; over: {(longPins.Count == 0 ? "none" : string.Join(" | ", longPins))})");
        Check(bobSamples == 0, $"no pin bobbed ({bobSamples} samples moved while its thing stood still)");
        Note($"the mark was up in {markSamples} of {lineSamples} samples, and landed on a new thing {(GuideMark.Instance != null ? GuideMark.Instance.Pops : 0)} times (its pop sounded each time)");
        // 6 Nov 2026 (N4 a): the disc only ever at the place the line names, and never over a close-up.
        Check(discWrongPlace == 0 && discOverCloseUp == 0,
            $"the floor disc was only ever at the place the Now line named ({discWrongPlace} samples elsewhere) and never over a close-up ({discOverCloseUp}); up in {discSamples} samples, " +
            $"it came out {(GuideMark.Instance != null ? GuideMark.Instance.DiscPops : 0)} times, {(GuideMark.Instance != null ? GuideMark.Instance.Sounds : 0)} sounds in all for the ring and the disc");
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
    // the frame is drawn (the mark places itself as the canvases draw, so the landing frame itself is read too): the guide's disc
    // and its ring there. B: "A disc that hides on CloseUpOpened (or while ItemInspector.Working) never shows for a frame over the
    // close-up."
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
            GuideMark mark = GuideMark.Instance;
            if (mark != null && (mark.DiscShowing || mark.Showing)) benchFramesMarked++;
        }
    }

    // 2 Nov 2026 (D5): every Now line at most six words (the step in full and the settled line alike), every pin an icon and one
    // word (a drink's own name may be two: it is the name on its cap), the pins still, the one mark counted.
    int lineSamples, pinSamples, markSamples, bobSamples;
    readonly System.Collections.Generic.List<string> longLines = new(), longPins = new();
    string pinWas = ""; Rect pinRectWas; Vector3 pinThingWas;

    int discSamples, discWrongPlace, discOverCloseUp;

    void WatchTheGrammar()
    {
        // 6 Nov 2026 (N4 a): the floor disc, whenever it shows (the lab's own hand on it aside: EveryPlace).
        GuideMark disc = GuideMark.Instance;
        if (disc != null && disc.DiscShowing && !labHoldsTheDisc)
        {
            discSamples++;
            if (guide != null && (disc.DiscPlace != guide.PlaceKind || (disc.DiscPoint - guide.PlacePoint).sqrMagnitude > .25f)) discWrongPlace++;
            if (inspector != null && inspector.IsHoldingItem || interactor != null && interactor.InCloseUp) discOverCloseUp++;
        }
        if (guide == null || !guide.CardShowing || guide.NightLine) return;
        lineSamples++;
        string line = guide.NowText;
        if (line.Length > 0 && WordBudget.Over(line, WordBudget.DayNowLine) && longLines.Count < 8 && !longLines.Contains(Plain(line))) longLines.Add(Plain(line));
        if (GuideMark.Instance != null && GuideMark.Instance.Showing) markSamples++;
        if (pins == null) return;
        foreach (string pin in new[] { pins.GuideShowing ? pins.GuideText : "", pins.FocusShowing ? pins.FocusText : "" })
        {
            if (pin.Length == 0) continue;
            pinSamples++;
            if (WordBudget.Words(pin) > 1 && !IsDrinkName(pin) && longPins.Count < 8 && !longPins.Contains(pin)) longPins.Add(pin);
        }
        // Still: the guide's pin over a thing that hasn't moved keeps its place on the screen (it bobbed 3 px until 2 Nov).
        if (pins.GuideShowing && pins.GuideWho == null)
        {
            Rect now = pins.GuideOnScreen;
            if (pins.GuideText == pinWas && (pins.GuidePoint - pinThingWas).sqrMagnitude < 1e-6f && Mathf.Abs(now.yMin - pinRectWas.yMin) > .5f
                && Mathf.Abs(now.xMin - pinRectWas.xMin) < .5f && CameraStill()) bobSamples++;
            pinWas = pins.GuideText; pinRectWas = now; pinThingWas = pins.GuidePoint;
        }
        else pinWas = "";
    }

    Vector3 camWas; Quaternion camRotWas;
    bool CameraStill()
    {
        Camera cam = Camera.main;
        if (cam == null) return false;
        bool still = (cam.transform.position - camWas).sqrMagnitude < 1e-6f && Quaternion.Angle(cam.transform.rotation, camRotWas) < .01f;
        camWas = cam.transform.position;
        camRotWas = cam.transform.rotation;
        return still;
    }

    static bool IsDrinkName(string words)
    {
        foreach (DrinkDefinition drink in Resources.FindObjectsOfTypeAll<DrinkDefinition>())
            if (drink != null && drink.drinkName == words) return true;
        return false;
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
        yield return Until(() => guide.ImpatienceShowing, 3f, "someone waiting on Ace gets frustrated (the sweat drop): one card says what to do");
        if (lastWait)
        {
            string text = guide.CardText;
            Check(text.Contains(DayOneGuideUI.ImpatientTitle) && text.Contains(DayOneGuideUI.ReassureWords("Grace")),
                $"...in the guide's words: \"{Plain(text)}\"");
            yield return Seconds(.4f);   // the pin fades in (UiPins.FadeRate): judge it once it has
            Check((pins.GuideShowing && pins.GuideText == "Grace") || (pins.FocusShowing && pins.FocusText == "Grace"), "...with her name pinned over her");
            if (pins.GuideShowing && pins.GuideText == "Grace")
                Check(Mathf.Abs(pins.GuideTextSize - UiPins.PinTextSize) < .01f, $"...Day 1's pin at {pins.GuideTextSize:0} px, the family's {UiPins.PinTextSize:0}");
            // (a4) her sweat drop from above is Juice's overhead size, for its overhead life: measured FIRST (fix 2, 2 Nov 2026: the
            // drop popped the moment her patience fell, at the card; the mark's two-view measure took 3.3 s, and a 2.4 s badge
            // was gone when the lab looked: "saw """), then (D5) the one mark is on her.
            yield return Badge(grace.transform, "Drop", "her sweat drop");
            yield return MarkOn("Grace, impatient", grace.transform, null, null, null);
            yield return Photo1080("09-getting-impatient");
            yield return CloseOnHead("09b-patience-bar-close-impatient", grace.transform);
            // Furious (under 12 %): the burst, the mark he could not see at F0282 (a4).
            left.SetValue(grace, max * .11f);
            yield return Badge(grace.transform, "Burst", "her burst");
            yield return CloseOnHead("09d-the-burst-close", grace.transform);
            grace.Reassure();   // what E beside her does (CustomerInteractable)
            yield return Until(() => DayOneGuideUI.ReassuredOnce && !guide.ImpatienceShowing, 3f, "reassured: the card goes, and won't come back this session");
            yield return Badge(grace.transform, "Tick", "the tick for reassuring her");
            yield return CloseOnHead("09e-the-tick-close", grace.transform);
        }
        if (grace != null) left.SetValue(grace, was);   // as she was, so the rest isn't about her leaving
    }

    // ---------- 2 Nov 2026 (D5): the mark, the badges, the words ----------

    // The one mark (GuideMark) sits on `person`'s head, or on `thing` (its drawn middle), or on `point` (the thing the Now line
    // names), in pixels, from above and then in first person (the thing on the screen there, or a note why not), with a photo
    // of the first. The view is put back.
    IEnumerator MarkOn(string what, Transform person, Transform thing, Vector3? point, string photo)
    {
        GuideMark mark = GuideMark.Instance;
        yield return Await(() => (mark = GuideMark.Instance) != null && mark.Showing, 1.5f);
        foreach (bool firstPerson in new[] { false, true })
        {
            if (firstPerson)
            {
                view.SetFirstPerson(true);
                yield return Seconds(1.6f);
            }
            string viewName = firstPerson ? "first person" : "from above";
            mark = GuideMark.Instance;
            Vector3 world = person != null ? Barks.HeadPointOf(person) : thing != null ? DeviceBounds.Centre(thing.gameObject) : point ?? Vector3.zero;
            Vector3 s = Camera.main != null ? Camera.main.WorldToScreenPoint(world) : new Vector3(0f, 0f, -1f);
            bool onScreen = s.z > 0f && s.x >= 0f && s.y >= 0f && s.x <= Screen.width && s.y <= Screen.height;
            if (!onScreen)
            {
                Note($"{what}, {viewName}: the thing isn't on the screen from here, so the mark isn't measured ({(mark != null && mark.Showing ? "the mark shows" : "no mark")})");
                Check(mark == null || !mark.Showing, $"{what}, {viewName}: off the screen, no ring is drawn");
            }
            else
            {
                float sf = PinsScale();
                bool on = mark != null && mark.Showing;
                float off = on ? ((Vector2)s - mark.ScreenCentre).magnitude : float.PositiveInfinity;
                Check(on && off <= 3f * sf,
                    $"{what}, {viewName}: the one mark's ring is centred on it ({(on ? $"{off / sf:0.0} px off" : "no ring")})");
                if (on)
                    Check(mark.ScreenRadius >= (GuideMark.MinRadius - GuideMark.BreathGrow) * sf && mark.ScreenRadius <= (GuideMark.MaxRadius + GuideMark.BreathGrow + GuideMark.Stroke) * sf * GuideMark.PopFrom,
                        $"...at screen size: a ring of {mark.ScreenRadius / sf:0} px radius at 1080p (the rule: {GuideMark.MinRadius:0} to {GuideMark.MaxRadius:0})");
                if (on && person != null) Check(mark.Who == person, "...and it is pinned to them, not to a point they were at");
                if (on && thing != null) Check(mark.Follow == thing, "...and it follows the thing itself, not a point it was at");
            }
            if (!firstPerson && photo != null) yield return Photo1080(photo);
            if (firstPerson)
            {
                view.SetFirstPerson(false);
                yield return Seconds(1.6f);
            }
        }
    }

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
        float sf = PinsScale();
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
            yield return Until(() => guide.CardText.Contains("Day 1 · " + ahead.CustomerName)
                                     && guide.CardText.Contains("Officer is waiting too"), 5f,
                $"{ahead.CustomerName} reached the counter before him, so E talks to {ahead.CustomerName} first: the card names them, and the Officer as waiting too");
            Check(interactor.CurrentPrompt != null && interactor.CurrentPrompt.Contains(ahead.CustomerName),
                $"...and the bottom line agrees: \"{interactor.CurrentPrompt}\"");
            yield return Photo1080("10a-heard-first-the-card-agrees");
            Note($"{ahead.CustomerName} was sent home, to leave the Officer first in line");
            ahead.ForceRemove();
            yield return Frames(4);
        }
        else Note("nobody reached the counter before the Officer this run: the card following E to someone else isn't checked");
        string talk = DayOneGuideUI.TalkWords("the Officer", false, true);
        yield return Until(() => guide.CardText.Contains("Day 1 · The Officer") && guide.CardText.Contains(talk), 5f,
            $"the Officer at the counter: his own card (\"{talk}\")");
        // 7 Nov 2026 (run 4 on his Mac): a pin fades in over an eighth of a second (UiPins.FadeRate), so four frames left it at the
        // edge of "showing"; waited for, up to a second.
        yield return Until(() => (pins.FocusShowing && pins.FocusText == officer.CustomerName) || (pins.GuideShowing && pins.GuideText == officer.CustomerName), 1f,
            "his name is pinned over him");
        yield return Photo1080("10-the-officer-at-the-counter");

        conversation.Begin(officer);
        yield return Frames(2);
        conversation.Advance();
        yield return Until(() => conversation.RepliesShowing, 10f, "his order, then Ace's replies");
        if (!lastWait) yield break;
        int take = conversation.Replies.ToList().FindIndex(r => r.Kind == ReplyKind.Accept);
        if (take < 0) { Check(false, $"a reply takes his order ({string.Join(" | ", conversation.ReplyTexts)})"); yield break; }
        conversation.ChooseReply(take);
        for (int i = 0; i < 8 && conversation.InConversation; i++)
        {
            conversation.Advance();
            yield return Seconds(.4f);
        }
        yield return Until(() => !conversation.InConversation, 12f, "...taken, and the conversation closes");
        yield return Until(() => guide.CardText.Contains("the drinks machine"), 5f, "the card: go to the drinks machine (2 Nov 2026: five words)");
        Check(guide.PinLabel == FocusNameUI.DrinksName, "Day 1's pin: \"Drinks\", over the machine");
        if (PadInput.IconsAvailable)
            Check(guide.PinIcon == NoteIcons.Machine && guide.NowChip == NoteIcons.Machine, $"...wearing the machine's chip, as the line does (\"{guide.PinIcon}\", \"{guide.NowChip}\")");
        yield return Seconds(.6f);
        yield return MarkOn("the drinks machine", null, null, guide.MarkPoint, "11b-the-mark-on-the-machine");
        // 6 Nov 2026 (N4 a): the machine is a place as well as the thing used: the ring on it, the disc where Ace stands at it.
        StationInteractable drinks = interactor.DrinksStation;
        Check(guide.PlaceKind == GuideMark.Place.Machine, $"the Now line's place is the drinks machine ({guide.PlaceKind})");
        if (drinks != null && drinks.StandPoint != null)
            yield return DiscAt("his coffee: the drinks machine", GuideMark.Place.Machine, drinks.StandPoint.position, "11c-the-disc-at-the-machine");
        yield return Photo1080("11-his-coffee-the-drinks-machine");

        if (drinks == null || drinks.StandPoint == null) { Note("the drinks machine has no stand point here"); yield break; }
        PutAce(drinks.StandPoint.position, drinks.StandPoint.eulerAngles.y);
        yield return Frames(4);
        GuideMark atMachine = GuideMark.Instance;
        yield return Await(() => atMachine != null && atMachine.DiscArrived && !atMachine.DiscShowing, 1.5f);
        Check(atMachine != null && atMachine.DiscArrived && !atMachine.DiscShowing, "standing at the machine, its disc has gone (he's there)");
        interactor.EnterStation(drinks);
        yield return Seconds(1.6f);
        Check(interactor.IsAtBeverageStation && guide.CardText.Contains("Take a cup from the stack"), $"in its close-up the card says to take a cup: \"{Plain(guide.CardText)}\"");
        Check(GuideMark.Instance == null || !GuideMark.Instance.Showing, "no guide mark in the machine's close-up (the machine has its own light)");
        Check(GuideMark.Instance == null || !GuideMark.Instance.DiscShowing, "...and no floor disc in it");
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
    // picture before it: the machine's own line says "✕ Pour <whatever is selected>"), and the ring is on his drink's cap, the one
    // ring over the drinks close-up (the calls page: "her drink's cap wears the mark, like everything the Now line names"); no disc.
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
        string pour = DayOneGuideUI.PourWords(who.WantedDrinkName, DayOneGuideUI.Called(who));
        yield return Until(() => guide.NowText == pour || guide.CardText.Contains(pour), 4f, $"a cup in hand, the Now line names the goal, not the button: \"{pour}\"");
        Check(!guide.CardText.Contains("Place the cup under") && !WordBudget.Over(pour, WordBudget.DayNowLine)
              && (!PadInput.IconsAvailable || guide.NowChip == JobTicket.DrinkIconName(who.WantedDrink)),
            $"...in at most {WordBudget.DayNowLine} words with his drink's picture (\"{guide.NowChip}\"), never \"✕ Place the cup under ...\" beside the machine's own \"✕ Pour ...\"");
        BeverageSlot slot = FindObjectsByType<BeverageSlot>(FindObjectsInactive.Exclude).FirstOrDefault(section => section != null && section.drink == who.WantedDrink);
        BeveragePaddleMotion paddle = slot != null ? FindObjectsByType<BeveragePaddleMotion>(FindObjectsInactive.Exclude).FirstOrDefault(m => m != null && m.slot == slot) : null;
        if (paddle == null) Note($"no paddle for {who.WantedDrinkName} on this machine: the ring on its cap isn't measured");
        else
        {
            GuideMark mark = null;
            yield return Await(() => (mark = GuideMark.Instance) != null && mark.Showing && mark.Follow == paddle.transform, 2f);
            Vector3 s = Camera.main != null ? Camera.main.WorldToScreenPoint(DeviceBounds.Centre(paddle.gameObject)) : new Vector3(0f, 0f, -1f);
            float sf = PinsScale();
            bool on = mark != null && mark.Showing && mark.Follow == paddle.transform;
            float off = on ? ((Vector2)s - mark.ScreenCentre).magnitude : float.PositiveInfinity;
            Check(on && off <= 3f * sf && guide.MarkOverDrinks,
                $"...and over the close-up the ring is on his {who.WantedDrinkName}'s cap ({(on ? $"{off / sf:0.0} px off its middle" : "no ring on it")}), whatever is selected");
            Check(GuideMark.Instance == null || !GuideMark.Instance.DiscShowing, "...and no floor disc over the close-up");
            yield return Photo1080("12b-the-ring-on-his-drinks-cap");
        }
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
        // A hold: the ring fills beside her head, then it takes, once.
        PadHold(new GamepadState().WithButton(GamepadButton.South));
        yield return Seconds(PlayerInteractor.FocusHoldSeconds * .5f);
        float midway = interactor.HoldProgress, ring = HoldRing.Fill;
        Check(midway > .2f && midway < .9f && ring > .2f && HoldRing.Who == grace.transform,
            $"halfway through the hold the ring beside her head is filling ({ring:P0}; the hold at {midway:P0})");
        yield return Photo1080("09c-hold-to-ask-for-quiet");
        yield return Until(() => !grace.CanRequestFocus && run.Quiet, PlayerInteractor.FocusHoldSeconds + 1f, "held long enough, the request goes through: she goes quiet");
        PadRelease();
        yield return Frames(3);
        Check(HoldRing.Fill <= 0f, "the ring is gone");
        string after = interactor.CurrentPrompt ?? "";
        Check(!after.Contains("quiet"), $"the hold's words are gone with it: \"{after}\"");
        setPad?.Invoke(null, new object[] { false });   // the pad's press switched the words; the check keeps the keyboard's
    }

    // ---------- 6 Nov 2026 (N4 a): the floor disc at places ----------
    //
    // His words (M07): "like in Grand Theft Auto, the floor itself is highlighting in a circle ... So we then know where the bench is
    // rather than just saying bench"; "just highlight on the floor where the player should have to go so that when the player is
    // there, they just know automatically, hey, you're at the right location". The disc lies where Ace stands to use the place the
    // Now line names; it is checked from above and in first person, at screen size, on its spot, and in the photo's pixels (its
    // amber rim at its four points); it goes when he stands on it and when the close-up opens.

    Vector3 awayFromTheCounter;   // the customers' side, a step back from the counter (2b)
    bool labHoldsTheDisc;          // EveryPlace has the disc in hand: the grammar watch leaves it be

    // Day 1, Ace off the staff's side: "Go behind the counter." with the disc at the till's stand and no ring; back behind it, gone.
    IEnumerator TheCounterDisc(Transform till)
    {
        CounterQueue queue = FindAnyObjectByType<CounterQueue>();
        Transform slot = queue != null && queue.SlotCount > 0 ? queue.SlotPoint(0) : null;
        if (slot == null || till == null) { Note("no queue slot or till here: the counter's disc isn't checked"); yield break; }
        Vector3 back = slot.forward;
        back.y = 0f;
        if (back.sqrMagnitude < 1e-4f) back = Vector3.back;
        back.Normalize();
        awayFromTheCounter = slot.position - back * 1.6f;
        GuideMark mark = GuideMark.Instance;
        int sounds = mark != null ? mark.Sounds : 0, discs = mark != null ? mark.DiscPops : 0;
        PutAce(awayFromTheCounter, YawTo(awayFromTheCounter, till.position));
        yield return Until(() => guide.PlaceKind == GuideMark.Place.Counter, 4f, "off the staff's side, the Now line's place is the counter");
        if (!lastWait) { PutAce(till.position, till.eulerAngles.y); yield break; }
        Check(guide.CardText.Contains("Go behind the counter"), $"...in its words: \"{Plain(guide.CardText)}\"");
        yield return DiscAt("\"Go behind the counter.\": the till's stand", GuideMark.Place.Counter, till.position, "02c-the-disc-at-the-counter");
        mark = GuideMark.Instance;
        if (mark != null)
        {
            Check(mark.DiscPops == discs + 1 && mark.Sounds == sounds + 1,
                $"...it came out once, with one soft sound ({mark.DiscPops - discs} time(s), {mark.Sounds - sounds} sound(s))");
            Check(!mark.Showing, "...and no ring with it: the till's stand is a place, not a thing (the disc is its mark now)");
        }
        PutAce(till.position, till.eulerAngles.y);
        yield return Until(() => GuideMark.Instance == null || !GuideMark.Instance.DiscShowing, 3f, "back behind the counter, the disc goes");
    }

    // The disc at `place`, its middle at `floor`: on the floor where the line puts it, from above and in first person (the view
    // turned onto it), at screen size, in the pixels. On it, it has gone (that's the point), so Ace is taken a few metres off it
    // first, and put back after.
    IEnumerator DiscAt(string what, GuideMark.Place place, Vector3 floor, string photo)
    {
        Vector3 aceWas = movement.transform.position;
        float yawWas = movement.transform.eulerAngles.y;
        bool moved = false;
        if (Flat(aceWas - floor) < 2.2f)
        {
            Vector3 to = AwayFrom(floor);
            if (to != Vector3.zero) { PutAce(to, YawTo(to, floor)); moved = true; }
        }
        GuideMark mark = null;
        yield return Await(() => (mark = GuideMark.Instance) != null && mark.DiscShowing && mark.DiscPlace == place, 2f);
        bool up = mark != null && mark.DiscShowing && mark.DiscPlace == place;
        Check(up && Flat(mark.DiscPoint - floor) < .25f,
            $"{what}: a disc on the floor at the {Words(place)}, where Ace stands to use it ({(up ? $"{Flat(mark.DiscPoint - floor):0.00} m off that point" : "no disc")})");
        foreach (bool firstPerson in new[] { false, true })
        {
            if (firstPerson)
            {
                view.SetFirstPerson(true);
                yield return Seconds(1.6f);
                AimAt(floor);
                yield return Seconds(.5f);
            }
            yield return DiscInPixels(what, floor, firstPerson ? "first person" : "from above", firstPerson ? null : photo);
            if (firstPerson)
            {
                view.SetFirstPerson(false);
                yield return Seconds(1.6f);
            }
        }
        if (moved) PutAce(aceWas, yawWas);
        yield return Frames(3);
    }

    // The disc as drawn this frame: on its spot, at screen size, and in the photo its amber rim at its four points (left, right, top,
    // bottom); a note instead when its floor is off the screen (or down at its foot, where the controls are) from this view.
    IEnumerator DiscInPixels(string what, Vector3 floor, string viewName, string photo)
    {
        yield return new WaitForEndOfFrame();
        GuideMark mark = GuideMark.Instance;
        Camera cam = Camera.main;
        Vector3 s = cam != null ? cam.WorldToScreenPoint(floor) : new Vector3(0f, 0f, -1f);
        float sf = PinsScale();
        bool onScreen = s.z > 0f && s.x >= 0f && s.x <= Screen.width && s.y >= (GuideMark.DiscFootFadeFrom + 20f) * sf && s.y <= Screen.height;
        if (!onScreen)
        {
            Note($"{what}, {viewName}: its floor isn't on the screen from here (or is down by the controls at its foot): not measured ({(mark != null && mark.DiscShowing ? "the disc shows" : "no disc")})");
            yield break;
        }
        bool on = mark != null && mark.DiscShowing;
        Check(on, $"{what}, {viewName}: the disc is drawn");
        if (!on) yield break;
        Vector2 c = mark.DiscScreenCentre;
        float hw = mark.DiscHalfWidth, hh = mark.DiscHalfHeight;
        float inside = hw > 0f && hh > 0f ? Mathf.Pow((s.x - c.x) / hw, 2f) + Mathf.Pow((s.y - c.y) / hh, 2f) : 99f;
        Check(inside <= .36f,
            $"...on its spot: the floor point is {Mathf.Sqrt(inside):0.00} of the way from its middle to its rim (middle {c.x:0}, {c.y:0}; the point {s.x:0}, {s.y:0})");
        Check(hw / sf >= GuideMark.DiscMinRadius - GuideMark.BreathGrow - .5f && hw / sf <= (GuideMark.DiscMaxRadius + GuideMark.BreathGrow) * GuideMark.PopFrom + .5f
              && hh <= hw + .5f,
            $"...at screen size: {hw / sf:0} px across its half and {hh / sf:0} px down it at 1080p (the rule: {GuideMark.DiscMinRadius:0} to {GuideMark.DiscMaxRadius:0}, flatter along the floor)");
        Texture2D shot = ScreenCapture.CaptureScreenshotAsTexture();
        int amber = 0;
        var seen = new System.Collections.Generic.List<string>();
        try
        {
            float sx = shot.width / (float)Mathf.Max(1, Screen.width), sy = shot.height / (float)Mathf.Max(1, Screen.height);
            // 7 Nov 2026 (run 3 on his Mac: the small discs from above, 50 px across their half, read the floor and the ink band at
            // the rim's middle while the big ones read amber; in the bench's photo the drawn disc is about two thirds of the size
            // its data gives): each point is looked for along its radial, from half to 1.25 of the way out, and counts when any
            // pixel there is the stroke's amber; the best pixel is the one reported. The size itself is noted below, for G.
            foreach (Vector2 dir in new[] { new Vector2(-hw, 0f), new Vector2(hw, 0f), new Vector2(0f, hh), new Vector2(0f, -hh) })
            {
                bool found = false;
                Color bestPx = Color.black;
                float bestScore = float.MinValue, foundAt = 0f;
                for (float t = .5f; t <= 1.2501f; t += .03f)
                {
                    Vector2 at = c + dir * t;
                    int x = Mathf.Clamp(Mathf.RoundToInt(at.x * sx), 0, shot.width - 1), y = Mathf.Clamp(Mathf.RoundToInt(at.y * sy), 0, shot.height - 1);
                    Color px = shot.GetPixel(x, y);
                    bool isAmber = px.r > .55f && px.r >= px.g && px.g >= px.b && px.r - px.b > .3f;
                    float score = px.r - px.b;
                    if (score > bestScore) { bestScore = score; bestPx = px; }
                    if (isAmber) { found = true; foundAt = t; bestPx = px; break; }
                }
                if (found) amber++;
                seen.Add("#" + ColorUtility.ToHtmlStringRGB(bestPx) + (found ? $" at {foundAt:0.00}" : ""));
            }
        }
        finally { Destroy(shot); }
        // 7 Nov 2026 (the first run on his Mac): the disc's data was right in every one of 20 photos and its rim in none: its object
        // had no CanvasRenderer, so it drew nothing (GuideMark makes it with one now). The pixels are the check again.
        Check(amber >= 3, $"...in the photo its amber rim is there at {amber} of its four points ({string.Join(", ", seen)})");
        if (photo != null) yield return Photo1080(photo);
    }

    // Every place the Now line can name, by the lab's hand (GuideMark.LabShowPlace), the back shelf and the thrift shelf with the
    // rest: each one's floor point is on the walkable floor, and its disc is drawn on it from above and in first person.
    IEnumerator EveryPlace()
    {
        GuideMark mark = GuideMark.Ensure();
        if (mark == null) { Check(false, "the guide's mark can be made"); yield break; }
        labHoldsTheDisc = true;
        foreach (GuideMark.Place p in new[] { GuideMark.Place.Counter, GuideMark.Place.Tray, GuideMark.Place.Bench, GuideMark.Place.Machine,
                     GuideMark.Place.BackShelf, GuideMark.Place.ThriftShelf })
        {
            Vector3 floor = guide.FloorOf(p);
            bool walkable = floor != Vector3.zero && NavMesh.SamplePosition(floor, out NavMeshHit _, .5f, NavMesh.AllAreas);
            Check(walkable, $"the {Words(p)}: its disc's point is on the walkable floor ({(floor == Vector3.zero ? "none found" : $"{floor.x:0.00}, {floor.y:0.00}, {floor.z:0.00}")})");
            if (!walkable) continue;
            mark.LabShowPlace(p, floor);
            yield return DiscAt($"the {Words(p)} (the lab's hand)", p, floor, $"13-the-disc-at-the-{Slug(p)}");
        }
        mark.LabRelease();
        labHoldsTheDisc = false;
    }

    static string Words(GuideMark.Place p) => p switch
    {
        GuideMark.Place.Counter => "counter",
        GuideMark.Place.Tray => "intake tray",
        GuideMark.Place.Bench => "bench",
        GuideMark.Place.Machine => "drinks machine",
        GuideMark.Place.BackShelf => "back shelf",
        GuideMark.Place.ThriftShelf => "thrift shelf",
        _ => "nowhere",
    };

    static string Slug(GuideMark.Place p) => Words(p).Replace(' ', '-');

    // Somewhere at least 2.5 m off a floor point, from the places a lab puts Ace: the customers' side, the till, the bench, the machine.
    Vector3 AwayFrom(Vector3 floor)
    {
        var spots = new System.Collections.Generic.List<Vector3>();
        if (awayFromTheCounter != Vector3.zero) spots.Add(awayFromTheCounter);
        foreach (StationInteractable s in new[] { interactor.CounterStation, interactor.BenchStation, interactor.DrinksStation })
            if (s != null && s.StandPoint != null) spots.Add(s.StandPoint.position);
        foreach (Vector3 spot in spots)
            if (Flat(spot - floor) >= 2.5f) return spot;
        return Vector3.zero;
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

    // A photo at 1920 x 1080 (the screen's, resampled when the Game view is another size): what a 1080p player sees.
    IEnumerator Photo1080(string name)
    {
        yield return new WaitForEndOfFrame();
        Texture2D shot = ScreenCapture.CaptureScreenshotAsTexture();
        ReviewScreen.Scan(shot, folder, name);   // Review 2: the words in this photo, measured (reads the shot only; never throws)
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

