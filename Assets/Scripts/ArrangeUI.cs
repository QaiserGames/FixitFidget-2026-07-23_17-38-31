using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// ---------------------------------------------------------------------------
// ARRANGE THE CAFÉ: THE SCREEN (24 Oct 2026; furniture-spec.md §1.2, §1.3; his answers of 24 Oct)
//
// What Arrange mode (ArrangeMode) shows over the café at closing, built in code while playing and never saved, in the one UI
// skin (UiSkin) and moved on real time (UiTween: the world holds still at closing, time scale 0):
//   * THE STRIP of cards along the bottom: every kind the Shop sells (FurnitureCatalogue's order), its name, its seats and its
//     price. The chosen card lifts and wears an amber ring; a price the till can't meet turns red; a kind not on sale yet is
//     dimmed with a gold "Day 2" pill, so the player sees what's coming (§2.2);
//   * THE NOW CARD at the top left, in the Now line's look (DayOneGuideUI: the dark band, the amber edge, the title in gold):
//     "DAY 1 · YOUR CAFÉ" over "Place your first table", then "Customers can sit there tomorrow." (§1.2);
//   * THE TILL at the top right: the money (it counts down as a piece is paid for) and the seats ("+2" pops beside them);
//     26 Oct 2026 (HUD 3; his answer h5, "one till everywhere"): the money is the HUD's own jar on its board (HudMoney), the
//     same object as the day's takings top right: a purchase plays its spend (the board dips, the bill leaves the jar for the
//     piece, the figure counts down in plum, the receipt prints "-$80"); a piece sold back plays its earning from the piece
//     (no tip). The seats keep their line under it, on the dark band.
//   * THE CONTROLS STRIP at the foot: only what works now, three or four buttons as icons (ControlHints: never a button's
//     name in words), a ghost that doesn't fit greying Place;
//   * THE PLATE over the ghost or the piece pointed at: the reason first when it doesn't fit, then name · seats · price, bold
//     26 px on the dark band; pointing at a placed piece, "Hold to sell it back: +$40" with the ring that fills in 0.6 s;
//   * a puff of dust where a piece goes down or is sold.
// Text: 24 px and up (20 for a secondary line: a card's seats, the Now card's title, the Day pill), bold or semibold; over
// the world always on a plate. Inks: #4F4943 on the white cards (8.9:1), #8C4F0A on the gold pill (5.6:1), white on the
// green and red price pills (5.1:1 and 4.6:1, bold 24 px).
//
// 26 Oct 2026 (Days and first table). DAY 1'S FIRST TABLE IS FREE (FurnitureRules.PriceToday, the one price function): its card
// shows what it would have cost struck through over its pill ("<s>$80</s>") and the pill, widened, reads "Free today"; the
// card's seats move up beside the struck price so nothing overlaps. Every other card is priced by the same function.
// THE WORDS (the 26 Oct gather, text-2026-10-26_112735, ArrangeUI's rows): a card not on sale yet was dimmed whole (alpha .62),
// which took its words to 2.5-2.7:1 ("2 seats", "Day 2", the names at 4.0); now only its card goes a muted cream and its
// picture fades, and every word keeps its full ink (#4F4943 on the muted card 7.4:1; #8C4F0A on the gold pill 5.6:1). The
// seats and "Looks only" are bold (22 px, a secondary label), the Day pill 24 px bold, the price pills 26 px bold. The
// "+2" that pops by the seats stood over the world in the brand's green (2.1:1): it pops on its own dark plate now, in a
// light green (or a light red for a seat lost), over 7:1.
//
// 26 Oct 2026 (Icons 2; his note: "i wanted icons for the furniture you can also purchase too"). Each card wears its kind's
// picture (NoteIcons.Furniture, by the asset name; the icon sheet's furn_*, cut as a sprite by NoteIcons.SpriteOf) at the
// top left, 60 px, with the name under it and the seats and the price where they were: the card is taller for it (CardTallH).
// The pictures are drawn to tell the pieces apart at that size (the round bistro on its pedestal, the square table on legs,
// the plant, the bay's green booth, the window counter's pane and stools, the lounge's sofa, the communal table's row of
// chairs). Without the sheet (or a kind the sheet doesn't know) the cards are as they were: words, 120 px.
//
// 1 Nov 2026 (his playtest, N108 at 26:05): "It says $641, your cafe, and then it has 12 seats right over it. Like, that needs to
// change. This needs to be able to look normal." Two overlaps: the seats band held "YOUR CAFÉ" (110 px box) and the count
// (120 px box from x 110) side by side, both wider than their boxes, so "12 seats" was printed over "CAFÉ"; and the plate over
// the ghost was only kept on screen, so a ghost under the till put "Bistro table · 2 seats · $80" over the money (F1525, F1527).
// The receipt the jar prints on a purchase ("-$80") also dropped onto that band (F1594). Now:
//   * the seats stand alone on their band (the Now card's title already says YOUR CAFÉ), the band as tall as the money's
//     board and BESIDE it on the same row, widening to the count, so the receipt drops into empty space under the board;
//   * the "+2" pops under the seats;
//   * the plate keeps out of the till (the board, the seats and the receipt's whole drop) and the Now card: it moves sideways
//     into the free middle of the top, or under them where there's no room beside (KeepClear);
//   * ScreenPieces gives the labs every piece's rectangle on screen (FurnitureCheck: no two overlap).
//
// 7 Nov 2026 (Round 4 F; his l4 a of 6 Nov: "The catalog should look more like a planner or like a notebook so that you as the
// player can just go through this planner… we just give the players 6 or 7 items to pick and choose. I would prefer more
// options"; N160, "What's a banquette bay?"):
//   * THE PLANNER STRIP: eleven cards (the seven, and four looks-only pieces) are wider than the screen, so the strip is a
//     window the cards slide through as the choice moves (L1 R1 flip it like a planner's pages; the chosen card slides to the
//     middle when it can), with a small arrow at a side while more cards wait beyond it;
//   * PICTURE CARDS WITH PLAIN NAMES: the names are the kinds' own (FurnitureDefinition.displayName: "Wall booth", not
//     "Banquette bay"); a kind the icon sheet doesn't draw yet shows its own picture (FurnitureDefinition.picture: the décor
//     pieces, drawn in the sheet's style by Tools/Furniture/draw_furniture_cards.py) so every card has one;
//   * a card's seats line ("Looks only") no longer runs under its price: when it doesn't fit beside the pill it goes up a row;
//   * THE PLATE'S FIRST LINE is red when the piece can't go there, amber when it can with a warning (D2 A: "Tight for Ace");
//   * MONEY IN THE WAY: when the till is the thing in the way ("You need $40 more"), the money's board flashes red.
// ---------------------------------------------------------------------------
[DisallowMultipleComponent]
public sealed class ArrangeUI : MonoBehaviour
{
    /// <summary>Over the recap phone (60, hidden while arranging), under the juice (75) and the night's card (90).</summary>
    public const int SortingOrder = 64;

