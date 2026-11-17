using System;
using System.Collections.Generic;

// ---------------------------------------------------------------------------
// THE MAN AT THE BINS: HIS FAVOURS, HIS PAGES, HIS LESSONS (claude/the-man-at-the-bins-story.md, agreed 6 Oct 2026;
// session 3: claude/session-3-favours-stalling-officer.md)
//
// What Ace hears him say is in the Night lines asset (Fixit Fidget > Night > Barks 1 adds his lines). This is what the
// game does with him:
//   * his pages: the notebook he hands over on Night 0 is his, its first pages in his hand (the inherited source).
//     NotebookRecap lays them out first, in italics, under his heading;
//   * his favours, one at a time, in order (Favours): Grace's gnome (asked in Night 0's deal), a sleeve of her reunion
//     cups (Night 2), the cones on West Street (Night 3, since 16 Nov 2026). Every night after the deal opens at the bins (NightZero), where he
//     says his verdict on the day just ended, then tonight's scene (WhatTonight): the ask, the ask again (colder, after
//     a skip), a night off (Nights 4 and 7), or nothing yet (the next favour isn't in the game);
//   * what a favour pays: never money (the 25 Sept rule). A lesson (Nerve: the straight face's green is wider; Doors:
//     its edge comes with the keys) and a page (a secret for the notebook). Given to him, the thing joins his corner;
//   * stalling, never a fail state (playtest 3, 6 Oct 2026: claude/playtest-3-notes-and-plan.md §5.2): a favour he asked
//     for that the night ends without is a skip (NightLedger), and the morning after costs the day, by skips in a row:
//     he takes a table all morning (one skip); the café opens with his mess, a dirty cup on every seat (two and on); a
//     one-star review under a made-up name, a word to the officer, and his note on the counter (the third, once a
//     favour). The favour stays until it's done, and the costs stop the morning after it is. Never money, never a star
//     back, never an ending. He never drops a favour now (the old note that dropped one is gone; saves that hold a
//     dropped favour keep it).
//   * the hold (the same note): once Ace has brought him the gnome, Ace is complicit, and he says so once, on the
//     return's last line (HoldLine). From then on his costs mean something.
// The scenes and lines named below are the asset's ids; BarkSteps' Barks 1 makes them (Bark rules checks they're there).
//
// EVERY WORD HERE IS A PLACEHOLDER: Mansoor and his sister write him. Keep the ids (saves hold them). Every line keeps to
// the word budget (WordBudget: a note or a page 12 words; the Night rules check fails on more).
// No Unity types: the Night rules (Fixit Fidget > Checks, and the console checks, Tools/claude/grace_house/night) compile this
// file. Since 1 Nov 2026 it reads Grace's bedtime from her plan (Bedtime: GraceNight.cs, and Weekdays.cs through it), and since
// 16 Nov GraceNight reads her new house's plan (GraceHomePlan.cs: her walks and her points), so a console build of the Night
// rules lists those three files as well; all are Unity-free.
//
// PLAYTEST 7 (19 Oct 2026; his girlfriend, dyslexic, first time: "What's saffron how?" ... "Is this West Street or is that
// West Street?"): Grace's house has one name everywhere the night names it: "12 West Street, the yellow house with the porch
// light" (the street as a token, so a renamed street renames it here too). Colour alone didn't read at night, and West Street
// had two saffron houses (Fixit Fidget › Night › Night guidance 1 repaints the other). Each favour also has a Now line (now),
// the one objective line at the top left while the thing is still to take (NightCycle.NowLine), at most 10 words.
//
// 2 NOV 2026 (Round 2; his decision D10, "After Night 1 the addresses live only in the notebook; the Now line points at it").
// His N067 (15:42): "I need the notes to be apparent of why we're opening the notebook ... I need the players to know why." The
// plan's reading: the Now line repeated everything the notebook says, so nobody needed the notebook. So Night 1 keeps teaching as
// it did (the gnome's Now line names her house, its note says where), and from the night after it (WhereInNotebook) the line names
// the errand and points at the notebook, "Grace's cups: see notes" (seeNotes), with the notebook's key as its icon (NightCycle);
// the note after his ask says Ace wrote down where (Hint with the night: NotedHint). Where it is, and when it's safest, live on the
// notebook's page (NoteSubjects' errands: tonight's thing, then its house with its address and its map). His own lines still say
// it (what Ace writes down: "Out cold by 1:30, he says.", AsleepBy, since 16 Nov and her new house's hours, "by 1:45" until then;
// what he says at the bins: the Night lines' "Her kitchen. She's out cold by quarter to two." (BarkSteps), which her new hours
// make "...by half past one."; until 7 Nov "Her kitchen. A box on the worktop.", until Round 4 moved the cups into her
// cupboard and where in her kitchen to her neighbour). A player who never opens the notebook gets lost once, by design. No new
// rule: the same facts, routed to the page.
// ---------------------------------------------------------------------------
public static class LodgerStory
{
    public const string SpeakerId = "lodger";

