using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// ---------------------------------------------------------------------------
// THE NIGHT AFTER THE DAY, AND THE MORNING AFTER THE NIGHT (the Night 1 slice; the night walk's
// ending, claude/night-city-proposal.md §3.5)
//
//   * After the recap, its button reads "Close up for the night" (RecapUI): the screen goes dark,
//     the café is emptied, and the night walk begins where Ace stands (NightWalk).
//   * Ace calls it a night just inside the café's door (E there, or A / Cross: NightDoorway) once Ace has
//     been out (never on the way out), or the night ends by itself at dawn (4 AM on the night's clock)
//     and Ace hurries home.
//   * The screen goes dark again, the night is put away (NightWalk.End), Ace is back where the day
//     starts, and the recap's own Open Tomorrow runs (RecapUI.ContinueAfterNight): the next morning is
//     saved with what the night did (NightLedger), and opens.
//
// Nothing is saved during a night: quitting mid-night comes back to the recap, and the night again.
// Nightfall and the morning are guarded (Safely): an error there is logged, and the screen never stays
// dark. A night that couldn't begin goes straight on to tomorrow; if tomorrow can't open, the recap
// comes back (its button then opens tomorrow).
// The night can be switched off on the NightWalk (Night Follows The Day); a scene without a NightWalk
// goes straight on to the next day, as before. A night started some other way (the editor's night
// walk lab) is taken over too: the doorway and dawn work there, and ending it lets that day run.
//
// Made while playing (never saved in the scene); it also draws the fades, the captions and the
// night's short notes ("Barnaby is coming home with Ace").
//
// The man at the bins (6 Oct 2026): at nightfall he's at the bins behind the café once Ace has met him, or, the
// first time, hidden in the dumpster while Night 0 opens the night at the café's back door (Lodger, NightZero).
// Until the deal is made, Ace can't call it a night. The back door is a blink (Through): a dip to black, and Ace
// is on its other side. Since session 3 every night after the deal opens at the bins too (NightZero.Ritual): the bag,
// then his verdict and tonight's ask; and the morning tells the night's record which night Ace came home from, so a
// night that ends without the favour he asked for counts as a skip (NightLedger.CameHome).
//
// Caught (break-ins chunk C, 6 Oct 2026; the placeholder until getting caught has its own chunk, Mansoor's call): when
// Grace's mark fills (GraceAtHome) she says "Ace?! What on earth—", the screen goes dark on "Caught.", whatever Ace took
// tonight goes back (NightLedger.PutBack; the notebook crosses it out), and the night ends there, as dawn would. Nothing
// else is lost yet, and the card says so. The captions name the day of the week (Day 1 is a Monday: Weekdays).
// Since 1 Nov (his playtest: caught at 11:32 PM, two hours before her bedtime, and nothing said why) the card says she was
// still up when she was (CaughtLine): "Grace was still up and saw Ace in her house."
// Round 4 (7 Nov 2026; his n7 pick a, "if caught, the Caught card says why (she heard you; she saw you on the stairs)", and
// D13 A, "Grace's cold next day after Caught"): the card says why and where (GraceAtHome passes them: "Grace heard Ace and found
// him on her stairs.", "Grace saw Ace in her kitchen."), and that it costs the next day ("She'll remember it in the morning.",
// in place of "For now, that's all."): the night's record keeps who caught Ace and where (NightLedger.CaughtBy), and her next
// day's visit is cold. And the scare's first time (GraceAtHome, NightScare): the Now line says "Hold still." until the landing
// light goes off.
//
// PLAYTEST 7 (19 Oct 2026; his girlfriend, dyslexic, on a PlayStation pad: "I couldn't read it fast enough... I'm dyslexic.
// I can read it and then I'm gonna forget what I read", "you should have like an object[ive]"):
//   * The Now line (NowLine): one read-only line, built from the night's existing state, that always says what the night is
//     for: the bag, the bins, the errand's thing (where it is, in hand, on the shelf), or home. DayOneGuideUI draws it at the
//     top left, day and night, in the same place; while a scene plays (his lines, Ace's replies) it is "" and the line hides.
//     Until the notebook has been opened once this session, the line ends with the notebook's icon and "notes".
//   * Notes (Note) are never shorter than 2.5 s plus 0.45 s a word, and a new note waits for the one on screen to finish
//     (a queue) instead of replacing it mid-read. ClearNote(text) takes a stale one down ("Last job: the bins. Out the back."
//     goes the moment the back door is used).
//   * The "Caught." card holds until a button is pressed (or 8 s), with the button's icon under its words.
//   * (The "You" pin over Ace for the night's first seconds, playtest 7's answer to "the first frame of the night and you cannot
//     find yourself", went on 8 Nov 2026 (Round 6) with every pin; the night's first view on Ace at the back door (N065) finds him.)
// ---------------------------------------------------------------------------
[DisallowMultipleComponent]
public sealed class NightCycle : MonoBehaviour
{
    public enum Phase { Day, Dusk, Night, Dawn }

    /// <summary>Just inside the café's door (it opens onto the front street at about x 0.1, z 0).</summary>
    public static readonly Vector3 DoorwayCentre = new Vector3(.12f, 1f, 1.4f);
    public static readonly Vector3 DoorwaySize = new Vector3(2.8f, 2.2f, 2f);

    public static NightCycle Instance { get; private set; }

    // Where Ace starts the day: the scene's own start, remembered as it loads. Ace goes home there.
    static Vector3 homePosition;
    static Quaternion homeRotation;
    static bool haveHome;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        Instance = null;
        haveHome = false;
        nowLine = null;
        nowStep = NightZero.Step.Done;
        nowErrand = nowHeld = "";
        nowName = null;
        nowNight = -1;
        nowHoldStill = false;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void OnSceneLoaded()
    {
        // What an earlier Play session left behind. Until 29 Sept the cycle and its doorway were marked
        // DontSave, and in the editor such an object outlives its Play session: a night stopped with its note
        // on screen kept that note in the Game view in Edit Mode, and over the next session's recap. Put away
        // before this session's cycle is made.
        foreach (NightCycle old in Resources.FindObjectsOfTypeAll<NightCycle>())
            if (old != null && old != Instance) Destroy(old.gameObject);
        foreach (NightDoorway old in Resources.FindObjectsOfTypeAll<NightDoorway>())
            if (old != null) Destroy(old.gameObject);

        PlayerMovement ace = FindAnyObjectByType<PlayerMovement>();
        haveHome = ace != null;
        if (haveHome)
        {
            homePosition = ace.transform.position;
            homeRotation = ace.transform.rotation;
        }
        // Ready for any night in this scene, including one the editor's lab starts at load.
        if (FindAnyObjectByType<NightWalk>() != null) Ensure();
    }

    public Phase Now { get; private set; } = Phase.Day;
    public bool Running => Now != Phase.Day;
    /// <summary>
    /// Ace can call it a night (at the café's door): the night is on, a moment has passed since it began
    /// (the press that closed the recap mustn't also end it), and Ace has been out since.
    /// </summary>
    public bool CanCallItANight => Now == Phase.Night && Time.unscaledTime >= readyAt && beenOut && !NightZero.Pending && !blinking;

