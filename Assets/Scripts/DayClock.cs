using System;
using UnityEngine;

// WHY A CUSTOMER LEFT WITHOUT BEING SERVED.
//
// "Lost" used to be a single number covering two completely different days:
// the day you over-committed and three people stormed off, and the day you
// judged you were full, declined three walk-ins, and served everyone you took.
// Those are a failure and a good decision, and the recap called them the same
// thing — so it could never answer "what screwed me today?", which is the
// question the whole upgrade loop hangs off.
//
// Only ever APPEND to this. It's headed for save data and the journal.
public enum LostReason
{
    StormedOutInQueue,   // ran out of patience before you even heard them
    StormedOutWaiting,   // you took the job and didn't get back in time
    Declined,            // you pressed Q. A choice, not a failure.
    OutOfStock,          // couldn't make their drink. Not your fault today.
    ShelfFull,           // no room to take the device
    StillInShopAtClose   // day ended with them unserved
}

// ---------------------------------------------------------------------------
// THE DAY ENDS WHEN THE WORK ENDS (7 Nov 2026, Round 5; his D4 A of 1 Nov, unlocked by his 6 Nov picks)
//
// His words: "I could literally go outside and do nothing" (N097, 1 Nov, 23:10); "it's done for the day" (N046); and on 6 Nov,
// "There's a lot of downtime while I'm waiting for customers to even get to the register" (M66). Observer B measured Day 2's last
// minute empty by design: walk-ins' last orders 68 s before closing, then nothing until the clock reached 8 PM (24:42-25:04, 22 s
// of nothing; 26% of Days 2-3 idle in all). The plan's answer, which he took (D4 A): "Last orders stay at their time; once the
// last guest inside has been served and the pads are empty, the clock runs to 8 PM in a few seconds and closing comes."
// PlateUp!, the game he named, ends its day when the customers are served, not at a fixed hour.
//
// So, while the café is open: once the work is done (Downtime.WorkDone: walk-ins' last orders called, no named visit still to
// come, nobody inside who isn't on their way out, no ticket on the rail, nobody walking in, Ace not in the middle of a waiting job,
// no thrift find left half done) and it has stayed done for WorkDoneSettleSeconds (a served repair's owner may yet call a drink),
// the clock runs to closing in FastForwardSeconds: the window's sun goes down, the sign turns to LAST ORDERS and then CLOSED, the
// day's bell rings, and the day ends as it always did, once the last guests are out of the door. Nothing else speeds up: people
// walk, drink and leave at their own pace (Time.timeScale is untouched); only the clock's hand moves. Should somebody need Ace
// after all while it runs, it stops where it is and goes on at its own pace. Last orders, the walk-ins' and the repairs', are
// where they were (CustomerSpawner). The Day labs read FastForwarded, WorkDoneAt, WorkDoneHour and ClosedAtSeconds.
//
// A lab session runs it only when the lab asks (LabEndWhenDone: the Day labs, DayShapeCheck): the HUD lab and the pause lab stage
// "last orders" and "closing" in an empty café by setting the clock, and must not see it close under them.
//
// CLOSING TIME: THE GUESTS GO HOME (30 Nov 2026; the ledger's hole 13, open since 8 Nov: "the day does not end in the picture.
// At 8 PM guests sit on until the screen goes dark"). The café's guests (PatronBrain) were in none of the above: the work being
// done and the closed café count customers only, so guests sat on, frozen under the evening's phone, until the night cleared the
// shop. Now closing time is CALLED once a day (ClosingCalled): when the clock begins its run to closing, or at 8 PM without one.
// Not when the work is first seen done: the settle is the clock's own test of "is the work really done?", and a done that lasts a
// moment (the last job handed over, then a table's cups picked up inside the settle) must not send the room home for the rest of
// the day. Called at the run, closing time is what the player already sees as closing: the sun going down, the sign turning. It
// stays called until the next morning (StartDay), also when somebody needs Ace again and the run stops: the guests who left do
// not come back. Never on the cart. From that moment:
//   * every guest in the room goes home, each after a small delay of their own, cup in hand: no cup is left on a table and nobody
//     stops at the bins (PatronBrain reads ClosingCalled itself, so a guest made after it, a customer who stays for their drink,
//     goes too);
//   * nobody new is sent or let in: PatronSpawner and CafeArrivals read TakingGuests, the one reading of "the café takes guests";
//   * the evening's phone waits for the room, briefly: closed, with no customer left, the day does not end while a guest is still
//     in the room, but never longer than GuestsOutWithin after the clock closed. A guest still walking then is left as they are
//     (the night clears the shop, as before).
// Nothing else moves: the settle, the run, last orders, customers, Time.timeScale, what a guest pays (at the door, on the way
// in), the save and the recap are as they were. One switch: GuestsGoHome. False is the day's end of 29 Nov exactly.
// ---------------------------------------------------------------------------
public class DayClock : MonoBehaviour
{
    public static DayClock Instance { get; private set; }

