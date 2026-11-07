using System;
using UnityEngine;

// ---------------------------------------------------------------------------
// THE MOMENT A LESSON IS LEARNED (Round 4, 7 Nov 2026)
//
// His N072 (1 Nov, 17:34): "'Learned: Nerve.' Like, what? This needs to be juicier. I need to know that I just learned a new
// feature." And on 6 Nov: "it doesn't feel like I was given this cool feature... There should be that wow moment." Until today
// the man's lesson was one sound and a plain night note for six seconds (Lodger, on his lesson line).
//
// Round 4 gives the moment Builder J's lesson card (LessonCard, J's branch, merged before this one): the skill's picture (J
// draws one for each lesson's id: "nerve", "feet", "doors"), a sting, held for a beat, the lesson's one line, then it flies to
// the notebook's corner. For Nerve the card also draws the straight face's bar with its green growing from its width without
// Nerve to its width with it (NerveGrowth: the gnome's meter, the first Ace meets with it), as the brief asks: "Builder E calls
// it for Nerve with the meter's green visibly growing on the card". The next morning's meter grows its green too (MorningFace).
// Should the card fail, the six-second note says it, as before (the brief: "make Nerve's six-second note the fallback").
// ---------------------------------------------------------------------------
public static class LessonMoment
{
    /// <summary>How long the note stays up when the card can't show (the moment as it was: 6 s).</summary>
    public const float NoteSeconds = 6f;

    /// <summary>The last lesson shown, and whether it went on the card (checks: the Nerve card shows).</summary>
    public static string LastShown { get; private set; } = "";
    public static bool LastOnCard { get; private set; }
    public static int Shown { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        LastShown = "";
        LastOnCard = false;
        Shown = 0;
    }

    /// <summary>
    /// The man has just taught Ace <paramref name="lesson"/> (Lodger, on his lesson line): its card (Nerve's with the green
    /// growing), else its note for six seconds. The lesson's sound is the caller's (it plays either way; the card's sting is the
    /// same cue, and the sound bank keeps the two to one).
    /// </summary>
    public static void Learned(LodgerStory.Lesson lesson)
    {
        if (lesson == null) return;
        Shown++;
        LastShown = lesson.id;
        LastOnCard = false;
        string line = string.IsNullOrEmpty(lesson.card) ? lesson.learned : lesson.card;
        try
        {
            if (lesson.id == LodgerStory.Nerve)
            {
                Vector2 green = NerveGrowth;
                LessonCard.Show(lesson.name, lesson.id, line, green.x, green.y, NerveNear);
            }
            else LessonCard.Show(lesson.name, lesson.id, line);
            LastOnCard = true;
        }
        catch (Exception e)
        {
            // A card that throws must never cost the lesson: the note says it instead.
            Debug.LogException(e);
            LastOnCard = false;
        }
        if (!LastOnCard) NightCycle.Note(lesson.learned, NoteSeconds);
    }

    /// <summary>
    /// The green's widths the Nerve card shows growing (without, with): shares of the bar, the green alone as the morning's bar
    /// draws it (the gnome's: 0.05 to 0.115; with its yellow either side what holds goes from 0.09 to 0.155).
    /// </summary>
    public static Vector2 NerveGrowth => new Vector2(NightThings.GnomeOfGrace.green, LodgerStory.Green(NightThings.GnomeOfGrace.green, true));
    /// <summary>The yellow band each side of that green, as the gnome's meter draws it (7 Nov 2026: the card's bar is the meter's).</summary>
    public static float NerveNear => NightThings.GnomeOfGrace.near;
}
