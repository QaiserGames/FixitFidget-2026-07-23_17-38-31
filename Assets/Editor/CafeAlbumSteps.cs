#if UNITY_EDITOR
using System;
using System.IO;
using UnityEditor;
using UnityEngine;

// ---------------------------------------------------------------------------
// THE CAFÉ'S ALBUM LAB (29 Nov 2026, "the café is the baby": then and now)
//
//   Fixit Fidget > Café > Album - the café's picture, then and now (lab, drives itself)   (CafeAlbumLab, Play Mode)
//
// A lab session on the lab's own save (your playtest save is not used): a new game's half-finished café on Day 1 (the café a
// new game opens: CafeLab.HalfFinishedLayout, as the Days labs start it), the autopilot off, the lab's old pictures removed
// first. The check lets three mornings come, buys one table, starts a new game and reports ("[Café album] All N checks
// passed." or "[Café album] N of M checks FAILED."). Keep the Game view in front and leave the mouse, keyboard and pad alone
// for about a minute and a half. The report, the photos and the album's own pictures go to Logs/CafeAlbum/album-<time>/.
// Open the café scene first. Nothing here changes the scene.
// ---------------------------------------------------------------------------
static class CafeAlbumSteps
{
    const string Menu = "Fixit Fidget/Café/Album - the café's picture, then and now (lab, drives itself)";
    const string Tag = "[Café album] ";

    [MenuItem(Menu)]
    static void Run()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        try { CityPackChecks.RequireScene(); }
        catch (Exception e)
        {
            Debug.LogError(Tag + e.Message);
            return;
        }
        CafeLayoutData cafe = CafeLab.HalfFinishedLayout(UnityEngine.Object.FindAnyObjectByType<CafeLayout>());
        if (cafe == null || cafe.pieces.Length == 0 || cafe.sheetsLeft.Length == 0)
        {
            Debug.LogError(Tag + "The café has no half-finished layout yet: run Fixit Fidget > Cafe redesign > Furniture 1 and Furniture 3 first.");
            return;
        }
        string path = Path.Combine(Application.persistentDataPath, CafeLab.SaveFileName);
        int removed = CafeAlbum.RemoveLabPictures();   // the lab's own pictures only: it cannot be pointed at another save
        SaveCheckpointStorage.Write(path, new SaveData { money = 300, cafe = cafe });
        // One stale picture beside the lab's save and nothing else, as an earlier lab's morning would leave it (Day 1's: the
        // worst case, it would pass for today's and for "First"): the album must have removed it by the session's start.
        int stale = LeaveAStalePicture(CafeAlbum.FileOf(path, 1));
        PlayerPrefs.SetInt(CafeAlbumLab.PlantedKey, stale);
        // The save's folder as it stands now, before Play: the lab judges "nothing of his was touched" from here.
        try
        {
            var lines = new System.Collections.Generic.List<string>();
            foreach (System.Collections.Generic.KeyValuePair<string, string> file in CafeAlbumLab.Listing()) lines.Add(file.Key + "\t" + file.Value);
            Directory.CreateDirectory(Path.GetDirectoryName(CafeAlbumLab.BeforeFile));
            File.WriteAllLines(CafeAlbumLab.BeforeFile, lines);
        }
        catch (Exception e)
        {
            Debug.LogError(Tag + "The save's folder could not be listed before Play: " + e.Message);
            return;
        }
        PlayerPrefs.SetInt(CafeLab.PendingKey, 1);
        PlayerPrefs.SetInt(CafeLab.AutopilotKey, 0);
        PlayerPrefs.DeleteKey(CafeLab.HumanSpeedKey);
        PlayerPrefs.SetInt(CafeAlbumLab.PendingKey, 1);
        PlayerPrefs.Save();
        Debug.Log(Tag + $"The café's picture, then and now: a lab session on a new game's half-finished café ({path}; {removed} old lab picture(s) removed, " +
                  $"one stale picture of {stale} bytes left beside it for the album to remove); " +
                  "your playtest save is not used. Keep the Game view in front and leave the mouse, keyboard and pad alone for about a minute and a half; " +
                  "the photos and the report go to Logs/CafeAlbum/album-<time>/.");
        EditorApplication.EnterPlaymode();
    }

    // A small plain picture (magenta, 32 x 18) under the name an earlier lab's Day 1 picture would have. Its size in bytes.
    static int LeaveAStalePicture(string file)
    {
        var paint = new Texture2D(32, 18, TextureFormat.RGB24, false);
        try
        {
            var pixels = new Color32[32 * 18];
            for (int i = 0; i < pixels.Length; i++) pixels[i] = new Color32(255, 0, 255, 255);
            paint.SetPixels32(pixels);
            paint.Apply();
            byte[] png = paint.EncodeToPNG();
            File.WriteAllBytes(file, png);
            return png.Length;
        }
        finally { UnityEngine.Object.DestroyImmediate(paint); }
    }

    [MenuItem(Menu, true)]
    static bool CanRun() => !EditorApplication.isPlayingOrWillChangePlaymode;

    // A check asked for that never became a Play session must not run in the next lab session.
    [InitializeOnLoadMethod]
    static void ClearStaleRequest()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        if (!PlayerPrefs.HasKey(CafeAlbumLab.PendingKey) && !PlayerPrefs.HasKey(CafeAlbumLab.PlantedKey)) return;
        PlayerPrefs.DeleteKey(CafeAlbumLab.PendingKey);
        PlayerPrefs.DeleteKey(CafeAlbumLab.PlantedKey);
        PlayerPrefs.Save();
    }
}
#endif
