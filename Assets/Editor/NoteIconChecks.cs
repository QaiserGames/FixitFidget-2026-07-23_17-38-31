#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;
using TMPro;
using UnityEditor;
using UnityEngine;

// ---------------------------------------------------------------------------
// NOTE ICONS, EDIT-MODE CHECK (26 Oct 2026 (Icons on notes))
//
// His note: "the notes that are given to you from that guy, or any notes, should have icons so that its easier for the player
// to understand what to do ... only on times when we must." Designer I's table (review24/designs/I/README.md §1) says which
// lines are "yes"; NoteIcons applies it. This check proves, with no scene and no save:
//   1. the note chips (NoteIcons.All: ten, and the second café's since 2 Nov) are on the icon sheet (button_icons.json) and in
//      TextMesh Pro's default sprite asset (if not: run
//      Tools/UI/draw_button_icons.py, then Fixit Fidget › UI › Button icons, then this again);
//   2. every marked day line gets its chip: the refill and stock lines the back shelf, the crate the machine, every table
//      line (with "Nina's on the way." before it too) the table, the thrift find the thrift chip; his "Clear the tables"
//      the table; his three asks (by line id, in BarkSteps' table) the gnome, the cups and the cones;
//   3. no unmarked line gets one: the guided steps (most with a button's icon), the guest's chat, the status lines, his other
//      lines (every other line id in BarkSteps), his table note, the night's last-job note, the lessons;
//   4. a chip is never a word (WordBudget counts the same with it) and never a second icon (one <sprite> in the line).
//   5. 26 Oct 2026 (Icons 2): the furniture pictures (furn_*), the tickets' items (item_*) and the facts' kind chips (kind_*,
//      and kind_*_his) are on the sheet and in TMP's asset, and each cuts as a sprite for an Image; every Notebook.Kinds has
//      its chip and every fact the game can write gets one; the notebook's tonight chip follows the Now line's table by
//      stage; every kind Arrange sells (NoteIcons.FurnitureKinds, and the catalogue asset's kinds when it is there; since 7 Nov
//      2026 Round 4 F's four looks-only décor pieces too) has a picture; every device a ticket can carry (and the six drinks) has one.
//   6. 2 Nov 2026 (Round 2; his D6 and D11): the phone's five app tiles (app_*), the Franchise picture's two cafés (cafe_ace,
//      cafe_second) and the second café's chip (note_second_cafe, one of All now) are on the sheet and in TMP's asset, and
//      each cuts as a sprite for an Image.
//   7. 7 Nov 2026 (Round 3; his 6 Nov playtest): the six press glyphs (builder N's names) draw in a line; the Shop's eight
//      pictures, the money card's five and the pause phone's two tiles are on the sheet and cut as sprites; every kind of
//      upgrade (UpgradeType) has its picture.
//   8. 7 Nov 2026 (3.6, "Grace's icons were enormous"): THE HEIGHT RULE. Every note chip drawn as text, on the middle of Day 1's
//      card's three lines in a 24 and a 26 px line, is a kind chip's height (about 32 px at 26), within 2 px of its line's box,
//      under the line above's baseline and over the line below's capitals (TextMesh Pro's own layout, measured).
// The night's Now line (its states) and the drawn chips are proved in Play mode: Night 0, Night 2, Waiting jobs, Day 1 guide;
// the notebook page's chips by the Night notebook check, the furniture's by the Furniture lab.
// Report: <project>/Logs/NoteIcons/note-icons-check.txt. Last line: "[Note icons] All N checks passed." or "N of M FAILED".
// ---------------------------------------------------------------------------
public static class NoteIconChecks
{
    const string Tag = "[Note icons]";

