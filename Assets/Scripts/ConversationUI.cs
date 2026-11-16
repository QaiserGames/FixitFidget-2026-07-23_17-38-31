using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

// ---------------------------------------------------------------------------
// THE CONVERSATION ON SCREEN (the dialogue pass, claude/dialogue-skyrim-proposal.md)
//
// Talking feels like Skyrim rather than a novel:
//   * what they say is a subtitle under their face, the whole line at once (no letters typing out);
//   * a speech of several lines (a "\n" between them) plays one line after another, at reading pace,
//     one line on screen at a time (19 Oct 2026, below);
//   * after a short listening beat Ace's replies appear (ConversationController builds them; each is drawn on a row of its
//     own, with the keys' hint line in optionsText);
//   * E (SkipReveal) brings the next line up at once, and on the last line ends the beat: the first press never
//     answers, which keeps "dialogue gates the decision".
//
// ONE LINE AT A TIME (19 Oct 2026, playtest 7). His girlfriend is dyslexic: "sometimes when she speaks, it's like double
// text." The earlier lines used to stay on screen dimmed above the new one; now only the line being said is on screen, and E
// steps to the next line rather than showing them all at once, so nothing is skipped unread. And the line waits for the
// camera: the reviewers saw a request and the replies up while the conversation camera was still over the roof, so their line
// (and so the replies) holds until the brain's blend has landed, 0.8 s at the most (HoldForCamera); an E cuts the wait.
//
// ONE PANEL AT THE BOTTOM (7 Nov 2026, Round 5; his D8 A of 1 Nov). His words, 1 Nov (N011, F0126): "Genuinely not liking how
// the dialogue looks, but it's fine"; and 6 Nov (M05), Grace's camera: "the dialogue feels weird." He didn't say what. Our
// reading (the 1 Nov plan, Theme 14): the eye had three places to look, her face in the middle, her line in a caption bar at
// the bottom, Ace's replies in a box at the top right (the 12 Oct column beside her face), and Ace's own head filled the left
// third. Coffee Talk's visual-novel box (portrait, name, line, in one place) is the look that sells in our lane, and for a pad
// and a dyslexic reader one place beats three. So everything said is in one panel along the bottom of the screen, on the
// skin's dark band:
//   * their PORTRAIT on the left: a disc in their own colour with their initial (a letter disc) until there is art; a portrait
//     sprite, once a profile has one, sits inside the same disc;
//   * their NAME (with how they feel when it isn't plain: "Grace · Concerned", the old box's mood word), 26 px bold, their
//     colour lifted toward white; under it their LINE, 26 px bold, cream, left-aligned and ragged (the BDA guide's), wrapping
//     inside the panel;
//   * Ace's REPLIES stacked under the line, one row each, the highlighted one on a lit plate in the brand's light green with ►
//     and its button's glyph (the turn-away row wears its own: ConversationController.Render); the keys' line at the panel's
//     foot on the right ("✕ Choose   ○ Step away").
// The panel is as tall as what is said now, and its top stands where the whole panel's top will once the replies are up
// (ExpectReplies: the controller says how many it will offer; the whole panel's foot is on the safe margin, 5% of the
// screen): the replies and the keys' line come up UNDER the line, so nothing the reader is reading moves (15 Nov 2026, the
// UI pass; before it the box was drawn at its whole height from the first word, 17% of the screen for one line).
// SIZES SINCE 15 NOV 2026: the line and the replies are UiSkin.Speech (30 px at Medium on a 1080p screen, the plates' size),
// semibold; the name is UiSkin.SpeechName, bold. Where the lines below say "26 px", read those.
// The face stays where the conversation's camera holds it, a little above the middle, clear over
// the panel. "26 px" is to the em on a 1080p screen (the house's measure): on a screen whose canvas comes out smaller than
// that (a 16:10 Mac at match 0.5: 0.95), the sizes grow by as much (PxScale), so the words never read under it.
// With Settings' dyslexia-friendly text on, the name, the line and the replies take the reading set (UiSkin.Reading: Open Sans,
// the BDA guide's letter, word and line spacing); the panel lays out again for it at once.
// The 12 Oct column's numbers stay public: the straight-face meter (StraightFaceUI) still sits where the replies stood.
// The UI skin (playtest 3, session 3): the skin's lettering and its one shadow, the band in the phone's warm ink.
// ---------------------------------------------------------------------------
public class ConversationUI : MonoBehaviour
{
    [SerializeField] private CanvasGroup group;
    [SerializeField] private Image portrait;
    [SerializeField] private Sprite defaultPortrait;      // silhouette for walk-ins
    [SerializeField] private TMP_Text nameText;
    [SerializeField] private TMP_Text dialogueText;
    [SerializeField] private TMP_Text optionsText;
    [SerializeField] private float fadeSpeed = 8f;
    [Tooltip("How fast a player reads, in characters a second: how long a line of a longer speech stays " +
             "before the next one comes up (E moves on at once).")]
    [SerializeField] private float readingSpeed = 18f;
    [Tooltip("The pause after their last line before Ace's replies appear, shortest and longest (seconds). " +
             "Longer lines get the longer pause.")]
    [SerializeField] private Vector2 listenBeat = new Vector2(.35f, 1f);

