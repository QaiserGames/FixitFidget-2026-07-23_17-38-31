using UnityEngine;

// ---------------------------------------------------------------------------
// THE ONE MARK ON THE THING THE NOW LINE NAMES (his playtest of 1 Nov 2026; his decision D5 of 2 Nov: "One Now line (an icon
// and up to six words) plus one mark on the thing it names; nothing else bounces.")
//
// His words: "I want it to be flashing so it's kind of like bouncing up and down for the player to know what exactly
// they're gonna be picking up" (N013, 02:51); "I need to know where the next thing is. So I need this to start bouncing"
// (N079, 19:20); "See now, this is so small. It needs to bounce." (N083, 20:18: Saamin's pocket watch, 5 cm of gold on the
// counter seen from the overhead camera); observer A: 47 s to pick Grace's camera off the intake tray, 6 s looking for Omar
// with his fixed phone in hand. The words over things were the only pointer, and a 5 cm watch bouncing from 15 m up is still
// 5 cm. So:
//
//   * ONE MARK. A ring drawn on the screen round the one thing the Now line names (DayOneGuideUI says which: the device on
//     the tray, the customer to hand to, the bench mat, the drinks machine, the shelf, a dirty table, a guest), at SCREEN
//     SIZE: its radius is the thing's own projected size plus a margin, never under MinRadius (30 px at 1080p) and never over
//     MaxRadius (72), so a watch from above and Grace's head from a metre away both get a ring a thumb wide. Two tones, the
//     bench's own (BenchOutline.Guide amber outside, its ink inside), so it reads on the pale counter, the slate mat and the
//     oak floor alike; it breathes once every 1.2 s (the amber brightens, the ring grows 3 px: his "bouncing") and pops in
//     at 1.6x when it lands on a new thing, with one soft pop (the badges' own cue, juice.emote; the Now line's tick stands
//     aside for it that frame). In both views: the overhead and first person; off the screen it waits (the pin at the edge
//     still points from above).
//   * NOTHING ELSE BOUNCES. The pins (UiPins) are labels now, an icon and one word, and stand still; the only other thing
//     that moves in the café is this.
//   * Hidden wherever the pins are: a conversation, the recap, the morning's intro, the title, a close-up (the bench has its
//     glow, the drinks machine its own light), and all night (the night has its own marks).
//
// Made in code while playing, on a screen canvas of its own under the pins (28 < 30), reusing the bench's ring graphic
// (BenchRing). Timed on UiClock, so it holds while the phone pauses and breathes the same at 15 fps as at 60.
// ---------------------------------------------------------------------------
public sealed class GuideMark : MonoBehaviour
{
    public const int SortingOrder = 28;

    // ---- the ring (reference pixels, 1920 x 1080) ----
    /// <summary>The ring's radius: the thing's projected size plus Pad, never under MinRadius nor over MaxRadius.</summary>
    public const float MinRadius = 30f, MaxRadius = 72f, Pad = 10f;
    /// <summary>Round a person's head the ring is at least this: outside their patience bar (UiPins: 84 px wide, just under the head point).</summary>
    public const float PersonMinRadius = 48f;
    /// <summary>The amber stroke and the ink band just inside it.</summary>
    public const float Stroke = 4f, Inner = 2.5f;
    /// <summary>The breath: once every Breath seconds the ring grows BreathGrow px and its amber brightens; its alpha never under AlphaLow.</summary>
    public const float Breath = 1.2f, BreathGrow = 3f, AlphaLow = .78f;
    /// <summary>Landing on a new thing: from PopFrom times its size down to its size over PopSeconds.</summary>
    public const float PopSeconds = .28f, PopFrom = 1.6f;
    /// <summary>A person's head, for the ring's size (metres).</summary>
    public const float HeadRadius = .16f;
    /// <summary>The one soft sound as the mark lands on a new thing: the badges' pop (SoundBank juice.emote).</summary>
    public const string PopCue = "juice.emote";
    public const float PopVolume = .7f;

