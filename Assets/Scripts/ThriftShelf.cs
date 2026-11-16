using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

// ---------------------------------------------------------------------------
// THE THRIFT SHELF BY THE BENCH: YOUR SIDE PROJECT (24 Oct 2026; Designer P's spec §2.2, §5.2 and §6.3, approved by him with
// his answers of 24 Oct)
//
// His answers: p1 "a cleaning job, so Day 1 brings no new tool"; p2 "one at a time: bought at closing, fixed the next day, sold
// at closing"; p6, a customer reaching the counter while Ace is on it: "the close-up closes by itself".
//
// What the player does (§2.2): the shelf at the bench's end holds today's find (Day 1: a thrift pocket watch with grime on its
// glass, free). E on the shelf ("Work on your thrift watch") flies it onto the bench's own corner (ItemSlotArea's side slot,
// outside the customers' count) and opens the close-up; the bench's card, glow and controls are the usual ones. Stepping back
// leaves it on its corner with its pieces in its own cups (BenchStage keeps each job's apart). Fixed ("Fixed. It sells
// tonight." on the card), it goes back on the shelf with a tick over it. At closing it sells by itself (SaveManager's closing
// checkpoint calls SettleAtClosing before it reads the till): Perfect for its price, Good for 80 % of it; untouched, barely
// touched or in pieces, it waits for tomorrow as it is. The recap's Shop then offers tomorrow's find (TomorrowsOffer): the
// next day's authored one (DayDefinition.thriftFind, thriftBuy), or past the authored days one of the jobs taught, never the
// same two nights running.
//
// How it never blocks a customer (§2.2): its own corner, so a customer's device always has the bench's main place; when someone
// reaches the counter, the close-up closes itself once any hold in progress has finished (GiveWay); it is never on the Now line
// while anyone needs Ace (Downtime), and it has no patience and no review. A customer's job never closes by itself.
//
// It is offered (Offered, for the Now line and Downtime) once the day's teaching has begun: on Day 1 once Grace's visit is over,
// on other days once the day's first customer has been heard, so it never competes with the first card. 26 Oct 2026 (Days and
// first table): once begun (Begun: on its corner or in the close-up), the Now line offers it before a dirty table.
//
// The save (SaveData.thrift): which find is on the shelf, for which day, and whether it was fixed; never its screws. An older
// save (or a lab's) has none, and gets the day's own authored find. Placed by Fixit Fidget > Days > Props 1 (the shelf, its
// find spot and the bench's side slot); nothing in the scene changes while playing.
//
// 1 NOV 2026 (his playtest, N170: "I can't work on it. Alright, that's a bug. Won't let me work."): Grace stood at the counter
// while the bench kept offering "Work on your thrift phone"; each press opened the close-up for one frame and GiveWay shut it,
// with no word why (the verifier counted six openings in the log). Nothing that offered or opened the find looked at the
// counter. Now, while someone waits at the counter to be heard (CustomerWaiting), the find isn't offered as if it were
// available: the shelf and the find on its corner say why instead ("Grace is waiting at the counter", a reason, not a button:
// PromptIsReason), the press does nothing, and PlayerInteractor.WorkOn refuses to open it (so it never opens and shuts). When
// the close-up does give way mid-work, Ace says so for a moment ("Grace is at the counter. The thrift phone can wait.").
//
// 2 NOV 2026 (Round 2; the plan's Theme 5, his decision page of 1 Nov). His N103 (24:46): "it doesn't do a good job of
// explaining why we're doing certain things ... Like now there's just a check mark on there. I wonder what the check mark's
// for. Let's just grab it. Okay, I have no idea." The one line that said it, the bench card's "Fixed. It sells tonight.", was up
// for under a second before the close-up shut (clip r2440 k0105). So the tick over the fixed find has its word beside it for as
// long as the tick is up: "Sells tonight · $55". The figure is exactly what it sells for at closing (a finished find is Perfect,
// JobBase.IsFinished being a quality of 1, and Settle sells a Perfect find for all of its price), so no "about" (the plan's
// sketch had "~$55"). Projected, as the tick is (objects are objects, information is projected: the HUD carries numbers): a
// small ink plate in the Now line's family, 24 px bold, beside the tick on the screen (its left if the right has no room), on a
// canvas of its own just under the tick's (Juice, 75). It shows and hides with the tick (Juice.MarkShowing: away while Ace is
// in a close-up, talking or paused) and is placed in the same pass the tick is (Canvas.willRenderCanvases), so it never trails it.
// Fix round 3 (2 Nov 2026): and only while the tick is on the screen, so it never comes on alone at an edge (PlaceSells).
//
// 7 NOV 2026 (Round 3; his playtest of 6 Nov, his pick "Yes, fix all fourteen").
//   * Fix 3.9, THE TICK THAT SAYS NOTHING (M17: "whenever I'm done with the thrifted item, it just leaves a checkmark, like
//     random... What do I do?"). "Sells tonight · $55" said what would happen, not the answer to his question, that nothing is
//     needed. Now the tick's word is "Done · sells at closing · $55" (SellsWords): done, what happens, for how much. The find
//     itself has a paper price tag while it waits on its shelf, "$55 · tonight" (the price over "tonight" on the card), the way a
//     thrift shop prices a thing: a folded card standing at the watch's front (a string tag at a watch's size could never read:
//     see TagSize). Its words show only while they are 22 px to the em or more at 1080p (the HUD's floor), so from above and from
//     the bench's stand point (1.4 m) it is a plain card, and walking up to the crate (within about 0.8 m) it reads. And E on the
//     fixed find answers too: its line is the tick's word (information, not a button: PromptIsReason), and the press has Ace say
//     it ("Done. It sells at closing for $55."). Before, E there did nothing and showed nothing.
//     NOTE (measured from Props 1's boards, not changed): the find rests on the crate's floor under its middle shelf (y 0.17,
//     z -0.095..0.105) behind its 0.30 m back board, so the overhead view, which looks north at the crate's back, never sees the
//     watch or its tag: from above the tick and its word are the find. A find spot on the middle shelf would show both (his call).
//   * Fix 3.12, THE FIND OFFERED WHILE A REPAIR WAITS (M15: "I accidentally grabbed the thrifted item and instead of actually
//     cleaning the prop[er] item, which I should not have been done."). His log has the watch's close-up running start to finish
//     while Deshawn's accepted phone waited: E offered the find whenever nobody stood at the counter, while the Now line hid it
//     whenever anybody needed Ace. Now the find waits for whoever the Now line waits for (CustomerWaiting is Downtime.WaitingFor:
//     the counter first, else whoever was taken on earliest and still needs Ace), and says who: "Deshawn's phone first" (or
//     "Grace is waiting at the counter", as before). E does nothing then, and the shelf (and the find on its corner) never outrank
//     a thing that can be done: their priority drops below the bench's while they only give a reason, so the customer's device on
//     the mat keeps E from the bench's stand point. The close-up still gives way only to someone at the counter (his p6).
// ---------------------------------------------------------------------------
[DisallowMultipleComponent]
public sealed class ThriftShelf : Interactable
{
    public static ThriftShelf Instance { get; private set; }

