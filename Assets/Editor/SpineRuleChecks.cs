#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

// ---------------------------------------------------------------------------
// THE SPINE'S RULES (10 Nov 2026; Spine, Quests, CartChapter): Fixit Fidget > Spine > Check 1 - The quests' and the spine's rules
//
// Read-only, in the editor (no Play, no scene change, no save touched):
//   * THE QUESTS: every quest's and step's id is its own; every title and step is within four words (his 7 Nov rule, "more
//     icons and less words"); every one has a picture the icon sheet has; a counted step has a target over 1; each chapter that
//     plays has one main quest to open with.
//   * THE SAVE: a save written before the spine (no "chapter", no "quests" in its file) reads as the café it was played in,
//     with an empty quest record; a cart save and its quest record go to a file and come back the same; the next day's
//     checkpoint keeps the chapter and the record.
//   * THE KEYS: the café's first checkpoint after the cart (Spine.TheCafeAfterTheCart) is a new game's café (Day 1, its stock,
//     no stars, nobody met) with the cart's money less the deposit (never under zero), the cart's room and the quests' record,
//     the cart's mornings counted.
//   * THE CART'S MORNINGS (in the café's scene): three, four, then five people; Monday coffees only, Tuesday the phone to clean
//     and then coffees, from Wednesday the phone and the pocket watch among them; never more than two at the cart; the devices
//     and faults it asks for are on the prefabs; what it sells each morning; and which of a route's points are on the apron.
// ---------------------------------------------------------------------------
static class SpineRuleChecks
{
    const string Menu = "Fixit Fidget/Spine/Check 1 - The quests' and the spine's rules (read-only)";
    const string Tag = "[Spine rules] ";

