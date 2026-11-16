// GRACE'S NEW HOUSE, THE PLAN AS DATA. Made by Tools/claude/grace_house/make_plan_cs.py from house.py and walks.py
// (2026-11-16): change the plan there and run it again, never this file by hand.
//
// Plan metres: x east from the inside of the west wall (0 to 8), y toward the street from the inside of the back wall
// (0 to 14). Storey 0 is the ground floor, 1 upstairs (its floor at Up). Exterior walls stand outside that footprint,
// interior walls on their middle lines. Read by the house's build and block-out (editor), by her ways round it
// (GraceHomeWays) and her map. No Unity types: Tests/GraceHomeRules compiles this file.
public static class GraceHomePlan
{
    public const float W = 8f, D = 14f, Hall = 2.45f, Stair = 1.1f;
    /// <summary>The ground floor's ceiling, the floor between, upstairs' ceiling, and upstairs' floor level (metres).</summary>
    public const float Ceil0 = 3f, Slab = .2f, Ceil1 = 2.8f, Up = 3.2f;
    public const float WallT = .12f, ExtT = .2f, DoorH0 = 2.4f, DoorH1 = 2.3f, Sill = .9f, WindowHead = 2.4f;
    /// <summary>The kitchen's wall cupboards, from and to (metres up), and her photos on the photo room's wall.</summary>
    public const float CupboardFrom = 1.5f, CupboardTo = 2.3f, PhotoFrom = 1.25f, PhotoTo = 1.75f;
    /// <summary>Her walking speed and her speed on the stairs (GraceAtHome's), her body's radius, and the margin her ways
    /// keep beyond it (the 5 cm grid's corners), as walks.py used them.</summary>
    public const float HerWalk = 1.2f, HerStairs = .85f, HerRadius = .3f, WayMargin = .04f;

    /// <summary>A wall: its storey; fixedY when it runs along x at y = at (else along y at x = at); from and to along it;
    /// its gaps: 'd' a doorway (frame and header, no leaf), 'p' pocket doors, 'r' her bedroom's doors (leaves she shuts),
    /// 'f' her front door (to the street), 'b' her back door, 'w' a window (sill and head), 'o' open to the ceiling.</summary>
    public static readonly (int storey, bool fixedY, float at, float from, float to, (float from, float to, char kind)[] gaps, bool exterior)[] Walls =
    {
        (0, true, 0f, 0f, 8f, new[] { (.45f, 1.55f, 'b'), (3.1f, 4.3f, 'w') }, true),
        (0, true, 14f, 0f, 8f, new[] { (.45f, 1.75f, 'f'), (4f, 7f, 'w') }, true),
        (0, false, 0f, 0f, 14f, new (float, float, char)[0], true),
        (0, false, 8f, 0f, 14f, new (float, float, char)[0], true),
        (0, false, 2.45f, 0f, 14f, new[] { (1f, 2.4f, 'd'), (6f, 7.4f, 'd'), (11.3f, 12.7f, 'd') }, false),
        (0, true, 9f, 2.45f, 8f, new[] { (3.6f, 6f, 'p') }, false),
        (0, true, 4.5f, 2.45f, 8f, new[] { (2.9f, 4.3f, 'd') }, false),
        (1, true, 0f, 0f, 8f, new[] { (.7f, 1.7f, 'w'), (3f, 4f, 'w'), (6.2f, 7.4f, 'w') }, true),
        (1, true, 14f, 0f, 8f, new[] { (4f, 7f, 'w') }, true),
        (1, false, 0f, 0f, 14f, new (float, float, char)[0], true),
        (1, false, 8f, 0f, 14f, new (float, float, char)[0], true),
        (1, false, 2.45f, 0f, 10.9f, new[] { (1.3f, 2.5f, 'd'), (6.2f, 7.4f, 'd'), (9.4f, 10.6f, 'r') }, false),
        (1, true, 10.9f, 0f, 2.45f, new (float, float, char)[0], false),
        (1, true, 9f, 2.45f, 8f, new[] { (6.5f, 7.7f, 'r') }, false),
        (1, true, 4.5f, 2.45f, 8f, new[] { (3.5f, 4.7f, 'd'), (5.7f, 6.9f, 'd') }, false),
        (1, false, 5f, 0f, 4.5f, new[] { (1.7f, 2.9f, 'd') }, false),
    };

