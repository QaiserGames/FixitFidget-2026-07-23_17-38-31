using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering.Universal;

// ---------------------------------------------------------------------------
// THE CAFÉ'S ALBUM: THEN AND NOW (29 Nov 2026, "the café is the baby")
//
// His words that night: "like the cafe itself should be the baby, and seeing it grow and become a franchise should be sooo
// aparent." A parent keeps the first photo. So the game takes ONE PICTURE OF THE CAFÉ A MORNING and keeps two of them: the first
// morning's of this game, and the newest. The evening's phone shows them side by side (the phone's card is RecapPhone's; it
// reads First, Latest, their days and Changed below, and nothing else).
//
// WHEN. In the café's chapter only (never on the cart), once a day, when the morning has been quiet for QuietSeconds: the day
// open, no opening shot playing, the title and both phones away, no night walk, nothing of a star still arriving
// (StarPrizes.DeliveryBusy) and the view the player's own (no close-up, no talk, no pause). A day that has its picture is not
// taken again.
//
// FROM WHERE. The roof's home view, whatever the player is looking at: a camera of the album's own, switched off, placed and
// rendered once by CafeViewMode.RenderFromTheRoofAtHome (the roof camera's home turn, tilt, distance and lens, read from the
// scene as the game holds them; the ceiling's beams, pendants and skylights kept out of that one render, a faded wall drawn whole,
// Ace's body drawn), the way CaughtPicture renders the "Caught." card (the main camera's layers, background and post-processing).
// 960 x 540. It draws the world only: no screen HUD can be in it, and the one HUD mark that stands in the world (Day 1's floor
// marker) is kept out of that render too.
//
// WHERE THEY ARE KEPT. Beside the save, named after it: <save name without .json>.album-day<NNN>.png in the save's own folder
// (SaveManager.SaveFilePath). A lab's save has its own name (CafeLab.SaveFileName), a build's too ("-build"), so a lab's or a
// build's pictures can never be his. Two files at most: when a newer picture is written, the one it replaces goes, unless it is
// the first. Nothing is written while the title is up or when the save itself would not be written (SaveManager.WritesBlocked).
//
// WHOSE THEY ARE. The save has no name of its own to stamp a picture with, so three plain rules decide, none of which destroys
// a picture of his:
//   * New Game over a save (SaveManager.StartNewGameKeepingACopy) puts the pictures away with the save: each copied into
//     backups/ beside the save's own copy by the house's naming (<file>.<stamp>.bak), proved byte for byte, then taken away.
//   * With no save at all, pictures found on disk are another game's (a save taken away by hand): never shown, and put away the
//     same way the first time the album may write.
//   * A picture of a later day than the save has reached is another game's too: the same.
// In a lab session a stray picture is the lab's own litter, beside the lab's own save, and is simply removed.
//
// A LAB SESSION STARTS WITH AN EMPTY ALBUM. Every lab shares one save name (CafeLab.SaveFileName), so a picture left by one
// lab's morning would stand as "First" in the next lab's evening phone, and a lab's photos would depend on which lab ran before
// it. So when a Play session begins as a lab session on the lab's own save, the pictures beside that save are removed before
// anything reads them (BeginSession: once a Play session, at its start; never at a reload inside it, so a lab's own mornings,
// its New Game and a chapter's reload keep what the session itself took). His own save's pictures are never touched by this:
// it acts only on the file name CafeLab.SaveFileName, in a lab session.
//
// WHAT IT COSTS. One extra drawing of the scene at a quarter of a 1080p screen's pixels, once a day, then a PNG of about a
// megabyte encoded and written. By itself the album spreads that over three frames (the render and the read-back; the encode;
// the write) so no frame carries all of it; TakeNow does all three at once for a lab, and LastCost says what each part took.
// Two textures of 1.5 MB at most are kept, and let go when they are replaced or dropped. A failed write is a note in Problems
// (and one plain log line), never a warning and never an exception into the game: the picture then lives until the session ends.
// ---------------------------------------------------------------------------
[DisallowMultipleComponent]
public sealed class CafeAlbum : MonoBehaviour
{
    /// <summary>The picture's size, pixels (16:9, half a 1080p screen each way).</summary>
    public const int Width = 960, Height = 540;
    /// <summary>How long the morning must have been quiet before its picture is taken, seconds of real time.</summary>
    public const float QuietSeconds = 2f;
    /// <summary>A picture's file is the save's name without ".json", then this, the day in three digits, and FileEnd.</summary>
    public const string FileMark = ".album-day", FileEnd = ".png";
    /// <summary>The album's camera, by name (it lives for one call; the lab knows it by this).</summary>
    public const string CameraName = "The café album's camera";

