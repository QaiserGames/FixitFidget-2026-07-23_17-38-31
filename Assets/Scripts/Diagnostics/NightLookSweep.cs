using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using UnityEngine;
using UnityEngine.UI;

// ---------------------------------------------------------------------------
// NIGHT LOOK - THE SWEEP (16 Nov 2026, Round 2, the night's look part one: the street's dark and the bins' lid; the ledger's hole 4,
// the audit's LC3; his M72: the night "should feel very scared"). A lab session only: Fixit Fidget > Night > Night look - the sweep
// (lab, drives itself).
//
// Nobody here can see a frame, so the night's new values are not guessed: this lab tries them on his Mac and measures each. On the
// Night 0 lab's own made-up save (Day 1's recap, as NightZeroCheck), the night opens with Ace at the back door with the bag; the lab
// puts him at three roof places and one first-person place, and for each of twelve candidates (the moon x1, .7, .5, .35 by the
// ambient x1, .7, .5: CafeDaylight.NightLook; the ambient candidate scales the reflections and the haze with it; the outdoor warm
// lights and the street lamps stay as they are, the pools are where a player reads the street) photographs it and writes one line:
//   * the street's numbers (the audit's): the median luma (Rec. 709 on the frame's 0-255 values), the share in deep dark (below 25)
//     and the share blown (over 245), measured on the frame with the HUD's boxes masked out (every drawn uGUI graphic on a screen
//     canvas, and the café lab's banner), and again on the whole frame as photographed (as the audit read the JPGs);
//   * Ace (from the roof, the torch off): the median inside his box against the median of a band round it, and the share of his box
//     that changes in pixels with him set aside (N065's measure: under 10% and he is lost);
//   * the target (from the roof): median 25 or less and at least 40% deep dark, on the masked frame.
// Then, the bins: the bag in, the lid lifts, he stands up; through the deal the reveal camera holds, and the lab tries the lamp over
// the bins (NightZero.LampScale x1, .6, .35) by the lids' shade (NightZeroSet.LidShade x1, .5), at today's street and at the darkest
// candidate: the lids' brightest pixel (the lids' own pixels: the frame with them against the frame without), the share of them over
// 235, the frame's blown share, and the medians of his face and the wall under the lamp.
// It ends by naming the candidates that meet the target in all three roof places, and the bins settings whose lid holds. Every
// value is put back at the end (the Chosen constants). Photos and report.txt (and sweep.csv) go to Logs/Night/night-look-sweep-<time>/.
//
// THE SECOND SWEEP (16 Nov 2026, later the same day; the first's report: night-look-sweep-2026-11-16_124542). What the first said:
//   * no candidate met the target at all three roof places; the darkest (moon x.35, ambient x.5) came to median 25.4 to 26.9 with
//     47 to 49% deep dark, and it reads as night in the photos with every lamp pool whole. The corner to read is just past it: so
//     the candidates are now the moon x.35, .28, .22 by the ambient x.5, .4, .3;
//   * the lid holds at half its shade with the lamp at full strength (its brightest pixel 217 for 252), and the lamp is the scene's
//     light: the lamp stays (x1 only) and the lids' shade is tried at 1, .6, .5 and .4, to take the lightest that holds;
//   * "the lid holds" asked for a photo under 0.1% blown, which no setting can give: the lamp's own strip is 0.14% of the frame and
//     is a light, white as it should be. It now asks that the lids add nothing blown (the frame against the frame without them);
//   * Ace was by a lamp in every place (the bins' lamp, her porch light), so "is he lost in the dark" was never asked. Place E asks
//     it: the lab tries a few spots along the side street, keeps the one where his box is darkest, and measures every candidate there.
//
// THE THIRD SWEEP (the same day; the second's report: night-look-sweep-2026-11-16_125629). What the second said:
//   * the moon x.28 with the ambient x.4 meets the target in every roof place with room to spare (worst median 23.9, 52% deep
//     dark; first person 22.1 and 53%); the lids hold at x.5 (brightest 215) and only just at x.6 (233);
//   * place E: in the street's dark Ace is luma 12 on a road of 14 at any of these. The measure "seen" (pixels that change by 6
//     levels) calls that 60%: it counts what a lab can tell apart, not what a player can find. So his figure is now measured
//     as the eye meets it: its own pixels (the frame with him against the frame without) at their middle, upper quarter and top
//     tenth, against the ground behind those same pixels, as a contrast (the WCAG's: lighter + .05 over darker + .05, on
//     linear light; 3 to 1 is its floor for a thing that must be made out).
// The candidates are now a list: the look as it was, the chosen street, and the chosen street with the moon kept on people
// (MoonOnPeople; CafeDaylight.NightLook.People) at three strengths. The bins are photographed as they were and with the lids at
// half their shade, with and without the people's moon (Ace stands in the lamp's pool there: nothing of him may blow).
//
// THE FOURTH RUN (the third's report: night-look-sweep-2026-11-16_131456). The engine takes it (his upper quarter in the dark: 8
// without, 99 / 116 / 135 at .2 / .3 / .45: 3.2 / 4.1 / 5.4 to 1), and the photos chose .3: a white shirt in moonlight, not a
// lamp. But under the bins' lamp it turned his warm-lit back a flat cool white, brighter than the man the shot is about: so the
// people's moon is now a floor (MoonOnPeople steps back where lamp light already falls on a body), and this run checks both
// ends of it: whole in the street's dark, gone under the bins' lamp.
//
// "MADE OUT", AS AN AREA (the same day, after her house's walk lab): from her house's view Ace is four times as large on screen
// as from the roof, more of him is hair, strap and trousers, and his upper quarter came to 2.7 to 1 in her dark kitchen where
// the photo shows him plainly. What the eye needs is an area, not a share: so he is made out when 250 px of him or more (of a
// 1920 x 1080 frame; a patch 16 px square, his shirt from the roof) stand 3 to 1 against the very pixels behind them
// (NightLookMeasure.MadeOut). The look the game ships with is judged by it at place E, every run: this lab is the look's check.
// ---------------------------------------------------------------------------
public sealed class NightLookSweep : MonoBehaviour
{
    public const string PendingKey = "FixitFidget.NightLook.Sweep";
    const string Tag = "[Night look sweep]";

    public string folder;

    const BindingFlags Any = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
    // The street's target from the roof (the brief, from the café's own evening: median 15, 64% deep dark).
    const float TargetMedian = 25f, TargetDeep = 40f;
    // Ace is lost below this share of his box changing (N065's SeenShare).
    const float SeenShare = .1f;

