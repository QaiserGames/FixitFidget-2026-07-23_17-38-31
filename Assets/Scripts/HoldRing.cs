using UnityEngine;
using UnityEngine.UI;

// ---------------------------------------------------------------------------
// THE HOLD'S RING (1 Nov 2026; his playtest, verify q1)
//
// An accidental ✕ on "Let me focus" at 03:47 of Day 1, while he carried Grace's camera and mashed ✕ for "Set down", silenced
// her stories into Day 2's "You need quiet" (StorytellerRun: Quiet is remembered). Now that prompt takes a hold
// (PlayerInteractor.TrackHold, FocusHoldSeconds), and this is the hold made visible: a gold ring beside the customer's head
// that fills clockwise while ✕ / E stays down, and goes the moment it is let go or the hold takes.
//
//   HoldRing.Show(who, fill)   the ring beside who's head, fill 0 to 1
//   HoldRing.ShowAt(point, fill)   the ring on a point in the world (Round 1, his D16: the drinks machine's holds sit on the
//                              tray, the paddle or the stack itself, where the crosshair is; a hit box has no head)
//   HoldRing.Hide()            gone
//
// Drawn the way the drinks machine draws its pour ring (BeverageStation.RingSprite: a faint track under a gold ring that
// fills), pinned beside the head the way barks and her night mark are (Barks.HeadPointOf; NoticeMark's place beside the
// head, so a bark over the head never covers it), the same size at any zoom. Built in code on its own screen canvas, sorted
// with the juice badges (76), hidden with the recap: nothing in the scene changes and no asset is added.
// ---------------------------------------------------------------------------
[DefaultExecutionOrder(915)]
public sealed class HoldRing : MonoBehaviour
{
    const float Size = 54f;
    static readonly Vector2 Beside = new Vector2(-58f, -14f);

    static HoldRing instance;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() => instance = null;

    Canvas canvas;
    RectTransform badge;
    Image track, fill;
    Camera cam;
    Transform who;
    Vector3 at;
    bool atPoint;
    float amount;

    /// <summary>The ring beside <paramref name="speaker"/>'s head, <paramref name="progress"/> of the way round (0 hides it).</summary>
    public static void Show(Transform speaker, float progress)
    {
        if (!Application.isPlaying) return;
        if (speaker == null || progress <= 0f) { Hide(); return; }
        Ensure();
        instance.who = speaker;
        instance.atPoint = false;
        instance.amount = Mathf.Clamp01(progress);
    }

    /// <summary>
    /// The ring on <paramref name="point"/> in the world (Round 1, D16: the drinks machine's tray, paddle or stack while its hold
    /// fills), <paramref name="progress"/> of the way round (0 hides it).
    /// </summary>
    public static void ShowAt(Vector3 point, float progress)
    {
        if (!Application.isPlaying) return;
        if (progress <= 0f) { Hide(); return; }
        Ensure();
        instance.who = null;
        instance.at = point;
        instance.atPoint = true;
        instance.amount = Mathf.Clamp01(progress);
    }

    static void Ensure()
    {
        if (instance != null) return;
        var go = new GameObject("Hold ring (while playing)");
        instance = go.AddComponent<HoldRing>();
    }

    public static void Hide()
    {
        if (instance == null) return;
        instance.who = null;
        instance.atPoint = false;
        instance.amount = 0f;
    }

    /// <summary>For the labs: how full the ring is now (0 when hidden), and whose head it stands beside (null on a point).</summary>
    public static float Fill => instance != null && (instance.who != null || instance.atPoint) ? instance.amount : 0f;
    public static Transform Who => instance != null ? instance.who : null;
    /// <summary>For the labs: the world point the ring sits on (ShowAt), or Vector3.zero beside a head or hidden.</summary>
    public static Vector3 At => instance != null && instance.atPoint ? instance.at : Vector3.zero;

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
        canvas = UiSkin.ScreenCanvas("Hold ring (screen)", transform, 76);
        badge = new GameObject("Ring", typeof(RectTransform)).GetComponent<RectTransform>();
        badge.SetParent(canvas.transform, false);
        badge.anchorMin = badge.anchorMax = Vector2.zero;
        badge.pivot = new Vector2(.5f, .5f);
        badge.sizeDelta = new Vector2(Size, Size);
        Sprite sprite = BeverageStation.RingSprite();
        track = Layer("Track", sprite, UiSkin.Band);
        fill = Layer("Fill", sprite, UiSkin.Gold);
        fill.type = Image.Type.Filled;
        fill.fillMethod = Image.FillMethod.Radial360;
        fill.fillOrigin = (int)Image.Origin360.Top;
        fill.fillClockwise = true;
        fill.fillAmount = 0f;
        badge.gameObject.SetActive(false);
    }

    Image Layer(string name, Sprite sprite, Color colour)
    {
        var image = new GameObject(name, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        RectTransform r = image.rectTransform;
        r.SetParent(badge, false);
        r.anchorMin = Vector2.zero;
        r.anchorMax = Vector2.one;
        r.offsetMin = r.offsetMax = Vector2.zero;
        image.sprite = sprite;
        image.type = Image.Type.Simple;
        image.preserveAspect = true;
        image.color = colour;
        image.raycastTarget = false;
        return image;
    }

    // Just before the canvases are drawn, after every camera has moved this frame (as the barks and the juice do).
    void Place()
    {
        if (canvas == null) return;
        bool on = (who != null || atPoint) && amount > 0f && !RecapUI.Showing;
        if (on)
        {
            if (cam == null || !cam.isActiveAndEnabled) cam = Camera.main;
            if (cam == null) on = false;
        }
        if (on)
        {
            // Beside a head; or squarely on the thing itself (a hit box on the drinks machine: the ring is the crosshair's answer).
            Vector3 s = cam.WorldToScreenPoint(atPoint ? at : Barks.HeadPointOf(who));
            if (s.z < 0f) on = false;
            else
            {
                float scale = canvas.scaleFactor > 0f ? canvas.scaleFactor : 1f;
                badge.anchoredPosition = new Vector2(s.x / scale, s.y / scale) + (atPoint ? Vector2.zero : Beside);
                fill.fillAmount = amount;
            }
        }
        if (badge.gameObject.activeSelf != on) badge.gameObject.SetActive(on);
    }
}