    [Tooltip("Where the find rests on the shelf. Empty: a child named \"Find spot\", else the shelf itself.")]
    [SerializeField] private Transform findSpot;
    [Tooltip("The bench's slots, with the side slot (the find's corner). Empty: the ItemSlotArea in the scene that has one.")]
    [SerializeField] private ItemSlotArea bench;

    /// <summary>How long the find's flight to the bench's corner (and back to the shelf) takes, seconds.</summary>
    public const float FlySeconds = .3f;
    /// <summary>The longest the close-up waits for a hold in progress before it closes itself for a customer (§2.2: "at most about 1 s").</summary>
    public const float GiveWayAtMost = 1.2f;
    /// <summary>A find sells at closing at this grade or better (Good: 80 % of its price); less waits for tomorrow.</summary>
    public const JobGrade SellsFrom = JobGrade.Good;
    /// <summary>The find's tape on the bench card: a thrift-shop tan (it has no customer, so no customer's colour).</summary>
    public static readonly Color Tape = new Color(.74f, .55f, .33f);

    /// <summary>
    /// The jobs taught, for the finds past the authored days (§5.2's "Later" row): the device's name, its fault's label, the
    /// buy and the sale. One a night, never the same two nights running. The circuit's sale is P's rule on the prefab's real
    /// payout ($45: $56 at Perfect, so $32), not his guess.
    /// </summary>
    public static readonly (string device, string label, int buy, int sale)[] Rotation =
    {
        ("Phone", "Gunked Up, Won't Charge", 10, 30),
        ("Pocket Watch", "Debris Inside, Won't Tell Time", 20, 55),
        ("Phone", "Cracked Screen", 25, 75),
        ("Phone", "Frozen Boot Sequence - Reconnect Signal", 10, 32),
        ("Pocket Watch", "Seized Movement", 35, 110),
    };

    /// <summary>Tomorrow's find in the Shop: what it is, its device and fault, what it costs and sells for, and whether it's bought.</summary>
    public sealed class Offer
    {
        public GameObject prefab;
        public int fault, buy, sale;
        public string thing = "", words = "";
        public bool bought;
    }

    private ThriftSaveData record = new ThriftSaveData();
    private JobBase find;
    private SideProject marker;
    private int day = -1, settledDay = -1;
    private bool heardToday, finishedToday, flying, restored;
    private float heardCheckAt, giveWaySince = -1f;
    private int tickBadge;
    private Vector3 tickPoint;   // 2 Nov 2026: where the tick stands (its foot), for its word beside it

    // ---- 2 Nov 2026 (Round 2, N103): the tick's word, "Sells tonight · $55" (see the header) ----
    /// <summary>The word's size (the HUD's 22 px floor and up), its plate's height and padding, and its gap from the tick (reference pixels).</summary>
    public const float SellsSize = 24f, SellsHeight = 38f, SellsPadX = 12f, SellsGap = 8f;
    /// <summary>Its canvas: just under the tick's (Juice, 75), over the HUD's corners (2) and the pins (30).</summary>
    public const int SellsSortingOrder = 74;
    private Canvas sellsCanvas;
    private RectTransform sellsPlate;
    private TextMeshProUGUI sellsText;
    private bool sellsShowing;
    private int sellsFor = int.MinValue;
    private Camera sellsCam;

    // ---- 7 Nov 2026 (Round 3, fix 3.9): the fixed find's paper price tag (see the header) ----
    // Why this size: a standing eye (1.65 m) is never nearer than about 0.68 m to a thing on the crate's floor (the bench's edge
    // stops Ace), and at 65° of view a 1080p screen gives 848 px a metre at one metre, so words 22 px to the em there need an em of
    // about 1.8 cm, 2.2 with the card's slant. A string tag at a watch's size (1 cm words) would be under the floor from anywhere he
    // can stand, so this is a folded price card, the kind a thrift shop stands by a thing: its face leans back 45° so it looks up
    // at him, and a leg holds it.
    /// <summary>The card's face, metres (across, and up the face), and how far the face leans back from upright, degrees.</summary>
    public static readonly Vector2 TagSize = new Vector2(.100f, .070f);
    public const float TagLean = 45f;
    /// <summary>"tonight"'s em on the card, metres ("$55" is 1.3 of it), and the em on a 1080p screen from which the words show.</summary>
    public const float TagEm = .022f, TagWordsFromPx = 22f;
    /// <summary>A manila card (#EBDEC2): the ink (UiSkin.Ink) reads about 13:1 on it, unlit, in any light.</summary>
    public static readonly Color TagPaperColour = new Color(.92f, .87f, .76f);
    private Transform tagRoot;
    private TextMeshPro tagWords;
    private Material tagPaper;
    private bool ownPaper, tagWordsShowing;
    private int tagFor = int.MinValue;
    private float tagEmPx;

    /// <summary>The paper price tag is on the fixed find (it waits on its shelf): 7 Nov 2026, fix 3.9.</summary>
    public bool PriceTagShowing => tagRoot != null && tagRoot.gameObject.activeSelf;
    /// <summary>The tag's words as the card carries them (TagText), or "" without a tag.</summary>
    public string PriceTagText => PriceTagShowing && tagWords != null ? tagWords.text : "";
    /// <summary>The tag's words are drawn now (only while they'd be at least 22 px to the em at 1080p).</summary>
    public bool PriceTagWordsShowing => PriceTagShowing && tagWordsShowing;
    /// <summary>The tag's em on a 1080p screen from the camera on screen this frame, px (0 without a tag or a camera).</summary>
    public float PriceTagEmPx => PriceTagShowing ? tagEmPx : 0f;
    /// <summary>The middle of the tag's words in the world (for a lab to look at), or the shelf without a tag.</summary>
    public Vector3 PriceTagPoint => tagWords != null ? tagWords.transform.position : transform.position;
    /// <summary>How many times today E on the fixed find had Ace say it's done (fix 3.9).</summary>
    public int DoneSaidToday { get; private set; }

    // ---- 8 Nov 2026 (Round 6, A): the find's lamp, moved here from Round 5's WaitingMarks (deleted with the quiet rings) ----
    // His verdict of 7 Nov took every mark out ("we literally are doing a highlighted circle on everything"); the lamp stays because
    // it is a thing in the world, not a mark (Round 5, T: "a thrift shop's display lamp: objects are objects"). The same look, the
    // same rule: a small warm point light just over the find in its cubby while it waits on its shelf by day, on offer or fixed and
    // waiting to sell at closing; off on the bench's corner, in the close-up, at night, once the day is over and once it has sold.
    /// <summary>The lamp: warm, small, no shadows (inside the crate's cubby: it lights the find and the cubby, not the bench).</summary>
    public static readonly Color LampColour = new Color(1f, .83f, .58f);
    public const float LampRange = .45f, LampIntensity = 1.6f, LampAbove = .07f;
    /// <summary>For a lab's photo: true keeps the lamp off (one frame, to see what it lights). Never set by the game.</summary>
    public static bool LabLampOff;
    private Light lamp;

