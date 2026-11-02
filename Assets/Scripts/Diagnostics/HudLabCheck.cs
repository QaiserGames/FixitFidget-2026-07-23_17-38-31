using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEngine;

// ---------------------------------------------------------------------------
// THE HUD AT EVERY HOUR - PLAY CHECK (26 Oct 2026 (HUD 3))
//
// A lab day on the HUD's own save (Day 2, $240 in the till, one star; your playtest save is not used), the autopilot off so
// no real ticket muddles the counts. It photographs his design A as built: the window top centre by day, late afternoon,
// last orders, closing and night (and the placeholder city, Seattle); the rail with 1, 3, 5, 7 and 9 tickets (stand-in
// customers, never a second row, every ticket visible with its icons); a payment with a tip mid-flight, landing and on the
// receipt; a star landing on the café front; the bench strip; first person; and a purchase on the Arrange screen's till (the
// same jar). Every photo's words are measured (ReviewScreen) and the HUD's own are held to the floor: 22 px and 4.5:1, or a
// shadow. Report and photos: Logs/HUD/hud-<time>/. Its last line is "[HUD] All N checks passed." or "[HUD] N of M checks FAILED. <folder>".
//
// 1 Nov 2026 (his playtest: the HUD overlapped itself and the world's words ran under it). Added, each photographed:
//   * the HUD keeps to itself: at 9 AM, with 3 and 9 tickets, in first person, at the bench, at last orders and at closing,
//     the window, the column, the toast and the rail are inside the screen and apart (Kept);
//   * at the bench at LAST ORDERS and at CLOSED, the strip's chip and its time are side by side, the chip's words inside it
//     (it covered the time's first digit: "?:06 PM");
//   * Priya's docket after her phone went back with her latte still owed: "Latte" over "to make", no blank half (35:49);
//   * Grace's receipt, "+$75" and "tip +$49", fits its paper (N080: "tip +$4", its 9 cut off);
//   * a customer's own line by a head near the top, in first person and overhead, is moved inside the screen and clear of the
//     HUD (WorldLinesOnScreen; "You've no ide…" under the window), and a speech plate under the window keeps clear of it;
//   * the till's display reads the open order's price, then the last sale (N075: "locked on four fifty"), its face saved;
//   * every pad label on the icon sheet (L1, R1, Create...) is at least 12 px tall beside 22 px words, drawn by TextMesh Pro
//     itself and measured (N024: "impossible for me to read L1 or R1"), and the sprite asset matches the sheet.
//
// 2 Nov 2026 (Round 2; his decision page of 1 Nov). Changed and added, each photographed:
//   * ONE MONEY OBJECT, ONE MEANING (the jar read $201 at closing and $0 the next morning, F0858 / F1060): the figure is the till at
//     9 AM ($240 in this save), not today's takings, with "today +$X" under it; a payment's bill lands on the till and today's
//     line moves with the figure, never before the bill lands; the column is about 310 px deep with the money's today band;
//   * at the bench the till's figure stays, inside the screen and right of the small jar, today's line folded away (F1447: the
//     strip showed the jar alone);
//   * THE GOAL AS A PICTURE (his D11; N054): a star's toast says "New star! · 4 more for a second Ace's" with the second café's
//     chip first once the sheet carries it, never "franchise"; Day 1's hint (shown here as Day 1 shows it) says the first card's
//     words; both inside the screen and apart from the HUD's other pieces. Fix round 3 (his Mac's first screen broke the hint's
//     "Ace's" onto a line of its own): the hint is one line and a star's toast two (its title and the goal), as TextMesh Pro lays
//     them out (HudCorners.ToastLines).
// ---------------------------------------------------------------------------
public sealed class HudLabCheck : PlayLab
{
    public const string PendingKey = "FixitFidget.Hud.Check";

    protected override string Title => "The HUD at every hour - play check";
    protected override string Tag => "[HUD]";

#if UNITY_EDITOR
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void StartFromTheEditor()
    {
        if (PlayerPrefs.GetInt(PendingKey, 0) == 0) return;
        PlayerPrefs.DeleteKey(PendingKey);
        PlayerPrefs.Save();
        if (!CafeLab.Active)
        {
            Debug.LogWarning("[HUD] The check was asked for outside a lab session; it only runs in the lab.");
            return;
        }
        var go = new GameObject("HUD check (this Play session only)");
        go.AddComponent<HudLabCheck>().folder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Logs", "HUD",
            $"hud-{DateTime.Now:yyyy-MM-dd_HHmmss}"));
    }
