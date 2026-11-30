using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// ---------------------------------------------------------------------------
// THE QUEST ON THE HUD: ONE CHIP, AND THE CHECKPOINT (10 Nov 2026; the spine: see Spine and Quests)
//
// His words (10 Nov): "the whole checkpoint or the building up to whatever you're currently working on ... it would make the
// purpose and the game feel more alive". And 7 Nov: "More icons and less words are always better."
//
// THE CHIP hangs under the HUD's column, top right, in the Now line's family (the ink band with a gold edge): the main quest's
// NEXT STEP as its picture and at most four words ("Sell 3 coffees"), and under them its count on a thin gold bar ("2 / 3",
// "$45 / $150"), or, for a step that is a tick, the quest's own name and how many of its steps are in ("Get the keys · 1 / 3").
// One chip, one step: the rest of the quests are on the phone's Quests page. It shows whenever the column does, and folds away
// with it at the bench, at night and under the recap (HudCorners.Showing, BenchStrip, ShowsNight).
//
// THE CHECKPOINT is the moment a step lands (Quests.StepDone): the chip's words turn gold, a gold tick stands on its picture's
// corner (drawn, the phone's own tick: never a letter the font might not have), it jumps once, and the star's sound plays; 2.6 s
// later the next step slides in. A side quest's step lands the same way (its words,
// then the main step again). A quest's last step brings a card under the window for 4.5 s: the quest's picture, "Quest done",
// its name and what it got Ace. A side quest first offered says "New quest" on the chip for 3 s. Checkpoints that land while
// the HUD is down (a star counted at closing) wait their turn and play when it is next up (the next morning), one at a time.
//
// Made while playing, on a canvas of its own (2, the HUD's own layer); nothing in the scene changes. It also keeps the quests
// ticking (Quests.Tick, four times a second), HUD up or not, so the phone and the recap read a log that is current.
//
// 29 NOV 2026: THE CHIP SAYS IT AS IT HAPPENS (his words that night: "It still lacks in feeling like a game or something that
// you can hold and see that you are progressing towards"; the reviewer's items 1 and 2). The game counted his progress and the
// chip did not show it at the moment it happened. Two things, and no rule of the game changes (a star still lands at closing):
//   * A STAR'S BAR IS FULL. On his Day 1 of 15 Nov the first star's bar was full after customer 3 of 7 and then sat at "5 / 5"
//     all day with nothing said (the star is given at closing, on the phone). Now, when the next step is a star's rung (a step
//     with a `done` rule of its own) whose count has reached its target, the chip shows the star's name in gold over "Star at
//     closing" (StarAtClosingWords, three words, a placeholder for his sister) in place of the bar and the count; it jumps
//     once as it turns and plays the Now line's soft tick. No gold tick on the picture: nothing has landed yet. If a bad review
//     later that day takes the count back under, the bar comes back without ceremony.
//   * A REVIEW MOVES THE COUNT. "12 / 30" became "14 / 30" without a sound or a movement. Now, when the count moves under his
//     eyes (the same step, the chip up, no checkpoint), the chip jumps once and its row is lit for half a second
//     (CountHoldSeconds): the step's words in the count's own gold when it went up, the words and the count in the sign's
//     plum-pink (HudMoney.PlumPink: the till's figure when money leaves it) when it went down. With the pop over the
//     customer's head (Juice.ReviewPoints) it is one fact seen moving: the cause over the head, the total in the corner.
//     (The count has always been drawn in gold, so "its count in gold" alone would have shown nothing: the words join it.)
// ---------------------------------------------------------------------------
[DisallowMultipleComponent]
public sealed class QuestHud : MonoBehaviour
{
    public static QuestHud Instance { get; private set; }

    /// <summary>How much lower the HUD's own toast sits, to hang under the chip (HudCorners.BuildToast).</summary>
    public const float ChipRoom = ChipHeight + 8f;

