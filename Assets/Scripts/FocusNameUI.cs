using System.Collections.Generic;
using UnityEngine;
using TMPro;

// ---------------------------------------------------------------------------
// WHO (OR WHAT) E ACTS ON, BY NAME
//
// In first person the name sits under the crosshair, as it always has: whoever the crosshair is on.
//
// In the overhead view (playtest 4, 10 Oct 2026; the first-hour playtester's #3) the label fixed under the middle of the
// screen named someone the player couldn't find: "Grace" over the empty floor while she stood at the counter, "Walter"
// over a seated patron. Now the name is pinned over whoever E will act on (UiPins, the way the badges are pinned), and
// when Ace stands at a station it says what the station is, in words a player knows: "Repair bench", "Drinks",
// "Intake tray"; a device says whose it is ("Grace's reunion film camera"). The prompt line at the bottom still says the
// verb.
// The name is worked out again only when what E acts on changes (and a few times a second for something that moves), so
// nothing is built every frame.
//
// CLEAR OF ACE (19 Oct 2026, playtest 7). From the overhead camera Ace stands behind the counter, which is "above" the
// customer at the till and the tray on screen, so the name pinned over their head sat on his head and shoulders in 15
// of the reviewers' photos ("the player's own character vanishes under a label at the spot they use most"). When the
// chip over the thing would cover Ace's head, it hangs under the thing instead (its anchor pushed toward the camera until
// the chip's top is at the thing's point): a name badge on a customer's chest, a label on the counter's front under a
// device. The words (UiPins.NameSize) don't change. (Replaced on 8 Nov 2026: see the last paragraph.)
//
// 26 Oct 2026 (Readability; her ask: "your text needs to be bolder"). The pinned name is 24 px now (UiPins.NameSize). The
// first-person label under the crosshair (the scene's text, white, 28 px, regular) is drawn bold in the skin's font with the
// skin's shadow, since it sits straight over the café (the gather caught a name at 1.6:1 over a bright wall), and never
// under 28.
//
// 2 NOV 2026 (his decision D5; N013: "'Grace's reunion film camera.' I don't want it to look like this"). The pin over a thing
// is an icon and one word now, never a sentence: a person their name; a station "Bench", "Tray", or the machine's chip and
// "Drinks"; a customer's device its picture (the ticket's item icon) and its owner's name ("📷 Grace": whose it is, the Now
// line says what to do with it); a thrift find the thrift chip and "Thrift"; a cup its drink's picture and the drink's name
// (the one name that may be two words: it is the drink's own, as on its cap). The mark on the thing (GuideMark) says where.
//
// 8 NOV 2026 (Round 6, his call 6: "talk to anyone RPG-style (look → name → press → they speak)"). A seated guest never showed a
// name: Describe and PlayerInteractor.FocusName named a CustomerBrain only, and a guest's talk (GossipChat) is its own thing on their
// chest. Now a talk names its guest over their head, from above and under the crosshair alike; GuestGossip deals a name to any guest
// who has none, so nobody at a table is "Customer".
//
// 8 NOV 2026, AFTER RUN 1 (Round 6 fix C2; the director's review §3a and §6; his 7 Nov words: "we literally are doing a highlighted
// circle on everything", "More icons and less words are always better"). Three things the photos showed:
//   * THE NAME COVERED THE PERSON IT NAMED. In talk-overhead.jpg "Dev" sat on his head and torso, in talk-walter-overhead.jpg "Walter"
//     on his head and the window frame, and the Day 1 guide's log (lines 47, 51) found Grace's name 43 px under her head point, on her
//     patience bar. That was the hang-below of 19 Oct: Ace a step from them, the chip over their head would have touched his, so it
//     hung on their chest (and its guess of a 160 px chip before the first draw, kept by the hysteresis, made it hang when it needn't).
//     Now a person's name is always over their head: its bottom HeadGap (6 px) over the head point, which is over the hair, and
//     stacked over their patience bar, a badge, a bark or their bubble (UiPins.ClearAbove). About 48 px higher than run 1's.
//   * Ace's head still matters (19 Oct). Where the name over their head would cover his, it slides sideways, away from him, just far
//     enough to clear his head (projected from his own head point, so it holds at any zoom) and never so far that their own head
//     leaves the plate (KeepOver from its edge): it is still over them, and still theirs. Where that can't be done (Ace straight
//     behind them on the screen) it stays over them: the name belongs to the person it names. It eases (SlideSpeed), so it never jumps.
//   * FROM THE ROOF, NAMES OVER PEOPLE ONLY. A "Thrift" plate with its chip over the counter (day1-guide 02a, dirt 05) was the rejected
//     "Drinks" pin's twin: from above a station, a device, a cup or a find gets no name now; the room shows where things are, and the
//     prompt says what E does. First person is as it was: the name under the crosshair is a person's (PlayerInteractor.FocusName
//     names people only, and has since before Round 6), and a thing's words are the prompt's.
//
// 8 NOV 2026, AFTER RUN 2 (Round 6 fix C3; the director's review §5 and "back to the builders" 8: "From the roof the guest's name lands
// on Ace when he stands behind them (talk-overhead: 'Hector' over Ace's head and shoulders). The plate must clear both heads"). In
// talk-overhead Ace stood straight behind Hector as the roof sees it: Ace's head 58 px above Hector's, the plate between and over
// them both. The slide could only go 41 px (their head stays under the plate), so it stayed centred: "At play size the name reads as
// Ace's." Of the three ways the brief offered, the name now goes to THE GUEST'S OTHER SIDE: where sliding it within that limit can't
// clear Ace's head, it sits beside their head, level with it, on the side away from Ace (then the other side), clear of their head,
// their patience bar and its dot, and Ace's head and shoulders (WantedPlace). Why not the others: sitting above whichever head is
// higher puts it on top of Ace's head, the very picture the director read as Ace's name; sliding further at the same height leaves its
// top end beside Ace's head and its bottom corner beside theirs, equally near both. Level with their head and away from Ace, theirs is
// the only head beside it. Where the slide does clear him (Walter's photo, a Match: slid 28 px), it is as before. It eases (SlideSpeed)
// both ways, and goes back over them only once the slide clears Ace with SideHysteresis to spare, so it doesn't flap.
// ---------------------------------------------------------------------------
public class FocusNameUI : MonoBehaviour
{
    [SerializeField] private TMP_Text label;
    [SerializeField] private CanvasGroup group;
    [SerializeField] private PlayerInteractor interactor;
    [SerializeField] private ItemInspector inspector;
    [SerializeField] private ConversationController conversation;
    [SerializeField] private float fadeSpeed = 8f;