    /// <summary>
    /// "Call it a night", and what happens to the thing in Ace's hand if Ace does: the man's errand, still to give him,
    /// goes on Ace's shelf for now ("Call it a night (Barnaby goes on the shelf)").
    /// </summary>
    public static string CallItANightPrompt
    {
        get
        {
            NightCarry carry = NightCarry.Current;
            NightThing thing = carry != null && carry.Holding ? NightThings.Find(carry.HeldId) : null;
            if (thing == null) return "Call it a night";
            Notebook notebook = SaveManager.Instance != null ? SaveManager.Instance.Notebook : null;
            string name = notebook != null && notebook.Knows(thing.id) ? thing.name : thing.unknownName;
            // Read every frame while Ace is at a door: made again only when the name changes.
            if (!ReferenceEquals(name, shelfPromptFor)) { shelfPromptFor = name; shelfPrompt = $"Call it a night ({name} goes on the shelf)"; }
            return shelfPrompt;
        }
    }
    static string shelfPromptFor, shelfPrompt = "";

    // ---------- the Now line (playtest 7) ----------

    /// <summary>
    /// What the night is for, right now, in one line of at most WordBudget.NowLine words (the top-left line, DayOneGuideUI):
    /// built from the night's existing state, in this order: the first scare on the way out ("Hold still.", Round 4); the bag
    /// still to take out ("Take the rubbish out the back door"); outside with it ("Put the bag in the bins"); a scene playing
    /// (his lines, Ace's replies): "" (the line hides); his errand's thing in Ace's hand ("Bring Barnaby to the man at the
    /// bins"); on Ace's shelf ("Barnaby is on your shelf, behind the counter", "The reunion cups are...": ShelfNowLine); still
    /// to take (where it is: LodgerStory.Favour.now, "Barnaby: Grace's step, 12 West Street"; from Night 2, his D10, the
    /// errand pointing at the notebook, its key as the icon: LodgerStory.Favour.seeNotes, "Grace's cups: see notes"); nothing
    /// left to do ("Call it a night at a café door"). "" when no night is on. Read every frame: made again only when its state
    /// changes (no garbage a frame).
    /// </summary>
    public static string NowLine
    {
        get
        {
            NightWalk walk = NightWalk.Instance;
            if (walk == null || !walk.Active || Instance == null || Instance.Now != Phase.Night) return "";
            NightZero bins = NightZero.Instance;
            NightZero.Step step = bins != null && bins.Now != NightZero.Step.Done ? bins.Now : NightZero.Step.Done;
            bool scene = Barks.ScenePlaying || Lodger.Instance != null && Lodger.Instance.Returning;
            NightLedger ledger = SaveManager.Instance != null ? SaveManager.Instance.Night : null;
            Notebook notebook = SaveManager.Instance != null ? SaveManager.Instance.Notebook : null;
            string errand = LodgerStory.Errand(ledger);
            NightCarry carry = NightCarry.Current;
            string held = carry != null && carry.Holding ? carry.HeldId : "";
            NightThing thing = NightThings.Find(errand);
            string name = thing == null ? "" : notebook != null && notebook.Knows(thing.id) ? thing.name : thing.unknownName;
            bool onShelf = ledger != null && thing != null && ledger.OnShelf(thing.id);
            bool nudge = !NightNotebook.EverOpened;
            bool pad = PadInput.UsingPad;   // the notebook's icon follows the device in hand
            // Playtest 1 Nov: the cups' line names Grace's bedtime that night (LodgerStory.Bedtime), so the night is part of the state.
            int night = DayClock.Instance != null ? DayClock.Instance.Day : 0;
            // Round 4 (his a7, the first scare on the way out): "Hold still." while it plays, until the landing light goes off.
            bool holdStill = GraceAtHome.Instance != null && GraceAtHome.Instance.HoldStillShowing;
            // The same state as last time: the same line (nothing is built).
            if (step == nowStep && scene == nowScene && errand == nowErrand && held == nowHeld && onShelf == nowOnShelf
                && ReferenceEquals(name, nowName) && nudge == nowNudge && pad == nowPad && night == nowNight && holdStill == nowHoldStill
                && nowLine != null) return nowLine;
            nowStep = step; nowScene = scene; nowErrand = errand; nowHeld = held; nowOnShelf = onShelf; nowName = name; nowNudge = nudge; nowPad = pad;
            nowNight = night;
            nowHoldStill = holdStill;
            string line;
            // 26 Oct 2026 (Icons on notes): each state's chip (NoteIcons, the README's rule 4): the thing while it is still to
            // take or on the shelf, where it goes once in hand, the door for the bag and for calling it a night. DayOneGuideUI
            // draws it before the words; the words themselves (this line) stay chip-free for the labs and the notebook.
            string icon = "";
            bool pointsAtNotes = false;   // 2 Nov 2026 (his D10): the line wears the notebook's key and says "see notes"
            // The first scare first: "Hold still." whatever else is true (in play it comes only in her house, the bins long done;
            // a lab may stand Ace there with the bins' step still open). No chip (it's no place to go), no nudge.
            if (holdStill) line = NightScare.HoldStill;
            else if (step == NightZero.Step.AtTheDoor && held == NightZero.BagId) { line = "Take the rubbish out the back door"; icon = NoteIcons.Door; }
            else if (step == NightZero.Step.Outside && held == NightZero.BagId) { line = "Put the bag in the bins"; icon = NoteIcons.Bins; }
            else if (step != NightZero.Step.Done || scene) line = "";   // the bag going in, the reveal, his lines: nothing to read but him
            else if (thing != null && held == errand) { line = $"Bring {name} to the man at the bins"; icon = NoteIcons.Bins; }
            else if (thing != null && onShelf) { line = ShelfNowLine(thing, name); icon = NoteIcons.ForThing(errand); }
            else if (thing != null)
            {
                LodgerStory.Favour favour = LodgerStory.FindFavour(errand);
                string seeNotes = LodgerStory.WhereInNotebook(night) ? LodgerStory.SeeNotes(favour) : "";
                if (seeNotes.Length > 0)
                {
                    // 2 Nov 2026 (his D10: "After Night 1 the addresses live only in the notebook; the Now line points at it"; N067 "I
                    // need the players to know why [we open the notebook]"): the errand and where to look, "Grace's cups: see notes",
                    // the notebook's key as its icon. Where it is, and when it's safest, are on the notebook's page (the house, its
                    // address, its map). Night 1 keeps teaching where (the line below).
                    line = seeNotes;
                    icon = NotebookKeyIcon;
                    pointsAtNotes = icon.Length > 0;
                }
                else { line = LodgerStory.Now(favour, name, night); icon = NoteIcons.ForThing(errand); }
            }
            else { line = "Call it a night at a café door"; icon = NoteIcons.Door; }
            nowIcon = line.Length > 0 ? icon : "";   // 26 Oct 2026 (Icons on notes)
            // "you should give me a tip to do that" (the notebook): the notebook's icon on every night line until it has been opened.
            // 2 Nov 2026: never after a line that already wears the notebook's key and says "see notes" (the same thing twice).
            if (line.Length > 0 && nudge && !pointsAtNotes && !holdStill) line += " · " + ControlHints.NotebookPage + " notes";
            nowLine = line;
            return nowLine;
        }
    }
    /// <summary>
    /// 26 Oct 2026 (Icons on notes): the chip (a sheet name) for the Now line as it reads now, or "" with no line: a NoteIcons chip,
    /// or since 2 Nov 2026 (his D10) the notebook's key (NotebookKeyIcon) on a line that points at the notebook.
    /// </summary>
    public static string NowIcon => NowLine.Length > 0 ? nowIcon : "";
    static string nowIcon = "";   // 26 Oct 2026 (Icons on notes): set with nowLine

