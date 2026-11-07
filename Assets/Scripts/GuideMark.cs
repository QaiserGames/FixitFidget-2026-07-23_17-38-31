using UnityEngine;
using UnityEngine.UI;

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
//
// 6 NOV 2026 (his playtest; his pick N4 a: "Rings on things, discs on the floor at places, and the bench opens itself"). His
// words, the third time the ask came back: "like in Grand Theft Auto, the floor itself is highlighting in a circle ... So we
// then know where the bench is rather than just saying bench." (Day 1) and "what we should do instead is just highlight on the
// floor where the player should have to go so that when the player is there, they just know automatically, hey, you're at the
// right location" (Day 2). A ring on a thing says "this"; a disc on the floor says "here". So, beside the ring:
//   * THE FLOOR DISC. When the Now line names a PLACE (the bench, the counter, the drinks machine, the back shelf, the thrift
//     shelf, the intake tray: Place), a soft disc lies on the floor where Ace stands to use it (DayOneGuideUI works out the
//     point: the station's stand point, the counter's staff side across from the device on the tray, the floor in front of a
//     shelf). Drawn on this canvas as the floor circle looks from the camera (flatter the further along the floor it lies), so
//     the counter or the bench never hides it from above, and SCREEN-SIZED: its half width is DiscWorldRadius on the floor,
//     never under DiscMinRadius (34 px at 1080p) or over DiscMaxRadius (84). The ring's family: its amber rim over the ink band,
//     a soft amber fill, breathing with the ring, popping in at 1.6x with the same one soft sound when it appears on a new
//     place (the ring and the disc landing in the same frame make one sound, not two: PopSound). From above and in first person.
//   * "YOU'RE AT THE RIGHT LOCATION": when Ace steps onto it (ArriveRadius), it brightens once and goes (ArriveSeconds); it
//     stays gone while he is there and comes back, without a sound, if he walks off (LeaveRadius) while the line still names
//     the place. Already standing there when the line names it, nothing shows at all.
//   * THE BENCH OPENS ITSELF (Builder B, the same round): the disc goes the moment the close-up opens. It listens for B's
//     ItemInspector.CloseUpOpened (B's hand-off, raised in the frame the device lands, before any LateUpdate) and is hidden
//     while ItemInspector.Working anyway, so it never shows a frame over the close-up. (This file needs B's branch merged.)
//   * Nothing else bounces (D5 stands): the disc is the mark's, at a place; the pins stand still above it (UiPins).
//   * HER DRINK'S CAP WEARS THE RING (Builder D's N1 a, the same round: "the selection not on her drink"). With an empty cup at the
//     machine the Now line says "Pour Latte for Nina." and the ring follows her drink's cap, and that one ring stays over the drinks
//     close-up (Show's overTheDrinks): the machine's own light is the selection now, which starts where Ace looks, so nothing
//     else there says which cap is hers. The disc never shows over a close-up, and nothing of the guide over the bench's.
// Labs read DiscShowing, DiscPlace, DiscPoint, DiscScreenCentre, DiscHalfWidth / DiscHalfHeight (as drawn), DiscPops,
// DiscArrivals, Sounds; LabShowPlace / LabRelease let the Day 1 guide lab put the disc on each place in turn.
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

    // ---- the floor disc (6 Nov 2026, N4 a; reference pixels, 1920 x 1080) ----
    /// <summary>The places a Now line can send Ace to (the disc on the floor there).</summary>
    public enum Place { None, Counter, Tray, Bench, Machine, BackShelf, ThriftShelf }
    /// <summary>The disc's radius on the floor before the screen's limits (metres): about the floor a person stands on.</summary>
    public const float DiscWorldRadius = .45f;
    /// <summary>Its half width on the screen: never under DiscMinRadius, never over DiscMaxRadius.</summary>
    public const float DiscMinRadius = 34f, DiscMaxRadius = 84f;
    /// <summary>The flattest it is drawn (height over width): far along the floor it is still a disc, not a line.</summary>
    public const float DiscFlatMin = .3f;
    /// <summary>Its amber rim and the ink band inside it (the ring's two tones), and its soft amber fill's alpha in the middle and at the band.</summary>
    public const float DiscRim = 4f, DiscInner = 2.5f, DiscFillMiddle = .16f, DiscFillEdge = .34f;
    /// <summary>Ace is there within ArriveRadius of the disc's middle (metres, flat), and away again past LeaveRadius.</summary>
    public const float ArriveRadius = .6f, LeaveRadius = 1f;
    /// <summary>On arriving it brightens and goes over this long.</summary>
    public const float ArriveSeconds = .35f;
    /// <summary>Near the screen's foot it fades (the prompt line and the controls strip live there): gone under DiscFootGone.</summary>
    public const float DiscFootFadeFrom = 140f, DiscFootGone = 60f;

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
    int soundFrame = -1, sounds;
    bool ringOverDrinks;

    // the disc
    FloorDisc disc;
    bool discWanted, discPlaced, discArrived, labHeld;
    Place discPlace = Place.None, lastPlace = Place.None;
    Vector3 discPoint, lastDiscPoint;
    float discPoppedAt = -10f, arrivedAt = -10f, backAt = -10f;
    int discPops, discArrivals, closeUps, discGoneWithCloseUp;
    Vector2 discCentre;
    float discHalfW, discHalfH, discHalfWSteady, discHalfHSteady;

    // ------------------------------------------------------------------ what the game calls

    /// <summary>
    /// The mark on <paramref name="person"/>'s head, or on the thing <paramref name="followThing"/> (its drawn middle, each
    /// frame), or at <paramref name="at"/> (a station's point) with the thing's size <paramref name="radius"/> (metres). True
    /// when it landed on a new thing this call (it popped, with its sound). 6 Nov 2026 (N1 a): <paramref name="overTheDrinks"/>,
    /// the ring is on her drink's cap and stays over the drinks close-up (the one close-up it shows in; never the bench's).
    /// </summary>
    public bool Show(Transform person, Vector3 at, float radius, Transform followThing, bool overTheDrinks = false)
    {
        bool changed = person != lastWho || followThing != lastFollow
            || person == null && followThing == null && (at - lastPoint).sqrMagnitude > .25f;
        ringOverDrinks = overTheDrinks;
        wanted = true;
        who = lastWho = person;
        follow = lastFollow = followThing;
        point = lastPoint = at;
        worldRadius = Mathf.Max(.02f, radius);
        if (!changed) return false;
        poppedAt = UiClock.Now;
        pops++;
        PopSound();
        return true;
    }

    public void Hide() => wanted = false;

    /// <summary>
    /// 6 Nov 2026 (N4 a): the disc on the floor at <paramref name="place"/>, its middle at <paramref name="floor"/> (a point on the
    /// floor where Ace stands to use it). True when it appeared on a new place this call (it popped, with the mark's one sound
    /// unless the ring already made it this frame). Standing there already, nothing shows and nothing sounds.
    /// </summary>
    public bool ShowPlace(Place place, Vector3 floor)
    {
        if (labHeld) return false;
        if (place == Place.None || floor == Vector3.zero) { HidePlace(true); return false; }
        bool changed = place != lastPlace || (floor - lastDiscPoint).sqrMagnitude > .25f;
        discWanted = true;
        discPlace = lastPlace = place;
        discPoint = lastDiscPoint = floor;
        if (!changed) return false;
        if (AceWithin(floor, ArriveRadius))
        {
            discArrived = true;
            arrivedAt = UiClock.Now - ArriveSeconds;   // already gone: nothing to point at
            return false;
        }
        discArrived = false;
        discPoppedAt = UiClock.Now;
        discPops++;
        PopSound();
        return true;
    }

    /// <summary>
    /// The disc away. <paramref name="forget"/>: the line has moved on to a step with no place (as the ring moves on to another
    /// thing), so naming this place again later is a new instruction and appears with its pop; without it (the guide hidden by a
    /// talk, a close-up, the recap) the same place comes back quietly.
    /// </summary>
    public void HidePlace(bool forget = false)
    {
        if (labHeld) return;
        discWanted = false;
        if (!forget) return;
        lastPlace = Place.None;
        lastDiscPoint = Vector3.zero;
        discArrived = false;
    }

    // One change, one sound: the ring landing and the disc appearing in the same frame sound once.
    void PopSound()
    {
        if (soundFrame == Time.frameCount) return;
        soundFrame = Time.frameCount;
        sounds++;
        Sfx.Play2D(PopCue, PopVolume);
    }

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
    /// <summary>How many times the mark's pop has sounded (the ring's and the disc's together: one a change).</summary>
    public int Sounds => sounds;

    /// <summary>The floor disc is drawn now (6 Nov 2026).</summary>
    public bool DiscShowing => discWanted && discPlaced && disc != null && disc.gameObject.activeSelf;
    /// <summary>The place the disc is at (None when there is none wanted), and its middle on the floor.</summary>
    public Place DiscPlace => discWanted ? discPlace : Place.None;
    public Vector3 DiscPoint => discWanted ? discPoint : Vector3.zero;
    /// <summary>The disc as last drawn: its middle, and its half width and half height to the middle of its rim (screen pixels).</summary>
    public Vector2 DiscScreenCentre => discCentre;
    public float DiscHalfWidth => discHalfW;
    public float DiscHalfHeight => discHalfH;
    /// <summary>The disc's outer edge at its widest breath, without the breath, the pop or the arrival (screen pixels): what a pin clears.</summary>
    public float DiscHalfWidthSteady => discHalfWSteady;
    public float DiscHalfHeightSteady => discHalfHSteady;
    public float DiscTopSteady => discCentre.y + discHalfHSteady;
    /// <summary>How many times it has appeared on a new place, and when it last did (UiClock).</summary>
    public int DiscPops => discPops;
    public float DiscPoppedAt => discPoppedAt;
    /// <summary>Ace is standing on it now (it has gone), and how many times he has arrived on one.</summary>
    public bool DiscArrived => discWanted && discArrived;
    public int DiscArrivals => discArrivals;
    /// <summary>How many close-ups opened while the mark was listening (B's ItemInspector.CloseUpOpened), and how many took a disc away.</summary>
    public int CloseUpsHeard => closeUps;
    public int DiscGoneWithCloseUp => discGoneWithCloseUp;

    /// <summary>The Day 1 guide lab's hand: the disc at <paramref name="place"/>, held there whatever the Now line says until LabRelease.</summary>
    public void LabShowPlace(Place place, Vector3 floor)
    {
        labHeld = false;
        ShowPlace(place, floor);
        labHeld = true;
    }

    public void LabRelease() => labHeld = false;

    // ------------------------------------------------------------------ making it

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        canvas = UiSkin.ScreenCanvas("Guide mark", transform, SortingOrder);
        root = (RectTransform)canvas.transform;
        // The disc first: the ring draws over it.
        // 7 Nov 2026 (his Mac's first run): made with its CanvasRenderer in hand. Without one the disc drew nothing in 20 photos and
        // "There is no 'CanvasRenderer' attached to the \"Floor disc\" game object" when its alpha was set (the ring's object is made
        // the same way below, so it gets one too).
        var discObject = new GameObject("Floor disc", typeof(RectTransform), typeof(CanvasRenderer));
        discObject.transform.SetParent(root, false);
        disc = discObject.AddComponent<FloorDisc>();
        disc.raycastTarget = false;
        RectTransform d = disc.rectTransform;
        d.anchorMin = d.anchorMax = Vector2.zero;
        d.pivot = new Vector2(.5f, .5f);
        discObject.SetActive(false);
        var go = new GameObject("Ring", typeof(RectTransform), typeof(CanvasRenderer));
        go.transform.SetParent(root, false);
        ring = go.AddComponent<BenchRing>();
        ring.raycastTarget = false;
        RectTransform r = ring.rectTransform;
        r.anchorMin = r.anchorMax = Vector2.zero;
        r.pivot = new Vector2(.5f, .5f);
        go.SetActive(false);
    }

    // B's hand-off (Round 3, /root/r3/reports/B.md): ItemInspector.CloseUpOpened(JobBase device, bool byItself), raised the frame a
    // close-up opens on a device (by itself as it lands on the mat, or by a press), before any LateUpdate: "A disc that hides on
    // CloseUpOpened (or while ItemInspector.Working) never shows for a frame over the close-up." Subscribed while enabled, as B asks
    // (static events outlive a scene; ItemInspector clears them on SubsystemRegistration).
    void OnEnable()
    {
        Canvas.willRenderCanvases += PlaceMarks;
        ItemInspector.CloseUpOpened += CloseUpOpened;
    }

    void OnDisable()
    {
        Canvas.willRenderCanvases -= PlaceMarks;
        ItemInspector.CloseUpOpened -= CloseUpOpened;
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    // The close-up has opened (B): the disc's job is done there, so it goes now and stays gone while Ace is at the place.
    void CloseUpOpened(JobBase device, bool byItself)
    {
        closeUps++;
        if (!discWanted || discArrived) return;
        discArrived = true;
        arrivedAt = UiClock.Now - ArriveSeconds;
        discGoneWithCloseUp++;
    }

    // Everything the pins hide for hides this too (UiPins.Hidden), and the night. 6 Nov 2026 (N1 a): the ring on her drink's cap
    // stays over the drinks close-up (ringOverDrinks); the disc never shows over a close-up, nor anything over the bench's.
    bool Hidden(bool ring)
    {
        if (TitleScreen.Up || UiPins.DayIntroPlaying || RecapUI.Showing || ConversationController.AnyOpen) return true;
        if (NightWalk.Instance != null && NightWalk.Instance.Active) return true;
        if (ItemInspector.Working) return true;
        PlayerInteractor ace = Ace();
        if (ace == null || !ace.InCloseUp) return false;
        return !(ring && ringOverDrinks && ace.IsAtBeverageStation);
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

    bool AceWithin(Vector3 floor, float metres)
    {
        PlayerInteractor ace = Ace();
        if (ace == null) return false;
        Vector3 d = ace.transform.position - floor;
        d.y = 0f;
        return d.magnitude < metres;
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

    // Just before the canvases are drawn, after every camera has moved (as the pins and the barks are placed). (Named PlaceMarks,
    // not Place, since 6 Nov 2026: Place is the enum of places the disc can lie at, and a class can't have both.)
    void PlaceMarks()
    {
        if (canvas == null || ring == null) return;
        if (cam == null || !cam.isActiveAndEnabled) cam = Camera.main;
        float scale = canvas.scaleFactor > 0f ? canvas.scaleFactor : 1f;
        float now = UiClock.Now;
        PlaceRing(Hidden(true), scale, now);
        PlaceDisc(Hidden(false), scale, now);
    }

    void PlaceRing(bool hiddenNow, float scale, float now)
    {
        bool on = wanted && cam != null && !hiddenNow;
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

    // The floor disc: the floor circle at the place as the camera sees it, screen-sized, breathing with the ring; gone once Ace
    // stands on it (a brief brightening first), back without a sound if he walks off while the line still names the place.
    void PlaceDisc(bool hiddenNow, float scale, float now)
    {
        if (disc == null) return;
        bool on = discWanted && cam != null;
        // Is Ace there? Watched whether or not it's drawn: arriving behind a talk or a close-up isn't flashed afterwards.
        if (on)
        {
            PlayerInteractor ace = Ace();
            if (ace != null)
            {
                Vector3 d = ace.transform.position - discPoint;
                d.y = 0f;
                float metres = d.magnitude;
                if (!discArrived && metres < ArriveRadius)
                {
                    discArrived = true;
                    arrivedAt = hiddenNow ? now - ArriveSeconds : now;
                    discArrivals++;
                }
                else if (discArrived && metres > LeaveRadius)
                {
                    discArrived = false;
                    backAt = now;
                }
            }
        }
        float arriving = discArrived ? Mathf.Clamp01((now - arrivedAt) / ArriveSeconds) : 0f;
        on &= !hiddenNow && !(discArrived && arriving >= 1f);

        Vector2 middle = default;
        float half = DiscMinRadius, flat = 1f, foot = 1f;
        if (on)
        {
            Vector3 c = discPoint;
            // The floor's two directions as this camera sees them: across it (the camera's right, flat) and along it (away).
            Vector3 across = cam.transform.right;
            across.y = 0f;
            if (across.sqrMagnitude < 1e-6f) across = Vector3.right;
            across.Normalize();
            Vector3 along = Vector3.Cross(across, Vector3.up);
            Vector3 left = cam.WorldToScreenPoint(c - across * .5f), right = cam.WorldToScreenPoint(c + across * .5f);
            on = left.z > cam.nearClipPlane && right.z > cam.nearClipPlane;
            if (on)
            {
                float perMetre = ((Vector2)right - (Vector2)left).magnitude;                       // screen px across a metre of floor
                half = Mathf.Clamp(perMetre * DiscWorldRadius / scale, DiscMinRadius, DiscMaxRadius);   // reference px
                float metres = half * scale / Mathf.Max(1e-3f, perMetre);                          // the floor that size covers
                Vector3 near = cam.WorldToScreenPoint(c - along * metres), far = cam.WorldToScreenPoint(c + along * metres);
                on = near.z > cam.nearClipPlane && far.z > cam.nearClipPlane;
                middle = ((Vector2)near + (Vector2)far) * .5f;
                flat = Mathf.Clamp(Mathf.Abs(far.y - near.y) * .5f / scale / Mathf.Max(1f, half), DiscFlatMin, 1f);
                on &= middle.x >= 0f && middle.y >= 0f && middle.x <= Screen.width && middle.y <= Screen.height;
                foot = Mathf.InverseLerp(DiscFootGone, DiscFootFadeFrom, middle.y / scale);
                on &= foot > 0f;
            }
        }
        discPlaced = on;
        if (disc.gameObject.activeSelf != on)
        {
            disc.gameObject.SetActive(on);
            // 7 Nov 2026 (the first run on his Mac: the disc "drawn" in 479 samples and in none of the photos' pixels, while the
            // ring on the same canvas showed): turned on inside willRenderCanvases, after the canvases' own rebuild for this frame,
            // so its first mesh is asked for again here, plainly, and its renderer's alpha is its own.
            if (on) disc.SetAllDirty();
        }
        if (!on) return;

        float breath = discArrived ? 1f : .5f - .5f * Mathf.Cos(now * Mathf.PI * 2f / Breath);
        float pop = Mathf.Clamp01((now - discPoppedAt) / PopSeconds);
        float landing = Mathf.Lerp(PopFrom, 1f, 1f - (1f - pop) * (1f - pop));
        float leaving = discArrived ? Mathf.Lerp(1f, .55f, arriving) : 1f;
        float size = (half + (discArrived ? 0f : Mathf.Lerp(-BreathGrow, BreathGrow, breath))) * landing * leaving;
        float alpha = (discArrived ? 1f - arriving : Mathf.Lerp(AlphaLow, 1f, breath)) * foot * Mathf.Clamp01((now - backAt) / .2f);
        Color outer = discArrived ? BenchOutline.GuideSoft : Color.Lerp(BenchOutline.Guide, BenchOutline.GuideSoft, breath);
        Color ink = BenchOutline.GuideInk;
        Color fill = BenchOutline.Guide;
        disc.Shape(size, size * flat, DiscRim, DiscInner, ink,
            new Color(fill.r, fill.g, fill.b, DiscFillMiddle), new Color(fill.r, fill.g, fill.b, DiscFillEdge));
        disc.color = new Color(outer.r, outer.g, outer.b, alpha);
        disc.rectTransform.anchoredPosition = middle / scale;
        discCentre = middle;
        discHalfW = size * scale;
        discHalfH = size * flat * scale;
        discHalfWSteady = (half + BreathGrow + DiscRim * .5f) * scale;
        discHalfHSteady = ((half + BreathGrow) * flat + DiscRim * .5f) * scale;
    }
}

/// <summary>
/// The guide's floor disc (6 Nov 2026, N4 a): an ellipse on the screen, the floor circle as the camera sees it. Its amber rim
/// (the graphic's colour) centred on the half width and half height given, the ink band just inside it, and a soft fill from the
/// middle to the band; every part's alpha follows the graphic's colour alpha, so a breath or a fade takes them all. The rim keeps
/// its width in canvas units at any size. Its mesh is built again when its shape or its colours change.
/// </summary>
public sealed class FloorDisc : MaskableGraphic
{
    float halfWidth = 40f, halfHeight = 30f, rim = 4f, inner = 2.5f;
    Color innerColour = Color.clear, fillMiddle = Color.clear, fillEdge = Color.clear;

    /// <summary>The half width and half height to the middle of the rim (canvas units), as last shaped (labs).</summary>
    public float HalfWidth => halfWidth;
    public float HalfHeight => halfHeight;

    public void Shape(float halfW, float halfH, float rimWidth, float innerWidth, Color innerC, Color middleC, Color edgeC)
    {
        halfW = Mathf.Max(2f, halfW);
        halfH = Mathf.Max(2f, halfH);
        rimWidth = Mathf.Max(.5f, rimWidth);
        innerWidth = Mathf.Max(0f, innerWidth);
        if (Mathf.Abs(halfW - halfWidth) < .05f && Mathf.Abs(halfH - halfHeight) < .05f && Mathf.Abs(rimWidth - rim) < .02f
            && Mathf.Abs(innerWidth - inner) < .02f && innerC == innerColour && middleC == fillMiddle && edgeC == fillEdge) return;
        halfWidth = halfW;
        halfHeight = halfH;
        rim = rimWidth;
        inner = innerWidth;
        innerColour = innerC;
        fillMiddle = middleC;
        fillEdge = edgeC;
        rectTransform.sizeDelta = new Vector2(2f * (halfW + rimWidth), 2f * (halfH + rimWidth));
        SetVerticesDirty();
    }

    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();
        float a = color.a;
        int segments = Mathf.Clamp(Mathf.CeilToInt(2f * Mathf.PI * Mathf.Max(halfWidth, halfHeight) / 4f), 32, 128);
        float rimIn = rim * .5f, rimOut = rim * .5f;
        float bandW = Mathf.Max(0f, halfWidth - rimIn), bandH = Mathf.Max(0f, halfHeight - rimIn);
        float fillW = Mathf.Max(0f, bandW - inner), fillH = Mathf.Max(0f, bandH - inner);
        // The fill: a fan from the middle to the band.
        Color32 middle = Faded(fillMiddle, a), edge = Faded(fillEdge, a);
        int start = vh.currentVertCount;
        vh.AddVert(Vector3.zero, middle, Vector2.zero);
        for (int i = 0; i < segments; i++)
        {
            float t = i * Mathf.PI * 2f / segments;
            vh.AddVert(new Vector3(Mathf.Cos(t) * fillW, Mathf.Sin(t) * fillH, 0f), edge, Vector2.zero);
        }
        for (int i = 0; i < segments; i++)
            vh.AddTriangle(start, start + 1 + i, start + 1 + (i + 1) % segments);
        // The ink band, then the amber rim over its outside.
        Band(vh, segments, fillW, fillH, bandW, bandH, Faded(innerColour, a));
        Band(vh, segments, bandW, bandH, halfWidth + rimOut, halfHeight + rimOut, color);
    }

    static Color32 Faded(Color c, float alpha) => new Color(c.r, c.g, c.b, c.a * alpha);

    static void Band(VertexHelper vh, int segments, float innerW, float innerH, float outerW, float outerH, Color32 c)
    {
        int start = vh.currentVertCount;
        for (int i = 0; i < segments; i++)
        {
            float t = i * Mathf.PI * 2f / segments;
            float x = Mathf.Cos(t), y = Mathf.Sin(t);
            vh.AddVert(new Vector3(x * innerW, y * innerH, 0f), c, Vector2.zero);
            vh.AddVert(new Vector3(x * outerW, y * outerH, 0f), c, Vector2.zero);
        }
        for (int i = 0; i < segments; i++)
        {
            int a = start + 2 * i, b = start + 2 * ((i + 1) % segments);
            vh.AddTriangle(a, a + 1, b + 1);
            vh.AddTriangle(a, b + 1, b);
        }
    }
}
