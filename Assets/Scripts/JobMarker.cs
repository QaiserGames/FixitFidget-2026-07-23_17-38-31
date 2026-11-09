using UnityEngine;
using TMPro;

// ---------------------------------------------------------------------------
// THE JOB'S COLOUR TAG (playtest 4, 10 Oct 2026)
//
// The HUD spec's §4 (24 Aug, agreed): "the JobMarker digit goes. Not on the device, not over customers." The build still
// floated a big "#2" in the job's colour over the device, across the pocket watch's dial in the bench close-up, and the
// ticket showed no number to match it. Now it is a tag in the job's colour and nothing else: a small round tag on a paper
// rim over the thing it belongs to, the same few pixels across at any distance (the cup's freshness ring is sized the
// same way). The ticket's tape is that colour, and so is the dot beside the customer's patience bar (UiPins): colour ties
// the device, the ticket and the person together, and finding the customer is search, not memory (the name pinned over
// whoever E acts on confirms it).
//
// Never over the work: hidden while the bench's close-up is up (whatever is on the mat), and while a conversation has the
// screen (the intake tray sits between Ace and the customer). Kept off the cup's freshness ring (it sits beside it). In
// first person the thing in Ace's own hands has none. 9 Nov 2026: and while Day 1's floor marker points at this job's place
// (FloorMarker.PointsAtJob), so nothing of the HUD sits in the ring from the roof.
//
// Show(number, colour) keeps its callers (CustomerBrain, EspressoMachine): the number is simply not shown any more.
// The tag is made in code while playing, with no collider, so it never takes E or the crosshair.
//
// 6 NOV 2026 (his playtest; Round 3's 3.5: "consistent"). His note (M55): "There's a blue dot on Valerie's, whereas Grace didn't
// have a blue dot. I wonder why that is." Asked where (a11) he wasn't sure, then in chat: "the blue dot however were on the item
// when customers would place on the intake tray, some were blue, some were green, some were purple, but some didn't have any, i
// just dont like inconsistency when i mentioned that, thats all." Only a device whose PREFAB carried a JobMarker ever got a tag:
// the pocket watch and the phone did, Grace's reunion camera had none, and nobody showed the thrift find's (E1 §3). So:
//   * EVERY DEVICE HAS ONE. On(device) gives the device's own tag, or makes one on it (a child of its root) when its prefab has
//     none: CustomerBrain tags every customer's device that goes on a tray this way, story devices included. Fixit Fidget ›
//     HUD › Tags 1 also gives every device prefab its own (DeviceTagSteps), so the prefabs agree with the game.
//   * THE THRIFT FIND WEARS A FIXED THRIFT TAG: the shop's brown (ThriftShelf.Tape, the find's tape on the bench card: it has no
//     customer, so no customer's colour) with a small price mark, an ink "$" on the brown. It is Ace's own, for sale, not
//     someone's. ThriftShelf makes the find; this file tags it a few times a second (TagTheFind). Once it is fixed and back on
//     its shelf, Builder C's paper price card ("$55" over "tonight", ThriftShelf.PriceTagShowing) is its tag and this one stands
//     aside (7 Nov 2026, C's request): one tag on the find, never two.
//   * The same tag, the same rules: the ticket's tape and the head dot are the job's colour exactly (JobTicket, UiPins). Off at
//     night, at the title and in the morning's intro too (the night has its own marks; the café's shots aren't the day yet).
// Labs: TagShowing, TagColour, IsThrift, PriceMarkShowing, and where the tag was last drawn on the screen (TagScreenCentre,
// TagScreenWidth): the Day 2 tags lab (Fixit Fidget › HUD › Tags 2) photographs it and finds its colour in the pixels.
// ---------------------------------------------------------------------------
[DefaultExecutionOrder(100)]   // after Billboard turns the marker, so the tag's place is this frame's
public class JobMarker : MonoBehaviour
{
    [SerializeField] private TMP_Text label;

    const float TagPixels = 15f;     // the tag's width at 1080p, its paper rim included
    const float ColourShare = .74f;  // the colour's share of that width
    const float GapPixels = 5f;      // between the top of the thing and the tag

