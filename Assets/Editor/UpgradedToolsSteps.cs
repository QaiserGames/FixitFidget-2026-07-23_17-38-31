#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

// ---------------------------------------------------------------------------
// THE UPGRADED TOOLS ON THE REST (2 Nov 2026, Round 2; his decision page of 1 Nov: "Upgrades show on the bench")
//
// His playtest of 1 Nov (N162): he bought the Magnetic Driver and the Wide Brush twice "just to see how it would look in the
// game", and on Day 4 the rest held the same four tools (F2416). Now a bought tool upgrade is a different tool on the rest, one
// model per level (UpgradedToolLook; ToolPickup swaps the model at run time, from the save's levels and at once when one is
// bought). Nothing in the café scene changes: the models are found by name in Resources/BenchTools.
//
//   Fixit Fidget > Bench > Bench tools 2 - The upgraded tools: import and check (the models only)
//       The five models Tools/Blender/export_bench_tools_upgraded.py wrote (BT_ScrewdriverMagnetic_1..3, BT_BrushWide_1..2,
//       in Assets/Data/Resources/BenchTools; the manifest Assets/Art/Models/BenchTools/bench_tools_upgraded.json), through
//       the bench tools' own import (BlenderKitSteps.Run, as Bench tools 1): each FBX's import settings (a still prop at real
//       size; the brushes' Bend key imported, readable), the kit's BT_ materials made or updated from the manifest (three new
//       ones: BT_Handle_Red, BT_Magnet_Red, BT_Wood_Walnut) and mapped by name, each model checked against what was built
//       (size, triangles, its origin at the working tip, its key), and photographed on the rest from the close-up's angle in
//       four states: nothing bought, one level of each, his Day 4 (Magnetic Driver 1, Wide Brush 2), everything. Report and
//       photos in Logs/Bench/upgraded-tools-<time>/. It changes import settings and materials, never the scene, so there is
//       nothing to undo; a second run does the same again. Without it the models still show, in the FBX files' own colours.
//   Fixit Fidget > Bench > Bench 11 - Bought upgrades on the rest (lab, a check)                      (UpgradedToolsCheck)
//       A lab session on a fresh Day 1 (the lab's own save; your playtest save is not used): buys each upgrade at the bench's
//       close-up and checks what the rest shows, the grip and the flight home, from both views; photos and a report.
// ---------------------------------------------------------------------------
static class UpgradedToolsSteps
{
    const string ImportMenu = "Fixit Fidget/Bench/Bench tools 2 - The upgraded tools: import and check (the models only)";
    const string LabMenu = "Fixit Fidget/Bench/Bench 11 - Bought upgrades on the rest (lab, a check)";
    const string ModelFolder = "Assets/Data/Resources/" + UpgradedToolLook.Folder;
    const string Manifest = BlenderKitSteps.ToolModels + "/bench_tools_upgraded.json";
    const string Materials = "Assets/Art/Materials/BenchTools";

    [MenuItem(ImportMenu)]
    static void Import()
    {
        BlenderKitSteps.Run("Bench tools 2 - The upgraded tools: import and check (the models only)", "[Upgraded tools] ",
            Manifest, ModelFolder, "BT_", Materials, Path.Combine("Logs", "Bench"), "upgraded-tools", Photograph);
    }

