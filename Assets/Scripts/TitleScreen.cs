using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

// ---------------------------------------------------------------------------
// THE START SCREEN (26 Oct 2026; review24 spec S, the research's Seeds 1 and 6. The pan: 7 Nov 2026, Round 5, his D7 A)
//
// His ask (24 Oct): a start screen. He turned down three drawn ones ("i hate all the starting scenes… remember this follows
// ace life as he franchises. it's not just set on grace or san francisco, or a random boombox or whatever. it needs to fit the
// cozy but chaotic theme. let's see how over cooked does it") and called drawn mockups "AI art slop". So it is built from the
// game's own café scene, and he judges it by playing it ("ill trust your judgement and will assess how it looks once finished").
// Overcooked's lesson: the menu is calm and the chaos is one beat away.
//
// THE PAN DOWN TO THE LIVE CAFÉ (7 Nov 2026, Round 5; his D7 A of 1 Nov). What he said on 1 Nov, at the cold open's frozen
// rush: "it's paused. Everything around in the background is paused. Right now, Ace is not even looking at the customers"
// (N002); "this beginning part should move around of the city of where you're currently playing at... it should show a pan of
// the city and the town before we start the game" (N007, from his other testers); at New Game's rewind card, "I don't
// understand this 'before it got like this'" (N008); and on 6 Nov, "I'm not a fan of how the intro is" (M02). The research's own
// case against a live title was "the title could feel like 'the game, paused'". It did. So the title is Seed 1's pull-back by
// tier played forward, for every start, with a save or without one:
//   * BLACK FIRST, as before (playtest 1 Nov, N001 "It just took forever to load"): the screen holds black while the café is
//     laid and Ace is turned to the room (FaceTheRoom: the head of the queue), until the frames come steadily (UntilSteady);
//   * THE PAN: it opens high over the district at the hour the save keeps (the café's light is the clock's: a save is a
//     morning's checkpoint, so it is that morning; with no save, Day 1's opening morning), drifts down along the front street,
//     turning, to the café, and settles on the live overhead: the player's own overhead view (its bearing, tilt and lens, a
//     little wider, the café right of the menu's column). PanSeconds of it, counted in frame shares (a stalled frame can't
//     spend it). It is the café as it is: walk-in patrons come and sit, the street's walkers and cars go by, the clock holds,
//     no customer comes to the counter, no money moves, nothing saves. Nothing ever freezes. How high it opens follows the
//     franchise (StartFraming: the district, or the city's edge at the franchise offer: "the franchise follows Ace");
//   * THEN THE LOGO, slammed in like an order ticket, and the menu a beat after; the view keeps a slow sway over the café
//     (a few degrees either way, never round the back) so it reads as live, not paused;
//   * ANY PRESS DURING THE PAN SKIPS IT (his N009 of the day intro: "I like the fact that you can skip this"): the view eases to
//     where the pan would have settled in 0.4 s and the logo and menu come. The controls strip says "✕ Skip" meanwhile;
//   * NO REWIND CARD: New Game is a short cut to black (CutSeconds), then the real new game: "Monday · Day 1" (the morning's
//     title) over the half-finished café. With no save, the title already shows that café (the new game's own layout), so
//     what the menu stood over is what Day 1 opens on. Continue dives to the café's door, as it did.
// Quit stays on the title (its last slab); Settings opens the phone's Settings alone, without the day's tiles or its Leaving
// card (RecapPhone.SettingsOnly: "Quit only on the title and on the pause phone's last row").
//
// LEAVING: Continue and New Game leave by reloading the scene (Reload), so nothing from the title's sandbox (the patrons it let
// sit, the pinned money, the held clock, the borrowed camera) can leak into the day. The game never reloaded its scene before
// this, and Unity runs the [RuntimeInitializeOnLoadMethod(AfterSceneLoad)] hooks once a Play session, not once a scene: the
// scene-made helpers (Juice's watcher, NightCycle's home, a lab's director) would be missing after a reload. So Reload runs
// every such hook again once the new scene is in (the moment Unity first ran them). They are all written to be safe to run
// again (each finds its own first; the labs' hooks read a request key they have already deleted).
//
// THE RULE, in one place (ShouldShow): never twice in a Play session; never in a lab session (CafeLab.Active: every lab and
// PlayLab menu starts one), except this screen's own lab, which asks by LabKey; not after "Fresh game 1" (the real game, by
// SkipOnceKey: that menu presses Play to play Day 1, not to see a title); and in the editor's own Play only while
// "Fixit Fidget › Start screen › Show it in the editor's Play" is on (EditorPrefs, on by default). A build always shows it.
//
// TIME SCALE: 1 throughout (the title sets it as it begins; nothing freezes now); Leave puts it back to 1 before the reload
// (and DayClock.StartDay sets 1 in the new scene's Awake anyway). The UI runs on unscaled time.
//
// THE FIRST START (playtest 1 Nov 2026, N001 "It just took forever to load", N002 "Everything around in the background is
// paused… Ace is not even looking at the customers"). On his first Play after pulling, the editor spent seconds in the first
// frames (scripts reloaded, assets imported, shaders built). The fade and the 3 s rush counted those seconds as raw real time,
// so both were spent while the picture was stuck. Now:
//   * the screen stays black (TitleMenuUI.HoldBlack) until the café is laid and the frames come steadily (UntilSteady:
//     SteadyFrames frames in a row under MaxFrameShare, and in the editor no shader still building; at most SteadyWaitMax of
//     real frames, so a slow machine still gets its title), and only then fades in;
//   * every timed beat of the title (the fade, the pan, the music's rise) counts at most MaxFrameShare of any one frame
//     (FrameShare), so a stalled frame can't eat the pan: it plays its PanSeconds in real frames (the dive and the cut to
//     black, after a press, keep their own timing: the first frames' stalls are long past then);
//   * Ace turns to the room (FaceTheRoom: the head of the queue) while the screen is still black.
// Fixit Fidget › Start screen › Lab forces a 5 s frame, before the picture and in the middle of the pan, and checks all three.
//
// THE TITLE'S OWN SOUND (playtest 6 Nov 2026, M01; his answer a8: "a CC0 placeholder now, mine later"; Round 3, Builder H). His
// words, as the game opened: "for the intro, we don't need there to be the sound of the customers walking in... the title
// card... has to have its own separate audio. It has to have music in the background and it has to do its own thing. Rather
// than in live game sounds, like customers walking in, we don't need to hear the little sounds and beeps on the menu screen."
// So while the title is up:
//   * ITS MUSIC: `music` (set on the scene's TitleScreen by Start screen 2: MusicPath, a loop synthesized for us as a
//     placeholder, ours, his to replace with his own; the .txt beside it says so) on its own flat source, routed to the Music
//     bus, at MusicLevel times Settings' music volume (GameSettings.Music, read every frame, so the slider in Settings over
//     the title moves it live). It comes up as the picture comes up from black (MusicFadeInSeconds, counted in frame shares
//     like the picture's own fade, so a stalled first frame can't jump it), plays under the pan, and goes down as the title
//     leaves, in step with Continue's dive and New Game's cut to black, silent on the black before the reload: the day begins in
//     the café's own sound. Without the scene's clip the editor plays the file at MusicPath (a build would be silent: the lab
//     checks the scene's).
//   * NOTHING OF THE CAFÉ'S: every other AudioSource is muted while the title is up (Hush, each frame at LateHider's 1600,
//     after every script has started its sounds that frame, so the audio never plays a frame of one): the room and the
//     street, the door bell as patrons come and go, the steps, the machine, and the menu's own ticks and beeps (the café's
//     cup and ticket sounds were standing in for them). Every leave reloads the scene, so the café's sources go muted with it
//     and the new scene's play as always; a leave that kept the scene would call GiveTheCafeItsSound(true).
// Fixit Fidget › Start screen › Lab checks the music plays under the pan and is heard, the café is silent through the ears, the
// fade out on the black, Settings' music volume, and the café's sound back in the day.
//
// The UI (TitleMenuUI) is built in code, never saved; this component is put in the scene by Fixit Fidget › Start screen ›
// Start screen 1. The lab: Fixit Fidget › Start screen › Lab - The start screen (drives itself) (StartScreenLab).
// ---------------------------------------------------------------------------
[DefaultExecutionOrder(-150)]   // its Start before GameBootstrap's (-100): the face is chosen before the café's layout is applied
[DisallowMultipleComponent]
public sealed class TitleScreen : MonoBehaviour
{
    /// <summary>Which start it is: a save exists (Continue is offered), or the first start (no save yet). Both play the pan.</summary>
    public enum Mode { None, Diorama, FirstStart }

