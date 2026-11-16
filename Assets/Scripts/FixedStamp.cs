using TMPro;
using UnityEngine;
using UnityEngine.UI;

// ---------------------------------------------------------------------------
// THE STAMP ON THE TICKET (Round 4, 7 Nov 2026; his D9 A of 1 Nov: "the device's wake is the Fixed moment; a stamp replaces
// 'Fixed! · Perfect'")
//
// His words, three playtests running: "I hate the way that it says 'Fixed, Perfect'. It just looks not appealing" (N041, 1 Nov),
// "It looks so ugly" (N135), and on 6 Nov "I don't like the way it says fixed and perfect." The plate went. In its place, the way
// a diner marks an order that's up: a rubber stamp slams onto the job's own ticket. "Fixed!" over the grade ("Perfect"), in the
// grade's ink, turned 8 degrees like a stamp brought down by hand, with a thwack (JuiceSounds.Stamp). Juice decides when (after
// the device's wake has played: "hold the words a beat while the screen lights, the watch ticks or the shutter fires") and
// says what; this draws it.
//
// Where: the ticket of the job's customer on the rail (TicketRailUI; at the bench every ticket is a 160 x 44 chip in the
// stage's top band), centred on it and hanging below it, followed every frame as the rail lays out. A stamp needs paper under
// it, and the chip is smaller than the stamp, so the stamp brings its own: a slip of the tickets' paper with the ink on it, so
// it reads on the dark mat or the café alike (its words 42 and 26 px, every ink at least 5:1 on the paper: InkOf). With no
// ticket (the thrift find, a lab's device) it lands over the device instead. A device closed up with faults left gets the
// same stamp with "Done" and its grade (Juice): one way of ending a repair, two words.
//
// It belongs to the close-up it was made in: the frame the close-up comes down, it goes (Juice.ClearBench), as the plate's words
// did since 1 Nov ("Fixed! · Perfect" hung over the café after he stepped back). Otherwise it lives 2.4 s, fading at the end.
// Its own screen canvas (77: over Juice's 75 and the hold ring's 76, under the barks' 80), made while playing; nothing in the
// scene changes and no asset is added. On the UI's clock (UiClock), so it holds while the phone pauses the game.
// ---------------------------------------------------------------------------
[DefaultExecutionOrder(915)]
public sealed class FixedStamp : MonoBehaviour
{
    public const int SortingOrder = 77;
    /// <summary>How long a stamp stays up, seconds (it fades over its last 0.35 s).</summary>
    public const float Life = 2.4f;
    /// <summary>The stamp coming down (from 1.55x to the paper): its impact this long after it appears.</summary>
    public const float SlamSeconds = .12f;
    /// <summary>Its thwack, this long after it appears: as it meets the paper (the stamp still settling).</summary>
    public const float ThwackSeconds = SlamSeconds * .6f;
    /// <summary>Its size, reference pixels (the word 42 px, the grade 26 px), and its turn.</summary>
    public const float Width = 204f, Height = 98f, Turn = -8f;
    public const float WordSize = 42f, GradeSize = 26f;

