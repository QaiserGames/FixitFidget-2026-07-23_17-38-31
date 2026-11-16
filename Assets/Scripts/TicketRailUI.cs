using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// THE TICKETS, TOP LEFT: ONE ROW, ALWAYS (26 Oct 2026 (HUD 3); playtest 3, session 3, 7 Oct 2026; the HUD spec of 24 Aug,
// claude/hud-spec.md §3)
// The rail runs left to right from the screen's left edge and stops 16 px short of the window top centre (HudWindow: its
// left edge is 780 px in at 1080p). His answer (24 Oct) to "a 4th ticket starts a second row. OK?": "No, find another way";
// and (26 Oct) every ticket must be visible, with big bold icons. So:
//   * up to three tickets are WIDE dockets (236 px: the face in its ring, the name, the icons, the fault in words);
//   * from four, every ticket is a NARROW docket (96 px: the face in its ring over the name over the icons), all the same,
//     all open, 8 px apart: seven fit before the window with room to spare;
//   * from eight the pitch closes so the rail never reaches the window: the dockets overlap a little, the newest on top,
//     every face whole until ten.
// A ticket changes form in about a quarter of a second (its width eases; its words come back 120 ms after it has opened).
// At the bench every ticket is a 160 x 44 chip in the stage's zone U1 (the face in its ring, the icons, the tape; no words:
// checklist v2, his playtest 5), the rail keeping 512 px clear on the right. The rail itself never takes the pointer: only
// the cards do (their details).
//
// THE BENCH HEARS THE COUNTER (7 Nov 2026, Round 5; his D4 A of 1 Nov). Observer B, 1 Nov: the Officer reached the counter at
// 31:04 as he took Deshawn's phone to the bench; the repair took 89 s; she walked out unseen ("Officer · Let down" on the recap).
// The plan: "The bench hears the counter. The ticket rail (or its chips) stays visible in the close-up, with a door chime when
// someone reaches the counter... pressure you can feel but not see is just loss." The chips were there at the bench, but only for
// jobs already taken: someone waiting at the counter to be heard has no ticket yet, so the bench showed nothing. Now:
//   * THE CHIME: when somebody reaches the counter to be heard while Ace is away from the till (at the bench, in a close-up, or more
//     than AwayFromTill metres from the till's stand point), the café's own bell rings once, flat (the bank's door.bell: "the
//     café's own bell keeps meaning 'someone's here'", the Producer's call 11 of 14 Oct), softer than at the door. Not over the
//     title, the morning's intro or the night; at the till he sees them, so no second ring.
//   * THE COUNTER'S CHIP at the bench: one for each person waiting at the counter to be heard, after the tickets' chips, the same
//     160 x 44: on the skin's dark band with a gold rim (not a ticket's paper: no job is taken yet), their initial in a paper disc
//     inside their patience ring (the tickets' grammar: green, gold, red as it empties clockwise), their name (22 px bold). It
//     drops in with the chime and goes when they're heard (their ticket takes its place) or leave. Only in the close-up: in the
//     café the counter is in sight.
// The labs read CounterChimes, LastChimeFor, AtTheCounter and CounterChipShowing (StationsCheck: the chips in the close-up).
public class TicketRailUI : MonoBehaviour
{
    [SerializeField] private JobTicket ticketPrefab;
    [SerializeField] private Transform rail;
    [SerializeField, Min(0)] private float topInset = 20;
    [SerializeField, Min(140)] private float minimumTicketWidth = 150;   // kept for the scene's serialized field; the dockets' widths are JobTicket's
    [SerializeField, Min(118)] private float ticketHeight = 118;         // kept for the scene's serialized field; the dockets' height is JobTicket.Height
    private readonly List<JobTicket> ordered = new();
    private readonly List<CustomerBrain> stale = new();
    private LayoutGroup authoredLayout;
    private bool layoutWasEnabled;
    private RectTransform railRect;
    private Canvas canvas;

    /// <summary>A wide docket's width (reference pixels): up to three tickets.</summary>
    public const float CardWidth = JobTicket.WideWidth;
    /// <summary>A narrow docket's width: from four tickets, every ticket.</summary>
    public const float NarrowWidth = JobTicket.NarrowWidth;
    /// <summary>A docket's height, its torn foot included.</summary>
    public const float TicketHeight = JobTicket.Height;
    /// <summary>The gap between dockets.</summary>
    public const float Gap = 8f;
    /// <summary>The rail ends this far short of the window top centre (HudWindow).</summary>
    public const float WindowGap = 16f;
    /// <summary>Up to this many tickets are wide dockets; from one more, every ticket is narrow.</summary>
    public const int WideUpTo = 3;

