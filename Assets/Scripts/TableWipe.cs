using UnityEngine;

// ---------------------------------------------------------------------------
// THE WIPE (Round 4, 7 Nov 2026; his n8 pick: "Carry the cups to the tray, then wipe"; DirtyCup's header has his words and the
// three steps)
//
// Step 3 of a table's chore, once its cups are at the return tray: back at the table, a short hold of E (the hold every "Hold
// to ..." prompt takes: PlayerInteractor.HoldSeconds, its ring filling over the table). While it fills, a wipe arc runs across
// the tabletop under Ace's hand (Juice.WipeMote: a pale streak, mote by mote), the spills where the cups stood fade with it, and
// a cloth hisses (JuiceSounds.Wipe, a loop: Audio's cloth on glass, duller here). Held long enough, the cloth sweeps back once by
// itself, the wood gleams once (Juice.Sheen), the spills are gone and the table's badge comes down: the chore is done
// (MessTable.Wiped). Let go early and nothing is lost: the spills come back, and the next hold starts again.
//
// It takes a free hand, as gathering the cups does (N029: "I shouldn't be allowed to clean the table if I have two cups in my
// hand"): with both full the words say why instead. Made while playing at the table's middle when its cups reach the tray
// (MessTable.AtTheTray), a trigger E's reach and the crosshair can meet; it goes with the wipe. Nothing in the scene changes.
// ---------------------------------------------------------------------------
[DisallowMultipleComponent]
public sealed class TableWipe : Interactable
{
    /// <summary>E at a table waiting for its wipe. PLACEHOLDER COPY (his sister's).</summary>
    public const string HoldWords = "Hold to wipe the table";
    /// <summary>The cloth's second pass, by itself once the hold has taken (seconds).</summary>
    public const float ReturnSweepSeconds = .45f;
    /// <summary>Motes along one pass of the arc.</summary>
    const int MotesAPass = 16;
    /// <summary>The arc's sweep either side of its middle (degrees).</summary>
    const float Sweep = 78f;

    /// <summary>The table it wipes.</summary>
    public MessTable Table { get; private set; }
    /// <summary>The hold has taken and the cloth is making its second pass (the chore ends with it).</summary>
    public bool Finishing { get; private set; }
    /// <summary>How far the cloth has gone across, 0-1, as last drawn (the labs: it follows the hold).</summary>
    public float Wiped01 { get; private set; }

    Vector3 centre;
    float radius, finishFrom;
    int motesDrawn;
    SfxLoop loop;
    PlayerInteractor ace;

    /// <summary>A wipe waiting at <paramref name="table"/>'s middle, its arc <paramref name="radius"/> metres wide.</summary>
    public static TableWipe Make(MessTable table, Vector3 middle, float radius)
    {
        var go = new GameObject("Wipe the table (until it's wiped)");
        go.layer = 0;   // Default: every interactor query sees it (GossipChat's chat trigger, the same)
        go.transform.position = middle + Vector3.up * .03f;
        SphereCollider reach = go.AddComponent<SphereCollider>();
        reach.isTrigger = true;
        reach.radius = .26f;
        TableWipe wipe = go.AddComponent<TableWipe>();
        wipe.Table = table;
        wipe.centre = middle;
        wipe.radius = radius;
        return wipe;
    }

    static bool Running => Time.timeScale > 0f && (DayClock.Instance == null || !DayClock.Instance.DayOver)
                           && (NightWalk.Instance == null || !NightWalk.Instance.Active);

    public override bool IsAvailable => !Finishing && Table != null && Table.Now == MessTable.Stage.ToWipe && Running;
    public override bool NeedsHold => DirtyCup.HandFree;
    public override string Prompt => DirtyCup.HandFree ? HoldWords : DirtyCup.HandsFullWords;
    public override bool PromptIsReason => !DirtyCup.HandFree;
    public override Vector3 HoldPoint => centre + Vector3.up * .06f;

    // A hold, never a tap (Interactable's rule: a thing that NeedsHold does nothing on Interact).
    public override void Interact(PlayerInteractor player) { }

