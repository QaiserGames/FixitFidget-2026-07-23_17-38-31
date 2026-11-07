using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UI;

// ---------------------------------------------------------------------------
// THE NIGHT'S POINTER AND THE NOTEBOOK'S TASK: A PLAY CHECK (his playtest of 6 Nov 2026; his picks n6 a and n5 a)
//
//   Fixit Fidget > Night > Night pointer - Play check (lab, drives itself)   (NightPointerSteps)
//
// His words, Night 2: "All we could do is just kind of do like an arrow that tells where the player should go at night if he wants
// to" (M69); his pick: "A press on the notebook key shows the arrow for three seconds" (n6 a), with D10 standing (the addresses live
// in the notebook). And "the notebook itself should be like an objective" (M42; n5 a: the page opens on tonight's task, big).
// From Day 2's recap of the Night 2 lab's own made-up save (NightTwoSteps.DayTwoRecap: the man met, Barnaby given, the cups next),
// with a virtual pad in hand (the key is D-pad up), the night is driven and photographed:
//   1. at the back door with the bag: no arrow before any press, from above and in first person (no arrow otherwise);
//   2. D-pad up: the page opens on its task ("Take the rubbish out the back door", the door's chip, big, above the entries) and
//      the dart shows beside Ace, pointing on the screen the way to the café's back door (within 20°), on the screen, a thumb wide,
//      seen in pixels (its amber in its box, against the same box once it's gone); the key again closes the page and shows the way
//      afresh; ○ closes it without; three seconds after a press the dart has faded and stays gone;
//   3. out the back with the bag: the way to the bins, and the task "Put the bag in the bins";
//   4. "Bin it" with the page open: his scene closes it as it begins (3.1 on Night 2: his verdict, then the ask); while he talks
//      the key opens the page (his scene waits behind it) and shows no way (there's nowhere to go while he talks);
//   5. the cups to take: the Now line still says "Grace's cups: see notes" (D10), the page's task is the errand, "Grace's cups",
//      the address is the page's (its second entry "12 West Street"), and the dart points the way to her front door from above;
//   6. in first person, round the crosshair: her door ahead, to his right, behind him (the dart above, right of and below the
//      crosshair, within 20°).
// Photos and report.txt go to Logs/Night/night-pointer-check-<time>/. Nothing is saved in the scene; the lab save is the only file
// the game writes.
// ---------------------------------------------------------------------------
public sealed class NightPointerCheck : PlayLab
{
    public const string PendingKey = "FixitFidget.NightPointer.Check";

    protected override string Title => "The night's pointer and the notebook's task (N6, N5) - play check";
    protected override string Tag => "[Night pointer check]";

#if UNITY_EDITOR
    // Asked for by the editor (NightPointerSteps) for this lab Play session: start once the scene is up.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void StartFromTheEditor()
    {
        if (PlayerPrefs.GetInt(PendingKey, 0) == 0) return;
        PlayerPrefs.DeleteKey(PendingKey);
        PlayerPrefs.Save();
        if (!CafeLab.Active)
        {
            Debug.LogWarning("[Night pointer check] The check was asked for outside a lab session; it only runs in the lab.");
            return;
        }
        var go = new GameObject("Night pointer check (this Play session only)");
        var check = go.AddComponent<NightPointerCheck>();
        check.folder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Logs", "Night", $"night-pointer-check-{DateTime.Now:yyyy-MM-dd_HHmmss}"));
    }
#endif

    const BindingFlags Any = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
    /// <summary>The dart's drawn direction within this of the way, on the screen (degrees).</summary>
    const float AngleSlack = 20f;

    PlayerMovement movement;
    CafeViewMode view;
    NightZeroSet set;
    NightNotebook page;
    NightPointer pointer;
    Rect lastBox;
    float lastAmber;

