using System;
using System.Collections.Generic;

// ---------------------------------------------------------------------------
// THE CAST LIST: A NAME KEEPS ITS FACE (16 Nov 2026; Round 1, the people lane: the ledger's hole 8, row MA7, Part 2 item 4)
//
// "The two labs' Ninas are different women" (the cart's spec, 14 Nov, §11). Nina is the game's first repair and has a card as a
// café regular, Malcolm, Priya, Valerie, Deshawn and Omar have cards (Regulars), Tomas's name recurs, and every one of them was
// dealt a new body each time they came, like a stranger. So a player met one Malcolm at the barrow and another at the till an
// hour later. Here, in one place, each of them has one body and one palette, the same every time and everywhere they are
// dealt: a walk-in or patron by that name in the café, the cart's Nina, the cart's rush (PolygonNpcVisual.WearCast).
//
// THE BODIES are from the 19 he owns (Assets/Art/CityNeighbors/Prefabs; nothing bought: the people pack is his to buy later),
// the casting sheet's picks (/home/claude/notes/agents/people-casting.md §3), with one moved: Valerie was to wear
// SM_Gen_Chr_Business_Female_01, which HQ's scout has worn since 15 Nov (CartChapter.ScoutLook, kept for good), so she wears
// Character_Female_Coat, the one woman's look left that reads as dressed for work. Priya's, Omar's and Tomas's are three of
// the Generic street bodies, picked blind (nobody here could see their faces): the line-up (City pack › NPC looks 2) is where he
// swaps them, one word each. Unchanged and not on this list, as the game has them: the Officer (Character_Male_Police, his
// profile), Grace (Character_BusinessWoman, her profile), HQ's scout (SM_Gen_Chr_Business_Female_01), the man at the bins
// (Character_BusinessMan_Suit and its look-alikes, NightZeroSet) and Walter (Character_Male_Jacket, his profile). No pick
// collides with them.
//
// KEPT FOR THEM WHILE THEY ARE THERE, NOT FOR GOOD. With nine named people and 19 bodies, a body nobody else may ever wear
// would leave about five for every stranger and bring the clones back. So a cast member's body is kept from the moment they
// are dealt until they are gone (queued, seated, walking in or out, on the cart), by the profiles' own mechanism
// (CustomerProfile.ReserveStandInLook): nobody else is dealt it meanwhile, and anyone wearing it when they come makes way.
// When they are not there a stranger may wear that body, in another palette: their body AND their palette together are never a
// stranger's (PolygonNpcVisual.IsCastPair). The switch below makes every body on the list theirs for good, for the day he buys
// the people pack and the crowd has bodies to spare.
//
// THE PALETTES. Each person's colouring is one the game's colour data already holds (Assets/Data/Resources/NpcLookColours.asset,
// measured by NPC › Colours 1; the palettes are the materials on the Customer prefab's Palette Alternates). That data is on his
// Mac only, so the list names a palette by the key the code uses (the palette material's name; "" the body's own colouring)
// where he pins one, and otherwise the code chooses it when the game starts (Choose, below), from the table: each person in turn
// (the body with the fewest colourings first, as it has the least choice) takes the first colour family on their own list that
// nobody before them took, never Grace's saffron (yellow) nor Ace's green. Two people never share a colour family when their
// bodies offer enough; the same table always gives the same choice; and the NPC looks lab prints what was chosen, so a choice he
// likes can be pinned here word for word.
//
// Names match as the café spells them (Regulars.OwnSpelling: his scene's "Malcom" is Malcolm), case-blind.
// ---------------------------------------------------------------------------
public static class CastList
{
    /// <summary>One named person: their body, their pinned palette (null: chosen by the code), and their colour families in the
    /// order they want them (their signature first).</summary>
    public sealed class Member
    {
        /// <summary>The name the game shows (Regulars' spelling).</summary>
        public readonly string name;
        /// <summary>A city look's prefab name (Assets/Art/CityNeighbors/Prefabs).</summary>
        public readonly string body;
        /// <summary>His pin: a palette material's name, "" for the body's own colouring; null while the code chooses (Choose).</summary>
        public readonly string palette;
        /// <summary>The colour families (NpcLookColours.Families' words) they would wear, best first; never yellow or green.</summary>
        public readonly string[] families;

        public Member(string name, string body, string palette, params string[] families)
        {
            this.name = name ?? "";
            this.body = body ?? "";
            this.palette = palette;
            this.families = families ?? Array.Empty<string>();
        }
    }

    /// <summary>
    /// THE SWITCH (off). On, every body on this list is its person's for good: no stranger is dealt it, in any palette, at any
    /// hour (CustomerProfile.IsStandInLook). Turn it on when the people pack gives the crowd bodies of its own.
    /// </summary>
    public static readonly bool KeptForGood = false;

    /// <summary>Colour families no cast member wears: Grace's saffron (yellow) and Ace's green.</summary>
    public static readonly string[] Spoken = { "yellow", "green" };

