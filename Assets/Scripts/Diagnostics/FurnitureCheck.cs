using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UI;

// ---------------------------------------------------------------------------
// PLACE, MOVE AND SELL: A PLAY CHECK (24 Oct 2026; Docs/Studio/sessions/2026-10-23/designs/furniture-spec.md §5.2, with his
// answers of 24 Oct: f1 arrange only while closed, f2 the 25 cm grid and quarter turns, f3 half back on a sale, moving free)
//
// Fixit Fidget > Furniture > Lab - Place, move and sell (FurnitureLabMenus): a lab save of today's café at Day 2's closing
// with $1,000 (written the old way, before the layout existed: the café's 17 own pieces, 28 seats). [Furniture]:
//   1. The phone's Shop has the Café tile on its bar (7 Nov 2026: YOUR CAFÉ's card and button left the Shop, the tile being on every
//      page's bar); the tile (its own onClick, as a player presses it) opens Arrange: the camera at Arrange's view, the strip up,
//      nobody left in the café.
//   2. The bistro at (2.75, 1.75), by the front window (the spec's (3.55, 0.80) isn't on the 25 cm grid and is too close to
//      the front plants since the café's own pieces count: the rules' twin found this spot): green; placed, the till
//      1,000 -> 920, seats 28 -> 30, WaitingArea's registered spots and free seats up by 2, the save on disk lists it.
//   3. The square table at (1.0, 9.5), in the aisle: red, the plate "Keep the way from the door clear"; ✕ does nothing.
//   4. The new bistro picked up and put down at (-2.75, 2.0) (the spec's (-3.70, 1.05) is in the reading corner: green
//      there only in a café without it): green, no money moves, seats unchanged. Turned: the ghost's verdict equals a
//      direct FurnitureRules.Check (red there: no room to sit). ○ puts it back where it was.
//   5. Hold □ on it (a virtual pad): nothing at 0.4 s; then sold, the till +$40, seats 28.
//   6. One of the café's own sold, the north bistro: +$40, seats 26, its two seats out of the registry.
//      Then a bistro bought again by the front window, for step 9.
//   7. ○ with nothing in hand leaves: back on the phone's Shop, where Arrange was opened from; NpcLifeProps and the cut-away
//      walls' candidates counted.
//  10. (Run here, at the closing, before the night: the café is empty.) The crammed café, today's 17 pieces and six
//      bistros where the rules' twin put them one after another nearest the counter (furniture-spec.md §3.2 had five; with
//      the lamp fixed there's room for a sixth), loaded through CafeLayout.Apply: 40 seats, both guards pass, and the worst
//      of the next 30 frames is under 50 ms (the carving's cost; his Mac's number is what counts, reported every run). The
//      layout before it is loaded back.
//   8. Close up, the night skipped (RecapUI.ContinueAfterNight), Day 3 opens: from the SpawnPoint, a complete
//      NavMesh.CalculatePath to every stand point, waiting spot and queue place, the carving in place on every piece that's
//      on and off on every piece that isn't.
//   9. The day with the lab's autopilot; patrons sent in to fill the room (CafeLabDirector.SendPatronsNow): somebody sits
//      at one of the bought bistro's seats.
// The playtest save is never written (the lab's own save is the only file the game writes). Photos: the strip, the green
// ghost, the red ghost and its plate, the placed table, the hold ring, the crammed café, a placed seat in use; the words
// in each measured (PlayLab.Photo). Report and photos: Logs/Furniture/place-move-sell-<time>/.
// 26 Oct 2026 (Icons 2): with the icon sheet in place, every card on the strip wears its kind's picture on the taller card (and
// until 7 Nov 2026 the YOUR CAFÉ card showed the seven kinds in a row; since, the Café tile wears the café's own picture).
//
// His playtest (1 Nov 2026). Both walls he hit here were states this lab never entered:
//  11. (after 9) N107, "So now it's stuck ... I can't even get out of first-person view" (Nights 2 and 3): Day 3 is played in
//      first person (V), as he plays, and ends the game's own way (its clock run out, the café emptied, DayClock.EndDay: the
//      world held still, time scale 0, still in first person); Arrange from the Shop's Café tile must end at its view from above
//      (step 1's check) with nothing still blending, and ○ must bring first person back at Ace's eyes, settled, the brain's
//      own setting back (ArrangeMode lends it real time). Photos 11 and 12.
//      2 Nov 2026: after V the lab waits for the camera itself at his eyes, the blend over, and plays a second of the day before
//      the clock runs out (the 1 Nov run measured 0.3 s into the 0.75 s blend and closed the day in it: see FromFirstPerson).
//  N108, "It says $641, your cafe, and then it has 12 seats right over it": no two of the screen's pieces overlap (the Now card,
//      the money with its receipt, the seats with their "+2", the strip, the controls, the plate; ArrangeUI.ScreenPieces) and
//      "N seats" fits its band, at step 1, through step 2's purchase (every frame for 1.5 s, the receipt and the "+2" seen),
//      at 2b (the plate asked for over the money and over the Now card: it keeps out of both; photos 04c and 04d) and at 11.
//
// AtClosing (below) is the half-finished café's evening for DayShapeCheck (§5.5): Fixit Fidget > Days > Lab - Day N at the
// counter (half-finished café) runs the day on the café a new game opens (his answer r1: 10 seats), and at Day 1's
// closing the Café tile's badge (on the home and on the Shop's bar), Arrange from the tile, and the bistro placed where the
// ghost first waits.
// 26 Oct 2026 (Days and first table): Day 1's first table is free (FurnitureRules.PriceToday; on his Mac a $70 Day 1 couldn't
// buy the $80 bistro). AtClosing now proves the money moved right both ways: the card and the plate show "$80" struck and
// "Free today", it is placed for $0 (the seats 10 -> 12, the sheets folded as before), the next table is full price again
// (the square $90, the bistro $80; the plant $35 throughout), the free table sells back for $0 (never $40), and placed again
// it is still $0 (a sale that gave nothing back makes a rebuy a move).
//
// 7 Nov 2026 (Round 4 F: his D2 A of 1 Nov and l4 a of 6 Nov). The rules trimmed (R2 the gap, R5 a seat's room, R6a every place
// reached; the queue's clear zone; R3 the aisle and the other aprons gone; R6b a yellow "Tight for Ace", placed anyway), the ghost
// never silent, eighth turns, the planner look, four décor pieces. Every spot below is the rules' twin's
// (Tools/Furniture/furniture_rules.py, on FurnitureRulesCheck's café). The steps that changed, and the new ones:
//   1.  the strip: one card per kind in the catalogue (Furniture 2's seven and Furniture 4's four décor pieces), each wearing a
//       picture (the sheet's, or the décor's own), the names plain ("Wall booth", "Armchairs"; never "Banquette bay").
//   1b. the planner look: the floor a plan (the paper wash and its 25 cm grid, the walls drawn as outlines, the room's things and
//       the pieces in chalk), 6 PM's light held (an A/B frame: the room measurably brighter with it than without), and the zoom
//       allowed in to 10 m while arranging.
//   1c. a square table at (0.00, 1.25) shuts the door: red, the plate says "Blocks the door" (four words at most) and the door's
//       box flashes; ✕ does nothing. (Before step 2's bistro: with it there, its seats come first: "Seats too close".)
//   2.  the bistro's ghost by the front window, then up close at 11 m (the view's middle follows the piece in): the footprint
//       drawn on the floor and the turn arrow showing: the planner photographed (03-green-ghost).
//   3.  the square table at (1.00, 9.50), where the aisle rule refused it: now yellow, "Tight for Ace", and ✕ places it anyway
//       (the till -$90, seats +2); sold back at once (+$45), the $45 difference carried into step 6's till.
//   3b. a square table at (1.50, 1.75), against the new bistro: red, "Too close · Bistro table", and the bistro's outline flashes.
//   4.  turned an eighth (45°, l4 a), not a quarter; the ghost's verdict still equals a direct FurnitureRules.Check.
//   4b. carried to (-1.00, 1.75) and turned to 45°: green (the rules use the turned footprint's bounding box), placed turned, its
//       carving boxes turned with it and carving.
//   6b. décor: a rug under the bistro at the front window and a floor lamp at (-1.00, 4.00): both green, placed, no seats added
//       (seats count, décor is looks: f5), the till down by their prices. They stay for Day 3 (step 8's paths and carving).
//  10.  the crowded café is the rules' twin's under the new rules (FurnitureRulesCheck 6: six bistros, two turned), still 40 seats,
//       both guards whole (50 places reached, 47 served).
// ---------------------------------------------------------------------------
public sealed class FurnitureCheck : PlayLab
{
    public const string PendingKey = "FixitFidget.Furniture.Check";
    /// <summary>The Days labs on the half-finished café: DayShapeCheck reads it (FurnitureLabMenus sets it).</summary>
    public const string HalfFinishedKey = "FixitFidget.Furniture.HalfFinished";
    /// <summary>7 Nov 2026: the Days lab on the crowded café (Day 3, 40 seats, no storm-out): DayShapeCheck reads it.</summary>
    public const string CrowdedKey = "FixitFidget.Furniture.Crowded";
    public const string PlaytestSaveName = "playtest-aces-cafe.json";
    public const int StartMoney = 1000;
    public const float WorstFrameMs = 50f;
    public const string BistroKind = "Bistro table", SquareKind = "Square table";
    const string NorthBistro = "scene:Bistro table, north";

