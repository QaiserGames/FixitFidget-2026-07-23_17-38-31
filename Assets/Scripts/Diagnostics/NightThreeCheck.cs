using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UI;

// ---------------------------------------------------------------------------
// NIGHT 3 CHECK: THE CONES, DRIVEN (a lab session only: Fixit Fidget > Night > Night 3 - Play check (lab, drives itself); 16 Nov
// 2026, the lead's brief for Night 3 and its seven calls)
//
// A copy of the Night 2 check's way (NightTwoCheck: its helpers, its report, its photos), without her house's inside. From Day 3's
// recap of a made-up save after Night 2 (NightThreeSteps.DayThreeRecap: the gnome and the cups given, Nerve and Soft feet, his next
// favour the cones; a save from before the cones were in the game, so without the parking page), to Day 4's morning:
//   1. what Night 3 1 put in the scene: the stack by the south works (night only), his corner's two cones, the shelf's place; the
//      Night lines' ask (held, a reply) and return (Barks 1);
//   2. the bins: he rises slowly (Night 3's way up); his verdict, then the ask; only the ask's line about the cones wears their chip;
//      Ace answers once; the notebook learns where (his word), and the parking page goes in with it (the lead's call 7);
//   3. the Now line is "The cones: see notes" with the notebook's key, from above and in first person; the page has the cones, then
//      the road works; the night's pointer aims at the stack;
//   4. the works: "Take the cones" only within reach; taken, they're in Ace's hand, not on the shelf, the works' own three still
//      standing; Ace's line; "Bring the cones to the man at the bins", said once;
//   5. her stoop with the cones in hand: "Hands full: the cones go to the man first."; no noise ring on the street at all tonight;
//      her mark under a third (a careful player lets her window watch pass first, as the Night 2 check waits her out);
//   6. the return: Ace's hand empty, one reply, two cones set out on his line one by one, Routines on the lesson card and her two
//      hours in the notebook, the works' page; no favour left;
//   7. Day 4: the save holds it all; the man's favours' quest 3 of 3; Ace's shelf empty; nobody comes in about the cones, and the
//      phone's Notes has no person without a name.
// Photos in both views (from above and in first person) at the ask, the page, the works with the stack, the cones in hand, her stoop
// with hands full, the return, his corner with the cones, and Day 4's morning; report.txt. Logs/Night/night-three-check-<time>/.
// Nothing is saved in the scene; the lab save is the only file written (by the game).
// ---------------------------------------------------------------------------
public sealed class NightThreeCheck : MonoBehaviour
{
    public const string PendingKey = "FixitFidget.NightThree.Check";

    public string folder;

    const BindingFlags Any = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
    // The back street and West Street, where the night tour walks them (NightTour), as the Night 2 check has them.
    const float BackStreet = 22.12f, WestStreet = -11.88f;
    // From the stack this far up West Street (toward the café): out of E's reach; and where Ace stands to take it.
    const float OutOfReach = 4.5f, InReach = 1.15f;
    const string ConeModel = "SM_Prop_Cone_01";

    readonly StringBuilder report = new StringBuilder();
    int checks, failures, photos;
    float started;
    bool lastWait;
    float markMost;

    PlayerMovement movement;
    PlayerInteractor interactor;
    CafeViewMode view;
    SaveManager saves;
    NightLedger ledger;
    NightZeroSet set;
    DayOneGuideUI guide;
    NightLines lines;

#if UNITY_EDITOR
    // Asked for by the editor (NightThreeSteps) for this lab Play session: start once the scene is up.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void StartFromTheEditor()
    {
        int asked = PlayerPrefs.GetInt(PendingKey, 0);
        if (asked == 0) return;
        PlayerPrefs.DeleteKey(PendingKey);
        PlayerPrefs.Save();
        if (!CafeLab.Active)
        {
            Debug.LogWarning("[Night 3 check] The check was asked for outside a lab session; it only runs in the lab.");
            return;
        }
        var go = new GameObject("Night 3 check (this Play session only)");
        var check = go.AddComponent<NightThreeCheck>();
        check.folder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Logs", "Night", $"night-three-check-{DateTime.Now:yyyy-MM-dd_HHmmss}"));
    }
#endif