    // ---------- the Night lines he speaks through ----------

    /// <summary>Night 0, at the bins: the deal (a held scene with two choices).</summary>
    public const string DealScene = "night0.deal";
    /// <summary>The deal's line that proves he watched Ace's day: "Grace likes you. Café owners who talk don't last."</summary>
    public const string GraceLine = "lodger.night0.05";
    /// <summary>
    /// The same beat on a day Grace's visit went wrong (playtest 4: "Grace likes you." played after she walked out "Never
    /// again"): "Grace walked out. Café owners who talk don't last." Still what he saw of Ace's day, still his point.
    /// </summary>
    public const string GraceWalkedOutLine = "lodger.night0.05b";
    /// <summary>
    /// The deal with that one line swapped, played on such a night (NightZero.GraceLetDownOn). Every other line, both
    /// choices and the hold are the deal's own: Fixit Fidget › Playtest 4 › Content › 3 copies them from the deal (and
    /// copies them again if the deal is reshaped); the Bark rules check fails if the two ever differ in more than that line.
    /// </summary>
    public const string DealSceneLetDown = "night0.deal.letdown";
    /// <summary>The deal's line on which the notebook changes hands: his pages go in.</summary>
    public const string HandOverLine = "lodger.night0.07";
    /// <summary>Night 1's return: Ace brings the gnome back to the bins (a held scene with a choice).</summary>
    public const string ReturnScene = "night1.return";
    /// <summary>The gnome's return lines: he takes it; turns it to face the street; teaches the lesson; gives the page.</summary>
    public const string TakesItLine = "lodger.night1.r01", TurnsItLine = "lodger.night1.r04",
                        LessonLine = "lodger.night1.r05", PageLine = "lodger.night1.r06";
    /// <summary>The return's last line, the hold: "We've both got something on each other now. Mine's bigger."</summary>
    public const string HoldLine = "lodger.night1.r07";
    /// <summary>What he says when Ace passes the bins: before the errand is done, with the thing in hand, and after.</summary>
    public const string Waiting = "lodger.waiting", Beckon = "lodger.beckon", Done = "lodger.done";
    /// <summary>Ace's own line of the night: after the deal, and on picking up the gnome.</summary>
    public const string AceNightZero = "ace.line.night0", AceNightOne = "ace.line.night1";

    /// <summary>His pool for the ask again, after a skip ("Tonight, then.").</summary>
    public const string Cold = "lodger.cold";
    /// <summary>A night off (Nights 4 and 7), and a night with nothing to ask yet (the next favour isn't in the game).</summary>
    public const string OffScene = "night.off", WaitScene = "night.wait";
    /// <summary>His verdict on the day just ended: a straight face held or cracked that morning; the officer's question kept or flinched at.</summary>
    public const string VerdictHeld = "lodger.verdict.held", VerdictCracked = "lodger.verdict.cracked",
                        VerdictQuiet = "lodger.verdict.quiet", VerdictFlinched = "lodger.verdict.flinched";
    /// <summary>His one line in the café the morning after a skip, by how warm he is.</summary>
    public const string Visit = "lodger.visit", VisitWarm = "lodger.visit.warm", VisitCold = "lodger.visit.cold";

    // ---------- the dials ----------

    /// <summary>From this warmth up he's warm (he volunteers the why when he asks; a kinder visit); from ColdFrom down, cold.</summary>
    public const int WarmFrom = 2, ColdFrom = -2;
    /// <summary>Skips in a row from which the café opens with his mess (a dirty cup on every seat), and at which, once a
    /// favour, a one-star review appears, the officer gets a word, and his note is on the counter.</summary>
    public const int MessFromSkips = 2, WordAtSkips = 3;
    /// <summary>Skips in a row are tidied to this on load (the costs stop growing at WordAtSkips anyway).</summary>
    public const int SkipsCap = 9;
    /// <summary>The morning after a skip he takes a table from opening (VisitFrom of the day) until VisitUntil (about 1:30 PM).</summary>
    public const float VisitFrom = .02f, VisitUntil = .4f;
    /// <summary>A dirty cup on every table seat at opening, from the second skip: this many at most.</summary>
    public const int MessCupsAtMost = 8;

    /// <summary>The review he plants on the third skip: one star, under a name that isn't anyone's.</summary>
    public const string PlantedName = "Anonymous", PlantedReview = "Owner talks too much. One star.";
    /// <summary>The note at opening on a morning with his mess (it names him: the morning's cost says whose it is).</summary>
    public const string MessNote = "The man at the bins left his mess. Clear the tables.";
    /// <summary>The note once he's sat down, on a morning he visits without his mess (the first skip in a row): a seat
    /// gone in a busy café is easy to miss, and this is the cost that says skipping is noticed.</summary>
    public const string TableNote = "The man at the bins took a table, waiting on his favour.";
    /// <summary>The prompt on one of his cups (E clears every cup on that table).</summary>
    public const string ClearPrompt = "Clear the table";

