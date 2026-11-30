// ---------------------------------------------------------------------------
// WHAT EACH STAR BRINGS, IN WORDS (29 Nov 2026, "the café is the baby")
//
// His words that night: "It still lacks in feeling like a game or something that you can hold and see that you are progressing
// towards ... like the cafe itself should be the baby, and seeing it grow and become a franchise should be sooo aparent."
//
// Until tonight a star was a toast: nothing arrived, and no rung of HQ's ladder said what it brought. The rule now, in one line:
// MONEY GROWS THE ROOM, WHICH IS HIS; STARS GROW THE SHOP FRONT, WHICH IS HQ'S. Every star puts one brass star on the rail over
// the door, and HQ sends something for the front that money cannot buy. It lands the morning after the star is counted (stars
// are counted at closing: ReputationLedger.Settle), so the evening's phone can promise it and the morning can deliver it.
//
//   Star 1, Open for business       the A-board and the door planters
//   Star 2, Known on the street     tables on the pavement, west and east of the door
//   Star 3, Neighbourhood favourite the round ACE'S sign's twin on the East Street corner
//   Star 4, Talk of the district    the star banners on the two front corners
//   Star 5, Best in the city        the fifth star; HQ's offer (the lease opens: Spine.LeaseReady)
//
// The pieces themselves are CafeStage's table (what stands where). This file is only the words, so the phone (the ladder's rows,
// the evening's promise) and the stage say the same thing and neither needs the other to compile.
//
// PLACEHOLDER COPY for his sister: each at most four words (Quests' step budget), no full stop.
// ---------------------------------------------------------------------------
public static class StarPrizes
{
    /// <summary>Who sends them.</summary>
    public const string Giver = "HQ";

    static readonly string[] Names =
    {
        "",
        "The board and planters",
        "Tables on the pavement",
        "The East Street sign",
        "The star banners",
        "HQ's offer",
    };

    /// <summary>What star <paramref name="star"/> (1 to 5) brings, in at most four words; "" for anything else.</summary>
    public static string Words(int star) => star >= 1 && star < Names.Length ? Names[star] : "";

    /// <summary>True when star <paramref name="star"/> puts something on the shop front the morning after (stars 1 to 4 and the
    /// fifth brass star).</summary>
    public static bool Delivers(int star) => star >= 1 && star < Names.Length;

    /// <summary>True while a delivery is waiting for its morning or is arriving (CafeStage sets and clears it; anything that
    /// wants the shop front as it will stand today, like the morning's picture, waits while it is true). False when no stage
    /// exists. Reset when a play session starts.</summary>
    public static bool DeliveryBusy;

    [UnityEngine.RuntimeInitializeOnLoadMethod(UnityEngine.RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() => DeliveryBusy = false;
}
