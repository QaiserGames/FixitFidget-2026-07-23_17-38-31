using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEngine;

// ---------------------------------------------------------------------------
// THE CAFÉ'S STAGE - PLAY CHECK (29 Nov 2026, "the café is the baby"; CafeStage)
//
//   Fixit Fidget > Café > Stage - the stars' pieces (lab, drives itself)
//
// A lab day on the stage's own save (Day 2, ONE star, one loved review short of the second, and no count of arrivals: a save
// from before the stage; your playtest save is not used), the autopilot off, nobody let in. It drives itself:
//
//   1. THE LOOKS. For 0 to 5 stars the stage is told to stand that many stars' things at once (as a loaded save does), and
//      the shop front is photographed four ways: from the roof at home, in first person behind the till, in first person on
//      the pavement looking at the door, and from across the street. 24 photos, named "<stars>-stars-<n>-<from where>".
//      Then once from behind (the back wall cut away) and twice by the night's light (no stars, five stars). At no stars the
//      five empty sockets are read from the roof's frame (each 6 x 6 px or more, apart from what is round it by colour or by light); at one star the
//      star's own pixels are read from the roof's frame: gold, lighter and warmer than the fascia's green, no darker than the
//      floor it is drawn on.
//   2. THE ARRIVAL, BY HAND. Star 2's things arrive on a front that has one star's: photographed before, half way and after,
//      from the roof. In first person on the pavement in front of the door each group arrives as he looks at it (west, east,
//      then up at the rail). From behind the till, turned to the front, nothing counts as seen (the wall's lower panel, the
//      ceiling): nothing arrives until the wait's end (2 s here, 20 s in the game), then it arrives anyway.
//   3. THE ARRIVAL, AS THE GAME PLAYS IT. The day gets its loved reviews and closes: the star is counted, its things wait, the
//      evening's checkpoint holds the count. Tomorrow opens with its opening on (the Short form): nothing arrives, and HQ's
//      star toast does not show, while the opening plays or its title card is up; 0.75 s after the card has gone the things
//      arrive by themselves, the toast with them. (30 Nov 2026: this morning is played with the stage's switch OnFilm lowered,
//      so it stays the arrival from before the film; one check says the morning's own would be the delivery with the switch
//      on and is not with it off. The film itself is the day intro lab's: its section 5b.)
//
// The checks are sentences with their numbers. Report and photos: Logs/CafeStage/stage-<time>/. Its last line is
// "[Café stage] All N checks passed." or "[Café stage] N of M checks FAILED.", then the folder.
// ---------------------------------------------------------------------------
public sealed class CafeStageLab : PlayLab
{
    public const string PendingKey = "FixitFidget.CafeStage.Lab";
    /// <summary>The lab's save: Day 2, one star, one loved review short of the second (the menu writes it; no count of arrivals in it).</summary>
    public const int SaveDay = 2, SaveStars = 1;

    protected override string Title => "The café's stage: the stars' pieces - play check";
    protected override string Tag => "[Café stage]";

#if UNITY_EDITOR
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void StartFromTheEditor()
    {
        if (PlayerPrefs.GetInt(PendingKey, 0) == 0) return;
        PlayerPrefs.DeleteKey(PendingKey);
        PlayerPrefs.Save();
        if (!CafeLab.Active)
        {
            Debug.LogWarning("[Café stage] The check was asked for outside a lab session; it only runs in the lab.");
            return;
        }
        var go = new GameObject("Café stage check (this Play session only)");
        go.AddComponent<CafeStageLab>().folder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Logs", "CafeStage",
            $"stage-{DateTime.Now:yyyy-MM-dd_HHmmss}"));
    }
