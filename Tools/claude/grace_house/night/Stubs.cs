// The two names the Night rules' files reach that live in Unity-side files (16 Nov 2026), stood in for so the console build
// needs nothing of Unity's: a job's grade (JobBase.cs, a MonoBehaviour's file; SaveData's records name it) and whether the
// day is the cart's (Spine, which Weekdays.Label asks: never the cart here, as in the rules' own days).
public enum JobGrade { Rejected, Passable, Good, Perfect }

public static class Spine
{
    public static bool OnCart => false;
}
