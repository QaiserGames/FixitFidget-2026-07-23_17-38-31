using UnityEngine;

// The café's cups and beans.
//
// RESTOCK BY HAND (24 Oct 2026; Designer P's spec §2.5 and §6.6, one of the four things to do while waiting he chose: "restocking
// by hand"). The stock is in two places now: the drinks machine holds 12 cups and 12 shots of beans (what every drink takes from:
// TakeCup, CanBrew, ConsumeBeans), and the rest waits on the back shelf (what the Shop's restock adds to, "+20 each, on
// the back shelf"). When the machine is at 3 or fewer and the shelf has stock, a refill is something to do while waiting
// (Downtime, the Now line: "Low on cups. Fetch more from the back shelf."): a crate from the back shelf (BackShelf) carried to
// the cup stack fills the machine back to 12 of each (Refill). What's left in the machine stays overnight: no free morning
// refill. The start is the old 20 of each: 12 in the machine, 8 on the shelf.
//
// Cups and Beans stay the café's WHOLE stock (the machine and the shelf together), so the recap's Shop, the HUD's stock chips,
// the save and the labs read what they always read; MachineCups / MachineBeans are what's in the machine, ShelfCups / ShelfBeans
// what's on the shelf. CupsLow / BeansLow stay the whole stock's "low" (the recap phone's Shop "!"); MachineLow
// is the machine's. The save keeps the whole stock in cups / beans as before, plus the machine's share (SaveData.machineCups,
// additive: an older save fills the machine from its stock at load, ApplyTheSavedSplit). CanMake (can this order be taken, or
// must Ace apologise) reads the whole stock: a refill brings the shelf's to the machine.
//
// PACKS (2 Nov 2026, Round 2; his playtest, N056 at 12:38: "I don't like that when you restock it just adds twenty. It's plus
// twenty. No, it needs to feel and have more logic"). The restock is two things you'd buy, not "+20 each": a sleeve of cups and
// a bag of beans, each on its own button in the phone's Shop ("A sleeve of 20 cups · $12", "A 1 kg bag of beans · $18", the
// plan he took). Both onto the back shelf, as before. The cost of a drink's stock stays exactly where it was: a drink takes one
// cup and one bean (every DrinkDefinition), $30 bought 20 of each, $1.50 a drink; now $12 / 20 = $0.60 a cup and $18 / 20 =
// $0.90 a bean, $1.50 a drink. What changes is the choice: buy only what is low. Bulk Restock (UpgradeManager.ExtraRestock,
// +5 a level) makes each pack bigger at the same price (a sleeve of 25, a 1.25 kg bag; then 30 and 1.5 kg): a bag's weight
// is its beans at 20 to the kilo. BuyRestock (both packs, RestockCost $30) stays for the scene's old three-column shop
// (UpgradeShopUI). No new resource and no new rule: the same two stocks, bought at closing, saved at once.
//
// THE TWO STOCKS AS TWO NUMBERS (7 Nov 2026, Round 5; his D14 A of 1 Nov, "Two stocks shown as two things"). His N156 (1 Nov,
// 37:35): "it says that we have 30 cups and 29, but they still say that we're out... I wonder what kind of bug is happening"; N172
// (41:26): "I have enough beans!". The Shop counted the whole stock, the HUD's chip the machine's, and nothing ever showed the two
// together, so a sound model read as a bug (E1 N8). Now every place that counts says the same two numbers the same way, from here
// (StockWords): the chip bottom right ("Cups · Machine 2 · Shelf 27", HudCorners), the Shop's pack tile ("Machine 2" over "Shelf
// 27", StockLines: the tile is 180 px wide, one line would run past it), the refill's card (RefillGuide). The numbers are the ones
// drinks take from (the machine) and the refill takes from (the back shelf), never their sum.
public class ShopInventory : MonoBehaviour
{
    public static ShopInventory Instance { get; private set; }

    [SerializeField] private int cups = 20;
    [SerializeField] private int beans = 20;

    [Header("Restocking: a pack each (2 Nov 2026)")]
    [Tooltip("What one pack holds before Bulk Restock: the sleeve's cups, the bag's beans (20 = a 1 kg bag).")]
    [SerializeField] private int restockAmount = 20;
    [SerializeField] private int cupsPackCost = 12;
    [SerializeField] private int beansPackCost = 18;

