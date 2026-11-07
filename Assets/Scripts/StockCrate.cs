using UnityEngine;

// ---------------------------------------------------------------------------
// A CRATE OF CUPS AND BEANS (24 Oct 2026; Designer P's spec §2.5 and §6.6, restock by hand)
//
// Taken from the back shelf (BackShelf: "Take cups and beans"), carried in one hand to the drinks machine's cup stack ("Refill
// the machine": ShopInventory.Refill fills it back to 12 of each from the shelf), or put back on the shelf with one press.
// PlayerCarry carries only a JobBase, so the crate is one: nobody's, no pay, never handed to anyone, never set down on a
// counter or the bench (DropInteractable.Takes and ItemSlotArea refuse it). It is a token: nothing moves until the refill.
// Made in code, a small box in the back shelf's own colours; it goes when it's used or put back. Never saved (a crate in hand
// at closing just goes: the stock never left the shelf).
//
// 7 NOV 2026 (Round 3, his a3: "the crate of three plain boxes"; M48: "the overall look and feel of that feels terrible"). With
// H's two models (a sleeve of 20 cups, StockCrate_Sleeve, and a 1 kg bag of beans, StockCrate_Bag: Tools/Blender/stock_crate.py)
// the crate is those two, side by side, standing on its origin, instead of the boxes; their own colliders are switched off
// (never destroyed: PlayerCarry switches a held thing's colliders off and back to how they were, so a collider gone in the same
// frame would be a missing one when it puts them back), and the crate's one box collider wraps them. Without them, the three
// boxes as before (BackShelf says where the models come from).
// ---------------------------------------------------------------------------
[DisallowMultipleComponent]
public sealed class StockCrate : JobBase
{
    /// <summary>What the HUD's "in hand" line calls it (PlayerCarry.Summary reads the object's name).</summary>
    public const string Name = "Cups and beans";
    /// <summary>H's prefabs' names (Round 3's hand-off, a3), and what their copies are called inside the crate.</summary>
    public const string SleevePrefab = "StockCrate_Sleeve", BagPrefab = "StockCrate_Bag";
    public const string SleeveName = "Cup sleeve (StockCrate_Sleeve)", BagName = "Bean bag (StockCrate_Bag)";

    public override JobFamily Family => JobFamily.Cafe;
    public override bool IsComplete => true;
    /// <summary>Never handed to anyone.</summary>
    public override bool CanHandBack => false;

    /// <summary>The crate is H's two models (true), or the code's three boxes (7 Nov 2026).</summary>
    public bool Modelled { get; private set; }

    private void Awake()
    {
        payout = 0;
        restHeight = .09f;
    }

    /// <summary>
    /// A crate at <paramref name="at"/>: H's <paramref name="sleeve"/> and <paramref name="bag"/> side by side when both are given
    /// (7 Nov 2026), else three boxes in <paramref name="look"/>'s colours (the back shelf's own material; null: Unity's default).
    /// </summary>
    public static StockCrate Make(Vector3 at, Quaternion facing, Material look, Material lid, GameObject sleeve = null, GameObject bag = null)
    {
        var root = new GameObject(Name);
        root.transform.SetPositionAndRotation(at, facing);
        bool modelled = sleeve != null && bag != null;
        Bounds solid;
        if (modelled) solid = Models(root.transform, sleeve, bag);
        else
        {
            Box(root.transform, "Crate", new Vector3(0f, .07f, 0f), new Vector3(.24f, .14f, .17f), look);
            Box(root.transform, "Cup sleeves", new Vector3(-.05f, .16f, 0f), new Vector3(.07f, .06f, .07f), lid);
            Box(root.transform, "Bean bag", new Vector3(.06f, .16f, 0f), new Vector3(.09f, .05f, .10f), look);
            solid = new Bounds(new Vector3(0f, .09f, 0f), new Vector3(.24f, .18f, .17f));
        }
        // Solid, for nothing to walk through while it is down for a frame; PlayerCarry switches colliders off while it's held.
        BoxCollider box = root.AddComponent<BoxCollider>();
        box.center = solid.center;
        box.size = solid.size;
        StockCrate crate = root.AddComponent<StockCrate>();
        crate.Modelled = modelled;
        return crate;
    }

    private static void Box(Transform parent, string name, Vector3 at, Vector3 size, Material material)
    {
        GameObject part = GameObject.CreatePrimitive(PrimitiveType.Cube);
        part.name = name;
        Collider c = part.GetComponent<Collider>();
        if (c != null) Destroy(c);
        part.transform.SetParent(parent, false);
        part.transform.localPosition = at;
        part.transform.localScale = size;
        if (material != null) part.GetComponent<MeshRenderer>().sharedMaterial = material;
    }

    // H's two models side by side along the crate's x (the sleeve on the left, the bag on the right, a centimetre apart), their
    // bottoms on its origin and their middles on its z, whatever their own pivots. Returns what they fill, in the crate's frame.
    private static Bounds Models(Transform root, GameObject sleevePrefab, GameObject bagPrefab)
    {
        GameObject s = Part(root, sleevePrefab, SleeveName), b = Part(root, bagPrefab, BagName);
        Bounds sb = LocalBounds(root, s), bb = LocalBounds(root, b);
        const float gap = .01f;
        float left = -(sb.size.x + gap + bb.size.x) * .5f;
        s.transform.localPosition += new Vector3(left - sb.min.x, -sb.min.y, -sb.center.z);
        b.transform.localPosition += new Vector3(left + sb.size.x + gap - bb.min.x, -bb.min.y, -bb.center.z);
        Bounds all = LocalBounds(root, s);
        all.Encapsulate(LocalBounds(root, b));
        return all;
    }

    private static GameObject Part(Transform root, GameObject prefab, string name)
    {
        GameObject part = Instantiate(prefab, root, false);
        part.name = name;
        part.transform.localRotation = Quaternion.identity;
        foreach (Collider c in part.GetComponentsInChildren<Collider>(true)) c.enabled = false;
        foreach (Rigidbody body in part.GetComponentsInChildren<Rigidbody>(true)) { body.isKinematic = true; body.detectCollisions = false; }
        return part;
    }

    // Its meshes' own boxes (Mesh.bounds: there whether or not the mesh is readable), in the crate's frame.
    private static Bounds LocalBounds(Transform root, GameObject part)
    {
        bool any = false;
        Bounds b = new Bounds(Vector3.zero, Vector3.zero);
        foreach (MeshFilter f in part.GetComponentsInChildren<MeshFilter>(true))
        {
            if (f.sharedMesh == null) continue;
            Bounds m = f.sharedMesh.bounds;
            Matrix4x4 toRoot = root.worldToLocalMatrix * f.transform.localToWorldMatrix;
            for (int i = 0; i < 8; i++)
            {
                Vector3 corner = toRoot.MultiplyPoint3x4(new Vector3((i & 1) == 0 ? m.min.x : m.max.x, (i & 2) == 0 ? m.min.y : m.max.y, (i & 4) == 0 ? m.min.z : m.max.z));
                if (!any) { b = new Bounds(corner, Vector3.zero); any = true; }
                else b.Encapsulate(corner);
            }
        }
        return any ? b : new Bounds(new Vector3(0f, .05f, 0f), new Vector3(.08f, .1f, .08f));
    }

    /// <summary>The crate in Ace's hands (either hand), or null.</summary>
    public static StockCrate InHand(PlayerCarry carry)
    {
        if (carry == null) return null;
        for (int i = 0; i < carry.Count; i++)
            if (carry.GetItem(i) is StockCrate crate) return crate;
        return null;
    }
}
