using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Text;
using UnityEngine;
using UnityEngine.UI;

// ---------------------------------------------------------------------------
// THE SCOUT (16 Nov 2026, Round 2 part two: the ledger's hole 14, "the void behind the back wall").
//
// Look before building. An environment pass is judged on photos, and nobody here can see a frame: so the spots that matter are
// written once, in a list, and photographed the same way before and after. The list is a text file on his Mac,
// Logs/Scout/shots.txt, one shot a line ("#" starts a comment, blank lines are skipped, fields split by " | "):
//
//   fp   | <name> | <x> <y> <z>  | <look x> <look y> <look z>           first person: Ace's feet at x z (y is the floor near there), looking at a point
//   roof | <name> | <x> <y> <z>  | <turn> <tilt> <metres>               the game's view from the roof with Ace at x z; 0 0 0 = the view's own home
//   free | <name> | <x> <y> <z>  | <look x> <look y> <look z> | <fov>   a camera anywhere (Edit Mode only: the plan's own views)
//
// Three menus read it (Fixit Fidget > Site, in ScoutSteps): Scout 1 photographs it in Edit Mode, by the scene's own daylight (the
// shapes: what is there, how big, how far); Scout 3 is this lab, the same list at night in the game, through the game's own cameras
// with the HUD on, exactly as a player meets it (the look: what the night's light makes of it). Scout 2 measures prefabs.
//
// This lab: on the Night 0 lab's own made-up save (Day 1's recap, as NightZeroCheck), the recap's button begins the night; Ace is
// then moved from spot to spot (never walked), the torch off, each photographed once the view has settled, with the frame's numbers
// (the street's median luma and its share in deep dark, the HUD's boxes masked: NightLookMeasure). Nothing in the scene changes and
// nothing is kept; his playtest save is never used. Photos and report.txt go to Logs/Scout/night-<time>/. It ends with one line:
// "[Scout] N night photos, done: <folder>".
// ---------------------------------------------------------------------------
[DisallowMultipleComponent]
public sealed class WorldScout : MonoBehaviour
{
    public const string PendingKey = "FixitFidget.WorldScout.Pending";
    public const string Tag = "[Scout]";
    public const float EyeHeight = 1.65f, WalkingFov = 65f;
    const BindingFlags Any = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

    public enum Kind { FirstPerson, Roof, Free }

    public struct Shot
    {
        public Kind kind;
        public string name;
        public Vector3 at, look;
        public float fov;
    }

    public static string ShotsPath => Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Logs", "Scout", "shots.txt"));

    /// <summary>The list as the file has it; a line that can't be read is named in <paramref name="problems"/> and skipped.</summary>
    public static List<Shot> ReadShots(string path, List<string> problems)
    {
        var shots = new List<Shot>();
        if (!File.Exists(path))
        {
            problems?.Add("no list at " + path);
            return shots;
        }
        int n = 0;
        foreach (string raw in File.ReadAllLines(path))
        {
            n++;
            string line = raw.Trim();
            if (line.Length == 0 || line[0] == '#') continue;
            string[] f = line.Split('|');
            for (int i = 0; i < f.Length; i++) f[i] = f[i].Trim();
            var shot = new Shot { fov = 55f };
            bool ok = f.Length >= 4;
            if (ok)
            {
                switch (f[0].ToLowerInvariant())
                {
                    case "fp": shot.kind = Kind.FirstPerson; break;
                    case "roof": shot.kind = Kind.Roof; break;
                    case "free": shot.kind = Kind.Free; break;
                    default: ok = false; break;
                }
            }
            ok = ok && f[1].Length > 0 && Three(f[2], out shot.at) && Three(f[3], out shot.look);
            if (ok && f.Length >= 5 && f[4].Length > 0)
                ok = float.TryParse(f[4], NumberStyles.Float, CultureInfo.InvariantCulture, out shot.fov) && shot.fov >= 5f && shot.fov <= 120f;
            if (!ok)
            {
                problems?.Add($"line {n} is not a shot: '{line}'");
                continue;
            }
            shot.name = SafeName(f[1]);
            shots.Add(shot);
        }
        return shots;
    }

