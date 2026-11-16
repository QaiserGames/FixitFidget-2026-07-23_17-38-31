using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;

// ---------------------------------------------------------------------------
// THE FLOOR MARKER: A COLUMN OF LIGHT WHERE ACE SHOULD STAND (8 Nov 2026, Round 6; his verdict of 7 Nov after playing 195d12f)
//
// His words: "god we went backwards. when i say highlight, my vision really isn't to hold the players hand. we literally are doing
// a highlighted circle on everything and it looks so sooo ugly, all i wanted was that gta highlight where if a player dropped an
// item, the player knows where on the floor they must be on ... only in the tutorial aspect of the game ... that is a law,
// everything i say must LOOK exceptional on both first person and isometric". His calls (7 Nov, all approved): 1. every mark out
// (the ring on things, the screen-space floor disc, the quiet rings, the pins); 2. the marker: a GTA-style column of light, gold,
// world-space, at Day 1's four moments, never on a person, a cup, a table, a screw, a tool, or a place already visited; its size
// on the page he approved: "Radius 0.6 m, height 1.3 m"; 3. "tutorial" means Day 1 plus the first time a new station unlocks
// (once, ever).
//
// So, ONE THING IN THE ROOM, seen by whichever camera looks (the disc it replaces was a screen-space ellipse, and could never pass
// his law), built in code while playing, nothing in the scene:
//   * THE DISC: a flat quad on the floor, DiscRadius (0.7 m) each way, AboveFloor (3 mm) over the floor's top under it
//     (FloorTopOver), wearing the ring (Resources/Marks/marker-ring.png: a pale-gold rim at 0.53 m, a soft halo outside it out to
//     the quad's edge, a warm glow inside it; his to replace: Docs/Studio/art-placeholders.md; painted again in code if the file
//     is missing). Its colour is drawn brighter than a picture can be (_Intensity, past 1: the target's pale gold is that bright
//     before the café's tonemapper), its glow shaped per view (_GlowPower).
//   * THE COLUMN: an open cylinder (no caps), Radius (0.6 m), Height (1.3 m) tall, both faces drawn, in the marker's own shader
//     (Resources/Marks/FloorMarker.shader): bright at its silhouette, thin in its middle, fading to nothing well before its top,
//     with a faint top rim; gold at the base to cream at the top.
//   * BREATHING: scale BreathLow to BreathHigh (0.97 to 1.03) over BreathSeconds (2 s), a sine on UiClock (holds while the phone
//     pauses). Nothing faster.
//   * ARRIVAL: when Ace's feet come within ArriveRadius (0.45 m) of the line from where he stands to use the place to the marker's
//     middle (its walk-in: below), or the station's close-up opens on him, the marker shrinks and pops out over ArriveSeconds
//     (0.3 s) with the one soft sound the old disc used (juice.emote at .7), and does not come back for that step.
//   * WHERE: DayOneGuideUI names the place and where Ace stands to use it (the till's stand, the staff side across from a device's
//     tray, the bench's stand, the drinks machine's stand, the floor by a shelf) and calls Show every frame its line draws;
//     Hide(forget) when the line moves on. Day 1 gives the four moments by itself; after that, each station the first time the
//     line names it (the thrift shelf, the back shelf). Nothing in the game can lie on the floor at this HEAD (PlayerCarry has no
//     drop), so there is no marker for a dropped item.
//   * ONCE, EVER: a taught place never gets the marker again (TaughtKeyPrefix + the place in PlayerPrefs, RefillGuide's
//     convention). A LAB NEVER WRITES IT: in a lab session (CafeLab.Active) the Play session's own memory counts. From Day 2 on,
//     Day 1's four places count as taught whatever the memory says (DayOnePlace).
// The labs read the readers under "what checks read", and LabShow / LabRelease / LabHidden / LabHideDisc are the lab's hands.
//
// 8 NOV 2026 (Fix A2, after run 1's photos): the disc had lain inside the staff zone's inset and its mats (their tops 1.65 to
// 2.9 cm over the stand points' y 0) and ZTest LEqual hid every pixel of it, so it stands on the floor's top under it
// (FloorTopOver); the column's look was fitted to the target's (the shader's constants, FirstPersonStrength); never a Day 1
// marker past Day 1.
//
// 8 NOV 2026 (Fix A3, after run 2's photos: the director's review, /root/r6/reports/director-run2.md §1, §6, §7; his law and his
// "My vision really isn't to hold the players hand"):
//   1. NEVER OVER A PERSON, NEVER ROUND ONE. From the roof the marker drew through everything (ZTest Always: A2's answer to the
//      counter hiding it), so at the tray it lay over Grace ("her head is inside the ring; her green patience bar lies across its
//      middle ... its front arc crosses her body", 02a) and on the thrift step it ringed Ace at the bench (bench3/00, dirt/05). Now
//      it is depth tested in both views, as anything in the room is (ZTest LEqual: a person in front of it hides it), and it
//      stands where the roof sees the floor (2. below), so nothing needs to see it through a counter. Where the roof can't see all
//      of its rim (the tray's: the device must stay in Ace's reach from the ring, and the counter hides the floor there), the
//      counter hides its near arc as it would hide anything standing there, and its column rises behind the counter: a thing in
//      the aisle, never a ring drawn on the counter. And it fades while anyone's feet are inside its rim (FeetInside: the café's
//      people, and Ace unless he is walking into it, which pops it).
//   2. ON FLOOR THE ROOF CAN SEE (WhereItStands). The stand points sit hard against the counter, where the roof camera's pitch
//      hides the floor: from its home pose (CmShopCam, 43 degrees down from 34 m) the front counter's 1.095 m top hides the aisle
//      floor back to z 15.69, and the back bar starts at z 16.90, so the roof sees 1.1 to 1.5 m of aisle (the director: "the
//      till's covers the very pixels of the screen disc he rejected on 7 Nov"). The marker now stands at the nearest spot to the
//      stand point (within the place's MaxShift: what keeps the station in Ace's reach from it) whose rim the home pose sees past
//      every solid thing (rays against the room's bounds), on open floor, reached without crossing anything solid. Run 2's
//      stand points moved: the till's 1.8 m back into the aisle, the bench's 0.9 m, the machine's 0.2 m (off the back bar), the
//      tray's up to its 1.2 m (its near arc behind the counter). Ace still arrives where he stands to use it: the walk-in is the
//      line from the stand point to the marker's middle.
//   3. THE SIZE HE APPROVED, BOTH VIEWS. 1.3 m tall, not A2's 1.8 m ("a tall glass silo, not the low drum he approved"). From the
//      roof, not A2's 2.33x footprint and 1.4x height everywhere: a 2.8 m ring can't lie in 1.1 to 1.5 m of visible aisle, it lay
//      on the counters and round the people at them. Instead each place's own scale (RoofScale; the coordinator's follow-up, "the
//      target picture is the contract", the target's ring about 97 px across): the largest from 1x up to the target's 2.33x at
//      which the ring still lies whole on floor the roof sees, clear of every piece on the floor and of other stations' stand points
//      (Grow), the column by the same factor so the drum keeps its shape. In this café's 1.2 m of visible aisle that is 1x to
//      1.05x, about 40-42 px across (the report's table): the target's size needs a ring 2.7 m across. First person is 1x.
//   4. THE TARGET'S PALE GOLD, ITS HALO, ITS GLOW. Run 2's ring was "a darker mustard line, (204,180,85) at its rim with +9 to +16
//      in red inside it"; the target is (228,201,123), brightest (242,218,144), with a soft halo and "a warm glow just inside the
//      rim that lifts the floor by +50 to +70 in red". Through a model of the café's post chain (exposure +0.2, Neutral, saturation
//      +8; A2's, which reproduces run 2's 04a ring within 7 levels): the ring's hue #FFC76D drawn at 1.6 from the roof (Overhead*)
//      and 1.35 in first person (FirstPerson*) lands its rim on about (232,207,131) and (228,201,122), the glow inside lifting bare
//      floor about +50 red from the roof and +30 in first person; on a dark mat the middle is lifted too, so it no longer reads
//      as a hole (04b).
//   5. NEVER A WALL ACROSS HIS VIEW: its drawn share of the screen (the box round its rim and its mouth) is never above
//      ShareGone (15 %): full at ShareFull (10 %), gone at 15 % (dirt/02: 40 %). A 1.3 m drum seen from eye height reaches 15 %
//      about 2.3 m away. (A2's camera-near fade, 1.5 to 1 m, was too near.)
//   6. A PLACE ALREADY VISITED (the production audit of run 2's Day 1, the autopilot at human speed: the tray's marker came back
//      at 4:25 PM for Malcom's phone after Grace's camera had used it at 10:22): a place counted as taught only when Ace's feet
//      tripped the 0.45 m pop, and the autopilot, or a player taking the device from a step away, never did. Now a place is
//      taught as soon as its step is done (StepDone): Ace behind the counter, a device lifted off the tray, the device he carried
//      set on the bench, a poured drink in his hands, the find off its shelf; checked every frame and as the line moves on.
//
// 8 NOV 2026 (Fix A4, after run 3's Day 1 guide lab):
//   1. THE SEARCH READS THE SCENE AS IT IS DRAWN (WhereItStands). Run 3's bench from the roof: "0.00 m back ... 0 of 16 points of
//      its rim" (03a: only the column's glass shows over the bench, the ring hidden behind it), where the model had said 0.90 m and
//      13 of 16. The search tested the renderers' boxes, and a box holds the air round its piece, so near the bench every spot
//      looked hidden or built on and it fell back to the stand point. Now each rim point's sight line from the roof's home pose is
//      cast against the colliders (SightRadius thick: a counter's stone stands a few centimetres over its collider), counting only
//      where an opaque piece is drawn (glass is drawn through; a collider's spare air or an invisible blocker hides nothing), and
//      against the own triangles of the drawn pieces that have no collider; the floor under the ring is open when no collider of a
//      piece standing on the floor overlaps the space over it. What hid the rim, or held the floor, is kept by name (RoofNote),
//      and the lab notes it at every place. The places' stand points, the look and the rules are unchanged.
//   2. A COMING-OUT IS ONCE A STEP. Run 3 counted the tray twice ("times out: the counter 1, the intake tray 2, ..."), though
//      the tray was taught by its step and never pointed at again. The second was the lab's own 1 Nov check (two cups in his
//      hands at 48.4 s): the line said "Hands full. Set one down.", which names no place, so the guide's Hide(true) forgot the
//      tray's step, and at 48.9 s "Pick up Grace's camera." started it again, counted as a new coming-out. The marker was right
//      (it must not point at the tray while he can't pick anything up, and the tray wasn't visited); the count was wrong. Back
//      at the same untaught place after a line that named no place (hands full, the impatience card, a moment waiting) it is
//      that step's marker again (ReturnsAt), not a new coming-out (CameOutAt); another place named in between, it is a new one.
//
// 16 NOV 2026 (the ledger's hole 9; the lead's call: "what the cart taught counts as taught. What is new in the café is a room"): a
// game that came through the cart learned where to stand to serve from the cart's one marker, so on the café's Day 1 the counter
// counts as taught and its marker never comes out (Taught: Spine.CartTaught, read from the save's quest record); the tray's, the
// bench's and the machine's come out once each, as they always have (on the barrow those were an arm's length apart; in the café
// they are places to walk to). A game that never saw the cart (an older save, a lab started at the café) is taught all four.
// ---------------------------------------------------------------------------
[DefaultExecutionOrder(910)]
public sealed class FloorMarker : MonoBehaviour
{
    /// <summary>The places a Now line can send Ace to (and None).</summary>
    public enum Place { None, Counter, Tray, Bench, Machine, BackShelf, ThriftShelf }

