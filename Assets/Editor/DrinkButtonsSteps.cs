#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using TMPro;
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

// ---------------------------------------------------------------------------
// THE DRINKS MACHINE'S NEW BUTTONS: 26 Oct 2026 (Drink buttons)
//
// His 26 Oct note on the machine: "i am really not a fan of the way the buttons look ... its just words on a square in
// different colors, it doesn't give aces aesthetics you know." Three drawn redesigns were "ai art slop". So the buttons
// were built as real pieces in Blender (Tools/Blender/drink_buttons.py): one cap per drink, chunky and toy-like in the
// drink's own colour, with a cream label and the drink's PICTURE in relief (the same picture the tickets and the HUD use,
// draw_button_icons.drink, rebuilt in 3D from its own pixel coordinates). No words: his girlfriend is dyslexic, so each
// drink is told apart by its picture first, then its colour, and the prompt line still says "(A) Pour Latte" at 34 px.
// (A 26 px em, the floor, is 26 mm at the close-up's 0.94 m: "Hot Chocolate" in Baloo 2 Bold is about 7 em, 180 mm,
// across a 92 mm button on a 158 mm pitch; "Americano" 130, "Espresso" 110. One size for all six can't fit; the word
// stays in the prompt line, where it already is.)
//
//   Fixit Fidget > Drinks > Buttons 1 - The machine's new buttons (scene and prefab, with Undo)
//       Imports the six caps (Assets/Art/Models/DrinkButtons/DB_Cap_<Name>.fbx: scale 1, file units, no axis bake, no
//       animation, materials by name: the machine's own BF_<Drink> for the cap, nine DB_ ones made here in the icons'
//       colours), parents each cap under its "<Name> ceramic paddle" at the paddle's origin, facing the player (the cap is
//       built in the paddle's frame, so the press, the hit box and the aim help's targets (c2) all keep working: nothing
//       in BeverageSlot, BeverageControl or the colliders changes), gives BeveragePaddleMotion a 9 mm press (it was 6: a
//       third of the new cap's 30 mm), retires the old tile, its chrome finger grip and the printed word (renderers off,
//       the "Printed <Drink>" label inactive: nothing is deleted, so Undo and a revert are whole), checks the result and
//       photographs it from the close-up's pose and from above. One Undo group; a second run changes nothing. The
//       dispenser is scene objects (the installer builds it; the machine's FBX is a model prefab instance), so "prefab"
//       here means the instance's overrides: there is no dispenser prefab asset to edit.
//       Last line: "[Drink buttons] Buttons 1: DONE, <n> change(s). <folder>" or "... FAILED: <why>".
//   Fixit Fidget > Drinks > Lab - The machine's buttons (drives itself)
//       A lab session on a fresh Day 1 (the lab's own save, never his) that photographs each button at rest and pressed
//       while pouring, and the whole machine, and checks the pictures and the words (DrinkButtonsCheck).
//
// 2 NOV 2026 (Round 1, his decision D3): BUTTONS 2. His playtest of 1 Nov: "the players don't know what's coffee, and I kind
// of have to match it based off the logo, which takes some time" (N025, 05:46); "The logos are very bad" (N082); "Hot
// chocolate, which one's that? See, I have to really look" (N139). Buttons 1's six pictures were six cups in six browns, and
// the word was left off on the width argument above. His pick: "One picture per drink on the ticket, bubble and cap; its own
// shape and colour; the word under the cap; bigger ticket icons." The width argument was right about the cap and wrong about
// the word: under the caps there is a 158 mm section a drink, and "Americano", the widest name, is 136 mm at a 28 mm em.
//
//   Fixit Fidget > Drinks > Buttons 2 - The pictures that match the tickets and the names under the caps (scene, with Undo)
//       Reads Assets/Art/Models/DrinkButtons/DB2_DrinkButtons.json (Tools/Blender/export_drink_buttons.py writes it with the
//       models), makes or recolours the pictures' DB2_ materials from it (URP Lit, smoothness .45), imports the six caps
//       DB2_Cap_<Name>.fbx and the names' rail DB2_NameRail.fbx with the house's settings (materials by name: the machine's
//       BF_<Drink> and BF_Cream, the DB2_ ones), and then, as Buttons 1 did: each cap under its "<Name> ceramic paddle" at the
//       paddle's origin (same size, same place, same 9 mm press, so the press, the pour, the hit boxes and the aim's targets
//       don't change), the old tile, grip and printed word put away; Buttons 1's cap (DB_Cap_<Name>) put away too (inactive:
//       nothing deleted). Then the names: under the dispenser's root, "Drink names (Buttons 2)" holds the rail (the machine's
//       frame, turned 180 degrees as every Blender piece) and six TextMesh Pro words on its paper strip, "Name - <Drink>":
//       Coffee, Tea, Cocoa, Espresso, Americano, Latte, each centred under its cap, its letters 28 mm to the em (5 points at a
//       0.05 scale: TextMesh Pro size 25 mm, times the UI font's 1.12 face scale), Baloo 2 (the UI font, Resources/UI/UI font)
//       bold, ink, lying on the strip's 14 degree tilt, no shadows. The words are TextMesh Pro so every lab photo measures them
//       like any word on the screen (ReviewScreen: size, contrast).
//       Checks (any failure undoes everything): the six new caps on their hit boxes, Buttons 1's away, the pictures six shapes
//       and the caps six colours, each slot's drink wearing the manifest's picture (JobTicket.DrinkIconName, and the speech
//       bubble's CustomerBrain.OrderIcon the same); the rail cheek to cheek, under the caps, meeting no spout and no collar,
//       over every nozzle, no collider; each word its drink's, centred under its own cap (3 mm), inside its section, its
//       letters 28 mm to the em.
//       2 Nov 2026 (fix round 2): its first run on his Mac failed two of these and undid itself. The rail's ("its back at 208
//       mm, the nearest spout's front at 210") compared the rail with a nozzle collar 45 mm under it: the check, now whether
//       the rail meets a spout or a collar. The word's ("Americano: 152 of 150 mm"): the step sized TextMesh Pro's em without
//       the UI font's face scale (1.12), so the letters came out 12 % bigger than drawn: the step, now FaceScaleOf.
//       2 Nov 2026 (fix round 3): it ran DONE (106 checks), and the drink buttons lab then measured every name at 4.3-4.5:1
//       against the strip, in both views: the plain label paper photographed #7E828B in the café's morning light (the
//       machine's face gets the cool ambient and little of the lamps). The strip is now its own material, DB2_NameStrip
//       (the model's, re-exported): the same paper, lit from within with a warm glow (the manifest's emission; Materials2
//       makes it or brings an older one to it), and a check that the rail's model wears it. On a scene where Buttons 2 has
//       already run, reimport and run it again: it makes the material and maps it onto the rail, and the rail in the scene
//       (the model's instance) follows.
//       Second pass (his Mac, 01:33: "NOT glowing as the manifest says", undone). Most likely the check misread a right
//       material: _EmissionColor is an [HDR] colour, which Unity 6 stores linear (SetColor converts it), and the check
//       compared that stored value with the sRGB one it had set. Now the check compares with what a fresh URP Lit material
//       holds after the same SetColor (GlowStored), and the step guards the other two ways it could have failed: a material
//       is made blank, imported once (URP's material postprocessor upgrades a material it hasn't stamped on its first
//       import, its third upgrade converting _EmissionColor), then painted, saved, imported again and read back
//       (Materials2); each model is read back after its import and every slot must wear the step's own material, the
//       object itself, not a stand-in the import made of the same name (Bind). The strip's check asks for both.
//       Third pass (his Mac, 01:48: "painted ..., saved and imported again, it reads #F7F3EE, _EMISSION off, _EmissionColor
//       (0.584, 0.532, 0.434)"): GetColor reads back what was set, and URP Lit's _EMISSION keyword doesn't survive the
//       material's import. So the strip doesn't glow any more: DB2_NameStrip is URP UNLIT, a cream (#C2B9A7, the
//       manifest's) that is its own colour in any light and needs no keyword: about 8:1 under the ink through the sample
//       scene's post-processing, 8.8:1 without, half as bright as white so it doesn't glare at night. Materials2 makes it,
//       or turns 01:33's Lit one into it; Bind binds it; the strip's check asks for the shader, the colour, the object and
//       no override, read back after the import.
//       Photographs the close-up and the overhead, as Buttons 1. One Undo group; a second run changes nothing.
//       Last line: "[Drink buttons] Buttons 2: PASS: <n> change(s). All <m> checks passed. <folder>" or "... FAILED: <why>".
//
// 7 NOV 2026 (Round 3, his N2 b): THE NAME PLATES. His 6 Nov playtest: "the writing and logos of the beverage machine just
// look lazy, it seems very ai slop ... can we improve on the way the labels look and are", and "us just putting down coffee,
// tea, cocoa, espresso, americano, latte, and then having the logos. It just looks... it doesn't feel good." The label mock
// (/root/pt27/mock-labels, four looks rendered on this machine) read the trouble as one flat strip of six evenly spaced words
// in the HUD's font, with nothing tying a word to its cap. His pick, look B: six enamel plates, one under each cap, rimmed in
// the cap's colour, a hairline rule, the names in Oswald SemiBold on today's unlit cream; in Title case, not the mock's
// capitals (his 19 Oct standard reads every word at a glance, and capitals lose the word shape a slow reader uses). So:
//   * The models (Tools/Blender/drink_buttons.py, re-exported): DB2_NameRail.fbx is the rail in the machine's own enamel
//     (BF_Enamel), no strip, with six children DB2_NamePlate_<Name>: 132 x 38 mm, 2 mm proud, centred under each cap, 26 mm
//     of enamel between two; a base in the cap's own BF_<Drink> whose bevelled edge shows as a 3 mm rim, the 126 x 32 mm
//     cream field in DB2_NameStrip (the strip's unlit cream, fix round 3), a 1 mm rule in the cap's colour. The manifest
//     gains the plates (each as built) and the words' font, style, spacing and baseline; BF_Enamel joins the machine's
//     materials it maps.
//   * The words: Oswald SemiBold (the asset OswaldFontSteps makes from Assets/Fonts/Oswald; made here if it isn't there
//     yet; strict: no stand-in font), not bold, Title case, TextMesh Pro's character spacing 6 (+0.06 em), 22 mm to the em
//     (the font's face scale is 1, so TMP's size is the em: about 25 px at the close-up, 24 in first person, the floor 22),
//     each set on its baseline (TMP's Baseline alignment at the manifest's baseline: Oswald's line box reaches 1.193 em up,
//     so a centred line would sit where the box says, not where the letters are), 0.4 mm in front of its plate's field.
//   * The checks: the strip's check goes (there is no strip). The rail wears BF_Enamel alone, as imported, no override. Six
//     plates under the rail, each: centred under its cap (3 mm), 132 mm across, its box where the model put it (against the
//     manifest's, 1.5 mm: the import's axes and the turn), under the caps and on the rail, 26 mm of enamel to the next,
//     rimmed in its cap's own material (the same object as the cap's), its field the step's unlit cream as read back from
//     the disk, no override in the scene. Each word: in the manifest's font (Oswald SemiBold, as made), Title case and not
//     bold, the manifest's spacing, its baseline where the manifest puts it (0.5 mm: TMP's Baseline alignment as this
//     step assumes it, measured), its letters (the glyphs' own boxes, not TMP's line box) inside its plate's field and
//     under the rule with 1 mm to spare, centred under its cap (3 mm), the manifest's em.
//   * The last line: "[Drink buttons] Buttons 2: PASS: ..." (the lab queue counted "DONE" as a failure: it reads the first
//     line of the first message its pattern matches, and the report, logged first and ending with the DONE line, begins
//     "[Drink buttons] Buttons 2", which carries no pass words). The report is logged without its last line now, then the
//     last line on its own; report.txt has both.
// On his scene (Buttons 2 already run): reimport (the new rail FBX and manifest, the font), then Buttons 2 again, then save the
// scene. The rail in the scene is the model's instance, so it takes the plates from the reimport; the step re-lays the words.
//
// If the installer (Fixit Fidget > Content > Install six-drink dispenser) is ever run again it rebuilds the machine with
// the old tiles and words: run Buttons 2 again after it (Buttons 1 is no longer needed first).
// ---------------------------------------------------------------------------
public static class DrinkButtonsSteps
{
    const string Menu = "Fixit Fidget/Drinks/";
    const string Tag = "[Drink buttons] ";
    const string Title = "Buttons 1";
    const string ModelFolder = "Assets/Art/Models/DrinkButtons";
    const string MaterialFolder = "Assets/Art/Materials/BeverageDispenserV2";   // beside the machine's own BF_ materials
    const string Lit = "Universal Render Pipeline/Lit";
    const string Unlit = "Universal Render Pipeline/Unlit";   // the names' strip (Buttons 2, fix round 3, third pass)
    const float Press = .009f;