    /// <summary>The start screen's own lab asks for it in its lab session (read once as the session starts).</summary>
    public const string LabKey = "FixitFidget.StartScreen.Lab";
    /// <summary>The next Play goes straight into the day (Fresh game 1 sets it; read once).</summary>
    public const string SkipOnceKey = "FixitFidget.StartScreen.SkipOnce";
    /// <summary>EditorPrefs: show it in the editor's own Play (default on).</summary>
    public const string EditorToggleKey = "FixitFidget.StartScreen.ShowInEditor";
    /// <summary>Over the player's cameras and the day intro's (50).</summary>
    public const int CameraPriority = 60;

    /// <summary>The pan from over the district down to the café, seconds of frame shares (the picture's fade-in is its first part).</summary>
    public const float PanSeconds = 7.5f;
    /// <summary>A skipped pan eases from where it was to its settle in this long.</summary>
    public const float SkipSeconds = .4f;
    /// <summary>The picture's fade up from black, as the pan begins.</summary>
    public const float ShowFadeSeconds = .8f;
    /// <summary>After the settle, the logo; the menu this long after it (the slam's own length).</summary>
    public const float MenuAfterLogo = .34f;
    /// <summary>The sway over the café once settled: this many degrees either side, one swing every SwayPeriod seconds.</summary>
    public const float SwayDegrees = 6f, SwayPeriod = 40f;
    /// <summary>The settle is the player's overhead this much wider, so the café and its street stand clear of the menu.</summary>
    public const float SettleWiden = 1.15f;
    /// <summary>The pan opens this many degrees round from the overhead's bearing (it turns to it on the way down).</summary>
    public const float StartTurn = -50f;
    public const float DiveSeconds = 1.2f;
    public const float FadeSeconds = .4f;
    /// <summary>New Game: the short cut to black (no rewind card: his N008), then Day 1.</summary>
    public const float CutSeconds = .35f;

    /// <summary>A timed beat of the title counts at most this much of any one frame (seconds; see the header).</summary>
    public const float MaxFrameShare = .1f;
    /// <summary>This frame's share of the title's timed beats: real time, never more than MaxFrameShare.</summary>
    public static float FrameShare => Mathf.Min(Time.unscaledDeltaTime, MaxFrameShare);
    /// <summary>Black until this many frames in a row came under MaxFrameShare (with no shader building, in the editor)...</summary>
    public const int SteadyFrames = 3;
    /// <summary>...or until this much of the waiting frames' shares has passed (a slow machine is never left on black).</summary>
    public const float SteadyWaitMax = 6f;

    // ------------------------------------------------------------------ the title's own sound (playtest 6 Nov 2026, M01; see the header)

    /// <summary>The title's music in the project: a synthesized placeholder loop, his to replace (the .txt beside it says so).</summary>
    public const string MusicPath = "Assets/Audio/Music/TitlePlaceholder.wav";
    /// <summary>The music's own level, before Settings' music volume (GameSettings.Music) scales it.</summary>
    public const float MusicLevel = .6f;
    /// <summary>Seconds the music takes to come up as the picture comes up from black.</summary>
    public const float MusicFadeInSeconds = 2f;

    [SerializeField, Tooltip("The title's own music (Fixit Fidget › Start screen › Start screen 2 sets it to " + MusicPath + "). " +
                             "Empty: the editor plays that file; a build is silent.")]
    AudioClip music;

    AudioSource musicSource;
    float musicFade, musicTarget, musicFadeSeconds = 1f;
    readonly HashSet<AudioSource> hushed = new HashSet<AudioSource>();

    /// <summary>The title's music source (labs).</summary>
    public AudioSource MusicSource => musicSource;
    /// <summary>The music's fade now, 0 silent to 1 full (its volume is MusicLevel × this² × Settings' music volume; labs).</summary>
    public float MusicFade => musicFade;
    /// <summary>The clip came from the scene's TitleScreen (Start screen 2), not the editor's fallback to MusicPath (labs).</summary>
    public bool MusicFromScene { get; private set; }
    /// <summary>The café's sources the title has muted while it is up (labs).</summary>
    public int CafeSourcesHushed => hushed.Count;

    // ------------------------------------------------------------------ the franchise follows Ace: where the pan opens, one row per tier

    /// <summary>How high and wide a framing sits, one row per franchise tier.</summary>
    public struct Framing
    {
        public string what;
        public float pitch, distance, fov;
        public Framing(string what, float pitch, float distance, float fov) { this.what = what; this.pitch = pitch; this.distance = distance; this.fov = fov; }
    }

    /// <summary>
    /// The four steps (tune here). 0: the first days, the café and its street; 1: the block; 2: the district; 3: the franchise
    /// offer, the widest. Since 7 Nov 2026 the pan opens at the district's row, or the widest at the franchise offer (StartFraming),
    /// and comes down to the café: Seed 1's pull-back played forward. A MAP OF CITIES, LATER: when branches exist, a fifth row goes
    /// here; past the district the scene ends, so that row will want a map of cities rather than this camera pulled further back.
    /// </summary>
    // 26 Oct 2026 (Start screen polish): the distances stop short of the built world's edge: the detailed blocks end at about
    // ±40 m, the ring of towers at ±60-70 m and the hill at z 41-82, so the widest row (half-width about 60 m at 112 m) keeps the
    // towers at the frame's edge and never shows the bare ground beyond them.
    public static readonly Framing[] Framings =
    {
        new Framing("the café and its street", 47f, 40f, 38f),
        new Framing("the block", 53f, 62f, 38f),
        new Framing("the district", 59f, 88f, 36f),
        new Framing("the franchise offer", 63f, 112f, 34f),
    };