    [MenuItem("Fixit Fidget/Checks/Note icons (edit mode)")]
    public static void Run()
    {
        var report = new StringBuilder();
        int checks = 0, failures = 0;
        void Check(bool ok, string what)
        {
            checks++;
            if (!ok) failures++;
            report.AppendLine((ok ? "pass  " : "FAIL  ") + what);
        }

        try
        {
            // 1. The sheet and the sprite asset.
            string json = File.Exists(ButtonIconSteps.JsonPath) ? File.ReadAllText(ButtonIconSteps.JsonPath) : "";
            TMP_SpriteAsset sheet = TMP_Settings.instance != null ? TMP_Settings.defaultSpriteAsset : null;
            foreach (string name in NoteIcons.All)
            {
                Check(json.Contains("\"" + name + "\""), $"{name} is on the sheet ({ButtonIconSteps.JsonPath})");
                Check(sheet != null && sheet.GetSpriteIndexFromName(name) >= 0 && NoteIcons.Tag(name).Length > 0,
                    $"{name} is in TMP's default sprite asset ({(sheet != null ? sheet.name : "none")}): if not, run Fixit Fidget › UI › Button icons");
            }

            // 2 and 4. The marked lines.
            var marked = new List<(string line, string icon)>
            {
                (DayOneGuideUI.RefillWords(true, false), NoteIcons.BackShelf),
                (DayOneGuideUI.RefillWords(false, true), NoteIcons.BackShelf),
                (DayOneGuideUI.RefillWords(true, true), NoteIcons.BackShelf),
                (DayOneGuideUI.NoCupsLeftWords, NoteIcons.BackShelf),
                (DayOneGuideUI.NoBeansLeftWords, NoteIcons.BackShelf),
                (DayOneGuideUI.CarryCrateWords, NoteIcons.Machine),
                (DayOneGuideUI.FindWords(1, "watch"), NoteIcons.Thrift),
                (DayOneGuideUI.FindWords(2, "phone"), NoteIcons.Thrift),
                (DayOneGuideUI.OnTheWayWords("Nina") + " " + DayOneGuideUI.TableWords(SeatTag.Window), NoteIcons.Table),
            };
            foreach (SeatTag t in new[] { SeatTag.Window, SeatTag.Lounge, SeatTag.Bar, SeatTag.Communal, SeatTag.Quiet, SeatTag.NearDoor, SeatTag.None })
                marked.Add((DayOneGuideUI.TableWords(t), NoteIcons.Table));
            foreach (var (line, icon) in marked)
            {
                string got = NoteIcons.ForDayLine(line);
                string drawn = NoteIcons.Lead(got) + line;
                Check(got == icon, $"\"{line}\" wears {icon} (got \"{got}\")");
                Check(WordBudget.Words(drawn) == WordBudget.Words(line) && !WordBudget.Over(line, WordBudget.NowLine),
                    $"...its chip is no word: {WordBudget.Report(drawn, WordBudget.NowLine)}");
                Check(Count(drawn, "<sprite") == 1, "...and the one icon in the line");
            }
            Check(NoteIcons.ForNote(LodgerStory.MessNote) == NoteIcons.Table, $"\"{LodgerStory.MessNote}\" wears {NoteIcons.Table}");
            Check(NoteIcons.ForThing(NightThings.GraceGnome) == NoteIcons.Gnome && NoteIcons.ForThing(NightThings.GraceCups) == NoteIcons.Cups
                  && NoteIcons.ForThing(LodgerStory.Cones) == NoteIcons.Cones && NoteIcons.ForThing("") == "",
                "the night's things: the gnome, the reunion cups, the cones (the notebook's \"now\" subjects)");

            // His lines, by id, from BarkSteps' table (the asks, and only the asks).
            FieldInfo field = typeof(BarkSteps).GetField("Lines", BindingFlags.NonPublic | BindingFlags.Static);
            var lines = field != null ? field.GetValue(null) as ValueTuple<string, string, string, string>[] : null;
            Check(lines != null && lines.Length > 0, "BarkSteps' line table is readable");
            if (lines != null)
            {
                foreach (var (askId, icon) in NoteIcons.Asks)
                    Check(Array.Exists(lines, l => l.Item1 == askId && l.Item2 == LodgerStory.SpeakerId), $"his ask {askId} is one of his lines ({icon})");
                int others = 0;
                var wrong = new List<string>();
                foreach (var l in lines)
                {
                    bool ask = Array.Exists(NoteIcons.Asks, a => a.id == l.Item1);
                    string got = NoteIcons.ForLineId(l.Item1);
                    if (!ask) others++;
                    if (ask ? got.Length == 0 : got.Length > 0) wrong.Add($"{l.Item1} \"{got}\"");
                }
                Check(wrong.Count == 0, $"only the {NoteIcons.Asks.Length} asks wear a chip; the other {others} lines are words ({(wrong.Count == 0 ? "none wrong" : string.Join(", ", wrong))})");
            }

            // 3. The unmarked lines.
            var unmarked = new List<string>
            {
                DayOneGuideUI.FirstNow("Grace", true), DayOneGuideUI.TalkWords("Grace", false, false), DayOneGuideUI.TakeDrinkWords("latte", "Grace"),
                DayOneGuideUI.PickUpFromTray("Grace", "film camera"), DayOneGuideUI.ReassureWords("Grace"), DayOneGuideUI.WalkOverReassureWords("Grace"),
                DayOneGuideUI.OnTheWayWords("Nina"),   // 8 Nov 2026 (Round 6, C): the chat line is gone; the Now line never offers a chat
                DayOneGuideUI.ClosingWords, DayOneGuideUI.OnHoldLead + " Work on another job.", "Walk to the drinks machine on the back bar.",
                "Wait for Nina to reach the counter.",
            };
            foreach (string line in unmarked) Check(NoteIcons.ForDayLine(line) == "", $"no chip: \"{line}\" (got \"{NoteIcons.ForDayLine(line)}\")");
            foreach (string note in new[] { LodgerStory.TableNote, NightCycle.LastJobNote })
                Check(NoteIcons.ForNote(note) == "" && NoteIcons.ForDayLine(note) == "", $"no chip: \"{note}\"");
            foreach (LodgerStory.Lesson lesson in LodgerStory.Lessons)
                Check(NoteIcons.ForNote(lesson.learned) == "" && NoteIcons.ForDayLine(lesson.learned) == "", $"no chip on a lesson: \"{lesson.learned}\"");

            // 5. 26 Oct 2026 (Icons 2): the furniture, the tickets' items, the facts' kinds.
            var more = new List<string>();
            foreach (var pair in NoteIcons.FurnitureKinds) more.Add(pair.icon);
            more.AddRange(NoteIcons.TicketItems);
            foreach (string kind in NoteIcons.Kinds) { more.Add(kind); more.Add(kind + NoteIcons.HisSuffix); }
            foreach (string name in more)
            {
                Check(json.Contains("\"" + name + "\""), $"{name} is on the sheet");
                Check(sheet != null && sheet.GetSpriteIndexFromName(name) >= 0 && NoteIcons.Tag(name).Length > 0, $"{name} is in TMP's default sprite asset");
            }
            foreach (var pair in NoteIcons.FurnitureKinds)
            {
                Sprite cut = NoteIcons.SpriteOf(pair.icon);
                Check(cut != null && cut.rect.width >= 100f && cut.rect.height >= 100f, $"{pair.icon} cuts as a sprite for an Image ({(cut != null ? cut.rect.width + " x " + cut.rect.height : "null")})");
            }
            foreach (string item in NoteIcons.TicketItems)
                Check(NoteIcons.SpriteOf(item) != null, $"{item} cuts as a sprite for an Image");
            // The kinds: every Notebook.Kinds value, a blank kind (an old save's), and his pages on his paper.
            var kinds = new (string kind, string icon)[]
            {
                (Notebook.Kinds.Address, NoteIcons.KindWhere), (Notebook.Kinds.Possession, NoteIcons.KindOwns), (Notebook.Kinds.Schedule, NoteIcons.KindWhen),
                (Notebook.Kinds.Claim, NoteIcons.KindSaid), (Notebook.Kinds.Relationship, NoteIcons.KindWho), (Notebook.Kinds.Secret, NoteIcons.KindSecret),
            };
            foreach (var (kind, icon) in kinds)
                Check(NoteIcons.ForKind(kind, false) == icon && NoteIcons.ForKind(kind, true) == icon + NoteIcons.HisSuffix,
                    $"a {kind} fact wears {icon} (his page: {icon}{NoteIcons.HisSuffix})");
            Check(NoteIcons.ForKind("", false) == NoteIcons.KindSaid && NoteIcons.ForKind(null, true) == NoteIcons.KindSaid + NoteIcons.HisSuffix,
                "a fact with no kind (an old save's) is \"what was said\"");
            int factsChecked = 0;
            var noChip = new List<string>();
            foreach (var item in NoteSubjects.EveryFact(HomeDoor.GraceLooks))
            {
                factsChecked++;
                string chip = NoteIcons.ForFact(item.fact);
                if (chip.Length == 0 || NoteIcons.Tag(chip).Length == 0 || (item.fact.source == Notebook.Sources.Inherited) != chip.EndsWith(NoteIcons.HisSuffix, StringComparison.Ordinal))
                    noChip.Add(item.from + " " + item.fact.id + " -> \"" + chip + "\"");
            }
            Check(factsChecked > 0 && noChip.Count == 0, $"every fact the game can write ({factsChecked}) has its kind's chip on the sheet, his pages on his paper"
                                                       + (noChip.Count > 0 ? ": not " + string.Join("; ", noChip) : ""));
            // Tonight's chip on the notebook page: the Now line's table (NightCycle.NowLine's icons), by stage.
            Check(NoteIcons.ForStage(NoteStage.BagToDoor, "") == NoteIcons.Door && NoteIcons.ForStage(NoteStage.BagToBins, "") == NoteIcons.Bins
                  && NoteIcons.ForStage(NoteStage.InHand, NightThings.GraceGnome) == NoteIcons.Bins && NoteIcons.ForStage(NoteStage.ToTake, NightThings.GraceGnome) == NoteIcons.Gnome
                  && NoteIcons.ForStage(NoteStage.ToTake, NightThings.GraceCups) == NoteIcons.Cups && NoteIcons.ForStage(NoteStage.OnShelf, NightThings.GraceGnome) == NoteIcons.Gnome
                  && NoteIcons.ForStage(NoteStage.Home, "") == NoteIcons.Door && NoteIcons.ForStage(NoteStage.None, NightThings.GraceGnome) == "",
                "the notebook's tonight chip follows the Now line's table: the door for the bag and for calling it a night, the bins in hand, the thing to take or on the shelf, none with no night");
            // The furniture: every kind Arrange sells has a picture (the asset names are the save identity; FurnitureSteps' table).
            // 7 Nov 2026 (Round 4 F): the four looks-only décor pieces too (Furniture 4's asset names), F's drawings on the sheet.
            foreach (string kindName in new[] { "Bistro table", "Square table", "Plant", "Banquette bay", "Window counter", "Lounge corner", "Communal table",
                                                "Plant stand", "Rug", "Floor lamp", "Bookshelf" })
                Check(NoteIcons.Furniture(kindName).Length > 0, $"the kind \"{kindName}\" has a picture ({NoteIcons.Furniture(kindName)})");
            var catalogue = AssetDatabase.LoadAssetAtPath<FurnitureCatalogue>(FurnitureSteps.CataloguePath);
            if (catalogue != null && catalogue.kinds != null)
                foreach (FurnitureDefinition k in catalogue.kinds)
                    Check(k == null || NoteIcons.SpriteOf(NoteIcons.Furniture(k.name)) != null, $"the catalogue's \"{(k != null ? k.name : "null")}\" has its picture on the sheet");
            else report.AppendLine("note  no furniture catalogue asset yet (" + FurnitureSteps.CataloguePath + "): the eleven kinds checked by name");
            // The tickets' items: the devices a ticket can carry, and the six drinks the tickets already show.
            Check(NoteIcons.ForDevice("Phone") == NoteIcons.ItemPhone && NoteIcons.ForDevice("Pocket Watch") == NoteIcons.ItemWatch
                  && NoteIcons.ForDevice("reunion film camera") == NoteIcons.ItemCamera && NoteIcons.ForDevice("thrift watch") == NoteIcons.ItemWatch
                  && NoteIcons.ForDevice("thrift phone") == NoteIcons.ItemPhone && NoteIcons.ForDevice("") == "",
                "the devices a ticket can carry have their pictures: Phone, Pocket Watch, the reunion film camera (and the thrift finds)");
            foreach (string drink in new[] { "drink_latte", "drink_coffee", "drink_tea", "drink_espresso", "drink_hotchocolate", "drink_americano" })
                Check(sheet != null && sheet.GetSpriteIndexFromName(drink) >= 0, $"{drink} is on the sheet beside the items");

            // 6. 2 Nov 2026 (Round 2; his D6 and D11): the phone's app tiles, the Franchise picture's two cafés and the second café's
            // chip (in All, above) are on the sheet and in TMP's asset, and each cuts as a sprite for an Image at its drawn size.
            var phone = new List<(string name, float least)>();
            foreach (string tile in NoteIcons.AppTiles) phone.Add((tile, 120f));
            foreach (string cafe in NoteIcons.Cafes) phone.Add((cafe, 170f));
            phone.Add((NoteIcons.SecondCafe, 200f));
            foreach (var (name, least) in phone)
            {
                Check(json.Contains("\"" + name + "\""), $"{name} is on the sheet");
                Sprite cut = NoteIcons.SpriteOf(name);
                Check(sheet != null && sheet.GetSpriteIndexFromName(name) >= 0 && cut != null && cut.rect.width >= least && cut.rect.height >= least,
                    $"{name} is in TMP's default sprite asset and cuts as a sprite ({(cut != null ? cut.rect.width + " x " + cut.rect.height : "null")}): if not, run Fixit Fidget › UI › Button icons - Make");
            }
            Check(NoteIcons.Tag(NoteIcons.SecondCafe).Length > 0 && NoteIcons.Lead(NoteIcons.SecondCafe).StartsWith("<sprite", StringComparison.Ordinal),
                "the second café's chip draws in a line (Day 1's card, the star toasts: NoteIcons.SecondCafe)");

            // 7. 7 Nov 2026 (Round 3; his 6 Nov playtest): the press glyphs for the sneak hint (builder N's names, exactly), the
            // Shop's eight pictures, the money card's five and the pause phone's two tiles: on the sheet, in TMP's asset; the
            // pictures cut as sprites for an Image; every upgrade a type has a picture; the press glyphs draw in a line.
            foreach (string name in new[] { "press_l3_ps", "press_r3_ps", "press_ls_xb", "press_rs_xb", "press_ls_sw", "press_rs_sw" })
                Check(Array.IndexOf(NoteIcons.PressGlyphs, name) >= 0 && json.Contains("\"" + name + "\"") && NoteIcons.Tag(name).StartsWith("<sprite", StringComparison.Ordinal),
                    $"{name} is on the sheet and draws in a line (builder N's sneak hint uses the name)");
            var pictures = new List<string>(NoteIcons.ShopPictures);
            pictures.AddRange(NoteIcons.Stats);
            pictures.Add(NoteIcons.AppToday);
            pictures.Add(NoteIcons.AppSettings);
            foreach (string name in pictures)
            {
                Sprite cut = NoteIcons.SpriteOf(name);
                Check(json.Contains("\"" + name + "\"") && sheet != null && sheet.GetSpriteIndexFromName(name) >= 0 && cut != null
                      && cut.rect.width >= 120f && cut.rect.height >= 120f,
                    $"{name} is on the sheet, in TMP's asset, and cuts as a sprite ({(cut != null ? cut.rect.width + " x " + cut.rect.height : "null")}): if not, run Button icons - Make");
            }
            var noPicture = new List<string>();
            foreach (UpgradeType type in Enum.GetValues(typeof(UpgradeType)))
                if (NoteIcons.ForUpgrade(type).Length == 0) noPicture.Add(type.ToString());
            Check(noPicture.Count == 0 && NoteIcons.ForPack(ShopInventory.Pack.Cups) == NoteIcons.PackCups && NoteIcons.ForPack(ShopInventory.Pack.Beans) == NoteIcons.PackBeans,
                "every kind of upgrade has its picture (by what it does), and each pack its own" + (noPicture.Count > 0 ? ": not " + string.Join(", ", noPicture) : ""));

            // 8. 7 Nov 2026 (Round 3, 3.6; his 6 Nov playtest, Day 1's first screen: "Like Grace's icons were enormous"): every chip
            // drawn as text sits in its line at the notebook's kind chips' size (ButtonIconSteps.ChipScale), measured as TextMesh Pro
            // lays it out, in a 24 and a 26 px line: the first card's three lines with the chip on the middle one.
            ChipsInTheirLines(Check);
        }
        catch (Exception e)
        {
            Check(false, "threw: " + e.Message);
            Debug.LogException(e);
        }

        string summary = failures == 0 ? $"{Tag} All {checks} checks passed." : $"{Tag} {failures} of {checks} checks FAILED. Logs/NoteIcons";
        string text = report + summary;
        try
        {
            string folder = Path.Combine(Path.GetDirectoryName(Application.dataPath), "Logs", "NoteIcons");
            Directory.CreateDirectory(folder);
            File.WriteAllText(Path.Combine(folder, "note-icons-check.txt"), text);
        }
        catch (Exception e) { Debug.LogWarning($"{Tag} Could not write the report: " + e.Message); }
        // 7 Nov 2026: the verdict first, the report under it: the lab queue reads the first line of the message its pattern matches.
        if (failures == 0) Debug.Log(summary + "\n" + report);
        else Debug.LogError(summary + "\n" + report);
    }