    public static CafeAlbum Instance { get; private set; }

    // ------------------------------------------------------------------ for the phone

    /// <summary>The first morning's picture of this game, or null when there is none yet. Loaded from disk once and kept.</summary>
    public static Texture2D First
    {
        get
        {
            Know();
            if (firstDay <= 0) return null;
            if (first == null && !firstTried) { firstTried = true; first = Load(firstDay); }
            return first;
        }
    }

    /// <summary>The day the first picture was taken on (0 when none).</summary>
    public static int FirstDay => First != null ? firstDay : 0;

    /// <summary>The newest morning's picture, or null. The same object as First while only one exists.</summary>
    public static Texture2D Latest
    {
        get
        {
            Know();
            if (latestDay <= 0) return null;
            if (latestDay == firstDay) return First;
            if (latest == null && !latestTried) { latestTried = true; latest = Load(latestDay); }
            return latest;
        }
    }

    /// <summary>The day the newest picture was taken on (0 when none).</summary>
    public static int LatestDay => Latest != null ? latestDay : 0;

    /// <summary>Raised after a picture was taken or the pictures were dropped.</summary>
    public static event Action Changed;

    /// <summary>
    /// For a lab: take today's picture now, whatever the wait (the quiet morning is not asked for: not the open day, the opening
    /// shot, the phones, the night or a star's delivery). Returns false and why when it cannot: no game playing, the title up, a
    /// save that may not be written, a new game on its way, not the café's chapter, no roof camera, or a day that has its picture.
    /// The render, the encode and the write happen in this one call (LastCost says what each took).
    /// </summary>
    public static bool TakeNow(out string why)
    {
        if (taking) { why = "a picture is being taken this very moment"; return false; }
        if (!MayTake(out SaveManager saves, out CafeViewMode roof, out int day, out why)) return false;
        string savePath = saves.SaveFilePath;
        if (strays.Count > 0) PutStraysAway(savePath);
        var watch = System.Diagnostics.Stopwatch.StartNew();
        Texture2D picture = Render(roof, out why);
        if (picture == null)
        {
            Problem($"Day {day}'s picture was not taken: {why}");
            return false;
        }
        float rendered = (float)watch.Elapsed.TotalMilliseconds;
        byte[] png = Encode(picture, out string writeWhy);
        float encoded = (float)watch.Elapsed.TotalMilliseconds;
        bool written = png != null && Write(FileOf(savePath, day), png, out writeWhy);
        float wrote = (float)watch.Elapsed.TotalMilliseconds;
        LastCost = new Vector3(rendered, encoded - rendered, wrote - encoded);
        Keep(savePath, day, picture, written, png != null ? png.Length : 0, writeWhy);
        if (Instance != null) Instance.settledDay = day;   // today is done with, whatever becomes of the file
        why = written ? "" : $"Day {day}'s picture was taken but not kept on disk ({writeWhy}); it lasts until the session ends";
        return written;
    }

    // ------------------------------------------------------------------ for the labs (to read, and a lab's hands)

    /// <summary>Pictures taken this Play session (the morning's own and TakeNow's).</summary>
    public static int Takes { get; private set; }
    /// <summary>The day of the last picture taken this session (0: none).</summary>
    public static int LastTakenDay { get; private set; }
    /// <summary>What the last picture cost, milliseconds: x the render and the read-back, y the encode, z the write.</summary>
    public static Vector3 LastCost { get; private set; }
    /// <summary>The last picture's file size, bytes (0: not encoded).</summary>
    public static int LastFileBytes { get; private set; }
    /// <summary>How many ceiling pieces were hanging and were kept out of the last render (CafeViewMode.RenderFromTheRoofAtHome).</summary>
    public static int LastCeilingPiecesKeptOut { get; private set; }
    /// <summary>What went wrong, in plain words, oldest first (at most 20 kept). Empty: all well.</summary>
    public static IReadOnlyList<string> Problems => problems;
    /// <summary>The copies the last New Game kept of the old café's pictures (backups/&lt;file&gt;.&lt;stamp&gt;.bak), full paths.</summary>
    public static IReadOnlyList<string> PutAwayCopies => putAwayCopies;
    /// <summary>How many pictures stood beside the lab's save and were removed as this lab session began (0 outside a lab
    /// session, or when none stood there).</summary>
    public static int LabPicturesRemovedAtStart { get; private set; }
    /// <summary>A lab only (ignored outside a lab session): while true the morning's own picture waits, so a lab can set its
    /// stage first. TakeNow is not held.</summary>
    public static bool LabWait;