    // The third sweep's candidates (the first's were the moon 1, .7, .5, .35 by the ambient 1, .7, .5, the lamp 1, .6, .35 and the
    // lids 1, .5; the second's the moon .35, .28, .22 by the ambient .5, .4, .3 and the lids 1, .6, .5, .4).
    static readonly Candidate[] Candidates =
    {
        new Candidate { moon = 1f, ambient = 1f, people = 0f },       // the look as it was
        new Candidate { moon = .28f, ambient = .4f, people = 0f },    // the chosen street, people as the place lights them
        new Candidate { moon = .28f, ambient = .4f, people = .2f },
        new Candidate { moon = .28f, ambient = .4f, people = .3f },
        new Candidate { moon = .28f, ambient = .4f, people = .45f },
    };
    // The chosen street with nobody's own moon: place E looks for its darkest spot under this one.
    const int DarkStreet = 1;
    // The bins' close camera: which candidate, and the lids' shade (the lamp stays at its own strength).
    static readonly (int candidate, float lid)[] BinsShots = { (0, 1f), (1, .5f), (3, .5f), (4, .5f) };
    // His figure must be made out: the WCAG's floor for a graphic that carries meaning.
    const float MadeOut = 3f;
    // Place E's spots to try: the side street between the café and Grace's side, and the back street past the bins' lamp. A spot
    // under a roof or inside the café is passed over.
    static readonly Vector3[] DarkSpots =
    {
        new Vector3(-12.5f, 0f, 3f), new Vector3(-12.5f, 0f, 6f), new Vector3(-12.5f, 0f, 9f), new Vector3(-12.5f, 0f, 12f),
        new Vector3(-12.5f, 0f, 15f), new Vector3(-12.5f, 0f, 18f), new Vector3(-5f, 0f, 24f), new Vector3(-10f, 0f, 24f),
    };

    readonly StringBuilder report = new StringBuilder();
    readonly StringBuilder csv = new StringBuilder();
    int checks, failures, photos;
    float started;
    bool lastWait;

    PlayerMovement movement;
    CafeViewMode view;
    PlayerInteractor interactor;
    CafeDaylight daylight;
    NightZeroSet set;

    struct Candidate
    {
        public float moon, ambient, people;
        public string Key => $"m{Mathf.RoundToInt(moon * 100):000}-a{Mathf.RoundToInt(ambient * 100):000}-p{Mathf.RoundToInt(people * 100):000}";
        public string Words => $"moon x{moon:0.00}, ambient x{ambient:0.00}, people {people:0.00}";
    }

    struct Reading
    {
        public NightLookMeasure.Stats street, photo;
        public bool aceMeasured, aceOnScreen;
        public float aceInside, aceAround, seen;
        // His figure as the eye meets it: his own pixels (the frame with him against the frame without), and the ground behind them.
        public NightLookMeasure.Stats figure, behind;
        /// <summary>The area of him that stands 3 to 1 against what is behind it (NightLookMeasure.MadeOut; 250 px and he is made out).</summary>
        public float madeOut;
        public float Contrast75 => NightLookMeasure.Contrast(figure.p75, behind.median);
        public float Contrast90 => NightLookMeasure.Contrast(figure.p90, behind.median);
    }

    // Per candidate: does it meet the target at each roof place, Ace's least seen share, and his figure's least contrast.
    readonly Dictionary<string, (Candidate c, int met, float leastSeen, float worstMedian, float leastDeep, float leastContrast75)> tally =
        new Dictionary<string, (Candidate c, int met, float leastSeen, float worstMedian, float leastDeep, float leastContrast75)>();
    // His figure's upper quarter at place E (the street's dark), per candidate: the people's moon must show there.
    readonly Dictionary<string, Reading> inTheDark = new Dictionary<string, Reading>();
    readonly List<string> lidHolds = new List<string>();
    // Per candidate, first person (place D): its street numbers, for the last table.
    readonly Dictionary<string, NightLookMeasure.Stats> firstPerson = new Dictionary<string, NightLookMeasure.Stats>();
    int roofPlaces;
    Reading last;

#if UNITY_EDITOR
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void StartFromTheEditor()
    {
        if (PlayerPrefs.GetInt(PendingKey, 0) == 0) return;
        PlayerPrefs.DeleteKey(PendingKey);
        PlayerPrefs.Save();
        if (!CafeLab.Active)
        {
            Debug.LogWarning(Tag + " The sweep was asked for outside a lab session; it only runs in the lab.");
            return;
        }
        var go = new GameObject("Night look sweep (this Play session only)");
        var sweep = go.AddComponent<NightLookSweep>();
        sweep.folder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Logs", "Night", $"night-look-sweep-{DateTime.Now:yyyy-MM-dd_HHmmss}"));
    }
#endif

    IEnumerator Start()
    {
        started = Time.realtimeSinceStartup;
        if (string.IsNullOrEmpty(folder))
            folder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Logs", "Night", $"night-look-sweep-{DateTime.Now:yyyy-MM-dd_HHmmss}"));
        Directory.CreateDirectory(folder);
        report.AppendLine("Night look - the sweep (the street's dark and the bins' lid), lab session");
        report.AppendLine(DateTime.Now.ToString("yyyy-MM-dd HH:mm"));
        report.AppendLine($"Target from the roof: median {TargetMedian:0} or less and {TargetDeep:0}% or more in deep dark (below 25), on the frame with the HUD's boxes masked.");
        report.AppendLine();
        csv.AppendLine("place,view,moon,ambient,people,lamp,lid,street_median,street_deep_pct,street_blown_pct,photo_median,photo_deep_pct,photo_blown_pct," +
                       "ace_inside_median,ace_around_median,ace_seen_pct,figure_median,figure_p75,figure_p90,figure_max,ground_behind,contrast_p75,contrast_p90,made_out_px," +
                       "lid_max,lid_p99,lid_over235_pct,lid_px,face_median,wall_median,photo");
        Debug.Log($"{Tag} Running: about two minutes. Hands off the mouse and keyboard until it reports. {folder}");

        var steps = new Stack<IEnumerator>();
        steps.Push(Run());
        while (steps.Count > 0)
        {
            IEnumerator step = steps.Peek();
            bool more;
            try { more = step.MoveNext(); }
            catch (Exception e)
            {
                Check(false, "the sweep ran to its end (it stopped: " + e.Message + ")");
                Debug.LogException(e);
                break;
            }
            if (!more) { steps.Pop(); continue; }
            if (step.Current is IEnumerator nested) { steps.Push(nested); continue; }
            yield return step.Current;
        }
        PutBack();
        Finish();
    }

