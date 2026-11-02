using System.Collections.Generic;
using TMPro;
using UnityEngine;

// ---------------------------------------------------------------------------
// THE WORLD'S LINES, ON THE SCREEN (1 Nov 2026, his playtest)
//
// A customer's own line (the small world bubble over their head: a thank-you, "That's kind of you", a storm-out; the bark
// plates carry the orders and the night) is world text, turned toward the camera by Billboard. In first person at the
// counter a customer's head is near the top of the view, and the line over it was printed half off the screen, under the
// window: Observer B, 35:05 "You've no ide…" (Alishba) and 42:28 "That's kin…" (Deshawn), "Unreadable." Seen from below it
// also tilted: Grace's Day 2 thank-you was "a tilted gold line running off the screen and behind the clock" (Observer A,
// 19:39). So, just before the frame is drawn, every customer's line that is up:
//   * lies flat to the screen: the camera's own turn, where Billboard's turn toward the camera's position tilts a line that
//     sits off the middle of the view;
//   * if it would reach over the top of the screen, or under one of the HUD's pieces across the top (HudCorners.TopPieces:
//     the window, the column, the toast, the tickets), slides down the screen until it is clear, at the same depth, so at
//     the same size. Next frame it starts again from where its owners put it, so it goes back to its own place the moment
//     it fits there.
// Nothing else about a line changes (its words, its colour, its timing, who says it), and nothing outside the drawing sees
// the slide: the line is back where its owners left it before any script's Update runs. Barks keeps its plates clear of the
// same pieces (Barks.ClearOfHud).
//
// Made by HudCorners beside itself (one per Play session, while the HUD is). For the checks: Track(text) adds any world text
// (the HUD lab's stand-in line), and Slid(text) says how far it was moved for the last frame drawn.
// ---------------------------------------------------------------------------
[DisallowMultipleComponent]
[DefaultExecutionOrder(-900)]
public sealed class WorldLinesOnScreen : MonoBehaviour
{
    public static WorldLinesOnScreen Instance { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() => Instance = null;

    /// <summary>A line keeps this far (reference pixels at 1080p) inside the screen's top edge and under a HUD piece.</summary>
    public const float Margin = 10f;
    const float ScanSeconds = .5f;   // how often the café is searched for customers' lines (a line a moment late is invisible)

    sealed class Line
    {
        public TMP_Text text;
        public Transform t;
        public bool placed;           // put somewhere for this frame's draw: back to its own place before the next Update
        public Vector3 ownPosition;   // where its owners left it this frame (local)
        public Vector3 placedAt;      // where it was put for the draw (local): if anything moved it since, theirs stands
        public float slid;            // pixels it slid down for the last frame drawn
    }

    readonly List<Line> lines = new List<Line>();
    readonly List<Rect> pieces = new List<Rect>();
    readonly Vector3[] corners = new Vector3[4];
    float scannedAt = -10f;
    int keptFrame = -1;

    /// <summary>How many lines are kept (customers' lines found, and any the checks added).</summary>
    public int Count => lines.Count;

    void OnEnable()
    {
        Instance = this;
        Canvas.willRenderCanvases += Keep;
    }

    void OnDisable()
    {
        Canvas.willRenderCanvases -= Keep;
        PutBack();
        if (Instance == this) Instance = null;
    }

    /// <summary>Keeps <paramref name="text"/> (a world-space text) on the screen too: the checks' stand-in line.</summary>
    public static void Track(TMP_Text text)
    {
        if (Instance == null || text == null) return;
        foreach (Line l in Instance.lines) if (l.text == text) return;
        Instance.lines.Add(new Line { text = text, t = text.transform });
    }

    /// <summary>How far down (screen pixels) <paramref name="text"/> slid for the last frame drawn; 0 when it fitted, or isn't kept.</summary>
    public static float Slid(TMP_Text text)
    {
        if (Instance == null || text == null) return 0f;
        foreach (Line l in Instance.lines) if (l.text == text) return l.slid;
        return 0f;
    }

    // Before any other script's Update (DefaultExecutionOrder -900): every line back where its owners left it.
    void Update() => PutBack();

    void PutBack()
    {
        foreach (Line l in lines)
        {
            if (!l.placed) continue;
            l.placed = false;
            if (l.t != null && (l.t.localPosition - l.placedAt).sqrMagnitude < 1e-10f) l.t.localPosition = l.ownPosition;
        }
    }

    // The customers' own lines ("SpeechBubble" under each CustomerBrain), found a couple of times a second.
    void Scan()
    {
        scannedAt = Time.unscaledTime;
        for (int i = lines.Count - 1; i >= 0; i--) if (lines[i].text == null || lines[i].t == null) lines.RemoveAt(i);
        foreach (CustomerBrain b in FindObjectsByType<CustomerBrain>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
        {
            Transform bubble = b != null ? b.transform.Find("SpeechBubble") : null;
            TMP_Text text = bubble != null ? bubble.GetComponent<TMP_Text>() : null;
            if (text != null) Track(text);
        }
    }

    // Just before the canvases (and the frame) are drawn, after every camera has moved (Barks places its plates here too).
    void Keep()
    {
        if (keptFrame == Time.frameCount) return;   // the event can come more than once a frame
        keptFrame = Time.frameCount;
        if (Time.unscaledTime - scannedAt > ScanSeconds) Scan();
        if (lines.Count == 0) return;
        Camera cam = Camera.main;
        if (cam == null || !cam.isActiveAndEnabled || Screen.height < 2) return;
        pieces.Clear();
        HudCorners.TopPieces(pieces);
        float px = Screen.height / 1080f;            // one reference pixel on this screen
        float top = Screen.height - Margin * px;     // the highest a line's top may reach
        float gap = Margin * px;
        Transform eye = cam.transform;
        foreach (Line line in lines)
        {
            line.slid = 0f;
            if (line.text == null || line.t == null || !line.text.isActiveAndEnabled || string.IsNullOrEmpty(line.text.text)) continue;
            line.ownPosition = line.t.localPosition;
            line.placed = true;
            // Flat to the screen.
            line.t.rotation = eye.rotation;
            line.placedAt = line.t.localPosition;
            if (!OnScreen(line.text, cam, out Rect r)) continue;
            // Down, until its top is inside the screen and clear of every piece of the HUD it would sit under.
            float down = Mathf.Max(0f, r.yMax - top);
            for (int pass = 0; pass < 3; pass++)
            {
                bool hit = false;
                foreach (Rect piece in pieces)
                {
                    if (r.xMax <= piece.xMin || r.xMin >= piece.xMax) continue;
                    if (r.yMax - down <= piece.yMin - gap || r.yMin - down >= piece.yMax) continue;
                    down = r.yMax - (piece.yMin - gap);
                    hit = true;
                }
                if (!hit) break;
            }
            if (down <= .5f) continue;
            // At the same depth, so at the same size: a pixel there is this many metres.
            float depth = Vector3.Dot(line.t.position - eye.position, eye.forward);
            if (depth <= cam.nearClipPlane) continue;
            float perPixel = cam.orthographic ? 2f * cam.orthographicSize / Screen.height
                                              : 2f * depth * Mathf.Tan(cam.fieldOfView * .5f * Mathf.Deg2Rad) / Screen.height;
            line.t.position -= eye.up * (down * perPixel);
            line.placedAt = line.t.localPosition;
            line.slid = down;
        }
    }

    // The line's words (its drawn bounds) on the screen; false when any corner is behind the camera.
    bool OnScreen(TMP_Text text, Camera cam, out Rect rect)
    {
        rect = default;
        Bounds b = text.textBounds;
        if (b.size.x <= 1e-5f || b.size.y <= 1e-5f) return false;   // nothing drawn yet (its first letters are still to come)
        Transform t = text.transform;
        corners[0] = t.TransformPoint(new Vector3(b.min.x, b.min.y, b.center.z));
        corners[1] = t.TransformPoint(new Vector3(b.max.x, b.min.y, b.center.z));
        corners[2] = t.TransformPoint(new Vector3(b.max.x, b.max.y, b.center.z));
        corners[3] = t.TransformPoint(new Vector3(b.min.x, b.max.y, b.center.z));
        float x0 = float.MaxValue, y0 = float.MaxValue, x1 = float.MinValue, y1 = float.MinValue;
        for (int i = 0; i < 4; i++)
        {
            Vector3 p = cam.WorldToScreenPoint(corners[i]);
            if (p.z <= cam.nearClipPlane) return false;
            x0 = Mathf.Min(x0, p.x); y0 = Mathf.Min(y0, p.y); x1 = Mathf.Max(x1, p.x); y1 = Mathf.Max(y1, p.y);
        }
        rect = Rect.MinMaxRect(x0, y0, x1, y1);
        return true;
    }

    /// <summary>For the checks: <paramref name="text"/>'s words on the screen as drawn last (pixels from the bottom left), or empty.</summary>
    public static Rect WordsOnScreen(TMP_Text text)
    {
        Camera cam = Camera.main;
        if (Instance == null || text == null || cam == null) return Rect.zero;
        return Instance.OnScreen(text, cam, out Rect r) ? r : Rect.zero;
    }
}
