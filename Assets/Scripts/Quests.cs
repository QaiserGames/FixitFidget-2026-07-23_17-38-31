using System;
using System.Collections.Generic;
using UnityEngine;

// ---------------------------------------------------------------------------
// THE QUESTS: WHAT ACE IS BUILDING UP TO, IN PICTURES AND COUNTS (10 Nov 2026; the spine: see Spine)
//
// His words (10 Nov): "the best way to do that is through the quest system, the whole checkpoint or the building up to whatever
// you're currently working on. The quest while being on cart is to get the cafe, when in cafe, the whole actual premise is
// franchising ... so with it having a sense of quests, it would make the purpose and the game feel more alive". And his rule of
// 7 Nov: "More icons and less words are always better."
//
// WHAT A QUEST IS. A picture, a title of at most four words, and a short list of STEPS; a step is a picture, at most four
// words, and a count ("2 / 3", "$45 / $150") or a tick. One MAIN quest a chapter (the cart's "Get the keys", the café's "A
// second Ace's"), and SIDE quests that people give once Ace has met them (Grace's camera, the man at the bins, the thrift
// find). Nothing here issues an order or changes a day: a step LISTENS to what the game already counts.
//
// WHERE THE COUNTS COME FROM. Wherever the game already knows, the step reads it live: the till, the stars (ReputationLedger),
// the dust sheets still lying (CafeLayout), the man's favours (NightLedger), Grace's camera (her regular's memory). So a save
// from before the quests shows the right ticks the first time it is opened, with nothing migrated. The few things nothing else
// counts are the quests' own counters (coffees sold on the cart: Add), and a step once done STAYS done (Latch: the deposit
// stays saved after the money is spent), both saved with the checkpoint (QuestSaveData).
//
// WHO SHOWS THEM. QuestHud: one chip under the HUD's column (the main quest's next step and its count), and the CHECKPOINT, the
// moment a step lands (the chip turns to gold with a tick and the star's sound; a finished quest gets a card). The phone's
// Quests page (RecapPhone, where Franchise was): every quest in play with its steps. The cart's goal bar is the same step's
// count, wherever it is drawn. Tick is called a few times a second while the game runs (QuestHud); the first Tick after a boot
// latches what is already true WITHOUT a checkpoint (a five-star save doesn't celebrate five stars again).
//
// PLACEHOLDER COPY AND PICTURES: every title and step is within four words for his sister to rewrite; every picture is one the
// icon sheet already has (the art list's rows), standing in until the quests have their own.
//
// 16 NOV 2026: HQ'S LADDER (his note of 15 Nov: "the quests and the overall game design of it all still seems half finished";
// claude/six-answers-2026-11-16.md, the quest round). The café's main quest said "Earn five stars 1 / 5" for days on end: on
// his Day 2 the HUD said the goal three times (the stars' road, the chip, the toast) and the chip moved five times in about 27
// days. Now its steps are the five stars themselves, each named as the ledger names it (ReputationRules.StarNames: "Open for
// business", "Known on the street", "Neighbourhood favourite", "Talk of the district", "Best in the city") and counting the
// café's reputation towards it, so the chip moves with every review (Overcooked's stars on a level's bar, Stardew's bundle
// counts: progress you see between the milestones). Then the lease. "Open Ace's" went (it ticked itself at the first closing:
// no goal), and the dust sheets are a side quest of their own, "Under the sheets" (for more seats), so the chip
// never asks for them in the middle of a day. Their save ids stay: "cafe.sheets" is the side quest's step now, and an old
// save's "cafe.open" and "cafe.stars" are kept in its record and drawn nowhere.
// ---------------------------------------------------------------------------
public enum QuestKind { Main, Side }