    private bool visible;
    private string speaker = "";
    private string mood = "";
    private Color tint = Color.white;
    private bool realPortrait;
    private bool humanLayout;
    private Vector2 savedOptionsSize, savedOptionsPosition, savedDialoguePosition;

    // The speech on screen: its lines, how many are showing, and when the next one comes up.
    private string[] beats = new string[0];
    private int shown;
    private float nextAt = -1f;
    private float listenUntil;

    // The line waits for the conversation camera to land (see the header): at least this long after it was set (the brain
    // begins its blend in its own LateUpdate), at most this long.
    private const float HoldLeast = .15f, HoldMost = .8f;
    private bool holding;
    private float holdSince;
    private Unity.Cinemachine.CinemachineBrain brain;
    private bool brainLooked;

    /// <summary>Their line is waiting for the camera to land (labs).</summary>
    public bool HoldingForCamera => holding;

    /// <summary>
    /// The controller waits on this before offering replies: every line has been shown and the
    /// listening beat is over (or E cut it short).
    /// </summary>
    public bool LineFinished { get; private set; } = true;

    /// <summary>Everything the current speech says, one line per beat, plain text (reports and checks).</summary>
    public string Line { get; private set; } = "";

    /// <summary>How many of its lines are on screen so far.</summary>
    public int LinesShown => beats.Length == 0 ? 0 : shown + 1;

    /// <summary>How many lines the current speech has.</summary>
    public int LineCount => beats.Length;

    private void Awake()
    {
        if (group != null)
        {
            group.alpha = 0f;
            group.blocksRaycasts = false;
        }
        Look();
    }

    private void Update()
    {
        if (DayClock.Instance != null && DayClock.Instance.DayOver)
        {
            HideImmediately();
            return;
        }
        TickLine();
        if (group == null) return;
        group.alpha = Mathf.MoveTowards(group.alpha, visible ? 1f : 0f, fadeSpeed * Time.deltaTime);
    }

    public void Show(string who, Color tint, Sprite face)
    {
        visible = true;
        speaker = who ?? "";
        mood = "";
        expectedRows = 0;
        this.tint = tint;

        if (nameText != null)
            // Their colour, lifted toward white so it reads on the dark band (a theme colour can be deep).
            nameText.color = Color.Lerp(tint, Color.white, .35f);

        SetPortrait(face, PortraitExpression.Neutral);
        RefreshNameCard();
        DressDisc();

        SetOptions("");
    }

    /// <summary>
    /// How they look now: a real portrait (when there is art for them) sits inside their disc; otherwise the disc shows their
    /// initial, and the name says how they feel when it isn't plain ("Concerned"), as the old box's mood word did.
    /// </summary>
    public void SetPortrait(Sprite face, PortraitExpression expression)
    {
        string feeling = expression switch
        {
            PortraitExpression.Happy => "Pleased",
            PortraitExpression.Worried => "Concerned",
            PortraitExpression.Impatient => "Impatient",
            PortraitExpression.Surprised => "Surprised",
            _ => ""
        };
        if (feeling != mood) { mood = feeling; RefreshNameCard(); }
        if (portrait == null) return;
        // 7 Nov 2026 (one panel, D8 A: "a letter disc until the portraits come"): only a face drawn for them goes in the disc;
        // the walk-ins' silhouette (Default Portrait) isn't one, so a walk-in shows their initial too.
        // 16 Nov 2026 (round 1; the ledger's hole 7: Grace was a gold "G" here while her ticket wore her picture): the one answer
        // the ticket's ring asks too (NotePhotos.PersonPicture): their profile's face, else the notebook's picture of them (Grace,
        // the Officer), else nothing and their initial, as before.
        Sprite chosen = NotePhotos.PersonPicture(speaker, face != null && face != defaultPortrait ? face : null);
        if (portrait.sprite != chosen) portrait.sprite = chosen;
        portrait.preserveAspect = true;
        portrait.color = Color.white;
        bool real = chosen != null;
        if (portrait.enabled != real) portrait.enabled = real;
        if (real != realPortrait) { realPortrait = real; DressDisc(); }
    }

    public void Hide()
    {
        SetHumanLayout(false);
        SetReplies(null, -1, "");
        visible = false;
        nextAt = -1f;
        holding = false;
        expectedRows = 0;
        LineFinished = true;
        if (DayClock.Instance != null && DayClock.Instance.DayOver && group != null)
            group.alpha = 0f;
    }

    public void HideImmediately()
    {
        Hide();
        if (group != null)
        {
            group.alpha = 0f;
            group.blocksRaycasts = false;
        }
        SetOptions("");
    }

