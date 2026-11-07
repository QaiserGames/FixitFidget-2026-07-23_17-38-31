using TMPro;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// ---------------------------------------------------------------------------
// THE NOW LINE, AND THE GUIDE'S CARDS (Day 1's guided visits; any day's first impatient customer; the night's goal)
//
// Observes the existing interactions. Does not issue orders, grant stock, complete repairs, change patience, or consume
// input.
//
// PLAYTEST 7 (19 Oct 2026; his girlfriend, dyslexic, first time, on a PlayStation pad: she "felt overall lost most of the
// time" and did not want to keep playing. "Wait for Grace to reach the counter. Yeah, but you should have like an
// object[ive]." "I feel like you should do like maybe a checklist or something there." "your text needs to be bolder."):
//   - ONE OBJECTIVE LINE, always in the same place, day and night: the top left (under the tabs by day; at night the top
//     left is free). A dark plate (UiSkin.Band) with a thin amber bar down its left; the step in 26 px bold, at most
//     WordBudget.NowLine (10) words, the button as its icon where the step names one (ControlHints: the icon contract of
//     19 Oct). When the line changes it pulses once (1.06 to 1 over 0.25 s) and plays a soft tick (the "bark.choose" cue).
//     It hides only while a conversation, the phone or the recap, the day intro or a night card owns the screen, and at
//     the bench (the bench's own card guides there).
//   - By day: today's guide step while a featured visit is guided (its full card, title and step, for its first 6 s as
//     before, then the line); when nothing is guided (Day 3, or after the featured visits) the most urgent customer's next
//     step from the same step logic (whoever E would serve first, else whoever is closest to walking out); at closing
//     "Closing time: serve who's inside."
//   - At night: NightCycle.NowLine (the bag, the bins, the errand's thing, home), with the notebook's icon and "notes" on
//     the end until the notebook has been opened once; hidden while a scene plays.
//   - The first card says the goal once ("Does that seem like it's apparent for you? Like you know to franchise or no?... No.");
//     since 2 Nov 2026 (Round 2, his D11) as a picture and six words, "[second café] Five stars for a second Ace's." (TheGoal),
//     with "Grace is on her way." under it. "Go behind the counter" is worked out every
//     time the card's text is set, and the repair bar's side and the back bar count as behind it (the reviewers saw it
//     while Ace stood at the till). With a filled cup in hand the drink step says "Take the latte to Grace". One step a
//     line, no semicolons: "Talk to Grace" now; taking the job is the conversation's own (the card hides meanwhile).
//   - The full card's step is 26 px and its title 20 px; the line is 26 px (they were 21 / 18, the smallest type on screen
//     for the hardest reader).
//
// PLAYTEST 4 (10 Oct 2026; the first-hour playtester's #1, #3 and #4: "Day 1 teaches the whole loop in 6-second cards that
// never come back"):
//   - A step's card stays until the step is done (DayOneHintTimer): in full for the day's Opening Hint Duration (6 s), then
//     a compact line; still stuck 10 s later, it comes back in full once, with one pulse, and stays. It used to be a 6 s
//     toast that could never return: Grace waited unheard at the counter with no card on screen until she walked out.
//   - At the bench (the close-up) the card sat over the bottom prompt, near the work. Since checklist v2 (14 Oct) there is
//     no guide card at the bench: the bench's own card and the glow guide there (see "drawing the card").
//   - In the overhead view a pin names the step's target over it (UiPins): Grace, the intake tray, the repair bench, the
//     drinks machine, whoever to hand back to; and "You" over Ace for his first seconds.
//   - The first card says who you are. The Officer's coffee (the game's first drink) gets its cards too.
//   - Day 1's controls strip says how to walk and use until Ace has walked a few metres and used E (MovementHintWanted,
//     read by ShopUI).
//   - Any day, the first time someone waiting on Ace gets frustrated (the sweat drop), one card says how to reassure them.
//
// PLAYTEST 4, RUN 2 (11 Oct 2026; the first hour's #3, the veteran's Day 5 note at 3:16 PM): the card agrees with E.
//   - At the counter it follows whoever E talks to first (PlayerInteractor.QueueHead) while the guided visit is still to be
//     heard, and names the visit as waiting too: it said "DAY 1 · THE OFFICER" for 52 s while E talked to Tomas.
//   - The visit the card follows keeps it while Ace is busy with its things: at the drinks machine for the Officer's coffee
//     it turned to "DAY 1 · GRACE" (her latte was on order too).
//   - The impatience card goes when their phone needs Ace (support rang): it said "walk over and reassure" while the fix was
//     "[E] Answer support".
//
// 24 OCT 2026 (Days; Designer P's spec §2.1 and §6.4, approved by him with his answers of 24 Oct). His note: "what i mean about
// dead air is really the things you could be doing when waiting for a customer to approach the counter." So a QUIET MOMENT
// (the step is a wait: someone walking in, nobody here, a support call on hold, a visit over) with nobody needing Ace
// (Downtime.NobodyNeedsAce) offers one of the four things to do while waiting instead, in P's order: a refill when the machine
// is low ("Low on cups. Fetch more from the back shelf."), a dirty table ("Clear the window table."), a guest with gossip
// ("{E} Chat with the guest in the lounge."), the thrift find ("Your thrift watch: clean it while you wait." on Day 1). It
// names whoever is on the way first when the line has room ("Nina's on the way. Clear the window table.": it stands where
// "Wait for Nina to reach the counter." stood). The first of each in a session is the full card, "WHILE YOU WAIT", then the
// line; its pin is over the shelf, the table, the guest or the find. A customer always wins: the frame anyone needs Ace, the
// line is read again and their step is back (ShowingWaitingJob is what Downtime samples: never a waiting job while somebody
// needs Ace). A visit-over note gives way to them; nothing pending ever does. With the machine out of cups or beans and the
// back shelf not, a drink's step says to fetch them ("No cups left. Fetch more from the back shelf."), never to apologise.
//
// 1 NOV 2026 (his playtest): "Hands full" only when no hand is free (verify q7: with one cup in one hand the line sent him away
// for 8.5 s while "Pick up" worked); the drink steps name the button the machine's own line uses, E / Cross, never "L1 or R1"
// (E1 B8: two instructions for one act); the crate's line keeps the machine and its pin, now that every spot on the machine
// takes the crate (N175; BeverageStation).
//
// 2 NOV 2026 (his decision D5 after the 1 Nov playtest: "One Now line (an icon and up to six words) plus one mark on the thing
// it names; nothing else bounces."). His words: "not filled with just word vomit" (N014, 03:20: three lines of sentences over
// the café); "I want it to be flashing ... for the player to know what exactly they're gonna be picking up" (N013); "we need
// to know where exactly to put it down" (N034); observer A: 47 s to pick the camera off the tray, 6 s looking for Omar. So:
//   - EVERY LINE AT MOST SIX WORDS (WordBudget.DayNowLine; icons aren't words), short and direct for a dyslexic reader: "✕ Pick
//     up Grace's camera", "✕ Set the camera on the bench", "✕ Hand it back to Grace". A device is named by one word
//     (ShortDevice: "camera", "watch", "phone"); a line with no button wears the thing's picture instead (the item icons, a
//     drink's cup, the note chips: NowChip), so the icon carries the noun. The before → after of every line is in the Round 1
//     report (M.md).
//   - THE MARK (GuideMark): with the words, each step names the thing it is about (MarkWho / MarkPoint / MarkFollow) and the
//     one ring on the screen sits on it, in both views: the device on the tray, the mat while a device is carried (where
//     BenchGlow lights the mat itself), the owner while their fixed device or their drink is in hand, the machine, the shelf,
//     the table, the guest, the find, whoever is impatient. The mark pops in with the badges' soft pop; the line's own tick
//     stands aside for it that frame (one sound for one change).
//   - THE PINS ARE AN ICON AND ONE WORD ("Bench", "Tray", "Counter", "Drinks" with the machine's chip, "Shelf", "Table",
//     "Guest", "Thrift" with the thrift chip, a device's picture with the place it lies: "📷 Tray"), never a sentence, and they
//     don't bob: the mark is the one thing that moves.
//
// 6 NOV 2026 (his playtest; his pick N4 a: "Rings on things, discs on the floor at places, and the bench opens itself"). His words:
// "like in Grand Theft Auto, the floor itself is highlighting in a circle ... So we then know where the bench is rather than just
// saying bench" (Day 1); "just highlight on the floor where the player should have to go so that when the player is there, they
// just know automatically, hey, you're at the right location" (Day 2). Each step names, beside its thing, the PLACE it sends Ace
// to (PlaceKind, PlacePoint: GuideMark's floor disc where he stands to use it):
//   - the counter ("Go behind the counter.": the till's stand; the ring that sat on the floor there is the disc now), the intake
//     tray (a device on it, or the tray full: the counter's staff side across from that device's tray), the bench (carrying a
//     device to it, a device on it), the drinks machine (every step at it), the back shelf (fetch, refill), the thrift shelf (the
//     find on it; the find on the bench's corner is the bench);
//   - a person is a thing, not a place (the ring on them, no disc), and so are a table and a guest; the rings stay as built;
//   - the disc goes when Ace stands on it, and when the close-up opens (Builder B's bench opening itself; GuideMark listens).
// And (Builder D's N1 a, the same round: the machine's selection starts where Ace looks, not on her drink): with an empty cup at the
// machine the line names the goal, "Pour Latte for Nina." with the drink's picture (PourWords), not the button ("✕ Place the cup
// under Latte." could stand beside the machine's own "✕ Pour Coffee"), and the ring follows her drink's cap (OverCap), the one ring
// the drinks close-up shows.
// ---------------------------------------------------------------------------
[DisallowMultipleComponent]
public class DayOneGuideUI : MonoBehaviour
{
    private TMP_Text sourceText;
    private PlayerInteractor interactor;
    private ItemInspector inspector;
    private ConversationController conversation;
    private GameObject recap;
    private CafeViewMode view;
    private CustomerSpawner spawner;
    private PlayerCarry carry;
    private EspressoMachine machine;
    private DropSpot[] drops;
    private GameObject panel;
    private RectTransform panelRect;
    private Image edge;
    private TMP_Text hint;
    private float nextRefresh, panelY = float.NaN;
    private int hintDay = -1, heldCount = -1;
    private readonly DayOneHintTimer toast = new();

    // ---- the four things to do while waiting (24 Oct 2026, Days; P's §2.1 and §6.4: see the header) ----
    private Downtime.Job quietJob = Downtime.Job.None;   // the waiting job on the line now (set with the words)
    private bool replaceable;                            // the step worked out is a wait a waiting job may stand in for
    private CustomerBrain walker;                        // ...whose wait it is: named first when the line has room
    private string waitLead = "";                        // ...or "On hold." (a support call on hold)
    private float quietFullUntil = -10f;
    private static readonly HashSet<Downtime.Job> quietSeen = new();

    // ---- what the card says now, and where its pin points (set as the step's words are worked out) ----
    private bool guiding, fallback;
    private string cardTitle = "", cardStep = "", cardAlso = "", cardNow = "", stepAlso = "";
    private DayOneHintTimer.Kind stepKind = DayOneHintTimer.Kind.Step;
    private Transform pinWho;
    private Vector3 pinPoint;
    private string pinLabel = "";
    // 2 Nov 2026 (D5): the pin's chip (a sheet icon name, "" for none), the line's own picture when it has no button icon, and
    // the mark: a person (its head), a thing to follow (its drawn middle), or a point with the thing's size (metres).
    private string pinIcon = "", stepIcon = "";
    private Transform markWho, markFollow;
    private Vector3 markPoint;
    private float markRadius = .25f;
    // 6 Nov 2026 (N4 a): the place the step sends Ace to (GuideMark's floor disc there), and the disc's middle on the floor.
    private GuideMark.Place place = GuideMark.Place.None;
    private Vector3 placeAt;
    // 6 Nov 2026 (N1 a, D's request): the ring is on her drink's cap, and may stay over the drinks close-up (OverCap).
    private bool markOverDrinks;
    // The shelves' floor points, worked out once a place (they move only with Arrange: looked at again when they have).
    private readonly Dictionary<Transform, (Vector3 at, Vector3 floor)> shelfFloors = new();
    private CustomerBrain primary;
    private readonly List<CustomerBrain> present = new();
    private readonly List<CustomerBrain> guided = new();
    private float presentAt = -10f;

    // ---- as it is drawn ----
    private string shownText;
    private DayOneHintTimer.Look shownLook = DayOneHintTimer.Look.Hidden;
    private bool shownAtBench, placedAtBench;
    private string shownTitle = "", shownStep = "", shownAlso = "", shownLine = "";
    private float changedAt = -10f;

    // ---- the first impatient customer (any day) ----
    private CustomerBrain impatient;
    private string impatientText = "";
    private float impatientUntil;
    private int impatienceDay = -1;
    private readonly Dictionary<CustomerBrain, Vector2> lastPatience = new();

    // ---- Ace on his first day ----
    private Vector3 aceLast, selfFrom;
    private bool aceKnown, usedE, promptWas, selfDone;
    private float walked, selfSince = -1f;

    // ---- the stations' tops (they don't move: found once) ----
    private Vector3 drinksTop, benchTop, trayTop;

