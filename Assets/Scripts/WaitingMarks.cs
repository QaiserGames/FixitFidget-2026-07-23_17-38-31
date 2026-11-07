using System.Collections.Generic;
using UnityEngine;

// ---------------------------------------------------------------------------
// THE WAITING JOBS, MARKED IN THE WORLD (7 Nov 2026, Round 5; his D4 A of 1 Nov: "make the waiting jobs visible, not written")
//
// His words: "I wouldn't know that now we can now work on other things" (N100, 1 Nov, 24:08); on 6 Nov, "There's a lot of downtime
// while I'm waiting for customers to even get to the register" (M66). Observer B: in 5 of 8 idle stretches a waiting job was on
// offer and he took it twice; the plan's reading, "He skipped jobs he couldn't see": the Now line names one thing in words in a
// corner, and from above the find on its shelf is hidden behind the crate's back board, a cup on a table is a few pixels.
//
// So, while nobody needs Ace (a customer always wins: the moment somebody does, they fade), each waiting job there is wears a ring
// in the café, in G's grammar (Round 3, his N4 a: "rings on things, discs on the floor at places"; GuideMark): the same ring, the
// same two tones (BenchOutline.Guide's amber over its ink), the same screen-size rule (the thing's projected size plus a margin,
// never under 30 px nor over 72 at 1080p; 48 at least round a head), drawn over the scene so a shelf's board never hides it.
// What tells them apart from the Now line's one mark is that these are still: no breath, no pop, no sound, a thinner stroke a
// little dimmer (D5 stands: "nothing else bounces"; the Now line's one ring is the one that moves). The thing the Now line names
// keeps its own ring (GuideMark) and gets none of these, so nothing is ringed twice:
//   * THE FIND on offer (on its shelf, or begun on the bench's corner): ringed, and LIT on its shelf, a small warm light in its
//     cubby (a thrift shop's display lamp: objects are objects) while it waits there by day, fixed or not; its price tag is the
//     ones it already wears (Round 3: G's brown "$" tag on offer, C's "$55 · tonight" card once fixed);
//   * EACH TABLE with cups on it: ringed round its cups (the mess badge over it stays: it says what);
//   * EACH GUEST WITH GOSSIP: ringed round their head (the "…" badge over it stays: from above it is 64 px, Juice).
// The refill isn't here: when it is wanted it is first in the Now line's order, so the Now line names it (its ring and its disc).
// Hidden wherever the Now line's mark is (a talk, a close-up, the bench, the recap, the title, the morning's intro, the night).
// Made by CustomerSpawner while playing (no scene change), on a screen canvas of its own just under GuideMark's (27 < 28).
// The labs read Count, TryGet, FindLit and FindLightPoint (WaitingJobsCheck: each job marked in the world, from above and in
// first person, in the photo's pixels); for the pixels they switch the rings' canvas (RingsCanvas) and the lamp (LabLampOff) off
// for one frame and compare.
// ---------------------------------------------------------------------------
[DisallowMultipleComponent]
public sealed class WaitingMarks : MonoBehaviour
{
    public const int SortingOrder = 27;
    /// <summary>The ring's stroke and its ink band (the Now line's are 4 and 2.5), and its alpha (the Now line's breathes .78-1).</summary>
    public const float Stroke = 3f, Inner = 2f, RingAlpha = .8f;
    /// <summary>They come in and go over this long (UiClock), so a customer walking up never flickers them.</summary>
    public const float FadeSeconds = .25f;
    /// <summary>How often the room's waiting jobs are looked over (seconds of UiClock): the rings follow their things every frame.</summary>
    public const float LookEvery = .25f;
    /// <summary>The find's lamp: warm, small, no shadows (inside the crate's cubby: it lights the find and the cubby, not the bench).</summary>
    public static readonly Color LampColour = new Color(1f, .83f, .58f);
    public const float LampRange = .45f, LampIntensity = 1.6f, LampAbove = .07f;

    public static WaitingMarks Instance { get; private set; }