    /// <summary>7 Nov 2026 (D4 A): once the work is done the clock runs to closing in this long, real seconds.</summary>
    public const float FastForwardSeconds = 3f;
    /// <summary>...and the work must have stayed done this long first, real seconds (a served owner may yet call a drink).</summary>
    public const float WorkDoneSettleSeconds = 2f;
    /// <summary>In a lab session the day ends when the work ends only when the lab asks (the Day labs set this; reset each session).</summary>
    public static bool LabEndWhenDone;
    /// <summary>14 Nov 2026: what is left of a cart's morning never falls under this (real seconds): it holds rather than close.</summary>
    public const float CartHoldSeconds = 20f;
    // (10 Nov 2026, the spine: and always on the cart, lab or not: a cart's morning is a number of people, CartChapter.Quota.)
    private static bool EndWhenDoneHere => !CafeLab.Active || LabEndWhenDone || Spine.OnCart;

    /// <summary>30 Nov 2026 (closing time, the header): the one switch. True: when closing time is called the guests go home, nobody
    /// new comes in and the evening's phone waits for the room. False: closing time is never called (the day's end of 29 Nov).</summary>
    public static readonly bool GuestsGoHome = true;
    /// <summary>Closed, with no customer left, the evening's phone waits for a guest still in the room at most until this long after
    /// the clock closed, real seconds. (With the run's 3 s before it, a guest has about 8 s to reach the door.)</summary>
    public const float GuestsOutWithin = 5f;

    // When the work was first seen done (Time.time; -1 while it isn't), whether the clock is running to closing, and how fast.
    private float doneSince = -1f;
    private bool fastForwarding;
    private float fastRate;

    /// <summary>The clock is running to closing now, the work done (D4 A).</summary>
    public bool FastForwarding => fastForwarding;
    /// <summary>Today the clock ran to closing because the work was done (it may have stopped again: FastForwardStops).</summary>
    public bool FastForwarded { get; private set; }
    /// <summary>Seconds into the day, and the café's hour, when it began to run to closing (-1 when it didn't).</summary>
    public float WorkDoneAt { get; private set; } = -1f;
    public float WorkDoneHour { get; private set; } = -1f;
    /// <summary>How many times today somebody needed Ace while it ran, so it went on at its own pace from there.</summary>
    public int FastForwardStops { get; private set; }
    /// <summary>Seconds into the day when closing came (the clock at 8 PM: last orders' bell, nobody new), -1 until it does.</summary>
    public float ClosedAtSeconds { get; private set; } = -1f;

    /// <summary>30 Nov 2026: closing time has been called today (the header): the guests in the room go home and nobody new comes in.
    /// From the clock beginning its run to closing, or from 8 PM without one, until the next morning. Never with GuestsGoHome off,
    /// never on the cart.</summary>
    public bool ClosingCalled { get; private set; }
    /// <summary>Seconds into the day when closing time was called (-1 until it is), and how many guests were in the room then.</summary>
    public float ClosingCalledAt { get; private set; } = -1f;
    public int GuestsAtClosingTime { get; private set; }
    /// <summary>The café takes guests: open, and closing time not called. The one reading for whoever sends a guest or lets one in
    /// (PatronSpawner, CafeArrivals). With GuestsGoHome off it is IsOpen.</summary>
    public bool TakingGuests => IsOpen && !ClosingCalled;
    /// <summary>How long the evening's phone waited for the room today, the café closed and no customer left: real seconds, 0 when
    /// the room was already empty (never more than GuestsOutWithin after the clock closed).</summary>
    public float WaitedForGuests { get; private set; }
    // When the clock closed (Time.time; -1 while it hasn't). closedAt below is the deadlock grace's and moves; this one doesn't.
    private float clockClosedAt = -1f;

