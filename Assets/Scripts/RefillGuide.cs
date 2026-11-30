using TMPro;
using UnityEngine;
using UnityEngine.UI;

// ---------------------------------------------------------------------------
// THE REFILL, TAUGHT ONCE (7 Nov 2026, Round 5; his D14 A of 1 Nov: "Two stocks shown as two things (machine and a visible shelf),
// one refill taught once")
//
// His words on 1 Nov: "it says that we have 30 cups and 29, but they still say that we're out... I wonder what kind of bug is
// happening" (N156, 37:35); "I have enough beans!" (N172); "I already refilled it" (N174); "Where do I put it?" (N175). Observer B:
// the "Low at the machine" chip stayed up from 29:48 to the end of Day 3 and all of Day 4, the Now line offered the restock twice,
// he never restocked by hand, and the machine ran dry on Day 4. Nothing ever said that the café keeps its stock in two places, and
// why. The plan: "Teach the refill once, the first time the machine runs low, with a guide card like Day 1's."
//
// So the first time the machine runs low (3 or fewer cups or beans, the back shelf with some: ShopInventory.RefillWanted) while a
// day runs, one card in the Day 1 card's look (DayOneGuideUI: the skin's dark band, the amber bar down its left, the title 20 px in
// gold over the step 26 px bold, a quieter line under it; both 22 px here, not the Day 1 card's 20: every word on the screen is
// 22 px at 1080p or more) sits at the top left just under the Now line (or under the tickets when the line is down), for
// ShowSeconds of the time it can be seen:
//     Refill
//     [machine] Machine holds 12 cups, 12 beans.
//     [shelf] The rest wait on the back shelf: one trip refills it.
// (the step in the day's Now line budget, six words, as the Day 1 card's step is; the quieter line in a note's twelve).
// (the pictures are the Now line's own chips, when the icon sheet has them; the words read alone without). It gives way to whatever
// the Now line gives way to (a talk, the bench, the recap, the morning's intro, the title, the night, the phone) and comes back after
// with the time it had left; it goes early once the refill is in. Then it is told: never again on this machine (PlayerPrefs,
// TaughtKey: the settings' store, as AimHelpNotice keeps its one-time line). A LAB NEVER WRITES IT: in a lab session it counts as
// told unless the lab asks (ForgetForLab), and then for that Play session only, so his own first time is his.
// Built in code on a screen canvas of its own (nothing in the scene changes); CustomerSpawner adds it while playing.
// ---------------------------------------------------------------------------
[DisallowMultipleComponent]
[DefaultExecutionOrder(930)]
public sealed class RefillGuide : MonoBehaviour
{
    /// <summary>Kept with the settings once the card has been read (1): never shown again on this machine.</summary>
    public const string TaughtKey = "FixitFidget.Refill.Taught";
    /// <summary>How long the card stays, counted only while it can be seen (seconds of UiClock; its last 0.3 s a fade).</summary>
    public const float ShowSeconds = 9f;
    const float FadeSeconds = .3f;
    public const int SortingOrder = 29;   // with the Now line's own canvas, under the pins (30)
    // The Day 1 card's sizes (DayOneGuideUI: FullSize 26, its pads, its width), but its title and quieter line at the words' floor
    // (22 px at 1080p; the Day 1 card's are 20).
    public const float StepSize = 26f, TitleSize = 22f, AlsoSize = 22f, Width = 560f, PadLeft = 26f, PadRight = 18f, PadY = 12f, Below = 12f;

    /// <summary>The card's words (PLACEHOLDER COPY for his sister): its title, its step, its quieter line.</summary>
    public const string Title = "Refill";
    public static string StepWords => $"Machine holds {ShopInventory.MachineHolds} cups, {ShopInventory.MachineHolds} beans.";
    public const string AlsoWords = "The rest wait on the back shelf: one trip refills it.";

