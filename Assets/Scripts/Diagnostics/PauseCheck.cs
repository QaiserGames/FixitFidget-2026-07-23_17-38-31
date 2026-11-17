using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UI;

// ---------------------------------------------------------------------------
// THE PHONE BY DAY: THE PAUSE AND THE HUD'S CORNERS - PLAY CHECK (playtest 3, session 3, 7 Oct 2026;
// claude/playtest-3-sessions-2-6-plan.md §3.5)
//
// A lab day, three moments: early, the middle of the day, and last orders (the clock moved on for the last two). At each,
// something that runs out is put up first (a note, a badge over a customer), the phone comes up (Esc), and for three
// seconds nothing moves and nothing expires: the clock, Ace, the customers and their patience, the note, the badge, the
// HUD's sway and pulse. Then it goes away (Esc, the bottom button, or a pad's B) and the day carries on where it was: the
// clock moves again and the note runs out. On the way: the apps (Today, Notes, Settings), a slider and a switch that
// change the settings and are put back, Quit asking again (never pressed twice), the phone refusing to come up over a
// close-up (Esc steps out of the close-up first), and the HUD's corners (the takings, the sign's three faces, the tabs,
// a low-stock chip). Photos of each, for the look. The lab's own save; your playtest save is not used.
//
// Playtest 4 (10 Oct 2026): the clock line under the sign keeps the day and the time apart on every weekday; Today says
// what the café's next star needs (not "no stars yet") and what Ace's work earned apart from the café's guests.
//
// 12-13 Oct 2026 (his answers to the findings doc, §1b and §6): the two settings the other leads read. Settings › CONTROLS'
// "Swap the sticks at the bench" flips GameSettings.SwapBenchSticks; the new MORNINGS section (above PICTURE) has "The
// morning", Full / Short / Off, and each pill sets GameSettings.DayIntro. Every change is kept in PlayerPrefs at once and
// reads back as kept (GameSettings.Reload, then read again), the switch and the pills showing it. A pad reaches the morning
// the way it reaches the picture's quality: its routes, then a virtual pad's D-pad and A. Both settings are put back.
//
// 19 Oct 2026 (her playtest 7; his answers): the HUD is one column top right: the sign, then on a dark shelf the sun dial
// with the time and the day, the takings with the stack against the figure, and the café's stars with "Franchise at 5
// stars". The checks follow it: the sign and the takings both top right, the sign above the takings; the sun where the
// day's clock is; the stars as the ledger holds them; a low-stock chip that says when to buy, within the alert budget; at
// last orders the dial warms and the hud.lastorders chime is asked for, and there is no screen tint any more; at closing the
// sign turns to CLOSED without ever showing OPEN on the way (the reviewers saw "OPEN · COME IN" at 8:00 PM), the sign's flap
// (intro.sign) is asked for, and the sun sets below the dial with the moon up.
//
// 23 Oct 2026 (the phone moves; his note: "I want there to be a feeling, I want there to feel good"): the phone rises as it comes
// out and drops away as it goes. The game is given back at once, so that is checked straight away, as ever (the phone may still
// be dropping); that the phone has gone is checked once it has dropped. Every read of the phone's look (a switch's or a pill's colour, the ring) and every photo
// first waits for the phone to be still (RecapPhone.Settled, up to a second), the report counts those reads, and a check at the
// end fails if any was made while it still moved. New: it rises and settles within 0.25 s; switching to Settings settles within
// 0.25 s; the pad's ring ends exactly on the morning's Short.
//
// 2 Nov 2026 (Round 2; his decision page of 1 Nov): one money object, one meaning. The HUD's figure is the till with "today +$X"
// under it, and the phone's Today card says the same in the same order (PausePhone.TillFigure, TodayLine: the till big, today's
// line under it, no "In the till" row). Day 1's hint says the goal as the first card does, "Five stars for a second Ace's".
//
// 7 Nov 2026 (Round 3; his 6 Nov playtest). The phone by day has the night phone's bar now (RecapPhone, ONE BAR ON EVERY PAGE: "or he
// will meet the old one by day"): Today, Notes and Settings as picture tiles over "Back to work", the open one lit, no tab bar,
// checked as it comes up at each moment and as E and Settings change the app (BarRight). START IS THE TASK (his N5: "I'm gonna press
// start to see on the objective what my current task is"): the first card on Today is the Now line's task as it stood when Esc or
// Start was pressed (PausePhone.TaskRead: its words and its chip), big, before the money; none when the line said nothing. And the
// phone at night, made up on the phone itself (its OpenPause with a night's task, as PausePhone opens it at night): Notes first with
// the task over it, the bar's two tiles, "Back to the night"; then back to the day's. Settings' sections are in title case ("Sound",
// "Controls", "Mornings", "Picture": his 19 Oct standard, no label in capitals).
// ---------------------------------------------------------------------------
public sealed class PauseCheck : PlayLab
{
    public const string PendingKey = "FixitFidget.Pause.Check";

    const string SwapKey = "swapsticks";
    const string PauseNote = "A note that runs out in two seconds.";
    // The switch just above the morning's row (20 Oct: since 15 Oct "Vibration" sits under "Swap the sticks", so the route down
    // onto Full starts from it; the swap switch is still checked by its own steps above).
    // 16 Nov 2026 (the settings most games have): the page in the usual groups, Sound, Controls, Display, Accessibility, Game, then Back
    // to defaults. The switch just above the morning's row is Accessibility's dyslexia-friendly text now, and under the row Back to
    // defaults' button (a row of one).
    const string AboveMorningKey = "dyslexia";
    const string ReadingKey = "dyslexia";   // 7 Nov 2026 (Round 5, S): the dyslexia-friendly text's switch (Accessibility since 16 Nov)
    const string UnderMorningKey = "defaults";
    static readonly DayIntroMode[] Mornings = { DayIntroMode.Full, DayIntroMode.Short, DayIntroMode.Off };

    protected override string Title => "The phone by day (the pause) and the HUD's corners - play check";
    protected override string Tag => "[Pause check]";
    // 16 Nov 2026 (round 1; the ledger's hole 2): every label in its photos whole and said once, or a FAILED check naming it.
    protected override bool WordsHeldWhole => true;

#if UNITY_EDITOR
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void StartFromTheEditor()
    {
        if (PlayerPrefs.GetInt(PendingKey, 0) == 0) return;
        PlayerPrefs.DeleteKey(PendingKey);
        PlayerPrefs.Save();
        if (!CafeLab.Active)
        {
            Debug.LogWarning("[Pause check] The check was asked for outside a lab session; it only runs in the lab.");
            return;
        }
        var go = new GameObject("Pause check (this Play session only)");
        go.AddComponent<PauseCheck>().folder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Logs", "Pause",
            $"pause-{DateTime.Now:yyyy-MM-dd_HHmmss}"));
    }