    IEnumerator Start()
    {
        started = Time.realtimeSinceStartup;
        if (string.IsNullOrEmpty(folder))
            folder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Logs", "Night", $"night-three-check-{DateTime.Now:yyyy-MM-dd_HHmmss}"));
        Directory.CreateDirectory(folder);
        report.AppendLine("Night 3 - play check (the cones), lab session");
        report.AppendLine(DateTime.Now.ToString("yyyy-MM-dd HH:mm"));
        report.AppendLine();
        Debug.Log($"[Night 3 check] Running: a few minutes. Hands off the mouse and keyboard until it reports. {folder}");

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
        // ---------- Day 3's recap: what Night 3 1 and Barks 1 put in, and the save ----------
        yield return Until(() => DayClock.Instance != null && DayClock.Instance.DayOver && RecapShowing(), 15f, "the lab opened on Day 3's recap");
        if (!lastWait) yield break;
        movement = FindAnyObjectByType<PlayerMovement>();
        interactor = movement != null ? movement.GetComponent<PlayerInteractor>() : null;
        view = movement != null ? movement.GetComponent<CafeViewMode>() : null;
        saves = SaveManager.Instance;
        ledger = saves != null ? saves.Night : null;
        set = NightZeroSet.Instance;
        lines = NightLines.Current;
        guide = FindAnyObjectByType<DayOneGuideUI>();
        Check(movement != null && interactor != null && view != null && ledger != null && lines != null, "Ace, the save manager and the Night lines are in the scene");
        Check(set != null && set.cornerCones != null && set.cornerCones.transform.childCount == 2 && !set.cornerCones.activeSelf,
            "the bins are in the scene with his corner's two cones, put away (Night 3 1): " + (set != null ? set.Describe() : "none"));
        if (movement == null || ledger == null || set == null || lines == null) yield break;
        NightThing cones = NightThings.ConesOfTheWorks;
        LodgerStory.Favour favour = LodgerStory.FindFavour(cones.id);
        NightTrophy trophy = FindObjectsByType<NightTrophy>(FindObjectsInactive.Include).FirstOrDefault(t => t.thingId == cones.id);
        TrophyShelf shelf = FindAnyObjectByType<TrophyShelf>();
        NightWalk walk = NightWalk.Instance;
        Check(trophy != null && !trophy.needsSight && trophy.visual != null && walk != null && walk.nightOnly.Contains(trophy.gameObject)
              && !trophy.gameObject.activeInHierarchy,
            "the stack of cones is by the road works, night only: by day it isn't in the street (Night 3 1)");
        Check(shelf != null && shelf.CopyOf(cones.id) != null, "Ace's shelf has a place for the cones");
        NightLines.Scene ask = lines.FindScene(favour.ask), back = lines.FindScene(favour.returnScene);
        Check(ask != null && ask.holdAce && ask.choices != null && ask.choices.Length == 1 && ask.lines.Contains(favour.firstLine)
              && back != null && back.holdAce && back.choices != null && back.choices.Length == 1,
            $"the Night lines have the cones' ask (held, one reply after \"{favour.firstLine}\") and their return (Barks 1)");
        Check(ledger.MetHim && ledger.HasGiven(NightThings.GraceGnome) && ledger.HasGiven(NightThings.GraceCups) && ledger.Knows(LodgerStory.Nerve)
              && ledger.Knows(LodgerStory.Feet) && ledger.Favour == cones.id && ledger.AskedOn == 0 && ledger.Skips == 0,
            $"Day 3's record: the gnome and the cups given, Nerve and Soft feet, warmth {ledger.Warmth}; his favour now the cones, not asked yet");
        Check(!saves.Notebook.Knows("lodger.page.parking") && !saves.Notebook.Knows(cones.id),
            "a save from before the cones: no parking page yet, nothing about the cones");
        Quest quest = Quests.Find(Quests.SideBins);
        Check(quest != null && quest.steps.Length == 3 && quest.steps.Count(s => Quests.Count(s) >= s.target) == 2,
            $"the man's favours' quest: 2 of its {(quest != null ? quest.steps.Length : 0)} steps done");
        if (trophy == null || shelf == null || ask == null || back == null) yield break;
        if (view.FirstPersonSelected) view.SetFirstPerson(false);
        yield return Photo("01-day-3-recap");

        // ---------- Night 3: the bins ----------
        RecapButton().onClick.Invoke();
        yield return Until(() => NightCycle.Instance != null && NightCycle.Instance.Now == NightCycle.Phase.Night, 12f, "the recap's button began the night");
        if (!lastWait) yield break;
        NightZero zero = NightZero.Instance;
        Lodger man = Lodger.Instance;
        int tonight = DayClock.Instance != null ? DayClock.Instance.Day : 3;
        Check(tonight == 3 && !LodgerStory.NightOff(tonight), $"Night {tonight}: the night after Day 3, not a night off (the code's calendar)");
        Check(zero != null && !zero.First && NightZero.Pending && zero.Now == NightZero.Step.AtTheDoor, "the night opens at the bins (" + (zero != null ? zero.Describe() : "none") + ")");
        Check(man != null && man.Hidden, "he's out of sight in the dumpster, its lid shut, until the bag goes in");
        if (zero == null || man == null) yield break;
        Check(trophy.gameObject.activeInHierarchy && trophy.visual.activeSelf && !trophy.Taken, "at night the stack stands by the works");
        yield return Seconds(1.6f);
        yield return Until(() => interactor.CurrentPrompt == "Take the bins out", 4f, "the prompt reads \"Take the bins out\"");
        Press();
        yield return Until(() => zero.Now == NightZero.Step.Outside, 3f, "E took Ace out on Back Street");
        yield return Seconds(1f);
        yield return Walk(new List<Vector3> { new Vector3(6.25f, 0f, 20.2f), set.binSpot.position }, new List<float> { .35f, .25f }, "to the dumpster's near half");
        yield return Until(() => interactor.CurrentPrompt == "Bin it", 3f, "the prompt reads \"Bin it\"");
        Press();
        float binned = Time.realtimeSinceStartup;
        while (zero.Now != NightZero.Step.Deal && zero.Now != NightZero.Step.Done && Time.realtimeSinceStartup - binned < 8f) yield return null;
        Check(man.Up && man.Pops == 1 && zero.Popped == Lodger.PopStyle.Slow && Lodger.StyleFor(tonight) == Lodger.PopStyle.Slow,
            $"he rose slowly out of the far half ({zero.Popped}: Night 3's way up)");

        // ---------- his verdict, and the ask ----------
        yield return Until(() => Barks.ScenePlaying, 3f, "his scene began");
        Check(zero.Tonight == LodgerStory.Tonight.Ask && zero.Verdict == LodgerStory.VerdictQuiet,
            $"tonight: {zero.Tonight} (expected Ask); his verdict {zero.Verdict} (the officer asked on Day 3, Ace said nothing)");
        var said = new List<string>();
        var chips = new List<string>();
        int answered = 0, warmth = ledger.Warmth;
        bool parkingBefore = saves.Notebook.Knows("lodger.page.parking");
        float sceneStart = Time.realtimeSinceStartup;
        while (Barks.ScenePlaying && Time.realtimeSinceStartup - sceneStart < 60f)
        {
            if (Barks.TryGetShown(man.Speaker, out Barks.Shown up) && (said.Count == 0 || said[said.Count - 1] != up.text)) { said.Add(up.text); chips.Add(up.icon ?? ""); }
            if (Barks.Choosing)
            {
                yield return Until(() => Barks.ChipsUp, 3f, "Ace's replies come up");
                yield return Seconds(.4f);
                if (answered == 0) yield return BothViews("02-his-ask-and-the-replies", "at the ask");
                Note($"replies: \"{Barks.ReplyText(0)}\" / \"{Barks.ReplyText(1)}\"");
                yield return Answer(0);
                answered++;
                continue;
            }
            yield return Seconds(.85f);
            if (Barks.TryGetShown(man.Speaker, out Barks.Shown again) && (said.Count == 0 || said[said.Count - 1] != again.text)) { said.Add(again.text); chips.Add(again.icon ?? ""); }
            if (!Barks.Choosing) Barks.Advance();
        }
        Note("he said: " + string.Join(" / ", said.Select(s => "\"" + s + "\"")));
        string named = lines.FindLine(favour.firstLine)?.text, where = lines.FindLine("lodger.night3.04")?.text;
        if (PadInput.IconsAvailable)
        {
            var wrong = said.Select((s, i) => (s, chip: chips[i])).Where(x => x.chip != (x.s == named ? NoteIcons.Cones : "")).ToList();
            Check(wrong.Count == 0 && chips.Contains(NoteIcons.Cones),
                $"only his line about the cones wears their chip, his other lines none ({(wrong.Count == 0 ? "all right" : string.Join("; ", wrong.Select(w => $"\"{Short(w.s)}\": \"{w.chip}\"")))})");
        }
        Check(said.Count > 0 && lines.Pool(LodgerStory.SpeakerId, LodgerStory.VerdictQuiet).Any(l => l.text == said[0]), "his first line is his verdict on the day");
        Check(said.Contains(named) && said.Contains(where) && said.IndexOf(named) < said.IndexOf(where),
            $"he asks for the cones (\"{named}\"), then says where (\"{where}\")");
        Check(answered == 1 && ledger.Warmth == warmth + 1, $"Ace answered once, warmly (+1: his warmth {ledger.Warmth})");
        Check(saves.Notebook.Knows(cones.id) && saves.Notebook.Find(cones.id).text == cones.notebookMention && saves.Notebook.Find(cones.id).who == LodgerStory.PagesWho,
            $"the notebook learned where the cones are, his word, filed under him (\"{saves.Notebook.Find(cones.id)?.text}\")");
        Check(!parkingBefore && saves.Notebook.Knows("lodger.page.parking") && saves.Notebook.Find("lodger.page.parking").source == Notebook.Sources.Inherited,
            "a save from before the cones got the parking page at their ask, in his hand (the lead's call 7)");
        Check(ledger.AskedOn == tonight && LodgerStory.Errand(ledger) == cones.id, "asked tonight: the cones are Ace's errand");
        yield return Until(() => zero.Now == NightZero.Step.Done && !NightZero.Pending, 3f, "his scene is over");
        Check(!NightWalk.Instance.ClockHeld, "the night's clock runs");
        yield return Until(() => man.Hidden && set.LidOpen(set.farLid) < .01f, 3f, "his say done, he ducks back into the dumpster and the lid drops");
        yield return Seconds(1f);
        Check(NoteShowing().Contains("wrote down where") && NoteShowing().Contains("See notes") && !NoteShowing().Contains(StreetNames.Name(LodgerStory.GraceStreet)),
            $"the note says Ace wrote down where the cones are, and names no place (\"{Short(NoteShowing())}\")");
        yield return NowLine(LodgerStory.SeeNotes(favour), "the Now line names the errand and points at the notebook", NightCycle.NotebookKeyIcon);
        Check(guide.NowText == "The cones: see notes", $"...in the favour's words (\"{Short(guide.NowText)}\")");
        yield return SeeNotesInBothViews(favour);
        yield return ThePage(cones);
        NightPointer pointer = NightPointer.Instance;
        Vector3 aimed = Vector3.zero;
        NoteStage stage = NoteStage.None;
        string aimedAt = "";
        bool aims = pointer != null && pointer.Where(out aimed, out stage, out aimedAt);
        Check(aims && stage == NoteStage.ToTake && Flat(aimed - trophy.transform.position).magnitude < .1f,
            $"the night's pointer aims at the stack ({(aims ? $"{stage}, {aimedAt}, {Flat(aimed - trophy.transform.position).magnitude:0.00} m from it" : "no pointer, or nothing to aim at")})");

        // ---------- to the works ----------
        Vector3 stack = trophy.transform.position;
        Vector3 approach = new Vector3(stack.x, 0f, stack.z) + Vector3.forward * OutOfReach;
        markMost = 0f;
        yield return Walk(new List<Vector3>
        {
            new Vector3(set.binSpot.position.x, 0f, BackStreet), new Vector3(WestStreet, 0f, BackStreet), new Vector3(WestStreet, 0f, approach.z), approach,
        }, new List<float> { .8f, .9f, .6f, .35f }, "along Back Street and down West Street toward the south works");
        string take = "Take " + cones.name;
        yield return Seconds(.3f);
        float far = Flat(movement.transform.position - stack).magnitude;
        Check(interactor.Focused != trophy && interactor.CurrentPrompt != take,
            $"{far:0.0} m up the street from the stack nothing offers it (the prompt \"{interactor.CurrentPrompt}\"): in reach only");
        yield return Walk(new List<Vector3> { new Vector3(stack.x, 0f, stack.z) + Vector3.forward * InReach }, new List<float> { .2f }, "up to the stack");
        yield return Until(() => interactor.CurrentPrompt == take, 3f, $"at the stack the prompt reads \"{take}\" (Ace knows them from his ask)");
        int worksBefore = WorksCones(trophy);
        yield return BothViews("03-the-works-with-the-stack", "at the works");
        Press();
        yield return null;
        yield return null;
        Check(trophy.Taken && ledger.HasTrophy(cones.id) && !trophy.visual.activeSelf, "E took them: Ace's deed, gone from the works");
        Check(NightCarry.Current != null && NightCarry.Current.HeldId == cones.id && shelf.Showing == 0, "in Ace's hand, for him, not on the shelf");
        int worksAfter = WorksCones(trophy);
        Check(worksBefore == 3 && worksAfter == 3, $"the works' own three cones still stand ({worksBefore}, then {worksAfter})");
        NightDeedData deed = ledger.Deeds.FirstOrDefault(d => d.thing == cones.id);
        Check(deed != null && deed.owner == "" && deed.night == tonight, "the deed has no owner (nobody will come in about it)");
        Check(saves.Notebook.Find(cones.id + ".taken")?.text == cones.notebookTakenFor && saves.Notebook.Find(cones.id + ".taken")?.who == LodgerStory.PagesWho,
            "the notebook says who they were for, filed under him");
        yield return NowLine("Bring the cones to the man at the bins", "the Now line says to bring them to the man", NoteIcons.Bins);
        Check(!NoteShowing().Contains("to the man at the bins"), $"...said once: no note repeats it (the note now: \"{Short(NoteShowing())}\")");
        string aceLine = lines.FindLine(favour.aceLine)?.text ?? "?";
        Check(Barks.TryGetShown(movement.transform, out Barks.Shown mine) && mine.text == aceLine, $"Ace mutters \"{aceLine}\"");
        yield return Seconds(.6f);
        yield return BothViews("04-the-cones-in-hand", "with the cones in hand");

        // ---------- her stoop, the cones in hand ----------
        yield return Until(() => GraceHouse.Instance != null && GraceHouse.Instance.cell && GraceHouse.Instance.door != null, 3f,
            "her house is in the session (GraceHomeLab), with its street door");
        GraceHouse house = GraceHouse.Instance;
        if (house == null || house.door == null) yield break;
        GraceAtHome atHome = GraceAtHome.Instance;
        yield return PastHerWindow(atHome, tonight);
        Vector3 stoop = Ground(house.door.DoorwayPoint + house.door.Outward * 1.0f);
        yield return Walk(new List<Vector3> { new Vector3(WestStreet, 0f, stoop.z), stoop }, new List<float> { .5f, .25f },
            "up West Street to Grace's stoop, the cones in hand");
        yield return Walk(Street(house, (OnHerStep.x, OnHerStep.y)), new List<float> { .2f }, "up onto her step, to her door");
        yield return null;
        Check(NightCarry.Current != null && NightCarry.Current.Holding && house.AceOnStoop && !house.DoorPromptShown && interactor.CurrentPrompt != house.DoorPrompt,
            $"on her stoop with the cones in hand the way in isn't offered (on the stoop: {house.AceOnStoop}; the prompt: \"{interactor.CurrentPrompt}\")");
        string handsFull = LodgerStory.Door(favour, cones.name);
        yield return Until(() => house.DoorLine == handsFull, 4f, $"her door says why: \"{handsFull}\" (it said \"{house.DoorLine}\")");
        Check(handsFull == "Hands full: the cones go to the man first.", $"...in the cones' own words (\"{handsFull}\")");
        yield return Until(() => NoteShowing() == handsFull, 12f, "...a note on screen, after any note already up");
        yield return BothViews("05-hands-full-at-her-door", "on her stoop with hands full");
        NoiseRings rings = NightWalk.Instance != null ? NightWalk.Instance.Rings : null;
        int ringsShown = rings != null ? rings.ShownByKind.Sum() : 0;
        Check(ringsShown == 0, $"no noise ring on the street tonight: the bins, the works, her stoop ({(rings != null ? rings.Describe() : "no rings tonight")})");
        if (atHome != null && atHome.NightOn)
            Check(markMost < GraceNight.Third && atHome.Catches == 0,
                $"her mark stayed under a third all the way, at the works and on her stoop (at most {markMost:0.00}; caught {atHome.Catches}; {atHome.Doing})");
        else Note("Grace isn't at home in this scene (no GraceAtHome): her mark isn't measured");

        // ---------- back to the bins, and the return ----------
        yield return Walk(new List<Vector3>
        {
            new Vector3(WestStreet, 0f, stoop.z), new Vector3(WestStreet, 0f, BackStreet), new Vector3(set.giveSpot.position.x, 0f, BackStreet), set.giveSpot.position,
        }, new List<float> { .6f, .9f, .6f, .25f }, "back up West Street and along Back Street to his half of the dumpster");
        string give = "Give him " + cones.name;
        yield return Until(() => interactor.CurrentPrompt == give, 3f, $"at his half the prompt reads \"{give}\"");
        Check(man.Up && man.PoppedFor > 0f, $"he popped up as Ace came back with the cones, {man.PoppedFor:0.0} m from his half");
        warmth = ledger.Warmth;
        Press();
        yield return Until(() => Barks.ScenePlaying && man.Returning, 2f, "E: the return began");
        int mostCones = 0, conesWhenSet = -1;
        bool replied = false, conesPhoto = false;
        var saidBack = new List<string>();
        float returnStart = Time.realtimeSinceStartup;
        while (Barks.ScenePlaying && Time.realtimeSinceStartup - returnStart < 60f)
        {
            mostCones = Mathf.Max(mostCones, man.ConesOut);
            if (Barks.TryGetShown(man.Speaker, out Barks.Shown up) && (saidBack.Count == 0 || saidBack[saidBack.Count - 1] != up.text)) saidBack.Add(up.text);
            if (Barks.Choosing)
            {
                yield return Until(() => Barks.ChipsUp, 3f, "the return's replies come up");
                Check(NightCarry.Current == null || !NightCarry.Current.Holding, "he took them: Ace's hand is empty");
                Check(ledger.HasGiven(cones.id) && man.ConesOut == 0, "they're his, and his line stands empty (he sets them out on his line)");
                yield return Seconds(.3f);
                if (!replied) yield return BothViews("06-the-return", "at the return");
                yield return Answer(0);
                replied = true;
                continue;
            }
            yield return Seconds(1.4f);
            mostCones = Mathf.Max(mostCones, man.ConesOut);
            if (Barks.TryGetShown(man.Speaker, out Barks.Shown again) && (saidBack.Count == 0 || saidBack[saidBack.Count - 1] != again.text)) saidBack.Add(again.text);
            if (!conesPhoto && man.ConesOut == 2) { conesPhoto = true; yield return Photo("07-two-cones-on-his-line"); }
            if (conesWhenSet < 0 && saidBack.Contains(lines.FindLine(favour.sets)?.text)) conesWhenSet = man.ConesOut;
            if (!Barks.Choosing) Barks.Advance();
        }
        yield return Until(() => !man.Returning, 3f, "the return ended");
        Note("he said: " + string.Join(" / ", saidBack.Select(s => "\"" + s + "\"")));
        string management = lines.FindLine(favour.sets)?.text;
        Check(management == "They're not police. Worse. Management." && saidBack.Contains(management),
            $"as he sets them down: \"{management}\"");
        Check(replied && ledger.Warmth == warmth + 1, $"Ace answered once, warmly (+1: his warmth {ledger.Warmth})");
        Check(mostCones == 2 && man.ConesOut == 2, $"he set two cones out on his line ({mostCones}; {conesWhenSet} out when his line was up)");
        Check(ledger.Knows(LodgerStory.Routines) && LessonMoment.LastShown == LodgerStory.Routines && LessonMoment.LastOnCard,
            $"he taught Ace Routines, on the lesson card (\"{LodgerStory.FindLesson(LodgerStory.Routines)?.card}\")");
        foreach (NotebookFactData fact in LodgerStory.LessonFacts(LodgerStory.Routines))
        {
            NotebookFactData kept = saves.Notebook.Find(fact.id);
            Check(kept != null && kept.text == fact.text && kept.source == Notebook.Sources.Inherited,
                $"...and the notebook has her hours from her plan: \"{StreetNames.Resolve(fact.text)}\"");
        }
        NotebookFactData page = LodgerStory.PageFor(cones.id, NightZero.InTheGame);
        Check(page != null && saves.Notebook.Knows(page.id), $"his page: \"{(page != null ? StreetNames.Resolve(page.text) : "none")}\"");
        Check(ledger.Favour == "" && LodgerStory.Errand(ledger) == "", "no favour left (the next isn't written yet)");
        yield return Until(() => man.Hidden, 4f, "a moment after the return he's back in the bin, the lid shut");
        yield return Seconds(.4f);
        Check(set.cornerCones.activeInHierarchy && man.ConesOut == 2, "his corner: the two cones stand on his line");
        yield return BothViews("08-his-corner-with-the-cones", "his corner");

        // ---------- calling it a night; Day 4 ----------
        yield return Walk(new List<Vector3> { new Vector3(6.25f, 0f, 20.2f), set.outsideDoor.position }, new List<float> { .35f, .3f }, "to the back door");
        yield return Until(() => interactor.CurrentPrompt == "Call it a night", 3f, "at the back door the prompt reads \"Call it a night\"");
        Press();
        yield return Until(() => NightCycle.Instance.Now == NightCycle.Phase.Day && DayClock.Instance.Day == 4 && !DayClock.Instance.DayOver, 15f,
            "E called it a night: Day 4 opened");
        if (!lastWait) yield break;
        Check(ledger.Nights == 3 && ledger.HasGiven(cones.id) && ledger.Knows(LodgerStory.Routines) && ledger.Skips == 0 && !ledger.VisitDue(4) && !ledger.MessDue(4),
            $"the night's record: three nights, the cones given, Routines, no skip and nothing due (warmth {ledger.Warmth})");
        Check(shelf.Showing == 0 && !set.cornerCones.activeSelf && (!trophy.gameObject.activeInHierarchy || !trophy.visual.activeSelf),
            "by day: nothing on Ace's shelf, his corner put away, nothing by the works");
        SaveData disk = null;
        try { disk = SaveCheckpointStorage.Read(Path.Combine(Application.persistentDataPath, CafeLab.SaveFileName)); }
        catch (Exception e) { Note("could not read the lab save: " + e.Message); }
        Check(disk != null && disk.day == 4 && disk.night.given.Contains(cones.id) && disk.night.lessons.Contains(LodgerStory.Routines) && disk.night.favour == ""
              && disk.night.deeds.Any(d => d.thing == cones.id && d.owner == "")
              && new[] { LodgerStory.WindowFactId, LodgerStory.WaterFactId, "lodger.page.works", "lodger.page.parking", cones.id, cones.id + ".taken" }
                  .All(id => disk.notebook.Any(f => f != null && f.id == id)),
            "Day 4's save has it all (the cones given, Routines and her hours, the works' page, the parking page, no favour, a deed with no owner)");
        Check(quest != null && quest.steps.Length == 3 && quest.steps.All(s => Quests.Count(s) >= s.target),
            $"the man's favours' quest: 3 of 3 ({(quest != null ? string.Join(", ", quest.steps.Select(s => $"{s.words} {Quests.Count(s)}/{s.target}")) : "none")})");
        var people = NotebookRecap.People(saves.Notebook);
        Check(people.All(p => !string.IsNullOrWhiteSpace(p.who) && !string.IsNullOrWhiteSpace(p.name)),
            $"the phone's Notes: nobody without a name ({string.Join(", ", people.Select(p => $"\"{p.name}\""))})");
        yield return Seconds(2.2f);
        yield return BothViews("09-day-4-morning", "Day 4's morning");
        // Nobody comes in about the cones: a morning's first half minute, watched.
        float watchFrom = Time.realtimeSinceStartup;
        bool aboutCones = false;
        while (Time.realtimeSinceStartup - watchFrom < 30f)
        {
            if (MorningFace.Last != null && MorningFace.Last.Thing == cones) aboutCones = true;
            yield return null;
        }
        Check(!aboutCones && !ledger.OwnersDue(4).Contains("") && ledger.Unfaced("", 4) == null,
            "nobody comes in about the cones on Day 4 (30 s of the morning watched; nobody due about them)");
        report.AppendLine();
        report.AppendLine("The night's ledger now: " + JsonUtility.ToJson(ledger.Snapshot()));
    }

    // Her street front's old plan metres, laid out from her street door (GraceAtHome.FromTheOldPlan, GraceHouse.Street): on her step,
    // pressed to her door (the careful player's place: behind the window's jamb and the pier from the glass; the Night 2 check's).
    static readonly Vector2 OnHerStep = new Vector2(1.11f, 4.78f);

    // A careful player lets her window watch pass before walking up to her door with the cones (the Night 2 check waits her out at
    // her door; tonight Ace has no reason to be there while she's at the glass): the watch is her plan walked (GraceNight.WindowWatches,
    // at the night's own speed), never a number of the check's own. Ace waits where he is, down the street at the works.
    IEnumerator PastHerWindow(GraceAtHome atHome, int tonight)
    {
        NightWalk walk = NightWalk.Instance;
        if (atHome == null || !atHome.NightOn || walk == null) { Note("Grace isn't at home in this scene: no window watch to let pass"); yield break; }
        float secondsAnHour = 1f / Mathf.Max(1e-4f, walk.HoursPerSecond);
        var watches = GraceNight.WindowWatches(GraceNight.For(tonight), secondsAnHour, atHome.walkSpeed, atHome.stairsSpeed, atHome.windowSeconds);
        // The walk up to her step and the checks there: about 40 s of the night.
        float ahead = 40f / secondsAnHour, margin = 15f / secondsAnHour;
        foreach (var w in watches)
        {
            float now = walk.Hour;
            if (now > w.to + margin || now + ahead < w.from - margin) continue;
            Note($"her window watch is {GraceNight.Clock(w.from)}-{GraceNight.Clock(w.to)} and it is {GraceNight.Clock(now)}: Ace waits by the works until it has passed");
            float limit = Time.realtimeSinceStartup + 90f;
            while (walk.Hour <= w.to + margin && Time.realtimeSinceStartup < limit)
            {
                markMost = Mathf.Max(markMost, atHome.Mark);
                yield return null;
            }
        }
        Note($"on to her stoop at {GraceNight.Clock(walk.Hour)} (her watch(es): {string.Join(", ", watches.Select(w => GraceNight.Clock(w.from) + "-" + GraceNight.Clock(w.to)))}; she is {atHome.Doing})");
    }

    // The works' own cones near the stack, standing and drawn (the stack's own two are its; NightEdges names theirs as the model).
    static int WorksCones(NightTrophy trophy)
    {
        var cones = new HashSet<Transform>();   // a cone counts once, however many renderers (or levels of detail) it draws with
        foreach (Renderer r in FindObjectsByType<Renderer>(FindObjectsInactive.Exclude))
        {
            if (r == null || !r.enabled || r.transform.IsChildOf(trophy.transform)) continue;
            Transform t = r.transform;
            while (t != null && !t.name.StartsWith(ConeModel, StringComparison.Ordinal)) t = t.parent;
            if (t == null || t.parent == null || !t.parent.name.StartsWith("1 - West street, south end", StringComparison.Ordinal)) continue;
            cones.Add(t);
        }
        return cones.Count;
    }

    // ---------- the page, opened: the cones, then the road works ----------

    IEnumerator ThePage(NightThing cones)
    {
        NightNotebook page = NightWalk.Instance != null ? NightWalk.Instance.NotebookPage : null;
        if (page == null) { Check(false, "the night has its notebook page (NightWalk.NotebookPage)"); yield break; }
        page.Show(true);
        yield return null;
        yield return null;
        NightNotebook.Shown top = page.Visible.Count > 0 ? page.Visible[0] : null;
        NightNotebook.Shown at = page.Visible.Count > 1 ? page.Visible[1] : null;
        if (PadInput.IconsAvailable)
            Check(page.Open && top != null && top.entry.now && top.entry.key == NoteSubjects.Cones && top.chip == NoteIcons.Cones && page.TonightChip == NoteIcons.Cones
                  && NightCycle.NowIcon == NightCycle.NotebookKeyIcon,
                $"the notebook page, opened: tonight's first entry is the cones ({top?.entry.key}), wearing their chip ({page.TonightChip}); the Now line wears the notebook's key");
        else
            Check(page.Open && top != null && top.entry.now && top.entry.key == NoteSubjects.Cones, $"the notebook page, opened: tonight's first entry is the cones ({top?.entry.key})");
        Check(top != null && NightNotebook.Shown.Words(top.title) == "The cones" && NightNotebook.Shown.Words(top.line).StartsWith("The cones", StringComparison.Ordinal),
            $"...titled \"{NightNotebook.Shown.Words(top?.title)}\": \"{NightNotebook.Shown.Words(top?.line)}\"");
        NoteSubjects.Errand errand = NoteSubjects.FindErrand(cones.id);
        string whereLine = errand != null ? StreetNames.Resolve(errand.where) : "?";
        Check(at != null && at.entry.now && at.entry.key == NoteSubjects.Works && NightNotebook.Shown.Words(at.title) == "The road works"
              && NightNotebook.Shown.Words(at.line) == whereLine,
            $"...then where: \"{NightNotebook.Shown.Words(at?.title)}\", \"{NightNotebook.Shown.Words(at?.line)}\"");
        yield return BothViews("02b-notebook-the-cones-then-the-works", "the notebook's page", keepOpen: page);
        page.Show(false);
        yield return null;
        Check(!page.Open, "...and closed again");
    }

    // The Now line points at the notebook from above and in first person alike (the Night 2 check's way, without its pad leg: Night 2 proves it).
    IEnumerator SeeNotesInBothViews(LodgerStory.Favour favour)
    {
        string words = LodgerStory.SeeNotes(favour), key = NightCycle.NotebookKeyIcon;
        if (view == null || guide == null) { Check(false, "the Now line in both views (no view or no guide in the scene)"); yield break; }
        foreach (bool firstPerson in new[] { false, true })
        {
            if (view.FirstPersonSelected != firstPerson) view.SetFirstPerson(firstPerson);
            yield return Seconds(1.2f);
            string how = firstPerson ? "in first person" : "from above";
            Check(view.FirstPersonSelected == firstPerson && guide.CardShowing && guide.NightLine && guide.NowText == words
                  && (!PadInput.IconsAvailable || key.Length > 0 && guide.NowChip == key),
                $"{how}: the Now line reads \"{Short(guide.NowText)}\", the notebook's key first ({guide.NowChip})");
        }
        if (view.FirstPersonSelected) { view.SetFirstPerson(false); yield return Seconds(1f); }
    }

    // A photo from above (the overhead view, as the game is), then in first person if the game lets the view change there (as V
    // does), then back. Where the game doesn't let it (a station, an overlay), it says so: a player couldn't either.
    IEnumerator BothViews(string name, string where, NightNotebook keepOpen = null)
    {
        if (view.FirstPersonSelected) { view.SetFirstPerson(false); yield return Seconds(.9f); }
        yield return Photo(name + "-a-from-above");
        if (!view.CanChangeView || !view.SetFirstPerson(true))
        {
            Note($"{where}: the view can't change here (as for a player), so no first-person photo");
            yield break;
        }
        yield return Seconds(1f);
        if (keepOpen != null && !keepOpen.Open) keepOpen.Show(true);
        Check(view.FirstPersonSelected, $"{where}: in first person too");
        yield return Photo(name + "-b-first-person");
        view.SetFirstPerson(false);
        yield return Seconds(.9f);
    }

    // ---------- driving Ace (the Night 2 check's) ----------

    void Press() => movement.SendMessage("OnInteract", SendMessageOptions.DontRequireReceiver);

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

    static IEnumerator PressKey(Key key)
    {
        InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState(key));
        yield return null;
        yield return null;
        InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState());
        yield return null;
    }

    // The Now line (DayOneGuideUI, top left) says this, within its budget, at the line's size.
    IEnumerator NowLine(string words, string what, string icon = null)
    {
        if (guide == null) { Check(false, what + " (no guide in the scene)"); yield break; }
        yield return Until(() => guide.CardShowing && guide.NightLine && guide.NowText.StartsWith(words, StringComparison.Ordinal), 4f, $"{what}: \"{words}\"");
        if (!lastWait) { Note($"the Now line reads \"{Short(guide.NowText)}\""); yield break; }
        string stepWords = guide.NowText.Split(new[] { " · " }, StringSplitOptions.None)[0];
        Check(!WordBudget.Over(stepWords, WordBudget.NowLine) && Mathf.Abs(guide.LineSize - DayOneGuideUI.CompactSize) < .01f,
            $"...within the Now line's budget, at {guide.LineSize:0} px ({WordBudget.Report(stepWords, WordBudget.NowLine)})");
        if (icon != null && PadInput.IconsAvailable)
            Check(guide.NowChip == icon && NightCycle.NowIcon == icon && guide.CardText.StartsWith(NoteIcons.Tag(icon), StringComparison.Ordinal)
                  && NoteIcons.Tag(icon).Length > 0 && !NoteIcons.HasIcon(guide.NowText.Split(new[] { " · " }, StringSplitOptions.None)[0]),
                $"...with its chip first: {icon} (drawn: \"{guide.NowChip}\"; the night's: \"{NightCycle.NowIcon}\")");
    }

    static List<Vector3> Street(GraceHouse house, params (float X, float Y)[] oldStops) =>
        oldStops.Select(s => { Vector3 p = GraceAtHome.FromTheOldPlan(s.X, s.Y); return house.Street(p.x, p.y); }).ToList();

    static Vector3 Ground(Vector3 at)
    {
        if (Physics.Raycast(at + Vector3.up * 2f, Vector3.down, out RaycastHit hit, 4f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            at.y = hit.point.y;
        return at;
    }

    IEnumerator Walk(List<Vector3> points, List<float> radii, string what)
    {
        int stuck = 0;
        for (int i = 0; i < points.Count; i++)
        {
            Vector3 target = points[i];
            float radius = radii[Mathf.Min(i, radii.Count - 1)];
            float deadline = Time.realtimeSinceStartup + 30f;
            float checkAt = Time.realtimeSinceStartup + 1.5f;
            Vector3 checkFrom = movement.transform.position;
            bool gotStuck = false;
            while (true)
            {
                if (GraceAtHome.Instance != null) markMost = Mathf.Max(markMost, GraceAtHome.Instance.Mark);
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

    // ---------- waiting, photos and the report ----------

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

    IEnumerator Photo(string name)
    {
        yield return new WaitForEndOfFrame();
        Texture2D shot = ScreenCapture.CaptureScreenshotAsTexture();
        ReviewScreen.Scan(shot, folder, name);   // Review 2: the words in this photo, measured (reads the shot only; never throws)
        photos++;
        File.WriteAllBytes(Path.Combine(folder, name + ".jpg"), shot.EncodeToJPG(88));
        Destroy(shot);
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
        if (movement != null) { movement.ScriptedInput = null; movement.ScriptedSneak = null; }
        // The lab rule (1 Nov 2026): a warning or an error logged while the check ran fails it (LabConsole; the engine's notes pass).
        if (console != null)
        {
            Check(console.Clean, console.Verdict());
            foreach (string line in console.Lines()) Note("console: " + line);
        }
        report.AppendLine();
        if (NightCycle.Instance != null) report.AppendLine(NightCycle.Instance.Describe());
        if (LodgerDay.Instance != null) report.AppendLine(LodgerDay.Instance.Describe());
        report.AppendLine($"{checks} checks, {failures} failed; {photos} photos; {Time.realtimeSinceStartup - started:0} s.");
        string text = report.ToString();
        try { File.WriteAllText(Path.Combine(folder, "report.txt"), text); }
        catch (Exception e) { Debug.LogWarning("[Night 3 check] Could not write the report: " + e.Message); }
        if (failures == 0) Debug.Log($"[Night 3 check] All {checks} checks passed. {folder}\n{text}");
        else Debug.LogError($"[Night 3 check] {failures} of {checks} checks FAILED. {folder}\n{text}");
        Destroy(gameObject);
    }

    // The lab rule (1 Nov 2026, LabConsole): every warning and error logged while the check runs is heard, from the start.
    LabConsole console;
    void OnEnable() { if (console == null) console = new LabConsole("[Night 3 check]"); }

    void OnDestroy()
    {
        if (movement != null) { movement.ScriptedInput = null; movement.ScriptedSneak = null; }
        if (console != null) { console.Dispose(); console = null; }
    }
}
