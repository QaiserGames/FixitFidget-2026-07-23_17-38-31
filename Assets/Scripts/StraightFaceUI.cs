using TMPro;
using UnityEngine;
using UnityEngine.UI;

// ---------------------------------------------------------------------------
// THE STRAIGHT-FACE METER ON SCREEN (the Night 1 slice; MorningFace runs it)
//
// A small panel where Ace's replies go (since 12 Oct 2026, the column just right of the person's face; ConversationUI): it
// takes their place while it's up, so the speaker's face and what they're saying both stay clear. (Until 12 Oct the replies,
// and this, sat bottom right; the line, now centred under the face and wider, would have run under it: Night 1's lab caught
// it.)
// Its title gives the key and "Keep a straight face"; below it a bar and the needle sweeping across. When the needle stops,
// the title says how it went, and then the key to go on. HUD only: the reaction itself is in the conversation, on the
// person's face and in what they say (claude/ace-after-dark.md §3.2).
//
// FOUR COLOURS (Round 4, 7 Nov 2026; his Day 2 note, "the smallest part should be green. The surrounding of it should be
// yellow and then orange and then red"; his n7 pick a). The bar is red end to end, with an orange band, then the yellow (the
// "near enough"), then the green in the middle. Colours only (StraightFaceMeter.Band): green and yellow hold, orange and red
// crack, and the result's word is drawn in the colour of the band the needle stopped in: "Straight face!" in green, "Straight
// face... just." in yellow (held, with a nervous word: the brief's "a pass with a nervous line"), "You cracked." in orange
// (close) or red (a lighter red for the word, RedWordInk, so it reads at 4.5:1). Until 7 Nov: a grey track, a pale green
// "near" band and the green mark, no other colour.
//
// NERVE, SEEN GROWING (the same round; his N072 on 1 Nov, "'Learned: Nerve.' Like, what? ... I need to know that I just
// learned a new feature", and on 6 Nov "it doesn't feel like I was given this cool feature"). On the first meter after Nerve
// is learned (the man's lesson, LodgerStory) MorningFace opens with a beat in which the green grows from its width without
// Nerve to its width with it (Grow), the word "Nerve" lit in the title; a pair of thin ticks stays where the green would have
// ended without it, so the lesson is on the bar every morning, not only the first. The lesson card draws its own bar in these
// four colours, its green growing the same way (Builder J's LessonCard, called by LessonMoment).
//
// Made the first time it's needed, while playing; never saved in the scene.
// ---------------------------------------------------------------------------
[DisallowMultipleComponent]
public sealed class StraightFaceUI : MonoBehaviour
{
    // The UI skin's (playtest 3, session 3): its band and its writing; the brand's green for the band to stop in.
    static readonly Color Backing = new Color(UiSkin.Ink.r, UiSkin.Ink.g, UiSkin.Ink.b, .92f);
    /// <summary>The panel's dark backing, for the bar drawn elsewhere (7 Nov 2026: the lesson card's plate under its copy of the bar).</summary>
    public static Color PlateInk => Backing;
    static readonly Color Ink = UiSkin.BandText;
    static readonly Color Tick = new Color(UiSkin.Ink.r, UiSkin.Ink.g, UiSkin.Ink.b, .85f);

    /// <summary>The four bands' colours, from the middle out (7 Nov 2026): the brand's green, a clear yellow, an orange, a red.
    /// Each reads on the panel's dark backing; the bands' order (green in the middle) carries the meaning as well as the hue.</summary>
    public static readonly Color GreenInk = UiSkin.BrandBright;
    public static readonly Color YellowInk = new Color(.957f, .827f, .369f);   // #F4D35E
    public static readonly Color OrangeInk = new Color(.910f, .529f, .227f);   // #E8873A
    public static readonly Color RedInk = new Color(.788f, .278f, .231f);      // #C9473B

    /// <summary>A band's colour on the bar.</summary>
    public static Color ColourOf(StraightFaceMeter.Band band) => band switch
    {
        StraightFaceMeter.Band.Green => GreenInk,
        StraightFaceMeter.Band.Near => YellowInk,
        StraightFaceMeter.Band.Close => OrangeInk,
        _ => RedInk,
    };

    /// <summary>The red of the result's word ("You cracked."): the bar's red lifted until it reads on the panel's dark backing
    /// (#EF7468: about 6:1 there, the words' rule is 4.5:1; the bar's own red is about 3.6:1, fine for a band, not for words).</summary>
    public static readonly Color RedWordInk = new Color(.937f, .455f, .408f);

