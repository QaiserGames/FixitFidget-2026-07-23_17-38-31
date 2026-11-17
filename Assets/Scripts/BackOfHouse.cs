using UnityEngine;

// ---------------------------------------------------------------------------
// THE BACK OF HOUSE'S MARKER (16 Nov 2026, Round 2 part two, the ledger's hole 14).
//
// Street 2 (Fixit Fidget > Cafe redesign > Street 2 1 - Dress the back of house, CafeBackOfHouseSteps) carries the café's
// sage timber frame round the back wall and the plaster end of the west wall, and hangs the café's back-door life on the
// plaster between its posts. It puts this marker on its group and fills it, so the labs can find the pieces without
// knowing their names: the wall cut-away lab (which pieces fade with which wall from above, and which stay solid) and the
// Night 0 lab (what Ace sees in first person at the back door).
//
// No logic: nothing here runs in the game. It changes nothing a player can use and no number.
// ---------------------------------------------------------------------------
[DisallowMultipleComponent]
public sealed class BackOfHouse : MonoBehaviour
{
    [Tooltip("The café's ACE'S roundel on its bracket, over Back Street (CK_BladeSign).")]
    public Renderer sign;
    [Tooltip("The brass STAFF ONLY plate on the plaster beside the back door (CK_StaffPlate).")]
    public Renderer plate;
    [Tooltip("The head of the back door's frame (a sage box across its jambs).")]
    public Renderer doorHead;
    [Tooltip("The sage header along the back wall (y 3.09 to 3.23).")]
    public Renderer header;
    [Tooltip("Every post of the frame: the back wall's, then the west wall's.")]
    public Renderer[] posts = System.Array.Empty<Renderer>();
    [Tooltip("What must fade with the back wall when it hides the room from the roof camera (CutawayWall's rule).")]
    public Renderer[] fadesWithTheBackWall = System.Array.Empty<Renderer>();
    [Tooltip("What must fade with the west wall's plaster end (\"Left rear plaster\").")]
    public Renderer[] fadesWithTheWestWall = System.Array.Empty<Renderer>();
    [Tooltip("What stands on the pavement or below the sill and must stay solid whichever wall fades.")]
    public Renderer[] staysSolid = System.Array.Empty<Renderer>();

    static BackOfHouse instance;

    // Domain reload off in Play: forget a marker from the scene as it was in Edit Mode.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Forget() => instance = null;

    /// <summary>The marker in the open scene (found on demand and kept; Edit Mode and Play), or null when Street 2 hasn't run.</summary>
    public static BackOfHouse Instance
    {
        get
        {
            if (instance == null) instance = FindAnyObjectByType<BackOfHouse>();
            return instance;
        }
    }
}
