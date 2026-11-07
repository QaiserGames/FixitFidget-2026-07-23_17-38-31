using System.Collections.Generic;
using UnityEngine;

// ---------------------------------------------------------------------------
// JUICE'S SOUNDS: ONE SOUND PER MOMENT, FROM THE CC0 BANK (Round 4, 7 Nov 2026)
//
// His D9 A (1 Nov): "a grammar, one shape and one sound per event". Theme 7 of the 1 Nov plan: one effect for five events says
// nothing ("everything that we're doing for juice is just glittering stars", N089), and "sound is half of it, and our bank is
// unheard". The 6 Nov brief: one distinct sound per event from the CC0 bank in the project, picked by duration and spectral
// shape, every pick named so he can audition it on his speakers.
//
// THE BANK. Audio's 96 CC0 files for 45 cues sit in Assets/Audio/CC0/ (its manifest.json is the index; specs/audio-bench-sounds.md
// §3-§4), put into the Sound bank by Fixit Fidget > Sound > Sound bank 1. Juice's moments get no new files: each borrows one of
// Audio's, under its own cue name and at its own pitch (the Producer's call 4 did the same when intro.lights took intro.lamp's
// file), so every moment is its own sound, and a file of his own later goes into one cue without touching code.
//
// HOW THEY WERE PICKED. Audio's preview reel (all-cues-at-suggested-volume.wav, every file in the manifest's order, sliced at its
// timestamps) measured for length, attack, spectral centroid and energy by band, and looked at as spectrograms:
//   juice.stamp     the stamp slams onto the ticket (FixedStamp). cover.pop_01 / _03 at 0.80: one slap whose crack dies in about
//                   30 ms, energy mostly 300 Hz-1 kHz with a low body; nothing at the bench's end sounds like it (the cover pops
//                   at the start of a repair, never at its end).
//   table.gather    the cups gathered into Ace's hand. device.flip_01 at 1.12: two quick paper swooshes and two small taps (the
//                   cups swept together and stacked); higher than the bench's flip.
//   table.return    the cups set down in the return tray. part.drop_01-03 at 0.88: a thud at 100-140 Hz under a ringing tin
//                   clink (paper cups into the steel basin); lower than the bench's scrap tin.
//   table.wipe      the wipe, a loop while the cloth moves. cloth.rub_01 at 0.85: Audio's cloth hiss, duller (wood, not glass).
//   tray.land       a device lands on the intake tray. grime.clean_01 at 1.12: its glockenspiel G raised to A (1767 Hz), the
//                   café's own key (the door bell and "Fixed!" are in A major); one ding, 0.6 s.
//   lodger.lesson   the lesson card's sting (LessonCard). juice.sparkle.big_01 at 0.90: a run of little bells (a mark tree,
//                   5-11 kHz), the "wow"; its file is free now, since the repair's ending lost its sparkle ring (D9 A). The cue is
//                   the one the man's lesson line already names (Lodger: "Ace learns one of his lessons").
//   handover.drink  a drink handed over (CustomerBrain names it; it was silent). part.fresh_01 / _02 at 0.92: a swoosh and a
//                   settle tick, the cup's flight into their hand.
// The repair's chime stays Audio's repair.fixed (hand chimes A-E-A); "Done" keeps repair.ready (one E chime); the till keeps
// money.paid; the bill to the jar keeps the HUD's own.
//
// HOW LOUD. Each set against the bank's own sounds by their loudness as the ear weighs it (K-weighted, the loudest 100 ms and
// 400 ms of each, measured on the reel at the bank's volumes): the stamp about 5 dB under the "Fixed!" chime that follows it;
// the lesson's sting between "Done"'s chime and "Fixed!"'s; the tray's clink and the device's ding about "Done"'s chime; the
// gather and the hand-over, which come often, as quiet as the till's coins; the wipe's hiss a little under the bench's cloth
// (its file at 0.30 would have been 9 dB over it). His ears have the last word: the bank's numbers set by ear stay (JuiceSoundsSteps).
//
// Fixit Fidget > Sound > Juice sounds - One sound per moment (bank) puts these cues in the bank (JuiceSoundsSteps). Until it has
// run, Play falls back to the cue the file belongs to (at that cue's own pitch and loudness): the moment is heard, only not yet
// as itself. Every call is safe anywhere (Sfx's rule): without a bank or a file it does nothing.
// ---------------------------------------------------------------------------
public static class JuiceSounds
{
    /// <summary>One moment's sound: the cue it plays, the CC0 files it borrows and how it plays them.</summary>
    public sealed class Pick
    {
        public string cue = "";
        /// <summary>The moment it marks, in words (the report, the lab, the bank's note).</summary>
        public string moment = "";
        /// <summary>Audio's file names under Assets/Audio/CC0/ (varied between, never the same twice in a row).</summary>
        public string[] files = new string[0];
        /// <summary>The cue those files belong to: played instead while the bank lacks this one.</summary>
        public string from = "";
        public float pitch = 1f, volume = .35f, near = 1f, far = 10f, minGap = .1f, pitchWobble = .03f, volumeWobble = .08f;
        public bool threeD = true, loop;
        public int maxAtOnce = 2;
        public SoundBus bus = SoundBus.World;
        /// <summary>The bank's note for it (why this file).</summary>
        public string when = "";
    }

