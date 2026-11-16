using System;
using System.Collections.Generic;
using UnityEngine;

// ---------------------------------------------------------------------------
// A DOOR WITH LEAVES IN GRACE'S NEW HOUSE (16 Nov 2026; claude/grace-house-kitpass-design-2026-11-16.md §1 call 6, §2)
//
// His rule of 15 Nov: "everyones interior design of the houses should be open, so that ace can sneak around in the houses".
// So her new house's doorways are frames with no leaves, but for three: her front door (the house's side of her street door:
// GraceHouse opens it as Ace or she comes to it from inside, and the night's blink takes them through) and her bedroom's two
// doorways (a pair of leaves each, from the landing and from the photo room: she shuts them at bedtime, Ace opens them quietly
// or with a creak heard 5 m off, as he did her old ones: GraceAtHome).
//
// Each leaf turns about the door's up axis from its pose as modelled (shut) to its open turn, at the pace whoever moves it asks
// for. A leaf is solid only while it stands still, shut or open: a moving leaf would shove a capsule (her street door's rule,
// GraceHouse.DoorForAce). It makes no sound and no night noise itself: whoever opens it says how. Built by Fixit Fidget > Night >
// Grace's new house (GraceHomeBuild). (HomeDoor is a regular's street door: another thing.)
// ---------------------------------------------------------------------------
[DisallowMultipleComponent]
public sealed class GraceHomeDoor : MonoBehaviour
{
    public const string Front = "her front door", BedroomFromLanding = "her bedroom door (landing)",
        BedroomFromPhotoRoom = "her bedroom door (photo room)";

    [Tooltip("The door's name as GraceHouse knows it: \"her front door\", \"her bedroom door (landing)\", \"her bedroom door (photo room)\".")]
    public string doorName = "";
    [Tooltip("Each leaf (its origin on its hinge's axis).")]
    public Transform[] leaves = Array.Empty<Transform>();
    [Tooltip("Each leaf's turn when open (degrees about the door's up, from its pose as modelled, which is shut): the sign takes it into the room it opens into.")]
    public float[] openTurn = Array.Empty<float>();
    [Tooltip("The doorway's middle at floor level, in plan metres (x, y, z: z up from the ground floor): where whoever walks through it aims.")]
    public Vector3 planMiddle;
    [Tooltip("The doorway's width (metres).")]
    public float width = 1.2f;
    [Tooltip("Open (1) or shut (0) as the scene begins.")]
    [Range(0f, 1f)] public float startOpen;

    float amount, target, rate;
    Quaternion[] rest;
    Collider[] solids;

    /// <summary>How far open: 0 shut, 1 open.</summary>
    public float OpenAmount => amount;
    public bool IsOpen => amount >= .98f;
    public bool IsShut => amount <= .02f;
    public bool Moving => Mathf.Abs(amount - target) > 1e-4f;
    /// <summary>Where it's going: 1 opening or open, 0 shutting or shut.</summary>
    public float Target => target;

    void Awake()
    {
        Remember();
        amount = target = Mathf.Clamp01(startOpen);
        Pose();
    }

    /// <summary>Swings it open over <paramref name="seconds"/>, from wherever it is.</summary>
    public void Open(float seconds) => Go(1f, seconds);

    /// <summary>Swings it shut over <paramref name="seconds"/>, from wherever it is.</summary>
    public void Shut(float seconds) => Go(0f, seconds);

    /// <summary>Puts it at once (a jump in the clock; the blink through her front door).</summary>
    public void SetNow(float open)
    {
        Remember();
        amount = target = Mathf.Clamp01(open);
        Pose();
    }

    void Go(float to, float seconds)
    {
        target = Mathf.Clamp01(to);
        rate = 1f / Mathf.Max(.01f, seconds);
    }

    void Update()
    {
        if (!Moving) return;
        amount = Mathf.MoveTowards(amount, target, rate * Time.deltaTime);
        Pose();
    }

    void Remember()
    {
        if (rest != null && rest.Length == leaves.Length) return;
        rest = new Quaternion[leaves.Length];
        for (int i = 0; i < leaves.Length; i++) rest[i] = leaves[i] != null ? leaves[i].localRotation : Quaternion.identity;
        var list = new List<Collider>();
        foreach (Transform leaf in leaves)
            if (leaf != null)
                foreach (Collider c in leaf.GetComponentsInChildren<Collider>(true))
                    if (!c.isTrigger) list.Add(c);
        solids = list.ToArray();
    }

    void Pose()
    {
        Remember();
        float eased = Mathf.SmoothStep(0f, 1f, amount);
        for (int i = 0; i < leaves.Length; i++)
        {
            if (leaves[i] == null) continue;
            float turn = i < openTurn.Length ? openTurn[i] : 90f;
            // About the world's up, in the leaf's parent's space (a door stands upright, whatever its model's own axes).
            Vector3 up = leaves[i].parent != null ? leaves[i].parent.InverseTransformDirection(Vector3.up) : Vector3.up;
            leaves[i].localRotation = Quaternion.AngleAxis(turn * eased, up) * rest[i];
        }
        bool still = !Moving;
        foreach (Collider c in solids) if (c != null && c.enabled != still) c.enabled = still;
    }
}