    /// <summary>Day 1's controls strip should say how to walk and use (ShopUI): until Ace has walked a few metres and used E.</summary>
    public static bool MovementHintWanted { get; private set; }
    /// <summary>Ace has reassured someone this session: the impatience card has done its job.</summary>
    public static bool ReassuredOnce { get; private set; }
    /// <summary>
    /// The device the card is telling Ace to carry to the repair bench ("Carry the reunion film camera to the repair bench"),
    /// or null. While it is, the intake tray doesn't offer to take it back (DropInteractable, StationInteractable): the card
    /// and E agree (checklist v2 §5.7, the First Hour's #4: right after the pickup at the till, E offered to put it straight
    /// back).
    /// </summary>
    public static JobBase CarryingToBench { get; private set; }
    /// <summary>
    /// The waiting job the Now line offers right now, None when it says anything else (24 Oct 2026): DowntimeMeter samples it
    /// for the Day labs' bar (never while somebody needs Ace, P's §6.8), and the labs read it.
    /// </summary>
    public static Downtime.Job ShowingWaitingJob { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        MovementHintWanted = false;
        ReassuredOnce = false;
        CarryingToBench = null;
        ShowingWaitingJob = Downtime.Job.None;   // 24 Oct 2026 (Days)
        quietSeen.Clear();
    }

    /// <summary>The sweat drop's line (NpcBeats: Mood.Frustrated under this much patience).</summary>
    public const float SweatDropAt = .3f;
    /// <summary>Day 1's controls strip shows until Ace has walked this far (metres) and used E once.</summary>
    public const float WalkMetres = 3f;
    const float SelfMetres = 1f, SelfSeconds = 15f, ImpatienceSeconds = 12f;

    public const string ImpatientTitle = "GETTING IMPATIENT";
    public const string SelfWords = "You";
    /// <summary>The pins' names (2 Nov 2026, D5: one word each). The counter's stand, the phone on the counter.</summary>
    public const string BehindCounterName = "Counter", PhoneName = "Phone";
    /// <summary>The line once the café has closed and someone is still inside (the fallback, any day).</summary>
    public const string ClosingWords = "Closing time: serve who's inside.";
    /// <summary>The soft tick as the line changes (a SoundBank UI cue: "a soft tick").</summary>
    public const string ChangeCue = "bark.choose";

    // 24 Oct 2026 (Days): the quiet moments' words (P's §2.1-§2.5; PLACEHOLDER COPY, each within WordBudget.DayNowLine since 2 Nov).
    /// <summary>The full card's title, the first time each waiting job shows in a session.</summary>
    public const string QuietTitle = "WHILE YOU WAIT";
    /// <summary>The pins' names over the back shelf, a dirty table, a guest with gossip and the thrift find (2 Nov 2026: one word each,
    /// with the note chip before it where the sheet has one: NoteIcons.BackShelf, Table, Thrift).</summary>
    public const string BackShelfName = "Shelf", TableName = "Table", GuestName = "Guest", ThriftName = "Thrift";
    /// <summary>With the crate from the back shelf in hand: where it goes (with the machine's chip; the mark is on the machine).</summary>
    public const string CarryCrateWords = "Refill the drinks machine.";
    /// <summary>A drink's step with the machine out and the back shelf not (with the back shelf's chip; the mark is on the shelf).</summary>
    public const string NoCupsLeftWords = "No cups. Fetch more.", NoBeansLeftWords = "No beans. Fetch more.";
    /// <summary>Both hands full while the step wants one free (1 Nov 2026: said only then; it used to say it with one cup in one hand).</summary>
    public const string HandsFullWords = "Hands full. Set one down.";
    /// <summary>A support call on hold, said first when the line has room.</summary>
    public const string OnHoldLead = "On hold.";
    /// <summary>The second, smaller line under a carried repair below Perfect (2 Nov 2026: "Good. You can still fix more.").</summary>
    public const string StillFixableSuffix = " You can still fix more.";

    public void Initialize(TMP_Text source, PlayerInteractor player,
        ItemInspector itemInspector, ConversationController dialogue, GameObject recapPanel)
    {
        sourceText = source;
        interactor = player;
        inspector = itemInspector != null ? itemInspector : (player != null ? player.GetComponent<ItemInspector>() : null);
        conversation = dialogue != null ? dialogue : (player != null ? player.GetComponent<ConversationController>() : null);
        recap = recapPanel;
        carry = player != null ? player.GetComponent<PlayerCarry>() : null;
        view = player != null ? player.GetComponent<CafeViewMode>() : null;
        drops = FindObjectsByType<DropSpot>(FindObjectsInactive.Exclude);
    }

    // ------------------------------------------------------------------ what the labs and checks read

    public bool CardShowing => panel != null && panel.activeSelf;
    /// <summary>The card's words as drawn (its title too, when it's in full).</summary>
    public string CardText => CardShowing && hint != null ? hint.text : "";
    public string CardTitle => CardShowing && shownLook != DayOneHintTimer.Look.Compact ? shownTitle : "";
    public bool CardCompact => CardShowing && shownLook == DayOneHintTimer.Look.Compact;
    /// <summary>The one line as drawn (the step; the compact words where the first card has shorter ones), or "".</summary>
    public string NowText => CardShowing ? shownLine : "";
    /// <summary>26 Oct 2026 (Icons on notes): the chip drawn before the step (a NoteIcons name), or "". NowText stays the words.</summary>
    public string NowChip => CardShowing ? shownIcon : "";
    /// <summary>The line is the fallback (no featured visit guided: the most urgent customer's step, or closing time).</summary>
    public bool Fallback => CardShowing && fallback;
    /// <summary>The line is the night's (NightCycle.NowLine).</summary>
    public bool NightLine => CardShowing && shownNight;
    /// <summary>The size the step's words are drawn at (the full card's step and the line are both LineSize).</summary>
    public float LineSize => hint != null ? hint.fontSize : 0f;
    /// <summary>The card sits over the bottom prompt, at the bench.</summary>
    public bool CardAtBench => CardShowing && shownAtBench;
    /// <summary>The step has been stuck long enough for the card to come back in full (with its one pulse).</summary>
    public bool CardReminding => CardShowing && impatient == null && !fallback && quietJob == Downtime.Job.None && toast.Reminding(UiClock.Now);
    /// <summary>The line changed within the last quarter second: it is mid-pulse.</summary>
    public bool Pulsing => CardShowing && UiClock.Now - changedAt < ChangePulseSeconds;
    /// <summary>The card on the screen, in screen pixels from the bottom left.</summary>
    public Rect CardOnScreen
    {
        get
        {
            if (!CardShowing) return default;
            var corners = new Vector3[4];
            panelRect.GetWorldCorners(corners);
            return Rect.MinMaxRect(corners[0].x, corners[0].y, corners[2].x, corners[2].y);
        }
    }
    public bool ImpatienceShowing => impatient != null && CardShowing;
    /// <summary>Whose steps the card follows (Grace, the Officer, the opening lesson's customer; the fallback's customer).</summary>
    public CustomerBrain GuidedCustomer => guiding ? primary : null;
    /// <summary>What the step's pin says and where it points (overhead only; "" for none).</summary>
    public string PinLabel => pinLabel;
    public Transform PinWho => pinWho;
    public Vector3 PinPoint => pinPoint;
    /// <summary>2 Nov 2026 (D5): the chip the step's pin wears (a sheet icon name), or "".</summary>
    public string PinIcon => pinIcon;
    /// <summary>2 Nov 2026 (D5): the thing the step's mark sits on (GuideMark): a person, or a thing followed, or a point with its size.</summary>
    public Transform MarkWho => impatient != null ? impatient.transform : markWho;
    public Transform MarkFollow => impatient != null ? null : markFollow;
    public Vector3 MarkPoint => impatient != null ? Vector3.zero : markPoint;
    public float MarkRadius => markRadius;
    /// <summary>
    /// 6 Nov 2026 (N4 a): the place the line sends Ace to (GuideMark's floor disc), None when it names only a thing or a person,
    /// and the disc's middle on the floor (where Ace stands to use the place).
    /// </summary>
    public GuideMark.Place PlaceKind => impatient != null ? GuideMark.Place.None : place;
    public Vector3 PlacePoint => impatient != null ? Vector3.zero : placeAt;
    /// <summary>6 Nov 2026 (N1 a): the ring is on her drink's cap (followed), the one ring the drinks close-up shows.</summary>
    public bool MarkOverDrinks => impatient == null && markOverDrinks;
    public float WalkedOnDayOne => walked;
    public bool UsedEOnDayOne => usedE;

    // STATIONS AS REACH (playtest 3, 7 Oct 2026): nothing is stepped up to any more, so no line says "press F". The
    // steps are "walk up and ...", in the words of the view in use: first person aims (look at it, click or RT), the
    // overhead view uses E on what's in reach (the dispenser's close-up, a device on the bench).
    private bool FirstPerson => view != null && view.FirstPersonSelected;
    private bool AtDrinks => interactor != null && (interactor.IsAtBeverageStation || interactor.NearDrinks);
    // Behind the counter, in the player's sense: the till's side, the repair bar's side, or the back bar (the drinks).
    private bool StaffSide => interactor != null && (interactor.OnStaffSide || interactor.NearDrinks || interactor.IsAtBeverageStation);

    private void LateUpdate()
    {
        ShowingWaitingJob = Downtime.Job.None;   // 24 Oct 2026 (Days): set again below while the line offers one (Present)
        // The day intro (13 Oct 2026, Cinematics): the cards wait while it plays; the hints' clock (UiClock) is held with it.
        if (UiPins.DayIntroPlaying) { Show(false); GuidePin(false); return; }
        DayClock clock = DayClock.Instance;
        float now = UiClock.Now;
        if (clock != null && hintDay != clock.Day)
        {
            hintDay = clock.Day;
            toast.Reset();
            nextRefresh = 0f;
            primary = null;
            impatient = null;
            lastPatience.Clear();
        }
        bool night = NightWalk.Instance != null && NightWalk.Instance.Active;
        WatchAce(clock, night, now);

        // The night: the one line from the night's own state (NightCycle.NowLine), in the same place as by day.
        if (night)
        {
            CarryingToBench = null;
            PresentNight(now);
            return;
        }

        bool blocked = clock == null || clock.DayOver || PausePhone.Paused
            || (recap != null && recap.activeInHierarchy)
            || (conversation != null && conversation.InConversation)
            || sourceText == null || !sourceText.gameObject.activeInHierarchy;
        if (blocked)
        {
            // Dialogue/recap must never leave an old card waiting to pop back up in full: the same step comes back
            // compact after it (DayOneHintTimer), a fresh step in full.
            if (clock == null || clock.DayOver) toast.Reset();
            else toast.Dismiss();
            Show(false);
            GuidePin(false);
            CarryingToBench = null;
            return;
        }

        // A pickup or a put-down reads the step again at once: the carry step's CarryingToBench must hold from the frame the
        // device is in hand, or a quick second E at the till would put it straight back (checklist v2 §5.7).
        int held = carry != null ? carry.Count : 0;
        if (held != heldCount)
        {
            heldCount = held;
            nextRefresh = 0f;
        }
        // 24 Oct 2026 (Days): a customer always wins. While the line offers a waiting job it is read again the frame somebody
        // needs Ace (DowntimeMeter samples after this, late in the frame: the bar is no waiting job on the line meanwhile).
        if (quietJob != Downtime.Job.None && !Downtime.NobodyNeedsAce) nextRefresh = 0f;
        // Hints need no per-frame scene searches or string/layout rebuilding.
        if (now >= nextRefresh)
        {
            nextRefresh = now + 0.15f;
            Refresh(clock, now);
        }
        Present(now);
    }

    // ------------------------------------------------------------------ what the card says

    private void Refresh(DayClock clock, float now)
    {
        if (now - presentAt >= 1f || presentAt > now)
        {
            presentAt = now;
            present.Clear();
            present.AddRange(FindObjectsByType<CustomerBrain>(FindObjectsInactive.Exclude));
        }
        WatchReassurance();
        Downtime.Job wasQuiet = quietJob;   // 24 Oct 2026 (Days)
        quietJob = Downtime.Job.None;
        bool wasImpatient = impatient != null;
        if (WatchImpatience(clock, now)) return;
        // The guide's step comes back after the impatience card (compact: it was seen).
        if (wasImpatient) toast.Dismiss();
        fallback = false;
        guiding = GuideStep(clock, now);
        // Nothing guided, or the guide's last word said (a visit-over note shown and gone): the fallback line.
        if (!guiding || toast.LookAt(now) == DayOneHintTimer.Look.Hidden) guiding = FallbackStep(clock);
        // 24 Oct 2026 (Days): a quiet moment offers something to do while waiting (see the header).
        QuietStep(clock, now, wasQuiet);
    }

