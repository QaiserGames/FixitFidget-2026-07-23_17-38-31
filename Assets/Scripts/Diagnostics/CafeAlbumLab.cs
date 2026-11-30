using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;

// ---------------------------------------------------------------------------
// THE CAFÉ'S ALBUM: A PLAY CHECK THAT DRIVES ITSELF (29 Nov 2026, "the café is the baby": then and now)
//
// Fixit Fidget > Café > Album - the café's picture, then and now (lab, drives itself)   (CafeAlbumSteps)
//
// A lab session on the lab's own save (CafeLab.SaveFileName; his playtest save is never used), starting on a new game's
// half-finished café, Day 1, the autopilot off. The menu leaves ONE STALE PICTURE beside the lab's save before Play (and lists
// the save's folder into Logs/CafeAlbum/the-save-folder-before-play.txt). [Café album]:
//   The session's start. A lab session starts with an empty album: the stale picture is gone before anything read it, First
//      and Latest are empty (every lab shares the lab's save name, so one lab's picture must never be the next lab's "First").
//   Day 1. The lab goes into first person (the beams hang overhead), then lets the morning come: the album takes its picture by
//      itself after a quiet 2 s. Judged: the file beside the lab's save and named after it; 960 x 540; not dark (its median
//      brightness); taken from the roof's home (the camera's place and lens at the render, heard from the render pipeline); the
//      ceiling's pieces not drawn during that render and hanging again after; Ace drawn in it; First and Latest for the phone;
//      once only (a wait, then asked by hand). Then pixels: the album's own render made in first person, on the roof, and
//      while a wall is a ghost for the player, compared.
//   Closing. A bistro table bought and placed the game's way (CafeLayout.Buy at a quietly closed day, as the Days labs' week).
//   Day 2. The morning's picture again by itself: it differs from the first where the table stands; the first is the same bytes.
//   Day 3. TakeNow on the day's first frame, timed (the render, the encode, the write); Day 2's file gone, two files kept; the
//      morning takes no second one.
//   New Game. The title's own call (SaveManager.StartNewGameKeepingACopy): neither picture shown, both kept as copies in
//      backups/; then the same reload the title makes, the new game's album empty, and its own first picture on its Day 1.
//   The save's folder and its backups listed before and after: no file that is not the lab's created, changed or removed.
// The lab's object outlives the reload (DontDestroyOnLoad). At the end it removes the lab's pictures and their copies, so no
// other lab starts with this one's album. Report, photos and the album's own pictures: Logs/CafeAlbum/album-<time>/.
// ---------------------------------------------------------------------------
public sealed class CafeAlbumLab : PlayLab
{
    public const string PendingKey = "FixitFidget.CafeAlbum.Lab";
    /// <summary>The menu's note for this session (PlayerPrefs, read once): how many bytes the stale picture it left beside the
    /// lab's save before Play has (0: it left none).</summary>
    public const string PlantedKey = "FixitFidget.CafeAlbum.LabPlanted";
    /// <summary>The save's folder as the menu listed it before Play was pressed (Listing's lines, a tab between a file and its
    /// size and time): the lab judges "nothing of his was touched" from before the session began.</summary>
    public static string BeforeFile => Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Logs", "CafeAlbum", "the-save-folder-before-play.txt"));

    /// <summary>A picture is dark under this median brightness (0 to 255).</summary>
    const float DarkUnder = 40f;
    /// <summary>A pixel differs when any of its three colours moved by more than this (of 255); more for a wall's see-through copy.</summary>
    const int Differs = 24, WallDiffers = 40;
    /// <summary>The same view rendered twice (first person, the roof) may differ in at most this share of its pixels, percent.</summary>
    const float SameViewMost = 3f;
    /// <summary>Where a faded wall stands, at most this share of the picture's pixels may differ from the home view's, percent (a ghost is 80).</summary>
    const float WallBoxMost = 25f;
    /// <summary>Where the new table stands, at least this share of the pixels changed, percent.</summary>
    const float PieceBoxLeast = 15f;
    /// <summary>TakeNow, all in one frame, takes at most this, milliseconds.</summary>
    const float TakeNowMost = 250f;

    protected override string Title => "The café's album: its picture, then and now - play check";
    protected override string Tag => "[Café album]";

#if UNITY_EDITOR
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void StartFromTheEditor()
    {
        if (PlayerPrefs.GetInt(PendingKey, 0) == 0) return;
        PlayerPrefs.DeleteKey(PendingKey);
        PlayerPrefs.Save();
        if (!CafeLab.Active)
        {
            Debug.LogWarning("[Café album] The check was asked for outside a lab session; it only runs in the lab.");
            return;
        }
        CafeAlbum.LabWait = true;   // the morning's picture waits until the lab is in first person
        int stale = PlayerPrefs.GetInt(PlantedKey, 0);
        if (PlayerPrefs.HasKey(PlantedKey))
        {
            PlayerPrefs.DeleteKey(PlantedKey);
            PlayerPrefs.Save();
        }
        var go = new GameObject("Café album check (this Play session only)");
        DontDestroyOnLoad(go);
        var lab = go.AddComponent<CafeAlbumLab>();
        lab.planted = stale;
        lab.folder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Logs", "CafeAlbum", $"album-{DateTime.Now:yyyy-MM-dd_HHmmss}"));
    }
#endif