    /// <summary>
    /// 2 Nov 2026 (his D10): the notebook's key as the sheet names it, for the device in hand ("key_n"; the pad's D-pad up), read
    /// from the icon contract's own tag (ControlHints.NotebookPage), so the line's icon is always the key that opens the page; ""
    /// without the sheet (the line is then words alone, and the usual nudge after it says the key in words).
    /// </summary>
    public static string NotebookKeyIcon
    {
        get
        {
            string tag = ControlHints.NotebookPage;   // <sprite name="key_n">, or the key's word where there's no icon
            const string Name = "name=\"";
            int at = tag.IndexOf(Name, System.StringComparison.Ordinal);
            if (at < 0) return "";
            int from = at + Name.Length, end = tag.IndexOf('"', from);
            return end > from ? tag.Substring(from, end - from) : "";
        }
    }
    static NightZero.Step nowStep = NightZero.Step.Done;
    static bool nowScene, nowOnShelf, nowNudge, nowPad, nowHoldStill;
    static int nowNight = -1;
    static string nowErrand = "", nowHeld = "", nowName, nowLine;

    static string Capital(string s) => string.IsNullOrEmpty(s) ? s : char.ToUpperInvariant(s[0]) + s.Substring(1);

    /// <summary>
    /// The Now line while the errand's thing waits on Ace's shelf, named as Ace knows it: "Barnaby is on your shelf, behind the
    /// counter", "The reunion cups are on your shelf, behind the counter" (7 Nov 2026, Builder N: it read "The reunion cups is";
    /// the notebook's task line copies these words). Within WordBudget.NowLine: a longer name drops "behind the counter" ("A
    /// sleeve of cups is on your shelf"). "" with no thing.
    /// </summary>
    public static string ShelfNowLine(NightThing thing, string name)
    {
        if (thing == null || string.IsNullOrEmpty(name)) return "";
        string line = $"{Capital(name)} {thing.Is(name)} on your shelf, behind the counter";
        return WordBudget.Over(line, WordBudget.NowLine) ? $"{Capital(name)} {thing.Is(name)} on your shelf" : line;
    }

    /// <summary>Ace has left the café since this night began (reports and checks).</summary>
    public bool BeenOut => beenOut;
    /// <summary>Nights begun in this Play session, and how the last one ended (reports).</summary>
    public int NightsThisSession { get; private set; }
    public string LastEnding { get; private set; } = "";
    public bool HasDoorway => doorway != null;

    RecapUI recap;
    NightDoorway doorway;
    CafeViewMode view;
    float readyAt;
    bool ending;
    bool beenOut;
    bool blinking;

    CanvasGroup curtain;
    TMP_Text title, subtitle, note;
    RectTransform noteBox;
    // 16 Nov 2026 (FX6): the "Caught." card's picture of what she saw (CaughtPicture), set like one of her photos (BuildScreen).
    RectTransform cardFrame;
    RawImage cardPicture;
    TMP_Text cardFoot;
    RenderTexture cardTexture;
    float noteUntil;

    /// <summary>
    /// True when the recap's button should lead into a night: a night walk is in the scene, switched
    /// on for after the day (Night Follows The Day), and not already running.
    /// </summary>
    public static bool FollowsTheDay
    {
        get
        {
            // 10 Nov 2026 (the spine): the cart's mornings have no night (the nights begin with the café and its back door).
            if (Spine.OnCart) return false;
            NightWalk walk = NightWalk.Instance;
            return walk != null && walk.isActiveAndEnabled && walk.followsTheDay && !walk.Active;
        }
    }

    public static NightCycle Ensure()
    {
        if (Instance != null) return Instance;
        // An ordinary object of the scene, so it ends with the Play session (see OnSceneLoaded).
        var go = new GameObject("Night cycle (while playing)");
        return go.AddComponent<NightCycle>();
    }

    /// <summary>
    /// A short line on screen for a few seconds (at night: "Barnaby is coming home with Ace"). Never shorter than a slow
    /// reader needs (NoteSeconds: 2.5 s plus 0.45 s a word, whatever <paramref name="seconds"/> says), and never over the note
    /// already up: it waits its turn (playtest 7: "I can read it and then I'm gonna forget what I read").
    /// </summary>
    public static void Note(string text, float seconds = 4.5f)
    {
        if (string.IsNullOrWhiteSpace(text) || !Application.isPlaying) return;
        Ensure().ShowNote(text, seconds);
    }

    /// <summary>The shortest a note stays up: 2.5 s and 0.45 s a word (an icon isn't a word: WordBudget.Words).</summary>
    public static float NoteSeconds(string text) => NoteBase + NotePerWord * WordBudget.Words(text);
    public const float NoteBase = 2.5f, NotePerWord = .45f;

    /// <summary>The note goes now (one put up for as long as something lasts: "Hidden. [E] Come out"), and the ones waiting.</summary>
    public static void ClearNote()
    {
        if (Instance != null) Instance.HideNote();
    }

    /// <summary>
    /// This note goes, if it is on screen or still waiting ("Last job: the bins. Out the back." once the back door has been
    /// used: a stale instruction next to a live one, the reviewers). Any other note stays.
    /// </summary>
    public static void ClearNote(string text)
    {
        if (Instance == null || string.IsNullOrEmpty(text)) return;
        Instance.waiting.RemoveAll(n => n.text == text);
        if (Instance.note != null && Instance.noteBox.gameObject.activeSelf && Instance.note.text == text)
        {
            Instance.noteBox.gameObject.SetActive(false);
            Instance.ShowNextNote();
        }
    }

    /// <summary>The note on screen now, or "" (the labs, and whoever wants to know whether theirs is up yet).</summary>
    public static string NoteShowing => Instance != null && Instance.note != null && Instance.noteBox.gameObject.activeSelf ? Instance.note.text : "";
    /// <summary>Notes waiting their turn behind the one on screen.</summary>
    public static int NotesWaiting => Instance != null ? Instance.waiting.Count : 0;

    /// <summary>
    /// A note for the next beat: shown <paramref name="after"/> seconds from now, for <paramref name="seconds"/> (the first
    /// night's keys, once the player has read where to go). One note on screen at a time, so it never stacks on the one
    /// before it; a note put up in the meantime isn't cut short (this one waits for it, as every note does now).
    /// </summary>
    public static void NoteThen(string text, float after, float seconds = 4.5f)
    {
        if (string.IsNullOrWhiteSpace(text) || !Application.isPlaying) return;
        NightCycle cycle = Ensure();
        cycle.StartCoroutine(cycle.ShowNoteLater(text, after, seconds));
    }

