using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using TMPro;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UI;

// ---------------------------------------------------------------------------
// THE DRINKS MACHINE'S BUTTONS: A PLAY CHECK, 26 Oct 2026 (Drink buttons); 2 Nov 2026 (Round 1, his D3)
//
// Fixit Fidget > Drinks > Lab - The machine's buttons (drives itself). A fresh Day 1 in the lab (the lab's own save, never
// his), the café's own arrivals stopped, a virtual gamepad.
//
// 2 Nov 2026. His playtest of 1 Nov: "the players don't know what's coffee, and I kind of have to match it based off the
// logo, which takes some time" (N025); "The logos are very bad" (N082); "Hot chocolate, which one's that? See, I have to
// really look" (N139); the ticket "one big white Priya icon and then ... a small little coffee logo" (N151). The 26 Oct lab
// passed 105 of 105 and he still couldn't tell the drinks apart: it checked that the six pictures were six MESHES, never that
// they LOOKED different, nor that the cap showed the ticket's picture, and it never looked at the ticket. His pick (D3): "One
// picture per drink on the ticket, bubble and cap; its own shape and colour; the word under the cap; bigger ticket icons."
// So this lab now checks what a player matches, in pixels:
//   1. ONE PICTURE. For each drink, its ticket's picture (the icon sheet's drink_*, as the ticket and the speech bubble draw
//      it: JobTicket.DrinkIconName, CustomerBrain.OrderIcon) and its cap's picture (DB2_Picture_<Name> rendered alone,
//      straight on, orthographic) are cut to their silhouettes and compared on a 64 x 64 grid, each cropped to its own box:
//      the same drawing overlaps SameDrawing (0.85) or more; each icon's closest cap is its own.
//   2. SIX SHAPES. No two drinks' silhouettes overlap more than Different (0.72), icons or caps (built: at most 0.63; the
//      26 Oct set's confused pairs were 0.76, 0.75 and 0.86). And SIX COLOURS: each drink's own cap colour (its BF_ material)
//      is at least ColourShare (15 %) of its icon, more than any other cap's colour.
//   3. THE WORD UNDER THE CAP, at the close-up (E from the overhead, as a player opens it) and in first person at the stand
//      point: each name (Coffee, Tea, Cocoa, Espresso, Americano, Latte; the rail's TextMesh Pro, Buttons 2) is on the
//      screen once, NamePx (22) px to the em or more at 1080p, NameContrast (4.5:1) or more against the rail as photographed
//      (the review screen's own measures), and under its own cap: its middle inside the cap's width, its top under the cap's
//      bottom, its own cap the nearest.
//   4. BIGGER TICKET ICONS: stand-in customers' dockets, three wide, then six narrow (one a drink): each docket shows its
//      drink's picture, TicketIconPx (40) px tall or more at 1080p (44 built; it was 36, the cup in it about 29), inside its
//      docket, never over its words. The rail's one row and its ring are the HUD lab's.
// And, as on 26 Oct: the new cap and its picture are under every paddle (Buttons 1's put away, no printed word on a paddle),
// each cap at least 80 px tall from the counter, each button aimed at and pressed: the cap sinks 8 mm or more while it pours
// and comes back, the line names the drink. A cup-less pour is HELD until it pours (Round 1's D16 makes it a hold; a hold
// is a press where it isn't). The cup's way through the machine is the Stations lab's (Builder A's: Round 1 changes it).
// 2 Nov 2026 (fix round 2). Its first run on his Mac (1 Nov 20:16) stopped at the parts: Buttons 2 had failed two of its own
// checks and undone itself, so there was no cap, no picture and no rail (7 of 15). Nothing after the parts had ever run, so
// it was read again against the merged code: a picture is measured by its longer side (Tea's is wide); the cap's render is
// checked before it is compared; the tickets wait for the rail to settle, with the café emptied first.
// Photos and report.txt (and silhouettes.png: each drink's icon beside its cap, as compared) go to
// Logs/Drinks/drink-buttons-<time>/. Nothing is saved.
// Last line: "[Drink buttons] All N checks passed." or "[Drink buttons] N of M checks FAILED. <folder>".
// ---------------------------------------------------------------------------
public sealed class DrinkButtonsCheck : PlayLab
{
    public const string PendingKey = "FixitFidget.DrinkButtons.Check";
    const float CapPx = 80f, PicturePx = 42f, WordPx = 26f, Press = .008f;
    /// <summary>The names under the caps, at the close-up and in first person at 1080p: an em this tall (the HUD's smallest words).</summary>
    public const float NamePx = 22f;
    /// <summary>... and this contrast against the rail (WCAG AA).</summary>
    public const float NameContrast = 4.5f;
    /// <summary>A ticket's picture and its cap's: one drawing when their silhouettes overlap this much or more.</summary>
    public const float SameDrawing = .85f;
    /// <summary>Two drinks' silhouettes: told apart when they overlap this much or less.</summary>
    public const float Different = .72f;
    /// <summary>A pixel is the cap's colour within this distance (RGB, 0-1); the cap's colour is this share of its icon at least.</summary>
    public const float ColourNear = .12f, ColourShare = .15f;
    /// <summary>A drink's picture on a docket, at 1080p.</summary>
    public const float TicketIconPx = 40f;
    /// <summary>Where Buttons 2 puts the rail and the six words, under the dispenser's root (DrinkButtonsSteps.NamesHolder).</summary>
    public const string NamesHolder = "Drink names (Buttons 2)";
    const int Grid = 64, CapPixels = 160, SilhouetteLayer = 31;

    // The word under each drink's cap (Tools/UI/drink_pictures.py DRINKS: the shortest word nobody can misread), by the
    // drink's own name.
    static readonly Dictionary<string, string> Words = new Dictionary<string, string>
    {
        { "Coffee", "Coffee" }, { "Tea", "Tea" }, { "Hot Chocolate", "Cocoa" }, { "Espresso", "Espresso" },
        { "Americano", "Americano" }, { "Latte", "Latte" },
    };

    protected override string Title => "The machine's buttons - play check: the pictures, the names, the tickets";
    protected override string Tag => "[Drink buttons]";

#if UNITY_EDITOR
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void StartFromTheEditor()
    {
        if (PlayerPrefs.GetInt(PendingKey, 0) == 0) return;
        PlayerPrefs.DeleteKey(PendingKey);
        PlayerPrefs.Save();
        if (!CafeLab.Active)
        {
            Debug.LogWarning("[Drink buttons] The check was asked for outside a lab session; it only runs in the lab.");
            return;
        }
        var go = new GameObject("Drink buttons check (this Play session only)");
        var check = go.AddComponent<DrinkButtonsCheck>();
        check.folder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Logs", "Drinks",
            $"drink-buttons-{DateTime.Now:yyyy-MM-dd_HHmmss}"));
    }