    IEnumerator Run()
    {
        // ---------- Day 1's recap, as the Night 0 lab opens ----------
        yield return Until(() => DayClock.Instance != null && DayClock.Instance.DayOver && RecapShowing(), 15f, "the lab opened on Day 1's recap");
        if (!lastWait) yield break;
        movement = FindAnyObjectByType<PlayerMovement>();
        view = movement != null ? movement.GetComponent<CafeViewMode>() : null;
        interactor = movement != null ? movement.GetComponent<PlayerInteractor>() : null;
        daylight = FindAnyObjectByType<CafeDaylight>();
        set = NightZeroSet.Instance;
        Check(movement != null && view != null && interactor != null && daylight != null, "Ace, his view and the day's light are in the scene");
        Check(set != null && set.binSpot != null && set.nearLid != null && set.farLid != null && set.lamp != null && set.revealCamera != null,
            "the bins are in the scene with their lamp and reveal camera: " + (set != null ? set.Describe() : "none"));
        NightTrophy gnome = FindObjectsByType<NightTrophy>(FindObjectsInactive.Include).FirstOrDefault(x => x.thingId == NightThings.GnomeOfGrace.id);
        HomeDoor door = HomeDoor.Find("home.grace");
        Check(gnome != null && door != null, "Grace's gnome and her door are in the scene (her street's places)");
        if (movement == null || view == null || daylight == null || set == null || set.binSpot == null || gnome == null || door == null) yield break;
        if (view.FirstPersonSelected) view.SetFirstPerson(false);

        RecapButton().onClick.Invoke();
        yield return Until(() => NightCycle.Instance != null && NightCycle.Instance.Now == NightCycle.Phase.Night, 12f, "the recap's button began the night");
        if (!lastWait) yield break;
        yield return Seconds(1.8f);   // the fade in
        NightZero zero = NightZero.Instance;
        Lodger man = Lodger.Instance;
        Check(zero != null && zero.First && man != null, "Night 0 opened the night, the man hidden in the dumpster (" + (zero != null ? zero.Describe() : "no bins tonight") + ")");
        if (zero == null || man == null) yield break;
        NightTorch torch = NightWalk.Instance != null ? NightWalk.Instance.Torch : null;
        if (torch != null) torch.Switch(false);
        Check(torch == null || !torch.On, "the torch is off (Ace is found by the light of the street, not his own)");
        Note($"the night at {(daylight.HourOverride ?? -1f):0.00} h, the clock held at the bins; the scene's moon {daylight.moonIntensity:0.00} x the night walk's {daylight.MoonStrength:0.00}, " +
             $"the bins' lamp {set.lamp.intensity:0.0} (x{NightZero.LampScale:0.00}), {set.DescribeLids()}");
        Note("the HUD is masked by its boxes: every drawn uGUI graphic on a screen canvas, and the café lab's banner (bottom right); world canvases are counted as street");

        // ---------- A: the back street at the bins, from the roof (the bins view) ----------
        MoveAce(set.binSpot.position);
        yield return Until(() => man.InBinsView && !view.AngleEasing, 6f, "A: Ace at the dumpster's near half, the view round the back looks at the bins from the street");
        yield return Seconds(1.2f);
        yield return Place("A", "the back street at the bins", "roof", true);

        // ---------- B: the crossing by the café, from Grace's step (as 09-barnaby-in-hand) ----------
        Vector3 forward = Flat(door.transform.forward).normalized;
        Vector3 step = gnome.transform.position + forward * .95f;
        MoveAce(step);
        yield return Until(() => !man.InBinsView && !view.AngleEasing, 6f, "B: Ace at Grace's step, the view out of the bins' view");
        Vector3 home = view.OverheadHome;
        view.OrbitTo(home.x, home.y, home.z);
        yield return Seconds(2.5f);   // the follow catches up
        yield return Place("B", "the crossing by the café, from Grace's step", "roof", true);

        // ---------- C: her street, at her door (as n2-04b) ----------
        Vector3 doorStep = door.transform.position + forward * 1.3f;
        MoveAce(doorStep);
        view.OrbitTo(home.x, home.y, home.z);
        yield return Seconds(2.5f);
        yield return Place("C", "her street, at her door", "roof", true);

        // ---------- D: first person, at Grace's step, looking at the café ----------
        MoveAce(step);
        yield return Seconds(.5f);
        view.SetFirstPerson(true);
        yield return Until(() => view.FirstPersonSelected, 2f, "D: V, first person at Grace's step");
        yield return Seconds(1.2f);   // the blend into first person
        Vector3 cafe = new Vector3(CafeDaylight.CafeInside.center.x, 0f, CafeDaylight.CafeInside.center.y);
        Vector3 toCafe = cafe - movement.transform.position;
        view.LookTo(Mathf.Atan2(toCafe.x, toCafe.z) * Mathf.Rad2Deg, -4f);
        yield return Seconds(.5f);
        yield return Place("D", "first person at Grace's step, looking at the café", "first person", false);
        view.SetFirstPerson(false);
        yield return Seconds(1f);

        // ---------- E: Ace in the street's dark, away from every lamp (the darkest of a few spots, by his own box) ----------
        Candidate firstLook = Candidates[DarkStreet];
        SetStreet(firstLook);
        report.AppendLine();
        report.AppendLine($"E, looking for the street's darkest spot for Ace ({firstLook.Words}; a spot under a roof or in the café is passed over):");
        bool found = false;
        Vector3 darkest = default;
        float least = float.MaxValue;
        for (int i = 0; i < DarkSpots.Length; i++)
        {
            Vector3 spot = DarkSpots[i];
            if (!OpenToTheSky(spot, out string why))
            {
                report.AppendLine($"  spot {i + 1} at {Where(spot)}: passed over ({why})");
                continue;
            }
            MoveAce(spot);
            view.OrbitTo(home.x, home.y, home.z);
            yield return Seconds(2.3f);
            yield return Shot($"E-spot-{i + 1}", true);
            Reading r = last;
            bool read = r.aceOnScreen && (r.aceInside > 0f || r.aceAround > 0f);
            report.AppendLine($"  spot {i + 1} at {Where(spot)}: " + (read
                ? $"Ace inside {r.aceInside:0.0}, round him {r.aceAround:0.0}, seen {r.seen:P0}"
                : "his box is off the screen, not read") + $" | E-spot-{i + 1}.jpg");
            if (read && r.aceInside < least) { least = r.aceInside; darkest = spot; found = true; }
        }
        Check(found, "E: a spot in the street's dark was found for Ace" + (found ? $" (his box darkest, {least:0.0}, at {Where(darkest)})" : ""));
        if (found)
        {
            MoveAce(darkest);
            view.OrbitTo(home.x, home.y, home.z);
            yield return Seconds(2.3f);
            yield return Place("E", "the street's dark, away from the lamps", "roof", true);
        }

        // ---------- the roof candidates that meet the target in every roof place ----------
        report.AppendLine();
        report.AppendLine($"THE STREET: the candidates against the target (median 25 or less, 40% or more deep dark, in the {roofPlaces} roof places, masked frame):");
        var meeting = new List<string>();
        foreach (var t in tally.Values)
        {
            bool all = t.met == roofPlaces;
            bool lost = t.leastSeen < SeenShare;
            string eye = firstPerson.TryGetValue(t.c.Key, out NightLookMeasure.Stats fp) ? $"; first person median {fp.median:0.0}, deep {fp.deep:0.0}%" : "";
            string line = $"  {t.c.Words}: meets in {t.met} of {roofPlaces} (worst median {t.worstMedian:0.0}, least deep {t.leastDeep:0.0}%); " +
                          $"Ace least seen {t.leastSeen:P0}{(lost ? " - LOST somewhere (under 10%)" : "")}; his figure's upper quarter at least " +
                          $"{t.leastContrast75:0.0} to 1 on the ground behind it{eye}";
            report.AppendLine(line);
            if (all) meeting.Add(t.c.Words + (lost ? " (but Ace is lost in one place)" : ""));
        }
        report.AppendLine(meeting.Count > 0
            ? "  MEETS THE TARGET IN EVERY ROOF PLACE: " + string.Join("; ", meeting)
            : "  NO candidate meets the target in every roof place: read the lines above, place by place; the lamp pools were not dimmed (the brief).");
        Check(tally.Count == Candidates.Length, $"every candidate was measured at the roof places ({tally.Count} of {Candidates.Length})");

        // ---------- his figure in the street's dark: the people's moon must show, and by how much ----------
        report.AppendLine();
        report.AppendLine($"IN THE STREET'S DARK (place E): his figure against the ground behind it (made out: {NightLookMeasure.MadeOutArea:0} px of him or more " +
                          $"standing {MadeOut:0} to 1 against what is behind them, in a 1920 x 1080 frame):");
        Reading none = default, most = default;
        float mostPeople = -1f;
        bool anyNone = false;
        foreach (Candidate c in Candidates)
        {
            if (!inTheDark.TryGetValue(c.Key, out Reading r)) continue;
            bool made = r.madeOut >= NightLookMeasure.MadeOutArea;
            report.AppendLine($"  {c.Words}: his pixels {r.figure.pixels}, middle {r.figure.median:0.0}, upper quarter {r.figure.p75:0.0}, top tenth {r.figure.p90:0.0}, " +
                              $"on ground {r.behind.median:0.0}: {r.Contrast75:0.0} to 1 at the upper quarter, {r.Contrast90:0.0} to 1 at the top tenth; " +
                              $"{r.madeOut:0} px of him stand {MadeOut:0} to 1{(made ? " (MADE OUT)" : "")}");
            // The look the game ships with is judged: in the street's dark he must be made out.
            if (Mathf.Approximately(c.moon, CafeDaylight.NightLook.ChosenMoon) && Mathf.Approximately(c.ambient, CafeDaylight.NightLook.ChosenAmbient)
                && Mathf.Approximately(c.people, CafeDaylight.NightLook.ChosenPeople))
                Check(made, $"with the look the game ships ({c.Words}) Ace is made out in the street's dark: {r.madeOut:0} px of him stand {MadeOut:0} to 1 " +
                            $"against the ground behind them ({NightLookMeasure.MadeOutArea:0} or more)");
            if (Mathf.Approximately(c.moon, firstLook.moon) && Mathf.Approximately(c.ambient, firstLook.ambient))
            {
                if (c.people <= 0f) { none = r; anyNone = true; }
                else if (c.people > mostPeople) { most = r; mostPeople = c.people; }
            }
        }
        if (anyNone && mostPeople > 0f)
            Check(most.figure.p75 >= none.figure.p75 + 10f,
                $"the body takes the people's moon (the engine reads a renderer's own ambient): in the dark his upper quarter is {none.figure.p75:0.0} without it " +
                $"and {most.figure.p75:0.0} at {mostPeople:0.00}" + (MoonOnPeople.Instance != null ? "; " + MoonOnPeople.Instance.Describe() : "; no MoonOnPeople in the scene"));

        // ---------- the bins: the lid lifts, he stands, the reveal camera holds through the deal ----------
        MoveAce(new Vector3(6.25f, 0f, 20.2f));
        yield return Seconds(.6f);
        yield return Walk(set.binSpot.position, .25f, "to the dumpster's near half");
        yield return Until(() => interactor.CurrentPrompt == "Bin it", 4f, "at the dumpster the prompt reads \"Bin it\"");
        if (!lastWait) yield break;
        Press();
        yield return Until(() => zero.Now == NightZero.Step.Deal && man.Up && set.revealCamera.activeSelf, 15f, "the bag went in, he stood up, and the reveal camera is on for the deal");
        if (!lastWait) yield break;
        yield return Seconds(1.6f);   // the push-in's blend
        Transform head = Head(man.Speaker);
        Note($"his face is read at {(head != null ? "his Head bone" : "1.6 m up his body (no Head bone found)")}; the wall 0.9 m under the lamp");
        float baseLamp = set.lamp.intensity;
        report.AppendLine();
        report.AppendLine($"THE BINS (the reveal camera through the deal; the lamp's own strength {baseLamp:0.0}): the lid holds when its brightest pixel is 235 or less and the lids add nothing blown to the frame:");
        foreach ((int candidate, float lid) shot in BinsShots)
        {
            Candidate street = Candidates[shot.candidate];
            SetStreet(street);
            NightZero.LampScale = NightZero.ChosenLampScale;
            NightZeroSet.LidShade = shot.lid;
            zero.ApplyLook();
            yield return Frames(3);
            yield return Close(street, NightZero.LampScale, shot.lid, head, man, shot.candidate != 0);
        }
        Check(set.revealCamera.activeSelf, "the reveal camera was on for every bins photo");
        report.AppendLine(lidHolds.Count > 0 ? "  THE LID HOLDS AT: " + string.Join("; ", lidHolds) : "  The lid holds at NONE of these settings.");
    }