    static int Count(string text, string part)
    {
        int n = 0;
        for (int i = text.IndexOf(part, StringComparison.Ordinal); i >= 0; i = text.IndexOf(part, i + part.Length, StringComparison.Ordinal)) n++;
        return n;
    }

    // ---------- 7 Nov 2026 (Round 3, 3.6): the chips' height rule ----------

    // How far a chip may stand out of its own line's box (canvas units, a 1080p screen's pixels): a kind chip, the size he
    // praised, stands about 1 px over the UI font's ascender and 1.5 px under its descender (31.6 px of chip in a 29 px line box
    // at 26 px), and stays about 5 px clear of the lines above and below. The old 208 px chip stood about 9 px out each way.
    const float LineSlack = 2f;

    /// <summary>
    /// The height rule (3.6). Each note chip (NoteIcons.All, the goal's second café among them) on the middle of three lines, as
    /// Day 1's first card has them ("Day 1 · Grace" / the chip and the goal / "Grace is on her way."), in a 24 and a 26 px line
    /// of the UI font: as tall as a kind chip in the same line (within 1 px; about 32 px beside 26 px words, 1.2 x the size), within
    /// LineSlack of its line's box, its top under the line above's baseline (nothing over that line's letters) and its foot over
    /// the cap line of the line below (nothing over its capitals: the old chip covered "Gr" of "Grace is on her way."). Measured
    /// with TextMesh Pro's own layout (textInfo), on a canvas made for it and destroyed after (nothing in the scene).
    /// </summary>
    static void ChipsInTheirLines(Action<bool, string> check)
    {
        TMP_SpriteAsset sheet = TMP_Settings.instance != null ? TMP_Settings.defaultSpriteAsset : null;
        if (sheet == null || NoteIcons.Tag(NoteIcons.SecondCafe).Length == 0 || NoteIcons.Tag(NoteIcons.KindWhere).Length == 0)
        {
            check(false, "the chips' height in a line: the icon sheet is TMP's default sprite asset (run Fixit Fidget › UI › Button icons - Make)");
            return;
        }
        GameObject host = EditorUtility.CreateGameObjectWithHideFlags("Note icons check: a card's lines (edit mode)", HideFlags.HideAndDontSave,
            typeof(RectTransform), typeof(Canvas));
        try
        {
            host.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            GameObject lines = EditorUtility.CreateGameObjectWithHideFlags("Lines", HideFlags.HideAndDontSave, typeof(RectTransform), typeof(TextMeshProUGUI));
            lines.transform.SetParent(host.transform, false);
            var text = lines.GetComponent<TextMeshProUGUI>();
            TMP_FontAsset font = UiSkin.Font;
            if (font != null) text.font = font;
            text.richText = true;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.alignment = TextAlignmentOptions.TopLeft;
            ((RectTransform)lines.transform).sizeDelta = new Vector2(1400f, 400f);
            // The cap height in em, as ButtonIconSteps reads it (the face scale counts): Baloo 2's 0.602 x 1.12.
            float capEm = font != null && font.faceInfo.pointSize > 0f && font.faceInfo.capLine > 0f
                ? font.faceInfo.capLine / font.faceInfo.pointSize * (font.faceInfo.scale > 0f ? font.faceInfo.scale : 1f) : .674f;
            foreach (float size in new[] { 24f, 26f })
            {
                text.fontSize = size;
                if (!Measure(text, NoteIcons.KindWhere, capEm, out ChipPlace kind))
                {
                    check(false, $"at {size:0} px a kind chip ({NoteIcons.KindWhere}) draws in a line, as the reference");
                    continue;
                }
                var wrong = new List<string>();
                float tallest = 0f, slack = 0f, clearAbove = float.MaxValue, clearBelow = float.MaxValue;
                foreach (string chip in NoteIcons.All)
                {
                    if (!Measure(text, chip, capEm, out ChipPlace at)) { wrong.Add(chip + " not drawn in the line"); continue; }
                    float height = at.top - at.bottom;
                    tallest = Mathf.Max(tallest, height);
                    slack = Mathf.Max(slack, Mathf.Max(at.top - at.lineTop, at.lineBottom - at.bottom));
                    clearAbove = Mathf.Min(clearAbove, at.aboveBaseline - at.top);
                    clearBelow = Mathf.Min(clearBelow, at.bottom - at.belowCaps);
                    if (Mathf.Abs(height - (kind.top - kind.bottom)) > 1f) wrong.Add($"{chip} {height:0.0} px tall (a kind chip {kind.top - kind.bottom:0.0})");
                    if (height > 1.3f * size) wrong.Add($"{chip} {height:0.0} px beside {size:0} px words");
                    if (at.top > at.lineTop + LineSlack || at.bottom < at.lineBottom - LineSlack)
                        wrong.Add($"{chip} {at.top - at.lineTop:+0.0;-0.0} px over its line's top, {at.lineBottom - at.bottom:+0.0;-0.0} px under its foot");
                    if (at.top > at.aboveBaseline + .5f) wrong.Add($"{chip} reaches {at.top - at.aboveBaseline:0.0} px over the line above's baseline");
                    if (at.bottom < at.belowCaps - .5f) wrong.Add($"{chip} reaches {at.belowCaps - at.bottom:0.0} px into the line below's capitals");
                }
                check(wrong.Count == 0,
                    $"at {size:0} px every chip drawn as text sits in its line at the kind chips' size: {tallest:0.0} px at most (a kind chip " +
                    $"{kind.top - kind.bottom:0.0}), at most {slack:0.0} px out of its line's box (of {LineSlack:0}), {clearAbove:0.0} px under the line above's " +
                    $"baseline, {clearBelow:0.0} px over the line below's capitals" + (wrong.Count > 0 ? "; WRONG: " + string.Join("; ", wrong) : ""));
            }
        }
        catch (Exception e)
        {
            check(false, "the chips' height in a line: the measuring threw (" + e.Message + ")");
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(host);
        }
    }