    // The rest as the close-up sees it (58 degrees down, from the player's side), each tool on its own seat (its origin, the
    // working tip, at the Seat_*, turned as the seat), the upgraded ones in their old tools' seats.
    static void Photograph(List<string> paths, string folder, StringBuilder report)
    {
        string Old(string name) => BlenderKitSteps.ToolModels + "/" + name + ".fbx";
        string New(string name) => paths.FirstOrDefault(p => p.EndsWith("/" + name + ".fbx", StringComparison.Ordinal));
        var states = new[]
        {
            ("1-nothing-bought", (string)null, (string)null),
            ("2-level-1-each", "BT_ScrewdriverMagnetic_1", "BT_BrushWide_1"),
            ("3-his-day-4", "BT_ScrewdriverMagnetic_1", "BT_BrushWide_2"),
            ("4-everything", "BT_ScrewdriverMagnetic_3", "BT_BrushWide_2"),
        };
        int shot = 0;
        var missing = new List<string>();
        foreach (var (file, driverModel, brushModel) in states)
            using (var s = new BlenderKitSteps.Studio())
            {
                s.Primitive(PrimitiveType.Cube, "Bench top (photo)", new Vector3(0f, -.02f, 0f), new Vector3(.8f, .04f, .5f), s.Flat(new Color(.56f, .36f, .20f)));
                s.Primitive(PrimitiveType.Cube, "Mat (photo)", new Vector3(0f, .0025f, 0f), new Vector3(.6f, .005f, .36f), s.Flat(new Color(.31f, .44f, .63f)));
                GameObject rest = s.Place(Old("BT_ToolRest"), new Vector3(0f, .005f, 0f), Vector3.zero);
                if (rest == null)
                {
                    report.AppendLine($"(No {Old("BT_ToolRest")}: the rest's photos were left out.)");
                    return;
                }
                var seated = new[]
                {
                    ("Seat_Screwdriver", driverModel != null ? New(driverModel) : Old("BT_Screwdriver")),
                    ("Seat_Pry", Old("BT_PryTool")), ("Seat_Tweezers", Old("BT_Tweezers")),
                    ("Seat_Brush", brushModel != null ? New(brushModel) : Old("BT_Brush")),
                    ("Seat_Cloth", Old("BT_Cloth")),
                };
                foreach (var (seat, model) in seated)
                {
                    Transform at = rest.transform.Find(seat);
                    if (at == null || model == null || s.Place(model, at.position, at.rotation.eulerAngles) == null)
                        if (!missing.Contains(seat + " " + model)) missing.Add(seat + " " + model);
                }
                // The rest is built in the rig's frame: +x the player's right, +z away; the player looks from -z.
                Vector3 aim = new Vector3(0f, .01f, .01f);
                Vector3 from = aim + new Vector3(0f, Mathf.Sin(58f * Mathf.Deg2Rad), -Mathf.Cos(58f * Mathf.Deg2Rad)) * .32f;
                s.Shoot(Path.Combine(folder, file + ".png"), from, aim, 34f, 1200, 900);
                shot++;
            }
        report.AppendLine($"Photos (a preview scene: the rest with its tools on their seats from the close-up's 58 degrees; the café scene isn't touched): " +
                          $"{shot} of {states.Length} in {folder}" + (missing.Count > 0 ? "; not placed: " + string.Join(", ", missing) : ""));
    }

    [MenuItem(LabMenu)]
    static void RunLab()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        if (SceneManager.GetActiveScene().path != AcesCafeLayoutSetup.ScenePath)
        {
            Debug.LogError("[Upgraded tools check] Open the café scene (" + AcesCafeLayoutSetup.ScenePath + ") first.");
            return;
        }
        string path = Path.Combine(Application.persistentDataPath, CafeLab.SaveFileName);
        SaveCheckpointStorage.Write(path, new SaveData());   // a fresh game: Day 1's morning, in the lab's own save
        PlayerPrefs.SetInt(CafeLab.PendingKey, 1);
        PlayerPrefs.SetInt(CafeLab.AutopilotKey, 0);
        PlayerPrefs.SetInt(UpgradedToolsCheck.PendingKey, 1);
        PlayerPrefs.Save();
        Debug.Log("[Upgraded tools check] A lab session on a fresh Day 1 that checks by itself. Keep the Game view in front and leave " +
                  $"the mouse and keyboard alone until it reports. Test save {path}; your playtest save is not used.");
        EditorApplication.EnterPlaymode();
    }

    [MenuItem(ImportMenu, true)]
    [MenuItem(LabMenu, true)]
    static bool CanRun() => !EditorApplication.isPlayingOrWillChangePlaymode;

    // A check asked for that never became a Play session must not run in the next lab session.
    [InitializeOnLoadMethod]
    static void ClearStaleRequest()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        if (PlayerPrefs.GetInt(UpgradedToolsCheck.PendingKey, 0) == 0) return;
        PlayerPrefs.DeleteKey(UpgradedToolsCheck.PendingKey);
        PlayerPrefs.Save();
    }
}
#endif