    /// <summary>
    /// What they say now. A "\n" separates its lines: the first shows at once, the rest follow at
    /// reading pace (E: all at once), and then the listening beat runs before LineFinished.
    /// A new speech offers no replies until the controller says it will (ExpectReplies).
    /// </summary>
    public void SetLine(string line)
    {
        beats = Split(line);
        Line = string.Join("\n", beats);
        shown = 0;
        nextAt = -1f;
        expectedRows = 0;
        if (dialogueText == null) { LineFinished = true; return; }
        if (beats.Length == 0)
        {
            dialogueText.text = "";
            holding = false;
            LineFinished = true;
            LayOut();
            return;
        }
        LineFinished = false;
        // The line waits for the camera (the header): nothing drawn until it lands, or HoldMost.
        holding = true;
        holdSince = Time.time;
        dialogueText.text = "";
        LayOut();
    }

    /// <summary>
    /// 7 Nov 2026 (one panel): how many replies the controller will offer once this speech is heard; their rows are kept free
    /// from the line's first frame, so nothing the reader is reading moves when they come up (0 for a closing line).
    /// </summary>
    public void ExpectReplies(int count)
    {
        int rows = Mathf.Clamp(count, 0, MaxRows);
        if (rows == expectedRows) return;
        expectedRows = rows;
        LayOut();
    }

    // The camera has landed: the brain isn't blending (a brain is looked for once, on the main camera).
    private bool CameraLanded()
    {
        if (!brainLooked)
        {
            brainLooked = true;
            Camera main = Camera.main;
            brain = main != null ? main.GetComponent<Unity.Cinemachine.CinemachineBrain>() : null;
        }
        return brain == null || !brain.IsBlending;
    }

    // Ends the wait for the camera and starts the first line's beat.
    private void EndHold()
    {
        holding = false;
        StartBeat();
    }

    /// <summary>Only a hint line where the replies go (no replies), or "" for nothing there.</summary>
    public void SetOptions(string text) => SetReplies(null, -1, text);

    /// <summary>
    /// Ace's replies, a row each under their line (<paramref name="rows"/> in rich text, as ConversationController draws
    /// them; null or empty: none), <paramref name="highlighted"/> lit (-1: none), and <paramref name="footer"/> (the keys'
    /// hint line) at the panel's foot.
    /// </summary>
    public void SetReplies(IReadOnlyList<string> rows, int highlighted, string footer)
    {
        int count = rows != null ? Mathf.Min(rows.Count, MaxRows) : 0;
        footer ??= "";
        bool same = count == shownRows.Count && highlighted == shownLit && footer == shownFooter
            && (optionsText == null || optionsText.text == footer);
        for (int i = 0; same && i < count; i++) same = rows[i] == shownRows[i];
        if (same) return;
        shownRows.Clear();
        for (int i = 0; i < count; i++) shownRows.Add(rows[i] ?? "");
        shownLit = highlighted;
        shownFooter = footer;
        if (optionsText != null && optionsText.text != footer) optionsText.text = footer;
        LayOut();
    }

    // Reserve space for three short choices, then restore the authored intake
    // layout exactly. No scene/prefab UI changes or portrait assets required.
    // (7 Nov 2026: the one panel lays its texts out itself every time they change, so this only matters on a panel that was
    // never laid out, as the Human check's bare one; kept exactly so that check still holds.)
    public void SetHumanLayout(bool on)
    {
        if (on == humanLayout || optionsText == null || dialogueText == null) return;
        RectTransform choices = optionsText.rectTransform;
        RectTransform line = dialogueText.rectTransform;
        if (on)
        {
            savedOptionsSize = choices.sizeDelta;
            savedOptionsPosition = choices.anchoredPosition;
            savedDialoguePosition = line.anchoredPosition;
            choices.sizeDelta = new Vector2(savedOptionsSize.x, Mathf.Max(140f, savedOptionsSize.y));
            choices.anchoredPosition = savedOptionsPosition + Vector2.down * 28f;
            line.anchoredPosition = savedDialoguePosition + Vector2.up * 56f;
        }
        else
        {
            choices.sizeDelta = savedOptionsSize;
            choices.anchoredPosition = savedOptionsPosition;
            line.anchoredPosition = savedDialoguePosition;
        }
        humanLayout = on;
    }

    /// <summary>
    /// E while they're talking: the next line at once (one line at a time, so nothing is skipped unread); on the last line
    /// the listening beat is over, so the replies come up. It never answers anything itself.
    /// </summary>
    public void SkipReveal()
    {
        if (LineFinished) return;
        if (holding)
        {
            // A press while the line waits for the camera: the line now; on a one-line speech the beat is over too (the quick
            // second E of playtest 4 still brings the replies up at once).
            EndHold();
            if (beats.Length <= 1) { nextAt = -1f; LineFinished = true; }
            return;
        }
        nextAt = -1f;
        if (beats.Length > 0 && shown < beats.Length - 1)
        {
            shown++;
            Render();
            bool last = shown >= beats.Length - 1;
            if (!last) nextAt = Time.time + ReadTime(beats[shown]);
            else listenUntil = Time.time + ListenBeat(beats[shown]);
            return;
        }
        LineFinished = true;
    }

    // ---------- the speech, line by line ----------

    private void StartBeat()
    {
        Render();
        bool last = shown >= beats.Length - 1;
        if (last)
        {
            nextAt = -1f;
            listenUntil = Time.time + ListenBeat(beats[shown]);
        }
        else nextAt = Time.time + ReadTime(beats[shown]);
    }

