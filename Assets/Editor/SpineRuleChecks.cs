#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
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
//     no stars, nobody met) with all of the cart's money (14 Nov 2026: HQ pays the deposit; never under zero), the cart's room
//     and the quests' record, the cart's mornings counted. 16 Nov 2026: WHAT THE CART TAUGHT is read from that record alone
//     (Spine.CartTaught, its hand-over counts): a save from before the spine, nothing; the café after the keys, the till and the
//     first repair; a morning that handed nothing over, nothing, though its steps closed at the door.
//   * THE CART'S MORNING (14 Nov 2026, storyboard 1; in the café's scene): one morning of six people, the Officer's coffee
//     first, then Nina's phone, then a rush with the pocket watch in it; who brings a device is said, never rolled; the first
//     two have the barrow to themselves; the devices and faults it asks for are on the prefabs and are things to clean; it
//     sells coffee; its words keep to their budgets.
//   * WHERE IT STANDS: the barrow on the south pavement in the car park's gate at the foot of the zebra, Ace's yard deep
//     enough to walk round his barrow's handles, the gate and the scout's place on the pavement, the push inside the strip.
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
            Check(keys != null && keys.steps.Length == 5 && keys.steps[0].id == Quests.StepPitch && keys.steps[0].byHand
                  && keys.steps[1].id == Quests.StepCoffees && keys.steps[1].target == Quests.CoffeesToSell && Quests.CoffeesToSell == 1 && !keys.steps[1].byHand
                  && keys.steps[2].id == Quests.StepRepair && keys.steps[2].target == 1 && !keys.steps[2].byHand,
                "The cart's quest: the barrow to its pitch (by hand), one coffee sold, one thing fixed...");
            Check(keys.steps[3].id == Quests.StepDeposit && keys.steps[3].target == Spine.Deposit && keys.steps[3].money && keys.steps[3].byHand
                  && keys.steps[4].id == Quests.StepHome && keys.steps[4].byHand && keys.steps[4].target == 1,
                $"...the deposit, ${Spine.Deposit}, which only a hand fills (the till never gets there: the scout), and his own door (by hand).");
            Check(second != null && second.steps[second.steps.Length - 1].id == Quests.StepLease && second.steps[second.steps.Length - 1].byHand
                  && second.steps[second.steps.Length - 1].target == Spine.Lease,
                $"The café's quest ends on the lease, ${Spine.Lease}, signed by hand.");
            // 16 Nov 2026 (HQ's ladder): before the lease, a rung for each star, named as the ledger names it, at its threshold, its
            // count the reputation as it stands, landing with its star (at closing), not at its count; the dust sheets are a side
            // quest of their own from the café's first morning; no quest has the café's old steps.
            Check(second.steps.Length == ReputationRules.MaxStars + 1 && ReputationRules.StarThresholds.Length == ReputationRules.MaxStars,
                $"The café's quest is a rung for each of the {ReputationRules.MaxStars} stars, then the lease ({second.steps.Length} steps).");
            for (int star = 1; star <= ReputationRules.MaxStars; star++)
            {
                QuestStep rung = second.steps[star - 1];
                Check(rung.id == Quests.StepStar(star) && rung.words == ReputationRules.NameOf(star) && rung.target == ReputationRules.StarThresholds[star - 1]
                      && !rung.money && !rung.byHand && rung.count != null && rung.done != null,
                    $"...rung {star}: \"{rung.words}\" ({rung.id}), at {rung.target} reputation, landing with its star.");
            }
            Check(Quests.FindStep(Quests.StepOpen, out _) == null && Quests.FindStep(Quests.StepStars, out _) == null,
                "No quest has the café's old steps (\"cafe.open\", \"cafe.stars\"): an old save keeps them in its record, drawn nowhere.");
            Quest sheets = Quests.Find(Quests.SideSheets);
            Check(sheets != null && sheets.kind == QuestKind.Side && sheets.chapter == Spine.Cafe && sheets.offered == null
                  && sheets.steps.Length == 1 && sheets.steps[0].id == Quests.StepSheets && sheets.steps[0].count != null && !sheets.steps[0].byHand,
                "The dust sheets are a side quest of their own from the café's first morning (its step keeps its id, \"cafe.sheets\").");
            var ledger = new ReputationLedger();
            ledger.Restore(28, 1, 4, false, null);
            ledger.Record(new ReviewEntry { review = Review.LovedIt, name = "a walk-in" });
            Check(ledger.Reputation == 28 && ledger.ReputationNow == 30 && ledger.StarsEarned == 1,
                $"A review counts on the ladder as it comes in (28 and a loved it: {ledger.ReputationNow} now), the star still to come at closing ({ledger.StarsEarned} earned).");
            ledger.Settle(4, null);
            Check(ledger.Reputation == 30 && ledger.ReputationNow == 30 && ledger.StarsEarned == 2,
                $"At closing it is added for good, once ({ledger.Reputation}; {ledger.StarsEarned} stars).");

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
            Check(next.money == 268, $"...with all of the cart's money (${next.money}): HQ pays the deposit, nothing is taken off.");
            Check(next.cups == fresh.cups && next.beans == fresh.beans && next.reputation == 0 && next.starsEarned == 0 && next.regularMemories.Length == 0 && next.upgradeNames.Length == 0,
                "...a new game's café otherwise: its stock, no stars, nobody met, nothing bought.");
            Check(next.cafe == cart.cafe && next.cafe.sheetsLeft.Length == 2, "...in the room the cart's save holds (the half-finished café, its dust sheets lying).");
            Check(next.quests != null && next.quests.doneSteps.Length == 2 && next.quests.cartMornings == 3, "...with the quests' record, and the cart's mornings counted (three, for a save from the first cut).");
            SaveData one = Spine.TheCafeAfterTheCart(new SaveData { chapter = Spine.Cart, day = 1, money = 131 });
            Check(one.money == 131 && one.quests != null && one.quests.cartMornings == 1, "The one morning's takings come with Ace, and it is counted as one.");
            SaveData poor = Spine.TheCafeAfterTheCart(new SaveData { chapter = Spine.Cart, day = 1, money = -30 });
            Check(poor.money == 0, "...and never a till under zero.");
            Check(Spine.TheCafeAfterTheCart(null) != null && Spine.TheCafeAfterTheCart(null).chapter == Spine.Cafe, "...even from nothing.");
            // 16 Nov 2026 (the ledger's hole 9: "what the cart taught counts as taught"): read from the quests' record alone, as
            // SaveManager restores it (Spine.CartTaught; no new save field). The live record is put back after.
            QuestSaveData live = Quests.Snapshot();
            try
            {
                bool Taught(QuestSaveData record, Spine.CartLesson lesson) { Quests.Restore(record); return Spine.CartTaught(lesson); }
                Check(!Taught(before.quests, Spine.CartLesson.TheTill) && !Taught(before.quests, Spine.CartLesson.TheFirstRepair),
                    "What the cart taught is read from the quests' record: a save from before the spine was taught nothing on a cart (its café's Day 1 teaches it all).");
                Check(Taught(next.quests, Spine.CartLesson.TheTill) && Taught(next.quests, Spine.CartLesson.TheFirstRepair),
                    "...the café after the keys was taught the till and the first repair there (its record: 9 coffees and 3 repairs handed over).");
                var turnedAway = new QuestSaveData
                {
                    doneSteps = new[] { Quests.StepPitch, Quests.StepCoffees, Quests.StepRepair, Quests.StepDeposit, Quests.StepHome },
                    doneQuests = new[] { Quests.CartKeys },
                };
                Check(!Taught(turnedAway, Spine.CartLesson.TheTill) && !Taught(turnedAway, Spine.CartLesson.TheFirstRepair),
                    "...a morning that turned everyone away was taught nothing, though its steps closed at the door: a step done proves no hand-over.");
                var coffeesOnly = new QuestSaveData { counterNames = new[] { Quests.CountCartDrinks }, counterValues = new[] { 3 } };
                Check(Taught(coffeesOnly, Spine.CartLesson.TheTill) && !Taught(coffeesOnly, Spine.CartLesson.TheFirstRepair),
                    "...coffees alone teach the till, not the first repair...");
                var repairsOnly = new QuestSaveData { counterNames = new[] { Quests.CountCartRepairs }, counterValues = new[] { 2 } };
                Check(Taught(repairsOnly, Spine.CartLesson.TheTill) && Taught(repairsOnly, Spine.CartLesson.TheFirstRepair),
                    "...and repairs alone teach both (a device is taken in and handed back across the barrow, from Ace's place behind it).");
            }
            finally { Quests.Restore(live); }
            Check(Spine.Deposit >= 2000 && Spine.Lease > 0,
                $"The deposit (${Spine.Deposit}) is far out of a morning's reach (the cart takes about $130 to $250): the bar is hopeless until the scout fills it. The lease is ${Spine.Lease}.");

            // ---------- the cart's morning ----------
            Check(CartChapter.People == 6 && CartChapter.Quota(1) == 6 && CartChapter.Quota(3) == 6, "The cart's morning brings six people (the scout apart).");
            // Who brings a device is said, not rolled: the second (the phone) and the fifth (the pocket watch).
            var brings = new List<int>();
            for (int nth = 1; nth <= CartChapter.People; nth++) if (CartChapter.BringsARepair(1, nth)) brings.Add(nth);
            Check(brings.Count == 2 && brings[0] == 2 && brings[1] == 5 && !CartChapter.BringsARepair(1, 0) && !CartChapter.BringsARepair(1, 7),
                $"The second and the fifth bring a device; a coffee first, two between them, one after ({string.Join(", ", brings)}).");
            Check(CartChapter.NameOf(1) == null && CartChapter.NameOf(2) == CartChapter.SecondName && CartChapter.NameOf(3) == null && Regulars.ByName(CartChapter.SecondName) != null,
                $"The second is {CartChapter.SecondName}, one of the regulars' own cards (her thanks for the phone are the card's).");
            Check(CartChapter.Cap(0) == 1 && CartChapter.Cap(1) == 1 && CartChapter.Cap(2) == 1 && CartChapter.Cap(5) == 1,
                "Until the rush opens (the cart's own word, while playing) one person at a time has the barrow.");
            DrinkDefinition coffee = ScriptableObject.CreateInstance<DrinkDefinition>(), latte = ScriptableObject.CreateInstance<DrinkDefinition>(), tea = ScriptableObject.CreateInstance<DrinkDefinition>();
            try
            {
                coffee.drinkName = "Coffee"; latte.drinkName = "Latte"; tea.drinkName = "Tea";
                Check(CartChapter.Sells(coffee) && CartChapter.Sells(coffee, 1) && !CartChapter.Sells(latte) && !CartChapter.Sells(tea, 3) && !CartChapter.Sells(null),
                    "A cart sells coffee, and only coffee (one lever, one group).");
            }
            finally
            {
                Object.DestroyImmediate(coffee); Object.DestroyImmediate(latte); Object.DestroyImmediate(tea);
            }
            CustomerSpawner spawner = Object.FindAnyObjectByType<CustomerSpawner>();
            if (spawner == null) notes.Add("no customer spawner in the open scene: the cart's morning wasn't read (open the café scene)");
            else
            {
                DayDefinition d = CartChapter.Day(1);
                Check(d != null && d.dayNumber == 1 && d.walkInRepairs != null && d.walkInRepairs.Length == 2, "The cart's morning can be made, with its two repairs.");
                Check(d.storyVisits != null && d.storyVisits.Length == 1 && d.storyVisits[0].who != null && d.storyVisits[0].who.PersistentId == OfficerStory.ProfileId
                      && Mathf.Approximately(d.storyVisits[0].arrivesAt, 0f),
                    "Its first is the Officer's own visit (his profile, found in the café's authored days), due from the first second.");
                CustomerProfile officer = d.storyVisits.Length > 0 ? d.storyVisits[0].who : null;
                Check(officer != null && officer.primaryVisitKind == RegularVisitKind.DrinkOnly && officer.preferredDrink != null && CartChapter.Sells(officer.preferredDrink),
                    $"...and what he comes for is a coffee, always ({(officer != null && officer.preferredDrink != null ? officer.preferredDrink.drinkName : "nothing")}).");
                Check(d.maxCustomers == 3 && d.patienceMultiplier >= 3f && !d.guidedOpening && d.featuredRegular == null && Mathf.Approximately(d.regularChance, 0f) && d.suppressRepairDrinkWishes,
                    "Three at the barrow at most, very patient, nobody else Ace knows, no lesson of the café's, no coffee wished for while a repair waits.");
                Check(d.phases != null && d.phases.Length == 1 && d.phases[0].spawnInterval >= 6f, "One unhurried phase.");
                string[] subjects = { "the phone", "the pocket watch" };
                for (int i = 0; i < d.walkInRepairs.Length; i++)
                {
                    FeaturedRepairRequest r = d.walkInRepairs[i];
                    Check(r != null && r.devicePrefab != null, $"The cart's repair {i + 1} ({subjects[Mathf.Min(i, subjects.Length - 1)]}) has a device.");
                    DeviceDefinition device = r.devicePrefab.GetComponent<DeviceDefinition>();
                    Check(device != null && device.faults != null && r.faultIndex >= 0 && r.faultIndex < device.faults.Length,
                        $"{r.devicePrefab.name} has fault {r.faultIndex}.");
                    DeviceFault fault = device.faults[r.faultIndex];
                    Check(fault.type == FaultType.Cleaning, $"{r.devicePrefab.name}'s fault {r.faultIndex} (\"{fault.description}\") is one to clean: the cart teaches the cloth and the brush, as the café's Day 1 does.");
                    notes.Add($"the cart's repair {i + 1}: {device.displayName}, \"{fault.description}\", pays ${fault.payout} (Perfect ${Mathf.RoundToInt(fault.payout * JobBase.PayMultiplier(JobGrade.Perfect))})");
                }
                Check(d.walkInRepairs[0].devicePrefab.name == "PhoneRepair" && d.walkInRepairs[1].devicePrefab.name == "PocketWatch", "The phone comes first (Nina's), the pocket watch in the rush.");
            }
            Check(Weekdays.Name(1).Length > 0, "The cart's morning has its weekday.");

            // ---------- its words ----------
            Check(Regulars.Words(CartChapter.OpeningLine) <= 7 && Regulars.Words(CartChapter.KeysLine) <= 7 && Regulars.Words(CartChapter.HomeLine) <= 7,
                $"Each chapter card's line is within seven words (\"{CartChapter.OpeningLine}\", \"{CartChapter.KeysLine}\", \"{CartChapter.HomeLine}\").");
            foreach (string line in new[] { CartChapter.PushLine, CartChapter.OpenLine, CartChapter.ScoutLine, CartChapter.CrossLine })
                Check(!WordBudget.Over(line, WordBudget.DayNowLine), $"A Now line of the cart's is within {WordBudget.DayNowLine} words: \"{line}\" ({WordBudget.Words(line)}).");
            Check(Regulars.Words(CartChapter.FinishWords) <= Quests.StepWords && Regulars.Words(CartChapter.OpenWords) <= 2 && Regulars.Words(CartChapter.ScoutWords) <= 2,
                $"The chip's last words and the two prompts are short (\"{CartChapter.FinishWords}\", \"{CartChapter.OpenWords}\", \"{CartChapter.ScoutWords}\").");
            Check(CartChapter.ScoutLines.Length <= WordBudget.Scene && CartChapter.AgreementLines.Length <= WordBudget.Scene,
                $"Each of the two scenes is within {WordBudget.Scene} lines ({CartChapter.ScoutLines.Length} and {CartChapter.AgreementLines.Length}; Ace's reply and what is said back aren't counted).");
            var lineIds = new HashSet<string>(StringComparer.Ordinal);
            foreach ((string id, string speaker, string text) in CartChapter.ScoutLines.Concat(CartChapter.AgreementLines))
            {
                Check(lineIds.Add(id) && (speaker == CartChapter.ScoutSpeaker || speaker == Barks.AceId), $"Line '{id}' is there once, said by the scout or by Ace.");
                Check(!WordBudget.Over(text, WordBudget.SceneLine) && text.Length <= BarkRules.LengthRule,
                    $"Line '{id}' is within {WordBudget.SceneLine} words and {BarkRules.LengthRule} characters: \"{text}\".");
            }
            Check(CartChapter.AgreementReplies.Length == 2 && Array.Exists(CartChapter.AgreementLines, l => l.id == CartChapter.ChoiceAfter),
                "The agreement asks for one of two replies, after one of its own lines.");
            foreach ((string id, string text, string answerId, string answer) in CartChapter.AgreementReplies)
            {
                Check(lineIds.Add(id) && lineIds.Add(answerId), $"Reply '{id}' and what is said back ('{answerId}') are there once.");
                Check(text.Length <= NightLines.ReplyRule && !WordBudget.Over(text, WordBudget.Bark), $"Reply '{id}' fits its chip ({text.Length} characters; a chip holds {NightLines.ReplyRule}): \"{text}\".");
                Check(!WordBudget.Over(answer, WordBudget.Bark) && answer.Length <= BarkRules.LengthRule, $"What is said back to it is within {WordBudget.Bark} words: \"{answer}\" ({WordBudget.Words(answer)}).");
            }
            // 16 Nov 2026 (frame 5): her phone's line, the two replies (the second with nothing said back), and the scout's first line
            // for the morning he read it, under the same rules, every id its own.
            Check(CartChapter.MessageLines.Length >= 1 && CartChapter.MessageLines.Length <= WordBudget.Scene && CartChapter.MessageReplies.Length == 2
                  && Array.Exists(CartChapter.MessageLines, l => l.id == CartChapter.MessageChoiceAfter),
                "Her phone's scene asks for one of two replies, after its own line.");
            foreach ((string id, string speaker, string text) in CartChapter.MessageLines.Concat(new[] { CartChapter.ScoutReadLine }))
            {
                Check(lineIds.Add(id) && (speaker == CartChapter.PhoneSpeaker || speaker == CartChapter.ScoutSpeaker), $"Line '{id}' is there once, said by her phone or the scout.");
                Check(!WordBudget.Over(text, WordBudget.SceneLine) && text.Length <= BarkRules.LengthRule, $"Line '{id}' is within {WordBudget.SceneLine} words and {BarkRules.LengthRule} characters: \"{text}\".");
            }
            foreach ((string id, string text, string answerId, string answer) in CartChapter.MessageReplies)
            {
                Check(lineIds.Add(id) && (answerId.Length == 0) == (answer.Length == 0) && (answerId.Length == 0 || lineIds.Add(answerId)),
                    $"Reply '{id}' and what comes back ('{answerId}') are there once (nothing back, or both an id and words).");
                Check(text.Length <= NightLines.ReplyRule && !WordBudget.Over(text, WordBudget.Bark), $"Reply '{id}' fits its chip ({text.Length} characters): \"{text}\".");
                Check(!WordBudget.Over(answer, WordBudget.Bark) && answer.Length <= BarkRules.LengthRule, $"What comes back to it is within {WordBudget.Bark} words: \"{answer}\" ({WordBudget.Words(answer)}).");
            }
            Check(CartChapter.ScoutReadLine.id != CartChapter.ScoutLines[0].id && CartChapter.ScoutLines[0].speaker == CartChapter.ScoutSpeaker,
                "The scout's line for the morning he read it takes the place of her first line, which is hers.");
            foreach (string said in new[] { CartChapter.OfficerIntake, CartChapter.OfficerTaken, CartChapter.NinaIntake, CartChapter.NinaTaken })
                Check(!string.IsNullOrWhiteSpace(said) && said.Length <= 60 && said.IndexOf('\n') < 0, $"A line of the morning's first two is one short line: \"{said}\".");

            // ---------- where it stands ----------
            Vector3 pitch = CartChapter.Pitch;
            float cartWest = pitch.x - AceCart.Length * .5f, cartEast = pitch.x + AceCart.Length * .5f, cartFront = pitch.z + AceCart.Depth * .5f, cartBack = pitch.z - AceCart.Depth * .5f;
            Check(Mathf.Approximately(pitch.y, CartChapter.PavementY) && cartBack > CartChapter.PavementBackZ && cartFront < CartChapter.KerbZ - 1.2f,
                $"The barrow stands on the south pavement (its z {cartBack:0.00} to {cartFront:0.00}; the pavement's {CartChapter.PavementBackZ:0.00} to {CartChapter.KerbZ:0.00}), with room in front of it for its queue.");
            float gateWest = float.NegativeInfinity, gateEast = float.PositiveInfinity;
            foreach (float x in CartChapter.Bollards)
            {
                if (x < pitch.x && x > gateWest) gateWest = x;
                if (x > pitch.x && x < gateEast) gateEast = x;
            }
            // (A bollard is 0.16 m across. At the people's scale the top is 2.42 m in a 2.6 m gate: its ends a finger inside the
            // bollards' faces, the bollards themselves 8 cm behind its back edge and its wheels' outer faces.)
            const float bollard = .08f;
            Check(cartWest > gateWest + bollard && cartEast < gateEast - bollard && gateEast - gateWest > 2.4f && cartBack > CartChapter.BollardZ + bollard + .05f
                  && pitch.z - AceCart.Scale * .455f > CartChapter.BollardZ + bollard + .01f,
                $"...in the car park's own gate: its top ({cartWest:0.00} to {cartEast:0.00}) between the bollards at {gateWest:0.00} and {gateEast:0.00}, and in front of their line (its back edge {cartBack:0.00}, its wheels' faces {pitch.z - AceCart.Scale * .455f:0.00}; theirs {CartChapter.BollardZ + bollard:0.00}): none stands against it.");
            Check(pitch.x > CartChapter.ZebraWest && pitch.x < CartChapter.ZebraEast && Mathf.Abs(CartChapter.ZebraX - (CartChapter.ZebraWest + CartChapter.ZebraEast) * .5f) < .01f,
                $"...at the foot of the zebra (x {CartChapter.ZebraWest:0.0} to {CartChapter.ZebraEast:0.0}; the barrow's middle {pitch.x:0.00}).");
            Check(CartChapter.Gate.x > CartChapter.ZebraWest && CartChapter.Gate.x < CartChapter.ZebraEast && CartChapter.Gate.z > cartFront + .9f && CartChapter.Gate.z < CartChapter.KerbZ - .2f,
                $"The gate (where people step onto the pavement's floor, and off it) is at the zebra's landing, behind the queue ({CartChapter.Gate.x:0.00}, {CartChapter.Gate.z:0.00}).");
            // Ace's body is 0.77 m across as the game runs it (PlayerMovement.BodyRadius; the yard was measured for a metre) and a
            // bollard 0.16: to pass one he walks half a metre from its middle.
            Check(CartChapter.YardSouth < CartChapter.BollardZ - 1.25f && CartChapter.YardSouth > CartChapter.BollardZ - 1.9f,
                $"Ace's yard is deep enough behind the bollards to walk round his barrow's handles ({CartChapter.BollardZ - CartChapter.YardSouth:0.00} m: he needs 1.1 and a little), and no deeper than the empty bays behind it.");
            Check(CartChapter.YardNorth < CartChapter.KerbZ - .1f && CartChapter.YardNorth > cartFront + 1.2f && CartChapter.YardWest < cartWest - 2f && CartChapter.YardEast > cartEast + AceCart.GripX - AceCart.Length * .5f + 2f,
                "...it keeps him on the pavement by day (the kerb is fenced), with room either end of the barrow and in front of it.");
            Check(CartChapter.ScoutWatches.z > cartFront + .5f && CartChapter.ScoutWatches.z < CartChapter.KerbZ - .3f && CartChapter.ScoutWatches.x > pitch.x + 1.7f + .6f && CartChapter.ScoutWatches.x < CartChapter.YardEast,
                $"The scout watches from the pavement, past the queue's last place ({CartChapter.ScoutWatches.x:0.00}, {CartChapter.ScoutWatches.z:0.00}).");
            float pushFrom = pitch.x + CartChapter.PushMetres, aceFrom = pushFrom + CartChapter.HandsBehind;
            Check(CartChapter.PushMetres >= 4f && aceFrom + 1.1f < CartChapter.StripEast + .3f && CartChapter.HandsBehind >= AceCart.GripX && CartChapter.HandsBehind < AceCart.GripX + .3f && CartChapter.Glide > .05f && CartChapter.Glide < .6f && CartChapter.PushPace > 1f && CartChapter.PushPace < 3f,
                $"The push: {CartChapter.PushMetres:0.0} m at a walk ({CartChapter.PushPace:0.0} m/s), Ace {CartChapter.HandsBehind - AceCart.GripX:0.00} m behind the grips, from x {aceFrom:0.00}, on the pavement all the way (it ends at {CartChapter.StripEast:0.0}).");
            foreach (float side in new[] { -1f, 1f })
                foreach (bool far in new[] { false, true })
                {
                    Vector3[] way = CartChapter.WayOver(side, far);
                    Vector3 from = way[0], to = way[way.Length - 1];
                    bool begins = far ? from.z > 18.5f && Mathf.Abs(from.x) < 7f : Mathf.Abs(from.x) > 7.6f && Mathf.Abs(from.x) < 9.4f && from.z > 4.6f;
                    bool kerbs = Mathf.Approximately(way[way.Length - 2].y, CartChapter.RoadY) && Mathf.Approximately(way[way.Length - 3].y, CartChapter.RoadY)
                                 && Mathf.Approximately(way[way.Length - 4].y, CartChapter.PavementY);
                    Check(begins && kerbs && Mathf.Abs(to.x - CartChapter.ZebraX) < .01f && to.z < CartChapter.KerbZ && to.z > CartChapter.KerbZ - .1f && Mathf.Sign(from.x) == side,
                        $"The way over from the shop's {(side < 0f ? "west" : "east")} side{(far ? ", from behind it" : "")}: it begins where the shop hides it ({from.x:0.0}, {from.z:0.0}), its last three steps are kerb to kerb, it ends on the zebra's south landing.");
                }

            Debug.Log(Tag + $"PASS: {n} assertions over {questIds.Count} quests and {steps} steps, the save, the keys, the cart's morning, its words and where it stands. No scene, save or asset changes." +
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
