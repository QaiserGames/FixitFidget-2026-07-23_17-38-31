using System;
using UnityEngine;

// ---------------------------------------------------------------------------
// NOISE AT NIGHT (break-ins chunk B, 30 Sept 2026: claude/break-ins-spec.md §6)
//
// Every sound Ace makes that someone could hear goes through here, as a place, a radius and a kind:
// anyone listening (Grace at home, chunk C: GraceAtHome) hears it if she is within the radius, whatever the walls
// (the spec's starting rule; to tune in play). The radii are the spec's starting numbers, but for walking:
//
//   | Sound                    | Heard within |
//   | walking                  | 6 m (4 m until 16 Nov 2026: below) |
//   | sneaking                 | 1 m          |
//   | the lock pick            | 4 m          |
//   | taking the cups (rustle) | 3 m          |
//   | the creaky stair         | 5 m          |
//
// WALKING CARRIES 6 M (16 Nov 2026; the QA read of her night in her new house, M4 and M3, and the lead's probe after it).
// 4 m was set for a house 5.4 m across, where nearly every step was within 4 m of her: on 1 Nov he walked in with her lights
// on and was heard in 2 s. Her new house is 8 x 14 m a floor. At 4 m a walk from her door to the cups and back (14.7 m each
// way, six seconds) was heard by nobody while she sat in her armchair, stood at her window, or lay in bed; the scare, two
// treads down her stairs with her ear 4.5 m over the hall floor, heard none of the way out; and Soft feet, the cups' reward,
// changed nothing he could feel downstairs. His words of 6 Nov: "it just felt very easy ... It should feel very scared".
// Metres of that way a walking step is heard on, by the reach (the probe: straight-line, as her ears take it):
//
//   | Where she is              | 4 m | 5 m | 6 m |
//   | her armchair, the TV on   | 0.0 | 0.0 | 3.2 |
//   | at her window             | 0.0 | 2.1 | 3.6 |
//   | at the kettle             | 5.4 | 6.9 | 8.2 |
//   | in bed, awake or asleep   | 0.0 | 0.7 | 6.3 |
//   | at the sink (her water)   | 6.3 | 7.5 | 8.6 |
//   | the scare (the way out, 16.2 m) | 0.0 | 4.0 | 7.6 |
//
// 6 m is the smallest round reach at which walking is heard from every place she spends her night: walking in her house is
// never free again, as it never was in her old one; sneaking (1 m) still is, everywhere, and the rings show both. With Soft
// feet a walk carries 3 m: under her bedroom (her pillow is 3.95 m up) and under the scare's tread it is then not heard, so
// the lesson is one he can feel. A creak and a door at a walk stay at 5 m: under a walking foot the step itself now carries
// further than the creak, and under a sneaking one the creak (2.5 m) is still the louder, which is the trap. His to tune:
// one number.
//
// Only at night (NightWalk active): by day nobody listens, and the café's noise isn't Ace's. Nothing
// here allocates: a noise is a struct, the listeners are one multicast delegate, and the last few are
// kept in a small ring for the checks and the debug overlay.
// ---------------------------------------------------------------------------
public enum NoiseKind { Step, SneakStep, LockPick, Rustle, CreakyStair, Door, Knock }

public readonly struct NightNoiseEvent
{
    public readonly Vector3 position;
    public readonly float radius;
    public readonly NoiseKind kind;
    public readonly float time;

    public NightNoiseEvent(Vector3 position, float radius, NoiseKind kind, float time)
    {
        this.position = position;
        this.radius = radius;
        this.kind = kind;
        this.time = time;
    }

    /// <summary>Whether a listener at <paramref name="ear"/> hears it: straight-line distance, so a floor between them takes most
    /// of the reach (Grace in bed hears little of the kitchen).</summary>
    public bool HeardAt(Vector3 ear)
    {
        float dx = ear.x - position.x, dz = ear.z - position.z, dy = ear.y - position.y;
        return dx * dx + dz * dz + dy * dy <= radius * radius;
    }
}

public static class NightNoise
{
    public const float WalkRadius = 6f, SneakRadius = 1f, LockPickRadius = 4f, RustleRadius = 3f, CreakyStairRadius = 5f;

    /// <summary>Called for every noise made at night. Listeners check the distance themselves (NightNoiseEvent.HeardAt).</summary>
    public static event Action<NightNoiseEvent> Made;

    const int Kept = 16;
    static readonly NightNoiseEvent[] recent = new NightNoiseEvent[Kept];
    static int next;

    /// <summary>Noises made since Play started (for checks).</summary>
    public static int Count { get; private set; }
    /// <summary>Of those, how many of each kind (indexed by NoiseKind).</summary>
    public static readonly int[] CountByKind = new int[Enum.GetValues(typeof(NoiseKind)).Length];

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        Made = null;
        Count = 0;
        next = 0;
        Array.Clear(recent, 0, recent.Length);
        Array.Clear(CountByKind, 0, CountByKind.Length);
    }

    /// <summary>The radius the spec gives each kind of noise (metres).</summary>
    public static float RadiusOf(NoiseKind kind) => kind switch
    {
        NoiseKind.Step => WalkRadius,
        NoiseKind.SneakStep => SneakRadius,
        NoiseKind.LockPick => LockPickRadius,
        NoiseKind.Rustle => RustleRadius,
        NoiseKind.CreakyStair => CreakyStairRadius,
        NoiseKind.Door => CreakyStairRadius,
        NoiseKind.Knock => CreakyStairRadius,
        _ => WalkRadius,
    };

    /// <summary>A noise at night, heard within its kind's radius. By day it does nothing.</summary>
    public static void Make(Vector3 at, NoiseKind kind) => Make(at, RadiusOf(kind), kind);

    /// <summary>A noise at night, heard within <paramref name="radius"/> metres. By day it does nothing.</summary>
    public static void Make(Vector3 at, float radius, NoiseKind kind)
    {
        NightWalk night = NightWalk.Instance;
        if (night == null || !night.Active || radius <= 0f) return;
        var noise = new NightNoiseEvent(at, radius, kind, Time.time);
        recent[next] = noise;
        next = (next + 1) % Kept;
        Count++;
        CountByKind[(int)kind]++;
        Made?.Invoke(noise);
    }

    /// <summary>The <paramref name="ago"/>th most recent noise (0 = the last one); false if there aren't that many.</summary>
    public static bool Recent(int ago, out NightNoiseEvent noise)
    {
        noise = default;
        if (ago < 0 || ago >= Kept || ago >= Count) return false;
        noise = recent[(next - 1 - ago + Kept * 2) % Kept];
        return true;
    }
}
