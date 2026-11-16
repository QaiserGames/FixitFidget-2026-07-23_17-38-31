using System;
using System.Collections.Generic;

// ---------------------------------------------------------------------------
// What goes into Ace's notebook, and when (claude/night-notebook-spec.md §3).
//
// Only facts from lines that are already in the game, written as Ace's
// shorthand of what the person actually said - no new character canon.
// Wording approved by Mansoor, 27 Sept 2026. To change what the notebook says,
// change it here (the ids must stay the same, or saved notebooks would learn
// the same thing twice). Three of Grace's lines were cut to the notebook's word
// budget (WordBudget.Page, 12) after the third playtest, 7 Oct 2026; a notebook
// that already has them keeps the longer wording (what was written stays).
//
// No Unity types: Tests/NotebookRules compiles this file.
// ---------------------------------------------------------------------------
public static class NotebookEntries
{
    public const string GraceId = GraceCameraEpisode.ProfileId;
    // Her profile's characterName; used when a save's memory is all there is to go on.
    public const string GraceName = "Grace";

    /// <summary>Grace's camera intake (GraceCameraEpisode.Intake): four things she tells Ace.</summary>
    public static IEnumerable<NotebookFactData> GraceIntake(string name)
    {
        name = string.IsNullOrWhiteSpace(name) ? GraceName : name;
        yield return Told("grace.camera.strap", GraceId, name, Notebook.Kinds.Possession,
            "A camera with a scratched strap. Wants the strap left alone.");
        yield return Told("grace.husband.strap", GraceId, name, Notebook.Kinds.Relationship,
            "Her husband carried that strap everywhere.");
        yield return Told("grace.reunion.date", GraceId, name, Notebook.Kinds.Schedule,
            "Family reunion tomorrow. She might let someone put her in the picture.");
        yield return Told("grace.behind.camera", GraceId, name, Notebook.Kinds.Claim,
            "Usually stays behind the camera.");
    }

    // Since the dialogue pass her camera story comes in two halves (GraceCameraEpisode): the request
    // (the strap, her husband) and her thanks once Ace takes the camera (the reunion, the photos she
    // avoids). Each fact is learned when it's said; GraceIntake is still all four (backfill, checks).
    static readonly string[] SaidInHerRequest = { "grace.camera.strap", "grace.husband.strap" };

    /// <summary>What her Day 1 request tells Ace: the strap, and whose it was.</summary>
    public static IEnumerable<NotebookFactData> GraceIntakeSaid(string name)
    {
        foreach (NotebookFactData fact in GraceIntake(name))
            if (Array.IndexOf(SaidInHerRequest, fact.id) >= 0) yield return fact;
    }

    /// <summary>What her thanks tells Ace once the camera job is taken: the reunion, and that she stays behind the camera.</summary>
    public static IEnumerable<NotebookFactData> GraceThanksSaid(string name)
    {
        foreach (NotebookFactData fact in GraceIntake(name))
            if (Array.IndexOf(SaidInHerRequest, fact.id) < 0) yield return fact;
    }

    /// <summary>
    /// Round 4 (7 Nov 2026; his n9 pick a: "Clues from Grace, her neighbour and the man; the rest talk about themselves"): her
    /// evening, from her own mouth, as she thanks Ace for taking the shutter on Day 2 (GraceCameraEpisode.ShutterAcceptedLine:
    /// "Then home for my late film. Bed by twenty past one.", which her new house's hours make "...Bed by ten to one."). Until 7
    /// Nov a stranger at a table said it ("Grace never misses her late film. Bed by half one.": gossip.grace.film, retired below),
    /// the "thieves' guild" he heard. Told, sure. 9 words.
    /// </summary>
    public static NotebookFactData GraceEvening(string name) =>
        Told(GraceEveningId, GraceId, string.IsNullOrWhiteSpace(name) ? GraceName : name, Notebook.Kinds.Schedule, GraceEveningText);

    public const string GraceEveningId = "grace.evening";
    /// <summary>
    /// What Ace writes of her evening: her bedtime on a usual night as her plan has it (GraceNight.UsualBed, 12:50 since her new
    /// house of 16 Nov 2026; the Night rules hold the words to it). Until then "Her late film after the reunion. Bed about 1:20."
    /// (a notebook that wrote it keeps it, and its short form: NoteSubjects).
    /// </summary>
    public const string GraceEveningText = "Her late film after the reunion. Bed about 12:50.";

