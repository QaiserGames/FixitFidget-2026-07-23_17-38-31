using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// ---------------------------------------------------------------------------
// BARKS: SHORT LINES NEAR WHOEVER SAYS THEM (claude/foundation-pass-build-plan.md §5, agreed 5 Oct 2026)
//
// The night's cast speaks through these (conversations don't open once the day is over): the man at the
// bins, Ace muttering, a neighbour at a window, and in chunk C Grace's "Hm?". By day the man's morning
// visit uses them too.
//
// What a line looks like (option A of the mock-up, Mansoor's pick):
//   * pinned to the speaker's head on screen, the same size at any zoom and in first person (30 px at
//     1080p, the subtitles' size), on a dark rounded band with a thin bar in the speaker's colour; no
//     name: the bar and the position say who;
//   * heard through walls (it's a sound, not a sign); off screen, it clamps to the screen's edge with a
//     small arrow pointing to the speaker;
//   * Ace's own lines sit over Ace's head overhead, and at the bottom of the screen in first person;
//   * hidden while a conversation, the recap, the notebook or a station's close-up has the screen, and
//     the clock stops while hidden (nothing is missed).
// Who says what, when: BarkRules (reading time, ambient throttle, pools) and the Night lines asset.
//
//   Barks.Say(speaker, id, text)        a line now (a reaction, a one-off); heard within Hearing of Ace
//   Barks.SayFrom(speaker, id, situation) an ambient line from the speaker's pool, throttled
//   Barks.SayAce(text)                  Ace muttering
//   Barks.Play(sceneId, who)            a scene from the asset: lines in order; Ace held if the scene says (optionally
//                                       led by one line from code: the man's verdict before tonight's ask)
//   Barks.PlayLines(lines, hold, who)   the same, from code
//   Barks.PoolLine(id, situation)       the next line of a pool, without saying it (a scene's lead line)
//
// Ace answers (6 Oct 2026, claude/the-man-at-the-bins-story.md §4): where a held scene from the asset has a choice
// after one of its lines, the scene waits once that line is up and Ace's two replies come up as chips where Ace's
// own line would be (over Ace's head; at the bottom in first person). The reply picked is said by Ace, then the line
// said back, and the scene goes on; the caller hears which (to nudge the man's warmth).
//
// ONE WAY TO CHOOSE (playtest 7, 19 Oct 2026; his girlfriend on a PlayStation pad: "Square or triangle?... we were already
// doing the up and down and all of a sudden we're doing..."): the night's replies work exactly like the day's
// (ConversationController). One reply is highlighted (► and the Cross / E icon on it, in the brand's light green); up and
// down move it (D-pad up / down, the left stick one step a push, W / S, the arrows); Cross / E / Enter / a click takes it;
// the day's footer sits under the chips. 1 / 2 still pick directly. Square / Triangle no longer pick and the chips no
// longer show them. The 0.2 s guard stays: the press that brought the chips up can't also pick. This reverses the 6 Oct
// rule "E never picks one" (a press meant to move a line on can't answer for Ace): the guard keeps that press from
// answering, and one way to choose everywhere beats the rule. His to overrule. While Ace is choosing the notebook ignores
// D-pad up (NightNotebook) and the overhead's wheel zoom should too (CafeViewMode).
//
// A LINE'S PICTURE, BESIDE ITS WORDS (1 Nov 2026, his playtest). Grace's order read `<sprite name="drink_latte"> A latte,
// please. No sugar. Life p…` (N081, 19:44: "sprite name equals drink latte ... now I have no idea what drink she wants"), and
// Saamin's and Priya's the same: the order line carried its drink's picture as a tag inside its words, Say had no way to
// pass a picture, and the plate draws its words plain, so the tag showed as letters and ate the room the words needed (the
// two-line cap then cut "Life p…"). And his gnome ask's chip, drawn inside the words since 26 Oct, stood taller than the line
// and sat on "alley" in the line under it (N069, 16:38: "it looks like the icon is going over 'alley'"). So a line's picture
// never goes inside its words now: Say, Play and the rest pass it as the line's icon (a name on the icon sheet: a note_*
// chip, a drink_* cup), and the plate draws it as its own picture in its left margin, the words indented beside it on every
// line (IconSide, IconGap). The words are always plain. A <sprite> tag that still arrives inside a line's words is lifted
// out (the first becomes the line's picture when it has none), so a tag can never show as letters on a plate, whoever sent
// it. The 26 Oct rule holds: a picture never costs the words a line (else the plate may widen to AskMaxWidth; else the
// words go alone, as before).
//
// CLEAR OF THE HUD (1 Nov 2026, his playtest; Observer B counted plates over the window's sky and clock eight times): a
// plate that would cover one of the HUD's pieces across the top (the window, the column with the sign and the jar, the
// toast, the tickets: HudCorners.TopPieces) moves down under it, its arrow pointing to the speaker.
//
// A HELD SCENE OWNS THE SCREEN (his playtest of 6 Nov 2026, M41: "I had the notebook open, I just binned it... It came froze...
// I couldn't do anything with the controller"; his fix 3.1). The night's page hides the barks (above: nothing is missed), and
// the deal opens on a line Ace answers, so with the page open it was "choosing" from its first frame with its words hidden, its
// chips never up and its clock stopped, while the page wouldn't close over a choice: the pad was dead. Each rule was sound alone;
// together they locked. Now a scene that holds Ace closes the night's page as it begins (NightNotebook.CloseForScene), the way a
// talk by day has the screen, and the page closes on its key or ○ whatever plays behind it (NightNotebook). The press that closes
// the page is the page's: no reply moves or is taken on that frame. A pad's presses answer whether or not the window has the
// focus (as they already moved a line on: MoveOnPressed); only the keys and the mouse wait for it.
//
// EVERY THANK-YOU ON THE ORDER'S PLATE (7 Nov 2026, Round 5; his D8 A of 1 Nov: "no tilted world text: every thank-you and reply
// goes through the same plate as the order"). Grace's Day 2 thank-you was a tilted gold line running off the screen behind the
// clock (F1156-1157) and Priya's "Of course, take your time" tilted yellow text by a ceiling lamp (F2120): a customer's own lines
// were world text over their head (CustomerBrain's speech bubble). They come here now, onto the plate her order was called on,
// flat to the screen and clear of the HUD, at any zoom; only a storm-out keeps its world bubble (the Bible's lock: "StormOut uses
// world-space bubbles"). A thank-you can be a full sentence (dialogue aims for 90 characters, never over 150), so a line that
// would take more than two lines on the 560 px plate takes the wider plate (AskMaxWidth, as an ask with a picture does), and
// as many lines there as its words need, up to MostLines (five), before it would ever end in an ellipsis: the words are read
// whole. (On his Mac a 148-character line is four lines in the skin's lettering there, five in the reading set, whose letters
// and words stand further apart; the plate takes only what its words need.)
// READING (the same day; his D8 A's dyslexia-friendly text): the plates' and the replies' words take the reading set when
// Settings' toggle is on (UiSkin.Reading: Open Sans, the BDA guide's spacing); every size is measured in the font in use.
//
// NEVER ON THE FACE (8 Nov 2026, Round 6 fix C3; the director's review of run 2, §5: "the bubble covers his eyes, so the turn can't be
// seen"; his words: "look → name → talk", and of the whole round "everything i say must LOOK exceptional on both first person and
// isometric"). In first person, a step and a half from a seated guest, the head point (the head bone and Head Clearance) is near the
// top of the screen, so the plate over it ran into the clock; Inside and ClearOfHud then pushed it down under the clock, onto the
// guest's forehead and eyes (talk-first-person: the plate at y 185-265 over Hector's face), with its arrow pointing back up at the
// clock. The turn to Ace, made for exactly that moment, was hidden. Now, in first person, a person's line that would be pushed off
// its place over their head and onto their face (FaceOnScreen: the head's box from its bone, generous) goes BESIDE the head instead,
// on the side with more room (then the other), level with the mouth and clear of the HUD's top pieces and the Now card, its tail on
// the plate's near edge pointing at the side of the head (ByTheFace); only if neither side has room, under the chin with its tail up.
// Where the plate fits over the head it sits there as it always has (a far speaker, a head lower on the screen), its tail down at the
// head point. From the roof nothing changes: Walter's clue over his head was a Match. The plate's width and its words' size are the
// shared look, untouched.
//
// Built in code on a screen canvas of its own (nothing in the scene changes). One object per Play session.
// The pinning (head point, edge clamp, arrow) is what chunk C's mark ("?" over Grace) will use too.
// ---------------------------------------------------------------------------
[DefaultExecutionOrder(900)]
public sealed class Barks : MonoBehaviour
{
    public const string AceId = "ace";
    const int ViewCount = 4;

    // 15 Nov 2026 (the UI pass): what people say is one size everywhere (UiSkin.Speech: 30 px at Medium, as the plates were;
    // the panel came up to it). The canvas is one of the HUD's (drawn at the player's UI size), so the band's widest is
    // written at Large too: 652 here is the 560 px it was, at Medium.
    [Header("How it looks (canvas units: the HUD's, at Large)")]
    public float fontSize = UiSkin.Speech;
    [Tooltip("The widest a band can be; longer lines wrap to a second line, then end with an ellipsis.")]
    public float maxWidth = 652f;
    // The UI skin's band and its writing (playtest 3, session 3): the phone's warm ink, see-through, and its cream.
    public Color bandColour = UiSkin.Band;
    public Color textColour = UiSkin.BandText;
    [Tooltip("Lines in a scene that someone else has answered stay up at this strength until they go.")]
    [Range(.2f, 1f)] public float answeredAlpha = .55f;
    [Header("Where it sits")]
    [Tooltip("Above the head bone (metres).")]
    public float headClearance = .32f;
    [Tooltip("Kept clear at the screen's edges, for the clock at the top and the controls line at the bottom (reference pixels).")]
    public float edgeMargin = 18f, topReserve = 92f, bottomReserve = 120f;
    [Tooltip("Ace's own lines in first person sit here (reference pixels from the bottom; above the night's note).")]
    public float selfLineY = 330f;
    [Header("Timing")]
    public float fadeIn = .15f, fadeOut = .3f;
    [Tooltip("A scene's line can be moved on with E once it has been up this long (seconds).")]
    public float sceneMinLine = .45f;
    [Tooltip("A short beat after each scene line's reading time before the next one.")]
    public float sceneBeat = .25f;
    [Header("Who hears it")]
    [Tooltip("Ambient lines and reactions farther than this from Ace aren't heard (metres). A scene's lines always are.")]
    public float hearing = 12f;

