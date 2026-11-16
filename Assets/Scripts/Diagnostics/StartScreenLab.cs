using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEngine;
using UnityEngine.InputSystem.LowLevel;

// ---------------------------------------------------------------------------
// THE START SCREEN - PLAY CHECK (26 Oct 2026; review24 spec S, "The lab". The pan: 7 Nov 2026, Round 5, his D7 A)
//
//   Fixit Fidget › Start screen › Lab - The start screen (drives itself)   (StartScreenSteps writes the lab save and starts it)
//
// A lab session in the lab's own save (playtest-cafe-lab.json; his playtest save is never read or written), the autopilot off,
// the morning's intro forced on, and the start screen asked for by its lab key (TitleScreen.ShouldShow lets it show in this
// lab session and no other). One Play session, three titles:
//
//   1. WITH A SAVE (a lab save on Day 3 with 2 stars). Black first, silent; then THE PAN: it opens high over the district (over
//      40 m up), the café live under it (time scale 1 all the way, people on the street and in the café moving), and it settles
//      on the player's own overhead (its bearing within the sway, its tilt and its lens) after PanSeconds of real frames, never
//      cut short; then the logo slams in and the menu comes: Continue, New Game, Settings, Credits, Quit, the first selected
//      the moment it appears, Continue's sub-line "Day 3 · Known on the street". Ace faces the room (the head of the queue).
//      Nothing reaches the disk; no customer comes to the counter; the clock holds; the takings as loaded. Settled, the view
//      sways a few degrees and no more. SETTINGS FROM THE TITLE: the phone's Settings alone, with the Reading row (the
//      dyslexia-friendly text) and without its Leaving card or the day's tiles: Quit is the title's own, the last slab
//      (his N005 "why can I quit from the settings?"); Back returns to the menu. The title's own music (Builder H's checks).
//      Continue dives into the day: its morning says nothing about "Saved" (nothing was saved; the save was loaded).
//   2. THE FIRST START (the lab's save taken away). A forced 5 s frame while the screen is still black (his first Play after a
//      pull, N001): it stays black and silent through it and comes up only after it. Then a second forced 5 s frame in the
//      middle of the pan: the pan still plays its whole length in real frames afterwards (the stall counts a tenth of a second).
//      The café under it is the new game's own (half-finished: CafeLayout's NewGame), not a glimpse of a full one. The menu
//      without Continue, New Game selected. NEW GAME: a short cut to black (no rewind card: his N008), the music down with it,
//      and Day 1 opens on its morning ("Monday · Day 1") in the café the title stood over; no "Saved" (nothing saved yet).
//      By day the pause phone's Settings still ends with Quit, its last row.
//   3. THE SKIP (the title asked for once more): a press during the pan eases the view to its settle at once, and the logo
//      and menu come; the press doesn't also choose anything.
// Words: every photo of the title measures its own words (ReviewScreen, as every lab photo does); the title's own texts
// (TitleMenuUI's) must have no S1 or S2, none under 22 px, contrast 4.5 or more where the background is known and the text
// has no outline, and every one inside the screen.
//
// THE FIRST START (playtest 1 Nov 2026, N001 "It just took forever to load", N002 "Ace is not even looking at the customers").
// His first Play after pulling spent seconds in its first frames, and the rush and the fade were counted in raw real time, so
// both were spent while the picture was stuck. This lab ran in a warmed-up editor and never saw it: it forces the stalls.
//
// THE TITLE'S OWN SOUND (playtest 6 Nov 2026, M01: "the title card... has to have its own separate audio. It has to have music in
// the background... we don't need to hear the little sounds and beeps on the menu screen"; Round 3, Builder H). Measured, not
// read from flags: once the menu is up, the title's music is the scene's clip (Start screen 2), playing and looping at its
// level, and heard (its source's own output, and through the ears: the listener's output, past the mixer's Music group and the
// master); every other source is muted, the menu's ticks from the D-pad included; and through the ears, with the music held for a
// second, the room is silent. The music is silent while the screen is held black and comes up with the picture, under the pan.
// Settings' music volume moves it live. Continue's dive and New Game's cut take it down to silence on the black, and in the day
// after each, the title's music is gone and none of the café's sources is muted. A machine whose music volume is at 0 has it
// set to the default for the run and put back after.
//
// Report and photos: Logs/StartScreen/check-<time>/. Its last line: "[Start screen check] All N checks passed." or
// "[Start screen check] N of M checks FAILED. <folder>". The lab's object outlives the scene's reloads (DontDestroyOnLoad).
// ---------------------------------------------------------------------------
public sealed class StartScreenLab : PlayLab
{
    public const string PendingKey = "FixitFidget.StartScreen.Check";
    public const int LabDay = 3, LabStars = 2, LabReputation = 40, LabMoney = 240;
    /// <summary>The forced slow frame (playtest 1 Nov: his first Play after a pull), seconds.</summary>
    public const float StallSeconds = 5f;
    /// <summary>Ace faces the head of the queue within this many degrees (body and capsule).</summary>
    public const float FacingWithin = 15f;

    protected override string Title => "The start screen (the pan down to the café, the first start, the skip) - play check";
    protected override string Tag => "[Start screen check]";
    // 16 Nov 2026 (round 1; the ledger's hole 2): every label in its photos whole and said once, or a FAILED check naming it.
    protected override bool WordsHeldWhole => true;

#if UNITY_EDITOR
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void StartFromTheEditor()
    {
        if (PlayerPrefs.GetInt(PendingKey, 0) == 0) return;
        PlayerPrefs.DeleteKey(PendingKey);
        PlayerPrefs.Save();
        if (!CafeLab.Active)
        {
            Debug.LogWarning("[Start screen check] The check was asked for outside a lab session; it only runs in the lab.");
            return;
        }
        // The settled guests sit in this lab session too (labs skip them unless asked), and the morning's intro plays after
        // Continue and New Game, as in the real game.
        PatronSpawner.ForceOpeningGuests = true;
        DayIntro.ForceOn = true;
        var go = new GameObject("Start screen check (this Play session only)");
        DontDestroyOnLoad(go);
        go.AddComponent<StartScreenLab>().folder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Logs", "StartScreen",
            $"check-{DateTime.Now:yyyy-MM-dd_HHmmss}"));
    }
