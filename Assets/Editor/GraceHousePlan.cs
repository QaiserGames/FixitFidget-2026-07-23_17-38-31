// GRACE'S NEW HOUSE, THE PLAN AS DATA. Made by Tools/claude/grace_house/make_plan_cs.py from house.py and walks.py
// (2026-11-16): change the plan there and run it again, never this file by hand.
//
// Plan metres: x east from the inside of the west wall (0 to 8), y toward the street from the inside of the back wall
// (0 to 14). Storey 0 is the ground floor, 1 upstairs (its floor at Up). Exterior walls stand outside that footprint,
// interior walls on their middle lines. Her walks are worked out on a 5 cm grid (walks.py) for her body (0.30 m round);
// GraceHouseBlockout sweeps her and Ace along them and along Ace's ways in the grey boxes, and photographs it all.
#if UNITY_EDITOR
using UnityEngine;

internal static class GraceHousePlan
{
    public const float W = 8f, D = 14f, Hall = 2.45f, Stair = 1.1f;
    /// <summary>The ground floor's ceiling, the floor between, upstairs' ceiling, and upstairs' floor level (metres).</summary>
    public const float Ceil0 = 3f, Slab = .2f, Ceil1 = 2.8f, Up = 3.2f;
    public const float WallT = .12f, ExtT = .2f, DoorH0 = 2.4f, DoorH1 = 2.3f, Sill = .9f, WindowHead = 2.4f;
    /// <summary>The kitchen's wall cupboards, from and to (metres up), and her photos on the photo room's wall.</summary>
    public const float CupboardFrom = 1.5f, CupboardTo = 2.3f, PhotoFrom = 1.25f, PhotoTo = 1.75f;
    /// <summary>Her walking speed and her speed on the stairs (GraceAtHome's), and her body's radius, as walks.py used them.</summary>
    public const float HerWalk = 1.2f, HerStairs = .85f, HerRadius = .3f;

    /// <summary>A wall: its storey; fixedY when it runs along x at y = at (else along y at x = at); from and to along it;
    /// its gaps (kind 'd' a door, 'w' a window, 'o' open to the ceiling); exterior or not.</summary>
    public static readonly (int storey, bool fixedY, float at, float from, float to, (float from, float to, char kind)[] gaps, bool exterior)[] Walls =
    {
        (0, true, 0f, 0f, 8f, new[] { (.45f, 1.55f, 'd') }, true),
        (0, true, 14f, 0f, 8f, new[] { (.45f, 1.75f, 'd'), (4f, 7f, 'w') }, true),
        (0, false, 0f, 0f, 14f, new (float, float, char)[0], true),
        (0, false, 8f, 0f, 14f, new (float, float, char)[0], true),
        (0, false, 2.45f, 0f, 14f, new[] { (1f, 2.4f, 'd'), (6f, 7.4f, 'd'), (11.3f, 12.7f, 'd') }, false),
        (0, true, 9f, 2.45f, 8f, new[] { (3.6f, 6f, 'd') }, false),
        (0, true, 4.5f, 2.45f, 8f, new[] { (2.9f, 4.3f, 'd') }, false),
        (1, true, 0f, 0f, 8f, new (float, float, char)[0], true),
        (1, true, 14f, 0f, 8f, new[] { (4f, 7f, 'w') }, true),
        (1, false, 0f, 0f, 14f, new (float, float, char)[0], true),
        (1, false, 8f, 0f, 14f, new (float, float, char)[0], true),
        (1, false, 2.45f, 0f, 10.9f, new[] { (1.3f, 2.5f, 'd'), (6.2f, 7.4f, 'd'), (9.4f, 10.6f, 'd') }, false),
        (1, true, 10.9f, 0f, 2.45f, new (float, float, char)[0], false),
        (1, true, 9f, 2.45f, 8f, new[] { (6.5f, 7.7f, 'd') }, false),
        (1, true, 4.5f, 2.45f, 8f, new[] { (3.5f, 4.7f, 'd'), (5.7f, 6.9f, 'd') }, false),
        (1, false, 5f, 0f, 4.5f, new[] { (1.7f, 2.9f, 'd') }, false),
    };