    /// <summary>Nights off (claude/night-0-and-the-favours-spec.md §10, call 4): nothing asked, nothing skipped.</summary>
    public static bool NightOff(int night) => night == 4 || night == 7;

    // ---------- the favours ----------

    public sealed class Favour
    {
        /// <summary>What he wants: a NightThings id (or a thing still to come). Saved: never change it once saves exist.</summary>
        public string id = "";
        /// <summary>The ask (a scene in the Night lines), and the same when he's warm (he says why). "" for the first: the deal asks.</summary>
        public string ask = "", askWarm = "";
        /// <summary>The ask's line on which Ace hears of the thing: the notebook learns where it is (NightThings.Mentioned).</summary>
        public string firstLine = "";
        /// <summary>What he wants, in a line (an id), said after his cold line when he asks again.</summary>
        public string remind = "";
        /// <summary>The return at the bins (a held scene with a choice), and its lines: he takes it, does what it was for, pays.</summary>
        public string returnScene = "";
        public string takes = "", sets = "", lesson = "", page = "";
        /// <summary>The lesson it pays (a Lessons id).</summary>
        public string teaches = "";
        /// <summary>The page it pays: a secret for the notebook, in his hand.</summary>
        public string pageId = "", pageText = "";
        /// <summary>The page is only paid once this thing (a NightThings id) is in the game: a page about something you
        /// can't act on reads as nonsense (playtest 3). "" means always.</summary>
        public string pageNeeds = "";
        /// <summary>Ace's own line as Ace takes it (Ace muttering), an id in the Night lines.</summary>
        public string aceLine = "";
        /// <summary>The night's note once he has asked: where it is. {Thing} is its name as Ace knows it, capitalised.</summary>
        public string hint = "";
        /// <summary>The Now line while it is still to take (NightCycle.NowLine): where it is, in at most WordBudget.NowLine words.
        /// {Thing} as in hint; a street as its token ("{street:west}"); {bed}, Grace's bedtime that night ("12:50": Bedtime).</summary>
        public string now = "";
        /// <summary>
        /// 2 Nov 2026 (his D10): the Now line while it is still to take once the night's addresses live only in the notebook
        /// (WhereInNotebook: after Night 1): the errand, and that it's in the notes ("Grace's cups: see notes"; the notebook's key
        /// is its icon, NightCycle). At most WordBudget.DayNowLine words, no address. PLACEHOLDER COPY, for his sister.
        /// </summary>
        public string seeNotes = "";
        /// <summary>
        /// What her door says while Ace holds it (GraceHouse: the way in isn't offered with something in hand, playtest 4's
        /// rule, kept by his answer a8 on 1 Nov): why not. {thing} is its name as Ace knows it, as written ("Barnaby").
        /// </summary>
        public string door = "";
        /// <summary>His note on the counter the morning of the third skip in a row (with the review and the officer's word).</summary>
        public string note = "";
        /// <summary>What stands in his corner once he has it (NightZeroSet: "gnome", "cups").</summary>
        public string corner = "";
    }

    public const string Cones = "street.cones";
    /// <summary>Her photos (break-ins chunk D): the cups' page waits for them to be a thing in the game.</summary>
    public const string GracePhotos = "grace.photos";

    /// <summary>Grace's street's id (HomeDoor.streetId; District streets names it).</summary>
    public const string GraceStreet = "west";
    /// <summary>Grace's house, the one way the night names it, the street as its token: "12 {street:west}, the yellow house with the porch light".</summary>
    public static string GraceHouseToken => "12 " + StreetNames.Token(GraceStreet) + ", the yellow house with the porch light";
    /// <summary>The same, as it reads: "12 West Street, the yellow house with the porch light".</summary>
    public static string GraceHouseName => StreetNames.Resolve(GraceHouseToken);