    const float CardW = 204f, CardH = 120f, CardGap = 14f, StripBottom = 100f, Lift = 14f;
    const float CardTallH = 180f, IconSize = 60f;   // 26 Oct 2026 (Icons 2): a card with its kind's picture over the name
    float cardH = CardH;                            // the cards' height as built: CardTallH with the pictures
    const float ControlsBottom = 26f, ControlsH = 58f;
    const float NowWidth = 560f;
    // 1 Nov 2026 (N108): the till's row: the money's board where it was (7 px in from the till's right, 12 down), the seats' band
    // beside it to the left (12 px apart, the board's height, at least 132 px wide, 18 px each side of the count), and under the
    // board room for the receipt's whole drop (two lines, its pad and torn foot, and the 26 px it slides as it tears).
    const float BoardInset = 7f, BoardTop = 12f, SeatsGap = 12f, SeatsLeast = 132f, SeatsPad = 18f, PopW = 90f, PopH = 38f, PopGap = 8f;
    const float ReceiptRoom = 2f * HudMoney.ReceiptLine + HudMoney.ReceiptPad + 10f + 26f + 8f;
    const float TillHeight = BoardTop + HudMoney.BoardH + ReceiptRoom;
    const float KeepOut = 12f;   // the plate's least gap from the till and the Now card
    const float PlateMost = 620f, PlatePad = 16f, RingSize = 40f;
    const float NameSize = 24f, SmallSize = 22f,   /* 26 Oct 2026 (his Mac): 22, the house floor */ PriceSize = 24f, MoneySize = 34f, SeatsSize = 28f, ControlsSize = 24f, PlateSize = 26f, SellSize = 24f;
    const float NowSize = 26f, NowTitleSize = 20f, NowPadLeft = 26f, NowPadRight = 18f, NowPad = 12f;
    const float CountSeconds = .55f, PopSeconds = .9f, PuffSeconds = .55f, LiftSeconds = .22f, FadeSeconds = .18f;

    static readonly Color CardInk = new Color32(0x4F, 0x49, 0x43, 255);
    static readonly Color DayInk = new Color32(0x8C, 0x4F, 0x0A, 255);
    static readonly Color PuffColour = new Color(.93f, .89f, .82f, .62f);
    // 26 Oct 2026 (Days and first table): a card not on sale yet (its words keep their ink), and the seats pop's inks on its plate.
    static readonly Color CardMuted = new Color32(0xE6, 0xE0, 0xD7, 255);
    static readonly Color PopGain = new Color32(0x8F, 0xE0, 0xB0, 255);
    static readonly Color PopLoss = new Color32(0xF4, 0xA4, 0x97, 255);
    const float PillW = 84f, FreePillW = 140f, PillH = 36f, CardPriceSize = 26f, DayPillSize = 24f, WasSize = 22f;
    // 7 Nov 2026 (l4 a): the strip's window (at most this wide: the Now card and the till keep the top, the plate the middle),
    // its room for the chosen card's ring, and the slide.
    const float StripMost = 1560f, StripPadX = 10f, StripPadY = 8f, SlideSeconds = .28f, EdgeW = 34f, EdgeH = 64f;
    const float FlashHz = 2.5f;

    Canvas canvas;
    RectTransform root;
    CanvasGroup group;
    RectTransform nowCard;
    TextMeshProUGUI nowText;
    RectTransform till;
    TextMeshProUGUI tillSeats, popSeats;
    RectTransform seatsBand;  // 1 Nov 2026 (N108): the seats on their own band, beside the money's board
    RectTransform receiptRect;   // the jar's receipt (HudMoney builds it under its board): where it prints, for the keep-out
    CanvasGroup popGroup;
    RectTransform popPlate;   // 26 Oct 2026 (Days and first table): the "+2" on its own plate
    HudMoney jar;                      // 26 Oct 2026 (HUD 3): the money object, the HUD's own
    RectTransform flights;
    Vector2 lastPuff;                  // where the last puff was (screen pixels): where a bill leaves for, or comes from
    float lastPuffAt = -10f;
    RectTransform strip;
    RectTransform row;                 // 7 Nov 2026: the cards' row, sliding inside the strip's window
    RectTransform edgeLeft, edgeRight; // 7 Nov 2026: "more this way"
    float rowTo = float.NaN;
    Image moneyFlash;                  // 7 Nov 2026: red behind the money's board when it's the thing in the way
    bool flashingMoney;
    float flashFrom;
    RectTransform controls;
    TextMeshProUGUI controlsText;
    RectTransform plate;
    TextMeshProUGUI plateText;
    Image holdRing;
    readonly List<Card> cards = new List<Card>();
    readonly List<Image> puffs = new List<Image>();
    readonly List<float> puffEnds = new List<float>();
    readonly UiTween.Set motions = new UiTween.Set(64);
    static Sprite ringSprite;

    int moneyTo = int.MinValue, seatsShown = -1;
    bool built;

    sealed class Card
    {
        public FurnitureDefinition kind;
        public RectTransform rect, ring;
        public Image back, pill;
        public TextMeshProUGUI name, seats, price;
        public TextMeshProUGUI was;      // 26 Oct 2026 (Days and first table): the struck price over a free table's pill
        public RectTransform pillRect;
        public Image picture;            // 26 Oct 2026: faded on a card not on sale yet (its words keep their ink)
        public bool free;
        public CanvasGroup group;
        public bool chosen;
        public string icon = "";   // 26 Oct 2026 (Icons 2): the picture it wears (a NoteIcons furn_* name), or ""
    }

    // ------------------------------------------------------------------ what's on screen (the labs read these)

    public bool Showing => root != null && root.gameObject.activeSelf;
    public string NowTitle { get; private set; } = "";
    public string NowLine { get; private set; } = "";
    public string ControlsLine => controlsText != null ? controlsText.text : "";
    public bool PlateShowing => plate != null && plate.gameObject.activeSelf;
    public string PlateLine => PlateShowing ? plateText.text : "";
    public float HoldShown => holdRing != null && holdRing.gameObject.activeInHierarchy ? holdRing.fillAmount : 0f;
    public int MoneyShown => jar != null ? jar.Shown : 0;
    /// <summary>26 Oct 2026 (HUD 3): the money object (the jar, the figure, the receipt, the flights), for the labs.</summary>
    public HudMoney Jar => jar;
    public int SeatsShown => seatsShown;
    public RectTransform Strip => strip;

    /// <summary>The strip, card by card: "Bistro table $80 chosen; Square table $90; Window counter Day 2"... (labs, reports).</summary>
    public string CardsLine
    {
        get
        {
            var b = new StringBuilder();
            foreach (Card c in cards)
            {
                if (c.kind == null) continue;
                if (b.Length > 0) b.Append("; ");
                b.Append(c.kind.displayName).Append(' ');
                if (c.free && c.was != null) b.Append(Plain(c.was.text)).Append(' ');   // 26 Oct 2026: "Bistro table $80 Free today"
                b.Append(Plain(c.price.text));
                if (c.chosen) b.Append(" chosen");
            }
            return b.ToString();
        }
    }

    /// <summary>26 Oct 2026 (Icons 2): the strip's pictures, card by card: "Bistro table furn_bistro; Plant furn_plant; ..." ("(none)" for a card without).</summary>
    public string IconsLine
    {
        get
        {
            var b = new StringBuilder();
            foreach (Card c in cards)
            {
                if (c.kind == null) continue;
                if (b.Length > 0) b.Append("; ");
                b.Append(c.kind.displayName).Append(' ').Append(c.icon.Length > 0 ? c.icon : "(none)");   // "own:<sprite>" for a kind's own picture
            }
            return b.ToString();
        }
    }

    /// <summary>26 Oct 2026 (Icons 2): the cards' height as built (CardTallH with their pictures, else CardH).</summary>
    public float CardHeight => cardH;

