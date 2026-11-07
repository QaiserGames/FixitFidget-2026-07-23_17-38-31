using UnityEngine;

// ---------------------------------------------------------------------------
// THE BACK SHELF: RESTOCK BY HAND (24 Oct 2026; Designer P's spec §2.5 and §6.6, one of the four things to do while waiting he
// chose)
//
// The café's stock beyond the drinks machine's 12 cups and 12 shots of beans sits here, on the back bar by the cup station
// (Fixit Fidget > Days > Props 1 places it, 2.9 m from the machine, on the staff side): what the Shop's restock adds to. When
// the machine is at 3 or fewer, the Now line says "Low on cups. Fetch more from the back shelf." (Downtime: a refill is first in
// the waiting jobs' order: it saves a stall later). E here: "Take cups and beans", a crate in one hand (StockCrate); at the
// machine's cup stack, "Refill the machine" fills it back to 12 of each. With a crate in hand, E here puts it back. Two full
// hands get the existing "Hands full". Talking at the counter needs no hand, and a device can still be picked up with the
// other one, so it never blocks a customer.
//
// 7 NOV 2026 (Round 3, his a3: "the back shelf by day: its 'Take cups and beans' line and the crate of three plain boxes"; his
// playtest of 6 Nov, M48: "And take cups and beans, the overall look and feel of that feels terrible.").
//   * THE WORDS say what happens, in the refill moment's own words: E here is "Refill: +9 cups, +9 beans" (TakeWordsFor), the
//     numbers that will pop over the machine when it goes in ("+9 cups, +9 beans": BeverageCupSupply.RefilledWords), worked out
//     the way ShopInventory.Refill works them out (up to 12 of each, as far as the shelf has them). So the chain reads as one
//     thing: "Low on cups. Fetch more." → here "Refill: +9 cups, +9 beans" → "Refill the drinks machine." → at the machine
//     "Refill the machine" → "+9 cups, +9 beans". Put back: "Put the refill back". The hand still says what's in it, "Cups and
//     beans" (StockCrate.Name).
//   * THE CRATE is H's two models when they're there: a sleeve of 20 cups (StockCrate_Sleeve) and a 1 kg bag of beans
//     (StockCrate_Bag), wired here by Fixit Fidget > Days > Props 2 (cupSleeve, beanBag), else found by name in a Resources
//     folder, else the code's three boxes as before (StockCrate.Make).
//
// 7 NOV 2026 (Round 5; his D14 A of 1 Nov: "Two stocks shown as two things (machine and a visible shelf), one refill taught once").
// The design plan's words: "The back shelf is a thing you can see from the machine: sleeves of cups and bags of beans that visibly
// go down." Props 1's crate stands with its back board to the room (yaw 180: the board faces the till, the machine's stand point
// and the overhead camera, which looks north), so the three white cylinders and two fabric boxes in its tiers were never seen from
// where Ace works, and they never changed with the stock either. So THE STOCK STANDS ON THE CRATE'S TOP now, as H's own models: a
// sleeve for every pack's worth of cups on the shelf (ShopInventory.RestockAdds: 20, more with Bulk Restock), stood on its base
// with its mouth up, and a bag for every pack's worth of beans, its label to the room, in two rows of two each (the back row
// first, so a sleeve that goes goes from the front, the room's side). The top is 1.42 m off the floor, under a standing eye (1.65
// m) and open to the overhead camera, so they read from the machine 2.9 m along the bar and from above. While a refill is in Ace's
// hand the shelf shows what will be left once it is in (ShopInventory.RefillWouldMove): taking it, a sleeve and a bag leave the
// shelf as he picks them up; putting it back, they come back. Built while playing, under the shelf, colliders off (E is the
// shelf's own trigger); nothing in the scene changes. Without H's models the crate's tiers keep Props 1's pieces, as before.
// ---------------------------------------------------------------------------
[DisallowMultipleComponent]
public sealed class BackShelf : Interactable
{
    public static BackShelf Instance { get; private set; }

    /// <summary>What E says here (PLACEHOLDER COPY). The take's own words are TakeWordsFor (the refill's numbers).</summary>
    public const string PutBackWords = "Put the refill back", EmptyWords = "The back shelf is empty", FullWords = "The machine is full";
    /// <summary>The take's words begin so (7 Nov 2026, a3): "Refill: +9 cups, +9 beans".</summary>
    public const string RefillLead = "Refill: ";

