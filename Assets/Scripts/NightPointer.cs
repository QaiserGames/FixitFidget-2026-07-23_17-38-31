using UnityEngine;
using UnityEngine.UI;

// ---------------------------------------------------------------------------
// THE NIGHT'S POINTER: THE WAY, FOR THREE SECONDS, ON THE NOTEBOOK'S KEY (his playtest of 6 Nov 2026; his pick n6 a)
//
// His words, Night 2 in first person, just after reading the notebook's "12 West Street": "We added these like yellow dots. Okay.
// All we could do is just kind of do like an arrow that tells where the player should go at night if he wants to. Something easy
// for the player to know what to do." (M68, M69). "If he wants to": so it comes on a press, and only on a press. The notebook's
// key (N, the pad's D-pad up: ControlHints.NotebookPage), opening the page or closing it (NightNotebook), shows one soft arrow for
// three seconds toward where the Now line says to go, then it fades; there is no arrow otherwise. ○ only closes the page. His D10
// stands: the address lives in the notebook. The arrow names nothing and draws nothing on the ground: a nudge, not a route.
//
// Where it points, in the Now line's own order (NightNotebook.StageNow reads the stage the way NightCycle.NowLine does): the bag in
// hand inside the café, out through its back door (the spot outside it); outside with it, the dumpster's near half; his errand's
// thing still to take, the thing
// itself (or, when it is inside someone's house and Ace is outside it, that house's front door: HomeDoor); the thing in hand, his
// half of the dumpster; on Ace's shelf, the shelf; nothing left to do, the nearer café door. Nothing while his scene plays (the
// reveal, his lines, Ace's replies), and nothing within Near of the place (Ace is there). As the crow flies: the streets are his.
//
// How it looks: the bench's amber (BenchOutline.Guide: the colour of the notebook's "tonight" pins, the Now line's bar and the
// guide's ring) with an ink rim, a dart about a thumb wide at 1080p (ArrowSize), drawn on the screen so it reads at any zoom and
// through the see-through buildings. From above it stands just outside Ace's figure, pointing the way on the screen; in first
// person it sits round the crosshair (ahead: above it; to the right: to its right; behind: below it). It fades in over FadeIn,
// holds, and fades out over the last FadeOut of ShowFor. Nothing bounces (his D5). Timed on UiClock, so it holds while the phone
// pauses the game (and is hidden under it).
//
// Made by NightWalk while the night runs (Begin, End), on a screen canvas of its own just under the notebook's page (38 < 40).
// Nothing in the scene changes, and nothing allocates once it is made.
// ---------------------------------------------------------------------------
[DisallowMultipleComponent]
public sealed class NightPointer : MonoBehaviour
{
    public static NightPointer Instance { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() => Instance = null;

    /// <summary>Seconds it shows for (his pick: three), fading in over the first FadeIn and out over the last FadeOut.</summary>
    public const float ShowFor = 3f, FadeIn = .15f, FadeOut = .6f;
    /// <summary>The dart's box on the screen, reference pixels at 1080p.</summary>
    public const float ArrowSize = 72f;
    /// <summary>First person: from the crosshair to the dart's middle (reference pixels).</summary>
    public const float AroundCrosshair = 118f;
    /// <summary>From above: from Ace's middle on the screen to the dart's, at least and at most (reference pixels); his size between.</summary>
    public const float AroundAceMin = 64f, AroundAceMax = 150f;
    /// <summary>Within this of the place (metres, along the ground) there is no arrow: Ace is there.</summary>
    public const float Near = 1f;
    /// <summary>Its canvas: under the notebook's page (40), over the guide's mark (28) and the pins (30).</summary>
    public const int SortingOrder = 38;
    /// <summary>Kept this far inside the screen's edges (reference pixels).</summary>
    const float EdgeMargin = 48f;

    Canvas canvas;
    RectTransform dart;
    CanvasGroup group;
    CafeViewMode view;
    float shownAt = -100f;
    bool drawn;
    NightTrophy[] trophies;
    TrophyShelf shelf;

    // ---- for the labs and the reports ----
    /// <summary>Presses that showed it, this night.</summary>
    public int Shown { get; private set; }
    /// <summary>It is on the screen now (fading ones included).</summary>
    public bool Showing => drawn && group != null && group.alpha > .01f;
    /// <summary>How strongly it is drawn now (0 when it isn't).</summary>
    public float Alpha => drawn && group != null ? group.alpha : 0f;
    /// <summary>Where it points (world; the place's middle at Ace's height or the thing itself), and what that is.</summary>
    public Vector3 Target { get; private set; }
    public string TargetName { get; private set; } = "";
    /// <summary>The night's stage it was drawn for (NightNotebook.StageNow).</summary>
    public NoteStage Stage { get; private set; }
    /// <summary>Drawn round the crosshair (first person), not beside Ace (from above).</summary>
    public bool FirstPerson { get; private set; }
    /// <summary>Which way the dart points on the screen: degrees clockwise from straight up (90: right; 180: down).</summary>
    public float ScreenAngle { get; private set; }
    /// <summary>The dart's middle and its box on the screen while it shows (pixels from the bottom left).</summary>
    public Vector2 ScreenCentre { get; private set; }
    public Rect ScreenRect { get; private set; }
    /// <summary>Seconds since a press last showed it (UiClock).</summary>
    public float Age => UiClock.Now - shownAt;

    void Awake() => Instance = this;
    void OnEnable() => Canvas.willRenderCanvases += Place;
    void OnDisable() => Canvas.willRenderCanvases -= Place;

    void OnDestroy()
    {
        End();
        if (Instance == this) Instance = null;
    }

    /// <summary>The night begins: ready, nothing on the screen.</summary>
    public void Begin()
    {
        Instance = this;
        Build();
        shownAt = -100f;
        Shown = 0;
        trophies = null;
        Hide();
    }

    /// <summary>The night is over: it goes.</summary>
    public void End()
    {
        if (canvas != null) Destroy(canvas.gameObject);
        canvas = null;
        dart = null;
        group = null;
        drawn = false;
        trophies = null;
        shelf = null;
    }

    /// <summary>
    /// The notebook's key was pressed (NightNotebook): the way, for ShowFor seconds, if the night has somewhere to go now. False
    /// (and no arrow) when it hasn't: his scene playing, no night, or Ace already there.
    /// </summary>
    public static bool Point() => Instance != null && Instance.Show();

    public bool Show()
    {
        if (canvas == null) Build();
        trophies = null;   // looked up again: a thing can be put back or moved between nights
        if (!Where(out _, out _, out _)) return false;
        shownAt = UiClock.Now;
        Shown++;
        return true;
    }

    // ---------- where ----------

    /// <summary>
    /// Where the Now line says to go right now (the header's order), as a point in the world, the stage it was read from and what
    /// it is called (reports). False: nowhere (no night, his scene, the thing not in the scene, or Ace within Near of it).
    /// </summary>
    public bool Where(out Vector3 target, out NoteStage stage, out string what)
    {
        target = default;
        what = "";
        NightLedger ledger = SaveManager.Instance != null ? SaveManager.Instance.Night : null;
        stage = NightNotebook.StageNow(ledger, out string errand);
        NightZeroSet set = NightZeroSet.Instance;
        switch (stage)
        {
            case NoteStage.BagToDoor:
                if (set == null || set.insideDoor == null) return false;
                // Out through the back door: the spot just outside it (Ace is put on the one just inside at nightfall, so the way
                // reads through the door, not at his own feet).
                target = (set.outsideDoor != null ? set.outsideDoor : set.insideDoor).position;
                what = "out the café's back door";
                break;
            case NoteStage.BagToBins:
                if (set == null || set.binSpot == null) return false;
                target = set.binSpot.position;
                what = "the bins";
                break;
            case NoteStage.InHand:
                if (set == null || (set.giveSpot == null && set.binSpot == null)) return false;
                target = (set.giveSpot != null ? set.giveSpot : set.binSpot).position;
                what = "the man at the bins";
                break;
            case NoteStage.OnShelf:
            {
                if (shelf == null) shelf = FindAnyObjectByType<TrophyShelf>();
                if (shelf == null) return false;
                target = shelf.transform.position;
                what = "Ace's shelf";
                break;
            }
            case NoteStage.ToTake:
            {
                NightTrophy thing = TrophyFor(errand);
                if (thing == null) return false;
                target = thing.transform.position;
                what = thing.Thing != null ? thing.Thing.name : errand;
                // In her house while Ace is outside it: her front door (the way in), not her kitchen wall.
                GraceHouse house = GraceHouse.Instance;
                if (house != null && !house.Viewing && InHouse(house, target))
                {
                    NightWalk walk = NightWalk.Instance;
                    HomeDoor door = HomeDoor.Find(walk != null ? walk.homeHours.graceHomeId : "home.grace");
                    if (door != null)
                    {
                        target = door.DoorPoint;
                        what = "her front door";
                    }
                }
                break;
            }
            case NoteStage.Home:
            {
                // "Call it a night at a café door": the nearer of the front doorway and the back door from outside.
                Vector3 front = NightCycle.DoorwayCentre;
                Vector3 feet = AceFeet;
                target = front;
                what = "the café's front door";
                if (set != null && set.outsideDoor != null && Flat(set.outsideDoor.position - feet).sqrMagnitude < Flat(front - feet).sqrMagnitude)
                {
                    target = set.outsideDoor.position;
                    what = "the café's back door";
                }
                break;
            }
            default:
                return false;   // his scene playing, or no night
        }
        // Her new house is a set of its own (16 Nov 2026): from inside it, anywhere in the street is through her front door.
        GraceHouse home = GraceHouse.Instance;
        if (home != null && home.cell && home.InCell(AceFeet) && !home.InCell(target))
        {
            // Upstairs, the way to her front door is her stairs first (the dart would otherwise point through the floor).
            bool up = home.Plan(AceFeet).z > GraceHomePlan.Up - .6f;
            target = up ? home.World(GraceHomePlan.Stair * .5f, GraceHomePlan.Void.y0 - .35f, GraceHomePlan.Up)
                        : home.World(GraceHouse.FrontDoorX, GraceHomePlan.D - .3f);
            what = up ? "her stairs" : "her front door";
        }
        return Flat(target - AceFeet).magnitude >= Near;
    }

    // Grace's house's plan, inside its walls (GraceAtHome.Inside: the same box, from the cellar to the top of the first floor); her new
    // house (16 Nov 2026) is all of its set.
    static bool InHouse(GraceHouse house, Vector3 world)
    {
        if (house.cell) return house.InCell(world);
        Vector3 p = house.Plan(world);
        return p.x > -.05f && p.x < 5.47f && p.y > -.05f && p.y < 4.07f && p.z > -.6f && p.z < 5f;
    }

    NightTrophy TrophyFor(string thingId)
    {
        if (string.IsNullOrEmpty(thingId)) return null;
        trophies ??= FindObjectsByType<NightTrophy>(FindObjectsInactive.Include);
        foreach (NightTrophy t in trophies)
            if (t != null && t.thingId == thingId) return t;
        return null;
    }

    Vector3 AceFeet
    {
        get
        {
            if (view == null) view = FindAnyObjectByType<CafeViewMode>();
            return view != null ? view.AceFeet : Vector3.zero;
        }
    }

    // ---------- drawing it ----------

    // Runs just before the canvases are drawn, after every camera has moved this frame.
    void Place()
    {
        if (canvas == null || dart == null) return;
        float age = UiClock.Now - shownAt;
        if (age < 0f || age >= ShowFor || Time.timeScale <= 0f || !Where(out Vector3 target, out NoteStage stage, out string what))
        {
            Hide();
            return;
        }
        Camera cam = Camera.main;
        if (cam == null) { Hide(); return; }
        if (view == null) view = FindAnyObjectByType<CafeViewMode>();
        Vector3 feet = AceFeet;
        Vector3 way = Flat(target - feet);
        if (way.sqrMagnitude < 1e-4f) { Hide(); return; }
        way.Normalize();
        float scale = canvas.scaleFactor > 0f ? canvas.scaleFactor : 1f;
        bool firstPerson = view != null && view.FirstPersonSelected && !view.OverheadShown;
        Vector2 centre;
        float angle;
        if (firstPerson)
        {
            // Round the crosshair: the way relative to where Ace looks (+ to his right), straight up the screen being ahead.
            Vector3 ahead = Flat(cam.transform.forward);
            if (ahead.sqrMagnitude < 1e-4f) ahead = Flat(cam.transform.up);
            angle = Vector3.SignedAngle(ahead.normalized, way, Vector3.up);
            centre = cam.pixelRect.center + Along(angle) * (AroundCrosshair * scale);
        }
        else
        {
            // Beside his figure on the screen: the way his feet would go, as the camera sees it.
            Vector3 sFeet = cam.WorldToScreenPoint(feet), sWay = cam.WorldToScreenPoint(feet + way);
            Vector3 sMiddle = cam.WorldToScreenPoint(feet + Vector3.up * .9f), sHead = cam.WorldToScreenPoint(feet + Vector3.up * 1.75f);
            if (sFeet.z <= 0f || sWay.z <= 0f || sMiddle.z <= 0f) { Hide(); return; }
            Vector2 d = new Vector2(sWay.x - sFeet.x, sWay.y - sFeet.y);
            if (d.sqrMagnitude < 1e-6f) { Hide(); return; }
            d.Normalize();
            angle = Mathf.Atan2(d.x, d.y) * Mathf.Rad2Deg;
            float tall = Mathf.Abs(sHead.y - sFeet.y);
            float radius = Mathf.Clamp(tall * .6f + 24f * scale, AroundAceMin * scale, AroundAceMax * scale);
            centre = new Vector2(sMiddle.x, sMiddle.y) + d * radius;
        }
        Rect screen = cam.pixelRect;
        float margin = EdgeMargin * scale;
        centre.x = Mathf.Clamp(centre.x, screen.xMin + margin, screen.xMax - margin);
        centre.y = Mathf.Clamp(centre.y, screen.yMin + margin, screen.yMax - margin);

        dart.anchoredPosition = centre / scale;
        dart.localEulerAngles = new Vector3(0f, 0f, -angle);   // the dart points up in its picture; clockwise is negative here
        float k = age < FadeIn ? age / FadeIn : age > ShowFor - FadeOut ? (ShowFor - age) / FadeOut : 1f;
        group.alpha = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(k));
        if (!dart.gameObject.activeSelf) dart.gameObject.SetActive(true);
        drawn = true;

        Target = target;
        TargetName = what;
        Stage = stage;
        FirstPerson = firstPerson;
        ScreenAngle = Mathf.Repeat(angle, 360f);
        ScreenCentre = centre;
        float side = ArrowSize * scale;
        ScreenRect = new Rect(centre.x - side * .5f, centre.y - side * .5f, side, side);
    }

