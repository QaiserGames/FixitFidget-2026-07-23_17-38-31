using System.Collections.Generic;
using UnityEngine;

// ---------------------------------------------------------------------------
// A TABLE'S USED CUPS IN ACE'S HAND (Round 4, 7 Nov 2026; his n8 pick: "Carry the cups to the tray, then wipe"; DirtyCup's
// header has his words and the three steps)
//
// E at a table gathers its cups into one free hand: a small stack, the same cups (DirtyCup) nested one in the next. PlayerCarry
// carries only a JobBase, so the stack is one, as the crate of cups and beans is (StockCrate): nobody's, no pay, never handed to
// anyone, never set down on the counter's intake tray or the bench (DropInteractable.Takes refuses it), and taken only by the
// drinks machine's return tray (CupReturn). Its cups keep their seats out of play until then (a seat is dirty with its cup,
// wherever the cup is: the seats free up at the tray). The HUD's in-hand line reads its name, "Used cups". In a close-up or a
// conversation PlayerCarry hides it with everything else in hand. At closing it just goes, cups and all (PutAway).
// ---------------------------------------------------------------------------
[DisallowMultipleComponent]
public sealed class TableCups : JobBase
{
    /// <summary>What the HUD's "in hand" line calls it (PlayerCarry.Summary reads the object's name).</summary>
    public const string Name = "Used cups";
    /// <summary>Each cup sits this far up in the one under it (a paper cup's rim shows over the next one's).</summary>
    public const float Nest = .026f;

    /// <summary>The table the cups came from.</summary>
    public MessTable Table { get; private set; }

    readonly List<DirtyCup> held = new List<DirtyCup>();
    readonly List<Vector3> stoodAt = new List<Vector3>();
    readonly List<Quaternion> stoodTurned = new List<Quaternion>();

    /// <summary>The cups in the stack.</summary>
    public IReadOnlyList<DirtyCup> Cups => held;

    /// <summary>How many cups are in it now.</summary>
    public int CupCount
    {
        get
        {
            int n = 0;
            foreach (DirtyCup cup in held) if (cup != null) n++;
            return n;
        }
    }

    public override JobFamily Family => JobFamily.Cafe;
    public override bool IsComplete => true;
    /// <summary>Never handed to anyone.</summary>
    public override bool CanHandBack => false;

    private void Awake()
    {
        payout = 0;
        restHeight = .01f;
    }

    /// <summary>
    /// <paramref name="cups"/> (on <paramref name="table"/>) stacked into one object where the first stood, ready for a hand. The
    /// cups keep their seats. Null with nothing to stack.
    /// </summary>
    public static TableCups Make(MessTable table, List<DirtyCup> cups)
    {
        if (table == null || cups == null || cups.Count == 0 || cups[0] == null) return null;
        var root = new GameObject(Name);
        Transform first = cups[0].transform;
        root.transform.SetPositionAndRotation(first.position, Quaternion.Euler(0f, first.eulerAngles.y, 0f));
        TableCups stack = root.AddComponent<TableCups>();
        stack.Table = table;
        int i = 0;
        foreach (DirtyCup cup in cups)
        {
            if (cup == null) continue;
            stack.held.Add(cup);
            stack.stoodAt.Add(cup.transform.position);
            stack.stoodTurned.Add(cup.transform.rotation);
            cup.Gathered = true;
            cup.transform.SetParent(root.transform, true);
            // Nested: each a rim's height over the last, turned a little, the way a hand stacks them.
            cup.transform.localPosition = Vector3.up * (Nest * i);
            cup.transform.localRotation = Quaternion.Euler(0f, i * 47f, 0f);
            i++;
        }
        return stack;
    }

    /// <summary>The hands wouldn't take it: every cup back where it stood, on the table, and the stack gone.</summary>
    public void Unstack()
    {
        for (int i = 0; i < held.Count; i++)
        {
            DirtyCup cup = held[i];
            if (cup == null) continue;
            cup.transform.SetParent(null, true);
            cup.transform.SetPositionAndRotation(stoodAt[i], stoodTurned[i]);
            cup.Gathered = false;
        }
        held.Clear();
        Destroy(gameObject);
    }

    /// <summary>Put away at closing (or with its table): the cups go with it, their seats free, the table's chore let off.</summary>
    public void PutAway()
    {
        if (Table != null) Table.StackGone();
        Destroy(gameObject);
    }

    /// <summary>The first stack of used cups in Ace's hands (either hand), or null.</summary>
    public static TableCups InHand(PlayerCarry carry)
    {
        if (carry == null) return null;
        for (int i = 0; i < carry.Count; i++)
            if (carry.GetItem(i) is TableCups stack) return stack;
        return null;
    }

    /// <summary>How many stacks of used cups Ace holds (one a hand: two tables' cups at most).</summary>
    public static int InHands(PlayerCarry carry)
    {
        if (carry == null) return 0;
        int n = 0;
        for (int i = 0; i < carry.Count; i++)
            if (carry.GetItem(i) is TableCups) n++;
        return n;
    }
}
