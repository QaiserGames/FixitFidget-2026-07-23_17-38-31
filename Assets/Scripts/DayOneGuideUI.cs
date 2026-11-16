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
//   - (In the overhead view a pin named the step's target over it, and "You" stood over Ace for his first seconds, from 10 Oct
//     to 8 Nov 2026: gone in Round 6 with every mark, see below.)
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
//   - (THE MARK, a ring on the screen round the thing each step named, and THE PINS, an icon and one word over it, were built
//     here on 2 Nov and went on 8 Nov 2026: below.)
//
// 6 NOV 2026 (his playtest; his pick N4 a): each step names, beside its thing, the PLACE it sends Ace to (AtPlace: PlaceKind,
// PlacePoint, where he stands to use it): the counter (the till's stand), the intake tray (the counter's staff side across from
// the device's tray), the bench (carrying a device to it, a device on it), the drinks machine (every step at it), the back shelf
// (fetch, refill), the thrift shelf (the find on it; the find on the bench's corner is the bench). A person is a thing, not a
// place, and so are a table and a guest. And (Builder D's N1 a): with an empty cup at the machine the line names the goal, "Pour
// Latte for Nina." with the drink's picture (PourWords), not the button ("✕ Place the cup under Latte." could stand beside the
// machine's own "✕ Pour Coffee").
//
// 8 NOV 2026 (Round 6; his verdict of 7 Nov after playing it: "god we went backwards. when i say highlight, my vision really isn't
// to hold the players hand. we literally are doing a highlighted circle on everything and it looks so sooo ugly, all i wanted was
// that gta highlight where if a player dropped an item, the player knows where on the floor they must be on ... only in the
// tutorial aspect of the game ... everything i say must LOOK exceptional on both first person and isometric ... More icons and
// less words are always better"; his calls 1-3, approved). EVERY MARK OUT: the ring on things, the screen-space floor disc, the
// pins ("Drinks" over the machine, "You" over Ace), the quiet rings. IN THEIR PLACE ONE THING IN THE ROOM: the floor marker
// (FloorMarker), a gold ring on the floor under a column of light where Ace should stand, seen by whichever camera looks:
//   - WHERE: the place each step names (AtPlace, as since 6 Nov), handed to FloorMarker.Show every frame the line draws
//     (PointTheMarker); on Day 1 that is its four moments by themselves (behind the counter for the first customer, the tray for
//     the first device, the bench for the first repair, the machine for the first drink), and after Day 1 each station the first
//     time the line names it (the thrift shelf, the back shelf): once, ever (FloorMarker.Taught). Never on a person, a cup, a
//     table, a thing. It goes as Ace arrives (0.45 m), with the one soft sound.
//   - THE WORDS WHILE IT POINTS (his rule: one screen says a thing at most twice, the marker (where) and the button prompt on the
//     thing in reach (what)): while the marker shows the way for a step (FloorMarker.PointsAt), the step is a picture and at most
//     four words that name the goal, never the button and never a sentence that repeats the prompt: "Pick up Grace's camera."
//     with the camera's picture (not "✕ Pick up Grace's camera."), "Camera to the bench.", "Make the coffee." with the drink's
//     cup (not "Go to the drinks machine." / "Step closer to the machine." / "Look at the drinks machine." / "✕ Use the drinks
//     machine."), "Fetch cups." (not "Low on cups. Fetch more."), "Clean your thrift watch." (not "Between customers: clean your
//     thrift watch."). "Go behind the counter." is already four. Once the line moves on, the usual words.
//   - THE TICK: the line's soft tick plays when its words change; a swapped picture alone (the same words) doesn't, and it stands
//     aside in the frame the marker's arrival sounds (one sound for one change).
//   - THE GOAL ONCE (8 Nov 2026, Fix A2; the director's review of run 1: "Five stars for a second Ace's" was in the Now card and
//     in the HUD's plate at the right on one screen): while the HUD says it (HudSaysTheGoal), Day 1's first card leaves the goal
//     to the HUD and its step is where to stand or who is on the way.
//
// SAID ONCE (8 Nov 2026, after run 2; Round 6 fix C3; the director's §7 item 7, "the same words twice on one screen"; the studio's
// rule "nothing said twice on one screen"; his words "More icons and less words are always better" and "look → name → talk"). Run 2
// showed the step twice: "Clean your thrift watch." over "E Work on your thrift watch" (bench3/00-placed, dirt/05), "Look at
// Grace. [E] Talk." over "E Talk to Grace" (03b), and, at the drinks machine, "Pour Coffee for the Officer." over the machine's own
// "E Pour Espresso" (12b), two lines that also disagreed (the Now line names the order, the machine's line the nozzle chosen). THE
// RULE, applied once, where the words to draw are chosen (Present): the prompt at the bottom is the thing in reach; the Now line is
// the next step when it isn't. Every step names its thing as its words are worked out (On: the person to talk to, serve, hand back
// to, apologise to or reassure; the device to pick up, set on the bench or work on; the find; the table, the cups' tray, the wipe;
// the back shelf; the drinks machine, its cup stack, the order's nozzle, the cup in hand). While the prompt at the bottom (the
// café's line on the thing it offers, or the drinks machine's own line standing in its place: PromptIsOn) is on that thing, the Now
// line steps aside, and the prompt says the step once; it comes back, without its tick, AsideHold after the prompt leaves the thing
// (a crosshair slipping off for a moment doesn't flash it back). No word of either line changes for this. At the machine the two
// can no longer disagree: while the nozzle chosen isn't the order's, the Now line names the order's button, "Look at the Coffee
// button." (a pad: "Aim at"), the machine's own words for it since 26 Oct; once it is, the Now line steps aside for "E Pour Coffee".
// (The bench's card says its finished step once too: BenchCards.) The floor marker is FloorMarker's and A's: stepping aside keeps it
// exactly as if the line were drawn.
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

    // ---- what the card says now, and the place it sends Ace to (set as the step's words are worked out) ----
    private bool guiding, fallback;
    private string cardTitle = "", cardStep = "", cardAlso = "", cardNow = "", stepAlso = "";
    private DayOneHintTimer.Kind stepKind = DayOneHintTimer.Kind.Step;
    // 2 Nov 2026 (D5): the line's own picture when it has no button icon (a sheet icon name, "" for none).
    private string stepIcon = "";
    // 8 Nov 2026 (fix C3, SAID ONCE: see the header): the thing the step's words are about, set with them (On), or null; and the
    // thing the line last stepped aside for, until when (AsideHold after the prompt left it).
    private object stepOn;
    private object asideFor;
    private float asideUntil = -10f;
    private BeverageStation drinksMachine;
    private BeverageCupSupply cupTake;
    // 6 Nov 2026 (N4 a): the place the step sends Ace to (the floor marker there since 8 Nov 2026), and its middle on the floor.
    private FloorMarker.Place place = FloorMarker.Place.None;
    private Vector3 placeAt;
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
    private Vector3 aceLast;
    private bool aceKnown, usedE, promptWas;
    private float walked;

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
    const float ImpatienceSeconds = 12f;

    public const string ImpatientTitle = "GETTING IMPATIENT";
    /// <summary>The line once the café has closed and someone is still inside (the fallback, any day).</summary>
    public const string ClosingWords = "Closing time: serve who's inside.";
    /// <summary>The soft tick as the line changes (a SoundBank UI cue: "a soft tick").</summary>
    public const string ChangeCue = "bark.choose";

    // 24 Oct 2026 (Days): the quiet moments' words (P's §2.1-§2.5; PLACEHOLDER COPY, each within WordBudget.DayNowLine since 2 Nov).
    /// <summary>The full card's title, the first time each waiting job shows in a session.</summary>
    public const string QuietTitle = "WHILE YOU WAIT";
    /// <summary>The thrift find's one-word name (FocusNameUI shows it in first person only since 8 Nov 2026: from the roof only people are named).</summary>
    public const string ThriftName = "Thrift";
    /// <summary>With the crate from the back shelf in hand: where it goes (with the machine's chip).</summary>
    public const string CarryCrateWords = "Refill the drinks machine.";
    /// <summary>A drink's step with the machine out and the back shelf not (with the back shelf's chip).</summary>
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
    /// <summary>
    /// 6 Nov 2026 (N4 a): the place the line sends Ace to (the floor marker there, 8 Nov 2026), None when it names only a thing or
    /// a person, and its middle on the floor (where Ace stands to use the place).
    /// </summary>
    public FloorMarker.Place PlaceKind => impatient != null ? FloorMarker.Place.None : place;
    public Vector3 PlacePoint => impatient != null ? Vector3.zero : placeAt;
    /// <summary>The job the Now line's step is about (the tray's device, the carried device, the ordered drink), or null.</summary>
    public JobBase PlaceJob => impatient != null ? null : placeJob;
    private JobBase placeJob;
    /// <summary>8 Nov 2026 (Round 6): the step's words are the marker's short form (a picture and at most four words: the marker points).</summary>
    public bool MarkerWords => impatient == null && markerWords;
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
        SteppedAside = false;                    // 8 Nov 2026 (fix C3): set again in Present while the line steps aside
        // The day intro (13 Oct 2026, Cinematics): the cards wait while it plays; the hints' clock (UiClock) is held with it.
        if (UiPins.DayIntroPlaying) { Show(false); PointTheMarker(false); return; }
        DayClock clock = DayClock.Instance;
        float now = UiClock.Now;
        if (clock != null && hintDay != clock.Day)
        {
            hintDay = clock.Day;
            hintDayAt = now;   // 8 Nov 2026 (Fix A2): the card's first moment of the day (HudSaysTheGoal waits for the HUD's plate)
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

        // 14 Nov 2026 (the cart's morning; CartChapter.NowLine): a beat of the chapter's own has the line (the push to the pitch,
        // the parasol, the scout waiting, the way over to the shop): one compact line, as the night's is.
        string chapter = Spine.OnCart ? CartChapter.NowLine : "";
        if (chapter.Length > 0)
        {
            CarryingToBench = null;
            bool hidden = clock == null || PausePhone.Paused || SpineCard.Showing || Barks.ScenePlaying
                || (conversation != null && conversation.InConversation) || sourceText == null || !sourceText.gameObject.activeInHierarchy;
            if (hidden) Show(false);
            else
            {
                stepIcon = "";
                Draw(DayOneHintTimer.Look.Compact, "", chapter, "", chapter, false, false, now);
            }
            PointTheMarker(false);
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
            PointTheMarker(false);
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
        stepOn = null;            // 8 Nov 2026 (fix C3): set with the words (On)
        replaceable = false; walker = null; waitLead = "";   // 24 Oct 2026 (Days): set by the waits below
        if (spawner == null) spawner = FindAnyObjectByType<CustomerSpawner>();
        CustomerProfile featured = spawner != null ? spawner.FeaturedHintProfile : null;
        if (spawner == null || (!spawner.IsGuidedOpening && featured == null)
            || (!clock.IsOpen && spawner.OpeningCustomer == null && spawner.FeaturedCustomer == null))
        {
            toast.Reset();
            ClearPlace();
            return false;
        }

        ClearPlace();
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
        stepOn = null;            // 8 Nov 2026 (fix C3): set with the words (On)
        replaceable = false; walker = null; waitLead = "";   // 24 Oct 2026 (Days): set by the waits below
        ClearPlace();   // (the guide's timer is left alone: a visit-over note it has shown must not come back)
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
        if (string.IsNullOrEmpty(line)) { ClearPlace(); return false; }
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
    // settled line is the one thing to do. Away from the counter the marker stands at the till (Day 1's first moment).
    private string First(string name, CustomerBrain coming)
    {
        bool behind = StaffSide;
        cardNow = FirstNow(name, behind);
        stepAlso = FirstAlso(name, behind);
        if (!behind) AtPlace(FloorMarker.Place.Counter, CounterFloor());
        // 8 Nov 2026 (Fix A2; the director's review of run 1, §6: "The goal said twice on one screen. 'Five stars for a second
        // Ace's' appears in the Now card and again in a plate at the right (01a, 01b) ... Rule 6 says nothing twice on one
        // screen"): while the HUD says the goal (its Day 1 plate, HudCorners.FranchiseLine), the card leaves it to the HUD. Its
        // step is the settled line's words (where to stand, or who is on the way), its second line who is coming (or nothing).
        if (HudSaysTheGoal())
        {
            stepAlso = behind ? "" : $"{Cap(name)}'s coming.";
            return cardNow;
        }
        return FirstCard(name, behind);
    }

    // The HUD says the goal now (its Day 1 plate: HudCorners.FranchiseLine), has said it today (so the card never takes it back
    // when the plate fades), or is about to: Day 1's plate comes 0.6 s after the day opens, so for the card's first moments of
    // Day 1 it waits for it rather than say the goal and flip. No HUD (an edit-mode check, a lab without one): the card says it.
    private int hudGoalDay = -1;
    private float hintDayAt = -10f;
    private const float HudGoalWait = 1.5f;

    private bool HudSaysTheGoal()
    {
        HudCorners hud = HudCorners.Instance;
        if (hud == null || hintDay < 1) return false;
        if (hudGoalDay == hintDay) return true;
        if (hud.FranchiseLine.Contains(TheGoal.Words)) { hudGoalDay = hintDay; return true; }
        return hintDay == 1 && UiClock.Now - hintDayAt < HudGoalWait;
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
            // 2 Nov 2026 (D5): each line at most six words. 8 Nov 2026: the counter is a place (the marker there, its first time).
            if (interactor == null || !interactor.BehindCounter)
                return AtPlace(FloorMarker.Place.Counter, CounterFloor(), "Go behind the counter.");
            if (customer.OutOfStock)
                return On(customer, $"No stock. {E} Apologise to {name}.");
            if (customer.ShelfFull)
                return "Take a device off the tray.";
            if (customer.CanHearIntake || customer.CanDecide)
                return On(customer, TalkWords(name, FirstPerson, IsDrinkVisit(customer)));
            // 24 Oct 2026 (Days): the wait in words: a waiting job may stand in, naming them first (QuietStep).
            replaceable = true;
            walker = customer;
            return Waiting(OnTheWay(name));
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
                    return On(customer, TakeDrinkWords(drink, name));
        if (customer.CanApologiseForDrink)
            return On(customer, $"No stock. {E} Apologise to {name}.");
        if (FindAnyObjectByType<BeverageStation>() != null)
        {
            // 6 Nov 2026 (N4 a): from here on the step is at the machine (the marker where Ace stands to use it, its first time). A
            // step that names the customer instead takes the place away.
            AtPlace(FloorMarker.Place.Machine, MachineFloor(), null, customer.ActiveJob);
            if (held != null && !held.IsEmpty && !held.CanHandBack)
                return On(held, Pictured(cup, "That drink is cold. Discard it."));
            if (held != null && held.CanHandBack && held.Drink == wanted)
                return On(customer, ClearPlace(TakeDrinkWords(drink, name)));
            // 24 Oct 2026 (Days; restock by hand): the machine out of what this drink takes, the back shelf not.
            string fetch = FetchWords(wanted, held);
            if (fetch != null) return fetch;
            // From above the machine's controls work in its close-up (E at it); in first person, looking at it.
            bool inView = FirstPerson ? AtDrinks : interactor != null && interactor.IsAtBeverageStation;
            // "You're at it" only when E is the close-up (15 Oct, Day 1 by hand: half a metre short of the machine the card
            // said "E brings it into view" while E said "Take empty cup", and took one; NearDrinks keeps half a metre more
            // than the offer, for the card's steadiness).
            // 8 Nov 2026 (Round 6): while the marker shows the way to the machine, the goal with the drink's cup, "Make the coffee."
            // (never "✕ Use the drinks machine." beside the close-up's own "✕ Prepare drinks": the rejected picture of 7 Nov).
            if (!inView)
                return On(Machine(), MarkerPoints() ? Pictured(cup, MakeWords(drink))
                    : FirstPerson ? Pictured(NoteIcons.Machine, "Look at the drinks machine.")
                    : interactor != null && interactor.Focused is StationCloseUp ? $"{E} Use the drinks machine."
                    : interactor != null && interactor.NearDrinks ? Pictured(NoteIcons.Machine, "Step closer to the machine.")
                    : Pictured(NoteIcons.Machine, "Go to the drinks machine."));
            // 1 NOV 2026 (E1 B8): THE GUIDE NAMES THE BUTTON THE MACHINE'S OWN LINE USES. It said "Aim at the cup stack. L1 or R1
            // Take a cup." while the line under the machine said "(Cross) Take a cup" with "L1 left R1 right" beneath: two
            // instructions for one act. The machine's line puts E / Cross before every act (BeverageStation.IconFor, InteractButton),
            // with a mouse too (a click chooses the hand; E takes), so the guide says the same button, on either input. L1 / R1
            // stay where they mean which hand: the machine's hands line. A pad aims, a mouse looks (the machine's own words).
            string look = Pad ? "Aim" : "Look";
            BeverageSlot order = null;   // 8 Nov 2026 (fix C3): the order's nozzle, the pour step's thing
            foreach (var section in FindObjectsByType<BeverageSlot>(FindObjectsInactive.Exclude))
            {
                if (section.drink != wanted) continue;
                order = section;
                if (section.IsPouring) return On(section, Waiting(Pictured(cup, $"{Cap(drink)} is pouring. Wait.")));
                if (section.Cup != null && section.Cup.IsEmpty)
                    return On(section, Pictured(cup, $"{look} at the {drink} button."));   // 26 Oct 2026 (Drink buttons): picture buttons now; the machine's own line says Pour
                if (section.Cup != null && section.Cup.CanHandBack)
                    return On(section, $"{Cap(drink)} is ready. {E} Take it.");
            }
            // 6 Nov 2026 (Round 3, Builder D's N1 a: "I can't press another cup and get something else. I can only grab whatever she
            // ordered"): the selection starts where Ace looks now, not on her drink, so "✕ Place the cup under Latte." could stand
            // beside the machine's own "✕ Pour Coffee": two ✕ for one press (E1 B8's rule). The Now line names the goal, her drink and
            // who it's for, with its picture; the machine's line names the button.
            // 8 Nov 2026 (fix C3, SAID ONCE; the director's §7 item 7: "'Pour Coffee for the Officer.' and 'E Pour Espresso'
            // (12b-a-cup-in-hand), which also disagree with each other"). The machine's line names the nozzle chosen, and the Now line
            // the order: while the nozzle chosen is another drink's, the Now line names the order's button, in the machine's own
            // words for it ("Look at the Coffee button."; a pad: "Aim at"); once it is the order's, the machine's line says "E Pour
            // Coffee" and the Now line, whose thing that nozzle is, steps aside (Present). The two drinks are never on one screen.
            // The machine is Round 2's: only these words changed.
            if (held != null && held.IsEmpty)
            {
                BeverageSlot chosen = ChosenNozzle();
                if (order != null && chosen != null && chosen.drink != wanted)
                    return On(order, Pictured(cup, $"{look} at the {drink} button."));
                return On(order, Pictured(cup, PourWords(drink, name)));
            }
            if (carry != null && !carry.HasSpace)
                return On(Machine(), HandsFullWords);
            return On(CupTake(), $"{E} Take a cup from the stack.");
        }
        if (held != null && !held.IsEmpty && held.Drink == wanted)
            return On(customer, TakeDrinkWords(drink, name));
        // 1 Nov 2026 (verify q7): "Hands full" only when no hand is free (it read IsCarrying: one cup in one hand sent him away for 8.5 s).
        if (carry != null && !carry.HasSpace && (held == null || !held.IsEmpty))
            return HandsFullWords;

        if (machine == null) machine = FindAnyObjectByType<EspressoMachine>();
        AtPlace(FloorMarker.Place.Machine, MachineFloor(), null, customer.ActiveJob);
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
            return On(customer, ClearPlace($"No stock. {E} Apologise to {name}."));
        string fetchHere = FetchWords(wanted, held);
        if (fetchHere != null) return fetchHere;
        if (stock != null && !stock.CanBrew(wanted))
            return Pictured(NoteIcons.Machine, "Not enough beans. Restock after closing.");
        // 8 Nov 2026 (Round 6): while the marker shows the way to this machine too, the goal with the drink's cup.
        if (MarkerPoints() && !(interactor != null && interactor.NearDrinks))
            return Pictured(cup, MakeWords(drink));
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
            return Waiting(Pictured(picture, $"The {device} goes on the tray."));
        bool inspecting = inspector != null && inspector.FocusedItem == job;
        bool carrying = carry != null && carry.Contains(job);

        if (customer.IsCounterRepair)
            return job.IsComplete
                ? Pictured(picture, "Fixed. It goes back by itself.")
                : On(customer, $"{(Pad ? E : Use)} Flip the orange mute switch.");
        if (job is HoldCallJob call && !call.IsComplete)
        {
            // 24 Oct 2026 (Days): on hold there's nothing to do until it rings: a waiting job may stand in, "On hold." first.
            if (call.CurrentPhase == HoldCallRun.State.OnHold) { replaceable = true; waitLead = OnHoldLead; }
            return call.CurrentPhase == HoldCallRun.State.Ringing ? On(call, $"Support answered! {E} Pick up.")
                : call.CurrentPhase == HoldCallRun.State.OnHold ? Pictured(NoteIcons.ItemPhone, "On hold. Work on something else.")
                : On(call, $"{E} Call support on the phone.");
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
                return On(customer, $"{E} Hand it back to {name}.");
            }
            return On(job, AtJob(job, $"{E} Pick up the fixed {device}."));
        }

        if (inspector != null && inspector.IsHoldingItem && !inspecting)
            return $"Wrong item. {ControlHints.Cancel} Step back.";
        HumanFault human = job.GetComponentInChildren<HumanFault>();
        if (human != null && !human.Finished && !job.HasDetachedParts)
            return $"{(Pad ? E : Use)} Flip the orange mute switch.";
        if (carrying)
        {
            // While the card says this, the intake tray doesn't offer to take it back (CarryingToBench).
            CarryingToBench = job;
            stepOn = interactor != null ? interactor.BenchStation : null;   // 8 Nov 2026 (fix C3): the bench's "Set down" says it there
            // 6 Nov 2026 (N4 a; M07 "So we then know where the bench is rather than just saying bench"): the bench is the place: the
            // marker where Ace stands at it (Day 1's third moment; BenchGlow lights the device's own place on the mat in the world).
            // It goes as the close-up opens (B's bench opening itself as the device lands; FloorMarker listens).
            // 8 Nov 2026 (Round 6): while it points, the goal with the device's picture, "Camera to the bench." (four words).
            AtPlace(FloorMarker.Place.Bench, BenchFloor(), null, job);
            return MarkerPoints() ? Pictured(picture, $"{Cap(device)} to the bench.") : $"{E} Set the {device} on the bench.";
        }
        // 1 Nov 2026 (verify q7, "Hands full" with one cup): only when no hand is free. It read IsCarrying, and with one cup in one
        // hand it sent him to the back counter and back, 8.5 s, while "Pick up" worked all along (ItemInteractable reads HandFree).
        if (carry != null && !carry.HasSpace)
            return HandsFullWords;
        // At the bench the guide is the bench's own card, its icons and the glow (checklist v2 §5.6): no card here.
        if (inspecting)
            return "";

        if (!OnBench(job))
        {
            // 8 Nov 2026 (Round 6): the tray is Day 1's second moment: while the marker points, the goal with the device's picture
            // ("Pick up Grace's camera."), not the button (the camera's own prompt says it once Ace is there).
            PlaceOf(job);
            return On(job, MarkerPoints() ? Pictured(picture, PickUpWords(name, device)) : PickUpFromTray(name, device));
        }
        return On(job, AtJob(job, $"{(FirstPerson ? Use : E)} Work on the {device}."));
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

    /// <summary>The device waits on the intake tray: "✕ Pick up Grace's camera." (it said "from the intake tray").</summary>
    public static string PickUpFromTray(string name, string device) => $"{E} Pick up {Possessive(name)} {device}.";

    /// <summary>
    /// 8 Nov 2026 (Round 6): the same while the floor marker shows the way to the tray, with the device's picture and no button:
    /// "Pick up Grace's camera." (four words; the camera's own prompt says the button once Ace is there). PLACEHOLDER COPY.
    /// </summary>
    public static string PickUpWords(string name, string device) => $"Pick up {Possessive(name)} {device}.";

    /// <summary>
    /// 8 Nov 2026 (Round 6; his rule, "an icon and at most four words"): the drink's step while the floor marker shows the way to
    /// the machine, the goal with the drink's cup: "Make the coffee." (the machine's own line names the button). PLACEHOLDER COPY.
    /// </summary>
    public static string MakeWords(string drink) => $"Make the {(string.IsNullOrWhiteSpace(drink) ? "drink" : drink.Trim().ToLowerInvariant())}.";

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

    /// <summary>The machine low (3 or fewer) with stock on the back shelf: "Low on cups. Fetch more." (the shelf's chip before it).</summary>
    public static string RefillWords(bool cups, bool beans) => cups && beans ? "Cups and beans low. Fetch more."
        : beans ? "Low on beans. Fetch more." : "Low on cups. Fetch more.";

    /// <summary>8 Nov 2026 (Round 6): the same while the floor marker shows the way to the back shelf (its first time): "Fetch cups." (four words at most).</summary>
    public static string FetchShortWords(bool cups, bool beans) => cups && beans ? "Fetch cups and beans." : beans ? "Fetch beans." : "Fetch cups.";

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

    /// <summary>The thrift find: Day 1's clean (his p1), then "Between customers: fix your thrift phone." (N100: it says when).</summary>
    public static string FindWords(int day, string thing)
    {
        thing = string.IsNullOrWhiteSpace(thing) ? "find" : thing;
        return day <= 1 ? $"Between customers: clean your thrift {thing}." : $"Between customers: fix your thrift {thing}.";
    }

    /// <summary>8 Nov 2026 (Round 6): the same while the floor marker shows the way to the thrift shelf (its first time): "Clean your thrift watch." (four words).</summary>
    public static string FindShortWords(int day, string thing)
    {
        thing = string.IsNullOrWhiteSpace(thing) ? "find" : thing;
        return day <= 1 ? $"Clean your thrift {thing}." : $"Fix your thrift {thing}.";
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
        Vector3 keepPlaceAt = placeAt;
        string keepStepIcon = stepIcon;
        FloorMarker.Place keepPlace = place;
        bool keepMarkerWords = markerWords;
        object keepStepOn = stepOn;   // 8 Nov 2026 (fix C3)
        Vector3 ace = interactor != null ? interactor.transform.position : Vector3.zero;
        string words = QuietWords(clock, ace, out Downtime.Job job);
        if (job == Downtime.Job.None || string.IsNullOrEmpty(words))
        {
            stepIcon = keepStepIcon;
            place = keepPlace;
            placeAt = keepPlaceAt;
            markerWords = keepMarkerWords;
            stepOn = keepStepOn;
            return;
        }
        // 2 Nov 2026: six words. 8 Nov 2026: and no lead while the marker shows the way (a picture and four words then).
        string lead = walker != null && Here(walker) ? OnTheWayWords(Called(walker)) : waitLead;
        if (lead.Length > 0 && !markerWords && !WordBudget.Over(lead + " " + words, WordBudget.DayNowLine)) words = lead + " " + words;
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
        AtPlace(FloorMarker.Place.None, Vector3.zero);   // 6 Nov 2026: a table or a guest is a thing, not a place (each case sets its own)
        // 8 Nov 2026 (fix C3): the waiting job's thing, for the prompt that says it (SAID ONCE): the crate's is the machine (every spot
        // on it takes the crate and says so); the others' the job's own target, set below.
        stepOn = Downtime.CarryingCrate ? Machine() : null;
        // The crate in hand: the refill under way, to the machine (any spot on it takes the crate since 1 Nov).
        if (Downtime.CarryingCrate)
        {
            job = Downtime.Job.Refill;
            return AtPlace(FloorMarker.Place.Machine, MachineFloor(), Pictured(NoteIcons.Machine, CarryCrateWords));
        }
        Downtime.Job next = Downtime.Next(ace, out Component target);
        if (next == Downtime.Job.None || target == null) return "";
        job = next;
        stepOn = target;   // 8 Nov 2026 (fix C3): the back shelf, the cups' tray, the wipe, the find (a table's cup: its table, below)
        switch (next)
        {
            case Downtime.Job.Refill:
            {
                ShopInventory stock = ShopInventory.Instance;
                bool cups = stock != null && stock.MachineCups <= Downtime.RefillAt && stock.ShelfCups > 0;
                bool beans = stock != null && stock.MachineBeans <= Downtime.RefillAt && stock.ShelfBeans > 0;
                // 8 Nov 2026 (Round 6): the back shelf's first time has the marker: a picture and four words while it points.
                AtPlace(FloorMarker.Place.BackShelf, ShelfFloor(target.transform));
                return Pictured(NoteIcons.BackShelf, MarkerPoints() ? FetchShortWords(cups || !beans, beans) : RefillWords(cups || !beans, beans));
            }
            case Downtime.Job.Table:
            {
                // 7 Nov 2026 (Round 4, J; his n8 pick "carry the cups to the tray, then wipe"): the chore's three steps each say
                // their own thing: the cups (below), the return tray with the cups in hand, the wipe back at the table.
                if (target is CupReturn)
                    return Pictured(NoteIcons.Table, CupReturn.CarryWords);
                if (target is TableWipe wipe)
                {
                    DirtyCup first = wipe.Table != null ? wipe.Table.cups.Find(c => c != null && c.seat != null) : null;
                    SeatTag wtags = first != null ? SeatTags.Of(first.seat) : SeatTag.None;
                    return Pictured(NoteIcons.Table, WipeWords(wtags));
                }
                DirtyCup cup = target as DirtyCup;
                SeatTag tags = cup != null && cup.seat != null ? SeatTags.Of(cup.seat) : SeatTag.None;
                if (cup != null && cup.table != null) stepOn = cup.table;   // 8 Nov 2026 (fix C3): any of its cups' "Clear the table" says it
                return Pictured(NoteIcons.Table, TableWords(tags));
            }
            case Downtime.Job.Find:
            {
                JobBase find = target as JobBase;
                SideProject marker = SideProject.Of(find);
                string thing = marker != null ? marker.thing : "find";
                // 8 Nov 2026 (Round 6): the thrift shelf's first time has the marker: a picture and four words while it points.
                PlaceOf(find);
                return Pictured(NoteIcons.Thrift, MarkerPoints() ? FindShortWords(clock.Day, thing) : FindWords(clock.Day, thing));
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
        // 8 Nov 2026 (fix C3): the step's thing, for the prompt that says it (SAID ONCE). The crate's is the machine (every spot on it
        // takes the crate and its line says so); a fetch said at the machine is the machine's too (its own line says "No cups: refill
        // from the back shelf" there), and away from it the back shelf's (its prompt says what it gives).
        object keepStepOn = stepOn;
        stepOn = Downtime.CarryingCrate || AtDrinks ? Machine() : (object)BackShelf.Instance;
        if (Downtime.CarryingCrate)
            return AtPlace(FloorMarker.Place.Machine, MachineFloor(), Pictured(NoteIcons.Machine, CarryCrateWords));
        bool noCup = held == null && stock.MachineCups <= 0 && stock.ShelfCups > 0;
        bool noBeans = wanted != null && !stock.CanBrew(wanted) && stock.ShelfBeans > 0;
        if (!noCup && !noBeans) { stepOn = keepStepOn; return null; }
        GameObject back = BackShelf.Instance != null ? BackShelf.Instance.gameObject : null;
        // ("No cups. Fetch more." is four words already: the same while the marker points.)
        return AtPlace(FloorMarker.Place.BackShelf, back != null ? ShelfFloor(back.transform) : Vector3.zero,
            Pictured(NoteIcons.BackShelf, noCup ? NoCupsLeftWords : NoBeansLeftWords));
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

    // ------------------------------------------------------------------ the step's kind, its picture, its place (set with the words)

    private void ClearPlace()
    {
        stepIcon = "";
        place = FloorMarker.Place.None;
        placeAt = Vector3.zero;
        markerWords = false;
        stepKind = DayOneHintTimer.Kind.Step;
    }

    // A step that names a person (or a thing in hand) sends Ace nowhere: the place goes, the words stay.
    private string ClearPlace(string words)
    {
        place = FloorMarker.Place.None;
        placeAt = Vector3.zero;
        markerWords = false;
        return words;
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

    // The device as the thing of the step, where it lies (PlaceOf: the tray, the bench, the thrift shelf), then the words.
    private string AtJob(JobBase job, string words)
    {
        PlaceOf(job);
        return words;
    }

    // 8 Nov 2026 (fix C3, SAID ONCE: see the header): the thing the step is about, set with its words; while the prompt at the bottom
    // is on it, the prompt says the step and the Now line steps aside (Present). Returns the words, so a step can say it in its return.
    private string On(object thing, string words)
    {
        stepOn = thing;
        return words;
    }

    // The drinks machine (Round 2's; found once, and again only once it's gone), and its cup stack: the take surface, not the return.
    private BeverageStation Machine()
    {
        if (drinksMachine == null) drinksMachine = FindAnyObjectByType<BeverageStation>();
        return drinksMachine;
    }

    private object CupTake()
    {
        BeverageStation station = Machine();
        if (station == null) return null;
        if (cupTake == null)
            foreach (BeverageCupSupply supply in station.GetComponentsInChildren<BeverageCupSupply>())
                if (supply != null && !supply.discard) { cupTake = supply; break; }
        return cupTake != null ? (object)cupTake : station;
    }

    // The nozzle the drinks machine's own line names now ("E Pour Espresso"): the one chosen (NozzleSelection), or the paddle or pad
    // under the crosshair; null on anything else (the stack, the return, nothing).
    private BeverageSlot ChosenNozzle()
    {
        Interactable on = interactor != null ? interactor.Focused : null;
        if (on == null) return null;
        if (on is NozzleSelection selection) return selection.Selected;
        BeverageControl control = on.GetComponentInParent<BeverageControl>();
        return control != null ? control.slot : null;
    }

    // ------------------------------------------------------------------ the places (6 Nov 2026, N4 a; the marker, 8 Nov 2026)
    //
    // His words (M07, Day 2): "just highlight on the floor where the player should have to go so that when the player is there,
    // they just know automatically, hey, you're at the right location". A step that sends Ace somewhere names the place, and the
    // floor marker stands where he stands to use it (FloorMarker: once a place, ever): a station's stand point (the till, the
    // bench, the drinks machine), the counter's staff side across from the device on the intake tray, the floor in front of a
    // shelf (the back shelf, the thrift shelf).
    // 8 Nov 2026 (Fix A3, after run 2's photos): these stay the points where Ace stands to use the place (his arrival is measured
    // from them); FloorMarker itself stands the marker back from them onto floor the roof camera sees (WhereItStands: from the
    // roof the counter hides the floor at the stand points, and run 2's rings lay on the front counter). The thrift shelf's is its
    // own (ThriftFloor): never beside another station's.

    // 8 Nov 2026 (Round 6): the step's words are the marker's short form (a picture and at most four words). Set by AtPlace.
    private bool markerWords;

    // The step's place and its middle on the floor; a place with no floor point is no place. Returns the words, so a step can
    // say it in its return. With it, whether the marker shows the way there for this step (MarkerPoints: the words follow).
    private string AtPlace(FloorMarker.Place kind, Vector3 floor, string words = null, JobBase about = null)
    {
        bool known = kind != FloorMarker.Place.None && floor != Vector3.zero;
        place = known ? kind : FloorMarker.Place.None;
        placeAt = known ? floor : Vector3.zero;
        // 9 Nov 2026 (the director's run 3: the marker back at the tray at 4:25 PM and the machine at 6:54 PM in the autopilot's day):
        // the job the step is about (the device on the tray, the device carried to the bench, the drink a guest ordered) goes with the
        // place, so FloorMarker counts the step done when that job is done or gone, however it got done (the lab's autopilot serves
        // without Ace's hands; a player always uses them).
        placeJob = known ? about : null;
        markerWords = known && FloorMarker.PointsAt(place, placeAt);
        return words;
    }

    // The marker shows the way to the step's place (or will, the moment the line draws): the step's words are its short form.
    private bool MarkerPoints() => markerWords;

    // Where a device is, as a place: in Ace's hands, none; the find on its shelf, the thrift shelf; on the bench (or the find on
    // the bench's corner), the bench; anywhere else, the intake tray (the only other place a device lies).
    private void PlaceOf(JobBase job)
    {
        if (job == null || carry != null && carry.Contains(job)) { AtPlace(FloorMarker.Place.None, Vector3.zero); return; }
        ThriftShelf shelf = ThriftShelf.Instance;
        bool find = shelf != null && shelf.Find == job;
        if (find && shelf.OnTheShelf) { AtPlace(FloorMarker.Place.ThriftShelf, ThriftFloor(shelf)); return; }
        if (OnBench(job) || find && shelf.OnTheCorner) { AtPlace(FloorMarker.Place.Bench, BenchFloor()); return; }
        if (find) { AtPlace(FloorMarker.Place.None, Vector3.zero); return; }   // flying between them
        AtPlace(FloorMarker.Place.Tray, TrayFloor(job), null, job);
    }

    /// <summary>6 Nov 2026 (N4 a): the floor point of a place, as the Now line puts the marker (labs; job: the device on the tray).</summary>
    public Vector3 FloorOf(FloorMarker.Place kind, JobBase job = null) => kind switch
    {
        FloorMarker.Place.Counter => CounterFloor(),
        FloorMarker.Place.Tray => TrayFloor(job),
        FloorMarker.Place.Bench => BenchFloor(),
        FloorMarker.Place.Machine => MachineFloor(),
        FloorMarker.Place.BackShelf => BackShelf.Instance != null ? ShelfFloor(BackShelf.Instance.transform) : Vector3.zero,
        FloorMarker.Place.ThriftShelf => ThriftShelf.Instance != null ? ThriftFloor(ThriftShelf.Instance) : Vector3.zero,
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

    /// <summary>How far along the counter (metres, either way) the tray's marker slides from the till's stand to stand across
    /// from the device on its tray (the open trays reach 1.6 m either side of the middle).</summary>
    public const float TraySlide = 2.2f;

    // The intake tray as a place: the till's stand, slid along the counter (the stand's own right, flat) to stand across from
    // the device (its tray), on the walkable floor; with no floor there, the stand itself. With no device there is no place
    // (8 Nov 2026: a tray with nothing on it is nowhere to send Ace, and Ace at the till would have taught the tray's marker
    // before the first device was out).
    private Vector3 TrayFloor(JobBase job)
    {
        if (job == null) return Vector3.zero;
        Vector3 stand = CounterFloor();
        Transform standPoint = interactor != null && interactor.CounterStation != null ? interactor.CounterStation.StandPoint : null;
        if (stand == Vector3.zero || standPoint == null) return stand;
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

    /// <summary>8 Nov 2026 (Fix A3): how far (metres, flat) the thrift shelf's floor point, and the marker drawn from it, stand from
    /// every station's stand point: the brief's 1.5 m, and a tenth for the marker's own step back into the aisle.</summary>
    public const float ThriftClear = 1.6f;
    private const float ThriftMarkerClear = 1.5f, ThriftStep = .1f, ThriftReach = 3f;
    private (Vector3 at, Vector3 floor) thriftFloor = (new Vector3(float.NaN, 0f, 0f), Vector3.zero);

    // The thrift shelf as a place (8 Nov 2026, Fix A3; the director's review of run 2: the marker "rings Ace at the bench",
    // bench3/00 and dirt/05). The crate sits on the bench's east end, so the floor in front of it (ShelfFloor) was a metre from the
    // bench's stand point, and the ring lay round Ace while he worked there. From in front of the crate, step along the counter
    // toward the till (the till's stand's own right, flat) on the walkable floor until the point stands ThriftClear from every
    // station's stand point (the counter, the bench, the dispenser), and the marker FloorMarker draws for it (stood back onto the
    // floor the roof sees) at least 1.5 m from each; the crate stays in reach from there (E reaches 2.2 m from above). With no
    // such point within ThriftReach, the floor in front of the crate. Worked out again only when the crate has moved.
    private Vector3 ThriftFloor(ThriftShelf shelf)
    {
        if (shelf == null) return Vector3.zero;
        Transform crate = shelf.transform;
        if (!float.IsNaN(thriftFloor.at.x) && (thriftFloor.at - crate.position).sqrMagnitude < 1e-4f) return thriftFloor.floor;
        Vector3 front = ShelfFloor(crate);
        Vector3 till = CounterFloor();
        Transform tillStand = interactor != null && interactor.CounterStation != null ? interactor.CounterStation.StandPoint : null;
        if (front == Vector3.zero || till == Vector3.zero || tillStand == null) return front;
        Vector3 along = tillStand.right;
        along.y = 0f;
        if (along.sqrMagnitude < 1e-6f) return front;
        along.Normalize();
        if (Vector3.Dot(till - front, along) < 0f) along = -along;
        bool settled = true;
        Vector3 found = front;
        for (float d = 0f; d <= ThriftReach + 1e-3f; d += ThriftStep)
        {
            Vector3 probe = front + along * d;
            if (d > 0f)
            {
                if (!NavMesh.SamplePosition(probe, out NavMeshHit hit, .3f, NavMesh.AllAreas)) continue;
                probe = new Vector3(hit.position.x, front.y, hit.position.z);
            }
            if (!ClearOfStations(probe, ThriftClear)) continue;
            // Where the marker will stand for it (FloorMarker stands it back where the roof sees the floor): clear too. Before the
            // roof's camera is there to ask, the point is not kept (worked out again next time).
            Vector3 drawn = FloorMarker.WhereItStands(FloorMarker.Place.ThriftShelf, probe);
            if (FloorMarker.SeenFromTheRoof(FloorMarker.Place.ThriftShelf, probe) == 0) settled = false;
            if (!ClearOfStations(drawn, ThriftMarkerClear)) continue;
            found = probe;
            break;
        }
        if (settled) thriftFloor = (crate.position, found);
        return found;
    }

    // At least `clear` metres (flat) from every station's stand point.
    private static bool ClearOfStations(Vector3 at, float clear)
    {
        foreach (StationInteractable station in StationInteractable.All)
        {
            if (station == null || station.StandPoint == null) continue;
            Vector3 d = station.StandPoint.position - at;
            d.y = 0f;
            if (d.sqrMagnitude < clear * clear) return false;
        }
        return true;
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

    // Day 1's controls strip (how to walk and use) until Ace has walked a few metres and used E. ("You" over him for his first
    // seconds went on 8 Nov 2026 with every pin.)
    private void WatchAce(DayClock clock, bool night, float now)
    {
        bool dayOne = clock != null && clock.Day == 1 && !night && !clock.DayOver;
        Transform ace = interactor != null ? interactor.transform : null;
        if (!dayOne || ace == null)
        {
            MovementHintWanted = false;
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
    }

    // 8 Nov 2026 (Round 6): the floor marker at the place the line names, every frame the line draws (on); the line hidden for a
    // moment (a talk, the recap: on false) keeps the step; a drawn line with no place forgets it. A close-up hides the marker by
    // itself (FloorMarker.Hidden), and the bench's opening is its arrival (ItemInspector.CloseUpOpened).
    private void PointTheMarker(bool on)
    {
        bool names = on && PlaceKind != FloorMarker.Place.None && PlacePoint != Vector3.zero;
        FloorMarker marker = names ? FloorMarker.Ensure() : FloorMarker.Instance;
        if (marker == null) return;
        if (names) marker.Show(PlaceKind, PlacePoint, PlaceJob);
        else marker.Hide(on);
    }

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
        // SAID ONCE (8 Nov 2026, fix C3; see the header): while the prompt at the bottom is on the step's own thing it says the step,
        // and the Now line steps aside (the impatience card's thing is the impatient customer). Never at the bench: there the café's
        // prompt is gone and the bench's own card and box guide.
        if (look != DayOneHintTimer.Look.Hidden && !bench && !string.IsNullOrEmpty(step)
            && StepsAside(impatient != null ? impatient : stepOn, now))
        {
            StepAside(line);
            return;
        }
        Draw(look, title, step, also, line, bench, false, now);
    }

    // ------------------------------------------------------------------ said once (8 Nov 2026, fix C3; see the header)

    /// <summary>The Now line comes back this long (UiClock seconds) after the prompt has left its thing: a crosshair slipping off
    /// for a moment doesn't flash it back.</summary>
    public const float AsideHold = .3f;

    /// <summary>For the labs: the Now line has stepped aside this frame, the prompt at the bottom saying its step.</summary>
    public bool SteppedAside { get; private set; }
    /// <summary>The words the line stepped aside with (the step it would say this frame), and its chip as it would draw it, or ""
    /// (labs; and what the phone's first card could read while the line is aside: NowText stays the line as drawn).</summary>
    public string AsideText => SteppedAside ? asideLine : "";
    public string AsideChip => SteppedAside ? asideIcon : "";
    private string asideLine = "", asideIcon = "";

    // Whether the line steps aside now for this step's thing: the prompt is on it, or was within AsideHold (a new thing starts afresh).
    private bool StepsAside(object thing, float now)
    {
        if (!ReferenceEquals(thing, asideFor)) { asideFor = thing; asideUntil = -10f; }
        if (thing != null && PromptIsOn(thing)) asideUntil = now + AsideHold;
        return now < asideUntil;
    }

    // Off the screen, but what it drew is kept: the same step comes back without its tick or its pulse (only new words tick, as
    // ever). The floor marker goes on exactly as if the line were drawn (it is FloorMarker's, and A's).
    private void StepAside(string line)
    {
        if (panel != null && panel.activeSelf) panel.SetActive(false);
        SteppedAside = true;
        asideLine = line;
        asideIcon = NoteIcons.HasIcon(line) || impatient != null ? "" : stepIcon.Length > 0 ? stepIcon : NoteIcons.ForDayLine(line);
        PointTheMarker(true);
    }

    // The prompt at the bottom is on the step's own thing now. The prompt is the café's line while it shows the interactor's words
    // for a thing it offers (a reason, "Grace is waiting at the counter", offers nothing), or the drinks machine's own line while it
    // stands in that line's place (BeverageStation.LineUp: the café's line gives way to it).
    private bool PromptIsOn(object thing)
    {
        if (interactor == null) return false;
        if (BeverageStation.LineUp)
        {
            BeverageStation station = Machine();
            return station != null && Same(MachineLineOn(station), thing);
        }
        Interactable on = interactor.Focused;
        string offered = interactor.CurrentPrompt;
        if (on == null || interactor.PromptIsReason || string.IsNullOrEmpty(offered)) return false;
        if (sourceText == null || !sourceText.isActiveAndEnabled || !sourceText.text.Contains(offered)) return false;
        return Same(on, thing);
    }

    // What the drinks machine's own line is about now, read the way that line reads it (BeverageStation.Decide, Round 2's: only read
    // here): the nozzle pouring or chosen (NozzleSelection); a filled cup in hand, that cup ("Take the Coffee to Officer", "This
    // Coffee is cold: pour it away") wherever the crosshair is but the stack, the return or a filled cup in a pad; the stack or the
    // return; the paddle or pad under the crosshair, or the cup standing there; with nothing of the machine's under it, the whole
    // machine (its line says the next step there itself: "Look at the cup stack to take a cup").
    private object MachineLineOn(BeverageStation station)
    {
        Interactable on = interactor.Focused;
        DrinkJob inHand = carry != null ? carry.Carried as DrinkJob : null;
        bool filledInHand = inHand != null && !inHand.IsEmpty;
        if (on == null || !on.transform.IsChildOf(station.transform)) return filledInHand ? (object)inHand : station;
        BeverageControl control = on.GetComponentInParent<BeverageControl>();
        NozzleSelection selection = on as NozzleSelection;
        BeverageSlot slot = control != null ? control.slot : selection != null ? selection.Selected : null;
        if (slot != null && (slot.IsPouring || selection != null)) return slot;
        BeverageCupSupply supply = on.GetComponentInParent<BeverageCupSupply>();
        DrinkJob standing = on.GetComponentInParent<DrinkJob>();
        if (filledInHand && supply == null)
        {
            DrinkJob under = standing != null ? standing : slot != null ? slot.Cup : null;
            if (under == null || under.IsEmpty) return inHand;
        }
        if (supply != null) return supply;
        if (slot != null) return slot;
        if (standing != null) return standing;
        return station;
    }

    // The prompt's thing is the step's: the same thing or a part of it (a person's own prompt, a device's, the machine's parts; and
    // the machine's line with nothing of it under the crosshair stands for every part); or the way the step's thing is reached: the
    // find by its shelf (the shelf's "Work on your thrift watch"), a table by its cups and its wipe, the bench by its set-down spot,
    // the order's nozzle by the cup standing in its pad; or the cup in hand the machine's line is about, for whose drink it is
    // ("Take the Coffee to Officer"), and at the return, which takes it ("Hold to pour away the Coffee").
    private bool Same(object on, object thing)
    {
        if (Gone(on) || Gone(thing)) return false;
        if (ReferenceEquals(on, thing)) return true;
        if (on is Component part && thing is Component whole)
        {
            if (part.transform.IsChildOf(whole.transform)) return true;
            if (part is BeverageStation && whole.transform.IsChildOf(part.transform)) return true;
        }
        if (on is ThriftShelf shelf) return ReferenceEquals(shelf.Find, thing);
        if (thing is MessTable table) return on is DirtyCup cupOnIt && cupOnIt.table == table || on is TableWipe wipe && wipe.Table == table;
        if (on is DropInteractable drop && thing is StationInteractable station && interactor != null && station == interactor.BenchStation)
        {
            DropSpot spot = drop.GetComponent<DropSpot>();
            return spot != null && spot.Kind == DropSpot.SpotKind.Bench;
        }
        if (on is DrinkJob cup)
        {
            if (thing is BeverageSlot pad) return pad.Cup == cup;
            if (thing is CustomerBrain who) return carry != null && carry.Carried == cup && cup.Drink != null && cup.Drink == who.WantedDrink;
        }
        if (on is BeverageCupSupply back && back.discard && thing is DrinkJob held) return carry != null && carry.Contains(held);
        return false;
    }

    // Nothing, or a thing destroyed since the step was worked out (a guest who has gone: the step is read again within 0.15 s).
    private static bool Gone(object thing) => thing == null || thing is UnityEngine.Object unityThing && unityThing == null;

    // The night's line (NightCycle.NowLine), hidden while a night card, the phone or a scene has the screen.
    private void PresentNight(float now)
    {
        string line = NightCycle.NowLine;
        bool blocked = PausePhone.Paused || NightCycle.Instance == null || NightCycle.Instance.Now != NightCycle.Phase.Night
            || (conversation != null && conversation.InConversation) || sourceText == null || !sourceText.gameObject.activeInHierarchy;
        if (blocked || string.IsNullOrEmpty(line))
        {
            Show(false);
            PointTheMarker(false);
            return;
        }
        Draw(DayOneHintTimer.Look.Compact, "", line, "", line, false, true, now);
    }

    private static string Carted(string words) => string.IsNullOrEmpty(words) ? words : words.Replace("the counter", "the cart");

    private bool shownNight;
    // 26 Oct 2026 (Icons on notes): the chip the line asks for, and the one drawn ("" when it would have cost a line).
    private string shownWanted = "", shownIcon = "";

    private void Draw(DayOneHintTimer.Look look, string title, string step, string also, string line, bool bench, bool night, float now)
    {
        // 14 Nov 2026: on the cart the counter is a cart ("Go behind the cart.").
        if (Spine.OnCart) { step = Carted(step); also = Carted(also); line = Carted(line); }
        if (look == DayOneHintTimer.Look.Hidden || string.IsNullOrEmpty(step))
        {
            Show(false);
            PointTheMarker(false);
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
                : (title.Length > 0 ? $"<size={UiSkin.Hud(TitleSize)}><color={TitleColour}><b>{title}</b></color></size>\n" : "") + $"{chip}<b>{step}</b>"
                  + (also.Length > 0 ? $"\n<size={UiSkin.Hud(AlsoSize)}><color={AlsoColour}>{also}</color></size>" : "");
            shownWanted = icon;
            shownIcon = chip.Length > 0 ? icon : "";
            Layout(text, look, bench);
            // The line changed: one pulse and a soft tick (not for the same words drawn again in another look). 8 Nov 2026: its
            // words, not its picture: the marker's short form and the usual line swap a picture for a button over the same words.
            if (PlainWords(line) != PlainWords(shownLine) && !string.IsNullOrEmpty(shownLine) || shownText == null)
            {
                changedAt = now;
                lineChanged = true;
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
        PointTheMarker(!night);
        // One sound for one change: the line's tick stands aside in the frame the marker's arrival sounded (8 Nov 2026).
        FloorMarker marker = FloorMarker.Instance;
        if (lineChanged && !(marker != null && marker.SoundedThisFrame)) Sfx.Play2D(ChangeCue);
        lineChanged = false;
    }

    private bool lineChanged;

    // The line's words alone: its tags (a button's icon, a picture) dropped and its spaces squeezed, so a swapped icon over the same
    // words isn't a change (8 Nov 2026).
    private static string PlainWords(string rich) =>
        System.Text.RegularExpressions.Regex.Replace(RecapPhone.Plain(rich ?? ""), @"\s+", " ").Trim();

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
        PointTheMarker(false);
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