#endif

    static string LabSavePath => Path.Combine(Application.persistentDataPath, CafeLab.SaveFileName);

    protected override void Restore()
    {
        DayIntro.ForceOn = false;
        PatronSpawner.ForceOpeningGuests = false;
        Time.timeScale = 1f;
        // The title's sound (Builder H): the player's own music volume, as it was before the run.
        if (musicKept >= 0f) GameSettings.Music = musicKept;
        musicKept = -1f;
    }

    protected override IEnumerator Run()
    {
        Check(CafeLab.Active && SaveManagerFile() == CafeLab.SaveFileName,
            $"a lab session on the lab's own save ({CafeLab.SaveFileName}; his playtest save is not used)");
        // The title's sound (Builder H): a music volume of 0 on this machine would hide the music from the checks.
        if (GameSettings.Music < .05f)
        {
            musicKept = GameSettings.Music;
            GameSettings.Music = .8f;
            Note($"Settings' music volume was {musicKept:0.00} on this machine: set to the default 0.80 for the run, put back after");
        }
        yield return WithASave();
        yield return TheFirstStart();
        yield return TheSkip();
    }

    // ------------------------------------------------------------------ 1. with a save: the pan, the menu, Settings, Continue

    IEnumerator WithASave()
    {
        yield return Until(() => TitleScreen.Up && TitleScreen.Current == TitleScreen.Mode.Diorama && TitleScreen.Instance != null
            && TitleScreen.Instance.Laid, 15f, "with a save, the title is up (Continue offered) and the café is laid");
        if (!lastWait) yield break;
        TitleScreen title = TitleScreen.Instance;
        Check(title.HoldingBlack && title.Menu != null && title.Menu.FadeAlpha > .99f && title.MusicFade <= 0f,
            $"while the café is laid the screen is black and silent (fade {(title.Menu != null ? title.Menu.FadeAlpha : -1f):0.00}, music {title.MusicFade:0.00})");
        CheckAceFaces(title, "while black");
        yield return Until(() => title.Panning, 12f, "the picture comes up from black and the pan begins");
        if (!lastWait) yield break;
        Check(title.ShownAt > 0f && title.BlackFrames >= TitleScreen.SteadyFrames,
            $"...once {TitleScreen.SteadyFrames} steady frames had run ({title.BlackFrames} on black)");
        if (title.SteadyGaveUp) Note("the frames never came steadily (the editor still building shaders?): it was shown after the longest wait");

        // High over the district, the café live under it.
        TitleScreen.Framing high = TitleScreen.StartFraming(LabStars);
        Check(title.Tier == TitleScreen.TierFor(LabStars) && title.PanStartHeight > 40f,
            $"the pan opens high over the district: {title.PanStartHeight:0} m up ({high.what}, {high.distance:0} m back at {high.pitch:0}°)");
        yield return Seconds(1.2f);
        float atOne = title.CameraTransform != null ? title.CameraTransform.position.y : 0f;
        yield return Photo("01-pan-high");
        Dictionary<Transform, Vector3> people = PeopleNow();
        yield return Seconds(2f);
        int moving = Moved(people, .3f);
        Check(Mathf.Approximately(Time.timeScale, 1f), $"nothing freezes: time scale {Time.timeScale:0.##} under the pan");
        Check(moving > 0, $"the café and its street are live under the pan: {moving} of {people.Count} people and cars moved 30 cm or more in 2 s");
        float atThree = title.CameraTransform != null ? title.CameraTransform.position.y : 0f;
        Check(atThree < atOne - 5f, $"the view comes down as it drifts ({atOne:0} m up at 1.2 s, {atThree:0} m at 3.2 s)");
        Check(title.Menu != null && title.Menu.SkipShowing && title.Menu.StripText.Contains(ControlHints.Confirm) && title.Menu.StripText.Contains("Skip"),
            $"while it plays the strip says how to skip (\"{Short(title.Menu != null ? title.Menu.StripText : "")}\")");
        Check(title.Menu != null && !title.Menu.MenuShowing && !title.Menu.LogoShowing, "...and neither the logo nor the menu is up yet");
        yield return Photo("02-pan-street");

        yield return Until(() => title.Settled, TitleScreen.PanSeconds + 4f, "the pan settles over the café");
        if (!lastWait) yield break;
        float panReal = title.PanUntil - title.PanFrom;
        Check(!title.PanSkipped && title.PanCounted >= TitleScreen.PanSeconds - .05f && panReal >= TitleScreen.PanSeconds * .9f
              && panReal <= TitleScreen.PanSeconds + 3f && title.PanFrames >= 60,
            $"the pan's length: {panReal:0.0} s in {title.PanFrames} frames ({TitleScreen.PanSeconds:0.0} s asked; it was never cut short)");
        CheckSettle(title, "settled");
        yield return Until(() => title.Menu != null && title.Menu.MenuShowing, 2f, "then the logo, and the menu");
        if (!lastWait) yield break;
        yield return Seconds(.6f);
        TitleMenuUI menu = title.Menu;
        Check(menu.LogoShowing, "the logo is up over the café");
        List<string> items = menu.Items;
        Check(string.Join(",", items) == "Continue,New Game,Settings,Credits,Quit", $"the menu: {string.Join(" · ", items)} (Quit the last)");
        Check(menu.SelectedAtShow == 0, $"the first item is selected the moment the menu appears (slab {menu.SelectedAtShow})");
        string want = $"Day {LabDay} · {ReputationRules.NameOf(LabStars)}";
        Check(menu.ContinueSubLine == want, $"Continue's sub-line reads \"{menu.ContinueSubLine}\" (want \"{want}\")");
        Check(menu.StripText.Contains(ControlHints.Confirm) && menu.StripText.Contains(ControlHints.Back) && !menu.StripText.Contains("["),
            $"the controls strip uses the hints' icons (\"{Short(menu.StripText)}\")");
        CheckAceFaces(title, "settled");
        yield return Photo("03-settled-menu");
        yield return WordCheck("03-settled-menu");

        // Nothing reaches the disk: the save's own writer is asked to write, and refuses.
        FileInfo before = new FileInfo(LabSavePath);
        bool existed = before.Exists;
        long bytes = existed ? before.Length : -1;
        DateTime written = existed ? before.LastWriteTimeUtc : DateTime.MinValue;
        int filesBefore = FilesBeside();
        bool refused = false;
        try
        {
            MethodInfo commit = typeof(SaveManager).GetMethod("Commit", BindingFlags.Instance | BindingFlags.NonPublic);
            refused = commit != null && SaveManager.Instance != null && !(bool)commit.Invoke(SaveManager.Instance, new object[] { SaveManager.Instance.Loaded });
        }
        catch (Exception e) { Note("asking the save to write failed: " + e.Message); }
        Check(existed && refused, "while the title is up the save's own writer refuses (SaveManager.Commit)");

        int moneyAt = ShopEconomy.Instance != null ? ShopEconomy.Instance.Money : -1;
        float clockAt = DayClock.Instance != null ? DayClock.Instance.TimeRemaining : -1f;
        float yawAt = title.OrbitYaw;
        yield return Seconds(3.5f);
        float swayed = Mathf.Abs(Mathf.DeltaAngle(yawAt, title.OrbitYaw));
        CheckSettle(title, "3.5 s later");
        Check(swayed > .1f && swayed <= TitleScreen.SwayDegrees * 2f, $"settled, it sways a little ({swayed:0.0}° in 3.5 s; {TitleScreen.SwayDegrees:0}° either side at most)");
        Check(FindObjectsByType<CustomerBrain>(FindObjectsInactive.Exclude).Length == 0, "no customer comes to the counter");
        Check(DayClock.Instance != null && !DayClock.Instance.enabled && Mathf.Approximately(DayClock.Instance.TimeRemaining, clockAt), "the clock doesn't run");
        Check(ShopEconomy.Instance != null && ShopEconomy.Instance.Money == moneyAt && moneyAt == LabMoney, $"no money changes (${moneyAt})");
        Note($"{FindObjectsByType<PatronBrain>(FindObjectsInactive.Exclude).Length} patrons in the café and coming in");

        // One step down: New Game takes the honey.
        PlugInPad("Start screen check pad");
        yield return PadPress(GamepadButton.DpadDown);
        yield return Seconds(.35f);
        Check(menu.SelectedId == TitleMenuUI.NewGameId, $"the D-pad moves the selection down (now {menu.SelectedId})");
        yield return Photo("04-menu-selected");
        yield return WordCheck("04-menu-selected");

        // Settings from the title: the phone's Settings alone (his N005).
        yield return PadPress(GamepadButton.DpadDown);
        yield return Seconds(.3f);
        Check(menu.SelectedId == TitleMenuUI.SettingsId, $"...and on to Settings (now {menu.SelectedId})");
        yield return PadPress(GamepadButton.South);
        yield return Until(() => PausePhone.Paused && PausePhone.Instance != null && PausePhone.Instance.Phone != null
            && PausePhone.Instance.Phone.Current == RecapPhone.App.Settings, 3f, "Settings opens the phone over the title");
        if (lastWait)
        {
            RecapPhone phone = PausePhone.Instance.Phone;
            yield return Seconds(.6f);
            string settings = phone.ContentText();
            Check(phone.SettingsOnly && phone.DockApps.Count == 0, $"...Settings alone: no tiles of the day on its bar ({phone.DockApps.Count})");
            Check(!settings.Contains("Quit") && !settings.Contains("Leaving"),
                "...and no Quit in it: the title's own Quit is the last slab (his N005, \"why can I quit from the settings?\")");
            // 16 Nov 2026: the page in the usual groups; the dyslexia-friendly text under Accessibility (it was "Reading"), and the
            // display's rows there over the title too, where a first launch sets the window.
            Check(settings.Contains("Accessibility") && settings.Contains("Dyslexia-friendly text") && settings.Contains("Display")
                  && settings.Contains("Resolution") && settings.Contains("Back to defaults"),
                "...with Display (the window, its size), Accessibility's dyslexia-friendly text (his D8 A) and Back to defaults");
            // 16 Nov 2026 (round 1, hole A2; this photo of 15 Nov: the phone cut the logo to "Fix It Fiasc", and two strips of hints
            // showed, the title's "✕ Choose · ○ Back" and the phone's, its "LB / RB Apps" where there are no apps): the logo steps away
            // whole and the title's strip with it; the phone's line is the one strip, offering only what works on its one page.
            string strip = RecapPhone.Plain(menu.StripText).Trim(), hint = RecapPhone.Plain(phone.HintText).Trim();
            Check(menu.InSettings && !menu.LogoShowing && strip.Length == 0,
                $"...the logo steps away whole ({(menu.LogoShowing ? "it is STILL drawn, under the phone" : "not drawn")}) and the title's strip with it ({(strip.Length == 0 ? "gone" : $"still \"{strip}\"")})");
            Check(hint.Contains("Back") && hint.Contains("Press") && !hint.Contains("Apps") && !hint.Contains("Jump"),
                $"...one strip, the phone's, offering only what works here (Back, Press; no Apps, no Jump): \"{hint}\"");
            yield return Photo("05-settings-from-the-title");
            yield return PadPress(GamepadButton.East);
            yield return Until(() => !PausePhone.Paused && menu.MenuShowing, 3f, "Back puts the phone away, the menu again");
            yield return Seconds(.4f);
            Check(menu.SelectedId == TitleMenuUI.SettingsId, $"...Settings still selected ({menu.SelectedId})");
            Check(!menu.InSettings && menu.LogoShowing && menu.StripText.Length > 0,
                $"...and the logo and the title's strip are back with the menu (logo {(menu.LogoShowing ? "up" : "NOT up")}, strip \"{RecapPhone.Plain(menu.StripText).Trim()}\")");
        }
        yield return PadPress(GamepadButton.DpadUp);
        yield return PadPress(GamepadButton.DpadUp);
        yield return Seconds(.3f);
        Check(menu.SelectedId == TitleMenuUI.ContinueId, "...and back up to Continue");

        // Playtest 6 Nov (M01, Builder H): the title's own music, nothing of the café's (the D-pad's ticks just now included),
        // and Settings' music volume moving it.
        yield return TitleSound(title, "settled over the café", true);
        AudioClip titleClip = title.MusicSource != null ? title.MusicSource.clip : null;

        FileInfo after = new FileInfo(LabSavePath);
        Check(after.Exists && after.Length == bytes && after.LastWriteTimeUtc == written && FilesBeside() == filesBefore,
            "no save file was written while the title was up (the lab save's bytes and time, and the folder, as they were)");

        // Continue: the dive, the fade, the reload, the day at its checkpoint.
        int reloads = TitleScreen.Reloads;
        StartCoroutine(WatchTheMusicGo(title));   // Builder H: the music's fade, every frame until the title has gone
        yield return PadPress(GamepadButton.South);
        yield return Until(() => !TitleScreen.Up && TitleScreen.Reloads > reloads && DayClock.Instance != null, 10f, "Continue leaves the title and reloads the scene");
        if (!lastWait) yield break;
        CheckTheMusicWent("Continue's dive");
        yield return Until(() => DayIntro.Playing, 6f, "...the morning's intro plays as now");
        Check(!DayIntro.LastSaidSaved && DayIntro.SavedDay != LabDay,
            "...and it doesn't say \"Saved\": nothing was saved, the save was loaded (it says so only on a day Open Tomorrow just saved)");
        DayIntro.RequestSkip();
        yield return Until(() => !DayIntro.Playing, 15f, "...and gives the day back");
        yield return Seconds(1f);
        float t0 = DayClock.Instance != null ? DayClock.Instance.TimeRemaining : 0f;
        yield return Seconds(1f);
        DayClock clock = DayClock.Instance;
        Check(clock != null && clock.Day == LabDay && clock.enabled && clock.IsOpen && clock.TimeRemaining < t0,
            $"the day is Day {(clock != null ? clock.Day : 0)} at its checkpoint and its clock runs");
        Check(Mathf.Approximately(Time.timeScale, 1f), $"time scale is {Time.timeScale:0.##}");
        Check(SaveManager.Instance != null && SaveManager.Instance.HasSave && ShopEconomy.Instance != null && ShopEconomy.Instance.Money == LabMoney,
            "the save loaded as it was (the takings as saved)");
        Check(!TitleScreen.Up && TitleScreen.Instance != null && !TitleScreen.Instance.enabled, "the title stays away for the rest of the session");
        CafeSoundBack("Day 3, after Continue", titleClip);   // Builder H
        FileInfo still = new FileInfo(LabSavePath);
        Check(still.Exists && still.Length == bytes && still.LastWriteTimeUtc == written, "the lab save is still untouched");
    }

    // ------------------------------------------------------------------ 2. the first start: two stalls, the new game's café, New Game

    IEnumerator TheFirstStart()
    {
        // The lab's own file, and only in its lab session: a first start with no save.
        if (CafeLab.Active && SaveManagerFile() == CafeLab.SaveFileName && File.Exists(LabSavePath)) File.Delete(LabSavePath);
        Check(!File.Exists(LabSavePath), "the lab save is taken away (a first start: no save at all)");
        bool again = false;
#if UNITY_EDITOR
        again = TitleScreen.AgainForLab();
#endif
        Check(again, "the title is asked for once more in this lab session (the scene reloads)");
        if (!again) yield break;
        yield return Until(() => TitleScreen.Up && TitleScreen.Current == TitleScreen.Mode.FirstStart && TitleScreen.Instance != null
            && TitleScreen.Instance.Laid, 15f, "with no save, the title is the first start, and the café is laid");
        if (!lastWait) yield break;
        TitleScreen title = TitleScreen.Instance;

        // A forced slow frame while black (playtest 1 Nov, N001): the moment the café is laid, the editor spends StallSeconds on one
        // frame, as his Mac did on the first Play after a pull (scripts, imports, shaders). The screen must be black through it.
        Check(title.HoldingBlack && title.Menu != null && title.Menu.FadeAlpha > .99f && title.ShownAt < 0f,
            $"as the café is laid the screen is still held black (fade {(title.Menu != null ? title.Menu.FadeAlpha : -1f):0.00})");
        // Playtest 6 Nov (M01, Builder H): black and silent; the music waits for the picture.
        Check(title.MusicFade <= 0f && (title.MusicSource == null || !title.MusicSource.isPlaying || title.MusicSource.volume <= 0f),
            $"...and silent: the title's music waits for the picture (its fade {title.MusicFade:0.00})");
        float stallFrom = Time.realtimeSinceStartup;
        System.Threading.Thread.Sleep(Mathf.RoundToInt(StallSeconds * 1000f));
        float stallEnd = Time.realtimeSinceStartup;
        Note($"a forced slow frame of {stallEnd - stallFrom:0.0} s, as on his first Play after a pull");
        yield return Until(() => title.ShownAt > 0f, 10f, "after the slow frame, the title comes up from black");
        if (!lastWait) yield break;
        Check(title.ShownAt >= stallEnd && title.BlackFrames >= TitleScreen.SteadyFrames,
            $"...only after it, once {TitleScreen.SteadyFrames} steady frames had run ({title.BlackFrames} frames on black; " +
            $"shown {title.ShownAt - stallEnd:0.00} s after the slow frame)");
        if (title.SteadyGaveUp) Note("the frames never came steadily after it (the editor still building shaders?): shown after the longest wait");
        Check(CafeLayout.Instance == null || CafeLayout.Instance.AppliedFrom == CafeLayout.Source.NewGame,
            $"the café under the pan is the new game's own, half-finished ({(CafeLayout.Instance != null ? CafeLayout.Instance.AppliedFrom.ToString() : "no layout")}, " +
            $"{(CafeLayout.Instance != null ? CafeLayout.Instance.Seats : 0)} seats): what Day 1 opens on, not a glimpse of a full one");
        CheckAceFaces(title, "the first start");

        // A second forced slow frame in the middle of the pan: it counts a tenth of a second, and the pan plays on, whole.
        yield return Until(() => title.Panning && title.PanInto >= 2f, 6f, "the pan is two seconds in");
        if (!lastWait) yield break;
        float intoBefore = title.PanInto;
        System.Threading.Thread.Sleep(Mathf.RoundToInt(StallSeconds * 1000f));
        float stalledAt = Time.realtimeSinceStartup;
        yield return Frames(2);
        float jump = title.PanInto - intoBefore;
        Check(jump <= TitleScreen.MaxFrameShare * 2f + .05f, $"a {StallSeconds:0} s frame in the middle of the pan moved it on {jump:0.00} s (a stall can't spend it)");
        // Builder H: the music comes up with the picture and plays under the pan.
        Check(title.MusicSource != null && title.MusicSource.isPlaying && title.MusicFade > .3f,
            $"the title's music plays under the pan (its fade {title.MusicFade:0.00})");
        CafeHushed(title, "under the pan");
        yield return Until(() => title.Settled, TitleScreen.PanSeconds + 6f, "the pan settles over the café");
        if (!lastWait) yield break;
        float afterStall = title.PanUntil - stalledAt;
        Check(title.PanCounted >= TitleScreen.PanSeconds - .05f && afterStall >= (TitleScreen.PanSeconds - intoBefore) * .85f,
            $"...after the whole pan in real frames ({afterStall:0.0} s of it after the stall; {TitleScreen.PanSeconds - intoBefore:0.0} s were left)");
        Check(Mathf.Approximately(Time.timeScale, 1f), "...at time scale 1: nothing froze");
        CheckSettle(title, "the first start, settled");
        yield return Until(() => title.Menu != null && title.Menu.MenuShowing, 3f, "the menu appears");
        yield return Seconds(.7f);
        TitleMenuUI menu = title.Menu;
        Check(string.Join(",", menu.Items) == "New Game,Settings,Credits,Quit", $"...without Continue: {string.Join(" · ", menu.Items)}");
        Check(menu.SelectedAtShow == 0 && menu.SelectedId == TitleMenuUI.NewGameId, "...New Game selected the moment it appears");
        Check(menu.LogoSettled, "the logo has slammed in and settled");
        Check(menu.transform.Find("Screen/Rewind") == null, "no rewind card is made (his N008: \"I don't understand this 'before it got like this'\")");
        yield return Photo("06-first-start-menu");
        yield return WordCheck("06-first-start-menu");
        Check(!File.Exists(LabSavePath), "nothing was saved (no save file)");
        // Playtest 6 Nov (M01, Builder H): settled, the menu up: the music, and nothing of the café's.
        yield return TitleSound(title, "the first start, settled", false);
        AudioClip titleClip = title.MusicSource != null ? title.MusicSource.clip : null;

        // New Game: a short cut to black, then Day 1.
        int reloads = TitleScreen.Reloads;
        PlugInPad("Start screen check pad");
        StartCoroutine(WatchTheMusicGo(title));   // Builder H: the music's fade, every frame until the title has gone
        float pressed = Time.realtimeSinceStartup;
        yield return PadPress(GamepadButton.South);
        yield return Until(() => !TitleScreen.Up && TitleScreen.Reloads > reloads && DayClock.Instance != null, 8f, "New Game cuts to black and the new game begins (the scene reloads)");
        if (!lastWait) yield break;
        float cut = Time.realtimeSinceStartup - pressed;
        Check(cut <= TitleScreen.CutSeconds + 1f, $"...a short cut: {cut:0.00} s from the press to the reload (the rewind and its fade took 2.2 s)");
        CheckTheMusicWent("New Game's cut to black");
        yield return Until(() => DayIntro.Playing, 6f, "Day 1's morning plays (its title: \"" + Weekdays.Label(1) + "\")");
        DayClock clock = DayClock.Instance;
        Check(clock != null && clock.Day == 1, $"it is Day {(clock != null ? clock.Day : 0)}");
        Check(!DayIntro.LastSaidSaved, "...and it doesn't say \"Saved\" (a new game's first day is saved at its first Open Tomorrow)");
        Check(CafeLayout.Instance != null && CafeLayout.Instance.AppliedFrom == CafeLayout.Source.NewGame,
            $"in the half-finished café the title stood over ({(CafeLayout.Instance != null ? CafeLayout.Instance.AppliedFrom.ToString() : "no layout")}, {(CafeLayout.Instance != null ? CafeLayout.Instance.Seats : 0)} seats)");
        DayIntro.RequestSkip();
        yield return Until(() => !DayIntro.Playing, 15f, "...and the morning gives the day back");
        yield return Seconds(1.5f);
        Check(Mathf.Approximately(Time.timeScale, 1f) && DayClock.Instance != null && DayClock.Instance.enabled, $"time scale 1 and the clock on ({Time.timeScale:0.##})");
        // Builder H's read, in the day (7 Nov 2026, runs 1 and 2 on his Mac: read on the frame the reload was asked for, it found
        // the old scene's sources still muted, on their way out with it; Continue's read, after the morning, was right).
        CafeSoundBack("Day 1, after New Game", titleClip);
        yield return Photo("07-day-1");
        Check(!File.Exists(LabSavePath), "still no save file (the game saves at Open Tomorrow)");

        // By day, Quit stays the pause phone's last row (his N177: he left that way on 1 Nov).
        PausePhone pause = PausePhone.Instance;
        bool up = pause != null && pause.Open();
        Check(up, "the pause phone comes up by day");
        if (up && pause.Phone != null)
        {
            pause.Phone.Open(RecapPhone.App.Settings);
            yield return Frames(3);
            string settings = pause.Phone.ContentText();
            int leaving = settings.LastIndexOf("Leaving", StringComparison.Ordinal), quit = settings.LastIndexOf("Quit", StringComparison.Ordinal);
            // (10 Nov 2026, the spine: four tiles by day, the Quests among them.)
            Check(!pause.Phone.SettingsOnly && pause.Phone.DockApps.Count == 4 && leaving >= 0 && quit > leaving,
                $"...its Settings ends with Leaving and Quit, the bar's four tiles under it ({pause.Phone.DockApps.Count})");
            pause.Resume();
            yield return Frames(3);
        }
    }

    // ------------------------------------------------------------------ 3. the skip

    IEnumerator TheSkip()
    {
        bool again = false;
#if UNITY_EDITOR
        again = TitleScreen.AgainForLab();
#endif
        Check(again, "the title once more, for the skip");
        if (!again) yield break;
        yield return Until(() => TitleScreen.Up && TitleScreen.Instance != null && TitleScreen.Instance.Panning, 20f, "its pan begins");
        if (!lastWait) yield break;
        TitleScreen title = TitleScreen.Instance;
        yield return Seconds(1.5f);
        PlugInPad("Start screen check pad");
        float pressed = Time.realtimeSinceStartup;
        yield return PadPress(GamepadButton.South);
        yield return Until(() => title.Settled, TitleScreen.SkipSeconds + 2f, "a press during the pan skips it");
        if (!lastWait) yield break;
        float took = title.PanUntil - pressed;
        Check(title.PanSkipped && title.PanCounted < TitleScreen.PanSeconds - 1f && took <= TitleScreen.SkipSeconds + 1f,
            $"...the view eased to its settle in {took:0.00} s ({title.PanCounted:0.0} s of the pan had played)");
        CheckSettle(title, "after the skip");
        yield return Until(() => title.Menu != null && title.Menu.MenuShowing, 2f, "the logo and the menu come at once");
        yield return Seconds(.5f);
        Check(TitleScreen.Up && title.Menu != null && title.Menu.MenuShowing && !title.Menu.CardShowing,
            "the press that skipped chose nothing (the menu is up, nothing opened)");
        yield return Photo("08-after-the-skip");
    }

    // ------------------------------------------------------------------ helpers

    // The view settled on the player's own overhead: its bearing (within the sway), its tilt, its lens, the café its point.
    void CheckSettle(TitleScreen title, string when)
    {
        CafeViewMode view = FindAnyObjectByType<CafeViewMode>();
        Transform cam = title.CameraTransform;
        if (view == null || cam == null) { Check(false, $"{when}: the overhead and the title's camera are there to compare"); return; }
        Vector3 home = view.OverheadHome;
        float yawOff = Mathf.Abs(Mathf.DeltaAngle(cam.eulerAngles.y, home.x));
        float pitchOff = Mathf.Abs(Mathf.DeltaAngle(cam.eulerAngles.x, Mathf.Clamp(home.y, 30f, 70f)));
        float fov = Camera.main != null ? Camera.main.fieldOfView : 0f;
        float lens = view.isometricCamera != null ? view.isometricCamera.Lens.FieldOfView : fov;
        Check(yawOff <= TitleScreen.SwayDegrees + 1f && pitchOff <= 1f && Mathf.Abs(fov - lens) <= 1.5f,
            $"{when}: on the live overhead (its bearing {yawOff:0.0}° off, its tilt {pitchOff:0.0}°, the lens {fov:0}° for its {lens:0}°)");
    }

    // People and cars that can move: the street's actors, and everyone with a brain in the café.
    static Dictionary<Transform, Vector3> PeopleNow()
    {
        var at = new Dictionary<Transform, Vector3>();
        foreach (StreetLife street in FindObjectsByType<StreetLife>(FindObjectsInactive.Exclude))
            foreach (StreetLife.Actor a in street.actors)
                if (a != null && a.actor != null && a.actor.gameObject.activeInHierarchy) at[a.actor] = a.actor.position;
        foreach (PatronBrain p in FindObjectsByType<PatronBrain>(FindObjectsInactive.Exclude))
            if (p != null) at[p.transform] = p.transform.position;
        return at;
    }

    static int Moved(Dictionary<Transform, Vector3> before, float least)
    {
        int n = 0;
        foreach (var pair in before)
            if (pair.Key != null && Vector3.Distance(pair.Key.position, pair.Value) >= least) n++;
        return n;
    }

    // Playtest 1 Nov (N002): "Ace is not even looking at the customers… And then Ace is looking at the back." Ace (his capsule,
    // and the body drawn over it when one is worn) faces the head of the queue, within FacingWithin degrees.
    void CheckAceFaces(TitleScreen title, string when)
    {
        PlayerMovement ace = FindAnyObjectByType<PlayerMovement>();
        CounterQueue queue = FindAnyObjectByType<CounterQueue>();
        Transform head = queue != null && queue.SlotCount > 0 ? queue.SlotPoint(0) : null;
        if (ace == null || head == null)
        {
            Check(false, $"{when}: Ace and the head of the queue are in the scene (to check which way he faces)");
            return;
        }
        Vector3 d = head.position - ace.transform.position;
        float bearing = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
        float capsuleOff = Mathf.Abs(Mathf.DeltaAngle(ace.transform.eulerAngles.y, bearing));
        AceBody body = ace.GetComponent<AceBody>();
        bool drawn = body != null && body.Worn;
        float bodyOff = drawn ? Mathf.Abs(Mathf.DeltaAngle(body.BodyYaw, bearing)) : capsuleOff;
        Check(title.FacedToward != Vector3.zero && capsuleOff <= FacingWithin && bodyOff <= FacingWithin,
            $"{when}: Ace faces the room, the head of the queue ({(drawn ? $"his body {bodyOff:0}° off it, " : "no body drawn, ")}his capsule {capsuleOff:0}°)");
    }

    // The file SaveManager reads in this session (its private rule, asked by reflection, so the lab never guesses it).
    static string SaveManagerFile()
    {
        try
        {
            PropertyInfo name = typeof(SaveManager).GetProperty("SaveFileName", BindingFlags.Instance | BindingFlags.NonPublic);
            return SaveManager.Instance != null && name != null ? name.GetValue(SaveManager.Instance) as string : "";
        }
        catch (Exception) { return ""; }
    }

    static int FilesBeside()
    {
        try { return Directory.GetFiles(Application.persistentDataPath).Length; }
        catch (Exception) { return -1; }
    }

    // The photo's word check, read back (NotebookPageCheck's way): the title's own texts only. 7 Nov 2026: and every one of them
    // inside the screen (the words gather's rule).
    IEnumerator WordCheck(string name)
    {
        string file = Path.Combine(folder, name + ".text.json");
        if (!ReviewScreen.Enabled || !File.Exists(file))
        {
            Note($"{name}: the word check is off this session (or wrote nothing), so the title's words weren't measured");
            yield break;
        }
        ReviewScreen.PhotoCheck check = null;
        try { check = JsonUtility.FromJson<ReviewScreen.PhotoCheck>(File.ReadAllText(file)); }
        catch (Exception e) { Note($"{name}: its word check couldn't be read ({e.Message})"); }
        if (check == null) yield break;
        List<ReviewScreen.TextMeasure> mine = check.items.Where(m => m.owner == nameof(TitleMenuUI)).ToList();
        List<ReviewScreen.TextMeasure> bad = mine.Where(m => m.severity == 1 || m.severity == 2 || m.px1080 < 22f
            || m.backgroundKnown && !m.outlined && m.contrast >= 0f && m.contrast < 4.5f).ToList();
        List<ReviewScreen.TextMeasure> off = mine.Where(m => m.x < -1f || m.y < -1f || m.x + m.w > check.screenWidth + 1f || m.y + m.h > check.screenHeight + 1f).ToList();
        float least = mine.Count > 0 ? mine.Min(m => m.px1080) : 0f;
        Check(mine.Count > 0 && bad.Count == 0 && off.Count == 0,
            $"{name}: the title's {mine.Count} texts read (no S1 or S2, none under 22 px, contrast 4.5+, all on the screen; the smallest {least:0} px)" +
            (bad.Count > 0 ? ": " + string.Join("; ", bad.Select(m => $"S{m.severity} \"{Short(m.text)}\" {m.px1080:0} px {m.contrast:0.0}:1 {m.reasons}")) : "") +
            (off.Count > 0 ? "; OFF THE SCREEN: " + string.Join("; ", off.Select(m => $"\"{Short(m.text)}\""))
                : ""));
    }

    // ------------------------------------------------------------------ the title's own sound (playtest 6 Nov 2026, M01; Builder H)

    float musicKept = -1f;                 // the player's music volume, when the run changed it (Restore puts it back)
    float goneFirst = -1f, goneLast = -1f;
    int goneFrames;
    static readonly float[] Samples = new float[4096];

    // The title plays its own music and nothing of the café's, measured as he would hear it: the music's source plays the scene's
    // clip at its level and puts out sound; every other source is muted; through the ears, with the music held for a moment,
    // the room is silent. With volume: Settings' music volume moves it, live.
    IEnumerator TitleSound(TitleScreen title, string when, bool volume)
    {
        AudioSource music = title.MusicSource;
        Check(music != null && music.clip != null && title.MusicFromScene,
            $"{when}: the title has its own music, the scene's ({(music != null && music.clip != null ? $"{music.clip.name}, {music.clip.length:0} s, {music.clip.frequency} Hz, {music.clip.channels} ch" : "none")}" +
            $"{(music != null && music.clip != null && !title.MusicFromScene ? "; NOT on the scene's TitleScreen: the editor found the file by its path, a build would be silent: Start screen 2, then save the scene" : "")})");
        if (music == null || music.clip == null) yield break;
        yield return Await(() => title.MusicFade > .98f, TitleScreen.MusicFadeInSeconds + 2f);
        float want = TitleScreen.MusicLevel * GameSettings.Music;
        Check(music.isPlaying && music.loop && !music.mute && Mathf.Abs(music.volume - want) < .02f,
            $"{when}: it plays, looping, at its level ({music.volume:0.00}: {TitleScreen.MusicLevel:0.00} × Settings' music volume {GameSettings.Music:0.00})");
        bool masterMuted = false;
#if UNITY_EDITOR
        masterMuted = UnityEditor.EditorUtility.audioMasterMute;
#endif
        float level = 0f;
        for (int i = 0; i < 8; i++) { level = Mathf.Max(level, SourceLevel(music)); yield return null; }
        Check(level > .002f, $"{when}: the music is heard (its source puts out {Db(level)})" +
                             (masterMuted && level <= .002f ? " (the Game view's Mute Audio is on: turn it off and run the lab again)" : ""));
        CafeHushed(title, when);

        // Through the ears: with the music, sound; with the music held a second (any reverb on the Music bus rings out), the
        // café's silence (its beds, bells and the menu's ticks), under -60 dBFS.
        // The ears are the mix he hears: the Music bus's group in the game's mixer and the master volume are on the way, so a
        // silent group would show here and not in the source's own output.
        if (masterMuted || GameSettings.Master < .05f)
            Note($"{when}: {(masterMuted ? "the Game view's Mute Audio is on" : $"the master volume is {GameSettings.Master:0.00}")}, so nothing " +
                 "was measured through the ears (the sources' own checks stand)");
        else
        {
            // 16 Nov 2026 (round 1b): one read of the ears said "silence" a second after Settings had been opened over the title and
            // put away, with the source itself at -23 dBFS (and the same check passed 25 s later, at the first start). The ears are
            // read for a third of a second (the loudest block counts: one empty block is not silence), and what stands between the
            // source and the ears is written down beside it, so a silent mix says where it went quiet.
            float withMusic = 0f;
            float heardBy = Time.realtimeSinceStartup + .33f;
            int blocks = 0;
            while (Time.realtimeSinceStartup < heardBy)
            {
                withMusic = Mathf.Max(withMusic, ListenerLevel());
                blocks++;
                yield return null;
            }
            string way = $"the listener's volume {AudioListener.volume:0.00} (the master {GameSettings.Master:0.00}; the window {(Application.isFocused ? "in front" : "behind another")}, " +
                         $"Run In Background {(Application.runInBackground ? "on" : "off")}, a lab session {(CafeLab.Active ? "on" : "off")}), the listener {(AudioListener.pause ? "PAUSED" : "not paused")}, " +
                         $"time scale {Time.timeScale:0.##}; the source at {music.volume:0.00}, {(music.mute ? "MUTED" : "not muted")}, {(music.isPlaying ? "playing" : "NOT playing")}, " +
                         $"into {(music.outputAudioMixerGroup != null ? "the mixer's \"" + music.outputAudioMixerGroup.name + "\"" : "no mixer group (straight to the listener)")}";
            music.Pause();
            yield return Seconds(1f);
            float withoutMusic = ListenerLevel();
            music.UnPause();
            Check(withMusic > .002f, $"{when}: the music reaches the ears ({Db(withMusic)} through the listener over {blocks} frames: the Music bus and the master let it through)" +
                                     (withMusic > .002f ? "" : "; on its way: " + way));
            if (withMusic > .002f)
                Check(withoutMusic < .001f, $"{when}: through the ears, with the music held a second, the room is silent ({Db(withoutMusic)}; with the music, {Db(withMusic)})");
        }

        if (!volume) yield break;
        float kept = GameSettings.Music;
        if (musicKept < 0f) musicKept = kept;   // Restore puts it back if the run stops here
        GameSettings.Music = kept * .5f;
        yield return Frames(3);
        float half = music.volume;
        GameSettings.Music = kept;
        yield return Frames(3);
        float back = music.volume;
        Check(Mathf.Abs(half - TitleScreen.MusicLevel * kept * .5f) < .02f && Mathf.Abs(back - TitleScreen.MusicLevel * kept) < .02f,
            $"{when}: Settings' music volume moves it, live (at half the slider {half:0.00}, back {back:0.00})");
        if (Mathf.Approximately(musicKept, kept)) musicKept = -1f;   // nothing of the player's to put back now
    }

    // Every source but the title's music muted (or silent), now; the ones playing named in the report.
    void CafeHushed(TitleScreen title, string when)
    {
        var playing = new List<string>();
        var heard = new List<string>();
        foreach (AudioSource s in FindObjectsByType<AudioSource>(FindObjectsInactive.Exclude))
        {
            if (s == null || s == title.MusicSource || !s.isPlaying) continue;
            string name = s.clip != null ? $"{s.name} ({s.clip.name})" : s.name;
            playing.Add(name);
            if (!s.mute && s.volume > 0f) heard.Add(name);
        }
        Check(heard.Count == 0, $"{when}: nothing of the café's sounds at the title ({playing.Count} of its sources playing, every one muted; " +
                                $"the title has muted {title.CafeSourcesHushed})" + (heard.Count > 0 ? ": HEARD " + string.Join(", ", heard.Take(8)) : ""));
        if (playing.Count > 0) Note($"{when}: playing, muted: {string.Join(", ", playing.Take(12))}{(playing.Count > 12 ? ", ..." : "")}");
    }

    // From before the press until the title has gone (the reload): the music's fade, every frame.
    IEnumerator WatchTheMusicGo(TitleScreen title)
    {
        goneFirst = title != null ? title.MusicFade : -1f;
        goneLast = goneFirst;
        goneFrames = 0;
        while (title != null && TitleScreen.Up)
        {
            goneLast = title.MusicFade;
            goneFrames++;
            yield return null;
        }
    }

    // The music went down with the leave and was silent on the black (its volume goes as the fade's square: 0.05 is -26 dB).
    void CheckTheMusicWent(string when)
    {
        Check(goneFirst > .9f && goneLast * goneLast <= .05f,
            $"{when}: the title's music goes down as it leaves ({goneFirst:0.00} to {goneLast:0.00} of full over {goneFrames} frames): silent on the black before Day begins");
    }

    // After a leave, in the day: the title's music gone, and none of the café's sources muted.
    void CafeSoundBack(string when, AudioClip titleClip)
    {
        int playing = 0;
        bool titleStill = false;
        var muted = new List<string>();
        foreach (AudioSource s in FindObjectsByType<AudioSource>(FindObjectsInactive.Exclude))
        {
            if (s == null) continue;
            if (s.isPlaying) playing++;
            if (s.mute) muted.Add(s.name);
            if (titleClip != null && s.clip == titleClip && s.isPlaying) titleStill = true;
        }
        Check(!titleStill, $"{when}: the title's music has gone with the title");
        Check(muted.Count == 0, $"{when}: the café's sounds are back ({playing} source(s) playing, none muted)" +
                                (muted.Count > 0 ? ": STILL MUTED " + string.Join(", ", muted.Take(8)) : ""));
    }

    static int OutputChannels => AudioSettings.speakerMode == AudioSpeakerMode.Mono ? 1 : 2;

    static float Rms(float[] data)
    {
        double sum = 0;
        foreach (float v in data) sum += v * v;
        return (float)Math.Sqrt(sum / data.Length);
    }

    static float SourceLevel(AudioSource source)
    {
        float level = 0f;
        for (int ch = 0; ch < OutputChannels; ch++)
        {
            source.GetOutputData(Samples, ch);
            level = Mathf.Max(level, Rms(Samples));
        }
        return level;
    }

    static float ListenerLevel()
    {
        float level = 0f;
        for (int ch = 0; ch < OutputChannels; ch++)
        {
            AudioListener.GetOutputData(Samples, ch);
            level = Mathf.Max(level, Rms(Samples));
        }
        return level;
    }

    static string Db(float rms) => rms <= 1e-7f ? "silence" : $"{20f * Mathf.Log10(rms):0} dBFS";
}
