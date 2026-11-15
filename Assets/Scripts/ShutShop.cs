using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// ---------------------------------------------------------------------------
// THE SHUT SHOP (14 Nov 2026; storyboard 1, frames 1 and 9)
//
// Across the street from Ace's cart stands the shop he wants, shut: "Papered glass, FOR LEASE on the door, and an older
// name painted out on the sign" (frame 1). At dusk, the day the keys are his: "The paper comes off the glass and his name
// goes up" (frame 9). This is that shop's dressing, as one set the cart's scene stands on the café's building and takes
// away again by reloading: nothing of it is in the saved scene.
//
// THE SET is a prefab (Resources/Chapter 0/Shut shop; made by Fixit Fidget > Cart > Shop 2 from the kit
// Tools/Blender/shut_shop.py), built in the scene's own world metres: it stands at the origin, unturned.
//   SS_ShutShop       the doorway with its leaves closed (the café's own entrance stands open as one merged mesh, so it
//                     is put away while this stands), a chain through the pulls, FOR LEASE on the east leaf's glass,
//                     brown paper over every pane, the post on the step, and the roof (the café itself is never drawn
//                     with one: its room is looked into from above)
//   SS_FasciaGhost    the board over the door with the last owner's name scraped off, where ACE'S CAFÉ will be
//   Doorway           a wall across the door for Ace and a hole in the walkable floor for everyone else
//
// TWO LOOKS. Shut: as the last owner left it, the café's lamps off behind the paper. Opened: the board, the chain and the
// post are gone, the lamps are on, the paper has come off pane by pane from the door outwards (each sheet lets go and
// drops behind its sill), the skylights glow, and the scraped board gives way to the café's own words (NameUp). The
// leaves stay shut either way: opening the door is the cart's scene's to do.
//
// WHAT OF THE CAFÉ IS PUT AWAY while the shop is shut is said once, here (Storefront): the cart's scene and the editor's
// photographs both read it.
// ---------------------------------------------------------------------------
[DisallowMultipleComponent]
public sealed class ShutShop : MonoBehaviour
{
    /// <summary>Resources.Load&lt;GameObject&gt;(ResourcePath) is the set.</summary>
    public const string ResourcePath = "Chapter 0/Shut shop";
    public const string CafeRoot = "ACE'S CAFE - layout study 02";

    /// <summary>The café's words on its front (the fascia, the gilding, the blade sign, the bench, the mosaic, the A-frame's
    /// faces), under the café's root: put away while shut, back at dusk.</summary>
    public const string Words = "30 - cafe redesign/Street 1 - the storefront's words";
    /// <summary>The café's own entrance, standing open: put away while the set's shut doorway stands in it.</summary>
    public const string Entrance = "12 - authored cafe interior/Layered windows, open doors and woven textiles/Entrance with rounded brass pulls";

    /// <summary>Everything on the shop's front that is the café's and not a shut shop's, by its place under the café's root.</summary>
    public static readonly string[] Storefront =
    {
        "08 - front patio bistro nook",
        "16 - POLYGON cafe details/Patio",
        "30 - cafe redesign/Art fixes/Patio (art fixes a07, a59, a61)",
        "18 - cafe furnishing/D - Entrance and waiting nook/Patio A-frame",
        Words,
        Entrance,
        "12 - authored cafe interior/Open door collision",
    };

    /// <summary>Of the words, what does not come back at dusk: the chalk faces lie on the patio's A-frame, which is still away.</summary>
    public static bool NotYet(string wordsChild) => wordsChild != null && wordsChild.StartsWith("CK_AFrameFace", System.StringComparison.Ordinal);

    /// <summary>The paper comes off one pane after another this far apart, each taking this long to drop this far (metres:
    /// a sheet is 2.2 m tall and ends behind its sill).</summary>
    public const float Stagger = .06f, FallSeconds = .42f, Drop = 2.35f;
    /// <summary>The door leaves' two sheets are named so in the model (Paper_D1, Paper_D2).</summary>
    public const string DoorPaper = "Paper_D";

    [SerializeField] Transform model;
    [SerializeField] GameObject ghost;
    [SerializeField] GameObject leaseBoard, chain, doorstep;
    [Tooltip("In the order they come off: the door's two, then the front from the door outwards, then the sides.")]
    [SerializeField] Transform[] papers = new Transform[0];
    [SerializeField] GameObject[] skylightsDay = new GameObject[0], skylightsLit = new GameObject[0];
    [SerializeField] Collider doorway;

    /// <summary>The look is the opened one (or on its way there).</summary>
    public bool Opened { get; private set; }
    /// <summary>The paper is coming off right now.</summary>
    public bool Opening { get; private set; }
    public int Panes => papers != null ? papers.Length : 0;
    /// <summary>How many panes still have their paper.</summary>
    public int PanesPapered
    {
        get
        {
            int n = 0;
            if (papers != null) foreach (Transform paper in papers) if (paper != null && paper.gameObject.activeSelf) n++;
            return n;
        }
    }
    public Transform Model => model;
    public GameObject Ghost => ghost;
    public Collider Doorway => doorway;

    Vector3[] homes;
    bool[] slides;
    Transform cafe;

    /// <summary>The prefab step's: which piece is which.</summary>
    public void Wire(Transform setModel, GameObject scrapedBoard, GameObject board, GameObject chainAndLock, GameObject post,
                     Transform[] panes, GameObject[] day, GameObject[] lit, Collider door)
    {
        model = setModel;
        ghost = scrapedBoard;
        leaseBoard = board;
        chain = chainAndLock;
        doorstep = post;
        papers = panes ?? new Transform[0];
        skylightsDay = day ?? new GameObject[0];
        skylightsLit = lit ?? new GameObject[0];
        doorway = door;
    }