    static readonly Favour[] favours =
    {
        new Favour
        {
            id = NightThings.GraceGnome, ask = "", askWarm = "", firstLine = "", remind = "lodger.remind.gnome",
            returnScene = ReturnScene, takes = TakesItLine, sets = TurnsItLine, lesson = LessonLine, page = PageLine,
            teaches = Nerve, pageId = "lodger.page.grace.thursdays", pageText = "Grace is out every Thursday. Back at 1:30.",
            aceLine = AceNightOne,
            // Where he is, in words she can see at night (the number and the street; the porch light, not a colour alone).
            // 10 words with "Barnaby", 12 with "the garden gnome": the note's budget.
            hint = "{Thing}: Grace's step, 12 " + StreetNames.Token(GraceStreet) + ". Yellow house, porch light.",
            now = "{Thing}: Grace's step, 12 " + StreetNames.Token(GraceStreet),
            seeNotes = "Grace's gnome: see notes",   // asked again after a skip, on a later night (D10)
            door = "Hands full: {thing} goes to the man first.",
            note = "Reviews are easy. Bring the gnome.", corner = "gnome",
        },
        new Favour
        {
            id = NightThings.GraceCups, ask = "night2.ask", askWarm = "night2.ask.warm", firstLine = "lodger.night2.01",
            remind = "lodger.remind.cups", returnScene = "night2.return",
            takes = "lodger.night2.r01", sets = "lodger.night2.r04", lesson = "lodger.night2.r05", page = "lodger.night2.r06",
            // Soft feet, not Doors: Doors has nothing behind it until the keys (break-ins chunk D), and a lesson that
            // changes nothing for you broke the rule. Her photos are chunk D too: the page waits for them.
            teaches = Feet, pageId = "lodger.page.grace.photos", pageText = "Grace's photos. She's in none of them.",
            pageNeeds = GracePhotos, aceLine = "ace.line.night2",
            // "Her front door opens" read as a riddle (the reviewers): say when to go in.
            // Playtest 1 Nov (observe-B #7; his notes: "She caught me, I guess. No. Whatever."): "Go in once she's asleep" read as a
            // rule, but her door opens all night by design (going in while she's up is the risky way: GraceHouse, GraceAtHome), so
            // he went in at 11:32 PM, she heard him in 2 s, and nothing said why. Said as advice now, with her real bedtime that
            // night ({bed}: GraceNight's plan; 12:50 on a usual night since her new house of 16 Nov, 1:20 until then, 1:50 on her
            // Thursday). "Once she's asleep (bed about 1:20)" was the plan's wording; it reads 12 words with the cups' name, over the
            // Now line's 10 (WordBudget.NowLine).
            // 7 Nov 2026 (Round 4): the cups are put away at night, in her kitchen cupboard, top shelf (GraceHouse); this hint is
            // only shown where a night still teaches (D10: the cups are asked from Night 2, when the note says "see notes").
            hint = "{Thing}: Grace's kitchen cupboard, top shelf. After her bedtime.",
            now = "{Thing}: Grace's kitchen. Safest after her bedtime ({bed}).",
            // 2 Nov 2026 (his D10; the plan's own words, "Grace's cups: see notes"): asked on Night 2 at the earliest, so this is
            // the line the player reads; the house, the kitchen and her bedtime are on the notebook's page.
            seeNotes = "Grace's cups: see notes",
            door = "Hands full: the cups go to the man first.",
            note = "Reviews are easy. Bring the cups.", corner = "cups",
        },
        // 16 Nov 2026 (Night 3, the cones; the lead's seven calls): built as the cups are. Asked on the first night after the cups
        // are back (Night 3 for a player who skips nothing; a night carries its day's number); the thing is two spare cones stacked
        // by the road works at the south end of West Street (NightThings.ConesOfTheWorks); the return sets them out on his line
        // (Lodger: his third corner, NightZeroSet.cornerCones), "They're not police. Worse. Management."; the lesson is Routines
        // (knowledge, not a dial: two facts of Grace's night from her own plan, RoutineFacts); the page is the works'. His ask's
        // second line is the one on which Ace hears of the cones (the notebook learns where: NightZero.OnAskLine), and the parking
        // page waits for it in a save that heard the deal before the cones were in the game (PagesAbout). The hint is only ever
        // read on Night 1's terms (a later night says "Ace wrote down where": Hint with the night). The id is unchanged (saves
        // hold it as his favour).
        new Favour
        {
            id = Cones, ask = "night3.ask", askWarm = "", firstLine = "lodger.night3.02", remind = "lodger.remind.cones",
            returnScene = "night3.return",
            takes = "lodger.night3.r01", sets = "lodger.night3.r04", lesson = "lodger.night3.r05", page = "lodger.night3.r06",
            teaches = Routines, pageId = "lodger.page.works", pageText = "The road works on " + StreetNames.Token(GraceStreet) + " never move.",
            aceLine = "ace.line.night3", hint = "Two spots on West Street. The road works have cones.",
            now = "The cones: the road works on " + StreetNames.Token(GraceStreet),
            seeNotes = "The cones: see notes",
            door = "Hands full: the cones go to the man first.",
            note = "Reviews are easy. Bring the cones.", corner = "cones",
        },
    };

    public static IReadOnlyList<Favour> Favours => favours;

    public static Favour FindFavour(string id)
    {
        if (string.IsNullOrEmpty(id)) return null;
        foreach (Favour f in favours) if (f.id == id) return f;
        return null;
    }

