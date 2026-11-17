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
// NIGHT 2 CHECK: THE BINS EVERY NIGHT, GRACE'S CUPS, THE RETURN, THE MORNING, THE OFFICER, AND STALLING, DRIVEN
// (a lab session only: Fixit Fidget > Night > Night 2 - Play check ...; claude/session-3-favours-stalling-officer.md)
//
// From Day 2's recap of a made-up save after Night 1 (NightTwoSteps.DayTwoRecap: the man met, Barnaby given, Nerve,
// Grace's morning held, the officer in for a coffee on Day 1):
//   * Cups (the main check):
//       1. "Close up for the night": Ace inside the back door with the bag, the clock waiting, the man out of sight in the
//          dumpster (since 6 Oct he pops up when the bag goes in: on Night 2, the peek over the rim);
//       2. "Take the bins out", "Bin it": the near lid, the bag in; his verdict on the day (a straight face held) and the
//          ask for the cups (warm: he says why); Ace answers (+1); the notebook learns where the cups are; the clock runs;
//       3. Grace's house: the cups can't be taken from behind her kitchen wall; she's home (chunk C), so Ace waits on her
//          stoop until she's asleep, and sneaks in; at the worktop, "Take the reunion cups": in hand, the notebook says who
//          for, Ace's line; she sleeps through it;
//       4. back at the bins, "Give him the reunion cups": the return (Ace answers, +1), four cups set out on the crate one
//          by one, Soft feet learned (no page: her photos aren't in the game yet); calling it a night at the back door;
//       5. Day 3: the save has it all; Grace comes in first about her cups (with Nerve the green is wider), and Ace keeps
//          a straight face; the officer comes in, orders, and after his order asks about the man: "Say nothing", held.
//   * Visit (one skip): the ask, then calling it a night without the cups: a skip. On Day 3 he comes into the café at
//     opening on foot in his own look, takes a table, says one line when Ace is near, and sits until about 1:30 PM.
//   * Note (the third skip; playtest 3): he has asked twice before: tonight he asks again, colder (no reply); calling it
//     a night is the third skip. Day 3 opens with his mess (a dirty cup on every seat; a table cleared in Builder J's two
//     trips, its cups to the return tray, then a wipe), his planted one-star review in the day, his note on the counter (and
//     in the notebook), his table, and the officer coming in for his word, a harder question. The cups are still what he wants.
// A photo at each step and report.txt go to Logs/Night/night-two-check-<mode>-<time>/. Nothing is saved in the scene;
// the lab save is the only file written (by the game).
// 26 Oct 2026 (Icons 2), Cups: after his ask the real notebook page is opened: tonight's entry wears the Now line's chip,
// the cups, first in its line (photo 04c-notebook-the-cups); then closed. Two checks more.
// 2 Nov 2026 (Round 2, his D10: "After Night 1 the addresses live only in the notebook; the Now line points at it"). Night 2 is
// the first such night. After his ask (every mode) the note says Ace wrote down where and names no place; Cups: the Now line is
// "Grace's cups: see notes" with the notebook's key as its icon (no nudge, no place, no hour), from above and in first person
// (photos 04d, 04e), and with a pad in hand the pad's notebook button instead of N (04f, a virtual pad); the page, opened, holds
// where (its second tonight entry is her house, titled "12 West Street", with where in it), its first entry still wearing the
// cups' chip while the line wears the key.
// 7 Nov 2026 (Round 4: his n7 pick a, the errand inside in three beats, "two or three minutes" once you know the house; a7, the
// scare; n9 a, who knows about Grace; D13 A, the meter rebalanced around Nerve, four colours as colours only). Cups:
//   * at the night's start the Nerve card (Builder J's LessonCard, through LessonMoment): found in the photo by its bar's
//     inks, its green growing to more than twice its width (02b, 02c);
//   * Day 2 gave Ace two clues (NightTwoSteps.DayTwoRecap): her neighbour Walter's word on where her good cups are and her
//     own evening; after his ask the page's line for her house is the spot ("Kitchen cupboard, top shelf. After her bedtime.");
//   * beat 1: at night the cups are in her kitchen's wall cupboard (GraceHouse.CupsShelf), inside it, the box off her worktop;
//     from her hall by the kitchen's door nothing marks or offers them (E's reach is about 2 m), at her cupboard "Take the reunion cups";
//   * beat 2: the scare (Ace's first: the save has had none): a moment after the take the creak, her lamp, the landing light and
//     her hall lights on, her steps down two treads of her upper flight; the Now line says "Hold still."; Ace holds still at her
//     cupboard, she never knows, and the lights go off 8-11.5 s after the creak (06c, 06d); then out of her door, she back in bed;
// 16 Nov 2026 (her new house: claude/grace-house-kitpass-design-2026-11-16.md, QA's read and the lead's calls): her house is a set of
//   its own off the street. Her stoop and her street front are as they were (the window probe's places through
//   GraceAtHome.FromTheOldPlan, her eye on the street WindowEyeNow); Ace goes in by E and the blink, down her hall to her kitchen
//   (the plan's way for him), and out through her front door by the blink; her "Hm?" and her mark at the probe are on screen at her
//   street window (QA's B2); her stoop is calm (QA's M1); the errand's band re-measured for this house (its sums in the report).
//   * the three beats' times (in the night's own seconds), and from her stoop to out of her door within two or three minutes;
//   * Day 3: the first meter with Nerve grows its green before the needle runs (drawn and photographed: the green's pixels
//     more than double), the four colours drawn across the bar in order (red, orange, yellow, green and out again, found in
//     the photo's pixels), the result's word in its band's colour;
//   * Visit: a mark over the table he takes (Juice), gone when he leaves. Note: his mess's badges counted without it.
// ---------------------------------------------------------------------------
public sealed class NightTwoCheck : MonoBehaviour
{
    public const string PendingKey = "FixitFidget.NightTwo.Check";
    public enum Mode { Cups = 1, Visit = 2, Note = 3 }

    public Mode mode = Mode.Cups;
    public string folder;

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
    NightLines lines;

#if UNITY_EDITOR
    // Asked for by the editor (NightTwoSteps) for this lab Play session: start once the scene is up.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void StartFromTheEditor()
    {
        int asked = PlayerPrefs.GetInt(PendingKey, 0);
        if (asked == 0) return;
        PlayerPrefs.DeleteKey(PendingKey);
        PlayerPrefs.Save();
        if (!CafeLab.Active)
        {
            Debug.LogWarning("[Night 2 check] The check was asked for outside a lab session; it only runs in the lab.");
            return;
        }
        var go = new GameObject("Night 2 check (this Play session only)");
        var check = go.AddComponent<NightTwoCheck>();
        check.mode = asked == (int)Mode.Visit ? Mode.Visit : asked == (int)Mode.Note ? Mode.Note : Mode.Cups;
        check.folder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Logs", "Night",
            $"night-two-check-{check.mode.ToString().ToLowerInvariant()}-{DateTime.Now:yyyy-MM-dd_HHmmss}"));
    }