    public override bool FinishHold(PlayerInteractor player)
    {
        if (!IsAvailable || !DirtyCup.HandFree) return false;
        Finishing = true;
        finishFrom = Time.time;
        motesDrawn = 0;
        return true;
    }

    /// <summary>For a lab that wants the table done the player's way without holding (MessTable.ClearAllTheWay): wiped now.</summary>
    public void WipeNow()
    {
        if (Table == null || Table.Now != MessTable.Stage.ToWipe) return;
        Finish();
    }

    void Update()
    {
        if (Table == null) return;
        if (ace == null)
        {
            PlayerCarry carry = PlayerCarry.Current;
            ace = carry != null ? carry.GetComponent<PlayerInteractor>() : null;
        }
        Vector3 away = AwayFromAce();
        if (Finishing)
        {
            // The second pass, back across, a little nearer and tighter: by itself, then the gleam.
            float q = Mathf.Clamp01((Time.time - finishFrom) / ReturnSweepSeconds);
            DrawPass(away, 1f - q, .72f, -.12f, true);
            Table.FadeSpills(.7f + .3f * q);
            Wiped01 = 1f;
            if (q >= 1f) Finish();
            return;
        }
        bool holding = ace != null && ace.Holding == this && ace.HoldProgress > 0f;
        if (holding)
        {
            float p = ace.HoldProgress;
            if (loop == null)
            {
                loop = JuiceSounds.Loop(JuiceSounds.Wipe, transform, 1f);
                if (loop != null) loop.FadeSeconds = .06f;   // the rubs' own fade (Audio §7.1): it answers the hand at once
            }
            DrawPass(away, p, 1f, 0f, false);
            Table.FadeSpills(p * .7f);
            Wiped01 = p;
        }
        else if (Wiped01 > 0f)
        {
            // Let go early: the spills are back, the next hold starts again.
            StopLoop(.12f);
            Table.FadeSpills(0f);
            Wiped01 = 0f;
            motesDrawn = 0;
        }
    }

    // One pass of the cloth, drawn up to <upTo> (0-1) of its way across: motes along an arc over the tabletop, bulging away from
    // Ace, <scale> of the full width, <toward> metres nearer him. Backwards: the second pass, from the far end.
    void DrawPass(Vector3 away, float upTo, float scale, float toward, bool backwards)
    {
        Vector3 right = Vector3.Cross(Vector3.up, away);
        int want = Mathf.Clamp(Mathf.CeilToInt(Mathf.Clamp01(backwards ? 1f - upTo : upTo) * MotesAPass), 0, MotesAPass);
        for (; motesDrawn < want; motesDrawn++)
        {
            float u = (motesDrawn + .5f) / MotesAPass;
            if (backwards) u = 1f - u;
            float theta = Mathf.Lerp(-Sweep, Sweep, u) * Mathf.Deg2Rad;
            Vector3 at = centre + Vector3.up * .012f
                         + right * (Mathf.Sin(theta) * radius * scale)
                         + away * ((Mathf.Cos(theta) - .55f) * radius * scale * .55f + toward);
            Juice.WipeMote(at, .07f);
        }
    }

    Vector3 AwayFromAce()
    {
        Transform who = ace != null ? ace.transform : null;
        Vector3 d = who != null ? centre - who.position : Vector3.forward;
        d.y = 0f;
        return d.sqrMagnitude > 1e-4f ? d.normalized : Vector3.forward;
    }

    void Finish()
    {
        StopLoop(.15f);
        Vector3 right = Vector3.Cross(Vector3.up, AwayFromAce());
        // The wood gleams once, across where the cloth went.
        Juice.Sheen(centre - right * radius + Vector3.up * .015f, centre + right * radius + Vector3.up * .015f);
        Juice.Moment(Juice.MomentWiped);
        MessTable table = Table;
        Table = null;
        table.Wiped();   // destroys this object with the spills and the badge
    }

    void StopLoop(float fade)
    {
        if (loop == null) return;
        loop.Stop(fade);
        loop = null;
    }

    void OnDestroy() => StopLoop(.1f);
}