    /// <summary>The first favour: what he asks for in Night 0's deal.</summary>
    public const string FirstErrand = NightThings.GraceGnome;

    /// <summary>
    /// The favour after <paramref name="after"/> in order ("" for the first) that isn't <paramref name="closed"/> (given
    /// to him or dropped), or "" when none is left.
    /// </summary>
    public static string NextFavour(string after, Func<string, bool> closed)
    {
        int from = 0;
        if (!string.IsNullOrEmpty(after))
            for (int i = 0; i < favours.Length; i++)
                if (favours[i].id == after) { from = i + 1; break; }
        for (int i = from; i < favours.Length; i++)
            if (closed == null || !closed(favours[i].id)) return favours[i].id;
        return "";
    }

    /// <summary>The thing Ace is out to get for him tonight, or "": his favour, once he has asked for it, until it's given.</summary>
    public static string Errand(NightLedger ledger) => ledger != null ? ledger.Errand : "";

    // ---------- tonight, at the bins ----------

    public enum Tonight { Ask, AskAgain, Off, Wait }

    /// <summary>
    /// What he says tonight, once Ace has put the bag in (every night after the deal): a night off; nothing yet (no
    /// favour left, or the next isn't <paramref name="inTheGame"/>: Night 3's cones before they exist); the ask again
    /// (he asked before and doesn't have it); or the ask.
    /// </summary>
    public static Tonight WhatTonight(NightLedger ledger, int night, Func<string, bool> inTheGame)
    {
        if (NightOff(night)) return Tonight.Off;
        Favour f = ledger != null ? FindFavour(ledger.Favour) : null;
        if (f == null || inTheGame != null && !inTheGame(f.id)) return Tonight.Wait;
        return ledger.AskedOn > 0 ? Tonight.AskAgain : Tonight.Ask;
    }

    /// <summary>The ask's scene: the warm one when he's warm and it has one.</summary>
    public static string AskScene(Favour favour, int warmth) =>
        favour == null ? "" : warmth >= WarmFrom && !string.IsNullOrEmpty(favour.askWarm) ? favour.askWarm : favour.ask;

    /// <summary>
    /// His verdict on day <paramref name="day"/> (the night after it is tonight), a pool in the Night lines, or "": the
    /// officer's question that day if there was one, else a straight face held or cracked that morning.
    /// </summary>
    public static string Verdict(NightLedger ledger, int day)
    {
        if (ledger == null) return "";
        QuestionData asked = ledger.QuestionOn(day);
        if (asked != null) return asked.cracked ? VerdictFlinched : VerdictQuiet;
        NightDeedData faced = ledger.FacedOn(day);
        if (faced != null) return faced.cracked ? VerdictCracked : VerdictHeld;
        return "";
    }

    /// <summary>His line in the café the morning after a skip: a pool by how warm he is.</summary>
    public static string VisitPool(int warmth) => warmth >= WarmFrom ? VisitWarm : warmth <= ColdFrom ? VisitCold : Visit;

    /// <summary>The night's note: where the thing is, named as Ace knows it ("Barnaby", "the reunion cups"); streets by name.</summary>
    public static string Hint(Favour favour, string thingName) => Said(favour?.hint, thingName, 0);

    // ---------- 2 Nov 2026 (his D10): after Night 1, where it is lives in the notebook ----------

    /// <summary>The nights that still teach where things are on the Now line and in its note: Night 1 (the deal and the gnome).</summary>
    public const int TeachingNights = 1;

    /// <summary>
    /// On the night after day <paramref name="night"/>, the night's addresses live only in the notebook (his D10: "After Night 1
    /// the addresses live only in the notebook; the Now line points at it"): from Night 2. 0 (no day: a bare scene) still teaches.
    /// </summary>
    public static bool WhereInNotebook(int night) => night > TeachingNights;

    /// <summary>The Now line while the thing is still to take, once where it is lives in the notebook: "Grace's cups: see notes".</summary>
    public static string SeeNotes(Favour favour) => favour == null || string.IsNullOrEmpty(favour.seeNotes) ? "" : StreetNames.Resolve(favour.seeNotes);

    /// <summary>The note after his ask on such a night: where it is went into the notebook, said as Ace writing it down (his N067:
    /// "Ace likes to open his notes to jot down other things"). {Thing} as in hint. PLACEHOLDER COPY, for his sister.</summary>
    public const string NotedHint = "{Thing}: Ace wrote down where. See notes.";

    /// <summary>
    /// The night's note once he has asked, on the night after day <paramref name="night"/>: where the thing is (Hint) while the
    /// night still teaches it; from Night 2 that Ace wrote down where (NotedHint), the address on the notebook's page alone.
    /// </summary>
    public static string Hint(Favour favour, string thingName, int night) =>
        favour == null ? "" : WhereInNotebook(night) ? Said(NotedHint, thingName, night) : Said(favour.hint, thingName, night);

