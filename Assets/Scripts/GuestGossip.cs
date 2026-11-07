using System.Collections.Generic;
using UnityEngine;

// ---------------------------------------------------------------------------
// CHAT WITH SEATED GUESTS: GOSSIP INTO THE NOTEBOOK (24 Oct 2026; Designer P's spec §2.4 and §6.5, approved by him for building
// with his answers of 24 Oct)
//
// One of the four things to do while waiting he chose on 22 Oct ("chatting with seated guests"); his words that started it:
// "what i mean about dead air is really the things you could be doing when waiting for a customer to approach the counter."
//
// Each day's data names its gossip (DayDefinition.gossip: Day 1 none, Days 2 and 3 two lines each; the lines and facts are
// NotebookEntries' gossip table, PLACEHOLDER COPY for his sister). Once the day's teaching has begun (Downtime.TeachingStarted:
// the first customer heard, so the chat never competes with the day's first card), each line is dealt to one SEATED guest, a
// patron or a settled guest, never a customer waiting on Ace and never the man at the bins on his morning visit. A "…" shows
// over their head (Juice.Mark, Icon.Dots) and a "Chat" GossipChat sits on them (a small trigger round their chest). E: the
// guest says the line in a bubble (Barks.Say, at most 10 words) and the notebook learns the fact under the person it is about
// (NotebookHooks.HeardGossip: overheard, likely), with the notebook's page turn. No camera, no panel: Ace is free the moment he
// presses, and walking off ends nothing. A guest who gets up first takes nothing with them: their line goes to someone else.
//
// The Now line offers it only while nobody needs Ace (Downtime.Next: third, after a refill and a dirty table), as
// "{E} Chat with the guest in the lounge." (DayOneGuideUI). CustomerSpawner adds this to itself: no scene change. Never saved:
// a day replayed after a quit has its gossip again (the notebook learns a fact once, whatever).
//
// WHO KNOWS ABOUT GRACE (Round 4, 7 Nov 2026; his Day 2 words, "I don't get why this guy just told me something about grace.
// Like, are we in the thieves guild?"; his n9 pick a). Only someone who'd know says a clue: Day 2's line about her good cups is
// her neighbour Walter's (NotebookEntries' "by"), and the guest dealt it (a man, if one is seated) says it as him ("Walter,
// Grace's neighbour..."). A stranger's line about the night's people is retired: its slot in the day goes to small talk about
// the guest themselves (NotebookEntries.SmallTalk: a bubble, no notebook fact, no page turn). So Day 2 still deals two lines
// (Walter's and one guest's small talk) and Day 3 two (both small talk). Grace tells her own evening at the counter now
// (NotebookEntries.GraceEvening).
//
// SMALL TALK FOR EVERY SEATED GUEST (Round 5, 7 Nov 2026; his N126 of 1 Nov, "Everyone should be able to talk. Like, you should
// be able to talk to everyone."; N128, "Why do only certain people chat?"; his l3 pick: every regular has a story). The day's
// lines above stay as they are, with their "…" (E's clue routing: Walter's word, nobody else's about the night's people). Every
// other seated guest, once the day's teaching has begun, wears a quiet chat (GossipChat.MakeSmallTalk: no "…", no ring, no Now
// line; it ranks under any job in reach): E, and they say one line about themselves, nothing for the notebook, then they're
// done talking for this visit. Who says what (TalkFor): a regular on the list (Regulars: met by their profile or their name, so a
// customer who stays on with a drink, as Round 5's guests do, is still Malcolm), else their kind (a laptop worker, one of a pair,
// their character, their mood), else E's eight; never the same line twice in a day while another is left. PLACEHOLDER COPY.
// ---------------------------------------------------------------------------
[DisallowMultipleComponent]
public sealed class GuestGossip : MonoBehaviour
{
    public static GuestGossip Instance { get; private set; }

    /// <summary>Who a guest's bark is said as (Barks.Say's speaker id): anyone in the café.</summary>
    public const string SpeakerId = "guest";
    /// <summary>The "…" and the chat trigger sit this high over a seated guest's feet, metres, when their body has no top.</summary>
    public const float ChestHeight = .85f;
    /// <summary>How often the guests are looked over (a new one sat down, one got up), seconds.</summary>
    public const float LookEvery = .5f;

    private sealed class Holder
    {
        public string id = "";
        public PatronBrain guest;
        public GossipChat chat;
        public int mark;
        public Vector3 markAt;
    }

