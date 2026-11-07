using System.Collections.Generic;
using UnityEngine;

// ---------------------------------------------------------------------------
// THE BENCH OPENS ITSELF (7 Nov 2026; his playtest of 6 Nov, M07; his pick N4 a)
//
// His words, Day 2: "highlight on the floor where the player should have to go so that when the player is there, they just
// know automatically, hey, you're at the right location, just place the item down and start automatically working on it."
// Until now the device lay on the mat after "Set down" and the close-up waited for one more press (StationInteractable's old
// rule: "Dropping just drops"). Now, the frame a device Ace carried lands on the bench, the close-up opens on it by itself:
//   * the same close-up a press opens (ItemInspector.OpenLanded calls BeginInspection), for the same devices: a press would
//     open it (PlayerInteractor.CanWorkOn: a customer's device, unfinished; never a fixed one, never the counter's phone, nor
//     the find while someone waits), the game running, no conversation open, no close-up already up;
//   * a press still works: E from above, click or RT in first person, on a device that lies there (it finds the close-up open
//     if this one opened it first);
//   * ○ (B, right-click, Esc) steps back at once, so a player who only wanted to set it down loses nothing (the call's words);
//   * the press that set it down is spent: the use button does nothing in the close-up until it is let go (OpenLanded).
//
// WHY ITS OWN COMPONENT, AT ORDER -50. A device lands in one of three places in a frame: in the Input System's callback (E,
// before every Update), in PlayerInteractor.Update (✕ on a pad, order 0), or in a lab's coroutine (after every Update). Looking
// in Update AND LateUpdate at -50 sees each of them in the frame it happens and before any LateUpdate at order 0 draws that
// frame: the Day 1 guide never reads "Work on the camera" for a frame, its ring never pops onto the device for nothing, and
// the HUD's floor disc at the bench (G, Round 3) hears ItemInspector.CloseUpOpened in the frame the device lands. A device
// "landed" when it was in Ace's hands at the last look and lies on the bench's slots now (StationInteractable.BenchHolds):
// nothing else puts a carried device on the bench (a find flies there from its shelf, never carried; a lab placing a device
// by ClaimSlot never had it in hand). A thrift find is skipped outright, however it gets there: its shelf opens its own
// close-up when it lands (Builder C's request, 7 Nov 2026). ItemInspector.Awake adds this to Ace; nothing in the scene changes.
// ---------------------------------------------------------------------------
[DefaultExecutionOrder(-50)]
[DisallowMultipleComponent]
public sealed class BenchOpensItself : MonoBehaviour
{
    ItemInspector inspector;
    PlayerCarry carry;
    ConversationController conversation;
    // The devices in Ace's hands at the last look (two hands: never more than a few; kept, nothing allocated per frame).
    readonly List<JobBase> inHand = new List<JobBase>(4);

    /// <summary>Times the bench opened itself in this scene (labs).</summary>
    public static int Opened { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() => Opened = 0;

    void Awake()
    {
        inspector = GetComponent<ItemInspector>();
        carry = GetComponent<PlayerCarry>();
        conversation = GetComponent<ConversationController>();
    }

    void OnDisable() => inHand.Clear();

    void Update() => Look();

    void LateUpdate() => Look();

    void Look()
    {
        if (inspector == null) inspector = GetComponent<ItemInspector>();
        // (Never `??` on a Unity object: a missing component compares equal to null but isn't C#'s null in the editor.)
        if (carry == null) carry = GetComponent<PlayerCarry>();
        if (carry == null) carry = PlayerCarry.Current;
        if (inspector == null || carry == null) { inHand.Clear(); return; }

        for (int i = 0; i < inHand.Count; i++)
        {
            JobBase job = inHand[i];
            if (job == null || carry.Contains(job) || !StationInteractable.BenchHolds(job)) continue;
            Landed(job);
        }
        inHand.Clear();
        int held = carry.Count;
        for (int i = 0; i < held; i++)
        {
            JobBase job = carry.GetItem(i);
            // A thrift find is never watched (Builder C's request, 7 Nov 2026): it is never carried in play, and its landing is its
            // shelf's (ThriftShelf.Fly lays it on the bench's corner and opens its close-up itself), so even a lab's hand carrying
            // one onto the bench raises nothing here and opens nothing extra.
            if (job != null && !SideProject.IsSideProject(job)) inHand.Add(job);
        }
    }

    void Landed(JobBase job)
    {
        ItemInspector.NoteLanded(job);
        if (!Wanted(job)) return;
        if (inspector.OpenLanded(job)) Opened++;
    }

    // A press would open it now (the same rule: PlayerInteractor.CanWorkOn), and nothing else has the screen.
    bool Wanted(JobBase job)
    {
        if (!(job is RepairJob) || inspector.IsHoldingItem) return false;
        if (Time.timeScale <= 0f || DayClock.Instance != null && DayClock.Instance.DayOver) return false;
        if (conversation != null && conversation.InConversation) return false;
        ItemInteractable item = job.GetComponentInChildren<ItemInteractable>();
        return item != null && PlayerInteractor.CanWorkOn(item);
    }
}
