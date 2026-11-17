using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// ---------------------------------------------------------------------------
// THE BINS AT NIGHTFALL: NIGHT 0, AND EVERY NIGHT AFTER IT (6 Oct 2026; claude/night-0-and-the-favours-spec.md §3,
// claude/the-man-at-the-bins-story.md §2, §7; session 3: claude/session-3-favours-stalling-officer.md §1)
//
// The first night, until Ace has met the man at the bins (NightLedger.MetHim), opens inside Night 1 (Night 0):
//   1. after "Close up for the night" and the Night card, Ace stands just inside the café's back door with the bin
//      bag in hand (NightCarry). The night's clock waits (it starts at 11 PM once the deal is made), and nothing
//      else at night is offered yet (NightInteractable: only the bins' own things);
//   2. E at the back door: "Take the bins out". Ace is out on Back Street, and the camera looks at the bins from
//      the street (Lodger's bins view);
//   3. E at the dumpster: "Bin it". The near lid lifts, the bag goes in, the lid drops. A beat. The lamp over the bins
//      flickers, the view pushes in (a Cinemachine blend to the set's camera and back), the far lid creaks up and a man
//      stands up out of the dumpster, and looks round;
//   4. the deal (the Night lines' held scene): who he isn't, what he knows, the leverage, the turn, the notebook
//      (his pages go in on its line: the inherited source), the first errand (Grace's gnome), and the cop who drinks
//      Ace's coffee. Ace answers twice; each reply nudges his warmth (NightLedger);
//   5. then the night proper: he ducks back into the dumpster (until Ace brings what he asked for: Lodger), the clock
//      runs, Ace's line ("I own a café and a man lives in my bins."), and the night's notes.
// Every night after the deal (session 3) opens the same way, without the reveal: the bag, the back door, "Bin it",
// and he pops out of the other half (6 Oct, Mansoor's playtest: a quick pop, a peek over the rim, or a slow rise, a night
// each; Lodger.Pop). He turns to Ace and says his verdict on the day just ended (if anything
// happened: a straight face that morning, the officer's question), then tonight's scene (LodgerStory.WhatTonight):
// the ask for his next favour (held, Ace answers; warm, he says why), the ask again after a skip (colder, from code),
// a night off, or nothing yet. Then the clock runs, and a note says where the thing is.
// Nothing is saved during a night: quitting part way comes back to the recap, and the bins again.
//
// Any door (playtest 3, 6 Oct 2026): the step follows where Ace is while the bag is in hand. Inside the café it is
// AtTheDoor ("Take the bins out" at the back door, the obvious way); outside it is Outside ("Bin it" at the dumpster),
// whichever door Ace used. If the goal is to bin the bag, the route is the player's. The notes keep to the word budget
// (WordBudget.Note), one a beat.
//
// Made by NightCycle at nightfall, only when it's due (Due, Ritual); a lab that checks the night proper skips it
// (Skip For Lab: NightOneCheck). Without the set in the scene (Fixit Fidget > Night > Bins 1) there are no bins.
//
// Playtest 4 (10 Oct 2026, the first-hour playtester: "'Grace likes you.' plays even after Grace walked out 'Never again'
// that day"). His third line is how he shows he watched Ace's day. On the night her visit went wrong (she walked out, was
// turned away, or took her camera home unfixed: GraceLetDownOn) the deal plays its sibling scene, which says "Grace walked
// out." in that one place and is the deal in every other line, choice and beat (LodgerStory.DealSceneLetDown). Without the
// sibling in the Night lines (Fixit Fidget › Playtest 4 › Content › 3 not run yet) the deal plays as it always has.
//
// Playtest 7 (19 Oct 2026; his girlfriend: "Look up. Maybe something where it automatically looks at him."): the reveal
// camera stays on through the deal, so he and his lines are framed in either view (it used to switch off before his first
// line, leaving first person looking at the dumpster's rim with his line clamped to the top edge); it goes when the deal
// ends (SceneDone). "Last job: the bins. Out the back." comes down the moment the back door is used (a stale instruction
// beside "Bin it", the reviewers). The notes after the deal: where Barnaby is (LodgerStory.Hint, now with her number and
// street), then the keys, as icons (the Now line carries the notebook and the way home from then on: NightCycle.NowLine).
//
// His playtest (1 Nov 2026):
//   * N065 (15:13): "Why did I, the player, have to rotate the camera all the way just so that I know where Ace is?" The night
//     kept the day's last angle, which can put the café's east wall between the camera and the back door's corner. As Ace is
//     put there (under the night's black, every night that opens at the bins), the view opens on him: CafeViewMode.OpenNightAt
//     (from above: from inside the room, steeper and closer; in first person: facing the door);
//   * his answer a2 (after the bins talk a zoom "lags or freezes for a moment"): the reveal camera hands back to his view over
//     CafeViewMode.HandBackBlend (straight out of the talk), not the brain's ease-in-out whose slow start hid his first zoom.
//
// 16 Nov 2026 (Round 2, the night's look; the ledger's hole 4): the dumpster's lid blew out to white under the wall lamp (1.5-1.9%
// of the close camera's frame over 245). The lamp's strength at night is LampScale's (times the scene's own, 1 = as it was), and
// the lids' colour NightZeroSet.LidShade's (a copy of their materials, at run time). Both are set as the bins open and put back
// when they go; the sweep lab (NightLookSweep) tries them, and the lead sets the Chosen constants from its numbers.
// Chosen the same day: the lamp stays as it is (x1: it is the scene's light, his face 81-83 and the wall under it 123 on the
// darker street), and the lids take half their shade (NightZeroSet.ChosenLidShade): the glare was the lid's, not the lamp's.
// ---------------------------------------------------------------------------
[DisallowMultipleComponent]
public sealed class NightZero : MonoBehaviour
{
    /// <summary>Where tonight's bins are. Deal: the deal on Night 0, tonight's scene on any other night.</summary>
    public enum Step { AtTheDoor, Outside, Binning, Reveal, Deal, Done }