    /// <summary>
    /// Grace's neighbour (Round 4, his n9 pick a: "her neighbour"; the brief: "one named regular who lives on West Street; pick
    /// one from the roster"): Walter, from the café's walk-in names (CustomerSpawner's First Names, on his Mac's scene and in the
    /// code's own list), who lives next door to her at 14 West Street. His is the one name the walk-ins never take
    /// (CustomerSpawner.ResetRoster keeps it), so Walter is only ever him. He says where she keeps her good cups (the gossip
    /// below). Round 6 (8 Nov 2026): he visits in person on Day 2 (NeighbourSteps makes Regular_Walter.asset with this id and his
    /// Day 2 visit) and says it himself, seated, when Ace talks to him (GuestGossip). PLACEHOLDER.
    /// </summary>
    public const string GraceNeighbourId = "walter", GraceNeighbourName = "Walter";
    /// <summary>His house, the street as its token: next door to hers (12).</summary>
    public static string GraceNeighbourHome => "14 " + StreetNames.Token("west");

    /// <summary>What Grace's return visit adds, by how the reunion photo turned out (GraceCameraEpisode.ReturnLine).</summary>
    public static NotebookFactData GraceReturn(string name, GracePhotoOutcome outcome)
    {
        name = string.IsNullOrWhiteSpace(name) ? GraceName : name;
        return outcome switch
        {
            GracePhotoOutcome.Clear => Told("grace.reunion.photo", GraceId, name, Notebook.Kinds.Possession,
                "In the middle of the reunion photo. Left the shop a print."),
            GracePhotoOutcome.Imperfect => Told("grace.reunion.photo", GraceId, name, Notebook.Kinds.Claim,
                "Reunion photo has a smudge. Told everyone it was artistic."),
            GracePhotoOutcome.Missed => Told("grace.reunion.photo", GraceId, name, Notebook.Kinds.Claim,
                "Missed the reunion photo. Hasn't given up on the camera."),
            _ => null
        };
    }

    /// <summary>
    /// Any other regular's repair request: what they brought in and what is
    /// wrong with it, in their own intake's words ({device}: {fault}).
    /// </summary>
    public static NotebookFactData RegularRepair(string who, string name, string device, string fault)
    {
        if (string.IsNullOrWhiteSpace(who) || string.IsNullOrWhiteSpace(device)) return null;
        string thing = device.Trim().ToLowerInvariant();
        string problem = string.IsNullOrWhiteSpace(fault) ? "broken" : fault.Trim().ToLowerInvariant();
        return Told(who + ".brought." + Slug(thing), who, string.IsNullOrWhiteSpace(name) ? who : name,
            Notebook.Kinds.Possession, $"Brought in {Article(thing)} {thing}: {problem}.");
    }

    /// <summary>
    /// Ace saw a regular come out of, or go into, their own front door (night
    /// step 3, claude/night-homes-spec.md §3.3). One fact per person,
    /// "{who}.home": the first sighting is what gets written down; a sighting on
    /// a later day confirms it and can make Ace surer (HomeRules.SightingSureness).
    /// <paramref name="looks"/> is the house as seen ("the saffron house"); the
    /// street goes in as a token, so renaming the street renames it here too.
    /// </summary>
    public static NotebookFactData HomeSeen(string who, string name, string looks, string number, string streetId,
                                            bool cameOut, string sure)
    {
        if (string.IsNullOrWhiteSpace(who)) return null;
        string house = string.IsNullOrWhiteSpace(looks) ? "a house" : looks.Trim();
        string where = string.IsNullOrWhiteSpace(streetId) ? ""
            : string.IsNullOrWhiteSpace(number) ? " on " + StreetNames.Token(streetId)
            : " at " + number.Trim() + " " + StreetNames.Token(streetId);
        return new NotebookFactData
        {
            id = who + ".home",
            who = who,
            name = string.IsNullOrWhiteSpace(name) ? who : name,
            kind = Notebook.Kinds.Address,
            text = (cameOut ? "Came out of " : "Went into ") + house + where + ".",
            source = Notebook.Sources.Seen,
            sure = string.IsNullOrWhiteSpace(sure) ? Notebook.Sureness.Hunch : sure
        };
    }