/// <summary>One step of a quest: a picture, at most four words, and a count or a tick.</summary>
public sealed class QuestStep
{
    /// <summary>Its save id ("cart.coffees"): SAVE IDENTITY, never rename.</summary>
    public string id = "";
    /// <summary>At most four words (Quests.StepWords).</summary>
    public string words = "";
    /// <summary>Its picture: a packed icon's sheet name (NoteIcons, "drink_coffee").</summary>
    public string icon = "";
    /// <summary>How many make it done (1: a tick).</summary>
    public int target = 1;
    /// <summary>Its count is dollars ("$45 / $150").</summary>
    public bool money;
    /// <summary>Done only when something says so (Quests.Latch: signing the lease); its count is then only what it shows.</summary>
    public bool byHand;
    /// <summary>The count now, from the game's own state. Null: 0 until latched.</summary>
    public Func<int> count;
    /// <summary>16 Nov 2026 (HQ's ladder): when set, the step lands when this is true, whatever its count says: a rung lands with its
    /// star at closing, while its count follows the day's reviews as they come in. Null: it lands when its count reaches its target.</summary>
    public Func<bool> done;
}

/// <summary>A quest: a picture, a title, its steps, who gave it, and what finishing it gets.</summary>
public sealed class Quest
{
    /// <summary>Its save id ("cart.keys"): SAVE IDENTITY, never rename.</summary>
    public string id = "";
    public QuestKind kind = QuestKind.Main;
    /// <summary>The chapter it belongs to (Spine.Cart, Spine.Cafe, Spine.NextCity).</summary>
    public int chapter = Spine.Cafe;
    /// <summary>At most four words.</summary>
    public string title = "";
    /// <summary>Its picture: a packed icon's sheet name.</summary>
    public string icon = "";
    /// <summary>Who gave it, for a side quest ("Grace"); "" for a main one.</summary>
    public string from = "";
    /// <summary>What finishing it gets, in at most four words ("The keys to Ace's").</summary>
    public string prize = "";
    /// <summary>A line of its own under its title on the phone, in place of who gave it or what it gets ("To be continued").</summary>
    public string note = "";
    public QuestStep[] steps = new QuestStep[0];
    /// <summary>A side quest shows once this is true (Ace has met its giver). Null: from the chapter's start.</summary>
    public Func<bool> offered;
}

public static class Quests
{
    // ---- ids (SAVE IDENTITY) ----
    public const string CartKeys = "cart.keys", SecondAces = "cafe.second", NextCity = "city.next";
    public const string StepCoffees = "cart.coffees", StepRepair = "cart.repair", StepDeposit = "cart.deposit";
    /// <summary>14 Nov 2026 (storyboard 1): the cart's first step (the barrow pushed to its pitch) and its last (his own door).</summary>
    public const string StepPitch = "cart.pitch", StepHome = "cart.home";
    public const string StepSheets = "cafe.sheets", StepLease = "cafe.lease";
    /// <summary>The café's first steps before HQ's ladder (16 Nov 2026): no quest has them now; an old save keeps them in its record.</summary>
    public const string StepOpen = "cafe.open", StepStars = "cafe.stars";
    /// <summary>16 Nov 2026: the café's rung for a star, 1 to 5: "cafe.star1" ... "cafe.star5" (SAVE IDENTITY, never rename).</summary>
    public static string StepStar(int star) => "cafe.star" + star;
    public const string StepArrive = "city.arrive";
    public const string SideCamera = "side.grace.camera", SideBins = "side.bins", SideThrift = "side.thrift";
    /// <summary>16 Nov 2026: the dust sheets, a side quest of their own (its step keeps the old id, StepSheets).</summary>
    public const string SideSheets = "side.sheets";
    /// <summary>The quests' own counters: drinks and repairs handed over on the cart.</summary>
    public const string CountCartDrinks = "cart.drinks", CountCartRepairs = "cart.repairs";

    /// <summary>The cart's first step: this many coffees sold.</summary>
    public const int CoffeesToSell = 1;
    /// <summary>The most words a title or a step may have (the Quests rules check every one).</summary>
    public const int TitleWords = 4, StepWords = 4;

