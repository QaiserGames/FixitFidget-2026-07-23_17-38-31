using System;
using System.Collections.Generic;
using System.Reflection;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// ---------------------------------------------------------------------------
// PINS OVER THE CAFÉ (playtest 4, 10 Oct 2026; the first-hour playtester's #3: "From the default camera, nothing points
// at who or where")
//
// What the overhead camera couldn't say, pinned over the café on a screen of its own, each the same size at any zoom and
// in first person, the way the badges and the barks are pinned (Barks.HeadPointOf for a person, a point for a thing):
//
//   The patience bars   every customer's, while they wait (PatienceBar still says when: shown and hidden exactly as
//                        before). BarWidth x BarHeight at 1080p (one number sets the size: BarScale, below), coloured the
//                        way the ticket's meter is (green, amber, red), with its top just under the head point: a badge
//                        pops up from the head point and a bark sits over it, so neither ever covers the bar. Once their
//                        job is taken, a dot in the job's colour at its left end: the tape on their ticket and the tag on
//                        their device are that colour too (the HUD spec §4). The bar it replaces was a 0.6 x 0.08 m strip
//                        in the world: 23-26 x 3 px from the default camera. Never on the Now card (8 Nov 2026): a bar
//                        whose head is behind the card is drawn just under it.
//   The name             of whoever or whatever E acts on, over them, in the overhead view (FocusNameUI). It used to be a
//                        label fixed under the middle of the screen: "Grace" over the empty floor while she stood at the
//                        counter. It sits above a badge, a bark or a speech bubble over the same head, never on them.
//   (Day 1's pins        a green pin over the thing the guide's card named, and "You" over Ace for his first seconds, by day
//                        and at night, were here from 10 Oct to 8 Nov 2026. They went in Round 6 with every other mark: his
//                        verdict of 7 Nov, "we literally are doing a highlighted circle on everything and it looks so sooo
//                        ugly ... the same instruction said three ways". The floor marker (FloorMarker) says where now, in
//                        the room; the name and the button prompt say what. Nothing else is pinned.)
//
// Sorting order 30: over the HUD (0) and its corners (2), under the night's notebook (40), the recap phone (60), the
// juice (75) and the barks (80). Everything is hidden while the recap has the screen, at night, while a conversation is
// open, while Ace is in a close-up (the bench, the drinks machine, the counter phone): the close-up has its own words; and
// since 12 Oct while the morning's intro plays (DayIntro.Playing, read by name: below).
// Placed just before the canvases are drawn, after every camera has moved (as the barks and the juice are). Built in code
// while playing: nothing in the scene changes.
//
// Run 2 (11 Oct): a pin shows its new words only where it now belongs. When Day 1's step changed, the green pin faded out
// where it was already showing the next step's name (a half-faded "Officer" over the bench; "Walter" over the bench while
// the same name was pinned over Walter at the counter): a pin fading out now keeps its old words.
//
// 12-13 Oct (his playtest 4, the findings doc §4; his answer: "make the patience bar bigger i guess in a sense for it to
// feel right, not too big obviously but enough for it to feel good and look good"): the bar's sizes are one family set by
// one number, BarScale. 1.3 was the findings' pick (72 x 9); photographed over real heads from the game's overhead camera
// on 13 Oct (Logs/UI/day1-guide-2026-10-13_070451), 72 x 9 read as a thin dash and 84 x 10 as a bar, so 1.5 (84 x 10, the
// dot 14, the name 22). His to overrule: this one number.
//
// The bars and the name stay off all night (the night has its own marks).
//
// 2 Nov 2026 (his decision D5: "nothing else bounces"; N014: "not filled with just word vomit"): the name is a label, an icon
// and one word ("Grace", a camera's picture and "Tray"), never a sentence, and it never bobs.
//
// 6 Nov 2026 (Round 3's 3.5): the job's dot is read by colour too (TryGetDotColour): the Day 2 tags lab holds it to the
// ticket's tape and the device's tag.
//
// 8 Nov 2026, after run 1 (Round 6 fix C2; the director's §3a: "The name sits on the person, not above them"; the Day 1 guide's log,
// lines 47 and 51: Grace's name on her patience bar). The name over a head is over the head now, always: its foot HeadGap over the
// head point and over their patience bar and its job dot too (ClearAbove), wherever the bar is drawn. FocusNameUI no longer hangs it
// on the person's chest to clear Ace's head; it may slide it sideways instead (SlideFocus), still over them. From above it names a
// person only (FocusNameUI's header).
// 8 Nov 2026, after run 2 (Round 6 fix C3; the director: "From the roof the guest's name lands on Ace when he stands behind them ...
// The plate must clear both heads"): where the slide can't clear Ace's head, FocusNameUI lowers the name beside the person's head,
// level with it, on the side away from him (DropFocus: how far under its place over the head it is drawn).
// ---------------------------------------------------------------------------
public sealed class UiPins : MonoBehaviour
{
    public const int SortingOrder = 30;

