using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

// ---------------------------------------------------------------------------
// EVERY DEVICE WEARS ITS TAG - PLAY CHECK (6 Nov 2026, his playtest; Round 3's 3.5)
//
// His note (M55): "There's a blue dot on Valerie's, whereas Grace didn't have a blue dot. I wonder why that is." And in chat: "the
// blue dot however were on the item when customers would place on the intake tray, some were blue, some were green, some were
// purple, but some didn't have any, i just dont like inconsistency when i mentioned that, thats all." On his Day 2 Grace's reunion
// camera had no tag (its prefab had no JobMarker) and Valerie's watch had a sky-blue one. So this lab plays his Day 2 on the lab's
// own save (never his playtest save; the autopilot off; Fixit Fidget › HUD › Tags 2 starts it): Grace's return with her camera, a
// walk-in's device beside it, their jobs taken through the game's own calls, and it holds, photographed from above and in first
// person, and found in the pixels (lesson 6: a code flag alone missed every bug he found):
//   * every device the café can make (the days' story devices, the walk-ins' devices, the thrift finds) carries its tag in its
//     prefab (Fixit Fidget › HUD › Tags 1 gives one to any that lacks it);
//   * EVERY DEVICE ON THE INTAKE TRAY WEARS ITS TAG, shown, in its ticket's colour: the tag's colour is the job's, the ticket's
//     tape is the job's, the dot by the customer's bar is the job's (one colour, three places), and in the photo the tag's pixels
//     are nearest that colour of the six the café gives out;
//   * every ticket's colour matches its person, and no two people waiting share one (JobIdentityManager);
//   * the thrift find wears the thrift tag: the shop's brown with its price mark, never a customer's colour; once fixed and back
//     on its shelf, Builder C's paper price card is its one tag and the thrift tag stands aside (7 Nov 2026).
// Report and photos: Logs/HUD/tags-<time>/. Its last line is "[Device tags] All N checks passed." or "[Device tags] N of M checks
// FAILED. <folder>".
// ---------------------------------------------------------------------------
public sealed class DeviceTagsCheck : PlayLab
{
    public const string PendingKey = "FixitFidget.HUD.DeviceTags.Check";

    protected override string Title => "Every device wears its tag (Day 2) - play check";
    protected override string Tag => "[Device tags]";

#if UNITY_EDITOR
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void StartFromTheEditor()
    {
        if (PlayerPrefs.GetInt(PendingKey, 0) == 0) return;
        PlayerPrefs.DeleteKey(PendingKey);
        PlayerPrefs.Save();
        if (!CafeLab.Active)
        {
            Debug.LogWarning("[Device tags] The check was asked for outside a lab session; it only runs in the lab.");
            return;
        }
        var go = new GameObject("Device tags check (this Play session only)");
        go.AddComponent<DeviceTagsCheck>().folder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Logs", "HUD",
            $"tags-{DateTime.Now:yyyy-MM-dd_HHmmss}"));
    }