    static string LabStem => Path.GetFileNameWithoutExtension(CafeLab.SaveFileName);
    static string LabSavePath => Path.Combine(Application.persistentDataPath, CafeLab.SaveFileName);
    static string HisSavePath => Path.Combine(Application.persistentDataPath, FurnitureCheck.PlaytestSaveName);

    // The stale picture the menu left beside the lab's save before Play, bytes (0: none).
    int planted;
    DayClock clock;
    SaveManager saves;
    CafeLayout layout;
    CafeViewMode view;
    int changed;
    bool listening;
    // What the render pipeline said of the album's camera: how often it rendered, and at its last render where it stood, its
    // lens, how many of the ceiling's pieces and of the floor marker's parts were drawn, and whether Ace's body was.
    int renders, ceilingDrawn, markerDrawn;
    Vector3 camAt;
    Quaternion camRot = Quaternion.identity;
    float camLens = 44f;
    bool aceDrawn;
    readonly List<string> copiesMade = new List<string>();

    protected override void Restore()
    {
        CafeAlbum.LabWait = false;
        StopListening();
        // The lab's own litter: its pictures beside the lab's save, and the copies its New Game kept (all named after the lab's save).
        int removed = CafeAlbum.RemoveLabPictures(), copies = 0;
        foreach (string copy in copiesMade)
        {
            if (string.IsNullOrEmpty(copy) || !Path.GetFileName(copy).StartsWith(LabStem, StringComparison.Ordinal) || !File.Exists(copy)) continue;
            File.Delete(copy);
            copies++;
        }
        Note($"put back: {removed} lab picture(s) removed, and {copies} copies the lab's New Game kept (the pictures' and the lab save's), so no other lab starts with this album");
    }

    void OnDestroy() => StopListening();

    void Listen()
    {
        if (listening) return;
        listening = true;
        CafeAlbum.Changed += OnChanged;
        RenderPipelineManager.beginCameraRendering += OnCamera;
    }

    void StopListening()
    {
        if (!listening) return;
        listening = false;
        CafeAlbum.Changed -= OnChanged;
        RenderPipelineManager.beginCameraRendering -= OnCamera;
    }

    void OnChanged() => changed++;

    // The game as it really is at the moment the album's camera renders.
    void OnCamera(ScriptableRenderContext context, Camera cam)
    {
        if (cam == null || cam.name != CafeAlbum.CameraName) return;
        renders++;
        camAt = cam.transform.position;
        camRot = cam.transform.rotation;
        camLens = cam.fieldOfView;
        ceilingDrawn = Hanging();
        markerDrawn = MarkerParts();
        AceBody body = view != null ? view.GetComponent<AceBody>() : null;
        aceDrawn = body != null && body.Drawn;
    }

    void FindTheGame()
    {
        clock = DayClock.Instance;
        saves = SaveManager.Instance;
        layout = CafeLayout.Instance;
        view = FindAnyObjectByType<CafeViewMode>();
    }

    static bool GameIsOpen() => DayClock.Instance != null && DayClock.Instance.IsOpen && !DayClock.Instance.DayOver && Camera.main != null
                                && SaveManager.Instance != null && CafeLayout.Instance != null && FindAnyObjectByType<CafeViewMode>() != null;