    // 15 Nov 2026 (the UI pass): 20 wider than the column above it, to the left. With the count at the HUD's floor (22 px at
    // Medium) the quest's name beside it ("A second Ace's") had 9 fewer units and ran into "0 / 4" (his Mac, the talk lab's
    // first frame); the pieces above are 242 to 282 wide and the goal under it 418, so nothing lines up on 296 anyway.
    const float ChipWidth = HudCorners.ColumnWidth + 20f, ChipHeight = 68f, ChipGap = 10f;
    const float IconSize = 36f, WordsSize = 24f, CountSize = 22f, BarHeight = 6f;
    // The picture stands on a disc of the phone's paper (PaperSize across, PaperLeft in from the chip's left); the words begin
    // WordsLeft in, clear of the disc and of the tick on its corner.
    const float PaperSize = 50f, PaperLeft = 18f, WordsLeft = 78f, BarGap = 10f, CountRight = 12f;
    // The tick's disc (24 across) on the paper's lower right, from the chip's top left.
    const float TickLeft = 50f, TickTop = -42f;
    const float TickSeconds = .25f, CheckpointSeconds = 2.6f, NewQuestSeconds = 3f, CardSeconds = 4.5f, PunchSeconds = .3f;
    /// <summary>29 Nov 2026: the line under a star's name once the day's reviews have filled its bar (the star itself lands at
    /// closing). PLACEHOLDER COPY for his sister: three words (a HUD line is at most six).</summary>
    public const string StarAtClosingWords = "Star at closing";
    /// <summary>29 Nov 2026: how long the chip's row stays lit after its count moved (seconds of the UI's clock).</summary>
    public const float CountHoldSeconds = .5f;
    const float CardWidth = 620f, CardHeight = 118f, CardTop = 196f;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() => Instance = null;

    // Made as the scene comes in, and again after a reload (TitleScreen runs these hooks again: each finds its own first).
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Make()
    {
        if (Instance != null || !Application.isPlaying) return;
        if (FindAnyObjectByType<DayClock>() == null) return;   // a scene with no day has no quest to show
        new GameObject("Quest HUD (while playing)").AddComponent<QuestHud>();
    }

    static readonly Vector3[] Corners = new Vector3[4];

    Canvas canvas;
    CanvasGroup chipGroup, cardGroup;
    RectTransform chip, edge, bar, fill, card;
    Image icon, cardIcon, tickDisc, paper, cardPaper;
    TMP_Text words, under, count, cardTitle, cardLine;
    float nextTick, punchAt = -10f;
    string shownKey = "";

    // What the chip is saying instead of the next step, until `until`: a checkpoint's tick, or a new quest.
    enum Say { Step, Checkpoint, NewQuest }
    Say saying = Say.Step;
    float until;

    struct Moment { public Quest quest; public QuestStep step; public bool questDone, offered; }
    readonly Queue<Moment> waiting = new Queue<Moment>();
    readonly HashSet<string> seen = new HashSet<string>();   // the quests already in play (so a new one can say so)
    bool seenSet;
    float cardUntil = -1f;