    private void TickLine()
    {
        if (LineFinished || beats.Length == 0) return;
        if (holding)
        {
            float waited = Time.time - holdSince;
            if (waited >= HoldMost || waited >= HoldLeast && CameraLanded()) EndHold();
            return;
        }
        if (nextAt >= 0f)
        {
            if (Time.time < nextAt) return;
            shown++;
            StartBeat();
        }
        else if (Time.time >= listenUntil) LineFinished = true;
    }

    // The line being said, alone (19 Oct 2026: one line at a time), in the panel.
    private void Render()
    {
        if (dialogueText == null) return;
        dialogueText.text = shown >= 0 && shown < beats.Length ? beats[shown] : "";
        dialogueText.maxVisibleCharacters = 99999;
        LayOut();
    }

    private float ReadTime(string beat) =>
        Mathf.Clamp(.6f + (beat ?? "").Length / Mathf.Max(1f, readingSpeed), 1.4f, 4.5f);

    private float ListenBeat(string beat) =>
        Mathf.Clamp(.25f + (beat ?? "").Length / 100f, Mathf.Min(listenBeat.x, listenBeat.y), Mathf.Max(listenBeat.x, listenBeat.y));

    private static string[] Split(string line)
    {
        if (string.IsNullOrWhiteSpace(line)) return new string[0];
        string[] parts = line.Replace("\r", "").Split('\n');
        int count = 0;
        foreach (string part in parts) if (!string.IsNullOrWhiteSpace(part)) count++;
        var result = new string[count];
        count = 0;
        foreach (string part in parts) if (!string.IsNullOrWhiteSpace(part)) result[count++] = part.Trim();
        return result;
    }

    // ================================================================== the look: one panel at the bottom (7 Nov 2026; the header)

    // Reference pixels (the HUD canvas is 1920 x 1080 at 16:9; other shapes keep the height near 1080).
    private const float SafeShare = .05f;          // the margin kept clear at every edge, as a share of the screen
    // 15 Nov 2026 (the UI pass; his note: "it just overall feels big"): the canvas is one of the HUD's now, drawn at the player's
    // UI size (UiSkin.UiScale), so these are canvas units at Large; at Medium the panel is 1000 px wide, its disc 72 and its
    // line 30 px on a 1080p screen. The line is the plates' size (UiSkin.Speech): measured on eight games that sold, dialogue
    // capitals are 21 to 40 px tall at 1080p, and this panel's were 17. About 55 characters a line (the BDA guide's most is 70).
    /// <summary>The widest the panel grows (canvas units).</summary>
    public const float PanelWidest = 1160f;
    private const float PanelNarrowest = 760f;
    private const float PadX = 28f, PadY = 20f;    // inside the panel
    private const float Disc = 84f, DiscGap = 22f; // the portrait disc and the room right of it
    /// <summary>The line's and the replies' size (what is said: UiSkin.Speech, semibold) and the name's (bold).</summary>
    public const float LineSize = UiSkin.Speech, NameSize = UiSkin.SpeechName, ReplySize = UiSkin.Speech;
    /// <summary>The keys' line at the panel's foot.</summary>
    public const float FooterSize = UiSkin.SpeechKeys;
    private const float LetterSize = 42f;          // the initial in the disc
    private const float NameGap = 2f, RuleGap = 12f, RowGap = 4f, RowPadX = 14f, RowPadY = 4f, FooterGap = 10f;
    private const int MaxRows = 4;                 // take it, two things to ask, turn away (ConversationController)

    /// <summary>The replies' left edge, right of the screen's middle (their face), reference pixels: where the 12 Oct column stood.
    /// The straight-face meter takes this place (StraightFaceUI); the replies are in the panel now.</summary>
    public const float ColumnLeft = 160f;
    /// <summary>The 12 Oct column's top, over their face's height, reference pixels (the straight-face meter's).</summary>
    public const float ColumnAboveFace = 34f;

    /// <summary>Where the conversation's camera holds their face: above the screen's middle, as a share of its height.</summary>
    public float FaceAboveMiddle { get; set; } = .07f;

    // The panel and its parts (made while playing; the scene's own texts are moved into it).
    private RectTransform panel, disc, rule;
    private Image discImage;
    private TextMeshProUGUI discLetter;
    private readonly List<RectTransform> rowRects = new();
    private readonly List<Image> rowPlates = new();
    private readonly List<Image> rowEdges = new();
    private readonly List<TMP_Text> rowTexts = new();
    private readonly List<string> shownRows = new();
    private int shownLit = -1;
    private string shownFooter = "";
    private int expectedRows;
    private Vector2 laidOutFor;
    private bool readingWas;

    private static readonly Color PanelColour = new Color(UiSkin.Ink.r, UiSkin.Ink.g, UiSkin.Ink.b, .88f);
    private static readonly Color RowLit = new Color(1f, 1f, 1f, .1f);
    private static readonly Color RuleColour = new Color(UiSkin.BandLine.r, UiSkin.BandLine.g, UiSkin.BandLine.b, 1f);

