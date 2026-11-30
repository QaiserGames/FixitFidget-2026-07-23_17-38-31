using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UI;

// ---------------------------------------------------------------------------
// THE RECAP PHONE CHECK (a lab session only: Fixit Fidget > Recap phone > Play check (lab, drives itself))
//
// From the recap of a made-up Day 3 (RecapPhoneSteps writes the lab save), the phone is checked the way a
// player uses it:
//   1. it is up and the scene's three-column recap isn't; the HUD hides behind it; its button is the
//      recap's button (what the Night 1 checks press) and reads "Close up for the night";
//   2. Tonight, the home screen (2 Nov 2026): no tab bar, nothing to scroll, within the word budget: the day and its
//      takings, the star bar, a new star, the reviews' count, the three lines worth reading, and the bar's five tiles
//      with their badges, each opening its app in one press (no More: until 2 Nov, More opened the apps);
//   3. Reviews: the money card's pictures (7 Nov 2026: no Details any more), a card for every review, newest first, the
//      summary, the day's lesson, no average;
//   4. the badges: Franchise's star (a star was earned today), Shop's "!" (beans are low), Notes' count;
//   5. switching apps by key (E, Q, 4, the arrows) and by pressing a tile on the bar; Franchise (the picture), the Shop's tiles
//      and Notes read right; Notes is a list, one line a person, and a tap opens one, three facts and "N more";
//   6. Shop: the packs and an upgrade bought with clicks, saved at once (in the lab save), the badge gone and the prices
//      (and the packs' size) moved on;
//   7. W/S scroll, and a pad (a virtual one, added for the check and removed after): LB/RB, the right stick, the D-pad along
//      the bar and up into the app, A, ○ home, ○ out of Arrange, and the gold ring that shows the pad's selection;
//   8. back on Tonight, Close up puts the phone away, and the night begins.
// Playtest 4 (10 Oct 2026): every review says its verdict in words ("Loved it" ... "Never again"), with no stars on a
// review (the reputation spec §10.2); the summary's bars are the verdicts'; before the first star Tonight says what it
// still needs ("3 to your first star", on a made-up evening shown with the phone's Preview, then back); the takings card
// says what Ace's work earned apart from the café's guests.
// 12-13 Oct 2026 (his pick of the findings' §10.7): Tonight says it too, "$132 from your work · $10 from café guests" under
// "earned today", small, in the card's quiet colour, landing as the count-up lands; and on an evening the guests paid
// nothing, no line at all. Both are shown on the evening's own screen and on two made-up ones (the day's figures restored
// the way the game restores a recap, DayClock.RestoreRecap, then the evening's own again): no guests, and every dollar
// from the guests (the first hour's Day 1, "$65 earned today" with nobody served). The split's 8 words count in Tonight's
// words, and the budget's limit rises by exactly those 8 on an evening the guests paid (SplitWords).
// A key that never reaches the game (the Game view didn't have the keyboard) is noted and done directly,
// so the phone is still checked. A photo of every app and report.txt go to the check's folder. Nothing is
// saved in the scene; the lab save is the only file written (by the game), and the playtest save is checked
// to be untouched.
// 23 Oct 2026 (the phone moves; his note: "I want there to be a feeling, I want there to feel good"): every read of where
// something is on the phone, how big it is or what colour, and every photo, first waits for the phone to be still
// (RecapPhone.Settled, up to a second), so nothing is read on its way somewhere; the report counts those reads, and a check at
// the end fails if any was made while the phone still moved. New checks: an app switch has settled within 0.25 s; a press during
// a switch acts on the first press (a tab clicked mid-slide, a card's button mid-arrival); the pad's gold ring ends exactly on
// its button; and one photo is taken mid-motion for him to see it (05b-shop-sliding-in: the motion slowed sixteen times for the
// shot, so the frame is the one a player sees about 0.04 s into the switch, whatever the frame rate).
// 2 Nov 2026 (Round 2; his D6 and D11 after the 1 Nov playtest: "It needs to show everything right when you open the phone. It
// needs to say one, two, three, how many stars?"; "So we'll press More, which I don't like"). Tonight is a home screen, and the
// check holds it to that, with the keyboard, the mouse and a pad:
//   * the takings count up from $0 and never show the day's figure while they still count (the 1 Nov run's failure was the
//     screen's: its ease-out reached $142 0.14 s before it said it had landed; it lands with the figure now);
//   * the star bar: its stars, its fill and its line ("31 / 80 reputation") worked out here from ReputationRules.StarThresholds
//     (never copied: K tunes the ladder), the second café at its end, "New star!" on the day; before the first star, what it
//     needs, in reputation (N053a read "to go" as days);
//   * the dock: five tiles (Reviews, Franchise, Shop, Notes, Café), every one on the phone, clickable and named, and the evening's
//     badges (Franchise's star, the Shop's "!", Notes' count; nothing on Reviews; the Café's "!" is Day 1's); each opens its app in
//     ONE press (the Café opens Arrange, and the phone comes back); the pad walks up from Close up onto the dock and A opens one;
//   * no More, no notebook line and no low-stock line on the home; the word budget counts the dock's names too;
//   * Franchise is the picture (Ace's café, the second greyed, the five stars between them, his line; the bar's numbers), with
//     no requests, no stars' names and no "to go"; the day's lesson is under Reviews' bars;
//   * the Shop's packs ("A sleeve of 20 cups" $12, "A 1 kg bag of beans" $18), bought one at a time, and Bulk Restock making
//     them bigger at the same price; the thrift card's line of why when a find is on offer;
//   * Notes (the Notes page): the evening's Grace, opened, three facts and "N more", the lapsed one left out, kinds in order and
//     today's never folded; and a made-up copy of his 1 Nov page (ten lines, a twin, a lapsed one: PreviewNotes) shown as
//     eight, three at first.
// 7 Nov 2026 (Round 3; his 6 Nov playtest and his pick N3 a, "All three: the dock everywhere, the Shop as tiles, Details as
// pictures"; his words: "whenever we go to franchise and other tabs on the phone, the apps go away, which I would prefer to kind of
// look like a phone in itself"). About ten checks changed, and these came:
//   * THE BAR ON EVERY PAGE (BarRight): the home's five tiles on Reviews, Franchise, the Shop and Notes too, in the very place they
//     are on the home (each tile and Close up within half a pixel of the home's), named, badged as the evening says and clickable;
//     the open app's tile lit (on its plate, its name in another colour than the rest's) and nothing lit on the home; no tab bar
//     anywhere; "‹ Tonight" on every app and none on the home, and its press goes home. On a pad ○ goes home (his N3: "○ goes
//     home"), the D-pad walks the bar and up into the app, and the ○ that leaves Arrange the café brings the phone back on the page
//     Arrange was opened from (the Shop), not home. The Café tile opens Arrange from the home and from the Shop, and leaving it
//     comes back to the page it was opened from (RecapUI.ReturnFromArrange).
//   * DETAILS AS PICTURES (MoneyCardRight): Reviews' dark card is the day's figure, "earned today" and four tiles, each a picture,
//     a number and a word, worked out here from the day (your work, the café's guests, the reviews or the finds, the reputation);
//     the tiles' money adds up to the figure (3.13: his Day 1 card said $300 and Details "Earned today $245"; his numbers are put
//     through RecapPhone.MoneyTiles as well); no Details button and none of its rows' words; every word on it 22 px or more.
//   * THE SHOP AS TILES (ShopTilesRight): For Tomorrow (the find when there is one, the sleeve, the bag) and Upgrades (a tile
//     each), three to a row; each tile a picture, its name, its line (the find's sale, what's left of a pack) or an upgrade's
//     level dots (gold for each bought), and its price as its button; the till a chip by the title; the low pack wearing the
//     Shop's "!"; within RecapPhone.ShopWords words (the rows had about 150), every one 22 px or more.
//   * TITLE CASE (his 19 Oct review standard): the weekday as "Wednesday · Day 3", a fact learned today marked "New", an upgrade at
//     its last level "Max".
// 29 Nov 2026 (the phone says it; his words that night: "I want more attention to detail ... with the mechanics of the overall game").
// Four things the phone knew and never said, each held here against the game itself (never against the phone's own tables):
//   * WHAT AN UPGRADE DOES (ShopSaysRight): pointing at each upgrade's tile puts its asset's line in the Shop's header, six words
//     or fewer, on one line; nothing pointed at, nothing said; after a buy the header still says it; and on a pad the ring goes
//     onto a price out of reach, the header says what it does, and A buys nothing (PadSteps).
//   * THE CAFÉ CAN GROW (CafeBadgeGrows): on this evening after the first, a dust sheet laid for the check and $100 put in the
//     till: the Café tile's badge is "!"; with $0 it is bare; with $100 and no sheet lying it is bare; then all as it was.
//   * GUESTS AND SEATS (GuestsRight): "2 guests · 34 seats" beside the guests' money on Tonight (over the split) and on Reviews
//     (under the guests' tile), the guests the day's record of their money over what one pays, the seats the room's own.
//   * A REVIEW'S POINTS (TagsRight): every review row's pill ends in its signed points (ReputationRules.Points), and on Reviews
//     the rows' points add up to the day's reputation.
// The same night, the stars' rule ("stars grow the shop front, which is HQ's": StarPrizes) on the phone:
//   * WHAT EACH STAR BRINGS (LadderRight): on Quests each of the five star rungs carries HQ's mark and StarPrizes.Words(n) under
//     its name, each once on the page, the mark grey on a rung that is done; shown at two stars (the evening's own), at none
//     and at five (made-up ledgers through the phone's Preview: the ladder follows them), a photo of each.
//   * THE EVENING'S PROMISE (PromiseRight): Tonight's stars card names the morning's delivery on the evening a star lands (the
//     evening's own), the next star's prize on a plain evening (no star yet), and nothing at five stars; six words at most.
//   * THE CAFÉ THEN AND NOW (AlbumRight): with two pictures given (the check's own, drawn here; the album's are set aside)
//     Tonight shows both side by side with their days, between the stars and the reviews, both cut alike to the café
//     (RecapPhone.AlbumCrop) in frames of the cut's own shape (nothing stretched); with one picture, or none, there is no card
//     and Tonight is one screen (the photo review's items 3 and 4); and the pictures are still whole after the phone has built
//     itself again (never destroyed).
// ---------------------------------------------------------------------------
public sealed class RecapPhoneCheck : MonoBehaviour
{
    public const string PendingKey = "FixitFidget.RecapPhone.Check";

    // Tonight's takings split, "$132 from your work · $10 from café guests" (12 Oct, his pick of the findings' §10.7), is 8 of
    // the closing screen's words: two figures and six words, whatever the figures. They count in TonightWords like every
    // word there, and the budget's limit here rises by exactly those 8, only on an evening the café's guests paid (an evening
    // without them keeps the rule's 40). The rule itself stays his (WordBudget.ClosingScreen, which BarkRuleChecks holds at
    // 40). If the split's wording ever grows, the check that it adds exactly SplitWords fails first, so the room can't creep.
    const int SplitWords = 8;
    // 29 Nov 2026 (the phone says it): the guests' count beside the split, "2 guests · 34 seats", is 4 words (two figures, two
    // words), on the same evenings as the split's guests. They count against the rule's own 40 (no room is added for them).
    const int GuestsWords = 4;

    public string folder;

    const BindingFlags Any = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

    readonly StringBuilder report = new StringBuilder();
    int checks, failures, photos;
    float started;
    bool lastWait;
    RecapPhone phone;
    RecapUI recap;
    Gamepad pad;
    static readonly Vector3[] corners = new Vector3[4];
    // 23 Oct 2026: the reads of the phone's look (positions, sizes, colours, photos), and any made while it still moved.
    int looks;
    readonly List<string> lookedMoving = new List<string>();
    bool shotMoving;   // the mid-motion photo caught the phone moving
    // 7 Nov 2026 (ONE BAR ON EVERY PAGE): the evening the bar's badges answer to (BarRight), and where the bar's tiles and Close up
    // stood on the home, so every page's can be held to the same place.
    ReputationLedger barRep;
    ShopInventory barStock;
    int barFresh, barDay;
    readonly Dictionary<RecapPhone.App, Rect> homeTiles = new Dictionary<RecapPhone.App, Rect>();
    Rect homeClose;
    bool homeKnown;

#if UNITY_EDITOR
    // Asked for by the editor (RecapPhoneSteps) for this lab Play session: start once the scene is up.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void StartFromTheEditor()
    {
        if (PlayerPrefs.GetInt(PendingKey, 0) == 0) return;
        PlayerPrefs.DeleteKey(PendingKey);
        PlayerPrefs.Save();
        if (!CafeLab.Active)
        {
            Debug.LogWarning("[Recap phone check] The check was asked for outside a lab session; it only runs in the lab.");
            return;
        }
        var go = new GameObject("Recap phone check (this Play session only)");
        go.AddComponent<RecapPhoneCheck>().folder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Logs", "Recap",
            $"recap-phone-check-{DateTime.Now:yyyy-MM-dd_HHmmss}"));
    }