#endif

    DayClock clock;
    HudCorners corners;
    TicketRailUI rail;
    PlayerInteractor player;
    CafeViewMode view;
    readonly List<CustomerBrain> standIns = new List<CustomerBrain>();
    GameObject fixture;
    ArrangeUI arrange;
    int wordsMeasured, wordsFailed;
    readonly List<string> wordFailures = new List<string>();
    readonly List<string> rawTagFailures = new List<string>();   // 1 Nov 2026 (N081)

    static readonly (string name, string device, string fault, float patience, bool drink)[] Cast =
    {
        ("Grace", "reunion film camera", "Dirty Lens and Film Path", .9f, false),
        ("Tomas", "Phone", "Cracked Screen", .7f, true),
        ("Officer", "", "", .55f, true),
        ("Priya", "Pocket Watch", "Debris Inside, Won't Tell Time", .4f, false),
        ("Valerie", "Phone", "Battery Won't Hold", .2f, true),
        ("Ravi", "Pocket Watch", "Stuck Crown", .8f, true),
        ("Sam", "Phone", "Dead Speaker", .65f, false),
        ("Nina", "reunion film camera", "Jammed Shutter", .5f, true),
        ("Omar", "Phone", "Water Inside", .3f, false),
    };

    protected override IEnumerator Run()
    {
        yield return Until(() => DayClock.Instance != null && DayClock.Instance.IsOpen && !DayClock.Instance.DayOver && Camera.main != null, 40f, "the lab's day is open");
        if (!lastWait) yield break;
        clock = DayClock.Instance;
        yield return Until(() => HudCorners.Instance != null && HudCorners.Instance.Showing, 20f, "the HUD's corners are made and up");
        if (!lastWait) yield break;
        corners = HudCorners.Instance;
        rail = FindAnyObjectByType<TicketRailUI>();
        player = FindAnyObjectByType<PlayerInteractor>();
        view = player != null ? player.GetComponent<CafeViewMode>() : null;
        yield return Seconds(1f);

        // ---------- 1. the window and the column, by day ----------
        Rect win = OnScreen(corners.WindowRect);
        Check(Mathf.Abs(win.center.x - Screen.width * .5f) < Screen.width * .02f && win.yMax > Screen.height * .9f,
            $"the window sits top centre ({win.xMin:0}-{win.xMax:0} x {win.yMin:0}-{win.yMax:0} of {Screen.width} x {Screen.height})");
        Check(corners.CityShown == HudCity.SanFrancisco, $"its city is {corners.CityShown} (San Francisco: the Golden Gate, the Pyramid, the fog, the Ladies, a cable car)");
        Check(corners.ClockLine.Contains(Weekdays.Label(clock.Day)), $"the time and the day on its sill: \"{corners.ClockLine}\"");
        Check(corners.ClockLineSize >= 21.9f && corners.ClockGap >= 10f, $"...the day at {corners.ClockLineSize:0.#} px, {corners.ClockGap:0} px to spare with the time at its widest");
        Rect cash = OnScreen(corners.CashRect), sign = OnScreen(corners.SignRect);
        Check(cash.xMax > Screen.width * .8f && sign.xMax > Screen.width * .8f && sign.yMin >= cash.yMax - 1f,
            $"the column top right: the sign ({sign.yMin:0}-{sign.yMax:0} up) over the jar's board ({cash.yMin:0}-{cash.yMax:0})");
        Check(corners.SignWord == "OPEN" && corners.FaceShowing == "OPEN", $"the sign reads {corners.SignWord}");
        // 2 Nov 2026 (Round 2: one money object, one meaning): the jar read $201 at closing and $0 the next morning (F0858, F1060).
        // The figure is the till now (this save opens with $240 in it), and "today +$X" sits under it.
        int tillAtNine = ShopEconomy.Instance != null ? ShopEconomy.Instance.Money : 0;
        Check(corners.TakingsShown == "$" + tillAtNine && corners.TodayShown == HudMoney.TodayWords(clock.Earned) && corners.CafeFrontShowing,
            $"the jar's figure is the till, {corners.TakingsShown} (${tillAtNine} in it), with \"{corners.TodayShown}\" under it; the little café front sits at the end of the stars' road ({corners.StarsShown} gold)");
        Check(tillAtNine > clock.Earned || clock.Earned == 0 && tillAtNine == 0,
            $"...this morning's figure isn't today's takings (${clock.Earned}): the till a night left in it stays in it");
        Check(corners.TopRightBottom > HudCorners.ColumnTop + 230f && corners.TopRightBottom < 320f, $"the column's bottom is {corners.TopRightBottom:0} px down (about 310, with the money's today band)");
        Check(DayOneGuideSafe(), "the Now line's widest line stops short of the window (DayOneGuideUI.CompactWidth 740 at 24 in; the window starts 780 in)");
        Kept("9 AM");
        yield return Shot("01-day-9am");

        // ---------- 2. the tickets: 1, 3, 5, 7, 9: one row, every ticket visible, big icons, the ring ----------
        if (rail == null) Check(false, "the ticket rail is in the scene");
        else
        {
            yield return TicketsAt(1, "02-ticket-1", JobTicket.Form.Wide);
            yield return TicketsAt(3, "03-tickets-3", JobTicket.Form.Wide);
            yield return TicketsAt(5, "04-tickets-5", JobTicket.Form.Narrow);
            yield return TicketsAt(7, "05-tickets-7", JobTicket.Form.Narrow);
            yield return TicketsAt(9, "06-tickets-9", JobTicket.Form.Narrow);
            // 1 Nov 2026 (N075): the till rings the open order (its drink's price) while the stand-ins wait on their drinks.
            yield return Till("06b-till-open-order", OpenOrderCents(), "the oldest drink still owed");
            ClearStandIns();
            yield return Seconds(.3f);
            yield return HandedBack();
        }

        // ---------- 3. a payment with a tip: the bill flies from the pay pop, lands, counts; the coin; the receipt ----------
        HudMoney money = corners.Money;
        int before = ShopEconomy.Instance.Money, earnedBefore = clock.Earned;   // 2 Nov 2026: the figure is the till
        Transform payer = player != null ? player.transform : Camera.main.transform;
        ShopEconomy.Instance.AddMoney(15);
        clock.RecordServed(12, 3, false);
        Juice.Money(payer, 12, 3);
        yield return Seconds(.45f + .18f + .22f);
        Check(money.FlightUp, "0.85 s after the pay: the bill is in the air from the pay pop toward the jar");
        // 2 Nov 2026: today's line moves with the figure, as the bill lands, never before it.
        Check(corners.TakingsShown == "$" + before && corners.TodayShown == HudMoney.TodayWords(earnedBefore),
            $"...the figure ({corners.TakingsShown}) and today's line (\"{corners.TodayShown}\") wait for it to land");
        yield return Shot("07-paid-bill-in-flight");
        yield return Seconds(.45f + .66f + .25f - (.45f + .18f + .22f) - .1f);
        Check(corners.TakingsPunch > 1.005f || corners.TakingsShown != "$" + before, $"landed: the figure kicks and counts ({corners.TakingsPunch:0.00}x, {corners.TakingsShown})");
        yield return Shot("08-paid-landed-counting");
        yield return Seconds(.5f);
        Check(money.ReceiptShowing && money.ReceiptText.Contains("+$12"), $"the receipt prints the pay: \"{money.ReceiptText}\"");
        yield return Seconds(.3f);
        Check(money.ReceiptText.Contains("tip +$3"), $"...then the tip's line after the coin has landed: \"{money.ReceiptText}\"");
        yield return Shot("09-tip-on-the-receipt");
        yield return Seconds(1.4f);
        int tillNow = ShopEconomy.Instance.Money;
        Check(corners.TakingsShown == "$" + tillNow && corners.EdgesShown == Mathf.Min(10, tillNow / 24) && corners.TodayShown == HudMoney.TodayWords(clock.Earned),
            $"...and lands on the till's ${tillNow}, the jar filled {corners.EdgesShown} step(s) of ten, \"{corners.TodayShown}\" under it (today ${clock.Earned})");
        yield return Seconds(.6f);
        Check(!money.ReceiptShowing, "the receipt has torn off (about 2.4 s after the pay)");
        // 1 Nov 2026 (N075): no drink owed now, so the till reads the last sale, $12.
        if (!AnyOpenOrder()) yield return Till("09a-till-last-sale", 1200, "the last sale ($12)");
        else Note("someone in the café still waits on a drink: the till's last-sale reading isn't checked here");

        // 1 Nov 2026 (N080, 19:41, Grace's Day 2 hand-back: "+$75 / tip +$4", its 9 under the paper's edge).
        ShopEconomy.Instance.AddMoney(124);
        clock.RecordServed(75, 49, false);
        Juice.Money(payer, 75, 49);
        yield return Seconds(.45f + 1.25f);
        Check(money.ReceiptShowing && money.ReceiptText.Contains("+$75") && money.ReceiptText.Contains("tip +$49") && money.ReceiptFits,
            $"Grace's receipt: \"{money.ReceiptText}\", every digit on the paper ({money.ReceiptWidth:0} px wide)");
        yield return Shot("09b-receipt-tip-49");
        yield return Seconds(1.6f);

        // ---------- 4. a star lands: the drop, the glint down the road, the café front jumps and lights ----------
        if (corners.StarsShown > 0)
        {
            corners.LabStarLands();
            yield return Seconds(.95f);
            // 2 Nov 2026 (Round 2, his D11 "the goal as a picture"; N054): the toast says the goal as the thing itself, a second
            // Ace's, with its chip first once the sheet carries it, and the stars still to go (ReputationRules.MaxStars less the
            // ledger's); never "franchise".
            int left = ReputationRules.MaxStars - corners.StarsShown;
            string want = TheGoal.StarTitle(left) + " · " + TheGoal.StarsToGo(left);
            bool chipped = NoteIcons.Tag(TheGoal.Chip).Length == 0 || corners.GoalChipShowing;
            Check(corners.FranchiseLine == want && !corners.FranchiseLine.ToLowerInvariant().Contains("franchise") && chipped,
                $"a star lands: the toast says \"{corners.FranchiseLine}\" (wanted \"{want}\"; " +
                (NoteIcons.Tag(TheGoal.Chip).Length > 0 ? $"the second café's chip {(corners.GoalChipShowing ? "first" : "MISSING")})" : $"no {TheGoal.Chip} on the sheet yet: words alone)"));
            // Fix round 3 (2 Nov 2026; his Mac's first screen broke the hint's "Ace's" onto a line of its own): two lines, as
            // TextMesh Pro lays them out, the title and the goal, the goal's line never broken.
            Check(corners.ToastLines == 2,
                $"...on two lines, its title and the goal whole on one ({corners.ToastLines} line(s) in a {corners.ToastBoxWidth:0} px box)");
            Kept("a star's toast");
            yield return Shot("10-star-lands");
            yield return Seconds(1.2f);
        }
        else Note("the lab save has no star: the landing isn't photographed");

        // 2 Nov 2026 (Round 2): Day 1's goal hint (this save is a Day 2, so the lab shows it as Day 1 does): the same words and chip
        // as Day 1's first card, under the column, inside the screen and apart from the HUD's other pieces.
        corners.LabGoalHint();
        yield return Seconds(.45f);
        Check(corners.FranchiseLine == TheGoal.Words && !corners.FranchiseLine.ToLowerInvariant().Contains("franchise")
              && (NoteIcons.Tag(TheGoal.Chip).Length == 0 || corners.GoalChipShowing)
              && Plain(DayOneGuideUI.FirstCard("Grace", true)) == TheGoal.Words + ".",
            $"Day 1's hint says the goal in the first card's words: \"{corners.FranchiseLine}\"" +
            (NoteIcons.Tag(TheGoal.Chip).Length > 0 ? ", the second café's chip first" : $" (no {TheGoal.Chip} on the sheet yet: words alone)"));
        // Fix round 3 (2 Nov 2026; his Mac's first screen, day1-guide-01: "[chip] Five stars for a second" / "Ace's"): one line, as
        // TextMesh Pro lays it out, as the first card says it.
        Check(corners.ToastLines == 1,
            $"...on one line, as the first card says it ({corners.ToastLines} line(s) in a {corners.ToastBoxWidth:0} px box)");
        Kept("Day 1's goal hint");
        yield return Shot("10b-day-1-goal-hint");
        yield return Seconds(6.2f);

        // ---------- 5. first person, and the bench strip ----------
        if (view != null && view.SetFirstPerson(true))
        {
            yield return Seconds(.7f);
            Check(corners.Showing, "the same HUD in first person");
            Kept("first person");
            yield return Shot("11-first-person");
            // 1 Nov 2026: words over the world near the top keep inside the screen and clear of the HUD (first person, as he saw it).
            yield return WorldLineNearTheTop("19-first-person-customer-line-kept", true);
            yield return PlateUnderTheWindow("20-first-person-plate-under-the-window");
            view.SetFirstPerson(false);
            yield return Seconds(.5f);
            yield return WorldLineNearTheTop("19b-overhead-customer-line-kept", false);
        }
        else Note("first person could not be entered here (no camera or a close-up up): not photographed");
        corners.LabFold(true);
        yield return Seconds(.45f);
        Check(corners.BenchStrip && corners.TopRightBottom < 120f, $"folded for the bench: the strip ends {corners.TopRightBottom:0} px down (110)");
        // 2 Nov 2026 (F1447: the strip showed the small jar alone: the figure faded with the board, its box past the screen's edge):
        // the till's figure stays at the bench, inside the screen, right of the small jar; today's line folds away with the board.
        Rect stripFigure = money.FigureOnScreen, smallJar = HudCorners.ScreenRectOf(money.JarRect);
        Check(money.FigureShowing && stripFigure.width > 0f && stripFigure.xMin >= smallJar.xMax - 2f && stripFigure.xMax <= Screen.width - 1f
              && stripFigure.yMin >= 0f && stripFigure.yMax <= Screen.height && corners.TodayShown.Length == 0
              && corners.TakingsShown == "$" + ShopEconomy.Instance.Money,
            $"at the bench the till's figure stays, {corners.TakingsShown}, inside the screen right of the small jar (words {Box(stripFigure)}, jar {Box(smallJar)}); today's line folds away");
        Kept("the bench strip");
        yield return Shot("12-bench-strip");
        corners.LabFold(false);
        yield return Seconds(.4f);

        // ---------- 5b. 1 Nov 2026 (N024): every pad label on the sheet, drawn by TextMesh Pro, at least 12 px tall ----------
        yield return ButtonLabels("21-button-labels");

        // ---------- 6. the hours: late afternoon (a rush), last orders, closing, night; the placeholder city ----------
        yield return StandIns(5);
        corners.LabPreview(16.42f, false);
        yield return Seconds(.4f);
        yield return Shot("13-late-afternoon-rush");
        corners.LabPreview(float.NaN, false);
        ClearStandIns();
        float lastOrdersAt = DayLengthSeconds() / Mathf.Max(1f, clock.ClosingHour - clock.OpeningHour);
        SetRemaining(Mathf.Min(clock.TimeRemaining, lastOrdersAt * .7f));
        yield return Until(() => corners.LastOrders, 3f, "an hour before closing the sign turns to LAST ORDERS");
        yield return Seconds(1.2f);
        Check(corners.DialWarmth > .2f, $"...and the window's sky has warmed toward golden hour ({corners.DialWarmth:0.00})");
        Kept("last orders");
        yield return Shot("14-last-orders");
        yield return StripAtTheBench("14b-bench-strip-last-orders", "LAST ORDERS");
        SetRemaining(.5f);
        yield return Until(() => corners.SignClosed, 4f, "at closing the sign flips over to CLOSED");
        yield return Seconds(1.1f);
        Check(corners.SunSet && corners.MoonShowing, "...the sun has gone down behind the city and the moon is up");
        Kept("closing");
        yield return Shot("15-closing");
        yield return StripAtTheBench("15b-bench-strip-closed", "CLOSED");
        corners.LabPreview(23.08f, true);
        yield return Seconds(.4f);
        Check(corners.ShowsNight && corners.ClockLine.Contains("night") && corners.ClockLine.Contains("11:04"), $"by night only the window, top centre: \"{corners.ClockLine}\"");
        yield return Shot("16-night");
        corners.LabCity(HudCity.Seattle);
        corners.LabPreview(18.5f, false);
        yield return Seconds(.4f);
        Check(corners.CityShown == HudCity.Seattle, $"the city layer swaps: {corners.CityShown} (the placeholder next city)");
        yield return Shot("17-seattle-placeholder");
        corners.LabCity(HudCity.SanFrancisco);
        corners.LabPreview(float.NaN, false);
        yield return Seconds(.3f);

        // ---------- 7. the Arrange screen's till: the same jar; a purchase leaves it ----------
        arrange = ArrangeUI.Create();
        arrange.Open();
        arrange.Till(200, 10);
        yield return Seconds(.4f);
        Check(arrange.MoneyShown == 200 && arrange.Jar != null, $"the Arrange screen's till is the jar: ${arrange.MoneyShown}");
        arrange.Puff(new Vector2(Screen.width * .5f, Screen.height * .45f));
        arrange.Till(120, 12);
        yield return Seconds(.36f);
        Check(arrange.Jar.FlightUp || arrange.Jar.DigitsColour != UiSkin.Paper, "a purchase: the bill leaves the jar for the piece and the figure counts down in plum");
        yield return Shot("18-arrange-spend");
        yield return Seconds(.5f);
        Check(arrange.Jar.ReceiptText.Contains("-$80"), $"...the receipt prints the spend: \"{arrange.Jar.ReceiptText}\"");
        yield return Seconds(.6f);
        Check(arrange.MoneyShown == 120, $"...and the till lands on $120 ({arrange.MoneyShown})");
        arrange.Close();

        // ---------- 8. the words in every photo ----------
        Check(wordsMeasured > 0 && wordsFailed == 0,
            $"every HUD word in every photo is at least 22 px and 4.5:1 or shadowed: {wordsMeasured} measured, {wordsFailed} under" +
            (wordFailures.Count > 0 ? " (" + string.Join("; ", wordFailures.Take(6)) + ")" : ""));
        // 1 Nov 2026 (N081: `<sprite name="drink_latte">` on Grace's plate): no text in any photo draws a tag as its letters.
        Check(rawTagFailures.Count == 0, "no text in any photo draws a rich-text tag as letters" +
            (rawTagFailures.Count > 0 ? " (" + string.Join("; ", rawTagFailures.Take(6)) + ")" : ""));
    }

    protected override void Restore()
    {
        ClearStandIns();
        if (corners != null) { corners.LabPreview(float.NaN, false); corners.LabFold(false); corners.LabCity(HudCity.SanFrancisco); }
        if (arrange != null) { arrange.Close(); Destroy(arrange.gameObject); }
    }

    // ---------- the tickets ----------

    IEnumerator TicketsAt(int count, string photo, JobTicket.Form form)
    {
        yield return StandIns(count);
        yield return Seconds(.55f);
        // 1 Nov 2026 (9 tickets: "9 with icons, 7 in the row"): read straight after a long frame (that step took 1.5 s, the others
        // 0.6), the two dockets just added were still dropping onto the row (TicketRailUI.Arrive, 0.32 s on the frame's start
        // time) as the stalled frame had placed them: this wait on the real clock had run out inside that one frame. One row is
        // what is checked, not the drop's last frame, so the rail is read once it has settled; a ticket still off the row after
        // that is a ticket out of the row. (No ticket folds to a spine: he turned the spines down on 26 Oct, his answer h2,
        // "everyones ticket to be visibly seen"; from eight the dockets overlap, all open.)
        float settleBy = Time.realtimeSinceStartup + 2f;
        do { yield return null; } while (!rail.Settled && Time.realtimeSinceStartup < settleBy);
        float railEnd = TicketRailUI.RailEnd(1920f);
        Check(rail.Count == count && rail.FormNow == form && rail.RightEdge <= railEnd + .5f,
            $"{count} ticket(s): one row of {rail.FormNow} dockets ending {railEnd - rail.RightEdge:0} px short of the window ({rail.Count} on the rail)");
        int withIcons = 0, inRow = 0;
        var offRow = new List<string>();
        foreach (JobTicket t in rail.Tickets)
        {
            if (t == null) continue;
            if (t.Items.Contains("item_") || t.Items.Contains("drink_")) withIcons++;
            var r = (RectTransform)t.transform;
            if (Mathf.Abs(r.anchoredPosition.y) < 1f) inRow++;
            else offRow.Add($"{(t.Target != null ? t.Target.CustomerName : "?")} {r.anchoredPosition.y:+0;-0} px");
        }
        Check(withIcons == count && inRow == count, $"...every ticket is in the one row and shows its items as icons ({withIcons} with icons, {inRow} in the row" +
            (offRow.Count > 0 ? $"; off it: {string.Join(", ", offRow)}{(rail.Settled ? "" : ", the rail still moving after 2 s")}" : "") + ")");
        JobTicket urgent = rail.Tickets.FirstOrDefault(t => t != null && t.Target != null && t.Target.PatienceFraction < .5f);
        if (urgent != null) Check(urgent.ClockShowing && urgent.RingFill < .5f, $"...{urgent.Target.CustomerName}'s ring is {urgent.RingFill:P0} and the clock icon is up (losing patience)");
        if (count == 3 || count == 9) Kept($"{count} tickets");
        yield return Shot(photo);
    }

    // ---------- 1 Nov 2026: the HUD keeps to itself, and the words over the world keep clear of it ----------

    // The HUD's pieces across the top (the window, the column, the toast, the rail): each inside the screen, no two over each other.
    void Kept(string when)
    {
        if (!corners.Showing) { Note($"{when}: the HUD is down (the day is over), so its pieces aren't checked"); return; }
        var pieces = new List<Rect>();
        HudCorners.TopPieces(pieces);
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
            $"{when}: the HUD's {pieces.Count} pieces across the top are inside the screen and apart" +
            (outside.Count > 0 ? "; outside: " + string.Join(", ", outside.Select(Box)) : "") + (over.Count > 0 ? "; over each other: " + string.Join("; ", over) : ""));
    }

    // Folded for the bench at LAST ORDERS or CLOSED: the chip in the small window's place, its words inside it, the time beside it.
    IEnumerator StripAtTheBench(string photo, string word)
    {
        if (!corners.Showing) { Note($"the bench strip at {word}: the HUD is down (the day is over), not checked"); yield break; }
        corners.LabFold(true);
        yield return Seconds(.6f);
        Rect chip = corners.StripChipOnScreen, time = corners.StripTimeOnScreen;
        bool apart = chip.width > 0f && time.width > 0f && (chip.xMax <= time.xMin + .5f || chip.yMin >= time.yMax - .5f || chip.yMax <= time.yMin + .5f);
        Check(corners.BenchChipText == word && apart && corners.StripChipWordsInside,
            $"at the bench, {word}: the chip ({Box(chip)}) beside the time ({Box(time)}), its words inside it (\"{corners.BenchChipText}\")");
        Kept($"the bench strip at {word}");
        yield return Shot(photo);
        corners.LabFold(false);
        yield return Seconds(.4f);
    }

    // Priya at 35:49: her phone went back, her latte is still owed. The wide docket says so in words, nothing blank under the cup.
    IEnumerator HandedBack()
    {
        DrinkDefinition latte = Resources.FindObjectsOfTypeAll<DrinkDefinition>().FirstOrDefault(d => d != null && (d.drinkName ?? "").ToLowerInvariant().Contains("latte"));
        if (latte == null) { Note("no latte among the loaded drinks: the hand-back docket isn't checked"); yield break; }
        if (fixture == null) { fixture = new GameObject("HUD check stand-ins"); fixture.SetActive(false); }
        var go = new GameObject("Stand-in Priya (handed back)");
        go.transform.SetParent(fixture.transform, false);
        var brain = go.AddComponent<CustomerBrain>();
        var identity = go.AddComponent<CustomerIdentity>();
        identity.SetupWalkIn(null, "Priya");
        Set(brain, "identity", identity);
        Set(brain, "state", CustomerBrain.State.Waiting);
        Set(brain, "serviceMax", 100f);
        Set(brain, "patienceLeft", 80f);
        Set(brain, "record", new Job { kind = JobKind.Repair, deviceName = "Phone", faultDescription = "Gunked Up, Won't Charge" });
        // No active job: the repair has been handed back. The latte she asked for is still to come.
        Set(brain, "drinkOrdered", true);
        Set(brain, "drinkWish", latte);
        SetProperty(brain, "JobColor", new Color(.85f, .55f, .7f));
        standIns.Add(brain);
        JobTicket ticket = rail.LabStandIn(brain);
        yield return Seconds(.6f);
        string words = ticket != null ? ticket.Words : "";
        Check(ticket != null && ticket.Shape == JobTicket.Form.Wide && words == latte.drinkName + "\nto make" && ticket.Items.Contains("drink_"),
            $"Priya's docket after the hand-back, her latte owed: \"{words.Replace("\n", " / ")}\" under the cup ({(ticket != null ? ticket.Items : "")}), no blank half");
        yield return Shot("06c-docket-after-the-hand-back");
        ClearStandIns();
        yield return Seconds(.3f);
    }

    // The till's display (TillDisplay): what it reads, against what this check expects; its face saved beside the photos.
    IEnumerator Till(string name, int cents, string what)
    {
        yield return Seconds(.35f);   // it looks every 0.2 s
        TillDisplay till = TillDisplay.Main;
        if (till == null) { Check(false, "the till's display is driven (TillDisplay found the till's CF_TillScreen material)"); yield break; }
        string want = TillDisplay.Words(cents);
        Check(till.Reading == want, $"the till reads {till.Reading}: {what} ({want}), not a fixed 4.50");
        try
        {
            if (till.Picture != null) File.WriteAllBytes(Path.Combine(folder, name + ".png"), till.Picture.EncodeToPNG());
        }
        catch (Exception e) { Note($"the till's face could not be saved ({e.Message})"); }
    }

    // The oldest drink still owed (the order the machine serves first), in cents; else 0. The till's own rule, worked out here.
    static int OpenOrderCents()
    {
        CustomerBrain oldest = null;
        foreach (CustomerBrain b in TicketRailUI.InService)
            if (b != null && b.HasDrinkOrder && b.WantedDrink != null && (oldest == null || b.DrinkOrderedAt < oldest.DrinkOrderedAt)) oldest = b;
        return oldest != null ? oldest.WantedDrink.price * 100 : 0;
    }

    static bool AnyOpenOrder() => TicketRailUI.InService.Any(b => b != null && b.HasDrinkOrder && b.WantedDrink != null);

    // A customer's own line (world text, as their speech bubble is) by a head near the top of the view: it must come out inside
    // the screen and clear of the HUD, flat (Observer B: "You've no ide…" half off the top under the window, 35:05).
    IEnumerator WorldLineNearTheTop(string photo, bool firstPerson)
    {
        Camera cam = Camera.main;
        if (cam == null || WorldLinesOnScreen.Instance == null) { Check(false, "the keeper of the world's lines is up (HudCorners makes it)"); yield break; }
        var go = new GameObject("SpeechBubble (HUD check stand-in)");
        var line = go.AddComponent<TMPro.TextMeshPro>();
        line.text = "You've no idea what this means.";
        line.fontSize = 5f;
        line.color = new Color(.72f, .6f, .85f);
        line.alignment = TMPro.TextAlignmentOptions.Center;
        line.textWrappingMode = TMPro.TextWrappingModes.NoWrap;
        line.rectTransform.sizeDelta = new Vector2(60f, 6f);
        go.transform.localScale = Vector3.one * .15f;
        // Where the line over a customer's head sits when they stand close: its middle a little above the top edge of the view.
        float depth = firstPerson ? 2.2f : 14f;
        float up = cam.orthographic ? cam.orthographicSize : depth * Mathf.Tan(cam.fieldOfView * .5f * Mathf.Deg2Rad);
        go.transform.position = cam.transform.position + cam.transform.forward * depth + cam.transform.up * (up * 1.02f);
        go.transform.rotation = Quaternion.LookRotation(go.transform.position - cam.transform.position);
        WorldLinesOnScreen.Track(line);
        yield return Frames(3);
        // Read where the frame draws it: the keeper moves the line just before the draw and puts it back before the next Update.
        yield return new WaitForEndOfFrame();
        Rect words = WorldLinesOnScreen.WordsOnScreen(line);
        var pieces = new List<Rect>();
        HudCorners.TopPieces(pieces);
        bool inside = words.width > 0f && words.yMax <= Screen.height + .5f && words.yMin >= -.5f;
        string under = string.Join(", ", pieces.Where(p => p.Overlaps(words)).Select(Box));
        float flat = Vector3.Angle(go.transform.forward, cam.transform.forward);
        Check(inside && under.Length == 0 && flat < .5f && WorldLinesOnScreen.Slid(line) > 0f,
            $"{(firstPerson ? "first person" : "overhead")}: a customer's line by a head at the top comes down inside the screen, clear of the HUD and flat " +
            $"(words {Box(words)}, slid {WorldLinesOnScreen.Slid(line):0} px, {flat:0.0}° off flat{(under.Length > 0 ? "; under " + under : "")})");
        yield return Shot(photo);
        Destroy(go);
        yield return null;
    }

    // A speech plate whose speaker stands where the plate would land on the window (first person, a head at the top centre):
    // the plate moves down under the window, its arrow to the speaker (Observer B counted plates over the window eight times).
    IEnumerator PlateUnderTheWindow(string photo)
    {
        Camera cam = Camera.main;
        Barks.Ensure();
        var go = new GameObject("HUD check speaker (under the window)");
        float depth = 4f, up = depth * Mathf.Tan(cam.fieldOfView * .5f * Mathf.Deg2Rad) * .8f;
        Vector3 head = cam.transform.position + cam.transform.forward * depth + cam.transform.up * up;
        go.transform.position = head - Vector3.up * 2.15f;   // no body: the head point is 2.15 m over it (Barks.HeadPoint)
        bool said = Barks.Say(go.transform, "Grace", "Lovely day for it, dear.", 20f);
        yield return Seconds(.6f);
        var pieces = new List<Rect>();
        HudCorners.TopPieces(pieces);
        Rect window = corners.WindowRect != null ? HudCorners.ScreenRectOf(corners.WindowRect) : Rect.zero;
        bool shown = Barks.TryGetShown(go.transform, out Barks.Shown s);
        string under = shown ? string.Join(", ", pieces.Where(p => p.Overlaps(s.band)).Select(Box)) : "";
        Check(said && shown && window.width > 0f && under.Length == 0 && s.band.yMax <= window.yMin + .5f,
            $"a speech plate whose speaker's head is at the top centre sits under the window, clear of the HUD (plate {(shown ? Box(s.band) : "none")}, window {Box(window)}{(under.Length > 0 ? "; over " + under : "")})");
        yield return Shot(photo);
        Barks.ClearAll();
        Destroy(go);
        yield return null;
    }

    // Every pad label on the icon sheet, in TextMesh Pro lines at 22, 24 and 30 px: each label's letters measured as drawn (its
    // sprite's height on the screen times the label's share of the sprite, from the sheet's JSON), held to 12 px at 22 px words.
    IEnumerator ButtonLabels(string photo)
    {
        if (!PadInput.IconsAvailable) { Note("no icon sheet in TextMesh Pro's settings: the labels aren't measured"); yield break; }
        TextAsset json = Resources.Load<TextAsset>("UI/ButtonIcons/button_icons");
        IconSheet sheet = json != null ? JsonUtility.FromJson<IconSheet>(json.text) : null;
        if (sheet == null || sheet.icons == null) { Check(false, "the icon sheet's JSON loads (Resources/UI/ButtonIcons/button_icons)"); yield break; }
        var labelled = sheet.icons.Where(e => e != null && e.label_h > 0f).ToList();
        Check(labelled.Count > 0, $"the sheet says how tall each pad label is ({labelled.Count} labels: draw_button_icons.py, 1 Nov 2026)");
        // The sprite asset must be the sheet's: a sheet pulled without "Button icons - Make" points the old rects at new pictures.
        TMPro.TMP_SpriteAsset asset = TMPro.TMP_Settings.defaultSpriteAsset;
        var stale = new List<string>();
        foreach (IconEntry e in sheet.icons)
        {
            int i = asset != null ? asset.GetSpriteIndexFromName(e.name) : -1;
            if (i < 0) { stale.Add(e.name + " missing"); continue; }
            UnityEngine.TextCore.GlyphRect r = asset.spriteCharacterTable[i].glyph.glyphRect;
            if (r.x != e.x || r.width != e.w || r.height != e.h || r.y != sheet.height - (e.y + e.h)) stale.Add(e.name);
        }
        Check(stale.Count == 0, "the sprite asset is the sheet as drawn (else: Fixit Fidget › UI › Button icons - Make...)" +
            (stale.Count > 0 ? $": {stale.Count} differ ({string.Join(", ", stale.Take(6))})" : ""));

        Canvas canvas = UiSkin.ScreenCanvas("HUD check - button labels", null, 300);
        var band = new GameObject("Band", typeof(RectTransform)).GetComponent<RectTransform>();
        band.SetParent(canvas.transform, false);
        band.anchorMin = band.anchorMax = new Vector2(.5f, .5f);
        band.sizeDelta = new Vector2(1800f, 420f);
        UiSkin.Paint(band, UiSkin.Band, UiSkin.Radius);
        var lines = new List<(TMPro.TextMeshProUGUI text, float size)>();
        float y = 150f;
        foreach (float size in new[] { 22f, 24f, 30f })
        {
            TMPro.TextMeshProUGUI text = UiSkin.Text("Labels at " + size, band, size, UiSkin.BandText, TMPro.TextAlignmentOptions.MidlineLeft, UiSkin.SemiBold, true);
            text.rectTransform.anchorMin = text.rectTransform.anchorMax = new Vector2(.5f, .5f);
            text.rectTransform.sizeDelta = new Vector2(1760f, 130f);
            text.rectTransform.anchoredPosition = new Vector2(0f, y);
            y -= 140f;
            text.text = $"{size:0} px:  " + string.Join(" ", labelled.Select(e => $"<sprite name=\"{e.name}\">"));
            lines.Add((text, size));
        }
        yield return Frames(3);
        var under = new List<string>();
        float smallest = float.MaxValue;
        string smallestName = "";
        foreach (var (text, size) in lines)
        {
            text.ForceMeshUpdate();
            TMPro.TMP_TextInfo info = text.textInfo;
            for (int c = 0; c < info.characterCount; c++)
            {
                TMPro.TMP_CharacterInfo ch = info.characterInfo[c];
                // This TextMesh Pro (Unity 6.5) gives a sprite's character as its text element, not as asset + index.
                if (ch.elementType != TMPro.TMP_TextElementType.Sprite || !(ch.textElement is TMPro.TMP_SpriteCharacter sprite)) continue;
                string name = sprite.name;
                IconEntry e = labelled.FirstOrDefault(x => x.name == name);
                if (e == null || e.h <= 0) continue;
                float label = (ch.topLeft.y - ch.bottomLeft.y) * e.label_h / e.h;   // reference pixels: a 1080p screen's
                if (size <= 22.01f)
                {
                    if (label < smallest) { smallest = label; smallestName = name; }
                    if (label < 12f) under.Add($"{name} {label:0.0}");
                }
            }
        }
        Check(smallest < float.MaxValue && under.Count == 0,
            $"every pad label beside 22 px words is at least 12 px tall (smallest {(smallest < float.MaxValue ? smallest.ToString("0.0") : "none")} px, {smallestName})" +
            (under.Count > 0 ? "; under: " + string.Join(", ", under) : ""));
        yield return Shot(photo);
        Destroy(canvas.gameObject);
        yield return null;
    }

    [Serializable] sealed class IconEntry { public string name = ""; public int x, y, w, h; public float label_h; }
    [Serializable] sealed class IconSheet { public int width, height; public IconEntry[] icons; }

    static string Box(Rect r) => $"{r.xMin:0}-{r.xMax:0} x {r.yMin:0}-{r.yMax:0}";

    // A line's words as read: its tags dropped (an icon, a chip, bold).
    static string Plain(string rich) => System.Text.RegularExpressions.Regex.Replace(rich ?? "", "<[^>]*>", "").Trim();

    IEnumerator StandIns(int count)
    {
        if (fixture == null) { fixture = new GameObject("HUD check stand-ins"); fixture.SetActive(false); }
        DrinkDefinition[] drinks = Resources.FindObjectsOfTypeAll<DrinkDefinition>();
        for (int i = standIns.Count; i < count && i < Cast.Length; i++)
        {
            var (name, device, fault, patience, drink) = Cast[i];
            var go = new GameObject("Stand-in " + name);
            go.transform.SetParent(fixture.transform, false);
            var brain = go.AddComponent<CustomerBrain>();
            var identity = go.AddComponent<CustomerIdentity>();
            identity.SetupWalkIn(null, name);
            identity.Say(CustomerIdentity.Beat.Accepted);
            Set(brain, "identity", identity);
            Set(brain, "state", CustomerBrain.State.Waiting);
            Set(brain, "serviceMax", 100f);
            Set(brain, "patienceLeft", patience * 100f);
            if (device.Length > 0)
            {
                Set(brain, "record", new Job { kind = JobKind.Repair, deviceName = device, faultDescription = fault });
                Set(brain, "activeJob", go.AddComponent<RepairJob>());
            }
            else if (drinks.Length > 0)
            {
                // A drink customer: the job is the drink itself.
                Set(brain, "record", new Job { kind = JobKind.Drink, deviceName = "", faultDescription = "", drink = drinks[i % drinks.Length] });
                Set(brain, "activeJob", go.AddComponent<RepairJob>());
                Set(brain, "drinkOrdered", true);
            }
            else
            {
                Set(brain, "record", new Job { kind = JobKind.Repair, deviceName = "Phone", faultDescription = "Cracked Screen" });
                Set(brain, "activeJob", go.AddComponent<RepairJob>());
            }
            if (drink && drinks.Length > 0) { Set(brain, "drinkOrdered", true); Set(brain, "drinkWish", drinks[(i * 2 + 1) % drinks.Length]); }
            SetProperty(brain, "JobColor", Color.HSVToRGB(Mathf.Repeat(.07f + i * .13f, 1f), .55f, .9f));
            standIns.Add(brain);
            rail.LabStandIn(brain);
        }
        yield return null;
    }

    void ClearStandIns()
    {
        if (rail != null) rail.LabClear(standIns);
        foreach (CustomerBrain b in standIns) if (b != null) Destroy(b.gameObject);
        standIns.Clear();
    }

    // ---------- a photo, with its words held to the floor ----------

    IEnumerator Shot(string name)
    {
        yield return Photo(name);
        MeasureWords(name);
    }

    void MeasureWords(string name)
    {
        try
        {
            string path = Path.Combine(folder, name + ".text.json");
            if (!File.Exists(path)) { Note($"{name}: no word measure beside the photo (the review screen is off?)"); return; }
            var photo = JsonUtility.FromJson<ReviewScreen.PhotoCheck>(File.ReadAllText(path));
            int under = 0;
            // 1 Nov 2026 (N081): any text at all in the photo drawing a rich-text tag as letters (the HUD's or not).
            foreach (ReviewScreen.TextMeasure m in photo.items)
                if (m != null && !string.IsNullOrEmpty(m.rawTag) && rawTagFailures.Count < 12) rawTagFailures.Add($"{name}: \"{Short(m.text)}\" ({m.owner})");
            foreach (ReviewScreen.TextMeasure m in photo.items)
            {
                if (!Ours(m) || m.alpha < .5f || string.IsNullOrWhiteSpace(m.text)) continue;
                wordsMeasured++;
                bool big = m.px1080 >= 21.5f;
                bool clear = !m.backgroundKnown || m.contrast < 0f || m.contrast >= 4.5f || m.outlined || m.underlay;
                if (big && clear) continue;
                under++;
                wordsFailed++;
                if (wordFailures.Count < 12) wordFailures.Add($"{name}: \"{Short(m.text)}\" {m.px1080:0.#} px, {m.contrast:0.0}:1");
            }
            Note($"{name}: {photo.texts} texts measured, {under} HUD word(s) under the floor");
        }
        catch (Exception e) { Note($"{name}: the word measure could not be read ({e.Message})"); }
    }

    static bool Ours(ReviewScreen.TextMeasure m) =>
        (m.root ?? "").StartsWith("HUD corners", StringComparison.Ordinal) || m.owner == "HudCorners" || m.owner == "JobTicket" || m.owner == "ArrangeUI"
        || (m.path ?? "").Contains("Arrange canvas");

    // ---------- the plumbing ----------

    static bool DayOneGuideSafe()
    {
        FieldInfo f = typeof(DayOneGuideUI).GetField("CompactWidth", BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
        float width = f != null ? Convert.ToSingle(f.GetRawConstantValue()) : 800f;
        return UiSkin.Margin + width <= 1920f * .5f - HudWindow.Width * .5f;
    }

    float DayLengthSeconds() =>
        (float)(typeof(DayClock).GetField("dayLengthSeconds", BindingFlags.Instance | BindingFlags.NonPublic)?.GetValue(clock) ?? 180f);

    // The lab moves the day on: what's left of it (the clock's own countdown), as the pause lab does.
    void SetRemaining(float seconds)
    {
        PropertyInfo left = typeof(DayClock).GetProperty("TimeRemaining", BindingFlags.Instance | BindingFlags.Public);
        left?.GetSetMethod(true)?.Invoke(clock, new object[] { Mathf.Max(0f, seconds) });
        Note($"the clock moved on: {seconds:0.0} s of the day left ({ShopUI.FormatHour(clock.CurrentHour)})");
    }

    static void Set(object target, string field, object value)
    {
        FieldInfo f = target.GetType().GetField(field, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
        if (f != null) f.SetValue(target, value);
    }

    static void SetProperty(object target, string property, object value)
    {
        PropertyInfo p = target.GetType().GetProperty(property, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        p?.GetSetMethod(true)?.Invoke(target, new[] { value });
    }

    static Rect OnScreen(RectTransform rect)
    {
        if (rect == null) return default;
        var corners = new Vector3[4];
        rect.GetWorldCorners(corners);
        return Rect.MinMaxRect(corners[0].x, corners[0].y, corners[2].x, corners[2].y);
    }
}