    /// <summary>A bag of beans' beans to the kilo: the 1 kg bag holds the 20 a restock always added.</summary>
    public const int BeansPerKilo = 20;

    /// <summary>The two packs the Shop sells.</summary>
    public enum Pack { Cups, Beans }

    /// <summary>What the drinks machine holds when it's full, cups and shots of beans (§2.5).</summary>
    public const int MachineHolds = 12;

    // The machine's share and the shelf's (24 Oct 2026). cups / beans above are the starting whole stock (the Inspector's).
    private int machineCups, machineBeans, shelfCups, shelfBeans;
    private bool split;

    /// <summary>The café's whole stock: the machine and the back shelf together (the Shop, the HUD's chips, the save).</summary>
    public int Cups { get { Split(); return machineCups + shelfCups; } }
    public int Beans { get { Split(); return machineBeans + shelfBeans; } }
    /// <summary>What's in the drinks machine: what drinks take from.</summary>
    public int MachineCups { get { Split(); return machineCups; } }
    public int MachineBeans { get { Split(); return machineBeans; } }
    /// <summary>What waits on the back shelf: what a refill brings to the machine.</summary>
    public int ShelfCups { get { Split(); return shelfCups; } }
    public int ShelfBeans { get { Split(); return shelfBeans; } }
    /// <summary>Both packs together (the old restock's $30): the scene's three-column shop (UpgradeShopUI) still sells them as one.</summary>
    public int RestockCost => cupsPackCost + beansPackCost;
    public int RestockAmount => restockAmount;

    /// <summary>What one pack holds (the sleeve's cups, the bag's beans): the amount, plus the Bulk Restock upgrade's bonus.
    /// The recap phone's Shop names it ("A sleeve of 20 cups"), and BuyPack adds it.</summary>
    public int RestockAdds => restockAmount + (UpgradeManager.Instance != null ? UpgradeManager.Instance.ExtraRestock : 0);

    /// <summary>What a pack costs (2 Nov 2026): the sleeve of cups $12, the bag of beans $18.</summary>
    public int PackCost(Pack pack) => pack == Pack.Cups ? cupsPackCost : beansPackCost;

    /// <summary>
    /// A pack as the phone's Shop names it: "A sleeve of 20 cups", "A 1 kg bag of beans" (Bulk Restock's bigger bag: "A 1.25 kg
    /// bag of beans"). The weight is the bag's beans at BeansPerKilo, so it grows with the pack.
    /// </summary>
    public string PackName(Pack pack)
    {
        int adds = RestockAdds;
        if (pack == Pack.Cups) return $"A sleeve of {adds} cups";
        float kilos = adds / (float)BeansPerKilo;
        return $"A {kilos.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture)} kg bag of beans";
    }

    /// <summary>
    /// 7 Nov 2026 (the Shop as tiles; his 6 Nov: "less words and more pictures"): a pack's name on its tile, its size alone under
    /// its picture: "20 cups", "1 kg beans" (Bulk Restock's bigger: "25 cups", "1.25 kg beans"). The picture says sleeve and bag.
    /// (PackName, the whole sentence, stays for the scene's old three-column shop's words and the labs.)
    /// </summary>
    public string PackShortName(Pack pack)
    {
        int adds = RestockAdds;
        if (pack == Pack.Cups) return $"{adds} cups";
        float kilos = adds / (float)BeansPerKilo;
        return $"{kilos.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture)} kg beans";
    }

    /// <summary>Under this many is "low" (the recap phone marks it, and its Shop tile and the Shop's tile on the bar get a "!").</summary>
    public const int LowStock = 10;
    public bool CupsLow => Cups < LowStock;
    public bool BeansLow => Beans < LowStock;

    /// <summary>The machine is at Downtime.RefillAt (3) or fewer cups or beans.</summary>
    public bool MachineLow => MachineCups <= Downtime.RefillAt || MachineBeans <= Downtime.RefillAt;
    /// <summary>A refill would bring something: the machine short of full and the shelf with some of what it's short of.</summary>
    public bool CanRefill => MachineCups < MachineHolds && ShelfCups > 0 || MachineBeans < MachineHolds && ShelfBeans > 0;
    /// <summary>The machine is low and the shelf can fill it (§2.5: something to do while waiting).</summary>
    public bool RefillWanted => MachineCups <= Downtime.RefillAt && ShelfCups > 0 || MachineBeans <= Downtime.RefillAt && ShelfBeans > 0;