    /// <summary>The café sits right of the frame's middle by this share of the frame's half-width (Pose), clear of the menu's
    /// column at the bottom left and under the logo's line (26 Oct 2026, Start screen polish).</summary>
    public const float SideShiftShare = .14f;

    /// <summary>The tier's row from the café's stars, as the Franchise app reads them (ReputationLedger.StarsEarned; the names
    /// are ReputationRules.StarNames): up to 2 stars ("Known on the street") the café; 3 ("Neighbourhood favourite") the block;
    /// 4 ("Talk of the district") the district; 5 (the franchise offer) the widest.</summary>
    public static int TierFor(int stars) => stars >= ReputationRules.MaxStars ? 3 : stars == 4 ? 2 : stars == 3 ? 1 : 0;

    public static int StarsNow => SaveManager.Instance != null && SaveManager.Instance.Reputation != null
        ? Mathf.Clamp(SaveManager.Instance.Reputation.StarsEarned, 0, ReputationRules.MaxStars) : 0;

    /// <summary>The tier's row for this save (the Franchise's sense of how far Ace has come).</summary>
    public static Framing FramingFor(int stars) => Framings[Mathf.Clamp(TierFor(stars), 0, Framings.Length - 1)];

    /// <summary>Where the pan opens: high over the district, or the widest row at the franchise offer.</summary>
    public static Framing StartFraming(int stars) => Framings[Mathf.Clamp(Mathf.Max(2, TierFor(stars)), 0, Framings.Length - 1)];

    /// <summary>Continue's sub-line: "Day 3 · Known on the street" (the tier's name as the Franchise app writes it).</summary>
    public static string ContinueLine()
    {
        int day = SaveManager.Instance != null && SaveManager.Instance.Loaded != null ? Mathf.Max(1, SaveManager.Instance.Loaded.day) : 1;
        // 10 Nov 2026 (the spine): a save still on the cart says its morning ("Tuesday · The cart"); it has no stars yet.
        if (Spine.OnCart) return Weekdays.Label(day);
        return $"Day {day} · {ReputationRules.NameOf(StarsNow)}";
    }

    // ------------------------------------------------------------------ the rule, and the session's state

    public static TitleScreen Instance { get; private set; }
    static bool upNow, passed, labAsked, skipOnce;
    static Mode current = Mode.None;

    /// <summary>The title is on the screen: nothing saves, Ace and the clock are held.</summary>
    public static bool Up => upNow;
    /// <summary>Which start it is (None when it isn't up).</summary>
    public static Mode Current => upNow ? current : Mode.None;
    /// <summary>The title was left (or never wanted) this Play session.</summary>
    public static bool Passed => passed;
    /// <summary>Scene reloads made by the title this session (labs).</summary>
    public static int Reloads { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        Instance = null;
        upNow = passed = labAsked = skipOnce = false;
        current = Mode.None;
        Reloads = 0;
        hooks = null;
#if UNITY_EDITOR
        labAsked = TakeKey(LabKey);
        skipOnce = TakeKey(SkipOnceKey);
#endif
    }

#if UNITY_EDITOR
    static bool TakeKey(string key)
    {
        if (PlayerPrefs.GetInt(key, 0) != 1) return false;
        PlayerPrefs.DeleteKey(key);
        PlayerPrefs.Save();
        return true;
    }
#endif

    /// <summary>
    /// THE RULE: whether this scene load shows the start screen. Never twice a Play session; never in a lab session
    /// (CafeLab.Active) but its own lab's; never after Fresh game 1; in the editor only while the dev toggle is on.
    /// </summary>
    public static bool ShouldShow
    {
        get
        {
            if (passed || !Application.isPlaying) return false;
#if UNITY_EDITOR
            if (labAsked) return CafeLab.Active;   // the start screen's own lab, in its own lab session (its own save) only
            if (CafeLab.Active || skipOnce) return false;
            return UnityEditor.EditorPrefs.GetBool(EditorToggleKey, true);
#else
            return !CafeLab.Active;
#endif
        }
    }

    // ------------------------------------------------------------------ this scene's title

    Mode decided = Mode.None;
    bool leaving, uiClockHeld, aceHeld, settingsOpen, skipAsked;
    int pinnedMoney = int.MinValue;
    TitleMenuUI ui;
    CinemachineBrain brain;
    CinemachineCamera cam;
    CafeViewMode view;
    Vector3 focus = new Vector3(0f, .6f, 9f);
    // 26 Oct 2026 (Start screen polish): a screen is hidden by a CanvasGroup at alpha 0 on its root, re-asserted late each
    // frame (DayIntro's way), not by canvas.enabled: HudCorners sets its canvas enabled again every LateUpdate (at order 0,
    // after this component's -150), so the corners showed over the diorama.
    sealed class HiddenScreen { public Canvas canvas; public CanvasGroup group; public bool mine; public float alphaBefore; }
    readonly List<HiddenScreen> hidden = new List<HiddenScreen>();

    // The pan's two ends (orbit numbers round a point: bearing, tilt, distance, lens, and the point looked at), and where it is.
    struct Shot { public float yaw, pitch, distance, fov; public Vector3 at; }
    Shot from, settle, now;
    float panInto, swayFrom;

    /// <summary>The camera's bearing now (degrees; labs).</summary>
    public float OrbitYaw => now.yaw;
    /// <summary>The camera's pose now (labs).</summary>
    public Transform CameraTransform => cam != null ? cam.transform : null;
    /// <summary>The franchise row the pan opened from (labs, the report).</summary>
    public int Tier { get; private set; }
    public TitleMenuUI Menu => ui;
    /// <summary>The café is laid and Ace turned to the room, the screen still black (labs time their forced stall by it).</summary>
    public bool Laid { get; private set; }
    /// <summary>The screen is still held black, before the title fades in (labs; see the header).</summary>
    public bool HoldingBlack { get; private set; }
    /// <summary>Frames the title waited on black for steady frames, and whether it gave up waiting (labs).</summary>
    public int BlackFrames { get; private set; }
    public bool SteadyGaveUp { get; private set; }
    /// <summary>Real time (realtimeSinceStartup) the title began to fade in; -1 before (labs).</summary>
    public float ShownAt { get; private set; } = -1f;
    /// <summary>The pan: real time it began and settled (-1 before), the frames it played, the frame shares it counted, its
    /// height at its start, and whether a press cut it short (labs).</summary>
    public float PanFrom { get; private set; } = -1f;
    public float PanUntil { get; private set; } = -1f;
    public int PanFrames { get; private set; }
    public float PanCounted { get; private set; }
    public float PanStartHeight { get; private set; }
    public bool PanSkipped { get; private set; }
    /// <summary>The pan is running (labs).</summary>
    public bool Panning { get; private set; }
    /// <summary>How far into the pan it is, seconds of frame shares (labs: a stalled frame moves it on a tenth at most).</summary>
    public float PanInto => panInto;
    /// <summary>The view has settled over the café and the logo and menu are up or coming (labs).</summary>
    public bool Settled { get; private set; }
    /// <summary>Where the pan settles: the camera's position and the point it looks at (labs: the player's overhead, wider).</summary>
    public Vector3 SettlePosition { get; private set; }
    public Vector3 SettleLookAt => settle.at;
    /// <summary>Where Ace was turned to face as the title began (the head of the queue); Vector3.zero if he wasn't (labs).</summary>
    public Vector3 FacedToward { get; private set; }