    /// <summary>The Now line while the thing is still to take (NightCycle.NowLine): "Barnaby: Grace's step, 12 West Street".
    /// Her bedtime in it is her usual night's; NightCycle passes the night (the overload below).</summary>
    public static string Now(Favour favour, string thingName) => Said(favour?.now, thingName, 0);

    /// <summary>The Now line on the night after day <paramref name="night"/>: her bedtime that night ({bed}, Bedtime).</summary>
    public static string Now(Favour favour, string thingName, int night) => Said(favour?.now, thingName, night);

    /// <summary>What her door says while Ace holds <paramref name="favour"/>'s thing ("Hands full: the cups go to the man
    /// first."), its name as Ace knows it, as written; "" for none.</summary>
    public static string Door(Favour favour, string thingName)
    {
        if (favour == null || string.IsNullOrEmpty(favour.door)) return "";
        return StreetNames.Resolve(favour.door.Replace("{thing}", string.IsNullOrEmpty(thingName) ? "it" : thingName));
    }

    /// <summary>
    /// Grace's bedtime on the night after day <paramref name="night"/>, as a line says it: "12:50" (her usual night), "1:50"
    /// (her Thursday). Read from her plan (GraceNight), never a number of its own, so tuning her night retunes the words.
    /// </summary>
    public static string Bedtime(int night)
    {
        float bed = GraceNight.At(GraceNight.For(night), GraceNight.Act.Bed);
        if (bed < 0f) bed = GraceNight.UsualBed;
        string clock = GraceNight.Clock(bed);   // "12:50 AM": the HUD's clock says AM or PM, and the line's budget is tight
        int space = clock.IndexOf(' ');
        return space > 0 ? clock.Substring(0, space) : clock;
    }

    /// <summary>
    /// His word on when she's asleep on a usual night (16 Nov 2026, her new house: in bed about 1:18 and her lamp off about 1:23,
    /// GraceNight.Walk; until then "1:45", her lamp off at 1:40), the first half hour on the clock after her lamp goes off: his
    /// page ("Asleep by 1:30."), his word on the cups (NightThings: "Out cold by 1:30, he says."), and what he says at the bins
    /// (the Night lines' "She's out cold by quarter to two.", BarkSteps, to say "half past one" with it). A clock of its own, as
    /// he'd say it, but checked against her night as she walks it (the Night rules: never before her lamp goes off, never a
    /// quarter of an hour after), so tuning her night can't leave his word wrong. Saved notebooks keep the words they wrote
    /// ("Asleep by 1:45."): NoteSubjects keeps their short forms.
    /// </summary>
    public const string AsleepBy = "1:30";

    static string Said(string words, string thingName, int night)
    {
        if (string.IsNullOrEmpty(words)) return "";
        string name = string.IsNullOrEmpty(thingName) ? "It" : char.ToUpperInvariant(thingName[0]) + thingName.Substring(1);
        if (words.IndexOf("{bed}", StringComparison.Ordinal) >= 0) words = words.Replace("{bed}", Bedtime(night));
        return StreetNames.Resolve(words.Replace("{Thing}", name));
    }

    // ---------- lessons ----------

    public const string Nerve = "nerve", Feet = "feet", Doors = "doors", Routines = "routines";
    /// <summary>
    /// With Nerve the straight face's green is this much wider (its yellow "near enough" either side stays as it is). Round 4
    /// (7 Nov 2026; his n7 pick a, the 1 Nov plan's D13 A: "a small green that Nerve visibly widens"; his N115 on 1 Nov, "he
    /// taught me the word Nerve... I know it's that thing, but it's hard to tell"): the gnome's green goes from 5% of the bar to
    /// 11.5%, what holds from 9% to 15.5%, a change anyone sees (MorningFace grows it on the bar). Until 7 Nov 1.45, on the green
    /// and the yellow both, from 22% + 3% to 40.6% of the bar: an easy meter made easier, and the lesson invisible.
    /// </summary>
    public const float NerveWidens = 2.3f;
    /// <summary>With Soft feet, Ace's steps are heard this fraction as far (walking 3 m, sneaking 0.5 m).</summary>
    public const float FeetQuieten = .5f;

    public sealed class Lesson
    {
        /// <summary>Saved: never change it once saves exist.</summary>
        public string id = "";
        /// <summary>Its name on screen ("Nerve").</summary>
        public string name = "";
        /// <summary>The note when he teaches it (the night's note at the bottom of the screen, as it was from 6 Oct): since 7 Nov
        /// the moment only should the lesson card fail (LessonMoment).</summary>
        public string learned = "";
        /// <summary>
        /// 7 Nov 2026 (Round 4, his N072: "'Learned: Nerve.' Like, what? This needs to be juicier"): the lesson card's one line
        /// under the skill's name (LessonMoment hands it to Builder J's LessonCard, whose picture is drawn for the lesson's id).
        /// What it changes, in at most WordBudget.CardLineWords. PLACEHOLDER COPY.
        /// </summary>
        public string card = "";
    }

