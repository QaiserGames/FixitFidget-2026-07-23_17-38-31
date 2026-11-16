using System.Collections.Generic;
using UnityEngine;

// ---------------------------------------------------------------------------
// THE PLAYER'S SETTINGS (playtest 3, session 3, 7 Oct 2026; claude/playtest-3-sessions-2-6-plan.md §3.4)
//
// What the phone's Settings app changes, kept between sessions (PlayerPrefs, written as each one changes):
//
//   Sound      Master (the whole game: AudioListener.volume), Music (the music bus) and Effects (everything else the
//              sound bank plays: the world, Ace, the screens, the ambience). Music and Effects scale what SoundPlayer
//              plays on their buses, live for loops (SfxLoop) and from the next play for one-shots. (The plan said
//              the mixer's own exposed volumes; scaling in code does the same for the player without editing the
//              mixer asset, so nothing in the project changes.)
//   Controls   Look sensitivity (the mouse, a multiplier on the view's own), pad look speed (the right stick, the same),
//              invert Y (mouse and stick alike), aim help (AimAssist's own saved switch and, since 23 Oct 2026, its strength:
//              Off, Light or Strong, AimLevel), movement help (the walk's assist on a pad, PlayerMovement's own saved
//              switch), and swapping the sticks at the bench (below).
//   Mornings   The day intro: Full, Short or Off (below).
//   Reading    Dyslexia-friendly text (7 Nov 2026, Round 5, his D8 A): the dialogue in the reading set (UiSkin's header: Open
//              Sans with the British Dyslexia Association guide's letter, word and line spacing). Off by default.
//   Picture    The quality preset (QualityPreset: Low, Medium, High).
//   Picture    and UI size (15 Nov 2026, the UI pass; his note: "it just overall feels big"): Small, Medium or Large. One scale on
//              the HUD's canvases (UiSkin.UiScale: 0.76, 0.86, 1): the pieces and their words together, hung from the same
//              corners. Large is the size the game was before the pass; Medium is the default.
//
// Defaults are the game as it played before there were settings: every multiplier 1, the volumes full but music at
// four-fifths, nothing inverted, both helps on (the aim help at Light since 23 Oct 2026: AimLevel).
//
// 16 NOV 2026: THE SETTINGS MOST GAMES HAVE (his note of 15 Nov: "the settings tab should show and work settings that most games
// tend to have"; claude/six-answers-2026-11-16.md, the review of twelve hits on PCGamingWiki). New:
//   Display    Window (Full screen, borderless, or Windowed: 12 of the 12 have a window, 9 borderless), Resolution (12 of 12; full
//              screen and the window each keep their own size), Frame rate (V-sync, 30, 60, 120 or Unlimited: 7 offer V-sync, 3 more
//              have it always on, 8 run past 120), Field of view (the walking first-person camera only, 50-80 degrees up and down,
//              the scene's 65 the default: all three first-person games of the twelve have one). The window and its size act in a
//              built game only (the editor's Game view keeps its own); the frame rate and the field of view everywhere.
//   Sound      Ambience (the street, the café's room and the night: SoundBus.Ambience and Outside, which Effects scaled until now;
//              4 of the 9 hits that list their sliders have one) and Pause in the background (on: when another window comes in front
//              the game waits, silent, until the player is back: 7 of 11 hits fall silent; Stardew Valley's "Pause when game window is
//              inactive" and Spiritfarer's Run In Background are the same switch). In a built game it is Unity's Run In Background,
//              turned over; in the editor the editor's own stands (the lab queue turns it on for a run), and the listener only falls
//              silent when the game isn't running behind another window.
//   ResetAll   Back to defaults: every setting on the page as the game came (the quality the machine's own guess).
// In a lab session (CafeLab.Active) the frame rate and the field of view stay the editor's and the scene's own, and the game never
// falls silent for focus, so nothing the player chose changes what a lab measures; a check that wants one asks (FieldOfViewForNow).
//
// 12-13 OCT 2026 (the big session after his controller playtest; claude/playtest-4-findings-and-proposals.md §1b and §6).
// Two settings the other leads read, by these names (the Producer's contract; the UI lead owns them, nobody else writes
// them but the phone):
//   SwapBenchSticks   at the bench, the left stick moves the hand and the right stick turns the device (his 1b: "i want
//                     the rotating and just the controls overall to be simple"). Default off: the right stick is the aiming
//                     stick everywhere else in the game. Kept as 0/1 under FixitFidget.Settings.SwapBenchSticks. Read by
//                     ItemInspector, PadCursor and BenchCards (Systems A).
//   DayIntro          the morning's few seconds of the café waking up (his 6: every day, skippable, Short/Off in the
//                     settings): DayIntroMode.Full, .Short (just the title) or .Off. Default Full. Kept as an int (0, 1, 2)
//                     under FixitFidget.Settings.DayIntro; a number the game doesn't know reads as Full. Read by DayIntro
//                     (Cinematics), which also stays off in the lab (CafeLab.Active) unless a lab asks for it.
// ---------------------------------------------------------------------------