    protected override IEnumerator Run()
    {
        // ---------- Day 2's recap ----------
        yield return Until(() => DayClock.Instance != null && DayClock.Instance.DayOver && RecapShowing(), 15f, "the lab opened on Day 2's recap");
        if (!lastWait) yield break;
        movement = FindAnyObjectByType<PlayerMovement>();
        view = movement != null ? movement.GetComponent<CafeViewMode>() : null;
        set = NightZeroSet.Instance;
        SaveManager saves = SaveManager.Instance;
        NightLedger ledger = saves != null ? saves.Night : null;
        Check(movement != null && view != null && set != null && set.binSpot != null && ledger != null && ledger.MetHim,
            "Ace, the bins (Bins 1) and Day 2's record (the man met) are in the scene");
        if (movement == null || view == null || set == null || ledger == null) yield break;
        if (view.FirstPersonSelected) view.SetFirstPerson(false);
        RecapButton().onClick.Invoke();
        yield return Until(() => NightCycle.Instance != null && NightCycle.Instance.Now == NightCycle.Phase.Night, 12f, "the recap's button began Night 2");
        if (!lastWait) yield break;
        NightZero zero = NightZero.Instance;
        NightWalk walk = NightWalk.Instance;
        pointer = walk != null ? walk.Pointer : null;
        page = walk != null ? walk.NotebookPage : null;
        Check(zero != null && zero.Now == NightZero.Step.AtTheDoor && NightCarry.Current != null && NightCarry.Current.HeldId == NightZero.BagId,
            "Night 2 opens inside the back door with the bin bag");
        Check(pointer != null && page != null, "the night has its pointer (NightPointer) and its notebook page");
        if (zero == null || pointer == null || page == null) yield break;
        yield return Seconds(1.6f);   // the fade in

        // ---------- 1. no arrow otherwise ----------
        yield return NoArrowFor(2f, "before any press, from above");
        view.SetFirstPerson(true);
        yield return Seconds(1.2f);
        yield return NoArrowFor(1.5f, "before any press, in first person");
        view.SetFirstPerson(false);
        yield return Seconds(1.2f);

        // ---------- 2. the bag in hand: the way to the back door ----------
        PlugInPad("Night pointer check pad");
        yield return Frames(3);
        Vector3 backDoor = set.outsideDoor.position;   // out through the back door: the spot just outside it
        yield return PadPress(GamepadButton.DpadUp);
        Check(page.Open && PadInput.UsingPad, "D-pad up (the notebook's key on a pad) opened the page");
        CheckTask("Take the rubbish out the back door", "the bag in hand");
        yield return PointsAt(backDoor, NoteStage.BagToDoor, false, "the bag in hand, from above: the way to the café's back door", "01-from-above-the-back-door");
        float before = pointer.Age;
        yield return PadPress(GamepadButton.DpadUp);
        Check(!page.Open && pointer.Showing && pointer.Age < before && pointer.Age < .4f,
            $"the key again closed the page and showed the way afresh ({pointer.Age:0.00} s old, it was {before:0.00} s)");
        yield return Fades("the bag in hand, from above");

        // ---------- 3. out the back with the bag: the way to the bins ----------
        Press();
        yield return Until(() => zero.Now == NightZero.Step.Outside, 3f, "E took Ace out on Back Street");
        yield return Seconds(1.4f);   // the blink, and the camera's turn
        yield return PadPress(GamepadButton.DpadUp);
        CheckTask("Put the bag in the bins", "outside with the bag");
        yield return PointsAt(set.binSpot.position, NoteStage.BagToBins, false, "outside with the bag, from above: the way to the bins", "02-from-above-the-bins");
        before = pointer.Age;
        yield return PadPress(GamepadButton.East);
        Check(!page.Open && pointer.Age >= before, $"○ closed the page and didn't show the way again (only the page's key does: {pointer.Age:0.00} s old)");
        yield return Fades("outside with the bag");

        // ---------- 4. "Bin it" with the page open: his scene has the screen; no way while he talks ----------
        yield return Walk(new List<Vector3> { new Vector3(6.25f, 0f, 20.2f), set.binSpot.position }, new List<float> { .35f, .25f }, "to the dumpster's near half");
        yield return Until(() => zero.CanBinIt, 3f, "\"Bin it\" is offered");
        yield return PadPress(GamepadButton.DpadUp);
        yield return Frames(3);
        Check(page.Open && !pointer.Showing,
            $"at the dumpster the key opens the page and shows no way: Ace is there ({Flat(set.binSpot.position - view.AceFeet).magnitude:0.00} m from it; none within {NightPointer.Near:0.0} m)");
        Press();
        yield return Until(() => Barks.ScenePlaying, 8f, "his scene began (his verdict, then the ask)");
        if (!lastWait) yield break;
        yield return Until(() => !page.Open, .5f, "3.1: his scene, holding Ace, closed the page as it began");
        bool triedDuring = false;
        float sceneStart = Time.realtimeSinceStartup;
        while (Barks.ScenePlaying && Time.realtimeSinceStartup - sceneStart < 60f)
        {
            if (Barks.Choosing)
            {
                yield return Until(() => Barks.ChipsUp, 3f, "Ace's replies come up");
                yield return Seconds(.35f);
                if (!Barks.PickHighlighted()) Barks.Choose(0);
                yield return Seconds(.3f);
                continue;
            }
            if (!triedDuring)
            {
                triedDuring = true;
                int line = Barks.SceneLine;
                yield return PadPress(GamepadButton.DpadUp);
                bool opened = page.Open;
                yield return Seconds(.6f);
                bool noWay = !pointer.Showing;
                bool waited = Barks.SceneLine == line;
                yield return PadPress(GamepadButton.DpadUp);
                Check(opened && noWay && waited && !page.Open,
                    $"while he talks the key opens the page (his scene waits: line {line}) and shows no way ({(noWay ? "none" : "A DART")}); the key closes it again");
                continue;
            }
            yield return Seconds(.85f);
            if (!Barks.Choosing) Barks.Advance();
        }
        yield return Until(() => zero.Now == NightZero.Step.Done && !NightZero.Pending, 4f, "his scene is over");
        yield return Seconds(1.2f);

        // ---------- 5. the cups to take: the task is the errand, the address the page's, the way to her door ----------
        LodgerStory.Favour favour = LodgerStory.FindFavour(NightThings.GraceCups);
        string seeNotes = LodgerStory.SeeNotes(favour);
        Check(LodgerStory.Errand(ledger) == NightThings.GraceCups && NightCycle.NowLine == seeNotes,
            $"D10 stands: the Now line says \"{Short(NightCycle.NowLine)}\" (expected \"{seeNotes}\")");
        HomeDoor door = HomeDoor.Find(walk.homeHours.graceHomeId);
        Check(door != null, "Grace's front door is in the scene");
        if (door == null) yield break;
        yield return PadPress(GamepadButton.DpadUp);
        CheckTask(seeNotes.EndsWith(": see notes", StringComparison.Ordinal) ? seeNotes.Substring(0, seeNotes.Length - ": see notes".Length) : seeNotes,
            "the cups to take (Night 2)");
        NightNotebook.Shown where = page.Visible.Count > 1 ? page.Visible[1] : null;
        Check(where != null && where.entry.key == NoteSubjects.GraceHouse && NightNotebook.Shown.Words(where.title) == door.Address,
            $"...and the address is the page's, under the task: \"{NightNotebook.Shown.Words(where?.title)}\" (D10)");
        yield return PointsAt(door.DoorPoint, NoteStage.ToTake, false, "the cups to take, from above: the way to her front door", "03-from-above-her-door");
        yield return PadPress(GamepadButton.DpadUp);
        yield return Fades("the cups to take, from above");

        // ---------- 6. in first person: round the crosshair ----------
        view.SetFirstPerson(true);
        yield return Until(() => view.FirstPersonSelected, 2f, "V: first person");
        yield return Seconds(1f);
        Vector3 toDoor = Flat(door.DoorPoint - view.AceFeet);
        float doorYaw = Mathf.Atan2(toDoor.x, toDoor.z) * Mathf.Rad2Deg;
        var headings = new (float turn, string what, string photo)[]
        {
            (0f, "her door ahead: the dart above the crosshair", "04-first-person-ahead"),
            (-90f, "her door to his right: the dart right of the crosshair", "05-first-person-right"),
            (180f, "her door behind him: the dart below the crosshair", "06-first-person-behind"),
        };
        foreach (var h in headings)
        {
            view.LookTo(doorYaw + h.turn, 0f);
            yield return Frames(4);
            yield return PadPress(GamepadButton.DpadUp);
            yield return PointsAt(door.DoorPoint, NoteStage.ToTake, true, "in first person, " + h.what, h.photo);
            if (page.Open) yield return PadPress(GamepadButton.DpadUp);
        }
        yield return Fades("in first person");
        view.SetFirstPerson(false);
        yield return Seconds(1f);
        Note(pointer.Describe());
        Note(page.Describe());
    }