    // Where a chip sits in the middle line (TextMesh Pro's local units, y up): its top and foot, its line's box, the line above's
    // baseline and the line below's cap line.
    struct ChipPlace { public float top, bottom, lineTop, lineBottom, aboveBaseline, belowCaps; }

    static bool Measure(TextMeshProUGUI text, string chip, float capEm, out ChipPlace at)
    {
        at = default;
        text.text = "<b>Day 1 · Grace</b>\n" + NoteIcons.Tag(chip) + " <b>Five stars for a second Ace's.</b>\nGrace is on her way.";
        text.ForceMeshUpdate(true, true);
        TMP_TextInfo info = text.textInfo;
        if (info == null || info.lineCount < 3) return false;
        for (int c = 0; c < info.characterCount; c++)
        {
            TMP_CharacterInfo ch = info.characterInfo[c];
            if (ch.elementType != TMP_TextElementType.Sprite) continue;
            int n = ch.lineNumber;
            if (n < 1 || n + 1 >= info.lineCount) return false;
            at.top = ch.topLeft.y;
            at.bottom = ch.bottomLeft.y;
            at.lineTop = info.lineInfo[n].ascender;
            at.lineBottom = info.lineInfo[n].descender;
            at.aboveBaseline = info.lineInfo[n - 1].baseline;
            at.belowCaps = info.lineInfo[n + 1].baseline + capEm * text.fontSize;
            return true;
        }
        return false;
    }
}
#endif