    /// <summary>The result word's colour when the needle stopped in <paramref name="band"/>: its band's, the red lifted to read.</summary>
    public static Color WordColourOf(StraightFaceMeter.Band band) => band == StraightFaceMeter.Band.Far ? RedWordInk : ColourOf(band);

    static string InkHex => ColorUtility.ToHtmlStringRGB(Ink);

    static StraightFaceUI instance;

    GameObject panel;
    RectTransform box, bar;
    ConversationUI conversationUi;
    TMP_Text title;
    RectTransform close, near, green, needle, tickLeft, tickRight;
    StraightFaceMeter shown;
    float shownGreen = -1f, shownBase = -1f;

    /// <summary>True while the meter is on screen (reports and checks).</summary>
    public static bool Showing => instance != null && instance.panel != null && instance.panel.activeSelf;

    /// <summary>The green's width as drawn now, a share of the bar (it grows through the Nerve beat; checks).</summary>
    public static float DrawnGreen => instance != null && instance.green != null ? instance.green.anchorMax.x - instance.green.anchorMin.x : 0f;
    /// <summary>The yellow, orange and red as drawn now: each band's whole width, a share of the bar (checks: four colours drawn).</summary>
    public static float DrawnYellow => instance != null && instance.near != null ? instance.near.anchorMax.x - instance.near.anchorMin.x - DrawnGreen : 0f;
    public static float DrawnOrange => instance != null && instance.close != null && instance.near != null
        ? instance.close.anchorMax.x - instance.close.anchorMin.x - (instance.near.anchorMax.x - instance.near.anchorMin.x) : 0f;
    public static float DrawnRed => instance != null && instance.close != null ? 1f - (instance.close.anchorMax.x - instance.close.anchorMin.x) : 0f;

