using UnityEngine;
using UnityEngine.UI;

// ---------------------------------------------------------------------------
// HER STEPS, SEEN (17 Nov 2026, FX6 call C: the scare in first person; claude/fx6-scare-plan-2026-11-16.md)
//
// The scare lab's first-person frames (his Mac, 17 Nov, 12:00: 22b crouched at her cupboard facing it, 24e in her dining room
// facing her stairs) showed only words: a dark kitchen wall, "Hold still." and, at the screen's edge, "Hello?". From above, the
// light and Grace on her stairs say it (CafeViewMode.KeepInFrame keeps her in the picture); in first person she is behind a wall
// or behind Ace. So while the scare plays, each of her steps is drawn where her feet are, the way her lines are: a sound, so
// through walls; clamped to the screen's edge with an arrow toward her when she is off it. A small paper disc with two footprints
// that taps with each step and fades between them. First person only; only while she walks (her line, once she speaks, takes
// its place); never where she can be seen (a clear line from the eye to her chest): nothing said twice.
//
//   HerSteps.Step(who, feet)   one of her steps, where her feet are (GraceAtHome.ScareSteps, with its sound).
//
// Built in code on its own screen canvas beside her mark's (75: under her "?" at 76 and the barks at 80), the same size at any
// zoom; the picture a file first (Icons/bark/bark-her-steps.png), painted in code until one is drawn. Nothing allocates once built.
// ---------------------------------------------------------------------------
[DefaultExecutionOrder(916)]
public sealed class HerSteps : MonoBehaviour
{
    const float Size = 52f;
    /// <summary>After a step: how long the mark stays bright, and how long until it has gone if no step follows (seconds).</summary>
    const float Bright = .35f, Gone = 1.2f;
    /// <summary>Kept clear of the screen's edges (reference pixels): the sides, the controls line, and under the HUD's top pieces.</summary>
    const float Edge = 30f, Bottom = 120f, UnderTop = 24f;

    static HerSteps instance;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() => instance = null;

    Canvas canvas;
    RectTransform root, arrow;
    CanvasGroup group;
    Camera cam;
    CafeViewMode view;
    Transform who;
    Vector3 feet;
    float stepAt = -10f;
    readonly System.Collections.Generic.List<Rect> top = new System.Collections.Generic.List<Rect>();

    /// <summary>One of her steps, where her feet are (with the step's sound). First person draws it; nothing else does.</summary>
    public static void Step(Transform speaker, Vector3 feetAt)
    {
        if (!Application.isPlaying || speaker == null) return;
        if (instance == null) instance = new GameObject("Her steps (while playing)").AddComponent<HerSteps>();
        instance.who = speaker;
        instance.feet = feetAt;
        instance.stepAt = UiClock.Now;
        Steps++;
    }

    /// <summary>For the checks: the mark as drawn now (0 when hidden), where (screen pixels), whether it's at the screen's edge with
    /// its arrow, and how many steps there have been since play began.</summary>
    public static float Drawn => instance != null && instance.group != null ? instance.group.alpha : 0f;
    public static Vector2 OnScreen => instance != null && instance.root != null ? instance.root.anchoredPosition * Mathf.Max(.01f, instance.canvas.scaleFactor) : Vector2.zero;
    public static bool AtTheEdge => instance != null && instance.arrow != null && instance.arrow.gameObject.activeSelf && Drawn > 0f;
    public static int Steps { get; private set; }

