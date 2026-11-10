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
//   0  THE CART    outside the shop Ace wants, on its pavement: a counter, the intake tray, the repair mat and the coffee machine,
//                  the café's own, in five metres (CartChapter). "Get the keys": sell coffees, fix a first thing, save the deposit.
//                  Short mornings, no night, no stars, no fail state: the cart stays out until the deposit is saved.
//   1  ACE'S       San Francisco, the café as it has always played (Day 1 is still Day 1: his guided opening, Grace's camera).
//                  "A second Ace's": open, lift the dust sheets, five stars, the lease. Its people give the side quests.
//   2  THE NEXT CITY  Seattle (the HUD's placeholder next city since 26 Oct): an arrival card for now (SeattleStub).
//
// WHAT A CHAPTER CHANGES, AND HOW LITTLE. The save says which chapter it is in (SaveData.chapter, additive: every save from
// before reads 1, the café it was played in, and so does every lab's). Only a NEW GAME (no save file) starts on the cart; a lab
// session never does unless its menu asks (LabCartKey). The day counts from 1 again in each chapter: the cart's mornings are
// Days 1, 2, 3 (Monday to Wednesday) to everything that counts days, and the café's Day 1 is the Day 1 it always was. A chapter
// changes by RELOADING THE SCENE, as the start screen's Continue does (TitleScreen: "Leaving: the scene reloads and the day
// boots as it always has"), so nothing the cart moved can leak into the café: the café after the cart is a new game's café
// (SaveData's own defaults) with what's left of the cart's money and the quests' record.
//
// MONEY HAS NO FAIL STATE HERE (my take, told to him on 10 Nov; his to overrule): the deposit and the lease are goal bars the
// player fills at their own pace, never a bill that can be missed.
// ---------------------------------------------------------------------------
public static class Spine
{
    public const int Cart = 0, Cafe = 1, NextCity = 2;

    /// <summary>The cart's goal: the deposit that gets the shop's keys. THREE MORNINGS' TAKINGS, for nearly everyone (his 6 Nov
    /// words: "day one, day two, day 3 on a cart"). Measured on his Mac by the spine's lab (10 Nov): with no tips at all,
    /// Monday's three coffees are $9, Tuesday's phone to clean ($45) and three coffees $54, Wednesday's phone and pocket watch
    /// ($45 and $75) among its coffees $135: $198. With quick hands and full tips the same three mornings made about $360
    /// ($15, $94 to $105, $250). So $150 is out of reach on Tuesday (at most about $120 by its evening) and in on Wednesday
    /// even for slow hands and a clumsy repair; at $200 a newcomer with thin tips needed a fourth morning with nothing new in
    /// it. What is over goes to the café with Ace ($50 to $200). PLACEHOLDER NUMBER (his to tune).</summary>
    public const int Deposit = 150;

    /// <summary>The café's last step: the second café's lease, paid from the till once the five stars are in. PLACEHOLDER NUMBER
    /// (the café's economy by five stars hasn't been measured yet).</summary>
    public const int Lease = 1500;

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
    /// The first repair of a chapter's teaching (the bench's first-repair card and its "what's left" flash: ItemInspector,
    /// BenchCards): in the café, Day 1 with nothing handed back yet, as it always was; on the cart, the first repair the cart
    /// has ever had (its second morning's, usually), and never again there.
    /// </summary>
    public static bool FirstRepair(DayClock clock)
    {
        if (clock == null || clock.Repairs != 0) return false;
        return OnCart ? Quests.Counter(Quests.CountCartRepairs) == 0 : clock.Day == 1;
    }

    // ------------------------------------------------------------------ the keys (the cart's end)

    /// <summary>The cart's quest is done and the day is closed: the recap's button reads "Get the keys".</summary>
    public static bool KeysReady =>
        OnCart && Quests.Done(Quests.CartKeys) && DayClock.Instance != null && DayClock.Instance.DayOver;

    /// <summary>What the recap's button says on the cart: the keys once the deposit is saved, else tomorrow's morning.</summary>
    public const string KeysLabel = "Get the keys", CartTomorrowLabel = "Pack up for today";

    /// <summary>
    /// The café's first checkpoint after the cart: a new game's café (SaveData's own defaults: Day 1, its stock, nobody met,
    /// nothing bought, the half-finished room the cart's save already holds), with what the deposit leaves of the cart's
    /// money and the quests' record. Pure (the Spine rules check it).
    /// </summary>
    public static SaveData TheCafeAfterTheCart(SaveData cart)
    {
        var next = new SaveData();
        next.chapter = Cafe;
        next.day = 1;
        next.dayCompleted = false;
        next.recap = null;
        if (cart == null) return next;
        next.money = Math.Max(0, cart.money - Deposit);
        if (cart.cafe != null && cart.cafe.format > 0) next.cafe = cart.cafe;
        next.quests = cart.quests ?? new QuestSaveData();
        next.quests.cartMornings = Math.Max(next.quests.cartMornings, cart.day);
        return next;
    }

    /// <summary>
    /// The recap's button on the cart with the deposit saved: the café's first checkpoint is written, and the scene reloads
    /// into the café's Day 1. False, with the recap still up and its error said, when the checkpoint couldn't be written.
    /// </summary>
    public static bool TakeTheKeys()
    {
        if (!KeysReady || SaveManager.Instance == null) return false;
        if (!SaveManager.Instance.TrySaveTheCafeAfterTheCart()) return false;
        Debug.Log($"[Spine] The keys: the cart's deposit (${Deposit}) is paid; the café's Day 1 opens after the reload.");
        ChapterChanges++;
        CartChapter.KeysCard();   // the world holds still under it (the recap's); the reload sets it going again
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