    // ---- what the labs read ----
    /// <summary>The chip is on screen.</summary>
    public bool ChipShowing => canvas != null && canvas.enabled && chipGroup != null && chipGroup.alpha > .5f;
    /// <summary>The chip's words as drawn (the step, or a checkpoint's), and the line under them.</summary>
    public string ChipWords => words != null ? words.text : "";
    public string ChipUnder => (under != null && under.gameObject.activeSelf ? under.text : "") + (count != null && count.gameObject.activeSelf ? " " + count.text : "");
    /// <summary>The chip is showing a checkpoint (a step that just landed) now.</summary>
    public bool CheckpointShowing => ChipShowing && saying == Say.Checkpoint;
    /// <summary>The chip wears its gold tick (a checkpoint, or a quest with every step in).</summary>
    public bool ChipTicked => ChipShowing && tickDisc != null && tickDisc.gameObject.activeSelf;
    /// <summary>The chip's picture stands on its paper disc (labs: an ink-drawn icon is lost on the band without it).</summary>
    public bool PictureOnPaper => icon != null && icon.enabled && paper != null && paper.enabled && icon.transform.parent == paper.transform;
    /// <summary>The bar under the words stops short of the count beside it (labs), or there is no bar or no count.</summary>
    public bool BarClearOfCount
    {
        get
        {
            if (bar == null || count == null || !bar.gameObject.activeSelf || !count.gameObject.activeSelf) return true;
            bar.GetWorldCorners(Corners);
            float barRight = Corners[2].x;
            count.rectTransform.GetWorldCorners(Corners);
            float countLeft = Corners[2].x - count.GetPreferredValues(count.text, 4000f, 0f).x * count.rectTransform.lossyScale.x;
            return barRight <= countLeft - 2f;
        }
    }
    /// <summary>The quest-done card is up.</summary>
    public bool CardShowing => cardGroup != null && cardGroup.alpha > .5f;
    public string CardWords => cardTitle != null ? cardTitle.text + " · " + cardLine.text : "";
    /// <summary>Checkpoints still waiting for the HUD to come up.</summary>
    public int Waiting => waiting.Count;
    /// <summary>How many checkpoints the chip has played this session (labs).</summary>
    public int CheckpointsPlayed { get; private set; }
    /// <summary>29 Nov 2026 (labs): the chip is saying that a star's bar is full and the star comes at closing.</summary>
    public bool StarWaitsShowing => ChipShowing && saying == Say.Step && stepFull && ReferenceEquals(shownKey, stepKey);
    /// <summary>29 Nov 2026 (labs): how many times the chip turned to "Star at closing" this session (each with its one jump and tick).</summary>
    public int StarWaitsSaid { get; private set; }
    /// <summary>29 Nov 2026 (labs): how many times the chip jumped because its count moved (no checkpoint), and whether its row is lit for that now.</summary>
    public int CountJumps { get; private set; }
    public bool CountHeld => saying == Say.Step && stepHeld != 0 && UiClock.Now < heldUntil;
    /// <summary>29 Nov 2026 (labs): the bar under the words is drawn; the words' and the count's colours as drawn; the chip's size now (1 at rest).</summary>
    public bool BarShowing => bar != null && bar.gameObject.activeSelf;
    public Color WordsColour => words != null ? words.color : Color.clear;
    public Color CountColour => count != null ? count.color : Color.clear;
    public float ChipScale => chip != null ? chip.localScale.x : 1f;
    /// <summary>The chip's rectangle on screen, pixels (labs: it must clear the column and the toast).</summary>
    public Rect ChipRect
    {
        get
        {
            if (chip == null) return default;
            chip.GetWorldCorners(Corners);   // a screen-space canvas: its world is the screen's pixels
            return Rect.MinMaxRect(Corners[0].x, Corners[0].y, Corners[2].x, Corners[2].y);
        }
    }

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        Build();
        Quests.StepDone += OnStep;
        Quests.QuestDone += OnQuest;
    }

    void OnDestroy()
    {
        Quests.StepDone -= OnStep;
        Quests.QuestDone -= OnQuest;
        if (Instance == this) Instance = null;
    }

    void OnStep(Quest quest, QuestStep step) => waiting.Enqueue(new Moment { quest = quest, step = step });

    void OnQuest(Quest quest) => waiting.Enqueue(new Moment { quest = quest, questDone = true });

    // ------------------------------------------------------------------ building it

    void Build()
    {
        canvas = UiSkin.ScreenCanvas("Quest HUD canvas", transform, HudCorners.SortingOrder, hud: true);
        var root = (RectTransform)canvas.transform;

        // The chip, under the column (the HUD's toast hangs under it: ChipRoom).
        chip = Box("Quest chip (the main quest's next step)", root, new Vector2(1f, 1f), new Vector2(1f, 1f),
            new Vector2(-HudCorners.ColumnRight, -(HudCorners.ColumnTop + HudCorners.ColumnFoot + ChipGap)), new Vector2(ChipWidth, ChipHeight));
        UiSkin.Paint(chip, UiSkin.Band, UiSkin.Radius);
        var shadow = chip.gameObject.AddComponent<Shadow>();
        shadow.effectColor = new Color(0f, 0f, 0f, .35f);
        shadow.effectDistance = new Vector2(0f, -3f);
        chipGroup = chip.gameObject.AddComponent<CanvasGroup>();
        chipGroup.interactable = false;
        chipGroup.blocksRaycasts = false;
        chipGroup.alpha = 0f;

        edge = Box("Edge", chip, new Vector2(0f, .5f), new Vector2(0f, .5f), new Vector2(8f, 0f), new Vector2(5f, ChipHeight - 20f));
        UiSkin.Paint(edge, UiSkin.Gold, 3f);

        // The picture stands on a disc of the phone's own paper. (The icon sheet is drawn in ink for light paper: straight on the
        // band, a mug's outline, handle and steam were lost and "Sell 3 coffees" wore a brown square; the cart's first runs.)
        RectTransform paperBox = Box("Picture paper", chip, new Vector2(0f, .5f), new Vector2(0f, .5f), new Vector2(PaperLeft, 0f), new Vector2(PaperSize, PaperSize));
        paper = paperBox.gameObject.AddComponent<Image>();
        paper.sprite = UiSkin.Circle;
        paper.color = UiSkin.Paper;
        paper.raycastTarget = false;
        RectTransform iconBox = Box("Picture", paperBox, new Vector2(.5f, .5f), new Vector2(.5f, .5f), Vector2.zero, new Vector2(IconSize, IconSize));
        icon = iconBox.gameObject.AddComponent<Image>();
        icon.preserveAspect = true;
        icon.raycastTarget = false;
        // The tick: a gold disc on the picture's corner with the phone's own drawn tick in it (a step done).
        RectTransform disc = Box("Tick", chip, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(TickLeft, TickTop), new Vector2(24f, 24f));
        tickDisc = disc.gameObject.AddComponent<Image>();
        tickDisc.sprite = UiSkin.Circle;
        tickDisc.color = UiSkin.Gold;
        tickDisc.raycastTarget = false;
        RectTransform mark = Box("Mark", disc, new Vector2(.5f, .5f), new Vector2(.5f, .5f), Vector2.zero, new Vector2(16f, 16f));
        Image markImage = mark.gameObject.AddComponent<Image>();
        markImage.sprite = IconLibrary.Get(RecapPhone.GlyphTick);
        markImage.color = UiSkin.Ink;
        markImage.preserveAspect = true;
        markImage.raycastTarget = false;
        disc.gameObject.SetActive(false);

        words = UiSkin.Text("Step", chip, UiSkin.Hud(WordsSize), UiSkin.BandText, TextAlignmentOptions.MidlineLeft, UiSkin.SemiBold);
        Place(words.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(WordsLeft, -6f), new Vector2(ChipWidth - WordsLeft - 8f, 30f));
        // Four words always fit the column; a longer checkpoint shrinks, never wraps. 15 Nov 2026 (the UI pass): from the HUD's
        // floor down to 18 px at Medium, as far as it shrank before the pass ("Lift the dust sheets" needs about 19): the one
        // HUD text allowed under the floor, and only for the longest steps. Semibold: it says what to do.
        words.enableAutoSizing = true;
        words.fontSizeMax = UiSkin.Hud(WordsSize);
        words.fontSizeMin = 21f;   // 18 px at Medium (a whole number: TextMesh Pro steps sizes by 0.05)

        // Under the words: the bar and its count, or the quest's name and its steps.
        bar = Box("Bar", chip, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(WordsLeft, -46f), new Vector2(118f, BarHeight));
        UiSkin.Paint(bar, UiSkin.BandLine, BarHeight / 2f);
        fill = Box("Fill", bar, new Vector2(0f, .5f), new Vector2(0f, .5f), Vector2.zero, new Vector2(0f, BarHeight));
        UiSkin.Paint(fill, UiSkin.Gold, BarHeight / 2f);
        count = UiSkin.Text("Count", chip, UiSkin.Hud(CountSize), UiSkin.Gold, TextAlignmentOptions.MidlineRight, FontStyles.Bold);
        Place(count.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-CountRight, -36f), new Vector2(150f, 26f));
        under = UiSkin.Text("Quest", chip, UiSkin.Hud(CountSize), UiSkin.BandFaint, TextAlignmentOptions.MidlineLeft, FontStyles.Bold);
        Place(under.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(WordsLeft, -36f), new Vector2(ChipWidth - WordsLeft - 8f, 26f));
        under.enableAutoSizing = true;   // as the step's words (above)
        under.fontSizeMax = UiSkin.Hud(CountSize);
        under.fontSizeMin = 21f;

        // The quest-done card, under the window.
        card = Box("Quest done (card)", root, new Vector2(.5f, 1f), new Vector2(.5f, 1f), new Vector2(0f, -CardTop), new Vector2(CardWidth, CardHeight));
        UiSkin.Paint(card, UiSkin.Band, UiSkin.Radius + 4f);
        var cardShadow = card.gameObject.AddComponent<Shadow>();
        cardShadow.effectColor = new Color(0f, 0f, 0f, .4f);
        cardShadow.effectDistance = new Vector2(0f, -4f);
        cardGroup = card.gameObject.AddComponent<CanvasGroup>();
        cardGroup.interactable = false;
        cardGroup.blocksRaycasts = false;
        cardGroup.alpha = 0f;
        RectTransform cardEdge = Box("Edge", card, new Vector2(0f, .5f), new Vector2(0f, .5f), new Vector2(10f, 0f), new Vector2(6f, CardHeight - 28f));
        UiSkin.Paint(cardEdge, UiSkin.Gold, 3f);
        RectTransform cardPaperBox = Box("Picture paper", card, new Vector2(0f, .5f), new Vector2(0f, .5f), new Vector2(26f, 0f), new Vector2(92f, 92f));
        cardPaper = cardPaperBox.gameObject.AddComponent<Image>();
        cardPaper.sprite = UiSkin.Circle;
        cardPaper.color = UiSkin.Paper;
        cardPaper.raycastTarget = false;
        RectTransform cardIconBox = Box("Picture", cardPaperBox, new Vector2(.5f, .5f), new Vector2(.5f, .5f), Vector2.zero, new Vector2(66f, 66f));
        cardIcon = cardIconBox.gameObject.AddComponent<Image>();
        cardIcon.preserveAspect = true;
        cardIcon.raycastTarget = false;
        cardTitle = UiSkin.Text("Title", card, 34f, UiSkin.Gold, TextAlignmentOptions.MidlineLeft, FontStyles.Bold);
        Place(cardTitle.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(130f, -16f), new Vector2(CardWidth - 150f, 44f));
        cardLine = UiSkin.Text("Line", card, 26f, UiSkin.BandText, TextAlignmentOptions.MidlineLeft, UiSkin.SemiBold);   // 15 Nov 2026: a sentence, semibold
        Place(cardLine.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(130f, -62f), new Vector2(CardWidth - 150f, 38f));
        card.gameObject.SetActive(false);
    }

    static RectTransform Box(string name, Transform parent, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size)
    {
        var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        Place(rect, anchor, pivot, position, size);
        return rect;
    }

    static void Place(RectTransform rect, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size)
    {
        rect.anchorMin = rect.anchorMax = anchor;
        rect.pivot = pivot;
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
    }

    // ------------------------------------------------------------------ every frame

    void Update()
    {
        // The quests keep counting whether or not anything is drawn (the phone reads the same log).
        if (Time.unscaledTime >= nextTick && Ready)
        {
            nextTick = Time.unscaledTime + TickSeconds;
            Quests.Tick();
            NoticeNewQuests();
        }
    }

    // The save has been pushed into the game (GameBootstrap.Start has run: the clock knows its day) and no title is up.
    static bool Ready => DayClock.Instance != null && SaveManager.Instance != null && !TitleScreen.Up && Time.frameCount > 2;

    // A side quest that has just come into play says so once. The first look after a boot only remembers who is there.
    void NoticeNewQuests()
    {
        if (!Quests.Settled) return;
        List<Quest> now = Quests.InPlay();
        if (!seenSet)
        {
            foreach (Quest q in now) seen.Add(q.id);
            seenSet = true;
            return;
        }
        foreach (Quest q in now)
            if (seen.Add(q.id) && !Quests.Done(q)) waiting.Enqueue(new Moment { quest = q, offered = true });
    }

    void LateUpdate()
    {
        if (canvas == null) return;
        HudCorners hud = HudCorners.Instance;
        bool up = hud != null && hud.Showing && !hud.ShowsNight && !hud.BenchStrip && !TitleScreen.Up;
        Quest main = up ? Quests.Main : null;
        float now = UiClock.Now, dt = UiClock.Delta;

        // The card rides its own clock: it finishes even if the chip folds away under it.
        if (cardUntil >= 0f)
        {
            float left = cardUntil - now;
            bool cardOn = up && left > 0f;
            cardGroup.alpha = Mathf.MoveTowards(cardGroup.alpha, cardOn ? 1f : 0f, dt * 6f);
            if (left <= 0f && cardGroup.alpha <= .01f) { cardUntil = -1f; card.gameObject.SetActive(false); }
        }

        bool show = up && (main != null || saying != Say.Step || waiting.Count > 0);
        chipGroup.alpha = Mathf.MoveTowards(chipGroup.alpha, show ? 1f : 0f, dt * 8f);
        // 16 Nov 2026 (round 1; B7, the pause lab's 12b-phone-quests: "Open for business 0 / 5" on the chip beside the phone's own
        // Quests page): while the phone is up it says the quest itself, so the chip steps aside, at once (the UI's clock stands
        // still under the phone: no fade), as the HUD's jar does (HudCorners.Layout); it comes back as the phone goes.
        if (PausePhone.Paused) chipGroup.alpha = 0f;
        if (!up) return;

        // What the chip says: a moment's words for their seconds, then the next waiting moment, then the next step.
        if (saying != Say.Step && now >= until) saying = Say.Step;
        if (saying == Say.Step && waiting.Count > 0 && cardUntil < 0f) Play(waiting.Dequeue(), now);
        if (saying == Say.Step) ShowStep(main, now);

        // The one jump: a checkpoint's, a count that moved, a star's bar that filled (29 Nov 2026).
        float p = Mathf.Clamp01((now - punchAt) / PunchSeconds);
        chip.localScale = Vector3.one * (p >= 1f ? 1f : 1f + .09f * Mathf.Sin(p * Mathf.PI));
    }

    void Play(Moment m, float now)
    {
        if (m.questDone)
        {
            ShowCard(m.quest, now);
            return;
        }
        if (m.offered)
        {
            saying = Say.NewQuest;
            until = now + NewQuestSeconds;
            Draw("new:" + m.quest.id, m.quest.icon, "New quest", m.quest.title, "", -1f, UiSkin.Gold, false, UiSkin.BandFaint, UiSkin.Gold);
            Sfx.Play2D("ticket.new", .7f);
            return;
        }
        saying = Say.Checkpoint;
        until = now + CheckpointSeconds;
        punchAt = now;
        CheckpointsPlayed++;
        int done = Quests.StepsDone(m.quest);
        Draw("done:" + m.step.id, m.step.icon, m.step.words, m.quest.title, done + " / " + m.quest.steps.Length, -1f, UiSkin.Gold, true, UiSkin.BandFaint, UiSkin.Gold);
        Sfx.Play2D("hud.star.land", .9f);
    }

    // What ShowStep last drew, as numbers: the chip's words are made again only when one of them changes (a string or two made
    // every frame the HUD is up was garbage for the collector, a few kilobytes a second for nothing).
    string stepKey = "";
    Quest stepMain;
    QuestStep stepShown;
    int stepCount = int.MinValue, stepDone = int.MinValue;
    bool stepOnCart;
    // 29 Nov 2026 (the header): the step was drawn as a star whose bar is full; how its row was lit (1 up, -1 down, 0 not);
    // until when the row is lit and which way the count went; and the rung whose "Star at closing" has had its jump and tick.
    bool stepFull;
    int stepHeld;
    float heldUntil = -10f;
    bool heldUp;
    string fullSaidFor = "";

    // A star's rung whose bar the day's reviews have filled. Only a rung has a `done` rule of its own (Quests.Rung): it lands
    // with its star at closing (ReputationLedger.Settle), while its count follows the day's reviews as they come. (A step done
    // by hand, the deposit or the lease, has none: a full count there is not a star and says nothing about closing.)
    static bool StarWaits(QuestStep step, int count) => step != null && step.done != null && step.target > 1 && count >= step.target;

    void ShowStep(Quest main, float now)
    {
        if (main == null) return;
        QuestStep step = Quests.Next(main);
        int countNow = step != null ? Quests.Count(step) : -1, doneNow = Quests.StepsDone(main);
        bool onCart = Spine.OnCart;
        bool fullNow = StarWaits(step, countNow);
        // The chip still shows what this drew last (no checkpoint or new quest has drawn over it), for the same step.
        bool same = stepKey.Length > 0 && ReferenceEquals(shownKey, stepKey) && main == stepMain && step == stepShown;
        // 29 Nov 2026: the count moved under his eyes, bar to bar (the same step, the chip up): one jump, and the row lit for
        // half a second. Not when the bar fills (that has its own turn, below) nor when a full bar goes back under (no ceremony).
        if (same && step != null && stepCount >= 0 && countNow != stepCount && !fullNow && !stepFull && step.target > 1 && ChipShowing)
        {
            punchAt = now;
            heldUntil = now + CountHoldSeconds;
            heldUp = countNow > stepCount;
            CountJumps++;
        }
        if (step != stepShown || main != stepMain) heldUntil = -10f;   // a lit row is one step's own
        int heldNow = !fullNow && now < heldUntil ? (heldUp ? 1 : -1) : 0;
        if (same && countNow == stepCount && doneNow == stepDone && onCart == stepOnCart && heldNow == stepHeld) return;
        stepMain = main; stepShown = step; stepCount = countNow; stepDone = doneNow; stepOnCart = onCart;
        stepFull = fullNow; stepHeld = heldNow;
        DrawStep(main, step, fullNow, heldNow);
        stepKey = shownKey;
        // 29 Nov 2026: the bar has just filled (or the chip has come back up to find it full): its one jump and the Now line's
        // soft tick (DayOneGuideUI.ChangeCue, as the refill's card plays it), once for this rung until its bar is under again.
        if (!fullNow) fullSaidFor = "";
        else if (fullSaidFor != step.id)
        {
            fullSaidFor = step.id;
            punchAt = now;
            StarWaitsSaid++;
            Sfx.Play2D(DayOneGuideUI.ChangeCue, .7f);
        }
    }

    void DrawStep(Quest main, QuestStep step, bool full, int held)
    {
        if (step == null)
        {
            // Every step is in: the quest's name and its prize until the chapter moves on. (On the cart the keys come with the
            // evening's phone, and the deposit can land mid-morning: the line under the name says what is left, the morning.)
            Draw("all:" + main.id, main.icon, main.title, Spine.OnCart ? CartChapter.FinishWords : main.prize, "", -1f, UiSkin.BandText, true, UiSkin.BandFaint, UiSkin.Gold);
            return;
        }
        if (full)
        {
            // 29 Nov 2026: the star's name in gold over "Star at closing", in place of the bar and the count. No tick: not landed.
            Draw("full:" + step.id, step.icon, step.words, StarAtClosingWords, "", -1f, UiSkin.Gold, false, UiSkin.Gold, UiSkin.Gold);
            return;
        }
        string counted = Quests.CountWords(step);
        if (counted.Length > 0)
        {
            // 29 Nov 2026: lit for half a second after the count moved: gold up, the sign's plum-pink down (the key says which,
            // so the row is drawn again when the half second is over).
            Color lit = held > 0 ? UiSkin.Gold : held < 0 ? HudMoney.PlumPink : UiSkin.BandText;
            Draw("step:" + step.id + ":" + counted + (held > 0 ? ":up" : held < 0 ? ":down" : ""), step.icon, step.words, "", counted, Quests.Share(step),
                lit, false, UiSkin.BandFaint, held < 0 ? HudMoney.PlumPink : UiSkin.Gold);
        }
        else
        {
            string steps = Quests.StepsDone(main) + " / " + main.steps.Length;
            Draw("step:" + step.id + ":" + steps, step.icon, step.words, main.title, steps, -1f, UiSkin.BandText, false, UiSkin.BandFaint, UiSkin.Gold);
        }
    }

    // One drawing of the chip: its picture, its words, the line under them (a name, or nothing under a bar), the count at the
    // right, the bar's share (under 0: no bar), and the gold tick on the picture's corner. Written only when something changed.
    // 29 Nov 2026: the line under the words and the count have their own inks (a star's "Star at closing" in gold; a count that
    // went down in the sign's plum-pink for its half second).
    void Draw(string key, string picture, string line, string underLine, string counted, float share, Color ink, bool ticked, Color underInk, Color countInk)
    {
        if (key == shownKey) return;
        shownKey = key;
        Sprite drawn = NoteIcons.SpriteOf(picture);
        icon.sprite = drawn;
        icon.enabled = drawn != null;
        paper.enabled = drawn != null;
        tickDisc.gameObject.SetActive(ticked);
        // With no picture the tick stands where the picture would (the words begin after it).
        tickDisc.rectTransform.anchoredPosition = drawn != null ? new Vector2(TickLeft, TickTop) : new Vector2(20f, -22f);
        float left = drawn != null ? WordsLeft : ticked ? 52f : 22f;
        words.rectTransform.anchoredPosition = new Vector2(left, -6f);
        words.rectTransform.sizeDelta = new Vector2(ChipWidth - left - 8f, 30f);
        words.text = line;
        words.color = ink;
        count.gameObject.SetActive(counted.Length > 0);
        count.text = counted;
        count.color = countInk;
        // The count keeps its own width at the right; the bar, or the quest's name, has what is left of the row, so a long
        // count ("$140 / $150") never has the bar's gold run under it.
        float countWidth = counted.Length > 0 ? Mathf.Ceil(count.GetPreferredValues(counted, 4000f, 0f).x) : 0f;
        float room = ChipWidth - left - (counted.Length > 0 ? CountRight + countWidth + BarGap : 8f);
        bool barOn = share >= 0f;
        bar.gameObject.SetActive(barOn);
        if (barOn)
        {
            bar.anchoredPosition = new Vector2(left, -46f);
            bar.sizeDelta = new Vector2(Mathf.Max(24f, room), BarHeight);
            fill.sizeDelta = new Vector2(Mathf.Round(bar.sizeDelta.x * Mathf.Clamp01(share)), BarHeight);
        }
        under.gameObject.SetActive(!barOn && underLine.Length > 0);
        under.rectTransform.anchoredPosition = new Vector2(left, -36f);
        under.rectTransform.sizeDelta = new Vector2(Mathf.Max(24f, room), 26f);
        under.text = underLine;
        under.color = underInk;
    }

    void ShowCard(Quest quest, float now)
    {
        Sprite drawn = NoteIcons.SpriteOf(quest.icon);
        cardIcon.sprite = drawn;
        cardIcon.enabled = drawn != null;
        cardPaper.enabled = drawn != null;
        cardTitle.text = "Quest done";
        cardLine.text = quest.prize.Length > 0 ? quest.title + " · " + quest.prize : quest.title;
        card.gameObject.SetActive(true);
        cardGroup.alpha = 0f;
        cardUntil = now + CardSeconds;
        Sfx.Play2D("intro.sting", .8f);
    }
}
