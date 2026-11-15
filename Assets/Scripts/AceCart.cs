using UnityEngine;

// ---------------------------------------------------------------------------
// ACE'S BARROW, AS THE GAME STANDS IT (14 Nov 2026; storyboard 1, step 3)
//
// The cart of storyboard 1 ("A cart, not a counter. 2.2 metres long ... Every part is a place Ace works or shows how the
// cart works"), as one set the cart's chapter stands on its pitch: the kit's five models (Tools/Blender/cart_kit.py) put
// together once, in the Editor, into a prefab (Resources/Chapter 0/Cart; Fixit Fidget > Cart > Cart 3), with this on its
// root to say which piece is which. Nothing of it is in the saved scene.
//
// ITS SIZE (15 Nov 2026, after the morning's first whole run on his Mac). The kit is drawn life size (Tools/Blender/cart_kit.py:
// a 2.2 m top at 0.92 m, grips at 0.72 m). The people here are a tenth bigger than life (the café's rig stands at 1.1: Ace's
// shoulders are 1.60 m up, his reach 0.74 m), and what they work at is sized to them: the café's bench is 1.01 m where a
// workbench is 0.92. Stood life size, the barrow's top came to his thighs and its grips were out of his arms' reach (his
// fists stopped 4 to 8 cm short of them). So the set stands a tenth bigger too (Stand): its top at the café's bench's height,
// its grips where his hands hang. The prefab keeps the kit's own numbers (Kit...); everything the game asks is as it stands.
//
//   CT_Cart           the barrow. Its front (the painted name) faces +Z: the customers, and across the street the shop.
//                     Ace works from its -Z side. +X is the coffee end (legs and handles), -X the repair end (wheels).
//   CT_LeverMachine   on Seat_Machine, turned to face Ace. The café's Coffee slot is seated on it (CartChapter): its cup
//                     under the group, its paddle on the lever, which comes down while it pours (Update).
//   CT_Tin, CT_CoinSaucer, CT_Basket    the till ("Coins, no register") and where a broken thing waits.
//
// WHAT MOVES. The parasol (open or furled, never both), the lantern and the bench lamp (a lit glass and a small light
// each), the lever, and, while Ace pushes it to its pitch, the whole barrow: lifted a little by its handles, its two
// wheels turning with the ground (Roll).
// ---------------------------------------------------------------------------
[DisallowMultipleComponent]
public sealed class AceCart : MonoBehaviour
{
    /// <summary>Resources.Load&lt;GameObject&gt;(ResourcePath) is the set.</summary>
    public const string ResourcePath = "Chapter 0/Cart";

    /// <summary>How much bigger than the kit the set stands in the street: the people's own scale (the café's rig, 1.1).</summary>
    public const float Scale = 1.1f;
    /// <summary>The kit's own numbers (life size, the prefab's): the top's length, depth and height, the wheels' radius and where
    /// their axle is from the cart's middle, the grips' middles (from the cart's middle, over the ground, either side of its
    /// line), and where the box that keeps Ace from walking through the shafts ends.</summary>
    public const float KitLength = 2.2f, KitDepth = .8f, KitTop = .92f, KitWheelRadius = .33f, KitAxleX = -.7f,
                       KitGripX = 1.555f, KitGripY = .721f, KitGripHalf = .369f, KitShaftsEnd = 1.52f, KitShaftsHalfDepth = .4f;
    /// <summary>The same as it stands in the street (metres).</summary>
    public const float Length = KitLength * Scale, Depth = KitDepth * Scale, Top = KitTop * Scale, WheelRadius = KitWheelRadius * Scale,
                       AxleX = KitAxleX * Scale, GripX = KitGripX * Scale, GripY = KitGripY * Scale, GripHalf = KitGripHalf * Scale,
                       ShaftsEnd = KitShaftsEnd * Scale, ShaftsHalfDepth = KitShaftsHalfDepth * Scale;
    /// <summary>How far the handles lift the legs off the ground while it rolls (degrees about the axle).</summary>
    public const float LiftDegrees = 3.2f;
    /// <summary>The lever's swing while a coffee pours (degrees, toward Ace).</summary>
    public const float LeverDegrees = 62f;

