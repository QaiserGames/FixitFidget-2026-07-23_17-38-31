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
//   * the till's display reads the last sale, never a drink owed by itself (7 Nov 2026, Builder C's 3.7: it rings orders taken
//     at the counter and payments), then the $12 pay rung without its tip (N075: "locked on four fifty"), its face saved;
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
//
// 6 Nov 2026 (his playtest, M11: "It was a coffee and a time clock. So, on the tab." / "a logo of a clock comes, but then it
// disappears. Is it trying to tell me that she's in a rush?"). Added, photographed (06d, 06e): A TICKET BORN IN THE TALK. A real
// walk-in at the till, their queue bar left under 0.4, their order taken through the talk: their ticket, read every frame from its
// birth (inside the talk) to two seconds after the talk closes, never shows the clock, and its ring is full at birth; in the
// pixels too (the ring's arc at ten o'clock in the fill's colour, the clock's place bare paper). It was born on the queue's bar
// (about 40 % for the Officer and Priya) and jumped to full when the seated wait began, so the clock came and went.
// ---------------------------------------------------------------------------
public sealed class HudLabCheck : PlayLab
{
    public const string PendingKey = "FixitFidget.Hud.Check";

    protected override string Title => "The HUD at every hour - play check";
    protected override string Tag => "[HUD]";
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
        // 15 Nov 2026 (the UI pass): at the HUD's floor the weekday goes short on the sill ("Tue · Day 2"), as Day 10's did before.
        Check(corners.ClockLine.Contains(Weekdays.Label(clock.Day)) || corners.ClockLine.Contains(HudWindow.Shorter(Weekdays.Label(clock.Day))),
            $"the time and the day on its sill: \"{corners.ClockLine}\"");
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

        // 15 Nov 2026 (the UI pass): the same moment at the other two UI sizes (Settings › Picture), every piece inside the
        // screen and apart at each, its words measured against the floor at that size; then back to the player's own size
        // (this session only: GameSettings.UiSizeForNow writes nothing).
        UiSizeMode playersSize = GameSettings.UiSize;
        foreach (UiSizeMode size in new[] { UiSizeMode.Small, UiSizeMode.Large })
        {
            GameSettings.UiSizeForNow(size);
            yield return Seconds(.8f);
            Kept($"9 AM at UI size {size}");
            yield return Shot("01-day-9am-ui-" + size.ToString().ToLowerInvariant());
        }
        GameSettings.UiSizeForNow(playersSize);
        yield return Seconds(.8f);
        Kept($"9 AM, back at UI size {playersSize}");