    // ---- the parts of one line on screen ----
    sealed class View
    {
        public RectTransform root, bandRect, accentRect, textRect, tailRect, arrowRect, iconRect;
        public CanvasGroup group;
        public Image band, accent, tail, arrow, iconImage;
        public TextMeshProUGUI text;
        public bool active, self, scene, answered, clamped, slotted, tailShown;
        public bool iconShown;     // 1 Nov 2026: the picture is drawn in the plate's margin (it costs the words no line)
        public Transform speaker;
        public string speakerId = "", line = "";
        public string icon = "";   // 26 Oct 2026 (Icons on notes): the line's picture (a NoteIcons chip, a drink's cup), or ""
        public float shownAt, holdUntil, alpha;
        public Vector2 size, anchor;
        public Rect placed;
        // 8 Nov 2026 (fix C3; the header's NEVER ON THE FACE): in first person, the speaker's head on the screen (this canvas's units;
        // empty when unknown), where the plate sits by it when it couldn't sit over it, the point its tail aims at, and the tail's tip.
        public Rect face;
        public Side side;
        public Vector2 aim, tip;
        public bool turned;        // its tail was moved to a side for a face (put back under the plate's middle when it isn't)
    }

    // Where a plate sits by its speaker's head in first person (8 Nov 2026, fix C3): over the head point (as always), beside the head
    // on its left or its right, or under the chin.
    public enum Side { Over, LeftOf, RightOf, Under }

    sealed class ScenePlay
    {
        public readonly List<string> speakers = new List<string>();
        public readonly List<string> texts = new List<string>();
        public readonly List<string> ids = new List<string>();   // the lines' ids ("" for a line made in code)
        public NightLines.Scene from;                             // the asset's scene (for its choices), or null
        public bool hold;
        public Func<string, Transform> who;
        public Action<int, string> onLine;
        public Action<string> onLineId;
        public Action<NightLines.Choice, int> onReply;
        public Action onDone;
        public int index = -1;
        public float startedAt, lineStarted, lineEnds;
        public NightLines.Choice choosing;                        // waiting for Ace's reply to the line that's up
        public float choiceFrom;                                  // when the replies come up (seconds of barks)
        public int highlighted;                                   // the reply Cross / E takes (up and down move it)
    }

    // Ace's two replies while a scene waits for one (the chips).
    sealed class Chip
    {
        public RectTransform root;
        public Image band, accent;
        public TextMeshProUGUI text;
        public Vector2 size;
        public string line = "";   // the reply's words (drawn again when the highlight moves)
    }

    public static Barks Instance { get; private set; }
    /// <summary>The rules this session's barks follow (the dials can be changed live).</summary>
    public BarkRules Rules { get; } = new BarkRules();

    Canvas canvas;
    RectTransform canvasRect;
    readonly View[] views = new View[ViewCount];
    readonly View[] order = new View[ViewCount + 1];   // the lines up, and the replies' chips while Ace answers
    readonly Chip[] chips = new Chip[2];
    View chipStack;                                     // where the chips sit, placed like one of Ace's lines
    CanvasGroup chipsGroup;
    TextMeshProUGUI chipFooter;                         // the day's footer under the chips: how to choose, how to say it
    bool chipsUp, stickArmed = true;
    Sprite triangle;
    TMP_FontAsset font;
    Camera cam;
    CafeViewMode viewMode;
    Transform ace;
    ScenePlay scene;
    float clock;            // seconds of barks: stops while they're hidden
    bool hidden, wasNight;
    readonly Dictionary<Transform, Transform> heads = new Dictionary<Transform, Transform>();
    readonly Dictionary<Transform, float> headSearched = new Dictionary<Transform, float>();
    readonly Dictionary<Transform, Renderer[]> bodies = new Dictionary<Transform, Renderer[]>();

    // ================================================================== the API

    /// <summary>The barks of this Play session (made on first use; nothing outside Play).</summary>
    public static Barks Ensure()
    {
        if (Instance != null) return Instance;
        if (!Application.isPlaying) return null;
        var go = new GameObject("Barks (this Play session)") { hideFlags = PlaySessionLeftovers.RuntimeFlags };
        return go.AddComponent<Barks>();
    }

    /// <summary>
    /// A line now, from <paramref name="speaker"/> (a reaction, a one-off): not throttled, but only heard within
    /// Hearing of Ace. <paramref name="seconds"/> 0 means its reading time. <paramref name="icon"/> is the line's picture, a
    /// name on the icon sheet ("drink_latte", "note_gnome"; "" for none): drawn beside the words, never inside them (1 Nov
    /// 2026: a customer's order wears its drink this way). False if nobody heard it.
    /// </summary>
    public static bool Say(Transform speaker, string speakerId, string text, float seconds = 0f, string icon = "")
    {
        Barks b = Ensure();
        return b != null && b.Show(speaker, speakerId, text, seconds, scene: false, self: false, needHearing: true, icon: icon);
    }

    /// <summary>An ambient line from the speaker's pool for <paramref name="situation"/> (Night lines), throttled.</summary>
    public static bool SayFrom(Transform speaker, string speakerId, string situation)
    {
        Barks b = Ensure();
        NightLines lines = NightLines.Current;
        if (b == null || lines == null || speaker == null) return false;
        IReadOnlyList<NightLines.Line> pool = lines.Pool(speakerId, situation);
        if (pool.Count == 0 || !b.MayAmbient(speaker, speakerId)) return false;
        int i = b.Rules.Next(NightLines.PoolKey(speakerId, situation), pool.Count);
        return b.Ambient(speaker, speakerId, pool[i].text);
    }

    /// <summary>
    /// The next line of <paramref name="speakerId"/>'s pool for <paramref name="situation"/>, in the pool's order (every
    /// line once before any repeats), without saying it: a scene's lead line, or one of a scene made in code. "" if none.
    /// </summary>
    public static string PoolLine(string speakerId, string situation)
    {
        Barks b = Ensure();
        NightLines lines = NightLines.Current;
        if (b == null || lines == null || string.IsNullOrEmpty(situation)) return "";
        IReadOnlyList<NightLines.Line> pool = lines.Pool(speakerId, situation);
        return pool.Count == 0 ? "" : pool[b.Rules.Next(NightLines.PoolKey(speakerId, situation), pool.Count)].text;
    }

    /// <summary>An ambient line with this text, throttled like a pool's (for code-made lines and the checks).</summary>
    public static bool SayAmbient(Transform speaker, string speakerId, string text)
    {
        Barks b = Ensure();
        return b != null && speaker != null && b.MayAmbient(speaker, speakerId) && b.Ambient(speaker, speakerId, text);
    }

    /// <summary>Ace's own line (Ace muttering): over Ace's head overhead, at the bottom of the screen in first person.</summary>
    public static bool SayAce(string text, float seconds = 0f)
    {
        Barks b = Ensure();
        return b != null && b.Show(b.Ace, AceId, text, seconds, scene: false, self: true, needHearing: false);
    }

    /// <summary>
    /// Plays a scene from the Night lines asset: its lines in order, each for its reading time (E moves on
    /// sooner), Ace held still if the scene says so. <paramref name="who"/> gives each speaker's transform (Ace
    /// is found by itself). <paramref name="onLineId"/> hears each line's id as it comes up (what happens on a
    /// line: the notebook changing hands), and <paramref name="onReply"/> which reply Ace picked at a choice (0 or
    /// 1). <paramref name="leadText"/>, said by <paramref name="leadSpeaker"/>, comes first (a line from code: the
    /// man's verdict on the day before tonight's ask). False if another scene is playing or the scene isn't there.
    /// </summary>
    public static bool Play(string sceneId, Func<string, Transform> who, Action<int, string> onLine = null, Action onDone = null,
                            Action<string> onLineId = null, Action<NightLines.Choice, int> onReply = null,
                            string leadSpeaker = null, string leadText = null)
    {
        Barks b = Ensure();
        NightLines lines = NightLines.Current;
        NightLines.Scene s = lines != null ? lines.FindScene(sceneId) : null;
        if (b == null || s == null || b.scene != null) return false;
        var play = new ScenePlay { hold = s.holdAce, who = who, onLine = onLine, onDone = onDone, onLineId = onLineId, onReply = onReply, from = s };
        if (!string.IsNullOrWhiteSpace(leadText) && !string.IsNullOrEmpty(leadSpeaker))
        {
            play.speakers.Add(leadSpeaker);
            play.texts.Add(leadText);
            play.ids.Add("");
        }
        foreach (string id in s.lines)
        {
            NightLines.Line line = lines.FindLine(id);
            if (line == null || string.IsNullOrWhiteSpace(line.text)) continue;
            play.speakers.Add(line.speaker);
            play.texts.Add(line.text);
            play.ids.Add(line.id);
        }
        return b.Begin(play);
    }

    /// <summary>A scene from code: <paramref name="speakerIds"/> and <paramref name="texts"/> pair up, in order.</summary>
    public static bool PlayLines(IReadOnlyList<string> speakerIds, IReadOnlyList<string> texts, bool holdAce, Func<string, Transform> who,
                                 Action<int, string> onLine = null, Action onDone = null)
    {
        Barks b = Ensure();
        if (b == null || b.scene != null || speakerIds == null || texts == null) return false;
        var play = new ScenePlay { hold = holdAce, who = who, onLine = onLine, onDone = onDone };
        for (int i = 0; i < Mathf.Min(speakerIds.Count, texts.Count); i++)
        {
            if (string.IsNullOrWhiteSpace(texts[i])) continue;
            play.speakers.Add(speakerIds[i]);
            play.texts.Add(texts[i]);
            play.ids.Add("");
        }
        return b.Begin(play);
    }

    public static bool ScenePlaying => Instance != null && Instance.scene != null;
    /// <summary>The scene waits for Ace's reply (its chips are up, or about to be).</summary>
    public static bool Choosing => Instance != null && Instance.scene != null && Instance.scene.choosing != null;
    /// <summary>The replies' chips are on screen and can be picked.</summary>
    public static bool ChipsUp => Instance != null && Instance.chipsUp;
    /// <summary>The reply Cross / E would take now (0 or 1), or -1 while Ace isn't choosing (for the checks).</summary>
    public static int Highlighted => Choosing ? Instance.scene.highlighted : -1;
    /// <summary>Move the highlight up (-1) or down (+1), as the D-pad does (for the checks). False if Ace isn't choosing.</summary>
    public static bool MoveHighlight(int by)
    {
        if (!Choosing || !Instance.chipsUp) return false;
        Instance.Highlight(Instance.scene.highlighted + by);
        return true;
    }
    /// <summary>Take the highlighted reply, as Cross / E does (for the checks). False if Ace isn't choosing, or the chips are too new.</summary>
    public static bool PickHighlighted()
    {
        if (!Choosing || !Instance.chipsUp || Instance.clock - Instance.scene.choiceFrom < PickGuard) return false;
        Instance.Pick(Instance.scene.highlighted);
        return true;
    }
    /// <summary>Seconds after the chips come up before any press can pick: the press that brought them up can't also pick.</summary>
    public const float PickGuard = .2f;
    /// <summary>The text of reply 0 or 1 while Ace is choosing (for the checks), or "".</summary>
    public static string ReplyText(int reply)
    {
        NightLines.Choice c = Instance != null && Instance.scene != null ? Instance.scene.choosing : null;
        NightLines.Line line = c != null && NightLines.Current != null ? NightLines.Current.FindLine(reply == 0 ? c.first.line : c.second.line) : null;
        return line != null ? line.text : "";
    }
    /// <summary>Pick reply 0 or 1 now, as 1 or 2 would (for the checks). False if Ace isn't choosing.</summary>
    public static bool Choose(int reply)
    {
        if (!Choosing || reply < 0 || reply > 1) return false;
        Instance.Pick(reply);
        return true;
    }
    /// <summary>
    /// The frame a scene that held Ace ended: the press that moved its last line on was the scene's, so nothing else
    /// takes it that frame (PlayerInteractor: "Call it a night" never answers the deal's last E).
    /// </summary>
    public static int SceneEndedFrame { get; private set; } = -1;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetSceneEnd() => SceneEndedFrame = -1;