    private CafeViewMode view;
    private Interactable described;
    private string describedName = "", describedIcon = "";
    private Transform describedOver;
    private Vector3 describedPoint;
    private float describeAgainAt;

    private static DropSpot[] drops;
    private static readonly Dictionary<GameObject, Vector3> stationTops = new Dictionary<GameObject, Vector3>();
    private static readonly Vector3 Above = Vector3.up * .25f;

    /// <summary>The stations' names, one word each (2 Nov 2026, D5; they were "Repair bench", "Intake tray"): the Day 1 guide's pins say them too.</summary>
    public const string BenchName = "Bench", TrayName = "Tray", DrinksName = "Drinks";

    /// <summary>What the pin over the café says now ("" when none), and over whom (since 8 Nov 2026 always a person: from above nothing
    /// else is named).</summary>
    public string PinnedName { get; private set; } = "";
    public Transform PinnedOver { get; private set; }
    /// <summary>2 Nov 2026 (D5): the chip the pinned name wears (a sheet icon name), or "". A person wears none.</summary>
    public string PinnedIcon { get; private set; } = "";
    /// <summary>8 Nov 2026 (Round 6 fix C2): how far the name is slid sideways now to clear Ace's head (screen pixels, + right; 0 over them).</summary>
    public float PinnedSlide => slide;
    /// <summary>8 Nov 2026 (Round 6 fix C3): how far under its place over their head the name is drawn now (screen pixels; 0 over them,
    /// more while it eases down beside their head).</summary>
    public float PinnedDrop => drop;
    /// <summary>8 Nov 2026 (Round 6 fix C3): the name is beside the person's head, not over it (sliding couldn't clear Ace's head).</summary>
    public bool PinnedBeside => beside;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        drops = null;
        stationTops.Clear();
    }

    private void Start()
    {
        // 26 Oct 2026 (Readability): see the header.
        if (label == null) return;
        UiSkin.UseFont(label);
        label.fontStyle = UiSkin.SemiBold;
        if (label.fontSize < 28f) label.fontSize = 28f;
        UiSkin.Shadowed(label);
    }

    private void Update()
    {
        if (view == null && interactor != null) view = interactor.GetComponent<CafeViewMode>();
        bool busy = inspector != null && inspector.IsHoldingItem;
        // The panel already shows who we're talking to — no need to say it twice.
        bool talking = conversation != null && conversation.InConversation;
        // From above, the name is pinned over what E acts on; in first person it sits under the crosshair.
        bool pinned = view != null && view.OverheadShown;

        string who = "";
        if (pinned)
        {
            Interactable focused = !busy && !talking && interactor != null ? interactor.Focused : null;
            float now = Time.unscaledTime;
            if (focused != described || now >= describeAgainAt)
            {
                Transform was = describedOver;
                described = focused;
                describeAgainAt = now + .25f;
                describedName = Describe(focused, out describedOver, out describedPoint, out describedIcon);
                // 8 Nov 2026 (Round 6 fix C2; see the header): from the roof a name goes over a person only. A thing in reach has its
                // name under the crosshair in first person; from above the prompt says the verb and the room shows the thing.
                if (describedOver == null) { describedName = ""; describedIcon = ""; }
                if (describedOver != was) { slide = drop = 0f; beside = false; }   // a new person: their name starts over them
            }
            UiPins pins = string.IsNullOrEmpty(describedName) && UiPins.Instance == null ? null : UiPins.Ensure();
            if (pins != null)
            {
                if (string.IsNullOrEmpty(describedName)) { pins.HideFocus(); slide = drop = 0f; beside = false; }
                else
                {
                    // Over their head (UiPins stacks it over their bar, a badge, a bark); slid sideways off Ace's head when that keeps
                    // it over them; else beside their head, away from him (see the header: 19 Oct, 8 Nov after run 1 and after run 2).
                    WantedPlace(pins, describedOver, out float wantX, out float wantDrop);
                    float step = SlideSpeed * Scale() * Time.unscaledDeltaTime;
                    slide = Mathf.MoveTowards(slide, wantX, step);
                    drop = Mathf.MoveTowards(drop, wantDrop, step);
                    pins.ShowFocus(describedName, describedOver, describedPoint, describedOver, describedPoint, describedIcon);
                    pins.SlideFocus(slide);
                    pins.DropFocus(drop);
                }
            }
            PinnedName = describedName;
            PinnedOver = string.IsNullOrEmpty(describedName) ? null : describedOver;
            PinnedIcon = string.IsNullOrEmpty(describedName) ? "" : describedIcon;
        }
        else
        {
            if (UiPins.Instance != null) UiPins.Instance.HideFocus();
            described = null;
            describedOver = null;
            slide = drop = 0f;
            beside = false;
            PinnedName = "";
            PinnedOver = null;
            PinnedIcon = "";
            who = interactor != null ? interactor.FocusName : "";
        }

        bool show = !pinned && !busy && !talking && !string.IsNullOrEmpty(who);

        if (show && label != null) label.text = who;

        // Unscaled: the recap pauses the game (timeScale 0). Scaled time froze
        // the fade, so resuming a closed day left the label's placeholder
        // ("New Text") showing in the middle of the recap.
        if (group != null) group.alpha = Mathf.MoveTowards(group.alpha, show ? 1f : 0f, fadeSpeed * Time.unscaledDeltaTime);
    }

    private void OnDisable()
    {
        if (UiPins.Instance != null) UiPins.Instance.HideFocus();
        slide = drop = 0f;
        beside = false;
    }

    // ---------- clear of both heads (8 Nov 2026, after run 1 and after run 2; see the header) ----------

    private float slide;   // screen pixels, + right: where the name is slid now (eased toward WantedPlace's)
    private float drop;    // screen pixels under its place over their head (eased): 0 over them, more beside their head
    private bool beside;   // beside their head now (sliding couldn't clear Ace's): it stays so until the slide clears him with room
    // Reference pixels at 1080p: the gap kept round each head; how far inside the plate's edge their own head point stays while slid;
    // how fast the name moves; and the room the slide must have before a name beside their head goes back over them (no flapping).
    // 9 Nov 2026 (the director's run 3: "Gus" slid 16 px and its end sat 6 px from Ace's head at the same height, "beside Ace's head
    // as much as over Gus"): the gap round each head is 14 px, a quarter of a head at the roof's zoom, so a slid name is plainly off
    // him; where the slide needed for that would take their own head out from under the plate, the name goes beside their head
    // instead (below), the one head beside it theirs.
    private const float SlideGap = 14f, KeepOver = 10f, SlideSpeed = 600f, SideHysteresis = 8f;
    // Ace's head in the world, from his head point (Barks: his head bone and the barks' clearance, over his hair) down to his collar,
    // and half its width: projected each frame, so it is his head's size on the screen at any zoom. Beside their head the name keeps
    // off his shoulders too: down to his chest, half a body wide.
    private const float AceHeadMetres = .42f, AceHeadHalfWidth = .16f, AceChestMetres = .80f, AceBodyHalfWidth = .22f;
    // Their head the same way: from their head point (just over their hair) down to their chin, half a head either side.
    private const float TheirHeadMetres = .36f, TheirHeadHalfWidth = .15f;
    // Kept off the screen's edges (UiPins' own margin, reference pixels).
    private const float ScreenMargin = 18f;

    // The pins' canvas scale (1920 x 1080, matched half and half): reference pixels to screen pixels.
    private static float Scale() => Mathf.Sqrt(Mathf.Max(.1f, Screen.width / 1920f) * Mathf.Max(.1f, Screen.height / 1080f));

    // Where the name over this person should be (screen pixels: + right of their head point, and how far under its place over their
    // head): over them when it misses Ace's head; slid sideways away from him when that clears it and keeps their head under the plate
    // (as since run 1); else beside their head, level with it, on the side away from him (then the other), clear of their head, their
    // bar and dot, and his head and shoulders (after run 2). Where none of that will do, over them: it is their name.
    private void WantedPlace(UiPins pins, Transform person, out float wantX, out float wantDrop)
    {
        wantX = 0f;
        wantDrop = 0f;
        Camera cam = Camera.main;
        if (cam == null || interactor == null || person == null) { beside = false; return; }
        Vector3 headPoint = Barks.HeadPointOf(person);
        Vector3 head = cam.WorldToScreenPoint(headPoint);
        Vector3 top = Barks.HeadPointOf(interactor.transform);
        Vector3 aceTop = cam.WorldToScreenPoint(top), aceChin = cam.WorldToScreenPoint(top - Vector3.up * AceHeadMetres);
        Vector3 aceSide = cam.WorldToScreenPoint(top + cam.transform.right * AceHeadHalfWidth);
        if (head.z <= 0f || aceTop.z <= 0f || aceChin.z <= 0f) { beside = false; return; }
        float scale = Scale();
        // The plate as last drawn: its size, and its foot over their head (as drawn, plus the drop it was drawn with: UiPins stacks
        // it over their bar, badge and bark, then lowers it by the drop).
        Rect drawn = pins.FocusOnScreen;
        if (drawn.width <= 0f || drawn.height <= 0f) { wantX = slide; wantDrop = drop; return; }   // not drawn yet: keep what it has
        float half = drawn.width * .5f, gap = SlideGap * scale;
        float foot = drawn.yMin + drop;
        var over = new Rect(head.x - half, foot, drawn.width, drawn.height);   // where it sits with no slide
        float aceHalf = Mathf.Abs(aceSide.x - aceTop.x);
        Rect ace = Rect.MinMaxRect(Mathf.Min(aceTop.x, aceChin.x) - aceHalf - gap, Mathf.Min(aceTop.y, aceChin.y) - gap,
                                   Mathf.Max(aceTop.x, aceChin.x) + aceHalf + gap, Mathf.Max(aceTop.y, aceChin.y) + gap);
        if (!over.Overlaps(ace)) { beside = false; return; }
        // Slid away from him: his head to the right of theirs, the name goes left (and the other way), never past `limit` (their head
        // KeepOver inside the plate's edge). Beside their head already, it comes back only with SideHysteresis to spare.
        float want = ace.center.x >= head.x ? ace.xMin - over.xMax : ace.xMax - over.xMin;
        float limit = Mathf.Max(0f, half - KeepOver * scale);
        if (Mathf.Abs(want) <= (beside ? limit - SideHysteresis * scale : limit))
        {
            beside = false;
            wantX = want;
            return;
        }
        // Beside their head, level with it (its middle at their head's), on the side away from Ace first.
        Vector3 chin = cam.WorldToScreenPoint(headPoint - Vector3.up * TheirHeadMetres);
        Vector3 side = cam.WorldToScreenPoint(headPoint + cam.transform.right * TheirHeadHalfWidth);
        float theirHalf = Mathf.Abs(side.x - head.x);
        Rect theirs = Rect.MinMaxRect(Mathf.Min(head.x, chin.x) - theirHalf, Mathf.Min(head.y, chin.y), Mathf.Max(head.x, chin.x) + theirHalf, Mathf.Max(head.y, chin.y));
        Vector3 aceChest = cam.WorldToScreenPoint(top - Vector3.up * AceChestMetres);
        Vector3 aceShoulder = cam.WorldToScreenPoint(top + cam.transform.right * AceBodyHalfWidth);
        float bodyHalf = Mathf.Abs(aceShoulder.x - aceTop.x);
        Rect aceBody = aceChest.z > 0f
            ? Rect.MinMaxRect(Mathf.Min(aceTop.x, aceChest.x) - bodyHalf - gap, Mathf.Min(aceTop.y, aceChest.y) - gap,
                              Mathf.Max(aceTop.x, aceChest.x) + bodyHalf + gap, Mathf.Max(aceTop.y, aceChest.y) + gap)
            : ace;
        Rect bar = pins.TryGetBar(person, out Rect barNow, out _, out bool dot) ? barNow : default;
        Rect dotNow = dot && pins.TryGetDot(person, out Rect dotRect) ? dotRect : default;
        float middle = (theirs.yMin + theirs.yMax) * .5f;
        bool leftFirst = ace.center.x >= head.x;
        // 10 Nov 2026: twice. First clear of his head and shoulders with the gap round them, as since run 2. Then, where neither
        // side clears that (Ace straight behind them on the screen and a touch nearer: at the banquette's upper table the plate
        // beside Jonah's head came 2 px inside the gap under Ace's chest on both sides, so the name went back over Jonah and
        // sat on Ace's head, the very picture run 2 was sent back for), clear of his head and shoulders themselves: a name a few
        // pixels nearer his shoulder is still beside their head and off his.
        for (int pass = 0; pass < 2; pass++)
        {
            Rect hisHead = pass == 0 ? ace : Inset(ace, gap), hisBody = pass == 0 ? aceBody : Inset(aceBody, gap);
            for (int k = 0; k < 2; k++)
            {
                bool left = k == 0 ? leftFirst : !leftFirst;
                var plate = new Rect(left ? theirs.xMin - gap - drawn.width : theirs.xMax + gap, middle - drawn.height * .5f, drawn.width, drawn.height);
                // Past their bar and its dot, where they are level with it.
                PastIt(ref plate, bar, gap, left);
                PastIt(ref plate, dotNow, gap, left);
                if (plate.xMin < ScreenMargin * scale || plate.xMax > Screen.width - ScreenMargin * scale) continue;
                if (plate.Overlaps(hisHead) || plate.Overlaps(hisBody)) continue;
                beside = true;
                wantX = plate.center.x - head.x;
                wantDrop = foot - plate.yMin;
                return;
            }
        }
        beside = false;
    }

    // A rectangle with its edges brought in by `by` on every side (never inside out).
    private static Rect Inset(Rect r, float by)
    {
        float x = Mathf.Min(by, r.width * .5f), y = Mathf.Min(by, r.height * .5f);
        return Rect.MinMaxRect(r.xMin + x, r.yMin + y, r.xMax - x, r.yMax - y);
    }

    // A plate beside a head moved out past something drawn level with it (their bar, its dot), a gap clear; nothing drawn: left as it is.
    private static void PastIt(ref Rect plate, Rect thing, float gap, bool left)
    {
        if (thing.width <= 0f) return;
        var padded = new Rect(thing.x - gap, thing.y - gap, thing.width + 2f * gap, thing.height + 2f * gap);
        if (plate.Overlaps(padded)) plate.x = left ? padded.xMin - plate.width : padded.xMax;
    }

    /// <summary>
    /// The name of what E acts on and where it is pinned: a person over their head (<paramref name="over"/>), a station or
    /// a thing over a point. "" when it has no name worth pinning (the prompt line says the verb anyway). Since 8 Nov 2026 the
    /// pin from above shows a person's name only (the header); a thing's answer is kept for whoever asks, but nothing pins it.
    /// </summary>
    public static string Describe(Interactable thing, out Transform over, out Vector3 point) => Describe(thing, out over, out point, out _);

    /// <summary>
    /// The same, with the chip the pin wears (2 Nov 2026, D5: an icon and one word): a device's picture, the machine's, the
    /// thrift chip, a drink's cup; "" for a person or a station the sheet has no picture for.
    /// </summary>
    public static string Describe(Interactable thing, out Transform over, out Vector3 point, out string icon)
    {
        over = null;
        point = Vector3.zero;
        icon = "";
        if (thing == null) return "";

        CustomerBrain person = thing.GetComponent<CustomerBrain>();
        if (person != null)
        {
            over = person.transform;
            return person.CustomerName;
        }
        // Round 6 (8 Nov 2026; his call 6: look at a person, their name shows): a seated guest's talk names the guest, over their
        // head, as a customer's does. Nobody at a table is nameless any more (GuestGossip deals names), so "" only before they sit.
        if (thing is GossipChat talk && talk.Person != null)
        {
            over = talk.Person;
            return GuestGossip.NameOf(talk.Person);
        }
        if (thing is StationCloseUp offer)
        {
            point = StationTop(offer.station != null ? offer.station.gameObject : offer.gameObject) + Above;
            icon = NoteIcons.Machine;
            return DrinksName;
        }
        if (thing is StationInteractable station)
        {
            // Over the top of what's drawn of the station (the bench with its mat and caddy, the counter with the tray).
            point = StationTop(station.gameObject) + Above;
            if (station.IsDrinks) icon = NoteIcons.Machine;
            return station.IsDrinks ? DrinksName : station.IsWorkSurface ? BenchName : TrayName;
        }
        if (thing is DropInteractable drop)
        {
            DropSpot spot = drop.GetComponent<DropSpot>();
            point = StationTop(drop.gameObject) + Above;
            return spot != null && spot.Kind == DropSpot.SpotKind.Counter ? TrayName : BenchName;
        }
        // 24 Oct 2026 (Days): the thrift shelf by the bench, with today's find on it: the thrift chip and "Thrift".
        if (thing is ThriftShelf shelf && shelf.Find != null)
        {
            point = TopOf(shelf.Find.gameObject) + Vector3.up * .12f;
            icon = NoteIcons.Thrift;
            return DayOneGuideUI.ThriftName;
        }
        if (thing is ItemInteractable item && item.Job != null)
        {
            point = TopOf(item.Job.gameObject) + Vector3.up * .12f;
            if (item.Job is DrinkJob cup)
            {
                icon = JobTicket.DrinkIconName(cup.Drink);
                return cup.Drink != null ? cup.Drink.drinkName : "Cup";
            }
            string subject = item.Job.Record != null ? item.Job.Record.Subject : "";
            if (string.IsNullOrWhiteSpace(subject)) subject = "Device";
            CustomerBrain owner = item.Job.Owner;
            // 24 Oct 2026 (Days, the side project): a thrift find is nobody's: the thrift chip and "Thrift".
            SideProject find = owner == null ? SideProject.Of(item.Job) : null;
            if (find != null) { icon = NoteIcons.Thrift; return DayOneGuideUI.ThriftName; }
            // A customer's device: its picture and whose it is ("📷 Grace"); with no picture on the sheet, one word for the thing.
            icon = NoteIcons.ForDevice(subject);
            if (owner != null && icon.Length > 0) return owner.CustomerName;
            return Capitalised(DayOneGuideUI.ShortDevice(subject));
        }
        return "";
    }

    static string Capitalised(string word) => string.IsNullOrEmpty(word) ? word : char.ToUpperInvariant(word[0]) + word.Substring(1);

    // A station doesn't move: the top of what's drawn of it, found once a Play session.
    static Vector3 StationTop(GameObject station)
    {
        if (station == null) return Vector3.zero;
        if (stationTops.TryGetValue(station, out Vector3 top)) return top;
        top = TopOf(station);
        stationTops[station] = top;
        return top;
    }

    /// <summary>The top middle of what's drawn of a thing (its own solid parts: DeviceBounds), or its position.</summary>
    public static Vector3 TopOf(GameObject thing) => thing == null ? Vector3.zero : DeviceBounds.Top(thing);

    /// <summary>The bench's or the counter's drop spot (they don't come and go: found once a Play session).</summary>
    public static DropSpot SpotOf(DropSpot.SpotKind kind)
    {
        if (drops == null || drops.Length == 0 || drops[0] == null)
            drops = FindObjectsByType<DropSpot>(FindObjectsInactive.Exclude);
        foreach (DropSpot d in drops)
            if (d != null && d.Kind == kind) return d;
        return null;
    }
}