    /// <summary>One layout of the panel for a screen of some size (canvas units, from that screen's bottom-left corner).</summary>
    public struct Laid
    {
        public Rect panel, disc, name, line, footer;
        public List<Rect> rows;
        public float scale;
    }

    // ---------- what the labs read ----------

    /// <summary>The panel on the screen, in pixels (labs: at the bottom, inside the margins, under the face).</summary>
    public Rect PanelOnScreen => ScreenRect(panel);

    /// <summary>The portrait disc on the screen, in pixels, and the initial drawn in it ("" when a portrait sprite is shown).</summary>
    public Rect DiscOnScreen => ScreenRect(disc);
    public string DiscLetter => discLetter != null && discLetter.gameObject.activeSelf ? discLetter.text : "";
    /// <summary>16 Nov 2026 (labs): the picture drawn in their disc now (NotePhotos.PersonPicture's answer), or null for the letter.</summary>
    public Sprite PortraitShown => portrait != null && portrait.enabled && portrait.gameObject.activeInHierarchy ? portrait.sprite : null;

    /// <summary>The replies' rows on the screen, in pixels (labs: inside the panel, under the line).</summary>
    public List<Rect> ReplyPlatesOnScreen()
    {
        var rects = new List<Rect>();
        for (int i = 0; i < rowRects.Count; i++)
            if (rowRects[i] != null && rowRects[i].gameObject.activeSelf) rects.Add(ScreenRect(rowRects[i]));
        return rects;
    }

    /// <summary>The replies' words as drawn, in pixels (labs).</summary>
    public List<Rect> ReplyWordsOnScreen()
    {
        var rects = new List<Rect>();
        for (int i = 0; i < rowTexts.Count; i++)
            if (rowRects[i] != null && rowRects[i].gameObject.activeSelf) rects.Add(TextOnScreen(rowTexts[i]));
        return rects;
    }

    /// <summary>Their line as drawn, in pixels (labs).</summary>
    public Rect LineOnScreen => TextOnScreen(dialogueText);

    /// <summary>The name card as drawn, in pixels (labs).</summary>
    public Rect NameCardOnScreen => TextOnScreen(nameText);

    /// <summary>The keys' hint line under the replies, in pixels (labs).</summary>
    public Rect FooterOnScreen => TextOnScreen(optionsText);

    /// <summary>What the name card says (labs).</summary>
    public string NameCard => nameText != null ? nameText.text : "";

    /// <summary>The replies' type size and the line's, reference pixels, before PxScale (labs).</summary>
    public Vector2 TypeSizes => new Vector2(ReplySize, LineSize);

    /// <summary>The panel's words are in the reading set now (Settings' dyslexia-friendly text; labs).</summary>
    public bool ReadingSet => readingWas;

    /// <summary>Labs: the panel as it would stand on a screen of <paramref name="size"/> (canvas units), with what it holds now.</summary>
    public Laid PanelIfTheScreenWere(Vector2 size) => Measure(size);

    /// <summary>Labs (the 12 Oct name, kept): the replies' rows as they would stand on a screen of <paramref name="size"/>.</summary>
    public List<Rect> PlatesIfTheScreenWere(Vector2 size) => Measure(size).rows;

    // ---------- building ----------

    private void Look()
    {
        Transform root = group != null ? group.transform : transform;
        if (panel == null)
        {
            panel = new GameObject("Dialogue panel (while playing)", typeof(RectTransform)).GetComponent<RectTransform>();
            panel.SetParent(root, false);
            panel.SetAsFirstSibling();   // under every text of the scene's, which it holds
            panel.anchorMin = panel.anchorMax = new Vector2(.5f, 0f);
            panel.pivot = new Vector2(.5f, 0f);
            UiSkin.Paint(panel, PanelColour, 18f);
            UiSkin.DropShadow(panel, 10f, 5f, .38f);

            disc = Part("Portrait disc", panel);
            discImage = disc.gameObject.AddComponent<Image>();
            discImage.sprite = UiSkin.Circle;
            discImage.raycastTarget = false;
            // A portrait sprite, once there is one, is drawn inside the disc (the disc masks it round).
            disc.gameObject.AddComponent<Mask>().showMaskGraphic = true;
            discLetter = UiSkin.Text("Initial", disc, LetterSize, UiSkin.Ink, TextAlignmentOptions.Center, FontStyles.Bold);
            Fill(discLetter.rectTransform);

            rule = Part("Rule", panel);
            UiSkin.Paint(rule, RuleColour, 0f);
        }
        // 16 Nov 2026 (round 1, ONE PICTURE A PERSON): a picture in the disc whether or not the scene's panel brought one, so a
        // person with a picture of their own always wears it here (NotePhotos.PersonPicture, SetPortrait).
        if (portrait == null && disc != null) portrait = Part("Portrait (while playing)", disc).gameObject.AddComponent<Image>();
        if (portrait != null)
        {
            RectTransform face = portrait.rectTransform;
            face.SetParent(disc, false);
            Fill(face);
            portrait.raycastTarget = false;
            portrait.preserveAspect = true;
            portrait.enabled = false;   // until there is art for someone (SetPortrait)
            face.SetAsFirstSibling();
        }
        if (nameText != null)
        {
            Adopt(nameText.rectTransform);
            nameText.alignment = TextAlignmentOptions.TopLeft;
            nameText.textWrappingMode = TextWrappingModes.NoWrap;
            nameText.overflowMode = TextOverflowModes.Overflow;
            nameText.richText = true;
            nameText.raycastTarget = false;
        }
        if (dialogueText != null)
        {
            Adopt(dialogueText.rectTransform);
            dialogueText.alignment = TextAlignmentOptions.TopLeft;   // left and ragged (the BDA guide's), never centred or justified
            dialogueText.color = UiSkin.BandText;
            dialogueText.textWrappingMode = TextWrappingModes.Normal;
            dialogueText.overflowMode = TextOverflowModes.Overflow;
            dialogueText.richText = true;
            dialogueText.raycastTarget = false;
        }
        if (optionsText != null)
        {
            Adopt(optionsText.rectTransform);
            optionsText.alignment = TextAlignmentOptions.TopRight;
            optionsText.text = "";   // the scene's text says "New Text" (the lab's photo, 12 Oct: it showed in the morning scene)
            UiSkin.UseFont(optionsText);
            optionsText.fontStyle = UiSkin.SemiBold;
            optionsText.richText = true;   // the buttons are icons (ControlHints)
            optionsText.color = UiSkin.BandText;
            optionsText.lineSpacing = 0f;
            optionsText.textWrappingMode = TextWrappingModes.NoWrap;
            optionsText.raycastTarget = false;
        }
        Dress();
        LayOut();
    }

