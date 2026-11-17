using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using TMPro;
using Unity.Cinemachine;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UI;

// ---------------------------------------------------------------------------
// NIGHT 0 CHECK: THE BINS, THE DEAL, THE ERRAND AND THE RETURN, DRIVEN (a lab session only: Fixit Fidget > Night >
// Night 0 - Play check; claude/the-man-at-the-bins-story.md)
//
// From Day 1's recap (NightOneSteps' made-up Day 1: Grace mentioned Barnaby) to Grace's visit on Day 2:
//   1. "Close up for the night": Ace is just inside the café's back door with the bin bag, the night's clock waits,
//      and nothing else is offered (not Grace's gnome, not calling it a night);
//   2. "Take the bins out": a blink, and Ace is out on Back Street; the camera looks at the bins from the street;
//   3. "Bin it": the near lid lifts, the bag goes in, the lid drops; the lamp stutters, the view pushes in, the far
//      lid lifts and he stands up out of the dumpster;
//   4. the deal: two replies (1 and 2 on the keyboard when the Game view has it, as a player would), his warmth
//      nudged by each (+1, then 0), the notebook's first pages his (in his hand; on the night's page, since 23 Oct 2026,
//      Barnaby on top and the man at the bins first of the people, his pages behind him), the deal made, the clock
//      running, Night 0 over;
//   5. the errand: Barnaby taken from Grace's step goes into Ace's hand (not onto the shelf), and in first person he sits
//      low on the right of the view, looking back at Ace (photo 09b: his hat the right way out, 6 Oct 2026); back at the
//      bins he pops up as Ace comes (he ducked back in after the deal), and "Give him Barnaby": the return (one reply,
//      +1), the gnome in his corner turned to face the street, Nerve learned, a page for the notebook, and he ducks again;
//   6. "Call it a night" at the back door; Day 2's save has all of it; Grace comes in, and the straight face's green is
//      wider (Nerve).
// Also: standing near him adds no garbage a frame. A photo at each step and report.txt go to
// Logs/Night/night-zero-check-<time>/. Nothing is saved in the scene; the lab save is the only file written (by the game).
//
// Playtest 4 (10 Oct 2026): the deal's line about Grace fits her day. From the usual made-up Day 1 (her camera done well) he says
// "Grace likes you."; from Fixit Fidget › Playtest 4 › Content › Lab - Night 0 after Grace walked out (GraceWalkedOutKey: she
// walked out with her camera unfixed) he says "Grace walked out." in its place, and every other line of the deal is said as ever.
// One check more than before (96 where it was 95).
//
// Playtest 7 (19 Oct 2026): the Now line (DayOneGuideUI, top left; NightCycle.NowLine) says the night's goal at each step: the
// bag out the back door, the bag in the bins, hidden through the deal, Barnaby on Grace's step at 12 West Street, Barnaby to
// the man, home; the reveal camera stays on through the deal; the replies are taken the day's way (down moves the highlight,
// E says it); the note after the deal names her number and street and is waited for (notes queue now, never cut short).
//
// His own playtest (22 Oct 2026): the night's "You" stayed off in first person and came back from above (five checks and
// photo 02b). 8 Nov 2026 (Round 6): the "You" pin is gone with every pin (his verdict of 7 Nov), and so are those checks; one
// check holds that nothing is pinned over the night's first frame. The view itself finds Ace (N065, below).
//
// 26 Oct 2026 (Icons 2): with Barnaby in hand the real notebook page is opened (after the Now line's "notes" nudge was seen):
// tonight's entry wears the Now line's chip, the bins, first in its line (photo 09b-notebook-barnaby-in-hand); then closed.
// Two checks more.
//
// His playtest (1 Nov 2026):
//   * N065 (15:13): "Why did I, the player, have to rotate the camera all the way just so that I know where Ace is?" This check
//     only looked for the "You" pin. Now Day 1's recap is left looking from the east, far (40 m), as his Monday was, and the
//     night must open with Ace plainly in view (CafeViewMode.OpenNightAt, which the bins call as they put him at the back
//     door): on screen, at least 80 px tall at 1080p, every line of sight to him clear of colliders but his own (at least six
//     of seven), and seen in pixels (a frame with him against one without him: the share of his box that changes). The night
//     begins once a session, so three more day-end views (from the west low and far, from the north steep and near, the café's
//     own home view) and first person turned away from the door are put back through the same call: from above, Ace as
//     before; in first person, facing the door (it ahead, near the middle); V back up, Ace again. Photos 02a, 02c-02g.
//   * His answer a2 (after the bins talk a zoom "lags or freezes for a moment"): the deal's reveal camera hands back to his view
//     over CafeViewMode.HandBackBlend: the screen is half way back to his camera within 0.32 s (the old ease-in-out took
//     0.375 s just to get half way, and showed a zoom at 5% 0.1 s in), and the brain has its own default blend back after.
//
// His playtest (6 Nov 2026), 3.1, the freeze at the bins (M41: "I had the notebook open, I just binned it... It came froze... I
// couldn't do anything with the controller when I had the notebook open and I binned at the same time"). This lab opened the
// page only after the deal and answered with keys or Barks.Choose, so it passed 142 of 142 on his Mac while the pad locked. Now
// the bins and the deal are THE PAD LEG, driven by a virtual pad alone, as he played it: at the dumpster D-pad up opens the page
// (it opens on tonight's task, N5, and the strip's Sneak hint is the pad's own stick press, 3.2), ✕ bins the bag with it open; in
// the reveal ○ closes it and D-pad up opens it again; the deal closes it as it begins (within 0.5 s his first line is on screen),
// over the chips D-pad up doesn't open it, between his lines D-pad up opens it (the deal waits behind it) and closes it again;
// ✕ moves his lines on, D-pad down moves the highlight and ✕ says it (never Barks.Choose or Barks.Advance). A watchdog fails the
// lab if his scene holds Ace behind the page for more than 1.5 s (the lab's own deliberate opening aside). The virtual pad goes
// after the deal; the rest of the night is driven as before. Photos 04b (the page open at the bins), 06b (his first line).
//
// 16 Nov 2026 (Round 2, the night's look; the ledger's hole 4): notes, not checks (the look is the lead's pick from Night look - the
// sweep): the street's dark in the roof photos 02, 03, 09 and 12 (median 25 or less, 40% or more deep dark), and the lid in 06 (its
// brightest pixel 235 or less, the photo under 0.1% blown). Once the look is chosen, the two lines become checks. The count is unchanged.
// ---------------------------------------------------------------------------
public sealed partial class NightZeroCheck : MonoBehaviour
{
    public const string PendingKey = "FixitFidget.NightZero.Check";
    /// <summary>Set with PendingKey by the "Grace walked out" lab (Playtest4ContentSteps): the deal should say she walked out.</summary>
    public const string GraceWalkedOutKey = "FixitFidget.NightZero.Check.GraceWalkedOut";

    public string folder;
    /// <summary>This run's Day 1 had Grace walk out (the lab save says so): the deal says "Grace walked out.".</summary>
    public bool graceWalkedOut;

    const BindingFlags Any = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
    const string Grace = GraceCameraEpisode.ProfileId;
    // The back street and West Street, where the night tour walks them (NightTour).
    const float BackStreet = 22.12f, WestStreet = -11.88f;

    readonly StringBuilder report = new StringBuilder();
    int checks, failures, photos;
    float started;
    bool lastWait;

    PlayerMovement movement;
    PlayerInteractor interactor;
    CafeViewMode view;
    ConversationController conversation;
    SaveManager saves;
    NightLedger ledger;
    NightZeroSet set;
    DayOneGuideUI guide;

    // 1 Nov 2026 (N065): the night's first view must show Ace at least this tall, pixels at 1080p (the day's 24-48 m make him
    // about 45-65; the opening's 14 m about 110), with at least this share of his box's lower part changing in pixels.
    const float ReadablePx = 80f, SeenShare = .1f;
    // 1 Nov 2026 (a2): the reveal camera's hand-back: seconds from the hand-back to the screen half way to his camera (-1: not yet).
    float handBackHalfway = -1f;
    bool handBackWatched;
    // 6 Nov 2026 (3.1): the pad leg's virtual pad, and the watchdog (a held scene behind the page: the longest stretch, in seconds;
    // pageOnPurpose while the lab itself has opened the page over the scene).
    Gamepad labPad;
    bool watching, pageOnPurpose;
    float heldBehindPage, longestBehindPage;

#if UNITY_EDITOR
    // Asked for by the editor (NightZeroSteps) for this lab Play session: start once the scene is up.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void StartFromTheEditor()
    {
        if (PlayerPrefs.GetInt(PendingKey, 0) == 0) return;
        bool walkedOut = PlayerPrefs.GetInt(GraceWalkedOutKey, 0) == 1;
        PlayerPrefs.DeleteKey(PendingKey);
        PlayerPrefs.DeleteKey(GraceWalkedOutKey);
        PlayerPrefs.Save();
        if (!CafeLab.Active)
        {
            Debug.LogWarning("[Night 0 check] The check was asked for outside a lab session; it only runs in the lab.");
            return;
        }
        var go = new GameObject("Night 0 check (this Play session only)");
        var check = go.AddComponent<NightZeroCheck>();
        check.graceWalkedOut = walkedOut;
        check.folder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Logs", "Night",
            $"night-zero-check-{(walkedOut ? "grace-walked-out-" : "")}{DateTime.Now:yyyy-MM-dd_HHmmss}"));
    }
