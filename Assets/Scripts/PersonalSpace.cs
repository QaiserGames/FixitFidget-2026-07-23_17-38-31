using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// Keeps café NPCs from walking into one another's bodies - or into Ace's.
///
/// WHY
/// Navigation avoidance (the NavMeshAgent's own) steers people round each
/// other, but it is advice, not a wall: two people heading for neighbouring
/// chairs, a queue that shuffles forward, or a customer who has been stuck
/// long enough to "push through" can still end up standing inside each other,
/// which reads as two bodies merging into one.
///
/// WHAT IT DOES
/// After everything else has moved the NPC this frame, it checks the other
/// NPCs on their feet. When two bodies overlap it slides this one apart along
/// the navigation mesh (never through a wall or a counter), a little per frame
/// so it reads as a sidestep rather than a snap:
///  * a walker bumping into someone standing still does all of the giving way;
///  * two walkers share it;
///  * two people standing still are left alone - they are on spots the café
///    placed them on (queue slots, waiting spots), and shoving them off those
///    would break the brains' bookkeeping.
/// Seated NPCs are skipped (the chair owns their body), and nothing here
/// changes where anyone is going. Visitors walking in from outside (NpcJourney)
/// count as bodies too: a café NPC on the move slides clear of them.
///
/// ACE (pass 2). The NPC bodies no longer collide with the player's
/// CharacterController (they are on the NPC layer, which the Player layer
/// ignores), so a crowd can never push him about. In return the NPC does all
/// of the giving way: a body that touches Ace slips SIDEWAYS past him (across
/// its own direction of travel, like water round a rock) rather than bouncing
/// straight back, and a body standing still steps aside when he walks into it.
/// The push is capped per frame and clamped to the NavMesh, so nobody is
/// pushed through a wall; in a doorway too narrow to pass, the body brushes
/// through him for a moment instead of jamming for ever.
///
/// ACE SLIDES ROUND PEOPLE STANDING STILL (his playtest of 6 Nov 2026, M63:
/// "I was able to just push a customer. They were waiting in line and I just
/// pushed her."; his fix 3.8). Pass 2's standing give-way stepped a queuer
/// parked at her slot straight back at up to 0.9 m/s, and she stayed wherever
/// Ace walked her. Now a body standing still is a post he walks round: once a
/// frame, after he has walked (PlayerMovement's Update) and before any camera
/// reads where he is (CafeViewMode places the first-person eye in its
/// LateUpdate), Ace is moved out of the room of each standing body he walked
/// into, the way he came, through his own controller (so never into a wall or
/// the counter). Straight at her he stops a body's width away; at an angle he
/// glides round her, as along a wall. She keeps her place. Walkers still slip
/// sideways past him, as above. Two cases keep the old give-way: Ace standing
/// still himself (a body that stops on him, a lab putting him beside her: he
/// is never shoved while he stands), and a squeeze he can't be moved out of (a
/// wall at his back, or two bodies either side closer than his width): after
/// SqueezeSeconds the bodies step aside as before, so nobody jams for ever in
/// a doorway. A parked body moved off its spot that way walks back onto it once
/// he's clear (NpcLocomotion.ParkedAt), so the queue keeps its place and look.
/// The one cost: his controller's velocity, for the frames he slides, is the
/// slide's (the street's walkers read it to steer round him).
///
/// THE NAVIGATION'S OWN SHOVE (the stations lab on his Mac, 7 Nov 2026: Ali at
/// the queue's head moved 265 cm head on and 68 cm at 45°, and Ace "slid round
/// her 0 frame(s)"; overhead, Mansoor 351 cm and 99 cm). The slide above never
/// ran, because something else moved her first: Ace is also a non-carving
/// NavMeshObstacle (Café life pass 2: a 0.4 m capsule, so walkers steer round
/// him), and the navigation "collides" an agent with an obstacle by moving the
/// AGENT out of it (Unity: agents "collide with the NavMesh Obstacle"; its own
/// expected result, agents "get quickly pushed out of them"), whatever her
/// avoidance priority (Park's 0 holds against other agents, not obstacles).
/// Its reach, his 0.4 and her agent's 0.35 (0.385 scaled with her 1.1), is
/// 0.75-0.79 m: wider than her room and his (0.65). And the agents move early
/// in the frame (PreUpdate.AIUpdate), out of the obstacle where the last
/// frame's Update left him; so each frame she was shoved out to that reach,
/// then he walked 0.08 m nearer (5 m/s at 60 fps), and this solve, after his
/// walk, found him 0.67-0.75 m away (the lab's own numbers), outside her room:
/// nothing to do, and she went ahead of him like a box being pushed for as
/// long as he walked (my model of the solve had no navigation in it). So
/// while a body standing still is within the obstacle's reach of him (and
/// ObstacleOutWithin), his obstacle is out of the navigation (switched
/// off, as NpcJourney switches a visitor's), decided after the solve and again
/// in LateUpdate (after any coroutine moved him) and so before the agents next
/// move. It is back once he's ObstacleBackBeyond clear of every one, and when
/// the last body goes. Meanwhile the walkers near him don't steer round him
/// ahead of time; they slip sideways past him when they touch him, as above.
/// Two guards came with it, from the model with the navigation and the lab's
/// own frames in it: a long frame (a hitch, a lab's photo: up to 1.7 m at 5 m/s
/// and Unity's 1/3 s cap) can't carry him past her middle, where the push out
/// of her room would finish the step through her (he stops where his walk met
/// her room); and when a wall or the counter beside him takes part of that push
/// (his controller slides along it), the rest goes along the wall, out of her
/// room, so the counter at his side isn't taken for a squeeze, nor slid along
/// into the gap between her and it.
/// </summary>
[DisallowMultipleComponent]
[DefaultExecutionOrder(80)] // after the brains, NpcSeating (60) and Ace's walk (0) have moved the bodies; before every LateUpdate
public sealed class PersonalSpace : MonoBehaviour
{
    /// <summary>6 Nov 2026 (3.8): Ace counts as walking into someone above this commanded speed (m/s); below it he's standing.</summary>
    public const float AceWalking = .15f;
    /// <summary>
    /// 6 Nov 2026 (3.8): seconds Ace may stay inside a standing body's room though moved out of it every frame (a wall at his back,
    /// a body either side) before the bodies step aside for him as before: a squeeze never jams anyone for ever.
    /// </summary>
    public const float SqueezeSeconds = .35f;
    /// <summary>Overlap left after the push (metres) that counts as a squeeze.</summary>
    const float SqueezeSlack = .03f;
    /// <summary>6 Nov 2026 (3.8): a parked body moved this far off its spot (m) walks back at BackToItsSpot (m/s) once Ace is ClearOfAce (m) past its room.</summary>
    public const float OffItsSpot = .04f, BackToItsSpot = .45f, ClearOfAce = .3f;
    /// <summary>
    /// 7 Nov 2026 (3.8): Ace's NavMeshObstacle goes out of the navigation once he is within its reach of a body standing still and this
    /// much more (m), and comes back once he is ObstacleBackBeyond past it from every one (m). The margin is for the reach as worked out
    /// here against the navigation's own; the two differ so it doesn't flick on and off at the edge.
    /// </summary>
    public const float ObstacleOutWithin = .3f, ObstacleBackBeyond = .5f;
    /// <summary>Left inside a standing body's room after the push out of it (m), a wall beside him having taken part of the push: the rest goes along the wall.</summary>
    const float WallSlack = .005f;