    // AT THE BENCH, CHIPS (checklist v2, 14 Oct 2026; his playtest 5: "the checklist is terrible"; Grace's tab alone was 16
    // words on the first repair's screen). While the close-up is up every tab is a 160 x 44 chip, no words. The rail keeps
    // 512 px clear on the right at the bench, so up to eight chips stay in the stage's zone U1 (24-1408 px across, 20-64 px
    // down) and clear of the job card under the takings.
    public const float CompactWidth = 160f, CompactHeight = 44f, BenchRightReserve = 512f;

    /// <summary>Where the rail must end on a canvas this wide (reference pixels): 16 px short of the window's left edge.</summary>
    public static float RailEnd(float canvasWidth) => canvasWidth * .5f - HudWindow.Width * .5f - WindowGap;

    /// <summary>The width of the rail's canvas in its own units (labs: 1920 at Large, wider at Medium and Small since 15 Nov 2026).</summary>
    public float CanvasWidth => canvas != null && canvas.transform is RectTransform r ? r.rect.width : 1920f;

    // ---- 7 Nov 2026 (Round 5, D4 A): the bench hears the counter (see the header) ----
    /// <summary>The café's own bell, rung flat when somebody reaches the counter while Ace is away from the till.</summary>
    public const string ChimeCue = "door.bell";
    public const float ChimeVolume = .7f;
    /// <summary>Ace is away from the till past this many metres from its stand point (flat), or at the bench, or in a close-up.</summary>
    public const float AwayFromTill = 3f;
    /// <summary>The counter's chip: its ring and disc (the tickets' chip's sizes), its name's size, its gold rim.</summary>
    public const float CounterRingSize = 36f, CounterRingStroke = 4f, CounterDiscSize = 26f, CounterNameSize = 22f, CounterRim = 2f;
    private readonly List<CustomerBrain> atCounter = new();
    private readonly HashSet<CustomerBrain> chimed = new();
    private readonly Dictionary<CustomerBrain, CounterChip> counterChips = new();
    private sealed class CounterChip
    {
        public RectTransform rect;
        public PatienceArc ring;
        public TMPro.TextMeshProUGUI name;
        public Image face;              // 16 Nov 2026: their own picture in the disc, where there is one (NotePhotos.PersonPicture)
        public float born;
        public float width = CompactWidth;   // 16 Nov 2026 (EVERY LINE WHOLE): wider than a chip when their name needs it
    }

    /// <summary>Who waits at the counter to be heard now, in the order they reached it (labs).</summary>
    public IReadOnlyList<CustomerBrain> AtTheCounter => atCounter;
    /// <summary>How many times the counter's bell has rung this session, when it last did (UiClock) and for whom.</summary>
    public int CounterChimes { get; private set; }
    public float LastChimeAt { get; private set; } = -10f;
    public CustomerBrain LastChimeFor { get; private set; }

    /// <summary>The counter's chip for <paramref name="who"/> is drawn now (at the bench), and where on the screen.</summary>
    public bool CounterChipShowing(CustomerBrain who, out Rect onScreen)
    {
        onScreen = Rect.zero;
        if (who == null) return false;
        bool has = counterChips.TryGetValue(who, out CounterChip chip);
        if (!has || chip.rect == null || !chip.rect.gameObject.activeInHierarchy) return false;
        onScreen = HudCorners.ScreenRectOf(chip.rect);
        return onScreen.width > 0f;
    }

    /// <summary>How many counter chips are drawn now.</summary>
    public int CounterChipsShowing
    {
        get
        {
            int n = 0;
            foreach (CounterChip chip in counterChips.Values) if (chip.rect != null && chip.rect.gameObject.activeInHierarchy) n++;
            return n;
        }
    }

    /// <summary>The patience the counter's chip draws for <paramref name="who"/> now (its ring's fill, 0-1), or -1 without a chip.</summary>
    public float CounterChipPatience(CustomerBrain who)
    {
        if (who == null) return -1f;
        bool has = counterChips.TryGetValue(who, out CounterChip chip);
        return has && chip.ring != null ? chip.ring.Fill : -1f;
    }