    // The guide's card for this moment: false for none. Sets the card's words, its kind and the pin.
    private bool GuideStep(DayClock clock, float now)
    {
        CarryingToBench = null;   // set again below while the card says to carry a device to the bench
        cardNow = stepAlso = stepIcon = "";
        replaceable = false; walker = null; waitLead = "";   // 24 Oct 2026 (Days): set by the waits below
        if (spawner == null) spawner = FindAnyObjectByType<CustomerSpawner>();
        CustomerProfile featured = spawner != null ? spawner.FeaturedHintProfile : null;
        if (spawner == null || (!spawner.IsGuidedOpening && featured == null)
            || (!clock.IsOpen && spawner.OpeningCustomer == null && spawner.FeaturedCustomer == null))
        {
            toast.Reset();
            ClearPin();
            return false;
        }

        ClearPin();
        CustomerBrain also = null;
        CustomerBrain customer = featured != null ? PickGuided(spawner.FeaturedCustomer, featured, out also) : spawner.OpeningCustomer;
        if (featured == null) primary = customer;
        else
        {
            // E talks to whoever has waited longest at the counter: while the visit the card follows is still to be heard,
            // the card follows E's target and names the visit as waiting too (it stays the visit the card comes back to).
            CustomerBrain first = HeardFirst(customer);
            if (first != null)
            {
                if (customer.CanHearIntake || customer.CanDecide) also = customer;
                else if (also == first) also = null;
                customer = first;
            }
        }
        bool drinkLesson = spawner.OpeningStep == DayOneOpening.Step.Drink;
        bool visitor = featured != null && customer != null && customer != spawner.FeaturedCustomer;
        // 7 Nov 2026 (Round 5, S's note; his 19 Oct standard: no labels in capitals): Title case, as every other label.
        string title = featured != null
            ? $"Day {clock.Day} · {(visitor ? Cap(Called(customer)) : featured.characterName)}"
            : drinkLesson ? "First drink" : "First repair";
        string next = featured != null
            ? visitor ? VisitAction(customer) : FeaturedAction(customer, featured)
            : NextAction(customer, drinkLesson);
        cardTitle = title;
        cardStep = next;
        // 2 Nov 2026 (D5): the second line at most five words ("The Officer is waiting too.").
        cardAlso = also != null ? $"{Cap(Called(also))} is waiting too." : stepAlso;
        // The title separates the visits, so the same instruction can appear once for each visit.
        toast.Observe(title + "\n" + next + "\n" + cardAlso, now, spawner.OpeningHintDuration, stepKind);
        return true;
    }

    // Nothing guided (Day 3; Days 1-2 after their featured visits): the most urgent customer's next step, from the same
    // step logic, as the one line (never a full card); at closing, serve who's inside. False when there is nothing to say.
    private bool FallbackStep(DayClock clock)
    {
        CarryingToBench = null;
        cardNow = stepAlso = stepIcon = "";
        replaceable = false; walker = null; waitLead = "";   // 24 Oct 2026 (Days): set by the waits below
        ClearPin();   // (the guide's timer is left alone: a visit-over note it has shown must not come back)
        string line = "";
        if (!clock.IsOpen)
        {
            foreach (CustomerBrain c in present)
                if (c != null && c.isActiveAndEnabled && !c.IsLeaving) { line = ClosingWords; break; }
        }
        else
        {
            CustomerBrain customer = MostUrgent();
            primary = customer;
            if (customer != null) line = customer.WasAccepted ? VisitAction(customer) : NextAction(customer, false);
        }
        // 24 Oct 2026 (Days): open, and nobody to say anything about: a quiet moment (QuietStep may offer a waiting job).
        if (clock.IsOpen && string.IsNullOrEmpty(line)) replaceable = true;
        if (string.IsNullOrEmpty(line)) { ClearPin(); return false; }
        fallback = true;
        cardTitle = "";
        cardStep = line;
        cardAlso = stepAlso;
        return true;
    }

    // Whoever E would serve first: the one whose thing is in Ace's hands (or at the bench, or at the drinks); then whoever E
    // talks to first at the counter (the longest wait there); then, among those waiting on Ace, whoever is closest to walking
    // out; then anyone on their way in.
    private CustomerBrain MostUrgent()
    {
        CustomerBrain pick = null;
        foreach (CustomerBrain c in present)
            if (Here(c) && InHand(c)) { pick = c; break; }
        if (pick == null && interactor != null)
        {
            CustomerInteractable head = interactor.QueueHead();
            CustomerBrain first = head != null ? head.Brain : null;
            if (first != null && Here(first) && (first.CanHearIntake || first.CanDecide)) pick = first;
        }
        if (pick == null)
        {
            float lowest = float.PositiveInfinity;
            foreach (CustomerBrain c in present)
            {
                if (!Here(c) || !c.WasAccepted) continue;
                float p = c.ShowsPatience ? c.PatienceFraction : 2f;   // not waiting on Ace: after everyone who is
                if (p < lowest) { lowest = p; pick = c; }
            }
            // The one the line already follows keeps it while nobody is clearly closer to walking out: two waiting customers
            // with much the same patience mustn't swap the line (and its tick) back and forth.
            if (pick != null && primary != null && primary != pick && Here(primary) && primary.WasAccepted
                && (primary.ShowsPatience ? primary.PatienceFraction : 2f) < lowest + .15f) pick = primary;
        }
        if (pick == null)
            foreach (CustomerBrain c in present)
                if (Here(c)) { pick = c; break; }
        return pick;
    }

    private static bool Here(CustomerBrain c) => c != null && c.isActiveAndEnabled && !c.IsLeaving;

    // Whose steps the card follows on a guided day: today's featured regular, and on Day 1 the story visit too (the
    // Officer's coffee: Day 1 has no other regulars). Whose thing Ace has in hand (or at the bench, or at the drinks) first;
    // then whoever waits at the counter to be heard; then whoever the card already follows.
    private CustomerBrain PickGuided(CustomerBrain featuredCustomer, CustomerProfile featured, out CustomerBrain alsoWaiting)
    {
        alsoWaiting = null;
        guided.Clear();
        if (featuredCustomer != null && !featuredCustomer.IsLeaving) guided.Add(featuredCustomer);
        if (hintDay == 1)
            foreach (CustomerBrain c in present)
                if (c != null && c != featuredCustomer && !c.IsLeaving && IsStoryVisitor(c, featured)) guided.Add(c);
        if (guided.Count == 0)
        {
            primary = featuredCustomer;
            return featuredCustomer;   // on the way, or the visit is over
        }
        CustomerBrain pick = null;
        // The visit the card already follows keeps it while Ace is busy with its things: at the drinks machine for the
        // Officer's coffee, Grace's latte (on order too) took the card the moment he got there (playtest 4 run 2).
        if (primary != null && guided.Contains(primary) && InHand(primary)) pick = primary;
        if (pick == null)
            foreach (CustomerBrain c in guided)
                if (InHand(c)) { pick = c; break; }
        if (pick == null)
            foreach (CustomerBrain c in guided)
                if (c.CanHearIntake || c.CanDecide) { pick = c; break; }
        if (pick == null && primary != null && guided.Contains(primary)) pick = primary;
        if (pick == null) pick = guided[0];
        primary = pick;
        foreach (CustomerBrain c in guided)
            if (c != pick && (c.CanHearIntake || c.CanDecide)) { alsoWaiting = c; break; }
        return pick;
    }

    // Whoever E talks to first at the counter (PlayerInteractor.QueueHead: the longest wait there), when that isn't the visit
    // the card follows and that visit hasn't been heard yet (on its way in, or waiting at the counter); null otherwise. Its
    // card would say "Talk to ..." of someone E won't reach first.
    private CustomerBrain HeardFirst(CustomerBrain guidedNow)
    {
        if (interactor == null || guidedNow == null || guidedNow.IsLeaving || guidedNow.WasAccepted || InHand(guidedNow)) return null;
        CustomerInteractable head = interactor.QueueHead();
        CustomerBrain first = head != null ? head.Brain : null;
        return first != null && first != guidedNow ? first : null;
    }

    private static bool IsStoryVisitor(CustomerBrain c, CustomerProfile featured)
    {
        CustomerProfile profile = c.Identity != null ? c.Identity.Profile : null;
        return profile != null && profile != featured;
    }

    // What Ace is doing is this customer's: their device in hand or at the bench, their drink in hand, or their order at the
    // drinks machine.
    private bool InHand(CustomerBrain c)
    {
        JobBase job = c.ActiveJob;
        if (job != null && (carry != null && carry.Contains(job) || inspector != null && inspector.FocusedItem == job)) return true;
        if (c.CanReceiveDrink) return true;
        return c.WasAccepted && c.HasDrinkOrder && AtDrinks;
    }

    private string FeaturedAction(CustomerBrain customer, CustomerProfile profile)
    {
        string name = profile != null ? profile.characterName : customer != null ? Called(customer) : "Your guest";
        if (customer == null || customer.IsLeaving)
        {
            // 24 Oct 2026 (Days): the visit over gives way to a waiting job, never while anything is pending (QuietStep).
            replaceable = spawner != null && spawner.FeaturedVisitStarted;
            return spawner != null && spawner.FeaturedVisitStarted
                ? Noting(VisitOver(name, OpenOrders(customer)))
                : hintDay == 1
                    ? Waiting(First(name, null))
                    : Waiting(OnTheWay(name));   // 2 Nov 2026 (D5): "Grace is on her way." (it said "is visiting again. Talk at the counter.")
        }
        // On their way in on Day 1: who you are and who's coming, with the pin over them.
        if (hintDay == 1 && !customer.WasAccepted && !customer.CanHearIntake && !customer.CanDecide)
            return Waiting(First(name, customer));
        return VisitAction(customer);
    }

    // The first card (the goal, said once), and its one line once it has settled: worked out every time the words are set,
    // so "Go behind the counter" is never said to someone standing there (the reviewers saw it at the till).
    // 2 Nov 2026 (D5): the goal is the step (six words), who is coming and where to stand the smaller line under it; the
    // settled line is the one thing to do. Away from the counter the pin and the mark are on the counter's stand.
    private string First(string name, CustomerBrain coming)
    {
        bool behind = StaffSide;
        cardNow = FirstNow(name, behind);
        stepAlso = FirstAlso(name, behind);
        if (!behind) OverStand(CounterStand(), BehindCounterName, GuideMark.Place.Counter, CounterFloor(), null);
        else if (coming != null) Over(coming, null);
        return FirstCard(name, behind);
    }

    // A guided visit's next step, once they're in.
    private string VisitAction(CustomerBrain customer)
    {
        if (!customer.WasAccepted) return NextAction(customer, false);
        // A repair can be returned while its drink is still outstanding.
        // Observe that order, even when another hand/cup has claimed it.
        if (customer.HasReturnedRepair && customer.HasDrinkOrder)
            return DrinkAction(customer);
        if (customer.Record != null && customer.Record.kind == JobKind.Drink)
            return DrinkAction(customer);
        if (customer.HasDrinkOrder && (customer.CanReceiveDrink || AtDrinks))
            return DrinkAction(customer);
        return RepairAction(customer);
    }

    private string NextAction(CustomerBrain customer, bool drinkLesson)
    {
        if (customer == null || customer.IsLeaving)
        {
            replaceable = true;   // 24 Oct 2026 (Days): a quiet moment (QuietStep)
            return Waiting("A customer is on the way.");
        }
        if (!customer.WasAccepted)
        {
            string name = Called(customer);
            // 2 Nov 2026 (D5): each line at most six words; the mark says where (the counter's stand, the tray, the person).
            if (interactor == null || !interactor.BehindCounter)
                return OverStand(CounterStand(), BehindCounterName, GuideMark.Place.Counter, CounterFloor(), "Go behind the counter.");
            if (customer.OutOfStock)
                return Over(customer, $"No stock. {E} Apologise to {name}.");
            if (customer.ShelfFull)
                return AtPlace(GuideMark.Place.Tray, TrayFloor(null),
                    OverPlace(TrayPoint(), TrayPoint() - Vector3.up * .25f, .25f, FocusNameUI.TrayName, "", "Take a device off the tray."));
            if (customer.CanHearIntake || customer.CanDecide)
                return Over(customer, TalkWords(name, FirstPerson, IsDrinkVisit(customer)));
            // 24 Oct 2026 (Days): the wait in words: a waiting job may stand in, naming them first (QuietStep).
            replaceable = true;
            walker = customer;
            return Waiting(Over(customer, OnTheWay(name)));
        }
        return drinkLesson ? DrinkAction(customer) : RepairAction(customer);
    }

    private static bool IsDrinkVisit(CustomerBrain customer) => customer.Record != null && customer.Record.kind == JobKind.Drink;

