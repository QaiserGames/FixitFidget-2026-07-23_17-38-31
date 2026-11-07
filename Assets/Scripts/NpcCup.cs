using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// The cup a café guest carries (the NPC life pass, 12-13 Oct 2026). Until now a served drink flew to the customer as a
/// ghost (Juice.HandOver) and vanished in their hands: nobody ever held a cup. Now:
///  * a customer served a drink gets this cup once the hand-over has landed (0.4 s); a patron gets one on their table a
///    few seconds after they sit (the coffee the café quietly charged them for at the door);
///  * seated, the cup stands on the seat's cup spot (beside the laptop when one is open there); standing, it stays in
///    the hand;
///  * leaving, the cup comes back into the hand, and on the way out the guest stops at the three-bin station by the door
///    and drops it in (<see cref="DropInto"/>): a short arc into the bins' top, a small sparkle, a sound. The arm's throw
///    comes with batch 2's clip; until then the pause and the cup going in are the beat. Without a bin station in the
///    scene the cup goes home with them.
/// The cup is the café's own paper cup (DrinkLiquidVisual's shell and surface, as the man at the bins' used cups), made
/// in code, never saved. Presentation only: no patience, money or order changes.
///
/// THE SIP (Round 5, 7 Nov 2026; the 1 Nov plan, Theme 12, "Guests sit and drink 20–40 s before leaving", and his N094: "there
/// just needs to be more life"). A cup on the table in front of someone seated there is drunk: every 7-13 s (the first 2-4.5 s
/// after it's set down) they reach for it, lift it to their mouth, hold it there tipped a little, and set it back where it was:
/// about 2.6 s. There is no drinking clip, so the hand is moved: on a city body through PolygonNpcVisual.ReachHand, on the CC0
/// body here on the rig's own arm (the same two-bone reach). The hand goes up in front of the chest first and only then out to
/// the cup, so it never comes up through the table's edge from the lap. Not while a beat plays (a gesture, the phone): the next
/// quiet moment. Customers waiting with a drink sip too, and guests staying for theirs (CustomerBrain.StayForTheDrink).
/// </summary>
[DisallowMultipleComponent]
[DefaultExecutionOrder(160)] // after PolygonNpcVisual (150) has posed the hand this frame
public sealed class NpcCup : MonoBehaviour
{
    public enum Where { Hidden, InHand, OnTable, Dropping, Gone }

