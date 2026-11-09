using UnityEngine;

// ---------------------------------------------------------------------------
// THE BENCH'S ONE OUTLINE: WHAT WEARS IT, AND ITS BREATH (8 Nov 2026, Round 6)
//
// His verdict of 7 Nov, after playing the bench: "the highlighting of the items now is just terrible when working on the bench
// idk, its like we went backwards, i loved the highlight of the overal item but i just wanted it to be more apparent, yet we
// went backwards", and "we literally are doing a highlighted circle on everything and it looks so sooo ugly". His call 4,
// approved as recommended ("go with your better judgement on all the calls made", 7 Nov 18:15): outline only, the 2 Nov look
// at twice the weight with a soft glow and a slow breath, on the device and the suggested tool; nothing drawn on parts: no
// beacon, no spot rings, no per-piece bands, no dashed "underneath" rings, no words. The page he read put the rule this way:
// "one outline, on the whole thing, and nothing on its parts. The device and the suggested tool get the same outline. Where to
// work is shown by the item itself: the dirt is visible, the screws are visible, the crack is visible."
//
// So this file draws nothing of its own any more (until 7 Nov it drew the tool's beacon, a ring on every target, dashed rings
// with "Underneath: flip it", the Help press's flash and waves, the white "nothing left" flash and the mark on the mat where a
// carried device goes: all gone; the ring graphic itself lives on in BenchRing.cs for the marks Builder A retires). It decides,
// each frame, which ONE thing wears BenchOutline's one outline (BenchOutline.Glow: the look is there), and breathes it:
//   * while a close-up is open on a job not finished, the game running and the phone down;
//   * the step's tool, while it lies in its stand and isn't in hand (on a pad, whichever LB / RB has picked is in hand): the
//     nearest of its kind to the device. Which tool comes next is the outline's to say, as on 2 Nov;
//   * otherwise the device itself, whole: when the step is a flip (the work lies on the face turned down: the 2 Nov photo he
//     loved), while the tool is in hand or the step wants the bare hand, and with every step ticked and the job unfinished. The
//     device is what is being worked on, so it wears the highlight he loved; never its parts;
//   * nothing at "Fixed!", nothing over the pause phone or the recap, nothing outside the close-up (first person, the walking
//     view, from above: the floor marker is the one pointer there now, Builder A's);
//   * a tick: the next one waits 0.3 s (BenchCards.StepSince; the eye goes to the tick, then back);
//   * the breath: the band's alpha from BenchOutline.BreathLow (0.85) to 1 and back once every BreathSeconds (2 s), on UiClock
//     (a pure function of the time, so it holds while the phone pauses and breathes the same at 15 fps as at 60). No scale, no
//     pulse: the stuck nudge and the Help press move the cards and the dirt's own gold now, never the outline.
//
// After BenchCards (DefaultExecutionOrder 100): the cards take the new close-up's steps in their own LateUpdate, so the first
// frame of a close-up already outlines the step's thing, not the device for a frame and then the tool.
//
// LabHidden lets a lab photograph the same frame with the outline off, to find it in the pixels.
// ---------------------------------------------------------------------------
[DefaultExecutionOrder(100)]
public sealed class BenchGlow : MonoBehaviour
{
    const float WaitAfterTick = .3f;

    public static BenchGlow Instance { get; private set; }

    // ------------------------------------------------------------------ what the labs read

    /// <summary>What wears the outline now: the device's GameObject, the suggested tool's, or null.</summary>
    public static GameObject Outlined => Instance != null ? Instance.shown : null;
    /// <summary>The suggested tool wearing the outline in its stand now, or null.</summary>
    public static ToolPickup GlowingTool => Instance != null && Instance.shown != null ? Instance.tool : null;
    /// <summary>The device itself wears the outline now.</summary>
    public static bool DeviceGlowing => Instance != null && Instance.shown != null && Instance.job != null && Instance.shown == Instance.job.gameObject;
    /// <summary>How many things wear the outline now: one at most.</summary>
    public static int Count => Instance != null && Instance.shown != null ? 1 : 0;
    /// <summary>Whether <paramref name="thing"/> itself (its own GameObject) wears the outline now.</summary>
    public static bool IsGlowing(Component thing) => thing != null && Outlined != null && thing.gameObject == Outlined;