        // ---------- 2. the tickets: 1, 3, 5, 7, 9: one row, every ticket visible, big icons, the ring ----------
        if (rail == null) Check(false, "the ticket rail is in the scene");
        else
        {
            yield return TicketsAt(1, "02-ticket-1", JobTicket.Form.Wide);
            yield return TicketsAt(3, "03-tickets-3", JobTicket.Form.Wide);
            yield return TicketsAt(5, "04-tickets-5", JobTicket.Form.Narrow);
            yield return TicketsAt(7, "05-tickets-7", JobTicket.Form.Narrow);
            yield return TicketsAt(9, "06-tickets-9", JobTicket.Form.Narrow);
            // 7 Nov 2026 (Round 3, fix 3.7; his M51 "It goes from 0 to 6, which really feels weird"): the till never rings a drink owed by
            // itself; it rings orders taken at the counter and payments (TillDisplay; TillCheck proves both). No talk took the stand-ins'
            // orders, so it still reads the day's last sale: none yet at 9 AM, 0.00.
            yield return Till("06b-till-a-drink-owed-isnt-rung", TillDisplay.Main != null ? TillDisplay.Main.LastSaleCents : 0, "the last sale, never the drink owed");
            ClearStandIns();
            yield return Seconds(.3f);
            yield return HandedBack();
            // 6 Nov 2026 (M11): a real customer's ticket, born inside the talk that takes their order.
            yield return TicketBornInTheTalk();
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
        // 16 Nov 2026 (round 1, hole B4; this photo of 15 Nov: "+$12 +$3 tip" over the payer and "+$12" again over the till): one
        // payment, one pill, over the payer; the till rings it on its own display.
        int pills = Juice.MoneyPillsUp(12);
        bool overPayer = Juice.ShowingOver(payer, out _, out string pill) && pill.StartsWith("+$12", StringComparison.Ordinal);
        Check(pills == 1 && overPayer, $"...one pill says the payment, over the payer: {pills} pill(s) say \"+$12\" (1 wanted){(overPayer ? "" : ", and none is over the payer")}");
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
        // 7 Nov 2026 (fix 3.7): the till rings the pay without the tip and holds it as the last sale, a drink owed or not.
        yield return Till("09a-till-last-sale", 1200, "the last sale ($12, rung without its $3 tip)");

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
            // 16 Nov 2026 (the quest round): under the title, HQ's word for the star (TheGoal.HqSays): HQ heard by day. What's still to
            // go is the quest chip's to say (HQ's ladder), so the toast no longer counts it.
            int left = ReputationRules.MaxStars - corners.StarsShown;
            string want = TheGoal.StarTitle(left) + " · " + TheGoal.HqSays(corners.StarsShown);
            Check(corners.FranchiseLine == want && !corners.FranchiseLine.ToLowerInvariant().Contains("franchise"),
                $"a star lands: the toast says \"{corners.FranchiseLine}\" (wanted \"{want}\": HQ's word for star {corners.StarsShown})");
            // Fix round 3 (2 Nov 2026; his Mac's first screen broke the hint's "Ace's" onto a line of its own): two lines, as
            // TextMesh Pro lays them out, the title and HQ's word, its line never broken.
            Check(corners.ToastLines == 2,
                $"...on two lines, its title and HQ's word whole on one ({corners.ToastLines} line(s) in a {corners.ToastBoxWidth:0} px box)");
            Kept("a star's toast");
            yield return Shot("10-star-lands");
            yield return Seconds(1.2f);
        }
        else Note("the lab save has no star: the landing isn't photographed");