    protected override IEnumerator Run()
    {
        // The save's folder as it was before Play was pressed (the menu's list), so the session's own start is judged too.
        Dictionary<string, string> before = ListedBeforePlay();
        bool beforePlay = before != null;
        if (before == null) before = Listing();
        List<int> hisBefore = CafeAlbum.DaysBeside(HisSavePath);
        Listen();

        yield return Until(GameIsOpen, 40f, "the lab's day is open");
        if (!lastWait) yield break;
        FindTheGame();
        string savePath = saves.SaveFilePath;
        Check(CafeLab.Active && Path.GetFileName(savePath) == CafeLab.SaveFileName,
            $"This is a lab session on the lab's own save ({Path.GetFileName(savePath)}; his playtest save {FurnitureCheck.PlaytestSaveName} is not used)");
        string staleFile = CafeAlbum.PathOf(1);
        Check(planted > 0 && CafeAlbum.LabPicturesRemovedAtStart == 1 && !File.Exists(staleFile) && CafeAlbum.DaysBeside(savePath).Count == 0
              && CafeAlbum.First == null && CafeAlbum.Latest == null && CafeAlbum.FirstDay == 0 && CafeAlbum.LatestDay == 0 && CafeAlbum.Takes == 0,
            $"A lab session starts with an empty album: before Play the menu left one stale picture beside the lab's save ({Path.GetFileName(staleFile)}, {planted} bytes; " +
            $"more than 0), the album removed {CafeAlbum.LabPicturesRemovedAtStart} as the session began (1), and now {CafeAlbum.DaysBeside(savePath).Count} stand there (0) and " +
            $"First and Latest are {(CafeAlbum.First == null && CafeAlbum.Latest == null ? "empty" : "NOT empty")} (days {CafeAlbum.FirstDay} and {CafeAlbum.LatestDay}; 0 and 0)");
        int lying = 0;
        foreach (DustSheet sheet in layout.Sheets) if (sheet != null && sheet.Lying) lying++;
        Check(Spine.InCafe && clock.Day == 1 && layout.Seats == 10 && lying == 5 && CafeAlbum.DaysBeside(savePath).Count == 0 && CafeAlbum.First == null,
            $"It starts on a new game's half-finished café with an empty album: Day {clock.Day} (1), {layout.Seats} seats (10), {lying} dust sheets " +
            $"lying (5), {CafeAlbum.DaysBeside(savePath).Count} pictures beside the lab's save (0)");

        // ================================================================== Day 1: the morning's own picture, from first person
        yield return Await(() => view.FirstPersonSelected || view.SetFirstPerson(true), 10f);
        yield return Seconds(.7f);   // the view's own blend into first person
        int hanging = Hanging();
        Check(view.FirstPersonSelected && hanging > 0 && CafeAlbum.Takes == 0,
            $"Before the picture the player stands in first person, where {hanging} of the ceiling's {view.overheadFixtures.Length} pieces hang over " +
            $"the room (1 or more), and the album has waited for it ({CafeAlbum.Takes} pictures taken so far, 0)");
        yield return Photo("01-first-person-the-beams-hang-overhead");
        int marker = MarkerParts();
        renders = 0;
        float released = Time.realtimeSinceStartup;
        CafeAlbum.LabWait = false;
        yield return Until(() => CafeAlbum.Takes >= 1, 25f, "On Day 1's morning the album takes the café's picture by itself");
        if (!lastWait)
        {
            Note("the album: " + CafeAlbum.Describe());
            yield break;
        }
        float waited = Time.realtimeSinceStartup - released;
        Check(waited >= CafeAlbum.QuietSeconds, $"It waited for a quiet morning first: {waited:0.0} s after the lab let it ({CafeAlbum.QuietSeconds:0.0} or more)");
        string file1 = CafeAlbum.PathOf(1);
        List<int> days = CafeAlbum.DaysBeside(savePath);
        Check(File.Exists(file1) && Path.GetDirectoryName(file1) == Path.GetDirectoryName(savePath)
              && Path.GetFileName(file1) == LabStem + CafeAlbum.FileMark + "001" + CafeAlbum.FileEnd && days.Count == 1,
            $"Its file stands beside the lab's save and is named after it: {Path.GetFileName(file1)} in the save's own folder ({days.Count} picture there, 1)");
        byte[] firstBytes = Read(file1);
        Color32[] firstPx = Pixels(firstBytes, out int w1, out int h1);
        float median = Median(firstPx);
        Check(w1 == CafeAlbum.Width && h1 == CafeAlbum.Height, $"It is {w1} x {h1} pixels ({CafeAlbum.Width} x {CafeAlbum.Height})");
        Check(firstPx != null && median >= DarkUnder, $"It is not dark: its median brightness is {median:0} of 255 ({DarkUnder:0} or more)");
        Check(renders == 1 && ceilingDrawn == 0 && Hanging() == hanging,
            $"The ceiling does not lie across the room in it: while the picture was rendered {ceilingDrawn} of the {hanging} hanging pieces were drawn " +
            $"(0; judged in {renders} render, 1), and after it {Hanging()} hang over the player again ({hanging})");
        Vector3 home = view.OverheadHome;
        Quaternion homeAngle = Quaternion.Euler(home.y, home.x, 0f);
        Vector3 homeAt = view.isometricFocus - homeAngle * Vector3.forward * home.z;
        float homeLens = view.isometricCamera != null ? view.isometricCamera.Lens.FieldOfView : 0f;
        Check(renders >= 1 && Vector3.Distance(camAt, homeAt) < .02f && Quaternion.Angle(camRot, homeAngle) < .1f && Mathf.Abs(camLens - homeLens) < .05f,
            $"It is taken from the roof's home view though the player was in first person: its camera stood at {P(camAt)} with a {camLens:0.#} degree " +
            $"lens, and the roof camera's home is {P(homeAt)} with {homeLens:0.#} (the scout read (0.00, 23.79, -15.87) and 44)");
        AceBody body = view.GetComponent<AceBody>();
        if (body != null && body.Worn)
            Check(aceDrawn && !body.Drawn, $"Ace is in it though first person hides his body: it was drawn while the picture was rendered ({(aceDrawn ? "yes" : "NO")}) and is hidden again after ({(body.Drawn ? "NO" : "yes")})");
        else Note("Ace wears no body in this scene: whether he is in the picture was not judged");
        if (marker > 0)
            Check(markerDrawn == 0 && MarkerParts() == marker, $"Day 1's floor marker is not in it: {markerDrawn} of its {marker} parts were drawn while the picture was rendered (0), and {MarkerParts()} show again after ({marker})");
        else Note("the floor marker was not up at the picture's moment: that it is kept out was not judged");
        Texture2D firstTexture = CafeAlbum.First;
        Check(firstTexture != null && CafeAlbum.FirstDay == 1 && ReferenceEquals(CafeAlbum.Latest, firstTexture) && CafeAlbum.LatestDay == 1
              && firstTexture.width == CafeAlbum.Width && firstTexture.height == CafeAlbum.Height && changed == 1,
            $"The phone can read it: First is Day {CafeAlbum.FirstDay}'s picture (1), {(firstTexture != null ? firstTexture.width : 0)} x {(firstTexture != null ? firstTexture.height : 0)}, " +
            $"Latest is {(ReferenceEquals(CafeAlbum.Latest, firstTexture) ? "the same object" : "ANOTHER object")} while only one exists, and Changed was raised {changed} time (1)");
        Vector3 cost = CafeAlbum.LastCost;
        Note($"the morning's own picture cost {cost.x:0} ms (the render and read-back), {cost.y:0} ms (the encode) and {cost.z:0} ms (the write), each in a frame of its own; the file is {CafeAlbum.LastFileBytes / 1024} KB");
        Copy(file1, "02-album-day-001-the-first-morning.png");

        // Once only: two more quiet stretches pass, then it is asked by hand.
        float more = CafeAlbum.QuietSeconds * 2f + 1f;
        yield return Seconds(more);
        bool again = CafeAlbum.TakeNow(out string whyNot);
        Check(CafeAlbum.Takes == 1 && renders == 1 && !again,
            $"A day that has its picture is not taken again: after {more:0} more quiet seconds {CafeAlbum.Takes} picture was taken (1; its camera rendered {renders} time, 1), " +
            $"and asked by hand the album says \"{whyNot}\"");

        // The same render in first person and on the roof, in pixels.
        Color32[] inFirstPerson = Rendered("03-rendered-while-in-first-person");
        view.SetFirstPerson(false);
        view.OrbitTo(home.x, home.y, home.z);
        yield return Until(() => view.OverheadShown && Hanging() == 0, 5f, "Back on the roof the ceiling's pieces are hidden for the player (0 hang)");
        Color32[] onTheRoof = Rendered("04-rendered-while-on-the-roof");
        float same = Share(inFirstPerson, onTheRoof, null, Differs);
        Check(same >= 0f && same <= SameViewMost,
            $"The picture is the same whether the player is in first person or on the roof: {same:0.00}% of its pixels differ between the two renders (at most {SameViewMost:0}%)");
        yield return Photo("05-from-the-roof-at-home-compare-with-02");

        // A wall that is a ghost for the player is whole in the picture.
        view.OrbitTo(home.x + 180f, home.y, home.z);
        yield return Await(() => Ghosts() > 0, 6f);
        int ghosts = Ghosts();
        yield return Photo("06-looking-from-behind-a-wall-is-a-ghost");
        Color32[] behind = Rendered("07-rendered-while-that-wall-is-a-ghost");
        float worst = -1f;
        foreach (CutawayWall cut in view.CutawayWalls)
        {
            if (cut == null || !cut.Fades || cut.Progress < .99f) continue;
            Bounds above = cut.FullBounds;
            above.SetMinMax(new Vector3(above.min.x, cut.GhostFrom, above.min.z), above.max);
            worst = Mathf.Max(worst, Share(onTheRoof, behind, Box(above, 0), WallDiffers));
        }
        Check(ghosts > 0 && worst >= 0f && worst <= WallBoxMost,
            $"A wall that has faded for the player is whole in the picture: looking from behind, {ghosts} wall(s) are ghosts on screen (1 or more), and where the " +
            $"most changed of them stands {worst:0.0}% of the picture's pixels differ from the home view's (at most {WallBoxMost:0}%; a ghost would be about 80)");
        view.OrbitTo(home.x, home.y, home.z);
        yield return Await(() => Lowered() == 0, 6f);

        // ================================================================== closing: one piece of furniture, the game's way
        clock.LabCloseQuietly();
        FurnitureDefinition bistro = layout.Catalogue != null ? layout.Catalogue.Find("Bistro table") : null;
        int seatsBefore = layout.Seats;
        PlacedPiece made = bistro != null ? layout.Buy(bistro, new Vector3(-4.75f, 0f, 10.25f), 90f) : null;
        // (The Days labs' own spot for Day 1's free first table. Should the rules refuse it here, the first spot they allow.)
        for (float z = 11f; made == null && bistro != null && z >= 2f; z -= .5f)
            for (float x = -6f; made == null && x <= 6f; x += .5f)
                made = layout.Buy(bistro, new Vector3(x, 0f, z), 90f) ?? layout.Buy(bistro, new Vector3(x, 0f, z), 0f);
        Check(made != null && layout.Seats > seatsBefore,
            made != null
                ? $"At Day 1's closing a bistro table is bought and placed the game's own way (CafeLayout.Buy) at ({made.Pivot.x:0.00}, {made.Pivot.z:0.00}): the room has {layout.Seats} seats now ({seatsBefore} before)"
                : $"At Day 1's closing a bistro table is bought and placed the game's own way (it was refused everywhere: {layout.LastResult}; closed: {CafeLayout.Closed})");

        // ================================================================== Day 2: the newest differs where the piece stands
        yield return NextMorning(2);
        if (!lastWait) yield break;
        yield return Until(() => CafeAlbum.Takes >= 2, 25f, "On Day 2's morning the album takes the picture by itself again");
        string file2 = CafeAlbum.PathOf(2);
        Color32[] secondPx = Pixels(Read(file2), out int w2, out int h2);
        if (made != null)
        {
            RectInt box = Box(BoundsOf(made.gameObject), 3);
            float inBox = Share(firstPx, secondPx, box, Differs), overAll = Share(firstPx, secondPx, null, Differs);
            Check(inBox >= PieceBoxLeast,
                $"The newest picture shows the new table: where it stands ({box.width} x {box.height} pixels at {box.xMin}, {CafeAlbum.Height - box.yMax} from the picture's top left) " +
                $"{inBox:0}% of the pixels changed since the first ({PieceBoxLeast:0}% or more; {overAll:0.0}% over the whole picture)");
        }
        else Check(false, "The newest picture shows the new table (no table was placed, so nothing was judged)");
        byte[] firstNow = Read(file1);
        Check(SameBytes(firstBytes, firstNow), $"The first picture is untouched on disk: {(firstNow != null ? firstNow.Length : 0)} bytes, the same as the {(firstBytes != null ? firstBytes.Length : 0)} of Day 1");
        days = CafeAlbum.DaysBeside(savePath);
        Texture2D latestTexture = CafeAlbum.Latest;
        Check(ReferenceEquals(CafeAlbum.First, firstTexture) && CafeAlbum.FirstDay == 1 && latestTexture != null && !ReferenceEquals(latestTexture, firstTexture)
              && CafeAlbum.LatestDay == 2 && w2 == CafeAlbum.Width && h2 == CafeAlbum.Height && changed == 2 && days.Count == 2,
            $"The phone has then and now: First is still Day {CafeAlbum.FirstDay}'s (1, the same object), Latest is Day {CafeAlbum.LatestDay}'s (2, {w2} x {h2}), " +
            $"Changed was raised {changed} times (2), and {days.Count} pictures stand beside the save (2)");
        Copy(file2, "10-album-day-002-with-the-new-table.png");
        yield return Photo("08-from-the-roof-day-2-the-new-table");
        if (made != null && view.SetFirstPerson(true))
        {
            Vector3 to = BoundsOf(made.gameObject).center - view.EyePoint;
            view.LookTo(Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg, -Mathf.Atan2(to.y, new Vector2(to.x, to.z).magnitude) * Mathf.Rad2Deg);
            yield return Seconds(.7f);
            yield return Photo("09-first-person-day-2-the-new-table");
            view.SetFirstPerson(false);
            yield return Seconds(.5f);
        }
        else Note("first person could not be entered on Day 2: the new table was not photographed from it");

        // ================================================================== Day 3: TakeNow, timed; two files kept
        yield return NextMorning(3);
        if (!lastWait) yield break;
        var watch = System.Diagnostics.Stopwatch.StartNew();
        bool took = CafeAlbum.TakeNow(out string why3);
        float ms = (float)watch.Elapsed.TotalMilliseconds;
        cost = CafeAlbum.LastCost;
        Check(took && ms <= TakeNowMost,
            $"Asked by hand as Day 3 opens, TakeNow takes the picture in {ms:0} ms, all in one frame (at most {TakeNowMost:0}): the render and read-back {cost.x:0} ms, " +
            $"the encode {cost.y:0} ms, the write {cost.z:0} ms, a file of {CafeAlbum.LastFileBytes / 1024} KB" + (took ? "" : $" (it said: {why3})"));
        string file3 = CafeAlbum.PathOf(3);
        days = CafeAlbum.DaysBeside(savePath);
        Check(days.Count == 2 && days[0] == 1 && days[1] == 3 && !File.Exists(file2) && SameBytes(firstBytes, Read(file1)) && CafeAlbum.LatestDay == 3 && CafeAlbum.FirstDay == 1,
            $"Two pictures are kept, the first and the newest: after Day 3's the save's folder holds Day {string.Join(" and Day ", days)} (1 and 3), Day 2's file is " +
            $"{(File.Exists(file2) ? "STILL THERE" : "gone")}, and the first is still the same {(firstBytes != null ? firstBytes.Length : 0)} bytes");
        yield return Seconds(more);
        Check(CafeAlbum.Takes == 3, $"...and the morning takes no second picture after it: {CafeAlbum.Takes} pictures this session after {more:0} more quiet seconds (3)");
        Copy(file3, "11-album-day-003-the-newest.png");
        byte[] newestBytes = Read(file3);

        // ================================================================== New Game: neither picture is shown; both are kept
        CafeAlbum.LabWait = true;   // the new game's first picture waits until the lab has looked at the empty album
        bool newGame = saves.StartNewGameKeepingACopy(out string keptSave, out string problem);
        var copies = new List<string>(CafeAlbum.PutAwayCopies);
        copiesMade.AddRange(copies);
        if (keptSave != null) copiesMade.Add(keptSave);
        days = CafeAlbum.DaysBeside(savePath);
        Check(newGame && CafeAlbum.First == null && CafeAlbum.Latest == null && CafeAlbum.FirstDay == 0 && CafeAlbum.LatestDay == 0 && days.Count == 0 && changed == 4,
            $"New Game (the title's own call) shows neither picture: First and Latest are {(CafeAlbum.First == null && CafeAlbum.Latest == null ? "empty" : "NOT empty")} " +
            $"(days {CafeAlbum.FirstDay} and {CafeAlbum.LatestDay}; 0 and 0), {days.Count} pictures stand beside the save (0), and Changed was raised {changed} times (4)" +
            (newGame ? "" : $" (it said: {problem})"));
        string backups = Path.Combine(Path.GetDirectoryName(savePath) ?? "", SaveManager.BackupsFolderName);
        bool keptWhole = copies.Count == 2 && SameBytes(firstBytes, Read(copies[0])) && SameBytes(newestBytes, Read(copies[1]))
                         && Path.GetDirectoryName(copies[0]) == backups && Path.GetDirectoryName(copies[1]) == backups
                         && Path.GetFileName(copies[0]).StartsWith(Path.GetFileName(file1) + ".", StringComparison.Ordinal) && copies[0].EndsWith(".bak", StringComparison.Ordinal)
                         && Path.GetFileName(copies[1]).StartsWith(Path.GetFileName(file3) + ".", StringComparison.Ordinal) && copies[1].EndsWith(".bak", StringComparison.Ordinal);
        Check(keptWhole && keptSave != null && Path.GetDirectoryName(keptSave) == backups,
            $"...and neither is lost: {copies.Count} copies stand in {SaveManager.BackupsFolderName}/ beside the save's own copy (2), named the house's way " +
            $"({(copies.Count > 0 ? Path.GetFileName(copies[0]) : "none")}), byte for byte the first ({(firstBytes != null ? firstBytes.Length : 0)} bytes) and the newest ({(newestBytes != null ? newestBytes.Length : 0)} bytes)");
        bool early = CafeAlbum.TakeNow(out string whyEarly);
        Check(!early && CafeAlbum.Takes == 3, $"No picture is taken between New Game and the new game's scene: asked by hand the album says \"{whyEarly}\"");

        // The same reload the title's New Game makes; then the new game's own first morning.
        DayClock oldClock = clock;
        DateTime newGameAt = DateTime.UtcNow;
        Spine.ReloadIntoTheChapter();
        yield return null;
        yield return Until(() => GameIsOpen() && !ReferenceEquals(DayClock.Instance, oldClock), 60f, "The new game's scene comes in (the reload the title's New Game makes)");
        if (lastWait)
        {
            FindTheGame();
            days = CafeAlbum.DaysBeside(saves.SaveFilePath);
            Check(clock.Day == 1 && !saves.HasSave && CafeAlbum.First == null && CafeAlbum.Latest == null && days.Count == 0 && CafeAlbum.Takes == 3,
                $"After the reload the new game's album is empty: Day {clock.Day} (1), {(saves.HasSave ? "A SAVE" : "no save")} on disk yet, First and Latest " +
                $"{(CafeAlbum.First == null && CafeAlbum.Latest == null ? "empty" : "NOT empty")}, {days.Count} pictures beside the save (0)");
            CafeAlbum.LabWait = false;
            yield return Until(() => CafeAlbum.Takes >= 4, 25f, "The new game's first morning takes its own first picture");
            string fresh = CafeAlbum.PathOf(1);
            bool isNew = File.Exists(fresh) && File.GetLastWriteTimeUtc(fresh) >= newGameAt.AddSeconds(-1);
            Check(CafeAlbum.FirstDay == 1 && CafeAlbum.LatestDay == 1 && isNew,
                $"The new game's first picture is its own: First is Day {CafeAlbum.FirstDay}'s (1), written {(isNew ? "after" : "BEFORE")} New Game was pressed");
            Copy(fresh, "12-album-new-game-day-001.png");
        }

        // ================================================================== nothing of his was touched
        Dictionary<string, string> after = Listing();
        int others = 0, created = 0, altered = 0, removed = 0;
        var named = new List<string>();
        foreach (KeyValuePair<string, string> file in before)
        {
            if (IsTheLabs(file.Key)) continue;
            others++;
            if (!after.TryGetValue(file.Key, out string now)) { removed++; named.Add(file.Key + " removed"); }
            else if (now != file.Value) { altered++; named.Add(file.Key + " changed"); }
        }
        foreach (KeyValuePair<string, string> file in after)
            if (!IsTheLabs(file.Key) && !before.ContainsKey(file.Key)) { created++; named.Add(file.Key + " created"); }
        Check(beforePlay && others > 0 && created == 0 && altered == 0 && removed == 0,
            $"Nothing of his was touched, the session's start included: of the {others} files in the save's folder and its {SaveManager.BackupsFolderName}/ that are not the " +
            $"lab's (1 or more judged; listed {(beforePlay ? "by the menu before Play was pressed" : "AS THE LAB BEGAN, the menu's list was not found")}), " +
            $"{created} were created, {altered} changed and {removed} removed (0, 0 and 0)" + (named.Count > 0 ? ": " + string.Join("; ", named.GetRange(0, Mathf.Min(6, named.Count))) : ""));
        List<int> hisAfter = CafeAlbum.DaysBeside(HisSavePath);
        string labName = Path.GetFileName(CafeAlbum.FileOf(LabSavePath, 1)), hisName = Path.GetFileName(CafeAlbum.FileOf(HisSavePath, 1));
        Check(labName != hisName && !labName.StartsWith(Path.GetFileNameWithoutExtension(HisSavePath), StringComparison.Ordinal)
              && hisAfter.Count == hisBefore.Count && string.Join(",", hisAfter) == string.Join(",", hisBefore),
            $"A lab's pictures can never be his: the lab's are named {labName} after the lab's save and his {hisName} after his, and his save has " +
            $"{hisAfter.Count} picture(s) beside it, as before the lab ({hisBefore.Count})");
        Check(CafeAlbum.Problems.Count == 0, $"The album met no problem on the way: {CafeAlbum.Problems.Count} noted (0)" +
                                             (CafeAlbum.Problems.Count > 0 ? ": " + CafeAlbum.Problems[CafeAlbum.Problems.Count - 1] : ""));
    }