    // ---- sizes (reference pixels, 1920 x 1080) ----
    //
    // THE BAR'S FAMILY: one number. What each scale gives at 1080p:
    //   1.0   bar 56 x 7    dot 10   name 18   (10 Oct)
    //   1.3   bar 72 x 9    dot 12   name 20   (the findings' pick)
    //   1.5   bar 84 x 10   dot 14   name 22
    // The bar is its 10 Oct size times the scale, rounded down to whole pixels (72.8 is 72, so at 1.3 it keeps its 8:1
    // shape). The job's dot and the words over heads grow by as many pixels as the bar grew in height, rounded up to an
    // even number: they keep with the bar, but slower, so the bar is what got bigger and every name over every head doesn't
    // get loud (a name at 1.3 times 18 would be 23 px, bigger than the Day 1 card's own words, 21, and the controls strip's,
    // 19; at 20 it sits with the HUD's reading sizes, beside the payment pop's 20). The gaps the bar is laid out with (under
    // the head point, between the dot and the bar) scale like
    // the bar; the strokes stay hairlines (the dark track's 1 px edge round the fill, the dot's 1.5 px paper rim).
    public const float BarScale = 1.5f;
    const int BaseBarWidth = 56, BaseBarHeight = 7, BaseTagDot = 10, BaseNameSize = 18, BaseGap = 3;
    // How much the dot and the words grow: the bar's growth in height, rounded up to an even number (2 at 1.3, 4 at 1.5).
    const int Grown = ((int)(BaseBarHeight * BarScale) - BaseBarHeight + 1) / 2 * 2;

    /// <summary>The patience bar's width and height over a head (reference pixels at 1080p).</summary>
    public const float BarWidth = (int)(BaseBarWidth * BarScale), BarHeight = (int)(BaseBarHeight * BarScale);
    /// <summary>The job colour's dot beside the bar, its paper rim included.</summary>
    public const float TagDot = BaseTagDot + Grown;
    // 26 Oct 2026 (Readability; her ask: "your text needs to be bolder"; the gather: "Drinks", "Dirty table", "Repair bench" at
    // 21 px, a name over a head at 22). The words no longer keep with the bar's family: the name is 24, the house's floor for
    // words a player reads. The bar and dot keep the family above.
    /// <summary>The name over whoever or whatever E acts on.</summary>
    public const float NameSize = 24f;
    const float BarGap = (int)(BaseGap * BarScale);   // from the head point down to the bar's top
    const float DotGap = (int)(BaseGap * BarScale);   // from the dot's right edge to the bar's left end
    const float TrackEdge = 1f;      // the dark track showing round the fill
    const float DotRim = 1.5f;       // the paper round the job's colour
    const float PinGap = 4f;          // from what's under the name to its chip's foot
    // 8 Nov 2026 (Round 6 fix C2): from the head point (Barks: the head bone and the barks' clearance, just over the hair) to the
    // name's foot. Run 1's director asked for its bottom edge to clear the head "by a few px".
    const float HeadGap = 6f;
    // A badge over a head: Juice's icon, with room (2 Nov 2026: bigger from above, so it asks Juice: PopHeight()).
    static float PopHeight => Juice.EmoteSizeNow + 4f;
    const float EdgeMargin = 18f, TopReserve = 150f;   // clear of the tabs and today's takings at the top
    const float FadeRate = 8f;

    public static UiPins Instance { get; private set; }

