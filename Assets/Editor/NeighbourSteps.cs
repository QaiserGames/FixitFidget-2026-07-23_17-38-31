#if UNITY_EDITOR
using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

// ---------------------------------------------------------------------------
// GRACE'S NEIGHBOUR VISITS IN PERSON (Round 6, 8 Nov 2026; Builder C, "People talk")
//
// His 7 Nov words: "i have no idea why i can talk to certain customers and they all just tell me about grace … every npc actually is
// someone". Until Round 6 Walter (Round 4 E's neighbour, who knows where Grace keeps her good cups) never visited: a random man said
// his line "as Walter". Now he comes in himself, the way the Officer's story visits do (NightTwoSteps.TheOfficer):
//
//   Fixit Fidget > NPC > The neighbour 1 - Make Walter's profile and add his Day 2 visit
//     * Assets/Data/Regulars/Regular_Walter.asset, made once and never overwritten (his sister rewrites it): "Walter" (PLACEHOLDER),
//       id "walter" (NotebookEntries.GraceNeighbourId: the clue's "by"), a tea (milk, two sugars), DrinkOnly, a table seat, no story,
//       no topics; his look Character_Male_Jacket, his alone while the profile is loaded (walk-ins and patrons skip it);
//     * a StoryVisit { Walter, arrivesAt .3 } on the Day 2 the open scene plays (its customer spawner's schedule, never a fixed path:
//       the playtest scene's Day 2 is the GraceShowcase copy, which lives only on his Mac). With Undo. Saves the assets.
//     How long he stays, and what he says seated, are Regulars' card (drinkSeconds 60; GuestGossip deals him his clue).
//   Fixit Fidget > NPC > The neighbour 1 - Undo: take his Day 2 visit out    (the profile asset stays: his sister's to edit)
//   Fixit Fidget > NPC > Talk lab - Talk to anyone, Walter's clue (Day 2, I serve, drives itself)    (TalkCheck)
// Ends "[The neighbour] PASS: ..." or "[The neighbour] FAILED: ...". Needs the café layout scene open. Report: Logs/NPC/.
// ---------------------------------------------------------------------------
internal static class NeighbourSteps
{
    const string Tag = "[The neighbour] ";
    const string Menu = "Fixit Fidget/NPC/";
    const string WalterPath = TalkCheck.WalterAssetPath;
    const string TeaPath = "Assets/AssetsPrefabs/Drinks/Drink_Tea.asset";   // BeverageStationSetup's six drinks: Drink_Tea
    const string CustomerPrefab = "Assets/AssetsPrefabs/Customer.prefab";
    public const string WalterLook = "Character_Male_Jacket";
    public const float WalterArrivesAt = .3f;
    const int WalterDay = 2;

    [MenuItem(Menu + "The neighbour 1 - Make Walter's profile and add his Day 2 visit")]
    static void MakeWalter()
    {
        var report = new StringBuilder("The neighbour 1 - Walter's profile and his Day 2 visit\n"
            + DateTime.Now.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture) + "\n\n");
        try
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Edit Mode only.");
            CityPackChecks.RequireScene();
            CustomerSpawner spawner = CityPackChecks.InScene<CustomerSpawner>().FirstOrDefault();
            if (spawner == null) throw new InvalidOperationException("The café's customer spawner isn't in the scene.");
            var tea = AssetDatabase.LoadAssetAtPath<DrinkDefinition>(TeaPath);
            if (tea == null) throw new InvalidOperationException($"The tea isn't there ({TeaPath}).");

