#if UNITY_EDITOR
using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEditor;
using UnityEngine;

// ---------------------------------------------------------------------------
// THE FONTS, FILLED BEFORE PLAY (15 Nov 2026, the UI pass)
//
// The game's three dynamic fonts (the UI font, Baloo 2 SemiBold; its bold, Baloo 2 Bold; TextMesh Pro's LiberationSans
// fallback) add a letter to their atlas the first time it is drawn. In the editor, TextMesh Pro then writes the font asset and
// Unity re-imports it, in the middle of a Play session. On 15 Nov at 18:42 that happened during the HUD lab (the log: the UI
// font and the bold re-imported as the first photo was taken): every bold word on the HUD vanished from the photo (the sign's
// OPEN, the till's figure) and the editor hung a moment later. The UI pass draws sentences in semibold that were bold before,
// so the semibold met letters it had never drawn.
//
// This step adds every character the game's words use to all three, in edit mode, and saves them: nothing is added while the
// game plays. Run it again after new words with new letters (a name with an accent, a new symbol).
//
//   Fixit Fidget › UI › Font - Put every character the game uses into the fonts (edit mode)
//   Its last line: "[Font warm] PASS: ..." or "[Font warm] FAIL: ..."
//
// The characters: printable ASCII, the non-ASCII ones in the game's own strings and data on 15 Nov 2026 (é · — … ‹ › → − × °
// ± ² § ► ★ É), typographic quotes and dashes, and the accented letters a name might carry. A character a face lacks is said
// (it comes from the fallback when drawn).
// ---------------------------------------------------------------------------
static class UiFontWarmSteps
{
    const string Menu = "Fixit Fidget/UI/Font - Put every character the game uses into the fonts (edit mode)";
    const string Tag = "[Font warm] ";
    const string Fallback = "Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF - Fallback.asset";
    const string Extra = "éÉ·—–…‹›→−×°±²§►★’‘“”àâäçèêëîïôöùûüñÀÂÄÇÈÊËÎÏÔÖÙÛÜÑ¿¡€£";

    [MenuItem(Menu)]
    static void Warm()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            Debug.Log(Tag + "FAIL: Play Mode is on, so nothing was changed.");
            return;
        }
        var sb = new StringBuilder();
        for (int c = 32; c < 127; c++) sb.Append((char)c);
        string characters = sb.Append(Extra).ToString();
        var lines = new List<string>();
        bool ok = true;
        foreach (string path in new[] { UiFontSteps.UiFontAsset, UiFontSteps.BoldAsset, Fallback })
        {
            var asset = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path);
            if (asset == null) { lines.Add($"{path}: not found"); ok = false; continue; }
            int before = asset.characterTable != null ? asset.characterTable.Count : 0;
            asset.TryAddCharacters(characters, out string missing);
            EditorUtility.SetDirty(asset);
            int after = asset.characterTable != null ? asset.characterTable.Count : 0;
            lines.Add($"{asset.name}: {before} to {after} characters" + (string.IsNullOrEmpty(missing) ? "" : $" (not in this face: {missing})"));
        }
        AssetDatabase.SaveAssets();
        Debug.Log(Tag + (ok ? "PASS" : "FAIL") + ": " + string.Join("; ", lines) + ".");
    }

    [MenuItem(Menu, true)]
    static bool CanWarm() => !EditorApplication.isPlayingOrWillChangePlaymode;
}
#endif