    /// <summary>The find's lamp is lit in its cubby now, and where it is (the labs).</summary>
    public static bool FindLit => Instance != null && Instance.lamp != null && Instance.lamp.enabled && Instance.lamp.gameObject.activeInHierarchy;
    public static Vector3 FindLightPoint => FindLit ? Instance.lamp.transform.position : Vector3.zero;

    /// <summary>
    /// "Done · sells at closing · $55": a fixed find's word by its tick, or its line under E (7 Nov 2026, fix 3.9: it answers "What
    /// do I do?"; it was "Sells tonight · $55" from 2 Nov, N103). Never both at once (16 Nov 2026, hole B5): while E's line says
    /// it, the tick's word steps aside (PromptLineSays).
    /// </summary>
    public static string SellsWords(int sale) => "Done · sells at closing · $" + Mathf.Max(0, sale);

    /// <summary>What Ace says when E is pressed on the fixed find (7 Nov 2026, fix 3.9): the tick's word, as he'd say it.</summary>
    public static string DoneWords(int sale) => $"Done. It sells at closing for ${Mathf.Max(0, sale)}.";

    /// <summary>The fixed find's paper price tag, as one line (7 Nov 2026, fix 3.9): "$55 · tonight".</summary>
    public static string TagWords(int sale) => $"${Mathf.Max(0, sale)} · tonight";

    /// <summary>The tag's words as the card carries them: the price big over "tonight" (TagWords on two lines).</summary>
    public static string TagText(int sale) => $"<size=130%>${Mathf.Max(0, sale)}</size>\ntonight";
    /// <summary>What the find on the shelf sells for at closing once fixed: all of its price (a finished find is Perfect).</summary>
    public int SaleTonight => Mathf.RoundToInt(record.sale * SideProject.SaleShare(JobGrade.Perfect));
    /// <summary>The tick's word as it reads on the screen now, or "" while it isn't up.</summary>
    public string SellsLabel => sellsShowing && sellsText != null ? sellsText.text : "";
    public bool SellsShowing => sellsShowing;
    /// <summary>The word's plate on the screen (pixels from the bottom left), or empty while it isn't up.</summary>
    public Rect SellsOnScreen => sellsShowing ? HudCorners.ScreenRectOf(sellsPlate) : Rect.zero;
    /// <summary>The tick's badge (Juice.Mark), 0 while there's none, and where it stands (its foot).</summary>
    public int TickBadge => tickBadge;
    public Vector3 TickPoint => tickPoint;

    /// <summary>The find today (on the shelf, on the bench's corner or in the close-up), or null.</summary>
    public JobBase Find => find;
    /// <summary>What Ace calls the find ("watch"), or "".</summary>
    public string Thing => marker != null ? marker.thing : "";
    /// <summary>The find sits on the bench's corner (its side slot).</summary>
    public bool OnTheCorner => find != null && Bench != null && Bench.Holds(find);
    /// <summary>The find is in the bench's close-up now.</summary>
    public bool InTheCloseUp => find != null && ItemInspector.Instance != null && ItemInspector.Instance.FocusedItem == find;
    /// <summary>The find sits on the shelf.</summary>
    public bool OnTheShelf => find != null && !flying && !OnTheCorner && !InTheCloseUp;
    /// <summary>The find is fixed: it sells tonight.</summary>
    public bool Finished => find != null && find.IsFinished;
    /// <summary>When the close-up last closed itself for a customer (Time.time; -1 never): the lab's measure.</summary>
    public float GaveWayAt { get; private set; } = -1f;
    /// <summary>How many times today the close-up closed itself for a customer.</summary>
    public int GaveWayToday { get; private set; }

    /// <summary>
    /// Whom the find waits for, or null (1 Nov 2026, N170: someone at the counter; 7 Nov 2026, fix 3.12: anybody who needs Ace,
    /// as the Now line reads it, Downtime.WaitingFor). While there is one, the find isn't offered: the shelf and the find on its
    /// corner say why instead (WaitingWords), E does nothing, and the close-up never opens (PlayerInteractor.WorkOn, CanWorkOn).
    /// </summary>
    public static CustomerBrain CustomerWaiting => Downtime.WaitingFor;

    /// <summary>
    /// The reason the find isn't offered, with the real name: "Grace is waiting at the counter" for someone there to be heard
    /// (1 Nov 2026); else what of theirs comes first (7 Nov 2026, fix 3.12): "Deshawn's phone first", "The Officer's coffee first".
    /// </summary>
    public static string WaitingWords(CustomerBrain who)
    {
        if (who == null) return "";
        string name = DayOneGuideUI.Called(who);
        if (who.CanHearIntake || who.CanDecide || !who.WasAccepted) return Cap(name) + " is waiting at the counter";
        return Cap(DayOneGuideUI.Possessive(name)) + " " + WhatComesFirst(who) + " first";
    }

    // Their thing by one word, as the Now line names it ("phone", "camera", "watch"), else the drink they're owed ("latte").
    private static string WhatComesFirst(CustomerBrain who)
    {
        JobBase job = who.ActiveJob;
        if (job != null)
        {
            string subject = job.Record != null ? job.Record.Subject : who.Record != null ? who.Record.Subject : "";
            return DayOneGuideUI.ShortDevice(subject);
        }
        if (who.HasDrinkOrder && who.WantedDrink != null) return ReputationRules.InSentence(who.WantedDrink.drinkName);
        return "order";
    }

    /// <summary>What Ace says as the close-up gives way (1 Nov 2026): "Grace is at the counter. The thrift phone can wait."</summary>
    public static string GaveWayWords(CustomerBrain who, string thing) =>
        $"{Cap(DayOneGuideUI.Called(who))} is at the counter. The thrift {(string.IsNullOrEmpty(thing) ? "find" : thing)} can wait.";

    // "the Officer" at the start of a sentence (DayOneGuideUI.Called says him with his article).
    private static string Cap(string words) => string.IsNullOrEmpty(words) ? "Someone" : char.ToUpperInvariant(words[0]) + words.Substring(1);

    /// <summary>The day's teaching has begun: Day 1 once Grace's visit is over, other days once the first customer was heard.</summary>
    public bool TeachingStarted
    {
        get
        {
            DayClock clock = DayClock.Instance;
            if (clock == null) return false;
            if (clock.Day <= 1)
            {
                CustomerSpawner s = Downtime.Spawner;
                return s == null || s.FeaturedVisitOver;
            }
            return heardToday;
        }
    }

    /// <summary>
    /// The find may be offered now (the Now line, Downtime): there is one, unfinished, not on its way anywhere, the day still
    /// running, and the day's teaching has begun.
    /// </summary>
    public bool Offered
    {
        get
        {
            DayClock clock = DayClock.Instance;
            return find != null && !find.IsFinished && !flying && clock != null && !clock.DayOver && TeachingStarted
                   && (NightWalk.Instance == null || !NightWalk.Instance.Active);
        }
    }