    // A scene text moved into the panel, anchored at its top-left corner (the layout places it from there).
    private void Adopt(RectTransform rect)
    {
        rect.SetParent(panel, false);
        rect.anchorMin = rect.anchorMax = new Vector2(0f, 1f);
        rect.pivot = new Vector2(0f, 1f);
        rect.localScale = Vector3.one;
        rect.localRotation = Quaternion.identity;
    }

    private static RectTransform Part(string name, Transform parent)
    {
        var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = new Vector2(0f, 1f);
        rect.pivot = new Vector2(0f, 1f);
        return rect;
    }

    private static void Fill(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
    }

    private void EnsureRows(int count)
    {
        while (rowRects.Count < count)
        {
            RectTransform row = Part("Reply " + (rowRects.Count + 1), panel);
            Image plate = UiSkin.Paint(row, RowLit, 10f);
            RectTransform edge = new GameObject("Lit edge", typeof(RectTransform)).GetComponent<RectTransform>();
            edge.SetParent(row, false);
            edge.anchorMin = new Vector2(0f, 0f);
            edge.anchorMax = new Vector2(0f, 1f);
            edge.pivot = new Vector2(0f, .5f);
            edge.offsetMin = new Vector2(0f, 5f);
            edge.offsetMax = new Vector2(4f, -5f);
            Image edgeImage = UiSkin.Paint(edge, UiSkin.BrandBright, 2f);
            TextMeshProUGUI text = UiSkin.Text("Words", row, ReplySize, UiSkin.BandText, TextAlignmentOptions.MidlineLeft, UiSkin.SemiBold, true);
            RectTransform words = text.rectTransform;
            words.anchorMin = Vector2.zero;
            words.anchorMax = Vector2.one;
            words.offsetMin = new Vector2(RowPadX, RowPadY);
            words.offsetMax = new Vector2(-RowPadX, -RowPadY);
            text.overflowMode = TextOverflowModes.Overflow;
            rowRects.Add(row);
            rowPlates.Add(plate);
            rowEdges.Add(edgeImage);
            rowTexts.Add(text);
            text.fontSize = ReplySize * PxScale();
            UiSkin.Reading(text, false);
        }
    }

    // The fonts, sizes and the reading set on every text the panel draws (cheap when nothing changed).
    private void Dress()
    {
        float k = PxScale();
        bool reading = UiSkin.ReadingOn;
        if (nameText != null) { nameText.fontSize = NameSize * k; UiSkin.Reading(nameText, true); }
        // 15 Nov 2026: the line in the font's semibold, as the plates' lines are (bold is for names, numbers and buttons).
        if (dialogueText != null) { dialogueText.fontSize = LineSize * k; UiSkin.Reading(dialogueText, false); }
        if (optionsText != null) optionsText.fontSize = FooterSize * k;
        foreach (TMP_Text t in rowTexts) { t.fontSize = ReplySize * k; UiSkin.Reading(t, false); }
        if (discLetter != null) discLetter.fontSize = LetterSize * k;
        readingWas = reading;
    }

