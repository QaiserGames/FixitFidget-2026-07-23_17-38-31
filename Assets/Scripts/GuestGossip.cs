using System.Collections.Generic;
using UnityEngine;

// ---------------------------------------------------------------------------
// TALK TO ANYONE AT A TABLE, AND THE CLUES FROM THE PEOPLE WHO'D KNOW
//
// CHAT WITH SEATED GUESTS: GOSSIP INTO THE NOTEBOOK (24 Oct 2026; Designer P's spec §2.4 and §6.5, approved by him for building
// with his answers of 24 Oct). One of the four things to do while waiting he chose on 22 Oct ("chatting with seated guests"); his
// words that started it: "what i mean about dead air is really the things you could be doing when waiting for a customer to
// approach the counter." Each day's data names its gossip (DayDefinition.gossip; the lines and facts are NotebookEntries' gossip
// table, PLACEHOLDER COPY for his sister). E: the guest says the line in a bubble (Barks.Say, at most 10 words) and the notebook
// learns the fact under the person it is about (NotebookHooks.HeardGossip: overheard, likely), with the notebook's page turn. No
// camera, no panel: Ace is free the moment he presses. CustomerSpawner adds this to itself: no scene change. Never saved: a day
// replayed after a quit has its gossip again (the notebook learns a fact once, whatever).
//
// WHO KNOWS ABOUT GRACE (Round 4, 7 Nov 2026; his Day 2 words, "I don't get why this guy just told me something about grace. Like,
// are we in the thieves guild?"; his n9 pick a). Only someone who'd know says a clue: Day 2's line about her good cups is her
// neighbour Walter's (NotebookEntries' "by"). A stranger's line about the night's people is retired.
//
// SMALL TALK FOR EVERY SEATED GUEST (Round 5, 7 Nov 2026; his N126 of 1 Nov, "Everyone should be able to talk. Like, you should be
// able to talk to everyone."; N128, "Why do only certain people chat?"; his l3 pick: every regular has a story). Every seated guest
// wears a quiet talk (GossipChat.MakeSmallTalk: it ranks under any job in reach): E, and they say one line about themselves,
// nothing for the notebook. Who says what (TalkFor): a regular on the list (Regulars: met by their profile or their name, so a
// customer who stays on with a drink is still Malcolm), else their kind (a laptop worker, one of a pair, their character, their
// mood), else E's eight; never the same line twice in a day while another is left. PLACEHOLDER COPY.
//
// TALK TO ANYONE, RPG STYLE; CLUES ONLY FROM THE PEOPLE WHO'D KNOW (Round 6, 8 Nov 2026; his 7 Nov words: "i have no idea why i can
// talk to certain customers and they all just tell me about grace. remember this should feel real and natural, where every npc
// actually is someone, and has a routine or a certain set of dialogue … the npcs and the overall world should feel alive, but it
// doesnt"; his call 6: cards, talk to anyone, clues only from Walter and the Officer). What went wrong, from a read of 18013b9: the
// day's clue lines were dealt to whichever seated guests were there, with a "…" over them (Juice.Mark); Walter never visited, so a
// random man said his line "as Walter"; a retired line's slot was dealt as a stranger's small talk with the same "…"; and those "…"
// guests were the only ones who looked talkable (Round 5's quiet talk had no sign, said "Chat", and lost to any job in reach from
// above). So the only people he could talk to told him about Grace, and nobody was anyone. Now:
//   * OUT: the "…" (no Juice marks here at all), the man-as-Walter fallback, the small talk dealt in a retired line's slot, the Now
//     line's offer of a chat (TryNext says no; Holding and Holds say nothing: A takes Downtime's Gossip spot out), the anonymous
//     speaker ("guest": every line is said as the person's own name);
//   * a clue (a gossip line with a "by") is dealt only to the seated guest who IS that person (IsPerson: their profile's id, or
//     their name on the regulars' list), Walter included once he stays on for his tea (StayedForDrink no longer skips him). With no
//     such guest the line stays untold until he sits down. Nobody else ever mentions Grace, the Officer, the man, the cups or Walter
//     (Regulars.NeverSaid holds every line to it);
//   * everyone seated wears a talk from the first frame they sit (KeepTalk; the day's teaching no longer gates it: a person is
//     always someone to talk to), "Talk to {name}" (GossipChat.PromptFor), their name over them (FocusNameUI, PlayerInteractor.
//     FocusName read NameOf); a guest with no name is dealt one when they sit (NameTheGuests: Regulars.GuestNames*, by their body's
//     sex, never a name in the room, never a regular's);
//   * on press they look round at Ace (NpcSocial.Glance at his eyes for LookSeconds, the chest with the head: NpcLookAt.TurnBodyFor,
//     and a nod), and the bubble says the line with their name. Never the same line twice in a day while another is left; while
//     their line is up they aren't offered again (CanTalk). What they say, in this order (TalkFor): the clue they hold, once (the
//     notebook learns it, the page sound); what's happening now where a line exists for it (a seated customer under the sweat
//     drop says their card's long-wait line, Regulars.longWait; the thread's beat for this visit, Regulars.ThreadBeat, once a visit,
//     for a regular whose visits are counted); their own small talk (Regulars.talk); their kind's (Regulars.KindTalk); E's eight
//     (NotebookEntries.SmallTalk). A seated customer waiting on a repair with nothing else to offer has the same talk through
//     CustomerInteractable's SmallTalk verb (TalkTo). PLACEHOLDER COPY throughout.
//
// NOBODY REPEATS (8 Nov 2026, after run 1; Round 6 fix C2; the director's §3d: Dev, a shy stranger with one line to his name, said
// "Oh! Hi. I'm just... having a coffee." three times in 6 s, and "a stranger with one line is the 'nobody is anyone' he complained
// about"). The pool was the first source that had any lines: a regular's card, else their kind's, else the shared eight, so a kind
// with one line was all a stranger had. Now anyone at a table draws from at least LeastLines (Pool): their own, then their kind's,
// then the shared ones. A regular's tiers join only while the ones before hold fewer than three (Malcolm's eight are his voice and
// never borrow); a stranger always has the shared eight behind their kind's (Dev's shy line; and a second laptop worker in the
// room finds a line nobody has said today instead of the first one's). They say them in that order, a line nobody has said today
// first; everything said, round again, never the line they said last while they have another. And no line in the pools trails off
// in a "..." (his history with the "…": the shy line lost its own; Regulars.TalkFault holds every line to it).
// ---------------------------------------------------------------------------
[DisallowMultipleComponent]
public sealed class GuestGossip : MonoBehaviour
{
    public static GuestGossip Instance { get; private set; }