    /// <summary>
    /// 26 Oct 2026 (Days and first table): the find has been begun and isn't finished: on the bench's corner (stepped back from,
    /// or left for a customer) or in the close-up. The Now line puts it before a dirty table then (Downtime.Next): a player's
    /// own unfinished work is finished before a cup.
    /// </summary>
    public bool Begun => find != null && !find.IsFinished && !flying && (OnTheCorner || InTheCloseUp);

    /// <summary>A find sold at this day's closing: for how much and what it was (the recap's Tonight); 0 when none.</summary>
    public int SoldOn(int dayNumber) => record != null && record.soldDay == dayNumber ? record.soldFor : 0;
    public string SoldThing => record != null ? record.soldThing ?? "" : "";
    public string SoldGrade => record != null ? record.soldGrade ?? "" : "";

    /// <summary>What sold at this day's closing, for the recap ("Sold your thrift watch: +$55"), or "" when nothing did.</summary>
    public static string SoldLine(int dayNumber)
    {
        ThriftShelf shelf = Instance;
        int sold = shelf != null ? shelf.SoldOn(dayNumber) : 0;
        if (sold <= 0) return "";
        return $"Sold your thrift {(string.IsNullOrEmpty(shelf.SoldThing) ? "find" : shelf.SoldThing)}: +${sold}";
    }

    /// <summary>What the finds made at this day's closing (for the takings shown on the recap), 0 when nothing sold.</summary>
    public static int SoldFor(int dayNumber) => Instance != null ? Instance.SoldOn(dayNumber) : 0;

    // ------------------------------------------------------------------ the bench's corner

    private ItemSlotArea Bench
    {
        get
        {
            if (bench != null && bench.SideSlot != null) return bench;
            foreach (ItemSlotArea area in FindObjectsByType<ItemSlotArea>(FindObjectsInactive.Exclude))
                if (area != null && area.SideSlot != null) { bench = area; return bench; }
            return null;
        }
    }

    private Transform Spot
    {
        get
        {
            if (findSpot != null) return findSpot;
            Transform named = transform.Find("Find spot");
            return named != null ? named : transform;
        }
    }