    /// <summary>Furniture: its storey, its name, its footprint, its height; kind: cover (0.9 to 1 m, hides a crouched Ace),
    /// tall (blocks her view), seat (hers), furn, tv.</summary>
    public static readonly (int storey, string name, float x0, float y0, float x1, float y1, float height, string kind)[] Furniture =
    {
        (0, "TV cabinet", 7.46f, 10.98f, 7.95f, 12.03f, .5f, "furn"),
        (0, "TV", 7.42f, 11.2f, 7.95f, 11.82f, 1.31f, "tv"),
        (0, "her armchair", 6f, 12.6f, 6.9f, 13.5f, 1.02f, "seat"),
        (0, "the sofa", 3.75f, 10.4f, 4.65f, 12.6f, .95f, "cover"),
        (0, "coffee table", 5f, 11f, 5.55f, 11.95f, .42f, "furn"),
        (0, "bookcase", 6.3f, 9.1f, 7.85f, 9.5f, 2f, "tall"),
        (0, "dining table", 4.3f, 5.9f, 6.3f, 6.9f, .75f, "furn"),
        (0, "chair", 4.5f, 5.35f, 4.95f, 5.8f, .95f, "furn"),
        (0, "chair", 5.08f, 5.35f, 5.53f, 5.8f, .95f, "furn"),
        (0, "chair", 5.66f, 5.35f, 6.11f, 5.8f, .95f, "furn"),
        (0, "chair", 4.5f, 7f, 4.95f, 7.45f, .95f, "furn"),
        (0, "chair", 5.08f, 7f, 5.53f, 7.45f, .95f, "furn"),
        (0, "chair", 5.66f, 7f, 6.11f, 7.45f, .95f, "furn"),
        (0, "sideboard", 7.44f, 5.31f, 7.95f, 8.09f, .87f, "cover"),
        (0, "counter", 2.55f, .1f, 7.3f, .7f, .92f, "furn"),
        (0, "fridge", 7.33f, .12f, 7.95f, .81f, 1.62f, "tall"),
        (0, "the island", 4.2f, 2.2f, 6.4f, 3.2f, .95f, "cover"),
        (0, "stool", 4.55f, 3.4f, 4.9f, 3.75f, .65f, "furn"),
        (0, "stool", 5.15f, 3.4f, 5.5f, 3.75f, .65f, "furn"),
        (0, "stool", 5.75f, 3.4f, 6.1f, 3.75f, .65f, "furn"),
        (0, "coat stand", 2f, 13.45f, 2.35f, 13.8f, 1.8f, "furn"),
        (0, "pocket door leaf", 3.6f, 8.94f, 3.9f, 9.06f, 2.4f, "furn"),
        (0, "pocket door leaf", 5.7f, 8.94f, 6f, 9.06f, 2.4f, "furn"),
        (1, "bed", 4f, 9.18f, 5.6f, 11.18f, .55f, "furn"),
        (1, "headboard", 4f, 9.06f, 5.6f, 9.18f, 1.1f, "furn"),
        (1, "her bedside table", 3.45f, 9.08f, 3.9f, 9.53f, .6f, "furn"),
        (1, "bedside table", 5.7f, 9.08f, 6.15f, 9.53f, .6f, "furn"),
        (1, "blanket chest", 4.2f, 11.25f, 5.4f, 11.7f, .5f, "furn"),
        (1, "wardrobe", .15f, 11.5f, .79f, 13.48f, 1.98f, "tall"),
        (1, "dressing table", 7.4f, 11.2f, 7.95f, 12.3f, .76f, "furn"),
        (1, "bedroom armchair", 6.9f, 12.7f, 7.75f, 13.6f, 1.02f, "cover"),
        (1, "bureau", 7.19f, 5.5f, 7.95f, 6.7f, 1f, "cover"),
        (1, "reading chair", 2.7f, 7.9f, 3.6f, 8.8f, 1.02f, "furn"),
        (1, "bath", 2.6f, .2f, 4.2f, .95f, .6f, "furn"),
        (1, "basin", 4.3f, .15f, 4.85f, .6f, .85f, "furn"),
        (1, "WC", 2.65f, 3.8f, 3.05f, 4.44f, .75f, "furn"),
        (1, "boxes", 5.3f, .2f, 6.5f, 1.4f, .9f, "cover"),
        (1, "boxes", 6.7f, .2f, 7.85f, 1f, 1.15f, "cover"),
        (1, "boxes", 7f, 3f, 7.85f, 3.9f, .9f, "cover"),
    };

    public static readonly (float x0, float y0, float x1, float y1, bool cups)[] Cupboards =
    {
        (5.1f, .1f, 5.8f, .45f, false),
        (5.8f, .1f, 6.5f, .45f, true),
        (6.5f, .1f, 7.2f, .45f, false),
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
        (0, "11:49 the kettle", 4.7f, 1.15f, -90f),
        (0, "12:04 her window", 5.5f, 13.55f, 90f),
        (0, "the scare", .55f, 5.75f, 90f),
        (1, "1:18 bed, her lamp on", 4.8f, 9.6f, 90f),
    };