    /// <summary>The bar on the screen, in pixels (checks read its colours there).</summary>
    public static Rect BarOnScreen
    {
        get
        {
            if (instance == null || instance.bar == null || !Showing) return default;
            var corners = new Vector3[4];
            instance.bar.GetWorldCorners(corners);
            return UnityEngine.Rect.MinMaxRect(corners[0].x, corners[0].y, corners[2].x, corners[2].y);
        }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() => instance = null;

    /// <summary>
    /// Show <paramref name="meter"/> as it is now (call every frame while it runs), titled
    /// <paramref name="title"/> (the key and what to do), or plain "Keep a straight face".
    /// </summary>
    public static void Draw(StraightFaceMeter meter, string title = null)
    {
        if (meter == null || !Application.isPlaying) return;
        Ensure().Place(meter, null, title, 1f, -1f);
    }

    /// <summary>
    /// The Nerve beat (7 Nov 2026): <paramref name="meter"/> with its green drawn <paramref name="grown"/> (0-1) of the way from
    /// <paramref name="baseGreen"/> (its width without Nerve) to its own; thin ticks stay at the base green's edges.
    /// </summary>
    public static void Grow(StraightFaceMeter meter, string title, float grown, float baseGreen)
    {
        if (meter == null || !Application.isPlaying) return;
        Ensure().Place(meter, null, title, Mathf.Clamp01(grown), baseGreen);
    }

    /// <summary>The same as Draw, with the ticks where the green would end without Nerve (<paramref name="baseGreen"/>; below 0: none).</summary>
    public static void Draw(StraightFaceMeter meter, string title, float baseGreen)
    {
        if (meter == null || !Application.isPlaying) return;
        Ensure().Place(meter, null, title, 1f, baseGreen);
    }

    /// <summary>
    /// The needle has stopped: say how it went until Hide, followed by <paramref name="then"/> (the key
    /// to go on) once there is one.
    /// </summary>
    public static void Result(StraightFaceMeter meter, string then = null) => Result(meter, null, null, then);

    /// <summary>
    /// The same, in other words (the officer's "Say nothing": "Said nothing." or "You flinched."); null keeps the usual
    /// "Straight face!" and "You cracked.". Held in the yellow, the held word is said nervously (NervousWord).
    /// </summary>
    public static void Result(StraightFaceMeter meter, string heldWord, string crackedWord, string then = null)
    {
        if (meter == null || !Application.isPlaying) return;
        Ensure().Place(meter, OutcomeWord(meter, heldWord, crackedWord), then, 1f, instance != null ? instance.shownBase : -1f);
    }

    /// <summary>The result's word for how <paramref name="meter"/> stopped (checks read it too).</summary>
    public static string OutcomeWord(StraightFaceMeter meter, string heldWord, string crackedWord)
    {
        if (meter == null) return "";
        if (!meter.Held) return crackedWord ?? "You cracked.";
        string held = heldWord ?? "Straight face!";
        return meter.Nervous ? NervousWord(held) : held;
    }

    /// <summary>
    /// Held, but only just (the yellow): the held word said nervously, "Straight face... just.", "Said nothing... just."
    /// PLACEHOLDER COPY, for his sister.
    /// </summary>
    public static string NervousWord(string held)
    {
        string word = (held ?? "").TrimEnd('!', '.', ' ');
        return word.Length == 0 ? "Just about." : word + "... just.";
    }

    public static void Hide()
    {
        if (instance != null && instance.panel != null) instance.panel.SetActive(false);
    }

    static StraightFaceUI Ensure()
    {
        if (instance != null) return instance;
        // An ordinary object of the Play session, so a meter on screen when Play stops goes with it
        // (PlaySessionLeftovers: marked DontSave, it stayed in the Game view and over the next session).
        var go = new GameObject("Straight-face meter (while playing)") { hideFlags = PlaySessionLeftovers.RuntimeFlags };
        instance = go.AddComponent<StraightFaceUI>();
        instance.Build();
        return instance;
    }

    void OnDestroy()
    {
        if (instance == this) instance = null;
    }

    void Place(StraightFaceMeter meter, string outcome, string extra, float grown, float baseGreen)
    {
        if (!panel.activeSelf) panel.SetActive(true);
        // In the replies' place: right of the face, from a little over its height (the conversation's camera holds the face
        // there; ConversationUI.FaceAboveMiddle).
        if (conversationUi == null) conversationUi = FindAnyObjectByType<ConversationUI>();
        float face = conversationUi != null ? conversationUi.FaceAboveMiddle : .07f;
        box.anchorMin = box.anchorMax = new Vector2(.5f, .5f + face);
        box.pivot = new Vector2(0f, 1f);
        box.anchoredPosition = new Vector2(ConversationUI.ColumnLeft, ConversationUI.ColumnAboveFace);
        float greenNow = baseGreen >= 0f ? Mathf.Lerp(Mathf.Min(baseGreen, meter.Green), meter.Green, grown) : meter.Green;
        if (shown != meter || !Mathf.Approximately(shownGreen, greenNow) || !Mathf.Approximately(shownBase, baseGreen))
        {
            shown = meter;
            shownGreen = greenNow;
            shownBase = baseGreen;
            Bands(meter.GreenCentre, greenNow, meter.Near, meter.Close, close, near, green);
            // Where the green would end without Nerve: two thin ticks, once it has grown past them.
            bool ticks = baseGreen >= 0f && baseGreen < meter.Green - .002f;
            tickLeft.gameObject.SetActive(ticks);
            tickRight.gameObject.SetActive(ticks);
            if (ticks)
            {
                At(tickLeft, meter.GreenCentre - baseGreen * .5f);
                At(tickRight, meter.GreenCentre + baseGreen * .5f);
            }
        }
        needle.anchorMin = needle.anchorMax = new Vector2(meter.Needle, .5f);
        needle.anchoredPosition = Vector2.zero;
        if (outcome == null)
        {
            title.text = string.IsNullOrEmpty(extra) ? "Keep a straight face" : extra;
            title.color = Ink;
        }
        else
        {
            // The outcome in the colour of the band the needle stopped in, then the key to go on in the usual ink.
            title.text = string.IsNullOrEmpty(extra) ? outcome : $"{outcome}<color=#{InkHex}>      {extra}</color>";
            title.color = WordColourOf(meter.StoppedIn);
        }
    }

    // The orange, the yellow and the green round the green's middle, each a share of the bar (the red is the bar itself).
    static void Bands(float centre, float greenWidth, float nearWidth, float closeWidth, RectTransform orange, RectTransform yellow, RectTransform greenBand)
    {
        float half = greenWidth * .5f;
        Span(orange, centre - half - nearWidth - closeWidth, centre + half + nearWidth + closeWidth);
        Span(yellow, centre - half - nearWidth, centre + half + nearWidth);
        Span(greenBand, centre - half, centre + half);
    }

    static void Span(RectTransform band, float from, float to)
    {
        band.anchorMin = new Vector2(Mathf.Clamp01(from), 0f);
        band.anchorMax = new Vector2(Mathf.Clamp01(to), 1f);
        band.offsetMin = band.offsetMax = Vector2.zero;
    }

    static void At(RectTransform tick, float x)
    {
        tick.anchorMin = new Vector2(Mathf.Clamp01(x), 0f);
        tick.anchorMax = new Vector2(Mathf.Clamp01(x), 1f);
        tick.anchoredPosition = Vector2.zero;
    }

    void Build()
    {
        var canvasObject = new GameObject("Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
        canvasObject.transform.SetParent(transform, false);
        var canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 45;
        var scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = .5f;

        // The meter takes the replies' place, which the morning scene leaves empty (Place puts it there each time: the
        // column right of the person's face, 12 Oct). Before the dialogue pass it sat in the key-hint row under the line;
        // on top of the line it covered the speaker's face.
        box = Rect("Meter", canvasObject.transform, new Vector2(.5f, .57f), new Vector2(ConversationUI.ColumnLeft, ConversationUI.ColumnAboveFace), new Vector2(580f, 78f));
        box.pivot = new Vector2(0f, 1f);
        UiSkin.Paint(box, Backing, UiSkin.Radius);
        var lift = box.gameObject.AddComponent<Shadow>();
        lift.effectColor = new Color(0f, 0f, 0f, .35f);
        lift.effectDistance = new Vector2(0f, -3f);
        panel = box.gameObject;

        RectTransform titleRect = Rect("Title", box, new Vector2(.5f, 1f), new Vector2(0f, -21f), new Vector2(560f, 36f));
        title = titleRect.gameObject.AddComponent<TextMeshProUGUI>();
        TMP_FontAsset font = UiSkin.Font;
        if (font != null) title.font = font;
        title.fontStyle = FontStyles.Bold;
        title.fontSize = 28f;   // 26 Oct 2026 (Readability; her ask: "your text needs to be bolder"): 25 to 28, its most important line
        title.alignment = TextAlignmentOptions.Center;
        title.color = Ink;
        title.raycastTarget = false;

        // The bar is red end to end (7 Nov 2026: the four colours); the bands nest inside it, green on top.
        bar = Rect("Bar", box, new Vector2(.5f, 0f), new Vector2(0f, 22f), new Vector2(540f, 20f));
        Fill(bar, RedInk);
        UiSkin.Round(bar.GetComponent<Image>(), 6f);
        close = Band("Orange (close, cracked)", bar, OrangeInk);
        near = Band("Yellow (near enough, held)", bar, YellowInk);
        green = Band("Green", bar, GreenInk);
        tickLeft = Rect("Without Nerve (left)", bar, new Vector2(0f, .5f), Vector2.zero, new Vector2(2f, 20f));
        tickRight = Rect("Without Nerve (right)", bar, new Vector2(0f, .5f), Vector2.zero, new Vector2(2f, 20f));
        foreach (RectTransform tick in new[] { tickLeft, tickRight })
        {
            tick.anchorMin = new Vector2(0f, 0f);
            tick.anchorMax = new Vector2(0f, 1f);
            tick.sizeDelta = new Vector2(2f, 0f);
            Fill(tick, Tick);
            tick.gameObject.SetActive(false);
        }
        needle = Rect("Needle", bar, new Vector2(0f, .5f), Vector2.zero, new Vector2(6f, 34f));
        Fill(needle, Ink);
        UiSkin.Round(needle.GetComponent<Image>(), 3f);
        panel.SetActive(false);
    }

    static RectTransform Band(string name, RectTransform bar, Color colour)
    {
        var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(bar, false);
        rect.anchorMin = new Vector2(.4f, 0f);
        rect.anchorMax = new Vector2(.6f, 1f);
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        Fill(rect, colour);
        return rect;
    }

    static RectTransform Rect(string name, Transform parent, Vector2 anchor, Vector2 position, Vector2 size)
    {
        var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = anchor;
        rect.pivot = new Vector2(.5f, .5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        return rect;
    }

    static void Fill(RectTransform rect, Color colour)
    {
        Image image = rect.gameObject.AddComponent<Image>();
        image.color = colour;
        image.raycastTarget = false;
    }
}