    /// <summary>The set, stood on the café's building and shut (null when the prefab isn't in Resources).</summary>
    public static ShutShop Stand(Transform under)
    {
        GameObject prefab = Resources.Load<GameObject>(ResourcePath);
        if (prefab == null) return null;
        GameObject made = Instantiate(prefab, under);
        made.name = prefab.name;
        made.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
        ShutShop shop = made.GetComponent<ShutShop>();
        if (shop != null) shop.Shut();
        return shop;
    }

    /// <summary>The café's own storefront, put away (in play: the scene is reloaded when the cart's chapter ends, so nothing is
    /// put back). Returns how many were; what couldn't be found is added to problems.</summary>
    public static int PutTheStorefrontAway(Transform cafeRoot, List<string> problems)
    {
        int away = 0;
        if (cafeRoot == null) return 0;
        foreach (string path in Storefront)
        {
            Transform thing = cafeRoot.Find(path);
            if (thing == null) { problems?.Add("no \"" + path + "\""); continue; }
            thing.gameObject.SetActive(false);
            away++;
        }
        return away;
    }

    /// <summary>His name goes up: the café's words back on the front (all but the A-frame's faces: NotYet).</summary>
    public static bool NameUp(Transform cafeRoot)
    {
        Transform words = cafeRoot != null ? cafeRoot.Find(Words) : null;
        if (words == null) return false;
        foreach (Transform child in words) if (NotYet(child.name)) child.gameObject.SetActive(false);
        words.gameObject.SetActive(true);
        return true;
    }

    /// <summary>As the last owner left it.</summary>
    public void Shut()
    {
        Remember();
        StopAllCoroutines();
        Opening = false;
        Opened = false;
        for (int i = 0; i < papers.Length; i++)
        {
            if (papers[i] == null) continue;
            papers[i].localPosition = homes[i];
            papers[i].gameObject.SetActive(true);
        }
        Show(leaseBoard, true);
        Show(chain, true);
        Show(doorstep, true);
        Show(ghost, true);
        Skylights(false);
        if (Application.isPlaying) Lamps(false);
    }

    /// <summary>
    /// Storyboard 1, frame 9. The board, the chain and the post go; the lamps come on inside; the paper comes off pane by
    /// pane; then the scraped board gives way to the café's own words. atOnce (and always outside play): the end of it,
    /// with no show; the caller puts the words up (NameUp) where it wants them.
    /// </summary>
    public void Open(bool atOnce = false)
    {
        Remember();
        StopAllCoroutines();
        Opened = true;
        Show(leaseBoard, false);
        Show(chain, false);
        Show(doorstep, false);
        Skylights(true);
        if (Application.isPlaying) Lamps(true);
        if (atOnce || !Application.isPlaying)
        {
            foreach (Transform paper in papers) if (paper != null) paper.gameObject.SetActive(false);
            Show(ghost, false);
            Opening = false;
            if (Application.isPlaying) NameUp(Cafe());
            return;
        }
        StartCoroutine(Unpaper());
    }

    IEnumerator Unpaper()
    {
        Opening = true;
        float start = Time.unscaledTime;
        bool any = true;
        while (any)
        {
            any = false;
            float t = Time.unscaledTime - start;
            for (int i = 0; i < papers.Length; i++)
            {
                Transform paper = papers[i];
                if (paper == null || !paper.gameObject.activeSelf) continue;
                float u = (t - i * Stagger) / FallSeconds;
                if (u >= 1f) { paper.gameObject.SetActive(false); continue; }
                any = true;
                if (u <= 0f) continue;
                // A leaf's sheet is simply taken down (under its glass is the leaf's own panel, which would show it sliding).
                if (!slides[i]) { paper.gameObject.SetActive(false); continue; }
                // A window's lets go at the top and drops behind its sill: slowly, then all at once.
                paper.localPosition = homes[i] + Vector3.down * (Drop * u * u);
            }
            yield return null;
        }
        Show(ghost, false);
        NameUp(Cafe());
        Opening = false;
    }

    void Remember()
    {
        if (homes != null && homes.Length == papers.Length) return;
        homes = new Vector3[papers.Length];
        slides = new bool[papers.Length];
        for (int i = 0; i < papers.Length; i++)
        {
            homes[i] = papers[i] != null ? papers[i].localPosition : Vector3.zero;
            slides[i] = papers[i] != null && !papers[i].name.StartsWith(DoorPaper, System.StringComparison.Ordinal);
        }
    }

    Transform Cafe()
    {
        if (cafe == null)
        {
            GameObject root = GameObject.Find(CafeRoot);
            cafe = root != null ? root.transform : null;
        }
        return cafe;
    }

    void Skylights(bool lit)
    {
        foreach (GameObject glass in skylightsDay) Show(glass, !lit);
        foreach (GameObject glass in skylightsLit) Show(glass, lit);
    }

    // The café's own lamps (CafeDaylight's, inside the room): off behind the paper, on for the keys. The hour and the moon
    // are whoever's they were.
    static void Lamps(bool on)
    {
        CafeDaylight daylight = FindAnyObjectByType<CafeDaylight>();
        if (daylight != null) daylight.SetNight(daylight.HourOverride, daylight.MoonStrength, on ? 1f : 0f);
    }

    static void Show(GameObject thing, bool shown)
    {
        if (thing != null && thing.activeSelf != shown) thing.SetActive(shown);
    }
}