    void Awake()
    {
        // A second one in this same scene only (the old scene's may not have gone yet while a reload brings this one in).
        if (Instance != null && Instance != this && Instance.gameObject.scene == gameObject.scene) { Destroy(this); return; }
        Instance = this;
        if (!ShouldShow) { enabled = false; return; }   // disabled before Start: nothing below ever runs this session
        upNow = true;
        Time.timeScale = 1f;
    }

    void OnDestroy()
    {
        if (Instance != this) return;
        Instance = null;
        if (upNow && !leaving && enabled) Leave();   // Play stopped under the title: Ace's hold and the clock's are given back
    }

    Mode Decide()
    {
        if (decided == Mode.None)
            decided = SaveManager.Instance != null && SaveManager.Instance.HasSave ? Mode.Diorama : Mode.FirstStart;
        return decided;
    }

    void Start()
    {
        current = Decide();
        HoldTheGame();
        ui = TitleMenuUI.Create(transform);
        ui.Chosen += OnChosen;
        MakeCamera();
        MakeMusic();   // silent until the picture comes up (BeginToShow); the café is hushed from the first frame (LateHider)
        // 26 Oct 2026 (Start screen polish): the other screens go under in this first frame, after every HUD has written its
        // own (LateHider runs at 1600, past DayIntro's 1500), and come up from black rather than popping in with the furniture.
        gameObject.AddComponent<LateHider>().owner = this;
        // Playtest 1 Nov (N001): black, held, until the café is laid and the frames steady (Run fades in after UntilSteady), not a
        // fade begun now that the editor's first slow frames would swallow.
        ui.HoldBlack();
        HoldingBlack = true;
        Debug.Log($"[Start screen] Up: {(current == Mode.Diorama ? "a save exists (Continue)" : "the first start (no save yet)")}; the pan down to the café. Nothing is saved while it shows.");
        StartCoroutine(Run());
    }

    // ------------------------------------------------------------------ holding the game still (all of it undone by the reload)

    void HoldTheGame()
    {
        // The clock, before its first Update: no bell, no intro, no time passing (OnDisable clears its opening bell).
        DayClock clock = DayClock.Instance;
        if (clock != null) clock.enabled = false;
        // No customer comes to the counter (the walk-in patrons still come and sit: the café is live, not paused).
        CustomerSpawner customers = FindAnyObjectByType<CustomerSpawner>();
        if (customers != null) customers.enabled = false;
        PlayerMovement.Hold(this);
        aceHeld = true;
        if (!UiClock.Held) { UiClock.Hold(); uiClockHeld = true; }
        // 26 Oct 2026 (his Mac): the money is pinned at the first Update, once GameBootstrap (default order) has loaded the save;
        // pinned here at -150 it held $0.
        view = FindAnyObjectByType<CafeViewMode>();
        if (view != null) focus = view.isometricFocus;
    }

    void Update()
    {
        if (!upNow) return;
        StepMusic();
        if (pinnedMoney == int.MinValue && ShopEconomy.Instance != null) pinnedMoney = ShopEconomy.Instance.Money;   // 26 Oct 2026 (his Mac)
        // No money changes on the title (a patron's quiet income would move the till): pinned to what was loaded.
        if (pinnedMoney != int.MinValue && ShopEconomy.Instance != null && ShopEconomy.Instance.Money != pinnedMoney)
            ShopEconomy.Instance.SetMoney(pinnedMoney);
        // A press during the pan skips it (not the frame that showed it: the press that started the game can't also skip).
        if (Panning && !skipAsked && Time.realtimeSinceStartup - PanFrom > .1f && AnyPress()) skipAsked = true;
        // Back from Settings (the pause phone gave the game back): the UI clock's hold again, and the menu.
        if (settingsOpen && !PausePhone.Paused)
        {
            settingsOpen = false;
            // 26 Oct 2026 (Start screen polish): the phone's Resume released the UI clock's hold (UiClock is one hold for all):
            // held again, as it was before Settings.
            if (uiClockHeld) UiClock.Hold();
            ui.BackFromSettings();
        }
    }

    void LateUpdate()
    {
        if (!upNow) return;
        HideOtherScreens();   // early (-150) too: belt and braces, should the nested hider's order ever not apply
    }

    /// <summary>Runs after every screen has written its own alpha for the frame (DayIntro hides at 1500; this at 1600):
    /// UiPins writes its root group's alpha every frame from order 0.</summary>
    [DefaultExecutionOrder(1600)]
    sealed class LateHider : MonoBehaviour
    {
        public TitleScreen owner;
        void LateUpdate()
        {
            if (owner == null || !upNow) return;
            owner.HideOtherScreens();
            owner.Hush();   // playtest 6 Nov (M01): the café's sounds, muted after every script has started its own this frame
        }
    }

    // Every screen-space canvas but the title's own (and the phone with its pad cursor, for Settings): a CanvasGroup on its
    // root at alpha 0 (added when it has none; kept and re-asserted each frame when it has, since some screens write their
    // own every frame). A screen made meanwhile is caught the next frame. The scene's go with the reload; one that outlives
    // it (the bench cards' host, the frame-rate overlay) is put back to the alpha it had (RestoreScreens, from Leave).
    void HideOtherScreens()
    {
        Transform phone = PausePhone.Instance != null && PausePhone.Instance.Phone != null ? PausePhone.Instance.Phone.transform : null;
        foreach (Canvas canvas in FindObjectsByType<Canvas>(FindObjectsInactive.Exclude))
        {
            if (canvas == null || !canvas.isRootCanvas || canvas.renderMode == RenderMode.WorldSpace) continue;
            if (ui != null && canvas.transform.IsChildOf(ui.transform)) continue;
            if (phone != null && canvas.transform.IsChildOf(phone)) continue;
            if (canvas.GetComponentInParent<PadCursor>() != null) continue;
            bool known = false;
            foreach (HiddenScreen h in hidden) if (h.canvas == canvas) { known = true; break; }
            if (known) continue;
            CanvasGroup group = canvas.GetComponent<CanvasGroup>();
            var entry = new HiddenScreen { canvas = canvas, group = group, mine = group == null, alphaBefore = group != null ? group.alpha : 1f };
            if (group == null)
            {
                group = canvas.gameObject.AddComponent<CanvasGroup>();
                group.interactable = false;
                group.blocksRaycasts = false;
                entry.group = group;
            }
            hidden.Add(entry);
        }
        foreach (HiddenScreen h in hidden) if (h.group != null) h.group.alpha = 0f;
    }