    [MenuItem(Menu, false, 50)]
    static void Run()
    {
        var notes = new List<string>();
        int n = 0;
        try
        {
            void Check(bool ok, string why) { n++; if (!ok) throw new InvalidOperationException(why); }

            // ---------- the quests ----------
            var questIds = new HashSet<string>(StringComparer.Ordinal);
            var stepIds = new HashSet<string>(StringComparer.Ordinal);
            int steps = 0;
            foreach (Quest q in Quests.All)
            {
                Check(q != null && !string.IsNullOrWhiteSpace(q.id) && questIds.Add(q.id), $"Quest id '{(q != null ? q.id : "null")}' is there once.");
                Check(!string.IsNullOrWhiteSpace(q.title) && Regulars.Words(q.title) <= Quests.TitleWords, $"Quest '{q.id}': its title is within {Quests.TitleWords} words: \"{q.title}\" ({Regulars.Words(q.title)}).");
                Check(Regulars.Words(q.prize) <= Quests.TitleWords && Regulars.Words(q.note) <= Quests.TitleWords, $"Quest '{q.id}': its prize and its note are within {Quests.TitleWords} words (\"{q.prize}\", \"{q.note}\").");
                Check(q.chapter == Spine.Cart || q.chapter == Spine.Cafe || q.chapter == Spine.NextCity, $"Quest '{q.id}' belongs to a chapter there is ({q.chapter}).");
                Check(q.steps != null && q.steps.Length > 0, $"Quest '{q.id}' has steps.");
                Check(q.kind == QuestKind.Main || q.offered != null || q.from.Length == 0, $"Side quest '{q.id}', given by {q.from}, says when it is offered.");
                if (NoteIcons.SpriteOf(q.icon) == null) notes.Add($"quest '{q.id}': no picture named '{q.icon}' on the icon sheet (its chip and card draw without one)");
                foreach (QuestStep s in q.steps)
                {
                    steps++;
                    Check(s != null && !string.IsNullOrWhiteSpace(s.id) && stepIds.Add(s.id) && !questIds.Contains(s.id), $"Step id '{(s != null ? s.id : "null")}' ({q.id}) is there once.");
                    Check(!string.IsNullOrWhiteSpace(s.words) && Regulars.Words(s.words) <= Quests.StepWords, $"Step '{s.id}': within {Quests.StepWords} words: \"{s.words}\" ({Regulars.Words(s.words)}).");
                    Check(s.target >= 1, $"Step '{s.id}': its target is at least 1 ({s.target}).");
                    Check(s.byHand || s.count != null, $"Step '{s.id}' reads something, or is done by hand.");
                    Check(!s.money || s.target > 1, $"Step '{s.id}': a step counted in dollars has a target over 1.");
                    if (NoteIcons.SpriteOf(s.icon) == null) notes.Add($"step '{s.id}': no picture named '{s.icon}' on the icon sheet");
                    Check(Quests.FindStep(s.id, out Quest owner) == s && owner == q, $"Step '{s.id}' is found by its id, with its quest.");
                }
                Check(Quests.Find(q.id) == q, $"Quest '{q.id}' is found by its id.");
            }
            foreach (int chapter in new[] { Spine.Cart, Spine.Cafe })
            {
                Quest opens = null;
                foreach (Quest q in Quests.All) if (q.kind == QuestKind.Main && q.chapter == chapter && q.offered == null) { opens = q; break; }
                Check(opens != null, $"Chapter {chapter} has a main quest from its first morning.");
            }
            Quest keys = Quests.Find(Quests.CartKeys), second = Quests.Find(Quests.SecondAces);
            Check(keys != null && keys.steps.Length == 3 && keys.steps[2].id == Quests.StepDeposit && keys.steps[2].target == Spine.Deposit && keys.steps[2].money,
                $"The cart's quest ends on the deposit, ${Spine.Deposit}.");
            Check(second != null && second.steps[second.steps.Length - 1].id == Quests.StepLease && second.steps[second.steps.Length - 1].byHand
                  && second.steps[second.steps.Length - 1].target == Spine.Lease,
                $"The café's quest ends on the lease, ${Spine.Lease}, signed by hand.");

            // ---------- the save ----------
            var fresh = new SaveData();
            Check(fresh.chapter == Spine.Cafe && fresh.quests != null, "A SaveData made in code is in the café (a lab's save, a new game before SaveManager puts it on the cart).");
            string json = JsonUtility.ToJson(new SaveData { day = 4, money = 77 }, true);
            Check(json.Contains("\"chapter\"") && json.Contains("\"quests\"") && json.Contains("\"machineCups\""), "A save file has its chapter, its quests and the machine's cups in it.");
            // A save from before the spine: the same file with those fields cut out (as a build before 10 Nov wrote it).
            string old = Regex.Replace(json, "\\s*\"chapter\"\\s*:\\s*-?\\d+\\s*,?", "");
            old = Regex.Replace(old, "\\s*\"machineCups\"\\s*:\\s*-?\\d+\\s*,?", "");
            int at = old.IndexOf("\"quests\"", StringComparison.Ordinal);
            if (at >= 0)
            {
                int open = old.IndexOf('{', at), depth = 0, end = -1;
                for (int i = open; i >= 0 && i < old.Length; i++)
                {
                    if (old[i] == '{') depth++;
                    else if (old[i] == '}' && --depth == 0) { end = i; break; }
                }
                Check(open > at && end > open, "The quests' block could be cut out of the test file.");
                int from = old.LastIndexOf(',', at);
                Check(from >= 0, "The quests' block has a comma before it in the test file.");
                old = old.Substring(0, from) + old.Substring(end + 1);
            }
            Check(!old.Contains("\"chapter\"") && !old.Contains("\"quests\"") && !old.Contains("\"machineCups\""), "The test file reads like a save from before the spine.");
            SaveData before = JsonUtility.FromJson<SaveData>(old);
            Check(before != null, "A save from before the spine can be read.");
            before.ValidateAndMigrate();
            Check(before.day == 4 && before.money == 77, $"...its day and its money are its own (day {before.day}, ${before.money}).");
            Check(before.chapter == Spine.Cafe,
                $"...and it reads as THE CAFÉ it was played in (chapter {before.chapter}): a field its file doesn't have keeps the value the class gives it. " +
                "If this fails, an older save would open on the cart: the chapter must be saved another way.");
            Check(before.machineCups == -1, $"...as the machine's cups do (the same rule, in use since 24 Oct: {before.machineCups}).");
            Check(before.quests != null && before.quests.doneSteps != null && before.quests.doneSteps.Length == 0 && before.quests.cartMornings == 0, "...with an empty quest record.");

            var cart = new SaveData
            {
                chapter = Spine.Cart, day = 3, money = 268,
                quests = new QuestSaveData
                {
                    doneSteps = new[] { Quests.StepCoffees, Quests.StepRepair }, doneQuests = new string[0],
                    counterNames = new[] { Quests.CountCartDrinks, Quests.CountCartRepairs }, counterValues = new[] { 9, 3 },
                },
            };
            cart.cafe = new CafeLayoutData { format = CafeLayoutData.CurrentFormat, pieces = new PlacedPieceData[0], sheetsLeft = new[] { "sheet-1", "sheet-2" }, nextId = 1 };
            SaveData back = JsonUtility.FromJson<SaveData>(JsonUtility.ToJson(cart));
            back.ValidateAndMigrate();
            Check(back.chapter == Spine.Cart && back.quests.doneSteps.Length == 2 && back.quests.counterNames.Length == 2 && back.quests.counterValues[0] == 9 && back.quests.counterValues[1] == 3,
                "A cart save and its quest record go to a file and come back the same.");
            cart.dayCompleted = true;
            cart.recap = new RecapSaveData { day = 3 };
            Check(cart.TryCreateNextDay(out SaveData tomorrow) && tomorrow.chapter == Spine.Cart && tomorrow.day == 4 && tomorrow.quests != null && tomorrow.quests.doneSteps.Length == 2,
                "The next morning's checkpoint keeps the chapter and the quests' record.");
            var odd = new SaveData { chapter = 9 };
            odd.ValidateAndMigrate();
            Check(odd.chapter == Spine.Cafe, "A chapter nobody knows reads as the café.");

            // ---------- the keys ----------
            SaveData next = Spine.TheCafeAfterTheCart(cart);
            Check(next != null && next.chapter == Spine.Cafe && next.day == 1 && !next.dayCompleted && next.recap == null, "After the keys: the café's Day 1, its morning.");
            Check(next.money == 268 - Spine.Deposit, $"...with the cart's money less the deposit (${next.money}).");
            Check(next.cups == fresh.cups && next.beans == fresh.beans && next.reputation == 0 && next.starsEarned == 0 && next.regularMemories.Length == 0 && next.upgradeNames.Length == 0,
                "...a new game's café otherwise: its stock, no stars, nobody met, nothing bought.");
            Check(next.cafe == cart.cafe && next.cafe.sheetsLeft.Length == 2, "...in the room the cart's save holds (the half-finished café, its dust sheets lying).");
            Check(next.quests != null && next.quests.doneSteps.Length == 2 && next.quests.cartMornings == 3, "...with the quests' record, and the cart's three mornings counted.");
            SaveData poor = Spine.TheCafeAfterTheCart(new SaveData { chapter = Spine.Cart, day = 2, money = Spine.Deposit - 30 });
            Check(poor.money == 0, "...and never a till under zero.");
            Check(Spine.TheCafeAfterTheCart(null) != null && Spine.TheCafeAfterTheCart(null).chapter == Spine.Cafe, "...even from nothing.");
            Check(Spine.Deposit > 0 && Spine.Lease > Spine.Deposit, $"The deposit (${Spine.Deposit}) is less than the lease (${Spine.Lease}).");

            // ---------- the cart's mornings ----------
            Check(CartChapter.Quota(1) == 3 && CartChapter.Quota(2) == 4 && CartChapter.Quota(3) == 5 && CartChapter.Quota(9) == 5, "The cart's mornings bring three, four, then five people.");
            // Who brings a device is said, not rolled: nobody on Monday, Tuesday's first, from Wednesday the second and the fourth.
            int[] devices = new int[5];
            for (int day = 1; day <= 4; day++)
                for (int nth = 1; nth <= CartChapter.Quota(day); nth++)
                    if (CartChapter.BringsARepair(day, nth)) devices[day]++;
            Check(devices[1] == 0 && devices[2] == 1 && devices[3] == 2 && devices[4] == 2,
                $"Monday brings no device, Tuesday one, every morning after two ({devices[1]}, {devices[2]}, {devices[3]}, {devices[4]}).");
            Check(CartChapter.BringsARepair(2, 1) && !CartChapter.BringsARepair(3, 1) && CartChapter.BringsARepair(3, 2) && CartChapter.BringsARepair(3, 4)
                  && !CartChapter.BringsARepair(3, 5) && !CartChapter.BringsARepair(1, 1) && !CartChapter.BringsARepair(0, 1),
                "Tuesday's device comes first; Wednesday's come second and fourth, a coffee before, between and after them.");
            Check(CartChapter.OnTheApron(new Vector3(0f, 0f, -2f)) && CartChapter.OnTheApron(new Vector3(-6f, 0f, -3.5f)) && CartChapter.OnTheApron(new Vector3(0f, 0f, 0f)),
                "A route's points on the apron (in front of the shop, and its doorway) are left out on the cart.");
            Check(!CartChapter.OnTheApron(new Vector3(0f, 0f, -4.2f)) && !CartChapter.OnTheApron(new Vector3(8f, 0f, -2f)) && !CartChapter.OnTheApron(new Vector3(0f, 0f, -5.3f)),
                "...and the pavement's edge and the street beyond it are walked as always.");
            Check(CartChapter.Gate.z < CartChapter.QueueZ && CartChapter.Gate.z > -3.56f && CartChapter.QueueZ < CartChapter.Front - .3f && CartChapter.AisleZ > CartChapter.Back + .3f && CartChapter.AisleZ < -.45f,
                "The gate is behind the queue on the walkable floor, the queue stands clear of the cart's face, and the aisle has room for Ace between the cart and the window.");
            DrinkDefinition coffee = ScriptableObject.CreateInstance<DrinkDefinition>(), latte = ScriptableObject.CreateInstance<DrinkDefinition>(), tea = ScriptableObject.CreateInstance<DrinkDefinition>(),
                cocoa = ScriptableObject.CreateInstance<DrinkDefinition>();
            try
            {
                coffee.drinkName = "Coffee"; latte.drinkName = "Latte"; tea.drinkName = "Tea"; cocoa.drinkName = "Hot Chocolate";
                Check(CartChapter.Sells(coffee, 1) && !CartChapter.Sells(latte, 1) && !CartChapter.Sells(tea, 1), "Monday the cart sells coffee.");
                Check(CartChapter.Sells(coffee, 2) && CartChapter.Sells(latte, 2) && !CartChapter.Sells(tea, 2), "Tuesday, coffee and latte.");
                Check(CartChapter.Sells(tea, 3) && !CartChapter.Sells(cocoa, 3) && !CartChapter.Sells(null, 3), "From Wednesday tea too, and never what the cart doesn't carry.");
            }
            finally
            {
                Object.DestroyImmediate(coffee); Object.DestroyImmediate(latte); Object.DestroyImmediate(tea); Object.DestroyImmediate(cocoa);
            }
            CustomerSpawner spawner = Object.FindAnyObjectByType<CustomerSpawner>();
            if (spawner == null) notes.Add("no customer spawner in the open scene: the cart's mornings weren't read (open the café scene)");
            else
            {
                DayDefinition monday = CartChapter.Day(1), tuesday = CartChapter.Day(2), wednesday = CartChapter.Day(3), later = CartChapter.Day(6);
                Check(monday != null && tuesday != null && wednesday != null && later != null, "The cart's mornings can be made.");
                Check(Mathf.Approximately(monday.drinkOnlyChance, 1f) && monday.walkInRepairs.Length == 0, "Monday is coffees only.");
                Check(Mathf.Approximately(tuesday.drinkOnlyChance, 0f) && tuesday.walkInRepairs.Length == 1, "Tuesday opens with one repair, then coffees.");
                Check(wednesday.walkInRepairs.Length == 2 && later.walkInRepairs.Length == 2 && later.dayNumber == 6, "From Wednesday, two repairs among the coffees, every morning.");
                foreach (DayDefinition d in new[] { monday, tuesday, wednesday, later })
                {
                    Check(d.maxCustomers == (d == tuesday ? 1 : 2) && d.patienceMultiplier >= 3f && !d.guidedOpening && d.featuredRegular == null && d.storyVisits.Length == 0 && Mathf.Approximately(d.regularChance, 0f),
                        $"{d.name}: {(d == tuesday ? "one person at a time (the first repair has the cart to itself)" : "two people at most")}, very patient, nobody Ace knows, no lesson of the café's.");
                    Check(d.phases != null && d.phases.Length == 1 && d.phases[0].spawnInterval >= 15f, $"{d.name}: one unhurried phase.");
                    foreach (FeaturedRepairRequest r in d.walkInRepairs)
                    {
                        Check(r != null && r.devicePrefab != null, $"{d.name}: its repair has a device.");
                        DeviceDefinition device = r.devicePrefab.GetComponent<DeviceDefinition>();
                        Check(device != null && device.faults != null && r.faultIndex >= 0 && r.faultIndex < device.faults.Length,
                            $"{d.name}: {r.devicePrefab.name} has fault {r.faultIndex}.");
                        DeviceFault fault = device.faults[r.faultIndex];
                        Check(fault.type == FaultType.Cleaning, $"{d.name}: {r.devicePrefab.name}'s fault {r.faultIndex} (\"{fault.description}\") is one to clean: the cart teaches the cloth and the brush, as the café's Day 1 does.");
                        notes.Add($"{d.name}: {device.displayName}, \"{fault.description}\", pays ${fault.payout} (Perfect ${Mathf.RoundToInt(fault.payout * JobBase.PayMultiplier(JobGrade.Perfect))})");
                    }
                }
            }
            Check(Weekdays.Name(1).Length > 0 && Weekdays.Name(3).Length > 0, "The cart's mornings have their weekdays.");

            Debug.Log(Tag + $"PASS: {n} assertions over {questIds.Count} quests and {steps} steps, the save, the keys and the cart's mornings. No scene, save or asset changes." +
                      (notes.Count > 0 ? "\n" + notes.Count + " note(s):\n  " + string.Join("\n  ", notes) : ""));
        }
        catch (Exception e)
        {
            Debug.LogError(Tag + $"FAILED after {n} assertions: " + e.Message + (notes.Count > 0 ? "\nNotes so far:\n  " + string.Join("\n  ", notes) : "") + "\n" + e);
        }
    }

    [MenuItem(Menu, true)]
    static bool CanRun() => !EditorApplication.isPlayingOrWillChangePlaymode;
}
#endif
