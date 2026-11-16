using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TMPro;

// ---------------------------------------------------------------------------
// A TICKET ON THE RAIL (26 Oct 2026 (HUD 3); first skinned 7 Oct 2026 for playtest 3, session 3; remade 19 Oct after her
// playtest 7)
//
// His note (26 Oct, on round 2's folding dockets): "i like the way the tickets patience bar is set up, its a circle that
// circles around their name which is honestly very smart but i still would like everyones ticket to be visibly seen and have
// nice big bold icons for each item, like a coffee, tea, etc, clock". And 24 Oct: a fourth ticket must never start a second
// row ("No, find another way").
//
// So a ticket is a paper docket (cream, a torn foot, the customer's colour as tape over its top-left corner) that says WHO,
// WHAT and HOW URGENT without a sentence:
//   WHO         the face (their portrait; else their own picture, as the phone shows it, for Grace and the Officer: 1 Nov 2026,
//               one person, one picture; else the initial) inside the PATIENCE RING: the ring empties clockwise from the top as patience goes,
//               green, then gold, then red; under a quarter the ring and the face's rim turn red and the docket pulses once a
//               second; the name beside it (24 px bold) or under it (22 px);
//   WHAT        BIG BOLD ICONS of each item, 44 px (32 on the bench's chip): the device (a phone, a watch, a camera:
//               NoteIcons.ForDevice, the icon sheet's item_*), then each drink (JobTicket.DrinkIconName, drink_*: the drink's
//               one picture, the same on its speech bubble and on its cap on the machine), and A CLOCK (item_clock) once
//               patience is under half, red and pulsing under a quarter: "they've waited long enough" (on the narrow docket
//               the clock sits on the docket's top corner, so the drink keeps its size). Without the sheet an icon is a dark
//               chip with the item's initial;
//               2 Nov 2026 (his playtest, N151, 35:49): "It's like one big white Priya icon and then it says just a small
//               little coffee logo." The cup was 36 px drawn in about 29 x 16 of them; his pick (D3): "bigger ticket icons".
//               Now 44 px, and the six drinks redrawn to fill their square (Tools/UI/drink_pictures.py): a cup about 42 px
//               tall, its own shape and colour. Still one row of tickets (24 Oct), still the ring round the name;
//   THE WORDS   the fault as a sentence ("Dirty lens and film path", 24 px since 26 Oct (Readability), two lines at most) only on the wide docket; the
//               hover details carry the whole job in words on any form. Once the repair is handed back, a drink still owed takes
//               the words ("Latte" over "to make", as a drink's docket says it; 1 Nov 2026, Priya's blank docket).
// 6 Nov 2026 (his playtest, M11: "It was a coffee and a time clock. So, on the tab." / "a logo of a clock comes, but then it
// disappears. Is it trying to tell me that she's in a rush?"). A ticket is born inside the talk that takes the job, while the
// customer's patience is still the queue's bar, and the seated wait starts full when the talk closes: the clock showed for the
// length of the talk and went. The ticket now reads the wait they are about to start from its first frame
// (CustomerBrain.TicketPatience): no clock at birth, the ring full, and the ring, the clock, the pulse and the face all on that
// one reading. And (3.5) the tape is the job's colour exactly, opaque: the device's tag and the dot by their bar are the same.
// Three forms, chosen by the rail (TicketRailUI): WIDE (236 x 144, up to three tickets), NARROW (96 x 144: the face and ring
// over the name over the icons; from four tickets, every ticket the same, all visible, one row) and the CHIP at the bench
// (160 x 44: the face in its ring, the icons, the tape, no words; a ringing support call keeps its icon and seconds). The
// prefab's own parts (the background, SlotText, JobText, PatienceFill) are reused; everything else is made in code.
//
// EVERY LINE WHOLE (16 Nov 2026, round 1; the ledger's hole 2). Since the UI pass of 15 Nov the tickets cut their own words:
// "Dirty lens and …", "Hot Chocolate…", and the café's very first ticket, "Coffee…" (it read "Coffee" over "to make" on 10 Nov).
// The pass drew every word at the HUD's label size (UiSkin.Hud: the fault and the name 24 to 26) and left their boxes as they
// were: two lines of the fault at 26 are 57.4 tall in the UI font and their box was 54, so TextMesh Pro's ellipsis cut the
// first line; one line of a name at 26 is 29.0 tall and the narrow docket's name box was 28, so its names drew nothing. The
// lead's rule: a ticket never shows "…". Its pictures carry the job; the words under them are whole or absent, in this order:
//   (a) they fit as they are, at 26; (b) the fault wraps to a second line inside the docket's paper: the name and the icons sit
//   2 px higher (4 and 32 down) and the words' box runs from 76 down to the paper's foot, 58 tall, two lines at 26; (c) they
//   step down to UiSkin.LabelFit (25, the HUD lab's floor); (d) only then the docket grows, every docket of the row alike
//   (TicketRailUI): taller for a fault, up to three lines (MostWordLines), wider for a narrow docket's name, up to a wide
//   docket's width. Past that most room they are absent (the details on the pointer carry them). The same rule on every form
//   and at every UI size (the sizes are the canvas's own, so a line breaks the same at Small, Medium and Large). No label on
//   a ticket ends a line with an ellipsis any more: they draw whole (TextOverflowModes.Overflow), and the fit keeps them in.
// ---------------------------------------------------------------------------
public class JobTicket : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    public enum Form { Wide, Narrow, Chip }

    [SerializeField] private TMP_Text slotText;
    [SerializeField] private TMP_Text jobText;
    [SerializeField] private Image patienceFill;
    [SerializeField] private Image background;

    // Sizes (reference pixels).
    public const float WideWidth = 236f, NarrowWidth = 96f, Height = 144f, FootHeight = 10f;
    public const float RingSize = 52f, RingStroke = 4.5f, FaceSize = 40f, ChipRingSize = 36f, ChipFaceSize = 28f;
    public const float NameSize = 24f, NarrowNameSize = 22f, FaultSize = 24f;   // 26 Oct 2026 (Readability): the fault 22 to 24
    // 2 Nov 2026 (N151, his D3 "bigger ticket icons"): 36 to 44 on the dockets, 28 to 32 on the bench's chip. The wide docket's
    // row (from x 70, under the name) holds the device, the drink and the clock at 44 with 6 between (144 of its 158 px); the
    // narrow docket's (88 px) the device and the drink at 42-44, the clock going to its corner (ClockBadge); the chip's (110 px
    // beside its ring) three at 32. A row that would still run past its docket shrinks its icons to fit (RowIconSize).
    public const float IconSize = 44f, IconGap = 6f, NarrowIconGap = 4f, ChipIconSize = 32f, ClockBadge = 24f;
    // 16 Nov 2026 (EVERY LINE WHOLE, the header): the wide docket's name 4 down (was 6) and its icons 32 down (was 34), so the
    // words' box under them, from 76 down to the paper's foot, holds two lines at 26 (58 of the 57.4 they need); the narrow
    // docket's name box from 60 down, 30 tall (was 62 and 28: one line at 26 is 29.0).
    public const float WideRowX = 70f, WideRowY = -32f, NarrowRowY = -90f;
    public const float WideNameTop = -4f, NameBoxHeight = 30f, WordsTop = -76f, WordsInset = 12f, NarrowNameTop = -60f, NarrowNameInset = 3f;
    /// <summary>The most lines a fault may take on a grown docket (16 Nov 2026): past them its words are absent, not cut.</summary>
    public const int MostWordLines = 3;
    private static readonly Color Ink = UiSkin.Ink;
    private static readonly Color UrgentInk = UiSkin.Red;
    private static readonly Color UrgentInitial = new Color(.557f, .165f, .125f);   // #8E2A20: 6.3:1 on UiSkin.RedSoft (26 Oct 2026, Readability)

    private Image portrait, portraitFrame, ringTrack, tape, foot;
    private TMP_Text portraitInitial;
    private RectTransform ring, callLine, detailPanel, iconsRow;
    private SupportCallIcon callIcon;
    private TMP_Text callState, callSeconds, detailText;
    private CanvasGroup wordsGroup;
    private readonly Image[] itemIcons = new Image[3];
    private readonly TMP_Text[] itemInitials = new TMP_Text[3];
    private readonly string[] itemNames = new string[3];
    private Image clockIcon;
    private TMP_Text clockInitial;
    private bool wasSupport, pointerOver, built, compactRinging;
    private float cardWidth = WideWidth, cardHeight = Height, wordsShownAt = -10f;
    private Form form = Form.Wide, laidOut = (Form)(-1);
    private float laidOutWidth = -1f, laidOutHeight = -1f;
    // 16 Nov 2026 (EVERY LINE WHOLE, the header): the fit as last worked out (FitTexts) and the room last asked of the rail (Needs).
    private string fitName, fitWords, needName, needWords;
    private Form fitForm = (Form)(-1), needForm = (Form)(-1);
    private Vector4 fitBoxes = new Vector4(-1f, -1f, -1f, -1f);
    private float needFor = -1f;
    private Vector2 needs;

    public CustomerBrain Target { get; private set; }

    /// <summary>The form the rail gave this ticket.</summary>
    public Form Shape => form;
    /// <summary>The tab is a chip (at the bench): the face in its ring, the icons and the tape; no words.</summary>
    public bool Compact => form == Form.Chip;
    /// <summary>The icons the ticket shows now, in order ("item_camera, drink_latte, item_clock"); a chip with an initial counts by its name.</summary>
    public string Items
    {
        get
        {
            var b = new System.Text.StringBuilder();
            for (int i = 0; i < itemIcons.Length; i++)
                if (itemIcons[i] != null && itemIcons[i].gameObject.activeSelf && !string.IsNullOrEmpty(itemNames[i])) { if (b.Length > 0) b.Append(", "); b.Append(itemNames[i]); }
            if (clockIcon != null && clockIcon.gameObject.activeSelf) { if (b.Length > 0) b.Append(", "); b.Append(NoteIcons.ItemClock); }
            return b.ToString();
        }
    }
    /// <summary>The ring's fill (the patience) as drawn.</summary>
    public float RingFill => patienceFill != null ? patienceFill.fillAmount : 0f;
    /// <summary>True while the clock icon is up (patience under half).</summary>
    public bool ClockShowing => clockIcon != null && clockIcon.gameObject.activeSelf;
    /// <summary>6 Nov 2026 (labs): the patience ring on the screen (pixels from the bottom left), and its fill's colour as drawn.</summary>
    public Rect RingOnScreen => ring != null ? HudCorners.ScreenRectOf(ring) : Rect.zero;
    public Color RingColour => patienceFill != null ? patienceFill.color : Color.clear;
    /// <summary>6 Nov 2026 (labs): where the clock icon is drawn, or would be drawn now if it were up (pixels from the bottom left).</summary>
    public Rect ClockSlotOnScreen => clockIcon != null ? HudCorners.ScreenRectOf(clockIcon.rectTransform, true) : Rect.zero;
    /// <summary>6 Nov 2026 (3.5): the tape's colour as drawn: the job's colour, exactly (the device's tag and the dot by the bar too).</summary>
    public Color TapeColour => tape != null ? tape.color : Color.clear;

    /// <summary>
    /// The pulse under a quarter of patience left: 1.0 to 1.03 and back once a second (the rail multiplies the ticket's scale
    /// by it); 1 otherwise. 6 Nov 2026: on the ticket's own reading (CustomerBrain.TicketPatience).
    /// </summary>
    public float PulseScale => Target != null && Target.TicketPatience <= .25f
        ? 1f + .015f * (1f - Mathf.Cos(UiClock.Now * Mathf.PI * 2f)) : 1f;

    /// <summary>The chip at the bench, or back to the rail's form (kept for the older callers; the rail uses SetForm).</summary>
    public void SetCompact(bool on) => SetForm(on ? Form.Chip : form == Form.Chip ? Form.Wide : form);

    public void SetForm(Form wanted)
    {
        if (form == wanted) return;
        bool wordsBack = wanted == Form.Wide && form != Form.Wide;
        form = wanted;
        if (wordsBack) wordsShownAt = UiClock.Now + .12f;   // the words fade in 120 ms after the docket has opened, so text never squashes
        ConfigureLayout();
        Refresh();
    }

    public void Bind(CustomerBrain brain)
    {
        Target = brain;
        wasSupport = false;
        pointerOver = false;
        if (detailPanel != null) detailPanel.gameObject.SetActive(false);
        EnsureBuilt();
        ConfigureLayout();
        if (Target == null) return;
        // 16 Nov 2026 (EVERY LINE WHOLE): the name goes on through the fit (FitTexts, from Refresh below), whole or not at all.
        fitName = null;
        if (background != null)
        {
            // Only the card takes pointer hits; the room shows through its paper a little.
            background.color = new Color(UiSkin.Paper.r, UiSkin.Paper.g, UiSkin.Paper.b, .94f);
            background.raycastTarget = true;
        }
        if (foot != null) foot.color = background != null ? background.color : UiSkin.Paper;
        if (tape != null)
        {
            // 6 Nov 2026 (3.5, "i just dont like inconsistency"): the job's colour exactly, opaque, as the device's tag and the dot by
            // their bar are drawn (it was 92 %: the paper and the room under its corner showed through, a paler orange than the dot's).
            Color c = brain.JobColor;
            tape.color = new Color(c.r, c.g, c.b, 1f);
        }
        Refresh();
    }

    private void Update() => Refresh();

    private void Refresh()
    {
        if (Target == null) return;
        // 6 Nov 2026 (M11: "a logo of a clock comes, but then it disappears"): the wait the customer is about to start, from the
        // ticket's first frame (CustomerBrain.TicketPatience): no clock at birth, the ring full, the face as it will be.
        float patience = Target.TicketPatience;
        RefreshIdentity(patience);
        var call = Target.ActiveJob as HoldCallJob;
        bool ringing = false;
        if (call != null)
        {
            wasSupport = true;
            var phase = call.CurrentPhase;
            ringing = phase == HoldCallRun.State.Ringing;
            if (callLine == null) BuildCallLine();
            if (form == Form.Chip && ringing != compactRinging) { compactRinging = ringing; ConfigureLayout(); }
            callLine.gameObject.SetActive(form != Form.Chip || ringing);
            callIcon.Show(phase, Time.time);
            string state = phase switch
            {
                HoldCallRun.State.NeedsDialing => call.MissedCalls > 0 ? "Missed call" : "Call support",
                HoldCallRun.State.Connecting => "Connecting",
                HoldCallRun.State.OnHold => "On hold",
                HoldCallRun.State.Ringing => "Answer now",
                _ => "Resolved"
            };
            // 16 Nov 2026: "…" (an ellipsis as a word, while connecting) is no word: the phone's picture is connecting.
            string seconds = phase == HoldCallRun.State.Ringing || phase == HoldCallRun.State.OnHold
                ? Mathf.CeilToInt(call.SecondsRemaining) + "s"
                : phase == HoldCallRun.State.Done ? "Return phone"
                : phase == HoldCallRun.State.NeedsDialing ? (call.MissedCalls > 0 ? "Redial" : "Dial phone") : "";
            FitCall(state, seconds);   // 16 Nov 2026 (EVERY LINE WHOLE): whole or absent, as the docket's own words
            callState.color = phase == HoldCallRun.State.Ringing ? UiSkin.BrandBright : UiSkin.BandText;
        }
        else
        {
            if (callLine != null) callLine.gameObject.SetActive(false);
            if (compactRinging) { compactRinging = false; ConfigureLayout(); }
        }
        // The words (the wide docket only): the fault as a sentence; once the repair has been handed back, what is still owed.
        // Playtest 1 Nov (35:49, Priya): "It's like one big white Priya icon and then it says just a small little coffee logo."
        // The repair's words went with the repair and left the docket's lower half blank under one small cup. A drink still
        // owed now takes those words, as a drink's own docket says it ("Latte" over "to make"): who, what, and nothing blank.
        // 16 Nov 2026 (EVERY LINE WHOLE): the name and the words go on through the fit, whole or not at all (FitTexts).
        FitTexts(form == Form.Wide ? WideWords(call) : "");
        if (jobText != null && wordsGroup != null)
            wordsGroup.alpha = form == Form.Wide ? Mathf.Clamp01((UiClock.Now - wordsShownAt) / .12f) : 0f;
        RefreshItems(patience, call != null);
        // The ring: it empties clockwise from the top; green, then gold, then red.
        if (patienceFill != null)
        {
            patienceFill.fillAmount = patience;
            patienceFill.color = patience < .5f ? Color.Lerp(UiSkin.Red, UiSkin.Gold, patience * 2f)
                : Color.Lerp(UiSkin.Gold, UiSkin.Brand, (patience - .5f) * 2f);
        }
        // Details use the pointer only when existing game controls have released it; never from a chip at the bench (the
        // bench's cursor passes over the tabs, and the details are words).
        bool showDetails = form != Form.Chip && pointerOver && Cursor.lockState != CursorLockMode.Locked;
        if (showDetails) RefreshDetails(call);
        else if (detailPanel != null) detailPanel.gameObject.SetActive(false);
    }

    // ---------- the pieces, made once ----------

    private void EnsureBuilt()
    {
        if (built) return;
        built = true;
        if (background != null)
        {
            UiSkin.Round(background, 6f);
            var shadow = background.GetComponent<Shadow>();
            if (shadow == null) shadow = background.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(0f, 0f, 0f, .32f);
            shadow.effectDistance = new Vector2(2f, -5f);
        }
        // The torn foot under the paper (tiled teeth), then the tape over the top-left corner.
        foot = RepairOverlayUI.Panel("Torn foot", transform, new Vector2(0f, -(Height - FootHeight)), new Vector2(WideWidth, FootHeight), UiSkin.Paper);
        foot.sprite = HudArt.TornFoot();
        foot.type = Image.Type.Tiled;
        tape = RepairOverlayUI.Panel("Tape (the customer's colour)", transform, new Vector2(10f, 7f), new Vector2(40f, 13f), Color.white);
        UiSkin.Round(tape, 2f);
        tape.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -7f);
        // The ring: the prefab's fill image, radial now, over a faint track; the face in a circle inside it.
        ring = RepairOverlayUI.Rect("Ring", transform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(10f, -10f), new Vector2(RingSize, RingSize));
        ringTrack = RepairOverlayUI.Panel("Patience track", ring, Vector2.zero, new Vector2(RingSize, RingSize), UiSkin.Track);
        ringTrack.sprite = HudArt.PatienceRing();   // 8 Nov 2026: a file first (Icons/hud/hud-ticket-patience-ring), Ring(RingSize, RingStroke) its painter
        if (patienceFill != null)
        {
            patienceFill.transform.SetParent(ring, false);
            patienceFill.sprite = HudArt.PatienceRing();
            patienceFill.type = Image.Type.Filled;
            patienceFill.fillMethod = Image.FillMethod.Radial360;
            patienceFill.fillOrigin = (int)Image.Origin360.Top;
            patienceFill.fillClockwise = true;
            patienceFill.raycastTarget = false;
            Fill(patienceFill.rectTransform);
        }
        portraitFrame = RepairOverlayUI.Panel("Customer portrait frame", ring, new Vector2((RingSize - FaceSize) * .5f, -(RingSize - FaceSize) * .5f), new Vector2(FaceSize, FaceSize), UiSkin.Paper);
        portraitFrame.sprite = UiSkin.Circle;
        var mask = portraitFrame.gameObject.AddComponent<Mask>();
        mask.showMaskGraphic = true;
        portrait = RepairOverlayUI.Panel("Customer portrait", portraitFrame.transform, Vector2.zero, new Vector2(FaceSize, FaceSize), Color.white);
        portrait.preserveAspect = true;
        portraitInitial = RepairOverlayUI.Text("Customer initial", portraitFrame.transform, Vector2.zero, new Vector2(FaceSize, FaceSize), 22, Ink);
        portraitInitial.alignment = TextAlignmentOptions.Center;
        portraitInitial.fontStyle = FontStyles.Bold;
        // 16 Nov 2026 (round 1b): ONE LETTER, NEVER CUT. The helper's Ellipsis mode draws nothing at all when a line is taller than
        // its box, and the bench's chip has a 28-unit face under a 22-point letter (its line is about 31 tall): since 26 Oct, when
        // the chip's letter went from 17 to 22, every chip has shown an empty circle for a customer with no portrait (the cart's
        // lab found it the first time it read what TextMesh Pro drew: "N" shows as ""). A single letter overflows its box, in the
        // middle of the face, and the face's round mask holds it.
        portraitInitial.overflowMode = TextOverflowModes.Overflow;
        portraitInitial.textWrappingMode = TextWrappingModes.NoWrap;
        // The icons row: three big bold pictures (the device, the drink, a second drink) and the clock.
        iconsRow = RepairOverlayUI.Rect("Items", transform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(WideRowX, WideRowY), new Vector2(158f, IconSize));
        for (int i = 0; i < itemIcons.Length; i++)
        {
            itemIcons[i] = RepairOverlayUI.Panel("Item " + (i + 1), iconsRow, new Vector2(i * (IconSize + IconGap), 0f), new Vector2(IconSize, IconSize), Color.white);
            itemIcons[i].preserveAspect = true;
            itemInitials[i] = RepairOverlayUI.Text("Initial", itemIcons[i].transform, Vector2.zero, new Vector2(IconSize, IconSize), 22, UiSkin.Paper);
            itemInitials[i].alignment = TextAlignmentOptions.Center;
            itemInitials[i].fontStyle = FontStyles.Bold;
            itemInitials[i].gameObject.SetActive(false);
            itemIcons[i].gameObject.SetActive(false);
        }
        // The clock is the card's own child (2 Nov 2026), not the row's: in the row's place on the wide docket and the chip,
        // on the narrow docket's top corner (RefreshItems places it).
        clockIcon = RepairOverlayUI.Panel("Clock", transform, Vector2.zero, new Vector2(IconSize, IconSize), Color.white);
        clockIcon.preserveAspect = true;
        clockInitial = RepairOverlayUI.Text("Initial", clockIcon.transform, Vector2.zero, new Vector2(IconSize, IconSize), 22, UiSkin.Paper);
        clockInitial.alignment = TextAlignmentOptions.Center;
        clockInitial.fontStyle = FontStyles.Bold;
        clockInitial.gameObject.SetActive(false);
        clockIcon.gameObject.SetActive(false);
        // The words: the name, and the fault in a group that fades in.
        foreach (TMP_Text t in new[] { slotText, jobText, portraitInitial }) UiSkin.UseFont(t);
        if (slotText != null) { slotText.fontStyle = FontStyles.Bold; slotText.richText = false; }
        if (jobText != null)
        {
            wordsGroup = jobText.gameObject.GetComponent<CanvasGroup>();
            if (wordsGroup == null) wordsGroup = jobText.gameObject.AddComponent<CanvasGroup>();
            wordsGroup.blocksRaycasts = false; wordsGroup.interactable = false;
        }
        // Drawn in this order: the foot and the tape under the paper's parts? No: the tape over the paper's corner, the foot under.
        foot.transform.SetAsFirstSibling();
        if (background != null) background.transform.SetAsFirstSibling();
        tape.transform.SetAsLastSibling();
        clockIcon.transform.SetAsLastSibling();   // over the ring's edge where the narrow docket wears it (the tape is far left)
    }

    private static void Fill(RectTransform r)
    {
        r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.pivot = new Vector2(.5f, .5f);
        r.offsetMin = r.offsetMax = Vector2.zero;
        r.localScale = Vector3.one;
    }

    private void RefreshIdentity(float patience)
    {
        EnsureBuilt();
        var identity = Target.Identity;
        // 1 Nov 2026 (N104: "Why does Grace have an icon and then on top Grace doesn't have an icon?"): one person, one picture.
        // A person with a picture of their own (Grace, the Officer) wears it in the ring as on the phone; the initial is a walk-in's.
        // 16 Nov 2026 (round 1): asked of the one answer the talk box and the counter's chip ask too (NotePhotos.PersonPicture).
        Sprite face = NotePhotos.PersonPicture(Target.CustomerName, identity != null ? identity.PortraitAt(patience) : null);
        portrait.sprite = face;
        portrait.enabled = face != null;
        portraitInitial.gameObject.SetActive(face == null);
        string name = Target.CustomerName;
        portraitInitial.text = string.IsNullOrWhiteSpace(name) ? "?" : name.Trim().Substring(0, 1).ToUpperInvariant();
        // The disc behind the face (seen round a portrait's edges, and under the initial): the customer's colour, pale; red-rimmed under a quarter.
        Color theme = identity != null && identity.ThemeColor != Color.white ? identity.ThemeColor : Target.JobColor;   // a walk-in with no mood colour wears the job's
        portraitFrame.color = patience <= .25f ? Color.Lerp(new Color(.98f, .86f, .84f), theme, .25f) : Color.Lerp(new Color(.93f, .95f, .93f), theme, .25f);   // 26 Oct 2026 (his Mac): a paler face, so the dark initial reads (a lilac face read 3.4:1)
        // 26 Oct 2026 (Readability; the HUD lab: "'V' 24.3 px, 3.4:1" on Valerie's ticket). With no portrait the initial IS the face,
        // so it sits on a solid disc, not a tint of the customer's colour (the tape still carries it): the paper (Ink on it 15.5:1),
        // or under a quarter the pale red with a deep red letter (6.3:1; the skin's red on it was 3.9). The ring says the rest.
        if (face == null) portraitFrame.color = patience <= .25f ? UiSkin.RedSoft : UiSkin.Paper;
        portraitInitial.color = patience <= .25f ? UrgentInitial : Ink;
        if (ringTrack != null) ringTrack.color = patience <= .25f ? new Color(UiSkin.Red.r, UiSkin.Red.g, UiSkin.Red.b, .35f) : UiSkin.Track;
    }

    // The items as icons: the device, then each drink; the clock once patience is under half (red and pulsing under a quarter).
    // 2 Nov 2026 (N151): the row's icons are as big as the docket's row has room for, 44 px at most (32 on the chip); on the
    // narrow docket the clock goes to its top corner instead of shrinking the device and the drink beside it (three in its
    // 88 px row came to 26 px each, and at 36 px they ran 12 px past both of its edges).
    private void RefreshItems(float patience, bool onCall)
    {
        Job record = Target.Record;
        bool hasDevice = record != null && record.kind == JobKind.Repair && Target.ActiveJob != null && !string.IsNullOrEmpty(record.deviceName);
        bool hasDrink = Target.HasDrinkOrder && Target.WantedDrink != null;
        bool clock = patience < .5f && !(form == Form.Narrow && onCall);
        bool badge = clock && form == Form.Narrow;
        int inRow = (hasDevice ? 1 : 0) + (hasDrink ? 1 : 0) + (clock && !badge ? 1 : 0);
        float size = RowIconSize(form, inRow, cardWidth), gap = RowGap(form);
        int n = 0;
        if (hasDevice)
        {
            string device = NoteIcons.ForDevice(record.deviceName);
            Item(n++, device.Length > 0 ? device : "item_" + record.deviceName, record.deviceName, size, gap);
        }
        if (hasDrink) Item(n++, DrinkIconName(Target.WantedDrink), Target.WantedDrink.drinkName, size, gap);
        for (int i = n; i < itemIcons.Length; i++) { itemIcons[i].gameObject.SetActive(false); itemNames[i] = ""; }
        // Narrow: the row is centred under the name.
        float rowWidth = inRow * (size + gap) - gap;
        if (form == Form.Narrow) iconsRow.anchoredPosition = new Vector2((cardWidth - Mathf.Max(0f, rowWidth)) * .5f, NarrowRowY);
        if (clockIcon.gameObject.activeSelf != clock) clockIcon.gameObject.SetActive(clock);
        // Its place, whether or not it is up (6 Nov 2026: the HUD lab looks for it in the pixels there): on the narrow docket the
        // top-right corner, clear of the ring (its fill runs clockwise from the top, so the arc still showing at under half is the
        // right side's; the corner is outside it but for 2 px at one point); otherwise the row's next place.
        bool corner = form == Form.Narrow;
        float side = corner ? ClockBadge : clock ? size : RowIconSize(form, inRow + 1, cardWidth);
        Vector2 at = corner ? new Vector2(cardWidth - ClockBadge - 1f, -2f) : iconsRow.anchoredPosition + new Vector2(n * (side + gap), 0f);
        Place(clockIcon.rectTransform, at, new Vector2(side, side));
        if (clock)
        {
            Place(clockInitial.rectTransform, Vector2.zero, new Vector2(side, side));
            Sprite s = NoteIcons.SpriteOf(NoteIcons.ItemClock);
            clockIcon.sprite = s;
            bool urgent = patience <= .25f;
            float pulse = urgent ? .5f + .5f * (1f - Mathf.Cos(UiClock.Now * Mathf.PI * 2f)) * .5f : 1f;
            clockIcon.color = s != null ? (urgent ? Color.Lerp(Color.white, new Color(1f, .45f, .4f), .6f + .4f * pulse) : Color.white)
                                        : (urgent ? Color.Lerp(UiSkin.Red, UrgentInk, pulse) : UiSkin.InkSoft);
            clockInitial.gameObject.SetActive(s == null);
            clockInitial.text = "!";
        }
    }

    /// <summary>The gap between a row's icons on this form (2 Nov 2026).</summary>
    public static float RowGap(Form form) => form == Form.Narrow ? NarrowIconGap : IconGap;

    /// <summary>How wide a row of icons may run on this form of docket, this wide (2 Nov 2026): the wide docket's from x 70
    /// to 8 px short of its edge; the narrow docket's 4 px in from each edge; the chip's from beside its ring to 4 px short.</summary>
    public static float RowRoom(Form form, float cardWidth) =>
        form == Form.Wide ? cardWidth - WideRowX - 8f : form == Form.Narrow ? cardWidth - 8f : cardWidth - (ChipRingSize + 10f) - 4f;

    /// <summary>
    /// The icons' size in a row of <paramref name="count"/> on this form (2 Nov 2026, N151): IconSize (ChipIconSize on the
    /// chip), or as big as fits when that many wouldn't (never under 16).
    /// </summary>
    public static float RowIconSize(Form form, int count, float cardWidth)
    {
        float most = form == Form.Chip ? ChipIconSize : IconSize;
        if (count <= 1) return Mathf.Min(most, Mathf.Max(16f, RowRoom(form, cardWidth)));
        float fits = Mathf.Floor((RowRoom(form, cardWidth) - (count - 1) * RowGap(form)) / count);
        return Mathf.Max(16f, Mathf.Min(most, fits));
    }

    /// <summary>The ticket's item icons as drawn now, in order (labs: their names and their rects, for size and overlap).</summary>
    public int ItemIconsShown(Image[] into)
    {
        int k = 0;
        for (int i = 0; i < itemIcons.Length && into != null && k < into.Length; i++)
            if (itemIcons[i] != null && itemIcons[i].gameObject.activeSelf) into[k++] = itemIcons[i];
        return k;
    }

    /// <summary>The fault's (or the owed drink's) words as drawn (labs: the icons never sit over them), or null.</summary>
    public TMP_Text WordsText => jobText;

    private void Item(int i, string icon, string label, float size, float gap)
    {
        Image image = itemIcons[i];
        image.rectTransform.anchoredPosition = new Vector2(i * (size + gap), 0f);
        image.rectTransform.sizeDelta = new Vector2(size, size);
        itemInitials[i].rectTransform.sizeDelta = new Vector2(size, size);
        if (!image.gameObject.activeSelf) image.gameObject.SetActive(true);
        if (itemNames[i] == icon && image.sprite != null) return;
        itemNames[i] = icon;
        Sprite s = NoteIcons.SpriteOf(icon);
        image.sprite = s;
        if (s != null)
        {
            image.color = Color.white;
            UiSkin.Paint(image.rectTransform, Color.white, 0f);
            image.sprite = s;
            itemInitials[i].gameObject.SetActive(false);
        }
        else
        {
            // Without the sheet: a dark chip with the item's initial.
            UiSkin.Round(image, 8f);
            image.color = new Color(Ink.r, Ink.g, Ink.b, .85f);
            itemInitials[i].text = string.IsNullOrEmpty(label) ? "?" : label.Trim().Substring(0, 1).ToUpperInvariant();
            itemInitials[i].gameObject.SetActive(true);
        }
    }

    /// <summary>The docket's words now (the fault, a drink still owed after a hand-back, or "" with none: the narrow docket, the chip).</summary>
    public string Words => jobText != null ? jobText.text : "";

    /// <summary>16 Nov 2026 (EVERY LINE WHOLE): the name as the docket carries it now ("" on the chip, or where it can't be whole).</summary>
    public string NameShown => slotText != null && slotText.gameObject.activeInHierarchy ? slotText.text : "";
    /// <summary>16 Nov 2026 (labs): the words this docket's form is to carry (the wide docket's fault or drink owed; "" otherwise),
    /// whether or not they could be whole.</summary>
    public string WordsWanted => form == Form.Wide ? WideWords(Target != null ? Target.ActiveJob as HoldCallJob : null) : "";
    /// <summary>16 Nov 2026 (labs; the ledger's hole 7): the picture drawn in the ring now (NotePhotos.PersonPicture's answer), or
    /// null where the initial is drawn.</summary>
    public Sprite FaceShown => portrait != null && portrait.enabled ? portrait.sprite : null;
    /// <summary>16 Nov 2026 (labs): the name's text and the paper's rect (the card's own, its torn foot under it), to read them as drawn.</summary>
    public TMP_Text NameText => slotText;
    public RectTransform Paper => (RectTransform)transform;

    // The wide docket's words, whatever the form now (the rail asks before it opens one): the fault as a sentence; once the repair
    // has gone back, the drink still owed; nothing during a support call (its band says it).
    private string WideWords(HoldCallJob call)
    {
        if (Target == null || call != null) return "";
        bool delivered = Target.Record != null && Target.Record.kind == JobKind.Repair && Target.ActiveJob == null;
        bool repairDone = delivered || (wasSupport && Target.ActiveJob == null);
        return repairDone ? DrinkStillOwed() : Lines();
    }

    // EVERY LINE WHOLE (the header): the name on one line in its box and the wide docket's words in theirs, each as big as fits from
    // 26 down to UiSkin.LabelFit (TextMesh Pro's own measure, UiSkin.FitWhole); worked out again only when the words or the boxes
    // change. Words that don't fit even at LabelFit are absent until the rail has grown the docket for them (Needs), and past the
    // most room a docket grows to, absent for good (the details on the pointer say them).
    private void FitTexts(string words)
    {
        string name = Target != null ? Target.CustomerName ?? "" : "";
        words ??= "";
        bool nameOn = slotText != null && slotText.gameObject.activeSelf, wordsOn = jobText != null && jobText.gameObject.activeSelf;
        var boxes = new Vector4(nameOn ? slotText.rectTransform.sizeDelta.x : 0f, nameOn ? slotText.rectTransform.sizeDelta.y : 0f,
                                wordsOn ? jobText.rectTransform.sizeDelta.x : 0f, wordsOn ? jobText.rectTransform.sizeDelta.y : 0f);
        if (fitName != null && name == fitName && words == fitWords && form == fitForm && boxes == fitBoxes) return;
        fitName = name; fitWords = words; fitForm = form; fitBoxes = boxes;
        if (nameOn && !UiSkin.FitWhole(slotText, name, boxes.x, boxes.y, UiSkin.Hud(form == Form.Wide ? NameSize : NarrowNameSize), UiSkin.LabelFit, out _))
            slotText.text = "";
        if (jobText == null) return;
        if (!wordsOn) { if (jobText.text.Length > 0) jobText.text = ""; return; }
        if (!UiSkin.FitWhole(jobText, words, boxes.z, boxes.w, UiSkin.Hud(FaultSize), UiSkin.LabelFit, out _)) jobText.text = "";
    }

    /// <summary>
    /// 16 Nov 2026 (EVERY LINE WHOLE, the header): the room this docket needs on a row of <paramref name="form"/> dockets
    /// <paramref name="width"/> wide for its words to be whole at UiSkin.LabelFit at least: x the docket's width its name needs, y
    /// the docket's height its words need (the width and Height when they fit as they are). The rail grows every docket of the
    /// row to the largest. Past the most room (a narrow docket as wide as a wide one; a fault on MostWordLines lines) the words are
    /// absent instead and nothing more is asked for; a wide docket's name never widens its docket (none of the game's does).
    /// </summary>
    public Vector2 Needs(Form wanted, float width)
    {
        if (wanted == Form.Chip) return new Vector2(width, TicketRailUI.CompactHeight);
        EnsureBuilt();
        if (Target == null || slotText == null) return new Vector2(width, Height);
        string name = Target.CustomerName ?? "";
        string words = wanted == Form.Wide ? WideWords(Target.ActiveJob as HoldCallJob) : "";
        if (wanted == needForm && Mathf.Approximately(width, needFor) && name == needName && words == needWords) return needs;
        needForm = wanted; needFor = width; needName = name; needWords = words;
        fitName = null;   // the measures below leave the texts at other sizes: the next fit works them out again
        float w = width, h = Height;
        bool wide = wanted == Form.Wide;
        float nameBox = wide ? width - (WideRowX + 10f) : width - 2f * NarrowNameInset;
        if (!UiSkin.FitWhole(slotText, name, nameBox, NameBoxHeight, UiSkin.Hud(wide ? NameSize : NarrowNameSize), UiSkin.LabelFit, out Vector2 nameNeed))
        {
            float grown = Mathf.Ceil(width + nameNeed.x - nameBox);
            if (!wide && grown <= WideWidth) w = grown;
        }
        if (wide && jobText != null && words.Trim().Length > 0)
        {
            float room = Height - FootHeight + WordsTop, across = width - 2f * WordsInset;
            if (!UiSkin.FitWhole(jobText, words, across, room, UiSkin.Hud(FaultSize), UiSkin.LabelFit, out Vector2 wordsNeed)
                && wordsNeed.x <= across + .01f && wordsNeed.y <= UiSkin.LinesTall(jobText, MostWordLines, UiSkin.LabelFit) + .01f)
                h = Mathf.Ceil(-WordsTop + wordsNeed.y + FootHeight);
        }
        needs = new Vector2(w, h);
        return needs;
    }

    // After the repair has gone back: the drink they still wait for, in a drink docket's own words (Job.Subject over
    // Job.Detail: "Latte" over "to make"), or "" when nothing more is owed.
    private string DrinkStillOwed()
    {
        DrinkDefinition drink = Target != null && Target.HasDrinkOrder ? Target.WantedDrink : null;
        if (drink == null || string.IsNullOrWhiteSpace(drink.drinkName)) return "";
        var owed = new Job { kind = JobKind.Drink, drink = drink };
        return owed.Subject + "\n" + owed.Detail;
    }

    // The tab's lines: the device and the fault as a sentence ("Dirty lens and film path"); a drink job's subject and detail
    // (CustomerBrain.TabLines).
    private string Lines()
    {
        Job record = Target.Record;
        if (record == null) return "";
        if (record.kind == JobKind.Drink) return Target.TabLines;
        return SentenceCase(record.faultDescription);
    }

    /// <summary>A Title Case label as a sentence: "Dirty Lens and Film Path" is "Dirty lens and film path" (the words a person
    /// keeps capitalised, like USB, stay).</summary>
    public static string SentenceCase(string label)
    {
        if (string.IsNullOrWhiteSpace(label)) return "";
        string s = ReputationRules.InSentence(label.Trim());
        return s.Length > 0 ? char.ToUpperInvariant(s[0]) + s.Substring(1) : s;
    }

    /// <summary>The drink's icon + its name (19 Oct 2026, her: "it needs to be bigger, huh? With images?"); the plain
    /// "+ Latte" where the icon sheet isn't there. (The drinks machine's line and the details still use it.)</summary>
    public static string DrinkLine(DrinkDefinition drink)
    {
        if (drink == null) return "";
        string icon = PadInput.Icon(DrinkIconName(drink), "");
        return (icon.Length > 0 ? icon + " " : "+ ") + drink.drinkName;
    }

    /// <summary>The icon sheet's name for a drink, from its name: drink_latte, drink_coffee, drink_tea, drink_espresso,
    /// drink_hotchocolate, drink_americano ("" for a drink the sheet doesn't know).</summary>
    public static string DrinkIconName(DrinkDefinition drink)
    {
        if (drink == null || string.IsNullOrEmpty(drink.drinkName)) return "";
        string n = drink.drinkName.ToLowerInvariant().Replace(" ", "");
        if (n.Contains("latte")) return "drink_latte";
        if (n.Contains("espresso")) return "drink_espresso";
        if (n.Contains("americano")) return "drink_americano";
        if (n.Contains("chocolate") || n.Contains("cocoa")) return "drink_hotchocolate";
        if (n.Contains("tea")) return "drink_tea";
        if (n.Contains("coffee")) return "drink_coffee";
        return "";
    }

    // ---------- the three forms ----------

    private void ConfigureLayout()
    {
        EnsureBuilt();
        if (form == laidOut && Mathf.Approximately(cardWidth, laidOutWidth) && Mathf.Approximately(cardHeight, laidOutHeight)) return;
        laidOut = form;
        laidOutWidth = cardWidth;
        laidOutHeight = cardHeight;   // 16 Nov 2026: a docket grown for its words lays out again (its foot, the words' box)
        bool chip = form == Form.Chip, wide = form == Form.Wide;
        float ringSize = chip ? ChipRingSize : RingSize, faceSize = chip ? ChipFaceSize : FaceSize;
        // The ring and the face.
        Vector2 ringAt = chip ? new Vector2(4f, -4f) : wide ? new Vector2(10f, -10f) : new Vector2((cardWidth - ringSize) * .5f, -8f);
        Place(ring, ringAt, new Vector2(ringSize, ringSize));
        Place(ringTrack.rectTransform, Vector2.zero, new Vector2(ringSize, ringSize));
        Place(portraitFrame.rectTransform, new Vector2((ringSize - faceSize) * .5f, -(ringSize - faceSize) * .5f), new Vector2(faceSize, faceSize));
        Place(portrait.rectTransform, Vector2.zero, new Vector2(faceSize, faceSize));
        Place(portraitInitial.rectTransform, Vector2.zero, new Vector2(faceSize, faceSize));
        portraitInitial.fontSize = UiSkin.Hud(chip ? 22f : 24f);   // 26 Oct 2026 (his Mac): 24 on the dockets; (Readability) 22 on the bench's chip, was 17
        // The foot, the tape.
        Place(foot.rectTransform, new Vector2(0f, -(cardHeight - FootHeight)), new Vector2(cardWidth, FootHeight));
        foot.gameObject.SetActive(!chip);
        Place(tape.rectTransform, chip ? new Vector2(cardWidth - 52f, 9f) : new Vector2(8f, 7f), new Vector2(40f, 13f));
        tape.rectTransform.localRotation = Quaternion.Euler(0f, 0f, chip ? -7f : -7f);
        // The name. 16 Nov 2026 (EVERY LINE WHOLE, the header): its box holds one line at 26 (30 tall; one line is 29.0), it is
        // drawn whole, never ended with an ellipsis, and FitTexts keeps it in its box (stepping down to LabelFit, else absent).
        if (slotText != null)
        {
            slotText.gameObject.SetActive(!chip);
            slotText.enableAutoSizing = false;
            slotText.fontSize = UiSkin.Hud(wide ? NameSize : NarrowNameSize);
            slotText.color = Ink;
            slotText.overflowMode = TextOverflowModes.Overflow;
            slotText.textWrappingMode = TextWrappingModes.NoWrap;
            slotText.margin = Vector4.zero;
            slotText.alignment = wide ? TextAlignmentOptions.MidlineLeft : TextAlignmentOptions.Center;
            slotText.raycastTarget = false;
            Place(slotText.rectTransform, wide ? new Vector2(WideRowX, WideNameTop) : new Vector2(NarrowNameInset, NarrowNameTop),
                new Vector2(wide ? cardWidth - (WideRowX + 10f) : cardWidth - 2f * NarrowNameInset, NameBoxHeight));
        }
        // The fault's words (wide only). 16 Nov 2026 (EVERY LINE WHOLE): from 76 down to the paper's foot (58 tall on a 144
        // docket: two lines at 26 need 57.4; it was 54 from 80 down), drawn whole and fitted by FitTexts.
        if (jobText != null)
        {
            jobText.gameObject.SetActive(wide);
            jobText.enableAutoSizing = false;
            jobText.fontSize = UiSkin.Hud(FaultSize);
            jobText.color = Ink;
            jobText.fontStyle = UiSkin.SemiBold;
            jobText.lineSpacing = -6f;
            jobText.overflowMode = TextOverflowModes.Overflow;
            jobText.textWrappingMode = TextWrappingModes.Normal;
            jobText.margin = Vector4.zero;
            jobText.alignment = TextAlignmentOptions.TopLeft;
            jobText.raycastTarget = false;
            Place(jobText.rectTransform, new Vector2(WordsInset, WordsTop),
                new Vector2(cardWidth - 2f * WordsInset, Mathf.Max(0f, cardHeight - FootHeight + WordsTop)));
        }
        // The icons row (2 Nov 2026: 44 px under the name on the wide docket; since 16 Nov from 32 px down, its foot at 76, where
        // the words' box starts, its tallest letter 3.6 under it; the size each frame is RefreshItems', which also places the clock).
        float iconSize = chip ? ChipIconSize : IconSize, gap = RowGap(form);
        Place(iconsRow, chip ? new Vector2(ringSize + 10f, -(cardHeight - iconSize) * .5f) : wide ? new Vector2(WideRowX, WideRowY) : new Vector2(4f, NarrowRowY),
            new Vector2(RowRoom(form, cardWidth), iconSize));
        for (int i = 0; i < itemIcons.Length; i++)
        {
            Place(itemIcons[i].rectTransform, new Vector2(i * (iconSize + gap), 0f), new Vector2(iconSize, iconSize));
            Place(itemInitials[i].rectTransform, Vector2.zero, new Vector2(iconSize, iconSize));
            itemInitials[i].fontSize = UiSkin.Hud(22f);   // 26 Oct 2026 (Readability): was 16 on a chip, 20 on a docket (the HUD lab's floor is 21.5)
        }
        // The support call's band. 16 Nov 2026 (EVERY LINE WHOLE): its words by the same rule (FitCall), in boxes that hold a
        // line at 26: on the chip the band is the chip's height (its seconds' box was 20 tall and drew nothing at the label
        // size); on the wide docket it takes the words' place, its state over its seconds, two lines (side by side, "Answer now"
        // had 86 px and read "Answer…" before and since the UI pass); on the narrow docket the seconds, or nothing (the phone's
        // own picture says the call's phase: "Return phone" is no narrow docket's width).
        if (callLine != null)
        {
            if (chip)
            {
                Place(callLine, new Vector2(ringSize + 8f, -2f), new Vector2(cardWidth - ringSize - 14f, cardHeight - 4f));
                callIcon.rectTransform.anchoredPosition = new Vector2(12f, -(cardHeight - 4f) * .5f); callIcon.rectTransform.sizeDelta = new Vector2(20f, 20f);
                callState.gameObject.SetActive(false);
                Place(callSeconds.rectTransform, new Vector2(26f, 0f), new Vector2(cardWidth - ringSize - 44f, cardHeight - 4f));
                callSeconds.alignment = TextAlignmentOptions.MidlineLeft;
            }
            else if (wide)
            {
                float room = Mathf.Max(0f, cardHeight - FootHeight + WordsTop), band = cardWidth - 8f;   // 58: two lines, each fitted
                Place(callLine, new Vector2(4f, WordsTop), new Vector2(band, room));
                callIcon.rectTransform.anchoredPosition = new Vector2(18f, -room * .25f); callIcon.rectTransform.sizeDelta = new Vector2(28f, 28f);
                callState.gameObject.SetActive(true);
                Place(callState.rectTransform, new Vector2(36f, 0f), new Vector2(band - 40f, room * .5f));
                Place(callSeconds.rectTransform, new Vector2(36f, -room * .5f), new Vector2(band - 40f, room * .5f));
                callSeconds.alignment = TextAlignmentOptions.MidlineLeft;
            }
            else
            {
                Place(callLine, new Vector2(4f, -90f), new Vector2(cardWidth - 8f, 36f));
                callIcon.rectTransform.anchoredPosition = new Vector2(18f, -18f); callIcon.rectTransform.sizeDelta = new Vector2(28f, 28f);
                callState.gameObject.SetActive(false);
                Place(callSeconds.rectTransform, new Vector2(36f, -2f), new Vector2(cardWidth - 44f, 32f));
                callSeconds.alignment = TextAlignmentOptions.MidlineLeft;
            }
            callFor = null;   // its words are fitted again in the new boxes
        }
        fitName = null;   // and the name and the words in theirs (FitTexts)
        FitTexts(form == Form.Wide ? WideWords(Target != null ? Target.ActiveJob as HoldCallJob : null) : "");
    }

    // 16 Nov 2026 (EVERY LINE WHOLE): the call band's words, whole or absent, as the docket's own are (FitTexts); fitted again only
    // when a word or a box changes (its seconds once a second).
    private string callFor;
    private Vector4 callBoxes;

    private void FitCall(string state, string seconds)
    {
        if (callState == null || callSeconds == null) return;
        var boxes = new Vector4(callState.rectTransform.sizeDelta.x, callState.rectTransform.sizeDelta.y,
                                callSeconds.rectTransform.sizeDelta.x, callSeconds.rectTransform.sizeDelta.y);
        string key = state + "\n" + seconds;
        if (key == callFor && boxes == callBoxes) return;
        callFor = key;
        callBoxes = boxes;
        if (!callState.gameObject.activeSelf) callState.text = state;   // read by the checks on any form
        else if (!UiSkin.FitWhole(callState, state, boxes.x, boxes.y, UiSkin.Hud(24f), UiSkin.LabelFit, out _)) callState.text = "";
        if (!UiSkin.FitWhole(callSeconds, seconds, boxes.z, boxes.w, UiSkin.Hud(24f), UiSkin.LabelFit, out _)) callSeconds.text = "";
    }

    public void SetCardSize(float width, float height)
    {
        float nextWidth = form == Form.Chip ? width : Mathf.Max(NarrowWidth, width), nextHeight = form == Form.Chip ? height : Mathf.Max(Height, height);
        if (Mathf.Approximately(cardWidth, nextWidth) && Mathf.Approximately(cardHeight, nextHeight)) return;
        cardWidth = nextWidth; cardHeight = nextHeight;
        ConfigureLayout();
        Refresh();
    }

    private void BuildCallLine()
    {
        Image callBand = RepairOverlayUI.Panel("Support call obligation", transform, new Vector2(12f, -82f), new Vector2(cardWidth - 24f, 36f), UiSkin.Band);
        UiSkin.Round(callBand, 8f);
        callLine = callBand.rectTransform;
        var rect = RepairOverlayUI.Rect("Phone", callLine, new Vector2(0, 1), new Vector2(.5f, .5f), new Vector2(18f, -18f), new Vector2(28f, 28f));
        callIcon = rect.gameObject.AddComponent<SupportCallIcon>(); callIcon.raycastTarget = false;
        callState = RepairOverlayUI.Text("Call state", callLine, new Vector2(38f, -2f), new Vector2(cardWidth - 150f, 32f), 22, Color.white);
        callState.fontStyle = FontStyles.Bold;
        callSeconds = RepairOverlayUI.Text("Countdown", callLine, new Vector2(cardWidth - 110f, -2f), new Vector2(86f, 32f), 22, UiSkin.BandFaint);
        callSeconds.fontStyle = FontStyles.Bold;
        callState.textWrappingMode = callSeconds.textWrappingMode = TextWrappingModes.NoWrap;
        // 26 Oct 2026 (Readability): 16-22 to 22-24. 16 Nov 2026 (EVERY LINE WHOLE): fitted by FitCall, 26 down to LabelFit, drawn
        // whole (no ellipsis), no auto size of their own.
        foreach (TMP_Text t in new[] { callState, callSeconds })
        {
            t.enableAutoSizing = false;
            t.fontSize = UiSkin.Hud(24f);
            t.overflowMode = TextOverflowModes.Overflow;
            t.margin = Vector4.zero;
        }
        UiSkin.UseFont(callState);
        UiSkin.UseFont(callSeconds);
        laidOut = (Form)(-1);
        ConfigureLayout();
    }

    private void RefreshDetails(HoldCallJob call)
    {
        if (detailPanel == null)
        {
            Image detailBand = RepairOverlayUI.Panel("Full ticket details", transform, Vector2.zero, new Vector2(320, 80), UiSkin.Band);
            UiSkin.Round(detailBand, UiSkin.Radius);
            detailPanel = detailBand.rectTransform;
            detailText = RepairOverlayUI.Text("Full task text", detailPanel, new Vector2(12, -10), new Vector2(296, 60), 22, UiSkin.BandText);
            detailText.textWrappingMode = TextWrappingModes.Normal;
            detailText.richText = true;
            detailText.alignment = TextAlignmentOptions.TopLeft;
            UiSkin.UseFont(detailText);
            // Draw above neighbours without a raycaster or input capture.
            var layer = detailPanel.gameObject.AddComponent<Canvas>();
            var parentCanvas = GetComponentInParent<Canvas>();
            layer.overrideSorting = true;
            layer.sortingOrder = parentCanvas != null ? parentCanvas.sortingOrder + 1 : 1;
        }
        detailPanel.gameObject.SetActive(true);
        // The whole job in words: the name, the device and the fault (as a sentence) and the drink; a call's state.
        bool delivered = Target.Record != null && Target.Record.kind == JobKind.Repair && Target.ActiveJob == null;
        string obligations = delivered ? "" : FullLines();
        if (Target.HasDrinkOrder && Target.WantedDrink != null && (delivered || Target.Record == null || Target.Record.kind == JobKind.Repair))
            obligations += (obligations.Length > 0 ? "\n" : "") + "+ " + Target.WantedDrink.drinkName;
        detailText.text = Target.CustomerName + "\n" + obligations
            + (call != null ? "\n" + callState.text + " · " + callSeconds.text : "");
        float height = detailText.GetPreferredValues(detailText.text, 296, 0).y + 20;
        Place(detailPanel, new Vector2((cardWidth - 320) * .5f, -cardHeight - 5), new Vector2(320, height));
        Place(detailText.rectTransform, new Vector2(12, -10), new Vector2(296, height - 20));
        KeepDetailsOnCanvas();
    }

    // The details' words: the device and its fault; a drink job's subject and detail.
    private string FullLines()
    {
        Job record = Target.Record;
        if (record == null) return "";
        if (record.kind == JobKind.Drink) return Target.TabLines;
        return record.deviceName + "\n" + SentenceCase(record.faultDescription);
    }

    private void KeepDetailsOnCanvas()
    {
        var canvas = GetComponentInParent<Canvas>();
        var canvasRect = canvas != null ? canvas.rootCanvas.transform as RectTransform : null;
        if (canvasRect == null) return;
        Bounds bounds = RectTransformUtility.CalculateRelativeRectTransformBounds(canvasRect, detailPanel);
        Rect safe = canvasRect.rect;
        float dx = bounds.min.x < safe.xMin + 8 ? safe.xMin + 8 - bounds.min.x
            : bounds.max.x > safe.xMax - 8 ? safe.xMax - 8 - bounds.max.x : 0;
        float dy = bounds.min.y < safe.yMin + 8 ? safe.yMin + 8 - bounds.min.y : 0;
        detailPanel.position += canvasRect.TransformVector(new Vector3(dx, dy, 0));
    }

    public void OnPointerEnter(PointerEventData eventData) => pointerOver = true;
    public void OnPointerExit(PointerEventData eventData)
    {
        pointerOver = false;
        if (detailPanel != null) detailPanel.gameObject.SetActive(false);
    }
    private void OnDisable()
    {
        pointerOver = false;
        if (detailPanel != null) detailPanel.gameObject.SetActive(false);
    }
    private static void Place(RectTransform rect, Vector2 position, Vector2 size)
    {
        rect.anchorMin = rect.anchorMax = new Vector2(0, 1); rect.pivot = new Vector2(0, 1);
        rect.anchoredPosition = position; rect.sizeDelta = size;
    }
}