    /// <summary>
    /// 7 Nov 2026 (Round 5, D14 A): one stock's two numbers, the machine's and the back shelf's, as every counter says them:
    /// "Machine 2 · Shelf 27" (the HUD's chip after "Cups · ", the refill's card).
    /// </summary>
    public string StockWords(Pack pack) => pack == Pack.Cups
        ? $"Machine {MachineCups} · Shelf {ShelfCups}"
        : $"Machine {MachineBeans} · Shelf {ShelfBeans}";

    /// <summary>The same two numbers on two lines, "Machine 2" over "Shelf 27": the Shop's pack tile (180 px wide), its line.</summary>
    public string StockLines(Pack pack) => pack == Pack.Cups
        ? $"Machine {MachineCups}\nShelf {ShelfCups}"
        : $"Machine {MachineBeans}\nShelf {ShelfBeans}";

    /// <summary>
    /// What a refill would move from the back shelf into the machine now (Refill's own sums: up to MachineHolds of each, as far
    /// as the shelf has them). The back shelf's words say it ("Refill: +9 cups, +9 beans"), and while a refill is in Ace's hand
    /// the shelf shows its sleeves and bags without it (BackShelf: they visibly go down as he takes it).
    /// </summary>
    public void RefillWouldMove(out int cupsIn, out int beansIn)
    {
        Split();
        cupsIn = Mathf.Clamp(MachineHolds - machineCups, 0, Mathf.Max(0, shelfCups));
        beansIn = Mathf.Clamp(MachineHolds - machineBeans, 0, Mathf.Max(0, shelfBeans));
    }

    private void Awake()
    {
        Instance = this;
        Split();
    }

    // The save's split, after GameBootstrap (order -100) has pushed the whole stock in with SetStock.
    private void Start() => ApplyTheSavedSplit();

    // The first look: the Inspector's whole stock, the machine filled from it.
    private void Split()
    {
        if (split) return;
        split = true;
        Fill(cups, beans);
    }

    private void Fill(int totalCups, int totalBeans)
    {
        totalCups = Mathf.Max(0, totalCups);
        totalBeans = Mathf.Max(0, totalBeans);
        machineCups = Mathf.Min(totalCups, MachineHolds);
        machineBeans = Mathf.Min(totalBeans, MachineHolds);
        shelfCups = totalCups - machineCups;
        shelfBeans = totalBeans - machineBeans;
    }

    // Save system pushes restored stock in here on load: the whole stock, the machine filled from it (an older save's way; the
    // saved machine share, when there is one, follows in Start).
    public void SetStock(int newCups, int newBeans)
    {
        split = true;
        Fill(newCups, newBeans);
    }

    /// <summary>The whole stock and how much of it is in the machine (24 Oct 2026; -1: fill the machine from the stock).</summary>
    public void SetStock(int newCups, int newBeans, int inMachineCups, int inMachineBeans)
    {
        SetStock(newCups, newBeans);
        if (inMachineCups >= 0)
        {
            machineCups = Mathf.Clamp(inMachineCups, 0, Mathf.Min(MachineHolds, newCups));
            shelfCups = Mathf.Max(0, newCups) - machineCups;
        }
        if (inMachineBeans >= 0)
        {
            machineBeans = Mathf.Clamp(inMachineBeans, 0, Mathf.Min(MachineHolds, newBeans));
            shelfBeans = Mathf.Max(0, newBeans) - machineBeans;
        }
    }

    private void ApplyTheSavedSplit()
    {
        SaveData loaded = SaveManager.Instance != null ? SaveManager.Instance.Loaded : null;
        if (loaded == null || loaded.machineCups < 0 && loaded.machineBeans < 0) return;
        SetStock(Cups, Beans, loaded.machineCups, loaded.machineBeans);
    }

    public bool TakeCup()
    {
        Split();
        if (machineCups <= 0) return false;
        machineCups--;
        return true;
    }

    // Putting an unwanted cup back. Without this, picking up a cup with no
    // order waiting left you holding it with nowhere to go — carry is 1, so
    // you had to dump it on a shelf slot a device needed.
    // (24 Oct 2026: back into the machine's stack, or onto the shelf when the machine is full.)
    public void ReturnCup()
    {
        Split();
        if (machineCups < MachineHolds) machineCups++;
        else shelfCups++;
    }