#endif

    IEnumerator Start()
    {
        started = Time.realtimeSinceStartup;
        if (string.IsNullOrEmpty(folder))
            folder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Logs", "Night", $"night-two-check-{DateTime.Now:yyyy-MM-dd_HHmmss}"));
        Directory.CreateDirectory(folder);
        report.AppendLine($"Night 2 - play check ({mode}), lab session");
        report.AppendLine(DateTime.Now.ToString("yyyy-MM-dd HH:mm"));
        report.AppendLine();
        Debug.Log($"[Night 2 check] Running ({mode}): a few minutes. Hands off the mouse and keyboard until it reports. {folder}");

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
        // ---------- Day 2's recap ----------
        yield return Until(() => DayClock.Instance != null && DayClock.Instance.DayOver && RecapShowing(), 15f, "the lab opened on Day 2's recap");
        if (!lastWait) yield break;
        movement = FindAnyObjectByType<PlayerMovement>();
        interactor = movement != null ? movement.GetComponent<PlayerInteractor>() : null;
        view = movement != null ? movement.GetComponent<CafeViewMode>() : null;
        conversation = movement != null ? movement.GetComponent<ConversationController>() : null;
        saves = SaveManager.Instance;
        ledger = saves != null ? saves.Night : null;
        set = NightZeroSet.Instance;
        lines = NightLines.Current;
        guide = FindAnyObjectByType<DayOneGuideUI>();
        Check(movement != null && interactor != null && view != null && conversation != null && ledger != null, "Ace and the save manager are in the scene");
        Check(set != null && set.cornerCups != null && set.cornerCups.transform.childCount == 4 && set.crate != null,
            "the bins are in the scene with his crate and four cups (Bins 1, Night 2 1): " + (set != null ? set.Describe() : "none"));
        if (movement == null || ledger == null || set == null || lines == null) yield break;
        NightThing cups = NightThings.CupsOfGrace;
        LodgerStory.Favour favour = LodgerStory.FindFavour(cups.id);
        NightTrophy trophy = FindObjectsByType<NightTrophy>(FindObjectsInactive.Include).FirstOrDefault(t => t.thingId == cups.id);
        TrophyShelf shelf = FindAnyObjectByType<TrophyShelf>();
        // Her new house comes into a lab's session just after Play begins (GraceHomeLab, on the editor's EnteredPlayMode, which
        // runs after the first Update): the first frame still has her old rooms. This check opens on the recap in that very
        // frame, so it waits for her house before it takes it (16 Nov 2026: it took her old rooms, and stopped at her door).
        yield return Until(() => GraceHouse.Instance != null && GraceHouse.Instance.cell, 5f,
            "her new house is in the session (the scene's own, or a copy of its prefab: GraceHomeLab)");
        GraceHouse house = GraceHouse.Instance;
        Check(trophy != null && trophy.needsSight && trophy.visual != null && trophy.visual.activeSelf, "Grace's cups are in her kitchen, taken only in sight (Night 2 1)");
        Check(shelf != null && shelf.CopyOf(cups.id) != null, "Ace's shelf has a place for them");
        Check(house != null, "Grace's house has an inside (Break-ins 1)");
        Check(lines.FindScene(favour.ask) != null && lines.FindScene(favour.askWarm) != null && lines.FindScene(favour.returnScene) != null,
            "the Night lines have the cups' ask, its warm one and the return (Barks 1)");
        Check(ledger.MetHim && ledger.Favour == cups.id && ledger.HasGiven(NightThings.GraceGnome) && ledger.Knows(LodgerStory.Nerve) && ledger.Warmth == 2,
            $"Day 2's record: met, Barnaby given, Nerve, warmth {ledger.Warmth}; his favour now the cups");
        Check(mode == Mode.Note ? ledger.AskedOn > 0 && ledger.Skips == LodgerStory.WordAtSkips - 1 : ledger.AskedOn == 0 && ledger.Skips == 0,
            mode == Mode.Note ? $"he has asked for them before, and been let down {ledger.Skips} time(s)" : "he hasn't asked for them yet");
        CheckTheOfficerIsSetUp();
        // Round 4 (7 Nov 2026; his n9 pick a: "the clues come from Grace, her neighbour and the man"): Day 2 gave Ace two of the
        // cups' three clues, as a player who chatted would have them (NightTwoSteps.DayTwoRecap): her neighbour Walter's word on
        // where, and hers on her evening. His word (when she's out cold) comes with his ask tonight.
        NotebookFactData walterSaid = saves.Notebook.Find(NotebookEntries.GossipGraceCups), herEvening = saves.Notebook.Find(NotebookEntries.GraceEveningId);
        Check(walterSaid != null && walterSaid.text.IndexOf("top shelf", StringComparison.OrdinalIgnoreCase) >= 0 && walterSaid.source == Notebook.Sources.Overheard
              && herEvening != null && herEvening.source == Notebook.Sources.Told,
            $"Day 2's clues are in the notebook: her neighbour's (\"{walterSaid?.text}\") and her own (\"{herEvening?.text}\")");
        if (trophy == null || shelf == null || house == null) yield break;
        if (view.FirstPersonSelected) view.SetFirstPerson(false);
        yield return Photo("01-day-2-recap");

        // ---------- Night 2: the bins ----------
        RecapButton().onClick.Invoke();
        yield return Until(() => NightCycle.Instance != null && NightCycle.Instance.Now == NightCycle.Phase.Night, 12f, "the recap's button began the night");
        if (!lastWait) yield break;
        NightZero zero = NightZero.Instance;
        Lodger man = Lodger.Instance;
        Check(zero != null && !zero.First && NightZero.Pending && zero.Now == NightZero.Step.AtTheDoor, "the night opens at the bins (" + (zero != null ? zero.Describe() : "none") + ")");
        Check(man != null && man.Hidden, "he's out of sight in the dumpster, its lid shut, until the bag goes in");
        CafeArrivals arrivals = FindAnyObjectByType<CafeArrivals>();
        Check(arrivals == null || arrivals.Visiting == 0,
            $"nobody from the café is left on their way home ({(NightWalk.Instance != null ? NightWalk.Instance.SentHomeAtNightfall : 0)} sent home at nightfall)");
        if (zero == null || man == null) yield break;
        Check(Flat(movement.transform.position - set.insideDoor.position).magnitude < .3f && NightCarry.Current != null && NightCarry.Current.HeldId == NightZero.BagId,
            "Ace is just inside the back door with the bin bag");
        Check(NightWalk.Instance.ClockHeld && !NightCycle.Instance.CanCallItANight && !trophy.IsAvailable, "the clock waits, and nothing else is offered yet");
        yield return Seconds(1.6f);
        yield return Until(() => interactor.CurrentPrompt == "Take the bins out", 4f, "the prompt reads \"Take the bins out\"");
        yield return Photo("02-night-2-at-the-back-door");
        // Round 4: the Nerve card, played again here (the recap holds the world still, and the card with it).
        if (mode == Mode.Cups) yield return TheNerveCard();
        // Any door (playtest 3): out the front with the bag, the step follows Ace; back in, the back door is the way again.
        Vector3 insideBefore = movement.transform.position;
        MoveAce(new Vector3(.12f, 0f, -2.2f));
        yield return null;
        yield return null;
        Check(zero.Now == NightZero.Step.Outside && zero.CanBinIt, "out the front door with the bag, \"Bin it\" would be offered at the dumpster");
        MoveAce(insideBefore);
        yield return null;
        yield return null;
        Check(zero.Now == NightZero.Step.AtTheDoor, "back inside, the back door is the way again");
        yield return Until(() => interactor.CurrentPrompt == "Take the bins out", 3f, "…and its prompt is back");
        Press();
        yield return Until(() => zero.Now == NightZero.Step.Outside, 3f, "E took Ace out on Back Street");
        yield return Seconds(1f);
        yield return Walk(new List<Vector3> { new Vector3(6.25f, 0f, 20.2f), set.binSpot.position }, new List<float> { .35f, .25f }, "to the dumpster's near half");
        yield return Until(() => interactor.CurrentPrompt == "Bin it", 3f, "the prompt reads \"Bin it\"");
        float nearMost = 0f;
        bool reveal = false;
        Press();
        float binned = Time.realtimeSinceStartup;
        while (zero.Now != NightZero.Step.Deal && zero.Now != NightZero.Step.Done && Time.realtimeSinceStartup - binned < 8f)
        {
            nearMost = Mathf.Max(nearMost, set.nearLid != null ? Quaternion.Angle(set.nearLid.localRotation, Quaternion.identity) : 0f);
            reveal |= set.revealCamera != null && set.revealCamera.activeSelf;
            yield return null;
        }
        Check(nearMost > 40f && !reveal, $"the near lid lifted for the bag ({nearMost:0}°), and there was no reveal this time");
        Check(man.Up && man.Pops == 1 && zero.Popped == Lodger.StyleFor(2) && set.LidOpen(set.farLid) > .99f,
            $"he popped up out of the far half, the lid up ({zero.Popped}: on Night 2 the peek over the rim)");
        Check(Time.realtimeSinceStartup - binned < 3.5f, $"he spoke {Time.realtimeSinceStartup - binned:0.0} s after the bag went in (a pop, not a reveal)");

        // ---------- his verdict, and tonight's ask ----------
        yield return Until(() => Barks.ScenePlaying, 3f, "his scene began");
        LodgerStory.Tonight expected = mode == Mode.Note ? LodgerStory.Tonight.AskAgain : LodgerStory.Tonight.Ask;
        Check(zero.Tonight == expected && zero.Verdict == LodgerStory.VerdictHeld, $"tonight: {zero.Tonight} (expected {expected}); his verdict {zero.Verdict} (Grace's morning, held)");
        var said = new List<string>();
        var chips = new List<string>();   // 26 Oct 2026 (Icons on notes): the chip each of his lines wore ("" for none)
        int answered = 0, warmth = ledger.Warmth;
        bool photographed = false;
        float sceneStart = Time.realtimeSinceStartup;
        while (Barks.ScenePlaying && Time.realtimeSinceStartup - sceneStart < 60f)
        {
            if (Barks.TryGetShown(man.Speaker, out Barks.Shown up) && (said.Count == 0 || said[said.Count - 1] != up.text)) { said.Add(up.text); chips.Add(up.icon ?? ""); }
            if (Barks.Choosing)
            {
                yield return Until(() => Barks.ChipsUp, 3f, "Ace's replies come up");
                yield return Seconds(.4f);
                if (!photographed) { photographed = true; yield return Photo("03-his-ask-and-the-replies"); }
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
        // 26 Oct 2026 (Icons on notes): his ask, and only his ask, wears the cups chip; his verdict, the cold lines and the
        // reminder are words (story and reminders, the README's rule 2).
        if (PadInput.IconsAvailable)
        {
            string ask = lines.FindLine(favour.firstLine)?.text;
            var wrong = said.Select((s, i) => (s, chip: chips[i])).Where(x => x.chip != (x.s == ask ? NoteIcons.Cups : "")).ToList();
            Check(wrong.Count == 0 && (mode == Mode.Note || chips.Contains(NoteIcons.Cups)),
                $"his ask wears the cups chip, his other lines none ({(wrong.Count == 0 ? "all right" : string.Join("; ", wrong.Select(w => $"\"{Short(w.s)}\": \"{w.chip}\"")))})");
        }
        Check(said.Count > 0 && lines.Pool(LodgerStory.SpeakerId, LodgerStory.VerdictHeld).Any(l => l.text == said[0]), "his first line is his verdict on the morning");
        if (mode == Mode.Note)
        {
            Check(answered == 0 && said.Any(s => lines.Pool(LodgerStory.SpeakerId, LodgerStory.Cold).Any(l => l.text == s))
                  && said.Contains(lines.FindLine(favour.remind)?.text), "he asks again, colder: a cold line, then what he wants (no reply)");
            Check(ledger.AskedOn == 1 && ledger.LastAsked == 2, $"asked again tonight (first asked on Night {ledger.AskedOn})");
        }
        else
        {
            Check(said.Any(s => s == lines.FindLine(favour.firstLine)?.text), "he asks for the cups");
            Check(said.Any(s => s == lines.FindLine("lodger.night2.w02")?.text), "warm (2), he says why before Ace asks");
            Check(answered == 1 && ledger.Warmth == warmth + 1, $"Ace answered once, warmly (+1: his warmth {ledger.Warmth})");
            Check(saves.Notebook.Knows(cups.id) && saves.Notebook.Find(cups.id).text == cups.notebookMention, "the notebook learned where her cups are (his word)");
            Check(ledger.AskedOn == 2 && ledger.LastAsked == 2 && LodgerStory.Errand(ledger) == cups.id, "asked tonight: the cups are Ace's errand");
        }
        yield return Until(() => zero.Now == NightZero.Step.Done && !NightZero.Pending, 3f, "his scene is over");
        Check(!NightWalk.Instance.ClockHeld, "the night's clock runs");
        yield return Until(() => man.Hidden && set.LidOpen(set.farLid) < .01f, 3f, "his say done, he ducks back into the dumpster and the lid drops");
        yield return Seconds(1f);
        // 2 Nov 2026 (Round 2, his D10: "After Night 1 the addresses live only in the notebook; the Now line points at it"): Night 2 is
        // the first night whose where lives in the notebook. The note after his ask says Ace wrote down where, and names no place
        // (Night 1's note still says where: NightZeroCheck).
        int tonight = DayClock.Instance != null ? DayClock.Instance.Day : 2;
        Check(LodgerStory.WhereInNotebook(tonight), $"Night {tonight}: where things are lives in the notebook (his D10)");
        Check(NoteShowing().Contains("wrote down where") && NoteShowing().Contains("See notes") && !NoteShowing().Contains("kitchen")
              && !NoteShowing().Contains(StreetNames.Name(LodgerStory.GraceStreet)),
            $"the note says Ace wrote down where the cups are, and names no place (\"{Short(NoteShowing())}\")");
        if (mode == Mode.Cups)
        {
            // The Now line names the errand and points at the notebook, the notebook's key as its icon, no nudge after it, no place in
            // it. Her bedtime is still her plan's (GraceNight: 1:20 on a usual night); it's on the notebook's page now ("Safest after
            // her bedtime", and her hours behind the press), and her door opens all night either way.
            yield return NowLine(LodgerStory.SeeNotes(favour), "the Now line names the errand and points at the notebook (his D10)", NightCycle.NotebookKeyIcon);
            Check(guide.NowText == LodgerStory.SeeNotes(favour) && !guide.NowText.Contains(" · ") && !guide.NowText.Contains("kitchen")
                  && !guide.NowText.Contains(StreetNames.Name(LodgerStory.GraceStreet)) && !guide.NowText.Contains(LodgerStory.Bedtime(tonight)),
                $"...and no more: no place, no hour, no second nudge (\"{Short(guide.NowText)}\")");
        }
        yield return Photo("04-after-his-ask");
        // 26 Oct 2026 (Icons 2): the real page, opened: tonight's entry wears the cups' chip, then closed. 2 Nov 2026 (his D10): the
        // Now line wears the notebook's key instead, and the page holds where they are (her house, titled with its address).
        if (mode == Mode.Cups) yield return PageMatches(NoteIcons.Cups, NightCycle.NotebookKeyIcon, "04c-notebook-the-cups");
        // 2 Nov 2026 (his D10): the Now line points at the notebook from above and in first person alike (the line is the HUD's).
        if (mode == Mode.Cups) yield return SeeNotesInBothViews(favour);

        if (mode != Mode.Cups)
        {
            yield return Stalling(man);
            yield break;
        }

        // ---------- Grace's house (16 Nov 2026: her new house, a set of its own off the street; in through her street door by the blink) ----------
        Check(house.cell && house.door != null, $"Grace's house is her new one, off the street (the cell: {house.cell}; its street door {(house.door != null ? "found" : "MISSING")})");
        if (!house.cell || house.door == null) yield break;
        Vector3 stoop = Ground(house.door.DoorwayPoint + house.door.Outward * 1.0f);
        yield return Walk(new List<Vector3>
        {
            new Vector3(set.binSpot.position.x, 0f, BackStreet), new Vector3(WestStreet, 0f, BackStreet), new Vector3(WestStreet, 0f, stoop.z), stoop,
        }, new List<float> { .8f, .9f, .6f, .35f }, "along Back Street and down West Street to Grace's stoop");
        // Round 4 (7 Nov 2026; his n7 pick a, "the thing is not in plain sight"): at nightfall her good cups go into her kitchen's wall
        // cupboard (her new house: the middle one past the cooker, GraceHouse.CupsShelf), and their box off her worktop.
        Vector3 cupsPlan = house.Plan(trophy.transform.position);
        Check(house.GoodCupsPutAway && house.BoxPutAway && Vector3.Distance(cupsPlan, house.CupsShelf) < .05f && !trophy.Taken,
            $"at night her cups are put away: her kitchen's wall cupboard (plan {cupsPlan.x:0.00}, {cupsPlan.y:0.00}, {cupsPlan.z:0.00} m up; its shelf {house.CupsShelf.x:0.00}, " +
            $"{house.CupsShelf.y:0.00}, {house.CupsShelf.z:0.00}), the box off her worktop");
        Check(InsideTheCupboard(house, trophy, out string inside), $"...inside the cupboard, out of plain sight ({inside})");
        Note("her new kitchen's cupboard hangs on her back wall, an outside wall, with her box room's boxes over it upstairs: no place within E's reach " +
             "of the cups is behind a wall, so the old trial from behind her kitchen wall has no place in her new house (that they're taken only in sight " +
             "is checked above; from her hall, out of reach, below)");
        // ---------- she's home: Ace waits pressed to her door until her lamp is off, as a careful player would ----------
        // Playtest 4's ★1 (12 Oct 2026): her eyes reach the pavement in front of her door through her front window while she stands at
        // the glass with her tea (her one watch now: 12:04-12:14), through the window's two middle lights; her step at her door is behind
        // the window's jamb and the pier. So the careful player waits pressed to her door; at her watch this check steps down a pace, as
        // a nervous player might, to measure what that costs, then steps back up before she has had a proper look.
        GraceAtHome atHome = GraceAtHome.Instance;
        // The errand at her house, in the night's own seconds (Time.time: the night's clock runs on it; a photo's long frame is not the
        // player's time): from her stoop, in at her door, the take, the landing light off, out of her door.
        float atHerStoop = Time.time, inAt = -1f, tookAt = -1f, darkAt = -1f, outAt = -1f;
        if (atHome != null && atHome.NightOn)
        {
            Check(atHome.Home && !atHome.Asleep, $"Grace is home and up ({atHome.Doing}; {atHome.LightsNow()}; from the street: {atHome.Outside()})");
            yield return Photo("04b-her-front-window-lit");
            yield return Walk(Street(house, (OnHerStep.x, OnHerStep.y)), new List<float> { .2f }, "up onto her step, pressed to her door (out of her window's sight)");
            // Playtest 1 Nov (observe-B #7): at her door while she's up, her door says so; the way in is still offered.
            yield return Until(() => house.DoorLine == GraceHouse.LightsOnLine, 3f, $"at her door while she's up it says \"{GraceHouse.LightsOnLine}\" (it said \"{house.DoorLine}\")");
            Check(house.DoorPromptShown && house.DoorPrompt == "Let yourself in" && interactor.CurrentPrompt == house.DoorPrompt,
                $"...and the way in is still offered (\"{interactor.CurrentPrompt}\"): the door opens while she's up, by design");
            int doorLinesWaiting = house.DoorLines;
            // Her lamp off and her window watch from her plan walked (GraceNight.Walk, at her pace and the night's own speed).
            NightWalk walk = NightWalk.Instance;
            float secondsAnHour = 1f / Mathf.Max(1e-4f, walk.HoursPerSecond);
            GraceNight.Step[] herPlan = GraceNight.For(tonight);
            GraceNight.Walked[] walked = GraceNight.Walk(herPlan, secondsAnHour, atHome.walkSpeed, atHome.stairsSpeed, atHome.windowSeconds);
            float lampOff = walked.Where(w => w.act == GraceNight.Act.Sleep).Select(w => w.start).DefaultIfEmpty(-1f).First();
            float arrived = walk.Hour, waitFrom = Time.time;
            float plannedWait = (lampOff - arrived) * secondsAnHour;
            var watches = GraceNight.WindowWatches(herPlan, secondsAnHour, atHome.walkSpeed, atHome.stairsSpeed, atHome.windowSeconds).Where(w => w.from > arrived).ToArray();
            Note($"at her door at {GraceNight.Clock(arrived)}; her plan: {GraceNight.Describe(herPlan)}; walked, her lamp goes off at {GraceNight.Clock(lampOff)}: " +
                 $"about {plannedWait:0} s of waiting; her window watch(es) still to come: {string.Join(", ", watches.Select(w => GraceNight.Clock(w.from) + "-" + GraceNight.Clock(w.to)))}");
            bool frontDark = false, probed = false, atWindowBefore = false;
            float frontDarkAfter = -1f, markAtHerDoor = 0f;
            var pauses = new List<string>();
            float limit = Time.realtimeSinceStartup + Mathf.Max(60f, plannedWait * 1.5f + 45f);
            while (!(atHome.Asleep && !house.LampOn(GraceAtHome.BedsideLampName)) && Time.realtimeSinceStartup < limit)
            {
                if (!frontDark && !house.LampOn(GraceAtHome.StandardLampName)) { frontDark = true; frontDarkAfter = Time.time - waitFrom; }
                if (atHome.AtTheWindow && !atWindowBefore) pauses.Add(GraceNight.Clock(walk.Hour));
                atWindowBefore = atHome.AtTheWindow;
                if (!probed && atHome.AtTheWindow && atHome.Now == GraceAtHome.Mood.Calm)
                {
                    probed = true;
                    yield return TheNervousPlayer(atHome);
                    continue;
                }
                markAtHerDoor = Mathf.Max(markAtHerDoor, atHome.Mark);
                yield return null;
            }
            Check(atHome.Asleep && !house.LampOn(GraceAtHome.BedsideLampName), $"Ace waits at her door until her lamp is off (her bedroom bay goes dark){(atHome.Asleep ? "" : $" (gave up; {atHome.Doing})")}");
            Check(house.DoorLines <= doorLinesWaiting + 2, $"...her door said it once a visit, not over and over ({house.DoorLines - doorLinesWaiting} more line(s) while he waited)");
            float waited = Time.time - waitFrom;
            Note($"her lamp went off at {GraceNight.Clock(walk.Hour)}, {waited:0} s (the night's seconds) after Ace reached her door; her front window went dark after {frontDarkAfter:0} s; " +
                 $"her glass of water at {GraceNight.Clock(GraceNight.UsualWater)} is {(GraceNight.UsualWater - walk.Hour) * secondsAnHour:0} s away");
            Check(lampOff > 0f && Mathf.Abs(waited - plannedWait) <= 4f && waited >= 60f,
                $"waiting her out costs a careful player real time: {waited:0} s (her plan walked: her lamp off at {GraceNight.Clock(lampOff)}, {plannedWait:0} s after he reached her " +
                "door; within 4 s: her walks' frames, her turns, the lamp's own 4 s in bed; at least a minute)");
            Check(watches.Length >= 1 && pauses.Count == watches.Length, $"meanwhile she stood at her front window with her tea {pauses.Count} time(s) (at {string.Join(" and ", pauses)}; " +
                                                                         $"her plan walked: {watches.Length}): the minutes the pavement in front of her door is watched");
            Check(probed && probeSeen, $"a pace back from her door while she stood at the glass, Ace was seen through her window{probeWhere}");
            Check(probed && probeHm > 0f, $"...and \"Hm?\" came {probeHm:0.00} s after she first saw him (her mark fills about {probeRate:0.00} a second there: " +
                                           $"standing still, caught in about {(probeRate > 0f ? 1f / probeRate : 0f):0.0} s)");
            Check(probed && probeTold, $"...her \"Hm?\" and her mark on screen at her street window, before Ace was held (QA's B2, the lead's call): {probeTell}");
            Check(markAtHerDoor < GraceNight.Third && atHome.Catches == 0,
                $"pressed to her door Ace was never seen from the glass, and she lost him there after the probe (her mark at most {markAtHerDoor:0.00} at her door; caught {atHome.Catches})");
            yield return Photo("04c-her-house-dark-she-is-asleep");
        }
        else Note("Grace isn't at home in this scene (no GraceAtHome): straight in");
        yield return Until(() => house.DoorPromptShown && house.DoorPrompt == "Let yourself in", 4f, "at her stoop the way in is offered");
        // Sneaking inside, as a player would with her asleep upstairs.
        movement.ScriptedSneak = true;
        house.LetAceIn();
        inAt = Time.time;
        yield return Until(() => house.door == null || house.door.IsOpen, 3f, "her street door opened");
        int blinksIn = house.BlinksIn;
        Vector3 inward = house.door.DoorwayPoint - house.door.Outward * 1.2f;
        float steerUntil = Time.realtimeSinceStartup + 10f;
        while (house.BlinksIn == blinksIn && Time.realtimeSinceStartup < steerUntil)
        {
            Steer(inward);
            yield return null;
        }
        movement.ScriptedInput = Vector2.zero;
        Check(house.BlinksIn > blinksIn, "in through her street door, sneaking: the blink takes Ace into her house");
        yield return Until(() => !NightCycle.Blinking, 3f, "the blink over");
        yield return null;
        yield return null;
        Vector3 inPlan = house.Plan(movement.transform.position);
        Check(house.InCell(movement.transform.position) && house.Viewing, $"just inside her front door in her house (plan {inPlan.x:0.00}, {inPlan.y:0.00}), the house view on");
        // ---------- beat 1, in and find (Round 4: his n7 pick a) ----------
        // Down her hall to the kitchen's door (the plan's way for Ace, "the hall to the cups"), as a player would: from there nothing marks
        // her cups or offers them (the glint and the prompt come only within E's reach, about 2 m: PlayerInteractor); the clue says where.
        string take = "Take " + cups.name;
        yield return Walk(Plan(house, (1.75f, 11.8f), (1.75f, 1.7f)), new List<float> { .3f, .25f }, "down her hall to the kitchen's door, sneaking");
        yield return Seconds(.3f);
        float fromTheHall = Vector3.Distance(movement.transform.position, trophy.transform.position);
        Check(interactor.Focused != trophy && interactor.CurrentPrompt != take,
            $"from her hall by the kitchen's door ({fromTheHall:0.0} m from them) nothing marks the cups or offers them (the prompt \"{interactor.CurrentPrompt}\"; " +
            $"in sight from here: {trophy.Seen}, out of reach)");
        yield return Photo("05a-her-hall-nothing-in-sight");
        yield return Walk(Plan(house, (3.00f, 1.70f)), new List<float> { .25f }, "into her kitchen, sneaking");
        Note($"in her kitchen's doorway ({Vector3.Distance(movement.transform.position, trophy.transform.position):0.0} m from the cups): " +
             (interactor.CurrentPrompt == take ? "the cupboard's glint and the prompt are already there" : "nothing offered yet"));
        yield return Walk(Plan(house, (5.40f, 1.35f), (6.00f, 1.25f)), new List<float> { .3f, .2f }, "to her cups' cupboard past the cooker, as her neighbour said (top shelf), sneaking");
        yield return Until(() => interactor.CurrentPrompt == take, 3f, $"at her cupboard the prompt reads \"{take}\" (Ace knows them from his ask)");
        Check(trophy.Seen, "at her cupboard's door Ace can see them (the ray reaches the door they're behind)");
        yield return Photo("05-grace-kitchen-the-cups");
        Press();
        tookAt = Time.time;
        int scaresAtTake = ledger.Scares;
        bool asleepAtTake = atHome != null && atHome.Asleep;
        yield return null;
        yield return null;
        Check(trophy.Taken && ledger.HasTrophy(cups.id) && !trophy.visual.activeSelf, "E took them: Ace's deed, gone from her cupboard");
        Check(NightCarry.Current != null && NightCarry.Current.HeldId == cups.id && shelf.Showing == 0, "in Ace's hand, for him, not on the shelf");
        Check(saves.Notebook.Find(cups.id + ".taken")?.text == cups.notebookTakenFor, "the notebook says who they were for");
        yield return NowLine("Bring the reunion cups to the man at the bins", "the Now line says to bring them to the man", NoteIcons.Bins);
        Check(!NoteShowing().Contains("to the man at the bins"), $"...and no note repeats it (the ledger's hole 2; the note now: \"{Short(NoteShowing())}\")");
        string aceLine = lines.FindLine(favour.aceLine)?.text ?? "?";
        Check(Barks.TryGetShown(movement.transform, out Barks.Shown mine) && mine.text == aceLine, $"Ace mutters \"{aceLine}\"");
        yield return Seconds(.6f);
        yield return Photo("06-the-cups-in-hand");

        // ---------- beat 2, the scare (Round 4, 7 Nov 2026; his a7: "a real scare now and then: a light switches on, footsteps on
        // the stairs") ----------
        if (atHome != null && atHome.NightOn) yield return HoldStill(atHome, scaresAtTake, asleepAtTake, () => darkAt = Time.time);
        else Note("Grace isn't at home in this scene: no scare");

        // ---------- beat 3, out (and the morning: Day 3 below) ----------
        // Back the way he came, and out through her front door: it opens as he comes to it from inside; the blink puts him on her stoop.
        yield return Walk(Plan(house, (5.40f, 1.35f), (3.00f, 1.70f), (1.75f, 1.70f), (1.75f, 11.80f), (GraceHouse.FrontDoorX, GraceHomePlan.D - 1.0f)),
            new List<float> { .3f, .3f, .3f, .3f, .25f }, "out of her kitchen and up her hall to her front door, sneaking");
        int blinksOut = house.BlinksOut;
        Vector3 beyond = house.World(GraceHouse.FrontDoorX, GraceHomePlan.D + .6f);
        steerUntil = Time.realtimeSinceStartup + 8f;
        while (house.BlinksOut == blinksOut && Time.realtimeSinceStartup < steerUntil)
        {
            Steer(beyond);
            yield return null;
        }
        movement.ScriptedInput = Vector2.zero;
        outAt = Time.time;
        Check(house.BlinksOut > blinksOut, "out through her front door: the blink puts Ace on her stoop");
        yield return Until(() => !NightCycle.Blinking, 3f, "the blink over");
        movement.ScriptedSneak = null;
        if (atHome != null && atHome.NightOn)
        {
            yield return Until(() => !atHome.ScareOn && atHome.InBed, 12f, $"she's back in bed ({atHome.Doing})");
            Check(atHome.Catches == 0 && atHome.Wakes == 0 && atHome.ScaresTonight == 1,
                $"the scare came and went and she never knew Ace was there ({atHome.Doing}; woken {atHome.Wakes} times, caught {atHome.Catches}, scares tonight {atHome.ScaresTonight})");
            // n7t, his pick: "Two or three minutes" once you know the house, from her stoop to out of her door, in the night's seconds.
            // Re-measured for her new house (16 Nov): waiting her out from when Ace reaches her door to her lamp off (her plan walked);
            // beat 1, E, her door, the blink and 15.3 m of her hall and kitchen at a sneak; beat 2, NightScare's first delay and its
            // lights off (8 to 11.5 s after the creak); beat 3, the same 15.3 m back and the blink out.
            float sneak = Mathf.Max(.1f, movement.SneakSpeed), wayIn = 15.3f / sneak, beat1 = tookAt - inAt, beat2 = darkAt - tookAt, beat3 = outAt - darkAt, total = outAt - atHerStoop;
            Note($"the errand at her house, in the night's seconds: waiting her out {inAt - atHerStoop:0} s; beat 1, in and find, {beat1:0.0} s; " +
                 $"beat 2, the scare, {beat2:0.0} s from the take to the landing light off; beat 3, out of her door, {beat3:0.0} s (her hall and kitchen at a sneak: {wayIn:0.0} s each way)");
            Check(inAt > 0f && tookAt > inAt && darkAt > tookAt && outAt > darkAt && beat1 <= wayIn + 8f && beat3 <= wayIn + 6f
                  && beat2 >= NightScare.FirstDelay + NightScare.LightOffFrom - .5f && beat2 <= NightScare.FirstDelay + 11.5f + 1f,
                $"each beat as her new house's sums have it: in and find {beat1:0.0} s (at most {wayIn + 8f:0} s), the scare {beat2:0.0} s ({NightScare.FirstDelay + NightScare.LightOffFrom - .5f:0.0}" +
                $"-{NightScare.FirstDelay + 12.5f:0.0}), out {beat3:0.0} s (at most {wayIn + 6f:0})");
            Check(total >= 110f && total <= 190f,
                $"the three beats, from her stoop to out of her door: {total:0} s ({total / 60f:0.0} minutes; his pick: two or three minutes once you know the house)");
        }
        // Playtest 4 (N5): on her stoop with the cups in hand, her door doesn't offer the way back in: the errand's way wins. Out by the
        // blink he stands on her stoop without having walked up to her door, so he steps off it and comes back up, as a player would.
        yield return Walk(new List<Vector3> { Ground(house.door.DoorwayPoint + house.door.Outward * 2.6f), stoop }, new List<float> { .3f, .25f },
            "off her stoop and back up to her door, the cups in hand");
        yield return null;
        yield return null;
        Check(NightCarry.Current != null && NightCarry.Current.Holding && house.AceOnStoop && !house.DoorPromptShown && interactor.CurrentPrompt != house.DoorPrompt,
            $"on her stoop with the cups in hand the way back in isn't offered (on the stoop: {house.AceOnStoop}; the prompt: \"{interactor.CurrentPrompt}\")");
        // Playtest 1 Nov (his Night 3, 40:05; his answer a8: keep the rule, and say why at the door): her door says why, in the cups' own words.
        string handsFull = LodgerStory.Door(LodgerStory.FindFavour(cups.id), cups.name);
        yield return Until(() => house.DoorLine == handsFull, 3f, $"...and her door says why: \"{handsFull}\" (it said \"{house.DoorLine}\")");
        Check(handsFull == "Hands full: the cups go to the man first.", $"...in the cups' own words (\"{handsFull}\")");
        yield return Until(() => NoteShowing() == handsFull, 12f, "...a note on screen, after any note already up");
        yield return Photo("06b-hands-full-at-her-door");
        // Playtest 4 (N3): inside her house each sound was a ring at its radius; her stoop, the bins and the street none (her stoop is calm
        // again since the lead's call on QA's M1).
        NoiseRings rings = NightWalk.Instance != null ? NightWalk.Instance.Rings : null;
        Check(rings != null && rings.ShownByKind[(int)NoiseKind.SneakStep] > 0 && rings.ShownByKind[(int)NoiseKind.Step] == 0
              && rings.ShownByKind[(int)NoiseKind.Rustle] == 1 && rings.NotHeard > 0,
            "the noise rings: her house's sneaking steps a ring of a metre each, the rustle one; her stoop, the bins and the street none " +
            $"({(rings != null ? rings.Describe() : "no rings tonight")})");
        yield return Walk(new List<Vector3>
        {
            new Vector3(WestStreet, 0f, stoop.z), new Vector3(WestStreet, 0f, BackStreet), new Vector3(set.giveSpot.position.x, 0f, BackStreet), set.giveSpot.position,
        }, new List<float> { .6f, .9f, .6f, .25f }, "back up West Street and along Back Street to his half of the dumpster");
        string give = "Give him " + cups.name;
        yield return Until(() => interactor.CurrentPrompt == give, 3f, $"at his half the prompt reads \"{give}\"");
        Check(man.Up && man.PoppedFor > 0f, $"he popped up as Ace came back with the cups, {man.PoppedFor:0.0} m from his half");
        yield return Photo("07-give-him-the-cups");

        // ---------- the return: four cups on the crate ----------
        warmth = ledger.Warmth;
        Press();
        yield return Until(() => Barks.ScenePlaying && man.Returning, 2f, "E: the return began");
        int mostCups = 0, cupsWhenPaid = -1;
        bool replied = false, cupsPhoto = false;
        float returnStart = Time.realtimeSinceStartup;
        while (Barks.ScenePlaying && Time.realtimeSinceStartup - returnStart < 60f)
        {
            mostCups = Mathf.Max(mostCups, man.CupsOut);
            if (Barks.Choosing)
            {
                yield return Until(() => Barks.ChipsUp, 3f, "the return's replies come up");
                Check(NightCarry.Current == null || !NightCarry.Current.Holding, "he took them: Ace's hand is empty");
                Check(ledger.HasGiven(cups.id) && man.CupsOut == 0, "they're his, and the crate is still empty (he sets them out on his line)");
                yield return Seconds(.3f);
                yield return Answer(0);
                replied = true;
                continue;
            }
            yield return Seconds(1.6f);   // long enough for the cups to go out one by one
            mostCups = Mathf.Max(mostCups, man.CupsOut);
            if (!cupsPhoto && man.CupsOut == 4) { cupsPhoto = true; yield return Photo("08-four-cups-on-the-crate"); }
            if (cupsWhenPaid < 0 && ledger.Knows(LodgerStory.Feet)) cupsWhenPaid = man.CupsOut;
            if (!Barks.Choosing) Barks.Advance();
        }
        yield return Until(() => !man.Returning, 3f, "the return ended");
        Check(replied && ledger.Warmth == warmth + 1, $"Ace answered once, warmly (+1: his warmth {ledger.Warmth})");
        Check(mostCups == 4 && man.CupsOut == 4, $"he set four cups out on the crate ({mostCups})");
        Check(ledger.Knows(LodgerStory.Feet) && !ledger.Knows(LodgerStory.Doors), "he taught Ace Soft feet (Doors waits for the keys)");
        // Round 4 (his N072): the lesson's moment is Builder J's lesson card (LessonMoment; the six-second note only if it fails).
        Check(LessonMoment.LastShown == LodgerStory.Feet && LessonMoment.LastOnCard,
            $"...the lesson's moment, on the lesson card (\"{LodgerStory.FindLesson(LodgerStory.Feet)?.card}\")");
        Check(!saves.Notebook.Knows("lodger.page.grace.photos"), "no page about her photos: they aren't in the game yet");
        Check(ledger.Favour == LodgerStory.Cones && LodgerStory.Errand(ledger) == "", "the cups are done: his next favour comes up (the cones, asked for on the next night after Day 3)");
        Note($"Soft feet came with {cupsWhenPaid} cup(s) out");
        yield return Until(() => man.Hidden, 4f, "a moment after the return he's back in the bin, the lid shut");
        yield return Seconds(.4f);
        yield return Photo("09-his-corner");

        // ---------- calling it a night ----------
        yield return Walk(new List<Vector3> { new Vector3(6.25f, 0f, 20.2f), set.outsideDoor.position }, new List<float> { .35f, .3f }, "to the back door");
        yield return Until(() => interactor.CurrentPrompt == "Call it a night", 3f, "at the back door the prompt reads \"Call it a night\"");
        Press();
        yield return Until(() => NightCycle.Instance.Now == NightCycle.Phase.Day && DayClock.Instance.Day == 3 && !DayClock.Instance.DayOver, 15f,
            "E called it a night: Day 3 opened");
        if (!lastWait) yield break;
        Check(ledger.Nights == 2 && ledger.HasGiven(cups.id) && ledger.Knows(LodgerStory.Feet) && ledger.Skips == 0 && !ledger.VisitDue(3) && !ledger.MessDue(3),
            $"the night's record: two nights, the cups given, Soft feet, no skip and nothing due (warmth {ledger.Warmth})");
        Check(shelf.Showing == 0 && !set.cornerCups.activeSelf && !trophy.visual.activeSelf, "by day: nothing on Ace's shelf, his corner put away, her cupboard without the sleeve");
        SaveData disk = null;
        try { disk = SaveCheckpointStorage.Read(Path.Combine(Application.persistentDataPath, CafeLab.SaveFileName)); }
        catch (Exception e) { Note("could not read the lab save: " + e.Message); }
        Check(disk != null && disk.day == 3 && disk.night.given.Contains(cups.id) && disk.night.lessons.Contains(LodgerStory.Feet)
              && disk.night.favour == LodgerStory.Cones && disk.night.deeds.Any(d => d.thing == cups.id && !d.faced),
            "Day 3's save has it all (the cups given, Soft feet, his next favour, Grace still to come in)");
        yield return Seconds(2.2f);
        yield return Photo("10-day-3-morning");

        // ---------- Grace, about her cups ----------
        CustomerBrain grace = null;
        yield return Until(() => (grace = FindRegular(Grace)) != null, 60f, "Grace comes in first on Day 3");
        if (!lastWait) yield break;
        yield return Until(() => grace == null || grace.CanHearIntake, 150f, "she reaches the counter");
        if (!lastWait || grace == null) yield break;
        conversation.Begin(grace);
        yield return null;
        MorningFace face = conversation.Face;
        Check(face != null && face.Thing == cups && face.Now == MorningFace.Step.Complaint, "the morning scene opens her visit: her cups");
        if (face == null) yield break;
        yield return Until(() => face.Now == MorningFace.Step.Meter, 15f, "the straight-face meter appears");
        if (!lastWait) yield break;
        Check(face.Nerve && Mathf.Abs(face.Meter.Green - LodgerStory.Green(cups.green, true)) < .001f && cups.green < NightThings.GnomeOfGrace.green,
            $"with Nerve the green is wider ({face.Meter.Green:0.000}); the cups' own ({cups.green:0.00}) is narrower than Barnaby's");
        // Round 4 (7 Nov 2026; the brief: "the green visibly grows when Nerve is learned (on the lesson card and the next morning's
        // meter)"): this save's first meter with Nerve opens on the beat in which the green grows, the needle waiting.
        Check(face.Grew && face.Growing && Mathf.Abs(face.BaseGreen - cups.green) < .001f && ledger.NerveGrown,
            $"the first meter with Nerve: the green grows from the cups' own {face.BaseGreen:0.000} before the needle runs (once a save)");
        float drawnFirst = StraightFaceUI.DrawnGreen;
        int[] inksFirst = null;
        yield return Inks(StraightFaceUI.BarOnScreen, (c, o) => inksFirst = c);
        yield return Photo("11-grace-her-cups");
        yield return Until(() => !face.Growing, MorningFace.GrowSeconds + 1f, "...then the needle runs");
        yield return Seconds(.1f);
        float drawnGrown = StraightFaceUI.DrawnGreen;
        int[] inks = null;
        string order = "";
        yield return Inks(StraightFaceUI.BarOnScreen, (c, o) => { inks = c; order = o; });
        Check(drawnFirst < drawnGrown * .6f && Mathf.Abs(drawnGrown - face.Meter.Green) < .002f && inksFirst != null && inks != null && inksFirst[0] > 0
              && inks[0] >= inksFirst[0] * 1.8f,
            $"the green grew on the bar: drawn {drawnFirst:0.000} of it, then {drawnGrown:0.000}; in the photo {inksFirst?[0]} px of green across it, then {inks?[0]}");
        Check(inks != null && inks.All(n => n > 0) && order == "ROYGYOR",
            $"four colours drawn: green {inks?[0]} px, yellow {inks?[1]}, orange {inks?[2]}, red {inks?[3]} across the bar, in the order \"{order}\" (red, orange, yellow, green and out again)");
        Check(Mathf.Abs(StraightFaceUI.DrawnYellow - face.Meter.Near * 2f) < .002f && Mathf.Abs(StraightFaceUI.DrawnOrange - face.Meter.Close * 2f) < .002f,
            $"...drawn as the meter holds them: the yellow {StraightFaceUI.DrawnYellow:0.000} of the bar (held, nervously), the orange {StraightFaceUI.DrawnOrange:0.000} (cracked, close)");
        yield return Hold(face.Meter);
        yield return Until(() => face.Now == MorningFace.Step.Result || face.Now == MorningFace.Step.Done, 4f, "the needle stopped");
        Check(face.Meter.Held && ledger.Deeds.Any(d => d.thing == cups.id && d.faced && !d.cracked), "Ace kept a straight face");
        Check(face.Meter.StoppedIn == StraightFaceMeter.Band.Green && TitleShowing().StartsWith("Straight face!", StringComparison.Ordinal)
              && TitleColour() == StraightFaceUI.WordColourOf(StraightFaceMeter.Band.Green),
            $"stopped in the green: \"{Short(TitleShowing())}\", in the green's colour");
        yield return Photo("12-straight-face");
        yield return Until(() => conversation.Face == null, 8f, "her scene is over: on to her order");
        yield return Until(() => conversation.RepliesShowing, 8f, $"she orders (\"{Short(conversation.CurrentLine)}\")");
        conversation.ChooseReply(0);
        yield return Until(() => !conversation.InConversation, 8f, "her order taken, the conversation closes");

        // ---------- the officer: his question after his order ----------
        float dayLength = Field<object>(DayClock.Instance, "dayLengthSeconds") is float f ? f : 180f;
        CustomerBrain officer = null;
        yield return Until(() => (officer = FindRegular(OfficerStory.ProfileId)) != null, dayLength * .3f + 90f, "the officer comes in on Day 3");
        if (!lastWait) yield break;
        PolygonNpcVisual look = officer.GetComponent<PolygonNpcVisual>();
        Check(look != null && look.ActiveAppearanceName == "Character_Male_Police", $"in his own look ({(look != null ? look.ActiveAppearanceName : "none")})");
        yield return Until(() => officer == null || officer.CanHearIntake, 150f, "he reaches the counter");
        if (!lastWait || officer == null) yield break;
        conversation.Begin(officer);
        yield return null;
        Check(conversation.Face == null, "no scene before his order");
        yield return Until(() => conversation.RepliesShowing, 8f, $"he orders (\"{Short(conversation.CurrentLine)}\")");
        yield return Photo("13-the-officer-orders");
        conversation.ChooseReply(0);
        yield return null;
        MorningFace question = conversation.Face;
        OfficerStory.Question asked = OfficerStory.Find("officer.description");
        Check(question != null && question.AfterOrder && question.Question == asked, "after his order, he asks his question");
        if (question == null) yield break;
        yield return Until(() => question.Now == MorningFace.Step.Meter, 15f, "the meter appears");
        if (!lastWait) yield break;
        Check(TitleShowing().Contains(asked.title) && TitleShowing().Contains("Nerve"), $"its title says what to do: \"{TitleShowing()}\"");
        Check(Mathf.Abs(question.Meter.Green - LodgerStory.Green(asked.green, true)) < .001f, $"his question's green, with Nerve ({question.Meter.Green:0.000})");
        yield return Seconds(.35f);
        yield return Photo("14-say-nothing");
        yield return Hold(question.Meter);
        yield return Until(() => question.Now == MorningFace.Step.Result, 4f, "the needle stopped");
        Check(question.Meter.Held && TitleShowing().Contains(asked.heldWord), $"Ace said nothing (\"{TitleShowing()}\")");
        yield return Photo("15-said-nothing");
        yield return Until(() => !conversation.InConversation, 10f, "after his answer the conversation closes");
        QuestionData record = ledger.QuestionOn(3);
        Check(record != null && record.id == asked.id && !record.cracked && ledger.Suspicion(OfficerStory.ProfileId) == 0,
            "the night's record: his question asked on Day 3, kept; he isn't suspicious");
        Check(saves.Notebook.Knows(asked.id) && !saves.Notebook.Knows(asked.id + ".flinched"), "the notebook has his description");
        report.AppendLine();
        report.AppendLine("The night's ledger now: " + JsonUtility.ToJson(ledger.Snapshot()));
    }

    // Her street front's old plan metres (the old window lab's places; her street front is as it was), laid out from her street door
    // (GraceAtHome.FromTheOldPlan, GraceHouse.Street): on her step, pressed to her door (the careful player's place: behind the window's
    // jamb and the pier from the glass); and a pace back from her door on the pavement, where the glass shows her Ace through one of the
    // window's two middle lights (which one depends on where exactly her eye is: picked against it, as GraceAtHomeCheck does).
    static readonly Vector2 OnHerStep = new Vector2(1.11f, 4.78f);
    static readonly Vector2[] AStepBack = { new Vector2(1.20f, 5.50f), new Vector2(1.11f, 5.60f), new Vector2(1.35f, 5.45f), new Vector2(1.00f, 5.70f), new Vector2(1.50f, 5.40f), new Vector2(1.25f, 5.80f) };
    bool probeSeen, probeTold;
    float probeHm = -1f, probeRate;
    string probeWhere = "", probeTell = "not measured";

    // At her window watch: a pace down onto the pavement in front of her door, standing, as a nervous player might; the moment she
    // says "Hm?" (or after 2.5 s) back up against her door; then until she has lost him. Nothing is pressed. Her eye on the street is
    // GraceAtHome.WindowEyeNow (her new house's window stands 0.9 m along her wall from the street front's).
    IEnumerator TheNervousPlayer(GraceAtHome atHome)
    {
        GraceHouse house = GraceHouse.Instance;   // the check's house is a local of the run; this probe finds it again
        if (house == null) yield break;
        Vector3 eye = house.Plan(atHome.WindowEyeNow);
        Vector2 back = AStepBack[0];
        string light = "none of its lights, by the geometry and her cone", how = "";
        foreach (Vector2 c in AStepBack)
        {
            // Her eyes as they are (through the glass, inside her cone, within her reach), for a standing head or chest.
            bool head = atHome.CouldSeeOutside(OldStreet(house, c, GraceAtHome.Pavement + 1.8f), out _, out _, out string headHow);
            bool chest = atHome.CouldSeeOutside(OldStreet(house, c, GraceAtHome.Pavement + 1.1f), out _, out _, out string chestHow);
            if (!head && !chest) continue;
            GraceAtHome.ThroughTheFrontWall(eye, GraceAtHome.FromTheOldPlan(c.x, c.y, GraceAtHome.Pavement + (head ? 1.8f : 1.1f)), out float x, out _);
            back = c;
            light = x < GraceAtHome.MullionFrom ? "its south light" : "its north light";
            how = "; " + (head ? headHow : chestHow);
            break;
        }
        probeWhere = $" (through {light}; her eye on the street at ({eye.x:0.00}, {eye.y:0.00}), Ace at old plan ({back.x:0.00}, {back.y:0.00}){how})";
        Note($"{GraceNight.Clock(NightWalk.Instance.Hour)}: she's at her window with her tea ({atHome.Doing}); the nervous player steps down a pace, to old plan ({back.x:0.00}, {back.y:0.00})");
        yield return Walk(Street(house, (back.x, back.y)), new List<float> { .15f }, "down onto the pavement, a pace back from her door");
        int notices = atHome.Notices;
        float from = Time.realtimeSinceStartup, seenAt = -1f, markAtHm = 0f;
        while (Time.realtimeSinceStartup - from < 2.5f)
        {
            if (seenAt < 0f && atHome.SeesOutside) { seenAt = Time.realtimeSinceStartup; probeSeen = true; }
            if (atHome.Notices > notices) { probeHm = Time.realtimeSinceStartup - Mathf.Max(seenAt, from); markAtHm = atHome.Mark; break; }
            yield return null;
        }
        if (probeHm > 0f)
        {
            yield return Seconds(.25f);
            probeTell = AtHerStreetWindow(atHome, house, "at her \"Hm?\"", out probeTold);
            probeTold &= !PlayerMovement.Held;
            yield return Photo("04b2-hm-from-her-window-a-pace-from-her-door");
        }
        yield return Walk(Street(house, (OnHerStep.x, OnHerStep.y)), new List<float> { .2f }, "back up against her door");
        probeRate = probeHm > .05f ? markAtHm / probeHm : 0f;
        yield return Until(() => atHome.Now == GraceAtHome.Mood.Calm && atHome.Mark < .3f, 25f, $"back against her door, out of her sight, she loses him ({atHome.Doing})");
    }

    // QA's B2 (the lead's call: while what she notices is outside her house, her mark and her "Hm?" show at her street window for a
    // sighting): measured on the screen against where her street window is on it (NoticeMark.Drawn alone is above zero when the mark is
    // pinned 900 m off in her house). Near: within three tenths of the screen's height of her nets' middle.
    static string AtHerStreetWindow(GraceAtHome atHome, GraceHouse house, string what, out bool ok)
    {
        ok = false;
        Camera cam = Camera.main;
        if (cam == null || house.StreetNets == null) return what + ": no camera or no nets to measure against";
        Vector3 w = cam.WorldToScreenPoint(house.StreetNets.bounds.center);
        var screen = new Rect(0f, 0f, Screen.width, Screen.height);
        float near = Screen.height * .3f;
        bool line = Barks.TryGetShown(atHome.Speaker, out Barks.Shown b) && b.alpha > .5f;
        bool lineNear = line && w.z > 0f && screen.Contains(b.band.center) && Vector2.Distance(b.anchor, w) < near;
        bool mark = NoticeMark.Drawn > .02f;
        Vector2 m = NoticeMark.OnScreen;
        bool markNear = mark && w.z > 0f && screen.Contains(m) && Vector2.Distance(m, w) < near;
        ok = lineNear && markNear;
        return $"{what}: her line {(line ? $"\"{b.text}\" at ({b.anchor.x:0}, {b.anchor.y:0}) px" : "NOT up")}; her mark {(mark ? $"at ({m.x:0}, {m.y:0}) px" : "not drawn")}; " +
               $"her street window at ({w.x:0}, {w.y:0}) px{(w.z > 0f ? "" : ", behind the camera")}; within {near:0} px counts";
    }

    // Visit and Note: the night ends without the cups, and the morning after costs the day (playtest 3).
    IEnumerator Stalling(Lodger man)
    {
        yield return Walk(new List<Vector3> { new Vector3(6.25f, 0f, 20.2f), set.outsideDoor.position }, new List<float> { .35f, .3f }, "straight back to the back door");
        yield return Until(() => interactor.CurrentPrompt == "Call it a night", 3f, "at the back door the prompt reads \"Call it a night\"");
        Press();
        yield return Until(() => NightCycle.Instance.Now == NightCycle.Phase.Day && DayClock.Instance.Day == 3 && !DayClock.Instance.DayOver, 15f,
            "E called it a night without the cups: Day 3 opened");
        if (!lastWait) yield break;
        LodgerDay day = LodgerDay.Instance;
        Check(day != null, "the man by day is looked after (LodgerDay, on the patron spawner)");
        if (day == null) yield break;
        float length = Field<object>(DayClock.Instance, "dayLengthSeconds") is float g ? g : 180f;
        LodgerStory.Favour cups = LodgerStory.FindFavour(NightThings.GraceCups);

        if (mode == Mode.Note)
        {
            Check(ledger.Skips == LodgerStory.WordAtSkips && ledger.VisitDue(3) && ledger.MessDue(3) && ledger.WordDue(3) && ledger.NoteDue(3)
                  && ledger.Favour == NightThings.GraceCups && ledger.Dropped.Count == 0,
                $"the third skip: his table, his mess, his word and his note all due on Day 3; the cups are still what he wants");

            // His mess: a used cup on every seat near the door, the seats out of play, sorted into tables with a badge over
            // each; one note that names him; then his note on the counter, a beat later.
            yield return Until(() => day.CupsLaid > 0, 6f, "the café opens with his mess");
            if (!lastWait) yield break;
            TableSeat[] seats = FindObjectsByType<TableSeat>(FindObjectsInactive.Exclude);
            int dirty = seats.Count(t => t.IsDirty);
            Check(day.CupsLaid == Mathf.Min(seats.Length, LodgerStory.MessCupsAtMost) && dirty == day.CupsLaid && seats.Where(t => t.IsDirty).All(t => !t.IsAvailable),
                $"a used cup on every table seat near the door ({day.CupsLaid} of {seats.Length}); a seat with a cup can't be sat in");
            // The tables, seat by seat: the seats don't know their tables, so a wrong guess shows here.
            foreach (MessTable t in day.Tables)
                Note($"a table with {t.cups.Count} of his cups: " + string.Join(", ", t.cups.Where(c => c != null).Select(c => $"{c.seat.name} {Where(c.transform.position)}")));
            int tables = day.Tables.Count;
            Check(tables >= 1 && tables < day.CupsLaid && day.Tables.Sum(t => t.cups.Count) == day.CupsLaid && day.TablesLeft == tables,
                $"his cups sorted into {tables} table(s), every cup on exactly one");
            yield return Seconds(.4f);   // the badges spring up
            int badges = day.Tables.Count(t => Juice.MarkShowing(t.Badge, out _));
            // Round 4: once he's sat down his own table wears a badge too (LodgerDay.TableMark): counted apart.
            Check(badges == tables && Juice.MarksUp - (day.TableMark != 0 ? 1 : 0) == tables, $"a badge over each table ({badges} of {tables} showing; {Juice.MarksUp} up)");
            yield return Until(() => NoteShowing().Contains(LodgerStory.MessNote), 6f, "the note says so, and whose mess it is");
            // 26 Oct 2026 (Icons on notes): "Clear the tables" wears the table chip, first.
            if (PadInput.IconsAvailable)
                Check(NoteIcons.Tag(NoteIcons.Table).Length > 0 && NoteShowing() == NoteIcons.Lead(NoteIcons.Table) + LodgerStory.MessNote,
                    $"...with the table chip before it (\"{NoteShowing()}\")");
            Note($"the note: \"{NoteShowing()}\"");
            yield return Photo("05-his-mess");
            yield return Until(() => day.NoteShown, 14f, "then his note on the counter");
            // Notes queue now (playtest 7): his waits for the mess note's time before it shows.
            yield return Until(() => NoteShowing().Contains(cups.note), 10f, $"on screen, once the mess note has had its time (\"{Short(NoteShowing())}\")");
            NotebookFactData page = saves.Notebook.Find("lodger.note." + NightThings.GraceCups);
            Check(page != null && page.source == Notebook.Sources.Inherited && page.text == cups.note, "and in the notebook, as one of his pages");
            yield return Photo("06-his-note");

            // His review, in the day's reviews already.
            Check(day.ReviewPlanted && saves.Reputation.Count(Review.NeverAgain) >= 1 && saves.Reputation.TodayChange <= -2,
                $"his one-star review is in the day already (today {ReputationRecap.Signed(saves.Reputation.TodayChange)})");

            // Ace clears one table, in Builder J's two trips (Round 4, his n8 pick a: "carry the cups to the tray, then wipe"; until
            // 7 Nov one press cleared it): E at any cup gathers the table's cups into Ace's hand (the seats stay out of play, the
            // badge up); "Set the cups down" at the machine's return tray frees its seats and the day counts it (MessTable.Cleared);
            // back at the table, the wipe takes its badge down (J's requests: the tray's and the wipe's own calls, as a lab may).
            DirtyCup cup = FindObjectsByType<DirtyCup>(FindObjectsInactive.Exclude).OrderBy(c => Flat(c.transform.position - new Vector3(0f, 0f, 9f)).sqrMagnitude).FirstOrDefault();
            Check(cup != null && cup.seat != null && cup.table != null, "one of his cups is on a table");
            if (cup == null || cup.table == null) yield break;
            MessTable table = cup.table;
            List<TableSeat> tableSeats = table.cups.Where(c => c != null && c.seat != null).Select(c => c.seat).ToList();
            int onIt = table.CupsLeft, left = day.CupsLeft, tablesLeft = day.TablesLeft, badge = table.Badge;
            Vector3 fromCup = Flat(new Vector3(0f, 0f, 9f) - cup.transform.position).normalized;
            MoveAce(cup.transform.position + fromCup * .9f);
            yield return Until(() => interactor.CurrentPrompt == LodgerStory.ClearPrompt, 4f, $"at the table the prompt reads \"{LodgerStory.ClearPrompt}\"");
            Press();
            yield return Seconds(.3f);
            Check(day.TablesLeft == tablesLeft && !table.Cleared && Juice.MarkShowing(badge, out _) && tableSeats.All(t => !t.IsAvailable),
                $"the first trip: E gathers its {onIt} cup(s) into Ace's hand; its seats stay out of play and its badge up until the wipe");
            CupReturn.Ensure().SetDown(interactor);
            yield return Until(() => table.Cleared && tableSeats.All(t => !t.IsDirty), 3f, $"at the machine's return tray the cups go down: its {onIt} seat(s) are free again");
            Check(day.CupsLeft == left - onIt && day.TablesLeft == tablesLeft - 1,
                $"{day.CupsLeft} of his cups left (from {left}), on {day.TablesLeft} table(s) (from {tablesLeft})");
            table.WipeSpot.WipeNow();
            yield return Until(() => !Juice.MarkShowing(badge, out _), 3f, "the second trip, the wipe: its badge comes down");
            Check(badge != 0 && Juice.MarksUp - (day.TableMark != 0 ? 1 : 0) == day.TablesLeft
                  && day.Tables.Where(t => !t.Cleared).All(t => Juice.MarkShowing(t.Badge, out _)),
                $"...the other tables keep theirs ({Juice.MarksUp} up)");
            yield return Photo("07-one-table-cleared");

            // His table, from opening.
            yield return Until(() => day.Visitor != null, length * .15f + 30f, "he comes in from opening and takes a table");
            if (!lastWait) yield break;
            Check(day.Visitor.GetComponent<CustomerBrain>() == null, "he isn't a customer (no order, no ticket)");

            // The officer, for his word: a harder question after his order.
            // The schedule brings him in on Day 3 anyway (The officer 1): the word rides on that visit, no second one.
            CustomerSpawner spawner = FindAnyObjectByType<CustomerSpawner>();
            Check(spawner != null && spawner.WordVisitor == null && !spawner.WordVisitorCame, "the schedule brings the officer in today anyway: no second visit for the word");
            CustomerBrain officer = null;
            yield return Until(() => (officer = FindRegular(OfficerStory.ProfileId)) != null, length * .3f + 90f, "the officer comes in on Day 3");
            if (!lastWait) yield break;
            yield return Until(() => officer == null || officer.CanHearIntake, 150f, "he reaches the counter");
            if (!lastWait || officer == null) yield break;
            conversation.Begin(officer);
            yield return null;
            yield return Until(() => conversation.RepliesShowing, 8f, $"he orders (\"{Short(conversation.CurrentLine)}\")");
            conversation.ChooseReply(0);
            yield return null;
            MorningFace question = conversation.Face;
            string wordId = OfficerStory.WordQuestionId(NightThings.GraceCups);
            Check(question != null && question.AfterOrder && question.Question != null && question.Question.id == wordId && question.Question.afterWord,
                $"after his order, the word: \"{Short(question != null && question.Question != null ? question.Question.question.Replace("\n", " ") : "")}\"");
            if (question == null) yield break;
            yield return Until(() => question.Now == MorningFace.Step.Meter, 15f, "the meter appears");
            if (!lastWait) yield break;
            OfficerStory.Question description = OfficerStory.Find("officer.description");
            Check(question.Meter.Green < LodgerStory.Green(description.green, true) + .001f, $"harder than his description ({question.Meter.Green:0.000})");
            yield return Seconds(.35f);
            yield return Photo("08-his-word");
            yield return Hold(question.Meter);
            yield return Until(() => question.Now == MorningFace.Step.Result, 4f, "the needle stopped");
            Check(question.Meter.Held, "Ace said nothing");
            yield return Until(() => !conversation.InConversation, 10f, "after his answer the conversation closes");
            Check(ledger.HasAsked(wordId) && ledger.QuestionOn(3)?.id == wordId && saves.Notebook.Knows(wordId),
                "the record and the notebook have the word, asked on Day 3");
            Check(!day.TableNoteShown, "with his mess on the tables, no second note about his table (one note a beat)");
            yield break;
        }

        Check(ledger.Skips == 1 && ledger.VisitDue(3) && !ledger.MessDue(3) && !ledger.WordDue(3) && !ledger.NoteDue(3) && ledger.Favour == NightThings.GraceCups,
            "a skip: his table is due on Day 3, nothing more; the cups are still his favour");
        yield return Until(() => day.Visitor != null, length * .15f + 30f, "he comes in as the day opens");
        if (!lastWait) yield break;
        Check(day.CupsLaid == 0, "no mess after one skip");
        Check(DayClock.Instance.NormalizedDay >= LodgerStory.VisitFrom - .01f && DayClock.Instance.NormalizedDay < .15f,
            $"from opening ({DayClock.Instance.NormalizedDay:0.00} of the day)");
        GameObject visitor = day.Visitor;
        PatronBrain brain = visitor.GetComponent<PatronBrain>();
        PolygonNpcVisual look = visitor.GetComponent<PolygonNpcVisual>();
        yield return Until(() => look == null || look.VisualInstance != null, 5f, "his look is on");
        Check(look != null && look.ActiveAppearanceName == (set.look != null ? set.look.name : "?"), $"in his own look ({(look != null ? look.ActiveAppearanceName : "none")})");
        Check(visitor.GetComponent<CustomerBrain>() == null, "he isn't a customer (no order, no ticket)");
        yield return Until(() => visitor == null || brain.IsSeated, 120f, "he takes a table");
        if (!lastWait || visitor == null) yield break;
        float seatedAt = Time.time, seatedDay = DayClock.Instance.NormalizedDay;
        // Round 4 (7 Nov 2026; his D13 A: "the man's costs visible"; the 1 Nov plan: "a mark over his table"): while he sits, a
        // badge over him, his mess's own (the used cup).
        yield return Until(() => day.TableMark != 0 && Juice.MarkShowing(day.TableMark, out _), 3f, "a mark over the table he takes (his mess's badge)");
        Juice.MarkShowing(day.TableMark, out Vector2 markOnScreen);
        Camera eye = Camera.main;
        Vector3 headOnScreen = eye != null ? eye.WorldToScreenPoint(FocusNameUI.TopOf(visitor)) : Vector3.zero;
        Check(eye != null && headOnScreen.z > 0f && Mathf.Abs(markOnScreen.x - headOnScreen.x) < 40f && markOnScreen.y > headOnScreen.y - 10f,
            $"...over him, where he sits (the badge at {markOnScreen.x:0}, {markOnScreen.y:0} px; his head at {headOnScreen.x:0}, {headOnScreen.y:0})");
        // No mess to say it, so a note does: he's taken a table, and why.
        yield return Until(() => day.TableNoteShown, 3f, "once he's sat down, a note is put up");
        yield return Until(() => NoteShowing() == LodgerStory.TableNote, 12f, "...and shows, after any note already up");
        Note($"the note: \"{NoteShowing()}\"");
        yield return Photo("05a-his-table-note");
        // Ace walks past his table.
        Vector3 at = visitor.transform.position;
        Vector3 toRoom = Flat(new Vector3(0f, 0f, 9f) - at).normalized;
        MoveAce(at + toRoom * 1.6f);
        yield return Until(() => day.SaidHisLine, 8f, "when Ace passes close he says his line");
        string line = Barks.TryGetShown(visitor.transform, out Barks.Shown shown) ? shown.text : "";
        Check(new[] { LodgerStory.Visit, LodgerStory.VisitWarm, LodgerStory.VisitCold }.Any(p => lines.Pool(LodgerStory.SpeakerId, p).Any(l => l.text == line)),
            $"one of his lines in the café: \"{line}\" (warmth {ledger.Warmth}: {LodgerStory.VisitPool(ledger.Warmth)})");
        yield return Seconds(.3f);
        yield return Photo("05-his-table");
        yield return Until(() => visitor == null || brain.IsLeaving, length * (LodgerStory.VisitUntil - seatedDay) + 25f, "he gets up and goes about 1:30 PM");
        yield return Until(() => day.TableMark == 0, 3f, "...and the mark over his table goes with him");
        float sat = Time.time - seatedAt, dayWhenUp = DayClock.Instance.NormalizedDay;
        Check(dayWhenUp > LodgerStory.VisitUntil - .08f && dayWhenUp < LodgerStory.VisitUntil + .08f,
            $"he sat all morning: {sat:0} s, up at {dayWhenUp:0.00} of the day (about {LodgerStory.VisitUntil:0.00})");
        yield return Seconds(2f);
        yield return Photo("06-he-leaves");
    }

    // The officer's profile, look and visits (The officer 1).
    void CheckTheOfficerIsSetUp()
    {
        CustomerSpawner spawner = FindAnyObjectByType<CustomerSpawner>();
        DayDefinition[] schedule = Field<DayDefinition[]>(spawner, "schedule");
        StoryVisit Visit(int day) => schedule?.FirstOrDefault(d => d != null && d.dayNumber == day)?.StoryVisitsOn(day)
            .FirstOrDefault(v => v?.who != null && v.who.PersistentId == OfficerStory.ProfileId);
        StoryVisit first = Visit(1), third = Visit(3);
        Check(first != null && third != null && third.arrivesAt <= .3f, $"the officer comes in on Day 1 ({(first != null ? first.arrivesAt.ToString("0.00") : "no")}) " +
              $"and Day 3 ({(third != null ? third.arrivesAt.ToString("0.00") : "no")}) (The officer 1)");
        CustomerProfile officer = first?.who ?? third?.who;
        Check(officer != null && officer.StandInLook == "Character_Male_Police" && officer.primaryVisitKind == RegularVisitKind.DrinkOnly
              && officer.lines != null && officer.lines.orderedDrink != null && officer.lines.orderedDrink.Any(l => l.Contains("second batch")),
            "his profile: the police look, a coffee, and the joke about the second batch on Day 1");
        GameObject customer = Field<GameObject>(spawner, "customerPrefab");
        PolygonNpcVisual visual = customer != null ? customer.GetComponent<PolygonNpcVisual>() : null;
        GameObject[] looks = Field<GameObject[]>(visual, "appearancePrefabs");
        Check(looks != null && looks.Any(l => l != null && l.name == "Character_Male_Police"), "the café's customers can wear his look (Customer.prefab)");
        Check(CustomerProfile.IsStandInLook("Character_Male_Police"), "and it's kept for him: nobody else wears it");
        NightLines.Scene deal = lines.FindScene(LodgerStory.DealScene);
        Check(deal != null && deal.lines.Contains("lodger.night0.12"), "Night 0's deal ends with the cop line (Barks 1)");
    }

    // ---------- the scare, held still (Round 4, 7 Nov 2026; his a7, n7 pick a) ----------

    // Ace's first scare, at her cupboard with the cups in hand: a moment after the take the creak upstairs (her lamp on), the
    // landing light, her steps down to the half landing; the Now line says "Hold still." until the landing light goes off,
    // 8-12 s after the creak. Ace doesn't move; she never notices him (no "Hm?", her mark under a third), and the Now line is
    // the errand's again. scaresAtTake, asleepAtTake: as they were at the take; dark: called when the landing light goes off.
    IEnumerator HoldStill(GraceAtHome atHome, int scaresAtTake, bool asleepAtTake, Action dark)
    {
        int noticesBefore = atHome.Notices, heardBefore = atHome.SoundsHeard;
        Check(atHome.TookAt > 0f && scaresAtTake == 0 && asleepAtTake,
            $"the take started the scare's clock, with her asleep; Ace's first scare (none on record before it)");
        yield return Until(() => atHome.ScareOn, NightScare.FirstDelay + 3f, "a moment after the take: a creak upstairs, her lamp on (the scare)");
        if (!lastWait) yield break;
        float after = atHome.ScareStartedAt - atHome.TookAt;
        Check(atHome.ScareTeaching && atHome.ScaresTonight == 1 && ledger.Scares == 1 && after >= NightScare.FirstDelay - .05f && after < NightScare.FirstDelay + 1f,
            $"...{after:0.0} s after the take, the first scare (it teaches); the record counts it ({ledger.Scares})");
        yield return NowLine(NightScare.HoldStill, "the Now line says to hold still");
        Check(guide.NowChip == "" && guide.NowText == NightScare.HoldStill, $"...the two words alone, no chip (\"{guide.NowText}\")");
        // 16 Nov 2026 (FX6, call B; claude/fx6-scare-plan-2026-11-16.md): at the creak Ace starts and his head turns to the sound, toward
        // her, as far as a neck turns (AceBody.LookToward); the body only: he holds still all the same (the checks below).
        AceBody body = movement.GetComponent<AceBody>();
        if (body != null && body.Worn && body.WearsSidekick)
        {
            while (Time.time < atHome.ScareStartedAt + .45f) yield return null;
            Vector3 toHer = atHome.EyeNow - body.HeadPoint;
            Vector3 facing = Quaternion.Euler(0f, body.BodyYaw, 0f) * Vector3.forward;
            float was = Vector3.Angle(facing, toHer), now = Vector3.Angle(body.HeadLooks, toHer);
            Check(Mathf.Abs(body.LastStartAt - atHome.ScareStartedAt) < .3f && body.LookWeight > .95f && (now < 30f || now < was - 15f),
                $"...Ace starts at the creak ({body.LastStartAt - atHome.ScareStartedAt:0.00} s after it) and his head turns to the sound: it looks {now:0}° from her (his body faces {was:0}°)");
        }
        else Note("Ace's start and his look at the creak not checked (no Sidekick body on)");
        GraceHouse house = GraceHouse.Instance;
        yield return Until(() => atHome.LandingLitAt > 0f && house.LampOn(GraceAtHome.LandingLightName), 6f, "the landing light switches on");
        yield return Until(() => house.LampOn(GraceAtHome.HallLightName) && house.LampOn("the back hall light"), 10f,
            "...at the top of her stairs her hall lights too (both pendants, one switch: QA's M5)");
        yield return Until(() => atHome.Feet.z > .3f && atHome.Feet.z < GraceHomePlan.Up - .1f, 8f, $"footsteps on her stairs: she comes down ({atHome.Doing})");
        yield return Photo("06c-hold-still-the-landing-light");
        // Ace holds still until the light goes off (Walk left the input at rest).
        Vector3 standing = movement.transform.position;
        float most = 0f, lowest = 9f, giveUp = Time.realtimeSinceStartup + NightScare.LightOffBy + 6f;
        while (atHome.LandingDarkAt < atHome.ScareStartedAt && Time.realtimeSinceStartup < giveUp)
        {
            most = Mathf.Max(most, atHome.Mark);
            if (atHome.ScareOn && atHome.Feet.z > .3f) lowest = Mathf.Min(lowest, atHome.Feet.z);
            yield return null;
        }
        float lit = atHome.LandingDarkAt - atHome.ScareStartedAt, tread = GraceNight.Points.TheScare.h;
        Check(atHome.LandingDarkAt >= atHome.ScareStartedAt && lit >= NightScare.LightOffFrom && lit <= NightScare.LightOffBy && lit <= 11.5f
              && !house.LampOn(GraceAtHome.LandingLightName) && !house.LampOn(GraceAtHome.HallLightName) && !house.LampOn("the back hall light"),
            $"the landing light and her hall lights go off together {lit:0.0} s after the creak ({NightScare.LightOffFrom:0}-{NightScare.LightOffBy:0}; the design's rule: by 11.5 s), she back up her stairs");
        Check(Mathf.Abs(lowest - tread) < .03f,
            $"she came down two treads of her upper flight and no further: {lowest:0.00} m up at the lowest (GraceNight.Points.TheScare: {tread:0.00}; her landing {GraceHomePlan.Up:0.0})");
        dark?.Invoke();
        Check(Flat(movement.transform.position - standing).magnitude < .05f && atHome.Notices == noticesBefore && atHome.SoundsHeard == heardBefore
              && atHome.Catches == 0 && most < GraceNight.Third,
            $"Ace held still and she never knew he was there: nothing heard, no \"Hm?\" (her mark at most {most:0.00})");
        yield return NowLine("Bring the reunion cups to the man at the bins", "the light off, the Now line is the errand's again", NoteIcons.Bins);
        yield return Photo("06d-the-landing-dark-again");
    }

    // The cups' sleeve inside her cups' cupboard as the plan draws it (GraceHomePlan.Cupboards' "cups", hung CupboardFrom to CupboardTo
    // up, two centimetres' give): out of plain sight. Her new house's cupboards are kit pieces, not one named carcass.
    static bool InsideTheCupboard(GraceHouse house, NightTrophy trophy, out string how)
    {
        how = "no cups drawn";
        if (trophy == null || trophy.visual == null) return false;
        Renderer[] sleeve = trophy.visual.GetComponentsInChildren<Renderer>(true);
        if (sleeve.Length == 0) return false;
        Bounds s = sleeve[0].bounds;
        foreach (Renderer r in sleeve) s.Encapsulate(r.bounds);
        var box = GraceHomePlan.Cupboards.First(c => c.cups);
        float x0 = float.MaxValue, x1 = float.MinValue, y0 = float.MaxValue, y1 = float.MinValue, z0 = float.MaxValue, z1 = float.MinValue;
        for (int i = 0; i < 8; i++)
        {
            Vector3 corner = new Vector3((i & 1) == 0 ? s.min.x : s.max.x, (i & 2) == 0 ? s.min.y : s.max.y, (i & 4) == 0 ? s.min.z : s.max.z);
            Vector3 p = house.Plan(corner);
            x0 = Mathf.Min(x0, p.x); x1 = Mathf.Max(x1, p.x); y0 = Mathf.Min(y0, p.y); y1 = Mathf.Max(y1, p.y); z0 = Mathf.Min(z0, p.z); z1 = Mathf.Max(z1, p.z);
        }
        const float give = .02f;
        how = $"the sleeve x {x0:0.00}-{x1:0.00}, y {y0:0.00}-{y1:0.00}, {z0:0.00}-{z1:0.00} m up; her cups' cupboard x {box.x0:0.00}-{box.x1:0.00}, " +
              $"y {box.y0:0.00}-{box.y1:0.00}, {GraceHomePlan.CupboardFrom:0.00}-{GraceHomePlan.CupboardTo:0.00} m";
        return x0 >= box.x0 - give && x1 <= box.x1 + give && y0 >= box.y0 - give && y1 <= box.y1 + give
               && z0 >= GraceHomePlan.CupboardFrom - give && z1 <= GraceHomePlan.CupboardTo + give;
    }

    // ---------- the Nerve card (Round 4, 7 Nov 2026; his N072: "'Learned: Nerve.' Like, what? This needs to be juicier") ----------

    // The lesson's moment goes to Builder J's lesson card (LessonMoment): the skill's picture, a sting, its line, and for Nerve the
    // straight face's bar with its green growing, from its width without Nerve to its width with it (LessonMoment.NerveGrowth).
    // Ace learned Nerve last night (Day 2's save): the moment plays again here, at the back door with the bag (nothing is saved:
    // it only shows), and the card's bar is found in the photo by its inks, its green measured before it grows and after.
    IEnumerator TheNerveCard()
    {
        LodgerStory.Lesson nerve = LodgerStory.FindLesson(LodgerStory.Nerve);
        if (nerve == null) { Check(false, "Nerve is one of his lessons"); yield break; }
        int shown = LessonMoment.Shown;
        LessonMoment.Learned(nerve);
        Check(LessonMoment.Shown == shown + 1 && LessonMoment.LastShown == LodgerStory.Nerve && LessonMoment.LastOnCard && NightCycle.NoteShowing != nerve.learned,
            $"Nerve's moment goes on the lesson card (\"{nerve.name}\", \"{nerve.card}\"), not the note");
        yield return Seconds(.38f);  // in, before its green grows (from 0.45 s)
        int before = -1, after = -1;
        string beforeOrder = "", afterOrder = "";
        yield return CardBar((g, o) => { before = g; beforeOrder = o; });
        yield return Seconds(1.5f);  // grown (by 1.45 s), before it flies off (from 4 s)
        yield return CardBar((g, o) => { after = g; afterOrder = o; });
        Vector2 growth = LessonMoment.NerveGrowth;
        Check(before > 0 && after >= before * 1.8f,
            $"on the card the straight face's green grows: {before} px of green across its bar (\"{beforeOrder}\"), then {after} (\"{afterOrder}\"); " +
            $"{growth.x:0.0%} of the bar to {growth.y:0.0%}");
        yield return Seconds(1.1f);  // its line comes at 2.6 s
        yield return Photo("02b-the-nerve-card");
        yield return Seconds(2f);    // gone to the notebook's corner by 4.5 s
        yield return Photo("02c-the-nerve-card-gone");
    }

    // The lesson card's bar in this frame, found by its inks: of the rows across the middle half of the screen with red and
    // green on them, the one with the most green: how many pixels of green, and the inks' order along it.
    IEnumerator CardBar(Action<int, string> result)
    {
        yield return new WaitForEndOfFrame();
        Texture2D shot = ScreenCapture.CaptureScreenshotAsTexture();
        Color32[] px = shot.GetPixels32();
        int w = shot.width, h = shot.height, most = 0, at = -1;
        string order = "";
        for (int y = h / 4; y < h * 3 / 4; y++)
        {
            int[] counts = InksAlong(px, w, y, w / 5, w * 4 / 5, out string runs);
            if (counts[3] < 3 || counts[0] <= most) continue;
            most = counts[0];
            at = y;
            order = runs;
        }
        Destroy(shot);
        Note(at >= 0 ? $"the lesson card's bar: row {at} of {h}, {most} px of green, \"{order}\"" : "no row across the middle with the card's red and green");
        result?.Invoke(at >= 0 ? most : 0, order);
    }

    // ---------- the meter's four colours, as photographed (Round 4, 7 Nov 2026) ----------

    static readonly Color[] MeterInks = { StraightFaceUI.GreenInk, StraightFaceUI.YellowInk, StraightFaceUI.OrangeInk, StraightFaceUI.RedInk };
    const string InkLetters = "GYOR";

    /// <summary>
    /// The pixels along the middle row of <paramref name="rect"/> (screen pixels) in a photo, each named by the nearest of the
    /// meter's four inks within a small distance, or none (the needle, a tick, an edge's blend): how many of each (green,
    /// yellow, orange, red), and the order of their runs from left to right ("ROYGYOR"), runs under 2 px left out and a run
    /// carried on over the needle. Public: the Night 1 check reads its meter with it too.
    /// </summary>
    public static int[] InksAlong(Texture2D shot, Rect rect, out string order)
    {
        order = "";
        if (shot == null || rect.width < 6f || rect.height < 2f) return new int[4];
        int y = Mathf.Clamp(Mathf.RoundToInt(rect.center.y), 0, shot.height - 1);
        int x0 = Mathf.Clamp(Mathf.CeilToInt(rect.xMin) + 2, 0, shot.width - 1), x1 = Mathf.Clamp(Mathf.FloorToInt(rect.xMax) - 2, 0, shot.width - 1);
        return InksAlong(shot.GetPixels32(), shot.width, y, x0, x1, out order);
    }

    /// <summary>The same along row <paramref name="y"/> of a photo's pixels (<paramref name="width"/> wide), from x0 to x1.</summary>
    public static int[] InksAlong(Color32[] px, int width, int y, int x0, int x1, out string order)
    {
        var counts = new int[4];
        var runs = new StringBuilder();
        order = "";
        if (px == null || width <= 0 || y < 0 || (y + 1) * width > px.Length) return counts;
        int current = -1, length = 0;
        void Close()
        {
            if (current >= 0 && length >= 2 && (runs.Length == 0 || runs[runs.Length - 1] != InkLetters[current])) runs.Append(InkLetters[current]);
        }
        for (int x = Mathf.Max(0, x0); x <= Mathf.Min(width - 1, x1); x++)
        {
            Color32 c = px[y * width + x];
            float r = c.r / 255f, g = c.g / 255f, b = c.b / 255f;
            int best = -1;
            float nearest = .012f;
            for (int i = 0; i < MeterInks.Length; i++)
            {
                float dr = r - MeterInks[i].r, dg = g - MeterInks[i].g, db = b - MeterInks[i].b, d = dr * dr + dg * dg + db * db;
                if (d < nearest) { nearest = d; best = i; }
            }
            if (best < 0) continue;
            counts[best]++;
            if (best == current) { length++; continue; }
            Close();
            current = best;
            length = 1;
        }
        Close();
        order = runs.ToString();
        return counts;
    }

    // The four inks along rect's middle row in this frame, once it's drawn.
    IEnumerator Inks(Rect rect, Action<int[], string> result)
    {
        yield return new WaitForEndOfFrame();
        Texture2D shot = ScreenCapture.CaptureScreenshotAsTexture();
        int[] counts = InksAlong(shot, rect, out string order);
        Destroy(shot);
        Note($"the bar photographed at {rect.xMin:0}-{rect.xMax:0} px across, {rect.center.y:0} up: green {counts[0]}, yellow {counts[1]}, orange {counts[2]}, red {counts[3]} px; \"{order}\"");
        result?.Invoke(counts, order);
    }

    // ---------- the meter ----------

    // A steady player: stop the needle in the green (its middle four fifths: Round 4's green is small, 5.5 cm of 54 on the
    // gnome's bar without Nerve, so the window is the green itself, not its middle half, or a slow frame steps over it).
    IEnumerator Hold(StraightFaceMeter meter)
    {
        float giveUp = Time.realtimeSinceStartup + meter.Patience + MorningFace.GrowSeconds + 2f;
        while (!meter.Stopped && Time.realtimeSinceStartup < giveUp)
        {
            if (meter.Elapsed > 0f && Mathf.Abs(meter.Needle - meter.GreenCentre) < meter.Green * .4f) meter.Stop();
            yield return null;
        }
    }

    string TitleShowing()
    {
        object ui = typeof(StraightFaceUI).GetField("instance", BindingFlags.Static | BindingFlags.NonPublic)?.GetValue(null);
        TMP_Text title = Field<TMP_Text>(ui, "title");
        return title != null && title.gameObject.activeInHierarchy ? title.text ?? "" : "";
    }

    // The meter's title's colour (Round 4: the result's word in the colour of the band the needle stopped in).
    static Color TitleColour()
    {
        object ui = typeof(StraightFaceUI).GetField("instance", BindingFlags.Static | BindingFlags.NonPublic)?.GetValue(null);
        TMP_Text title = Field<TMP_Text>(ui, "title");
        return title != null ? title.color : Color.clear;
    }

    // ---------- driving Ace ----------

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

    // A key pressed and let go the way a player does it (the Game view has the keyboard).
    static IEnumerator PressKey(Key key)
    {
        InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState(key));
        yield return null;
        yield return null;
        InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState());
        yield return null;
    }

    // 26 Oct 2026 (Icons 2): the night's real notebook page (NightWalk's), opened: tonight's entry wears its thing's chip, first in
    // its line; a photo; closed again. Words only without the icon sheet. 2 Nov 2026 (his D10): the Now line wears lineIcon (on
    // Night 2, the notebook's key: it points here), and the page holds where the thing is: its second tonight entry is her house,
    // titled with its address, with where in it.
    IEnumerator PageMatches(string icon, string lineIcon, string photo)
    {
        NightNotebook page = NightWalk.Instance != null ? NightWalk.Instance.NotebookPage : null;
        if (page == null) { Check(false, "the night has its notebook page (NightWalk.NotebookPage)"); yield break; }
        page.Show(true);
        yield return null;
        yield return null;
        NightNotebook.Shown top = page.Visible.Count > 0 ? page.Visible[0] : null;
        NightNotebook.Shown where = page.Visible.Count > 1 ? page.Visible[1] : null;
        if (PadInput.IconsAvailable)
            Check(page.Open && top != null && top.entry.now && top.chip == icon && page.TonightChip == icon && NightCycle.NowIcon == lineIcon
                  && top.line.text.StartsWith(NoteIcons.Tag(icon) + " ", StringComparison.Ordinal),
                $"the notebook page, opened: tonight's entry ({top?.entry.key}) wears its thing's chip, {icon} (the page: \"{page.TonightChip}\"); the Now line wears {lineIcon} (\"{NightCycle.NowIcon}\")");
        else
            Check(page.Open && top != null && top.entry.now && top.chip == "", "the notebook page, opened: no icon sheet, so tonight's entry is words alone");
        string address = "12 " + StreetNames.Name(LodgerStory.GraceStreet);
        Check(where != null && where.entry.now && where.entry.key == NoteSubjects.GraceHouse && NightNotebook.Shown.Words(where.title) == address
              && NightNotebook.Shown.Words(where.line).Length > 0,
            $"...and it holds where they are: \"{NightNotebook.Shown.Words(where?.title)}\" (her house, the address), \"{NightNotebook.Shown.Words(where?.line)}\"");
        // Round 4 (7 Nov 2026; his n7 pick a, "the notebook's clue says where"): with her neighbour's word in the notebook, the
        // line for her house is the spot, not the room.
        NoteSubjects.Errand cupsWhere = NoteSubjects.FindErrand(NightThings.GraceCups);
        string spot = NightNotebook.Shown.Words(where?.line);
        Check(cupsWhere != null && saves.Notebook.Knows(cupsWhere.clue) && spot == cupsWhere.whereKnown,
            $"...where in it, by her neighbour's word: \"{spot}\" (\"{NotebookEntries.GossipFor(NotebookEntries.GossipGraceCups)?.fact}\")");
        yield return Photo(photo);
        page.Show(false);
        yield return null;
        Check(!page.Open, "...and closed again");
    }

    // 2 Nov 2026 (his D10): the Now line points at the notebook from above and in first person alike: the same words, the notebook's
    // key first, drawn (it is the HUD's line, not the world's). Photographed in both.
    IEnumerator SeeNotesInBothViews(LodgerStory.Favour favour)
    {
        string words = LodgerStory.SeeNotes(favour), key = NightCycle.NotebookKeyIcon;
        if (view == null || guide == null) { Check(false, "the Now line in both views (no view or no guide in the scene)"); yield break; }
        bool wasFirstPerson = view.FirstPersonSelected;
        foreach (bool firstPerson in new[] { false, true })
        {
            if (view.FirstPersonSelected != firstPerson) view.SetFirstPerson(firstPerson);
            yield return Seconds(1.2f);
            string how = firstPerson ? "in first person" : "from above";
            Check(view.FirstPersonSelected == firstPerson && guide.CardShowing && guide.NightLine && guide.NowText == words
                  && (!PadInput.IconsAvailable || key.Length > 0 && guide.NowChip == key),
                $"{how}: the Now line reads \"{Short(guide.NowText)}\", the notebook's key first ({guide.NowChip})");
            yield return Photo(firstPerson ? "04e-see-notes-first-person" : "04d-see-notes-from-above");
        }
        if (view.FirstPersonSelected != wasFirstPerson) { view.SetFirstPerson(wasFirstPerson); yield return Seconds(1f); }

        // ...and with a pad in hand: the same words, the pad's own notebook button first (ControlHints.NotebookPage), never the
        // keyboard's N. A virtual pad is plugged in first (with none connected PadInput puts its flag back on the next frame, as
        // BenchWordsCheck found), then the flag is set; both are put back.
        MethodInfo setPad = typeof(PadInput).GetProperty("UsingPad", BindingFlags.Static | BindingFlags.Public)?.GetSetMethod(true);
        if (setPad == null || !PadInput.IconsAvailable || PadInput.UsingPad)
        {
            Note("the pad's look of the line isn't checked (" + (setPad == null ? "PadInput's flag can't be set" : !PadInput.IconsAvailable ? "no icon sheet" : "a pad was already in hand") + ")");
            yield break;
        }
        Gamepad labPad = InputSystem.AddDevice<Gamepad>("Night 2 lab pad");
        setPad.Invoke(null, new object[] { true });
        yield return Seconds(.4f);
        string padKey = NightCycle.NotebookKeyIcon;
        Check(PadInput.UsingPad && padKey.Length > 0 && padKey != key && guide.NowText == words && guide.NowChip == padKey,
            $"with a pad in hand: \"{Short(guide.NowText)}\", the pad's notebook button first ({guide.NowChip}; the keyboard's is {key})");
        yield return Photo("04f-see-notes-pad");
        setPad.Invoke(null, new object[] { false });
        InputSystem.RemoveDevice(labPad);
        yield return Seconds(.3f);
    }

    // The Now line (DayOneGuideUI, top left) says this, within its budget, at the line's size.
    IEnumerator NowLine(string words, string what, string icon = null)   // 26 Oct 2026 (Icons on notes): icon, the chip expected
    {
        if (guide == null) { Check(false, what + " (no guide in the scene)"); yield break; }
        yield return Until(() => guide.CardShowing && guide.NightLine && guide.NowText.StartsWith(words, StringComparison.Ordinal), 4f, $"{what}: \"{words}\"");
        if (!lastWait) { Note($"the Now line reads \"{Short(guide.NowText)}\""); yield break; }
        // 20 Oct: the budget is the step's; the notebook's nudge after " · " (an icon and "notes") is the line's chrome, not a step.
        string stepWords = guide.NowText.Split(new[] { " · " }, StringSplitOptions.None)[0];
        Check(!WordBudget.Over(stepWords, WordBudget.NowLine) && Mathf.Abs(guide.LineSize - DayOneGuideUI.CompactSize) < .01f,
            $"...within the Now line's budget, at {guide.LineSize:0} px ({WordBudget.Report(stepWords, WordBudget.NowLine)})");
        // 26 Oct 2026 (Icons on notes): the state's chip before the words (NoteIcons), and the words measured without it.
        if (icon != null && PadInput.IconsAvailable)
            Check(guide.NowChip == icon && NightCycle.NowIcon == icon && guide.CardText.StartsWith(NoteIcons.Tag(icon), StringComparison.Ordinal)
                  && NoteIcons.Tag(icon).Length > 0 && !NoteIcons.HasIcon(guide.NowText.Split(new[] { " · " }, StringSplitOptions.None)[0]),
                $"...with its chip first: {icon} (drawn: \"{guide.NowChip}\"; the night's: \"{NightCycle.NowIcon}\")");
    }

    static List<Vector3> Plan(GraceHouse house, params (float X, float Y)[] stops) => stops.Select(s => house.World(s.X, s.Y)).ToList();

    // Her street front's old plan metres, laid out from her street door (the street frame): where they are on the street.
    static List<Vector3> Street(GraceHouse house, params (float X, float Y)[] oldStops) =>
        oldStops.Select(s => { Vector3 p = GraceAtHome.FromTheOldPlan(s.X, s.Y); return house.Street(p.x, p.y); }).ToList();

    static Vector3 OldStreet(GraceHouse house, Vector2 old, float z)
    {
        Vector3 p = GraceAtHome.FromTheOldPlan(old.x, old.y, z);
        return house.Street(p.x, p.y, p.z);
    }

    // The ground under a world point (the night's solid pavement, her steps), looked for from just above it.
    static Vector3 Ground(Vector3 at)
    {
        if (Physics.Raycast(at + Vector3.up * 2f, Vector3.down, out RaycastHit hit, 4f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            at.y = hit.point.y;
        return at;
    }

    // The way a player steers: a direction on screen, turned by the camera's yaw.
    void Steer(Vector3 target)
    {
        Vector3 to = Flat(target - movement.transform.position);
        if (to.sqrMagnitude < 1e-6f) { movement.ScriptedInput = Vector2.zero; return; }
        Vector3 local = Quaternion.Euler(0f, -view.MovementYaw, 0f) * to.normalized;
        movement.ScriptedInput = new Vector2(local.x, local.z);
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

    static CustomerBrain FindRegular(string id)
    {
        foreach (CustomerBrain brain in FindObjectsByType<CustomerBrain>(FindObjectsInactive.Exclude))
            if (brain != null && brain.Identity != null && brain.Identity.Profile != null && brain.Identity.Profile.PersistentId == id)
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
        catch (Exception e) { Debug.LogWarning("[Night 2 check] Could not write the report: " + e.Message); }
        if (failures == 0) Debug.Log($"[Night 2 check] All {checks} checks passed. {folder}\n{text}");
        else Debug.LogError($"[Night 2 check] {failures} of {checks} checks FAILED. {folder}\n{text}");
        Destroy(gameObject);
    }

    // The lab rule (1 Nov 2026, LabConsole): every warning and error logged while the check runs is heard, from the start.
    LabConsole console;
    void OnEnable() { if (console == null) console = new LabConsole("[Night 2 check]"); }

    void OnDestroy()
    {
        if (movement != null) { movement.ScriptedInput = null; movement.ScriptedSneak = null; }
        if (console != null) { console.Dispose(); console = null; }
    }
}