    /// <summary>Where the replies' chips are on screen, in pixels (for the checks); empty while they're down.</summary>
    public static Rect ChipsOnScreen
    {
        get
        {
            if (Instance == null || !Instance.chipsUp || Instance.chipStack == null || Instance.chipStack.root == null) return Rect.zero;
            var corners = new Vector3[4];
            Instance.chipStack.root.GetWorldCorners(corners);
            return Rect.MinMaxRect(corners[0].x, corners[0].y, corners[2].x, corners[2].y);
        }
    }

    /// <summary>The line the scene is on (0-based; -1 with no scene).</summary>
    public static int SceneLine => Instance != null && Instance.scene != null ? Instance.scene.index : -1;
    /// <summary>Move the scene on, as E does (for the checks). Not while Ace is choosing: only a reply moves that on.</summary>
    public static void Advance() { if (Instance != null && Instance.scene != null && Instance.scene.choosing == null) Instance.NextLine(); }
    public static void StopScene() { if (Instance != null) Instance.EndScene(false); }
    /// <summary>Every line off the screen, the scene stopped.</summary>
    public static void ClearAll() { if (Instance != null) Instance.Clear(); }
    /// <summary>How many lines are up (fading ones included).</summary>
    public static int Showing => Instance != null ? Instance.CountShowing() : 0;
    /// <summary>Barks are hidden right now (a conversation, the recap, the notebook, a close-up, a pause).</summary>
    public static bool Hidden => Instance != null && Instance.hidden;

    /// <summary>For the checks: where the line of <paramref name="speaker"/> is, in screen pixels.</summary>
    public static bool TryGetShown(Transform speaker, out Shown shown)
    {
        shown = default;
        if (Instance == null) return false;
        foreach (View v in Instance.views)
        {
            if (!v.active || v.speaker != speaker) continue;
            float s = Instance.canvas != null && Instance.canvas.scaleFactor > 0f ? Instance.canvas.scaleFactor : 1f;
            shown = new Shown
            {
                text = v.line, icon = v.iconShown ? v.icon : "", alpha = v.group.alpha, clamped = v.clamped, slotted = v.slotted, tail = v.tailShown,
                arrow = v.arrowRect.gameObject.activeSelf,
                anchor = v.anchor * s,
                band = new Rect(v.placed.x * s, v.placed.y * s, v.placed.width * s, v.placed.height * s),
                tip = v.tip * s,
                // 8 Nov 2026 (fix C3): by the face in first person (the header's NEVER ON THE FACE).
                face = new Rect(v.face.x * s, v.face.y * s, v.face.width * s, v.face.height * s),
                side = v.side, aim = v.aim * s,
                drawn = v.text != null ? v.text.text : "", richText = v.text != null && v.text.richText,
                truncated = v.text != null && v.text.isTextTruncated,
                lines = v.text != null ? v.text.maxVisibleLines : 0, font = v.text != null && v.text.font != null ? v.text.font.name : "",
                words = ScreenRect(v.textRect), picture = v.iconShown ? ScreenRect(v.iconRect) : Rect.zero,
            };
            return true;
        }
        return false;
    }

    public struct Shown
    {
        public string text;
        /// <summary>The line's picture as drawn beside its words (a NoteIcons name, a drink's "drink_latte"), or "" when none is drawn.</summary>
        public string icon;
        public float alpha;
        public bool clamped, slotted, tail, arrow;
        /// <summary>The speaker's head point projected (screen pixels), or the slot for Ace in first person.</summary>
        public Vector2 anchor;
        /// <summary>The band (screen pixels, from the bottom left) and the tail's tip (under it; 8 Nov 2026: or at its near edge, beside a face).</summary>
        public Rect band;
        public Vector2 tip;
        /// <summary>
        /// 8 Nov 2026 (fix C3): in first person, the speaker's head as Barks reckons it on the screen (screen pixels; empty overhead,
        /// for Ace's own lines, and for a speaker behind the camera); where the plate sits by it (Over: over the head point, as always;
        /// LeftOf / RightOf: beside the head, level with the mouth; Under: under the chin); and the point its tail aims at (the head
        /// point over it, the head's side beside it, the chin under it).
        /// </summary>
        public Rect face;
        public Side side;
        public Vector2 aim;
        /// <summary>1 Nov 2026 (the order-line check): the plate's text exactly as TextMesh Pro was given it, and whether it reads
        /// it as rich text (off: every "&lt;" in it is drawn as a letter).</summary>
        public string drawn;
        public bool richText;
        /// <summary>The words ran past the plate's two lines and end in an ellipsis ("Life p…").</summary>
        public bool truncated;
        /// <summary>7 Nov 2026: the most lines the plate shows (2, or as many as a long line needs on the wide plate, up to
        /// MostLines), and the font drawing it (the reading set's while Settings' dyslexia-friendly text is on).</summary>
        public int lines;
        public string font;
        /// <summary>The words' box and the picture's (screen pixels; the picture's is empty without one): side by side, never over each other.</summary>
        public Rect words, picture;
    }

    // A RectTransform on the barks' overlay canvas, in screen pixels from the bottom left.
    static Rect ScreenRect(RectTransform rect)
    {
        if (rect == null || !rect.gameObject.activeInHierarchy) return Rect.zero;
        var corners = new Vector3[4];
        rect.GetWorldCorners(corners);
        return Rect.MinMaxRect(corners[0].x, corners[0].y, corners[2].x, corners[2].y);
    }

    /// <summary>The head point a line is pinned to (for the checks and chunk C's mark).</summary>
    public static Vector3 HeadPointOf(Transform speaker) => Ensure() != null ? Instance.HeadPoint(speaker) : speaker != null ? speaker.position : Vector3.zero;