    [SerializeField] Transform barrow;
    [SerializeField] GameObject parasolOpen, parasolFurled, glowLantern, glowLamp;
    [SerializeField] Light lantern, lamp;
    [SerializeField] Transform wheelA, wheelB, machine, lever, tin, saucer, basket;
    [SerializeField] Transform seatStage, seatDevice, seatCups, seatCup, standAce;
    [SerializeField] Transform[] standGuests = new Transform[0];

    public Transform Barrow => barrow;
    public Transform Machine => machine;
    public Transform Lever => lever;
    public Transform Tin => tin;
    public Transform Basket => basket;
    /// <summary>Where the bench's mat lies (its middle, on the top).</summary>
    public Transform SeatStage => seatStage;
    /// <summary>Where a broken thing waits: the basket's floor.</summary>
    public Transform SeatDevice => seatDevice;
    /// <summary>Where the cups stand.</summary>
    public Transform SeatCups => seatCups;
    /// <summary>Where a cup stands under the machine's group.</summary>
    public Transform SeatCup => seatCup;
    public Transform StandAce => standAce;
    public Transform[] StandGuests => standGuests;
    public bool ParasolOpen => parasolOpen != null && parasolOpen.activeSelf;
    public bool LanternLit => glowLantern != null && glowLantern.activeSelf;
    /// <summary>The slot whose pour brings the lever down (the café's Coffee slot, seated here by the cart's chapter).</summary>
    public BeverageSlot Pours { get; set; }
    /// <summary>How far down the lever is, 0 to 1 (labs).</summary>
    public float LeverDown { get; private set; }

    Quaternion leverRest, wheelARest, wheelBRest;
    bool leverKnown;
    float opening = 1f;
    Vector3 parasolScale = Vector3.one;

    /// <summary>The prefab step's: which piece is which.</summary>
    public void Wire(Transform cart, GameObject open, GameObject furled, GameObject lanternGlass, GameObject lampGlass, Light lanternLight, Light lampLight,
                     Transform a, Transform b, Transform leverMachine, Transform leverArm, Transform till, Transform coins, Transform wire,
                     Transform stage, Transform device, Transform cups, Transform cup, Transform ace, Transform[] guests)
    {
        barrow = cart;
        parasolOpen = open; parasolFurled = furled; glowLantern = lanternGlass; glowLamp = lampGlass;
        lantern = lanternLight; lamp = lampLight;
        wheelA = a; wheelB = b; machine = leverMachine; lever = leverArm; tin = till; saucer = coins; basket = wire;
        seatStage = stage; seatDevice = device; seatCups = cups; seatCup = cup; standAce = ace;
        standGuests = guests ?? new Transform[0];
    }

    /// <summary>The set, stood at a place facing the shop (null when the prefab isn't in Resources).</summary>
    public static AceCart Stand(Transform under, Vector3 at)
    {
        GameObject prefab = Resources.Load<GameObject>(ResourcePath);
        if (prefab == null) return null;
        GameObject made = Instantiate(prefab, under);
        made.name = prefab.name;
        made.transform.SetPositionAndRotation(at, Quaternion.identity);
        made.transform.localScale = Vector3.one * Scale;   // (under an unscaled parent: the chapter's own object)
        return made.GetComponent<AceCart>();
    }

    void Awake()
    {
        if (lever != null) { leverRest = lever.localRotation; leverKnown = true; }
        if (wheelA != null) wheelARest = wheelA.localRotation;
        if (wheelB != null) wheelBRest = wheelB.localRotation;
        if (parasolOpen != null) parasolScale = parasolOpen.transform.localScale;
    }