    void Hide()
    {
        if (group != null) group.alpha = 0f;
        if (dart != null && dart.gameObject.activeSelf) dart.gameObject.SetActive(false);
        drawn = false;
    }

    // Straight up the screen at 0, to the right at 90 (degrees clockwise).
    static Vector2 Along(float degrees)
    {
        float a = degrees * Mathf.Deg2Rad;
        return new Vector2(Mathf.Sin(a), Mathf.Cos(a));
    }

    static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);

    void Build()
    {
        if (canvas != null) return;
        canvas = UiSkin.ScreenCanvas("Night pointer (while the night runs)", transform, SortingOrder);
        // Scaled by the screen's height alone, as the notebook's page is: a 72 px dart is 72 px at 1080p whatever the window's shape.
        canvas.GetComponent<CanvasScaler>().matchWidthOrHeight = 1f;
        var root = (RectTransform)canvas.transform;
        dart = new GameObject("The way (an amber dart)", typeof(RectTransform)).GetComponent<RectTransform>();
        dart.SetParent(root, false);
        dart.anchorMin = dart.anchorMax = Vector2.zero;   // placed in screen pixels from the bottom left (over the scale)
        dart.pivot = new Vector2(.5f, .5f);
        dart.sizeDelta = new Vector2(ArrowSize, ArrowSize);
        group = dart.gameObject.AddComponent<CanvasGroup>();
        group.interactable = false;
        group.blocksRaycasts = false;
        // The ink rim under, the amber over: it reads on the dark street, a lamp's pool and her pale floor alike.
        Picture("Rim", Darts(true), new Color(UiSkin.Ink.r, UiSkin.Ink.g, UiSkin.Ink.b, .88f));
        Picture("Amber", Darts(false), BenchOutline.Guide);
        dart.gameObject.SetActive(false);
    }

    void Picture(string called, Sprite sprite, Color colour)
    {
        var rect = new GameObject(called, typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(dart, false);
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        Image image = rect.gameObject.AddComponent<Image>();
        image.sprite = sprite;
        image.color = colour;
        image.raycastTarget = false;
        image.preserveAspect = true;
    }

    // ---------- the dart's picture (drawn once, in code) ----------

    // 8 Nov 2026 (Round 6; his call 7, icons as files): the dart and its rim are files first in the icons' folder
    // (mark/mark-night-arrow.png, mark/mark-night-arrow-rim.png), found by name through IconLibrary, drawn below when there is
    // no file (exactly as before); Fixit Fidget › Art › Icons 1 writes each painter's picture as its file.
    public static readonly IconLibrary.Entry DartPicture = new IconLibrary.Entry("mark-night-arrow", 128, 128, () => PaintDart(false));
    public static readonly IconLibrary.Entry RimPicture = new IconLibrary.Entry("mark-night-arrow-rim", 128, 128, () => PaintDart(true));

    /// <summary>NightPointer's pictures (the icons' registry).</summary>
    public static IconLibrary.Entry[] Pictures => new[] { DartPicture, RimPicture };

    // A navigation dart pointing up: its tip, a wing either side and a notch between them, edges smoothed; the rim is the same
    // shape grown by RimPixels, so it shows as an even ink line round the amber.
    static Sprite Darts(bool rim) => IconLibrary.Get(rim ? RimPicture : DartPicture);

    // The dart, or (rim) its rim: each drawn alone (the registry keeps it), the same shape and pixels as when both were drawn at once.
    static Sprite PaintDart(bool rimOnly)
    {
        const int Size = 128;
        const float RimPixels = 9f;
        Vector2[] shape =
        {
            new Vector2(.50f, .88f) * Size,   // the tip
            new Vector2(.85f, .15f) * Size,   // the right wing
            new Vector2(.50f, .37f) * Size,   // the notch
            new Vector2(.15f, .15f) * Size,   // the left wing
        };
        var fill = new Color32[Size * Size];
        var rim = new Color32[Size * Size];
        for (int y = 0; y < Size; y++)
            for (int x = 0; x < Size; x++)
            {
                var p = new Vector2(x + .5f, y + .5f);
                float d = EdgeDistance(p, shape);
                if (Inside(p, shape)) d = -d;
                fill[y * Size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(Mathf.Clamp01(.5f - d) * 255f));
                rim[y * Size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(Mathf.Clamp01(.5f - (d - RimPixels)) * 255f));
            }
        return rimOnly ? MakeSprite(rim, Size, "Night pointer - its rim") : MakeSprite(fill, Size, "Night pointer - the dart");
    }

    static Sprite MakeSprite(Color32[] pixels, int size, string called)
    {
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
        {
            name = called, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, hideFlags = HideFlags.DontSave,
        };
        texture.SetPixels32(pixels);
        texture.Apply(false, true);
        Sprite sprite = Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(.5f, .5f), 100f);
        sprite.name = called;
        sprite.hideFlags = HideFlags.DontSave;
        return sprite;
    }

    // The nearest edge of the shape (pixels).
    static float EdgeDistance(Vector2 p, Vector2[] shape)
    {
        float best = float.MaxValue;
        for (int i = 0; i < shape.Length; i++)
        {
            Vector2 a = shape[i], b = shape[(i + 1) % shape.Length];
            Vector2 ab = b - a;
            float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / Mathf.Max(1e-6f, ab.sqrMagnitude));
            best = Mathf.Min(best, Vector2.Distance(p, a + ab * t));
        }
        return best;
    }

    // Inside the shape (a crossing count: the notch makes it concave).
    static bool Inside(Vector2 p, Vector2[] shape)
    {
        bool inside = false;
        for (int i = 0, j = shape.Length - 1; i < shape.Length; j = i++)
        {
            Vector2 a = shape[i], b = shape[j];
            if ((a.y > p.y) != (b.y > p.y) && p.x < (b.x - a.x) * (p.y - a.y) / (b.y - a.y) + a.x) inside = !inside;
        }
        return inside;
    }

    public string Describe() =>
        canvas == null ? "Night pointer: not set up." :
        $"Night pointer: shown {Shown} time(s) tonight; {(Showing ? $"on screen ({(FirstPerson ? "round the crosshair" : "beside Ace")}, pointing {ScreenAngle:0}°, at {TargetName}, {Stage})" : "off")}.";
}