/// <summary>
/// How the day intro plays each morning (Settings › MORNINGS; GameSettings.DayIntro). Declared here, outside GameSettings,
/// so other code writes it plainly: <c>GameSettings.DayIntro == DayIntroMode.Off</c>. The numbers are what PlayerPrefs
/// keeps: never reorder them.
/// </summary>
public enum DayIntroMode
{
    /// <summary>The whole intro, every morning (6-8 s, skippable).</summary>
    Full = 0,
    /// <summary>Just the sting and the day's title over the player's own camera (2-3 s).</summary>
    Short = 1,
    /// <summary>No intro: the day starts at once.</summary>
    Off = 2,
}

/// <summary>
/// How big the HUD is drawn (Settings › Picture; GameSettings.UiSize; UiSkin.UiScale has the numbers). Declared here, outside
/// GameSettings, like DayIntroMode. The numbers are what PlayerPrefs keeps: never reorder them.
/// </summary>
public enum UiSizeMode
{
    /// <summary>The HUD at about three quarters of the size it was before 15 Nov 2026: for a monitor at arm's length.</summary>
    Small = 0,
    /// <summary>The default: every piece 14% smaller than before the pass.</summary>
    Medium = 1,
    /// <summary>The size the game was before the pass.</summary>
    Large = 2,
}

/// <summary>
/// The game's window (Settings › Display; GameSettings.Window; 16 Nov 2026). The numbers are what PlayerPrefs keeps: never reorder them.
/// </summary>
public enum WindowChoice
{
    /// <summary>The whole screen, borderless (FullScreenMode.FullScreenWindow): what "full screen" means on Windows 10/11 and macOS now.</summary>
    FullScreen = 0,
    /// <summary>A window among the others, its size kept apart from the full screen's.</summary>
    Windowed = 1,
}

/// <summary>
/// How fast the game draws (Settings › Display; GameSettings.FrameRate; 16 Nov 2026). The numbers are what PlayerPrefs keeps: never
/// reorder them.
/// </summary>
public enum FrameRateChoice
{
    /// <summary>The default: as fast as the screen refreshes, no faster (no tearing, no wasted heat).</summary>
    VSync = 0,
    Thirty = 1,
    Sixty = 2,
    OneTwenty = 3,
    /// <summary>As fast as the machine can.</summary>
    Unlimited = 4,
}

public static class GameSettings
{
    const string Prefix = "FixitFidget.Settings.";
    const string MasterKey = Prefix + "Master", MusicKey = Prefix + "Music", EffectsKey = Prefix + "Effects",
        LookKey = Prefix + "Look", PadLookKey = Prefix + "PadLook", InvertKey = Prefix + "InvertY";

    /// <summary>Where SwapBenchSticks is kept (0 or 1), and where DayIntro is kept (DayIntroMode as an int).</summary>
    public const string SwapBenchSticksKey = Prefix + "SwapBenchSticks", DayIntroKey = Prefix + "DayIntro";
    /// <summary>Where Vibration is kept (0 or 1).</summary>
    public const string VibrationKey = Prefix + "Vibration";
    /// <summary>Where DyslexiaText is kept (0 or 1).</summary>
    public const string DyslexiaTextKey = Prefix + "DyslexiaText";
    /// <summary>Where UiSize is kept (UiSizeMode as an int).</summary>
    public const string UiSizeKey = Prefix + "UiSize";
    /// <summary>16 Nov 2026: where the display's and the new sound's settings are kept.</summary>
    public const string WindowKey = Prefix + "Window", FullScreenWidthKey = Prefix + "FullScreenWidth", FullScreenHeightKey = Prefix + "FullScreenHeight",
        WindowWidthKey = Prefix + "WindowWidth", WindowHeightKey = Prefix + "WindowHeight", FrameRateKey = Prefix + "FrameRate",
        FieldOfViewKey = Prefix + "FieldOfView", AmbienceKey = Prefix + "Ambience", PauseInBackgroundKey = Prefix + "PauseInBackground";

