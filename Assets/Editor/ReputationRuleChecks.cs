using System;
using System.Collections.Generic;
#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
#endif

// Rule checks for the café's reputation (claude/reputation-spec.md). Pure: no
// scene, no save file, no assets. Also compiled by Tests/ReputationRules.
//
// Playtest 4 (10 Oct 2026): a review shows its verdict in words on the phone, not 1-5 stars (the reputation spec §10.2:
// "stars" only ever means the café's); the café's stars say what the first one still needs. The phone's words are checked
// in Unity (CheckPhoneWords: RecapPhone is the game's, not the pure rules').
public static class ReputationRuleChecks
{
#if UNITY_EDITOR
    [MenuItem("Fixit Fidget/Checks/Reputation rules")]
    public static void Run()
    {
        // 2 Nov 2026 (Round 2): a failed assertion says so under the check's own tag, so the lab queue reads PASS or FAIL.
        try
        {
            int count = RunAll() + CheckUnityJson() + CheckPhoneWords();
            Debug.Log("[Reputation rules] PASS: " + count + " assertions. No scene, save or asset changes.");
        }
        catch (Exception e)
        {
            Debug.LogError("[Reputation rules] FAIL: " + e.Message + "\n" + e);
        }
    }

    // The phone's words for the reviews and the stars (RecapPhone), read from where the phone gets them.
    static int CheckPhoneWords()
    {
        int n = 0;
        void Check(bool ok, string why) { n++; if (!ok) throw new InvalidOperationException(why); }

        Review[] order = RecapPhone.VerdictOrder;
        Check(order.Length == 5 && order[0] == Review.LovedIt && order[1] == Review.LikedIt && order[2] == Review.Fine
              && order[3] == Review.LetDown && order[4] == Review.NeverAgain, "The phone lists the verdicts best first, as the spec orders them.");
        for (int i = 1; i < order.Length; i++)
            Check(ReputationRules.Points(order[i]) == ReputationRules.Points(order[i - 1]) - 1, "Each verdict is a point below the one before it.");
        string[] spec = { "Loved it", "Liked it", "Fine", "Let down", "Never again" };
        for (int i = 0; i < order.Length; i++)
            Check(RecapPhone.VerdictWord(order[i]) == ReputationRules.Label(order[i]) && RecapPhone.VerdictWord(order[i]) == spec[i],
                $"A review says \"{spec[i]}\", the game's own verdict, not stars.");

        int first = ReputationRules.NextThreshold(0);
        Check(RecapPhone.StarsLine(0, 0) == first + " to your first star", $"No reputation yet: \"{first} to your first star\".");
        Check(RecapPhone.StarsLine(0, first - 2) == "2 to your first star" && RecapPhone.StarsLine(0, -3) == first + " to your first star",
            "Before the first star the line counts down what it still needs (never below nothing).");
        Check(RecapPhone.StarsLine(1, first + 2) == "1 star" && RecapPhone.StarsLine(3, 140) == "3 stars", "After the first, it says how many.");
        Check(!RecapPhone.StarsLine(0, 0).Contains("no stars"), "\"no stars yet\" is gone.");

        var live = new ReputationLedger();
        live.Restore(first - 4, 0, 3, false, null);
        live.Record(new ReviewEntry { review = Review.LovedIt, reason = ReviewReason.LovedDrink, name = "Priya" });
        Check(RecapPhone.LiveStarsLine(live) == "2 to your first star", "By day, today's reviews count toward the first star as they come in.");
        live.Record(new ReviewEntry { review = Review.LovedIt, reason = ReviewReason.LovedDrink, name = "Tomas" });
        Check(RecapPhone.LiveStarsLine(live) == "a new star at closing", "...and once they reach it, the star comes at closing.");
        live.Settle(3, (e, i) => "x");
        Check(live.StarsEarned == 1 && RecapPhone.LiveStarsLine(live) == "1 star", "Settled, it says how many.");

        Check(RecapPhone.TakingsSplit(142, 10) == "$132 from your work · $10 from café guests", "The takings split the café's guests from Ace's work.");
        Check(RecapPhone.TakingsSplit(50, 0) == "", "No guests paid: no split line.");
        return n;
    }