    /// <summary>What Ace carries out every night (NightCarry's id).</summary>
    public const string BagId = "bag";

    /// <summary>The lamp over the bins at night, times the scene's own strength (1 = as it was before 16 Nov 2026). The shipped look.</summary>
    public const float ChosenLampScale = 1f;
    /// <summary>The lamp's scale tonight (a lab may try others for one Play session; put back at every Play).</summary>
    public static float LampScale = ChosenLampScale;

    public static NightZero Instance { get; private set; }
    /// <summary>For one Play session: a lab that checks the night proper (Night 1's checks) skips the bins.</summary>
    public static bool SkipForLab { get; set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        Instance = null;
        SkipForLab = false;
        LampScale = ChosenLampScale;
    }

    /// <summary>Does tonight open with Night 0? Not met yet, the bins are in the scene, and no lab says otherwise.</summary>
    public static bool Due => !SkipForLab && NightZeroSet.Instance != null && SaveManager.Instance != null && !SaveManager.Instance.Night.MetHim;

    /// <summary>Does tonight open at the bins, as every night after the deal does? Met, the bins in the scene, no lab says otherwise.</summary>
    public static bool Ritual => !SkipForLab && NightZeroSet.Instance != null && SaveManager.Instance != null && SaveManager.Instance.Night.MetHim;

    /// <summary>The bins are under way tonight: until his scene is over, only the bins' things are offered.</summary>
    public static bool Pending => Instance != null && Instance.Now != Step.Done;

    public Step Now { get; private set; } = Step.AtTheDoor;
    /// <summary>Night 0 (the reveal and the deal), not the bins of a later night.</summary>
    public bool First { get; private set; }
    /// <summary>What he said tonight after the bag went in (a later night), for the reports and checks.</summary>
    public LodgerStory.Tonight Tonight { get; private set; } = LodgerStory.Tonight.Wait;
    /// <summary>His verdict tonight (a pool), or "".</summary>
    public string Verdict { get; private set; } = "";
    /// <summary>Ace's replies tonight, in order (0 or 1 each), for the reports.</summary>
    public string Replies { get; private set; } = "";
    /// <summary>Seconds of the reveal, from the bag going in to his first line (reports).</summary>
    public float RevealSeconds { get; private set; }
    /// <summary>How he came up tonight, a night after the deal (reports, checks).</summary>
    public Lodger.PopStyle Popped { get; private set; }
    /// <summary>Night 0: the deal's scene as played (LodgerStory.DealScene, or DealSceneLetDown on a night Grace's visit went wrong).</summary>
    public string DealPlayed { get; private set; } = "";
    /// <summary>Night 0: every line id the deal said, in order, Ace's replies and the answers included (reports, checks).</summary>
    public IReadOnlyList<string> DealLines => dealLines;