    void RestoreScreens()
    {
        foreach (HiddenScreen h in hidden)
        {
            if (h.group == null) continue;
            h.group.alpha = h.alphaBefore;
            if (h.mine) Destroy(h.group);
        }
        hidden.Clear();
    }

    // ------------------------------------------------------------------ the title's own sound (playtest 6 Nov 2026, M01; see the header)

    // Its own flat source under the title's object (it goes with the scene's reload), on the Music bus, silent until shown.
    void MakeMusic()
    {
        AudioClip clip = music;
        MusicFromScene = clip != null;
#if UNITY_EDITOR
        if (clip == null) clip = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>(MusicPath);
#endif
        var go = new GameObject("Start screen music (while playing)") { hideFlags = PlaySessionLeftovers.RuntimeFlags };
        go.transform.SetParent(transform, false);
        musicSource = go.AddComponent<AudioSource>();
        musicSource.playOnAwake = false;
        musicSource.loop = true;
        musicSource.spatialBlend = 0f;
        musicSource.dopplerLevel = 0f;
        musicSource.priority = 0;                 // never the voice that makes way
        musicSource.bypassReverbZones = true;
        musicSource.ignoreListenerPause = true;
        musicSource.volume = 0f;
        musicSource.clip = clip;
        Sfx.Route(musicSource, SoundBus.Music);
        musicFade = musicTarget = 0f;
        // A note, not a warning: the start screen's lab fails on any warning, and it checks the music itself.
        if (clip == null) Debug.Log($"[Start screen] No title music ({MusicPath} isn't in the project): the title is silent.");
    }

    void FadeMusic(float to, float seconds)
    {
        musicTarget = Mathf.Clamp01(to);
        musicFadeSeconds = Mathf.Max(.05f, seconds);
        if (musicTarget > 0f && musicSource != null && musicSource.clip != null && !musicSource.isPlaying) musicSource.Play();
    }

    // Up in frame shares (a stalled frame can't jump it, as the picture's fade-in), down in real time (in step with the dive and
    // the cut to black, which keep their own real timing). The level goes as its square, a fade the ear hears as even; Settings'
    // music volume is read every frame, so its slider moves the music live.
    void StepMusic()
    {
        if (musicSource == null) return;
        float step = musicTarget > musicFade ? FrameShare : Time.unscaledDeltaTime;
        musicFade = Mathf.MoveTowards(musicFade, musicTarget, step / musicFadeSeconds);
        musicSource.volume = MusicLevel * musicFade * musicFade * GameSettings.Music;
    }

    void StopMusic()
    {
        musicFade = musicTarget = 0f;
        if (musicSource == null) return;
        musicSource.volume = 0f;
        musicSource.Stop();
    }

    // Every AudioSource but the title's music, muted while the title is up: a sound started this frame (a patron's door bell,
    // the menu's tick) is muted before the audio thread ever plays it. One already muted by its owner is left as it is.
    void Hush()
    {
        foreach (AudioSource source in FindObjectsByType<AudioSource>(FindObjectsInactive.Exclude))
        {
            if (source == null || source == musicSource || source.mute) continue;
            source.mute = true;
            hushed.Add(source);
        }
    }

    /// <summary>Unmutes what the title muted: everything (a leave that keeps the scene), or only what outlives the scene's reload
    /// (the scene's own sources stay muted and go with it, so nothing of the café sounds in the frame before the new scene is in).</summary>
    public void GiveTheCafeItsSound(bool all)
    {
        Scene here = gameObject.scene;
        foreach (AudioSource source in hushed)
            if (source != null && (all || source.gameObject.scene != here)) source.mute = false;
        hushed.Clear();
    }

    // ------------------------------------------------------------------ the camera

    void MakeCamera()
    {
        Camera main = Camera.main;
        brain = main != null ? main.GetComponent<CinemachineBrain>() : null;
        if (brain != null)
        {
            // A cut, not the brain's blend from the player's view (the reload puts the scene's brain back as it was).
            CinemachineBlendDefinition blend = brain.DefaultBlend;
            blend.Time = 0f;
            brain.DefaultBlend = blend;
        }
        var go = new GameObject("Start screen camera (while playing)") { hideFlags = PlaySessionLeftovers.RuntimeFlags };
        go.transform.SetParent(transform, false);
        cam = go.AddComponent<CinemachineCamera>();
        cam.Priority = CameraPriority;
        LensSettings lens = cam.Lens;
        lens.FieldOfView = 38f;
        lens.NearClipPlane = .1f;
        lens.FarClipPlane = 1500f;
        cam.Lens = lens;
        PlanThePan();
        Pose(from);
    }

    // The pan's two ends, from the player's own overhead (CafeViewMode: its bearing, tilt and distance as the scene sets them, its
    // lens) and the save's tier. The settle: that view, SettleWiden wider, looking at the café's middle. The start: the tier's
    // StartFraming (high over the district), StartTurn degrees round, looking at a point on the front street east of the café
    // (12 m along the bearing's right and 12 m toward the overhead's side: the street in front), so the look slides down the
    // street to the café. Not further: the built district ends at the ring of towers (60-70 m out), and a frame 51 m either side
    // of a point more than about 12 m off the café's middle would show the bare ground past them (26 Oct's measure).
    void PlanThePan()
    {
        Vector3 home = view != null ? view.OverheadHome : new Vector3(0f, 43f, 34f);
        float lensFov = view != null && view.isometricCamera != null ? view.isometricCamera.Lens.FieldOfView : 44f;
        settle = new Shot { yaw = home.x, pitch = Mathf.Clamp(home.y, 30f, 70f), distance = Mathf.Max(20f, home.z) * SettleWiden, fov = lensFov, at = focus };
        Tier = TierFor(StarsNow);
        Framing high = StartFraming(StarsNow);
        Quaternion bearing = Quaternion.Euler(0f, settle.yaw, 0f);
        Vector3 down = bearing * Vector3.forward, right = bearing * Vector3.right;
        Vector3 street = focus + right * 12f - down * 12f;   // the front street, east of the café, on the overhead's side
        street.y = 0f;
        from = new Shot { yaw = settle.yaw + StartTurn, pitch = high.pitch, distance = high.distance, fov = high.fov, at = street };
        now = from;
        PanStartHeight = (from.at - Quaternion.Euler(from.pitch, from.yaw, 0f) * Vector3.forward * from.distance).y;
    }