    [Tooltip("H's cup sleeve (the prefab StockCrate_Sleeve), set by Fixit Fidget › Days › Props 2. Empty (and none in a " +
             "Resources folder): the crate is the code's three boxes.")]
    [SerializeField] private GameObject cupSleeve;
    [Tooltip("H's bag of beans (the prefab StockCrate_Bag), set by Fixit Fidget › Days › Props 2.")]
    [SerializeField] private GameObject beanBag;

    /// <summary>The crate's cup sleeve model: the one Props 2 wired, else one named StockCrate_Sleeve in a Resources folder, else null.</summary>
    public GameObject CupSleeve => cupSleeve != null ? cupSleeve : Resources.Load<GameObject>(StockCrate.SleevePrefab);
    /// <summary>The crate's bag of beans model, found the same way.</summary>
    public GameObject BeanBag => beanBag != null ? beanBag : Resources.Load<GameObject>(StockCrate.BagPrefab);

    /// <summary>
    /// The take's words (7 Nov 2026, a3): "Refill: +9 cups, +9 beans", what the refill will put in the machine now (up to 12 of
    /// each, as far as the shelf has them: ShopInventory.Refill's own sums); "The machine is full" when nothing would go in.
    /// </summary>
    public static string TakeWordsFor(ShopInventory stock)
    {
        if (stock == null) return RefillLead + "cups and beans";
        stock.RefillWouldMove(out int cups, out int beans);   // 7 Nov 2026 (Round 5): the same sums, in one place
        return cups > 0 || beans > 0 ? RefillLead + BeverageCupSupply.RefilledWords(cups, beans) : FullWords;
    }

    // ------------------------------------------------------------------ 7 Nov 2026 (Round 5, D14 A): the stock on the shelf

    /// <summary>The most sleeves and bags the crate's top shows (two rows of two each); more stock than that shows as that many.</summary>
    public const int SleevesAtMost = 4, BagsAtMost = 4;
    /// <summary>The crate's top in its own frame (Props 1's "Top" board, 0.41 m up and 2 cm thick): where the stock stands.</summary>
    public const float TopY = .42f;
    // The two rows across the top, back (the wall's side, local -z) first, then front (the room's, local +z: the back board's
    // side, which faces the till); in each row two sleeves on one side and two bags on the other, a centimetre apart (the top is
    // 0.50 x 0.30 m: 2 x 8.8 cm sleeves and 2 x 14.7 cm bags fill its width).
    static readonly float[] RowZ = { -.075f, .075f };
    static readonly float[] SleeveX = { -.206f, -.108f }, BagX = { .0195f, .1765f };
    const string DisplayName = "Stock on the shelf (while playing)";

    Transform display;
    readonly System.Collections.Generic.List<GameObject> sleevesOnTop = new System.Collections.Generic.List<GameObject>();
    readonly System.Collections.Generic.List<GameObject> bagsOnTop = new System.Collections.Generic.List<GameObject>();
    int shownSleeves = -1, shownBags = -1;
    bool displayTried;

    /// <summary>How many sleeves of cups and bags of beans stand on the shelf now (0 each without H's models: StockShowing).</summary>
    public int SleevesShown => display != null ? Mathf.Max(0, shownSleeves) : 0;
    public int BagsShown => display != null ? Mathf.Max(0, shownBags) : 0;
    /// <summary>The stock stands on the crate's top as H's models (they are in the project).</summary>
    public bool StockShowing => display != null && display.gameObject.activeInHierarchy;
    /// <summary>The middle of the stock on the top, in the world (for a lab's photo), or the shelf's own middle.</summary>
    public Vector3 StockPoint => transform.TransformPoint(new Vector3(0f, TopY + .16f, 0f));

    /// <summary>The drawn box of the sleeves and bags standing on the top now (a lab's photo); false when none stands.</summary>
    public bool TryStockBounds(out Bounds bounds)
    {
        bounds = default;
        bool any = false;
        if (display == null) return false;
        foreach (Renderer r in display.GetComponentsInChildren<Renderer>(false))
        {
            if (r == null || !r.enabled) continue;
            if (!any) { bounds = r.bounds; any = true; }
            else bounds.Encapsulate(r.bounds);
        }
        return any;
    }