    static readonly Vector3 GreenSpot = new Vector3(2.75f, 0f, 1.75f);
    // 7 Nov 2026 (D2 A): the old aisle spot is yellow now ("Tight for Ace", placed anyway); the twin's spots for the rest.
    static readonly Vector3 TightSpot = new Vector3(1f, 0f, 9.5f);
    static readonly Vector3 DoorSpot = new Vector3(0f, 0f, 1.25f);
    static readonly Vector3 CloseSpot = new Vector3(1.5f, 0f, 1.75f);
    static readonly Vector3 MoveSpot = new Vector3(-2.75f, 0f, 2f);
    static readonly Vector3 EighthSpot = new Vector3(-1f, 0f, 1.75f);
    static readonly Vector3 LampSpot = new Vector3(-1f, 0f, 4f);
    public const string RugKind = "Rug", LampKind = "Floor lamp";
    const float UpClose = 11f;
    // The crowded café: six bistros where the rules' twin found room one after another nearest the counter under the new rules
    // (FurnitureRulesCheck 6, its Cram and CramTurns: two of them turned a quarter).
    static readonly Vector3[] Cram =
    {
        new Vector3(-.25f, 0f, 10.5f), new Vector3(6.5f, 0f, 11.5f), new Vector3(-1.5f, 0f, 9.5f),
        new Vector3(2f, 0f, 7f), new Vector3(-.5f, 0f, 3.75f), new Vector3(3f, 0f, 3.75f),
    };
    static readonly float[] CramTurns = { 0f, 90f, 0f, 0f, 90f, 0f };
    /// <summary>The crowded café's bought pieces as save data (the Day 3 crowded lab loads the same: FurnitureLabMenus).</summary>
    public static PlacedPieceData[] CrowdedBistros(int firstId)
    {
        var list = new PlacedPieceData[Cram.Length];
        for (int i = 0; i < Cram.Length; i++)
            list[i] = new PlacedPieceData { id = "p" + (firstId + i), kind = BistroKind, x = Cram[i].x, z = Cram[i].z, yaw = CramTurns[i], tier = 1 };
        return list;
    }

    protected override string Title => "Furniture: place, move and sell - play check";
    protected override string Tag => "[Furniture]";

    DateTime playtestBefore;

#if UNITY_EDITOR
    // Asked for by the editor (FurnitureLabMenus) for this lab Play session: start once the scene is up.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void StartFromTheEditor()
    {
        if (PlayerPrefs.GetInt(PendingKey, 0) == 0) return;
        PlayerPrefs.DeleteKey(PendingKey);
        PlayerPrefs.Save();
        if (!CafeLab.Active)
        {
            Debug.LogWarning("[Furniture] The check was asked for outside a lab session; it only runs in the lab.");
            return;
        }
        var go = new GameObject("Furniture check (this Play session only)");
        var check = go.AddComponent<FurnitureCheck>();
        check.folder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Logs", "Furniture", $"place-move-sell-{DateTime.Now:yyyy-MM-dd_HHmmss}"));
    }
#endif