    /// <summary>The machine's paddle names (BeverageDispenserV2.fbx; Cocoa is Hot Chocolate) with each drink's asset name.</summary>
    public static readonly (string paddle, string drink)[] Drinks =
    {
        ("Coffee", "Coffee"), ("Tea", "Tea"), ("Cocoa", "HotChocolate"), ("Espresso", "Espresso"), ("Americano", "Americano"), ("Latte", "Latte"),
    };

    // The icons' own colours (Tools/UI/draw_button_icons.py), as Tools/Blender/drink_buttons.py names them.
    static readonly (string name, string hex, string why)[] PictureMaterials =
    {
        ("DB_Ink", "1f1b17", "the icons' ink: outlines, handles, steam, the label's rim"),
        ("DB_Paper", "f7f3ee", "paper: the label, saucers, foam, the cream, the paper cup, the tea tag"),
        ("DB_PaperEdge", "d6cfc5", "the americano's lid"),
        ("DB_Brown", "6b3f1f", "the coffee mug, the americano's band"),
        ("DB_Dark", "3b2314", "the coffee's surface, the espresso cup"),
        ("DB_Amber", "e0a83e", "the teacup"),
        ("DB_Cocoa", "8a5230", "the hot chocolate mug"),
        ("DB_Crema", "a86a3a", "the espresso's crema"),
        ("DB_Latte", "c99d6a", "the latte glass"),
    };

    public static string CapName(string paddle) => "DB_Cap_" + paddle;
    public static string PictureName(string paddle) => "DB_Picture_" + paddle;
    public static string PaddleName(string paddle) => paddle + " ceramic paddle";
    static string GripName(string paddle) => paddle + " finger grip";
    static string ModelPath(string paddle) => ModelFolder + "/" + CapName(paddle) + ".fbx";

    // ------------------------------------------------------------------ the step

    [MenuItem(Menu + "Buttons 1 - The machine's new buttons (scene and prefab, with Undo)")]
    static void ButtonsMenu()
    {
        var report = new StringBuilder(Tag + Title + "\n" + DateTime.Now.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture) + "\n\n");
        string folder = LogFolder("buttons-1");
        bool began = false;
        int group = 0;
        try
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("This one is for Edit Mode: stop Play first.");
            Scene scene = SceneManager.GetActiveScene();
            BeverageStation[] stations = Object.FindObjectsByType<BeverageStation>(FindObjectsInactive.Include).Where(s => s.gameObject.scene == scene).ToArray();
            if (stations.Length != 1) throw new InvalidOperationException($"Expected one BeverageStation in the open scene, found {stations.Length}. Open the café scene ({AcesCafeLayoutSetup.ScenePath}).");
            Transform root = stations[0].transform;
            Transform model = root.Find("Visual model") ?? throw new InvalidOperationException("The dispenser has no 'Visual model' (run Fixit Fidget > Content > Install six-drink dispenser first).");
            foreach (var d in Drinks)
                if (!File.Exists(ModelPath(d.paddle))) throw new InvalidOperationException(ModelPath(d.paddle) + " isn't in the project: copy Assets/Art/Models/DrinkButtons over first.");

            Undo.IncrementCurrentGroup();
            Undo.SetCurrentGroupName("Drink buttons - " + Title);
            group = Undo.GetCurrentGroup();
            began = true;
            int changes = 0;

            report.AppendLine("Materials and import");
            var materials = Materials(report, ref changes);
            foreach (var d in Drinks) Import(ModelPath(d.paddle), materials, report, ref changes);

            report.AppendLine().AppendLine("The scene");
            var caps = new List<(string paddle, Transform paddleT, GameObject cap)>();
            foreach (var d in Drinks)
            {
                Transform paddle = Named(model, PaddleName(d.paddle)) ?? throw new InvalidOperationException($"The dispenser model has no '{PaddleName(d.paddle)}'.");
                var motion = paddle.GetComponent<BeveragePaddleMotion>() ?? throw new InvalidOperationException($"{PaddleName(d.paddle)} has no BeveragePaddleMotion (run the installer first).");
                caps.Add((d.paddle, paddle, Fit(root, paddle, motion, d.paddle, report, ref changes)));
                Retire(root, paddle, model, d, report, ref changes);
            }

            report.AppendLine().AppendLine("Checks");
            int failures = 0, passes = 0;
            void Check(bool ok, string what)
            {
                if (ok) passes++; else failures++;
                report.AppendLine((ok ? "  PASS   " : "  FAIL   ") + what);
            }
            Physics.SyncTransforms();
            var controls = root.GetComponentsInChildren<BeverageControl>(true).Where(c => c.dispenseButton && c.slot != null && c.slot.drink != null).ToList();
            Check(controls.Count == 6, $"the six dispense hit boxes are still there ({controls.Count}): nothing of the controls changed");
            var pictures = new List<(string paddle, Mesh mesh)>();
            foreach (var (paddle, paddleT, cap) in caps)
            {
                string drinkName = DrinkName(root, paddle);
                MeshRenderer capR = Renderer(cap, CapName(paddle)), picR = Renderer(cap, PictureName(paddle));
                Check(capR != null && picR != null, $"{paddle}: the cap and its picture are under the paddle ({(capR != null ? "cap" : "NO cap")}, {(picR != null ? "picture" : "NO picture")})");
                if (capR == null || picR == null) continue;
                Bounds cb = capR.bounds;
                Vector3 size = root.InverseTransformVector(cb.size);
                size = new Vector3(Mathf.Abs(size.x), Mathf.Abs(size.y), Mathf.Abs(size.z));
                Check(Mathf.Abs(size.x - .092f) < .006f && Mathf.Abs(size.y - .098f) < .006f,
                    $"{paddle}: the cap is {size.x * 1000:0} x {size.y * 1000:0} mm across and up (92 x 98 built), {size.z * 1000:0} mm deep");
                BeverageControl control = controls.FirstOrDefault(c => c.slot.drink.name == "Drink_" + Drinks.First(x => x.paddle == paddle).drink || c.slot.drink.drinkName == drinkName);
                if (control != null)
                {
                    Bounds hit = control.GetComponent<Collider>().bounds;
                    Vector3 off = root.InverseTransformVector(cb.center - hit.center);
                    Check(Mathf.Abs(off.x) < .012f && Mathf.Abs(off.y) < .012f,
                        $"{paddle}: the cap sits on its hit box ({off.x * 1000:+0;-0} mm across, {off.y * 1000:+0;-0} mm up, {off.z * 1000:+0;-0} mm toward the player)");
                }
                else Check(false, $"{paddle}: its dispense hit box was found");
                // The cap stands in front of the backing, toward the player (-Z of the dispenser's root is its working side).
                Vector3 frontLocal = root.InverseTransformPoint(cb.center) - new Vector3(0, 0, Mathf.Abs(root.InverseTransformVector(cb.size).z) / 2f);
                Check(frontLocal.z < -.160f && frontLocal.z > -.185f, $"{paddle}: the cap's front is {-frontLocal.z * 1000:0} mm in front of the dispenser's middle (the old tile's was 162, the spouts start at 205)");
                Vector3 pic = root.InverseTransformVector(picR.bounds.size);
                Check(Mathf.Abs(pic.y) >= .040f && Mathf.Abs(pic.x) >= .030f, $"{paddle}: its picture is {Mathf.Abs(pic.x) * 1000:0} x {Mathf.Abs(pic.y) * 1000:0} mm");
                var pf = picR.GetComponent<MeshFilter>();
                if (pf != null && pf.sharedMesh != null) pictures.Add((paddle, pf.sharedMesh));
                var words = paddleT.GetComponentsInChildren<TMP_Text>(true).Where(t => t.gameObject.activeInHierarchy).ToList();
                Check(words.Count == 0, $"{paddle}: no printed word is left on the button ({words.Count} active)");
                var old = paddleT.GetComponent<MeshRenderer>();
                Check(old == null || !old.enabled, $"{paddle}: the old tile is hidden");
                var motion = paddleT.GetComponent<BeveragePaddleMotion>();
                Check(motion != null && Mathf.Abs(motion.pressedOffset.magnitude - Press) < .0005f, $"{paddle}: the press is {(motion != null ? motion.pressedOffset.magnitude * 1000 : 0):0.0} mm (9 built)");
            }
            // Told apart by picture: every picture is its own mesh (a different shape, not the same mesh in six colours).
            int distinct = pictures.Select(p => p.mesh.vertexCount + "/" + p.mesh.name).Distinct().Count();
            Check(pictures.Count == 6 && distinct == 6, $"the six pictures are six different shapes ({distinct} distinct of {pictures.Count})");
            var capColours = caps.Select(c => { var r = Renderer(c.cap, CapName(c.paddle)); return r != null && r.sharedMaterial != null ? r.sharedMaterial.name : "none"; }).ToList();
            Check(capColours.Distinct().Count() == 6 && capColours.All(n => n.StartsWith("BF_")), "the six caps wear six different machine colours (" + string.Join(", ", capColours) + ")");
            if (failures > 0) throw new InvalidOperationException($"{failures} check(s) failed, so the change is undone and nothing is saved.");

            Undo.CollapseUndoOperations(group);
            if (changes > 0) EditorSceneManager.MarkSceneDirty(scene);
            AssetDatabase.SaveAssets();

            report.AppendLine().AppendLine("Photos");
            Photos(stations[0], folder, report);