    /// <summary>The walking first-person camera's field of view, up and down in degrees (the scene's lens is 65).</summary>
    public const float FieldOfViewMin = 50f, FieldOfViewMax = 80f, FieldOfViewDefault = 65f;

    /// <summary>The smallest picture the Resolution row offers (the HUD's floor is measured at 1080p; under 720 it can't be read).</summary>
    public const int SmallestWidth = 1280, SmallestHeight = 720;

    /// <summary>The ranges the sliders cover.</summary>
    public const float LookMin = .25f, LookMax = 3f, PadLookMin = .5f, PadLookMax = 2f;

    static float? master, music, effects, look, padLook;
    static bool? invert, swapSticks, vibration, dyslexiaText;
    static DayIntroMode? dayIntro;
    static UiSizeMode? uiSize;
    static float? ambience, fieldOfView, fieldOfViewForNow;
    static bool? pauseInBackground;
    static WindowChoice? window;
    static FrameRateChoice? frameRate;
    static bool focused = true;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() => Reload();

    /// <summary>
    /// Forgets what was read, so each setting is read again from where it's kept (PlayerPrefs) the next time it's asked
    /// for (the aim help's switch and strength too: AimAssist keeps its own). A new Play session does this by itself; the
    /// checks call it to see a setting read back as it was kept.
    /// </summary>
    public static void Reload()
    {
        master = music = effects = look = padLook = null;
        invert = swapSticks = vibration = dyslexiaText = null;
        dayIntro = null;
        uiSize = null;
        ambience = fieldOfView = null;
        pauseInBackground = null;
        window = null;
        frameRate = null;
        AimAssist.Reload();
    }

    /// <summary>
    /// Set once per machine when the aim help was put back on (19 Oct 2026). A lab interrupted on 15 Oct left his Mac's
    /// aim help off, and his girlfriend's playtest ran without it until he turned it on ("Better? Yeah."). On the first
    /// launch after this the help goes on (at its kept strength: Light unless Strong was chosen) and the key is written; a
    /// player who turns it off afterwards keeps it off.
    /// </summary>
    public const string AimHelpResetKey = "FixitFidget.AimHelp.Reset19Oct";