    /// <summary>The name of a tag made while playing on a device whose prefab has none (6 Nov 2026).</summary>
    public const string MadeWhilePlaying = "JobMarker (made while playing)";
    /// <summary>The name of the tag Fixit Fidget › HUD › Tags 1 gives a device prefab that had none (DeviceTagSteps).</summary>
    public const string AddedByTheStep = "JobMarker (device tag)";

    static Material material;
    static ItemInspector inspector;
    static PlayerCarry carry;
    static CafeViewMode view;
    static float lookedAt = -10f;
    static float nextFindLook;
    static JobBase taggedFind;
    static bool watchingForFinds;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        material = null;
        inspector = null;
        carry = null;
        view = null;
        lookedAt = -10f;
        Canvas.willRenderCanvases -= TagTheFind;
        watchingForFinds = false;
        nextFindLook = 0f;
        taggedFind = null;
    }

    Transform tagRoot;
    SpriteRenderer rim, dot, price;
    JobBase job;
    Renderer[] solids;
    Camera cam;
    bool thrift;

    /// <summary>The job's colour, as last shown.</summary>
    public Color TagColour { get; private set; } = Color.white;
    /// <summary>The tag is drawn now.</summary>
    public bool TagShowing => tagRoot != null && gameObject.activeInHierarchy && tagRoot.gameObject.activeSelf;
    /// <summary>The job this tag belongs to (labs; null for a tag hung on something that isn't a job).</summary>
    public JobBase Job => job;
    /// <summary>Where the tag is now (the world).</summary>
    public Vector3 TagPosition => tagRoot != null ? tagRoot.position : transform.position;
    /// <summary>What the old label says (always nothing now: the digit is gone).</summary>
    public string LabelText => label != null ? label.text : "";
    /// <summary>6 Nov 2026: a thrift find's tag (the shop's brown and the price mark), not a customer's colour.</summary>
    public bool IsThrift => thrift;
    /// <summary>The price mark is drawn on it now (a thrift find's tag, showing).</summary>
    public bool PriceMarkShowing => TagShowing && price != null && price.gameObject.activeSelf;
    /// <summary>Where the tag's middle was last drawn, in screen pixels from the bottom left, and how wide (labs).</summary>
    public Vector2 TagScreenCentre { get; private set; }
    public float TagScreenWidth { get; private set; }

    /// <summary>
    /// The device's own tag: the JobMarker anywhere under it (its prefab's, or one made before), else one made now on its root
    /// while playing (6 Nov 2026, 3.5: Grace's reunion camera had none). Null outside Play when the prefab has none.
    /// </summary>
    public static JobMarker On(GameObject device)
    {
        if (device == null) return null;
        JobMarker marker = device.GetComponentInChildren<JobMarker>(true);
        if (marker != null || !Application.isPlaying) return marker;
        var go = new GameObject(MadeWhilePlaying);
        go.transform.SetParent(device.transform, false);
        return go.AddComponent<JobMarker>();   // its Awake puts it away at once, until Show
    }

    private void Awake()
    {
        // The prefabs' label still says "#1": it never shows (the HUD spec §4).
        SilenceLabel();
        Hide();
    }

    // The old text off, and its renderer with it (12 Oct): switched off, an empty text's renderer still had a place, and on the
    // phone that place was 70 cm along its length, so the bench measured a customer's phone as 77 cm long (DeviceBounds).
    void SilenceLabel()
    {
        if (label == null) return;
        label.text = "";
        label.enabled = false;
        Renderer r = label.GetComponent<Renderer>();
        if (r != null) r.enabled = false;
    }

    /// <summary>The job's tag, in its colour (the number is not shown: the HUD spec §4).</summary>
    public void Show(int number, Color color)
    {
        thrift = false;
        ShowTag(color);
    }

    /// <summary>Kept for any caller: the tag in its colour (no words over a person: their name is pinned when E is on them).</summary>
    public void ShowText(string text, Color color) => Show(0, color);

    /// <summary>
    /// 6 Nov 2026 (3.5): a thrift find's tag, fixed: the shop's brown (ThriftShelf.Tape, the find's tape on the bench card) with
    /// a small price mark, an ink "$". The find is nobody's, so it never wears a customer's colour.
    /// </summary>
    public void ShowThrift()
    {
        thrift = true;
        ShowTag(ThriftShelf.Tape);
    }

    public void Hide()
    {
        gameObject.SetActive(false);
    }

    void ShowTag(Color color)
    {
        TagColour = color;
        SilenceLabel();
        if (Application.isPlaying)
        {
            Build();
            if (dot != null) dot.color = new Color(color.r, color.g, color.b, 1f);
            if (price != null && price.gameObject.activeSelf != thrift) price.gameObject.SetActive(thrift);
            job = GetComponentInParent<JobBase>(true);
            solids = null;
        }
        gameObject.SetActive(true);
    }

    void Build()
    {
        if (tagRoot != null) return;
        tagRoot = new GameObject("Job colour tag").transform;
        tagRoot.SetParent(transform, false);
        rim = Part("Paper rim", UiSkin.Paper, 0, 1f, Disc);
        dot = Part("The job's colour", TagColour, 1, ColourShare, Disc);
        // The thrift find's price mark: ink on the brown, inside the colour (5.6:1 on ThriftShelf.Tape).
        price = Part("Price mark (a thrift find)", UiSkin.Ink, 2, ColourShare, PriceMark);
        price.gameObject.SetActive(false);
        tagRoot.gameObject.SetActive(false);
    }

    SpriteRenderer Part(string name, Color colour, int order, float size, Sprite sprite)
    {
        var part = new GameObject(name);
        part.transform.SetParent(tagRoot, false);
        part.transform.localScale = new Vector3(size, size, size);
        var renderer = part.AddComponent<SpriteRenderer>();
        renderer.sprite = sprite;
        if (TagMaterial != null) renderer.sharedMaterial = TagMaterial;
        renderer.color = colour;
        renderer.sortingOrder = order;
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        return renderer;
    }

    private void LateUpdate()
    {
        if (tagRoot == null) return;
        bool show = !Quiet() && !CardStandsIn();
        if (show)
        {
            if (cam == null || !cam.isActiveAndEnabled) cam = Camera.main;
            show = cam != null && Place();
        }
        if (tagRoot.gameObject.activeSelf != show) tagRoot.gameObject.SetActive(show);
    }

    // Out of the way: the bench's close-up is up, a conversation has the screen, the recap is up, or (in first person) it's
    // in Ace's own hands. 6 Nov 2026: and at night, at the title and in the morning's intro (the thrift find's tag is up all
    // day on its shelf; none of those are the café's day).
    bool Quiet()
    {
        if (ConversationController.AnyOpen || RecapUI.Showing) return true;
        if (TitleScreen.Up || UiPins.DayIntroPlaying || NightWalk.Instance != null && NightWalk.Instance.Active) return true;
        // 9 Nov 2026 (the director's run 3: from the roof the camera's tag sat inside the tray's ring): while Day 1's floor marker
        // points at this job's place, the ring is the pointer and the tag stands aside; it is back as the ring goes.
        if (job != null && FloorMarker.PointsAtJob(job)) return true;
        if (Time.unscaledTime - lookedAt > 2f && (inspector == null || carry == null))
        {
            lookedAt = Time.unscaledTime;
            carry = PlayerCarry.Instance;
            if (carry != null)
            {
                inspector = carry.GetComponent<ItemInspector>();
                view = carry.GetComponent<CafeViewMode>();
            }
            if (inspector == null) inspector = FindAnyObjectByType<ItemInspector>();
        }
        if (inspector != null && inspector.IsHoldingItem) return true;
        return job != null && carry != null && view != null && view.FirstPersonSelected && carry.Contains(job);
    }

    // 7 Nov 2026 (Builder C's request, Round 3's 3.9): C's paper price card ("$55" over "tonight") stands at the fixed find's front
    // while it waits on its shelf, and then the card is the find's tag: this one stands aside, so the find wears one tag, not two.
    // Before it is fixed, and anywhere off its shelf, it wears this one. (ThriftShelf updates before this LateUpdate at 100, so
    // there is no frame with both.)
    bool CardStandsIn()
    {
        if (!thrift || job == null) return false;
        ThriftShelf shelf = ThriftShelf.Instance;
        return shelf != null && shelf.PriceTagShowing && shelf.Find == job;
    }

    // Over the top of the thing on the screen, the same size at any distance.
    bool Place()
    {
        Vector3 top = TopOfTheThing();
        Vector3 s = cam.WorldToScreenPoint(top);
        if (s.z <= cam.nearClipPlane) return false;
        float scale = Mathf.Max(.5f, Screen.height / 1080f);
        float width = TagPixels * scale;
        float worldPerPixel = cam.orthographic ? cam.orthographicSize * 2f / Mathf.Max(1, Screen.height)
            : 2f * s.z * Mathf.Tan(cam.fieldOfView * Mathf.Deg2Rad * .5f) / Mathf.Max(1, Screen.height);
        s.y += GapPixels * scale + width * .5f;
        // A cup's freshness ring sits right there (DrinkFreshnessRing): the tag sits beside it, to its left.
        if (job is DrinkJob)
        {
            Transform ring = job.transform.Find("Cup freshness indicator");
            if (ring != null && ring.gameObject.activeSelf)
                s.x -= 10f * Mathf.Clamp(Screen.height / 900f, .7f, 1.4f) + 4f * scale + width * .5f;
        }
        TagScreenCentre = new Vector2(s.x, s.y);
        TagScreenWidth = width;
        tagRoot.position = cam.ScreenToWorldPoint(s);
        tagRoot.rotation = Quaternion.LookRotation(tagRoot.position - cam.transform.position, cam.transform.up);
        // The disc is one unit across at a scale of one: the tag's width in metres at its distance, whatever it hangs from.
        float parent = Mathf.Max(1e-5f, Mathf.Abs(transform.lossyScale.x));
        float world = width * worldPerPixel / parent;
        tagRoot.localScale = new Vector3(world, world, world);
        return true;
    }

    // The top middle of what's drawn of the device or cup (not the tag itself, not its old label); the marker's own place
    // when it hangs from something that isn't a job.
    Vector3 TopOfTheThing()
    {
        if (job == null) return transform.position;
        if (solids == null) solids = job.GetComponentsInChildren<Renderer>(true);
        bool any = false;
        Bounds b = default;
        foreach (Renderer r in solids)
        {
            if (r == null || r.transform.IsChildOf(transform) || !DeviceBounds.Counts(r)) continue;
            if (!any) { b = r.bounds; any = true; }
            else b.Encapsulate(r.bounds);
        }
        return any ? new Vector3(b.center.x, b.max.y, b.center.z) : transform.position;
    }

    // ------------------------------------------------------------------ the thrift find, tagged (6 Nov 2026)

    // ThriftShelf (another builder's file) makes today's find; it is tagged from here, a few times a second, just before the
    // canvases are drawn: the find's own tag (its prefab's, or one made on it) in the thrift style. Nothing to do once it is.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void WatchForTheFind()
    {
        if (watchingForFinds) return;
        watchingForFinds = true;
        Canvas.willRenderCanvases += TagTheFind;
    }

    static void TagTheFind()
    {
        if (!Application.isPlaying || Time.unscaledTime < nextFindLook) return;
        nextFindLook = Time.unscaledTime + .25f;
        ThriftShelf shelf = ThriftShelf.Instance;
        JobBase find = shelf != null ? shelf.Find : null;
        if (find == null || find == taggedFind) return;
        JobMarker marker = On(find.gameObject);
        if (marker == null) return;
        marker.ShowThrift();
        taggedFind = find;
    }

    // ------------------------------------------------------------------ the disc and the price mark, drawn in code once

    // 8 Nov 2026 (Round 6; his call 7, icons as files): the disc and the price mark are files first in the icons' folder
    // (mark/mark-job-tag-disc.png, mark/mark-job-tag-price.png), found by name through IconLibrary, each one unit across like
    // the painter's (64 pixels a unit at 64 px; a file drawn larger is still one unit) and the "$" with its mipmaps; drawn here
    // when there is no file, exactly as before. Fixit Fidget › Art › Icons 1 writes each painter's picture as its file.
    public static readonly IconLibrary.Entry DiscPicture = new IconLibrary.Entry("mark-job-tag-disc", 64, 64, PaintDisc, pixelsPerUnit: 64f);
    public static readonly IconLibrary.Entry PriceMarkPicture = new IconLibrary.Entry("mark-job-tag-price", 64, 64, PaintPriceMark,
        pixelsPerUnit: 64f, mipmaps: true, trilinear: true);

    /// <summary>JobMarker's pictures (the icons' registry).</summary>
    public static IconLibrary.Entry[] Pictures => new[] { DiscPicture, PriceMarkPicture };

    static Sprite Disc => IconLibrary.Get(DiscPicture);
    static Sprite PriceMark => IconLibrary.Get(PriceMarkPicture);

    // A white disc one unit across, its edge smoothed (the renderer tints it).
    static Sprite PaintDisc()
    {
        const int size = 64;
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
        {
            name = "Job tag - disc", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, hideFlags = HideFlags.DontSave,
        };
        var pixels = new Color32[size * size];
        float centre = size / 2f, radius = size / 2f - 1f;
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float d = Vector2.Distance(new Vector2(x + .5f, y + .5f), new Vector2(centre, centre));
                pixels[y * size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(Mathf.Clamp01(radius - d + .5f) * 255f));
            }
        texture.SetPixels32(pixels);
        texture.Apply(false, true);
        Sprite disc = Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(.5f, .5f), size, 0, SpriteMeshType.FullRect);
        disc.name = texture.name;
        disc.hideFlags = HideFlags.DontSave;
        return disc;
    }

    // The price mark, a white "$" one unit across (the renderer tints it ink): an S of two arcs with a bar through it, drawn
    // as distances to its strokes so its edges are smooth, with mipmaps (it is drawn about 9 px tall on a 1080p tag, where a
    // texture without them sparkles).
    static Sprite PaintPriceMark()
    {
        const int size = 64;
        const float sStroke = 6.5f, barStroke = 5f;
        // The S: the upper bowl from its upper right round the top and down the left to the middle, then the lower bowl from
        // the middle round the right and down to its lower left (y up, the texture's own 64 px).
        var curve = new System.Collections.Generic.List<Vector2>();
        for (float upper = 25f; upper <= 270f; upper += 7f)
            curve.Add(new Vector2(32f, 41f) + 9f * new Vector2(Mathf.Cos(upper * Mathf.Deg2Rad), Mathf.Sin(upper * Mathf.Deg2Rad)));
        for (float lower = 90f; lower >= -155f; lower -= 7f)
            curve.Add(new Vector2(32f, 23f) + 9f * new Vector2(Mathf.Cos(lower * Mathf.Deg2Rad), Mathf.Sin(lower * Mathf.Deg2Rad)));
        Vector2 barTop = new Vector2(32f, 57f), barFoot = new Vector2(32f, 7f);
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, true)
        {
            name = "Job tag - price mark", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear, hideFlags = HideFlags.DontSave,
        };
        var pixels = new Color32[size * size];
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                var p = new Vector2(x + .5f, y + .5f);
                float toS = float.MaxValue;
                for (int i = 1; i < curve.Count; i++) toS = Mathf.Min(toS, ToSegment(p, curve[i - 1], curve[i]));
                float toBar = ToSegment(p, barTop, barFoot);
                float alpha = Mathf.Max(Mathf.Clamp01(sStroke * .5f - toS + .5f), Mathf.Clamp01(barStroke * .5f - toBar + .5f));
                pixels[y * size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(alpha * 255f));
            }
        texture.SetPixels32(pixels);
        texture.Apply(true, true);
        Sprite priceMark = Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(.5f, .5f), size, 0, SpriteMeshType.FullRect);
        priceMark.name = texture.name;
        priceMark.hideFlags = HideFlags.DontSave;
        return priceMark;
    }

    static float ToSegment(Vector2 p, Vector2 a, Vector2 b)
    {
        Vector2 ab = b - a;
        float t = ab.sqrMagnitude > 1e-6f ? Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude) : 0f;
        return (a + ab * t - p).magnitude;
    }

    // The plain sprite shader the cup's freshness ring already draws with (DrinkFreshnessRing): unlit, no shadows.
    static Material TagMaterial
    {
        get
        {
            if (material != null) return material;
            Shader shader = Shader.Find("Sprites/Default");
            if (shader == null) return null;
            material = new Material(shader) { name = "Job tag (while playing)", hideFlags = HideFlags.DontSave };
            return material;
        }
    }
}