#endif

    PlayerInteractor player;
    CafeViewMode view;
    PlayerCarry carry;
    TicketRailUI rail;
    UiPins pins;
    CustomerSpawner spawner;

    /// <summary>How many devices on the tray the check wants before it looks (Grace's and one walk-in's: his Day 2).</summary>
    const int DevicesWanted = 2;

    protected override IEnumerator Run()
    {
        yield return Until(() => DayClock.Instance != null && DayClock.Instance.IsOpen && !DayClock.Instance.DayOver && Camera.main != null,
            40f, "the lab's day is open");
        if (!lastWait) yield break;
        player = FindAnyObjectByType<PlayerInteractor>();
        view = player != null ? player.GetComponent<CafeViewMode>() : null;
        carry = player != null ? player.GetComponent<PlayerCarry>() : null;
        rail = FindAnyObjectByType<TicketRailUI>();
        spawner = FindAnyObjectByType<CustomerSpawner>();
        Check(player != null && view != null && carry != null && rail != null && spawner != null,
            "Ace (his interactor, view and hands), the ticket rail and the customers' spawner are in the scene");
        if (player == null || view == null || carry == null || rail == null || spawner == null) yield break;
        Note($"Day {DayClock.Instance.Day}; the Game view is {Screen.width} x {Screen.height}");
        if (view.FirstPersonSelected)
        {
            view.SetFirstPerson(false);
            yield return Seconds(1.5f);
        }

        // ---------- 1. every device the café can make carries its tag in its prefab ----------
        ThePrefabs();

        // ---------- 2. his Day 2: Grace's camera and a walk-in's device on the tray ----------
        yield return FillTheTray();
        List<CustomerBrain> owners = OnTheTray();
        Check(owners.Count >= 1, $"devices on the intake tray to look at: {owners.Count} ({string.Join(", ", owners.Select(o => $"{o.CustomerName}'s {o.Record?.deviceName}"))})");
        if (owners.Count == 0) yield break;
        pins = UiPins.Instance;
        yield return Seconds(1.2f);   // the tags placed, the bars and their dots up, the tickets settled

        // ---------- 3. from above: every device on the tray wears its ticket's colour ----------
        yield return TagsOnTheTray(owners, "from above", "01-the-tray-from-above", true);
        TheTickets();

        // ---------- 4. in first person, at the till, looking at the tray ----------
        Transform till = player.CounterStation != null ? player.CounterStation.StandPoint : null;
        if (till != null && view.SetFirstPerson(true))
        {
            PutAce(till.position, till.eulerAngles.y);
            yield return Seconds(1.6f);
            AimAt(TrayMiddle(owners));
            yield return Seconds(.6f);
            yield return TagsOnTheTray(owners, "first person, at the till", "02-the-tray-first-person", false);
            view.SetFirstPerson(false);
            yield return Seconds(1.6f);
        }
        else Note("first person could not be entered at the till here: the tray isn't looked at from Ace's eye");

        // ---------- 5. the thrift find wears the thrift tag ----------
        yield return TheFind();
    }

    protected override void Restore()
    {
        if (view != null && view.FirstPersonSelected) view.SetFirstPerson(false);
    }

    // ---------- 1. the prefabs ----------

    // Every device prefab the café can make, as the spawner holds them (the walk-ins' pool) and as the days name them (the story
    // devices, the days' walk-in repairs, the thrift finds): each carries a JobMarker somewhere under it (a variant inherits its
    // base's).
    void ThePrefabs()
    {
        var prefabs = new HashSet<GameObject>();
        if (spawner.DevicePool != null) foreach (GameObject g in spawner.DevicePool) if (g != null) prefabs.Add(g);
        if (spawner.Schedule != null)
            foreach (DayDefinition day in spawner.Schedule)
            {
                if (day == null) continue;
                if (day.devices != null) foreach (GameObject g in day.devices) if (g != null) prefabs.Add(g);
                if (day.featuredRepair != null && day.featuredRepair.devicePrefab != null) prefabs.Add(day.featuredRepair.devicePrefab);
                if (day.walkInRepairs != null) foreach (FeaturedRepairRequest r in day.walkInRepairs) if (r != null && r.devicePrefab != null) prefabs.Add(r.devicePrefab);
                if (day.thriftFind != null && day.thriftFind.devicePrefab != null) prefabs.Add(day.thriftFind.devicePrefab);
            }
        var bare = prefabs.Where(g => g.GetComponentInChildren<JobMarker>(true) == null).Select(g => g.name).ToList();
        Check(prefabs.Count > 0 && bare.Count == 0,
            $"every device the café can make carries its tag in its prefab ({prefabs.Count} prefabs" +
            (bare.Count > 0 ? $"; without one: {string.Join(", ", bare)} (run Fixit Fidget › HUD › Tags 1; the game tags them as they spawn meanwhile)" : "") + ")");
    }

    // ---------- 2. the tray ----------

    // Grace's return (the day's story visit, her camera) and the walk-ins after her: each heard at the counter and their job taken
    // through the game's own calls (as the waiting-jobs labs do), until two devices are on the tray (or two minutes).
    IEnumerator FillTheTray()
    {
        float until = Time.realtimeSinceStartup + 120f, sendAt = Time.realtimeSinceStartup + 20f;
        while (Time.realtimeSinceStartup < until && OnTheTray().Count < DevicesWanted)
        {
            foreach (CustomerBrain c in FindObjectsByType<CustomerBrain>(FindObjectsInactive.Exclude))
            {
                if (c == null || !c.CanHearIntake) continue;
                c.HearIntake();
                if (c.CanAcceptJob)
                {
                    c.AcceptJob();
                    Note($"{c.CustomerName}'s job taken ({(c.Record != null ? c.Record.kind + " " + c.Record.deviceName : "?")})");
                }
                else Note($"{c.CustomerName}'s job can't be taken here (the tray full or no stock)");
            }
            // Nobody coming: one walk-in in at the door every 20 s (the lab's hand).
            if (Time.realtimeSinceStartup >= sendAt && CafeLabDirector.Instance != null && !FindObjectsByType<CustomerBrain>(FindObjectsInactive.Exclude).Any(c => c != null && !c.WasAccepted && !c.IsLeaving))
            {
                CafeLabDirector.Instance.SendCustomersNow(1);
                sendAt = Time.realtimeSinceStartup + 20f;
            }
            yield return Seconds(.25f);
        }
        CustomerBrain grace = spawner.FeaturedCustomer;
        if (grace != null && grace.ActiveJob != null)
            Check(OnTheTray().Contains(grace), $"Grace's {grace.Record?.deviceName} (the day's story device) is on the tray");
        else Note("Grace's return didn't put a device on the tray in the check's time: the story device is looked at only through its prefab");
    }

    // The customers whose device lies on the intake tray now (in service, a device at the bench's or the tray's, not in Ace's hands
    // and not on the bench).
    List<CustomerBrain> OnTheTray()
    {
        var list = new List<CustomerBrain>();
        DropSpot tray = FocusNameUI.SpotOf(DropSpot.SpotKind.Counter);
        foreach (CustomerBrain c in TicketRailUI.InService)
        {
            if (c == null || c.IsCounterRepair || c.ActiveJob == null) continue;
            JobBase job = c.ActiveJob;
            if (carry != null && carry.Contains(job) || StationInteractable.BenchHolds(job)) continue;
            if (tray != null && !tray.Holds(job)) continue;
            list.Add(c);
        }
        return list;
    }

    // ---------- 3/4. the tags, in the code and in the pixels ----------

    IEnumerator TagsOnTheTray(List<CustomerBrain> owners, string viewName, string photo, bool overhead)
    {
        yield return new WaitForEndOfFrame();
        Texture2D shot = ScreenCapture.CaptureScreenshotAsTexture();
        Color[] palette = JobIdentityManager.Instance != null ? JobIdentityManager.Instance.Palette : new Color[0];
        var lines = new List<string>();
        try
        {
            foreach (CustomerBrain owner in owners)
            {
                if (owner == null || owner.ActiveJob == null) continue;
                JobMarker tag = owner.ActiveJob.GetComponentInChildren<JobMarker>(true);
                string device = $"{owner.CustomerName}'s {owner.Record?.deviceName}";
                if (tag == null) { Check(false, $"{viewName}: {device} has a tag"); continue; }
                Vector3 s = Camera.main != null ? Camera.main.WorldToScreenPoint(tag.TagPosition) : new Vector3(0f, 0f, -1f);
                bool onScreen = s.z > 0f && s.x >= 0f && s.y >= 0f && s.x <= Screen.width && s.y <= Screen.height;
                if (!onScreen) { Note($"{viewName}: {device}'s tag isn't on the screen from here"); continue; }
                Check(tag.TagShowing && !tag.IsThrift && Same(tag.TagColour, owner.JobColor),
                    $"{viewName}: {device} wears its tag ({(tag.name == JobMarker.MadeWhilePlaying ? "made as it spawned" : "its prefab's own")}), in its job's colour {Hex(owner.JobColor)}");
                if (!tag.TagShowing) continue;
                Color seen = Average(shot, tag.TagScreenCentre, 1);
                int nearest = Nearest(seen, palette), wanted = Nearest(owner.JobColor, palette);
                Check(palette.Length > 0 && nearest == wanted && Distance(seen, owner.JobColor) < Distance(seen, UiSkin.Paper),
                    $"...in the photo its pixels are its colour ({Hex(seen)}: nearest of the café's six is {(nearest >= 0 ? Hex(palette[nearest]) : "none")}, its job's {Hex(owner.JobColor)})");
                lines.Add($"{device}: {Hex(owner.JobColor)} drawn {Hex(seen)}");
            }
        }
        finally { Destroy(shot); }
        if (lines.Count > 0) Note($"{viewName}: " + string.Join("; ", lines));
        yield return Photo(photo);
        if (overhead) yield return CloseOn(photo + "-close", TrayMiddle(owners));
    }

    // Every ticket's colour is its person's: the tape is the job's colour, the dot by their bar is too, and no two people waiting
    // share one while six or fewer wait.
    void TheTickets()
    {
        var seen = new List<Color>();
        foreach (JobTicket t in rail.Tickets)
        {
            if (t == null || t.Target == null) continue;
            CustomerBrain who = t.Target;
            Check(Same(t.TapeColour, who.JobColor) && t.TapeColour.a >= .999f,
                $"{who.CustomerName}'s ticket: its tape is their job's colour {Hex(who.JobColor)}, opaque ({Hex(t.TapeColour)} at {t.TapeColour.a:0.00})");
            if (pins != null && pins.TryGetDotColour(who.transform, out Color dot))
                Check(Same(dot, who.JobColor), $"...the dot by their bar is the same colour ({Hex(dot)})");
            else Note($"{who.CustomerName}'s bar isn't drawn now (off the screen, or not waiting): their dot isn't compared");
            seen.Add(who.JobColor);
        }
        int people = seen.Count, colours = seen.Select(Hex).Distinct().Count();
        Check(people > 6 || colours == people, $"no two people waiting share a colour ({people} tickets, {colours} colours)");
    }

    // ---------- 5. the thrift find ----------

    IEnumerator TheFind()
    {
        ThriftShelf shelf = ThriftShelf.Instance;
        JobBase find = shelf != null ? shelf.Find : null;
        if (find == null) { Note("no thrift find on its shelf today: its tag isn't checked"); yield break; }
        yield return Seconds(.6f);   // tagged a few times a second (JobMarker.TagTheFind)
        JobMarker tag = find.GetComponentInChildren<JobMarker>(true);
        Check(tag != null && tag.IsThrift && Same(tag.TagColour, ThriftShelf.Tape),
            $"the thrift find wears the thrift tag: the shop's brown {Hex(ThriftShelf.Tape)} with its price mark, never a customer's colour ({(tag != null ? Hex(tag.TagColour) : "no tag")})");
        if (tag == null) yield break;
        // 7 Nov 2026 (Builder C's 3.9 and request): fixed and back on its shelf, the find has C's paper price card ("$55" over
        // "tonight"), and then the card is its tag: the thrift tag stands aside, one tag on the find, never two. (Fixed or not
        // depends on the day so far; WaitingJobsCheck, which fixes the find, is asked to hold the fixed half too: see G's report.)
        if (shelf.PriceTagShowing)
        {
            yield return Frames(2);
            Check(shelf.PriceTagShowing && !tag.TagShowing,
                "the find is fixed and its paper price card stands at it: the thrift tag stands aside (one tag, not two)");
            yield return Photo("03-the-thrift-find-with-its-card");
            yield break;
        }
        yield return new WaitForEndOfFrame();
        Vector3 s = Camera.main != null ? Camera.main.WorldToScreenPoint(tag.TagPosition) : new Vector3(0f, 0f, -1f);
        bool onScreen = s.z > 0f && s.x >= 0f && s.y >= 0f && s.x <= Screen.width && s.y <= Screen.height;
        if (!onScreen) { Note("the thrift find's tag isn't on the screen from above here: its pixels aren't checked"); yield break; }
        Check(tag.TagShowing && tag.PriceMarkShowing, "...shown from above, its price mark on it");
        Texture2D shot = ScreenCapture.CaptureScreenshotAsTexture();
        try
        {
            // The ring of brown round the price mark (between the mark and the paper rim): nearer the shop's brown than any job colour.
            Color[] palette = JobIdentityManager.Instance != null ? JobIdentityManager.Instance.Palette : new Color[0];
            Vector2 c = tag.TagScreenCentre;
            float r = tag.TagScreenWidth * .3f;
            Color brown = (Average(shot, c + new Vector2(r, 0f), 0) + Average(shot, c + new Vector2(-r, 0f), 0)) * .5f;
            float toTape = Distance(brown, ThriftShelf.Tape);
            float toJobs = palette.Length > 0 ? palette.Min(p => Distance(brown, p)) : float.MaxValue;
            Check(toTape < toJobs, $"...in the photo its colour is the shop's brown ({Hex(brown)}), nearer it than any job colour");
        }
        finally { Destroy(shot); }
        yield return Photo("03-the-thrift-find");
        yield return CloseOn("03-the-thrift-find-close", (Vector2)s);   // s is already on the screen
    }

    // ---------- helpers ----------

    static Vector3 TrayMiddle(List<CustomerBrain> owners)
    {
        Vector3 sum = Vector3.zero;
        int n = 0;
        foreach (CustomerBrain o in owners)
            if (o != null && o.ActiveJob != null) { sum += DeviceBounds.Centre(o.ActiveJob.gameObject); n++; }
        if (n > 0) return sum / n;
        DropSpot tray = FocusNameUI.SpotOf(DropSpot.SpotKind.Counter);
        return tray != null ? tray.transform.position : Vector3.zero;
    }

    // A close look round a point, three times as large as a 1080p screen shows it (as the Day 1 guide lab does with heads): the tags
    // are 15 px across, so a photo of the whole café can't show them to the eye.
    IEnumerator CloseOn(string name, Vector3 world)
    {
        yield return new WaitForEndOfFrame();
        Camera cam = Camera.main;
        if (cam == null) yield break;
        Vector3 at = cam.WorldToScreenPoint(world);
        if (at.z <= 0f) yield break;
        yield return CloseOn(name, (Vector2)at);
    }

    IEnumerator CloseOn(string name, Vector2 at)
    {
        yield return new WaitForEndOfFrame();
        Texture2D shot = ScreenCapture.CaptureScreenshotAsTexture();
        Texture2D big = null;
        try
        {
            float sx = shot.width / (float)Mathf.Max(1, Screen.width), sy = shot.height / (float)Mathf.Max(1, Screen.height);
            float sf = Mathf.Max(.5f, Screen.height / 1080f);
            int w = Mathf.Clamp(Mathf.RoundToInt(360f * sf * sx), 8, shot.width), h = Mathf.Clamp(Mathf.RoundToInt(200f * sf * sy), 8, shot.height);
            int x = Mathf.Clamp(Mathf.RoundToInt(at.x * sx) - w / 2, 0, shot.width - w), y = Mathf.Clamp(Mathf.RoundToInt(at.y * sy) - h / 2, 0, shot.height - h);
            Color[] cut = shot.GetPixels(x, y, w, h);
            const int Zoom = 3;
            int bw = 360 * Zoom, bh = 200 * Zoom;
            var pixels = new Color[bw * bh];
            for (int j = 0; j < bh; j++)
                for (int i = 0; i < bw; i++)
                {
                    int px = Mathf.Clamp(i * w / bw, 0, w - 1), py = Mathf.Clamp(j * h / bh, 0, h - 1);
                    pixels[j * bw + i] = cut[py * w + px];
                }
            big = new Texture2D(bw, bh, TextureFormat.RGB24, false);
            big.SetPixels(pixels);
            big.Apply();
            photos++;
            File.WriteAllBytes(Path.Combine(folder, name + ".png"), big.EncodeToPNG());
        }
        finally
        {
            if (big != null) Destroy(big);
            Destroy(shot);
        }
    }

    static Color Average(Texture2D shot, Vector2 at, int around)
    {
        float sx = shot.width / (float)Mathf.Max(1, Screen.width), sy = shot.height / (float)Mathf.Max(1, Screen.height);
        int x = Mathf.RoundToInt(at.x * sx), y = Mathf.RoundToInt(at.y * sy);
        Color sum = Color.clear;
        int n = 0;
        for (int dy = -around; dy <= around; dy++)
            for (int dx = -around; dx <= around; dx++)
            {
                sum += shot.GetPixel(Mathf.Clamp(x + dx, 0, shot.width - 1), Mathf.Clamp(y + dy, 0, shot.height - 1));
                n++;
            }
        return n > 0 ? sum / n : Color.clear;
    }

    static int Nearest(Color c, Color[] palette)
    {
        int best = -1;
        float least = float.MaxValue;
        for (int i = 0; i < palette.Length; i++)
        {
            float d = Distance(c, palette[i]);
            if (d < least) { least = d; best = i; }
        }
        return best;
    }

    static float Distance(Color a, Color b) => Mathf.Abs(a.r - b.r) + Mathf.Abs(a.g - b.g) + Mathf.Abs(a.b - b.b);

    static bool Same(Color a, Color b) => Mathf.Abs(a.r - b.r) < .004f && Mathf.Abs(a.g - b.g) < .004f && Mathf.Abs(a.b - b.b) < .004f;

    static string Hex(Color c) => "#" + ColorUtility.ToHtmlStringRGB(c);

    void PutAce(Vector3 at, float yaw)
    {
        var controller = player.GetComponent<CharacterController>();
        at.y = player.transform.position.y;
        bool was = controller != null && controller.enabled;
        if (controller != null) controller.enabled = false;
        player.transform.SetPositionAndRotation(at, Quaternion.Euler(0f, yaw, 0f));
        if (controller != null) controller.enabled = was;
    }

    // First person: the view turned onto a point, a little under the middle of the screen.
    void AimAt(Vector3 point)
    {
        Camera cam = Camera.main;
        if (cam == null || view == null) return;
        Vector3 d = point - cam.transform.position;
        float flat = new Vector2(d.x, d.z).magnitude;
        view.LookTo(Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, Mathf.Atan2(-d.y, Mathf.Max(.1f, flat)) * Mathf.Rad2Deg - 6f);
    }
}