    // Unity's own serializer, which is what the real save uses.
    static int CheckUnityJson()
    {
        int n = 0;
        void Check(bool ok, string why) { n++; if (!ok) throw new InvalidOperationException(why); }

        var old = JsonUtility.FromJson<SaveData>("{\"version\":4,\"day\":7,\"money\":300,\"dayCompleted\":true,\"recap\":{\"day\":7,\"earned\":50}}");
        old.ValidateAndMigrate();
        Check(old.version == SaveData.CurrentVersion && old.reputation == 0 && old.starsEarned == 0, "A v4 save migrates to zero reputation.");
        Check(old.recap != null && old.recap.reviewQuotes != null && old.recap.reviewQuoteVerdicts != null, "A v4 recap gets empty review arrays.");

        var ledger = new ReputationLedger();
        ledger.Restore(old.reputation, old.starsEarned, old.day, old.dayCompleted, old.recap);
        Check(ledger.Settled && ledger.ReviewCount == 0 && ledger.Quotes.Count == 0, "Resuming a pre-review recap shows no reviews and never settles again.");

        var played = new ReputationLedger();
        played.Restore(28, 1, 3, false, null);
        played.Record(new ReviewEntry { review = Review.LovedIt, reason = ReviewReason.LovedDrink, name = "Priya", thing = "latte" });
        played.Settle(3, (e, i) => "“Perfect latte.” — " + e.name);
        var save = new SaveData { day = 3, dayCompleted = true, recap = new RecapSaveData { day = 3 },
                                  reputation = played.Reputation, starsEarned = played.StarsEarned };
        played.WriteRecap(save.recap);
        var back = JsonUtility.FromJson<SaveData>(JsonUtility.ToJson(save));
        back.ValidateAndMigrate();
        Check(back.reputation == 30 && back.starsEarned == 2 && back.recap.reviewsLoved == 1 && back.recap.reputationChange == 2,
            "Reputation and today's reviews survive Unity's JSON.");
        Check(back.recap.reviewQuotes.Length == 1 && back.recap.reviewQuotes[0].Contains("Perfect latte"), "Quotes survive Unity's JSON, including curly quotes.");
        Check(back.TryCreateNextDay(out SaveData next) && next.reputation == 30 && next.starsEarned == 2 && next.recap == null,
            "Open Tomorrow carries reputation forward and leaves today's reviews behind.");

        // The recap phone's review cards (playtest 2, step 2).
        Check(old.recap.reviewCardLines != null && old.recap.reviewCardRegulars != null && old.recap.reviewCardReasons != null,
            "A v4 recap gets empty card arrays.");
        var phone = new ReputationLedger();
        phone.Restore(0, 0, 4, false, null);
        phone.Record(new ReviewEntry { review = Review.LikedIt, reason = ReviewReason.WaitedLong, name = "Grace", regular = true });
        phone.Settle(4, (e, i) => "“x” — " + e.name, e => "Worth the wait. Just about.");
        var phoneSave = new SaveData { day = 4, dayCompleted = true, recap = new RecapSaveData { day = 4 } };
        phone.WriteRecap(phoneSave.recap);
        var phoneBack = JsonUtility.FromJson<SaveData>(JsonUtility.ToJson(phoneSave));
        phoneBack.ValidateAndMigrate();
        var phoneResumed = new ReputationLedger();
        phoneResumed.Restore(0, 0, 4, true, phoneBack.recap);
        Check(phoneResumed.Cards.Count == 1 && phoneResumed.Cards[0].line == "Worth the wait. Just about." && phoneResumed.Cards[0].regular
            && phoneResumed.Cards[0].review == Review.LikedIt && phoneResumed.Cards[0].reason == ReviewReason.WaitedLong,
            "The phone's review cards survive Unity's JSON.");
        return n;
    }
#endif

