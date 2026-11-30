using System;
using UnityEngine;

// ---------------------------------------------------------------------------
// THE SPINE: THE CART, THE CAFÉ, THE NEXT CITY (10 Nov 2026)
//
// His words (10 Nov, after playing a day of Round 6): "the next session now must be in making all these parts fit now together,
// that being, creating a beginning level where we just start off on a cart, handle a few people, make some money, then
// franchise. I also really feel like the best way to do that is through the quest system, the whole checkpoint or the building
// up to whatever you're currently working on. The quest while being on cart is to get the cafe, when in cafe, the whole actual
// premise is franchising, while also sneaking and exploring the different cities your cafe franchises in." And on 6 Nov (M34):
// "day one shouldn't start in a cafe. Day one should start on a cart, and then we progress on the cart to a cafe ... if we start
// day one, day two, day 3 on a cart and show how to start the game, the player won't feel confused when the cafe comes ... right
// now it's in San Francisco. The next one will be Seattle ... 5 locations total. So like 5 chapters."
//
// So the game is CHAPTERS, and each chapter has one main quest (Quests):
//   0  THE CART    across the street from the shop Ace wants, at the foot of its zebra crossing: his barrow, with the café's
//                  own till, repair mat and coffee slot seated on it (CartChapter). "Get the keys". ONE MORNING, played once
//                  (14 Nov 2026, storyboard 1; his words on the first cut: "the idea was to start of on a cart, not a counter
//                  thats right infront of the cafe"): push it to its pitch, sell a coffee, fix a broken thing, and a deposit
//                  the till can't reach, until HQ's scout pays it. No night, no stars, no recap, no fail state; nothing is
//                  saved until the keys.
//   1  ACE'S       San Francisco, the café as it has always played (Day 1 is still Day 1: his guided opening, Grace's camera).
//                  "A second Ace's": open, lift the dust sheets, five stars, the lease. Its people give the side quests.
//   2  THE NEXT CITY  Seattle (the HUD's placeholder next city since 26 Oct): an arrival card for now (SeattleStub).
//
// WHAT A CHAPTER CHANGES, AND HOW LITTLE. The save says which chapter it is in (SaveData.chapter, additive: every save from
// before reads 1, the café it was played in, and so does every lab's). Only a NEW GAME (no save file) starts on the cart; a lab
// session never does unless its menu asks (LabCartKey). The day counts from 1 again in each chapter: the cart's morning is
// Day 1 (Monday) to everything that counts days, and the café's Day 1 is the Day 1 it always was. A chapter changes by
// RELOADING THE SCENE, as the start screen's Continue does (TitleScreen: "Leaving: the scene reloads and the day boots as it
// always has"), so nothing the cart moved can leak into the café: the café after the cart is a new game's café (SaveData's own
// defaults) with the cart's money and the quests' record.
//
// MONEY HAS NO FAIL STATE HERE (my take, told to him on 10 Nov; his to overrule): the deposit and the lease are goal bars the
// player fills at their own pace, never a bill that can be missed.
// ---------------------------------------------------------------------------
public static class Spine
{
    public const int Cart = 0, Cafe = 1, NextCity = 2;

    /// <summary>The cart's goal: the deposit that gets the shop's keys. OUT OF REACH ON PURPOSE (14 Nov 2026, storyboard 1,
    /// frame 6: "the deposit bar at $38 of $4,000"): the cart's one morning takes about $130 with no tips (four coffees at $3,
    /// the phone at $45, the pocket watch at $75) and about $250 with quick hands and full tips, so the bar shows a few
    /// hundredths until HQ's scout fills it in one stroke (CartChapter: Quests.Latch). Nothing is taken from the till for it:
    /// what the cart made goes into the café with Ace. (The first cut's was $150, saved over three mornings.)
    /// PLACEHOLDER NUMBER (his to tune).</summary>
    public const int Deposit = 4000;

    /// <summary>The café's last step: the second café's lease, paid from the till once the five stars are in. PLACEHOLDER NUMBER
    /// (his to tune). 29 Nov 2026: $8,000, twice the deposit HQ paid. It was $1,500, measured that night as 2.5 days of average
    /// takings: the till held the game's last price by Day 3 or 4, before the tutorial's days were over, so money had no long
    /// goal (the ledger's hole "the $4,000 deposit against the $1,500 lease"). Everything else a player can buy is $5,860 (the
    /// room $940, the looks $245, the upgrades' fourteen levels $4,675); a day takes about $600 (steady hands) to $930 (good
    /// hands). With the lease at $8,000 the whole is earned by about Day 16 (good) to Day 24 (steady), inside the climb to five
    /// stars (Day 22 to 45) instead of before it. One line to put back.</summary>
    public const int Lease = 8000;