    /// <summary>Where day <paramref name="day"/>'s picture of this session's save is, or would be (null with no save manager).</summary>
    public static string PathOf(int day)
    {
        SaveManager saves = SaveManager.Instance;
        return saves != null ? FileOf(saves.SaveFilePath, day) : null;
    }

    /// <summary>Where day <paramref name="day"/>'s picture of the save at <paramref name="savePath"/> is, or would be.</summary>
    public static string FileOf(string savePath, int day) =>
        Path.Combine(Path.GetDirectoryName(savePath) ?? "", Path.GetFileNameWithoutExtension(savePath) + FileMark
                     + Mathf.Max(0, day).ToString("000", CultureInfo.InvariantCulture) + FileEnd);

    /// <summary>The days whose pictures stand beside the save at <paramref name="savePath"/>, lowest first (read from the
    /// folder now; never throws).</summary>
    public static List<int> DaysBeside(string savePath)
    {
        var days = new List<int>();
        try
        {
            string folder = Path.GetDirectoryName(savePath) ?? "";
            if (!Directory.Exists(folder)) return days;
            string start = Path.GetFileNameWithoutExtension(savePath) + FileMark;
            foreach (string file in Directory.GetFiles(folder, start + "*" + FileEnd))
            {
                string name = Path.GetFileName(file);
                if (!name.StartsWith(start, StringComparison.Ordinal) || !name.EndsWith(FileEnd, StringComparison.Ordinal)) continue;
                string digits = name.Substring(start.Length, name.Length - start.Length - FileEnd.Length);
                if (int.TryParse(digits, NumberStyles.None, CultureInfo.InvariantCulture, out int day) && day > 0 && !days.Contains(day))
                    days.Add(day);
            }
            days.Sort();
        }
        catch (Exception e) { Problem("The save's folder could not be listed for pictures: " + e.Message); }
        return days;
    }

    /// <summary>
    /// For a lab's pixels: the café from the roof's home view, rendered now exactly as the album renders it, and nothing else:
    /// not kept, not written, no day marked. The caller owns the texture (960 x 540, readable) and must destroy it. Null and why
    /// when it can't be rendered.
    /// </summary>
    public static Texture2D RenderNow(out string why)
    {
        CafeViewMode roof = Instance != null ? Instance.View : FindAnyObjectByType<CafeViewMode>();
        if (!Application.isPlaying || roof == null) { why = "there is no roof view to render from"; return null; }
        return Render(roof, out why);
    }

    /// <summary>
    /// The lab menus' hand, safe in Edit mode: removes the pictures that stand beside THE LAB'S save (CafeLab.SaveFileName) and
    /// nothing else, so a lab starts with an empty album. It cannot be pointed at another save. Returns how many it removed.
    /// </summary>
    public static int RemoveLabPictures()
    {
        string labSave = Path.Combine(Application.persistentDataPath, CafeLab.SaveFileName);
        int removed = 0;
        foreach (int day in DaysBeside(labSave))
        {
            try
            {
                File.Delete(FileOf(labSave, day));
                removed++;
            }
            catch (Exception e) { Problem($"The lab's picture of Day {day} could not be removed: {e.Message}"); }
        }
        SaveManager saves = Application.isPlaying ? SaveManager.Instance : null;
        if (saves != null && SamePath(saves.SaveFilePath, labSave) && (firstDay > 0 || latestDay > 0))
        {
            Forget();
            Raise();
        }
        return removed;
    }

    /// <summary>The album in a line, for a lab's notes.</summary>
    public static string Describe()
    {
        Know();
        return $"first Day {firstDay}, newest Day {latestDay}, {Takes} taken this session, {strays.Count} not this game's, {problems.Count} problem(s)"
               + (problems.Count > 0 ? ": " + problems[problems.Count - 1] : "");
    }

    // ------------------------------------------------------------------ New Game