    private string DrinkAction(CustomerBrain customer)
    {
        DrinkJob held = carry != null ? carry.Carried as DrinkJob : null;
        DrinkDefinition wanted = customer.WantedDrink;
        string name = Called(customer);
        string drink = customer.WantedDrinkName;
        // 2 Nov 2026 (D5): a drink line with no button wears the drink's own picture (the ticket's cup, JobTicket.DrinkIconName).
        string cup = JobTicket.DrinkIconName(wanted);
        // Delivery accepts either hand, so guidance must not hide a ready drink
        // merely because the other hand was selected at the dispenser.
        if (carry != null)
            for (int i = 0; i < carry.Count; i++)
                if (carry.GetItem(i) is DrinkJob ready && ready.CanHandBack && ready.Drink == wanted)
                    return Over(customer, TakeDrinkWords(drink, name));
        if (customer.CanApologiseForDrink)
            return Over(customer, $"No stock. {E} Apologise to {name}.");
        if (FindAnyObjectByType<BeverageStation>() != null)
        {
            Vector3 top = DrinksPoint();
            // 6 Nov 2026 (N4 a): from here on the step is at the machine: the disc on the floor where Ace stands to use it (the
            // ring stays on the machine, the thing he uses). A step that names the customer instead takes the place away (Over).
            AtPlace(GuideMark.Place.Machine, MachineFloor());
            if (held != null && !held.IsEmpty && !held.CanHandBack)
                return OverPlace(top, top - Vector3.up * .25f, .35f, FocusNameUI.DrinksName, NoteIcons.Machine, Pictured(cup, "That drink is cold. Discard it."));
            if (held != null && held.CanHandBack && held.Drink == wanted)
                return Over(customer, TakeDrinkWords(drink, name));
            // 24 Oct 2026 (Days; restock by hand): the machine out of what this drink takes, the back shelf not.
            string fetch = FetchWords(wanted, held);
            if (fetch != null) return fetch;
            // From above the machine's controls work in its close-up (E at it); in first person, looking at it.
            bool inView = FirstPerson ? AtDrinks : interactor != null && interactor.IsAtBeverageStation;
            // "You're at it" only when E is the close-up (15 Oct, Day 1 by hand: half a metre short of the machine the card
            // said "E brings it into view" while E said "Take empty cup", and took one; NearDrinks keeps half a metre more
            // than the offer, for the card's steadiness).
            if (!inView)
                return OverPlace(top, top - Vector3.up * .25f, .35f, FocusNameUI.DrinksName, NoteIcons.Machine,
                    FirstPerson ? Pictured(NoteIcons.Machine, "Look at the drinks machine.")
                    : interactor != null && interactor.Focused is StationCloseUp ? $"{E} Use the drinks machine."
                    : interactor != null && interactor.NearDrinks ? Pictured(NoteIcons.Machine, "Step closer to the machine.")
                    : Pictured(NoteIcons.Machine, "Go to the drinks machine."));
            OverPlace(top, top - Vector3.up * .25f, .35f, FocusNameUI.DrinksName, NoteIcons.Machine, null);
            // 1 NOV 2026 (E1 B8): THE GUIDE NAMES THE BUTTON THE MACHINE'S OWN LINE USES. It said "Aim at the cup stack. L1 or R1
            // Take a cup." while the line under the machine said "(Cross) Take a cup" with "L1 left R1 right" beneath: two
            // instructions for one act. The machine's line puts E / Cross before every act (BeverageStation.IconFor, InteractButton),
            // with a mouse too (a click chooses the hand; E takes), so the guide says the same button, on either input. L1 / R1
            // stay where they mean which hand: the machine's hands line. A pad aims, a mouse looks (the machine's own words).
            string look = Pad ? "Aim" : "Look";
            foreach (var section in FindObjectsByType<BeverageSlot>(FindObjectsInactive.Exclude))
            {
                if (section.drink != wanted) continue;
                if (section.IsPouring) return Waiting(Pictured(cup, $"{Cap(drink)} is pouring. Wait."));
                if (section.Cup != null && section.Cup.IsEmpty)
                    return OverCap(section, Pictured(cup, $"{look} at the {drink} button."));   // 26 Oct 2026 (Drink buttons): picture buttons now; the machine's own line says Pour
                if (section.Cup != null && section.Cup.CanHandBack)
                    return $"{Cap(drink)} is ready. {E} Take it.";
            }
            // 6 Nov 2026 (Round 3, Builder D's N1 a: "I can't press another cup and get something else. I can only grab whatever she
            // ordered"): the selection starts where Ace looks now, not on her drink, so "✕ Place the cup under Latte." could stand
            // beside the machine's own "✕ Pour Coffee": two ✕ for one press (E1 B8's rule). The Now line names the goal, her drink and
            // who it's for, with its picture; the machine's line names the button. And her drink's cap wears the ring (OverCap), in
            // the drinks close-up too: "her drink's cap wears the mark, like everything the Now line names" (the calls page, N1).
            if (held != null && held.IsEmpty)
                return OverCap(SlotOf(wanted), Pictured(cup, PourWords(drink, name)));
            if (carry != null && !carry.HasSpace)
                return HandsFullWords;
            return $"{E} Take a cup from the stack.";
        }
        if (held != null && !held.IsEmpty && held.Drink == wanted)
            return Over(customer, TakeDrinkWords(drink, name));
        // 1 Nov 2026 (verify q7): "Hands full" only when no hand is free (it read IsCarrying: one cup in one hand sent him away for 8.5 s).
        if (carry != null && !carry.HasSpace && (held == null || !held.IsEmpty))
            return HandsFullWords;

        if (machine == null) machine = FindAnyObjectByType<EspressoMachine>();
        Vector3 machineTop = machine != null ? FocusNameUI.TopOf(machine.gameObject) + Vector3.up * .25f : Vector3.zero;
        OverPlace(machineTop, machineTop - Vector3.up * .25f, .35f, FocusNameUI.DrinksName, NoteIcons.Machine, null);
        AtPlace(GuideMark.Place.Machine, MachineFloor());
        if (machine != null && machine.IsBrewing)
            return Waiting(Pictured(cup, "Brewing... wait for your drink."));

        foreach (DrinkJob live in DrinkJob.Live)
        {
            if (live == null || live.Owner != customer || live.IsEmpty) continue;
            if (held != null)
                return $"{E} Return the spare cup.";
            return $"{Cap(drink)} is ready. {E} Take it.";
        }
        // A previous customer may have left a cup in the machine. Do not tell
        // the player to load another one into an occupied slot.
        if (machine != null && machine.HasCup)
            return Pictured(NoteIcons.Machine, "Clear the cup in the machine.");

        ShopInventory stock = ShopInventory.Instance;
        // 24 Oct 2026 (Days; restock by hand): the machine's own count (MachineCups); the back shelf's comes by FetchWords.
        if (customer.CanApologiseForDrink &&
            (stock == null || !stock.CanBrew(wanted) || (held == null && stock.MachineCups <= 0)))
            return Over(customer, $"No stock. {E} Apologise to {name}.");
        string fetchHere = FetchWords(wanted, held);
        if (fetchHere != null) return fetchHere;
        if (stock != null && !stock.CanBrew(wanted))
            return Pictured(NoteIcons.Machine, "Not enough beans. Restock after closing.");
        if (held != null && held.IsEmpty)
            return $"{E} Use the espresso machine.";
        if (stock != null && stock.MachineCups <= 0)
            return Pictured(NoteIcons.Machine, "No cups. Restock after closing.");
        return $"{E} Take a cup from the stack.";
    }

    private string RepairAction(CustomerBrain customer)
    {
        JobBase job = customer.ActiveJob;
        string name = Called(customer);
        // 2 Nov 2026 (D5): the device by one word ("camera"), and its picture on a line with no button.
        string device = ShortDevice(customer, job);
        string picture = NoteIcons.ForDevice(device);
        if (job == null)
            return Waiting(AtPlace(GuideMark.Place.Tray, TrayFloor(null),
                OverPlace(TrayPoint(), TrayPoint() - Vector3.up * .25f, .25f, FocusNameUI.TrayName, picture, Pictured(picture, $"The {device} goes on the tray."))));
        bool inspecting = inspector != null && inspector.FocusedItem == job;
        bool carrying = carry != null && carry.Contains(job);

        if (customer.IsCounterRepair)
            return Over(customer, job.IsComplete
                ? Pictured(picture, "Fixed. It goes back by itself.")
                : $"{(Pad ? E : Use)} Flip the orange mute switch.");
        if (job is HoldCallJob call && !call.IsComplete)
        {
            // 24 Oct 2026 (Days): on hold there's nothing to do until it rings: a waiting job may stand in, "On hold." first.
            if (call.CurrentPhase == HoldCallRun.State.OnHold) { replaceable = true; waitLead = OnHoldLead; }
            return OverJob(job, PhoneName, NoteIcons.ItemPhone, call.CurrentPhase == HoldCallRun.State.Ringing ? $"Support answered! {E} Pick up."
                : call.CurrentPhase == HoldCallRun.State.OnHold ? Pictured(NoteIcons.ItemPhone, "On hold. Work on something else.")
                : $"{E} Call support on the phone.");
        }
        if (job.IsComplete || (job.CanHandBack && job.Grade != JobGrade.Rejected && carrying))
        {
            if (inspecting)
                return carry != null && !carry.HasSpace
                    ? "Fixed! Free a hand first."
                    : $"Fixed! {ControlHints.TakeFromBench} Pick it up.";   // X on a pad: A uses at the bench (12 Oct)
            if (carrying)
            {
                // Not Perfect: a second, smaller line says it can still be bettered (one step on the line itself).
                if (job.Grade != JobGrade.Perfect) stepAlso = job.Grade + "." + StillFixableSuffix;
                // 2 Nov 2026 (D5; observer A: 6 s looking for Omar): the mark is on the owner while their fixed device is in hand.
                return Over(customer, $"{E} Hand it back to {name}.");
            }
            return OverJob(job, PlaceName(job), picture, $"{E} Pick up the fixed {device}.");
        }

        if (inspector != null && inspector.IsHoldingItem && !inspecting)
            return $"Wrong item. {ControlHints.Cancel} Step back.";
        HumanFault human = job.GetComponentInChildren<HumanFault>();
        if (human != null && !human.Finished && !job.HasDetachedParts)
            return Over(customer, $"{(Pad ? E : Use)} Flip the orange mute switch.");
        if (carrying)
        {
            // While the card says this, the intake tray doesn't offer to take it back (CarryingToBench).
            CarryingToBench = job;
            // 2 Nov 2026 (D5; N034 "we need to know where exactly to put it down"): the mark is the device's own place on the mat
            // (BenchGlow lights the mat there in the world); the bench's top when the stage can't say.
            Vector3 mat = BenchGlow.PutDownShowing ? BenchGlow.PutDownPoint : BenchPoint() - Vector3.up * .25f;
            float size = BenchGlow.PutDownShowing ? BenchGlow.PutDownRadius : .2f;
            // 6 Nov 2026 (N4 a; M07 "So we then know where the bench is rather than just saying bench"): the disc on the floor where
            // Ace stands at the bench, the ring on the device's place on the mat. The disc goes when the close-up opens (B's
            // bench opening itself as the device lands; GuideMark listens).
            return AtPlace(GuideMark.Place.Bench, BenchFloor(),
                OverPlace(BenchPoint(), mat, size, FocusNameUI.BenchName, "", $"{E} Set the {device} on the bench."));
        }
        // 1 Nov 2026 (verify q7, "Hands full" with one cup): only when no hand is free. It read IsCarrying, and with one cup in one
        // hand it sent him to the back counter and back, 8.5 s, while "Pick up" worked all along (ItemInteractable reads HandFree).
        if (carry != null && !carry.HasSpace)
            return HandsFullWords;
        // At the bench the guide is the bench's own card, its icons and the glow (checklist v2 §5.6): no card here.
        if (inspecting)
            return "";

        if (!OnBench(job))
            return OverJob(job, PlaceName(job), picture, PickUpFromTray(name, device));
        return OverJob(job, FocusNameUI.BenchName, picture, $"{(FirstPerson ? Use : E)} Work on the {device}.");
    }

    // Button names follow the device in use (see ControlHints), as icons since 19 Oct (the icon contract: an icon needs no
    // brackets, and no line says "Press X"; the icon stands where the button's name stood, then the verb).
    private static bool Pad => PadInput.UsingPad;
    private static string E => ControlHints.Interact;
    private static string Use => ControlHints.Use;
    // (Checklist v2, 14 Oct 2026: the bench's step words went with RepairBenchAction; the bench's card, its icons and the glow
    // say them now. Their helpers Aim, Hold and Select went with them.)

    // ------------------------------------------------------------------ the words (public: the checks read them here)
    //
    // 2 NOV 2026 (his decision D5): every line at most six words (WordBudget.DayNowLine; a button's icon or a picture before it
    // is not a word), short and direct for a dyslexic reader; the mark on the thing says where. PLACEHOLDER COPY throughout,
    // for his sister to rewrite within the same six.

    /// <summary>
    /// Day 1's first card's step: the goal, said once, with its picture first (TheGoal: the second café's chip, then "Five
    /// stars for a second Ace's."); who is coming and where to stand are its second, smaller line (FirstAlso). PLACEHOLDER COPY
    /// (the game's first words to a player), for his sister to rewrite; six words, 90 characters.
    /// 2 Nov 2026 (Round 2, his D11 "the goal as a picture"; N054: "What is franchising, as someone who doesn't know or is 12 or
    /// 13 or 14?"): "franchise" is gone; the goal is a second Ace's, the same words as the HUD's hint and the star toasts. The chip
    /// rides in the words here rather than as the step's own picture (Pictured): that picture would also sit on the card's settled
    /// line ("Grace is on her way."), which isn't the goal. Without the chip on the sheet the step is the words alone.
    /// </summary>
    public static string FirstCard(string name, bool behindCounter) => TheGoal.Lead + TheGoal.Words + ".";

    /// <summary>The first card's second line: who is coming, and "Go behind the counter." when Ace isn't on the staff's side.</summary>
    public static string FirstAlso(string name, bool behindCounter) =>
        behindCounter ? OnTheWay(name) : $"Go behind the counter. {Cap(name)}'s coming.";

    /// <summary>The first card's one line once it has settled (the goal was said in full): where to stand, else who is coming.</summary>
    public static string FirstNow(string name, bool behindCounter) => behindCounter ? OnTheWay(name) : "Go behind the counter.";

    /// <summary>"Grace is on her way." / "The Officer is on the way." (the wait while they walk in; Day 2's "visiting again").</summary>
    public static string OnTheWay(string name) => $"{Cap(name)} is on {(name == "Grace" ? "her" : "the")} way.";

    /// <summary>After the featured visit: true words, whether or not anything is still open.</summary>
    public static string VisitOver(string name, int openOrders) => openOrders > 0
        ? $"{Cap(name)} left. Finish the open {(openOrders == 1 ? "order" : "orders")}."
        : $"{Cap(name)} left. Next customer soon.";