    // The day closed quietly (a lab's hand) and tomorrow opened the recap's own way, the night skipped.
    IEnumerator NextMorning(int day)
    {
        if (!clock.DayOver) clock.LabCloseQuietly();
        RecapUI recap = FindAnyObjectByType<RecapUI>();
        bool opened = recap != null ? recap.ContinueAfterNight() : clock.TryNextDay();
        yield return Until(() => clock.Day == day && clock.IsOpen && !clock.DayOver, 20f,
            $"Day {day}'s morning comes ({(opened ? "the recap's own way, the night skipped" : "it refused: " + saves.LastSaveError)})");
    }

    // ================================================================== helpers

    static bool IsDrawn(Renderer r) => r != null && r.enabled && !r.forceRenderingOff && r.gameObject.activeInHierarchy;

    // The ceiling's pieces drawn right now (CafeViewMode.overheadFixtures: beams, pendants, skylight wells, the REPAIRS sign).
    int Hanging()
    {
        if (view == null || view.overheadFixtures == null) return 0;
        int n = 0;
        foreach (Renderer r in view.overheadFixtures) if (IsDrawn(r)) n++;
        return n;
    }

    static int MarkerParts()
    {
        FloorMarker marker = FloorMarker.Instance;
        if (marker == null) return 0;
        int n = 0;
        foreach (Renderer r in marker.GetComponentsInChildren<Renderer>(false)) if (IsDrawn(r)) n++;
        return n;
    }

    // Walls that are fully a ghost for the player now, and walls that are down at all.
    int Ghosts()
    {
        int n = 0;
        foreach (CutawayWall cut in view.CutawayWalls) if (cut != null && cut.Fades && cut.Progress >= .99f) n++;
        return n;
    }

    int Lowered()
    {
        int n = 0;
        foreach (CutawayWall cut in view.CutawayWalls) if (cut != null && cut.Lowered) n++;
        return n;
    }

    // The album's own render, now (nothing kept or written): its pixels, and a copy in the lab's folder.
    Color32[] Rendered(string name)
    {
        Texture2D shot = CafeAlbum.RenderNow(out string why);
        if (shot == null)
        {
            Note($"{name}: the album could not render ({why})");
            return null;
        }
        Color32[] px = shot.GetPixels32();
        File.WriteAllBytes(Path.Combine(folder, name + ".jpg"), shot.EncodeToJPG(90));
        photos++;
        Destroy(shot);
        return px;
    }

    void Copy(string file, string name)
    {
        if (file == null || !File.Exists(file))
        {
            Note($"{name}: there was no file to copy ({file})");
            return;
        }
        File.Copy(file, Path.Combine(folder, name), true);
        photos++;
    }

    static byte[] Read(string file)
    {
        try { return file != null && File.Exists(file) ? File.ReadAllBytes(file) : null; }
        catch (Exception) { return null; }
    }

    static bool SameBytes(byte[] a, byte[] b)
    {
        if (a == null || b == null || a.Length != b.Length || a.Length == 0) return false;
        for (int i = 0; i < a.Length; i++) if (a[i] != b[i]) return false;
        return true;
    }

    // A picture file's pixels, bottom row first (as the album's own render is read).
    static Color32[] Pixels(byte[] png, out int width, out int height)
    {
        width = height = 0;
        if (png == null) return null;
        var decoded = new Texture2D(2, 2, TextureFormat.RGB24, false);
        try
        {
            if (!decoded.LoadImage(png, false)) return null;
            width = decoded.width;
            height = decoded.height;
            return decoded.GetPixels32();
        }
        finally { Destroy(decoded); }
    }

    static float Median(Color32[] px)
    {
        if (px == null || px.Length == 0) return 0f;
        var counts = new int[256];
        foreach (Color32 c in px) counts[(c.r * 299 + c.g * 587 + c.b * 114) / 1000]++;
        int half = px.Length / 2, seen = 0;
        for (int v = 0; v < 256; v++)
        {
            seen += counts[v];
            if (seen > half) return v;
        }
        return 255f;
    }

    // The share of pixels that differ between two of the album's pictures, percent, over the whole picture or inside a box of
    // it (pixels, from the bottom left). -1 when there is nothing to compare.
    static float Share(Color32[] a, Color32[] b, RectInt? inside, int differs)
    {
        const int W = CafeAlbum.Width, H = CafeAlbum.Height;
        if (a == null || b == null || a.Length != W * H || b.Length != W * H) return -1f;
        int x0 = 0, y0 = 0, x1 = W, y1 = H;
        if (inside.HasValue)
        {
            RectInt box = inside.Value;
            x0 = Mathf.Clamp(box.xMin, 0, W);
            x1 = Mathf.Clamp(box.xMax, 0, W);
            y0 = Mathf.Clamp(box.yMin, 0, H);
            y1 = Mathf.Clamp(box.yMax, 0, H);
        }
        int all = (x1 - x0) * (y1 - y0);
        if (all <= 0) return -1f;
        int moved = 0;
        for (int y = y0; y < y1; y++)
            for (int x = x0; x < x1; x++)
            {
                Color32 p = a[y * W + x], q = b[y * W + x];
                if (Mathf.Abs(p.r - q.r) > differs || Mathf.Abs(p.g - q.g) > differs || Mathf.Abs(p.b - q.b) > differs) moved++;
            }
        return 100f * moved / all;
    }

    // Where a box of the world lands in the album's picture (pixels from the bottom left), by the album camera's own place and
    // lens at its last render. Empty when any corner is behind the camera.
    RectInt Box(Bounds world, int pad)
    {
        const int W = CafeAlbum.Width, H = CafeAlbum.Height;
        float tan = Mathf.Tan(.5f * Mathf.Clamp(camLens, 1f, 170f) * Mathf.Deg2Rad), aspect = (float)W / H;
        Quaternion toCamera = Quaternion.Inverse(camRot);
        float xMin = float.PositiveInfinity, yMin = float.PositiveInfinity, xMax = float.NegativeInfinity, yMax = float.NegativeInfinity;
        for (int i = 0; i < 8; i++)
        {
            Vector3 corner = world.center + Vector3.Scale(world.extents, new Vector3((i & 1) == 0 ? -1f : 1f, (i & 2) == 0 ? -1f : 1f, (i & 4) == 0 ? -1f : 1f));
            Vector3 c = toCamera * (corner - camAt);
            if (c.z < .2f) return new RectInt(0, 0, 0, 0);
            float sx = (c.x / (c.z * tan * aspect) * .5f + .5f) * W, sy = (c.y / (c.z * tan) * .5f + .5f) * H;
            xMin = Mathf.Min(xMin, sx);
            xMax = Mathf.Max(xMax, sx);
            yMin = Mathf.Min(yMin, sy);
            yMax = Mathf.Max(yMax, sy);
        }
        int left = Mathf.FloorToInt(xMin) - pad, bottom = Mathf.FloorToInt(yMin) - pad;
        return new RectInt(left, bottom, Mathf.CeilToInt(xMax) + pad - left, Mathf.CeilToInt(yMax) + pad - bottom);
    }

    static Bounds BoundsOf(GameObject thing)
    {
        bool any = false;
        var all = new Bounds(thing.transform.position, Vector3.zero);
        foreach (Renderer r in thing.GetComponentsInChildren<Renderer>(false))
        {
            if (!IsDrawn(r)) continue;
            if (any) all.Encapsulate(r.bounds);
            else all = r.bounds;
            any = true;
        }
        return all;
    }

    // The menu's list of the save's folder, made before Play was pressed (BeforeFile); null when it is not there.
    static Dictionary<string, string> ListedBeforePlay()
    {
        try
        {
            if (!File.Exists(BeforeFile)) return null;
            var all = new Dictionary<string, string>();
            foreach (string line in File.ReadAllLines(BeforeFile))
            {
                int tab = line.IndexOf('\t');
                if (tab > 0) all[line.Substring(0, tab)] = line.Substring(tab + 1);
            }
            return all;
        }
        catch (Exception) { return null; }
    }

    // The save's folder and its backups, each file with its size and the time it was last written (the lab's judge of "untouched").
    // Public for the lab's menu, which lists the folder before Play is pressed.
    public static Dictionary<string, string> Listing()
    {
        var all = new Dictionary<string, string>();
        string root = Application.persistentDataPath;
        foreach (string place in new[] { root, Path.Combine(root, SaveManager.BackupsFolderName) })
        {
            if (!Directory.Exists(place)) continue;
            foreach (string file in Directory.GetFiles(place))
            {
                var info = new FileInfo(file);
                string key = place == root ? info.Name : SaveManager.BackupsFolderName + "/" + info.Name;
                all[key] = info.Length + " bytes, written " + info.LastWriteTimeUtc.Ticks;
            }
        }
        return all;
    }

    // The lab's own: named after the lab's save (the save, its pictures, their copies).
    static bool IsTheLabs(string key) => Path.GetFileName(key).StartsWith(LabStem, StringComparison.Ordinal);

    static string P(Vector3 v) => $"({v.x:0.00}, {v.y:0.00}, {v.z:0.00})";
}