    [Tooltip("Radius of the visible body, metres. Two NPCs are kept at least the sum of their radii apart.")]
    [SerializeField, Range(.15f, .6f)] private float bodyRadius = .28f;
    [Tooltip("Fastest the body is slid apart, metres per second.")]
    [SerializeField, Range(.2f, 4f)] private float maxSlideSpeed = 1.6f;
    [Tooltip("An NPC that wants to move slower than this (metres per second) counts as standing still.")]
    [SerializeField, Range(.02f, .5f)] private float stillSpeed = .12f;
    [Tooltip("Radius kept clear round the player's body, metres, at most (his controller was 0.5; since playtest 3 it is 0.35, and that is used when it's smaller: a little overlap while brushing past is fine).")]
    [SerializeField, Range(.2f, .8f)] private float playerRadius = .45f;
    [Tooltip("Fastest an NPC standing still steps aside for the player, metres per second.")]
    [SerializeField, Range(.2f, 3f)] private float stillGiveWaySpeed = .9f;

    private static readonly List<PersonalSpace> active = new();
    private static Transform player;
    private static float playerSearchedAt = -10f;
    // 6 Nov 2026 (3.8): Ace's controller and legs, and the frame he was last moved round the bodies standing still.
    private static CharacterController aceBody;
    private static PlayerMovement aceLegs;
    private static int aceSolvedFrame = -1;
    // 7 Nov 2026 (3.8): Ace's navigation obstacle, whether it is out because of a body standing still (this class switched it off), and
    // the frame LateUpdate last decided it.
    private static NavMeshObstacle aceObstacle;
    private static bool aceObstacleOut;
    private static int aceObstacleLateFrame = -1;