    public static int RunAll()
    {
        int count = 0;
        void Check(bool ok, string why) { count++; if (!ok) throw new InvalidOperationException(why); }
        int Count(string s, string part)
        {
            int n = 0;
            for (int at = s.IndexOf(part, StringComparison.Ordinal); at >= 0; at = s.IndexOf(part, at + part.Length, StringComparison.Ordinal)) n++;
            return n;
        }

        // ---------- verdicts ----------
        var reasons = (LostReason[])Enum.GetValues(typeof(LostReason));
        var grades = (JobGrade[])Enum.GetValues(typeof(JobGrade));
        foreach (bool happy in new[] { true, false })
        foreach (bool served in new[] { true, false })
        foreach (bool accepted in new[] { true, false })
        foreach (bool repairVisit in new[] { true, false })
        foreach (bool returned in new[] { true, false })
        foreach (JobGrade grade in grades)
        foreach (LostReason reason in reasons)
        foreach (float patience in new[] { 0f, 0.1f, 0.2499f, 0.25f, 0.6f, 1f, float.NaN })
        {
            var f = new ReviewFacts { happy = happy, served = served, accepted = accepted, repairVisit = repairVisit,
                                      repairReturned = returned, grade = grade, reason = reason, patienceAtExit = patience };
            Judgement j = ReputationRules.Judge(f);
            Check(ReputationRules.Verdict(f) == j.review, "Verdict and Judge agree.");
            Check((j.review == Review.None) == (j.reason == ReviewReason.None), "Every review has a reason, and only reviews do.");

            if (returned && grade == JobGrade.Rejected)
            {
                Check(j.review == Review.NeverAgain && j.reason == ReviewReason.RejectedRepair, "A repair handed back broken is Never again.");
                continue;
            }
            if (happy)
            {
                Check(j.review >= Review.Fine, "A happy customer never leaves a negative review.");
                bool waited = patience < ReputationRules.LongWait;
                bool passable = returned && grade == JobGrade.Passable;
                Review expected = waited && passable ? Review.Fine : waited || passable ? Review.LikedIt : Review.LovedIt;
                Check(j.review == expected, "Happy visits lose one step per problem: a long wait, a Passable repair.");
                if (expected == Review.LovedIt)
                    Check(j.reason == (repairVisit ? ReviewReason.LovedRepair : ReviewReason.LovedDrink), "Loved it says what was loved.");
                continue;
            }
            if (served)
            {
                Check(j.review == Review.LetDown && j.reason == ReviewReason.HelpedButUnhappy, "Helped but unhappy is Let down.");
                continue;
            }
            switch (reason)
            {
                case LostReason.Declined:
                case LostReason.OutOfStock:
                case LostReason.ShelfFull:
                    Check(j.review == Review.None, "Declined, out of stock and a full shelf leave no review.");
                    break;
                case LostReason.StormedOutWaiting:
                    Check(j.review == (accepted ? Review.NeverAgain : Review.LetDown), "Walking out on an accepted job is the worst walkout.");
                    break;
                default:
                    Check(j.review == Review.LetDown, "Queue walkouts and people still waiting at closing are Let down.");
                    break;
            }
        }

        Check(ReputationRules.Points(Review.LovedIt) == 2 && ReputationRules.Points(Review.LikedIt) == 1
            && ReputationRules.Points(Review.Fine) == 0 && ReputationRules.Points(Review.LetDown) == -1
            && ReputationRules.Points(Review.NeverAgain) == -2 && ReputationRules.Points(Review.None) == 0, "Review points are +2..-2.");

        // ---------- stars ----------
        // Rescaled 2 Nov 2026 (Round 2; his pick: Chapter 1 in "About 25 to 30 days"; ReputationRules.StarThresholds says why).
        int[] t = ReputationRules.StarThresholds;
        Check(t.Length == 5 && t[0] == 5 && t[1] == 30 && t[2] == 80 && t[3] == 200 && t[4] == 350,
            "Thresholds as rescaled on 2 Nov 2026 for a Chapter 1 of 25-30 days: 5, 30, 80, 200, 350.");
        for (int i = 1; i < t.Length; i++) Check(t[i] > t[i - 1], "Thresholds climb.");
        Check(ReputationRules.StarsFor(0, 0) == 0 && ReputationRules.StarsFor(4, 0) == 0 && ReputationRules.StarsFor(5, 0) == 1, "First star at 5.");
        Check(ReputationRules.StarsFor(t[3] - 1, 0) == 3 && ReputationRules.StarsFor(t[3], 0) == 4 && ReputationRules.StarsFor(99999, 0) == 5, "Stars follow the thresholds.");
        Check(ReputationRules.StarsFor(0, 3) == 3 && ReputationRules.StarsFor(-10, 2) == 2, "Earned stars stay earned.");
        Check(ReputationRules.StarsFor(0, 9) == 5 && ReputationRules.StarsFor(0, -3) == 0, "Stars stay within 0..5.");
        Check(ReputationRules.NextThreshold(0) == 5 && ReputationRules.NextThreshold(4) == 350 && ReputationRules.NextThreshold(5) == -1, "Next threshold.");
        Check(ReputationRules.CurrentThreshold(0) == 0 && ReputationRules.CurrentThreshold(3) == 80, "Current threshold.");

        // ---------- the ladder against his days (2 Nov 2026) ----------
        // His DayLogs of 1 Nov (+8, +10, +9), then the 2 Nov projection for a player like him: the day simulation played at
        // his Day 3 pace (the café lab's human speed x1.2) on Day 3, reaching the simulation's good pace by Day 15 (Round 2,
        // builder K's report). Once he has played Rounds 0-2, put his own DayLogs here. A retune that moves a star off these
        // days is a decision for him (Chapter 1's length), not a number to nudge until this passes.
        int[] his = { 8, 18, 27 };                                       // his reputation after Days 1-3
        int[] projected = { 8, 18, 27, 38, 48, 58, 68, 79, 88, 100, 113, 125, 137, 152, 166, 181, 196, 213, 227, 241,
                            258, 276, 291, 308, 325, 340, 357, 372, 386, 403 };   // after Days 1-30
        int StarDay(int threshold)
        {
            for (int day = 0; day < projected.Length; day++) if (projected[day] >= threshold) return day + 1;
            return 0;
        }
        Check(ReputationRules.StarsFor(his[0], 0) == 1, "His Day 1 (+8) earns the first star.");
        Check(ReputationRules.StarsFor(his[2], 1) == 1 && ReputationRules.StarsFor(projected[3], 1) == 2,
            "His Day 3 closes at 27, short of the second star; it comes on Day 4.");
        Check(StarDay(t[1]) == 4 && StarDay(t[2]) == 9 && StarDay(t[3]) == 18,
            "For a player like him the middle stars land on Days 4, 9 and 18: one every few days early on.");
        int fifthDay = StarDay(t[4]);
        Check(fifthDay >= 25 && fifthDay <= 30, $"...and the fifth on Day {fifthDay}: his pick, Chapter 1 in \"About 25 to 30 days\".");
        Check(ReputationRules.NameOf(0) == "Just opened" && ReputationRules.NameOf(7) == ReputationRules.NameOf(5), "Star names clamp.");
        Check(ReputationRules.Fill("My {thing}, {name}, {drink}", "Alex", "radio", "") == "My radio, Alex, coffee", "Tokens fill, with fallbacks.");
        Check(ReputationRules.Fill("Took my {thing}, then forgot I existed.", "Grace", "Pocket Watch", "") == "Took my pocket watch, then forgot I existed."
            && ReputationRules.Fill("Best {drink} on the street.", "", "", "Hot Chocolate") == "Best hot chocolate on the street.",
            "Devices and drinks read in lower case inside a sentence.");
        Check(ReputationRules.InSentence("reunion film camera") == "reunion film camera" && ReputationRules.InSentence("TV") == "TV"
            && ReputationRules.InSentence("iPod") == "iPod" && ReputationRules.InSentence(" Phone ") == "phone" && ReputationRules.InSentence(null) == "",
            "Only Title Case words change case.");
        Check(ReputationRules.Fill("{thing} works again.", "", "Phone", "") == "Phone works again."
            && ReputationRules.Fill("{name} says hi.", "Walk-in 2", "", "") == "A walk-in says hi.",
            "A line that starts with a token still starts with a capital.");
        Check(ReputationRules.Attribution("Walk-in 3") == "a walk-in" && ReputationRules.Attribution(" Grace ") == "Grace"
            && ReputationRules.Attribution("") == "a customer" && ReputationRules.Attribution("Walker") == "Walker",
            "Quotes are signed by name; the roster's fallback names sign as \"a walk-in\".");
        Check(ReputationRules.Quote("Magic.", "Tomas") == "\u201CMagic.\u201D\u00A0\u2014\u00A0Tomas"
            && ReputationRules.Quote(" Slow. ", "Walk-in 4") == "\u201CSlow.\u201D\u00A0\u2014\u00A0a\u00A0walk-in"
            && ReputationRules.Quote(" ", "Grace") == null,
            "A quote is signed with non-breaking spaces, so the name never wraps alone.");

        // ---------- a day in the ledger ----------
        ReviewEntry E(Review r, string name, bool regular = false) =>
            new ReviewEntry { review = r, reason = r == Review.LovedIt ? ReviewReason.LovedRepair : ReviewReason.WalkedOutInQueue, name = name, thing = "watch", regular = regular };

        var ledger = new ReputationLedger();
        ledger.Restore(0, 0, 1, false, null);
        Check(!ledger.Record(new ReviewEntry { review = Review.None }), "No review, no record.");
        Check(ledger.Record(E(Review.LovedIt, "Priya")) && ledger.Record(E(Review.LovedIt, "Tomas")) && ledger.Record(E(Review.LetDown, "Saamin")),
            "Reviews record during the day.");
        Check(ledger.TodayChange == 3 && ledger.ReviewCount == 3 && ledger.Reputation == 0, "Reviews only count at closing.");
        var written = new List<int>();
        ledger.Settle(1, (e, i) => { written.Add(i); return e.name + " said so"; });
        Check(ledger.Settled && ledger.Reputation == 3 && ledger.StarsEarned == 0 && !ledger.EarnedStarToday, "Settled: +3, no star yet.");
        Check(ledger.Quotes.Count == 2 && ledger.QuoteReviews[0] == Review.LovedIt && ledger.QuoteReviews[1] == Review.LetDown, "Best then worst.");
        Check(written.Count == 2 && written[0] == 0 && written[1] == 1, "The writer gets the quote's position.");
        ledger.Settle(1, (e, i) => "again");
        Check(ledger.Reputation == 3 && ledger.Quotes[0] == "Priya said so", "Settling twice changes nothing.");
        Check(!ledger.Record(E(Review.LovedIt, "Late")) && ledger.ReviewCount == 3, "Nothing records after closing.");

        var recap = new RecapSaveData { day = 1 };
        ledger.WriteRecap(recap);
        var resumed = new ReputationLedger();
        resumed.Restore(ledger.Reputation, ledger.StarsEarned, 1, true, recap);
        Check(resumed.Settled && resumed.Reputation == 3 && resumed.TodayChange == 3 && resumed.Count(Review.LovedIt) == 2
            && resumed.Quotes.Count == 2 && resumed.Quotes[1] == "Saamin said so" && resumed.QuoteReviews[1] == Review.LetDown,
            "A resumed recap shows exactly what was settled.");
        resumed.Settle(1, (e, i) => "never");
        Check(resumed.Reputation == 3, "A resumed recap is never settled again.");

        ledger.BeginDay(2);
        Check(!ledger.Settled && ledger.ReviewCount == 0 && ledger.TodayChange == 0 && ledger.Quotes.Count == 0 && ledger.Reputation == 3 && ledger.Day == 2,
            "A new day starts empty and keeps the café's reputation.");
        ledger.Record(E(Review.LovedIt, "Ali"));
        ledger.Settle(2, (e, i) => "x");
        Check(ledger.Reputation == 5 && ledger.StarsEarned == 1 && ledger.EarnedStarToday && ledger.StarsBefore == 0, "First star arrives at 5.");

        // A bad day right after earning a star: reputation dips, the star stays.
        ledger.BeginDay(3);
        for (int i = 0; i < 6; i++) ledger.Record(E(Review.NeverAgain, "Walkout " + i));
        ledger.Settle(3, (e, i) => "x");
        Check(ledger.Reputation == 0 && ledger.StarsEarned == 1 && !ledger.EarnedStarToday, "Reputation floors at 0 and the earned star stays.");
        Check(ReputationRecap.Bar(ledger) == new string('░', 10), "Below the current star, the bar is empty.");

        // Declines never move reputation, however many.
        var steady = new ReputationLedger();
        steady.Restore(40, 2, 4, false, null);
        var decline = new ReviewFacts { reason = LostReason.Declined };
        for (int i = 0; i < 20; i++)
        {
            Judgement j = ReputationRules.Judge(decline);
            if (j.review != Review.None) steady.Record(new ReviewEntry { review = j.review, reason = j.reason });
        }
        steady.Settle(4, (e, i) => "x");
        Check(steady.Reputation == 40 && steady.ReviewCount == 0, "Declines never change reputation.");

        // ---------- quotes ----------
        var picks = ReputationLedger.PickQuotes(new[] { E(Review.LikedIt, "A"), E(Review.LovedIt, "B"), E(Review.LovedIt, "C", true), E(Review.Fine, "D") });
        Check(picks.Count == 2 && picks[0].name == "C" && picks[1].name == "D", "Ties for best go to regulars; the worst follows.");
        picks = ReputationLedger.PickQuotes(new[] { E(Review.LovedIt, "A"), E(Review.LovedIt, "B") });
        Check(picks.Count == 1 && picks[0].name == "A", "No worst when every review is the same; ties go to whoever left first.");
        picks = ReputationLedger.PickQuotes(new[] { E(Review.LovedIt, "A"), E(Review.LetDown, "B"), E(Review.LikedIt, "Grace", true), E(Review.Fine, "Grace2", true) });
        Check(picks.Count == 3 && picks[2].name == "Grace2", "A regular's review is added, the latest one.");
        Check(ReputationLedger.PickQuotes(Array.Empty<ReviewEntry>()).Count == 0 && ReputationLedger.PickQuotes(null).Count == 0, "No reviews, no quotes.");
        // The closing screen's three lines pick from the cards by the same rule (playtest 3).
        ReviewCard Card(Review r, string name, bool regular = false) => new ReviewCard { review = r, name = name, line = "x", regular = regular };
        var three = ReputationLedger.PickCards(new[] { Card(Review.LikedIt, "A"), Card(Review.LovedIt, "B"), Card(Review.LovedIt, "C", true), Card(Review.Fine, "D") });
        Check(three.Count == 2 && three[0].name == "C" && three[1].name == "D", "The closing screen's picks: ties for best go to regulars; the worst follows.");
        three = ReputationLedger.PickCards(new[] { Card(Review.LovedIt, "A"), Card(Review.LetDown, "B"), Card(Review.LikedIt, "Grace", true), Card(Review.Fine, "Grace2", true) });
        Check(three.Count == 3 && three[0].name == "A" && three[1].name == "B" && three[2].name == "Grace2", "...and a regular's is added, the latest one: three lines at most.");
        Check(ReputationLedger.PickCards(Array.Empty<ReviewCard>()).Count == 0 && ReputationLedger.PickCards(null).Count == 0, "No cards, no lines.");
        var planted = new ReputationLedger();
        planted.Restore(40, 1, 6, false, null);
        Check(planted.Record(new ReviewEntry { review = Review.NeverAgain, reason = ReviewReason.Planted, name = "Anonymous", line = "Owner talks too much. One star." })
              && planted.TodayChange == -2, "His planted review counts like any one-star review: -2.");
        planted.Settle(6, (e, i) => e.line, e => e.line);
        Check(planted.Cards.Count == 1 && planted.Cards[0].name == "Anonymous" && planted.Cards[0].reason == ReviewReason.Planted
              && planted.Cards[0].line == "Owner talks too much. One star." && planted.StarsEarned == ReputationRules.StarsFor(40, 1) && planted.Reputation == 38,
            "It's a card under his made-up name; never a star back.");
        Check(ReputationRecap.Lesson(planted.Cards).Contains("nobody you served"), "The Franchise app's line says a stranger planted it.");

        // ---------- the recap text ----------
        var fresh = new ReputationLedger();
        fresh.Restore(0, 0, 1, true, new RecapSaveData { day = 1 });
        string text = ReputationRecap.Build(fresh);
        Check(text.Contains("Just opened") && text.Contains("none") && text.Contains("0 / 5"), "An empty first recap reads sensibly.");
        // Three stars and close to the fourth (290 of 300 until the 2 Nov rescale; the threshold's own value since).
        int busyFrom = t[3] - 10;
        var busy = new ReputationLedger();
        busy.Restore(busyFrom, 3, 9, false, null);
        busy.Record(E(Review.LovedIt, "Tomas")); busy.Record(E(Review.LovedIt, "Priya")); busy.Record(E(Review.LetDown, "Saamin"));
        busy.Record(new ReviewEntry { review = Review.LikedIt, reason = ReviewReason.WaitedLong, name = "Grace", regular = true });
        busy.Settle(9, (e, i) => "“" + e.name + " line”");
        text = ReputationRecap.Build(busy);
        Check(busy.Reputation == busyFrom + 4 && busy.StarsEarned == 3 && text.Contains("Neighbourhood favourite") && text.Contains("+4") && text.Contains("Loved 2")
            && text.Contains("Never again 0") && text.Contains("Tomas line") && text.Contains("Saamin line") && text.Contains("Grace line"),
            "A busy recap names the star, today's change, the counts and the quotes.");
        Check(Count(text, "<indent=") == busy.Quotes.Count && Count(text, "</indent>") == busy.Quotes.Count,
            "Each quote opens and closes its own column, so the next line starts at the left again.");
        foreach (string recapText in new[] { text, ReputationRecap.Build(fresh) })
            Check(Count(recapText, "<size=") == Count(recapText, "</size>") && Count(recapText, "<b>") == Count(recapText, "</b>")
                && Count(recapText, "<i>") == Count(recapText, "</i>") && Count(recapText, "<color=") == Count(recapText, "</color>"),
                "The recap's rich-text tags are balanced.");
        Check(ReputationRecap.Bar(busy).Length == 10, "The bar is ten blocks.");
        var top = new ReputationLedger();
        top.Restore(700, 5, 40, false, null);
        Check(ReputationRecap.Build(top).Contains("Five stars") && ReputationRecap.Bar(top) == new string('▓', 10), "Five stars reads as complete.");

        // ---------- review cards (the recap phone, playtest 2) ----------
        var phoneDay = new ReputationLedger();
        phoneDay.Restore(28, 1, 5, false, null);
        phoneDay.Record(E(Review.LovedIt, "Tomas"));
        phoneDay.Record(E(Review.LetDown, "Walk-in 3"));
        phoneDay.Record(new ReviewEntry { review = Review.LikedIt, reason = ReviewReason.WaitedLong, name = "Grace", regular = true });
        phoneDay.Record(new ReviewEntry { review = Review.NeverAgain, reason = ReviewReason.WalkedOutAfterAccepting, name = "Saamin" });
        var carded = new List<string>();
        phoneDay.Settle(5, (e, i) => "“" + e.name + "”", e =>
        {
            carded.Add(e.name);
            return e.name == "Saamin" ? "  Took my watch.  " : e.name == "Grace" ? "" : e.name + " wrote this.";
        });
        Check(phoneDay.Cards.Count == 4 && carded.Count == 4, "Every review gets a card, not only the quoted ones.");
        Check(phoneDay.Cards[0].name == "Tomas" && phoneDay.Cards[1].name == "a walk-in" && phoneDay.Cards[2].name == "Grace"
            && phoneDay.Cards[3].name == "Saamin", "Cards keep the order the reviews were written in, signed as the quotes are.");
        Check(phoneDay.Cards[3].line == "Took my watch." && phoneDay.Cards[2].line == "Liked it.",
            "A card's line is trimmed, and a kind of visit with no line shows its verdict.");
        // Playtest 4: the phone shows each card's verdict in words (the reputation spec §10.2), not 1-5 stars.
        Check(phoneDay.Cards[0].review == Review.LovedIt && phoneDay.Cards[1].review == Review.LetDown
            && phoneDay.Cards[2].review == Review.LikedIt && phoneDay.Cards[3].review == Review.NeverAgain
            && ReputationRules.Label(phoneDay.Cards[0].review) == "Loved it" && ReputationRules.Label(phoneDay.Cards[3].review) == "Never again"
            && phoneDay.Cards[2].regular && !phoneDay.Cards[0].regular, "Each card keeps its verdict (Loved it ... Never again), and regulars are marked.");
        Check(phoneDay.Quotes.Count == 3, "The quotes are still picked as before.");
        phoneDay.Settle(5, (e, i) => "again", e => "again");
        Check(phoneDay.Cards.Count == 4 && phoneDay.Cards[0].line == "Tomas wrote this.", "Settling twice changes no card.");
        var cardRecap = new RecapSaveData { day = 5 };
        phoneDay.WriteRecap(cardRecap);
        var cardsBack = new ReputationLedger();
        cardsBack.Restore(phoneDay.Reputation, phoneDay.StarsEarned, 5, true, cardRecap);
        Check(cardsBack.Cards.Count == 4 && cardsBack.Cards[1].name == "a walk-in" && cardsBack.Cards[3].line == "Took my watch."
            && cardsBack.Cards[3].review == Review.NeverAgain && cardsBack.Cards[3].reason == ReviewReason.WalkedOutAfterAccepting
            && cardsBack.Cards[2].regular && !cardsBack.Cards[0].regular, "A resumed recap shows the same cards.");
        cardsBack.BeginDay(6);
        Check(cardsBack.Cards.Count == 0, "A new day starts with no cards.");
        var noCards = new ReputationLedger();
        noCards.Restore(0, 0, 2, false, null);
        noCards.Record(E(Review.LovedIt, "Ali"));
        noCards.Settle(2, (e, i) => "x");
        Check(noCards.Cards.Count == 0 && noCards.Quotes.Count == 1, "Without a card writer there are no cards, and nothing else changes.");
        Check(ReputationRecap.Lesson(phoneDay.Cards) == "Walk-outs after you'd taken the job cost the most."
            && ReputationRecap.Lesson(null) == "" && ReputationRecap.Lesson(new[] { new ReviewCard { review = Review.LovedIt } }) == "Every review was a good one.",
            "The day's line picks its worst kind of review.");
        Check(ReputationRules.Label(Review.None) == "No review" && ReputationRules.Label(Review.Fine) == "Fine"
            && ReputationRules.Label(Review.LikedIt) == "Liked it" && ReputationRules.Label(Review.LetDown) == "Let down",
            "Every verdict has its words; no review says so.");

        // ---------- live cards (the phone by day, playtest 3 session 3) ----------
        var liveDay = new ReputationLedger();
        liveDay.Restore(40, 1, 7, false, null);
        string Writer(ReviewEntry e) => e.name == "Grace" ? "" : e.name + " wrote this.";
        Check(liveDay.TodayCards.Count == 0, "A day starts with no live cards.");
        liveDay.Record(E(Review.LovedIt, "Tomas"), Writer);
        liveDay.Record(new ReviewEntry { review = Review.LikedIt, reason = ReviewReason.WaitedLong, name = "Grace", regular = true }, Writer);
        liveDay.Record(E(Review.None, "Nobody"), Writer);
        liveDay.Record(E(Review.Fine, "Ali"));   // a writer isn't required: no live card, still counted
        Check(liveDay.TodayCards.Count == 2 && liveDay.TodayCards[0].line == "Tomas wrote this." && liveDay.TodayCards[1].line == "Liked it."
            && liveDay.TodayCards[1].regular && liveDay.Cards.Count == 0 && liveDay.ReviewCount == 3,
            "Reviews show as cards the moment they're written, before closing (Cards stays the settled day's).");
        liveDay.Settle(7, (e, i) => "x", Writer);
        Check(liveDay.TodayCards.Count == 3 && liveDay.TodayCards[0].line == "Tomas wrote this." && liveDay.TodayCards[1].line == "Liked it."
            && ReferenceEquals(liveDay.TodayCards, liveDay.Cards), "Once settled, today's cards are the settled cards, with the same lines.");
        liveDay.BeginDay(8);
        Check(liveDay.TodayCards.Count == 0, "A new day's live cards start empty.");
        Check(ReputationRules.SplitQuote(ReputationRules.Quote("My watch works.", "Walk-in 2"), out string splitLine, out string splitName)
            && splitLine == "My watch works." && splitName == "a walk-in" && !ReputationRules.SplitQuote("plain text", out _, out _),
            "An older recap's quote splits back into its line and its signature.");

        // ---------- save data ----------
        var save = new SaveData { reputation = -4, starsEarned = 12 };
        save.ValidateAndMigrate();
        Check(save.reputation == 0 && save.starsEarned == 5, "Out-of-range reputation is clamped on load.");
        var closed = new SaveData { day = 6, dayCompleted = true, recap = new RecapSaveData { day = 6, reviewsLoved = 3 }, reputation = 140, starsEarned = 3 };
        Check(closed.TryCreateNextDay(out SaveData tomorrow) && tomorrow.reputation == 140 && tomorrow.starsEarned == 3 && tomorrow.recap == null && tomorrow.day == 7,
            "Tomorrow keeps reputation and drops today's reviews.");

        return count;
    }
}