    /// <summary>7 Nov 2026 (labs): the cards wholly inside the strip's window now, and how many there are.</summary>
    public int CardsInView
    {
        get
        {
            int n = 0;
            foreach (Card c in cards) if (c.rect != null && InView(c.rect)) n++;
            return n;
        }
    }
    public int CardCount => cards.Count;
    /// <summary>7 Nov 2026 (labs): the chosen card is wholly inside the strip's window.</summary>
    public bool ChosenInView
    {
        get
        {
            foreach (Card c in cards) if (c.chosen) return c.rect != null && InView(c.rect);
            return false;
        }
    }
    /// <summary>7 Nov 2026 (labs): the money's board is flashing (the till is what's in the way).</summary>
    public bool MoneyFlashing => flashingMoney;
    /// <summary>7 Nov 2026 (labs): the chevrons showing (more cards beyond the left, the right).</summary>
    public bool MoreLeft => edgeLeft != null && edgeLeft.gameObject.activeSelf;
    public bool MoreRight => edgeRight != null && edgeRight.gameObject.activeSelf;
    /// <summary>7 Nov 2026 (labs): a card's seats line and price pill don't overlap, on every card.</summary>
    public bool SeatsClearOfPrices
    {
        get
        {
            foreach (Card c in cards)
                if (c.seats != null && c.pillRect != null && Overlaps(ScreenRect(c.seats.rectTransform, true), ScreenRect(c.pillRect))) return false;
            return true;
        }
    }

    static string Plain(string rich) => System.Text.RegularExpressions.Regex.Replace(rich ?? "", "<.*?>", "");

    // ------------------------------------------------------------------ made, shown, put away

    public static ArrangeUI Create()
    {
        var go = new GameObject("Arrange the café (screen, runtime)");
        var ui = go.AddComponent<ArrangeUI>();
        ui.Build();
        return ui;
    }