    protected override void Restore()
    {
        if (movement != null) movement.ScriptedInput = null;
        if (page != null && page.Open) page.Show(false);
    }

    // ---------- the pointer ----------

    // Nothing of it on the screen for these seconds.
    IEnumerator NoArrowFor(float seconds, string when)
    {
        bool none = true;
        float until = Time.realtimeSinceStartup + seconds;
        while (Time.realtimeSinceStartup < until)
        {
            none &= !pointer.Showing;
            yield return null;
        }
        Check(none, $"no arrow otherwise: {when} ({seconds:0.0} s watched)");
    }

    // A press just showed it: where it points (the place, its stage), which way it's drawn on the screen against the way worked out
    // here, where it sits (round the crosshair, or beside Ace), its size, and in pixels (lesson 6: found in the settled frame).
    IEnumerator PointsAt(Vector3 place, NoteStage stage, bool firstPerson, string when, string photo)
    {
        yield return Until(() => pointer.Showing && pointer.Alpha > .95f, 1f, $"{when}: the way shows within a second of the press");
        if (!lastWait) yield break;
        yield return Frames(2);
        Camera cam = Camera.main;
        if (cam == null) { Check(false, $"{when}: a camera to look from"); yield break; }
        Vector3 feet = view.AceFeet;
        Vector3 way = Flat(place - feet).normalized;
        float expected;
        if (firstPerson) expected = Vector3.SignedAngle(Flat(cam.transform.forward).normalized, way, Vector3.up);
        else
        {
            Vector3 a = cam.WorldToScreenPoint(feet), b = cam.WorldToScreenPoint(feet + way);
            expected = Mathf.Atan2(b.x - a.x, b.y - a.y) * Mathf.Rad2Deg;
        }
        float off = Mathf.Abs(Mathf.DeltaAngle(pointer.ScreenAngle, expected));
        bool aimed = Flat(pointer.Target - place).magnitude < .6f && pointer.Stage == stage;
        Rect box = pointer.ScreenRect;
        bool onScreen = box.xMin >= 0f && box.yMin >= 0f && box.xMax <= Screen.width && box.yMax <= Screen.height;
        float tall = box.height * 1080f / Mathf.Max(1f, Screen.height);
        // Where it sits: round the crosshair in first person (at its distance, on the side the way is); beside Ace from above.
        Vector2 middle = new Vector2(Screen.width * .5f, Screen.height * .5f);
        Vector3 aceOnScreen = cam.WorldToScreenPoint(feet + Vector3.up * .9f);
        float from = firstPerson ? Vector2.Distance(pointer.ScreenCentre, middle) : Vector2.Distance(pointer.ScreenCentre, new Vector2(aceOnScreen.x, aceOnScreen.y));
        float fromRef = from * 1080f / Mathf.Max(1f, Screen.height);
        bool sits = firstPerson ? Mathf.Abs(fromRef - NightPointer.AroundCrosshair) < 12f : fromRef >= NightPointer.AroundAceMin - 12f && fromRef <= NightPointer.AroundAceMax + 12f;
        Check(aimed && pointer.FirstPerson == firstPerson && off <= AngleSlack && onScreen && tall >= NightPointer.ArrowSize - 1f && sits,
            $"{when}: it points at {pointer.TargetName} ({pointer.Stage}; the place {Flat(pointer.Target - place).magnitude:0.00} m from the one expected), " +
            $"drawn at {pointer.ScreenAngle:0}° on the screen against the way's {Mathf.Repeat(expected, 360f):0}° ({off:0}° off, at most {AngleSlack:0}), " +
            $"{(firstPerson ? "round the crosshair" : "beside Ace")} {fromRef:0} px from {(firstPerson ? "it" : "him")}, {tall:0} px tall at 1080p, " +
            $"{(onScreen ? "on the screen" : "OFF THE SCREEN")}");
        yield return new WaitForEndOfFrame();
        Texture2D shot = ScreenCapture.CaptureScreenshotAsTexture();
        lastBox = box;
        lastAmber = AmberShare(shot, box);
        Destroy(shot);
        Check(lastAmber >= .08f, $"{when}: the dart is there in pixels: {lastAmber:P0} of its box is its amber");
        yield return Photo(photo);
    }

