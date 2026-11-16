using UnityEngine;

// ---------------------------------------------------------------------------
// "TALK TO {NAME}": E ON A SEATED GUEST (24 Oct 2026; Designer P's spec §2.4; GuestGossip says why)
//
// Made in code on a seated guest (GuestGossip), and gone once they get up: a small trigger round their chest, so E from above
// reaches them from beside their table and the first-person crosshair finds them (a trigger: the ray looks past it to nothing
// else, as the props' do). One press: they say a line, and Ace is free. The HUD gives the button its icon (the prompt is the
// verb and the name, as a customer's "Talk to Grace" is).
//
// SMALL TALK (Round 5, 7 Nov 2026; his N126 of 1 Nov: "Everyone should be able to talk. Like, you should be able to talk to
// everyone."; N128: "Why do only certain people chat?"): every seated guest wears one (MakeSmallTalk): E and they say a line about
// themselves (GuestGossip picks it when pressed), nothing for the notebook. It ranks under any work within reach (priority -1: a cup
// to clear at their table, a customer to serve beside them), so a table's chores are never lost to a chat.
//
// TALK TO ANYONE, RPG STYLE (Round 6, 8 Nov 2026; his 7 Nov words: "i have no idea why i can talk to certain customers and they all
// just tell me about grace … the game when referring to npcs should feel alot like how it is in other rpg games"; his call 6). The
// "…" badge and the "Chat" word are gone: look at a person, their name shows (FocusNameUI, PlayerInteractor.FocusName), the prompt is
// "Talk to Walter", press, they look round and speak. From above, a person Ace faces within reach wins E outright
// (PlayerInteractor.FindFloorTargetAmong), so the -1 only matters when he faces nobody. A guest who holds one of the day's clues
// (Walter, his cups: GossipChat.Make with the id) says it on the first press and talks about himself after; everyone else talks
// about themselves from the first press. While their line is up they aren't offered again (GuestGossip.CanTalk).
// ---------------------------------------------------------------------------
[DisallowMultipleComponent]
public sealed class GossipChat : Interactable
{
    /// <summary>The verb (Round 6: "Talk", with the person's name after it: PromptFor). It was "Chat".</summary>
    public const string Words = "Talk";
    /// <summary>The trigger's radius round the guest's chest, metres.</summary>
    public const float Radius = .55f;
    /// <summary>Small talk's rank among things in reach (Round 5): under every job (0 and up), as a house's way in is.</summary>
    public const int SmallTalkPriority = -1;

    /// <summary>The line this guest holds (NotebookEntries' gossip id); "" for small talk (chosen when pressed).</summary>
    public string GossipId { get; private set; } = "";
    /// <summary>Who holds it.</summary>
    public PatronBrain Guest { get; private set; }
    /// <summary>Round 5: small talk (any seated guest; no notebook), not one of the day's lines.</summary>
    public bool SmallTalk { get; private set; }

    /// <summary>The prompt for a talk with <paramref name="name"/>: "Talk to Walter", "Talk to the Officer" (16 Nov 2026: named as every
    /// prompt names a person, DayOneGuideUI.Called); "Talk" alone for someone with no name yet.</summary>
    public static string PromptFor(string name) => Regulars.IsNamed(name) ? Words + " to " + DayOneGuideUI.Called(name) : Words;

    /// <summary>Round 5: small talk on <paramref name="guest"/> (a seated guest with no line of the day's), ranked under any job.</summary>
    public static GossipChat MakeSmallTalk(PatronBrain guest, float height)
    {
        GossipChat chat = Make(guest, "", height);
        if (chat == null) return null;
        chat.gameObject.name = "Talk (small talk)";
        chat.SmallTalk = true;
        chat.SetPriority(SmallTalkPriority);
        return chat;
    }

    /// <summary>A talk on <paramref name="guest"/> for line <paramref name="id"/> (Round 6: ranked as small talk is: the name over them says
    /// who, nothing marks the clue), its trigger <paramref name="height"/> over their feet.</summary>
    public static GossipChat Make(PatronBrain guest, string id, float height)
    {
        if (guest == null) return null;
        var go = new GameObject(string.IsNullOrEmpty(id) ? "Talk" : "Talk (a clue: " + id + ")");
        go.transform.SetParent(guest.transform, false);
        go.transform.localPosition = Vector3.up * height;
        go.layer = 0;   // Default: every interactor query sees it
        SphereCollider trigger = go.AddComponent<SphereCollider>();
        trigger.isTrigger = true;
        trigger.radius = Radius;
        GossipChat chat = go.AddComponent<GossipChat>();
        chat.GossipId = id ?? "";
        chat.Guest = guest;
        chat.SetPriority(SmallTalkPriority);
        return chat;
    }

    public override bool IsAvailable
    {
        get
        {
            if (Guest == null || !Guest.isActiveAndEnabled || !Guest.IsSeated || Guest.IsLeaving) return false;
            if (GuestGossip.Instance == null || !GuestGossip.Instance.CanTalk(Guest.transform)) return false;
            DayClock clock = DayClock.Instance;
            if (clock != null && clock.DayOver) return false;
            return NightWalk.Instance == null || !NightWalk.Instance.Active;
        }
    }

    /// <summary>"Talk to Walter": the person's name as the pin over them shows it (GuestGossip.NameOf).</summary>
    public override string Prompt => PromptFor(GuestGossip.NameOf(Guest));

    /// <summary>The person this talk is with (PlayerInteractor's facing rule, FocusNameUI's name).</summary>
    public Transform Person => Guest != null ? Guest.transform : null;

    public override void Interact(PlayerInteractor player)
    {
        if (!IsAvailable) return;
        GuestGossip.Instance.Chat(this);
    }
}
