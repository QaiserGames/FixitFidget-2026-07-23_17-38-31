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
//       Last line: "[Drink buttons] Buttons 2: DONE, <n> change(s). All <m> checks passed. <folder>" or "... FAILED: <why>".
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
    [Serializable] public sealed class Words2 { public float em, section; public string colour = "", font = ""; public bool bold; }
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
            TMP_FontAsset font = Resources.Load<TMP_FontAsset>(m.words.font);
            if (font == null)
            {
                font = TMP_Settings.defaultFontAsset;
                report.AppendLine($"  (no font asset at Resources/{m.words.font}: the words use TextMesh Pro's default, {(font != null ? font.name : "none")})");
            }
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

            // The rail: cheek to cheek, under the caps, in front of every spout, over every nozzle, nothing to aim at.
            Renderer railR = rail.GetComponentInChildren<MeshRenderer>();
            Check(railR != null, "the names' rail is under the holder, with its mesh");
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
                Check(rail.GetComponentsInChildren<Collider>(true).Length == 0, "the rail has no collider (the aim's targets stay the hit boxes)");
                // 2 Nov 2026 (fix round 3): the names' strip is its own material (on his Mac the morning light alone photographed
                // the plain paper #7E828B: the ink 4.3-4.5:1); since the third pass an unlit cream, its colour whatever the
                // light (the lit one's glow didn't survive an import: _EMISSION came back off at 01:48). Read from the rail's
                // model as imported: the scene's rail is its instance and overrides none of its materials, so it wears what
                // the model wears (an instance already in the scene catches up with a reimport on its own). Strict: the step's
                // own material, the object itself (not a stand-in of the same name), its shader and colour the manifest's, as
                // read back from the disk after its import.
                Material2 stripSpec = m.materials.FirstOrDefault(x => x.name == m.face.strip);
                Material stripWant = materials.TryGetValue(m.face.strip, out Material stripAsset) ? stripAsset : null;
                var railModel = AssetDatabase.LoadAssetAtPath<GameObject>(railPath);
                Renderer modelR = railModel != null ? railModel.GetComponentInChildren<MeshRenderer>(true) : null;
                Material stripMat = modelR != null ? modelR.sharedMaterials.FirstOrDefault(x => x != null && x.name == m.face.strip) : null;
                PropertyModification[] mods = PrefabUtility.GetPropertyModifications(rail);
                bool overridden = mods != null && mods.Any(p => p.propertyPath.StartsWith("m_Materials", StringComparison.Ordinal));
                bool own = stripMat != null && stripMat == stripWant;
                Shader stripShader = stripSpec != null ? Shader.Find(stripSpec.unlit ? Unlit : Lit) : null;
                bool asMade = stripSpec != null && stripShader != null && Painted(stripMat, stripSpec, Hex(stripSpec.hex), stripShader);
                Check(stripSpec != null && own && !overridden && asMade,
                    $"the names' strip wears {m.face.strip}" +
                    (stripMat == null ? " (NOT on the rail's model: reimport it)" : !own ? " (a stand-in of that name, NOT the step's material)" :
                     overridden ? " (the scene's rail overrides its materials)" :
                     asMade ? $": {Describe(stripMat)}, as read back" + (stripSpec.unlit ? " (unlit: the same in any light)" : "")
                            : $" (NOT as the manifest says, {(stripSpec != null && stripSpec.unlit ? "unlit" : "lit")} #{stripSpec?.hex}: it reads {Describe(stripMat)})"));
            }
            // The words: each its drink's, centred under its own cap, inside its section, the manifest's em.
            foreach (var (b, text) in words)
            {
                Check(text != null && text.text == b.word && text.gameObject.activeInHierarchy, $"{b.drinkName}: its name under the cap reads \"{(text != null ? text.text : "nothing")}\" ({b.word} wanted)");
                if (text == null || !capBoxes.TryGetValue(b.paddle, out Bounds cap)) continue;
                text.ForceMeshUpdate();
                Bounds wb = InRoot(root, text.transform, text.textBounds);
                Check(Mathf.Abs(wb.center.x - cap.center.x) < .003f, $"{b.word}: centred under its own cap ({(wb.center.x - cap.center.x) * 1000:+0.0;-0.0} mm)");
                Check(wb.max.y < cap.min.y && wb.min.y > m.rail.bottomY, $"{b.word}: under the cap and on the rail ({wb.min.y * 1000:0}-{wb.max.y * 1000:0} mm up; the cap's bottom {cap.min.y * 1000:0}, the rail's {m.rail.bottomY * 1000:0})");
                Check(wb.size.x <= m.words.section + .0005f, $"{b.word}: inside its section ({wb.size.x * 1000:0} of {m.words.section * 1000:0} mm)");
                // The letters' em as drawn: TextMesh Pro's size (a world text's point is a tenth of a unit) times the font's face
                // scale (FitWord). The labs' px to the em are TMP's size, without it: about 28 px at the close-up.
                float size = text.fontSize * .1f * text.transform.lossyScale.y / Mathf.Max(1e-6f, root.lossyScale.y);
                float face = FaceScaleOf(text.font, (text.fontStyle & FontStyles.Bold) != 0);
                float em = size * face;
                Check(Mathf.Abs(em - m.words.em) < .0005f,
                    $"{b.word}: its letters {em * 1000:0.0} mm to the em as drawn ({m.words.em * 1000:0} built; TextMesh Pro size {size * 1000:0.0} mm at the font's {face:0.00} face scale)");
            }
            if (failures > 0) throw new InvalidOperationException($"{failures} check(s) failed, so this run's change to the scene is undone and the scene isn't saved.");

            Undo.CollapseUndoOperations(group);
            if (changes > 0) EditorSceneManager.MarkSceneDirty(scene);
            AssetDatabase.SaveAssets();

            report.AppendLine().AppendLine("Photos");
            Photos(stations[0], folder, report);

            // "All N checks passed" is the lab queue's own pass words (LabQueue.PassPattern is case-sensitive: "DONE" alone
            // would be read as a failure). "Save the scene" whenever it is unsaved, an earlier run's work included (2 Nov 2026,
            // fix round 3: a run that changes nothing on a scene an earlier run left unsaved still says so).
            string save = changes > 0 || scene.isDirty ? " Save the scene." : " (Already done.)";
            string line = $"{Tag}{Title2}: DONE, {changes} change(s). All {passes} checks passed.{save} {folder}";
            report.AppendLine().AppendLine(line);
            File.WriteAllText(Path.Combine(folder, "report.txt"), report.ToString());
            Debug.Log(report.ToString());
            Debug.Log(line);
        }
        catch (Exception e)
        {
            // Only this run's own Undo group is undone: an earlier run's caps, rail and words stay as they were. The materials
            // and model imports are assets and stay as this run left them (2 Nov 2026, fix round 3: said, not just done).
            if (began) { Undo.RevertAllDownToGroup(group); report.AppendLine("  (this run's change to the scene is undone, an earlier run's stays; the scene isn't saved; materials and model imports, being assets, stay)"); }
            string line = $"{Tag}{Title2}: FAILED: {e.Message} {folder}";
            report.AppendLine().AppendLine(line);
            if (!(e is InvalidOperationException)) report.AppendLine(e.ToString());
            File.WriteAllText(Path.Combine(folder, "report.txt"), report.ToString());
            Debug.LogError(report.ToString());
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

    // One word on the rail's strip: TextMesh Pro in the world, so every lab photo measures it like any word on the screen.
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
        FontStyles style = m.words.bold ? FontStyles.Bold : FontStyles.Normal;
        // The manifest's em is the letters' em as drawn (Baloo 2's own, as the review renders draw it). TextMesh Pro draws a
        // font asset's letters at its face scale (1.12 for the UI font), so the size is that much smaller. 2 Nov 2026 (fix
        // round 2; his Mac, 1 Nov 20:16: "Americano: inside its section (152 of 150 mm)"): without it a 28 mm size drew 31.4 mm
        // letters, and "Americano" (4.85 em) ran 152 mm, past its 150 mm section; now 136.
        float scale = m.words.em / (WordPoints * .1f * FaceScaleOf(font, m.words.bold));
        Color ink = Hex(m.words.colour);
        float tilt = m.face.tiltX;
        // On the strip's face: its middle, lifted toward the eye along the face's normal (up and toward the player, -z).
        var normal = new Vector3(0f, Mathf.Sin(tilt * Mathf.Deg2Rad), -Mathf.Cos(tilt * Mathf.Deg2Rad));
        Vector3 at = new Vector3(b.x, m.face.y, m.face.z) + normal * m.face.lift;
        Quaternion turn = Quaternion.Euler(tilt, 0f, 0f);
        var box = new Vector2(m.words.section / scale, m.face.length / scale);
        RectTransform rt = text.rectTransform;
        MeshRenderer renderer = text.GetComponent<MeshRenderer>();
        bool same = text.text == b.word && text.font == font && Mathf.Approximately(text.fontSize, WordPoints) && !text.enableAutoSizing
                    && text.fontStyle == style && Near(text.color, ink) && text.alignment == TextAlignmentOptions.Center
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
            text.color = ink;
            text.alignment = TextAlignmentOptions.Center;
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
            report.AppendLine($"  {name}: \"{b.word}\" under the {b.paddle} cap, its letters {m.words.em * 1000:0} mm to the em (TextMesh Pro size {scale * WordPoints * 100f:0.0} mm), at {V(at)} in the dispenser's frame, tipped {tilt:0.0} degrees");
        }
        text.ForceMeshUpdate();
        return text;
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