    // 7 minutes, every day (14 Oct 2026, specs/days-1-3.md §7; was 180 s, "3 min for testing, 7 for ship"). Playtest 5: "i stayed
    // all day on the repair" was three minutes; at 420 s the first repair is about a sixth of Day 1. The scene holds its own
    // value (a new default never reaches it): Fixit Fidget > Days > Days 1 - The day: 420 s (scene) sets it. Several labs read
    // this field by name (reflection): keep the name.
    [SerializeField] private float dayLengthSeconds = 420f;
    [SerializeField] private int startingDay = 1;

    [Header("Cafe opening hours")]
    [Tooltip("The displayed opening time. The day still lasts dayLengthSeconds in real time.")]
    [SerializeField, Range(0f, 23f)] private float openingHour = 9f;
    [Tooltip("Last orders on the cafe clock. Existing customers can still finish their jobs.")]
    [SerializeField, Range(1f, 24f)] private float closingHour = 20f;

    [Tooltip("Deadlock backstop. Only counts once EVERY remaining customer is " +
             "walking out — while anyone is still being served it resets, so " +
             "it can never cut a repair short. Generous on purpose: by the time " +
             "this fires, something is genuinely wrong.")]
    [SerializeField] private float closingGrace = 90f;

    private float closedAt;
    private int closingTill;
    private bool advancingDay;
    // The opening bell waits for the day's first frame (see Update).
    private bool announceOpen;
    // When the clock was stopped (the night walk stops it: NightWalk.QuietTheStreet), or -1.
    private float stoppedAt = -1f;

    public int Day { get; private set; }
    public float TimeRemaining { get; private set; }

    /// <summary>How long a day lasts in real seconds (the scene's value: 420 since 14 Oct). Read-only; checks and reports.</summary>
    public float DayLengthSeconds => dayLengthSeconds;

    public float OpeningHour => Mathf.Clamp(openingHour, 0f, 23f);
    public float ClosingHour => Mathf.Clamp(closingHour, OpeningHour + 1f, 24f);
    /// <summary>Opening is 0; last orders and the recap are 1. Pauses with the existing countdown.</summary>
    public float NormalizedDay => dayLengthSeconds > 0f
        ? Mathf.Clamp01(1f - TimeRemaining / dayLengthSeconds) : 1f;
    public float CurrentHour => Mathf.Lerp(OpeningHour, ClosingHour, NormalizedDay);

    // Wall-clock stamp of this morning's opening, so anything logging an event
    // can say WHEN in the day it happened rather than just that it happened.
    private float dayStartedAt;

    /// <summary>Seconds since the shop opened this morning.</summary>
    public float SecondsIntoDay => Time.time - dayStartedAt;

    // Today's forgiveness, set by CustomerSpawner each morning from the
    // DayDefinition. Lives here rather than on the spawner because it's a
    // property of the DAY, and CustomerBrain shouldn't have to know that days
    // are authored on a spawner.
    //
    // Reset to 1 in StartDay, so a schedule that's removed or runs out can't
    // leave a stale multiplier applied to every customer forever.
    public float PatienceMultiplier { get; set; } = 1f;
    public bool IsOpen { get; private set; }
    public bool DayOver { get; private set; }
    /// <summary>
    /// The day is over and its recap owns the screen. Not while the night after it runs (the Night 1
    /// slice): the day is still over then, but Ace walks the streets.
    /// </summary>
    public bool RecapOwnsInput => DayOver && !(NightWalk.Instance != null && NightWalk.Instance.Active);

    // Stats for the recap.
    //
    // ⚠️ Served counts TRANSACTIONS, not people. RecordServed fires once per
    // thing delivered, so one customer with a repair and a coffee lands twice
    // — which is how a day could report "Arrived 9, Served 11" while three
    // people stormed out.
    //
    // Kept, because "how much work did I get through" is a real number worth
    // having. Renamed in the recap to say what it actually means, and joined
    // by Visitors below, which counts humans.
    public int Served { get; private set; }

    // Distinct people whose visit ended with them getting something. This is
    // the number that belongs next to Lost and Declined, because those count
    // people too and comparing them against a transaction count is nonsense.
    public int Visitors { get; private set; }

    // Passive cafe income. Patrons pay on arrival and never call RecordServed,
    // so their money reached the till while "Earned today" never moved — a
    // recap that under-reported the day by exactly $5 a head.
    public int PatronIncome { get; private set; }

