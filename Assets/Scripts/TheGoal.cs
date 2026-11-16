// ---------------------------------------------------------------------------
// THE GOAL, SAID WITH ITS PICTURE (2 Nov 2026, Round 2; his decision D11 after the 1 Nov playtest)
//
// His note N054 (12:01, on the Franchise tab): "As a player, there's no story, there's no reason of why we are franchising.
// What is franchising, as someone who doesn't know or is 12 or 13 or 14? They won't know what franchising means. ... you're
// going to be able to buy other cafes that kind of resemble Ace's cafe". N053: "I'm clueless what that part means." N049: "So
// the players know exactly what's the process and why they're doing this, why they're trying to make money".
// His D11 (1 Nov): "The goal as a picture: Day 1's card, the toasts, the Franchise tab and Tonight's star bar".
//
// So the word "franchise" leaves what the day says, and the goal is the thing itself: a second Ace's, the same café again,
// with its picture before the words (the chip note_second_cafe, drawn this round by builder P on the button-icon sheet as
// NoteIcons.SecondCafe; P owns NoteIcons.cs, so the name is reached here as a string, the same one). Until the sheet carries
// it, NoteIcons.Lead gives "" (PadInput.Icon checks the sheet first): the line is words alone, never a raw tag, no warning.
//
// One place for the goal's words, so the three places the day says it can never say two different goals: Day 1's first card
// (DayOneGuideUI.FirstCard), Day 1's 6 s hint under the HUD's column and the star toasts (HudCorners). The number of stars is
// ReputationRules.MaxStars, never a number of its own. The phone's Franchise picture and Tonight's star bar are P's
// (RecapPhone), in the same words: "Five stars, and HQ backs a second Ace's across town." (16 Nov 2026: the picture is HQ's road
// now, and its line "Five stars, and HQ backs a second Ace's.": the second Ace's is in Seattle, the road's next stop. Day 1's hint
// under the column went the same day: the quest's chip names the next star.)
//
// "Ace's" is the café's own name on its sign (the round ACE'S sign, the HUD's tiny café front at the end of the stars' road), so
// "a second Ace's" is the same café again, in the player's words. "for" is the trade: five stars get a second Ace's. Every
// line by day keeps to WordBudget.DayNowLine (six words; the chip is no word).
//
// PLACEHOLDER COPY, for his sister to rewrite within the same six words.
// ---------------------------------------------------------------------------
public static class TheGoal
{
    /// <summary>The second café's chip on the sheet (P's NoteIcons.SecondCafe, the same name): the goal's picture.</summary>
    public const string Chip = NoteIcons.SecondCafe;   // merged 2 Nov: the sheet's own name, one source

    /// <summary>The thing the stars lead to, in the player's words.</summary>
    public const string Prize = "a second Ace's";

    /// <summary>The chip and a space before the words, or "" while the sheet doesn't carry it (words alone then).</summary>
    public static string Lead => NoteIcons.Lead(Chip);

    /// <summary>The goal, as Day 1 says it (the first card, the hint): "Five stars for a second Ace's" (no full stop).</summary>
    public static string Words => Capital(NumberWord(ReputationRules.MaxStars)) + " stars for " + Prize;

    /// <summary>A star has landed: what's left, said as the goal ("4 more for a second Ace's"); the last one, what's next
    /// ("Next: a second Ace's": the phone says HQ is putting the offer together, so nothing more is promised).</summary>
    public static string StarsToGo(int left) => left > 0 ? left + " more for " + Prize : "Next: " + Prize;

    /// <summary>The toast's title as a star lands ("New star!"; the last one, "Five stars!").</summary>
    public static string StarTitle(int left) => left > 0 ? NewStar : Capital(NumberWord(ReputationRules.MaxStars)) + " stars!";

    public const string NewStar = "New star!";

    // 16 NOV 2026 (the quest round; claude/six-answers-2026-11-16.md): HQ SPEAKS WHEN A STAR LANDS. The story's day boss went quiet
    // after the cart: the scout handed over the keys and HQ was never heard again, so the story's two bosses were one in play.
    // Now each star's toast is HQ's word under its title, in its own voice: funny on the surface, a little cold (the story page,
    // §10.4). It takes the place of "4 more for a second Ace's", which the quest's chip says now (HQ's ladder: Quests), so the
    // goal is said once. PLACEHOLDER COPY for his sister; each under 30 characters, so the toast keeps its two lines.
    static readonly string[] HqLines =
    {
        "",
        "Welcome to the family.",
        "The board has noticed.",
        "Keep them talking.",
        "Seattle is watching.",
        "The lease is ready.",
    };

    /// <summary>Who speaks under a landed star's title.</summary>
    public const string HqName = "HQ";

    /// <summary>HQ's word as star <paramref name="stars"/> (1-5) lands, without its name: "The board has noticed."</summary>
    public static string HqLine(int stars) => HqLines[stars < 1 ? 1 : stars > ReputationRules.MaxStars ? ReputationRules.MaxStars : stars];

    /// <summary>HQ's word as a star lands, as the toast's plain words read: "HQ: The board has noticed."</summary>
    public static string HqSays(int stars) => HqName + ": " + HqLine(stars);

    // "five", not "5", inside a sentence (the toasts' "4 more" counts down in digits, which a dyslexic reader takes in faster).
    static string NumberWord(int n)
    {
        switch (n)
        {
            case 1: return "one";
            case 2: return "two";
            case 3: return "three";
            case 4: return "four";
            case 5: return "five";
            case 6: return "six";
            case 7: return "seven";
            case 8: return "eight";
            case 9: return "nine";
            case 10: return "ten";
            default: return n.ToString();
        }
    }

    static string Capital(string s) => string.IsNullOrEmpty(s) ? s : char.ToUpperInvariant(s[0]) + s.Substring(1);
}