    /// <summary>Who a line is said as when the person has no name at all (Barks.Say's speaker id). Round 6: a name is dealt to every
    /// seated guest (NameTheGuests), so this is the fallback only.</summary>
    public const string SpeakerId = "guest";
    /// <summary>The talk trigger sits this high over a seated guest's feet, metres, when their body has no top.</summary>
    public const float ChestHeight = .85f;
    /// <summary>How often the guests are looked over (a new one sat down, one got up), seconds.</summary>
    public const float LookEvery = .5f;
    /// <summary>Round 6: how long they look round at Ace when spoken to, seconds (the served look's 2.5: NpcLookAt.TurnBodyFor).</summary>
    public const float LookSeconds = 2.5f;
    /// <summary>Round 6: Ace's eyes over his transform, metres (CustomerBrain's Ace Eye Offset: his root is at his middle).</summary>
    public const float AceEyeOffset = .65f;
    /// <summary>
    /// Round 6 fix C2 (8 Nov 2026; the director's §3d): anyone at a table has at least this many lines to draw from (Pool): their own,
    /// then their kind's, then the shared ones (a regular's tiers joining while the ones before hold fewer; a stranger's always).
    /// </summary>
    public const int LeastLines = 3;

    // A clue held by the one person who'd say it (no mark over them since Round 6).
    private sealed class Holder
    {
        public string id = "";
        public PatronBrain guest;
        public GossipChat chat;
    }