    /// <summary>The next city's name (the HUD's placeholder since 26 Oct: "Seattle stays the placeholder next city").</summary>
    public const string NextCityName = "Seattle";

    /// <summary>A lab's menu sets this (PlayerPrefs, 1) before it presses Play: this lab session's new game starts on the cart.
    /// Read once as the session begins, then forgotten, so no other lab ever lands there.</summary>
    public const string LabCartKey = "FixitFidget.Spine.LabCart";

    /// <summary>The chapter being played (the save's, from the moment the save is read).</summary>
    public static int Chapter { get; private set; } = Cafe;
    public static bool OnCart => Chapter == Cart;
    public static bool InCafe => Chapter == Cafe;

    /// <summary>How many times the chapter changed by a reload in this Play session (labs).</summary>
    public static int ChapterChanges { get; private set; }

    static bool labCart;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        Chapter = Cafe;
        ChapterChanges = 0;
        labCart = false;
#if UNITY_EDITOR
        if (PlayerPrefs.GetInt(LabCartKey, 0) == 1)
        {
            labCart = true;
            PlayerPrefs.DeleteKey(LabCartKey);
            PlayerPrefs.Save();
        }
#endif
    }

    /// <summary>A new game (no save file) starts on the cart: always in the real game; in a lab session only when its menu asked.</summary>
    public static bool NewGamesStartOnTheCart => !CafeLab.Active || labCart;

    /// <summary>
    /// The save is read (SaveManager.Awake, before any Start): the chapter and the quests' record come from it. A new game is
    /// put on the cart here, so everything that boots from the save boots the cart.
    /// </summary>
    public static void Restore(SaveData data, bool hasSave)
    {
        if (data == null) { Chapter = Cafe; Quests.Restore(null); return; }
        if (!hasSave && NewGamesStartOnTheCart) data.chapter = Cart;
        Chapter = data.chapter < Cart || data.chapter > NextCity ? Cafe : data.chapter;
        Quests.Restore(data.quests);
    }

    /// <summary>The chapter and the quests' record into a checkpoint (SaveManager.CaptureState).</summary>
    public static void Capture(SaveData data)
    {
        if (data == null) return;
        data.chapter = Chapter;
        data.quests = Quests.Snapshot();
    }

    /// <summary>
    /// The game's first repair, the one the bench teaches (its first-repair card and its "what's left" flash: ItemInspector,
    /// BenchCards): nothing handed back yet today, and none on the cart (CartTaught); on the cart, then, its first repair; in the
    /// café, Day 1's, as it always was for a game that started there. 16 Nov 2026 (the ledger's hole 9): a game that fixed a
    /// thing on the cart had its first repair there, ten minutes before the keys, so the café's Day 1 doesn't teach it again.
    /// </summary>
    public static bool FirstRepair(DayClock clock)
    {
        if (clock == null || clock.Repairs != 0) return false;
        if (CartTaught(CartLesson.TheFirstRepair)) return false;
        return OnCart || clock.Day == 1;
    }

    // ------------------------------------------------------------------ what the cart taught (16 Nov 2026)

    /// <summary>The cart's lessons that the café's Day 1 would otherwise give a second time (the ledger's hole 9).</summary>
    public enum CartLesson
    {
        /// <summary>Where to stand to serve: Ace's place behind the till, the cart's one floor marker (FloorMarker).</summary>
        TheTill,
        /// <summary>The first repair: the cloth and the brush, with the bench's first-repair card, its "what's left" flash and the
        /// zoom's words (FirstRepair, BenchCards).</summary>
        TheFirstRepair,
    }

    /// <summary>
    /// 16 Nov 2026 (the ledger's hole 9, the lead's call: "what the cart taught counts as taught"; his wish of 14 Nov, a tutorial
    /// "that doesn't feel like one"): this game did <paramref name="lesson"/> on the cart. Read from the quests' record, which is
    /// the save's (it rides in every checkpoint, the keys carry it into the café's first one, TheCafeAfterTheCart, and SaveManager
    /// restores it before any Start), never from this Play session's memory: a game continued another day knows it as well.
    /// The one fact for each is the quests' own hand-over counters, which count on the cart and nowhere else (Quests.Served):
    /// the till was taught by anyone served across the barrow (a coffee sold or a thing handed back, each from Ace's place behind
    /// it), the first repair by a thing fixed and handed back (the cart's own end of that lesson). Not the cart's steps: at the
    /// door every step nobody did closes with the quest (CartChapter.TowardTheDoor), so "Sell a coffee" done says nothing about
    /// a coffee. A game that never saw the cart (an older save, a lab that starts at the café, a new game with
    /// NewGamesStartOnTheCart off) has no such count, so nothing was taught there and the café's Day 1 teaches it all, as ever.
    /// </summary>
    public static bool CartTaught(CartLesson lesson) => lesson switch
    {
        CartLesson.TheTill => Quests.Counter(Quests.CountCartDrinks) + Quests.Counter(Quests.CountCartRepairs) > 0,
        CartLesson.TheFirstRepair => Quests.Counter(Quests.CountCartRepairs) > 0,
        _ => false,
    };

    // ------------------------------------------------------------------ the keys (the cart's end)

    /// <summary>The cart's quest is done (14 Nov 2026: its last step is his own door, at dusk; no recap, no closing).</summary>
    public static bool KeysReady => OnCart && Quests.Done(Quests.CartKeys) && DayClock.Instance != null;

    /// <summary>What a recap's button would say on the cart (the first cut's evenings; a cart's one morning has no recap now:
    /// the keys are his at his own door, CartChapter.TowardTheDoor).</summary>
    public const string KeysLabel = "Get the keys", CartTomorrowLabel = "Pack up for today";

    /// <summary>
    /// The café's first checkpoint after the cart: a new game's café (SaveData's own defaults: Day 1, its stock, nobody met,
    /// nothing bought, the half-finished room the cart's save already holds), with the cart's money (all of it: HQ pays the
    /// deposit) and the quests' record. Pure (the Spine rules check it).
    /// </summary>
    public static SaveData TheCafeAfterTheCart(SaveData cart)
    {
        var next = new SaveData();
        next.chapter = Cafe;
        next.day = 1;
        next.dayCompleted = false;
        next.recap = null;
        if (cart == null) return next;
        next.money = Math.Max(0, cart.money);   // 14 Nov 2026: HQ pays the deposit; what the cart took comes with Ace, all of it
        if (cart.cafe != null && cart.cafe.format > 0) next.cafe = cart.cafe;
        next.quests = cart.quests ?? new QuestSaveData();
        next.quests.cartMornings = Math.Max(next.quests.cartMornings, cart.day);
        return next;
    }

    /// <summary>
    /// At the shop's door, the cart's quest done (CartChapter.TowardTheDoor): the café's first checkpoint is written, and after
    /// the chapter's card the scene reloads into the café's Day 1. False, with the error kept (SaveManager.LastSaveError), when
    /// the checkpoint couldn't be written.
    /// </summary>
    public static bool TakeTheKeys()
    {
        if (!KeysReady || SaveManager.Instance == null) return false;
        if (!SaveManager.Instance.TrySaveTheCafeAfterTheCart()) return false;
        Debug.Log($"[Spine] The keys: HQ has paid the deposit (${Deposit}); the café's Day 1 opens after the reload.");
        ChapterChanges++;
        CartChapter.KeysCard();   // the dusk street stands behind its curtain; the reload cuts from it
        return true;
    }

    /// <summary>The scene reloads into the chapter the save now holds (the cart's keys; later, a new city).</summary>
    public static void ReloadIntoTheChapter() => TitleScreen.ReloadForChapter();

    // ------------------------------------------------------------------ the lease (the café's end)

    /// <summary>The five stars are in and the till holds the lease: the phone's Quests page offers "Sign the lease".</summary>
    public static bool LeaseReady
    {
        get
        {
            if (!InCafe || Quests.Done(Quests.StepLease)) return false;
            ReputationLedger rep = SaveManager.Instance != null ? SaveManager.Instance.Reputation : null;
            return rep != null && rep.StarsEarned >= ReputationRules.MaxStars
                   && ShopEconomy.Instance != null && ShopEconomy.Instance.Money >= Lease;
        }
    }

    /// <summary>Signs the second café's lease (the phone's Quests page, at closing): the till pays it, the step is done for
    /// good, and it is saved at once, as anything bought at closing is. False when it isn't ready.</summary>
    public static bool SignTheLease()
    {
        if (!LeaseReady) return false;
        ShopEconomy.Instance.AddMoney(-Lease);
        Quests.Latch(Quests.StepLease);
        Debug.Log($"[Spine] The lease is signed (${Lease}): a second Ace's, in {NextCityName}.");
        if (SaveManager.Instance != null && DayClock.Instance != null && DayClock.Instance.DayOver) SaveManager.Instance.TrySaveRecap();
        return true;
    }
}