    void Update()
    {
        // The lever comes down with the pour and goes back up after it (a lever machine's one stroke).
        float want = Pours != null && Pours.IsPouring ? 1f : 0f;
        LeverDown = Mathf.MoveTowards(LeverDown, want, Time.deltaTime * (want > LeverDown ? 3.2f : 1.6f));
        if (leverKnown && lever != null)
            // About the machine's own side-to-side axis, toward its operator (its +Z): Ace.
            lever.localRotation = Quaternion.AngleAxis(LeverDegrees * Mathf.SmoothStep(0f, 1f, LeverDown), Vector3.right) * leverRest;
        // The parasol opening: out from its pole in a third of a second.
        if (opening < 1f && parasolOpen != null)
        {
            opening = Mathf.MoveTowards(opening, 1f, Time.unscaledDeltaTime / .32f);
            float k = 1f - Mathf.Pow(1f - opening, 3f);
            parasolOpen.transform.localScale = new Vector3(parasolScale.x * Mathf.Lerp(.12f, 1f, k), parasolScale.y * Mathf.Lerp(.8f, 1f, k), parasolScale.z * Mathf.Lerp(.12f, 1f, k));
        }
    }

    /// <summary>The parasol open (the cart is trading) or furled (dawn, dusk). show: it opens before the eyes.</summary>
    public void SetParasol(bool open, bool show = false)
    {
        if (parasolFurled != null) parasolFurled.SetActive(!open);
        if (parasolOpen == null) return;
        parasolOpen.SetActive(open);
        opening = open && show && Application.isPlaying ? 0f : 1f;
        if (opening >= 1f) parasolOpen.transform.localScale = parasolScale;
    }

    /// <summary>Solid for Ace (set down on its pitch: its body, and a box along its shafts so nobody walks through them) or
    /// not (while he pushes it: his lane keeps him behind its grips, where he stands between the shafts' ends, and a solid
    /// thing moved ahead of him every frame would catch his feet).</summary>
    public void SetSolid(bool solid)
    {
        foreach (BoxCollider box in GetComponents<BoxCollider>()) box.enabled = solid;
    }

    /// <summary>The lantern lit (dawn, dusk): its glass, and its pool of light.</summary>
    public void SetLantern(bool lit)
    {
        if (glowLantern != null) glowLantern.SetActive(lit);
        if (lantern != null) lantern.enabled = lit;
    }

    /// <summary>The bench lamp lit.</summary>
    public void SetLamp(bool lit)
    {
        if (glowLamp != null) glowLamp.SetActive(lit);
        if (lamp != null) lamp.enabled = lit;
    }

    /// <summary>
    /// The barrow at a place along the pavement, rolling: its legs lifted off the ground by <paramref name="lift"/> (0 set
    /// down, 1 carried by its handles), its wheels turned as far as it has come. at is where its middle would stand, set down.
    /// </summary>
    public void Roll(Vector3 at, float lift, float rolledMetres)
    {
        // Lifting by the handles turns the whole set about the wheels' axle (the wheels stay on the ground).
        Quaternion tilt = Quaternion.Euler(0f, 0f, LiftDegrees * Mathf.Clamp01(lift));
        var axle = new Vector3(AxleX, WheelRadius, 0f);
        transform.SetPositionAndRotation(at + axle - tilt * axle, tilt);
        // Rolling toward -X (the repair end leads): the wheels turn about the barrow's depth, whatever their own axes are.
        Quaternion turned = Quaternion.AngleAxis(rolledMetres / WheelRadius * Mathf.Rad2Deg, Vector3.forward);
        if (wheelA != null) wheelA.localRotation = turned * wheelARest;
        if (wheelB != null) wheelB.localRotation = turned * wheelBRest;
    }

    /// <summary>Where a grip of the handles is now (the left one as Ace pushes, or the right).</summary>
    public Vector3 Grip(bool left) => transform.TransformPoint(new Vector3(KitGripX, KitGripY, left ? -KitGripHalf : KitGripHalf));
}