    private readonly List<string> untold = new List<string>();     // today's clues not yet told, in the day's order
    private readonly List<Holder> holders = new List<Holder>();
    // Round 5: the talks on seated guests, and which lines were said today.
    private readonly List<GossipChat> talks = new List<GossipChat>();
    private readonly HashSet<string> saidToday = new HashSet<string>(System.StringComparer.Ordinal);
    // Round 6: who is mid-line (not offered again until it's down), and whose thread beat has been said this visit.
    private readonly Dictionary<Transform, float> talkingUntil = new Dictionary<Transform, float>();
    private readonly HashSet<Transform> threadSaid = new HashSet<Transform>();
    private readonly List<(string id, string line)> lines = new List<(string id, string line)>();   // scratch
    private readonly List<(string id, string line)> fresh = new List<(string id, string line)>();   // scratch: not said today
    private readonly List<int> tiers = new List<int>();                                              // scratch: where each tier of `lines` starts
    private readonly List<string> inUse = new List<string>();                                        // scratch: names in the room
    // Round 6 fix C2: the line each person said last today (round again, never the same one twice running).
    private readonly Dictionary<Transform, string> lastLine = new Dictionary<Transform, string>();
    private int day = -1;
    private float nextLook;
    private PlayerInteractor ace;

    /// <summary>Until when (UiClock) Ace is "in" a chat: the guest's line is in the bubble (Downtime.InActivity).</summary>
    public float ChattingUntil { get; private set; } = -10f;
    /// <summary>Chats today (every talk: a clue or small talk).</summary>
    public int ChatsToday { get; private set; }
    /// <summary>The last clue told today (its id), or "" (the labs).</summary>
    public string LastTold { get; private set; } = "";
    /// <summary>Today's clues not yet told (the labs).</summary>
    public IReadOnlyList<string> Untold => untold;
    /// <summary>How many guests hold a clue now (Round 6: Walter with his, or 0; nothing marks them).</summary>
    public int Holding => holders.Count;
    /// <summary>Round 5: seated guests wearing a talk now (the labs).</summary>
    public int TalkReady => talks.Count;
    /// <summary>Round 5: the small talk said today, by line id (the labs).</summary>
    public IReadOnlyCollection<string> SaidToday => saidToday;
    /// <summary>Round 5: the last small talk said (its words), or "" (the labs).</summary>
    public string LastSmallTalk { get; private set; } = "";
    /// <summary>Round 6: who said the last line (the name the bubble was said as), or "" (the labs).</summary>
    public string LastSpeaker { get; private set; } = "";
    /// <summary>Round 6: guests dealt a name since the session began (the labs).</summary>
    public int NamedGuests { get; private set; }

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
            if (holders.Count > 0 || talks.Count > 0) DropAll();
            return;
        }
        if (Time.time < nextLook) return;
        nextLook = Time.time + LookEvery;
        NameTheGuests();
        Keep();
        if (untold.Count > holders.Count) Deal();
        KeepTalk();
    }

    // A new day: its clues, none dealt yet (a line the notebook already knows isn't told again). Round 6: only a line with someone
    // to say it (NotebookEntries.IsDealt); a retired line deals nothing in its place.
    private void Morning(int dayNumber)
    {
        day = dayNumber;
        DropAll();
        untold.Clear();
        ChatsToday = 0;
        LastTold = "";
        LastSmallTalk = "";
        LastSpeaker = "";
        saidToday.Clear();
        talkingUntil.Clear();
        threadSaid.Clear();
        lastLine.Clear();
        CustomerSpawner spawner = Downtime.Spawner;
        DayDefinition def = spawner != null ? spawner.AuthoredDay(dayNumber) : null;
        string[] ids = def != null ? def.GossipOn(dayNumber) : null;
        if (ids == null) return;
        Notebook notebook = SaveManager.Instance != null ? SaveManager.Instance.Notebook : null;
        foreach (string id in ids)
        {
            NotebookEntries.Gossip g = NotebookEntries.GossipFor(id);
            if (!NotebookEntries.IsDealt(g)) continue;
            if (!untold.Contains(id) && (notebook == null || !notebook.Knows(id))) untold.Add(id);
        }
    }

    // Who still holds a clue: a guest who got up (or went) gives theirs back, to be dealt again when they sit.
    private void Keep()
    {
        for (int i = holders.Count - 1; i >= 0; i--)
        {
            Holder h = holders[i];
            if (h.guest != null && h.guest.isActiveAndEnabled && !h.guest.IsLeaving && h.guest.IsSeated) continue;
            Release(h);
            holders.RemoveAt(i);
        }
    }

    // Each clue not yet held goes to the seated guest who IS the person it's by (Walter, for his), and to nobody else.
    private void Deal()
    {
        GameObject theMan = LodgerDay.Instance != null ? LodgerDay.Instance.Visitor : null;
        foreach (string id in untold)
        {
            if (Held(id)) continue;
            NotebookEntries.Gossip said = NotebookEntries.GossipFor(id);
            if (!NotebookEntries.IsDealt(said)) continue;
            PatronBrain who = null;
            foreach (PatronBrain p in FindObjectsByType<PatronBrain>(FindObjectsInactive.Exclude))
            {
                if (p == null || !p.isActiveAndEnabled || !p.IsSeated || p.IsLeaving) continue;
                if (theMan != null && p.gameObject == theMan) continue;
                if (HolderOf(p) != null || !IsPerson(p, said.by)) continue;
                who = p;
                break;
            }
            if (who == null) continue;   // the line stays untold until they sit down
            DropTalk(who);               // their small talk gives way to the clue; it comes back once the clue is said
            var h = new Holder { id = id, guest = who, chat = GossipChat.Make(who, id, ChestHeight) };
            holders.Add(h);
        }
    }

    /// <summary>Whether this seated guest IS the regular with <paramref name="regularId"/>: by their profile's save id, else their name.</summary>
    public static bool IsPerson(Component guest, string regularId)
    {
        if (guest == null || string.IsNullOrEmpty(regularId)) return false;
        CustomerIdentity identity = guest.GetComponent<CustomerIdentity>();
        if (identity == null) return false;
        if (identity.Profile != null) return string.Equals(identity.Profile.PersistentId, regularId, System.StringComparison.OrdinalIgnoreCase);
        Regulars.Regular byName = Regulars.ByName(identity.DisplayName);
        return byName != null && string.Equals(byName.id, regularId, System.StringComparison.OrdinalIgnoreCase);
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

    /// <summary>Round 6: the Now line never offers a chat (his call 1: no marks, no narration; a person is found by looking). Always
    /// false; kept so Downtime compiles until A takes its Gossip offer out.</summary>
    public bool TryNext(Vector3 from, out Component guest)
    {
        guest = null;
        return false;
    }

    /// <summary>Whether <paramref name="guest"/> holds a clue now (Walter with his). Round 6: nothing marks them.</summary>
    public bool Holds(PatronBrain guest) => guest != null && HolderOf(guest) != null;
    /// <summary>Round 6: there is no "…" badge any more (his call 1): always 0. Kept so the marks lab compiles until A retires it.</summary>
    public int MarkOf(PatronBrain guest) => 0;

    /// <summary>The clue <paramref name="guest"/> holds (its id), or "".</summary>
    public string LineOf(PatronBrain guest)
    {
        Holder h = guest != null ? HolderOf(guest) : null;
        return h != null ? h.id : "";
    }

    /// <summary>The talk on the guest holding clue <paramref name="id"/>, or null (the labs walk Ace to it).</summary>
    public GossipChat ChatFor(string id)
    {
        foreach (Holder h in holders) if (h.id == id) return h.chat;
        return null;
    }

    /// <summary>Deal now, whatever the clock (the labs: the person who'd say it has just sat down).</summary>
    public void DealNow()
    {
        NameTheGuests();
        Keep();
        if (untold.Count > holders.Count) Deal();
        KeepTalk();
    }

    /// <summary>Round 6: whether <paramref name="person"/> can be talked to now (their last line is down).</summary>
    public bool CanTalk(Transform person) =>
        person != null && (!talkingUntil.TryGetValue(person, out float until) || UiClock.Now >= until);

    /// <summary>Round 6: the name a seated guest goes by (the pin over them, the prompt, the bubble's speaker), or "" for nobody yet.</summary>
    public static string NameOf(Component guest)
    {
        CustomerIdentity identity = guest != null ? guest.GetComponent<CustomerIdentity>() : null;
        return identity != null && Regulars.IsNamed(identity.DisplayName) ? identity.DisplayName.Trim() : "";
    }

    /// <summary>
    /// E on a guest (GossipChat): a clue they hold is said first (the notebook learns its fact under the person it's about, the page
    /// sound), else their own talk (TalkFor). They look round at Ace. One press; Ace is free at once.
    /// </summary>
    public void Chat(GossipChat chat)
    {
        if (chat == null) return;
        Holder h = HolderOf(chat);
        if (h == null) { SmallTalk(chat); return; }
        if (h.guest == null) return;
        NotebookEntries.Gossip line = NotebookEntries.GossipFor(h.id);
        string said = line != null ? line.line : "";
        Said(h.guest.transform, said);
        if (line != null && NotebookHooks.HeardGossip(h.id)) Sfx.Play2D("notebook.page");
        LastTold = h.id;
        untold.Remove(h.id);
        holders.Remove(h);
        Release(h);   // their small talk comes back on the next look (KeepTalk)
    }

    // ------------------------------------------------------------------ small talk for every seated guest (Round 5, 6)

    // Every seated guest wears a talk (Round 6: from the first frame they sit, not from the day's teaching: a person is always
    // someone to talk to); one who got up, left or was dealt a clue loses it.
    private void KeepTalk()
    {
        for (int i = talks.Count - 1; i >= 0; i--)
        {
            GossipChat c = talks[i];
            PatronBrain g = c != null ? c.Guest : null;
            if (c != null && g != null && g.isActiveAndEnabled && g.IsSeated && !g.IsLeaving && HolderOf(g) == null) continue;
            if (c != null) Destroy(c.gameObject);
            talks.RemoveAt(i);
        }
        GameObject theMan = LodgerDay.Instance != null ? LodgerDay.Instance.Visitor : null;
        foreach (PatronBrain p in FindObjectsByType<PatronBrain>(FindObjectsInactive.Exclude))
        {
            if (p == null || !p.isActiveAndEnabled || !p.IsSeated || p.IsLeaving) continue;
            if (theMan != null && p.gameObject == theMan) continue;   // the man at his table says nothing small
            if (HolderOf(p) != null || TalkOf(p) != null) continue;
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

    /// <summary>Round 5: whether <paramref name="guest"/> wears a talk now (the labs).</summary>
    public bool HasSmallTalk(PatronBrain guest) => guest != null && TalkOf(guest) != null;

    /// <summary>Round 5: the talk on <paramref name="guest"/>, or null (the labs walk Ace to it).</summary>
    public GossipChat SmallTalkChat(PatronBrain guest) => guest != null ? TalkOf(guest) : null;

    // E on a talk: their line about themselves in a bubble, said as their name; no notebook, no page turn; counted as a chat
    // (Downtime's idle meter). Round 6: they can be talked to again once the line is down (another line, while one is left).
    private void SmallTalk(GossipChat chat)
    {
        PatronBrain guest = chat.Guest;
        if (guest == null) return;
        string line = TalkFor(guest, out string id);
        if (id.Length > 0) { saidToday.Add(id); lastLine[guest.transform] = id; }
        LastSmallTalk = line;
        Said(guest.transform, line);
    }

    /// <summary>
    /// Round 6: E on a seated customer waiting on Ace with nothing else to offer (CustomerInteractable's SmallTalk): the same talk
    /// a guest has, said as their name; they look round at Ace. Nothing about their job changes (no tip, no patience).
    /// </summary>
    public void TalkTo(CustomerBrain who)
    {
        if (who == null) return;
        CustomerIdentity identity = who.GetComponent<CustomerIdentity>();
        string line = LineFor(who.transform, identity, KindOf(null, identity, who.GetComponent<NpcSocial>()), false,
                              who.PatienceFraction < DayOneGuideUI.SweatDropAt, out string id);
        if (id.Length > 0) { saidToday.Add(id); lastLine[who.transform] = id; }
        LastSmallTalk = line;
        who.TalkedTo(LookSeconds);   // the brain's own look at Ace (its focus wins over an ambient glance)
        Said(who.transform, line, false);
    }

    // The line in the bubble as the person's own name, the look round at Ace, the counts. `look`: the ambient glance (a guest; a
    // customer's brain looks for itself).
    private void Said(Transform person, string line, bool look = true)
    {
        if (person == null) return;
        string speaker = NameOf(person);
        if (speaker.Length == 0) speaker = SpeakerId;
        if (!string.IsNullOrEmpty(line)) Barks.Say(person, speaker, line);
        LastSpeaker = speaker;
        if (look) LookAtAce(person);
        ChatsToday++;
        Downtime.Today.chats++;
        ChattingUntil = UiClock.Now + Downtime.ChatSeconds;
        talkingUntil[person] = UiClock.Now + Downtime.ChatSeconds;
    }

    // Spoken to, a guest looks round at Ace's eyes for LookSeconds, the chest turning with the head when the head alone can't reach
    // (K's served look), and nods (his N030: "He should look at me").
    private void LookAtAce(Transform person)
    {
        if (ace == null) ace = FindAnyObjectByType<PlayerInteractor>();
        NpcSocial social = person.GetComponent<NpcSocial>();
        if (ace == null || social == null) return;
        // (10 Nov 2026: LookAtSpeaker, not a plain glance: mid-chat with a table partner, the director's hold took a glance back.)
        social.LookAtSpeaker(ace.transform, Vector3.up * AceEyeOffset, LookSeconds);
        if (social.LookAt != null) social.LookAt.TurnBodyFor(LookSeconds);
        social.Nod();
    }

    /// <summary>
    /// What <paramref name="guest"/> says about themselves, and its id: what's happening now where a line exists (the thread's beat for
    /// this visit, once a visit, when their visits are counted), then a regular's own small talk (by their profile, else their name:
    /// a customer staying on with their drink keeps who they are), else their kind (a laptop worker, one of a pair, their character
    /// as a customer, their mood), else E's eight. A line not yet said today first, picked on the guest's own dice (the game's random
    /// sequence untouched). "" with no line at all.
    /// </summary>
    public string TalkFor(PatronBrain guest, out string id)
    {
        id = "";
        if (guest == null) return "";
        CustomerIdentity identity = guest.GetComponent<CustomerIdentity>();
        return LineFor(guest.transform, identity, KindOf(guest, identity, guest.GetComponent<NpcSocial>()), guest.StayedForDrink, false, out id);
    }

    // The line for anyone at a table (a guest or a waiting customer), by the order above.
    private string LineFor(Transform person, CustomerIdentity identity, string kind, bool visitClosed, bool longWait, out string id)
    {
        id = "";
        Regulars.Regular regular = RegularOf(identity);
        // What's happening now: a long wait (the card's line, under the sweat drop); the thread's beat for this visit, once.
        if (regular != null && longWait && !string.IsNullOrEmpty(regular.longWait) && !saidToday.Contains("wait." + regular.id))
        {
            id = "wait." + regular.id;
            return regular.longWait;
        }
        if (regular != null && !threadSaid.Contains(person))
        {
            int visit = VisitNumber(regular, identity, visitClosed);
            string beat = visit > 0 ? regular.ThreadBeat(visit) : "";
            if (beat.Length > 0 && !saidToday.Contains(regular.ThreadId(visit - 1)))
            {
                threadSaid.Add(person);
                id = regular.ThreadId(visit - 1);
                return beat;
            }
        }
        FillPool(regular, kind);
        if (lines.Count == 0) return "";
        // Round 6 fix C2: the first tier with a line nobody has said today (their own, their kind's, the shared ones), a line from it
        // on the person's dice; everything said, round again, but never the line they said last while they have another.
        fresh.Clear();
        for (int t = 0; t < tiers.Count && fresh.Count == 0; t++)
        {
            int to = t + 1 < tiers.Count ? tiers[t + 1] : lines.Count;
            for (int i = tiers[t]; i < to; i++) if (!saidToday.Contains(lines[i].id)) fresh.Add(lines[i]);
        }
        if (fresh.Count == 0)
        {
            string last = person != null && lastLine.TryGetValue(person, out string was) ? was : "";
            foreach (var l in lines) if (lines.Count == 1 || l.id != last) fresh.Add(l);
        }
        var chosen = fresh[Mathf.Clamp((int)(Dice(person) * fresh.Count), 0, fresh.Count - 1)];
        id = chosen.id;
        return chosen.line;
    }

    // Their small talk, into `lines` (Pool), with where each tier starts.
    private void FillPool(Regulars.Regular regular, string kind) => Pool(regular, kind, lines, tiers);

    /// <summary>
    /// Round 6 fix C2 (8 Nov 2026): the lines someone at a table draws from, in the order they're said, into <paramref name="into"/>:
    /// a regular's own card, then their kind's, then the shared ones (E's eight). For a regular a tier joins only while the ones before
    /// it hold fewer than LeastLines (Malcolm's eight are his voice; round again on them rather than borrow). Someone with no card of
    /// their own (a stranger) always has the shared ones behind their kind's: several strangers share a kind (two laptop workers), and
    /// a second one should find a line nobody has said today rather than say the first one's again. <paramref name="starts"/> (may be
    /// null) gets where each tier starts. Pure: the People's lines check builds every pool with it.
    /// </summary>
    public static void Pool(Regulars.Regular regular, string kind, List<(string id, string line)> into, List<int> starts)
    {
        if (into == null) return;
        into.Clear();
        starts?.Clear();
        if (regular != null && regular.talk != null && regular.talk.Length > 0)
        {
            starts?.Add(into.Count);
            for (int i = 0; i < regular.talk.Length; i++)
                if (!string.IsNullOrWhiteSpace(regular.talk[i])) into.Add((regular.TalkId(i), regular.talk[i]));
        }
        bool stranger = into.Count == 0;
        IReadOnlyList<string> theirKind = Regulars.KindTalk(kind);
        if (into.Count < LeastLines && theirKind.Count > 0)
        {
            starts?.Add(into.Count);
            for (int i = 0; i < theirKind.Count; i++)
                if (!string.IsNullOrWhiteSpace(theirKind[i])) into.Add((Regulars.KindTalkId(kind, i), theirKind[i]));
        }
        if ((stranger || into.Count < LeastLines) && NotebookEntries.SmallTalk.Count > 0)
        {
            starts?.Add(into.Count);
            foreach (NotebookEntries.Talk t in NotebookEntries.SmallTalk)
                if (t != null && !string.IsNullOrWhiteSpace(t.line)) into.Add((t.id, t.line));
        }
    }

    /// <summary>Round 6 (the labs): how many small-talk lines <paramref name="guest"/> draws from (Pool: their card's, their kind's and
    /// the shared ones, at least LeastLines since run 1).</summary>
    public int LinesAvailable(PatronBrain guest)
    {
        if (guest == null) return 0;
        CustomerIdentity identity = guest.GetComponent<CustomerIdentity>();
        FillPool(RegularOf(identity), KindOf(guest, identity, guest.GetComponent<NpcSocial>()));
        return lines.Count;
    }

    /// <summary>The regular this person is (by their profile's save id, else their name on the list), or null.</summary>
    public static Regulars.Regular RegularOf(CustomerIdentity identity)
    {
        if (identity == null) return null;
        Regulars.Regular regular = identity.Profile != null ? Regulars.ById(identity.Profile.PersistentId) : null;
        return regular ?? Regulars.ByName(identity.DisplayName);
    }

    // Their kind, for the kinds' lines: a laptop worker at a laptop, one of a pair, their character as a walk-in (the archetype's
    // name, when it has lines), else their mood (their movement profile's name: Relaxed, Hurried, Shy, Social, Distracted).
    private static string KindOf(PatronBrain guest, CustomerIdentity identity, NpcSocial social)
    {
        if (guest != null && guest.IsLaptopPatron && guest.AtLaptop) return Regulars.Laptop;
        if (guest != null && guest.Companion != null) return Regulars.Pair;
        if (identity != null && identity.Archetype != null && Regulars.KindTalk(identity.Archetype.archetypeName).Count > 0)
            return identity.Archetype.archetypeName;
        return social != null && social.Profile != null ? social.Profile.Name : "";
    }

    /// <summary>
    /// Which visit this is for a regular whose visits are counted (their profile's memory, by their id): 1 on the first. -1 when
    /// nobody counts them yet (a name-only regular until Round 4 gives them a profile): their thread waits. <paramref name="visitClosed"/>:
    /// today's visit is already in the books (a guest who stayed for their drink), so the count includes it.
    /// </summary>
    public static int VisitNumber(Regulars.Regular regular, CustomerIdentity identity, bool visitClosed)
    {
        if (regular == null || SaveManager.Instance == null) return -1;
        RegularMemoryData memory = SaveManager.Instance.MemoryForId(regular.id);
        bool profiled = identity != null && identity.Profile != null;
        if (memory == null && !profiled) return -1;
        int visits = memory != null ? memory.visits : 0;
        return visitClosed ? Mathf.Max(1, visits) : visits + 1;
    }

    // 0..1 from this person and the day, on dice of its own (as NpcCup.Dice).
    private float Dice(Transform person)
    {
        unchecked
        {
            uint h = (uint)System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(person) * 2654435761u;
            h ^= (uint)Mathf.Max(0, day) * 2246822519u + 0x9E3779B9u;
            h ^= (uint)ChatsToday * 374761393u;   // the next press, the next pick
            h ^= h >> 15; h *= 2246822519u; h ^= h >> 13; h *= 3266489917u; h ^= h >> 16;
            return (h & 0xFFFFFF) / (float)0x1000000;
        }
    }

    // ------------------------------------------------------------------ names for the guests who have none (Round 6)

    // A seated guest with no name gets one of Regulars.GuestNames* by the body's sex (PolygonNpcVisual's look names say it; the actor's
    // own body: either list), never a regular's or Walter's, never a name someone in the café has now; their CustomerIdentity carries
    // it (made here when the patron prefab has none), as a walk-in's does. The man at the bins keeps his own.
    private void NameTheGuests()
    {
        GameObject theMan = LodgerDay.Instance != null ? LodgerDay.Instance.Visitor : null;
        inUse.Clear();
        bool gathered = false;
        foreach (PatronBrain p in FindObjectsByType<PatronBrain>(FindObjectsInactive.Exclude))
        {
            if (p == null || !p.isActiveAndEnabled || !p.IsSeated || p.IsLeaving) continue;
            if (theMan != null && p.gameObject == theMan) continue;
            CustomerIdentity identity = p.GetComponent<CustomerIdentity>();
            if (identity != null && Regulars.IsNamed(identity.DisplayName)) continue;
            if (!gathered)
            {
                foreach (CustomerIdentity who in FindObjectsByType<CustomerIdentity>(FindObjectsInactive.Exclude))
                    if (who != null && Regulars.IsNamed(who.DisplayName)) inUse.Add(who.DisplayName.Trim());
                gathered = true;
            }
            string name = DealName(p);
            if (name.Length == 0) continue;
            if (identity == null) identity = p.gameObject.AddComponent<CustomerIdentity>();
            identity.SetupWalkIn(null, name);
            inUse.Add(name);
            NamedGuests++;
        }
    }

    private string DealName(PatronBrain guest)
    {
        PolygonNpcVisual look = guest.GetComponent<PolygonNpcVisual>();
        string lookName = look != null ? look.ActiveAppearanceName : "";
        bool woman = PolygonNpcVisual.IsWomansLook(lookName);
        bool man = !woman && !string.IsNullOrEmpty(lookName) && lookName != "Original";
        string[] first = woman ? Regulars.GuestNamesWomen : man ? Regulars.GuestNamesMen
                       : Dice(guest.transform) < .5f ? Regulars.GuestNamesWomen : Regulars.GuestNamesMen;
        string[] second = first == Regulars.GuestNamesWomen ? Regulars.GuestNamesMen : Regulars.GuestNamesWomen;
        string name = FreeName(first, guest);
        if (name.Length == 0 && !woman && !man) name = FreeName(second, guest);
        return name;
    }

    private string FreeName(string[] names, PatronBrain guest)
    {
        if (names == null || names.Length == 0) return "";
        int start = Mathf.Clamp((int)(Dice(guest.transform) * names.Length), 0, names.Length - 1);
        for (int k = 0; k < names.Length; k++)
        {
            string name = names[(start + k) % names.Length];
            if (string.IsNullOrWhiteSpace(name) || Regulars.ByName(name) != null) continue;
            if (CastList.ByName(name) != null) continue;   // 16 Nov 2026: a cast name means a face of its own (CastList), never a seated stranger's
            if (string.Equals(name, NotebookEntries.GraceNeighbourName, System.StringComparison.OrdinalIgnoreCase)) continue;
            bool taken = false;
            foreach (string used in inUse) if (string.Equals(used, name, System.StringComparison.OrdinalIgnoreCase)) { taken = true; break; }
            if (!taken) return name;
        }
        return "";
    }
}