    /// <summary>The talk step: one step, "Talk to Grace" (in first person, look at her first). Taking the job is the
    /// conversation's own step (its replies say it; the card hides meanwhile).</summary>
    public static string TalkWords(string name, bool firstPerson, bool drink) =>
        firstPerson ? $"Look at {name}. {E} Talk." : $"{E} Talk to {name}.";

    /// <summary>With a filled cup in hand: serve it to them ("✕ Serve Grace the latte."; the mark is on them).</summary>
    public static string TakeDrinkWords(string drink, string name) => $"{E} Serve {name} the {drink}.";

    /// <summary>
    /// 6 Nov 2026 (Round 3, Builder D's N1 a): with an empty cup at the machine, the goal and not the button, the drink's picture
    /// before it: "Pour Latte for Nina." (five words at most: "Pour Hot Chocolate for Nina."); the ring is on her drink's cap, and
    /// the machine's own line names the button ("✕ Pour Coffee" while Coffee is the one selected). PLACEHOLDER COPY.
    /// </summary>
    public static string PourWords(string drink, string name) => $"Pour {Cap(drink)} for {name}.";

    /// <summary>The device waits on the intake tray: "✕ Pick up Grace's camera." (the mark is on it; it said "from the intake tray").</summary>
    public static string PickUpFromTray(string name, string device) => $"{E} Pick up {Possessive(name)} {device}.";

    /// <summary>The impatience card: the first time someone waiting on Ace gets frustrated ("Grace is impatient. ✕ Reassure.").</summary>
    // 13 Oct 2026 (Systems): from behind the bench, E reaches a frustrated customer at a repair-bar stool over the counter, so the
    // card no longer says "walk over". 2 Nov 2026: the mark on them says where. PLACEHOLDER COPY.
    public static string ReassureWords(string name) => $"{Cap(name)} is impatient. {E} Reassure.";

    /// <summary>
    /// The impatience card for someone waiting away from the repair bar (23 Oct 2026: seats are chosen by their reasons, so
    /// drink customers, and now and then a repair customer, wait across the room): E reaches them only beside them, so it
    /// says to walk over ("Walk to Grace. ✕ Reassure."). PLACEHOLDER COPY.
    /// </summary>
    public static string WalkOverReassureWords(string name) => $"Walk to {name}. {E} Reassure.";

    /// <summary>
    /// The impatience card at the bench (checklist v2 §5.6): at the bench E takes the device away and A uses the tool, so it
    /// says to step back first, in the bench's keys (as icons): "Grace is impatient. [Circle] Step back, then [Cross]."
    /// 6 words with the icons (they aren't words), the alert's budget is 12 (WordBudget.BenchAlert). PLACEHOLDER COPY.
    /// </summary>
    public static string BenchReassureWords(string name) =>
        $"{Cap(name)} is impatient. {ControlHints.Cancel} Step back, then {ControlHints.Interact}.";

    // ---- 24 Oct 2026 (Days): the quiet moments' words (P's §2.1-§2.5; PLACEHOLDER COPY, within WordBudget.DayNowLine) ----

    /// <summary>The machine low (3 or fewer) with stock on the back shelf: "Low on cups. Fetch more." (the shelf's chip before it, the mark on the shelf).</summary>
    public static string RefillWords(bool cups, bool beans) => cups && beans ? "Cups and beans low. Fetch more."
        : beans ? "Low on beans. Fetch more." : "Low on cups. Fetch more.";

    /// <summary>A guest's used cup on a table, by where it is (S's seat tags): "Clear the window table."</summary>
    /// <summary>7 Nov 2026 (Round 4): the chore's last step, back at the table with the cups gone.</summary>
    public static string WipeWords(SeatTag tags)
    {
        if ((tags & SeatTag.Window) != 0) return "Wipe the window table.";
        if ((tags & SeatTag.Lounge) != 0) return "Wipe the table in the lounge.";
        if ((tags & SeatTag.Bar) != 0) return "Wipe the bar.";
        if ((tags & SeatTag.Communal) != 0) return "Wipe the long table.";
        if ((tags & SeatTag.Quiet) != 0) return "Wipe the quiet corner table.";
        if ((tags & SeatTag.NearDoor) != 0) return "Wipe the table by the door.";
        return "Wipe the table.";
    }

    public static string TableWords(SeatTag tags)
    {
        if ((tags & SeatTag.Window) != 0) return "Clear the window table.";
        if ((tags & SeatTag.Lounge) != 0) return "Clear the table in the lounge.";
        if ((tags & SeatTag.Bar) != 0) return "Clear the cups at the bar.";
        if ((tags & SeatTag.Communal) != 0) return "Clear the long table.";
        if ((tags & SeatTag.Quiet) != 0) return "Clear the quiet corner table.";
        if ((tags & SeatTag.NearDoor) != 0) return "Clear the table by the door.";
        return "Clear the dirty table.";
    }

    /// <summary>A seated guest with gossip: "{E} Chat with the guest." (2 Nov 2026: the mark on them says where; the place words went).</summary>
    public static string GossipWords(SeatTag tags) => $"{E} Chat with the guest.";

    /// <summary>The thrift find: Day 1's clean (his p1), then "Between customers: fix your thrift phone." (N100: it says when).</summary>
    public static string FindWords(int day, string thing)
    {
        thing = string.IsNullOrWhiteSpace(thing) ? "find" : thing;
        return day <= 1 ? $"Between customers: clean your thrift {thing}." : $"Between customers: fix your thrift {thing}.";
    }

    /// <summary>Whoever is on the way, said first when the line has room: "Nina's on the way."</summary>
    public static string OnTheWayWords(string name) => $"{Cap(string.IsNullOrWhiteSpace(name) ? "someone" : name)}'s on the way.";

    /// <summary>
    /// 2 Nov 2026 (D5): a device by one word, for a six-word line: the last word of its subject ("reunion film camera" is
    /// "camera", "pocket watch" is "watch", "Phone" is "phone"); "device" when it has no name.
    /// </summary>
    public static string ShortDevice(string subject)
    {
        subject = ReputationRules.InSentence(subject ?? "").Trim();
        if (string.IsNullOrWhiteSpace(subject)) return "device";
        int space = subject.LastIndexOf(' ');
        string last = (space >= 0 ? subject.Substring(space + 1) : subject).Trim('.', ',', ':', ';');
        return string.IsNullOrWhiteSpace(last) ? "device" : last.ToLowerInvariant();
    }

    // A quiet moment (see the header): the step worked out is a wait and nobody needs Ace, so the line offers the first thing to
    // do while waiting in P's order, with its own pin, naming whoever is on the way first when the line has room.
    private void QuietStep(DayClock clock, float now, Downtime.Job was)
    {
        quietJob = Downtime.Job.None;
        if (!replaceable || impatient != null || clock == null || clock.DayOver || !Downtime.NobodyNeedsAce) return;
        Transform keepWho = pinWho, keepMarkWho = markWho, keepFollow = markFollow;
        Vector3 keepPoint = pinPoint, keepMark = markPoint, keepPlaceAt = placeAt;
        string keepLabel = pinLabel, keepIcon = pinIcon, keepStepIcon = stepIcon;
        float keepRadius = markRadius;
        GuideMark.Place keepPlace = place;
        bool keepOverDrinks = markOverDrinks;
        Vector3 ace = interactor != null ? interactor.transform.position : Vector3.zero;
        string words = QuietWords(clock, ace, out Downtime.Job job);
        if (job == Downtime.Job.None || string.IsNullOrEmpty(words))
        {
            pinWho = keepWho;
            pinPoint = keepPoint;
            pinLabel = keepLabel;
            pinIcon = keepIcon;
            stepIcon = keepStepIcon;
            markWho = keepMarkWho;
            markFollow = keepFollow;
            markPoint = keepMark;
            markRadius = keepRadius;
            place = keepPlace;
            placeAt = keepPlaceAt;
            markOverDrinks = keepOverDrinks;
            return;
        }
        string lead = walker != null && Here(walker) ? OnTheWayWords(Called(walker)) : waitLead;
        if (lead.Length > 0 && !WordBudget.Over(lead + " " + words, WordBudget.DayNowLine)) words = lead + " " + words;   // 2 Nov 2026: six words
        // The first time each shows in a session: in full for the day's opening hint time, then the line.
        if (job != was) quietFullUntil = quietSeen.Add(job) ? now + Mathf.Clamp(spawner != null ? spawner.OpeningHintDuration : 6f, 3f, 10f) : now;
        quietJob = job;
        guiding = true;
        fallback = false;
        CarryingToBench = null;
        cardTitle = QuietTitle;
        cardStep = words;
        cardAlso = "";
        cardNow = "";
    }

    private string QuietWords(DayClock clock, Vector3 ace, out Downtime.Job job)
    {
        job = Downtime.Job.None;
        AtPlace(GuideMark.Place.None, Vector3.zero);   // 6 Nov 2026: a table or a guest is a thing, not a place (each case sets its own)
        // The crate in hand: the refill under way, to the machine (any spot on it takes the crate since 1 Nov).
        if (Downtime.CarryingCrate)
        {
            job = Downtime.Job.Refill;
            return AtPlace(GuideMark.Place.Machine, MachineFloor(),
                OverPlace(DrinksPoint(), DrinksPoint() - Vector3.up * .25f, .35f, FocusNameUI.DrinksName, NoteIcons.Machine, Pictured(NoteIcons.Machine, CarryCrateWords)));
        }
        Downtime.Job next = Downtime.Next(ace, out Component target);
        if (next == Downtime.Job.None || target == null) return "";
        job = next;
        // 2 Nov 2026 (D5): each pin an icon and one word, the mark on the shelf, the cup's table, the guest's head, the find.
        switch (next)
        {
            case Downtime.Job.Refill:
            {
                ShopInventory stock = ShopInventory.Instance;
                bool cups = stock != null && stock.MachineCups <= Downtime.RefillAt && stock.ShelfCups > 0;
                bool beans = stock != null && stock.MachineBeans <= Downtime.RefillAt && stock.ShelfBeans > 0;
                Vector3 top = FocusNameUI.TopOf(target.gameObject);
                return AtPlace(GuideMark.Place.BackShelf, ShelfFloor(target.transform),
                    OverPlace(top + Vector3.up * .25f, DeviceBounds.Centre(target.gameObject), .3f, BackShelfName, NoteIcons.BackShelf,
                        Pictured(NoteIcons.BackShelf, RefillWords(cups || !beans, beans))));
            }
            case Downtime.Job.Table:
            {
                // 7 Nov 2026 (Round 4, J; his n8 pick "carry the cups to the tray, then wipe"): the chore's three steps each say
                // their own thing: the cups (below), the return tray with the cups in hand, the wipe back at the table.
                if (target is CupReturn)
                {
                    Vector3 rtop = FocusNameUI.TopOf(target.gameObject);
                    return OverPlace(rtop + Vector3.up * .2f, DeviceBounds.Centre(target.gameObject), .2f, "Tray", NoteIcons.Table,
                        Pictured(NoteIcons.Table, CupReturn.CarryWords));
                }
                if (target is TableWipe wipe)
                {
                    DirtyCup first = wipe.Table != null ? wipe.Table.cups.Find(c => c != null && c.seat != null) : null;
                    SeatTag wtags = first != null ? SeatTags.Of(first.seat) : SeatTag.None;
                    Vector3 wtop = FocusNameUI.TopOf(target.gameObject);
                    return OverPlace(wtop + Vector3.up * .2f, DeviceBounds.Centre(target.gameObject), .12f, TableName, NoteIcons.Table,
                        Pictured(NoteIcons.Table, WipeWords(wtags)));
                }
                DirtyCup cup = target as DirtyCup;
                SeatTag tags = cup != null && cup.seat != null ? SeatTags.Of(cup.seat) : SeatTag.None;
                Vector3 top = FocusNameUI.TopOf(target.gameObject);
                return OverPlace(top + Vector3.up * .2f, DeviceBounds.Centre(target.gameObject), .12f, TableName, NoteIcons.Table,
                    Pictured(NoteIcons.Table, TableWords(tags)));
            }
            case Downtime.Job.Gossip:
            {
                PatronBrain guest = target as PatronBrain;
                TableSeat seat = guest != null ? guest.Seat as TableSeat : null;
                return OverPerson(target.transform, GuestName, GossipWords(seat != null ? SeatTags.Of(seat) : SeatTag.None));
            }
            case Downtime.Job.Find:
            {
                JobBase find = target as JobBase;
                SideProject marker = SideProject.Of(find);
                return OverJob(find, ThriftName, NoteIcons.Thrift, Pictured(NoteIcons.Thrift, FindWords(clock.Day, marker != null ? marker.thing : "find")));
            }
        }
        job = Downtime.Job.None;
        return "";
    }

    // A drink's step with the machine out of cups (none in hand) or of this drink's beans, and the back shelf not: fetch them
    // (never "apologise": that's only once the shelf is empty too, P's §2.5). A crate in hand: where it goes. Null otherwise.
    private string FetchWords(DrinkDefinition wanted, DrinkJob held)
    {
        ShopInventory stock = ShopInventory.Instance;
        if (stock == null) return null;
        if (Downtime.CarryingCrate)
            return AtPlace(GuideMark.Place.Machine, MachineFloor(),
                OverPlace(DrinksPoint(), DrinksPoint() - Vector3.up * .25f, .35f, FocusNameUI.DrinksName, NoteIcons.Machine, Pictured(NoteIcons.Machine, CarryCrateWords)));
        bool noCup = held == null && stock.MachineCups <= 0 && stock.ShelfCups > 0;
        bool noBeans = wanted != null && !stock.CanBrew(wanted) && stock.ShelfBeans > 0;
        if (!noCup && !noBeans) return null;
        GameObject back = BackShelf.Instance != null ? BackShelf.Instance.gameObject : null;
        Vector3 shelf = back != null ? FocusNameUI.TopOf(back) + Vector3.up * .25f : Vector3.zero;
        return AtPlace(GuideMark.Place.BackShelf, back != null ? ShelfFloor(back.transform) : Vector3.zero,
            OverPlace(shelf, back != null ? DeviceBounds.Centre(back) : Vector3.zero, .3f, BackShelfName, NoteIcons.BackShelf,
                Pictured(NoteIcons.BackShelf, noCup ? NoCupsLeftWords : NoBeansLeftWords)));
    }