    /// <summary>
    /// Facts an existing save already implies, with the day each happened: a
    /// save made before the notebook existed, whose regulars' memory says Grace
    /// has been in with her camera, gets what she said that day. Learning is
    /// idempotent, so running this on every load is harmless.
    /// </summary>
    public static IEnumerable<(NotebookFactData fact, int day)> Backfill(RegularMemoryData[] memories)
    {
        if (memories == null) yield break;
        foreach (RegularMemoryData memory in memories)
        {
            if (memory == null || memory.profileId != GraceId || !memory.graceCameraAttempted) continue;
            int day = Math.Max(1, memory.graceCameraDay);
            foreach (NotebookFactData fact in GraceIntake(GraceName)) yield return (fact, day);
            if (!memory.graceReturnAcknowledged) continue;
            // The return day is not in the memory; it was the next visit at the earliest.
            NotebookFactData photo = GraceReturn(GraceName, GraceCameraEpisode.PhotoOutcome(memory));
            if (photo != null) yield return (photo, day + 1);
        }
    }

    // ---------- gossip: what a seated guest says, and what Ace writes down (24 Oct 2026; Designer P's spec §2.4, approved by
    // him for building on 24 Oct) ----------
    //
    // One of the four things to do while waiting he chose on 22 Oct: "chatting with seated guests". A seated guest (a patron
    // or a settled guest, never a customer waiting on Ace) with a "…" over the head says one line when Ace presses E, and the
    // notebook learns a fact about someone the night cares about: Grace, the Officer, the man at the bins. Walk-ins never
    // get entries, so the fact is filed under the person it is ABOUT, overheard and only likely. The ids start "gossip." so
    // nothing that asks whether the notebook knows a thing of the night (NightThings, by the thing's own id) mistakes a
    // guest's word for the owner's or his. Each day's data names its ids (DayDefinition.gossip; Day 1 none).
    //
    // WHO KNOWS ABOUT GRACE (Round 4, 7 Nov 2026; his Day 2 words: "I don't get why this guy just told me something about grace.
    // Like, are we in the thieves guild?... They should not know anything about grace. Every customer should be different";
    // his n9 pick a). A clue now comes from someone who'd know: her neighbour (by: Walter, next door), Grace herself (her
    // evening: GraceEvening) or the man (his word on the cups: NightThings). A line a stranger said about the night's people is
    // retired: kept in the table (a notebook that learned it keeps it; the days' data still names its id), never dealt again.
    //
    // ONLY THE PERSON WHO'D KNOW SAYS IT (Round 6, 8 Nov 2026; his 7 Nov words: "i have no idea why i can talk to certain customers
    // and they all just tell me about grace"). Until Round 6 the guest dealt Walter's line said it AS him ("Walter, Grace's
    // neighbour. Her good cups?..."), and a retired line's slot went to a stranger's small talk with a "…" over them, so the only
    // people who looked talkable told him about Grace. Now a line is dealt only when it has a "by" and that person is seated
    // (IsDealt; GuestGossip: Walter visits in person on Day 2, NeighbourSteps), he says it in his own words with no introduction (the
    // pin over his head says who), and a retired line deals nothing: everyone else talks about themselves (Regulars' cards). The
    // small talk below (SmallTalk) stays as the last resort for a guest without a card or a kind.
    //
    // The guest's line is at most GossipLineWords (10; the bark's budget); the fact at most WordBudget.Page (12) and, so it
    // reads whole as its subject's line on the night's page with "(likely)" after it, at most GossipFactWords (7). The checks:
    // Fixit Fidget > Checks > Night notebook rules, and Downtime rules. EVERY WORD IS PLACEHOLDER COPY, for his sister.