    /// <summary>
    /// How far down from the top of the screen the tabs reach (reference pixels: the rail's top inset and the dockets'
    /// height), or 0 with no tabs up. The Day 1 guide sits under it.
    /// </summary>
    public static float BottomEdge { get; private set; }

    /// <summary>
    /// The customers with a tab now (their job taken, still in service), in the order their tabs came: whose devices can lie
    /// on the intake tray (DropInteractable watches it with this list; no scene search).
    /// </summary>
    public static IReadOnlyList<CustomerBrain> InService => inService;
    private static readonly List<CustomerBrain> inService = new();

    /// <summary>The form every ticket has now (labs).</summary>
    public JobTicket.Form FormNow { get; private set; } = JobTicket.Form.Wide;
    /// <summary>16 Nov 2026 (EVERY LINE WHOLE): every docket's width and height as the rail gives them now, a grown row's included
    /// (reference pixels; the chip's at the bench).</summary>
    public float DocketWidth { get; private set; } = JobTicket.WideWidth;
    public float DocketHeight { get; private set; } = JobTicket.Height;
    /// <summary>How many tickets are on the rail.</summary>
    public int Count => ordered.Count;
    /// <summary>The rail's right edge now (reference pixels from the screen's left), or 0 with no tabs.</summary>
    public float RightEdge { get; private set; }
    /// <summary>The tickets, in the order they came (labs).</summary>
    public IReadOnlyList<JobTicket> Tickets => ordered;
    /// <summary>
    /// 1 Nov 2026 (his playtest: words over the world drawn across the HUD): the rail's tickets on the screen, pixels from the
    /// bottom left; empty with none up. What speech plates and customers' lines keep clear of (HudCorners.TopPieces).
    /// </summary>
    public Rect OnScreen => railRect != null && ordered.Count > 0 && railRect.gameObject.activeInHierarchy ? HudCorners.ScreenRectOf(railRect) : Rect.zero;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        BottomEdge = 0f;
        inService.Clear();
    }

    private void Start()
    {
        railRect = rail as RectTransform;
        _ = minimumTicketWidth + ticketHeight;   // the scene's old fields, kept so its serialized values still load
        if (railRect == null) return;
        canvas = rail.GetComponentInParent<Canvas>();
        authoredLayout = rail.GetComponent<LayoutGroup>();
        layoutWasEnabled = authoredLayout != null && authoredLayout.enabled;
        // Runtime layout only; the authored scene/prefab remains untouched.
        if (authoredLayout != null) authoredLayout.enabled = false;
        // The rail's own see-through image took the pointer over its whole width.
        Graphic backing = rail.GetComponent<Graphic>();
        if (backing != null) backing.raycastTarget = false;
    }

    private readonly Dictionary<CustomerBrain, JobTicket> tickets = new();

    private void Update()
    {
        // The rail is its own canvas object and nothing was telling it the day had ended, so tickets kept drawing straight
        // over the recap panel. Hide while the recap is up.
        if (rail != null && DayClock.Instance != null)
        {
            bool show = !DayClock.Instance.DayOver;
            if (rail.gameObject.activeSelf != show) rail.gameObject.SetActive(show);
            if (!show) { BottomEdge = 0f; return; }
        }

        // Who is in the café is looked up a few times a second, not every frame: the scene search allocated an array every
        // frame (30 Sept), and a ticket a tenth of a second late is invisible.
        if (Time.frameCount < nextScanFrame) { PruneStale(); return; }
        nextScanFrame = Time.frameCount + 6;
        CustomerBrain[] all = FindObjectsByType<CustomerBrain>(FindObjectsInactive.Exclude);

        // Add tickets for anyone whose job we've accepted.
        foreach (CustomerBrain b in all)
        {
            if (!b.InService || !b.HasJob) continue;
            if (tickets.ContainsKey(b)) continue;
            Add(b);
            Sfx.Play2D("ticket.new");
        }

        HearTheCounter(all);   // 7 Nov 2026 (Round 5, D4 A)
        PruneStale();
    }

    // 7 Nov 2026 (Round 5, D4 A): who waits at the counter to be heard, in the order they got there; the bell once for each, as they
    // get there, while Ace is away from the till (see the header). Someone who reached it while he was there is heard as seen.
    private void HearTheCounter(CustomerBrain[] all)
    {
        atCounter.RemoveAll(c => c == null || !c.isActiveAndEnabled || c.IsLeaving || !c.CanHearIntake);
        chimed.RemoveWhere(c => c == null);
        bool quiet = TitleScreen.Up || UiPins.DayIntroPlaying || NightWalk.Instance != null && NightWalk.Instance.Active;
        foreach (CustomerBrain c in all)
        {
            if (c == null || !c.isActiveAndEnabled || c.IsLeaving || !c.CanHearIntake) continue;
            if (!atCounter.Contains(c)) atCounter.Add(c);
            if (!chimed.Add(c) || quiet || !AwayFromTheTill()) continue;
            Sfx.Play2D(ChimeCue, ChimeVolume);
            CounterChimes++;
            LastChimeAt = UiClock.Now;
            LastChimeFor = c;
        }
    }

    private bool AwayFromTheTill()
    {
        if (ItemInspector.Working) return true;
        PlayerCarry carry = PlayerCarry.Instance;
        PlayerInteractor ace = carry != null ? carry.GetComponent<PlayerInteractor>() : null;
        if (ace == null) return false;
        if (ace.InCloseUp) return true;
        Transform till = ace.CounterStation != null ? ace.CounterStation.StandPoint : null;
        if (till == null) return false;
        Vector3 d = ace.transform.position - till.position;
        d.y = 0f;
        return d.magnitude > AwayFromTill;
    }

    private int nextScanFrame;

    private JobTicket Add(CustomerBrain b)
    {
        JobTicket t = Instantiate(ticketPrefab, rail);
        t.Bind(b);
        tickets.Add(b, t);
        ordered.Add(t);
        born[t] = UiClock.Now;
        if (!inService.Contains(b)) inService.Add(b);
        return t;
    }

    // Remove tickets whose customer is gone or done (every frame: a finished ticket must go at once).
    private void PruneStale()
    {
        stale.Clear();
        foreach (var kv in tickets)
            if (kv.Key == null || !kv.Key.InService || !kv.Key.HasJob) stale.Add(kv.Key);
        if (stale.Count == 0) return;
        foreach (CustomerBrain b in stale)
        {
            ordered.Remove(tickets[b]);
            born.Remove(tickets[b]);
            shown.Remove(tickets[b]);
            widths.Remove(tickets[b]);
            if (tickets[b] != null) Destroy(tickets[b].gameObject);
            tickets.Remove(b);
            inService.Remove(b);
        }
        inService.RemoveAll(c => c == null);
    }

    private void LateUpdate()
    {
        if (railRect == null || canvas == null || !rail.gameObject.activeInHierarchy) { BottomEdge = 0f; Settled = true; return; }
        if (authoredLayout != null) authoredLayout.enabled = false;
        float dt = UiClock.Delta;
        var canvasRect = canvas.transform as RectTransform;
        float width = canvasRect != null ? canvasRect.rect.width : 1920;
        float left = UiSkin.Margin;
        bool bench = ItemInspector.Working;
        int count = ordered.Count;
        // 7 Nov 2026 (Round 5, D4 A): at the bench the counter's chips follow the tickets' in the same row (see the header).
        int waiting = bench ? atCounter.Count : 0, slots = count + waiting;
        float available = bench ? Mathf.Max(CompactWidth, width - left - BenchRightReserve) : Mathf.Max(NarrowWidth, RailEnd(width) - left);
        JobTicket.Form form = bench ? JobTicket.Form.Chip : count <= WideUpTo ? JobTicket.Form.Wide : JobTicket.Form.Narrow;
        // Wide dockets too, if the canvas is narrow: the three would run past the window; then they go narrow.
        if (form == JobTicket.Form.Wide && count * CardWidth + (count - 1) * Gap > available) form = JobTicket.Form.Narrow;
        FormNow = form;
        float cardWidth = bench ? CompactWidth : form == JobTicket.Form.Wide ? CardWidth : NarrowWidth;
        float cardHeight = bench ? CompactHeight : TicketHeight;
        // 16 Nov 2026 (EVERY LINE WHOLE, JobTicket's header): a docket's words are whole or absent, never cut. Where a name or a fault
        // doesn't fit even at UiSkin.LabelFit, every docket of the row grows alike to the room the longest needs (a long name widens
        // the narrow dockets, a long fault heightens the wide ones), so the row stays one row of equal dockets and none overlaps
        // another for it while the row has room (past that the pitch closes as it always has). Each docket says what it needs.
        if (!bench)
        {
            var most = new Vector2(cardWidth, cardHeight);
            for (int i = 0; i < count; i++)
                if (ordered[i] != null) most = Vector2.Max(most, ordered[i].Needs(form, cardWidth));
            cardWidth = most.x;
            cardHeight = most.y;
        }
        DocketWidth = cardWidth;
        DocketHeight = cardHeight;
        // The pitch: a gap of 8 while the row fits; past that the dockets overlap, the newest on top (later siblings draw later).
        float pitch = cardWidth + Gap;
        if (slots > 1 && slots * cardWidth + (slots - 1) * Gap > available) pitch = Mathf.Max(cardWidth * .55f, (available - cardWidth) / (slots - 1));
        PlaceCounterChips(bench, count, pitch, cardHeight);
        float railWidth = count == 0 ? 0f : (count - 1) * pitch + cardWidth;
        railRect.anchorMin = railRect.anchorMax = new Vector2(0, 1);
        railRect.pivot = new Vector2(0, 1);
        railRect.anchoredPosition = new Vector2(left, -topInset);
        railRect.sizeDelta = new Vector2(Mathf.Max(0f, railWidth), cardHeight);
        BottomEdge = count == 0 ? 0f : topInset + cardHeight;
        RightEdge = count == 0 ? 0f : left + railWidth;
        bool settled = true;
        for (int i = 0; i < count; i++)
        {
            if (ordered[i] == null) continue;
            JobTicket t = ordered[i];
            var rect = (RectTransform)t.transform;
            rect.anchorMin = rect.anchorMax = new Vector2(0, 1); rect.pivot = new Vector2(0, 1);
            t.SetForm(form);
            // The width eases between forms (about a quarter of a second); the chip's at once.
            float w = Eased(t, cardWidth, bench, dt);
            rect.sizeDelta = new Vector2(w, bench ? cardHeight : cardHeight - JobTicket.FootHeight);
            Vector2 slot = new Vector2(i * pitch, 0f);
            rect.anchoredPosition = Arrive(t, rect, slot, dt);
            t.SetCardSize(w, cardHeight);
            if (born.ContainsKey(t) || rect.anchoredPosition != slot || Mathf.Abs(w - cardWidth) > .5f) settled = false;
        }
        Settled = settled;
    }

    /// <summary>
    /// Every ticket is in its slot at its form's width, as this frame's LateUpdate put them: none still dropping onto the rail
    /// (Arrive), sliding over or easing its width (the under-a-quarter pulse is a scale, not counted). The labs wait for it before
    /// they read a ticket's place (the HUD lab, 1 Nov 2026: read straight after a long frame, the two dockets just added were
    /// still dropping onto the row as the frame before it had placed them, and were counted as out of it).
    /// </summary>
    public bool Settled { get; private set; } = true;

    private readonly Dictionary<JobTicket, float> widths = new();

    private float Eased(JobTicket ticket, float want, bool atOnce, float dt)
    {
        if (atOnce || !Application.isPlaying || !widths.TryGetValue(ticket, out float w)) { widths[ticket] = want; return want; }
        w = Mathf.Lerp(w, want, 1f - Mathf.Exp(-16f * dt));
        if (Mathf.Abs(w - want) < .5f) w = want;
        widths[ticket] = w;
        return w;
    }

    private void OnDisable()
    {
        if (authoredLayout != null) authoredLayout.enabled = layoutWasEnabled;
        BottomEdge = 0f;
    }

    // JUICE (6 Oct 2026, Mansoor's playtest): a new ticket drops onto the rail from above with a little spring instead of
    // appearing, and the others slide over to make room (or close the gap) rather than jumping. On the UI's own clock
    // (UiClock), so it holds while the phone pauses the game; out of Play (the layout check) every card is put straight
    // in its slot.
    private readonly Dictionary<JobTicket, float> born = new();
    private readonly Dictionary<JobTicket, Vector2> shown = new();
    private const float DropSeconds = .32f, DropFrom = 46f;

    private Vector2 Arrive(JobTicket ticket, RectTransform rect, Vector2 slot, float dt)
    {
        if (!Application.isPlaying)
        {
            shown[ticket] = slot;
            born.Remove(ticket);
            rect.localScale = Vector3.one;
            return slot;
        }
        if (!shown.TryGetValue(ticket, out Vector2 at)) at = slot;
        at = Vector2.Lerp(at, slot, 1f - Mathf.Exp(-14f * dt));
        if ((at - slot).sqrMagnitude < .25f) at = slot;
        shown[ticket] = at;
        float s = 1f;
        Vector2 drop = Vector2.zero;
        if (born.TryGetValue(ticket, out float since))
        {
            float t = Mathf.Clamp01((UiClock.Now - since) / DropSeconds);
            float u = t - 1f;
            float spring = 1f + 2.4f * u * u * u + 1.4f * u * u;   // past the end and back
            drop = new Vector2(0f, DropFrom * (1f - spring));
            s = Mathf.LerpUnclamped(.86f, 1f, spring);
            if (t >= 1f) born.Remove(ticket);
        }
        s *= ticket.PulseScale;   // under a quarter of patience left the docket pulses (M2 §4; the chip's rule since checklist v2)
        rect.localScale = new Vector3(s, s, 1f);
        return at + drop;
    }

    // ---------- 7 Nov 2026 (Round 5, D4 A): the counter's chips at the bench (see the header) ----------

    private readonly List<CustomerBrain> chipsGone = new();

    // After the tickets' chips, one for each person waiting at the counter to be heard, dropping in as the tickets do; only at the
    // bench. A chip goes when its person is heard (their ticket takes over), leaves, or is gone.
    private void PlaceCounterChips(bool bench, int after, float pitch, float height)
    {
        chipsGone.Clear();
        foreach (var kv in counterChips)
            if (kv.Key == null || !atCounter.Contains(kv.Key)) chipsGone.Add(kv.Key);
        foreach (CustomerBrain gone in chipsGone)
        {
            if (counterChips.TryGetValue(gone, out CounterChip old) && old.rect != null) Destroy(old.rect.gameObject);
            counterChips.Remove(gone);
        }
        if (!bench)
        {
            foreach (CounterChip chip in counterChips.Values)
                if (chip.rect != null && chip.rect.gameObject.activeSelf) chip.rect.gameObject.SetActive(false);
            return;
        }
        float x = after * pitch;
        for (int i = 0; i < atCounter.Count; i++)
        {
            CustomerBrain who = atCounter[i];
            if (who == null) continue;
            if (!counterChips.TryGetValue(who, out CounterChip chip) || chip.rect == null)
            {
                chip = MakeCounterChip(who);
                counterChips[who] = chip;
            }
            if (!chip.rect.gameObject.activeSelf)
            {
                chip.rect.gameObject.SetActive(true);
                chip.born = UiClock.Now;
            }
            chip.rect.sizeDelta = new Vector2(chip.width, height);
            float t = Mathf.Clamp01((UiClock.Now - chip.born) / DropSeconds), u = t - 1f;
            float spring = 1f + 2.4f * u * u * u + 1.4f * u * u;   // past the end and back, as a ticket drops onto the rail
            chip.rect.anchoredPosition = new Vector2(x, DropFrom * (1f - spring));
            x += pitch + (chip.width - CompactWidth);   // a chip grown for its name keeps the next clear of it
            float s = Mathf.LerpUnclamped(.86f, 1f, spring);
            chip.rect.localScale = new Vector3(s, s, 1f);
            float patience = who.PatienceFraction;
            chip.ring.Set(CounterRingSize * .5f - CounterRingStroke * .5f, CounterRingStroke, patience, PatienceColour(patience));
        }
    }

    // The tickets' ring's colours: green with time to spare, gold from half, red under a quarter.
    private static Color PatienceColour(float patience) => patience > .5f ? UiSkin.Brand : patience > .25f ? UiSkin.Gold : UiSkin.Red;

    private CounterChip MakeCounterChip(CustomerBrain who)
    {
        var chip = new CounterChip { born = UiClock.Now };
        chip.rect = Child("Counter chip: " + who.CustomerName, rail);
        chip.rect.anchorMin = chip.rect.anchorMax = new Vector2(0f, 1f);
        chip.rect.pivot = new Vector2(0f, 1f);
        chip.rect.sizeDelta = new Vector2(CompactWidth, CompactHeight);
        UiSkin.Paint(chip.rect, UiSkin.Gold, 12f);   // the rim: not a ticket's paper, no job taken yet
        RectTransform plate = Child("Plate", chip.rect);
        plate.anchorMin = Vector2.zero;
        plate.anchorMax = Vector2.one;
        plate.offsetMin = new Vector2(CounterRim, CounterRim);
        plate.offsetMax = new Vector2(-CounterRim, -CounterRim);
        UiSkin.Paint(plate, UiSkin.Band, 10f);
        RectTransform ringRect = Child("Patience ring", chip.rect);
        ringRect.anchorMin = ringRect.anchorMax = new Vector2(0f, .5f);
        ringRect.pivot = new Vector2(.5f, .5f);
        ringRect.anchoredPosition = new Vector2(6f + CounterRingSize * .5f, 0f);
        ringRect.sizeDelta = new Vector2(CounterRingSize, CounterRingSize);
        chip.ring = ringRect.gameObject.AddComponent<PatienceArc>();
        chip.ring.raycastTarget = false;
        RectTransform disc = Child("Disc", ringRect);
        disc.anchorMin = disc.anchorMax = new Vector2(.5f, .5f);
        disc.pivot = new Vector2(.5f, .5f);
        disc.sizeDelta = new Vector2(CounterDiscSize, CounterDiscSize);
        UiSkin.Paint(disc, UiSkin.Paper, CounterDiscSize * .5f);
        TMPro.TextMeshProUGUI initial = UiSkin.Text("Initial", disc, UiSkin.Hud(CounterNameSize), UiSkin.Ink, TMPro.TextAlignmentOptions.Center, TMPro.FontStyles.Bold);
        initial.rectTransform.anchorMin = Vector2.zero;
        initial.rectTransform.anchorMax = Vector2.one;
        initial.rectTransform.offsetMin = initial.rectTransform.offsetMax = Vector2.zero;
        string called = who.CustomerName ?? "";
        initial.text = called.Length > 0 ? char.ToUpperInvariant(called[0]).ToString() : "?";
        // 16 Nov 2026 (round 1, ONE PICTURE A PERSON): their own picture in the disc where there is one (Grace, the Officer), as
        // their ticket's ring and the talk box's disc wear it (NotePhotos.PersonPicture); their initial where there isn't.
        disc.gameObject.AddComponent<Mask>().showMaskGraphic = true;
        RectTransform faceRect = Child("Face", disc);
        faceRect.anchorMin = Vector2.zero;
        faceRect.anchorMax = Vector2.one;
        faceRect.offsetMin = faceRect.offsetMax = Vector2.zero;
        chip.face = faceRect.gameObject.AddComponent<Image>();
        chip.face.preserveAspect = true;
        chip.face.raycastTarget = false;
        Sprite picture = NotePhotos.PersonPicture(called, who.Identity != null ? who.Identity.PortraitAt(who.PatienceFraction) : null);
        chip.face.sprite = picture;
        chip.face.enabled = picture != null;
        initial.gameObject.SetActive(picture == null);
        chip.name = UiSkin.Text("Name", chip.rect, UiSkin.Hud(CounterNameSize), UiSkin.BandText, TMPro.TextAlignmentOptions.MidlineLeft, TMPro.FontStyles.Bold);
        RectTransform n = chip.name.rectTransform;
        n.anchorMin = Vector2.zero;
        n.anchorMax = Vector2.one;
        n.offsetMin = new Vector2(CounterNameLeft, 0f);
        n.offsetMax = new Vector2(-CounterNameRight, 0f);
        // 16 Nov 2026 (EVERY LINE WHOLE, JobTicket's header): the name whole (it ended in "…" for Malcolm at the UI pass's 26 px):
        // 26 down to UiSkin.LabelFit, then the chip a little wider (up to half again), else no name (the disc says who).
        chip.name.overflowMode = TMPro.TextOverflowModes.Overflow;
        chip.name.margin = Vector4.zero;
        float box = CompactWidth - CounterNameLeft - CounterNameRight;
        if (!UiSkin.FitWhole(chip.name, called, box, CompactHeight, UiSkin.Hud(CounterNameSize), UiSkin.LabelFit, out Vector2 need))
        {
            float grown = Mathf.Ceil(CompactWidth + need.x - box);
            if (grown <= CompactWidth * 1.5f)
            {
                chip.width = grown;
                UiSkin.FitWhole(chip.name, called, need.x, CompactHeight, UiSkin.Hud(CounterNameSize), UiSkin.LabelFit, out _);
            }
            else chip.name.text = "";
        }
        return chip;
    }

    // The counter chip's name box: right of its ring, 8 short of its edge.
    private const float CounterNameLeft = 6f + CounterRingSize + 8f, CounterNameRight = 8f;

    private static RectTransform Child(string name, Transform parent)
    {
        var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        return rect;
    }

    // ---------- the labs ----------

    /// <summary>
    /// The HUD lab: a ticket for a stand-in customer (an inactive CustomerBrain the lab made up; the rail's scan never sees it,
    /// so it stays until LabClear). Counted in InService like any ticket.
    /// </summary>
    public JobTicket LabStandIn(CustomerBrain brain)
    {
        if (brain == null) return null;
        return tickets.TryGetValue(brain, out JobTicket had) ? had : Add(brain);
    }

    /// <summary>The HUD lab: every stand-in's ticket taken off the rail.</summary>
    public void LabClear(IEnumerable<CustomerBrain> standIns)
    {
        foreach (CustomerBrain b in standIns)
        {
            if (b == null || !tickets.TryGetValue(b, out JobTicket t)) continue;
            ordered.Remove(t);
            born.Remove(t);
            shown.Remove(t);
            widths.Remove(t);
            if (t != null) Destroy(t.gameObject);
            tickets.Remove(b);
            inService.Remove(b);
        }
    }
}

