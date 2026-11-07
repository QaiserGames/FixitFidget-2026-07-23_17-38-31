#if UNITY_EDITOR
using System;
using System.Reflection;
using UnityEditor;
using UnityEngine;

// Synthetic visits and an inactive identity object. Never loads/writes the
// player's save, spawns visitors, edits assets, or awards money.
public static class CustomerMemoryChecks
{
    [MenuItem("Fixit Fidget/Checks/Customer memory and identity")]
    public static void Run()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Stop Play Mode before running customer-memory checks.");

        UnityEngine.Random.State random = UnityEngine.Random.state;
        try
        {
            CheckStorageAndTrust();
            CheckFocusMemory();
            CheckOutcomes();
            CheckRoster();
            CheckAuthoredIdentity();
        }
        finally { UnityEngine.Random.state = random; }

        Debug.Log("[Customer memory] PASS: save compatibility, snapshot isolation, outcome callbacks, " +
                  "name reservations, repeat intake, and portrait fallbacks. " +
                  "Use grace-showcase-checklist.md for the two-visit Play Mode check.");
    }

    private static void CheckStorageAndTrust()
    {
        var service = new CustomerMemoryService();
        Require(service.Read("grace") == null && service.Snapshot().Length == 0, "Reading an unknown regular creates no visit.");
        service.RecordVisit("grace", 1, true, true, true, LostReason.StormedOutWaiting, "Perfect");
        RegularMemoryData first = service.Read("grace");
        Require(first.visits == 1 && first.relationship == 2 && first.lastSeenDay == 1 && first.lastLossReason == "",
            "A completed first visit preserves the existing trust tuning.");

        SaveData save = new SaveData { regularMemories = service.Snapshot() };
        SaveData roundTrip = JsonUtility.FromJson<SaveData>(JsonUtility.ToJson(save));
        roundTrip.ValidateAndMigrate();
        var restored = new CustomerMemoryService();
        restored.Restore(roundTrip.regularMemories);
        Require(restored.Read("grace").lastGrade == "Perfect" && restored.Read("grace").visits == 1,
            "Existing v3 memory survives JSON and restoration without replaying a visit.");

        first.visits = 99;
        roundTrip.regularMemories[0].lastGrade = "Rejected";
        save.regularMemories[0].relationship = -4;
        Require(service.Read("grace").visits == 1 && service.Read("grace").relationship == 2
                && restored.Read("grace").lastGrade == "Perfect", "Reads, snapshots, and restored input cannot mutate live history.");

        for (int day = 2; day <= 5; day++)
            service.RecordVisit("grace", day, true, true, true, LostReason.StormedOutWaiting, "Good");
        Require(service.Read("grace").relationship == 6, "Trust retains its upper bound.");
        service.RecordVisit("grace", 6, false, true, false, LostReason.StormedOutWaiting, "");
        RegularMemoryData missed = service.Read("grace");
        Require(missed.relationship == 4 && missed.visits == 6 && missed.lastSeenDay == 6,
            "A failed visit updates the same regular once and retains the existing penalty.");
        Require(!CustomerReturnPolicy.AllowsWarmDialogue(CustomerReturnPolicy.Classify(missed)),
            "High accumulated trust cannot erase a failed latest visit.");

        service.RecordVisit("partial", 1, true, true, true, LostReason.OutOfStock, "Good");
        Require(service.Read("partial").lastLossReason == "OutOfStock"
                && CustomerReturnPolicy.Classify(service.Read("partial")) == CustomerReturnOutcome.IncompleteService,
            "A returned repair plus an apologised-for missing drink retains both facts.");

        service.Restore(null);
        Require(service.Snapshot().Length == 0, "Old saves with no regular history stay empty.");
    }

    private static RegularMemoryData Visit(bool happy, bool served, string grade = "", string reason = "") =>
        new RegularMemoryData { profileId = "grace", visits = 1, relationship = 4,
            lastVisitHappy = happy, lastVisitServed = served, lastGrade = grade, lastLossReason = reason };

    private static void CheckFocusMemory()
    {
        var oldSave = JsonUtility.FromJson<SaveData>("{\"version\":3,\"day\":2,\"regularMemories\":[{\"profileId\":\"grace\",\"visits\":1,\"relationship\":2}]}");
        oldSave.ValidateAndMigrate();
        Require(!oldSave.regularMemories[0].focusBoundarySet, "Old v3 saves invent no focus boundary.");
        var service = new CustomerMemoryService();
        service.Restore(oldSave.regularMemories);
        service.RecordVisit("grace", 2, true, true, true, LostReason.StormedOutWaiting, "Good", true);
        var memory = service.Read("grace");
        Require(memory.focusBoundarySet && memory.visits == 2 && memory.relationship == 4,
            "Boundary records once with the normal visit, with no relationship penalty/bonus.");
        var roundTrip = JsonUtility.FromJson<SaveData>(JsonUtility.ToJson(new SaveData { regularMemories = service.Snapshot() }));
        service.Restore(roundTrip.regularMemories);
        roundTrip.regularMemories[0].focusBoundarySet = false;
        service.RecordVisit("grace", 3, false, true, false, LostReason.StormedOutWaiting, "");
        Require(service.Read("grace").focusBoundarySet && service.Read("grace").relationship == 2,
            "Quiet survives JSON, copy isolation, and a later failed visit without altering normal trust loss.");
        service.RecordVisit("alex", 3, true, true, true, LostReason.StormedOutWaiting, "Perfect");
        Require(!service.Read("alex").focusBoundarySet, "Boundary belongs to one stable customer ID.");
    }

    private static void CheckOutcomes()
    {
        Require(CustomerReturnPolicy.Classify(null) == CustomerReturnOutcome.FirstVisit, "No record means a first visit.");
        var cases = new (RegularMemoryData memory, CustomerReturnOutcome expected)[]
        {
            (Visit(true, true, "Perfect"), CustomerReturnOutcome.SuccessfulRepair),
            (Visit(true, true, "Good"), CustomerReturnOutcome.SuccessfulRepair),
            (Visit(true, true, "Passable"), CustomerReturnOutcome.ImperfectRepair),
            (Visit(true, true, "Rejected"), CustomerReturnOutcome.RejectedRepair),
            (Visit(false, true, "", "StormedOutWaiting"), CustomerReturnOutcome.IncompleteService),
            (Visit(false, true, "Good", "StormedOutWaiting"), CustomerReturnOutcome.IncompleteService),
            (Visit(true, true, "Good", "OutOfStock"), CustomerReturnOutcome.IncompleteService),
            (Visit(false, false, "", "StormedOutInQueue"), CustomerReturnOutcome.MissedVisit),
            (Visit(false, false, "", "Declined"), CustomerReturnOutcome.DeclinedVisit),
            (Visit(false, false, "", "ShelfFull"), CustomerReturnOutcome.CapacityRefusal),
            (Visit(false, false, "", "OutOfStock"), CustomerReturnOutcome.CapacityRefusal),
            (Visit(true, true), CustomerReturnOutcome.ServedVisit),
            (Visit(true, false), CustomerReturnOutcome.UnknownReturn)
        };
        foreach (var entry in cases)
            Require(CustomerReturnPolicy.Classify(entry.memory) == entry.expected, "Classify " + entry.expected);
    }

    private static void CheckRoster()
    {
        var roster = new CustomerVisitRoster();
        roster.Reset(new[] { "Grace", " grace ", "Alex", "alex", "Cody", "", null }, new[] { "Grace", "Walk-in 1" });
        Require(roster.RemainingNames == 2, "Regular names, blank names, and duplicate walk-in names are excluded.");
        Require(roster.TakeName(0) == "Alex" && roster.TakeName(0) == "Cody", "Walk-in names are consumed once each.");
        Require(roster.TakeName(0) == "Walk-in 2" && roster.TakeName(0) == "Walk-in 3", "Exhaustion yields unique reserved-safe names.");
        Require(!roster.CanVisitRandomly("grace", "grace") && roster.CanVisit("grace"),
            "Random arrivals cannot steal the featured regular's scheduled visit.");
        roster.RecordArrival("grace");
        Require(!roster.CanVisit("grace") && !roster.CanVisitRandomly("grace", null), "A regular visits at most once in a day.");
        roster.Reset(null, new[] { "Grace" });
        Require(roster.CanVisit("grace") && roster.TakeName(0) == "Walk-in 1", "The next day releases arrival locks safely.");
    }

    private static void CheckAuthoredIdentity()
    {
        CustomerProfile grace = AssetDatabase.LoadAssetAtPath<CustomerProfile>("Assets/Data/Regulars/Regular_Grace.asset");
        Require(grace != null && grace.PersistentId == "grace", "Grace's stable save identity is preserved.");
        var root = new GameObject("CustomerMemoryCheck") { hideFlags = HideFlags.HideAndDontSave };
        root.SetActive(false);
        CustomerProfile copy = UnityEngine.Object.Instantiate(grace);
        Sprite neutral = null;
        Sprite surprise = null;
        try
        {
            var identity = root.AddComponent<CustomerIdentity>();
            identity.SetDevice("pocket watch");
            identity.SetFault("Jammed Gears");
            identity.SetupRegular(copy, Visit(false, false, "", "StormedOutWaiting"));
            string line = identity.Say(CustomerIdentity.Beat.Intake);
            Require(line.Contains("ran out of time") && line.Contains("pocket watch") && line.Contains("jammed gears")
                    && !line.Contains("{device}") && !line.Contains("{fault}"), "A missed visit uses the factual callback with current job tokens.");

            identity.SetupRegular(copy, Visit(true, true, "Rejected"));
            Require(identity.Say(CustomerIdentity.Beat.Intake).Contains("unfinished"), "A rejected repair cannot receive the warm success callback.");
            Require(copy.storyteller && copy.storyLines.Length > 0, "Grace has authored storyteller content.");
            var focusMemory = Visit(true, true, "Rejected");
            focusMemory.focusBoundarySet = true;
            identity.SetupRegular(copy, focusMemory);
            string focusIntake = identity.Say(CustomerIdentity.Beat.Intake);
            Require(focusIntake.Contains("unfinished") && focusIntake.Contains(copy.focusReturnLine)
                && identity.RemembersFocusBoundary, "Focus callback augments rather than replaces the factual repair outcome.");
            // 7 Nov 2026 (Round 5, D8 A: "the focus-return line separated from the order"; F1742): her focus line first, on a line
            // of its own, so the last line up, the one Ace's replies answer, is what she came in for.
            Require(focusIntake.StartsWith(copy.focusReturnLine + "\n", StringComparison.Ordinal)
                && focusIntake.Substring(copy.focusReturnLine.Length + 1).Contains("unfinished")
                && !focusIntake.Substring(copy.focusReturnLine.Length + 1).Contains(copy.focusReturnLine),
                "The focus line comes first, on its own line; the request follows it, the line the replies answer.");
            Require(!identity.Say(CustomerIdentity.Beat.Accepted).Contains(copy.focusReturnLine),
                "Boundary callback is intake-only, not repeated on every response.");
            identity.SetupRegular(copy, Visit(true, true));
            Require(identity.Say(CustomerIdentity.Beat.Intake).Contains("familiar counter"), "Drink-only service does not invent a repaired device.");
            Require(identity.SayRepairCompleted(JobGrade.Rejected).Contains("still needs work")
                    && identity.Expression == PortraitExpression.Impatient, "Rejected handback has a matching response.");

            // A visit for a drink orders it by name: never the repair callback's "my Latte: broken".
            var latte = new Job { kind = JobKind.Drink, deviceName = "Latte" };
            identity.SetupRegular(copy, Visit(true, true, "Good"));
            identity.SetDevice(latte.Subject);
            identity.SetFault(latte.faultDescription);
            identity.SetStoryRequest(latte);
            string order = identity.Say(CustomerIdentity.Beat.Intake);
            Require(order.IndexOf("latte", StringComparison.OrdinalIgnoreCase) >= 0 && !order.Contains("broken") && !order.Contains("{")
                    && !order.Contains("patient"), "A returning regular's drink visit orders the drink in their own words: " + order);
            var espresso = new Job { kind = JobKind.Drink, deviceName = "Espresso" };
            identity.SetupWalkIn(new CustomerArchetype { lines = new DialogueSet { intake = new[] { "My {device}: {fault}." } } }, "Walk-in");
            identity.SetDevice(espresso.Subject);
            identity.SetFault(espresso.faultDescription);
            identity.SetStoryRequest(espresso);
            string walkInOrder = identity.Say(CustomerIdentity.Beat.Intake);
            Require(walkInOrder.Contains("an espresso") && !walkInOrder.Contains("broken"), "A walk-in's drink visit orders it: " + walkInOrder);
            identity.SetStoryRequest(new Job { kind = JobKind.Repair, deviceName = "pocket watch" });
            identity.SetDevice("pocket watch");
            identity.SetFault("Jammed Gears");
            Require(identity.Say(CustomerIdentity.Beat.Intake) == "My pocket watch: jammed gears.", "A repair visit keeps the repair intake.");
            // Back to Grace, as before, for the checks below.
            identity.SetupRegular(copy, Visit(true, true));

            foreach (CustomerReturnOutcome outcome in new[] { CustomerReturnOutcome.SuccessfulRepair, CustomerReturnOutcome.ImperfectRepair,
                CustomerReturnOutcome.RejectedRepair, CustomerReturnOutcome.IncompleteService, CustomerReturnOutcome.MissedVisit,
                CustomerReturnOutcome.DeclinedVisit, CustomerReturnOutcome.CapacityRefusal, CustomerReturnOutcome.ServedVisit })
                Require(Array.Exists(copy.returnMemoryLines.For(outcome) ?? Array.Empty<string>(), s => !string.IsNullOrWhiteSpace(s)),
                    "Grace has authored text for " + outcome);

            // Re-entering intake must retain the exact line already heard.
            var brain = root.AddComponent<CustomerBrain>();
            SetField(brain, "identity", identity);
            SetField(brain, "state", CustomerBrain.State.WaitingInQueue);
            string firstIntake = brain.HearIntake();
            Require(!string.IsNullOrWhiteSpace(firstIntake) && brain.HearIntake() == firstIntake,
                "Walking away and reopening intake never returns an empty box or a rerolled callback.");

            copy.portraitNeutral = copy.portraitHappy = copy.portraitAnnoyed = copy.portraitSad = copy.portraitSurprised = null;
            foreach (PortraitExpression expression in Enum.GetValues(typeof(PortraitExpression)))
                Require(copy.PortraitFor(expression) == null, "No portrait art is required for " + expression);
            neutral = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 1, 1), Vector2.zero);
            surprise = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 1, 1), Vector2.zero);
            copy.portraitNeutral = neutral;
            copy.portraitSurprised = surprise;
            Require(copy.PortraitFor(PortraitExpression.Happy) == neutral && copy.PortraitFor(PortraitExpression.Surprised) == surprise,
                "Missing expressions fall back to neutral; assigned expressions are used.");
            // Two readers of the face (decided 26 Sept 2026): the conversation
            // panel shows how they took the last line, the ticket rail shows
            // their running mood.
            identity.Say(CustomerIdentity.Beat.Intake);
            Require(identity.ExpressionAt(0.2f) == PortraitExpression.Impatient, "Rail: low patience can change the intake portrait.");
            Require(identity.PanelExpressionAt(0.2f) == PortraitExpression.Impatient, "Panel: at intake nothing has been said yet, so low patience shows.");
            Require(identity.PanelExpressionAt(0.8f) == PortraitExpression.Neutral, "Panel: a patient intake is neutral.");
            identity.Say(CustomerIdentity.Beat.Accepted);
            Require(identity.PanelExpressionAt(0.2f) == PortraitExpression.Happy, "Panel: the response takes precedence over low patience.");
            Require(identity.ExpressionAt(0.2f) == PortraitExpression.Impatient, "Rail: an accepted customer running out of patience still looks impatient.");
            Require(identity.ExpressionAt(0.8f) == PortraitExpression.Happy, "Rail: while patience holds, the response face stays.");
            identity.Say(CustomerIdentity.Beat.OrderedDrink);
            Require(identity.ExpressionAt(0.2f) == PortraitExpression.Impatient && identity.PanelExpressionAt(0.2f) == PortraitExpression.Neutral,
                "Rail keeps the mood after a drink order; the panel would show the beat's own face.");
            identity.Say(CustomerIdentity.Beat.Reassured);
            Require(identity.ExpressionAt(0.2f) == PortraitExpression.Surprised && identity.PanelExpressionAt(0.2f) == PortraitExpression.Surprised,
                "Reassurance is a response on both: it shows even at low patience.");
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(root);
            UnityEngine.Object.DestroyImmediate(copy);
            if (neutral != null) UnityEngine.Object.DestroyImmediate(neutral);
            if (surprise != null) UnityEngine.Object.DestroyImmediate(surprise);
        }
    }

    private static void SetField(object target, string field, object value) =>
        target.GetType().GetField(field, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(target, value);

    private static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException("[Customer memory] FAIL: " + message);
    }
}
#endif
