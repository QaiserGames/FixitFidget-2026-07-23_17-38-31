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
// THE SPINE: A PLAY CHECK (10 Nov 2026; Spine, Quests, QuestHud, CartChapter, SpineCard)
//
// Fixit Fidget > Spine > Lab 1 - The cart to the keys (lab, drives itself)
//   A lab session with NO save file whose new game starts on the cart (Spine.LabCartKey), as the real game's does. It checks
//   the cart's set-up (the café's own counter, mat and machine on the pavement; the shop shut; the gate, the queue and the
//   walkable floor; the morning's hours; the HUD's chip and its words), photographs it from above and in first person, and
//   then PLAYS the mornings until the deposit is saved:
//     Monday     coffees. The first by a virtual gamepad from above (talk across the cart, the machine's close-up, the
//                hand-over across the cart); the second the same way in first person; the rest by the lab's own hand.
//     Tuesday    the first repair by pad from above (off the tray, onto the mat, the close-up that opens by itself, the
//                lab's hand on the screws, Square to pick it up, back across the cart); then coffees.
//     Wednesday  the first repair by pad in first person; the rest by the lab's hand; and so on until the deposit is in.
//   Each evening it reads the phone (Tonight is the money and the quest; no stars, no reviews), the button's words ("Pack up
//   for today", then "Get the keys") and the save on disk. Then the keys: the card, the café's first checkpoint on disk, the
//   scene's reload, and the café's Day 1 as it has always been, with what the deposit left of the cart's money, the stations
//   back in the café, the patio dressed again, and the café's quest on the HUD and the phone.
//   THE LAB'S OWN HAND (said plainly): it takes a request with the game's own calls (HearIntake, AcceptJob), fills a cup it
//   took from the stack without the pour (no beans are used), does a repair's steps the way the stations check does (each
//   screw, cover and part by its own Activate), and hands over with the game's paying calls (ServeDrink, CompleteJob). So
//   the money, the counts and the quest are the game's; what a thumb feels is the pad legs' to show, and his to judge.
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
    public const int CartMode = 1, LadderMode = 2, TitleMode = 3;
    /// <summary>The ladder lab's made-up save: the till holds the lease and a little over.</summary>
    public const int LadderMoney = 2000;
    /// <summary>The most mornings the cart lab plays before it says the deposit never came.</summary>
    public const int MostMornings = 7;

    public int mode = CartMode;

    protected override string Title => mode == LadderMode
        ? "The spine: the café's quests, the lease and the next city's card - play check"
        : mode == TitleMode ? "The spine: the start screen's New Game lands on the cart, Continue carries on - play check"
        : "The spine: the cart, its quest, the keys and the café's Day 1 - play check";
    protected override string Tag => "[Spine lab]";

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
        lab.mode = asked == LadderMode ? LadderMode : asked == TitleMode ? TitleMode : CartMode;
        lab.folder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Logs", "Spine",
            $"spine-{(lab.mode == LadderMode ? "ladder" : lab.mode == TitleMode ? "title" : "cart")}-{DateTime.Now:yyyy-MM-dd_HHmmss}"));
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

    // ------------------------------------------------------------------ LAB 1: THE CART TO THE KEYS

    IEnumerator TheCart()
    {
        DayClock.LabEndWhenDone = true;   // the café's Day 1 after the keys runs as the real game's would
        yield return Until(() => DayClock.Instance != null && DayClock.Instance.IsOpen && !DayClock.Instance.DayOver && Camera.main != null,
            30f, "the first morning is open");
        if (!lastWait) yield break;
        if (!Find()) yield break;
        DayClock clock = DayClock.Instance;

        // ---------- the chapter ----------
        Check(SaveManager.Instance != null && !SaveManager.Instance.HasSave && Spine.OnCart && Spine.Chapter == Spine.Cart,
            $"a new game (no save file) starts on the cart (chapter {Spine.Chapter}; a save: {(SaveManager.Instance != null && SaveManager.Instance.HasSave)})");
        CartChapter cart = CartChapter.Instance;
        Check(cart != null && cart.Problems.Length == 0 && cart.GroupsMoved == 3,
            $"the cart is laid out: {(cart != null ? cart.GroupsMoved : 0)} of 3 station groups on the pavement, {(cart != null ? cart.PutAway : 0)} pieces of the shop's dressing put away" +
            (cart != null && cart.Problems.Length > 0 ? "; NOT RIGHT: " + cart.Problems : ""));
        if (cart == null) yield break;
        Check(clock.Day == 1 && Mathf.Approximately(clock.OpeningHour, CartChapter.Opens) && Mathf.Approximately(clock.ClosingHour, CartChapter.Closes)
              && Mathf.Approximately(clock.DayLengthSeconds, CartChapter.MorningSeconds),
            $"Day 1 is a morning: {DayClock.HourWords(clock.OpeningHour)} to {DayClock.HourWords(clock.ClosingHour)} in {clock.DayLengthSeconds:0} s (it is {DayClock.HourWords(clock.CurrentHour)})");
        Check(Weekdays.Label(1) == "Monday · The cart" && !NightCycle.FollowsTheDay,
            $"its name is \"{Weekdays.Label(1)}\", and no night follows a cart's morning");
        Check(Money == 0 && Quests.Main != null && Quests.Main.id == Quests.CartKeys && !Quests.Done(Quests.CartKeys),
            $"the till starts at ${Money}; the quest is \"{(Quests.Main != null ? Quests.Main.title : "none")}\"");
        yield return TheOpeningCard();
        aimWas = AimAssist.Enabled;
        aimTaken = true;
        AimAssist.Enabled = true;
        PlugInPad("Spine lab pad");
        yield return Frames(4);
        if (view.FirstPersonSelected) view.SetFirstPerson(false);
        yield return Seconds(1.2f);
        ThePlaces(cart);
        yield return TheHudAndTheLook(cart);

        // ---------- the mornings ----------
        for (int morning = 1; morning <= MostMornings && !keysTaken; morning++)
        {
            yield return Morning(morning);
            if (!lastWait) yield break;
            yield return Evening(morning);
            if (!lastWait) yield break;
        }
        Check(keysTaken, $"the deposit was saved and the keys taken within {MostMornings} mornings ({morningsPlayed} played; the till ${Money})");
        if (!keysTaken) yield break;
        yield return TheCafeAfterTheKeys();
    }

    // A new game's first morning opens on the chapter's card, the game waiting under it.
    IEnumerator TheOpeningCard()
    {
        DayClock clock = DayClock.Instance;
        yield return Until(() => SpineCard.Showing, 3f, "the first morning opens on the chapter's card");
        if (!lastWait) yield break;
        float hour = clock.CurrentHour;
        Check(SpineCard.Words == CartChapter.OpeningTitle + " · " + CartChapter.OpeningLine && Regulars.Words(CartChapter.OpeningLine) <= 7,
            $"it says \"{SpineCard.Words}\" (its line {Regulars.Words(CartChapter.OpeningLine)} words; seven at most)");
        yield return Seconds(1.5f);
        Check(Time.timeScale <= 0f && Mathf.Approximately(clock.CurrentHour, hour) && FindObjectsByType<CustomerBrain>(FindObjectsInactive.Exclude).Length == 0,
            $"the game waits under it (time scale {Time.timeScale:0.##}, the clock still at {DayClock.HourWords(clock.CurrentHour)}, nobody on the way yet)");
        PausePhone pause = PausePhone.Instance;
        Check(pause == null || !pause.Open(), "the pause phone stays in Ace's pocket while it shows");
        yield return Photo("cart-00-the-opening-card");
        Check(SpineCard.PressForLab(), "a press takes it away");
        yield return Until(() => !SpineCard.Showing && Time.timeScale > 0f, 2f, "and the morning runs");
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

    // Where everything stands on the pavement (notes, and the few things that must be so for the cart to play).
    void ThePlaces(CartChapter cart)
    {
        Transform till = interactor.CounterStation.StandPoint, drinks = interactor.DrinksStation.StandPoint, bench = Bench().StandPoint;
        Vector3 ace = movement.transform.position;
        Note($"Ace starts at {P(ace)}, facing {movement.transform.eulerAngles.y:0}°; the till's stand point {P(till.position)} facing {till.eulerAngles.y:0}°, " +
             $"the mat's {P(bench.position)} facing {bench.eulerAngles.y:0}°, the machine's {P(drinks.position)} facing {drinks.eulerAngles.y:0}°");
        Check(InTheAisle(till.position) && InTheAisle(bench.position) && InTheAisle(drinks.position) && InTheAisle(ace),
            $"Ace and his three places are in the aisle between the cart and the shop window (z {CartChapter.Back:0.00} to -0.25)");
        Check(interactor.IsBehindCounter(till.position + Vector3.up) && interactor.IsBehindCounter(bench.position + Vector3.up) && interactor.IsBehindCounter(drinks.position + Vector3.up),
            "all three count as behind the counter (the whole aisle is the staff side: E reaches across the cart from any of them)");
        Check(Facing(till, Vector3.back) && Facing(bench, Vector3.back) && Facing(drinks, Vector3.back),
            "each stand point faces the street (the machine was turned to face Ace)");
        float tillToMachine = Flat(drinks.position - till.position).magnitude, tillToMat = Flat(bench.position - till.position).magnitude;
        Note($"the till to the machine {tillToMachine:0.00} m (its close-up is offered within 1.5 m of its stand point), the till to the mat {tillToMat:0.00} m");
        Check(tillToMachine > 1.6f, $"standing at the till, E is the queue's, not the machine's close-up ({tillToMachine:0.00} m from its stand point; over 1.5)");

        CounterQueue queue = FindAnyObjectByType<CounterQueue>();
        Check(queue != null && queue.SlotCount >= 2, $"the queue has its places ({(queue != null ? queue.SlotCount : 0)})");
        if (queue != null)
            for (int i = 0; i < queue.SlotCount; i++)
            {
                Vector3 p = queue.SlotPoint(i).position;
                Check(Mathf.Abs(p.z - CartChapter.QueueZ) < .05f && !interactor.IsBehindCounter(p + Vector3.up) && Mathf.Abs(p.x - CartChapter.X) < CartChapter.HalfLength,
                    $"queue place {i} at {P(p)}: in front of the cart, {Flat(p - till.position).magnitude:0.00} m from the till (E reaches {interactor.AcrossCounterReach:0.0} m across)");
            }
        Check(Flat(spawner.transform.position - CartChapter.Gate).magnitude < .05f && CafeArrivals.SkipPoint != null,
            $"people come onto the pavement at the gate {P(spawner.transform.position)} (the routes' points on the apron are left out)");

        // The things on the cart's top.
        StationInteractable machine = interactor.DrinksStation;
        BeverageCupSupply stack = Stack();
        Transform mat = MatTransform(Bench());
        IntakeShelf shelf = IntakeShelf.Instance;
        Check(mat != null && OnTheCart(mat.position), $"the repair mat is on the cart ({(mat != null ? P3(mat.position) : "none")})");
        Check(OnTheCart(machine.transform.position), $"the coffee machine is on the cart ({P3(machine.transform.position)})");
        Check(stack != null && OnTheCart(stack.transform.position), $"its cup stack too ({(stack != null ? P3(stack.transform.position) : "none")})");
        BeverageControl[] paddles = machine.GetComponentsInChildren<BeverageControl>();
        float paddleZ = paddles.Length > 0 ? paddles.Average(c => Point(c).z) : machine.transform.position.z;
        Check(paddles.Length > 0 && paddleZ > machine.transform.position.z - .02f,
            $"the machine's paddles are on Ace's side of it ({paddles.Length} control(s) at z {paddleZ:0.00}; the machine's middle z {machine.transform.position.z:0.00})");
        Check(shelf != null && shelf.HasRoom, "the intake tray has room");
        Note($"the cart's body: x {CartChapter.X - CartChapter.HalfLength:0.00} to {CartChapter.X + CartChapter.HalfLength:0.00}, z {CartChapter.Front:0.00} to {CartChapter.Back:0.00}, top {CartChapter.Top:0.00}");

        // The shop, shut; the street, quiet.
        Check(cart.ShopFront != null && cart.CartBody != null && cart.ShopFront.childCount > 10 && cart.CartBody.childCount > 10,
            $"the shut shop and the cart are built ({(cart.ShopFront != null ? cart.ShopFront.childCount : 0)} and {(cart.CartBody != null ? cart.CartBody.childCount : 0)} pieces; greybox)");
        Check(FindObjectsByType<PatronSpawner>(FindObjectsInactive.Exclude).All(p => !p.enabled), "no patrons come to a cart (the café's seats are behind its shut door)");
        Check(FindObjectsByType<CustomerBrain>(FindObjectsInactive.Exclude).Length <= 1, "the morning starts with nobody at the cart yet (or its first arrival on the way)");
        Vector2 arc = view.OverheadArc;
        Vector4 limits = view.OverheadLimits;
        Check(arc.y < 180f && Mathf.Abs(Mathf.DeltaAngle(view.OverheadAngle.x, CartChapter.ViewYaw)) < 1f,
            $"the overhead view is from the street: bearing {view.OverheadAngle.x:0}°, {arc.y:0}° either side, tilt {view.OverheadAngle.y:0}°, {view.OverheadAngle.z:0.0} m (limits {limits.z:0}-{limits.w:0} m)");
    }

    // The HUD on the cart, and the photos of the set-up, from above and in first person.
    IEnumerator TheHudAndTheLook(CartChapter cart)
    {
        HudCorners hud = HudCorners.Instance;
        QuestHud quest = QuestHud.Instance;
        yield return Until(() => hud != null && hud.Showing && quest != null && quest.ChipShowing, 8f, "the HUD is up, the quest's chip under its column");
        if (hud == null || quest == null) yield break;
        // (The window shortens a day's name that doesn't fit its sill: "Mon · The cart".)
        Check(hud.ClockLine.StartsWith("Mon", StringComparison.Ordinal) && hud.ClockLine.Contains("· The cart"), $"the window says the morning: \"{hud.ClockLine}\"");
        Check(!hud.CafeFrontShowing, "no stars' road on the cart (the quest's chip is its road)");
        QuestStep next = Quests.Next(Quests.Main);
        Check(next != null && next.id == Quests.StepCoffees && quest.ChipWords == next.words && quest.ChipUnder.Trim() == "0 / " + Quests.CoffeesToSell && !quest.ChipTicked,
            $"the chip is the quest's next step: \"{quest.ChipWords}\" {quest.ChipUnder.Trim()}");
        Check(Regulars.Words(quest.ChipWords) <= Quests.StepWords, $"...in at most {Quests.StepWords} words ({Regulars.Words(quest.ChipWords)})");
        HudApart("the cart's first morning");
        // Round 3 (the first two runs' photos): the chip's picture reads on its band, and its bar stops short of its count.
        Check(quest.PictureOnPaper, "the chip's picture stands on a disc of the phone's paper (an ink-drawn mug was a brown square on the band)");
        Check(quest.BarClearOfCount, "the chip's bar stops short of its count");
        // ...and the till's idle prompt: from above, with empty hands and nobody at the cart yet, E offers nothing (rounds 1 and 2
        // read "Return or discard a cup", then "Take a cup": the machine is inside Ace's reach from the cart's till).
        yield return Frames(3);
        string idle = interactor.CurrentPrompt ?? "";
        bool nobody = interactor.QueueHead() == null && carry.Count == 0 && !view.WalkingFirstPerson;
        if (nobody)
        {
            if (idle.Length > 0) Note("in Ace's reach at the till: " + InReach(movement.transform.position, 2.2f));
            Check(idle.Length == 0, $"from above at the till, hands empty and nobody at the cart yet, E offers nothing (on the cart the machine's parts are its close-up's): \"{idle}\"");
        }
        else Note($"someone was already at the cart (or something in hand), so the till's idle prompt wasn't read (\"{idle}\")");
        yield return Photo("cart-01-monday-from-above");

        // The view's two ends, and the far view: what the greybox looks like from the street's sides.
        Vector3 home = view.OverheadAngle;
        view.OrbitTo(CartChapter.ViewYaw + 90f, CartChapter.ViewPitch, CartChapter.ViewDistance);
        yield return Seconds(.4f);
        Check(Mathf.Abs(Mathf.DeltaAngle(view.OverheadAngle.x, CartChapter.ViewYaw + CartChapter.ViewArc)) < 1f,
            $"the orbit stops at its arc's end ({view.OverheadAngle.x:0}° asked 90: it would go behind the shop, whose roof hides the cart)");
        yield return Photo("cart-02-from-above-one-end-of-the-arc");
        view.OrbitTo(CartChapter.ViewYaw - CartChapter.ViewArc, CartChapter.ViewPitch, CartChapter.ViewDistance);
        yield return Seconds(.4f);
        yield return Photo("cart-03-from-above-the-other-end");
        view.OrbitTo(CartChapter.ViewYaw, 60f, CartChapter.ViewFar);
        yield return Seconds(.4f);
        yield return Photo("cart-04-from-above-far-and-steep");
        view.OrbitTo(CartChapter.ViewYaw, 38f, CartChapter.ViewNear);
        yield return Seconds(.4f);
        yield return Photo("cart-05-from-above-near-and-low");
        view.OrbitTo(home.x, home.y, home.z);
        yield return Seconds(.4f);

        // First person: from behind the till to the street, then round to the shop's door behind him.
        view.SetFirstPerson(true);
        yield return Seconds(1.2f);
        Check(view.FirstPersonSelected, "first person on the cart");
        view.LookTo(180f, 12f);
        yield return Frames(6);
        yield return Photo("cart-06-first-person-over-the-cart");
        view.LookTo(120f, 20f);
        yield return Frames(6);
        yield return Photo("cart-07-first-person-the-machine-end");
        view.LookTo(235f, 22f);
        yield return Frames(6);
        yield return Photo("cart-08-first-person-the-mat-end");
        view.LookTo(0f, 0f);
        yield return Frames(6);
        yield return Photo("cart-09-first-person-the-shut-shop-behind");
        view.LookTo(180f, 12f);
        view.SetFirstPerson(false);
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
            yield return Photo("cart-10-the-phone-by-day");
            pause.Resume();
            yield return Frames(4);
        }
    }

    // ------------------------------------------------------------------ a morning

    IEnumerator Morning(int day)
    {
        DayClock clock = DayClock.Instance;
        yield return Until(() => clock != null && clock.Day == day && clock.IsOpen && !clock.DayOver, 30f, $"morning {day} opens ({Weekdays.Name(day)})");
        if (!lastWait) yield break;
        morningsPlayed = day;
        int quota = CartChapter.Quota(day), tillWas = Money;
        int drinksWas = Quests.Counter(Quests.CountCartDrinks), repairsWas = Quests.Counter(Quests.CountCartRepairs);
        int checkpointsWas = QuestHud.Instance != null ? QuestHud.Instance.CheckpointsPlayed : 0;
        DayDefinition today = CartChapter.Day(day);
        Note($"--- morning {day} ({Weekdays.Name(day)}): {quota} people to come; {today.intent} The till ${tillWas}; " +
             $"{drinksWas} coffee(s) and {repairsWas} repair(s) so far; stock {(ShopInventory.Instance != null ? ShopInventory.Instance.Cups : 0)} cups.");
        int drinkVisits = 0, repairVisits = 0, mostAtOnce = 0;
        bool navChecked = day != 1;
        // Once the deposit is in mid-morning, what the chip settles on (after its checkpoint and the quest's card): the quest's
        // name over what is left to do, the morning (the keys come with the evening's phone).
        float keysAt = -1f;
        int settledLooks = 0, finishLooks = 0;
        string keysTitle = Quests.Find(Quests.CartKeys).title, lastSettled = "";
        float until = Time.realtimeSinceStartup + CartChapter.MorningSeconds + 120f;
        while (clock != null && !clock.DayOver && Time.realtimeSinceStartup < until)
        {
            CustomerBrain[] here = FindObjectsByType<CustomerBrain>(FindObjectsInactive.Exclude);
            mostAtOnce = Mathf.Max(mostAtOnce, here.Count(c => c != null && !c.IsLeaving));
            QuestHud chipNow = QuestHud.Instance;
            if (chipNow != null && Quests.Done(Quests.CartKeys))
            {
                if (keysAt < 0f) keysAt = Time.realtimeSinceStartup;
                if (Time.realtimeSinceStartup - keysAt > 9f && chipNow.ChipShowing && !chipNow.CheckpointShowing && !chipNow.CardShowing)
                {
                    settledLooks++;
                    lastSettled = chipNow.ChipWords + " / " + chipNow.ChipUnder.Trim();
                    if (chipNow.ChipWords == keysTitle && chipNow.ChipUnder.Trim() == CartChapter.FinishWords && chipNow.ChipTicked) finishLooks++;
                }
            }
            if (!navChecked && here.Length > 0 && here[0] != null) navChecked = TheFloor(here[0]);

            // Somebody new at the cart: whoever has waited longest (the game's own order).
            CustomerInteractable headTalk = interactor.QueueHead();
            CustomerBrain head = headTalk != null ? headTalk.Brain : null;
            if (head != null && !head.IsLeaving && (head.CanHearIntake || head.CanDecide))
            {
                bool repair = head.Record != null && head.Record.kind == JobKind.Repair;
                // Which hand: the pad for the visits that teach (the first coffees, the first repairs), the lab's own for the rest.
                bool pad = !head.CanDecide && (repair ? repairVisits == 0 && (day == 2 || day == 3) : day == 1 && drinkVisits < 2);
                bool fp = pad && (repair ? day == 3 : drinkVisits == 1);
                if (repair) repairVisits++; else drinkVisits++;
                if (pad) yield return PadVisit(head, repair, fp, $"day{day}-{(repair ? "repair" : "drink")}{(fp ? "-first-person" : "-from-above")}");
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
        Check(clock != null && clock.DayOver, $"morning {day} ended by itself once its people were served ({(clock != null ? clock.SecondsIntoDay : 0f):0} s in; closed {(clock != null ? clock.ClosedAtSeconds : -1f):0} s in)");
        lastWait = clock != null && clock.DayOver;
        if (!lastWait) yield break;
        int drinks = Quests.Counter(Quests.CountCartDrinks) - drinksWas, repairs = Quests.Counter(Quests.CountCartRepairs) - repairsWas;
        Check(spawner.SpawnedToday == quota && clock.Lost == 0 && clock.Served == drinks + repairs,
            $"...{spawner.SpawnedToday} people came (its {quota}), {clock.Served} hand-overs ({drinks} coffee(s), {repairs} repair(s)), {clock.Lost} lost; at most {mostAtOnce} at the cart at once");
        Check(mostAtOnce <= today.maxCustomers, $"never more than {today.maxCustomers} at the cart at once this morning ({mostAtOnce}; Tuesday's come one at a time: the first repair has the cart to itself)");
        // (Round 4: who brings a device is the morning's own order, never a roll: Wednesday has its two, every time.)
        int devicesDue = today.walkInRepairs != null ? Mathf.Min(today.walkInRepairs.Length, day == 1 ? 0 : day == 2 ? 1 : 2) : 0;
        bool kindRight = day == 1 ? repairs == 0 && drinks == quota : repairs == devicesDue && drinks >= quota - devicesDue;
        Check(kindRight, $"the morning was what it says: {(day == 1 ? "coffees only" : day == 2 ? "one repair, then coffees" : "two repairs among the coffees")} ({drinks} and {repairs}; {devicesDue} device(s) due)");
        Check(Money > tillWas && Money - tillWas == clock.Earned,
            $"the till went from ${tillWas} to ${Money}: the morning's ${clock.Earned} (tips ${clock.Tips})");
        int played = (QuestHud.Instance != null ? QuestHud.Instance.CheckpointsPlayed : 0) - checkpointsWas;
        Note($"checkpoints the chip played this morning: {played}; waiting for the HUD: {(QuestHud.Instance != null ? QuestHud.Instance.Waiting : 0)}");
        if (keysAt >= 0f)
        {
            if (settledLooks > 0)
                Check(finishLooks == settledLooks, $"with the deposit in and the morning still open, the chip is the quest's name, ticked, over what is left: \"{lastSettled}\" ({finishLooks} of {settledLooks} looks)");
            else Note("the deposit came in with the morning's last hand-over (or with the quest already done at its start): the chip's settled line wasn't looked at");
        }
    }

    // The walkable floor at the cart, read with the first arrival's own agent: the queue's places and the gate are on it, the
    // cart itself is a hole in it.
    bool TheFloor(CustomerBrain someone)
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
        Vector3 middle = new Vector3(CartChapter.X, 0f, (CartChapter.Front + CartChapter.Back) * .5f);
        bool hole = !NavMesh.SamplePosition(middle, out NavMeshHit under, .15f, filter);
        Check(hole, $"the cart is a hole in the walkable floor (its middle {P(middle)}: {(hole ? "nothing within 0.15 m" : "floor at " + P(under.position))})");
        return true;
    }

    // ------------------------------------------------------------------ an evening on the cart

    IEnumerator Evening(int day)
    {
        DayClock clock = DayClock.Instance;
        yield return Until(() => clock != null && clock.DayOver && RecapUI.Showing, 60f, $"morning {day} closes: the phone comes up");
        if (!lastWait) yield break;
        yield return Seconds(1f);   // it rises
        RecapUI recap = FindAnyObjectByType<RecapUI>();
        RecapPhone phone = recap != null ? recap.Phone : null;
        Check(phone != null && phone.Root != null && phone.Root.activeInHierarchy, "the recap is Ace's phone");
        if (phone == null) { lastWait = false; yield break; }
        Quests.Tick();
        Quest main = Quests.Main;
        bool keys = Spine.KeysReady;
        string label = phone.CloseLabel != null ? phone.CloseLabel.text : "";
        Note($"evening {day}: the till ${Money}; coffees {Quests.Counter(Quests.CountCartDrinks)}, repairs {Quests.Counter(Quests.CountCartRepairs)}; " +
             $"\"{(main != null ? main.title : "none")}\" {Quests.StepsDone(main)} of {(main != null ? main.steps.Length : 0)} steps" +
             $" ({string.Join(", ", (main != null ? main.steps : new QuestStep[0]).Select(s => s.words + (Quests.Done(s) ? " done" : " " + Quests.CountWords(s))))}); the keys {(keys ? "ready" : "not yet")}");
        Check(label == (keys ? Spine.KeysLabel : Spine.CartTomorrowLabel), $"the evening's button reads \"{label}\" ({(keys ? "the deposit is saved" : "the deposit isn't saved yet")})");
        Check(string.Join(",", phone.DockApps) == "Franchise,Notes" && phone.LabelOf(RecapPhone.App.Franchise) == RecapPhone.QuestsTitle,
            $"the cart's phone has the Quests and Notes on its bar ({string.Join(", ", phone.DockApps.Select(a => phone.LabelOf(a)))}; no reviews, no shop, no café to arrange)");
        string tonight = RecapPhone.Plain(phone.ContentText());
        bool starCard = phone.Viewport != null && phone.Viewport.GetComponentsInChildren<Transform>(false).Any(t => t.name == "Stars");
        Check(phone.Current == RecapPhone.App.Tonight && phone.QuestCardsShown == 1 && main != null && tonight.Contains(main.title)
              && tonight.IndexOf("review", StringComparison.OrdinalIgnoreCase) < 0 && !starCard,
            $"Tonight is the morning's money and the quest's card: no star bar ({(starCard ? "THERE" : "none")}), no reviews");
        Check(RecapPhone.TomorrowLine(day).Length > 0 && tonight.Contains(RecapPhone.TomorrowLine(day)), $"...and what tomorrow brings: \"{RecapPhone.TomorrowLine(day)}\"");
        yield return Photo($"cart-day{day}-evening-tonight");
        phone.Open(RecapPhone.App.Franchise);
        yield return Frames(3);
        yield return Seconds(.5f);
        string quests = RecapPhone.Plain(phone.ContentText());
        Check(phone.Current == RecapPhone.App.Franchise && quests.Contains(RecapPhone.QuestsTitle) && phone.QuestCardsShown == 1 && main != null
              && main.steps.All(s => quests.Contains(s.words)),
            $"the Quests page is the cart's quest and its steps ({phone.QuestCardsShown} card)");
        yield return Photo($"cart-day{day}-evening-quests");
        phone.Open(RecapPhone.App.Tonight);
        yield return Frames(3);
        yield return Seconds(.3f);

        if (!keys)
        {
            int till = Money;
            phone.CloseButton.onClick.Invoke();
            yield return Until(() => clock.Day == day + 1 && clock.IsOpen && !clock.DayOver, 20f, $"\"{Spine.CartTomorrowLabel}\" opens the next morning ({Weekdays.Name(day + 1)})");
            if (!lastWait) yield break;
            SaveData disk = ReadLabSave(out string problem);
            Check(disk != null && disk.chapter == Spine.Cart && disk.day == day + 1 && !disk.dayCompleted && disk.money == till,
                disk != null ? $"the save is the cart's next morning: chapter {disk.chapter}, day {disk.day}, ${disk.money}" : "the save could be read (" + problem + ")");
            Check(SaveManager.Instance != null && SaveManager.Instance.Reputation != null && SaveManager.Instance.Reputation.StarsEarned == 0,
                "no stars were earned on the cart");
            yield break;
        }

        // ---------- the keys ----------
        int reloads = TitleScreen.Reloads, money = Money, cards = SpineCard.Shown;
        phone.CloseButton.onClick.Invoke();
        yield return Until(() => SpineCard.Showing, 3f, $"\"{Spine.KeysLabel}\": the keys' card comes up");
        if (!lastWait) yield break;
        Check(SpineCard.Shown == cards + 1 && SpineCard.Words.StartsWith("The keys", StringComparison.Ordinal), $"it says \"{SpineCard.Words}\"");
        SaveData cafe = ReadLabSave(out string why);
        Check(cafe != null && cafe.chapter == Spine.Cafe && cafe.day == 1 && !cafe.dayCompleted && cafe.money == money - Spine.Deposit
              && cafe.quests != null && cafe.quests.doneQuests.Contains(Quests.CartKeys) && cafe.quests.cartMornings == day,
            cafe != null
                ? $"the café's first checkpoint is on disk: chapter {cafe.chapter}, day {cafe.day}, ${cafe.money} (the cart's ${money} less the ${Spine.Deposit} deposit), {cafe.quests.cartMornings} cart mornings on record"
                : "the café's checkpoint could be read (" + why + ")");
        Check(cafe != null && cafe.cafe != null && cafe.cafe.format > 0 && cafe.cafe.sheetsLeft != null && cafe.cafe.sheetsLeft.Length > 0 && cafe.reputation == 0 && cafe.starsEarned == 0,
            cafe != null && cafe.cafe != null ? $"...a new game's café: {cafe.cafe.pieces.Length} pieces, {cafe.cafe.sheetsLeft.Length} dust sheets lying, no stars" : "...with its café's layout");
        yield return Seconds(1.4f);
        yield return Photo("keys-01-the-card");
        Check(SpineCard.PressForLab(), "a press takes the card away");
        yield return Until(() => TitleScreen.Reloads > reloads && DayClock.Instance != null && Spine.InCafe && !CartChapter.Active, 30f,
            "the scene reloads into the café");
        keysTaken = lastWait;
        moneyAtKeys = money;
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
        Check(clock.Day == 1 && clock.OpeningHour > CartChapter.Opens + .5f && clock.ClosingHour > CartChapter.Closes + .5f && Weekdays.Label(1) == "Monday · Day 1",
            $"it is the café's Day 1, \"{Weekdays.Label(1)}\": {DayClock.HourWords(clock.OpeningHour)} to {DayClock.HourWords(clock.ClosingHour)} in {clock.DayLengthSeconds:0} s");
        Check(Money == moneyAtKeys - Spine.Deposit, $"the till holds what the deposit left: ${Money} (${moneyAtKeys} less ${Spine.Deposit})");
        Check(Quests.Done(Quests.CartKeys) && Quests.CartMornings == morningsPlayed && Quests.Main != null && Quests.Main.id == Quests.SecondAces,
            $"the cart's quest is done on record ({Quests.CartMornings} mornings), and the café's is \"{(Quests.Main != null ? Quests.Main.title : "none")}\"");

        // The stations are the café's again, where the scene has them; the patio is dressed; the street's routes are whole.
        Transform till = interactor.CounterStation.StandPoint, drinks = interactor.DrinksStation.StandPoint, bench = Bench().StandPoint;
        Check(till.position.z > 10f && drinks.position.z > 10f && bench.position.z > 10f && movement.transform.position.z > 5f,
            $"the till, the machine and the bench are inside the café again (stand points {P(till.position)}, {P(drinks.position)}, {P(bench.position)}; Ace at {P(movement.transform.position)})");
        Check(spawner.transform.position.z > -2f && spawner.transform.position.z < 0f && CafeArrivals.SkipPoint == null,
            $"people come in by the door again ({P(spawner.transform.position)}), along the whole of their routes");
        GameObject root = GameObject.Find("ACE'S CAFE - layout study 02");
        Transform bistro = root != null ? root.transform.Find("08 - front patio bistro nook") : null;
        Transform words = root != null ? root.transform.Find("30 - cafe redesign/Street 1 - the storefront's words") : null;
        Check(bistro != null && bistro.gameObject.activeInHierarchy && words != null && words.gameObject.activeInHierarchy,
            "the patio is dressed again and the café's name is over its door (nothing the cart put away stayed away)");
        Check(GameObject.Find("The shut shop (greybox)") == null && GameObject.Find("Ace's cart (greybox)") == null, "the cart and the shut shop are gone with the cart's scene");
        CafeLayout layout = CafeLayout.Instance;
        Quests.Sheets(out int lying, out int sheets);
        Check(layout != null && layout.AppliedFrom == CafeLayout.Source.SavedLayout && sheets > 0 && lying == sheets,
            $"the room is the half-finished café a new game opens: {(layout != null ? layout.Seats : 0)} seats, {lying} of {sheets} dust sheets lying ({(layout != null ? layout.AppliedFrom.ToString() : "no layout")})");
        Vector2 arc = view.OverheadArc;
        Check(arc.y >= 180f && view.OverheadAngle.z > CartChapter.ViewFar - .5f, $"the overhead view is the café's own again (the whole turn, {view.OverheadAngle.z:0.0} m)");
        Check(FindObjectsByType<PatronSpawner>(FindObjectsInactive.Exclude).Any(p => p.enabled), "the café's patrons can come again");

        // The café's quest on the HUD and the phone.
        HudCorners hud = HudCorners.Instance;
        QuestHud quest = QuestHud.Instance;
        yield return Until(() => hud != null && hud.Showing && quest != null && quest.ChipShowing, 12f, "the café's HUD is up, the quest's chip under its column");
        if (hud != null && quest != null)
        {
            QuestStep next = Quests.Next(Quests.Main);
            Check(hud.CafeFrontShowing && hud.ClockLine.StartsWith("Monday · Day 1", StringComparison.Ordinal), $"the stars' road is back under the jar, the window says \"{hud.ClockLine}\"");
            Check(next != null && next.id == Quests.StepOpen && quest.ChipWords == next.words && quest.ChipUnder.Contains(Quests.Main.title) && quest.ChipUnder.Contains("0 / " + Quests.Main.steps.Length),
                $"the chip is the café's first step: \"{quest.ChipWords}\" over \"{quest.ChipUnder.Trim()}\"");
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
        Check(Quests.Done(Quests.StepOpen) && Quests.Done(Quests.StepSheets) && Quests.Done(Quests.StepStars) && !Quests.Done(Quests.StepLease) && !Quests.Done(Quests.SecondAces),
            "what the save already holds is done (the café open, the sheets lifted, the five stars); the lease is still to sign");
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
        Check(main != null && main.steps.All(s => page.Contains(s.words)), "...the main quest's four steps on its card");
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
        Check(clock != null && clock.Day == 1 && clock.IsOpen && Mathf.Approximately(clock.OpeningHour, CartChapter.Opens) && quest != null && quest.ChipShowing && quest.ChipWords == "Sell " + Quests.CoffeesToSell + " coffees",
            $"Monday on the cart: {(clock != null ? DayClock.HourWords(clock.CurrentHour) : "?")}, the chip \"{(quest != null ? quest.ChipWords : "")}\"");
        Check(!File.Exists(LabSavePath), "nothing is saved yet (a new game saves at its first evening)");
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
        Check(wrote, "a cart save is put on disk (Tuesday, $18, the coffees sold)");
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
        Check(clock.Day == 2 && Money == 18 && Quests.Done(Quests.StepCoffees) && !Quests.Done(Quests.StepRepair) && !SpineCard.Showing,
            $"Tuesday on the cart, ${Money}, the coffees done on record, and no opening card a second time");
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
        if (firstPerson)
        {
            firstPerson = false;
            view.SetFirstPerson(false);
            yield return Seconds(1.2f);
        }
        lastWait = true;   // a pad leg that went wrong is said in its own lines; the morning goes on
    }

    IEnumerator PadTalk(CustomerBrain who)
    {
        string name = who.CustomerName;
        yield return Until(() => who == null || who.CanHearIntake, 30f, $"{leg}: {name} is at the cart");
        if (!lastWait || who == null) { lastWait = false; yield break; }
        Transform till = interactor.CounterStation.StandPoint;
        PutAce(till.position, till.eulerAngles.y);
        yield return Frames(4);
        Check(interactor.BehindCounter, $"{leg}: at the till Ace is behind the cart's counter");
        if (firstPerson) yield return LookAt(Chest(who));
        yield return Frames(3);
        string prompt = interactor.CurrentPrompt ?? "";
        Check(prompt.StartsWith("Talk to", StringComparison.Ordinal) && prompt.Contains(name) && interactor.Focused is CustomerInteractable && !interactor.PromptIsReason,
            $"{leg}: the prompt names whoever is waiting, across the cart ({Flat(who.transform.position - movement.transform.position).magnitude:0.00} m): \"{prompt}\"");
        yield return Photo($"{leg}-1-at-the-cart");
        yield return PadPress(GamepadButton.South);
        yield return Until(() => conversation.InConversation, 3f, $"{leg}: ✕ starts the talk across the cart");
        if (!lastWait) yield break;
        yield return Seconds(1.2f);   // the talk's camera comes in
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

    IEnumerator PadRepair(CustomerBrain owner)
    {
        yield return Until(() => owner == null || owner.ActiveJob != null, 4f, $"{leg}: their device is on the cart's tray");
        JobBase job = owner != null ? owner.ActiveJob : null;
        if (job == null) { lastWait = false; yield break; }
        Vector3 on = job.transform.position;
        Check(OnTheCart(on), $"{leg}: it lies on the cart ({P3(on)}): {(job.Record != null ? job.Record.Subject + ", " + job.Record.faultDescription : job.name)}");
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

    static bool InTheAisle(Vector3 p) => p.z < -.25f && p.z > CartChapter.Back - .02f && Mathf.Abs(p.x - CartChapter.X) < CartChapter.HalfLength + 1.2f;

    static bool OnTheCart(Vector3 p) =>
        p.z > CartChapter.Front - .1f && p.z < CartChapter.Back + .1f && Mathf.Abs(p.x - CartChapter.X) < CartChapter.HalfLength + .1f && p.y > CartChapter.Top - .15f && p.y < CartChapter.Top + .8f;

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
