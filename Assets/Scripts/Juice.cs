using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// ---------------------------------------------------------------------------
// JUICE: SMALL FEEDBACK THAT MAKES THINGS FEEL GOOD (6 Oct 2026; Mansoor's playtest: "it needs to start feeling a lot
// better in terms of juice"; his call: the first juice pass in code, the sounds later with the Sonniss files)
//
//   Juice.Emote(who, Juice.Icon.Heart)  a little badge pops up over someone's head and floats off: a heart for a perfect
//                                       repair, a star for a good one, a steaming cup for a drink, a tick when they're
//                                       reassured, dots when it's only so-so or they're let down, a grey cloud when it
//                                       comes back unfixed, a sweat drop when they get frustrated, an angry burst when
//                                       they're furious or walk out
//   Juice.Money(who, 6, 3)              "+$6" pops over them as they pay, "+$3 tip" with it, and both float up
//   Juice.Sparkle(point, big)           sparks burst from a point (a part fitted, a spot of grime gone; big: a repair done)
//   Juice.Words(point, "New part")      a word pops at a point and floats up, on a dark plate (playtest 4: it reads on
//                                       any background; "Fixed!" was pale green on the freshly lit white screen)
//   Juice.FixedMoment(...)              the repair's one ending: "Fixed! · Perfect", the big sparkle, the chime
//   Juice.BackTogether(...)             a device closed up with faults left: "Back together · Good", quietly
//   Juice.Dust(point)                   a puff of dust where the brush lifted some (4b)
//   Juice.Gleam(from, to)               a gleam sweeps along a line (the glass just wiped clean, 4b)
//   Juice.HandOver(item, to)            what Ace hands over flies to them in a short arc and pops into their hands
//                                       instead of vanishing (a copy of what's drawn; the real thing goes at once, as before)
//   Juice.Mark(point, Juice.Icon.Mess)  a badge that stays over a point until Juice.Unmark: the man at the bins' mess on a
//                                       table (playtest 3: his cups are a few pixels from the overhead camera, so the table
//                                       gets a used-cup badge that bobs over it until Ace clears it). Out of the way while
//                                       Ace is busy (talking, at a station or the counter's repair view, holding something
//                                       up to look at), paused, or once the day is over
//
// A MISSED STEP IS SAID (19 Oct 2026; playtest 7, his girlfriend: if you miss a step "it affects them. Like the customer
// experience or like the tip"; it already did, the game just never said so: Passable pays $45 where Perfect pays $94 on the
// watch's job, the tip shrinks with it, the review is "Liked it" not "Loved it"). Now the quiet "Back together · Passable"
// carries a second line naming what was missed by its verb ("Missed: wipe the crystal"; RepairJob.MissedWords), and the
// pay pop at the hand-back a second line with what Perfect would have paid ("Perfect pays $94"). The pay, the tip and the
// review don't change; only the words. ("Fixed!" itself only ever fires at Perfect, so it needs no such line.)
//
// A repair on the bench gets its moments by itself (the item being worked on is watched). ONE ENDING (playtest 4, 10 Oct;
// the veteran: "a repair ends twice", "Fixed!" fired with the cover on the mat and both screws out, then "Back together ·
// Perfect" came after the climax). Now: the moment the LAST TASK completes (the last seat, the last fleck), the device
// wakes, quietly, with its own parts and sounds (DeviceWake: the phone's screen lights, the watch is wound and ticks, the
// camera's shutter fires) and no words; "Fixed! · Perfect", the big sparkle and the chime fire ONCE, when it is back in one
// piece with every fault fixed (JobBase.IsFinished): after the last screw for a device that was opened, at once (just
// after the wake) for one that never was. A device closed up with faults left gets the quiet "Back together · Good"
// (smaller, no sparkle), so closing it early is told before the customer tells it. This changes bench-spec-v2 §2.5 and §7
// ("Fixed!" on the last seat): the wake stays on the last seat; "Fixed!" moved to the true end.
//
// FACE UP FOR THE WORDS (12-13 Oct; the veteran's second run: after a screen swap the phone ends back up, its last screws are
// in its back, and "Fixed! · Perfect" landed on its back; his pick, the findings' §10.5: turn it face up for the moment).
// A device finished lying on its face is turned over first (ItemInspector.ShowFace, a third of a second), and the words,
// the sparkle and the chime come when it lies face up, placed on it then. OnFixed tells anyone who asks (the NPC lead's
// reactions) once, at that moment, with the job.
//
// LEVELLED UP (playtest 3, session 3, 7 Oct 2026; claude/playtest-3-sessions-2-6-plan.md §3.3): money pops in a chip of the
// brand's green (no more yellow), the badges have thicker symbols and a rim in their own colour, they bounce in on a
// spring, and a heart or a star throws a tiny burst of its colour as it lands. The lettering and its shadow are the UI
// skin's (UiSkin), and everything times itself on the UI's own clock (UiClock), so it holds while the phone pauses.
// Built in code on a screen canvas of its own, sorted under the barks; the icons are drawn in code too: nothing in the scene
// changes and no asset is added. Pinned the way barks are (Barks.HeadPointOf), the same size at any zoom. Hidden while the
// recap has the screen. Every call is safe anywhere: without a camera nothing shows. The sounds named here (Sfx) are
// silent until the sound bank has files.
//
// TWO THINGS THAT OUTLIVED THEIR MOMENT (his playtest of 1 Nov 2026):
//   * The hand-back's copy flashed magenta. "There was like a slight pink to it" (N136, 32:44; the verifier's r0902: eight
//     frames, 0.27 s, on Omar's phone too). The copy shared the device's materials; the device is destroyed straight after
//     (CustomerBrain.CompleteRepair, PlayerCarry.Consume), and its DeviceWake destroys the lit screen's own material with it,
//     so the copy drew a missing material. The copy now draws with its own copies of the materials, destroyed with it.
//   * "Fixed! · Perfect" stayed up over the bench in the café view after he stepped back (F1154 at 19:37, F2073 at 35:05;
//     observer B's "both HUDs show together"). What the close-up pops (its words, its sparks) goes when the close-up closes, and
//     an ending held for the flip that comes after it closed (the device taken away mid-turn) keeps its chime, its count and its
//     word to the room, but pops nothing over the café.
//
// THE MARKS FROM ABOVE (2 Nov 2026; his answer a4 after the 1 Nov playtest: the marks in the overhead view, the patience burst
// over a customer and the green tick, are hard to see; N022 at 05:06, "It's hard to see these things", with the red burst over
// the Officer and the tick over the bench small on the screen at F0282). From the overhead camera a badge is drawn bigger
// (EmoteSizeOverhead, 80 px, from 58) and a badge over a head stays longer (EmoteLifeOverhead, 2.4 s, from 1.5), and so does
// the lasting badge (the tick over a finished find, the mess over a table: MarkerSizeOverhead, 64 from 46). In first person a
// head fills the screen, so the badge keeps its 58 px there and stays a little longer than before (1.9 s): bigger would crowd it.
//
// ROUND 4: A GRAMMAR, ONE SHAPE AND ONE SOUND PER MOMENT (7 Nov 2026; his D9 A of 1 Nov, unlocked by his 6 Nov picks). His words:
// "everything that we're doing for juice is just glittering stars" (N089); "I hate the way that it says 'Fixed, Perfect'. It
// just looks not appealing" (N041) and "It looks so ugly" (N135); on 6 Nov again, "I don't like the way it says fixed and
// perfect", and "There should be that wow feature, that wow moment." So each moment has its own shape, motion and sound
// (Grammar, below; JuiceCheck holds them apart), and none of them is the sparkle ring:
//   * FIXED: the device's own wake IS the moment. The words wait while the screen lights, the watch ticks or the shutter fires
//     (WakeBeat: DeviceWake's own timings); then a rubber stamp slams onto the job's ticket, "Fixed!" over the grade (FixedStamp),
//     the customer's head turns to the bench (their NpcSocial: no change to CustomerBrain), and the chime. No plate of words, no
//     sparkle ring. The "one ending" lock stands: it fires once, when the device is whole with every fault fixed; this is its
//     dressing. Counted (Finishes), told (OnFixed) and heard when the stamp comes; shown only while its close-up is still up.
//   * DONE: a device closed up with faults left gets the same stamp, "Done" over its grade, and what was missed stays a line
//     over the device (19 Oct's "Missed: wipe the crystal"); one way of ending a repair, two words ("Fixed!" would be untrue).
//   * A TABLE CLEARED (his n8 a): the cups gathered (a swoosh), into the return tray (FlyInto: they fly in, land with a clink and
//     sink), the wipe (WipeMote: an arc of pale streaks under his hand; Sheen: the wood gleams once). DirtyCup has the steps.
//   * A DRINK SERVED: steam curls off a hot cup (a drink in hand or under the nozzle until it goes cold; the served cup in their
//     hand and on their table for a while), and the till rings the pay on its own display (TillDisplay). The pay pop over them
//     and the bill flying to the jar stay ("Money: the bill to the jar stays"). 16 Nov 2026 (round 1, hole B4; the HUD lab's
//     07-paid-bill-in-flight: "+$12 +$3 tip" over the payer and "+$12" again over the till, one payment said twice): the
//     "+$X" pill that rose from the till (TillPop) is gone. ONE pill a payment, over the payer: it says all the payment is
//     (the pay, the tip, what Perfect would have paid), the bill flies from it to the jar, and the till's own display rings the
//     pay as it comes (TillDisplay, "PAID"), so "'+$5' on the till" is the till itself, not a second pill.
//   * A LESSON LEARNED: LessonCard (its own file): the picture, the sting, the green growing, then the line.
//   * A DEVICE LANDS ON THE TRAY: it hops once on the intake tray as it arrives, and a ding (Hop; N083: "a 5 cm watch on a
//     counter seen from the overhead camera is still 5 cm": a hop is seen where a size isn't).
// The sounds are JuiceSounds' (each borrowed from Audio's CC0 bank at its own pitch). Built in code, as before: no asset added.
//
// 29 NOV 2026: PROGRESS SHOWN AS IT IS EARNED (his words that night: "I want more attention to detail to be honest, not with the
// assets but with the mechanics of the overall game. It still lacks in feeling like a game or something that you can hold and see
// that you are progressing towards"; the reviewer's items 2 and 5). The game counted both things and showed neither. No rule
// changes: a review's points and a tip are what they were; only what is drawn.
//   * A REVIEW'S POINTS (Juice.ReviewPoints; SaveManager.RecordReview, the one place every customer's review passes, the guest
//     who stays on to drink included). "Loved it" is +2, "Liked it" +1, "Let down" -1, "Never again" -2 (ReputationRules.Points)
//     and no screen ever said so: the quest chip's "12 / 30" became "14 / 30" by itself. Now a small pill rises over that person,
//     in the pay pop's own shape: the HUD's star (HudArt.Star, the star row's own picture) and the signed points; the chip's dark
//     band with gold for a gain (the quest chip's own colours: the count it moves is in that gold), the sign's plum with plum-pink
//     for a loss (HudMoney: the till's colours when money leaves it). A picture and a number, no word. A review worth 0 pops
//     nothing. It takes the pay pop's place beside the head and never sits on it: while a pay pill is up over that person it
//     waits for it to go and follows by a short beat (ReviewBeat). From the roof it is drawn bigger and stays longer, as a badge
//     is (the 2 Nov rule above: 80 px to first person's 58); in first person someone behind the camera gets none.
//   * THE TIP'S REASON (Money). "+$45 +$9 tip" on one customer and "+$45 +$2 tip" on the next, with nothing to say why. The tip
//     is the pay times the patience the customer had left (CustomerBrain.ServeDrink, CompleteRepair: speedFraction), so the
//     pay pill now carries that customer's own patience ring at its right: the ticket's ring (HudArt.PatienceRing on its paper,
//     in the ticket's own colours: green, then gold, then red) filled to what was left at the hand-over. A picture, no word.
//     No tip: an empty ring. A payer who is not a customer (a lab's hand, the till check) has no patience and gets no ring.
//     ROUND 2, THE SAME NIGHT (the photo review's item 6: "a white ball", "a button", "a coin": the ring was a 36 px white disc
//     with a 3 px arc at the pill's end, an empty white dot on every plain drink sale, and at a real hand-back half under the
//     heart badge and the spoken line). Now it is a RING, no face: a faint track and a thick arc (PayRingStroke) drawn straight
//     on the pill's green, BETWEEN the money and the tip ("+$45", the ring, "+$9 tip": the ring is the tip's reason, so it
//     stands before it), and there is NO ring when there is no tip. Its arc wears the colours of the patience bar over that
//     customer's head (UiPins.ColourAt: the ticket's meter, brightened for the dark), because the ticket's own green and red are
//     made for paper and are lost on the pill's deep green (1.5 : 1).
//     ROUND 3, THE SAME NIGHT (the feedback lab's own failure: "in the frame the pixel at its middle is #F2A61C", the gold of
//     a star). THE PAY PILL STARTS RIGHT OF THE BADGE at either size now (it stood 84 px from the head whatever the badge's
//     size, so from the roof the 80 px heart lay on its amount: "+$31" read "31"), which is where a review's pill stands too.
//     A customer's own points wait for their money to go, so those two never met; but in that photo a real customer sitting
//     where the lab's stood (Tomas, "done and leaving" in the lab's banner) left his "+2" that second, and it lay on the pay
//     pill, on "+$45" and the ring. People stand close at a till: one pays as another leaves. So A REVIEW'S PILL IS KEPT CLEAR
//     of every badge and pay pill over anybody's head, each frame, and of the review pills placed before it: it is lifted just
//     over whatever it would lie on (the money first, the points over it: LiftClear, PillGap) and let down gently when that has
//     gone. A pay pill about to come (its beat after the face) is stood clear of already, so the points do not hop when it does.
// ---------------------------------------------------------------------------
[DefaultExecutionOrder(910)]
public sealed class Juice : MonoBehaviour
{
    /// <summary>The badges. Saved nowhere, so new ones go on the end.</summary>
    public enum Icon { Heart, Star, Cup, Tick, Dots, Cloud, Drop, Burst, Mess }

    const int PopCount = 16, SparkCount = 40, MarkerCount = 12;
    const float MarkerSize = 46f;
    const float EmoteLife = 1.9f, MoneyLife = 1.35f, WordsLife = 1.4f, SparkLife = .55f, BigSparkLife = .85f;
    const float IconSize = 58f, Rise = 46f;
    // 29 Nov 2026: a review's points pill, in first person (reference pixels): its height (the pay pill's own 46), its star, its
    // number, its pads. From the roof all of it is drawn bigger by the badges' own ratio (ReviewScaleOverhead: 80 to 58).
    const float ReviewHeight = 46f, ReviewStar = 30f, ReviewText = 32f, ReviewPad = 12f, ReviewGap = 6f;
    /// <summary>29 Nov 2026: how much bigger a review's pill is from the roof, and how long it stays there and in first person.</summary>
    public const float ReviewScaleOverhead = EmoteSizeOverhead / EmoteSizeFirstPerson, ReviewLifeOverhead = 2f, ReviewLifeFirstPerson = 1.5f;
    /// <summary>29 Nov 2026 (labs): a review's number as written, in first person and from the roof (reference pixels).</summary>
    public const float ReviewTextFirstPerson = ReviewText, ReviewTextOverhead = ReviewText * ReviewScaleOverhead;
    /// <summary>29 Nov 2026: a review's pill comes this long after the review (with nothing to wait for), and this long after a pay
    /// pill over the same person has gone (it never sits on the money).</summary>
    public const float ReviewLead = .3f, ReviewBeat = .1f;
    /// <summary>29 Nov 2026 (round 3): the space kept between a review's pill and a badge, a pay pill or another review's pill it
    /// is lifted over (reference pixels); how soon a pay pill still to come is stood clear of (seconds); how fast a lifted pill
    /// comes down once what it stood over has gone (reference pixels a second).</summary>
    public const float PillGap = 8f, PillLooksAhead = .6f, PillSettle = 260f;
    /// <summary>29 Nov 2026 (round 2): the patience ring on the pay pill, between the money and the tip: how wide it is, how thick
    /// its stroke (the ticket's 52 px ring has 4.5: this one is thicker for its size, to read at a glance), and the space kept on
    /// each side of it (reference pixels).</summary>
    public const float PayRingSize = 30f, PayRingStroke = 5.5f, PayRingGap = 9f;
    /// <summary>From above (2 Nov 2026, a4): a badge over a head is this big and stays this long; the lasting badge this big.</summary>
    public const float EmoteSizeOverhead = 80f, EmoteLifeOverhead = 2.4f, MarkerSizeOverhead = 64f;
    /// <summary>In first person: as they were (the head fills the screen), the badge a little longer-lived than before (1.5 s).</summary>
    public const float EmoteSizeFirstPerson = IconSize, EmoteLifeFirstPerson = EmoteLife, MarkerSizeFirstPerson = MarkerSize;
    // What was missed is read slowly (19 Oct): its line over the device stays up longer than a word, and so does the pay pop when
    // it says what Perfect would have paid. (The ending's own words are the stamp's now: FixedStamp.Life.)
    const float TogetherToldLife = 2.8f, MoneyToldLife = 2.4f;
    // When the device wakes in the same frame as "Fixed!" (a device never opened: its last task is the end), the device
    // speaks first, with its own parts, and the stamp comes once it has (WakeBeat; this for a device with no wake).
    const float WakeLead = .3f;
    // Round 4: a device that woke earlier (opened: it woke at its last seat) is finished by its last screw; the stamp comes this
    // long after, so the screw's own click is heard first. And the chime comes this long after the stamp's thwack.
    const float SettleBeat = .2f, ChimeAfterStamp = .1f;