    private NavMeshAgent agent;
    private NpcSeating seating;
    private NpcLocomotion locomotion;
    // 6 Nov 2026 (3.8), this frame: Ace was moved round this body (slidRound), or it steps aside for him (yieldsToAce: he's
    // standing still, or squeezed for SqueezeSeconds); and how long he has been squeezed against it.
    private bool slidRound, yieldsToAce;
    private float squeezed;

    /// <summary>Room this person keeps beyond the body itself (a movement profile's personal space), metres.</summary>
    public float ExtraRadius { get; set; }
    public float BodyRadius => bodyRadius + ExtraRadius;
    /// <summary>Metres this body has been moved out of the player's way since it was enabled (for checks and traces).</summary>
    public float GaveWayToPlayer { get; private set; }
    /// <summary>6 Nov 2026 (3.8): how near Ace's middle comes to this body's while it stands still (metres): its room and his.</summary>
    public float RoomForAce => BodyRadius + Mathf.Min(playerRadius, PlayerMovement.CapsuleRadius);
    /// <summary>6 Nov 2026 (3.8): frames Ace was moved round someone standing still, this Play session (labs and traces).</summary>
    public static int AceSlidFrames { get; private set; }
    /// <summary>6 Nov 2026 (3.8): squeezes this Play session (a standing body stepped aside for Ace after all: no way round).</summary>
    public static int Squeezes { get; private set; }
    /// <summary>7 Nov 2026 (3.8): Ace's NavMeshObstacle is in the navigation right now (it moves agents out of its reach); false without one.</summary>
    public static bool AceInNavigation => aceObstacle != null && aceObstacle.isActiveAndEnabled;
    /// <summary>7 Nov 2026 (3.8): frames Ace's obstacle was out of the navigation for a body standing still, this Play session (labs).</summary>
    public static int AceObstacleOutFrames { get; private set; }
    /// <summary>7 Nov 2026 (3.8): long frames whose walk would have carried Ace past a standing body's middle, stopped at her room instead.</summary>
    public static int LongStepsStopped { get; private set; }
    /// <summary>
    /// 7 Nov 2026 (3.8): this body's agent radius as the navigation uses it (metres): scaled with the body (the customers are 1.1),
    /// by the wider of its two floor axes. 0 without an agent.
    /// </summary>
    public float NavigationRadius
    {
        get
        {
            if (agent == null) return 0f;
            Vector3 s = transform.lossyScale;
            return agent.radius * Mathf.Max(Mathf.Abs(s.x), Mathf.Abs(s.z));
        }
    }