    // ================================================================== the life of a line

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        // Made on first use, which can be in the middle of a night (Grace's "Hm?" in a lab, the night's first line): that
        // isn't the night beginning, so the line that made it isn't cleared on its first frame (6 Oct, chunk C's check).
        wasNight = NightWalk.Instance != null && NightWalk.Instance.Active;
        Build();
    }

    void OnEnable() => Canvas.willRenderCanvases += Place;

    void OnDisable()
    {
        Canvas.willRenderCanvases -= Place;
        if (scene != null && scene.hold) PlayerMovement.Release(scene);
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
        // The rounded sprite and the shadowed material are the UI skin's, shared. 8 Nov 2026: so is the triangle now (the icons'
        // registry keeps it for the session, a file's or its painter's: IconLibrary), so nothing here is destroyed.
    }

    Transform Ace
    {
        get
        {
            if (ace == null)
            {
                PlayerMovement player = FindAnyObjectByType<PlayerMovement>();
                ace = player != null ? player.transform : null;
            }
            return ace;
        }
    }

    bool MayAmbient(Transform speaker, string speakerId) => Heard(speaker) && Rules.MayAmbient(speakerId, clock, scene != null);

    bool Ambient(Transform speaker, string speakerId, string text)
    {
        if (!Show(speaker, speakerId, text, 0f, scene: false, self: false, needHearing: true)) return false;
        Rules.SaidAmbient(speakerId, clock);
        return true;
    }

    bool Heard(Transform speaker)
    {
        Transform a = Ace;
        if (speaker == null) return false;
        if (a == null || speaker == a) return true;
        Vector3 d = speaker.position - a.position;
        return d.sqrMagnitude <= hearing * hearing;
    }

    bool Show(Transform speaker, string speakerId, string text, float seconds, bool scene, bool self, bool needHearing, string icon = "")
    {
        text = LiftPicture(text, ref icon);   // 1 Nov 2026 (N081): never a tag inside the words (see the header)
        if (string.IsNullOrWhiteSpace(text) || speaker == null && !self) return false;
        if (needHearing && !Heard(speaker)) return false;
        if (self && speaker == null) speaker = transform;   // no Ace in this scene: the line still shows (bottom slot)
        // One line per speaker: their new line takes their old one's place.
        View v = null;
        foreach (View x in views) if (x.active && x.speaker == speaker) { v = x; break; }
        if (v == null) foreach (View x in views) if (!x.active) { v = x; break; }
        if (v == null)
        {
            // All in use: the oldest line that isn't part of a scene goes (or, failing that, the oldest).
            foreach (View x in views) if (!x.scene && (v == null || x.shownAt < v.shownAt)) v = x;
            if (v == null) foreach (View x in views) if (v == null || x.shownAt < v.shownAt) v = x;
        }
        // 8 Nov 2026 (fix C3): a plate by a face keeps its place for the same speaker's next line; another speaker's starts over.
        if (v.speaker != speaker) v.side = Side.Over;
        v.active = true;
        v.self = self;
        v.scene = scene;
        v.answered = false;
        v.speaker = speaker;
        v.speakerId = speakerId ?? "";
        v.line = text;
        v.icon = icon ?? "";   // 26 Oct 2026 (Icons on notes)
        v.shownAt = clock;
        v.holdUntil = clock + (seconds > 0f ? seconds : Rules.ReadingSeconds(text));
        if (v.alpha <= .01f) v.alpha = 0f;
        v.root.gameObject.SetActive(true);
        Dress(v);
        Sfx.Play(Sound(speakerId), HeadPoint(speaker));
        return true;
    }

    // 1 Nov 2026 (his playtest, N081: `<sprite name="drink_latte"> A latte, please.` on Grace's plate). The plate draws its
    // words plain, so a picture's tag inside them would be drawn as its letters. Every <sprite name="..."> is taken out of the
    // words; the first becomes the line's picture when the caller gave it none. Lines without one are returned as they came.
    static readonly Regex SpriteTag = new Regex("<sprite\\s+name\\s*=\\s*\"?([^\"<>\\s]+)\"?\\s*>\\s*",
                                                RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    /// <summary>The words of <paramref name="text"/> with every sprite tag taken out; the first tag's name becomes
    /// <paramref name="icon"/> when that is empty (public for the checks).</summary>
    public static string LiftPicture(string text, ref string icon)
    {
        if (string.IsNullOrEmpty(text) || text.IndexOf("<sprite", StringComparison.OrdinalIgnoreCase) < 0) return text;
        string first = null;
        string words = SpriteTag.Replace(text, m =>
        {
            if (first == null) first = m.Groups[1].Value;
            return "";
        });
        if (string.IsNullOrEmpty(icon) && !string.IsNullOrEmpty(first)) icon = first;
        return words.Trim();
    }

    string Sound(string speakerId)
    {
        NightLines lines = NightLines.Current;
        NightLines.Speaker s = lines != null ? lines.FindSpeaker(speakerId) : null;
        return s != null && !string.IsNullOrEmpty(s.sound) ? s.sound : "bark." + speakerId;
    }

    Color ColourOf(string speakerId)
    {
        NightLines lines = NightLines.Current;
        NightLines.Speaker s = lines != null ? lines.FindSpeaker(speakerId) : null;
        if (s != null) return s.colour;
        return speakerId == AceId ? new Color(.31f, .70f, .53f) : new Color(.75f, .75f, .78f);
    }

    float viewSearched = -10f;

    void Update()
    {
        if (viewMode == null && Time.unscaledTime - viewSearched > 2f)
        {
            viewSearched = Time.unscaledTime;
            viewMode = FindAnyObjectByType<CafeViewMode>();
        }
        // The night ended (or began): what was said in it stays in it.
        bool night = NightWalk.Instance != null && NightWalk.Instance.Active;
        if (night != wasNight) { wasNight = night; if (scene == null) Clear(); }
        hidden = ShouldHide();
        if (canvas != null && canvas.enabled == hidden) canvas.enabled = !hidden;
        if (hidden) return;
        float dt = Time.unscaledDeltaTime;
        clock += dt;
        StepScene();
        foreach (View v in views)
        {
            if (!v.active) continue;
            float target = clock < v.holdUntil ? (v.answered ? answeredAlpha : 1f) : 0f;
            float rate = 1f / Mathf.Max(.01f, target > v.alpha ? fadeIn : fadeOut);
            v.alpha = Mathf.MoveTowards(v.alpha, target, rate * dt);
            v.group.alpha = v.alpha;
            if (clock >= v.holdUntil && v.alpha <= 0f) Retire(v);
        }
        if (chipsUp && chipsGroup.alpha < 1f) chipsGroup.alpha = Mathf.MoveTowards(chipsGroup.alpha, 1f, dt / Mathf.Max(.01f, fadeIn));
    }

    bool ShouldHide()
    {
        if (Time.timeScale <= 0f) return true;
        if (ConversationController.AnyOpen) return true;
        if (DayClock.Instance != null && DayClock.Instance.RecapOwnsInput) return true;
        NightWalk night = NightWalk.Instance;
        if (night != null && night.Active && night.NotebookPage != null && night.NotebookPage.Open) return true;
        // A station's close-up (the bench, the counter, an item): neither the overhead view nor walking first person.
        if (viewMode != null && viewMode.isActiveAndEnabled && !viewMode.OverheadShown && !viewMode.WalkingFirstPerson) return true;
        return false;
    }

    void Retire(View v)
    {
        v.active = false;
        v.speaker = null;
        v.line = "";
        v.alpha = 0f;
        v.group.alpha = 0f;
        v.root.gameObject.SetActive(false);
    }

    void Clear()
    {
        EndScene(false);
        foreach (View v in views) if (v.active) Retire(v);
    }

    int CountShowing()
    {
        int n = 0;
        foreach (View v in views) if (v.active) n++;
        return n;
    }

    // ================================================================== scenes

    bool Begin(ScenePlay play)
    {
        if (play.texts.Count == 0) return false;
        scene = play;
        play.startedAt = clock;
        if (play.hold)
        {
            PlayerMovement.Hold(play);
            // 6 Nov 2026 (3.1): a scene holding Ace has the screen; an open notebook page would hide it and stop its clock (the header).
            NightNotebook.CloseForScene();
        }
        NextLine();
        return true;
    }

    void StepScene()
    {
        if (scene == null) return;
        if (scene.choosing != null) { StepChoice(); return; }
        // E moves a scene on only while it holds Ace; otherwise E is Ace's (the scene keeps its reading pace).
        bool asked = scene.hold && clock - scene.startedAt >= .3f && clock - scene.lineStarted >= sceneMinLine && MoveOnPressed();
        if (asked || clock >= scene.lineEnds) NextLine();
    }

    static bool MoveOnPressed()
    {
        Keyboard keys = Keyboard.current;
        Mouse mouse = Mouse.current;
        return Application.isFocused && (keys != null && (keys.eKey.wasPressedThisFrame || keys.enterKey.wasPressedThisFrame
                                                         || keys.numpadEnterKey.wasPressedThisFrame)
                                         || mouse != null && mouse.leftButton.wasPressedThisFrame)
               || PadInput.Pressed(PadButton.South);
    }

    // Waiting for Ace's reply: the line being answered stays up; a moment after it came up (or at once, with E) the
    // two replies come up with the first highlighted. Up and down move the highlight (the day's Move), Cross / E / Enter /
    // a click takes it a moment after they came up (PickGuard: not the press that brought them up), 1 / 2 pick directly.
    void StepChoice()
    {
        ScenePlay play = scene;
        foreach (View v in views)
            if (v.active && v.scene && !v.answered && v.holdUntil < clock + .5f) v.holdUntil = clock + .5f;
        if (!chipsUp)
        {
            if (clock < play.choiceFrom && !(clock - play.lineStarted >= sceneMinLine && MoveOnPressed())) return;
            play.highlighted = 0;
            stickArmed = PadInput.LeftStick.sqrMagnitude < .09f;   // a stick already pushed doesn't count as a push
            ShowChips(play.choosing);
            play.choiceFrom = clock;
            return;
        }
        // 6 Nov 2026 (3.1): the press that closed the night's page this frame was the page's (its D-pad up mustn't also move the
        // highlight). And the keys and the mouse count only with the game in front; a pad's presses always count (the header).
        if (NightNotebook.ClosedAtFrame == Time.frameCount) return;
        bool focused = Application.isFocused;
        int move = Move(focused);
        if (move != 0) Highlight(play.highlighted + move);
        if (clock - play.choiceFrom < PickGuard) return;
        Keyboard keys = focused ? Keyboard.current : null;
        int pick = -1;
        if (keys != null && (keys.digit1Key.wasPressedThisFrame || keys.numpad1Key.wasPressedThisFrame)) pick = 0;
        else if (keys != null && (keys.digit2Key.wasPressedThisFrame || keys.numpad2Key.wasPressedThisFrame)) pick = 1;
        else if (MoveOnPressed()) pick = play.highlighted;
        if (pick >= 0) Pick(pick);
    }

    // Up is -1, down is +1: W / S, the arrow keys, the wheel, the D-pad, or the left stick (one step each push). The day's
    // (ConversationController.Move). The wheel also zooms the overhead view at night: CafeViewMode skips its zoom while
    // Barks.Choosing, so one wheel does one thing. The keys and the wheel only with the game in front (keysToo).
    int Move(bool keysToo)
    {
        int move = 0;
        Keyboard kb = keysToo ? Keyboard.current : null;
        if (kb != null)
        {
            if (kb.wKey.wasPressedThisFrame || kb.upArrowKey.wasPressedThisFrame) move--;
            if (kb.sKey.wasPressedThisFrame || kb.downArrowKey.wasPressedThisFrame) move++;
        }
        Mouse mouse = keysToo ? Mouse.current : null;
        if (mouse != null)
        {
            float wheel = mouse.scroll.ReadValue().y;
            if (wheel > .01f) move--;
            else if (wheel < -.01f) move++;
        }
        if (PadInput.Pressed(PadButton.DpadUp)) move--;
        if (PadInput.Pressed(PadButton.DpadDown)) move++;
        float stick = PadInput.LeftStick.y;
        if (stickArmed && Mathf.Abs(stick) > .6f)
        {
            move += stick > 0f ? -1 : 1;
            stickArmed = false;
        }
        else if (Mathf.Abs(stick) < .3f) stickArmed = true;
        return Mathf.Clamp(move, -1, 1);
    }

    // The highlight moves to this reply (kept within the two), and the chips are drawn again.
    void Highlight(int reply)
    {
        ScenePlay play = scene;
        if (play == null || play.choosing == null || !chipsUp) return;
        int to = Mathf.Clamp(reply, 0, chips.Length - 1);
        if (to == play.highlighted) return;
        play.highlighted = to;
        DressChips();
        Sfx.Play2D("phone.tap");
    }

    // Ace says the reply picked, then the line said back (if any), and the scene goes on from there.
    void Pick(int reply)
    {
        ScenePlay play = scene;
        NightLines.Choice c = play != null ? play.choosing : null;
        if (c == null) return;
        play.choosing = null;
        HideChips();
        NightLines lines = NightLines.Current;
        NightLines.Reply r = reply == 0 ? c.first : c.second;
        int at = play.index + 1;
        NightLines.Line said = lines != null && r != null ? lines.FindLine(r.line) : null;
        if (said != null && !string.IsNullOrWhiteSpace(said.text)) Insert(play, at++, AceId, said.text, said.id);
        NightLines.Line back = lines != null && r != null ? lines.FindLine(r.answer) : null;
        if (back != null && !string.IsNullOrWhiteSpace(back.text)) Insert(play, at, back.speaker, back.text, back.id);
        Sfx.Play2D("bark.choose");
        play.onReply?.Invoke(c, reply);
        NextLine();
    }

    static void Insert(ScenePlay play, int at, string speaker, string text, string id)
    {
        play.speakers.Insert(at, speaker);
        play.texts.Insert(at, text);
        play.ids.Insert(at, id ?? "");
    }

    // Both replies are lines that exist and say something: otherwise the scene doesn't stop for them.
    static bool CanAnswer(NightLines.Choice c)
    {
        NightLines lines = NightLines.Current;
        if (c == null || lines == null || c.first == null || c.second == null) return false;
        NightLines.Line a = lines.FindLine(c.first.line), b = lines.FindLine(c.second.line);
        return a != null && b != null && !string.IsNullOrWhiteSpace(a.text) && !string.IsNullOrWhiteSpace(b.text);
    }

    void NextLine()
    {
        ScenePlay play = scene;
        if (play == null) return;
        play.index++;
        if (play.index >= play.texts.Count) { EndScene(true); return; }
        string speakerId = play.speakers[play.index], text = play.texts[play.index];
        Transform speaker = play.who != null ? play.who(speakerId) : null;
        if (speaker == null && speakerId == AceId) speaker = Ace;
        // The lines already up in this scene stay, a little faded, until they've had their time.
        foreach (View v in views) if (v.active && v.scene) v.answered = true;
        float reading = Rules.ReadingSeconds(text);
        bool self = speakerId == AceId;
        // 26 Oct 2026 (Icons on notes): his ask (the line that names the errand) wears its chip; every other line is words.
        Show(speaker, speakerId, text, reading + sceneBeat + 2f, scene: true, self: self, needHearing: false, icon: NoteIcons.ForLineId(play.ids[play.index]));
        play.lineStarted = clock;
        play.lineEnds = clock + reading + sceneBeat;
        string id = play.ids[play.index];
        // Does Ace answer this one? Then the scene waits for the reply (held scenes from the asset only).
        NightLines.Choice choice = play.hold && play.from != null ? play.from.ChoiceAfter(id) : null;
        if (CanAnswer(choice))
        {
            play.choosing = choice;
            play.choiceFrom = clock + Mathf.Min(reading, .9f);
        }
        play.onLine?.Invoke(play.index, text);
        if (id.Length > 0) play.onLineId?.Invoke(id);
    }

    void EndScene(bool finished)
    {
        ScenePlay play = scene;
        if (play == null) return;
        scene = null;
        play.choosing = null;
        HideChips();
        if (play.hold)
        {
            PlayerMovement.Release(play);
            SceneEndedFrame = Time.frameCount;
        }
        // The scene's lines fade now rather than linger.
        foreach (View v in views) if (v.active && v.scene) v.holdUntil = Mathf.Min(v.holdUntil, clock + .6f);
        if (finished) play.onDone?.Invoke();
    }

    // ================================================================== where a line sits

    const float TailHeight = 10f, TailGap = 6f, PadLeft = 25f, PadRight = 18f, PadY = 7f, ChipGap = 14f;
    const float AskMaxWidth = 820f;   // the widest plate an ask may take to keep its chip (26 Oct 2026, Readability; see Dress)
    // The most lines a plate takes on the wide plate (7 Nov 2026; the header). Four held the plain font's longest line (150
    // characters); the reading set's wider letters and spacing need a fifth for the same words (run 2 on his Mac: a 148-character
    // thank-you ended in an ellipsis with dyslexia-friendly text on). The plain font still takes only what its words need.
    public const int MostLines = 5;
    // 1 Nov 2026 (N069, N081): a line's picture in the plate's left margin: about one and a half times the words' height, so a
    // cup or a gnome reads at a glance without standing over the line under it; the words start this far to its right.
    public const float IconSide = 46f, IconGap = 10f;

    // Runs just before the canvases are drawn, after every camera has moved this frame.
    void Place()
    {
        if (canvas == null || hidden) return;
        int n = 0;
        foreach (View v in views) if (v.active) order[n++] = v;
        if (n == 0) return;
        if (cam == null || !cam.isActiveAndEnabled) cam = Camera.main;
        if (cam == null) return;
        float scale = canvas.scaleFactor > 0f ? canvas.scaleFactor : 1f;
        Vector2 size = canvasRect.rect.size;
        var safe = new Rect(edgeMargin, bottomReserve, size.x - 2f * edgeMargin, size.y - bottomReserve - topReserve);
        bool firstPerson = viewMode != null && viewMode.WalkingFirstPerson;
        // 1 Nov 2026 (Observer B: plates over the window's sky and clock): the HUD's pieces across the top, in this canvas's units.
        keepOut.Clear();
        if (HudCorners.TopPieces(keepOut))
            for (int k = 0; k < keepOut.Count; k++)
            {
                Rect r = keepOut[k];
                keepOut[k] = new Rect(r.x / scale, r.y / scale, r.width / scale, r.height / scale);
            }

        nearKeepOutBuilt = false;   // 8 Nov 2026 (fix C3): built on the first frame a plate needs a place by a face (ByTheFace)
        for (int i = 0; i < n; i++)
        {
            View v = order[i];
            Side was = v.side;   // last frame's place (8 Nov 2026, fix C3: a plate by a face doesn't flap back and forth)
            v.slotted = v.self && (firstPerson || v.speaker == transform);
            bool behind = false;
            Vector2 anchor;
            if (v.slotted) anchor = new Vector2(size.x * .5f, selfLineY - TailGap - TailHeight);
            else
            {
                Vector3 p = cam.WorldToScreenPoint(HeadPoint(v.speaker));
                if (p.z < 0f)
                {
                    // Behind the camera: mirror it, and push it off the bottom so it clamps there with its arrow.
                    behind = true;
                    p.x = Screen.width - p.x;
                    p.y = -Screen.height;
                }
                anchor = new Vector2(p.x / scale, p.y / scale);
            }
            v.anchor = anchor;
            var band = new Rect(anchor.x - v.size.x * .5f, anchor.y + TailGap + TailHeight, v.size.x, v.size.y);
            bool inside = !behind && safe.Contains(anchor) && band.xMin >= safe.xMin && band.xMax <= safe.xMax && band.yMax <= safe.yMax;
            v.clamped = !v.slotted && !inside;
            if (!inside) band = Inside(band, safe);
            if (!v.slotted && ClearOfHud(ref band, safe)) v.clamped = true;
            v.placed = band;
            v.side = Side.Over;
            v.aim = anchor;
            v.face = default;
            // 8 Nov 2026 (fix C3; the header's NEVER ON THE FACE): in first person, a person's plate that couldn't stay over their head
            // and was pushed onto their face (run 2: under the clock, over Hector's eyes) goes beside the head instead. Over the head,
            // where it fits, it stays as it always was.
            if (firstPerson && !v.slotted && !behind && FaceOnScreen(v.speaker, scale, out Rect face, out Vector2 mouth))
            {
                v.face = face;
                // By the face last frame, it stays there until the place over the head fits with NearHold to spare (a seated head
                // bobs a few pixels: the plate mustn't jump between the two with it).
                bool onTheFace = v.clamped && band.Overlaps(face);
                bool tight = was != Side.Over && !v.clamped && !Fits(new Rect(band.x, band.y + NearHold, band.width, band.height), safe);
                if ((onTheFace || tight) && ByTheFace(v, face, mouth, safe, scale, was)) v.clamped = false;
            }
        }

        // Lines that would overlap stack upward, the lower one keeping its place. 8 Nov 2026 (fix C3): a plate by a face keeps its
        // place whatever (it was placed clear of the face, the HUD and the Now card; moved, it could land on the face).
        for (int i = 1; i < n; i++)
        {
            View v = order[i];
            int j = i - 1;
            while (j >= 0 && order[j].placed.y > v.placed.y) { order[j + 1] = order[j]; j--; }
            order[j + 1] = v;
        }
        for (int i = 1; i < n; i++)
        {
            View v = order[i];
            if (v.side != Side.Over) continue;
            for (int j = 0; j < i; j++)
            {
                Rect other = order[j].placed;
                if (v.placed.Overlaps(other)) v.placed.y = other.yMax + 6f;
            }
        }
        // A line stacked up into the HUD goes back under it (two lines at the top at once: they may then share a little).
        for (int i = 0; i < n; i++)
            if (!order[i].slotted && order[i].side == Side.Over && ClearOfHud(ref order[i].placed, safe)) order[i].clamped = true;

        // Ace's replies: beside the line they answer (to its right, or its left near the screen's edge), level with
        // its top. Never over Ace or the speaker: from the street's camera the two stand one behind the other.
        if (chipsUp)
        {
            View asking = null;
            for (int i = 0; i < n; i++)
                if (order[i].scene && !order[i].answered && (asking == null || order[i].placed.y > asking.placed.y)) asking = order[i];
            Vector2 chips = chipStack.size;
            Rect at;
            if (asking != null)
            {
                Rect line = asking.placed;
                float x = line.xMax + ChipGap;
                // 8 Nov 2026 (fix C3): beside a face, the replies go on the plate's far side from it, never over the face.
                if (asking.side == Side.LeftOf) x = line.xMin - ChipGap - chips.x;
                else if (x + chips.x > safe.xMax && asking.side != Side.RightOf) x = line.xMin - ChipGap - chips.x;
                at = Inside(new Rect(x, line.yMax - chips.y, chips.x, chips.y), safe);
            }
            else at = Inside(new Rect(size.x * .5f - chips.x * .5f, selfLineY, chips.x, chips.y), safe);
            chipStack.root.anchoredPosition = new Vector2(at.center.x, at.y);
        }

        for (int i = 0; i < n; i++)
        {
            View v = order[i];
            Rect band = v.placed;
            if (v.side != Side.Over)
            {
                // 8 Nov 2026 (fix C3): by a face, the tail on the plate's edge nearest the head, its tip at the head's side (or chin).
                v.tailShown = true;
                TailByTheFace(v, band);
            }
            else
            {
                // The tail shows when the band still sits right over its speaker's head.
                v.tailShown = !v.clamped && !v.slotted && Mathf.Abs(band.y - (v.anchor.y + TailGap + TailHeight)) < .5f
                              && Mathf.Abs(band.center.x - v.anchor.x) < .5f;
                if (v.turned)
                {
                    // Back under the plate's middle, pointing down (it was by a face).
                    v.tailRect.anchoredPosition = new Vector2(0f, -TailHeight * .5f + .5f);
                    v.tailRect.localRotation = Quaternion.Euler(0f, 0f, -90f);
                    v.turned = false;
                }
                v.tip = new Vector2(band.center.x, band.y - (v.tailShown ? TailHeight : 0f));
            }
            v.root.anchoredPosition = new Vector2(band.center.x, band.y);
            v.tailRect.gameObject.SetActive(v.tailShown);
            v.arrowRect.gameObject.SetActive(v.clamped);
            if (v.clamped)
            {
                Vector2 centre = band.center, to = v.anchor - centre;
                if (to.sqrMagnitude < 1f) to = Vector2.down;
                to.Normalize();
                // Out from the band's edge toward the speaker.
                float half = band.width * .5f, halfH = band.height * .5f;
                float tx = Mathf.Abs(to.x) > 1e-4f ? half / Mathf.Abs(to.x) : float.MaxValue;
                float ty = Mathf.Abs(to.y) > 1e-4f ? halfH / Mathf.Abs(to.y) : float.MaxValue;
                Vector2 edge = to * Mathf.Min(tx, ty);
                v.arrowRect.anchoredPosition = new Vector2(edge.x, halfH + edge.y) + to * 10f;
                v.arrowRect.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(to.y, to.x) * Mathf.Rad2Deg);
            }
        }
    }

    static Rect Inside(Rect band, Rect safe)
    {
        float x = Mathf.Clamp(band.x, safe.xMin, Mathf.Max(safe.xMin, safe.xMax - band.width));
        float y = Mathf.Clamp(band.y, safe.yMin, Mathf.Max(safe.yMin, safe.yMax - band.height));
        return new Rect(x, y, band.width, band.height);
    }

    // 1 Nov 2026: the HUD's top pieces this frame (this canvas's units), and the gap a plate keeps under one.
    readonly List<Rect> keepOut = new List<Rect>();
    const float HudGap = 8f;

    // A band over one of the HUD's top pieces moves down under it (then is kept inside the safe area). True if it moved.
    bool ClearOfHud(ref Rect band, Rect safe)
    {
        if (keepOut.Count == 0) return false;
        bool moved = false;
        for (int pass = 0; pass < 3; pass++)
        {
            bool hit = false;
            foreach (Rect piece in keepOut)
            {
                if (!band.Overlaps(piece)) continue;
                band.y = piece.yMin - HudGap - band.height;
                hit = moved = true;
            }
            if (!hit) break;
        }
        if (moved) band = Inside(band, safe);
        return moved;
    }

    // ---------- by the face, in first person (8 Nov 2026, fix C3; the header's NEVER ON THE FACE) ----------

    // The head's box in the world from its bone (FindHead): the chin FaceBelow under the bone, the top of the hair FaceAbove over it
    // (Head Clearance, 0.32, is just over the hair), FaceHalf either side across the camera (the head's width on the screen whichever
    // way it turns), and FaceMargin round it on the screen. Generous on purpose: run 2's talk-first-person had Hector's head 160 x 175 px
    // a step and a half away, about 0.25 x 0.27 m; the box is 0.30 x 0.36 m, so a plate beside it never touches a cheek or a beard.
    // The mouth MouthUp over the bone: where a tail beside the head points.
    const float FaceBelow = .06f, FaceAbove = .30f, FaceHalf = .15f, MouthUp = .05f, FaceMargin = 6f;
    // A tail on a plate's edge keeps this far from the plate's corners: their 10 px rounding and half the tail's 18 px across.
    const float TailInset = 19f;
    // A plate by a face goes back over the head only once that place fits with this much to spare (reference pixels).
    const float NearHold = 12f;

    // The plate fits here: inside the safe area, clear of the HUD's top pieces.
    bool Fits(Rect band, Rect safe)
    {
        if (band.xMin < safe.xMin || band.xMax > safe.xMax || band.yMin < safe.yMin || band.yMax > safe.yMax) return false;
        foreach (Rect piece in keepOut)
            if (band.Overlaps(piece)) return false;
        return true;
    }

    // The HUD's top pieces and the Now card (this canvas's units): a plate by a face keeps clear of both. Built once a frame, and only
    // on a frame a plate needs it (Place clears the flag).
    readonly List<Rect> nearKeepOut = new List<Rect>();
    bool nearKeepOutBuilt;
    DayOneGuideUI nowCard;
    float nowCardLookedAt = -10f;

    /// <summary>
    /// 8 Nov 2026 (fix C3): the speaker's head on the screen, in this canvas's units (FaceBelow / FaceAbove / FaceHalf from its head bone,
    /// FaceMargin round it), and their mouth. A body with no head bone (a stand-in) has the top of what's drawn for the top of its hair.
    /// False when any of it is behind the camera.
    /// </summary>
    bool FaceOnScreen(Transform speaker, float scale, out Rect face, out Vector2 mouth)
    {
        face = default;
        mouth = default;
        if (speaker == null || cam == null) return false;
        Transform head = HeadOf(speaker);
        // No bone: HeadPoint is the top of what's drawn plus 0.15 m, so the hair's top is 0.15 under it.
        Vector3 bone = head != null ? head.position : HeadPoint(speaker) - Vector3.up * (.15f + FaceAbove);
        Vector3 across = cam.transform.right * FaceHalf;
        Vector3 low = bone - Vector3.up * FaceBelow, high = bone + Vector3.up * FaceAbove;
        Vector3 a = cam.WorldToScreenPoint(low - across), b = cam.WorldToScreenPoint(low + across);
        Vector3 c = cam.WorldToScreenPoint(high - across), d = cam.WorldToScreenPoint(high + across);
        Vector3 m = cam.WorldToScreenPoint(bone + Vector3.up * MouthUp);
        if (a.z <= 0f || b.z <= 0f || c.z <= 0f || d.z <= 0f || m.z <= 0f) return false;
        float xMin = Mathf.Min(Mathf.Min(a.x, b.x), Mathf.Min(c.x, d.x)), xMax = Mathf.Max(Mathf.Max(a.x, b.x), Mathf.Max(c.x, d.x));
        float yMin = Mathf.Min(Mathf.Min(a.y, b.y), Mathf.Min(c.y, d.y)), yMax = Mathf.Max(Mathf.Max(a.y, b.y), Mathf.Max(c.y, d.y));
        face = Rect.MinMaxRect(xMin / scale - FaceMargin, yMin / scale - FaceMargin, xMax / scale + FaceMargin, yMax / scale + FaceMargin);
        mouth = new Vector2(m.x / scale, m.y / scale);
        return true;
    }

    // A place by the face for a plate pushed off its place over the head: beside the head, level with the mouth, on the side with more
    // room first, then the other (never slid onto the face to fit, and moved down under a HUD piece or the Now card only while its tail
    // can still reach the side of the head); with no room either side, under the chin. Sets the plate's place, its side and its tail's
    // aim; false when nowhere will do (it keeps the place it had, with its arrow).
    bool ByTheFace(View v, Rect face, Vector2 mouth, Rect safe, float scale, Side was)
    {
        BuildNearKeepOut(scale);
        Vector2 size = v.size;
        const float lift = TailGap + TailHeight;
        // The side it had last frame first, while it still has room (the two sides' room can be much the same: no flapping).
        bool rightFirst = was == Side.RightOf || was != Side.LeftOf && safe.xMax - face.xMax >= face.xMin - safe.xMin;
        for (int k = 0; k < 2; k++)
        {
            bool right = k == 0 ? rightFirst : !rightFirst;
            float x = right ? face.xMax + lift : face.xMin - lift - size.x;
            if (x < safe.xMin || x + size.x > safe.xMax) continue;
            var beside = new Rect(x, Mathf.Clamp(mouth.y - size.y * .5f, safe.yMin, Mathf.Max(safe.yMin, safe.yMax - size.y)), size.x, size.y);
            if (!UnderTheTop(ref beside, safe)) continue;
            float y = Mathf.Clamp(mouth.y, beside.yMin + TailInset, beside.yMax - TailInset);
            if (y < face.yMin || y > face.yMax) continue;   // from there its tail couldn't reach the side of the head
            v.placed = beside;
            v.side = right ? Side.RightOf : Side.LeftOf;
            v.aim = new Vector2(right ? face.xMax : face.xMin, y);
            return true;
        }
        float ux = Mathf.Clamp(face.center.x - size.x * .5f, safe.xMin, Mathf.Max(safe.xMin, safe.xMax - size.x));
        var under = new Rect(ux, face.yMin - lift - size.y, size.x, size.y);
        float tx = Mathf.Clamp(face.center.x, under.xMin + TailInset, under.xMax - TailInset);
        if (under.yMin < safe.yMin || Blocked(under) || tx < face.xMin || tx > face.xMax) return false;
        v.placed = under;
        v.side = Side.Under;
        v.aim = new Vector2(tx, face.yMin);
        return true;
    }

    // Moved down under any HUD piece or the Now card it overlaps, its x kept (as ClearOfHud moves a plate); false when that takes it
    // under the safe area's floor, or it still overlaps one.
    bool UnderTheTop(ref Rect band, Rect safe)
    {
        for (int pass = 0; pass < 3; pass++)
        {
            bool hit = false;
            foreach (Rect piece in nearKeepOut)
            {
                if (!band.Overlaps(piece)) continue;
                band.y = piece.yMin - HudGap - band.height;
                hit = true;
            }
            if (!hit) break;
        }
        return band.yMin >= safe.yMin && !Blocked(band);
    }

    bool Blocked(Rect band)
    {
        foreach (Rect piece in nearKeepOut)
            if (band.Overlaps(piece)) return true;
        return false;
    }

    // The HUD's top pieces (keepOut, already in this canvas's units) and the Now card (DayOneGuideUI, found once, looked for again every
    // 2 s while there is none).
    void BuildNearKeepOut(float scale)
    {
        if (nearKeepOutBuilt) return;
        nearKeepOutBuilt = true;
        nearKeepOut.Clear();
        nearKeepOut.AddRange(keepOut);
        if (nowCard == null && Time.unscaledTime - nowCardLookedAt > 2f)
        {
            nowCardLookedAt = Time.unscaledTime;
            nowCard = FindAnyObjectByType<DayOneGuideUI>();
        }
        if (nowCard == null || !nowCard.CardShowing) return;
        Rect card = nowCard.CardOnScreen;
        if (card.width > 0f) nearKeepOut.Add(new Rect(card.x / scale, card.y / scale, card.width / scale, card.height / scale));
    }

    // The tail of a plate by a face: on the plate's edge facing the head, its tip at the point it aims at (the triangle points right
    // unturned: 0 points right, 180 left, 90 up).
    void TailByTheFace(View v, Rect band)
    {
        Vector2 at;
        float turn;
        switch (v.side)
        {
            case Side.Under:
                at = new Vector2(v.aim.x - band.center.x, band.height + TailHeight * .5f - .5f);
                turn = 90f;
                v.tip = new Vector2(v.aim.x, band.yMax + TailHeight);
                break;
            case Side.LeftOf:   // the plate on the head's left: its tail on its right edge, pointing right
                at = new Vector2(band.width * .5f + TailHeight * .5f - .5f, v.aim.y - band.y);
                turn = 0f;
                v.tip = new Vector2(band.xMax + TailHeight, v.aim.y);
                break;
            default:            // RightOf: its tail on its left edge, pointing left
                at = new Vector2(-band.width * .5f - TailHeight * .5f + .5f, v.aim.y - band.y);
                turn = 180f;
                v.tip = new Vector2(band.xMin - TailHeight, v.aim.y);
                break;
        }
        v.tailRect.anchoredPosition = at;
        v.tailRect.localRotation = Quaternion.Euler(0f, 0f, turn);
        v.turned = true;
    }

    // The head bone of a speaker (FindHead), looked for again every 2 s while there is none, and when the one found is switched off.
    Transform HeadOf(Transform speaker)
    {
        bool known = heads.TryGetValue(speaker, out Transform head);
        if (!known || head == null && Time.unscaledTime - headSearched[speaker] > 2f || head != null && !head.gameObject.activeInHierarchy)
        {
            head = FindHead(speaker);
            heads[speaker] = head;
            headSearched[speaker] = Time.unscaledTime;
        }
        return head;
    }

    /// <summary>The point a line is pinned to: the head bone (a Humanoid's, or a POLYGON body's "Head") plus Head Clearance, else the top of what's drawn.</summary>
    Vector3 HeadPoint(Transform speaker)
    {
        if (speaker == null) return Vector3.zero;
        Transform head = HeadOf(speaker);
        if (head != null) return head.position + Vector3.up * headClearance;
        if (!bodies.TryGetValue(speaker, out Renderer[] parts))
        {
            parts = speaker.GetComponentsInChildren<Renderer>(true);
            bodies[speaker] = parts;
        }
        float top = float.NegativeInfinity;
        foreach (Renderer r in parts)
            if (r != null && r.enabled && r.gameObject.activeInHierarchy && !(r is ParticleSystemRenderer)) top = Mathf.Max(top, r.bounds.max.y);
        Vector3 at = speaker.position;
        return new Vector3(at.x, (top > float.NegativeInfinity ? top : at.y + 2f) + .15f, at.z);
    }

    static Transform FindHead(Transform speaker)
    {
        // A Humanoid body that's drawn (Ace's Sidekick): its own head bone.
        foreach (Animator a in speaker.GetComponentsInChildren<Animator>())
        {
            if (!a.isHuman || a.avatar == null || !a.avatar.isValid) continue;
            SkinnedMeshRenderer skin = a.GetComponentInChildren<SkinnedMeshRenderer>();
            if (skin == null || !skin.enabled) continue;
            Transform h = a.GetBoneTransform(HumanBodyBones.Head);
            if (h != null) return h;
        }
        // A POLYGON body (the café's people, the night's neighbours): the drawn mesh's bone called Head.
        foreach (SkinnedMeshRenderer s in speaker.GetComponentsInChildren<SkinnedMeshRenderer>())
        {
            if (!s.enabled) continue;
            foreach (Transform b in s.bones)
                if (b != null && string.Equals(b.name, "Head", StringComparison.OrdinalIgnoreCase)) return b;
        }
        return null;
    }

    // ================================================================== building the screen

    void Build()
    {
        var canvasObject = new GameObject("Barks screen", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
        canvasObject.transform.SetParent(transform, false);
        canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 80;   // under the night's note and card (90)
        var scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = .5f;
        UiSkin.HudCanvas(canvas);   // 15 Nov 2026: the plates at the player's UI size, with the rest of the HUD
        canvasRect = canvasObject.GetComponent<RectTransform>();
        font = UiSkin.Font;
        triangle = IconLibrary.Get(TailPicture);   // 8 Nov 2026: a file first (Icons/bark/bark-bubble-tail), TriangleSprite its painter
        for (int i = 0; i < ViewCount; i++) views[i] = MakeView(i);
        MakeChips();
    }

    // Ace's two replies: a small band each, the key in Ace's colour, stacked (the first on top) in one holder that
    // Place puts where Ace's own line would go.
    void MakeChips()
    {
        chipStack = new View { self = true, active = true };
        chipStack.root = new GameObject("Ace's replies", typeof(RectTransform)).GetComponent<RectTransform>();
        chipStack.root.SetParent(canvasRect, false);
        chipStack.root.anchorMin = chipStack.root.anchorMax = Vector2.zero;
        chipStack.root.pivot = new Vector2(.5f, 0f);
        chipsGroup = chipStack.root.gameObject.AddComponent<CanvasGroup>();
        chipsGroup.blocksRaycasts = false;
        chipsGroup.interactable = false;
        for (int i = 0; i < chips.Length; i++)
        {
            var c = new Chip();
            c.root = Part("Reply " + (i + 1), chipStack.root, new Vector2(.5f, 0f), new Vector2(.5f, 0f));
            c.band = c.root.gameObject.AddComponent<Image>();
            UiSkin.Round(c.band, 10f);
            c.band.color = bandColour;
            c.band.raycastTarget = false;
            RectTransform accent = Part("Ace's colour", c.root, Vector2.zero, new Vector2(0f, .5f));
            accent.anchorMin = new Vector2(0f, 0f);
            accent.anchorMax = new Vector2(0f, 1f);
            accent.offsetMin = new Vector2(8f, 7f);
            accent.offsetMax = new Vector2(13f, -7f);
            c.accent = accent.gameObject.AddComponent<Image>();
            c.accent.raycastTarget = false;
            RectTransform line = Part("Text", c.root, Vector2.zero, Vector2.zero);
            line.anchorMin = Vector2.zero;
            line.anchorMax = Vector2.one;
            line.offsetMin = new Vector2(PadLeft, PadY);
            line.offsetMax = new Vector2(-PadRight, -PadY);
            c.text = line.gameObject.AddComponent<TextMeshProUGUI>();
            if (font != null) c.text.font = font;
            UiSkin.Shadowed(c.text);
            c.text.fontSize = fontSize;   // the day's replies' size (30 px), not a smaller one of their own
            c.text.color = textColour;
            c.text.alignment = TextAlignmentOptions.MidlineLeft;
            c.text.textWrappingMode = TextWrappingModes.NoWrap;
            c.text.overflowMode = TextOverflowModes.Ellipsis;
            c.text.richText = true;
            c.text.raycastTarget = false;
            chips[i] = c;
        }
        // The day's footer, under the chips: how to choose, and how to say it.
        RectTransform footer = Part("How to choose", chipStack.root, new Vector2(.5f, 0f), new Vector2(.5f, 0f));
        chipFooter = footer.gameObject.AddComponent<TextMeshProUGUI>();
        if (font != null) chipFooter.font = font;
        UiSkin.Shadowed(chipFooter);
        chipFooter.fontSize = FooterSize;
        chipFooter.color = UiSkin.BandFaint;
        chipFooter.alignment = TextAlignmentOptions.Center;
        chipFooter.textWrappingMode = TextWrappingModes.NoWrap;
        chipFooter.overflowMode = TextOverflowModes.Overflow;
        chipFooter.richText = true;
        chipFooter.raycastTarget = false;
        chipStack.root.gameObject.SetActive(false);
    }

    const float FooterSize = UiSkin.SpeechKeys, FooterGap = 8f, ChipGapBetween = 6f;   // 26 Oct 2026 (Readability): the replies' key line 22 to 24

    // Sized to their words once, when they come up (never per frame); drawn again only when the highlight moves.
    void ShowChips(NightLines.Choice choice)
    {
        NightLines lines = NightLines.Current;
        if (choice == null || lines == null) return;
        for (int i = 0; i < chips.Length; i++)
        {
            NightLines.Line line = lines.FindLine(i == 0 ? choice.first.line : choice.second.line);
            chips[i].line = line != null ? line.text : "";
            UiSkin.Reading(chips[i].text, false, true);   // 7 Nov 2026: the reading set when Settings' toggle is on (the header)
        }
        chipFooter.text = Footer();
        DressChips();
        chipsGroup.alpha = 0f;
        chipStack.root.gameObject.SetActive(true);
        chipsUp = true;
    }

    // Each chip's words: the highlighted one in the brand's light green with ► before it and the Cross / E icon after it
    // (the day's reply list); the other plain. The stack is sized to the widest, the footer under them.
    void DressChips()
    {
        ScenePlay play = scene;
        int lit = play != null ? play.highlighted : 0;
        Color colour = ColourOf(AceId);
        string litHex = UiSkin.HexOf(UiSkin.BrandBright), keyHex = "#CFC27D";
        float textMax = maxWidth - PadLeft - PadRight;
        float lineHeight = Mathf.Max(fontSize * 1.32f, OneLine(chips[0].text));   // 7 Nov 2026: the reading set's lines are taller
        float width = 0f, height = 0f;
        for (int i = 0; i < chips.Length; i++)
        {
            Chip c = chips[i];
            bool on = i == lit;
            c.text.text = on
                ? $"<color={litHex}>►</color><space=0.35em><color={litHex}>{c.line}</color>  <size=78%><color={keyHex}>{ControlHints.Interact}</color></size>"
                : $"<space=1.15em>{c.line}";
            c.accent.color = on ? colour : new Color(colour.r, colour.g, colour.b, .35f);
            Vector2 preferred = c.text.GetPreferredValues(c.text.text, textMax, 0f);
            c.size = new Vector2(Mathf.Min(textMax, Mathf.Ceil(preferred.x) + 2f) + PadLeft + PadRight, lineHeight + 2f * PadY);
            width = Mathf.Max(width, c.size.x);
            height += c.size.y + (i > 0 ? ChipGapBetween : 0f);
        }
        // The same width for both, so the lit one doesn't jump; the footer under the second, the first above it.
        for (int i = 0; i < chips.Length; i++)
        {
            chips[i].size.x = width;
            chips[i].root.sizeDelta = chips[i].size;
        }
        Vector2 footerSize = chipFooter.GetPreferredValues(chipFooter.text, 0f, 0f);
        float footerHeight = Mathf.Ceil(footerSize.y) + FooterGap;
        chipFooter.rectTransform.sizeDelta = new Vector2(Mathf.Max(width, Mathf.Ceil(footerSize.x) + 4f), Mathf.Ceil(footerSize.y));
        chipFooter.rectTransform.anchoredPosition = Vector2.zero;
        chips[1].root.anchoredPosition = new Vector2(0f, footerHeight);
        chips[0].root.anchoredPosition = new Vector2(0f, footerHeight + chips[1].size.y + ChipGapBetween);
        chipStack.size = new Vector2(Mathf.Max(width, chipFooter.rectTransform.sizeDelta.x), height + footerHeight);
        chipStack.root.sizeDelta = chipStack.size;
    }

    // "D-pad up / down  Choose  ·  Cross  Say it" (icons on a pad; W / S on the keyboard), as the day's footer reads.
    static string Footer()
    {
        string choose = ControlHints.Pad ? PadInput.Label(PadButton.DpadUp) + " " + PadInput.Label(PadButton.DpadDown) : "W / S";
        return $"{choose}  Choose   ·   {ControlHints.Interact}  Say it";
    }

    void HideChips()
    {
        chipsUp = false;
        if (chipStack != null && chipStack.root != null) chipStack.root.gameObject.SetActive(false);
    }

    View MakeView(int index)
    {
        var v = new View();
        v.root = new GameObject("Bark " + index, typeof(RectTransform), typeof(CanvasGroup)).GetComponent<RectTransform>();
        v.root.SetParent(canvasRect, false);
        v.root.anchorMin = v.root.anchorMax = Vector2.zero;
        v.root.pivot = new Vector2(.5f, 0f);
        v.group = v.root.GetComponent<CanvasGroup>();
        v.group.alpha = 0f;
        v.group.blocksRaycasts = false;
        v.group.interactable = false;

        v.bandRect = Part("Band", v.root, new Vector2(.5f, 0f), new Vector2(.5f, 0f));
        v.band = v.bandRect.gameObject.AddComponent<Image>();
        UiSkin.Round(v.band, 10f);
        v.band.color = bandColour;
        v.band.raycastTarget = false;

        v.accentRect = Part("Speaker's colour", v.bandRect, new Vector2(0f, 0f), new Vector2(0f, 0f));
        v.accentRect.anchorMin = new Vector2(0f, 0f);
        v.accentRect.anchorMax = new Vector2(0f, 1f);
        v.accentRect.pivot = new Vector2(0f, .5f);
        v.accentRect.offsetMin = new Vector2(8f, 7f);
        v.accentRect.offsetMax = new Vector2(13f, -7f);
        v.accent = v.accentRect.gameObject.AddComponent<Image>();
        v.accent.raycastTarget = false;

        v.textRect = Part("Line", v.bandRect, new Vector2(0f, 0f), new Vector2(0f, 0f));
        v.textRect.anchorMin = Vector2.zero;
        v.textRect.anchorMax = Vector2.one;
        v.textRect.offsetMin = new Vector2(PadLeft, PadY);
        v.textRect.offsetMax = new Vector2(-PadRight, -PadY);
        v.text = v.textRect.gameObject.AddComponent<TextMeshProUGUI>();
        if (font != null) v.text.font = font;
        UiSkin.Shadowed(v.text);
        v.text.fontSize = fontSize;
        v.text.color = textColour;
        v.text.alignment = TextAlignmentOptions.MidlineLeft;
        v.text.textWrappingMode = TextWrappingModes.Normal;
        v.text.overflowMode = TextOverflowModes.Ellipsis;
        v.text.maxVisibleLines = 2;
        v.text.richText = false;
        v.text.raycastTarget = false;

        // 1 Nov 2026 (N069, N081): the line's picture, in the plate's left margin, centred on the words (hidden for words alone).
        v.iconRect = Part("Picture", v.bandRect, new Vector2(0f, .5f), new Vector2(0f, .5f));
        v.iconRect.sizeDelta = new Vector2(IconSide, IconSide);
        v.iconRect.anchoredPosition = new Vector2(PadLeft, 0f);
        v.iconImage = v.iconRect.gameObject.AddComponent<Image>();
        v.iconImage.preserveAspect = true;
        v.iconImage.raycastTarget = false;
        v.iconRect.gameObject.SetActive(false);

        // The triangle sprite points right: 10 long by 18 across, turned about its middle to point down, its base
        // along the band's bottom edge.
        v.tailRect = Part("Tail", v.root, new Vector2(.5f, 0f), new Vector2(.5f, .5f));
        v.tailRect.sizeDelta = new Vector2(TailHeight, 18f);
        v.tailRect.anchoredPosition = new Vector2(0f, -TailHeight * .5f + .5f);
        v.tailRect.localRotation = Quaternion.Euler(0f, 0f, -90f);
        v.tail = v.tailRect.gameObject.AddComponent<Image>();
        v.tail.sprite = triangle;
        v.tail.color = bandColour;
        v.tail.raycastTarget = false;

        v.arrowRect = Part("Arrow", v.root, new Vector2(.5f, 0f), new Vector2(.5f, .5f));
        v.arrowRect.sizeDelta = new Vector2(16f, 20f);
        v.arrow = v.arrowRect.gameObject.AddComponent<Image>();
        v.arrow.sprite = triangle;
        v.arrow.raycastTarget = false;
        v.arrowRect.gameObject.SetActive(false);

        v.root.gameObject.SetActive(false);
        return v;
    }

    // Sizes the band to its line (once per line, never per frame).
    void Dress(View v)
    {
        Color colour = ColourOf(v.speakerId);
        v.accent.color = colour;
        v.arrow.color = colour;
        float textMax = maxWidth - PadLeft - PadRight;
        // The plate draws its words plain (rich text off since 19 Oct). 26 Oct turned rich text on for a line that wore a chip,
        // the chip being a <sprite> in the words; 1 Nov 2026 (N069, N081) takes the picture out of the words altogether: it is
        // its own Image in the plate's left margin, the words indented beside it on every line, so it can neither stand over the
        // line under it nor be drawn as letters. The words are always plain.
        v.text.richText = false;
        v.text.text = v.line;
        UiSkin.Reading(v.text, false, true);   // 7 Nov 2026: the reading set when Settings' toggle is on (the header)
        float lineHeight = Mathf.Max(fontSize * 1.32f, OneLine(v.text));
        float wider = AskMaxWidth - PadLeft - PadRight;
        // 7 Nov 2026 (every thank-you on this plate; the header): a line that takes more than two lines on the 560 px plate takes
        // the wider one, and the lines its words need there (up to MostLines), so it is read whole (until now the third line was
        // cut to an ellipsis).
        int lines = 2;
        if (AskMaxWidth > maxWidth && LinesAt(v.text, v.line, textMax, lineHeight) > 2)
        {
            textMax = wider;
            lines = Mathf.Clamp(LinesAt(v.text, v.line, textMax, lineHeight), 2, MostLines);
        }
        v.text.maxVisibleLines = lines;
        Sprite picture = string.IsNullOrEmpty(v.icon) ? null : NoteIcons.SpriteOf(v.icon);
        const float indent = IconSide + IconGap;
        // A picture never costs the words a line (26 Oct 2026, Icons on notes): worn only when the words beside it wrap no
        // more than they would alone. 26 Oct 2026 (Readability; Night 2's lab: "his ask wears the cups chip ... ('Grace has a
        // box of cups. Get me a sleeve.': '')"): failing that on the 560 px plate, a line with a picture may take a wider
        // plate, AskMaxWidth, if that is what lets the picture on; every other line keeps the 560 px plate.
        bool wear = picture != null && NoLineLost(v.text, v.line, textMax, indent);
        if (picture != null && !wear && textMax < wider)
        {
            if (NoLineLost(v.text, v.line, wider, indent)) { wear = true; textMax = wider; }
        }
        v.iconShown = wear;
        v.iconImage.sprite = wear ? picture : null;
        if (v.iconRect.gameObject.activeSelf != wear) v.iconRect.gameObject.SetActive(wear);
        float shift = wear ? indent : 0f;
        float wordsMax = textMax - shift;
        v.textRect.offsetMin = new Vector2(PadLeft + shift, PadY);
        Vector2 preferred = v.text.GetPreferredValues(v.line, wordsMax, 0f);
        // 7 Nov 2026 (run 3 on his Mac: the reading set's 148 characters still ended in an ellipsis): a plate that wraps keeps the
        // whole width its lines were counted at. Trimmed to its longest line, the words re-wrapped in the narrower box and
        // needed a line more than the height allowed. A one-line plate still hugs its words.
        int need = LinesAt(v.text, v.line, wordsMax, lineHeight);
        bool wraps = need >= 2;
        float width = wraps ? textMax : Mathf.Min(wordsMax, Mathf.Ceil(preferred.x) + 2f) + shift;
        // The plate as tall as its words need (and a pixel over: run 4 on his Mac, the reading set's four lines cut to three and an
        // ellipsis when the lines' nominal height fell a fraction short of TMP's own), capped at MostLines' height only when the
        // words need more than that.
        float height = need <= lines ? Mathf.Max(lineHeight, Mathf.Ceil(preferred.y) + 1f)
                                     : Mathf.Min(LinesHeight(v.text, lines, lineHeight), Mathf.Max(lineHeight, Mathf.Ceil(preferred.y)));
        if (wear) height = Mathf.Max(height, IconSide);   // a one-line plate grows a few pixels round its picture
        v.size = new Vector2(width + PadLeft + PadRight, height + 2f * PadY);
        v.bandRect.sizeDelta = v.size;
        v.bandRect.anchoredPosition = Vector2.zero;
        v.root.sizeDelta = v.size;
    }

    // 7 Nov 2026: one line's height in the text's font and spacing as they are now (the reading set's lines are 1.5 em apart).
    static float OneLine(TMP_Text text) => text != null ? Mathf.Ceil(text.GetPreferredValues("Ag", 10000f, 0f).y) : 0f;

    // How tall <paramref name="lines"/> lines are in the text's font and spacing now (the first line, then each one under it).
    static float LinesHeight(TMP_Text text, int lines, float oneLine)
    {
        if (text == null || lines <= 1) return oneLine;
        float two = Mathf.Ceil(text.GetPreferredValues("Ag\nAg", 10000f, 0f).y);
        return oneLine + Mathf.Max(0f, two - oneLine) * (lines - 1);
    }

    // How many lines <paramref name="words"/> take in <paramref name="width"/>, in the text's font and spacing now.
    static int LinesAt(TMP_Text text, string words, float width, float oneLine)
    {
        if (text == null || string.IsNullOrEmpty(words)) return 1;
        float height = text.GetPreferredValues(words, width, 0f).y;
        float step = Mathf.Max(1f, LinesHeight(text, 2, oneLine) - oneLine);
        return 1 + Mathf.Max(0, Mathf.CeilToInt((height - oneLine - 1f) / step));
    }

    // The words wrap no more beside a picture (in width - indent) than alone (in width).
    static bool NoLineLost(TMP_Text text, string words, float width, float indent)
    {
        if (text == null || string.IsNullOrEmpty(words) || width - indent < 40f) return false;
        float alone = text.GetPreferredValues(words, width, 0f).y;
        float beside = text.GetPreferredValues(words, width - indent, 0f).y;
        return beside <= alone + .5f;
    }

    static RectTransform Part(string name, Transform parent, Vector2 anchor, Vector2 pivot)
    {
        var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = anchor;
        rect.pivot = pivot;
        return rect;
    }

    /// <summary>
    /// 8 Nov 2026 (Round 6; his call 7, icons as files): the bubble's tail and the choosing arrow, a file first in the icons'
    /// folder (bark/bark-bubble-tail.png), TriangleSprite its painter (the fallback, and what Fixit Fidget › Art › Icons 1 writes).
    /// </summary>
    public static readonly IconLibrary.Entry TailPicture = new IconLibrary.Entry("bark-bubble-tail", 20, 20, TriangleSprite);

    /// <summary>Barks' pictures (the icons' registry).</summary>
    public static IconLibrary.Entry[] Pictures => new[] { TailPicture };

    // A triangle pointing right (the tail and the arrow turn it).
    static Sprite TriangleSprite()
    {
        const int w = 20, h = 20;
        var texture = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, hideFlags = HideFlags.DontSave };
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float u = (x + .5f) / w, half = .5f * (1f - u);
                float dy = Mathf.Abs((y + .5f) / h - .5f);
                float edge = (half - dy) * h;
                texture.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(edge + .5f)));
            }
        texture.Apply();
        var sprite = Sprite.Create(texture, new Rect(0, 0, w, h), new Vector2(.5f, .5f), 100f);
        sprite.hideFlags = HideFlags.DontSave;
        return sprite;
    }
}