    private readonly List<string> untold = new List<string>();     // today's lines not yet told, in the day's order
    private readonly List<Holder> holders = new List<Holder>();
    private readonly List<PatronBrain> seated = new List<PatronBrain>();
    // Round 5: small talk. The quiet chats on seated guests, who has had their say this visit, and which lines were said today.
    private readonly List<GossipChat> talks = new List<GossipChat>();
    private readonly HashSet<PatronBrain> spoke = new HashSet<PatronBrain>();
    private readonly HashSet<string> saidToday = new HashSet<string>(System.StringComparer.Ordinal);
    private int day = -1;
    private float nextLook;

    /// <summary>Until when (UiClock) Ace is "in" a chat: the guest's line is in the bubble (Downtime.InActivity).</summary>
    public float ChattingUntil { get; private set; } = -10f;
    /// <summary>Chats today.</summary>
    public int ChatsToday { get; private set; }
    /// <summary>The last line told today (its id), or "" (the labs).</summary>
    public string LastTold { get; private set; } = "";
    /// <summary>Today's lines not yet told (the labs).</summary>
    public IReadOnlyList<string> Untold => untold;
    /// <summary>How many guests hold a line now (the "…" over them).</summary>
    public int Holding => holders.Count;
    /// <summary>Round 5: seated guests wearing a quiet small-talk chat now (the labs).</summary>
    public int TalkReady => talks.Count;
    /// <summary>Round 5: the small talk said today, by line id (the labs).</summary>
    public IReadOnlyCollection<string> SaidToday => saidToday;
    /// <summary>Round 5: the last small talk said (its words), or "" (the labs).</summary>
    public string LastSmallTalk { get; private set; } = "";

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() => Instance = null;

    private void Awake() => Instance = this;

    private void OnDestroy()
    {
        DropAll();
        if (Instance == this) Instance = null;
    }

    private void Update()
    {
        DayClock clock = DayClock.Instance;
        if (clock == null) return;
        if (clock.Day != day) Morning(clock.Day);
        if (clock.DayOver || NightWalk.Instance != null && NightWalk.Instance.Active)
        {
            if (holders.Count > 0) DropAll();
            return;
        }
        if (Time.time < nextLook) return;
        nextLook = Time.time + LookEvery;
        Keep();
        if (untold.Count > holders.Count && Downtime.TeachingStarted) Deal();
        KeepTalk();
    }

    // A new day: its lines, none dealt yet (a line the notebook already knows isn't told again).
    private void Morning(int dayNumber)
    {
        day = dayNumber;
        DropAll();
        untold.Clear();
        ChatsToday = 0;
        LastTold = "";
        spoke.Clear();
        saidToday.Clear();
        LastSmallTalk = "";
        CustomerSpawner spawner = Downtime.Spawner;
        DayDefinition def = spawner != null ? spawner.AuthoredDay(dayNumber) : null;
        string[] ids = def != null ? def.GossipOn(dayNumber) : null;
        if (ids == null) return;
        Notebook notebook = SaveManager.Instance != null ? SaveManager.Instance.Notebook : null;
        int slot = 0;
        foreach (string id in ids)
        {
            NotebookEntries.Gossip g = NotebookEntries.GossipFor(id);
            if (g == null) continue;
            if (g.retired)
            {
                // 7 Nov 2026: a stranger's word about the night's people; the guest talks about themselves in its place.
                NotebookEntries.Talk talk = NotebookEntries.SmallTalkOn(dayNumber, slot++);
                if (talk != null && !untold.Contains(talk.id)) untold.Add(talk.id);
                continue;
            }
            if (!untold.Contains(id) && (notebook == null || !notebook.Knows(id))) untold.Add(id);
        }
    }

    // Who still holds a line: a guest who got up (or went) gives theirs back, to be dealt again; one who settled a little
    // differently has their "…" moved over them.
    private void Keep()
    {
        for (int i = holders.Count - 1; i >= 0; i--)
        {
            Holder h = holders[i];
            if (h.guest == null || !h.guest.isActiveAndEnabled || h.guest.IsLeaving || !h.guest.IsSeated)
            {
                Release(h);
                holders.RemoveAt(i);
                continue;
            }
            Vector3 at = MarkPoint(h.guest);
            if (h.mark == 0 || (at - h.markAt).sqrMagnitude > .25f * .25f)
            {
                if (h.mark != 0) Juice.Unmark(h.mark);
                h.mark = Juice.Mark(at, Juice.Icon.Dots);
                h.markAt = at;
            }
        }
    }