    /// <summary>Where her walks start and end (standing, clear of the furniture).</summary>
    public static readonly (string name, int storey, float x, float y)[] Stations =
    {
        ("armchair", 0, 6.45f, 12.2f),
        ("kettle", 0, 4.7f, 1.15f),
        ("sink", 0, 3.7f, 1.15f),
        ("window", 0, 5.5f, 13.55f),
        ("bed", 1, 3.6f, 10.4f),
        ("front door", 0, 1.1f, 14.35f),
        ("inside the front door", 0, 1.1f, 13.6f),
        ("stair foot", 0, .55f, 10.9f),
        ("stair top", 1, .55f, 5f),
    };

    /// <summary>Ace's ways round her (the plan's green arrows).</summary>
    public static readonly (int storey, string name, (float x, float y)[] points)[] AceWays =
    {
        (0, "the hall to the cups", new[] { (1.1f, 14.6f), (1.1f, 13.4f), (1.75f, 12.8f), (1.75f, 1.7f), (3f, 1.7f), (5.4f, 1.35f) }),
        (0, "the front room loop", new[] { (1.75f, 12f), (3.12f, 12f), (3.12f, 9.7f), (4.8f, 9.7f), (4.8f, 8.3f), (3.2f, 8.3f), (3.2f, 6.7f), (1.75f, 6.7f) }),
        (0, "the kitchen loop", new[] { (1.75f, 6.7f), (3.2f, 6.7f), (3.6f, 5.4f), (3.6f, 4.5f), (3.4f, 2.6f), (3f, 1.7f), (1.75f, 1.7f) }),
        (1, "the bedroom loop", new[] { (1.75f, 9.6f), (1.75f, 10f), (3f, 10f), (3.3f, 12.3f), (6.3f, 12.3f), (6.95f, 10.5f), (7.1f, 9f), (6.8f, 7.6f), (2.45f, 6.8f), (1.75f, 6.8f) }),
        (1, "the back loop", new[] { (1.75f, 6f), (1.75f, 1.9f), (3.4f, 1.9f), (4.1f, 3.4f), (4.1f, 5.2f), (6.3f, 5.2f), (6.3f, 3.6f), (5.5f, 2.3f), (4.3f, 2.3f) }),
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

    /// <summary>The house's lights: storey, name, where, height above that floor, kind, room.</summary>
    public static readonly (int storey, string name, float x, float y, float height, string kind, string room)[] Lamps =
    {
        (0, "her standard lamp", 7.45f, 13.55f, 1.55f, "standard", "Front room"),
        (0, "the TV", 7.25f, 11.5f, 1f, "tv", "Front room"),
        (0, "the hall light", 1.75f, 12.4f, 2.65f, "pendant", "Hall"),
        (0, "the back hall light", 1.75f, 2.6f, 2.65f, "pendant", "Hall"),
        (0, "the dining room light", 5.3f, 6.4f, 2.25f, "pendant", "Dining room"),
        (0, "the kitchen light", 5f, 2.4f, 2.95f, "ceiling", "Kitchen"),
        (0, "under the cupboards", 6.15f, .4f, 1.47f, "strip", "Kitchen"),
        (1, "the landing light", 1.2f, 4.6f, 2.55f, "landing", "Landing"),
        (1, "her bedside lamp", 3.67f, 9.3f, .95f, "bedside", "Her bedroom"),
        (1, "the bedroom light", 5.2f, 11.6f, 2.55f, "pendant", "Her bedroom"),
        (1, "her desk lamp", 7.7f, 6.45f, 1.35f, "desk", "Photo room"),
        (1, "the bath light", 3.7f, 2.2f, 2.75f, "ceiling", "Bath"),
        (1, "the box room bulb", 6.5f, 2.2f, 2.45f, "ceiling", "Box room"),
    };

    /// <summary>Each room's floor and walls (art keys).</summary>
    public static readonly (string room, string floor, string walls)[] Finishes =
    {
        ("Hall", "boards", "cream"),
        ("Front room", "boards", "sage paper"),
        ("Dining room", "boards", "oxblood paper"),
        ("Kitchen", "check tiles", "butter"),
        ("Landing", "boards", "cream"),
        ("Her bedroom", "carpet", "blue paper"),
        ("Photo room", "boards", "ochre"),
        ("Bath", "white tiles", "mint tiles"),
        ("Box room", "bare boards", "grey"),
    };

    /// <summary>Her walks (walks.py, for the checks to compare against): the step of her night that sets her off, the flat
    /// legs (storey, floor height, points), metres on the flat, seconds on the stairs, seconds in all.</summary>
    public static readonly (string name, string step, (int storey, float floor, (float x, float y)[] points)[] legs, float flat, float stairs, float seconds)[] HerWalks =
    {
        ("to the kettle", "Tea", new[] { (0, 0f, new[] { (6.45f, 12.2f), (4.625f, 8.075f), (4.175f, 7.625f), (3.925f, 6.975f), (3.825f, 2.125f), (3.925f, 1.975f), (4.7f, 1.15f) }) }, 12.0067f, 0f, 10.0056f),
        ("back with her tea, by her window", "Sit", new[] { (0, 0f, new[] { (4.7f, 1.15f), (3.875f, 2.025f), (3.825f, 2.125f), (3.925f, 7.025f), (5.375f, 10.325f), (5.875f, 10.825f), (5.925f, 10.975f), (5.925f, 12.175f), (5.725f, 12.375f), (5.575f, 12.625f), (5.5f, 13.55f), (5.625f, 12.525f), (5.725f, 12.375f), (5.825f, 12.275f), (5.925f, 12.225f), (6.45f, 12.2f) }) }, 15.3793f, 0f, 12.8161f),
        ("up to bed", "Bed", new[] { (0, 0f, new[] { (6.45f, 12.2f), (5.675f, 12.275f), (4.825f, 12.925f), (4.675f, 12.975f), (3.575f, 12.975f), (.55f, 10.9f) }), (1, 3.2f, new[] { (.55f, 5f), (1.225f, 5.125f), (1.375f, 5.225f), (1.475f, 5.375f), (2.025f, 9.525f), (2.725f, 10.225f), (3.6f, 10.4f) }) }, 13.8907f, 7.6363f, 19.2119f),
        ("a glass of water, and back to bed", "Water", new[] { (1, 3.2f, new[] { (3.6f, 10.4f), (2.225f, 9.725f), (2.025f, 9.525f), (1.475f, 5.375f), (1.375f, 5.225f), (1.225f, 5.125f), (.55f, 5f) }), (0, 0f, new[] { (.55f, 10.9f), (1.175f, 10.875f), (1.325f, 10.775f), (1.425f, 10.675f), (1.475f, 10.475f), (2.025f, 7.275f), (3.325f, 5.475f), (3.7f, 1.15f), (3.175f, 5.225f), (2.875f, 6.125f), (2.025f, 7.275f), (1.475f, 10.575f), (1.375f, 10.725f), (1.275f, 10.825f), (1.075f, 10.875f), (.55f, 10.9f) }), (1, 3.2f, new[] { (.55f, 5f), (1.225f, 5.125f), (1.375f, 5.225f), (1.475f, 5.375f), (2.025f, 9.525f), (2.725f, 10.225f), (3.6f, 10.4f) }) }, 36.0117f, 15.2727f, 45.2825f),
        ("home on a Thursday, to the kettle", "ComeHome", new[] { (0, 0f, new[] { (1.1f, 13.6f), (2.075f, 6.925f), (2.875f, 6.125f), (3.825f, 2.375f), (3.825f, 2.125f), (3.925f, 1.975f), (4.7f, 1.15f) }) }, 13.3079f, 0f, 11.0899f),
        ("to bed on a Thursday", "Bed", new[] { (0, 0f, new[] { (4.7f, 1.15f), (3.875f, 2.025f), (3.825f, 2.125f), (3.075f, 5.475f), (2.875f, 6.125f), (2.025f, 7.275f), (1.475f, 10.575f), (1.375f, 10.725f), (1.275f, 10.825f), (1.075f, 10.875f), (.55f, 10.9f) }), (1, 3.2f, new[] { (.55f, 5f), (1.225f, 5.125f), (1.375f, 5.225f), (1.475f, 5.375f), (2.025f, 9.525f), (2.725f, 10.225f), (3.6f, 10.4f) }) }, 18.372f, 7.6363f, 22.9463f),
        ("the scare: out of bed to two treads down her stairs", "Scare", new[] { (1, 3.2f, new[] { (3.6f, 10.4f), (2.225f, 9.725f), (2.025f, 9.525f), (1.475f, 5.375f), (1.375f, 5.225f), (1.225f, 5.125f), (.55f, 5f) }) }, 7.0479f, .9301f, 6.8034f),
    };
}