    /// <summary>Furniture: its storey, its name, its footprint, its height; kind: cover (0.9 to 1 m, hides a crouched Ace),
    /// tall (blocks her view), seat (hers), furn, tv.</summary>
    public static readonly (int storey, string name, float x0, float y0, float x1, float y1, float height, string kind)[] Furniture =
    {
        (0, "TV cabinet", 7.5f, 10.8f, 7.95f, 12.2f, .6f, "furn"),
        (0, "TV", 7.86f, 11f, 7.95f, 12f, 1.35f, "tv"),
        (0, "her armchair", 6f, 12.6f, 6.9f, 13.5f, 1f, "seat"),
        (0, "the sofa", 3.75f, 10.4f, 4.65f, 12.6f, .95f, "cover"),
        (0, "coffee table", 5f, 10.9f, 5.45f, 12.1f, .45f, "furn"),
        (0, "bookcase", 6.3f, 9.1f, 7.85f, 9.5f, 2f, "tall"),
        (0, "dining table", 4.2f, 5.6f, 6.4f, 7.2f, .75f, "furn"),
        (0, "chair", 4.5f, 5.15f, 4.9f, 5.5f, .95f, "furn"),
        (0, "chair", 5.1f, 5.15f, 5.5f, 5.5f, .95f, "furn"),
        (0, "chair", 5.7f, 5.15f, 6.1f, 5.5f, .95f, "furn"),
        (0, "chair", 4.5f, 7.3f, 4.9f, 7.65f, .95f, "furn"),
        (0, "chair", 5.1f, 7.3f, 5.5f, 7.65f, .95f, "furn"),
        (0, "chair", 5.7f, 7.3f, 6.1f, 7.65f, .95f, "furn"),
        (0, "sideboard", 7.5f, 5.2f, 7.95f, 8.2f, .95f, "cover"),
        (0, "counter", 2.55f, .1f, 7.3f, .7f, .92f, "furn"),
        (0, "fridge", 7.3f, .1f, 7.95f, .9f, 1.9f, "tall"),
        (0, "the island", 4.2f, 2.2f, 6.4f, 3.2f, .95f, "cover"),
        (0, "stool", 4.55f, 3.4f, 4.9f, 3.75f, .65f, "furn"),
        (0, "stool", 5.15f, 3.4f, 5.5f, 3.75f, .65f, "furn"),
        (0, "stool", 5.75f, 3.4f, 6.1f, 3.75f, .65f, "furn"),
        (1, "bed", 6f, 10.5f, 7.95f, 12.3f, .55f, "furn"),
        (1, "headboard", 7.82f, 10.5f, 7.95f, 12.3f, 1.1f, "furn"),
        (1, "bedside table", 7.5f, 12.35f, 7.95f, 12.8f, .6f, "furn"),
        (1, "wardrobe", .15f, 11.3f, .75f, 13.7f, 2f, "tall"),
        (1, "dressing table", 3.4f, 13.35f, 5f, 13.85f, .95f, "cover"),
        (1, "desk", 7.2f, 5.4f, 7.95f, 7f, .95f, "cover"),
        (1, "reading chair", 2.7f, 7.9f, 3.6f, 8.8f, 1f, "furn"),
        (1, "bath", 2.6f, .2f, 4.2f, 1f, .6f, "furn"),
        (1, "sink", 4.3f, .15f, 4.85f, .55f, .9f, "furn"),
        (1, "boxes", 5.3f, .2f, 6.5f, 1.4f, .9f, "cover"),
        (1, "boxes", 6.7f, .2f, 7.85f, 1f, .9f, "cover"),
        (1, "boxes", 7f, 3f, 7.85f, 3.9f, .9f, "cover"),
    };

    public static readonly (float x0, float y0, float x1, float y1, bool cups)[] Cupboards =
    {
        (2.75f, .1f, 6.25f, .45f, false),
        (6.25f, .1f, 6.95f, .45f, true),
        (6.95f, .1f, 7.25f, .45f, false),
    };
    public static readonly (float x0, float y0, float x1, float y1)[] Photos =
    {
        (7.95f, 4.96f, 7.98f, 5.36f),
        (7.95f, 5.49f, 7.98f, 5.89f),
        (7.95f, 6.02f, 7.98f, 6.42f),
        (7.95f, 6.55f, 7.98f, 6.95f),
        (7.95f, 7.08f, 7.98f, 7.48f),
        (7.95f, 7.61f, 7.98f, 8.01f),
        (7.95f, 8.14f, 7.98f, 8.54f),
    };

    /// <summary>The stairs: each tread's y from and to, and its top (metres up). The first flight climbs from the hall toward the
    /// back, the half landing, the second flight on to upstairs' floor. Void: the stairwell, open upstairs.</summary>
    public static readonly (float y0, float y1, float top)[] FirstFlight =
    {
        (10.25f, 10.5f, .2f),
        (10f, 10.25f, .4f),
        (9.75f, 10f, .6f),
        (9.5f, 9.75f, .8f),
        (9.25f, 9.5f, 1f),
        (9f, 9.25f, 1.2f),
        (8.75f, 9f, 1.4f),
        (8.5f, 8.75f, 1.6f),
    };
    public static readonly (float y0, float y1, float top) HalfLanding = (7.5f, 8.5f, 1.6f);
    public static readonly (float y0, float y1, float top)[] SecondFlight =
    {
        (7.25f, 7.5f, 1.7778f),
        (7f, 7.25f, 1.9556f),
        (6.75f, 7f, 2.1333f),
        (6.5f, 6.75f, 2.3111f),
        (6.25f, 6.5f, 2.4889f),
        (6f, 6.25f, 2.6667f),
        (5.75f, 6f, 2.8444f),
        (5.5f, 5.75f, 3.0222f),
        (5.25f, 5.5f, 3.2f),
    };
    public static readonly (float x0, float y0, float x1, float y1) Void = (0f, 5.25f, 1.1f, 10.5f);