#endif

    // ---- the lab's own numbers ----
    const float TillBearing = 155f;                                            // first person behind the till: towards the room and a little east (the scene's own first look)
    static readonly Vector3 PavementFeet = new Vector3(0f, 0f, -6.5f);         // "on the pavement, looking at the door": the eye is 1.65 above
    static readonly Vector3 PavementLook = new Vector3(0f, 1.9f, 0f);
    static readonly Vector3 StreetFeet = new Vector3(0f, 0f, -11.5f);          // from across the street, as the Scout's photo of the front
    static readonly Vector3 StreetLook = new Vector3(0f, 1.8f, 0f);
    static readonly Vector3 DoorstepFeet = new Vector3(0f, 0f, -3.5f);         // on the pavement in front of the door, inside the day's fence (z -4.05): where a day lets him stand
    const float LeastWide = 20f, LeastTall = 12f;                              // from the roof, at 1080 rows of pixels
    const float WalkedBelow = 1.9f;                                            // what reaches lower than this could be walked into
    const float NeighbourSouthOf = -2.6f;                                      // the pavement's walkers pass south of this (the neighbour's route is at z -3.7)
    const float SeatReach = .6f;
    const float LabEyesWait = 2f;                                              // the 20 s wait, shortened for one check
    const int StarsOwnPixel = 24;                                              // a pixel is the star's when the star changes it by this much (of 255) in any channel
    const int StarLeastPixels = 40;                                            // the star must cover this many pixels to be judged
    const float SocketLeastPx = 6f, SocketWarmerBy = 40f, SocketLumaApart = 15f;   // an empty socket from the roof: this big at 1080 rows; warmer (red less blue) or lighter or darker than what is round it
    const float StarLighterBy = 30f, StarWarmerBy = 40f;                       // its luma over what is behind it; its red-less-blue over that of what is behind it

    CafeStage stage;
    DayClock clock;
    CafeViewMode view;
    PlayerMovement movement;
    CharacterController capsule;
    CustomerSpawner customers;
    PatronSpawner patrons;
    CafeDaylight daylight;
    bool customersHeld, patronsHeld, aceHeld, nightLit;
    float? hourBefore;
    float moonBefore, lampsBefore = 1f;
    Vector3 homePosition, homeAngle;
    string savePath = "";
    int looks, arrivals;
    bool filmWas, filmLowered;   // the stage's switch OnFilm as this session had it, lowered for the lab's morning
    Color32[] frameBare, frameOneStar;   // the roof view at no stars and at one, as the screen drew them
    int frameW, frameH;

    protected override void Restore()
    {
        CafeStage.EyesWaitMost = CafeStage.EyesWaitGame;
        if (filmLowered) { CafeStage.FilmNow = filmWas; filmLowered = false; }
        DayIntro.ForceOn = false;
        DayIntro.ModeOverride = null;
        if (nightLit && daylight != null) daylight.SetNight(hourBefore, moonBefore, lampsBefore);
        nightLit = false;
        if (movement != null && capsule != null && (aceHeld || !capsule.enabled))
        {
            capsule.enabled = false;
            movement.transform.position = homePosition;
            capsule.enabled = true;
        }
        if (aceHeld) { PlayerMovement.Release(this); aceHeld = false; }
        if (view != null && view.FirstPersonSelected) view.SetFirstPerson(false);
        if (customersHeld && customers != null) customers.enabled = true;
        if (patronsHeld && patrons != null) patrons.enabled = true;
        customersHeld = patronsHeld = false;
    }

    protected override IEnumerator Run()
    {
        yield return Until(() => DayClock.Instance != null && DayClock.Instance.IsOpen && !DayClock.Instance.DayOver && Camera.main != null, 40f, "the lab's day is open");
        if (!lastWait) yield break;
        clock = DayClock.Instance;
        yield return Until(() => HudCorners.Instance != null && HudCorners.Instance.Showing, 20f, "the HUD is up");
        if (!lastWait) yield break;
        stage = CafeStage.Instance;
        movement = FindAnyObjectByType<PlayerMovement>();
        view = movement != null ? movement.GetComponent<CafeViewMode>() : null;
        capsule = movement != null ? movement.GetComponent<CharacterController>() : null;
        Check(stage != null && movement != null && view != null && capsule != null,
            "the stage was made as the café's scene came in, and Ace and his two views are there");
        if (stage == null || movement == null || view == null || capsule == null) yield break;
        homePosition = movement.transform.position;
        homeAngle = view.OverheadHome;
        savePath = Path.Combine(Application.persistentDataPath, CafeLab.SaveFileName);
        // Nobody is let in: a guest left waiting would write a review, and the lab counts the day's reviews itself.
        customers = FindAnyObjectByType<CustomerSpawner>();
        if (customers != null && customers.enabled) { customers.enabled = false; customersHeld = true; }
        patrons = FindAnyObjectByType<PatronSpawner>();
        if (patrons != null && patrons.enabled) { patrons.enabled = false; patronsHeld = true; }
        clock.ClearTheShop();
        Note("the stage as the save opened it: " + stage.Describe());

        // ---------- 0. the save is from before the stage: nothing replays ----------
        DateTime writtenAtStart = File.GetLastWriteTimeUtc(savePath);
        SaveData opened = SaveCheckpointStorage.Read(savePath);
        Check(opened.starsEarned == SaveStars && CounterIn(opened) == 0 && stage.StarsShown == SaveStars && CafeStage.Arrived == SaveStars
              && stage.ArrivalsPlayed == 0 && !stage.Arriving && stage.Waiting == 0 && !StarPrizes.DeliveryBusy,
            $"An old save does not replay: the lab's save holds {opened.starsEarned} star and no count of arrivals (counter {CounterIn(opened)}); it opened with " +
            $"{stage.StarsShown} star's things standing at once, {stage.ArrivalsPlayed} arrivals played, nothing waiting (star {stage.Waiting}), " +
            $"and the count of arrivals began at its stars ({CafeStage.Arrived})");
        EveryPieceIsFound();

        // ---------- 1. the looks: 0 to 5 stars, from the roof ----------
        yield return ToTheRoof();
        for (int n = 0; n <= ReputationRules.MaxStars; n++)
        {
            stage.Apply(n, true);
            looks++;
            yield return Frames(3);
            StandsAsItsStarsSay(n);
            FromTheRoofEachReads(n);
            // The first two frames are kept as pixels: what the one star covers, with it and without it.
            if (n == 0) yield return Kept("0-stars-1-from-the-roof", (px, w, h) => { frameBare = px; frameW = w; frameH = h; });
            else if (n == 1) yield return Kept("1-stars-1-from-the-roof", (px, w, h) => { frameOneStar = px; frameW = w; frameH = h; });
            else yield return Photo($"{n}-stars-1-from-the-roof");
            if (n == 0) TheEmptyRailReads();
            if (n == 1) TheStarReadsAsGold();
        }

        // ---------- 2. the same six looks in first person: behind the till, on the pavement, across the street ----------
        yield return FirstPerson(false, homePosition, Vector3.zero, TillBearing);
        for (int n = 0; n <= ReputationRules.MaxStars; n++)
        {
            stage.Apply(n, true);
            looks++;
            yield return Frames(3);
            yield return Photo($"{n}-stars-2-first-person-behind-the-till");
        }
        yield return FirstPerson(true, PavementFeet, PavementLook, 0f);
        for (int n = 0; n <= ReputationRules.MaxStars; n++)
        {
            stage.Apply(n, true);
            looks++;
            yield return Frames(3);
            yield return Photo($"{n}-stars-3-first-person-on-the-pavement-at-the-door");
        }
        yield return FirstPerson(true, StreetFeet, StreetLook, 0f);
        for (int n = 0; n <= ReputationRules.MaxStars; n++)
        {
            stage.Apply(n, true);
            looks++;
            yield return Frames(3);
            if (n == ReputationRules.MaxStars) FromTheStreetAllInThePicture();
            yield return Photo($"{n}-stars-4-first-person-from-across-the-street");
        }

        // ---------- 3. five stars standing: what the stage made, where it stands, the walls, the night ----------
        yield return ToTheRoof();
        NothingToClickLightOrPush();
        NothingWherePeopleWalk();
        yield return SeenFromBehind();
        yield return ByTheNightsLight();

        // ---------- 4. the arrival, by hand: star 2 on a front that has one star's ----------
        yield return ArrivalFromTheRoof();
        yield return ArrivalInFirstPerson();
        yield return TheEyesRule();
        yield return ToTheRoof();
        Check(File.GetLastWriteTimeUtc(savePath) == writtenAtStart,
            $"The stage wrote nothing to disk by itself: the save's time stamp did not move through {looks} looks and {arrivals} arrivals ({writtenAtStart:HH:mm:ss})");

        // ---------- 5. the arrival, as the game plays it: counted at closing, arriving the next morning ----------
        yield return ClosingAndTheMorningAfter();
    }

    // ------------------------------------------------------------------ the checks

    // What the scene gave for each line of the table (the numbers are the scene's own: R3's reading of it on 29 Nov).
    void EveryPieceIsFound()
    {
        var expected = new (string id, int pieces, string what)[]
        {
            ("rail", 1, "the rail"),
            ("star1.board", 3, "the A-board and its 2 chalk faces"),
            ("star1.planters", 8, "2 planters and 6 bushes"),
            ("star2.table-west", 8, "the table, 2 chair boxes, the vase, the old flower the scene has off, 2 spindle chairs, the flower"),
            ("star2.table-east", 7, "the same set copied, without the old flower"),
            ("star3.sign-east", 1, "the round sign's twin"),
            ("star4.banner-west", 1, "a banner"),
            ("star4.banner-east", 1, "a banner"),
            ("rail.star1", 1, "a brass star"), ("rail.star2", 1, "a brass star"), ("rail.star3", 1, "a brass star"),
            ("rail.star4", 1, "a brass star"), ("rail.star5", 1, "a brass star"),
        };
        var short_ = new List<string>();
        int total = 0;
        foreach (var e in expected)
        {
            int got = stage.PieceCount(e.id);
            total += got;
            if (got != e.pieces) short_.Add($"{e.id}: {got} of {e.pieces} ({e.what})");
        }
        var problems = new List<string>(stage.Problems);
        Check(problems.Count == 0 && short_.Count == 0,
            problems.Count == 0 && short_.Count == 0
                ? $"Every piece is found: {expected.Length} groups, {total} pieces (the A-board and its 2 faces, 2 planters and 6 bushes, the pavement table's 8, its copy's 7, " +
                  "the sign's twin, the rail, 5 brass stars, 2 banners), and both borrowed materials"
                : "Every piece is found: NOT SO. " + string.Join("; ", problems) + (short_.Count > 0 ? " | " + string.Join("; ", short_) : ""));
    }

    void StandsAsItsStarsSay(int stars)
    {
        var standing = new List<string>();
        var wrong = new List<string>();
        foreach (string id in stage.Ids)
        {
            bool stands = stage.Stands(id), should = stage.StarOf(id) <= stars;
            if (stands) standing.Add(id);
            if (stands != should) wrong.Add(id + (stands ? " stands too soon" : " is away"));
        }
        bool front = CafeStage.FrontAsItsStarsSay(out string words);
        Check(wrong.Count == 0 && front && stage.StarsShown == stars,
            $"At {stars} star(s), the rail and the things of stars 1 to {stars} stand and no others ({standing.Count} groups: {string.Join(", ", standing)})" +
            (wrong.Count > 0 ? "; WRONG: " + string.Join("; ", wrong) : "") + (front ? "" : "; the stage says: " + words));
    }

    // From the roof at home: each standing group's box, drawn by the game's own camera, is on the screen, big enough to read
    // and under no piece of the HUD.
    void FromTheRoofEachReads(int stars)
    {
        Camera cam = Camera.main;
        var hud = new List<Rect>();
        HudCorners.TopPieces(hud);
        float k = Screen.height / 1080f;
        int judged = 0;
        var bad = new List<string>();
        string smallest = "";
        float smallestArea = float.MaxValue;
        Rect smallestRect = default;
        foreach (string id in stage.Ids)
        {
            if (!stage.Stands(id) || !stage.BoxOf(id, out Bounds box)) continue;
            judged++;
            if (cam == null || !OnScreen(cam, box, out Rect r)) { bad.Add(id + " is behind the camera"); continue; }
            if (r.xMin < 0f || r.yMin < 0f || r.xMax > Screen.width || r.yMax > Screen.height) bad.Add($"{id} runs off the screen ({Box(r)})");
            if (r.width < LeastWide * k || r.height < LeastTall * k) bad.Add($"{id} is {r.width:0} x {r.height:0} px");
            foreach (Rect piece in hud)
                if (piece.Overlaps(r)) { bad.Add($"{id} is under a HUD piece ({Box(piece)})"); break; }
            if (r.width * r.height < smallestArea) { smallestArea = r.width * r.height; smallest = id; smallestRect = r; }
        }
        Check(judged > 0 && bad.Count == 0,
            $"From the roof at {stars} star(s), each of the {judged} groups standing is on the screen, at least {LeastWide * k:0} x {LeastTall * k:0} px, under none of the " +
            $"{hud.Count} HUD pieces: the smallest is {smallest}, {smallestRect.width:0} x {smallestRect.height:0} px at {Box(smallestRect)}" +
            (bad.Count > 0 ? "; NOT SO: " + string.Join("; ", bad) : ""));
    }

    // By day from the roof, no stars: the rail's five empty places must read as five dots in a row over the door. Each socket's
    // box, as the camera draws it, is at least 6 x 6 px (at 1080 rows), and its middle stands apart from what is round it at its
    // own height and above it (the floor inside the door, seen past the roof's edge), read from the frame.
    void TheEmptyRailReads()
    {
        Camera cam = Camera.main;
        if (frameBare == null || frameW * frameH != frameBare.Length || cam == null || stage.SocketCount == 0)
        {
            Check(false, $"The empty rail reads from the roof: the frame or the rail's sockets could not be read ({stage.SocketCount} sockets)");
            return;
        }
        float k = frameW / (float)Mathf.Max(1, Screen.width), rows = frameH / 1080f;
        var said = new List<string>();
        int good = 0;
        for (int i = 0; i < stage.SocketCount; i++)
        {
            if (!OnScreen(cam, stage.SocketBox(i), out Rect r)) { said.Add($"socket {i + 1} is behind the camera"); continue; }
            int x0 = Mathf.RoundToInt(r.xMin * k), x1 = Mathf.RoundToInt(r.xMax * k), y0 = Mathf.RoundToInt(r.yMin * k), y1 = Mathf.RoundToInt(r.yMax * k);
            int wide = x1 - x0, tall = y1 - y0;
            // Its middle half, and a band three pixels wide round its left, right and top, two pixels off (its stem is below).
            Vector3 own = MeanColour(frameBare, x0 + wide / 4, x1 - wide / 4, y0 + tall / 4, y1 - tall / 4);
            Vector3 round = (MeanColour(frameBare, x0 - 5, x0 - 2, y0, y1) + MeanColour(frameBare, x1 + 2, x1 + 5, y0, y1) + MeanColour(frameBare, x0, x1, y1 + 2, y1 + 5)) / 3f;
            // What the eye judges: a dot stands apart by its colour (gold on the grey floor: red less blue) or by its light.
            float warmer = (own.x - own.z) - (round.x - round.z), apart = Mathf.Abs(Luma(own) - Luma(round));
            bool ok = wide >= SocketLeastPx * rows && tall >= SocketLeastPx * rows && (warmer >= SocketWarmerBy || apart >= SocketLumaApart);
            if (ok) good++;
            said.Add($"{i + 1}: {wide} x {tall} px, warmer by {warmer:0}, luma {Luma(own):0} on {Luma(round):0} (apart by {apart:0}){(ok ? "" : " NOT SO")}");
        }
        Check(good == stage.SocketCount && good == 5,
            $"With no stars the rail reads from the roof as five dots in a row: each socket at least {SocketLeastPx * rows:0} x {SocketLeastPx * rows:0} px and standing apart from what " +
            $"is round it by colour, warmer by {SocketWarmerBy:0} or more (red less blue), or by light, its luma {SocketLumaApart:0} or more away either way " +
            $"({good} of {stage.SocketCount}; {string.Join("; ", said)})");
    }

    // The mean colour of a block of a frame's pixels (red, green, blue, 0 to 255; zero for an empty block). Pixels from the bottom left.
    Vector3 MeanColour(Color32[] frame, int x0, int x1, int y0, int y1)
    {
        x0 = Mathf.Clamp(x0, 0, frameW); x1 = Mathf.Clamp(x1, 0, frameW); y0 = Mathf.Clamp(y0, 0, frameH); y1 = Mathf.Clamp(y1, 0, frameH);
        Vector3 sum = Vector3.zero;
        int count = 0;
        for (int y = y0; y < y1; y++)
            for (int x = x0; x < x1; x++)
            {
                Color32 c = frame[y * frameW + x];
                sum += new Vector3(c.r, c.g, c.b);
                count++;
            }
        return count > 0 ? sum / count : Vector3.zero;
    }

    // By day from the roof, one star standing. The star's own pixels are those that differ between the frame with it and the frame
    // without. They are judged against two things: the fascia's green under it (the sign's own plate, read from the frame), which
    // it must be clearly lighter and warmer than; and what it is drawn on from up here, which is not the fascia but the room's
    // floor just inside the door (the roof is cut away): there it must be clearly warmer and no darker.
    void TheStarReadsAsGold()
    {
        Camera cam = Camera.main;
        GameObject root = GameObject.Find(ShutShop.CafeRoot);
        Transform words = root != null ? root.transform.Find(ShutShop.Words) : null;
        Bounds plate = default;
        bool plateFound = false;
        if (words != null)
            foreach (Transform child in words)
            {
                if (!child.name.StartsWith("CK_Fascia", StringComparison.Ordinal)) continue;
                foreach (Renderer part in child.GetComponentsInChildren<Renderer>(false))
                {
                    if (!plateFound) { plate = part.bounds; plateFound = true; } else plate.Encapsulate(part.bounds);
                }
            }
        if (frameBare == null || frameOneStar == null || frameBare.Length != frameOneStar.Length || frameW * frameH != frameOneStar.Length
            || cam == null || !plateFound || !stage.BoxOf("rail.star1", out Bounds box) || !OnScreen(cam, box, out Rect r) || !OnScreen(cam, plate, out Rect f))
        {
            Check(false, "The star reads as gold from the roof: the two frames, the star's box or the fascia could not be read");
            return;
        }
        float k = frameW / (float)Mathf.Max(1, Screen.width);
        int x0 = Mathf.Clamp(Mathf.FloorToInt(r.xMin * k) - 1, 0, frameW), x1 = Mathf.Clamp(Mathf.CeilToInt(r.xMax * k) + 1, 0, frameW);
        int y0 = Mathf.Clamp(Mathf.FloorToInt(r.yMin * k) - 1, 0, frameH), y1 = Mathf.Clamp(Mathf.CeilToInt(r.yMax * k) + 1, 0, frameH);
        int own = 0;
        Vector3 star = Vector3.zero, under = Vector3.zero, green = Vector3.zero;
        for (int y = y0; y < y1; y++)
            for (int x = x0; x < x1; x++)
            {
                Color32 was = frameBare[y * frameW + x], now = frameOneStar[y * frameW + x];
                int change = Mathf.Max(Mathf.Abs(now.r - was.r), Mathf.Max(Mathf.Abs(now.g - was.g), Mathf.Abs(now.b - was.b)));
                if (change < StarsOwnPixel) continue;
                own++;
                star += new Vector3(now.r, now.g, now.b);
                under += new Vector3(was.r, was.g, was.b);
            }
        if (own > 0) { star /= own; under /= own; }
        // The fascia's plate, two pixels in from its box's edges (its cream letters are part of what the eye sees there).
        int fx0 = Mathf.Clamp(Mathf.CeilToInt(f.xMin * k) + 2, 0, frameW), fx1 = Mathf.Clamp(Mathf.FloorToInt(f.xMax * k) - 2, 0, frameW);
        int fy0 = Mathf.Clamp(Mathf.CeilToInt(f.yMin * k) + 2, 0, frameH), fy1 = Mathf.Clamp(Mathf.FloorToInt(f.yMax * k) - 2, 0, frameH);
        int plateCount = 0;
        for (int y = fy0; y < fy1; y++)
            for (int x = fx0; x < fx1; x++)
            {
                Color32 c = frameOneStar[y * frameW + x];
                green += new Vector3(c.r, c.g, c.b);
                plateCount++;
            }
        if (plateCount > 0) green /= plateCount;
        float overGreen = Luma(star) - Luma(green), warmerThanGreen = (star.x - star.z) - (green.x - green.z);
        float overFloor = Luma(star) - Luma(under), warmerThanFloor = (star.x - star.z) - (under.x - under.z);
        Check(own >= StarLeastPixels && plateCount > 0 && overGreen >= StarLighterBy && warmerThanGreen >= StarWarmerBy && overFloor >= 0f && warmerThanFloor >= StarWarmerBy,
            $"By day from the roof the one star reads as gold: its {own} pixels ({StarLeastPixels} at least) average ({star.x:0}, {star.y:0}, {star.z:0}), luma {Luma(star):0}. " +
            $"The fascia's green under it is ({green.x:0}, {green.y:0}, {green.z:0}), luma {Luma(green):0}: the star is lighter by {overGreen:0} ({StarLighterBy:0} at least) and warmer by " +
            $"{warmerThanGreen:0} (red less blue; {StarWarmerBy:0} at least). What it is drawn on from the roof is the floor inside the door, ({under.x:0}, {under.y:0}, {under.z:0}), luma " +
            $"{Luma(under):0}: there it is lighter by {overFloor:0} (no darker, at least) and warmer by {warmerThanFloor:0} ({StarWarmerBy:0} at least)");
    }

    static float Luma(Vector3 rgb) => .2126f * rgb.x + .7152f * rgb.y + .0722f * rgb.z;

    // In first person from across the street, five stars standing: every group is in front of the camera and in the picture.
    void FromTheStreetAllInThePicture()
    {
        Camera cam = Camera.main;
        int judged = 0;
        var bad = new List<string>();
        foreach (string id in stage.Ids)
        {
            if (!stage.Stands(id) || !stage.BoxOf(id, out Bounds box)) continue;
            judged++;
            if (cam == null || !OnScreen(cam, box, out Rect r)) { bad.Add(id + " is behind the camera"); continue; }
            Vector2 middle = r.center;
            if (middle.x < 0f || middle.y < 0f || middle.x > Screen.width || middle.y > Screen.height) bad.Add($"{id} is out of the picture ({Box(r)})");
        }
        Check(judged > 0 && bad.Count == 0,
            $"In first person from across the street ({StreetFeet.x:0.0}, {WorldScout.EyeHeight:0.00}, {StreetFeet.z:0.0}), each of the {judged} groups standing at five stars is in the picture" +
            (bad.Count > 0 ? "; NOT SO: " + string.Join("; ", bad) : ""));
    }

    // Everything under the stage's own object: no light, no script, no rigid body, nothing that glows, no shadow from a shape,
    // colliders only on the copied table set on the pavement (as its original's), and at most ten drawn pieces a star.
    void NothingToClickLightOrPush()
    {
        Transform root = stage.transform;
        int lights = root.GetComponentsInChildren<Light>(true).Length, bodies = root.GetComponentsInChildren<Rigidbody>(true).Length;
        int scripts = 0;
        foreach (MonoBehaviour script in root.GetComponentsInChildren<MonoBehaviour>(true)) if (script != stage) scripts++;
        Transform eastTable = stage.PieceOf("star2.table-east");
        int colliders = 0, elsewhere = 0, inside = 0, triggers = 0;
        foreach (Collider c in root.GetComponentsInChildren<Collider>(true))
        {
            colliders++;
            if (eastTable == null || !c.transform.IsChildOf(eastTable)) elsewhere++;
            if (c.isTrigger) triggers++;
            Vector3 at = c.bounds.center;
            if (CafeDaylight.CafeInside.Contains(new Vector2(at.x, at.z))) inside++;
        }
        Check(lights == 0 && scripts == 0 && bodies == 0 && elsewhere == 0 && inside == 0 && triggers == 0,
            $"Nothing the stage made can be clicked, lit or pushed: {lights} lights, {scripts} scripts and {bodies} rigid bodies under its own object; {colliders} colliders, " +
            $"all on the copied table set on the pavement as its original's are ({elsewhere} elsewhere, {inside} inside the room, {triggers} that are triggers)");

        var drawn = new int[ReputationRules.MaxStars + 1];
        int shapes = 0, shadows = 0, glowing = 0;
        var copyGlow = new List<string>();
        foreach (string id in stage.Ids)
        {
            if (!stage.MadeByTheStage(id)) continue;
            Transform holder = stage.PieceOf(id);
            if (holder == null) continue;
            bool shape = id.StartsWith("rail", StringComparison.Ordinal) || id.Contains("banner");
            foreach (Renderer r in holder.GetComponentsInChildren<Renderer>(true))
            {
                if (r == null || !r.enabled) continue;
                drawn[Mathf.Clamp(stage.StarOf(id), 0, ReputationRules.MaxStars)]++;
                bool glows = false;
                foreach (Material m in r.sharedMaterials)
                    if (m != null && m.IsKeywordEnabled("_EMISSION") && m.HasProperty("_EmissionColor") && m.GetColor("_EmissionColor").maxColorComponent > .01f) glows = true;
                if (!shape) { if (glows && !copyGlow.Contains(id)) copyGlow.Add(id); continue; }
                shapes++;
                if (glows) glowing++;
                if (r.shadowCastingMode != UnityEngine.Rendering.ShadowCastingMode.Off) shadows++;
            }
        }
        // The seven stars wear one gold of the stage's own; the rail, the poles and the rods keep the scene's brass.
        int starShapes = 0, inTheGold = 0;
        Material starsGold = stage.StarsGold;
        foreach (MeshRenderer r in root.GetComponentsInChildren<MeshRenderer>(true))
        {
            if (r == null || r.name != "Brass star") continue;
            starShapes++;
            if (starsGold != null && r.sharedMaterial == starsGold) inTheGold++;
        }
        bool goldGlows = starsGold != null && (starsGold.IsKeywordEnabled("_EMISSION")
                                               || starsGold.HasProperty("_EmissionColor") && starsGold.GetColor("_EmissionColor").maxColorComponent > .01f);
        Color goldBase = starsGold != null && starsGold.HasProperty("_BaseColor") ? starsGold.GetColor("_BaseColor") : Color.clear;
        Check(starShapes == 7 && inTheGold == 7 && !goldGlows,
            $"All {starShapes} stars (7: the rail's five, the banners' two) wear the stage's one gold ({inTheGold} do): base colour ({goldBase.r:0.00}, {goldBase.g:0.00}, {goldBase.b:0.00}), " +
            $"metallic {(starsGold != null && starsGold.HasProperty("_Metallic") ? starsGold.GetFloat("_Metallic") : -1f):0.00}, smoothness " +
            $"{(starsGold != null && starsGold.HasProperty("_Smoothness") ? starsGold.GetFloat("_Smoothness") : -1f):0.00}, and it does not glow ({(goldGlows ? "IT DOES" : "no emission")})");
        int most = 0;
        foreach (int n in drawn) most = Mathf.Max(most, n);
        Check(shapes > 0 && most <= 10 && glowing == 0 && shadows == 0,
            $"The stage draws {drawn[0]} pieces for the rail and {drawn[1]}, {drawn[2]}, {drawn[3]}, {drawn[4]}, {drawn[5]} more for stars 1 to 5 (at most 10 a star); " +
            $"of its {shapes} plain shapes, {glowing} glow and {shadows} cast a shadow");
        if (copyGlow.Count > 0) Note("a copy wears a material of the scene's that glows (as its original does): " + string.Join(", ", copyGlow));
        var lowest = new List<string>();
        bool high = true;
        int banners = 0;
        foreach (string id in new[] { "star4.banner-west", "star4.banner-east" })
        {
            if (!stage.BoxOf(id, out Bounds box)) continue;
            banners++;
            lowest.Add($"{id} {box.min.y:0.00} m");
            if (box.min.y < 2.3f) high = false;
        }
        Check(banners == 2 && high, $"No banner hangs lower than 2.3 m over the pavement: {string.Join(", ", lowest)} ({banners} of 2 judged)");
    }

    // What the stage MADE (a shown piece stands where his scene has always had it): nothing of it that reaches below 1.9 m is
    // in the door's lane, the aisle, the queue, at a seat or a waiting spot, or where the pavement's walkers pass.
    void NothingWherePeopleWalk()
    {
        var spots = new List<Vector3>();
        foreach (WaitingSpot spot in FindObjectsByType<WaitingSpot>(FindObjectsInactive.Exclude))
            if (spot != null && spot.StandPoint != null) spots.Add(spot.StandPoint.position);
        Rect doorLane = Rect.MinMaxRect(-1.6f, -4f, 1.6f, 2f), aisle = Rect.MinMaxRect(-1.6f, 2f, 1.6f, 12.5f), queue = Rect.MinMaxRect(-2.2f, 12.1f, 2.2f, 13.2f);
        int made = 0, judged = 0;
        var bad = new List<string>();
        var low = new List<string>();
        foreach (string id in stage.Ids)
        {
            if (!stage.MadeByTheStage(id) || !stage.BoxOf(id, out Bounds box)) continue;
            made++;
            if (box.min.y >= WalkedBelow) continue;
            judged++;
            low.Add($"{id} x {box.min.x:0.00} to {box.max.x:0.00}, z {box.min.z:0.00} to {box.max.z:0.00}");
            Rect foot = Rect.MinMaxRect(box.min.x, box.min.z, box.max.x, box.max.z);
            if (foot.Overlaps(doorLane)) bad.Add(id + " is in the door's lane");
            if (foot.Overlaps(aisle)) bad.Add(id + " is in the aisle");
            if (foot.Overlaps(queue)) bad.Add(id + " is in the queue");
            if (box.min.z < NeighbourSouthOf) bad.Add($"{id} reaches south of z {NeighbourSouthOf:0.0}");
            foreach (Vector3 s in spots)
                if (s.x > foot.xMin - SeatReach && s.x < foot.xMax + SeatReach && s.z > foot.yMin - SeatReach && s.z < foot.yMax + SeatReach) { bad.Add($"{id} is at a seat or a waiting spot ({s.x:0.0}, {s.z:0.0})"); break; }
        }
        Check(judged > 0 && bad.Count == 0,
            $"Nothing stands where people walk: of the {made} things the stage made, {judged} reach below {WalkedBelow:0.0} m ({string.Join("; ", low)}); none is in the door's lane, " +
            $"the aisle or the queue, within {SeatReach:0.0} m of any of the {spots.Count} seats and waiting spots, or south of z {NeighbourSouthOf:0.0} where the pavement's walkers pass" +
            (bad.Count > 0 ? "; NOT SO: " + string.Join("; ", bad) : ""));
    }

    // The roof camera turned to look from the north: the back wall goes to its ghost, and nothing of the stage's is among what
    // fades with a wall (it puts nothing on a wall that fades: the front never does).
    IEnumerator SeenFromBehind()
    {
        view.OrbitTo(180f, homeAngle.y, homeAngle.z);
        yield return Await(() => WallsDown() > 0, 6f);
        int down = WallsDown();
        var mine = new HashSet<Renderer>();
        foreach (string id in stage.Ids)
        {
            Transform piece = stage.PieceOf(id);
            if (piece == null) continue;
            foreach (Renderer r in piece.GetComponentsInChildren<Renderer>(true)) mine.Add(r);
        }
        int fading = 0, ofTheStage = 0;
        foreach (CutawayWall wall in view.CutawayWalls)
        {
            if (wall == null || !wall.Lowered) continue;
            foreach (Renderer r in wall.Decor)
            {
                fading++;
                if (r != null && (mine.Contains(r) || r.transform.IsChildOf(stage.transform))) ofTheStage++;
            }
        }
        Check(down > 0 && ofTheStage == 0,
            $"Seen from behind ({down} wall(s) cut away, {fading} things fading with them), no piece of the stage fades with a wall: {ofTheStage} of its {mine.Count} drawn pieces are on one");
        yield return Photo("5-stars-5-from-the-roof-behind");
        view.OrbitTo(homeAngle.x, homeAngle.y, homeAngle.z);
        yield return Await(() => WallsLowered() == 0, 8f);   // every wall whole again before the next photo
    }

    int WallsLowered()
    {
        int n = 0;
        foreach (CutawayWall wall in view.CutawayWalls) if (wall != null && wall.Lowered) n++;
        return n;
    }

    int WallsDown()
    {
        int n = 0;
        foreach (CutawayWall wall in view.CutawayWalls) if (wall != null && wall.Lowered && wall.Progress > .95f) n++;
        return n;
    }

    // The night's light on the day's scene (the hour, the moon and the lamps the night walk uses), from the roof: with five
    // stars' things the frame is no brighter than with none (nothing of the stage's is a light or glows).
    IEnumerator ByTheNightsLight()
    {
        daylight = FindAnyObjectByType<CafeDaylight>();
        if (daylight == null) { Check(false, "The night is no brighter: no CafeDaylight in the scene to light the night by"); yield break; }
        NightWalk walk = NightWalk.Instance;
        float hour = walk != null ? walk.nightHour : 23f, moon = walk != null ? walk.moon : 1f, lamps = walk != null ? walk.cafeInsideLights : .15f;
        hourBefore = daylight.HourOverride;
        moonBefore = daylight.MoonStrength;
        lampsBefore = daylight.InteriorLampScale;
        nightLit = true;
        NightLookMeasure.Stats bare = default, dressed = default;
        stage.Apply(0, true);
        looks++;
        daylight.SetNight(hour, moon, lamps);
        yield return Frames(4);
        yield return Measured("night-light-1-no-stars-from-the-roof", s => bare = s);
        stage.Apply(ReputationRules.MaxStars, true);
        looks++;
        yield return Frames(4);
        yield return Measured("night-light-2-five-stars-from-the-roof", s => dressed = s);
        daylight.SetNight(hourBefore, moonBefore, lampsBefore);
        nightLit = false;
        yield return Frames(3);
        Check(bare.pixels > 0 && dressed.median <= bare.median + 1.5f && dressed.p90 <= bare.p90 + 1.5f,
            $"The night is no brighter: by the night's light ({hour:0.#} h, moon {moon:0.00}, the café's lamps x{lamps:0.00}) the roof view's median luma is {bare.median:0.0} with no stars' " +
            $"things and {dressed.median:0.0} with five stars', its brightest tenth from {bare.p90:0.0} to {dressed.p90:0.0} (of 255, the HUD masked; the brightest pixel {bare.max:0} and {dressed.max:0})");
    }

    // ------------------------------------------------------------------ the arrival, by hand

    static readonly string[] StarTwo = { "star2.table-west", "star2.table-east", "rail.star2" };

    bool StarTwoStands() => stage.Stands(StarTwo[0]) && stage.Stands(StarTwo[1]) && stage.Stands(StarTwo[2]);
    bool StarTwoAway() => !stage.Stands(StarTwo[0]) && !stage.Stands(StarTwo[1]) && !stage.Stands(StarTwo[2]);
    bool StarTwoAtRest() => stage.AtRest(StarTwo[0]) && stage.AtRest(StarTwo[1]) && stage.AtRest(StarTwo[2]);

    IEnumerator ArrivalFromTheRoof()
    {
        yield return ToTheRoof();
        stage.Apply(1, true);
        looks++;
        yield return Frames(3);
        yield return Photo("arrival-1-from-the-roof-before");
        int swish = Sfx.Requested("cloth.lift"), knock = Sfx.Requested("intro.sign");
        float began = Time.realtimeSinceStartup;
        bool begun = stage.Arrive(2);
        arrivals++;
        yield return Await(() => stage.GroupsBegun >= 2 || !stage.Arriving, 5f);
        float photoBegan = Time.realtimeSinceStartup;
        yield return Photo("arrival-2-from-the-roof-half-way");
        float photoTook = Time.realtimeSinceStartup - photoBegan;   // the photo holds one frame: its time is not the arrival's
        yield return Await(() => !stage.Arriving, 8f);
        float took = Time.realtimeSinceStartup - began - photoTook;
        Check(begun && !stage.Arriving && took <= 3f && StarTwoStands() && StarTwoAtRest() && stage.StarsShown == 2
              && Sfx.Requested("cloth.lift") == swish + 2 && Sfx.Requested("intro.sign") == knock + 1,
            $"The arrival plays and ends, from the roof: star 2's three groups came in one after another in {took:0.0} s (3 at most; the half-way photo's {photoTook:0.0} s left out), " +
            $"every piece on and at exactly the scale it had, the soft swish asked for {Sfx.Requested("cloth.lift") - swish} times (2: the two tables) and the sign's knock " +
            $"{Sfx.Requested("intro.sign") - knock} time (1: the brass star, last)");
        yield return Photo("arrival-3-from-the-roof-after");
    }

    // First person, on the pavement in front of the door, where a day lets him stand (inside the day's fence). He cannot see both
    // ends of the pavement at once from there, so each group arrives as he looks at it: the west table, then the east one when he
    // turns, then the brass star when he looks up at the rail.
    IEnumerator ArrivalInFirstPerson()
    {
        stage.Apply(1, true);
        looks++;
        bool boxes = stage.BoxOf(StarTwo[0], out Bounds west) & stage.BoxOf(StarTwo[1], out Bounds east) & stage.BoxOf(StarTwo[2], out Bounds star);
        if (!boxes) { Check(false, "the arrival on the pavement: the places of star 2's three groups are known"); yield break; }
        yield return FirstPerson(true, DoorstepFeet, west.center, 0f);
        yield return Frames(2);
        bool seesWest = stage.EyesOn(StarTwo[0], out string whyWest), seesEast = stage.EyesOn(StarTwo[1], out string whyEast);
        Check(seesWest && !seesEast,
            $"On the pavement in front of the door (his feet at {DoorstepFeet.x:0.0}, {DoorstepFeet.z:0.0}), looking west along it, his eyes are on the west table's place " +
            $"({(seesWest ? "its middle on the screen and a clear line to it" : "NOT SO: " + whyWest)}) and not on the east table's ({(seesEast ? "BUT THEY ARE" : whyEast)})");
        yield return Photo("arrival-4-first-person-on-the-pavement-before");
        float began = Time.realtimeSinceStartup;
        bool begun = stage.Arrive(2);
        arrivals++;
        yield return Await(() => stage.Stands(StarTwo[0]), 4f);
        float westAfter = Time.realtimeSinceStartup - began;
        yield return Photo("arrival-5-first-person-on-the-pavement-the-west-table-arriving");
        float watched = Time.realtimeSinceStartup;
        int frames = 0, early = 0;
        while (Time.realtimeSinceStartup - watched < 1f)
        {
            frames++;
            if (stage.Stands(StarTwo[1]) || stage.Stands(StarTwo[2])) early++;
            yield return null;
        }
        Check(begun && stage.Stands(StarTwo[0]) && westAfter <= 2f && stage.Arriving && frames > 0 && early == 0,
            $"...there the west table arrives in front of his eyes ({westAfter:0.0} s after the star's moment), while the east table and the brass star wait unseen " +
            $"(1 s, {frames} frames, {early} with either standing)");
        LookFrom(DoorstepFeet, east.center);
        float turned = Time.realtimeSinceStartup;
        yield return Await(() => stage.Stands(StarTwo[1]), 4f);
        float eastAfter = Time.realtimeSinceStartup - turned;
        bool eastCame = stage.Stands(StarTwo[1]), starWaited = !stage.Stands(StarTwo[2]);
        yield return Seconds(.6f);   // the east table's pop, in the picture
        LookFrom(DoorstepFeet, star.center);
        float lookedUp = Time.realtimeSinceStartup;
        yield return Await(() => !stage.Arriving, 6f);
        float starAfter = Time.realtimeSinceStartup - lookedUp;
        Check(eastCame && starWaited && !stage.Arriving && StarTwoStands() && StarTwoAtRest(),
            $"...the east table arrives when he turns to it ({eastAfter:0.0} s after), and the brass star, last, when he looks up at the rail ({starAfter:0.0} s after); " +
            "every piece is at exactly its scale");
        yield return Photo("arrival-6-first-person-on-the-pavement-looking-up-at-the-rail");
    }

    // First person behind the till, turned to the shop front. The pavement is behind the front wall's solid lower panel: his eyes
    // are NOT on star 2's tables there, however he turns, so the arrival is not spent where he cannot see it. It waits (2 s here,
    // 20 s in the game: time to step out of the door) and then arrives anyway.
    IEnumerator TheEyesRule()
    {
        stage.Apply(1, true);
        looks++;
        yield return FirstPerson(false, homePosition, Vector3.zero, 180f);   // south: the shop front, through the room
        yield return Frames(2);
        bool seesWest = stage.EyesOn(StarTwo[0], out string whyWest), seesEast = stage.EyesOn(StarTwo[1], out string whyEast), seesStar = stage.EyesOn(StarTwo[2], out string whyStar);
        Check(!seesWest && !seesEast && !seesStar,
            $"From behind the till, turned to the front, none of star 2's things counts as seen: the west table ({(seesWest ? "SEEN" : whyWest)}), the east table " +
            $"({(seesEast ? "SEEN" : whyEast)}), the brass star ({(seesStar ? "SEEN" : whyStar)})");
        yield return Photo("arrival-7-first-person-behind-the-till-before");
        CafeStage.EyesWaitMost = LabEyesWait;
        float asked = Time.realtimeSinceStartup;
        bool begun = stage.Arrive(2);
        arrivals++;
        int frames = 0, early = 0;
        while (Time.realtimeSinceStartup - asked < LabEyesWait - .5f)
        {
            frames++;
            if (stage.GroupsBegun > 0 || !StarTwoAway()) early++;
            yield return null;
        }
        yield return Await(() => !stage.Arriving, LabEyesWait + 8f);
        float after = Time.realtimeSinceStartup - asked;
        CafeStage.EyesWaitMost = CafeStage.EyesWaitGame;
        Check(begun && frames > 0 && early == 0 && !stage.Arriving && StarTwoStands() && after >= LabEyesWait - .1f && after <= LabEyesWait + 4f,
            $"...so from in there nothing arrives while it waits ({LabEyesWait - .5f:0.0} s, {frames} frames, {early} with a piece moving), and at the wait's end it arrives anyway: " +
            $"all standing {after:0.0} s after the star's moment (the wait is {LabEyesWait:0} s in this check, {CafeStage.EyesWaitGame:0} s in the game: time to step out of the door)");
        yield return Photo("arrival-8-first-person-behind-the-till-after-the-wait");
    }

    // First person, Ace where he stands: turned to look at a point.
    void LookFrom(Vector3 feet, Vector3 point)
    {
        Vector3 from = new Vector3(feet.x, feet.y + WorldScout.EyeHeight, feet.z);
        Vector3 d = point - from;
        view.LookTo(Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, -Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg);
    }

    // ------------------------------------------------------------------ the arrival, as the game plays it

    IEnumerator ClosingAndTheMorningAfter()
    {
        stage.Apply(1, true);
        looks++;
        clock.ClearTheShop();
        ReputationLedger rep = SaveManager.Instance != null ? SaveManager.Instance.Reputation : null;
        if (rep == null) { Check(false, "the save's reputation was found"); yield break; }
        int need = ReputationRules.StarThresholds[SaveStars], loved = 0;
        while (rep.ReputationNow < need && loved < 20)
        {
            rep.Record(new ReviewEntry { review = Review.LovedIt, reason = ReviewReason.LovedDrink, name = "Walk-in", thing = "Latte" });
            loved++;
        }
        Check(rep.StarsEarned == SaveStars && rep.ReputationNow >= need && stage.Waiting == 0,
            $"the lab's day: {loved} loved review(s) bring the reputation to {rep.ReputationNow} of {need}; the star is counted only at closing ({rep.StarsEarned} star until then, nothing waiting)");
        int played = stage.ArrivalsPlayed;
        DayIntro.ForceOn = true;
        DayIntro.ModeOverride = DayIntro.Mode.Short;
        SetRemaining(.2f);
        yield return Until(() => clock.DayOver && RecapUI.Showing, 40f, "the day closes and the evening's phone is up");
        if (!lastWait) yield break;
        yield return Frames(3);
        Check(rep.StarsEarned == SaveStars + 1 && stage.Waiting == SaveStars + 1 && StarPrizes.DeliveryBusy && stage.StarsShown == SaveStars && StarTwoAway() && !stage.Arriving,
            $"A star counted at closing waits for the morning: {rep.StarsEarned} stars earned, star {stage.Waiting}'s things waiting (the delivery is busy: {StarPrizes.DeliveryBusy}), " +
            $"{stage.StarsShown} star's things standing, none of star 2's");
        SaveData evening = SaveCheckpointStorage.Read(savePath);
        Check(evening.starsEarned == SaveStars + 1 && CounterIn(evening) == SaveStars + 1,
            $"The count of arrivals rides in the save: the evening's checkpoint holds {evening.starsEarned} stars and the counter \"{CafeStage.CountArrived}\" at {CounterIn(evening)} " +
            $"({SaveStars} arrived, kept plus one), so a game quit at this phone brings star 2's things on the next morning played");
        // 30 Nov 2026 (the morning's film shows the delivery; DayIntro: front.delivery): with a star's things waiting the morning's
        // own would be their delivery on film. Switched off (the stage's OnFilm), it is not, and the arrival is the one from before
        // the film: after the title card, no camera moved. This lab's morning below is that one, and stays so.
        filmWas = CafeStage.FilmNow;
        filmLowered = true;
        int onFilmBefore = stage.ArrivalsOnFilm;
        DayIntro.TieToday filmed = DayIntro.TodaysTie(clock.Day + 1);
        CafeStage.FilmNow = false;
        DayIntro.TieToday unfilmed = DayIntro.TodaysTie(clock.Day + 1);
        Check((!filmWas || filmed.kind == DayIntro.Tie.Delivery && filmed.star == SaveStars + 1) && unfilmed.kind != DayIntro.Tie.Delivery && CafeStage.StarForTheFilm == 0,
            $"With the film switched off the arrival is the one from before the film: with star {SaveStars + 1}'s things waiting, the morning's own is " +
            $"{(filmWas ? $"the delivery with the switch on ({filmed.kind}, star {filmed.star})" : "not asked with the switch on (OnFilm is off in the table)")} and is not with it off " +
            $"({unfilmed.kind}); the morning below is played with it off, and its checks are the ones of 29 Nov");
        yield return Photo("morning-1-the-evening-before-star-2-counted");

        RecapUI recap = FindAnyObjectByType<RecapUI>();
        bool tomorrow = recap != null && recap.ContinueAfterNight();
        Check(tomorrow, $"tomorrow opens (Day {clock.Day}; the lab goes past the night)");
        if (!tomorrow) yield break;
        DateTime morningWrite = File.GetLastWriteTimeUtc(savePath);   // Open Tomorrow's checkpoint: the game's own write
        // Watched frame by frame from Open Tomorrow until HQ's toast is up and the first piece has moved: the opening, then its
        // title card held over the game (nobody presses anything here, so it holds its full 6 s), then the clear morning.
        HudCorners hud = HudCorners.Instance;
        int cardFrames = 0, early = 0, toastEarly = 0;
        bool cardSeen = false;
        float cardFrom = -1f, cardGoneAt = -1f, toastAt = -1f, firstPieceAt = -1f;
        float watchUntil = Time.realtimeSinceStartup + 45f;
        while (Time.realtimeSinceStartup < watchUntil && (toastAt < 0f || firstPieceAt < 0f))
        {
            float t = Time.realtimeSinceStartup;
            bool card = DayIntro.HasTheScreen;
            if (card)
            {
                if (!cardSeen) { cardSeen = true; cardFrom = t; }
                cardFrames++;
                cardGoneAt = -1f;
                if (stage.Arriving || !StarTwoAway()) early++;
                if (hud != null && hud.ToastShowing) toastEarly++;
            }
            else if (cardSeen && cardGoneAt < 0f) cardGoneAt = t;
            if (toastAt < 0f && cardSeen && !card && hud != null && hud.ToastShowing) toastAt = t;
            if (firstPieceAt < 0f && stage.Arriving && stage.GroupsBegun > 0) firstPieceAt = t;
            yield return null;
        }
        Check(cardSeen && cardFrames > 0 && cardGoneAt >= 0f && early == 0 && toastEarly == 0,
            $"...while the morning's opening and then its title card have the screen ({cardFrames} frames, {(cardGoneAt >= 0f ? cardGoneAt - cardFrom : -1f):0.0} s; the Short form, " +
            $"the card held its full time), none of star 2's things is there ({early} frames with one) and HQ's star toast is not up ({toastEarly} frames with it)");
        Check(firstPieceAt >= 0f && cardGoneAt >= 0f && firstPieceAt - cardGoneAt >= CafeStage.ArriveAfter - .05f,
            $"The title had gone before the first piece moved: the first of star 2's things came in {(firstPieceAt >= 0f && cardGoneAt >= 0f ? firstPieceAt - cardGoneAt : -1f):0.00} s " +
            $"after the card went ({CafeStage.ArriveAfter:0.00} s of clear morning at least), by itself");
        Check(toastAt >= 0f && firstPieceAt >= 0f && Mathf.Abs(toastAt - firstPieceAt) <= 1f,
            $"HQ's toast and the things come together: the toast was up {(toastAt >= 0f && cardGoneAt >= 0f ? toastAt - cardGoneAt : -1f):0.00} s after the card went, the first piece moved " +
            $"{(firstPieceAt >= 0f && cardGoneAt >= 0f ? firstPieceAt - cardGoneAt : -1f):0.00} s after it: {(toastAt >= 0f && firstPieceAt >= 0f ? Mathf.Abs(toastAt - firstPieceAt) : -1f):0.00} s apart (1 at most)");
        yield return Await(() => stage.GroupsBegun >= 2 || !stage.Arriving, 5f);
        yield return Photo("morning-2-the-morning-after-arriving-from-the-roof");
        yield return Until(() => !stage.Arriving && stage.StarsShown == SaveStars + 1, 10f, "...and the arrival ends");
        yield return Frames(3);
        Check(stage.ArrivalsPlayed == played + 1 && StarTwoStands() && StarTwoAtRest()
              && CafeStage.Arrived == SaveStars + 1 && stage.Waiting == 0 && !StarPrizes.DeliveryBusy && stage.ArrivalsOnFilm == onFilmBefore,
            $"...wordless, under the HUD's own toast, done in {stage.LastArrivalSeconds:0.0} s; star 2's things stand at their scale, the count of arrivals is {CafeStage.Arrived}, " +
            $"nothing waits, the delivery is no longer busy, and none of it was on the morning's film ({stage.ArrivalsOnFilm - onFilmBefore} arrivals on film; the switch was off)");
        Check(File.GetLastWriteTimeUtc(savePath) == morningWrite,
            $"...and the arrival wrote nothing to disk: the save is as Open Tomorrow's checkpoint left it ({morningWrite:HH:mm:ss}); the new count is written by the next checkpoint");
        yield return Photo("morning-3-the-morning-after-star-2-stands");
        Note("the stage at the end: " + stage.Describe());
    }

    // ------------------------------------------------------------------ the lab's hands

    IEnumerator ToTheRoof()
    {
        PlaceAce(false, homePosition);
        if (view.FirstPersonSelected)
        {
            view.SetFirstPerson(false);
            yield return Seconds(1f);   // the blend back to the roof
        }
        view.OrbitTo(homeAngle.x, homeAngle.y, homeAngle.z);
        yield return Seconds(.5f);
    }

    // First person: at home (behind the till) turned to a bearing, or with Ace's feet set somewhere outside, looking at a point.
    IEnumerator FirstPerson(bool outside, Vector3 feet, Vector3 look, float bearing)
    {
        PlaceAce(outside, feet);
        if (!view.FirstPersonSelected)
        {
            if (!view.SetFirstPerson(true)) Note("first person could not be entered here");
            yield return Seconds(1.2f);   // the blend into first person
        }
        float yaw = bearing, pitch = 0f;
        if (outside)
        {
            Vector3 eye = new Vector3(feet.x, feet.y + WorldScout.EyeHeight, feet.z);
            Vector3 d = look - eye;
            yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
            pitch = -Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg;
        }
        view.LookTo(yaw, pitch);
        yield return Seconds(.6f);
        view.LookTo(yaw, pitch);
        yield return null;
    }

    // Ace moved by hand, never walked. Outside by day the street has no floor for him (its collision is the night's), so he is
    // held and his capsule is off while he stands there; at home he is as he was.
    void PlaceAce(bool outside, Vector3 feet)
    {
        if (outside)
        {
            if (!aceHeld) { PlayerMovement.Hold(this); aceHeld = true; }
            capsule.enabled = false;
            float lift = capsule.height * .5f - capsule.center.y + capsule.skinWidth + .02f;
            movement.transform.position = new Vector3(feet.x, feet.y + lift, feet.z);
            return;
        }
        if (aceHeld || !capsule.enabled)
        {
            capsule.enabled = false;
            movement.transform.position = homePosition;
            capsule.enabled = true;
        }
        if (aceHeld) { PlayerMovement.Release(this); aceHeld = false; }
    }

    // A photo whose pixels are handed back as the screen drew them (from the bottom left, as the screen's own points are).
    IEnumerator Kept(string name, Action<Color32[], int, int> got)
    {
        yield return new WaitForEndOfFrame();
        Texture2D shot = ScreenCapture.CaptureScreenshotAsTexture();
        int w = shot.width, h = shot.height;
        Color32[] px = shot.GetPixels32();
        File.WriteAllBytes(Path.Combine(folder, name + ".jpg"), shot.EncodeToJPG(88));
        Destroy(shot);
        photos++;
        got(px, w, h);
    }

    // A photo whose pixels are measured (the night's numbers, the HUD's boxes masked).
    IEnumerator Measured(string name, Action<NightLookMeasure.Stats> got)
    {
        yield return new WaitForEndOfFrame();
        Texture2D shot = ScreenCapture.CaptureScreenshotAsTexture();
        int w = shot.width, h = shot.height;
        Color32[] px = shot.GetPixels32();
        File.WriteAllBytes(Path.Combine(folder, name + ".jpg"), shot.EncodeToJPG(88));
        Destroy(shot);
        photos++;
        got(NightLookMeasure.Measure(px, w, h, NightLookMeasure.HudMask(w, h), null));
    }

    // The lab moves the day on: what is left of it (the clock's own countdown), as the HUD lab does.
    void SetRemaining(float seconds)
    {
        PropertyInfo left = typeof(DayClock).GetProperty("TimeRemaining", BindingFlags.Instance | BindingFlags.Public);
        left?.GetSetMethod(true)?.Invoke(clock, new object[] { Mathf.Max(0f, seconds) });
        Note($"the clock moved on: {seconds:0.0} s of the day left");
    }

    // The save's counter of arrivals as a file holds it (0: the file never said).
    static int CounterIn(SaveData data)
    {
        if (data == null || data.quests == null || data.quests.counterNames == null || data.quests.counterValues == null) return 0;
        for (int i = 0; i < data.quests.counterNames.Length && i < data.quests.counterValues.Length; i++)
            if (data.quests.counterNames[i] == CafeStage.CountArrived) return data.quests.counterValues[i];
        return 0;
    }

    // A box in the world as the camera draws it: the screen rectangle round its eight corners (false: some of it is behind the camera).
    static bool OnScreen(Camera cam, Bounds box, out Rect rect)
    {
        rect = default;
        Vector3 c = box.center, e = box.extents;
        float xMin = float.MaxValue, xMax = float.MinValue, yMin = float.MaxValue, yMax = float.MinValue;
        for (int i = 0; i < 8; i++)
        {
            Vector3 corner = c + new Vector3((i & 1) == 0 ? -e.x : e.x, (i & 2) == 0 ? -e.y : e.y, (i & 4) == 0 ? -e.z : e.z);
            Vector3 s = cam.WorldToScreenPoint(corner);
            if (s.z <= 0f) return false;
            xMin = Mathf.Min(xMin, s.x); xMax = Mathf.Max(xMax, s.x);
            yMin = Mathf.Min(yMin, s.y); yMax = Mathf.Max(yMax, s.y);
        }
        rect = Rect.MinMaxRect(xMin, yMin, xMax, yMax);
        return true;
    }

    static string Box(Rect r) => $"{r.xMin:0}-{r.xMax:0} x {r.yMin:0}-{r.yMax:0}";
}
