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

    /// <summary>The ranges the sliders cover.</summary>
    public const float LookMin = .25f, LookMax = 3f, PadLookMin = .5f, PadLookMax = 2f;

    static float? master, music, effects, look, padLook;
    static bool? invert, swapSticks, vibration, dyslexiaText;
    static DayIntroMode? dayIntro;
    static UiSizeMode? uiSize;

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
        AimAssist.Reload();
    }

    /// <summary>
    /// Set once per machine when the aim help was put back on (19 Oct 2026). A lab interrupted on 15 Oct left his Mac's
    /// aim help off, and his girlfriend's playtest ran without it until he turned it on ("Better? Yeah."). On the first
    /// launch after this the help goes on (at its kept strength: Light unless Strong was chosen) and the key is written; a
    /// player who turns it off afterwards keeps it off.
    /// </summary>
    public const string AimHelpResetKey = "FixitFidget.AimHelp.Reset19Oct";

    // The master volume is the listener's, so it's set as the game starts; the one-time aim help reset runs here too.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void ApplyOnLaunch()
    {
        AudioListener.volume = Master;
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

    /// <summary>The whole game's volume, 0-1 (the listener's).</summary>
    public static float Master
    {
        get => Get(ref master, MasterKey, 1f, 0f, 1f);
        set { Set(ref master, MasterKey, value, 0f, 1f); AudioListener.volume = master.Value; }
    }

    /// <summary>The music bus, 0-1.</summary>
    public static float Music
    {
        get => Get(ref music, MusicKey, .8f, 0f, 1f);
        set => Set(ref music, MusicKey, value, 0f, 1f);
    }

    /// <summary>Everything else the sound bank plays, 0-1.</summary>
    public static float Effects
    {
        get => Get(ref effects, EffectsKey, 1f, 0f, 1f);
        set => Set(ref effects, EffectsKey, value, 0f, 1f);
    }

    /// <summary>What a bus's sounds are scaled by (the master is the listener's, on top).</summary>
    public static float BusVolume(SoundBus bus) => bus == SoundBus.Music ? Music : Effects;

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
        $"dyslexia-friendly text {(DyslexiaText ? "on" : "off")}; UI size {UiSize}; quality {Quality}.";
}