    readonly List<string> dealLines = new List<string>();

    NightZeroSet set;
    Lodger man;
    PlayerMovement ace;
    AceBody aceBody;
    CafeViewMode view;
    NightLedger ledger;
    float lampIntensity;
    LodgerStory.Favour asked;

    static int Night => DayClock.Instance != null ? DayClock.Instance.Day : 0;

    /// <summary>The bins begin (NightCycle, at nightfall, while the screen is dark): Ace at the back door with the bag.</summary>
    public static NightZero Begin(Lodger man)
    {
        if (Instance != null) return Instance;
        NightZeroSet set = NightZeroSet.Instance;
        PlayerMovement ace = FindAnyObjectByType<PlayerMovement>();
        if (set == null || ace == null || SaveManager.Instance == null) return null;
        var go = new GameObject("The bins (while the night runs)");
        NightZero zero = go.AddComponent<NightZero>();
        zero.Open(set, man, ace);
        return zero;
    }

    void Awake() => Instance = this;

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
        PlayerMovement.Release(this);
        if (set != null && set.revealCamera != null) set.revealCamera.SetActive(false);
        if (set != null && set.lamp != null && lampIntensity > 0f) set.lamp.intensity = lampIntensity;
        if (set != null) set.UnshadeLids();
    }

    void Open(NightZeroSet bins, Lodger lodger, PlayerMovement player)
    {
        set = bins;
        man = lodger;
        ace = player;
        aceBody = player.GetComponent<AceBody>();
        ledger = SaveManager.Instance.Night;
        First = !ledger.MetHim;
        if (set.lamp != null) lampIntensity = set.lamp.intensity;
        ApplyLook();
        NightWalk walk = NightWalk.Instance;
        if (walk != null) walk.ClockHeld = true;
        NightCycle.Put(set.insideDoor);
        // 1 Nov 2026 (N065): the night opens on him, wherever the day's camera was left (see the header). Still under the black.
        view = player.GetComponent<CafeViewMode>();
        if (view == null) view = FindAnyObjectByType<CafeViewMode>();
        if (view != null) view.OpenNightAt(set.insideDoor);
        NightCarry carry = NightCarry.Ensure();
        if (carry != null && set.bag != null) carry.Hold(set.bag, BagId, set.bagScale);
        Now = Step.AtTheDoor;
    }

    void Update()
    {
        NightWalk walk = NightWalk.Instance;
        if (walk == null || !walk.Active) { Destroy(gameObject); return; }
        // With the bag in hand the step follows Ace: inside the café, the back door offers the way out; outside, the
        // dumpster offers "Bin it", whichever door Ace came out of. Not mid-blink: the back door has already said where
        // Ace is going, and Ace is still on this side behind the black for a moment.
        if ((Now == Step.AtTheDoor || Now == Step.Outside) && !NightCycle.Blinking)
            Now = AceInsideTheCafe ? Step.AtTheDoor : Step.Outside;
        // A scene that stopped some other way (a check clearing the screen): the night must not stay waiting.
        if (Now == Step.Deal && !Barks.ScenePlaying) SceneDone();
    }

    bool AceInsideTheCafe
    {
        get
        {
            if (view == null) view = FindAnyObjectByType<CafeViewMode>();
            return view != null ? view.AceInsideCafe : CafeDaylight.CafeInside.Contains(new Vector2(ace.transform.position.x, ace.transform.position.z));
        }
    }

    // ---------- the back door ----------

    /// <summary>"Take the bins out" (NightBackDoor, inside): out through the back door with the bag.</summary>
    public void TakeTheBinsOut()
    {
        if (Now != Step.AtTheDoor) return;
        if (!NightCycle.Through(set.outsideDoor)) return;
        Now = Step.Outside;
        NightCycle.ClearNote(NightCycle.LastJobNote);   // "Out the back" is done: the note mustn't stand beside "Bin it"
    }

    // ---------- the dumpster ----------

    /// <summary>Ace has the bag, outside, by the dumpster.</summary>
    public bool CanBinIt => Now == Step.Outside && NightCarry.Current != null && NightCarry.Current.HeldId == BagId;

    /// <summary>"Bin it" (NightBins): the bag goes in; on Night 0 he stands up out of the other half.</summary>
    public void BinIt()
    {
        if (!CanBinIt) return;
        Now = Step.Binning;
        StartCoroutine(TheBins());
    }

    Transform Who(string speakerId) => speakerId == LodgerStory.SpeakerId && man != null ? man.Speaker : null;

    IEnumerator TheBins()
    {
        float began = Time.time;
        PlayerMovement.Hold(this);
        if (aceBody != null && set.nearLid != null) aceBody.FaceToward(set.nearLid.position, snap: false);

        // The near lid up, the bag over the rim and in, the lid down.
        yield return Lid(set.nearLid, 0f, .65f, .2f);
        NightCarry carry = NightCarry.Current;
        Vector3 from = carry != null ? carry.Drop() : ace.transform.position + Vector3.up;
        GameObject bag = set.bag != null ? Instantiate(set.bag) : null;
        if (bag != null)
        {
            bag.name = "The bag going in";
            bag.transform.localScale = set.bag.transform.lossyScale * set.bagScale;
            foreach (Collider c in bag.GetComponentsInChildren<Collider>(true)) Destroy(c);
            // Into the middle of the near half, below its front rim: under the near lid's middle, level with where he
            // stands in the other half (the hinge itself is on the back edge, against the wall).
            Vector3 into = set.nearLid != null && set.inside != null
                ? new Vector3(set.nearLid.position.x, set.inside.position.y + .6f, set.inside.position.z)
                : from;
            for (float t = 0f; t < 1f; t += Time.deltaTime / .32f)
            {
                Vector3 p = Vector3.Lerp(from, into, t) + Vector3.up * Mathf.Sin(t * Mathf.PI) * .7f;
                bag.transform.position = p;
                bag.transform.rotation = Quaternion.Euler(0f, ace.transform.eulerAngles.y + 120f * t, 25f * t);
                yield return null;
            }
            Destroy(bag);
        }
        Sfx.Play("bins.bag", set.nearLid != null ? set.nearLid.position : ace.transform.position);
        yield return Lid(set.nearLid, .65f, 0f, .16f);
        Sfx.Play("bins.lid", set.nearLid != null ? set.nearLid.position : ace.transform.position);

        if (!First)
        {
            // Any night after the deal: a beat, and he pops out of the other half (a quick pop, a peek over the rim, or a slow
            // rise, a night each); he turns to Ace, and says his piece.
            yield return new WaitForSeconds(.35f);
            if (man != null)
            {
                Popped = Lodger.StyleFor(Night);
                float up = man.Pop(Popped);
                man.Face(ace.transform.position);
                yield return new WaitForSeconds(up);
            }
            if (aceBody != null && man != null) aceBody.FaceToward(man.Speaker.position);
            yield return new WaitForSeconds(.35f);
            Now = Step.Deal;
            bool said = PlayTonight();
            PlayerMovement.Release(this);   // the scene holds Ace now (or, with no scene in the lines, nothing does)
            if (!said)
            {
                // No lines for it in the Night lines (Barks 1 not run yet): what it does still happens, without the words.
                if (asked != null) OnAskLine(asked.firstLine);
                SceneDone();
            }
            yield break;
        }

        // A beat, in the quiet.
        yield return new WaitForSeconds(.9f);

        // The lamp over the bins stutters, the view pushes in, the far lid creaks up, and he stands.
        Now = Step.Reveal;
        yield return Flicker();
        if (set.revealCamera != null) set.revealCamera.SetActive(true);
        yield return new WaitForSeconds(.3f);
        Sfx.Play("bins.creak", set.farLid != null ? set.farLid.position : ace.transform.position);
        StartCoroutine(Lid(set.farLid, 0f, 1f, 1.1f));
        yield return new WaitForSeconds(.3f);
        if (man != null) man.StandUp(instantly: false, seconds: .9f);
        yield return new WaitForSeconds(.95f);
        if (man != null) man.Beat(NpcBeats.Clip.LookingAround, 1.4f);
        yield return new WaitForSeconds(1.1f);
        // The reveal camera stays on for the deal (playtest 7): it frames him and his lines; SceneDone switches it off.
        if (man != null) man.Face(ace.transform.position);
        if (aceBody != null && man != null) aceBody.FaceToward(man.Speaker.position);
        yield return new WaitForSeconds(.7f);

        // The deal (on a night Grace's visit went wrong, its sibling: "Grace walked out." where it says "Grace likes you.").
        RevealSeconds = Time.time - began;
        Now = Step.Deal;
        DealPlayed = DealSceneTonight();
        bool playing = Barks.Play(DealPlayed, Who, onDone: SceneDone, onLineId: OnDealLine, onReply: Replied);
        PlayerMovement.Release(this);   // the scene holds Ace now (or, with no scene in the lines, nothing does)
        if (!playing)
        {
            OnDealLine(LodgerStory.HandOverLine);
            SceneDone();
        }
    }

    // One lid from a to b (0 shut, 1 open) over the time given, eased.
    IEnumerator Lid(Transform hinge, float a, float b, float seconds)
    {
        if (hinge == null) yield break;
        for (float t = 0f; t < 1f; t += Time.deltaTime / Mathf.Max(.01f, seconds))
        {
            set.SetLid(hinge, Mathf.Lerp(a, b, Mathf.SmoothStep(0f, 1f, t)));
            yield return null;
        }
        set.SetLid(hinge, b);
    }

    /// <summary>
    /// The night's look at the bins (16 Nov 2026): the lamp at the scene's strength times LampScale, the lids shaded by
    /// NightZeroSet.LidShade. Called as the bins open; a lab calls it again after trying other values. Not mid-flicker.
    /// </summary>
    public void ApplyLook()
    {
        if (set == null) return;
        if (set.lamp != null && lampIntensity > 0f && !flickering) set.lamp.intensity = LampOn;
        set.ShadeLids();
    }

    /// <summary>The lamp's strength tonight, lit (the scene's own times LampScale).</summary>
    public float LampOn => lampIntensity * Mathf.Max(0f, LampScale);

    bool flickering;

    // The lamp over the bins cuts out twice and comes back.
    IEnumerator Flicker()
    {
        Light lamp = set.lamp;
        if (lamp == null) yield break;
        Sfx.Play("lamp.flicker", lamp.transform.position);
        float on = lampIntensity > 0f ? LampOn : lamp.intensity;
        flickering = true;
        float[] steps = { .06f, .1f, .05f, .16f };
        for (int i = 0; i < steps.Length; i++)
        {
            lamp.intensity = i % 2 == 0 ? on * .08f : on;
            yield return new WaitForSeconds(steps[i]);
        }
        lamp.intensity = on;
        flickering = false;
    }

    // ---------- the deal ----------

    /// <summary>
    /// Did Grace's visit on <paramref name="day"/> go wrong? She came that day and left unhappy (walked out of the queue or
    /// while waiting, turned away, no room on the shelf), or her camera, taken in that day, went home unfixed or not at all
    /// (GraceCameraEpisode: a missed photo). A day she didn't come, or one that went well, is not: "Grace likes you." stands.
    /// </summary>
    public static bool GraceLetDownOn(RegularMemoryData grace, int day)
    {
        if (grace == null || day <= 0) return false;
        if (grace.lastSeenDay == day && !grace.lastVisitHappy) return true;
        // Days 1-3 (14 Oct): Day 1's clean records no photo attempt (R3); a camera handed back still grubby shows in her grade.
        if (grace.lastSeenDay == day && grace.lastGrade == nameof(JobGrade.Rejected)) return true;
        return grace.graceCameraAttempted && grace.graceCameraDay == day
               && GraceCameraEpisode.PhotoOutcome(grace) == GracePhotoOutcome.Missed;
    }

    /// <summary>The deal to play tonight: its sibling when Grace's visit went wrong today and the Night lines have it, else the deal.</summary>
    static string DealSceneTonight()
    {
        SaveManager saves = SaveManager.Instance;
        NightLines lines = NightLines.Current;
        bool letDown = saves != null && GraceLetDownOn(saves.MemoryForId(GraceCameraEpisode.ProfileId), Night);
        return letDown && lines != null && lines.FindScene(LodgerStory.DealSceneLetDown) != null
            ? LodgerStory.DealSceneLetDown : LodgerStory.DealScene;
    }

    void OnDealLine(string id)
    {
        if (!string.IsNullOrEmpty(id)) dealLines.Add(id);
        // His lines: a gesture now and then (the beats only show while he holds still).
        if (id == LodgerStory.HandOverLine)
        {
            // The notebook changes hands: its first pages are his.
            Notebook notebook = SaveManager.Instance != null ? SaveManager.Instance.Notebook : null;
            int learned = 0;
            if (notebook != null)
                foreach (NotebookFactData page in LodgerStory.Pages(InTheGame))   // the parking page waits for the cones
                    if (notebook.Learn(page, NotebookHooks.Today)) learned++;
            Sfx.Play2D("notebook.handover");
            if (learned > 0) NightCycle.Note($"His notebook is yours now. {ControlHints.NotebookPage} Read it.", 6f);
        }
        else if ((id == LodgerStory.GraceLine || id == LodgerStory.GraceWalkedOutLine) && man != null) man.Beat(NpcBeats.Clip.Dismissing);
    }

    void Replied(NightLines.Choice choice, int reply)
    {
        int warmth = reply == 0 ? choice.first.warmth : choice.second.warmth;
        ledger.Warm(warmth);
        Replies += reply.ToString();
        if (man != null) man.Heard(warmth);
    }

    // ---------- tonight (every night after the deal) ----------

    // His verdict, then tonight's scene. False when there were no lines to play (the Night lines lack it).
    bool PlayTonight()
    {
        int night = Night;
        LodgerStory.Favour favour = LodgerStory.FindFavour(ledger.Favour);
        Tonight = LodgerStory.WhatTonight(ledger, night, InTheGame);
        Verdict = LodgerStory.Verdict(ledger, night);
        string verdict = Verdict.Length > 0 ? Barks.PoolLine(LodgerStory.SpeakerId, Verdict) : "";
        switch (Tonight)
        {
            case LodgerStory.Tonight.Ask:
                ledger.Ask(night);
                asked = favour;
                return Barks.Play(LodgerStory.AskScene(favour, ledger.Warmth), Who, onDone: SceneDone, onLineId: OnAskLine, onReply: Replied,
                    leadSpeaker: LodgerStory.SpeakerId, leadText: verdict);
            case LodgerStory.Tonight.AskAgain:
            {
                ledger.Ask(night);
                // Colder: one of his cold lines, then what he wants. Said from code (Ace held), no reply.
                var speakers = new List<string>(3);
                var texts = new List<string>(3);
                void Add(string text)
                {
                    if (string.IsNullOrWhiteSpace(text)) return;
                    speakers.Add(LodgerStory.SpeakerId);
                    texts.Add(text);
                }
                Add(verdict);
                Add(Barks.PoolLine(LodgerStory.SpeakerId, LodgerStory.Cold));
                NightLines lines = NightLines.Current;
                Add(favour != null && lines != null ? lines.FindLine(favour.remind)?.text : "");
                return texts.Count > 0 && Barks.PlayLines(speakers, texts, holdAce: true, Who, onDone: SceneDone);
            }
            case LodgerStory.Tonight.Off:
                return Barks.Play(LodgerStory.OffScene, Who, onDone: SceneDone, leadSpeaker: LodgerStory.SpeakerId, leadText: verdict);
            default:
                return Barks.Play(LodgerStory.WaitScene, Who, onDone: SceneDone, leadSpeaker: LodgerStory.SpeakerId, leadText: verdict);
        }
    }

    /// <summary>A favour (or a page's subject) is in the game when there's something to take for it: a thing in the scene,
    /// or one Ace already has. Her photos (a page's subject) aren't yet.</summary>
    public static bool InTheGame(string favour)
    {
        if (NightThings.Find(favour) == null) return false;
        NightLedger night = SaveManager.Instance != null ? SaveManager.Instance.Night : null;
        if (night != null && night.HasTrophy(favour)) return true;
        foreach (NightTrophy thing in FindObjectsByType<NightTrophy>(FindObjectsInactive.Include))
            if (thing.thingId == favour) return true;
        return false;
    }

    // On the ask's first line Ace hears of the thing: the notebook learns it (his word for it). 16 Nov 2026 (Night 3, the lead's call
    // 7): with it, any of his first pages about this favour that the notebook doesn't have (the parking page, about the cones: a save
    // that heard the deal before the cones were in the game never got it).
    void OnAskLine(string id)
    {
        if (asked == null || string.IsNullOrEmpty(id) || id != asked.firstLine) return;
        NightThing thing = NightThings.Find(asked.id);
        bool learned = thing != null && NotebookHooks.HeardFromHim(thing);
        Notebook notebook = SaveManager.Instance != null ? SaveManager.Instance.Notebook : null;
        if (notebook != null)
            foreach (NotebookFactData page in LodgerStory.PagesAbout(asked.id))
                learned |= notebook.Learn(page, NotebookHooks.Today);
        if (learned) Sfx.Play2D("notebook.page");
    }

    void SceneDone()
    {
        if (Now == Step.Done) return;
        Now = Step.Done;
        if (First) ledger.Meet(Night);
        // The deal is made: the view comes back from the reveal camera (a Cinemachine blend) to the bins view. 1 Nov 2026 (his answer
        // a2): over the view's hand-back blend, straight out of the talk, so a zoom straight away answers at once.
        if (set != null && set.revealCamera != null && set.revealCamera.activeSelf)
        {
            set.revealCamera.SetActive(false);
            if (view == null) view = FindAnyObjectByType<CafeViewMode>();
            if (view != null) view.HandBackFromTalk("the bins talk");
        }
        NightWalk walk = NightWalk.Instance;
        if (walk != null) walk.ClockHeld = false;
        // His say done, he's back in the bin (he comes up again for Ace bringing what he asked for).
        if (man != null) man.Duck(Lodger.DuckAfterSay);
        StartCoroutine(After());
    }

    // (16 Nov 2026, round 1b: the first night's keys note, "Torch · Notes", is gone. The strip at the foot of the screen shows
    // those keys all night; the note said them twice on one screen. The way home is the Now line's once the night is done.)

    // Ace's line of the night (Night 0), then what the night is for: one note a beat (the budget: 12 words).
    IEnumerator After()
    {
        yield return new WaitForSeconds(.6f);
        Notebook notebook = SaveManager.Instance != null ? SaveManager.Instance.Notebook : null;
        if (First)
        {
            NightLines lines = NightLines.Current;
            NightLines.Line mine = lines != null ? lines.FindLine(LodgerStory.AceNightZero) : null;
            if (mine != null) Barks.SayAce(mine.text);
            yield return new WaitForSeconds(3.2f);
            NightThing gnome = NightThings.Find(LodgerStory.FirstErrand);
            string name = gnome == null ? "the gnome" : notebook != null && notebook.Knows(gnome.id) ? gnome.name : gnome.unknownName;
            // Where to go (the keys are the strip's, at the foot of the screen all night).
            NightCycle.Note(LodgerStory.Hint(LodgerStory.Favours[0], name), 7f);
            yield break;
        }
        LodgerStory.Favour errand = LodgerStory.FindFavour(ledger.Errand);
        NightThing thing = errand != null ? NightThings.Find(errand.id) : null;
        string known = thing == null ? "" : notebook != null && notebook.Knows(thing.id) ? thing.name : thing.unknownName;
        // A night off is a night off, whatever he's still waiting for. Already Ace's (a night that ended with it in hand, or
        // taken before he asked): it's on Ace's shelf, behind the counter (NightShelfTake hands it back), not where it was.
        // 2 Nov 2026 (his D10, "After Night 1 the addresses live only in the notebook"): from Night 2 the note says Ace wrote
        // down where (LodgerStory.Hint with the night), and where it is lives on the notebook's page; Night 1's note, above,
        // still says where.
        string hint = Tonight == LodgerStory.Tonight.Off ? "Night off. The street is yours."
            : thing == null ? "Nothing tonight. The street is yours."
            : ledger.OnShelf(thing.id) ? $"{Capital(known)} is on Ace's shelf, behind the counter."
            : LodgerStory.Hint(errand, known, Night);
        NightCycle.Note(hint, 7f);
    }

    static string Capital(string s) => string.IsNullOrEmpty(s) ? s : char.ToUpperInvariant(s[0]) + s.Substring(1);

    public string Describe() =>
        (First ? $"Night 0: {Now}; the deal {(DealPlayed.Length > 0 ? DealPlayed : "not yet")}; replies {(Replies.Length > 0 ? Replies : "none yet")}; the reveal took {RevealSeconds:0.0} s; "
               : $"The bins: {Now}; he came up {Popped}; tonight {Tonight}{(Verdict.Length > 0 ? ", his verdict " + Verdict : "")}; replies {(Replies.Length > 0 ? Replies : "none")}; ") +
        $"his warmth {(ledger != null ? ledger.Warmth : 0)}; his favour {(ledger != null && ledger.Favour.Length > 0 ? ledger.Favour : "none")} " +
        $"(skips {(ledger != null ? ledger.Skips : 0)}); the clock {(NightWalk.Instance != null && NightWalk.Instance.ClockHeld ? "waiting" : "running")}.";
}