    public bool CanBrew(DrinkDefinition drink)
    {
        if (drink == null) return false;
        Split();
        return machineBeans >= Mathf.Max(0, drink.beansCost);
    }

    public bool ConsumeBeans(DrinkDefinition drink)
    {
        if (!CanBrew(drink)) return false;
        machineBeans -= Mathf.Max(0, drink.beansCost);
        return true;
    }

    public bool CanMake(DrinkDefinition drink)
    {
        if (drink == null) return false;
        Split();
        // Prebrewing has already spent stock. A finished drink remains sellable
        // when the inventory is empty; a purchased empty cup can still be filled.
        bool emptyCup = false;
        foreach (DrinkJob cup in DrinkJob.Live)
        {
            if (cup == null) continue;
            if (cup.Drink == drink && cup.CanHandBack) return true;
            if (cup.IsEmpty && !cup.Locked) emptyCup = true;
        }
        foreach (BeverageSlot slot in FindObjectsByType<BeverageSlot>(FindObjectsInactive.Exclude))
            if (slot.drink == drink && slot.IsPouring && slot.Cup != null) return true;
        // 24 Oct 2026 (Days): the WHOLE stock, the back shelf's too. A refill (one trip, about 8 s) brings it to the machine, so a
        // customer is never turned away, nor apologised to, while the shelf has what their drink takes (P's §2.5: "now that
        // only happens when the shelf is empty too"). Taking the cup and brewing read the machine (TakeCup, CanBrew).
        return (machineCups + shelfCups >= Mathf.Max(1, drink.cupsCost) || emptyCup)
               && machineBeans + shelfBeans >= Mathf.Max(0, drink.beansCost);
    }

    /// <summary>
    /// A crate from the back shelf into the machine (24 Oct 2026): it fills back to MachineHolds of each from the shelf. True
    /// when anything moved.
    /// </summary>
    public bool Refill()
    {
        Split();
        int cupsIn = Mathf.Min(shelfCups, MachineHolds - machineCups), beansIn = Mathf.Min(shelfBeans, MachineHolds - machineBeans);
        cupsIn = Mathf.Max(0, cupsIn);
        beansIn = Mathf.Max(0, beansIn);
        machineCups += cupsIn;
        shelfCups -= cupsIn;
        machineBeans += beansIn;
        shelfBeans -= beansIn;
        if (cupsIn + beansIn > 0) Downtime.Today.refills++;
        return cupsIn + beansIn > 0;
    }

    /// <summary>Both packs at once for RestockCost (the scene's three-column shop, UpgradeShopUI.TryRestock). False if the till
    /// can't pay for both.</summary>
    public bool BuyRestock()
    {
        if (ShopEconomy.Instance == null) return false;
        if (ShopEconomy.Instance.Money < RestockCost) return false;

        ShopEconomy.Instance.AddMoney(-RestockCost);

        // 24 Oct 2026 (Days): onto the back shelf (P's §2.5): the machine is filled from it by hand.
        Split();
        int adds = RestockAdds;
        shelfCups += adds;
        shelfBeans += adds;
        return true;
    }

    /// <summary>One pack (2 Nov 2026): its price from the till, its cups or beans onto the back shelf. False if the till can't pay.</summary>
    public bool BuyPack(Pack pack)
    {
        if (ShopEconomy.Instance == null) return false;
        int cost = PackCost(pack);
        if (ShopEconomy.Instance.Money < cost) return false;

        ShopEconomy.Instance.AddMoney(-cost);
        Split();
        if (pack == Pack.Cups) shelfCups += RestockAdds;
        else shelfBeans += RestockAdds;
        return true;
    }

    /// <summary>
    /// The phone's Shop buys a pack: only while the day is over (the recap's purchases, as UpgradeShopUI.TryBuy), and saved at
    /// once, with both the money gone and the pack on the shelf. False if it couldn't.
    /// </summary>
    public static bool TryBuyPack(Pack pack)
    {
        if (DayClock.Instance == null || !DayClock.Instance.DayOver) return false;
        if (Instance == null || !Instance.BuyPack(pack)) return false;
        if (SaveManager.Instance != null) SaveManager.Instance.TrySaveRecap();
        else Debug.LogError("[Save] Purchase could not be saved: no SaveManager.");
        return true;
    }
}
