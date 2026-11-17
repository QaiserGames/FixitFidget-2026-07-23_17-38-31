using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// ---------------------------------------------------------------------------
// THE LESSON CARD (Round 4, 7 Nov 2026; his D9 A of 1 Nov: "lessons get a card")
//
// His words. 1 Nov (N072): "'Learned: Nerve.' Like, what? This needs to be juicier. I need to know that I just learned a new
// feature." 6 Nov, after Night 1: "giving the fact that I just now learn nerve, it doesn't feel like I was given this cool
// feature... There should be that wow feature, that wow moment... It needs to feel like there should be an impact." Until now a
// lesson was one sound and the night's plain note for six seconds (Lodger: "Learned: Nerve. When Grace asks, your face will
// give less away."): no card, no picture, no motion (eng-E2 §9).
//
// The card: the skill's picture big, "You learned" over its name, a sting (JuiceSounds.Lesson: a run of little bells), held for
// a beat; with a meter given, the straight face's bar inside it, its green growing from before to after (the lesson's whole
// point: Nerve widens the green, and you see it widen); then one line (the caller's: that it lives in the notebook now), held,
// and the card flies down to the notebook's corner and is gone. About 4.5 s, start to end.
//
//   LessonCard.Show("Nerve", LodgerStory.Nerve, "It's in your notebook now.");                    // a card
//   LessonCard.Show("Nerve", LodgerStory.Nerve, "It's in your notebook now.", .05f, .115f, .02f); // ...with the green growing
//
// The picture: "nerve" (a straight face, one bead of sweat held back), "feet" (two soft footprints and the noise ring at half
// size: Soft feet) and "doors" (a door ajar) are drawn here; any other name is looked up on the icon sheet (NoteIcons), else the
// title's first letter on the badge. Every word 26 px or more (the title 72), ink on the cards' paper (15:1, the line 5:1).
//
// It never takes a button: at night a scene holding Ace owns ✕ (Barks), and a press that closed the card would also move the
// scene on. It holds Ace for nothing and nothing waits for it; a second card waits its turn. Its own screen canvas (91: over the
// night's note and card at 90, under the pause phone at 95), made while playing; nothing in the scene changes, no asset is added.
// On the UI's clock (UiClock), so it holds while the phone pauses the game. PLACEHOLDER COPY: the kicker, "You learned".
// ---------------------------------------------------------------------------
[DefaultExecutionOrder(920)]
public sealed class LessonCard : MonoBehaviour
{
    public const int SortingOrder = 91;
    /// <summary>The beats, seconds from the card's start: in, the green grows, the line comes, it flies off, gone.</summary>
    public const float InSeconds = .3f, GrowFrom = .45f, GrowSeconds = 1f, LineAt = 2.6f, FlyAt = 4f, GoneAt = 4.5f;
    public const float Width = 640f, Height = 300f, TitleSize = 72f, KickerSize = 26f, LineSize = 28f;
    /// <summary>The kicker over the skill's name. PLACEHOLDER COPY (his sister's).</summary>
    public const string Kicker = "You learned";