    /// <summary>Her spots as the plan draws them: storey, what, where, the way she faces (degrees: 0 east, 90 toward the street).</summary>
    public static readonly (int storey, string name, float x, float y, float facing)[] Her =
    {
        (0, "11:00 her armchair", 6.45f, 13.05f, -47f),
        (0, "11:35 the kettle", 4.2f, 1.05f, -90f),
        (0, "11:49 her window", 5.5f, 13.55f, 90f),
        (0, "the scare", .55f, 8f, 90f),
        (1, "1:20 bed, her lamp on", 7f, 11.4f, 180f),
    };

    /// <summary>Ace's ways round her (the plan's green arrows).</summary>
    public static readonly (int storey, string name, Vector2[] points)[] AceWays =
    {
        (0, "the hall to the cups", new[] { new Vector2(1.1f, 14.6f), new Vector2(1.1f, 13.4f), new Vector2(1.75f, 12.8f), new Vector2(1.75f, 1.7f), new Vector2(3f, 1.7f), new Vector2(5.4f, 1.35f) }),
        (0, "the front room loop", new[] { new Vector2(1.75f, 12f), new Vector2(3.12f, 12f), new Vector2(3.12f, 9.7f), new Vector2(4.8f, 9.7f), new Vector2(4.8f, 8.3f), new Vector2(3.2f, 8.3f), new Vector2(3.2f, 6.7f), new Vector2(1.75f, 6.7f) }),
        (0, "the kitchen loop", new[] { new Vector2(1.75f, 6.7f), new Vector2(3.2f, 6.7f), new Vector2(3.6f, 5.4f), new Vector2(3.6f, 4.5f), new Vector2(3.4f, 2.6f), new Vector2(3f, 1.7f), new Vector2(1.75f, 1.7f) }),
        (1, "the bedroom loop", new[] { new Vector2(1.75f, 9.6f), new Vector2(1.75f, 10f), new Vector2(3.2f, 10f), new Vector2(5.6f, 9.9f), new Vector2(7.1f, 9.6f), new Vector2(7.1f, 9f), new Vector2(6.8f, 7.6f), new Vector2(2.45f, 6.8f), new Vector2(1.75f, 6.8f) }),
        (1, "the back loop", new[] { new Vector2(1.75f, 6f), new Vector2(1.75f, 1.9f), new Vector2(3.4f, 1.9f), new Vector2(4.1f, 3.4f), new Vector2(4.1f, 5.2f), new Vector2(6.3f, 5.2f), new Vector2(6.3f, 3.6f), new Vector2(5.5f, 2.3f), new Vector2(4.3f, 2.3f) }),
    };

    /// <summary>The rooms (a room can have more than one rectangle: her bedroom's alcove).</summary>
    public static readonly (int storey, string name, float x0, float y0, float x1, float y1)[] Rooms =
    {
        (0, "Front room", 2.45f, 9f, 8f, 14f),
        (0, "Dining room", 2.45f, 4.5f, 8f, 9f),
        (0, "Kitchen", 2.45f, 0f, 8f, 4.5f),
        (0, "Hall", 0f, 0f, 2.45f, 14f),
        (1, "Her bedroom", 2.45f, 9f, 8f, 14f),
        (1, "Photo room", 2.45f, 4.5f, 8f, 9f),
        (1, "Bath", 2.45f, 0f, 5f, 4.5f),
        (1, "Box room", 5f, 0f, 8f, 4.5f),
        (1, "Landing", 0f, 0f, 2.45f, 10.9f),
        (1, "Her bedroom", 0f, 10.9f, 2.45f, 14f),
    };