    static Juice instance;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        instance = null;
        nextMarker = 0;
        view = null;
        LastWords = "";
        LastWordsAt = -1f;
        LastWordsSecondLine = "";
        LastMoneySecondLine = "";
        LastWordsPoint = Vector3.zero;
        LastWordsContrast = 0f;
        DustPuffs = 0;
        Gleams = 0;
        Finishes = 0;
        Wakes = 0;
        OnFixed = null;
        moments.Clear();
        MoneyPills = 0;
        TrayHops = 0;
        LastHopped = null;
        HeadTurns = 0;
        LastHeadTurned = null;
        WipeMotes = 0;
        Sheens = 0;
        Flights = 0;
        WispsMade = 0;
        LabSteamOff = false;
        BigSparkles = 0;
        WordsSaid = 0;
        LastWakeAt = LastEndingAt = -1f;
        ReviewPops = 0;
        ReviewPopsUnseen = 0;
        LastReviewPoints = 0;
        LastPayRing = -1f;
    }

    /// <summary>
    /// A repair at the bench has just ended ("Fixed!" is going up over the device, face up): once a repair, with its job.
    /// For whatever reacts to the moment (the room, 12 Oct: "nobody turns ... when a 'Fixed!' goes off at the repair bar").
    /// </summary>
    public static event System.Action<JobBase> OnFixed;

    // 26 Oct 2026 (HUD 3): the pay pop is where a payment is earned; the HUD's jar (HudMoney) flies the bill from it. Raised
    // by Money() with the payer, the amounts and the pop's delay (it appears that long after the call).
    public static event System.Action<Transform, int, int, float> Paid;

    sealed class Pop
    {
        public RectTransform root;
        public Image image, chip;
        public TextMeshProUGUI text;
        public CanvasGroup group;
        public bool active, pinned;
        public Transform who;          // pinned over this person's head, or
        public Vector3 point;          // at this point in the world
        public Vector2 offset;         // reference pixels from where it's pinned
        public float born, life;
        public bool clamp;             // words: kept inside the screen (a device zoomed in fills it)
        public bool bench;             // popped at a point while the close-up was up: it goes when the close-up does (1 Nov)
        // 29 Nov 2026: a picture ON the chip (a review's star; the pay pill's patience ring: its track, and its arc on it).
        public Image mark, ringFill;
        public int points;             // a review's pill: its signed points (0: not one)
        public float ring = -1f;       // a pay pill's patience ring: its fill, 0 to 1 (under 0: no ring)
        public int amountChars;        // a pay pill with a ring: how many of its words' first letters are the money ("+$45": 4)
        public float lift;             // a review's pill: how far it is lifted to stand clear of a badge or a pill (round 3)
    }

    sealed class Spark
    {
        public RectTransform root;
        public Image image;
        public bool active;
        public Vector3 point;
        public Vector2 velocity, offset;
        public float born, life, spin, size;
        public float gravity;          // screen pixels per second squared, downward when negative (a spark falls, dust rises)
        public bool soft;              // a dust mote: the soft disc, fading out rather than shrinking to a point
        public bool bench;             // thrown while the close-up was up (not a badge's burst): it goes when the close-up does
    }

    // A badge that stays where it's put until it's taken down (Mark, Unmark).
    sealed class Marker
    {
        public RectTransform root;
        public Image image;
        public CanvasGroup group;
        public bool active;
        public int id;
        public Vector3 point;
        public float born;
    }

    readonly Pop[] pops = new Pop[PopCount];
    readonly Spark[] sparks = new Spark[SparkCount];
    readonly Marker[] markers = new Marker[MarkerCount];
    static int nextMarker;
    Canvas canvas;
    RectTransform canvasRect;
    Camera cam;
    ItemInspector inspector;
    JobBase watched;
    bool watchedDone, watchedTogether, watchedFinished, hidden;
    bool benchOpen;   // the close-up was up at the last look (1 Nov: what it popped goes when it closes)
    float nextInspectorLook;
    // A repair finished lying on its face: its ending waits for the device to turn face up (ShowFace), a moment at most.
    JobBase finishing;
    float finishingDelay, finishingBy, finishingSince;


    /// <summary>The last words popped (for checks; plain, without the colour tags), and when (UiClock).</summary>
    public static string LastWords { get; private set; } = "";
    public static float LastWordsAt { get; private set; } = -1f;
    /// <summary>The second line under the last words, plain ("Missed: wipe the crystal"), or "" (checks).</summary>
    public static string LastWordsSecondLine { get; private set; } = "";
    /// <summary>The last pay pop's second line, plain ("Perfect pays $94"), or "" (checks).</summary>
    public static string LastMoneySecondLine { get; private set; } = "";
    /// <summary>Where in the world the last words were pinned (checks: "Fixed!" over the device's face, not its back).</summary>
    public static Vector3 LastWordsPoint { get; private set; }
    /// <summary>The last words' contrast with their plate, as WCAG reckons it (the plate over white, its worst case; checks).</summary>
    public static float LastWordsContrast { get; private set; }
    /// <summary>How many puffs of dust have gone up (checks).</summary>
    public static int DustPuffs { get; private set; }
    /// <summary>How many gleams have swept (checks).</summary>
    public static int Gleams { get; private set; }
    /// <summary>How many times the repair's one ending ("Fixed!") has fired (checks: once a repair).</summary>
    public static int Finishes { get; private set; }
    /// <summary>How many times a device at the bench has woken (its last task done; checks).</summary>
    public static int Wakes { get; private set; }

    /// <summary>The close-up's words up now: its stamp ("Fixed! · Perfect", "Done · Good": Round 4) and any word pop over the
    /// device (the missed step); checks: none once it closes, 1 Nov.</summary>
    public static int BenchWordsUp
    {
        get
        {
            int n = FixedStamp.BenchShowing ? 1 : 0;
            if (instance != null) foreach (Pop p in instance.pops) if (p != null && p.active && p.bench) n++;
            return n;
        }
    }

    // ================================================================== Round 4: the grammar, by name (JuiceCheck holds it)

    /// <summary>The juice's moments by name (the grammar's rows; JuiceCheck counts each and holds them apart).</summary>
    public const string MomentFixed = "Fixed", MomentDone = "Done", MomentGathered = "Cups gathered", MomentAtTheTray = "Cups at the tray",
                        MomentWiped = "Table wiped", MomentServed = "Drink served", MomentLesson = "Lesson learned", MomentLanded = "Device on the tray";

    /// <summary>One row of the grammar: a moment, its shape, its motion and its sounds (D9 A: "no two rows alike").</summary>
    public sealed class Row
    {
        public readonly string moment, shape, motion;
        public readonly string[] sounds;
        public Row(string moment, string shape, string motion, params string[] sounds) { this.moment = moment; this.shape = shape; this.motion = motion; this.sounds = sounds; }
    }

    /// <summary>The juice grammar (Round 4, D9 A): what each moment looks like, how it moves and what it sounds like.</summary>
    public static readonly Row[] Grammar =
    {
        new Row(MomentFixed, "the device's own wake, then a stamp on its ticket: Fixed! over the grade", "the stamp slams down (1.55x to 1) and settles; the owner's head turns", JuiceSounds.Stamp, "repair.fixed"),
        new Row(MomentDone, "a stamp on its ticket: Done over the grade; what was missed over the device", "the stamp slams down, softer", JuiceSounds.Stamp, "repair.ready"),
        new Row(MomentGathered, "the table's cups as a stack in Ace's hand; a spill where each stood", "into the hand", JuiceSounds.Gather),
        new Row(MomentAtTheTray, "the stack into the machine's return tray", "a short arc in, then sinking", JuiceSounds.Return),
        new Row(MomentWiped, "a wipe arc of pale streaks across the table; the wood's sheen", "under the hand as the hold fills, then back once", JuiceSounds.Wipe),
        new Row(MomentServed, "steam off the hot cup; the till's own display rings the pay", "wisps curling up; the till's figures counting up", JuiceSounds.DrinkHandOver, "money.paid"),
        new Row(MomentLesson, "the lesson card: the skill's picture, its name, the green growing", "a spring in, held, then down to the notebook", JuiceSounds.Lesson),
        new Row(MomentLanded, "the device on the intake tray", "one hop and a settle", JuiceSounds.TrayLand),
    };

    static readonly Dictionary<string, int> moments = new Dictionary<string, int>(System.StringComparer.Ordinal);

    /// <summary>A moment of the grammar happened (counted, for JuiceCheck: one effect per moment, by name).</summary>
    public static void Moment(string moment)
    {
        if (string.IsNullOrEmpty(moment)) return;
        moments[moment] = MomentCount(moment) + 1;
    }

    /// <summary>Times <paramref name="moment"/> has happened this session.</summary>
    public static int MomentCount(string moment) => moment != null && moments.TryGetValue(moment, out int n) ? n : 0;

    /// <summary>Pay pops made this session (16 Nov 2026, hole B4: one a payment, over the payer; checks).</summary>
    public static int MoneyPills { get; private set; }

    /// <summary>
    /// How many pills up now say "+$<paramref name="amount"/>" (16 Nov 2026, hole B4; checks): every pop whose words start with
    /// it, whoever made it, so a second pill for one payment is counted however it came. One payment: 1.
    /// </summary>
    public static int MoneyPillsUp(int amount)
    {
        if (instance == null) return 0;
        string said = "+$" + amount;
        int n = 0;
        foreach (Pop p in instance.pops)
        {
            if (p == null || !p.active || p.text == null || !p.text.enabled) continue;
            string t = p.text.text ?? "";
            if (t.StartsWith(said, System.StringComparison.Ordinal) && (t.Length == said.Length || !char.IsDigit(t[said.Length]))) n++;
        }
        return n;
    }
    /// <summary>Devices that hopped on landing on the intake tray, and the last one.</summary>
    public static int TrayHops { get; private set; }
    public static JobBase LastHopped { get; private set; }
    /// <summary>Owners whose head turned to the bench at their repair's stamp, and the last one.</summary>
    public static int HeadTurns { get; private set; }
    public static CustomerBrain LastHeadTurned { get; private set; }
    /// <summary>The wipe's streaks drawn, the wood's sheens, the flights into the tray, the wisps of steam made.</summary>
    public static int WipeMotes { get; private set; }
    public static int Sheens { get; private set; }
    public static int Flights { get; private set; }
    public static int WispsMade { get; private set; }
    /// <summary>Big sparkle rings thrown this session (Round 4: a repair's ending throws none; JuiceCheck holds it at none).</summary>
    public static int BigSparkles { get; private set; }
    /// <summary>Words popped on the dark plate this session (Round 4: the one ending pops none; its words are the stamp's).</summary>
    public static int WordsSaid { get; private set; }
    /// <summary>When the last device at the bench woke, and when its repair was found finished (UiClock; -1 before): the stamp
    /// comes a beat after both (checks: "the stamp after the wake").</summary>
    public static float LastWakeAt { get; private set; } = -1f;
    public static float LastEndingAt { get; private set; } = -1f;

    // The words' plate: the skin's band behind text over the world (the HUD's own dark), so a word reads over a lit white
    // screen, the yellow cloth, the blue mat or the oak alike. The words keep their colour.
    static readonly Color Plate = UiSkin.Band;
    static readonly Color FixedColour = new Color(.62f, 1f, .7f, 1f);

    // ================================================================== what game code calls

    /// <summary>A badge pops up over <paramref name="who"/>'s head and floats off.</summary>
    public static void Emote(Transform who, Icon icon)
    {
        if (who == null || !Application.isPlaying) return;
        Juice j = Ensure();
        if (j == null) return;
        // One badge over a head at a time: a newer one takes the older one's place.
        foreach (Pop p in j.pops)
            if (p.active && p.who == who && p.image.enabled) p.active = false;
        Pop pop = j.Take();
        pop.image.enabled = true;
        pop.image.sprite = BadgeOf(icon);
        pop.chip.enabled = false;
        pop.text.enabled = false;
        // 2 Nov 2026 (a4): bigger and longer-lived from above, where a head is a few pixels.
        float size = EmoteSizeNow;
        pop.root.sizeDelta = new Vector2(size, size);
        j.Show(pop, who, Vector3.zero, Vector2.zero, EmoteLifeNow);
        Sfx.Play("juice.emote", who.position, .6f);
        // A heart or a star throws a tiny burst of its colour as it lands (round the badge's middle).
        if (icon == Icon.Heart || icon == Icon.Star)
            j.Burst(Barks.HeadPointOf(who), new Vector2(0f, size * .5f), icon == Icon.Heart ? HeartColour : StarColour);
    }

    /// <summary>
    /// The badge over <paramref name="who"/>'s head goes now (9 Nov 2026, the director's run 3: the red burst stayed over Grace after
    /// she was reassured, her "That helps, dear." drawn across it): the mood it showed is over.
    /// </summary>
    public static void Unemote(Transform who)
    {
        if (who == null || instance == null) return;
        foreach (Pop p in instance.pops)
            if (p.active && p.who == who && p.image.enabled) p.active = false;
    }

    // ---- the view (2 Nov 2026, a4): from above the badges are bigger; found through Ace's hands, once he is in the scene ----
    static CafeViewMode view;

    /// <summary>The overhead view is on the screen (no view found: as from above, the badges' usual case).</summary>
    public static bool Overhead
    {
        get
        {
            if (view == null)
            {
                PlayerCarry carry = PlayerCarry.Instance;
                if (carry != null) view = carry.GetComponent<CafeViewMode>();
            }
            return view == null || view.OverheadShown;
        }
    }

    /// <summary>A badge over a head, as it would be made now: its size (reference pixels) and how long it stays (seconds).</summary>
    public static float EmoteSizeNow => Overhead ? EmoteSizeOverhead : EmoteSizeFirstPerson;
    public static float EmoteLifeNow => Overhead ? EmoteLifeOverhead : EmoteLifeFirstPerson;
    /// <summary>A lasting badge's size now (reference pixels).</summary>
    public static float MarkerSizeNow => Overhead ? MarkerSizeOverhead : MarkerSizeFirstPerson;

    /// <summary>
    /// "+$<paramref name="amount"/>" pops over <paramref name="who"/> as they pay (with "+$tip tip"), and floats up. It
    /// comes a beat after their face (the badge lands first, the money a moment later, above and to the side, so the two
    /// don't crowd: Mansoor, 8 Oct, "they look a little clustered when they both come at the same time").
    /// </summary>
    public static void Money(Transform who, int amount, int tip = 0, float delay = .45f, JobBase repair = null)
    {
        if (who == null || amount + tip <= 0 || !Application.isPlaying) return;
        Juice j = Ensure();
        if (j == null) return;
        Pop pop = j.Take();
        pop.image.enabled = false;
        pop.text.enabled = true;
        // In a chip of the brand's green: the money's colour everywhere now (the cash stack's pop is the same chip). Under it,
        // when the repair was handed back below Perfect, what Perfect would have paid (19 Oct; the header).
        string more = PerfectPays(who, amount, repair);
        LastMoneySecondLine = more;
        // 29 Nov 2026 (the header: the tip's reason; round 2: a ring, between the money and the tip, and only with a tip): the
        // payer's own patience as they pay (read here, before the hand-over's own bump: at both hand-overs PatienceFraction is
        // the tip rule's speedFraction, patienceLeft over serviceMax). No tip, or not a customer: no ring, the pill as it was.
        CustomerBrain payer = tip > 0 ? who.GetComponent<CustomerBrain>() : null;
        float ring = payer != null ? Mathf.Clamp01(payer.PatienceFraction) : -1f;
        LastPayRing = ring;
        string money = $"+${amount}";
        string gap = ring >= 0f ? $"<space={PayRingGap * 2f + PayRingSize:0}>" : "  ";   // the ring's own room in the line
        string first = tip > 0 ? $"{money}{gap}<size=72%><color={TipColour}>+${tip} tip</color></size>" : money;
        pop.text.text = first + (more.Length > 0 ? $"\n<size=75%><color={TipColour}>{more}</color></size>" : "");
        pop.text.fontSize = 32f;
        pop.text.color = UiSkin.Paper;
        pop.text.alignment = TextAlignmentOptions.Center;
        // (The parts are measured first and the label's own words last, so it is left laid out for what it says.)
        float moneyWide = ring >= 0f ? pop.text.GetPreferredValues(money, 999f, 999f).x : 0f;
        Vector2 firstLine = ring >= 0f && more.Length > 0 ? pop.text.GetPreferredValues(first, 999f, 999f) : Vector2.zero;
        Vector2 words = pop.text.GetPreferredValues(pop.text.text, 999f, 999f);
        float wide = Mathf.Ceil(words.x) + 30f, tall = more.Length > 0 ? Mathf.Ceil(words.y) + 16f : 46f;
        pop.root.sizeDelta = new Vector2(wide, tall);
        if (ring >= 0f)
        {
            // The pay's row is centred on the pill: where it starts, and its middle from the pill's top (the pill's own middle, or
            // the first line's when "Perfect pays" is under it). The ring's middle is its gap's middle, just after the money.
            float lineWide = more.Length > 0 ? firstLine.x : words.x;
            float row = more.Length > 0 ? (tall - words.y) * .5f + firstLine.y * .5f : tall * .5f;
            RingOn(pop, ring, (wide - lineWide) * .5f + moneyWide + PayRingGap + PayRingSize * .5f, row);
            pop.amountChars = money.Length;
        }
        pop.chip.enabled = true;
        // 26 Oct 2026 (HUD 3): the deep green, not the brand green: M2 measured "+$3 tip" in gold on the brand green at 4.28:1
        // (a fail under 26 px); on the deep green it is 6.9:1, and "+$12" goes from 4.53 to 7.3:1.
        pop.chip.color = UiSkin.BrandDeep;
        // Round 3 (as on the Mac since the lead's edit of 30 Nov): just right of the badge over the head at either size (it was 84
        // px from the head whatever the badge's size: from the roof the 80 px heart lay on the amount). A review's pill, which
        // stands in the same place, is kept clear of it (LiftClear).
        j.Show(pop, who, Vector3.zero, new Vector2(EmoteSizeNow * .5f + 6f + wide * .5f, 34f), more.Length > 0 ? MoneyToldLife : MoneyLife);
        pop.born += Mathf.Max(0f, delay);
        MoneyPills++;
        Paid?.Invoke(who, amount, tip, Mathf.Max(0f, delay));   // 26 Oct 2026 (HUD 3): the HUD's jar flies the bill from here
        // Round 4 (D9 A: "Drink served: steam curls off the cup ... '+$5' on the till"): a drink's pay (a repair's names its job):
        // their cup steams for a while, and the till rings the pay on its own display (TillDisplay hears Paid). 16 Nov 2026 (round
        // 1, hole B4): no second "+$X" pill over the till any more; this one is the payment's only pill (the header).
        if (repair == null)
        {
            j.Served(who);
            Moment(MomentServed);
        }
    }

    /// <summary>
    /// "Perfect pays $94" for a repair paid below Perfect, else "". The repair is <paramref name="repair"/> when the caller
    /// says, else the payer's own job (CustomerBrain.ActiveJob) when it is a repair whose graded pay is exactly
    /// <paramref name="amount"/> (a drink paid for while a repair is on the bench is never mistaken for it: Grace's latte).
    /// </summary>
    public static string PerfectPays(Transform who, int amount, JobBase repair = null)
    {
        JobBase job = repair;
        if (job == null && who != null)
        {
            CustomerBrain brain = who.GetComponent<CustomerBrain>();
            job = brain != null ? brain.ActiveJob : null;
            if (job != null && Mathf.RoundToInt(job.Payout * JobBase.PayMultiplier(job.Grade)) != amount) job = null;
        }
        if (job == null || !(job is RepairJob) || job.Payout <= 0 || job.Grade == JobGrade.Perfect) return "";
        int perfect = Mathf.RoundToInt(job.Payout * JobBase.PayMultiplier(JobGrade.Perfect));
        return perfect > amount ? $"Perfect pays ${perfect}" : "";
    }

    static readonly string TipColour = UiSkin.HexOf(UiSkin.GoldSoft);
    static readonly Color HeartColour = new Color(.91f, .31f, .36f), StarColour = UiSkin.Gold;

    // ================================================================== 29 Nov 2026: the tip's ring, a review's points (the header)

    /// <summary>The pay pill's ring's colour for this much patience: the patience bar's over a customer's head (UiPins.ColourAt:
    /// the ticket's meter, green, then gold, then red, brightened for the dark), and its faint track on the pill's green.</summary>
    public static Color PayRingColour(float patience) => UiPins.ColourAt(patience);
    public static readonly Color PayRingTrack = new Color(1f, 1f, 1f, .22f);

    // The patience ring on a pay pill (round 2): a ring with no face, its faint track and its arc on the pill's own green,
    // emptying clockwise from the top as the ticket's does; its middle <fromLeft> in from the pill's left edge and <rowFromTop>
    // down from its top (the gap the pay's words keep for it, between the money and the tip).
    static void RingOn(Pop pop, float left, float fromLeft, float rowFromTop)
    {
        Sprite art = HudArt.Ring((int)PayRingSize, PayRingStroke);
        RectTransform track = pop.mark.rectTransform;
        track.anchorMin = track.anchorMax = new Vector2(0f, 1f);
        track.pivot = new Vector2(.5f, .5f);
        track.sizeDelta = new Vector2(PayRingSize, PayRingSize);
        track.anchoredPosition = new Vector2(fromLeft, -rowFromTop);
        pop.mark.sprite = art;
        pop.mark.color = PayRingTrack;
        pop.mark.enabled = true;
        pop.ringFill.sprite = art;
        pop.ringFill.fillAmount = left;
        pop.ringFill.color = PayRingColour(left);
        pop.ringFill.enabled = left > 0f;
        pop.ring = left;
    }

    /// <summary>The last pay pill's patience ring: its fill, 0 to 1; under 0 when it had none (the payer was no customer). Labs.</summary>
    public static float LastPayRing { get; private set; } = -1f;

    /// <summary>
    /// The newest pay pill over <paramref name="who"/> that wears a patience ring (labs): the ring's fill as drawn, its arc's
    /// colour, the ring and the whole pill on the screen (pixels from the bottom left), where the money's last letter ends and
    /// the tip's first begins as TextMesh Pro drew them (screen x: the ring is to stand between the two), and whether the pill is
    /// drawn yet (a pay pill comes a beat after the call). False: no such pill is up.
    /// </summary>
    public static bool PayRingOver(Transform who, out float fill, out Color colour, out Rect ringOnScreen, out Rect pillOnScreen,
        out float moneyRight, out float tipLeft, out bool drawn)
    {
        fill = 0f;
        colour = Color.clear;
        ringOnScreen = pillOnScreen = Rect.zero;
        moneyRight = tipLeft = 0f;
        drawn = false;
        if (instance == null || who == null) return false;
        Pop newest = null;
        foreach (Pop p in instance.pops)
            if (p != null && p.active && p.who == who && p.ring >= 0f && (newest == null || p.born > newest.born)) newest = p;
        if (newest == null) return false;
        fill = newest.ringFill.enabled ? newest.ringFill.fillAmount : 0f;
        colour = newest.ringFill.color;
        ringOnScreen = HudCorners.ScreenRectOf(newest.mark.rectTransform);
        pillOnScreen = HudCorners.ScreenRectOf(newest.root);
        drawn = UiClock.Now >= newest.born && newest.group.alpha > .5f;
        // The pay's row as drawn: the money's letters are the words' first (amountChars), the tip's come after the ring's gap.
        newest.text.ForceMeshUpdate();
        TMP_TextInfo info = newest.text.textInfo;
        float right = float.NegativeInfinity, next = float.PositiveInfinity;
        for (int i = 0; i < info.characterCount && i < info.characterInfo.Length; i++)
        {
            TMP_CharacterInfo ch = info.characterInfo[i];
            if (!ch.isVisible || ch.lineNumber != 0) continue;
            if (ch.index < newest.amountChars) right = Mathf.Max(right, newest.text.transform.TransformPoint(ch.topRight).x);
            else next = Mathf.Min(next, newest.text.transform.TransformPoint(ch.bottomLeft).x);
        }
        if (!float.IsInfinity(right)) moneyRight = right;
        if (!float.IsInfinity(next)) tipLeft = next;
        return true;
    }

    /// <summary>
    /// A review's points pop over <paramref name="who"/> as it is recorded (the header): the HUD's star and "+2", "+1", "−1" or
    /// "−2". Nothing for 0. It waits for a pay pill over the same person to go, and follows it by a short beat. In first person,
    /// nothing for someone behind the camera.
    /// </summary>
    public static void ReviewPoints(Transform who, int points)
    {
        if (who == null || points == 0 || !Application.isPlaying) return;
        Juice j = Ensure();
        if (j == null) return;
        bool overhead = Overhead;
        if (!overhead && j.BehindTheCamera(who)) { ReviewPopsUnseen++; return; }
        // After the money: while a pay pill is up (or about to come) over this person, the points wait for it to go. An older
        // points pill over the same head gives way to this one.
        float at = UiClock.Now + ReviewLead;
        foreach (Pop p in j.pops)
        {
            if (!p.active || p.who != who) continue;
            if (p.points != 0) p.active = false;
            else if (p.chip.enabled) at = Mathf.Max(at, p.born + p.life + ReviewBeat);
        }
        Pop pop = j.Take();
        float k = overhead ? ReviewScaleOverhead : 1f;
        bool gain = points > 0;
        Color ink = gain ? UiSkin.Gold : HudMoney.PlumPink;
        pop.image.enabled = false;
        pop.text.enabled = true;
        pop.text.text = (gain ? "+" : "\u2212") + Mathf.Abs(points);   // a true minus, as the sign's receipt prints one (HudMoney)
        pop.text.fontSize = ReviewText * k;
        pop.text.color = ink;
        pop.text.alignment = TextAlignmentOptions.Left;
        float wide = Mathf.Ceil(pop.text.GetPreferredValues(pop.text.text, 999f, 999f).x);
        float star = ReviewStar * k, lead = ReviewPad * k + star + ReviewGap * k;
        pop.root.sizeDelta = new Vector2(lead + wide + (ReviewPad + 2f) * k, ReviewHeight * k);
        pop.text.rectTransform.offsetMin = new Vector2(lead, 0f);
        pop.chip.enabled = true;
        pop.chip.color = gain ? Plate : HudMoney.Plum;
        RectTransform picture = pop.mark.rectTransform;
        picture.anchorMin = picture.anchorMax = new Vector2(0f, .5f);
        picture.pivot = new Vector2(0f, .5f);
        picture.sizeDelta = new Vector2(star, star);
        picture.anchoredPosition = new Vector2(ReviewPad * k, 0f);
        pop.mark.sprite = HudArt.Star();
        pop.mark.color = ink;
        pop.mark.enabled = true;
        // Beside the head, clear of the badge over it at either size (the pay pill's own side and height).
        j.Show(pop, who, Vector3.zero, new Vector2(EmoteSizeNow * .5f + 6f + pop.root.sizeDelta.x * .5f, 34f), overhead ? ReviewLifeOverhead : ReviewLifeFirstPerson);
        pop.born = at;
        pop.points = points;
        ReviewPops++;
        LastReviewPoints = points;
    }

    // The head of <who> is behind the camera on the screen now (first person: Ace has his back to them).
    bool BehindTheCamera(Transform who)
    {
        if (cam == null || !cam.isActiveAndEnabled) cam = Camera.main;
        return cam != null && cam.WorldToScreenPoint(Barks.HeadPointOf(who)).z <= 0f;
    }

    /// <summary>Review pills made this session; those not made because their person was behind the first-person camera; and the
    /// last one's points (labs).</summary>
    public static int ReviewPops { get; private set; }
    public static int ReviewPopsUnseen { get; private set; }
    public static int LastReviewPoints { get; private set; }

    /// <summary>
    /// The review's points pill over <paramref name="who"/> (labs): what it says, plainly ("+2", "-1": a hyphen for the minus),
    /// the pill and its star on the screen (pixels from the bottom left), its number's size as drawn (pixels), how long it was
    /// given (seconds), and whether it is drawn yet (it follows a pay pill). False: none is up or waiting over them.
    /// </summary>
    public static bool ReviewPointsOver(Transform who, out string said, out Rect pillOnScreen, out Rect starOnScreen, out float textPixels, out float life, out bool drawn)
    {
        said = "";
        pillOnScreen = starOnScreen = Rect.zero;
        textPixels = life = 0f;
        drawn = false;
        if (instance == null || who == null) return false;
        foreach (Pop p in instance.pops)
        {
            if (p == null || !p.active || p.who != who || p.points == 0) continue;
            float scale = instance.canvas.scaleFactor > 0f ? instance.canvas.scaleFactor : 1f;
            said = (p.points > 0 ? "+" : "-") + Mathf.Abs(p.points);
            pillOnScreen = HudCorners.ScreenRectOf(p.root);
            starOnScreen = HudCorners.ScreenRectOf(p.mark.rectTransform);
            textPixels = p.text.fontSize * p.root.localScale.x * scale;
            life = p.life;
            drawn = UiClock.Now >= p.born && p.group.alpha > .5f;
            return true;
        }
        return false;
    }

    /// <summary>How far the review's points pill over <paramref name="who"/> is lifted now to stand clear of a badge or another pill
    /// (labs, round 3; reference pixels; 0: it stands beside the head, or none is up).</summary>
    public static float ReviewPillLift(Transform who)
    {
        if (instance == null || who == null) return 0f;
        foreach (Pop p in instance.pops)
            if (p != null && p.active && p.who == who && p.points != 0) return p.lift;
        return 0f;
    }

    /// <summary>The colours of the review's points pill over <paramref name="who"/> as drawn (labs): its chip's, and its star's and
    /// number's (one ink). False: none is up or waiting over them.</summary>
    public static bool ReviewPillColours(Transform who, out Color chip, out Color ink)
    {
        chip = ink = Color.clear;
        if (instance == null || who == null) return false;
        foreach (Pop p in instance.pops)
        {
            if (p == null || !p.active || p.who != who || p.points == 0) continue;
            chip = p.chip.color;
            ink = p.text.color == p.mark.color ? p.text.color : Color.clear;   // the star and the number are to be one colour
            return true;
        }
        return false;
    }

    /// <summary>The badge over <paramref name="who"/>'s head on the screen as drawn now (labs, round 2: the tip's ring is to stand
    /// clear of the heart at a hand-back). False: none is up.</summary>
    public static bool BadgeOver(Transform who, out Rect onScreen)
    {
        onScreen = Rect.zero;
        if (instance == null || who == null) return false;
        foreach (Pop p in instance.pops)
        {
            if (p == null || !p.active || p.who != who || !p.image.enabled || UiClock.Now < p.born) continue;
            onScreen = HudCorners.ScreenRectOf(p.root);
            return true;
        }
        return false;
    }

    /// <summary>The pay pill over <paramref name="who"/> on the screen and how solid it is drawn now, 0 to 1 (labs: a review's
    /// pill never sits on it). False: none is up over them.</summary>
    public static bool PayPillOver(Transform who, out Rect onScreen, out float alpha)
    {
        onScreen = Rect.zero;
        alpha = 0f;
        if (instance == null || who == null) return false;
        foreach (Pop p in instance.pops)
        {
            if (p == null || !p.active || p.who != who || p.points != 0 || !p.chip.enabled) continue;
            onScreen = HudCorners.ScreenRectOf(p.root);
            alpha = UiClock.Now >= p.born ? p.group.alpha : 0f;
            return true;
        }
        return false;
    }

    /// <summary>A word pops at <paramref name="point"/> and floats up ("New part"), on the dark plate.</summary>
    public static void Words(Vector3 point, string words, Color colour)
    {
        if (string.IsNullOrEmpty(words) || !Application.isPlaying) return;
        Juice j = Ensure();
        if (j == null) return;
        j.Say(point, words, words, colour, 40f, WordsLife, 0f);
    }

    /// <summary>
    /// The repair's one ending (playtest 4; Round 4's dressing, D9 A): <paramref name="delay"/> seconds from now (the device's
    /// wake first), the stamp ("Fixed!" over the grade) at <paramref name="wordsAt"/> (a point: no ticket), the chime. No
    /// sparkle ring. Counted in <see cref="Finishes"/> when it comes. (<paramref name="centre"/>: the device's middle, kept for
    /// the callers; the stamp needs only where to land.)
    /// </summary>
    /// <summary>
    /// Call 3 (9 Nov 2026, run 3's photo 16: "Fixed! · Good" stamped on a camera whose dust had just been wiped): the dust came off
    /// AFTER the finish, so the same stamp comes down again on the ticket, now "Perfect", with the fixed chime; the words labs read
    /// follow. No owner turn, no second moment: the repair ended once.
    /// </summary>
    public static void Regraded(JobBase job)
    {
        if (!Application.isPlaying || job == null) return;
        Juice j = Ensure();
        if (j == null) return;
        Vector3 wordsAt = j.Above(job.gameObject);
        bool up = j.inspector != null && ReferenceEquals(j.inspector.FocusedItem, job);
        if (up) FixedStamp.Slam(job, FixedWord, job.Grade, wordsAt, .85f);
        Sfx.Play2DLater("repair.fixed", up ? FixedStamp.ThwackSeconds + ChimeAfterStamp : 0f);
        LastWords = FixedWord + " · " + job.Grade;
        LastWordsSecondLine = "";
        LastWordsAt = UiClock.Now;
        LastWordsPoint = wordsAt;
        LastWordsContrast = FixedStamp.ContrastOf(job.Grade);
        Regrades++;
    }

    /// <summary>How many finished repairs were stamped again as their dust came off (labs).</summary>
    public static int Regrades { get; private set; }

    public static void FixedMoment(Vector3 centre, Vector3 wordsAt, JobGrade grade, float delay = 0f)
    {
        if (!Application.isPlaying) return;
        Juice j = Ensure();
        if (j == null) return;
        j.Queue(new Ending { fixedOne = true, grade = grade, wordsAt = wordsAt, atPoint = true, shown = true, due = UiClock.Now + Mathf.Max(0f, delay) });
    }

    /// <summary>
    /// A device closed up with faults left (playtest 4; Round 4): the stamp says "Done" over the grade it would go back at, and
    /// what was missed stays a line over it at <paramref name="wordsAt"/> ("Missed: wipe the crystal", 19 Oct), with the softer
    /// chime and no sparkle: not an ending ("Fixed!" fires only when every fault is fixed). The stamp lands at the point (no ticket).
    /// </summary>
    public static void BackTogether(Vector3 wordsAt, JobGrade grade, string missed = null)
    {
        if (!Application.isPlaying) return;
        Juice j = Ensure();
        if (j == null) return;
        j.Queue(new Ending { fixedOne = false, grade = grade, missed = missed, wordsAt = wordsAt, atPoint = true, shown = true, due = UiClock.Now });
    }

    // ---- Round 4: an ending waits for its beat (the device's wake), then the stamp, the chime and the head turn ----

    sealed class Ending
    {
        public bool fixedOne;          // "Fixed!" (the one ending), or "Done" (closed up with faults left)
        public JobBase job;            // the device (null: a point, a lab's call)
        public CustomerBrain owner;    // whose it is (their head turns at the stamp)
        public JobGrade grade;
        public string missed;
        public Vector3 wordsAt;        // where the stamp lands without a ticket (the device's top, as it was)
        public bool atPoint;           // a point's ending (no device to follow)
        public bool shown;             // its close-up was up when it was decided (else counted and heard, nothing popped)
        public float due;
    }

    readonly List<Ending> endings = new List<Ending>();

    void Queue(Ending e)
    {
        if (e.due <= UiClock.Now) Fire(e);
        else endings.Add(e);
    }

    // The endings whose beat has come, in the order they were decided.
    void FireDueEndings()
    {
        if (endings.Count == 0) return;
        float now = UiClock.Now;
        for (int i = 0; i < endings.Count; i++)
        {
            if (endings[i].due > now) continue;
            Ending e = endings[i];
            endings.RemoveAt(i--);
            Fire(e);
        }
    }

    void Fire(Ending e)
    {
        JobBase job = e.job;
        Vector3 wordsAt = job != null ? Above(job.gameObject) : e.wordsAt;
        // Shown only while its close-up still shows this device (1 Nov: nothing of the bench pops over the café); a point's
        // ending (a lab's FixedMoment, BackTogether) shows where it is.
        bool up = e.shown && (e.atPoint || inspector != null && job != null && ReferenceEquals(inspector.FocusedItem, job));
        float contrast = FixedStamp.ContrastOf(e.grade);
        if (e.fixedOne)
        {
            Finishes++;
            if (up) FixedStamp.Slam(job, FixedWord, e.grade, wordsAt);
            // The chime a beat after the stamp's thwack (two sounds, not one smeared): at once when no stamp came down.
            Sfx.Play2DLater("repair.fixed", up ? FixedStamp.ThwackSeconds + ChimeAfterStamp : 0f);
            LastWords = FixedWord + " · " + e.grade;
            LastWordsSecondLine = "";
            TurnTheOwner(job, e.owner);
            Moment(MomentFixed);
        }
        else
        {
            string second = string.IsNullOrWhiteSpace(e.missed) ? "" : "Missed: " + e.missed.Trim();
            if (up)
            {
                FixedStamp.Slam(job, DoneWord, e.grade, wordsAt, .75f);
                // What was missed, by its verb, over the device (19 Oct): read slowly, so it stays up longer.
                if (second.Length > 0)
                {
                    Say(wordsAt, second, second, UiSkin.GoldSoft, MissedSize, TogetherToldLife, 0f);
                    contrast = Mathf.Min(contrast, Contrast(UiSkin.GoldSoft, Plate));
                }
            }
            Sfx.Play2DLater("repair.ready", up ? FixedStamp.ThwackSeconds + ChimeAfterStamp : 0f, .6f);
            LastWords = DoneWord + " · " + e.grade;
            LastWordsSecondLine = second;
            Moment(MomentDone);
        }
        LastWordsAt = UiClock.Now;
        LastWordsPoint = wordsAt;
        LastWordsContrast = contrast;
        if (e.fixedOne && job != null)
        {
            try { OnFixed?.Invoke(job); }
            catch (System.Exception ex) { Debug.LogException(ex); }
        }
    }

    /// <summary>The stamp's words: the one ending's, and a device closed up with faults left. PLACEHOLDER COPY.</summary>
    public const string FixedWord = "Fixed!", DoneWord = "Done";
    /// <summary>The missed step's line over the device (19 Oct): 26 px, on the dark plate.</summary>
    const float MissedSize = 26f;

    /// <summary>
    /// How long a device's own wake takes to say "it works again", so the stamp comes after it (D9 A: "hold the words a beat
    /// while the screen lights, the watch ticks or the shutter fires"). DeviceWake's timings, and a breath: the phone's glass
    /// starts to glow 0.25 s in and is lit by 0.8 s; the watch is wound for 0.9 s and ticks from 1.0 s (two ticks heard); the
    /// camera's new shutter fires 0.5 s after its wind (Day 1's clean only winds). Without a wake, the old beat.
    /// </summary>
    public static float WakeBeat(JobBase job)
    {
        DeviceWake wake = job != null ? job.GetComponent<DeviceWake>() : null;
        if (wake == null) return WakeLead;
        switch (wake.What)
        {
            case DeviceWake.Kind.ScreenLights: return .95f;
            case DeviceWake.Kind.CrownWinds: return 1.3f;
            case DeviceWake.Kind.ShutterFires: return wake.ShutterReady ? .85f : .55f;
            default: return WakeLead;
        }
    }

    // The customer whose repair it is looks over at the bench as the stamp comes down (D9 A: "the customer's head turns"),
    // through their own NpcSocial's glance (the director's "Fixed!" look turns the few near the bench; this is the owner, wherever
    // they sit). A customer Ace is with already looks at him (their brain's focus wins): they're looking his way anyway.
    static void TurnTheOwner(JobBase job, CustomerBrain owner)
    {
        CustomerBrain who = owner != null ? owner : job != null ? job.Owner : null;
        if (who == null) return;
        NpcSocial social = who.GetComponent<NpcSocial>();
        if (social == null) return;
        Vector3 at = ItemInspector.Instance != null && ItemInspector.Working ? ItemInspector.Instance.TableTop + Vector3.up * .12f
                   : job != null ? job.transform.position : who.transform.position + who.transform.forward;
        social.Glance(at, 2.2f, .95f, .05f, NpcSocial.Beat.FixedLook);
        HeadTurns++;
        LastHeadTurned = who;
    }

    /// <summary>A grade's own colour on the plate: Perfect gold, Good the brand's light green, less a warm grey.</summary>
    public static Color GradeColour(JobGrade grade) =>
        grade == JobGrade.Perfect ? UiSkin.Gold : grade == JobGrade.Good ? UiSkin.BrandBright : new Color(.78f, .78f, .74f, 1f);

    // A plated word pop: `rich` is drawn, `plain` is what the checks read (LastWords). The plate is the pop's chip, sized to
    // the words; the words are centred on it.
    void Say(Vector3 point, string plain, string rich, Color colour, float size, float life, float delay)
    {
        WordsSaid++;
        Pop pop = Take();
        pop.image.enabled = false;
        pop.text.enabled = true;
        pop.text.text = rich;
        pop.text.fontSize = size;
        pop.text.color = colour;
        pop.text.alignment = TextAlignmentOptions.Center;
        Vector2 measured = pop.text.GetPreferredValues(rich, 9999f, 9999f);
        // One line sits in a plate 1.55 x its size; a second line (a missed step) grows the plate to fit.
        pop.root.sizeDelta = new Vector2(Mathf.Ceil(measured.x) + size * .9f, Mathf.Ceil(Mathf.Max(size * 1.55f, measured.y + size * .55f)));
        pop.chip.enabled = true;
        pop.chip.color = Plate;
        Show(pop, null, point, new Vector2(0f, 26f), life);
        pop.born += Mathf.Max(0f, delay);
        pop.clamp = true;
        LastWords = plain;
        LastWordsAt = UiClock.Now;
        LastWordsSecondLine = "";
        LastWordsPoint = point;
        LastWordsContrast = Contrast(colour, Plate);
    }

    /// <summary>Sparks burst from <paramref name="point"/>: a few for a step of a repair, many for a whole one.</summary>
    public static void Sparkle(Vector3 point, bool big = false)
    {
        if (!Application.isPlaying) return;
        Juice j = Ensure();
        if (j == null) return;
        j.Sparks(point, big, 0f);
    }

    void Sparks(Vector3 point, bool big, float delay)
    {
        if (big) BigSparkles++;
        int n = big ? 16 : 7;
        float now = UiClock.Now + Mathf.Max(0f, delay);
        for (int i = 0; i < n; i++)
        {
            Spark s = TakeSpark();
            float a = (i + Random.value * .6f) / n * Mathf.PI * 2f;
            float speed = (big ? 260f : 170f) * Random.Range(.65f, 1.1f);
            s.point = point;
            s.velocity = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * speed;
            s.born = now - Random.value * .04f;
            s.life = (big ? BigSparkLife : SparkLife) * Random.Range(.8f, 1.1f);
            s.spin = Random.Range(-300f, 300f);
            s.size = (big ? 30f : 22f) * Random.Range(.7f, 1.15f);
            s.offset = Vector2.zero;
            s.gravity = -60f;
            s.soft = false;
            s.image.sprite = SparkSprite;
            s.image.color = i % 3 == 0 ? new Color(1f, .97f, .78f, 1f) : new Color(1f, .82f, .35f, 1f);
            s.active = true;
            s.root.gameObject.SetActive(true);
        }
        if (delay > 0f) Sfx.PlayLater(big ? "juice.sparkle.big" : "juice.sparkle", point, delay, .7f);
        else Sfx.Play(big ? "juice.sparkle.big" : "juice.sparkle", point, .7f);
    }

    /// <summary>A colour's contrast on the words' plate, as WCAG reckons it, the plate over white (its worst case): the
    /// steps report it for each colour the words come in.</summary>
    public static float ContrastOnPlate(Color text) => Contrast(text, Plate);

    /// <summary>"Fixed!"'s own pale green (kept: the repair's colour), for the steps' report.</summary>
    public static Color FixedWordsColour => FixedColour;

    // The contrast of a colour on the plate, as WCAG reckons it ((L1 + .05) / (L2 + .05)), the plate laid over white: its
    // worst case (a dark plate is at its lightest over the lit screen).
    static float Contrast(Color text, Color plate)
    {
        Color over = Color.Lerp(Color.white, new Color(plate.r, plate.g, plate.b, 1f), plate.a);
        float a = Luminance(text), b = Luminance(over);
        return (Mathf.Max(a, b) + .05f) / (Mathf.Min(a, b) + .05f);
    }

    static float Luminance(Color c) => .2126f * Linear(c.r) + .7152f * Linear(c.g) + .0722f * Linear(c.b);

    static float Linear(float v) => v <= .03928f ? v / 12.92f : Mathf.Pow((v + .055f) / 1.055f, 2.4f);

    /// <summary>A little puff of dust goes up from <paramref name="point"/>: the brush lifted some (4b).</summary>
    public static void Dust(Vector3 point)
    {
        if (!Application.isPlaying) return;
        Juice j = Ensure();
        if (j == null) return;
        DustPuffs++;
        float now = UiClock.Now;
        const int n = 4;
        for (int i = 0; i < n; i++)
        {
            Spark s = j.TakeSpark();
            float a = Mathf.PI * (.25f + .5f * (i + Random.value) / n);      // up and out, between 45° and 135°
            s.point = point;
            s.velocity = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * Random.Range(28f, 60f);
            s.born = now - Random.value * .03f;
            s.life = Random.Range(.4f, .6f);
            s.spin = Random.Range(-40f, 40f);
            s.size = Random.Range(12f, 20f);
            s.offset = Vector2.zero;
            s.gravity = 18f;                                                     // dust drifts up, slowing
            s.soft = true;
            s.image.sprite = DustSprite;
            s.image.color = new Color(.66f, .60f, .50f, .75f);
            s.active = true;
            s.root.gameObject.SetActive(true);
        }
    }

    /// <summary>A gleam sweeps from <paramref name="from"/> to <paramref name="to"/>: the glass just wiped clean (4b), starting
    /// <paramref name="delay"/> seconds from now (playtest 4: a beat, so the cloth lifting off the glass is clear of it).</summary>
    public static void Gleam(Vector3 from, Vector3 to, float delay = 0f)
    {
        if (!Application.isPlaying) return;
        Juice j = Ensure();
        if (j == null) return;
        Gleams++;
        float now = UiClock.Now + Mathf.Max(0f, delay);
        const int n = 9;
        for (int i = 0; i < n; i++)
        {
            Spark s = j.TakeSpark();
            float k = i / (float)(n - 1);
            s.point = Vector3.Lerp(from, to, k);
            s.velocity = new Vector2(0f, Random.Range(-8f, 8f));
            s.born = now + k * .22f;                                            // lit one after another along the line
            s.life = .34f;
            s.spin = Random.Range(-90f, 90f);
            s.size = (i == n / 2 ? 34f : 24f) * Random.Range(.9f, 1.1f);
            s.offset = Vector2.zero;
            s.gravity = 0f;
            s.soft = false;
            s.image.sprite = SparkSprite;
            s.image.color = i % 2 == 0 ? Color.white : new Color(.85f, .95f, 1f, 1f);
            s.active = true;
            s.root.gameObject.SetActive(true);
        }
    }

    /// <summary>
    /// What Ace hands over flies to <paramref name="to"/> in a short arc and pops into their hands. A copy of what's drawn
    /// makes the trip; call it just before the real thing is consumed or destroyed (it isn't touched).
    /// </summary>
    public static void HandOver(GameObject item, Transform to, float seconds = .36f)
    {
        if (item == null || to == null || !Application.isPlaying) return;
        Juice j = Ensure();
        if (j == null) return;
        var made = new List<Material>();
        GameObject ghost = Ghost(item, made);
        if (ghost != null) j.StartCoroutine(j.Fly(ghost, to, seconds, made));
    }

    /// <summary>
    /// A badge that stays over <paramref name="point"/> (a point in the world) until <see cref="Unmark"/>: it pops up,
    /// then stays still (2 Nov 2026: it bobbed; nothing bounces but the guide's mark). The handle to take it down by, or 0 when nothing can show (no camera, or every marker in use).
    /// </summary>
    public static int Mark(Vector3 point, Icon icon)
    {
        if (!Application.isPlaying) return 0;
        Juice j = Ensure();
        if (j == null) return 0;
        foreach (Marker m in j.markers)
        {
            if (m.active) continue;
            m.active = true;
            m.id = ++nextMarker;
            m.point = point;
            m.born = UiClock.Now;
            m.image.sprite = BadgeOf(icon);
            m.group.alpha = 0f;
            m.root.localScale = Vector3.zero;
            m.root.gameObject.SetActive(true);
            return m.id;
        }
        return 0;
    }

    /// <summary>Takes down the badge <see cref="Mark"/> put up (nothing for 0 or one already down).</summary>
    public static void Unmark(int id)
    {
        if (id == 0 || instance == null) return;
        foreach (Marker m in instance.markers)
            if (m.active && m.id == id)
            {
                m.active = false;
                m.root.gameObject.SetActive(false);
            }
    }

    // Whether the lasting badges keep off the screen: paused, the day over, someone talking to Ace, or Ace at a station
    // (the bench, the espresso machine), in the counter's repair view or holding something up to look at. Only asked
    // while a badge is up; Ace's parts are found once.
    PlayerInteractor busyPlayer;
    ItemInspector busyInspector;
    CounterRepairView busyCounter;

    bool MarksQuiet()
    {
        bool any = false;
        foreach (Marker m in markers) if (m != null && m.active) { any = true; break; }
        if (!any) return false;
        if (Time.timeScale <= 0f || ConversationController.AnyOpen) return true;
        if (DayClock.Instance != null && DayClock.Instance.DayOver) return true;
        if (busyPlayer == null)
        {
            PlayerCarry carry = PlayerCarry.Instance;
            if (carry == null) return false;
            busyPlayer = carry.GetComponent<PlayerInteractor>();
            busyInspector = carry.GetComponent<ItemInspector>();
            busyCounter = carry.GetComponent<CounterRepairView>();
        }
        // Ace in a close-up (the drinks close-up, an item at the bench, the counter phone: PlayerInteractor.InCloseUp).
        return busyPlayer != null && busyPlayer.InCloseUp
            || busyInspector != null && busyInspector.IsHoldingItem
            || busyCounter != null && busyCounter.OwnsInput;
    }

    /// <summary>How many lasting badges are up (checks).</summary>
    public static int MarksUp
    {
        get
        {
            int n = 0;
            if (instance != null) foreach (Marker m in instance.markers) if (m != null && m.active) n++;
            return n;
        }
    }

    /// <summary>Whether the lasting badge <paramref name="id"/> is up, and where on the screen (pixels) it was last drawn.</summary>
    public static bool MarkShowing(int id, out Vector2 screen)
    {
        screen = default;
        if (id == 0 || instance == null) return false;
        float scale = instance.canvas.scaleFactor > 0f ? instance.canvas.scaleFactor : 1f;
        foreach (Marker m in instance.markers)
            if (m.active && m.id == id)
            {
                screen = m.root.anchoredPosition * scale;
                return m.group.alpha > .5f;
            }
        return false;
    }

    // ================================================================== for checks (JuiceCheck)

    /// <summary>How many badges and words are up now.</summary>
    public static int PopsUp
    {
        get
        {
            int n = 0;
            if (instance != null) foreach (Pop p in instance.pops) if (p != null && p.active) n++;
            return n;
        }
    }

    /// <summary>How many sparks are flying now.</summary>
    public static int SparksUp
    {
        get
        {
            int n = 0;
            if (instance != null) foreach (Spark s in instance.sparks) if (s != null && s.active) n++;
            return n;
        }
    }

    /// <summary>The sorting order of the screen it all draws on (under the barks' 80), or int.MinValue before anything showed.</summary>
    public static int SortingOrder => instance != null && instance.canvas != null ? instance.canvas.sortingOrder : int.MinValue;

    /// <summary>
    /// The newest pop over <paramref name="who"/>'s head as last drawn: its bottom centre in screen pixels, and the icon's
    /// name or the words. False: nothing is up over them.
    /// </summary>
    public static bool ShowingOver(Transform who, out Vector2 screen, out string what) => ShowingOver(who, out screen, out what, out _, out _);

    /// <summary>The same, with the badge's size as drawn now (screen pixels, its spring included) and how long it was given.</summary>
    public static bool ShowingOver(Transform who, out Vector2 screen, out string what, out float size, out float life)
    {
        screen = default;
        what = "";
        size = 0f;
        life = 0f;
        if (instance == null || who == null) return false;
        float scale = instance.canvas.scaleFactor > 0f ? instance.canvas.scaleFactor : 1f;
        Pop newest = null;
        // (29 Nov 2026: not a review's points pill, which has its own reader, ReviewPointsOver. It comes by itself as a visit
        // closes, and the labs that ask this ask about the badge or the pay they just made.)
        foreach (Pop p in instance.pops)
            if (p != null && p.active && p.who == who && p.points == 0 && (newest == null || p.born > newest.born)) newest = p;
        if (newest == null) return false;
        screen = newest.root.anchoredPosition * scale;
        what = newest.image.enabled ? IconName(newest.image.sprite) : newest.text.text;
        size = newest.root.sizeDelta.x * newest.root.localScale.x * scale;
        life = newest.life;
        return true;
    }

    static string IconName(Sprite sprite)
    {
        // 8 Nov 2026 (Round 6, D): the badges come through IconLibrary (cached by name), so a badge's sprite is the same object
        // every time it is asked for.
        if (sprite != null)
            foreach (Icon icon in System.Enum.GetValues(typeof(Icon)))
                if (BadgeOf(icon) == sprite) return icon.ToString();
        return "badge";
    }

    // ================================================================== the canvas

    // The bench's watcher (the wake and the one ending) runs from the start of play, not from the first effect. Made on demand,
    // it first saw the lab's phone after the seat's sparkle (its first effect and its last task) and took it as done already:
    // the phone never woke (15 Oct, Bench 3). A first repair whose first effect is its last would have lost its wake too.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void WatchFromTheStart() => Ensure();

    static Juice Ensure()
    {
        if (instance != null) return instance;
        if (!Application.isPlaying) return null;
        var go = new GameObject("Juice (while playing)");
        instance = go.AddComponent<Juice>();
        return instance;
    }

    void Awake()
    {
        if (instance != null && instance != this) { Destroy(gameObject); return; }
        instance = this;
        Build();
    }

    void OnEnable() => Canvas.willRenderCanvases += Place;

    void OnDisable() => Canvas.willRenderCanvases -= Place;

    void OnDestroy()
    {
        if (instance == this) instance = null;
    }

    // A tiny burst of <colour> round a point (a badge landing): small sparks, a beat after it pops, to land with it.
    void Burst(Vector3 point, Vector2 offset, Color colour)
    {
        float now = UiClock.Now;
        const int n = 7;
        for (int i = 0; i < n; i++)
        {
            Spark s = TakeSpark();
            float a = (i + Random.value * .5f) / n * Mathf.PI * 2f;
            s.point = point;
            s.offset = offset;
            s.velocity = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * Random.Range(120f, 170f);
            s.born = now + .1f;
            s.life = .42f * Random.Range(.85f, 1.1f);
            s.spin = Random.Range(-240f, 240f);
            s.size = Random.Range(13f, 18f);
            s.gravity = -60f;
            s.soft = false;
            s.bench = false;   // a badge's own burst, over someone's head: never the close-up's
            s.image.sprite = SparkSprite;
            s.image.color = i % 2 == 0 ? colour : Color.Lerp(colour, Color.white, .55f);
            s.active = true;
            s.root.gameObject.SetActive(true);
            s.image.enabled = false;
        }
    }

    void Build()
    {
        var canvasObject = new GameObject("Juice screen", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
        canvasObject.transform.SetParent(transform, false);
        canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 75;   // under the barks (80) and the night's note and card (90)
        var scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = .5f;
        canvasRect = canvasObject.GetComponent<RectTransform>();
        // Round 4: the steam's wisps first of all, under every badge and word (a wisp is air, never over a face).
        for (int i = 0; i < WispCount; i++)
        {
            var image = new GameObject("Steam " + i, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            image.rectTransform.SetParent(canvasRect, false);
            image.rectTransform.anchorMin = image.rectTransform.anchorMax = Vector2.zero;
            image.raycastTarget = false;
            image.sprite = DustSprite;
            image.gameObject.SetActive(false);
            wisps[i] = new Wisp { root = image.rectTransform, image = image };
        }
        // The lasting badges next, so a pop or a spark draws over them.
        for (int i = 0; i < MarkerCount; i++)
        {
            var root = new GameObject("Marker " + i, typeof(RectTransform), typeof(CanvasGroup)).GetComponent<RectTransform>();
            root.SetParent(canvasRect, false);
            root.anchorMin = root.anchorMax = Vector2.zero;
            root.pivot = new Vector2(.5f, 0f);
            root.sizeDelta = new Vector2(MarkerSize, MarkerSize);
            var image = new GameObject("Icon", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            image.rectTransform.SetParent(root, false);
            Stretch(image.rectTransform);
            image.raycastTarget = false;
            image.preserveAspect = true;
            root.gameObject.SetActive(false);
            markers[i] = new Marker { root = root, image = image, group = root.GetComponent<CanvasGroup>() };
            markers[i].group.blocksRaycasts = false;
            markers[i].group.interactable = false;
        }
        for (int i = 0; i < PopCount; i++)
        {
            var root = new GameObject("Pop " + i, typeof(RectTransform), typeof(CanvasGroup)).GetComponent<RectTransform>();
            root.SetParent(canvasRect, false);
            root.anchorMin = root.anchorMax = Vector2.zero;
            root.pivot = new Vector2(.5f, 0f);
            var image = new GameObject("Icon", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            image.rectTransform.SetParent(root, false);
            Stretch(image.rectTransform);
            image.raycastTarget = false;
            image.preserveAspect = true;
            // The money's chip, behind its words (off for badges and words).
            var chip = new GameObject("Chip", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            chip.rectTransform.SetParent(root, false);
            Stretch(chip.rectTransform);
            UiSkin.Round(chip, 23f);
            chip.raycastTarget = false;
            chip.enabled = false;
            var chipShadow = chip.gameObject.AddComponent<Shadow>();
            chipShadow.effectColor = new Color(0f, 0f, 0f, .32f);
            chipShadow.effectDistance = new Vector2(0f, -3f);
            var text = new GameObject("Words", typeof(RectTransform), typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();
            text.rectTransform.SetParent(root, false);
            Stretch(text.rectTransform);
            text.raycastTarget = false;
            UiSkin.UseFont(text);
            UiSkin.Shadowed(text);
            text.alignment = TextAlignmentOptions.Bottom;
            text.fontStyle = FontStyles.Bold;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.richText = true;
            // 29 Nov 2026: a picture on the chip, over its colour (a review's star; the pay pill's patience ring: its faint track,
            // and its arc on it). Off for everything else (Take).
            var mark = new GameObject("Mark", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            mark.rectTransform.SetParent(root, false);
            mark.raycastTarget = false;
            mark.preserveAspect = true;
            mark.enabled = false;
            var ringFill = new GameObject("Ring fill", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            ringFill.rectTransform.SetParent(mark.rectTransform, false);
            Stretch(ringFill.rectTransform);
            ringFill.raycastTarget = false;
            ringFill.sprite = HudArt.Ring((int)PayRingSize, PayRingStroke);   // radial, emptying clockwise from the top, as the ticket's ring does (JobTicket.EnsureBuilt)
            ringFill.type = Image.Type.Filled;
            ringFill.fillMethod = Image.FillMethod.Radial360;
            ringFill.fillOrigin = (int)Image.Origin360.Top;
            ringFill.fillClockwise = true;
            ringFill.enabled = false;
            root.gameObject.SetActive(false);
            pops[i] = new Pop { root = root, image = image, chip = chip, text = text, group = root.GetComponent<CanvasGroup>(), mark = mark, ringFill = ringFill };
            pops[i].group.blocksRaycasts = false;
            pops[i].group.interactable = false;
        }
        for (int i = 0; i < SparkCount; i++)
        {
            var image = new GameObject("Spark " + i, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            image.rectTransform.SetParent(canvasRect, false);
            image.rectTransform.anchorMin = image.rectTransform.anchorMax = Vector2.zero;
            image.raycastTarget = false;
            image.sprite = SparkSprite;
            image.gameObject.SetActive(false);
            sparks[i] = new Spark { root = image.rectTransform, image = image };
        }
    }

    static void Stretch(RectTransform r)
    {
        r.anchorMin = Vector2.zero;
        r.anchorMax = Vector2.one;
        r.offsetMin = r.offsetMax = Vector2.zero;
    }

    Pop Take()
    {
        Pop taken = null, oldest = pops[0];
        foreach (Pop p in pops)
        {
            if (!p.active) { taken = p; break; }
            if (p.born < oldest.born) oldest = p;
        }
        if (taken == null) taken = oldest;
        // 29 Nov 2026: plain again, whatever it was last: no picture on its chip, its words across the whole of it.
        taken.mark.enabled = taken.ringFill.enabled = false;
        taken.points = 0;
        taken.ring = -1f;
        taken.amountChars = 0;
        Stretch(taken.text.rectTransform);
        return taken;
    }

    Spark TakeSpark()
    {
        Spark taken = null, oldest = sparks[0];
        foreach (Spark s in sparks)
        {
            if (!s.active) { taken = s; break; }
            if (s.born < oldest.born) oldest = s;
        }
        if (taken == null) taken = oldest;
        // Thrown while the close-up is up, it is the close-up's and goes when it does (1 Nov); a badge's burst says otherwise.
        taken.bench = ItemInspector.Working;
        return taken;
    }

    void Show(Pop pop, Transform who, Vector3 point, Vector2 offset, float life)
    {
        pop.who = who;
        pop.pinned = who != null;
        pop.point = point;
        pop.offset = offset;
        pop.born = UiClock.Now;
        pop.life = life;
        pop.clamp = false;
        pop.lift = 0f;
        // Words at a point while the close-up is up ("Fixed! · Perfect", "Back together"): the close-up's, gone when it closes.
        pop.bench = who == null && ItemInspector.Working;
        pop.active = true;
        pop.group.alpha = 0f;
        pop.root.localScale = Vector3.zero;
        pop.root.gameObject.SetActive(true);
    }

    void Update()
    {
        bool hide = RecapUI.Showing;
        if (hide != hidden)
        {
            hidden = hide;
            canvas.enabled = !hide;
        }
        WatchTheBench();
        FinishOnceFaceUp();
        FireDueEndings();
        WatchSteam();
        WatchTheTray();
    }

    // The item being worked on at the bench: the one ending (playtest 4; the header). Three beats, each once:
    //   its LAST TASK completes (quality 1: the last seat, the last fleck): the device wakes, quietly (DeviceWake: its own
    //     parts and sounds; the seat's or the spot's own small sparkle has just gone off); no words;
    //   it is FINISHED (every fault fixed, nothing off it: JobBase.IsFinished): "Fixed! · Perfect", the big sparkle and the
    //     chime. For a device that was opened that is the last screw home; for one that never was, it is the last task
    //     itself, and the words come a beat after the wake. A device finished lying on its face is turned face up first
    //     (12 Oct, §10.5), and the ending comes when it lies face up (FinishOnceFaceUp);
    //   it is back in one piece WITH FAULTS LEFT: "Back together · Good", quietly.
    // An item already finished (or already awake) when it is taken up shows none of them again.
    void WatchTheBench()
    {
        if (UiClock.Now >= nextInspectorLook && inspector == null)
        {
            nextInspectorLook = UiClock.Now + 2f;
            inspector = FindAnyObjectByType<ItemInspector>();
        }
        JobBase item = inspector != null ? inspector.FocusedItem : null;
        // The close-up came down (or moved on to another device): what it popped goes with it, so nothing of the bench hangs
        // over the café (1 Nov, the header). A device destroyed in the close-up reads as none here too.
        bool open = item != null;
        if (benchOpen && (!open || !ReferenceEquals(item, watched))) ClearBench();
        benchOpen = open;
        if (item != watched)
        {
            watched = item;
            watchedDone = item != null && item.Quality >= .999f;
            watchedTogether = item != null && item.CanHandBack;
            watchedFinished = watchedDone && watchedTogether;
            if (item != null && !(item is DrinkJob))
                Debug.Log($"[Juice] in the close-up: {item.name}, quality {item.Quality:0.00}, {(watchedTogether ? "in one piece" : "in pieces")}" +
                          (watchedDone ? " (its tasks done already: it won't wake again)" : ""));
            return;
        }
        if (item == null || item is DrinkJob) return;
        bool done = item.Quality >= .999f;
        bool together = item.CanHandBack;
        bool wokeNow = false;
        if (done && !watchedDone)
        {
            watchedDone = true;
            wokeNow = true;
            Wakes++;
            LastWakeAt = UiClock.Now;
            Debug.Log($"[Juice] {item.name}: its last task done (quality {item.Quality:0.00}): it wakes.");
            DeviceWake.Fire(item);
        }
        if (done && together && !watchedFinished)
        {
            watchedFinished = true;
            LastEndingAt = UiClock.Now;
            // Round 4 (D9 A): the wake IS the moment. Woken just now, the stamp waits for the wake to have said it (WakeBeat);
            // woken earlier (opened: it woke at its last seat), a breath after the last screw's click.
            float delay = wokeNow ? WakeBeat(item) : SettleBeat;
            // Finished lying on its face (the phone after a screen swap: its last screws are in its back): over it goes, and
            // the stamp waits for its face. Otherwise, at its beat.
            if (inspector != null && inspector.ShowFace())
            {
                finishing = item;
                finishingDelay = delay;
                finishingSince = UiClock.Now;
                finishingBy = UiClock.Now + 1.5f;   // the flip takes a third of a second; this is only a net
            }
            else Finish(item, delay);
        }
        else if (together && !watchedTogether && !done && item.Quality > 0f)
        {
            // Closed up with faults left (playtest 4): the stamp says "Done" and its grade; what was missed stays over it.
            Queue(new Ending
            {
                fixedOne = false, job = item, owner = item.Owner, grade = item.Grade, wordsAt = Above(item.gameObject), shown = true,
                missed = item is RepairJob repair ? repair.MissedWords() : "", due = UiClock.Now + SettleBeat,
            });
        }
        watchedTogether = together;
    }

    // The ending held back for the flip comes the frame the device lies face up (or is no longer the one in the close-up:
    // taken away mid-turn, it ends where it is), placed on the device as it lies then.
    void FinishOnceFaceUp()
    {
        if (finishing == null) return;
        bool stillTurning = inspector != null && inspector.FocusedItem == finishing && inspector.Flipping;
        if (stillTurning && UiClock.Now < finishingBy) return;
        JobBase job = finishing;
        finishing = null;
        // Taken away mid-turn, the close-up already down: counted and heard, nothing popped over the café (1 Nov, the header).
        // The wake's beat counts from the finish, not from the face: the flip is part of the wait.
        float left = Mathf.Max(SettleBeat * .5f, finishingDelay - (UiClock.Now - finishingSince));
        Finish(job, left, inspector != null && inspector.FocusedItem == job);
    }

    // The close-up came down: its word pops, its sparks and its stamp go with it (1 Nov, the header). Badges and money over
    // people stay; an ending still waiting for its beat will be counted and heard, and pop nothing (Fire).
    void ClearBench()
    {
        foreach (Pop p in pops)
            if (p != null && p.active && p.bench) { p.active = false; p.root.gameObject.SetActive(false); }
        foreach (Spark s in sparks)
            if (s != null && s.active && s.bench) { s.active = false; s.root.gameObject.SetActive(false); }
        FixedStamp.ClearBench();
    }

    // The one ending, on the device where it lies when its beat comes (Fire): the stamp on its ticket, the chime, the owner's
    // look; and the word to the room (OnFixed), once. Not shown: the close-up is already down (FinishOnceFaceUp).
    void Finish(JobBase item, float delay, bool shown = true)
    {
        if (item == null) return;
        Queue(new Ending
        {
            fixedOne = true, job = item, owner = item.Owner, grade = item.Grade, wordsAt = Above(item.gameObject), shown = shown,
            due = UiClock.Now + Mathf.Max(0f, delay),
        });
    }

    // Just over the device as the camera sees it (the middle of its top edge on the screen), so the words never lie on the
    // glass that has just lit up or been wiped. Without a camera, its middle.
    Vector3 Above(GameObject go)
    {
        Vector3 centre = Centre(go);
        if (cam == null || !cam.isActiveAndEnabled) cam = Camera.main;
        if (cam == null || !RendererBounds(go, out Bounds b)) return centre;
        Vector3 c = cam.WorldToScreenPoint(centre);
        if (c.z <= 0f) return centre;
        float top = float.NegativeInfinity;
        for (int i = 0; i < 8; i++)
        {
            Vector3 corner = b.center + Vector3.Scale(b.extents, new Vector3((i & 1) == 0 ? -1f : 1f, (i & 2) == 0 ? -1f : 1f, (i & 4) == 0 ? -1f : 1f));
            Vector3 s = cam.WorldToScreenPoint(corner);
            if (s.z > 0f) top = Mathf.Max(top, s.y);
        }
        if (float.IsInfinity(top)) return centre;
        return cam.ScreenToWorldPoint(new Vector3(c.x, top, c.z));
    }

    // ================================================================== placing and moving them

    // Runs just before the canvases are drawn, after every camera has moved this frame (as the barks do).
    void Place()
    {
        if (canvas == null || hidden) return;
        if (cam == null || !cam.isActiveAndEnabled) cam = Camera.main;
        float now = UiClock.Now;
        float scale = canvas.scaleFactor > 0f ? canvas.scaleFactor : 1f;
        // Round 4: the steam. Up off the rim, curling a little side to side, growing and thinning out.
        foreach (Wisp w in wisps)
        {
            if (w == null || !w.active) continue;
            float t = now - w.born;
            if (t >= w.life || cam == null) { w.active = false; w.root.gameObject.SetActive(false); continue; }
            Vector3 at = cam.WorldToScreenPoint(w.point);
            if (at.z < 0f) { w.image.enabled = false; continue; }
            w.image.enabled = !LabSteamOff;   // a lab's one frame without the steam, to find it in the photo's pixels
            float k = t / w.life;
            float curl = Mathf.Sin(w.phase + t * 3.2f) * w.curl * k;
            w.root.anchoredPosition = new Vector2(at.x / scale + curl, at.y / scale + w.rise * (1f - (1f - k) * (1f - k)));
            float grown = w.size * (1f + .9f * k);
            w.root.sizeDelta = new Vector2(grown * .8f, grown);
            w.image.color = new Color(1f, 1f, 1f, .5f * (t < .15f ? t / .15f : 1f) * Mathf.Pow(1f - k, 1.3f));
        }
        // The lasting badges: up with the same spring as a pop, then a slow bob; out of the way while Ace is busy.
        bool quiet = MarksQuiet();
        foreach (Marker m in markers)
        {
            if (!m.active) continue;
            Vector3 s = cam != null ? cam.WorldToScreenPoint(m.point) : new Vector3(0f, 0f, -1f);
            if (quiet || s.z < 0f) { m.group.alpha = 0f; continue; }
            float t = now - m.born;
            float grow = Spring(t);
            // 2 Nov 2026 (a4): its size follows the view (bigger from above); it lasts, so it is set each frame.
            float markerSize = MarkerSizeNow;
            if (!Mathf.Approximately(m.root.sizeDelta.x, markerSize)) m.root.sizeDelta = new Vector2(markerSize, markerSize);
            m.root.localScale = new Vector3(grow, grow, 1f);
            m.group.alpha = t < .1f ? t / .1f : 1f;
            // Still (2 Nov 2026, D5: "nothing else bounces"; it bobbed 5 px): the mark on the thing the Now line names is what moves.
            m.root.anchoredPosition = new Vector2(s.x / scale, s.y / scale);
        }
        // Two rounds (round 3): the badges, the pay pills and the words first, then the reviews' pills, each kept clear of
        // what the first round placed and of the reviews' pills before it.
        for (int round = 0; round < 2; round++)
            for (int i = 0; i < pops.Length; i++)
            {
                Pop p = pops[i];
                if ((p.points != 0) != (round == 1)) continue;
                if (!p.active) { if (p.root.gameObject.activeSelf) p.root.gameObject.SetActive(false); continue; }
                float t = now - p.born;
                if (t < 0f) { p.group.alpha = 0f; continue; }   // not yet: a pop timed to come a beat after another
                if (t >= p.life || p.pinned && p.who == null) { p.active = false; p.root.gameObject.SetActive(false); continue; }
                if (cam == null) { p.group.alpha = 0f; continue; }
                Vector3 world = p.who != null ? Barks.HeadPointOf(p.who) : p.point;
                Vector3 s = cam.WorldToScreenPoint(world);
                if (s.z < 0f) { p.group.alpha = 0f; continue; }
                float k = t / p.life;
                // Up on a spring (past full size, a touch under, and settling), then drifting up, fading at the end.
                float grow = Spring(t);
                float up = Rise * (1f - (1f - k) * (1f - k));
                p.root.localScale = new Vector3(grow, grow, 1f);
                p.group.alpha = t < .08f ? t / .08f : k > .72f ? Mathf.Clamp01((1f - k) / .28f) : 1f;
                Vector2 at = new Vector2(s.x / scale, s.y / scale) + p.offset + new Vector2(0f, up);
                if (p.clamp)
                {
                    // Words stay on the screen whole (the device zoomed in to fill it put its top edge, and the words over it,
                    // off the top): kept 12 reference pixels inside each edge (the pivot is the bottom middle).
                    Vector2 area = canvasRect.rect.size, size = p.root.sizeDelta;
                    at.x = Mathf.Clamp(at.x, size.x * .5f + 12f, Mathf.Max(size.x * .5f + 12f, area.x - size.x * .5f - 12f));
                    at.y = Mathf.Clamp(at.y, 12f, Mathf.Max(12f, area.y - size.y - 12f));
                }
                if (p.points != 0)
                {
                    // Lifted at once when something is in its place; let down gently when that has gone.
                    float need = LiftClear(i, at, now, scale);
                    p.lift = need >= p.lift ? need : Mathf.MoveTowards(p.lift, need, PillSettle * UiClock.Delta);
                    at.y += p.lift;
                }
                p.root.anchoredPosition = at;
            }
        foreach (Spark sp in sparks)
        {
            if (!sp.active) continue;
            float t = now - sp.born;
            if (t >= sp.life || cam == null) { sp.active = false; sp.root.gameObject.SetActive(false); continue; }
            if (t < 0f) { sp.image.enabled = false; continue; }   // a burst's beat before it goes
            Vector3 s = cam.WorldToScreenPoint(sp.point);
            if (s.z < 0f) { sp.image.enabled = false; continue; }
            sp.image.enabled = true;
            float k = t / sp.life;
            // Out fast and slowing, a little fall (a spark) or drift up (dust), shrinking to nothing (a spark) or fading (dust).
            Vector2 travelled = sp.velocity * (t - .5f * t * t / sp.life) + new Vector2(0f, sp.gravity * t * t);
            sp.root.anchoredPosition = new Vector2(s.x / scale, s.y / scale) + sp.offset + travelled;
            float size = sp.soft ? sp.size * (1f + .8f * k) : sp.size * (k < .15f ? k / .15f : 1f - (k - .15f) / .85f);
            sp.root.sizeDelta = new Vector2(size, size);
            sp.root.localRotation = Quaternion.Euler(0f, 0f, sp.spin * t);
            if (sp.soft) { Color c = sp.image.color; c.a = .75f * (1f - k) * (1f - k); sp.image.color = c; }
        }
    }

    // Round 3: how far the review's pill at <index>, wanting to stand at <at> (its bottom middle, reference pixels), must be
    // lifted to lie on nothing: not on a badge or a pay pill over anybody's head (as placed this frame; or where a pay pill due
    // within PillLooksAhead will come up), nor on a review's pill placed before it (a lower place in the pool: the one that was
    // there first stays). Just over the highest thing in its way, PillGap clear; 0 when nothing is.
    float LiftClear(int index, Vector2 at, float now, float scale)
    {
        Pop p = pops[index];
        Vector2 size = p.root.sizeDelta;
        float lift = 0f;
        for (int pass = 0; pass < 4; pass++)
        {
            bool moved = false;
            for (int i = 0; i < pops.Length; i++)
            {
                Pop o = pops[i];
                if (i == index || !o.active || o.who == null) continue;
                if (o.points != 0 && i > index) continue;   // a later review's pill gives way to this one, not this one to it
                float age = now - o.born;
                Vector2 there;
                if (age < .1f)
                {
                    // Still to come (only a pay pill's place is kept free), or just come (its fade-in has hardly begun): where
                    // it comes up, beside its own head.
                    if (age < 0f && (o.points != 0 || !o.chip.enabled || age < -PillLooksAhead)) continue;
                    if (cam == null) continue;
                    Vector3 head = cam.WorldToScreenPoint(Barks.HeadPointOf(o.who));
                    if (head.z < 0f) continue;
                    there = new Vector2(head.x / scale, head.y / scale) + o.offset + new Vector2(0f, o.points != 0 ? o.lift : 0f);
                }
                else
                {
                    if (o.group.alpha <= .01f) continue;
                    there = o.root.anchoredPosition;
                }
                Vector2 its = o.root.sizeDelta;
                float bottom = at.y + lift;
                // (Side by side is clear: a pill starts 6 px right of its own person's badge. One over the other keeps PillGap.)
                bool across = at.x - size.x * .5f < there.x + its.x * .5f && at.x + size.x * .5f > there.x - its.x * .5f;
                bool upAndDown = bottom < there.y + its.y + PillGap && bottom + size.y > there.y - PillGap;
                if (!across || !upAndDown) continue;
                lift = there.y + its.y + PillGap - at.y;
                moved = true;
            }
            if (!moved) break;
        }
        return Mathf.Max(0f, lift);
    }

    // A damped spring from nothing to full size: past it (about 1.2 at 0.18 s), a touch under (0.96), and settled by
    // about half a second.
    static float Spring(float t) => t <= 0f ? 0f : t >= .6f ? 1f : 1f - Mathf.Exp(-9f * t) * Mathf.Cos(17f * t);

    // ================================================================== handing over

    // A copy of what's drawn of <item> (its meshes and their materials, where they are now), without anything that does
    // anything: no colliders, no scripts, no shadows. It draws with its own copies of the materials (into <made>, destroyed
    // with it by Fly): the thing itself is destroyed straight after, and a material it made for itself goes with it (the woken
    // phone's lit screen, DeviceWake), which drew the copy magenta (1 Nov, the header).
    static GameObject Ghost(GameObject item, List<Material> made)
    {
        MeshRenderer[] renderers = item.GetComponentsInChildren<MeshRenderer>();
        if (renderers.Length == 0) return null;
        Vector3 centre = Centre(item);
        var ghost = new GameObject("Handed over (" + item.name + ")");
        ghost.transform.position = centre;
        int parts = 0;
        foreach (MeshRenderer r in renderers)
        {
            if (!r.enabled || !r.gameObject.activeInHierarchy) continue;
            MeshFilter f = r.GetComponent<MeshFilter>();
            if (f == null || f.sharedMesh == null) continue;
            var part = new GameObject(r.name);
            part.transform.SetParent(ghost.transform, false);
            part.transform.SetPositionAndRotation(r.transform.position, r.transform.rotation);
            part.transform.localScale = r.transform.lossyScale;
            part.AddComponent<MeshFilter>().sharedMesh = f.sharedMesh;
            MeshRenderer copy = part.AddComponent<MeshRenderer>();
            copy.sharedMaterials = OwnCopies(r.sharedMaterials, made);
            // 8 Nov 2026 (Round 6, E): a dirt spot's mask and a dust coat's brick ride on the renderer's property block, not its
            // material, so the copy takes the block too, or the handed-over thing would show bare spots.
            if (r.HasPropertyBlock())
            {
                var block = new MaterialPropertyBlock();
                r.GetPropertyBlock(block);
                copy.SetPropertyBlock(block);
            }
            copy.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            parts++;
        }
        if (parts == 0) { Destroy(ghost); Forget(made); return null; }
        return ghost;
    }

    // The copy's own materials: each one copied as it looks now (a lit screen stays lit), so nothing the thing destroys can
    // take one away from under the copy.
    static Material[] OwnCopies(Material[] source, List<Material> made)
    {
        var copies = new Material[source.Length];
        for (int i = 0; i < source.Length; i++)
        {
            if (source[i] == null) continue;
            copies[i] = new Material(source[i]) { name = source[i].name + " (handed over)" };
            made.Add(copies[i]);
        }
        return copies;
    }

    static void Forget(List<Material> made)
    {
        if (made == null) return;
        foreach (Material m in made) if (m != null) Destroy(m);
        made.Clear();
    }

    IEnumerator Fly(GameObject ghost, Transform to, float seconds, List<Material> made)
    {
        Transform g = ghost.transform;
        Vector3 from = g.position;
        Quaternion turn = g.rotation;
        Vector3 size = g.localScale;
        for (float t = 0f; t < 1f; t += Time.deltaTime / Mathf.Max(.1f, seconds))
        {
            if (ghost == null) { Forget(made); yield break; }
            Vector3 hands = to != null ? Barks.HeadPointOf(to) + Vector3.down * .62f : from;
            float e = 1f - (1f - t) * (1f - t);
            g.position = Vector3.Lerp(from, hands, e) + Vector3.up * (.32f * 4f * t * (1f - t));
            g.rotation = turn * Quaternion.Euler(0f, 70f * e, 0f);
            float pop = t < .75f ? 1f : Mathf.Lerp(1f, 0f, (t - .75f) / .25f);
            g.localScale = size * pop;
            yield return null;
        }
        if (ghost != null)
        {
            if (to != null) Sparkle(Barks.HeadPointOf(to) + Vector3.down * .62f, false);
            Destroy(ghost);
        }
        Forget(made);   // with the copy: both go at the end of this frame, before anything is drawn
    }

    // ================================================================== Round 4: the table, the till, the steam, the tray

    /// <summary>
    /// What Ace sets down flies from his hand into <paramref name="into"/> (a point: the return tray) in a short arc, lands with
    /// <paramref name="landCue"/> (if any) and sinks out of sight, settling to the tray's size on the way (from above a thing in hand
    /// is drawn bigger). A copy makes the trip; call it just before the real thing goes (it isn't touched).
    /// </summary>
    public static void FlyInto(GameObject item, Vector3 into, float seconds = .3f, string landCue = null)
    {
        if (item == null || !Application.isPlaying) return;
        Juice j = Ensure();
        if (j == null) return;
        var made = new List<Material>();
        GameObject ghost = Ghost(item, made);
        if (ghost == null)
        {
            if (!string.IsNullOrEmpty(landCue)) JuiceSounds.PlayLater(landCue, into, seconds);
            return;
        }
        Flights++;
        j.StartCoroutine(j.FlyAndSink(ghost, into, seconds, landCue, made));
    }

    IEnumerator FlyAndSink(GameObject ghost, Vector3 into, float seconds, string landCue, List<Material> made)
    {
        Transform g = ghost.transform;
        Vector3 from = g.position, size = g.localScale;
        Quaternion turn = g.rotation;
        // The tray takes it at about its own width (a 16 cm basin); a copy drawn bigger in the hand shrinks to that on the way.
        float wide = .01f;
        foreach (Renderer r in ghost.GetComponentsInChildren<Renderer>()) wide = Mathf.Max(wide, Mathf.Max(r.bounds.size.x, r.bounds.size.z));
        float fit = Mathf.Min(1f, .16f / wide);
        for (float t = 0f; t < 1f; t += Time.deltaTime / Mathf.Max(.1f, seconds))
        {
            if (ghost == null) { Forget(made); yield break; }
            float e = t * t;   // slow out of the hand, quick into the tray
            g.position = Vector3.Lerp(from, into, e) + Vector3.up * (.22f * 4f * t * (1f - t));
            g.rotation = turn * Quaternion.Euler(0f, 40f * t, 0f);
            g.localScale = size * Mathf.Lerp(1f, fit, e);
            yield return null;
        }
        if (ghost == null) { Forget(made); yield break; }
        g.position = into;
        g.localScale = size * fit;
        if (!string.IsNullOrEmpty(landCue)) JuiceSounds.Play(landCue, into);
        // Into the tray: down and out of sight.
        for (float t = 0f; t < 1f; t += Time.deltaTime / .35f)
        {
            if (ghost == null) { Forget(made); yield break; }
            g.position = into + Vector3.down * (.05f * t);
            g.localScale = size * fit * (1f - .6f * t);
            yield return null;
        }
        if (ghost != null) Destroy(ghost);
        Forget(made);
    }

    // ("+$X" over the till, Round 4's TillPop, was here: gone 16 Nov 2026, hole B4. The till's own display rings the pay; the pay
    // pop over the payer is the payment's one pill. See the header.)

    // ---- steam off a hot cup (D9 A: "steam curls off the cup"; the brief: "a small particle; none on a cold drink") ----
    //
    // FIX ROUND 4 (7 Nov 2026; his Mac's second lab run, the Juice check: "a hot drink steams (a Americano, fresh: 0 wisp(s) in the
    // air)"). No wisp was ever made, for two reasons of this file's own, either one enough:
    //   * a cup counted as drawn by the first MeshRenderer under it, read once (Keep), and on every cup the machine gives that is
    //     the prefab's own body (DrinkCup's CupBody), which DrinkLiquidVisual.Initialize switches off when it draws its open paper
    //     cup instead: every puff of a drink in Ace's hand or under a nozzle stopped there, in every view. Puff asks DeviceBounds
    //     now, as the rim always did: the cup's own solid parts that are drawn this moment (its paper cup; not a switched-off body,
    //     a tag or the freshness ring's lines). In a close-up or a talk PlayerCarry switches a held cup's renderers off: nothing of
    //     it is drawn, and no wisp comes, as before;
    //   * the far limit was 18 m, and by day the overhead camera stands 24-48 m off Ace (CafeViewMode's minimum and maximum
    //     distance; the Juice lab's own view is 27.5 m): from above no cup ever steamed, the served cups included. It is 64 m now,
    //     the overhead at its farthest and a table across the room, so whatever cup the view shows can steam.
    // The lab finds the steam in the photo's pixels (WispsOff, LabSteamOff) as well as in the count.

    const int WispCount = 28;
    /// <summary>A served cup steams this long (seconds), thicker for the first part of it.</summary>
    public const float ServedSteamSeconds = 40f, ServedHotSeconds = 22f;
    /// <summary>Beyond this far from the camera (metres) a cup doesn't steam on the screen: the day's overhead at its farthest
    /// (48 m) and the room beyond Ace (see the fix above).</summary>
    const float SteamFar = 64f;

    sealed class Wisp
    {
        public RectTransform root;
        public Image image;
        public bool active;
        public Vector3 point;
        public float born, life, size, rise, curl, phase;
        public Transform from;   // the cup it came off (checks)
    }

    sealed class Steamer
    {
        public Transform cup;
        public float every, next;
        public bool served, seen;
    }

    /// <summary>For a lab's photo: true keeps the steam's wisps off the screen (one frame, to see what they add). Never set by
    /// the game.</summary>
    public static bool LabSteamOff;

    /// <summary>One wisp as drawn this frame (checks): its middle and its size on the screen (pixels from the bottom left), its
    /// alpha (the dust sprite's own alpha is 1 at its middle) and its age (seconds).</summary>
    public struct WispSeen
    {
        public Vector2 centre, size;
        public float alpha, age;
    }

    /// <summary>
    /// How many wisps off <paramref name="cup"/> are in the air now (checks; every cup's with null), and each one drawn into
    /// <paramref name="into"/> when it is given (cleared first). Read at a frame's end, it is what that frame showed.
    /// </summary>
    public static int WispsOff(Transform cup, List<WispSeen> into = null)
    {
        into?.Clear();
        if (instance == null) return 0;
        int n = 0;
        float now = UiClock.Now;
        foreach (Wisp w in instance.wisps)
        {
            if (w == null || !w.active || cup != null && w.from != cup) continue;
            n++;
            if (into == null || w.image == null || !w.image.enabled || !w.root.gameObject.activeInHierarchy) continue;
            Vector3 lossy = w.root.lossyScale;
            into.Add(new WispSeen
            {
                centre = w.root.position,   // a screen-space overlay canvas: its world space is the screen's pixels
                size = new Vector2(w.root.rect.width * lossy.x, w.root.rect.height * lossy.y),
                alpha = w.image.color.a,
                age = now - w.born,
            });
        }
        return n;
    }

    readonly Wisp[] wisps = new Wisp[WispCount];
    readonly List<Steamer> steamers = new List<Steamer>();
    readonly List<KeyValuePair<Transform, float>> servedTo = new List<KeyValuePair<Transform, float>>();
    float nextSteamLook;

    /// <summary>Wisps of steam in the air now (checks).</summary>
    public static int SteamUp
    {
        get
        {
            int n = 0;
            if (instance != null) foreach (Wisp w in instance.wisps) if (w != null && w.active) n++;
            return n;
        }
    }

    /// <summary>Whether <paramref name="cup"/> (a drink's object, or a served cup's) is steaming now (checks).</summary>
    public static bool Steams(Transform cup)
    {
        if (instance == null || cup == null) return false;
        foreach (Steamer s in instance.steamers) if (s.cup == cup) return true;
        return false;
    }

    // Their cup steams for a while from now (a drink just paid for: NpcCup gives them it as the hand-over lands).
    void Served(Transform who)
    {
        if (who == null) return;
        servedTo.RemoveAll(s => s.Key == null || s.Key == who);
        servedTo.Add(new KeyValuePair<Transform, float>(who, UiClock.Now));
    }

    // Which cups steam (four times a second): a drink not gone cold (in a hand or under its nozzle: thicker while fresh), and a
    // served cup in their hand or on their table for a while; then each puffs a wisp now and then.
    void WatchSteam()
    {
        float now = UiClock.Now;
        if (now >= nextSteamLook)
        {
            nextSteamLook = now + .25f;
            foreach (Steamer s in steamers) s.seen = false;
            foreach (DrinkJob d in DrinkJob.Live)
            {
                if (d == null || d.IsEmpty || d.FreshnessStage == DrinkFreshness.Stage.Cold) continue;
                Keep(d.transform, d.FreshnessStage == DrinkFreshness.Stage.Fresh ? .3f : .65f, false);
            }
            for (int i = servedTo.Count - 1; i >= 0; i--)
            {
                Transform who = servedTo[i].Key;
                float age = now - servedTo[i].Value;
                if (who == null || age > ServedSteamSeconds) { servedTo.RemoveAt(i); continue; }
                NpcCup cup = NpcCup.Of(who.gameObject);
                if (cup == null || cup.Cup == null || !(cup.InHand || cup.OnTable)) continue;
                Keep(cup.Cup.transform, age < ServedHotSeconds ? .34f : .7f, true);
            }
            steamers.RemoveAll(s => !s.seen || s.cup == null);
        }
        foreach (Steamer s in steamers)
        {
            if (now < s.next) continue;
            s.next = now + s.every * Random.Range(.8f, 1.25f);
            Puff(s);
        }
    }

    void Keep(Transform cup, float every, bool served)
    {
        foreach (Steamer s in steamers)
            if (s.cup == cup) { s.seen = true; s.every = every; return; }
        steamers.Add(new Steamer
        {
            cup = cup, every = every, served = served, seen = true, next = UiClock.Now + Random.Range(0f, every),
        });
    }

    // One wisp off the cup's rim, sized to the cup as the camera sees it (from above a cup is a few pixels: never under 10 px,
    // so the steam is seen where the cup isn't); none while the cup is hidden (in a close-up or a talk) or off the screen.
    void Puff(Steamer s)
    {
        if (s.cup == null || hidden) return;
        // Drawn now: the cup's own solid parts that are switched on (DeviceBounds; the fix above). Nothing drawn, no wisp.
        if (!RendererBounds(s.cup.gameObject, out Bounds b)) return;
        if (cam == null || !cam.isActiveAndEnabled) cam = Camera.main;
        if (cam == null) return;
        Vector3 rim = new Vector3(b.center.x, b.max.y, b.center.z);
        if ((rim - cam.transform.position).sqrMagnitude > SteamFar * SteamFar) return;
        Vector3 a = cam.WorldToScreenPoint(rim);
        if (a.z <= 0f || a.x < 0f || a.y < 0f || a.x > Screen.width || a.y > Screen.height) return;
        float px = Pixels(rim, .05f);
        Wisp w = TakeWisp();
        w.from = s.cup;
        w.point = rim;
        w.born = UiClock.Now;
        w.life = Random.Range(1.2f, 1.6f);
        w.size = Mathf.Clamp(px * 1.1f, 10f, 34f);
        w.rise = Mathf.Clamp(px * 3f, 26f, 80f);
        w.curl = Mathf.Clamp(px * .6f, 4f, 16f) * (Random.value < .5f ? -1f : 1f);
        w.phase = Random.Range(0f, 6.28f);
        w.active = true;
        w.root.gameObject.SetActive(true);
        WispsMade++;
    }

    Wisp TakeWisp()
    {
        Wisp oldest = wisps[0];
        foreach (Wisp w in wisps)
        {
            if (!w.active) return w;
            if (w.born < oldest.born) oldest = w;
        }
        return oldest;
    }

    // ---- a device lands on the intake tray (D9 A: "a small bounce and a ding"; N083) ----

    static readonly Collider[] TrayBuffer = new Collider[32];
    readonly List<IntakeTray> trays = new List<IntakeTray>();
    readonly HashSet<JobBase> onTray = new HashSet<JobBase>(), nowOnTray = new HashSet<JobBase>(), inHands = new HashSet<JobBase>();
    readonly List<JobBase> landed = new List<JobBase>();
    float nextTrayLook, nextTrayFind, trayWatchFrom = -1f;
    ItemSlotArea intakeArea;
    const float HopSeconds = .46f, HopTouch = .24f, HopUp = .035f;

    // Thirty times a second: what lies on the open intake trays. A device new there that wasn't in Ace's hands a moment ago
    // (a customer's, just handed over at the counter) hops once; one Ace puts back ("Put it back") has its own set-down sound.
    void WatchTheTray()
    {
        float now = UiClock.Now;
        if (trayWatchFrom < 0f) trayWatchFrom = now + 1f;   // what lies there as the scene opens doesn't hop
        if (now < nextTrayLook) return;
        nextTrayLook = now + 1f / 30f;
        if (now >= nextTrayFind)
        {
            nextTrayFind = now + 3f;
            trays.Clear();
            trays.AddRange(FindObjectsByType<IntakeTray>(FindObjectsInactive.Exclude));
            intakeArea = null;
            if (IntakeShelf.Instance != null)
            {
                intakeArea = IntakeShelf.Instance.GetComponent<ItemSlotArea>();
                if (intakeArea == null) intakeArea = IntakeShelf.Instance.GetComponentInChildren<ItemSlotArea>();
            }
        }
        nowOnTray.Clear();
        foreach (IntakeTray tray in trays)
        {
            if (tray == null || !tray.IsOpen) continue;
            int n = Physics.OverlapSphereNonAlloc(tray.transform.position, .18f, TrayBuffer, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                JobBase job = TrayBuffer[i] != null ? TrayBuffer[i].GetComponentInParent<JobBase>() : null;
                if (job == null || job is DrinkJob || job is StockCrate || job is TableCups) continue;
                if (intakeArea != null && !intakeArea.Holds(job)) continue;
                nowOnTray.Add(job);
            }
        }
        foreach (JobBase job in nowOnTray)
            if (!onTray.Contains(job) && !inHands.Contains(job) && now >= trayWatchFrom) landed.Add(job);
        onTray.Clear();
        onTray.UnionWith(nowOnTray);
        inHands.Clear();
        PlayerCarry carry = PlayerCarry.Current;
        if (carry != null)
            for (int i = 0; i < carry.Count; i++)
            {
                JobBase held = carry.GetItem(i);
                if (held != null) inHands.Add(held);
            }
        foreach (JobBase job in landed) StartCoroutine(Hop(job));
        landed.Clear();
    }

    // One hop on the tray as it arrives: up 3.5 cm and back down onto the felt (the ding as it touches), a small rebound, still.
    // Only its position moves, and only while nobody else moves it (Ace picks it up: it's his at once).
    IEnumerator Hop(JobBase job)
    {
        if (job == null) yield break;
        Transform t = job.transform;
        Vector3 rest = t.position, last = rest;
        TrayHops++;
        LastHopped = job;
        Moment(MomentLanded);
        bool dinged = false;
        for (float e = 0f; e < HopSeconds; e += Time.deltaTime)
        {
            if (job == null || t == null) yield break;
            if ((t.position - last).sqrMagnitude > 1e-8f) yield break;
            PlayerCarry carry = PlayerCarry.Current;
            if (carry != null && carry.Contains(job)) yield break;
            if (!dinged && e >= HopTouch)
            {
                dinged = true;
                JuiceSounds.Play(JuiceSounds.TrayLand, rest);
            }
            t.position = rest + Vector3.up * HopHeight(e);
            last = t.position;
            yield return null;
        }
        if (t != null && (t.position - last).sqrMagnitude <= 1e-8f) t.position = rest;
        if (!dinged) JuiceSounds.Play(JuiceSounds.TrayLand, rest);
    }

    // Up and down (0-0.24 s), a small rebound (to 0.36 s), a last touch (to 0.46 s).
    static float HopHeight(float e)
    {
        if (e < HopTouch) return HopUp * Mathf.Sin(Mathf.PI * e / HopTouch);
        if (e < .36f) return HopUp * .25f * Mathf.Sin(Mathf.PI * (e - HopTouch) / .12f);
        if (e < HopSeconds) return HopUp * .06f * Mathf.Sin(Mathf.PI * (e - .36f) / .1f);
        return 0f;
    }

    // ---- the wipe's arc and the wood's sheen (his n8 a: TableWipe draws the arc mote by mote) ----

    /// <summary>A pale streak where the cloth passes (the wipe's arc, mote by mote), <paramref name="size"/> metres across (never
    /// under 10 px on the screen, so the arc reads from above too).</summary>
    public static void WipeMote(Vector3 point, float size = .07f)
    {
        if (!Application.isPlaying) return;
        Juice j = Ensure();
        if (j == null) return;
        float px = j.Pixels(point, size);
        if (px <= 0f) return;
        Spark s = j.TakeSpark();
        s.point = point;
        s.velocity = Vector2.zero;
        s.offset = Vector2.zero;
        s.born = UiClock.Now;
        s.life = .55f;
        s.spin = Random.Range(-20f, 20f);
        s.size = Mathf.Clamp(px, 10f, 40f);
        s.gravity = 0f;
        s.soft = true;
        s.image.sprite = DustSprite;
        s.image.color = new Color(1f, .98f, .92f, .75f);
        s.active = true;
        s.root.gameObject.SetActive(true);
        WipeMotes++;
    }

    /// <summary>The wood gleams once (a table wiped): a soft glow sweeping from <paramref name="from"/> to <paramref name="to"/>,
    /// soft lights rather than the glass's star-gleam (Gleam), so the two read apart.</summary>
    public static void Sheen(Vector3 from, Vector3 to)
    {
        if (!Application.isPlaying) return;
        Juice j = Ensure();
        if (j == null) return;
        Sheens++;
        float now = UiClock.Now;
        const int n = 7;
        for (int i = 0; i < n; i++)
        {
            float k = i / (float)(n - 1);
            Vector3 p = Vector3.Lerp(from, to, k);
            Spark s = j.TakeSpark();
            s.point = p;
            s.velocity = new Vector2(0f, 6f);
            s.offset = Vector2.zero;
            s.born = now + k * .28f;   // lit one after another across the table
            s.life = .5f;
            s.spin = 0f;
            s.size = Mathf.Clamp(j.Pixels(p, .1f), 14f, 48f) * (i == n / 2 ? 1.25f : 1f);
            s.gravity = 0f;
            s.soft = true;
            s.image.sprite = DustSprite;
            s.image.color = new Color(1f, 1f, 1f, .9f);
            s.active = true;
            s.root.gameObject.SetActive(true);
        }
    }

    // How many reference pixels <metres> at <point> spans on the screen now, across the view (0: behind the camera, no camera).
    float Pixels(Vector3 point, float metres)
    {
        if (cam == null || !cam.isActiveAndEnabled) cam = Camera.main;
        if (cam == null) return 0f;
        Vector3 a = cam.WorldToScreenPoint(point), b = cam.WorldToScreenPoint(point + cam.transform.right * metres);
        if (a.z <= 0f) return 0f;
        float scale = canvas != null && canvas.scaleFactor > 0f ? canvas.scaleFactor : 1f;
        return Vector2.Distance(a, b) / scale;
    }

    static Vector3 Centre(GameObject go) => RendererBounds(go, out Bounds b) ? b.center : go.transform.position;

    // What's drawn of a thing (its own solid parts: not its job tag, sprites, lines or particles; DeviceBounds), as one
    // world box. False: nothing is drawn. (12 Oct: with the phone's stray tag counted, "Fixed!" landed about 30 cm off it.)
    static bool RendererBounds(GameObject go, out Bounds b) => DeviceBounds.TryGet(go, out b);

    // ================================================================== the icons, drawn in code

    // 8 Nov 2026 (Round 6; his 7 Nov "make sure to have all those as placeholders"; his call 7, icons as files): each badge, the
    // spark and the dust mote is a FILE first now (Assets/Art/Resources/Icons/bark/bark-badge-*.png, mark/mark-spark.png,
    // mark/mark-dust-mote.png), found by name through IconLibrary, and the painter below is the fallback, so with no file they
    // are drawn exactly as before. Fixit Fidget › Art › Icons 1 writes each painter's picture as its file.
    static Sprite BadgeOf(Icon icon) => IconLibrary.Get(BadgePictures[(int)icon]);
    static Sprite SparkSprite => IconLibrary.Get(SparkPicture);
    static Sprite DustSprite => IconLibrary.Get(DustPicture);

    const int Px = 128;
    static readonly Color Paper = UiSkin.Paper;

    /// <summary>The badges' pictures, by Icon (the enum's order: a badge's name in the icons' folder, its painter).</summary>
    public static readonly IconLibrary.Entry[] BadgePictures =
    {
        new IconLibrary.Entry("bark-badge-heart", Px, Px, () => Badge(p => Heart(p), HeartColour)),
        new IconLibrary.Entry("bark-badge-star", Px, Px, () => Badge(p => Star(p, 5, .34f, .15f), StarColour)),
        new IconLibrary.Entry("bark-badge-cup", Px, Px, () => Badge(Cup, new Color(.55f, .37f, .24f))),
        new IconLibrary.Entry("bark-badge-tick", Px, Px, () => Badge(Tick, UiSkin.Brand)),
        new IconLibrary.Entry("bark-badge-dots", Px, Px, () => Badge(Dots, new Color(.52f, .55f, .6f))),
        new IconLibrary.Entry("bark-badge-cloud", Px, Px, () => Badge(Cloud, new Color(.55f, .6f, .68f))),
        new IconLibrary.Entry("bark-badge-drop", Px, Px, () => Badge(Drop, new Color(.35f, .64f, .91f))),
        new IconLibrary.Entry("bark-badge-burst", Px, Px, () => Badge(p => Star(p, 9, .36f, .22f), UiSkin.Red)),
        new IconLibrary.Entry("bark-badge-mess", Px, Px, () => Badge(Mess, new Color(.47f, .43f, .26f))),
    };

    /// <summary>The spark (the sparkles' four-point star with its glow) and the dust mote (the brush's puff, the wipe's motes).</summary>
    public static readonly IconLibrary.Entry SparkPicture = new IconLibrary.Entry("mark-spark", 48, 48, DrawSpark);
    public static readonly IconLibrary.Entry DustPicture = new IconLibrary.Entry("mark-dust-mote", 32, 32, DrawDust);

    /// <summary>Juice's pictures, each a file in the icons' folder or its painter here (Fixit Fidget › Art › Icons 1 bakes them).</summary>
    public static IconLibrary.Entry[] Pictures
    {
        get
        {
            var all = new List<IconLibrary.Entry>(BadgePictures) { SparkPicture, DustPicture };
            return all.ToArray();
        }
    }

    // A round paper badge with a rim in its own colour (darker), the symbol inside in its colour, drawn a touch bolder
    // (dilated), and a soft light across the paper's top. Distances in the badge's own units: its radius is .5 (the
    // texture spans -.5 to .5).
    static Sprite Badge(System.Func<Vector2, float> symbol, Color colour)
    {
        var tex = new Texture2D(Px, Px, TextureFormat.RGBA32, false)
        {
            wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, hideFlags = HideFlags.DontSave, name = "Juice badge",
        };
        var pixels = new Color[Px * Px];
        float aa = 1.2f / Px;
        Color rim = Color.Lerp(colour, Color.black, .18f);
        for (int y = 0; y < Px; y++)
            for (int x = 0; x < Px; x++)
            {
                var p = new Vector2((x + .5f) / Px - .5f, (y + .5f) / Px - .5f);
                float disc = p.magnitude - .45f;
                float shadow = (p + new Vector2(0f, .03f)).magnitude - .455f;
                Color c = new Color(0f, 0f, 0f, .3f * Mathf.Clamp01(.5f - shadow / (aa * 5f)));
                c = Over(c, rim, Mathf.Clamp01(.5f - disc / aa));
                Color paper = Color.Lerp(Paper, Color.white, Mathf.Clamp01(p.y * 2.2f));
                c = Over(c, paper, Mathf.Clamp01(.5f - (disc + .062f) / aa));
                c = Over(c, colour, Mathf.Clamp01(.5f - (symbol(p) - .016f) / aa));
                pixels[y * Px + x] = c;
            }
        tex.SetPixels(pixels);
        tex.Apply(false, true);
        var sprite = Sprite.Create(tex, new Rect(0, 0, Px, Px), new Vector2(.5f, .5f), 100f);
        sprite.hideFlags = HideFlags.DontSave;
        return sprite;
    }

    static Sprite DrawSpark()
    {
        var tex = new Texture2D(48, 48, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, hideFlags = HideFlags.DontSave };
        var pixels = new Color[48 * 48];
        for (int y = 0; y < 48; y++)
            for (int x = 0; x < 48; x++)
            {
                var p = new Vector2((x + .5f) / 48f - .5f, (y + .5f) / 48f - .5f);
                float d = Star(p, 4, .48f, .1f);
                float glow = Mathf.Clamp01(1f - p.magnitude / .3f) * .35f;
                pixels[y * 48 + x] = new Color(1f, 1f, 1f, Mathf.Max(Mathf.Clamp01(.5f - d / (1.5f / 48f)), glow));
            }
        tex.SetPixels(pixels);
        tex.Apply(false, true);
        var sprite = Sprite.Create(tex, new Rect(0, 0, 48, 48), new Vector2(.5f, .5f), 100f);
        sprite.hideFlags = HideFlags.DontSave;
        return sprite;
    }

    // A soft round mote: solid in the middle, feathering out to nothing.
    static Sprite DrawDust()
    {
        var tex = new Texture2D(32, 32, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, hideFlags = HideFlags.DontSave };
        var pixels = new Color[32 * 32];
        for (int y = 0; y < 32; y++)
            for (int x = 0; x < 32; x++)
            {
                var p = new Vector2((x + .5f) / 32f - .5f, (y + .5f) / 32f - .5f);
                float d = p.magnitude / .5f;
                float a = Mathf.Clamp01(1f - d);
                pixels[y * 32 + x] = new Color(1f, 1f, 1f, a * a);
            }
        tex.SetPixels(pixels);
        tex.Apply(false, true);
        var sprite = Sprite.Create(tex, new Rect(0, 0, 32, 32), new Vector2(.5f, .5f), 100f);
        sprite.hideFlags = HideFlags.DontSave;
        return sprite;
    }

    static Color Over(Color under, Color over, float a)
    {
        if (a <= 0f) return under;
        float outA = a + under.a * (1f - a);
        if (outA <= 0f) return new Color(0f, 0f, 0f, 0f);
        Color c = (over * a + under * under.a * (1f - a)) / outA;
        c.a = outA;
        return c;
    }

    // ---- the symbols, as signed distances (negative inside), in the badge's units

    static float Circle(Vector2 p, Vector2 c, float r) => (p - c).magnitude - r;

    static float Segment(Vector2 p, Vector2 a, Vector2 b, float r)
    {
        Vector2 pa = p - a, ba = b - a;
        float h = Mathf.Clamp01(Vector2.Dot(pa, ba) / Vector2.Dot(ba, ba));
        return (pa - ba * h).magnitude - r;
    }

    static float RoundBox(Vector2 p, Vector2 c, Vector2 half, float r)
    {
        Vector2 q = new Vector2(Mathf.Abs(p.x - c.x), Mathf.Abs(p.y - c.y)) - half + new Vector2(r, r);
        return new Vector2(Mathf.Max(q.x, 0f), Mathf.Max(q.y, 0f)).magnitude + Mathf.Min(Mathf.Max(q.x, q.y), 0f) - r;
    }

    // A heart (Inigo Quilez's exact heart), scaled into the badge.
    static float Heart(Vector2 p)
    {
        const float s = .36f;
        float x = Mathf.Abs(p.x) / s, y = (p.y + .2f) / s;
        float d;
        if (y + x > 1f) d = Mathf.Sqrt((x - .25f) * (x - .25f) + (y - .75f) * (y - .75f)) - Mathf.Sqrt(2f) / 4f;
        else
        {
            float m = Mathf.Max(x + y, 0f) * .5f;
            d = Mathf.Sqrt(Mathf.Min(x * x + (y - 1f) * (y - 1f), (x - m) * (x - m) + (y - m) * (y - m))) * (x - y > 0f ? 1f : -1f);
        }
        return d * s;
    }

    // A star of <points> points, one straight up, between radius <outer> (its points) and <inner> (between them).
    static float Star(Vector2 p, int points, float outer, float inner)
    {
        float an = Mathf.PI / points;
        float bn = Mathf.Repeat(Mathf.Atan2(p.x, p.y) + an, 2f * an) - an;
        float l = p.magnitude;
        var q = new Vector2(l * Mathf.Cos(bn), l * Mathf.Abs(Mathf.Sin(bn)));
        var tip = new Vector2(outer, 0f);
        var notch = new Vector2(inner * Mathf.Cos(an), inner * Mathf.Sin(an));
        Vector2 pa = q - tip, ba = notch - tip;
        float h = Mathf.Clamp01(Vector2.Dot(pa, ba) / Vector2.Dot(ba, ba));
        float d = (pa - ba * h).magnitude;
        return ba.x * pa.y - ba.y * pa.x > 0f ? -d : d;
    }

    // A cup with its handle, three wisps of steam over it.
    static float Cup(Vector2 p)
    {
        float body = RoundBox(p, new Vector2(-.03f, -.1f), new Vector2(.15f, .12f), .045f);
        float handle = Mathf.Abs(Circle(p, new Vector2(.14f, -.08f), .065f)) - .025f;
        float steam = float.MaxValue;
        for (int i = -1; i <= 1; i++)
        {
            float x = -.03f + i * .085f;
            steam = Mathf.Min(steam, Segment(p, new Vector2(x - .015f, .07f), new Vector2(x + .015f, .2f), .022f));
        }
        return Mathf.Min(Mathf.Min(body, handle), steam);
    }

    // A used cup, no steam, standing in what it spilled, and a drop beside it: his mess on a table. A muddier colour than
    // the order's cup, and no steam, so the two don't read alike.
    static float Mess(Vector2 p)
    {
        float body = RoundBox(p, new Vector2(-.05f, -.01f), new Vector2(.12f, .11f), .04f);
        float handle = Mathf.Abs(Circle(p, new Vector2(.08f, 0f), .055f)) - .022f;
        float spill = RoundBox(p, new Vector2(.02f, -.15f), new Vector2(.22f, .035f), .035f);
        float drop = Circle(p, new Vector2(.2f, -.05f), .03f);
        return Mathf.Min(Mathf.Min(body, handle), Mathf.Min(spill, drop));
    }

    static float Tick(Vector2 p) =>
        Mathf.Min(Segment(p, new Vector2(-.17f, 0f), new Vector2(-.05f, -.13f), .045f),
                  Segment(p, new Vector2(-.05f, -.13f), new Vector2(.2f, .15f), .045f));

    static float Dots(Vector2 p)
    {
        float d = float.MaxValue;
        for (int i = -1; i <= 1; i++) d = Mathf.Min(d, Circle(p, new Vector2(i * .13f, -.02f), .052f));
        return d;
    }

    static float Cloud(Vector2 p)
    {
        float d = Circle(p, new Vector2(-.12f, -.03f), .1f);
        d = Mathf.Min(d, Circle(p, new Vector2(.02f, .04f), .13f));
        d = Mathf.Min(d, Circle(p, new Vector2(.15f, -.03f), .1f));
        d = Mathf.Min(d, RoundBox(p, new Vector2(.01f, -.08f), new Vector2(.22f, .06f), .06f));
        return d;
    }

    // A falling drop: a circle with a point on top.
    static float Drop(Vector2 p)
    {
        float round = Circle(p, new Vector2(0f, -.07f), .14f);
        Vector2 q = new Vector2(Mathf.Abs(p.x), p.y);
        float cone = Mathf.Max(Vector2.Dot(q - new Vector2(0f, .23f), new Vector2(.9f, .44f).normalized), -(p.y + .07f));
        return Mathf.Min(round, cone);
    }

}