    // A pose from its orbit numbers. 26 Oct 2026 (Start screen polish): the frame's middle sits a little left of what it looks at
    // (a share of the half-width at this distance), so the café stands right of the menu's column whatever the bearing.
    void Pose(Shot s)
    {
        now = s;
        if (cam == null) return;
        Quaternion angle = Quaternion.Euler(s.pitch, s.yaw, 0f);
        float halfWidth = s.distance * Mathf.Tan(s.fov * .5f * Mathf.Deg2Rad) * (16f / 9f);
        Vector3 around = s.at - angle * Vector3.right * (halfWidth * SideShiftShare);
        cam.transform.SetPositionAndRotation(around - angle * Vector3.forward * s.distance, angle);
        LensSettings lens = cam.Lens;
        lens.FieldOfView = s.fov;
        cam.Lens = lens;
        // The café's walls fade as they do for the overhead camera: the player's overhead turned to the same bearing (its own
        // limits clamp the pitch and the distance; only the side the walls are seen from matters).
        if (view != null) view.OrbitTo(s.yaw, s.pitch, s.distance);
    }

    // Where the pan is at t (0-1): each number on its own ease, so the descent reads as a drift, not a zoom. The distance and the
    // tilt come down on a smooth in-out; the bearing turns a little later and settles last; the point looked at slides along the
    // street to the café over the middle of the move.
    static Shot Between(Shot a, Shot b, float t)
    {
        float down = Mathf.SmoothStep(0f, 1f, t);
        float turn = Ease(Mathf.Clamp01((t - .1f) / .9f));
        float slide = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((t - .05f) / .8f));
        return new Shot
        {
            yaw = Mathf.LerpAngle(a.yaw, b.yaw, turn),
            pitch = Mathf.Lerp(a.pitch, b.pitch, down),
            distance = Mathf.Lerp(a.distance, b.distance, down * (2f - down)),   // most of the height goes early (3/4 by halfway)
            fov = Mathf.Lerp(a.fov, b.fov, down),
            at = Vector3.Lerp(a.at, b.at, slide),
        };
    }

    static float Ease(float t) => t * t * (3f - 2f * t);

    // ------------------------------------------------------------------ the pan, then the logo and the menu

    IEnumerator Run()
    {
        yield return null;   // GameBootstrap (after this Start) lays the café's furniture first
        // The settled guests take their seats at once (as at the open); walk-in patrons come on the spawner's own clock.
        try { PatronSpawner.SeatOpeningGuestsNow(); }
        catch (Exception e) { Debug.LogWarning("[Start screen] The settled guests couldn't sit: " + e.Message); }
        FaceTheRoom();
        Pose(from);
        Laid = true;
        // Playtest 1 Nov (N001): black until the frames are steady, then up from it as the pan begins.
        yield return UntilSteady();
        BeginToShow(ShowFadeSeconds);
        ui.Vignette(.18f);   // 26 Oct 2026 (Start screen polish): soft dark edges, as a title has
        ui.ShowSkip(true);
        Panning = true;
        PanFrom = Time.realtimeSinceStartup;
        PanFrames = 0;
        panInto = 0f;
        while (panInto < PanSeconds && upNow && !skipAsked)
        {
            Pose(Between(from, settle, Mathf.Clamp01(panInto / PanSeconds)));
            yield return null;
            panInto += FrameShare;   // the frame just shown, at most MaxFrameShare of it
            PanFrames++;
        }
        PanCounted = panInto;
        if (skipAsked && upNow)
        {
            // Skipped: from wherever it was to the settle, quickly (its own short ease, never a cut).
            PanSkipped = true;
            Shot was = now;
            float into = 0f;
            while (into < SkipSeconds && upNow)
            {
                into += FrameShare;
                float e = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(into / SkipSeconds));
                Pose(Mix(was, settle, e));
                yield return null;
            }
        }
        Pose(settle);
        SettlePosition = cam != null ? cam.transform.position : Vector3.zero;
        PanUntil = Time.realtimeSinceStartup;
        Panning = false;
        Settled = true;
        ui.ShowSkip(false);
        // The logo slams in like an order ticket, and the menu follows: Continue first when there is a save (its sub-line the
        // day and the franchise's step), New Game first when there isn't.
        ui.ShowLogo(true);
        yield return Wait(MenuAfterLogo);
        if (!upNow || leaving) yield break;
        ui.ShowMenu(current == Mode.Diorama, current == Mode.Diorama ? ContinueLine() : null);
        swayFrom = Time.unscaledTime;
        while (upNow && !leaving)
        {
            StepSway();
            yield return null;
        }
    }

    static Shot Mix(Shot a, Shot b, float t) => new Shot
    {
        yaw = Mathf.LerpAngle(a.yaw, b.yaw, t), pitch = Mathf.Lerp(a.pitch, b.pitch, t), distance = Mathf.Lerp(a.distance, b.distance, t),
        fov = Mathf.Lerp(a.fov, b.fov, t), at = Vector3.Lerp(a.at, b.at, t),
    };

    // Settled: a slow sway either side of the settle's bearing (eased in over 3 s), held while Settings is up. The street and the
    // café's front stay in the picture (a full orbit spent half its turn looking at the café's back wall through faded walls).
    void StepSway()
    {
        if (settingsOpen || PausePhone.Paused) { swayFrom += Time.unscaledDeltaTime; return; }
        float t = Time.unscaledTime - swayFrom;
        float swing = SwayDegrees * Mathf.Sin(t * 2f * Mathf.PI / SwayPeriod) * Mathf.SmoothStep(0f, 1f, t / 3f);
        Shot s = settle;
        s.yaw = settle.yaw + swing;
        Pose(s);
    }

    // Any key, mouse button or pad button pressed this frame (the pan's skip).
    static bool AnyPress()
    {
        Keyboard keys = Keyboard.current;
        if (keys != null && keys.anyKey.wasPressedThisFrame) return true;
        Mouse mouse = Mouse.current;
        if (mouse != null && (mouse.leftButton.wasPressedThisFrame || mouse.rightButton.wasPressedThisFrame)) return true;
        Gamepad pad = Gamepad.current;
        if (pad != null)
            foreach (UnityEngine.InputSystem.Controls.ButtonControl b in new[] { pad.buttonSouth, pad.buttonEast, pad.buttonWest, pad.buttonNorth,
                     pad.startButton, pad.selectButton, pad.leftShoulder, pad.rightShoulder, pad.dpad.up, pad.dpad.down, pad.dpad.left, pad.dpad.right })
                if (b != null && b.wasPressedThisFrame) return true;
        return false;
    }

    static IEnumerator Wait(float seconds)
    {
        float until = Time.unscaledTime + seconds;
        while (Time.unscaledTime < until) yield return null;
    }

    // ------------------------------------------------------------------ the first start (playtest 1 Nov; see the header)

    // Black until the frames come steadily: SteadyFrames in a row, each under MaxFrameShare (and in the editor with no shader
    // still building: his first start showed cyan stand-in shapes in a dark café). The wait is counted in frame shares, not
    // raw time, so one stalled frame adds a tenth of a second, and a machine that never runs that fast still gets its title
    // after SteadyWaitMax of them (SteadyGaveUp, for the labs).
    IEnumerator UntilSteady()
    {
        int steady = 0;
        float waited = 0f;
        BlackFrames = 0;
        SteadyGaveUp = false;
        while (steady < SteadyFrames && upNow)
        {
            if (waited >= SteadyWaitMax) { SteadyGaveUp = true; break; }
            yield return null;
            BlackFrames++;
            waited += FrameShare;
            bool smooth = Time.unscaledDeltaTime <= MaxFrameShare && !ShadersBuilding();
            steady = smooth ? steady + 1 : 0;
        }
    }

    void BeginToShow(float fadeSeconds)
    {
        HoldingBlack = false;
        ShownAt = Time.realtimeSinceStartup;
        if (ui != null) ui.FadeFromBlack(fadeSeconds);
        FadeMusic(1f, MusicFadeInSeconds);   // playtest 6 Nov (M01): the music comes up with the picture, under the pan
        Debug.Log($"[Start screen] Shown after {BlackFrames} frame(s) on black" + (SteadyGaveUp ? " (the frames never came steadily: shown anyway)." : "."));
    }