    /// <summary>One line of gossip: its id (the notebook fact's), who it's about, what the guest says and what Ace notes.</summary>
    public sealed class Gossip
    {
        public string id = "";
        /// <summary>Whose subject the fact goes under: a profile id ("grace", "officer"), or "lodger.pages" (the man at the bins).</summary>
        public string who = "";
        /// <summary>What Ace calls them.</summary>
        public string name = "";
        public string kind = Notebook.Kinds.Claim;
        /// <summary>What the guest says (Barks.Say), at most GossipLineWords.</summary>
        public string line = "";
        /// <summary>What the notebook gets, at most GossipFactWords.</summary>
        public string fact = "";
        /// <summary>2 Nov 2026: the id of the fact this gossip says again in other words (the owner's, or his page's), or "":
        /// the phone's Notes shows the two once (Twin).</summary>
        public string sameAs = "";
        /// <summary>7 Nov 2026: who says it, by their regular id (GraceNeighbourId: Walter). Round 6: dealt only to that person,
        /// seated, and said by them; a line with no "by" is never dealt (IsDealt).</summary>
        public string by = "";
        /// <summary>7 Nov 2026: a stranger's word about the night's people (the thieves' guild): never dealt again (Round 6: and nothing
        /// in its slot). Kept so its id still reads (a notebook that learned it, the days' data).</summary>
        public bool retired;
    }

    /// <summary>
    /// Round 6 (8 Nov 2026): whether <paramref name="g"/> can be dealt at all: it has someone who says it (a "by") and isn't retired.
    /// GuestGossip deals such a line only to the seated guest who IS that person; nobody else ever says a clue.
    /// </summary>
    public static bool IsDealt(Gossip g) => g != null && !g.retired && !string.IsNullOrEmpty(g.by);

    public const string GossipGraceCups = "gossip.grace.cups", GossipGraceFilm = "gossip.grace.film",
                        GossipOfficerAsking = "gossip.officer.asking", GossipLodgerBefore = "gossip.lodger.before";

    /// <summary>A guest's line: at most this many words (the bark's budget, P's §2.4).</summary>
    public const int GossipLineWords = 10;
    /// <summary>A gossip fact: at most this many words, so "(likely)" still fits the night page's 8-word line (NoteSubjects.LineWords).</summary>
    public const int GossipFactWords = 7;

    // Who the man at the bins is in the notebook (LodgerStory.PagesWho) and the Officer's profile (OfficerStory.ProfileId):
    // written out, so this file still compiles on its own (Tests/NotebookRules); the Night notebook rules check they match.
    public const string GossipOfficerWho = "officer", GossipLodgerWho = "lodger.pages";
    /// <summary>The reunion cups' own id (NightThings.GraceCups), written out for the same reason.</summary>
    public const string GraceCupsThing = "grace.cups";

    static readonly Gossip[] gossip =
    {
        // Day 2: where her good cups are, from her neighbour (Round 4: they're in her kitchen cupboard, top shelf, at night:
        // GraceHouse; the night's page names the spot once Ace knows this, NoteSubjects). The man's own word on the cups is when
        // she's asleep, not where (NightThings). Until 7 Nov a stranger said "Grace bought fancy cups for the reunion." and the
        // fact was "Reunion cups: a box on her worktop." (a notebook that learned it keeps it). Round 6 (8 Nov 2026): Walter says
        // it himself, seated at his table, so the line no longer opens "Walter, Grace's neighbour." (the pin over him says who; the
        // notebook's fact still names him). 10 words; the fact 7.
        new Gossip { id = GossipGraceCups, who = GraceId, name = GraceName, kind = Notebook.Kinds.Possession, by = GraceNeighbourId,
                     line = "Grace's good cups live in the kitchen cupboard. Top shelf.",
                     fact = "Walter: good cups, kitchen cupboard, top shelf." },
                     // (2 Nov 2026 twinned this with the night's thing, NightThings.GraceCups, so the cups said twice showed once;
                     // 7 Nov 2026, Round 4 E: the two say different things now, where and when, so both show: no twin.)
        // Retired 7 Nov 2026: a stranger knowing her bedtime. She says her evening herself now (GraceEvening, on Day 2). Its
        // words are her old house's hours (1:20) and stay as they were: it's never dealt again, and a notebook that learned it
        // keeps its own copy whatever the table says.
        new Gossip { id = GossipGraceFilm, who = GraceId, name = GraceName, kind = Notebook.Kinds.Schedule, retired = true,
                     line = "Grace never misses her late film. Bed by half one.",
                     fact = "TV from 11, in bed about 1:20.", sameAs = GraceEveningId },
        // Day 3 (retired 7 Nov 2026: strangers knowing the night's people): the Officer asking round, the man's story.
        new Gossip { id = GossipOfficerAsking, who = GossipOfficerWho, name = "Officer", kind = Notebook.Kinds.Claim, retired = true,
                     line = "The Officer's been asking about a man. Everyone.",
                     fact = "Asking the whole street about a man." },
        new Gossip { id = GossipLodgerBefore, who = GossipLodgerWho, name = "The man at the bins", kind = Notebook.Kinds.Claim, retired = true,
                     line = "That man by your bins? Here before the last owner.",
                     fact = "Was here before the last owner." },
    };