    IEnumerator ShowNoteLater(string text, float after, float seconds)
    {
        yield return new WaitForSecondsRealtime(Mathf.Max(0f, after));
        if (Now == Phase.Night || Now == Phase.Day) ShowNote(text, seconds);   // never over a fade (the queue waits for the one up)
    }

    // The notes waiting their turn (text and seconds), oldest first.
    struct Waiting { public string text; public float seconds; }
    readonly List<Waiting> waiting = new List<Waiting>();

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        BuildScreen();
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
        CaughtPicture.Let(cardTexture);
        cardTexture = null;
    }

    // ---------- nightfall ----------

    /// <summary>
    /// The recap's button: the night begins. False when there's no night to walk (the recap then goes
    /// straight on to tomorrow, as before).
    /// </summary>
    public static bool BeginAfterRecap(RecapUI from)
    {
        if (!FollowsTheDay || DayClock.Instance == null || !DayClock.Instance.DayOver) return false;
        NightCycle cycle = Ensure();
        if (cycle.Running) return false;
        cycle.recap = from;
        cycle.StartCoroutine(cycle.Dusk());
        return true;
    }

    IEnumerator Dusk()
    {
        Now = Phase.Dusk;
        int day = DayClock.Instance != null ? DayClock.Instance.Day : 0;
        yield return Fade(1f, .6f);
        // Night 0 (the first night, until the man at the bins is met) opens with one last job instead; every night
        // after it opens at the bins too.
        bool zero = NightZero.Due, bins = !zero && NightZero.Ritual;
        Caption(day > 0 ? Weekdays.Name(day) + " night" : "Night", zero ? "The café is closed. One last job: the bins."
            : bins ? "The café is closed. The bins first, then the night is yours."
            : "The café is closed. The night is yours.");
        if (!Safely("nightfall", Nightfall))
        {
            // No night, then: put away whatever of it began, and on to tomorrow.
            LastEnding = "could not begin (see the Console)";
            Safely("putting the night away", PutTheNightAway);
            yield return Tomorrow();
            yield break;
        }
        // The man at the bins: hidden in the dumpster every night (6 Oct): on Night 0 until the reveal, after it until the
        // bag goes in (he pops out), and again whenever he's had his say (he comes up for Ace bringing what he asked for).
        Safely("the man at the bins", () =>
        {
            Lodger man = Lodger.Expected(zero) ? Lodger.Arrive(hidden: true) : null;
            if ((zero || bins) && NightZero.Begin(man) == null) Debug.LogWarning("[Night] The bins couldn't begin; the night goes on without them.");
        });
        yield return new WaitForSecondsRealtime(1.4f);
        BeginNight();
        yield return Fade(0f, .9f);
        Caption("", "");
        // One note a beat, within the budget (WordBudget.Note): where to go now. 16 Nov 2026 (round 1b): the first night's keys
        // note ("Torch · Notes") is gone: the strip at the foot of the screen shows the notebook's, the torch's and the sneak's
        // keys all night, in both views, so the note said them a second time on one screen (the night's photo: the pill in the
        // middle of the street over the same keys in the strip).
        if (NightZero.Pending) Note(LastJobNote, 6f);
    }

    /// <summary>The nightfall note on a night that opens at the bins; NightZero takes it down once the back door is used.</summary>
    public const string LastJobNote = "Last job: the bins. Out the back.";

    static void Nightfall()
    {
        if (DayClock.Instance != null) DayClock.Instance.ClearTheShop();
        Time.timeScale = 1f;
        NightWalk walk = NightWalk.Instance;
        walk.QuietTheStreet();
        walk.Begin();
    }

    // The night is on: the doorway to call it a night, a moment before it can be used (the button
    // that closed the recap mustn't also end the night), and only once Ace has been out (Update).
    void BeginNight()
    {
        Now = Phase.Night;
        readyAt = Time.unscaledTime + 1f;
        beenOut = false;
        NightsThisSession++;
        MakeTheDoorway();
        // (Playtest 7's "You" over Ace for the night's first seconds went on 8 Nov 2026, Round 6, with every pin: his verdict of 7 Nov,
        // "a highlighted circle on everything". The night's first view is set on Ace at the back door since Round 0 (N065,
        // CafeViewMode.OpenNightAt), which is what the pin was for.)
    }

    void Update()
    {
        NightWalk walk = NightWalk.Instance;
        if (Now == Phase.Day && walk != null && walk.Active)
        {
            // A night begun some other way (the editor's night walk lab): take it over.
            recap = null;
            BeginNight();
        }
        else if (Now == Phase.Night)
        {
            if (walk == null || !walk.Active)
            {
                // Ended some other way (a check, leaving Play Mode).
                RemoveTheDoorway();
                Now = Phase.Day;
            }
            else
            {
                // The café's door calls it a night only on the way back in, never on the way out.
                if (!beenOut)
                {
                    if (view == null) view = FindAnyObjectByType<CafeViewMode>();
                    beenOut = view == null || !view.AceInsideCafe;
                }
                if (walk.Hour >= walk.nightEndsAt - .001f) EndTheNight(true);
            }
        }
        // On the UI's own clock (UiClock): a note holds while the phone pauses the game, so it can't run out behind it.
        // Its time up, the next one waiting takes its place (never while the screen is dark: it waits for the night or the day).
        if (note != null && noteBox.gameObject.activeSelf && UiClock.Now >= noteUntil) noteBox.gameObject.SetActive(false);
        if (note != null && !noteBox.gameObject.activeSelf && waiting.Count > 0 && (Now == Phase.Night || Now == Phase.Day)) ShowNextNote();
        // The "Caught." card waits for a press (or 8 s): any face button, E, Enter, Space or a click.
        if (cardWaiting && (Pressed() || Time.unscaledTime >= cardWaitUntil)) cardWaiting = false;
    }

    static bool Pressed()
    {
        Keyboard keys = Keyboard.current;
        Mouse mouse = Mouse.current;
        return keys != null && (keys.eKey.wasPressedThisFrame || keys.enterKey.wasPressedThisFrame || keys.numpadEnterKey.wasPressedThisFrame
                                || keys.spaceKey.wasPressedThisFrame)
               || mouse != null && mouse.leftButton.wasPressedThisFrame
               || PadInput.Pressed(PadButton.South) || PadInput.Pressed(PadButton.East) || PadInput.Pressed(PadButton.West)
               || PadInput.Pressed(PadButton.North) || PadInput.Pressed(PadButton.Start);
    }

    // ---------- the morning ----------

    /// <summary>Ace calls it a night (NightDoorway, just inside the café's door). False when it can't be done now.</summary>
    public bool CallItANight()
    {
        if (!CanCallItANight) return false;
        EndTheNight(false);
        return true;
    }

    void EndTheNight(bool dawn)
    {
        if (ending) return;
        ending = true;
        StartCoroutine(Morning(dawn));
    }

    IEnumerator Morning(bool dawn)
    {
        Now = Phase.Dawn;
        LastEnding = dawn ? "dawn" : "called it a night";
        // A note from the night ("Barnaby is coming home with Ace") doesn't stay on over the morning.
        HideNote();
        Safely("the night's last sound", () => Sfx.Play2D(dawn ? "night.dawn" : "night.home"));
        yield return Fade(1f, dawn ? 1.4f : .7f);
        Caption(dawn ? "Dawn" : "Home",
            dawn ? "The sky pales. Ace hurries home before the street wakes." : "Ace calls it a night.");
        Safely("putting the night away", PutTheNightAway);
        Safely("the night's record", () =>
        {
            if (SaveManager.Instance != null) SaveManager.Instance.Night.CameHome(DayClock.Instance != null ? DayClock.Instance.Day : 0);
        });
        yield return new WaitForSecondsRealtime(1.2f);
        yield return Tomorrow();
    }

    /// <summary>
    /// Grace has caught Ace (GraceAtHome). Her line shows for a moment, then the screen goes dark on "Caught.", whatever Ace
    /// took tonight goes back, and the night ends there (Ace home, tomorrow opens, as after dawn). False when no night is
    /// on to end. <paramref name="where"/>: where she saw Ace from when it wasn't in her house ("from her front window",
    /// "from her front door"; 12 Oct 2026, her sight out of her front window), for the card's words. 16 Nov 2026 (FX6): given where
    /// her eye was and where Ace was (<paramref name="from"/>, <paramref name="at"/>), the card shows what she saw (CaughtPicture),
    /// taken now, the moment she caught him.
    /// </summary>
    public bool Caught(string where = null, bool heard = false, string room = "", Vector3? from = null, Vector3? at = null)
    {
        if (Now != Phase.Night || ending) return false;
        ending = true;
        LastCaughtWhere = string.IsNullOrEmpty(where) ? "in her house" : where;
        LastCaughtHeard = heard;
        LastCaughtRoom = room ?? "";
        // Playtest 1 Nov (observe-B #7, page-check #12): she heard him 2 s after he let himself in at 11:32 PM, and the card
        // never said why. Read now, as she catches him: still up is her night before she's asleep (her armchair, her tea, just
        // home on a Thursday, or on her way to bed: her door says "Her lights are still on." then too, GraceHouse), as against
        // asleep and woken, or up for her glass of water.
        GraceAtHome grace = GraceAtHome.Instance;
        LastCaughtStillUp = grace != null && grace.NightOn && StillUp(grace.Step);
        LastCaughtClock = NightWalk.Instance != null ? GraceNight.Clock(NightWalk.Instance.Hour) : "";
        TakeTheCardPicture(from, at);
        StartCoroutine(CaughtTonight());
        return true;
    }

    // 16 Nov 2026 (FX6): what she saw, the moment she saw it (CaughtPicture), for the card; none when she wasn't said to see him.
    void TakeTheCardPicture(Vector3? from, Vector3? at)
    {
        CaughtPicture.Let(cardTexture);
        cardTexture = null;
        CardPictureWhy = "";
        if (from == null || at == null) { CardPictureWhy = "no eye and no Ace given"; return; }
        AceBody body = view != null ? view.GetComponent<AceBody>() : FindAnyObjectByType<AceBody>();
        string why = "";
        Safely("the Caught card's picture", () => cardTexture = CaughtPicture.Take(from.Value, at.Value, body, out why));
        CardPictureWhy = cardTexture != null ? "" : why;
        if (cardTexture == null) Debug.LogWarning("[Night] The Caught card's picture wasn't taken (" + why + "): the card says it in words.");
    }

    /// <summary>Her night hadn't reached sleep yet: in her armchair, at the kettle, just in from her Thursday out, or on her
    /// way to bed (her bedtime to asleep, 20 minutes).</summary>
    public static bool StillUp(GraceNight.Act step) =>
        step == GraceNight.Act.Sit || step == GraceNight.Act.Tea || step == GraceNight.Act.ComeHome || step == GraceNight.Act.Bed;

    /// <summary>Where Grace saw Ace from, the last time she caught him ("in her house", "from her front window"; for the checks).</summary>
    public string LastCaughtWhere { get; private set; } = "";
    /// <summary>She was still up when she caught him (StillUp), so the card says so (for the checks too).</summary>
    public bool LastCaughtStillUp { get; private set; }
    /// <summary>The "Caught." card's line as it was put up (for the checks).</summary>
    public string CaughtWords { get; private set; } = "";
    /// <summary>Round 4: the last catch came from a sound she heard, and the room she saw Ace in (NightThings.Cold's rooms).</summary>
    public bool LastCaughtHeard { get; private set; }
    public string LastCaughtRoom { get; private set; } = "";

    /// <summary>The card's line: who saw Ace where, said as "still up" when she was, and that what he took goes back.</summary>
    public static string CaughtLine(string where, bool stillUp) => CaughtLine(where, stillUp, false);

    /// <summary>
    /// Round 4 (his n7 pick a: "the Caught card says why (she heard you; she saw you on the stairs)"): heard, "Grace heard Ace and
    /// found him on her stairs."; else as before, "Grace was still up and saw Ace in her kitchen." or "Grace saw Ace in her
    /// kitchen."; then that what he took goes back. PLACEHOLDER COPY.
    /// </summary>
    public static string CaughtLine(string where, bool stillUp, bool heard) =>
        (heard ? $"Grace heard Ace and found him {where}." : stillUp ? $"Grace was still up and saw Ace {where}." : $"Grace saw Ace {where}.")
        + " Whatever Ace took tonight goes back.";

    /// <summary>Where she saw Ace, as the card says it (a room of NightThings.Cold): "in her kitchen", "on her stairs", "in her house".</summary>
    public static string WhereSeen(string room) => room switch
    {
        NightThings.Cold.Kitchen => "in her kitchen",
        NightThings.Cold.FrontRoom => "in her front room",
        NightThings.Cold.Hall => "in her hall",
        NightThings.Cold.Stairs => "on her stairs",
        NightThings.Cold.Landing => "on her landing",
        NightThings.Cold.Bedroom => "in her bedroom",
        // Her new house's rooms (16 Nov 2026).
        NightThings.Cold.DiningRoom => "in her dining room",
        NightThings.Cold.PhotoRoom => "in her photo room",
        NightThings.Cold.Bathroom => "in her bathroom",
        NightThings.Cold.BoxRoom => "in her box room",
        NightThings.Cold.Window => "from her front window",
        NightThings.Cold.Door => "from her front door",
        _ => "in her house",
    };

    IEnumerator CaughtTonight()
    {
        Now = Phase.Dawn;
        LastEnding = "caught";
        HideNote();
        PlayerMovement.Hold(this);
        // Her "Ace?! What on earth—" first.
        yield return new WaitForSecondsRealtime(1.3f);
        Safely("the night's last sound", () => Sfx.Play2D("night.caught"));
        yield return Fade(1f, .8f);
        // PLACEHOLDER COPY (the card's second line names where she saw Ace from). "The cells come later" went on 13 Oct:
        // a newcomer read it as jail ahead (the First Hour); what being caught costs beyond tonight is the Director's.
        // Playtest 7: the card holds until a press (or 8 s; it was 2.6 s, "about 5 words a second" for a reader who can't),
        // and says which button under its words.
        // Playtest 1 Nov: "Grace was still up and saw Ace in her house." when she was (CaughtLine): the why the card never said.
        CaughtWords = CaughtLine(LastCaughtWhere, LastCaughtStillUp, LastCaughtHeard);
        int night = DayClock.Instance != null ? DayClock.Instance.Day : 0;
        List<string> back = new List<string>();
        Safely("putting back what Ace took", () => back = PutBack(night));
        // 16 Nov 2026 (FX6; his law, "more icons, fewer words"): with the picture of what she saw (Caught: CaughtPicture), the card
        // is that picture, set like one of her photos, the time and, when it isn't plain, why on its foot ("1:36 AM", "11:32 PM ·
        // she was still up", "· she heard him"); under it what goes back by its picture ("[cups] goes back.") and that she'll
        // remember it; then the button. 22 words became about 10. Without a picture, the words as before.
        // Round 4 (D13 A): being caught costs the next day now (Grace's cold visit), so the card's last line says so; it said
        // "For now, that's all." while nothing followed.
        CardPictureFoot = CardFootWords(LastCaughtClock, LastCaughtStillUp, LastCaughtHeard);
        CardShown = cardTexture != null
            ? $"{GoesBack(back)}{NightThings.Cold.CardLine}\n<size=80%>{ControlHints.Interact}  Go on</size>"
            : CaughtWords + "\n" + $"<size=80%>{NightThings.Cold.CardLine}</size>\n" + $"<size=80%>{ControlHints.Interact}  Go on</size>";
        if (cardTexture != null) ShowCardPicture(cardTexture, CardPictureFoot);
        Caption("Caught.", CardShown);
        Safely("who caught Ace", () =>
        {
            if (SaveManager.Instance != null) SaveManager.Instance.Night.CaughtBy(GraceCameraEpisode.ProfileId, night, LastCaughtRoom);
        });
        Safely("putting the night away", PutTheNightAway);
        Safely("the night's record", () =>
        {
            if (SaveManager.Instance != null) SaveManager.Instance.Night.CameHome(night);
        });
        yield return new WaitForSecondsRealtime(.6f);   // a press already down can't skip it unread
        cardWaiting = true;
        cardWaitUntil = Time.unscaledTime + CardHoldSeconds;
        while (cardWaiting) yield return null;
        PlayerMovement.Release(this);
        yield return Tomorrow();
    }

    /// <summary>The "Caught." card holds this long at most before the morning (a press moves it on sooner).</summary>
    public const float CardHoldSeconds = 8f;
    bool cardWaiting;
    float cardWaitUntil;
    /// <summary>The "Caught." card is up, waiting for a press (the labs press through GoOn).</summary>
    public bool CardWaiting => cardWaiting;
    /// <summary>The press that moves the "Caught." card on, as a button does (for the labs).</summary>
    public void GoOn() => cardWaiting = false;

    // Caught: out of Ace's hand, off the shelf, and crossed out of the notebook, whatever Ace took on this night. The things that
    // went back (16 Nov 2026, FX6: the card shows them).
    static List<string> PutBack(int night)
    {
        NightCarry carry = NightCarry.Current;
        if (carry != null && carry.Holding) carry.Drop();
        SaveManager saves = SaveManager.Instance;
        if (saves == null) return new List<string>();
        var back = saves.Night.PutBack(night);
        foreach (string thing in back) saves.Notebook.Forget(thing + ".taken");
        if (back.Count > 0) Debug.Log("[Night] Caught: " + string.Join(", ", back) + " went back.");
        return back;
    }

    // ---------- the card's picture (16 Nov 2026, FX6; see CaughtTonight) ----------

    /// <summary>For the checks: the card's lines as drawn under "Caught.", the picture of what she saw (null: none, the card in
    /// words), the words on its foot, and why there was no picture.</summary>
    public string CardShown { get; private set; } = "";
    public Texture CardPicture => cardFrame != null && cardFrame.gameObject.activeSelf ? cardPicture.texture : null;
    public string CardPictureFoot { get; private set; } = "";
    public string CardPictureWhy { get; private set; } = "";
    /// <summary>The time she caught Ace, as the night's clock says it ("1:36 AM").</summary>
    public string LastCaughtClock { get; private set; } = "";

    /// <summary>The picture's foot: the time, and why when it isn't plain (she was still up; a sound brought her). PLACEHOLDER COPY.</summary>
    public static string CardFootWords(string clock, bool stillUp, bool heard) =>
        (clock ?? "") + (heard ? " · she heard him" : stillUp ? " · she was still up" : "");

    // What went back, by its picture ("[cups] goes back."), and a line break; in words when a thing has no picture; "" when nothing
    // was taken.
    static string GoesBack(List<string> back)
    {
        if (back == null || back.Count == 0) return "";
        var tags = new System.Text.StringBuilder();
        foreach (string thing in back)
        {
            string tag = NoteIcons.Tag(NoteIcons.ForThing(thing));
            if (tag.Length == 0) return "Whatever Ace took goes back.\n";
            tags.Append(tag).Append(' ');
        }
        return tags + (back.Count == 1 ? "goes back.\n" : "go back.\n");
    }

    // The card's layout (reference pixels, 1920 x 1080, from the middle): "Caught." over the picture, the picture in its frame, the
    // lines under it; the frame white with a deeper foot for the words, a slight tilt, a shadow under it on the dark.
    const float PhotoWidth = 560f, PhotoHeight = 420f, PhotoEdge = 18f, PhotoFoot = 64f, PhotoTilt = -2.5f, PhotoY = 60f;
    const float TitleOverPhoto = 405f, LinesUnderPhoto = -300f;
    static readonly Vector2 TitleAlone = new Vector2(0f, 40f), LinesAlone = new Vector2(0f, -40f), LinesAloneSize = new Vector2(1300f, 90f);
    static readonly Color PhotoInk = new Color(.17f, .15f, .13f, 1f);

    void BuildCardPicture(RectTransform curtainRect, TMP_FontAsset font)
    {
        cardFrame = new GameObject("Caught picture", typeof(RectTransform)).GetComponent<RectTransform>();
        cardFrame.SetParent(curtainRect, false);
        cardFrame.anchorMin = cardFrame.anchorMax = cardFrame.pivot = new Vector2(.5f, .5f);
        cardFrame.sizeDelta = new Vector2(PhotoWidth + 2f * PhotoEdge, PhotoHeight + PhotoEdge + PhotoFoot);
        cardFrame.anchoredPosition = new Vector2(0f, PhotoY);
        cardFrame.localRotation = Quaternion.Euler(0f, 0f, PhotoTilt);
        var paper = cardFrame.gameObject.AddComponent<Image>();
        paper.color = UiSkin.Paper;
        paper.raycastTarget = false;
        var drop = cardFrame.gameObject.AddComponent<Shadow>();
        drop.effectColor = new Color(0f, 0f, 0f, .55f);
        drop.effectDistance = new Vector2(4f, -8f);
        var pictureRect = new GameObject("Picture", typeof(RectTransform)).GetComponent<RectTransform>();
        pictureRect.SetParent(cardFrame, false);
        pictureRect.anchorMin = pictureRect.anchorMax = pictureRect.pivot = new Vector2(.5f, 1f);
        pictureRect.anchoredPosition = new Vector2(0f, -PhotoEdge);
        pictureRect.sizeDelta = new Vector2(PhotoWidth, PhotoHeight);
        cardPicture = pictureRect.gameObject.AddComponent<RawImage>();
        cardPicture.raycastTarget = false;
        cardFoot = Label("Foot", cardFrame, Vector2.zero, new Vector2(PhotoWidth, PhotoFoot), 28f, PhotoInk, font);
        cardFoot.fontStyle = UiSkin.SemiBold;
        RectTransform foot = cardFoot.rectTransform;
        foot.anchorMin = foot.anchorMax = new Vector2(.5f, 0f);
        foot.pivot = new Vector2(.5f, .5f);
        foot.anchoredPosition = new Vector2(0f, PhotoFoot * .5f);
        cardFrame.gameObject.SetActive(false);
    }

    void ShowCardPicture(Texture picture, string footWords)
    {
        if (cardFrame == null || picture == null) return;
        cardPicture.texture = picture;
        cardFoot.text = footWords ?? "";
        cardFrame.gameObject.SetActive(true);
        if (title != null) title.rectTransform.anchoredPosition = new Vector2(0f, TitleOverPhoto);
        if (subtitle != null)
        {
            subtitle.rectTransform.anchoredPosition = new Vector2(0f, LinesUnderPhoto);
            subtitle.rectTransform.sizeDelta = new Vector2(1300f, 150f);
        }
    }

    // The card has gone: the picture let go, "Caught." and its lines back where every other caption sits.
    void HideCardPicture()
    {
        if (cardFrame != null)
        {
            cardFrame.gameObject.SetActive(false);
            cardPicture.texture = null;
        }
        CaughtPicture.Let(cardTexture);
        cardTexture = null;
        if (title != null) title.rectTransform.anchoredPosition = TitleAlone;
        if (subtitle != null)
        {
            subtitle.rectTransform.anchoredPosition = LinesAlone;
            subtitle.rectTransform.sizeDelta = LinesAloneSize;
        }
    }

    // After the night (or a night that couldn't begin): the recap's own Open Tomorrow. The morning is
    // saved with the night's doings, then opens; if it can't be saved, the recap comes back with the
    // error, and its button goes straight to tomorrow. Whatever happens, the screen comes back and the
    // cycle returns to the day.
    IEnumerator Tomorrow()
    {
        DayClock clock = DayClock.Instance;
        bool tomorrow = false;
        bool opened = Safely("opening tomorrow", () =>
        {
            if (clock != null && clock.DayOver)
                tomorrow = recap != null ? recap.ContinueAfterNight() : clock.TryNextDay();
        });
        // An error opening tomorrow: the recap again, rather than a closed day with no way on.
        if (!opened && clock != null && clock.DayOver && recap != null)
            Safely("showing the recap again", recap.ShowAgain);
        HideCardPicture();   // 16 Nov 2026 (FX6): the Caught card's picture goes with the card
        // The day intro (13 Oct 2026) names the day itself: the night's caption keeps only "Morning" when it will play.
        if (tomorrow) Caption(DayIntro.WouldPlay ? "" : Weekdays.Label(clock.Day), "Morning");
        yield return new WaitForSecondsRealtime(tomorrow ? 1.3f : .2f);
        yield return Fade(0f, .9f);
        Caption("", "");
        recap = null;
        Now = Phase.Day;
        ending = false;
    }

    void PutTheNightAway()
    {
        RemoveTheDoorway();
        NightWalk walk = NightWalk.Instance;
        if (walk != null) walk.End();
        GoHome();
    }

    // One step of nightfall or the morning. An error is logged and the rest carries on: a coroutine
    // that throws stops where it is, and the screen would stay dark for good.
    static bool Safely(string what, System.Action step)
    {
        try
        {
            step?.Invoke();
            return true;
        }
        catch (System.Exception e)
        {
            Debug.LogError($"[Night] Something went wrong with {what}; carrying on. {e.GetType().Name}: {e.Message}");
            Debug.LogException(e);
            return false;
        }
    }

    // Back where the day starts (behind the counter), the way PlayerInteractor moves Ace: with the
    // CharacterController off for the jump.
    static void GoHome()
    {
        if (haveHome) Put(homePosition, homeRotation);
    }

    /// <summary>Ace, put at <paramref name="spot"/> and facing its way (the body too, at once): the back door, Night 0's start.</summary>
    public static void Put(Transform spot)
    {
        if (spot != null) Put(spot.position, Quaternion.Euler(0f, spot.eulerAngles.y, 0f));
    }

    static void Put(Vector3 position, Quaternion rotation)
    {
        PlayerMovement ace = FindAnyObjectByType<PlayerMovement>();
        if (ace == null) return;
        var controller = ace.GetComponent<CharacterController>();
        bool was = controller != null && controller.enabled;
        if (controller != null) controller.enabled = false;
        ace.transform.SetPositionAndRotation(position, rotation);
        if (controller != null) controller.enabled = was;
        ace.ClearInput();
        AceBody body = ace.GetComponent<AceBody>();
        if (body != null) body.FaceToward(position + rotation * Vector3.forward, snap: true);
    }

    /// <summary>A blink through a door is under way (Ace is on one side or the other, behind the black): what follows Ace's
    /// side of the door waits for it (NightZero's step).</summary>
    public static bool Blinking => Instance != null && Instance.blinking;

    /// <summary>
    /// Through a door at night (the café's back door): a quick dip to black, and Ace is at <paramref name="to"/>, facing
    /// its way. False while another is under way, or with no night on.
    /// </summary>
    public static bool Through(Transform to) => Through(to, null);

    /// <summary>
    /// The same blink, with <paramref name="atBlack"/> done the moment Ace is put through, still under the black (16 Nov 2026:
    /// Grace's front door leads to her house, a set of its own 900 m off: the camera cuts to it and the house's view starts there,
    /// GraceHouse).
    /// </summary>
    public static bool Through(Transform to, System.Action atBlack)
    {
        if (to == null || Instance == null || Instance.Now != Phase.Night || Instance.blinking || Instance.ending) return false;
        Instance.StartCoroutine(Instance.Blink(to, atBlack));
        return true;
    }

    IEnumerator Blink(Transform to, System.Action atBlack)
    {
        blinking = true;
        PlayerMovement.Hold(this);
        Safely("the door's sound", () => Sfx.Play2D("night.door"));
        yield return Fade(1f, .16f);
        Safely("going through the door", () => Put(to));
        if (atBlack != null) Safely("what goes with the door", atBlack);
        yield return new WaitForSecondsRealtime(.08f);
        yield return Fade(0f, .24f);
        PlayerMovement.Release(this);
        blinking = false;
    }

    void MakeTheDoorway()
    {
        if (doorway != null) return;
        var go = new GameObject("Call it a night (while the night runs)");
        go.transform.position = DoorwayCentre;
        var box = go.AddComponent<BoxCollider>();
        box.isTrigger = true;
        box.size = DoorwaySize;
        doorway = go.AddComponent<NightDoorway>();
    }

    void RemoveTheDoorway()
    {
        if (doorway != null) Destroy(doorway.gameObject);
        doorway = null;
    }

    // ---------- the screen: a fade, a caption, a note ----------

    IEnumerator Fade(float to, float seconds)
    {
        float from = curtain.alpha;
        curtain.blocksRaycasts = to > .5f;
        for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime)
        {
            curtain.alpha = Mathf.Lerp(from, to, Mathf.SmoothStep(0f, 1f, t / seconds));
            yield return null;
        }
        curtain.alpha = to;
    }

    void Caption(string big, string small)
    {
        if (title != null) title.text = big;
        if (subtitle != null) subtitle.text = small;
    }

    // A note on screen: now, or once the one up has had its time (a queue; the same words twice aren't queued twice).
    void ShowNote(string text, float seconds)
    {
        if (note == null) return;
        if (noteBox.gameObject.activeSelf)
        {
            if (note.text == text) return;
            foreach (Waiting w in waiting) if (w.text == text) return;
            waiting.Add(new Waiting { text = text, seconds = seconds });
            return;
        }
        PutUpNote(text, seconds);
    }

    void ShowNextNote()
    {
        if (waiting.Count == 0 || note == null) return;
        Waiting next = waiting[0];
        waiting.RemoveAt(0);
        PutUpNote(next.text, next.seconds);
    }

    void PutUpNote(string text, float seconds)
    {
        note.text = text;
        // As wide as its words (the skin's band, not a bar across the screen), one or two lines.
        Vector2 words = note.GetPreferredValues(text, NoteTextWidth, 0f);
        float width = Mathf.Clamp(Mathf.Ceil(words.x) + 2f * NotePadX, 360f, NoteTextWidth + 2f * NotePadX);
        float height = Mathf.Max(64f, Mathf.Ceil(words.y) + 2f * NotePadY);
        noteBox.sizeDelta = new Vector2(width, height);
        note.rectTransform.sizeDelta = new Vector2(width - 2f * NotePadX, height - 2f * NotePadY);
        noteBox.gameObject.SetActive(true);
        // Never shorter than a slow reader needs, whatever the caller asked for.
        noteUntil = UiClock.Now + Mathf.Max(Mathf.Max(1f, seconds), NoteSeconds(text));
    }

    // Everything down, the waiting ones too (the morning, the caught card: nothing from the night stays on over them).
    void HideNote()
    {
        if (noteBox != null) noteBox.gameObject.SetActive(false);
        waiting.Clear();
    }

    void BuildScreen()
    {
        var canvasObject = new GameObject("Night cycle screen", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
        canvasObject.transform.SetParent(transform, false);
        var canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 90;
        var scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = .5f;
        // The UI skin (playtest 3, session 3): its lettering, the curtain a warm near-black, the note on the skin's band.
        TMP_FontAsset font = UiSkin.Font;

        RectTransform curtainRect = Stretch("Curtain", canvasObject.transform);
        curtain = curtainRect.gameObject.AddComponent<CanvasGroup>();
        curtain.alpha = 0f;
        curtain.blocksRaycasts = false;
        curtain.interactable = false;
        var black = curtainRect.gameObject.AddComponent<Image>();
        black.color = new Color(.035f, .03f, .028f, 1f);
        title = Label("Title", curtainRect, new Vector2(0f, 40f), new Vector2(1400f, 110f), 76f, UiSkin.BandText, font);
        title.fontStyle = FontStyles.Bold;
        title.characterSpacing = 4f;
        subtitle = Label("Subtitle", curtainRect, new Vector2(0f, -40f), new Vector2(1300f, 90f), 30f, UiSkin.BandFaint, font);
        BuildCardPicture(curtainRect, font);   // 16 Nov 2026 (FX6): the Caught card's picture, hidden until a catch

        // Above the prompt ("[E]  Take Barnaby", "[F]  Serve at counter": bottom middle, about 180-220 up),
        // so a note never sits on it: by day too, when Grace's print is noted as her conversation closes.
        noteBox = new GameObject("Note", typeof(RectTransform)).GetComponent<RectTransform>();
        noteBox.SetParent(canvasObject.transform, false);
        noteBox.anchorMin = noteBox.anchorMax = new Vector2(.5f, 0f);
        noteBox.pivot = new Vector2(.5f, 0f);
        noteBox.anchoredPosition = new Vector2(0f, 250f);
        noteBox.sizeDelta = new Vector2(NoteTextWidth + 2f * NotePadX, 64f);
        UiSkin.Paint(noteBox, UiSkin.Band, UiSkin.Radius);
        var lift = noteBox.gameObject.AddComponent<Shadow>();
        lift.effectColor = new Color(0f, 0f, 0f, .35f);
        lift.effectDistance = new Vector2(0f, -3f);
        // 26 Oct 2026 (Readability; her ask: "your text needs to be bolder"; the gather: the night's notes at 25 px): 28, semibold.
        note = Label("Text", noteBox, Vector2.zero, new Vector2(NoteTextWidth, 60f), 28f, UiSkin.BandText, font);
        note.fontStyle = UiSkin.SemiBold;
        noteBox.gameObject.SetActive(false);
    }

    const float NoteTextWidth = 1100f, NotePadX = 30f, NotePadY = 14f;

    static RectTransform Stretch(string name, Transform parent)
    {
        var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        return rect;
    }

    static TMP_Text Label(string name, Transform parent, Vector2 position, Vector2 size, float fontSize, Color colour, TMP_FontAsset font)
    {
        var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = new Vector2(.5f, .5f);
        rect.pivot = new Vector2(.5f, .5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        var text = rect.gameObject.AddComponent<TextMeshProUGUI>();
        if (font != null) text.font = font;
        text.fontSize = fontSize;
        text.color = colour;
        text.alignment = TextAlignmentOptions.Center;
        text.textWrappingMode = TextWrappingModes.Normal;
        text.raycastTarget = false;
        text.richText = true;
        return text;
    }

    public string Describe() =>
        $"Night cycle: {Now}; {NightsThisSession} night(s) this session, the last one ended: {(LastEnding.Length > 0 ? LastEnding : "not yet")}; " +
        $"call it a night {(HasDoorway ? "inside the café's door" + (beenOut ? "" : " (once Ace has been out)") : "not offered")}; follows the day: {FollowsTheDay}." +
        (NightZero.Instance != null ? " " + NightZero.Instance.Describe() : "") + (Lodger.Instance != null ? " " + Lodger.Instance.Describe() : "");
}