    // Their disc: their colour with their initial, or their portrait inside it once there is art.
    private void DressDisc()
    {
        if (discImage == null) return;
        discImage.color = new Color(tint.r, tint.g, tint.b, 1f);
        string initial = string.IsNullOrWhiteSpace(speaker) ? "?" : speaker.Trim().Substring(0, 1).ToUpperInvariant();
        if (discLetter != null)
        {
            discLetter.text = initial;
            // Dark ink on a light colour, cream on a deep one (the contrast is the letter's, whichever the colour).
            float light = .2126f * tint.linear.r + .7152f * tint.linear.g + .0722f * tint.linear.b;
            discLetter.color = light > .18f ? UiSkin.Ink : UiSkin.BandText;
            bool letter = !realPortrait;
            if (discLetter.gameObject.activeSelf != letter) discLetter.gameObject.SetActive(letter);
        }
    }

    private void RefreshNameCard()
    {
        if (nameText == null) return;
        string card = string.IsNullOrEmpty(mood) ? speaker
            : $"{speaker}<color={UiSkin.HexOf(UiSkin.BandFaint)}>  ·  {mood}</color>";
        if (nameText.text != card) { nameText.text = card; LayOut(); }
    }

    private void LateUpdate()
    {
        // A window resized (or the Game view changed shape), or Settings' dyslexia-friendly text turned: lay it out again.
        if (PanelSize() != laidOutFor || UiSkin.ReadingOn != readingWas) { Dress(); LayOut(); }
    }

    private Vector2 PanelSize()
    {
        RectTransform root = (group != null ? group.transform : transform) as RectTransform;
        return root != null && root.rect.size.x > 1f ? root.rect.size : new Vector2(1920f, 1080f);
    }

    // How much bigger than its reference pixels a size must be drawn so it is that many pixels to the em on a 1080p screen of
    // this shape: the canvas's own scale against a 1080p screen's, when it comes out smaller (a 16:10 screen at match 0.5).
    private float PxScale()
    {
        Canvas canvas = GetComponentInParent<Canvas>();
        if (canvas != null) canvas = canvas.rootCanvas;
        if (canvas == null || Screen.height < 2) return 1f;
        // 15 Nov 2026: against a 1080p screen at the player's UI size (the canvas is one of the HUD's: UiSkin.UiScale).
        float perReference = canvas.scaleFactor * 1080f / (Screen.height * Mathf.Max(.5f, UiSkin.UiScale));
        return perReference > .01f && perReference < 1f ? 1f / perReference : 1f;
    }

    private void LayOut()
    {
        if (panel == null) return;
        laidOutFor = PanelSize();
        EnsureRows(shownRows.Count);   // first, so a reply that wraps is measured as it will be drawn
        Laid laid = Measure(laidOutFor);
        // The panel, from the bottom middle of the screen; everything inside it from its top-left corner.
        panel.anchoredPosition = new Vector2(laid.panel.center.x - laidOutFor.x * .5f, laid.panel.yMin);
        panel.sizeDelta = laid.panel.size;
        Place(disc, laid.disc, laid.panel);
        if (nameText != null) Place(nameText.rectTransform, laid.name, laid.panel);
        if (dialogueText != null) Place(dialogueText.rectTransform, laid.line, laid.panel);
        if (optionsText != null)
        {
            Place(optionsText.rectTransform, laid.footer, laid.panel);
            bool any = !string.IsNullOrEmpty(shownFooter);
            if (optionsText.gameObject.activeSelf != any) optionsText.gameObject.SetActive(any);
        }
        int count = shownRows.Count;
        bool rows = laid.rows.Count > 0;
        if (rule != null)
        {
            if (rule.gameObject.activeSelf != rows) rule.gameObject.SetActive(rows);
            if (rows)
            {
                Rect first = laid.rows[0];
                Place(rule, new Rect(laid.line.xMin, first.yMax + RuleGap * .5f, laid.line.width, 2f), laid.panel);
            }
        }
        for (int i = 0; i < rowRects.Count; i++)
        {
            bool on = i < count && i < laid.rows.Count;
            if (rowRects[i].gameObject.activeSelf != on) rowRects[i].gameObject.SetActive(on);
            if (!on) continue;
            Place(rowRects[i], laid.rows[i], laid.panel);
            bool lit = i == shownLit;
            rowPlates[i].color = lit ? RowLit : new Color(0f, 0f, 0f, 0f);
            rowEdges[i].enabled = lit;
            if (rowTexts[i].text != shownRows[i]) rowTexts[i].text = shownRows[i];
        }
    }

    // A rect measured from the screen's bottom-left (canvas units), placed in the panel from its top-left corner.
    private static void Place(RectTransform rect, Rect at, Rect inPanel)
    {
        if (rect == null) return;
        rect.anchoredPosition = new Vector2(at.xMin - inPanel.xMin, at.yMax - inPanel.yMax);
        rect.sizeDelta = at.size;
    }