    // ---------- small talk: what everyone else at a table says, about themselves (Round 4, 7 Nov 2026) ----------
    //
    // His n9 words: "every NPC should have like their own backstory. So it feels authentic." Eight lines about the speaker, never
    // about Grace, the Officer or the man, and the notebook learns nothing. Ids start "talk." (never a fact's). At most
    // GossipLineWords. Round 6: a guest's own card (Regulars) and their kind's lines come first; these are the last resort for a
    // guest with neither (GuestGossip.TalkFor), and nothing is dealt in a retired line's slot any more (SmallTalkOn is kept for
    // the rules check only). Since run 1 (8 Nov 2026, Round 6 fix C2: a shy stranger said his one line three times) these are also
    // the shared ones behind every stranger's kind and any regular's pool of fewer than three (GuestGossip.Pool), so they keep the
    // small talk's rules: no "...", at most 10 words (People's lines checks them). PLACEHOLDER COPY: his sister writes them.

    /// <summary>One line of small talk: its id and what the guest says. No fact.</summary>
    public sealed class Talk
    {
        public string id = "", line = "";
    }

    static readonly Talk[] smallTalk =
    {
        new Talk { id = "talk.window", line = "Best seat in the house, this. My knees agree." },
        new Talk { id = "talk.third", line = "Third coffee today. Don't tell my doctor." },
        new Talk { id = "talk.quiet", line = "I come in for the quiet. Mostly." },
        new Talk { id = "talk.dog", line = "My dog would love it here. He's not allowed." },
        new Talk { id = "talk.dayoff", line = "First day off in a month. Bliss." },
        new Talk { id = "talk.novel", line = "I'm meant to be writing a novel. Chapter one." },
        new Talk { id = "talk.rain", line = "Rain later, they say. I brought nothing." },
        new Talk { id = "talk.crossword", line = "Seven down: eight letters. It's been an hour." },
    };

    /// <summary>Every line of small talk (the checks).</summary>
    public static IReadOnlyList<Talk> SmallTalk => smallTalk;

    /// <summary>The small talk with this id, or null.</summary>
    public static Talk SmallTalkFor(string id)
    {
        if (string.IsNullOrEmpty(id)) return null;
        foreach (Talk t in smallTalk) if (t.id == id) return t;
        return null;
    }

    /// <summary>The small talk for the <paramref name="slot"/>th retired line of day <paramref name="day"/>: the same each time
    /// that day is played, different from one day and slot to the next. (Round 6: no longer dealt; the Night rules check still
    /// reads it, so it stays pure and stable.)</summary>
    public static Talk SmallTalkOn(int day, int slot)
    {
        int n = smallTalk.Length;
        int i = (Math.Max(0, day) * 2 + Math.Max(0, slot)) % n;
        return smallTalk[i];
    }

    /// <summary>Every line of gossip, in the days' order (the checks, the rules); the retired ones too.</summary>
    public static IReadOnlyList<Gossip> GossipTable => gossip;

    /// <summary>The gossip with this id, or null.</summary>
    public static Gossip GossipFor(string id)
    {
        if (string.IsNullOrEmpty(id)) return null;
        foreach (Gossip g in gossip) if (g.id == id) return g;
        return null;
    }

