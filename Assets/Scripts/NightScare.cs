using System;

// ---------------------------------------------------------------------------
// THE SCARE ON THE WAY OUT (Round 4, 7 Nov 2026: the inside errand's second beat)
//
// His words on Night 2 (6 Nov): "I was able to do it, but it just felt very easy... The cups were right there. The task of
// being night should feel like a whole activity in itself. It shouldn't end in 30 seconds. It should feel very scared... that
// anticipation". His picks: n7 a (the errand inside in three beats) and a7, "a real scare now and then: a light switches on,
// footsteps on the stairs". The Bible's tone for the night is Goose, not horror (the 1 Nov plan's Theme 9: House House found
// "it was funnier when the goose tried to steal things when people weren't looking"): tension that is funny when Ace gets away
// with it, the stakes social (Grace's cold day, NightLedger.CaughtBy), never a game over.
//
// The beat, once a night Ace goes into her house, between taking the thing and her front door:
//   * a creak (her bed: she sits up, her bedside lamp on), the landing light switches on, footsteps on the stairs: she comes
//     out of her bedroom and to her stairs (her old house: down to the half landing; her new one, 16 Nov 2026: two treads down
//     the upper flight, her hall light switched on from the top so she sees the way to her front door), looks down the
//     stairwell toward her front door, says "Hello?", listens, and goes back up; the lights go off about ten seconds after the
//     creak (LightOffAfter; the brief's 8 to 12), she shuts her doors, back to bed;
//   * Ace's part is to hold still, or crouch behind her breakfast bar (in her new house: out of her lit hall), until the light goes off. Nothing new decides: moving
//     makes the noises it always made (NightNoise: a walk heard 4 m off, sneaking 1 m), and her ears and eyes as built do the
//     rest (a third at a sound, "Hm?", she comes to look past half, and seeing Ace fills her mark: Caught);
//   * the first time (Ace has had no scare yet: NightLedger.Scares), it comes soon after the take (FirstDelay) and the Now line
//     says "Hold still." (HoldStill) until the light goes off; on later nights it comes at a random moment after the take
//     (LaterFrom to LaterTo seconds), and nothing says what to do;
//   * it plays only with her upstairs in bed and calm (CanPlay): the landing light and the stairs are her way down. If she's
//     downstairs, her own night is the tension (the TV, her tea at 11:35, the window); if Ace leaves first, it doesn't come.
// GraceAtHome plays it (her body, her walk, her doors, her lamps, her eyes and ears): a step of her routine like her glass of
// water, so a sound she hears pauses it as it pauses anything she does.
//
// No new mechanic (the brief: "A scare is a beat, not a rule: it uses the noise rings and her hearing as built"). No Unity
// types: the Night rules (Fixit Fidget > Checks, and Tests/NightRules) compile this file.
// ---------------------------------------------------------------------------
public static class NightScare
{
    /// <summary>The first scare comes this long after the take (seconds): soon, so a first-time player meets it inside.</summary>
    public const float FirstDelay = 1.5f;
    /// <summary>Later nights: at a random moment this long after the take (seconds).</summary>
    public const float LaterFrom = 2f, LaterTo = 10f;
    /// <summary>The landing light goes off about this long after the creak (seconds; the brief's 8 to 12 s).</summary>
    public const float LightOffAfter = 10.5f;
    /// <summary>The window the labs hold it to: the light off between these (seconds after the creak).</summary>
    public const float LightOffFrom = 8f, LightOffBy = 12f;
    /// <summary>She listens on the stairs at least this long (seconds), whatever her walk cost.</summary>
    public const float ListenAtLeast = 1.5f;
    /// <summary>Sitting up in bed before she gets out of it (seconds): the creak, her lamp.</summary>
    public const float SitUpSeconds = .6f;

    /// <summary>The first scare's Now line (PLACEHOLDER COPY): two words, no chip (it's no place to go).</summary>
    public const string HoldStill = "Hold still.";

    /// <summary>The first scare teaches (the Now line says "Hold still."): Ace has had none before.</summary>
    public static bool Teaching(int scaresBefore) => scaresBefore <= 0;

    /// <summary>
    /// Seconds after the take that the scare comes: <see cref="FirstDelay"/> the first time, else a random moment between
    /// <see cref="LaterFrom"/> and <see cref="LaterTo"/>, rolled with <paramref name="random"/> (never UnityEngine.Random: the
    /// day's customers come from that stream).
    /// </summary>
    public static float DelayFor(int scaresBefore, Random random)
    {
        if (Teaching(scaresBefore) || random == null) return FirstDelay;
        return LaterFrom + (float)random.NextDouble() * (LaterTo - LaterFrom);
    }

    /// <summary>
    /// Whether it can play now: she's home, in bed (awake with her lamp on, or asleep), and calm (not woken, not looking, not
    /// coming to look), and Ace is still inside her house with what he took.
    /// </summary>
    public static bool CanPlay(bool home, bool inBed, bool calm, bool aceInside) => home && inBed && calm && aceInside;

    /// <summary>How long she listens on the stairs so the light goes off on time: what's left of LightOffAfter less her walk
    /// back up (seconds), never under ListenAtLeast.</summary>
    public static float ListenFor(float sinceCreak, float walkBack) =>
        Math.Max(ListenAtLeast, LightOffAfter - Math.Max(0f, sinceCreak) - Math.Max(0f, walkBack));
}