    // ------------------------------------------------------------------ the day

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        Instance = null;
        LabLampOff = false;   // 8 Nov 2026 (Round 6): the find's lamp
    }

    // Priority 0, as the bench's own things: the shelf stands at the bench's end, inside the bench's reach, so anything higher
    // would take E from a customer's device on the bench. The find on the shelf offers nothing itself (ItemInteractable: a
    // find is worked on only from the bench's corner), so the shelf has no rival for its own E. 7 Nov 2026 (fix 3.12): and -1
    // while its words are only a reason or the fixed find's word (Update), so they never win E over a thing that can be done.
    private void Awake() => Instance = this;

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
        if (tickBadge != 0) Juice.Unmark(tickBadge);
        if (sellsCanvas != null) Destroy(sellsCanvas.gameObject);   // 2 Nov 2026: the tick's word
        if (ownPaper && tagPaper != null) Destroy(tagPaper);           // 7 Nov 2026: the price tag's card (the tag goes with the shelf)
        if (lamp != null) Destroy(lamp.gameObject);                    // 8 Nov 2026: the find's lamp
    }

    // 2 Nov 2026 (N103): the tick's word is placed in the pass the tick is (Juice.Place), after every camera has moved.
    private void OnEnable() => Canvas.willRenderCanvases += PlaceSells;

    private void OnDisable()
    {
        Canvas.willRenderCanvases -= PlaceSells;
        ShowSells(false);
        if (lamp != null) lamp.enabled = false;   // 8 Nov 2026: the find's lamp
    }

    private void Start() => Restore();

    // The save's record (SaveManager's Loaded): read once, before the first morning.
    private void Restore()
    {
        if (restored) return;
        restored = true;
        SaveData loaded = SaveManager.Instance != null ? SaveManager.Instance.Loaded : null;
        record = loaded != null && loaded.thrift != null ? loaded.thrift.Copy() : new ThriftSaveData();
        // A closed day being resumed (the recap): its find was settled at that closing; nothing more to do tonight.
        if (loaded != null && loaded.dayCompleted) settledDay = loaded.day;
    }

    private void Update()
    {
        DayClock clock = DayClock.Instance;
        if (clock == null) return;
        if (!restored) Restore();
        if (clock.Day != day) Morning(clock);
        UpdatePriceTag(clock);   // 7 Nov 2026 (fix 3.9)
        Lamp(clock);             // 8 Nov 2026 (Round 6): the find's lamp
        // 7 Nov 2026 (fix 3.12): offering the find, the bench's own things' priority (0); only a reason or the fixed find's word
        // (-1), so it never takes E from a thing that can be done within reach.
        SetPriority(Offering ? 0 : -1);
        if (clock.DayOver) return;
        WatchTheFirstCustomer();
        WatchTheFinish();
        GiveWay();
    }

    /// <summary>The shelf offers the find (its E would fly it to the bench): there is one, unfinished, and nobody is waited for.</summary>
    private bool Offering => find != null && !find.IsFinished && CustomerWaiting == null;

    // A new day: today's find on the shelf (bought last night, still waiting from an earlier day, or for a save from before the
    // finds the day's own), and the day's teaching not yet begun.
    private void Morning(DayClock clock)
    {
        day = clock.Day;
        heardToday = false;
        finishedToday = false;
        giveWaySince = -1f;
        GaveWayToday = 0;
        DoneSaidToday = 0;
        if (clock.DayOver) return;   // the recap of a closed day: tomorrow's morning puts the find out
        if (!record.known)
        {
            // A new game, an older save or a lab's: the day's own authored find, on the shelf at the open (Day 1's is free).
            record.known = true;
            FeaturedRepairRequest authored = AuthoredFind(day, out DayDefinition def);
            if (authored != null && record.fault < 0)
            {
                record.prefab = authored.devicePrefab.name;
                record.fault = authored.faultIndex;
                record.forDay = day;
                record.sale = def.thriftSale;
                record.fixedIt = false;
            }
        }
        if (find == null && record.fault >= 0 && record.forDay <= day) Spawn();
        if (find != null && find.IsFinished) finishedToday = true;
        UpdateTick();
    }

    // The day's first customer heard (or their mind made up), four times a second until it is.
    private void WatchTheFirstCustomer()
    {
        if (heardToday || Time.time < heardCheckAt) return;
        heardCheckAt = Time.time + .25f;
        foreach (CustomerBrain c in FindObjectsByType<CustomerBrain>(FindObjectsInactive.Exclude))
            if (c != null && (c.WasAccepted || c.CanDecide)) { heardToday = true; return; }
    }

    // Fixed: counted once, and back on the shelf with its tick once the close-up lets it go.
    private void WatchTheFinish()
    {
        if (find == null) return;
        if (find.IsFinished && !finishedToday)
        {
            finishedToday = true;
            record.fixedIt = true;
            Downtime.Today.findsFinished++;
        }
        if (find.IsFinished && !flying && OnTheCorner && !InTheCloseUp) StartCoroutine(Fly(toBench: false, null));
        UpdateTick();
    }

    // His p6: someone at the counter while Ace is on his find: the close-up closes by itself once any hold in progress has
    // finished (a screw half turned, a part in the tweezers, a flip), at most GiveWayAtMost later. A customer's repair never
    // closes by itself.
    private void GiveWay()
    {
        CustomerBrain who = Downtime.AtTheCounter;
        if (!InTheCloseUp || who == null) { giveWaySince = -1f; return; }
        if (giveWaySince < 0f) giveWaySince = Time.time;
        ItemInspector bench = ItemInspector.Instance;
        bool holding = bench.HoldTarget != null || bench.GrabTarget != null || bench.Flipping;
        if (holding && Time.time - giveWaySince < GiveWayAtMost) return;
        bench.CancelInspection();
        GaveWayAt = Time.time;
        GaveWayToday++;
        giveWaySince = -1f;
        // 1 Nov 2026 (N170): say so for a moment, in Ace's own voice (it closed with no word; "Alright, that's a bug").
        Barks.SayAce(GaveWayWords(who, Thing), 3f);
    }

    // The find lit on its shelf (Round 5's lamp, moved here on 8 Nov 2026): while it waits there by day, on offer or fixed and waiting
    // to sell at closing, a small warm lamp just over it in its cubby. Off on the bench's corner, in the close-up, at night, at the
    // recap and once it has sold. Made while playing, as a root object (nothing in the scene changes).
    private void Lamp(DayClock clock)
    {
        bool on = !LabLampOff && find != null && OnTheShelf && clock != null && !clock.DayOver
                  && (NightWalk.Instance == null || !NightWalk.Instance.Active) && (Finished || Offered);
        if (!on)
        {
            if (lamp != null && lamp.enabled) lamp.enabled = false;
            return;
        }
        if (lamp == null)
        {
            var go = new GameObject("The thrift find's lamp (while playing)") { hideFlags = PlaySessionLeftovers.RuntimeFlags };
            lamp = go.AddComponent<Light>();
            lamp.type = LightType.Point;
            lamp.color = LampColour;
            lamp.range = LampRange;
            lamp.intensity = LampIntensity;
            lamp.shadows = LightShadows.None;
            lamp.renderMode = LightRenderMode.Auto;
        }
        Vector3 top = DeviceBounds.TryGet(find.gameObject, out Bounds b) ? new Vector3(b.center.x, b.max.y, b.center.z) : find.transform.position;
        lamp.transform.position = top + Vector3.up * LampAbove;
        if (!lamp.enabled) lamp.enabled = true;
    }

    private void UpdateTick()
    {
        bool want = find != null && find.IsFinished && OnTheShelf;
        if (want && tickBadge == 0)
        {
            tickPoint = FocusNameUI.TopOf(find.gameObject) + Vector3.up * .12f;
            tickBadge = Juice.Mark(tickPoint, Juice.Icon.Tick);
        }
        else if (!want && tickBadge != 0) { Juice.Unmark(tickBadge); tickBadge = 0; }
    }

    // ------------------------------------------------------------------ 2 Nov 2026 (N103): the tick's word

    // Beside the tick while the tick shows (its own rule: Juice.MarkShowing) and is on the screen, placed from the same point the
    // tick is, so it never trails it as the camera moves; its left when the right has no room. Nothing is built until a tick
    // first shows.
    private void PlaceSells()
    {
        PlaceTagWords();   // 7 Nov 2026 (fix 3.9): the price tag's words, judged from the camera as it is drawn this frame
        bool want = tickBadge != 0 && find != null && Juice.MarkShowing(tickBadge, out _);
        // 16 Nov 2026 (round 1, hole B5): said once. While E's line at the bottom says these very words, the word steps aside (below).
        SellsSaidByThePrompt = want && PromptLineSays(SaleTonight);
        if (!want || SellsSaidByThePrompt) { ShowSells(false); return; }
        if (sellsCam == null || !sellsCam.isActiveAndEnabled) sellsCam = Camera.main;
        Vector3 s = sellsCam != null ? sellsCam.WorldToScreenPoint(tickPoint) : new Vector3(0f, 0f, -1f);
        if (s.z < 0f) { ShowSells(false); return; }
        EnsureSells();
        int sale = SaleTonight;
        if (sale != sellsFor)
        {
            sellsFor = sale;
            sellsText.text = SellsWords(sale);
            float words = Mathf.Ceil(sellsText.GetPreferredValues(sellsText.text, 1000f, SellsHeight).x);
            sellsPlate.sizeDelta = new Vector2(words + 2f * SellsPadX, SellsHeight);
        }
        float scale = sellsCanvas.scaleFactor > 0f ? sellsCanvas.scaleFactor : 1f;
        float tick = Juice.MarkerSizeNow;   // the tick's size now (reference pixels); its foot is the point
        Vector2 at = new Vector2(s.x / scale, s.y / scale);
        Vector2 area = new Vector2(Screen.width / scale, Screen.height / scale);
        float middle = at.y + tick * .5f;
        // Fix round 3 (2 Nov 2026; the merged run's photo 03b, taken 0.4 s into the close-up's hand-back with the tick off the
        // screen's right edge, its middle at x 2352 of 1920): the word goes with its tick, so it shows only while the tick's middle
        // is on the screen. Beside a tick just past an edge it would otherwise come on alone: to its right, past the left edge;
        // or turned to its left (no room on the right), past the right edge (a first-person turn, the view swinging back from a
        // close-up).
        if (at.x < 0f || at.x > area.x || middle < 0f || middle > area.y) { ShowSells(false); return; }
        Vector2 size = sellsPlate.sizeDelta;
        float x = at.x + tick * .5f + SellsGap;
        if (x + size.x > area.x - 12f) x = at.x - tick * .5f - SellsGap - size.x;
        // Its middle level with the tick's, kept on the screen top to bottom (a tick near the top or bottom edge): still beside
        // the tick, never over it.
        float y = Mathf.Clamp(middle - size.y * .5f, 4f, Mathf.Max(4f, area.y - size.y - 4f));
        sellsPlate.anchoredPosition = new Vector2(x, y);
        ShowSells(true);
    }

    private void EnsureSells()
    {
        if (sellsCanvas != null) return;
        sellsCanvas = UiSkin.ScreenCanvas("Thrift find's word (while playing)", null, SellsSortingOrder, hud: true);
        sellsPlate = new GameObject("Sells tonight", typeof(RectTransform)).GetComponent<RectTransform>();
        sellsPlate.SetParent(sellsCanvas.transform, false);
        sellsPlate.anchorMin = sellsPlate.anchorMax = Vector2.zero;
        sellsPlate.pivot = Vector2.zero;
        sellsPlate.sizeDelta = new Vector2(200f, SellsHeight);
        UiSkin.Paint(sellsPlate, UiSkin.Band, UiSkin.Radius);
        sellsText = UiSkin.Text("Words", sellsPlate, UiSkin.Hud(SellsSize), UiSkin.BandText, TextAlignmentOptions.MidlineLeft, FontStyles.Bold);
        RectTransform words = sellsText.rectTransform;
        words.anchorMin = Vector2.zero;
        words.anchorMax = Vector2.one;
        words.offsetMin = new Vector2(SellsPadX, 0f);
        words.offsetMax = new Vector2(-SellsPadX, 0f);
        sellsCanvas.gameObject.SetActive(false);
    }

    private void ShowSells(bool on)
    {
        sellsShowing = on && sellsCanvas != null;
        if (sellsCanvas != null && sellsCanvas.gameObject.activeSelf != sellsShowing) sellsCanvas.gameObject.SetActive(sellsShowing);
    }

    // ------------------------------------------------------------------ 16 Nov 2026 (round 1, hole B5): said once
    //
    // CafeLife's 06-closing-time (10 Nov): "Done · sells at closing · $55" beside the tick AND as E's line at the bottom (the fixed
    // find's prompt is the tick's word: Prompt, below), one fact twice on one screen. Said once: while the prompt line on the
    // screen says these words (Ace within E's reach of the find, or the crosshair on it), the tick's word steps aside and the tick
    // stays; the prompt carries it, with the E that has Ace say it. The word comes back once the prompt has been off the find for
    // SaidOnceHold (a crosshair slipping off for a frame doesn't flash it back), as the Day 1 card steps aside for the prompt
    // (DayOneGuideUI.AsideHold). Read from ShopUI's line as drawn (PromptLine), so it is the screen's words, not a guess at them.
    /// <summary>How long the prompt must have left the find before the tick's word comes back, seconds (unscaled).</summary>
    public const float SaidOnceHold = .3f;
    /// <summary>The tick's word has stepped aside: the prompt line says it now (labs).</summary>
    public bool SellsSaidByThePrompt { get; private set; }
    private ShopUI promptLine;
    private float promptLookAt = -1f, saidByPromptUntil = -1f;
    private int saidSale = int.MinValue;
    private string saidWords = "";

    private bool PromptLineSays(int sale)
    {
        if (promptLine == null && Time.unscaledTime >= promptLookAt)
        {
            promptLookAt = Time.unscaledTime + 1f;   // looked for once a second at most, in a scene without the HUD's line
            promptLine = FindAnyObjectByType<ShopUI>();
        }
        if (sale != saidSale) { saidSale = sale; saidWords = SellsWords(sale); }
        if (promptLine != null && promptLine.PromptLine.Contains(saidWords)) saidByPromptUntil = Time.unscaledTime + SaidOnceHold;
        return Time.unscaledTime < saidByPromptUntil;
    }

    // ------------------------------------------------------------------ 7 Nov 2026 (fix 3.9): the fixed find's paper price tag

    // On while the fixed find waits on its shelf (it goes when it sells at closing). Standing at the find's front, on Ace's side:
    // the shelf's +z, where Props 1 turns the crate's open front (its back board is at -z). Its foot 10 cm in front of the find's
    // spot, its face's top 5 cm in front of it: clear of a real-size watch (2.5 cm round its middle), and low enough (5 cm) that a
    // standing eye sees the watch over it.
    private void UpdatePriceTag(DayClock clock)
    {
        bool want = find != null && find.IsFinished && OnTheShelf && !clock.DayOver;
        if (!want)
        {
            if (tagRoot != null && tagRoot.gameObject.activeSelf) tagRoot.gameObject.SetActive(false);
            return;
        }
        EnsurePriceTag();
        Vector3 spot = transform.InverseTransformPoint(Spot.position);
        tagRoot.localPosition = new Vector3(spot.x, spot.y + .001f, spot.z + .100f);
        tagRoot.localRotation = Quaternion.identity;
        int sale = SaleTonight;
        if (sale != tagFor)
        {
            tagFor = sale;
            tagWords.text = TagText(sale);
        }
        if (!tagRoot.gameObject.activeSelf) tagRoot.gameObject.SetActive(true);
    }

    // A folded card (no collider: E is the shelf's, through its trigger round the crate): its face leaning back TagLean from
    // upright, and a leg from the face's top edge to the floor behind it, the fold. Its words in TextMesh Pro, so the labs and the
    // review tool measure them like any other words on the screen. Nothing is built until a find is first fixed.
    private void EnsurePriceTag()
    {
        if (tagRoot != null) return;
        tagRoot = new GameObject("Price tag (the fixed find, while playing)").transform;
        tagRoot.SetParent(transform, false);
        Material look = TagPaper();
        var face = new GameObject("Face").transform;
        face.SetParent(tagRoot, false);
        face.localRotation = Quaternion.Euler(-TagLean, 0f, 0f);   // its +z (where the words face) turns up toward a standing eye
        Paper("Card", face, new Vector3(0f, TagSize.y * .5f, 0f), new Vector3(TagSize.x, TagSize.y, .001f), look);
        // The leg: the face's top edge is TagSize.y up its slope, so cos(lean) of it high and sin(lean) of it back.
        float lean = TagLean * Mathf.Deg2Rad, high = TagSize.y * Mathf.Cos(lean), back = TagSize.y * Mathf.Sin(lean);
        Paper("Leg", tagRoot, new Vector3(0f, high * .5f, -back + .0015f), new Vector3(TagSize.x * .8f, high, .001f), look);
        var words = new GameObject("Words", typeof(RectTransform));
        words.transform.SetParent(face, false);
        words.transform.localPosition = new Vector3(0f, TagSize.y * .5f, .0012f);
        words.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);   // TextMesh Pro reads from its -z: this way it faces Ace
        tagWords = words.AddComponent<TextMeshPro>();
        UiSkin.UseFont(tagWords);
        tagWords.fontSize = TagEm * 10f;   // TextMesh Pro's world text: a point is a tenth of a unit
        tagWords.fontStyle = FontStyles.Bold;
        tagWords.color = UiSkin.Ink;
        tagWords.alignment = TextAlignmentOptions.Center;
        tagWords.textWrappingMode = TextWrappingModes.NoWrap;
        tagWords.richText = true;
        tagWords.rectTransform.sizeDelta = new Vector2(TagSize.x - .008f, TagSize.y - .004f);
        tagWords.text = "";
        tagRoot.gameObject.SetActive(false);
    }

    // One piece of the card: a thin box, no collider, no shadow (paper this thin casts none worth a draw).
    private static void Paper(string name, Transform parent, Vector3 at, Vector3 size, Material look)
    {
        GameObject piece = GameObject.CreatePrimitive(PrimitiveType.Cube);
        piece.name = name;
        Collider solid = piece.GetComponent<Collider>();
        if (solid != null) Destroy(solid);
        piece.transform.SetParent(parent, false);
        piece.transform.localPosition = at;
        piece.transform.localScale = size;
        MeshRenderer r = piece.GetComponent<MeshRenderer>();
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        if (look != null) r.sharedMaterial = look;
    }

    // Unlit (the fix rounds' lesson: a plate that carries words is unlit, so its ink reads in the café's light and the morning's),
    // manila. Without URP (a bare scene) the crate's own little price card's material, else Unity's default.
    private Material TagPaper()
    {
        if (tagPaper != null) return tagPaper;
        Shader unlit = Shader.Find("Universal Render Pipeline/Unlit");
        if (unlit != null)
        {
            tagPaper = new Material(unlit) { name = "Thrift price tag (while playing)" };
            if (tagPaper.HasProperty("_BaseColor")) tagPaper.SetColor("_BaseColor", TagPaperColour);
            else tagPaper.color = TagPaperColour;
            ownPaper = true;
            return tagPaper;
        }
        Transform crateCard = transform.Find("Price tag");
        MeshRenderer r = crateCard != null ? crateCard.GetComponent<MeshRenderer>() : null;
        tagPaper = r != null ? r.sharedMaterial : null;
        return tagPaper;
    }

    // The tag's words only while they read: 22 px to the em at 1080p or more (the HUD's floor; under it they'd be a smudge), measured
    // as the review tool measures a world text (one em up the text, on the screen) from the camera drawn this frame. On at 22.5,
    // off under 22, so it never flickers at the edge and is never drawn under the floor.
    private void PlaceTagWords()
    {
        if (tagWords == null || tagRoot == null || !tagRoot.gameObject.activeSelf) { tagEmPx = 0f; return; }
        Camera cam = Camera.main;
        float px = 0f;
        if (cam != null && cam.isActiveAndEnabled && Screen.height > 0)
        {
            Transform t = tagWords.transform;
            Vector3 a = cam.WorldToScreenPoint(t.position), b = cam.WorldToScreenPoint(t.TransformPoint(new Vector3(0f, tagWords.fontSize * .1f, 0f)));
            if (a.z > 0f && b.z > 0f) px = Vector2.Distance(a, b) * 1080f / Screen.height;
        }
        tagEmPx = px;
        bool show = tagWordsShowing ? px >= TagWordsFromPx : px >= TagWordsFromPx + .5f;
        tagWordsShowing = show;
        if (tagWords.gameObject.activeSelf != show) tagWords.gameObject.SetActive(show);
    }

    // ------------------------------------------------------------------ E on the shelf

    public override bool IsAvailable
    {
        get
        {
            DayClock clock = DayClock.Instance;
            if (find == null || !OnTheShelf || flying) return false;
            if (clock == null || clock.DayOver || NightWalk.Instance != null && NightWalk.Instance.Active) return false;
            if (ItemInspector.Instance != null && ItemInspector.Instance.IsHoldingItem) return false;
            // 7 Nov 2026 (fix 3.9): fixed, E on it answers "What do I do?": its line is the tick's word, the press has Ace say it.
            if (find.IsFinished) return true;
            ItemSlotArea area = Bench;
            return area != null && area.SideSlotFree(find);
        }
    }

    // 1 Nov 2026 (N170): with someone waiting at the counter, the words are the reason, not the offer, and E does nothing.
    // 7 Nov 2026: and with anybody waited for (fix 3.12: "Deshawn's phone first"); fixed, the tick's word (fix 3.9).
    public override string Prompt
    {
        get
        {
            if (find != null && find.IsFinished) return SellsWords(SaleTonight);
            CustomerBrain waiting = CustomerWaiting;
            return waiting != null ? WaitingWords(waiting) : "Work on your thrift " + (string.IsNullOrEmpty(Thing) ? "find" : Thing);
        }
    }

    // Information, not a button, both ways: there's nothing to do with the fixed find, and nothing yet while someone is waited for.
    public override bool PromptIsReason => find != null && find.IsFinished || CustomerWaiting != null;

    public override void Interact(PlayerInteractor player)
    {
        if (!IsAvailable) return;
        if (find.IsFinished)
        {
            // 7 Nov 2026 (fix 3.9): Ace says what the tick's word says, in his own voice (PLACEHOLDER COPY for his sister).
            Barks.SayAce(DoneWords(SaleTonight), 3f);
            DoneSaidToday++;
            return;
        }
        if (CustomerWaiting != null) return;
        StartCoroutine(Fly(toBench: true, player));
    }

    // To the bench's corner and into the close-up, or (fixed) back onto the shelf: a short arc, then where it rests.
    private IEnumerator Fly(bool toBench, PlayerInteractor player)
    {
        if (find == null) yield break;
        ItemSlotArea area = Bench;
        Transform to = toBench ? area != null ? area.ClaimSlot(find) : null : Spot;
        if (to == null) yield break;
        if (!toBench && area != null) area.ReleaseSlot(find);
        flying = true;
        Sfx.Play("item.pickup", find.transform.position, .7f);
        Vector3 from = find.transform.position;
        Quaternion turnFrom = find.transform.rotation;
        Vector3 land = to.position + Vector3.up * find.restHeight;
        for (float t = 0f; t < 1f && find != null; t += Time.deltaTime / FlySeconds)
        {
            float e = 1f - (1f - t) * (1f - t);
            find.transform.position = Vector3.Lerp(from, land, e) + Vector3.up * (.12f * 4f * t * (1f - t));
            find.transform.rotation = Quaternion.Slerp(turnFrom, to.rotation, e);
            yield return null;
        }
        flying = false;
        if (find == null) yield break;
        PlacementJitter.Apply(find, to, 0f, 0f);
        Sfx.Play("item.putdown", find.transform.position, .7f);
        UpdateTick();
        if (!toBench) yield break;
        ItemInteractable item = find.GetComponentInChildren<ItemInteractable>();
        if (player != null && item != null) player.WorkOn(item);   // the close-up opens; if it can't, it waits on its corner
    }

    // ------------------------------------------------------------------ the find itself

    // Today's find as a device on the shelf: the prefab with its fault, nobody's (no owner), a find (SideProject).
    private void Spawn()
    {
        GameObject prefab = PrefabNamed(record.prefab);
        DeviceDefinition def = prefab != null ? prefab.GetComponent<DeviceDefinition>() : null;
        var request = new FeaturedRepairRequest { devicePrefab = prefab, faultIndex = record.fault };
        Job job = null;        // 26 Oct 2026 (compile fix): declared first, so the warning below may read the error when def is null
        string error = null;
        if (def == null || !request.TryCreateJob(out job, out error))
        {
            Debug.LogWarning($"[Thrift] The find \"{record.prefab}\" (fault {record.fault}) can't be made here: {(def == null ? "no such device" : error)}. The shelf stays empty.");
            record.fault = -1;
            record.prefab = "";
            return;
        }
        string thing = SideProject.ThingOf(def.displayName);
        job.deviceName = "thrift " + thing;   // the bench's own words: "Work on the thrift watch"
        job.color = Tape;
        job.payout = record.sale;
        GameObject device = Instantiate(prefab);
        device.name = "Thrift find (" + prefab.name + ")";
        DeviceDefinition placed = device.GetComponent<DeviceDefinition>();
        placed.ApplyFault(record.fault);
        JobBase repair = device.GetComponent<JobBase>();
        repair.Configure(job);
        marker = device.AddComponent<SideProject>();
        marker.findId = record.prefab + "#" + record.fault;
        marker.salePrice = record.sale;
        marker.thing = thing;
        find = repair;
        record.fixedIt = false;   // whole, with its fault (the save never keeps its screws)
        PlacementJitter.Apply(find, Spot, 0f, 0f);
    }

    // The find's device by its asset name: the days' finds, and the café's walk-in devices.
    private static GameObject PrefabNamed(string name)
    {
        if (string.IsNullOrEmpty(name)) return null;
        foreach (GameObject g in Candidates()) if (g != null && g.name == name) return g;
        return null;
    }

    private static IEnumerable<GameObject> Candidates()
    {
        CustomerSpawner s = Downtime.Spawner;
        if (s == null) yield break;
        if (s.Schedule != null)
            foreach (DayDefinition d in s.Schedule)
                if (d != null && d.thriftFind != null && d.thriftFind.devicePrefab != null) yield return d.thriftFind.devicePrefab;
        if (s.DevicePool != null)
            foreach (GameObject g in s.DevicePool) if (g != null) yield return g;
    }

    // The find authored for this day exactly (its own day only), or null.
    private static FeaturedRepairRequest AuthoredFind(int dayNumber, out DayDefinition def)
    {
        CustomerSpawner s = Downtime.Spawner;
        def = s != null ? s.AuthoredDay(dayNumber) : null;
        return def != null ? def.ThriftFindOn(dayNumber) : null;
    }

    // ------------------------------------------------------------------ closing: the sale

    /// <summary>
    /// At closing (SaveManager's closing checkpoint, before it reads the till; once a day): a whole find done well enough sells
    /// by itself, Perfect for its price, Good for 80 % of it; less waits for tomorrow as it is.
    /// </summary>
    public static void SettleAtClosing(int dayNumber)
    {
        if (Instance != null) Instance.Settle(dayNumber);
    }

    private void Settle(int dayNumber)
    {
        if (!restored) Restore();
        if (settledDay == dayNumber) return;
        settledDay = dayNumber;
        if (find == null || record.fault < 0 || record.forDay > dayNumber) return;
        JobGrade grade = find.Grade;
        if (!find.CanHandBack || grade < SellsFrom) return;   // untouched, barely touched or in pieces: it waits
        int sold = Mathf.RoundToInt(record.sale * SideProject.SaleShare(grade));
        if (sold > 0 && ShopEconomy.Instance != null) ShopEconomy.Instance.AddMoney(sold);
        record.soldDay = dayNumber;
        record.soldFor = sold;
        record.soldThing = Thing;
        record.soldGrade = grade.ToString();
        record.lastPrefab = record.prefab;
        record.lastFault = record.fault;
        record.prefab = "";
        record.fault = -1;
        record.fixedIt = false;
        if (ItemInspector.Instance != null && ItemInspector.Instance.FocusedItem == find) ItemInspector.Instance.CancelInspection();
        if (Bench != null) Bench.ReleaseSlot(find);
        Destroy(find.gameObject);
        find = null;
        marker = null;
        UpdateTick();
        Debug.Log($"[Thrift] Day {dayNumber}: sold the thrift {record.soldThing} ({grade}) for ${sold} at closing.");
    }

    /// <summary>The record for the save (SaveManager.CaptureState).</summary>
    public ThriftSaveData Snapshot()
    {
        if (!restored) Restore();
        ThriftSaveData copy = record.Copy();
        copy.known = true;
        return copy;
    }

    // ------------------------------------------------------------------ the Shop: tomorrow's find

    /// <summary>
    /// Tomorrow's find in the recap's Shop, one at a time: offered once the shelf is empty (sold, or none), the next day's
    /// authored find or one of the jobs taught (Rotation). bought: already paid for. False when the shelf still holds an
    /// unsold find (it waits for tomorrow) or there's nothing to offer.
    /// </summary>
    public bool TomorrowsOffer(out Offer offer)
    {
        offer = null;
        DayClock clock = DayClock.Instance;
        if (clock == null) return false;
        if (!restored) Restore();
        int tomorrow = clock.Day + 1;
        if (record.fault >= 0)
        {
            if (record.forDay != tomorrow) return false;   // today's unsold find waits on the shelf
            GameObject bought = PrefabNamed(record.prefab);
            if (bought == null) return false;
            offer = Describe(bought, record.fault, 0, record.sale);
            offer.bought = true;
            return true;
        }
        FeaturedRepairRequest authored = AuthoredFind(tomorrow, out DayDefinition def);
        if (authored != null) offer = Describe(authored.devicePrefab, authored.faultIndex, def.thriftBuy, def.thriftSale);
        else
        {
            for (int k = 0; k < Rotation.Length && offer == null; k++)
            {
                var r = Rotation[(tomorrow + k) % Rotation.Length];
                GameObject prefab = DeviceCalled(r.device, r.label, out int fault);
                if (prefab == null || prefab.name == record.lastPrefab && fault == record.lastFault) continue;
                offer = Describe(prefab, fault, r.buy, r.sale);
            }
        }
        return offer != null;
    }

    /// <summary>Buys tomorrow's find (the Shop's button): the till pays, and it's on the shelf when tomorrow opens.</summary>
    public bool TryBuyTomorrow()
    {
        if (!TomorrowsOffer(out Offer offer) || offer.bought) return false;
        ShopEconomy till = ShopEconomy.Instance;
        if (till == null || till.Money < offer.buy) return false;
        if (offer.buy > 0) till.AddMoney(-offer.buy);
        record.prefab = offer.prefab.name;
        record.fault = offer.fault;
        record.forDay = DayClock.Instance.Day + 1;
        record.sale = offer.sale;
        record.fixedIt = false;
        record.known = true;
        return true;
    }

    private static Offer Describe(GameObject prefab, int fault, int buy, int sale)
    {
        DeviceDefinition def = prefab.GetComponent<DeviceDefinition>();
        string label = def != null && def.faults != null && fault >= 0 && fault < def.faults.Length && def.faults[fault] != null ? def.faults[fault].description : "";
        return new Offer
        {
            prefab = prefab, fault = fault, buy = buy, sale = sale,
            thing = SideProject.ThingOf(def != null ? def.displayName : prefab.name),
            words = SideProject.WordsFor(label).shop,
        };
    }

    // A walk-in device by its name with this fault's label (a bench device: a RepairJob, never the support call's phone).
    private static GameObject DeviceCalled(string device, string label, out int fault)
    {
        fault = -1;
        foreach (GameObject g in Candidates())
        {
            DeviceDefinition def = g != null ? g.GetComponent<DeviceDefinition>() : null;
            if (def == null || g.GetComponent<RepairJob>() == null || g.GetComponent<SideProject>() != null) continue;
            if (!string.Equals(def.displayName, device, System.StringComparison.OrdinalIgnoreCase) || def.faults == null) continue;
            for (int i = 0; i < def.faults.Length; i++)
                if (def.faults[i] != null && string.Equals(def.faults[i].description, label, System.StringComparison.Ordinal)) { fault = i; return g; }
        }
        return null;
    }
}
