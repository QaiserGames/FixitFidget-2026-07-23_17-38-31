using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UI;

// ---------------------------------------------------------------------------
// THE SPINE: A PLAY CHECK (10 Nov 2026; Spine, Quests, QuestHud, CartChapter, SpineCard; the cart's labs rewritten 14 Nov 2026
// for storyboard 1's one morning across the street: claude/cart-morning-spec-2026-11-14.md §7)
//
// Fixit Fidget > Spine > Lab 1 - The cart to the keys, from the roof view (lab, drives itself)
// Fixit Fidget > Spine > Lab 1b - The cart to the keys, in first person (lab, drives itself)
//   A lab session with NO save file whose new game starts on the cart (Spine.LabCartKey), as the real game's does. A virtual
//   gamepad plays the storyboard's frames 1 to 9 in the one view (1) or the other (1b), and each frame is photographed in
//   BOTH (the view is changed for the second photo and put back):
//     1  Dawn         the chapter's card; Ace at the barrow's handles; the stick rolls it to its pitch (it never rolls back).
//     2  Open up      one press: the parasol, the HUD's sign, the clock. The Officer comes over the zebra; the one floor
//                     marker; Ace walks round his barrow's handles to his place; the first coffee, by pad (the talk across
//                     the barrow, the lever machine's close-up or the crosshair, the hand-over).
//     3, 4  Nina      "It just died. Can you look?": her phone off the basket, onto the mat, the close-up, the lab's hand on
//                     the cloth and the brush, back across the barrow.
//     6  The rush     three at the barrow at most; one coffee and the pocket watch by pad, the other two coffees by the lab's
//                     own hand; the deposit's bar on the chip, out of reach; a grey coat watching from the queue's end.
//     7, 8  The scout the prompt, the held scene by pad (HQ's card, the bar filled in one stroke), the agreement and its two
//                     replies (Lab 1 reads it first, Lab 1b signs), his name on the last page.
//     9  The keys     the card, dusk under it, the shop opening pane by pane, the zebra open; Ace walked by pad round his
//                     barrow, over the zebra and up to his door; the last card, the café's first checkpoint on disk, the reload.
//   Then the café's Day 1 as it has always been, with all of the cart's money, the stations back inside, the street as it was,
//   and (16 Nov 2026, the ledger's hole 9) what the cart taught read back from its checkpoint as taught: the counter's marker and
//   the first repair's card won't come again; the tray's, the bench's and the machine's markers are still the café's to teach.
//   It fails on anyone stuck, any prompt missing, any step that doesn't land, and the reload not reaching the café's Day 1.
// Fixit Fidget > Spine > Lab 1c - The cart, the first customer turned away (lab, drives itself)
//   The path no lab covered on 10 Nov: the Officer's coffee is turned away by pad (the talk's second reply). The morning must
//   still reach the scout and the keys (the rest by the lab's own hand, from the roof view).
//   THE LAB'S OWN HAND (said plainly): it takes a request with the game's own calls (HearIntake, AcceptJob), fills a cup it
//   took from the stack without the pour (no beans are used), does a repair's steps the way the stations check does (each
//   screw, cover and part by its own Activate), and hands over with the game's paying calls (ServeDrink, CompleteJob). So
//   the money, the counts and the quest are the game's; what a thumb feels is the pad legs' to show, and his to judge.
//   THE RUSH'S FOUR (16 Nov 2026, the people lane; second pass the same day): they differ in body and in colour family BY THE
//   COLOUR TABLE (NpcLookColours, the dealing's own measure), each one's torso still read from the pixels (it proves they are
//   drawn; the reading is printed beside the table's word). The first run read the pixels only, and in a lit morning they move
//   with the light and the pose (a mustard coat read grey, an open red hoodie the grey top under it).
//
// Fixit Fidget > Spine > Lab 2 - The café's quests and the lease (lab, drives itself)
//   A lab session on a made-up Day 3 recap with five stars and the lease's money: what was already true lands with no
//   checkpoint; the phone's Quests page; "Sign · $1500"; the next city's card; the save; and the next morning, the checkpoint,
//   the quest-done card and the new quest on the HUD, and the Quests on the pause phone.
//
// The lab's object outlives the chapter's reload (DontDestroyOnLoad). Report and photos: Logs/Spine/spine-<which>-<time>/.
// Nothing is saved in the scene; the lab's own save is the only file the game writes.
// ---------------------------------------------------------------------------
public sealed class SpineLab : PlayLab
{
    public const string PendingKey = "FixitFidget.Spine.Lab";
    public const int CartMode = 1, LadderMode = 2, TitleMode = 3, CartFirstPersonMode = 4, CartTurnedAwayMode = 5;
    /// <summary>The ladder lab's made-up save: the till holds the lease and a little over.</summary>
    public const int LadderMoney = Spine.Lease + 500;   // 29 Nov 2026: it follows the lease (it was 2000 against 1500)
    public int mode = CartMode;

    protected override string Title => mode == LadderMode
        ? "The spine: the café's quests, the lease and the next city's card - play check"
        : mode == TitleMode ? "The spine: the start screen's New Game lands on the cart, Continue carries on - play check"
        : mode == CartFirstPersonMode ? "The spine: the cart's morning to the keys and the café's Day 1, played in first person - play check"
        : mode == CartTurnedAwayMode ? "The spine: the cart's morning with its first customer turned away, to the keys - play check"
        : "The spine: the cart's morning to the keys and the café's Day 1, played from the roof view - play check";
    protected override string Tag => "[Spine lab]";
    // 16 Nov 2026 (round 1; the ledger's hole 2): every label in its photos whole and said once, or a FAILED check naming it.
    protected override bool WordsHeldWhole => true;

#if UNITY_EDITOR
    // Asked for by the editor (SpineLabMenu) for this lab Play session: start once the scene is up. After the chapter's reload
    // the title runs this hook again; the key is gone by then.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void StartFromTheEditor()
    {
        int asked = PlayerPrefs.GetInt(PendingKey, 0);
        if (asked == 0) return;
        PlayerPrefs.DeleteKey(PendingKey);
        PlayerPrefs.Save();
        if (!CafeLab.Active)
        {
            Debug.LogWarning("[Spine lab] The check was asked for outside a lab session; it only runs in the lab.");
            return;
        }
        var go = new GameObject("Spine lab (this Play session only)");
        DontDestroyOnLoad(go);
        var lab = go.AddComponent<SpineLab>();
        lab.mode = asked == LadderMode || asked == TitleMode || asked == CartFirstPersonMode || asked == CartTurnedAwayMode ? asked : CartMode;
        string which = lab.mode == LadderMode ? "ladder" : lab.mode == TitleMode ? "title" : lab.mode == CartFirstPersonMode ? "cart-first-person"
            : lab.mode == CartTurnedAwayMode ? "cart-turned-away" : "cart-roof";
        lab.folder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Logs", "Spine", $"spine-{which}-{DateTime.Now:yyyy-MM-dd_HHmmss}"));
    }
#endif

    const BindingFlags Any = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
    // The longest a speech takes to come up by itself (the stations check's reading wait).
    const float ReadingWait = 12f;

    PlayerMovement movement;
    PlayerInteractor interactor;
    CafeViewMode view;
    PlayerCarry carry;
    ItemInspector inspector;
    ConversationController conversation;
    CustomerSpawner spawner;
    bool aimWas, aimTaken;
    // The view the pad legs run in now, and the name the leg's lines and photos carry.
    bool firstPerson;
    string leg = "";
    // What the mornings came to.
    bool keysTaken;
    int moneyAtKeys, morningsPlayed, padDrinks, padRepairs, quickDrinks, quickRepairs, heardQuick;
    readonly List<string> handSteps = new List<string>();

    static string LabSavePath => Path.Combine(Application.persistentDataPath, CafeLab.SaveFileName);
    static int Money => ShopEconomy.Instance != null ? ShopEconomy.Instance.Money : 0;

    protected override IEnumerator Run()
    {
        Check(CafeLab.Active && SaveFile() == CafeLab.SaveFileName,
            $"a lab session on the lab's own save ({CafeLab.SaveFileName}; his playtest save is not used)");
        if (!CafeLab.Active || SaveFile() != CafeLab.SaveFileName) yield break;
        if (mode == LadderMode) yield return TheLadder();
        else if (mode == TitleMode) yield return TheTitle();
        else yield return TheCart();
    }

    protected override void OnDisable()
    {
        base.OnDisable();
        PutAimHelpBack();
    }

    protected override void Restore()
    {
        DayClock.LabEndWhenDone = false;
        Tidy();
        PutAimHelpBack();
        if (view != null && view.FirstPersonSelected) view.SetFirstPerson(false);
        report.AppendLine();
        report.AppendLine($"The hands: {padDrinks} drink(s) and {padRepairs} repair(s) by pad; {quickDrinks} drink(s) and {quickRepairs} repair(s) by the lab's own hand; " +
                          $"{heardQuick} request(s) taken by the lab's hand; {morningsPlayed} morning(s) played.");
    }

    void PutAimHelpBack()
    {
        if (!aimTaken) return;
        aimTaken = false;
        if (AimAssist.Enabled != aimWas) AimAssist.Enabled = aimWas;
    }

    // ------------------------------------------------------------------ LABS 1, 1b, 1c: THE CART TO THE KEYS

    // The view the pad plays the morning in (Lab 1 and 1c the roof view, Lab 1b first person).
    bool PlayedInFirstPerson => mode == CartFirstPersonMode;
    bool TurnedAway => mode == CartTurnedAwayMode;
    bool Roof => mode == CartMode;
    static string ViewName(bool inFirstPerson) => inFirstPerson ? "first-person" : "roof";

    DayOneGuideUI guide;
    // The words the morning gives the visit a pad leg is about to play ("" for none): what they ask, what they say when taken.
    string expectIntake = "", expectTaken = "";
    float tradingFrom = -1f;

    IEnumerator TheCart()
    {
        DayClock.LabEndWhenDone = true;   // the café's Day 1 after the keys runs as the real game's would
        yield return Until(() => DayClock.Instance != null && DayClock.Instance.IsOpen && !DayClock.Instance.DayOver && Camera.main != null,
            30f, "the cart's morning is up");
        if (!lastWait) yield break;
        if (!Find()) yield break;
        guide = FindAnyObjectByType<DayOneGuideUI>();
        DayClock clock = DayClock.Instance;

        // ---------- the chapter ----------
        Check(SaveManager.Instance != null && !SaveManager.Instance.HasSave && Spine.OnCart && Spine.Chapter == Spine.Cart,
            $"a new game (no save file) starts on the cart (chapter {Spine.Chapter}; a save: {(SaveManager.Instance != null && SaveManager.Instance.HasSave)})");
        CartChapter cart = CartChapter.Instance;
        Check(cart != null && cart.Problems.Length == 0 && cart.GroupsMoved == 3 && cart.FloorLaid && cart.Cart != null && cart.Shop != null,
            $"the cart is out: the barrow's set and the shut shop's stand, {(cart != null ? cart.GroupsMoved : 0)} of 3 station groups are seated on the barrow, " +
            $"{(cart != null ? cart.PutAway : 0)} things of the café's and the street's are put away, the pavement's walkable strip is {(cart != null && cart.FloorLaid ? "laid" : "NOT laid")}" +
            (cart != null && cart.Problems.Length > 0 ? "; NOT RIGHT: " + cart.Problems : ""));
        if (cart == null || cart.Cart == null) yield break;
        // 16 Nov 2026 (round 1b): the mat lay level with the barrow's boards and tore through them in every close-up on the cart.
        Check(cart.MatName.Length > 0 && cart.MatOverBoards > 0f && cart.MatOverBoards < .003f,
            $"the repair mat rests on the barrow's boards: \"{cart.MatName}\", its underside {cart.MatOverBoards * 1000f:0.0} mm over them " +
            $"(the stage was raised {cart.MatRaised * 1000f:0.0} mm for it; level with the boards, the two tore through each other)");
        Check(clock.Day == 1 && Mathf.Approximately(clock.OpeningHour, CartChapter.Opens) && Mathf.Approximately(clock.ClosingHour, CartChapter.Closes)
              && Mathf.Approximately(clock.DayLengthSeconds, CartChapter.MorningSeconds),
            $"Day 1 is a morning: {DayClock.HourWords(clock.OpeningHour)} to {DayClock.HourWords(clock.ClosingHour)} over {clock.DayLengthSeconds:0} s (it is {DayClock.HourWords(clock.CurrentHour)})");
        Check(Weekdays.Label(1) == "Monday · The cart" && !NightCycle.FollowsTheDay,
            $"its name is \"{Weekdays.Label(1)}\", and no night follows a cart's morning");
        Check(Money == 0 && Quests.Main != null && Quests.Main.id == Quests.CartKeys && !Quests.Done(Quests.CartKeys),
            $"the till starts at ${Money}; the quest is \"{(Quests.Main != null ? Quests.Main.title : "none")}\"");
        yield return TheOpeningCard();
        if (!lastWait) yield break;
        aimWas = AimAssist.Enabled;
        aimTaken = true;
        AimAssist.Enabled = true;
        PlugInPad("Spine lab pad");
        yield return Frames(4);
        yield return HomeView();

        yield return ThePush(cart);
        if (cart.Now != CartChapter.Beat.SetDown) yield break;
        ThePlaces(cart);
        yield return TheHudAndTheLook(cart);
        yield return OpenUp(cart);
        if (cart.Now != CartChapter.Beat.Trading) yield break;
        yield return TheMorning(cart);
        if (cart.Now != CartChapter.Beat.Scout) yield break;
        yield return TheScout(cart);
        if (cart.Now != CartChapter.Beat.Dusk && cart.Now != CartChapter.Beat.Keys) yield break;
        yield return TheKeys(cart);
        Check(keysTaken, $"the keys were taken at the shop's door (the till ${moneyAtKeys})");
        if (!keysTaken) yield break;
        yield return TheCafeAfterTheKeys();
    }

    // The view this lab plays in, put back after anything that changed it.
    IEnumerator HomeView()
    {
        firstPerson = PlayedInFirstPerson;
        if (view.FirstPersonSelected != firstPerson)
        {
            view.SetFirstPerson(firstPerson);
            yield return Seconds(1.2f);
        }
    }

    // A new game's first morning opens on the chapter's card, the game waiting under it.
    IEnumerator TheOpeningCard()
    {
        DayClock clock = DayClock.Instance;
        yield return Until(() => SpineCard.Showing, 3f, "the morning opens on the chapter's card");
        if (!lastWait) yield break;
        float hour = clock.CurrentHour;
        Check(SpineCard.Words == CartChapter.OpeningTitle + " · " + CartChapter.OpeningLine && Regulars.Words(CartChapter.OpeningLine) <= 7,
            $"it says \"{SpineCard.Words}\" (its line {Regulars.Words(CartChapter.OpeningLine)} words; seven at most)");
        yield return Seconds(1.5f);
        Check(Time.timeScale <= 0f && Mathf.Approximately(clock.CurrentHour, hour) && FindObjectsByType<CustomerBrain>(FindObjectsInactive.Exclude).Length == 0,
            $"the game waits under it (time scale {Time.timeScale:0.##}, the clock still at {DayClock.HourWords(clock.CurrentHour)}, nobody on the way)");
        PausePhone pause = PausePhone.Instance;
        Check(pause == null || !pause.Open(), "the pause phone stays in Ace's pocket while it shows");
        yield return Photo("cart-00-the-opening-card");
        Check(SpineCard.PressForLab(), "a press takes it away");
        yield return Until(() => !SpineCard.Showing && Time.timeScale > 0f, 2f, "and the morning's first beat begins");
        yield return Seconds(.6f);
    }

    bool Find()
    {
        movement = FindAnyObjectByType<PlayerMovement>();
        interactor = movement != null ? movement.GetComponent<PlayerInteractor>() : null;
        view = movement != null ? movement.GetComponent<CafeViewMode>() : null;
        carry = movement != null ? movement.GetComponent<PlayerCarry>() : null;
        inspector = movement != null ? movement.GetComponent<ItemInspector>() : null;
        conversation = movement != null ? movement.GetComponent<ConversationController>() : null;
        spawner = FindAnyObjectByType<CustomerSpawner>();
        bool all = movement != null && interactor != null && view != null && carry != null && inspector != null && conversation != null && spawner != null;
        Check(all, "Ace (his walking, reach, view, hands, bench and conversation) and the spawner are in the scene");
        if (!all) return false;
        bool stations = interactor.CounterStation != null && interactor.DrinksStation != null && Bench() != null
                        && interactor.CounterStation.StandPoint != null && interactor.DrinksStation.StandPoint != null && Bench().StandPoint != null;
        Check(stations, "the counter, the machine and the bench are found by the interactor, each with its stand point");
        return stations;
    }

    // ------------------------------------------------------------------ frame 1: dawn, the push