    // Each note says what it changes for the player at the moment it's learned (playtest 4: "Your straight face holds a little
    // longer" came on Night 1, before the player had ever seen the straight face; it only made sense the next morning). Nerve
    // points at the moment it's for, Grace asking about the gnome (his line just before: "Keep it when she asks."), not at a
    // meter the player hasn't met. Not "tomorrow": her question comes on her next visit, which isn't always the next day.
    static readonly Lesson[] lessons =
    {
        new Lesson { id = Nerve, name = "Nerve", learned = "Learned: Nerve. When Grace asks, your face will give less away.",
                     card = "Your straight face's green is wider now." },
        new Lesson { id = Feet, name = "Soft feet", learned = "Learned: Soft feet. Your steps carry half as far.",
                     card = "Your steps carry half as far now." },
        // Nobody pays it yet: its edge (spare keys in the notebook, learned by day) comes with the keys (break-ins chunk D).
        // Kept so a save that learned it (before 6 Oct's rewrite) still finds it.
        new Lesson { id = Doors, name = "Doors", learned = "Learned: Doors. Every house has a key somewhere." },
        // 16 Nov 2026 (Night 3, the cones; the lead's call 4): knowledge, not a dial. Nothing in the rules changes with it: the
        // notebook learns two facts of Grace's night from her own plan (RoutineFacts, read by Lodger on the lesson's line).
        new Lesson { id = Routines, name = "Routines", learned = "Learned: Routines. Grace's hours are in your notebook.",
                     card = "Grace's hours are in your notebook now." },
    };

    public static IReadOnlyList<Lesson> Lessons => lessons;

    public static Lesson FindLesson(string id)
    {
        foreach (Lesson l in lessons) if (l.id == id) return l;
        return null;
    }

    // ---------- Routines: what Grace's night is, from her own plan (16 Nov 2026) ----------

    /// <summary>The fact Routines writes about her window: when she stands at her front window with her tea.</summary>
    public const string WindowFactId = "lodger.page.grace.window";
    /// <summary>The fact Routines writes about her water: when she comes down for her glass of water.</summary>
    public const string WaterFactId = "lodger.page.grace.water";

    /// <summary>
    /// When she is at her front window with her tea on her usual night, as a line says it ("12:04"): the first of her window
    /// watches as she walks her plan (GraceNight.WindowWatches: her walk from the kettle, at her pace, on the night's clock), never a
    /// number of its own, so tuning her night retunes the words. "" when her plan has no watch.
    /// </summary>
    public static string WindowAt()
    {
        (float from, float to)[] watches = GraceNight.WindowWatches(GraceNight.Usual);
        return watches.Length > 0 ? Short(GraceNight.Clock(watches[0].from)) : "";
    }

    /// <summary>When she comes down for her glass of water on her usual night ("2:15"): her plan's Water step. "" when none.</summary>
    public static string WaterAt()
    {
        float water = GraceNight.At(GraceNight.Usual, GraceNight.Act.Water);
        return water < 0f ? "" : Short(GraceNight.Clock(water));
    }

    // "12:04 AM" to "12:04": a line's budget is tight, and her night is all after midnight but its first hour.
    static string Short(string clock)
    {
        int space = clock.IndexOf(' ');
        return space > 0 ? clock.Substring(0, space) : clock;
    }

    /// <summary>
    /// What a lesson writes in the notebook when he teaches it (Lodger, on the lesson's line): Routines, two facts of Grace's usual
    /// night in his hand, her window watch and her water, at the hours her plan walks them (8 words each: the page's line). Every
    /// other lesson writes nothing. Facts about Grace (their ids are "lodger.page.grace.*": NoteSubjects files them under her).
    /// </summary>
    public static IEnumerable<NotebookFactData> LessonFacts(string lesson)
    {
        if (lesson != Routines) yield break;
        string window = WindowAt(), water = WaterAt();
        if (window.Length > 0) yield return Page(WindowFactId, Notebook.Kinds.Schedule, "Grace: front window at " + window + ", tea in hand.");
        if (water.Length > 0) yield return Page(WaterFactId, Notebook.Kinds.Schedule, "Grace comes down for water at " + water + ".");
    }

    /// <summary>The lesson bringing <paramref name="thing"/> back to him pays, or "".</summary>
    public static string LessonFor(string thing) => FindFavour(thing)?.teaches ?? "";