            // ---------- his profile (made once; never overwritten) ----------
            var walter = AssetDatabase.LoadAssetAtPath<CustomerProfile>(WalterPath);
            if (walter == null)
            {
                string folder = Path.GetDirectoryName(WalterPath)?.Replace('\\', '/');
                if (!string.IsNullOrEmpty(folder) && !AssetDatabase.IsValidFolder(folder))
                    throw new InvalidOperationException($"The regulars' folder isn't there ({folder}).");
                walter = ScriptableObject.CreateInstance<CustomerProfile>();
                FillWalter(walter, tea);
                AssetDatabase.CreateAsset(walter, WalterPath);
                var so = new SerializedObject(walter);
                so.FindProperty("persistentId").stringValue = NotebookEntries.GraceNeighbourId;
                so.FindProperty("standInLook").stringValue = WalterLook;
                so.FindProperty("homeId").stringValue = "";   // 14 West Street has no door of its own yet (Round 4's routines)
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(walter);
                report.AppendLine($"Made {WalterPath}: \"{walter.characterName}\" (placeholder), id \"{walter.PersistentId}\", a tea, milk, two sugars; his look {walter.StandInLook}.");
            }
            else report.AppendLine($"{WalterPath} is already there, left as it is: \"{walter.characterName}\", id \"{walter.PersistentId}\", look \"{walter.StandInLook}\", " +
                                   $"{walter.primaryVisitKind}, {(walter.preferredDrink != null ? walter.preferredDrink.drinkName : "no drink")}.");
            if (walter.PersistentId != NotebookEntries.GraceNeighbourId)
                report.AppendLine($"NOTE: his id is \"{walter.PersistentId}\", not \"{NotebookEntries.GraceNeighbourId}\": the cups clue is said by \"{NotebookEntries.GraceNeighbourId}\" only (GuestGossip).");
            if (walter.primaryVisitKind != RegularVisitKind.DrinkOnly || walter.preferredWaitKind != WaitingSpot.SpotKind.Seat)
                report.AppendLine("NOTE: he isn't a drink-only visitor who sits at a table: he only stays on (and says his clue) seated at a table with his tea.");