    static RefillGuide instance;
    static bool taughtInLab = true;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        instance = null;
        taughtInLab = true;
    }

    /// <summary>Whether the refill has been taught (kept with the settings; in a lab, this Play session's own memory).</summary>
    public static bool Taught => CafeLab.Active ? taughtInLab : PlayerPrefs.GetInt(TaughtKey, 0) == 1;

    /// <summary>For a lab: the card is to be shown again (this Play session only; his settings are never touched).</summary>
    public static void ForgetForLab()
    {
        if (!CafeLab.Active) return;
        taughtInLab = false;
        if (instance != null) instance.Restart();
    }

    /// <summary>
    /// A new game forgets the refill's one lesson (29 Nov 2026; the reviewer's "tripped over": New Game forgot the floor markers,
    /// FloorMarker.ForgetTaught, but not this card, so a machine that had ever shown it never showed it to a new game again). New
    /// Game is the one moment "once" starts again; Continue keeps the memory. Never in a lab (a lab session's memory is its own,
    /// and his settings are never touched from one).
    /// </summary>
    public static void ForgetTaught()
    {
        if (CafeLab.Active) return;
        PlayerPrefs.DeleteKey(TaughtKey);
        PlayerPrefs.Save();
        if (instance != null) instance.Restart();
    }

    /// <summary>The card is on the screen now (faded in), and its words as read (tags dropped, lines joined by " / ").</summary>
    public static bool Showing => instance != null && instance.group != null && instance.group.alpha > .5f && instance.panel.gameObject.activeSelf;
    public static string Text => Showing ? Plain(instance.words.text) : "";
    /// <summary>The card on the screen (pixels from the bottom left), or empty while it isn't up.</summary>
    public static Rect OnScreen => Showing ? HudCorners.ScreenRectOf(instance.panel) : Rect.zero;
    /// <summary>How many times it has come up this session (a card that gave way and came back counts once more), and the seconds seen.</summary>
    public static int TimesShown => instance != null ? instance.shownTimes : 0;
    public static float SecondsSeen => instance != null ? instance.seen : 0f;

    Canvas canvas;
    RectTransform panel;
    CanvasGroup group;
    TextMeshProUGUI words;
    bool started, wasUp;
    float seen;
    int shownTimes, refillsAtStart;
    PlayerInteractor player;
    DayOneGuideUI guide;

    void Awake()
    {
        if (instance != null && instance != this) { Destroy(this); return; }
        instance = this;
    }

    void OnDestroy()
    {
        if (instance == this) instance = null;
        if (canvas != null) Destroy(canvas.gameObject);
    }

    // (Not "Reset": Unity calls a method of that name in the editor.)
    void Restart()
    {
        started = false;
        seen = 0f;
        if (group != null) group.alpha = 0f;
    }

    void Update()
    {
        if (Taught) { Hide(); return; }
        ShopInventory stock = ShopInventory.Instance;
        DayClock clock = DayClock.Instance;
        if (stock == null || clock == null) { Hide(); return; }
        // The first time the machine runs low while the day runs: from then until it's told, the card is due.
        if (!started)
        {
            if (clock.DayOver || !stock.RefillWanted || NightWalk.Instance != null && NightWalk.Instance.Active) { Hide(); return; }
            started = true;
            seen = 0f;
            refillsAtStart = Downtime.Today.refills;
        }
        // It goes early once a refill is in (the lesson done), or when its time has been seen; then it's told.
        bool done = Downtime.Today.refills > refillsAtStart || !stock.MachineLow;
        if (done || seen >= ShowSeconds)
        {
            Tell();
            Hide();
            return;
        }
        bool up = !Blocked(clock);
        if (up) seen += UiClock.Delta;
        if (up && !wasUp) shownTimes++;
        if (up && panel == null) Build();
        if (panel == null) return;
        if (up) Place();
        float fadeIn = Mathf.Clamp01(seen / FadeSeconds), fadeOut = Mathf.Clamp01((ShowSeconds - seen) / FadeSeconds);
        float want = up ? Mathf.Min(fadeIn, fadeOut) : 0f;
        group.alpha = up ? want : Mathf.MoveTowards(group.alpha, 0f, UiClock.Delta / FadeSeconds);
        if (up && !wasUp && shownTimes == 1) Sfx.Play2D(DayOneGuideUI.ChangeCue, .7f);   // the Day 1 card's soft tick, the first time
        wasUp = up;
    }

    // Whatever the Now line gives way to, this does too (and the bench, where there is no guide card: checklist v2).
    bool Blocked(DayClock clock)
    {
        if (clock.DayOver || RecapUI.Showing || TitleScreen.Up || UiPins.DayIntroPlaying || PausePhone.Paused) return true;
        if (ConversationController.AnyOpen || ItemInspector.Working) return true;
        if (NightWalk.Instance != null && NightWalk.Instance.Active) return true;
        if (player == null)
        {
            PlayerCarry carry = PlayerCarry.Instance;
            if (carry != null) player = carry.GetComponent<PlayerInteractor>();
        }
        CounterRepairView phone = player != null ? player.GetComponent<CounterRepairView>() : null;
        return phone != null && phone.OwnsInput;
    }

    void Tell()
    {
        if (CafeLab.Active) taughtInLab = true;
        else
        {
            PlayerPrefs.SetInt(TaughtKey, 1);
            PlayerPrefs.Save();
        }
    }

    void Hide()
    {
        if (group != null && group.alpha > 0f) group.alpha = Mathf.MoveTowards(group.alpha, 0f, UiClock.Delta / FadeSeconds);
        wasUp = false;
    }

    // Just under the Now line's card when it's up (they read as one stack: what to do, then why), else under the tickets.
    void Place()
    {
        float scale = canvas.scaleFactor > 0f ? canvas.scaleFactor : 1f;
        if (guide == null) guide = FindAnyObjectByType<DayOneGuideUI>();
        float top;
        Rect card = guide != null ? guide.CardOnScreen : default;
        if (card.width > 0f) top = (Screen.height - card.yMin) / scale + Below;
        else top = (TicketRailUI.BottomEdge > 0f ? TicketRailUI.BottomEdge : 8f) + 16f;
        panel.anchoredPosition = new Vector2(UiSkin.Margin, -top);
    }

    void Build()
    {
        canvas = UiSkin.ScreenCanvas("The refill's card (while playing)", null, SortingOrder, hud: true);
        group = canvas.gameObject.AddComponent<CanvasGroup>();
        group.blocksRaycasts = false;
        group.interactable = false;
        group.alpha = 0f;
        panel = new GameObject("Card", typeof(RectTransform)).GetComponent<RectTransform>();
        panel.SetParent(canvas.transform, false);
        panel.anchorMin = panel.anchorMax = new Vector2(0f, 1f);
        panel.pivot = new Vector2(0f, 1f);
        UiSkin.Paint(panel, UiSkin.Band, UiSkin.Radius);
        Shadow shadow = panel.gameObject.AddComponent<Shadow>();
        shadow.effectColor = new Color(0f, 0f, 0f, .35f);
        shadow.effectDistance = new Vector2(0f, -3f);
        Image edge = UiSkin.Paint(new GameObject("Edge", typeof(RectTransform)).GetComponent<RectTransform>(), UiSkin.Gold, 3f);
        RectTransform edgeRect = edge.rectTransform;
        edgeRect.SetParent(panel, false);
        edgeRect.anchorMin = new Vector2(0f, 0f);
        edgeRect.anchorMax = new Vector2(0f, 1f);
        edgeRect.pivot = new Vector2(0f, .5f);
        edgeRect.offsetMin = new Vector2(8f, 9f);
        edgeRect.offsetMax = new Vector2(13f, -9f);
        words = UiSkin.Text("Words", panel, StepSize, UiSkin.BandText, TextAlignmentOptions.TopLeft, FontStyles.Normal, wrap: true);
        RectTransform w = words.rectTransform;
        w.anchorMin = Vector2.zero;
        w.anchorMax = Vector2.one;
        w.offsetMin = new Vector2(PadLeft, PadY);
        w.offsetMax = new Vector2(-PadRight, -PadY);
        words.text = CardText();
        float inner = Width - PadLeft - PadRight;
        float height = Mathf.Ceil(words.GetPreferredValues(words.text, inner, 0f).y) + 2f * PadY;
        panel.sizeDelta = new Vector2(Width, height);
    }

    // The title in gold over the step, the quieter line under it, the Now line's chips leading the two lines (when the sheet has them).
    static string CardText()
    {
        string machine = NoteIcons.Lead(NoteIcons.Machine), shelf = NoteIcons.Lead(NoteIcons.BackShelf);
        return $"<size={UiSkin.Hud(TitleSize)}><color={UiSkin.HexOf(UiSkin.Gold)}><b>{Title}</b></color></size>\n" +
               $"{machine}<b>{StepWords}</b>\n" +
               $"<size={UiSkin.Hud(AlsoSize)}><color={UiSkin.HexOf(UiSkin.BandFaint)}>{shelf}{AlsoWords}</color></size>";
    }

    static string Plain(string rich)
    {
        if (string.IsNullOrEmpty(rich)) return "";
        var plain = new System.Text.StringBuilder(rich.Length);
        bool inTag = false;
        foreach (char c in rich)
        {
            if (inTag) { if (c == '>') inTag = false; continue; }
            if (c == '<') { inTag = true; continue; }
            plain.Append(c);
        }
        return plain.ToString().Replace("\n", " / ").Replace("  ", " ").Trim();
    }
}