    /// <summary>The straight face's green for a thing whose own is <paramref name="green"/>: wider with Nerve.</summary>
    public static float Green(float green, bool nerve) => nerve ? Math.Min(.6f, green * NerveWidens) : green;

    /// <summary>
    /// The straight face's "near enough" either side of the green (the yellow): the same with Nerve or without since 7 Nov 2026
    /// (Nerve widens the green, the clean hold; the yellow stays the thin nervous edge it is). Until then it widened too.
    /// </summary>
    public static float Near(float near, bool nerve) => near;

    /// <summary>What holds on a meter whose green and yellow are these, with or without Nerve: the green and the yellow both sides.</summary>
    public static float Holds(float green, float near, bool nerve) => Green(green, nerve) + 2f * Near(near, nerve);

    /// <summary>How far one of Ace's steps is heard, given its own reach: half as far with Soft feet.</summary>
    public static float StepReach(float radius, bool feet) => feet ? radius * FeetQuieten : radius;

    // ---------- his pages ----------

    /// <summary>Whose his pages are in the notebook: a heading of their own, laid out first.</summary>
    public const string PagesWho = "lodger.pages";
    public const string PagesName = "His pages";

    /// <summary>
    /// The pages that come with the notebook on Night 0 (what he has seen from the bins in two weeks): only the ones
    /// about something <paramref name="inTheGame"/> (the parking page waits for the cones; null: every page).
    /// </summary>
    public static IEnumerable<NotebookFactData> Pages(Func<string, bool> inTheGame = null)
    {
        foreach ((string about, NotebookFactData page) in FirstPages())
            if (about.Length == 0 || inTheGame == null || inTheGame(about)) yield return page;
    }

    /// <summary>
    /// His first pages about <paramref name="favour"/> (the parking page about the cones): the ones a save that heard the deal before
    /// that favour was in the game never got. 16 Nov 2026 (Night 3; the lead's call 7): they go in on that favour's ask, on the line
    /// Ace hears of the thing (NightZero.OnAskLine); a notebook that has them already learns nothing.
    /// </summary>
    public static IEnumerable<NotebookFactData> PagesAbout(string favour)
    {
        if (string.IsNullOrEmpty(favour)) yield break;
        foreach ((string about, NotebookFactData page) in FirstPages())
            if (about == favour) yield return page;
    }

    // The first pages, each with what it is about when it waits for that to be in the game ("" for none).
    static IEnumerable<(string about, NotebookFactData page)> FirstPages()
    {
        // Her house as the night names it everywhere (playtest 7; 12 words as it reads). Playtest 4: her usual bedtime moved to
        // 1:20, lamp off 1:40 (GraceNight). 16 Nov 2026, her new house: bed 12:50, her lamp off about 1:23; asleep by 1:30
        // (AsleepBy). The page's id is unchanged (saves hold it); a notebook that has the old words keeps them.
        yield return ("", Page("lodger.page.grace", Notebook.Kinds.Schedule,
            "Grace: 12 " + StreetNames.Token(GraceStreet) + ", the yellow house, porch light. Asleep by " + AsleepBy + "."));
        yield return ("", Page("lodger.page.gnome", Notebook.Kinds.Possession,
            "A gnome on her step. It faces the alley."));
        yield return ("", Page("lodger.page.windows", Notebook.Kinds.Schedule,
            "The street's windows go dark one by one. All by three."));
        yield return (Cones, Page("lodger.page.parking", Notebook.Kinds.Claim,
            "Nobody parks on " + StreetNames.Token("west") + " at night."));
    }

    /// <summary>
    /// The page bringing <paramref name="thing"/> back pays, or null: none while what it's about isn't
    /// <paramref name="inTheGame"/> yet (null: pay it whatever it's about).
    /// </summary>
    public static NotebookFactData PageFor(string thing, Func<string, bool> inTheGame = null)
    {
        Favour f = FindFavour(thing);
        if (f == null || string.IsNullOrEmpty(f.pageId)) return null;
        if (inTheGame != null && !string.IsNullOrEmpty(f.pageNeeds) && !inTheGame(f.pageNeeds)) return null;
        return Page(f.pageId, Notebook.Kinds.Secret, f.pageText);
    }

    /// <summary>His note on the counter (the third skip in a row), kept as one of his pages.</summary>
    public static NotebookFactData NotePage(string favour)
    {
        Favour f = FindFavour(favour);
        return f != null && !string.IsNullOrEmpty(f.note) ? Page("lodger.note." + f.id, Notebook.Kinds.Claim, f.note) : null;
    }

    static NotebookFactData Page(string id, string kind, string text) => new NotebookFactData
    {
        id = id,
        who = PagesWho,
        name = PagesName,
        kind = kind,
        text = text,
        source = Notebook.Sources.Inherited,
        sure = Notebook.Sureness.Sure,
    };
}