    private static Mesh shellMesh, discMesh;
    private static Material paperMaterial;
    private static readonly Dictionary<Color, Material> liquids = new Dictionary<Color, Material>();
    private static int made, binned;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        shellMesh = discMesh = null;
        paperMaterial = null;
        liquids.Clear();
        made = binned = 0;
    }

    /// <summary>For the checks: cups made this session, and cups dropped in the bins.</summary>
    public static int Made => made;
    public static int Binned => binned;

    private GameObject cup;
    private Transform rigRoot;
    private PolygonNpcVisual visual;
    private NpcBeats beats;
    private Where where = Where.Hidden;
    private float showAt;
    private TableSeat table;
    private Vector3 tableAt;
    private float tableYaw;
    private bool left;   // the hand it is carried in this frame

    public Where State => where;
    public bool InHand => where == Where.InHand;
    public bool OnTable => where == Where.OnTable;
    /// <summary>Still theirs to carry or bin (not dropped, not gone).</summary>
    public bool Held => where == Where.InHand || where == Where.OnTable || where == Where.Hidden;
    /// <summary>The cup object (for checks), or null once it is gone.</summary>
    public GameObject Cup => cup;

    /// <summary>
    /// Gives <paramref name="owner"/> a cup of <paramref name="drink"/> (null: the house coffee), in the hand after
    /// <paramref name="delay"/> seconds (the hand-over's flight). One cup a person: a second call refreshes the drink.
    /// </summary>
    public static NpcCup Give(GameObject owner, DrinkDefinition drink, float delay = 0f)
    {
        if (owner == null) return null;
        NpcCup held = owner.GetComponent<NpcCup>();
        if (held == null) held = owner.AddComponent<NpcCup>();
        held.Build(drink);
        if (held.where == Where.Gone || held.where == Where.Dropping) held.where = Where.Hidden;
        if (held.where == Where.Hidden) held.showAt = Time.time + Mathf.Max(0f, delay);
        return held;
    }

    public static NpcCup Of(GameObject owner) => owner != null ? owner.GetComponent<NpcCup>() : null;

    private void Awake()
    {
        Animator animator = GetComponentInChildren<Animator>();
        rigRoot = animator != null ? animator.transform : transform;
        visual = GetComponent<PolygonNpcVisual>();
        beats = GetComponent<NpcBeats>();
        seating = GetComponent<NpcSeating>();
    }

    // ---------- the sip (Round 5; see the class notes) ----------

    /// <summary>How long one sip takes, seconds: the reach (to 0.45), the lift (to 1.0), at the mouth (to 1.8), back down (to
    /// 2.3, the cup set back), the hand home (to 2.6).</summary>
    public const float SipSeconds = 2.6f;
    private const float TakeAt = .45f, AtMouthFrom = 1f, AtMouthTo = 1.8f, BackAt = 2.3f;

    private NpcSeating seating;
    private bool sipping, sipLeft;
    private float sipStart = -1f, nextSipAt = -1f, sipWeight;
    private Vector3 sipCupAt, wristToCup, sipWristGoal;
    private float sipCupYaw;
    private TableSeat sipTable;
    private int sipSide = -1;   // the hand the sip uses (0 left, 1 right), or -1: HandPoint's own choice
    private int sipsTaken;

    /// <summary>A sip in progress (the checks).</summary>
    public bool Sipping => sipping;
    /// <summary>Sips taken from this cup (the checks).</summary>
    public int Sips => sipsTaken;
    /// <summary>Every sip taken this session, by anyone (the checks).</summary>
    public static int SipsTaken { get; private set; }
    /// <summary>Where the mouth is for the sip in progress (world), as this cup aims at it (the checks photograph and measure it).</summary>
    public Vector3 MouthPoint { get; private set; }
    /// <summary>In the hold of a sip: the cup's rim from the mouth, metres (the checks), or -1.</summary>
    public float RimFromMouth { get; private set; } = -1f;
    /// <summary>The hand holding it during the sip (the rig's or the city body's), for the checks; null otherwise.</summary>
    public Transform SipHand => sipping ? SipHandBone() : null;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetSips() => SipsTaken = 0;

    private void Update()
    {
        if (cup == null) { if (sipping) EndSip(false); return; }
        if (!sipping)
        {
            if (where != Where.OnTable || table == null || !SeatedHere(table)) { nextSipAt = -1f; return; }
            if (nextSipAt < 0f) { nextSipAt = Time.time + Mathf.Lerp(2f, 4.5f, SipDice(1)); return; }
            if (Time.time < nextSipAt || !HandsFree()) return;
            BeginSip();
        }
        RunSip();
    }

    private bool SeatedHere(TableSeat at) => seating != null && seating.Current == NpcSeating.Phase.Seated && seating.Seat == at;

    // Not while a beat plays (a seated gesture, a laugh) or the phone is out: the next quiet moment.
    private bool HandsFree() => beats == null || (!beats.Playing && beats.Phone == null);

    private void BeginSip()
    {
        sipping = true;
        sipStart = Time.time;
        sipTable = table;
        sipCupAt = tableAt;
        sipCupYaw = tableYaw;
        // The hand nearer the cup.
        sipLeft = Vector3.Dot(tableAt - transform.position, transform.right) < 0f;
        sipSide = sipLeft ? 0 : 1;
        RimFromMouth = -1f;
    }

    private void RunSip()
    {
        float t = Time.time - sipStart;
        // Whoever got up (or the seat changed) mid-sip: the cup stays where it is (in the hand goes with them), the sip ends.
        if (!SeatedHere(sipTable)) { EndSip(false); return; }
        float unit = Mathf.Max(1e-4f, transform.lossyScale.y);
        Transform head = SipHead();
        Vector3 forward = Flat(transform.forward);
        Vector3 headAt = head != null ? head.position : transform.position + Vector3.up * 1.5f * unit;
        MouthPoint = headAt + forward * (.1f * unit) + Vector3.up * (.03f * unit);
        Vector3 cupAtMouth = MouthPoint - Vector3.up * (.085f * unit) + forward * (.015f * unit);
        // In front of the chest, over the table's height: the hand comes up here from the lap before it goes out to the cup.
        Vector3 chest = headAt - Vector3.up * (.38f * unit) + forward * (.24f * unit);

        Vector3 cupGoal;
        if (t < .25f) cupGoal = chest;
        else if (t < TakeAt) cupGoal = Vector3.Lerp(chest, sipCupAt, Smooth((t - .25f) / (TakeAt - .25f)));
        else if (t < AtMouthFrom) cupGoal = Vector3.Lerp(sipCupAt, cupAtMouth, Smooth((t - TakeAt) / (AtMouthFrom - TakeAt)));
        else if (t < AtMouthTo) cupGoal = cupAtMouth;
        else if (t < BackAt) cupGoal = Vector3.Lerp(cupAtMouth, sipCupAt, Smooth((t - AtMouthTo) / (BackAt - AtMouthTo)));
        else cupGoal = Vector3.Lerp(sipCupAt, chest, Smooth((t - BackAt) / (SipSeconds - BackAt)));

        // The cup into the hand at the reach's end; back on the table where it stood when it's lowered.
        if (t >= TakeAt && t < BackAt && where == Where.OnTable) where = Where.InHand;
        if (t >= BackAt && where == Where.InHand)
        {
            where = Where.OnTable;
            tableAt = sipCupAt;
            tableYaw = sipCupYaw;
            cup.transform.SetPositionAndRotation(tableAt, Quaternion.Euler(0f, tableYaw, 0f));
        }

        sipWeight = t < .25f ? Smooth(t / .25f) : t < BackAt ? 1f : 1f - Smooth((t - BackAt) / (SipSeconds - BackAt));
        sipWristGoal = cupGoal - wristToCup;
        // A city body reaches through its own follower (posed in its LateUpdate, before this one's); the CC0 body is reached
        // in LateUpdate below.
        if (visual != null && visual.VisualInstance != null) visual.ReachHand(sipLeft, sipWristGoal, sipWeight);

        if (t >= AtMouthFrom && t < AtMouthTo && where == Where.InHand) RimFromMouth = Vector3.Distance(cup.transform.position + Vector3.up * (.1f * unit), MouthPoint);
        if (t >= SipSeconds) EndSip(true);
    }

    private void EndSip(bool done)
    {
        sipping = false;
        sipSide = -1;
        sipWeight = 0f;
        if (done)
        {
            sipsTaken++;
            SipsTaken++;
            nextSipAt = Time.time + Mathf.Lerp(7f, 13f, SipDice(sipsTaken + 1));
        }
    }

    private Transform SipHead()
    {
        if (visual != null && visual.VisualInstance != null && visual.CityHead != null) return visual.CityHead;
        if (rigHead == null) rigHead = RigBone("Head");
        return rigHead;
    }

    private Transform rigHead;
    private readonly Transform[] rigUpper = new Transform[2], rigLower = new Transform[2];

    private Transform SipHandBone()
    {
        int side = sipSide >= 0 ? sipSide : (left ? 0 : 1);
        Transform city = visual != null && visual.VisualInstance != null ? visual.CityHand(side == 0) : null;
        if (city != null) return city;
        if (!bonesSearched[side]) HandPoint(out _);
        return wrists[side];
    }

    // The CC0 body (no city look): the rig's own arm reaches, after the Animator and the head's look, before the cup is placed.
    private void ReachTheRig()
    {
        if (!sipping || sipWeight <= 0f || (visual != null && visual.VisualInstance != null)) return;
        int side = sipLeft ? 0 : 1;
        string s = sipLeft ? "L" : "R";
        if (rigUpper[side] == null) rigUpper[side] = RigBone("UpperArm." + s);
        if (rigLower[side] == null) rigLower[side] = RigBone("LowerArm." + s);
        if (!bonesSearched[side]) HandPoint(out _);
        Transform upper = rigUpper[side], lower = rigLower[side], wrist = wrists[side];
        if (upper == null || lower == null || wrist == null) return;
        Quaternion turn = wrist.rotation;
        PolygonNpcVisual.SolveTwoBone(upper, lower, wrist, Vector3.Lerp(wrist.position, sipWristGoal, sipWeight), -transform.forward);
        wrist.rotation = turn;
    }

    private float SipDice(int salt)
    {
        unchecked
        {
            uint h = (uint)System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(this) * 2654435761u;
            h ^= (uint)salt * 2246822519u + 0x9E3779B9u;
            h ^= h >> 15; h *= 2246822519u; h ^= h >> 13; h *= 3266489917u; h ^= h >> 16;
            return (h & 0xFFFFFF) / (float)0x1000000;
        }
    }

    private static float Smooth(float x)
    {
        x = Mathf.Clamp01(x);
        return x * x * (3f - 2f * x);
    }

    private static Vector3 Flat(Vector3 v)
    {
        v.y = 0f;
        return v.sqrMagnitude > 1e-6f ? v.normalized : Vector3.forward;
    }

    private void Build(DrinkDefinition drink)
    {
        if (shellMesh == null) shellMesh = DrinkLiquidVisual.BuildShell();
        if (discMesh == null) discMesh = DrinkLiquidVisual.BuildDisc();
        if (paperMaterial == null) paperMaterial = DrinkLiquidVisual.MakeMaterial("Guests' cups: paper", DrinkLiquidVisual.PaperColour, .08f);
        Color colour = DrinkLiquidVisual.LiquidColor(drink);
        if (!liquids.TryGetValue(colour, out Material liquid) || liquid == null)
        {
            liquid = DrinkLiquidVisual.MakeMaterial("Guests' cups: " + (drink != null ? drink.drinkName : "coffee"), colour, .68f);
            liquids[colour] = liquid;
        }
        if (cup == null)
        {
            cup = new GameObject("Cup (" + name + ")");
            Part(cup.transform, "Paper cup", shellMesh, paperMaterial, Vector3.zero, Vector3.one);
            made++;
        }
        Transform surface = cup.transform.Find("Drink");
        if (surface == null) surface = Part(cup.transform, "Drink", discMesh, liquid, new Vector3(0f, .082f, 0f), new Vector3(.034f, 1f, .034f)).transform;
        surface.GetComponent<MeshRenderer>().sharedMaterial = liquid;
        cup.SetActive(false);
    }

    private static GameObject Part(Transform parent, string label, Mesh mesh, Material material, Vector3 at, Vector3 scale)
    {
        var part = new GameObject(label, typeof(MeshFilter), typeof(MeshRenderer));
        part.transform.SetParent(parent, false);
        part.transform.localPosition = at;
        part.transform.localScale = scale;
        part.GetComponent<MeshFilter>().sharedMesh = mesh;
        MeshRenderer r = part.GetComponent<MeshRenderer>();
        r.sharedMaterial = material;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        return part;
    }

    /// <summary>Set the cup down on this seat's table (its cup spot; beside the laptop when one is open there).</summary>
    public void PutOnTable(TableSeat seat)
    {
        if (cup == null || seat == null || where == Where.Gone || where == Where.Dropping) return;
        table = seat;
        Vector3 at = seat.CupSpot.position;
        Transform laptop = NpcLifeProps.LaptopFor(seat, 1.2f);
        Component user = laptop != null ? NpcLifeProps.UserOf(laptop) : null;
        if (laptop != null && user != null && user.gameObject == gameObject)
        {
            // Their laptop lies where the cup would go: the cup stands to its right, as people put it.
            Vector3 facing = seat.FacingPoint - seat.SeatPose.position;
            facing.y = 0f;
            Vector3 right = facing.sqrMagnitude > 1e-4f ? Vector3.Cross(Vector3.up, facing.normalized) : Vector3.right;
            at += right * .17f;
        }
        tableAt = at;
        tableYaw = Random.Range(0f, 360f);
        where = Where.OnTable;
        cup.transform.SetPositionAndRotation(tableAt, Quaternion.Euler(0f, tableYaw, 0f));
        cup.SetActive(true);
    }

    /// <summary>Back into the hand (getting up to go).</summary>
    public void TakeInHand()
    {
        if (cup == null || where == Where.Gone || where == Where.Dropping) return;
        table = null;
        where = Where.InHand;
        showAt = Time.time;
    }

    /// <summary>
    /// Into the bins' top at <paramref name="mouth"/>: a short arc from wherever the cup is, then gone, with a small
    /// sparkle and a sound. The arm's throw is batch 2's clip.
    /// </summary>
    public void DropInto(Vector3 mouth, float seconds = .3f)
    {
        if (cup == null || where == Where.Gone || where == Where.Dropping) return;
        where = Where.Dropping;
        table = null;
        if (!cup.activeSelf) cup.transform.position = HandPoint(out _);
        cup.SetActive(true);
        StartCoroutine(Fly(mouth, Mathf.Max(.1f, seconds)));
    }

    private IEnumerator Fly(Vector3 mouth, float seconds)
    {
        Vector3 from = cup.transform.position;
        Quaternion turn = cup.transform.rotation;
        for (float t = 0f; t < 1f; t += Time.deltaTime / seconds)
        {
            if (cup == null) yield break;
            float e = 1f - (1f - t) * (1f - t);
            cup.transform.position = Vector3.Lerp(from, mouth, e) + Vector3.up * (.18f * 4f * t * (1f - t));
            cup.transform.rotation = turn * Quaternion.Euler(0f, 0f, 70f * e);
            cup.transform.localScale = Vector3.one * (t < .7f ? 1f : Mathf.Lerp(1f, .4f, (t - .7f) / .3f));
            yield return null;
        }
        if (cup != null) Destroy(cup);
        cup = null;
        where = Where.Gone;
        binned++;
        Juice.Sparkle(mouth + Vector3.up * .05f, false);
        if (!Sfx.Play("cup.bin", mouth)) Sfx.Play("cup.set", mouth, .6f);
    }

    // ---------- left on the table (24 Oct 2026; Designer P's spec §2.3, clearing tables) ----------

    /// <summary>
    /// Getting up to go, a guest whose cup stands on their table may leave it there (<see cref="LeavesItBehind"/>): the cup
    /// becomes a used cup on that table (DirtyCup.Place, a guest's: the seat out of play until Ace clears the table) and this
    /// one goes. True when it was left; false when it isn't on a table (it comes along to the bins as before).
    /// </summary>
    public bool LeaveOnTable()
    {
        if (cup == null || where != Where.OnTable || table == null) return false;
        DirtyCup left = DirtyCup.Place(table, true);
        if (left == null) return false;
        Vanish();
        return true;
    }

    /// <summary>
    /// Whether <paramref name="who"/> leaves their cup on the table this visit: their movement profile's chance (the Hurried
    /// and the Distracted most; about a third of guests), rolled on dice of their own so the game's random sequence is left
    /// alone (PlacementJitter's way). Day 1's settled guests always do: the first table to clear comes early in the morning,
    /// so Day 1's lesson ("Clear the table") never waits on the dice.
    /// </summary>
    public static bool LeavesItBehind(GameObject who, bool settledGuest)
    {
        if (who == null) return false;
        int day = DayClock.Instance != null ? DayClock.Instance.Day : 0;
        if (settledGuest && day == 1) return true;
        NpcSocial social = who.GetComponent<NpcSocial>();
        float chance = social != null && social.Profile != null ? social.Profile.leavesCup : .3f;
        return Dice(who, day) < chance;
    }

    // 0..1 from the person and the day: the same answer however often it is asked during the visit.
    static float Dice(GameObject who, int day)
    {
        unchecked
        {
            uint h = (uint)System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(who) * 2654435761u;
            h ^= (uint)day * 2246822519u + 0x9E3779B9u;
            h ^= h >> 15; h *= 2246822519u; h ^= h >> 13; h *= 3266489917u; h ^= h >> 16;
            return (h & 0xFFFFFF) / (float)0x1000000;
        }
    }

    /// <summary>The cup goes without ceremony (a guest removed, a day reset).</summary>
    public void Vanish()
    {
        if (cup != null) Destroy(cup);
        cup = null;
        where = Where.Gone;
    }

    private void LateUpdate()
    {
        if (cup == null) return;
        ReachTheRig();   // Round 5: a sip on the CC0 body moves the rig's own arm first
        if (sipping)
        {
            // Where the cup sits in the sipping hand, from its wrist: next frame's reach aims the wrist so the cup lands right.
            Vector3 grip = HandPoint(out bool gripFound);
            Transform holding = SipHandBone();
            if (gripFound && holding != null) wristToCup = grip - holding.position;
        }
        switch (where)
        {
            case Where.Hidden:
                if (Time.time < showAt) return;
                where = Where.InHand;
                goto case Where.InHand;
            case Where.InHand:
                Vector3 at = HandPoint(out bool found);
                if (!found) { if (cup.activeSelf) cup.SetActive(false); return; }
                Quaternion upright = Quaternion.Euler(0f, transform.eulerAngles.y, 0f);
                // Round 5: at the mouth during a sip the cup tips towards the face.
                float tip = sipping ? SipTip(Time.time - sipStart) : 0f;
                cup.transform.SetPositionAndRotation(at, tip > 0f ? Quaternion.AngleAxis(-28f * tip, transform.right) * upright : upright);
                if (!cup.activeSelf) cup.SetActive(true);
                break;
            case Where.OnTable:
                if (table == null) { TakeInHand(); return; }
                cup.transform.SetPositionAndRotation(tableAt, Quaternion.Euler(0f, tableYaw, 0f));
                break;
        }
    }

    // The rig's hand bones, looked up once per side (the rig never changes).
    private readonly Transform[] wrists = new Transform[2], middles = new Transform[2], indexes = new Transform[2], pinkies = new Transform[2];
    private readonly bool[] bonesSearched = new bool[2];

    // Where the cup's base goes in the hand: a little past the palm, between the fingers, upright. The hand that holds
    // it is the one without the phone (a phone beat showing), the right otherwise.
    private Vector3 HandPoint(out bool found)
    {
        found = false;
        NpcBeatLibrary.Hand phone = beats != null && beats.Phone != null ? beats.PhoneHand : NpcBeatLibrary.Hand.None;
        left = sipSide >= 0 ? sipSide == 0 : phone == NpcBeatLibrary.Hand.Right;   // Round 5: a sip uses the hand nearer the cup
        int side = left ? 0 : 1;
        string s = left ? "L" : "R";
        if (!bonesSearched[side])
        {
            bonesSearched[side] = true;
            wrists[side] = RigBone("Wrist." + s);
            middles[side] = RigBone("Middle2." + s);
            indexes[side] = RigBone("Index2." + s);
            pinkies[side] = RigBone("Pinky2." + s);
        }
        Transform wrist = wrists[side], middle = middles[side], index = indexes[side], pinky = pinkies[side];
        if (wrist == null) return transform.position + Vector3.up * .9f;
        Transform hand = visual != null && visual.VisualInstance != null ? visual.CityHand(left) : null;
        if (hand == null) hand = wrist;
        Vector3 along = middle != null ? (middle.position - wrist.position).normalized : hand.forward;
        Vector3 palm;
        if (index != null && pinky != null)
        {
            Vector3 across = (index.position - pinky.position).normalized;
            palm = (s == "R" ? Vector3.Cross(along, across) : Vector3.Cross(across, along)).normalized;
        }
        else palm = -transform.forward;
        float reach = middle != null ? Vector3.Distance(wrist.position, middle.position) * .55f : .07f;
        found = true;
        // The cup's base sits below the fingers so the fingers wrap its middle.
        return hand.position + along * reach + palm * (.038f * transform.lossyScale.y) - Vector3.up * (.05f * transform.lossyScale.y);
    }

    // How far the cup is tipped towards the face (0-1) at this moment of a sip: in as it reaches the mouth, out as it leaves.
    private static float SipTip(float t) =>
        t < AtMouthFrom - .2f || t > AtMouthTo + .2f ? 0f
        : t < AtMouthFrom ? Smooth((t - (AtMouthFrom - .2f)) / .2f)
        : t <= AtMouthTo ? 1f : 1f - Smooth((t - AtMouthTo) / .2f);

    private Transform RigBone(string boneName)
    {
        Transform skip = visual != null && visual.VisualInstance != null ? visual.VisualInstance.transform : null;
        return Find(rigRoot != null ? rigRoot : transform, boneName, skip);
    }

    private static Transform Find(Transform node, string boneName, Transform skip)
    {
        if (node == skip || node.name.StartsWith("City look", System.StringComparison.Ordinal)) return null;
        if (node.name == boneName) return node;
        for (int i = 0; i < node.childCount; i++)
        {
            Transform hit = Find(node.GetChild(i), boneName, skip);
            if (hit != null) return hit;
        }
        return null;
    }

    private void OnDisable()
    {
        if (cup != null && where != Where.Dropping) cup.SetActive(false);
    }

    private void OnDestroy()
    {
        if (cup != null) Destroy(cup);
    }
}