    void Build()
    {
        if (built) return;
        built = true;
        canvas = UiSkin.ScreenCanvas("Arrange canvas", transform, SortingOrder);
        root = (RectTransform)canvas.transform;
        group = canvas.gameObject.AddComponent<CanvasGroup>();
        group.interactable = false;
        group.blocksRaycasts = false;

        // The Now card, in the Now line's look.
        nowCard = Box("Now card", root, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(UiSkin.Margin, -UiSkin.Margin), new Vector2(NowWidth, 96f));
        UiSkin.Paint(nowCard, UiSkin.Band, UiSkin.Radius);
        var shadow = nowCard.gameObject.AddComponent<Shadow>();
        shadow.effectColor = new Color(0f, 0f, 0f, .35f);
        shadow.effectDistance = new Vector2(0f, -3f);
        RectTransform edge = Box("Edge", nowCard, new Vector2(0f, 0f), new Vector2(0f, 1f), Vector2.zero, Vector2.zero);
        edge.pivot = new Vector2(0f, .5f);
        edge.offsetMin = new Vector2(8f, 9f);
        edge.offsetMax = new Vector2(13f, -9f);
        UiSkin.Paint(edge, UiSkin.Gold, 3f);
        nowText = UiSkin.Text("Now", nowCard, NowSize, UiSkin.BandText, TextAlignmentOptions.MidlineLeft, FontStyles.Bold, true);
        Stretch(nowText.rectTransform, new Vector2(NowPadLeft, NowPad), new Vector2(-NowPadRight, -NowPad));

        // The till: 26 Oct 2026 (HUD 3): the HUD's jar on its board (HudMoney). 1 Nov 2026 (N108, "12 seats right over it"): the
        // seats on their own dark band beside the board, the same height, the count alone (the Now card says YOUR CAFÉ); under
        // the board only the receipt's room (see the header). The till is the whole row and that room: the plate keeps out of it.
        till = Box("Till", root, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-UiSkin.Margin, -UiSkin.Margin), new Vector2(TillWidthFor(SeatsLeast), TillHeight));
        flights = Box("Flights", root, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        flights.offsetMin = flights.offsetMax = Vector2.zero;
        // 7 Nov 2026: behind the board, a red rim that flashes when the money is what's in the way.
        RectTransform flash = Box("Money in the way", till, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-BoardInset + 7f, -BoardTop + 7f),
                                  new Vector2(HudMoney.BoardW + 14f, HudMoney.BoardH + 14f));
        moneyFlash = UiSkin.Paint(flash, UiSkin.Red, UiSkin.Radius + 6f);
        moneyFlash.raycastTarget = false;
        moneyFlash.gameObject.SetActive(false);
        jar = new HudMoney();
        jar.Build("The jar and the figure", till, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-BoardInset, -BoardTop), flights);
        receiptRect = jar.Root != null ? jar.Root.Find("Receipt") as RectTransform : null;
        seatsBand = Box("Seats band", till, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-(BoardInset + HudMoney.BoardW + SeatsGap), -BoardTop), new Vector2(SeatsLeast, HudMoney.BoardH));
        UiSkin.Paint(seatsBand, UiSkin.Band, UiSkin.Radius);
        tillSeats = UiSkin.Text("Seats", seatsBand, SeatsSize, UiSkin.BandText, TextAlignmentOptions.Center, FontStyles.Bold);
        Stretch(tillSeats.rectTransform, new Vector2(SeatsPad, 0f), new Vector2(-SeatsPad, 0f));
        // 26 Oct 2026 (Days and first table): the "+2" pops on its own dark plate (over the world it read 2.1:1); 1 Nov 2026: under
        // the seats, its top middle under the band's (it grows from there as it pops).
        popPlate = Box("Seats pop", till, new Vector2(1f, 1f), new Vector2(1f, 1f), Vector2.zero, new Vector2(PopW, PopH));
        popPlate.pivot = new Vector2(.5f, 1f);
        UiSkin.Paint(popPlate, UiSkin.Band, UiSkin.Radius);
        popSeats = UiSkin.Text("Words", popPlate, SeatsSize, PopGain, TextAlignmentOptions.Center, FontStyles.Bold);
        Stretch(popSeats.rectTransform, Vector2.zero, Vector2.zero);
        popGroup = popPlate.gameObject.AddComponent<CanvasGroup>();
        popGroup.alpha = 0f;
        SizeTheSeats(SeatsLeast);
        flights.SetAsLastSibling();

        // The strip and the controls. 7 Nov 2026 (l4 a): the strip is a window (masked) the cards' row slides through.
        strip = Box("Strip", root, new Vector2(.5f, 0f), new Vector2(.5f, 0f), new Vector2(0f, StripBottom - StripPadY), new Vector2(1600f, CardH + Lift + 2f * StripPadY));
        strip.pivot = new Vector2(.5f, 0f);
        strip.gameObject.AddComponent<RectMask2D>();
        row = Box("Cards", strip, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(StripPadX, StripPadY), new Vector2(1600f, CardH + Lift));
        row.pivot = new Vector2(0f, 0f);
        edgeLeft = Edge("More this way (left)", true);
        edgeRight = Edge("More this way (right)", false);
        controls = Box("Controls", root, new Vector2(.5f, 0f), new Vector2(.5f, 0f), new Vector2(0f, ControlsBottom), new Vector2(600f, ControlsH));
        controls.pivot = new Vector2(.5f, 0f);
        UiSkin.Paint(controls, UiSkin.Band, ControlsH * .5f);
        controlsText = UiSkin.Text("Words", controls, ControlsSize, UiSkin.BandText, TextAlignmentOptions.Center, FontStyles.Bold);
        Stretch(controlsText.rectTransform, new Vector2(24f, 0f), new Vector2(-24f, 0f));

        // The plate over the ghost.
        plate = Box("Plate", root, new Vector2(.5f, .5f), new Vector2(.5f, .5f), Vector2.zero, new Vector2(400f, 60f));
        plate.pivot = new Vector2(.5f, 0f);
        UiSkin.Paint(plate, UiSkin.Band, UiSkin.Radius);
        plateText = UiSkin.Text("Words", plate, PlateSize, UiSkin.BandText, TextAlignmentOptions.MidlineLeft, FontStyles.Bold, true);
        holdRing = new GameObject("Hold ring", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        RectTransform ringRect = holdRing.rectTransform;
        ringRect.SetParent(plate, false);
        ringRect.anchorMin = ringRect.anchorMax = new Vector2(1f, 0f);
        ringRect.pivot = new Vector2(1f, 0f);
        ringRect.sizeDelta = new Vector2(RingSize, RingSize);
        ringRect.anchoredPosition = new Vector2(-PlatePad, PlatePad - 4f);
        holdRing.sprite = Ring;
        holdRing.type = Image.Type.Filled;
        holdRing.fillMethod = Image.FillMethod.Radial360;
        holdRing.fillOrigin = (int)Image.Origin360.Top;
        holdRing.fillClockwise = true;
        holdRing.color = UiSkin.Gold;
        holdRing.raycastTarget = false;
        plate.gameObject.SetActive(false);

        canvas.gameObject.SetActive(false);
    }

    /// <summary>Up, fading in (the strip rises).</summary>
    public void Open()
    {
        Build();
        canvas.gameObject.SetActive(true);
        float now = Time.unscaledTime;
        motions.Alpha(group, 0f, 1f, now, FadeSeconds, UiTween.Ease.OutCubic);
        motions.MoveY(strip, StripBottom - 60f, StripBottom, now, .32f, UiTween.Ease.OutQuint);
        seatsShown = -1;
        moneyTo = int.MinValue;
    }

    /// <summary>Gone at once (the phone comes back up over it).</summary>
    public void Close()
    {
        motions.Finish();
        if (canvas != null) canvas.gameObject.SetActive(false);
        HidePlate();
    }

    // ------------------------------------------------------------------ the strip

    /// <summary>The cards, chosen and priced against the till (built once for the kinds; the rest is restyled).</summary>
    public void Cards(IReadOnlyList<FurnitureDefinition> kinds, FurnitureDefinition chosen, int money, CafeLayout layout)
    {
        if (kinds == null) return;
        bool same = cards.Count == kinds.Count;
        for (int i = 0; same && i < kinds.Count; i++) same = cards[i].kind == kinds[i];
        if (!same) BuildCards(kinds);
        float now = Time.unscaledTime;
        for (int i = 0; i < cards.Count; i++)
        {
            Card c = cards[i];
            FurnitureDefinition k = c.kind;
            if (k == null) continue;
            bool forSale = layout != null && layout.ForSale(k);
            // 26 Oct 2026 (Days and first table): today's price (Day 1's first table is free), and no whole-card dimming.
            int price = FurnitureRules.PriceToday(k);
            bool free = forSale && FurnitureRules.FreeToday(k);
            bool afford = money >= price;
            c.group.alpha = 1f;
            if (c.back != null) c.back.color = forSale ? UiSkin.Card : CardMuted;
            if (c.picture != null) c.picture.color = new Color(1f, 1f, 1f, forSale ? 1f : .5f);
            if (forSale)
            {
                c.pill.color = afford ? UiSkin.Brand : UiSkin.Red;
                c.price.color = Color.white;
                c.price.fontSize = CardPriceSize;
                c.price.text = free ? FurnitureRules.FreeWords : "$" + price;
            }
            else
            {
                c.pill.color = UiSkin.GoldSoft;
                c.price.color = DayInk;
                c.price.fontSize = DayPillSize;
                c.price.text = "Day " + Mathf.Max(1, k.forSaleFromDay);
            }
            if (free != c.free) FreeLayout(c, free);
            bool isChosen = k == chosen;
            if (isChosen != c.chosen)
            {
                c.chosen = isChosen;
                c.ring.gameObject.SetActive(isChosen);
                float y = c.rect.anchoredPosition.y;
                motions.MoveY(c.rect, y, isChosen ? Lift : 0f, now, LiftSeconds, isChosen ? UiTween.Ease.OutBack : UiTween.Ease.OutCubic);
            }
        }
        Slide(chosen, now);
    }

    // 7 Nov 2026 (l4 a): the row slides so the chosen card is in the window (to the middle when it can); with nothing chosen
    // it stays. The chevrons say when cards wait beyond a side.
    void Slide(FurnitureDefinition chosen, float now)
    {
        if (row == null || strip == null) return;
        float window = strip.sizeDelta.x - 2f * StripPadX, total = row.sizeDelta.x;
        float least = Mathf.Min(0f, window - total);   // the row's x runs from least (its end in view) to 0 (its start in view)
        float to = float.IsNaN(rowTo) ? 0f : rowTo;
        int at = -1;
        for (int i = 0; i < cards.Count; i++) if (cards[i].kind == chosen && chosen != null) { at = i; break; }
        if (at >= 0)
        {
            float middle = at * (CardW + CardGap) + CardW * .5f;
            to = Mathf.Clamp(window * .5f - middle, least, 0f);
        }
        to = Mathf.Clamp(to, least, 0f);
        if (float.IsNaN(rowTo) || Mathf.Abs(to - rowTo) > .5f)
        {
            float from = row.anchoredPosition.x - StripPadX;
            if (float.IsNaN(rowTo)) from = to;
            rowTo = to;
            motions.MoveX(row, StripPadX + from, StripPadX + to, now, SlideSeconds, UiTween.Ease.OutCubic);
        }
        if (edgeLeft != null) edgeLeft.gameObject.SetActive(rowTo < -1f);
        if (edgeRight != null) edgeRight.gameObject.SetActive(rowTo > least + 1f);
    }

    // A small dark tab with a chevron at one side of the strip's window: more cards wait that way.
    RectTransform Edge(string name, bool left)
    {
        RectTransform e = Box(name, strip, new Vector2(left ? 0f : 1f, .5f), new Vector2(left ? 0f : 1f, .5f), Vector2.zero, new Vector2(EdgeW, EdgeH));
        e.pivot = new Vector2(left ? 0f : 1f, .5f);
        UiSkin.Paint(e, UiSkin.Band, 10f);
        var chevron = new GameObject("Chevron", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        chevron.rectTransform.SetParent(e, false);
        chevron.rectTransform.anchorMin = chevron.rectTransform.anchorMax = new Vector2(.5f, .5f);
        chevron.rectTransform.sizeDelta = new Vector2(16f, 24f);
        chevron.sprite = Chevron;
        chevron.color = UiSkin.BandText;
        chevron.rectTransform.localScale = new Vector3(left ? -1f : 1f, 1f, 1f);
        chevron.raycastTarget = false;
        e.gameObject.SetActive(false);
        return e;
    }

    bool InView(RectTransform r)
    {
        Rect w = ScreenRect(strip), c = ScreenRect(r);
        return c.xMin >= w.xMin - .5f && c.xMax <= w.xMax + .5f;
    }

    void BuildCards(IReadOnlyList<FurnitureDefinition> kinds)
    {
        foreach (Card c in cards) if (c.rect != null) Destroy(c.rect.gameObject);
        cards.Clear();
        // 26 Oct 2026 (Icons 2): the cards are taller when the sheet has the kinds' pictures (all of them or none, so the
        // strip is one height); a kind the sheet doesn't know keeps its words in the room the picture would have.
        bool pictures = false;
        foreach (FurnitureDefinition k in kinds)
            if (PictureOf(k, out _) != null) { pictures = true; break; }
        cardH = pictures ? CardTallH : CardH;
        float total = kinds.Count * CardW + Mathf.Max(0, kinds.Count - 1) * CardGap;
        // 7 Nov 2026 (l4 a): the window as wide as the row, at most StripMost; the row slides inside it.
        strip.sizeDelta = new Vector2(Mathf.Min(total + 2f * StripPadX, StripMost), cardH + Lift + 2f * StripPadY);
        row.sizeDelta = new Vector2(total, cardH + Lift);
        row.anchoredPosition = new Vector2(StripPadX, StripPadY);
        rowTo = float.NaN;
        foreach (RectTransform e in new[] { edgeLeft, edgeRight })
            if (e != null) e.sizeDelta = new Vector2(EdgeW, Mathf.Min(EdgeH, cardH));
        for (int i = 0; i < kinds.Count; i++)
        {
            FurnitureDefinition k = kinds[i];
            var c = new Card { kind = k };
            c.rect = Box("Card " + (k != null ? k.name : i.ToString()), row, new Vector2(0f, 0f), new Vector2(0f, 0f),
                         new Vector2(i * (CardW + CardGap), 0f), new Vector2(CardW, cardH));
            c.rect.pivot = new Vector2(0f, 0f);
            c.group = c.rect.gameObject.AddComponent<CanvasGroup>();
            c.ring = Box("Chosen ring", c.rect, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            c.ring.offsetMin = new Vector2(-5f, -5f);
            c.ring.offsetMax = new Vector2(5f, 5f);
            UiSkin.Paint(c.ring, UiSkin.Accent, UiSkin.Radius + 5f);
            c.ring.gameObject.SetActive(false);
            RectTransform back = Box("Card", c.rect, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            c.back = UiSkin.Paint(back, UiSkin.Card, UiSkin.Radius);
            // 26 Oct 2026 (Icons 2): the kind's picture at the top left, the name under it.
            float nameTop = 10f;
            if (pictures)
            {
                Sprite sprite = PictureOf(k, out string icon);
                if (sprite != null)
                {
                    RectTransform box = Box("Picture - " + icon, c.rect, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(14f, -10f), new Vector2(IconSize, IconSize));
                    box.pivot = new Vector2(0f, 1f);
                    var image = box.gameObject.AddComponent<Image>();
                    image.sprite = sprite;
                    image.preserveAspect = true;
                    image.raycastTarget = false;
                    c.icon = icon;
                    c.picture = image;   // 26 Oct 2026 (Days and first table)
                }
                nameTop = 10f + IconSize + 6f;
            }
            c.name = UiSkin.Text("Name", c.rect, NameSize, UiSkin.Ink, TextAlignmentOptions.TopLeft, FontStyles.Bold, true);
            Place(c.name.rectTransform, new Vector2(14f, -nameTop), new Vector2(CardW - 28f, 60f));
            c.name.text = k != null ? k.displayName : "";
            // 26 Oct 2026 (Days and first table): bold (the gather read the semibold 20-22 px as thin), 110 px for "Looks only".
            c.seats = UiSkin.Text("Seats", c.rect, SmallSize, CardInk, TextAlignmentOptions.BottomLeft, FontStyles.Bold);
            Place(c.seats.rectTransform, new Vector2(14f, -(cardH - 40f)), new Vector2(110f, 28f));
            c.seats.text = k == null ? "" : k.seats > 0 ? $"{k.seats} seat{(k.seats == 1 ? "" : "s")}" : "Looks only";
            RectTransform pill = Box("Price", c.rect, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-10f, 10f), new Vector2(PillW, PillH));
            pill.pivot = new Vector2(1f, 0f);
            c.pillRect = pill;
            c.pill = UiSkin.Paint(pill, UiSkin.Brand, 18f);
            c.price = UiSkin.Text("Words", pill, CardPriceSize, Color.white, TextAlignmentOptions.Center, FontStyles.Bold);
            Stretch(c.price.rectTransform, Vector2.zero, Vector2.zero);
            // 26 Oct 2026 (Days and first table): what a free table would have cost, struck through, over its pill (hidden till then).
            c.was = UiSkin.Text("Was", c.rect, WasSize, CardInk, TextAlignmentOptions.BottomRight, FontStyles.Bold);
            RectTransform was = c.was.rectTransform;
            was.anchorMin = was.anchorMax = new Vector2(1f, 0f);
            was.pivot = new Vector2(1f, 0f);
            was.anchoredPosition = new Vector2(-14f, 10f + PillH + 6f);
            was.sizeDelta = new Vector2(80f, 28f);
            c.was.text = k != null ? $"<s>${Mathf.Max(0, k.price)}</s>" : "";
            c.was.gameObject.SetActive(false);
            cards.Add(c);
            SeatsRow(c);
        }
    }

    // 26 Oct 2026 (Icons 2) and 7 Nov 2026: the card's picture: the icon sheet's (NoteIcons, by the asset name) first, else the
    // kind's own (the décor pieces until the sheet draws them); null for neither. icon: the sheet's name, or "own:<sprite>".
    static Sprite PictureOf(FurnitureDefinition k, out string icon)
    {
        icon = "";
        if (k == null) return null;
        string sheet = NoteIcons.Furniture(k.name);
        Sprite sprite = NoteIcons.SpriteOf(sheet);
        if (sprite != null) { icon = sheet; return sprite; }
        if (k.picture != null) { icon = "own:" + k.picture.name; return k.picture; }
        return null;
    }

    // 7 Nov 2026: the seats line beside the price pill when it fits there, else up a row (as a free table's does): "Looks only"
    // ran under the plant's "$35" (his 1 Nov frames: "Looks on$35").
    void SeatsRow(Card c)
    {
        if (c.seats == null) return;
        float room = CardW - 14f - (c.free ? FreePillW : PillW) - 10f - 8f;
        float words = c.seats.GetPreferredValues(c.seats.text, 400f, 28f).x;
        bool up = c.free || words > room;
        Place(c.seats.rectTransform, new Vector2(14f, -(cardH - 40f - (up ? PillH + 6f : 0f))), new Vector2(up ? CardW - 28f : room, 28f));
    }

    // 26 Oct 2026 (Days and first table): a free table's card: the pill widens for "Free today", the struck price stands over
    // it on the right, and the seats go up to that row on the left, so nothing overlaps; back as it was once it has a price.
    void FreeLayout(Card c, bool free)
    {
        c.free = free;
        if (c.pillRect != null) c.pillRect.sizeDelta = new Vector2(free ? FreePillW : PillW, PillH);
        if (c.was != null) c.was.gameObject.SetActive(free);
        SeatsRow(c);
    }

    /// <summary>The kind whose card is under a screen point (a click on the strip), or null.</summary>
    public FurnitureDefinition CardAt(Vector2 screen)
    {
        if (!Showing || !Inside(strip, screen)) return null;   // 7 Nov 2026: a card slid out of the window can't be clicked
        foreach (Card c in cards)
            if (c.rect != null && RectTransformUtility.RectangleContainsScreenPoint(c.rect, screen, null)) return c.kind;
        return null;
    }

    /// <summary>Whether a screen point is over the strip, the controls, the till or the Now card (a click there isn't on the floor).</summary>
    public bool OverUI(Vector2 screen)
    {
        if (!Showing) return false;
        return Inside(strip, screen) || Inside(controls, screen) || OverTill(screen) || Inside(nowCard, screen);
    }

    // The till's pieces as they're drawn (1 Nov 2026: the till's own box is the row and the receipt's room, more than shows).
    bool OverTill(Vector2 screen) => jar != null && (Inside(jar.Root, screen) || Inside(jar.JarRect, screen)) || Inside(seatsBand, screen)
        || popGroup != null && popGroup.alpha > .05f && Inside(popPlate, screen)
        || jar != null && jar.ReceiptShowing && Inside(receiptRect, screen);

    static bool Inside(RectTransform r, Vector2 screen) => r != null && r.gameObject.activeInHierarchy && RectTransformUtility.RectangleContainsScreenPoint(r, screen, null);

    // ------------------------------------------------------------------ the till, the Now card, the controls

    /// <summary>The till's money (the jar: it counts down to a new figure, up for a sale) and the seats ("+2" pops on a change).</summary>
    public void Till(int money, int seats)
    {
        float now = Time.unscaledTime;
        if (moneyTo == int.MinValue) { moneyTo = money; jar.Show(money); }
        else if (money != moneyTo)
        {
            // 26 Oct 2026 (HUD 3): spending leaves the jar for the piece just put down (the last puff); a sale comes from it.
            Vector2? at = now - lastPuffAt < .6f ? lastPuff : (Vector2?)null;
            if (money < moneyTo) jar.Spend(money, moneyTo - money, at, now);
            else jar.Pay(money, money - moneyTo, 0, at, now - .18f, now);
            moneyTo = money;
        }
        if (seatsShown < 0) { seatsShown = seats; WriteSeats(); }
        else if (seats != seatsShown)
        {
            Pop(popSeats, (seats > seatsShown ? "+" : "") + (seats - seatsShown), seats > seatsShown ? PopGain : PopLoss);
            seatsShown = seats;
            WriteSeats();
        }
    }

    void Pop(TextMeshProUGUI text, string words, Color colour)
    {
        float now = Time.unscaledTime;
        text.text = words;
        text.color = colour;
        // Held for a moment, then gone: the alpha's motion shows its start (1) until it begins. 26 Oct 2026: the plate goes with it.
        RectTransform holder = text == popSeats && popPlate != null ? popPlate : text.rectTransform;
        motions.Alpha(holder.GetComponent<CanvasGroup>(), 1f, 0f, now + .35f, PopSeconds - .35f, UiTween.Ease.InQuad);
        motions.Scale(holder, 1.25f, 1f, now, .3f, UiTween.Ease.OutBack);
    }

    void WriteSeats()
    {
        if (tillSeats == null) return;
        tillSeats.text = $"{seatsShown} seat{(seatsShown == 1 ? "" : "s")}";
        // 1 Nov 2026 (N108): the band widens to the count (leftward: its right edge stays by the board), never narrower than its least.
        float words = tillSeats.GetPreferredValues(tillSeats.text, 800f, HudMoney.BoardH).x;
        SizeTheSeats(Mathf.Max(SeatsLeast, Mathf.Ceil(words) + 2f * SeatsPad));
    }

    // The seats' band this wide, the till round the whole row, and the "+2" under the band's middle.
    void SizeTheSeats(float width)
    {
        if (seatsBand == null) return;
        seatsBand.sizeDelta = new Vector2(width, HudMoney.BoardH);
        if (till != null) till.sizeDelta = new Vector2(TillWidthFor(width), TillHeight);
        if (popPlate != null)
            popPlate.anchoredPosition = new Vector2(-(BoardInset + HudMoney.BoardW + SeatsGap + width * .5f), -(BoardTop + HudMoney.BoardH + PopGap));
    }

    static float TillWidthFor(float seatsWidth) => BoardInset + HudMoney.BoardW + SeatsGap + seatsWidth + BoardInset;

    /// <summary>The Now card: the title in gold over the line (DayOneGuideUI's look); one pulse when it changes.</summary>
    public void Now(string title, string line)
    {
        title ??= "";
        line ??= "";
        if (title == NowTitle && line == NowLine) return;
        bool changed = NowLine.Length > 0;
        NowTitle = title;
        NowLine = line;
        string text = (title.Length > 0 ? $"<size={NowTitleSize}><color={UiSkin.HexOf(UiSkin.Gold)}><b>{title}</b></color></size>\n" : "") + $"<b>{line}</b>";
        nowText.text = text;
        Vector2 words = nowText.GetPreferredValues(text, NowWidth - NowPadLeft - NowPadRight, 0f);
        nowCard.sizeDelta = new Vector2(NowWidth, Mathf.Max(72f, Mathf.Ceil(words.y) + 2f * NowPad));
        if (changed)
        {
            motions.Scale(nowCard, 1f, 1.06f, Time.unscaledTime, .45f, UiTween.Ease.Pop);
            Sfx.Play2D(DayOneGuideUI.ChangeCue);
        }
    }

    /// <summary>The controls strip: only what works now (icons from ControlHints and their verbs).</summary>
    public void Controls(string text)
    {
        if (controlsText == null || controlsText.text == text) return;
        controlsText.text = text ?? "";
        Vector2 words = controlsText.GetPreferredValues(controlsText.text, 1600f, ControlsH);
        controls.sizeDelta = new Vector2(Mathf.Ceil(words.x) + 56f, ControlsH);
    }

    // ------------------------------------------------------------------ the plate

    /// <summary>The plate above a screen point: the reason first (red; amber when it's a warning, 7 Nov 2026: D2 A's yellow), the
    /// name line, and the sell line with its hold ring.</summary>
    public void Plate(Vector2 screen, string reason, string line, string sell, float hold, bool warning = false)
    {
        if (plate == null) return;
        var b = new StringBuilder();
        if (!string.IsNullOrEmpty(reason)) b.Append($"<color={UiSkin.HexOf(warning ? UiSkin.Gold : UiSkin.RedSoft)}>{reason}</color>\n");
        b.Append(line ?? "");
        bool selling = !string.IsNullOrEmpty(sell);
        if (selling) b.Append($"\n<size={SellSize}>{sell}</size>");
        string text = b.ToString();
        if (plateText.text != text)
        {
            plateText.text = text;
            float room = selling ? RingSize + 12f : 0f;
            Vector2 words = plateText.GetPreferredValues(text, PlateMost - 2f * PlatePad - room, 0f);
            plate.sizeDelta = new Vector2(Mathf.Min(PlateMost, Mathf.Ceil(words.x) + 2f * PlatePad + room + 2f), Mathf.Ceil(words.y) + 2f * PlatePad - 4f);
            Stretch(plateText.rectTransform, new Vector2(PlatePad, PlatePad - 4f), new Vector2(-PlatePad - room, -PlatePad + 2f));
        }
        holdRing.gameObject.SetActive(selling);
        holdRing.fillAmount = Mathf.Clamp01(hold);
        if (!plate.gameObject.activeSelf) plate.gameObject.SetActive(true);
        if (RectTransformUtility.ScreenPointToLocalPointInRectangle(root, screen, null, out Vector2 local))
        {
            // Kept on the screen: the plate never runs off an edge.
            Vector2 half = root.rect.size * .5f, size = plate.sizeDelta;
            local.x = Mathf.Clamp(local.x, -half.x + size.x * .5f + 12f, half.x - size.x * .5f - 12f);
            local.y = Mathf.Clamp(local.y, -half.y + StripBottom + cardH + Lift + 16f, half.y - size.y - 12f);   // 26 Oct 2026 (Icons 2): the cards' height as built
            plate.anchoredPosition = KeepClear(local, size, half);   // 1 Nov 2026 (N108): never over the money or the Now card
        }
    }

    // 1 Nov 2026 (N108; F1525: "Bistro table · 2 seats · $80" over "$641"): the plate (its bottom middle at `at`, root space) out of
    // the till (the money, the seats and the receipt's room) and the Now card, KeepOut clear of each: sideways into the free middle
    // of the top when there's room on that side (the nearer side first), else down under it. A second pass, so a move away from
    // one can't leave it on the other.
    Vector2 KeepClear(Vector2 at, Vector2 size, Vector2 half)
    {
        for (int pass = 0; pass < 2; pass++)
        {
            bool moved = false;
            at = ClearOf(till, at, size, half, ref moved);
            at = ClearOf(nowCard, at, size, half, ref moved);
            if (!moved) break;
        }
        return at;
    }

    Vector2 ClearOf(RectTransform zone, Vector2 at, Vector2 size, Vector2 half, ref bool moved)
    {
        if (zone == null || !zone.gameObject.activeInHierarchy) return at;
        Rect k = RootRect(zone);
        var p = new Rect(at.x - size.x * .5f, at.y, size.x, size.y);
        if (!(p.xMin < k.xMax + KeepOut && p.xMax > k.xMin - KeepOut && p.yMin < k.yMax + KeepOut && p.yMax > k.yMin - KeepOut)) return at;
        float left = k.xMin - KeepOut - size.x * .5f, right = k.xMax + KeepOut + size.x * .5f;
        bool leftFits = left - size.x * .5f >= -half.x + 12f, rightFits = right + size.x * .5f <= half.x - 12f;
        if (leftFits && (!rightFits || at.x - left <= right - at.x)) at.x = left;
        else if (rightFits) at.x = right;
        else at.y = k.yMin - KeepOut - size.y;
        moved = true;
        return at;
    }

    // A RectTransform's rectangle in the root's space (the plate's), from its corners on screen.
    Rect RootRect(RectTransform r)
    {
        r.GetWorldCorners(corners);
        Vector3 a = root.InverseTransformPoint(corners[0]), b = root.InverseTransformPoint(corners[2]);
        return Rect.MinMaxRect(Mathf.Min(a.x, b.x), Mathf.Min(a.y, b.y), Mathf.Max(a.x, b.x), Mathf.Max(a.y, b.y));
    }

    readonly Vector3[] corners = new Vector3[4];

    // ------------------------------------------------------------------ for the labs: what's where (1 Nov 2026, N108)

    /// <summary>
    /// The screen's pieces showing now, each as its rectangle in screen pixels: "the Now card", "the money" (the board, its jar
    /// and a receipt while one shows), "the seats" (the band, and the "+2" while it pops), "the strip", "the controls", "the
    /// plate". FurnitureCheck: no two overlap.
    /// </summary>
    public List<KeyValuePair<string, Rect>> ScreenPieces()
    {
        var pieces = new List<KeyValuePair<string, Rect>>();
        if (!Showing) return pieces;
        void Add(string name, Rect r) => pieces.Add(new KeyValuePair<string, Rect>(name, r));
        Add("the Now card", ScreenRect(nowCard));
        Rect money = ScreenRect(jar.Root);
        if (jar.JarRect != null) money = Union(money, ScreenRect(jar.JarRect));
        if (jar.ReceiptShowing && receiptRect != null) money = Union(money, ScreenRect(receiptRect));
        Add("the money", money);
        Rect seats = ScreenRect(seatsBand);
        if (popGroup != null && popGroup.alpha > .05f) seats = Union(seats, ScreenRect(popPlate));
        Add("the seats", seats);
        Add("the strip", ScreenRect(strip));
        Add("the controls", ScreenRect(controls));
        if (PlateShowing) Add("the plate", ScreenRect(plate));
        return pieces;
    }

    /// <summary>The seats' words fit their band (1 Nov 2026, N108: "12 seats" no longer runs over anything).</summary>
    public bool SeatsFit => tillSeats != null && seatsBand != null
        && tillSeats.GetPreferredValues(tillSeats.text, 800f, HudMoney.BoardH).x <= seatsBand.rect.width - 2f * SeatsPad + .5f;
    /// <summary>The seats' words as they read ("12 seats").</summary>
    public string SeatsText => tillSeats != null ? tillSeats.text : "";
    /// <summary>The seats' "+2" (or "-2") is popping under them now.</summary>
    public bool PopShowing => popGroup != null && popGroup.alpha > .05f;
    /// <summary>The till's box in screen pixels: the money, the seats and the receipt's room (the plate keeps out of it).</summary>
    public Rect TillOnScreen => till != null ? ScreenRect(till) : Rect.zero;
    /// <summary>The Now card's box in screen pixels.</summary>
    public Rect NowOnScreen => nowCard != null ? ScreenRect(nowCard) : Rect.zero;
    /// <summary>The plate's box in screen pixels, or empty while it's down.</summary>
    public Rect PlateOnScreen => PlateShowing ? ScreenRect(plate) : Rect.zero;

    Rect ScreenRect(RectTransform r)
    {
        if (r == null) return Rect.zero;
        r.GetWorldCorners(corners);   // a screen-space overlay canvas: its world is the screen, in pixels
        return Rect.MinMaxRect(Mathf.Min(corners[0].x, corners[2].x), Mathf.Min(corners[0].y, corners[2].y),
                               Mathf.Max(corners[0].x, corners[2].x), Mathf.Max(corners[0].y, corners[2].y));
    }

    // A text's own drawn width (its preferred width, from its left), or the box itself.
    Rect ScreenRect(RectTransform r, bool textWidth)
    {
        Rect box = ScreenRect(r);
        if (!textWidth) return box;
        TextMeshProUGUI t = r != null ? r.GetComponent<TextMeshProUGUI>() : null;
        if (t == null) return box;
        float w = t.GetPreferredValues(t.text, 400f, 28f).x * (box.width / Mathf.Max(1f, r.rect.width));
        return new Rect(box.xMin, box.yMin, Mathf.Min(box.width, w), box.height);
    }

    static bool Overlaps(Rect a, Rect b) => a.width > 0f && b.width > 0f && a.xMin < b.xMax - .5f && a.xMax > b.xMin + .5f
                                             && a.yMin < b.yMax - .5f && a.yMax > b.yMin + .5f;

    static Rect Union(Rect a, Rect b) => Rect.MinMaxRect(Mathf.Min(a.xMin, b.xMin), Mathf.Min(a.yMin, b.yMin), Mathf.Max(a.xMax, b.xMax), Mathf.Max(a.yMax, b.yMax));

    /// <summary>7 Nov 2026 (D2 A: "the blocking thing flashes"): the money's board flashes red while the till is what's in the way.</summary>
    public void FlashMoney(bool on)
    {
        if (on && !flashingMoney) flashFrom = Time.unscaledTime;
        flashingMoney = on;
        if (moneyFlash != null && moneyFlash.gameObject.activeSelf != on) moneyFlash.gameObject.SetActive(on);
    }

    public void HidePlate()
    {
        if (plate != null && plate.gameObject.activeSelf) plate.gameObject.SetActive(false);
    }

    /// <summary>A refused press: the plate gives a small shake.</summary>
    public void Refuse()
    {
        if (!PlateShowing) return;
        float x = plate.anchoredPosition.x;
        motions.MoveX(plate, x, x + 10f, Time.unscaledTime, .32f, UiTween.Ease.Shake);
    }

    // ------------------------------------------------------------------ the dust puff

    /// <summary>A puff of dust at a screen point (a piece put down, or sold back).</summary>
    public void Puff(Vector2 screen)
    {
        if (!Showing || !RectTransformUtility.ScreenPointToLocalPointInRectangle(root, screen, null, out Vector2 local)) return;
        float now = Time.unscaledTime;
        lastPuff = screen;      // 26 Oct 2026 (HUD 3): the jar's bill leaves for (or comes from) here
        lastPuffAt = now;
        for (int i = 0; i < 7; i++)
        {
            Image p = PuffImage();
            RectTransform r = p.rectTransform;
            float a = i * Mathf.PI * 2f / 7f + .4f;
            Vector2 from = local + new Vector2(Mathf.Cos(a), Mathf.Sin(a) * .5f) * 14f, to = local + new Vector2(Mathf.Cos(a), Mathf.Sin(a) * .5f) * 62f;
            r.anchoredPosition = from;
            p.gameObject.SetActive(true);
            CanvasGroup g = p.GetComponent<CanvasGroup>();
            motions.MoveX(r, from.x, to.x, now, PuffSeconds, UiTween.Ease.OutCubic);
            motions.MoveY(r, from.y, to.y + 10f, now, PuffSeconds, UiTween.Ease.OutCubic);
            motions.Scale(r, .35f, 1.3f, now, PuffSeconds, UiTween.Ease.OutCubic);
            motions.Alpha(g, 1f, 0f, now + .1f, PuffSeconds - .1f, UiTween.Ease.InQuad);
            puffEnds[puffs.IndexOf(p)] = now + PuffSeconds + .05f;
        }
    }

    Image PuffImage()
    {
        float now = Time.unscaledTime;
        for (int i = 0; i < puffs.Count; i++)
            if (!puffs[i].gameObject.activeSelf || puffEnds[i] < now) return puffs[i];
        var go = new GameObject("Puff", typeof(RectTransform), typeof(Image), typeof(CanvasGroup));
        RectTransform r = go.GetComponent<RectTransform>();
        r.SetParent(root, false);
        r.anchorMin = r.anchorMax = new Vector2(.5f, .5f);
        r.sizeDelta = new Vector2(46f, 46f);
        Image image = go.GetComponent<Image>();
        image.sprite = UiSkin.Circle;
        image.color = PuffColour;
        image.raycastTarget = false;
        go.SetActive(false);
        puffs.Add(image);
        puffEnds.Add(0f);
        return image;
    }

    // ------------------------------------------------------------------ every frame (real time)

    void LateUpdate()
    {
        if (!Showing) return;
        float now = Time.unscaledTime;
        jar.Tick(now, Time.unscaledDeltaTime);   // 26 Oct 2026 (HUD 3): the jar runs on real time here, as the screen does
        motions.Step(now);
        if (flashingMoney && moneyFlash != null)
        {
            float wave = .5f + .5f * Mathf.Cos(2f * Mathf.PI * FlashHz * (now - flashFrom));
            Color c = UiSkin.Red;
            moneyFlash.color = new Color(c.r, c.g, c.b, .25f + .75f * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.25f, .75f, wave)));
        }
        for (int i = 0; i < puffs.Count; i++)
            if (puffs[i].gameObject.activeSelf && puffEnds[i] < now) puffs[i].gameObject.SetActive(false);
    }

    // ------------------------------------------------------------------ the plumbing

    static RectTransform Box(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 at, Vector2 size)
    {
        var r = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        r.SetParent(parent, false);
        r.anchorMin = anchorMin;
        r.anchorMax = anchorMax;
        r.pivot = anchorMin == anchorMax ? anchorMin : new Vector2(.5f, .5f);
        r.anchoredPosition = at;
        r.sizeDelta = size;
        return r;
    }

    static void Stretch(RectTransform r, Vector2 offsetMin, Vector2 offsetMax)
    {
        r.anchorMin = Vector2.zero;
        r.anchorMax = Vector2.one;
        r.pivot = new Vector2(.5f, .5f);
        r.offsetMin = offsetMin;
        r.offsetMax = offsetMax;
    }

    // A box from its parent's top-left corner.
    static void Place(RectTransform r, Vector2 topLeft, Vector2 size)
    {
        r.anchorMin = r.anchorMax = new Vector2(0f, 1f);
        r.pivot = new Vector2(0f, 1f);
        r.anchoredPosition = topLeft;
        r.sizeDelta = size;
    }

    // 7 Nov 2026: a chevron pointing right (">"), smoothed (made once, never saved); flipped for the left.
    static Sprite chevronSprite;
    static Sprite Chevron
    {
        get
        {
            if (chevronSprite != null) return chevronSprite;
            const int w = 32, h = 48;
            var texture = new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                name = "Arrange - chevron", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, hideFlags = HideFlags.DontSave,
            };
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    // Two strokes 7 px thick from (6, 4) to (26, 24) and on to (6, 44).
                    float d1 = Segment(new Vector2(x + .5f, y + .5f), new Vector2(6f, 4f), new Vector2(26f, 24f));
                    float d2 = Segment(new Vector2(x + .5f, y + .5f), new Vector2(26f, 24f), new Vector2(6f, 44f));
                    float a = Mathf.Clamp01(4f - Mathf.Min(d1, d2));
                    px[y * w + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(a * 255f));
                }
            texture.SetPixels32(px);
            texture.Apply(false, true);
            chevronSprite = Sprite.Create(texture, new Rect(0f, 0f, w, h), new Vector2(.5f, .5f), 100f);
            chevronSprite.name = texture.name;
            chevronSprite.hideFlags = HideFlags.DontSave;
            return chevronSprite;
        }
    }

    static float Segment(Vector2 p, Vector2 a, Vector2 b)
    {
        Vector2 ab = b - a;
        float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
        return Vector2.Distance(p, a + ab * t);
    }

    // The hold ring: a ring 6 px thick in 64, smoothed (made once, never saved).
    static Sprite Ring
    {
        get
        {
            if (ringSprite != null) return ringSprite;
            const int size = 64;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "Arrange - hold ring", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, hideFlags = HideFlags.DontSave,
            };
            var px = new Color32[size * size];
            float c = size * .5f, outer = c - 1f, inner = outer - 6f;
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float d = Vector2.Distance(new Vector2(x + .5f, y + .5f), new Vector2(c, c));
                    float a = Mathf.Clamp01(outer - d + .5f) * Mathf.Clamp01(d - inner + .5f);
                    px[y * size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(a * 255f));
                }
            texture.SetPixels32(px);
            texture.Apply(false, true);
            ringSprite = Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(.5f, .5f), 100f);
            ringSprite.name = texture.name;
            ringSprite.hideFlags = HideFlags.DontSave;
            return ringSprite;
        }
    }
}