    // Each line not yet held goes to a seated guest without one: settled guests first (they stay longest), then anyone, by a
    // dice of its own that never touches the game's random sequence.
    private void Deal()
    {
        seated.Clear();
        GameObject theMan = LodgerDay.Instance != null ? LodgerDay.Instance.Visitor : null;
        foreach (PatronBrain p in FindObjectsByType<PatronBrain>(FindObjectsInactive.Exclude))
        {
            if (p == null || !p.isActiveAndEnabled || !p.IsSeated || p.IsLeaving) continue;
            if (theMan != null && p.gameObject == theMan) continue;
            if (HolderOf(p) != null) continue;
            // Round 5: a customer staying on with their drink is somebody (Malcolm, Grace...): the day's lines are said by
            // nobody in particular, so never by them; they make their own small talk.
            if (p.StayedForDrink) continue;
            seated.Add(p);
        }
        if (seated.Count == 0) return;
        // A stable order (by where they sit), so the dice picks the same guest for the same room.
        seated.Sort((a, b) =>
        {
            int settled = b.SettledGuest.CompareTo(a.SettledGuest);
            if (settled != 0) return settled;
            Vector3 pa = a.transform.position, pb = b.transform.position;
            int x = pa.x.CompareTo(pb.x);
            return x != 0 ? x : pa.z.CompareTo(pb.z);
        });
        foreach (string id in untold)
        {
            if (seated.Count == 0) return;
            if (Held(id)) continue;
            int settledCount = 0;
            foreach (PatronBrain p in seated) if (p.SettledGuest) settledCount++;
            int from = settledCount > 0 ? settledCount : seated.Count;
            int pick = SeatChoice.DiceIndex(this, (day * 131 + id.Length * 17 + untold.IndexOf(id)) ^ 0x6055, from);
            PatronBrain guest = seated[Mathf.Clamp(pick, 0, seated.Count - 1)];
            // 7 Nov 2026: Walter's line goes to a man if one is seated (he says his name), else to whoever the dice picked.
            NotebookEntries.Gossip said = NotebookEntries.GossipFor(id);
            if (said != null && said.by == NotebookEntries.GraceNeighbourId && !InAMansLook(guest))
                foreach (PatronBrain p in seated)
                    if (InAMansLook(p)) { guest = p; break; }
            seated.Remove(guest);
            DropTalk(guest);   // Round 5: their quiet small talk gives way to the day's line
            var h = new Holder { id = id, guest = guest };
            h.chat = GossipChat.Make(guest, id, ChestHeight);
            h.markAt = MarkPoint(guest);
            h.mark = Juice.Mark(h.markAt, Juice.Icon.Dots);
            holders.Add(h);
        }
    }

    // A man's body, or one whose look isn't known: not a woman's (PolygonNpcVisual's looks say so in their names).
    private static bool InAMansLook(PatronBrain guest)
    {
        PolygonNpcVisual look = guest != null ? guest.GetComponent<PolygonNpcVisual>() : null;
        return look == null || !PolygonNpcVisual.IsWomansLook(look.ActiveAppearanceName);
    }

    private static Vector3 MarkPoint(PatronBrain guest)
    {
        Vector3 top = FocusNameUI.TopOf(guest.gameObject);
        if (top == Vector3.zero) top = guest.transform.position + Vector3.up * (ChestHeight + .45f);
        return top + Vector3.up * .22f;
    }

    private bool Held(string id)
    {
        foreach (Holder h in holders) if (h.id == id) return true;
        return false;
    }

    private Holder HolderOf(PatronBrain guest)
    {
        foreach (Holder h in holders) if (h.guest == guest) return h;
        return null;
    }

    private Holder HolderOf(GossipChat chat)
    {
        foreach (Holder h in holders) if (h.chat == chat) return h;
        return null;
    }

    private static void Release(Holder h)
    {
        if (h.mark != 0) Juice.Unmark(h.mark);
        h.mark = 0;
        if (h.chat != null) Destroy(h.chat.gameObject);
        h.chat = null;
    }

    private void DropAll()
    {
        foreach (Holder h in holders) Release(h);
        holders.Clear();
        foreach (GossipChat c in talks) if (c != null) Destroy(c.gameObject);
        talks.Clear();
    }

    // ------------------------------------------------------------------ what the rest of the game asks

    /// <summary>The guest holding a line who is nearest <paramref name="from"/> and can be chatted to now (the Now line, Downtime).</summary>
    public bool TryNext(Vector3 from, out Component guest)
    {
        guest = null;
        float best = float.PositiveInfinity;
        foreach (Holder h in holders)
        {
            if (h.guest == null || h.chat == null || !h.chat.IsAvailable) continue;
            Vector3 d = h.guest.transform.position - from;
            d.y = 0f;
            if (d.sqrMagnitude < best) { best = d.sqrMagnitude; guest = h.guest; }
        }
        return guest != null;
    }