    static Quest[] all;
    static readonly HashSet<string> doneSteps = new HashSet<string>(StringComparer.Ordinal);
    static readonly HashSet<string> doneQuests = new HashSet<string>(StringComparer.Ordinal);
    static readonly Dictionary<string, int> counters = new Dictionary<string, int>(StringComparer.Ordinal);
    static int cartMornings;
    static bool settled;   // the first Tick after a boot has latched what was already true

    /// <summary>A step landed (its quest, the step): the checkpoint. Never for what was already true at boot.</summary>
    public static event Action<Quest, QuestStep> StepDone;
    /// <summary>A quest's last step landed.</summary>
    public static event Action<Quest> QuestDone;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        doneSteps.Clear();
        doneQuests.Clear();
        counters.Clear();
        cartMornings = 0;
        settled = false;
        StepDone = null;
        QuestDone = null;
    }

    // ------------------------------------------------------------------ the quests

    /// <summary>Every quest in the game, in the order the phone lists them.</summary>
    public static IReadOnlyList<Quest> All => all ?? (all = Build());

    static Quest[] Build()
    {
        var list = new List<Quest>
        {
            // CHAPTER 0, THE CART: the shop's keys. One morning (storyboard 1, 14 Nov 2026): the barrow to its pitch, the first
            // coffee, the first fix, a deposit the till can't reach, and his own door at dusk.
            new Quest
            {
                id = CartKeys, kind = QuestKind.Main, chapter = Spine.Cart, title = "Get the keys", icon = NoteIcons.CafeAce,
                prize = "The keys to Ace's",
                steps = new[]
                {
                    new QuestStep { id = StepPitch, words = "Push to the pitch", icon = NoteIcons.CafeAce, target = 1, byHand = true },
                    new QuestStep { id = StepCoffees, words = "Sell a coffee", icon = "drink_coffee", target = CoffeesToSell,
                                    count = () => Counter(CountCartDrinks) },
                    new QuestStep { id = StepRepair, words = "Fix a broken thing", icon = NoteIcons.ItemPhone, target = 1,
                                    count = () => Counter(CountCartRepairs) },
                    // (The till never gets there: the scout fills it in one stroke, by hand. CartChapter.Morning.)
                    new QuestStep { id = StepDeposit, words = "Save the deposit", icon = NoteIcons.Door, target = Spine.Deposit, money = true,
                                    byHand = true, count = () => Spine.OnCart ? Till : 0 },
                    new QuestStep { id = StepHome, words = "Open your shop", icon = NoteIcons.CafeAce, target = 1, byHand = true },
                },
            },
            // CHAPTER 1, ACE'S: HQ's ladder (16 Nov 2026; the note at the top). Five stars for a second Ace's (TheGoal's own words since
            // 2 Nov), a rung each, counting the reputation towards it; then the lease.
            new Quest
            {
                id = SecondAces, kind = QuestKind.Main, chapter = Spine.Cafe, title = "A second Ace's", icon = NoteIcons.SecondCafe,
                prize = "Ace's " + Spine.NextCityName,
                steps = new[]
                {
                    Rung(1), Rung(2), Rung(3), Rung(4), Rung(5),
                    new QuestStep { id = StepLease, words = "Sign the lease", icon = NoteIcons.AppFranchise, target = Spine.Lease, money = true,
                                    byHand = true, count = () => Stars() >= ReputationRules.MaxStars ? Till : 0 },
                },
            },
            // CHAPTER 2, THE NEXT CITY: an arrival for now (SeattleStub).
            new Quest
            {
                id = NextCity, kind = QuestKind.Main, chapter = Spine.Cafe, title = "Ace's " + Spine.NextCityName, icon = NoteIcons.CafeSecond,
                prize = "", note = "To be continued.", offered = () => Done(SecondAces),
                steps = new[] { new QuestStep { id = StepArrive, words = "Open in " + Spine.NextCityName, icon = NoteIcons.CafeSecond, target = 1, byHand = true } },
            },
            // THE SIDE QUESTS: the café's people. Each reads the story's own record. 16 Nov 2026: the dust sheets first, from Day 1.
            // They lie where the café can still grow, and each folds away when a piece is placed on it (DustSheet; at closing, with
            // the Café tile), so what finishing gets is the true thing, more seats (the story page has the last owner's furniture
            // under them; in play nothing is, so the card promises nothing it doesn't give).
            new Quest
            {
                id = SideSheets, kind = QuestKind.Side, chapter = Spine.Cafe, title = "Under the sheets", icon = NoteIcons.FurnBistro, from = "",
                prize = "More seats",
                steps = new[] { new QuestStep { id = StepSheets, words = "Lift the dust sheets", icon = NoteIcons.FurnBistro, target = 1, count = SheetsLifted } },
            },
            new Quest
            {
                id = SideCamera, kind = QuestKind.Side, chapter = Spine.Cafe, title = "Grace's camera", icon = NoteIcons.ItemCamera, from = "Grace",
                offered = () => Grace() != null && (Grace().visits > 0 || Grace().graceCameraAttempted),
                steps = new[]
                {
                    new QuestStep { id = "side.grace.camera.fix", words = "Fix her camera", icon = NoteIcons.ItemCamera, target = 1,
                                    count = () => Grace() != null && Grace().graceCameraAttempted ? 1 : 0 },
                    new QuestStep { id = "side.grace.camera.photo", words = "See her photo", icon = NoteIcons.KindSaid, target = 1,
                                    count = () => Grace() != null && Grace().graceCameraReturned ? 1 : 0 },
                },
            },
            new Quest
            {
                // (His name is five words, one over a title's four: the title is what he asks for; his name is who gave it.)
                id = SideBins, kind = QuestKind.Side, chapter = Spine.Cafe, title = "The man's favours", icon = NoteIcons.Bins,
                from = "the man at the bins", offered = () => Night() != null && Night().MetHim,
                steps = new[]
                {
                    new QuestStep { id = "side.bins.gnome", words = "Bring him the gnome", icon = NoteIcons.Gnome, target = 1,
                                    count = () => Given(NightThings.GraceGnome) },
                    new QuestStep { id = "side.bins.cups", words = "Bring Grace's cups", icon = NoteIcons.Cups, target = 1,
                                    count = () => Given(NightThings.GraceCups) },
                    // 16 Nov 2026 (Night 3): his third favour, the cones from the road works.
                    new QuestStep { id = "side.bins.cones", words = "Bring him the cones", icon = NoteIcons.Cones, target = 1,
                                    count = () => Given(LodgerStory.Cones) },
                },
            },
            new Quest
            {
                id = SideThrift, kind = QuestKind.Side, chapter = Spine.Cafe, title = "A thrift find", icon = NoteIcons.Thrift, from = "",
                offered = () => OpenedAces() > 0 || Thrift() != null && Thrift().soldDay > 0,
                steps = new[]
                {
                    new QuestStep { id = "side.thrift.sell", words = "Fix and sell one", icon = NoteIcons.Thrift, target = 1,
                                    count = () => Thrift() != null && Thrift().soldDay > 0 ? 1 : 0 },
                },
            },
        };
        return list.ToArray();
    }

    // ---- what the steps read (each null-safe: a scene without the thing reads 0) ----

    // 16 Nov 2026: a rung of HQ's ladder: the star's own name (ReputationRules.NameOf), its threshold, and the café's reputation
    // towards it as it stands this minute (today's reviews counted in as they come: Overcooked's bar fills order by order, its stars
    // are given at the end). It lands when the star is earned, at closing (the ledger's rule), and stays done: a star stays earned,
    // though the reputation can dip under its threshold after.
    static QuestStep Rung(int star) => new QuestStep
    {
        id = StepStar(star), words = ReputationRules.NameOf(star), icon = NoteIcons.StatReputation,
        target = ReputationRules.StarThresholds[star - 1], count = () => RungCount(star), done = () => Stars() >= star,
    };

    static int RungCount(int star)
    {
        ReputationLedger rep = SaveManager.Instance != null ? SaveManager.Instance.Reputation : null;
        if (rep == null) return 0;
        return rep.StarsEarned >= star ? ReputationRules.StarThresholds[star - 1] : rep.ReputationNow;
    }

    static int Till => ShopEconomy.Instance != null ? ShopEconomy.Instance.Money : 0;

    static int Stars()
    {
        ReputationLedger rep = SaveManager.Instance != null ? SaveManager.Instance.Reputation : null;
        return rep != null ? Mathf.Clamp(rep.StarsEarned, 0, ReputationRules.MaxStars) : 0;
    }

    // The café has closed a day (its first evening, or any day after it).
    static int OpenedAces()
    {
        if (!Spine.InCafe) return 0;
        DayClock clock = DayClock.Instance;
        return clock != null && (clock.Day > 1 || clock.DayOver) ? 1 : 0;
    }

    // The dust sheets are all gone (1), or some still lie (0). A café with no sheets at all (a save from before them) reads done.
    static int SheetsLifted()
    {
        if (!Spine.InCafe) return 0;
        CafeLayout layout = CafeLayout.Instance;
        if (layout == null || layout.AppliedFrom == CafeLayout.Source.NotApplied) return 0;
        foreach (DustSheet sheet in layout.Sheets) if (sheet != null && sheet.Lying) return 0;
        return 1;
    }

    /// <summary>The dust sheets still lying and how many there are in all (the phone says "2 of 5 left"); 0, 0 without a layout.</summary>
    public static void Sheets(out int lying, out int total)
    {
        lying = total = 0;
        CafeLayout layout = CafeLayout.Instance;
        if (layout == null) return;
        foreach (DustSheet sheet in layout.Sheets)
        {
            if (sheet == null) continue;
            total++;
            if (sheet.Lying) lying++;
        }
    }

    static RegularMemoryData Grace() =>
        SaveManager.Instance != null ? SaveManager.Instance.MemoryForId(GraceCameraEpisode.ProfileId) : null;

    static NightLedger Night() => SaveManager.Instance != null ? SaveManager.Instance.Night : null;

    static int Given(string thing) => Night() != null && Night().HasGiven(thing) ? 1 : 0;

    static ThriftSaveData Thrift() =>
        SaveManager.Instance != null && SaveManager.Instance.Loaded != null ? SaveManager.Instance.Loaded.thrift : null;

    // ------------------------------------------------------------------ reading them

    public static Quest Find(string id)
    {
        foreach (Quest q in All) if (q.id == id) return q;
        return null;
    }

    public static QuestStep FindStep(string id, out Quest quest)
    {
        foreach (Quest q in All)
            foreach (QuestStep s in q.steps)
                if (s.id == id) { quest = q; return s; }
        quest = null;
        return null;
    }

    /// <summary>A quest is in play: its chapter is the one being played and it has been offered (or was finished here).</summary>
    public static bool Showing(Quest quest)
    {
        if (quest == null || quest.chapter != Spine.Chapter) return false;
        if (doneQuests.Contains(quest.id)) return true;
        return quest.offered == null || Safe(quest.offered);
    }

    /// <summary>The main quest to work on now: the chapter's first main quest in play that isn't finished; the last finished one
    /// when all are; null in a chapter with none.</summary>
    public static Quest Main
    {
        get
        {
            Quest last = null;
            foreach (Quest q in All)
            {
                if (q.kind != QuestKind.Main || !Showing(q)) continue;
                if (!Done(q)) return q;
                last = q;
            }
            return last;
        }
    }

    /// <summary>The quests in play, the main one first, then the sides in their order.</summary>
    public static List<Quest> InPlay()
    {
        var list = new List<Quest>();
        Quest main = Main;
        if (main != null) list.Add(main);
        foreach (Quest q in All) if (q.kind == QuestKind.Main && q != main && Showing(q)) list.Add(q);
        foreach (Quest q in All) if (q.kind == QuestKind.Side && Showing(q)) list.Add(q);
        return list;
    }

    /// <summary>A step's count now, 0 to its target (its target once done).</summary>
    public static int Count(QuestStep step)
    {
        if (step == null) return 0;
        if (doneSteps.Contains(step.id)) return step.target;
        int live = step.count != null ? Safe(step.count) : 0;
        return Mathf.Clamp(live, 0, Mathf.Max(0, step.target));
    }

    public static bool Done(QuestStep step) => step != null && doneSteps.Contains(step.id);

    public static bool Done(Quest quest) => quest != null && doneQuests.Contains(quest.id);

    /// <summary>A quest's or a step's id is done.</summary>
    public static bool Done(string id) => !string.IsNullOrEmpty(id) && (doneQuests.Contains(id) || doneSteps.Contains(id));

    /// <summary>The first step of a quest still to do; null when all are done.</summary>
    public static QuestStep Next(Quest quest)
    {
        if (quest == null) return null;
        foreach (QuestStep s in quest.steps) if (!doneSteps.Contains(s.id)) return s;
        return null;
    }

    /// <summary>How many of a quest's steps are done.</summary>
    public static int StepsDone(Quest quest)
    {
        int n = 0;
        if (quest != null) foreach (QuestStep s in quest.steps) if (doneSteps.Contains(s.id)) n++;
        return n;
    }

    /// <summary>A step's count as it is written: "2 / 3", "$45 / $150"; "" for a tick (a target of 1).</summary>
    public static string CountWords(QuestStep step)
    {
        if (step == null || step.target <= 1) return "";
        int n = Count(step);
        // (14 Nov 2026: "$38 / $4,000", as storyboard 1 draws it.)
        return step.money ? "$" + n.ToString("N0", System.Globalization.CultureInfo.InvariantCulture) + " / $" + step.target.ToString("N0", System.Globalization.CultureInfo.InvariantCulture)
                          : n + " / " + step.target;
    }

    /// <summary>16 Nov 2026: a step's target alone, as a step after the next one shows it on the phone: "200", "$1,500"; "" for a tick.</summary>
    public static string TargetWords(QuestStep step)
    {
        if (step == null || step.target <= 1) return "";
        return step.money ? "$" + step.target.ToString("N0", System.Globalization.CultureInfo.InvariantCulture)
                          : step.target.ToString(System.Globalization.CultureInfo.InvariantCulture);
    }

    /// <summary>A step's count as a share of its target, 0 to 1.</summary>
    public static float Share(QuestStep step) => step == null || step.target <= 0 ? 0f : Mathf.Clamp01(Count(step) / (float)step.target);

    // ------------------------------------------------------------------ counting and latching

    public static int Counter(string name) => !string.IsNullOrEmpty(name) && counters.TryGetValue(name, out int n) ? n : 0;

    /// <summary>One more of something only the quests count (a coffee sold on the cart).</summary>
    public static void Add(string name, int by = 1)
    {
        if (string.IsNullOrEmpty(name) || by == 0) return;
        counters[name] = Mathf.Max(0, Counter(name) + by);
    }

    /// <summary>A hand-over was paid for (DayClock.RecordServed): on the cart, the quests' own counts.</summary>
    public static void Served(bool wasRepair)
    {
        if (!Spine.OnCart) return;
        Add(wasRepair ? CountCartRepairs : CountCartDrinks);
    }

    /// <summary>A step is done for good, said by hand (the lease is signed). Its checkpoint comes with the next Tick.</summary>
    public static void Latch(string stepId)
    {
        QuestStep step = FindStep(stepId, out Quest quest);
        if (step == null || doneSteps.Contains(stepId)) return;
        Land(quest, step, settled);
        Finish(quest, settled);
    }

    /// <summary>How many mornings the cart took (the record, kept once the café opens).</summary>
    public static int CartMornings => cartMornings;

    /// <summary>
    /// Looks at every quest in play: a step whose count has reached its target lands (its checkpoint: StepDone), and a quest
    /// whose steps are all in is finished (QuestDone). The first call after a boot lands what is already true without a
    /// checkpoint. Cheap (a handful of reads); QuestHud calls it four times a second, the labs when they need it now.
    /// </summary>
    public static void Tick()
    {
        bool loud = settled;
        foreach (Quest quest in All)
        {
            if (!Showing(quest) || doneQuests.Contains(quest.id)) continue;
            foreach (QuestStep step in quest.steps)
            {
                if (step.byHand || doneSteps.Contains(step.id)) continue;
                bool reached = step.done != null ? SafeTrue(step.done) : step.count != null && Safe(step.count) >= step.target;
                if (reached) Land(quest, step, loud);
            }
            Finish(quest, loud);
        }
        settled = true;
    }

    /// <summary>The first Tick after a boot has run (labs).</summary>
    public static bool Settled => settled;

    static void Land(Quest quest, QuestStep step, bool loud)
    {
        if (!doneSteps.Add(step.id)) return;
        Debug.Log($"[Quests] {(loud ? "Checkpoint" : "Already true")}: \"{step.words}\" ({quest.title}; {StepsDone(quest)} of {quest.steps.Length} steps).");
        if (loud) StepDone?.Invoke(quest, step);
    }

    static void Finish(Quest quest, bool loud)
    {
        if (quest == null || doneQuests.Contains(quest.id)) return;
        foreach (QuestStep s in quest.steps) if (!doneSteps.Contains(s.id)) return;
        doneQuests.Add(quest.id);
        Debug.Log($"[Quests] {(loud ? "Quest done" : "Already done")}: \"{quest.title}\"" + (quest.prize.Length > 0 ? $" ({quest.prize})." : "."));
        if (loud) QuestDone?.Invoke(quest);
    }

    static bool SafeTrue(Func<bool> read)
    {
        try { return read(); }
        catch (Exception e) { Debug.LogWarning("[Quests] A step couldn't be read: " + e.Message); return false; }
    }

    static int Safe(Func<int> read)
    {
        try { return read(); }
        catch (Exception e) { Debug.LogWarning("[Quests] A step couldn't be read: " + e.Message); return 0; }
    }

    static bool Safe(Func<bool> read)
    {
        try { return read(); }
        catch (Exception e) { Debug.LogWarning("[Quests] A quest couldn't be read: " + e.Message); return false; }
    }

    // ------------------------------------------------------------------ the save

    /// <summary>The quests' record from a save (Spine.Restore). Null: nothing done, nothing counted.</summary>
    public static void Restore(QuestSaveData saved)
    {
        doneSteps.Clear();
        doneQuests.Clear();
        counters.Clear();
        cartMornings = 0;
        settled = false;
        if (saved == null) return;
        foreach (string id in saved.doneSteps ?? new string[0]) if (!string.IsNullOrEmpty(id)) doneSteps.Add(id);
        foreach (string id in saved.doneQuests ?? new string[0]) if (!string.IsNullOrEmpty(id)) doneQuests.Add(id);
        string[] names = saved.counterNames ?? new string[0];
        int[] values = saved.counterValues ?? new int[0];
        for (int i = 0; i < names.Length && i < values.Length; i++)
            if (!string.IsNullOrEmpty(names[i])) counters[names[i]] = Mathf.Max(0, values[i]);
        cartMornings = Mathf.Max(0, saved.cartMornings);
    }

    /// <summary>The quests' record for a checkpoint (Spine.Capture).</summary>
    public static QuestSaveData Snapshot()
    {
        var steps = new List<string>(doneSteps);
        var quests = new List<string>(doneQuests);
        steps.Sort(StringComparer.Ordinal);
        quests.Sort(StringComparer.Ordinal);
        var names = new List<string>(counters.Keys);
        names.Sort(StringComparer.Ordinal);
        var values = new int[names.Count];
        for (int i = 0; i < names.Count; i++) values[i] = counters[names[i]];
        return new QuestSaveData
        {
            doneSteps = steps.ToArray(), doneQuests = quests.ToArray(), counterNames = names.ToArray(), counterValues = values,
            cartMornings = cartMornings,
        };
    }
}
