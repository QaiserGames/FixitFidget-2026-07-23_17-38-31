using UnityEngine;

// ---------------------------------------------------------------------------
// THE JOB'S NUMBER AND COLOUR (the HUD spec §4: the colour ties the device's tag, the ticket's tape and the dot by the person's
// bar; the number is shown nowhere any more)
//
// 6 Nov 2026 (his playtest; Round 3's 3.5, "i just dont like inconsistency"): the colour went with the number, (number - 1) % 6,
// and the number wraps from 9 to 1. So job #7 and job #1 (four jobs apart, both orange) could wait in the café at the same time,
// and two devices on the tray wore the same tag for two different people. The colour now has its own count, round the palette in
// its order, and skips a colour someone in service still wears (TicketRailUI.InService): no two people waiting on Ace share a
// colour while six or fewer are. Past six, the next in order repeats (the palette has six). The first job of the game is still
// orange, the second sky blue, and so on, as before.
// ---------------------------------------------------------------------------
public class JobIdentityManager : MonoBehaviour
{
    public static JobIdentityManager Instance { get; private set; }

    [Tooltip("Job colours, assigned in order and cycling. Keep them bright and distinct.")]
    [SerializeField] private Color[] palette =
    {
        new Color(0.95f, 0.55f, 0.15f),   // orange
        new Color(0.25f, 0.65f, 0.95f),   // sky blue
        new Color(0.55f, 0.85f, 0.35f),   // lime
        new Color(0.90f, 0.35f, 0.75f),   // pink
        new Color(0.95f, 0.85f, 0.25f),   // yellow
        new Color(0.60f, 0.45f, 0.95f),   // violet
    };

    private int nextNumber = 1;
    private int nextColour;

    /// <summary>The colours in the order they are given (labs: a tag's pixels are matched to the nearest of them).</summary>
    public Color[] Palette => palette;

    private void Awake()
    {
        Instance = this;
    }

    // Hand out the next identity: a number and its colour.
    public void Next(out int number, out Color color)
    {
        number = nextNumber;
        nextNumber++;
        if (nextNumber > 9) nextNumber = 1;   // single digits read best
        color = NextColour();
    }

    // The next colour round the palette that nobody in service wears now; the next in order when all six are worn.
    private Color NextColour()
    {
        int n = palette != null ? palette.Length : 0;
        if (n == 0) return Color.white;
        for (int k = 0; k < n; k++)
        {
            int i = (nextColour + k) % n;
            if (Worn(palette[i])) continue;
            nextColour = (i + 1) % n;
            return palette[i];
        }
        Color repeat = palette[nextColour % n];
        nextColour = (nextColour + 1) % n;
        return repeat;
    }

    // Someone with a tab now (their job taken, not yet gone) wears this colour.
    private static bool Worn(Color c)
    {
        foreach (CustomerBrain b in TicketRailUI.InService)
            if (b != null && b.WasAccepted && !b.IsLeaving && Same(b.JobColor, c)) return true;
        return false;
    }

    private static bool Same(Color a, Color b) =>
        Mathf.Abs(a.r - b.r) < .002f && Mathf.Abs(a.g - b.g) < .002f && Mathf.Abs(a.b - b.b) < .002f;
}