    public const string Stamp = "juice.stamp", Gather = "table.gather", Return = "table.return", Wipe = "table.wipe",
                        TrayLand = "tray.land", Lesson = "lodger.lesson", DrinkHandOver = "handover.drink";
    /// <summary>The bank's notes for the cues this file fills start so: JuiceSoundsSteps refills only those (and cues with no file).</summary>
    public const string Marker = "Juice (R4, 7 Nov 2026): ";

    public static readonly Pick[] Picks =
    {
        new Pick { cue = Stamp, moment = "the stamp slams onto the ticket", files = new[] { "cover.pop_01.wav", "cover.pop_03.wav" }, from = "cover.pop",
                   pitch = .80f, volume = .44f, threeD = false, bus = SoundBus.UI, minGap = .3f, maxAtOnce = 1, pitchWobble = .02f, volumeWobble = .05f,
                   when = "The stamp slams onto the repair's ticket (FixedStamp), after the device's wake: Audio's cover pop at 0.80, one slap with a low body, no ring." },
        new Pick { cue = Gather, moment = "the cups gathered into Ace's hand", files = new[] { "device.flip_01.wav" }, from = "device.flip",
                   pitch = 1.12f, volume = .38f, near = 1f, far = 10f, minGap = .2f, maxAtOnce = 2, pitchWobble = .04f,
                   when = "A table's used cups gathered into Ace's hand, a small stack (MessTable.Gather): two paper swooshes and two small taps." },
        new Pick { cue = Return, moment = "the cups set down in the return tray", files = new[] { "part.drop_01.wav", "part.drop_02.wav", "part.drop_03.wav" }, from = "part.drop",
                   pitch = .88f, volume = .50f, near = 1f, far = 10f, minGap = .15f, maxAtOnce = 2, pitchWobble = .03f,
                   when = "The stack of used cups set down in the machine's return tray (CupReturn): a thud under a tin clink, lower than the bench's scrap tin." },
        new Pick { cue = Wipe, moment = "the wipe (a loop while the cloth moves)", files = new[] { "cloth.rub_01.wav" }, from = "cloth.rub",
                   pitch = .85f, volume = .095f, near = 1f, far = 8f, minGap = 0f, maxAtOnce = 1, pitchWobble = 0f, volumeWobble = 0f, loop = true,
                   when = "LOOP while Ace wipes a table (TableWipe): Audio's cloth hiss at 0.85, duller on wood than on glass." },
        new Pick { cue = TrayLand, moment = "a device lands on the intake tray", files = new[] { "grime.clean_01.wav" }, from = "grime.clean",
                   pitch = 1.12f, volume = .28f, near = 1.5f, far = 12f, minGap = .25f, maxAtOnce = 2, pitchWobble = .01f, volumeWobble = .05f,
                   when = "A customer's device lands on the intake tray with its small hop (Juice): one glockenspiel ding, raised from G to A, the café's key." },
        new Pick { cue = Lesson, moment = "a lesson learned (the lesson card)", files = new[] { "juice.sparkle.big_01.wav" }, from = "juice.sparkle.big",
                   pitch = .90f, volume = .45f, threeD = false, bus = SoundBus.UI, minGap = .5f, maxAtOnce = 1, pitchWobble = 0f, volumeWobble = 0f,
                   when = "Ace learns one of the man's lessons (LessonCard, Lodger): a run of little bells, the card's sting." },
        new Pick { cue = DrinkHandOver, moment = "a drink handed over", files = new[] { "part.fresh_01.wav", "part.fresh_02.wav" }, from = "part.fresh",
                   pitch = .92f, volume = .10f, near = 1f, far = 10f, minGap = .1f, maxAtOnce = 2, pitchWobble = .03f,
                   when = "A drink handed over to a customer (CustomerBrain.ServeDrink): a swoosh and a settle tick, the cup's flight into their hand." },
    };

