#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

// ---------------------------------------------------------------------------
// THE LAB RULE'S ONE SWITCH (1 Nov 2026, Round 0)
//
//   Fixit Fidget › Checks › Lab rule - a warning fails a lab   (a tick: on as made)
//
// On, every lab fails when anything logs a warning while it runs (the engine's own notes aside: LabConsole.EngineNotes), as
// it always failed on an error. Off, warnings are only counted and listed in each lab's report, and the report says the rule
// was off; errors still fail. For a day when an engine warning nobody can fix yet would fail every lab: turn it off, run,
// and turn it back on. It changes nothing in the scene or the game; it is read as each lab begins (a lab already running
// keeps what it began with).
// ---------------------------------------------------------------------------
static class LabRuleSteps
{
    const string MenuPath = "Fixit Fidget/Checks/Lab rule - a warning fails a lab";

    [MenuItem(MenuPath)]
    static void Toggle()
    {
        bool on = !LabConsole.RuleOn;
        LabConsole.RuleOn = on;
        Menu.SetChecked(MenuPath, on);
        Debug.Log(on
            ? "[Lab rule] On: a warning logged while a lab runs fails it, as an error does (the engine's own notes aside)."
            : "[Lab rule] Off: warnings are counted and listed in each lab's report, not failed (errors still fail). " +
              "Turn it back on here when the warning is fixed.");
    }

    [MenuItem(MenuPath, true)]
    static bool ShowTick()
    {
        Menu.SetChecked(MenuPath, LabConsole.RuleOn);
        return true;
    }
}
#endif