    // The master volume is the listener's, so it's set as the game starts; the one-time aim help reset runs here too. 16 Nov 2026:
    // the window, its size and the frame rate too (the window before the first scene, so a built game opens the way it was left),
    // and the listener follows the focus (Sound in the background). A lab session is left as the editor has it (the note at the top).
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void ApplyScreenOnLaunch()
    {
        ApplyScreen();
        ApplyFrameRate();
        ApplyRunInBackground();
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void ApplyOnLaunch()
    {
        focused = Application.isFocused;
        Application.focusChanged -= FocusChanged;
        Application.focusChanged += FocusChanged;
        ApplyListenerVolume();
        ApplyFrameRate();   // again: a quality level carries its own V-sync, and the quality is set before the first scene too
        ResetAimHelpOnce();
    }

    /// <summary>The one-time reset (see AimHelpResetKey); true when it ran now.</summary>
    public static bool ResetAimHelpOnce()
    {
        if (PlayerPrefs.HasKey(AimHelpResetKey)) return false;
        AimAssist.Enabled = true;
        PlayerPrefs.SetInt(AimHelpResetKey, 1);
        PlayerPrefs.Save();
        Debug.Log("[Settings] Aim help put back on, once (19 Oct 2026; a lab had left it off). Settings › CONTROLS turns it off again.");
        return true;
    }

    static float Get(ref float? cache, string key, float fallback, float min, float max)
    {
        cache ??= Mathf.Clamp(PlayerPrefs.GetFloat(key, fallback), min, max);
        return cache.Value;
    }

    static void Set(ref float? cache, string key, float value, float min, float max)
    {
        cache = Mathf.Clamp(value, min, max);
        PlayerPrefs.SetFloat(key, cache.Value);
    }

    static bool GetSwitch(ref bool? cache, string key, bool fallback)
    {
        cache ??= PlayerPrefs.GetInt(key, fallback ? 1 : 0) == 1;
        return cache.Value;
    }

    static void SetSwitch(ref bool? cache, string key, bool value)
    {
        cache = value;
        PlayerPrefs.SetInt(key, value ? 1 : 0);
    }

    // ------------------------------------------------------------------ sound

    /// <summary>The whole game's volume, 0-1 (the listener's; silent while another window is in front unless Sound in the background).</summary>
    public static float Master
    {
        get => Get(ref master, MasterKey, 1f, 0f, 1f);
        set { Set(ref master, MasterKey, value, 0f, 1f); ApplyListenerVolume(); }
    }

    /// <summary>The music bus, 0-1.</summary>
    public static float Music
    {
        get => Get(ref music, MusicKey, .8f, 0f, 1f);
        set => Set(ref music, MusicKey, value, 0f, 1f);
    }

    /// <summary>Everything else the sound bank plays but the ambience, 0-1: the world's sounds, Ace's, the screens'.</summary>
    public static float Effects
    {
        get => Get(ref effects, EffectsKey, 1f, 0f, 1f);
        set => Set(ref effects, EffectsKey, value, 0f, 1f);
    }

    /// <summary>16 Nov 2026: the beds under everything, 0-1: the café's room, the street, the night (SoundBus.Ambience and Outside).</summary>
    public static float Ambience
    {
        get => Get(ref ambience, AmbienceKey, 1f, 0f, 1f);
        set => Set(ref ambience, AmbienceKey, value, 0f, 1f);
    }

    /// <summary>What a bus's sounds are scaled by (the master is the listener's, on top).</summary>
    public static float BusVolume(SoundBus bus) =>
        bus == SoundBus.Music ? Music : bus == SoundBus.Ambience || bus == SoundBus.Outside ? Ambience : Effects;

    /// <summary>
    /// 16 Nov 2026: when another window comes in front, the game waits, silent, until the player is back (on, the default: 7 of the 11
    /// hits the review could tell fall silent; Stardew Valley's "Pause when game window is inactive", Spiritfarer's Run In Background).
    /// Off: it keeps running and sounding behind the other window. In a built game this is Unity's Run In Background, turned over; the
    /// editor keeps its own (the lab queue turns it on for a run, so a lab never waits or falls silent).
    /// </summary>
    public static bool PauseInBackground
    {
        get => GetSwitch(ref pauseInBackground, PauseInBackgroundKey, true);
        set
        {
            SetSwitch(ref pauseInBackground, PauseInBackgroundKey, value);
            ApplyRunInBackground();
            ApplyListenerVolume();
        }
    }

    // A built game runs behind another window only when the player asks; the editor's (and the lab queue's) own setting is left alone.
    static void ApplyRunInBackground()
    {
        if (Application.isEditor) return;
        Application.runInBackground = !PauseInBackground;
    }

    /// <summary>The listener's volume as the settings and the focus have it now: silent only while another window is in front and the
    /// game isn't running behind it (never in a café lab session).</summary>
    public static float ListenerVolume => Master * (focused || Application.runInBackground || CafeLab.Active ? 1f : 0f);

    static void ApplyListenerVolume() => AudioListener.volume = ListenerVolume;

    static void FocusChanged(bool has)
    {
        focused = has;
        ApplyListenerVolume();
    }

    // ------------------------------------------------------------------ controls

    /// <summary>The mouse's look speed, a multiplier on the view's own (1: as it was).</summary>
    public static float LookScale
    {
        get => Get(ref look, LookKey, 1f, LookMin, LookMax);
        set => Set(ref look, LookKey, value, LookMin, LookMax);
    }

    /// <summary>The right stick's look speed, a multiplier on the view's own (1: as it was).</summary>
    public static float PadLookScale
    {
        get => Get(ref padLook, PadLookKey, 1f, PadLookMin, PadLookMax);
        set => Set(ref padLook, PadLookKey, value, PadLookMin, PadLookMax);
    }

    /// <summary>Looking up and down turned over, for the mouse and the stick alike.</summary>
    public static bool InvertY
    {
        get => GetSwitch(ref invert, InvertKey, false);
        set => SetSwitch(ref invert, InvertKey, value);
    }

    /// <summary>1, or -1 when Y is inverted: what a look's up-and-down is multiplied by.</summary>
    public static float YSign => InvertY ? -1f : 1f;

    /// <summary>The aim help on a pad (AimAssist's own saved switch; on by default, and put back on once on 19 Oct: AimHelpResetKey).
    /// On is the strength AimLevel shows; turning it on here brings back the strength it had.</summary>
    public static bool AimHelp
    {
        get => AimAssist.Enabled;
        set => AimAssist.Enabled = value;
    }

    /// <summary>
    /// The aim help as the phone's row offers it (23 Oct 2026, his note: "helpful, but not so overpowering that it's like fighting
    /// me"): Off, Light (the default, and what "on" was before) or Strong (the 7 Oct numbers, without the fighting). Kept by
    /// AimAssist: the switch under its old key, whose meaning stays (on is Light for every machine that had it on), and the
    /// strength under AimAssist.StrengthKey. Off keeps the strength, so turning the help on again brings it back.
    /// </summary>
    public static AimHelpLevel AimLevel
    {
        get => AimAssist.Level;
        set => AimAssist.Level = value;
    }

    /// <summary>The walk's help on a pad (PlayerMovement's own saved switch; on when there's no Ace to ask).</summary>
    public static bool MovementHelp
    {
        get
        {
            PlayerMovement walk = Object.FindAnyObjectByType<PlayerMovement>();
            return walk != null ? walk.MovementAssist : PlayerPrefs.GetInt(PlayerMovement.AssistPrefKey, 1) == 1;
        }
        set
        {
            PlayerMovement walk = Object.FindAnyObjectByType<PlayerMovement>();
            if (walk != null) walk.MovementAssist = value;
            else PlayerPrefs.SetInt(PlayerMovement.AssistPrefKey, value ? 1 : 0);
        }
    }

    /// <summary>
    /// At the bench only: the left stick moves the hand and the right stick turns the device (the other way round from
    /// the default). Off unless the player turns it on (Settings › CONTROLS, "Swap the sticks at the bench").
    /// </summary>
    public static bool SwapBenchSticks
    {
        get => GetSwitch(ref swapSticks, SwapBenchSticksKey, false);
        set => SetSwitch(ref swapSticks, SwapBenchSticksKey, value);
    }

    /// <summary>
    /// The pad's rumble at the bench (the forgiving bench, 14 Oct 2026: "feel the impact", his decision 4: the rub under the
    /// cloth and brush, a pulse when a screw comes free, a cover pops, a part snaps in, a spot comes clean). On unless the
    /// player turns it off (Settings › CONTROLS, "Vibration"; UI/UX places the row). Read by BenchFeel.
    /// </summary>
    public static bool Vibration
    {
        get => GetSwitch(ref vibration, VibrationKey, true);
        set
        {
            SetSwitch(ref vibration, VibrationKey, value);
            if (!value) PadInput.StopRumble();
        }
    }

    // ------------------------------------------------------------------ mornings

    /// <summary>How the day intro plays each morning: Full (the default), Short (just the title) or Off (Settings › MORNINGS).</summary>
    public static DayIntroMode DayIntro
    {
        get
        {
            dayIntro ??= Known(PlayerPrefs.GetInt(DayIntroKey, (int)DayIntroMode.Full));
            return dayIntro.Value;
        }
        set
        {
            dayIntro = Known((int)value);
            PlayerPrefs.SetInt(DayIntroKey, (int)dayIntro.Value);
        }
    }

    // A kept number the game knows as a mode, or Full: a stray value never leaves the mornings in a state with no name.
    static DayIntroMode Known(int kept) =>
        kept >= (int)DayIntroMode.Full && kept <= (int)DayIntroMode.Off ? (DayIntroMode)kept : DayIntroMode.Full;

    // ------------------------------------------------------------------ reading

    /// <summary>
    /// Dyslexia-friendly text (7 Nov 2026, Round 5; his D8 A, and Overcooked! All You Can Eat's "dyslexia-friendly text for all
    /// dialogue boxes"): every line of dialogue in the reading set (UiSkin.Reading: Open Sans, the BDA guide's letter, word and
    /// line spacing). Off unless the player turns it on (Settings › Reading); a line already up changes with it.
    /// </summary>
    public static bool DyslexiaText
    {
        get => GetSwitch(ref dyslexiaText, DyslexiaTextKey, false);
        set => SetSwitch(ref dyslexiaText, DyslexiaTextKey, value);
    }

    /// <summary>The checks: the reading set on or off for this session only, nothing written (15 Nov 2026: the plates lab measures
    /// in the skin's lettering whatever the player chose, and a lab that stops halfway never leaves the player's choice changed).</summary>
    public static void DyslexiaTextForNow(bool on) => dyslexiaText = on;

    // ------------------------------------------------------------------ the screen

    /// <summary>
    /// How big the HUD is drawn: Small, Medium (the default) or Large, the size before 15 Nov 2026 (Settings › Picture). The
    /// HUD's canvases take it at once (UiSkin.ApplyUiScale); a number the game doesn't know reads as Medium.
    /// </summary>
    public static UiSizeMode UiSize
    {
        get
        {
            uiSize ??= KnownSize(PlayerPrefs.GetInt(UiSizeKey, (int)UiSizeMode.Medium));
            return uiSize.Value;
        }
        set
        {
            uiSize = KnownSize((int)value);
            PlayerPrefs.SetInt(UiSizeKey, (int)uiSize.Value);
            UiSkin.ApplyUiScale();
        }
    }

    /// <summary>The checks: the size for this session only, nothing written (so a lab never changes what the player chose).</summary>
    public static void UiSizeForNow(UiSizeMode size)
    {
        uiSize = KnownSize((int)size);
        UiSkin.ApplyUiScale();
    }

    static UiSizeMode KnownSize(int kept) =>
        kept >= (int)UiSizeMode.Small && kept <= (int)UiSizeMode.Large ? (UiSizeMode)kept : UiSizeMode.Medium;

    // ------------------------------------------------------------------ picture

    /// <summary>The quality preset's name (Low, Medium, High).</summary>
    public static string Quality
    {
        get => QualityPreset.Current;
        set => QualityPreset.Set(value, remember: true);
    }

    // ------------------------------------------------------------------ display (16 Nov 2026; the note at the top)

    /// <summary>Full screen (borderless; the default) or Windowed. Acts in a built game; the editor's Game view keeps its own.</summary>
    public static WindowChoice Window
    {
        get
        {
            window ??= PlayerPrefs.GetInt(WindowKey, (int)WindowChoice.FullScreen) == (int)WindowChoice.Windowed
                ? WindowChoice.Windowed : WindowChoice.FullScreen;
            return window.Value;
        }
        set
        {
            window = value == WindowChoice.Windowed ? WindowChoice.Windowed : WindowChoice.FullScreen;
            PlayerPrefs.SetInt(WindowKey, (int)window.Value);
            ApplyScreen();
        }
    }

    /// <summary>The whole screen's own size in pixels (the display's native resolution).</summary>
    public static Vector2Int ScreenSize
    {
        get
        {
            Display display = Display.main;
            int w = display != null && display.systemWidth > 0 ? display.systemWidth : Screen.currentResolution.width;
            int h = display != null && display.systemHeight > 0 ? display.systemHeight : Screen.currentResolution.height;
            return new Vector2Int(Mathf.Max(1, w), Mathf.Max(1, h));
        }
    }

    /// <summary>
    /// The picture's size for the window in force: full screen keeps its own (the screen's own unless the player picked another), the
    /// window its own (the largest 16:9 size inside 80% of the screen unless the player picked another that fits). Setting it keeps it
    /// for that window only.
    /// </summary>
    public static Vector2Int Resolution
    {
        get => Window == WindowChoice.Windowed ? WindowSize(ScreenSize) : FullScreenSize(ScreenSize);
        set
        {
            bool windowed = Window == WindowChoice.Windowed;
            PlayerPrefs.SetInt(windowed ? WindowWidthKey : FullScreenWidthKey, value.x);
            PlayerPrefs.SetInt(windowed ? WindowHeightKey : FullScreenHeightKey, value.y);
            ApplyScreen();
        }
    }

    static Vector2Int FullScreenSize(Vector2Int screen)
    {
        var kept = new Vector2Int(PlayerPrefs.GetInt(FullScreenWidthKey, 0), PlayerPrefs.GetInt(FullScreenHeightKey, 0));
        return kept.x >= SmallestWidth && kept.y >= SmallestHeight && kept.x <= screen.x && kept.y <= screen.y ? kept : screen;
    }

    static Vector2Int WindowSize(Vector2Int screen)
    {
        var kept = new Vector2Int(PlayerPrefs.GetInt(WindowWidthKey, 0), PlayerPrefs.GetInt(WindowHeightKey, 0));
        return FitsInAWindow(kept, screen) ? kept : WindowedFit(screen);
    }

    /// <summary>A window this size can be seen whole on this screen, its title bar too: smaller than the screen both ways.</summary>
    public static bool FitsInAWindow(Vector2Int size, Vector2Int screen) =>
        size.x >= SmallestWidth / 2 && size.y >= SmallestHeight / 2 && size.x < screen.x && size.y < screen.y;

    /// <summary>
    /// The window a first switch to Windowed opens at: the largest 16:9 size inside 80% of the screen each way (1920 x 1080 gives
    /// 1536 x 864; 2560 x 1440 gives 2048 x 1152; a Steam Deck's 1280 x 800 gives 1024 x 576). Pure (the rule checks).
    /// </summary>
    public static Vector2Int WindowedFit(Vector2Int screen)
    {
        int w = Mathf.FloorToInt(screen.x * .8f), h = Mathf.FloorToInt(screen.y * .8f);
        if (w * 9 > h * 16) w = h * 16 / 9;
        else h = w * 9 / 16;
        return new Vector2Int(Mathf.Max(2, w - w % 2), Mathf.Max(2, h - h % 2));
    }

    /// <summary>
    /// The sizes the Resolution row steps through for the window in force, smallest first: the screen's own modes (one each, 1280 x
    /// 720 or more), every one the screen holds whole; for a window only those smaller than the screen, and the 80% fit. The editor
    /// knows one mode only, so there it is the screen's own size alone.
    /// </summary>
    public static Vector2Int[] ResolutionChoices()
    {
        Vector2Int screen = ScreenSize;
        bool windowed = Window == WindowChoice.Windowed;
        var sizes = new List<Vector2Int>();
        foreach (UnityEngine.Resolution mode in Screen.resolutions)
        {
            var size = new Vector2Int(mode.width, mode.height);
            bool fits = windowed ? FitsInAWindow(size, screen) : size.x <= screen.x && size.y <= screen.y;
            if (size.x >= SmallestWidth && size.y >= SmallestHeight && fits && !sizes.Contains(size)) sizes.Add(size);
        }
        Vector2Int own = windowed ? WindowedFit(screen) : screen;
        if (!sizes.Contains(own)) sizes.Add(own);
        Vector2Int current = Resolution;
        if (!sizes.Contains(current)) sizes.Add(current);
        sizes.Sort((a, b) => a.x != b.x ? a.x.CompareTo(b.x) : a.y.CompareTo(b.y));
        return sizes.ToArray();
    }

    /// <summary>"1920 × 1080".</summary>
    public static string SizeWords(Vector2Int size) => $"{size.x} × {size.y}";

    /// <summary>
    /// The window and its size as the settings have them, in a built game (the editor's Game view keeps its own); nothing happens when
    /// the screen is already so (no flash on launch).
    /// </summary>
    public static void ApplyScreen()
    {
        if (Application.isEditor) return;
        Vector2Int size = Resolution;
        FullScreenMode mode = Window == WindowChoice.Windowed ? FullScreenMode.Windowed : FullScreenMode.FullScreenWindow;
        if (Screen.fullScreenMode == mode && Screen.width == size.x && Screen.height == size.y) return;
        Screen.SetResolution(size.x, size.y, mode);
    }

    /// <summary>V-sync (the default), 30, 60, 120 or Unlimited.</summary>
    public static FrameRateChoice FrameRate
    {
        get
        {
            frameRate ??= KnownRate(PlayerPrefs.GetInt(FrameRateKey, (int)FrameRateChoice.VSync));
            return frameRate.Value;
        }
        set
        {
            frameRate = KnownRate((int)value);
            PlayerPrefs.SetInt(FrameRateKey, (int)frameRate.Value);
            ApplyFrameRate();
        }
    }

    static FrameRateChoice KnownRate(int kept) =>
        kept >= (int)FrameRateChoice.VSync && kept <= (int)FrameRateChoice.Unlimited ? (FrameRateChoice)kept : FrameRateChoice.VSync;

    /// <summary>What a choice asks of Unity: the V-sync count and the target frame rate (-1: none). Pure (the rule checks).</summary>
    public static (int vSync, int target) FrameRateNumbers(FrameRateChoice choice) => choice switch
    {
        FrameRateChoice.Thirty => (0, 30),
        FrameRateChoice.Sixty => (0, 60),
        FrameRateChoice.OneTwenty => (0, 120),
        FrameRateChoice.Unlimited => (0, -1),
        _ => (1, -1),
    };

    /// <summary>The words for a choice on the row: "V-sync", "30 fps", "60 fps", "120 fps", "Unlimited".</summary>
    public static string FrameRateWords(FrameRateChoice choice) => choice switch
    {
        FrameRateChoice.Thirty => "30 fps",
        FrameRateChoice.Sixty => "60 fps",
        FrameRateChoice.OneTwenty => "120 fps",
        FrameRateChoice.Unlimited => "Unlimited",
        _ => "V-sync",
    };

    /// <summary>
    /// The frame rate as the setting has it (QualityPreset calls it again after a level change: each level carries its own V-sync).
    /// Not in a lab session: a lab runs at the editor's own rate whatever the player chose.
    /// </summary>
    public static void ApplyFrameRate()
    {
        if (CafeLab.Active) return;
        (int vSync, int target) = FrameRateNumbers(FrameRate);
        QualitySettings.vSyncCount = vSync;
        Application.targetFrameRate = target;
    }

    /// <summary>
    /// The walking first-person camera's field of view, up and down in degrees (50-80; the scene's 65 the default). Only that camera:
    /// the talk, the bench, the counter, the inspect, the drink station and the title keep their own framing (CafeViewMode).
    /// </summary>
    public static float FieldOfView
    {
        get => Get(ref fieldOfView, FieldOfViewKey, FieldOfViewDefault, FieldOfViewMin, FieldOfViewMax);
        set
        {
            Set(ref fieldOfView, FieldOfViewKey, Mathf.Round(value), FieldOfViewMin, FieldOfViewMax);
            CafeViewMode.ApplyFieldOfViewEverywhere();
        }
    }

    /// <summary>The checks: a field of view for this session only, nothing written; null gives the lens back to the setting.</summary>
    public static void FieldOfViewForNow(float? degrees)
    {
        fieldOfViewForNow = degrees.HasValue ? (float?)Mathf.Clamp(degrees.Value, FieldOfViewMin, FieldOfViewMax) : null;
        CafeViewMode.ApplyFieldOfViewEverywhere();
    }

    /// <summary>The lens the walking view takes: a check's own when one asked, none in any other lab session (the scene's own stays),
    /// else the player's.</summary>
    public static float? FieldOfViewInForce => fieldOfViewForNow ?? (CafeLab.Active ? (float?)null : FieldOfView);

    /// <summary>"65°".</summary>
    public static string Degrees(float value) => Mathf.RoundToInt(value) + "°";

    // ------------------------------------------------------------------ back to defaults (16 Nov 2026)

    /// <summary>Every key the Settings page keeps under FixitFidget.Settings (the aim help, the walk's help and the quality keep their
    /// own: ResetAll puts those back by their own setters). The rule checks hold every key of this class to it.</summary>
    public static readonly string[] AllKeys =
    {
        MasterKey, MusicKey, EffectsKey, AmbienceKey, PauseInBackgroundKey, LookKey, PadLookKey, InvertKey, SwapBenchSticksKey, VibrationKey,
        DayIntroKey, DyslexiaTextKey, UiSizeKey, WindowKey, FullScreenWidthKey, FullScreenHeightKey, WindowWidthKey, WindowHeightKey,
        FrameRateKey, FieldOfViewKey,
    };

    /// <summary>
    /// Back to defaults: every setting on the page as the game came, at once (the volumes, the HUD's size, the window and its size, the
    /// frame rate, the field of view), the aim help at Light, the walk's help on, the quality the machine's own guess. The one-time aim
    /// help reset's mark stays (AimHelpResetKey). Written to disk.
    /// </summary>
    public static void ResetAll()
    {
        foreach (string key in AllKeys) PlayerPrefs.DeleteKey(key);
        Reload();
        AimLevel = AimHelpLevel.Light;
        MovementHelp = true;
        PlayerPrefs.DeleteKey(QualityPreset.PrefKey);
        QualityPreset.Set(QualityPreset.Suggested(), remember: false);
        ApplyRunInBackground();
        ApplyListenerVolume();
        UiSkin.ApplyUiScale();
        ApplyScreen();
        ApplyFrameRate();
        CafeViewMode.ApplyFieldOfViewEverywhere();
        PlayerPrefs.Save();
    }

    /// <summary>
    /// Writes what changed to disk (the phone does it as it closes). Every setting above is put in PlayerPrefs the moment
    /// it changes (the bench's sticks and the morning too), so this one call covers them all.
    /// </summary>
    public static void Save() => PlayerPrefs.Save();

    /// <summary>Everything as it stands (reports).</summary>
    public static string Describe() =>
        $"Settings: master {Master:0.00}, music {Music:0.00}, effects {Effects:0.00}; look x{LookScale:0.00}, pad look x{PadLookScale:0.00}, " +
        $"invert Y {(InvertY ? "on" : "off")}, aim help {AimLevel}, movement help {(MovementHelp ? "on" : "off")}, " +
        $"swap the sticks at the bench {(SwapBenchSticks ? "on" : "off")}, vibration {(Vibration ? "on" : "off")}; the morning {DayIntro}; " +
        $"dyslexia-friendly text {(DyslexiaText ? "on" : "off")}; UI size {UiSize}; quality {Quality}; ambience {Ambience:0.00}, pause in the " +
        $"background {(PauseInBackground ? "on" : "off")}; window {Window} at {SizeWords(Resolution)}, frame rate {FrameRateWords(FrameRate)}, " +
        $"field of view {Degrees(FieldOfView)}.";
}