    /// <summary>
    /// How many of a pack's things stand for <paramref name="count"/> on the shelf: one for every <paramref name="perPack"/>,
    /// the last one part-used (8 cups is a sleeve), at most <paramref name="most"/>. Pure: the labs check it.
    /// </summary>
    public static int Shown(int count, int perPack, int most)
    {
        if (count <= 0) return 0;
        int per = Mathf.Max(1, perPack);
        return Mathf.Clamp((count + per - 1) / per, 0, Mathf.Max(0, most));
    }

    /// <summary>
    /// The sleeves and bags the shelf shows now: its stock, less what the refill in Ace's hand will take (it leaves the shelf as he
    /// picks it up). Pure but for the stock it reads: the labs compare it with SleevesShown and BagsShown.
    /// </summary>
    public static void ShownFor(ShopInventory stock, bool refillInHand, out int sleeves, out int bags)
    {
        sleeves = bags = 0;
        if (stock == null) return;
        int cups = stock.ShelfCups, beans = stock.ShelfBeans;
        if (refillInHand)
        {
            stock.RefillWouldMove(out int cupsIn, out int beansIn);
            cups -= cupsIn;
            beans -= beansIn;
        }
        int per = stock.RestockAdds;
        sleeves = Shown(cups, per, SleevesAtMost);
        bags = Shown(beans, per, BagsAtMost);
    }

    private void LateUpdate()
    {
        if (!Application.isPlaying) return;
        ShopInventory stock = ShopInventory.Instance;
        if (stock == null) return;
        if (display == null && !displayTried) BuildDisplay();
        if (display == null) return;
        ShownFor(stock, StockCrate.InHand(PlayerCarry.Instance) != null, out int sleeves, out int bags);
        if (sleeves == shownSleeves && bags == shownBags) return;
        shownSleeves = sleeves;
        shownBags = bags;
        for (int i = 0; i < sleevesOnTop.Count; i++) if (sleevesOnTop[i] != null) sleevesOnTop[i].SetActive(i < sleeves);
        for (int i = 0; i < bagsOnTop.Count; i++) if (bagsOnTop[i] != null) bagsOnTop[i].SetActive(i < bags);
    }

    // The top's four sleeves and four bags, made once (H's models, when the project has them), and Props 1's pieces in the tiers
    // switched off for this Play session: stock that never changed, behind the back board.
    private void BuildDisplay()
    {
        displayTried = true;
        GameObject sleeve = CupSleeve, bag = BeanBag;
        if (sleeve == null || bag == null) return;
        display = new GameObject(DisplayName).transform;
        display.SetParent(transform, false);
        for (int row = 0; row < RowZ.Length; row++)
            for (int i = 0; i < SleeveX.Length; i++)
                sleevesOnTop.Add(Stand(sleeve, $"Sleeve of cups {sleevesOnTop.Count + 1}", Quaternion.Euler(0f, 0f, 90f), new Vector3(SleeveX[i], TopY, RowZ[row])));
        for (int row = 0; row < RowZ.Length; row++)
            for (int i = 0; i < BagX.Length; i++)
                bagsOnTop.Add(Stand(bag, $"Bag of beans {bagsOnTop.Count + 1}", Quaternion.identity, new Vector3(BagX[i], TopY, RowZ[row])));
        foreach (Transform child in transform)
            if (child != display && (child.name.StartsWith("Cup sleeve") || child.name.StartsWith("Bean bag")))
                child.gameObject.SetActive(false);
    }

    // One of H's models stood on the top: turned (a sleeve stands on its base, its mouth up; a bag as it was built, its label to
    // the room), then moved so its drawn box's foot is on the top and its middle on (x, z), whatever its pivot. Colliders off
    // (never destroyed: StockCrate's rule), no shadows (a few centimetres of card, under the bar's lights).
    private GameObject Stand(GameObject prefab, string name, Quaternion turn, Vector3 at)
    {
        GameObject part = Instantiate(prefab, display, false);
        part.name = name;
        part.transform.localRotation = turn;
        part.transform.localPosition = Vector3.zero;
        foreach (Collider c in part.GetComponentsInChildren<Collider>(true)) c.enabled = false;
        foreach (Rigidbody body in part.GetComponentsInChildren<Rigidbody>(true)) { body.isKinematic = true; body.detectCollisions = false; }
        foreach (Renderer r in part.GetComponentsInChildren<Renderer>(true)) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        Bounds b = BoundsIn(display, part);
        part.transform.localPosition = new Vector3(at.x - b.center.x, at.y + .001f - b.min.y, at.z - b.center.z);
        part.SetActive(false);
        return part;
    }