            string line = $"{Tag}{Title}: DONE, {changes} change(s), {passes} check(s) passed.{(changes > 0 ? " Save the scene." : " (Already done.)")} {folder}";
            report.AppendLine().AppendLine(line);
            File.WriteAllText(Path.Combine(folder, "report.txt"), report.ToString());
            Debug.Log(report.ToString());
            Debug.Log(line);
        }
        catch (Exception e)
        {
            if (began) { Undo.RevertAllDownToGroup(group); report.AppendLine("  (the change is undone; nothing is saved)"); }
            string line = $"{Tag}{Title}: FAILED: {e.Message} {folder}";
            report.AppendLine().AppendLine(line);
            if (!(e is InvalidOperationException)) report.AppendLine(e.ToString());
            File.WriteAllText(Path.Combine(folder, "report.txt"), report.ToString());
            Debug.LogError(report.ToString());
            Debug.LogError(line);
        }
    }

    [MenuItem(Menu + "Buttons 1 - The machine's new buttons (scene and prefab, with Undo)", true)]
    static bool ButtonsValid() => !EditorApplication.isPlayingOrWillChangePlaymode;

    // ================================================================== Buttons 2 (2 Nov 2026, Round 1, his D3)

    const string Title2 = "Buttons 2";
    const string Menu2 = Menu + "Buttons 2 - The pictures that match the tickets and the names under the caps (scene, with Undo)";
    const string Prefix2 = "DB2_";
    public const string Manifest2Path = ModelFolder + "/DB2_DrinkButtons.json";
    /// <summary>Under the dispenser's root: the names' rail and the six words (Buttons 2).</summary>
    public const string NamesHolder = "Drink names (Buttons 2)";
    const float WordPoints = 5f;   // a world TextMesh Pro's em is a tenth of its points: the scale makes it the manifest's em

    public static string Cap2Name(string paddle) => Prefix2 + "Cap_" + paddle;
    public static string Picture2Name(string paddle) => Prefix2 + "Picture_" + paddle;
    /// <summary>The word's object under the holder, by the drink's own name ("Name - Hot Chocolate": its word is Cocoa).</summary>
    public static string WordName(string drinkName) => "Name - " + drinkName;
    static string Model2Path(string paddle) => ModelFolder + "/" + Cap2Name(paddle) + ".fbx";

    // The manifest, as Tools/Blender/export_drink_buttons.py writes it (objects and arrays only, for JsonUtility).
    [Serializable] public sealed class Piece2 { public string name = ""; public int tris, islands; public float across, up, deep, front, back; public string[] materials = new string[0]; }
    [Serializable] public sealed class Button2 { public string paddle = "", kind = "", icon = "", drink = "", drinkName = "", word = "", colour = ""; public int index; public float x; public Piece2 cap, picture; }
    [Serializable] public sealed class Rail2 { public string name = "", fbx = "", material = ""; public float halfLength, bottomY, topY, backZ, frontBottomZ, frontTopZ; public Piece2 piece; }
    [Serializable] public sealed class Face2 { public float y, z, tiltX, length, lift; public string strip = ""; }
    // 7 Nov 2026: font is the names' TMP asset (an asset path; a Resources path before), fontFile its .ttf; upperCase false is
    // Title case; spacing is TMP's character spacing (em / 100); baseline the words' baseline up the face from its middle;
    // capEm and descEm the font's capitals and deepest descender (the step's fit checks).
    [Serializable] public sealed class Words2 { public float em, section, spacing, baseline, capEm, descEm; public string colour = "", font = "", fontFile = ""; public bool bold, upperCase; }
    // The name plates (7 Nov 2026), the rail's children: each as built, in the root's frame (x its middle; bottom and top its y;
    // front and back its z), and their shared measures (across and up the face, the rim, how proud of the rail's face the
    // plate and its field stand, the field, the rule and its middle up the face, the field's material).
    [Serializable] public sealed class Plate2 { public string name = "", paddle = ""; public int tris, islands; public float x, across, up, deep, front, back, bottom, top; public string[] materials = new string[0]; }
    [Serializable] public sealed class Plates2
    {
        public string prefix = "", fieldMaterial = "";
        public float across, up, rim, proud, fieldProud, field, fieldUp, rule, ruleU, ruleAcross;
        public Plate2[] pieces = new Plate2[0];
    }
    // emission (sRGB hex, "" for none) and emissionLinear: the light a material gives of its own, the colour's linear value
    // times emissionLinear (2 Nov 2026, fix round 3; none asks for it since its third pass). unlit: made as URP Unlit, its
    // colour exactly hex whatever the light (fix round 3, third pass: the names' strip, DB2_NameStrip).
    [Serializable] public sealed class Material2 { public string name = "", hex = "", why = "", emission = ""; public float smoothness, metallic, emissionLinear; public bool unlit; }
    [Serializable] public sealed class Manifest2
    {
        public int version;
        public float pressTravel;
        public Button2[] buttons = new Button2[0];
        public Rail2 rail;
        public Face2 face;
        public Words2 words;
        public Plates2 plates;
        public Material2[] materials = new Material2[0];
        public Material2[] machineMaterials = new Material2[0];
    }

    /// <summary>The manifest the models came with (Buttons 2), or an exception saying what is missing.</summary>
    public static Manifest2 ReadManifest2()
    {
        if (!File.Exists(Manifest2Path)) throw new InvalidOperationException(Manifest2Path + " isn't in the project: copy Assets/Art/Models/DrinkButtons over first.");
        Manifest2 m = JsonUtility.FromJson<Manifest2>(File.ReadAllText(Manifest2Path));
        if (m == null || m.version != 2 || m.buttons == null || m.buttons.Length != 6 || m.rail == null || m.face == null || m.words == null)
            throw new InvalidOperationException(Manifest2Path + " isn't the version 2 manifest with six buttons, the rail, the face and the words.");
        // 7 Nov 2026: the names are on six plates; a manifest from before them would lay the words on a rail with nothing under them.
        if (m.plates == null || m.plates.pieces == null || m.plates.pieces.Length != 6 || string.IsNullOrEmpty(m.plates.prefix))
            throw new InvalidOperationException(Manifest2Path + " has no name plates (7 Nov 2026): copy the re-exported Assets/Art/Models/DrinkButtons over first.");
        return m;
    }

    [MenuItem(Menu2)]
    static void Buttons2Menu()
    {
        var report = new StringBuilder(Tag + Title2 + "\n" + DateTime.Now.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture) + "\n\n");
        string folder = LogFolder("buttons-2");
        bool began = false;
        int group = 0;
        try
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("This one is for Edit Mode: stop Play first.");
            Manifest2 m = ReadManifest2();
            Scene scene = SceneManager.GetActiveScene();
            BeverageStation[] stations = Object.FindObjectsByType<BeverageStation>(FindObjectsInactive.Include).Where(s => s.gameObject.scene == scene).ToArray();
            if (stations.Length != 1) throw new InvalidOperationException($"Expected one BeverageStation in the open scene, found {stations.Length}. Open the café scene ({AcesCafeLayoutSetup.ScenePath}).");
            Transform root = stations[0].transform;
            Transform model = root.Find("Visual model") ?? throw new InvalidOperationException("The dispenser has no 'Visual model' (run Fixit Fidget > Content > Install six-drink dispenser first).");
            foreach (Button2 b in m.buttons)
                if (!File.Exists(Model2Path(b.paddle))) throw new InvalidOperationException(Model2Path(b.paddle) + " isn't in the project: copy Assets/Art/Models/DrinkButtons over first.");
            string railPath = ModelFolder + "/" + m.rail.fbx;
            if (!File.Exists(railPath)) throw new InvalidOperationException(railPath + " isn't in the project: copy Assets/Art/Models/DrinkButtons over first.");

            Undo.IncrementCurrentGroup();
            Undo.SetCurrentGroupName("Drink buttons - " + Title2);
            group = Undo.GetCurrentGroup();
            began = true;
            int changes = 0;

            report.AppendLine("Materials and import");
            var materials = Materials2(m, report, ref changes);
            foreach (Button2 b in m.buttons) Bind(Model2Path(b.paddle), materials, report, ref changes);
            Bind(railPath, materials, report, ref changes);

            report.AppendLine().AppendLine("The caps");
            var caps = new List<(Button2 b, Transform paddleT, GameObject cap)>();
            foreach (Button2 b in m.buttons)
            {
                var d = Drinks.FirstOrDefault(x => x.paddle == b.paddle);
                if (d.paddle == null) throw new InvalidOperationException($"The manifest's '{b.paddle}' isn't one of the machine's six paddles.");
                Transform paddle = Named(model, PaddleName(b.paddle)) ?? throw new InvalidOperationException($"The dispenser model has no '{PaddleName(b.paddle)}'.");
                var motion = paddle.GetComponent<BeveragePaddleMotion>() ?? throw new InvalidOperationException($"{PaddleName(b.paddle)} has no BeveragePaddleMotion (run the installer first).");
                caps.Add((b, paddle, FitCap(root, paddle, motion, Cap2Name(b.paddle), Model2Path(b.paddle), m.pressTravel, report, ref changes)));
                Retire(root, paddle, model, d, report, ref changes);   // Buttons 1's: the old tile, its grip, its printed word
                RetireV1Cap(paddle, b.paddle, report, ref changes);     // and Buttons 1's cap
            }

            report.AppendLine().AppendLine("The names under the caps");
            Transform holder = Holder(root, report, ref changes);
            GameObject rail = FitRail(holder, railPath, m.rail.name, report, ref changes);
            TMP_FontAsset font = NamesFont(m, report, ref changes);
            var words = new List<(Button2 b, TextMeshPro text)>();
            foreach (Button2 b in m.buttons) words.Add((b, FitWord(holder, b, m, font, report, ref changes)));

            report.AppendLine().AppendLine("Checks");
            int failures = 0, passes = 0;
            void Check(bool ok, string what)
            {
                if (ok) passes++; else failures++;
                report.AppendLine((ok ? "  PASS   " : "  FAIL   ") + what);
            }
            Physics.SyncTransforms();
            var controls = root.GetComponentsInChildren<BeverageControl>(true).Where(c => c.dispenseButton && c.slot != null && c.slot.drink != null).ToList();
            Check(controls.Count == 6, $"the six dispense hit boxes are still there ({controls.Count}): nothing of the controls changed");
            var pictures = new List<Mesh>();
            var capMaterials = new List<string>();
            var capBoxes = new Dictionary<string, Bounds>();
            foreach (var (b, paddleT, cap) in caps)
            {
                MeshRenderer capR = Renderer(cap, Cap2Name(b.paddle)), picR = Renderer(cap, Picture2Name(b.paddle));
                Check(cap.activeInHierarchy && capR != null && picR != null, $"{b.paddle}: the new cap and its picture are under the paddle, showing ({(capR != null ? "cap" : "NO cap")}, {(picR != null ? "picture" : "NO picture")})");
                if (capR == null || picR == null) continue;
                Bounds cb = InRoot(root, capR);
                capBoxes[b.paddle] = cb;
                Check(Mathf.Abs(cb.size.x - .092f) < .006f && Mathf.Abs(cb.size.y - .098f) < .006f,
                    $"{b.paddle}: the cap is {cb.size.x * 1000:0} x {cb.size.y * 1000:0} mm across and up (92 x 98 built, as Buttons 1's), {cb.size.z * 1000:0} mm deep");
                BeverageControl control = controls.FirstOrDefault(c => c.slot.drink.name == "Drink_" + b.drink);
                Check(control != null, $"{b.paddle}: its dispense hit box pours Drink_{b.drink}");
                if (control != null)
                {
                    Bounds hit = InRoot(root, control.transform, control.GetComponent<BoxCollider>());
                    Vector3 off = cb.center - hit.center;
                    Check(Mathf.Abs(off.x) < .012f && Mathf.Abs(off.y) < .012f,
                        $"{b.paddle}: the cap sits on its hit box ({off.x * 1000:+0;-0} mm across, {off.y * 1000:+0;-0} mm up, {off.z * 1000:+0;-0} mm toward the player)");
                    // One picture per drink (his D3): the drink this button pours wears the manifest's picture on its ticket, and
                    // its speech bubble the same (the sheet's drink_* the cap was built from: Tools/UI/drink_pictures.py).
                    string icon = JobTicket.DrinkIconName(control.slot.drink);
                    Check(icon == b.icon && CustomerBrain.OrderIcon(control.slot.drink) == icon,
                        $"{b.paddle}: {control.slot.drink.drinkName}'s ticket and speech bubble wear '{icon}', the picture this cap was built from ('{b.icon}')");
                }
                Check(cb.min.z < -.160f && cb.min.z > -.185f, $"{b.paddle}: the cap's front is {-cb.min.z * 1000:0} mm in front of the dispenser's middle (Buttons 1's was the same; the spouts start at 205)");
                Bounds pb = InRoot(root, picR);
                Check(pb.size.y >= .040f && pb.size.x >= .030f, $"{b.paddle}: its picture is {pb.size.x * 1000:0} x {pb.size.y * 1000:0} mm");
                var pf = picR.GetComponent<MeshFilter>();
                if (pf != null && pf.sharedMesh != null) pictures.Add(pf.sharedMesh);
                capMaterials.Add(capR.sharedMaterial != null ? capR.sharedMaterial.name : "none");
                var printed = paddleT.GetComponentsInChildren<TMP_Text>(true).Where(t => t.gameObject.activeInHierarchy).ToList();
                Check(printed.Count == 0, $"{b.paddle}: no printed word is left on the button ({printed.Count} active; the name is under it now)");
                Transform v1 = paddleT.Find(CapName(b.paddle));
                Check(v1 == null || !v1.gameObject.activeSelf, $"{b.paddle}: Buttons 1's cap is put away ({(v1 == null ? "none" : "inactive")})");
                var old = paddleT.GetComponent<MeshRenderer>();
                Check(old == null || !old.enabled, $"{b.paddle}: the old tile is hidden");
                var motion = paddleT.GetComponent<BeveragePaddleMotion>();
                Check(motion != null && Mathf.Abs(motion.pressedOffset.magnitude - m.pressTravel) < .0005f, $"{b.paddle}: the press is {(motion != null ? motion.pressedOffset.magnitude * 1000 : 0):0.0} mm ({m.pressTravel * 1000:0} built)");
            }
            Check(pictures.Count == 6 && pictures.Select(p => p.vertexCount + "/" + p.name).Distinct().Count() == 6, $"the six pictures are six different shapes ({pictures.Select(p => p.name).Distinct().Count()} distinct of {pictures.Count})");
            Check(capMaterials.Distinct().Count() == 6 && capMaterials.All(n => n.StartsWith("BF_")), "the six caps wear six different machine colours (" + string.Join(", ", capMaterials) + ")");

            // The rail: cheek to cheek, under the caps, in front of every spout, over every nozzle, nothing to aim at. Its own mesh
            // (7 Nov 2026: the plates are its children, so the renderer named as the rail, not the first one found).
            Renderer railR = rail.GetComponentsInChildren<MeshRenderer>(true).FirstOrDefault(r => r.name == m.rail.name);
            Check(railR != null, "the names' rail is under the holder, with its mesh");
            var railModel = AssetDatabase.LoadAssetAtPath<GameObject>(railPath);
            MeshRenderer[] modelRenderers = railModel != null ? railModel.GetComponentsInChildren<MeshRenderer>(true) : new MeshRenderer[0];
            if (railR != null)
            {
                Bounds rb = InRoot(root, railR);
                Check(Mathf.Abs(rb.center.x) < .003f && rb.max.x <= .482f && rb.min.x >= -.482f && rb.size.x > .93f,
                    $"the rail runs cheek to cheek: {rb.min.x * 1000:0} to {rb.max.x * 1000:0} mm across (the cheeks' inner faces at +-474)");
                float capsBottom = capBoxes.Count > 0 ? capBoxes.Values.Min(c => c.min.y) : .415f;
                Check(rb.max.y < capsBottom - .010f, $"the rail is under the caps: its top {rb.max.y * 1000:0} mm up, the caps' bottoms {capsBottom * 1000:0}");
                var spouts = model.GetComponentsInChildren<MeshRenderer>(true).Where(r => r.name.EndsWith("bent dispense spout") || r.name.EndsWith("nozzle collar")).ToList();
                Check(spouts.Count == 12, $"the six spouts and their six nozzle collars are found ({spouts.Count})");
                // 2 Nov 2026 (fix round 2; his Mac, 1 Nov 20:16: "its back at 208 mm in front of the middle, the nearest spout's
                // front at 210"): that front was a nozzle collar's, and the collars stand 291-311 mm up, 45 mm under the rail
                // (356-400). This compared the rail with the most forward point of all twelve at any height, so it failed a rail
                // that touches nothing (BeverageDispenserV2.fbx, read in Blender: the spouts reach 205 mm forward, 201 within the
                // rail's height; the rail's back is at 208). What the check is for: the rail meets no spout and no collar. Each
                // one's box (the dispenser's frame) is under the rail, above it or behind it; the spouts at the rail's own height
                // are named with how far forward they reach.
                var boxes = spouts.Select(r => (name: r.name, box: InRoot(root, r))).ToList();
                var meets = boxes.Where(s => Overlap(s.box, rb)).Select(s => s.name).ToList();
                var atHeight = boxes.Where(s => s.box.max.y > rb.min.y && s.box.min.y < rb.max.y).ToList();
                float nearest = atHeight.Count > 0 ? atHeight.Min(s => s.box.min.z) : 0f;
                Check(spouts.Count > 0 && meets.Count == 0,
                    $"the rail meets no spout and no collar: its back {-rb.max.z * 1000:0} mm in front of the middle, " +
                    (atHeight.Count > 0 ? $"the {atHeight.Count} spout(s) at its height reaching {-nearest * 1000:0} ({(nearest - rb.max.z) * 1000:0.0} mm clear)" : "no spout at its height") +
                    (meets.Count > 0 ? $"; it meets {string.Join(", ", meets)}" : ""));
                float collars = spouts.Where(r => r.name.EndsWith("nozzle collar")).Select(r => InRoot(root, r).max.y).DefaultIfEmpty(.32f).Max();
                Check(rb.min.y > collars + .02f, $"the rail is over the nozzles, the cups' way clear: its bottom {rb.min.y * 1000:0} mm up, the collars' tops {collars * 1000:0}");
                Check(rail.GetComponentsInChildren<Collider>(true).Length == 0, "the rail and its plates have no collider (the aim's targets stay the hit boxes)");
                // 7 Nov 2026 (Round 3, his N2 b): the rail is the machine's own enamel and carries no strip; the names' cream is
                // each plate's field (below). Read from the rail's model as imported, strict as fix round 3's strip check was:
                // the step's own material object, not a stand-in of the same name.
                MeshRenderer modelRail = modelRenderers.FirstOrDefault(r => r.name == m.rail.name);
                Material enamel = materials.TryGetValue(m.rail.material, out Material enamelAsset) ? enamelAsset : null;
                Material[] railWears = modelRail != null ? modelRail.sharedMaterials : new Material[0];
                Check(enamel != null && railWears.Length == 1 && railWears[0] == enamel,
                    $"the rail wears the machine's own {m.rail.material} and nothing else, no strip (it wears " +
                    (modelRail != null ? string.Join(", ", railWears.Select(x => x != null ? x.name : "none")) : "nothing: the rail's model didn't load") + ")");
            }
            // The scene's rail is the model's instance: it and its plates wear what the model wears (an instance already in the
            // scene catches up with a reimport on its own), so long as nothing in the scene overrides a material.
            PropertyModification[] mods = PrefabUtility.GetPropertyModifications(rail);
            bool overridden = mods != null && mods.Any(p => p.propertyPath.StartsWith("m_Materials", StringComparison.Ordinal));
            Check(!overridden, "the scene's rail and its plates override none of the model's materials");

            // The name plates (7 Nov 2026): six on the rail, each centred under its own cap, where the model put it, 26 mm of
            // enamel to the next, rimmed in its cap's own colour (the cap's material object itself) round the step's unlit cream.
            Material2 fieldSpec = m.materials.FirstOrDefault(x => x.name == m.plates.fieldMaterial);
            Material fieldWant = materials.TryGetValue(m.plates.fieldMaterial, out Material fieldAsset) ? fieldAsset : null;
            Shader fieldShader = fieldSpec != null ? Shader.Find(fieldSpec.unlit ? Unlit : Lit) : null;
            bool fieldAsMade = fieldSpec != null && fieldShader != null && Painted(fieldWant, fieldSpec, Hex(fieldSpec.hex), fieldShader);
            Check(fieldAsMade, $"the plates' field is {m.plates.fieldMaterial}, as the manifest says ({(fieldSpec != null && fieldSpec.unlit ? "unlit" : "lit")} " +
                               $"#{fieldSpec?.hex}): {Describe(fieldWant)}, as read back" + (fieldSpec != null && fieldSpec.unlit ? " (unlit: its cream the same in any light)" : ""));
            // The lab's contrast floor (DrinkButtonsCheck.NameContrast), worked out from the colours: the field is unlit, so the
            // café's light and the morning's give it the same cream (the lab photographs it, post-processing and all).
            float inkContrast = fieldSpec != null ? Contrast(Hex(m.words.colour), Hex(fieldSpec.hex)) : 0f;
            Check(fieldSpec != null && fieldSpec.unlit && inkContrast >= DrinkButtonsCheck.NameContrast,
                $"the ink #{m.words.colour} on the plates' unlit cream #{fieldSpec?.hex} reads {inkContrast:0.0}:1 in any light ({DrinkButtonsCheck.NameContrast:0.0}:1 at least)");
            var plateBoxes = new Dictionary<string, Bounds>();
            foreach (var (b, _, cap) in caps)
            {
                string plateName = m.plates.prefix + b.paddle;
                Plate2 built = m.plates.pieces.FirstOrDefault(p => p.paddle == b.paddle);
                Transform plateT = Named(rail.transform, plateName);
                MeshRenderer plateR = plateT != null ? plateT.GetComponent<MeshRenderer>() : null;
                bool showing = plateR != null && plateR.enabled && plateR.gameObject.activeInHierarchy;
                Check(showing && built != null, $"{b.paddle}: its name plate {plateName} is on the rail, showing" + (built == null ? " (NOT in the manifest)" : plateR == null ? " (NOT on the rail: reimport its model)" : ""));
                if (plateR == null || built == null) continue;
                Bounds pb = InRoot(root, plateR);
                plateBoxes[b.paddle] = pb;
                if (capBoxes.TryGetValue(b.paddle, out Bounds capBox))
                    Check(Mathf.Abs(pb.center.x - capBox.center.x) < .003f && pb.max.y < capBox.min.y,
                        $"{b.paddle}: its plate is centred under its own cap ({(pb.center.x - capBox.center.x) * 1000:+0.0;-0.0} mm), its top {pb.max.y * 1000:0} mm up, the cap's bottom {capBox.min.y * 1000:0}");
                Check(Mathf.Abs(pb.size.x - m.plates.across) < .0015f, $"{b.paddle}: its plate is {pb.size.x * 1000:0} mm across ({m.plates.across * 1000:0} x {m.plates.up * 1000:0} built)");
                // Where the model put it, in the dispenser's frame: the import's axes and the rail's turn, both proved at once.
                Check(Mathf.Abs(pb.center.x - built.x) < .0015f && Mathf.Abs(pb.min.y - built.bottom) < .0015f && Mathf.Abs(pb.max.y - built.top) < .0015f
                      && Mathf.Abs(pb.min.z - built.front) < .0015f && Mathf.Abs(pb.max.z - built.back) < .0015f,
                    $"{b.paddle}: its plate is where the model put it: its middle {pb.center.x * 1000:+0;-0} mm across, {pb.min.y * 1000:0}-{pb.max.y * 1000:0} mm up, " +
                    $"{-pb.max.z * 1000:0}-{-pb.min.z * 1000:0} mm in front of the middle (built {built.x * 1000:+0;-0}, {built.bottom * 1000:0}-{built.top * 1000:0}, {-built.back * 1000:0}-{-built.front * 1000:0})");
                Check(pb.min.y >= m.rail.bottomY - .0005f && pb.max.y <= m.rail.topY + .0005f,
                    $"{b.paddle}: its plate is on the rail's face ({pb.min.y * 1000:0}-{pb.max.y * 1000:0} mm up; the rail {m.rail.bottomY * 1000:0}-{m.rail.topY * 1000:0})");
                // Rimmed in its cap's colour: the cap's own material (the machine's BF_<Drink>, the tray's chip), round the step's
                // cream field. Read from the model as imported (the instance wears what the model wears: the override check above).
                MeshRenderer capR = Renderer(cap, Cap2Name(b.paddle));
                Material capMat = capR != null ? capR.sharedMaterial : null;
                MeshRenderer modelPlate = modelRenderers.FirstOrDefault(r => r.name == plateName);
                Material[] plateWears = modelPlate != null ? modelPlate.sharedMaterials : new Material[0];
                Check(capMat != null && fieldWant != null && plateWears.Length == 2 && plateWears.Contains(capMat) && plateWears.Contains(fieldWant),
                    $"{b.paddle}: its plate is rimmed in its cap's own colour ({(capMat != null ? capMat.name : "no cap material")}) round the cream field ({m.plates.fieldMaterial}): it wears " +
                    (modelPlate != null ? string.Join(", ", plateWears.Select(x => x != null ? x.name : "none")) : "nothing (NOT on the rail's model: reimport it)"));
            }
            Check(plateBoxes.Count == 6, $"six name plates, one under each cap ({plateBoxes.Count})");
            for (int i = 0; i + 1 < m.buttons.Length; i++)
            {
                if (!plateBoxes.TryGetValue(m.buttons[i].paddle, out Bounds leftPlate) || !plateBoxes.TryGetValue(m.buttons[i + 1].paddle, out Bounds rightPlate)) continue;
                float fascia = rightPlate.min.x - leftPlate.max.x, wanted = (m.buttons[i + 1].x - m.buttons[i].x) - m.plates.across;
                Check(Mathf.Abs(fascia - wanted) < .002f, $"{m.buttons[i].paddle} and {m.buttons[i + 1].paddle}: {fascia * 1000:0} mm of the rail's enamel between their plates ({wanted * 1000:0} built)");
            }

            // The words (7 Nov 2026: on the plates): each its drink's, in the manifest's font, style and spacing, on its baseline,
            // its letters inside its plate's field and under the rule, centred under its own cap, the manifest's em. Measured on
            // the letters as TextMesh Pro laid them (Letters: the glyphs' own boxes), carried into the dispenser's frame and onto
            // the face (up the face from its middle, as the manifest gives the baseline, the field and the rule).
            float faceTilt = m.face.tiltX * Mathf.Deg2Rad;
            var faceUp = new Vector3(0f, Mathf.Cos(faceTilt), Mathf.Sin(faceTilt));
            var faceMid = new Vector3(0f, m.face.y, m.face.z);
            FontStyles wantStyle = WordStyle(m);
            // The lab's size floor (DrinkButtonsCheck.NamePx) from the game's close-up: each word's em through the close-up
            // camera's own pose at 1080p, measured as the labs measure it (TextMesh Pro's size, the review screen's px1080).
            CinemachineCamera closeUp = CloseUpCamera(stations[0]);
            Check(closeUp != null, "the close-up's camera is found (the dispenser's stationCamera): the names' size is worked out from its pose");
            foreach (var (b, text) in words)
            {
                Check(text != null && text.text == b.word && text.gameObject.activeInHierarchy, $"{b.drinkName}: its name under the cap reads \"{(text != null ? text.text : "nothing")}\" ({b.word} wanted)");
                if (text == null) continue;
                Check(text.font != null && text.font == font, $"{b.word}: in {(font != null ? font.name : "the manifest's font")} (it is in {(text.font != null ? text.font.name : "no font")})");
                Check(text.fontStyle == wantStyle && (m.words.upperCase || text.text != text.text.ToUpperInvariant()),
                    $"{b.word}: in {(m.words.upperCase ? "capitals" : "Title case")}, {(m.words.bold ? "bold" : "not bold")} (style {text.fontStyle}, {wantStyle} wanted): his 19 Oct standard, the word's shape kept");
                Check(Mathf.Abs(text.characterSpacing - m.words.spacing) < .01f,
                    $"{b.word}: its letters spaced {text.characterSpacing:0.#} ({m.words.spacing:0.#} built: +{m.words.spacing / 100f:0.00} em after each)");
                if (!capBoxes.TryGetValue(b.paddle, out Bounds cap)) continue;
                text.ForceMeshUpdate();
                bool inked = Letters(text, out Bounds ink, out float baseline);
                Check(inked, $"{b.word}: TextMesh Pro laid its letters out ({text.textInfo.characterCount} characters)");
                if (!inked) continue;
                Bounds letters = InRoot(root, text.transform, ink);
                float Up(float localX, float localY) => Vector3.Dot(root.InverseTransformPoint(text.transform.TransformPoint(new Vector3(localX, localY, 0f))) - faceMid, faceUp);
                float baseU = Up(0f, baseline), lowU = Up(ink.center.x, ink.min.y), highU = Up(ink.center.x, ink.max.y);
                Check(Mathf.Abs(baseU - m.words.baseline) < .0005f,
                    $"{b.word}: on its baseline, {baseU * 1000:+0.0;-0.0} mm up the face from its middle ({m.words.baseline * 1000:+0.0;-0.0} built: TextMesh Pro's Baseline alignment as FitWord lays it)");
                float centreX = plateBoxes.TryGetValue(b.paddle, out Bounds plateBox) ? plateBox.center.x : b.x;
                float half = m.plates.field / 2f, fieldBottom = -m.plates.fieldUp / 2f, ruleBottom = m.plates.ruleU - m.plates.rule / 2f;
                float spareLeft = letters.min.x - (centreX - half), spareRight = centreX + half - letters.max.x;
                float spareBelow = lowU - fieldBottom, spareAbove = ruleBottom - highU;
                Check(spareLeft >= .001f && spareRight >= .001f && spareBelow >= .001f && spareAbove >= .001f,
                    $"{b.word}: its letters inside its plate's {m.plates.field * 1000:0} x {m.plates.fieldUp * 1000:0} mm field, under the rule: {spareLeft * 1000:0.0} and " +
                    $"{spareRight * 1000:0.0} mm to the field's ends, {spareBelow * 1000:0.0} mm over its bottom, {spareAbove * 1000:0.0} mm under the rule (1 mm at least)");
                Check(Mathf.Abs(letters.center.x - cap.center.x) < .003f, $"{b.word}: centred under its own cap (its letters {(letters.center.x - cap.center.x) * 1000:+0.0;-0.0} mm)");
                Check(letters.max.y < cap.min.y && letters.min.y > m.rail.bottomY,
                    $"{b.word}: under the cap and on the rail ({letters.min.y * 1000:0}-{letters.max.y * 1000:0} mm up; the cap's bottom {cap.min.y * 1000:0}, the rail's {m.rail.bottomY * 1000:0})");
                // The letters' em as drawn: TextMesh Pro's size (a world text's point is a tenth of a unit) times the font's face
                // scale (FitWord). The labs' px to the em are TMP's size: the same since 7 Nov (Oswald's face scale is 1).
                float size = text.fontSize * .1f * text.transform.lossyScale.y / Mathf.Max(1e-6f, root.lossyScale.y);
                float face = FaceScaleOf(text.font, (text.fontStyle & FontStyles.Bold) != 0);
                float em = size * face;
                Check(Mathf.Abs(em - m.words.em) < .0005f,
                    $"{b.word}: its letters {em * 1000:0.0} mm to the em as drawn ({m.words.em * 1000:0} built; TextMesh Pro size {size * 1000:0.0} mm at the font's {face:0.00} face scale)");
                if (closeUp != null)
                {
                    float px = PxAt1080(text.transform.TransformPoint(Vector3.zero), text.transform.TransformPoint(new Vector3(0f, text.fontSize * .1f, 0f)),
                        closeUp.transform.position, closeUp.transform.rotation, closeUp.Lens.FieldOfView);
                    Check(px >= DrinkButtonsCheck.NamePx,
                        $"{b.word}: {px:0.0} px to the em at 1080p from the close-up's own pose ({DrinkButtonsCheck.NamePx:0} at least; the lab photographs it there and in first person)");
                }
            }
            if (failures > 0) throw new InvalidOperationException($"{failures} check(s) failed, so this run's change to the scene is undone and the scene isn't saved.");

            Undo.CollapseUndoOperations(group);
            if (changes > 0) EditorSceneManager.MarkSceneDirty(scene);
            AssetDatabase.SaveAssets();

            report.AppendLine().AppendLine("Photos");
            Photos(stations[0], folder, report);

            // The last line carries PASS, the lab queue's own word (LabQueue.PassPattern, case-sensitive), and "All N checks
            // passed". 7 Nov 2026: the queue reads the FIRST line of the first message its pattern matches, and the report used to
            // be logged whole first, its last line this one: the queue read "[Drink buttons] Buttons 2" and counted a failure. So
            // the report goes to the console without its last line, then the last line alone (report.txt has both). "Save the
            // scene" whenever it is unsaved, an earlier run's work included (2 Nov 2026, fix round 3: a run that changes
            // nothing on a scene an earlier run left unsaved still says so).
            string save = changes > 0 || scene.isDirty ? " Save the scene." : " (Already done.)";
            string line = $"{Tag}{Title2}: PASS: {changes} change(s). All {passes} checks passed.{save} {folder}";
            Debug.Log(report.ToString().TrimEnd());
            report.AppendLine().AppendLine(line);
            File.WriteAllText(Path.Combine(folder, "report.txt"), report.ToString());
            Debug.Log(line);
        }
        catch (Exception e)
        {
            // Only this run's own Undo group is undone: an earlier run's caps, rail and words stay as they were. The materials
            // and model imports are assets and stay as this run left them (2 Nov 2026, fix round 3: said, not just done).
            if (began) { Undo.RevertAllDownToGroup(group); report.AppendLine("  (this run's change to the scene is undone, an earlier run's stays; the scene isn't saved; materials and model imports, being assets, stay)"); }
            string line = $"{Tag}{Title2}: FAILED: {e.Message} {folder}";
            if (!(e is InvalidOperationException)) report.AppendLine(e.ToString());
            Debug.LogError(report.ToString().TrimEnd());
            report.AppendLine().AppendLine(line);
            File.WriteAllText(Path.Combine(folder, "report.txt"), report.ToString());
            Debug.LogError(line);
        }
    }

    [MenuItem(Menu2, true)]
    static bool Buttons2Valid() => !EditorApplication.isPlayingOrWillChangePlaymode;

    // The machine's own materials (BF_<Drink>, BF_Cream: the installer's, never remade) and the pictures' DB2_ ones, made
    // from the manifest's colours, or brought to them when the models were re-exported with new ones.
    // 2 Nov 2026 (fix round 3, second pass; his Mac at 01:33: "the names' strip wears DB2_NameStrip ... NOT glowing as the
    // manifest says"). A material is made BLANK, imported once, then painted, saved, imported again and read back. URP's
    // material postprocessor can treat a material it hasn't stamped (its AssetVersion sub-asset) as an old one on its next
    // import and run its upgrades on it, the third converting _EmissionColor from sRGB to linear; the first pass wrote the
    // glow before that first import (CreateAsset). Painted after it, a material keeps what is written (CafeKitSteps makes
    // its materials in this order), and the read-back after a second import proves it. A glowing material already in the
    // project (01:33 made DB2_NameStrip) goes through that first import too before it is judged. The materials are assets:
    // a run that fails undoes its scene changes, and the materials stay as made.
    static Dictionary<string, Material> Materials2(Manifest2 m, StringBuilder report, ref int changes)
    {
        var result = new Dictionary<string, Material>();
        foreach (Material2 mm in m.machineMaterials)
        {
            string path = MaterialFolder + "/" + mm.name + ".mat";
            result[mm.name] = AssetDatabase.LoadAssetAtPath<Material>(path) ?? throw new InvalidOperationException(path + " is missing: run Fixit Fidget > Content > Install six-drink dispenser first.");
        }
        var lit = Shader.Find(Lit) ?? throw new InvalidOperationException("The Universal Render Pipeline's Lit shader isn't in the project.");
        var unlit = Shader.Find(Unlit) ?? throw new InvalidOperationException("The Universal Render Pipeline's Unlit shader isn't in the project.");
        foreach (Material2 pm in m.materials)
        {
            string path = MaterialFolder + "/" + pm.name + ".mat";
            Color colour = Hex(pm.hex);
            Shader want = pm.unlit ? unlit : lit;
            string kind = (pm.unlit ? " (unlit)" : "") + (Glows(pm) ? $", glowing #{pm.emission} x {pm.emissionLinear:0.00}" : "");
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            bool fresh = mat == null;
            if (fresh)
            {
                AssetDatabase.CreateAsset(new Material(want) { name = pm.name }, path);
                mat = Settled(path);
            }
            else if (Glows(pm) || mat.shader != want) mat = Settled(path);
            if (fresh || !Painted(mat, pm, colour, want))
            {
                Paint(mat, pm, colour, want, fresh);
                EditorUtility.SetDirty(mat);
                AssetDatabase.SaveAssetIfDirty(mat);
                // Read back from the disk: imported again (the postprocessor would change an unstamped one now, and it shows).
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate | ImportAssetOptions.ForceSynchronousImport);
                mat = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (!Painted(mat, pm, colour, want))
                    throw new InvalidOperationException($"{pm.name}: painted #{pm.hex}{kind}, saved and imported again, it reads {Describe(mat)}.");
                changes++;
                report.AppendLine(fresh ? $"  made {pm.name} #{pm.hex}{kind} ({pm.why}); as read back: {Describe(mat)}"
                                        : $"  {pm.name}: brought to #{pm.hex}{kind} (the manifest's); as read back: {Describe(mat)}");
            }
            else if (Glows(pm) || pm.unlit) report.AppendLine($"  {pm.name}: already #{pm.hex}{kind}; as read back: {Describe(mat)}");
            result[pm.name] = mat;
        }
        return result;
    }

    // A material asset saved as it is and imported once, so URP's postprocessor has stamped it (and done whatever it does
    // to an unstamped one) before it is painted; the stamp saved with it.
    static Material Settled(string path)
    {
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat != null) AssetDatabase.SaveAssetIfDirty(mat);
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate | ImportAssetOptions.ForceSynchronousImport);
        mat = AssetDatabase.LoadAssetAtPath<Material>(path) ?? throw new InvalidOperationException(path + " didn't import.");
        EditorUtility.SetDirty(mat);
        AssetDatabase.SaveAssetIfDirty(mat);
        return mat;
    }

    // The manifest's shader, colour, finish (a new or newly turned one) and glow on a material. Turned to another shader
    // (01:33's DB2_NameStrip, Lit, to Unlit), its old keywords go and nothing of it is baked.
    static void Paint(Material mat, Material2 pm, Color colour, Shader want, bool fresh)
    {
        bool turned = mat.shader != want;
        if (turned)
        {
            mat.shader = want;
            foreach (string keyword in mat.shaderKeywords) mat.DisableKeyword(keyword);
            mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.EmissiveIsBlack;
        }
        mat.color = colour;
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", colour);
        if (fresh || turned)
        {
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", pm.metallic);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", pm.smoothness);
        }
        SetGlow(mat, pm);
    }

    static bool Painted(Material mat, Material2 pm, Color colour, Shader want) =>
        mat != null && mat.shader == want && Near(mat.HasProperty("_BaseColor") ? mat.GetColor("_BaseColor") : mat.color, colour) && GlowIsRight(mat, pm);

    static string Describe(Material mat) =>
        mat == null ? "nothing" : $"{(mat.shader != null ? mat.shader.name : "no shader")} #{ColorUtility.ToHtmlStringRGB(mat.HasProperty("_BaseColor") ? mat.GetColor("_BaseColor") : mat.color)}, {GlowWords(mat)}";

    static string GlowWords(Material mat)
    {
        if (mat == null || !mat.HasProperty("_EmissionColor")) return "no emission";
        Color c = mat.GetColor("_EmissionColor");
        return $"_EMISSION {(mat.IsKeywordEnabled("_EMISSION") ? "on" : "off")}, _EmissionColor ({c.r:0.000}, {c.g:0.000}, {c.b:0.000})";
    }

    // ---- a material's own light (2 Nov 2026, fix round 3: the names' strip). URP Lit's emission, added to whatever the room
    // gives the surface. The manifest says it in linear terms: the glow colour's linear value times emissionLinear, the same
    // radiance the Blender review renders give it.
    // URP Lit's _EmissionColor is an [HDR] colour. Unity 6's Material.SetColor takes a value for such a property as sRGB and,
    // in a linear project (this one), converts it to linear BEFORE STORING it ("If this method's target property is in gamma
    // space and the project is in linear space, value is converted to linear space before being stored"; an [HDR] colour is
    // one such). So the step SETS the linear value's sRGB (GlowToSet), the material STORES the linear value, and the shader
    // gets that. Second pass (his Mac, 01:33: "NOT glowing as the manifest says"): the check compared what GetColor read back
    // (the stored, linear value) with what it had set (the sRGB one): the material was right and the check misread it. Now
    // the check compares with what a fresh URP Lit material holds after the same SetColor, measured in the step on a
    // throwaway material (GlowStored): whatever way Unity stores or reads an [HDR] colour, the two are read the same way.

    static bool Glows(Material2 pm) => !string.IsNullOrEmpty(pm.emission) && pm.emissionLinear > 0f;

    /// <summary>The linear emission the manifest asks for (black for none).</summary>
    static Color GlowLinear(Material2 pm)
    {
        if (!Glows(pm)) return Color.black;
        Color hue = Hex(pm.emission).linear;
        return new Color(hue.r * pm.emissionLinear, hue.g * pm.emissionLinear, hue.b * pm.emissionLinear, 1f);
    }

    /// <summary>What the step passes to SetColor("_EmissionColor") so the shader gets GlowLinear: its sRGB in a linear project.</summary>
    static Color GlowToSet(Material2 pm)
    {
        Color linear = GlowLinear(pm);
        return QualitySettings.activeColorSpace == ColorSpace.Linear ? linear.gamma : linear;
    }

    static readonly Dictionary<string, Color> storedGlows = new Dictionary<string, Color>();

    /// <summary>
    /// What a URP Lit material holds as its _EmissionColor (as GetColor reads it) once GlowToSet is set on it: measured on a
    /// throwaway material of the same shader, so the check reads a real material and its expectation the same way.
    /// </summary>
    static Color GlowStored(Material2 pm, Shader shader)
    {
        string key = (shader != null ? shader.name : "") + "|" + pm.emission + "|" + pm.emissionLinear.ToString("R", CultureInfo.InvariantCulture);
        if (storedGlows.TryGetValue(key, out Color known)) return known;
        Color stored = GlowToSet(pm);
        if (shader != null)
        {
            var probe = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
            try
            {
                if (probe.HasProperty("_EmissionColor"))
                {
                    probe.SetColor("_EmissionColor", GlowToSet(pm));
                    stored = probe.GetColor("_EmissionColor");
                }
            }
            finally { Object.DestroyImmediate(probe); }
        }
        storedGlows[key] = stored;
        return stored;
    }

    // A model imported with the step's materials, bound for certain (2 Nov 2026, fix round 3, second pass): K's Import maps
    // them by name and imports it again; then the model is read back, and every slot must wear the step's own material, the
    // object itself. A slot still wearing a stand-in (the import's own material of that name, as when the model was
    // reimported before its material existed: his Mac at 01:33) gets a remap of its own and one more import; still wrong,
    // the step stops.
    static void Bind(string path, Dictionary<string, Material> materials, StringBuilder report, ref int changes)
    {
        Import(path, materials, report, ref changes);
        List<string> wrong = NotBound(path, materials);
        if (wrong.Count == 0) return;
        var importer = AssetImporter.GetAtPath(path) as ModelImporter ?? throw new InvalidOperationException(path + " didn't import as a model.");
        foreach (string name in wrong)
            if (materials.TryGetValue(name, out Material target)) importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), name), target);
        importer.SaveAndReimport();
        List<string> still = NotBound(path, materials);
        if (still.Count > 0) throw new InvalidOperationException($"{Path.GetFileName(path)} still wears {string.Join(", ", still)} after its import, not the step's own material(s).");
        changes++;
        report.AppendLine($"  {Path.GetFileName(path)}: {string.Join(", ", wrong)} bound to the step's own material(s) by a remap of their own and a second import");
    }

    // The slots of a model, as imported, that don't wear the step's own material ("(empty)" for an empty slot).
    static List<string> NotBound(string path, Dictionary<string, Material> materials)
    {
        var wrong = new List<string>();
        GameObject model = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (model == null) { wrong.Add("(the model didn't load)"); return wrong; }
        foreach (Renderer r in model.GetComponentsInChildren<Renderer>(true))
            foreach (Material mat in r.sharedMaterials)
            {
                if (mat == null) wrong.Add("(empty)");
                else if (!materials.TryGetValue(mat.name, out Material want) || mat != want) wrong.Add(mat.name);
            }
        return wrong;
    }

    static void SetGlow(Material mat, Material2 pm)
    {
        if (!mat.HasProperty("_EmissionColor")) return;
        bool glows = Glows(pm);
        mat.SetColor("_EmissionColor", GlowToSet(pm));
        if (glows) mat.EnableKeyword("_EMISSION");
        else mat.DisableKeyword("_EMISSION");
        // Its own light only: nothing baked from it (the café's light is the daylight script's, live).
        mat.globalIlluminationFlags = glows ? MaterialGlobalIlluminationFlags.None : MaterialGlobalIlluminationFlags.EmissiveIsBlack;
    }

    // Strict: the keyword on, and the colour exactly what a material holds after the step's SetColor (GlowStored).
    static bool GlowIsRight(Material mat, Material2 pm)
    {
        if (mat == null) return false;
        if (!mat.HasProperty("_EmissionColor")) return !Glows(pm);
        if (!Glows(pm)) return !mat.IsKeywordEnabled("_EMISSION");
        return mat.IsKeywordEnabled("_EMISSION") && Near(mat.GetColor("_EmissionColor"), GlowStored(pm, mat.shader));
    }

    // A cap under its paddle at the paddle's origin, turned as the root is plus 180 degrees about Y, life size: Buttons 1's
    // Fit for any cap model (Buttons 2's too), and the paddle's press set to the manifest's travel.
    static GameObject FitCap(Transform root, Transform paddle, BeveragePaddleMotion motion, string capName, string modelPath, float press,
        StringBuilder report, ref int changes)
    {
        Transform have = paddle.Find(capName);
        GameObject cap;
        if (have != null)
        {
            cap = have.gameObject;
            if (!cap.activeSelf)
            {
                Undo.RecordObject(cap, "Drink buttons - " + capName);
                cap.SetActive(true);
                changes++;
                report.AppendLine($"  {paddle.name}: {capName} shown again");
            }
            else report.AppendLine($"  {paddle.name}: {capName} is already under it");
        }
        else
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(modelPath) ?? throw new InvalidOperationException(modelPath + " didn't import.");
            cap = (GameObject)PrefabUtility.InstantiatePrefab(asset, paddle.gameObject.scene);
            Undo.RegisterCreatedObjectUndo(cap, "Drink buttons - " + capName);
            cap.name = capName;
            cap.transform.SetPositionAndRotation(paddle.position, root.rotation * Quaternion.Euler(0f, 180f, 0f));
            cap.transform.SetParent(paddle, true);
            Vector3 ls = paddle.lossyScale;
            cap.transform.localScale = new Vector3(1f / ls.x, 1f / ls.y, 1f / ls.z);
            changes++;
            report.AppendLine($"  {paddle.name}: {capName} placed under it at {V(cap.transform.localPosition)}, turned {V(cap.transform.localRotation.eulerAngles)}, scale {cap.transform.localScale.x:0.###}");
        }
        Vector3 travel = paddle.parent.InverseTransformVector(root.forward * press);
        if ((motion.pressedOffset - travel).magnitude > .0002f)
        {
            Undo.RecordObject(motion, "Drink buttons - the press");
            Vector3 was = motion.pressedOffset;
            motion.pressedOffset = travel;
            EditorUtility.SetDirty(motion);
            changes++;
            report.AppendLine($"  {paddle.name}: the press is {press * 1000:0} mm (was {was.magnitude * 1000:0.0})");
        }
        return cap;
    }

    // Buttons 1's cap (DB_Cap_<Name>, the 26 Oct pictures): put away, never deleted (Undo, and the old look is a toggle away).
    static void RetireV1Cap(Transform paddle, string paddleName, StringBuilder report, ref int changes)
    {
        Transform v1 = paddle.Find(CapName(paddleName));
        if (v1 == null || !v1.gameObject.activeSelf) return;
        Undo.RecordObject(v1.gameObject, "Drink buttons - retire " + v1.name);
        v1.gameObject.SetActive(false);
        changes++;
        report.AppendLine($"  {v1.name}: inactive (Buttons 1's cap)");
    }

    // The holder under the dispenser's root, in the root's own frame: the rail and the words live in it.
    static Transform Holder(Transform root, StringBuilder report, ref int changes)
    {
        Transform h = root.Find(NamesHolder);
        if (h == null)
        {
            var go = new GameObject(NamesHolder);
            Undo.RegisterCreatedObjectUndo(go, "Drink buttons - " + NamesHolder);
            go.transform.SetParent(root, false);
            go.transform.localPosition = Vector3.zero;
            go.transform.localRotation = Quaternion.identity;
            go.transform.localScale = Vector3.one;
            changes++;
            report.AppendLine($"  {NamesHolder}: made under {root.name}");
            return go.transform;
        }
        if (!h.gameObject.activeSelf)
        {
            Undo.RecordObject(h.gameObject, "Drink buttons - " + NamesHolder);
            h.gameObject.SetActive(true);
            changes++;
        }
        if (h.localPosition != Vector3.zero || h.localRotation != Quaternion.identity || h.localScale != Vector3.one)
        {
            Undo.RecordObject(h, "Drink buttons - " + NamesHolder);
            h.localPosition = Vector3.zero;
            h.localRotation = Quaternion.identity;
            h.localScale = Vector3.one;
            changes++;
        }
        return h;
    }

    // The rail: the machine's frame under the root, turned 180 degrees about Y (every Blender piece), life size; no collider.
    static GameObject FitRail(Transform holder, string path, string name, StringBuilder report, ref int changes)
    {
        Transform have = holder.Find(name);
        GameObject rail;
        if (have != null)
        {
            rail = have.gameObject;
            report.AppendLine($"  {name}: already under {NamesHolder}");
        }
        else
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(path) ?? throw new InvalidOperationException(path + " didn't import.");
            rail = (GameObject)PrefabUtility.InstantiatePrefab(asset, holder.gameObject.scene);
            Undo.RegisterCreatedObjectUndo(rail, "Drink buttons - " + name);
            rail.name = name;
            rail.transform.SetParent(holder, false);
            changes++;
            report.AppendLine($"  {name}: placed under {NamesHolder}");
        }
        if (!rail.activeSelf)
        {
            Undo.RecordObject(rail, "Drink buttons - " + name);
            rail.SetActive(true);
            changes++;
        }
        Vector3 ls = holder.lossyScale;
        var scale = new Vector3(1f / ls.x, 1f / ls.y, 1f / ls.z);
        Quaternion turn = Quaternion.Euler(0f, 180f, 0f);
        if (rail.transform.localPosition.sqrMagnitude > 1e-10f || Quaternion.Angle(rail.transform.localRotation, turn) > .01f || (rail.transform.localScale - scale).sqrMagnitude > 1e-10f)
        {
            Undo.RecordObject(rail.transform, "Drink buttons - " + name);
            rail.transform.localPosition = Vector3.zero;
            rail.transform.localRotation = turn;
            rail.transform.localScale = scale;
            changes++;
            report.AppendLine($"  {name}: at the machine's origin, turned 180 degrees about Y");
        }
        foreach (Collider c in rail.GetComponentsInChildren<Collider>(true))
        {
            Undo.DestroyObjectImmediate(c);
            changes++;
        }
        return rail;
    }

    // One word on its name plate (the rail's strip until 7 Nov 2026): TextMesh Pro in the world, so every lab photo measures it
    // like any word on the screen. Since 7 Nov: the manifest's font (Oswald SemiBold), style (Title case, not bold) and
    // spacing, set on its baseline: TMP's Baseline alignment puts the line's baseline at the box's middle, and the box's
    // middle goes where the manifest puts the baseline, up the plate's face (Center would centre Oswald's line box, 1.193 em
    // over the baseline and 0.289 under it, so the letters would sit where the box says, not where the plate wants them).
    static TextMeshPro FitWord(Transform holder, Button2 b, Manifest2 m, TMP_FontAsset font, StringBuilder report, ref int changes)
    {
        string name = WordName(b.drinkName);
        Transform have = holder.Find(name);
        TextMeshPro text = have != null ? have.GetComponent<TextMeshPro>() : null;
        if (text == null)
        {
            if (have != null) throw new InvalidOperationException($"{NamesHolder}/{name} isn't a TextMesh Pro text: take it out by hand first.");
            var go = new GameObject(name, typeof(RectTransform));
            Undo.RegisterCreatedObjectUndo(go, "Drink buttons - " + name);
            go.transform.SetParent(holder, false);
            text = go.AddComponent<TextMeshPro>();
            changes++;
            report.AppendLine($"  {name}: made");
        }
        FontStyles style = WordStyle(m);
        // The manifest's em is the letters' em as drawn. TextMesh Pro draws a font asset's letters at its face scale (1 for the
        // names' Oswald since 7 Nov; 1.12 for the UI font, Baloo 2, before), so the size is that much smaller. 2 Nov 2026 (fix
        // round 2; his Mac, 1 Nov 20:16: "Americano: inside its section (152 of 150 mm)"): without it a 28 mm size drew 31.4 mm
        // letters, and "Americano" (4.85 em) ran 152 mm, past its 150 mm section.
        float scale = m.words.em / (WordPoints * .1f * FaceScaleOf(font, m.words.bold));
        Color ink = Hex(m.words.colour);
        float tilt = m.face.tiltX;
        // On the plate's face: the face's middle, out along its normal (up and toward the player, -z) to just in front of the
        // plate's field, then up the face (up and back, +z: the text's own up once tipped) to the baseline.
        var normal = new Vector3(0f, Mathf.Sin(tilt * Mathf.Deg2Rad), -Mathf.Cos(tilt * Mathf.Deg2Rad));
        var up = new Vector3(0f, Mathf.Cos(tilt * Mathf.Deg2Rad), Mathf.Sin(tilt * Mathf.Deg2Rad));
        Vector3 at = new Vector3(b.x, m.face.y, m.face.z) + normal * m.face.lift + up * m.words.baseline;
        Quaternion turn = Quaternion.Euler(tilt, 0f, 0f);
        var box = new Vector2(m.words.section / scale, m.face.length / scale);
        RectTransform rt = text.rectTransform;
        MeshRenderer renderer = text.GetComponent<MeshRenderer>();
        bool same = text.text == b.word && text.font == font && Mathf.Approximately(text.fontSize, WordPoints) && !text.enableAutoSizing
                    && text.fontStyle == style && Mathf.Approximately(text.characterSpacing, m.words.spacing) && Near(text.color, ink)
                    && text.alignment == TextAlignmentOptions.Baseline
                    && text.textWrappingMode == TextWrappingModes.NoWrap && text.overflowMode == TextOverflowModes.Overflow && !text.richText
                    && (rt.sizeDelta - box).sqrMagnitude < 1e-8f && (rt.localPosition - at).sqrMagnitude < 1e-12f
                    && Quaternion.Angle(rt.localRotation, turn) < .01f && (rt.localScale - Vector3.one * scale).sqrMagnitude < 1e-12f
                    && (renderer == null || (renderer.shadowCastingMode == UnityEngine.Rendering.ShadowCastingMode.Off && !renderer.receiveShadows));
        if (!same)
        {
            Undo.RecordObject(text, "Drink buttons - " + name);
            Undo.RecordObject(rt, "Drink buttons - " + name);
            text.text = b.word;
            text.font = font;
            text.enableAutoSizing = false;
            text.fontSize = WordPoints;
            text.fontStyle = style;
            text.characterSpacing = m.words.spacing;
            text.color = ink;
            text.alignment = TextAlignmentOptions.Baseline;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.overflowMode = TextOverflowModes.Overflow;
            text.richText = false;
            rt.sizeDelta = box;
            rt.localPosition = at;
            rt.localRotation = turn;
            rt.localScale = Vector3.one * scale;
            if (renderer != null)
            {
                Undo.RecordObject(renderer, "Drink buttons - " + name);
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                renderer.receiveShadows = false;
            }
            EditorUtility.SetDirty(text);
            changes++;
            report.AppendLine($"  {name}: \"{b.word}\" on the {b.paddle} plate in {(font != null ? font.name : "no font")}, its letters {m.words.em * 1000:0} mm to the em " +
                              $"(TextMesh Pro size {scale * WordPoints * 100f:0.0} mm), spaced {m.words.spacing:0.#}, its baseline at {V(at)} in the dispenser's frame " +
                              $"({m.words.baseline * 1000:+0.0;-0.0} mm up the face), tipped {tilt:0.0} degrees");
        }
        text.ForceMeshUpdate();
        return text;
    }

    // The words' style from the manifest: bold or not, capitals or as written (since 7 Nov 2026 neither: Title case, as his
    // 19 Oct standard reads every word at a glance).
    static FontStyles WordStyle(Manifest2 m) =>
        (m.words.bold ? FontStyles.Bold : FontStyles.Normal) | (m.words.upperCase ? FontStyles.UpperCase : FontStyles.Normal);

    // The names' font (7 Nov 2026): the manifest's asset by its path (Oswald SemiBold, which OswaldFontSteps makes; made here
    // when it isn't there yet), or a Resources path as the manifest had before. Strict: until 7 Nov a missing font fell back to
    // TextMesh Pro's default, and six words in LiberationSans would have passed every check here.
    static TMP_FontAsset NamesFont(Manifest2 m, StringBuilder report, ref int changes)
    {
        string path = m.words.font ?? "";
        TMP_FontAsset font;
        if (path.StartsWith("Assets/", StringComparison.Ordinal))
        {
            font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path);
            if (font == null && path == OswaldFontSteps.AssetPath)
            {
                var log = new StringBuilder();
                font = OswaldFontSteps.LoadOrMake(log, out bool made);
                if (made) changes++;
                report.Append(log);
            }
        }
        else font = Resources.Load<TMP_FontAsset>(path);
        if (font == null)
            throw new InvalidOperationException($"The names' font isn't there ({path}): run Fixit Fidget › Drinks › Font - Oswald for the names under the caps first.");
        if (path == OswaldFontSteps.AssetPath)
        {
            List<string> problems = OswaldFontSteps.Problems(font, out int _);
            if (problems.Count > 0) throw new InvalidOperationException($"The names' font {path} isn't right: {string.Join("; ", problems)}.");
        }
        report.AppendLine($"  the names' font: {font.name} ({path}), face scale {font.faceInfo.scale:0.##}");
        return font;
    }

    // The dispenser's close-up camera (its StationInteractable's stationCamera, as Photos finds it), or null.
    static CinemachineCamera CloseUpCamera(BeverageStation station)
    {
        StationInteractable interactable = station.GetComponent<StationInteractable>();
        if (interactable == null) return null;
        return new SerializedObject(interactable).FindProperty("stationCamera")?.objectReferenceValue as CinemachineCamera;
    }

    // A world segment's length in pixels on a 1080-pixel-tall screen, seen from a camera pose with that vertical field of view
    // (a pinhole, as Unity's perspective camera): what the review screen's px1080 reads in a photo from that pose.
    static float PxAt1080(Vector3 a, Vector3 b, Vector3 eye, Quaternion look, float fovDegrees)
    {
        float focal = 540f / Mathf.Tan(fovDegrees * .5f * Mathf.Deg2Rad);
        Quaternion into = Quaternion.Inverse(look);
        Vector3 pa = into * (a - eye), pb = into * (b - eye);
        if (pa.z <= 1e-4f || pb.z <= 1e-4f) return 0f;
        var sa = new Vector2(pa.x / pa.z, pa.y / pa.z) * focal;
        var sb = new Vector2(pb.x / pb.z, pb.y / pb.z) * focal;
        return (sa - sb).magnitude;
    }

    // WCAG 2 contrast of two sRGB colours (the review screen's own formula).
    static float Contrast(Color a, Color b)
    {
        float Linear(float c) => c <= .03928f ? c / 12.92f : Mathf.Pow((c + .055f) / 1.055f, 2.4f);
        float Luminance(Color c) => .2126f * Linear(c.r) + .7152f * Linear(c.g) + .0722f * Linear(c.b);
        float la = Luminance(a), lb = Luminance(b);
        return (Mathf.Max(la, lb) + .05f) / (Mathf.Min(la, lb) + .05f);
    }

    // A text's letters as drawn: the union of its visible glyphs' own boxes (their outlines' bounds, from each glyph's metrics,
    // without the atlas padding TextMesh Pro's quads carry), in the text's local space, and the first visible letter's baseline
    // there. TMP's textBounds is the line's box (Oswald's reaches 1.193 em over the baseline and 0.289 under it), not the
    // letters: a word inside its plate's field is a question about the letters.
    static bool Letters(TMP_Text text, out Bounds ink, out float baseline)
    {
        ink = default;
        baseline = 0f;
        bool any = false;
        TMP_TextInfo info = text.textInfo;
        if (info == null || info.characterInfo == null) return false;
        for (int i = 0; i < info.characterCount && i < info.characterInfo.Length; i++)
        {
            TMP_CharacterInfo c = info.characterInfo[i];
            if (!c.isVisible || c.textElement == null || c.textElement.glyph == null) continue;
            UnityEngine.TextCore.GlyphMetrics g = c.textElement.glyph.metrics;
            float x0 = c.origin + g.horizontalBearingX * c.scale, x1 = x0 + g.width * c.scale;
            float y1 = c.baseLine + g.horizontalBearingY * c.scale, y0 = y1 - g.height * c.scale;
            var box = new Bounds(new Vector3((x0 + x1) * .5f, (y0 + y1) * .5f, 0f), new Vector3(x1 - x0, y1 - y0, 0f));
            if (any) ink.Encapsulate(box);
            else { ink = box; baseline = c.baseLine; any = true; }
        }
        return any;
    }

    // A renderer's mesh box (or a collider's, or a text's), in the dispenser root's own frame: its eight corners carried from
    // their own transform, so a turned dispenser doesn't fatten the box as a world-space one would.
    static Bounds InRoot(Transform root, Renderer r)
    {
        var mf = r.GetComponent<MeshFilter>();
        return mf != null && mf.sharedMesh != null ? InRoot(root, r.transform, mf.sharedMesh.bounds) : WorldToRoot(root, r.bounds);
    }

    static Bounds InRoot(Transform root, Transform t, BoxCollider box) =>
        box != null ? InRoot(root, t, new Bounds(box.center, box.size)) : new Bounds(root.InverseTransformPoint(t.position), Vector3.zero);

    static Bounds InRoot(Transform root, Transform t, Bounds local)
    {
        Bounds b = default;
        for (int i = 0; i < 8; i++)
        {
            Vector3 c = new Vector3((i & 1) == 0 ? local.min.x : local.max.x, (i & 2) == 0 ? local.min.y : local.max.y, (i & 4) == 0 ? local.min.z : local.max.z);
            Vector3 p = root.InverseTransformPoint(t.TransformPoint(c));
            if (i == 0) b = new Bounds(p, Vector3.zero); else b.Encapsulate(p);
        }
        return b;
    }

    static Bounds WorldToRoot(Transform root, Bounds world)
    {
        Bounds b = default;
        for (int i = 0; i < 8; i++)
        {
            Vector3 c = new Vector3((i & 1) == 0 ? world.min.x : world.max.x, (i & 2) == 0 ? world.min.y : world.max.y, (i & 4) == 0 ? world.min.z : world.max.z);
            Vector3 p = root.InverseTransformPoint(c);
            if (i == 0) b = new Bounds(p, Vector3.zero); else b.Encapsulate(p);
        }
        return b;
    }

    static Color Hex(string hex)
    {
        string h = (hex ?? "").TrimStart('#');
        if (h.Length < 6) return Color.magenta;
        return new Color32(Convert.ToByte(h.Substring(0, 2), 16), Convert.ToByte(h.Substring(2, 2), 16), Convert.ToByte(h.Substring(4, 2), 16), 255);
    }

    static bool Near(Color a, Color b) => Mathf.Abs(a.r - b.r) < .004f && Mathf.Abs(a.g - b.g) < .004f && Mathf.Abs(a.b - b.b) < .004f && Mathf.Abs(a.a - b.a) < .004f;

    // Two boxes share some of their insides (touching faces don't count; Bounds.Intersects counts them).
    static bool Overlap(Bounds a, Bounds b) =>
        a.min.x < b.max.x && a.max.x > b.min.x && a.min.y < b.max.y && a.max.y > b.min.y && a.min.z < b.max.z && a.max.z > b.min.z;

    /// <summary>
    /// How much bigger than its size TextMesh Pro draws a font asset's letters: its face scale (FaceInfo.scale), the bold
    /// weight's own when the text is bold and the asset has one (TMP then draws that asset's glyphs). The UI font's is 1.12
    /// (UiFontSteps.FaceScale: Baloo 2's x-height matched to LiberationSans'); TMP's default font's 1.
    /// </summary>
    public static float FaceScaleOf(TMP_FontAsset font, bool bold)
    {
        if (font == null) return 1f;
        TMP_FontAsset drawn = font;
        TMP_FontWeightPair[] weights = bold ? font.fontWeightTable : null;
        if (weights != null && weights.Length > 7 && weights[7].regularTypeface != null) drawn = weights[7].regularTypeface;
        float scale = drawn.faceInfo.scale;
        return scale > 0f ? scale : 1f;
    }

    // ------------------------------------------------------------------ the lab

    [MenuItem(Menu + "Lab - The machine's buttons (drives itself)")]
    static void LabMenu()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        if (SceneManager.GetActiveScene().path != AcesCafeLayoutSetup.ScenePath)
        {
            Debug.LogError(Tag + "Open the café scene (" + AcesCafeLayoutSetup.ScenePath + ") first.");
            return;
        }
        string path = Path.Combine(Application.persistentDataPath, CafeLab.SaveFileName);
        SaveCheckpointStorage.Write(path, new SaveData());   // a fresh game: Day 1's morning, in the lab's own save
        PlayerPrefs.SetInt(CafeLab.PendingKey, 1);
        PlayerPrefs.SetInt(CafeLab.AutopilotKey, 0);
        PlayerPrefs.SetInt(DrinkButtonsCheck.PendingKey, 1);
        PlayerPrefs.Save();
        Debug.Log(Tag + "The machine's buttons: a lab session on a fresh Day 1 that drives itself with a virtual gamepad. Keep the Game view " +
                  $"in front and leave the mouse and keyboard alone until it reports (about a minute). Test save {path}; your playtest save is not used.");
        EditorApplication.EnterPlaymode();
    }

    [MenuItem(Menu + "Lab - The machine's buttons (drives itself)", true)]
    static bool LabValid() => !EditorApplication.isPlayingOrWillChangePlaymode;

    // A check asked for that never became a Play session must not run in the next lab session.
    [InitializeOnLoadMethod]
    static void ClearStaleRequest()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        if (PlayerPrefs.HasKey(DrinkButtonsCheck.PendingKey)) { PlayerPrefs.DeleteKey(DrinkButtonsCheck.PendingKey); PlayerPrefs.Save(); }
    }

    // ------------------------------------------------------------------ materials and import

    // The cap's own material is the machine's (BF_<Drink>, made by the installer: the same colour as the tray's chip under
    // that nozzle); the picture's nine are made here once, URP Lit, smoothness .45, not metallic.
    static Dictionary<string, Material> Materials(StringBuilder report, ref int changes)
    {
        var result = new Dictionary<string, Material>();
        foreach (var d in Drinks)
        {
            string path = MaterialFolder + "/BF_" + d.paddle + ".mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path) ?? throw new InvalidOperationException(path + " is missing: run Fixit Fidget > Content > Install six-drink dispenser first.");
            result["BF_" + d.paddle] = mat;
        }
        var shader = Shader.Find(Lit) ?? throw new InvalidOperationException("The Universal Render Pipeline's Lit shader isn't in the project.");
        foreach (var (name, hex, why) in PictureMaterials)
        {
            string path = MaterialFolder + "/" + name + ".mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                Color colour = new Color32(Convert.ToByte(hex.Substring(0, 2), 16), Convert.ToByte(hex.Substring(2, 2), 16), Convert.ToByte(hex.Substring(4, 2), 16), 255);
                mat = new Material(shader) { name = name, color = colour };
                if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", colour);
                if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", 0f);
                if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", .45f);
                AssetDatabase.CreateAsset(mat, path);
                changes++;
                report.AppendLine($"  made {name} #{hex} ({why})");
            }
            result[name] = mat;
        }
        return result;
    }

    // The house's import settings for a Blender piece (BlenderKitSteps.Configure: scale 1, the file's units, no axis bake, no
    // animation, materials by name), set once; a second run finds them set and leaves the model alone.
    static void Import(string path, Dictionary<string, Material> materials, StringBuilder report, ref int changes)
    {
        var importer = AssetImporter.GetAtPath(path) as ModelImporter ?? throw new InvalidOperationException(path + " didn't import as a model.");
        var map = importer.GetExternalObjectMap();
        bool mapped = true;
        foreach (Renderer r in AssetDatabase.LoadAssetAtPath<GameObject>(path).GetComponentsInChildren<Renderer>(true))
            foreach (Material m in r.sharedMaterials)
            {
                if (m == null) { mapped = false; continue; }
                if (!materials.TryGetValue(m.name, out Material target)) throw new InvalidOperationException($"{Path.GetFileName(path)} wears a material this step doesn't know: {m.name}.");
                if (!map.TryGetValue(new AssetImporter.SourceAssetIdentifier(typeof(Material), m.name), out Object have) || have != target) mapped = false;
            }
        bool settings = Mathf.Approximately(importer.globalScale, 1f) && importer.useFileScale && !importer.bakeAxisConversion
                        && !importer.importAnimation && importer.materialImportMode == ModelImporterMaterialImportMode.ImportStandard;
        if (mapped && settings)
        {
            report.AppendLine($"  {Path.GetFileName(path)}: already imported with its materials mapped");
            return;
        }
        var unmapped = new SortedSet<string>();
        BlenderKitSteps.Configure(path, materials, unmapped);
        if (unmapped.Count > 0) throw new InvalidOperationException($"{Path.GetFileName(path)}: no material for {string.Join(", ", unmapped)}.");
        changes++;
        report.AppendLine($"  {Path.GetFileName(path)}: imported (scale 1, the file's metres, no axis bake, no animation; materials by name)");
    }

    // ------------------------------------------------------------------ the scene

    // The cap under its paddle, at the paddle's origin (the old tile's centre), its front toward the player: the cap was
    // built in that frame, so no offset and no turn. The world pose is set from the dispenser's root (its working face is
    // its -Z), never guessed from the paddle's own axes, and the parent's scale is cancelled so the cap is life size.
    static GameObject Fit(Transform root, Transform paddle, BeveragePaddleMotion motion, string name, StringBuilder report, ref int changes)
    {
        Transform have = paddle.Find(CapName(name));
        GameObject cap;
        if (have != null)
        {
            cap = have.gameObject;
            report.AppendLine($"  {PaddleName(name)}: {CapName(name)} is already under it");
        }
        else
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath(name)) ?? throw new InvalidOperationException(ModelPath(name) + " didn't import.");
            cap = (GameObject)PrefabUtility.InstantiatePrefab(asset, paddle.gameObject.scene);
            Undo.RegisterCreatedObjectUndo(cap, "Drink buttons - " + CapName(name));
            cap.name = CapName(name);
            cap.transform.SetPositionAndRotation(paddle.position, root.rotation * Quaternion.Euler(0f, 180f, 0f));
            cap.transform.SetParent(paddle, true);
            Vector3 ls = paddle.lossyScale;
            cap.transform.localScale = new Vector3(1f / ls.x, 1f / ls.y, 1f / ls.z);
            changes++;
            report.AppendLine($"  {PaddleName(name)}: {CapName(name)} placed under it at {V(cap.transform.localPosition)}, turned {V(cap.transform.localRotation.eulerAngles)}, scale {cap.transform.localScale.x:0.###}");
        }
        Vector3 press = paddle.parent.InverseTransformVector(root.forward * Press);
        if ((motion.pressedOffset - press).magnitude > .0002f)
        {
            Undo.RecordObject(motion, "Drink buttons - the press");
            Vector3 was = motion.pressedOffset;
            motion.pressedOffset = press;
            EditorUtility.SetDirty(motion);
            changes++;
            report.AppendLine($"  {PaddleName(name)}: the press is {Press * 1000:0} mm (was {was.magnitude * 1000:0.0})");
        }
        return cap;
    }

    // The old tile, its chrome grip and its printed word: hidden, never deleted (Undo, and the old look is a toggle away).
    static void Retire(Transform root, Transform paddle, Transform model, (string paddle, string drink) d, StringBuilder report, ref int changes)
    {
        foreach (Transform t in new[] { paddle, Named(model, GripName(d.paddle)) })
        {
            if (t == null) continue;
            var r = t.GetComponent<MeshRenderer>();
            if (r == null || !r.enabled) continue;
            Undo.RecordObject(r, "Drink buttons - retire " + t.name);
            r.enabled = false;
            changes++;
            report.AppendLine($"  {t.name}: renderer off");
        }
        string drinkName = DrinkName(root, d.paddle);
        var labels = root.GetComponentsInChildren<TMP_Text>(true)
            .Where(t => t.gameObject.activeSelf && (t.transform.IsChildOf(paddle) || t.name == "Printed " + drinkName)).ToList();
        foreach (TMP_Text label in labels)
        {
            Undo.RecordObject(label.gameObject, "Drink buttons - retire " + label.name);
            label.gameObject.SetActive(false);
            changes++;
            report.AppendLine($"  {label.name}: inactive (the word was \"{label.text.Replace("\n", " ")}\" at scale {label.transform.localScale.x:0.000}; the picture says it now)");
        }
    }

    // The drink's shown name for a paddle (the slot's DrinkDefinition.drinkName, "Hot Chocolate" for Cocoa), else the paddle's.
    static string DrinkName(Transform root, string paddle)
    {
        string asset = "Drink_" + Drinks.First(x => x.paddle == paddle).drink;
        foreach (BeverageSlot slot in root.GetComponentsInChildren<BeverageSlot>(true))
            if (slot.drink != null && slot.drink.name == asset) return slot.drink.drinkName;
        return paddle;
    }

    static Transform Named(Transform under, string name) => under.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == name);

    static MeshRenderer Renderer(GameObject cap, string name) =>
        cap.GetComponentsInChildren<MeshRenderer>(true).FirstOrDefault(r => r.name == name || r.name.StartsWith(name));

    // ------------------------------------------------------------------ photos

    // The close-up's own pose (the straight-on camera under the station), then the overhead camera's pose carried over the
    // stand point, both at 1920 x 1080 (Playtest4BenchSteps.Shoot, Ace's stand-in hidden).
    static void Photos(BeverageStation station, string folder, StringBuilder report)
    {
        try
        {
            var so = new SerializedObject(station.GetComponent<StationInteractable>());
            var camera = so.FindProperty("stationCamera")?.objectReferenceValue as CinemachineCamera;
            if (camera != null)
            {
                Playtest4BenchSteps.Shoot(folder, "1-first-person-at-the-machine", camera.transform.position, camera.transform.rotation, camera.Lens.FieldOfView);
                report.AppendLine("  photo 1-first-person-at-the-machine.png (the close-up's pose)");
            }
            else report.AppendLine("  (no station camera: the close-up photo wasn't taken)");
            GameObject shop = GameObject.Find("CmShopCam");
            Transform stand = station.GetComponent<StationInteractable>().StandPoint;
            GameObject player = SceneManager.GetActiveScene().GetRootGameObjects().FirstOrDefault(g => g.name == "Player");
            if (shop != null && stand != null)
            {
                var lens = shop.GetComponent<CinemachineCamera>();
                float fov = lens != null ? lens.Lens.FieldOfView : 44f;
                Vector3 at = player != null ? stand.position + (shop.transform.position - player.transform.position) : shop.transform.position;
                Playtest4BenchSteps.Shoot(folder, "2-overhead-at-the-machine", at, shop.transform.rotation, fov);
                report.AppendLine("  photo 2-overhead-at-the-machine.png (CmShopCam's pose, carried over the stand point)");
            }
            else report.AppendLine("  (no CmShopCam or stand point: the overhead photo wasn't taken)");
        }
        catch (Exception e) { report.AppendLine("  (photos failed: " + e.Message + ")"); }
    }

    static string V(Vector3 v) => string.Format(CultureInfo.InvariantCulture, "({0:0.000}, {1:0.000}, {2:0.000})", v.x, v.y, v.z);

    static string LogFolder(string name)
    {
        string folder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Logs", "Drinks",
            name + "-" + DateTime.Now.ToString("yyyy-MM-dd_HHmmss", CultureInfo.InvariantCulture)));
        Directory.CreateDirectory(folder);
        return folder;
    }
}
#endif