    /// <summary>What Ace notes from <paramref name="g"/>: filed under who it's about, overheard, likely. Null for none.</summary>
    public static NotebookFactData Overheard(Gossip g)
    {
        if (g == null || string.IsNullOrEmpty(g.id)) return null;
        return new NotebookFactData
        {
            id = g.id,
            who = g.who,
            name = g.name,
            kind = g.kind,
            text = g.fact,
            source = Notebook.Sources.Overheard,
            sure = Notebook.Sureness.Likely
        };
    }

    // ---------- what has stopped being true, and what is said twice (2 Nov 2026, Round 2: his D6, "Notes grouped and folded") ----------
    //
    // His playtest (1 Nov, N155, Grace's page on Day 3): "But this is just word vomit... I'm not reading all this as a player."
    // Ten lines, one of them over ("Family reunion tomorrow. She might let someone put her in the picture." on Day 3, the day
    // her photo came back) and two saying one thing ("Reunion cups: a box on her worktop." from a guest, "Reunion cups in her
    // kitchen: a box on the worktop. His word." from his word). The phone's Notes (RecapPhone) leaves out a fact that has lapsed
    // and shows a pair of twins once, the surer of the two. Nothing saved changes: the notebook keeps every fact (the night's
    // page, the save, the checks); this is only how the phone reads them, so a rewritten line or a new table entry needs no
    // save change.

    /// <summary>A fact with an end: it lapses <c>days</c> days after the day it was learned, or as soon as the notebook knows
    /// <c>endedBy</c> (a later fact that says how it went).</summary>
    public sealed class Lapse
    {
        public string id = "", endedBy = "";
        public int days;
    }

    static readonly Lapse[] lapses =
    {
        // "Family reunion tomorrow": over once her return says how the photo went, and two days on at the latest (the reunion
        // was the day after she said it).
        new Lapse { id = "grace.reunion.date", endedBy = "grace.reunion.photo", days = 1 },
    };

    /// <summary>Every fact with an end (the checks).</summary>
    public static IReadOnlyList<Lapse> Lapses => lapses;

    /// <summary>
    /// True when <paramref name="fact"/> has lapsed by <paramref name="today"/>: its days are up, or the notebook has the fact
    /// that ends it (<paramref name="knows"/>, by id; null: only the days count).
    /// </summary>
    public static bool Lapsed(NotebookFactData fact, int today, Func<string, bool> knows)
    {
        if (fact == null || string.IsNullOrEmpty(fact.id)) return false;
        foreach (Lapse lapse in lapses)
        {
            if (lapse.id != fact.id) continue;
            if (lapse.days > 0 && today > fact.day + lapse.days) return true;
            return lapse.endedBy.Length > 0 && knows != null && knows(lapse.endedBy);
        }
        return false;
    }

    /// <summary>The id of the fact <paramref name="id"/> says again in other words (a guest's gossip and the fact it repeats,
    /// either way round), or "" for none.</summary>
    public static string Twin(string id)
    {
        if (string.IsNullOrEmpty(id)) return "";
        foreach (Gossip g in gossip)
        {
            if (string.IsNullOrEmpty(g.sameAs)) continue;
            if (g.id == id) return g.sameAs;
            if (g.sameAs == id) return g.id;
        }
        return "";
    }

    /// <summary>Of two twins, the one to show: the surer (Notebook.Rank), and on a tie the one learned later.</summary>
    public static NotebookFactData Keep(NotebookFactData a, NotebookFactData b)
    {
        if (a == null) return b;
        if (b == null) return a;
        int ra = Notebook.Rank(a.sure), rb = Notebook.Rank(b.sure);
        if (ra != rb) return ra > rb ? a : b;
        return b.day >= a.day ? b : a;
    }

    private static NotebookFactData Told(string id, string who, string name, string kind, string text) => new()
    {
        id = id,
        who = who,
        name = name,
        kind = kind,
        text = text,
        source = Notebook.Sources.Told,
        sure = Notebook.Sureness.Sure
    };

    private static string Article(string word) =>
        word.Length > 0 && "aeiou".IndexOf(word[0]) >= 0 ? "an" : "a";

    private static string Slug(string text)
    {
        var chars = new char[text.Length];
        int n = 0;
        foreach (char c in text)
            chars[n++] = char.IsLetterOrDigit(c) ? char.ToLowerInvariant(c) : '-';
        return new string(chars, 0, n).Trim('-');
    }
}