    // ---------- one place: every candidate ----------

    IEnumerator Place(string id, string what, string eye, bool roof)
    {
        if (roof) roofPlaces++;
        report.AppendLine();
        Vector3 angle = view.OverheadAngle;
        report.AppendLine($"{id}: {what} ({eye}; Ace at {Where(movement.transform.position)}" +
                          (roof ? $"; the view: turn {angle.x:0}°, tilt {angle.y:0}°, {angle.z:0.0} m)" : ")"));
        foreach (Candidate c in Candidates)
        {
            SetStreet(c);
            yield return Frames(3);
            string photo = $"{id}-{c.Key}";
            yield return Shot(photo, roof);
            Reading r = last;
            bool meets = r.street.median <= TargetMedian && r.street.deep >= TargetDeep;
            bool figure = r.aceMeasured && r.aceOnScreen && r.figure.pixels > 0;
            string ace = !r.aceMeasured ? "" : !r.aceOnScreen ? " | Ace: OFF SCREEN"
                : $" | Ace: inside {r.aceInside:0.0} vs round him {r.aceAround:0.0} ({(r.aceInside + 1f) / (r.aceAround + 1f):0.00}x), seen {r.seen:P0}{(r.seen < SeenShare ? " LOST" : "")}" +
                  (figure ? $"; his figure: middle {r.figure.median:0.0}, upper quarter {r.figure.p75:0.0}, top tenth {r.figure.p90:0.0}, brightest {r.figure.max:0} " +
                            $"on ground {r.behind.median:0.0}: {r.Contrast75:0.0} to 1; {r.madeOut:0} px of him stand {MadeOut:0} to 1" : "") + PeoplesMoonOnAce(c);
            report.AppendLine($"  {c.Words} | street: median {r.street.median:0.0}, deep {r.street.deep:0.0}%, blown {r.street.blown:0.00}% " +
                              $"| as photographed: median {r.photo.median:0.0}, deep {r.photo.deep:0.0}%, blown {r.photo.blown:0.00}%{ace}" +
                              (roof ? (meets ? " | MEETS" : " | misses") : "") + $" | {photo}.jpg");
            csv.AppendLine(string.Join(",", id, eye, F(c.moon), F(c.ambient), F(c.people), "1", "1", F(r.street.median), F(r.street.deep), F(r.street.blown),
                F(r.photo.median), F(r.photo.deep), F(r.photo.blown), r.aceMeasured ? F(r.aceInside) : "", r.aceMeasured ? F(r.aceAround) : "",
                r.aceMeasured ? F(r.seen * 100f) : "", figure ? F(r.figure.median) : "", figure ? F(r.figure.p75) : "", figure ? F(r.figure.p90) : "",
                figure ? F(r.figure.max) : "", figure ? F(r.behind.median) : "", figure ? F(r.Contrast75) : "", figure ? F(r.Contrast90) : "",
                figure ? F(r.madeOut) : "", "", "", "", "", "", "", photo + ".jpg"));
            if (roof)
            {
                string key = c.Key;
                if (!tally.TryGetValue(key, out (Candidate c, int met, float leastSeen, float worstMedian, float leastDeep, float leastContrast75) t)) t = (c, 0, 1f, 0f, 100f, 99f);
                t.met += meets ? 1 : 0;
                if (r.aceMeasured) t.leastSeen = Mathf.Min(t.leastSeen, r.aceOnScreen ? r.seen : 0f);
                t.worstMedian = Mathf.Max(t.worstMedian, r.street.median);
                t.leastDeep = Mathf.Min(t.leastDeep, r.street.deep);
                if (figure) t.leastContrast75 = Mathf.Min(t.leastContrast75, r.Contrast75);
                tally[key] = t;
                if (r.aceMeasured) Check(r.aceOnScreen, $"{id} {c.Words}: Ace's box is on screen to be measured");
                if (id == "E")
                {
                    inTheDark[key] = r;
                    if (c.people > 0f && MoonOnPeople.Instance != null)
                        Check(MoonOnPeople.Instance.AceShare >= .9f,
                            $"E {c.Words}: in the street's dark he has the people's moon whole (lamp light on him {MoonOnPeople.Instance.AceLampLight:0.00}, his share {MoonOnPeople.Instance.AceShare:P0})");
                }
            }
            else firstPerson[c.Key] = r.street;
        }
        SetStreet(new Candidate { moon = CafeDaylight.NightLook.ChosenMoon, ambient = CafeDaylight.NightLook.ChosenAmbient, people = CafeDaylight.NightLook.ChosenPeople });
    }