    public static GuideMark Instance { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() => Instance = null;

    /// <summary>The mark of this Play session (made on first use; nothing outside Play).</summary>
    public static GuideMark Ensure()
    {
        if (Instance != null) return Instance;
        if (!Application.isPlaying) return null;
        var go = new GameObject("Guide mark (while playing)") { hideFlags = PlaySessionLeftovers.RuntimeFlags };
        return go.AddComponent<GuideMark>();
    }

    Canvas canvas;
    RectTransform root;
    BenchRing ring;
    Camera cam;
    PlayerInteractor player;
    bool wanted, placed;
    Transform who, follow, lastWho, lastFollow;
    Vector3 point, lastPoint;
    float worldRadius;
    float poppedAt = -10f;
    int pops;
    Vector2 centre;
    float radius, steadyRadius;

    // ------------------------------------------------------------------ what the game calls

    /// <summary>
    /// The mark on <paramref name="person"/>'s head, or on the thing <paramref name="followThing"/> (its drawn middle, each
    /// frame), or at <paramref name="at"/> (a station's point) with the thing's size <paramref name="radius"/> (metres). True
    /// when it landed on a new thing this call (it popped, with its sound).
    /// </summary>
    public bool Show(Transform person, Vector3 at, float radius, Transform followThing)
    {
        bool changed = person != lastWho || followThing != lastFollow
            || person == null && followThing == null && (at - lastPoint).sqrMagnitude > .25f;
        wanted = true;
        who = lastWho = person;
        follow = lastFollow = followThing;
        point = lastPoint = at;
        worldRadius = Mathf.Max(.02f, radius);
        if (!changed) return false;
        poppedAt = UiClock.Now;
        pops++;
        Sfx.Play2D(PopCue, PopVolume);
        return true;
    }

    public void Hide() => wanted = false;

    // ------------------------------------------------------------------ what checks read

    /// <summary>The ring is drawn now (wanted, nothing hides it, its thing on the screen).</summary>
    public bool Showing => wanted && placed && ring != null && ring.gameObject.activeSelf;
    public Transform Who => wanted ? who : null;
    public Transform Follow => wanted ? follow : null;
    public Vector3 Point => wanted ? point : Vector3.zero;
    /// <summary>The ring as last drawn: its middle and its radius in screen pixels (from the bottom left).</summary>
    public Vector2 ScreenCentre => centre;
    public float ScreenRadius => radius;
    public float ScreenTop => centre.y + radius;
    /// <summary>
    /// The ring's top at its widest breath, without the breath and the landing pop (screen pixels): what a pin over the same thing
    /// clears, so the pin stands still (FIX 2, 2 Nov 2026; the Day 1 guide lab on his Mac: "no pin bobbed (460 samples moved
    /// while its thing stood still)": the pin rode the ring's breath, 3 px up and down every 1.2 s).
    /// </summary>
    public float ScreenTopSteady => centre.y + steadyRadius;
    public float ScreenRadiusSteady => steadyRadius;
    /// <summary>How many times it has landed on a new thing, and when it last did (UiClock).</summary>
    public int Pops => pops;
    public float PoppedAt => poppedAt;
    public bool Popping => UiClock.Now - poppedAt < PopSeconds;

    // ------------------------------------------------------------------ making it

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        canvas = UiSkin.ScreenCanvas("Guide mark", transform, SortingOrder);
        root = (RectTransform)canvas.transform;
        var go = new GameObject("Ring", typeof(RectTransform));
        go.transform.SetParent(root, false);
        ring = go.AddComponent<BenchRing>();
        ring.raycastTarget = false;
        RectTransform r = ring.rectTransform;
        r.anchorMin = r.anchorMax = Vector2.zero;
        r.pivot = new Vector2(.5f, .5f);
        go.SetActive(false);
    }

    void OnEnable() => Canvas.willRenderCanvases += Place;