    protected override IEnumerator Run()
    {
        playtestBefore = PlaytestSaveTime();
        yield return Until(() => DayClock.Instance != null && DayClock.Instance.DayOver && RecapUI.Showing && CafeLayout.Instance != null
                                 && ArrangeMode.Instance != null && ShopEconomy.Instance != null, 20f,
            "the lab opened on a closed day with its recap on screen");
        if (!lastWait) yield break;
        yield return null;   // the phone builds its app before the frame is drawn
        CafeLayout layout = CafeLayout.Instance;
        ArrangeMode arrange = ArrangeMode.Instance;
        ShopEconomy till = ShopEconomy.Instance;
        RecapUI recap = FindAnyObjectByType<RecapUI>();
        RecapPhone phone = recap != null ? recap.Phone : null;
        FurnitureDefinition bistro = layout.Catalogue != null ? layout.Catalogue.Find(BistroKind) : null;
        FurnitureDefinition square = layout.Catalogue != null ? layout.Catalogue.Find(SquareKind) : null;
        Check(phone != null && bistro != null && square != null,
              "the recap is Ace's phone (Use Phone is on); the catalogue has the bistro and the square table (Furniture 1 and 2)");
        if (phone == null || bistro == null || square == null) yield break;
        Check(layout.AppliedFrom == CafeLayout.Source.OldSave && layout.Seats == 28 && till.Money == StartMoney && DayClock.Instance.Day == 2,
              $"today's café from a lab save written the old way: {layout.AppliedFrom} (OldSave), {layout.Seats} seats (28), ${till.Money} " +
              $"(${StartMoney}), Day {DayClock.Instance.Day} (2)");

        // ---------- 1. the Café tile on the Shop's bar ----------
        // 7 Nov 2026 (Round 3; his N3 a, one bar on every page of the phone): YOUR CAFÉ's card and its button left the Shop. Arrange
        // the café is the Café tile, on every page's bar, the Shop's too; the seats are Arrange's own band (N108's checks below).
        phone.Open(RecapPhone.App.Shop);
        yield return Until(() => phone.Settled && phone.Current == RecapPhone.App.Shop, 5f, "1. the phone is on the Shop");
        string shop = phone.ContentText();
        Button button = phone.DockTile(RecapPhone.App.Cafe);
        string tileName = phone.DockName(RecapPhone.App.Cafe) != null ? phone.DockName(RecapPhone.App.Cafe).text : "";
        Check(button != null && button.interactable && tileName == phone.LabelOf(RecapPhone.App.Cafe) && !shop.Contains("YOUR CAFÉ")
              && phone.ContentButton("arrange") == null,
              $"1. the Shop's bar has the Café tile (\"{tileName}\", {(button == null ? "missing" : button.interactable ? "pressable" : "greyed")}), " +
              $"and no YOUR CAFÉ card (\"YOUR CAFÉ\" {(shop.Contains("YOUR CAFÉ") ? "STILL SHOWN" : "gone")})");
        // 26 Oct 2026 (Icons 2) / 7 Nov 2026: with the sheet, the tile wears the café's own picture (app_cafe).
        if (PadInput.IconsAvailable)
        {
            var face = button != null ? button.targetGraphic as Image : null;
            string drawn = face != null && face.sprite != null ? face.sprite.name : "none";
            Check(drawn == "Icon - " + NoteIcons.AppCafe, $"...wearing the café's picture ({drawn})");
        }
        else Note("no icon sheet (Fixit Fidget › UI › Button icons): the Café tile and the strip are drawn without the sheet; their pictures weren't checked");
        yield return Photo("01-shop-cafe-tile");
        if (button == null) yield break;
        button.onClick.Invoke();
        yield return Until(() => ArrangeMode.Active, 3f, "...the tile (its own onClick) opens Arrange");
        if (!lastWait) yield break;
        yield return Seconds(ArrangeMode.EaseSeconds + .4f);
        Camera cam = Camera.main;
        int inside = FindObjectsByType<CustomerBrain>(FindObjectsInactive.Exclude).Length + FindObjectsByType<PatronBrain>(FindObjectsInactive.Exclude).Length;
        float far = cam != null ? Vector3.Distance(cam.transform.position, new Vector3(0f, 0f, 6.5f)) : 0f;
        float down = cam != null ? cam.transform.forward.y : 0f;
        bool strip = arrange.Screen != null && arrange.Screen.Showing && arrange.Screen.Strip != null && arrange.Screen.Strip.gameObject.activeInHierarchy;
        Check(cam != null && far > 12f && down < -.3f && strip && inside == 0,
              $"...the camera at Arrange's view ({far:0.0} m from the room's middle, looking down {down:0.00}), the strip {(strip ? "up" : "NOT up")}, " +
              $"{inside} people left in the café");
        Note("the strip: " + (arrange.Screen != null ? arrange.Screen.CardsLine : "none"));
        PiecesClear(arrange, "1. Arrange opened, the plate over the first ghost");   // 1 Nov 2026 (N108)
        // 26 Oct 2026 (Icons 2): every card wears its kind's picture (none "(none)"), on the taller card.
        // 7 Nov 2026 (l4 a): one card per kind in the catalogue (the four décor pieces too: their own pictures until the sheet
        // draws them), and the names plain.
        int kindsSold = layout.Catalogue.kinds.Count(k => k != null);
        if (PadInput.IconsAvailable)
        {
            string pictures = arrange.Screen != null ? arrange.Screen.IconsLine : "";
            int cards = pictures.Length > 0 ? pictures.Split(';').Length : 0;
            Check(cards == kindsSold && !pictures.Contains("(none)") && arrange.Screen != null && arrange.Screen.CardHeight > 120f,
                  $"...each of the {cards} cards ({kindsSold} kinds in the catalogue) wears its kind's picture, the cards {(arrange.Screen != null ? arrange.Screen.CardHeight : 0f):0} px tall ({pictures})");
        }
        string strip1 = arrange.Screen != null ? arrange.Screen.CardsLine : "";
        FurnitureDefinition rugKind = layout.Catalogue.Find(RugKind), lampKind = layout.Catalogue.Find(LampKind);
        Check(strip1.Contains("Wall booth") && strip1.Contains("Armchairs") && !strip1.Contains("Banquette bay") && !strip1.Contains("Lounge corner")
              && arrange.Screen.CardCount == kindsSold,
              $"...the names plain: \"Wall booth\" {Seen(strip1, "Wall booth")}, \"Armchairs\" {Seen(strip1, "Armchairs")}, no \"Banquette bay\" " +
              $"({(strip1.Contains("Banquette bay") ? "STILL THERE" : "gone")}); {arrange.Screen.CardCount} cards ({kindsSold}), {arrange.Screen.CardsInView} in view " +
              $"(more: {(arrange.Screen.MoreLeft ? "left " : "")}{(arrange.Screen.MoreRight ? "right" : "")})");
        Check(rugKind != null && lampKind != null && rugKind.seats == 0 && lampKind.seats == 0 && layout.ForSale(rugKind) && layout.ForSale(lampKind),
              $"...the décor on sale at Day 2's closing, no seats (Furniture 4): the rug {(rugKind != null ? "$" + rugKind.price : "MISSING")}, the floor lamp {(lampKind != null ? "$" + lampKind.price : "MISSING")}");
        yield return Photo("02-arrange-strip");

        // ---------- 1b. the planner look (7 Nov 2026, l4 a; N159 "I can't see nothing"; N060 the zoom) ----------
        ArrangeGhost world = arrange.World;
        CafeViewMode view = FindAnyObjectByType<CafeViewMode>();
        Check(world != null && world.PlanShowing && world.PlanWalls >= 4 && world.PlanThings > 0 && world.PiecesDrawn >= layout.Pieces.Count(p => p != null && p.On),
              $"1b. the floor reads as a plan: the paper and its 25 cm grid {(world != null && world.PlanShowing ? "down" : "NOT down")}, " +
              $"{(world != null ? world.PlanWalls : 0)} walls drawn as outlines, {(world != null ? world.PlanThings : 0)} of the room's things, " +
              $"{(world != null ? world.PiecesDrawn : 0)} pieces in chalk ({layout.Pieces.Count(p => p != null && p.On)} on)");
        Check(view != null && view.OverheadLimits.z <= ArrangeMode.ZoomMin + .01f,
              $"...the zoom comes in to {(view != null ? view.OverheadLimits.z : -1f):0.0} m while arranging ({ArrangeMode.ZoomMin:0} m)");
        arrange.HoldTheLight(false);
        yield return Frames(3);
        yield return MeasureLight();
        float dark = measured;
        arrange.HoldTheLight(true);
        yield return Frames(3);
        yield return MeasureLight();
        float lit = measured;
        Check(arrange.LightHeld && lit > dark + .01f,
              $"...6 PM's light held ({(arrange.LightHeld ? "held" : "NOT held")}): the frame's mean light {lit:0.000} with it, {dark:0.000} at the closing's own hour " +
              $"({(dark > 0f ? lit / dark : 0f):0.00}x)");

        // ---------- 1c. a square table shutting the door: red, the reason, the door flashing ----------
        arrange.Choose(square);
        arrange.CursorTo(DoorSpot);
        yield return Face(arrange, 0f);
        FurnitureRules.Result door = arrange.Recheck();
        yield return Frames(3);
        string doorPlate = arrange.Screen != null ? Plain(arrange.Screen.PlateLine) : "";
        yield return MeasureFlash(world);
        Check(door.verdict == FurnitureRules.Verdict.BlocksTheDoor && world != null && world.GhostRed && doorPlate.Contains(FurnitureRules.DoorWords)
              && world.InTheWayShowing && flashRange > .5f,
              $"1c. a square table at {P(DoorSpot)}: {door}; the ghost {(world != null && world.GhostRed ? "red" : "NOT red")}, the plate \"{doorPlate}\", " +
              $"the door {(world != null && world.InTheWayShowing ? "outlined" : "NOT outlined")} and flashing (its light {flashLow:0.00} to {flashHigh:0.00} over a blink)");
        yield return Photo("02c-red-the-door");
        int boughtBefore = layout.Pieces.Count(p => p != null && !p.FromScene);
        int moneyBefore = till.Money;
        bool doorRefused = !arrange.PlaceNow();
        yield return Frames(2);
        Check(doorRefused && till.Money == moneyBefore && layout.Pieces.Count(p => p != null && !p.FromScene) == boughtBefore,
              $"...✕ does nothing there ({(doorRefused ? "refused" : "PLACED")})");
        arrange.BackNow();   // the card down
        yield return Frames(2);

        // ---------- 2. a bistro by the front window ----------
        int registered = WaitingArea.RegisteredSpots, free = WaitingArea.FreeSeats, seats = layout.Seats, money = till.Money;
        arrange.Choose(bistro);
        arrange.CursorTo(GreenSpot);
        yield return Face(arrange, 0f);   // a card keeps the last turn: the spot is the twin's, square to the room
        FurnitureRules.Result green = arrange.Recheck();
        yield return Frames(2);
        bool ghostGreen = arrange.World != null && arrange.World.GhostShowing && !arrange.World.GhostRed && !arrange.World.GhostYellow;
        Check(green.Green && ghostGreen && Near(arrange.GhostPivot, GreenSpot),
              $"2. the bistro's ghost at {P(GreenSpot)} by the front window: {green}; the ghost {(ghostGreen ? "green" : "NOT green")} at {P(arrange.GhostPivot)}");
        // 7 Nov 2026 (l4 a): up close (11 m) the view's middle follows the piece in; its footprint on the floor, its turn arrow.
        Vector3 angle = view != null ? view.OverheadAngle : Vector3.zero;
        if (view != null) view.OrbitTo(angle.x, angle.y, UpClose);
        yield return Seconds(.8f);
        Camera camNow = Camera.main;
        float focusOff = new Vector2(arrange.ViewFocus.x - GreenSpot.x, arrange.ViewFocus.z - GreenSpot.z).magnitude;
        float camFar = camNow != null ? Vector3.Distance(camNow.transform.position, arrange.ViewFocus) : 0f;
        Check(view != null && Mathf.Abs(view.OverheadAngle.z - UpClose) < .05f && focusOff < .3f && world.TrueOutline > 0 && world.TurnArrowShowing && world.GridShowing,
              $"...up close ({(view != null ? view.OverheadAngle.z : 0f):0.0} m; the camera {camFar:0.0} m from the view's middle, {focusOff:0.00} m off the piece): " +
              $"its footprint drawn on the floor ({world.TrueOutline} edges), the turn arrow {(world.TurnArrowShowing ? "showing" : "NOT showing")}, the grid {(world.GridShowing ? "down" : "NOT down")}");
        yield return Photo("03-green-ghost");   // the planner, photographed up close
        if (view != null) view.OrbitTo(angle.x, angle.y, ArrangeMode.ViewDistance);
        yield return Seconds(.6f);
        bool placed = arrange.PlaceNow();
        yield return Frames(3);
        PlacedPiece made = layout.Pieces.LastOrDefault(p => p != null && !p.FromScene);
        Check(placed && made != null && till.Money == money - bistro.price && layout.Seats == seats + 2,
              $"...placed: the till ${money} -> ${till.Money} (${money - bistro.price}), seats {seats} -> {layout.Seats} ({seats + 2})");
        Check(WaitingArea.RegisteredSpots == registered + 2 && WaitingArea.FreeSeats == free + 2,
              $"...its two seats in the registry: spots {registered} -> {WaitingArea.RegisteredSpots}, free seats {free} -> {WaitingArea.FreeSeats} (each up by 2)");
        SaveData onDisk = ReadLabSave();
        bool listed = made != null && onDisk != null && onDisk.cafe != null && onDisk.cafe.format == CafeLayoutData.CurrentFormat
                      && onDisk.cafe.pieces != null && onDisk.cafe.pieces.Any(d => d != null && d.id == made.Id && d.kind == BistroKind);
        Check(listed, $"...the save on disk lists it ({(made != null ? made.Id : "nothing made")}; format {(onDisk != null && onDisk.cafe != null ? onDisk.cafe.format : -1)}, " +
                      $"{(onDisk != null && onDisk.cafe != null && onDisk.cafe.pieces != null ? onDisk.cafe.pieces.Length : 0)} pieces listed)");
        yield return Photo("04-placed");
        // 1 Nov 2026 (N108; F1594: the jar's "-$80" receipt printed over the seats): through the purchase, every frame.
        yield return WatchPieces(arrange, 1.5f, "2. just bought (the jar's receipt, the seats' +2)", "04b-bought-receipt");
        if (made == null) yield break;

        // ---------- 2b. the plate asked for over the money, then over the Now card (1 Nov 2026, N108) ----------
        // F1525: a ghost under the till put its plate over "$641". The plate is put where the ghost would put it (ArrangeUI.Plate,
        // as ArrangeMode does every frame) at the middle of the money, then of the Now card: it must keep out of both. The photo is
        // that same frame (Arrange puts it back over the ghost on the next).
        ArrangeUI screen = arrange.Screen;
        if (screen != null)
        {
            yield return PlateKeptClear(screen, screen.TillOnScreen.center, "the money", "04c-plate-asked-over-the-money");
            yield return PlateKeptClear(screen, screen.NowOnScreen.center, "the Now card", "04d-plate-asked-over-the-now-card");
            yield return Frames(2);
        }

        // ---------- 3. the square table where the aisle rule refused it: yellow, placed anyway (7 Nov 2026, D2 A) ----------
        money = till.Money;
        seats = layout.Seats;
        arrange.Choose(square);
        arrange.CursorTo(TightSpot);
        yield return Face(arrange, 0f);
        FurnitureRules.Result tight = arrange.Recheck();
        yield return Frames(3);   // the plate follows the ghost
        string plate = arrange.Screen != null ? Plain(arrange.Screen.PlateLine) : "";
        bool yellow = world != null && world.GhostYellow;
        Check(tight.Fits && tight.warning && tight.words == FurnitureRules.TightWords && yellow && plate.Contains(FurnitureRules.TightWords),
              $"3. a square table at {P(TightSpot)}, where the aisle rule refused it: {tight}; the ghost {(yellow ? "yellow" : world != null && world.GhostRed ? "RED" : "NOT yellow")}, the plate \"{plate}\"");
        yield return Photo("05-yellow-ghost-plate");
        bool tightPlaced = arrange.PlaceNow();
        yield return Frames(3);
        PlacedPiece tightPiece = layout.Pieces.LastOrDefault(p => p != null && !p.FromScene && p.Kind == square);
        Check(tightPlaced && tightPiece != null && till.Money == money - square.price && layout.Seats == seats + 2,
              $"...✕ places it anyway: the till ${money} -> ${till.Money} (${money - square.price}), seats {seats} -> {layout.Seats} ({seats + 2})");
        // Sold back at once (half its price), so the rest of the lab runs on the café it always did; the difference is carried.
        int spent = 0;
        if (tightPiece != null && layout.Sell(tightPiece)) spent = square.price - square.SellBack;
        yield return Frames(2);
        Check(spent == square.price - square.SellBack && layout.Seats == seats,
              $"...and sold back (+${square.SellBack}): seats {layout.Seats} ({seats}), ${spent} spent on it, carried into the till's checks");
        // (Nothing in hand now: placing put the card down. ○ here would leave Arrange.)
        yield return Frames(2);

        // ---------- 3b. against the new bistro: red, the reason, the bistro flashing (the ghost is never silent) ----------
        money = till.Money;
        arrange.Choose(square);
        arrange.CursorTo(CloseSpot);
        yield return Face(arrange, 0f);
        FurnitureRules.Result close = arrange.Recheck();
        yield return Frames(3);
        plate = arrange.Screen != null ? Plain(arrange.Screen.PlateLine) : "";
        bool red = world != null && world.GhostRed;
        string closeWords = FurnitureRules.TooCloseWords + bistro.displayName;
        yield return MeasureFlash(world);
        Check(close.verdict == FurnitureRules.Verdict.TooClose && close.words == closeWords && red && plate.Contains(closeWords)
              && arrange.Blocker == made && world.BlockerShowing && flashRange > .5f,
              $"3b. a square table at {P(CloseSpot)}, against the new bistro: {close}; the ghost {(red ? "red" : "NOT red")}, the plate \"{plate}\"; " +
              $"the bistro {(arrange.Blocker == made ? "named" : "NOT named")}, its outline {(world.BlockerShowing ? "up" : "NOT up")} and flashing ({flashLow:0.00} to {flashHigh:0.00})");
        yield return Photo("05b-red-ghost-plate");
        int bought = layout.Pieces.Count(p => p != null && !p.FromScene);
        bool refused = !arrange.PlaceNow();
        yield return Frames(2);
        Check(refused && till.Money == money && layout.Pieces.Count(p => p != null && !p.FromScene) == bought,
              $"...✕ does nothing there ({(refused ? "refused" : "PLACED")}): the till ${money} -> ${till.Money}");
        arrange.BackNow();   // the card down
        yield return Frames(2);

        // ---------- 4. moved, then turned ----------
        money = till.Money;
        seats = layout.Seats;
        yield return PointAt(arrange, made);
        bool picked = arrange.Pointed == made && arrange.PlaceNow() && arrange.Carried == made;
        Check(picked, $"4. ✕ on the new bistro picks it up ({(arrange.Carried == made ? "carried" : "not carried")})");
        arrange.CursorTo(MoveSpot);
        yield return Frames(2);
        FurnitureRules.Result moved = arrange.Recheck();
        bool put = moved.Fits && arrange.PlaceNow();
        yield return Frames(2);
        Check(put && Near(made.Pivot, MoveSpot) && till.Money == money && layout.Seats == seats,
              $"...put down at {P(MoveSpot)}: {moved}; now at {P(made.Pivot)}; the till ${money} -> ${till.Money} (moving is free), seats {seats} -> {layout.Seats}");
        yield return PointAt(arrange, made);
        bool up = arrange.Pointed == made && arrange.PlaceNow();
        bool turned = up && arrange.TurnNow();
        yield return Frames(2);
        FurnitureRules.Result ghostSays = arrange.Recheck();
        FurnitureRules.Result direct = FurnitureRules.Check(layout.Map, layout.Pieces, made.Kind, arrange.GhostPivot, arrange.GhostYaw, made);
        // 7 Nov 2026 (l4 a): a turn is an eighth (his 24 Oct f2's quarter turns, superseded by his own l4 pick).
        Check(turned && Mathf.Abs(Mathf.DeltaAngle(arrange.GhostYaw, made.Yaw + FurnitureRules.TurnStep)) < .5f && ghostSays.verdict == direct.verdict
              && ghostSays.words == direct.words && world.TurnArrowShowing,
              $"...turned an eighth ({arrange.GhostYaw:0}°): the ghost says {ghostSays}; a direct FurnitureRules.Check says {direct}; " +
              $"the turn arrow {(world.TurnArrowShowing ? "showing" : "NOT showing")}");
        arrange.BackNow();   // back exactly where it was
        yield return Frames(2);
        Check(arrange.InHand == ArrangeMode.Hand.Nothing && made.On && Near(made.Pivot, MoveSpot) && Mathf.Abs(Mathf.DeltaAngle(made.Yaw, 0f)) < .5f,
              $"...○ puts it back where it was ({P(made.Pivot)}, {made.Yaw:0}°)");

        // ---------- 4b. placed turned an eighth (7 Nov 2026, l4 a) ----------
        money = till.Money;
        yield return PointAt(arrange, made);
        bool upAgain = arrange.Pointed == made && arrange.PlaceNow() && arrange.Carried == made;
        arrange.CursorTo(EighthSpot);
        yield return Face(arrange, 45f);
        FurnitureRules.Result eighth = arrange.Recheck();
        bool putTurned = upAgain && eighth.Green && arrange.PlaceNow();
        yield return Frames(3);
        int turnedBoxes = 0, carvingBoxes = 0;
        foreach (NavMeshObstacle o in made.Obstacles)
        {
            if (o == null) continue;
            if (Mathf.Abs(Mathf.DeltaAngle(o.transform.eulerAngles.y, 45f)) < .5f) turnedBoxes++;
            if (o.isActiveAndEnabled && o.carving) carvingBoxes++;
        }
        Bounds foot = made.FootprintAt(made.Pivot, made.Yaw);
        Check(putTurned && Near(made.Pivot, EighthSpot) && Mathf.Abs(Mathf.DeltaAngle(made.Yaw, 45f)) < .5f && till.Money == money
              && made.Obstacles.Count > 0 && turnedBoxes == made.Obstacles.Count && carvingBoxes == made.Obstacles.Count,
              $"4b. carried to {P(EighthSpot)} and turned to 45°: {eighth} (the rules on the turned footprint's bounding box, {foot.size.x:0.00} x {foot.size.z:0.00} m); " +
              $"placed at {P(made.Pivot)} turned {made.Yaw:0}°, the till ${money} -> ${till.Money}; {turnedBoxes} of {made.Obstacles.Count} carving boxes turned with it, " +
              $"{carvingBoxes} carving");
        yield return Photo("05c-placed-turned-an-eighth");

        // ---------- 5. hold □ on it ----------
        PlugInPad("Furniture lab pad");
        yield return Frames(2);
        money = till.Money;
        yield return PointAt(arrange, made);
        Check(arrange.Pointed == made, "5. the cursor on the new bistro points at it");
        PadHold(new GamepadState().WithButton(GamepadButton.West));
        yield return Seconds(.4f);
        float early = arrange.SellProgress, ring = arrange.Screen != null ? arrange.Screen.HoldShown : 0f;
        bool still = made != null && layout.Pieces.Contains(made) && till.Money == money;
        yield return Photo("06-hold-ring");
        Check(still && early > 0f && early < 1f, $"...held 0.4 s: nothing sold yet (the hold {early:P0}, its ring {ring:P0}), the till ${till.Money}");
        yield return Await(() => made == null || !layout.Pieces.Contains(made), 1.5f);
        bool soldIt = lastWait;
        PadRelease();
        yield return Frames(3);
        Check(soldIt && till.Money == money + bistro.SellBack && layout.Seats == 28,
              $"...then sold (at {ArrangeMode.SellHoldSeconds:0.0} s): the till ${money} -> ${till.Money} (+${bistro.SellBack}), seats {layout.Seats} (28)");

        // ---------- 6. one of the café's own ----------
        PlacedPiece north = layout.Find(NorthBistro);
        money = till.Money;
        registered = WaitingArea.RegisteredSpots;
        bool sold = false;
        if (north != null)
        {
            yield return PointAt(arrange, north);
            sold = arrange.Pointed == north && arrange.SellNow();
        }
        yield return Frames(3);
        Check(sold && north != null && !north.On && till.Money == money + bistro.SellBack && layout.Seats == 26 && WaitingArea.RegisteredSpots == registered - 2,
              $"6. the café's own north bistro sold: {(north == null ? "NOT FOUND" : north.On ? "still on" : "switched off")}, the till ${money} -> ${till.Money} " +
              $"(+${bistro.SellBack}), seats {layout.Seats} (26), registered spots {registered} -> {WaitingArea.RegisteredSpots}");

        // A bistro again by the front window, for tomorrow's step 9.
        arrange.Choose(bistro);
        arrange.CursorTo(GreenSpot);
        yield return Face(arrange, 0f);
        bool again = arrange.Recheck().Fits && arrange.PlaceNow();
        yield return Frames(2);
        made = layout.Pieces.LastOrDefault(p => p != null && !p.FromScene);
        string madeId = made != null ? made.Id : "";
        Check(again && made != null && layout.Seats == 28 && till.Money == StartMoney - bistro.price - spent,
              $"...a bistro bought again at {P(GreenSpot)} for tomorrow ({madeId}): seats {layout.Seats} (28), the till ${till.Money} " +
              $"(${StartMoney - bistro.price - spent}: step 3's square cost ${spent})");

        // ---------- 6b. décor: a rug under that bistro, a floor lamp (7 Nov 2026, l4 a; f5 "seats count, décor is looks") ----------
        if (rugKind != null && lampKind != null)
        {
            money = till.Money;
            seats = layout.Seats;
            arrange.Choose(rugKind);
            arrange.CursorTo(GreenSpot);
            yield return Face(arrange, 0f);
            FurnitureRules.Result under = arrange.Recheck();
            bool rugDown = under.Green && arrange.PlaceNow();
            yield return Frames(2);
            arrange.Choose(lampKind);
            arrange.CursorTo(LampSpot);
            yield return Face(arrange, 0f);
            FurnitureRules.Result lampSays = arrange.Recheck();
            bool lampDown = lampSays.Green && arrange.PlaceNow();
            yield return Frames(3);
            PlacedPiece rug = layout.Pieces.LastOrDefault(p => p != null && p.On && p.Kind == rugKind);
            PlacedPiece lamp = layout.Pieces.LastOrDefault(p => p != null && p.On && p.Kind == lampKind);
            Check(rugDown && lampDown && rug != null && lamp != null && layout.Seats == seats && till.Money == money - rugKind.price - lampKind.price
                  && rug.Obstacles.Count == 0 && lamp.Obstacles.Count == 1,
                  $"6b. décor: a rug under the bistro at {P(GreenSpot)} ({under}) and a floor lamp at {P(LampSpot)} ({lampSays}), both placed: " +
                  $"seats {seats} -> {layout.Seats} (none added), the till ${money} -> ${till.Money} (${money - rugKind.price - lampKind.price}); " +
                  $"the rug carves nothing (walked over), the lamp {(lamp != null ? lamp.Obstacles.Count : 0)} carving box");
            yield return Photo("05d-decor-placed");   // nothing in hand: step 7's ○ leaves
        }
        else Check(false, "6b. the décor kinds are in the catalogue (Fixit Fidget › Cafe redesign › Furniture 4)");

        // ---------- 7. leave ----------
        arrange.BackNow();
        yield return Until(() => !ArrangeMode.Active && RecapUI.Showing, 3f, "7. ○ with nothing in hand leaves Arrange, back on the phone");
        yield return Seconds(.4f);
        string after = phone.ContentText();
        // 7 Nov 2026: back on the page Arrange was opened from (RecapUI.ReturnFromArrange), the Shop, its tile lit; the seats (28) are
        // the café's own (YOUR CAFÉ's "28 seats" left the Shop with its card).
        Check(phone.Current == RecapPhone.App.Shop && phone.DockLit(RecapPhone.App.Shop) && phone.DockTile(RecapPhone.App.Cafe) != null && layout.Seats == 28
              && !after.Contains("YOUR CAFÉ"),
              $"...on the Shop, where Arrange was opened from, its tile lit and the Café tile on its bar ({layout.Seats} seats in the café)");
        Note($"after leaving: NpcLifeProps {NpcLifeProps.LaptopCount} laptops and {NpcLifeProps.BagCount} bags; the cut-away walls' candidates {CutawayCandidates()}");

        // ---------- 10. the crammed café, at the closing ----------
        CafeLayoutData before = layout.Snapshot();
        var cram = new List<PlacedPieceData>();
        foreach (PlacedPiece p in layout.OwnPieces) if (p != null) cram.Add(DataOf(p));
        cram.AddRange(CrowdedBistros(90));
        layout.Apply(new SaveData { cafe = new CafeLayoutData { format = CafeLayoutData.CurrentFormat, pieces = cram.ToArray(), nextId = 100 } }, true);
        float worst = 0f;
        for (int i = 0; i < 30; i++)
        {
            yield return null;
            worst = Mathf.Max(worst, Time.unscaledDeltaTime);
        }
        List<PlacedPiece> on = layout.Pieces.Where(p => p != null && p.On).ToList();
        FurnitureRules.Result crammed = FurnitureRules.CheckWholeLayout(layout.Map, on);
        Check(layout.Seats == 40 && on.Count == 23 && crammed.Green && crammed.reached == crammed.places && crammed.served == crammed.servedOf,
              $"10. the crammed café (today's 17 pieces and six bistros where the rules' twin found room, two turned; loaded): {layout.Seats} seats (40), " +
              $"{on.Count} pieces; both guards {crammed} ({crammed.reached} of {crammed.places} reached, {crammed.served} of {crammed.servedOf} served; the twin: 50 and 47)");
        Check(worst * 1000f < WorstFrameMs, $"...the worst of the next 30 frames {worst * 1000f:0.0} ms (under {WorstFrameMs:0} ms on his Mac: the carving's cost)");
        yield return Photo("07-crammed");
        layout.Apply(new SaveData { cafe = before }, true);
        yield return Frames(3);
        made = layout.Find(madeId);
        Check(layout.Seats == 28 && made != null && made.On && north != null && !north.On, $"...the layout before it loaded back: {layout.Seats} seats (28), {madeId} on, the north bistro off");

        // ---------- 8. close up, skip the night, open tomorrow ----------
        int day = DayClock.Instance.Day;
        bool opened = recap != null && recap.ContinueAfterNight();
        yield return Until(() => DayClock.Instance.Day == day + 1 && DayClock.Instance.IsOpen && !DayClock.Instance.DayOver, 10f,
            $"8. closed up with the night skipped: Day {day + 1} opens ({(opened ? "the recap's own way" : "it refused")})");
        if (!lastWait) yield break;
        yield return Seconds(1.5f);   // the carving settles once the world moves
        GameObject spawn = GameObject.Find("SpawnPoint");
        Vector3 from = spawn != null ? spawn.transform.position : new Vector3(0f, .06f, -1.2f);
        FurnitureRules.FloorMap map = FurnitureRules.BuildMap();
        var points = new List<(string what, Vector3 at)>();
        foreach (Vector3 w in map.waiting) points.Add(("a waiting spot", w));
        foreach (Vector3 q in map.queue) points.Add(("a queue place", q));
        foreach (Vector3 s in map.fixedSeatStands) points.Add(("a repair-bar stool", s));
        var stands = new List<Vector3>();
        foreach (PlacedPiece p in layout.Pieces)
        {
            if (p == null || !p.On) continue;
            stands.Clear();
            p.StandPoints(stands);
            foreach (Vector3 s in stands) points.Add((p.DisplayName, s));
        }
        var path = new NavMeshPath();
        bool startOk = NavMesh.SamplePosition(from, out NavMeshHit start, 1f, NavMesh.AllAreas);
        int complete = 0;
        string missed = "";
        foreach ((string what, Vector3 at) in points)
        {
            bool ok = startOk && NavMesh.SamplePosition(at, out NavMeshHit end, .5f, NavMesh.AllAreas)
                      && NavMesh.CalculatePath(start.position, end.position, NavMesh.AllAreas, path) && path.status == NavMeshPathStatus.PathComplete;
            if (ok) complete++;
            else if (missed.Length == 0) missed = $"{what} at {P(at)}";
        }
        Check(spawn != null && points.Count > 0 && complete == points.Count,
              $"...from the SpawnPoint{(spawn == null ? " (NOT FOUND: from the door)" : "")} a complete path to every stand point, waiting spot and queue place: " +
              $"{complete} of {points.Count}" + (missed.Length > 0 ? $" (the first missed: {missed})" : ""));
        int carving = 0, wrong = 0;
        foreach (PlacedPiece p in layout.Pieces)
        {
            if (p == null) continue;
            foreach (NavMeshObstacle o in p.Obstacles)
            {
                if (o == null) continue;
                bool live = o.isActiveAndEnabled && o.carving;
                if (live != p.On) wrong++;
                else if (live) carving++;
            }
        }
        Check(carving > 0 && wrong == 0, $"...the carving in place: {carving} carving obstacles on the pieces that are on; {wrong} wrong (on a piece that's off, or off on one that's on)");

        // ---------- 9. the day: a placed seat in use ----------
        made = layout.Find(madeId);
        List<TableSeat> placedSeats = made != null ? made.Seats.Where(s => s != null).ToList() : new List<TableSeat>();
        CafeLabDirector director = CafeLabDirector.Instance;
        int sent = director != null ? director.SendPatronsNow(Mathf.Max(4, WaitingArea.FreeSeats + 2)) : 0;
        float sentAt = Time.realtimeSinceStartup;
        yield return Await(() => placedSeats.Any(s => s != null && s.Occupant != null && WaitingArea.HasArrived(s)), 150f);
        TableSeat used = placedSeats.FirstOrDefault(s => s != null && s.Occupant != null && WaitingArea.HasArrived(s));
        Check(used != null, "9. somebody sat at a bought bistro's seat: " + (used != null
            ? $"{used.Occupant.name} at {used.name}, {Time.realtimeSinceStartup - sentAt:0} s after {sent} patrons were sent in to fill the room"
            : $"nobody in {Time.realtimeSinceStartup - sentAt:0} s ({sent} patrons sent in; the director {(director != null ? "on" : "MISSING")})"));
        if (used != null) yield return Photo("08-placed-seat-in-use");

        // ---------- 11. Day 3 ends in first person; Arrange from there (1 Nov 2026, N107) ----------
        yield return FromFirstPerson(arrange, recap);

        Check(PlaytestSaveTime() == playtestBefore, $"the playtest save ({PlaytestSaveName}) was never written");
    }

    // ================================================================== his playtest of 1 Nov 2026

    // N107 (25:52, Nights 2 and 3): "So now it's stuck. You see, I can't move around the camera. I can see that it's moving. I can't
    // even get out of first-person view." He plays in walking first person, so his closings came up in it with the world held
    // still (time scale 0), and Arrange put first person away through the brain's blend on game time, which never moved: he
    // bought $230 of furniture blind. Here Day 3 is played in first person and ends the game's own way (its clock run out, the
    // café emptied as every morning does, DayClock.EndDay); Arrange opens from the Shop's button as he pressed it; the camera
    // must end at Arrange's view from above with nothing still blending (step 1's check), and ○ must bring first person back at
    // Ace's eyes, settled, with the brain's own setting back.
    IEnumerator FromFirstPerson(ArrangeMode arrange, RecapUI recap)
    {
        CafeViewMode view = FindAnyObjectByType<CafeViewMode>();
        Camera cam = Camera.main;
        CinemachineBrain brain = cam != null ? cam.GetComponent<CinemachineBrain>() : null;
        DayClock clock = DayClock.Instance;
        if (view == null || brain == null || recap == null || clock == null || view.isometricCamera == null)
        {
            Check(false, "11. the view, Main Camera's brain, the recap and the clock are there");
            yield break;
        }
        if (clock.DayOver) { Check(false, "11. Day 3 is still open for its first-person closing (it closed before the lab got here)"); yield break; }
        bool realTimeBefore = brain.IgnoreTimeScale;
        // Hands off the counter from here: a counter phone or a close-up open at the closing isn't this check's state.
        CafeLabDirector director = CafeLabDirector.Instance;
        if (director != null) director.Autopilot = false;
        yield return Until(() => view.CanChangeView, 15f, "11. Day 3: nothing holds the view (no close-up, no conversation)");
        if (!lastWait) yield break;
        bool switched = view.SetFirstPerson(true);
        // Fix (2 Nov 2026; his Mac's run of 1 Nov, 18:36: "V: first person, as he plays (the camera 20.76 m from Ace's eyes)", then
        // "still in first person at the closing ... (18.69 m)"). The lab's, not the game's: V had switched (Arrange later found first
        // person on and brought it back), but the wait for the blend was asked before the brain had taken the change (it takes a
        // camera's new priority in its own LateUpdate, after this step), so it passed at once; 0.3 s later the camera was a third of
        // the way through the brain's 0.75 s blend, and the clock was run out the next moment: the closing's pause (time scale 0,
        // the brain on game time) held the blend 18.7 m short of his eyes. His closings came long after his V, settled. Now the lab
        // waits for the camera itself at Ace's eyes with nothing blending, then plays a second of Day 3 in first person.
        float pressed = Time.realtimeSinceStartup;
        yield return Await(() => view.FirstPersonSelected && !brain.IsBlending && Vector3.Distance(cam.transform.position, view.EyePoint) < .1f, 3f);
        bool settledOnce = lastWait;
        float settledIn = Time.realtimeSinceStartup - pressed;
        yield return Seconds(1f);   // a moment of Day 3 played in first person, as he plays
        float eye = Vector3.Distance(cam.transform.position, view.EyePoint);
        Check(switched && settledOnce && view.FirstPersonSelected && !brain.IsBlending && eye < .1f,
              $"...V: first person, as he plays (the camera {eye:0.00} m from Ace's eyes{(brain.IsBlending ? ", STILL BLENDING" : "")}; " +
              $"{(settledOnce ? $"settled at his eyes {settledIn:0.00} s after V, the brain's blend over" : "NOT settled at his eyes within 3 s of V")}; " +
              "then a second of the day)");
        // The day ends the game's own way: the clock run out (last orders), the café emptied, then DayClock.EndDay.
        SetRemaining(clock, 0f);
        yield return Until(() => !clock.IsOpen, 5f, "...the clock runs out: last orders");
        clock.ClearTheShop();
        yield return Until(() => clock.DayOver && RecapUI.Showing && Time.timeScale <= 0f, 20f,
            "...Day 3 closes: the recap up, the world held still (time scale 0)");
        if (!lastWait) yield break;
        yield return Seconds(.6f);
        eye = Vector3.Distance(cam.transform.position, view.EyePoint);
        Check(view.FirstPersonSelected && !brain.IsBlending && eye < .1f,
              $"...still in first person at the closing, settled at Ace's eyes ({eye:0.00} m), as his closings were");
        RecapPhone phone = recap.Phone;
        if (phone == null) { Check(false, "...the recap is Ace's phone"); yield break; }
        phone.Open(RecapPhone.App.Shop);
        yield return Until(() => phone.Settled && phone.Current == RecapPhone.App.Shop, 5f, "...the phone is on the Shop");
        Button button = phone.DockTile(RecapPhone.App.Cafe);   // 7 Nov 2026: the Café tile (YOUR CAFÉ's button until then)
        Check(button != null && button.interactable, $"...its Café tile is there to press ({(button == null ? "missing" : button.interactable ? "pressable" : "greyed")})");
        if (button == null || !button.interactable) yield break;
        button.onClick.Invoke();
        yield return Until(() => ArrangeMode.Active, 3f, "...the tile opens Arrange, from first person");
        if (!lastWait) yield break;
        bool lent = arrange.BrainOnRealTime && brain.IgnoreTimeScale;
        yield return Seconds(ArrangeMode.EaseSeconds + 1f);   // the brain's blend (0.75 s) and Arrange's own ease (0.5 s), on real time
        float far = Vector3.Distance(cam.transform.position, new Vector3(0f, 0f, 6.5f));
        float down = cam.transform.forward.y;
        float offOverhead = Vector3.Distance(cam.transform.position, view.isometricCamera.transform.position);
        bool settled = !brain.IsBlending && offOverhead < .1f;
        Check(Time.timeScale <= 0f && lent && !view.FirstPersonSelected && view.OverheadShown && settled && far > 12f && down < -.3f,
              $"11. Arrange from first person ends at its view from above, the world still held: {far:0.0} m from the room's middle, looking down {down:0.00}, " +
              $"{(settled ? "settled on the overhead camera" : $"NOT settled ({offOverhead:0.0} m off it{(brain.IsBlending ? ", still blending" : "")})")}, " +
              $"the brain {(lent ? "on real time" : "NOT on real time")} while Arrange is up, time scale {Time.timeScale:0}");
        yield return Photo("11-arrange-from-first-person");
        PiecesClear(arrange, "11. Arrange from first person");
        // Out: ○ puts the card down, then ○ with nothing in hand leaves.
        for (int press = 0; press < 3 && ArrangeMode.Active; press++)
        {
            arrange.BackNow();
            yield return Frames(2);
        }
        yield return Until(() => !ArrangeMode.Active && RecapUI.Showing, 3f, "...○ leaves Arrange, back on the phone");
        yield return Seconds(1.3f);   // the brain's blend back (0.75 s), on real time
        eye = Vector3.Distance(cam.transform.position, view.EyePoint);
        Check(view.FirstPersonSelected && !brain.IsBlending && eye < .1f && Time.timeScale <= 0f,
              $"...back in first person at Ace's eyes ({eye:0.00} m{(brain.IsBlending ? ", STILL BLENDING" : "")}), the world still held");
        Check(!arrange.BrainOnRealTime && brain.IgnoreTimeScale == realTimeBefore,
              $"...and the brain has its own setting back (Ignore Time Scale {brain.IgnoreTimeScale}, as it was: {realTimeBefore})");
        yield return Photo("12-back-in-first-person");
    }

    // The day moves on: what's left of it (the clock's own countdown), as the HUD and pause labs move it.
    void SetRemaining(DayClock clock, float seconds)
    {
        PropertyInfo left = typeof(DayClock).GetProperty("TimeRemaining", BindingFlags.Instance | BindingFlags.Public);
        left?.GetSetMethod(true)?.Invoke(clock, new object[] { Mathf.Max(0f, seconds) });
        Note($"the clock moved on: {seconds:0.0} s of the day left");
    }

    // N108 (26:05): "It says $641, your cafe, and then it has 12 seats right over it. Like, that needs to change." No two of the
    // Arrange screen's pieces overlap (ArrangeUI.ScreenPieces: the Now card, the money with its receipt, the seats with their
    // "+2", the strip, the controls, the plate), and the seats' words fit their band. The overlaps found, or "" for none.
    string PiecesClear(ArrangeMode arrange, string when, bool check = true)
    {
        ArrangeUI screen = arrange != null ? arrange.Screen : null;
        if (screen == null) { if (check) Check(false, $"{when}: the Arrange screen is up"); return "no screen"; }
        List<KeyValuePair<string, Rect>> pieces = screen.ScreenPieces();
        var found = new List<string>();
        for (int i = 0; i < pieces.Count; i++)
            for (int j = i + 1; j < pieces.Count; j++)
                if (Overlap(pieces[i].Value, pieces[j].Value)) found.Add($"{pieces[i].Key} on {pieces[j].Key}");
        if (!screen.SeatsFit) found.Add($"\"{screen.SeatsText}\" wider than its band");
        string overlaps = string.Join(", ", found);
        if (check)
        {
            Check(found.Count == 0, $"{when}: none of the screen's {pieces.Count} pieces overlap, \"{screen.SeatsText}\" fits its band" +
                                    (found.Count > 0 ? $" (OVERLAPS: {overlaps})" : ""));
            Note($"{when}: " + string.Join("; ", pieces.Select(p => $"{p.Key} {R(p.Value)}")));
        }
        return overlaps;
    }

    // The same, every frame for a while (a purchase: the jar's receipt prints and drops, the seats' "+2" pops and fades); a photo
    // once the receipt shows. One check: no overlap on any frame, and the receipt and the "+2" were both seen.
    IEnumerator WatchPieces(ArrangeMode arrange, float seconds, string when, string photo)
    {
        ArrangeUI screen = arrange.Screen;
        float until = Time.realtimeSinceStartup + seconds;
        string first = "";
        int frames = 0;
        bool receipt = false, pop = false, photographed = false;
        while (Time.realtimeSinceStartup < until)
        {
            string overlaps = PiecesClear(arrange, when, false);
            if (first.Length == 0 && overlaps.Length > 0) first = overlaps;
            frames++;
            if (screen != null)
            {
                bool receiptNow = screen.Jar != null && screen.Jar.ReceiptShowing;
                receipt |= receiptNow;
                pop |= screen.PopShowing;
                if (receiptNow && !photographed)
                {
                    photographed = true;
                    yield return Photo(photo);
                    continue;
                }
            }
            yield return null;
        }
        Check(first.Length == 0 && receipt && pop,
              $"{when}: over {frames} frames none of the pieces overlap ({(first.Length == 0 ? "none" : "FIRST: " + first)}); the receipt " +
              $"{(receipt ? "printed" : "NOT seen")}, the seats' +2 {(pop ? "popped" : "NOT seen")}");
    }

    // 1 Nov 2026 (N108): the plate asked for at a screen point, as the ghost's top asks every frame, keeps out of the money and the
    // Now card. Placed after this frame's Update (Arrange's own placing has run), checked and photographed in the same frame.
    IEnumerator PlateKeptClear(ArrangeUI screen, Vector2 at, string over, string photo)
    {
        yield return null;
        screen.Plate(at, "Too close to where people wait", "Bistro table · 2 seats · $80", "", 0f);
        Rect plate = screen.PlateOnScreen, money = screen.TillOnScreen, now = screen.NowOnScreen;
        bool onScreen = plate.xMin >= 0f && plate.yMin >= 0f && plate.xMax <= Screen.width && plate.yMax <= Screen.height;
        Check(plate.width > 0f && onScreen && !Overlap(plate, money) && !Overlap(plate, now),
              $"2b. the plate asked for over {over} ({at.x:0}, {at.y:0}) keeps out of the money and the Now card: the plate {R(plate)}, " +
              $"the till {R(money)}, the Now card {R(now)}");
        yield return Photo(photo);
    }

    static bool Overlap(Rect a, Rect b) => a.width > 0f && b.width > 0f
        && a.xMin < b.xMax - .5f && a.xMax > b.xMin + .5f && a.yMin < b.yMax - .5f && a.yMax > b.yMin + .5f;
    static string R(Rect r) => $"{r.xMin:0}-{r.xMax:0} x {r.yMin:0}-{r.yMax:0}";

    // ================================================================== the half-finished café's evening (DayShapeCheck)

    /// <summary>
    /// The half-finished café's closing, for DayShapeCheck's Days labs on it (furniture-spec.md §5.5, with his answers of 24 Oct):
    /// the seats the day had (10 / 12 / 14 on Days 1 / 2 / 3: his r1 and the week's model); on Day 1 the Café tile's badge (on
    /// the home and on the Shop's bar: 7 Nov 2026, YOUR CAFÉ's card having left the Shop), Arrange from the tile, and the bistro
    /// placed where the ghost first waits (green, free today, 12 seats, the sheet under it folded); on Day 2 the bay and the
    /// window counter on sale, on Day 3 the communal table and the lounge.
    /// </summary>
    public static IEnumerator AtClosing(int day, Action<bool, string> check, Action<string> note, Func<string, IEnumerator> photo)
    {
        float until = Time.realtimeSinceStartup + 20f;
        while (Time.realtimeSinceStartup < until && !(DayClock.Instance != null && DayClock.Instance.DayOver && RecapUI.Showing)) yield return null;
        RecapUI recap = FindAnyObjectByType<RecapUI>();
        RecapPhone phone = recap != null ? recap.Phone : null;
        CafeLayout layout = CafeLayout.Instance;
        ArrangeMode arrange = ArrangeMode.Instance;
        ShopEconomy till = ShopEconomy.Instance;
        check(phone != null && layout != null && arrange != null && till != null && RecapUI.Showing,
              "the half-finished café's evening: the recap is up (Ace's phone), the café's layout and Arrange are there");
        if (phone == null || layout == null || arrange == null || till == null || layout.Catalogue == null) yield break;
        yield return null;
        int expected = day <= 1 ? 10 : day == 2 ? 12 : 14;
        int lying = layout.Sheets.Count(s => s != null && s.Lying);
        check(layout.AppliedFrom == CafeLayout.Source.SavedLayout && layout.Seats == expected,
              $"the day ran on the half-finished café: {layout.AppliedFrom} (SavedLayout), {layout.Seats} seats ({expected}: his answer r1, and the week's model " +
              $"for Days 2 and 3), {lying} dust sheets still lying");
        FurnitureDefinition Kind(string name) => layout.Catalogue.Find(name);
        if (day >= 2)
        {
            FurnitureDefinition bay = Kind("Banquette bay"), counter = Kind("Window counter"), lounge = Kind("Lounge corner"), communal = Kind("Communal table");
            bool two = layout.ForSale(bay) && layout.ForSale(counter);
            bool three = layout.ForSale(lounge) && layout.ForSale(communal);
            if (day == 2)
                check(two && !three, $"Day 2's closing: the bay and the window counter on sale ({(two ? "yes" : "NO")}); the lounge and the communal table not yet ({(three ? "ON SALE" : "not")})");
            else
                check(two && three, $"Day 3's closing: everything on sale, the communal table and the lounge corner with it ({(three ? "yes" : "NO")})");
            // 7 Nov 2026 (l4 a): the four décor pieces (Furniture 4) on sale from Day 2's closing, with no seats.
            FurnitureDefinition[] decor = { Kind(RugKind), Kind("Plant stand"), Kind(LampKind), Kind("Bookshelf") };
            if (decor.All(k => k != null))
                check(decor.All(k => layout.ForSale(k) && k.seats == 0),
                      $"...the four décor pieces on sale too, no seats: {string.Join(", ", decor.Select(k => $"{k.displayName} ${k.price} {(layout.ForSale(k) ? "on sale" : "NOT on sale")}"))}");
            else note("no décor kinds in the catalogue (Fixit Fidget › Cafe redesign › Furniture 4 not run): their sale day wasn't checked");
            yield break;
        }

        // Day 1: the badge, the card, Arrange from its button, the first table.
        // 2 Nov 2026 (Round 2, his D6: Tonight is a home screen): the first table's "!" is on the home's Café tile now (Arrange, one
        // press from the home); the Shop's "!" is the stock's alone. And the first evening's hop: Franchise and Shop, once, as the
        // money lands (waited for here, before anything leaves the home: leaving first would take it back).
        check(phone.BadgeShowing(RecapPhone.App.Cafe) && phone.BadgeText(RecapPhone.App.Cafe) == "!" && phone.FirstTableBadge
              && phone.DockBadge(RecapPhone.App.Cafe) == "!" && phone.DockTile(RecapPhone.App.Cafe) != null,
              $"Day 1's closing: the home's Café tile says \"{phone.DockBadge(RecapPhone.App.Cafe)}\" (\"!\": the first table waits)");
        until = Time.realtimeSinceStartup + 5f;
        while (Time.realtimeSinceStartup < until && !(phone.Settled && !phone.TakingsCounting)) yield return null;
        check(phone.Bounces == 2, $"...and on the first evening Franchise and Shop hop once as the money lands ({phone.Bounces} hopped; 2)");
        phone.Open(RecapPhone.App.Shop);
        until = Time.realtimeSinceStartup + 5f;
        while (Time.realtimeSinceStartup < until && !(phone.Settled && phone.Current == RecapPhone.App.Shop)) yield return null;
        string shop = phone.ContentText();
        // 7 Nov 2026 (Round 3; his N3 a): YOUR CAFÉ's card ("Place your first table", "10 seats") and its button left the Shop; the
        // Café tile is on the Shop's bar too, its "!" with it, and it opens Arrange (whose Now card says the first table).
        Button button = phone.DockTile(RecapPhone.App.Cafe);
        check(button != null && button.interactable && phone.DockBadge(RecapPhone.App.Cafe) == "!" && !shop.Contains("YOUR CAFÉ")
              && phone.ContentButton("arrange") == null,
              $"...on the Shop too, the Café tile on its bar says \"{phone.DockBadge(RecapPhone.App.Cafe)}\" (\"!\"; " +
              $"{(button == null ? "missing" : button.interactable ? "pressable" : "greyed")}), and no YOUR CAFÉ card");
        yield return photo("90-day1-shop-cafe-tile");
        if (button == null) yield break;
        int money = till.Money;
        button.onClick.Invoke();
        until = Time.realtimeSinceStartup + 3f;
        while (Time.realtimeSinceStartup < until && !ArrangeMode.Active) yield return null;
        check(ArrangeMode.Active, "...the tile opens Arrange");
        if (!ArrangeMode.Active) yield break;
        until = Time.realtimeSinceStartup + ArrangeMode.EaseSeconds + .4f;
        while (Time.realtimeSinceStartup < until) yield return null;
        FurnitureRules.Result first = arrange.Recheck();
        Vector3 at = arrange.GhostPivot;
        PlacedPiece template = arrange.Chosen != null ? FurnitureRules.TemplateOf(arrange.Chosen, arrange.ChosenVariant) : null;
        bool onSheet = template != null && layout.Sheets.Any(s => s != null && s.Lying && FurnitureRules.FoldsSheet(template.ShapeAt(at, arrange.GhostYaw), s.Area));
        check(arrange.Chosen != null && arrange.Chosen.name == BistroKind && first.Fits && onSheet,
              $"...the ghost first waits with the {(arrange.Chosen != null ? arrange.Chosen.displayName : "nothing")} at {P(at)} turned {arrange.GhostYaw:0}°: {first}, " +
              $"{(onSheet ? "on a dust sheet" : "NOT on a sheet")} (the rules' twin: (-4.75, 10.00) turned 90°, on the west banquette's north sheet)");   // 26 Oct 2026 (Mac run fix): a43 moved it from 10.25
        yield return photo("91-day1-first-ghost");
        // 26 Oct 2026 (Mac run fix): how many sheets this first table folds is the rules' own answer for where the ghost waits
        // (on his Mac, (-4.75, 10.00) turned folds the west banquette's two sheets: 5 -> 3), not a fixed one.
        int folds = template != null ? layout.Sheets.Count(s => s != null && s.Lying && FurnitureRules.FoldsSheet(template.ShapeAt(at, arrange.GhostYaw), s.Area)) : 0;
        // 26 Oct 2026 (Days and first table): the first table is free today, and its card and plate say so with the price struck.
        FurnitureDefinition bistroKind = Kind(BistroKind), squareKind = Kind(SquareKind), plantKind = Kind("Plant");
        string cardsBefore = arrange.Screen != null ? arrange.Screen.CardsLine : "";
        string plateBefore = arrange.Screen != null ? arrange.Screen.PlateLine : "";
        string freeCard = bistroKind != null ? $"{bistroKind.displayName} ${bistroKind.price} {FurnitureRules.FreeWords}" : "?";
        check(bistroKind != null && squareKind != null && FurnitureRules.PriceToday(bistroKind) == 0 && FurnitureRules.PriceToday(squareKind) == 0
              && (plantKind == null || FurnitureRules.PriceToday(plantKind) == plantKind.price)
              && cardsBefore.Contains(freeCard) && plateBefore.Contains($"<s>${bistroKind.price}</s> {FurnitureRules.FreeWords}"),
              $"...Day 1's first table is free: the bistro ${FurnitureRules.PriceToday(bistroKind)} and the square ${FurnitureRules.PriceToday(squareKind)} today " +
              $"(the plant ${(plantKind != null ? FurnitureRules.PriceToday(plantKind) : -1)}); the strip {(cardsBefore.Contains(freeCard) ? "shows" : "does NOT show")} \"{freeCard}\" " +
              $"and the plate {(plateBefore.Contains(FurnitureRules.FreeWords) ? "says" : "does NOT say")} it, the price struck (\"{plateBefore}\")");
        if (bistroKind == null || squareKind == null) yield break;
        bool placed = first.Fits && arrange.PlaceNow();
        until = Time.realtimeSinceStartup + .5f;
        while (Time.realtimeSinceStartup < until) yield return null;   // the sheet folds in real time
        int lyingAfter = layout.Sheets.Count(s => s != null && s.Lying);
        check(placed && till.Money == money && layout.Seats == 12 && folds >= 1 && lyingAfter == lying - folds,
              $"...placed there for $0: the till ${money} -> ${till.Money} (${money}), seats 10 -> {layout.Seats} (12), the sheets under it folded ({lying} -> {lyingAfter} lying; the rules say {folds})");
        PlacedPiece free = layout.Pieces.LastOrDefault(p => p != null && !p.FromScene && p.Kind == bistroKind);
        yield return null;
        string cardsAfter = arrange.Screen != null ? arrange.Screen.CardsLine : "";
        check(free != null && layout.WasFree(free) && layout.SellBackOf(free) == 0 && layout.TableBought
              && FurnitureRules.PriceToday(bistroKind) == bistroKind.price && FurnitureRules.PriceToday(squareKind) == squareKind.price
              && !cardsAfter.Contains(FurnitureRules.FreeWords) && cardsAfter.Contains($"{bistroKind.displayName} ${bistroKind.price}"),
              $"...then the next table is full price: the bistro ${FurnitureRules.PriceToday(bistroKind)} ({bistroKind.price}), the square ${FurnitureRules.PriceToday(squareKind)} ({squareKind.price}), " +
              $"no \"{FurnitureRules.FreeWords}\" on the strip; the free one sells back for ${(free != null ? layout.SellBackOf(free) : -1)} ($0, never ${bistroKind.SellBack})");
        if (arrange.Screen != null) note("Day 1's first table, the Now card: " + arrange.Screen.NowTitle + " / " + arrange.Screen.NowLine);
        yield return photo("92-day1-first-table");
        // 26 Oct 2026 (Days and first table): sold back, the free table gives $0; placed again where it was, it is still $0.
        if (free != null)
        {
            Vector3 freeAt = free.Pivot;
            float freeYaw = free.Yaw;
            int before = till.Money;
            bool sold = layout.Sell(free);
            yield return null;
            int afterSale = till.Money;
            PlacedPiece again = sold ? layout.Buy(bistroKind, freeAt, freeYaw) : null;
            yield return null;
            check(sold && afterSale == before && again != null && till.Money == before && layout.Seats == 12 && layout.WasFree(again),
                  $"...sold back it gives $0 (the till ${before} -> ${afterSale}), and placed again where it was it is still free " +
                  $"(the till ${till.Money}, seats {layout.Seats} (12); {(again != null ? "placed" : layout.LastResult.ToString())})");
        }
        arrange.BackNow();
        until = Time.realtimeSinceStartup + 3f;
        while (Time.realtimeSinceStartup < until && ArrangeMode.Active) yield return null;
        check(!ArrangeMode.Active && RecapUI.Showing && !phone.FirstTableBadge && phone.Current == RecapPhone.App.Shop,
              $"...○ leaves Arrange, back on the phone's Shop, where it was opened from (on {phone.Current}); the badge's first table is done");
    }

    /// <summary>
    /// 7 Nov 2026 (Round 4 F: D2 A, "Day 3 with a crowded layout, 0 storm-outs"): the crowded café's closing, for DayShapeCheck's
    /// Day 3 on it (FurnitureLabMenus): the day ran on today's café and the six crammed bistros (a saved layout, 40 seats, 23
    /// pieces, both guards whole: every place reached, every place served).
    /// </summary>
    public static IEnumerator Crowded(int day, Action<bool, string> check, Action<string> note, Func<string, IEnumerator> photo)
    {
        CafeLayout layout = CafeLayout.Instance;
        if (layout == null) { check(false, "the crowded café: the café's layout is there"); yield break; }
        List<PlacedPiece> on = layout.Pieces.Where(p => p != null && p.On).ToList();
        int bistros = on.Count(p => !p.FromScene && p.Kind != null && p.Kind.name == BistroKind);
        FurnitureRules.Result whole = layout.Map != null ? FurnitureRules.CheckWholeLayout(layout.Map, on) : default;
        check(layout.AppliedFrom == CafeLayout.Source.SavedLayout && layout.Seats == 40 && on.Count == 23 && bistros == Cram.Length
              && whole.Green && whole.reached == whole.places && whole.served == whole.servedOf,
              $"Day {day} ran on the crowded café: {layout.AppliedFrom} (SavedLayout), {layout.Seats} seats (40), {on.Count} pieces (23: today's 17 and " +
              $"{bistros} crammed bistros); both guards {whole} ({whole.reached} of {whole.places} reached, {whole.served} of {whole.servedOf} served)");
        yield return photo("93-crowded-cafe-at-closing");
    }

    // ================================================================== helpers

    // The new piece in hand turned to this many degrees (TurnNow an eighth at a time since 7 Nov 2026; a card keeps the turn it
    // last had).
    IEnumerator Face(ArrangeMode arrange, float yaw)
    {
        yield return Frames(2);
        arrange.Recheck();
        for (int i = 0; i < 8 && Mathf.Abs(Mathf.DeltaAngle(arrange.GhostYaw, yaw)) > .5f; i++)
        {
            arrange.TurnNow();
            yield return Frames(1);
            arrange.Recheck();
        }
        yield return Frames(1);
    }

    IEnumerator PointAt(ArrangeMode arrange, PlacedPiece piece)
    {
        if (piece != null) arrange.CursorTo(piece.Pivot);
        yield return Frames(3);
    }

    // 7 Nov 2026: the frame's mean light (Rec. 709 luma of the whole screen, every 7th pixel), into measured.
    float measured;
    IEnumerator MeasureLight()
    {
        yield return new WaitForEndOfFrame();
        Texture2D shot = ScreenCapture.CaptureScreenshotAsTexture();
        Color32[] px = shot.GetPixels32();
        double sum = 0;
        int n = 0;
        for (int i = 0; i < px.Length; i += 7, n++) sum += .2126 * px[i].r + .7152 * px[i].g + .0722 * px[i].b;
        measured = n > 0 ? (float)(sum / n / 255.0) : 0f;
        Destroy(shot);
    }

    // 7 Nov 2026: the flash's light sampled over a little more than one blink (ArrangeGhost.FlashHz 2.5: 0.4 s), into flashLow,
    // flashHigh and flashRange.
    float flashLow, flashHigh, flashRange;
    IEnumerator MeasureFlash(ArrangeGhost world)
    {
        flashLow = 1f;
        flashHigh = 0f;
        float until = Time.realtimeSinceStartup + .5f;
        while (Time.realtimeSinceStartup < until)
        {
            float f = world != null ? world.FlashLevel : 0f;
            flashLow = Mathf.Min(flashLow, f);
            flashHigh = Mathf.Max(flashHigh, f);
            yield return null;
        }
        flashRange = flashHigh - flashLow;
    }

    static PlacedPieceData DataOf(PlacedPiece p) => new PlacedPieceData
    {
        id = p.Id,
        kind = p.Kind != null ? p.Kind.name : "",
        x = p.Pivot.x,
        z = p.Pivot.z,
        yaw = p.Yaw,
        tier = p.Tier,
        variant = p.Variant,
    };

    static SaveData ReadLabSave()
    {
        try { return SaveCheckpointStorage.Read(Path.Combine(Application.persistentDataPath, CafeLab.SaveFileName)); }
        catch (Exception) { return null; }
    }

    static DateTime PlaytestSaveTime()
    {
        string path = Path.Combine(Application.persistentDataPath, PlaytestSaveName);
        return File.Exists(path) ? File.GetLastWriteTimeUtc(path) : DateTime.MinValue;
    }

    static int CutawayCandidates()
    {
        FieldInfo field = typeof(CutawayWall).GetField("candidates", BindingFlags.Static | BindingFlags.NonPublic);
        return field != null && field.GetValue(null) is MeshRenderer[] found ? found.Length : -1;
    }

    static bool Near(Vector3 a, Vector3 b) => new Vector2(a.x - b.x, a.z - b.z).magnitude < .002f;
    static string P(Vector3 p) => $"({p.x:0.00}, {p.z:0.00})";
    static string Seen(string text, string what) => text.Contains(what) ? "shown" : "MISSING";
    static string Plain(string rich) => Regex.Replace(rich ?? "", "<[^>]+>", "").Replace("\n", " / ");
}