    void SetStreet(Candidate c)
    {
        CafeDaylight.NightLook.Moon = c.moon;
        CafeDaylight.NightLook.Ambient = c.ambient;
        CafeDaylight.NightLook.Reflections = c.ambient;
        CafeDaylight.NightLook.Haze = c.ambient;
        CafeDaylight.NightLook.LampsOutdoors = CafeDaylight.NightLook.ChosenLampsOutdoors;
        CafeDaylight.NightLook.People = c.people;   // MoonOnPeople reads it in its next LateUpdate (the shot waits three frames)
        if (MoonOnPeople.Instance != null) MoonOnPeople.Instance.Settle();   // and is where its lamp light puts it at once, not half a second on
        Reapply();
    }

    // The people's moon on Ace now, for a line of the report ("" while it is off).
    static string PeoplesMoonOnAce(Candidate c)
    {
        MoonOnPeople moon = MoonOnPeople.Instance;
        return c.people > 0f && moon != null ? $"; lamp light on him {moon.AceLampLight:0.00}, the people's moon at {moon.AceShare:P0}" : "";
    }

    void Reapply()
    {
        if (daylight == null) return;
        float hour = daylight.HourOverride ?? (DayClock.Instance != null ? DayClock.Instance.CurrentHour : 23f);
        daylight.ApplyAtHour(hour);
    }

    // The photo (as the player sees it, the HUD on), and its numbers; from the roof, Ace's too (a second frame with him set aside).
    IEnumerator Shot(string name, bool aceBox)
    {
        var r = new Reading();
        Camera cam = Camera.main;
        RectInt aceRect = default;
        if (aceBox && cam != null)
        {
            r.aceMeasured = true;
            r.aceOnScreen = NightLookMeasure.AceBox(cam, view, out aceRect);
        }
        yield return new WaitForEndOfFrame();
        Texture2D shot = ScreenCapture.CaptureScreenshotAsTexture();
        int w = shot.width, h = shot.height;
        Color32[] px = shot.GetPixels32();
        bool[] hud = NightLookMeasure.HudMask(w, h);
        File.WriteAllBytes(Path.Combine(folder, name + ".jpg"), shot.EncodeToJPG(85));
        photos++;
        Destroy(shot);
        r.photo = NightLookMeasure.Measure(px, w, h, null, null);
        r.street = NightLookMeasure.Measure(px, w, h, hud, null);
        if (r.aceMeasured && r.aceOnScreen)
        {
            view.AceSetAside = true;
            yield return null;
            yield return new WaitForEndOfFrame();
            Texture2D aside = ScreenCapture.CaptureScreenshotAsTexture();
            view.AceSetAside = false;
            Color32[] without = aside.GetPixels32();
            Destroy(aside);
            if (without.Length == px.Length)
            {
                // His box's lower 70% (N065's measure), the band round his box a box's width either side and half its height above and below.
                var lower = new RectInt(aceRect.x, aceRect.y, aceRect.width, Mathf.Max(1, Mathf.RoundToInt(aceRect.height * .7f)));
                r.seen = NightLookMeasure.ChangedShare(px, without, w, h, lower, hud);
                r.aceInside = NightLookMeasure.Measure(px, w, h, hud, aceRect).median;
                var band = new RectInt(aceRect.x - aceRect.width, aceRect.y - aceRect.height / 2, aceRect.width * 3, aceRect.height * 2);
                r.aceAround = NightLookMeasure.Measure(px, w, h, hud, band, aceRect).median;
                // His figure as the eye meets it: the pixels he changes inside his box, and the ground behind those same pixels.
                bool[] own = NightLookMeasure.ChangedIn(px, without, w, h, aceRect, hud);
                r.figure = NightLookMeasure.Measure(px, w, h, null, null, null, own);
                r.behind = NightLookMeasure.Measure(without, w, h, null, null, null, own);
                r.madeOut = NightLookMeasure.MadeOut(px, without, own, w, h, MadeOut);
            }
        }
        last = r;
    }

    // ---------- the bins' close camera ----------