            // ---------- his look: one of the walk-ins' own, kept for him while his profile is loaded ----------
            string lookPath = PolygonNpcSetup.LookPath(walter.StandInLook.Length > 0 ? walter.StandInLook : WalterLook);
            var look = AssetDatabase.LoadAssetAtPath<GameObject>(lookPath);
            if (look == null) report.AppendLine($"NOTE: his look isn't in the project ({lookPath}): he wears the customer's own body.");
            else
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(CustomerPrefab);
                var visual = prefab != null ? prefab.GetComponent<PolygonNpcVisual>() : null;
                bool onPrefab = false;
                if (visual != null)
                {
                    SerializedProperty looks = new SerializedObject(visual).FindProperty("appearancePrefabs");
                    onPrefab = looks != null && Enumerable.Range(0, looks.arraySize).Any(i => looks.GetArrayElementAtIndex(i).objectReferenceValue == look);
                }
                report.AppendLine(onPrefab
                    ? $"{look.name} is one of the café customer's looks: his alone now (walk-ins, patrons and the street skip a regular's stand-in look)."
                    : $"NOTE: {look.name} isn't on the café customer's looks (City pack > NPC looks 3 adds the walk-ins' looks): he wears the customer's own body until it is.");
            }

            // ---------- his visit: Day 2, mid-morning, on the scene's own day ----------
            SerializedProperty schedule = new SerializedObject(spawner).FindProperty("schedule");
            DayDefinition day = schedule == null ? null : Enumerable.Range(0, schedule.arraySize)
                .Select(i => schedule.GetArrayElementAtIndex(i).objectReferenceValue as DayDefinition)
                .FirstOrDefault(d => d != null && d.dayNumber == WalterDay);
            if (day == null) throw new InvalidOperationException($"The café's schedule has no Day {WalterDay}: nowhere to put his visit.");
            var visits = (day.storyVisits ?? Array.Empty<StoryVisit>()).Where(v => v != null).ToList();
            StoryVisit his = visits.FirstOrDefault(v => v.who == walter);
            if (his == null)
            {
                Undo.RecordObject(day, "Walter's Day 2 visit");
                visits.Add(new StoryVisit { who = walter, arrivesAt = WalterArrivesAt });
                day.storyVisits = visits.ToArray();
                EditorUtility.SetDirty(day);
                report.AppendLine($"Day {day.dayNumber} ({AssetDatabase.GetAssetPath(day)}): Walter comes in at {WalterArrivesAt:0.00} of the day (mid-morning), " +
                                  "orders his tea, sits, and says where Grace keeps her good cups when Ace talks to him.");
            }
            else report.AppendLine($"Day {day.dayNumber} ({AssetDatabase.GetAssetPath(day)}): his visit is already there, at {his.arrivesAt:0.00}.");
            string[] gossip = day.GossipOn(day.dayNumber);
            if (!gossip.Contains(NotebookEntries.GossipGraceCups))
                report.AppendLine($"NOTE: Day {day.dayNumber}'s gossip list doesn't name {NotebookEntries.GossipGraceCups} (Days G writes it): he'd have no clue to say.");

            AssetDatabase.SaveAssets();
            report.AppendLine();
            report.AppendLine("Next: Fixit Fidget > NPC > Talk lab - Talk to anyone, Walter's clue (Day 2, I serve, drives itself).");
            Selection.activeObject = walter;
            Write("neighbour-1", report);
            Debug.Log(Tag + "PASS: Walter's profile and his Day 2 visit.\n" + report);
        }
        catch (Exception e)
        {
            Debug.LogError(Tag + "FAILED: " + e.Message + "\n" + report + "\n" + e);
        }
    }

    [MenuItem(Menu + "The neighbour 1 - Undo: take his Day 2 visit out")]
    static void TakeOut()
    {
        var report = new StringBuilder("The neighbour 1 - Undo: his Day 2 visit out\n");
        try
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Edit Mode only.");
            CityPackChecks.RequireScene();
            CustomerSpawner spawner = CityPackChecks.InScene<CustomerSpawner>().FirstOrDefault();
            if (spawner == null) throw new InvalidOperationException("The café's customer spawner isn't in the scene.");
            SerializedProperty schedule = new SerializedObject(spawner).FindProperty("schedule");
            int taken = 0;
            for (int i = 0; schedule != null && i < schedule.arraySize; i++)
            {
                var day = schedule.GetArrayElementAtIndex(i).objectReferenceValue as DayDefinition;
                if (day == null || day.storyVisits == null) continue;
                var kept = day.storyVisits.Where(v => v == null || v.who == null || v.who.PersistentId != NotebookEntries.GraceNeighbourId).ToArray();
                if (kept.Length == day.storyVisits.Length) continue;
                Undo.RecordObject(day, "Walter's visit out");
                day.storyVisits = kept;
                EditorUtility.SetDirty(day);
                taken++;
                report.AppendLine($"Day {day.dayNumber} ({AssetDatabase.GetAssetPath(day)}): his visit taken out.");
            }
            AssetDatabase.SaveAssets();
            report.AppendLine($"{taken} day(s) changed. {WalterPath} is left as it is (his sister's to edit).");
            Debug.Log(Tag + "PASS: Walter's visit out.\n" + report);
        }
        catch (Exception e)
        {
            Debug.LogError(Tag + "FAILED: " + e.Message + "\n" + report + "\n" + e);
        }
    }

    [MenuItem(Menu + "The neighbour 1 - Make Walter's profile and add his Day 2 visit", true)]
    [MenuItem(Menu + "The neighbour 1 - Undo: take his Day 2 visit out", true)]
    static bool CanRun() => !EditorApplication.isPlayingOrWillChangePlaymode;

    // PLACEHOLDER COPY: Mansoor and his sister write him (Regulars' card: slow, warm, long-winded; Docs/Studio/regulars.md). A tea,
    // milk, two sugars; a table seat; no repair, no story, no topics. His greetings by visit (lines / returnLines / warmLines, as
    // CustomerIdentity.ResolveSet picks them: first visit, returning, trusted) are the card's three. Every line under 90 characters.
    static void FillWalter(CustomerProfile p, DrinkDefinition tea)
    {
        p.characterName = NotebookEntries.GraceNeighbourName;
        p.bio = "Grace's neighbour at 14 West Street. Retired, grows roses, watches the street from his porch. (Placeholder: Mansoor and his sister write him.)";
        p.themeColor = new Color(.62f, .70f, .52f, 1f);
        p.patienceMultiplier = 1.25f;   // he has all morning
        p.tipMultiplier = 1f;
        p.preferredWaitKind = WaitingSpot.SpotKind.Seat;
        p.drinkWishChance = 0f;
        p.primaryVisitKind = RegularVisitKind.DrinkOnly;
        p.preferredDrink = tea;
        p.preferredDevice = null;
        p.preferredDeviceChance = 0f;
        p.storyteller = false;
        p.topics = Array.Empty<ConversationTopic>();
        p.lines = new DialogueSet
        {
            intake = new[] { "Tea, please. Milk, two sugars. I'm Walter, from West Street." },
            orderedDrink = new[] { "Tea, please. Milk, two sugars. I'm Walter, from West Street." },   // the first visit's greeting
            accepted = new[] { "Lovely. I'll sit where I can see the street." },
            completed = new[] { "That's a proper cup of tea. Thank you, son." },
            declined = new[] { "No tea? Well. Another day, then." },
            reassured = new[] { "No hurry, son. I've got all morning." },
            stormedOut = new[] { "I'll put my own kettle on. No harm done." },
        };
        p.returnLines = new DialogueSet
        {
            intake = new[] { "Tea again, Ace. You know how I take it." },
            orderedDrink = new[] { "Tea again, Ace. You know how I take it." },   // a regular's greeting
            accepted = new[] { "Good man." },
            completed = new[] { "Just right. Just right." },
            declined = new[] { "Another day." },
            reassured = new[] { "I'm in no rush." },
            stormedOut = new[] { "My kettle's quicker. No offence." },
        };
        p.warmLines = new DialogueSet
        {
            intake = new[] { "The usual, Ace. Milk, two sugars." },
            orderedDrink = new[] { "The usual, Ace. Milk, two sugars." },   // after three visits
            accepted = new[] { "That's the stuff." },
            completed = new[] { "You've got the knack now." },
            declined = new[] { "Another day, then." },
            reassured = new[] { "Take your time. I've nowhere to be." },
            stormedOut = new[] { "I'll be back Tuesday. Kettle's calling." },
        };
        p.drinkCompletedLines = new[] { "That's a proper cup. Thank you, Ace." };   // the right drink
        p.passableRepairLines = Array.Empty<string>();
        p.rejectedRepairLines = Array.Empty<string>();
    }

    // ================================================================== the lab

    [MenuItem(Menu + "Talk lab - Talk to anyone, Walter's clue (Day 2, I serve, drives itself)")]
    static void TalkLab()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        if (SceneManager.GetActiveScene().path != Playtest4Shared.ScenePath)
        {
            Debug.LogError(Tag + "Open the café scene (" + Playtest4Shared.ScenePath + ") first.");
            return;
        }
        if (AssetDatabase.LoadAssetAtPath<CustomerProfile>(WalterPath) == null)
            Debug.LogWarning(Tag + $"Walter's profile isn't there yet ({WalterPath}): run The neighbour 1 first, or the lab's Walter half fails.");
        string path = Path.Combine(Application.persistentDataPath, CafeLab.SaveFileName);
        // Day 2 with the labs' usual money and stock (the Day labs' own start), never his playtest save.
        SaveData start = new SaveData { day = 2, money = 600, cups = 40, beans = 40, dayCompleted = false };
        SaveCheckpointStorage.Write(path, start);
        PlayerPrefs.SetInt(CafeLab.PendingKey, 1);
        PlayerPrefs.SetInt(CafeLab.AutopilotKey, 0);
        PlayerPrefs.DeleteKey(CafeLab.HumanSpeedKey);
        PlayerPrefs.SetInt(TalkCheck.PendingKey, 1);
        PlayerPrefs.Save();
        Debug.Log(Tag + "Talk lab: a lab session on Day 2 that drives itself. Keep the Game view in front and leave the mouse and keyboard " +
                  $"alone until it reports. Lab save {path}; your playtest save is not used.");
        EditorApplication.EnterPlaymode();
    }

    [MenuItem(Menu + "Talk lab - Talk to anyone, Walter's clue (Day 2, I serve, drives itself)", true)]
    static bool CanStartLab() => !EditorApplication.isPlayingOrWillChangePlaymode;

    // A check asked for that never became a Play session must not run in the next lab session.
    [InitializeOnLoadMethod]
    static void ClearStaleRequests()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        if (!PlayerPrefs.HasKey(TalkCheck.PendingKey)) return;
        PlayerPrefs.DeleteKey(TalkCheck.PendingKey);
        PlayerPrefs.Save();
    }

    static void Write(string name, StringBuilder report)
    {
        try
        {
            string folder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Logs", "NPC"));
            Directory.CreateDirectory(folder);
            File.WriteAllText(Path.Combine(folder, name + "-" + DateTime.Now.ToString("yyyy-MM-dd_HHmmss", CultureInfo.InvariantCulture) + ".txt"), report.ToString());
        }
        catch (Exception e) { report.AppendLine("(the report file could not be written: " + e.Message + ")"); }
    }
}
#endif