    /// <summary>Whether <paramref name="guest"/> holds a line now (the "…" over them).</summary>
    public bool Holds(PatronBrain guest) => guest != null && HolderOf(guest) != null;
    /// <summary>The "…" badge's handle over a guest holding a line (Juice's mark id), or 0 (7 Nov 2026, Round 5 T's marks lab).</summary>
    public int MarkOf(PatronBrain guest) { Holder h = guest != null ? HolderOf(guest) : null; return h != null ? h.mark : 0; }

    /// <summary>The line <paramref name="guest"/> holds (its id), or "".</summary>
    public string LineOf(PatronBrain guest)
    {
        Holder h = guest != null ? HolderOf(guest) : null;
        return h != null ? h.id : "";
    }

    /// <summary>The chat on the guest holding <paramref name="id"/>, or null (the labs walk Ace to it).</summary>
    public GossipChat ChatFor(string id)
    {
        foreach (Holder h in holders) if (h.id == id) return h.chat;
        return null;
    }

    /// <summary>Deal now, whatever the clock (the labs: a guest is seated and the teaching has begun).</summary>
    public void DealNow()
    {
        Keep();
        if (untold.Count > holders.Count) Deal();
    }

    /// <summary>
    /// E on a guest with a line (GossipChat): they say it in a bubble, the notebook learns its fact under the person it's
    /// about, and their "…" goes. One press; Ace is free at once.
    /// </summary>
    public void Chat(GossipChat chat)
    {
        if (chat != null && chat.SmallTalk) { SmallTalk(chat); return; }   // Round 5
        Holder h = HolderOf(chat);
        if (h == null || h.guest == null) return;
        NotebookEntries.Gossip line = NotebookEntries.GossipFor(h.id);
        // 7 Nov 2026: small talk about themselves is a bubble and nothing more: no fact, no page turn.
        NotebookEntries.Talk talk = line == null ? NotebookEntries.SmallTalkFor(h.id) : null;
        string said = line != null ? line.line : talk != null ? talk.line : "";
        if (said.Length > 0) Barks.Say(h.guest.transform, SpeakerId, said);
        if (line != null && NotebookHooks.HeardGossip(h.id)) Sfx.Play2D("notebook.page");
        ChatsToday++;
        Downtime.Today.chats++;
        ChattingUntil = UiClock.Now + Downtime.ChatSeconds;
        LastTold = h.id;
        untold.Remove(h.id);
        holders.Remove(h);
        Release(h);
    }

    // ------------------------------------------------------------------ small talk for every seated guest (Round 5)

    // Every seated guest without one of the day's lines wears a quiet chat, once the day's teaching has begun (as the day's lines:
    // nothing competes with the day's first card); one who got up, left, was dealt a line or has had their say loses it.
    private void KeepTalk()
    {
        for (int i = talks.Count - 1; i >= 0; i--)
        {
            GossipChat c = talks[i];
            PatronBrain g = c != null ? c.Guest : null;
            if (c != null && g != null && g.isActiveAndEnabled && g.IsSeated && !g.IsLeaving && HolderOf(g) == null && !spoke.Contains(g)) continue;
            if (c != null) Destroy(c.gameObject);
            talks.RemoveAt(i);
        }
        if (!Downtime.TeachingStarted) return;
        GameObject theMan = LodgerDay.Instance != null ? LodgerDay.Instance.Visitor : null;
        foreach (PatronBrain p in FindObjectsByType<PatronBrain>(FindObjectsInactive.Exclude))
        {
            if (p == null || !p.isActiveAndEnabled || !p.IsSeated || p.IsLeaving) continue;
            if (theMan != null && p.gameObject == theMan) continue;   // the man at his table says nothing small
            if (HolderOf(p) != null || spoke.Contains(p) || TalkOf(p) != null) continue;
            GossipChat chat = GossipChat.MakeSmallTalk(p, ChestHeight);
            if (chat != null) talks.Add(chat);
        }
    }

    private GossipChat TalkOf(PatronBrain guest)
    {
        foreach (GossipChat c in talks) if (c != null && c.Guest == guest) return c;
        return null;
    }

    private void DropTalk(PatronBrain guest)
    {
        for (int i = talks.Count - 1; i >= 0; i--)
        {
            if (talks[i] != null && talks[i].Guest != guest) continue;
            if (talks[i] != null) Destroy(talks[i].gameObject);
            talks.RemoveAt(i);
        }
    }