    // After a press, the dart fades and is gone by ShowFor, and stays gone: there is no arrow otherwise. In pixels too (the box the
    // dart was last measured in has lost its amber).
    IEnumerator Fades(string when)
    {
        yield return Until(() => !pointer.Showing, NightPointer.ShowFor + .6f, $"{when}: the way fades and is gone by {NightPointer.ShowFor:0} s after the press");
        float goneAt = pointer.Age;
        Check(lastWait && (goneAt <= NightPointer.ShowFor + .2f || !pointer.Where(out _, out _, out _)),
            $"{when}: ...gone {goneAt:0.00} s after the press (by {NightPointer.ShowFor:0.0} s; sooner only where there's nowhere to go)");
        bool stayed = true;
        float until = Time.realtimeSinceStartup + 1f;
        while (Time.realtimeSinceStartup < until)
        {
            stayed &= !pointer.Showing;
            yield return null;
        }
        if (lastBox.width > 0f)
        {
            yield return new WaitForEndOfFrame();
            Texture2D shot = ScreenCapture.CaptureScreenshotAsTexture();
            float after = AmberShare(shot, lastBox);
            Destroy(shot);
            Check(stayed && after < lastAmber * .5f + .01f, $"{when}: ...and it stays gone (its box's amber {lastAmber:P0} then, {after:P0} now)");
            lastBox = default;
        }
        else Check(stayed, $"{when}: ...and it stays gone");
    }