    static bool Three(string text, out Vector3 v)
    {
        v = default;
        string[] p = text.Split(new[] { ' ', ',', '\t' }, StringSplitOptions.RemoveEmptyEntries);
        return p.Length == 3
               && float.TryParse(p[0], NumberStyles.Float, CultureInfo.InvariantCulture, out v.x)
               && float.TryParse(p[1], NumberStyles.Float, CultureInfo.InvariantCulture, out v.y)
               && float.TryParse(p[2], NumberStyles.Float, CultureInfo.InvariantCulture, out v.z);
    }

    public static string SafeName(string s)
    {
        var sb = new StringBuilder();
        foreach (char c in s) sb.Append(char.IsLetterOrDigit(c) ? char.ToLowerInvariant(c) : '-');
        string name = sb.ToString();
        while (name.Contains("--")) name = name.Replace("--", "-");
        return name.Trim('-');
    }

    /// <summary>The floor near a spot: a short ray from a metre above it, so a spot under a roof finds its own floor, not the roof.</summary>
    public static float FloorAt(Vector3 spot)
    {
        return Physics.Raycast(spot + Vector3.up, Vector3.down, out RaycastHit ground, 3f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
            ? ground.point.y : spot.y;
    }

    // ---------- the lab ----------

    string folder;
    readonly StringBuilder report = new();
    PlayerMovement movement;
    CafeViewMode view;
    CharacterController capsule;
    int photos, problemsCount;
    float started;

#if UNITY_EDITOR
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void StartFromTheEditor()
    {
        if (PlayerPrefs.GetInt(PendingKey, 0) == 0) return;
        PlayerPrefs.DeleteKey(PendingKey);
        PlayerPrefs.Save();
        if (!CafeLab.Active)
        {
            Debug.LogWarning(Tag + " The scout was asked for outside a lab session; it only runs in the lab.");
            return;
        }
        new GameObject("World scout (this Play session only)").AddComponent<WorldScout>();
    }
#endif

    IEnumerator Start()
    {
        started = Time.realtimeSinceStartup;
        folder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Logs", "Scout", $"night-{DateTime.Now:yyyy-MM-dd_HHmmss}"));
        Directory.CreateDirectory(folder);
        report.AppendLine("The scout, at night in the game (Night 0's own night, the torch off, the HUD on)");
        report.AppendLine(DateTime.Now.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture));
        report.AppendLine();
        var steps = new Stack<IEnumerator>();
        steps.Push(Run());
        while (steps.Count > 0)
        {
            IEnumerator step = steps.Peek();
            bool more;
            try { more = step.MoveNext(); }
            catch (Exception e)
            {
                Problem("the scout stopped: " + e.Message);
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
        var problems = new List<string>();
        List<Shot> shots = ReadShots(ShotsPath, problems);
        foreach (string p in problems) Problem(p);
        if (shots.Count == 0)
        {
            Problem("nothing to photograph");
            yield break;
        }
        // Day 1's recap, then the night, as the Night 0 lab opens.
        yield return Until(() => DayClock.Instance != null && DayClock.Instance.DayOver && RecapShowing(), 15f);
        if (!lastWait) { Problem("the lab did not open on Day 1's recap"); yield break; }
        movement = FindAnyObjectByType<PlayerMovement>();
        view = movement != null ? movement.GetComponent<CafeViewMode>() : null;
        capsule = movement != null ? movement.GetComponent<CharacterController>() : null;
        Button next = RecapButton();
        if (movement == null || view == null || capsule == null || next == null)
        {
            Problem("Ace, his view or the recap's button was not found");
            yield break;
        }
        if (view.FirstPersonSelected) view.SetFirstPerson(false);
        next.onClick.Invoke();
        yield return Until(() => NightCycle.Instance != null && NightCycle.Instance.Now == NightCycle.Phase.Night, 12f);
        if (!lastWait) { Problem("the recap's button did not begin the night"); yield break; }
        yield return Seconds(1.8f);   // the fade in
        NightTorch torch = NightWalk.Instance != null ? NightWalk.Instance.Torch : null;
        if (torch != null && torch.On) torch.Switch(false);
        CafeDaylight daylight = FindAnyObjectByType<CafeDaylight>();
        report.AppendLine($"The night at {(daylight != null ? daylight.HourOverride ?? -1f : -1f):0.00} h; the look: {CafeDaylight.NightLook.Describe()}.");
        report.AppendLine();
        Vector3 home = view.OverheadHome;
        int n = 0;
        foreach (Shot shot in shots)
        {
            n++;
            string file = $"{n:00}-{shot.name}";
            if (shot.kind == Kind.Free)
            {
                report.AppendLine($"  {file}: a free camera is Edit Mode's (Scout 1); not taken here");
                continue;
            }
            float floor = FloorAt(shot.at);
            float lift = capsule.height * .5f - capsule.center.y + capsule.skinWidth + .02f;
            bool was = capsule.enabled;
            capsule.enabled = false;
            movement.transform.position = new Vector3(shot.at.x, floor + lift, shot.at.z);
            capsule.enabled = was;
            if (shot.kind == Kind.FirstPerson)
            {
                if (!view.FirstPersonSelected)
                {
                    view.SetFirstPerson(true);
                    yield return Seconds(1.2f);   // the blend into first person
                }
                Vector3 eye = new Vector3(shot.at.x, floor + EyeHeight, shot.at.z);
                Vector3 d = shot.look - eye;
                float yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
                float pitch = -Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg;
                view.LookTo(yaw, pitch);
                yield return Seconds(.6f);
                view.LookTo(yaw, pitch);   // the capsule may have settled a little
                yield return null;
                yield return Photo(file, $"first person at ({shot.at.x:0.0}, {shot.at.z:0.0}), floor {floor:0.00}, looking {yaw:0}°, {pitch:0}°");
            }
            else
            {
                if (view.FirstPersonSelected)
                {
                    view.SetFirstPerson(false);
                    yield return Seconds(1f);
                }
                bool own = shot.look.z > .5f;
                Vector3 angle = own ? shot.look : home;
                view.OrbitTo(angle.x, angle.y, angle.z);
                yield return Seconds(2.6f);   // the follow catches up, the walls in the way go down
                yield return Photo(file, $"from the roof, Ace at ({shot.at.x:0.0}, {shot.at.z:0.0}); turn {angle.x:0}°, tilt {angle.y:0}°, {angle.z:0.0} m" +
                                         (own ? "" : " (the view's home)"));
            }
        }
        if (view.FirstPersonSelected) view.SetFirstPerson(false);
    }

    IEnumerator Photo(string file, string what)
    {
        yield return new WaitForEndOfFrame();
        Texture2D shot = ScreenCapture.CaptureScreenshotAsTexture();
        int w = shot.width, h = shot.height;
        Color32[] px = shot.GetPixels32();
        File.WriteAllBytes(Path.Combine(folder, file + ".jpg"), shot.EncodeToJPG(88));
        Destroy(shot);
        photos++;
        NightLookMeasure.Stats street = NightLookMeasure.Measure(px, w, h, NightLookMeasure.HudMask(w, h), null);
        report.AppendLine($"  {file}.jpg: {what} | median {street.median:0.0}, deep dark {street.deep:0}%, blown {street.blown:0.00}%, brightest {street.max:0}");
    }

    // ---------- helpers (as the night labs have them) ----------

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

    bool lastWait;

    IEnumerator Until(Func<bool> condition, float seconds)
    {
        float until = Time.realtimeSinceStartup + seconds;
        while (!Safe(condition) && Time.realtimeSinceStartup < until) yield return null;
        lastWait = Safe(condition);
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

    void Problem(string what)
    {
        problemsCount++;
        report.AppendLine("  PROBLEM: " + what);
    }

    void Finish()
    {
        report.AppendLine();
        report.AppendLine($"{photos} photos, {problemsCount} problems; {Time.realtimeSinceStartup - started:0} s.");
        string text = report.ToString();
        try { File.WriteAllText(Path.Combine(folder, "report.txt"), text); }
        catch (Exception e) { Debug.LogWarning(Tag + " Could not write the report: " + e.Message); }
        if (problemsCount == 0) Debug.Log($"{Tag} {photos} night photos, done: {folder}\n{text}");
        else Debug.LogError($"{Tag} {photos} night photos, {problemsCount} problems (FAILED): {folder}\n{text}");
        Destroy(gameObject);
    }
}