    /// <summary>For a lab's photo: true keeps the find's lamp off (one frame, to see what it lights). Never set by the game.</summary>
    public static bool LabLampOff;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        Instance = null;
        LabLampOff = false;
    }

    /// <summary>
    /// One ring as drawn this frame: its job, what it's on, and on the screen (pixels from the bottom left) its middle, its outer
    /// edge (radius), the middle of its amber stroke (middle) and that stroke's width (stroke).
    /// </summary>
    public struct Drawn
    {
        public Downtime.Job job;
        public Transform person, thing;
        public Vector3 point;
        public Vector2 centre;
        public float radius, middle, stroke;
    }

    Canvas canvas;
    RectTransform root;
    CanvasGroup group;
    Camera cam;
    PlayerInteractor player;
    readonly List<Downtime.Spot> spots = new List<Downtime.Spot>();
    readonly List<BenchRing> rings = new List<BenchRing>();
    readonly List<Drawn> drawn = new List<Drawn>();
    float nextLook, alpha;
    Light lamp;

    /// <summary>How many rings are drawn now (faded in: alpha over a half).</summary>
    public static int Count => Instance != null && Instance.alpha > .5f ? Instance.drawn.Count : 0;
    /// <summary>The rings as drawn this frame (empty while hidden).</summary>
    public static IReadOnlyList<Drawn> DrawnNow => Instance != null ? Instance.drawn : (IReadOnlyList<Drawn>)System.Array.Empty<Drawn>();
    /// <summary>The rings' alpha now (0 hidden, 1 fully in).</summary>
    public static float Alpha => Instance != null ? Instance.alpha : 0f;

    /// <summary>The ring drawn on <paramref name="what"/> (a guest, the find) this frame, if any.</summary>
    public static bool TryGet(Transform what, out Drawn ring)
    {
        ring = default;
        if (Instance == null || what == null || Instance.alpha <= .5f) return false;
        foreach (Drawn d in Instance.drawn)
            if (d.person == what || d.thing == what) { ring = d; return true; }
        return false;
    }

    /// <summary>The ring drawn on the table whose cups' middle is within <paramref name="reach"/> of <paramref name="at"/>, if any.</summary>
    public static bool TryGetTable(Vector3 at, float reach, out Drawn ring)
    {
        ring = default;
        if (Instance == null || Instance.alpha <= .5f) return false;
        foreach (Drawn d in Instance.drawn)
        {
            if (d.job != Downtime.Job.Table) continue;
            Vector3 gap = d.point - at;
            gap.y = 0f;
            if (gap.magnitude <= reach) { ring = d; return true; }
        }
        return false;
    }

    /// <summary>The find's lamp is lit in its cubby now, and where it is.</summary>
    public static bool FindLit => Instance != null && Instance.lamp != null && Instance.lamp.enabled && Instance.lamp.gameObject.activeInHierarchy;
    public static Vector3 FindLightPoint => FindLit ? Instance.lamp.transform.position : Vector3.zero;
    /// <summary>The rings' own canvas (a lab switches it off for a frame to find the rings in the photo's pixels).</summary>
    public static Canvas RingsCanvas => Instance != null ? Instance.canvas : null;

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(this); return; }
        Instance = this;
        canvas = UiSkin.ScreenCanvas("Waiting jobs' marks (while playing)", null, SortingOrder);
        canvas.gameObject.hideFlags = PlaySessionLeftovers.RuntimeFlags;
        root = (RectTransform)canvas.transform;
        group = canvas.gameObject.AddComponent<CanvasGroup>();
        group.blocksRaycasts = false;
        group.interactable = false;
        group.alpha = 0f;
    }

    void OnEnable() => Canvas.willRenderCanvases += PlaceRings;

    void OnDisable()
    {
        Canvas.willRenderCanvases -= PlaceRings;
        if (lamp != null) lamp.enabled = false;
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
        if (canvas != null) Destroy(canvas.gameObject);
        if (lamp != null) Destroy(lamp.gameObject);
    }

    void Update()
    {
        if (UiClock.Now >= nextLook)
        {
            nextLook = UiClock.Now + LookEvery;
            Downtime.WaitingNow(spots);
        }
        bool show = Wanted() && spots.Count > 0;
        // 7 Nov 2026 (run 2 on his Mac, the day intro's lab: "Waiting jobs' marks" still showing a second into the morning): the
        // fade runs on the UI's clock, and the morning's intro, the title and the phone hold that clock (UiClock.Hold), so rings
        // that were up stayed up under them. With the clock held and the rings not wanted, they go at once.
        if (!show && UiClock.Held) alpha = 0f;
        else alpha = Mathf.MoveTowards(alpha, show ? 1f : 0f, UiClock.Delta / FadeSeconds);
        if (group != null) group.alpha = alpha;
        Lamp();
    }

    // Shown while nobody needs Ace and nothing has the screen that the Now line's mark gives way to (GuideMark.Hidden's list).
    bool Wanted()
    {
        DayClock clock = DayClock.Instance;
        if (clock == null || clock.DayOver) return false;
        if (TitleScreen.Up || UiPins.DayIntroPlaying || RecapUI.Showing || ConversationController.AnyOpen) return false;
        if (NightWalk.Instance != null && NightWalk.Instance.Active) return false;
        if (ItemInspector.Working) return false;
        PlayerInteractor ace = Ace();
        if (ace != null && ace.InCloseUp) return false;
        return Downtime.NobodyNeedsAce;
    }

    PlayerInteractor Ace()
    {
        if (player == null)
        {
            PlayerCarry carry = PlayerCarry.Instance;
            if (carry != null) player = carry.GetComponent<PlayerInteractor>();
        }
        return player;
    }

    // The thing the Now line names wears its own ring (GuideMark): this one stands aside for it, so nothing is ringed twice.
    static bool NamedByTheLine(Downtime.Spot spot)
    {
        GuideMark mark = GuideMark.Instance;
        if (mark == null) return false;
        if (spot.person != null) return mark.Who == spot.person;
        if (spot.thing != null) return mark.Follow == spot.thing;
        if (mark.Who != null || mark.Follow != null || mark.Point == Vector3.zero) return false;
        Vector3 gap = mark.Point - spot.point;
        gap.y = 0f;
        return gap.magnitude <= Downtime.TableReach;
    }

    // Just before the canvases are drawn, after every camera has moved (GuideMark's moment): each ring on its thing at screen size.
    void PlaceRings()
    {
        drawn.Clear();
        if (canvas == null) return;
        if (alpha <= 0f) { HideRingsFrom(0); return; }
        if (cam == null || !cam.isActiveAndEnabled) cam = Camera.main;
        if (cam == null) { HideRingsFrom(0); return; }
        float scale = canvas.scaleFactor > 0f ? canvas.scaleFactor : 1f;
        int used = 0;
        foreach (Downtime.Spot spot in spots)
        {
            if (NamedByTheLine(spot)) continue;
            Vector3 world;
            float metres, least = GuideMark.MinRadius;
            if (spot.person != null)
            {
                world = Barks.HeadPointOf(spot.person);
                metres = GuideMark.HeadRadius;
                least = GuideMark.PersonMinRadius;
            }
            else if (spot.thing != null)
            {
                bool drawnBox = DeviceBounds.TryGet(spot.thing.gameObject, out Bounds box);
                world = drawnBox ? box.center : spot.thing.position;
                metres = drawnBox ? Mathf.Max(.02f, box.extents.magnitude) : Mathf.Max(.02f, spot.radius);
            }
            else
            {
                world = spot.point;
                metres = Mathf.Max(.05f, spot.radius);
            }
            Vector3 s = cam.WorldToScreenPoint(world);
            if (s.z <= cam.nearClipPlane || s.x < 0f || s.y < 0f || s.x > Screen.width || s.y > Screen.height) continue;
            Vector3 edge = cam.WorldToScreenPoint(world + cam.transform.right * metres);
            float projected = ((Vector2)edge - (Vector2)s).magnitude / scale;
            float size = Mathf.Clamp(projected + GuideMark.Pad, least, GuideMark.MaxRadius);
            BenchRing ring = RingAt(used++);
            ring.Shape(size, Stroke, false, Inner, new Color(BenchOutline.GuideInk.r, BenchOutline.GuideInk.g, BenchOutline.GuideInk.b, RingAlpha));
            ring.color = new Color(BenchOutline.Guide.r, BenchOutline.Guide.g, BenchOutline.Guide.b, RingAlpha);
            ring.rectTransform.anchoredPosition = new Vector2(s.x / scale, s.y / scale);
            if (!ring.gameObject.activeSelf) ring.gameObject.SetActive(true);
            drawn.Add(new Drawn
            {
                job = spot.job, person = spot.person, thing = spot.thing, point = world,
                centre = new Vector2(s.x, s.y), radius = (size + Stroke * .5f) * scale, middle = size * scale, stroke = Stroke * scale,
            });
        }
        HideRingsFrom(used);
    }

    BenchRing RingAt(int index)
    {
        while (rings.Count <= index)
        {
            var go = new GameObject("Waiting job's ring", typeof(RectTransform), typeof(CanvasRenderer));
            go.transform.SetParent(root, false);
            BenchRing ring = go.AddComponent<BenchRing>();
            ring.raycastTarget = false;
            RectTransform r = ring.rectTransform;
            r.anchorMin = r.anchorMax = Vector2.zero;
            r.pivot = new Vector2(.5f, .5f);
            go.SetActive(false);
            rings.Add(ring);
        }
        return rings[index];
    }

    void HideRingsFrom(int index)
    {
        for (int i = index; i < rings.Count; i++)
            if (rings[i] != null && rings[i].gameObject.activeSelf) rings[i].gameObject.SetActive(false);
    }

    // The find lit on its shelf: while it waits there by day (on offer, or fixed and waiting to sell at closing), a small warm lamp
    // just over it in its cubby. Off on the bench's corner, in the close-up, at night, at the recap and once it has sold.
    void Lamp()
    {
        ThriftShelf shelf = ThriftShelf.Instance;
        DayClock clock = DayClock.Instance;
        bool on = !LabLampOff && shelf != null && shelf.Find != null && shelf.OnTheShelf && clock != null && !clock.DayOver
                  && (NightWalk.Instance == null || !NightWalk.Instance.Active) && (shelf.Finished || Downtime.FindWanted);
        if (!on)
        {
            if (lamp != null && lamp.enabled) lamp.enabled = false;
            return;
        }
        if (lamp == null)
        {
            var go = new GameObject("The thrift find's lamp (while playing)") { hideFlags = PlaySessionLeftovers.RuntimeFlags };
            lamp = go.AddComponent<Light>();
            lamp.type = LightType.Point;
            lamp.color = LampColour;
            lamp.range = LampRange;
            lamp.intensity = LampIntensity;
            lamp.shadows = LightShadows.None;
            lamp.renderMode = LightRenderMode.Auto;
        }
        Vector3 top = DeviceBounds.TryGet(shelf.Find.gameObject, out Bounds b) ? new Vector3(b.center.x, b.max.y, b.center.z) : shelf.Find.transform.position;
        lamp.transform.position = top + Vector3.up * LampAbove;
        if (!lamp.enabled) lamp.enabled = true;
    }
}