    IEnumerator Close(Candidate street, float lamp, float lid, Transform head, Lodger man, bool judged)
    {
        string name = $"Z-{street.Key}-lid{Mathf.RoundToInt(lid * 100):000}";
        Camera cam = Camera.main;
        yield return new WaitForEndOfFrame();
        Texture2D shot = ScreenCapture.CaptureScreenshotAsTexture();
        int w = shot.width, h = shot.height;
        Color32[] px = shot.GetPixels32();
        bool[] hud = NightLookMeasure.HudMask(w, h);
        File.WriteAllBytes(Path.Combine(folder, name + ".jpg"), shot.EncodeToJPG(85));
        photos++;
        Destroy(shot);
        NightLookMeasure.Stats frame = NightLookMeasure.Measure(px, w, h, hud, null);
        NightLookMeasure.Stats photo = NightLookMeasure.Measure(px, w, h, null, null);
        // The lids' own pixels: this frame against one without them.
        var lids = new List<Renderer>();
        set.LidRenderers(lids);
        var off = new List<Renderer>();
        foreach (Renderer rr in lids) if (rr != null && rr.enabled) { rr.enabled = false; off.Add(rr); }
        yield return null;
        yield return new WaitForEndOfFrame();
        Texture2D bare = ScreenCapture.CaptureScreenshotAsTexture();
        foreach (Renderer rr in off) if (rr != null) rr.enabled = true;
        Color32[] without = bare.GetPixels32();
        Destroy(bare);
        bool[] lidMask = without.Length == px.Length ? NightLookMeasure.Changed(px, without, hud) : null;
        NightLookMeasure.Stats lidStats = lidMask != null ? NightLookMeasure.Measure(px, w, h, null, null, null, lidMask) : default;
        // The frame without the lids: what is blown there is not the lids' (the lamp's own strip is a light, and white).
        NightLookMeasure.Stats bareStats = without.Length == px.Length ? NightLookMeasure.Measure(without, w, h, null, null) : default;
        // Ace's own pixels in this camera (he stands in the lamp's pool, his back to it): the frame against one with him set aside.
        view.AceSetAside = true;
        yield return null;
        yield return new WaitForEndOfFrame();
        Texture2D alone = ScreenCapture.CaptureScreenshotAsTexture();
        view.AceSetAside = false;
        Color32[] noAce = alone.GetPixels32();
        Destroy(alone);
        yield return null;   // he is drawn again before the next photo
        NightLookMeasure.Stats aceStats = default, aceBehind = default;
        if (noAce.Length == px.Length)
        {
            bool[] own = NightLookMeasure.Changed(px, noAce, hud);
            aceStats = NightLookMeasure.Measure(px, w, h, null, null, null, own);
            aceBehind = NightLookMeasure.Measure(noAce, w, h, null, null, null, own);
        }
        float face = -1f, wall = -1f;
        if (cam != null)
        {
            Vector3 faceAt = head != null ? head.position : man.Speaker.position + Vector3.up * 1.6f;
            if (NightLookMeasure.WorldBox(cam, faceAt, .1f, out RectInt faceBox)) face = NightLookMeasure.Measure(px, w, h, hud, faceBox).median;
            if (NightLookMeasure.WorldBox(cam, set.lamp.transform.position + Vector3.down * .9f, .15f, out RectInt wallBox)) wall = NightLookMeasure.Measure(px, w, h, hud, wallBox).median;
        }
        bool holds = lidStats.pixels > 0 && lidStats.max <= NightLookMeasure.LidLimit && photo.blown <= bareStats.blown + NightLookMeasure.LidAddsBlown;
        Check(lidStats.pixels > 0, $"{name}: the lids' own pixels were found ({lidStats.pixels} px)");
        string words = $"{street.Words}, lamp x{lamp:0.00} ({set.lamp.intensity:0.0}), lids x{lid:0.00}";
        report.AppendLine($"  {words} | lids: brightest {lidStats.max:0}, 99th {lidStats.p99:0}, over 235 {lidStats.over235:0.0}% of {lidStats.pixels} px " +
                          $"| frame blown {photo.blown:0.00}% (without the lids {bareStats.blown:0.00}%), median {frame.median:0.0} | face {face:0.0} | wall {wall:0.0}" +
                          $" | Ace ({aceStats.pixels} px): middle {aceStats.median:0.0}, upper quarter {aceStats.p75:0.0}, 99th {aceStats.p99:0}, brightest {aceStats.max:0}, " +
                          $"over 235 {aceStats.over235:0.00}%{PeoplesMoonOnAce(street)}{(holds ? " | HOLDS" : "")} | {name}.jpg");
        // As it was is only read; the looks that may ship are judged.
        if (judged && aceStats.pixels > 0)
            Check(aceStats.over235 < .5f, $"{name}: nothing of Ace blows under the lamp (over 235: {aceStats.over235:0.00}% of his {aceStats.pixels} px; his brightest {aceStats.max:0})");
        if (judged && street.people > 0f && MoonOnPeople.Instance != null)
            Check(MoonOnPeople.Instance.AceShare <= .1f,
                $"{name}: under the bins' lamp the people's moon steps back (lamp light on him {MoonOnPeople.Instance.AceLampLight:0.00}, his share {MoonOnPeople.Instance.AceShare:P0})");
        csv.AppendLine(string.Join(",", "Z", "bins close", F(street.moon), F(street.ambient), F(street.people), F(lamp), F(lid), F(frame.median), F(frame.deep), F(frame.blown),
            F(photo.median), F(photo.deep), F(photo.blown), "", "", "", F(aceStats.median), F(aceStats.p75), F(aceStats.p90), F(aceStats.max), F(aceBehind.median),
            F(NightLookMeasure.Contrast(aceStats.p75, aceBehind.median)), F(NightLookMeasure.Contrast(aceStats.p90, aceBehind.median)), "",
            F(lidStats.max), F(lidStats.p99), F(lidStats.over235), lidStats.pixels.ToString(CultureInfo.InvariantCulture), F(face), F(wall), name + ".jpg"));
        if (holds) lidHolds.Add($"{words} (face {face:0}, wall {wall:0})");
    }

    // ---------- driving Ace ----------

    void Press() => movement.SendMessage("OnInteract", SendMessageOptions.DontRequireReceiver);

    void MoveAce(Vector3 at)
    {
        var controller = movement.GetComponent<CharacterController>();
        bool was = controller != null && controller.enabled;
        if (controller != null) controller.enabled = false;
        movement.transform.position = new Vector3(at.x, movement.transform.position.y + .05f, at.z);
        if (controller != null) controller.enabled = was;
    }

    // A spot Ace can stand in the open: not inside the café, and nothing built over it (a ray down from 40 m meets the ground first).
    static bool OpenToTheSky(Vector3 spot, out string why)
    {
        why = "";
        if (CafeDaylight.CafeInside.Contains(new Vector2(spot.x, spot.z))) { why = "inside the café"; return false; }
        if (Physics.Raycast(spot + Vector3.up * 40f, Vector3.down, out RaycastHit hit, 60f, ~0, QueryTriggerInteraction.Ignore) && hit.point.y > .6f)
        {
            why = $"under {hit.collider.name}, {hit.point.y:0.0} m up";
            return false;
        }
        return true;
    }

    IEnumerator Walk(Vector3 target, float radius, string what)
    {
        float deadline = Time.realtimeSinceStartup + 10f;
        bool there = false;
        while (Time.realtimeSinceStartup < deadline)
        {
            Vector3 p = movement.transform.position;
            Vector2 to = new Vector2(target.x - p.x, target.z - p.z);
            if (to.magnitude <= radius) { there = true; break; }
            Vector3 local = Quaternion.Euler(0f, -view.MovementYaw, 0f) * new Vector3(to.x, 0f, to.y).normalized;
            movement.ScriptedInput = new Vector2(local.x, local.z);
            yield return null;
        }
        movement.ScriptedInput = null;
        if (!there) { Note($"Ace didn't get {what} in 10 s; moved him on there"); MoveAce(target); }
        yield return Seconds(.4f);
    }

    static Transform Head(Transform speaker)
    {
        if (speaker == null) return null;
        foreach (SkinnedMeshRenderer s in speaker.GetComponentsInChildren<SkinnedMeshRenderer>())
        {
            if (!s.enabled) continue;
            foreach (Transform b in s.bones)
                if (b != null && string.Equals(b.name, "Head", StringComparison.OrdinalIgnoreCase)) return b;
        }
        return null;
    }

    // ---------- what's on screen ----------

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

    // ---------- waiting and the report ----------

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

    static IEnumerator Frames(int n)
    {
        for (int i = 0; i < n; i++) yield return null;
    }

    void Check(bool ok, string what)
    {
        checks++;
        if (!ok) failures++;
        report.AppendLine($"{Time.realtimeSinceStartup - started,6:0.0}s  {(ok ? "PASS" : "FAIL")}  {what}");
    }

    void Note(string what) => report.AppendLine($"{Time.realtimeSinceStartup - started,6:0.0}s  note  {what}");