#if UNITY_EDITOR
    static PropertyInfo anythingCompiling;
    static bool anythingCompilingLooked;
#endif

    // The editor builds a shader the first time it's drawn and shows a cyan stand-in meanwhile. Read by name (ShaderUtil's
    // anythingCompiling), so an editor without it simply doesn't wait for it. Never in a build.
    static bool ShadersBuilding()
    {
#if UNITY_EDITOR
        try
        {
            if (!anythingCompilingLooked)
            {
                anythingCompilingLooked = true;
                anythingCompiling = typeof(UnityEditor.ShaderUtil).GetProperty("anythingCompiling", BindingFlags.Static | BindingFlags.Public);
            }
            return anythingCompiling != null && anythingCompiling.GetValue(null) is bool building && building;
        }
        catch (Exception) { return false; }
#else
        return false;
#endif
    }

    // Playtest 1 Nov (N002): "Ace is not even looking at the customers. They're all just looking at him. And then Ace is looking
    // at the back." Nothing turned him: he kept the scene's pose at the back bar. He turns to the room while the screen is still
    // black, at once: to the head of the queue (where the room comes to him), the capsule and the body alike (NightCycle.Put's
    // way; the body takes the capsule's turn whenever it is put on). The reload puts him back where the day starts.
    void FaceTheRoom()
    {
        PlayerMovement ace = FindAnyObjectByType<PlayerMovement>();
        if (ace == null) return;
        CounterQueue queue = FindAnyObjectByType<CounterQueue>();
        Transform head = queue != null && queue.SlotCount > 0 ? queue.SlotPoint(0) : null;
        Rect inside = CafeDaylight.CafeInside;
        Vector3 toward = head != null ? head.position : new Vector3(inside.center.x, ace.transform.position.y, inside.center.y);
        Vector3 d = toward - ace.transform.position;
        d.y = 0f;
        if (d.sqrMagnitude < .01f) return;
        ace.transform.rotation = Quaternion.LookRotation(d.normalized, Vector3.up);
        AceBody body = ace.GetComponent<AceBody>();
        if (body != null) body.FaceToward(toward, snap: true);
        FacedToward = toward;
    }

    // The café's door, from the patrons' way out (PatronSpawner's exit point), else the front of the café.
    Vector3 DoorPoint()
    {
        PatronSpawner patrons = FindAnyObjectByType<PatronSpawner>();
        FieldInfo exit = typeof(PatronSpawner).GetField("exitPoint", BindingFlags.Instance | BindingFlags.NonPublic);
        Transform t = patrons != null && exit != null ? exit.GetValue(patrons) as Transform : null;
        if (t != null) return t.position;
        Rect inside = CafeDaylight.CafeInside;
        return new Vector3(inside.center.x, 1f, inside.yMin);
    }

    // ------------------------------------------------------------------ the menu's choices

    void OnChosen(string id)
    {
        if (leaving) return;
        switch (id)
        {
            case TitleMenuUI.ContinueId: StartCoroutine(ContinueGame()); break;
            case TitleMenuUI.NewGameId:
                if (current == Mode.Diorama) ui.ShowConfirm();
                else StartCoroutine(CutToDayOne());
                break;
            case TitleMenuUI.StartNewId: StartCoroutine(NewCafeOverSave()); break;
            case TitleMenuUI.SettingsId: OpenSettings(); break;
            case TitleMenuUI.CreditsId: ui.ShowCredits(); break;
            case TitleMenuUI.QuitId: Quit(); break;
        }
    }

    // Continue: the camera dives toward the café's door (1.2 s, easing in), a fade, and the day boots exactly as today.
    IEnumerator ContinueGame()
    {
        leaving = true;
        ui.Lock();
        yield return DiveAndFade();
        Leave();
        Reload();
    }

    // 26 Oct 2026 (Start screen polish): the fade begins while the camera is still diving (its last 0.4 s), so the picture
    // never stops dead at the door before it goes black; the menu slips away as the dive begins.
    IEnumerator DiveAndFade()
    {
        FadeMusic(0f, DiveSeconds);   // playtest 6 Nov (M01): the music goes down with the dive, silent on the black
        ui.HideMenu();
        StartCoroutine(Dive());
        yield return Wait(Mathf.Max(0f, DiveSeconds - FadeSeconds));
        yield return ui.FadeToBlack(FadeSeconds);
    }

    IEnumerator Dive()
    {
        if (cam == null) yield break;
        Vector3 fromPos = cam.transform.position;
        Quaternion fromRot = cam.transform.rotation;
        float fromFov = cam.Lens.FieldOfView;
        Vector3 door = DoorPoint();
        Vector3 outward = door - new Vector3(focus.x, door.y, focus.z);
        outward = outward.sqrMagnitude > .01f ? outward.normalized : Vector3.back;
        Vector3 toPos = door + outward * 2.2f + Vector3.up * 1.7f;
        Vector3 lookAt = door - outward * 3f + Vector3.up * 1.2f;
        Quaternion toRot = Quaternion.LookRotation((lookAt - toPos).normalized, Vector3.up);
        float into = 0f;
        while (into < DiveSeconds)
        {
            into += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(into / DiveSeconds);
            float e = t * t * t;   // ease in: it gathers speed into the door
            cam.transform.SetPositionAndRotation(Vector3.Lerp(fromPos, toPos, e), Quaternion.Slerp(fromRot, toRot, e));
            LensSettings lens = cam.Lens;
            lens.FieldOfView = Mathf.Lerp(fromFov, 52f, e);
            cam.Lens = lens;
            yield return null;
        }
    }

    // New Game over a save (confirmed on the card): the save is copied to backups first, the way Fresh game 1 keeps it, then put
    // aside so the next boot is a real new game (no file: the half-finished café, Day 1). If the copy fails, nothing changes.
    // 7 Nov 2026 (D7 A): then the same short cut to black as the first start's New Game.
    IEnumerator NewCafeOverSave()
    {
        SaveManager save = SaveManager.Instance;
        string kept = null, problem = null;
        bool ok = save == null || save.StartNewGameKeepingACopy(out kept, out problem);
        if (!ok)
        {
            Debug.LogError("[Start screen] " + problem);
            ui.ShowProblem("Couldn't keep a copy, so nothing changed.");
            yield break;
        }
        if (!string.IsNullOrEmpty(kept)) Debug.Log($"[Start screen] New game: your café is kept at {kept}, byte for byte.");
        yield return CutToDayOne();
    }

    // New Game (7 Nov 2026, D7 A; his N008 "I don't understand this 'before it got like this'"): no rewind card. A short cut to
    // black, the music down with it, and the real new game: the morning's "Monday · Day 1" over the half-finished café.
    IEnumerator CutToDayOne()
    {
        leaving = true;
        ui.Lock();
        FloorMarker.ForgetTaught();   // 8 Nov 2026: a new game is a new tutorial; the floor marker's "once, ever" starts again
        RefillGuide.ForgetTaught();   // 29 Nov 2026: and the two other one-time lessons, the refill's card and the aim help's line
        AimHelpNotice.ForgetTaught();
        FadeMusic(0f, CutSeconds * .8f);   // playtest 6 Nov (M01): silent on the black before Day 1
        ui.HideMenu();
        yield return ui.FadeToBlack(CutSeconds);
        Leave();
        Reload();
    }

    // Settings: the game's own (the phone's Settings app), over the title. Back puts it away and returns to the menu. 7 Nov 2026
    // (his N005 at the title: "why can I quit from the settings?"): Settings alone, without the day's tiles and its Leaving card
    // (RecapPhone.SettingsOnly); the title's own Quit is a row under Credits.
    void OpenSettings()
    {
        PausePhone phone = PausePhone.Instance;
        if (phone == null || phone.Phone == null) { ui.Refuse(); return; }
        // The phone stays in the pocket while something holds Ace (PausePhone.Busy): let go for the call.
        PlayerMovement.Release(this);
        bool opened = phone.Open();
        PlayerMovement.Hold(this);
        if (!opened)
        {
            ui.Refuse();
            return;
        }
        phone.Phone.SettingsOnly = true;
        phone.Phone.Open(RecapPhone.App.Settings);
        if (phone.Phone.CloseLabel != null) phone.Phone.CloseLabel.text = "Back";
        settingsOpen = true;
        ui.ToSettings();
    }

    void Quit()
    {
        leaving = true;
        Debug.Log("[Start screen] Quit.");
        Leave();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    // ------------------------------------------------------------------ leaving

    /// <summary>Gives back what the title holds that would outlive the scene (Ace's hold and the UI clock's are statics; a
    /// screen that isn't the scene's), time scale 1, and marks the title passed for the rest of this Play session.</summary>
    void Leave()
    {
        passed = true;
        upNow = false;
        if (aceHeld) { PlayerMovement.Release(this); aceHeld = false; }
        if (uiClockHeld) { UiClock.Release(); uiClockHeld = false; }
        if (PausePhone.Instance != null && PausePhone.Instance.Phone != null) PausePhone.Instance.Phone.SettingsOnly = false;
        RestoreScreens();
        // Playtest 6 Nov (M01): the music stops (it has faded out on the black); the café's sources stay muted and go with the
        // scene's reload, which every leave does (see GiveTheCafeItsSound for a leave that wouldn't).
        StopMusic();
        GiveTheCafeItsSound(false);
        Time.timeScale = 1f;
    }

    // Reloads the café scene; once it is in, runs the AfterSceneLoad hooks again (see the header).
    static void Reload()
    {
        Reloads++;
        CutawayWall.ForgetCandidates();
        // 26 Oct 2026 (Start screen polish): NpcLifeProps surveys the scene once a Play session (searched) and keeps the
        // laptops, bags and bin station it found; after a reload those are the old scene's, so it is asked to look again.
        NpcLifeProps.Refresh();
        SceneManager.sceneLoaded -= AfterReload;
        SceneManager.sceneLoaded += AfterReload;
        Scene active = SceneManager.GetActiveScene();
        Debug.Log($"[Start screen] Leaving: the scene reloads ({active.name}) and the day boots as it always has.");
        if (active.buildIndex >= 0) SceneManager.LoadScene(active.buildIndex, LoadSceneMode.Single);
        else
        {
#if UNITY_EDITOR
            // A scene not in the Build Settings (the editor's playtest scene): loaded by its path.
            UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode(active.path, new LoadSceneParameters(LoadSceneMode.Single));
#else
            SceneManager.LoadScene(active.name, LoadSceneMode.Single);
#endif
        }
    }

    /// <summary>
    /// 10 Nov 2026 (the spine; Spine.ReloadIntoTheChapter): a chapter changes the way the title leaves, by reloading the scene,
    /// so the day boots from the checkpoint just written "as it always has" and nothing the old chapter moved (the cart's
    /// counter on the pavement) can leak into the new one. The title never shows again in this Play session (it is passed).
    /// </summary>
    public static void ReloadForChapter()
    {
        passed = true;
        upNow = false;
        Time.timeScale = 1f;
        Reload();
    }

    static List<MethodInfo> hooks;

    static void AfterReload(Scene scene, LoadSceneMode mode)
    {
        SceneManager.sceneLoaded -= AfterReload;
        NpcLifeProps.Refresh();   // 26 Oct 2026 (Start screen polish): again now the new scene is in (see Reload)
        if (hooks == null)
        {
            hooks = new List<MethodInfo>();
            const BindingFlags Statics = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;
            Type[] types;
            try { types = typeof(TitleScreen).Assembly.GetTypes(); }
            catch (ReflectionTypeLoadException e) { types = e.Types; }
            foreach (Type type in types)
            {
                if (type == null || type == typeof(TitleScreen) || type.ContainsGenericParameters) continue;
                foreach (MethodInfo method in type.GetMethods(Statics))
                {
                    if (method.GetParameters().Length != 0) continue;
                    var attribute = method.GetCustomAttribute<RuntimeInitializeOnLoadMethodAttribute>();
                    if (attribute != null && attribute.loadType == RuntimeInitializeLoadType.AfterSceneLoad) hooks.Add(method);
                }
            }
        }
        foreach (MethodInfo hook in hooks)
        {
            try { hook.Invoke(null, null); }
            catch (Exception e)
            {
                Exception inner = e is TargetInvocationException t && t.InnerException != null ? t.InnerException : e;
                Debug.LogWarning($"[Start screen] After the reload, {hook.DeclaringType.Name}.{hook.Name} failed: {inner.Message}");
            }
        }
    }

#if UNITY_EDITOR
    /// <summary>The start screen's lab only: shows the title once more in this lab session (the scene reloads). False anywhere
    /// else, or while it is already up.</summary>
    public static bool AgainForLab()
    {
        if (!labAsked || !CafeLab.Active || upNow) return false;
        passed = false;
        Reload();
        return true;
    }

    /// <summary>The start screen's lab only: asks the pan to skip, as a press would (false when no pan is running).</summary>
    public bool SkipForLab()
    {
        if (!labAsked || !Panning) return false;
        skipAsked = true;
        return true;
    }
#endif
}