    static FixedStamp instance;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        instance = null;
        fleckSprite = null;
        Slams = 0;
        LastWords = "";
        LastSlamAt = -1f;
        LastContrast = 0f;
        LastOnTicket = false;
        LastJob = null;
    }

    // ================================================================== for Juice and the labs

    /// <summary>How many stamps have come down this session.</summary>
    public static int Slams { get; private set; }
    /// <summary>The last stamp's words, plain ("Fixed! · Perfect", "Done · Good").</summary>
    public static string LastWords { get; private set; } = "";
    /// <summary>When the last stamp came down (UiClock), or -1.</summary>
    public static float LastSlamAt { get; private set; } = -1f;
    /// <summary>The last stamp's ink on its paper, as WCAG reckons it.</summary>
    public static float LastContrast { get; private set; }
    /// <summary>The last stamp landed on its job's ticket (not over the device: no ticket, or no rail).</summary>
    public static bool LastOnTicket { get; private set; }
    /// <summary>The job of the last stamp (null for a stamp at a point).</summary>
    public static JobBase LastJob { get; private set; }

    /// <summary>A stamp is up now.</summary>
    public static bool Showing => instance != null && instance.active;
    /// <summary>A stamp made in the close-up is up now (it goes when the close-up does).</summary>
    public static bool BenchShowing => instance != null && instance.active && instance.bench;
    /// <summary>Where the stamp lies now, in screen pixels (its turned box's bounds), or an empty rect.</summary>
    public static Rect OnScreen => instance != null && instance.active ? instance.ScreenBounds() : Rect.zero;
    /// <summary>The ticket the stamp lies on, in screen pixels, or an empty rect (none, or the stamp is over the device).</summary>
    public static Rect TicketOnScreen => instance != null && instance.active && instance.ticket != null ? HudCorners.ScreenRectOf(instance.ticket) : Rect.zero;

    /// <summary>The ink for a grade: Perfect a deep amber (the grade's gold, dark enough to read on paper), Good the brand's deep
    /// green, Passable a warm grey. Each is 5:1 or more on the tickets' paper (the 4.5:1 floor, with room).</summary>
    public static Color InkOf(JobGrade grade) =>
        grade == JobGrade.Perfect ? PerfectInk : grade == JobGrade.Good ? UiSkin.BrandDeep : grade == JobGrade.Passable ? PassableInk : UiSkin.Ink;

    static readonly Color PerfectInk = new Color(.545f, .306f, .016f);    // #8B4E04
    static readonly Color PassableInk = new Color(.365f, .337f, .306f);   // #5D564E

    /// <summary>A grade's ink on the stamp's paper, as WCAG reckons it.</summary>
    public static float ContrastOf(JobGrade grade) => Contrast(InkOf(grade), UiSkin.Paper);

    /// <summary>
    /// A stamp comes down now on <paramref name="job"/>'s ticket: <paramref name="word"/> ("Fixed!", "Done") over the grade, in
    /// the grade's ink, with the stamp's thwack (scaled by <paramref name="volume"/>). Without a ticket for the job (or without a
    /// job) it lands over <paramref name="worldFallback"/>. A newer stamp takes the older one's place.
    /// </summary>
    public static void Slam(JobBase job, string word, JobGrade grade, Vector3 worldFallback, float volume = 1f)
    {
        if (!Application.isPlaying || string.IsNullOrEmpty(word)) return;
        FixedStamp s = Ensure();
        if (s == null) return;
        s.Begin(job, word, grade, worldFallback);
        Slams++;
        LastWords = word + " · " + grade;
        LastSlamAt = UiClock.Now;
        LastContrast = ContrastOf(grade);
        LastOnTicket = s.ticket != null;
        LastJob = job;
        // The thwack lands with the impact (the stamp is still coming down for SlamSeconds).
        JuiceSounds.Play2DLater(JuiceSounds.Stamp, ThwackSeconds, Mathf.Clamp01(volume));
    }

    /// <summary>The close-up came down: a stamp made in it goes with it (1 Nov: nothing of the bench hangs over the café).</summary>
    public static void ClearBench()
    {
        if (instance != null && instance.active && instance.bench) instance.Hide();
    }

    /// <summary>Any stamp goes now (the recap, a lab).</summary>
    public static void ClearNow()
    {
        if (instance != null) instance.Hide();
    }

    // ================================================================== the stamp

    Canvas canvas;
    RectTransform canvasRect, root;
    CanvasGroup group;
    Image paper, frame;
    TextMeshProUGUI wordText, gradeText;
    readonly Image[] flecks = new Image[6];
    readonly Vector2[] fleckWay = new Vector2[6];
    bool active, bench, hidden;
    float born;
    RectTransform ticket;
    Vector3 point;
    Camera cam;
    TicketRailUI rail;

    static FixedStamp Ensure()
    {
        if (instance != null) return instance;
        if (!Application.isPlaying) return null;
        var go = new GameObject("Fixed stamp (while playing)");
        instance = go.AddComponent<FixedStamp>();
        return instance;
    }

    void Awake()
    {
        if (instance != null && instance != this) { Destroy(gameObject); return; }
        instance = this;
        Build();
    }

    void OnEnable() => Canvas.willRenderCanvases += Place;

    void OnDisable() => Canvas.willRenderCanvases -= Place;

    void OnDestroy()
    {
        if (instance == this) instance = null;
    }

    void Build()
    {
        canvas = UiSkin.ScreenCanvas("Fixed stamp (screen)", transform, SortingOrder, hud: true);
        canvasRect = canvas.GetComponent<RectTransform>();
        root = new GameObject("Stamp", typeof(RectTransform), typeof(CanvasGroup)).GetComponent<RectTransform>();
        root.SetParent(canvasRect, false);
        root.anchorMin = root.anchorMax = Vector2.zero;
        root.pivot = new Vector2(.5f, .5f);
        root.sizeDelta = new Vector2(Width, Height);
        group = root.GetComponent<CanvasGroup>();
        group.blocksRaycasts = false;
        group.interactable = false;

        // The slip of paper the stamp brings (the chip under it is smaller than the stamp), with the tickets' own shadow.
        paper = Child<Image>("Paper", root);
        Stretch(paper.rectTransform, 0f);
        UiSkin.Round(paper, 10f);
        paper.color = new Color(UiSkin.Paper.r, UiSkin.Paper.g, UiSkin.Paper.b, .97f);
        Shadow shade = paper.gameObject.AddComponent<Shadow>();
        shade.effectColor = new Color(0f, 0f, 0f, .32f);
        shade.effectDistance = new Vector2(2f, -4f);

        // The rubber's double frame, worn the way a stamp prints (drawn in code, tinted with the ink).
        frame = Child<Image>("Frame", root);
        Stretch(frame.rectTransform, 0f);
        frame.sprite = FrameSprite;
        frame.type = Image.Type.Simple;

        wordText = Words("Word", WordSize, FontStyles.Bold, new Vector2(0f, 14f), new Vector2(Width - 24f, 50f));
        gradeText = Words("Grade", GradeSize, UiSkin.SemiBold, new Vector2(0f, -24f), new Vector2(Width - 24f, 32f));

        // Flecks of ink thrown out at the impact.
        for (int i = 0; i < flecks.Length; i++)
        {
            flecks[i] = Child<Image>("Ink fleck " + i, root);
            flecks[i].sprite = FleckSprite;
            flecks[i].rectTransform.anchorMin = flecks[i].rectTransform.anchorMax = new Vector2(.5f, .5f);
            flecks[i].rectTransform.sizeDelta = new Vector2(7f, 7f);
            flecks[i].enabled = false;
        }
        root.gameObject.SetActive(false);
    }

    TextMeshProUGUI Words(string label, float size, FontStyles style, Vector2 at, Vector2 box)
    {
        TextMeshProUGUI t = Child<TextMeshProUGUI>(label, root);
        UiSkin.UseFont(t);
        t.fontSize = size;
        t.enableAutoSizing = false;
        t.fontStyle = style;
        t.alignment = TextAlignmentOptions.Center;
        t.textWrappingMode = TextWrappingModes.NoWrap;
        t.richText = false;
        RectTransform r = t.rectTransform;
        r.anchorMin = r.anchorMax = new Vector2(.5f, .5f);
        r.pivot = new Vector2(.5f, .5f);
        r.anchoredPosition = at;
        r.sizeDelta = box;
        return t;
    }

    static T Child<T>(string label, Transform parent) where T : Graphic
    {
        var go = new GameObject(label, typeof(RectTransform), typeof(T));
        go.transform.SetParent(parent, false);
        T g = go.GetComponent<T>();
        g.raycastTarget = false;
        return g;
    }

    static void Stretch(RectTransform r, float inset)
    {
        r.anchorMin = Vector2.zero;
        r.anchorMax = Vector2.one;
        r.offsetMin = new Vector2(inset, inset);
        r.offsetMax = new Vector2(-inset, -inset);
    }

    void Begin(JobBase job, string word, JobGrade grade, Vector3 worldFallback)
    {
        Color ink = InkOf(grade);
        wordText.text = word;
        gradeText.text = grade.ToString();
        wordText.color = gradeText.color = frame.color = ink;
        foreach (Image f in flecks) f.color = ink;
        ticket = TicketOf(job);
        point = worldFallback;
        bench = ItemInspector.Working;
        born = UiClock.Now;
        active = true;
        for (int i = 0; i < flecks.Length; i++)
        {
            float a = (i + .35f + Random.value * .3f) / flecks.Length * Mathf.PI * 2f;
            fleckWay[i] = new Vector2(Mathf.Cos(a) * Width * .5f, Mathf.Sin(a) * Height * .5f);
        }
        group.alpha = 0f;
        root.gameObject.SetActive(!hidden);
    }

    void Hide()
    {
        active = false;
        ticket = null;
        root.gameObject.SetActive(false);
    }

    // The ticket on the rail whose customer's job this is (their ActiveJob, or the job's owner), or null.
    RectTransform TicketOf(JobBase job)
    {
        if (job == null) return null;
        if (rail == null) rail = FindAnyObjectByType<TicketRailUI>();
        if (rail == null) return null;
        foreach (JobTicket t in rail.Tickets)
        {
            if (t == null || t.Target == null || !t.gameObject.activeInHierarchy) continue;
            if (ReferenceEquals(t.Target.ActiveJob, job) || job.Owner != null && t.Target == job.Owner) return (RectTransform)t.transform;
        }
        return null;
    }

    void Update()
    {
        if (canvas == null) return;
        bool hide = RecapUI.Showing;
        if (hide != hidden)
        {
            hidden = hide;
            canvas.enabled = !hide;
        }
        if (!active) return;
        if (UiClock.Now - born >= Life) Hide();
    }

    // Runs just before the canvases are drawn, after every camera and the rail have moved this frame.
    void Place()
    {
        if (!active || canvas == null || hidden) return;
        float t = UiClock.Now - born;
        float scale = canvas.scaleFactor > 0f ? canvas.scaleFactor : 1f;
        Vector2 at;
        if (ticket != null && ticket.gameObject.activeInHierarchy)
        {
            // On the ticket: its middle, the stamp hanging a little below it (a chip is 44 px; the stamp is 98).
            Rect r = HudCorners.ScreenRectOf(ticket);
            at = new Vector2(r.center.x / scale, r.center.y / scale) + new Vector2(10f, -Mathf.Min(26f, r.height / scale * .55f));
        }
        else
        {
            if (ticket != null) ticket = null;   // the ticket went (its job handed back): the stamp stays where it is to fade
            if (cam == null || !cam.isActiveAndEnabled) cam = Camera.main;
            Vector3 s = cam != null ? cam.WorldToScreenPoint(point) : new Vector3(Screen.width * .5f, Screen.height * .6f, 1f);
            if (s.z < 0f) { group.alpha = 0f; return; }
            at = new Vector2(s.x / scale, s.y / scale) + new Vector2(0f, Height * .6f);
        }
        // Whole on the screen, 12 px in from each edge.
        Vector2 area = canvasRect.rect.size;
        at.x = Mathf.Clamp(at.x, Width * .5f + 12f, Mathf.Max(Width * .5f + 12f, area.x - Width * .5f - 12f));
        at.y = Mathf.Clamp(at.y, Height * .5f + 12f, Mathf.Max(Height * .5f + 12f, area.y - Height * .5f - 12f));
        root.anchoredPosition = at;

        // Brought down by hand: big and a little more turned, onto the paper at SlamSeconds, a squash and a settle; then still,
        // and fading over its last 0.35 s.
        float k;
        if (t < SlamSeconds) { float u = t / SlamSeconds; k = Mathf.Lerp(1.55f, 1f, u * u); }
        else { float u = t - SlamSeconds; k = 1f - .06f * Mathf.Exp(-14f * u) * Mathf.Cos(26f * u); }
        root.localScale = new Vector3(k, k, 1f);
        root.localRotation = Quaternion.Euler(0f, 0f, Turn - (t < SlamSeconds ? 3f * (1f - t / SlamSeconds) : 0f));
        group.alpha = t < .05f ? t / .05f : t > Life - .35f ? Mathf.Clamp01((Life - t) / .35f) : 1f;

        // The ink flecks: out from the frame at the impact, gone in 0.3 s.
        float f = t - SlamSeconds;
        for (int i = 0; i < flecks.Length; i++)
        {
            bool on = f >= 0f && f < .3f;
            if (flecks[i].enabled != on) flecks[i].enabled = on;
            if (!on) continue;
            float e = f / .3f;
            flecks[i].rectTransform.anchoredPosition = fleckWay[i] * (1f + .35f * e);
            float size = 7f * (1f - e);
            flecks[i].rectTransform.sizeDelta = new Vector2(size, size);
        }
    }

    Rect ScreenBounds()
    {
        var corners = new Vector3[4];
        root.GetWorldCorners(corners);
        float xMin = float.MaxValue, yMin = float.MaxValue, xMax = float.MinValue, yMax = float.MinValue;
        foreach (Vector3 c in corners)
        {
            Vector2 p = RectTransformUtility.WorldToScreenPoint(null, c);
            xMin = Mathf.Min(xMin, p.x); yMin = Mathf.Min(yMin, p.y);
            xMax = Mathf.Max(xMax, p.x); yMax = Mathf.Max(yMax, p.y);
        }
        return Rect.MinMaxRect(xMin, yMin, xMax, yMax);
    }

    // ================================================================== drawn in code

    static Sprite fleckSprite;

    // 8 Nov 2026 (Round 6; his call 7, icons as files): the rubber's frame is a file first in the icons' folder
    // (mark/mark-fixed-stamp-frame.png), found by name through IconLibrary, drawn below when there is no file (exactly as
    // before); Fixit Fidget › Art › Icons 1 writes the painter's picture as its file. The fleck stays drawn (a soft dot).
    public static readonly IconLibrary.Entry FramePicture = new IconLibrary.Entry("mark-fixed-stamp-frame", (int)Width, (int)Height, PaintFrame);

    /// <summary>FixedStamp's pictures (the icons' registry).</summary>
    public static IconLibrary.Entry[] Pictures => new[] { FramePicture };

    static Sprite FrameSprite => IconLibrary.Get(FramePicture);

    // The rubber's frame: a 4 px rounded line 6 px in from the paper's edge and a 1.5 px line 7 px inside it, white (the ink
    // tints it), worn: here and there the ink didn't take (a fixed pattern, so every stamp is the same rubber).
    static Sprite PaintFrame()
    {
        int w = (int)Width, h = (int)Height;
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, hideFlags = HideFlags.DontSave, name = "Stamp frame" };
        var pixels = new Color[w * h];
        var rng = new System.Random(41);
        float[] wear = new float[w * h];
        for (int i = 0; i < wear.Length; i++) wear[i] = (float)rng.NextDouble();
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                var p = new Vector2(x + .5f, y + .5f);
                float outer = Mathf.Abs(Box(p, w, h, 8f, 12f)) - 2f;        // the 4 px line, its middle 8 px in
                float inner = Mathf.Abs(Box(p, w, h, 15f, 7f)) - .75f;      // the 1.5 px line, its middle 15 px in
                float d = Mathf.Min(outer, inner);
                float a = Mathf.Clamp01(.5f - d);
                // Worn: a soft blotch pattern (a few low-frequency waves) takes up to 45% of the ink in places.
                float blot = .5f + .5f * Mathf.Sin(x * .19f + Mathf.Sin(y * .23f) * 2.1f) * Mathf.Sin(y * .31f + x * .07f);
                a *= 1f - .45f * Mathf.Clamp01(blot * blot * 1.6f - .35f) - .12f * wear[y * w + x];
                pixels[y * w + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(a));
            }
        tex.SetPixels(pixels);
        tex.Apply(false, true);
        Sprite frame = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(.5f, .5f), 100f);
        frame.hideFlags = HideFlags.DontSave;
        return frame;
    }

    // A rounded box's signed distance (negative inside): <inset> in from the texture's edges, corners of <radius>.
    static float Box(Vector2 p, int w, int h, float inset, float radius)
    {
        Vector2 half = new Vector2(w * .5f - inset, h * .5f - inset);
        Vector2 q = new Vector2(Mathf.Abs(p.x - w * .5f), Mathf.Abs(p.y - h * .5f)) - half + new Vector2(radius, radius);
        return new Vector2(Mathf.Max(q.x, 0f), Mathf.Max(q.y, 0f)).magnitude + Mathf.Min(Mathf.Max(q.x, q.y), 0f) - radius;
    }

    static Sprite FleckSprite
    {
        get
        {
            if (fleckSprite != null) return fleckSprite;
            var tex = new Texture2D(16, 16, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, hideFlags = HideFlags.DontSave };
            var pixels = new Color[256];
            for (int y = 0; y < 16; y++)
                for (int x = 0; x < 16; x++)
                {
                    float d = new Vector2(x + .5f - 8f, y + .5f - 8f).magnitude;
                    pixels[y * 16 + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(7f - d));
                }
            tex.SetPixels(pixels);
            tex.Apply(false, true);
            fleckSprite = Sprite.Create(tex, new Rect(0, 0, 16, 16), new Vector2(.5f, .5f), 100f);
            fleckSprite.hideFlags = HideFlags.DontSave;
            return fleckSprite;
        }
    }

    // ---------- contrast, as WCAG reckons it ----------

    static float Contrast(Color a, Color b)
    {
        float la = Luminance(a), lb = Luminance(b);
        return (Mathf.Max(la, lb) + .05f) / (Mathf.Min(la, lb) + .05f);
    }

    static float Luminance(Color c) => .2126f * Linear(c.r) + .7152f * Linear(c.g) + .0722f * Linear(c.b);

    static float Linear(float v) => v <= .03928f ? v / 12.92f : Mathf.Pow((v + .055f) / 1.055f, 2.4f);
}