/// <summary>
/// 7 Nov 2026 (Round 5, D4 A): the counter chip's patience ring (TicketRailUI): a faint full track and, over it, the patience left as
/// an arc clockwise from the top, in a stroke of a fixed width. Its mesh is built again only when its shape, fill or colour change.
/// </summary>
public sealed class PatienceArc : MaskableGraphic
{
    float radius = 16f, stroke = 4f, fill = 1f;
    Color arc = Color.white;

    /// <summary>The share of the ring drawn now (0-1): the patience it shows.</summary>
    public float Fill => fill;

    /// <summary>The ring's radius (to the middle of its stroke) and stroke, in canvas units, the share drawn, and its colour.</summary>
    public void Set(float r, float s, float f, Color c)
    {
        r = Mathf.Max(1f, r);
        s = Mathf.Max(.5f, s);
        f = Mathf.Clamp01(f);
        if (Mathf.Abs(r - radius) < .05f && Mathf.Abs(s - stroke) < .05f && Mathf.Abs(f - fill) < .002f && c == arc) return;
        radius = r;
        stroke = s;
        fill = f;
        arc = c;
        SetVerticesDirty();
    }

    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();
        float inner = Mathf.Max(0f, radius - stroke * .5f), outer = radius + stroke * .5f;
        Band(vh, inner, outer, 1f, new Color(1f, 1f, 1f, .2f * color.a));
        if (fill > 0f) Band(vh, inner, outer, fill, new Color(arc.r, arc.g, arc.b, arc.a * color.a));
    }

    // From the top, clockwise, for share of the way round.
    static void Band(VertexHelper vh, float inner, float outer, float share, Color32 c)
    {
        int segments = Mathf.Clamp(Mathf.CeilToInt(64f * share), 1, 64);
        for (int i = 0; i < segments; i++)
        {
            float a = Mathf.PI * .5f - share * Mathf.PI * 2f * i / segments;
            float b = Mathf.PI * .5f - share * Mathf.PI * 2f * (i + 1) / segments;
            Vector2 da = new Vector2(Mathf.Cos(a), Mathf.Sin(a)), db = new Vector2(Mathf.Cos(b), Mathf.Sin(b));
            int start = vh.currentVertCount;
            vh.AddVert(da * inner, c, Vector2.zero);
            vh.AddVert(da * outer, c, Vector2.zero);
            vh.AddVert(db * outer, c, Vector2.zero);
            vh.AddVert(db * inner, c, Vector2.zero);
            vh.AddTriangle(start, start + 1, start + 2);
            vh.AddTriangle(start, start + 2, start + 3);
        }
    }
}