    /// <summary>Round 5: whether <paramref name="guest"/> wears a quiet small-talk chat now (the labs).</summary>
    public bool HasSmallTalk(PatronBrain guest) => guest != null && TalkOf(guest) != null;

    /// <summary>Round 5: the quiet small-talk chat on <paramref name="guest"/>, or null (the labs walk Ace to it).</summary>
    public GossipChat SmallTalkChat(PatronBrain guest) => guest != null ? TalkOf(guest) : null;

    // E on a quiet chat: their line about themselves in a bubble (their name over it when they have one), no notebook, no page
    // turn; counted as a chat (Downtime's idle meter); they've had their say for this visit.
    private void SmallTalk(GossipChat chat)
    {
        PatronBrain guest = chat.Guest;
        if (guest == null) return;
        string line = TalkFor(guest, out string id);
        CustomerIdentity identity = guest.GetComponent<CustomerIdentity>();
        string speaker = identity != null && !string.IsNullOrWhiteSpace(identity.DisplayName) && identity.DisplayName != "Customer"
            ? identity.DisplayName : SpeakerId;
        if (line.Length > 0) Barks.Say(guest.transform, speaker, line);
        if (id.Length > 0) saidToday.Add(id);
        LastSmallTalk = line;
        spoke.Add(guest);
        ChatsToday++;
        Downtime.Today.chats++;
        ChattingUntil = UiClock.Now + Downtime.ChatSeconds;
        DropTalk(guest);
    }

    /// <summary>
    /// What <paramref name="guest"/> says about themselves (Round 5), and its id: a regular on the list (by their profile, else
    /// their name: a customer staying on with their drink keeps who they are), else their kind (a laptop worker, one of a pair,
    /// their character as a customer, their mood), else E's eight. A line not yet said today first, picked on the guest's own
    /// dice (the game's random sequence untouched). "" with no line at all.
    /// </summary>
    public string TalkFor(PatronBrain guest, out string id)
    {
        id = "";
        if (guest == null) return "";
        var lines = new List<(string id, string line)>();
        CustomerIdentity identity = guest.GetComponent<CustomerIdentity>();
        Regulars.Regular regular = null;
        if (identity != null && identity.Profile != null) regular = Regulars.ById(identity.Profile.PersistentId);
        if (regular == null && identity != null) regular = Regulars.ByName(identity.DisplayName);
        if (regular != null)
            for (int i = 0; i < regular.talk.Length; i++) lines.Add((regular.TalkId(i), regular.talk[i]));
        if (lines.Count == 0)
        {
            string kind = guest.IsLaptopPatron && guest.AtLaptop ? Regulars.Laptop
                : guest.Companion != null ? Regulars.Pair
                : identity != null && identity.Archetype != null && Regulars.KindTalk(identity.Archetype.archetypeName).Count > 0 ? identity.Archetype.archetypeName
                : MoodOf(guest);
            IReadOnlyList<string> pool = Regulars.KindTalk(kind);
            for (int i = 0; i < pool.Count; i++) lines.Add((Regulars.KindTalkId(kind, i), pool[i]));
        }
        if (lines.Count == 0)
            foreach (NotebookEntries.Talk t in NotebookEntries.SmallTalk) lines.Add((t.id, t.line));
        if (lines.Count == 0) return "";
        var fresh = lines.FindAll(l => !saidToday.Contains(l.id));
        if (fresh.Count == 0) fresh = lines;
        int pick = (int)(Dice(guest) * fresh.Count);
        var chosen = fresh[Mathf.Clamp(pick, 0, fresh.Count - 1)];
        id = chosen.id;
        return chosen.line;
    }

    // Their mood, as their movement profile names it (Relaxed, Hurried, Shy, Social, Distracted), or "".
    private static string MoodOf(PatronBrain guest)
    {
        NpcSocial social = guest.GetComponent<NpcSocial>();
        return social != null && social.Profile != null ? social.Profile.Name : "";
    }

    // 0..1 from this guest and the day, on dice of its own (as NpcCup.Dice).
    private float Dice(PatronBrain guest)
    {
        unchecked
        {
            uint h = (uint)System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(guest) * 2654435761u;
            h ^= (uint)Mathf.Max(0, day) * 2246822519u + 0x9E3779B9u;
            h ^= h >> 15; h *= 2246822519u; h ^= h >> 13; h *= 3266489917u; h ^= h >> 16;
            return (h & 0xFFFFFF) / (float)0x1000000;
        }
    }
}