    /// <summary>Her walks (walks.py): the step of her night that sets her off, the flat legs (storey, floor height, points),
    /// metres on the flat, seconds on the stairs, seconds in all.</summary>
    public static readonly (string name, string step, (int storey, float floor, Vector2[] points)[] legs, float flat, float stairs, float seconds)[] HerWalks =
    {
        ("to the kettle", "Tea", new[] { (0, 0f, new[] { new Vector2(6.45f, 12.2f), new Vector2(4.525f, 8.175f), new Vector2(4.175f, 7.825f), new Vector2(3.825f, 7.275f), new Vector2(3.825f, 1.925f), new Vector2(4.2f, 1.05f) }) }, 11.9105f, 0f, 9.9254f),
        ("back with her tea, by her window", "Sit", new[] { (0, 0f, new[] { new Vector2(4.2f, 1.05f), new Vector2(3.825f, 2.125f), new Vector2(3.825f, 8.675f), new Vector2(5.775f, 10.725f), new Vector2(5.825f, 10.875f), new Vector2(5.825f, 12.275f), new Vector2(5.725f, 12.375f), new Vector2(5.625f, 12.525f), new Vector2(5.5f, 13.55f), new Vector2(5.625f, 12.525f), new Vector2(5.725f, 12.375f), new Vector2(5.825f, 12.275f), new Vector2(5.925f, 12.225f), new Vector2(6.45f, 12.2f) }) }, 15.4219f, 0f, 12.8516f),
        ("up to bed", "Bed", new[] { (0, 0f, new[] { new Vector2(6.45f, 12.2f), new Vector2(5.825f, 12.225f), new Vector2(5.625f, 12.425f), new Vector2(4.725f, 12.975f), new Vector2(3.575f, 12.975f), new Vector2(.55f, 10.9f) }), (1, 3.2f, new[] { new Vector2(.55f, 5f), new Vector2(1.225f, 5.125f), new Vector2(1.375f, 5.225f), new Vector2(1.475f, 5.375f), new Vector2(2.025f, 9.525f), new Vector2(2.725f, 10.225f), new Vector2(5.55f, 11.4f) }) }, 16.0643f, 7.0947f, 20.4815f),
        ("a glass of water, and back to bed", "Water", new[] { (1, 3.2f, new[] { new Vector2(5.55f, 11.4f), new Vector2(2.225f, 9.725f), new Vector2(2.025f, 9.525f), new Vector2(1.475f, 5.375f), new Vector2(1.375f, 5.225f), new Vector2(1.225f, 5.125f), new Vector2(.55f, 5f) }), (0, 0f, new[] { new Vector2(.55f, 10.9f), new Vector2(1.175f, 10.875f), new Vector2(1.325f, 10.775f), new Vector2(1.425f, 10.675f), new Vector2(1.475f, 10.475f), new Vector2(2.025f, 7.275f), new Vector2(3.325f, 5.475f), new Vector2(3.875f, 1.825f), new Vector2(4.2f, 1.05f), new Vector2(3.825f, 2.125f), new Vector2(3.075f, 5.475f), new Vector2(2.875f, 6.125f), new Vector2(2.025f, 7.275f), new Vector2(1.475f, 10.575f), new Vector2(1.375f, 10.725f), new Vector2(1.275f, 10.825f), new Vector2(1.075f, 10.875f), new Vector2(.55f, 10.9f) }), (1, 3.2f, new[] { new Vector2(.55f, 5f), new Vector2(1.225f, 5.125f), new Vector2(1.375f, 5.225f), new Vector2(1.475f, 5.375f), new Vector2(2.025f, 9.525f), new Vector2(2.725f, 10.225f), new Vector2(5.55f, 11.4f) }) }, 40.7549f, 14.1893f, 48.1517f),
        ("home on a Thursday, to the kettle", "ComeHome", new[] { (0, 0f, new[] { new Vector2(1.1f, 14.35f), new Vector2(2.075f, 6.925f), new Vector2(2.875f, 6.125f), new Vector2(3.275f, 4.575f), new Vector2(3.975f, 1.575f), new Vector2(4.2f, 1.05f) }) }, 13.8727f, 0f, 11.5606f),
        ("to bed on a Thursday", "Bed", new[] { (0, 0f, new[] { new Vector2(4.2f, 1.05f), new Vector2(3.825f, 2.125f), new Vector2(3.075f, 5.475f), new Vector2(2.875f, 6.125f), new Vector2(2.025f, 7.275f), new Vector2(1.475f, 10.575f), new Vector2(1.375f, 10.725f), new Vector2(1.275f, 10.825f), new Vector2(1.075f, 10.875f), new Vector2(.55f, 10.9f) }), (1, 3.2f, new[] { new Vector2(.55f, 5f), new Vector2(1.225f, 5.125f), new Vector2(1.375f, 5.225f), new Vector2(1.475f, 5.375f), new Vector2(2.025f, 9.525f), new Vector2(2.725f, 10.225f), new Vector2(5.55f, 11.4f) }) }, 20.3634f, 7.0947f, 24.0642f),
        ("the scare: out of bed to the half landing", "Scare", new[] { (1, 3.2f, new[] { new Vector2(5.55f, 11.4f), new Vector2(2.225f, 9.725f), new Vector2(2.025f, 9.525f), new Vector2(1.475f, 5.375f), new Vector2(1.375f, 5.225f), new Vector2(1.225f, 5.125f), new Vector2(.55f, 5f) }) }, 9.2392f, 3.2481f, 10.9475f),
    };
}
#endif