    static string Where(Vector3 p) => $"({p.x:0.00}, {p.z:0.00})";
    static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);
    static string F(float v) => v.ToString("0.###", CultureInfo.InvariantCulture);

    // Every value back to the shipped look (the Chosen constants).
    void PutBack()
    {
        if (movement != null) movement.ScriptedInput = null;
        if (view != null) view.AceSetAside = false;
        CafeDaylight.NightLook.Reset();
        NightZero.LampScale = NightZero.ChosenLampScale;
        NightZeroSet.LidShade = NightZeroSet.ChosenLidShade;
        Reapply();
        if (NightZero.Instance != null) NightZero.Instance.ApplyLook();
        Check(Mathf.Approximately(CafeDaylight.NightLook.Moon, CafeDaylight.NightLook.ChosenMoon) && Mathf.Approximately(NightZero.LampScale, NightZero.ChosenLampScale)
              && Mathf.Approximately(NightZeroSet.LidShade, NightZeroSet.ChosenLidShade) && Mathf.Approximately(CafeDaylight.NightLook.People, CafeDaylight.NightLook.ChosenPeople),
            $"every value is back to the shipped look ({CafeDaylight.NightLook.Describe()}; the bins' lamp x{NightZero.LampScale:0.00}, the lids x{NightZeroSet.LidShade:0.00})");
    }

    void Finish()
    {
        report.AppendLine();
        report.AppendLine($"{checks} checks, {failures} failed; {photos} photos; {Time.realtimeSinceStartup - started:0} s.");
        string text = report.ToString();
        try
        {
            File.WriteAllText(Path.Combine(folder, "report.txt"), text);
            File.WriteAllText(Path.Combine(folder, "sweep.csv"), csv.ToString());
        }
        catch (Exception e) { Debug.LogWarning(Tag + " Could not write the report: " + e.Message); }
        if (failures == 0) Debug.Log($"{Tag} All {checks} checks passed. {folder}\n{text}");
        else Debug.LogError($"{Tag} {failures} of {checks} checks FAILED. {folder}\n{text}");
        Destroy(gameObject);
    }

    void OnDestroy()
    {
        if (movement != null) movement.ScriptedInput = null;
        CafeDaylight.NightLook.Reset();
        NightZero.LampScale = NightZero.ChosenLampScale;
        NightZeroSet.LidShade = NightZeroSet.ChosenLidShade;
    }
}

/// <summary>
/// The night's numbers, read from the frame's own pixels (16 Nov 2026, Round 2): the audit's luma (Rec. 709 on the 0-255 values),
/// its median, the deep-dark share (below 25) and the blown share (over 245), with the HUD's boxes masked out; the share of a box
/// that changes between two frames; Ace's box and a world point's box on screen. Used by NightLookSweep and NightZeroCheck.
/// Pixels are the screen's, from the bottom left (as ScreenCapture's textures are).
/// </summary>
public static class NightLookMeasure
{
    public const float DeepBelow = 25f, BlownOver = 245f, LidLimit = 235f;
    /// <summary>The lids "add nothing blown" when the frame's blown share is within this of the frame's without them (percent points).</summary>
    public const float LidAddsBlown = .02f;
    const int Bins = 1024;   // a quarter of a level each

    public struct Stats
    {
        public float median, deep, blown, over235, max, p99, p75, p90;
        public int pixels;
    }

    /// <summary>
    /// The contrast of two lumas (0-255, as the frame holds them) as the WCAG counts it: each brought to linear light (the sRGB
    /// curve), then the lighter plus .05 over the darker plus .05. 1 is no contrast; 3 is its floor for a graphic that must be
    /// made out (1.4.11); 21 is white on black.
    /// </summary>
    public static float Contrast(float lumaA, float lumaB)
    {
        float a = Linear(lumaA), b = Linear(lumaB);
        return (Mathf.Max(a, b) + .05f) / (Mathf.Min(a, b) + .05f);
    }

    /// <summary>
    /// How much of a figure is made out: of its own pixels (<paramref name="own"/>: where the frame with it differs from the
    /// frame without), those whose luma stands <paramref name="ratio"/> to 1 or more (Contrast) against the very pixel behind
    /// them, counted as pixels of a 1920 x 1080 frame. What the eye needs is an area: about 250 px (a patch 16 px square) is
    /// what made Ace findable at a glance from the roof in the street's dark (his shirt, 34 m away).
    /// </summary>
    public static float MadeOut(Color32[] frame, Color32[] without, bool[] own, int w, int h, float ratio = 3f)
    {
        if (frame == null || without == null || own == null || frame.Length != without.Length || frame.Length != own.Length || w * h != frame.Length) return 0f;
        int n = 0;
        for (int i = 0; i < frame.Length; i++)
            if (own[i] && Contrast(Luma(frame[i]), Luma(without[i])) >= ratio) n++;
        return n * (1920f * 1080f) / (w * h);
    }

    /// <summary>The area of him that must be made out, in pixels of a 1920 x 1080 frame (see MadeOut).</summary>
    public const float MadeOutArea = 250f;

    static float Linear(float luma)
    {
        float v = Mathf.Clamp01(luma / 255f);
        return v <= .04045f ? v / 12.92f : Mathf.Pow((v + .055f) / 1.055f, 2.4f);
    }

    public static float Luma(Color32 c) => .2126f * c.r + .7152f * c.g + .0722f * c.b;

    /// <summary>The numbers of the pixels inside <paramref name="box"/> (null: the whole frame), not in <paramref name="hole"/>, not
    /// masked out (<paramref name="masked"/> true: left out), and, given <paramref name="only"/>, only where it is true.</summary>
    public static Stats Measure(Color32[] px, int w, int h, bool[] masked, RectInt? box, RectInt? hole = null, bool[] only = null)
    {
        var s = new Stats();
        if (px == null || px.Length != w * h) return s;
        int x0 = 0, y0 = 0, x1 = w, y1 = h;
        if (box.HasValue)
        {
            x0 = Mathf.Clamp(box.Value.xMin, 0, w); x1 = Mathf.Clamp(box.Value.xMax, 0, w);
            y0 = Mathf.Clamp(box.Value.yMin, 0, h); y1 = Mathf.Clamp(box.Value.yMax, 0, h);
        }
        var hist = new int[Bins];
        int n = 0, deep = 0, blown = 0, over = 0;
        float max = 0f;
        for (int y = y0; y < y1; y++)
            for (int x = x0; x < x1; x++)
            {
                int i = y * w + x;
                if (masked != null && masked[i]) continue;
                if (only != null && !only[i]) continue;
                if (hole.HasValue && hole.Value.Contains(new Vector2Int(x, y))) continue;
                float l = Luma(px[i]);
                hist[Mathf.Clamp((int)(l * 4f), 0, Bins - 1)]++;
                n++;
                if (l < DeepBelow) deep++;
                if (l > BlownOver) blown++;
                if (l > LidLimit) over++;
                if (l > max) max = l;
            }
        s.pixels = n;
        if (n == 0) return s;
        s.median = Percentile(hist, n, .5f);
        s.p75 = Percentile(hist, n, .75f);
        s.p90 = Percentile(hist, n, .9f);
        s.p99 = Percentile(hist, n, .99f);
        s.deep = deep * 100f / n;
        s.blown = blown * 100f / n;
        s.over235 = over * 100f / n;
        s.max = max;
        return s;
    }

    static float Percentile(int[] hist, int n, float q)
    {
        int want = Mathf.Max(1, Mathf.CeilToInt(n * q)), sum = 0;
        for (int b = 0; b < hist.Length; b++)
        {
            sum += hist[b];
            if (sum >= want) return (b + .5f) / 4f;
        }
        return 255f;
    }