        // 16 Nov 2026 (the quest round; the spine's call 10): Day 1's goal hint is gone. It said the goal a second time under the
        // quest's chip (and the stars' road a third); the chip keeps it now, moving with every review (HQ's ladder), and Day 1's
        // first card says it once.
        QuestHud quest = QuestHud.Instance;
        QuestStep rung = Quests.Next(Quests.Main);
        Check(quest != null && quest.ChipShowing && rung != null && rung.id.StartsWith("cafe.star", StringComparison.Ordinal) && quest.ChipWords == rung.words,
            $"the quest's chip says the goal: the next of HQ's rungs, \"{(quest != null ? quest.ChipWords : "no chip")}\" over " +
            $"\"{(quest != null ? quest.ChipUnder.Trim() : "")}\" ({(rung != null ? Quests.CountWords(rung) : "no rung")} reputation)");
        Check(Plain(DayOneGuideUI.FirstCard("Grace", true)) == TheGoal.Words + ".", "...and Day 1's first card says it once, in its own words");
        yield return Shot("10b-the-goal-on-the-chip");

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
        // 15 Nov 2026: the figure may still be counting to the money (a dollar short in the UI pass's first run): it is given 3 s.
        float countedBy = Time.realtimeSinceStartup + 3f;
        while (corners.TakingsShown != "$" + ShopEconomy.Instance.Money && Time.realtimeSinceStartup < countedBy) yield return null;
        Rect stripFigure = money.FigureOnScreen, smallJar = HudCorners.ScreenRectOf(money.JarRect);
        Check(money.FigureShowing && stripFigure.width > 0f && stripFigure.xMin >= smallJar.xMax - 2f && stripFigure.xMax <= Screen.width - 1f
              && stripFigure.yMin >= 0f && stripFigure.yMax <= Screen.height && corners.TodayShown.Length == 0
              && corners.TakingsShown == "$" + ShopEconomy.Instance.Money,
            $"at the bench the till's figure stays, {corners.TakingsShown}, inside the screen right of the small jar (words {Box(stripFigure)}, jar {Box(smallJar)}); today's line folds away" +
            // 8 Nov 2026 (integrator): run 2 failed this with every box right; the line now says the two terms it couldn't show
            // (the till may still be counting up to the money, or today's line still folding), so a FAIL names its own cause.
            $" (the money ${ShopEconomy.Instance.Money}; today's line \"{corners.TodayShown}\")");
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
        ConversationController talk = player != null ? player.GetComponent<ConversationController>() : null;
        if (talk != null && talk.InConversation) talk.End();   // 6 Nov 2026: the ticket's talk, if the check stopped inside it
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
        float railEnd = TicketRailUI.RailEnd(rail.CanvasWidth);   // 15 Nov 2026: the canvas's own width (wider at Medium and Small)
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
        JobTicket urgent = rail.Tickets.FirstOrDefault(t => t != null && t.Target != null && t.Target.TicketPatience < .5f);
        if (urgent != null) Check(urgent.ClockShowing && urgent.RingFill < .5f, $"...{urgent.Target.CustomerName}'s ring is {urgent.RingFill:P0} and the clock icon is up (losing patience)");
        DocketsWhole($"{count} ticket(s)");   // 16 Nov 2026 (round 1)
        if (count == 3 || count == 9) Kept($"{count} tickets");
        yield return Shot(photo);
        // 16 Nov 2026 (round 1; the ledger's hole 2): the wide row and a narrow one at the other two UI sizes too (Settings › Picture;
        // this session only, nothing written): one rule at every size, every line whole. Then the player's own size again.
        if (count == 3 || count == 7)
        {
            UiSizeMode playersSize = GameSettings.UiSize;
            foreach (UiSizeMode size in new[] { UiSizeMode.Small, UiSizeMode.Large })
            {
                GameSettings.UiSizeForNow(size);
                yield return Seconds(.8f);
                float steadyBy = Time.realtimeSinceStartup + 2f;
                do { yield return null; } while (!rail.Settled && Time.realtimeSinceStartup < steadyBy);
                DocketsWhole($"{count} ticket(s) at UI size {size}");
                Kept($"{count} tickets at UI size {size}");
                yield return Shot(photo + "-ui-" + size.ToString().ToLowerInvariant());
            }
            GameSettings.UiSizeForNow(playersSize);
            yield return Seconds(.8f);
        }
    }

    // 16 Nov 2026 (round 1; the ledger's hole 2: "Dirty lens and …", "Hot Chocolate…", the narrow dockets' names drawn not at all):
    // every docket's name and words whole as TextMesh Pro drew them (every letter of what it is to say, no "…"), on its own paper
    // (its torn foot counted); and, while the row has room, no docket over its neighbour and none past the rail.
    void DocketsWhole(string when)
    {
        var told = new List<string>();
        var wrong = new List<string>();
        List<JobTicket> dockets = rail.Tickets.Where(t => t != null && t.Target != null).ToList();
        foreach (JobTicket t in dockets)
        {
            string who = t.Target.CustomerName;
            DocketLine(t, t.NameText, who, $"{who}'s name", told, wrong);
            string wanted = t.WordsWanted;
            if (wanted.Length > 0) DocketLine(t, t.WordsText, wanted, $"{who}'s words", told, wrong);
        }
        Check(told.Count > 0 && wrong.Count == 0,
            $"{when}: every docket's lines whole and on its own paper ({rail.FormNow} dockets {rail.DocketWidth:0} x {rail.DocketHeight:0}): " +
            string.Join("; ", told) + (wrong.Count > 0 ? "; WRONG: " + string.Join("; ", wrong) : ""));
        float available = TicketRailUI.RailEnd(rail.CanvasWidth) - UiSkin.Margin, railWidth = rail.RightEdge - UiSkin.Margin;
        bool room = dockets.Count * rail.DocketWidth + (dockets.Count - 1) * TicketRailUI.Gap <= available + .5f;
        var over = new List<string>();
        for (int i = 0; i < dockets.Count; i++)
        {
            var a = (RectTransform)dockets[i].transform;
            if (a.anchoredPosition.x < -.5f || a.anchoredPosition.x + a.sizeDelta.x > railWidth + .5f) over.Add($"{dockets[i].Target.CustomerName}'s past the rail");
            if (!room) continue;
            for (int j = i + 1; j < dockets.Count; j++)
            {
                var b = (RectTransform)dockets[j].transform;
                float shared = Mathf.Min(a.anchoredPosition.x + a.sizeDelta.x, b.anchoredPosition.x + b.sizeDelta.x) - Mathf.Max(a.anchoredPosition.x, b.anchoredPosition.x);
                if (shared > .5f) over.Add($"{dockets[i].Target.CustomerName}'s over {dockets[j].Target.CustomerName}'s by {shared:0}");
            }
        }
        Check(over.Count == 0, $"{when}: {(room ? "no docket over its neighbour and" : "the row closes up (no room), but")} none past the rail ({railWidth:0} wide of {available:0})" +
                               (over.Count > 0 ? ": " + string.Join(", ", over) : ""));
    }

    // One line of a docket as TextMesh Pro drew it: every letter of what it is to say (no ellipsis), every one on the docket's paper.
    void DocketLine(JobTicket t, TMPro.TMP_Text text, string wanted, string what, List<string> told, List<string> wrong)
    {
        string plain = wanted.Replace("\n", " / ");
        if (text == null || !text.gameObject.activeInHierarchy || text.text.Length == 0) { wrong.Add($"{what} \"{plain}\" not drawn"); return; }
        text.ForceMeshUpdate(false, true);
        TMPro.TMP_TextInfo info = text.textInfo;
        RectTransform paper = t.Paper;
        float width = paper.rect.width, height = rail.DocketHeight, slack = .15f * text.fontSize;   // a glyph's quad has its padding
        var ink = new System.Text.StringBuilder();
        bool onPaper = true;
        for (int i = 0; i < info.characterCount && i < info.characterInfo.Length; i++)
        {
            TMPro.TMP_CharacterInfo ch = info.characterInfo[i];
            if (!ch.isVisible || char.IsWhiteSpace(ch.character)) continue;
            ink.Append(ch.character);
            // The docket's own frame: its pivot at its top left, x 0 to its width, y 0 down to its torn foot's end.
            Vector3 a = paper.InverseTransformPoint(text.transform.TransformPoint(ch.bottomLeft));
            Vector3 b = paper.InverseTransformPoint(text.transform.TransformPoint(ch.topRight));
            if (Mathf.Min(a.x, b.x) < -slack || Mathf.Max(a.x, b.x) > width + slack || Mathf.Max(a.y, b.y) > slack || Mathf.Min(a.y, b.y) < -height - slack)
                onPaper = false;
        }
        string drawn = ink.ToString(), want = new string(wanted.Where(c => !char.IsWhiteSpace(c)).ToArray());
        if (drawn != want || !onPaper) wrong.Add($"{what} \"{plain}\" drawn as \"{drawn}\"{(onPaper ? "" : ", past its paper")}");
        else told.Add($"{what} \"{plain}\", {info.lineCount} line{(info.lineCount == 1 ? "" : "s")} at {text.fontSize * UiSkin.UiScale:0.#} px");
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

    // 6 Nov 2026 (his playtest, M11: "We've added one thing and then 2 things and then one thing disappeared. It was a coffee and a
    // time clock. So, on the tab." / Priya: "a logo of a clock comes, but then it disappears. Is it trying to tell me that she's in
    // a rush?"). The ticket is born inside the talk that takes the job, while the customer's patience is still the queue's bar;
    // when the talk closes their seated wait starts full. So: a real walk-in at the till (not a regular, whose morning-after scene
    // or story would talk first; not a counter repair, whose wait starts at the acceptance), left standing until their queue bar is
    // under 0.4 (the lab's hand: the Officer had about 40 % left, Priya about 45 %), and their order taken through the talk, the
    // replies chosen as a player does. Their ticket is read every frame from its birth to two seconds after the talk has closed:
    // the clock never shows and the ring is full at birth, by the flags and in the pixels (the ring's arc at ten o'clock, which
    // only a fill over 0.84 draws, in the fill's colour; the clock's place on the docket bare paper). Photos 06d and 06e.
    IEnumerator TicketBornInTheTalk()
    {
        // Up to three walk-ins: one whose job can't be taken here (a drink out of stock) is sent home and the next one heard.
        for (int attempt = 1; attempt <= 3 && !talkTried; attempt++) yield return TicketBornInTheTalk(attempt);
        if (!talkTried) Check(false, "a walk-in's job is taken through the talk (three tried): the ticket born in a talk is checked");
    }

    bool talkTried;

    IEnumerator TicketBornInTheTalk(int attempt)
    {
        ConversationController talk = player != null ? player.GetComponent<ConversationController>() : null;
        if (talk == null) { Check(false, "Ace's conversation is there (the ticket born in a talk)"); talkTried = true; yield break; }
        CustomerBrain who = null;
        yield return Await(() => (who = WalkInAtTheTill()) != null, 20f);
        if (who == null && CafeLabDirector.Instance != null)
        {
            Note($"nobody at the till to be heard (try {attempt}): one walk-in sent in at the café's door");
            CafeLabDirector.Instance.SendCustomersNow(1);
            yield return Await(() => (who = WalkInAtTheTill()) != null, 75f);
        }
        if (who == null) { Note($"no walk-in reached the till to be heard (try {attempt})"); yield break; }
        FieldInfo left = typeof(CustomerBrain).GetField("patienceLeft", BindingFlags.Instance | BindingFlags.NonPublic);
        FieldInfo queueMax = typeof(CustomerBrain).GetField("queueMax", BindingFlags.Instance | BindingFlags.NonPublic);
        float max = queueMax != null && queueMax.FieldType == typeof(float) ? (float)queueMax.GetValue(who) : 0f;
        if (left == null || max <= 0f) { Check(false, "the customer's patience can be read and set here (patienceLeft, queueMax)"); talkTried = true; yield break; }
        left.SetValue(who, max * .38f);   // as if they had stood at the till that long (the lab's hand)
        yield return Frames(2);
        Check(who.PatienceFraction > .3f && who.PatienceFraction < .4f,
            $"{who.CustomerName} has stood at the till until their queue bar is {who.PatienceFraction:P0} (under 40 %, as the Officer and Priya had)");
        Transform till = player.CounterStation != null ? player.CounterStation.StandPoint : null;
        if (till != null) PutAce(till);
        yield return Frames(3);
        talk.Begin(who);
        yield return Frames(2);
        if (!talk.InConversation) { Check(false, $"the talk opens with {who.CustomerName}"); talkTried = true; yield break; }
        talk.Advance();
        yield return Until(() => talk.RepliesShowing, 10f, $"{who.CustomerName}'s request, then Ace's replies");
        int take = lastWait ? talk.Replies.ToList().FindIndex(r => r.Kind == ReplyKind.Accept) : -1;
        if (take < 0 || !who.CanAcceptJob)
        {
            Note($"{who.CustomerName}'s job can't be taken here ({string.Join(" | ", talk.ReplyTexts)}; can take it: {who.CanAcceptJob}): sent home, the next one heard");
            talk.End();
            who.ForceRemove();
            yield return Seconds(.3f);
            yield break;
        }
        talkTried = true;
        talk.ChooseReply(take);

        // Every frame from here: the ticket's birth, then its clock and its ring, to two seconds after the talk has closed.
        JobTicket ticket = null;
        float closedAt = -1f, ringAtBirth = -1f, lowest = 1f, personAtBirth = -1f, ticketAtBirth = -1f;
        int frames = 0, clockFrames = 0, advanced = 0;
        bool bornInTheTalk = false, photographed = false;
        float nextAdvance = Time.realtimeSinceStartup + .4f, giveUp = Time.realtimeSinceStartup + 25f;
        while (Time.realtimeSinceStartup < giveUp)
        {
            if (ticket == null) ticket = rail.Tickets.FirstOrDefault(t => t != null && t.Target == who);
            if (ticket != null)
            {
                if (frames == 0)
                {
                    ringAtBirth = ticket.RingFill;
                    bornInTheTalk = talk.InConversation;
                    personAtBirth = who.PatienceFraction;
                    ticketAtBirth = who.TicketPatience;
                }
                frames++;
                if (ticket.ClockShowing) clockFrames++;
                lowest = Mathf.Min(lowest, ticket.RingFill);
                if (!photographed && frames >= 3)
                {
                    photographed = true;
                    yield return TicketInPixels(ticket, "06d-ticket-born-in-the-talk", "at its birth, in the talk");
                }
            }
            if (talk.InConversation)
            {
                if (Time.realtimeSinceStartup >= nextAdvance && advanced < 10)
                {
                    talk.Advance();
                    advanced++;
                    nextAdvance = Time.realtimeSinceStartup + .4f;
                }
            }
            else if (closedAt < 0f) closedAt = Time.realtimeSinceStartup;
            if (closedAt >= 0f && Time.realtimeSinceStartup - closedAt >= 2f) break;
            yield return null;
        }
        Check(ticket != null, $"{who.CustomerName}'s ticket comes onto the rail when the job is taken");
        if (ticket == null) { if (who != null) who.ForceRemove(); yield break; }
        Check(bornInTheTalk, "...born inside the talk, as his were (the talk still open on its first frame)");
        Check(closedAt >= 0f, "...and the talk closes");
        Check(ringAtBirth >= .99f,
            $"at its birth the ring is full ({ringAtBirth:P0}), the wait they are about to start; they themselves still read their queue bar ({personAtBirth:P0}; the ticket's reading {ticketAtBirth:P0})");
        Check(clockFrames == 0,
            $"the clock never shows, from the ticket's birth to two seconds after the talk closed ({clockFrames} of {frames} frames with it up; it was up for the whole talk on his Day 1)");
        Check(lowest >= .95f, $"...and the ring never drops (its lowest {lowest:P0}): no jump from the queue's bar to the seated wait");
        if (ticket != null && who != null) yield return TicketInPixels(ticket, "06e-ticket-after-the-talk", "two seconds after the talk");
        if (who != null) who.ForceRemove();   // the rest of the lab counts stand-ins only
        yield return Seconds(.4f);
    }

    // A walk-in at the till who can be heard: not a regular (a morning-after scene or a story visit talks first), not a counter
    // repair (its wait starts at the acceptance already).
    static CustomerBrain WalkInAtTheTill()
    {
        foreach (CustomerBrain b in FindObjectsByType<CustomerBrain>(FindObjectsInactive.Exclude))
            if (b != null && b.CanHearIntake && !b.IsCounterRepair && (b.Identity == null || b.Identity.Profile == null)) return b;
        return null;
    }

    // The ticket as drawn, in the pixels of a photo: its ring's arc at ten o'clock (drawn only by a fill over 0.84) in the fill's
    // colour, not the track's; and the clock's place on the docket bare paper (no ink of the clock's outline or hands in it).
    IEnumerator TicketInPixels(JobTicket ticket, string photo, string when)
    {
        yield return new WaitForEndOfFrame();
        Texture2D shot = ScreenCapture.CaptureScreenshotAsTexture();
        try
        {
            float sx = shot.width / (float)Mathf.Max(1, Screen.width), sy = shot.height / (float)Mathf.Max(1, Screen.height);
            Rect ring = ticket.RingOnScreen;
            // The middle of the ring's stroke (HudArt.Ring: its outer edge 1 px in, the stroke inside it), as a share of its width.
            float stroke = ring.width * (JobTicket.RingSize - 1f - JobTicket.RingStroke) / (2f * JobTicket.RingSize);
            Vector2 tenOClock = ring.center + new Vector2(-Mathf.Sin(60f * Mathf.Deg2Rad), Mathf.Cos(60f * Mathf.Deg2Rad)) * stroke;
            Color drawn = Average(shot, tenOClock, sx, sy, 1);
            Color fill = ticket.RingColour, track = UiSkin.Track;
            bool filled = Distance(drawn, fill) < Distance(drawn, track);
            Check(ring.width > 0f && filled,
                $"{when}: in the photo the ring's arc at ten o'clock is the fill's colour ({Hex(drawn)}; fill {Hex(fill)}, track {Hex(track)}): the ring is drawn full");
            Rect slot = ticket.ClockSlotOnScreen;
            int ink = 0, looked = 0;
            for (int j = 0; j < 6; j++)
                for (int i = 0; i < 6; i++)
                {
                    var at = new Vector2(slot.x + slot.width * (.15f + .7f * i / 5f), slot.y + slot.height * (.15f + .7f * j / 5f));
                    Color c = Average(shot, at, sx, sy, 0);
                    looked++;
                    if (.2126f * c.r + .7152f * c.g + .0722f * c.b < .3f) ink++;
                }
            Check(slot.width > 0f && ink <= 1,
                $"{when}: in the photo the clock's place on the docket is bare paper ({ink} of {looked} points inked; a drawn clock's outline and hands ink a dozen)");
        }
        catch (Exception e) { Note($"{photo}: the ticket couldn't be read in the pixels ({e.Message})"); }
        finally { Destroy(shot); }
        yield return Shot(photo);
    }

    // The average colour of a few pixels round a screen point (pixels from the bottom left), in the photo's own pixels.
    static Color Average(Texture2D shot, Vector2 at, float sx, float sy, int around)
    {
        int x = Mathf.RoundToInt(at.x * sx), y = Mathf.RoundToInt(at.y * sy);
        Color sum = Color.clear;
        int n = 0;
        for (int dy = -around; dy <= around; dy++)
            for (int dx = -around; dx <= around; dx++)
            {
                int px = Mathf.Clamp(x + dx, 0, shot.width - 1), py = Mathf.Clamp(y + dy, 0, shot.height - 1);
                sum += shot.GetPixel(px, py);
                n++;
            }
        return n > 0 ? sum / n : Color.clear;
    }

    static float Distance(Color a, Color b) => Mathf.Abs(a.r - b.r) + Mathf.Abs(a.g - b.g) + Mathf.Abs(a.b - b.b);

    static string Hex(Color c) => "#" + ColorUtility.ToHtmlStringRGB(c);

    // Ace standing at a stand point (it is on the floor; his middle stays at his own height), facing its way.
    void PutAce(Transform at)
    {
        if (player == null || at == null) return;
        var controller = player.GetComponent<CharacterController>();
        Vector3 to = at.position;
        to.y = player.transform.position.y;
        bool was = controller != null && controller.enabled;
        if (controller != null) controller.enabled = false;
        player.transform.SetPositionAndRotation(to, Quaternion.Euler(0f, at.eulerAngles.y, 0f));
        if (controller != null) controller.enabled = was;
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
                // 15 Nov 2026: a word caught under a passing animation's scale (a docket dropping onto the rail grows from 0.86 to 1,
                // photographed at its birth by design, 06d) is held to the floor at its size at rest.
                float atRest = m.fontSize > 0f ? m.fontSize * UiSkin.UiScale : 0f;
                bool big = Mathf.Max(m.px1080, atRest) >= FloorPx;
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

    // The HUD's floor in a photo: 21.5 px at Medium and Large (22 written, 15 Nov 2026: UiSkin.Label), and as much smaller at
    // Small as the whole HUD is there (19 px).
    static float FloorPx => 21.5f * Mathf.Min(1f, UiSkin.UiScale / UiSkin.MediumScale);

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