    void Awake()
    {
        if (instance != null && instance != this) { Destroy(gameObject); return; }
        instance = this;
        Steps = 0;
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
        var canvasObject = new GameObject("Her steps (screen)", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
        canvasObject.transform.SetParent(transform, false);
        canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 75;
        var scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = .5f;

        root = new GameObject("Mark", typeof(RectTransform), typeof(CanvasGroup)).GetComponent<RectTransform>();
        root.SetParent(canvasObject.transform, false);
        root.anchorMin = root.anchorMax = Vector2.zero;
        root.pivot = new Vector2(.5f, .5f);
        root.sizeDelta = new Vector2(Size, Size);
        group = root.GetComponent<CanvasGroup>();
        group.alpha = 0f;
        group.blocksRaycasts = false;
        group.interactable = false;

        var disc = new GameObject("Paper", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        disc.rectTransform.SetParent(root, false);
        Stretch(disc.rectTransform);
        disc.sprite = IconLibrary.Get(NoticeMark.PaperPicture);
        disc.preserveAspect = true;
        disc.raycastTarget = false;
        var prints = new GameObject("Prints", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        prints.rectTransform.SetParent(root, false);
        Stretch(prints.rectTransform);
        prints.sprite = IconLibrary.Get(StepsPicture);
        prints.preserveAspect = true;
        prints.raycastTarget = false;
        prints.color = UiSkin.Ink;

        arrow = new GameObject("Arrow", typeof(RectTransform), typeof(Image)).GetComponent<RectTransform>();
        arrow.SetParent(root, false);
        arrow.anchorMin = arrow.anchorMax = new Vector2(.5f, .5f);
        arrow.sizeDelta = new Vector2(14f, 18f);
        var arrowImage = arrow.GetComponent<Image>();
        arrowImage.sprite = IconLibrary.Get(Barks.TailPicture);
        arrowImage.color = UiSkin.Paper;
        arrowImage.raycastTarget = false;
        arrow.gameObject.SetActive(false);
    }

    static void Stretch(RectTransform r)
    {
        r.anchorMin = Vector2.zero;
        r.anchorMax = Vector2.one;
        r.offsetMin = r.offsetMax = Vector2.zero;
    }

    // Just before the canvases are drawn, after every camera has moved this frame (as her mark and the barks are).
    void Place()
    {
        if (canvas == null) return;
        if (cam == null || !cam.isActiveAndEnabled) cam = Camera.main;
        if (view == null) view = FindAnyObjectByType<CafeViewMode>();
        float since = UiClock.Now - stepAt;
        bool show = who != null && cam != null && view != null && view.WalkingFirstPerson && !RecapUI.Showing && since >= 0f && since < Gone
                    && !(Barks.TryGetShown(who, out Barks.Shown said) && said.alpha > .1f) && !Seen();
        if (!show)
        {
            group.alpha = 0f;
            return;
        }
        float scale = canvas.scaleFactor > 0f ? canvas.scaleFactor : 1f;
        Vector2 size = new Vector2(Screen.width / scale, Screen.height / scale);
        float topEdge = size.y - 92f;
        top.Clear();
        if (HudCorners.TopPieces(top))
            foreach (Rect piece in top) topEdge = Mathf.Min(topEdge, piece.yMin / scale);
        var safe = Rect.MinMaxRect(Edge + Size * .5f, Bottom + Size * .5f, size.x - Edge - Size * .5f, topEdge - UnderTop - Size * .5f);
        Vector3 p = cam.WorldToScreenPoint(feet);
        bool behind = p.z < 0f;
        if (behind)
        {
            // Behind the eye: mirrored, and pushed off the bottom, so it clamps there with its arrow (as a line does).
            p.x = Screen.width - p.x;
            p.y = -Screen.height;
        }
        var at = new Vector2(p.x / scale, p.y / scale);
        bool inside = !behind && safe.Contains(at);
        Vector2 placed = inside ? at : AlongTo(safe, at);
        root.anchoredPosition = placed;
        arrow.gameObject.SetActive(!inside);
        if (!inside)
        {
            Vector2 to = (at - placed).normalized;
            arrow.anchoredPosition = to * (Size * .5f + 9f);
            arrow.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(to.y, to.x) * Mathf.Rad2Deg);
        }
        // A tap with each step, then a fade until the next.
        float tap = since < .08f ? Mathf.Lerp(1f, 1.22f, since / .08f) : since < .25f ? Mathf.Lerp(1.22f, 1f, (since - .08f) / .17f) : 1f;
        root.localScale = new Vector3(tap, tap, 1f);
        group.alpha = since < Bright ? 1f : Mathf.Lerp(1f, 0f, Mathf.SmoothStep(0f, 1f, (since - Bright) / (Gone - Bright)));
    }

    // Seen: a clear line from the eye to her chest (her own colliders and triggers don't count).
    bool Seen()
    {
        Vector3 from = cam.transform.position, chest = feet + Vector3.up * 1.2f;
        Vector3 to = chest - from;
        float far = to.magnitude;
        if (far < .01f) return true;
        Vector3 v = cam.WorldToViewportPoint(chest);
        if (v.z <= 0f || v.x < 0f || v.x > 1f || v.y < 0f || v.y > 1f) return false;
        return !Physics.Raycast(from, to / far, out RaycastHit hit, far - .3f, ~0, QueryTriggerInteraction.Ignore) || hit.collider.transform.IsChildOf(who);
    }

    // The point on the safe rectangle's edge on the way from its middle to a point outside it.
    static Vector2 AlongTo(Rect safe, Vector2 outside)
    {
        Vector2 c = safe.center, d = outside - c;
        if (d.sqrMagnitude < 1e-4f) return c;
        float tx = Mathf.Abs(d.x) > 1e-4f ? safe.width * .5f / Mathf.Abs(d.x) : float.MaxValue;
        float ty = Mathf.Abs(d.y) > 1e-4f ? safe.height * .5f / Mathf.Abs(d.y) : float.MaxValue;
        return c + d * Mathf.Min(1f, Mathf.Min(tx, ty));
    }

    // ---------------------------------------------------------------- the picture: two footprints, painted in code

    const int Px = 96;

    /// <summary>The footprints over her mark's paper disc: a file first (Icons/bark/bark-her-steps.png), this its painter.</summary>
    public static readonly IconLibrary.Entry StepsPicture = new IconLibrary.Entry("bark-her-steps", Px, Px, StepsSprite);
    public static IconLibrary.Entry[] Pictures => new[] { StepsPicture };

    // Two shoe prints, one ahead of the other, white (the Image tints them ink): each a sole and a heel, soft-edged.
    static Sprite StepsSprite()
    {
        var texture = new Texture2D(Px, Px, TextureFormat.RGBA32, false)
            { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, hideFlags = HideFlags.DontSave, name = "Her steps" };
        float aa = 1.2f / Px;
        for (int y = 0; y < Px; y++)
            for (int x = 0; x < Px; x++)
            {
                var q = new Vector2((x + .5f) / Px, (y + .5f) / Px);
                float d = Mathf.Min(Print(q, new Vector2(.37f, .42f), -10f), Print(q, new Vector2(.63f, .58f), -10f));
                texture.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(.5f - d / aa)));
            }
        texture.Apply();
        var sprite = Sprite.Create(texture, new Rect(0, 0, Px, Px), new Vector2(.5f, .5f), 100f);
        sprite.hideFlags = HideFlags.DontSave;
        return sprite;
    }

    // One print's distance (negative inside): the sole an ellipse over the heel's, turned by so many degrees, centred at a point.
    static float Print(Vector2 q, Vector2 centre, float degrees)
    {
        Vector2 p = q - centre;
        float r = degrees * Mathf.Deg2Rad, c = Mathf.Cos(r), s = Mathf.Sin(r);
        p = new Vector2(c * p.x + s * p.y, -s * p.x + c * p.y);
        float sole = Ellipse(p - new Vector2(0f, .07f), new Vector2(.09f, .13f));
        float heel = Ellipse(p - new Vector2(0f, -.15f), new Vector2(.07f, .075f));
        return Mathf.Min(sole, heel);
    }

    static float Ellipse(Vector2 p, Vector2 r)
    {
        float k = new Vector2(p.x / r.x, p.y / r.y).magnitude;
        return (k - 1f) * Mathf.Min(r.x, r.y);
    }
}