    // The casting sheet's signature colours first (Nina plum, Malcolm pale blue, Valerie fuchsia, Deshawn's grey hoodie and orange
    // bag, Priya's teal scrubs, Omar's tan work jacket, Tomas's denim), then the nearest, then the rest: every family but the two
    // spoken for, so a choice is always made.
    static readonly Member[] cast =
    {
        new Member("Nina", "Character_Female_Jacket", null,
                   "purple", "pink", "red", "blue", "teal", "orange", "brown", "grey", "black", "white"),
        new Member("Malcolm", "Character_BusinessMan_Shirt", null,
                   "blue", "white", "grey", "teal", "black", "brown", "purple", "red", "orange", "pink"),
        new Member("Valerie", "Character_Female_Coat", null,
                   "pink", "red", "purple", "orange", "black", "white", "blue", "teal", "grey", "brown"),
        new Member("Deshawn", "Character_Male_Hoodie", null,
                   "grey", "orange", "black", "red", "blue", "brown", "teal", "white", "purple", "pink"),
        new Member("Priya", "SM_Gen_Chr_Street_Female_02", null,
                   "teal", "blue", "purple", "pink", "white", "grey", "black", "red", "orange", "brown"),
        new Member("Omar", "SM_Gen_Chr_Street_Male_03", null,
                   "brown", "orange", "red", "grey", "black", "blue", "teal", "white", "purple", "pink"),
        new Member("Tomas", "SM_Gen_Chr_Street_Male_01", null,
                   "blue", "teal", "grey", "black", "white", "brown", "orange", "red", "purple", "pink"),
    };

    /// <summary>Everyone on the list, in its order (the order palettes are chosen in).</summary>
    public static IReadOnlyList<Member> All => cast;

    /// <summary>The person this name means (as the café spells it, case-blind), or null for anyone not on the list.</summary>
    public static Member ByName(string name)
    {
        if (string.IsNullOrWhiteSpace(name)) return null;
        string own = Regulars.OwnSpelling(name.Trim());
        foreach (Member m in cast)
            if (string.Equals(m.name, own, StringComparison.OrdinalIgnoreCase)) return m;
        return null;
    }

    /// <summary>The person whose body this city look is, or null.</summary>
    public static Member ByBody(string look)
    {
        if (string.IsNullOrEmpty(look)) return null;
        foreach (Member m in cast)
            if (string.Equals(m.body, look, StringComparison.Ordinal)) return m;
        return null;
    }

    /// <summary>Whether this city look is someone's body on the list.</summary>
    public static bool IsCastBody(string look) => ByBody(look) != null;

    /// <summary>Whether no cast member may wear this colour family (Grace's saffron, Ace's green).</summary>
    public static bool IsSpoken(string family) => !string.IsNullOrEmpty(family) && Array.IndexOf(Spoken, family) >= 0;

    /// <summary>
    /// Each person's palette and its colour family. <paramref name="optionsOf"/> gives the palettes a person's body can be drawn in
    /// (its own colouring "" first) with each one's measured family ("" unmeasured). They choose in turn: his pins first, then
    /// whoever has the fewest colour families to choose from (a body with only its own colouring has no choice, so it goes before
    /// one that can wear five), ties in the list's order. His pin wins where the body can be drawn in it; otherwise the first family
    /// on the person's own list that nobody before them took and that isn't spoken for; failing that any measured family nobody
    /// took; failing that any not spoken for (shared); failing everything, the first option. Pure: the same options always give the
    /// same choice. <paramref name="order"/>, when given, is filled with the names in the order they chose (16 Nov 2026, second
    /// pass: the NPC looks lab's F reads it to say who chose later).
    /// </summary>
    public static Dictionary<string, (string palette, string family)> Choose(Func<Member, IList<(string palette, string family)>> optionsOf,
                                                                            List<string> order = null)
    {
        order?.Clear();
        var chosen = new Dictionary<string, (string palette, string family)>(StringComparer.OrdinalIgnoreCase);
        var taken = new HashSet<string>(StringComparer.Ordinal);
        var turns = new List<(Member member, IList<(string palette, string family)> options, int order, int room)>();
        for (int i = 0; i < cast.Length; i++)
        {
            Member m = cast[i];
            IList<(string palette, string family)> options = optionsOf != null ? optionsOf(m) : null;
            if (options == null || options.Count == 0) options = new[] { ("", "") };
            var families = new HashSet<string>(StringComparer.Ordinal);
            foreach (var o in options)
                if (!string.IsNullOrEmpty(o.family) && !IsSpoken(o.family)) families.Add(o.family);
            turns.Add((m, options, i, m.palette != null ? -1 : families.Count));
        }
        turns.Sort((a, b) => a.room != b.room ? a.room.CompareTo(b.room) : a.order.CompareTo(b.order));
        foreach (var turn in turns)
        {
            Member m = turn.member;
            IList<(string palette, string family)> options = turn.options;
            (string palette, string family) pick = options[0];
            bool found = false;
            if (m.palette != null)
                foreach (var o in options)
                    if (o.palette == m.palette) { pick = o; found = true; break; }
            if (!found)
                foreach (string family in m.families)
                {
                    if (taken.Contains(family) || IsSpoken(family)) continue;
                    foreach (var o in options)
                        if (o.family == family) { pick = o; found = true; break; }
                    if (found) break;
                }
            if (!found)
                foreach (var o in options)
                    if (!string.IsNullOrEmpty(o.family) && !taken.Contains(o.family) && !IsSpoken(o.family)) { pick = o; found = true; break; }
            if (!found)
                foreach (var o in options)
                    if (!IsSpoken(o.family)) { pick = o; found = true; break; }
            chosen[m.name] = (pick.palette ?? "", pick.family ?? "");
            order?.Add(m.name);
            if (!string.IsNullOrEmpty(pick.family)) taken.Add(pick.family);
        }
        return chosen;
    }
}