    static LessonCard instance;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        instance = null;
        drawn.Clear();
        Shows = 0;
        ShownTitle = "";
        ShownLine = "";
        ShownAt = -1f;
        Done = null;
    }

    // ================================================================== what callers use

    /// <summary>A card for a lesson just learned: <paramref name="title"/> ("Nerve") with its picture (<paramref name="icon"/>: "nerve",
    /// "feet", "doors", or a name on the icon sheet), a sting, then <paramref name="line"/>. False when it can't show (not playing).</summary>
    public static bool Show(string title, string icon, string line) => Show(title, icon, line, -1f, -1f);

    /// <summary>The same, with the straight face's bar on the card, its green growing from <paramref name="greenBefore"/> to
    /// <paramref name="greenAfter"/> (shares of the bar, 0-1: the lesson's own change, Nerve's widening); <paramref name="near"/>
    /// the yellow band each side of the green (the thing's Near, a share of the bar; 7 Nov 2026: the meter's own band rule).</summary>
    public static bool Show(string title, string icon, string line, float greenBefore, float greenAfter, float near = DefaultNear) =>
        Queue(title, PictureFor(icon, title), line, greenBefore, greenAfter, near);

    /// <summary>A card with a picture of the caller's own (a sprite), and the meter if the shares are given (0-1).</summary>
    public static bool ShowWithPicture(string title, Sprite picture, string line, float greenBefore = -1f, float greenAfter = -1f, float near = DefaultNear) =>
        Queue(title, picture != null ? picture : PictureFor("", title), line, greenBefore, greenAfter, near);

    /// <summary>The yellow band each side of the green when the caller gives none (the gnome's, NightThings: 2 % of the bar).</summary>
    public const float DefaultNear = .02f;
    const float MeterWidth = 340f, MeterHeight = 20f;

    /// <summary>The card went, with its title (after it flew off; or cleared).</summary>
    public static event System.Action<string> Done;

    // ---- for the labs ----
    /// <summary>A card is on the screen now.</summary>
    public static bool Showing => instance != null && instance.current != null;
    /// <summary>Cards shown this session.</summary>
    public static int Shows { get; private set; }
    /// <summary>The card up now (or last shown): its title and its line, plain, and when it began (UiClock).</summary>
    public static string ShownTitle { get; private set; } = "";
    public static string ShownLine { get; private set; } = "";
    public static float ShownAt { get; private set; } = -1f;
    /// <summary>The line is on the card now (after the beat).</summary>
    public static bool LineShowing => Showing && instance.lineGroup.alpha > .5f;
    /// <summary>The meter's green as drawn now, a share of the bar (-1: no meter on this card).</summary>
    public static float GreenNow => Showing && instance.current.HasMeter ? instance.greenNow : -1f;
    /// <summary>The card has a picture drawn on it (its own, the sheet's or the drawn letter).</summary>
    public static bool PictureShown => Showing && instance.picture.sprite != null;
    /// <summary>The card on the screen, in screen pixels (empty with none).</summary>
    public static Rect OnScreen => Showing ? HudCorners.ScreenRectOf(instance.card) : Rect.zero;
    /// <summary>Cards waiting their turn.</summary>
    public static int Waiting => instance != null ? instance.queue.Count : 0;

    /// <summary>Every card goes now (a lab; the scene ending).</summary>
    public static void ClearNow()
    {
        if (instance == null) return;
        instance.queue.Clear();
        if (instance.current != null) instance.Finish();
    }

    // ================================================================== the card

    sealed class Lesson
    {
        public string title, line;
        public Sprite picture;
        public float before = -1f, after = -1f, near = DefaultNear;
        public bool HasMeter => before >= 0f && after >= 0f;
    }

    readonly Queue<Lesson> queue = new Queue<Lesson>();
    Lesson current;
    float born, greenNow;
    bool lineShown;
    Canvas canvas;
    RectTransform canvasRect, card, meter, green, yellow, orange;
    CanvasGroup group, lineGroup, meterGroup;
    Image picture;
    TextMeshProUGUI kicker, title, line;

    static bool Queue(string title, Sprite picture, string line, float before, float after, float near = DefaultNear)
    {
        if (!Application.isPlaying || string.IsNullOrWhiteSpace(title)) return false;
        LessonCard c = Ensure();
        if (c == null) return false;
        var lesson = new Lesson
        {
            title = title.Trim(), line = (line ?? "").Trim(), picture = picture,
            before = before >= 0f ? Mathf.Clamp01(before) : -1f, after = after >= 0f ? Mathf.Clamp01(after) : -1f,
            near = near >= 0f ? Mathf.Clamp(near, 0f, .2f) : DefaultNear,
        };
        if (lesson.before >= 0f != lesson.after >= 0f) lesson.before = lesson.after = -1f;   // both or neither
        if (c.current == null) c.Begin(lesson);
        else if (c.queue.Count < 3) c.queue.Enqueue(lesson);
        return true;
    }

    static LessonCard Ensure()
    {
        if (instance != null) return instance;
        if (!Application.isPlaying) return null;
        var go = new GameObject("Lesson card (while playing)");
        instance = go.AddComponent<LessonCard>();
        return instance;
    }

    void Awake()
    {
        if (instance != null && instance != this) { Destroy(gameObject); return; }
        instance = this;
        Build();
    }

    void OnDestroy()
    {
        if (instance == this) instance = null;
    }

    void Build()
    {
        canvas = UiSkin.ScreenCanvas("Lesson card (screen)", transform, SortingOrder, hud: true);
        canvasRect = canvas.GetComponent<RectTransform>();
        card = new GameObject("Card", typeof(RectTransform), typeof(CanvasGroup), typeof(Image)).GetComponent<RectTransform>();
        card.SetParent(canvasRect, false);
        card.anchorMin = card.anchorMax = new Vector2(.5f, .5f);
        card.pivot = new Vector2(.5f, .5f);
        card.sizeDelta = new Vector2(Width, Height);
        group = card.GetComponent<CanvasGroup>();
        group.blocksRaycasts = false;
        group.interactable = false;
        Image paper = card.GetComponent<Image>();
        paper.raycastTarget = false;
        UiSkin.Round(paper, 20f);
        paper.color = UiSkin.Paper;
        Shadow shade = card.gameObject.AddComponent<Shadow>();
        shade.effectColor = new Color(0f, 0f, 0f, .4f);
        shade.effectDistance = new Vector2(0f, -8f);
        // A band of the brand's green along the card's top: the café's own colour on its paper.
        Image band = Panel("Band", card, new Vector2(0f, Height * .5f - 7f), new Vector2(Width - 40f, 6f), UiSkin.Brand);
        UiSkin.Round(band, 3f);

        picture = Panel("Picture", card, new Vector2(-Width * .5f + 112f, 22f), new Vector2(160f, 160f), Color.white);
        picture.preserveAspect = true;

        kicker = Words("Kicker", KickerSize, UiSkin.SemiBold, UiSkin.InkSoft, new Vector2(96f, 88f), new Vector2(380f, 34f));
        kicker.text = Kicker;
        title = Words("Title", TitleSize, FontStyles.Bold, UiSkin.Ink, new Vector2(96f, 34f), new Vector2(380f, 84f));

        // The straight face's bar, as the meter draws it (7 Nov 2026, run 2 on his Mac: the card's bar wore the UI skin's four
        // colours and its own band widths, and the Night 2 lab, reading the card by the meter's inks, found no bar; his memo:
        // "make sure everything feels more cohesive"). The same four inks (StraightFaceUI: red end to end, orange, the yellow
        // "near" band, the green middle), the same band rule (the orange the meter's Close each side, the yellow the thing's Near),
        // the same 20 px height, on the meter's dark plate so the inks read as they do on the HUD's panel (the mint green is for a
        // dark backing, not the card's paper). The green grows.
        meter = new GameObject("Meter", typeof(RectTransform), typeof(CanvasGroup)).GetComponent<RectTransform>();
        meter.SetParent(card, false);
        meter.anchorMin = meter.anchorMax = new Vector2(.5f, .5f);
        meter.pivot = new Vector2(.5f, .5f);
        meter.anchoredPosition = new Vector2(96f, -28f);
        meter.sizeDelta = new Vector2(MeterWidth, MeterHeight);
        meterGroup = meter.GetComponent<CanvasGroup>();
        Image plate = Panel("Plate", meter, Vector2.zero, new Vector2(MeterWidth + 16f, MeterHeight + 12f), StraightFaceUI.PlateInk);
        UiSkin.Round(plate, 8f);
        Image track = Panel("Red", meter, Vector2.zero, new Vector2(MeterWidth, MeterHeight), StraightFaceUI.RedInk);
        UiSkin.Round(track, 6f);
        // Each band is one span centred on the bar, drawn over the one before: orange over red, yellow over orange, green on top.
        orange = Panel("Orange", meter, Vector2.zero, new Vector2(10f, MeterHeight), StraightFaceUI.OrangeInk).rectTransform;
        yellow = Panel("Yellow", meter, Vector2.zero, new Vector2(10f, MeterHeight), StraightFaceUI.YellowInk).rectTransform;
        green = Panel("Green", meter, Vector2.zero, new Vector2(10f, MeterHeight), StraightFaceUI.GreenInk).rectTransform;

        line = Words("Line", LineSize, UiSkin.SemiBold, UiSkin.InkSoft, new Vector2(0f, -Height * .5f + 44f), new Vector2(Width - 60f, 40f));
        lineGroup = line.gameObject.AddComponent<CanvasGroup>();
        card.gameObject.SetActive(false);
    }

    Image Panel(string label, RectTransform parent, Vector2 at, Vector2 size, Color colour)
    {
        var image = new GameObject(label, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        image.rectTransform.SetParent(parent, false);
        image.rectTransform.anchorMin = image.rectTransform.anchorMax = new Vector2(.5f, .5f);
        image.rectTransform.pivot = new Vector2(.5f, .5f);
        image.rectTransform.anchoredPosition = at;
        image.rectTransform.sizeDelta = size;
        image.color = colour;
        image.raycastTarget = false;
        return image;
    }

    TextMeshProUGUI Words(string label, float size, FontStyles style, Color colour, Vector2 at, Vector2 box)
    {
        var t = new GameObject(label, typeof(RectTransform), typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();
        t.rectTransform.SetParent(card, false);
        t.rectTransform.anchorMin = t.rectTransform.anchorMax = new Vector2(.5f, .5f);
        t.rectTransform.pivot = new Vector2(.5f, .5f);
        t.rectTransform.anchoredPosition = at;
        t.rectTransform.sizeDelta = box;
        UiSkin.UseFont(t);
        t.fontSize = size;
        t.enableAutoSizing = false;
        t.fontStyle = style;
        t.color = colour;
        t.alignment = label == "Line" ? TextAlignmentOptions.Center : TextAlignmentOptions.Left;
        t.textWrappingMode = TextWrappingModes.NoWrap;
        t.overflowMode = TextOverflowModes.Overflow;
        t.richText = false;
        t.raycastTarget = false;
        return t;
    }

    void Begin(Lesson lesson)
    {
        current = lesson;
        born = UiClock.Now;
        lineShown = false;
        title.text = lesson.title;
        line.text = lesson.line;
        picture.sprite = lesson.picture;
        picture.enabled = lesson.picture != null;
        meter.gameObject.SetActive(lesson.HasMeter);
        // Without a meter the name sits a little lower, in the middle of the card's right side.
        title.rectTransform.anchoredPosition = new Vector2(96f, lesson.HasMeter ? 34f : 14f);
        kicker.rectTransform.anchoredPosition = new Vector2(96f, lesson.HasMeter ? 88f : 70f);
        greenNow = lesson.HasMeter ? lesson.before : -1f;
        lineGroup.alpha = 0f;
        group.alpha = 0f;
        card.localScale = Vector3.one * .6f;
        card.anchoredPosition = new Vector2(0f, 50f);
        card.gameObject.SetActive(true);
        Shows++;
        ShownTitle = lesson.title;
        ShownLine = lesson.line;
        ShownAt = born;
        JuiceSounds.Play2D(JuiceSounds.Lesson);
        Juice.Moment(Juice.MomentLesson);
        Debug.Log($"[Lesson card] {lesson.title}: \"{lesson.line}\"" + (lesson.HasMeter ? $", the green {lesson.before:P0} to {lesson.after:P0}" : ""));
    }

    void Finish()
    {
        string was = current != null ? current.title : "";
        current = null;
        card.gameObject.SetActive(false);
        try { Done?.Invoke(was); }
        catch (System.Exception e) { Debug.LogException(e); }
        if (queue.Count > 0) Begin(queue.Dequeue());
    }

    void Update()
    {
        if (current == null) return;
        float t = UiClock.Now - born;
        if (t >= GoneAt) { Finish(); return; }

        // In on a spring (from 0.6, a touch over, settling), the sting with it.
        float k = t <= 0f ? .6f : t >= .6f ? 1f : 1f - .4f * Mathf.Exp(-9f * t) * Mathf.Cos(15f * t);
        Vector2 at = new Vector2(0f, 50f);
        float alpha = Mathf.Clamp01(t / .12f);
        if (t >= FlyAt)
        {
            // Down to the notebook's corner: smaller, fading.
            float u = Mathf.Clamp01((t - FlyAt) / (GoneAt - FlyAt));
            float e = u * u;
            Vector2 corner = new Vector2(-canvasRect.rect.width * .5f + 140f, -canvasRect.rect.height * .5f + 120f);
            at = Vector2.Lerp(at, corner, e);
            k *= Mathf.Lerp(1f, .25f, e);
            alpha *= 1f - u;
        }
        card.localScale = new Vector3(k, k, 1f);
        card.anchoredPosition = at;
        group.alpha = alpha;

        if (current.HasMeter)
        {
            float g = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((t - GrowFrom) / GrowSeconds));
            greenNow = Mathf.Lerp(current.before, current.after, g);
            LayMeter(greenNow);
        }
        if (!lineShown && t >= LineAt) lineShown = true;
        lineGroup.alpha = lineShown ? Mathf.Clamp01((t - LineAt) / .2f) : 0f;
    }

    // The bar's colours from the middle out, the meter's own rule (StraightFaceUI.Bands): the green, the yellow near band (the
    // thing's Near each side), the orange (the meter's Close each side), red the rest. The green is what grows; the bands ride on
    // its edges.
    void LayMeter(float share)
    {
        float w = meter.sizeDelta.x;
        float g = Mathf.Clamp01(share) * w;
        float y = Mathf.Min(w, g + 2f * Mathf.Clamp01(current != null ? current.near : 0f) * w);
        float o = Mathf.Min(w, y + 2f * StraightFaceMeter.DefaultClose * w);
        orange.sizeDelta = new Vector2(o, MeterHeight);
        yellow.sizeDelta = new Vector2(y, MeterHeight);
        green.sizeDelta = new Vector2(Mathf.Max(2f, g), MeterHeight);
    }

    // ================================================================== the pictures

    static readonly Dictionary<string, Sprite> drawn = new Dictionary<string, Sprite>(System.StringComparer.Ordinal);
    const int Px = 256;

    // 8 Nov 2026 (Round 6; his call 7, icons as files): the man's three lessons' badges and the no-picture star are files first in
    // the icons' folder (mark/mark-lesson-*.png), found by name through IconLibrary, drawn below when there is no file (exactly
    // as before); Fixit Fidget › Art › Icons 1 writes each painter's picture as its file.
    public static readonly IconLibrary.Entry NervePicture = new IconLibrary.Entry("mark-lesson-nerve", Px, Px, () => Badge(StraightFace, UiSkin.Brand));
    public static readonly IconLibrary.Entry FeetPicture = new IconLibrary.Entry("mark-lesson-feet", Px, Px, () => Badge(SoftFeet, UiSkin.Brand));
    public static readonly IconLibrary.Entry DoorsPicture = new IconLibrary.Entry("mark-lesson-doors", Px, Px, () => Badge(Door, UiSkin.Brand));
    /// <summary>16 Nov 2026 (Night 3, the cones): Routines' badge, a clock (her hours).</summary>
    public static readonly IconLibrary.Entry RoutinesPicture = new IconLibrary.Entry("mark-lesson-routines", Px, Px, () => Badge(Clock, UiSkin.Brand));
    public static readonly IconLibrary.Entry NoPicturePicture = new IconLibrary.Entry("mark-lesson-star", Px, Px, () => Badge(p => Letter(p), UiSkin.Brand));

    /// <summary>LessonCard's pictures (the icons' registry).</summary>
    public static IconLibrary.Entry[] Pictures => new[] { NervePicture, FeetPicture, DoorsPicture, RoutinesPicture, NoPicturePicture };

    /// <summary>The picture for an icon name: drawn here for the man's lessons, else the icon sheet's, else the title's letter.</summary>
    public static Sprite PictureFor(string icon, string title)
    {
        string key = (icon ?? "").Trim().ToLowerInvariant();
        if (drawn.TryGetValue(key, out Sprite made) && made != null) return made;
        Sprite sprite = null;
        switch (key)
        {
            case "nerve": sprite = IconLibrary.Get(NervePicture); break;
            case "feet": sprite = IconLibrary.Get(FeetPicture); break;
            case "doors": sprite = IconLibrary.Get(DoorsPicture); break;
            case "routines": sprite = IconLibrary.Get(RoutinesPicture); break;
        }
        if (sprite == null && key.Length > 0) sprite = NoteIcons.SpriteOf(icon.Trim());
        if (sprite == null) sprite = IconLibrary.Get(NoPicturePicture);
        drawn[key] = sprite;
        return sprite;
    }

    // A round paper badge with a rim in the colour, the symbol in ink: Juice's badges' way, bigger.
    static Sprite Badge(System.Func<Vector2, float> symbol, Color rimColour)
    {
        var tex = new Texture2D(Px, Px, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, hideFlags = HideFlags.DontSave, name = "Lesson picture" };
        var pixels = new Color[Px * Px];
        float aa = 1.2f / Px;
        Color ink = UiSkin.Ink;
        for (int y = 0; y < Px; y++)
            for (int x = 0; x < Px; x++)
            {
                var p = new Vector2((x + .5f) / Px - .5f, (y + .5f) / Px - .5f);
                float disc = p.magnitude - .46f;
                Color c = Color.clear;
                c = Over(c, rimColour, Mathf.Clamp01(.5f - disc / aa));
                c = Over(c, Color.Lerp(UiSkin.Paper, Color.white, Mathf.Clamp01(p.y * 2f)), Mathf.Clamp01(.5f - (disc + .045f) / aa));
                float s = symbol(p);
                // The sweat bead and the soft parts are blue / brand: symbols return their colour through Tint.
                c = Over(c, tint >= 0 ? Tints[tint] : ink, Mathf.Clamp01(.5f - s / aa));
                tint = -1;
                pixels[y * Px + x] = c;
            }
        tex.SetPixels(pixels);
        tex.Apply(false, true);
        var sprite = Sprite.Create(tex, new Rect(0, 0, Px, Px), new Vector2(.5f, .5f), 100f);
        sprite.hideFlags = HideFlags.DontSave;
        return sprite;
    }

    // A symbol may colour the pixel it covers other than ink (the sweat bead's blue): it sets this while measuring.
    static int tint = -1;
    static readonly Color[] Tints = { new Color(.35f, .64f, .91f), UiSkin.Brand };

    static Color Over(Color under, Color over, float a)
    {
        if (a <= 0f) return under;
        float outA = a + under.a * (1f - a);
        if (outA <= 0f) return Color.clear;
        Color c = (over * a + under * under.a * (1f - a)) / outA;
        c.a = outA;
        return c;
    }

    static float Circle(Vector2 p, Vector2 c, float r) => (p - c).magnitude - r;

    static float Segment(Vector2 p, Vector2 a, Vector2 b, float r)
    {
        Vector2 pa = p - a, ba = b - a;
        float h = Mathf.Clamp01(Vector2.Dot(pa, ba) / Vector2.Dot(ba, ba));
        return (pa - ba * h).magnitude - r;
    }

    static float RoundBox(Vector2 p, Vector2 c, Vector2 half, float r)
    {
        Vector2 q = new Vector2(Mathf.Abs(p.x - c.x), Mathf.Abs(p.y - c.y)) - half + new Vector2(r, r);
        return new Vector2(Mathf.Max(q.x, 0f), Mathf.Max(q.y, 0f)).magnitude + Mathf.Min(Mathf.Max(q.x, q.y), 0f) - r;
    }

    // Nerve: a face keeping it straight. Level brows, steady eyes, a flat mouth, and one bead of sweat it isn't letting show.
    static float StraightFace(Vector2 p)
    {
        float head = Mathf.Abs(Circle(p, new Vector2(0f, -.02f), .27f)) - .018f;
        float eyes = Mathf.Min(Circle(p, new Vector2(-.095f, .04f), .03f), Circle(p, new Vector2(.095f, .04f), .03f));
        float brows = Mathf.Min(Segment(p, new Vector2(-.15f, .12f), new Vector2(-.05f, .12f), .014f),
                                Segment(p, new Vector2(.05f, .12f), new Vector2(.15f, .12f), .014f));
        float mouth = Segment(p, new Vector2(-.09f, -.11f), new Vector2(.09f, -.11f), .016f);
        float face = Mathf.Min(Mathf.Min(head, eyes), Mathf.Min(brows, mouth));
        // The bead of sweat at the temple, blue: a drop with its point up.
        Vector2 b = p - new Vector2(.2f, .14f);
        float bead = Mathf.Min(Circle(b, new Vector2(0f, -.02f), .035f), Mathf.Max(Mathf.Abs(b.x) * 1.6f + b.y - .045f, -b.y - .02f));
        if (bead < face) { tint = 0; return bead; }
        return face;
    }

    // Soft feet: two footprints, and the noise ring round them at half its size (the ring dashed: what's left of the sound).
    static float SoftFeet(Vector2 p)
    {
        float Foot(Vector2 q, Vector2 at, float turn)
        {
            Vector2 l = Rotate(q - at, turn);
            float sole = Circle(new Vector2(l.x * 1.6f, l.y), Vector2.zero, .07f) / 1.6f;
            float toes = Mathf.Min(Circle(l, new Vector2(-.03f, .1f), .02f), Mathf.Min(Circle(l, new Vector2(.0f, .11f), .02f), Circle(l, new Vector2(.03f, .1f), .018f)));
            return Mathf.Min(sole, toes);
        }
        float feet = Mathf.Min(Foot(p, new Vector2(-.07f, -.08f), .2f), Foot(p, new Vector2(.07f, .02f), -.2f));
        float ring = Mathf.Abs(Circle(p, new Vector2(0f, -.03f), .3f)) - .012f;
        float dash = Mathf.Sin(Mathf.Atan2(p.y + .03f, p.x) * 9f);
        ring = Mathf.Max(ring, -dash * .02f);
        if (ring < feet) { tint = 1; return ring; }
        return feet;
    }

    // Doors: a door ajar, its knob, the light through the gap.
    static float Door(Vector2 p)
    {
        float frame = Mathf.Abs(RoundBox(p, new Vector2(0f, -.02f), new Vector2(.15f, .25f), .02f)) - .016f;
        float leaf = RoundBox(p, new Vector2(-.03f, -.02f), new Vector2(.1f, .22f), .015f);
        float knob = Circle(p, new Vector2(.04f, -.04f), .022f);
        float d = Mathf.Min(frame, Mathf.Max(leaf, -knob - .012f));
        return Mathf.Min(d, Mathf.Abs(knob) - .006f);
    }

    // Routines (16 Nov 2026): a clock face, its rim, four hour marks, and its hands at about a quarter past twelve (her window,
    // after her tea), the minute hand in the brand's colour: knowing someone's hours.
    static float Clock(Vector2 p)
    {
        Vector2 c = new Vector2(0f, -.01f);
        float rim = Mathf.Abs(Circle(p, c, .25f)) - .018f;
        float marks = Mathf.Min(Mathf.Min(Segment(p, c + new Vector2(0f, .2f), c + new Vector2(0f, .17f), .012f),
                                          Segment(p, c + new Vector2(0f, -.2f), c + new Vector2(0f, -.17f), .012f)),
                                Mathf.Min(Segment(p, c + new Vector2(.2f, 0f), c + new Vector2(.17f, 0f), .012f),
                                          Segment(p, c + new Vector2(-.2f, 0f), c + new Vector2(-.17f, 0f), .012f)));
        float hour = Segment(p, c, c + new Vector2(.02f, .12f), .016f);
        float hub = Circle(p, c, .022f);
        float face = Mathf.Min(Mathf.Min(rim, marks), Mathf.Min(hour, hub));
        float minute = Segment(p, c, c + new Vector2(.15f, .0f), .012f);
        if (minute < face) { tint = 1; return minute; }
        return face;
    }

    // No picture: a round letter-less mark (a five-point star), so the card never shows an empty badge.
    static float Letter(Vector2 p)
    {
        float an = Mathf.PI / 5f;
        float bn = Mathf.Repeat(Mathf.Atan2(p.x, p.y) + an, 2f * an) - an;
        float l = p.magnitude;
        var q = new Vector2(l * Mathf.Cos(bn), l * Mathf.Abs(Mathf.Sin(bn)));
        var tip = new Vector2(.26f, 0f);
        var notch = new Vector2(.11f * Mathf.Cos(an), .11f * Mathf.Sin(an));
        Vector2 pa = q - tip, ba = notch - tip;
        float h = Mathf.Clamp01(Vector2.Dot(pa, ba) / Vector2.Dot(ba, ba));
        float d = (pa - ba * h).magnitude;
        return ba.x * pa.y - ba.y * pa.x > 0f ? -d : d;
    }

    static Vector2 Rotate(Vector2 v, float radians)
    {
        float c = Mathf.Cos(radians), s = Mathf.Sin(radians);
        return new Vector2(v.x * c - v.y * s, v.x * s + v.y * c);
    }
}