    // Storm-outs ONLY. People who wanted serving and didn't get it.
    public int Lost { get; private set; }

    // You turned them away on purpose. Kept apart from Lost so restraint isn't
    // scored as failure — see the LostReason comment above.
    public int Declined { get; private set; }
    public int Repairs { get; private set; }
    public int Drinks { get; private set; }
    public int Tips { get; private set; }
    public int Earned { get; private set; }

    // Grade tally, so the recap can tell you HOW you did, not just how much.
    public int Perfect { get; private set; }
    public int Good { get; private set; }
    public int Passable { get; private set; }

    public event Action OnDayEnded;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        Instance = null;
        LabEndWhenDone = false;
    }

    private void Awake()
    {
        Instance = this;
        Day = startingDay;
        StartDay();
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    // A clock stopped before its day's first frame (the night walk stops it as the scene loads)
    // never rings that day's opening bell later.
    private void OnDisable()
    {
        announceOpen = false;
        stoppedAt = Time.time;
    }

    // Started again (the night walk is over): the time it stood still isn't part of the day. Without
    // this, a day that a lab's night walk interrupted went on as if the night had been spent open,
    // and the spawner's calm / build / rush ran ahead by the whole night.
    private void OnEnable()
    {
        if (stoppedAt < 0f) return;
        float stopped = Mathf.Max(0f, Time.time - stoppedAt);
        stoppedAt = -1f;
        dayStartedAt += stopped;
        closedAt += stopped;
        if (clockClosedAt >= 0f) clockClosedAt += stopped;
    }

    /// <summary>
    /// 10 Nov 2026 (the spine; CartChapter): the hours on the clock's face and how long a day lasts, for a chapter whose days
    /// aren't the café's (the cart's mornings, 7 AM to noon). A day already running keeps its share of itself.
    /// The café's own are the scene's (9 AM to 8 PM, 420 s) and come back with the scene's reload.
    /// </summary>
    public void SetHours(float opens, float closes, float lengthSeconds)
    {
        float was = dayLengthSeconds;
        openingHour = Mathf.Clamp(opens, 0f, 23f);
        closingHour = Mathf.Clamp(closes, openingHour + 1f, 24f);
        dayLengthSeconds = Mathf.Max(30f, lengthSeconds);
        if (was > 0f && !DayOver)
        {
            float share = Mathf.Clamp01(TimeRemaining / was);
            float gone = (1f - share) * dayLengthSeconds;
            TimeRemaining = share * dayLengthSeconds;
            dayStartedAt = Time.time - gone;
        }
    }

    public void StartDay()
    {
        announceOpen = true;   // the opening bell rings a beat into the day (Update)
        // A new day always begins with an empty shop.
        //
        // Stated as a rule here rather than as cleanup buried in an error path,
        // because it's true for BOTH ways a day can end: normally, or by the
        // closing grace expiring on someone who couldn't reach the door.
        //
        // ForceRemove rather than Destroy — a customer's device is a separate
        // object holding an intake shelf slot, and only ForceRemove gives it
        // back. See the comment on CustomerBrain.ForceRemove.
        ClearCustomers();

        // Patrons too, and they need saying separately.
        //
        // DayClock deliberately does NOT wait for patrons before ending the day
        // — they're atmosphere and would keep a finished day alive forever. But
        // that also means nothing was ever clearing them, and Time.timeScale
        // goes to 0 at the recap, which freezes Time.time and therefore freezes
        // every patron's leave timer mid-count.
        //
        // Result: yesterday's customers woke up in today's cafe, still holding
        // yesterday's seats, with the remainder of yesterday's stay to run.
        // Plain Destroy is right here — a patron owns nothing but its chair,
        // and PatronBrain.OnDestroy releases that.
        ClearPatrons();

        TimeRemaining = dayLengthSeconds;
        dayStartedAt = Time.time;
        IsOpen = true;
        DayOver = false;
        // 7 Nov 2026 (D4 A): the day's end is the day's own.
        doneSince = -1f;
        fastForwarding = false;
        FastForwarded = false;
        WorkDoneAt = WorkDoneHour = ClosedAtSeconds = -1f;
        FastForwardStops = 0;
        // 30 Nov 2026 (closing time): called once a day, and the day's own.
        ClosingCalled = false;
        ClosingCalledAt = -1f;
        GuestsAtClosingTime = 0;
        WaitedForGuests = 0f;
        clockClosedAt = -1f;
        Served = 0;
        Visitors = 0;
        PatronIncome = 0;
        Lost = 0;
        Declined = 0;
        PatienceMultiplier = 1f;
        Repairs = 0;
        Drinks = 0;
        Tips = 0;
        Earned = 0;
        Perfect = 0;
        Good = 0;
        Passable = 0;
        closingTill = 0;
        Time.timeScale = 1f;
    }

    private void Update()
    {
        // The opening bell, a beat into the day rather than inside StartDay: StartDay also runs while the
        // scene loads, before a restored recap closes the day again or the night walk stops this clock,
        // and neither should ring it (claude/sound-plan.md §5).
        //
        // The day intro (12 Oct 2026, Cinematics; Mansoor: "an intro every time the day starts so that it
        // always feels fresh"): where the bell rang, the morning's intro begins instead and rings the bell
        // itself, where its sign beat lands (Full) or under its title (Short). It stops this clock for its
        // length by disabling it (OnDisable / OnEnable above, the night walk's way), so this frame ends
        // here. Off, or in a lab session that didn't ask for it, nothing plays and the bell rings as before.
        if (announceOpen)
        {
            announceOpen = false;
            if (IsOpen && !DayOver)
            {
                if (DayIntro.TryBegin(this)) return;
                // (14 Nov 2026: a cart's bell rings when its parasol opens: CartChapter.OpenUp.)
                if (!Spine.OnCart) Sfx.Play2DLater("day.open", .4f);
            }
        }

        if (DayOver) return;

        // 14 Nov 2026 (the cart across the street; CartChapter.Morning): a cart's morning runs only while the barrow is trading.
        // It stands at opening through the push, and stops when the scout steps up; the day's seconds stand with it.
        if (IsOpen && Spine.OnCart && !CartChapter.ClockRuns)
        {
            dayStartedAt += Time.deltaTime;
            return;
        }

        if (IsOpen)
        {
            float step = Time.deltaTime;
            // 7 Nov 2026 (Round 5, D4 A): the day ends when the work ends (see the header). Settled once the work has stayed done
            // a moment; then the clock's hand alone runs to closing.
            if (fastForwarding)
            {
                if (Downtime.WorkDone) step = Mathf.Max(step, fastRate * Time.deltaTime);
                else StopTheRun();
            }
            else if (EndWhenDoneHere && Time.deltaTime > 0f)
            {
                if (!Downtime.WorkDone) doneSince = -1f;
                else if (doneSince < 0f) doneSince = Time.time;
                else if (Time.time - doneSince >= WorkDoneSettleSeconds)
                {
                    // 14 Nov 2026: on the cart the work being done brings the scout; nothing runs to closing.
                    if (Spine.OnCart) { doneSince = -1f; CartChapter.TheWorkIsDone(); }
                    else BeginTheRun();
                }
            }
            TimeRemaining -= step;
            // 14 Nov 2026: a cart's morning never closes by the clock (a slow first player is never cut off): its last minute holds.
            if (Spine.OnCart && TimeRemaining < CartHoldSeconds) TimeRemaining = CartHoldSeconds;
            if (TimeRemaining <= 0f)
            {
                TimeRemaining = 0f;
                CallClosingTime();   // 30 Nov 2026: 8 PM without a run to it (the work never settled done): closing time is called now
                IsOpen = false;      // last orders — stop accepting new arrivals
                ClosedAtSeconds = SecondsIntoDay;   // 7 Nov 2026 (D4 A): when closing came, for the Day labs
                fastForwarding = false;
                Sfx.Play2D("day.lastorders");
                closedAt = Time.time;
                clockClosedAt = Time.time;
            }
            return;
        }

        // Closed: wait for everyone still inside to finish up.
        CustomerBrain[] remaining = FindObjectsByType<CustomerBrain>(
            FindObjectsInactive.Exclude);

        if (remaining.Length == 0)
        {
            // 30 Nov 2026 (closing time): the evening's phone waits for the room, briefly. A guest still in the room holds the day's
            // end, but never past GuestsOutWithin after the clock closed; whoever is still walking then is left as they are (the
            // night clears the shop). With nobody in the room, or closing time never called, the day ends on this frame, as before.
            if (ClosingCalled && clockClosedAt >= 0f && Time.time - clockClosedAt < GuestsOutWithin && GuestsInTheRoom() > 0)
            {
                WaitedForGuests += Time.deltaTime;
                return;
            }
            EndDay();
            return;
        }

        // THE BUG THIS FIXES: the grace used to count wall-clock time from
        // closing, so it fired on customers who were perfectly fine — just
        // still being served. With a 45s grace and 45-90s repairs, anyone
        // accepted near closing got cut off mid-job and the day ended while
        // the player was working. That's most days, not an edge case.
        //
        // The grace is a deadlock backstop, so it must only measure DEADLOCK.
        // While anyone is still waiting on you, the clock resets and never
        // expires. It only counts down once everyone left is walking out.
        //
        // This can't hang: patience always drains — even mid-conversation it's
        // 0.1x, never zero — so a waiting customer always resolves itself by
        // being served or storming off. And someone who can't reach the door is
        // already handled by CustomerBrain.leaveTimeout.
        foreach (CustomerBrain c in remaining)
        {
            if (c == null || c.IsLeaving) continue;
            closedAt = Time.time;    // real work in progress — hold the door
            return;
        }

        // THE HANG THIS PREVENTS: a customer is only destroyed when they reach
        // the exit. One who can't path there — wedged in furniture, stranded on
        // a NavMesh island after a re-bake — means this count never reaches zero,
        // the recap never appears, and the only way out of the game is to kill it.
        //
        // Never wait forever on a thing that can silently fail.
        if (Time.time - closedAt < closingGrace) return;

        Debug.LogWarning($"[DayClock] Closing grace of {closingGrace}s elapsed with " +
                         $"{remaining.Length} customer(s) still in the shop — they " +
                         $"couldn't reach the exit. Ending the day anyway; they'll be " +
                         $"cleared when the next day starts. If this repeats, check " +
                         $"the NavMesh around the door.");

        // Deliberately NOT removing them here. They're cleared by StartDay, so
        // the recap you're about to read still shows the shop as it actually
        // was — people standing in it included.
        EndDay();
    }

    // 7 Nov 2026 (D4 A): the work is done and has stayed so: the clock runs to closing in FastForwardSeconds from wherever it is
    // (last orders come at most about 70 s before closing, so at most about 23 times its pace).
    private void BeginTheRun()
    {
        fastForwarding = true;
        FastForwarded = true;
        WorkDoneAt = SecondsIntoDay;
        WorkDoneHour = CurrentHour;
        fastRate = Mathf.Max(1f, TimeRemaining / FastForwardSeconds);
        // 30 Nov 2026 (closing time, the header): the run to closing begins, so closing time is called (once a day; a second run
        // after a stop calls nothing new). After the settle, never before it: only work that has stayed done sends the room home.
        CallClosingTime();
        Debug.Log($"[Day {Day}] the day's work is done at {HourWords(CurrentHour)} ({SecondsIntoDay:0} s in): everyone served, nobody on " +
                  $"the way, last orders called. The clock runs to closing in {FastForwardSeconds:0} s.");
    }

    // Somebody needs Ace after all (it shouldn't happen once last orders are called, but a named visit keeps its own rules): the
    // clock goes on at its own pace from where it got to, and the work has to be done again, and settle, before it runs again.
    private void StopTheRun()
    {
        fastForwarding = false;
        doneSince = -1f;
        FastForwardStops++;
        Debug.Log($"[Day {Day}] somebody needs Ace again at {HourWords(CurrentHour)}: the clock goes on at its own pace.");
    }

    // 30 Nov 2026 (closing time, the header): called once a day, when the clock begins its run to closing or at 8 PM without one. Only the
    // flag is set here: each guest reads it and goes (PatronBrain), the spawner and the street read TakingGuests.
    private void CallClosingTime()
    {
        if (!GuestsGoHome || ClosingCalled || Spine.OnCart) return;
        ClosingCalled = true;
        ClosingCalledAt = SecondsIntoDay;
        GuestsAtClosingTime = GuestsInTheRoom();
        Debug.Log($"[Day {Day}] closing time is called at {HourWords(CurrentHour)} ({SecondsIntoDay:0} s in): {GuestsAtClosingTime} guest(s) " +
                  "in the room go home, and nobody new comes in.");
    }

    /// <summary>30 Nov 2026: the café's guests in the room now: through the door (or made at their seat) and not yet out of it again.
    /// One walking to the door still counts; one on the street, either way, doesn't (their brain is off or gone there).</summary>
    public static int GuestsInTheRoom()
    {
        int n = 0;
        foreach (PatronBrain p in FindObjectsByType<PatronBrain>(FindObjectsInactive.Exclude))
            if (p != null && p.isActiveAndEnabled && p.HasComeIn) n++;
        return n;
    }

    /// <summary>A café hour as the window's sill says it: 18.5 is "6:30 PM".</summary>
    public static string HourWords(float hour)
    {
        int minutes = Mathf.RoundToInt(Mathf.Max(0f, hour) * 60f);
        int h = minutes / 60 % 24, m = minutes % 60;
        return $"{(h % 12 == 0 ? 12 : h % 12)}:{m:00} {(h >= 12 ? "PM" : "AM")}";
    }

    private void EndDay()
    {
        if (DayOver) return;
        IsOpen = false;
        DayOver = true;
        TimeRemaining = 0f;
        // 26 Oct 2026 (review fix): the thrift find sells first (once a day; SaveManager's call is then a no-op), so the recap's
        // "Closing till" includes its sale, as the till and the takings do.
        ThriftShelf.SettleAtClosing(Day);
        closingTill = ShopEconomy.Instance != null ? ShopEconomy.Instance.Money : 0;
        Time.timeScale = 0f;
        Sfx.Play2D("day.closed");
        SettleClosingCups();
        // Reviews are posted at closing: count today's into the café's
        // reputation first, so the checkpoint below includes them.
        if (SaveManager.Instance != null) SaveManager.Instance.SettleReputation(Day);
        // Commit before UI/log listeners, so a failing listener cannot prevent
        // the completed day from being checkpointed.
        if (SaveManager.Instance != null) SaveManager.Instance.TrySaveRecap();
        else Debug.LogError("[Save] Day closed without a SaveManager; progress has not been saved.");
        OnDayEnded?.Invoke();
    }

    private void SettleClosingCups()
    {
        // Cups are work for the current day, not checkpoint inventory. Settle
        // them before saving so Continue and loading this recap open alike.
        // Read locks BEFORE cancelling pours: a partly filled cup is still
        // IsEmpty until brewing completes, but it must not receive a refund.
        var cups = new System.Collections.Generic.List<DrinkJob>();
        var slots = new System.Collections.Generic.List<BeverageSlot>();
        foreach (GameObject root in gameObject.scene.GetRootGameObjects())
        {
            cups.AddRange(root.GetComponentsInChildren<DrinkJob>(true));
            slots.AddRange(root.GetComponentsInChildren<BeverageSlot>(true));
        }
        foreach (DrinkJob cup in cups)
        {
            if (cup == null) continue;
            if (cup.IsEmpty && !cup.Locked && ShopInventory.Instance != null)
                ShopInventory.Instance.ReturnCup();
        }
        foreach (BeverageSlot slot in slots)
            if (slot != null) slot.CancelForDayClose();
        foreach (DrinkJob cup in cups)
        {
            if (cup == null) continue;
            // Remove it from the live registry immediately; Destroy waits until
            // the frame ends, and no closed-day cup should count as stock.
            cup.gameObject.SetActive(false);
            if (Application.isPlaying) Destroy(cup.gameObject);
            else DestroyImmediate(cup.gameObject);
        }
    }

    /// <summary>
    /// Empty the shop, as every morning does (see StartDay): also at nightfall (the Night 1 slice),
    /// so the night's café is closed and empty. Stats, save and recap are untouched.
    /// </summary>
    public void ClearTheShop()
    {
        ClearCustomers();
        ClearPatrons();
    }

    private void ClearCustomers()
    {
        CustomerBrain[] leftovers = FindObjectsByType<CustomerBrain>(
            FindObjectsInactive.Exclude);

        foreach (CustomerBrain c in leftovers)
            if (c != null) c.ForceRemove();
    }

    private void ClearPatrons()
    {
        PatronBrain[] stragglers = FindObjectsByType<PatronBrain>(
            FindObjectsInactive.Exclude);

        foreach (PatronBrain p in stragglers)
            if (p != null) Destroy(p.gameObject);
    }

    public void NextDay() => TryNextDay();

    /// <summary>
    /// 7 Nov 2026 (a lab only; the Break-ins labs): a night staged on an open day (NightWalk begun by the lab's pending key, the
    /// day never closed) closes its day quietly before the night ends, so the morning opens the next day as a played night's
    /// morning does (NightCycle.Tomorrow: TryNextDay, the save keeping the night's record: who caught Ace, which night). The
    /// flags only: no recap, no closing sound, no listeners (EndDay is the day's own close). Outside a lab session it does nothing.
    /// </summary>
    public void LabCloseQuietly()
    {
        if (!CafeLab.Active || DayOver) return;
        IsOpen = false;
        DayOver = true;
        TimeRemaining = 0f;
        Debug.Log($"[Day {Day}] closed quietly for a lab's night: the morning opens Day {Day + 1}.");
    }

    public bool TryNextDay()
    {
        if (!DayOver || advancingDay) return false;
        if (SaveManager.Instance == null)
        {
            Debug.LogError("[Save] Cannot continue without a SaveManager.");
            return false;
        }

        advancingDay = true;
        try
        {
            if (!SaveManager.Instance.TrySaveNextDay()) return false;
            Day++;
            StartDay();
            return true;
        }
        finally { advancingDay = false; }
    }

    public RecapSaveData CaptureRecap()
    {
        return new RecapSaveData
        {
            day = Day,
            peopleServed = Visitors,
            customersLost = Lost,
            turnedAway = Declined,
            ordersCompleted = Served,
            repairs = Repairs,
            drinks = Drinks,
            perfect = Perfect,
            good = Good,
            passable = Passable,
            tips = Tips,
            earned = Earned,
            patronIncome = PatronIncome,
            closingTill = closingTill,
            elapsedSeconds = Mathf.Max(0f, SecondsIntoDay)
        };
    }

    public void RestoreRecap(RecapSaveData recap)
    {
        if (recap == null || recap.day != Day)
            throw new ArgumentException("The recap must belong to the loaded day.", nameof(recap));

        Visitors = recap.peopleServed;
        Lost = recap.customersLost;
        Declined = recap.turnedAway;
        Served = recap.ordersCompleted;
        Repairs = recap.repairs;
        Drinks = recap.drinks;
        Perfect = recap.perfect;
        Good = recap.good;
        Passable = recap.passable;
        Tips = recap.tips;
        Earned = recap.earned;
        PatronIncome = recap.patronIncome;
        closingTill = recap.closingTill;
        dayStartedAt = Time.time - Mathf.Max(0f, recap.elapsedSeconds);
        TimeRemaining = 0f;
        IsOpen = false;
        DayOver = true;
        Time.timeScale = 0f;
        // Do NOT fire OnDayEnded: that would rewrite this day's customer log
        // from an empty scene and could replay future day-end rewards.
    }

    // Called by CustomerBrain. A drink is not a repair — counting them
    // together made the recap claim you'd fixed things you hadn't.
    public void RecordServed(int basePay, int tip, bool wasRepair,
                             JobGrade grade = JobGrade.Perfect)
    {
        Served++;
        if (wasRepair)
        {
            Repairs++;
            switch (grade)
            {
                case JobGrade.Perfect:  Perfect++;  break;
                case JobGrade.Good:     Good++;     break;
                case JobGrade.Passable: Passable++; break;
            }
        }
        else Drinks++;

        Tips += tip;
        Earned += basePay + tip;
        Quests.Served(wasRepair);   // 10 Nov 2026 (the spine): on the cart, the quest's own counts (coffees sold, a first repair)
    }

    /// <summary>One human whose visit ended with them having got something.</summary>
    public void RecordVisitorSatisfied() => Visitors++;

    /// <summary>A patron bought a coffee on the way in. No ticket, no demand.</summary>
    public void RecordPatronIncome(int amount)
    {
        PatronIncome += amount;
        Earned += amount;
    }

    // A customer left without being served. The reason decides which column it
    // lands in: a storm-out is a failure, a decline is a decision.
    public void RecordLost(LostReason reason)
    {
        switch (reason)
        {
            case LostReason.Declined:
            case LostReason.OutOfStock:
            case LostReason.ShelfFull:
                Declined++;
                break;

            default:
                Lost++;
                break;
        }
    }

    // Used by the save system on load, before the first day starts.
    public void SetDay(int day)
    {
        Day = Mathf.Max(1, day);
    }

}