    /// <summary>
    /// 7 Nov 2026 (3.8): how far across the floor a NavMeshObstacle reaches from its middle as the navigation uses it (metres): a
    /// capsule's radius, a box's half diagonal (whichever way it's turned), scaled with its object. 0 without one.
    /// </summary>
    public static float ObstacleRadius(NavMeshObstacle obstacle)
    {
        if (obstacle == null) return 0f;
        Vector3 s = obstacle.transform.lossyScale;
        float across = Mathf.Max(Mathf.Abs(s.x), Mathf.Abs(s.z));
        if (obstacle.shape == NavMeshObstacleShape.Capsule) return obstacle.radius * across;
        Vector3 size = obstacle.size;
        return .5f * across * Mathf.Sqrt(size.x * size.x + size.z * size.z);
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        active.Clear();
        player = null;
        playerSearchedAt = -10f;
        aceBody = null;
        aceLegs = null;
        aceSolvedFrame = -1;
        aceLastFrame = -10;
        posts.Clear();
        AceSlidFrames = Squeezes = 0;
        aceObstacle = null;
        aceObstacleOut = false;
        aceObstacleLateFrame = -1;
        AceObstacleOutFrames = LongStepsStopped = 0;
    }

    private void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        seating = GetComponent<NpcSeating>();
        locomotion = GetComponent<NpcLocomotion>();
    }

    private void OnEnable() { active.Add(this); GaveWayToPlayer = 0f; squeezed = 0f; slidRound = yieldsToAce = false; }
    private void OnDisable()
    {
        active.Remove(this);
        // 7 Nov 2026 (3.8): the last body gone (the day over, the scene closing): Ace's obstacle back as the scene has it.
        if (active.Count == 0) PutAceObstacleBack();
    }

    // On its feet and moving under navigation (not sitting, not parked by a chair).
    private bool OnItsFeet =>
        agent != null && agent.isActiveAndEnabled && agent.isOnNavMesh && agent.updatePosition
        && (seating == null || !seating.Busy);

    // Standing still = not trying to go anywhere. Judged by where the agent WANTS
    // to go, so two walkers that have ground to a halt against each other still
    // count as walkers and get separated.
    private bool IsStill =>
        agent == null || agent.isStopped || !agent.hasPath
        || agent.desiredVelocity.sqrMagnitude < stillSpeed * stillSpeed;

    private static Transform Player
    {
        get
        {
            if (player == null && Time.time - playerSearchedAt > 2f)
            {
                playerSearchedAt = Time.time;
                PlayerMovement found = FindAnyObjectByType<PlayerMovement>();
                player = found != null ? found.transform : null;
            }
            return player;
        }
    }

    // 6 Nov 2026 (3.8): once a frame (the first body to update does it for all), after Ace has walked and before any camera reads
    // where he is: Ace round the bodies standing still he walked into (the header).
    private void Update()
    {
        if (aceSolvedFrame == Time.frameCount) return;
        aceSolvedFrame = Time.frameCount;
        SlideAceRound();
    }

    // The bodies standing still near Ace this frame (reused: nothing allocates a frame), and where the solve left him last frame.
    private static readonly List<PersonalSpace> posts = new();
    private static Vector3 aceLast;
    private static int aceLastFrame = -10;
    /// <summary>Passes of the solve: two bodies closer than Ace's width make one wall (one pass let him half-slip between them).</summary>
    private const int SolvePasses = 3;
    /// <summary>Within this outside a body's room (m) counts as touching it, for a squeeze between two.</summary>
    private const float TouchSlack = .02f;

    private static void SlideAceRound()
    {
        Transform ace = Player;
        if (ace == null) return;
        if (aceBody == null || aceBody.transform != ace)
        {
            aceBody = ace.GetComponent<CharacterController>();
            aceLegs = ace.GetComponent<PlayerMovement>();
            NavMeshObstacle obstacle = ace.GetComponent<NavMeshObstacle>();
            if (obstacle != aceObstacle) { PutAceObstacleBack(); aceObstacle = obstacle; }
        }
        float dt = Time.deltaTime;
        Vector3 walk = aceLegs != null ? aceLegs.CommandedVelocity : Vector3.zero;
        walk.y = 0f;
        bool walking = walk.sqrMagnitude > AceWalking * AceWalking && aceBody != null && aceBody.enabled && dt > 0f;
        Vector3 at = ace.position;
        // 7 Nov 2026: this frame's walk, from where the solve left him last frame, when the move was his walk (not a lab or a station
        // putting him somewhere): a long frame carries him far at once (the header), and the walk is what's checked against her room.
        Vector3 from = aceLast;
        bool haveFrom = walking && aceLastFrame == Time.frameCount - 1;
        float stepLength = haveFrom ? Flat(at - from).magnitude : 0f;
        if (stepLength > walk.magnitude * dt + .05f) { haveFrom = false; stepLength = 0f; }
        posts.Clear();
        for (int i = 0; i < active.Count; i++)
        {
            PersonalSpace s = active[i];
            if (s == null) continue;
            s.slidRound = s.yieldsToAce = false;
            if (!s.OnItsFeet || !s.IsStill) { s.squeezed = 0f; continue; }
            Vector3 away = at - s.transform.position;
            if (Mathf.Abs(away.y) > 1.6f) { s.squeezed = 0f; continue; }
            away.y = 0f;
            float apart = away.magnitude, room = s.RoomForAce;
            // Squeezed against her long enough: she steps aside as before (LateUpdate) until he's clear of her, so he passes in one go.
            if (s.squeezed >= SqueezeSeconds)
            {
                if (apart < room + ClearOfAce) { s.yieldsToAce = true; continue; }
                s.squeezed = 0f;
            }
            if (apart >= room + .5f + stepLength) { s.squeezed = 0f; continue; }   // too far to touch this frame (a long one: its walk too)
            // Ace standing still himself (she stopped on him, a lab put him beside her): she steps aside, as before.
            if (apart < room && !walking) { s.yieldsToAce = true; continue; }
            if (walking) posts.Add(s);
        }
        if (posts.Count > 0)
        {
            // Where he'd stand outside every post's room, each pushed out of in turn (a few passes: two close bodies are one wall),
            // the way he came (exactly on top of one: back along his own walk).
            Vector3 p = at;
            bool touched = false;
            // 7 Nov 2026: a long frame whose walk went on past a body's middle (in at one side of her room, on beyond her), which the
            // push below would finish the wrong way, through her: he stops where his walk met her room, and slides on next frame.
            if (haveFrom && stepLength > 1e-4f)
            {
                float firstMet = 1f;
                PersonalSpace metFirst = null;
                foreach (PersonalSpace s in posts)
                {
                    float met = WhereWalkMet(from, at, s.transform.position, s.RoomForAce);
                    if (met < firstMet) { firstMet = met; metFirst = s; }
                }
                if (metFirst != null)
                {
                    p = Vector3.Lerp(from, at, firstMet);
                    p.y = at.y;
                    metFirst.slidRound = touched = true;
                    LongStepsStopped++;
                }
            }
            for (int pass = 0; pass < SolvePasses; pass++)
            {
                bool any = false;
                foreach (PersonalSpace s in posts)
                {
                    Vector3 away = p - s.transform.position;
                    away.y = 0f;
                    float apart = away.magnitude, room = s.RoomForAce;
                    if (apart >= room) continue;
                    p += (apart > 1e-3f ? away / apart : -walk.normalized) * (room - apart);
                    s.slidRound = any = touched = true;
                }
                if (!any) break;
            }
            if (touched)
            {
                // At his own pace and a little more (a body that stopped on top of him eases him off it rather than throwing him),
                // through his own controller, so a wall or the counter stops him and nothing passes through them; a hair down keeps
                // him on the floor as his walk left him (its SimpleMove), so his controller still reads grounded.
                Vector3 step = p - at;
                step.y = 0f;
                float most = (walk.magnitude + .5f) * dt + .01f;
                Vector3 asked = Vector3.ClampMagnitude(step, most), before = ace.position;
                CollisionFlags hit = aceBody.Move(asked + Vector3.down * .002f);
                // 7 Nov 2026: a wall or the counter beside him took part of that (Sides: his controller slid along it) and left him
                // inside her room. What the wall took is its way in, so the rest of the push goes along the wall, out of her room, at
                // the same pace: never back the way he came, which from in front of her, against the counter, goes through her. A
                // corner (no way along) is left to the squeeze below. Without a wall nothing more: a body that stopped on top of him
                // still only eases him off.
                if ((hit & CollisionFlags.Sides) != 0)
                {
                    Vector3 lost = asked - Flat(ace.position - before);
                    if (lost.sqrMagnitude > 1e-6f)
                    {
                        float clear = AlongWallOut(Flat(ace.position), lost.normalized, out Vector3 way);
                        if (clear > 0f) aceBody.Move(way * Mathf.Min(clear, most) + Vector3.down * .002f);
                    }
                }
                AceSlidFrames++;
            }
        }
        // A squeeze: he's blocked (moved under a third of his walk since last frame) and held, by two bodies at once (a gap narrower
        // than he is) or inside one still (a wall at his back). Sliding round one body, or along a line of them, never counts.
        Vector3 now = ace.position;
        bool blocked = walking && aceLastFrame == Time.frameCount - 1 && Flat(now - aceLast).magnitude < .3f * walk.magnitude * dt;
        int touching = 0;
        foreach (PersonalSpace s in posts)
            if (s.slidRound && s.RoomForAce - Flat(now - s.transform.position).magnitude > -TouchSlack) touching++;
        foreach (PersonalSpace s in posts)
        {
            if (!s.slidRound) { s.squeezed = 0f; continue; }
            float inside = s.RoomForAce - Flat(now - s.transform.position).magnitude;
            if (blocked && (inside > SqueezeSlack || touching >= 2 && inside > -TouchSlack))
            {
                float before = s.squeezed;
                s.squeezed += dt;
                if (before < SqueezeSeconds && s.squeezed >= SqueezeSeconds) Squeezes++;
            }
            else s.squeezed = 0f;
        }
        aceLast = now;
        aceLastFrame = Time.frameCount;
        // 7 Nov 2026 (3.8): his navigation obstacle out while a body standing still is within its reach of him (the header).
        KeepObstacleOffStanding(now);
        if (aceObstacleOut) AceObstacleOutFrames++;
    }

    // 7 Nov 2026: the share of this frame's walk (from -> to) at which it met a body's room, when it went on past her middle (in at one
    // side, on beyond her: the angle at her middle between where he was and where he is wider than a right angle); 1 when it didn't (it
    // stopped short of her middle, it passed wide of her room, or it began well inside her room: a squeeze, a lab putting him there).
    // Pressed against her he begins each frame on her room's edge, where the last push left him, or a rounding inside it: that counts
    // as on it (0: he stays where he was). A step from her edge has to be longer than her room (0.65 m: a frame over 0.13 s at 5 m/s)
    // to turn 90 degrees round her middle (a 60 fps one turns about 7), so this is only ever a long frame.
    private static float WhereWalkMet(Vector3 from, Vector3 to, Vector3 her, float room)
    {
        Vector3 f = Flat(from - her), e = Flat(to - her), d = Flat(to - from);
        float dd = d.sqrMagnitude, ff = f.sqrMagnitude, edge = room - .02f;
        if (dd < 1e-8f || ff < edge * edge || Vector3.Dot(f, e) >= 0f) return 1f;
        if (ff <= room * room) return 0f;
        float b = Vector3.Dot(f, d), disc = b * b - dd * (ff - room * room);
        if (disc < 0f) return 1f;
        float t = (-b - Mathf.Sqrt(disc)) / dd;
        return t >= 0f && t < 1f ? t : 1f;
    }

    // 7 Nov 2026: Ace (at, flat) still inside the room of a body he was slid round this frame by more than WallSlack, a wall having
    // taken part of the push (wallIn: flat, unit, the way into the wall): the way out of the deepest such room along the wall (her
    // room's push less the wall's part), and how far along it he's out; 0 when he's out of them all, or the push was straight into
    // the wall (a corner: no way along it).
    private static float AlongWallOut(Vector3 at, Vector3 wallIn, out Vector3 way)
    {
        way = Vector3.zero;
        PersonalSpace deepest = null;
        float deepestInside = WallSlack;
        foreach (PersonalSpace s in posts)
        {
            if (!s.slidRound) continue;
            float inside = s.RoomForAce - (at - Flat(s.transform.position)).magnitude;
            if (inside > deepestInside) { deepestInside = inside; deepest = s; }
        }
        if (deepest == null) return 0f;
        Vector3 q = at - Flat(deepest.transform.position);
        float room = deepest.RoomForAce, apart = q.magnitude;
        if (apart < 1e-3f) return 0f;
        Vector3 outOfHer = q / apart;
        Vector3 along = outOfHer - wallIn * Vector3.Dot(outOfHer, wallIn);
        if (along.magnitude < .1f) return 0f;
        way = along.normalized;
        float qu = Vector3.Dot(q, way);
        return -qu + Mathf.Sqrt(Mathf.Max(0f, qu * qu - q.sqrMagnitude + room * room));
    }

    // 7 Nov 2026 (3.8): Ace's NavMeshObstacle out of the navigation while a body standing still is within its reach of him and
    // ObstacleOutWithin; back once he's ObstacleBackBeyond clear of every one (the header). Only ever switched off here when it was on,
    // and only ever back on when this switched it off: nothing else about it changes.
    private static void KeepObstacleOffStanding(Vector3 aceAt)
    {
        if (aceObstacle == null) return;
        float mine = ObstacleRadius(aceObstacle);
        float margin = aceObstacleOut ? ObstacleBackBeyond : ObstacleOutWithin;
        bool near = false;
        for (int i = 0; i < active.Count && !near; i++)
        {
            PersonalSpace s = active[i];
            if (s == null || !s.OnItsFeet || !s.IsStill) continue;
            Vector3 away = aceAt - s.transform.position;
            if (Mathf.Abs(away.y) > 1.6f) continue;
            away.y = 0f;
            near = away.magnitude < mine + s.NavigationRadius + margin;
        }
        if (near)
        {
            if (!aceObstacleOut && aceObstacle.enabled)
            {
                aceObstacle.enabled = false;
                aceObstacleOut = true;
            }
        }
        else PutAceObstacleBack();
    }

    private static void PutAceObstacleBack()
    {
        if (aceObstacleOut && aceObstacle != null) aceObstacle.enabled = true;
        aceObstacleOut = false;
    }

    private static Vector3 Flat(Vector3 v) { v.y = 0f; return v; }

    private void LateUpdate()
    {
        // 7 Nov 2026 (3.8): once a frame, the obstacle decided again after every Update and coroutine has moved him (a lab putting him
        // beside her), and before the agents next move (next frame's PreUpdate.AIUpdate).
        if (aceObstacleLateFrame != Time.frameCount)
        {
            aceObstacleLateFrame = Time.frameCount;
            Transform ace = Player;
            if (ace != null && aceObstacle != null && aceObstacle.transform == ace) KeepObstacleOffStanding(ace.position);
        }
        if (!OnItsFeet) return;
        bool meStill = IsStill;
        Vector3 me = transform.position;
        Vector3 push = Vector3.zero;
        for (int i = 0; i < active.Count; i++)
        {
            PersonalSpace other = active[i];
            if (other == this || other == null || !other.OnItsFeet) continue;
            Vector3 away = me - other.transform.position;
            if (Mathf.Abs(away.y) > 1.2f) continue;
            away.y = 0f;
            float apart = away.magnitude, wanted = BodyRadius + other.BodyRadius;
            if (apart >= wanted) continue;
            bool otherStill = other.IsStill;
            float share = meStill ? 0f : (otherStill ? 1f : .5f);
            if (share <= 0f) continue;
            // Exactly on top of each other: split along a stable sideways direction.
            Vector3 direction = apart > 1e-3f ? away / apart
                : (GetInstanceIDHash(this) < GetInstanceIDHash(other) ? transform.right : -transform.right);
            push += direction * ((wanted - apart) * share);
        }
        // Visitors walking to or from the door (off the NavMesh, see NpcJourney) steer
        // round the café's people themselves; a café NPC on the move still never ends
        // up inside one of them.
        if (!meStill)
        {
            // By index: a foreach over the read-only interface boxed its enumerator, garbage every frame (30 Sept).
            var walkers = NpcJourney.Active;
            for (int w = 0; w < walkers.Count; w++)
            {
                NpcJourney walker = walkers[w];
                if (walker == null || !walker.isActiveAndEnabled || walker.gameObject == gameObject) continue;
                Vector3 away = me - walker.transform.position;
                if (Mathf.Abs(away.y) > 1.2f) continue;
                away.y = 0f;
                float apart = away.magnitude, wanted = BodyRadius + walker.Radius;
                if (apart >= wanted) continue;
                Vector3 direction = apart > 1e-3f ? away / apart : transform.right;
                push += direction * (wanted - apart);
            }
        }

        // Ace: a walker does the giving way, sideways past him; a body standing still only in the two old cases (the header).
        Vector3 playerPush = GiveWayToPlayer(me, meStill);

        // 6 Nov 2026 (3.8): a parked body moved off its spot (a squeeze it stepped aside for) walks back onto it once Ace is clear.
        Vector3 home = Vector3.zero;
        if (meStill && !yieldsToAce && locomotion != null && locomotion.Parked && AceClearOf(me))
        {
            home = locomotion.ParkedAt - me;
            home.y = 0f;
            if (home.magnitude <= OffItsSpot) home = Vector3.zero;
        }

        float dt = Time.deltaTime;
        Vector3 total = Vector3.ClampMagnitude(push, maxSlideSpeed * dt)
                        + Vector3.ClampMagnitude(playerPush, (meStill ? stillGiveWaySpeed : maxSlideSpeed) * dt)
                        + Vector3.ClampMagnitude(home, BackToItsSpot * dt);
        if (total.sqrMagnitude < 1e-10f) return;
        Vector3 before = transform.position;
        agent.Move(total);
        if (playerPush.sqrMagnitude > 1e-10f) GaveWayToPlayer += Vector3.Distance(before, transform.position);
    }

    private Vector3 GiveWayToPlayer(Vector3 me, bool meStill)
    {
        Transform ace = Player;
        if (ace == null) return Vector3.zero;
        Vector3 away = me - ace.position;
        if (Mathf.Abs(away.y) > 1.6f) return Vector3.zero;
        away.y = 0f;
        // Ace's own capsule (0.35, playtest 3's slimmer Ace) when it's smaller than the setting.
        float apart = away.magnitude, wanted = BodyRadius + Mathf.Min(playerRadius, PlayerMovement.CapsuleRadius);
        if (apart >= wanted) return Vector3.zero;
        float depth = wanted - apart;
        Vector3 radial = apart > 1e-3f ? away / apart : transform.right;
        // Standing: 6 Nov 2026 (3.8) she keeps her place and Ace slides round her (SlideAceRound); she steps out of his way only
        // when he's standing still himself or squeezed with no way round.
        if (meStill) return yieldsToAce ? radial * depth : Vector3.zero;

        // Walking: slip round him across the direction of travel. The radial
        // component that opposes the walk would only bounce the body back into
        // the crowd behind it; the sideways part gets it past.
        Vector3 travel = agent.desiredVelocity;
        travel.y = 0f;
        if (travel.sqrMagnitude < 1e-4f) travel = agent.velocity;
        travel.y = 0f;
        if (travel.sqrMagnitude < 1e-4f) return radial * depth;
        travel.Normalize();
        Vector3 side = radial - travel * Vector3.Dot(radial, travel);
        if (side.sqrMagnitude < 1e-3f)
        {
            // Head on: pick the side away from his facing (people pass behind a
            // person who is looking the other way), else this body's own right.
            Vector3 right = Vector3.Cross(Vector3.up, travel);
            side = Vector3.Dot(right, ace.forward) <= 0f ? right : -right;
        }
        side.Normalize();
        // Mostly sideways, a little of the radial so a body dead ahead still separates.
        return (side * .85f + radial * .35f).normalized * depth;
    }

    // 6 Nov 2026 (3.8): Ace is well clear of this body's room (or not in the scene), so it may walk back onto its spot.
    private bool AceClearOf(Vector3 me)
    {
        Transform ace = Player;
        if (ace == null) return true;
        Vector3 away = me - ace.position;
        if (Mathf.Abs(away.y) > 1.6f) return true;
        away.y = 0f;
        return away.magnitude > RoomForAce + ClearOfAce;
    }

    private static int GetInstanceIDHash(Object o) => System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(o);
}