    // The whole layout for a screen of this size (canvas units): pure, so the labs can ask it for other shapes of screen.
    private Laid Measure(Vector2 size)
    {
        float k = PxScale();
        float safeX = size.x * SafeShare, safeY = size.y * SafeShare;
        // As wide as the guide's line length at 26 px (grown with the words on a screen that draws them bigger), never past the
        // side margins; on a narrow screen it keeps PanelNarrowest if the margins allow it.
        float available = size.x - 2f * safeX;
        float width = Mathf.Min(PanelWidest * k, available);
        if (width < PanelNarrowest) width = Mathf.Min(PanelNarrowest, available);
        float textX = PadX + Disc * k + DiscGap;
        float textWidth = Mathf.Max(120f, width - textX - PadX);

        float nameHeight = Mathf.Ceil(Preferred(nameText, NameText(), textWidth).y);
        nameHeight = Mathf.Max(nameHeight, NameSize * k * 1.3f);
        string said = dialogueText != null ? dialogueText.text : "";
        float lineHeight = string.IsNullOrEmpty(said) ? LineSize * k * 1.32f : Mathf.Ceil(Preferred(dialogueText, said, textWidth).y);

        int count = shownRows.Count;
        int reserved = Mathf.Max(count, expectedRows);
        float oneRow = ReplySize * k * 1.32f + RowPadY * 2f;
        var heights = new float[reserved];
        for (int i = 0; i < reserved; i++)
        {
            // A row's words start where the line's do (its plate reaches RowPadX to their left), so they have the line's width less
            // the plate's right pad.
            float h = oneRow;
            if (i < count && i < rowTexts.Count)
                h = Mathf.Max(oneRow, Mathf.Ceil(Preferred(rowTexts[i], shownRows[i], textWidth - RowPadX).y) + RowPadY * 2f);
            heights[i] = h;
        }
        // 15 Nov 2026 (the UI pass): the panel is as tall as what is said NOW, not as what will be. Its top stands where the
        // whole panel's top will (the replies' rows and the keys' line counted), and it grows downward as they come up: the
        // line being read still never moves (the 1 Nov rule), and one line no longer wears a box made for four.
        float rowsHeight = 0f, shownHeight = 0f;
        for (int i = 0; i < reserved; i++) rowsHeight += heights[i] + (i > 0 ? RowGap : 0f);
        for (int i = 0; i < count; i++) shownHeight += heights[i] + (i > 0 ? RowGap : 0f);
        bool footerNow = !string.IsNullOrEmpty(shownFooter), footerThen = footerNow || reserved > 0;
        float footerHeight = footerThen ? FooterSize * k * 1.45f : 0f;

        float sayHeight = nameHeight + NameGap + lineHeight;
        float contentThen = sayHeight + (reserved > 0 ? RuleGap + rowsHeight : 0f) + (footerThen ? FooterGap + footerHeight : 0f);
        float contentNow = sayHeight + (count > 0 ? RuleGap + shownHeight : 0f) + (footerNow ? FooterGap + footerHeight : 0f);
        float heightThen = Mathf.Ceil(Mathf.Max(Disc * k, contentThen) + 2f * PadY);
        float height = Mathf.Ceil(Mathf.Max(Disc * k, contentNow) + 2f * PadY);
        float left = (size.x - width) * .5f;
        float top = safeY + Mathf.Max(heightThen, height), bottom = top - height;
        var laid = new Laid { scale = k, rows = new List<Rect>() };
        laid.panel = new Rect(left, bottom, width, height);
        laid.disc = new Rect(left + PadX, top - PadY - Disc * k, Disc * k, Disc * k);
        float x = left + textX, y = top - PadY;
        laid.name = new Rect(x, y - nameHeight, textWidth, nameHeight);
        y -= nameHeight + NameGap;
        laid.line = new Rect(x, y - lineHeight, textWidth, lineHeight);
        y -= lineHeight;
        if (reserved > 0) y -= RuleGap;
        for (int i = 0; i < count; i++)
        {
            laid.rows.Add(new Rect(x - RowPadX, y - heights[i], textWidth + RowPadX, heights[i]));
            y -= heights[i] + RowGap;
        }
        laid.footer = new Rect(left + PadX, bottom + PadY, width - 2f * PadX, Mathf.Max(1f, footerHeight));
        return laid;
    }

    private string NameText() => nameText != null ? nameText.text : speaker;

    private static Vector2 Preferred(TMP_Text text, string words, float width)
    {
        if (text == null || string.IsNullOrEmpty(words)) return Vector2.zero;
        return text.GetPreferredValues(words, width, 0f);
    }

    private static Rect ScreenRect(RectTransform rect)
    {
        if (rect == null || !rect.gameObject.activeInHierarchy) return default;
        var corners = new Vector3[4];
        rect.GetWorldCorners(corners);   // a screen-space overlay canvas: world is screen pixels
        return Rect.MinMaxRect(corners[0].x, corners[0].y, corners[2].x, corners[2].y);
    }

    // A text's drawn extent (not its box), in pixels.
    private static Rect TextOnScreen(TMP_Text text)
    {
        if (text == null || !text.isActiveAndEnabled || string.IsNullOrEmpty(text.text)) return default;
        text.ForceMeshUpdate();
        Bounds b = text.textBounds;
        Vector3 a = text.transform.TransformPoint(b.min), c = text.transform.TransformPoint(b.max);
        return Rect.MinMaxRect(Mathf.Min(a.x, c.x), Mathf.Min(a.y, c.y), Mathf.Max(a.x, c.x), Mathf.Max(a.y, c.y));
    }
}