#endif

    // Runs the steps below; nested steps run in place, and an exception ends the check with a failure
    // rather than leaving it hanging.
    IEnumerator Start()
    {
        started = Time.realtimeSinceStartup;
        if (string.IsNullOrEmpty(folder))
            folder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Logs", "Recap", $"recap-phone-check-{DateTime.Now:yyyy-MM-dd_HHmmss}"));
        Directory.CreateDirectory(folder);
        report.AppendLine("The recap as Ace's phone - play check, lab session");
        report.AppendLine(DateTime.Now.ToString("yyyy-MM-dd HH:mm"));
        report.AppendLine();
        Debug.Log($"[Recap phone check] Running: about half a minute. Hands off the mouse, keyboard and pad until it reports. {folder}");

        string playtestSave = Path.Combine(Application.persistentDataPath, "playtest-aces-cafe.json");
        DateTime playtestBefore = File.Exists(playtestSave) ? File.GetLastWriteTimeUtc(playtestSave) : DateTime.MinValue;

        var steps = new Stack<IEnumerator>();
        steps.Push(Run());
        while (steps.Count > 0)
        {
            IEnumerator step = steps.Peek();
            bool more;
            try { more = step.MoveNext(); }
            catch (Exception e)
            {
                Check(false, "the check ran to its end (it stopped: " + e.Message + ")");
                Debug.LogException(e);
                break;
            }
            if (!more) { steps.Pop(); continue; }
            if (step.Current is IEnumerator nested) { steps.Push(nested); continue; }
            yield return step.Current;
        }

        DateTime playtestAfter = File.Exists(playtestSave) ? File.GetLastWriteTimeUtc(playtestSave) : DateTime.MinValue;
        Check(playtestAfter == playtestBefore, "the playtest save was never written");
        Finish();
    }

    IEnumerator Run()
    {
        // ---------- the phone is up ----------
        yield return Until(() => DayClock.Instance != null && DayClock.Instance.DayOver && RecapUI.Showing, 15f,
            "the lab opened on a closed day with its recap on screen");
        if (!lastWait) yield break;
        yield return null;   // the phone builds its app before the frame is drawn
        recap = FindAnyObjectByType<RecapUI>();
        phone = recap != null ? recap.Phone : null;
        Check(phone != null, "the recap is Ace's phone (Use Phone is on)");
        SaveManager saves = SaveManager.Instance;
        ShopInventory stock = ShopInventory.Instance;
        ShopEconomy till = ShopEconomy.Instance;
        UpgradeManager upgrades = UpgradeManager.Instance;
        Check(saves != null && stock != null && till != null && upgrades != null, "the scene has its save manager, stock, till and upgrades");
        if (phone == null || saves == null || stock == null || till == null || upgrades == null) yield break;
        ReputationLedger rep = saves.Reputation;
        int day = DayClock.Instance.Day;
        Note($"Day {day}: reputation {rep.Reputation}, {rep.StarsEarned} stars ({rep.StarsBefore} this morning), {rep.ReviewCount} reviews, " +
             $"{rep.Cards.Count} cards; ${till.Money} in the till; cups {stock.Cups}, beans {stock.Beans}; {saves.Notebook.Count} notebook facts.");

        Check(phone.Root.activeInHierarchy, "the phone is on screen");
        GameObject scenePanel = recap.ScenePanel;
        Check(scenePanel != null && scenePanel != phone.Root && !scenePanel.activeInHierarchy, "the scene's three-column recap stays closed");
        Check(Field<GameObject>(recap, "panel") == phone.Root && Field<Button>(recap, "nextDayButton") == phone.CloseButton,
            "the recap's panel and button are the phone's (what the Night 1 checks press)");
        Check(phone.CloseLabel.text == RecapUI.NightLabel, $"its button reads \"{RecapUI.NightLabel}\" (it reads \"{phone.CloseLabel.text}\")");
        Check(HudHidden(), "the HUD hides behind it (money, clock, stock, prompt)");
        Check(Time.timeScale == 0f, "the world holds still");
        yield return Settle();   // 23 Oct: the phone rises as it comes out; where it is is read once it has
        string over = DrawnOverThePhone();
        Check(over.Length == 0, "nothing else draws over the phone" + (over.Length == 0 ? "" : $" ({over} does)"));
        Check(phone.Current == RecapPhone.App.Tonight, "it opens on Tonight");
        // 29 Nov 2026 (the café then and now): the album's own pictures, if the lab's save has any from an earlier run, are set
        // aside for the whole check (Tonight is read first as an evening with no picture; the card has its own reads below).
        if (CafeAlbum.First != null || CafeAlbum.Latest != null)
        {
            Note($"the album holds pictures for this save (Day {CafeAlbum.FirstDay} and Day {CafeAlbum.LatestDay}): set aside for the check, which shows its own");
            phone.PreviewAlbum(null, 0, null, 0);
            yield return null;
        }
        Check(!PadInput.UsingPad || Note("a pad was the last device used before the check"), "the keyboard and mouse are in use");
        // The buttons are icons (19 Oct 2026): compared through the same helpers the phone writes with, never literal words.
        Check(phone.HintText.Contains(ControlHints.Key("Q") + " / " + ControlHints.Key("E")), $"the hint under it is the keyboard's (\"{phone.HintText}\")");

        // ---------- Tonight: the home screen (2 Nov 2026; his D6 and D11) ----------
        // Tonight's split (12 Oct): out of sight while the takings count up, it lands with them.
        int guestsPaid = DayClock.Instance.PatronIncome;
        string splitLine = RecapPhone.TakingsSplit(DayClock.Instance.Earned, guestsPaid);
        // 2 Nov 2026 (the 1 Nov run: "FAIL the takings still count up from $0 (not yet $142)"): it was the screen. Its count eases
        // out, so the figure read $142 for the count's last 0.14 s while it still said it was counting; it lands now the moment
        // the figure is the day's. So while it counts, the day's figure is never on the screen (a day that earned $0 has no count).
        if (phone.TakingsCounting && DayClock.Instance.Earned > 0)
            Check(!phone.TonightSplitShown && !phone.ContentText().Contains("$" + DayClock.Instance.Earned),
                $"the takings still count up from $0 (not yet ${DayClock.Instance.Earned}), and nothing shows under them yet");
        else Note("the takings had already landed when the check first looked (a slow first frame): the count and the split's wait aren't checked");
        yield return Until(() => phone.ContentText().Contains("$" + DayClock.Instance.Earned), 3f, "the takings count up to the day's figure");
        Check(!phone.TakingsCounting || !phone.ContentText().Contains("$" + DayClock.Instance.Earned),
            "...and they have landed the moment the figure is the day's (never \"still counting\" at the total)");
        if (guestsPaid > 0) yield return Until(() => phone.TonightSplitShown, 2f, "...and as they land, the split comes up under them");
        yield return Settle();
        string tonight = phone.ContentText();
        // 7 Nov 2026 (ONE BAR ON EVERY PAGE): no tab bar on any page (it was "no tab bar on Tonight": the apps had one).
        Check(NoTabBar(), "no tab bar (on no page: the bar of app tiles is every page's bottom)");
        Looking("Tonight's scroll range");
        Check(phone.ScrollRange <= .5f, $"nothing to scroll ({phone.ScrollRange:0} over)");
        Check(WithinBudget(out string budget), "within the budget: " + budget);
        // 7 Nov 2026: the weekday in title case ("Wednesday · Day 3"; it was in capitals: his 19 Oct standard, no label in capitals).
        Check(tonight.Contains(Weekdays.Label(day)) && !tonight.Contains(Weekdays.Label(day).ToUpperInvariant())
              && tonight.Contains("$" + DayClock.Instance.Earned) && tonight.Contains("earned today"),
            $"the day (\"{Weekdays.Label(day)}\", in title case), and what it earned");
        if (guestsPaid > 0)
        {
            Check(phone.TonightSplit == splitLine && tonight.Contains(splitLine),
                $"the café's guests paid ${guestsPaid}: under it, what Ace's own work earned apart from them (\"{splitLine}\")");
            Check(phone.TonightSplitWords == SplitWords && WordBudget.Words(splitLine) == SplitWords,
                $"...{phone.TonightSplitWords} words, counted in Tonight's words (the budget's room for it: exactly {SplitWords})");
            Check(SplitPlaced(out string placed), "...in its place: " + placed);
        }
        else Check(phone.TonightSplit.Length == 0 && !tonight.Contains("from café guests"), "no guests paid tonight: no split line");
        // 29 Nov 2026 (the phone says it): the count that explains the guests' money, beside it.
        bool guestsFine = GuestsRight(true, out string guestsSay);
        Check(guestsFine && phone.TonightGuestsWords == (guestsPaid > 0 ? GuestsWords : 0),
            $"the guests' count and the seats beside the guests' money: {guestsSay}; {phone.TonightGuestsWords} of Tonight's words");
        Check(rep.EarnedStarToday && tonight.Contains("New star!"), "a new star, in gold");
        Check(tonight.Contains($"{rep.ReviewCount} reviews today") && tonight.Contains(ReputationRecap.Signed(rep.TodayChange) + " reputation"),
            "how many reviews, and the reputation they made");
        // The star bar (N047: "It needs to say one, two, three, how many stars?").
        Check(StarBarRight(rep, "Stars", true, out string bar), "the star bar: " + bar);
        // 29 Nov 2026 (the evening's promise): a star landed today, so the card names what arrives in the morning.
        bool promiseFine = PromiseRight(rep, out string promiseSay, out string promiseOnStarEvening);
        Check(promiseFine, "under the star bar, what the new star brings in the morning: " + promiseSay);
        List<ReviewCard> picks = ReputationLedger.PickCards(rep.Cards);
        Check(picks.Count >= 1 && picks.Count <= 3 && phone.TonightLines == picks.Count && picks.All(p => tonight.Contains(p.line) && tonight.Contains(p.name)),
            $"the {picks.Count} review lines worth reading (the best, the worst, a regular's), each with its name");
        Check(picks.All(p => tonight.Contains(RecapPhone.VerdictWord(p.review))) && VerdictsUnder("Review line") == picks.Count
              && StarsUnder("Review line") == 0,
            $"each says its verdict in words ({string.Join(", ", picks.Select(p => RecapPhone.VerdictWord(p.review)))}), with no stars on a review");
        // 29 Nov 2026 (the phone says it): a review is worth points, and its tag says them.
        bool tagsFine = TagsRight("Review line", picks.Select(p => p.review).ToList(), out string tagsSay, out _);
        Check(tagsFine, "every review line's tag ends in its signed points (\"Fine\" alone): " + tagsSay);
        // No More (N049: "So we'll press More, which I don't like"), and no sentence a badge says instead (his D6: icons, not
        // sentences): the notebook's line is Notes' number, the low stock the Shop's "!".
        Check(phone.ContentButton("more") == null && !tonight.Contains("More") && !tonight.Contains("Low on") && CountNamed("Notebook line") == 0,
            "no More, no notebook line and no low-stock line on the home: Notes' number and the Shop's \"!\" say them");
        // The dock: five tiles, each on the phone, clickable, named, wearing the evening's badge. Notes' number is the lines new
        // today as Notes shows them (a fact said twice today is one line, as the rows' "N new" count it), counted here person by
        // person; with no twin learned today it is simply the facts learned today.
        int learnedToday = saves.Notebook.LearnedOn(day).Count;
        int fresh = NotebookRecap.People(saves.Notebook).Sum(p => RecapPhone.NotesOf(p, saves.Notebook, day).Count(l => l.fresh));
        Check(fresh <= learnedToday && (fresh == learnedToday || saves.Notebook.LearnedOn(day).Any(f => NotebookEntries.Twin(f.id).Length > 0)),
            $"Notes' number: {fresh} new line(s) from the {learnedToday} fact(s) learned today");
        barRep = rep;
        barStock = stock;
        barFresh = fresh;
        barDay = day;
        Check(BarRight(out string dockSays), "the bar on the home: " + dockSays);
        Check(phone.Bounces == 0, $"no hop on an evening after the first (Day {day}: {phone.Bounces} tiles hopped)");
        Check(Fits(), "every line fits the phone's width");
        // 1 Nov 2026 (his playtest, N104: "Why does Grace have an icon and then on top Grace doesn't have an icon?"): one person, one
        // picture. Every review line wears its person's picture when they have one (else the lettered disc). (The notebook line,
        // held to the same rule since 1 Nov, is gone with the home screen: 2 Nov 2026.)
        var faces = new Dictionary<string, string>();
        List<string> wrongFaces = FacesBroken("Review line", picks.Select(p => p.name), faces);
        Check(wrongFaces.Count == 0 && faces.Count > 0,
            $"one picture per person on Tonight: {string.Join(", ", faces.Select(f => f.Key + " " + FaceWords(f.Value)))}" +
            (wrongFaces.Count > 0 ? "; wrong: " + string.Join("; ", wrongFaces) : ""));
        yield return Photo("01-tonight");

        // ---------- Tonight's split on two made-up evenings, then the evening's own again ----------
        // The day's figures are put back the way the game restores a recap at closing (DayClock.RestoreRecap: no day-end
        // events, nothing saved); the phone is built again from them. The reviews, notes and stock stay the evening's own.
        DayClock clock = DayClock.Instance;
        RecapSaveData own = clock.CaptureRecap();
        int wordsOwn = phone.TonightWords, guestsWordsOwn = phone.TonightGuestsWords;
        float cardOwn = CardHeight("Tonight");
        // 1. The café's guests paid nothing: no line, no room taken.
        RecapSaveData none = clock.CaptureRecap();
        none.earned = Mathf.Max(0, own.earned - own.patronIncome);
        none.patronIncome = 0;
        clock.RestoreRecap(none);
        phone.RebuildNow();
        yield return null;
        yield return Settle();
        string noGuests = phone.ContentText();
        Check(phone.TonightSplit.Length == 0 && TextNamed("Takings split") == null && !noGuests.Contains("from café guests") && !noGuests.Contains("from your work"),
            $"an evening the café's guests paid nothing (${none.earned}, all of it Ace's own work): no split line");
        Check(own.patronIncome <= 0 || CardHeight("Tonight") < cardOwn - 10f,
            $"...and no gap where it would be (the card {CardHeight("Tonight"):0} px tall, {cardOwn:0} with the line)");
        // 24 Oct 2026 (Days): the thrift lines ("Sold ...", "Tomorrow: ...") bring exactly their own words of room (ThriftRoom).
        Check(phone.TonightWords <= WordBudget.ClosingScreen + ThriftRoom && (own.patronIncome <= 0 || phone.TonightWords == wordsOwn - SplitWords - guestsWordsOwn),
            $"...{phone.TonightWords} words: within the rule's {WordBudget.ClosingScreen}{(ThriftRoom > 0 ? $" and the thrift lines' {ThriftRoom}" : "")}, no room added" +
            (own.patronIncome > 0 ? $" (exactly {SplitWords} fewer than with the split, and the guests' count's {guestsWordsOwn})" : ""));
        bool noGuestsFine = GuestsRight(true, out string noGuestsSay);
        Check(noGuestsFine && phone.TonightGuests.Length == 0, "...and no guests' count either: " + noGuestsSay);
        Looking("the made-up evening's scroll range");
        Check(phone.ScrollRange <= .5f && Fits(), "...still one screen, every line fitting");
        yield return Photo("01c-tonight-no-guests");
        // 2. Every dollar from the guests, nobody served (the first hour's Day 1 read "$65 earned today").
        RecapSaveData allGuests = clock.CaptureRecap();
        allGuests.earned = 65;
        allGuests.patronIncome = 65;
        allGuests.tips = 0;
        allGuests.ordersCompleted = allGuests.repairs = allGuests.drinks = allGuests.peopleServed = 0;
        allGuests.perfect = allGuests.good = allGuests.passable = 0;
        clock.RestoreRecap(allGuests);
        phone.RebuildNow();
        yield return null;
        yield return Settle();
        string zero = RecapPhone.TakingsSplit(65, 65);
        Check(zero == "$0 from your work · $65 from café guests" && phone.TonightSplit == zero && phone.ContentText().Contains(zero)
              && phone.ContentText().Contains("$65") && phone.TonightSplitShown,
            $"an evening every dollar came from the guests: \"{zero}\" under the $65 (shown at once: the count had landed)");
        Check(SplitPlaced(out string placedZero), "...in its place: " + placedZero);
        bool allGuestsFine = GuestsRight(true, out string allGuestsSay);
        Check(allGuestsFine, "...and the guests' count beside it: " + allGuestsSay);
        Check(WithinBudget(out string budgetZero) && phone.TonightWords == wordsOwn + (own.patronIncome > 0 ? 0 : SplitWords + GuestsWords),
            "...within the budget: " + budgetZero);
        Looking("the made-up evening's scroll range");
        Check(phone.ScrollRange <= .5f && Fits(), "...still one screen, every line fitting");
        yield return Photo("01d-tonight-all-from-the-guests");
        // The evening's own again.
        clock.RestoreRecap(own);
        phone.RebuildNow();
        yield return null;
        yield return Settle();
        Check(clock.Earned == own.earned && clock.PatronIncome == own.patronIncome && phone.TonightSplit == splitLine
              && phone.ContentText().Contains("$" + own.earned) && phone.TonightWords == wordsOwn,
            $"...and the evening's own again (${own.earned}, ${own.patronIncome} of it from the guests)");

        // Before the first star, Tonight says what it still needs (playtest 4: "no stars yet" said nothing about it). A
        // made-up evening with no star yet, shown with the phone's Preview (as Fixit Fidget > Reputation > Preview does),
        // then the evening's own again. 2 Nov 2026: the star bar says it, in reputation ("2 / 5 reputation"; N053a read "3 to go"
        // as days), with no star gold and its fill a share of the first segment.
        int first = ReputationRules.StarThresholds[0];
        int few = Mathf.Max(0, first - 3);
        var noStarYet = new ReputationLedger();
        noStarYet.Restore(few, 0, day, false, null);
        phone.Preview(noStarYet);
        yield return null;
        yield return Settle();
        string noStarText = phone.ContentText();
        string needs = RecapPhone.StarLine(0, few);
        bool noStarBarRight = StarBarRight(noStarYet, "Stars", false, out string noStarBar);
        Check(needs == $"{few} / {first} reputation" && noStarText.Contains(needs) && !noStarText.Contains("New star!") && noStarBarRight,
            $"with no star yet, the star bar says what the first one needs (\"{needs}\"): {noStarBar}");
        WithinBudget(out string starless);
        Note($"that screen has {starless}");
        // 29 Nov 2026 (the evening's promise): no star landed, so the card names what the next star brings, in other words than
        // the star evening's.
        bool plainFine = PromiseRight(noStarYet, out string plainSay, out string promiseOnPlainEvening);
        Check(plainFine && FirstWords(promiseOnPlainEvening, 2) != FirstWords(promiseOnStarEvening, 2),
            $"on a plain evening, what the next star brings: {plainSay}; it begins \"{FirstWords(promiseOnPlainEvening, 2)}\", " +
            $"the star evening's \"{FirstWords(promiseOnStarEvening, 2)}\"");
        yield return Photo("01b-tonight-before-the-first-star");
        // 29 Nov 2026 (the café then and now): the same plain evening with one picture only (no card: it takes two), then the
        // evening's own (a star evening) with two, then none.
        yield return ThenAndNow(noStarYet, day);
        Check(phone.Current == RecapPhone.App.Tonight && phone.ContentText().Contains("New star!"), "...and back to the evening's own");

        // ---------- the Café tile's "!" whenever the café can grow (29 Nov 2026, the phone says it) ----------
        yield return CafeBadgeGrows(till, day);

        // ---------- one press from the home (2 Nov 2026; N048, "I'm not gonna know that I could be able to franchise") ----------
        // Every app on the bar opens in one press of its tile. 7 Nov 2026 (ONE BAR ON EVERY PAGE; his: "i like how the logos or apps
        // look now on the phone but still see it change whenever we move to a different page"): the bar stays on the app, in the same
        // place, its tile lit (it went for a tab bar until today); "‹ Tonight" brings the home back from Franchise, 1 from the Shop
        // and Notes. The Café opens Arrange from the home and from the Shop, and leaving Arrange brings the phone back on the page
        // it was opened from (CafeInOnePress).
        foreach (RecapPhone.App app in new[] { RecapPhone.App.Franchise, RecapPhone.App.Shop, RecapPhone.App.Notes })
        {
            yield return Settle();
            Button tile = phone.DockTile(app);
            Check(tile != null && Clickable(tile), $"the {phone.LabelOf(app)} tile can be clicked (nothing covers it; on top: {LastHit})");
            Click(tile);
            yield return null;
            yield return Settle();
            bool barFine = BarRight(out string barOn);   // first: an out after a short-circuit && would be CS0165
            Check(phone.Current == app && barFine, $"...one press opens {phone.LabelOf(app)}, the bar still under it: {barOn}");
            if (app == RecapPhone.App.Franchise) yield return HomeByTheBackLink();
            else yield return PressKey(Key.Digit1, RecapPhone.App.Tonight, "...and 1 brings the home back");
        }
        yield return CafeInOnePress(RecapPhone.App.Tonight);
        yield return CafeInOnePress(RecapPhone.App.Shop);
        yield return Settle();
        Button reviewsTile = phone.DockTile(RecapPhone.App.Reviews);
        Check(reviewsTile != null && Clickable(reviewsTile), $"the Reviews tile can be clicked (on top: {LastHit})");
        Click(reviewsTile);
        yield return null;
        yield return Settle();
        bool reviewsBarFine = BarRight(out string barOnReviews);
        Check(phone.Current == RecapPhone.App.Reviews && reviewsBarFine,
            "one press of the Reviews tile opens Reviews, the bar under it: " + barOnReviews);

        // ---------- Reviews ----------
        string reviews = phone.ContentText();
        Check(rep.Cards.Count == 5 && phone.ReviewCardsShown == rep.Cards.Count, $"a card for every review ({phone.ReviewCardsShown} of {rep.Cards.Count})");
        // 16 Nov 2026 (round 1, hole B6; 15 Nov's 02-reviews: "5 reviews" and "+2 reputation" on the money card's tiles, then "Today:
        // 5 new reviews" with a "+2 reputation" tag right under them): each fact once. The money card's tiles say how many (unless a
        // find sold tonight: then the summary's heading does) and the reputation; the summary under them says neither again.
        DayClock reviewsDay = DayClock.Instance;
        bool findSoldTonight = reviewsDay != null && reviewsDay.DayOver && ThriftShelf.SoldFor(reviewsDay.Day) > 0;
        string signedRep = ReputationRecap.Signed(rep.TodayChange);
        string countHeading = $"Today: {rep.ReviewCount} new review{(rep.ReviewCount == 1 ? "" : "s")}";
        bool summaryHeadRight = findSoldTonight ? reviews.Contains(countHeading)
                                                : reviews.Contains(RecapPhone.SummaryHeading) && !reviews.Contains(countHeading);
        bool noRepTag = !reviews.Contains(signedRep + " reputation");
        Check(summaryHeadRight && noRepTag,
            $"the summary says each fact once: headed \"{(findSoldTonight ? countHeading : RecapPhone.SummaryHeading)}\" " +
            $"({(findSoldTonight ? "a find sold, so the tiles don't count the reviews" : "the count is the money card's tile")}){(summaryHeadRight ? "" : " - NOT so")}, " +
            $"and no \"{signedRep} reputation\" tag beside it (the tile says it){(noRepTag ? "" : " - the tag is still drawn")}");
        int newest = rep.Cards.Count > 0 ? reviews.IndexOf(rep.Cards[rep.Cards.Count - 1].line, StringComparison.Ordinal) : -1;
        int oldest = rep.Cards.Count > 0 ? reviews.IndexOf(rep.Cards[0].line, StringComparison.Ordinal) : -1;
        Check(newest >= 0 && oldest > newest, "newest first");
        Check(rep.Cards.All(c => reviews.Contains(RecapPhone.VerdictWord(c.review))) && VerdictsUnder("Review") == rep.Cards.Count
              && StarsUnder("Review") == 0, "every card says its verdict in words, in its colour, with no stars on a review");
        // 2 Nov 2026: the day's lesson (Franchise's "What changed today" until the Franchise picture), under the bars.
        string lesson = ReputationRecap.Lesson(rep.Cards);
        Check(lesson.Length > 0 && reviews.Contains(lesson) && reviews.IndexOf(lesson, StringComparison.Ordinal) > reviews.IndexOf("Never again", StringComparison.Ordinal),
            $"the day's lesson, under the bars (\"{lesson}\")");
        Check(RecapPhone.VerdictOrder.All(v => reviews.Contains(RecapPhone.VerdictWord(v))) && StarsUnder("Summary") == 0,
            "the summary has a bar for each verdict, by name (Loved it ... Never again)");
        Check(reviews.Contains("regular") && reviews.Contains("a walk-in") && !reviews.Contains("Walk-in 2"),
            "a regular is tagged, and a walk-in signs \"a walk-in\"");
        Check(reviews.IndexOf("average", StringComparison.OrdinalIgnoreCase) < 0, "no average anywhere");
        yield return Settle();   // Reviews slid in and its rows arrived: the lines' places are read where they come to rest
        // 7 Nov 2026 (DETAILS AS PICTURES; his 6 Nov: "Details... It looks very, very ugly. Just a bunch of words"): the money card is
        // the day's figure and four pictured tiles, always shown (until today the takings, a split sentence and a Details button over
        // twelve label-and-number rows). What Ace's work earned apart from the guests is its first two tiles now.
        Check(MoneyCardRight(rep, day, out string moneyCard), "the money card: " + moneyCard);
        // 29 Nov 2026 (the phone says it): the guests' count under the guests' tile; every card's tag with its points, adding up.
        bool guestsOnReviews = GuestsRight(false, out string guestsOnReviewsSay);
        Check(guestsOnReviews, "the guests' count and the seats, once, by the guests' money: " + guestsOnReviewsSay);
        bool cardTagsFine = TagsRight("Review", rep.Cards.Reverse().Select(c => c.review).ToList(), out string cardTagsSay, out int pointsSum);
        Check(cardTagsFine && rep.Cards.Count > 0 && pointsSum == rep.TodayChange,
            $"every review card's tag ends in its signed points: {cardTagsSay}; they add up to {ReputationRecap.Signed(pointsSum)}, " +
            $"the day's {ReputationRecap.Signed(rep.TodayChange)} reputation");
        Check(phone.ContentButton("details") == null && !reviews.Contains("Closing till") && !reviews.Contains("People served")
              && !reviews.Contains("Passable") && !reviews.Contains("from café guests"),
            "...no Details button, none of its rows' words (\"People served\", \"Closing till\", the grades), no split sentence");
        // 3.13, ONE NUMBER (his Day 1: the card said $300, the find's $55 counted in, and Details "Earned today $245"): an evening like
        // his through the card's own tiles. The work and the guests are the day's $245, the find its $55; the money adds up to $300.
        List<(string picture, string number, string word)> hisDay1 = RecapPhone.MoneyTiles(245, 20, 55, 4, 3);
        int hisSum = MoneyOf(hisDay1);
        Check(hisSum == 300 && hisDay1.Count == 4 && hisDay1[0].number == "$225" && hisDay1[1].number == "$20"
              && hisDay1[2].word == "finds" && hisDay1[2].number == "$55" && hisDay1[3].number == "+3",
            $"his Day 1 through the tiles (3.13): {string.Join(", ", hisDay1.Select(t => t.number + " " + t.word))}: the money adds up to " +
            $"${hisSum}, the card's $300 (245 earned, 55 from the find)");
        Check(Fits(), "every line fits the phone's width");
        // 1 Nov 2026 (N104): the same rule on every review card (Grace's picture, a walk-in's lettered disc).
        var cardFaces = new Dictionary<string, string>();
        List<string> wrongCards = FacesBroken("Review", rep.Cards.Select(c => c.name), cardFaces);
        Check(wrongCards.Count == 0 && cardFaces.Count > 0,
            $"one picture per person on every review card: {string.Join(", ", cardFaces.Select(f => f.Key + " " + FaceWords(f.Value)))}" +
            (wrongCards.Count > 0 ? "; wrong: " + string.Join("; ", wrongCards) : ""));
        yield return Photo("02-reviews");
        // (Details' two photos and three checks went on 7 Nov 2026 with its button: the money card above is its pictures.)

        // ---------- the badges (their truth; the bar's tiles wore the same above, on every page: BarRight) ----------
        Check(rep.EarnedStarToday && phone.BadgeShowing(RecapPhone.App.Franchise) && phone.BadgeIsStar(RecapPhone.App.Franchise)
              && phone.BadgeText(RecapPhone.App.Franchise) == "",
            "Franchise wears a star (his D6: \"a star on Franchise the day a star lands\"): a star was earned today");
        Check(stock.BeansLow && phone.BadgeShowing(RecapPhone.App.Shop) && phone.BadgeText(RecapPhone.App.Shop) == "!",
            "Shop has a \"!\": the beans are low");
        Check(fresh > 0 && phone.BadgeText(RecapPhone.App.Notes) == (fresh > 9 ? "9+" : fresh.ToString()),
            $"Notes shows how many lines are new today ({fresh})");
        // 29 Nov 2026: the Café's "!" is Day 1's first table, or an evening the café can grow (worked out here: CafeGrowsHere).
        bool cafeGrows = CafeGrowsHere(out string cafeWhy);
        Check(!phone.BadgeShowing(RecapPhone.App.Reviews) && !phone.BadgeShowing(RecapPhone.App.Tonight)
              && phone.BadgeShowing(RecapPhone.App.Cafe) == ((day == 1 && phone.FirstTableBadge) || cafeGrows),
            $"Reviews and Tonight have no badge; the Café's is {(phone.BadgeShowing(RecapPhone.App.Cafe) ? "\"!\"" : "bare")} ({cafeWhy})");

        // ---------- switching apps by key ----------
        yield return PressKey(Key.E, RecapPhone.App.Franchise, "E opens the next app (Franchise)");
        yield return Settle();   // the picture's places are read where they come to rest
        // 7 Nov 2026: by a key too, the bar's plate goes with the app (it slid from Reviews' tile to Franchise's).
        Check(BarRight(out string barByKey), "...the bar under it, Franchise's tile lit now: " + barByKey);
        string franchise = phone.ContentText();
        // 2 Nov 2026 (his D11, after N053: "I'm clueless what that part means"): the goal as a picture, his line under it; nothing of
        // the old tab (HQ's requests, "22 to go" that he read as days, the fee). 16 Nov 2026 (the quest round): the picture is HQ's
        // road (San Francisco with its stars, Seattle next, two to come, HQ), and the star bar under it went: the quest's card counts
        // the next star (HQ's ladder, its rungs the stars' own names), so the reputation is said once on the page, there.
        Check(HqRoadRight(rep, out string picture), "Quests opens on HQ's road: " + picture);
        Check(RecapPhone.FranchiseLine == "Five stars, and HQ backs a second Ace's." && franchise.Contains(RecapPhone.FranchiseLine),
            $"...and its one line, his words, with Seattle on the road (\"{RecapPhone.FranchiseLine}\")");
        Check(franchise.Contains("New star!"), "…\"New star!\" on the day one is earned");
        QuestStep rung = Quests.Next(Quests.Find(Quests.SecondAces));
        int barMarks = phone.Viewport.GetComponentsInChildren<Transform>(false).Count(x => x.name.StartsWith("Bar star ", StringComparison.Ordinal));
        Check(rung != null && rung.id == Quests.StepStar(rep.StarsEarned + 1) && franchise.Contains(rung.words) && franchise.Contains(Quests.CountWords(rung))
              && Quests.CountWords(rung) == $"{rep.Reputation} / {ReputationRules.StarThresholds[rep.StarsEarned]}" && barMarks == 0,
            $"...the reputation said once, on the quest's next rung: \"{(rung != null ? rung.words + " " + Quests.CountWords(rung) : "none")}\" (no star bar on the page: {barMarks} bar stars)");
        Check(!franchise.Contains("REQUESTS FROM HQ") && !franchise.Contains("to go") && !franchise.Contains("fee to save") && !franchise.Contains("WHAT CHANGED TODAY"),
            "...and nothing of the old tab: no requests, no \"to go\", no fee");
        Check(Fits(), "every line fits the phone's width");
        // 29 Nov 2026 (what each star brings): every rung of HQ's ladder says it, here at the evening's own two stars.
        bool ladderFine = LadderRight(rep.StarsEarned, out string ladderSay);
        Check(ladderFine, $"HQ's ladder says what each star brings (at {rep.StarsEarned} stars): {ladderSay}");
        yield return Photo("04-franchise");
        yield return LadderAtNoneAndFive(day);

        yield return PressKey(Key.Q, RecapPhone.App.Reviews, "Q goes back (Reviews)");
        yield return PressKey(Key.Digit4, RecapPhone.App.Shop, "4 jumps to the fourth app (Shop)");
        yield return Settle();   // the tiles' places are read where they come to rest
        string shop = phone.ContentText();
        // 7 Nov 2026 (THE SHOP AS TILES; his 6 Nov: "I would prefer it to look like an actual shopping screen with apps, with icons.
        // The whole premise of phone, it should be less words and more pictures"): the till a chip by the title ("In the till: $199"
        // until today), then the tiles.
        string chip = TillChip();
        Check(chip == "$" + till.Money && !shop.Contains("In the till"), $"Shop: the till as a chip by its title (\"{chip}\", the till's ${till.Money})");
        Check(ShopTilesRight(stock, till, upgrades, out string tilesSay), "the Shop's tiles: " + tilesSay);
        // 2 Nov 2026 (his N056: "it just adds twenty... it needs to feel and have more logic"): two packs, each its own button, at
        // the price a drink's stock always had ($12 for 20 cups and $18 for 20 beans: $1.50 a drink, as $30 for 20 of each was).
        // 7 Nov 2026: each a tile named by its size ("20 cups", "1 kg beans"), the picture saying sleeve and bag; what's left under it.
        string cupsKey = RecapPhone.PackKey(ShopInventory.Pack.Cups), beansKey = RecapPhone.PackKey(ShopInventory.Pack.Beans);
        Button cupsPack = phone.ContentButton(cupsKey), beansPack = phone.ContentButton(beansKey);
        string cupsName = stock.PackShortName(ShopInventory.Pack.Cups), beansName = stock.PackShortName(ShopInventory.Pack.Beans);
        Check(TileWords(cupsKey, "Name") == cupsName && TileWords(beansKey, "Name") == beansName
              && (stock.RestockAdds != 20 || cupsName == "20 cups" && beansName == "1 kg beans")
              // 7 Nov 2026 (Round 5, T; his D14 A): what's left is the two numbers, the HUD chip's own ("Machine 2" over "Shelf 27").
              && TileWords(cupsKey, "Line") == stock.StockLines(ShopInventory.Pack.Cups) && TileWords(beansKey, "Line") == stock.StockLines(ShopInventory.Pack.Beans)
              && PriceOn(cupsPack) == "$" + stock.PackCost(ShopInventory.Pack.Cups) && PriceOn(beansPack) == "$" + stock.PackCost(ShopInventory.Pack.Beans)
              && stock.PackCost(ShopInventory.Pack.Cups) + stock.PackCost(ShopInventory.Pack.Beans) == stock.RestockCost
              && !shop.Contains("A sleeve of") && !shop.Contains("Paper cups") && !shop.Contains("Coffee beans") && !shop.Contains("Packs go on"),
            $"the two packs as tiles: \"{cupsName}\" ({TileWords(cupsKey, "Line").Replace("\n", " / ")}) {PriceOn(cupsPack)} and \"{beansName}\" ({TileWords(beansKey, "Line").Replace("\n", " / ")}) " +
            $"{PriceOn(beansPack)} (together the old ${stock.RestockCost}); no rows' words");
        // The low beans: the Shop's "!" on their own tile (it points at the thing to buy), and no low-stock box.
        Check(stock.BeansLow && TileBadged(beansKey) && TileBadged(cupsKey) == stock.CupsLow && !shop.Contains("Low on"),
            $"the low beans wear the Shop's \"!\" on their tile ({(TileBadged(beansKey) ? "it does" : "it DOESN'T")}; the cups' {(TileBadged(cupsKey) ? "too" : "not")}), no low-stock box");
        // 2 Nov 2026 (his N106: "I don't understand why we're doing this"): the find said why in a line. 7 Nov 2026 (his 6 Nov: fewer
        // words): its tile says it in numbers, what it sells for, over what it costs.
        ThriftShelf shelf = ThriftShelf.Instance;
        string findPrice = PriceOn(phone.ContentButton("thrift"));
        ThriftShelf.Offer find = null;
        bool offered = shelf != null && shelf.TomorrowsOffer(out find);
        if (offered)
            Check(TileWords("thrift", "Name") == "Thrift " + find.thing && TileWords("thrift", "Line") == "sells $" + find.sale
                  && findPrice == (find.bought ? "Bought" : find.buy > 0 ? "$" + find.buy : "Free") && !shop.Contains("Junk Ace fixes"),
                $"tomorrow's find: \"{TileWords("thrift", "Name")}\", \"{TileWords("thrift", "Line")}\" (the why, in numbers), {findPrice}");
        else if (shelf != null && shelf.Find != null)
            Check(TileWords("thrift", "Line") == RecapPhone.FindWaitsLine && findPrice == RecapPhone.FindWaitsPrice,
                $"today's find still on the shelf: \"{TileWords("thrift", "Line")}\", \"{findPrice}\"");
        else Note("no thrift find on offer this evening: the find's tile isn't checked here");
        Check(shop.IndexOf("parts", StringComparison.OrdinalIgnoreCase) < 0 && shop.IndexOf("tonight", StringComparison.OrdinalIgnoreCase) < 0,
            "no repair parts and no \"find some tonight\" yet (they come with the break-ins)");
        int rows = phone.ShopTileKeys.Count(k => k.StartsWith("upgrade:", StringComparison.Ordinal));
        int priced = phone.ContentButtons.Count(b => b != null && phone.ContentButton("upgrade:" + UpgradeName(b)) == b);
        int catalogue = upgrades.Catalogue.Count(d => d != null);
        Check(rows == catalogue && priced == catalogue, $"a tile for every upgrade, each with its price ({rows} tiles and {priced} prices of {catalogue})");
        Check(BarRight(out string barOnShop), "the bar under the Shop: " + barOnShop);
        Check(Fits(), "every line fits the phone's width");
        yield return Photo("05-shop");
        // 29 Nov 2026 (the phone says it): an upgrade says what it does, in the header, while its tile is pointed at.
        yield return ShopSaysRight(upgrades);

        // ---------- the motion (23 Oct 2026): a switch's timing, a photo mid-motion, a press during a switch ----------
        yield return TheMotion();

        // ---------- a tile from another app (7 Nov 2026: it was the tab bar's tab); Notes as a list ----------
        yield return Settle();
        Check(Clickable(phone.DockTile(RecapPhone.App.Notes)), $"on the Shop, the bar's Notes tile can be clicked (on top: {LastHit})");
        Click(phone.DockTile(RecapPhone.App.Notes));
        yield return null;
        yield return Settle();
        bool notesBarFine = BarRight(out string barOnNotes);
        Check(phone.Current == RecapPhone.App.Notes && notesBarFine,
            "clicking it opens Notes straight from the Shop, the bar under it: " + barOnNotes);
        string notes = phone.ContentText();
        List<NotebookPerson> people = NotebookRecap.People(saves.Notebook);
        Check(people.Count > 0 && phone.PeopleListed == people.Count && people.All(p => notes.Contains(p.name)), $"Notes lists everyone ({people.Count}), one line each");
        // 2 Nov 2026: the row's fact is the newest Notes would show (nothing lapsed, a twin once), today's if there is one.
        Check(people.All(p => RecapPhone.NotesRowFact(p, saves.Notebook, day) == null
                              || notes.Contains(NotebookRecap.Sentence(RecapPhone.NotesRowFact(p, saves.Notebook, day).text))),
            "each line is the latest thing known about them (today's if there is one)");
        Check(phone.OpenPerson == "" && Count(notes, NewMark) == 0 && notes.Contains(" new"), "nobody is open yet: what's new today is a count, not the facts");
        int sentences = people.Sum(p => p.facts.Count(f => notes.Contains(NotebookRecap.Sentence(f.text))));
        Check(sentences == people.Count, $"one fact a person on the list, not every fact ({sentences} for {people.Count}; the notebook has {saves.Notebook.Count})");
        yield return Settle();
        Check(Fits(), "every line fits the phone's width");
        yield return Photo("06-notes-list");
        NotebookPerson guessed = people.FirstOrDefault(p => p.facts.Any(f => f.sure == Notebook.Sureness.Hunch)) ?? people[0];
        yield return NotesPage(guessed, saves.Notebook, day, "07-notes-open", "the evening's");

        // ---------- the Notes page on his 1 Nov Grace (2 Nov 2026; N155: "this is just word vomit... I'm not reading all this") ----------
        // A made-up notebook holding what Grace's page held on his Day 3 (F2203-F2212): ten lines, one of them over ("Family reunion
        // tomorrow", her photo back) and two saying one thing (the guest's cups and his word on the cups), shown on the phone with
        // PreviewNotes (nothing saved), then the evening's own again. Eight lines, three at first.
        Notebook his = HisGracePage(day);
        phone.PreviewNotes(his);
        yield return null;
        yield return Settle();
        NotebookPerson grace = NotebookRecap.People(his).FirstOrDefault(p => p.who == NotebookEntries.GraceId);
        Check(grace != null && grace.facts.Count == 10, $"his Day 3 page, made up: Grace with {(grace != null ? grace.facts.Count : 0)} facts (10, as on F2209)");
        if (grace != null)
        {
            List<RecapPhone.NoteLine> lines = RecapPhone.NotesOf(grace, his, day);
            int cupsLines = lines.Count(l => l.fact.id == NightThings.GraceCups || l.fact.id == NotebookEntries.GossipGraceCups);
            RecapPhone.NoteLine cupsLine = lines.FirstOrDefault(l => l.fact.id == NightThings.GraceCups || l.fact.id == NotebookEntries.GossipGraceCups);
            // 7 Nov 2026 (Round 4, E; his n9 a): the two cups lines say different things now (Walter: where they are; the man: when
            // she's out cold), so both show, and the twin is gone from NotebookEntries.
            Check(NotebookEntries.GraceCupsThing == NightThings.GraceCups && string.IsNullOrEmpty(NotebookEntries.Twin(NotebookEntries.GossipGraceCups))
                  && cupsLines == 2 && cupsLine != null,
                $"the cups' two lines both show (Walter's where, his when): {cupsLines} line(s), first \"{(cupsLine != null ? cupsLine.fact.text : "")}\"");
            Check(lines.All(l => l.fact.id != "grace.reunion.date") && his.Knows("grace.reunion.date"),
                "\"Family reunion tomorrow\" is left out (her photo is back: it's over); the notebook still has it");
            Check(lines.Count == 9, $"nine lines of ten ({lines.Count}: one over; no twin since 7 Nov 2026)");
            yield return NotesPage(grace, his, day, "07b-notes-his-grace", "his 1 Nov");
        }
        phone.PreviewNotes(null);
        yield return null;
        string ownAgain = phone.ContentText();
        Check(phone.PeopleListed == people.Count && people.All(p => ownAgain.Contains(p.name)) && phone.OpenPerson == ""
              && people.All(p => RecapPhone.NotesRowFact(p, saves.Notebook, day) == null
                                 || ownAgain.Contains(NotebookRecap.Sentence(RecapPhone.NotesRowFact(p, saves.Notebook, day).text))),
            $"...and Notes is the evening's own again ({phone.PeopleListed} people, each with their latest line)");

        yield return PressKey(Key.RightArrow, RecapPhone.App.Tonight, "the right arrow wraps round to Tonight");
        yield return PressKey(Key.LeftArrow, RecapPhone.App.Notes, "the left arrow goes back to Notes");
        yield return PressKey(Key.Digit4, RecapPhone.App.Shop, "4 goes back to Shop");

        // ---------- buying: the packs, then an upgrade (2 Nov 2026: the restock is two packs, N056) ----------
        string labSave = Path.Combine(Application.persistentDataPath, CafeLab.SaveFileName);
        DateTime labBefore = File.Exists(labSave) ? File.GetLastWriteTimeUtc(labSave) : DateTime.MinValue;
        yield return Settle();   // Shop slid in: its buttons are clicked where they come to rest
        // The beans are low: the bag first. It adds the beans alone, for its own price.
        int cups = stock.Cups, beans = stock.Beans, money = till.Money, adds = stock.RestockAdds;
        int bagCost = stock.PackCost(ShopInventory.Pack.Beans), sleeveCost = stock.PackCost(ShopInventory.Pack.Cups);
        // Fix round 3 (his Mac's run of 2 Nov, 00:22: "the bag of beans can be bought" and "the sleeve of cups" FAILED): the lab,
        // not the game. Since Round 2 the packs sit one scroll below the Shop's first screen (the thrift card's why and the second
        // pack, 05-shop.jpg ends at "Coffee beans"), and the check raycast at buttons outside the app's window, which no player can
        // click. The buttons work: the same run bought both by click, and the pad scrolled to the bag and bought it with A. So
        // each pack is scrolled into view first, as a player would scroll to it (the phone's own RevealKey, as for the upgrade
        // below them since 20 Oct), and the click waits for the phone to be still.
        phone.RevealKey(RecapPhone.PackKey(ShopInventory.Pack.Beans));
        yield return null;
        yield return Settle();
        Button bag = phone.ContentButton(RecapPhone.PackKey(ShopInventory.Pack.Beans));
        Check(bag != null && phone.PriceInReach(RecapPhone.PackKey(ShopInventory.Pack.Beans)) && Clickable(bag), $"the bag of beans can be bought (${bagCost}, and nothing covers its button; on top: {LastHit})");
        Click(bag);
        yield return null;
        Check(stock.Beans == beans + adds && stock.Cups == cups && till.Money == money - bagCost,
            $"a bag adds {adds} beans and no cups for ${bagCost} (beans {stock.Beans}, cups {stock.Cups}, ${till.Money} left)");
        DateTime labAfter = File.Exists(labSave) ? File.GetLastWriteTimeUtc(labSave) : DateTime.MinValue;
        Check(labAfter > labBefore, "…saved at once (the lab save)");
        Check(!stock.CupsLow && !stock.BeansLow && !phone.BadgeShowing(RecapPhone.App.Shop) && phone.DockBadge(RecapPhone.App.Shop) == ""
              && !TileBadged(RecapPhone.PackKey(ShopInventory.Pack.Beans)) && !phone.ContentText().Contains("Low on"),
            "nothing is low now: the Shop's \"!\" is gone from the bar and from the bag's tile");
        // Then the sleeve: the cups alone. Scrolled to (above the bag, so most likely in view already), and read once the bag's
        // press has sprung back (fix round 3: the run read the sleeve's place while the bag still squished).
        cups = stock.Cups;
        beans = stock.Beans;
        money = till.Money;
        phone.RevealKey(RecapPhone.PackKey(ShopInventory.Pack.Cups));
        yield return null;
        yield return Settle();
        Button sleeve = phone.ContentButton(RecapPhone.PackKey(ShopInventory.Pack.Cups));
        Check(sleeve != null && phone.PriceInReach(RecapPhone.PackKey(ShopInventory.Pack.Cups)) && Clickable(sleeve), $"the sleeve of cups can be bought (${sleeveCost}; on top: {LastHit})");
        Click(sleeve);
        yield return null;
        Check(stock.Cups == cups + adds && stock.Beans == beans && till.Money == money - sleeveCost,
            $"a sleeve adds {adds} cups and no beans for ${sleeveCost} (cups {stock.Cups}, beans {stock.Beans}, ${till.Money} left)");
        DateTime sleeveSaved = File.Exists(labSave) ? File.GetLastWriteTimeUtc(labSave) : DateTime.MinValue;
        Check(sleeveSaved > labAfter, "…saved at once too");
        labAfter = sleeveSaved;

        UpgradeDefinition cheapest = upgrades.Catalogue.Where(d => d != null && upgrades.CanAfford(d)).OrderBy(d => d.CostAt(upgrades.LevelOf(d))).FirstOrDefault();
        Check(cheapest != null, "an upgrade is affordable (the sample day has the money for one)");
        if (cheapest != null)
        {
            int level = upgrades.LevelOf(cheapest), cost = cheapest.CostAt(level), before = till.Money;
            // 20 Oct: with the bigger type the Shop runs past the screen, so its last upgrade is scrolled into view first,
            // as a player would scroll to it (the phone's own RevealKey).
            phone.RevealKey("upgrade:" + cheapest.name);
            yield return null;
            yield return Settle();
            Button buy = phone.ContentButton("upgrade:" + cheapest.name);
            Check(buy != null && phone.PriceInReach("upgrade:" + cheapest.name) && Clickable(buy), $"{cheapest.upgradeName}'s button can be pressed (${cost})");
            labBefore = labAfter;
            // 29 Nov 2026: the pointer comes onto the tile before it clicks the price, as a mouse does (the header says its line).
            Point(ShopTile("upgrade:" + cheapest.name), true);
            yield return Frames(2);
            string saidBefore = phone.ShopSays;
            Click(buy);
            yield return null;
            Check(upgrades.LevelOf(cheapest) == level + 1 && till.Money == before - cost, $"buying {cheapest.upgradeName} takes it to level {level + 1} for ${cost}");
            Check((File.Exists(labSave) ? File.GetLastWriteTimeUtc(labSave) : DateTime.MinValue) > labBefore, "…saved at once");
            Button after = phone.ContentButton("upgrade:" + cheapest.name);
            string label = after != null ? after.GetComponentInChildren<TMP_Text>(true).text : "";
            // 7 Nov 2026: "Max" in title case at the last level (it was "MAX"), and the level as its tile's dots (it was "Lv.2").
            string expected = upgrades.IsMaxed(cheapest) ? RecapPhone.MaxWord : "$" + cheapest.CostAt(level + 1);
            int gold = DotsOn("upgrade:" + cheapest.name, "Level bought"), white = DotsOn("upgrade:" + cheapest.name, "Level to come");
            Check(gold == level + 1 && gold + white == Mathf.Max(1, cheapest.MaxLevel) && !phone.ContentText().Contains("Lv.")
                  && label == expected && after != null && phone.PriceInReach("upgrade:" + cheapest.name) == upgrades.CanAfford(cheapest),
                $"its tile shows the level as dots ({gold} gold of {gold + white}), and its price the next level's, greyed out of reach (\"{label}\")");
            // 29 Nov 2026 (the phone says it): after a buy the same place holds the same line (the pointer hasn't left the tile).
            yield return Frames(2);
            string wantSaid = (cheapest.description ?? "").Trim();
            Check(wantSaid.Length > 0 && saidBefore == wantSaid && phone.ShopSays == wantSaid && phone.ShopSaysKey == "upgrade:" + cheapest.name,
                $"the Shop's header said what {cheapest.upgradeName} does before the buy (\"{saidBefore}\") and still says it after (\"{phone.ShopSays}\")");
            Check(TillChip() == "$" + till.Money, $"the till's chip follows (\"{TillChip()}\")");
            // Bulk Restock (2 Nov 2026): the packs grow, at the same price (a sleeve of 25, a 1.25 kg bag). 7 Nov 2026: their tiles
            // say the new size ("25 cups", "1.25 kg beans").
            if (cheapest.type == UpgradeType.RestockSize)
            {
                int bigger = stock.RestockAdds;
                string beansNow = $"{(bigger / (float)ShopInventory.BeansPerKilo).ToString("0.##", System.Globalization.CultureInfo.InvariantCulture)} kg beans";
                Check(bigger > adds && TileWords(RecapPhone.PackKey(ShopInventory.Pack.Cups), "Name") == $"{bigger} cups"
                      && TileWords(RecapPhone.PackKey(ShopInventory.Pack.Beans), "Name") == beansNow && stock.PackShortName(ShopInventory.Pack.Beans) == beansNow
                      && stock.PackCost(ShopInventory.Pack.Beans) == bagCost && stock.PackCost(ShopInventory.Pack.Cups) == sleeveCost,
                    $"...and the packs are bigger at the same price: \"{bigger} cups\", \"{beansNow}\"");
            }
        }
        yield return Photo("08-shop-after-buying");

        // ---------- scrolling with W and S, on Reviews (five cards: longer than the window) ----------
        yield return PressKey(Key.Digit2, RecapPhone.App.Reviews, "2 jumps to Reviews");
        yield return Settle();
        Looking("Reviews' scroll range and place");
        Check(phone.ScrollRange > 1f, $"Reviews is longer than the phone's window ({phone.ScrollRange:0} to scroll)");
        float top = phone.ScrollOffset;
        yield return Hold(Key.S, .35f);
        yield return Settle();   // 23 Oct: the keys' scroll eases to a stop; read where it stops
        Looking("the scroll after S");
        float down = phone.ScrollOffset;
        if (down > top + 1f)
        {
            Check(true, $"S scrolls down ({top:0} to {down:0})");
            yield return Photo("09-reviews-scrolled");
            yield return Hold(Key.W, .6f);
            yield return Settle();
            Looking("the scroll after W");
            Check(phone.ScrollOffset < down && phone.ScrollOffset <= .5f, $"W scrolls back up to the top ({phone.ScrollOffset:0})");
        }
        else Note("S didn't reach the game (the Game view didn't have the keyboard?): scrolling by key not checked.");
        yield return PressKey(Key.Digit4, RecapPhone.App.Shop, "4 goes back to Shop");

        // ---------- a pad ----------
        yield return PadSteps(stock, till);

        // ---------- Close up, from Tonight ----------
        yield return PressKey(Key.Digit1, RecapPhone.App.Tonight, "1 goes back to Tonight");
        yield return Settle();
        Looking("Tonight's scroll range, again");
        Check(phone.Root.activeInHierarchy && phone.Current == RecapPhone.App.Tonight && NoTabBar() && phone.DockPlate == null
              && phone.BackLink == null && phone.ScrollRange <= .5f, "Tonight again: the phone up, no tab bar, nothing lit on the bar, nothing to scroll");
        Check(Clickable(phone.CloseButton), $"Close up can be clicked (nothing covers it; on top: {LastHit})");
        Click(phone.CloseButton);
        yield return Until(() => !RecapUI.Showing, 5f, "Close up for the night puts the phone away");
        yield return Until(() => NightCycle.Instance != null && NightCycle.Instance.Now == NightCycle.Phase.Night, 12f, "…and the night begins");
        yield return Seconds(1.6f);
        Check(!HudHidden(), "the HUD is back");
        yield return Photo("12-night-begins");
        // 23 Oct: every read above of the phone's look waited for it to be still (the one photo meant to be mid-motion aside).
        Check(looks > 0 && lookedMoving.Count == 0,
            $"nothing read a mid-motion position: {looks} reads of the phone's places, sizes, colours and photos, " +
            (lookedMoving.Count == 0 ? "all with the phone still" : $"{lookedMoving.Count} while it moved ({string.Join("; ", lookedMoving)})"));
        report.AppendLine();
        report.AppendLine(phone.Describe());
    }

    // ---------- the motion (23 Oct 2026; his note: "I want there to be a feeling, I want there to feel good") ----------

    // An app switch has settled within 0.25 s (its motion as the phone times it, and as seen here, three frames' grace for the
    // frame rate; since 7 Nov 2026 the bar's plate slides in that time too); one photo mid-motion for him (05b, the motion slowed
    // sixteen times so the frame is the one a player sees early in Shop's slide, its rows still arriving); and a press during a
    // switch acts on the first press (a tile clicked mid-slide, a card's button while its row arrives: a person in Notes, since
    // Details went). Nothing is bought: the till's money is the later checks'. Ends on Shop, still.
    IEnumerator TheMotion()
    {
        phone.Open(RecapPhone.App.Franchise);   // the app left of Shop
        yield return Settle();

        // E's way (Step): Shop slides in from the right as its rows arrive. The phone times its own motion (all of it begins this
        // frame); seen from here, it reads still within three frames of its end: its clock moves a frame at a time, this reads it
        // before the frame's last step, and the frame after Shop is built counts at most a 60th of a second of the motion
        // (RecapPhone.Now). So the grace is the three longest frames seen.
        phone.Step(1);
        float scheduled = phone.MotionLeft, began = Time.realtimeSinceStartup, longest = 0f;
        bool moved = !phone.Settled;
        while (!phone.Settled && Time.realtimeSinceStartup - began < 1f)
        {
            yield return null;
            longest = Mathf.Max(longest, Time.unscaledDeltaTime);
        }
        float took = Time.realtimeSinceStartup - began;
        Check(phone.Current == RecapPhone.App.Shop && moved && scheduled <= .25f + .001f && phone.Settled && took <= .25f + 3f * longest + .001f,
            $"an app switch settles within 0.25 s: Shop's slide and its rows take {scheduled:0.000} s, and the phone read still " +
            $"{took:0.000} s after the press (frames here up to {longest * 1000f:0} ms){(moved ? "" : "; it didn't move at all")}");

        // The photo: Franchise again, then Shop slowed sixteen times, photographed about 0.035-0.04 s into its motion (at 60 fps or
        // at 15: the half second waited here, and the photo's own frames): the app still sliding in from the right, its top rows
        // fading in and rising, the bar's plate on its way from Franchise's tile to the Shop's (7 Nov 2026: the tab's pill until then).
        phone.Step(-1);
        yield return Settle();
        phone.MotionScale = 1f / 16f;
        phone.Step(1);
        yield return Seconds(.5f);
        yield return Photo("05b-shop-sliding-in", moving: true);
        Check(shotMoving && phone.Current == RecapPhone.App.Shop,
            $"05b-shop-sliding-in: Shop photographed mid-motion (slowed sixteen times for the shot; {phone.MotionLeft:0.0} s of the slowed motion still to run)");

        // Still slowed, so the switches below are surely under way when pressed. A click on a tile mid-slide opens that app there
        // and then (the slide finishes at once).
        phone.Step(-1);
        yield return null;
        bool sliding = !phone.Settled;
        Click(phone.DockTile(RecapPhone.App.Notes));
        Check(sliding && phone.Current == RecapPhone.App.Notes && phone.ContentText().Contains("Press a name for everything"),
            "a press during a transition acts on the first press: the Notes tile clicked while Franchise slid in opens Notes at once");
        // A card's button while its row arrives (7 Nov 2026: a person in Notes; it was Reviews' Details, gone with its button): Notes'
        // rows are arriving after that press, and a person's row opens on the first click and closes on the second.
        yield return null;
        bool arriving = !phone.Settled;
        Notebook book = SaveManager.Instance != null ? SaveManager.Instance.Notebook : null;
        NotebookPerson someone = book != null ? NotebookRecap.People(book).FirstOrDefault() : null;
        Button row = someone != null ? phone.ContentButton("person:" + someone.who) : null;
        Click(row);
        bool opened = someone != null && phone.OpenPerson == someone.who;
        if (someone != null) Click(phone.ContentButton("person:" + someone.who));
        Check(arriving && row != null && opened && phone.OpenPerson == "",
            $"...and a press on a card while its row arrives acts at once too ({(someone != null ? someone.name : "nobody")}'s row opens them; a second press closes them)");

        phone.MotionScale = 1f;
        phone.Open(RecapPhone.App.Shop);
        yield return Settle(1f);
        Check(phone.Settled && phone.Current == RecapPhone.App.Shop, "...and back on Shop at full speed, the phone still within a second");
    }

    // 23 Oct: the pad's ring sits exactly on its button once the phone is still: its middle on the button's middle, and 9 canvas
    // units bigger (RecapPhone's RingPad, half either side), each within half a pixel. What it found goes in what, either way.
    bool RingOn(GameObject target, out string what)
    {
        Looking("the ring around " + Name(target));
        RectTransform ring = phone.FocusRing;
        if (target == null || ring == null || !ring.gameObject.activeInHierarchy)
        {
            what = $"no ring on screen, or nothing selected ({Name(target)})";
            return false;
        }
        Rect r = ScreenRect(ring), b = ScreenRect((RectTransform)target.transform);
        float pad = 9f * phone.Root.transform.lossyScale.x;
        float off = Vector2.Distance(r.center, b.center), dw = r.width - b.width - pad, dh = r.height - b.height - pad;
        what = $"{off:0.0} px from its middle, its margin {dw:+0.0;-0.0;0} px wide and {dh:+0.0;-0.0;0} px tall of {pad:0.0} px";
        return off <= .5f && Mathf.Abs(dw) <= .5f && Mathf.Abs(dh) <= .5f;
    }

    // A virtual pad, added for these steps and removed after: LB/RB switch apps, the pad's hint, the gold ring, the D-pad up from
    // Close up onto the bar and into the app, A to buy, down to the bar and along it, A on the Café tile and ○ out of Arrange (back
    // on the Shop, not home), A on a tile, the right stick to scroll, ○ home (7 Nov 2026), and the home's bar.
    IEnumerator PadSteps(ShopInventory stock, ShopEconomy till)
    {
        // The keyboard lets go of everything first: W, S and the arrows also move the UI's selection, and a key the
        // game still thinks is down (its release lost while the editor wasn't in front) would fight the D-pad.
        if (Keyboard.current != null) { InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState()); yield return null; yield return null; }
        pad = InputSystem.AddDevice<Gamepad>("Recap phone check pad");
        // The UI's D-pad steps come through PlayerInput's actions, which listen only to the devices of the control scheme
        // it last switched to. A player's first press on a pad switches it (auto-switch); a pad made in code a moment
        // ago may not have been switched to yet (the keys just pressed above switched it to the keyboard), and then the
        // D-pad's first step is lost. So the check switches it, as that first press would.
        var playerInput = FindAnyObjectByType<PlayerInput>();
        padUser = playerInput;   // fix round 3: each press gives the pad back to it if it switched away since (KeepPadPaired)
        if (playerInput != null && !playerInput.devices.Contains(pad))
        {
            bool switched = playerInput.SwitchCurrentControlScheme(pad);
            Note($"PlayerInput switched to the check's pad ({(switched ? playerInput.currentControlScheme : "it wouldn't")})");
        }
        yield return PadPress(GamepadButton.RightShoulder);
        Check(PadInput.UsingPad && phone.Current == RecapPhone.App.Notes, $"a pad's RB opens the next app (Notes; it's on {phone.Current})");
        Check(phone.HintText.Contains(PadInput.Label(PadButton.RightShoulder)) && !phone.HintText.Contains(ControlHints.Key("Q")),
            $"the hint under the phone becomes the pad's ({PadInput.Word(PadButton.RightShoulder)} as its icon: \"{phone.HintText}\")");
        yield return PadPress(GamepadButton.LeftShoulder);
        Check(phone.Current == RecapPhone.App.Shop, "LB goes back (Shop)");
        yield return Frames(2);
        GameObject selected = Selected();
        Check(selected == phone.CloseButton.gameObject, $"a pad starts on Close up (on {Name(selected)})");
        yield return Settle();
        Looking("the ring's showing, on Close up");
        Check(phone.FocusRingShowing, "a gold ring shows where the pad is");
        // 23 Oct: the ring glides now; still, it is exactly where it always was.
        Check(RingOn(Selected(), out string ringOnClose), "the gold ring sits exactly on the pad's button (Close up): " + ringOnClose);
        yield return Photo("10-pad-close-up");

        // 7 Nov 2026 (ONE BAR ON EVERY PAGE): up from Close up is the bar, on the open app's tile (the Shop's, lit); up again is the
        // app's last row. 29 Nov 2026 (the phone says it): that row is the Shop's last three upgrades whether or not their prices
        // are in reach (a price out of reach can be stood on, so its tile can say what it does), and under the Shop's tile is its
        // third: with $69 left it is out of reach. The ring lands on it, the header says its line, and A buys nothing. Two more ups
        // keep the column, over the upgrade above it, to the bag of beans. (Until today a pad skipped every greyed price, and up
        // from the bar was the bag itself.)
        Button shopTile = phone.DockTile(RecapPhone.App.Shop);
        Selectable upFromClose = phone.CloseButton.navigation.selectOnUp;
        string routes = ($"before the D-pad: Close up's up leads to {Name(upFromClose != null ? upFromClose.gameObject : null)}" +
             (upFromClose != null ? $" ({(upFromClose.IsActive() ? "active" : "not active")}, {(upFromClose.IsInteractable() ? "pressable" : "not pressable")})" : "") +
             $", its routes {phone.CloseButton.navigation.mode}; selected {Name(Selected())}; event system {(EventSystem.current != null ? EventSystem.current.name : "none")}" +
             $" (navigation events {(EventSystem.current != null && EventSystem.current.sendNavigationEvents ? "on" : "off")}, module {(EventSystem.current != null && EventSystem.current.currentInputModule != null ? EventSystem.current.currentInputModule.GetType().Name : "none")})");
        var probe = phone.CloseButton.gameObject.AddComponent<MoveProbe>();
        yield return PadPress(GamepadButton.DpadUp);
        yield return Frames(2);
        string heard = probe.heard.Count == 0 ? "none" : string.Join(", ", probe.heard);
        Destroy(probe);
        if (shopTile == null || Selected() != shopTile.gameObject) Note("moves Close up heard: " + heard + "; " + routes);
        yield return Settle();
        string ringOnShopTile = "";
        bool onShopTile = shopTile != null && Selected() == shopTile.gameObject && phone.DockLit(RecapPhone.App.Shop) && RingOn(shopTile.gameObject, out ringOnShopTile);
        Check(onShopTile, $"up from Close up onto the bar, on the open app's tile, the Shop's (on {Name(Selected())}), the ring exactly on it: {ringOnShopTile}");
        if (shopTile == null || Selected() != shopTile.gameObject)
        {
            // A would press whatever is selected: on Close up, that closes the evening and every check after it means nothing.
            Note("the D-pad's steps, frame by frame: " + padTrace);
            Note("the pad isn't on the Shop's tile: the rest of the pad's steps are skipped (A would press Close up)");
            InputSystem.RemoveDevice(pad);
            pad = null;
            yield break;
        }
        yield return PadPress(GamepadButton.DpadUp);
        yield return Frames(2);
        yield return Settle();   // the app glides to the row and the ring glides after it
        UpgradeManager padUpgrades = UpgradeManager.Instance;
        List<string> shopKeys = phone.ShopTileKeys.ToList();
        string farKey = shopKeys.Count > 0 ? shopKeys[shopKeys.Count - 1] : "";
        Button far = phone.ContentButton(farKey);
        UpgradeDefinition farDef = padUpgrades != null ? padUpgrades.Catalogue.FirstOrDefault(d => d != null && "upgrade:" + d.name == farKey) : null;
        bool onFar = far != null && farDef != null && Selected() == far.gameObject;
        if (!onFar)
            Note($"after the second up: selected {Name(Selected())}; the Shop tile's up leads to {Name(shopTile.navigation.selectOnUp != null ? shopTile.navigation.selectOnUp.gameObject : null)}; " +
                 $"the Shop's last tile is \"{farKey}\" ({(far != null ? far.IsInteractable() ? "a button a pad can stand on" : "NOT a button a pad can stand on" : "no button")})");
        string ringOnFar = "";
        bool ringFar = onFar && RingOn(far.gameObject, out ringOnFar);
        Check(onFar && !phone.PriceInReach(farKey) && phone.IsFullyVisible((RectTransform)far.transform) && ringFar,
            $"...and up again into the app, onto the price under the Shop's tile: {(farDef != null ? farDef.upgradeName : "?")}'s \"{PriceOn(far)}\", " +
            $"{(phone.PriceInReach(farKey) ? "IN reach" : "out of reach")} with ${till.Money} (on {Name(Selected())}), in view, the ring exactly on it: {ringOnFar}");
        if (onFar)
        {
            yield return Frames(2);   // the phone reads what the ring is on once a frame
            string wantFar = (farDef.description ?? "").Trim();
            Check(wantFar.Length > 0 && phone.ShopSays == wantFar && phone.ShopSaysKey == farKey,
                $"...and with the ring on it the Shop's header says what it does: \"{phone.ShopSays}\" (its asset: \"{wantFar}\")");
            yield return Photo("11a-pad-on-a-price-out-of-reach");
            int farLevel = padUpgrades.LevelOf(farDef), farMoney = till.Money, farBuilds = phone.Builds;
            yield return PadPress(GamepadButton.South);
            yield return Frames(2);
            yield return Settle();   // its little shake
            Check(padUpgrades.LevelOf(farDef) == farLevel && till.Money == farMoney && phone.Builds == farBuilds && Selected() == far.gameObject,
                $"...A on it buys nothing (level {padUpgrades.LevelOf(farDef)}, ${till.Money} still), and the pad stays on it (on {Name(Selected())})");
        }
        Button restock = phone.ContentButton(RecapPhone.PackKey(ShopInventory.Pack.Beans));
        int ups = 0;
        for (; ups < 3 && onFar && restock != null && Selected() != restock.gameObject; ups++)
        {
            yield return PadPress(GamepadButton.DpadUp);
            yield return Frames(2);
        }
        if (restock != null && Selected() != restock.gameObject)
            Note($"after {ups} more up(s): selected {Name(Selected())}; " +
                 $"the bag is {(restock.IsActive() ? "active" : "not active")}, {(restock.IsInteractable() ? "pressable" : "not pressable")}, " +
                 $"its routes {restock.navigation.mode} (down to {Name(restock.navigation.selectOnDown != null ? restock.navigation.selectOnDown.gameObject : null)})");
        Check(restock != null && Selected() == restock.gameObject && ups == 2,
            $"...and {ups} more ups keep the column, over the upgrade above it, to the bag of beans (on {Name(Selected())}; 2 expected)");
        if (restock == null || Selected() != restock.gameObject)
        {
            Note("the D-pad's steps, frame by frame: " + padTrace);
            Note("the pad isn't on the bag: the rest of the pad's steps are skipped (A would press whatever is selected)");
            InputSystem.RemoveDevice(pad);
            pad = null;
            yield break;
        }
        yield return Settle();   // 23 Oct: the app glides to it and the ring glides after it; read once both have landed
        Looking("the restock in view, with the ring");
        Check(phone.IsFullyVisible((RectTransform)restock.transform) && phone.FocusRingShowing, "…scrolled into view, with the ring on it");
        Check(RingOn(restock.gameObject, out string ringOnRestock),
            "the gold ring glided up from the bar and ends exactly on the bag of beans: " + ringOnRestock);
        yield return Photo("11-pad-on-the-restock");
        int beans = stock.Beans, money = till.Money;
        yield return PadPress(GamepadButton.South);
        yield return Frames(2);
        Check(stock.Beans == beans + stock.RestockAdds && till.Money == money - stock.PackCost(ShopInventory.Pack.Beans), "A buys it");
        Button again = phone.ContentButton(RecapPhone.PackKey(ShopInventory.Pack.Beans));
        Check(again != null && Selected() == again.gameObject, "…and the pad stays on the bag after the phone rebuilds");

        // Down from the app's last row is the bar again (the tab bar under Close up went); along it to the Café. 29 Nov 2026: down
        // the bag's column, over its two upgrades out of reach (three presses: the grid keeps its columns).
        RecapPhone.App? onBar = OnTheBar();
        int downs = 0;
        for (; downs < 4 && !onBar.HasValue; downs++)
        {
            yield return PadPress(GamepadButton.DpadDown);
            yield return Frames(2);
            onBar = OnTheBar();
        }
        Check(onBar.HasValue && downs == 3, $"down the column from the bag, over the two upgrades out of reach, is the bar ({downs} presses, 3 expected; on {Name(Selected())})");
        if (!onBar.HasValue) Note("the D-pad's steps, frame by frame: " + padTrace);
        Button cafeTile = phone.DockTile(RecapPhone.App.Cafe);
        if (onBar.HasValue && cafeTile != null && ArrangeMode.Instance != null)
        {
            for (int step = 0; step < 4 && Selected() != cafeTile.gameObject; step++) yield return PadPress(GamepadButton.DpadRight);
            yield return Frames(2);
            Check(Selected() == cafeTile.gameObject, $"...right along the bar to the Café tile (on {Name(Selected())})");
            if (Selected() == cafeTile.gameObject) yield return ArrangeAndBackOnAPad();
        }
        else if (cafeTile == null) Note("no Café tile in this scene: the pad's way through Arrange isn't checked");

        // Back on the Shop (Close up selected, as on any page the pad has lost its place on): up onto the Shop's tile, left along the
        // bar to Franchise, and A opens it, the pad staying on its tile, lit now.
        yield return Frames(2);
        if (Selected() != phone.CloseButton.gameObject) Note($"before the walk to Franchise the pad is on {Name(Selected())} (Close up expected)");
        yield return PadPress(GamepadButton.DpadUp);
        yield return PadPress(GamepadButton.DpadLeft);
        Button franchiseOnShop = phone.DockTile(RecapPhone.App.Franchise);
        Check(franchiseOnShop != null && Selected() == franchiseOnShop.gameObject, $"up onto the bar and left along it to Franchise's tile (on {Name(Selected())})");
        if (franchiseOnShop == null || Selected() != franchiseOnShop.gameObject)
        {
            Note("the D-pad's steps, frame by frame: " + padTrace);
            Note("the pad isn't on Franchise's tile: the rest of the pad's steps are skipped (A would press whatever is selected)");
            InputSystem.RemoveDevice(pad);
            pad = null;
            yield break;
        }
        yield return PadPress(GamepadButton.South);
        yield return Frames(2);
        Button franchiseLit = phone.DockTile(RecapPhone.App.Franchise);
        Check(phone.Current == RecapPhone.App.Franchise && phone.DockLit(RecapPhone.App.Franchise) && franchiseLit != null && Selected() == franchiseLit.gameObject,
            $"...and A opens Franchise, its tile lit, the pad still on it (on {phone.Current}, {Name(Selected())} selected)");
        if (phone.Current != RecapPhone.App.Franchise) Note("the pad's steps, frame by frame: " + padTrace);

        yield return PadPress(GamepadButton.LeftShoulder);   // to Reviews, longer than the window
        yield return Settle();
        Looking("Reviews' place before the stick");
        float before = phone.ScrollOffset;
        InputSystem.QueueStateEvent(pad, new GamepadState { rightStick = new Vector2(0f, -1f) });
        yield return Seconds(.3f);
        InputSystem.QueueStateEvent(pad, new GamepadState());
        yield return Frames(2);
        yield return Settle();   // the stick's scroll eases to a stop
        Looking("Reviews' place after the stick");
        Check(phone.Current == RecapPhone.App.Reviews && phone.ScrollOffset > before + 1f,
            $"LB to Reviews, and the right stick scrolls it (from {before:0} to {phone.ScrollOffset:0})");

        // 7 Nov 2026 (his N3: "○ goes home"): on an app the hint says ○ goes to Tonight, and ○ does; on the home the hint drops it.
        string homeHint = PadInput.Label(PadButton.East) + "  " + phone.LabelOf(RecapPhone.App.Tonight);
        Check(phone.HintText.Contains(homeHint), $"on an app the pad's hint says where ○ goes (\"{phone.HintText}\")");
        yield return PadPress(GamepadButton.East);
        yield return Frames(2);
        yield return Settle();
        Check(phone.Current == RecapPhone.App.Tonight && phone.Root.activeInHierarchy && RecapUI.Showing && !phone.HintText.Contains(homeHint),
            $"○ goes home (on {phone.Current}; the phone still up), and the home's hint has no ○");

        // 2 Nov 2026 (THE HOME SCREEN): the pad on the home. Down from the bar is Close up (the pad kept its place on the bar); up from
        // Close up is the bar's first tile, Reviews (nothing is lit on the home), right along it is Franchise, the gold ring exactly
        // on each, and A opens Franchise: every app is a press away.
        yield return PadPress(GamepadButton.DpadDown);
        yield return Frames(2);
        Check(Selected() == phone.CloseButton.gameObject, $"on the home, down from the bar is Close up (on {Name(Selected())})");
        if (Selected() != phone.CloseButton.gameObject && EventSystem.current != null) EventSystem.current.SetSelectedGameObject(phone.CloseButton.gameObject);
        yield return PadPress(GamepadButton.DpadUp);
        yield return Frames(2);
        yield return Settle();
        Button reviewsTile = phone.DockTile(RecapPhone.App.Reviews), franchiseTile = phone.DockTile(RecapPhone.App.Franchise);
        string ringOnTile = "";
        bool onReviews = reviewsTile != null && Selected() == reviewsTile.gameObject && RingOn(reviewsTile.gameObject, out ringOnTile);
        Check(onReviews, $"up from Close up onto the bar, its first tile (on {Name(Selected())}), the ring exactly on it: {ringOnTile}");
        yield return PadPress(GamepadButton.DpadRight);
        yield return Frames(2);
        yield return Settle();
        string ringOnFranchise = "";
        bool onFranchise = franchiseTile != null && Selected() == franchiseTile.gameObject && RingOn(franchiseTile.gameObject, out ringOnFranchise);
        Check(onFranchise, $"...right along the bar to Franchise (on {Name(Selected())}), the ring exactly on it: {ringOnFranchise}");
        yield return Photo("11b-pad-on-the-dock");
        if (onFranchise)
        {
            yield return PadPress(GamepadButton.South);
            yield return Frames(2);
            Check(phone.Current == RecapPhone.App.Franchise, $"...and A opens Franchise (on {phone.Current})");
        }

        InputSystem.RemoveDevice(pad);
        pad = null;
        yield return Frames(2);
        yield return Settle();
        Looking("the ring, with the pad gone");
        if (Gamepad.all.Count == 0) Check(!PadInput.UsingPad && !phone.FocusRingShowing, "with the pad gone, the ring goes too");
        else Note("another pad is connected, so the phone still reads as on a pad");
    }

    // ---------- driving it ----------

    // A key pressed and let go through the Input System, as the player's keyboard does. If it never reaches
    // the game (the Game view didn't have the keyboard), the app is opened directly and that's noted.
    IEnumerator PressKey(Key key, RecapPhone.App expected, string what)
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard != null)
        {
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(key));
            yield return null;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return null;
        }
        if (phone.Current == expected)
        {
            Check(true, what);
            yield break;
        }
        Note($"{key} didn't reach the game (the Game view didn't have the keyboard?); opening {expected} directly.");
        phone.Open(expected);
        yield return null;
    }

    IEnumerator Hold(Key key, float seconds)
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null) yield break;
        InputSystem.QueueStateEvent(keyboard, new KeyboardState(key));
        yield return Seconds(seconds);
        InputSystem.QueueStateEvent(keyboard, new KeyboardState());
        yield return null;
    }

    // What the UI's own "move" reads (the event system's input module), for the trace.
    static string UiMove()
    {
        var module = EventSystem.current != null ? EventSystem.current.currentInputModule as UnityEngine.InputSystem.UI.InputSystemUIInputModule : null;
        if (module == null) return "no Input System UI module";
        InputAction move = module.move != null ? module.move.action : null;
        if (move == null) return "the UI module has no move action";
        Keyboard keys = Keyboard.current;
        string held = keys == null ? "" : string.Join(" ", new[] { Key.W, Key.S, Key.A, Key.D, Key.UpArrow, Key.DownArrow }
            .Where(k => keys[k].isPressed).Select(k => k.ToString()));
        return $"UI move {move.actionMap?.name}/{move.name} {(move.enabled ? "on" : "OFF")} reads {move.ReadValue<Vector2>()}" +
               (held.Length > 0 ? $", keys held: {held}" : "");
    }

    sealed class MoveProbe : MonoBehaviour, IMoveHandler
    {
        public readonly List<string> heard = new List<string>();
        public void OnMove(AxisEventData data) => heard.Add($"{data.moveDir} at frame {Time.frameCount}");
    }

    // A trace of the pad's D-pad steps, frame by frame (what's selected, whether the game reads the pad), for the report
    // when a step doesn't land.
    readonly StringBuilder padTrace = new StringBuilder();

    IEnumerator PadPress(GamepadButton button)
    {
        if (pad == null) yield break;
        bool dpad = button == GamepadButton.DpadUp || button == GamepadButton.DpadDown || button == GamepadButton.DpadLeft
                    || button == GamepadButton.DpadRight;
        bool trace = dpad || button == GamepadButton.South;
        // Fix round 3 (his Mac's run of 2 Nov, 00:22: "down past Close up to the tab bar (on Close up)"). The route was right (its
        // note: "Close up's down leads to Shop; the tab bar is on, its Shop tab pressable"), and the press never reached the UI:
        // the pad's D-pad read (0, -1) and the UI's own move action (0, 0), eight frames after that action had read the D-pad's
        // previous press. Nothing in the game touches the actions or the pairing (no Enable, Disable, SwitchCurrentActionMap
        // or SwitchCurrentControlScheme outside the labs): the check's pad, made in code, had lost the UI's ear in between
        // (PlayerInput switches to whichever device stirs, and the run had Run In Background on with another app in front). So
        // each press first gives the pad back to PlayerInput if it went elsewhere, and a D-pad press the UI's move action never
        // read is pressed once more; both are written into the trace, and the second is noted in the report.
        for (int attempt = 0; attempt < (dpad ? 2 : 1); attempt++)
        {
            string paired = KeepPadPaired();
            if (trace) padTrace.Append($"[{button} at frame {Time.frameCount}: on {Name(Selected())}, pad {(PadInput.UsingPad ? "in use" : "not in use")}{paired}");
            // Held for three frames and let go for three, the way a thumb does it (PlayLab's press). A one-frame press was
            // lost now and then: Unity's UI skips its navigation for any frame the editor isn't focused (another window
            // coming forward on the desktop), and a press that short could fall entirely inside one.
            InputSystem.QueueStateEvent(pad, new GamepadState(button));
            bool heard = false;
            for (int i = 0; i < 3; i++)
            {
                yield return null;
                heard |= UiMoveValue().sqrMagnitude > .01f;
            }
            if (trace) padTrace.Append($"; pressed, frame {Time.frameCount}: on {Name(Selected())}, pad {(PadInput.UsingPad ? "in use" : "not in use")}, " +
                                       $"D-pad {pad.dpad.ReadValue()}, the editor {(Application.isFocused ? "focused" : "NOT focused")}, {UiMove()}");
            InputSystem.QueueStateEvent(pad, new GamepadState());
            for (int i = 0; i < 3; i++) yield return null;
            if (trace) padTrace.Append($"; let go, frame {Time.frameCount}: on {Name(Selected())}, pad {(PadInput.UsingPad ? "in use" : "not in use")}] ");
            if (!dpad || heard) yield break;
            if (attempt == 0)
            {
                Note($"the UI's move action never read the pad's {button} (the D-pad read it; PlayerInput on {PadOwner()}): pressed again");
                padTrace.Append("(not read by the UI: pressed again) ");
            }
        }
    }

    // The PlayerInput the pad steps switched to the check's pad (PadSteps), if any.
    PlayerInput padUser;

    // 29 Nov 2026 (the café then and now): the check's own two pictures (drawn here, the album's size), let go at the end.
    Texture2D albumThen, albumNow;

    // Gives the check's pad back to PlayerInput if it switched to another device since; what happened, for the trace.
    string KeepPadPaired()
    {
        if (padUser == null || pad == null || padUser.devices.Contains(pad)) return "";
        string was = PadOwner();
        bool back = padUser.SwitchCurrentControlScheme(pad);
        return $", PlayerInput had gone to {was}: {(back ? "back to the pad" : "it wouldn't come back to the pad")}";
    }

    // PlayerInput's control scheme and devices now (the trace).
    string PadOwner() => padUser == null ? "no PlayerInput"
        : $"{padUser.currentControlScheme} ({string.Join(", ", padUser.devices.Select(d => d.name))})";

    // What the UI's own move action reads now ((0, 0) without the Input System's UI module).
    static Vector2 UiMoveValue()
    {
        var module = EventSystem.current != null ? EventSystem.current.currentInputModule as UnityEngine.InputSystem.UI.InputSystemUIInputModule : null;
        InputAction move = module != null && module.move != null ? module.move.action : null;
        return move != null ? move.ReadValue<Vector2>() : Vector2.zero;
    }

    // A click as the mouse makes one: the pointer's events on the button itself.
    static void Click(Selectable target)
    {
        if (target == null) return;
        var data = new PointerEventData(EventSystem.current) { button = PointerEventData.InputButton.Left, position = Centre(target) };
        GameObject go = target.gameObject;
        ExecuteEvents.Execute(go, data, ExecuteEvents.pointerEnterHandler);
        ExecuteEvents.Execute(go, data, ExecuteEvents.pointerDownHandler);
        ExecuteEvents.Execute(go, data, ExecuteEvents.pointerUpHandler);
        ExecuteEvents.Execute(go, data, ExecuteEvents.pointerClickHandler);
        ExecuteEvents.Execute(go, data, ExecuteEvents.pointerExitHandler);
    }

    // True when a click at the middle of target would land on it: the topmost thing there is it (or its label). What was
    // on top instead is kept for the message (LastHit).
    static string LastHit = "";
    bool Clickable(Selectable target)
    {
        Looking("a click at " + (target != null ? target.name : "nothing"));
        EventSystem events = EventSystem.current;
        if (target == null || events == null) { LastHit = "no target or event system"; return false; }
        var hits = new List<RaycastResult>();
        events.RaycastAll(new PointerEventData(events) { position = Centre(target) }, hits);
        bool ok = hits.Count > 0 && hits[0].gameObject != null && hits[0].gameObject.transform.IsChildOf(target.transform);
        LastHit = hits.Count == 0 ? "nothing under the pointer" : hits[0].gameObject != null ? hits[0].gameObject.name + (hits[0].gameObject.transform.parent != null ? " in " + hits[0].gameObject.transform.parent.name : "") : "?";
        return ok;
    }

    // On an overlay canvas, a point's world position is where it is on the screen.
    static Vector2 Centre(Component target)
    {
        ((RectTransform)target.transform).GetWorldCorners(corners);
        return (corners[0] + corners[2]) / 2f;
    }

    static GameObject Selected() => EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
    static string Name(GameObject go) => go != null ? go.name : "nothing";

    // The upgrade a content button buys, from its name ("Button: upgrade:Upgrade_WideBrush").
    static string UpgradeName(Button button)
    {
        const string prefix = "Button: upgrade:";
        return button.name.StartsWith(prefix, StringComparison.Ordinal) ? button.name.Substring(prefix.Length) : "";
    }

    // ---------- what's on screen ----------

    // The HUD's money, clock, stock and prompt, and its corners (playtest 3, session 3), all hidden behind the recap.
    bool HudHidden()
    {
        ShopUI hud = FindAnyObjectByType<ShopUI>();
        if (hud == null) return false;
        if (HudCorners.Instance != null && HudCorners.Instance.Showing) return false;
        foreach (string field in new[] { "moneyText", "clockText", "stockText", "promptText" })
        {
            TMP_Text text = Field<TMP_Text>(hud, field);
            if (text != null && text.gameObject.activeInHierarchy) return false;
        }
        return true;
    }

    // Anything on a canvas above the phone's that shows over the phone: a graphic that is on, not see-through,
    // and not an empty text. Resources.FindObjectsOfTypeAll also finds what FindObjectsByType can't (objects
    // marked DontSave, left over from an earlier Play session), which is what this is for.
    string DrawnOverThePhone()
    {
        Looking("the phone's place on the screen");
        Rect phoneRect = ScreenRect(phone.PhoneRect);
        foreach (Graphic graphic in Resources.FindObjectsOfTypeAll<Graphic>())
        {
            if (graphic == null || !graphic.isActiveAndEnabled || graphic.transform.IsChildOf(phone.transform)) continue;
            Canvas canvas = graphic.canvas;
            if (canvas == null || !canvas.isActiveAndEnabled || canvas.rootCanvas.renderMode != RenderMode.ScreenSpaceOverlay
                || canvas.rootCanvas.sortingOrder <= RecapPhone.SortingOrder) continue;
            if (graphic.color.a * graphic.canvasRenderer.GetInheritedAlpha() < .02f) continue;
            if (graphic is TMP_Text text && string.IsNullOrWhiteSpace(text.text)) continue;
            if (ScreenRect(graphic.rectTransform).Overlaps(phoneRect))
                return $"\"{graphic.name}\" on \"{canvas.rootCanvas.name}\" (sorting order {canvas.rootCanvas.sortingOrder})";
        }
        return "";
    }

    // On an overlay canvas, where a box is on the screen.
    static Rect ScreenRect(RectTransform rect)
    {
        rect.GetWorldCorners(corners);
        return Rect.MinMaxRect(corners[0].x, corners[0].y, corners[2].x, corners[2].y);
    }

    // Every line of the current app sits inside the phone's window, side to side.
    bool Fits()
    {
        Looking("the lines' widths on " + phone.Current);
        RectTransform window = phone.Viewport;
        float width = window.rect.width;
        foreach (TMP_Text text in window.GetComponentsInChildren<TMP_Text>(false))
        {
            if (string.IsNullOrEmpty(text.text)) continue;
            text.rectTransform.GetWorldCorners(corners);
            float left = window.InverseTransformPoint(corners[0]).x - window.rect.xMin;
            float right = window.InverseTransformPoint(corners[2]).x - window.rect.xMin;
            if (left < -.5f || right > width + .5f)
            {
                Note($"\"{text.text}\" runs outside the phone ({left:0} to {right:0} of {width:0})");
                return false;
            }
        }
        return true;
    }

    // Tonight's words against the budget: the rule's 40 (WordBudget.ClosingScreen), and SplitWords more on an evening the
    // café's guests paid, when the split is on the screen. What it says goes in the report either way.
    bool WithinBudget(out string what)
    {
        bool split = phone.TonightSplit.Length > 0;
        int room = WordBudget.ClosingScreen + (split ? SplitWords : 0) + ThriftRoom;   // 24 Oct 2026 (Days): + the thrift lines' own words
        what = $"{phone.TonightWords} words before the review lines (the rule is {WordBudget.ClosingScreen}" +
               (split ? $", and {SplitWords} more for the takings split" : "") +
               (ThriftRoom > 0 ? $", and {ThriftRoom} for the thrift lines (\"{phone.TonightSold}\" \"{phone.TonightTomorrow}\")" : "") + $": {room})";
        return phone.TonightWords <= room;
    }

    // 24 Oct 2026 (Days; Designer P's §6.7): Tonight's budget rises by exactly the "Sold your thrift watch" and "Tomorrow:" lines'
    // words, on evenings with them (as it does for the guests' split).
    int ThriftRoom => phone.TonightSoldWords + phone.TonightTomorrowWords;

    // Tonight's split where it belongs: under "earned today" (their left edges together), above the card's rule, in the card's
    // quiet colour ("earned today"'s), no bigger than "earned today". The reason goes in what, either way.
    bool SplitPlaced(out string what)
    {
        Looking("the split's place");
        TMP_Text split = TextNamed("Takings split"), earned = TextSaying("earned today");
        Transform card = TonightCardBox();
        var rule = card != null ? card.Find("Rule") as RectTransform : null;
        if (split == null || earned == null || rule == null)
        {
            what = $"not found: {(split == null ? "the split " : "")}{(earned == null ? "\"earned today\" " : "")}{(rule == null ? "the card's rule" : "")}";
            return false;
        }
        Rect s = ScreenRect(split.rectTransform), e = ScreenRect(earned.rectTransform), r = ScreenRect(rule);
        bool under = s.yMax <= e.yMin + .5f && Mathf.Abs(s.xMin - e.xMin) <= 1f;
        bool aboveRule = r.yMax <= s.yMin + .5f;
        Color a = split.color, b = earned.color;
        bool quiet = Mathf.Abs(a.r - b.r) + Mathf.Abs(a.g - b.g) + Mathf.Abs(a.b - b.b) < .02f;
        bool small = split.fontSize <= earned.fontSize + .01f;
        what = $"{(under ? "under" : "NOT under")} \"earned today\", {(aboveRule ? "above" : "NOT above")} the card's rule, " +
               $"{(quiet ? "in its quiet colour" : "NOT in its colour")}, {split.fontSize:0.#} px ({(small ? "no bigger than" : "BIGGER than")} its {earned.fontSize:0.#})";
        return under && aboveRule && quiet && small;
    }

    // A piece of text on the phone's current app by its object's name, or by exactly what it says.
    TMP_Text TextNamed(string name) => phone.Viewport.GetComponentsInChildren<TMP_Text>(false).FirstOrDefault(t => t.name == name);
    TMP_Text TextSaying(string words) => phone.Viewport.GetComponentsInChildren<TMP_Text>(false).FirstOrDefault(t => t.text == words);

    // Tonight's dark card (RecapPhone.TonightCard's "Tonight" box), and its height.
    Transform TonightCardBox() => phone.Viewport.GetComponentsInChildren<Transform>(false).FirstOrDefault(t => t.name == "Tonight");

    float CardHeight(string name)
    {
        Looking("the height of " + name);
        Transform box = phone.Viewport.GetComponentsInChildren<Transform>(false).FirstOrDefault(t => t.name == name);
        return box is RectTransform rect ? rect.sizeDelta.y : 0f;
    }

    // 1 Nov 2026 (N104): one person, one picture. For each card of this name that names one of these people: the picture it
    // wears ("Thumb - <key>": NotePhotos; none: the lettered disc, NoteSubjects.Someone) against the rule (RecapPhone.PictureKeyOf).
    // Fills seen (person -> picture) and returns the ones that break it.
    List<string> FacesBroken(string card, IEnumerable<string> people, Dictionary<string, string> seen)
    {
        Looking("the pictures on " + card);
        var wrong = new List<string>();
        var names = people.Where(n => !string.IsNullOrWhiteSpace(n)).Distinct().ToList();
        if (phone == null || phone.Root == null) return wrong;
        foreach (Transform box in phone.Root.GetComponentsInChildren<Transform>(false))
        {
            if (box.name != card) continue;
            var texts = box.GetComponentsInChildren<TMP_Text>(false).Select(t => t.text).ToList();
            string who = names.FirstOrDefault(n => texts.Contains(n));
            if (who == null) continue;
            string shown = FaceIn(box), want = RecapPhone.PictureKeyOf(who);
            seen[who] = shown;
            if (shown != want) wrong.Add($"{who} wears {FaceWords(shown)}, wants {FaceWords(want)}");
        }
        return wrong;
    }

    // The picture on the first card of this name now ("" when there is no such card).
    string PictureOn(string card)
    {
        if (phone == null || phone.Root == null) return "";
        Transform box = phone.Root.GetComponentsInChildren<Transform>(false).FirstOrDefault(t => t.name == card);
        return box != null ? FaceIn(box) : "";
    }

    static string FaceIn(Transform card)
    {
        const string thumb = "Thumb - ";
        Transform t = card.GetComponentsInChildren<Transform>(false).FirstOrDefault(x => x.name.StartsWith(thumb, StringComparison.Ordinal));
        return t != null ? t.name.Substring(thumb.Length) : NoteSubjects.Someone;
    }

    static string FaceWords(string key) => key == NoteSubjects.Someone ? "a lettered disc" : key.Length == 0 ? "nothing" : "the picture " + key;

    // How many of the phone's star pictures (its "Star" sprite: "Recap phone - Star") sit on the app's cards of this name
    // ("Review line" on Tonight, "Review" and "Summary" in Reviews): a review shows its verdict, not stars (playtest 4).
    int StarsUnder(string card) => CountUnder(card, "Recap phone - Star");

    // How many verdict pills (RecapPhone.Verdict) sit on the app's cards of this name.
    int VerdictsUnder(string card) => CountUnder(card, "Verdict");

    int CountUnder(string card, string part)
    {
        int n = 0;
        if (phone == null || phone.Root == null) return 0;
        foreach (Transform box in phone.Root.GetComponentsInChildren<Transform>(false))
        {
            if (box.name != card) continue;
            foreach (Transform inside in box.GetComponentsInChildren<Transform>(false))
                if (inside != box && inside.name == part) n++;
        }
        return n;
    }

    static int Count(string text, string part)
    {
        int n = 0;
        for (int at = text.IndexOf(part, StringComparison.Ordinal); at >= 0; at = text.IndexOf(part, at + part.Length, StringComparison.Ordinal)) n++;
        return n;
    }

    static T Field<T>(object owner, string name) where T : class
    {
        if (owner == null) return null;
        for (Type type = owner.GetType(); type != null; type = type.BaseType)
        {
            FieldInfo field = type.GetField(name, Any);
            if (field != null) return field.GetValue(owner) as T;
        }
        return null;
    }

    // ---------- the home screen, the Franchise picture, the Notes page (2 Nov 2026, Round 2: his D6 and D11) ----------

    // The star bar on the card of this name ("Stars" on Tonight, "Franchise picture"): its line, its fill and its gold stars, worked
    // out here from ReputationRules.StarThresholds (never copied: K tunes the ladder) against what the phone drew: five even
    // segments, one a star, the segment being filled the share of its star's reputation reached ("31 / 80 reputation": two stars,
    // 1 of the third's 50). On Tonight (cafeAtEnd) the second café's chip sits after the fifth star. What it found goes in what.
    bool StarBarRight(ReputationLedger rep, string card, bool cafeAtEnd, out string what)
    {
        Looking("the star bar on " + card);
        int[] t = ReputationRules.StarThresholds;
        int max = ReputationRules.MaxStars;
        int stars = Mathf.Clamp(rep.StarsEarned, 0, max), reputation = Mathf.Max(0, rep.Reputation);
        string line = stars >= max ? "All five stars" : $"{reputation} / {t[stars]} reputation";
        float low = stars == 0 ? 0f : t[stars - 1];
        float share = stars >= max ? 1f : (stars + Mathf.Clamp01((reputation - low) / (t[stars] - low))) / max;
        Transform box = phone.Viewport.GetComponentsInChildren<Transform>(false).FirstOrDefault(x => x.name == card);
        if (box == null)
        {
            what = $"no \"{card}\" card";
            return false;
        }
        Transform[] inside = box.GetComponentsInChildren<Transform>(false);
        List<Transform> marks = inside.Where(x => x.name.StartsWith("Bar star ", StringComparison.Ordinal)).OrderBy(x => x.name, StringComparer.Ordinal).ToList();
        int gold = marks.Count(m => m.Find("Earned") != null);
        var centres = marks.Select(m => ScreenRect((RectTransform)m).center.x).ToList();
        float stepFirst = centres.Count > 1 ? centres[1] - centres[0] : 0f;
        bool even = centres.Count == max && stepFirst > 1f && Enumerable.Range(1, centres.Count - 1).All(i => Mathf.Abs(centres[i] - centres[i - 1] - stepFirst) <= 1f);
        var track = inside.FirstOrDefault(x => x.name == "Track") as RectTransform;
        var fill = inside.FirstOrDefault(x => x.name == "Fill") as RectTransform;
        float filled = track != null && fill != null ? fill.rect.width / Mathf.Max(1f, track.rect.width) : -1f;
        bool fillRight = track != null && fill != null && Mathf.Abs(fill.rect.width - Mathf.Max(fill.rect.height, track.rect.width * share)) <= 1f;
        bool lineShown = inside.Any(x => x.TryGetComponent(out TMP_Text text) && text.text == line);
        Transform cafe = inside.FirstOrDefault(x => x.name == "Second café");
        bool atEnd = !cafeAtEnd || cafe != null && marks.Count == max
                     && ScreenRect((RectTransform)cafe).xMin >= ScreenRect((RectTransform)marks[max - 1]).center.x;
        what = $"\"{phone.StarBarLine}\" (from StarThresholds: \"{line}\"), {gold} of {marks.Count} stars gold ({stars}), " +
               $"{(even ? "evenly spaced" : "NOT evenly spaced")}, filled {filled:P0} (wants {share:P0})" +
               (cafeAtEnd ? $", {(cafe == null ? "NO second café" : atEnd ? "the second café at its end" : "the second café NOT at its end")}" : "");
        return phone.StarBarLine == line && lineShown && Mathf.Abs(phone.StarBarShare - share) < .001f && marks.Count == max && gold == stars
               && even && fillRight && atEnd;
    }

    // The bar (his D6's dock; 7 Nov 2026, ONE BAR ON EVERY PAGE: on every page, where it was the home's alone, as DockRight). Its
    // tiles in order (Reviews, Franchise, Shop, Notes, the Café), every one on the phone, over Close up and clear of it, clickable
    // (nothing over it) and named under it in words of 22 px or more; the evening's badges (Franchise's star the day a star lands,
    // the Shop's "!" while cups or beans are low, Notes' count, nothing on Reviews, the Café's "!" for Day 1's first table or, since
    // 29 Nov 2026, on a later evening the café can grow: CafeGrowsHere); the
    // bar the phone's own (outside the scrolling window: it never scrolls away). On the home nothing is lit and there is no back
    // link; on an app its tile is lit (the plate under it, its name in another colour than the others') and "‹ Tonight" is in the
    // status bar. And every tile and Close up stand where they stand on the home (the first call, on the home, keeps those places;
    // within half a pixel), so nothing at the foot moves as the app changes. No tab bar anywhere. What it found goes in what.
    bool BarRight(out string what)
    {
        Looking("the bar on " + phone.Current);
        // The Café's tile is there wherever there is a café to arrange (the café scene has its layout and Arrange: CafeInOnePress).
        bool cafeHere = CafeLayout.Instance != null && ArrangeMode.Instance != null;
        RecapPhone.App[] want = cafeHere
            ? new[] { RecapPhone.App.Reviews, RecapPhone.App.Franchise, RecapPhone.App.Shop, RecapPhone.App.Notes, RecapPhone.App.Cafe }
            : new[] { RecapPhone.App.Reviews, RecapPhone.App.Franchise, RecapPhone.App.Shop, RecapPhone.App.Notes };
        List<RecapPhone.App> apps = phone.DockApps.ToList();
        var problems = new List<string>();
        if (!apps.SequenceEqual(want)) problems.Add("the tiles are " + string.Join(", ", apps));
        bool home = phone.Current == RecapPhone.App.Tonight;
        Rect body = ScreenRect(phone.PhoneRect), close = ScreenRect((RectTransform)phone.CloseButton.transform);
        ReputationLedger rep = barRep;
        ShopInventory stock = barStock;
        string Want(RecapPhone.App app) => app == RecapPhone.App.Franchise ? (rep != null && rep.EarnedStarToday ? "star" : "")
            : app == RecapPhone.App.Shop ? (stock != null && (stock.CupsLow || stock.BeansLow) ? "!" : "")
            : app == RecapPhone.App.Notes ? (barFresh <= 0 ? "" : barFresh > 9 ? "9+" : barFresh.ToString())
            : app == RecapPhone.App.Cafe ? ((barDay == 1 && phone.FirstTableBadge) || CafeGrowsHere(out _) ? "!" : "") : "";   // 29 Nov 2026: or the café can grow
        Color litInk = Color.clear;
        bool litSeen = false;
        var otherInks = new List<Color>();
        foreach (RecapPhone.App app in apps)
        {
            Button tile = phone.DockTile(app);
            if (tile == null) { problems.Add(app + " has no tile"); continue; }
            Rect r = ScreenRect((RectTransform)tile.transform);
            if (r.xMin < body.xMin - .5f || r.xMax > body.xMax + .5f || r.yMin < body.yMin - .5f || r.yMax > body.yMax + .5f) problems.Add(app + " off the phone");
            if (r.yMin < close.yMax - .5f) problems.Add(app + " not over Close up (it overlaps it or sits under it)");
            if (!Clickable(tile)) problems.Add($"{app} covered ({LastHit})");
            TMP_Text name = phone.DockName(app);
            if (name == null || name.text != phone.LabelOf(app)) problems.Add(app + " not named \"" + phone.LabelOf(app) + "\"");
            else if (name.fontSize < 22f - .01f) problems.Add($"{app}'s name at {name.fontSize:0.#} px (under 22)");
            if (phone.DockBadge(app) != Want(app)) problems.Add($"{app}'s badge \"{phone.DockBadge(app)}\" (wants \"{Want(app)}\")");
            bool lit = phone.DockLit(app);
            if (lit != (app == phone.Current)) problems.Add(lit ? app + " lit (it isn't open)" : app + " NOT lit (it's open)");
            if (name != null)
            {
                if (app == phone.Current) { litInk = name.color; litSeen = true; }
                else otherInks.Add(name.color);
            }
            Rect was = default;
            if (homeKnown && homeTiles.TryGetValue(app, out was) && !SamePlace(r, was)) problems.Add($"{app} moved from the home's place ({R(was)} to {R(r)})");
            if (home && !homeKnown) homeTiles[app] = r;
        }
        // The plate: none on the home (it has no tile); on an app under the open app's tile.
        RectTransform plate = phone.DockPlate;
        if (home && plate != null) problems.Add("a tile lit on the home");
        if (!home)
        {
            Button open = phone.DockTile(phone.Current);
            if (plate == null || open == null) problems.Add("no plate under the open app's tile");
            else if (Mathf.Abs(ScreenRect(plate).center.x - ScreenRect((RectTransform)open.transform).center.x) > 1f) problems.Add("the plate isn't under the open app's tile");
            if (litSeen && otherInks.Any(c => SameColour(c, litInk))) problems.Add("the open app's name is the colour of the others'");
        }
        // The way home: "‹ Tonight" on an app, nothing on the home.
        Button back = phone.BackLink;
        if (home && back != null) problems.Add("a back link on the home");
        if (!home && (back == null || PriceOn(back) != RecapPhone.BackWords)) problems.Add($"no \"{RecapPhone.BackWords}\" on the app");
        if (phone.Dock == null || phone.Dock.IsChildOf(phone.Viewport) || !phone.Dock.gameObject.activeInHierarchy) problems.Add("the bar isn't the phone's own, up");
        if (!NoTabBar()) problems.Add("a tab bar");
        if (homeKnown && !SamePlace(close, homeClose)) problems.Add($"Close up moved from the home's place ({R(homeClose)} to {R(close)})");
        bool recorded = home && !homeKnown;
        if (recorded)
        {
            homeClose = close;
            homeKnown = true;
        }
        what = string.Join(", ", apps.Select(a => phone.LabelOf(a) + (phone.DockBadge(a).Length > 0 ? $" [{phone.DockBadge(a)}]" : "") + (phone.DockLit(a) ? " (lit)" : ""))) +
               (problems.Count > 0 ? "; WRONG: " + string.Join("; ", problems)
                : (home ? "; nothing lit, no back link" : $"; its tile lit, \"{RecapPhone.BackWords}\" up top") +
                  "; each on the phone over Close up, clickable and named, never scrolled" +
                  (recorded ? " (the home's places kept, for every page)" : homeKnown ? "; every tile and Close up where they are on the home" : ""));
        return problems.Count == 0;
    }

    // 7 Nov 2026: the grey tab bar ("Tabs": the apps' bottom until today) is nowhere on the phone.
    bool NoTabBar() => phone != null && phone.Root != null && phone.Root.GetComponentsInChildren<Transform>(true).All(t => t.name != "Tabs");

    // The bar's tile the pad is on now, or null when it is on none.
    RecapPhone.App? OnTheBar()
    {
        GameObject selected = Selected();
        foreach (RecapPhone.App app in phone.DockApps)
        {
            Button tile = phone.DockTile(app);
            if (tile != null && tile.gameObject == selected) return app;
        }
        return null;
    }

    static bool SamePlace(Rect a, Rect b) => Mathf.Abs(a.xMin - b.xMin) <= .5f && Mathf.Abs(a.xMax - b.xMax) <= .5f
                                              && Mathf.Abs(a.yMin - b.yMin) <= .5f && Mathf.Abs(a.yMax - b.yMax) <= .5f;
    static bool SameColour(Color a, Color b) => Mathf.Abs(a.r - b.r) + Mathf.Abs(a.g - b.g) + Mathf.Abs(a.b - b.b) < .02f;
    static string R(Rect r) => $"{r.xMin:0}-{r.xMax:0} x {r.yMin:0}-{r.yMax:0}";

    // 7 Nov 2026: "‹ Tonight", where a phone keeps its back link, on an app: its words, clickable, and its press goes home (nothing
    // lit there and no back link).
    IEnumerator HomeByTheBackLink()
    {
        Button back = phone.BackLink;
        string said = PriceOn(back);
        Check(back != null && said == RecapPhone.BackWords && Clickable(back),
            $"...\"{RecapPhone.BackWords}\" in the status bar's left (it says \"{said}\"; on top: {LastHit})");
        if (back == null)
        {
            phone.Open(RecapPhone.App.Tonight);
            yield return null;
            yield break;
        }
        Click(back);
        yield return null;
        yield return Settle();
        Check(phone.Current == RecapPhone.App.Tonight && phone.BackLink == null && phone.DockPlate == null && phone.DockApps.All(a => !phone.DockLit(a)),
            "...and its press brings the home back: no back link there, nothing lit on the bar");
    }

    // 7 Nov 2026 (his N3: "○ goes home", and ○ leaves Arrange the café): A on the Café tile opens Arrange; ○ puts the card in hand
    // down and ○ again leaves; the phone comes back up on the page Arrange was opened from, and that same ○ doesn't also take it
    // home (RecapPhone takes no ○ in the frame it comes back up, nor the next).
    IEnumerator ArrangeAndBackOnAPad()
    {
        RecapPhone.App from = phone.Current;
        yield return PadPress(GamepadButton.South);
        yield return Until(() => ArrangeMode.Active, 3f, "...A on it opens Arrange the café (the phone drops away)");
        if (!ArrangeMode.Active) yield break;
        yield return Seconds(ArrangeMode.EaseSeconds + .2f);
        for (int press = 0; press < 3 && ArrangeMode.Active; press++)
        {
            yield return PadPress(GamepadButton.East);
            yield return Frames(2);
        }
        yield return Until(() => !ArrangeMode.Active && RecapUI.Showing && phone.Root.activeInHierarchy, 3f,
            "...○ leaves Arrange (a first ○ puts down the card in hand), the phone back up");
        yield return Frames(3);
        yield return Settle();
        Check(phone.Current == from && RecapUI.Showing,
            $"...on the {phone.LabelOf(from)}, where Arrange was opened from: the ○ that left Arrange didn't also go home (on {phone.LabelOf(phone.Current)})");
    }

    // 7 Nov 2026 (DETAILS AS PICTURES, 3.13). Reviews' dark card ("Today"): the weekday, the day's figure (the day's takings, the find's
    // sale counted in) and "earned today", then four tiles side by side inside the card, each a picture ("Picture - <icon>"), a
    // number and a word, as worked out here from the day: your work (the day's earned less the café's guests'), the guests, the finds
    // on an evening a find sold (else the reviews), the reputation the reviews made. The money tiles add up to the figure, and every
    // word on the card is 22 px or more. What it found goes in what.
    bool MoneyCardRight(ReputationLedger rep, int day, out string what)
    {
        Looking("the money card");
        DayClock clock = DayClock.Instance;
        Transform card = phone.Viewport.GetComponentsInChildren<Transform>(false).FirstOrDefault(t => t.name == "Today");
        if (card == null || clock == null || rep == null)
        {
            what = "no money card";
            return false;
        }
        int finds = clock.DayOver ? ThriftShelf.SoldFor(clock.Day) : 0;
        int figure = clock.Earned + finds, guests = Mathf.Max(0, clock.PatronIncome);
        var want = new List<(string number, string word)>
        {
            ("$" + Mathf.Max(0, clock.Earned - guests), "work"),
            ("$" + guests, "guests"),
            finds > 0 ? ("$" + finds, "finds") : (rep.ReviewCount.ToString(), rep.ReviewCount == 1 ? "review" : "reviews"),
            (ReputationRecap.Signed(rep.TodayChange), "reputation"),
        };
        var problems = new List<string>();
        TMP_Text[] texts = card.GetComponentsInChildren<TMP_Text>(false);
        TMP_Text shown = texts.FirstOrDefault(t => t.name == "The day's figure");
        if (shown == null || shown.text != "$" + figure) problems.Add($"the figure reads \"{(shown != null ? shown.text : "none")}\" (wants ${figure})");
        if (!texts.Any(t => t.name == "Earned today" && t.text == "earned today")) problems.Add("no \"earned today\"");
        if (!texts.Any(t => t.text == Weekdays.Label(day))) problems.Add($"no \"{Weekdays.Label(day)}\"");
        List<Transform> tiles = card.Cast<Transform>().Where(t => t.gameObject.activeSelf && t.name.StartsWith("Stat: ", StringComparison.Ordinal)).ToList();
        if (tiles.Count != want.Count) problems.Add($"{tiles.Count} tiles (wants {want.Count})");
        Rect box = ScreenRect((RectTransform)card);
        int money = 0;
        var said = new List<string>();
        for (int i = 0; i < tiles.Count; i++)
        {
            Transform tile = tiles[i];
            TMP_Text[] inside = tile.GetComponentsInChildren<TMP_Text>(false);
            TMP_Text number = inside.FirstOrDefault(t => t.name == "Number"), word = inside.FirstOrDefault(t => t.name == "Word");
            bool picture = tile.GetComponentsInChildren<Transform>(false).Any(t => t.name.StartsWith("Picture - ", StringComparison.Ordinal));
            string n = number != null ? number.text : "?", w = word != null ? word.text : "?";
            said.Add(n + " " + w);
            if (!picture) problems.Add($"\"{w}\" has no picture");
            if (i < want.Count && (n != want[i].number || w != want[i].word)) problems.Add($"tile {i + 1} says \"{n} {w}\" (wants \"{want[i].number} {want[i].word}\")");
            if (n.StartsWith("$", StringComparison.Ordinal)
                && int.TryParse(n.Substring(1), System.Globalization.NumberStyles.Integer, System.Globalization.CultureInfo.InvariantCulture, out int dollars))
                money += dollars;
            Rect r = ScreenRect((RectTransform)tile);
            if (r.xMin < box.xMin - .5f || r.xMax > box.xMax + .5f || r.yMin < box.yMin - .5f || r.yMax > box.yMax + .5f) problems.Add($"\"{w}\" outside the card");
            if (i > 0 && r.xMin < ScreenRect((RectTransform)tiles[i - 1]).xMax - .5f) problems.Add($"\"{w}\" over the tile before it");
        }
        if (money != figure) problems.Add($"the tiles' money is ${money}, the figure ${figure} (3.13: one number)");
        TMP_Text small = texts.Where(t => !string.IsNullOrWhiteSpace(t.text)).OrderBy(t => t.fontSize).FirstOrDefault();
        if (small != null && small.fontSize < 22f - .01f) problems.Add($"\"{small.text}\" at {small.fontSize:0.#} px (under 22)");
        what = $"\"{(shown != null ? shown.text : "?")} earned today\" over {string.Join(" | ", said)}" +
               (problems.Count == 0 ? $"; the money adds up to the figure (${figure}), every word 22 px or more" : "; WRONG: " + string.Join("; ", problems));
        return problems.Count == 0;
    }

    // The money in a list of the card's tiles: every number that is dollars ("$225"), added up.
    static int MoneyOf(List<(string picture, string number, string word)> tiles)
    {
        int sum = 0;
        foreach (var tile in tiles)
            if (tile.number.StartsWith("$", StringComparison.Ordinal)
                && int.TryParse(tile.number.Substring(1), System.Globalization.NumberStyles.Integer, System.Globalization.CultureInfo.InvariantCulture, out int dollars))
                sum += dollars;
        return sum;
    }

    // 7 Nov 2026 (THE SHOP AS TILES). The Shop's page as a grid, worked out here from the game: For Tomorrow (the find when the shelf
    // offers one or still holds today's, then the sleeve and the bag) and Upgrades (the catalogue's, in its order), each a tile
    // ("Shop tile: <key>") with its picture ("Picture - <icon>"), its name, its line or (an upgrade's) its level dots, and its price
    // as its button; three to a row, the same width, side by side and none over another, inside the phone's window; the page's words
    // (the tiles', the headings', the till's chip) within RecapPhone.ShopWords, every one 22 px or more. What it found goes in what.
    bool ShopTilesRight(ShopInventory stock, ShopEconomy till, UpgradeManager upgrades, out string what)
    {
        Looking("the Shop's tiles");
        var want = new List<string>();
        ThriftShelf shelf = ThriftShelf.Instance;
        if (shelf != null && (shelf.TomorrowsOffer(out _) || shelf.Find != null)) want.Add("thrift");
        want.Add(RecapPhone.PackKey(ShopInventory.Pack.Cups));
        want.Add(RecapPhone.PackKey(ShopInventory.Pack.Beans));
        foreach (UpgradeDefinition d in upgrades.Catalogue) if (d != null) want.Add("upgrade:" + d.name);
        var problems = new List<string>();
        List<string> keys = phone.ShopTileKeys.ToList();
        if (!keys.SequenceEqual(want)) problems.Add("the tiles are " + string.Join(", ", keys) + " (wants " + string.Join(", ", want) + ")");
        var rects = new List<Rect>();
        foreach (string key in keys)
        {
            Transform tile = ShopTile(key);
            if (tile == null) { problems.Add(key + " not drawn"); continue; }
            if (!tile.GetComponentsInChildren<Transform>(false).Any(t => t.name.StartsWith("Picture - ", StringComparison.Ordinal))) problems.Add(key + " has no picture");
            if (TileWords(key, "Name").Length == 0) problems.Add(key + " has no name");
            bool upgrade = key.StartsWith("upgrade:", StringComparison.Ordinal);
            if (upgrade ? DotsOn(key, "Level bought") + DotsOn(key, "Level to come") == 0 : TileWords(key, "Line").Length == 0)
                problems.Add(key + (upgrade ? " has no level dots" : " has no line"));
            Button price = phone.ContentButton(key);
            if (price == null || !price.transform.IsChildOf(tile) || PriceOn(price).Length == 0) problems.Add(key + "'s price isn't its button");
            rects.Add(ScreenRect((RectTransform)tile));
        }
        // Three to a row: the tiles by their tops, row by row, left to right.
        List<List<Rect>> rows = rects.GroupBy(r => Mathf.Round(r.yMax)).OrderByDescending(g => g.Key).Select(g => g.OrderBy(r => r.xMin).ToList()).ToList();
        foreach (List<Rect> row in rows)
        {
            if (row.Count > 3) problems.Add($"a row of {row.Count}");
            for (int i = 1; i < row.Count; i++) if (row[i].xMin < row[i - 1].xMax - .5f) problems.Add("two tiles over each other");
        }
        if (rects.Count > 0 && rects.Any(r => Mathf.Abs(r.width - rects[0].width) > .5f)) problems.Add("the tiles aren't all one width");
        Rect window = ScreenRect(phone.Viewport);
        if (rects.Any(r => r.xMin < window.xMin - .5f || r.xMax > window.xMax + .5f)) problems.Add("a tile outside the phone's width");
        // 29 Nov 2026: the header's line for the tile pointed at is apart from the page's words (one line, at most six: ShopSaysRight).
        TMP_Text[] texts = phone.Viewport.GetComponentsInChildren<TMP_Text>(false)
            .Where(t => !string.IsNullOrWhiteSpace(t.text) && t.name != RecapPhone.ShopSaysName).ToArray();
        int words = texts.Sum(t => WordBudget.Words(t.text));
        if (words > RecapPhone.ShopWords) problems.Add($"{words} words (the most is {RecapPhone.ShopWords})");
        TMP_Text small = texts.OrderBy(t => t.fontSize).FirstOrDefault();
        if (small != null && small.fontSize < 22f - .01f) problems.Add($"\"{small.text}\" at {small.fontSize:0.#} px (under 22)");
        what = $"{keys.Count} tiles in {rows.Count} rows ({string.Join(" / ", rows.Select(r => r.Count))}), " +
               string.Join(", ", keys.Select(k => $"{TileWords(k, "Name")} {PriceOn(phone.ContentButton(k))}")) +
               $"; {words} words on the page (at most {RecapPhone.ShopWords}; the rows had about 150)" +
               (problems.Count == 0 ? ", every one 22 px or more" : "; WRONG: " + string.Join("; ", problems));
        return problems.Count == 0;
    }

    // ---------- the phone says it (29 Nov 2026) ----------

    // The pointer comes onto a thing, or leaves it, as the mouse's does: the pointer's own event on the thing itself (Click's way).
    static void Point(Transform target, bool onto)
    {
        if (target == null) return;
        var data = new PointerEventData(EventSystem.current) { position = Centre(target) };
        if (onto) ExecuteEvents.Execute(target.gameObject, data, ExecuteEvents.pointerEnterHandler);
        else ExecuteEvents.Execute(target.gameObject, data, ExecuteEvents.pointerExitHandler);
    }

    // WHAT AN UPGRADE DOES. With the mouse in use: the pointer on each upgrade's tile in turn puts that upgrade's own line (its
    // asset's description, read here from the catalogue) in the Shop's header, six words or fewer, on one line inside the header;
    // off the tile again the header is empty. A pack's tile says nothing there. One photo with the first upgrade pointed at.
    IEnumerator ShopSaysRight(UpgradeManager upgrades)
    {
        yield return Settle();
        TMP_Text line = TextNamed(RecapPhone.ShopSaysName);
        if (phone.ShopSays.Length > 0)
        {
            // The mouse's own pointer was left resting on a tile in the Game view: the check takes it off, and says so.
            Note($"the mouse's own pointer rests on a tile (the header says \"{phone.ShopSays}\"): taken off it for the check");
            Point(ShopTile(phone.ShopSaysKey), false);
            yield return Frames(2);
        }
        Check(line != null && !PadInput.UsingPad && phone.ShopSays.Length == 0,
            $"the Shop's header has its line's place, empty while nothing is pointed at (it says \"{phone.ShopSays}\"; the mouse in use)");
        if (line == null) yield break;
        var said = new List<string>();
        var wrong = new List<string>();
        int judged = 0;
        Transform first = null;
        foreach (UpgradeDefinition def in upgrades.Catalogue)
        {
            if (def == null) continue;
            string key = "upgrade:" + def.name, want = (def.description ?? "").Trim();
            Transform tile = ShopTile(key);
            if (tile == null) { wrong.Add(def.upgradeName + " has no tile"); continue; }
            if (first == null) first = tile;
            Point(tile, true);
            yield return Frames(2);   // the phone reads what is pointed at once a frame
            string shown = line.text;
            int words = WordBudget.Words(shown);
            judged++;
            said.Add($"{def.upgradeName} \"{shown}\" ({words})");
            if (want.Length == 0) wrong.Add(def.upgradeName + "'s asset has no line");
            else if (shown != want) wrong.Add($"{def.upgradeName} shows \"{shown}\" (its asset says \"{want}\")");
            if (phone.ShopSaysKey != key) wrong.Add($"{def.upgradeName}: the header holds the line of \"{phone.ShopSaysKey}\"");
            if (words > RecapPhone.ShopSaysWords) wrong.Add($"{def.upgradeName}'s line has {words} words (the most is {RecapPhone.ShopSaysWords})");
            if (line.preferredWidth > line.rectTransform.rect.width + .5f)
                wrong.Add($"{def.upgradeName}'s line is {line.preferredWidth:0} wide in a place {line.rectTransform.rect.width:0} wide");
            Point(tile, false);
            yield return Frames(2);
            if (line.text.Length > 0) wrong.Add($"{def.upgradeName}'s line stays (\"{line.text}\") with the pointer off its tile");
        }
        int catalogue = upgrades.Catalogue.Count(d => d != null);
        Check(judged > 0 && judged == catalogue && wrong.Count == 0,
            $"the pointer on an upgrade's tile puts its line in the Shop's header ({judged} of {catalogue} judged; at most {RecapPhone.ShopSaysWords} words): " +
            string.Join(", ", said) + (wrong.Count > 0 ? "; WRONG: " + string.Join("; ", wrong) : "; and off the tile the header is empty again"));
        // A pack keeps the line on its own tile and says nothing in the header.
        string cupsKey = RecapPhone.PackKey(ShopInventory.Pack.Cups);
        Point(ShopTile(cupsKey), true);
        yield return Frames(2);
        Check(line.text.Length == 0 && phone.ShopLineOf(cupsKey).Length == 0 && TileWords(cupsKey, "Line").Length > 0,
            $"a pack says nothing in the header (\"{line.text}\"): its line is on its own tile (\"{TileWords(cupsKey, "Line").Replace("\n", " / ")}\")");
        Point(ShopTile(cupsKey), false);
        if (first == null) yield break;
        Point(first, true);
        yield return Frames(2);
        Check(Fits(), "with a line in the header every line still fits the phone's width");
        yield return Photo("05c-shop-says-what-it-does");
        Point(first, false);
        yield return Frames(2);
        Check(line.text.Length == 0, "...and with the pointer gone the header's line is empty again");
    }

    // THE CAFÉ CAN GROW, worked out here from the game (never read from the phone): an evening after the first, a dust sheet still
    // lying, and the till holding the cheapest piece with seats on sale tonight. Why goes in why, either way.
    bool CafeGrowsHere(out string why)
    {
        CafeLayout layout = CafeLayout.Instance;
        DayClock clock = DayClock.Instance;
        ShopEconomy till = ShopEconomy.Instance;
        if (layout == null || clock == null || till == null || ArrangeMode.Instance == null)
        {
            why = "no café to arrange in this scene";
            return false;
        }
        int lying = layout.Sheets.Count(x => x != null && x.Lying), total = layout.Sheets.Count(x => x != null);
        int cheapest = CheapestOnSale(layout);
        why = $"Day {clock.Day}, {lying} of {total} dust sheets lying, ${till.Money} in the till, the cheapest piece with seats on sale ${cheapest}";
        return clock.Day > 1 && lying > 0 && cheapest >= 0 && till.Money >= cheapest;
    }

    // What the cheapest piece of furniture with seats on sale tonight costs, from the catalogue and the day's prices (-1: none on
    // sale). The lead's call of 29 Nov: growth is seats, so a plant ($35, no seats) doesn't count.
    static int CheapestOnSale(CafeLayout layout)
    {
        int cheapest = -1;
        if (layout == null || layout.Catalogue == null || layout.Catalogue.kinds == null) return cheapest;
        foreach (FurnitureDefinition kind in layout.Catalogue.kinds)
        {
            if (kind == null || kind.seats <= 0 || !layout.ForSale(kind)) continue;
            int price = FurnitureRules.PriceToday(kind);
            if (cheapest < 0 || price < cheapest) cheapest = price;
        }
        return cheapest;
    }

    // The Café tile's "!" on an evening after the first. The lab's café is today's (an old save: every piece on, no sheet lying),
    // so one dust sheet is laid for the check and the till set, the phone built again each time (nothing is bought, so nothing is
    // saved): a sheet and $100, "!"; a sheet and $0, bare; $100 and no sheet, bare. Then the sheet and the till as they were.
    IEnumerator CafeBadgeGrows(ShopEconomy till, int day)
    {
        CafeLayout layout = CafeLayout.Instance;
        if (layout == null || ArrangeMode.Instance == null || phone.DockTile(RecapPhone.App.Cafe) == null)
        {
            Note("no café to arrange in this scene: the Café tile's \"!\" isn't checked");
            yield break;
        }
        DustSheet sheet = layout.Sheets.FirstOrDefault(x => x != null && !x.Lying) ?? layout.Sheets.FirstOrDefault(x => x != null);
        int cheapest = CheapestOnSale(layout), total = layout.Sheets.Count(x => x != null);
        Check(sheet != null && cheapest > 0 && cheapest <= 100 && day > 1,
            $"the check can lay a dust sheet (the café has {total}) on an evening after the first (Day {day}), with seats on sale (the cheapest piece with seats ${cheapest})");
        if (sheet == null || cheapest <= 0) yield break;
        int money = till.Money;
        var wasLying = layout.Sheets.Where(x => x != null && x.Lying).ToList();
        bool ownBadge = phone.BadgeShowing(RecapPhone.App.Cafe);

        sheet.SetLying(true);
        till.SetMoney(100);
        phone.RebuildNow();
        yield return null;
        yield return Settle();
        bool grows = CafeGrowsHere(out string whyGrows);
        Check(grows && phone.DockBadge(RecapPhone.App.Cafe) == "!" && phone.BadgeText(RecapPhone.App.Cafe) == "!" && phone.CafeGrowBadge && !phone.FirstTableBadge,
            $"a dust sheet lying and $100 in the till: the Café tile's badge is \"{phone.DockBadge(RecapPhone.App.Cafe)}\" (wants \"!\"; {whyGrows})");
        yield return Photo("01e-tonight-the-cafe-can-grow");

        till.SetMoney(0);
        phone.RebuildNow();
        yield return null;
        yield return Settle();
        bool growsBroke = CafeGrowsHere(out string whyBroke);
        Check(!growsBroke && phone.DockBadge(RecapPhone.App.Cafe) == "" && !phone.BadgeShowing(RecapPhone.App.Cafe),
            $"...with $0 in the till the tile is bare (its badge \"{phone.DockBadge(RecapPhone.App.Cafe)}\"; {whyBroke})");

        foreach (DustSheet other in layout.Sheets) if (other != null && other.Lying) other.SetLying(false);
        till.SetMoney(100);
        phone.RebuildNow();
        yield return null;
        yield return Settle();
        bool growsBare = CafeGrowsHere(out string whyBare);
        Check(!growsBare && phone.DockBadge(RecapPhone.App.Cafe) == "",
            $"...and with $100 and no sheet lying it is bare too (its badge \"{phone.DockBadge(RecapPhone.App.Cafe)}\"; {whyBare})");

        // As it was: the sheets that lay, the till's money, the phone built from them.
        foreach (DustSheet lay in wasLying) lay.SetLying(true);
        till.SetMoney(money);
        phone.RebuildNow();
        yield return null;
        yield return Settle();
        Check(till.Money == money && layout.Sheets.Count(x => x != null && x.Lying) == wasLying.Count && phone.BadgeShowing(RecapPhone.App.Cafe) == ownBadge,
            $"...and the evening's own again (${till.Money} in the till, {wasLying.Count} sheet(s) lying, the Café tile {(ownBadge ? "with its \"!\"" : "bare")})");
    }

    // GUESTS AND SEATS. The count beside the guests' money, worked out here: the guests are the day's record of their money over
    // what one guest pays at the door (PatronSpawner), the seats the room's own (CafeLayout). On Tonight (tonight true) it is
    // there only on an evening the guests paid: on "earned today"'s row, right over the split, clear of "earned today"'s words,
    // inside the card, landed. On Reviews: under the guests' tile, starting at its left edge, inside the money card.
    bool GuestsRight(bool tonight, out string what)
    {
        Looking("the guests' count on " + phone.Current);
        DayClock clock = DayClock.Instance;
        PatronSpawner door = FindAnyObjectByType<PatronSpawner>();
        int each = door != null ? door.PayPerPatron : 0, paid = clock != null ? Mathf.Max(0, clock.PatronIncome) : 0;
        int seats = CafeLayout.Instance != null ? CafeLayout.Instance.Seats : 0;
        TMP_Text line = TextNamed(RecapPhone.GuestsName);
        string shown = line != null ? "\"" + line.text + "\"" : "none";
        if (each <= 0)
        {
            what = $"no guests' door in this scene, or guests who pay nothing: nothing to count (shown: {shown})";
            return line == null;
        }
        if (tonight && paid <= 0)
        {
            what = $"the guests paid nothing, so no count (shown: {shown})";
            return line == null;
        }
        int guests = Mathf.RoundToInt(paid / (float)each);
        string want = $"{guests} guest{(guests == 1 ? "" : "s")}" + (seats > 0 ? $" · {seats} seat{(seats == 1 ? "" : "s")}" : "");
        string sum = $"${paid} at ${each} a guest is {guests}; the room has {seats} seats";
        if (line == null)
        {
            what = $"NO count on the page (wants \"{want}\": {sum})";
            return false;
        }
        Rect g = ScreenRect(line.rectTransform);
        float px = phone.Root.transform.lossyScale.x;
        bool placed;
        string where;
        if (tonight)
        {
            TMP_Text split = TextNamed("Takings split"), earned = TextSaying("earned today");
            Transform card = TonightCardBox();
            if (split == null || earned == null || card == null)
            {
                what = $"{shown}, but not found: {(split == null ? "the split " : "")}{(earned == null ? "\"earned today\" " : "")}{(card == null ? "the card" : "")}";
                return false;
            }
            Rect s = ScreenRect(split.rectTransform), e = ScreenRect(earned.rectTransform), c = ScreenRect((RectTransform)card);
            bool row = Mathf.Abs(g.yMax - e.yMax) <= 1f;
            bool over = g.yMin >= s.yMax - .5f && g.yMin - s.yMax <= 12f * px;
            bool clear = g.xMin >= e.xMin + (earned.preferredWidth + 8f) * px;
            bool inside = g.xMin >= c.xMin - .5f && g.xMax <= c.xMax + .5f;
            bool landed = line.alpha >= .99f;
            placed = row && over && clear && inside && landed;
            where = $"{(row ? "on" : "NOT on")} \"earned today\"'s row, {(over ? "right over" : "NOT right over")} the split (\"{split.text}\"), " +
                    $"{(clear ? "clear of" : "OVER")} \"earned today\", {(inside ? "inside" : "OUTSIDE")} the card{(landed ? "" : ", NOT landed yet")}";
        }
        else
        {
            Transform card = phone.Viewport.GetComponentsInChildren<Transform>(false).FirstOrDefault(x => x.name == "Today");
            Transform tile = card != null ? card.Find("Stat: guests") : null;
            if (tile == null)
            {
                what = $"{shown}, but the money card has no guests' tile";
                return false;
            }
            TMP_Text number = tile.GetComponentsInChildren<TMP_Text>(false).FirstOrDefault(x => x.name == "Number");
            Rect tileBox = ScreenRect((RectTransform)tile), c = ScreenRect((RectTransform)card);
            bool under = g.yMax <= tileBox.yMin + .5f && tileBox.yMin - g.yMax <= 12f * px;
            bool starts = Mathf.Abs(g.xMin - tileBox.xMin) <= 1f;
            bool inside = g.xMin >= c.xMin - .5f && g.xMax <= c.xMax + .5f && g.yMin >= c.yMin - .5f && g.yMax <= c.yMax + .5f;
            int count = phone.Viewport.GetComponentsInChildren<TMP_Text>(false).Count(x => x.name == RecapPhone.GuestsName);
            placed = under && starts && inside && count == 1 && number != null && number.text == "$" + paid;
            where = $"{(under ? "right under" : "NOT under")} the guests' tile (\"{(number != null ? number.text : "?")} guests\"), " +
                    $"{(starts ? "starting at its left edge" : "NOT at its left edge")}, {(inside ? "inside" : "OUTSIDE")} the money card, {count} on the page";
        }
        what = $"{shown} ({sum}), {where}" + (line.text == want ? "" : $"; WRONG: wants \"{want}\"");
        return line.text == want && placed;
    }

    // A REVIEW'S POINTS. Every card of this name ("Review line" on Tonight, "Review" on Reviews), in the order drawn, against these
    // reviews in that order: its verdict's pill says the verdict's word and then its points, signed, as worked out here from
    // ReputationRules ("Loved it +2" ... "Never again -2"; "Fine" alone); the points are inside the pill. The points drawn, added
    // up, go in sum. It fails with nothing to judge.
    bool TagsRight(string cardName, IReadOnlyList<Review> reviews, out string what, out int sum)
    {
        Looking("the verdicts' points on " + cardName);
        sum = 0;
        var drawn = new List<string>();
        var wrong = new List<string>();
        List<Transform> cards = phone.Viewport.GetComponentsInChildren<Transform>(false).Where(t => t.name == cardName).ToList();
        for (int i = 0; i < cards.Count; i++)
        {
            Transform pill = cards[i].GetComponentsInChildren<Transform>(false).FirstOrDefault(t => t.name == "Verdict");
            if (pill == null) { wrong.Add($"row {i + 1} has no verdict"); continue; }
            TMP_Text[] texts = pill.GetComponentsInChildren<TMP_Text>(false);
            TMP_Text word = texts.FirstOrDefault(t => t.name != RecapPhone.PointsName), points = texts.FirstOrDefault(t => t.name == RecapPhone.PointsName);
            string tag = (word != null ? word.text : "?") + (points != null ? " " + points.text : "");
            drawn.Add(tag);
            if (points != null)
            {
                if (int.TryParse(points.text, System.Globalization.NumberStyles.Integer, System.Globalization.CultureInfo.InvariantCulture, out int worthDrawn))
                    sum += worthDrawn;
                else wrong.Add($"row {i + 1}'s points \"{points.text}\" aren't a number");
                Rect p = ScreenRect(points.rectTransform), box = ScreenRect((RectTransform)pill);
                if (p.xMin < box.xMin - .5f || p.xMax > box.xMax + .5f || p.yMin < box.yMin - .5f || p.yMax > box.yMax + .5f) wrong.Add($"row {i + 1}'s points are outside its pill");
                if (word != null && p.xMin < ScreenRect(word.rectTransform).xMin + word.preferredWidth * phone.Root.transform.lossyScale.x - 1f)
                    wrong.Add($"row {i + 1}'s points are over its word");
            }
            if (i >= reviews.Count) continue;
            int worth = ReputationRules.Points(reviews[i]);
            string want = ReputationRules.Label(reviews[i]) + (worth == 0 ? "" : " " + (worth > 0 ? "+" : "") + worth.ToString(System.Globalization.CultureInfo.InvariantCulture));
            if (tag != want) wrong.Add($"row {i + 1} says \"{tag}\" (wants \"{want}\")");
        }
        if (cards.Count != reviews.Count) wrong.Add($"{cards.Count} rows for {reviews.Count} reviews");
        what = $"{string.Join(", ", drawn)} ({cards.Count} judged)" + (wrong.Count > 0 ? "; WRONG: " + string.Join("; ", wrong) : "");
        return cards.Count > 0 && wrong.Count == 0;
    }

    // ---------- the stars' rule on the phone (29 Nov 2026): the promise, the ladder, the café then and now ----------

    // The first n words of a line ("By morning: tables on the pavement", 2: "By morning:").
    static string FirstWords(string line, int n) =>
        string.Join(" ", (line ?? "").Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries).Take(n));

    // THE EVENING'S PROMISE on Tonight's stars card, against this ledger and StarPrizes (never the phone's own table): a star
    // landed today, and the line ends in that star's prize; none landed and stars are still to come, and it ends in the next
    // star's; five in and none new, and there is no line and no mark. Where there is a line: six words at most, not begun as the
    // dark card's "Tomorrow:" is, HQ's mark on its row to its left, under the reputation's line, inside the card; and "New
    // star!" stands once on a star evening and not at all on another. The line as drawn goes in drawn ("" for none).
    bool PromiseRight(ReputationLedger ledger, out string what, out string drawn)
    {
        Looking("the stars card's promise");
        drawn = "";
        int stars = Mathf.Clamp(ledger.StarsEarned, 0, ReputationRules.MaxStars);
        bool landed = ledger.EarnedStarToday;
        string prize = landed ? StarPrizes.Words(stars) : stars < ReputationRules.MaxStars ? StarPrizes.Words(stars + 1) : "";
        Transform card = phone.Viewport.GetComponentsInChildren<Transform>(false).FirstOrDefault(x => x.name == "Stars");
        if (card == null)
        {
            what = "no stars card";
            return false;
        }
        TMP_Text line = card.GetComponentsInChildren<TMP_Text>(false).FirstOrDefault(x => x.name == RecapPhone.PromiseName);
        Transform mark = card.GetComponentsInChildren<Transform>(false).FirstOrDefault(x => x.name == RecapPhone.HqMarkName);
        int newStars = phone.Viewport.GetComponentsInChildren<TMP_Text>(false).Count(x => x.text == "New star!");
        drawn = line != null ? line.text : "";
        if (prize.Length == 0)
        {
            what = $"{stars} stars and none new: {(line == null && mark == null ? "no line and no mark" : $"WRONG: it says \"{drawn}\"")}";
            return line == null && mark == null && newStars == 0;
        }
        if (line == null || mark == null)
        {
            what = $"NO {(line == null ? "line" : "mark")} (wants one ending in \"{prize}\")";
            return false;
        }
        var problems = new List<string>();
        if (!drawn.EndsWith(prize, StringComparison.OrdinalIgnoreCase)) problems.Add($"it doesn't end in StarPrizes' \"{prize}\"");
        int words = WordBudget.Words(drawn);
        if (words > 6) problems.Add($"{words} words (six at most)");
        if (drawn.StartsWith("Tomorrow", StringComparison.OrdinalIgnoreCase)) problems.Add("it begins as the dark card's \"Tomorrow:\" line does");
        if (newStars != (landed ? 1 : 0)) problems.Add($"\"New star!\" stands {newStars} time(s)");
        Rect l = ScreenRect(line.rectTransform), m = ScreenRect((RectTransform)mark), c = ScreenRect((RectTransform)card);
        TMP_Text reputation = card.GetComponentsInChildren<TMP_Text>(false).FirstOrDefault(x => x.text == phone.StarBarLine);
        if (Mathf.Abs(l.center.y - m.center.y) > 2f || m.xMax > l.xMin + .5f) problems.Add("HQ's mark isn't on its row to its left");
        if (reputation == null || l.yMax > ScreenRect(reputation.rectTransform).yMin + .5f) problems.Add("it isn't under the reputation's line");
        if (l.xMin < c.xMin - .5f || l.xMax > c.xMax + .5f || l.yMin < c.yMin - .5f || m.yMin < c.yMin - .5f) problems.Add("it runs outside the card");
        what = $"\"{drawn}\" ({words} words; {stars} stars, {(landed ? "one new today" : "none new")}; StarPrizes: \"{prize}\"), HQ's mark before it" +
               (problems.Count > 0 ? "; WRONG: " + string.Join("; ", problems) : "");
        return problems.Count == 0;
    }

    // WHAT EACH STAR BRINGS on the Quests page, with this many stars shown: in the ladder's card ("A second Ace's") five prize
    // lines, the n-th StarPrizes.Words(n), at most four words, once on the whole page, right under its own rung's name with HQ's
    // mark before it at the name's left edge; the mark of a rung that is done another colour than a rung's still to do; as many
    // rungs ticked as stars; and no sixth line (the lease's row has none).
    bool LadderRight(int stars, out string what)
    {
        Looking("HQ's ladder on Quests");
        Transform card = phone.Viewport.GetComponentsInChildren<Transform>(false).FirstOrDefault(x => x.name == "Quest: " + Quests.SecondAces);
        if (card == null)
        {
            what = "no ladder on the page";
            return false;
        }
        TMP_Text[] texts = card.GetComponentsInChildren<TMP_Text>(false);
        List<TMP_Text> prizes = texts.Where(x => x.name == RecapPhone.PrizeName).ToList();
        List<Transform> marks = card.GetComponentsInChildren<Transform>(false).Where(x => x.name == RecapPhone.HqMarkName).ToList();
        TMP_Text[] page = phone.Viewport.GetComponentsInChildren<TMP_Text>(false);
        var problems = new List<string>();
        var said = new List<string>();
        var doneInks = new List<Color>();
        var toDoInks = new List<Color>();
        int judged = 0;
        for (int star = 1; star <= ReputationRules.MaxStars; star++)
        {
            string want = StarPrizes.Words(star);
            QuestStep step = Quests.FindStep(Quests.StepStar(star), out _);
            TMP_Text prize = star - 1 < prizes.Count ? prizes[star - 1] : null;
            Transform mark = star - 1 < marks.Count ? marks[star - 1] : null;
            TMP_Text name = step != null ? texts.FirstOrDefault(x => x.name == "Step" && x.text == step.words) : null;
            if (prize == null || mark == null || name == null || want.Length == 0)
            {
                problems.Add($"star {star}: {(want.Length == 0 ? "StarPrizes has no words" : prize == null ? "no prize line" : mark == null ? "no mark" : "no rung's name")}");
                continue;
            }
            judged++;
            said.Add($"{name.text}: \"{prize.text}\"");
            if (prize.text != want) problems.Add($"star {star} says \"{prize.text}\" (StarPrizes: \"{want}\")");
            if (WordBudget.Words(prize.text) > Quests.StepWords) problems.Add($"star {star}'s line has {WordBudget.Words(prize.text)} words (four at most)");
            int times = page.Count(x => x.text == want);
            if (times != 1) problems.Add($"\"{want}\" stands {times} times on the page");
            Rect p = ScreenRect(prize.rectTransform), m = ScreenRect((RectTransform)mark), n = ScreenRect(name.rectTransform);
            float px = phone.Root.transform.lossyScale.x;
            if (p.yMax > n.yMin + 4f * px || n.yMin - p.yMax > 14f * px) problems.Add($"star {star}'s line isn't right under its name");
            if (Mathf.Abs(m.xMin - n.xMin) > 1f || m.xMax > p.xMin + .5f || Mathf.Abs(m.center.y - p.center.y) > 2f) problems.Add($"star {star}'s mark isn't before its line, at the name's left edge");
            Image face = mark.GetComponent<Image>();
            if (face != null) (star <= stars ? doneInks : toDoInks).Add(face.color);
        }
        if (prizes.Count != ReputationRules.MaxStars) problems.Add($"{prizes.Count} prize lines (five rungs; the lease has none)");
        if (doneInks.Count > 0 && toDoInks.Count > 0 && doneInks.Any(a => toDoInks.Any(b => SameColour(a, b)))) problems.Add("a done rung's mark is the colour of a rung's still to do");
        int ticked = card.GetComponentsInChildren<Transform>(false).Count(x => x.name == "Step done");
        if (ticked != stars) problems.Add($"{ticked} rungs ticked (wants {stars})");
        what = $"{string.Join(", ", said)} ({judged} of {ReputationRules.MaxStars} judged; {ticked} ticked" +
               (doneInks.Count > 0 && toDoInks.Count > 0 ? ", their marks grey" : "") + ")" + (problems.Count > 0 ? "; WRONG: " + string.Join("; ", problems) : "");
        return judged == ReputationRules.MaxStars && problems.Count == 0;
    }

    // The ladder at no stars and at five, on made-up ledgers shown with the phone's Preview (the ladder follows them, as HQ's road
    // does; nothing is saved), a photo of each; on the way, Tonight at five stars promises nothing more. Then the evening's own
    // Quests page again, where the check goes on from.
    IEnumerator LadderAtNoneAndFive(int day)
    {
        var none = new ReputationLedger();
        none.Restore(0, 0, day, false, null);
        phone.Preview(none);
        phone.Open(RecapPhone.App.Franchise);
        yield return null;
        yield return Settle();
        bool noneFine = LadderRight(0, out string noneSay);
        Check(noneFine && phone.Current == RecapPhone.App.Franchise, "...and with no star yet every rung still says what it brings: " + noneSay);
        Check(Fits(), "every line fits the phone's width");
        yield return Photo("04b-quests-no-stars");

        var five = new ReputationLedger();
        five.Restore(ReputationRules.StarThresholds[ReputationRules.MaxStars - 1] + 10, ReputationRules.MaxStars, day, false, null);
        phone.Preview(five);   // (it opens Tonight)
        yield return null;
        yield return Settle();
        bool fiveQuiet = PromiseRight(five, out string fiveSay, out _);
        Check(five.StarsEarned == ReputationRules.MaxStars && fiveQuiet, "with the five stars in, Tonight's stars card promises nothing more: " + fiveSay);
        phone.Open(RecapPhone.App.Franchise);
        yield return null;
        yield return Settle();
        bool fiveFine = LadderRight(ReputationRules.MaxStars, out string fiveLadder);
        Check(fiveFine, "...and at five stars the ladder is the record of what HQ sent: " + fiveLadder);
        Check(Fits(), "every line fits the phone's width");
        yield return Photo("04c-quests-five-stars");

        phone.Preview(null);
        phone.Open(RecapPhone.App.Franchise);
        yield return null;
        yield return Settle();
        Check(phone.Current == RecapPhone.App.Franchise && LadderRight(SaveManager.Instance.Reputation.StarsEarned, out _),
            "...and the evening's own Quests page again");
    }

    // A picture for the then-and-now card, the album's size (960 x 540), drawn here: a street from above with a room where the
    // café stands in the album's own pictures (columns 283 to 678, rows 110 to 420 from the bottom) and this many tables in it,
    // so the card's cut to the café shows the room whole and the street's edge round it. The check's own; let go at its end.
    static Texture2D RoomPicture(string name, int tables)
    {
        const int width = 960, height = 540;
        var pixels = new Color32[width * height];
        Color32 street = new Color32(58, 56, 54, 255), floor = new Color32(196, 170, 132, 255), table = new Color32(92, 62, 40, 255);
        for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
                pixels[y * width + x] = x >= 283 && x <= 678 && y >= 110 && y <= 420 ? floor : street;
        for (int i = 0; i < tables; i++)
        {
            int cx = 330 + i % 4 * 95, cy = 190 + i / 4 * 130;
            for (int y = cy - 22; y < cy + 22; y++)
                for (int x = cx - 22; x < cx + 22; x++)
                    pixels[y * width + x] = table;
        }
        var picture = new Texture2D(width, height, TextureFormat.RGBA32, false) { name = name };
        picture.SetPixels32(pixels);
        picture.Apply(false);
        return picture;
    }

    void DropPictures()
    {
        if (albumThen != null) Destroy(albumThen);
        if (albumNow != null) Destroy(albumNow);
        albumThen = albumNow = null;
    }

    // THE CAFÉ THEN AND NOW on Tonight, with the check's own pictures in the album's place (RecapPhone.PreviewAlbum): on a plain
    // evening (this made-up ledger, no star yet) with one picture only, no card and one screen (it takes two: the photo review's
    // item 4); on the evening's own (a star evening) two, cut alike; then none. Ends on the evening's own with no card, as the
    // rest of the check reads it.
    IEnumerator ThenAndNow(ReputationLedger plain, int day)
    {
        albumThen = RoomPicture("Recap phone check - then", 3);
        albumNow = RoomPicture("Recap phone check - now", 8);

        // 1. The first evening's: one picture only, on the plain evening already up (given as the album gives it while only one
        // exists: its newest is its first). No card, and one screen.
        phone.PreviewAlbum(albumThen, 1, albumThen, 1);
        yield return null;
        yield return Settle();
        bool oneFine = AlbumRight(albumThen, 1, albumThen, 1, out string oneSay);
        Looking("Tonight's scroll range with one picture");
        Check(oneFine && phone.ScrollRange <= .5f,
            $"with only one picture (Day 1's) there is no then-and-now card ({oneSay}), and Tonight is one screen ({phone.ScrollRange:0} over)");
        Check(WithinBudget(out string oneBudget) && Fits(), "...within the budget, every line fitting: " + oneBudget);
        yield return Photo("01g-tonight-plain-evening-one-picture-no-card");

        // 2. The evening's own (a star landed) with two.
        phone.Preview(null);
        phone.PreviewAlbum(albumThen, 1, albumNow, day);
        yield return null;
        yield return Settle();
        bool twoFine = AlbumRight(albumThen, 1, albumNow, day, out string twoSay);
        Check(twoFine, "with two pictures it shows the first morning beside this one, both cut to the café alike: " + twoSay);
        Transform card = phone.Viewport.GetComponentsInChildren<Transform>(false).FirstOrDefault(x => x.name == RecapPhone.AlbumName);
        Looking("the then-and-now card in the window");
        Check(card != null && phone.IsFullyVisible((RectTransform)card) && phone.ScrollOffset <= .5f,
            $"...the takings, the stars and both pictures show before any scroll; the reviews follow ({phone.ScrollRange:0} to scroll)");
        Check(WithinBudget(out string twoBudget) && Fits(), "...within the budget, every line fitting: " + twoBudget);
        yield return Photo("01f-tonight-star-evening-then-and-now");

        // 3. None: no card; and the pictures are whole (the phone built itself again twice and never destroyed them).
        phone.PreviewAlbum(null, 0, null, 0);
        yield return null;
        yield return null;
        yield return Settle();
        bool noneFine = AlbumRight(null, 0, null, 0, out string noneSay);
        Check(noneFine && albumThen != null && albumNow != null && albumThen.width == 960 && albumNow.height == 540,
            $"with no picture there is no card ({noneSay}), and the two pictures are still whole (the phone never destroys a picture it showed)");
        Looking("Tonight's scroll range with no card");
        Check(phone.ScrollRange <= .5f, $"...and Tonight is one screen again ({phone.ScrollRange:0} over)");
    }

    // The then-and-now card as drawn against the pictures and days given (null for none): no card unless there are two pictures
    // of two days; with two, "then" left of "now", the same size, each showing its own picture through the same cut (the
    // RawImage's uvRect, inside the picture and smaller than it), its frame in the cut's own shape (the cut's width over its
    // height in the picture's pixels against the frame's as drawn: within 2 in 100, so nothing is stretched), inside the card,
    // its day ("Day 3") right under it and nothing else written on the card; the card after the stars card and before the first
    // review line. What it found goes in what.
    bool AlbumRight(Texture first, int firstDay, Texture latest, int latestDay, out string what)
    {
        Looking("the then-and-now card");
        Transform[] all = phone.Viewport.GetComponentsInChildren<Transform>(false);
        Transform card = all.FirstOrDefault(x => x.name == RecapPhone.AlbumName);
        int want = first != null && latest != null && first != latest && firstDay != latestDay ? 2 : 0;
        if (want == 0)
        {
            what = card == null ? "no card" : "WRONG: a card without two pictures to show";
            return card == null && phone.AlbumPictures == 0;
        }
        if (card == null)
        {
            what = $"NO card (wants {want} picture(s))";
            return false;
        }
        var problems = new List<string>();
        Transform then = card.Find(RecapPhone.AlbumThenName), now = card.Find(RecapPhone.AlbumNowName);
        TMP_Text[] words = card.GetComponentsInChildren<TMP_Text>(false);
        Rect c = ScreenRect((RectTransform)card);
        float px = phone.Root.transform.lossyScale.x;
        var said = new List<string>();
        var cuts = new List<Rect>();
        void Judge(Transform frame, Texture picture, int day, string which)
        {
            if (frame == null) { problems.Add($"no \"{which}\" picture"); return; }
            RawImage shown = frame.GetComponentInChildren<RawImage>(false);
            Rect f = ScreenRect((RectTransform)frame);
            string shapes = "";
            if (shown == null || shown.texture != picture) problems.Add($"\"{which}\" doesn't show its own picture");
            else if (shown.raycastTarget) problems.Add($"\"{which}\" catches clicks");
            else
            {
                // The cut, and the frame against it: the part shown is cut.width x cut.height of the picture's own pixels.
                Rect cut = shown.uvRect, photo = ScreenRect(shown.rectTransform);
                cuts.Add(cut);
                float drawn = photo.width / Mathf.Max(1f, photo.height);
                float cutShape = cut.width * picture.width / Mathf.Max(1f, cut.height * picture.height);
                shapes = $", its cut {cut.width * picture.width:0} x {cut.height * picture.height:0} px of the picture ({cutShape:0.000} to 1) drawn {drawn:0.000} to 1";
                if (cut.xMin < -.001f || cut.yMin < -.001f || cut.xMax > 1.001f || cut.yMax > 1.001f) problems.Add($"\"{which}\"'s cut runs outside its picture");
                if (cut.width > .9f || cut.height > .9f) problems.Add($"\"{which}\" shows the whole picture ({cut.width:0.00} of its width): the café is small in it");
                if (Mathf.Abs(drawn / cutShape - 1f) > .02f) problems.Add($"\"{which}\" is stretched: its cut is {cutShape:0.000} to 1, drawn {drawn:0.000} to 1");
            }
            if (f.xMin < c.xMin - .5f || f.xMax > c.xMax + .5f || f.yMin < c.yMin - .5f || f.yMax > c.yMax + .5f) problems.Add($"\"{which}\" outside the card");
            TMP_Text when = words.FirstOrDefault(x => x.name == RecapPhone.AlbumDayName && x.text == "Day " + day);
            if (when == null) problems.Add($"no \"Day {day}\" under \"{which}\"");
            else
            {
                Rect w = ScreenRect(when.rectTransform);
                if (w.yMax > f.yMin + .5f || f.yMin - w.yMax > 10f * px || Mathf.Abs(w.center.x - f.center.x) > 2f) problems.Add($"\"Day {day}\" isn't right under \"{which}\"");
            }
            said.Add($"{which} {f.width / px:0} x {f.height / px:0}, \"Day {day}\"{shapes}");
        }
        Transform starsCard = all.FirstOrDefault(x => x.name == "Stars"), review = all.FirstOrDefault(x => x.name == "Review line");
        if (starsCard == null || c.yMax > ScreenRect((RectTransform)starsCard).yMin + .5f) problems.Add("the card isn't under the stars card");
        if (review != null && c.yMin < ScreenRect((RectTransform)review).yMax - .5f) problems.Add("the card isn't over the reviews");
        Judge(then, first, firstDay, "then");
        Judge(now, latest, latestDay, "now");
        if (then != null && now != null)
        {
            Rect a = ScreenRect((RectTransform)then), b = ScreenRect((RectTransform)now);
            if (a.xMax > b.xMin + .5f) problems.Add("\"then\" isn't left of \"now\"");
            if (Mathf.Abs(a.width - b.width) > .5f || Mathf.Abs(a.height - b.height) > .5f || Mathf.Abs(a.yMax - b.yMax) > .5f) problems.Add("the two pictures aren't one size, side by side");
        }
        if (cuts.Count != 2) problems.Add($"{cuts.Count} cuts read (two pictures)");
        else if (cuts[0] != cuts[1]) problems.Add($"the two pictures are cut differently ({cuts[0]} and {cuts[1]})");
        else if (cuts[0] != RecapPhone.AlbumCrop) problems.Add($"the cut drawn ({cuts[0]}) isn't the phone's named one ({RecapPhone.AlbumCrop})");
        if (words.Length != want) problems.Add($"{words.Length} labels on the card (only the {want} day(s))");
        if (phone.AlbumPictures != want) problems.Add($"the phone counts {phone.AlbumPictures} picture(s)");
        what = string.Join("; ", said) + (problems.Count > 0 ? "; WRONG: " + string.Join("; ", problems) : "; both cut alike, under the stars card, over the reviews, nothing else written");
        return problems.Count == 0;
    }

    // A Shop tile by its price's key, as drawn; the words named part on it ("Name", "Line"); whether it wears a badge; how many of
    // its level dots are of this kind ("Level bought", "Level to come").
    Transform ShopTile(string key) => phone.Viewport.GetComponentsInChildren<Transform>(false).FirstOrDefault(t => t.name == "Shop tile: " + key);

    string TileWords(string key, string part)
    {
        Transform tile = ShopTile(key);
        TMP_Text words = tile != null ? tile.GetComponentsInChildren<TMP_Text>(false).FirstOrDefault(t => t.name == part) : null;
        return words != null ? words.text : "";
    }

    bool TileBadged(string key)
    {
        Transform tile = ShopTile(key);
        return tile != null && tile.Cast<Transform>().Any(t => t.gameObject.activeSelf && t.name == "Badge");
    }

    int DotsOn(string key, string kind)
    {
        Transform tile = ShopTile(key);
        return tile != null ? tile.GetComponentsInChildren<Transform>(false).Count(t => t.name == kind) : 0;
    }

    // The Shop's till as a chip by its title (7 Nov 2026: "Till", RecapPhone.AppHeader's chip): its words, "" for none.
    string TillChip()
    {
        Transform chip = phone.Viewport.GetComponentsInChildren<Transform>(false).FirstOrDefault(t => t.name == "Till");
        TMP_Text words = chip != null ? chip.GetComponentInChildren<TMP_Text>(false) : null;
        return words != null ? words.text : "";
    }

    // A fact learned today, as Notes marks it after its line (7 Nov 2026: "New" in title case; it was "NEW").
    static readonly string NewMark = ">" + RecapPhone.NewWord + "<";

    // HQ's road (16 Nov 2026; storyboard 1's map piece): five stops left to right on one road, San Francisco first (Ace's in colour,
    // the biggest), Seattle next (greyed "to come" until the five stars, then "open"), two "?" and HQ last; the city's five stars
    // under its picture, the earned ones gold; the dashes behind the stops.
    bool HqRoadRight(ReputationLedger rep, out string what)
    {
        Looking("HQ's road");
        int stars = Mathf.Clamp(rep.StarsEarned, 0, ReputationRules.MaxStars);
        bool five = stars >= ReputationRules.MaxStars;
        Transform card = phone.Viewport.GetComponentsInChildren<Transform>(false).FirstOrDefault(x => x.name == "HQ's road");
        if (card == null)
        {
            what = "no road";
            return false;
        }
        Transform[] inside = card.GetComponentsInChildren<Transform>(false);
        var stops = new List<Transform>();
        for (int i = 0; i < RecapPhone.RoadStops.Length; i++)
            stops.Add(inside.FirstOrDefault(x => x.name == RecapPhone.RoadStopName(i, five)));
        bool all = stops.All(s => s != null);
        bool inOrder = all && Enumerable.Range(1, stops.Count - 1).All(i => ScreenRect((RectTransform)stops[i]).center.x > ScreenRect((RectTransform)stops[i - 1]).xMax);
        bool hereBiggest = all && stops.Skip(1).All(s => ScreenRect((RectTransform)s).width < ScreenRect((RectTransform)stops[0]).width);
        List<Transform> marks = inside.Where(x => x.name.StartsWith("Road star ", StringComparison.Ordinal)).OrderBy(x => x.name, StringComparer.Ordinal).ToList();
        int gold = marks.Count(m => m.Find("Earned") != null);
        Rect hereRect = all ? ScreenRect((RectTransform)stops[0]) : default;
        bool under = all && marks.Count > 0 && marks.All(m =>
        {
            Rect r = ScreenRect((RectTransform)m);
            return r.center.x > hereRect.xMin - 30f && r.center.x < hereRect.xMax + 30f && r.yMax <= hereRect.yMin;   // under it (y up)
        });
        bool road = inside.Any(x => x.name == "Road") && inside.Count(x => x.name == "Dash") >= 10;
        what = string.Join(" | ", stops.Select((s, i) => s != null ? s.name : "NO " + RecapPhone.RoadStopName(i, five))) +
               $" | {(inOrder ? "left to right" : "NOT in order")}, {(hereBiggest ? "San Francisco the biggest" : "San Francisco NOT the biggest")}" +
               $" | {marks.Count} stars, {gold} gold ({stars}){(under ? " under San Francisco" : " NOT under San Francisco")} | {(road ? "on a dashed road" : "NO road")}";
        return all && inOrder && hereBiggest && marks.Count == ReputationRules.MaxStars && gold == stars && under && road;
    }

    // The Café tile opens Arrange the café in one press (N048: "...that I could be able to upgrade or increase whatever I want with
    // furniture"); the phone drops away for it, and leaving Arrange brings it back up. 7 Nov 2026 (ONE BAR ON EVERY PAGE): the tile is
    // on every page's bar, so it is pressed from the home and from the Shop, and the phone comes back on the page it was pressed from
    // (RecapUI.ReturnFromArrange; it always came back on the Shop, where YOUR CAFÉ's button was). Then the home again.
    IEnumerator CafeInOnePress(RecapPhone.App from)
    {
        ArrangeMode arrange = ArrangeMode.Instance;
        if (arrange == null || CafeLayout.Instance == null)
        {
            Check(phone.DockTile(RecapPhone.App.Cafe) == null, "no café to arrange in this scene, and no Café tile");
            yield break;
        }
        if (phone.Current != from)
        {
            phone.Open(from);
            yield return null;
        }
        yield return Settle();
        Button cafe = phone.DockTile(RecapPhone.App.Cafe);
        string where = from == RecapPhone.App.Tonight ? "the home" : "the " + phone.LabelOf(from);
        Check(cafe != null && Clickable(cafe), $"on {where}, the Café tile can be clicked (on top: {LastHit})");
        if (cafe == null) yield break;
        Click(cafe);
        yield return Until(() => ArrangeMode.Active, 3f, "...one press opens Arrange the café (the phone drops away)");
        if (!ArrangeMode.Active) yield break;
        yield return Seconds(ArrangeMode.EaseSeconds + .2f);
        arrange.Close();
        yield return Until(() => !ArrangeMode.Active && RecapUI.Showing && phone.Root.activeInHierarchy && phone.Current == from, 3f,
            $"...and leaving Arrange brings the phone back up, on {where}, where the tile was pressed");
        yield return Settle();
        if (from != RecapPhone.App.Tonight) yield return PressKey(Key.Digit1, RecapPhone.App.Tonight, "...and 1 brings the home back");
    }

    // The order the plan groups a person's facts in (where, when, what they own, what they said; then who they are to someone, Ace's
    // secrets), written out here so the check doesn't read the phone's own table. A fact with no kind is what was said.
    static readonly string[] KindOrder =
    {
        Notebook.Kinds.Address, Notebook.Kinds.Schedule, Notebook.Kinds.Possession, Notebook.Kinds.Claim,
        Notebook.Kinds.Relationship, Notebook.Kinds.Secret
    };

    static int KindRank(string kind)
    {
        int at = Array.IndexOf(KindOrder, kind ?? "");
        return at >= 0 ? at : Array.IndexOf(KindOrder, Notebook.Kinds.Claim);
    }

    // By kind in KindOrder, newest first within a kind.
    static bool Grouped(IReadOnlyList<RecapPhone.NoteLine> lines)
    {
        for (int i = 1; i < lines.Count; i++)
        {
            int a = KindRank(lines[i - 1].fact.kind), b = KindRank(lines[i].fact.kind);
            if (b < a || b == a && lines[i].fact.day > lines[i - 1].fact.day) return false;
        }
        return true;
    }

    // The lines' words appear in this order in text.
    static bool InOrder(string text, IEnumerable<RecapPhone.NoteLine> lines)
    {
        int at = -1;
        foreach (RecapPhone.NoteLine line in lines)
        {
            int next = text.IndexOf(NotebookRecap.Sentence(line.fact.text), StringComparison.Ordinal);
            if (next <= at) return false;
            at = next;
        }
        return true;
    }

    // The Notes page (his N155: "this is just word vomit... I'm not reading all this as a player"; his D6: "Notes grouped and folded,
    // three facts shown"): one person opened, as RecapPhone.NotesOf orders them. Nothing lapsed and a twin once (the callers check
    // which); by kind, newest first; three shown and today's wherever they fall, each with its kind's chip and today's marked "New";
    // "N more" its own button, which shows the rest in their places; a second tap of the card closes it. Photographed both ways.
    IEnumerator NotesPage(NotebookPerson person, Notebook book, int day, string photo, string whose)
    {
        List<RecapPhone.NoteLine> lines = RecapPhone.NotesOf(person, book, day);
        List<RecapPhone.NoteLine> shown = lines.Where(l => !l.folded).ToList(), folded = lines.Where(l => l.folded).ToList();
        int fresh = lines.Count(l => l.fresh);
        Button row = phone.ContentButton("person:" + person.who);
        Check(row != null && Clickable(row), $"{person.name}'s row can be tapped ({whose} notebook)");
        if (row == null) yield break;
        Click(row);
        yield return null;
        yield return Settle();
        string open = phone.ContentText();
        int wantShown = Mathf.Min(lines.Count, RecapPhone.NotesShown) + lines.Skip(RecapPhone.NotesShown).Count(l => l.fresh);
        Check(phone.OpenPerson == person.who && shown.Count == wantShown && shown.All(l => open.Contains(NotebookRecap.Sentence(l.fact.text)))
              && folded.All(l => !open.Contains(NotebookRecap.Sentence(l.fact.text))),
            $"a tap opens {person.name}: {shown.Count} shown, {folded.Count} folded ({lines.Count} of the {person.facts.Count} in the notebook)");
        Check(folded.Count == 0 ? phone.ContentButton("fold:" + person.who) == null
                                : phone.ContentButton("fold:" + person.who) != null && open.Contains($"{folded.Count} more"),
            folded.Count == 0 ? "...nothing folded, no \"more\"" : $"...the rest behind its own button, \"{folded.Count} more\"");
        Check(Grouped(lines) && InOrder(open, shown), "...by kind (where they live, when, what they own, what was said, who to, secrets), newest first in each");
        if (lines.Any(l => l.fact.kind == Notebook.Kinds.Address))
            Check(lines[0].fact.kind == Notebook.Kinds.Address && open.Contains(NotebookRecap.Sentence(lines[0].fact.text)),
                $"...where they live comes first (\"{NotebookRecap.Sentence(lines[0].fact.text)}\")");
        Transform card = phone.Viewport.GetComponentsInChildren<Transform>(false).FirstOrDefault(x => x.name == "Person" && x.GetComponentsInChildren<Transform>(false).Any(c => c.name == "Fact"));
        int chips = card != null ? card.GetComponentsInChildren<Transform>(false).Count(x => x.name.StartsWith("Kind - ", StringComparison.Ordinal)) : 0;
        Check(chips == shown.Count && shown.All(l => card != null && card.GetComponentsInChildren<Transform>(false).Any(x => x.name == "Kind - " + NoteIcons.ForFact(l.fact))),
            $"...each with its kind's chip, the night page's mark ({chips} for {shown.Count})");
        if (lines.Any(l => l.fact.sure == Notebook.Sureness.Hunch && !l.folded)) Check(open.Contains("(hunch)"), "...a guess says so (\"hunch\")");
        // 7 Nov 2026: "New" in title case (it was "NEW"), at 22 px (92% of the line's 24: the round's floor).
        Check(Count(open, NewMark) == fresh && Count(open, ">NEW<") == 0 && lines.Where(l => l.fresh).All(l => !l.folded),
            $"...today's are marked \"{RecapPhone.NewWord}\" and never folded ({Count(open, NewMark)} of {fresh})");
        Check(Fits(), "every line fits the phone's width");
        yield return Photo(photo);
        if (folded.Count > 0)
        {
            Button more = phone.ContentButton("fold:" + person.who);
            Check(more != null && Clickable(more), $"\"{folded.Count} more\" can be pressed");
            Click(more);
            yield return null;
            yield return Settle();
            string all = phone.ContentText();
            Check(phone.UnfoldedPerson == person.who && lines.All(l => all.Contains(NotebookRecap.Sentence(l.fact.text))) && InOrder(all, lines)
                  && phone.ContentButton("fold:" + person.who) == null,
                $"...it shows the rest, all {lines.Count} in their places");
            Check(Fits(), "every line fits the phone's width");
            yield return Photo(photo + "-all");
        }
        Click(phone.ContentButton("person:" + person.who));
        yield return null;
        Check(phone.OpenPerson == "" && Count(phone.ContentText(), NewMark) == 0, "…and a second tap closes them");
    }

    // His Day 3 Grace page (1 Nov, F2203-F2212), made up for the Notes page: what the game wrote him, on the days he learned it
    // (her camera story and Barnaby on Day 1, taking Barnaby that night, the guest's gossip and his word on the cups on Day 2, her
    // photo today). Built from the game's own writers (NotebookEntries, NightThings), so a rewritten line is checked as it reads.
    static Notebook HisGracePage(int today)
    {
        var book = new Notebook();
        string grace = NotebookEntries.GraceName;
        foreach (NotebookFactData fact in NotebookEntries.GraceIntake(grace)) book.Learn(fact, 1);
        book.Learn(NightThings.Mentioned(NightThings.GnomeOfGrace, grace), 1);
        book.Learn(NightThings.Taken(NightThings.GnomeOfGrace, grace, true), 1);
        book.Learn(NotebookEntries.Overheard(NotebookEntries.GossipFor(NotebookEntries.GossipGraceCups)), 2);
        book.Learn(NotebookEntries.Overheard(NotebookEntries.GossipFor(NotebookEntries.GossipGraceFilm)), 2);
        book.Learn(NightThings.Mentioned(NightThings.CupsOfGrace, grace), 2);
        book.Learn(NotebookEntries.GraceReturn(grace, GracePhotoOutcome.Clear), today);
        return book;
    }

    // How many things of this name are on the phone now.
    int CountNamed(string name) => phone == null || phone.Root == null ? 0 : phone.Root.GetComponentsInChildren<Transform>(false).Count(x => x.name == name);

    // The words on a button (a price: "$12").
    static string PriceOn(Button button) => button != null ? button.GetComponentInChildren<TMP_Text>(true)?.text ?? "" : "";

    // ---------- waiting, photos and the report ----------

    IEnumerator Until(Func<bool> condition, float seconds, string what)
    {
        float until = Time.realtimeSinceStartup + seconds;
        while (!Safe(condition) && Time.realtimeSinceStartup < until) yield return null;
        lastWait = Safe(condition);
        Check(lastWait, what + (lastWait ? "" : $" (gave up after {seconds:0} s)"));
    }

    static bool Safe(Func<bool> condition)
    {
        try { return condition(); }
        catch (Exception) { return false; }
    }

    static IEnumerator Seconds(float seconds)
    {
        float until = Time.realtimeSinceStartup + seconds;
        while (Time.realtimeSinceStartup < until) yield return null;
    }

    static IEnumerator Frames(int count)
    {
        for (int i = 0; i < count; i++) yield return null;
    }

    // 23 Oct 2026: waits until nothing on the phone moves (RecapPhone.Settled), so what's read next is where things come to rest,
    // not where they are on the way (a slide, rows arriving, a squish, the ring's glide).
    // Fix round 3 (his Mac's run of 2 Nov, 00:22, Run In Background on, another app in front):
    //   - Up to three seconds of real time, not one. Reviews' lines and pictures were read while it still moved: this wait gave
    //     up after its second (3.4 s to 5.0 s in that report), and the photo straight after found the phone still. The phone's
    //     motions are all under 0.25 s on its own clock (TheMotion checks that), but a slow frame after a build doesn't count on
    //     that clock (RecapPhone.Now), so in real time they can run past a second. When it does give up, the report says what
    //     was still moving (RecapPhone.MovingNow), and the read after it is still caught as mid-motion.
    //   - And the canvas has drawn what was built. The Franchise tile's click "found Screen on top": the home had been built again
    //     (Preview(null)) straight after a photo, whose last step runs at the frame's end, after that frame was drawn. One frame
    //     later the raycast skipped the tile, which UGUI does for a Graphic the canvas hasn't drawn yet (its depth is still -1),
    //     and hit the dim Screen behind the phone. No player can click there then (the game builds before the canvas draws: in
    //     LateUpdate or in a click's own handler), so the check waits the frame a player's eye would.
    IEnumerator Settle(float seconds = 3f)
    {
        float until = Time.realtimeSinceStartup + seconds;
        while (phone != null && !phone.Settled && Time.realtimeSinceStartup < until) yield return null;
        if (phone != null && !phone.Settled) Note($"the phone was still moving after {seconds:0} s: {phone.MovingNow}");
        for (int i = 0; i < 3 && Undrawn(); i++) yield return null;
    }

    // True while something on the phone a click could land on hasn't been drawn by the canvas yet (built after the last frame was
    // drawn): a raycast passes over it until then.
    bool Undrawn() => phone != null && phone.Root != null && phone.Root.activeInHierarchy
                      && phone.Root.GetComponentsInChildren<Graphic>(false).Any(g => g.raycastTarget && !g.canvasRenderer.cull && g.depth < 0);

    // A read of the phone's look (a place, a size, a colour, a photo): counted, and kept if the phone was still moving, for the
    // check at the end ("nothing read a mid-motion position").
    void Looking(string what)
    {
        looks++;
        if (phone != null && !phone.Settled) lookedMoving.Add(what);
    }

    // A photo, once the phone is still (23 Oct); moving: the one taken mid-motion on purpose (05b), which isn't waited for, isn't
    // counted as a read, and isn't word-checked (Review 2 would read its fading words as faint: a moment, not a screen).
    IEnumerator Photo(string name, bool moving = false)
    {
        if (!moving) yield return Settle();
#if UNITY_EDITOR
        // The editor draws a shader it is still compiling in plain cyan (the first time the phone's screen is
        // drawn on a machine, say): wait for it, then one more frame drawn with the real thing.
        float until = Time.realtimeSinceStartup + 10f;
        while (UnityEditor.ShaderUtil.anythingCompiling && Time.realtimeSinceStartup < until) yield return null;
        yield return null;
#endif
        yield return new WaitForEndOfFrame();
        if (moving) shotMoving = phone != null && !phone.Settled;
        else Looking("photo " + name);
        Texture2D shot = ScreenCapture.CaptureScreenshotAsTexture();
        if (!moving)
        {
            // Review 2: the words in this photo, measured (reads the shot only; never throws). 16 Nov 2026 (round 1; the ledger's
            // hole 2): every label whole as TextMesh Pro drew it and no fact said twice, or a FAILED check naming them.
            ReviewScreen.Result words = ReviewScreen.Scan(shot, folder, name);
            if (words.cuts == null || words.doubles == null)
                Check(false, $"{name}: the words on the screen were read as drawn (the word check is off this session, PlayerPrefs {ReviewScreen.OffKey}, or it failed)");
            else
            {
                foreach (string cut in words.cuts) Check(false, $"{name}: {cut}");
                foreach (string twice in words.doubles) Check(false, $"{name}: {twice}");
                if (words.cuts.Count == 0 && words.doubles.Count == 0)
                    Check(true, $"{name}: all {words.texts} labels on the screen are whole as TextMesh Pro drew them, and no fact is said twice");
            }
        }
        photos++;
        File.WriteAllBytes(Path.Combine(folder, name + ".jpg"), shot.EncodeToJPG(90));
        Destroy(shot);
    }

    void Check(bool ok, string what)
    {
        checks++;
        if (!ok) failures++;
        report.AppendLine($"{Time.realtimeSinceStartup - started,6:0.0}s  {(ok ? "PASS" : "FAIL")}  {what}");
    }

    // A note in the report; true, so it can stand in a check's condition ("fine, but worth saying").
    bool Note(string what)
    {
        report.AppendLine($"{Time.realtimeSinceStartup - started,6:0.0}s  note  {what}");
        return true;
    }

    void Finish()
    {
        if (pad != null)
        {
            InputSystem.RemoveDevice(pad);
            pad = null;
        }
        if (phone != null) phone.MotionScale = 1f;   // whatever stopped the check, the phone moves at its own speed again
        if (phone != null) phone.PreviewAlbumOff();   // 29 Nov 2026: the album's own pictures again
        DropPictures();
        report.AppendLine();
        report.AppendLine($"{checks} checks, {failures} failed; {photos} photos; {Time.realtimeSinceStartup - started:0} s.");
        string text = report.ToString();
        try { File.WriteAllText(Path.Combine(folder, "report.txt"), text); }
        catch (Exception e) { Debug.LogWarning("[Recap phone check] Could not write the report: " + e.Message); }
        if (failures == 0) Debug.Log($"[Recap phone check] All {checks} checks passed. {folder}\n{text}");
        else Debug.LogError($"[Recap phone check] {failures} of {checks} checks FAILED. {folder}\n{text}");
        Destroy(gameObject);
    }

    void OnDestroy()
    {
        if (pad != null) InputSystem.RemoveDevice(pad);
        DropPictures();
    }
}