    // A part's meshes' own boxes (Mesh.bounds, readable or not) in another transform's frame (StockCrate.LocalBounds' way).
    private static Bounds BoundsIn(Transform frame, GameObject part)
    {
        bool any = false;
        Bounds b = new Bounds(Vector3.zero, Vector3.zero);
        foreach (MeshFilter f in part.GetComponentsInChildren<MeshFilter>(true))
        {
            if (f.sharedMesh == null) continue;
            Bounds m = f.sharedMesh.bounds;
            Matrix4x4 toFrame = frame.worldToLocalMatrix * f.transform.localToWorldMatrix;
            for (int i = 0; i < 8; i++)
            {
                Vector3 corner = toFrame.MultiplyPoint3x4(new Vector3((i & 1) == 0 ? m.min.x : m.max.x, (i & 2) == 0 ? m.min.y : m.max.y, (i & 4) == 0 ? m.min.z : m.max.z));
                if (!any) { b = new Bounds(corner, Vector3.zero); any = true; }
                else b.Encapsulate(corner);
            }
        }
        return any ? b : new Bounds(Vector3.zero, new Vector3(.08f, .1f, .08f));
    }

    /// <summary>The take's words now (TakeWordsFor the café's stock).</summary>
    public static string TakeWords => TakeWordsFor(ShopInventory.Instance);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() => Instance = null;

    private void Awake() => Instance = this;

    private void OnDestroy() { if (Instance == this) Instance = null; }

    public override bool IsAvailable
    {
        get
        {
            DayClock clock = DayClock.Instance;
            if (clock != null && clock.DayOver || NightWalk.Instance != null && NightWalk.Instance.Active) return false;
            ShopInventory stock = ShopInventory.Instance;
            PlayerCarry carry = PlayerCarry.Current;
            if (stock == null || carry == null) return false;
            if (StockCrate.InHand(carry) != null) return true;               // put it back
            return carry.HasSpace && stock.CanRefill;                        // there's something to take to the machine
        }
    }

    public override string Prompt
    {
        get
        {
            PlayerCarry carry = PlayerCarry.Current;
            ShopInventory stock = ShopInventory.Instance;
            if (StockCrate.InHand(carry) != null) return PutBackWords;
            if (carry != null && !carry.HasSpace) return "Hands full";
            if (stock != null && stock.ShelfCups <= 0 && stock.ShelfBeans <= 0) return EmptyWords;
            return TakeWordsFor(stock);
        }
    }

    // 7 Nov 2026: "Hands full", an empty shelf and a full machine are reasons, not the take (Interactable.PromptIsReason).
    public override bool PromptIsReason
    {
        get
        {
            PlayerCarry carry = PlayerCarry.Current;
            if (StockCrate.InHand(carry) != null) return false;
            ShopInventory stock = ShopInventory.Instance;
            return carry != null && !carry.HasSpace || stock == null || !stock.CanRefill;
        }
    }

    public override void Interact(PlayerInteractor player)
    {
        if (!IsAvailable) return;
        PlayerCarry carry = player.GetComponent<PlayerCarry>();
        if (carry == null) return;
        StockCrate held = StockCrate.InHand(carry);
        if (held != null)
        {
            // One press puts it back: the stock never left the shelf.
            Destroy(held.gameObject);
            Sfx.Play("item.putdown", transform.position);
            return;
        }
        if (!carry.HasSpace) return;
        Renderer look = GetComponentInChildren<MeshRenderer>();
        Renderer lid = transform.Find("Cup sleeve 1") != null ? transform.Find("Cup sleeve 1").GetComponent<MeshRenderer>() : null;
        // 7 Nov 2026 (a3): H's sleeve and bag when they're wired (or in a Resources folder), else the code's boxes.
        StockCrate crate = StockCrate.Make(transform.position + Vector3.up * .45f, transform.rotation,
            look != null ? look.sharedMaterial : null, lid != null ? lid.sharedMaterial : null, CupSleeve, BeanBag);
        if (!carry.TryPickUp(crate)) { Destroy(crate.gameObject); return; }
        Sfx.Play("item.pickup", transform.position);
    }
}