#endif

    IEnumerator Start()
    {
        started = Time.realtimeSinceStartup;
        if (string.IsNullOrEmpty(folder))
            folder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Logs", "Night", $"night-zero-check-{DateTime.Now:yyyy-MM-dd_HHmmss}"));
        Directory.CreateDirectory(folder);
        report.AppendLine("Night 0 - play check (the bins, the deal, the errand, the return), lab session" +
                          (graceWalkedOut ? ", from a Day 1 on which Grace walked out" : ""));
        report.AppendLine(DateTime.Now.ToString("yyyy-MM-dd HH:mm"));
        report.AppendLine();
        Debug.Log($"[Night 0 check] Running: about three or four minutes. Hands off the mouse and keyboard until it reports. {folder}");

        var steps = new Stack<IEnumerator>();
        steps.Push(Run());
        while (steps.Count > 0)
        {
            IEnumerator step = steps.Peek();
            bool more;
            try { more = step.MoveNext(); }
            catch (Exception e)
            {
                Check(false, "the check ran to its end (it stopped: " + e.Message + ")");
                Debug.LogException(e);
                break;
            }
            if (!more) { steps.Pop(); continue; }
            if (step.Current is IEnumerator nested) { steps.Push(nested); continue; }
            yield return step.Current;
        }
        Finish();
    }

    IEnumerator Run()
    {
        // ---------- Day 1's recap ----------
        yield return Until(() => DayClock.Instance != null && DayClock.Instance.DayOver && RecapShowing(), 15f, "the lab opened on Day 1's recap");
        if (!lastWait) yield break;
        movement = FindAnyObjectByType<PlayerMovement>();
        interactor = movement != null ? movement.GetComponent<PlayerInteractor>() : null;
        view = movement != null ? movement.GetComponent<CafeViewMode>() : null;
        conversation = movement != null ? movement.GetComponent<ConversationController>() : null;
        saves = SaveManager.Instance;
        ledger = saves != null ? saves.Night : null;
        set = NightZeroSet.Instance;
        guide = FindAnyObjectByType<DayOneGuideUI>();
        Check(guide != null, "the HUD has its guide (the Now line is drawn by it, day and night)");
        Check(movement != null && interactor != null && view != null && conversation != null && ledger != null, "Ace and the save manager are in the scene");
        Check(set != null && set.insideDoor != null && set.outsideDoor != null && set.nearLid != null && set.farLid != null && set.inside != null,
            "the bins are in the scene (Bins 1): " + (set != null ? set.Describe() : "none"));
        NightLines lines = NightLines.Current;
        Check(lines != null && lines.FindScene(LodgerStory.DealScene) != null && lines.FindScene(LodgerStory.ReturnScene) != null
              && lines.FindScene(LodgerStory.DealScene).choices != null && lines.FindScene(LodgerStory.DealScene).choices.Length == 2,
            "the Night lines have the deal (with its two replies) and the return (Barks 1)");
        if (movement == null || interactor == null || view == null || ledger == null || set == null || lines == null) yield break;
        Check(!ledger.MetHim && ledger.Warmth == 0 && ledger.Lessons.Count == 0, "nobody has met him yet");
        NightThing barnaby = NightThings.GnomeOfGrace;
        // The gnome by its id: since session 3 there is more than one thing to take (Grace's cups).
        NightTrophy gnome = FindObjectsByType<NightTrophy>(FindObjectsInactive.Include).FirstOrDefault(t => t.thingId == barnaby.id);
        TrophyShelf shelf = FindAnyObjectByType<TrophyShelf>();
        HomeDoor door = HomeDoor.Find("home.grace");
        Check(gnome != null && shelf != null && door != null, "Grace's gnome, Ace's shelf and Grace's door are in the scene");
        if (gnome == null || shelf == null || door == null) yield break;
        Check(saves.Notebook.Knows(barnaby.id), "the notebook has what Grace said about Barnaby on Day 1");
        if (view.FirstPersonSelected) view.SetFirstPerson(false);
        // 1 Nov 2026 (N065): the day ends looking from the east, far (his Monday: the café's east wall between the camera and the
        // back door's corner). The night keeps the day's view as it falls; its first view must find Ace anyway.
        view.OrbitTo(270f, 50f, 40f);
        yield return null;
        yield return Photo("01-day-1-recap");

        // ---------- Night 0: at the back door with the bag ----------
        RecapButton().onClick.Invoke();
        yield return Until(() => NightCycle.Instance != null && NightCycle.Instance.Now == NightCycle.Phase.Night, 12f, "the recap's button began the night");
        if (!lastWait) yield break;
        NightZero zero = NightZero.Instance;
        Lodger man = Lodger.Instance;
        Check(zero != null && NightZero.Pending && zero.Now == NightZero.Step.AtTheDoor, "Night 0 opened the night (" + (zero != null ? zero.Describe() : "none") + ")");
        Check(man != null && !man.Up, "the man at the bins is there, hidden in the dumpster");
        if (zero == null || man == null) yield break;
        Check(Flat(movement.transform.position - set.insideDoor.position).magnitude < .3f, $"Ace is just inside the back door ({Where(movement.transform.position)})");
        Check(NightCarry.Current != null && NightCarry.Current.HeldId == NightZero.BagId, "with the bin bag in hand");
        Check(NightWalk.Instance.ClockHeld, "the night's clock waits");
        float hour = NightWalk.Instance.Hour;
        yield return Seconds(1.6f);   // the fade in
        Check(Mathf.Approximately(hour, NightWalk.Instance.Hour), $"…it hasn't moved ({hour:0.00})");
        // 1 Nov 2026 (N065): "Why did I, the player, have to rotate the camera all the way just so that I know where Ace is?"
        Vector3 opened = view.OverheadAngle;
        Check(view.NightOpenings == 1 && !view.FirstPersonSelected,
            $"the night's first view was set as Ace was put at the back door ({view.NightOpenings} time(s)): turn {opened.x:0}°, tilt {opened.y:0}°, {opened.z:0.0} m (the day ended at 270°, 50°, 40 m)");
        yield return AceInView("the night opens (the day ended looking from the east, 40 m away)", "02a-night-opens-on-ace");
        Check(NoteShowing().Contains("the bins"), $"the note says what to do (\"{NoteShowing()}\")");
        Check(!gnome.IsAvailable && !NightCycle.Instance.CanCallItANight, "nothing else is offered yet: not Grace's gnome, not calling it a night");
        yield return Until(() => interactor.CurrentPrompt == "Take the bins out", 4f, "the prompt reads \"Take the bins out\"");
        yield return NowLine("Take the rubbish out the back door", "at the back door the Now line says to take the bag out", NoteIcons.Door);
        // (Playtest 7's "You" over Ace for the night's first seconds, and its first-person checks of 22-23 Oct, went on 8 Nov 2026,
        // Round 6, with every pin: his verdict of 7 Nov. The night's first view on Ace at the back door (N065, below) finds him.)
        Check(UiPins.Instance == null || UiPins.Instance.AllHidden, "nothing is pinned over the night's first frame (no \"You\", no name: the pins are off at night)");
        yield return Photo("02-night-0-at-the-back-door");

        // ---------- 1 Nov 2026 (N065): the night's first view from other day-end views, and from first person ----------
        // The night begins once a session, so the others go back through the call nightfall makes as the bins put Ace here
        // (CafeViewMode.OpenNightAt), each from its own day-end view first.
        var dayEnds = new List<(float yaw, float pitch, float distance, string what, string photo)>
        {
            (90f, 40f, 48f, "from the west, low, 48 m", "02c-opens-from-the-west-far"),
            (180f, 68f, 24f, "from the back street, steep, 24 m", "02d-opens-from-the-north-steep"),
            (0f, 43f, 34f, "the café's own home view from the street, 34 m", "02e-opens-from-the-home-view"),
        };
        foreach (var dayEnd in dayEnds)
        {
            view.OrbitTo(dayEnd.yaw, dayEnd.pitch, dayEnd.distance);
            yield return null;
            view.OpenNightAt(set.insideDoor);
            yield return null;
            yield return null;
            yield return AceInView($"the night's first view, the day ended {dayEnd.what}", dayEnd.photo);
        }
        // First person, turned away from the door (a day can end looking anywhere): he faces the door, it ahead.
        view.SetFirstPerson(true);
        yield return Until(() => view.FirstPersonSelected, 2f, "V: first person at the back door, for the night's first view");
        yield return Seconds(.9f);   // the blend into first person
        view.LookTo(set.insideDoor.eulerAngles.y + 160f, -4f);
        yield return null;
        view.OpenNightAt(set.insideDoor);
        yield return null;
        yield return null;
        yield return FacesTheDoor("the night's first view in first person, the day ended looking away from the door", "02f-opens-in-first-person-facing-the-door");
        yield return NoticeReads("02f-opens-in-first-person-facing-the-door");   // 16 Nov 2026 (Door 1): the lamp over the back door
        view.SetFirstPerson(false);
        Camera upEye = Camera.main;
        yield return Until(() => !view.FirstPersonSelected && upEye != null && Vector3.Distance(upEye.transform.position, movement.transform.position) > 5f, 3f,
            "V back to the view from above");
        yield return Seconds(.9f);   // the blend up
        yield return AceInView("V back from first person: the first view from above was set too", "02g-opens-then-v-from-above");

        // ---------- any door (playtest 3): out the front with the bag, the dumpster would take it; back in, the back door offers the way ----------
        Vector3 insideBefore = movement.transform.position;
        MoveAce(new Vector3(.12f, 0f, -2.2f));   // on the street in front of the café's door
        yield return null;
        yield return null;
        Check(zero.Now == NightZero.Step.Outside && zero.CanBinIt, "out the front door with the bag, the step follows Ace: \"Bin it\" would be offered at the dumpster");
        MoveAce(insideBefore);
        yield return null;
        yield return null;
        Check(zero.Now == NightZero.Step.AtTheDoor, "back inside, the back door is the way again");
        yield return Until(() => interactor.CurrentPrompt == "Take the bins out", 3f, "…and its prompt is back");

        // ---------- out the back ----------
        Press();
        yield return Until(() => zero.Now == NightZero.Step.Outside && Flat(movement.transform.position - set.outsideDoor.position).magnitude < .3f, 3f,
            "E took Ace out through the back door (a blink) onto Back Street");
        yield return Until(() => man.InBinsView, 2f, "round the back, the camera looks at the bins from the street");
        yield return Seconds(1.2f);   // the camera's turn
        yield return NowLine("Put the bag in the bins", "outside with the bag the Now line says to bin it", NoteIcons.Bins);
        Check(!NoteShowing().Contains(NightCycle.LastJobNote), $"\"{NightCycle.LastJobNote}\" came down with the back door used (the note: \"{Short(NoteShowing())}\")");
        yield return Photo("03-out-on-back-street");
        yield return Walk(new List<Vector3> { new Vector3(6.25f, 0f, 20.2f), set.binSpot.position }, new List<float> { .35f, .25f }, "to the dumpster's near half");
        yield return Until(() => interactor.CurrentPrompt == "Bin it", 3f, "at the dumpster the prompt reads \"Bin it\"");
        yield return Photo("04-bin-it");

        // ---------- 6 Nov 2026 (3.1): the pad leg, as he played it: the page open at the bins ----------
        NightNotebook page = NightWalk.Instance != null ? NightWalk.Instance.NotebookPage : null;
        Check(page != null && !page.Open, "the night has its notebook page, closed");
        if (page == null) yield break;
        int closedForScenes = NightNotebook.ClosedForScenes;
        // The notebook never opened yet this session: the Now line ends with its key and "notes" (playtest 7's nudge), until it is.
        Check(!NightNotebook.EverOpened && NightCycle.NowLine.Contains(" · ") && NightCycle.NowLine.EndsWith(" notes", StringComparison.Ordinal),
            $"the notebook never opened, the Now line ends with the notebook's icon and \"notes\" (\"{Short(NightCycle.NowLine)}\")");
        PlugInPad();
        yield return Frames(2);
        yield return PadPress(GamepadButton.DpadUp);
        Check(page.Open && PadInput.UsingPad, "the pad: D-pad up opened the notebook page at the dumpster, the bag in hand (as he did)");
        CheckTask(page, "the page at the bins");   // N5
        CheckSneakGlyph();                          // 3.2
        yield return Photo("04b-the-page-open-at-the-bins-pad");

        // ---------- the bins ----------
        float nearMost = 0f, farMost = 0f;
        bool sawCamera = false, sawHimRise = false, heldDuring = true, revealPhoto = false, midReveal = false;
        float binned = Time.realtimeSinceStartup;
        yield return PadPress(GamepadButton.South);   // "Bin it" on ✕, the page open
        Check(zero.Now == NightZero.Step.Binning || zero.Now == NightZero.Step.Reveal || zero.Now == NightZero.Step.Deal,
            $"the pad: ✕ binned the bag with the page open ({zero.Now})");
        while (zero.Now != NightZero.Step.Deal && zero.Now != NightZero.Step.Done && Time.realtimeSinceStartup - binned < 12f)
        {
            nearMost = Mathf.Max(nearMost, Angle(set.nearLid));
            farMost = Mathf.Max(farMost, Angle(set.farLid));
            sawCamera |= set.revealCamera != null && set.revealCamera.activeSelf;
            sawHimRise |= man.Up;
            if (zero.Now == NightZero.Step.Binning || zero.Now == NightZero.Step.Reveal) heldDuring &= PlayerMovement.Held;
            if (!revealPhoto && man.Up && set.revealCamera != null && set.revealCamera.activeSelf && farMost > 60f)
            {
                revealPhoto = true;
                yield return Photo("05-the-lid-lifts");
            }
            // In the reveal (Ace held, not a talk): ○ closes the page and D-pad up opens it again, as a player could then.
            if (!midReveal && zero.Now == NightZero.Step.Reveal && man.Up)
            {
                midReveal = true;
                bool openBefore = page.Open;
                int backs = page.ClosedByBack;
                yield return PadPress(GamepadButton.East);
                bool closedByBack = !page.Open && page.ClosedByBack == backs + 1;
                yield return PadPress(GamepadButton.DpadUp);
                Check(openBefore && closedByBack && page.Open && zero.Now == NightZero.Step.Reveal,
                    $"in the reveal (Ace held) ○ closed the page and D-pad up opened it again ({(openBefore ? "open" : "CLOSED")} through the bag going in, " +
                    $"○ {(closedByBack ? "closed it" : "DIDN'T close it")}, D-pad up {(page.Open ? "opened it" : "DIDN'T open it")}; still {zero.Now})");
            }
            yield return null;
        }
        Check(midReveal, "the page was tried in the reveal (○ to close, D-pad up to open)");
        Check(zero.Now == NightZero.Step.Deal || zero.Now == NightZero.Step.Done, $"the reveal ran its course ({zero.RevealSeconds:0.0} s from the bag to his first line)");
        Check(nearMost > 40f, $"the near lid lifted for the bag ({nearMost:0}°)");
        Check(NightCarry.Current == null || !NightCarry.Current.Holding, "the bag went in: Ace's hand is empty");
        Check(sawCamera, "the view pushed in for the lid (the reveal camera came on)");
        Check(sawHimRise && farMost > 90f, $"the far lid stood open ({farMost:0}°) and he stood up out of the dumpster");
        PolygonNpcVisual his = man.Speaker.GetComponent<PolygonNpcVisual>();
        int extra = 0;
        foreach (SkinnedMeshRenderer skin in man.Speaker.GetComponentsInChildren<SkinnedMeshRenderer>())
            if (skin.enabled && (his == null || his.VisualInstance == null || !skin.transform.IsChildOf(his.VisualInstance.transform))) extra++;
        Check(his != null && his.VisualInstance != null && extra == 0,
            $"one body: his own look ({man.Look}), nothing of the café's walk-in outfits showing under it ({extra} other part(s) drawn)");
        Check(heldDuring, "Ace held still while it happened");

        // ---------- the deal ----------
        yield return Until(() => Barks.ScenePlaying, 3f, "the deal began");
        // 3.1: the deal holds Ace and opens on a line he answers ("choosing" from its first frame): it closes the page as it begins,
        // so his line is drawn, its clock runs and the chips can come up. Within half a second his first line is on screen.
        StartCoroutine(WatchTheHeldScene());
        Barks.Shown first = default;
        yield return Until(() => !page.Open && !Barks.Hidden && Barks.TryGetShown(man.Speaker, out first) && first.alpha > .05f, .5f,
            "3.1: the deal closed the page as it began, and within 0.5 s his first line is on screen");
        Check(NightNotebook.ClosedForScenes == closedForScenes + 1, $"...closed by the held scene itself ({NightNotebook.ClosedForScenes - closedForScenes} time(s)): \"{Short(first.text)}\"");
        yield return Photo("06b-his-first-line-the-page-closed");
        yield return Seconds(.6f);
        Check(set.revealCamera != null && set.revealCamera.activeSelf, "the reveal camera stays on through the deal: he and his lines are framed");
        // 1 Nov 2026 (a2): watched from now, every frame, for the moment the reveal camera hands back to his view.
        CinemachineBrain brain = Camera.main != null ? Camera.main.GetComponent<CinemachineBrain>() : null;
        CinemachineBlendDefinition ownBlend = brain != null ? brain.DefaultBlend : default;
        if (set.revealCamera != null && set.revealCamera.activeSelf) StartCoroutine(WatchTheHandBack());
        Check(guide == null || !guide.CardShowing, "the Now line hides while his scene plays");
        yield return Photo("06-the-deal-begins");
        yield return LidHolds("06-the-deal-begins");   // 16 Nov 2026 (Round 2): the lid under the lamp holds its colour
        int warmthBefore = ledger.Warmth;
        int choices = 0;
        bool triedUpOverChips = false, triedPageBetween = false;
        float dealStart = Time.realtimeSinceStartup;
        // 3.1: the deal on the pad alone (✕ reads on, D-pad down moves the highlight, ✕ says it; never Barks.Choose or Advance).
        while (Barks.ScenePlaying && Time.realtimeSinceStartup - dealStart < 90f)
        {
            if (Barks.Choosing)
            {
                yield return Until(() => Barks.ChipsUp, 3f, $"reply {choices + 1}: the chips come up");
                int pick = choices == 0 ? 0 : 1;
                string firstReply = lines.FindLine(choices == 0 ? "ace.night0.02" : "ace.night0.10a")?.text ?? "?";
                Check(Barks.ReplyText(0) == firstReply, $"reply {choices + 1}: the first chip is \"{Barks.ReplyText(0)}\", the second \"{Barks.ReplyText(1)}\"");
                yield return Seconds(.4f);
                ChipsClear($"reply {choices + 1}");
                yield return Photo($"07-the-deal-reply-{choices + 1}");
                if (!triedUpOverChips)
                {
                    // Over the chips the D-pad is the reply's (playtest 7's one way to choose): up doesn't open the page.
                    triedUpOverChips = true;
                    yield return PadPress(GamepadButton.DpadUp);
                    Check(!page.Open && Barks.Choosing && Barks.Highlighted == 0,
                        $"over the chips D-pad up doesn't open the page (it's the reply's: the highlight stays on reply {Barks.Highlighted + 1})");
                }
                int was = ledger.Warmth;
                yield return AnswerOnPad(pick, choices + 1);
                Note($"reply {choices + 1}: warmth {was} to {ledger.Warmth}");
                choices++;
                continue;
            }
            if (choices == 1 && !triedPageBetween)
            {
                // Between his lines: D-pad up opens the page over the held deal; the deal waits behind it (nothing is missed) and
                // D-pad up closes it again: closing never waits.
                triedPageBetween = true;
                pageOnPurpose = true;
                int line = Barks.SceneLine;
                yield return PadPress(GamepadButton.DpadUp);
                bool pageOpened = page.Open;
                yield return Seconds(1.2f);
                bool waited = Barks.Hidden && Barks.SceneLine == line && Barks.ScenePlaying;
                yield return PadPress(GamepadButton.DpadUp);
                pageOnPurpose = false;
                yield return null;
                Check(pageOpened && waited && !page.Open && !Barks.Hidden,
                    $"between his lines D-pad up opened the page ({(pageOpened ? "open" : "NOT OPEN")}), the deal waited behind it on line {line} " +
                    $"({(waited ? "it did" : "it DIDN'T")}), and D-pad up closed it again ({(page.Open ? "STILL OPEN" : "closed")})");
                continue;
            }
            yield return Seconds(.85f);
            if (!Barks.Choosing && Barks.ScenePlaying) yield return PadPress(GamepadButton.South);   // ✕, as a player reads on
        }
        watching = false;
        Check(longestBehindPage <= 1.5f,
            $"the watchdog: his scene never held Ace behind the page for more than 1.5 s (the lab's own opening aside; longest {longestBehindPage:0.00} s)");
        Check(choices == 2, $"Ace answered twice in the deal ({choices})");
        Check(ledger.Warmth == warmthBefore + 1, $"his warmth: +1 for the first reply, 0 for the second ({ledger.Warmth})");
        Check(zero.Replies == "01", $"the replies, as picked: {zero.Replies}");
        // The pad leg is done: the virtual pad goes, and the night goes on as the rest of this lab has always driven it.
        UnplugPad();
        // Playtest 4: his line about Grace fits her day, and the rest of the deal is the deal.
        {
            bool letDown = NightZero.GraceLetDownOn(saves.MemoryForId(Grace), DayClock.Instance != null ? DayClock.Instance.Day : 0);
            string said = graceWalkedOut ? LodgerStory.GraceWalkedOutLine : LodgerStory.GraceLine;
            string notSaid = graceWalkedOut ? LodgerStory.GraceLine : LodgerStory.GraceWalkedOutLine;
            NightLines.Scene deal = lines.FindScene(LodgerStory.DealScene);
            var rest = deal != null ? deal.lines.Where(id => id != LodgerStory.GraceLine).ToList() : new List<string>();
            bool restSaid = rest.All(id => zero.DealLines.Contains(id));
            Check(letDown == graceWalkedOut && zero.DealLines.Contains(said) && !zero.DealLines.Contains(notSaid) && restSaid,
                $"his line about Grace fits her day ({(graceWalkedOut ? "she walked out" : "her camera done well")}): " +
                $"\"{lines.FindLine(said)?.text}\" ({zero.DealPlayed}), and the deal's other {rest.Count} lines were all said " +
                $"(said: {string.Join(", ", zero.DealLines)})");
        }
        yield return Until(() => zero.Now == NightZero.Step.Done, 2f, "the deal is made: Night 0 is over");
        Check(ledger.MetHim && !NightZero.Pending, "Ace has met him (the night's record)");
        Check(!NightWalk.Instance.ClockHeld, "the night's clock runs");
        Check(set.revealCamera == null || !set.revealCamera.activeSelf, "the deal made, the reveal camera is off again");
        // 1 Nov 2026 (his answer a2: straight after the bins talk a zoom "lags or freezes for a moment").
        yield return Until(() => handBackWatched, 3f, "the reveal camera's hand-back to his view was watched");
        Check(view.LastTalk == "the bins talk" && handBackHalfway >= 0f && handBackHalfway <= .32f,
            $"...it hands back at once (the view's hand-back blend, straight out of the talk): the screen half way back to his camera " +
            $"{(handBackHalfway >= 0f ? handBackHalfway.ToString("0.00") + " s" : "NOT within 1.5 s")} after (the brain's old ease-in-out took 0.38 s; " +
            $"the hand-back: \"{view.LastTalk}\")");
        yield return null;
        yield return null;
        yield return null;
        Check(brain != null && !view.HandingBack && brain.DefaultBlend.Style == ownBlend.Style && Mathf.Approximately(brain.DefaultBlend.Time, ownBlend.Time),
            $"...and the brain has its own default blend back ({(brain != null ? brain.DefaultBlend.Style + " " + brain.DefaultBlend.Time.ToString("0.00") + " s" : "no brain")})");
        // 16 Nov 2026 (Night 3, the cones): the cones are in the game (Night 3 1 puts them by the road works), so the parking page
        // comes with the notebook too: four pages. Until then three, the parking page waiting for the cones.
        var pages = LodgerStory.Pages(NightZero.InTheGame).ToList();
        Check(pages.Count == 4 && pages.All(p => saves.Notebook.Knows(p.id) && saves.Notebook.Find(p.id).source == Notebook.Sources.Inherited)
              && saves.Notebook.Knows("lodger.page.parking") && NightZero.InTheGame(LodgerStory.Cones),
            $"his pages are in the notebook ({pages.Count}), in his hand, the parking page with them: the cones are in the game " +
            $"({(NightZero.InTheGame(LodgerStory.Cones) ? "their stack is in the scene" : "NOT in the scene: Night 3 1")})");
        foreach (NotebookFactData p in pages)
            Check(!WordBudget.Over(p.text, WordBudget.Page), $"\"{p.text}\" keeps to the budget ({WordBudget.Report(p.text, WordBudget.Page)})");
        // The night's page (pictures first since 23 Oct 2026; NoteSubjects lays it out, read here without opening it): Barnaby on
        // top, the man at the bins first of the people, his pages behind him. (Since 6 Nov the pad leg opened the real page at the
        // bins, so the Now line's "notes" nudge was checked there, before it went.)
        var onPage = NoteSubjects.Entries(saves.Notebook, ledger, NoteStage.ToTake, LodgerStory.Errand(ledger));
        NoteEntry him = onPage.FirstOrDefault(e => e.key == NoteSubjects.Lodger);
        Check(onPage.Count > 1 && onPage[0].key == NoteSubjects.Barnaby && onPage[0].now && him != null && him.group == NoteGroup.People
              && onPage.FindIndex(e => e.group == NoteGroup.People) == onPage.IndexOf(him)
              && him.facts.Count(f => f.source == Notebook.Sources.Inherited) == pages.Count,
            $"the notebook's page: Barnaby on top, then the man at the bins, first of the people, with his {pages.Count} pages behind him");
        Check(LodgerStory.Errand(ledger) == barnaby.id, "his errand: Grace's gnome");
        // Ace's line, then the night's note: it waits for the notebook note's time (notes queue now), so it is waited for.
        yield return Until(() => NoteShowing().Contains("Grace's step"), 14f, "the note says where the gnome is: Grace's step");
        Check(NoteShowing().Contains("12 West Street") && NoteShowing().Contains("porch light") && !WordBudget.Over(NoteShowing(), WordBudget.Note),
            $"...with her number, her street and her porch light, within the budget (\"{Short(NoteShowing())}\": {WordBudget.Report(NoteShowing(), WordBudget.Note)})");
        yield return NowLine("Barnaby: Grace's step, 12 West Street", "the Now line says where Barnaby is", NoteIcons.Gnome);
        // 6 Nov 2026: the page was opened at the bins (the pad leg; the nudge was seen before that), so the nudge has gone.
        Check(guide != null && NightNotebook.EverOpened && !guide.NowText.Contains(" · "),
            $"...and, the notebook opened at the bins, no \"notes\" nudge after it any more (\"{Short(guide != null ? guide.NowText : "")}\")");
        Check(man.Hidden && set.LidOpen(set.farLid) < .01f, $"his say done, he ducked back into the dumpster and the lid dropped ({man.Describe()})");
        Check(interactor.CurrentPrompt != "Call it a night",
            $"at the dumpster after the deal the back door isn't offered (it's two metres away; the prompt reads \"{interactor.CurrentPrompt}\")");
        yield return Photo("08-after-the-deal");

        // ---------- no garbage from him: near the bins, and far from them ----------
        var near = new List<double>();
        for (int i = 0; i < 3; i++) yield return Measure(near);

        // ---------- the back of the café and the hill streets, as Ace sees them (16 Nov 2026, the ledger's hole 14) ----------
        // Each in its own file (NightZeroCheck.BackOfHouse.cs, NightZeroCheck.HillStreets.cs); each puts Ace and the view back.
        yield return BackOfHouseFrames();
        yield return HillStreetFrames();

        // ---------- the errand: Grace's step ----------
        Vector3 forward = Flat(door.transform.forward).normalized;
        Vector3 stand = gnome.transform.position + forward * .95f;
        yield return Walk(new List<Vector3>
        {
            new Vector3(set.binSpot.position.x, 0f, BackStreet), new Vector3(WestStreet, 0f, BackStreet),
            new Vector3(WestStreet, 0f, stand.z), stand,
        }, new List<float> { .8f, .9f, .6f, .3f }, "along Back Street and down West Street to Grace's step");
        var far = new List<double>();
        for (int i = 0; i < 3; i++) yield return Measure(far);
        double nearMin = near.Min(), farMin = far.Min();
        Check(nearMin - farMin <= 64.0, $"standing near him adds no garbage a frame ({nearMin:0} B near, {farMin:0} B far; lowest of 3 windows of 60 frames)");
        yield return Until(() => interactor.CurrentPrompt == "Take " + barnaby.name, 3f, $"at her step the prompt reads \"Take {barnaby.name}\"");
        Press();
        yield return null;
        yield return null;
        Check(gnome.Taken && ledger.HasTrophy(barnaby.id), "E took him: it's Ace's deed");
        Check(NightCarry.Current != null && NightCarry.Current.HeldId == barnaby.id, "he's in Ace's hand, for the man at the bins");
        Check(shelf.Showing == 0, "and not on Ace's shelf");
        Check(saves.Notebook.Find(barnaby.id + ".taken")?.text == barnaby.notebookTakenFor, "the notebook says who it was for");
        // The Now line says it at once ("Bring Barnaby to the man at the bins"), and since 16 Nov no note says it a second time
        // (the ledger's hole 2: the same words twice on one screen).
        yield return NowLine("Bring Barnaby to the man at the bins", "the Now line says to bring him to the man", NoteIcons.Bins);
        yield return Seconds(1.2f);
        Check(!NoteShowing().Contains("to the man at the bins"), $"...and no note repeats it (the note now: \"{NoteShowing()}\")");
        yield return Seconds(.6f);
        yield return Photo("09-barnaby-in-hand");
        // 26 Oct 2026 (Icons 2): the real page, opened now (after the nudge was seen above): tonight's entry wears the Now
        // line's chip, the bins, so the page and the line match by picture; then closed again.
        yield return PageMatches(NoteIcons.Bins, "09b-notebook-barnaby-in-hand");

        // ...and in first person, as Mansoor held him (6 Oct 2026: "when picking it up in first person, you can see inside the
        // head"): low on the right of the view, looking back at Ace, his hat the right way out (Barnaby.fbx rebuilt).
        view.SetFirstPerson(true);
        yield return Until(() => view.FirstPersonSelected && view.WalkingFirstPerson, 2f, "V: first person, Barnaby in hand");
        yield return Seconds(1.2f);
        Camera eye = Camera.main;
        GameObject heldNow = NightCarry.Current != null ? NightCarry.Current.Held : null;
        bool inView = false;
        if (heldNow != null && eye != null)
        {
            Bounds seen = default;
            bool any = false;
            foreach (Renderer r in heldNow.GetComponentsInChildren<Renderer>())
            {
                if (!r.enabled) continue;
                if (any) seen.Encapsulate(r.bounds);
                else { seen = r.bounds; any = true; }
            }
            Vector3 at = any ? eye.WorldToViewportPoint(seen.center) : Vector3.zero;
            inView = any && at.z > 0f && at.x > .5f && at.x < 1f && at.y > 0f && at.y < .5f;
            Note($"in first person Barnaby sits at {at.x:0.00}, {at.y:0.00} of the view, {at.z:0.00} m ahead");
        }
        Check(inView, "in first person he's in view, low on the right");
        yield return Photo("09b-barnaby-in-hand-first-person");
        view.SetFirstPerson(false);
        yield return Until(() => !view.FirstPersonSelected && eye != null
                                 && Vector3.Distance(eye.transform.position, movement.transform.position) > 5f, 3f,
            "V again: back to the view from above");

        // ---------- back to the bins ----------
        int passing = man.Passing;
        yield return Walk(new List<Vector3>
        {
            new Vector3(WestStreet, 0f, stand.z), new Vector3(WestStreet, 0f, BackStreet), new Vector3(set.giveSpot.position.x, 0f, BackStreet),
            set.giveSpot.position,
        }, new List<float> { .6f, .9f, .6f, .25f }, "back up West Street and along Back Street to his half of the dumpster");
        string give = "Give him " + barnaby.name;
        yield return Until(() => interactor.CurrentPrompt == give, 3f, $"at his half the prompt reads \"{give}\"");
        Check(man.Up && man.PoppedFor > 0f, $"he popped up as Ace came back with Barnaby, {man.PoppedFor:0.0} m from his half");
        Note($"he said {man.Passing - passing} line(s) in passing on the way back ({man.FromTheBin} from inside the bin tonight)");
        yield return Photo("10-give-him-barnaby");

        // ---------- the return ----------
        int warmth = ledger.Warmth;
        Press();
        yield return Until(() => Barks.ScenePlaying && man.Returning, 2f, "E: the return began");
        bool turned = false, gotNerve = false, gotPage = false, answered = false, cornerFirst = false;
        float returnStart = Time.realtimeSinceStartup;
        while (Barks.ScenePlaying && Time.realtimeSinceStartup - returnStart < 60f)
        {
            if (!cornerFirst && set.cornerGnome.activeSelf)
            {
                cornerFirst = true;
                Check(NightCarry.Current == null || !NightCarry.Current.Holding, "he took it: Ace's hand is empty");
                Check(ledger.HasGiven(barnaby.id) && !ledger.OnShelf(barnaby.id), "it's in his corner, not on Ace's shelf");
                Check(Mathf.Abs(Mathf.DeltaAngle(set.cornerGnome.transform.localEulerAngles.y, -set.gnomeTurn)) < 2f, "set down facing the wall, as it came");
            }
            if (Barks.Choosing)
            {
                yield return Until(() => Barks.ChipsUp, 3f, "the return's reply: the chips come up");
                yield return Seconds(.3f);
                ChipsClear("the return's reply");
                yield return Photo("11-the-return-reply");
                yield return Answer(0);
                answered = true;
                continue;
            }
            gotNerve |= ledger.Knows(LodgerStory.Nerve);
            gotPage |= saves.Notebook.Knows("lodger.page.grace.thursdays");
            yield return Seconds(1f);   // long enough for the gnome to turn
            turned |= set.cornerGnome.activeSelf && Quaternion.Angle(set.cornerGnome.transform.localRotation, Quaternion.identity) < 2f;
            if (!Barks.Choosing) Barks.Advance();
        }
        yield return Until(() => !man.Returning, 3f, "the return ended");
        Check(answered && ledger.Warmth == warmth + 1, $"Ace answered once, warmly (+1: his warmth {ledger.Warmth})");
        Check(turned, "he turned the gnome to face the street");
        Check(ledger.Knows(LodgerStory.Nerve), "he taught Ace Nerve");
        Check(saves.Notebook.Knows("lodger.page.grace.thursdays"), "and gave Ace a page (\"Grace. Thursdays. Find out.\")");
        Note(gotNerve && gotPage ? "Nerve and the page came on their lines" : "Nerve or the page came only at the end (the return's lines missed them)");
        yield return Seconds(.5f);
        yield return Photo("12-his-corner");
        yield return Until(() => man.Hidden, 4f, "a moment after the return he's back in the bin, the lid shut");
        yield return NowLine("Call it a night at a café door", "the errand done, the Now line says to call it a night", NoteIcons.Door);

        // ---------- calling it a night at the back door ----------
        yield return Walk(new List<Vector3> { new Vector3(6.25f, 0f, 20.2f), set.outsideDoor.position }, new List<float> { .35f, .3f },
            "to the back door");
        yield return Until(() => interactor.CurrentPrompt == "Call it a night", 3f, "at the back door the prompt reads \"Call it a night\"");
        yield return Photo("13-call-it-a-night");
        Press();
        yield return Until(() => NightCycle.Instance.Now == NightCycle.Phase.Day && DayClock.Instance.Day == 2 && !DayClock.Instance.DayOver, 15f,
            "E called it a night: Day 2 opened");
        if (!lastWait) yield break;
        Check(ledger.Nights == 1 && ledger.MetHim && ledger.Warmth == 2 && ledger.Knows(LodgerStory.Nerve) && ledger.HasGiven(barnaby.id),
            $"the night's record: met, warmth {ledger.Warmth} (2), Nerve, the gnome given");
        Check(shelf.Showing == 0, "Barnaby isn't on Ace's shelf by day (he's in the man's corner)");
        Check(set.cornerGnome == null || !set.cornerGnome.activeSelf, "and the corner is put away by day");
        SaveData disk = null;
        try { disk = SaveCheckpointStorage.Read(Path.Combine(Application.persistentDataPath, CafeLab.SaveFileName)); }
        catch (Exception e) { Note("could not read the lab save: " + e.Message); }
        Check(disk != null && disk.day == 2 && disk.night.metHim && disk.night.warmth == 2 && disk.night.lessons.Contains(LodgerStory.Nerve)
              && disk.night.given.Contains(barnaby.id) && disk.notebook.Any(f => f.id == "lodger.page.grace" && f.source == Notebook.Sources.Inherited),
            "Day 2's save has all of it (met, warmth, Nerve, his corner, his pages)");
        yield return Seconds(2.2f);
        yield return Photo("14-day-2-morning");

        // ---------- Grace, and Nerve ----------
        CustomerBrain grace = null;
        yield return Until(() => (grace = FindGrace()) != null, 60f, "Grace comes to the café on Day 2");
        if (!lastWait) yield break;
        yield return Until(() => grace == null || grace.CanHearIntake, 150f, "she reaches the counter");
        if (!lastWait || grace == null) yield break;
        conversation.Begin(grace);
        yield return null;
        MorningFace face = conversation.Face;
        Check(face != null && face.Now == MorningFace.Step.Complaint, "the morning scene opens her visit");
        if (face == null) yield break;
        yield return Until(() => face.Now == MorningFace.Step.Meter, 15f, "the straight-face meter appears");
        if (!lastWait) yield break;
        StraightFaceMeter meter = face.Meter;
        float green = LodgerStory.Green(barnaby.green, true);
        Check(face.Nerve && Mathf.Abs(meter.Green - green) < .001f, $"with Nerve the green is wider ({meter.Green:0.000}, not {barnaby.green:0.000})");
        yield return Seconds(.35f);
        yield return Photo("15-the-meter-with-nerve");
        float giveUp = Time.realtimeSinceStartup + meter.Patience + 2f;
        while (!meter.Stopped && Time.realtimeSinceStartup < giveUp)
        {
            if (Mathf.Abs(meter.Needle - meter.GreenCentre) < meter.Green * .25f) meter.Stop();
            yield return null;
        }
        yield return Until(() => face.Now == MorningFace.Step.Result || face.Now == MorningFace.Step.Done, 4f, "the needle stopped");
        Check(meter.Held, "Ace kept a straight face");
        yield return Photo("16-straight-face");
        report.AppendLine();
        report.AppendLine("The night's ledger now: " + JsonUtility.ToJson(ledger.Snapshot()));
    }

    // The replies' chips sit beside the line they answer, clear of his head and Ace's (from the street's camera the two
    // stand one behind the other).
    void ChipsClear(string what)
    {
        Camera cam = Camera.main;
        Rect chips = Barks.ChipsOnScreen;
        Lodger man = Lodger.Instance;
        if (cam == null || man == null || chips.width <= 0f) { Check(false, $"{what}: the chips are on screen"); return; }
        Vector3 his = cam.WorldToScreenPoint(Barks.HeadPointOf(man.Speaker));
        Vector3 aces = cam.WorldToScreenPoint(Barks.HeadPointOf(movement.transform));
        bool clear = !chips.Contains(new Vector2(his.x, his.y)) && !chips.Contains(new Vector2(aces.x, aces.y))
                     && chips.xMin >= 0f && chips.yMin >= 0f && chips.xMax <= Screen.width && chips.yMax <= Screen.height;
        Check(clear, $"{what}: the chips sit clear of his head and Ace's, on screen (chips {chips.xMin:0}-{chips.xMax:0} x {chips.yMin:0}-{chips.yMax:0}; " +
                     $"his head {his.x:0},{his.y:0}; Ace's {aces.x:0},{aces.y:0})");
    }

    // ---------- the night's first view and the talk's hand-back (his playtest, 1 Nov 2026) ----------

    // N065: Ace from the view now. On screen (his box inside the frame, 4% clear of each edge); a readable size (the box at least
    // Readable Px tall at 1080p); nothing in the way (lines of sight from the camera to seven points on him, ankles to head and
    // both shoulders, clear of every collider but his own: at least six); and seen in pixels: a frame with him drawn against the
    // next with him set aside (CafeViewMode.AceSetAside: nothing of him drawn), the share of his box's lower part (clear of the
    // head, where a badge could sit) that changes. One check, a note with the numbers, and a photo.
    IEnumerator AceInView(string when, string photo)
    {
        Camera cam = Camera.main;
        if (cam == null || view == null) { Check(false, $"{when}: a camera to look from"); yield break; }
        Vector3 feet = view.AceFeet;
        Vector3 right = Flat(cam.transform.right).normalized, ahead = Flat(cam.transform.forward).normalized;
        if (right.sqrMagnitude < .01f) right = Vector3.right;
        if (ahead.sqrMagnitude < .01f) ahead = Vector3.forward;
        // His box: 0.6 m across and deep, 1.75 m tall, on his feet.
        float xMin = float.MaxValue, xMax = float.MinValue, yMin = float.MaxValue, yMax = float.MinValue;
        bool behind = false;
        foreach (float rise in new[] { 0f, 1.75f })
            foreach (float side in new[] { -.3f, .3f })
                foreach (float depth in new[] { -.3f, .3f })
                {
                    Vector3 s = cam.WorldToScreenPoint(feet + Vector3.up * rise + right * side + ahead * depth);
                    if (s.z <= 0f) behind = true;
                    xMin = Mathf.Min(xMin, s.x); xMax = Mathf.Max(xMax, s.x);
                    yMin = Mathf.Min(yMin, s.y); yMax = Mathf.Max(yMax, s.y);
                }
        float w = Screen.width, h = Screen.height;
        bool onScreen = !behind && xMin >= w * .04f && xMax <= w * .96f && yMin >= h * .04f && yMax <= h * .96f;
        float tall = (yMax - yMin) * 1080f / Mathf.Max(1f, h);
        // Lines of sight.
        var points = new List<Vector3>
        {
            feet + Vector3.up * .35f, feet + Vector3.up * .8f, feet + Vector3.up * 1.2f, feet + Vector3.up * 1.55f, feet + Vector3.up * 1.7f,
            feet + Vector3.up * 1.4f + right * .22f, feet + Vector3.up * 1.4f - right * .22f,
        };
        int clear = 0;
        string blockedBy = "";
        foreach (Vector3 p in points)
        {
            Vector3 from = cam.transform.position;
            bool hit = Physics.Linecast(from, p, out RaycastHit stop, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            bool his = hit && (stop.collider.transform.IsChildOf(movement.transform) || Vector3.Distance(stop.point, p) < .6f);
            if (!hit || his) clear++;
            else if (blockedBy.Length == 0) blockedBy = stop.collider.name;
        }
        // Pixels: with him, then without.
        yield return new WaitForEndOfFrame();
        Texture2D drawn = ScreenCapture.CaptureScreenshotAsTexture();
        view.AceSetAside = true;
        yield return null;
        yield return new WaitForEndOfFrame();
        Texture2D aside = ScreenCapture.CaptureScreenshotAsTexture();
        view.AceSetAside = false;
        float seen = ChangedShare(drawn, aside, xMin, xMax, yMin, yMin + (yMax - yMin) * .7f);
        Destroy(drawn);
        Destroy(aside);
        Vector3 a = view.OverheadAngle;
        Check(onScreen && tall >= ReadablePx && clear >= points.Count - 1 && seen >= SeenShare,
            $"{when}: Ace in plain view: {(onScreen ? "on screen" : behind ? "BEHIND THE CAMERA" : "OFF SCREEN")} ({xMin / w:0.00}-{xMax / w:0.00} across, " +
            $"{yMin / h:0.00}-{yMax / h:0.00} up), {tall:0} px tall at 1080p (at least {ReadablePx:0}), {clear} of {points.Count} lines of sight clear" +
            $"{(blockedBy.Length > 0 ? $" (blocked by {blockedBy})" : "")}, {seen:P0} of his box's lower part drawn in pixels (at least {SeenShare:P0}); " +
            $"the view: turn {a.x:0}°, tilt {a.y:0}°, {a.z:0.0} m");
        yield return Photo(photo);
    }

    // The share of the region's pixels that differ between two frames (any channel by 6 of 255 or more). Screen pixels, from the
    // bottom left, as ScreenCapture's textures are.
    static float ChangedShare(Texture2D a, Texture2D b, float x0, float x1, float y0, float y1)
    {
        if (a == null || b == null || a.width != b.width || a.height != b.height) return 0f;
        int ix0 = Mathf.Clamp(Mathf.FloorToInt(x0), 0, a.width - 1), ix1 = Mathf.Clamp(Mathf.CeilToInt(x1), 0, a.width - 1);
        int iy0 = Mathf.Clamp(Mathf.FloorToInt(y0), 0, a.height - 1), iy1 = Mathf.Clamp(Mathf.CeilToInt(y1), 0, a.height - 1);
        if (ix1 <= ix0 || iy1 <= iy0) return 0f;
        Color32[] pa = a.GetPixels32(), pb = b.GetPixels32();
        int changed = 0, total = 0;
        for (int y = iy0; y <= iy1; y++)
            for (int x = ix0; x <= ix1; x++)
            {
                int i = y * a.width + x;
                total++;
                if (Mathf.Abs(pa[i].r - pb[i].r) >= 6 || Mathf.Abs(pa[i].g - pb[i].g) >= 6 || Mathf.Abs(pa[i].b - pb[i].b) >= 6) changed++;
            }
        return total > 0 ? changed / (float)total : 0f;
    }

    // N065, in first person: he faces the door (within 5° of the way the spot faces), and the door is ahead, near the middle of the
    // view (the doorway, in the wall between the spots inside and outside it, 0.2 m below his eyes: well inside a door's height;
    // within the middle half across and the middle three fifths up). A check and a photo.
    IEnumerator FacesTheDoor(string when, string photo)
    {
        Camera cam = Camera.main;
        if (cam == null) { Check(false, $"{when}: a camera to look from"); yield break; }
        float off = Vector3.Angle(Flat(cam.transform.forward), Flat(set.insideDoor.forward));
        Vector3 door = Vector3.Lerp(set.insideDoor.position, set.outsideDoor.position, .4f);
        door.y = cam.transform.position.y - .2f;
        Vector3 at = cam.WorldToViewportPoint(door);
        bool ahead = at.z > 0f && at.x > .25f && at.x < .75f && at.y > .2f && at.y < .8f;
        Check(view.FirstPersonSelected && off <= 5f && ahead,
            $"{when}: he faces the door ({off:0}° off its way), the door ahead at {at.x:0.00}, {at.y:0.00} of the view, {at.z:0.0} m away");
        yield return Photo(photo);
    }

    // His answer a2: from the frame the deal's reveal camera goes off (the hand-back), how long until the screen is half way from
    // its last shot to his camera. Each frame's camera is the brain's from the frame before, so that frame's time is counted.
    IEnumerator WatchTheHandBack()
    {
        Camera cam = Camera.main;
        if (cam == null || set == null || set.revealCamera == null || view == null || view.isometricCamera == null) { handBackWatched = true; yield break; }
        Vector3 shot = cam.transform.position;
        float gaveUp = Time.realtimeSinceStartup + 120f;
        while (set.revealCamera.activeSelf && Time.realtimeSinceStartup < gaveUp)
        {
            shot = cam.transform.position;
            yield return null;
        }
        float from = view.LastTalk == "the bins talk" ? view.LastTalkEndedAt : Time.unscaledTime;
        while (Time.unscaledTime - from < 1.5f)
        {
            Vector3 to = view.isometricCamera.transform.position;
            float whole = Vector3.Distance(shot, to);
            float share = whole > .05f ? Mathf.Clamp01(1f - Vector3.Distance(cam.transform.position, to) / whole) : 1f;
            if (share >= .5f)
            {
                handBackHalfway = Mathf.Max(0f, Time.unscaledTime - Time.unscaledDeltaTime - from);
                break;
            }
            yield return null;
        }
        handBackWatched = true;
    }

    // ---------- driving Ace ----------

    // E, as the interactor's own input message.
    void Press() => movement.SendMessage("OnInteract", SendMessageOptions.DontRequireReceiver);

    // Reply 0 or 1 the day's way (playtest 7): down moves the highlight (S when the Game view has the keyboard, else the
    // check's own move), E says it; failing that, directly.
    IEnumerator Answer(int reply)
    {
        bool keys = Application.isFocused && Keyboard.current != null;
        Check(Barks.Highlighted == 0, $"the chips come up with the first reply highlighted ({Barks.Highlighted + 1})");
        for (int i = 0; i < reply; i++)
        {
            if (keys) yield return PressKey(Key.S);
            else Barks.MoveHighlight(1);
            yield return null;
        }
        if (reply > 0) Check(Barks.Highlighted == reply, $"down moved the highlight to reply {reply + 1} ({Barks.Highlighted + 1})");
        if (keys)
        {
            yield return PressKey(Key.E);
            yield return Seconds(.3f);
            if (!Barks.Choosing) { Note($"said reply {reply + 1} with E on the highlighted chip"); yield break; }
        }
        if (Barks.PickHighlighted()) Note($"said reply {reply + 1} as E does on the highlighted chip (the Game view didn't have the keyboard)");
        else
        {
            Barks.Choose(reply);
            Note($"picked reply {reply + 1} directly (the chips were too new to pick)");
        }
        yield return Seconds(.3f);
    }

    // ---------- 6 Nov 2026 (3.1): the pad leg ----------

    // A virtual pad, plugged in for the bins and the deal (nothing to hold, nothing saved), and pressed the way a thumb does it.
    void PlugInPad()
    {
        if (labPad == null || !labPad.added) labPad = InputSystem.AddDevice<Gamepad>("Night 0 check pad");
    }

    void UnplugPad()
    {
        PadInput.KindForChecks = null;
        if (labPad != null && labPad.added) InputSystem.RemoveDevice(labPad);
        labPad = null;
    }

    IEnumerator PadPress(GamepadButton button)
    {
        if (labPad == null || !labPad.added) { Check(false, $"the virtual pad is plugged in to press {button}"); yield break; }
        InputSystem.QueueStateEvent(labPad, new GamepadState().WithButton(button));
        yield return Frames(3);
        InputSystem.QueueStateEvent(labPad, new GamepadState());
        yield return Frames(3);
    }

    static IEnumerator Frames(int count)
    {
        int target = Time.frameCount + count;
        while (Time.frameCount < target) yield return null;
    }

    // The watchdog, every frame while the deal plays: his scene holding Ace while the barks are hidden (behind the page) adds up; the
    // lab's own deliberate opening (pageOnPurpose) is set aside. The longest stretch is checked after the deal.
    IEnumerator WatchTheHeldScene()
    {
        watching = true;
        heldBehindPage = longestBehindPage = 0f;
        while (watching)
        {
            bool behind = Barks.ScenePlaying && PlayerMovement.Held && Barks.Hidden && !pageOnPurpose;
            heldBehindPage = behind ? heldBehindPage + Time.unscaledDeltaTime : 0f;
            longestBehindPage = Mathf.Max(longestBehindPage, heldBehindPage);
            yield return null;
        }
    }

    // A reply on the pad alone: D-pad down moves the highlight to it, ✕ says it (once the chips are older than Barks.PickGuard).
    IEnumerator AnswerOnPad(int reply, int n)
    {
        Check(Barks.Highlighted == 0, $"reply {n}: the chips come up with the first reply highlighted ({Barks.Highlighted + 1})");
        yield return Seconds(Barks.PickGuard + .05f);
        for (int i = 0; i < reply; i++) yield return PadPress(GamepadButton.DpadDown);
        if (reply > 0) Check(Barks.Highlighted == reply, $"reply {n}: D-pad down moved the highlight to reply {reply + 1} ({Barks.Highlighted + 1})");
        string said = Barks.ReplyText(reply);
        yield return PadPress(GamepadButton.South);
        yield return Seconds(.3f);
        Check(!Barks.Choosing, $"reply {n}: ✕ said \"{Short(said)}\" (the pad alone)");
    }

    // N5 (6 Nov 2026): the page opens on tonight's task, big, before the entries: the Now line's words for the stage (its nudge
    // aside), with its chip first when the icon sheet is there.
    void CheckTask(NightNotebook page, string when)
    {
        string now = NightCycle.NowLine.Split(new[] { " · " }, StringSplitOptions.None)[0];
        string chip = NightCycle.NowIcon;
        TMP_Text task = page.Task;
        bool above = false;
        if (task != null && page.Visible.Count > 0)
        {
            var mine = new Vector3[4];
            var row = new Vector3[4];
            task.rectTransform.GetWorldCorners(mine);
            page.Visible[0].row.GetWorldCorners(row);
            above = mine[0].y >= row[1].y - 1f;   // the task's bottom edge over the first entry's top
        }
        Check(page.TaskShowing && now.Length > 0 && page.TaskWords == now && task != null && task.fontSize >= NightNotebook.TaskSize - .01f
              && (!PadInput.IconsAvailable || page.TaskChip == chip) && above,
            $"N5, {when}: the page opens on tonight's task, big ({(task != null ? task.fontSize : 0f):0} px), first: \"{page.TaskWords}\" " +
            $"(the Now line: \"{now}\"), its chip {(page.TaskChip.Length > 0 ? page.TaskChip : "none")} (the line's: {(chip.Length > 0 ? chip : "none")}), " +
            $"{(above ? "above the entries" : "NOT above the entries")}");
    }

    // 3.2 (6 Nov 2026, M46: "we added a L logo for sneak, and it should be L3"): with a pad in hand the night strip's Sneak hint is the
    // stick's press as that pad's family names it (press_l3_ps on a PlayStation pad, press_ls_xb on an Xbox pad, press_ls_sw on a
    // Nintendo pad; its word until the sheet has the glyphs), never the old one-for-all ls_press. Each family through PadInput's
    // KindForChecks; then the strip as drawn now, with the virtual pad (an Xbox-family pad) in hand.
    void CheckSneakGlyph()
    {
        var families = new (PadInput.Family family, string icon, string word)[]
        {
            (PadInput.Family.PlayStation, "press_l3_ps", "L3"), (PadInput.Family.Xbox, "press_ls_xb", "LS"), (PadInput.Family.Nintendo, "press_ls_sw", "LS"),
        };
        var seen = new List<string>();
        bool all = true;
        foreach (var f in families)
        {
            PadInput.KindForChecks = f.family;
            string sneak = ControlHints.Sneak;
            bool drawn = PadInput.Icon(f.icon, "").Length > 0;
            bool ok = ControlHints.SneakIconName == f.icon && sneak == (drawn ? PadInput.Icon(f.icon, f.word) : f.word) && !sneak.Contains("ls_press");
            all &= ok;
            seen.Add($"{f.family} {(drawn ? f.icon : "\"" + sneak + "\" (not on the sheet yet: its word)")}{(ok ? "" : " WRONG")}");
        }
        PadInput.KindForChecks = null;
        Check(all, "3.2: the Sneak hint names the stick's press as each pad family does: " + string.Join(", ", seen));
        TMP_Text strip = Field<TMP_Text>(FindAnyObjectByType<ShopUI>(), "viewHintText");
        string text = strip != null ? strip.text ?? "" : "";
        Check(strip != null && text.Contains("Sneak") && text.Contains(ControlHints.Sneak) && !text.Contains("ls_press"),
            $"3.2: the night strip, the pad in hand, shows its own stick press for Sneak (\"{Short(text)}\")");
    }

    // A key pressed and let go the way a player does it (the Game view has the keyboard).
    static IEnumerator PressKey(Key key)
    {
        InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState(key));
        yield return null;
        yield return null;
        InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState());
        yield return null;
    }

    // 26 Oct 2026 (Icons 2): the night's real notebook page (NightWalk's), opened: tonight's entry wears the chip the Now line
    // wears right now (NightCycle.NowIcon), first in its line; a photo; closed again. Words only without the icon sheet.
    IEnumerator PageMatches(string icon, string photo)
    {
        NightNotebook page = NightWalk.Instance != null ? NightWalk.Instance.NotebookPage : null;
        if (page == null) { Check(false, "the night has its notebook page (NightWalk.NotebookPage)"); yield break; }
        page.Show(true);
        yield return null;
        yield return null;
        NightNotebook.Shown top = page.Visible.Count > 0 ? page.Visible[0] : null;
        if (PadInput.IconsAvailable)
            Check(page.Open && top != null && top.entry.now && top.chip == icon && page.TonightChip == NightCycle.NowIcon && NightCycle.NowIcon == icon
                  && top.line.text.StartsWith(NoteIcons.Tag(icon) + " ", StringComparison.Ordinal),
                $"the notebook page, opened: tonight's entry ({top?.entry.key}) wears the Now line's chip, {icon} (the page: \"{page.TonightChip}\", the line: \"{NightCycle.NowIcon}\")");
        else
            Check(page.Open && top != null && top.entry.now && top.chip == "", "the notebook page, opened: no icon sheet, so tonight's entry is words alone");
        CheckTask(page, "with Barnaby in hand");   // 6 Nov 2026 (N5): "Bring Barnaby to the man at the bins", first and big
        yield return Photo(photo);
        page.Show(false);
        yield return null;
        Check(!page.Open, "...and closed again");
    }

    // The Now line (DayOneGuideUI, top left) says this, within its budget, at the line's size.
    IEnumerator NowLine(string words, string what, string icon = null)   // 26 Oct 2026 (Icons on notes): icon, the chip expected
    {
        if (guide == null) { Check(false, what + " (no guide in the scene)"); yield break; }
        yield return Until(() => guide.CardShowing && guide.NightLine && guide.NowText.StartsWith(words, StringComparison.Ordinal), 4f, $"{what}: \"{words}\"");
        if (!lastWait) { Note($"the Now line reads \"{Short(guide.NowText)}\""); yield break; }
        Check(!WordBudget.Over(guide.NowText, WordBudget.NowLine) && Mathf.Abs(guide.LineSize - DayOneGuideUI.CompactSize) < .01f,
            $"...within the Now line's budget, at {guide.LineSize:0} px ({WordBudget.Report(guide.NowText, WordBudget.NowLine)})");
        // 26 Oct 2026 (Icons on notes): the state's chip before the words (NoteIcons), and the words measured without it.
        if (icon != null && PadInput.IconsAvailable)
            Check(guide.NowChip == icon && NightCycle.NowIcon == icon && guide.CardText.StartsWith(NoteIcons.Tag(icon), StringComparison.Ordinal)
                  && NoteIcons.Tag(icon).Length > 0 && !NoteIcons.HasIcon(guide.NowText.Split(new[] { " · " }, StringSplitOptions.None)[0]),
                $"...with its chip first: {icon} (drawn: \"{guide.NowChip}\"; the night's: \"{NightCycle.NowIcon}\")");
    }

    IEnumerator Walk(List<Vector3> points, List<float> radii, string what)
    {
        int stuck = 0;
        for (int i = 0; i < points.Count; i++)
        {
            Vector3 target = points[i];
            float radius = radii[i];
            float deadline = Time.realtimeSinceStartup + 30f;
            float checkAt = Time.realtimeSinceStartup + 1.5f;
            Vector3 checkFrom = movement.transform.position;
            bool gotStuck = false;
            while (true)
            {
                Vector3 p = movement.transform.position;
                Vector2 to = new Vector2(target.x - p.x, target.z - p.z);
                if (to.magnitude <= radius) break;
                if (Time.realtimeSinceStartup > deadline) { gotStuck = true; break; }
                Vector3 direction = new Vector3(to.x, 0f, to.y).normalized;
                Vector3 local = Quaternion.Euler(0f, -view.MovementYaw, 0f) * direction;
                movement.ScriptedInput = new Vector2(local.x, local.z);
                if (Time.realtimeSinceStartup >= checkAt)
                {
                    if (Vector3.Distance(checkFrom, p) < .25f) { gotStuck = true; break; }
                    checkAt = Time.realtimeSinceStartup + 1.5f;
                    checkFrom = p;
                }
                yield return null;
            }
            movement.ScriptedInput = Vector2.zero;
            if (gotStuck)
            {
                stuck++;
                Note($"STUCK at {Where(movement.transform.position)} on the way to {Where(target)}; moved Ace on there");
                MoveAce(target);
                yield return null;
            }
        }
        movement.ScriptedInput = null;
        Check(stuck == 0, $"Ace walked {what}" + (stuck == 0 ? "" : $" (stuck {stuck} time(s))"));
    }

    void MoveAce(Vector3 at)
    {
        var controller = movement.GetComponent<CharacterController>();
        bool was = controller != null && controller.enabled;
        if (controller != null) controller.enabled = false;
        movement.transform.position = new Vector3(at.x, movement.transform.position.y + .05f, at.z);
        if (controller != null) controller.enabled = was;
    }

    // A lid's opening, in degrees from shut.
    static float Angle(Transform hinge) => hinge != null ? Quaternion.Angle(hinge.localRotation, Quaternion.identity) : 0f;

    // ---------- a frame from a spot, in first person (16 Nov 2026, the ledger's hole 14) ----------

    // Ace stood at a spot in first person, looking at a point: the game's own walking camera, as the scout takes it.
    IEnumerator StandAndLook(Vector3 feet, Vector3 lookAt)
    {
        MoveAce(feet);
        if (!view.FirstPersonSelected)
        {
            view.SetFirstPerson(true);
            float until = Time.realtimeSinceStartup + 2f;
            while (!(view.FirstPersonSelected && view.WalkingFirstPerson) && Time.realtimeSinceStartup < until) yield return null;
            yield return Seconds(1.2f);   // the blend into first person
        }
        for (int pass = 0; pass < 2; pass++)
        {
            Camera eye = Camera.main;
            Vector3 from = eye != null ? eye.transform.position : movement.transform.position + Vector3.up * .65f;
            Vector3 d = lookAt - from;
            view.LookTo(Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, -Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg);
            yield return Seconds(pass == 0 ? .6f : .1f);   // the capsule settles, then the look is set again from where the eye came to rest
        }
    }

    // The view from above again, Ace where he was before the frames.
    IEnumerator BackToTheRoof(Vector3 feet)
    {
        view.SetFirstPerson(false);
        MoveAce(feet);
        Camera eye = Camera.main;
        yield return Until(() => !view.FirstPersonSelected && eye != null
                                 && Vector3.Distance(eye.transform.position, movement.transform.position) > 5f, 3f,
            "the frames taken, the view is from above again and Ace is back where he stood");
    }

    /// <summary>Seen from the camera now: its middle is on the screen and nothing solid stands between (its own collider aside).</summary>
    static bool Seen(Camera eye, Renderer piece, out Vector2 at)
    {
        at = default;
        if (eye == null || piece == null || !piece.enabled || !piece.gameObject.activeInHierarchy) return false;
        Vector3 middle = piece.bounds.center;
        Vector3 p = eye.WorldToViewportPoint(middle);
        at = new Vector2(p.x, p.y);
        if (p.z <= 0f || p.x < .01f || p.x > .99f || p.y < .01f || p.y > .99f) return false;
        if (!Physics.Linecast(eye.transform.position, middle, out RaycastHit hit, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) return true;
        Transform t = hit.collider.transform;
        return t == piece.transform || t.IsChildOf(piece.transform) || piece.transform.IsChildOf(t)
               || Vector3.Distance(hit.point, middle) < .35f;
    }

    // ---------- what's on screen ----------

    Button RecapButton() => Field<Button>(FindAnyObjectByType<RecapUI>(), "nextDayButton");
    bool RecapShowing() { GameObject panel = Field<GameObject>(FindAnyObjectByType<RecapUI>(), "panel"); return panel != null && panel.activeInHierarchy; }

    string NoteShowing()
    {
        NightCycle cycle = NightCycle.Instance;
        TMP_Text note = Field<TMP_Text>(cycle, "note");
        RectTransform box = Field<RectTransform>(cycle, "noteBox");
        return note != null && box != null && box.gameObject.activeInHierarchy ? note.text ?? "" : "";
    }

    static CustomerBrain FindGrace()
    {
        foreach (CustomerBrain brain in FindObjectsByType<CustomerBrain>(FindObjectsInactive.Exclude))
            if (brain != null && brain.Identity != null && brain.Identity.Profile != null && brain.Identity.Profile.PersistentId == Grace)
                return brain;
        return null;
    }

    static T Field<T>(object owner, string name) where T : class
    {
        if (owner == null) return null;
        for (Type type = owner.GetType(); type != null; type = type.BaseType)
        {
            FieldInfo field = type.GetField(name, Any);
            if (field != null) return field.GetValue(owner) as T;
        }
        return null;
    }

    // ---------- waiting, measuring, photos and the report ----------

    IEnumerator Until(Func<bool> condition, float seconds, string what)
    {
        float until = Time.realtimeSinceStartup + seconds;
        while (!Safe(condition) && Time.realtimeSinceStartup < until) yield return null;
        lastWait = Safe(condition);
        Check(lastWait, what + (lastWait ? "" : $" (gave up after {seconds:0} s)"));
    }

    static bool Safe(Func<bool> condition)
    {
        try { return condition(); }
        catch (Exception) { return false; }
    }

    static IEnumerator Seconds(float seconds)
    {
        float until = Time.realtimeSinceStartup + seconds;
        while (Time.realtimeSinceStartup < until) yield return null;
    }

    // The garbage made a frame, over 60 frames (as the bark check measures it).
    static IEnumerator Measure(List<double> into)
    {
        using var recorder = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocated In Frame", 64);
        yield return null;
        yield return null;
        long sum = 0;
        int frames = 0;
        for (int i = 0; i < 60; i++)
        {
            yield return null;
            if (recorder.Valid) { sum += recorder.LastValue; frames++; }
        }
        into.Add(frames > 0 ? sum / (double)frames : 0d);
    }

    // 16 Nov 2026 (Round 2, the night's look; the ledger's hole 4): the roof photos whose dark is measured: median 25 or less and
    // 40% or more in deep dark (below 25), on the frame with the HUD's boxes masked out (the street's own pixels, as the sweep
    // measures: the HUD's panels sit over dark street and lift a whole frame's median by up to two levels). Checks since the look
    // was chosen that day (CafeDaylight.NightLook: the moon x0.28, the ambient x0.4).
    static readonly string[] DarkPhotos = { "02-night-0-at-the-back-door", "03-out-on-back-street", "09-barnaby-in-hand", "12-his-corner" };
    const float DarkMedian = 25f, DarkDeep = 40f;

    IEnumerator Photo(string name)
    {
        yield return new WaitForEndOfFrame();
        Texture2D shot = ScreenCapture.CaptureScreenshotAsTexture();
        if (Array.IndexOf(DarkPhotos, name) >= 0) StreetIsDark(shot, name);
        ReviewScreen.Scan(shot, folder, name);   // Review 2: the words in this photo, measured (reads the shot only; never throws)
        photos++;
        File.WriteAllBytes(Path.Combine(folder, name + ".jpg"), shot.EncodeToJPG(88));
        Destroy(shot);
    }

    // The street's dark in a roof photo: the street's own pixels (the HUD's boxes masked, as the sweep); the whole frame, as the
    // audit read the JPGs, is told beside it.
    void StreetIsDark(Texture2D shot, string name)
    {
        Color32[] px = shot.GetPixels32();
        NightLookMeasure.Stats photo = NightLookMeasure.Measure(px, shot.width, shot.height, null, null);
        NightLookMeasure.Stats street = NightLookMeasure.Measure(px, shot.width, shot.height, NightLookMeasure.HudMask(shot.width, shot.height), null);
        Check(street.median <= DarkMedian && street.deep >= DarkDeep,
            $"the street at night is dark in {name}: median {street.median:0.0} ({DarkMedian:0} or less), {street.deep:0}% deep dark ({DarkDeep:0}% or more) " +
            $"[the whole frame, the HUD in: median {photo.median:0.0}, {photo.deep:0}% deep dark, blown {photo.blown:0.00}%; {CafeDaylight.NightLook.Describe()}]");
    }

    // The lid in the bins' close camera (16 Nov 2026, Round 2): its own pixels (a frame with the lids against one without): their
    // brightest is 235 or less, and the lids add nothing blown to the photo (the photo against the one without them: the lamp's
    // own strip is 0.14% of the frame and is a light, white as it should be). A check since the lids' shade was chosen that day.
    IEnumerator LidHolds(string name)
    {
        if (set == null) yield break;
        yield return new WaitForEndOfFrame();
        Texture2D lit = ScreenCapture.CaptureScreenshotAsTexture();
        int w = lit.width, h = lit.height;
        Color32[] px = lit.GetPixels32();
        bool[] hud = NightLookMeasure.HudMask(w, h);
        Destroy(lit);
        var lids = new List<Renderer>();
        set.LidRenderers(lids);
        var off = new List<Renderer>();
        foreach (Renderer r in lids) if (r != null && r.enabled) { r.enabled = false; off.Add(r); }
        yield return null;
        yield return new WaitForEndOfFrame();
        Texture2D bare = ScreenCapture.CaptureScreenshotAsTexture();
        foreach (Renderer r in off) if (r != null) r.enabled = true;
        Color32[] without = bare.GetPixels32();
        Destroy(bare);
        if (without.Length != px.Length) yield break;
        NightLookMeasure.Stats lid = NightLookMeasure.Measure(px, w, h, null, null, null, NightLookMeasure.Changed(px, without, hud));
        NightLookMeasure.Stats photo = NightLookMeasure.Measure(px, w, h, null, null);
        NightLookMeasure.Stats withoutLids = NightLookMeasure.Measure(without, w, h, null, null);
        Check(lid.pixels > 0 && lid.max <= NightLookMeasure.LidLimit && photo.blown <= withoutLids.blown + NightLookMeasure.LidAddsBlown,
            $"the lid holds its colour in {name}: its brightest pixel {lid.max:0} ({NightLookMeasure.LidLimit:0} or less; {lid.over235:0.0}% of its {lid.pixels} px over), " +
            $"and the lids add nothing blown (the photo {photo.blown:0.00}%, without them {withoutLids.blown:0.00}%) " +
            $"[the lamp {(set.lamp != null ? set.lamp.intensity : 0f):0.0} (x{NightZero.LampScale:0.00}), {set.DescribeLids()}]");
    }

    // The final notice in the night's first view (16 Nov 2026; Door 1, the lamp over the back door): the notice's own pixels (a
    // frame with it against one without, the HUD's boxes masked out) are bright enough to read, and none is blown. On 15 Nov its
    // paper stood at 32 (dim, but read); with the night's look of 16 Nov and no lamp, at 16 (not read). A check since the lamp.
    const float NoticeReadsFrom = 60f;   // (the first run with the lamp: 106; without it: 16)
    const int NoticePixels = 20000;

    IEnumerator NoticeReads(string name)
    {
        var parts = new List<Renderer>();
        foreach (MeshRenderer r in FindObjectsByType<MeshRenderer>(FindObjectsInactive.Exclude))
        {
            if (!r.enabled) continue;
            for (Transform t = r.transform; t != null; t = t.parent)
                if (t.name.StartsWith("LI_FinalNotice", StringComparison.Ordinal)) { parts.Add(r); break; }
        }
        if (parts.Count == 0) { Check(false, $"the final notice reads in {name}: there is no LI_FinalNotice in the scene"); yield break; }
        yield return new WaitForEndOfFrame();
        Texture2D lit = ScreenCapture.CaptureScreenshotAsTexture();
        int w = lit.width, h = lit.height;
        Color32[] px = lit.GetPixels32();
        bool[] hud = NightLookMeasure.HudMask(w, h);
        Destroy(lit);
        foreach (Renderer r in parts) r.enabled = false;
        yield return null;
        yield return new WaitForEndOfFrame();
        Texture2D bare = ScreenCapture.CaptureScreenshotAsTexture();
        foreach (Renderer r in parts) if (r != null) r.enabled = true;
        Color32[] without = bare.GetPixels32();
        Destroy(bare);
        if (without.Length != px.Length) yield break;
        NightLookMeasure.Stats paper = NightLookMeasure.Measure(px, w, h, null, null, null, NightLookMeasure.Changed(px, without, hud));
        NightLookMeasure.Stats photo = NightLookMeasure.Measure(px, w, h, hud, null);
        GameObject lamp = GameObject.Find("Back door lamp light (night only: on the final notice)");
        Check(paper.pixels >= NoticePixels && paper.median >= NoticeReadsFrom && paper.max <= NightLookMeasure.LidLimit,
            $"the final notice reads in {name}: its paper at {paper.median:0} ({NoticeReadsFrom:0} or more; a quarter of it over {paper.p75:0}, its brightest {paper.max:0}, " +
            $"{NightLookMeasure.LidLimit:0} or less), {paper.pixels} px of it seen ({NoticePixels} or more) " +
            $"[the frame round it: median {photo.median:0.0}, blown {photo.blown:0.00}%; the lamp over the back door: {(lamp != null ? "on" : "none, or off")}]");
        yield return null;
    }

    void Check(bool ok, string what)
    {
        checks++;
        if (!ok) failures++;
        report.AppendLine($"{Time.realtimeSinceStartup - started,6:0.0}s  {(ok ? "PASS" : "FAIL")}  {what}");
    }

    void Note(string what) => report.AppendLine($"{Time.realtimeSinceStartup - started,6:0.0}s  note  {what}");

    static string Short(string line) => string.IsNullOrEmpty(line) ? "" : line.Length <= 70 ? line : line.Substring(0, 67) + "...";
    static string Where(Vector3 p) => $"({p.x:0.00}, {p.z:0.00})";
    static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);

    void Finish()
    {
        if (movement != null) movement.ScriptedInput = null;
        watching = false;
        UnplugPad();
        report.AppendLine();
        if (NightCycle.Instance != null) report.AppendLine(NightCycle.Instance.Describe());
        report.AppendLine($"{checks} checks, {failures} failed; {photos} photos; {Time.realtimeSinceStartup - started:0} s.");
        string text = report.ToString();
        try { File.WriteAllText(Path.Combine(folder, "report.txt"), text); }
        catch (Exception e) { Debug.LogWarning("[Night 0 check] Could not write the report: " + e.Message); }
        if (failures == 0) Debug.Log($"[Night 0 check] All {checks} checks passed. {folder}\n{text}");
        else Debug.LogError($"[Night 0 check] {failures} of {checks} checks FAILED. {folder}\n{text}");
        Destroy(gameObject);
    }

    void OnDestroy()
    {
        if (movement != null) movement.ScriptedInput = null;
        UnplugPad();
    }
}