    IEnumerator ThePush(CartChapter cart)
    {
        leg = "frame 1";
        DayClock clock = DayClock.Instance;
        AceCart barrow = cart.Cart;
        yield return Until(() => cart.Now == CartChapter.Beat.Push, 3f, "frame 1, dawn: after the card Ace is at his barrow's handles");
        if (!lastWait) yield break;
        float from = CartChapter.Pitch.x + CartChapter.PushMetres;
        Vector3 start = barrow.transform.position, ace = movement.transform.position;
        Check(Mathf.Abs(start.x - from) < .1f && Mathf.Abs(start.z - CartChapter.Pitch.z) < .05f && cart.Pushed < .02f,
            $"the barrow is {CartChapter.PushMetres:0.0} m east of its pitch, on the pavement ({P(start)}; its pitch {P(CartChapter.Pitch)})");
        Check(!barrow.ParasolOpen && barrow.LanternLit, "its parasol is furled and its lantern lit");
        Check(Mathf.Abs(ace.x - (from + CartChapter.HandsBehind)) < .15f && Mathf.Abs(ace.z - CartChapter.Pitch.z) < .1f
              && Mathf.Abs(Mathf.DeltaAngle(movement.transform.eulerAngles.y, 270f)) < 8f,
            $"Ace stands behind its grips, facing the way he will push ({P(ace)}, facing {movement.transform.eulerAngles.y:0}°)");
        Check(Mathf.Approximately(movement.PaceLimit, CartChapter.PushPace), $"a loaded barrow sets his pace ({movement.PaceLimit:0.0} m/s; his own is {movement.WalkSpeed:0.0})");
        float hour = clock.CurrentHour;
        HudCorners hud = HudCorners.Instance;
        QuestHud quest = QuestHud.Instance;
        yield return Until(() => hud != null && hud.Showing && quest != null && quest.ChipShowing, 8f, "the HUD is up, the quest's chip under its column");
        yield return Seconds(1f);
        Check(Mathf.Abs(clock.CurrentHour - hour) < 1e-3f && Mathf.Abs(clock.CurrentHour - CartChapter.Opens) < .02f
              && FindObjectsByType<CustomerBrain>(FindObjectsInactive.Exclude).Length == 0 && spawner.SpawnedToday == 0,
            $"the clock stands at {DayClock.HourWords(clock.CurrentHour)} and nobody sets off: the morning waits for the barrow");
        QuestStep next = Quests.Next(Quests.Main);
        if (hud != null && quest != null)
        {
            Check(next != null && next.id == Quests.StepPitch && quest.ChipWords == next.words && !quest.ChipTicked,
                $"the chip is the quest's first step: \"{quest.ChipWords}\" over \"{quest.ChipUnder.Trim()}\"");
            Check(hud.SignWord == "CLOSED", $"the HUD's sign reads {hud.SignWord} (a barrow's sign is its parasol)");
        }
        yield return Until(() => guide != null && guide.NowText == CartChapter.PushLine, 4f, $"the Now line says what to do: \"{CartChapter.PushLine}\"");
        yield return Frames(3);
        Check(string.IsNullOrEmpty(interactor.CurrentPrompt) && interactor.Focused == null,
            $"nothing is offered to his hands while they are on the grips (\"{interactor.CurrentPrompt}\")");
        AceBody aceBody = movement.GetComponent<AceBody>();
        if (aceBody != null && aceBody.Worn && aceBody.WearsSidekick)
        {
            Vector3 grip = barrow.Grip(true);
            Note($"Ace's body ({aceBody.BodyName}): shoulders {aceBody.ShoulderHeight:0.00} m up, {aceBody.ArmReach:0.00} m from a shoulder to a fist's middle; " +
                 $"the grips are {grip.y - CartChapter.PavementY:0.00} m up, {movement.transform.position.x - grip.x:0.00} m ahead of him, {AceCart.GripHalf:0.00} m either side");
            Check(HandsOn(aceBody), $"his hands are on its grips ({HandsWords(aceBody)})");
            int hung = aceBody.sidekickLeftOff != null ? aceBody.sidekickLeftOff.Length : 0;
            Check(hung > 0 && aceBody.LeftOff == hung,
                $"he wears no blade: {aceBody.LeftOff} of the {hung} piece(s) hung on his outfit that a café's owner doesn't carry {(hung == 1 ? "is" : "are")} left off his body " +
                $"({(hung > 0 ? string.Join(", ", aceBody.sidekickLeftOff) : "none listed")}; the photo from the side shows his hips)");
            if (aceBody.Drawn) yield return CloseLook("frame-1-dawn--his-hands", grip + new Vector3(1.5f, .75f, -2.1f), Vector3.Lerp(grip, barrow.Grip(false), .5f) + new Vector3(.1f, .25f, 0f));
        }
        else Note("Ace wears the stand-in body (or none): his hands' reach is the city look's own, not measured here");
        yield return Frame("frame-1-dawn", barrow.transform.position + Vector3.up * .9f);

        // Half the way, by pad, in the view this lab plays in.
        Vector3 pitchStand = new Vector3(CartChapter.Pitch.x + CartChapter.HandsBehind, 0f, CartChapter.Pitch.z);
        float t0 = Time.time, x0 = movement.transform.position.x;
        yield return WalkTo(pitchStand, .05f, 8f, () => cart.Pushed >= .5f);
        float took = Time.time - t0, went = x0 - movement.transform.position.x;
        Vector3 mid = barrow.transform.position;
        Check(cart.Pushed >= .45f && mid.x < start.x - CartChapter.PushMetres * .4f,
            $"walking {(firstPerson ? "forward" : "west (the stick's left)")} rolls it ahead of him: {start.x - mid.x:0.00} m in {took:0.0} s");
        Check(took > 0f && went / took < CartChapter.PushPace + .25f && went / took > CartChapter.PushPace * .5f,
            $"...at a walk ({(took > 0f ? went / took : 0f):0.00} m/s; the barrow's pace is {CartChapter.PushPace:0.0})");
        Check(Mathf.Abs(movement.transform.position.x - mid.x - CartChapter.HandsBehind) < .12f && Mathf.Abs(mid.z - CartChapter.Pitch.z) < .05f,
            $"...his hands' length ahead of him, on its line (the barrow {P(mid)}, Ace {P(movement.transform.position)})");
        Transform mat = MatTransform(Bench());
        Check(mat != null && OnTheBarrow(barrow, mat.position) && cart.CoffeeSlot != null && cart.CoffeeSlot.cupPoint != null && OnTheBarrow(barrow, cart.CoffeeSlot.cupPoint.position),
            "the mat and the machine's cup ride on it");
        if (aceBody != null && aceBody.Worn && aceBody.WearsSidekick)
        {
            Check(HandsOn(aceBody), $"...and his hands have stayed on its grips ({HandsWords(aceBody)})");
            if (aceBody.Drawn)
            {
                Vector3 grip = barrow.Grip(true);
                yield return CloseLook("frame-1-the-push--his-hands", grip + new Vector3(1.5f, .75f, -2.1f), Vector3.Lerp(grip, barrow.Grip(false), .5f) + new Vector3(.1f, .25f, 0f));
                yield return CloseLook("frame-1-the-push--from-the-side", grip + new Vector3(-.6f, .35f, -3.4f), grip + new Vector3(-.6f, .3f, 0f), 34f);
            }
        }
        yield return Frame("frame-1-the-push", barrow.transform.position + Vector3.up * .9f);

        // It never rolls back: walk away from it and it waits.
        float left = barrow.transform.position.x;
        Vector3 back = movement.transform.position + new Vector3(1.1f, 0f, 0f);
        yield return WalkTo(back, .15f, 3f);
        Check(Mathf.Abs(barrow.transform.position.x - left) < .01f && movement.transform.position.x > left + CartChapter.HandsBehind + .5f,
            $"walking away east leaves it where it is (the barrow {barrow.transform.position.x:0.00}, Ace {movement.transform.position.x:0.00})");
        Check(Mathf.Abs(movement.transform.position.z - CartChapter.Pitch.z) < .12f, "...and he is kept on its line (the lane)");

        // The rest of the way.
        int checkpoints = quest != null ? quest.CheckpointsPlayed : 0;
        yield return WalkTo(pitchStand + Vector3.left * .8f, .05f, 10f, () => cart.Now == CartChapter.Beat.SetDown);
        yield return Until(() => cart.Now == CartChapter.Beat.SetDown, 2f, "at its pitch the barrow is set down");
        if (!lastWait) yield break;
        yield return Frames(4);
        Vector3 down = barrow.transform.position;
        Check(Flat(down - CartChapter.Pitch).magnitude < .02f && Mathf.Abs(down.y - CartChapter.Pitch.y) < .01f
              && Quaternion.Angle(barrow.transform.rotation, Quaternion.identity) < .1f,
            $"...on its pitch, level ({P3(down)})");
        Check(Quests.Done(Quests.StepPitch) && Mathf.Approximately(movement.PaceLimit, 0f), "the step is done, and his pace is his own again");
        yield return Seconds(CartChapter.LetGoSeconds + .2f);
        int held = aceBody != null ? aceBody.HoldFrames : 0;
        yield return Frames(3);
        Check(aceBody == null || aceBody.HoldFrames == held, "...and his hands have let go of its grips");
        float stoodBack = movement.transform.position.x - down.x;
        // (His capsule's own surface clear of the box: a walk into the lane's end stops anywhere inside his skin's width.)
        Check(stoodBack > AceCart.ShaftsEnd + PlayerMovement.CapsuleRadius + .02f && stoodBack < CartChapter.ClearOfShafts + .12f,
            $"he let go {CartChapter.Glide:0.00} m short and it rolled its last step by itself: he stands {stoodBack:0.00} m from its middle, his body ({PlayerMovement.CapsuleRadius:0.00} m) clear of its shafts' box (which ends at {AceCart.ShaftsEnd:0.00})");
        if (quest != null)
        {
            yield return Until(() => quest.CheckpointShowing, 6f, "the chip plays the first checkpoint");
            if (lastWait)
            {
                yield return Seconds(.35f);
                Check(quest.ChipWords == "Push to the pitch" && quest.ChipTicked && quest.CheckpointsPlayed == checkpoints + 1,
                    $"...\"{quest.ChipWords}\", with its gold tick, over \"{quest.ChipUnder.Trim()}\"");
                yield return Photo($"frame-1-the-first-checkpoint--{ViewName(firstPerson)}");
            }
        }
    }

    // ------------------------------------------------------------------ where everything stands

    // Where everything stands on the pavement (notes, and the things that must be so for the cart to play).
    void ThePlaces(CartChapter cart)
    {
        AceCart barrow = cart.Cart;
        Transform till = interactor.CounterStation.StandPoint, drinks = interactor.DrinksStation.StandPoint, bench = Bench().StandPoint;
        Vector3 ace = movement.transform.position;
        float aceYaw = movement.transform.eulerAngles.y;
        Note($"the till's stand point {P(till.position)} facing {till.eulerAngles.y:0}°, the mat's {P(bench.position)} facing {bench.eulerAngles.y:0}°, " +
             $"the machine's {P(drinks.position)} facing {drinks.eulerAngles.y:0}°; Ace (at the handles) {P(ace)}");
        Check(BehindTheBarrow(barrow, till.position) && BehindTheBarrow(barrow, bench.position) && BehindTheBarrow(barrow, drinks.position),
            "Ace's three places are behind the barrow, on the car park's side, within its length");
        Check(interactor.IsBehindCounter(till.position + Vector3.up) && interactor.IsBehindCounter(bench.position + Vector3.up) && interactor.IsBehindCounter(drinks.position + Vector3.up),
            "all three count as behind the counter (E reaches across the barrow from any of them)");
        Check(Facing(till, Vector3.forward) && Facing(bench, Vector3.forward) && Facing(drinks, Vector3.forward),
            "each faces the shop across the street (the till and the mat were turned half round; the machine was not)");
        float benchToTill = Flat(till.position - bench.position).magnitude, tillToMachine = Flat(drinks.position - till.position).magnitude;
        // From above E is the place's Ace stands nearest (PlayerInteractor.CartPlace).
        StationInteractable PlaceAt(Vector3 at) { PutAce(at, 0f); return interactor.CartPlace(); }
        bool nearest = PlaceAt(bench.position) == Bench() && PlaceAt(till.position) == interactor.CounterStation && PlaceAt(drinks.position) == interactor.DrinksStation;
        PutAce(ace, aceYaw);
        Check(nearest && benchToTill > .5f && tillToMachine > .5f,
            $"three places an arm apart (the mat to the till {benchToTill:0.00} m, the till to the machine {tillToMachine:0.00} m): from above E is the nearest's");

        CounterQueue queue = FindAnyObjectByType<CounterQueue>();
        Check(queue != null && queue.SlotCount >= 3, $"the queue has its three places ({(queue != null ? queue.SlotCount : 0)})");
        if (queue != null)
            for (int i = 0; i < queue.SlotCount; i++)
            {
                Vector3 p = queue.SlotPoint(i).position;
                Check(InFrontOfTheBarrow(barrow, p) && !interactor.IsBehindCounter(p + Vector3.up) && Flat(p - till.position).magnitude <= interactor.AcrossCounterReach,
                    $"queue place {i} at {P(p)}: on the pavement in front of the barrow, {Flat(p - till.position).magnitude:0.00} m from the till (E reaches {interactor.AcrossCounterReach:0.0} m across)");
            }
        Check(Flat(spawner.transform.position - CartChapter.Gate).magnitude < .05f,
            $"people step onto the pavement's floor at the gate, the zebra's landing {P(spawner.transform.position)}");

        // The things on the barrow's top.
        StationInteractable machine = interactor.DrinksStation;
        BeverageCupSupply stack = Stack();
        Transform mat = MatTransform(Bench());
        IntakeShelf shelf = IntakeShelf.Instance;
        Check(mat != null && OnTheBarrow(barrow, mat.position), $"the repair mat is on the barrow ({(mat != null ? P3(mat.position) : "none")})");
        BeverageSlot[] slots = machine.GetComponentsInChildren<BeverageSlot>();
        Check(slots.Length == 1 && slots[0] == cart.CoffeeSlot && slots[0].drink != null && CartChapter.Sells(slots[0].drink),
            $"the machine pours one drink here: {(slots.Length > 0 && slots[0].drink != null ? slots[0].drink.drinkName : "none")} ({slots.Length} slot)");
        Check(cart.CoffeeSlot != null && cart.CoffeeSlot.cupPoint != null && barrow.SeatCup != null
              && Vector3.Distance(cart.CoffeeSlot.cupPoint.position, barrow.SeatCup.position) < .01f,
            "its cup stands under the lever machine's group");
        Check(stack != null && OnTheBarrow(barrow, stack.transform.position), $"its cups stand on the top ({(stack != null ? P3(stack.transform.position) : "none")})");
        BeverageControl paddle = cart.CoffeeSlot != null ? cart.CoffeeSlot.GetComponentsInChildren<BeverageControl>().FirstOrDefault(c => c.dispenseButton) : null;
        Check(paddle != null && OnTheBarrow(barrow, Point(paddle)) && Point(paddle).y > barrow.transform.position.y + AceCart.Top + .25f,
            $"its paddle is the lever ({(paddle != null ? P3(Point(paddle)) : "none")})");
        Check(shelf != null && shelf.HasRoom, "the basket has room");

        // The shop, shut; the street, quiet.
        Check(cart.Shop != null && !cart.Shop.Opened && cart.Shop.Panes > 0 && cart.Shop.PanesPapered == cart.Shop.Panes,
            $"the shop across the street is shut: {(cart.Shop != null ? cart.Shop.PanesPapered : 0)} of {(cart.Shop != null ? cart.Shop.Panes : 0)} panes papered");
        Check(FindObjectsByType<PatronSpawner>(FindObjectsInactive.Exclude).All(p => !p.enabled), "no patrons come to a cart (the café's seats are behind its shut door)");
        Vector2 arc = view.OverheadArc;
        Vector4 limits = view.OverheadLimits;
        Check(arc.y < 180f && Mathf.Abs(Mathf.DeltaAngle(arc.x, CartChapter.ViewYaw)) < 1f,
            $"the overhead view is from over the car park: {arc.y:0}° either side of north, tilt {view.OverheadAngle.y:0}° (as low as {limits.x:0}°), {view.OverheadAngle.z:0.0} m (limits {limits.z:0}-{limits.w:0} m)");
    }

    // The HUD on the cart, and photos of the barrow on its pitch, from above and in first person.
    IEnumerator TheHudAndTheLook(CartChapter cart)
    {
        leg = "the look";
        AceCart barrow = cart.Cart;
        HudCorners hud = HudCorners.Instance;
        QuestHud quest = QuestHud.Instance;
        if (hud == null || quest == null) yield break;
        yield return Until(() => !quest.CheckpointShowing && !quest.CardShowing, 8f, "the chip settles after its checkpoint");
        // (The window shortens a day's name that doesn't fit its sill: "Mon · The cart".)
        Check(hud.ClockLine.StartsWith("Mon", StringComparison.Ordinal) && hud.ClockLine.Contains("· The cart"), $"the window says the morning: \"{hud.ClockLine}\"");
        Check(!hud.CafeFrontShowing, "no stars' road on the cart (the quest's chip is its road)");
        QuestStep next = Quests.Next(Quests.Main);
        Check(next != null && next.id == Quests.StepCoffees && quest.ChipWords == next.words && quest.ChipUnder.Contains(Quests.Main.title) && quest.ChipUnder.Contains("1 / " + Quests.Main.steps.Length),
            $"the chip is the quest's next step: \"{quest.ChipWords}\" over \"{quest.ChipUnder.Trim()}\"");
        Check(Regulars.Words(quest.ChipWords) <= Quests.StepWords, $"...in at most {Quests.StepWords} words ({Regulars.Words(quest.ChipWords)})");
        HudApart("the cart on its pitch");
        Check(quest.PictureOnPaper, "the chip's picture stands on a disc of the phone's paper");

        // The barrow on its pitch, from Ace's place behind it.
        Vector3 handles = movement.transform.position;
        float handlesYaw = movement.transform.eulerAngles.y;
        Transform till = interactor.CounterStation.StandPoint;
        if (view.FirstPersonSelected) { view.SetFirstPerson(false); yield return Seconds(1.2f); }
        firstPerson = false;
        PutAce(till.position, till.eulerAngles.y);
        yield return Seconds(.6f);
        yield return Photo("cart-01-on-its-pitch-from-above");
        Vector3 home = view.OverheadAngle;
        view.OrbitTo(CartChapter.ViewYaw + 90f, CartChapter.ViewPitch, CartChapter.ViewDistance);
        yield return Seconds(.4f);
        Check(Mathf.Abs(Mathf.DeltaAngle(view.OverheadAngle.x, CartChapter.ViewYaw + CartChapter.ViewArc)) < 1f,
            $"the orbit stops at its arc's end ({view.OverheadAngle.x:0}° asked 90: the view never goes behind the shop)");
        yield return Photo("cart-02-from-above-one-end-of-the-arc");
        view.OrbitTo(CartChapter.ViewYaw - CartChapter.ViewArc, CartChapter.ViewPitch, CartChapter.ViewDistance);
        yield return Seconds(.4f);
        yield return Photo("cart-03-from-above-the-other-end");
        view.OrbitTo(CartChapter.ViewYaw, 60f, CartChapter.ViewFar);
        yield return Seconds(.4f);
        yield return Photo("cart-04-from-above-far-and-steep");
        view.OrbitTo(CartChapter.ViewYaw, CartChapter.ViewLowestPitch, CartChapter.ViewNear);
        yield return Seconds(.4f);
        Check(view.OverheadAngle.y < CartChapter.ViewPitch - 2f, $"on the cart the view tilts lower than the café's (to {view.OverheadAngle.y:0}°: the shop's door stays in frame)");
        yield return Photo("cart-05-from-above-near-and-low");
        view.OrbitTo(home.x, home.y, home.z);
        yield return Seconds(.4f);

        // First person: over the barrow at the shop, its two ends, down at its top, and the car park behind.
        view.SetFirstPerson(true);
        firstPerson = true;
        yield return Seconds(1.2f);
        Check(view.FirstPersonSelected, "first person on the cart");
        view.LookTo(0f, 6f);
        yield return Frames(6);
        yield return Photo("cart-06-first-person-over-the-barrow-at-the-shop");
        view.LookTo(52f, 30f);
        yield return Frames(6);
        yield return Photo("cart-07-first-person-the-machine-end");
        view.LookTo(-48f, 34f);
        yield return Frames(6);
        yield return Photo("cart-08-first-person-the-mat-end");
        view.LookTo(4f, 48f);
        yield return Frames(6);
        yield return Photo("cart-09-first-person-the-top-between-them");
        view.LookTo(180f, 8f);
        yield return Frames(6);
        yield return Photo("cart-10-first-person-the-car-park-behind");
        view.LookTo(0f, 6f);
        view.SetFirstPerson(false);
        firstPerson = false;
        yield return Seconds(1.2f);
        Tidy();

        // The phone by day on the cart: Today is the till and the quest (no stars, no reviews), and the Quests have their tile.
        PausePhone pause = PausePhone.Instance;
        bool up = pause != null && pause.Open();
        Check(up, "the pause phone comes up on the cart");
        if (up && pause.Phone != null)
        {
            yield return Frames(3);
            yield return Seconds(.5f);
            RecapPhone phone = pause.Phone;
            string today = RecapPhone.Plain(phone.ContentText());
            bool stars = phone.Viewport != null && phone.Viewport.GetComponentsInChildren<Transform>(false).Any(t => t.name == "Stars");
            Check(phone.Current == RecapPhone.App.Reviews && string.Join(",", phone.DockApps) == "Reviews,Franchise,Notes,Settings"
                  && today.Contains(PausePhone.TillFigure) && today.Contains("Get the keys") && phone.QuestCardsShown == 1
                  && today.IndexOf("review", StringComparison.OrdinalIgnoreCase) < 0 && !stars,
                $"it opens on Today: the till ({PausePhone.TillFigure}) and the quest's card, no stars and no reviews; its bar: {string.Join(", ", phone.DockApps.Select(a => phone.LabelOf(a)))}");
            yield return Photo("cart-11-the-phone-by-day");
            pause.Resume();
            yield return Frames(4);
        }
        // Back at the handles, where the push left him, in the view this lab plays in.
        PutAce(handles, handlesYaw);
        yield return HomeView();
        yield return Frames(4);
    }

    // ------------------------------------------------------------------ frame 2: one press opens the parasol

    IEnumerator OpenUp(CartChapter cart)
    {
        leg = "frame 2";
        DayClock clock = DayClock.Instance;
        AceCart barrow = cart.Cart;
        HudCorners hud = HudCorners.Instance;
        Vector3 top = barrow.transform.position + Vector3.up * .8f;
        if (firstPerson)
        {
            yield return Until(() => guide != null && guide.NowText == CartChapter.OpenLine, 4f, $"looking away from the barrow, the Now line says \"{CartChapter.OpenLine}\"");
            yield return LookAt(top);
        }
        yield return Frames(4);
        string prompt = interactor.CurrentPrompt ?? "";
        Check(prompt == CartChapter.OpenWords && interactor.Focused is CartOpener && !interactor.PromptIsReason,
            $"at the barrow the prompt is its one press: \"{prompt}\" ({(firstPerson ? "the crosshair on it" : "from above, within reach")})");
        Check(guide == null || guide.NowText != CartChapter.OpenLine, "with the prompt up the Now line steps aside (said once)");
        yield return Frame("frame-2-before-the-parasol", top);
        if (firstPerson) yield return LookAt(top);
        yield return Frames(3);
        float hour = clock.CurrentHour;
        yield return PadPress(GamepadButton.South);
        yield return Until(() => cart.Now == CartChapter.Beat.Trading, 2f, "✕ opens the cart");
        if (!lastWait) yield break;
        tradingFrom = Time.realtimeSinceStartup;
        yield return Seconds(.7f);
        Check(barrow.ParasolOpen && !barrow.LanternLit, "the parasol is open and the lantern is out");
        // The first of the morning sets off with the press (looked at straight away: where his walk begins).
        yield return Until(() => spawner.SpawnedToday == 1 && FindObjectsByType<CustomerBrain>(FindObjectsInactive.Include).Length > 0, 4f,
            "the first of the morning sets off at once");
        CustomerBrain first = FindObjectsByType<CustomerBrain>(FindObjectsInactive.Include).FirstOrDefault();
        if (first == null) yield break;
        NpcJourney walk = first.GetComponent<NpcJourney>();
        Check(first.Identity != null && first.Identity.IsRegular && first.Identity.Profile != null && first.Identity.Profile.PersistentId == OfficerStory.ProfileId,
            $"it is the Officer ({first.CustomerName})");
        Check(walk != null && walk.enabled && walk.Arriving && !CartChapter.InThePicture(first.transform.position),
            $"he comes on foot, from where the picture doesn't show his first steps ({P(first.transform.position)})");
        if (hud != null) yield return Until(() => hud.SignWord == "OPEN", 3f, "the HUD's sign turns to OPEN");
        yield return Until(() => clock.CurrentHour > hour + .001f, 5f, $"the morning's clock runs from here ({DayClock.HourWords(clock.CurrentHour)})");
        yield return Until(() => guide != null && guide.NowText.EndsWith("on the way.", StringComparison.Ordinal), 4f, "the Now line says who is coming over");
        Note($"the Now line: \"{(guide != null ? guide.NowText : "")}\"");
        yield return Photo($"frame-2-the-parasol-opens--{ViewName(firstPerson)}");
    }

    // ------------------------------------------------------------------ frames 2 to 6: the morning's people

    IEnumerator TheMorning(CartChapter cart)
    {
        DayClock clock = DayClock.Instance;
        AceCart barrow = cart.Cart;
        QuestHud quest = QuestHud.Instance;
        int tillWas = Money, drinksWas = Quests.Counter(Quests.CountCartDrinks), repairsWas = Quests.Counter(Quests.CountCartRepairs);
        int mostBeforeTheRush = 0, mostInTheRush = 0, heard = 0, padInRush = 0;
        bool floorChecked = false, rushSeen = false, markerSeen = false, depositSeen = false, scoutSeen = false;
        float rushWaitUntil = -1f;
        int rushCoffees = 0, rushRepairs = 0;
        bool rushWatch = false;
        var rushLooks = new List<CastLooks.Seen>();   // 16 Nov 2026 (the people lane): what the rush's four are drawn in
        var met = new HashSet<CustomerBrain>();
        float until = Time.realtimeSinceStartup + 900f;
        while (cart.Now == CartChapter.Beat.Trading && Time.realtimeSinceStartup < until)
        {
            CustomerBrain[] here = FindObjectsByType<CustomerBrain>(FindObjectsInactive.Exclude);
            int atOnce = here.Count(c => c != null && c.isActiveAndEnabled && !c.IsLeaving);
            if (cart.RushOpen) mostInTheRush = Mathf.Max(mostInTheRush, atOnce);
            else mostBeforeTheRush = Mathf.Max(mostBeforeTheRush, here.Length);
            CustomerBrain atCart = here.FirstOrDefault(c => c != null && c.isActiveAndEnabled && !c.IsLeaving);
            if (!floorChecked && atCart != null) floorChecked = TheFloor(atCart, barrow);

            // The scout: over the zebra with the rush, to the place past the end of the queue; nobody's customer.
            if (!scoutSeen && cart.ScoutWatching && cart.Scout != null)
            {
                scoutSeen = true;
                Vector3 stands = cart.Scout.transform.position;
                Check(cart.RushOpen && Flat(stands - CartChapter.ScoutWatches).magnitude < .8f && cart.Scout.GetComponent<CustomerBrain>() == null
                      && cart.Scout.GetComponentInChildren<Interactable>() == null,
                    $"a grey coat has come over the zebra with the rush and stands past the end of the queue ({P(stands)}): nobody's customer, nothing to press");
            }
            // Frame 6: the rush, with the grey coat watching. A first-time player takes a minute over a coffee and the queue
            // builds; the lab is quicker, so it lets the rush's second person reach the barrow (and the scout the end of the
            // queue) before it serves the first, as far as a minute and a quarter.
            if (cart.RushOpen && rushWaitUntil < 0f) rushWaitUntil = Time.realtimeSinceStartup + 75f;
            bool rushWaited = rushWaitUntil >= 0f && Time.realtimeSinceStartup >= rushWaitUntil;
            if (cart.RushOpen && !rushSeen && !rushWaited && (atOnce < 2 || !cart.ScoutWatching))
            {
                yield return Seconds(.2f);
                continue;
            }
            if (!rushSeen && cart.RushOpen && atOnce >= 2)
            {
                rushSeen = true;
                Note($"frame 6: {atOnce} at the barrow, the scout {(cart.ScoutWatching ? "watching" : "not yet over")}; the till ${Money}");
                yield return Frame("frame-6-the-small-rush", barrow.transform.position + new Vector3(.6f, 1.2f, 1.1f));
            }
            // The deposit's bar: hopeless. (Read once the chip itself has turned to it: the step lands a moment before the chip
            // plays the last step's tick and moves on. The third whole run read it in that moment.)
            if (!depositSeen && quest != null && quest.ChipShowing && !quest.CheckpointShowing && !quest.CardShowing
                && Quests.Next(Quests.Main) != null && Quests.Next(Quests.Main).id == Quests.StepDeposit && quest.ChipWords == Quests.Next(Quests.Main).words)
            {
                depositSeen = true;
                string bar = "$" + Money.ToString("N0", System.Globalization.CultureInfo.InvariantCulture) + " / $" + Spine.Deposit.ToString("N0", System.Globalization.CultureInfo.InvariantCulture);
                Check(quest.ChipWords == "Save the deposit" && quest.ChipUnder.Trim() == bar && Money * 10 < Spine.Deposit,
                    $"with a coffee sold and a thing fixed the chip is the deposit, out of reach: \"{quest.ChipWords}\" {quest.ChipUnder.Trim()} (the till ${Money})");
                Check(quest.BarClearOfCount, "the chip's bar stops short of its count");
                HudApart("the deposit on the chip");
                yield return Photo($"frame-6-the-deposit-bar--{ViewName(view.FirstPersonSelected)}");
            }

            // Frame 5 where the lab's own hand mended the phone (Lab 1c): the message is answered by the game's own call.
            if (cart.MessageAsked && cart.MessageReply < 0 && Barks.Choosing && Barks.ChipsUp)
            {
                string was = leg;
                yield return TheMessage(cart, false, null);
                leg = was;
                continue;
            }

            // Somebody new at the barrow: whoever has waited longest (the game's own order).
            CustomerInteractable headTalk = interactor.QueueHead();
            CustomerBrain head = headTalk != null ? headTalk.Brain : null;
            bool wants = head != null && !head.IsLeaving && (head.CanHearIntake || head.CanDecide);
            if (wants && met.Contains(head))
            {
                // (A pad leg left them unheard: said in its own lines. The lab's hand takes the request, and the morning goes on.)
                Hear(head);
                yield return Frames(2);
                continue;
            }
            if (wants)
            {
                met.Add(head);
                heard++;
                bool repair = head.Record != null && head.Record.kind == JobKind.Repair;
                bool officer = head.Identity != null && head.Identity.IsRegular;
                bool nina = head.CustomerName == CartChapter.SecondName;
                NpcJourney walk = head.GetComponent<NpcJourney>();
                Note($"--- person {heard} of the morning: {head.CustomerName}, {(head.Record != null ? head.Record.Subject : "?")} " +
                     $"({(repair ? "a repair" : "a coffee")}; {Time.realtimeSinceStartup - tradingFrom:0} s after the parasol opened; the clock {DayClock.HourWords(clock.CurrentHour)}" +
                     (walk != null ? $"; set off {walk.Age:0} s ago, {walk.WaitedAtKerbs:0.0} s of it waiting at the kerb" : "") + ")");
                if (heard == 1)
                {
                    Check(officer && !repair, "the first is the Officer, for a coffee");
                    // Frame 2: the one floor marker. Ace is still at the handles, where the push left him.
                    yield return TheOneMarker(cart, head);
                    markerSeen = true;
                }
                if (heard == 2) Check(nina && repair && head.Record.Subject.IndexOf("phone", StringComparison.OrdinalIgnoreCase) >= 0 && !cart.RushOpen,
                    $"the second is {CartChapter.SecondName}, with a phone, and has the barrow to herself ({head.Record.Subject})");
                // 16 Nov 2026 (the people lane): a name keeps its face. Nina on the cart is the cast list's Nina (the key the café's
                // NPC looks lab reads: her body and palette as drawn).
                if (heard == 2 && nina)
                {
                    var (ninaOk, ninaLine) = CastLooks.WearsTheirOwn(head.gameObject, CartChapter.SecondName);
                    Check(ninaOk, $"on the cart {ninaLine}");
                }
                // The rush's four: the fifth to set off brings the pocket watch (CartChapter.BringsARepair), the others want coffee.
                // Who of them reaches the barrow first is the street's to say (their walks differ), so they are counted, not ordered.
                if (heard > 2)
                {
                    Check(cart.RushOpen, $"person {heard} comes in the rush");
                    if (repair) { rushRepairs++; rushWatch |= head.Record.Subject.IndexOf("watch", StringComparison.OrdinalIgnoreCase) >= 0; }
                    else rushCoffees++;
                    // 16 Nov 2026 (the people lane): what they are drawn in, read off the screen; a cast name wears its own.
                    rushLooks.Add(CastLooks.Look(head.gameObject, head.CustomerName));
                    if (CastList.ByName(head.CustomerName) != null)
                    {
                        var (castOk, castLine) = CastLooks.WearsTheirOwn(head.gameObject, head.CustomerName);
                        Check(castOk, $"person {heard}, in the rush: {castLine}");
                    }
                }

                if (TurnedAway && heard == 1)
                {
                    yield return PadTurnAway(head);
                    continue;
                }
                // Which hand: the pad for the visits that teach (the first coffee, the first repair) and for one coffee and the
                // second repair of the rush; the lab's own for the rest (and for all but the first in the lab that turns him away).
                bool pad = !TurnedAway && !head.CanDecide && (heard <= 2 || repair || padInRush == 0);
                if (pad && heard > 2 && !repair) padInRush++;
                if (pad)
                {
                    expectIntake = officer ? CartChapter.OfficerIntake : nina ? CartChapter.NinaIntake : "";
                    expectTaken = officer ? CartChapter.OfficerTaken : nina ? CartChapter.NinaTaken : "";
                    string name = heard == 1 ? "frame-2-the-first-coffee" : heard == 2 ? "frame-3-it-just-died" : repair ? "frame-6-the-pocket-watch" : "frame-6-a-coffee-in-the-rush";
                    yield return PadVisit(head, repair, PlayedInFirstPerson, name);
                    expectIntake = expectTaken = "";
                }
                else
                {
                    Hear(head);
                    yield return Frames(2);
                }
                continue;
            }
            // Somebody waiting for what Ace owes them.
            CustomerBrain owed = here.FirstOrDefault(c => c != null && !c.IsLeaving && c.WasAccepted && (c.HasDrinkOrder || c.ActiveJob != null && !c.IsCounterRepair));
            if (owed != null)
            {
                if (owed.ActiveJob != null && !owed.IsCounterRepair) yield return QuickRepair(owed);
                else yield return QuickDrink(owed);
                yield return Frames(2);
                continue;
            }
            yield return Seconds(.2f);
        }
        float tookAll = Time.realtimeSinceStartup - tradingFrom;
        Check(cart.Now == CartChapter.Beat.Scout, $"the morning's people served and gone, the work is done and the scout's beat begins ({tookAll:0} s after the parasol opened; the lab is quicker than a first player)");
        if (cart.Now != CartChapter.Beat.Scout) yield break;
        int drinks = Quests.Counter(Quests.CountCartDrinks) - drinksWas, repairs = Quests.Counter(Quests.CountCartRepairs) - repairsWas;
        int lostDue = TurnedAway ? 1 : 0;
        Check(spawner.SpawnedToday == CartChapter.People && heard == CartChapter.People && clock.Lost == 0 && clock.Declined == lostDue && clock.Served == drinks + repairs,
            $"{spawner.SpawnedToday} people came (its {CartChapter.People}), {clock.Served} hand-overs ({drinks} coffee(s), {repairs} repair(s)), {clock.Lost} lost, {clock.Declined} turned away{(TurnedAway ? " (the Officer)" : "")}");
        Check(rushCoffees == 3 && rushRepairs == 1 && rushWatch, $"the rush was three coffees and the pocket watch ({rushCoffees} coffee(s), {rushRepairs} repair(s){(rushWatch ? "" : ", NOT the watch")})");
        // 16 Nov 2026 (the people lane): no clones at the barrow.
        var (apart, apartLine) = CastLooks.AllApart(rushLooks, $"the {rushLooks.Count} in the rush");
        Check(rushLooks.Count == 4 && apart, apartLine);
        Check(repairs == 2 && drinks == 4 - lostDue, $"the morning was what it says: four coffees and two repairs ({drinks} and {repairs}{(TurnedAway ? "; the first coffee was turned away" : "")})");
        Check(mostBeforeTheRush <= 1 && mostInTheRush <= 3 && mostInTheRush >= 2,
            $"the first two had the barrow to themselves ({mostBeforeTheRush} at most); in the rush never more than three ({mostInTheRush} at most)");
        Check(Money > tillWas && Money - tillWas == clock.Earned, $"the till went from ${tillWas} to ${Money}: the morning's ${clock.Earned} (tips ${clock.Tips})");
        Check(Quests.Done(Quests.StepCoffees) && Quests.Done(Quests.StepRepair) && !Quests.Done(Quests.StepDeposit) && Money < Spine.Deposit,
            $"a coffee sold and a thing fixed; the deposit not saved, nor could it be (${Money} of ${Spine.Deposit})");
        Check(floorChecked, "the walkable floor at the barrow was read with a customer's own agent");
        if (!TurnedAway) Check(markerSeen, "the one floor marker was looked at");
        Check(rushSeen, "the rush was photographed with at least two at the barrow");
        Check(depositSeen, "the deposit's bar was read on the chip");
        Check(scoutSeen, "the scout was seen watching from the end of the queue before the queue was gone");
        // Frame 5: Lab 1 took a peek and Lab 1b didn't, by the pad; Lab 1c's phone was mended by the lab's own hand, and handed back
        // at once, so it may never have lit up (a quick hand-back skips the moment): said, not judged.
        if (TurnedAway) Note($"frame 5 in this lab: {(cart.MessageAsked ? (cart.MessageReply >= 0 ? "answered " + cart.MessageReply : "skipped (handed back first)") : "never asked")}");
        else Check(cart.MessageAsked && cart.MessageReply == (PlayedInFirstPerson ? 1 : 0),
            $"frame 5 was played: her phone lit up and Ace {(cart.MessageReply == 0 ? "took a peek" : cart.MessageReply == 1 ? "let it be" : "never answered")}");
        Check(clock.CurrentHour < CartChapter.Closes - .05f, $"the clock never closed the morning (it stands at {DayClock.HourWords(clock.CurrentHour)})");
    }

    // Frame 2: the Officer is at the barrow and Ace is not behind it: the one floor marker shows his place, the Now line says
    // where to go; he walks round the handles (by pad, in this lab's view) and it goes, for good.
    IEnumerator TheOneMarker(CartChapter cart, CustomerBrain officer)
    {
        leg = "frame 2";
        AceCart barrow = cart.Cart;
        Transform till = interactor.CounterStation.StandPoint;
        yield return Until(() => officer == null || officer.CanHearIntake, 75f, "the Officer comes over the zebra to the barrow");
        if (!lastWait || officer == null) yield break;
        Note($"the first of the morning reached the barrow {Time.realtimeSinceStartup - tradingFrom:0} s after the parasol opened");
        Check(!interactor.BehindCounter, "Ace is still at the handles, where the push left him: not behind his barrow");
        FloorMarker marker = FloorMarker.Instance;
        yield return Until(() => (marker = FloorMarker.Instance) != null && marker.Showing && marker.StepPlace == FloorMarker.Place.Counter, 6f,
            "the one floor marker shows his place behind the barrow");
        if (!lastWait)
        {
            marker = FloorMarker.Instance;
            Note($"the marker: {(marker == null ? "none made" : $"at {marker.StepPlace}, showing {marker.Showing}, arrived {marker.Arrived}, stand {P(marker.Stand)}, point {P(marker.Point)}")}; " +
                 $"the counter taught: {FloorMarker.Taught(FloorMarker.Place.Counter)}; the Now line: \"{(guide != null ? guide.NowText : "")}\"; " +
                 $"where it would stand: {P(FloorMarker.WhereItStands(FloorMarker.Place.Counter, till.position))} ({FloorMarker.RoofNote(FloorMarker.Place.Counter, till.position)}); " +
                 $"its diary: {string.Join(" | ", FloorMarker.Diary)}");
        }
        if (lastWait)
        {
            Check(Flat(marker.Stand - till.position).magnitude < .6f && BehindTheBarrow(barrow, marker.Stand),
                $"...at the till's place ({P(marker.Stand)}; the stand point {P(till.position)})");
            yield return Until(() => guide != null && guide.NowText.Contains("behind the cart"), 4f, "and the Now line says where: \"Go behind the cart.\"");
            Note($"the Now line: \"{(guide != null ? guide.NowText : "")}\"");
            yield return Frame("frame-2-the-one-floor-marker", till.position + Vector3.up * .1f);
        }
        // Round the handles: through the gap between the bollards east of the barrow, behind them, and up to his place.
        float began = Time.realtimeSinceStartup;
        float behind = CartChapter.BollardZ - .8f;
        Vector3 handlesEnd = new Vector3(barrow.transform.position.x + CartChapter.ClearOfShafts + .1f, 0f, behind);
        yield return WalkTo(handlesEnd, .25f, 6f);
        bool one = lastWait;
        yield return WalkTo(new Vector3(till.position.x, 0f, behind), .25f, 6f);
        bool two = lastWait;
        yield return WalkTo(till.position, .3f, 6f);
        yield return Frames(4);
        float far = Flat(movement.transform.position - till.position).magnitude;
        Check(one && two && far < .5f && interactor.BehindCounter,
            $"Ace walks round his barrow's handles to his place in {Time.realtimeSinceStartup - began:0.0} s, nothing in his way " +
            $"({far:0.00} m from the till's stand point; the turns reached: {one}, {two})");
        yield return Until(() => FloorMarker.Taught(FloorMarker.Place.Counter) && (FloorMarker.Instance == null || !FloorMarker.Instance.Showing || FloorMarker.Instance.Arrived), 4f,
            "standing on it, the marker goes");
        Check(FloorMarker.Taught(FloorMarker.Place.Tray) && FloorMarker.Taught(FloorMarker.Place.Bench) && FloorMarker.Taught(FloorMarker.Place.Machine),
            "it is the only one on the cart (the tray's, the bench's and the machine's are the café's to teach)");
    }

    // The walkable floor at the barrow, read with an arrival's own agent: the queue's places and the gate are on it, the
    // barrow itself is a hole in it.
    bool TheFloor(CustomerBrain someone, AceCart barrow)
    {
        NavMeshAgent agent = someone.GetComponent<NavMeshAgent>();
        if (agent == null) return true;
        var filter = new NavMeshQueryFilter { agentTypeID = agent.agentTypeID, areaMask = NavMesh.AllAreas };
        CounterQueue queue = FindAnyObjectByType<CounterQueue>();
        var off = new List<string>();
        if (queue != null)
            for (int i = 0; i < queue.SlotCount; i++)
            {
                Vector3 p = queue.SlotPoint(i).position;
                if (!NavMesh.SamplePosition(p, out NavMeshHit hit, .3f, filter) || Flat(hit.position - p).magnitude > .12f) off.Add("queue place " + i + " " + P(p));
            }
        if (!NavMesh.SamplePosition(CartChapter.Gate, out NavMeshHit gate, .3f, filter) || Flat(gate.position - CartChapter.Gate).magnitude > .12f) off.Add("the gate " + P(CartChapter.Gate));
        Check(off.Count == 0, "the queue's places and the gate are on the walkable floor" + (off.Count > 0 ? "; OFF IT: " + string.Join(", ", off) : ""));
        Vector3 middle = barrow.transform.position;
        bool hole = !NavMesh.SamplePosition(middle, out NavMeshHit under, .15f, filter);
        Check(hole, $"the barrow is a hole in the walkable floor (its middle {P(middle)}: {(hole ? "nothing within 0.15 m" : "floor at " + P(under.position))})");
        Check(agent.isOnNavMesh, $"{someone.CustomerName} stands on it ({P(someone.transform.position)})");
        return true;
    }

    // The first customer turned away (the path no lab covered on 10 Nov): by pad, in the talk, the second reply.
    IEnumerator PadTurnAway(CustomerBrain who)
    {
        leg = "the-officer-turned-away";
        string name = who.CustomerName;
        DayClock clock = DayClock.Instance;
        int lost = clock.Lost, declined = clock.Declined, till = Money;
        yield return Until(() => who == null || who.CanHearIntake, 75f, $"{leg}: {name} is at the barrow");
        if (!lastWait || who == null) yield break;
        Transform stand = interactor.CounterStation.StandPoint;
        PutAce(stand.position, stand.eulerAngles.y);
        yield return Frames(6);
        string prompt = interactor.CurrentPrompt ?? "";
        // 16 Nov 2026 (round 1, hole A3: this passed reading "Talk to Officer" while the café's card says "Talk to the Officer."):
        // the prompt names him as every prompt names a person (DayOneGuideUI.Called), and his name is his job, so "the Officer".
        // The words are built here from his profile, not asked of Called, so a wrong Called can't pass it.
        bool his = who.Identity != null && who.Identity.Profile != null && who.Identity.Profile.PersistentId == OfficerStory.ProfileId;
        string said = "Talk to " + (his ? "the " + name : name);
        Check(prompt == said, $"{leg}: the prompt names him across the barrow as the café's card does (\"{said}\"): \"{prompt}\"");
        yield return PadPress(GamepadButton.South);
        yield return Until(() => conversation.InConversation, 3f, $"{leg}: ✕ starts the talk");
        if (!lastWait) yield break;
        yield return Until(() => conversation.RepliesShowing, ReadingWait, $"{leg}: his order is said and the replies come up");
        if (!lastWait) { yield return PadPress(GamepadButton.South); yield return Until(() => conversation.RepliesShowing, 4f, $"{leg}: ...after a press"); }
        int refuse = -1;
        for (int i = 0; i < conversation.Replies.Count; i++) if (conversation.Replies[i].Kind == ReplyKind.Refuse) refuse = i;
        Check(refuse >= 0, $"{leg}: turning him away is offered ({string.Join(" / ", conversation.ReplyTexts)})");
        if (refuse < 0) { conversation.End(); yield break; }
        for (int step = 0; step < 6 && conversation.Highlighted != refuse; step++)
        {
            yield return PadPress(conversation.Highlighted < refuse ? GamepadButton.DpadDown : GamepadButton.DpadUp);
            yield return Frames(3);
        }
        Check(conversation.Highlighted == refuse, $"{leg}: the D-pad moves the highlight onto \"{conversation.Replies[refuse].Text}\"");
        yield return Photo($"{leg}-1-the-reply");
        yield return PadPress(GamepadButton.South);
        yield return Until(() => who == null || who.IsLeaving, 3f, $"{leg}: ✕ turns him away");
        Note($"{leg}: he says \"{Short(conversation.CurrentLine)}\"");
        yield return Await(() => !conversation.InConversation, 6f);
        if (conversation.InConversation) yield return PadPress(GamepadButton.South);
        yield return Until(() => !conversation.InConversation, 4f, $"{leg}: the talk closes");
        yield return AfterBlend();
        // (Turned away is the day's "declined": "lost" is someone who gave up waiting.)
        Check(clock.Declined == declined + 1 && clock.Lost == lost && Money == till && !Quests.Done(Quests.StepCoffees),
            $"{leg}: he leaves without his coffee (declined {clock.Declined}, lost {clock.Lost}), nothing is paid, and \"Sell a coffee\" is still to do");
        Tidy();
    }

    // ------------------------------------------------------------------ frames 7 and 8: the scout, the agreement

    IEnumerator TheScout(CartChapter cart)
    {
        leg = "frame 7";
        DayClock clock = DayClock.Instance;
        AceCart barrow = cart.Cart;
        HudCorners hud = HudCorners.Instance;
        QuestHud quest = QuestHud.Instance;
        Transform till = interactor.CounterStation.StandPoint;
        float hour = clock.CurrentHour;
        Check(cart.Scout != null, "the scout is on the street (a body of the customers' own kind, in a look kept for the scout alone)");
        yield return Until(() => cart.ScoutAtTheTill, 110f, "the queue gone, the grey coat steps up to the barrow");
        if (!lastWait) yield break;
        Check(Mathf.Abs(clock.CurrentHour - hour) < .01f, $"the clock stopped when the work was done ({DayClock.HourWords(clock.CurrentHour)})");
        if (hud != null) Check(hud.SignWord == "CLOSED", $"the HUD's sign reads {hud.SignWord}: the barrow has stopped trading");
        Check(FindObjectsByType<CustomerBrain>(FindObjectsInactive.Exclude).Length == 0 && spawner.SpawnedToday == CartChapter.People, "nobody else comes");
        CounterQueue queue = FindAnyObjectByType<CounterQueue>();
        Vector3 at = cart.Scout != null ? cart.Scout.transform.position : Vector3.zero;
        Check(cart.Scout != null && queue != null && Flat(at - queue.SlotPoint(0).position).magnitude < .6f && InFrontOfTheBarrow(barrow, at),
            $"the scout stands at the barrow's first place ({P(at)})");
        PutAce(till.position, till.eulerAngles.y);
        yield return Frames(4);
        if (firstPerson)
        {
            // (Looking away from the scout: with the prompt on them the line steps aside.)
            view.LookTo(120f, 10f);
            yield return Frames(6);
            yield return Until(() => guide != null && guide.NowText == CartChapter.ScoutLine, 4f, $"looking away, the Now line says \"{CartChapter.ScoutLine}\"");
            yield return LookAt(at + Vector3.up * 1.25f);
        }
        yield return Frames(4);
        string prompt = interactor.CurrentPrompt ?? "";
        Check(prompt == CartChapter.ScoutWords && interactor.Focused is ScoutTalk && !interactor.PromptIsReason,
            $"across the barrow the prompt is \"{prompt}\" ({(firstPerson ? "the crosshair on the scout" : "from above, at the till")})");
        yield return Frame("frame-7-the-scout-steps-up", at + Vector3.up * 1.25f);
        if (firstPerson) yield return LookAt(at + Vector3.up * 1.25f);
        yield return Frames(3);

        // The scout's scene: ✕ moves it on. HQ's card comes down on "HQ."; the deposit's bar fills on the line after it.
        int checkpoints = quest != null ? quest.CheckpointsPlayed : 0, waiting = quest != null ? quest.Waiting : 0;
        yield return PadPress(GamepadButton.South);
        yield return Until(() => cart.Now == CartChapter.Beat.Signing && Barks.ScenePlaying && cart.ScenesBegun == 1, 2f, "✕ begins the scout's scene; Ace is held");
        if (!lastWait) yield break;
        Check(PlayerMovement.Held && interactor.Focused == null, "the scene holds him (nothing else takes ✕)");
        // Frame 5's echo: she opens with what she saw.
        string opens = cart.ReadTheMessage ? CartChapter.ScoutReadLine.text : CartChapter.ScoutLines[0].text;
        Check(cart.ScoutOpened == opens, $"she opens with \"{cart.ScoutOpened}\" ({(cart.ReadTheMessage ? "he read Nina's message" : "he didn't read it")}; wanted \"{opens}\")");
        bool cardSeen = false, barSeen = false;
        int line = -1, lines = 0;
        float sceneUntil = Time.realtimeSinceStartup + 70f;
        while (Barks.ScenePlaying && cart.ScenesBegun == 1 && Time.realtimeSinceStartup < sceneUntil)
        {
            if (Barks.SceneLine != line)
            {
                line = Barks.SceneLine;
                lines++;
                yield return Seconds(.9f);   // (read)
                if (!cardSeen && cart.Card != null)
                {
                    cardSeen = true;
                    Check(OnTheBarrow(barrow, cart.Card.transform.position), $"HQ's card is laid on the worktop ({P3(cart.Card.transform.position)})");
                    Check(ClearOnTheTop(barrow, cart.Card, out string cardOn), "...on a clear stretch of it" + cardOn);
                    yield return Photo($"frame-7-hqs-card--{ViewName(view.FirstPersonSelected)}");
                }
                if (!barSeen && Quests.Done(Quests.StepDeposit))
                {
                    barSeen = true;
                    Check(Money < Spine.Deposit, $"the deposit is saved in one stroke, by HQ's hand: the till is still ${Money}");
                    yield return Seconds(.5f);
                    yield return Photo($"frame-7-the-deposit-fills--{ViewName(view.FirstPersonSelected)}");
                }
            }
            yield return PadPress(GamepadButton.South);
            yield return Seconds(.35f);
        }
        Check(lines == CartChapter.ScoutLines.Length && cardSeen && barSeen,
            $"the scout's scene played its {CartChapter.ScoutLines.Length} lines ({lines}), HQ's card came down ({cardSeen}) and the bar filled ({barSeen})");

        // The agreement: forty pages, two replies, his name on the last.
        leg = "frame 8";
        yield return Until(() => cart.ScenesBegun == 2 && Barks.ScenePlaying, 4f, "the agreement's scene follows");
        if (!lastWait) yield break;
        yield return Until(() => Barks.Choosing && Barks.ChipsUp, 8f, "after \"Forty pages\" the scene waits for Ace's reply");
        if (!lastWait) yield break;
        Check(cart.Agreement != null && OnTheBarrow(barrow, cart.Agreement.transform.position), "the agreement lies on the worktop");
        string pagesOn = "";
        bool pagesClear = cart.Agreement != null && ClearOnTheTop(barrow, cart.Agreement, out pagesOn);
        bool apart = cart.Agreement == null || cart.Card == null || !Overlap(Footprint(cart.Agreement.transform), Footprint(cart.Card.transform));
        Check(pagesClear && apart, "...on a clear stretch of it, beside HQ's card" + pagesOn + (apart ? "" : "; IT LIES ON HQ's card"));
        Check(Barks.ReplyText(0) == CartChapter.AgreementReplies[0].text && Barks.ReplyText(1) == CartChapter.AgreementReplies[1].text && Barks.Highlighted == 0,
            $"the two replies: \"{Barks.ReplyText(0)}\" (highlighted) and \"{Barks.ReplyText(1)}\"");
        yield return Frame("frame-8-forty-pages", cart.Agreement != null ? cart.Agreement.transform.position : barrow.transform.position + Vector3.up * AceCart.Top);
        // Lab 1 reads it first (the D-pad down, then ✕); Lab 1b signs (✕); Lab 1c signs by the game's own call.
        int reply = Roof ? 1 : 0;
        if (TurnedAway) Check(Barks.Choose(reply), "the lab's hand picks the first reply");
        else
        {
            if (reply == 1)
            {
                yield return PadPress(GamepadButton.DpadDown);
                yield return Frames(3);
                Check(Barks.Highlighted == 1, "the D-pad moves the highlight to the second reply");
            }
            yield return Seconds(Barks.PickGuard + .1f);
            yield return PadPress(GamepadButton.South);
        }
        yield return Until(() => !Barks.Choosing && cart.Replied == reply, 3f, $"Ace answers: \"{CartChapter.AgreementReplies[reply].text}\"");
        sceneUntil = Time.realtimeSinceStartup + 70f;
        bool signed = false;
        while (Barks.ScenePlaying && Time.realtimeSinceStartup < sceneUntil)
        {
            if (!signed && cart.SignatureWords.Length > 0)
            {
                signed = true;
                yield return Seconds(.5f);
                yield return Photo($"frame-8-his-name-on-the-last-page--{ViewName(view.FirstPersonSelected)}");
            }
            yield return Seconds(.9f);
            yield return PadPress(GamepadButton.South);
            yield return Seconds(.35f);
        }
        Check(!Barks.ScenePlaying && cart.SignatureWords.Length > 0, $"whichever reply, his name is on it: \"{RecapPhone.Plain(cart.SignatureWords)}\"");
        if (quest != null) Note($"the chip: {quest.CheckpointsPlayed - checkpoints} checkpoint(s) played during the scenes, {quest.Waiting - waiting} more waiting for the HUD");
    }

    // ------------------------------------------------------------------ frame 9: the keys, dusk, the door

    IEnumerator TheKeys(CartChapter cart)
    {
        leg = "frame 9";
        DayClock clock = DayClock.Instance;
        AceCart barrow = cart.Cart;
        HudCorners hud = HudCorners.Instance;
        QuestHud quest = QuestHud.Instance;
        CafeDaylight daylight = FindAnyObjectByType<CafeDaylight>();
        int cards = SpineCard.Shown;
        yield return Until(() => SpineCard.Showing && cart.Now == CartChapter.Beat.Dusk, 5f, "the scene over, the keys' card comes up");
        if (!lastWait) yield break;
        Check(SpineCard.Words == CartChapter.KeysTitle + " · " + CartChapter.KeysLine, $"it says \"{SpineCard.Words}\"");
        yield return Seconds(1.6f);   // under it the hour turns
        Check(daylight != null && daylight.HourOverride.HasValue && Mathf.Abs(daylight.HourOverride.Value - CartChapter.DuskHour) < .01f
              && Mathf.Abs(clock.CurrentHour - CartChapter.DuskHour) < .02f,
            $"under it the day has gone to dusk: the light's hour {(daylight != null && daylight.HourOverride.HasValue ? DayClock.HourWords(daylight.HourOverride.Value) : "the clock's")}, the window's {DayClock.HourWords(clock.CurrentHour)}");
        Check(!barrow.ParasolOpen && barrow.LanternLit, "the parasol is furled and the lantern lit");
        Check(cart.Scout == null && FindObjectsByType<CustomerBrain>(FindObjectsInactive.Exclude).Length == 0 && (cart.Card == null || !cart.Card.activeSelf)
              && (cart.Agreement == null || !cart.Agreement.activeSelf),
            "the scout has gone, the street is empty of the morning's people, the papers are off the worktop");
        Check(BehindTheBarrow(barrow, movement.transform.position) && Mathf.Abs(Mathf.DeltaAngle(movement.transform.eulerAngles.y, 0f)) < 8f, $"Ace is at his barrow, facing the shop ({P(movement.transform.position)})");
        yield return Photo("frame-9-the-keys-card");
        Check(SpineCard.PressForLab(), "a press takes the card away");
        yield return Until(() => !SpineCard.Showing, 3f, "the card lifts");
        yield return Until(() => cart.Now == CartChapter.Beat.Keys && cart.Shop != null && cart.Shop.Opened && cart.CrossingOpen, 6f,
            "a breath later the shop opens before his eyes, and the zebra is open");
        if (!lastWait) yield break;
        Check(cart.CarsHeld, "the cars are held short of the zebra from here (the street's own road block, active)");
        if (firstPerson) { view.LookTo(2f, -2f); yield return Frames(4); }
        yield return Seconds(.3f);
        yield return Photo($"frame-9-the-paper-coming-off--{ViewName(view.FirstPersonSelected)}");
        yield return Until(() => !cart.Shop.Opening, 10f, "the paper is off every pane");
        GameObject root = GameObject.Find(ShutShop.CafeRoot);
        Transform words = root != null ? root.transform.Find(ShutShop.Words) : null;
        Check(cart.Shop.PanesPapered == 0 && words != null && words.gameObject.activeInHierarchy,
            $"...{cart.Shop.PanesPapered} panes papered, and the café's name is up over the door");
        if (hud != null) Check(hud.SignWord == "CLOSED" && !hud.LastOrders, $"the HUD's sign stays {hud.SignWord} (never last orders)");
        if (quest != null)
        {
            yield return Until(() => !quest.CheckpointShowing && !quest.CardShowing && quest.ChipShowing, 10f, "the chip settles");
            QuestStep next = Quests.Next(Quests.Main);
            Check(next != null && next.id == Quests.StepHome && quest.ChipWords == next.words, $"the chip is the last step: \"{quest.ChipWords}\" over \"{quest.ChipUnder.Trim()}\"");
        }
        yield return Until(() => guide != null && guide.NowText == CartChapter.CrossLine, 4f, $"the Now line says \"{CartChapter.CrossLine}\"");
        yield return Seconds(.8f);
        yield return Frame("frame-9-the-keys-at-dusk", new Vector3(0f, 1.6f, 0f));

        // The way over, by pad: round the handles, onto the pavement, over the zebra, up the apron to his door.
        float began = Time.realtimeSinceStartup;
        float behind = CartChapter.BollardZ - .8f;
        float round = barrow.transform.position.x + CartChapter.ClearOfShafts + .1f;
        bool Home() => cart.Now == CartChapter.Beat.Home;
        yield return WalkTo(new Vector3(movement.transform.position.x, 0f, behind), .25f, 5f, Home);
        yield return WalkTo(new Vector3(round, 0f, behind), .25f, 6f, Home);
        yield return WalkTo(new Vector3(round, 0f, CartChapter.Pitch.z + 1.15f), .25f, 6f, Home);
        yield return WalkTo(new Vector3(CartChapter.ZebraX, 0f, CartChapter.KerbZ - .25f), .25f, 6f, Home);
        Check(lastWait, $"round his barrow to the kerb at the zebra's landing ({P(movement.transform.position)})");
        yield return WalkTo(new Vector3(CartChapter.ZebraX, 0f, (CartChapter.KerbZ + CartChapter.NorthKerbZ) * .5f), .3f, 8f, Home);
        Check(lastWait && movement.transform.position.z > CartChapter.KerbZ + 1f, $"the kerb's fence is open along the crossing: he is on the zebra ({P(movement.transform.position)}, his feet at {movement.transform.position.y - 1f:0.00})");
        if (!Home()) yield return Frame("frame-9-crossing-the-zebra", new Vector3(0f, 1.6f, 0f));
        yield return WalkTo(new Vector3(CartChapter.ZebraX, 0f, CartChapter.ApronZ - .4f), .3f, 8f, Home);
        Check(lastWait, $"...and up onto the north pavement ({P(movement.transform.position)})");
        int money = Money;
        cards = SpineCard.Shown;
        int reloads = TitleScreen.Reloads;
        yield return WalkTo(CartChapter.DoorStep, .4f, 10f, Home);
        yield return Until(Home, 3f, $"at his door the last step lands ({P(movement.transform.position)}; {Time.realtimeSinceStartup - began:0.0} s from his barrow)");
        if (!lastWait) yield break;
        Check(Quests.Done(Quests.StepHome) && Quests.Done(Quests.CartKeys), "\"Open your shop\" is done, and with it \"Get the keys\"");
        yield return Until(() => SpineCard.Showing, 3f, "the chapter's last card comes up");
        if (!lastWait) yield break;
        Check(SpineCard.Shown == cards + 1 && SpineCard.Words == CartChapter.HomeTitle + " · " + CartChapter.HomeLine, $"it says \"{SpineCard.Words}\"");
        SaveData cafe = ReadLabSave(out string why);
        Check(cafe != null && cafe.chapter == Spine.Cafe && cafe.day == 1 && !cafe.dayCompleted && cafe.money == money
              && cafe.quests != null && cafe.quests.doneQuests.Contains(Quests.CartKeys) && cafe.quests.cartMornings == 1,
            cafe != null
                ? $"the café's first checkpoint is on disk: chapter {cafe.chapter}, day {cafe.day}, ${cafe.money} (all of the cart's ${money}: HQ paid the deposit), {cafe.quests.cartMornings} cart morning on record"
                : "the café's checkpoint could be read (" + why + ")");
        Check(cafe != null && cafe.cafe != null && cafe.cafe.format > 0 && cafe.cafe.sheetsLeft != null && cafe.cafe.sheetsLeft.Length > 0 && cafe.reputation == 0 && cafe.starsEarned == 0,
            cafe != null && cafe.cafe != null ? $"...a new game's café: {cafe.cafe.pieces.Length} pieces, {cafe.cafe.sheetsLeft.Length} dust sheets lying, no stars" : "...with its café's layout");
        yield return Seconds(1.2f);
        yield return Photo("keys-01-the-last-card");
        SpineCard.PressForLab();
        yield return Until(() => TitleScreen.Reloads > reloads && DayClock.Instance != null && Spine.InCafe && !CartChapter.Active, 30f,
            "the scene reloads into the café");
        keysTaken = lastWait;
        moneyAtKeys = money;
        morningsPlayed = 1;
    }

    // ------------------------------------------------------------------ frames, walking

    // A paper on the barrow's top lies on no other thing there: the basket, the tin, the machine, the bench's mat, the cups.
    bool ClearOnTheTop(AceCart barrow, GameObject paper, out string on)
    {
        on = "";
        if (barrow == null || paper == null) return false;
        Rect lies = Footprint(paper.transform);
        var under = new List<string>();
        void Over(string name, Transform thing) { if (thing != null && Overlap(lies, Footprint(thing))) under.Add(name); }
        Over("the basket", barrow.Basket);
        Over("the tin", barrow.Tin);
        Over("the machine", barrow.Machine);
        Over("the mat", MatTransform(Bench()));
        BeverageCupSupply stack = Stack();
        Over("the cups", stack != null ? stack.transform : null);
        if (under.Count > 0) on = "; IT LIES ON " + string.Join(", ", under);
        return under.Count == 0;
    }

    // What a thing covers of the ground plan (its renderers' bounds, flat).
    static Rect Footprint(Transform thing)
    {
        Bounds all = default;
        bool any = false;
        foreach (Renderer r in thing.GetComponentsInChildren<Renderer>())
        {
            if (!r.enabled) continue;
            if (!any) { all = r.bounds; any = true; }
            else all.Encapsulate(r.bounds);
        }
        return any ? new Rect(all.min.x, all.min.z, all.size.x, all.size.z) : new Rect(thing.position.x, thing.position.z, 0f, 0f);
    }

    static bool Overlap(Rect a, Rect b) => a.width > 0f && b.width > 0f && a.Overlaps(b);

    // His fists on the barrow's grips (the Sidekick body: measured as the hold is applied).
    static bool HandsOn(AceBody body) => body.HoldGapLeft >= 0f && body.HoldGapLeft < .05f && body.HoldGapRight >= 0f && body.HoldGapRight < .05f;
    static string HandsWords(AceBody body) => $"the left fist {body.HoldGapLeft * 100f:0.0} cm from its grip, the right {body.HoldGapRight * 100f:0.0} cm";

    // A look from somewhere other than the game's camera, for the notes only (never what a player sees): a camera of the
    // lab's own draws one frame into its own texture. Nothing on the screen changes.
    IEnumerator CloseLook(string name, Vector3 from, Vector3 at, float fov = 40f)
    {
        Camera main = Camera.main;
        var go = new GameObject("Spine lab close look") { hideFlags = HideFlags.DontSave };
        go.transform.SetPositionAndRotation(from, Quaternion.LookRotation(at - from, Vector3.up));
        Camera cam = go.AddComponent<Camera>();
        if (main != null)
        {
            cam.cullingMask = main.cullingMask;
            cam.clearFlags = main.clearFlags;
            cam.backgroundColor = main.backgroundColor;
        }
        cam.fieldOfView = fov;
        cam.nearClipPlane = .05f;
        cam.farClipPlane = 300f;
        cam.depth = -50f;
        var target = new RenderTexture(1280, 720, 24, RenderTextureFormat.ARGB32);
        cam.targetTexture = target;
        yield return null;
        yield return new WaitForEndOfFrame();
        RenderTexture was = RenderTexture.active;
        RenderTexture.active = target;
        var shot = new Texture2D(target.width, target.height, TextureFormat.RGB24, false);
        shot.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
        shot.Apply();
        RenderTexture.active = was;
        File.WriteAllBytes(Path.Combine(folder, name + ".jpg"), shot.EncodeToJPG(88));
        photos++;
        Destroy(shot);
        cam.targetTexture = null;
        Destroy(go);
        target.Release();
        Destroy(target);
    }

    // A frame of the storyboard, photographed in the view being played and then in the other (the view is put back).
    // lookAt: what the first-person photo looks at.
    IEnumerator Frame(string name, Vector3 lookAt)
    {
        bool played = view.FirstPersonSelected;
        for (int pass = 0; pass < 2; pass++)
        {
            bool inFirstPerson = pass == 0 ? played : !played;
            if (view.FirstPersonSelected != inFirstPerson)
            {
                if (!view.SetFirstPerson(inFirstPerson))
                {
                    Note($"{name}: the view couldn't be changed for its second photo");
                    break;
                }
                yield return Seconds(1.2f);
            }
            if (inFirstPerson)
            {
                Vector2 a = AimAssist.Angles(Eye(), lookAt);
                view.LookTo(a.x, a.y);
                yield return Frames(6);
            }
            yield return AfterBlend();
            yield return Photo($"{name}--{ViewName(inFirstPerson)}");
        }
        if (view.FirstPersonSelected != played)
        {
            view.SetFirstPerson(played);
            yield return Seconds(1.2f);
        }
        yield return Frames(3);
    }

    // Ace walked by the pad to a place on the ground, the way a player walks him in the view he is in: from above the left stick
    // is the picture's own directions; in first person he turns to face the place and pushes the stick forward. lastWait: he
    // got there (or what he was walking for happened).
    IEnumerator WalkTo(Vector3 target, float within, float seconds, Func<bool> stop = null)
    {
        float until = Time.realtimeSinceStartup + seconds;
        bool stopped = false;
        while (Time.realtimeSinceStartup < until)
        {
            if (stop != null && Safe(stop)) { stopped = true; break; }
            Vector3 to = Flat(target - movement.transform.position);
            if (to.magnitude <= within) break;
            Vector3 way = to.normalized;
            float push = Mathf.Clamp(to.magnitude / .9f, .4f, 1f);
            if (view.WalkingFirstPerson)
            {
                view.LookTo(Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg, 8f);
                PadHold(new GamepadState { leftStick = new Vector2(0f, push) });
            }
            else
            {
                Vector3 local = Quaternion.Euler(0f, -view.MovementYaw, 0f) * way;
                PadHold(new GamepadState { leftStick = new Vector2(local.x, local.z) * push });
            }
            yield return null;
        }
        PadRelease();
        yield return Frames(3);
        lastWait = stopped || Flat(target - movement.transform.position).magnitude <= within + .4f;
    }

    // ------------------------------------------------------------------ the café's Day 1, after the keys

    IEnumerator TheCafeAfterTheKeys()
    {
        leg = "the café";
        yield return Until(() => DayClock.Instance != null && DayClock.Instance.IsOpen && !DayClock.Instance.DayOver && Camera.main != null,
            30f, "the café's Day 1 is open");
        if (!lastWait) yield break;
        if (!Find()) yield break;
        DayClock clock = DayClock.Instance;
        Check(Spine.InCafe && Spine.ChapterChanges == 1 && !CartChapter.Active && SaveManager.Instance != null && SaveManager.Instance.HasSave,
            $"chapter {Spine.Chapter}: the café, from its checkpoint (the chapter changed {Spine.ChapterChanges} time)");
        CafeDaylight daylight = FindAnyObjectByType<CafeDaylight>();
        Check(daylight == null || !daylight.HourOverride.HasValue, "the dusk went with the cart's scene: the café's light is its own clock's again");
        Check(clock.Day == 1 && clock.OpeningHour > CartChapter.Opens + .5f && clock.ClosingHour > CartChapter.Closes + .5f && Weekdays.Label(1) == "Monday · Day 1",
            $"it is the café's Day 1, \"{Weekdays.Label(1)}\": {DayClock.HourWords(clock.OpeningHour)} to {DayClock.HourWords(clock.ClosingHour)} in {clock.DayLengthSeconds:0} s");
        Check(Money == moneyAtKeys, $"the till holds all the cart made: ${Money} (HQ paid the deposit; nothing was taken off)");
        Check(Quests.Done(Quests.CartKeys) && Quests.CartMornings == morningsPlayed && Quests.Main != null && Quests.Main.id == Quests.SecondAces,
            $"the cart's quest is done on record ({Quests.CartMornings} mornings), and the café's is \"{(Quests.Main != null ? Quests.Main.title : "none")}\"");
        // 16 Nov 2026 (the ledger's hole 9; the lead's call: "what the cart taught counts as taught"): the café reads it from its
        // checkpoint, reloaded from the file (Spine.CartTaught: the quests' own hand-over counters). This morning handed coffees and
        // repairs over, so the counter's marker counts as taught and the first repair's teaching is off; the tray's, the bench's and
        // the machine's are still the café's to teach. (What then comes out on the café's Day 1, counted on the screen, is the Day 1
        // guide lab's, after the cart: it starts from such a checkpoint.)
        int soldThere = Quests.Counter(Quests.CountCartDrinks), fixedThere = Quests.Counter(Quests.CountCartRepairs);
        bool counterTaught = FloorMarker.Taught(FloorMarker.Place.Counter), firstRepairOn = Spine.FirstRepair(clock);
        Check(soldThere > 0 && fixedThere > 0 && Spine.CartTaught(Spine.CartLesson.TheTill) && Spine.CartTaught(Spine.CartLesson.TheFirstRepair)
              && counterTaught && !firstRepairOn
              && !FloorMarker.Taught(FloorMarker.Place.Tray) && !FloorMarker.Taught(FloorMarker.Place.Bench) && !FloorMarker.Taught(FloorMarker.Place.Machine),
            $"what the cart taught counts as taught, from the café's checkpoint ({soldThere} coffee(s) and {fixedThere} repair(s) handed over there): the counter's " +
            $"marker won't come out ({(counterTaught ? "taught" : "NOT taught")}), the first repair's card won't show ({(firstRepairOn ? "IT WOULD" : "off")}); " +
            "the tray's, the bench's and the machine's are still the café's to teach");

        // The stations are the café's again, where the scene has them; the patio is dressed; the street's routes are whole.
        Transform till = interactor.CounterStation.StandPoint, drinks = interactor.DrinksStation.StandPoint, bench = Bench().StandPoint;
        Check(till.position.z > 10f && drinks.position.z > 10f && bench.position.z > 10f && movement.transform.position.z > 5f,
            $"the till, the machine and the bench are inside the café again (stand points {P(till.position)}, {P(drinks.position)}, {P(bench.position)}; Ace at {P(movement.transform.position)})");
        Check(spawner.transform.position.z > -2f && spawner.transform.position.z < 0f && CafeArrivals.SkipPoint == null,
            $"people come in by the door again ({P(spawner.transform.position)}), along the whole of their routes");
        GameObject root = GameObject.Find("ACE'S CAFE - layout study 02");
        Transform bistro = root != null ? root.transform.Find("08 - front patio bistro nook") : null;
        Transform words = root != null ? root.transform.Find("30 - cafe redesign/Street 1 - the storefront's words") : null;
        // 29 Nov 2026 (the café's stage; CafeStage): what the cart put away is back, and of it the pavement's pieces now stand as the
        // stars say: on this Day 1, with no star, the name is up and the A-board, the planters and the table have not arrived yet.
        bool frontRight = CafeStage.FrontAsItsStarsSay(out string front);
        Check(bistro != null && bistro.gameObject.activeInHierarchy && words != null && words.gameObject.activeInHierarchy && frontRight,
            "the café's name is over its door and nothing the cart put away stayed away; the pavement is as the stars have it (" + front + ")");
        Check(FindAnyObjectByType<AceCart>() == null && FindAnyObjectByType<ShutShop>() == null && CartChapter.Instance == null,
            "the barrow and the shut shop's set are gone with the cart's scene");
        Check(!NavMesh.SamplePosition(CartChapter.Pitch + new Vector3(0f, 0f, 1f), out NavMeshHit strip, .6f, NavMesh.AllAreas),
            "...and so is the pavement's walkable strip (nobody can be sent across the street by the café's day)");
        GameObject zebra = root != null && root.transform.Find("19 - Cafe parking and arrivals/Zebra crossing outside the café") != null
            ? root.transform.Find("19 - Cafe parking and arrivals/Zebra crossing outside the café").gameObject : null;
        Transform parking = root != null ? root.transform.Find("19 - Cafe parking and arrivals/Car park dressing/Ace's Café customer parking sign") : null;
        Transform passer = root != null ? root.transform.Find("15 - POLYGON City streets/Pedestrians/City pedestrian - front shops") : null;
        Transform tree = root != null ? root.transform.Find("19 - Cafe parking and arrivals/Car park dressing/SM_Env_Tree_02") : null;
        Check(zebra != null && zebra.GetComponentsInChildren<Transform>(false).Count(t => t.name.StartsWith("Pedestrian crossing sign", StringComparison.Ordinal)) >= 1
              && parking != null && parking.gameObject.activeInHierarchy && passer != null && passer.gameObject.activeInHierarchy && tree != null && tree.gameObject.activeInHierarchy,
            "the street is as it was: the zebra's sign, the car park's board and its tree, the passer-by on the south pavement");
#if UNITY_EDITOR
        CafeArrivals arrivals = FindAnyObjectByType<CafeArrivals>();
        Check(arrivals != null && arrivals.EditorFootRoutes != null && arrivals.EditorFootRoutes.Length == 3 && arrivals.EditorStalls != null && arrivals.EditorStalls.Length == 3,
            $"...and its walks are the café's own again ({(arrivals != null && arrivals.EditorFootRoutes != null ? arrivals.EditorFootRoutes.Length : 0)} walking routes, {(arrivals != null && arrivals.EditorStalls != null ? arrivals.EditorStalls.Length : 0)} parking bays)");
#endif
        CafeLayout layout = CafeLayout.Instance;
        Quests.Sheets(out int lying, out int sheets);
        Check(layout != null && layout.AppliedFrom == CafeLayout.Source.SavedLayout && sheets > 0 && lying == sheets,
            $"the room is the half-finished café a new game opens: {(layout != null ? layout.Seats : 0)} seats, {lying} of {sheets} dust sheets lying ({(layout != null ? layout.AppliedFrom.ToString() : "no layout")})");
        Vector2 arc = view.OverheadArc;
        Check(arc.y >= 180f && view.OverheadLimits.x >= 37.5f, $"the overhead view is the café's own again (the whole turn, {view.OverheadAngle.z:0.0} m, no lower than {view.OverheadLimits.x:0}°)");
        Check(FindObjectsByType<PatronSpawner>(FindObjectsInactive.Exclude).Any(p => p.enabled), "the café's patrons can come again");

        // The café's quest on the HUD and the phone.
        HudCorners hud = HudCorners.Instance;
        QuestHud quest = QuestHud.Instance;
        yield return Until(() => hud != null && hud.Showing && quest != null && quest.ChipShowing, 12f, "the café's HUD is up, the quest's chip under its column");
        if (hud != null && quest != null)
        {
            QuestStep next = Quests.Next(Quests.Main);
            // 15 Nov 2026 (the UI pass): at the HUD's floor the weekday goes short on the sill ("Mon · Day 1").
            Check(hud.CafeFrontShowing && (hud.ClockLine.StartsWith("Monday · Day 1", StringComparison.Ordinal) || hud.ClockLine.StartsWith("Mon · Day 1", StringComparison.Ordinal)),
                $"the stars' road is back under the jar, the window says \"{hud.ClockLine}\"");
            // 16 Nov 2026 (HQ's ladder): the café's first step is its first star's rung, named as the ledger names it, counting the
            // reputation towards it on the chip's bar.
            string counted = next != null ? Quests.CountWords(next) : "";
            Check(next != null && next.id == Quests.StepStar(1) && quest.ChipWords == ReputationRules.NameOf(1) && quest.ChipUnder.Trim() == counted
                  && counted.EndsWith(" / " + ReputationRules.StarThresholds[0], StringComparison.Ordinal),
                $"the chip is HQ's first rung: \"{quest.ChipWords}\" {quest.ChipUnder.Trim()}");
            Check(quest.Waiting == 0, $"nothing of the cart's is waiting to be said (its checkpoints went with its scene; waiting {quest.Waiting})");
            yield return Seconds(1.5f);
            HudApart("the café's Day 1");
            yield return Photo("cafe-01-day-1-after-the-keys");
        }
        PausePhone pause = PausePhone.Instance;
        bool up = pause != null && pause.Open();
        Check(up, "the pause phone comes up by day");
        if (up && pause.Phone != null)
        {
            yield return Frames(3);
            pause.Phone.Open(RecapPhone.App.Franchise);
            yield return Frames(3);
            yield return Seconds(.5f);
            string page = RecapPhone.Plain(pause.Phone.ContentText());
            Quest main = Quests.Main;
            Check(string.Join(",", pause.Phone.DockApps) == "Reviews,Franchise,Notes,Settings" && page.Contains(RecapPhone.QuestsTitle)
                  && main != null && page.Contains(main.title) && main.steps.All(s => page.Contains(s.words)) && pause.Phone.QuestCardsShown >= 1,
                $"its Quests page shows \"{(main != null ? main.title : "")}\" and its {(main != null ? main.steps.Length : 0)} steps ({pause.Phone.QuestCardsShown} quest card(s); the bar: {string.Join(", ", pause.Phone.DockApps.Select(a => pause.Phone.LabelOf(a)))})");
            yield return Photo("cafe-02-the-quests-on-the-pause-phone");
            pause.Resume();
            yield return Frames(4);
        }
    }

    // ------------------------------------------------------------------ LAB 2: THE CAFÉ'S QUESTS AND THE LEASE

    IEnumerator TheLadder()
    {
        yield return Until(() => DayClock.Instance != null && DayClock.Instance.DayOver && RecapUI.Showing, 30f, "the lab opens on a made-up Day 3's recap");
        if (!lastWait) yield break;
        yield return Seconds(1f);
        DayClock clock = DayClock.Instance;
        RecapUI recap = FindAnyObjectByType<RecapUI>();
        RecapPhone phone = recap != null ? recap.Phone : null;
        QuestHud quest = QuestHud.Instance;
        Check(phone != null && quest != null, "the recap's phone and the quest HUD are there");
        if (phone == null || quest == null) yield break;
        ReputationLedger rep = SaveManager.Instance != null ? SaveManager.Instance.Reputation : null;
        Check(Spine.InCafe && !CartChapter.Active && SaveManager.Instance != null && SaveManager.Instance.HasSave,
            $"a save plays in the café it was saved in (chapter {Spine.Chapter}); no cart is laid out");
        Check(rep != null && rep.StarsEarned == ReputationRules.MaxStars && Money >= Spine.Lease, $"the made-up café has its five stars and ${Money} in the till (the lease is ${Spine.Lease})");
        yield return Until(() => Quests.Settled, 3f, "the quests have looked at the save");
        // 16 Nov 2026 (HQ's ladder): the five rungs land with the stars the save holds; the dust sheets are their own side quest.
        bool rungs = Enumerable.Range(1, ReputationRules.MaxStars).All(star => Quests.Done(Quests.StepStar(star)));
        Check(rungs && Quests.Done(Quests.StepSheets) && Quests.Done(Quests.SideSheets) && !Quests.Done(Quests.StepLease) && !Quests.Done(Quests.SecondAces),
            "what the save already holds is done (the five stars' rungs; the sheets lifted, their side quest with them); the lease is still to sign");
        Check(quest.CheckpointsPlayed == 0 && quest.Waiting == 0, $"...and it landed without a checkpoint (played {quest.CheckpointsPlayed}, waiting {quest.Waiting}: an old save doesn't celebrate again)");
        Quest main = Quests.Main;
        Check(main != null && main.id == Quests.SecondAces && Quests.Next(main) != null && Quests.Next(main).id == Quests.StepLease, $"the quest is \"{(main != null ? main.title : "none")}\", its next step the lease");

        // ---------- the Quests page, and the lease ----------
        Check(phone.DockApps.Contains(RecapPhone.App.Franchise) && phone.LabelOf(RecapPhone.App.Franchise) == RecapPhone.QuestsTitle, "the phone's third app is named Quests");
        phone.Open(RecapPhone.App.Franchise);
        yield return Frames(3);
        yield return Seconds(.6f);
        string page = RecapPhone.Plain(phone.ContentText());
        List<Quest> inPlay = Quests.InPlay();
        Check(page.Contains(RecapPhone.QuestsTitle) && phone.QuestCardsShown == inPlay.Count && inPlay.All(q => page.Contains(q.title)),
            $"the Quests page has a card for every quest in play ({phone.QuestCardsShown}: {string.Join(", ", inPlay.Select(q => q.title))})");
        Check(main != null && main.steps.All(s => page.Contains(s.words)), $"...the main quest's {(main != null ? main.steps.Length : 0)} steps on its card (the five rungs and the lease)");
        // 16 Nov 2026: HQ's road at five stars: the next stop is lit and the line says so.
        Check(page.Contains(RecapPhone.FranchiseDoneLine) && phone.Viewport.GetComponentsInChildren<Transform>(false).Any(t => t.name == RecapPhone.RoadStopName(1, true)),
            $"HQ's road has {RecapPhone.RoadStops[1]} lit (\"{RecapPhone.FranchiseDoneLine}\")");
        var tooLong = new List<string>();
        foreach (Quest q in Quests.All)
        {
            if (Regulars.Words(q.title) > Quests.TitleWords) tooLong.Add(q.title);
            foreach (QuestStep s in q.steps) if (Regulars.Words(s.words) > Quests.StepWords) tooLong.Add(s.words);
        }
        Check(tooLong.Count == 0, "every title and step is within four words" + (tooLong.Count > 0 ? "; LONGER: " + string.Join("; ", tooLong) : ""));
        Button sign = phone.ContentButton(RecapPhone.LeaseKey);
        Check(sign != null && Spine.LeaseReady && page.Contains("Sign · $" + Spine.Lease), $"at closing, with the stars and the money in, the lease can be signed: \"Sign · ${Spine.Lease}\"");
        if (sign != null) phone.RevealKey(RecapPhone.LeaseKey);
        yield return Frames(3);
        yield return Photo("ladder-01-the-quests-page-the-lease-ready");
        if (sign == null) yield break;
        int till = Money, cards = SpineCard.Shown;
        sign.onClick.Invoke();
        yield return Frames(2);
        Check(Money == till - Spine.Lease && Quests.Done(Quests.StepLease) && Quests.Done(Quests.SecondAces),
            $"signing pays the lease from the till (${till} to ${Money}) and finishes \"{(main != null ? main.title : "")}\"");
        yield return Until(() => SpineCard.Showing, 2f, "the next city's card comes up");
        Check(SpineCard.Shown == cards + 1 && SpineCard.Words.Contains(Spine.NextCityName), $"it says \"{SpineCard.Words}\"");
        yield return Seconds(1.4f);
        yield return Photo("ladder-02-the-next-city-card");
        SpineCard.PressForLab();
        yield return Until(() => !SpineCard.Showing, 3f, "a press takes it away");
        yield return Seconds(.6f);
        Quests.Tick();
        Quest after = Quests.Main;
        string pageAfter = RecapPhone.Plain(phone.ContentText());
        Check(after != null && after.id == Quests.NextCity && pageAfter.Contains(after.title) && pageAfter.Contains("To be continued"),
            $"the quest now is \"{(after != null ? after.title : "none")}\" (\"To be continued.\": the next city is a card for now)");
        Check(phone.ContentButton(RecapPhone.LeaseKey) == null, "the lease's button is gone (it is signed once)");
        yield return Photo("ladder-03-the-quests-page-after");
        SaveData disk = ReadLabSave(out string problem);
        Check(disk != null && disk.chapter == Spine.Cafe && disk.money == till - Spine.Lease && disk.quests != null
              && disk.quests.doneSteps.Contains(Quests.StepLease) && disk.quests.doneQuests.Contains(Quests.SecondAces),
            disk != null ? $"it is saved at once: ${disk.money}, {disk.quests.doneSteps.Length} steps and {disk.quests.doneQuests.Length} quests done on record" : "the save could be read (" + problem + ")");
        Check(quest.Waiting >= 2 && quest.CheckpointsPlayed == 0, $"the checkpoint and the quest's card wait for the HUD (waiting {quest.Waiting}; the phone has the screen)");

        // ---------- the next morning: the checkpoint, the card, the new quest ----------
        phone.Open(RecapPhone.App.Tonight);
        yield return Frames(3);
        bool opened = recap.ContinueAfterNight();
        Check(opened, "the next morning opens (the night is left out: the lab goes straight to tomorrow)");
        if (!opened) yield break;
        yield return Until(() => clock.Day == SpineLabDay + 1 && clock.IsOpen && !clock.DayOver, 20f, "Day 4 opens");
        if (!lastWait) yield break;
        yield return Until(() => quest.CheckpointShowing, 12f, "with the HUD up, the chip plays the checkpoint that waited");
        if (lastWait)
        {
            Check(quest.ChipWords == "Sign the lease" && quest.ChipTicked && quest.CheckpointsPlayed == 1,
                $"...the step that landed, with its gold tick: \"{quest.ChipWords}\" over \"{quest.ChipUnder.Trim()}\"");
            yield return Seconds(.35f);
            HudApart("the checkpoint");
            yield return Photo("ladder-04-the-checkpoint-on-the-hud");
        }
        yield return Until(() => quest.CardShowing, 8f, "then the quest's card");
        if (lastWait)
        {
            Check(quest.CardWords.StartsWith("Quest done", StringComparison.Ordinal) && quest.CardWords.Contains("A second Ace's"), $"...\"{quest.CardWords}\"");
            yield return Seconds(.4f);
            yield return Photo("ladder-05-the-quest-done-card");
        }
        yield return Until(() => !quest.CardShowing && quest.ChipWords == "New quest", 10f, "then the chip says a new quest has come");
        if (lastWait)
        {
            Check(quest.ChipUnder.Contains("Ace's " + Spine.NextCityName), $"...\"{quest.ChipWords}\" over \"{quest.ChipUnder.Trim()}\"");
            yield return Photo("ladder-06-the-new-quest");
        }
        yield return Until(() => !quest.CheckpointShowing && quest.ChipWords == "Open in " + Spine.NextCityName, 8f, "and settles on its step");
        if (lastWait) yield return Photo("ladder-07-the-next-quest-on-the-chip");
        HudApart("Day 4's morning");

        // ---------- the Quests on the pause phone, by day ----------
        PausePhone pause = PausePhone.Instance;
        bool up = pause != null && pause.Open();
        Check(up, "the pause phone comes up by day");
        if (up && pause.Phone != null)
        {
            yield return Frames(3);
            pause.Phone.Open(RecapPhone.App.Franchise);
            yield return Frames(3);
            yield return Seconds(.5f);
            string paused = RecapPhone.Plain(pause.Phone.ContentText());
            Check(string.Join(",", pause.Phone.DockApps) == "Reviews,Franchise,Notes,Settings" && paused.Contains(RecapPhone.QuestsTitle) && paused.Contains("Ace's " + Spine.NextCityName)
                  && pause.Phone.ContentButton(RecapPhone.LeaseKey) == null,
                $"its bar has the Quests ({string.Join(", ", pause.Phone.DockApps.Select(a => pause.Phone.LabelOf(a)))}), and the page shows the quests in play ({pause.Phone.QuestCardsShown} cards)");
            yield return Photo("ladder-08-the-quests-on-the-pause-phone");
            pause.Resume();
            yield return Frames(4);
        }
    }

    // ------------------------------------------------------------------ LAB 3: THE START SCREEN AND THE CART

    // The real game's two ways onto the cart, in a lab session that asks for the start screen (TitleScreen.LabKey) with no save:
    // the first start's New Game, and Continue on a cart save. Under the title the picture is the café, as it has always been
    // (CartChapter waits for the reload that leaves the title).
    IEnumerator TheTitle()
    {
        yield return Until(() => TitleScreen.Up && TitleScreen.Current == TitleScreen.Mode.FirstStart && TitleScreen.Instance != null && TitleScreen.Instance.Laid,
            25f, "with no save, the start screen is up (the first start)");
        if (!lastWait) yield break;
        TitleScreen title = TitleScreen.Instance;
        Check(SaveManager.Instance != null && !SaveManager.Instance.HasSave && Spine.OnCart, $"the new game is the cart's (chapter {Spine.Chapter})");
        Check(!CartChapter.Active && TheCafeIsDressed(), "under the title the picture is the café, as it has always been: no cart is laid out, the patio is dressed, the stations are inside");
        yield return Until(() => title != null && title.Menu != null && title.Menu.MenuShowing, 40f, "its menu appears");
        if (!lastWait) yield break;
        yield return Seconds(.8f);
        Check(string.Join(",", title.Menu.Items) == "New Game,Settings,Credits,Quit" && title.Menu.SelectedId == TitleMenuUI.NewGameId,
            $"...New Game first, selected ({string.Join(" · ", title.Menu.Items)})");
        yield return Photo("title-01-the-first-start");
        int reloads = TitleScreen.Reloads;
        PlugInPad("Spine lab pad");
        yield return PadPress(GamepadButton.South);
        yield return Until(() => !TitleScreen.Up && TitleScreen.Reloads > reloads && DayClock.Instance != null, 12f, "New Game leaves the title (the scene reloads)");
        if (!lastWait) yield break;
        yield return Until(() => CartChapter.Active, 3f, "and the reload lays the cart out");
        if (!lastWait) yield break;
        CartChapter cart = CartChapter.Instance;
        Check(cart.Problems.Length == 0 && cart.GroupsMoved == 3 && Spine.OnCart, $"...whole ({cart.GroupsMoved} of 3 station groups, {cart.PutAway} pieces put away{(cart.Problems.Length > 0 ? "; NOT RIGHT: " + cart.Problems : "")})");
        yield return Until(() => SpineCard.Showing, 3f, "the cart's first morning opens on its card");
        if (lastWait)
        {
            Check(SpineCard.Words.StartsWith(CartChapter.OpeningTitle, StringComparison.Ordinal), $"...\"{SpineCard.Words}\"");
            yield return Seconds(1.4f);
            yield return Photo("title-02-the-carts-opening-card");
            SpineCard.PressForLab();
            yield return Until(() => !SpineCard.Showing && Time.timeScale > 0f, 2f, "a press, and the morning runs");
        }
        yield return Seconds(1.5f);
        DayClock clock = DayClock.Instance;
        QuestHud quest = QuestHud.Instance;
        Check(clock != null && clock.Day == 1 && clock.IsOpen && Mathf.Approximately(clock.OpeningHour, CartChapter.Opens) && quest != null && quest.ChipShowing && quest.ChipWords == "Push to the pitch"
              && cart.Now == CartChapter.Beat.Push,
            $"Monday on the cart, at dawn: {(clock != null ? DayClock.HourWords(clock.CurrentHour) : "?")}, Ace at his barrow's handles, the chip \"{(quest != null ? quest.ChipWords : "")}\"");
        Check(!File.Exists(LabSavePath), "nothing is saved yet (a cart's morning saves nothing until the keys)");
        yield return Photo("title-03-the-cart-after-new-game");

        // ---------- a cart save, and Continue ----------
        var saved = new SaveData
        {
            chapter = Spine.Cart, day = 2, money = 18,
            quests = new QuestSaveData
            {
                doneSteps = new[] { Quests.StepCoffees }, counterNames = new[] { Quests.CountCartDrinks }, counterValues = new[] { Quests.CoffeesToSell },
            },
        };
        if (CafeLayout.Instance != null) saved.cafe = CafeLayout.Instance.Snapshot();
        bool wrote = true;
        try { SaveCheckpointStorage.Write(LabSavePath, saved); }
        catch (Exception e) { wrote = false; Note("the cart save couldn't be written: " + e.Message); }
        Check(wrote, "a cart save from the first cut is put on disk (Tuesday, $18, the coffee sold): its three mornings saved every evening");
        if (!wrote) yield break;
        bool again = false;
#if UNITY_EDITOR
        again = TitleScreen.AgainForLab();
#endif
        Check(again, "the start screen once more, now with the cart's save");
        if (!again) yield break;
        yield return Until(() => TitleScreen.Up && TitleScreen.Current == TitleScreen.Mode.Diorama && TitleScreen.Instance != null && TitleScreen.Instance.Laid,
            25f, "with a save, the start screen offers Continue");
        if (!lastWait) yield break;
        title = TitleScreen.Instance;
        Check(Spine.OnCart && !CartChapter.Active && TheCafeIsDressed(), "the save is the cart's, and the title's picture is still the café");
        yield return Until(() => title != null && title.Menu != null && title.Menu.MenuShowing, 40f, "its menu appears");
        if (!lastWait) yield break;
        yield return Seconds(.8f);
        Check(title.Menu.SelectedId == TitleMenuUI.ContinueId && title.Menu.ContinueSubLine == "Tuesday · The cart",
            $"...Continue first, and it says where the save is: \"{title.Menu.ContinueSubLine}\"");
        yield return Photo("title-04-continue-on-a-cart-save");
        reloads = TitleScreen.Reloads;
        yield return PadPress(GamepadButton.South);
        yield return Until(() => !TitleScreen.Up && TitleScreen.Reloads > reloads && DayClock.Instance != null && CartChapter.Active, 12f, "Continue reloads onto the cart");
        if (!lastWait) yield break;
        yield return Seconds(1.5f);
        clock = DayClock.Instance;
        quest = QuestHud.Instance;
        CartChapter carried = CartChapter.Instance;
        Check(clock.Day == 2 && Money == 18 && Quests.Done(Quests.StepCoffees) && !Quests.Done(Quests.StepRepair) && !SpineCard.Showing,
            $"Tuesday on the cart, ${Money}, the coffee done on record, and no opening card a second time");
        Check(carried != null && carried.Problems.Length == 0 && carried.Now == CartChapter.Beat.SetDown && Quests.Done(Quests.StepPitch)
              && carried.Cart != null && Flat(carried.Cart.transform.position - CartChapter.Pitch).magnitude < .02f,
            "an older cart save opens on the new street with the barrow already on its pitch, shut (no push a second time), ready to open");
        Check(quest != null && quest.ChipShowing && quest.ChipWords == "Fix a broken thing" && quest.CheckpointsPlayed == 0,
            $"the chip is the next step, with no checkpoint for what the save already held: \"{(quest != null ? quest.ChipWords : "")}\"");
        yield return Photo("title-05-the-cart-continued");
    }

    // The café as the scene has it: its patio dressed, its words on the glass, its stations inside.
    bool TheCafeIsDressed()
    {
        GameObject root = GameObject.Find("ACE'S CAFE - layout study 02");
        Transform bistro = root != null ? root.transform.Find("08 - front patio bistro nook") : null;
        Transform words = root != null ? root.transform.Find("30 - cafe redesign/Street 1 - the storefront's words") : null;
        CounterQueue queue = FindAnyObjectByType<CounterQueue>();
        return bistro != null && bistro.gameObject.activeInHierarchy && words != null && words.gameObject.activeInHierarchy
               && queue != null && queue.SlotCount > 0 && queue.SlotPoint(0).position.z > 5f;
    }

    /// <summary>The ladder lab's made-up day (the recap phone's sample Day 3).</summary>
    public const int SpineLabDay = 3;

    // ------------------------------------------------------------------ a visit by pad

    // One customer, the way a player serves them: the talk across the cart, then their coffee or their repair.
    IEnumerator PadVisit(CustomerBrain who, bool repair, bool inFirstPerson, string name)
    {
        leg = name;
        firstPerson = inFirstPerson;
        if (view.FirstPersonSelected != firstPerson)
        {
            view.SetFirstPerson(firstPerson);
            yield return Seconds(1.2f);
        }
        Note($"--- {leg}: {who.CustomerName}, {(who.Record != null ? who.Record.Subject : "?")}, by pad, {(firstPerson ? "first person" : "from above")}");
        int till = Money;
        yield return PadTalk(who);
        if (lastWait && who != null && who.WasAccepted)
        {
            if (repair) yield return PadRepair(who);
            else yield return PadDrink(who);
        }
        bool done = lastWait;
        Tidy();
        yield return AfterBlend();
        Check(!interactor.InCloseUp && !inspector.IsHoldingItem && !conversation.InConversation, $"{leg}: nothing is left open after it (no close-up, no item, no talk)");
        if (done && Money > till) { if (repair) padRepairs++; else padDrinks++; }
        else Note($"{leg}: the pad didn't finish this visit (the till ${till} to ${Money}); the lab's own hand takes whatever is still owed");
        yield return HomeView();
        lastWait = true;   // a pad leg that went wrong is said in its own lines; the morning goes on
    }

    IEnumerator PadTalk(CustomerBrain who)
    {
        string name = who.CustomerName;
        yield return Until(() => who == null || who.CanHearIntake, 30f, $"{leg}: {name} is at the cart");
        if (!lastWait || who == null) { lastWait = false; yield break; }
        Transform till = interactor.CounterStation.StandPoint, place = till;
        // In first person the lever machine stands between the till's place and whoever is at the queue's far end: a player
        // takes the step along the barrow that puts them in the clear (the machine's place). From above nothing is aimed.
        Transform machineEnd = interactor.DrinksStation != null ? interactor.DrinksStation.StandPoint : null;
        if (firstPerson && machineEnd != null && who.transform.position.x > machineEnd.position.x + .35f) place = machineEnd;
        PutAce(place.position, place.eulerAngles.y);
        yield return Frames(4);
        Check(interactor.BehindCounter, $"{leg}: at the {(place == till ? "till" : "machine's end, a step along from the till,")} Ace is behind his barrow");
        if (firstPerson) yield return LookAt(Chest(who));
        yield return Frames(3);
        string prompt = interactor.CurrentPrompt ?? "";
        // (16 Nov 2026, round 1: named as every prompt names a person, DayOneGuideUI.Called: "Talk to Nina", "Talk to the Officer".)
        Check(prompt == "Talk to " + DayOneGuideUI.Called(who) && interactor.Focused is CustomerInteractable && !interactor.PromptIsReason,
            $"{leg}: the prompt names whoever is waiting, across the cart ({Flat(who.transform.position - movement.transform.position).magnitude:0.00} m): \"{prompt}\"");
        yield return Photo($"{leg}-1-at-the-cart");
        yield return PadPress(GamepadButton.South);
        yield return Until(() => conversation.InConversation, 3f, $"{leg}: ✕ starts the talk across the cart");
        if (!lastWait) yield break;
        yield return Seconds(1.2f);   // the talk's camera comes in
        if (expectIntake.Length > 0)
            Check((conversation.CurrentLine ?? "").Contains(expectIntake), $"{leg}: {name} says the morning's own line: \"{Short(conversation.CurrentLine)}\"");
        else Note($"{leg}: {name} says \"{Short(conversation.CurrentLine)}\"");
        yield return Photo($"{leg}-2-the-talk");
        float listened = 0f;
        for (int i = 0; i < 10 && who != null && conversation.InConversation && !who.WasAccepted; i++)
        {
            float from = Time.realtimeSinceStartup;
            yield return Await(() => who == null || !conversation.InConversation || who.WasAccepted || conversation.RepliesShowing, ReadingWait);
            listened += Time.realtimeSinceStartup - from;
            if (who == null || !conversation.InConversation || who.WasAccepted) break;
            yield return PadPress(GamepadButton.South);
            yield return Seconds(.45f);
        }
        Check(who != null && who.WasAccepted, $"{leg}: {name}'s request is taken (their speech and the replies came up in {listened:0.0} s, read)");
        if (expectTaken.Length > 0 && conversation.InConversation)
            Check((conversation.CurrentLine ?? "").Contains(expectTaken), $"{leg}: ...and what {name} says to that is the morning's own: \"{Short(conversation.CurrentLine)}\"");
        yield return Await(() => !conversation.InConversation, 5f);
        if (conversation.InConversation) yield return PadPress(GamepadButton.South);
        yield return Until(() => !conversation.InConversation, 4f, $"{leg}: the talk closes");
        yield return AfterBlend();
        lastWait = who != null && who.WasAccepted;
    }

    IEnumerator PadDrink(CustomerBrain who)
    {
        DrinkDefinition drink = who.WantedDrink;
        StationInteractable drinks = interactor.DrinksStation;
        BeverageSlot slot = drinks.GetComponentsInChildren<BeverageSlot>().FirstOrDefault(s => s.drink == drink);
        BeverageCupSupply stack = Stack();
        Check(slot != null && stack != null && drink != null && CartChapter.Sells(drink, DayClock.Instance.Day),
            $"{leg}: they want a {(drink != null ? drink.drinkName : "?")}, on the cart's menu today, and the machine pours it");
        if (slot == null || stack == null || drink == null) { lastWait = false; yield break; }
        BeverageControl paddle = slot.GetComponentsInChildren<BeverageControl>().FirstOrDefault(c => c.dispenseButton);
        if (paddle == null) { Check(false, $"{leg}: the {drink.drinkName} nozzle has its paddle"); lastWait = false; yield break; }
        Transform stand = drinks.StandPoint;
        PutAce(stand.position, stand.eulerAngles.y);
        yield return Frames(4);
        if (firstPerson) Check(!interactor.IsAtStation, $"{leg}: in first person nothing is stepped up to at the machine");
        else
        {
            string offer = interactor.CurrentPrompt ?? "";
            Check(offer == drinks.StationLabel, $"{leg}: from above, at the machine, the prompt offers its close-up: \"{offer}\"");
            yield return PadPress(GamepadButton.South);
            yield return Until(() => interactor.IsAtStation, 2f, $"{leg}: ✕ opens the machine's close-up");
            if (!lastWait) yield break;
            yield return AfterBlend();
        }
        yield return AimAt(Point(stack));
        yield return Until(() => interactor.Focused == stack, 2f, $"{leg}: the crosshair is on the cup stack");
        yield return Photo($"{leg}-3-at-the-machine");
        yield return PadPress(GamepadButton.LeftShoulder);
        yield return Until(() => carry.GetHandItem(0) is DrinkJob, 2f, $"{leg}: LB takes a cup in the left hand");
        DrinkJob cup = carry.GetHandItem(0) as DrinkJob;
        if (cup == null) { lastWait = false; yield break; }
        yield return AimAt(Point(paddle));
        yield return Until(() => interactor.Focused == interactor.Nozzles && interactor.Nozzles != null && interactor.Nozzles.Selected == slot, 2f,
            $"{leg}: the crosshair on the {drink.drinkName} paddle chooses it");
        yield return PadPress(GamepadButton.South);
        yield return Until(() => slot.Cup == cup && slot.IsPouring, 2f, $"{leg}: ✕ puts the cup under it and pours");
        AceCart barrow = CartChapter.Instance != null ? CartChapter.Instance.Cart : null;
        if (barrow != null)
        {
            yield return Until(() => barrow.LeverDown > .6f || !slot.IsPouring, 2f, $"{leg}: the lever comes down with the pour");
            Camera eye = Camera.main;
            if (eye != null && slot.cupPoint != null)
            {
                Vector3 foot = eye.WorldToViewportPoint(slot.cupPoint.position), rim = eye.WorldToViewportPoint(slot.cupPoint.position + Vector3.up * .1f);
                Check(foot.z > 0f && foot.y > .03f && rim.y < .97f && foot.x > .05f && foot.x < .95f,
                    $"{leg}: with the crosshair on the lever the cup under the group is in the picture (its foot {foot.y * 100f:0}% up the screen, its rim {rim.y * 100f:0}%)");
            }
            yield return Photo($"{leg}-3b-the-lever-down");
        }
        yield return Until(() => !slot.IsPouring && cup != null && !cup.IsEmpty, drink.brewSeconds * 1.6f + 6f, $"{leg}: the {drink.drinkName} is poured");
        if (!lastWait) yield break;
        yield return Frames(3);
        yield return PadPress(GamepadButton.South);
        yield return Until(() => carry.Contains(cup), 2f, $"{leg}: ✕ takes the drink");
        if (!lastWait) yield break;
        yield return Photo($"{leg}-4-the-drink-made");
        if (!firstPerson)
        {
            // Walking leaves the close-up: a step along the aisle, no press.
            PadHold(new GamepadState { leftStick = new Vector2(-1f, 0f) });
            yield return Frames(8);
            PadRelease();
            yield return Frames(4);
            Check(!interactor.IsAtStation, $"{leg}: walking (the left stick) leaves the close-up, with no press");
            yield return AfterBlend();
        }

        // The hand-over, across the cart, from where he stands.
        yield return Until(() => who == null || who.CanReceiveDrink, 10f, $"{leg}: {who.CustomerName} is ready for it");
        if (!lastWait || who == null) { lastWait = false; yield break; }
        if (firstPerson) yield return LookAt(SeenPoint(Eye(), who));
        yield return Frames(3);
        string prompt = interactor.CurrentPrompt ?? "";
        bool on = interactor.Focused is CustomerInteractable ci && ci.Brain == who;
        float across = Flat(who.transform.position - movement.transform.position).magnitude;
        Check(on && prompt.StartsWith("Serve the", StringComparison.Ordinal) && !interactor.PromptIsReason,
            $"{leg}: with their drink in hand E is theirs across the cart, {across:0.00} m away, no step taken: \"{prompt}\"");
        yield return Photo($"{leg}-5-over-the-cart");
        int till = Money;
        yield return PadPress(GamepadButton.South);
        yield return Until(() => who == null || who.IsLeaving || !who.HasDrinkOrder, 4f, $"{leg}: they take the drink");
        Check(Money > till, $"{leg}: ...and pay (${Money - till})");
        lastWait = Money > till;
    }

    // Frame 5 (16 Nov 2026; storyboard 1, step 4): the morning's first fix mended, her phone lights up in his hands: "1 new
    // message.", by the phone, and two replies. Lab 1 takes a peek (the first reply: ✕), Lab 1b doesn't (the D-pad down, then ✕);
    // where the lab's own hand mended it (Lab 1c), the game's own call picks the first. The scout opens with it (TheScout).
    IEnumerator TheMessage(CartChapter cart, bool byPad, JobBase phoneJob)
    {
        leg = "frame 5";
        yield return Until(() => cart.MessageAsked && Barks.Choosing && Barks.ChipsUp, 6f, "her phone lights up in his hands: \"1 new message.\" and two replies");
        if (!lastWait) yield break;
        bool atThePhone = phoneJob == null || Barks.TryGetShown(phoneJob.transform, out Barks.Shown said) && said.text == CartChapter.MessageLines[0].text;
        Check(Barks.ReplyText(0) == CartChapter.MessageReplies[0].text && Barks.ReplyText(1) == CartChapter.MessageReplies[1].text && Barks.Highlighted == 0
              && PlayerMovement.Held && atThePhone,
            $"\"{CartChapter.MessageLines[0].text}\" by the phone{(atThePhone ? "" : " (NOT by it)")}, and the two replies: \"{Barks.ReplyText(0)}\" (highlighted) and \"{Barks.ReplyText(1)}\"; Ace is held while he decides");
        yield return Seconds(.4f);
        yield return Photo($"frame-5-it-lights-up--{ViewName(view.FirstPersonSelected)}");
        int reply = PlayedInFirstPerson ? 1 : 0;
        if (!byPad) Check(Barks.Choose(reply), "the lab's hand picks the first reply");
        else
        {
            if (reply == 1)
            {
                yield return PadPress(GamepadButton.DpadDown);
                yield return Frames(3);
                Check(Barks.Highlighted == 1, "the D-pad moves the highlight to the second reply");
            }
            yield return Seconds(Barks.PickGuard + .1f);
            yield return PadPress(GamepadButton.South);
        }
        yield return Until(() => !Barks.Choosing && cart.MessageReply == reply, 3f, $"Ace answers: \"{CartChapter.MessageReplies[reply].text}\"");
        if (!lastWait) yield break;
        // A peek, and her mum's message is by the phone: its photo. Then ✕ (or the game's own call) moves the scene on to its end.
        bool shown = false;
        float until = Time.realtimeSinceStartup + 25f;
        while (Barks.ScenePlaying && Time.realtimeSinceStartup < until)
        {
            if (reply == 0 && !shown && phoneJob != null && Barks.TryGetShown(phoneJob.transform, out Barks.Shown back) && back.text == CartChapter.MessageReplies[0].back)
            {
                shown = true;
                yield return Seconds(.5f);
                yield return Photo($"frame-5-her-mums-message--{ViewName(view.FirstPersonSelected)}");
            }
            yield return Seconds(.9f);
            if (byPad) yield return PadPress(GamepadButton.South);
            else Barks.Advance();
            yield return Seconds(.35f);
        }
        Check(!Barks.ScenePlaying && !PlayerMovement.Held && cart.ReadTheMessage == (reply == 0) && (reply != 0 || phoneJob == null || shown),
            reply == 0 ? $"he read it{(shown ? ": \"" + CartChapter.MessageReplies[0].back + "\" by the phone" : "")}, and his hands are his own again"
                       : "he let it be (nothing more is said), and his hands are his own again");
    }

    IEnumerator PadRepair(CustomerBrain owner)
    {
        yield return Until(() => owner == null || owner.ActiveJob != null, 4f, $"{leg}: their device is on the cart's tray");
        JobBase job = owner != null ? owner.ActiveJob : null;
        if (job == null) { lastWait = false; yield break; }
        Vector3 on = job.transform.position;
        AceCart barrow = CartChapter.Instance != null ? CartChapter.Instance.Cart : null;
        Check(barrow != null && OnTheBarrow(barrow, on), $"{leg}: it lies in the barrow's basket ({P3(on)}): {(job.Record != null ? job.Record.Subject + ", " + job.Record.faultDescription : job.name)}");
        bool cartsFirst = Quests.Counter(Quests.CountCartRepairs) == 0;
        Check(Spine.FirstRepair(DayClock.Instance) == cartsFirst,
            $"{leg}: the bench's first-repair teaching is {(Spine.FirstRepair(DayClock.Instance) ? "on" : "off")} ({(cartsFirst ? "the cart's first repair" : "the cart has had its first repair")})");

        // Off the tray: behind the cart, level with it.
        Transform till = interactor.CounterStation.StandPoint;
        Vector3 at = till.position;
        at.x = on.x;
        if (!firstPerson) HearAnyoneNew(owner);
        PutAce(at, till.eulerAngles.y);
        yield return Frames(4);
        if (firstPerson) yield return LookAt(Middle(job.transform));
        yield return Frames(3);
        Check(interactor.Focused is ItemInteractable shelfItem && shelfItem.Job == job, $"{leg}: the device on the tray is what ✕ picks up: \"{interactor.CurrentPrompt}\"");
        yield return Photo($"{leg}-3-the-device-on-the-tray");
        yield return PadPress(GamepadButton.South);
        yield return Until(() => carry.Contains(job), 2f, $"{leg}: ✕ picks it up");
        if (!lastWait) yield break;

        // Onto the mat.
        StationInteractable bench = Bench();
        if (!firstPerson) HearAnyoneNew(owner);
        PutAce(bench.StandPoint.position, bench.StandPoint.eulerAngles.y);
        yield return Frames(4);
        Transform mat = MatTransform(bench);
        if (firstPerson) yield return LookAt(mat != null ? mat.position : Point(bench));
        yield return Frames(3);
        string setDown = interactor.CurrentPrompt ?? "";
        Check(interactor.Focused == bench && setDown == "Set down", $"{leg}: at the mat, the device in hand, ✕ sets it down: \"{setDown}\" (E's: {(interactor.Focused != null ? interactor.Focused.name : "nothing")})");
        yield return PadPress(GamepadButton.South);
        yield return Until(() => StationInteractable.BenchHolds(job) && !carry.Contains(job), 2f, $"{leg}: \"Set down\" puts it on the mat");
        if (!lastWait) yield break;
        yield return Until(() => inspector.IsHoldingItem && inspector.FocusedItem == job, 1.5f, $"{leg}: set down, the mat's close-up opens by itself");
        if (!lastWait)
        {
            inspector.BeginInspection(job);
            yield return Await(() => inspector.IsHoldingItem && inspector.FocusedItem == job, 2f);
            if (!lastWait) yield break;
        }
        yield return AfterBlend();
        yield return Seconds(.8f);
        yield return Photo($"{leg}-4-the-close-up-on-the-cart");
        yield return LabHand(job);
        Check(job != null && job.IsComplete, $"{leg}: the repair is done (by the lab's hand; the bench's feel is its own lab's); grade {(job != null ? job.Grade.ToString() : "?")}");
        yield return Seconds(.5f);
        yield return Photo($"{leg}-5-fixed");
        yield return PadPress(GamepadButton.West);
        yield return Until(() => carry.Contains(job) && !inspector.IsHoldingItem, 3f, $"{leg}: □ picks it up and steps back in one press");
        if (!lastWait) yield break;
        yield return AfterBlend();
        // Frame 5 (16 Nov 2026): the morning's first fix lights up in his hands before it goes back.
        if (cartsFirst && CartChapter.Instance != null)
        {
            string was = leg;
            yield return TheMessage(CartChapter.Instance, true, job);
            leg = was;
            if (!lastWait) yield break;
        }

        // Back to its owner, across the cart.
        yield return Until(() => owner == null || owner.JobReady, 10f, $"{leg}: {owner.CustomerName} is ready for it");
        if (!lastWait || owner == null) { lastWait = false; yield break; }
        if (firstPerson) yield return LookAt(SeenPoint(Eye(), owner));
        yield return Frames(3);
        string prompt = interactor.CurrentPrompt ?? "";
        bool theirs = interactor.Focused is CustomerInteractable ci && ci.Brain == owner;
        float across = Flat(owner.transform.position - movement.transform.position).magnitude;
        Check(theirs && prompt.StartsWith("Hand it back", StringComparison.Ordinal) && !interactor.PromptIsReason,
            $"{leg}: the fixed device in hand, E is its owner's across the cart, {across:0.00} m away: \"{prompt}\"");
        yield return Photo($"{leg}-6-back-over-the-cart");
        int money = Money;
        yield return PadPress(GamepadButton.South);
        yield return Until(() => owner == null || owner.IsLeaving || owner.ActiveJob == null, 4f, $"{leg}: they take it back");
        Check(Money > money, $"{leg}: ...and pay (${Money - money})");
        lastWait = Money > money;
    }

    // ------------------------------------------------------------------ the lab's own hand

    // From above, somebody new at the cart takes E wherever Ace stands at it (the counter's queue comes first, as it does at
    // the café's till). The lab takes their request straight away by its own hand, so the leg it is in the middle of goes on.
    void HearAnyoneNew(CustomerBrain except)
    {
        foreach (CustomerBrain c in FindObjectsByType<CustomerBrain>(FindObjectsInactive.Exclude))
        {
            if (c == null || c == except || c.IsLeaving || !(c.CanHearIntake || c.CanDecide)) continue;
            Note($"{leg}: {c.CustomerName} reached the cart meanwhile (from above E would be theirs first): the lab's hand takes their request");
            Hear(c);
        }
    }

    // A request taken by the game's own calls: heard, then accepted (or turned away when it can't be taken).
    void Hear(CustomerBrain c)
    {
        if (c == null) return;
        if (c.CanHearIntake) c.HearIntake();
        if (!c.CanDecide) return;
        if (c.CanAcceptJob)
        {
            c.AcceptJob();
            heardQuick++;
        }
        else
        {
            Check(false, $"{c.CustomerName}'s request can be taken ({(c.Record != null ? c.Record.Subject : "?")}; the tray has room: {(IntakeShelf.Instance != null && IntakeShelf.Instance.HasRoom)})");
            c.RefuseJob();
        }
    }

    // A coffee by the lab's hand: a cup off the stack (the game's own call), filled without the pour, handed over with the
    // game's paying call.
    IEnumerator QuickDrink(CustomerBrain c)
    {
        DrinkDefinition drink = c.WantedDrink;
        if (drink == null) { yield return Seconds(.2f); yield break; }
        Transform till = interactor.CounterStation.StandPoint;
        if (Flat(movement.transform.position - till.position).magnitude > 2f) PutAce(till.position, till.eulerAngles.y);
        DrinkJob cup = HeldCup(drink);
        if (cup == null)
        {
            BeverageCupSupply stack = Stack();
            if (stack != null && carry.HasSpace) stack.Interact(interactor);
            cup = HeldCup(drink);
        }
        if (cup == null)
        {
            Note($"the lab's hand found no cup for {c.CustomerName}'s {drink.drinkName} (hands {carry.Count} of {carry.Capacity}; stock {(ShopInventory.Instance != null ? ShopInventory.Instance.Cups : 0)} cups)");
            yield return Seconds(1f);
            yield break;
        }
        if (cup.IsEmpty) cup.SetDrink(drink);
        yield return Await(() => c == null || c.IsLeaving || c.CanReceiveDrink, 8f);
        if (c == null || !c.CanReceiveDrink) { yield return Seconds(.3f); yield break; }
        int till0 = Money;
        c.ServeDrink(carry);
        if (Money > till0) quickDrinks++;
        yield return Frames(2);
    }

    DrinkJob HeldCup(DrinkDefinition drink)
    {
        for (int i = 0; i < carry.Count; i++)
            if (carry.GetItem(i) is DrinkJob held && (held.IsEmpty || held.Drink == drink)) return held;
        return null;
    }

    // A repair by the lab's hand: off the tray, onto the mat (its close-up opens by itself), each step by its own Activate, up
    // again, and handed back with the game's paying call.
    IEnumerator QuickRepair(CustomerBrain owner)
    {
        JobBase job = owner.ActiveJob;
        if (job == null) yield break;
        StationInteractable bench = Bench();
        if (!job.IsComplete)
        {
            if (!carry.Contains(job) && !StationInteractable.BenchHolds(job))
            {
                if (!carry.HasSpace || !carry.TryPickUp(job))
                {
                    Note($"the lab's hand couldn't pick up {owner.CustomerName}'s device (hands {carry.Count} of {carry.Capacity})");
                    yield return Seconds(1f);
                    yield break;
                }
            }
            PutAce(bench.StandPoint.position, bench.StandPoint.eulerAngles.y);
            yield return Frames(2);
            if (carry.Contains(job))
            {
                carry.SelectHand(HandOf(job));
                bench.Interact(interactor);
            }
            yield return Await(() => inspector.IsHoldingItem && inspector.FocusedItem == job, 1.5f);
            if (!lastWait && StationInteractable.BenchHolds(job)) inspector.BeginInspection(job);
            yield return Await(() => inspector.IsHoldingItem && inspector.FocusedItem == job, 2f);
            if (!lastWait)
            {
                Note($"the lab's hand couldn't open the mat's close-up on {owner.CustomerName}'s device (on the mat: {StationInteractable.BenchHolds(job)}, in hand: {carry.Contains(job)})");
                yield return Seconds(1f);
                yield break;
            }
            yield return LabHand(job);
            if (job == null) yield break;
            if (!inspector.TryCollectInspectedItem()) inspector.CancelInspection();
            yield return Await(() => !inspector.IsHoldingItem, 3f);
        }
        if (job != null && !carry.Contains(job)) carry.TryPickUp(job);
        yield return Await(() => owner == null || owner.IsLeaving || owner.JobReady, 8f);
        if (owner == null || !owner.JobReady) { yield return Seconds(.3f); yield break; }
        int till = Money;
        owner.CompleteJob();
        if (Money > till) quickRepairs++;
        yield return Frames(2);
    }

    int HandOf(JobBase job)
    {
        for (int side = 0; side < carry.Capacity; side++)
            if (carry.GetHandItem(side) == job) return side;
        return 0;
    }

    // The stations check's hand on a device in the close-up: each screw out, each cover off, each spot wiped, each part swapped,
    // then closed again, every piece waited for until it has landed.
    IEnumerator LabHand(JobBase job)
    {
        handSteps.Clear();
        for (int step = 0; step < 60 && job != null && !job.IsComplete; step++)
        {
            var parts = new List<Component>();
            parts.AddRange(job.GetComponentsInChildren<Component>());
            foreach (GameObject loose in job.DetachedParts)
                if (loose != null) parts.AddRange(loose.GetComponentsInChildren<Component>());
            bool fixing = job.Quality < .999f;
            Component did = null;
            if (fixing)
            {
                ScrewTarget unscrew = parts.OfType<ScrewTarget>().FirstOrDefault(s => !s.GetComponent<Screw>().IsOut && s.CanInteract);
                RemovablePart lift = parts.OfType<RemovablePart>().FirstOrDefault(p => !p.IsRemoved && p.CanInteract);
                GrimeSpot grime = parts.OfType<GrimeSpot>().FirstOrDefault(g => g != null);
                ReplaceablePart replace = parts.OfType<ReplaceablePart>().FirstOrDefault(p => p.CanInteract);
                if (unscrew != null) { unscrew.Activate(); did = unscrew; }
                else if (lift != null) { lift.Activate(); did = lift; }
                else if (grime != null) { grime.Scrub(100000f); did = grime; }
                else if (replace != null) { replace.Activate(); did = replace; }
            }
            else
            {
                RemovablePart refit = parts.OfType<RemovablePart>().FirstOrDefault(p => p.IsRemoved && p.CanInteract);
                ScrewTarget rescrew = parts.OfType<ScrewTarget>().FirstOrDefault(s => s.GetComponent<Screw>().IsOut && s.CanInteract);
                if (refit != null) { refit.Activate(); did = refit; }
                else if (rescrew != null) { rescrew.Activate(); did = rescrew; }
            }
            if (did == null)
            {
                yield return Seconds(.3f);   // something busy (a screw on its way, a cover moving)
                continue;
            }
            handSteps.Add($"{(fixing ? "fix" : "close")}: {did.GetType().Name} {did.name}");
            Component landing = did;
            float until = Time.realtimeSinceStartup + 4f;
            while (Time.realtimeSinceStartup < until && !Landed(landing)) yield return null;
            yield return Seconds(.15f);
        }
        if (job != null && !job.IsComplete)
            Note($"{leg}: the lab's hand gave up on the repair: quality {job.Quality:0.00}, {job.DetachedParts.Count} part(s) off; steps: {string.Join("; ", handSteps)}");
    }

    static bool Landed(Component did)
    {
        if (did == null) return true;
        BenchStage stage = BenchStage.Instance;
        switch (did)
        {
            case ScrewTarget target:
            {
                Screw screw = target.GetComponent<Screw>();
                return screw == null || !screw.IsBusy && !screw.Flying && (!screw.IsOut || screw.InCup && (stage == null || stage.InPlace(screw)));
            }
            case RemovablePart cover:
                return !cover.Flying && !cover.Popping && (cover.State == RemovablePart.CoverState.Seated || cover.InWell && (stage == null || stage.InPlace(cover)));
            case ReplaceablePart part:
                return part.IsReplaced && (stage == null || !stage.IsFlying(part));
            default:
                return true;
        }
    }

    // Whatever a leg left open is closed, so the next visit starts from the floor.
    void Tidy()
    {
        PadRelease();
        if (movement != null) movement.ScriptedInput = null;
        if (conversation != null && conversation.InConversation) conversation.End();
        if (inspector != null && inspector.IsHoldingItem) inspector.CancelInspection();
        if (interactor != null && interactor.IsAtStation) interactor.ExitStation();
    }

    // ------------------------------------------------------------------ the HUD keeps to itself

    // The HUD's pieces across the top (the window, the column, the quest's chip, the toast, the rail): inside the screen, apart.

    // Every available interactable within a reach of a point, nearest first: its object, its prompt, how far (a failed idle
    // prompt says what took E).
    static string InReach(Vector3 at, float reach)
    {
        var seen = new HashSet<Interactable>();
        var lines = new List<(float far, string line)>();
        foreach (Collider c in Physics.OverlapSphere(at, reach))
        {
            Interactable it = c.GetComponentInParent<Interactable>();
            if (it == null || !it.IsAvailable || !seen.Add(it)) continue;
            float far = Vector3.Distance(at, it.transform.position);
            lines.Add((far, $"{it.name} ({it.GetType().Name}, priority {it.Priority}, {far:0.00} m): \"{it.Prompt}\""));
        }
        return lines.Count == 0 ? "nothing" : string.Join("; ", lines.OrderBy(l => l.far).Select(l => l.line));
    }

    void HudApart(string when)
    {
        var pieces = new List<Rect>();
        if (!HudCorners.TopPieces(pieces)) { Note($"{when}: the HUD is down, its pieces aren't checked"); return; }
        var outside = pieces.Where(r => r.xMin < -.5f || r.yMin < -.5f || r.xMax > Screen.width + .5f || r.yMax > Screen.height + .5f).ToList();
        var over = new List<string>();
        for (int i = 0; i < pieces.Count; i++)
            for (int j = i + 1; j < pieces.Count; j++)
            {
                Rect a = pieces[i], b = pieces[j];
                float w = Mathf.Min(a.xMax, b.xMax) - Mathf.Max(a.xMin, b.xMin), h = Mathf.Min(a.yMax, b.yMax) - Mathf.Max(a.yMin, b.yMin);
                if (w > 1f && h > 1f) over.Add($"{Box(a)} and {Box(b)}");
            }
        Check(pieces.Count > 0 && outside.Count == 0 && over.Count == 0,
            $"{when}: the HUD's {pieces.Count} pieces across the top (the quest's chip among them) are inside the screen and apart" +
            (outside.Count > 0 ? "; outside: " + string.Join(", ", outside.Select(Box)) : "") + (over.Count > 0 ? "; over each other: " + string.Join("; ", over) : ""));
    }

    static string Box(Rect r) => $"[{r.xMin:0}-{r.xMax:0} x {r.yMin:0}-{r.yMax:0}]";

    // ------------------------------------------------------------------ the save, the stations, the cart's places

    static string SaveFile()
    {
        try
        {
            PropertyInfo name = typeof(SaveManager).GetProperty("SaveFileName", Any);
            return SaveManager.Instance != null && name != null ? name.GetValue(SaveManager.Instance) as string : "";
        }
        catch (Exception) { return ""; }
    }

    static SaveData ReadLabSave(out string problem)
    {
        problem = "";
        try
        {
            if (!File.Exists(LabSavePath)) { problem = "no file at " + LabSavePath; return null; }
            return SaveCheckpointStorage.Read(LabSavePath);
        }
        catch (Exception e)
        {
            problem = e.Message;
            return null;
        }
    }

    StationInteractable Bench() => interactor != null && interactor.BenchStation != null
        ? interactor.BenchStation
        : StationInteractable.All.FirstOrDefault(s => s != null && s.IsWorkSurface && s.StandPoint != null);

    BeverageCupSupply Stack() => interactor != null && interactor.DrinksStation != null
        ? interactor.DrinksStation.GetComponentsInChildren<BeverageCupSupply>().FirstOrDefault(s => !s.discard)
        : null;

    // The mat itself (the close-up's own point on the bench).
    static Transform MatTransform(StationInteractable bench) => bench != null ? bench.transform.Find("InspectRig/InspectPoint") : null;

    // A place seen from the barrow itself (its own length, depth and top; wherever it stands, set down).
    static Vector3 FromTheBarrow(AceCart barrow, Vector3 p) => barrow.transform.InverseTransformPoint(p);

    // Behind it: on Ace's side (the car park's), within its length, an arm from its back.
    static bool BehindTheBarrow(AceCart barrow, Vector3 p)
    {
        Vector3 at = FromTheBarrow(barrow, p);
        return at.z < -AceCart.Depth * .5f - .3f && at.z > -AceCart.Depth * .5f - 1.3f && Mathf.Abs(at.x) < AceCart.Length * .5f + .1f;
    }

    // In front of it: on the pavement, on the customers' side, by the kerb's side of its queue.
    static bool InFrontOfTheBarrow(AceCart barrow, Vector3 p)
    {
        Vector3 at = FromTheBarrow(barrow, p);
        return at.z > AceCart.Depth * .5f + .3f && p.z < CartChapter.KerbZ - .3f && Mathf.Abs(at.x) < AceCart.Length * .5f + 1f;
    }

    // On its top (or standing on it, up to the lever's grip).
    static bool OnTheBarrow(AceCart barrow, Vector3 p)
    {
        Vector3 at = FromTheBarrow(barrow, p);
        return Mathf.Abs(at.x) < AceCart.Length * .5f + .1f && Mathf.Abs(at.z) < AceCart.Depth * .5f + .1f && at.y > AceCart.Top - .15f && at.y < AceCart.Top + .9f;
    }

    static bool Facing(Transform t, Vector3 way) => t != null && Vector3.Dot(Flat(t.forward).normalized, way) > .9f;

    static string P(Vector3 v) => $"({v.x:0.00}, {v.z:0.00})";
    static string P3(Vector3 v) => $"({v.x:0.00}, {v.y:0.00}, {v.z:0.00})";

    // ------------------------------------------------------------------ moving and looking (the stations check's ways)

    void PutAce(Vector3 at, float yaw)
    {
        var cc = movement.GetComponent<CharacterController>();
        at.y = movement.transform.position.y;
        bool was = cc != null && cc.enabled;
        if (cc != null) cc.enabled = false;
        movement.transform.SetPositionAndRotation(at, Quaternion.Euler(0f, yaw, 0f));
        if (cc != null) cc.enabled = was;
        if (firstPerson) view.LookTo(yaw, 10f);
    }

    // First person: turn the view onto a point (as a mouse would).
    IEnumerator LookAt(Vector3 point)
    {
        Vector2 a = AimAssist.Angles(Eye(), point);
        view.LookTo(a.x, a.y);
        yield return Frames(3);
    }

    // Ace's first-person eye where he stands (the camera trails a frame: worked out from the view instead).
    Vector3 Eye()
    {
        Vector3 at = movement.transform.position;
        float floor = at.y - 1f;
        return new Vector3(at.x, floor + view.eyeHeight - movement.EyeDrop, at.z);
    }

    IEnumerator AimAt(Vector3 point)
    {
        if (interactor.IsAtStation)
        {
            BeverageLook look = interactor.CurrentStation.GetComponentInChildren<BeverageLook>();
            if (look != null)
            {
                look.StepAimTo(point);
                yield return Frames(2);
                yield return Await(() => !look.Aim.Gliding, 1.5f);
            }
            yield return Frames(3);
        }
        else yield return LookAt(point);
    }

    IEnumerator AfterBlend()
    {
        yield return Frames(3);
        CinemachineBrain brain = Camera.main != null ? Camera.main.GetComponent<CinemachineBrain>() : null;
        yield return Await(() => brain == null || !brain.IsBlending, 4f);
        yield return Frames(3);
    }

    static Vector3 Point(Component c)
    {
        var col = c.GetComponentInChildren<Collider>();
        return col != null ? col.bounds.center : c.transform.position;
    }

    static Vector3 Middle(Transform t)
    {
        var r = t.GetComponentsInChildren<Renderer>().Where(x => x.enabled).ToArray();
        if (r.Length == 0) return t.position;
        Bounds b = r[0].bounds;
        foreach (Renderer x in r) b.Encapsulate(x.bounds);
        return b.center;
    }

    static Vector3 Chest(CustomerBrain who) =>
        who.LookTarget != null ? who.LookTarget.position - Vector3.up * .2f : who.transform.position + Vector3.up * 1.4f;

    // The first point on a customer that the eye sees past every solid (their face, their chest, their middle); the chest when
    // none is clear (the leg's line then says what the prompt was).
    Vector3 SeenPoint(Vector3 eye, CustomerBrain who)
    {
        var points = new List<Vector3>();
        if (who.LookTarget != null) points.Add(who.LookTarget.position);
        points.Add(Chest(who));
        points.Add(who.transform.position + Vector3.up * 1f);
        foreach (Vector3 point in points)
        {
            Vector3 to = point - eye;
            bool clear = true;
            foreach (RaycastHit hit in Physics.RaycastAll(eye, to.normalized, to.magnitude, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            {
                if (hit.collider.transform.IsChildOf(movement.transform) || hit.collider.transform.IsChildOf(who.transform)) continue;
                clear = false;
                break;
            }
            if (clear) return point;
        }
        return Chest(who);
    }

    static Vector3 Flat(Vector3 v) { v.y = 0f; return v; }
}
