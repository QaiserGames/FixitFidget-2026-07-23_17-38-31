using System;

// GRACE'S NIGHT IN HER NEW HOUSE, CHECKED (16 Nov 2026). The Grace rules (her hours, her night walked on her ways, her budgets,
// her window, her eyes and mark, her ways on the plan, her cover, her doors and creaks against her pillow, the scare) and the
// Night rules' pure part (the night's record, the things, the man at the bins, the copy that names her hours), as the editor's
// menu runs them (Fixit Fidget > Checks), without Unity. Prints her night as the code runs it, then "All checks passed" with the
// counts, or what failed; exits 0 or 1.
//
// Run from the repo root:  dotnet run --project Tools/claude/grace_house/night -c Release

static class Program
{
    static int Main()
    {
        // The streets as the game names them by default (StreetNames: unset, they read "the west street", and the hints' word
        // budgets are counted on the real names).
        StreetNames.Set("west", "West Street");
        StreetNames.Set("east", "East Street");
        StreetNames.Set("front", "Front Street");
        StreetNames.Set("back", "Back Street");
        foreach (string line in GraceRuleChecks.Report()) Console.WriteLine(line);
        // 16 Nov 2026 (Night 3, the cones): what Routines writes in the notebook, from her plan as the code walks it.
        foreach (NotebookFactData fact in LodgerStory.LessonFacts(LodgerStory.Routines))
            Console.WriteLine($"Routines writes: \"{StreetNames.Resolve(fact.text)}\" ({fact.id}).");
        Console.WriteLine();
        int grace, night;
        try
        {
            grace = GraceRuleChecks.RunAll();
            Console.WriteLine($"[Grace at home rules] PASS: {grace} assertions.");
        }
        catch (Exception e)
        {
            Console.WriteLine("[Grace at home rules] FAIL: " + e.Message);
            Console.WriteLine("1 check FAILED");
            return 1;
        }
        try
        {
            night = NightRuleChecks.RunAll() + NightRuleChecks.TheNotebookHoldsWhere();
            Console.WriteLine($"[Night 1 rules] PASS: {night} assertions (the pure part and, since 16 Nov 2026, the notebook's page holding where every errand is; the editor's adds Unity's JSON, her front window, the Caught card).");
        }
        catch (Exception e)
        {
            Console.WriteLine("[Night 1 rules] FAIL: " + e.Message);
            Console.WriteLine("1 check FAILED");
            return 1;
        }
        Console.WriteLine($"All checks passed ({grace + night} assertions).");
        return 0;
    }
}