    /// <summary>The column's radius and height and how far over the floor's top the disc lies (metres): his approved "Radius 0.6
    /// m, height 1.3 m" (8 Nov 2026, Fix A3: back from A2's 1.8 m, the director's "a tall glass silo, not the low drum").</summary>
    public const float Radius = .6f, Height = 1.3f, AboveFloor = .003f;
    /// <summary>The disc's quad, each way from its middle (metres): wider than the column so the ring's halo spreads past its rim
    /// (the rim lies at RimMiddle of it, its outer edge RimOuter from the middle, inside the column's foot).</summary>
    public const float DiscRadius = .7f;
    /// <summary>The ring's rim on the disc: its middle as a share of DiscRadius (0.53 m), and its outer edge in metres (what the
    /// feet rule and the roof's sight of it measure).</summary>
    public const float RimMiddle = .757f, RimOuter = .555f;
    /// <summary>
    /// From above, each place's own scale, footprint and column alike (8 Nov 2026, Fix A3, the coordinator's follow-up: the header's
    /// item 3): the largest from 1x up to RoofScaleMax (A2's 2.33x, the target's ring about 97 px across), tried from the top in
    /// RoofScaleStep steps (2.33, 2.30, ... 1.05: a ring moves only for a visible gain), at which a centre within the place's
    /// MaxShift keeps the 1x search's rules, the ring whole on floor the roof sees (no more of its rim hidden, in metres of rim, than
    /// at 1x: whole at 1x, whole at that scale; the tray, half behind the counter at 1x, doesn't grow round that) with no piece
    /// standing on the floor under it, reached without crossing one, and no other station's stand point within its rim and
    /// StationClear (Ace's feet at work there are never ringed). First person is always 1x.
    /// </summary>
    public const float RoofScaleMax = 2.33f, RoofScaleStep = .05f, StationClear = .3f;
    /// <summary>The column's alpha times this in first person and from above (A2, fitted to the target: a dark cabinet behind it
    /// lifted by about 20 levels, not run 1's 80).</summary>
    public const float FirstPersonStrength = .37f, OverheadStrength = .42f;
    /// <summary>
    /// The disc's colour times this (past 1: an HDR colour; the target's pale gold is (1.33, 0.75, 0.20) in linear light before the
    /// café's tonemapper, brighter than a picture can hold) and its alpha to this power (under 1 the glow inside the rim rises,
    /// the solid rim stays), per view. 8 Nov 2026 (Fix A3), chosen on a model of the post chain: from the roof the rim lands on
    /// about (232,207,131) and bare floor just inside it rises about +50 in red (the target: (228,201,123), +50 to +70); in first
    /// person about (228,201,122) and +30 (the target's: (224,199,126)), a dark mat's middle lifted about +40, not a hole.
    /// </summary>
    public const float FirstPersonIntensity = 1.35f, OverheadIntensity = 1.6f;
    public const float FirstPersonGlow = 1.3f, OverheadGlow = .7f;
    /// <summary>Never a wall across his view (8 Nov 2026, Fix A3, the director's dirt/02: "the column covers the left 40 % of the
    /// screen"): full while its drawn share of the screen is ShareFull or less, gone at ShareGone.</summary>
    public const float ShareFull = .10f, ShareGone = .15f;
    /// <summary>Its size in first person on the cart (of its own): seen whole from anywhere in Ace's yard.</summary>
    public const float CartFirstPerson = .6f;
    /// <summary>Never round a person (Fix A3): the fade while anyone's feet are inside its rim, and how fast Ace must be walking
    /// toward its middle to count as walking into it (metres a second).</summary>
    public const float FeetFadeSeconds = .25f, WalkingIn = .25f;
    /// <summary>The flat things that carry the marker (FloorTopOver): no taller than this, their tops no higher than this over the
    /// floor point (metres). The staff zone's inset with a mat on it is 2.9 cm.</summary>
    public const float MaxLift = .05f;
    /// <summary>The breath: BreathLow to BreathHigh and back over BreathSeconds (a sine), nothing faster.</summary>
    public const float BreathSeconds = 2f, BreathLow = .97f, BreathHigh = 1.03f;
    /// <summary>Ace is there within ArriveRadius of the walk-in (metres, flat); the marker pops out over ArriveSeconds.</summary>
    public const float ArriveRadius = .45f, ArriveSeconds = .3f;
    /// <summary>Coming out: from PopFrom of its size to its size over PopSeconds (no sound: the arrival has the one sound).</summary>
    public const float PopSeconds = .25f, PopFrom = .6f;
    /// <summary>
    /// Where it stands (WhereItStands): candidates every SearchStep metres out from the stand point, SearchDirections round each
    /// ring of them, RimSamples points of the rim looked at from the roof's home pose. Things that hide it are the room's pieces
    /// that stand in it (their bottom under StandsBelow over the floor, their top over MaxLift: not a mat) and stand on its floor
    /// (under OnTheFloorBelow: a counter, a cabinet, as opposed to a till on a counter), smaller than RoomSized each way. Since
    /// Fix A4 they are read as drawn: sight lines cast SightRadius thick against the colliders (and the triangles of pieces with no
    /// collider), the floor's openness an overlap against the colliders from FloorClear over the floor up to StandsBelow.
    /// </summary>
    public const float SearchStep = .1f, StandsBelow = 1.6f, OnTheFloorBelow = .3f, RoomSized = 6f, SightRadius = .03f, FloorClear = .05f;
    public const int SearchDirections = 24, RimSamples = 16;
    /// <summary>The one soft sound, as Ace arrives: the old disc's (SoundBank juice.emote).</summary>
    public const string PopCue = "juice.emote";
    public const float PopVolume = .7f;
    /// <summary>Gold at the column's base to cream at its top.</summary>
    public static readonly Color Gold = new Color(0xF2 / 255f, 0xC1 / 255f, 0x4E / 255f, 1f);
    public static readonly Color Cream = new Color(1f, 0xEC / 255f, 0xAA / 255f, 1f);
    /// <summary>The ring's hue (8 Nov 2026, Fix A3): the target's pale gold divided by its brightness (draw_floor_marker.py).</summary>
    public static readonly Color RingHue = new Color(1f, 0xC7 / 255f, 0x6D / 255f, 1f);
    /// <summary>The settings key a taught place is kept under (TaughtKeyPrefix + the place's name): never written by a lab.</summary>
    public const string TaughtKeyPrefix = "FixitFidget.Marker.Taught.";
    /// <summary>The shader (its name, and its file's path under Resources) and the ring texture (Resources, so a build keeps them).</summary>
    public const string ShaderName = "Fixit Fidget/Floor marker";
    public const string ShaderResource = "Marks/FloorMarker";
    public const string RingTexture = "Marks/marker-ring";
    /// <summary>The column's mesh: this many sides.</summary>
    public const int Sides = 48;

    /// <summary>
    /// How far the marker may stand from where Ace stands to use the place (metres), so the place stays in his reach from its
    /// middle: behind the counter reaches 2.5 m from the till's stand (PlayerInteractor's Counter Range); E reaches 2.2 m from
    /// above, so the tray's device (0.9 m over the counter from its stand point), the shelves' crates; the bench 2 m from its
    /// stand (Bench Range); the drinks close-up opens within 1.5 m of the machine's stand (Station Enter Range).
    /// </summary>
    public static float MaxShift(Place place) => place switch
    {
        Place.Counter => 2f,
        Place.Tray => 1.2f,
        Place.Bench => 1.2f,
        Place.Machine => .9f,
        Place.BackShelf => .6f,
        Place.ThriftShelf => 1.2f,
        _ => 0f,
    };

    public static FloorMarker Instance { get; private set; }

    /// <summary>For a lab's photo: true keeps the marker undrawn (one frame, to compare the pixels). Never set by the game.</summary>
    public static bool LabHidden;
    /// <summary>For a lab's photo: true keeps the disc alone undrawn, the column drawn (one frame: the ring's own pixels). Never set by the game.</summary>
    public static bool LabHideDisc;
    /// <summary>What the marker drew with, for the labs: "own/file" is the real look; anything else is a fallback.</summary>
    public static string ShaderReport = "";