    /// <summary>The pick for <paramref name="cue"/>, or null.</summary>
    public static Pick Find(string cue)
    {
        if (string.IsNullOrEmpty(cue)) return null;
        foreach (Pick p in Picks) if (p.cue == cue) return p;
        return null;
    }

    // How many times each juice cue was asked for (whichever name it played under): the lab reads it.
    static readonly Dictionary<string, int> asked = new Dictionary<string, int>(System.StringComparer.Ordinal);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() => asked.Clear();

    /// <summary>Times <paramref name="cue"/> was asked for through JuiceSounds this session (its own name or its fallback).</summary>
    public static int Asked(string cue) => cue != null && asked.TryGetValue(cue, out int n) ? n : 0;

    static void Count(string cue) => asked[cue] = Asked(cue) + 1;

    /// <summary>
    /// The name to play <paramref name="cue"/> by now: its own when the bank has it with a file; else the cue its file belongs to
    /// (heard at that cue's pitch, until the Juice sounds step has run); else its own name (silent, or a placeholder: Sfx's rule).
    /// </summary>
    public static string Playable(string cue)
    {
        SoundPlayer player = SoundPlayer.Ensure();
        SoundBank bank = player != null ? player.Bank : null;
        if (bank == null) return cue;
        if (SoundPlayer.UsesFile(bank.Find(cue))) return cue;
        Pick pick = Find(cue);
        if (pick != null && SoundPlayer.UsesFile(bank.Find(pick.from))) return pick.from;
        return cue;
    }

    /// <summary>Whether the bank plays <paramref name="cue"/> as itself (its own entry, with a file): the lab's check.</summary>
    public static bool InTheBank(string cue)
    {
        SoundPlayer player = SoundPlayer.Ensure();
        SoundBank bank = player != null ? player.Bank : null;
        return bank != null && SoundPlayer.UsesFile(bank.Find(cue));
    }

    public static bool Play(string cue, Vector3 at, float volume = 1f)
    {
        Count(cue);
        return Sfx.Play(Playable(cue), at, volume);
    }

    public static bool Play2D(string cue, float volume = 1f)
    {
        Count(cue);
        return Sfx.Play2D(Playable(cue), volume);
    }

    public static void PlayLater(string cue, Vector3 at, float delay, float volume = 1f)
    {
        Count(cue);
        Sfx.PlayLater(Playable(cue), at, delay, volume);
    }

    public static void Play2DLater(string cue, float delay, float volume = 1f)
    {
        Count(cue);
        Sfx.Play2DLater(Playable(cue), delay, volume);
    }

    /// <summary>A juice loop that follows <paramref name="follow"/> (the wipe); null without a file (Sfx.Loop has no placeholder).</summary>
    public static SfxLoop Loop(string cue, Transform follow, float volume = 1f)
    {
        Count(cue);
        return Sfx.Loop(Playable(cue), follow, volume);
    }
}