#endif

    sealed class Button
    {
        public BeverageSlot slot;
        public BeverageControl control;
        public BeveragePaddleMotion motion;
        public Renderer cap, picture;
        public TextMeshPro name;
        public string Drink => slot.drink.drinkName;
        public string Word => Words.TryGetValue(slot.drink.drinkName, out string w) ? w : slot.drink.drinkName;
    }

    PlayerMovement movement;
    PlayerInteractor interactor;
    CafeViewMode view;
    CustomerSpawner spawner;
    TicketRailUI rail;
    GameObject fixture;
    bool spawnerWas = true, aimWas, aimTaken, firstPersonWas;
    readonly List<BeverageSlot> pouring = new List<BeverageSlot>();
    readonly List<CustomerBrain> standIns = new List<CustomerBrain>();

    protected override IEnumerator Run()
    {
        yield return Until(() => DayClock.Instance != null && !DayClock.Instance.DayOver && DayClock.Instance.IsOpen && Camera.main != null,
            30f, "the lab's day is open");
        if (!lastWait) yield break;
        movement = FindAnyObjectByType<PlayerMovement>();
        interactor = movement != null ? movement.GetComponent<PlayerInteractor>() : null;
        view = movement != null ? movement.GetComponent<CafeViewMode>() : null;
        spawner = FindAnyObjectByType<CustomerSpawner>();
        Check(movement != null && interactor != null && view != null, "Ace (his walking, reach and view) is in the scene");
        if (interactor == null || view == null) yield break;
        StationInteractable drinks = interactor.DrinksStation;
        Check(drinks != null && drinks.StandPoint != null, "the interactor knows the dispenser and its stand point");
        if (drinks == null || drinks.StandPoint == null) yield break;
        firstPersonWas = view.FirstPersonSelected;

        // The café's own arrivals stop: nobody walks into the photos or calls Ace away.
        if (spawner != null) { spawnerWas = spawner.enabled; spawner.enabled = false; }
        foreach (CustomerBrain c in FindObjectsByType<CustomerBrain>(FindObjectsInactive.Exclude)) Destroy(c.gameObject);
        aimWas = AimAssist.Enabled;
        aimTaken = true;
        AimAssist.Enabled = true;
        PlugInPad("Drink buttons check pad");
        yield return Frames(4);
        if (!view.FirstPersonSelected) view.SetFirstPerson(true);
        yield return Seconds(1.2f);
        Check(view.FirstPersonSelected, "the view is first person");

        // ---------- the machine's parts (Buttons 2) ----------
        var slots = drinks.GetComponentsInChildren<BeverageSlot>().Where(s => s.drink != null).ToList();
        var motions = drinks.GetComponentsInChildren<BeveragePaddleMotion>(true).ToList();
        Check(slots.Count == 6 && motions.Count == 6, $"the dispenser has six drinks and six paddles ({slots.Count}, {motions.Count})");
        Transform holder = drinks.transform.Find(NamesHolder);
        Check(holder != null && holder.gameObject.activeInHierarchy, $"the names' rail is on the machine ('{NamesHolder}': Fixit Fidget › Drinks › Buttons 2)");
        var buttons = new List<Button>();
        foreach (BeverageSlot slot in slots)
        {
            var b = new Button { slot = slot };
            b.control = slot.GetComponentsInChildren<BeverageControl>().FirstOrDefault(c => c.dispenseButton);
            b.motion = motions.FirstOrDefault(m => m.slot == slot);
            b.cap = b.motion != null ? Part(b.motion.transform, "DB2_Cap_") : null;
            b.picture = b.motion != null ? Part(b.motion.transform, "DB2_Picture_") : null;
            Check(b.control != null && b.motion != null && b.cap != null && b.picture != null,
                $"{b.Drink}: its hit box, its paddle, the cap and the picture are there " +
                $"({(b.control != null ? "hit box" : "NO hit box")}, {(b.motion != null ? "paddle" : "NO paddle")}, {(b.cap != null ? b.cap.name : "NO cap")}, {(b.picture != null ? b.picture.name : "NO picture")})");
            if (b.control == null || b.motion == null || b.cap == null || b.picture == null) continue;
            var printed = b.motion.GetComponentsInChildren<TMP_Text>(false).ToList();
            Check(printed.Count == 0, $"{b.Drink}: no printed word is left on the button ({printed.Count}; its name is under it)");
            var old = b.motion.GetComponent<MeshRenderer>();
            Check(old == null || !old.enabled, $"{b.Drink}: the old tile is hidden");
            Check(Part(b.motion.transform, "DB_Cap_") == null, $"{b.Drink}: Buttons 1's cap is put away");
            string want = "Name - " + b.Drink;
            b.name = holder != null ? holder.GetComponentsInChildren<TextMeshPro>(false).FirstOrDefault(t => t.name == want) : null;
            Check(b.name != null && b.name.text == b.Word, $"{b.Drink}: its name under the cap reads \"{(b.name != null ? b.name.text : "nothing")}\" (\"{b.Word}\")");
            buttons.Add(b);
        }
        Transform root = drinks.transform;
        if (buttons.Count == 6)
        {
            var colours = buttons.Select(b => b.cap.sharedMaterial != null ? b.cap.sharedMaterial.name : "none").ToList();
            Check(colours.Distinct().Count() == 6 && !colours.Contains("none"), "the six caps are six different colours (" + string.Join(", ", colours) + ")");
        }

        // ---------- 1 and 2: one picture per drink, six shapes, six colours (in pixels) ----------
        if (buttons.Count == 6) Pictures(buttons, root);

        // ---------- at the machine, first person ----------
        Transform stand = drinks.StandPoint;
        PutAce(stand.position, stand.eulerAngles.y);
        yield return Frames(4);
        Check(!interactor.IsAtStation, "in first person nothing is stepped up to at the dispenser");
        BeverageStation line = drinks.GetComponent<BeverageStation>();

        // The whole machine from the counter (the Stations lab's own framing: the middle of every control), and the names.
        Bounds face = new Bounds(Point(buttons.Count > 0 ? buttons[0].control : (Component)drinks), Vector3.zero);
        foreach (BeverageControl c in drinks.GetComponentsInChildren<BeverageControl>()) face.Encapsulate(Point(c));
        yield return LookAt(face.center);
        yield return Photo("0-the-whole-machine-from-the-counter");
        yield return NamesInPhoto("0-the-whole-machine-from-the-counter", "first person", buttons);
        foreach (Button b in buttons)
            Check(ScreenHeight(b.cap) >= CapPx * .85f, $"{b.Drink}: from the counter its cap is {ScreenHeight(b.cap):0} px tall at 1080p ({CapPx * .85f:0} at least, all six in one view)");

        // Each button: aimed at, at rest; held (a cup-less pour is a hold since Round 1), pressed and pouring; let go.
        int n = 0;
        foreach (Button b in buttons)
        {
            n++;
            string label = $"{n}-{b.Drink.ToLowerInvariant().Replace(" ", "-")}";
            yield return LookAt(Point(b.control));
            yield return Until(() => interactor.Focused == b.control, 2f, $"{b.Drink}: the crosshair is on its button");
            yield return Frames(2);
            // The picture by its longer side (2 Nov 2026, fix round 2): 26 Oct's pictures were all tall cups, so their height
            // was their size; Tea's teacup is wide and low (68 x 41 mm), as big a picture by its width. The ticket's icon box is
            // the same: the drawing's longer side fills it.
            Check(ScreenHeight(b.cap) >= CapPx && ScreenLonger(b.picture) >= PicturePx,
                $"{b.Drink}: aimed at, the cap is {ScreenHeight(b.cap):0} px tall and its picture {ScreenLonger(b.picture):0} px across its longer side at 1080p ({CapPx:0} and {PicturePx:0} at least)");
            if (line != null)
            {
                string plain = RecapPhone.Plain(line.ActionText);
                Check(plain.Contains(b.Drink), $"{b.Drink}: the button's line names it: \"{plain}\"");
            }
            Vector3 rest = b.motion.transform.localPosition;
            yield return Photo(label + "-1-at-rest");
            yield return WordsInPhoto(label + "-1-at-rest", b.Drink);

            int beans = ShopInventory.Instance != null ? ShopInventory.Instance.Beans : -1;
            PadHold(new GamepadState().WithButton(GamepadButton.South));
            yield return Until(() => b.slot.IsPouring, 3f, $"{b.Drink}: A held on its button starts the pour, no cup under it (beans before: {beans})");
            PadRelease();
            if (!b.slot.IsPouring) continue;
            pouring.Add(b.slot);
            yield return Seconds(.35f);   // BeveragePaddleMotion reaches the bottom of its travel in about a ninth of a second
            float sunk = Vector3.Distance(b.motion.transform.localPosition, rest) * b.motion.transform.parent.lossyScale.x;
            Check(sunk >= Press, $"{b.Drink}: pressed, the cap sinks {sunk * 1000:0.0} mm ({Press * 1000:0} at least; 9 built)");
            if (line != null)
                Check(line.RingShowing && line.ActionText == "Pouring " + b.Drink, $"{b.Drink}: pouring, the line says \"{line.ActionText}\" with the gold ring ({line.RingFill:P0})");
            yield return Photo(label + "-2-pressed-and-pouring");
            yield return WordsInPhoto(label + "-2-pressed-and-pouring", b.Drink);
            // The lab's hand stops the pour (no cup: nothing to strand; the beans were spent at the press), the cap comes back.
            b.slot.CancelForDayClose();
            pouring.Remove(b.slot);
            yield return Until(() => Vector3.Distance(b.motion.transform.localPosition, rest) * b.motion.transform.parent.lossyScale.x < .001f, 1.5f,
                $"{b.Drink}: let go, the cap comes back to rest");
        }

        // ---------- 3: the names at the close-up (E from the overhead, as a player opens it) ----------
        view.SetFirstPerson(false);
        yield return AfterBlend();
        PutAce(stand.position, stand.eulerAngles.y);
        yield return Frames(4);
        interactor.EnterStation(drinks);
        yield return AfterBlend();
        Check(interactor.IsAtStation && interactor.CurrentStation == drinks, "E beside the dispenser opens its close-up (the check's hand)");
        if (interactor.IsAtStation)
        {
            yield return Frames(3);
            yield return Photo("7-the-close-up-and-the-names");
            yield return NamesInPhoto("7-the-close-up-and-the-names", "the close-up", buttons);
            interactor.ExitStation();
            yield return AfterBlend();
        }
        view.SetFirstPerson(true);
        yield return AfterBlend();

        // ---------- 4: bigger ticket icons ----------
        if (buttons.Count == 6) yield return Tickets(buttons);

        // ---------- 5: freedom at the machine, first person (Round 3, his N1 a; the behaviour, not the labels) ----------
        if (buttons.Count == 6) yield return Freedom(drinks, buttons, line);
    }

    protected override void Restore()
    {
        PadRelease();
        foreach (BeverageSlot slot in pouring) if (slot != null) slot.CancelForDayClose();
        pouring.Clear();
        ClearStandIns();
        if (fixture != null) Destroy(fixture);
        if (interactor != null && interactor.IsAtStation) interactor.ExitStation();
        if (view != null && view.FirstPersonSelected != firstPersonWas) view.SetFirstPerson(firstPersonWas);
        if (aimTaken) AimAssist.Enabled = aimWas;
        if (spawner != null) spawner.enabled = spawnerWas;
    }

    // ---------- 5: freedom at the machine, first person (Round 3, 6 Nov 2026; his pick N1 a) ----------
    //
    // His Day 2 in first person, at Grace's latte: "For some reason, it only highlighted [Latte], so I wanted to test something. And I
    // wanted to grab..." (a second cup: his a2), and ✕ poured her Latte instead; on Day 1: "I can't press another cup and get something
    // else... I want players to make mistakes so that they reuse or they have to get more cups". The aim help lab plays the rules
    // from above (with a customer, the wrong drink refused); this is his first-person view on a pad, at the stand point, nobody in:
    //   * ✕ on the stack takes a cup, and the crosshair still on it, "Take another cup": ✕ again takes a SECOND, nothing ordered;
    //   * both hands full: "Hold to put the cup back" on the stack, and a hold puts THE SPARE BACK (the machine's cups back by one);
    //   * the selection STARTS on the nozzle nearest the crosshair; the crosshair on each cap in turn SELECTS IT ("Pour Coffee"...,
    //     the cap lit: until 6 Nov a pad's aim never did); the D-pad still steps from there;
    //   * ✕ pours what the crosshair chose; the drink nobody ordered says so ("Nobody's waiting for it: pour it away"), and the
    //     return pours it away on a hold (the holds stay);
    //   * empty hands, a paddle with no cup under it: the line asks for a hold, a TAP POURS NOTHING, and a hold pours onto the tray
    //     (his D16 A, "a hold to pour with no cup"; the lock: the machine dispenses with no cup). Fix round 4 (7 Nov 2026): the Aim
    //     help lab's second run on his Mac read a tap pour from above, with two empty cups in hand from a slip of its own; this is the
    //     same lock in his other view, from hands that are empty and said to be.
    IEnumerator Freedom(StationInteractable drinks, List<Button> buttons, BeverageStation line)
    {
        PlayerCarry carry = movement != null ? movement.GetComponent<PlayerCarry>() : null;
        NozzleSelection nozzles = interactor.Nozzles;
        DispenserFrameCheck.Face face = DispenserFrameCheck.Face.Of(drinks);
        ShopInventory stock = ShopInventory.Instance;
        bool whole = carry != null && nozzles != null && nozzles.Slots.Count == 6 && face.stack != null && face.basin != null && stock != null && line != null;
        Check(whole, "freedom, first person: Ace's hands, the nozzle selection over six nozzles, the cup stack, the return and the machine's line are there");
        if (!whole) yield break;
        if (!view.FirstPersonSelected) { view.SetFirstPerson(true); yield return AfterBlend(); }
        if (interactor.IsAtStation) { interactor.ExitStation(); yield return AfterBlend(); }
        Transform stand = drinks.StandPoint;
        PutAce(stand.position, stand.eulerAngles.y);
        yield return Frames(4);
        Check(carry.Count == 0, $"first person at the stand point, nothing in hand ({(carry.Count == 0 ? "empty" : carry.Summary)})");
        if (carry.Count != 0) yield break;
        int cupsBefore = stock.MachineCups;

        // A cup, then a second with nothing ordered (his a2).
        yield return LookAt(Point(face.stack));
        yield return Until(() => interactor.Focused == face.stack, 2f, "first person: the crosshair on the cup stack");
        yield return PadPress(GamepadButton.South);
        yield return Until(() => carry.Count == 1, 2f, "✕ on the stack takes a cup");
        yield return Frames(3);
        BeverageSlot nearest = NearestNozzle(nozzles);
        Check(interactor.Focused == face.stack && interactor.SelectingNozzle && nozzles.Selected == nearest
              && line.ActionText == ControlHints.Interact + "  Take another cup",
            $"a cup in hand, the crosshair still on the stack: \"{RecapPhone.Plain(line.ActionText)}\"; the selection is on, on the nozzle nearest " +
            $"the crosshair ({Drink(nozzles.Selected)}; nearest {Drink(nearest)})");
        yield return PadPress(GamepadButton.South);
        yield return Until(() => carry.Count == 2, 2f, "✕ again takes a second cup, nothing ordered (until 6 Nov the stack refused it and ✕ poured)");
        yield return Frames(3);
        yield return Photo("10-first-person-a-second-cup");

        // Both hands full: the spare goes back on the stack, on a hold.
        Check(interactor.Focused == face.stack && face.stack.NeedsHold && line.ActionText == ControlHints.Interact + "  " + BeverageStation.HoldPutBackWords,
            $"both hands full, the crosshair on the stack: \"{RecapPhone.Plain(line.ActionText)}\"");
        PadHold(new GamepadState().WithButton(GamepadButton.South));
        yield return Seconds(PlayerInteractor.HoldSeconds + .4f);
        PadRelease();
        yield return Frames(3);
        Check(carry.Count == 1 && stock.MachineCups == cupsBefore - 1,
            $"a hold on the stack puts the spare back (in hand: {(carry.Count == 0 ? "nothing" : carry.Summary)}; the machine has {stock.MachineCups} cups, {cupsBefore - 1} wanted)");
        if (carry.Count != 1) yield break;

        // The crosshair on each cap in turn selects it, the line naming it and the cap lit.
        foreach (Button b in buttons)
        {
            yield return LookAt(Point(b.control));
            yield return Await(() => nozzles.Selected == b.slot && interactor.Focused == nozzles, 2f);
            Check(lastWait && line.ActionText == ControlHints.Interact + "  Pour " + b.Drink && nozzles.Glowing,
                $"first person, a cup in hand, the crosshair on {b.Drink}'s cap selects it: selected {Drink(nozzles.Selected)}, \"{RecapPhone.Plain(line.ActionText)}\", " +
                $"the cap {(nozzles.Glowing ? "lit" : "NOT lit")}");
        }
        yield return Photo("11-first-person-the-crosshair-chose-a-cap");

        // The D-pad still steps, from the cap the crosshair chose: one toward the middle (the view glides along, the help on).
        int at = nozzles.Index, toward = at >= 3 ? -1 : 1;
        yield return PadPress(toward > 0 ? GamepadButton.DpadRight : GamepadButton.DpadLeft);
        yield return Await(() => !view.Aim.Gliding, 1.5f);
        yield return Frames(3);
        Check(nozzles.Index == at + toward && line.ActionText == ControlHints.Interact + "  Pour " + Drink(nozzles.Selected),
            $"the D-pad still steps: {(toward > 0 ? "right" : "left")} from {Drink(nozzles.Slots[at])} to {Drink(nozzles.Selected)}, \"{RecapPhone.Plain(line.ActionText)}\"");

        // ✕ pours what the crosshair chose (Coffee, the quickest); nobody ordered it, and the machine says so.
        Button coffee = buttons.FirstOrDefault(b => b.Drink == "Coffee") ?? buttons[0];
        DrinkJob cup = carry.GetItem(0) as DrinkJob;
        yield return LookAt(Point(coffee.control));
        yield return Await(() => nozzles.Selected == coffee.slot, 2f);
        int beansBefore = stock.MachineBeans;
        yield return PadPress(GamepadButton.South);
        yield return Until(() => coffee.slot.IsPouring && coffee.slot.Cup == cup, 2f, $"✕ puts the cup under {coffee.Drink}, the nozzle the crosshair chose, and pours");
        if (coffee.slot.IsPouring) pouring.Add(coffee.slot);
        yield return Until(() => !coffee.slot.IsPouring && cup != null && !cup.IsEmpty, coffee.slot.drink.brewSeconds * 1.6f + 6f, $"the {coffee.Drink} is poured");
        pouring.Remove(coffee.slot);
        yield return Frames(3);
        yield return PadPress(GamepadButton.South);
        yield return Until(() => cup != null && carry.Contains(cup) && !cup.IsEmpty, 2f, $"✕ takes the {coffee.Drink}");
        yield return Frames(3);
        Check(RecapPhone.Plain(line.ActionText).Contains("Nobody's waiting for it"),
            $"the {coffee.Drink} in hand, nobody ordered one: \"{RecapPhone.Plain(line.ActionText)}\"");
        yield return Photo("12-first-person-a-drink-for-nobody");

        // The return pours it away, on a hold (the holds stay); the beans stay spent.
        yield return LookAt(Point(face.basin));
        yield return Until(() => interactor.Focused == face.basin, 2f, "the crosshair on the cup return");
        Check(face.basin.NeedsHold && line.ActionText == ControlHints.Interact + "  " + BeverageStation.HoldPourAwayWords(coffee.Drink),
            $"on the return with the {coffee.Drink}: \"{RecapPhone.Plain(line.ActionText)}\"");
        PadHold(new GamepadState().WithButton(GamepadButton.South));
        yield return Seconds(PlayerInteractor.HoldSeconds + .4f);
        PadRelease();
        yield return Frames(3);
        Check(carry.Count == 0 && stock.MachineBeans == beansBefore - coffee.slot.drink.beansCost,
            $"a hold pours it away (in hand: {(carry.Count == 0 ? "nothing" : carry.Summary)}; beans {stock.MachineBeans}, {beansBefore - coffee.slot.drink.beansCost} wanted)");
        if (carry.Count != 0) yield break;

        // Empty hands on the paddle (his D16 A): a tap pours nothing, a hold pours with no cup, onto the tray. With an empty cup in
        // hand this paddle would be the selection's ("Pour Coffee": the cup goes under, no waste), so the hands and the selection are
        // said first.
        yield return LookAt(Point(coffee.control));
        yield return Until(() => interactor.Focused == coffee.control, 2f, $"empty hands: the crosshair on {coffee.Drink}'s paddle is the paddle's own");
        if (!lastWait) yield break;
        yield return Frames(2);
        string noBeans = stock.CanBrew(coffee.slot.drink) ? "" : " (the machine has " + stock.MachineBeans + " beans: none to pour)";
        Check(!interactor.SelectingNozzle && coffee.control.NeedsHold && coffee.slot.Cup == null
              && line.ActionText == ControlHints.Interact + "  " + BeverageStation.HoldPourNoCupWords(coffee.Drink),
            $"first person, empty hands (the selection {(interactor.SelectingNozzle ? "ON" : "off")}), nothing under {coffee.Drink}'s nozzle: a hold, " +
            $"\"{RecapPhone.Plain(line.ActionText)}\"{noBeans}");
        int beansBeforeWaste = stock.MachineBeans;
        yield return PadPress(GamepadButton.South);
        yield return Frames(3);
        Check(!coffee.slot.IsPouring && coffee.slot.Cup == null && stock.MachineBeans == beansBeforeWaste,
            $"first person: a tap on it pours nothing (beans {stock.MachineBeans}, {beansBeforeWaste} before)");
        PadHold(new GamepadState().WithButton(GamepadButton.South));
        yield return Seconds(PlayerInteractor.HoldSeconds + .4f);
        PadRelease();
        yield return Frames(3);
        if (coffee.slot.IsPouring) pouring.Add(coffee.slot);
        Check(coffee.slot.IsPouring && coffee.slot.Cup == null && stock.MachineBeans == beansBeforeWaste - coffee.slot.drink.beansCost,
            $"first person: a hold pours it with no cup, onto the tray (the lock stands; beans {stock.MachineBeans}, {beansBeforeWaste} before; " +
            $"{(coffee.slot.Cup == null ? "no cup under it" : "INTO A CUP")})");
        yield return Photo("13-first-person-a-hold-pours-with-no-cup");
        coffee.slot.CancelForDayClose();   // the lab's hand stops the waste (nothing to strand)
        pouring.Remove(coffee.slot);
        yield return Frames(3);
    }

    // The nozzle nearest the crosshair, as the selection reckons it (the angle from the camera to each cup pad's middle).
    static BeverageSlot NearestNozzle(NozzleSelection nozzles)
    {
        Camera cam = Camera.main;
        if (cam == null) return null;
        BeverageSlot best = null;
        float bestAngle = float.PositiveInfinity;
        foreach (BeverageSlot s in nozzles.Slots)
        {
            float a = Vector3.Angle(cam.transform.forward, nozzles.PointOf(s) - cam.transform.position);
            if (a < bestAngle) { bestAngle = a; best = s; }
        }
        return best;
    }

    static string Drink(BeverageSlot slot) => slot == null ? "none" : slot.drink != null ? slot.drink.drinkName : slot.name;

    // ---------- 1 and 2: the pictures, in pixels ----------

    void Pictures(List<Button> buttons, Transform root)
    {
        var icons = new List<bool[,]>();
        var caps = new List<bool[,]>();
        var drawn = new List<(string drink, bool[,] icon, bool[,] cap)>();
        foreach (Button b in buttons)
        {
            // The ticket's picture and the speech bubble's are one name on the sheet (and the machine's line's picture too:
            // BeverageStation draws JobTicket.DrinkIconName); the cap was built from the same drawing.
            string icon = JobTicket.DrinkIconName(b.slot.drink);
            Check(icon.Length > 0 && CustomerBrain.OrderIcon(b.slot.drink) == icon, $"{b.Drink}: its ticket and its speech bubble wear one picture ('{icon}')");
            Sprite sprite = NoteIcons.SpriteOf(icon);
            Check(sprite != null, $"{b.Drink}: '{icon}' is on the icon sheet (Fixit Fidget › UI › Button icons)");
            if (sprite == null) { icons.Add(null); caps.Add(null); continue; }
            bool[,] iconMask, capMask;
            Color32[] iconPixels;
            float capCover;
            try
            {
                iconMask = Normalised(IconSilhouette(sprite, out iconPixels));
                bool[,] capAlone = CapSilhouette(b.picture, root);
                capCover = Covered(capAlone);
                capMask = Normalised(capAlone);
            }
            catch (Exception e)
            {
                Check(false, $"{b.Drink}: its pictures were read in pixels ({e.GetType().Name}: {e.Message})");
                icons.Add(null); caps.Add(null);
                continue;
            }
            // The render itself first (2 Nov 2026, fix round 2: this part had never run): the picture alone on magenta covers
            // some of its frame, never none and never all. A camera that drew nothing, or over everything, would fail the
            // comparisons below for a reason that isn't the picture's.
            Check(capCover > .05f && capCover < .9f, $"{b.Drink}: its cap's picture, rendered alone, covers {capCover:P0} of its frame (5 to 90 %)");
            icons.Add(iconMask);
            caps.Add(capMask);
            drawn.Add((b.Drink, iconMask, capMask));
            float own = Overlap(iconMask, capMask);
            Check(own >= SameDrawing, $"{b.Drink}: its ticket's picture and its cap's are one drawing: their silhouettes overlap {own:0.00} ({SameDrawing:0.00} at least; intersection over union, each cropped to its own box)");
            // Its own colour: the cap's (the machine's BF_ material, the tray's chip) is its icon's main colour.
            Material m = b.cap.sharedMaterial;
            if (m != null)
            {
                Color capColour = m.HasProperty("_BaseColor") ? m.GetColor("_BaseColor") : m.color;
                float mine = Share(iconPixels, capColour);
                float rival = 0f;
                string rivalName = "none";
                foreach (Button o in buttons)
                {
                    if (o == b || o.cap == null || o.cap.sharedMaterial == null) continue;
                    Material om = o.cap.sharedMaterial;
                    float s = Share(iconPixels, om.HasProperty("_BaseColor") ? om.GetColor("_BaseColor") : om.color);
                    if (s > rival) { rival = s; rivalName = o.Drink; }
                }
                Check(mine >= ColourShare && mine > rival, $"{b.Drink}: its cap's colour ({m.name}) is its icon's own: {mine:P0} of it ({ColourShare:P0} at least; the nearest other cap's, {rivalName}'s, {rival:P0})");
            }
        }
        // Each icon's closest cap is its own; no two icons (and no two caps) alike.
        for (int i = 0; i < buttons.Count; i++)
        {
            if (icons[i] == null) continue;
            int best = -1;
            float bestOverlap = -1f;
            for (int j = 0; j < buttons.Count; j++)
            {
                if (caps[j] == null) continue;
                float o = Overlap(icons[i], caps[j]);
                if (o > bestOverlap) { bestOverlap = o; best = j; }
            }
            Check(best == i, $"{buttons[i].Drink}: of the six caps, its icon looks most like its own ({(best >= 0 ? buttons[best].Drink : "none")}, {bestOverlap:0.00})");
            float worst = 0f, worstCap = 0f;
            string like = "none", likeCap = "none";
            for (int j = 0; j < buttons.Count; j++)
            {
                if (j == i) continue;
                if (icons[j] != null) { float o = Overlap(icons[i], icons[j]); if (o > worst) { worst = o; like = buttons[j].Drink; } }
                if (caps[i] != null && caps[j] != null) { float o = Overlap(caps[i], caps[j]); if (o > worstCap) { worstCap = o; likeCap = buttons[j].Drink; } }
            }
            Check(worst <= Different && worstCap <= Different,
                $"{buttons[i].Drink}: its own shape: the closest other icon ({like}) overlaps it {worst:0.00}, the closest other cap ({likeCap}) {worstCap:0.00} ({Different:0.00} at most)");
        }
        SaveSilhouettes(drawn);
    }

    // The icon as the ticket draws it: the sheet's own rect of the texture, copied by the GPU (the sheet isn't readable) and
    // read back; covered where its alpha is over half. Rows top down.
    bool[,] IconSilhouette(Sprite sprite, out Color32[] pixels)
    {
        Texture texture = sprite.texture;
        // NoteIcons makes its sprites from the sheet's texture (never packed: their rect is on that texture); textureRect is
        // read only for a packed sprite, as it throws for some.
        Rect r = sprite.packed ? sprite.textureRect : sprite.rect;
        int w = Mathf.Max(1, Mathf.RoundToInt(r.width)), h = Mathf.Max(1, Mathf.RoundToInt(r.height));
        RenderTexture rt = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        var read = new Texture2D(w, h, TextureFormat.RGBA32, false);
        RenderTexture before = RenderTexture.active;
        try
        {
            Graphics.Blit(texture, rt, new Vector2(r.width / texture.width, r.height / texture.height), new Vector2(r.x / texture.width, r.y / texture.height));
            RenderTexture.active = rt;
            read.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            read.Apply();
            pixels = read.GetPixels32();
        }
        finally
        {
            RenderTexture.active = before;
            RenderTexture.ReleaseTemporary(rt);
            Destroy(read);
        }
        var mask = new bool[h, w];
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
                mask[h - 1 - y, x] = pixels[y * w + x].a > 127;
        return mask;
    }

    // The cap's picture alone (its own layer for one render), straight on from in front of the machine, orthographic, on
    // magenta: covered wherever the picture is. Rows top down.
    bool[,] CapSilhouette(Renderer picture, Transform root)
    {
        var go = new GameObject("Drink buttons check - silhouette camera") { hideFlags = HideFlags.HideAndDontSave };
        var cam = go.AddComponent<Camera>();
        cam.enabled = false;
        int layerWas = picture.gameObject.layer;
        RenderTexture rt = RenderTexture.GetTemporary(CapPixels, CapPixels, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        var read = new Texture2D(CapPixels, CapPixels, TextureFormat.RGBA32, false);
        RenderTexture before = RenderTexture.active;
        Color32[] px;
        try
        {
            picture.gameObject.layer = SilhouetteLayer;
            Vector3 into = root.forward;    // the dispenser's working side is its -Z: look at the cap from where Ace stands
            cam.orthographic = true;
            cam.orthographicSize = .042f;   // an 84 mm square: the 69 mm picture and a margin
            cam.transform.SetPositionAndRotation(picture.bounds.center - into * .4f, Quaternion.LookRotation(into, root.up));
            cam.nearClipPlane = .05f;
            cam.farClipPlane = 1f;
            cam.cullingMask = 1 << SilhouetteLayer;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.magenta;
            cam.allowHDR = false;
            cam.allowMSAA = false;
            cam.targetTexture = rt;
            cam.Render();
            RenderTexture.active = rt;
            read.ReadPixels(new Rect(0, 0, CapPixels, CapPixels), 0, 0);
            read.Apply();
            px = read.GetPixels32();
        }
        finally
        {
            picture.gameObject.layer = layerWas;
            RenderTexture.active = before;
            cam.targetTexture = null;
            RenderTexture.ReleaseTemporary(rt);
            Destroy(read);
            Destroy(go);
        }
        var mask = new bool[CapPixels, CapPixels];
        for (int y = 0; y < CapPixels; y++)
            for (int x = 0; x < CapPixels; x++)
            {
                Color32 c = px[y * CapPixels + x];
                mask[CapPixels - 1 - y, x] = !(c.r > 200 && c.g < 70 && c.b > 200);
            }
        return mask;
    }

    // A silhouette cropped to its own box and set in a Grid x Grid frame, its longer side filling it (so a 128 px icon and a
    // 160 px render compare shape to shape). Tools/UI/drink_pictures.normalised does the same in Python.
    static bool[,] Normalised(bool[,] mask)
    {
        int h = mask.GetLength(0), w = mask.GetLength(1);
        int x0 = w, x1 = -1, y0 = h, y1 = -1;
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
                if (mask[y, x]) { if (x < x0) x0 = x; if (x > x1) x1 = x; if (y < y0) y0 = y; if (y > y1) y1 = y; }
        var res = new bool[Grid, Grid];
        if (x1 < 0) return res;
        float side = Mathf.Max(x1 - x0 + 1, y1 - y0 + 1);
        float cx = (x0 + x1 + 1) * .5f, cy = (y0 + y1 + 1) * .5f;
        for (int j = 0; j < Grid; j++)
            for (int i = 0; i < Grid; i++)
            {
                int xi = Mathf.FloorToInt(cx + ((i + .5f) / Grid - .5f) * side);
                int yi = Mathf.FloorToInt(cy + ((j + .5f) / Grid - .5f) * side);
                res[j, i] = xi >= 0 && xi < w && yi >= 0 && yi < h && mask[yi, xi];
            }
        return res;
    }

    // The share of a silhouette's frame it covers.
    static float Covered(bool[,] mask)
    {
        int h = mask.GetLength(0), w = mask.GetLength(1), n = 0;
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
                if (mask[y, x]) n++;
        return w * h > 0 ? n / (float)(w * h) : 0f;
    }

    // Intersection over union.
    static float Overlap(bool[,] a, bool[,] b)
    {
        if (a == null || b == null) return 0f;
        int inter = 0, union = 0;
        for (int j = 0; j < Grid; j++)
            for (int i = 0; i < Grid; i++)
            {
                bool p = a[j, i], q = b[j, i];
                if (p && q) inter++;
                if (p || q) union++;
            }
        return union > 0 ? inter / (float)union : 0f;
    }

    // The share of an icon's covered pixels within ColourNear of a colour (both as the eye gets them: sRGB).
    static float Share(Color32[] pixels, Color colour)
    {
        int covered = 0, near = 0;
        foreach (Color32 p in pixels)
        {
            if (p.a <= 127) continue;
            covered++;
            float dr = p.r / 255f - colour.r, dg = p.g / 255f - colour.g, db = p.b / 255f - colour.b;
            if (dr * dr + dg * dg + db * db < ColourNear * ColourNear) near++;
        }
        return covered > 0 ? near / (float)covered : 0f;
    }

    // silhouettes.png: each drink's icon (left) beside its cap (right), as compared.
    void SaveSilhouettes(List<(string drink, bool[,] icon, bool[,] cap)> drawn)
    {
        if (drawn.Count == 0) return;
        int cell = Grid * 2 + 12, w = cell * drawn.Count + 4, h = Grid + 8;
        var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
        var fill = new Color32[w * h];
        for (int i = 0; i < fill.Length; i++) fill[i] = new Color32(40, 36, 32, 255);
        tex.SetPixels32(fill);
        for (int k = 0; k < drawn.Count; k++)
        {
            for (int half = 0; half < 2; half++)
            {
                bool[,] m = half == 0 ? drawn[k].icon : drawn[k].cap;
                int ox = 4 + k * cell + half * (Grid + 4), oy = 4;
                for (int j = 0; j < Grid; j++)
                    for (int i = 0; i < Grid; i++)
                        tex.SetPixel(ox + i, oy + (Grid - 1 - j), m[j, i] ? new Color32(247, 243, 238, 255) : new Color32(70, 64, 58, 255));
            }
        }
        tex.Apply();
        try { File.WriteAllBytes(Path.Combine(folder, "silhouettes.png"), tex.EncodeToPNG()); }
        catch (Exception e) { Note("silhouettes.png wasn't written: " + e.Message); }
        Destroy(tex);
        Note("silhouettes.png, left to right, each the icon then the cap: " + string.Join(", ", drawn.Select(d => d.drink)));
    }

    // ---------- 3: the names under the caps, in a photo ----------

    // 7 Nov 2026 (Round 3, his N2 b; the labels' checks, Builder L: the lab's behaviour checks are Builder D's). His 6 Nov
    // playtest: "the writing and logos of the beverage machine just look lazy, it seems very ai slop ... can we improve on the
    // way the labels look and are". The names now sit on six enamel plates, one under each cap, rimmed in the cap's colour,
    // in Oswald SemiBold, Title case (Buttons 2). Besides each name's size, contrast and place (NamesInPhoto, as on 2 Nov),
    // each photo now finds each name's plate on the screen (PlatesInPhoto): under its own cap (its middle inside the cap's
    // width, its top under the cap's bottom, the nearest cap its own), the name inside it, the six apart with the rail
    // between them; and once, the plates and words as made: rimmed in the cap's own material, the field unlit, the name in
    // Oswald, Title case, not bold. A name read against the rail's dark enamel (the plate missing, or the word off it)
    // fails the contrast check here already (the ink on the enamel is about 1.3:1).
    const string PlatePrefix = "DB2_NamePlate_";
    const string NamesFont = "Oswald";
    bool labelsMade;            // the plates' and words' make-up is checked once, in the first photo that finds them

    // The review screen measured every word as the photo was taken (<name>.text.json): each name once, its em and its
    // contrast as photographed, and where it is against the caps (their boxes through the camera, which hasn't moved).
    IEnumerator NamesInPhoto(string photoName, string where, List<Button> buttons)
    {
        yield return null;   // the file is written in the same end of frame as the photo; read it on the next
        string path = Path.Combine(folder, photoName + ".text.json");
        if (!File.Exists(path))
        {
            Check(false, $"{where}: the photo's words were measured (no {photoName}.text.json: is the review screen off?)");
            yield break;
        }
        ReviewScreen.PhotoCheck photo;
        try { photo = JsonUtility.FromJson<ReviewScreen.PhotoCheck>(File.ReadAllText(path)); }
        catch (Exception e) { Check(false, $"{where}: the photo's words were read ({e.Message})"); yield break; }
        var capRects = buttons.Select(b => ScreenRect(b.cap)).ToList();
        for (int k = 0; k < buttons.Count; k++)
        {
            Button b = buttons[k];
            var seen = photo.items.Where(it => it.kind == "world" && it.path.Contains(NamesHolder) && it.text == b.Word).ToList();
            Check(seen.Count == 1, $"{where}: {b.Drink}'s name \"{b.Word}\" is on the screen once ({seen.Count})");
            if (seen.Count != 1) continue;
            ReviewScreen.TextMeasure word = seen[0];
            Check(word.px1080 >= NamePx, $"{where}: \"{b.Word}\" is {word.px1080:0} px to the em at 1080p ({NamePx:0} at least)");
            Check(word.backgroundKnown && word.contrast >= NameContrast && word.glyphShare > .03f,
                $"{where}: \"{b.Word}\" reads at {(word.backgroundKnown ? word.contrast.ToString("0.0") : "?")}:1, {word.colour} on {word.background} as photographed ({NameContrast:0.0}:1 at least), {word.glyphShare:P0} of its box its ink (nothing over it)");
            float mid = word.x + word.w * .5f, top = word.y + word.h;
            Rect cap = capRects[k];
            int nearest = Enumerable.Range(0, capRects.Count).OrderBy(i => Mathf.Abs(capRects[i].center.x - mid)).First();
            Check(mid >= cap.xMin && mid <= cap.xMax && top <= cap.yMin + 1f && nearest == k,
                $"{where}: \"{b.Word}\" is under its own cap: its middle {mid:0} px across (the cap {cap.xMin:0}-{cap.xMax:0}), its top {top:0} px up (the cap's bottom {cap.yMin:0}), the nearest cap {buttons[nearest].Drink}'s");
        }
        PlatesInPhoto(where, buttons, photo, capRects);
    }

    // The name plates in a photo (7 Nov 2026): each found by its own renderer and carried through the camera that took the
    // photo, as the caps are; the name's box is the review screen's, measured on that photo.
    void PlatesInPhoto(string where, List<Button> buttons, ReviewScreen.PhotoCheck photo, List<Rect> capRects)
    {
        var plates = buttons.Select(PlateOf).ToList();
        Check(plates.All(p => p != null), $"{where}: the six names' plates are on the machine ({plates.Count(p => p != null)} of {buttons.Count}, {PlatePrefix}<Name>: Fixit Fidget › Drinks › Buttons 2)");
        var plateRects = plates.Select(p => p != null ? ScreenRect(p) : Rect.zero).ToList();
        for (int k = 0; k < buttons.Count; k++)
        {
            Button b = buttons[k];
            if (plates[k] == null) continue;
            Rect plate = plateRects[k], cap = capRects[k];
            int nearest = Enumerable.Range(0, capRects.Count).OrderBy(i => Mathf.Abs(capRects[i].center.x - plate.center.x)).First();
            Check(plate.width > 0f && plate.center.x >= cap.xMin && plate.center.x <= cap.xMax && plate.yMax <= cap.yMin + 1f && nearest == k,
                $"{where}: {b.Drink}'s plate is under its own cap: its middle {plate.center.x:0} px across (the cap {cap.xMin:0}-{cap.xMax:0}), its top {plate.yMax:0} px up (the cap's bottom {cap.yMin:0}), the nearest cap {buttons[nearest].Drink}'s");
            ReviewScreen.TextMeasure word = photo.items.FirstOrDefault(it => it.kind == "world" && it.path.Contains(NamesHolder) && it.text == b.Word);
            if (word != null)
            {
                float midUp = word.y + word.h * .5f;
                Check(word.x >= plate.xMin - 1f && word.x + word.w <= plate.xMax + 1f && midUp >= plate.yMin && midUp <= plate.yMax,
                    $"{where}: \"{b.Word}\" is on its plate: {word.x:0}-{word.x + word.w:0} px across, its middle {midUp:0} px up (the plate {plate.xMin:0}-{plate.xMax:0} across, {plate.yMin:0}-{plate.yMax:0} up)");
            }
            if (k + 1 < buttons.Count && plates[k + 1] != null)
                Check(plate.xMax < plateRects[k + 1].xMin,
                    $"{where}: {b.Drink}'s plate and {buttons[k + 1].Drink}'s stand apart, {plateRects[k + 1].xMin - plate.xMax:0} px of the rail between them");
        }
        if (labelsMade || plates.Any(p => p == null)) return;
        labelsMade = true;
        for (int k = 0; k < buttons.Count; k++)
        {
            Button b = buttons[k];
            // Rimmed in its cap's colour: the cap's own material (the machine's BF_<Drink>, the tray's chip under its nozzle).
            Material capMaterial = b.cap.sharedMaterial;
            Material[] worn = plates[k].sharedMaterials;
            Material field = worn.FirstOrDefault(x => x != null && x != capMaterial);
            Check(capMaterial != null && worn.Contains(capMaterial),
                $"{b.Drink}: its plate is rimmed in its cap's own colour ({(capMaterial != null ? capMaterial.name : "the cap has no material")}; the plate wears {string.Join(", ", worn.Select(x => x != null ? x.name : "none"))})");
            Check(field != null && field.shader != null && field.shader.name.Contains("Unlit"),
                $"{b.Drink}: its plate's cream field is unlit, the same in any light ({(field != null ? field.name + ", " + (field.shader != null ? field.shader.name : "no shader") : "no field material")})");
            TextMeshPro text = b.name;
            if (text == null) continue;
            Check(text.font != null && text.font.name.StartsWith(NamesFont, StringComparison.Ordinal),
                $"{b.Drink}: \"{text.text}\" is in {NamesFont} SemiBold, the plates' face ({(text.font != null ? text.font.name : "no font")})");
            FontStyles shapes = FontStyles.UpperCase | FontStyles.LowerCase | FontStyles.SmallCaps | FontStyles.Bold;
            Check((text.fontStyle & shapes) == 0 && text.text != text.text.ToUpperInvariant(),
                $"{b.Drink}: \"{text.text}\" is in Title case and not bold (style {text.fontStyle}): capitals lose the word shape a slow reader uses");
        }
    }

    // A drink's name plate (Buttons 2 since 7 Nov 2026): under the names' rail, named for its paddle (the cap's own name, DB2_Cap_<Name>).
    Renderer PlateOf(Button b)
    {
        if (b.cap == null || b.name == null || b.name.transform.parent == null) return null;
        string paddle = b.cap.name.StartsWith("DB2_Cap_", StringComparison.Ordinal) ? b.cap.name.Substring("DB2_Cap_".Length) : b.cap.name;
        return b.name.transform.parent.GetComponentsInChildren<Renderer>(false).FirstOrDefault(r => r.name == PlatePrefix + paddle && r.enabled);
    }

    // The prompt's own word for the drink, as photographed: 26 px at 1080p or more (the HUD's line; 26 Oct's check).
    IEnumerator WordsInPhoto(string name, string drink)
    {
        yield return null;
        string path = Path.Combine(folder, name + ".text.json");
        if (!File.Exists(path))
        {
            Check(false, $"{name}: the photo's words were measured (no {name}.text.json: is the review screen off?)");
            yield break;
        }
        ReviewScreen.PhotoCheck photo;
        try { photo = JsonUtility.FromJson<ReviewScreen.PhotoCheck>(File.ReadAllText(path)); }
        catch (Exception e) { Check(false, $"{name}: the photo's words were read ({e.Message})"); yield break; }
        var prompt = photo.items.Where(t => t.kind != "world" && t.text.Contains(drink) && t.text.IndexOf("pour", StringComparison.OrdinalIgnoreCase) >= 0).ToList();
        Check(prompt.Count > 0 && prompt.All(t => t.px1080 >= WordPx),
            $"{name}: the prompt's word for {drink} is on the screen at {WordPx:0} px or more (" +
            (prompt.Count > 0 ? string.Join(", ", prompt.Select(t => $"\"{t.text}\" {t.px1080:0} px")) : "not measured") + ")");
    }

    // ---------- 4: the tickets' pictures ----------

    IEnumerator Tickets(List<Button> buttons)
    {
        rail = FindAnyObjectByType<TicketRailUI>();
        Check(rail != null, "the ticket rail is in the scene");
        if (rail == null) yield break;
        if (fixture == null) { fixture = new GameObject("Drink buttons check stand-ins"); fixture.SetActive(false); }
        DrinkDefinition Of(string drinkName) => buttons.First(b => b.Drink == drinkName).slot.drink;
        // The rail holds the stand-ins only (2 Nov 2026, fix round 2: this part had never run): anyone in the café now goes, as
        // at the start, so a fourth docket can't make the three wide ones narrow.
        foreach (CustomerBrain c in FindObjectsByType<CustomerBrain>(FindObjectsInactive.Exclude)) Destroy(c.gameObject);
        float emptyBy = Time.realtimeSinceStartup + 2f;
        do { yield return null; } while (rail.Count > 0 && Time.realtimeSinceStartup < emptyBy);

        // Three wide dockets: a latte to make (N151's: a docket with one drink on it), a phone with a hot chocolate under half
        // patience (the clock joins the row), a tea.
        StandIn("Priya", "", Of("Latte"), .8f);
        StandIn("Grace", "Phone", Of("Hot Chocolate"), .4f);
        StandIn("Omar", "", Of("Tea"), .9f);
        yield return Seconds(.7f);
        yield return Settled();
        Check(rail.FormNow == JobTicket.Form.Wide && rail.Count == 3, $"three dockets are wide ({rail.Count} {rail.FormNow})");
        yield return Photo("8-the-tickets-wide");
        TicketPictures("wide");
        ClearStandIns();
        yield return Seconds(.3f);

        // Six narrow dockets, one a drink: two with a device beside it, one under half patience (its clock goes to the corner).
        StandIn("Ali", "", Of("Coffee"), .9f);
        StandIn("Saamin", "Watch", Of("Tea"), .8f);
        StandIn("Walter", "", Of("Hot Chocolate"), .7f);
        StandIn("Ingrid", "", Of("Espresso"), .9f);
        StandIn("Valerie", "Phone", Of("Americano"), .35f);
        StandIn("Grace", "", Of("Latte"), .6f);
        yield return Seconds(.7f);
        yield return Settled();
        Check(rail.FormNow == JobTicket.Form.Narrow && rail.Count == 6, $"six dockets are narrow ({rail.Count} {rail.FormNow})");
        yield return Photo("9-the-tickets-narrow");
        TicketPictures("narrow");
        ClearStandIns();
        yield return Seconds(.3f);
    }

    // The rail read once every docket is in its place at its width (TicketRailUI.Settled, the HUD lab's wait since 1 Nov 2026:
    // after a long frame the dockets just added are still dropping onto the row, a narrow one still easing its width, and the
    // icons' size follows the docket's width).
    IEnumerator Settled()
    {
        float settleBy = Time.realtimeSinceStartup + 2f;
        do { yield return null; } while (!rail.Settled && Time.realtimeSinceStartup < settleBy);
    }

    void TicketPictures(string form)
    {
        var shown = new Image[4];
        foreach (JobTicket t in rail.Tickets)
        {
            if (t == null || t.Target == null || t.Target.WantedDrink == null) continue;
            string who = t.Target.CustomerName, want = JobTicket.DrinkIconName(t.Target.WantedDrink);
            Check(t.Items.Contains(want), $"{form}: {who}'s docket shows {t.Target.WantedDrink.drinkName}'s picture, '{want}' ({t.Items})");
            int n = t.ItemIconsShown(shown);
            Image cup = shown.Take(n).FirstOrDefault(i => i != null && i.sprite != null && i.sprite.name.EndsWith(want, StringComparison.Ordinal));
            if (cup == null) { Check(false, $"{form}: {who}'s drink picture is found on the docket"); continue; }
            Rect r = OnScreen(cup.rectTransform), card = OnScreen((RectTransform)t.transform);
            float px = r.height * 1080f / Screen.height;
            Check(px >= TicketIconPx, $"{form}: {who}'s {t.Target.WantedDrink.drinkName} is {px:0} px tall at 1080p ({TicketIconPx:0} at least; 44 built; it was 36, the cup in it about 29)");
            Check(r.xMin >= card.xMin - 1f && r.xMax <= card.xMax + 1f && r.yMin >= card.yMin - 1f && r.yMax <= card.yMax + 1f,
                $"{form}: {who}'s drink picture is inside the docket ({r.xMin:0}-{r.xMax:0} across in {card.xMin:0}-{card.xMax:0})");
            TMP_Text words = t.WordsText;
            if (words != null && words.gameObject.activeInHierarchy && !string.IsNullOrEmpty(words.text))
            {
                words.ForceMeshUpdate();
                Rect w = OnScreen(words.rectTransform, words.textBounds);
                Check(!r.Overlaps(w), $"{form}: {who}'s drink picture sits clear of the docket's words (\"{words.text.Replace("\n", " / ")}\")");
            }
        }
    }

    // A stand-in customer with a ticket (the HUD lab's way): an inactive object the rail's scan never sees, so it stays
    // until ClearStandIns. A drink to make, or a device's repair with the drink beside it.
    void StandIn(string name, string device, DrinkDefinition drink, float patience)
    {
        var go = new GameObject("Stand-in " + name);
        go.transform.SetParent(fixture.transform, false);
        var brain = go.AddComponent<CustomerBrain>();
        var identity = go.AddComponent<CustomerIdentity>();
        identity.SetupWalkIn(null, name);
        Set(brain, "identity", identity);
        Set(brain, "state", CustomerBrain.State.Waiting);
        Set(brain, "serviceMax", 100f);
        Set(brain, "patienceLeft", patience * 100f);
        if (!string.IsNullOrEmpty(device))
        {
            Set(brain, "record", new Job { kind = JobKind.Repair, deviceName = device, faultDescription = "Cracked Screen" });
            Set(brain, "drinkWish", drink);
        }
        else Set(brain, "record", new Job { kind = JobKind.Drink, deviceName = "", faultDescription = "", drink = drink });
        Set(brain, "activeJob", go.AddComponent<RepairJob>());
        Set(brain, "drinkOrdered", true);
        SetProperty(brain, "JobColor", Color.HSVToRGB(Mathf.Repeat(.07f + standIns.Count * .13f, 1f), .55f, .9f));
        standIns.Add(brain);
        rail.LabStandIn(brain);
    }

    void ClearStandIns()
    {
        if (rail != null) rail.LabClear(standIns);
        foreach (CustomerBrain b in standIns) if (b != null) Destroy(b.gameObject);
        standIns.Clear();
    }

    static void Set(object target, string field, object value)
    {
        FieldInfo f = target.GetType().GetField(field, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
        if (f != null) f.SetValue(target, value);
    }

    static void SetProperty(object target, string property, object value)
    {
        PropertyInfo p = target.GetType().GetProperty(property, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        p?.GetSetMethod(true)?.Invoke(target, new[] { value });
    }

    // ---------- measuring ----------

    // A renderer's height on a 1080-pixel-tall screen: its box's eight corners through the main camera.
    static float ScreenHeight(Renderer r)
    {
        Rect s = ScreenRect(r);
        return s.height * 1080f / Mathf.Max(1, Screen.height);
    }

    // ... and its longer side, across or up.
    static float ScreenLonger(Renderer r)
    {
        Rect s = ScreenRect(r);
        return Mathf.Max(s.width, s.height) * 1080f / Mathf.Max(1, Screen.height);
    }

    // A renderer's box on the screen (pixels from the bottom left, as the review screen's rects), or an empty rect: its mesh's
    // own box carried through its transform (a world-space box would swell on a turned dispenser and push the cap's bottom down).
    static Rect ScreenRect(Renderer r)
    {
        Camera cam = Camera.main;
        if (cam == null || r == null) return Rect.zero;
        var mf = r.GetComponent<MeshFilter>();
        bool local = mf != null && mf.sharedMesh != null;
        Bounds b = local ? mf.sharedMesh.bounds : r.bounds;
        float x0 = float.MaxValue, y0 = float.MaxValue, x1 = float.MinValue, y1 = float.MinValue;
        for (int i = 0; i < 8; i++)
        {
            Vector3 corner = new Vector3((i & 1) == 0 ? b.min.x : b.max.x, (i & 2) == 0 ? b.min.y : b.max.y, (i & 4) == 0 ? b.min.z : b.max.z);
            Vector3 p = cam.WorldToScreenPoint(local ? r.transform.TransformPoint(corner) : corner);
            if (p.z <= 0f) return Rect.zero;
            x0 = Mathf.Min(x0, p.x); y0 = Mathf.Min(y0, p.y); x1 = Mathf.Max(x1, p.x); y1 = Mathf.Max(y1, p.y);
        }
        return Rect.MinMaxRect(x0, y0, x1, y1);
    }

    // A UI rect on the screen (pixels from the bottom left), through its canvas's camera when it has one.
    static Rect OnScreen(RectTransform rect, Bounds? local = null)
    {
        if (rect == null) return Rect.zero;
        Canvas canvas = rect.GetComponentInParent<Canvas>();
        Canvas root = canvas != null ? canvas.rootCanvas : null;
        Camera cam = root != null && root.renderMode != RenderMode.ScreenSpaceOverlay ? root.worldCamera : null;
        var corners = new Vector3[4];
        if (local.HasValue)
        {
            Bounds b = local.Value;
            corners[0] = rect.TransformPoint(new Vector3(b.min.x, b.min.y, 0f));
            corners[1] = rect.TransformPoint(new Vector3(b.max.x, b.min.y, 0f));
            corners[2] = rect.TransformPoint(new Vector3(b.max.x, b.max.y, 0f));
            corners[3] = rect.TransformPoint(new Vector3(b.min.x, b.max.y, 0f));
        }
        else rect.GetWorldCorners(corners);
        float x0 = float.MaxValue, y0 = float.MaxValue, x1 = float.MinValue, y1 = float.MinValue;
        foreach (Vector3 c in corners)
        {
            Vector2 p = RectTransformUtility.WorldToScreenPoint(cam, c);
            x0 = Mathf.Min(x0, p.x); y0 = Mathf.Min(y0, p.y); x1 = Mathf.Max(x1, p.x); y1 = Mathf.Max(y1, p.y);
        }
        return Rect.MinMaxRect(x0, y0, x1, y1);
    }

    // The cap or the picture under a paddle, by the name its step gives it (Buttons 2: DB2_Cap_<Name>, DB2_Picture_<Name>;
    // Buttons 1's DB_Cap_<Name> is found only while it still shows).
    static Renderer Part(Transform paddle, string prefix) =>
        paddle.GetComponentsInChildren<Renderer>(false).FirstOrDefault(r => r.name.StartsWith(prefix, StringComparison.Ordinal) && r.enabled);

    static Vector3 Point(Component c)
    {
        var col = c.GetComponentInChildren<Collider>();
        return col != null ? col.bounds.center : c.transform.position;
    }

    // ---------- moving and looking (as the Stations lab does it) ----------

    void PutAce(Vector3 at, float yaw)
    {
        var cc = movement.GetComponent<CharacterController>();
        at.y = movement.transform.position.y;
        bool was = cc != null && cc.enabled;
        if (cc != null) cc.enabled = false;
        movement.transform.SetPositionAndRotation(at, Quaternion.Euler(0f, yaw, 0f));
        if (cc != null) cc.enabled = was;
        view.LookTo(yaw, 10f);
    }

    // First person: turn the view onto a point (as a mouse would).
    IEnumerator LookAt(Vector3 point)
    {
        Vector2 a = AimAssist.Angles(Eye(), point);
        view.LookTo(a.x, a.y);
        yield return Frames(3);
    }

    // Ace's first-person eye where he stands (the camera trails a frame: worked out from the view instead).
    Vector3 Eye()
    {
        Vector3 at = movement.transform.position;
        float floor = at.y - 1f;
        return new Vector3(at.x, floor + view.eyeHeight - movement.EyeDrop, at.z);
    }

    // A view change or the close-up's blend, waited out (the Dispenser frame lab's way).
    IEnumerator AfterBlend()
    {
        yield return Frames(3);
        CinemachineBrain brain = Camera.main != null ? Camera.main.GetComponent<CinemachineBrain>() : null;
        yield return Await(() => brain == null || !brain.IsBlending, 4f);
        yield return Frames(3);
    }
}