    static readonly HashSet<Place> taughtInLab = new HashSet<Place>();
    static readonly Dictionary<Place, bool> taughtKnown = new Dictionary<Place, bool>();
    static readonly Dictionary<(Place, Vector3Int), (Vector3 at, int seen, float scale, string note)> placed = new Dictionary<(Place, Vector3Int), (Vector3, int, float, string)>();
    static readonly Dictionary<Place, int> cameOut = new Dictionary<Place, int>();
    static readonly Dictionary<Place, int> cameBack = new Dictionary<Place, int>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        Instance = null;
        LabHidden = false;
        LabHideDisc = false;
        ShaderReport = "";
        taughtInLab.Clear();
        taughtKnown.Clear();
        placed.Clear();
        cameOut.Clear();
        cameBack.Clear();
        Diary.Clear();
    }

    /// <summary>The marker of this Play session (made on first use; nothing outside Play).</summary>
    public static FloorMarker Ensure()
    {
        if (Instance != null) return Instance;
        if (!Application.isPlaying) return null;
        var go = new GameObject("Floor marker (while playing)") { hideFlags = PlaySessionLeftovers.RuntimeFlags };
        return go.AddComponent<FloorMarker>();
    }

    // ------------------------------------------------------------------ once, ever

    /// <summary>Ace has arrived on this place's marker, or done its step, before (his settings; in a lab, this Play session's memory).</summary>
    public static bool Taught(Place place)
    {
        if (place == Place.None) return true;
        // 10 Nov 2026 (the spine): no marker on the cart. Its four places are an arm's length apart on one counter; the marker
        // is the café's lesson (where to stand in a room), and Day 1 there still gives it, each place once.
        // 14 Nov 2026 (storyboard 1: "The one floor marker shows where to stand for the first coffee, then never again"): on the
        // cart only Ace's place behind it, until he has stood on it or sold that coffee.
        if (Spine.OnCart) return place != Place.Counter || cartPlaceTaught || Quests.Counter(Quests.CountCartDrinks) > 0;
        // 16 Nov 2026 (the ledger's hole 9: "what the cart taught counts as taught"): after the cart, the counter's lesson was its one
        // marker (stand behind it to serve), so the café's Day 1 doesn't bring the counter's out; Grace at the till and "Talk to Grace"
        // say where to go. Known from the save (Spine.CartTaught), in a lab as in play. The tray, the bench and the machine are new
        // places in a room (on the barrow they were an arm's length apart) and come out once each, as before.
        if (place == Place.Counter && Spine.CartTaught(Spine.CartLesson.TheTill)) return true;
        // 8 Nov 2026 (Fix A2): a save past Day 1 never shows a Day 1 marker (a lab's memory starts empty, an older save has no keys).
        if (DayOnePlace(place) && DayClock.Instance != null && DayClock.Instance.Day >= 2) return true;
        if (CafeLab.Active) return taughtInLab.Contains(place);
        if (taughtKnown.TryGetValue(place, out bool known)) return known;
        bool taught = PlayerPrefs.GetInt(TaughtKeyPrefix + place, 0) == 1;
        taughtKnown[place] = taught;
        return taught;
    }

    /// <summary>Day 1's four places (the counter, the tray, the bench, the machine): taught by Day 1 itself (Taught).</summary>
    public static bool DayOnePlace(Place place) => place == Place.Counter || place == Place.Tray || place == Place.Bench || place == Place.Machine;

    static bool cartPlaceTaught;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ForgetTheCartsPlace() => cartPlaceTaught = false;

    static void Teach(Place place)
    {
        if (place == Place.None) return;
        // 14 Nov 2026: the cart's one marker is the cart's own to remember while its morning plays. 16 Nov 2026: after the keys the
        // café knows it from the save, not from this (Taught: Spine.CartTaught).
        if (Spine.OnCart) { cartPlaceTaught = true; return; }
        Note($"{place} taught{(CafeLab.Active ? " (the lab's memory)" : "")}");
        if (CafeLab.Active) { taughtInLab.Add(place); return; }
        if (taughtKnown.TryGetValue(place, out bool known) && known) return;
        taughtKnown[place] = true;
        PlayerPrefs.SetInt(TaughtKeyPrefix + place, 1);
        PlayerPrefs.Save();
    }

    /// <summary>
    /// 9 Nov 2026 (run 5's autopilot day: the counter 5 times, the machine 4, Ace standing 4 m from the till all day): the lab's
    /// autopilot serves a customer, makes a drink or takes a repair to the bench without moving Ace, so the place a player would
    /// have stood at to do it is taught as a player's doing it would teach it (CafeLab: at the accept, the drink, the repair). Only
    /// in a lab; a marker pointing there pops out silently, as a step done from a step away does.
    /// </summary>
    public static void TaughtByTheAutopilot(Place place)
    {
        if (!CafeLab.Active || place == Place.None || Taught(place)) return;
        Note($"{place} taught by the lab's autopilot (what a player's hands would have done)");
        FloorMarker marker = Instance;
        if (marker != null && marker.stepPlace == place && marker.state == State.Pointing) { marker.Arrive(true, true); return; }
        Teach(place);
    }

    /// <summary>
    /// A new game forgets every taught place (the integrator, 8 Nov 2026): the marker is the tutorial's, and New Game is the one
    /// moment "once, ever" starts again; Continue keeps the memory. Never in a lab (a lab session's memory is its own).
    /// </summary>
    public static void ForgetTaught()
    {
        taughtKnown.Clear();
        taughtInLab.Clear();
        cameOut.Clear();
        cameBack.Clear();
        if (CafeLab.Active) return;
        foreach (Place place in System.Enum.GetValues(typeof(Place)))
            if (place != Place.None) PlayerPrefs.DeleteKey(TaughtKeyPrefix + place);
        PlayerPrefs.Save();
    }

    /// <summary>How many times the game brought the marker out at this place this session (the lab's hand never counts): his call 2's
    /// "never ... a place already visited" is at most once a place (8 Nov 2026, Fix A3, the production audit). Once a step (Fix A4):
    /// its return to the same untaught place after a line that named no place is ReturnsAt's, not a coming-out.</summary>
    public static int CameOutAt(Place place) => cameOut.TryGetValue(place, out int n) ? n : 0;

    /// <summary>9 Nov 2026 (run 4's autopilot day: the marker came out 5 times at the counter): the marker's own diary for the labs, one
    /// line per coming-out, return and teaching (the hour, the place, where Ace stood from the stand point and the marker's point,
    /// what taught it); at most 60 lines.</summary>
    public static readonly List<string> Diary = new List<string>();

    static void Note(string what)
    {
        if (Diary.Count >= 60) return;
        string hour = DayClock.Instance != null ? DayClock.HourWords(DayClock.Instance.CurrentHour) : $"{Time.time:0.0} s";
        Diary.Add($"{hour}: {what}");
    }
    /// <summary>How many times the marker came back to this place for the same step, after a line that named no place in between
    /// (hands full, the impatience card, a moment waiting): never a coming-out (8 Nov 2026, Fix A4, run 3's tray).</summary>
    public static int ReturnsAt(Place place) => cameBack.TryGetValue(place, out int n) ? n : 0;

    // ------------------------------------------------------------------ where it stands (8 Nov 2026, Fix A3: the header's item 2)

    /// <summary>
    /// Where the marker stands for this place and stand point: the nearest spot within MaxShift whose rim the overhead camera's
    /// home pose sees, on open floor, reached from the stand point without crossing anything solid (the stand point itself when
    /// nothing better is in reach, or with no camera to ask). Worked out once a place and stand point (cached).
    /// </summary>
    public static Vector3 WhereItStands(Place place, Vector3 stand) => Where(place, stand).at;

    /// <summary>How many of RimSamples points of the rim the roof's home pose sees there, at the place's roof scale (0 when it couldn't
    /// be worked out).</summary>
    public static int SeenFromTheRoof(Place place, Vector3 stand) => Where(place, stand).seen;

    /// <summary>The place's scale from above, footprint and column alike (1 when it couldn't be worked out): RoofScaleMax's rules.</summary>
    public static float RoofScaleFor(Place place, Vector3 stand) => Where(place, stand).scale;

    /// <summary>What the roof's sight met where it stands, by the scene's own names: the pieces that hid points of its rim (each one's
    /// first, nearest the eye), and when no spot within reach had open floor, the pieces that held it (8 Nov 2026, Fix A4: the lab
    /// notes it at every place, "which pieces stopped the bench"). Empty when it couldn't be worked out.</summary>
    public static string RoofNote(Place place, Vector3 stand) => Where(place, stand).note;

    static (Vector3 at, int seen, float scale, string note) Where(Place place, Vector3 stand)
    {
        if (place == Place.None || stand == Vector3.zero) return (stand, 0, 1f, "");
        // 15 Nov 2026 (the cart): where he stands, its own size. A barrow's three places are an arm apart and the eye over the
        // car park is three times nearer than the café's roof: grown to be seen from a roof (2.33) and kept its rim and a step
        // clear of the other places' stand points, it stood a metre and a half out in the car park, past Ace's own fence, and
        // so big so near the eye that the never-a-wall rule drew none of it (the morning's second whole run: "showing False").
        if (Spine.OnCart) return (stand, RimSamples, 1f, "on the cart: at the stand point, its own size");
        var key = (place, Vector3Int.RoundToInt(stand * 100f));
        if (placed.TryGetValue(key, out var known)) return known;
        if (!RoofHome(out Vector3 roof)) return (stand, 0, 1f, "");
        float shift = MaxShift(place);
        Scene scene = Look(roof, stand, shift + RimOuter * RoofScaleMax * BreathHigh + 3f);
        var found = Search(stand, shift, scene);
        Vector3 at = found.at;
        int seen = found.seen;
        float scale = found.seen > 0 ? Grow(stand, shift, scene, found.seen, ref at, ref seen) : 1f;
        var result = (at, seen, scale, Account(scene, at, RimOuter * scale * BreathHigh, found.open));
        placed[key] = result;
        return result;
    }

    // The place's roof scale (8 Nov 2026, Fix A3, the coordinator's follow-up; RoofScaleMax says the rules): from the top, the first
    // scale at which a centre within reach keeps them, its centre the nearest to the stand point (for both views: the marker never
    // jumps as the view turns); 1 and the 1x centre when none does.
    static float Grow(Vector3 stand, float shift, Scene scene, int seenAtOne, ref Vector3 at, ref int seen)
    {
        bool walkableHere = NavMesh.SamplePosition(stand, out NavMeshHit _, .5f, NavMesh.AllAreas);
        int steps = Mathf.FloorToInt((RoofScaleMax - 1f) / RoofScaleStep + 1e-3f);
        int rings = Mathf.RoundToInt(shift / SearchStep);
        for (int n = steps + 1; n >= 1; n--)
        {
            float scale = n > steps ? RoofScaleMax : 1f + n * RoofScaleStep;
            if (n == steps && Mathf.Abs(scale - RoofScaleMax) < 1e-3f) continue;   // RoofScaleMax on a step: tried already
            float rim = RimOuter * scale * BreathHigh;
            // No more of its rim hidden, in metres of rim, than at 1x: (16 - seen) x scale <= (16 - seen at 1x).
            int need = Mathf.CeilToInt(RimSamples - (RimSamples - seenAtOne) / scale - 1e-4f);
            for (int k = 0; k <= rings; k++)
            {
                int around = k == 0 ? 1 : SearchDirections;
                for (int d = 0; d < around; d++)
                {
                    float angle = d * Mathf.PI * 2f / SearchDirections;
                    Vector3 here = stand + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * (k * SearchStep);
                    if (!ClearOfStations(here, rim + StationClear, stand) || !OpenFloor(here, rim, scene) || !ReachedFrom(stand, here, scene)) continue;
                    if (walkableHere && !NavMesh.SamplePosition(here, out NavMeshHit _, .3f, NavMesh.AllAreas)) continue;
                    if (!Seen(scene, here + Vector3.up * .02f)) continue;
                    int seenHere = RimSeen(scene, here, rim);
                    if (seenHere < need) continue;
                    at = here;
                    seen = seenHere;
                    return scale;
                }
            }
        }
        return 1f;
    }

    // No station's stand point but the place's own (the one at its stand point) within `clear` (flat) of `at`.
    static bool ClearOfStations(Vector3 at, float clear, Vector3 own)
    {
        foreach (StationInteractable station in StationInteractable.All)
        {
            if (station == null || station.StandPoint == null) continue;
            Vector3 p = station.StandPoint.position;
            if (Flat(p - own) < .3f) continue;
            if (Flat(p - at) < clear) return false;
        }
        return true;
    }

    // The overhead camera's home pose (CafeViewMode: the authored overhead camera's turn, tilt and distance round the café's focus;
    // R3 returns to it, and the labs photograph from it): where the roof looks from.
    static bool RoofHome(out Vector3 eye)
    {
        eye = Vector3.zero;
        PlayerCarry carry = PlayerCarry.Instance;
        CafeViewMode mode = carry != null ? carry.GetComponent<CafeViewMode>() : null;
        if (mode == null) return false;
        Vector3 home = mode.OverheadHome;
        if (home.z <= 1f) return false;
        eye = mode.isometricFocus - Quaternion.Euler(home.y, home.x, 0f) * Vector3.forward * home.z;
        return true;
    }

    // ------------------------------------------------------------------ the scene as it is drawn (8 Nov 2026, Fix A4: the header's item 1)

    static readonly RaycastHit[] castHits = new RaycastHit[64];
    static readonly Collider[] overlapping = new Collider[64], holding = new Collider[64];

    // A drawn piece near the place with no collider of its own (a lamp, a prop): its own triangles in world space, three corners
    // each, read on first use; null when they can't be read here, and then its box stands in for it (the lab's note says so).
    sealed class Bare
    {
        public Renderer renderer;
        public Bounds bounds;
        public bool onTheFloor, read;
        public Vector3[] triangles;
    }

    // One place's search's view of the café: the roof's eye, the floor's height, Ace and the marker (never in the way), the walls the
    // roof cuts away, the drawn pieces with no collider, the drawn renderers each collider is the solid of, and, for the lab's note,
    // what held the floor and the last sight line's first hider (null: seen).
    sealed class Scene
    {
        public Vector3 eye;
        public float floor;
        public Transform ace, own;
        public readonly HashSet<Renderer> cut = new HashSet<Renderer>();
        public readonly List<Bare> bare = new List<Bare>();
        public readonly Dictionary<Collider, Renderer[]> pieces = new Dictionary<Collider, Renderer[]>();
        public readonly Dictionary<string, int> held = new Dictionary<string, int>();
        public string hider;
    }

    // The café as the search reads it round a stand point (the pieces with no collider within `within` metres of it, flat).
    static Scene Look(Vector3 eye, Vector3 stand, float within)
    {
        var scene = new Scene { eye = eye, floor = stand.y };
        PlayerCarry carry = PlayerCarry.Instance;
        scene.ace = carry != null ? carry.transform : null;
        scene.own = Instance != null ? Instance.transform : null;
        CafeViewMode mode = carry != null ? carry.GetComponent<CafeViewMode>() : null;
        if (mode != null)
        {
            foreach (Renderer r in mode.cutawayWalls) if (r != null) scene.cut.Add(r);
            foreach (Renderer r in mode.overheadFixtures) if (r != null) scene.cut.Add(r);
        }
        foreach (MeshRenderer r in FindObjectsByType<MeshRenderer>(FindObjectsInactive.Exclude))
        {
            if (r == null || !Drawn(r, scene)) continue;
            Bounds b = r.bounds;
            if (!InTheRoom(b, scene)) continue;
            Vector3 c = b.ClosestPoint(new Vector3(stand.x, b.center.y, stand.z)) - stand;
            c.y = 0f;
            if (c.sqrMagnitude > within * within || !Opaque(r) || Ignored(r.transform, scene) || HasCollider(r.transform)) continue;
            scene.bare.Add(new Bare { renderer = r, bounds = b, onTheFloor = b.min.y < scene.floor + OnTheFloorBelow });
        }
        return scene;
    }

    // Drawn now and from the roof: enabled, not the marker's own, not a wall or fixture the overhead view cuts away, not particles.
    static bool Drawn(Renderer r, Scene scene) =>
        r.enabled && !r.forceRenderingOff && !(r is ParticleSystemRenderer) && !scene.cut.Contains(r)
        && !(scene.own != null && r.transform.IsChildOf(scene.own));

    // Standing in the room: its bottom under StandsBelow over the floor (not the hanging lamps, the beams or the ceiling), its top
    // over MaxLift (not a mat or the staff zone's inset), not the size of the room (the floor).
    static bool InTheRoom(Bounds b, Scene scene) =>
        b.min.y < scene.floor + StandsBelow && b.max.y > scene.floor + MaxLift && !(b.size.x > RoomSized && b.size.z > RoomSized);

    // Never what hides the marker or holds its floor: Ace and what he holds, the café's people (they hide it as they stand in front of
    // it, by depth), the devices and cups (they come and go), the marker's own.
    static bool Ignored(Transform t, Scene scene) =>
        scene.ace != null && t.IsChildOf(scene.ace) || scene.own != null && t.IsChildOf(scene.own)
        || t.GetComponentInParent<NpcLocomotion>() != null || t.GetComponentInParent<JobBase>() != null;

    // Drawn into the depth the marker is tested against (the opaque and cut-out queues); glass and the like are drawn through.
    static bool Opaque(Renderer r)
    {
        foreach (Material m in r.sharedMaterials)
            if (m != null && m.renderQueue <= (int)RenderQueue.GeometryLast) return true;
        return false;
    }

    static bool Real(Collider c) => c != null && c.enabled && !c.isTrigger;

    // The piece has a collider: on it, under it, or on its parent (a counter's solid beside its stone): its sight lines are its
    // collider's then. Without one, its own triangles (Bare).
    static bool HasCollider(Transform t)
    {
        foreach (Collider c in t.GetComponentsInChildren<Collider>()) if (Real(c)) return true;
        if (t.parent != null) foreach (Collider c in t.parent.GetComponents<Collider>()) if (Real(c)) return true;
        return false;
    }

    // A collider that is the solid of a piece in the room (real, in the room, not Ace's, a person's, a device's or the marker's).
    static bool InRoom(Collider c, Scene scene) => Real(c) && InTheRoom(c.bounds, scene) && !Ignored(c.transform, scene);

    // The drawn renderers a collider is the solid of: on its object and under it, else on its parent and under that. None: a
    // collider nobody sees (the roof sees past it).
    static Renderer[] PieceOf(Collider c, Scene scene)
    {
        if (scene.pieces.TryGetValue(c, out Renderer[] known)) return known;
        var found = new List<Renderer>();
        Collect(c.transform, scene, found);
        if (found.Count == 0 && c.transform.parent != null) Collect(c.transform.parent, scene, found);
        Renderer[] piece = found.ToArray();
        scene.pieces[c] = piece;
        return piece;
    }

    static void Collect(Transform t, Scene scene, List<Renderer> into)
    {
        foreach (Renderer r in t.GetComponentsInChildren<Renderer>())
            if (Drawn(r, scene) && InTheRoom(r.bounds, scene)) into.Add(r);
    }

    // This collider hides what lies behind it from the roof at `point`, where the sight line met it: a piece in the room with an
    // opaque renderer drawn there (within 10 cm: the stone over a counter's collider). Glass is drawn through (it writes no depth);
    // a collider's spare air, out past anything drawn, hides nothing.
    static bool Hides(Collider c, Vector3 point, Scene scene)
    {
        if (!InRoom(c, scene)) return false;
        foreach (Renderer r in PieceOf(c, scene))
        {
            if (!Opaque(r)) continue;
            Bounds drawn = r.bounds;
            drawn.Expand(.2f);
            if (drawn.Contains(point)) return true;
        }
        return false;
    }

    // This collider is a drawn piece standing on the floor (a counter, a cabinet, a stool; not a till on a counter; an invisible
    // blocker isn't: the walkable floor says where Ace can't stand).
    static bool OnTheFloor(Collider c, Scene scene) => InRoom(c, scene) && c.bounds.min.y < scene.floor + OnTheFloorBelow && PieceOf(c, scene).Length > 0;

    // A piece with no collider: where the sight line first meets its own triangles (metres from the eye; MaxValue: not before
    // `max`), or its box when they can't be read.
    static float HitOn(Bare piece, Vector3 eye, Vector3 dir, float max)
    {
        if (!piece.read) { piece.read = true; piece.triangles = Triangles(piece.renderer); }
        Vector3[] tri = piece.triangles;
        if (tri == null) return piece.bounds.IntersectRay(new Ray(eye, dir), out float enter) && enter < max ? enter : float.MaxValue;
        float best = float.MaxValue;
        for (int i = 0; i + 2 < tri.Length; i += 3)
        {
            Vector3 e1 = tri[i + 1] - tri[i], e2 = tri[i + 2] - tri[i], p = Vector3.Cross(dir, e2);
            float det = Vector3.Dot(e1, p);
            if (Mathf.Abs(det) < 1e-10f) continue;
            float inv = 1f / det;
            Vector3 q = eye - tri[i];
            float u = Vector3.Dot(q, p) * inv;
            if (u < 0f || u > 1f) continue;
            Vector3 r = Vector3.Cross(q, e1);
            float v = Vector3.Dot(dir, r) * inv;
            if (v < 0f || u + v > 1f) continue;
            float along = Vector3.Dot(e2, r) * inv;
            if (along > 0f && along < max && along < best) best = along;
        }
        return best;
    }

    // A drawn piece's own triangles in world space: its mesh when it can be read here (Read/Write on; in the editor, the editor's
    // read-only copy, as CafeRoomSteps reads a model with Read/Write off). Null for a statically batched piece (its mesh is the
    // batch's) or one that can't be read: its box stands in for it.
    static Vector3[] Triangles(Renderer renderer)
    {
        if (renderer.isPartOfStaticBatch) return null;
        MeshFilter filter = renderer.GetComponent<MeshFilter>();
        Mesh mesh = filter != null ? filter.sharedMesh : null;
        if (mesh == null) return null;
        var corners = new List<Vector3>();
        var indices = new List<int>();
        if (mesh.isReadable)
        {
            mesh.GetVertices(corners);
            var some = new List<int>();
            for (int sub = 0; sub < mesh.subMeshCount; sub++)
            {
                if (mesh.GetTopology(sub) != MeshTopology.Triangles) continue;
                mesh.GetTriangles(some, sub);
                indices.AddRange(some);
            }
        }
        else
        {
#if UNITY_EDITOR
            using (Mesh.MeshDataArray all = UnityEditor.MeshUtility.AcquireReadOnlyMeshData(mesh))
            {
                if (all.Length == 0) return null;
                Mesh.MeshData one = all[0];
                var v = new Unity.Collections.NativeArray<Vector3>(one.vertexCount, Unity.Collections.Allocator.Temp);
                one.GetVertices(v);
                corners.AddRange(v);
                v.Dispose();
                for (int sub = 0; sub < one.subMeshCount; sub++)
                {
                    SubMeshDescriptor part = one.GetSubMesh(sub);
                    if (part.topology != MeshTopology.Triangles) continue;
                    var idx = new Unity.Collections.NativeArray<int>(part.indexCount, Unity.Collections.Allocator.Temp);
                    one.GetIndices(idx, sub);
                    indices.AddRange(idx);
                    idx.Dispose();
                }
            }
#else
            return null;
#endif
        }
        int count = indices.Count - indices.Count % 3;
        if (corners.Count == 0 || count == 0) return null;
        Matrix4x4 toWorld = renderer.localToWorldMatrix;
        var world = new Vector3[count];
        for (int i = 0; i < count; i++)
        {
            int k = indices[i];
            if (k < 0 || k >= corners.Count) return null;
            world[i] = toWorld.MultiplyPoint3x4(corners[k]);
        }
        return world;
    }

    // What hid the rim from the roof where it stands (each hidden point's first hider, nearest the eye), and, when no spot within
    // reach had open floor, what held it: by name, for the lab's note (8 Nov 2026, Fix A4: "say which pieces stopped the bench").
    static string Account(Scene scene, Vector3 at, float rim, bool open)
    {
        var hid = new Dictionary<string, int>();
        for (int i = 0; i < RimSamples; i++)
        {
            if (Seen(scene, RimPoint(at, rim, i))) continue;
            string who = scene.hider ?? "?";
            hid[who] = hid.TryGetValue(who, out int n) ? n + 1 : 1;
        }
        string note = hid.Count == 0 ? "nothing hides its rim from the roof" : "its rim hidden from the roof by " + Most(hid, $" of {RimSamples}");
        if (!open) note += "; no open floor within reach, held by " + (scene.held.Count > 0 ? Most(scene.held, " spots") : "nothing named");
        return note;
    }

    // "a (3 of 16), b (1 of 16)": the most first, at most four.
    static string Most(Dictionary<string, int> counts, string unit)
    {
        var list = new List<KeyValuePair<string, int>>(counts);
        list.Sort((x, y) => y.Value.CompareTo(x.Value));
        var said = new List<string>();
        for (int i = 0; i < list.Count && i < 4; i++) said.Add($"{list[i].Key} ({list[i].Value}{unit})");
        return string.Join(", ", said);
    }

    static void Held(Scene scene, string what) => scene.held[what] = scene.held.TryGetValue(what, out int n) ? n + 1 : 1;

    // The nearest candidate (rings of SearchStep round the stand point) that is open floor, reached without crossing a piece that
    // stands on the floor, on the walkable floor when the stand point is, and whose rim the roof sees: all of it, else 13 of 16,
    // else 10 of 16 (the rest behind the counter, as anything standing there would be), else the most seen.
    // `open`: some spot within reach had open floor (Fix A4: when none did, the lab's note names what held it).
    static (Vector3 at, int seen, bool open) Search(Vector3 stand, float shift, Scene scene)
    {
        float rim = RimOuter * BreathHigh;   // at 1x (Grow tries the larger scales)
        bool walkableHere = NavMesh.SamplePosition(stand, out NavMeshHit _, .5f, NavMesh.AllAreas);
        int[] tiers = { RimSamples, RimSamples - 3, RimSamples - 6 };
        var firstOfTier = new (Vector3 at, int seen)[tiers.Length];
        var hasTier = new bool[tiers.Length];
        (Vector3 at, int seen) best = (stand, -1);
        int rings = Mathf.RoundToInt(shift / SearchStep);
        for (int k = 0; k <= rings && !hasTier[0]; k++)
        {
            int around = k == 0 ? 1 : SearchDirections;
            for (int d = 0; d < around; d++)
            {
                float angle = d * Mathf.PI * 2f / SearchDirections;
                Vector3 at = stand + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * (k * SearchStep);
                if (!OpenFloor(at, rim, scene) || !ReachedFrom(stand, at, scene)) continue;
                if (walkableHere && !NavMesh.SamplePosition(at, out NavMeshHit _, .3f, NavMesh.AllAreas)) continue;
                int seen = Seen(scene, at + Vector3.up * .02f) ? RimSeen(scene, at, rim) : 0;
                for (int i = 0; i < tiers.Length; i++)
                    if (!hasTier[i] && seen >= tiers[i]) { hasTier[i] = true; firstOfTier[i] = (at, seen); }
                if (seen > best.seen) best = (at, seen);
            }
        }
        for (int i = 0; i < tiers.Length; i++)
            if (hasTier[i]) return (firstOfTier[i].at, firstOfTier[i].seen, true);
        return best.seen >= 0 ? (best.at, best.seen, true) : (stand, 0, false);
    }

    // No piece standing on the floor under the ring (first person's rim, breathing out). 8 Nov 2026 (Fix A4): an overlap against the
    // colliders over its floor, from FloorClear up to StandsBelow, round the rim: two squares, one turned 45 degrees, a piece reaching
    // into both (the octagon between them is within 8 % of the circle); the pieces with no collider by their boxes' footprint.
    // What held it is counted for the lab's note.
    static bool OpenFloor(Vector3 at, float rim, Scene scene)
    {
        float low = scene.floor + FloorClear, high = scene.floor + StandsBelow;
        var middle = new Vector3(at.x, (low + high) * .5f, at.z);
        var half = new Vector3(rim, (high - low) * .5f, rim);
        int n = Physics.OverlapBoxNonAlloc(middle, half, overlapping, Quaternion.identity, ~0, QueryTriggerInteraction.Ignore);
        int standing = 0;
        for (int i = 0; i < n; i++)
            if (standing < holding.Length && OnTheFloor(overlapping[i], scene)) holding[standing++] = overlapping[i];
        if (standing > 0)
        {
            int turned = Physics.OverlapBoxNonAlloc(middle, half, overlapping, Quaternion.Euler(0f, 45f, 0f), ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < turned; i++)
                for (int k = 0; k < standing; k++)
                    if (overlapping[i] == holding[k]) { Held(scene, holding[k].name); return false; }
        }
        foreach (Bare piece in scene.bare)
        {
            if (!piece.onTheFloor) continue;
            Bounds b = piece.bounds;
            float x = Mathf.Clamp(at.x, b.min.x, b.max.x) - at.x, z = Mathf.Clamp(at.z, b.min.z, b.max.z) - at.z;
            if (x * x + z * z < rim * rim) { Held(scene, piece.renderer.name + " (its box)"); return false; }
        }
        return true;
    }

    // The straight walk from the stand point to there crosses no piece standing on the floor (never the far side of a counter).
    // 8 Nov 2026 (Fix A4): level rays against the colliders at knee and hip height; the pieces with no collider by their boxes, a
    // level ray at each one's middle.
    static bool ReachedFrom(Vector3 stand, Vector3 at, Scene scene)
    {
        Vector3 step = at - stand;
        step.y = 0f;
        float length = step.magnitude;
        if (length < 1e-4f) return true;
        Vector3 dir = step / length;
        for (int h = 0; h < 2; h++)
        {
            var from = new Vector3(stand.x, scene.floor + (h == 0 ? .3f : .8f), stand.z);
            int n = Physics.RaycastNonAlloc(from, dir, castHits, length, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
                if (OnTheFloor(castHits[i].collider, scene)) return false;
        }
        foreach (Bare piece in scene.bare)
        {
            if (!piece.onTheFloor) continue;
            Bounds b = piece.bounds;
            if (Inside(b, stand)) continue;   // a box round the stand point itself says nothing about the way out
            var level = new Ray(new Vector3(stand.x, b.center.y, stand.z), dir);
            if (b.IntersectRay(level, out float hit) && hit <= length) return false;
        }
        return true;
    }

    static bool Inside(Bounds b, Vector3 p) => p.x >= b.min.x && p.x <= b.max.x && p.z >= b.min.z && p.z <= b.max.z;

    // How many of RimSamples points of a ring of radius `rim` round `at` (on the floor, 2 cm up) the roof's eye sees.
    static int RimSeen(Scene scene, Vector3 at, float rim)
    {
        int seen = 0;
        for (int i = 0; i < RimSamples; i++)
            if (Seen(scene, RimPoint(at, rim, i))) seen++;
        return seen;
    }

    static Vector3 RimPoint(Vector3 at, float rim, int i)
    {
        float t = i * Mathf.PI * 2f / RimSamples;
        return at + new Vector3(Mathf.Cos(t) * rim, .02f, Mathf.Sin(t) * rim);
    }

    // The roof's eye sees this point past everything drawn (8 Nov 2026, Fix A4): a cast SightRadius thick against the colliders (a
    // counter's stone stands a few centimetres over its collider), counted where an opaque piece is drawn (Hides), then the drawn
    // pieces with no collider by their own triangles. It stops 10 cm short of the point (the floor never hides its own top). Its
    // first hider, nearest the eye, is scene.hider (null: seen).
    static bool Seen(Scene scene, Vector3 point)
    {
        scene.hider = null;
        Vector3 to = point - scene.eye;
        float dist = to.magnitude;
        if (dist < .2f) return true;
        Vector3 dir = to / dist;
        float nearest = dist - .1f;
        int n = Physics.SphereCastNonAlloc(scene.eye, SightRadius, dir, castHits, nearest, ~0, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < n; i++)
        {
            RaycastHit hit = castHits[i];
            if (hit.distance <= 0f || hit.distance >= nearest || !Hides(hit.collider, hit.point, scene)) continue;
            nearest = hit.distance;
            scene.hider = hit.collider.name;
        }
        var ray = new Ray(scene.eye, dir);
        foreach (Bare piece in scene.bare)
        {
            if (!piece.bounds.IntersectRay(ray, out float enter) || enter >= nearest) continue;
            float meets = HitOn(piece, scene.eye, dir, nearest);
            if (meets >= nearest) continue;
            nearest = meets;
            scene.hider = piece.renderer.name + (piece.triangles == null ? " (its box)" : "");
        }
        return scene.hider == null;
    }

    // ------------------------------------------------------------------ what the game calls

    enum State { Off, Pointing, Arriving, Done }

    Place stepPlace = Place.None;
    // 9 Nov 2026 (the director's run 3: the marker back at the tray at 4:25 PM and at the machine at 6:54 PM in the autopilot's Day 1):
    // the job the step is about (DayOneGuideUI.PlaceJob). Its step counts as done when that job is done or gone, however it got
    // done: the lab's autopilot serves a visit without Ace's hands, so "a device in his hands" never came true and the place was
    // never taught. A player always uses the hands; both ways teach the place once, ever (his call 2).
    JobBase stepJob;
    bool stepJobSet;
    Vector3 stand;   // where Ace stands to use the place (the line's floor point)
    Vector3 point;   // where the marker stands: the stand point, or the nearest spot the roof sees (WhereItStands)
    int seenFromTheRoof;
    float roofScale = 1f;   // the place's scale from above, footprint and column alike (Grow)
    float lift;      // the floor's top under the disc, over the point (FloorTopOver)
    State state = State.Off;
    float poppedAt = -10f, arrivedAt = -10f;
    int pops, arrivals, sounds, closeUps, stepsDone;
    bool labHeld, forgetAfterPop, byTheStep;
    readonly JobBase[] heldAtStart = new JobBase[4];
    int heldAtStartCount;
    // The place whose step the line left undone by naming no place (Fix A4): named again before any other place, that step is back.
    Place resumable = Place.None;

    /// <summary>
    /// The step names <paramref name="place"/>, where Ace stands to use it <paramref name="floor"/>. Called every frame the line
    /// draws. True when the marker came out this call. A taught place shows nothing; standing there already, nothing shows and the
    /// place is taught at once (nothing to point at).
    /// </summary>
    public bool Show(Place place, Vector3 floor, JobBase about = null)
    {
        if (labHeld) return false;
        if (place == Place.None || floor == Vector3.zero) { Hide(true); return false; }
        if (place == stepPlace)
        {
            if ((floor - stand).sqrMagnitude > .25f)   // the tray's point slides along the counter with its device
            {
                stand = floor;
                Settle(place, floor);
            }
            if (about != null) { stepJob = about; stepJobSet = true; }
            forgetAfterPop = false;
            return false;
        }
        LeaveStep();
        stepJob = about;
        stepJobSet = about != null;
        // The same untaught place again with only lines that named no place since it was left: its step is back (Fix A4).
        bool back = place == resumable;
        resumable = Place.None;
        stepPlace = place;
        stand = floor;
        Settle(place, floor);
        forgetAfterPop = false;
        feetFade = 0f;   // a new step's marker pops in as it always has; feet inside fade it from there
        Snapshot();
        if (Taught(place)) { state = State.Off; return false; }
        if (AceAt(stand, point, ArriveRadius))
        {
            Note($"{place} named with Ace already there: taught at once");
            Teach(place);
            state = State.Off;
            return false;
        }
        state = State.Pointing;
        poppedAt = UiClock.Now;
        pops++;
        // A coming-out is the marker appearing at a place for a step, once (8 Nov 2026, Fix A4: run 3's tray "2" was its step back
        // after the lab's "Hands full. Set one down.", a line that names no place). It pops in again, as on any return to the screen.
        if (back) cameBack[place] = ReturnsAt(place) + 1;
        else cameOut[place] = CameOutAt(place) + 1;
        PlayerCarry ace = PlayerCarry.Instance;
        Note($"{place} {(back ? "back" : "came out")} (#{(back ? ReturnsAt(place) : CameOutAt(place))}), about {(about != null ? about.name : "no job")}; "
             + $"Ace {(ace != null ? Flat(ace.transform.position - stand).ToString("0.00") : "?")} m from the stand point, "
             + $"{(ace != null ? FromWalkIn(ace.transform.position, stand, point).ToString("0.00") : "?")} m from the walk-in; lab {CafeLab.Active}");
        return true;
    }

    // Where the marker stands for this step's place (WhereItStands), and the floor's top there.
    void Settle(Place place, Vector3 floor)
    {
        var where = Where(place, floor);
        point = where.at;
        seenFromTheRoof = where.seen;
        roofScale = where.scale;
        lift = FloorTopOver(point);
        aceWas = -1f;
    }

    /// <summary>
    /// The marker away. <paramref name="forget"/>: the line has moved on (a step with no place, or another place), so the next place
    /// named is a new step; without it (the guide hidden for a moment by a talk, a close-up, the recap) the step is kept.
    /// </summary>
    public void Hide(bool forget)
    {
        if (labHeld) return;
        if (!forget) return;
        // Mid pop-out (Ace arrived behind the counter and the line moved on in the same breath): the pop finishes, then it forgets.
        if (state == State.Arriving) { forgetAfterPop = true; return; }
        // A step left pointing at an untaught place may come back (the line named no place for a moment: Fix A4). Called every frame
        // such a line draws, so only a step it actually leaves sets it; another place named clears it (Show).
        Place left = state == State.Pointing ? stepPlace : Place.None;
        LeaveStep();
        if (left != Place.None) resumable = Taught(left) ? Place.None : left;
        stepPlace = Place.None;
        state = State.Off;
    }

    // The line moves on from a step: its place is taught if the step's thing was done, wherever Ace stood to do it (8 Nov 2026,
    // Fix A3, the production audit: the header's item 6). A step left undone (a talk, the impatience card, the visit over) isn't.
    void LeaveStep()
    {
        if (stepPlace == Place.None || state != State.Pointing || !StepDone()) return;
        Teach(stepPlace);
        stepsDone++;
    }

    // What Ace held as the step began (an empty cup is not a poured drink: pouring it later counts).
    void Snapshot()
    {
        heldAtStartCount = 0;
        PlayerCarry carry = PlayerCarry.Instance;
        if (carry == null) return;
        for (int i = 0; i < carry.Count && heldAtStartCount < heldAtStart.Length; i++)
        {
            JobBase item = carry.GetItem(i);
            if (item == null || item is DrinkJob cup && cup.IsEmpty) continue;
            heldAtStart[heldAtStartCount++] = item;
        }
    }

    bool HeldAtStart(JobBase item)
    {
        for (int i = 0; i < heldAtStartCount; i++)
            if (heldAtStart[i] == item) return true;
        return false;
    }

    // The step's own thing is done (8 Nov 2026, Fix A3): behind the counter; a device in his hands he didn't hold as the tray's step
    // began (taken off the tray); the device he carried as the bench's step began, on the bench now; a poured drink in his hands
    // he didn't hold as the machine's step began; the find off its shelf (on the bench's corner or in the close-up).
    bool StepDone()
    {
        PlayerCarry carry = PlayerCarry.Instance;
        // The step's own job done or gone (9 Nov 2026): completed, destroyed (handed back and taken away), or, the tray's, on the bench.
        bool jobDone = stepJobSet && (stepJob == null || stepJob.IsComplete);
        switch (stepPlace)
        {
            case Place.Counter:
                PlayerInteractor ace = Ace();
                return ace != null && ace.BehindCounter;
            case Place.Tray:
                return jobDone || (stepJobSet && stepJob != null && StationInteractable.BenchHolds(stepJob)) || carry != null && NewInHand(carry, false);
            case Place.Bench:
                if (jobDone) return true;
                if (carry == null) return false;
                for (int i = 0; i < heldAtStartCount; i++)
                {
                    JobBase item = heldAtStart[i];
                    if (item != null && !(item is DrinkJob) && !carry.Contains(item) && StationInteractable.BenchHolds(item)) return true;
                }
                return false;
            case Place.Machine:
                return jobDone || carry != null && NewInHand(carry, true);
            case Place.ThriftShelf:
                ThriftShelf shelf = ThriftShelf.Instance;
                return shelf != null && shelf.Begun;
            default:
                return false;
        }
    }

    bool NewInHand(PlayerCarry carry, bool pouredDrink)
    {
        for (int i = 0; i < carry.Count; i++)
        {
            JobBase item = carry.GetItem(i);
            if (item == null || HeldAtStart(item)) continue;
            DrinkJob cup = item as DrinkJob;
            if (pouredDrink ? cup != null && !cup.IsEmpty : cup == null) return true;
        }
        return false;
    }

    /// <summary>
    /// The marker is pointing at <paramref name="place"/> for this step, or would be if the line named it now (not taught, Ace not
    /// already there), or has pointed there this step and Ace has arrived: DayOneGuideUI chooses the step's words by it (while the
    /// marker shows the way, the line is a picture and at most four words, never the button). False once the line has moved on.
    /// </summary>
    public static bool PointsAt(Place place, Vector3 floor)
    {
        if (place == Place.None || floor == Vector3.zero) return false;
        FloorMarker marker = Instance;
        if (marker != null && marker.stepPlace == place) return marker.state != State.Off;
        if (Taught(place)) return false;
        return !AceAt(floor, WhereItStands(place, floor), ArriveRadius);
    }

    /// <summary>
    /// 9 Nov 2026 (the director's run 3: at the tray from the roof "the camera's orange tag sits inside the ring"; "nothing of the
    /// HUD on the ring"): the marker is drawn now for a step about <paramref name="job"/> (its tray, its bench), so the job's own
    /// colour tag stands aside (JobMarker.Quiet): the ring is the pointer, and the tag comes back as the ring goes.
    /// </summary>
    public static bool PointsAtJob(JobBase job)
    {
        FloorMarker marker = Instance;
        return job != null && marker != null && marker.drawn && marker.stepJobSet && marker.stepJob == job;
    }

    // ------------------------------------------------------------------ what checks read

    /// <summary>The marker is drawn now (pointing, or popping out, and nothing hides it).</summary>
    public bool Showing => drawn;
    /// <summary>The place the marker is at for this step (None between steps).</summary>
    public Place StepPlace => stepPlace;
    /// <summary>Where Ace stands to use the place (the line's floor point), and where the marker's middle stands on the floor (Fix A3:
    /// the nearest spot the roof sees), and how far apart they are (metres, flat).</summary>
    public Vector3 Stand => stepPlace != Place.None ? stand : Vector3.zero;
    public Vector3 Point => stepPlace != Place.None ? point : Vector3.zero;
    public float Shift => stepPlace != Place.None ? Flat(point - stand) : 0f;
    /// <summary>How many of RimSamples points of its rim the roof's home pose sees where it stands, at its roof scale (the rest is
    /// behind the counter).</summary>
    public int SeenFromAbove => stepPlace != Place.None ? seenFromTheRoof : 0;
    /// <summary>Its scale from above for this step's place, footprint and column alike (RoofScaleMax's rules; 1 in first person).</summary>
    public float RoofScale => stepPlace != Place.None ? roofScale : 1f;
    /// <summary>Ace has arrived on it this step (it has popped out, or is popping).</summary>
    public bool Arrived => stepPlace != Place.None && (state == State.Arriving || state == State.Done);
    /// <summary>How many times it has come out, how many times Ace has arrived on one, how many times the arrival sounded, and how
    /// many times a place was taught by its step being done from wherever Ace stood (Fix A3).</summary>
    public int Pops => pops;
    public int Arrivals => arrivals;
    public int Sounds => sounds;
    public int StepsDone => stepsDone;
    /// <summary>The last pop-out was the step done, not Ace's feet on it (no sound).</summary>
    public bool PoppedByTheStep => byTheStep;
    /// <summary>How many close-ups opened while the marker was listening (ItemInspector.CloseUpOpened).</summary>
    public int CloseUpsHeard => closeUps;
    /// <summary>The arrival's pop-out sounded this frame (DayOneGuideUI: one sound for one change; its tick stands aside).</summary>
    public bool SoundedThisFrame => soundFrame == Time.frameCount;
    /// <summary>The footprint's scale as drawn (the breath, the pops, from above the place's RoofScale).</summary>
    public float DrawnScale => drawnScale;
    /// <summary>The column's height as drawn (metres: Height, times the place's RoofScale from above, the breath and the pops).</summary>
    public float DrawnHeight => drawnHeight;
    /// <summary>Its drawn share of the screen as last measured (the box round its rim and its mouth), and the fade it makes: 1 at
    /// ShareFull or less, 0 at ShareGone (Fix A3: never a wall across his view).</summary>
    public float ScreenShare => screenShare;
    public float ShareFade => shareFade;
    /// <summary>How many people's feet (the café's, and Ace's unless he is walking into it) stand inside its rim, and the fade they
    /// make (0 none, 1 gone) (Fix A3: never round a person).</summary>
    public int FeetInside => feetInside;
    public float FeetFade => feetFade;
    /// <summary>The alpha it is drawn with this frame (the pops, the share of the screen, the feet), 0 when it isn't drawn.</summary>
    public float Opacity => drawn ? opacity : 0f;
    /// <summary>8 Nov 2026 (Fix A2): how far over its floor point the marker stands (metres), the floor's top under its disc.</summary>
    public float Lift => lift;
    /// <summary>Where the marker stands as drawn: its middle raised onto the floor's top (the disc lies AboveFloor over it).</summary>
    public Vector3 DrawnBase => point + Vector3.up * lift;
    /// <summary>The depth test the column and the disc draw with (their materials' _ZTest: 4, LEqual, in both views since Fix A3),
    /// the column's strength (_Strength), and the disc's intensity and glow power (_Intensity, _GlowPower); -1 without its shader.</summary>
    public float ZTestNow => columnMaterial != null && columnMaterial.HasProperty(ZTestId) ? columnMaterial.GetFloat(ZTestId) : -1f;
    public float DiscZTestNow => discMaterial != null && discMaterial.HasProperty(ZTestId) ? discMaterial.GetFloat(ZTestId) : -1f;
    public float StrengthNow => columnMaterial != null && columnMaterial.HasProperty(StrengthId) ? columnMaterial.GetFloat(StrengthId) : -1f;
    public float IntensityNow => discMaterial != null && discMaterial.HasProperty(IntensityId) ? discMaterial.GetFloat(IntensityId) : -1f;
    public float GlowNow => discMaterial != null && discMaterial.HasProperty(GlowId) ? discMaterial.GetFloat(GlowId) : -1f;

    /// <summary>
    /// The column's foot on the screen (pixels from the bottom left) and its projected half width (across the screen) and half
    /// height (up it), at its drawn scale: the ellipse the pixel checks look inside (the rim lies at 0.88 of it). False when the
    /// marker isn't drawn or its middle is behind the camera.
    /// </summary>
    public bool TryGetScreenEllipse(out Vector2 centre, out float halfWidth, out float halfHeight)
    {
        centre = default;
        halfWidth = halfHeight = 0f;
        Camera cam = Camera.main;
        if (!drawn || cam == null) return false;
        Vector3 c = point + Vector3.up * (lift + AboveFloor);
        Vector3 across = cam.transform.right;
        across.y = 0f;
        if (across.sqrMagnitude < 1e-6f) across = Vector3.right;
        across.Normalize();
        Vector3 along = Vector3.Cross(across, Vector3.up);
        float r = Radius * drawnScale;
        Vector3 s = cam.WorldToScreenPoint(c);
        Vector3 left = cam.WorldToScreenPoint(c - across * r), right = cam.WorldToScreenPoint(c + across * r);
        Vector3 near = cam.WorldToScreenPoint(c - along * r), far = cam.WorldToScreenPoint(c + along * r);
        if (s.z <= cam.nearClipPlane || left.z <= cam.nearClipPlane || right.z <= cam.nearClipPlane || near.z <= cam.nearClipPlane || far.z <= cam.nearClipPlane) return false;
        centre = new Vector2(s.x, s.y);
        halfWidth = Mathf.Max(1f, ((Vector2)right - (Vector2)left).magnitude * .5f);
        halfHeight = Mathf.Max(1f, Mathf.Abs(far.y - near.y) * .5f);
        return true;
    }

    public Vector2 ScreenCentre => TryGetScreenEllipse(out Vector2 c, out _, out _) ? c : default;
    public float ScreenHalfWidth => TryGetScreenEllipse(out _, out float w, out _) ? w : 0f;
    public float ScreenHalfHeight => TryGetScreenEllipse(out _, out _, out float h) ? h : 0f;

    /// <summary>
    /// The lab's hand: the marker at <paramref name="place"/>, held there whatever the Now line says (taught or not; Ace is moved
    /// off it first by the lab) until LabRelease. Arriving on it teaches the place in the lab session's own memory, as in play.
    /// It never counts as the game bringing the marker out (CameOutAt), nor as a step the game's line could come back to (ReturnsAt).
    /// </summary>
    public void LabShow(Place place, Vector3 floor)
    {
        stepPlace = place;
        stand = floor;
        Settle(place, floor);
        feetFade = 0f;
        Snapshot();
        state = State.Pointing;
        poppedAt = UiClock.Now;
        pops++;
        labHeld = true;
        resumable = Place.None;
    }

    public void LabRelease()
    {
        labHeld = false;
        Hide(true);
        resumable = Place.None;
    }

    // ------------------------------------------------------------------ making it

    Transform disc, column;
    MeshRenderer discRenderer, columnRenderer;
    Material discMaterial, columnMaterial;
    MaterialPropertyBlock block;
    Texture2D paintedRing;
    PlayerInteractor player;
    CafeViewMode view;
    bool drawn;
    float drawnScale = 1f, drawnHeight = Height, screenShare, shareFade = 1f, feetFade, opacity;
    int feetInside;
    float aceWas = -1f;   // Ace's flat distance from its middle last frame (-1: not watched), so walking into it is told from standing on it
    int soundFrame = -1;
    int viewSet = -1;   // the view the materials are set for (SetView): 0 first person, 1 from above, -1 not yet
    static readonly int AlphaId = Shader.PropertyToID("_Alpha");
    static readonly int ZTestId = Shader.PropertyToID("_ZTest"), StrengthId = Shader.PropertyToID("_Strength");
    static readonly int IntensityId = Shader.PropertyToID("_Intensity"), GlowId = Shader.PropertyToID("_GlowPower");

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        // The shader by its file in Resources first, then by name (A2: both said in the console, so a lab's log tells which look the
        // photos show); it must compile here; anything but its own shader and the ring file is a warning a lab fails on.
        Shader byPath = Resources.Load<Shader>(ShaderResource);
        Shader byName = Shader.Find(ShaderName);
        Shader shader = byPath != null ? byPath : byName;
        bool own = shader != null && shader.isSupported;
        string found = byPath != null ? $"at Resources/{ShaderResource}{(byName != null ? " and by its name" : " (not by its name)")}"
                     : byName != null ? $"by its name (Resources/{ShaderResource} did not load)"
                     : $"neither at Resources/{ShaderResource} nor by its name";
        string shaderSaid = own ? $"its own, found {found}, supported"
                          : shader != null ? $"\"{ShaderName}\" found {found} but NOT supported here (it did not compile): the fallback, Sprites/Default"
                          : $"\"{ShaderName}\" found {found}: the fallback, Sprites/Default";
        if (!own) shader = Shader.Find("Sprites/Default");   // a flat, visible fallback: never the real look
        Texture2D ring = Resources.Load<Texture2D>(RingTexture);
        bool ownRing = ring != null;
        if (ring == null) ring = paintedRing = PaintRing();   // the file missing: the same ring, painted here
        string said = $"[Floor marker] shader: {shaderSaid}; ring: " +
                      (ownRing ? $"the file Resources/{RingTexture} ({ring.width} x {ring.height}, {ring.format}, {ring.mipmapCount} mip level(s))"
                               : "painted here (the file did not load)");
        if (own && ownRing) Debug.Log(said);
        else Debug.LogWarning(said);
        ShaderReport = (own ? "own" : "fallback") + "/" + (ownRing ? "file" : "painted");
        discMaterial = new Material(shader) { name = "Floor marker - disc (while playing)", hideFlags = HideFlags.DontSave };
        discMaterial.mainTexture = ring;
        discMaterial.color = Color.white;
        if (own) discMaterial.SetFloat("_Column", 0f);
        columnMaterial = new Material(shader) { name = "Floor marker - column (while playing)", hideFlags = HideFlags.DontSave };
        if (own)
        {
            columnMaterial.SetFloat("_Column", 1f);
            columnMaterial.SetColor("_ColorBase", Gold);
            columnMaterial.SetColor("_ColorTop", Cream);
        }
        else columnMaterial.color = new Color(Gold.r, Gold.g, Gold.b, .25f);
        disc = Part("Disc", DiscMesh(), discMaterial, out discRenderer);
        column = Part("Column", ColumnMesh(), columnMaterial, out columnRenderer);
        block = new MaterialPropertyBlock();
        SetDrawn(false);
    }

    Transform Part(string name, Mesh mesh, Material material, out MeshRenderer renderer)
    {
        var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
        go.transform.SetParent(transform, false);
        go.GetComponent<MeshFilter>().sharedMesh = mesh;
        renderer = go.GetComponent<MeshRenderer>();
        renderer.sharedMaterial = material;
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        renderer.lightProbeUsage = LightProbeUsage.Off;
        renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
        renderer.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
        return go.transform;
    }

    // The disc: a quad lying flat, DiscRadius each way (Fix A3: wider than the column, for the ring's halo; A2's was Radius), AboveFloor
    // over the root (the floor's top under the point: FloorTopOver), uv across it.
    static Mesh DiscMesh()
    {
        var mesh = new Mesh { name = "Floor marker - disc", hideFlags = HideFlags.DontSave };
        float r = DiscRadius;
        mesh.vertices = new[]
        {
            new Vector3(-r, AboveFloor, -r), new Vector3(-r, AboveFloor, r), new Vector3(r, AboveFloor, r), new Vector3(r, AboveFloor, -r),
        };
        mesh.normals = new[] { Vector3.up, Vector3.up, Vector3.up, Vector3.up };
        mesh.uv = new[] { new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(1f, 0f) };
        mesh.triangles = new[] { 0, 1, 2, 0, 2, 3 };
        mesh.RecalculateBounds();
        return mesh;
    }

    // The column: an open cylinder (no caps), its normals outward, uv.y the height (0 the floor, 1 the top).
    static Mesh ColumnMesh()
    {
        var mesh = new Mesh { name = "Floor marker - column", hideFlags = HideFlags.DontSave };
        int n = Sides;
        var vertices = new Vector3[(n + 1) * 2];
        var normals = new Vector3[(n + 1) * 2];
        var uv = new Vector2[(n + 1) * 2];
        for (int i = 0; i <= n; i++)
        {
            float t = i * Mathf.PI * 2f / n;
            var outward = new Vector3(Mathf.Cos(t), 0f, Mathf.Sin(t));
            vertices[i * 2] = outward * Radius + Vector3.up * AboveFloor;
            vertices[i * 2 + 1] = outward * Radius + Vector3.up * (AboveFloor + Height);
            normals[i * 2] = normals[i * 2 + 1] = outward;
            uv[i * 2] = new Vector2(i / (float)n, 0f);
            uv[i * 2 + 1] = new Vector2(i / (float)n, 1f);
        }
        var triangles = new int[n * 6];
        for (int i = 0; i < n; i++)
        {
            int a = i * 2, b = a + 1, c = a + 2, d = a + 3;
            triangles[i * 6] = a; triangles[i * 6 + 1] = b; triangles[i * 6 + 2] = c;
            triangles[i * 6 + 3] = b; triangles[i * 6 + 4] = d; triangles[i * 6 + 5] = c;
        }
        mesh.vertices = vertices;
        mesh.normals = normals;
        mesh.uv = uv;
        mesh.triangles = triangles;
        mesh.RecalculateBounds();
        return mesh;
    }

    // The ring, painted (the file's own rules: Tools/UI/draw_floor_marker.py), for a session where the file is missing.
    static Texture2D PaintRing()
    {
        const int size = 128;
        const float rimMiddle = RimMiddle, rimHalf = .036f, rimFeather = .03f, halo = .40f;
        const float glow = .45f, glowFrom = .25f, glowFloor = .35f;
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, true)
        {
            name = "Floor marker - ring (painted)", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, anisoLevel = 8,
            hideFlags = HideFlags.DontSave,
        };
        var pixels = new Color32[size * size];
        Color32 hue = RingHue;
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float cx = (x + .5f) / size * 2f - 1f, cy = (y + .5f) / size * 2f - 1f;
                float r = Mathf.Sqrt(cx * cx + cy * cy);
                float rim = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(rimHalf, rimHalf + rimFeather, Mathf.Abs(r - rimMiddle)));
                float outer = rimMiddle + rimHalf, inner = rimMiddle - rimHalf;
                float haze = r >= rimMiddle ? halo * (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(outer, 1f, r))) : 0f;
                float warm = r <= rimMiddle ? glow * (glowFloor + (1f - glowFloor) * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(glowFrom, inner, r))) : 0f;
                float a = r > 1f ? 0f : Mathf.Clamp01(Mathf.Max(rim, Mathf.Max(haze, warm)));
                pixels[y * size + x] = new Color32(hue.r, hue.g, hue.b, (byte)Mathf.RoundToInt(a * 255f));
            }
        texture.SetPixels32(pixels);
        texture.Apply(true, true);
        return texture;
    }

    // ------------------------------------------------------------------ on the floor's top (8 Nov 2026, Fix A2)

    // The top of the flat things lying on the floor under the disc (metres over the floor point; 0 on the bare floor): the highest
    // renderer whose box reaches under the disc and is a flat thing on the floor, no taller than MaxLift with its top no higher than
    // MaxLift over the point: the staff zone's inset (top at 0.0165), a mat on it (0.029), a rug. Renderers, not colliders: the
    // inset and the mats have none. Never the marker's own. Worked out as the marker comes out and when its point moves. Under the
    // whole disc (Fix A3: DiscRadius, so a mat's edge never cuts the halo).
    float FloorTopOver(Vector3 floor)
    {
        float reach = DiscRadius * BreathHigh;
        var under = new Bounds(floor + Vector3.up * (MaxLift * .5f), new Vector3(reach * 2f, MaxLift + .01f, reach * 2f));
        float top = floor.y;
        foreach (MeshRenderer r in FindObjectsByType<MeshRenderer>(FindObjectsInactive.Exclude))
        {
            if (r == null || !r.enabled || r.forceRenderingOff || r == discRenderer || r == columnRenderer) continue;
            Bounds b = r.bounds;
            if (b.max.y <= top || b.max.y > floor.y + MaxLift || b.size.y > MaxLift || !b.Intersects(under)) continue;
            top = b.max.y;
        }
        return top - floor.y;
    }

    // The view's look. Since Fix A3 both views depth test (ZTest LEqual: a person in front of it hides it, from the roof too); the
    // column's strength and the disc's intensity and glow are the view's. On the materials: a property block can't carry a render
    // state. Only when the view changes.
    void SetView(bool overhead)
    {
        int want = overhead ? 1 : 0;
        if (want == viewSet) return;
        viewSet = want;
        float zTest = (float)CompareFunction.LessEqual;
        if (discMaterial != null && discMaterial.HasProperty(ZTestId)) discMaterial.SetFloat(ZTestId, zTest);
        if (columnMaterial != null && columnMaterial.HasProperty(ZTestId)) columnMaterial.SetFloat(ZTestId, zTest);
        if (columnMaterial != null && columnMaterial.HasProperty(StrengthId)) columnMaterial.SetFloat(StrengthId, overhead ? OverheadStrength : FirstPersonStrength);
        if (discMaterial != null && discMaterial.HasProperty(IntensityId)) discMaterial.SetFloat(IntensityId, overhead ? OverheadIntensity : FirstPersonIntensity);
        if (discMaterial != null && discMaterial.HasProperty(GlowId)) discMaterial.SetFloat(GlowId, overhead ? OverheadGlow : FirstPersonGlow);
    }

    // B's hand-off (Round 3): ItemInspector.CloseUpOpened(JobBase device, bool byItself), raised the frame a close-up opens on a
    // device (by itself as it lands on the mat, or by a press), before any LateUpdate: the marker at the bench (or at the thrift
    // shelf, whose find opens the bench's close-up) has done its job then, whether or not Ace's feet reached it. Subscribed while
    // enabled (static events outlive a scene).
    void OnEnable() => ItemInspector.CloseUpOpened += CloseUpOpened;

    void OnDisable()
    {
        ItemInspector.CloseUpOpened -= CloseUpOpened;
        SetDrawn(false);
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
        if (discMaterial != null) Destroy(discMaterial);
        if (columnMaterial != null) Destroy(columnMaterial);
        if (paintedRing != null) Destroy(paintedRing);
    }

    // The bench's close-up opening on a device is its arrival; on the find, the thrift shelf's too (Fix A3: its step is done, the
    // find is off its shelf, wherever Ace stood).
    void CloseUpOpened(JobBase device, bool byItself)
    {
        closeUps++;
        if (state != State.Pointing) return;
        ThriftShelf shelf = ThriftShelf.Instance;
        if (stepPlace == Place.Bench || stepPlace == Place.ThriftShelf && shelf != null && device != null && shelf.Find == device) Arrive(true, false);
    }

    // Everything the old mark hid for hides this (UiPins.Hidden's list, the night), and every close-up (the bench has its outline,
    // the machine its own light).
    bool Hidden()
    {
        if (LabHidden) return true;
        if (TitleScreen.Up || UiPins.DayIntroPlaying || RecapUI.Showing || ConversationController.AnyOpen) return true;
        if (NightWalk.Instance != null && NightWalk.Instance.Active) return true;
        if (ItemInspector.Working) return true;
        PlayerInteractor ace = Ace();
        return ace != null && ace.InCloseUp;
    }

    PlayerInteractor Ace()
    {
        if (player == null)
        {
            PlayerCarry carry = PlayerCarry.Instance;
            if (carry != null)
            {
                player = carry.GetComponent<PlayerInteractor>();
                view = carry.GetComponent<CafeViewMode>();
            }
        }
        return player;
    }

    static float Flat(Vector3 v)
    {
        v.y = 0f;
        return v.magnitude;
    }

    // How far a point is from the walk-in, the line from where Ace stands to use the place to the marker's middle (flat): within
    // ArriveRadius of it he is there (Fix A3: the marker may stand back from the stand point, where the roof sees the floor; the
    // stand point still counts, and so does every step between).
    static float FromWalkIn(Vector3 at, Vector3 from, Vector3 to)
    {
        Vector2 p = new Vector2(at.x, at.z), a = new Vector2(from.x, from.z), b = new Vector2(to.x, to.z);
        Vector2 ab = b - a;
        float t = ab.sqrMagnitude > 1e-6f ? Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude) : 0f;
        return (p - (a + ab * t)).magnitude;
    }

    static bool AceAt(Vector3 from, Vector3 to, float metres)
    {
        PlayerCarry carry = PlayerCarry.Instance;
        return carry != null && FromWalkIn(carry.transform.position, from, to) < metres;
    }

    // Ace has arrived, or the step's thing is done (byTheStep: no sound, Fix A3): the place is taught, the marker pops out (silently,
    // and at once, when it isn't drawn: arriving behind a close-up isn't flashed afterwards).
    void Arrive(bool hiddenNow, bool step)
    {
        state = State.Arriving;
        arrivedAt = hiddenNow ? UiClock.Now - ArriveSeconds : UiClock.Now;
        byTheStep = step;
        if (step) stepsDone++;
        else arrivals++;
        Teach(stepPlace);
        if (hiddenNow || step) return;
        soundFrame = Time.frameCount;
        sounds++;
        Sfx.Play2D(PopCue, PopVolume);
    }

    void LateUpdate()
    {
        if (stepPlace == Place.None || state == State.Off || state == State.Done) { aceWas = -1f; SetDrawn(false); return; }
        PlayerInteractor ace = Ace();
        bool hiddenNow = Hidden();
        float now = UiClock.Now;
        bool walkingIn = WatchAce(out float aceFrom);
        if (state == State.Pointing)
        {
            // Is Ace there? Watched whether or not it's drawn. In the drinks close-up he is at the machine, whatever his feet say.
            bool atTheStation = ace != null && ace.InCloseUp && stepPlace == Place.Machine && ace.IsAtBeverageStation;
            if (AceAt(stand, point, ArriveRadius) || atTheStation) Arrive(hiddenNow, false);
            else if (!labHeld && StepDone()) Arrive(hiddenNow || !drawn, true);   // done from a step away (Fix A3, item 6)
        }
        float leaving = 0f;
        if (state == State.Arriving)
        {
            leaving = Mathf.Clamp01((now - arrivedAt) / ArriveSeconds);
            if (leaving >= 1f)
            {
                state = State.Done;
                if (forgetAfterPop) { forgetAfterPop = false; stepPlace = Place.None; state = State.Off; }
                SetDrawn(false);
                return;
            }
        }
        if (hiddenNow) { SetDrawn(false); return; }

        // The breath, the pop in, the pop out, the overhead's size.
        float breath = Mathf.Lerp(BreathLow, BreathHigh, .5f + .5f * Mathf.Sin(now * Mathf.PI * 2f / BreathSeconds));
        float popIn = Mathf.Clamp01((now - poppedAt) / PopSeconds);
        float landing = Mathf.Lerp(PopFrom, 1f, 1f - (1f - popIn) * (1f - popIn));
        float popOut = state == State.Arriving ? (1f - leaving * leaving) * (1f + .2f * Mathf.Sin(leaving * Mathf.PI)) : 1f;
        bool overhead = view != null && view.OverheadShown;
        SetView(overhead);
        // 15 Nov 2026 (the cart, in first person): Ace's yard is three metres across, so the marker is never more than a few
        // steps from his eyes; its own size two metres off is a sixth of the screen, and the never-a-wall rule below drew none
        // of it (the first-person lab: "showing False" from the handles). There it stands at CartFirstPerson of its size.
        float own = overhead ? roofScale : Spine.OnCart ? CartFirstPerson : 1f;
        float scale = own * breath * landing * popOut;   // the place's own from above (Grow), the drum's shape kept
        float tall = own * breath * landing * popOut;
        Camera cam = Camera.main;

        // Never a wall across his view (Fix A3, item 5): its drawn share of the screen, full at ShareFull, gone at ShareGone.
        screenShare = cam != null ? ShareOfScreen(cam, point + Vector3.up * lift, Radius * scale, Height * tall) : 0f;
        shareFade = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(ShareFull, ShareGone, screenShare));
        // Never round a person (Fix A3, item 1): anyone's feet inside its rim fade it out, and back as they leave. Ace's count only
        // while it points and he isn't walking into it: his arrival is the pop, never a fade.
        float rim = RimOuter * scale;
        feetInside = PeopleInside(rim) + (state == State.Pointing && aceFrom >= 0f && aceFrom < rim && !walkingIn ? 1 : 0);
        feetFade = Mathf.MoveTowards(feetFade, feetInside > 0 ? 1f : 0f, Time.unscaledDeltaTime / FeetFadeSeconds);
        float alpha = Mathf.Min(popIn, state == State.Arriving ? 1f - leaving : 1f) * shareFade * (1f - feetFade);
        opacity = alpha;
        if (alpha <= 0f) { SetDrawn(false); return; }

        transform.position = point + Vector3.up * lift;   // on the floor's top under it (8 Nov 2026, Fix A2)
        transform.localScale = new Vector3(scale, tall, scale);
        drawnScale = scale;
        drawnHeight = Height * tall;
        block.SetFloat(AlphaId, alpha);
        discRenderer.SetPropertyBlock(block);
        columnRenderer.SetPropertyBlock(block);
        SetDrawn(true);
    }

    // The box round its rim and its mouth on the screen, as a share of the screen (0 to 1): 1 when the camera stands in it or part
    // of it is behind the eye (it is all round him), 0 when it is off the screen.
    static float ShareOfScreen(Camera cam, Vector3 foot, float radius, float height)
    {
        Vector3 eye = cam.transform.position;
        if (Flat(eye - foot) < radius + .3f) return 1f;
        float minX = float.MaxValue, minY = float.MaxValue, maxX = float.MinValue, maxY = float.MinValue;
        for (int i = 0; i < 12; i++)
        {
            float t = i * Mathf.PI * 2f / 12f;
            Vector3 round = new Vector3(Mathf.Cos(t), 0f, Mathf.Sin(t)) * radius;
            for (int k = 0; k < 2; k++)
            {
                Vector3 s = cam.WorldToScreenPoint(foot + round + Vector3.up * (k == 0 ? 0f : height));
                if (s.z <= cam.nearClipPlane) return 1f;
                minX = Mathf.Min(minX, s.x); maxX = Mathf.Max(maxX, s.x);
                minY = Mathf.Min(minY, s.y); maxY = Mathf.Max(maxY, s.y);
            }
        }
        float w = cam.pixelWidth, h = cam.pixelHeight;
        if (w < 1f || h < 1f) return 0f;
        float across = Mathf.Clamp(maxX, 0f, w) - Mathf.Clamp(minX, 0f, w), up = Mathf.Clamp(maxY, 0f, h) - Mathf.Clamp(minY, 0f, h);
        return Mathf.Clamp01(across * up / (w * h));
    }

    // The café's people whose feet are inside its rim (NpcLocomotion: every walker's root is its feet): a guest standing on it is
    // never ringed.
    int PeopleInside(float rim)
    {
        int n = 0;
        foreach (NpcLocomotion someone in NpcLocomotion.All)
            if (someone != null && someone.isActiveAndEnabled && Flat(someone.transform.position - point) < rim) n++;
        return n;
    }

    // Ace's flat distance from its middle (-1 with no Ace), and whether he is walking into it (closing on its middle faster than
    // WalkingIn): watched every frame it points or pops, drawn or not, so a stop on it is told from a walk through it.
    bool WatchAce(out float from)
    {
        from = -1f;
        PlayerCarry carry = PlayerCarry.Instance;
        if (carry == null) { aceWas = -1f; return false; }
        from = Flat(carry.transform.position - point);
        float dt = Time.deltaTime;
        bool walkingIn = aceWas >= 0f && dt > 0f && (aceWas - from) / dt > WalkingIn;
        if (dt > 0f) aceWas = from;
        return walkingIn;
    }

    void SetDrawn(bool on)
    {
        drawn = on;
        bool discOn = on && !LabHideDisc;   // the lab's frame with the ring alone undrawn (the marker still counts as showing)
        if (disc != null && disc.gameObject.activeSelf != discOn) disc.gameObject.SetActive(discOn);
        if (column != null && column.gameObject.activeSelf != on) column.gameObject.SetActive(on);
    }
}