    void OnDisable() => Canvas.willRenderCanvases -= Place;

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    // Everything the pins hide for hides this too (UiPins.Hidden), and the night.
    bool Hidden()
    {
        if (TitleScreen.Up || UiPins.DayIntroPlaying || RecapUI.Showing || ConversationController.AnyOpen) return true;
        if (NightWalk.Instance != null && NightWalk.Instance.Active) return true;
        if (player == null)
        {
            PlayerCarry carry = PlayerCarry.Instance;
            if (carry != null) player = carry.GetComponent<PlayerInteractor>();
        }
        return player != null && player.InCloseUp || ItemInspector.Working;
    }

    // The followed thing's drawn parts (DeviceBounds' rule), found once per thing: its box each frame allocates nothing.
    readonly System.Collections.Generic.List<Renderer> followRenderers = new();
    Transform followRenderersOf;

    bool FollowBounds(out Bounds bounds)
    {
        bounds = default;
        if (follow == null) return false;
        if (followRenderersOf != follow)
        {
            followRenderersOf = follow;
            followRenderers.Clear();
            follow.GetComponentsInChildren(true, followRenderers);
        }
        bool any = false;
        foreach (Renderer r in followRenderers)
        {
            if (!DeviceBounds.Counts(r)) continue;
            if (!any) { bounds = r.bounds; any = true; }
            else bounds.Encapsulate(r.bounds);
        }
        return any;
    }

    // Just before the canvases are drawn, after every camera has moved (as the pins and the barks are placed).
    void Place()
    {
        if (canvas == null || ring == null) return;
        if (cam == null || !cam.isActiveAndEnabled) cam = Camera.main;
        bool on = wanted && cam != null && !Hidden();
        Vector3 world = point;
        float r = worldRadius;
        if (on)
        {
            if (who != null)
            {
                world = Barks.HeadPointOf(who);
                r = HeadRadius;
            }
            else if (follow != null)
            {
                if (FollowBounds(out Bounds b)) { world = b.center; r = Mathf.Max(.02f, b.extents.magnitude); }
                else world = follow.position;
            }
        }
        Vector3 s = default;
        if (on)
        {
            s = cam.WorldToScreenPoint(world);
            on = s.z > cam.nearClipPlane && s.x >= 0f && s.y >= 0f && s.x <= Screen.width && s.y <= Screen.height;
        }
        placed = on;
        if (ring.gameObject.activeSelf != on) ring.gameObject.SetActive(on);
        if (!on) return;

        float scale = canvas.scaleFactor > 0f ? canvas.scaleFactor : 1f;
        float now = UiClock.Now;
        // The thing's size on the screen: a sphere of its radius seen side on.
        Vector3 edge = cam.WorldToScreenPoint(world + cam.transform.right * r);
        float projected = ((Vector2)edge - (Vector2)s).magnitude / scale;
        float breath = .5f - .5f * Mathf.Cos(now * Mathf.PI * 2f / Breath);
        float pop = Mathf.Clamp01((now - poppedAt) / PopSeconds);
        float landing = Mathf.Lerp(PopFrom, 1f, 1f - (1f - pop) * (1f - pop));
        float least = who != null ? PersonMinRadius : MinRadius;
        float steady = Mathf.Clamp(projected + Pad, least, MaxRadius);
        float size = (steady + Mathf.Lerp(-BreathGrow, BreathGrow, breath)) * landing;
        float alpha = Mathf.Lerp(AlphaLow, 1f, breath);
        Color outer = Color.Lerp(BenchOutline.Guide, BenchOutline.GuideSoft, breath);
        Color inner = BenchOutline.GuideInk;
        ring.Shape(size, Stroke, false, Inner, new Color(inner.r, inner.g, inner.b, alpha));
        ring.color = new Color(outer.r, outer.g, outer.b, alpha);
        ring.rectTransform.anchoredPosition = new Vector2(s.x / scale, s.y / scale);
        centre = new Vector2(s.x, s.y);
        radius = (size + Stroke * .5f) * scale;
        steadyRadius = (steady + BreathGrow + Stroke * .5f) * scale;
    }
}