    /// <summary>A customer as a sentence says them: "Grace", "the Officer" (his name is his job).</summary>
    public static string Called(CustomerBrain customer)
    {
        if (customer == null) return "the customer";
        CustomerProfile profile = customer.Identity != null ? customer.Identity.Profile : null;
        if (profile != null && profile.PersistentId == OfficerStory.ProfileId) return "the " + customer.CustomerName;
        return customer.CustomerName;
    }

    public static string Possessive(string name) => string.IsNullOrEmpty(name) ? "the customer's" : name.EndsWith("s") ? name + "'" : name + "'s";

    private static string Cap(string words) => string.IsNullOrEmpty(words) ? words : char.ToUpperInvariant(words[0]) + words.Substring(1);

    // The device by one word ("camera", "watch", "phone"; 2 Nov 2026, D5: "reunion film camera" made the line nine words).
    private static string ShortDevice(CustomerBrain customer, JobBase job)
    {
        string subject = job != null && job.Record != null ? job.Record.Subject : customer != null && customer.Record != null ? customer.Record.Subject : "";
        return ShortDevice(subject);
    }

    // How many orders are still open besides this customer's (true words for the visit-over card).
    private int OpenOrders(CustomerBrain except)
    {
        int n = 0;
        foreach (CustomerBrain c in present)
            if (c != null && c != except && c.WasAccepted && !c.IsLeaving && c.HasJob) n++;
        return n;
    }

    private bool OnBench(JobBase job)
    {
        if (StationInteractable.BenchHolds(job)) return true;
        if (drops != null)
            foreach (DropSpot drop in drops)
                if (drop != null && drop.Kind == DropSpot.SpotKind.Bench && drop.Holds(job))
                    return true;
        return false;
    }

    private string PlaceName(JobBase job) => OnBench(job) ? FocusNameUI.BenchName : FocusNameUI.TrayName;

    // ------------------------------------------------------------------ the pin and the mark (set with the words)

    private void ClearPin()
    {
        pinWho = null;
        pinPoint = Vector3.zero;
        pinLabel = "";
        pinIcon = "";
        stepIcon = "";
        markWho = markFollow = null;
        markPoint = Vector3.zero;
        markRadius = .25f;
        place = GuideMark.Place.None;
        placeAt = Vector3.zero;
        markOverDrinks = false;
        stepKind = DayOneHintTimer.Kind.Step;
    }

    private string Waiting(string words)
    {
        stepKind = DayOneHintTimer.Kind.Wait;
        return words;
    }

    private string Noting(string words)
    {
        stepKind = DayOneHintTimer.Kind.Note;
        return words;
    }

    // 2 Nov 2026 (D5): the line's own picture, for a line with no button icon (the item icons, a drink's cup, the note chips).
    private string Pictured(string icon, string words)
    {
        stepIcon = icon ?? "";
        return words;
    }

    // Over a person's head: their name (one word); the mark on their head.
    private string Over(CustomerBrain who, string words) => who != null ? OverPerson(who.transform, who.CustomerName, words) : words;

    private string OverPerson(Transform who, string label, string words)
    {
        if (who != null)
        {
            pinWho = who;
            pinPoint = Vector3.zero;
            pinLabel = label;
            pinIcon = "";
            markWho = who;
            markFollow = null;
            markPoint = Vector3.zero;
            // 6 Nov 2026 (N4 a): a person is a thing to go to, not a place: the ring on them, no disc.
            place = GuideMark.Place.None;
            placeAt = Vector3.zero;
            markOverDrinks = false;
        }
        return words;
    }

    // Over a place: the pin at <paramref name="pin"/> (a station's top) with its one word and its chip, the mark at
    // <paramref name="mark"/> with the place's size (metres).
    private string OverPlace(Vector3 pin, Vector3 mark, float size, string label, string icon, string words)
    {
        if (pin != Vector3.zero)
        {
            pinWho = null;
            pinPoint = pin;
            pinLabel = label;
            pinIcon = icon ?? "";
            markWho = markFollow = null;
            markPoint = mark != Vector3.zero ? mark : pin;
            markRadius = size;
            markOverDrinks = false;   // a place's ring keeps out of a close-up (only her drink's cap stays: OverCap)
        }
        return words;
    }

    // Over the device itself, named for where it is, wearing its picture; the mark follows the device (its drawn middle).
    // 6 Nov 2026 (N4 a): and the disc on the floor where Ace stands to take it (PlaceOf: the tray, the bench, the thrift shelf).
    private string OverJob(JobBase job, string label, string icon, string words)
    {
        if (job == null) return words;
        OverPlace(FocusNameUI.TopOf(job.gameObject) + Vector3.up * .12f, DeviceBounds.Centre(job.gameObject), .08f, label, icon, null);
        markFollow = job.transform;
        PlaceOf(job);
        return words;
    }

    // 6 Nov 2026 (Round 3, Builder D's N1 a; the calls page: "her drink's cap wears the mark, like everything the Now line names"):
    // the ring on her drink's cap, following the paddle it rides on (it sinks as it pours); the only ring the drinks close-up shows
    // (MarkOverDrinks). The pin and the disc stay the machine's. No paddle for the drink (another machine): the words alone.
    private string OverCap(BeverageSlot slot, string words)
    {
        Transform cap = CapOf(slot);
        if (cap == null) return words;
        markWho = null;
        markFollow = cap;
        markPoint = Vector3.zero;
        markOverDrinks = true;
        return words;
    }

    private readonly Dictionary<BeverageSlot, Transform> caps = new();

    private static BeverageSlot SlotOf(DrinkDefinition drink)
    {
        if (drink == null) return null;
        foreach (BeverageSlot s in FindObjectsByType<BeverageSlot>(FindObjectsInactive.Exclude))
            if (s != null && s.drink == drink) return s;
        return null;
    }

    // The paddle a nozzle's cap rides on (BeveragePaddleMotion: the cap is its child since Buttons 1), found once a nozzle.
    private Transform CapOf(BeverageSlot slot)
    {
        if (slot == null) return null;
        if (caps.TryGetValue(slot, out Transform known) && known != null) return known;
        Transform found = null;
        foreach (BeveragePaddleMotion m in FindObjectsByType<BeveragePaddleMotion>(FindObjectsInactive.Exclude))
            if (m != null && m.slot == slot) { found = m.transform; break; }
        caps[slot] = found;
        return found;
    }

    // ------------------------------------------------------------------ the places (6 Nov 2026, N4 a)
    //
    // His words (M07, Day 2): "just highlight on the floor where the player should have to go so that when the player is there,
    // they just know automatically, hey, you're at the right location". A step that sends Ace somewhere names the place, and
    // GuideMark lays a disc on the floor where he stands to use it: a station's stand point (the till, the bench, the drinks
    // machine), the counter's staff side across from the device on the intake tray, the floor in front of a shelf (the back
    // shelf, the thrift shelf). A ring on a thing says "this"; the disc says "here" (his pick N4 a: both, kept apart).

    // The step's place and the disc's middle on the floor; a place with no floor point is no place. Returns the words, so a
    // step can say it in its return.
    private string AtPlace(GuideMark.Place kind, Vector3 floor, string words = null)
    {
        bool known = kind != GuideMark.Place.None && floor != Vector3.zero;
        place = known ? kind : GuideMark.Place.None;
        placeAt = known ? floor : Vector3.zero;
        return words;
    }

    // A place with no thing to take there (the till's stand: "Go behind the counter."): the pin over it and the disc on the
    // floor; no ring (it marked the floor there until 6 Nov: the disc is that mark now).
    private string OverStand(Vector3 pin, string label, GuideMark.Place kind, Vector3 floor, string words)
    {
        if (pin != Vector3.zero)
        {
            pinWho = null;
            pinPoint = pin;
            pinLabel = label;
            pinIcon = "";
            markWho = markFollow = null;
            markPoint = Vector3.zero;
        }
        return AtPlace(kind, floor, words);
    }

    // Where a device is, as a place: in Ace's hands, none; the find on its shelf, the thrift shelf; on the bench (or the find on
    // the bench's corner), the bench; anywhere else, the intake tray (the only other place a device lies: PlaceName).
    private void PlaceOf(JobBase job)
    {
        if (job == null || carry != null && carry.Contains(job)) { AtPlace(GuideMark.Place.None, Vector3.zero); return; }
        ThriftShelf shelf = ThriftShelf.Instance;
        bool find = shelf != null && shelf.Find == job;
        if (find && shelf.OnTheShelf) { AtPlace(GuideMark.Place.ThriftShelf, ShelfFloor(shelf.transform)); return; }
        if (OnBench(job) || find && shelf.OnTheCorner) { AtPlace(GuideMark.Place.Bench, BenchFloor()); return; }
        if (find) { AtPlace(GuideMark.Place.None, Vector3.zero); return; }   // flying between them
        AtPlace(GuideMark.Place.Tray, TrayFloor(job));
    }

    /// <summary>6 Nov 2026 (N4 a): the floor point of a place, as the Now line's disc puts it (labs; job: the device on the tray).</summary>
    public Vector3 FloorOf(GuideMark.Place kind, JobBase job = null) => kind switch
    {
        GuideMark.Place.Counter => CounterFloor(),
        GuideMark.Place.Tray => TrayFloor(job),
        GuideMark.Place.Bench => BenchFloor(),
        GuideMark.Place.Machine => MachineFloor(),
        GuideMark.Place.BackShelf => BackShelf.Instance != null ? ShelfFloor(BackShelf.Instance.transform) : Vector3.zero,
        GuideMark.Place.ThriftShelf => ThriftShelf.Instance != null ? ShelfFloor(ThriftShelf.Instance.transform) : Vector3.zero,
        _ => Vector3.zero,
    };

    // The till's stand point, on the floor (the scene keeps it at floor level: y 0).
    private Vector3 CounterFloor()
    {
        Transform stand = interactor != null && interactor.CounterStation != null ? interactor.CounterStation.StandPoint : null;
        return stand != null ? stand.position : Vector3.zero;
    }

    private Vector3 BenchFloor()
    {
        Transform stand = interactor != null && interactor.BenchStation != null ? interactor.BenchStation.StandPoint : null;
        return stand != null ? stand.position : Vector3.zero;
    }

    // The drinks machine's stand point; without one, the floor in front of the machine.
    private Vector3 MachineFloor()
    {
        Transform stand = interactor != null && interactor.DrinksStation != null ? interactor.DrinksStation.StandPoint : null;
        if (stand != null) return stand.position;
        BeverageStation found = FindAnyObjectByType<BeverageStation>();
        if (found != null) return ShelfFloor(found.transform);
        if (machine == null) machine = FindAnyObjectByType<EspressoMachine>();
        return machine != null ? ShelfFloor(machine.transform) : Vector3.zero;
    }

    /// <summary>How far along the counter (metres, either way) the tray's disc slides from the till's stand to stand across
    /// from the device on its tray (the open trays reach 1.6 m either side of the middle).</summary>
    public const float TraySlide = 2.2f;

    // The intake tray as a place: the till's stand, slid along the counter (the stand's own right, flat) to stand across from
    // the device (its tray), on the walkable floor; with no device, or no floor there, the stand itself.
    private Vector3 TrayFloor(JobBase job)
    {
        Vector3 stand = CounterFloor();
        Transform standPoint = interactor != null && interactor.CounterStation != null ? interactor.CounterStation.StandPoint : null;
        if (stand == Vector3.zero || job == null || standPoint == null) return stand;
        Vector3 across = standPoint.right;
        across.y = 0f;
        if (across.sqrMagnitude < 1e-6f) return stand;
        across.Normalize();
        float side = Mathf.Clamp(Vector3.Dot(job.transform.position - stand, across), -TraySlide, TraySlide);
        Vector3 floor = stand + across * side;
        if (Mathf.Abs(side) < .2f) return stand;
        return NavMesh.SamplePosition(floor, out NavMeshHit hit, .6f, NavMesh.AllAreas)
            ? new Vector3(hit.position.x, stand.y, hit.position.z) : stand;
    }