    /// <summary>
    /// New Game over a save (SaveManager.StartNewGameKeepingACopy calls this once the save itself is kept and taken away): every
    /// picture beside <paramref name="savePath"/> is copied into backups/ by the house's naming, proved byte for byte
    /// (SaveManager.KeepACopy), then taken away; nothing of the old café is shown again, and no picture is taken until the scene
    /// has reloaded into the new game. Never throws: what could not be done is in Problems.
    /// </summary>
    public static void PutAwayWith(string savePath)
    {
        putAwayCopies.Clear();
        try
        {
            foreach (int day in DaysBeside(savePath)) KeepThenRemove(FileOf(savePath, day), putAwayCopies);
        }
        catch (Exception e) { Problem("The old café's pictures could not all be put away: " + e.Message); }
        bool had = firstDay > 0 || latestDay > 0;
        Forget();
        newGameAsked = true;
        tookThisGame = false;
        if (had) Raise();
    }

    // ------------------------------------------------------------------ what the album knows

    static Texture2D first, latest;
    static int firstDay, latestDay;
    static bool firstTried, latestTried;
    // The folder was read for this save manager (Know): the days above are the disk's. Read again after every scene load.
    static bool known;
    static SaveManager knownSaves;
    static string knownFor = "";
    // Days whose pictures stand beside the save and are not this game's (see the header): never shown, put away when it may write.
    static readonly List<int> strays = new List<int>();
    // The album itself took a picture since this game began (so with no save on disk yet, a new game's first morning, the
    // picture on disk is this game's).
    static bool tookThisGame;
    // New Game was asked: nothing is shown or taken until the scene has reloaded (Make).
    static bool newGameAsked;
    // A picture is on its way over three frames (the morning's own).
    static bool taking;
    // This Play session has begun for the album (BeginSession ran): a lab session's old pictures are gone.
    static bool sessionBegun;
    static readonly List<string> problems = new List<string>();
    static readonly List<string> putAwayCopies = new List<string>();
    static readonly List<Renderer> marksOff = new List<Renderer>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        Instance = null;
        // (Not destroyed here: with the scripts reloaded they are gone already, and a Play session's own objects are let go as it ends.)
        first = latest = null;
        Forget();
        knownFor = "";
        tookThisGame = newGameAsked = taking = sessionBegun = false;
        LabWait = false;
        Takes = LastTakenDay = LastFileBytes = LastCeilingPiecesKeptOut = LabPicturesRemovedAtStart = 0;
        LastCost = Vector3.zero;
        problems.Clear();
        putAwayCopies.Clear();
        marksOff.Clear();
        Changed = null;
    }

    // Made as the scene comes in, and again after a reload (TitleScreen runs these hooks again: each finds its own first). A
    // reload is how a new game and a new chapter begin, so the folder is read again and a New Game's hold is over.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Make()
    {
        if (Instance != null || !Application.isPlaying) return;
        SaveManager atStart = SaveManager.Instance;
        if (!sessionBegun && atStart != null) BeginSession(atStart);
        known = false;
        knownSaves = null;
        newGameAsked = false;
        taking = false;
        if (FindAnyObjectByType<DayClock>() == null) return;   // a scene with no day has no morning to keep
        var go = new GameObject("Café album (while playing)");
        go.hideFlags = PlaySessionLeftovers.RuntimeFlags;
        go.AddComponent<CafeAlbum>();
    }

    // Once a Play session, before anything reads the folder (Make as the first scene comes in, or Know if someone asks sooner;
    // CafeLab.Active is set before any scene object wakes): a lab session on the lab's own save starts with an empty album.
    // Only ever the file name CafeLab.SaveFileName, only in a lab session: his own save's pictures are never touched by this.
    static void BeginSession(SaveManager saves)
    {
        sessionBegun = true;
        LabPicturesRemovedAtStart = 0;
        if (!CafeLab.Active) return;
        string path = saves.SaveFilePath;
        if (!string.Equals(Path.GetFileName(path), CafeLab.SaveFileName, StringComparison.Ordinal)) return;
        foreach (int day in DaysBeside(path))
        {
            try
            {
                File.Delete(FileOf(path, day));
                LabPicturesRemovedAtStart++;
            }
            catch (Exception e) { Problem($"A lab session should start with an empty album, but Day {day}'s old picture could not be removed: {e.Message}"); }
        }
        if (LabPicturesRemovedAtStart > 0)
            Debug.Log($"[Café album] A lab session starts with an empty album: {LabPicturesRemovedAtStart} picture(s) an earlier lab left beside {CafeLab.SaveFileName} removed.");
    }

    // Reads the save's folder once (per scene load and per save): which days have a picture, and whose they are.
    static bool Know()
    {
        SaveManager saves = Application.isPlaying ? SaveManager.Instance : null;
        if (saves == null)
        {
            if (known || firstDay > 0 || latestDay > 0) Forget();
            return false;
        }
        if (!sessionBegun) BeginSession(saves);
        if (known && ReferenceEquals(saves, knownSaves)) return true;
        string path = saves.SaveFilePath;
        bool sameSave = SamePath(path, knownFor);
        int wasFirst = firstDay, wasLatest = latestDay;
        // The furthest day this game has reached: the checkpoint's, or the clock's if it is ahead. A picture of a later day is
        // another game's. (The larger of the two: a picture is never called a stray because a clock had not been set yet.)
        int reached = Mathf.Max(saves.Loaded != null ? saves.Loaded.day : 0, DayClock.Instance != null ? DayClock.Instance.Day : 0);
        bool noneAreThisGames = newGameAsked || !saves.HasSave && !tookThisGame;
        strays.Clear();
        int lowest = 0, highest = 0;
        foreach (int day in DaysBeside(path))
        {
            if (noneAreThisGames || day > reached) { strays.Add(day); continue; }
            if (lowest == 0) lowest = day;
            highest = day;
        }
        // A picture taken this session whose write failed lives in memory only: the disk does not unseat it.
        bool memoryOnly = sameSave && tookThisGame && wasLatest > highest && (wasLatest == wasFirst ? first != null : latest != null);
        if (memoryOnly)
        {
            if (lowest == 0 || wasFirst < lowest) lowest = wasFirst;
            highest = wasLatest;
        }
        if (!sameSave || lowest != wasFirst) { Let(ref first); firstTried = false; }
        if (!sameSave || highest != wasLatest || highest == lowest) { Let(ref latest); latestTried = false; }
        firstDay = lowest;
        latestDay = highest;
        knownFor = path;
        knownSaves = saves;
        known = true;
        return true;
    }

    static void Forget()
    {
        Let(ref first);
        Let(ref latest);
        firstDay = latestDay = 0;
        firstTried = latestTried = false;
        known = false;
        knownSaves = null;
        strays.Clear();
    }

    static void Let(ref Texture2D texture)
    {
        if (texture != null) Destroy(texture);
        texture = null;
    }

    static bool SamePath(string a, string b) => string.Equals(a ?? "", b ?? "", StringComparison.Ordinal);

    static Texture2D Load(int day)
    {
        string file = PathOf(day);
        Texture2D texture = null;
        try
        {
            if (file == null || !File.Exists(file))
            {
                Problem($"Day {day}'s picture is not on disk any more ({file})");
                return null;
            }
            texture = new Texture2D(2, 2, TextureFormat.RGB24, false) { name = PictureName(day), wrapMode = TextureWrapMode.Clamp };
            if (texture.LoadImage(File.ReadAllBytes(file), true)) return texture;
            Problem($"Day {day}'s picture could not be read as a picture ({file})");
        }
        catch (Exception e) { Problem($"Day {day}'s picture could not be loaded: {e.Message}"); }
        if (texture != null) Destroy(texture);
        return null;
    }

    static string PictureName(int day) => $"The café on Day {day} (the album)";

    static void Problem(string what)
    {
        if (problems.Count >= 20) problems.RemoveAt(0);
        problems.Add(what);
        Debug.Log("[Café album] " + what);   // a plain line, never a warning (a warning fails every lab)
    }

    static void Raise()
    {
        try { Changed?.Invoke(); }
        catch (Exception e) { Problem("A listener of Changed failed: " + e.Message); }
    }

    // ------------------------------------------------------------------ the morning's own picture

    CafeViewMode view;
    float quietSince = -1f;
    int settledDay = -1;
    Texture2D pending;

    CafeViewMode View
    {
        get
        {
            if (view == null) view = FindAnyObjectByType<CafeViewMode>();
            return view;
        }
    }

    void Awake() => Instance = this;

    void OnDestroy()
    {
        // The scene is going (a reload, the end of Play): a picture half way is dropped, nothing of it kept.
        if (pending != null) Destroy(pending);
        pending = null;
        if (Instance == this)
        {
            Instance = null;
            taking = false;
        }
    }

    void Update()
    {
        if (taking) return;
        SaveManager saves = SaveManager.Instance;
        // The save's own guards (SaveManager.Commit): nothing reaches the disk while the title is up, or when the save may not be
        // written. And nothing after New Game was asked, until the new game's scene is in.
        if (saves == null || TitleScreen.Up || saves.WritesBlocked || newGameAsked)
        {
            quietSince = -1f;
            return;
        }
        Know();
        if (strays.Count > 0) PutStraysAway(saves.SaveFilePath);
        DayClock clock = DayClock.Instance;
        if (clock == null)
        {
            quietSince = -1f;
            return;
        }
        int day = clock.Day;
        if (day == settledDay) return;   // today is done with: nothing more is asked until tomorrow
        if (latestDay >= day)
        {
            settledDay = day;            // today has its picture
            return;
        }
        if (!Quiet(clock))
        {
            quietSince = -1f;
            return;
        }
        if (quietSince < 0f)
        {
            quietSince = Time.unscaledTime;
            return;
        }
        if (Time.unscaledTime - quietSince < QuietSeconds) return;
        quietSince = -1f;
        if (!MayTake(out SaveManager sure, out CafeViewMode roof, out int today, out string why))
        {
            // Nothing a quiet morning should meet (no roof camera, no main camera): said once, and left for tomorrow.
            settledDay = day;
            Problem($"Day {day}'s picture was not taken: {why}");
            return;
        }
        StartCoroutine(TakeOverThreeFrames(sure.SaveFilePath, roof, today));
    }

    // The morning is quiet: the café's chapter, the day open, nothing playing or up that owns the screen, nothing arriving.
    bool Quiet(DayClock clock)
    {
        if (!Spine.InCafe || !clock.IsOpen || clock.DayOver) return false;
        if (DayIntro.Playing || RecapUI.Showing || PausePhone.Paused || StarPrizes.DeliveryBusy) return false;
        if (NightWalk.Instance != null && NightWalk.Instance.Active) return false;
        if (CafeLab.Active && LabWait) return false;
        CafeViewMode own = View;
        return own != null && own.CanChangeView;   // the player's own view: no close-up, no talk, no pause, no opening shot, no title
    }

    // One frame the render and the read-back, the next the encode, the next the write: no frame carries all three.
    IEnumerator TakeOverThreeFrames(string savePath, CafeViewMode roof, int day)
    {
        taking = true;
        var watch = System.Diagnostics.Stopwatch.StartNew();
        pending = Render(roof, out string renderWhy);
        float rendered = (float)watch.Elapsed.TotalMilliseconds;
        if (pending == null)
        {
            settledDay = day;
            taking = false;
            Problem($"Day {day}'s picture was not taken: {renderWhy}");
            yield break;
        }
        yield return null;
        watch.Restart();
        byte[] png = Encode(pending, out string writeWhy);
        float encoded = (float)watch.Elapsed.TotalMilliseconds;
        yield return null;
        Texture2D picture = pending;
        pending = null;
        SaveManager saves = SaveManager.Instance;
        // Two frames have passed: a New Game asked meanwhile (or another save) drops the picture, and the save's guards are
        // asked again before the write.
        if (newGameAsked || saves == null || !SamePath(saves.SaveFilePath, savePath))
        {
            Destroy(picture);
            taking = false;
            yield break;
        }
        watch.Restart();
        bool written = false;
        if (png != null)
        {
            if (TitleScreen.Up) writeWhy = "the start screen came up";
            else if (saves.WritesBlocked) writeWhy = "the save may not be written this session";
            else written = Write(FileOf(savePath, day), png, out writeWhy);
        }
        LastCost = new Vector3(rendered, encoded, (float)watch.Elapsed.TotalMilliseconds);
        taking = false;
        settledDay = day;   // today is done with, whatever becomes of the file
        Keep(savePath, day, picture, written, png != null ? png.Length : 0, writeWhy);
    }

    // What must hold for any picture, the lab's too. The quiet morning is Quiet's; this is what never bends.
    static bool MayTake(out SaveManager saves, out CafeViewMode roof, out int day, out string why)
    {
        saves = Application.isPlaying ? SaveManager.Instance : null;
        roof = null;
        day = 0;
        why = "";
        if (saves == null) { why = "no game is playing (no save manager)"; return false; }
        if (TitleScreen.Up) { why = "nothing is written while the start screen is up"; return false; }
        if (saves.WritesBlocked) { why = "the save may not be written this session, so no picture is"; return false; }
        if (newGameAsked) { why = "a new game is on its way"; return false; }
        if (!Spine.InCafe) { why = "the album is the café's, and this chapter is not the café"; return false; }
        DayClock clock = DayClock.Instance;
        if (clock == null) { why = "the scene has no day"; return false; }
        day = clock.Day;
        Know();
        if (latestDay == day || firstDay == day) { why = $"Day {day} has its picture"; return false; }
        if (latestDay > day) { why = $"a later day (Day {latestDay}) already has its picture"; return false; }
        CafeViewMode found = Instance != null ? Instance.View : FindAnyObjectByType<CafeViewMode>();
        if (found == null || found.isometricCamera == null) { why = "the scene has no roof camera"; return false; }
        if (Camera.main == null) { why = "there is no main camera to copy"; return false; }
        roof = found;
        return true;
    }

    // ------------------------------------------------------------------ the three parts

    // The café from the roof's home view, as the game draws the world: the main camera's layers, background and
    // post-processing on a camera of the album's own (CaughtPicture's way), placed and rendered by the view itself.
    static Texture2D Render(CafeViewMode roof, out string why)
    {
        why = "";
        Camera main = Camera.main;
        if (main == null) { why = "there is no main camera to copy"; return null; }
        if (roof == null) { why = "the scene has no roof camera"; return null; }
        RenderTexture before = RenderTexture.active;
        var target = new RenderTexture(Width, Height, 24, RenderTextureFormat.ARGB32) { name = "The café album's render", antiAliasing = 4 };
        var go = new GameObject(CameraName);
        go.hideFlags = PlaySessionLeftovers.RuntimeFlags;
        Texture2D picture = null;
        Camera cam = null;
        try
        {
            cam = go.AddComponent<Camera>();
            cam.enabled = false;   // rendered once, by hand
            cam.cullingMask = main.cullingMask;
            cam.clearFlags = main.clearFlags;
            cam.backgroundColor = main.backgroundColor;
            cam.nearClipPlane = .3f;
            cam.farClipPlane = Mathf.Max(200f, main.farClipPlane);
            cam.targetTexture = target;
            UniversalAdditionalCameraData data = cam.GetUniversalAdditionalCameraData();
            UniversalAdditionalCameraData mainData = main.GetUniversalAdditionalCameraData();
            if (data != null)
            {
                data.renderPostProcessing = mainData == null || mainData.renderPostProcessing;
                if (mainData != null) data.volumeLayerMask = mainData.volumeLayerMask;
                data.antialiasing = AntialiasingMode.FastApproximateAntialiasing;
            }
            HideWorldMarks();
            int keptOut = roof.RenderFromTheRoofAtHome(cam);
            if (keptOut < 0)
            {
                why = "the roof's home view could not be rendered (no roof camera)";
                return null;
            }
            LastCeilingPiecesKeptOut = keptOut;
            RenderTexture.active = target;
            picture = new Texture2D(Width, Height, TextureFormat.RGB24, false) { name = "The café this morning (the album)", wrapMode = TextureWrapMode.Clamp };
            picture.ReadPixels(new Rect(0, 0, Width, Height), 0, 0);
            picture.Apply(false, false);
            Texture2D done = picture;
            picture = null;
            return done;
        }
        catch (Exception e)
        {
            why = "the render failed: " + e.Message;
            return null;
        }
        finally
        {
            RenderTexture.active = before;
            if (cam != null) cam.targetTexture = null;
            ShowWorldMarks();
            if (picture != null) Destroy(picture);
            Destroy(go);
            target.Release();
            Destroy(target);
        }
    }

    // The HUD's one mark that stands in the world, Day 1's floor marker (a gold column where Ace should stand), is not the
    // café's: it is kept out of the one render and put back as it was.
    static void HideWorldMarks()
    {
        marksOff.Clear();
        FloorMarker marker = FloorMarker.Instance;
        if (marker == null) return;
        foreach (Renderer part in marker.GetComponentsInChildren<Renderer>(false))
        {
            if (part == null || part.forceRenderingOff) continue;
            part.forceRenderingOff = true;
            marksOff.Add(part);
        }
    }

    static void ShowWorldMarks()
    {
        foreach (Renderer part in marksOff)
            if (part != null) part.forceRenderingOff = false;
        marksOff.Clear();
    }

    static byte[] Encode(Texture2D picture, out string why)
    {
        why = "";
        try
        {
            byte[] png = picture.EncodeToPNG();
            if (png != null && png.Length > 0) return png;
            why = "the picture could not be encoded";
        }
        catch (Exception e) { why = "the picture could not be encoded: " + e.Message; }
        return null;
    }

    // Written under another name first and then given its own, so a picture on disk is always a whole one.
    static bool Write(string file, byte[] png, out string why)
    {
        why = "";
        string part = file + ".part";
        try
        {
            File.WriteAllBytes(part, png);
            if (File.Exists(file)) File.Delete(file);
            File.Move(part, file);
            return true;
        }
        catch (Exception e)
        {
            why = e.Message;
            try
            {
                if (File.Exists(part)) File.Delete(part);
            }
            catch (Exception) { }
            return false;
        }
    }

    // The picture is the album's now: the first if there was none, else the newest (the one it replaces is let go, and its file
    // goes unless it is the first's).
    static void Keep(string savePath, int day, Texture2D picture, bool written, int bytes, string writeWhy)
    {
        picture.name = PictureName(day);
        tookThisGame = true;
        strays.Remove(day);
        if (firstDay <= 0)
        {
            Let(ref first);
            Let(ref latest);
            first = picture;
            firstDay = latestDay = day;
            firstTried = true;
            latestTried = false;
        }
        else
        {
            Let(ref latest);
            latest = picture;
            latestDay = day;
            latestTried = true;
        }
        knownFor = savePath;
        knownSaves = SaveManager.Instance;
        known = knownSaves != null;
        Takes++;
        LastTakenDay = day;
        LastFileBytes = bytes;
        if (written)
        {
            Tidy(savePath, day);
            Debug.Log($"[Café album] Day {day}'s picture is kept: {FileOf(savePath, day)} ({bytes / 1024} KB; the render {LastCost.x:0} ms, " +
                      $"the encode {LastCost.y:0} ms, the write {LastCost.z:0} ms; first Day {firstDay}, newest Day {latestDay}).");
        }
        else Problem($"Day {day}'s picture was taken but not kept on disk ({writeWhy}); it lasts until the session ends");
        Raise();
    }

    // Two files at most: the first's and the newest's. Any other of this game's (the one just replaced) goes.
    static void Tidy(string savePath, int newest)
    {
        foreach (int day in DaysBeside(savePath))
        {
            if (day == firstDay || day >= newest) continue;
            try { File.Delete(FileOf(savePath, day)); }
            catch (Exception e) { Problem($"Day {day}'s picture (replaced by Day {newest}'s) could not be removed: {e.Message}"); }
        }
    }

    // Pictures on disk that are not this game's (the header's rules): put away as New Game puts them away. In a lab session
    // they are the lab's own litter, beside the lab's own save, and are simply removed.
    static void PutStraysAway(string savePath)
    {
        bool labs = CafeLab.Active && string.Equals(Path.GetFileName(savePath), CafeLab.SaveFileName, StringComparison.Ordinal);
        int count = strays.Count;
        foreach (int day in strays)
        {
            string file = FileOf(savePath, day);
            if (!labs)
            {
                KeepThenRemove(file, null);
                continue;
            }
            try
            {
                if (File.Exists(file)) File.Delete(file);
            }
            catch (Exception e) { Problem($"A lab's stray picture could not be removed ({file}): {e.Message}"); }
        }
        strays.Clear();   // once a scene: what could not be moved is in Problems, and is still never shown
        Debug.Log($"[Café album] {count} picture(s) beside the save were not this game's: " +
                  (labs ? "removed (a lab's own)." : $"put away in {SaveManager.BackupsFolderName}/ as New Game puts them away."));
    }

    static void KeepThenRemove(string file, List<string> copies)
    {
        try
        {
            if (!File.Exists(file)) return;
            string kept = SaveManager.KeepACopy(file, out string problem);
            if (kept == null)
            {
                Problem(problem);
                return;
            }
            File.Delete(file);
            copies?.Add(kept);
        }
        catch (Exception e) { Problem($"A picture could not be put away ({file}): {e.Message}"); }
    }
}