    static readonly List<PatienceBar> bars = new List<PatienceBar>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        Instance = null;
        bars.Clear();
        introPlaying = null;
        introLookedUp = false;
    }

    /// <summary>The pins of this Play session (made on first use; nothing outside Play).</summary>
    public static UiPins Ensure()
    {
        if (Instance != null) return Instance;
        if (!Application.isPlaying) return null;
        var go = new GameObject("Pins over the café (while playing)") { hideFlags = PlaySessionLeftovers.RuntimeFlags };
        return go.AddComponent<UiPins>();
    }

    /// <summary>A bar that's up (PatienceBar, while its customer waits).</summary>
    public static void Register(PatienceBar bar)
    {
        if (bar == null || bars.Contains(bar)) return;
        bars.Add(bar);
        Ensure();
    }

    public static void Unregister(PatienceBar bar) => bars.Remove(bar);

    // ------------------------------------------------------------------ the parts

    sealed class Pin
    {
        public RectTransform root, chip;
        public Image face, shadow;
        public TextMeshProUGUI label;
        public CanvasGroup group;
        public bool wanted, placed;
        public Transform who;          // over this person's head, or
        public Vector3 point;          // over this point in the world
        // What the pin names, wherever it is drawn: the same as who and point, but for the name when it hangs below its
        // person or thing, clear of Ace's head (FocusNameUI.ClearOfAce), which draws it over a point under them.
        public Transform aboutWho;
        public Vector3 aboutPoint;
        public string text = "";
        public string icon = "";       // 26 Oct 2026 (Icons on notes): a note chip before the words (NoteIcons), or ""
        public bool relabel;           // the label still shows the words before text (they change where it's drawn next)
        public string drawn = "";      // 7 Nov 2026: the word the label shows now (text, once Relabel has put it up)
        public Rect onScreen;          // where it was last drawn (screen pixels from the bottom left)
        public float slide;            // 8 Nov 2026: sideways off its head point, clear of Ace's head (screen pixels; FocusNameUI)
        public float drop;             // 8 Nov 2026 (fix C3): down from its place over the head, beside it, clear of Ace's (screen pixels)
    }

    sealed class BarView
    {
        public RectTransform root, fill, rim, dot;
        public Image track, fillImage, rimImage, dotImage;
        public PatienceBar bar;
        public Rect onScreen, dotOnScreen;
    }

    Canvas canvas;
    RectTransform canvasRect;
    CanvasGroup all;
    Camera cam;
    Pin focus;
    readonly List<BarView> views = new List<BarView>();
    readonly Dictionary<Transform, Renderer> bubbles = new Dictionary<Transform, Renderer>();
    PlayerInteractor player;
    bool hidden;
    static readonly Vector3[] corners = new Vector3[4];

    // ------------------------------------------------------------------ what the game calls

    /// <summary>The name of what E acts on, over <paramref name="who"/>'s head (a person) or over <paramref name="point"/>.</summary>
    public void ShowFocus(string text, Transform who, Vector3 point) => Want(focus, text, who, point);

    /// <summary>The name drawn over <paramref name="who"/> or <paramref name="point"/> but naming <paramref name="aboutWho"/>
    /// (or <paramref name="aboutPoint"/>): the name hanging below its person, clear of Ace's head. Day 1's green pin over
    /// that same person still stands aside for it (20 Oct: "Valerie" twice, the green pin over her head and the name below).</summary>
    public void ShowFocus(string text, Transform who, Vector3 point, Transform aboutWho, Vector3 aboutPoint) =>
        ShowFocus(text, who, point, aboutWho, aboutPoint, "");
    /// <summary>2 Nov 2026 (D5): the same, wearing a chip (a sheet icon name: a device's picture, the machine's; "" for none) before its word.</summary>
    public void ShowFocus(string text, Transform who, Vector3 point, Transform aboutWho, Vector3 aboutPoint, string icon)
    {
        Want(focus, text, who, point, icon);
        if (focus == null) return;
        focus.aboutWho = aboutWho;
        focus.aboutPoint = aboutPoint;
    }
    public void HideFocus() { if (focus != null) { focus.wanted = false; focus.slide = 0f; focus.drop = 0f; } }
    /// <summary>2 Nov 2026 (D5): the chip the name wears (a sheet icon name), or "". FocusText stays the word.</summary>
    public string FocusIcon => focus != null && focus.wanted ? focus.icon : "";
    /// <summary>8 Nov 2026 (Round 6 fix C2): the name over a head drawn this far sideways from it (screen pixels, + right), so it
    /// clears Ace's head; FocusNameUI keeps it small enough that their own head stays under it.</summary>
    public void SlideFocus(float screenPixels) { if (focus != null) focus.slide = screenPixels; }
    /// <summary>How far the name over a head is slid now (screen pixels; 0 over the head point).</summary>
    public float FocusSlide => focus != null ? focus.slide : 0f;
    /// <summary>8 Nov 2026 (Round 6 fix C3; the director's review of run 2: "the plate must clear both heads"): the name over a head drawn
    /// this far down from its place over it (screen pixels), beside the head, where sliding couldn't clear Ace's (FocusNameUI).</summary>
    public void DropFocus(float screenPixels) { if (focus != null) focus.drop = Mathf.Max(0f, screenPixels); }
    /// <summary>How far down the name over a head is drawn now (screen pixels; 0 over it).</summary>
    public float FocusDrop => focus != null ? focus.drop : 0f;

    // ------------------------------------------------------------------ what checks read

    public bool FocusShowing => Showing(focus);
    public string FocusText => focus != null ? focus.text : "";
    /// <summary>7 Nov 2026 (Days 1-3 at human speed, "Grace" doubled for one look): the word the name DRAWS now. Text is the word
    /// wanted (set the moment the name changes, in Update); the label takes it where the pin is placed next (Relabel), after a lab's
    /// coroutine has looked. A lab judging the drawn words sees what the player sees.</summary>
    public string FocusDrawnText => focus != null ? focus.drawn : "";
    /// <summary>The size the name's words are drawn at (NameSize).</summary>
    public float FocusTextSize => focus != null ? focus.label.fontSize : 0f;
    /// <summary>Where it was last drawn, in screen pixels from the bottom left.</summary>
    public Rect FocusOnScreen => focus != null ? focus.onScreen : default;
    /// <summary>How many patience bars are drawn now, and how many are up.</summary>
    public int BarsShowing { get; private set; }
    public static int BarsUp => bars.Count;
    /// <summary>Everything is hidden now (the recap, the night, a conversation, a close-up).</summary>
    public bool AllHidden => hidden;

    /// <summary>The bar over <paramref name="who"/> as last drawn (screen pixels from the bottom left), and its fill's colour.</summary>
    public bool TryGetBar(Transform who, out Rect onScreen, out Color colour, out bool dot)
    {
        onScreen = default;
        colour = default;
        dot = false;
        BarView v = ViewOf(who);
        if (v == null) return false;
        onScreen = v.onScreen;
        colour = v.fillImage.color;
        dot = v.rim.gameObject.activeSelf;   // the rim holds the dot: the dot's own activeSelf never changes
        return true;
    }

    /// <summary>The job colour's dot beside the bar over <paramref name="who"/> as last drawn (screen pixels from the
    /// bottom left, its paper rim included), when it shows.</summary>
    public bool TryGetDot(Transform who, out Rect onScreen)
    {
        onScreen = default;
        BarView v = ViewOf(who);
        if (v == null || !v.rim.gameObject.activeSelf) return false;
        onScreen = v.dotOnScreen;
        return true;
    }

    /// <summary>
    /// 6 Nov 2026 (Round 3's 3.5): the colour the job's dot beside the bar over <paramref name="who"/> is drawn in, when it shows:
    /// the Day 2 tags lab holds it to the ticket's tape and the device's tag (one colour, three places).
    /// </summary>
    public bool TryGetDotColour(Transform who, out Color colour)
    {
        colour = default;
        BarView v = ViewOf(who);
        if (v == null || !v.rim.gameObject.activeSelf) return false;
        colour = v.dotImage.color;
        return true;
    }

    BarView ViewOf(Transform who)
    {
        foreach (BarView v in views)
            if (v.bar != null && v.bar.Owner == who && v.root.gameObject.activeSelf) return v;
        return null;
    }

    /// <summary>The bar's colour at this much patience: the ticket's meter's (JobTicket), brightened for the dark track.</summary>
    public static Color ColourAt(float patience)
    {
        patience = Mathf.Clamp01(patience);
        Color low = new Color(.93f, .36f, .29f), mid = UiSkin.Gold, high = UiSkin.BrandBright;
        return patience < .5f ? Color.Lerp(low, mid, patience * 2f) : Color.Lerp(mid, high, (patience - .5f) * 2f);
    }

    /// <summary>The family as it stands, for reports: "bar 72 x 9, dot 12, name 20 (BarScale 1.3)".</summary>
    public static string Family() =>
        $"bar {BarWidth:0} x {BarHeight:0}, dot {TagDot:0}, name {NameSize:0} (BarScale {BarScale:0.0#})";

    // ------------------------------------------------------------------ making it

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        canvas = UiSkin.ScreenCanvas("Pins over the café", transform, SortingOrder, hud: true);
        canvasRect = (RectTransform)canvas.transform;
        all = canvas.gameObject.AddComponent<CanvasGroup>();
        all.blocksRaycasts = false;
        all.interactable = false;
        // The bars first, so the name draws over them.
        focus = MakePin("Name (what E acts on)", UiSkin.Band, UiSkin.BandText, NameSize);
    }

    void OnEnable() => Canvas.willRenderCanvases += Place;

    void OnDisable() => Canvas.willRenderCanvases -= Place;

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
        bubbles.Clear();
    }

    static RectTransform Box(string name, Transform parent)
    {
        var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = Vector2.zero;
        rect.pivot = new Vector2(.5f, 0f);
        return rect;
    }

    Pin MakePin(string name, Color faceColour, Color ink, float size)
    {
        var pin = new Pin();
        pin.root = Box(name, canvasRect);
        pin.group = pin.root.gameObject.AddComponent<CanvasGroup>();
        pin.group.blocksRaycasts = false;
        pin.group.interactable = false;
        pin.group.alpha = 0f;
        pin.chip = Box("Chip", pin.root);
        pin.chip.anchorMin = pin.chip.anchorMax = new Vector2(.5f, 0f);   // hangs from the pin's bottom middle
        pin.chip.anchoredPosition = Vector2.zero;
        pin.shadow = UiSkin.DropShadow(pin.chip, 6f, 2f, .3f);
        pin.face = UiSkin.Paint(pin.chip, faceColour, 9f);
        pin.label = UiSkin.Text("Words", pin.chip, UiSkin.Hud(size), ink, TextAlignmentOptions.Center, FontStyles.Bold);
        RectTransform words = pin.label.rectTransform;
        words.anchorMin = Vector2.zero;
        words.anchorMax = Vector2.one;
        words.offsetMin = words.offsetMax = Vector2.zero;
        pin.root.gameObject.SetActive(false);
        return pin;
    }

    BarView MakeBar()
    {
        var v = new BarView();
        v.root = Box("Patience", canvasRect);
        v.root.pivot = new Vector2(.5f, 1f);
        v.root.sizeDelta = new Vector2(BarWidth, BarHeight);
        v.track = UiSkin.Paint(v.root, new Color(UiSkin.Ink.r, UiSkin.Ink.g, UiSkin.Ink.b, .78f), BarHeight * .5f);
        v.fill = Box("So much left", v.root);
        v.fill.anchorMin = new Vector2(0f, 0f);
        v.fill.anchorMax = new Vector2(0f, 1f);
        v.fill.pivot = new Vector2(0f, .5f);
        v.fill.offsetMin = new Vector2(TrackEdge, TrackEdge);
        v.fill.offsetMax = new Vector2(BarWidth - TrackEdge, -TrackEdge);
        v.fillImage = UiSkin.Paint(v.fill, UiSkin.BrandBright, (BarHeight - 2f * TrackEdge) * .5f);
        // The job's colour: a dot on a paper rim, just left of the bar.
        v.rim = Box("Their job's colour", v.root);
        v.rim.anchorMin = v.rim.anchorMax = new Vector2(0f, .5f);
        v.rim.pivot = new Vector2(1f, .5f);
        v.rim.anchoredPosition = new Vector2(-DotGap, 0f);
        v.rim.sizeDelta = new Vector2(TagDot, TagDot);
        v.rimImage = v.rim.gameObject.AddComponent<Image>();
        v.rimImage.sprite = UiSkin.Circle;
        v.rimImage.color = UiSkin.Paper;
        v.rimImage.raycastTarget = false;
        v.dot = Box("Dot", v.rim);
        v.dot.anchorMin = v.dot.anchorMax = new Vector2(.5f, .5f);
        v.dot.pivot = new Vector2(.5f, .5f);
        v.dot.anchoredPosition = Vector2.zero;
        v.dot.sizeDelta = new Vector2(TagDot - 2f * DotRim, TagDot - 2f * DotRim);
        v.dotImage = v.dot.gameObject.AddComponent<Image>();
        v.dotImage.sprite = UiSkin.Circle;
        v.dotImage.raycastTarget = false;
        v.root.SetSiblingIndex(0);   // under the pins
        v.root.gameObject.SetActive(false);
        views.Add(v);
        return v;
    }

    void Want(Pin pin, string text, Transform who, Vector3 point, string icon = "")
    {
        if (pin == null) return;
        pin.wanted = !string.IsNullOrEmpty(text);
        pin.who = who;
        pin.point = point;
        pin.aboutWho = who;
        pin.aboutPoint = point;
        icon = icon ?? "";   // 26 Oct 2026 (Icons on notes)
        if (text == pin.text && icon == pin.icon) return;
        pin.text = text ?? "";
        pin.icon = icon;
        pin.relabel = true;
        // Not on screen: the new words now. On screen: where it's drawn next (PlacePin), so a pin fading out where it was
        // keeps its old words.
        if (!pin.root.gameObject.activeSelf || pin.group.alpha <= .01f) Relabel(pin);
    }

    // The label says the pin's words, and the chip fits them.
    static void Relabel(Pin pin)
    {
        pin.relabel = false;
        pin.drawn = pin.text;
        // 26 Oct 2026 (Icons on notes): the note chip before the word, the plate as tall as the chip needs.
        string tag = NoteIcons.Tag(pin.icon), shown = tag.Length > 0 ? tag + " " + pin.text : pin.text;
        pin.label.text = shown;
        Vector2 words = pin.label.GetPreferredValues(shown, 999f, 999f);
        pin.chip.sizeDelta = new Vector2(Mathf.Ceil(words.x) + 18f, tag.Length > 0 ? Mathf.Max(pin.label.fontSize + 10f, Mathf.Ceil(words.y) + 4f) : pin.label.fontSize + 10f);
        pin.root.sizeDelta = new Vector2(pin.chip.sizeDelta.x, pin.chip.sizeDelta.y);
        UiSkin.Follow(pin.shadow.rectTransform, pin.chip, 6f, 2f);
    }

    static bool Showing(Pin pin) => pin != null && pin.wanted && pin.root.gameObject.activeSelf && pin.group.alpha > .5f && pin.placed;

    // ------------------------------------------------------------------ placing them

    // Whether everything is put away: the recap, a conversation, a close-up, the morning's intro (the night: Night()).
    bool Hidden()
    {
        if (TitleScreen.Up) return true;   // 26 Oct 2026 (his Mac): nothing pinned over the start screen (Place runs after its hider)
        if (IntroPlaying()) return true;
        if (RecapUI.Showing) return true;
        if (ConversationController.AnyOpen) return true;
        if (player == null)
        {
            PlayerCarry carry = PlayerCarry.Instance;
            if (carry != null) player = carry.GetComponent<PlayerInteractor>();
        }
        return player != null && player.InCloseUp;
    }

    static bool Night() => NightWalk.Instance != null && NightWalk.Instance.Active;

    void Place()
    {
        if (canvas == null) return;
        // At night everything is off (the night has its own marks).
        bool night = Night();
        hidden = Hidden() || night;
        all.alpha = hidden ? 0f : 1f;
        if (cam == null || !cam.isActiveAndEnabled) cam = Camera.main;
        float scale = canvas.scaleFactor > 0f ? canvas.scaleFactor : 1f;
        float dt = UiClock.Delta;
        PlaceBars(scale, night);
        PlacePin(focus, scale, dt, night);
    }

    // The morning's intro (12-13 Oct, the Cinematics lead's DayIntro, whose static Playing says it has the screen): nothing is
    // pinned over its shots (a name over something in reach would sit on the grinder's close-up). Read by name, so this file
    // compiles and runs the same with or without DayIntro (no intro: never playing); looked up once a Play session. A property is read through a delegate (no
    // garbage a frame); a plain field, if that's what it is, through its FieldInfo.
    static Func<bool> introPlaying;
    static bool introLookedUp;

    /// <summary>The morning's intro has the screen now (DayIntro.Playing; false when there is no intro). The HUD's other
    /// scripts can ask here and compile the same with or without the intro.</summary>
    public static bool DayIntroPlaying => IntroPlaying();

    static bool IntroPlaying()
    {
        if (!introLookedUp)
        {
            introLookedUp = true;
            Type intro = Type.GetType("DayIntro");
            const BindingFlags StaticPublic = BindingFlags.Public | BindingFlags.Static;
            PropertyInfo property = intro != null ? intro.GetProperty("Playing", StaticPublic) : null;
            MethodInfo get = property != null && property.PropertyType == typeof(bool) ? property.GetGetMethod() : null;
            if (get != null) introPlaying = (Func<bool>)Delegate.CreateDelegate(typeof(Func<bool>), get);
            else
            {
                FieldInfo field = intro != null ? intro.GetField("Playing", StaticPublic) : null;
                if (field != null && field.FieldType == typeof(bool)) introPlaying = () => (bool)field.GetValue(null);
            }
        }
        return introPlaying != null && introPlaying();
    }

    void PlaceBars(float scale, bool night)
    {
        int shown = 0;
        Rect card = NowCardOnScreen();   // 8 Nov 2026 (Fix A2): no bar on the Now card
        for (int i = bars.Count - 1; i >= 0; i--)
            if (bars[i] == null) bars.RemoveAt(i);
        while (views.Count < bars.Count) MakeBar();
        for (int i = 0; i < views.Count; i++)
        {
            BarView v = views[i];
            PatienceBar bar = i < bars.Count ? bars[i] : null;
            v.bar = bar;
            bool on = bar != null && !hidden && !night && cam != null && bar.Owner != null && bar.isActiveAndEnabled;
            Vector3 s = default;
            if (on)
            {
                s = cam.WorldToScreenPoint(Barks.HeadPointOf(bar.Owner));
                on = s.z > 0f;
            }
            if (v.root.gameObject.activeSelf != on) v.root.gameObject.SetActive(on);
            if (!on) continue;
            shown++;
            // Its top just under the head point: a badge or a bark over the same head sits above it.
            v.root.anchoredPosition = new Vector2(s.x / scale, s.y / scale - BarGap);
            float f = Mathf.Clamp01(bar.Fraction);
            v.fill.offsetMax = new Vector2(Mathf.Max(BarHeight - 2f * TrackEdge, (BarWidth - 2f * TrackEdge) * f) + TrackEdge, -TrackEdge);
            Color c = ColourAt(f);
            // Losing patience (the ticket says so under a quarter): the fill breathes, to catch the eye.
            if (f <= .25f) c.a = .7f + .3f * (.5f + .5f * Mathf.Sin(UiClock.Now * Mathf.PI * 2f / 1.1f));
            v.fillImage.color = c;
            CustomerBrain customer = bar.Customer;
            bool dot = customer != null && customer.WasAccepted && customer.HasJob;
            if (v.rim.gameObject.activeSelf != dot) v.rim.gameObject.SetActive(dot);
            if (dot)
            {
                Color job = customer.JobColor;
                v.dotImage.color = new Color(job.r, job.g, job.b, 1f);
            }
            // Where the bar and the dot are drawn, as drawn (on an overlay canvas a corner's world position is its screen pixel),
            // so a check measures what's on the screen rather than the sizes it was given.
            v.onScreen = DrawnRect(v.root);
            // 8 Nov 2026 (Fix A2; the director's review of run 1, §6: "Grace's patience bar is drawn across the Now line's words in
            // first person: 'Camera to the be▬nch.'", 03b): a bar never lies on the Now card. One that would (her head behind the
            // card's corner of the screen) is drawn just under the card instead, at the same x, its dot with it.
            if (card.width > 0f)
            {
                Rect drawn = dot ? Union(v.onScreen, DrawnRect(v.rim)) : v.onScreen;
                if (drawn.Overlaps(card))
                {
                    v.root.anchoredPosition -= new Vector2(0f, (drawn.yMax - card.yMin) / scale + CardClear);
                    v.onScreen = DrawnRect(v.root);
                }
            }
            v.dotOnScreen = DrawnRect(v.rim);
        }
        BarsShowing = shown;
    }

    // 8 Nov 2026 (Fix A2): the Now card on the screen (DayOneGuideUI.CardOnScreen, screen pixels from the bottom left, as DrawnRect),
    // or an empty rect while none shows; the guide is found once, and looked for again every 2 s while there is none.
    const float CardClear = 6f;   // reference pixels between the card's bottom and a bar pushed under it
    DayOneGuideUI nowCard;
    float nowCardLookedAt = -10f;

    Rect NowCardOnScreen()
    {
        if (nowCard == null && Time.unscaledTime - nowCardLookedAt > 2f)
        {
            nowCardLookedAt = Time.unscaledTime;
            nowCard = FindAnyObjectByType<DayOneGuideUI>();
        }
        return nowCard != null && nowCard.CardShowing ? nowCard.CardOnScreen : default;
    }

    static Rect Union(Rect a, Rect b) => Rect.MinMaxRect(Mathf.Min(a.xMin, b.xMin), Mathf.Min(a.yMin, b.yMin), Mathf.Max(a.xMax, b.xMax), Mathf.Max(a.yMax, b.yMax));

    void PlacePin(Pin pin, float scale, float dt, bool covered)
    {
        bool want = pin.wanted && !covered && !hidden && cam != null && (pin.who != null || pin.point != Vector3.zero);
        Vector3 s = default;
        if (want)
        {
            Vector3 world = pin.who != null ? Barks.HeadPointOf(pin.who) : pin.point;
            s = cam.WorldToScreenPoint(world);
            want = s.z > 0f;
        }
        // New words go up where the pin is placed now, or once it has faded out: never on a pin fading out where it was.
        if (pin.relabel && (want || pin.group.alpha <= .01f)) Relabel(pin);
        pin.group.alpha = Mathf.MoveTowards(pin.group.alpha, want ? 1f : 0f, (dt > 0f ? dt : Time.unscaledDeltaTime) * FadeRate);
        bool on = want || pin.group.alpha > .01f;
        if (pin.root.gameObject.activeSelf != on) pin.root.gameObject.SetActive(on);
        pin.placed = want;
        if (!want) return;
        // Over a head it may be slid sideways, clear of Ace's head (8 Nov 2026: FocusNameUI), or (after run 2, fix C3) lowered beside
        // the head where sliding can't clear his; over a point it never is.
        float bottom = pin.who != null ? ClearAbove(pin.who, s.y, scale) - pin.drop : s.y + PinGap * scale;
        Vector2 at = new Vector2((s.x + (pin.who != null ? pin.slide : 0f)) / scale, bottom / scale);
        // Kept on the screen (a pinned thing orbited out of view still has its pin at the edge), clear of the top corners.
        // The bigger words of 12 Oct make a pin a few pixels taller and wider: both clamps measure the pin as it is now.
        Vector2 size = pin.root.sizeDelta;
        Rect area = canvasRect.rect;
        at.x = Mathf.Clamp(at.x, EdgeMargin + size.x * .5f, Mathf.Max(EdgeMargin + size.x * .5f, area.width - EdgeMargin - size.x * .5f));
        at.y = Mathf.Clamp(at.y, EdgeMargin, Mathf.Max(EdgeMargin, area.height - TopReserve - size.y));
        pin.root.anchoredPosition = at;
        pin.onScreen = new Rect((at.x - size.x * .5f) * scale, at.y * scale, size.x * scale, size.y * scale);
    }

    static Rect DrawnRect(RectTransform rect)
    {
        rect.GetWorldCorners(corners);
        return Rect.MinMaxRect(corners[0].x, corners[0].y, corners[2].x, corners[2].y);
    }

    // The lowest a pin over this head can sit, in screen pixels: above the head point, and above a badge, a bark or a
    // speech bubble that is over the same head now. 8 Nov 2026 (Round 6 fix C2): HeadGap over the head point, and over their
    // patience bar and its job dot as drawn this frame (PlaceBars runs first), so the name is never on the bar, wherever it is.
    float ClearAbove(Transform who, float headY, float scale)
    {
        float bottom = headY + HeadGap * scale;
        BarView bar = ViewOf(who);
        if (bar != null)
        {
            float barTop = bar.onScreen.yMax;
            if (bar.rim.gameObject.activeSelf) barTop = Mathf.Max(barTop, bar.dotOnScreen.yMax);
            bottom = Mathf.Max(bottom, barTop + PinGap * scale);
        }
        if (Juice.ShowingOver(who, out Vector2 pop, out _)) bottom = Mathf.Max(bottom, pop.y + (PopHeight + PinGap) * scale);
        if (Barks.TryGetShown(who, out Barks.Shown line) && line.alpha > .05f) bottom = Mathf.Max(bottom, line.band.yMax + PinGap * scale);
        Renderer bubble = BubbleOf(who);
        if (bubble != null && bubble.enabled && bubble.gameObject.activeInHierarchy)
        {
            Bounds b = bubble.bounds;
            Vector3 top = cam.WorldToScreenPoint(new Vector3(b.center.x, b.max.y, b.center.z));
            if (top.z > 0f) bottom = Mathf.Max(bottom, top.y + PinGap * scale);
        }
        return bottom;
    }

    // A customer's own speech bubble (the world's text over them, "SpeechBubble"), found once.
    Renderer BubbleOf(Transform who)
    {
        if (who == null) return null;
        if (bubbles.TryGetValue(who, out Renderer found)) return found;
        Transform child = who.Find("SpeechBubble");
        found = child != null ? child.GetComponent<Renderer>() : null;
        bubbles[who] = found;
        return found;
    }
}