    /// <summary>The share of a box's pixels (not masked) that differ between two frames by 6 levels or more in any channel.</summary>
    public static float ChangedShare(Color32[] a, Color32[] b, int w, int h, RectInt box, bool[] masked)
    {
        if (a == null || b == null || a.Length != b.Length || a.Length != w * h) return 0f;
        int x0 = Mathf.Clamp(box.xMin, 0, w), x1 = Mathf.Clamp(box.xMax, 0, w), y0 = Mathf.Clamp(box.yMin, 0, h), y1 = Mathf.Clamp(box.yMax, 0, h);
        int changed = 0, total = 0;
        for (int y = y0; y < y1; y++)
            for (int x = x0; x < x1; x++)
            {
                int i = y * w + x;
                if (masked != null && masked[i]) continue;
                total++;
                if (Differs(a[i], b[i])) changed++;
            }
        return total > 0 ? changed / (float)total : 0f;
    }

    /// <summary>Where two frames differ (6 levels or more in any channel), outside the mask.</summary>
    public static bool[] Changed(Color32[] a, Color32[] b, bool[] masked)
    {
        var into = new bool[a.Length];
        for (int i = 0; i < a.Length; i++) into[i] = (masked == null || !masked[i]) && Differs(a[i], b[i]);
        return into;
    }

    /// <summary>Where two frames differ inside a box (6 levels or more in any channel), outside the mask: a frame-sized map.</summary>
    public static bool[] ChangedIn(Color32[] a, Color32[] b, int w, int h, RectInt box, bool[] masked)
    {
        var into = new bool[a.Length];
        if (b == null || a.Length != b.Length || a.Length != w * h) return into;
        int x0 = Mathf.Clamp(box.xMin, 0, w), x1 = Mathf.Clamp(box.xMax, 0, w), y0 = Mathf.Clamp(box.yMin, 0, h), y1 = Mathf.Clamp(box.yMax, 0, h);
        for (int y = y0; y < y1; y++)
            for (int x = x0; x < x1; x++)
            {
                int i = y * w + x;
                into[i] = (masked == null || !masked[i]) && Differs(a[i], b[i]);
            }
        return into;
    }

    static bool Differs(Color32 a, Color32 b) => Mathf.Abs(a.r - b.r) >= 6 || Mathf.Abs(a.g - b.g) >= 6 || Mathf.Abs(a.b - b.b) >= 6;

    /// <summary>
    /// The HUD's boxes, true where the HUD draws: every enabled, visible uGUI graphic (an image, a text) on a root canvas that is not
    /// in the world (its rectangle, whole), and the café lab's banner in the bottom right corner (an OnGUI box). World canvases are
    /// the street's. Read at the end of the frame the photo is of.
    /// </summary>
    public static bool[] HudMask(int w, int h)
    {
        var masked = new bool[w * h];
        var corners = new Vector3[4];
        foreach (Graphic g in UnityEngine.Object.FindObjectsByType<Graphic>(FindObjectsInactive.Exclude))
        {
            if (g == null || !g.enabled || !g.gameObject.activeInHierarchy) continue;
            Canvas canvas = g.canvas;
            if (canvas == null || !canvas.isActiveAndEnabled) continue;
            Canvas root = canvas.rootCanvas;
            if (root == null || root.renderMode == RenderMode.WorldSpace) continue;
            if (g.color.a * g.canvasRenderer.GetInheritedAlpha() < .02f || g.canvasRenderer.cull) continue;
            g.rectTransform.GetWorldCorners(corners);
            Camera eye = root.renderMode == RenderMode.ScreenSpaceCamera ? root.worldCamera : null;
            float xMin = float.MaxValue, xMax = float.MinValue, yMin = float.MaxValue, yMax = float.MinValue;
            for (int k = 0; k < 4; k++)
            {
                Vector2 p = eye != null ? RectTransformUtility.WorldToScreenPoint(eye, corners[k]) : (Vector2)corners[k];
                xMin = Mathf.Min(xMin, p.x); xMax = Mathf.Max(xMax, p.x);
                yMin = Mathf.Min(yMin, p.y); yMax = Mathf.Max(yMax, p.y);
            }
            // A screen-wide graphic (a fade, a tint) is the look, not a box over it.
            if ((xMax - xMin) * (yMax - yMin) > w * h * .4f) continue;
            Fill(masked, w, h, Mathf.FloorToInt(xMin), Mathf.FloorToInt(yMin), Mathf.CeilToInt(xMax), Mathf.CeilToInt(yMax));
        }
        // The café lab's banner (CafeLab.OnGUI: 520 x 72 at 1080p, 10 from the corner), with a few pixels to spare.
        float scale = Mathf.Sqrt(w / 1920f * (h / 1080f));
        Fill(masked, w, h, w - Mathf.CeilToInt(534f * scale), 0, w, Mathf.CeilToInt(86f * scale));
        return masked;
    }

    static void Fill(bool[] masked, int w, int h, int x0, int y0, int x1, int y1)
    {
        x0 = Mathf.Clamp(x0, 0, w); x1 = Mathf.Clamp(x1, 0, w); y0 = Mathf.Clamp(y0, 0, h); y1 = Mathf.Clamp(y1, 0, h);
        for (int y = y0; y < y1; y++)
            for (int x = x0; x < x1; x++) masked[y * w + x] = true;
    }

    /// <summary>Ace's box on screen (0.6 m across and deep, 1.75 m tall, on his feet), as N065 measures it. False if any of it is behind
    /// the camera or off the screen.</summary>
    public static bool AceBox(Camera cam, CafeViewMode view, out RectInt box)
    {
        box = default;
        if (cam == null || view == null) return false;
        Vector3 feet = view.AceFeet;
        Vector3 right = Flat(cam.transform.right).normalized, ahead = Flat(cam.transform.forward).normalized;
        if (right.sqrMagnitude < .01f) right = Vector3.right;
        if (ahead.sqrMagnitude < .01f) ahead = Vector3.forward;
        float xMin = float.MaxValue, xMax = float.MinValue, yMin = float.MaxValue, yMax = float.MinValue;
        foreach (float rise in new[] { 0f, 1.75f })
            foreach (float side in new[] { -.3f, .3f })
                foreach (float depth in new[] { -.3f, .3f })
                {
                    Vector3 s = cam.WorldToScreenPoint(feet + Vector3.up * rise + right * side + ahead * depth);
                    if (s.z <= 0f) return false;
                    xMin = Mathf.Min(xMin, s.x); xMax = Mathf.Max(xMax, s.x);
                    yMin = Mathf.Min(yMin, s.y); yMax = Mathf.Max(yMax, s.y);
                }
        box = new RectInt(Mathf.FloorToInt(xMin), Mathf.FloorToInt(yMin), Mathf.Max(1, Mathf.CeilToInt(xMax - xMin)), Mathf.Max(1, Mathf.CeilToInt(yMax - yMin)));
        return xMin >= 0f && yMin >= 0f && xMax <= Screen.width && yMax <= Screen.height;
    }

    /// <summary>A world point's box on screen, half <paramref name="radius"/> metres either way across the view. False if behind.</summary>
    public static bool WorldBox(Camera cam, Vector3 at, float radius, out RectInt box)
    {
        box = default;
        if (cam == null) return false;
        Vector3 c = cam.WorldToScreenPoint(at);
        if (c.z <= 0f) return false;
        Vector3 e = cam.WorldToScreenPoint(at + cam.transform.right * radius);
        int half = Mathf.Max(2, Mathf.RoundToInt(Mathf.Abs(e.x - c.x)));
        box = new RectInt(Mathf.RoundToInt(c.x) - half, Mathf.RoundToInt(c.y) - half, half * 2, half * 2);
        return true;
    }

    static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);
}