    // In front of a shelf (or a machine without a stand point): the walkable floor nearest it at the café's floor height; when
    // the floor runs under it (nothing carved there), pushed out toward the staff's side (the till) past its edge. Worked out
    // again only when the thing has moved (Arrange).
    private Vector3 ShelfFloor(Transform thing)
    {
        if (thing == null) return Vector3.zero;
        if (shelfFloors.TryGetValue(thing, out var known) && (known.at - thing.position).sqrMagnitude < 1e-4f) return known.floor;
        Vector3 floor = Vector3.zero;
        bool drawn = DeviceBounds.TryGet(thing.gameObject, out Bounds b);
        Vector3 middle = drawn ? b.center : thing.position;
        Vector3 extents = drawn ? b.extents : Vector3.zero;
        Vector3 till = CounterFloor();
        float floorY = till != Vector3.zero ? till.y : 0f;
        var probe = new Vector3(middle.x, floorY, middle.z);
        if (NavMesh.SamplePosition(probe, out NavMeshHit hit, 2f, NavMesh.AllAreas))
        {
            floor = new Vector3(hit.position.x, floorY, hit.position.z);
            Vector3 flat = floor - probe;
            flat.y = 0f;
            if (flat.magnitude < .3f && till != Vector3.zero)
            {
                // The floor under it is walkable: step out toward the till's side, past its edge, onto the floor.
                Vector3 toward = till - probe;
                toward.y = 0f;
                if (toward.sqrMagnitude > 1e-4f)
                {
                    toward.Normalize();
                    float reach = Vector3.Dot(extents, new Vector3(Mathf.Abs(toward.x), 0f, Mathf.Abs(toward.z))) + .35f;
                    if (NavMesh.SamplePosition(probe + toward * reach, out NavMeshHit outside, .8f, NavMesh.AllAreas))
                        floor = new Vector3(outside.position.x, floorY, outside.position.z);
                }
            }
        }
        shelfFloors[thing] = (thing.position, floor);
        return floor;
    }

    private Vector3 DrinksPoint()
    {
        if (drinksTop != Vector3.zero) return drinksTop;
        GameObject station = interactor != null && interactor.DrinksStation != null ? interactor.DrinksStation.gameObject : null;
        if (station == null)
        {
            BeverageStation found = FindAnyObjectByType<BeverageStation>();
            station = found != null ? found.gameObject : null;
        }
        drinksTop = station != null ? FocusNameUI.TopOf(station) + Vector3.up * .25f : Vector3.zero;
        return drinksTop;
    }

    private Vector3 BenchPoint()
    {
        if (benchTop != Vector3.zero) return benchTop;
        DropSpot spot = FocusNameUI.SpotOf(DropSpot.SpotKind.Bench);
        benchTop = spot != null ? FocusNameUI.TopOf(spot.gameObject) + Vector3.up * .25f : Vector3.zero;
        return benchTop;
    }

    private Vector3 TrayPoint()
    {
        if (trayTop != Vector3.zero) return trayTop;
        DropSpot spot = FocusNameUI.SpotOf(DropSpot.SpotKind.Counter);
        trayTop = spot != null ? FocusNameUI.TopOf(spot.gameObject) + Vector3.up * .25f : Vector3.zero;
        return trayTop;
    }

    // The floor behind the till, where Ace stands to take orders.
    private Vector3 CounterStand()
    {
        Transform stand = interactor != null && interactor.CounterStation != null ? interactor.CounterStation.StandPoint : null;
        return stand != null ? stand.position + Vector3.up * .2f : Vector3.zero;
    }

    // ------------------------------------------------------------------ the first impatient customer (any day)

    // The first time someone waiting on Ace gets frustrated (their sweat drop: NpcBeats), one card says what to do; once a
    // day until Ace has reassured someone. True while the card is up.
    private bool WatchImpatience(DayClock clock, float now)
    {
        if (impatient != null)
        {
            // Their phone needs Ace now (support rang, or the call dropped): that's the fix, not a walk over to reassure (the
            // veteran, run 2: "GETTING IMPATIENT" stayed up while the prompt read "[E] Answer support" for the same customer).
            bool over = ReassuredOnce || !impatient.isActiveAndEnabled || impatient.IsLeaving || !impatient.ShowsPatience
                || impatient.JobNeedsAttention
                || impatient.PatienceFraction >= SweatDropAt + .05f || now >= impatientUntil;
            if (!over) return true;
            impatient = null;
            return false;
        }
        if (ReassuredOnce || impatienceDay == hintDay || !clock.IsOpen) return false;
        foreach (CustomerBrain c in present)
        {
            if (!Frustrated(c)) continue;
            impatient = c;
            impatientUntil = now + ImpatienceSeconds;
            impatienceDay = hintDay;
            // At a repair-bar stool E reaches them over the counter from the bench; anywhere else it's a walk over (23 Oct).
            impatientText = c.ClaimedSpot is TableSeat stool && stool.RepairBar ? ReassureWords(c.CustomerName) : WalkOverReassureWords(c.CustomerName);
            return true;
        }
        return false;
    }

    /// <summary>Waiting on Ace (their job taken), frustrated (the sweat drop), and reassuring would help them now.</summary>
    public static bool Frustrated(CustomerBrain c)
    {
        if (c == null || !c.isActiveAndEnabled || c.IsLeaving || !c.WasAccepted || !c.ShowsPatience) return false;
        if (c.IsCounterRepair || c.JobNeedsAttention || !c.CanReassure) return false;
        NpcBeats beats = c.GetComponent<NpcBeats>();
        return beats != null ? beats.CurrentMood() >= NpcBeats.Mood.Frustrated : c.PatienceFraction < SweatDropAt;
    }

    // Ace reassured someone: their patience jumped and the reassurance is cooling down (CustomerBrain.Reassure). A drink or
    // a hand-back raises patience too, but leaves reassuring possible.
    private void WatchReassurance()
    {
        if (ReassuredOnce) return;
        foreach (CustomerBrain c in present)
        {
            if (c == null || !c.isActiveAndEnabled || c.IsLeaving || !c.WasAccepted) continue;
            float p = c.PatienceFraction;
            bool can = c.CanReassure;
            if (lastPatience.TryGetValue(c, out Vector2 was) && was.y > .5f && !can && p - was.x >= .1f && p < .88f)
                ReassuredOnce = true;
            lastPatience[c] = new Vector2(p, can ? 1f : 0f);
        }
    }

    // ------------------------------------------------------------------ Ace on his first day

    // Day 1's controls strip (how to walk and use) until Ace has walked a few metres and used E; "You" over him for his first
    // seconds, until he moves. (At night the night's own "You" is UiPins' to keep: HideSelf leaves it.)
    private void WatchAce(DayClock clock, bool night, float now)
    {
        bool dayOne = clock != null && clock.Day == 1 && !night && !clock.DayOver;
        Transform ace = interactor != null ? interactor.transform : null;
        if (!dayOne || ace == null)
        {
            MovementHintWanted = false;
            SelfPin(false);
            return;
        }
        Vector3 at = ace.position;
        if (aceKnown)
        {
            Vector3 d = at - aceLast;
            d.y = 0f;
            float step = d.magnitude;
            if (step < 2f) walked += step;   // a jump (a lab putting him somewhere) isn't walking
        }
        aceLast = at;
        aceKnown = true;
        bool talking = conversation != null && conversation.InConversation;
        bool pressed = Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame || PadInput.Pressed(PadButton.South);
        if (pressed && (promptWas || talking)) usedE = true;
        promptWas = interactor != null && !string.IsNullOrEmpty(interactor.CurrentPrompt);
        MovementHintWanted = !(walked >= WalkMetres && usedE);

        if (!selfDone)
        {
            if (selfSince < 0f)
            {
                selfSince = now;
                selfFrom = at;
            }
            Vector3 moved = at - selfFrom;
            moved.y = 0f;
            if (moved.magnitude >= SelfMetres || now - selfSince >= SelfSeconds || talking) selfDone = true;
        }
        SelfPin(!selfDone && view != null && view.OverheadShown);
    }

    private void SelfPin(bool on)
    {
        UiPins pins = on ? UiPins.Ensure() : UiPins.Instance;
        if (pins == null) return;
        if (on && interactor != null) pins.ShowSelf(SelfWords, interactor.transform);
        else pins.HideSelf();
    }

    private void GuidePin(bool on)
    {
        Transform who = null;
        Vector3 point = Vector3.zero;
        string label = "", icon = "";
        bool pinOn = on, markOn = on, placeOn = on, namesAPlace = false, overDrinks = false;
        if (on)
        {
            if (impatient != null)
            {
                who = impatient.transform;
                label = impatient.CustomerName;
            }
            else
            {
                who = pinWho;
                point = pinPoint;
                label = pinLabel;
                icon = pinIcon;
            }
            pinOn = view != null && view.OverheadShown && !string.IsNullOrEmpty(label) && (who != null || point != Vector3.zero);
            // 2 Nov 2026 (D5): the mark in both views, never in a close-up (the bench has its glow, the machine its own light).
            // 6 Nov 2026 (N1 a): but for the ring on her drink's cap in the drinks close-up (the selection no longer starts on it).
            overDrinks = MarkOverDrinks && interactor != null && interactor.IsAtBeverageStation;
            markOn = (MarkWho != null || MarkFollow != null || MarkPoint != Vector3.zero) && (!(interactor != null && interactor.InCloseUp) || overDrinks);
            // 6 Nov 2026 (N4 a): the disc on the floor at the place the line names, in both views, never in a close-up.
            namesAPlace = PlaceKind != GuideMark.Place.None && PlacePoint != Vector3.zero;
            placeOn = namesAPlace && !(interactor != null && interactor.InCloseUp);
        }
        UiPins pins = pinOn ? UiPins.Ensure() : UiPins.Instance;
        if (pins != null)
        {
            // 26 Oct 2026 (Icons on notes): the chip on its pin; 2 Nov 2026: the pin's own chip, one word after it.
            if (pinOn) pins.ShowGuide(label, who, point, impatient == null ? icon : "");
            else pins.HideGuide();
        }
        GuideMark mark = markOn || placeOn ? GuideMark.Ensure() : GuideMark.Instance;
        if (mark == null) return;
        if (markOn) markPopped |= mark.Show(MarkWho, MarkPoint, MarkRadius, MarkFollow, overDrinks);
        else mark.Hide();
        // The ring and the disc landing in one frame sound once (GuideMark.PopSound); either landing quiets the line's tick.
        if (placeOn) markPopped |= mark.ShowPlace(PlaceKind, PlacePoint);
        else mark.HidePlace(on && !namesAPlace);   // the line moved on to no place: forgotten; hidden for a moment: kept
    }

    // The mark landed on a new thing this frame (its pop sounded): the line's tick stands aside (one sound for one change).
    private bool markPopped;

    // ------------------------------------------------------------------ drawing the card

    // THE LOOK (playtest 7): one dark plate, the skin's band (the night's notes and speech boxes, the one style that read in
    // every photo), with the amber bar down its left; the title in amber, the step in the band's cream, bold. In full: the
    // title (20 px) over the step (26 px), and a second, smaller line under it when there is one; the line: the step alone
    // at 26 px, as wide as it needs. Top left under the tabs by day, the same place at night. (It was the phone's paper with
    // a green title at 21 px, settling to 18 px: the smallest, palest type on the screen, the reviewers.)
    // CHECKLIST V2 (14 Oct 2026, §5.6): no guide card at the bench. The bench's own card (BenchCards: her words, the tool's
    // icon big with its verb) and the glow on the next thing to touch are the guide there; the Day 1 card said the step a
    // fourth time ("Take the cloth (click it) to clean the smudge."). Only the impatience card shows at the bench, in the
    // bench's own keys (at the bench E takes the device away and A uses the tool) and with no title (its words say it), at
    // the bottom middle 26 px up (the stage's zone U6: the prompt line it used to sit over is gone).
    private static readonly string TitleColour = UiSkin.HexOf(UiSkin.Gold);
    private static readonly string AlsoColour = UiSkin.HexOf(UiSkin.BandFaint);
    private const float Below = 16f;
    // 26 Oct 2026 (HUD 3): the line's widest is 740, not 800, so it stops 16 px short of the window top centre (its left
    // edge is 780 px in; the Now line starts 24 in). A longer line wraps to two, as before.
    private const float CardWidth = 560f, BenchCardWidth = 580f, CompactWidth = 740f;
    // 20 Oct (Bench 6 on his Mac): at the bench the one-line card is the impatience alert, and it lives in the stage's zone U6
    // (580 px across the top middle, BenchStageContract); in Baloo 2 at 26 px the line ran 658 px, so there it wraps instead
    // (the full card at the bench is 580 too, and doesn't grow when it pulses).
    private const float BenchAlertWidth = 580f;
    private const float BenchCardBottom = 26f;   // the stage's zone U6 (966-1054 px down at 1080p)
    /// <summary>The step's size (the full card's and the line's), the title's, and the second line's (reference pixels).
    /// 7 Nov 2026 (Round 5, T's note): the title and the second line at the 22 px floor (they were 20; RefillGuide's card is 22).</summary>
    public const float FullSize = 26f, CompactSize = 26f, TitleSize = 22f, AlsoSize = 22f;
    private const float PadLeft = 26f, PadRight = 18f, PadFull = 12f, PadCompact = 9f;
    /// <summary>The change pulse: 1.06 to 1 over this long, with the tick.</summary>
    public const float ChangePulseSeconds = .25f;

    private float WantedY() => -(TicketRailUI.BottomEdge > 0f ? TicketRailUI.BottomEdge + Below : 24f);

