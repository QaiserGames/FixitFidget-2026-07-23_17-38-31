using UnityEngine;

public class RepairJob : JobBase
{
    public override JobFamily Family => Record != null ? Record.faultType switch
    {
        FaultType.Cleaning => JobFamily.Cleaning,
        FaultType.Software => JobFamily.Software,
        FaultType.Human => JobFamily.Human,
        FaultType.Bureaucratic => JobFamily.Bureaucratic,
        _ => JobFamily.Mechanical
    } : JobFamily.Mechanical;

    private int totalTasks;
    private bool captured;
    private GrimeSpot[] grime;
    private ReplaceablePart[] parts;
    private CircuitPuzzle[] circuits;
    private HumanFault[] humanFaults;

    private void Start() => EnsureSnapshot();

    // ApplyFault calls this after all enable/disable changes. Quality is also safe
    // before Start, so another component cannot see a free Perfect on spawn.
    public void CaptureTasks()
    {
        grime = GetComponentsInChildren<GrimeSpot>();
        parts = GetComponentsInChildren<ReplaceablePart>();
        circuits = GetComponentsInChildren<CircuitPuzzle>();
        humanFaults = GetComponentsInChildren<HumanFault>();
        totalTasks = grime.Length + parts.Length;
        foreach (CircuitPuzzle puzzle in circuits) totalTasks += puzzle.TotalTasks;
        foreach (HumanFault human in humanFaults) totalTasks += human.TotalTasks;
        captured = true;
    }

    private void EnsureSnapshot() { if (!captured) CaptureTasks(); }

    private int RemainingTasks()
    {
        int remaining = 0;
        // A hidden/disabled part is not a completed part. Only the selected fault
        // was captured; visual visibility changes cannot alter its denominator.
        foreach (GrimeSpot spot in grime)
            if (spot != null) remaining++;

        foreach (ReplaceablePart part in parts)
            if (part == null || !part.IsReplaced) remaining++;

        foreach (CircuitPuzzle puzzle in circuits)
            if (puzzle != null) remaining += puzzle.RemainingTasks;
            else return totalTasks; // Missing puzzle is a fault, never free completion.

        foreach (HumanFault human in humanFaults)
            if (human != null) remaining += human.RemainingTasks;
            else return totalTasks;

        return remaining;
    }

    // Human faults require their physical task. Empty legacy physical
    // faults retain their existing behaviour; a missing Human task fails closed.
    public override float Quality
    {
        get
        {
            EnsureSnapshot();
            if (Record != null && Record.faultType == FaultType.Human && humanFaults.Length == 0) return 0f;
            return totalTasks <= 0 ? 1f : Mathf.Clamp01((totalTasks - RemainingTasks()) / (float)totalTasks);
        }
    }

    // Kept for anything still asking the old question — the ticket rail, the
    // "is this finished" badge. It means every fault fixed, in one piece (since call 3, 8 Nov 2026, the grade Perfect also wants
    // the dust coat mostly off: Grade; this stays the faults', so the hand-back is never blocked by dust).
    public override bool IsComplete => CanHandBack && Quality >= 0.999f;

    // Call 3, his decision (8 Nov 2026, "Perfect needs it off"; the director's review of run 2: "'Fixed! · Perfect' lands on
    // Grace's camera with every speck, lint hair and strap fleck still on"): with more than BenchRules.CoatPerfectAt of the dust it
    // shows still on (DeviceGrime.HoldsPerfectBack: the face it shows on the mat, where a brush reaches, its glass and soft body),
    // a repair whose faults are fixed grades Good, not Perfect. No coat (a clean device, edit mode, a coat wiped under the line):
    // nothing held back.
    protected override bool PerfectHeldBack => DeviceGrime.HoldsPerfectBack(this);

    /// <summary>
    /// What is still to do, by its verbs, for the words that say a step was missed (Juice's "Back together" line, 19 Oct
    /// 2026): "wipe the crystal", "brush the film path", "fit the new screen", "reconnect the circuit"; two at most, then
    /// "and 1 more". "" when nothing is left. The verbs are the card's (RepairChecklist), so the player reads the same word
    /// she did not do. PLACEHOLDER COPY (his sister's).
    /// </summary>
    public string MissedWords()
    {
        EnsureSnapshot();
        var left = new System.Collections.Generic.List<string>();
        foreach (GrimeSpot spot in grime)
            if (spot != null && !spot.IsClean) left.Add((spot.Tool == ToolType.Cloth ? "wipe the " : "brush the ") + spot.PartName.ToLowerInvariant());
        foreach (ReplaceablePart part in parts)
            if (part == null || !part.IsReplaced) left.Add("fit the new " + (part != null ? ReplaceablePart.Honest(part.DisplayName).ToLowerInvariant() : "part"));
        foreach (CircuitPuzzle puzzle in circuits)
            if (puzzle != null && puzzle.RemainingTasks > 0) left.Add("reconnect the circuit");
        foreach (HumanFault human in humanFaults)
            if (human != null && human.RemainingTasks > 0) left.Add("see to the customer");
        if (left.Count == 0) return "";
        if (left.Count == 1) return left[0];
        if (left.Count == 2) return left[0] + " and " + left[1];
        return left[0] + ", " + left[1] + " and " + (left.Count - 2) + " more";
    }
}