    // The share of a screen box's pixels that are the dart's amber (BenchOutline.Guide, #FFB238), in a frame's photo.
    static float AmberShare(Texture2D shot, Rect box)
    {
        if (shot == null) return 0f;
        int x0 = Mathf.Clamp(Mathf.FloorToInt(box.xMin), 0, shot.width - 1), x1 = Mathf.Clamp(Mathf.CeilToInt(box.xMax), 0, shot.width - 1);
        int y0 = Mathf.Clamp(Mathf.FloorToInt(box.yMin), 0, shot.height - 1), y1 = Mathf.Clamp(Mathf.CeilToInt(box.yMax), 0, shot.height - 1);
        if (x1 <= x0 || y1 <= y0) return 0f;
        Color32[] pixels = shot.GetPixels32();
        int amber = 0, total = 0;
        for (int y = y0; y <= y1; y++)
            for (int x = x0; x <= x1; x++)
            {
                Color32 c = pixels[y * shot.width + x];
                total++;
                if (c.r >= 225 && c.g >= 150 && c.g <= 205 && c.b <= 110) amber++;
            }
        return total > 0 ? amber / (float)total : 0f;
    }

    // N5: the page opened on tonight's task, big and first: these words (the Now line's, its "see notes" aside), its chip first.
    void CheckTask(string words, string when)
    {
        TMP_Text task = page.Task;
        bool above = false;
        if (task != null && page.Visible.Count > 0)
        {
            var mine = new Vector3[4];
            var row = new Vector3[4];
            task.rectTransform.GetWorldCorners(mine);
            page.Visible[0].row.GetWorldCorners(row);
            above = mine[0].y >= row[1].y - 1f;
        }
        string chip = NightCycle.NowIcon == NightCycle.NotebookKeyIcon ? NoteIcons.ForThing(LodgerStory.Errand(SaveManager.Instance.Night)) : NightCycle.NowIcon;
        Check(page.Open && page.TaskShowing && page.TaskWords == words && task != null && task.fontSize >= NightNotebook.TaskSize - .01f
              && (!PadInput.IconsAvailable || page.TaskChip == chip) && above,
            $"N5, {when}: the page opens on tonight's task, big ({(task != null ? task.fontSize : 0f):0} px) and first: \"{page.TaskWords}\" " +
            $"(expected \"{words}\"), its chip {(page.TaskChip.Length > 0 ? page.TaskChip : "none")} (expected {(chip.Length > 0 ? chip : "none")}), " +
            $"{(above ? "above the entries" : "NOT above the entries")}");
    }

    // ---------- driving Ace ----------

    // E, as the interactor's own input message.
    void Press() => movement.SendMessage("OnInteract", SendMessageOptions.DontRequireReceiver);

    IEnumerator Walk(List<Vector3> points, List<float> radii, string what)
    {
        int stuck = 0;
        for (int i = 0; i < points.Count; i++)
        {
            Vector3 target = points[i];
            float radius = radii[Mathf.Min(i, radii.Count - 1)];
            float deadline = Time.realtimeSinceStartup + 30f, checkAt = Time.realtimeSinceStartup + 1.5f;
            Vector3 checkFrom = movement.transform.position;
            bool gotStuck = false;
            while (true)
            {
                Vector3 p = movement.transform.position;
                Vector2 to = new Vector2(target.x - p.x, target.z - p.z);
                if (to.magnitude <= radius) break;
                if (Time.realtimeSinceStartup > deadline) { gotStuck = true; break; }
                Vector3 local = Quaternion.Euler(0f, -view.MovementYaw, 0f) * new Vector3(to.x, 0f, to.y).normalized;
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
                Note($"STUCK on the way to ({target.x:0.00}, {target.z:0.00}); moved Ace on there");
                var controller = movement.GetComponent<CharacterController>();
                bool was = controller != null && controller.enabled;
                if (controller != null) controller.enabled = false;
                movement.transform.position = new Vector3(target.x, movement.transform.position.y + .05f, target.z);
                if (controller != null) controller.enabled = was;
                yield return null;
            }
        }
        movement.ScriptedInput = null;
        Check(stuck == 0, $"Ace walked {what}" + (stuck == 0 ? "" : $" (stuck {stuck} time(s))"));
    }

    // ---------- what's on the screen ----------

    Button RecapButton() => Field<Button>(FindAnyObjectByType<RecapUI>(), "nextDayButton");
    bool RecapShowing() { GameObject panel = Field<GameObject>(FindAnyObjectByType<RecapUI>(), "panel"); return panel != null && panel.activeInHierarchy; }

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

    static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);
}