    // Read by files outside this round's bench lane (Builder A's Day1GuideCheck and DayOneGuideUI, written before the marks
    // came out), and true to what the bench draws now: no mark on the mat, no ring on the screen. Integration deletes them once
    // nothing reads them (Builder B's report, Requests).
    public static bool PutDownShowing => false;
    public static Vector3 PutDownPoint => Vector3.zero;
    public static float PutDownRadius => .1f;
    public static bool SeatRinged => false;
    public static int RingsShowing => 0;

    /// <summary>
    /// Labs (7 Nov 2026): true takes the outline off from the next LateUpdate on, for a frame to set against the frame with it
    /// (the outline found in the pixels, whatever the post-processing does to its colour). Put back to false by whoever set
    /// it; nothing else reads it.
    /// </summary>
    public static bool LabHidden;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        Instance = null;
        LabHidden = false;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        if (FindAnyObjectByType<BenchGlow>() != null) return;
        var host = new GameObject("Bench glow (runtime)");
        DontDestroyOnLoad(host);
        host.AddComponent<BenchGlow>();
    }

    // ------------------------------------------------------------------ state

    JobBase job;
    ToolPickup[] tools;
    GameObject shown;
    ToolPickup tool;

    void Awake() => Instance = this;

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    void OnDisable() => Show(null, null);

    // ------------------------------------------------------------------ every frame

    void LateUpdate()
    {
        ItemInspector inspector = ItemInspector.Instance;
        JobBase focused = inspector != null ? inspector.FocusedItem : null;
        if (focused != job) Begin(focused);

        GameObject want = null;
        ToolPickup wantTool = null;
        if (!LabHidden && focused != null && Time.timeScale > 0f && !RecapUI.Showing && !focused.IsFinished)
        {
            RepairChecklist.Step step = BenchCards.CurrentStep;
            if (step == null || UiClock.Now - BenchCards.StepSince >= WaitAfterTick)
            {
                if (step != null && !step.under && step.tool != ToolType.Hand && inspector.CurrentTool != step.tool)
                    wantTool = ToolFor(step.tool, focused);
                want = wantTool != null ? wantTool.gameObject : focused.gameObject;
            }
        }
        Show(want, wantTool);
        if (shown != null) BenchOutline.Breathe(Breath(UiClock.Now));
    }

    // The band's alpha at `now`: BreathLow at the start of each BreathSeconds, 1 half way, eased (a cosine).
    static float Breath(float now)
    {
        float wave = .5f - .5f * Mathf.Cos(now * Mathf.PI * 2f / BenchOutline.BreathSeconds);
        return Mathf.Lerp(BenchOutline.BreathLow, 1f, wave);
    }

    void Show(GameObject want, ToolPickup wantTool)
    {
        if (want != shown && shown != null) BenchOutline.Glow(shown, false);
        shown = want;
        tool = want != null ? wantTool : null;
        // Every frame it is on: the pieces that left the thing or came back to it since (BenchOutline.Glow).
        if (shown != null) BenchOutline.Glow(shown, true);
    }

    void Begin(JobBase focused)
    {
        Show(null, null);
        job = focused;
        tools = focused != null ? FindObjectsByType<ToolPickup>(FindObjectsSortMode.None) : null;
    }

    // The step's tool at rest: the one of its kind nearest the device (ItemInspector's own rule for LB / RB).
    ToolPickup ToolFor(ToolType type, JobBase focused)
    {
        if (tools == null) return null;
        ToolPickup best = null;
        float nearest = float.PositiveInfinity;
        foreach (ToolPickup t in tools)
        {
            if (t == null || t.tool != type || t.InHand || !t.isActiveAndEnabled) continue;
            float d = (t.transform.position - focused.transform.position).sqrMagnitude;
            if (d < nearest) { nearest = d; best = t; }
        }
        return best;
    }
}