    private void Present(float now)
    {
        bool bench = inspector != null && inspector.IsHoldingItem;
        DayOneHintTimer.Look look;
        string title, step, also, line;
        if (impatient != null)
        {
            look = DayOneHintTimer.Look.Full;
            title = bench ? "" : ImpatientTitle;
            step = bench ? BenchReassureWords(impatient.CustomerName) : impatientText;
            also = "";
        }
        else if (quietJob != Downtime.Job.None && guiding && !bench)
        {
            // 24 Oct 2026 (Days): a quiet moment's waiting job: in full the first time each shows in a session, then the line.
            look = now < quietFullUntil ? DayOneHintTimer.Look.Full : DayOneHintTimer.Look.Compact;
            title = QuietTitle;
            step = cardStep;
            also = "";
            ShowingWaitingJob = quietJob;
        }
        else if (guiding && !bench)
        {
            look = fallback ? DayOneHintTimer.Look.Compact : toast.LookAt(now);
            title = cardTitle;
            step = cardStep;
            also = cardAlso;
        }
        else
        {
            look = DayOneHintTimer.Look.Hidden;
            title = step = also = "";
        }
        // The line: the step, or the first card's shorter words once it has settled.
        line = look == DayOneHintTimer.Look.Compact && cardNow.Length > 0 ? cardNow : step;
        Draw(look, title, step, also, line, bench, false, now);
    }

    // The night's line (NightCycle.NowLine), hidden while a night card, the phone or a scene has the screen.
    private void PresentNight(float now)
    {
        string line = NightCycle.NowLine;
        bool blocked = PausePhone.Paused || NightCycle.Instance == null || NightCycle.Instance.Now != NightCycle.Phase.Night
            || (conversation != null && conversation.InConversation) || sourceText == null || !sourceText.gameObject.activeInHierarchy;
        if (blocked || string.IsNullOrEmpty(line))
        {
            Show(false);
            GuidePin(false);
            return;
        }
        Draw(DayOneHintTimer.Look.Compact, "", line, "", line, false, true, now);
    }

    private bool shownNight;
    // 26 Oct 2026 (Icons on notes): the chip the line asks for, and the one drawn ("" when it would have cost a line).
    private string shownWanted = "", shownIcon = "";

    private void Draw(DayOneHintTimer.Look look, string title, string step, string also, string line, bool bench, bool night, float now)
    {
        if (look == DayOneHintTimer.Look.Hidden || string.IsNullOrEmpty(step))
        {
            Show(false);
            GuidePin(false);
            return;
        }
        if (panel == null && !CreatePanel()) return;

        // Built only when a word, the look or the place changes (nothing is allocated on the frames between).
        // 26 Oct 2026 (Icons on notes): the line's chip (NoteIcons: by night the Now line's state, by day the marked lines).
        // 2 Nov 2026 (D5): by day the step's own picture first (Pictured: a device, a drink, the machine), never on a line that
        // already shows a button's icon; the impatience card's words carry their button.
        string words = look == DayOneHintTimer.Look.Compact ? line : step;
        string icon = bench ? "" : night ? NightCycle.NowIcon
            : NoteIcons.HasIcon(words) || impatient != null ? "" : stepIcon.Length > 0 ? stepIcon : NoteIcons.ForDayLine(words);
        if (shownText == null || look != shownLook || bench != shownAtBench || step != shownStep || title != shownTitle || also != shownAlso || line != shownLine
            || icon != shownWanted)
        {
            // 26 Oct 2026 (Icons on notes): the chip before the step, only if the words keep their line count beside it.
            bool compactLook = look == DayOneHintTimer.Look.Compact;
            hint.fontSize = compactLook ? CompactSize : FullSize;
            string chip = NoteIcons.Chip(hint, icon, $"<b>{(compactLook ? line : step)}</b>",
                (compactLook ? CompactWidth : CardWidth) - PadLeft - PadRight);
            // The step bold (it instructs: "your text needs to be bolder"); the title bold in amber; the second line plain.
            string text = look == DayOneHintTimer.Look.Compact ? $"{chip}<b>{line}</b>"
                : (title.Length > 0 ? $"<size={TitleSize}><color={TitleColour}><b>{title}</b></color></size>\n" : "") + $"{chip}<b>{step}</b>"
                  + (also.Length > 0 ? $"\n<size={AlsoSize}><color={AlsoColour}>{also}</color></size>" : "");
            shownWanted = icon;
            shownIcon = chip.Length > 0 ? icon : "";
            Layout(text, look, bench);
            // The line changed: one pulse and a soft tick (not for the same words drawn again in another look).
            if (line != shownLine && !string.IsNullOrEmpty(shownLine) || shownText == null)
            {
                changedAt = now;
                lineChanged = true;   // the tick waits for the mark: if the mark pops on a new thing this frame, the pop is the sound
            }
            shownText = text;
            shownLook = look;
            shownAtBench = bench;
            shownStep = step;
            shownTitle = title;
            shownAlso = also;
            shownLine = line;
            shownNight = night;
        }
        Show(true);
        Follow();
        // Stuck: back in full with one pulse (no sound). Changed: one pulse with the tick.
        float stuck = impatient == null && !fallback && !night && quietJob == Downtime.Job.None ? toast.PulseAt(now) : 0f;
        float change = Mathf.Clamp01(1f - (now - changedAt) / ChangePulseSeconds);
        float pulse = Mathf.Max(stuck, change);
        // At the bench the card is the impatience alert in the stage's zone U6 (580 px wide): it pulses by its edge's colour
        // only, never by size, so it never grows out of its zone over the work (20 Oct, Bench 6).
        float s = bench ? 1f : 1f + .06f * pulse;
        panelRect.localScale = new Vector3(s, s, 1f);
        if (edge != null) edge.color = Color.Lerp(UiSkin.Gold, UiSkin.Paper, stuck);
        markPopped = false;
        GuidePin(!night);
        // 2 Nov 2026 (D5): one sound for one change: the mark's pop when it landed on a new thing, else the line's tick.
        if (lineChanged && !markPopped) Sfx.Play2D(ChangeCue);
        lineChanged = false;
    }

    private bool lineChanged;

    // The card's size for its words: full, the title and the step in a 560 px card (580 at the bench), as tall as they
    // need; the line, the step alone, as wide as it needs up to 800 px (a second line of words when it must).
    private void Layout(string text, DayOneHintTimer.Look look, bool bench)
    {
        bool compact = look == DayOneHintTimer.Look.Compact;
        hint.enableAutoSizing = false;
        hint.fontSize = compact ? CompactSize : FullSize;
        hint.text = text;
        float most = compact ? (bench ? BenchAlertWidth : CompactWidth) : bench ? BenchCardWidth : CardWidth;
        float pad = compact ? PadCompact : PadFull;
        Vector2 words = hint.GetPreferredValues(text, most - PadLeft - PadRight, 0f);
        float width = compact ? Mathf.Min(most, Mathf.Ceil(words.x) + PadLeft + PadRight + 2f) : most;
        float height = Mathf.Max(compact ? 46f : 72f, Mathf.Ceil(words.y) + 2f * pad);
        panelRect.sizeDelta = new Vector2(width, height);
        RectTransform label = hint.rectTransform;
        label.offsetMin = new Vector2(PadLeft, pad);
        label.offsetMax = new Vector2(-PadRight, -pad);
        if (bench != placedAtBench || float.IsNaN(panelY))
        {
            placedAtBench = bench;
            panelY = float.NaN;
            if (bench)
            {
                panelRect.anchorMin = panelRect.anchorMax = new Vector2(.5f, 0f);
                panelRect.pivot = new Vector2(.5f, 0f);
            }
            else
            {
                panelRect.anchorMin = panelRect.anchorMax = new Vector2(0f, 1f);
                panelRect.pivot = new Vector2(0f, 1f);
            }
        }
    }

    private void Follow()
    {
        if (panelRect == null) return;
        if (placedAtBench)
        {
            panelRect.anchoredPosition = new Vector2(0f, BenchCardBottom);
            return;
        }
        float want = WantedY();
        if (float.IsNaN(panelY) || !panel.activeSelf) panelY = want;
        else panelY = Mathf.Lerp(panelY, want, 1f - Mathf.Exp(-12f * UiClock.Delta));
        if (Mathf.Abs(panelY - want) < .5f) panelY = want;
        panelRect.anchoredPosition = new Vector2(UiSkin.Margin, panelY);
    }

    private bool CreatePanel()
    {
        if (sourceText == null) return false;
        Canvas canvas = sourceText.GetComponentInParent<Canvas>();
        if (canvas == null || canvas.rootCanvas.renderMode == RenderMode.WorldSpace) return false;
        canvas = canvas.rootCanvas;
        panel = new GameObject("Now line (runtime)", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        RectTransform rect = panel.GetComponent<RectTransform>();
        panelRect = rect;
        rect.SetParent(canvas.transform, false);
        rect.anchorMin = rect.anchorMax = new Vector2(0f, 1f);
        rect.pivot = new Vector2(0f, 1f);
        rect.anchoredPosition = new Vector2(UiSkin.Margin, WantedY());
        rect.sizeDelta = new Vector2(CardWidth, 104f);
        // The skin's band: the dark plate the night's notes and speech boxes sit on.
        UiSkin.Paint(rect, UiSkin.Band, UiSkin.Radius);
        var shadow = panel.AddComponent<Shadow>();
        shadow.effectColor = new Color(0f, 0f, 0f, .35f);
        shadow.effectDistance = new Vector2(0f, -3f);
        // The amber bar down the plate's left edge (paper for the moment of the stuck card's one pulse).
        edge = UiSkin.Paint(new GameObject("Edge", typeof(RectTransform)).GetComponent<RectTransform>(), UiSkin.Gold, 3f);
        RectTransform edgeRect = edge.rectTransform;
        edgeRect.SetParent(rect, false);
        edgeRect.anchorMin = new Vector2(0f, 0f);
        edgeRect.anchorMax = new Vector2(0f, 1f);
        edgeRect.pivot = new Vector2(0f, .5f);
        edgeRect.offsetMin = new Vector2(8f, 9f);
        edgeRect.offsetMax = new Vector2(13f, -9f);

        GameObject label = new GameObject("Hint", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        RectTransform labelRect = label.GetComponent<RectTransform>();
        labelRect.SetParent(rect, false);
        labelRect.anchorMin = Vector2.zero;
        labelRect.anchorMax = Vector2.one;
        labelRect.offsetMin = new Vector2(PadLeft, PadFull);
        labelRect.offsetMax = new Vector2(-PadRight, -PadFull);
        hint = label.GetComponent<TextMeshProUGUI>();
        hint.font = sourceText.font;
        UiSkin.UseFont(hint);
        hint.fontSize = FullSize;
        hint.enableAutoSizing = false;
        hint.textWrappingMode = TextWrappingModes.Normal;
        hint.color = UiSkin.BandText;
        hint.alignment = TextAlignmentOptions.MidlineLeft;
        hint.raycastTarget = false;
        placedAtBench = false;
        panel.SetActive(false);
        return true;
    }

    private void Show(bool visible)
    {
        if (panel != null && panel.activeSelf != visible) panel.SetActive(visible);
        if (!visible) { shownText = null; shownLine = ""; }
    }

    private void OnDisable()
    {
        toast.Dismiss();
        ShowingWaitingJob = Downtime.Job.None;   // 24 Oct 2026 (Days)
        Show(false);
        GuidePin(false);
        SelfPin(false);
        CarryingToBench = null;
    }

    private void OnDestroy()
    {
        if (panel != null) Destroy(panel);
    }
}

// Time/input-independent policy, covered by the Edit Mode checks (Checks › Day 1 onboarding).
//
// PLAYTEST 4: a step's card stays until the step changes. In full for its duration (the day's Opening Hint Duration, 3 to
// 10 s), then a compact line; still the same step StuckAfter seconds later, it comes back in full once, with one pulse, and
// stays in full. A step seen before (the player went back a step, or a conversation came between) comes back compact. A
// waiting card (nothing for the player to do yet) settles and never pulses; a note (a visit is over) shows once, in full, for
// its duration, and goes. Observing the step on screen again never restarts its timing.
public sealed class DayOneHintTimer
{
    public enum Look { Hidden, Full, Compact }
    public enum Kind { Step, Wait, Note }

    /// <summary>Compact this long with no progress: the card comes back in full, once, with one pulse.</summary>
    public const float StuckAfter = 10f;
    public const float PulseSeconds = .6f;

    private readonly HashSet<string> shown = new();
    private string current;
    private Kind kind;
    private float fullUntil, remindAt;

    /// <summary>The step on screen now. True when the card's words change (a new step).</summary>
    public bool Observe(string key, float now, float duration, Kind stepKind = Kind.Step)
    {
        if (key == current) return false;
        if (string.IsNullOrEmpty(key))
        {
            Dismiss();
            return false;
        }
        bool again = !shown.Add(key);
        if (again && stepKind == Kind.Note)
        {
            Dismiss();
            return false;
        }
        current = key;
        kind = stepKind;
        fullUntil = again ? now : now + Mathf.Clamp(duration, 3f, 10f);
        remindAt = fullUntil + StuckAfter;
        return true;
    }

    public Look LookAt(float now)
    {
        if (current == null) return Look.Hidden;
        if (now < fullUntil) return Look.Full;
        if (kind == Kind.Note) return Look.Hidden;
        if (kind == Kind.Step && now >= remindAt) return Look.Full;
        return Look.Compact;
    }

    public bool IsVisible(float now) => LookAt(now) != Look.Hidden;
    /// <summary>The step has been stuck long enough to come back in full.</summary>
    public bool Reminding(float now) => current != null && kind == Kind.Step && now >= remindAt;
    /// <summary>The one pulse as the card comes back in full: 0 to 1 and back over PulseSeconds, then 0.</summary>
    public float PulseAt(float now) => !Reminding(now) || now - remindAt >= PulseSeconds ? 0f : Mathf.Sin((now - remindAt) / PulseSeconds * Mathf.PI);
    public string Current => current;
    public void Dismiss() => current = null;
    public void Reset()
    {
        Dismiss();
        shown.Clear();
    }
}