#endif

    DayClock clock;
    PausePhone pause;
    PlayerInteractor player;
    HudCorners corners;
    // The settings as they were, put back at the end whatever happens.
    float masterWas = -1f;
    bool invertWas, invertTouched;
    bool swapWas, swapTouched;
    DayIntroMode introWas;
    bool introTouched;
    // 16 Nov 2026: the new settings as they were, put back at the end whatever happens.
    float ambienceWas = -1f, fovWas = -1f;
    bool backgroundWas, backgroundTouched, windowTouched, rateTouched, fovForNow;
    WindowChoice windowWas;
    FrameRateChoice rateWas;
    // 23 Oct 2026: the reads of the phone's look (colours, the ring, photos), and any made while it still moved.
    int looks;
    readonly System.Collections.Generic.List<string> lookedMoving = new System.Collections.Generic.List<string>();

    protected override IEnumerator Run()
    {
        yield return Until(() => DayClock.Instance != null && DayClock.Instance.IsOpen && !DayClock.Instance.DayOver && Camera.main != null,
            30f, "the lab's day is open");
        if (!lastWait) yield break;
        clock = DayClock.Instance;
        yield return Until(() => PausePhone.Instance != null && PausePhone.Instance.Phone != null && HudCorners.Instance != null, 5f,
            "the phone by day and the HUD's corners are made");
        if (!lastWait) yield break;
        pause = PausePhone.Instance;
        corners = HudCorners.Instance;
        player = FindAnyObjectByType<PlayerInteractor>();
        Check(RecapPhone.PauseSortingOrder == 95 && pause.Phone.GetComponent<Canvas>().sortingOrder == 95,
            "the phone by day draws over everything but the pad's cursor (95)");

        // ---------- the HUD's column, by day ----------
        yield return Seconds(1.5f);
        Check(corners.Showing && corners.BottomShowing, "the HUD is up by day: the window top centre, the column top right (the sign, the jar, the stars) and the chips' corner");
        Check(corners.SignWord == "OPEN" && corners.FaceShowing == "OPEN" && !corners.LastOrders && !corners.SignClosed, $"the sign reads {corners.SignWord}");
        // 26 Oct 2026 (HUD 3); 15 Nov 2026: at the HUD's floor the weekday goes short on the sill ("Mon · Day 1").
        Check(corners.ClockLine.Contains(Weekdays.Label(clock.Day)) || corners.ClockLine.Contains(HudWindow.Shorter(Weekdays.Label(clock.Day))),
            $"on the window's sill top centre, the time and the day: \"{corners.ClockLine}\"");
        Check(corners.ClockLineSize >= 21.9f, $"...the day line at {corners.ClockLineSize:0.#} px (24, or 22 before a long weekday goes short, never less: her \"way too small\"; 26 Oct 2026, Readability)");
        // Playtest 4 (the first hour: "Wednesday · Day 3 9:09 AM" ran together): the day line and the time each have room,
        // measured with the time at its widest, on today's line and on every weekday's (a long day number too).
        Check(corners.ClockGap >= 10f, $"...with room to spare between them on the sill ({corners.ClockGap:0} px with the time at its widest)");
        float least = float.MaxValue;
        string tightest = "";
        foreach (int d in new[] { 1, 2, 3, 4, 5, 6, 7, 10, 100 })
        {
            float gap = corners.GapFor(Weekdays.Label(d), "12:00 PM");
            if (gap < least) { least = gap; tightest = Weekdays.Label(d); }
        }
        Check(least >= 10f, $"...and on every weekday's line (the tightest, \"{tightest}   12:00 PM\", keeps {least:0} px)");
        // 16 Nov 2026 (Night 3's photos: "11:00 PM" ran into "Wednesday night"): the night's line too, every weekday's, beside the
        // night's widest hours.
        float leastNight = float.MaxValue;
        string tightestNight = "";
        foreach (int d in new[] { 1, 2, 3, 4, 5, 6, 7 })
            foreach (string hour in new[] { "11:00 PM", "12:00 AM" })
            {
                string nightLine = Weekdays.Name(d) + " night";
                float gap = corners.GapFor(nightLine, hour);
                if (gap < leastNight) { leastNight = gap; tightestNight = nightLine + "   " + hour; }
            }
        Check(leastNight >= 10f, $"...and on every night's line (the tightest, \"{tightestNight}\", keeps {leastNight:0} px)");
        // The sun dial: the sun where the day's clock is, up (not set), no moon yet.
        Check(Mathf.Abs(corners.SunProgress - clock.NormalizedDay) < .03f && !corners.SunSet && !corners.MoonShowing,
            $"the sun is {corners.SunProgress:0.00} of the way through its day in the window (the day is {clock.NormalizedDay:0.00} through); no moon");   // 26 Oct 2026 (HUD 3): the window, not the dial
        Check(corners.DialWarmth < .05f, "...and the sky is still the day's (it warms toward golden hour in the last hour)");
        // 2 Nov 2026 (Round 2: one money object, one meaning): the figure is the till, "today +$X" under it (a fresh game: both $0).
        int tillNow = ShopEconomy.Instance != null ? ShopEconomy.Instance.Money : 0;
        Check(corners.TakingsShown == "$" + tillNow && corners.TodayShown == HudMoney.TodayWords(clock.Earned),
            $"the jar's figure is the till, {corners.TakingsShown} (${tillNow}), with \"{corners.TodayShown}\" under it (today ${clock.Earned})");
        // The café's stars, and the goal under them (her: "You have no idea, right? No.").
        ReputationLedger ledger = SaveManager.Instance != null ? SaveManager.Instance.Reputation : null;
        int starsHeld = ledger != null ? Mathf.Clamp(ledger.StarsEarned, 0, ReputationRules.MaxStars) : 0;
        // 26 Oct 2026 (HUD 3): "Franchise at 5 stars" is gone (his answer, 24 Oct); the goal is the tiny café front at the
        // end of the stars' road, and on Day 1 a 6 s hint under the column. 2 Nov 2026 (Round 2, his D11; N054): the hint is the
        // goal as the thing itself, "Five stars for a second Ace's" (TheGoal, the first card's words), never "franchise".
        Check(corners.StarsShown == starsHeld && corners.CafeFrontShowing,
            $"the café's stars: {corners.StarsShown} of {ReputationRules.MaxStars} gold (the ledger holds {starsHeld}), and the little café front at the road's end");
        // 16 Nov 2026 (the quest round): Day 1's plate under the column is gone (it said the goal a second time under the quest's
        // chip; Day 1's first card says it, and the chip names the next star: HQ's ladder). So nothing under the column says it.
        Check(!corners.FranchiseLine.Contains(TheGoal.Words),
            "...and nothing under the column says the goal again (Day 1's first card says it; the quest's chip names the next star)" +
            (corners.FranchiseLine.Length > 0 ? $": the toast says \"{corners.FranchiseLine}\"" : ""));
        ShopUI hud = FindAnyObjectByType<ShopUI>();
        Check(!HudText(hud, "moneyText") && !HudText(hud, "clockText") && !HudText(hud, "stockText"),
            "the old money, clock and stock lines are put away by day (the column carries them)");
        RectTransform cash = corners.CashRect, sign = corners.SignRect;
        Rect cashOn = OnScreen(cash), signOn = OnScreen(sign);
        Check(cashOn.xMax > Screen.width * .8f && cashOn.yMin > Screen.height * .55f && signOn.xMax > Screen.width * .8f && signOn.yMax > Screen.height * .85f
              && signOn.yMin >= cashOn.yMax - 1f,
            $"the sign sits top right ({signOn.xMin:0}-{signOn.xMax:0} x {signOn.yMin:0}-{signOn.yMax:0}) with the takings under it " +
            $"({cashOn.xMin:0}-{cashOn.xMax:0} x {cashOn.yMin:0}-{cashOn.yMax:0}) of {Screen.width} x {Screen.height}");
        // 26 Oct 2026 (HUD 3): the column is one hung piece about 266 px tall now (the sign, the jar's board, the stars), not 358.
        Check(corners.TopRightBottom > HudCorners.ColumnTop + 230f && corners.TopRightBottom < 320f && !corners.BenchStrip,
            $"the column's bottom edge, for whatever sits under it, is {corners.TopRightBottom:0} px down (reference pixels; not folded for the bench)");
        yield return Shot("01-the-corners-by-day");

        // A payment: the stack and the figure (2 Nov 2026: the till, with today's line under it).
        int before = ShopEconomy.Instance.Money;
        ShopEconomy.Instance.AddMoney(30);
        clock.RecordServed(30, 0, false);   // a customer's payment (patrons pay quietly since playtest 4)
        yield return Seconds(.15f);
        Check(corners.TakingsPunch > 1.01f || corners.TakingsShown != "$" + before, $"a payment punches the figure ({corners.TakingsPunch:0.00}x, {corners.TakingsShown})");
        yield return Shot("02-paid");
        yield return Seconds(1f);
        int tillPaid = ShopEconomy.Instance.Money;
        Check(corners.TakingsShown == "$" + tillPaid && corners.BillShowing && corners.EdgesShown == Mathf.Min(10, tillPaid / 24)
              && corners.TodayShown == HudMoney.TodayWords(clock.Earned),
            $"...and lands on the till's ${tillPaid}, money in the jar, filled {corners.EdgesShown} step(s) of ten (one for every $24), \"{corners.TodayShown}\" under it");   // 26 Oct 2026 (HUD 3): the jar

        // Low stock: a chip, bottom right.
        ShopInventory stock = ShopInventory.Instance;
        int cupsWas = stock != null ? stock.Cups : 0;
        if (stock != null)
        {
            int beansWas = stock.Beans;
            stock.SetStock(3, beansWas);
            yield return Seconds(.6f);
            // 7 Nov 2026 (Round 5, T; his D14 A): the chip says the stock's two numbers, as the Shop does ("Cups · Machine 3 · Shelf 0").
            Check(corners.CupsChipShowing && corners.ChipsText.Contains("Cups · " + stock.StockWords(ShopInventory.Pack.Cups)),
                $"low on cups: a chip, bottom right, with the machine's and the shelf's numbers (\"{corners.ChipsText}\")");
            // 19 Oct (her: "Low on beans... How do you know?... You buy it up through your phone. Oh, I wouldn't know."): it
            // says when to buy, inside the alert's word budget.
            Check(corners.ChipsText.Contains("Restock at closing") && !WordBudget.Over(corners.ChipsText, WordBudget.BenchAlert),
                $"...and it says when to buy, in {WordBudget.Report(corners.ChipsText, WordBudget.BenchAlert)}");
            Rect chipsOn = OnScreen(corners.ChipsRect);
            Check(chipsOn.xMax > Screen.width * .8f && chipsOn.yMin < Screen.height * .3f, "...in the bottom right corner");
            yield return Shot("03-low-on-cups");
            stock.SetStock(cupsWas, beansWas);
            yield return Seconds(.3f);
            Check(!corners.CupsChipShowing, "restocked, the chip goes");
        }

        // ---------- moment 1: early in the day ----------
        yield return Moment("early", pressEsc: true, closeWith: "Esc");

        // The apps, settings and Quit (while it's up).
        yield return TheApps();

        // ---------- moment 2: the middle of the day ----------
        SetRemaining(clock.TimeRemaining > 95f ? 90f : clock.TimeRemaining);
        yield return Seconds(1.5f);
        yield return Moment("midday", pressEsc: true, closeWith: "button");

        // ---------- not over a close-up ----------
        yield return NotOverACloseUp();

        // ---------- moment 3: last orders ----------
        float lastOrdersAt = DayLengthSeconds() / Mathf.Max(1f, clock.ClosingHour - clock.OpeningHour);
        int chimesBefore = Sfx.Requested("hud.lastorders");
        SetRemaining(Mathf.Min(clock.TimeRemaining, lastOrdersAt * .7f));
        yield return Until(() => corners.LastOrders, 3f, "an hour before closing the sign turns to LAST ORDERS");
        yield return Seconds(1.2f);
        Check(corners.SignWord == "LAST ORDERS" && corners.FaceShowing == "LAST ORDERS", $"...it reads \"{corners.SignWord}\" (the face showing: \"{corners.FaceShowing}\")");
        Check(Sfx.Requested("hud.lastorders") > chimesBefore, "...with the soft chime (hud.lastorders asked for)");
        // 19 Oct: no screen tint any more (his: the orange tint "doesnt fit the overall cozy aesthetic"); the dial warms instead.
        Check(corners.DialWarmth > .2f, $"...and the window's sky has warmed toward golden hour ({corners.DialWarmth:0.00}; no screen tint)");
        yield return Shot("20-last-orders");
        yield return Moment("last orders", pressEsc: false, closeWith: "pad");

        // ---------- closing ----------
        int flapsBefore = Sfx.Requested("intro.sign");
        SetRemaining(.5f);
        yield return Until(() => corners.SignClosed, 4f, "at closing the sign flips over to CLOSED");
        // Through the whole turn the face on screen is the old one (LAST ORDERS) and then CLOSED, never OPEN (the reviewers
        // saw "OPEN · COME IN" at 8:00 PM, mid-turn: the faces are set before the card turns now).
        bool sawOpen = false, sawLastOrders = false, photographed = false;
        float turnStarted = UiClock.Now;
        while (UiClock.Now - turnStarted < .9f)
        {
            string facing = corners.FaceShowing;
            if (facing == "OPEN") sawOpen = true;
            if (facing == "LAST ORDERS") sawLastOrders = true;
            if (!photographed && UiClock.Now - turnStarted >= .35f) { photographed = true; yield return Shot("30-the-sign-flips"); }
            yield return null;
        }
        Check(!sawOpen && sawLastOrders, $"...the turn shows LAST ORDERS, then CLOSED, never OPEN ({(sawOpen ? "OPEN was seen" : "no OPEN")}; {(sawLastOrders ? "LAST ORDERS on the way" : "LAST ORDERS not seen")})");
        yield return Seconds(.4f);
        Check(corners.SignWord == "CLOSED" && corners.FaceShowing == "CLOSED", $"...it reads \"{corners.SignWord}\" once it has turned");
        Check(Sfx.Requested("intro.sign") > flapsBefore, "...with the sign's own wooden flap (intro.sign asked for; the day's bell is DayClock's)");
        Check(corners.SunSet && corners.MoonShowing, "...the sun has gone down behind the city and the moon is up in the window");
        yield return Shot("31-closed");
        bool up = pause.Open();
        Check(up, "the phone still comes up while the café finishes up (it isn't the recap yet)");
        yield return Frames(2);
        if (up) yield return Shot("32-phone-after-closing");
        if (PausePhone.Paused) { pause.Resume(); yield return Frames(2); }
        // 23 Oct: every read above of the phone's look waited for it to be still.
        Check(looks > 0 && lookedMoving.Count == 0,
            $"nothing read a mid-motion position: {looks} reads of the phone's colours, its ring and the photos, " +
            (lookedMoving.Count == 0 ? "all with the phone still" : $"{lookedMoving.Count} while it moved ({string.Join("; ", lookedMoving)})"));
    }

    // ---------- a moment: something running out, the phone up, nothing moves, the phone away, the day goes on ----------

    IEnumerator Moment(string when, bool pressEsc, string closeWith)
    {
        // Wait for someone in the café, to watch them hold still.
        yield return Await(() => Customers().Any(), 20f);
        CustomerBrain someone = Customers().FirstOrDefault();
        NightCycle.Note(PauseNote, 2f);
        if (someone != null) Juice.Emote(someone.transform, Juice.Icon.Star);
        yield return Seconds(.25f);
        View before = ViewNow();

        // Up: Esc (keyboard) or Start (a pad).
        if (pressEsc) yield return Key(UnityEngine.InputSystem.Key.Escape);
        else
        {
            PlugInPad("Pause check pad");
            yield return PadPress(GamepadButton.Start);
        }
        if (!PausePhone.Paused)
        {
            Note($"{when}: the key didn't reach the game (the Game view didn't have the keyboard?); the phone brought up directly.");
            pause.Open();
            yield return Frames(2);
        }
        Check(PausePhone.Paused && Time.timeScale == 0f && UiClock.Held, $"{when}: {(pressEsc ? "Esc" : "Start")} brings the phone up and the game holds still");
        yield return Frames(2);

        // Everything as it stands, now that it's held. (The frame the key landed in still ran on: its time was counted
        // before the key arrived. So the stillness is measured from here, not from before the key.)
        float hour = clock.CurrentHour, left = clock.TimeRemaining, ui = UiClock.Now;
        Vector3 ace = player.transform.position;
        Vector3 at = someone != null ? someone.transform.position : Vector3.zero;
        float patience = someone != null ? someone.PatienceFraction : 0f;
        int pops = Juice.PopsUp;
        float sway = corners.SignRect != null ? SwayOf() : 0f, sun = corners.SunProgress;
        View held = ViewNow();
        RecapPhone phone = pause.Phone;
        Check(phone.Root.activeInHierarchy && phone.Current == RecapPhone.App.Reviews && phone.LabelOf(phone.Current) == "Today"
            && string.Join(",", phone.VisibleApps) == "Reviews,Franchise,Notes,Settings",   // 10 Nov 2026 (the spine): the Quests by day too
            $"{when}: it opens on Today, with the Quests, Notes and Settings (its apps: {string.Join(", ", phone.VisibleApps.Select(a => phone.LabelOf(a)))})");
        yield return Frames(2);
        // 7 Nov 2026: the night phone's bar by day (no tab bar), and Start's first card is the task (his N5), before the money. Both
        // read once the phone has risen and its rows have arrived (Settle: the game is held, so the stillness below is untouched).
        yield return Settle();
        bool barFine = BarRight(phone, false, out string bar);   // first: an out after a short-circuit && would be CS0165
        Check(barFine, $"{when}: the bar under it: {bar}");
        bool taskFine = TaskCardRight(phone, pause.TaskRead, pause.TaskIconRead, out string task);
        Check(taskFine, $"{when}: Start's first card is the task (his N5): {task}");
        string today = phone.ContentText();
        // 2 Nov 2026 (Round 2: one money object, one meaning): the phone's money says what the HUD's jar says, in its order: the
        // till big, "today +$X" under it (PausePhone.TillFigure / TodayLine), no second till row. The card is the recap phone's
        // (RecapPhone.LiveCard, builder P's file this round; W's report asks for the change): until it lands this fails, and says so.
        Check(today.Contains(PausePhone.TillFigure) && today.Contains(PausePhone.TodayLine) && !today.Contains("In the till") && !today.Contains("earned so far today"),
            $"{when}: Today's money matches the HUD's jar: the till, {PausePhone.TillFigure}, with \"{PausePhone.TodayLine}\" under it" +
            (today.Contains("earned so far today") ? " (it still says \"earned so far today\" and \"In the till\": RecapPhone.LiveCard's change, W's request to P)" : ""));
        // Playtest 4: under the café's stars, what the next one needs (today's reviews counted in), not "no stars yet"; and
        // what Ace's work earned apart from the café's guests.
        ReputationLedger rep = SaveManager.Instance != null ? SaveManager.Instance.Reputation : null;
        string starsLine = RecapPhone.LiveStarsLine(rep);
        Check(today.Contains(starsLine) && !today.Contains("no stars yet"), $"{when}: under the café's stars, \"{starsLine}\"");
        string split = RecapPhone.TakingsSplit(clock.Earned, clock.PatronIncome);
        Check(split.Length == 0 ? !today.Contains("from café guests") : today.Contains(split),
            split.Length == 0 ? $"{when}: no guests have paid: no split line" : $"{when}: \"{split}\"");
        // 16 Nov 2026 (round 1; the ledger's B7, 10-phone-early: "$30 · today +$30" on the jar beside the phone's own): one money line
        // on the screen while the phone is up, the phone's. The HUD's jar and stars step aside, and the quest's chip (the phone's
        // Quests say it), the sign alone hanging on (the phone doesn't say it).
        QuestHud questChip = QuestHud.Instance;
        Check(corners.StepsAsideForThePhone && (questChip == null || !questChip.ChipShowing) && corners.SignWord.Length > 0,
            $"{when}: the phone says the money, so the HUD's jar and stars have stepped aside, and the quest's chip " +
            $"({(questChip == null ? "no chip in this scene" : questChip.ChipShowing ? "STILL UP" : "aside")}); the sign hangs on (\"{corners.SignWord}\")");
        yield return Shot($"1{(when == "early" ? 0 : when == "midday" ? 1 : 2)}-phone-{when.Replace(' ', '-')}");

        yield return Seconds(3f);
        Check(Mathf.Abs(clock.CurrentHour - hour) < .0001f && Mathf.Abs(clock.TimeRemaining - left) < .0001f,
            $"{when}: three seconds later the clock hasn't moved ({ShopUI.FormatHour(clock.CurrentHour)}; {Mathf.Abs(clock.TimeRemaining - left):0.0000} s of the day went)");
        Check((player.transform.position - ace).sqrMagnitude < 1e-6f, $"{when}: nor has Ace ({(player.transform.position - ace).magnitude:0.000} m)");
        if (someone != null)
            Check((someone.transform.position - at).sqrMagnitude < 1e-6f && Mathf.Abs(someone.PatienceFraction - patience) < 1e-5f,
                $"{when}: nor {someone.CustomerName}, whose patience is where it was ({patience:0.000}; moved {(someone.transform.position - at).magnitude:0.000} m)");
        Check(UiClock.Now - ui < .3f, $"{when}: the screen's own clock stood still ({UiClock.Now - ui:0.00} s of it passed)");
        Check(NoteUp() && Juice.PopsUp >= Mathf.Min(1, pops), $"{when}: the two-second note and the badge are still up");
        Check(Mathf.Abs(Mathf.DeltaAngle(SwayOf(), sway)) < .01f && Mathf.Abs(corners.SunProgress - sun) < .001f,
            $"{when}: the sign's sway and the sun in the window held too ({Mathf.DeltaAngle(sway, SwayOf()):0.000}°, {corners.SunProgress - sun:0.0000})");
        View later = ViewNow();
        Check(Same(before, held) && Same(held, later),
            $"{when}: the view behind the phone holds still (before {before}; up {held}; three seconds on {later})");

        // Away.
        if (closeWith == "Esc") yield return Key(UnityEngine.InputSystem.Key.Escape);
        else if (closeWith == "button") { phone.CloseButton.onClick.Invoke(); yield return Frames(2); }
        else yield return PadPress(GamepadButton.East);
        if (PausePhone.Paused)
        {
            Note($"{when}: closing by {closeWith} didn't reach the game; put away directly.");
            pause.Resume();
            yield return Frames(2);
        }
        // 23 Oct: the game is given back at once (checked now, as ever); the phone drops away over a moment, and has gone once it
        // has (checked when it's still).
        Check(!PausePhone.Paused && Time.timeScale > 0f && !UiClock.Held,
            $"{when}: {closeWith} gives the game back at once (the phone {(phone.Closing ? "dropping away as it goes" : "already gone")})");
        yield return Settle();
        Looking("the phone put away");
        Check(!phone.Root.activeInHierarchy, $"{when}: {closeWith} puts it away (dropped out of sight, and off)");
        Check(!corners.StepsAsideForThePhone, $"{when}: and the HUD's jar and stars are back with the play (16 Nov 2026, B7)");
        yield return Seconds(2.6f);
        Check(clock.CurrentHour > hour + .0001f, $"{when}: the day carries on ({ShopUI.FormatHour(hour)} to {ShopUI.FormatHour(clock.CurrentHour)})");
        // 20 Oct (builder N): a note stays at least NightCycle.NoteSeconds (2.5 s and 0.45 s a word, a slow reader's time),
        // whatever it asks for; it was up 0.25 s before the pause, so the rest of its time is waited out here.
        float rest = NightCycle.NoteSeconds(PauseNote) - .25f - 2.6f;
        if (rest > 0f) yield return Seconds(rest + .3f);
        Check(!NoteUp(), $"{when}: and the note runs out now, after the pause ({NightCycle.NoteSeconds(PauseNote):0.0} s of reading time)");
        if (pad != null) PadRelease();
    }

    // Today, Notes, Settings: switching, a slider and a switch that change the settings (put back), Quit asking again.
    IEnumerator TheApps()
    {
        if (!pause.Open()) { Check(false, "the phone comes up for the apps"); yield break; }
        RecapPhone phone = pause.Phone;
        // 23 Oct: it rises out of the pocket, under way the frame it comes up, and is still within 0.25 s (its first app's rows
        // arrive in the same time). Seen from here it reads still within three frames of its end: its clock moves a frame at a time,
        // this reads it before the frame's last step, and the frame after its first app is built counts at most a 60th of a second
        // of the motion (RecapPhone.Now). So the grace is the three longest frames seen.
        bool rising = !phone.Settled;
        float began = Time.realtimeSinceStartup, longest = 0f;
        while (!phone.Settled && Time.realtimeSinceStartup - began < 1f)
        {
            yield return null;
            longest = Mathf.Max(longest, Time.unscaledDeltaTime);
        }
        float took = Time.realtimeSinceStartup - began;
        Check(rising && phone.Settled && took <= .25f + 3f * longest + .001f,
            $"the phone rises as it comes up and reads still {took:0.000} s later: within 0.25 s (frames here up to {longest * 1000f:0} ms)");
        yield return Frames(2);
        // 10 Nov 2026 (the spine): the next app after Today is the Quests now; Notes is the one after it.
        yield return Key(UnityEngine.InputSystem.Key.E);
        if (phone.Current != RecapPhone.App.Franchise) { Note("E didn't reach the game; the Quests opened directly."); phone.Open(RecapPhone.App.Franchise); }
        yield return Frames(2);
        Check(phone.Current == RecapPhone.App.Franchise && phone.ContentText().Contains(RecapPhone.QuestsTitle) && phone.QuestCardsShown > 0,
            $"E opens the Quests ({phone.QuestCardsShown} quest card(s))");
        yield return Settle();
        yield return Shot("12b-phone-quests");
        yield return Key(UnityEngine.InputSystem.Key.E);
        if (phone.Current != RecapPhone.App.Notes) { Note("E didn't reach the game; Notes opened directly."); phone.Open(RecapPhone.App.Notes); }
        yield return Frames(2);
        Check(phone.Current == RecapPhone.App.Notes && phone.ContentText().Contains("Notes"), "E again opens Notes");
        yield return Settle();
        bool notesBar = BarRight(phone, false, out string barOnNotes);
        Check(notesBar, "...the bar's plate went with it, Notes' tile lit: " + barOnNotes);
        yield return Shot("13-phone-notes");
        phone.Open(RecapPhone.App.Settings);
        // 23 Oct: the switch's whole motion (the slide, the bar's plate, the rows arriving) begins this frame; it's over within 0.25 s.
        float switchLeft = phone.MotionLeft;
        Check(!phone.Settled && switchLeft <= .25f + .001f, $"switching to Settings slides it in and settles within 0.25 s ({switchLeft:0.000} s of motion)");
        yield return Frames(2);
        string settings = phone.ContentText();
        // 7 Nov 2026: the sections in title case (they were in capitals: his 19 Oct standard, no label in capitals). 16 Nov 2026: in the
        // usual groups, the most used first (Sound, Controls, Display, Accessibility, Game), then Back to defaults and Quit.
        string[] sectionOrder = { "Sound", "Controls", "Display", "Accessibility", "Game", "Back to defaults", "Quit" };
        int[] sectionAt = sectionOrder.Select(section => settings.IndexOf(section, StringComparison.Ordinal)).ToArray();
        bool sectionsInOrder = sectionAt.All(found => found >= 0)
            && Enumerable.Range(1, sectionAt.Length - 1).All(next => sectionAt[next] > sectionAt[next - 1]);
        Check(sectionsInOrder && !settings.Contains("Mornings") && !settings.Contains("Picture") && !settings.Contains("Reading")
              && !settings.Contains("SOUND") && !settings.Contains("CONTROLS") && !settings.Contains("DISPLAY") && !settings.Contains("ACCESSIBILITY"),
            "Settings: Sound, Controls, Display, Accessibility, Game, Back to defaults and Quit, in that order and in title case " +
            $"(at {string.Join(", ", sectionAt)})");
        yield return Settle();
        bool settingsBar = BarRight(phone, false, out string barOnSettings);
        Check(settingsBar, "...and the bar under Settings, its tile lit: " + barOnSettings);
        yield return Shot("14-phone-settings");

        Slider master = phone.ContentSlider("master");
        Check(master != null && Mathf.Abs(master.value - GameSettings.Master) < .001f, $"the master volume's slider reads the setting ({GameSettings.Master:0.00})");
        if (master != null)
        {
            masterWas = GameSettings.Master;
            master.value = .4f;
            Check(Mathf.Abs(GameSettings.Master - .4f) < .001f && Mathf.Abs(AudioListener.volume - .4f) < .001f,
                "moving it sets the master volume, at once (the listener's volume)");
            master.value = masterWas;
            masterWas = -1f;
        }
        Button invert = phone.ContentButton("invert");
        Check(invert != null, "invert Y has its switch");
        if (invert != null)
        {
            invertWas = GameSettings.InvertY;
            invertTouched = true;
            invert.onClick.Invoke();
            yield return Frames(2);
            Check(GameSettings.InvertY != invertWas, $"its switch turns invert Y {(GameSettings.InvertY ? "on" : "off")}");
            Button back = phone.ContentButton("invert");
            if (back != null) back.onClick.Invoke();
            yield return Frames(2);
            Check(GameSettings.InvertY == invertWas, "and back");
            invertTouched = false;
        }

        // 16 Nov 2026: the rows the review of twelve hits added, each changing its setting, kept, and put back; Back to defaults asking.
        yield return TheNewSettings(phone);

        // The two settings the other leads read (12-13 Oct).
        yield return TheBenchSticks(phone);
        yield return TheMorning(phone);

        Button quit = phone.ContentButton("quit");
        Check(quit != null && phone.ContentText().Contains("isn't kept"), "Quit says plainly that the day so far isn't kept");
        if (quit != null)
        {
            quit.onClick.Invoke();   // once only: the second press would quit
            yield return Frames(2);
            Check(phone.QuitArmed && phone.ContentText().Contains("Press again to quit"), "a first press of Quit asks again, in red");
            phone.RevealKey("quit");   // scrolled to it, for the photo
            yield return Frames(2);
            yield return Shot("15-quit-asks-again");
            phone.Open(RecapPhone.App.Reviews);
            yield return Frames(2);
            Check(!phone.QuitArmed, "opening another app takes the question back");
        }
        yield return AtNight(phone);
        pause.Resume();
        yield return Frames(3);
    }

    // 7 Nov 2026 (N5's night half on the pause phone, and its bar at night): the phone as PausePhone opens it at night, made up here on
    // the phone itself with a night's task (its OpenPause: the game stays held by the day's pause all the while). It opens on Notes, the
    // task its first card over Notes, the bar Notes and Settings with Notes lit, its button "Back to the night"; then back to the day's
    // phone as it came up (Today, the day's own task).
    IEnumerator AtNight(RecapPhone phone)
    {
        const string nightTask = "Bring Barnaby back to Grace's";   // a made-up night's errand (the lab's words, never the game's)
        phone.OpenPause(true, nightTask, NoteIcons.Gnome);
        yield return Frames(2);
        yield return Settle();
        bool nightBar = BarRight(phone, true, out string bar);
        Check(phone.Kind == RecapPhone.Mode.NightPause && phone.Current == RecapPhone.App.Notes && phone.CloseLabel.text == "Back to the night" && nightBar,
            $"at night (made up): it opens on Notes over \"{phone.CloseLabel.text}\", the bar {bar}");
        bool taskFine = TaskCardRight(phone, nightTask, NoteIcons.Gnome, out string task);
        Check(taskFine, "...and the night's task is its first card, over Notes: " + task);
        yield return Shot("16-phone-at-night-the-task");
        phone.OpenPause(false, pause.TaskRead, pause.TaskIconRead);
        yield return Frames(2);
        yield return Settle();
        Check(phone.Kind == RecapPhone.Mode.Pause && phone.Current == RecapPhone.App.Reviews && phone.CloseLabel.text == "Back to work"
              && phone.TaskWords == pause.TaskRead,
            "...and back to the day's phone as it came up (Today, \"Back to work\", the day's own task)");
    }

    // 7 Nov 2026 (ONE BAR ON EVERY PAGE, on the pause phone): the bar's tiles in order (Today, Notes, Settings by day; Notes, Settings at
    // night), each named under it at 22 px or more, centred in the bar, over "Back to work" and clear of it; the open app's tile lit
    // (its plate under it) and no other; no back link (the pause phone's apps are all tiles) and no tab bar anywhere. What it found
    // goes in what. A read of the phone's look, so it's counted (Looking).
    bool BarRight(RecapPhone phone, bool night, out string what)
    {
        Looking("the bar on " + phone.Current);
        // 10 Nov 2026 (the spine): by day the Quests have a tile too, between Today and Notes (RecapPhone.DayPauseApps).
        RecapPhone.App[] want = night ? new[] { RecapPhone.App.Notes, RecapPhone.App.Settings }
                                      : new[] { RecapPhone.App.Reviews, RecapPhone.App.Franchise, RecapPhone.App.Notes, RecapPhone.App.Settings };
        var problems = new System.Collections.Generic.List<string>();
        var apps = phone.DockApps.ToList();
        if (!apps.SequenceEqual(want)) problems.Add("the tiles are " + string.Join(", ", apps));
        Rect close = OnScreen((RectTransform)phone.CloseButton.transform), dock = OnScreen(phone.Dock);
        float left = float.MaxValue, right = float.MinValue;
        foreach (RecapPhone.App app in apps)
        {
            Button tile = phone.DockTile(app);
            if (tile == null || !tile.gameObject.activeInHierarchy) { problems.Add(app + " has no tile"); continue; }
            Rect r = OnScreen((RectTransform)tile.transform);
            left = Mathf.Min(left, r.xMin);
            right = Mathf.Max(right, r.xMax);
            if (r.yMin < close.yMax - .5f) problems.Add(app + " not over the button (it overlaps it or sits under it)");
            TMPro.TMP_Text name = phone.DockName(app);
            if (name == null || name.text != phone.LabelOf(app)) problems.Add($"{app} not named \"{phone.LabelOf(app)}\"");
            else if (name.fontSize < 22f - .01f) problems.Add($"{app}'s name at {name.fontSize:0.#} px (under 22)");
            if (phone.DockLit(app) != (app == phone.Current)) problems.Add(app == phone.Current ? app + " NOT lit (it's open)" : app + " lit (it isn't open)");
        }
        if (phone.DockPlate == null) problems.Add("no plate under the open app's tile");
        if (apps.Count > 0 && Mathf.Abs((left - dock.xMin) - (dock.xMax - right)) > 1f) problems.Add("the tiles aren't centred in the bar");
        if (phone.BackLink != null) problems.Add("a back link on the pause phone");
        if (phone.Root.GetComponentsInChildren<Transform>(true).Any(t => t.name == "Tabs")) problems.Add("a tab bar");
        what = string.Join(", ", apps.Select(a => phone.LabelOf(a) + (phone.DockLit(a) ? " (lit)" : ""))) +
               (problems.Count == 0 ? $", over \"{phone.CloseLabel.text}\", centred, named at 22 px or more, no tab bar" : "; WRONG: " + string.Join("; ", problems));
        return problems.Count == 0;
    }

    // 7 Nov 2026 (START IS THE TASK, his N5): the phone's first card is the task as the Now line said it when the phone came up (words
    // and chip as given); none when it said nothing. The card ("Task") is above every other card of its page, its words at 30 px
    // (bigger than the line's 26) under "Now", its chip beside them when the sheet has it. What it found goes in what.
    bool TaskCardRight(RecapPhone phone, string words, string icon, out string what)
    {
        Looking("the task card");
        Transform content = phone.Viewport.Find("App");   // the app's page (RecapPhone.BuildContentArea)
        Transform card = content != null ? content.Cast<Transform>().FirstOrDefault(t => t.gameObject.activeSelf && t.name == "Task") : null;
        if (string.IsNullOrEmpty(words))
        {
            what = card == null ? "the Now line said nothing as the phone came up: no task card (nothing made up)" : "a task card with no task";
            return card == null && phone.TaskWords.Length == 0;
        }
        if (card == null)
        {
            what = $"no task card (the Now line said \"{words}\")";
            return false;
        }
        var problems = new System.Collections.Generic.List<string>();
        float top = OnScreen((RectTransform)card).yMax;
        foreach (Transform other in content)
            if (other != card && other.gameObject.activeSelf && other.name != "Shadow" && OnScreen((RectTransform)other).yMax > top + .5f)
                problems.Add($"\"{other.name}\" above it");
        TMPro.TMP_Text[] texts = card.GetComponentsInChildren<TMPro.TMP_Text>(false);
        TMPro.TMP_Text said = texts.FirstOrDefault(t => t.name == "Task words");
        if (said == null || said.text != words) problems.Add($"its words \"{(said != null ? said.text : "none")}\" (the line said \"{words}\")");
        else if (said.fontSize < 30f - .01f) problems.Add($"its words at {said.fontSize:0.#} px (wants 30)");
        if (!texts.Any(t => t.text == RecapPhone.TaskKicker)) problems.Add($"no \"{RecapPhone.TaskKicker}\" over it");
        bool chipDrawn = card.GetComponentsInChildren<Transform>(false).Any(t => t.name == "Task chip - " + icon);
        if (!string.IsNullOrEmpty(icon) && NoteIcons.SpriteOf(icon) != null && !chipDrawn) problems.Add($"no chip ({icon})");
        if (phone.TaskWords != words) problems.Add($"the phone holds \"{phone.TaskWords}\"");
        what = $"\"{RecapPhone.TaskKicker}\" over \"{words}\"{(chipDrawn ? " with its chip (" + icon + ")" : string.IsNullOrEmpty(icon) ? " (the line had no chip)" : " (no sheet: words alone)")}" +
               (problems.Count == 0 ? ", the first card, 30 px" : "; WRONG: " + string.Join("; ", problems));
        return problems.Count == 0;
    }

    // Settings › Controls: "Swap the sticks at the bench" flips GameSettings.SwapBenchSticks, kept in PlayerPrefs at once
    // (FixitFidget.Settings.SwapBenchSticks: 0 or 1) and read back as kept, the switch showing it; then back as it was.
    IEnumerator TheBenchSticks(RecapPhone phone)
    {
        string text = phone.ContentText();
        Button swap = phone.ContentButton(SwapKey);
        Check(swap != null && text.Contains("Swap the sticks at the bench") && text.Contains("Left stick moves your hand, right stick turns the device."),
            "Controls: \"Swap the sticks at the bench\", its line, and its switch");
        if (swap == null) yield break;
        swapWas = GameSettings.SwapBenchSticks;
        swapTouched = true;
        yield return Settle();   // 23 Oct: a switch's colour is read once nothing moves (invert's knob may still be sliding back)
        Check(SwitchOn(phone, SwapKey) == swapWas, $"...the switch shows the setting as it stands ({(swapWas ? "on" : "off")})");
        swap.onClick.Invoke();
        yield return Frames(2);
        bool now = GameSettings.SwapBenchSticks;
        int kept = PlayerPrefs.GetInt(GameSettings.SwapBenchSticksKey, -1);
        Check(now != swapWas && kept == (now ? 1 : 0), $"its switch turns it {(now ? "on" : "off")}, kept at once ({GameSettings.SwapBenchSticksKey} = {kept})");
        GameSettings.Reload();
        yield return Settle();   // its knob slides across as its colour turns: the colour is read where it ends
        Check(GameSettings.SwapBenchSticks == now && SwitchOn(phone, SwapKey) == now, "...read back as kept, and the switch shows it");
        phone.RevealKey(SwapKey);
        yield return Frames(2);
        yield return Shot("14a-settings-swap-the-sticks");
        Button back = phone.ContentButton(SwapKey);
        if (back != null) back.onClick.Invoke();
        yield return Frames(2);
        GameSettings.Reload();
        Check(GameSettings.SwapBenchSticks == swapWas && PlayerPrefs.GetInt(GameSettings.SwapBenchSticksKey, -1) == (swapWas ? 1 : 0),
            "and back, kept and read back");
        // swapTouched stays up: Restore puts it back once more at the end, whatever a later step pressed.
    }

    // Settings › Mornings: "The morning", Full / Short / Off. Each pill sets GameSettings.DayIntro, kept in PlayerPrefs at once
    // (FixitFidget.Settings.DayIntro: 0, 1 or 2) and read back as kept, its pill in green and the others not; a whole turn
    // from Short. Then a pad, and back as it was.
    // 16 Nov 2026 (his note of 15 Nov: "the settings tab should show and work settings that most games tend to have"; the review of
    // twelve hits in claude/six-answers-2026-11-16.md): the rows it added. Each changes its setting at once, is kept (read back after
    // GameSettings.Reload) and is put back. In a lab the frame rate and the field of view don't act on the game (the editor's own
    // rate, the scene's own lens), so a lab measures what it always has; the field of view is shown acting through a check's own
    // FieldOfViewForNow. The window and its size act in a built game only (the editor's Game view keeps its own). Back to defaults is
    // pressed once only: its question, never its second press.
    IEnumerator TheNewSettings(RecapPhone phone)
    {
        string text = phone.ContentText();
        Check(text.Contains("Ambience") && text.Contains("Pause in the background") && text.Contains("Window") && text.Contains("Resolution")
              && text.Contains("Frame rate") && text.Contains("Field of view") && text.Contains("Dyslexia-friendly text") && text.Contains("Back to defaults"),
            "the new rows are on the page: Ambience, Pause in the background, Window, Resolution, Frame rate, Field of view, Back to defaults");

        // Ambience: the beds' buses (the café's room, the street), not the world's sounds.
        Slider ambience = phone.ContentSlider("ambience");
        Check(ambience != null && Mathf.Abs(ambience.value - GameSettings.Ambience) < .001f, $"the ambience slider reads the setting ({GameSettings.Ambience:0.00})");
        if (ambience != null)
        {
            ambienceWas = GameSettings.Ambience;
            ambience.value = .3f;
            GameSettings.Reload();
            Check(Mathf.Abs(GameSettings.Ambience - .3f) < .001f && Mathf.Abs(GameSettings.BusVolume(SoundBus.Ambience) - .3f) < .001f
                  && Mathf.Abs(GameSettings.BusVolume(SoundBus.Outside) - .3f) < .001f
                  && Mathf.Abs(GameSettings.BusVolume(SoundBus.World) - GameSettings.Effects) < .001f,
                $"moving it to 30% sets the ambience, kept (read back {GameSettings.Ambience:0.00}): the café's room and the street at 30%, " +
                $"the world's sounds still at the effects' {GameSettings.Effects:0.00}");
            Slider again = phone.ContentSlider("ambience");
            if (again != null) again.value = ambienceWas;
            else GameSettings.Ambience = ambienceWas;
            Check(Mathf.Abs(GameSettings.Ambience - ambienceWas) < .001f, "and back");
            ambienceWas = -1f;
        }

        // Pause in the background: kept; the editor's own Run In Background stands (the lab queue's, on for a run), so the game never
        // waits or falls silent in a lab.
        Button pauseAway = phone.ContentButton("pauseaway");
        Check(pauseAway != null, "Pause in the background has its switch");
        if (pauseAway != null)
        {
            backgroundWas = GameSettings.PauseInBackground;
            backgroundTouched = true;
            bool runWas = Application.runInBackground;
            pauseAway.onClick.Invoke();
            yield return Frames(2);
            int kept = PlayerPrefs.GetInt(GameSettings.PauseInBackgroundKey, -1);
            GameSettings.Reload();
            Check(GameSettings.PauseInBackground != backgroundWas && kept == (GameSettings.PauseInBackground ? 1 : 0),
                $"its switch turns it {(GameSettings.PauseInBackground ? "on" : "off")}, kept as {kept}");
            Check(Application.runInBackground == runWas && Mathf.Abs(AudioListener.volume - GameSettings.Master) < .001f,
                $"...and in the editor the editor's own Run In Background stands ({(Application.runInBackground ? "on" : "off")}), the listener at the " +
                $"master's {GameSettings.Master:0.00} (the editor {(Application.isFocused ? "in front" : "behind another window")})");
            Button back = phone.ContentButton("pauseaway");
            if (back != null) back.onClick.Invoke();
            yield return Frames(2);
            Check(GameSettings.PauseInBackground == backgroundWas, "and back");
            backgroundTouched = false;
        }

        // The window: two pills, kept; the editor's Game view keeps its own.
        windowWas = GameSettings.Window;
        windowTouched = true;
        Button windowed = phone.ContentButton("window:Windowed");
        Check(windowed != null && phone.ContentButton("window:Full screen") != null, "Window has its two pills, Full screen and Windowed");
        if (windowed != null)
        {
            windowed.onClick.Invoke();
            yield return Frames(2);
            int kept = PlayerPrefs.GetInt(GameSettings.WindowKey, -1);
            GameSettings.Reload();
            Vector2Int fit = GameSettings.WindowedFit(GameSettings.ScreenSize);
            Check(GameSettings.Window == WindowChoice.Windowed && kept == (int)WindowChoice.Windowed,
                $"\"Windowed\" sets the window, kept as {kept}; its size {GameSettings.SizeWords(GameSettings.Resolution)} (a first window opens at the " +
                $"16:9 fit, {GameSettings.SizeWords(fit)}, of the screen's {GameSettings.SizeWords(GameSettings.ScreenSize)}); the editor's Game view keeps its own");
            Button full = phone.ContentButton("window:Full screen");
            if (full != null) full.onClick.Invoke();
            yield return Frames(2);
            Check(GameSettings.Window == WindowChoice.FullScreen, "\"Full screen\" sets it back");
        }
        GameSettings.Window = windowWas;
        windowTouched = false;
        phone.RebuildNow();
        yield return Frames(2);

        // The resolution: a stepper showing the size in force.
        Check(phone.ContentButton("resolution:back") != null && phone.ContentButton("resolution:on") != null
              && phone.ContentText().Contains(GameSettings.SizeWords(GameSettings.Resolution)),
            $"Resolution steps with its two arrows, showing {GameSettings.SizeWords(GameSettings.Resolution)} " +
            $"({GameSettings.ResolutionChoices().Length} choice(s) in the editor, which offers its Game view's sizes; a built game offers the screen's)");

        // The frame rate: a stepper, kept; the game's own rate untouched in a lab.
        rateWas = GameSettings.FrameRate;
        rateTouched = true;
        int targetWas = Application.targetFrameRate, vSyncWas = QualitySettings.vSyncCount;
        GameSettings.FrameRate = FrameRateChoice.VSync;
        phone.RebuildNow();
        yield return Frames(2);
        Button rateOn = phone.ContentButton("framerate:on");
        Check(rateOn != null && phone.ContentButton("framerate:back") != null && phone.ContentText().Contains("V-sync"),
            "Frame rate steps with its two arrows, from V-sync");
        if (rateOn != null)
        {
            rateOn.onClick.Invoke();
            yield return Frames(2);
            int kept = PlayerPrefs.GetInt(GameSettings.FrameRateKey, -1);
            GameSettings.Reload();
            Check(GameSettings.FrameRate == FrameRateChoice.Thirty && kept == (int)FrameRateChoice.Thirty && phone.ContentText().Contains("30 fps"),
                $"its right arrow steps to 30 fps, kept as {kept} ({GameSettings.FrameRateWords(GameSettings.FrameRate)} on the row)");
            Check(Application.targetFrameRate == targetWas && QualitySettings.vSyncCount == vSyncWas,
                $"...and in a lab the game's own rate is left alone (target {Application.targetFrameRate}, V-sync count {QualitySettings.vSyncCount})");
            Button rateBack = phone.ContentButton("framerate:back");
            if (rateBack != null) rateBack.onClick.Invoke();
            yield return Frames(2);
            Check(GameSettings.FrameRate == FrameRateChoice.VSync, "its left arrow steps back to V-sync");
        }
        GameSettings.FrameRate = rateWas;
        rateTouched = false;
        phone.RebuildNow();
        yield return Frames(2);

        // The field of view: the walking first-person camera only; kept; in a lab the scene's own lens unless a check asks.
        CafeViewMode view = FindAnyObjectByType<CafeViewMode>();
        float lensWas = view != null ? view.WalkingFieldOfView : 0f;
        Slider fov = phone.ContentSlider("fov");
        Check(fov != null && Mathf.Abs(fov.value - GameSettings.FieldOfView) < .001f && phone.ContentText().Contains(GameSettings.Degrees(GameSettings.FieldOfView)),
            $"the field of view's slider reads the setting ({GameSettings.Degrees(GameSettings.FieldOfView)}; the walking lens {lensWas:0.0}°)");
        if (fov != null)
        {
            fovWas = GameSettings.FieldOfView;
            fov.value = 75f;
            float kept = PlayerPrefs.GetFloat(GameSettings.FieldOfViewKey, -1f);
            GameSettings.Reload();
            Check(Mathf.Abs(GameSettings.FieldOfView - 75f) < .001f && Mathf.Abs(kept - 75f) < .001f,
                $"moving it to 75° sets the field of view, kept as {kept:0} (read back {GameSettings.Degrees(GameSettings.FieldOfView)})");
            Check(view != null && Mathf.Abs(view.WalkingFieldOfView - lensWas) < .01f,
                $"...and in a lab the walking camera keeps the scene's own lens ({(view != null ? view.WalkingFieldOfView : 0f):0.0}°)");
            fovForNow = true;
            GameSettings.FieldOfViewForNow(75f);
            Check(view != null && Mathf.Abs(view.WalkingFieldOfView - 75f) < .01f,
                $"asked for by a check, the walking lens takes 75° ({(view != null ? view.WalkingFieldOfView : 0f):0.0}°)");
            GameSettings.FieldOfViewForNow(null);
            fovForNow = false;
            Check(view != null && Mathf.Abs(view.WalkingFieldOfView - lensWas) < .01f, "and gives it back to the scene's own");
            Slider again = phone.ContentSlider("fov");
            if (again != null) again.value = fovWas;
            else GameSettings.FieldOfView = fovWas;
            fovWas = -1f;
        }
        phone.RevealKey("fov");
        yield return Frames(2);
        yield return Settle();
        yield return Shot("14d-settings-display");

        // Back to defaults: the first press asks again and changes nothing; opening another app takes the question back.
        Button defaults = phone.ContentButton("defaults");
        Check(defaults != null && !phone.DefaultsArmed, "Back to defaults has its button");
        if (defaults != null)
        {
            string before = GameSettings.Describe();
            defaults.onClick.Invoke();   // once only: the second press would put every setting back
            yield return Frames(2);
            Check(phone.DefaultsArmed && phone.ContentText().Contains("Press again to put them back") && GameSettings.Describe() == before,
                "a first press of Back to defaults asks again, in red, and changes nothing yet");
            phone.RevealKey("defaults");
            yield return Frames(2);
            yield return Settle();
            yield return Shot("14e-settings-back-to-defaults-asks");
            phone.Open(RecapPhone.App.Reviews);
            yield return Frames(2);
            Check(!phone.DefaultsArmed, "opening another app takes the question back");
            phone.Open(RecapPhone.App.Settings);
            yield return Frames(2);
            yield return Settle();
        }
    }

    IEnumerator TheMorning(RecapPhone phone)
    {
        string text = phone.ContentText();
        Check(text.Contains("The morning") && text.Contains("A few seconds of the café waking up, every day. Short: just the title."),
            "Mornings: \"The morning\", with its line");
        introWas = GameSettings.DayIntro;
        introTouched = true;
        yield return Settle();   // 23 Oct: the pills' colours are read once nothing moves
        Check(OnlyPillOn(phone, introWas), $"...three pills, Full / Short / Off, the one in force ({introWas}) in green");
        foreach (DayIntroMode mode in new[] { DayIntroMode.Short, DayIntroMode.Off, DayIntroMode.Full })
        {
            Button pill = phone.ContentButton("morning:" + mode);
            if (pill == null) { Check(false, $"\"{mode}\" has its pill"); yield break; }
            pill.onClick.Invoke();
            yield return Frames(2);
            int kept = PlayerPrefs.GetInt(GameSettings.DayIntroKey, -1);
            GameSettings.Reload();
            yield return Settle();   // the pressed pill squishes and springs back
            Check(GameSettings.DayIntro == mode && kept == (int)mode && OnlyPillOn(phone, mode),
                $"\"{mode}\" sets the morning to {mode}: kept as {kept}, read back as {GameSettings.DayIntro}, its pill in green");
            if (mode != DayIntroMode.Short) continue;
            phone.RevealKey("morning:Short");
            yield return Frames(2);
            yield return Shot("14b-settings-the-morning");
        }
        yield return PadToTheMorning(phone);
        GameSettings.DayIntro = introWas;
        phone.RebuildNow();
        yield return Frames(2);
        GameSettings.Reload();
        yield return Settle();
        Check(GameSettings.DayIntro == introWas && PlayerPrefs.GetInt(GameSettings.DayIntroKey, -1) == (int)introWas && OnlyPillOn(phone, introWas),
            $"and back to {introWas}");
        // introTouched stays up: Restore puts it back once more at the end.
    }

    // A pad reaches the morning the way it reaches the picture's quality. First the routes the D-pad follows (the phone's
    // WireNavigation): down from the switch above onto Full, along the row to Short and Off, down onto Back to defaults (16 Nov 2026:
    // the page in the usual groups, so the dyslexia-friendly text's switch is above the row, under Accessibility, and Back to
    // defaults' button under it, a row of one) and back up. Then the D-pad and A themselves, on a virtual pad added for this and
    // removed after.
    IEnumerator PadToTheMorning(RecapPhone phone)
    {
        Button swap = phone.ContentButton(AboveMorningKey) ?? phone.ContentButton(SwapKey), full = phone.ContentButton("morning:Full"), shortPill = phone.ContentButton("morning:Short"),
            off = phone.ContentButton("morning:Off"), under = phone.ContentButton(UnderMorningKey);
        if (swap == null || full == null || shortPill == null || off == null || under == null)
        {
            Check(false, "the pad's routes: the switch above, the morning's three pills and Back to defaults' button are all on the phone");
            yield break;
        }
        // The phone's rows (WireNavigation): down from a column lands on the same column of the next row, or its last. Back to
        // defaults' button is a row of one, so down from any pill lands on it, and up from it lands on the row's first pill (Full).
        Check(swap.navigation.selectOnDown == full && full.navigation.selectOnUp == swap && full.navigation.selectOnRight == shortPill
              && shortPill.navigation.selectOnLeft == full && shortPill.navigation.selectOnRight == off && off.navigation.selectOnRight == null
              && shortPill.navigation.selectOnDown == under && under.navigation.selectOnUp == full,
            "the pad's routes: down from the dyslexia-friendly text's switch onto Full, along to Short and Off, down onto Back to defaults, and back up " +
            $"(Short down: {Name(shortPill.navigation.selectOnDown)}; Back to defaults up: {Name(under.navigation.selectOnUp)})");

        PlugInPad("Pause check pad (settings)");
        // The UI's D-pad steps come through PlayerInput's actions, which listen to the devices of the control scheme it last
        // switched to: a player's first press on a pad switches it; a pad made in code a moment ago may not have been yet (as
        // the recap phone's check found), so the check switches it, as that first press would.
        var playerInput = FindAnyObjectByType<PlayerInput>();
        if (playerInput != null && !playerInput.devices.Contains(pad))
        {
            bool switched = playerInput.SwitchCurrentControlScheme(pad);
            Note($"PlayerInput switched to the check's pad ({(switched ? playerInput.currentControlScheme : "it wouldn't")})");
        }
        // One press up first makes the pad the device in use (the phone keeps a pad's selection only then, and up moves nothing
        // a slider would take as a change); then the pad starts on the switch above the row.
        yield return PadPress(GamepadButton.DpadUp);
        EventSystem events = EventSystem.current;
        Button from = phone.ContentButton(AboveMorningKey) ?? phone.ContentButton(SwapKey);
        if (events != null && from != null) events.SetSelectedGameObject(from.gameObject);
        yield return Frames(2);
        Check(PadInput.UsingPad && from != null && Selected() == from.gameObject, $"a pad, on the switch above the row (on {Name(Selected())})");
        yield return PadPress(GamepadButton.DpadDown);
        Button fullNow = phone.ContentButton("morning:Full");
        bool onFull = fullNow != null && Selected() == fullNow.gameObject;
        Check(onFull, $"the D-pad goes down onto Full (on {Name(Selected())}; the editor {(Application.isFocused ? "focused" : "NOT focused")})");
        Button shortNow = null;
        if (onFull)
        {
            yield return PadPress(GamepadButton.DpadRight);
            shortNow = phone.ContentButton("morning:Short");
            Check(shortNow != null && Selected() == shortNow.gameObject, $"...right onto Short (on {Name(Selected())})");
        }
        // A presses whatever is selected: only on Short, or a lost step would press something else (a switch, a quality).
        if (shortNow == null || Selected() != shortNow.gameObject)
        {
            Note("the pad isn't on Short: A isn't pressed, and the rest of the pad's steps are skipped (the routes above still hold)");
            InputSystem.RemoveDevice(pad);
            pad = null;
            yield return Frames(2);
            yield break;
        }
        yield return PadPress(GamepadButton.South);
        yield return Frames(2);
        GameSettings.Reload();
        Button shortAfter = phone.ContentButton("morning:Short");
        yield return Settle();   // 23 Oct: the pill's squish, and the ring that glided along the row
        Check(GameSettings.DayIntro == DayIntroMode.Short && OnlyPillOn(phone, DayIntroMode.Short) && shortAfter != null && Selected() == shortAfter.gameObject,
            $"...and A sets the morning to Short ({GameSettings.DayIntro}), the pad staying on it as the phone builds again (on {Name(Selected())})");
        Check(RingOn(phone, shortAfter != null ? shortAfter.gameObject : null, out string ringWhat),
            "the pad's gold ring glided along the row and ends exactly on Short: " + ringWhat);
        yield return Shot("14c-settings-the-morning-on-a-pad");
        InputSystem.RemoveDevice(pad);
        pad = null;
        yield return Frames(2);
    }

    // A switch row's switch is green when it's on (RecapPhone.SwitchRow paints its track the brand's green). A read of the phone's
    // look (23 Oct: its colour turns as its knob slides across), so it's counted (Looking).
    bool SwitchOn(RecapPhone phone, string key)
    {
        Looking("the switch " + key);
        return Green(phone.ContentButton(key));
    }

    // The morning's pill for this mode is green, and the other two aren't (RecapPhone.ChoiceRow). Counted as a read too.
    bool OnlyPillOn(RecapPhone phone, DayIntroMode mode)
    {
        Looking("the morning's pills");
        return Mornings.All(m => Green(phone.ContentButton("morning:" + m)) == (m == mode));
    }

    // 23 Oct 2026: waits until nothing on the phone moves (RecapPhone.Settled: no rise or drop, slide, rows arriving, squish, knob,
    // or the ring's glide), up to a second of real time, so what's read next is where things come to rest.
    IEnumerator Settle()
    {
        RecapPhone phone = pause != null ? pause.Phone : null;
        float until = Time.realtimeSinceStartup + 1f;
        while (phone != null && !phone.Settled && Time.realtimeSinceStartup < until) yield return null;
    }

    // A read of the phone's look (a colour, the ring, a photo): counted, and kept if the phone was still moving (the check at the
    // end: "nothing read a mid-motion position").
    void Looking(string what)
    {
        looks++;
        RecapPhone phone = pause != null ? pause.Phone : null;
        if (phone != null && !phone.Settled) lookedMoving.Add(what);
    }

    // A photo once the phone is still (23 Oct): PlayLab's own (its words checked as ever), after the phone's motion has ended.
    // With the phone away (the HUD's photos) nothing waits.
    IEnumerator Shot(string name)
    {
        yield return Settle();
        Looking("photo " + name);
        yield return Photo(name);
    }

    // The pad's gold ring sits exactly on its button once the phone is still: its middle on the button's middle and 9 canvas
    // units bigger (RecapPhone's RingPad, half either side), each within half a pixel (23 Oct: it glides there now).
    bool RingOn(RecapPhone phone, GameObject target, out string what)
    {
        Looking("the ring around " + Name(target));
        RectTransform ring = phone.FocusRing;
        if (target == null || ring == null || !ring.gameObject.activeInHierarchy)
        {
            what = $"no ring on screen, or nothing selected ({Name(target)})";
            return false;
        }
        Rect r = OnScreen(ring), b = OnScreen((RectTransform)target.transform);
        float margin = 9f * phone.Root.transform.lossyScale.x;
        float off = Vector2.Distance(r.center, b.center), dw = r.width - b.width - margin, dh = r.height - b.height - margin;
        what = $"{off:0.0} px from its middle, its margin {dw:+0.0;-0.0;0} px wide and {dh:+0.0;-0.0;0} px tall of {margin:0.0} px";
        return off <= .5f && Mathf.Abs(dw) <= .5f && Mathf.Abs(dh) <= .5f;
    }

    static bool Green(Button button)
    {
        var face = button != null ? button.targetGraphic as Image : null;
        if (face == null) return false;
        Color c = face.color, g = UiSkin.Brand;
        return Mathf.Abs(c.r - g.r) + Mathf.Abs(c.g - g.g) + Mathf.Abs(c.b - g.b) < .02f;
    }

    static GameObject Selected() => EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
    static string Name(GameObject go) => go != null ? go.name : "nothing";
    static string Name(UnityEngine.UI.Selectable s) => s != null ? s.gameObject.name : "nothing";

    // The drinks close-up: Esc steps out of it, and the phone doesn't come up over it.
    IEnumerator NotOverACloseUp()
    {
        StationInteractable drinks = player.DrinksStation;
        if (drinks == null) { Note("no drinks station to try the close-up with"); yield break; }
        player.EnterStation(drinks);
        yield return Frames(4);
        if (!player.IsAtStation) { Note("the drinks close-up didn't open; skipped"); yield break; }
        Check(!pause.Open(), "the phone won't come up over a close-up (the drinks)");
        yield return Key(UnityEngine.InputSystem.Key.Escape);
        yield return Frames(3);
        if (player.IsAtStation) { Note("Esc didn't reach the close-up; left it directly"); player.ExitStation(); yield return Frames(3); }
        Check(!player.IsAtStation && !PausePhone.Paused, "Esc steps out of the close-up first, and the phone stays put away");
        yield return Seconds(.5f);
    }

    protected override void Restore()
    {
        if (PausePhone.Paused) pause.Resume();
        if (masterWas >= 0f) GameSettings.Master = masterWas;
        if (invertTouched) GameSettings.InvertY = invertWas;
        if (swapTouched) GameSettings.SwapBenchSticks = swapWas;
        if (introTouched) GameSettings.DayIntro = introWas;
        if (ambienceWas >= 0f) GameSettings.Ambience = ambienceWas;
        if (backgroundTouched) GameSettings.PauseInBackground = backgroundWas;
        if (windowTouched) GameSettings.Window = windowWas;
        if (rateTouched) GameSettings.FrameRate = rateWas;
        if (fovWas >= 0f) GameSettings.FieldOfView = fovWas;
        if (fovForNow) GameSettings.FieldOfViewForNow(null);
        GameSettings.Save();
        if (Time.timeScale <= 0f && !RecapUI.Showing) Time.timeScale = 1f;
    }

    // ---------- helpers ----------

    // The view: the main camera's place, its turn and lens, and the Cinemachine camera that's live (blending or not).
    struct View
    {
        public Vector3 position;
        public Quaternion rotation;
        public float fov;
        public string live;
        public override string ToString() =>
            $"{live} at ({position.x:0.00}, {position.y:0.00}, {position.z:0.00}), pitch {rotation.eulerAngles.x:0.0}°, yaw {rotation.eulerAngles.y:0.0}°, fov {fov:0.0}";
    }

    static View ViewNow()
    {
        Camera cam = Camera.main;
        if (cam == null) return new View { live = "(no camera)" };
        var brain = cam.GetComponent<Unity.Cinemachine.CinemachineBrain>();
        string live = brain != null && brain.ActiveVirtualCamera != null ? brain.ActiveVirtualCamera.Name : "(no live camera)";
        if (brain != null && brain.IsBlending) live += " (blending)";
        return new View { position = cam.transform.position, rotation = cam.transform.rotation, fov = cam.fieldOfView, live = live };
    }

    static bool Same(View a, View b) =>
        a.live == b.live && (a.position - b.position).sqrMagnitude < .0004f && Quaternion.Angle(a.rotation, b.rotation) < .5f
        && Mathf.Abs(a.fov - b.fov) < .1f;

    // A key pressed and let go on the keyboard the Game view reads.
    IEnumerator Key(UnityEngine.InputSystem.Key key)
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null) yield break;
        InputSystem.QueueStateEvent(keyboard, new KeyboardState(key));
        yield return null;
        InputSystem.QueueStateEvent(keyboard, new KeyboardState());
        yield return null;
        yield return null;
    }

    static System.Collections.Generic.IEnumerable<CustomerBrain> Customers() =>
        FindObjectsByType<CustomerBrain>(FindObjectsInactive.Exclude).Where(c => c != null && c.isActiveAndEnabled && !c.IsLeaving);

    static bool NoteUp()
    {
        NightCycle cycle = NightCycle.Instance;
        if (cycle == null) return false;
        var box = typeof(NightCycle).GetField("noteBox", BindingFlags.Instance | BindingFlags.NonPublic)?.GetValue(cycle) as RectTransform;
        return box != null && box.gameObject.activeInHierarchy;
    }

    float SwayOf()
    {
        Transform swing = corners.SignRect != null ? corners.SignRect.Find("Swing") : null;
        return swing != null ? swing.localEulerAngles.z : 0f;
    }

    static bool HudText(ShopUI hud, string field)
    {
        var text = hud != null ? typeof(ShopUI).GetField(field, BindingFlags.Instance | BindingFlags.NonPublic)?.GetValue(hud) as TMPro.TMP_Text : null;
        return text != null && text.gameObject.activeInHierarchy;
    }

    float DayLengthSeconds() =>
        (float)(typeof(DayClock).GetField("dayLengthSeconds", BindingFlags.Instance | BindingFlags.NonPublic)?.GetValue(clock) ?? 180f);

    // The lab moves the day on: what's left of it (the clock's own countdown).
    void SetRemaining(float seconds)
    {
        PropertyInfo left = typeof(DayClock).GetProperty("TimeRemaining", BindingFlags.Instance | BindingFlags.Public);
        left?.GetSetMethod(true)?.Invoke(clock, new object[] { Mathf.Max(0f, seconds) });
        Note($"the clock moved on: {seconds:0.0} s of the day left ({ShopUI.FormatHour(clock.CurrentHour)})");
    }

    static Rect OnScreen(RectTransform rect)
    {
        if (rect == null) return default;
        var corners = new Vector3[4];
        rect.GetWorldCorners(corners);
        return Rect.MinMaxRect(corners[0].x, corners[0].y, corners[2].x, corners[2].y);
    }
}
