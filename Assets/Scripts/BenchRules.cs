using System;

// ---------------------------------------------------------------------------
// THE FORGIVING BENCH'S RULES, AS PLAIN MATHS (14 Oct 2026; specs/systems-forgiving-bench.md §7 step 1)
//
// His playtest 5 (14 Oct, 00:30): "it was so hard to get the camera perfectly repaired, i stayed all day on the repair ...
// moving it and putting them on the tray literally seems sooo hard, i kept dropping a part of the camera under the camera".
// Everything the bench now decides by number lives here, with no Unity in it, so the console tests (Tests/BenchRules) and
// the editor's menu check (Fixit Fidget > Checks > Bench rules) prove the same numbers the game runs:
//   * the hit areas (§4.6): screws and holes within max(28 px, the head + 10 px); covers, parts, dirt and tools within their
//     outline + 12-16 px; a normalised distance (0 at the middle, 1 at the edge) and four priority classes;
//   * the flight every freed piece takes to its place (§4.0.2): a quadratic arc, its length in screen pixels setting its
//     time, an ease with a quick launch and a gentle landing, a hop on landing;
//   * the slot rule (§4.0.1): a place is free for a piece when it lies clear of every resting quarter turn of its device;
//   * the press pass (§4.4.4): one full pass of the tool over a speck takes a fixed share of what was painted there, at any
//     frame rate, speed or zoom (the chord of the frame's path inside the speck's circle, over the whole chord); grease
//     smears first; at 90 % the next pass finishes the spot (§4.4.5);
//   * the stroke speed the sounds, the cloth and the rumble follow (Audio §7.1);
//   * THE BENCH'S DIRT (7 Nov 2026, his decision D12 A; 8 Nov 2026, Round 6 E on his 7 Nov verdict): where a job's spots lie,
//     drawn per job from a device's places (the draw, now with the extra spots a gunked job adds and their kinds), and the
//     dust coat's pass (what share of the dust under the cloth or the brush one pass takes; nothing spreads by itself).
// Pixels are 1080p reference pixels throughout (multiply by Screen.height / 1080 for real ones). Seconds are game seconds.
// ---------------------------------------------------------------------------
public static class BenchRules
{
    // ================================================================== hit areas and priority (§4.6)

    /// <summary>A screw or an empty hole is hit within this many reference pixels of its middle, at least.</summary>
    public const float ScrewHitPx = 28f;
    /// <summary>...or within its projected head radius plus this, when that is bigger.</summary>
    public const float ScrewHeadMarginPx = 10f;
    /// <summary>The margins round an outline: a cover, a part (broken or fresh), a dirt spot, a tool at rest.</summary>
    public const float CoverMarginPx = 12f, PartMarginPx = 14f, SpotMarginPx = 16f, ToolMarginPx = 16f;
    /// <summary>A work normal this far from facing away still counts as facing the camera (cos 100°).</summary>
    public const float FacingDot = -.17f;

    /// <summary>A screw's (or a hole's) hit radius, from its head's projected radius (reference pixels).</summary>
    public static float ScrewHitRadius(float projectedHeadRadiusPx) => Math.Max(ScrewHitPx, projectedHeadRadiusPx + ScrewHeadMarginPx);

    /// <summary>The normalised distance from a point to a circle's hit area: 0 at its middle, 1 at its edge.</summary>
    public static float CircleDistance(float px, float py, float cx, float cy, float hitRadius)
    {
        if (!(hitRadius > 0f)) return float.PositiveInfinity;
        float dx = px - cx, dy = py - cy;
        return (float)Math.Sqrt(dx * dx + dy * dy) / hitRadius;
    }

    /// <summary>
    /// The convex hull of <paramref name="count"/> points (Andrew's monotone chain), anticlockwise, into the out arrays (each at
    /// least count long). Returns how many corners it has (0 for no points; a single point or a line folds to 1 or 2).
    /// </summary>
    public static int ConvexHull(float[] xs, float[] ys, int count, float[] hx, float[] hy)
    {
        if (count <= 0) return 0;
        var order = new int[count];
        for (int i = 0; i < count; i++) order[i] = i;
        Array.Sort(order, (a, b) => xs[a] != xs[b] ? xs[a].CompareTo(xs[b]) : ys[a].CompareTo(ys[b]));
        var cx = new float[count * 2];
        var cy = new float[count * 2];
        int k = 0;
        for (int n = 0; n < count; n++)
        {
            int i = order[n];
            while (k >= 2 && Cross(cx[k - 2], cy[k - 2], cx[k - 1], cy[k - 1], xs[i], ys[i]) <= 0f) k--;
            cx[k] = xs[i]; cy[k] = ys[i]; k++;
        }
        for (int n = count - 2, lower = k + 1; n >= 0; n--)
        {
            int i = order[n];
            while (k >= lower && Cross(cx[k - 2], cy[k - 2], cx[k - 1], cy[k - 1], xs[i], ys[i]) <= 0f) k--;
            cx[k] = xs[i]; cy[k] = ys[i]; k++;
        }
        int corners = Math.Max(1, k - 1);
        if (count == 1) corners = 1;
        for (int i = 0; i < corners; i++) { hx[i] = cx[i]; hy[i] = cy[i]; }
        return corners;
    }

    static float Cross(float ox, float oy, float ax, float ay, float bx, float by) => (ax - ox) * (by - oy) - (ay - oy) * (bx - ox);

    /// <summary>
    /// The normalised distance from a point to a convex outline grown by <paramref name="margin"/> pixels: 0 at the outline's
    /// middle (its centroid, deep inside), 1 on the grown edge, over 1 outside it. Monotonic in how far inside or outside the
    /// point is, so the nearer of two overlapping outlines is the one whose middle the cursor is nearer to.
    /// </summary>
    public static float HullDistance(float px, float py, float[] hx, float[] hy, int corners, float margin)
    {
        if (corners <= 0) return float.PositiveInfinity;
        float mx = 0f, my = 0f;
        for (int i = 0; i < corners; i++) { mx += hx[i]; my += hy[i]; }
        mx /= corners; my /= corners;
        float edge = SignedDistance(px, py, hx, hy, corners);       // negative inside
        float inset = Math.Max(1f, -SignedDistance(mx, my, hx, hy, corners));   // how deep the middle lies
        margin = Math.Max(1f, margin);
        return Math.Max(0f, (edge + inset) / (margin + inset));
    }

    /// <summary>The signed distance from a point to a convex outline (anticlockwise corners): negative inside.</summary>
    public static float SignedDistance(float px, float py, float[] hx, float[] hy, int corners)
    {
        if (corners == 1) return Hypot(px - hx[0], py - hy[0]);
        float nearest = float.PositiveInfinity;
        bool inside = corners >= 3;
        for (int i = 0; i < corners; i++)
        {
            int j = (i + 1) % corners;
            float ax = hx[i], ay = hy[i], bx = hx[j], by = hy[j];
            float ex = bx - ax, ey = by - ay;
            float len2 = ex * ex + ey * ey;
            float t = len2 > 1e-12f ? Clamp01(((px - ax) * ex + (py - ay) * ey) / len2) : 0f;
            nearest = Math.Min(nearest, Hypot(px - (ax + ex * t), py - (ay + ey * t)));
            if (Cross(ax, ay, bx, by, px, py) < 0f) inside = false;     // to the right of an anticlockwise edge: outside
        }
        return inside ? -nearest : nearest;
    }

    /// <summary>
    /// The four priority classes, best first (§4.6): 1 the current step's targets the tool in hand can act on; 2 other
    /// targets it can act on; 3 the current step's targets it can't (the hover says what is needed); 4 everything else.
    /// </summary>
    public static int PriorityClass(bool currentStepTarget, bool toolCanAct)
        => currentStepTarget && toolCanAct ? 1 : toolCanAct ? 2 : currentStepTarget ? 3 : 4;

    /// <summary>True when a candidate (class, normalised distance) beats the best so far.</summary>
    public static bool Beats(int candidateClass, float candidateDistance, int bestClass, float bestDistance)
        => candidateClass != bestClass ? candidateClass < bestClass : candidateDistance < bestDistance;

    // ================================================================== the flight (§4.0.2)

    /// <summary>The settle hop after a landing, seconds.</summary>
    public const float HopSeconds = .11f;
    /// <summary>The arc's rise as a share of the flat distance it covers (a 58° look sees it as an arc).</summary>
    public const float ArcRise = .35f;
    /// <summary>A screw's tumbles along its path; the tumble blends into the landing over the path's last quarter.</summary>
    public const float ScrewTumbles = 1.5f, TumbleFadeFrom = .75f;
    /// <summary>A broken part's wobble in flight, degrees, fading over the flight.</summary>
    public const float PartWobbleDegrees = 15f;
    /// <summary>A tool's flight home, seconds (§4.4.1).</summary>
    public const float ToolHomeSeconds = .2f;

    // ================================================================== the holds (§4.2-4.3)

    /// <summary>The fresh part's press-in, the cover's "close it anyway" hold, and how fast a let-go pinch or press decays.</summary>
    public const float PressInSeconds = .35f, CloseAnywaySeconds = .4f, KeptProgressDecay = .5f;
    /// <summary>The press-in's last share of travel is a snap (the part descends the rest over the hold).</summary>
    public const float PressSnapShare = .15f;

    /// <summary>
    /// A flight's time from its on-screen length (reference pixels): 0.24 s + 0.25 ms a pixel, 0.30-0.55 s; a screw's is
    /// quicker, 0.20 s + 0.25 ms a pixel, 0.22-0.35 s (the feel sheet's T1: a screw's flight is 0.35 s at most).
    /// </summary>
    public static float FlightSeconds(float screenPx, bool screw)
    {
        if (float.IsNaN(screenPx) || screenPx < 0f) screenPx = 0f;
        return screw ? Clamp(.20f + .00025f * screenPx, .22f, .35f) : Clamp(.24f + .00025f * screenPx, .30f, .55f);
    }

    /// <summary>The fetch of a screw from its cup back to its hole: four fifths of its flight, never under 0.22 s.</summary>
    public static float FetchSeconds(float screwFlightSeconds) => Math.Max(.22f, screwFlightSeconds * .8f);

    /// <summary>The flight's ease, 0..1 over 0..1: a quick launch and a gentle landing.</summary>
    public static float Ease(float t)
    {
        t = Clamp01(t);
        float u = 1f - t;
        return .35f * t + .65f * (1f - u * u * u);
    }

    /// <summary>The quadratic Bézier's weights at u for the launch point, the raised middle and the landing point.</summary>
    public static void BezierWeights(float u, out float w0, out float w1, out float w2)
    {
        u = Clamp01(u);
        w0 = (1f - u) * (1f - u);
        w1 = 2f * u * (1f - u);
        w2 = u * u;
    }

    /// <summary>
    /// How high the control point rises over the launch-landing midpoint for a flat distance (metres): ArcRise of it, as the
    /// spec words it (the arc itself peaks at half that, a quadratic Bézier's way).
    /// </summary>
    public static float ControlRise(float flatDistance) => ArcRise * Math.Max(0f, flatDistance);

    /// <summary>How much of a screw's tumble is left at u: all of it until the path's last quarter, then none at the landing.</summary>
    public static float TumbleLeft(float u) => 1f - SmoothStep(TumbleFadeFrom, 1f, u);

    /// <summary>The settle hop's height, 0..1, s seconds after landing (up and down over HopSeconds).</summary>
    public static float Hop(float s) => s <= 0f || s >= HopSeconds ? 0f : (float)Math.Sin(Math.PI * s / HopSeconds);

    // ================================================================== the slot rule (§4.0.1)

    /// <summary>A box on the mat: its middle and half-sizes, millimetres in Art's frame (+x the player's right, +y away).</summary>
    public struct MatBox
    {
        public float x, y, hx, hy;
        public MatBox(float x, float y, float hx, float hy) { this.x = x; this.y = y; this.hx = Math.Abs(hx); this.hy = Math.Abs(hy); }
        /// <summary>The same box turned a quarter about its own middle.</summary>
        public MatBox Quarter => new MatBox(x, y, hy, hx);
        public override string ToString() => $"({x:0},{y:0}) ±({hx:0},{hy:0})";
    }

    /// <summary>The margin every place keeps from its device's resting footprints, millimetres.</summary>
    public const float SlotMarginMm = 6f;

    /// <summary>True when two boxes overlap once one of them is grown by <paramref name="margin"/>.</summary>
    public static bool Overlaps(MatBox a, MatBox b, float margin)
        => Math.Abs(a.x - b.x) < a.hx + b.hx + margin && Math.Abs(a.y - b.y) < a.hy + b.hy + margin;

    /// <summary>
    /// A place is free for a piece when the piece lying there is clear (by SlotMarginMm) of all four resting quarter turns of
    /// its device: the device turns about its own middle, so its quarter turns are its footprint and that footprint turned.
    /// </summary>
    public static bool ClearOfDevice(MatBox pieceAtSlot, MatBox deviceAtRest)
        => !Overlaps(pieceAtSlot, deviceAtRest, SlotMarginMm) && !Overlaps(pieceAtSlot, deviceAtRest.Quarter, SlotMarginMm);

    /// <summary>True when a piece's footprint fits inside a bay (both lying the same way).</summary>
    public static bool Fits(MatBox piece, float bayHalfX, float bayHalfY) => piece.hx <= bayHalfX + .5f && piece.hy <= bayHalfY + .5f;

    // ================================================================== the press pass (§4.4.4) and the clean (§4.4.5)

    /// <summary>
    /// The brush's and the cloth's clean radius as a share of the spot's radius, and the share of what was painted a full pass
    /// takes at the footprint's core. 8 Nov 2026 (Round 6 E; his 7 Nov verdict: "i just wanted more gunk on the items so that
    /// the player really uses the tools"): GRADUAL. A pass never clears a speck and never a spot.
    /// <para>
    /// Fix E2 (8 Nov 2026; Bench 8 on his Mac, bench8-report.txt:334, 436, 472: "strokes per spot median 4 (≤ 3) ... 60 % within 4"
    /// on the camera with the pad at 60 fps, "median 5 ... most 6 ... 20 % within 4" on the debris watch). The clumsy hand's
    /// stroke is a fraction of a pass: its mouse scrub (±1.3 R) is a whole pass at a spot's middle, but its pad waggle at 60 fps
    /// swings the cursor ±0.6 R (ClumsyHand sizes the stick through PadInput's 0.2 dead zone and not the Input System's own
    /// 0.125 under it; Fix E2's port of the hand's path reproduces run 1's numbers), so each of its strokes was 0.44 of a pass at
    /// the middle with the pad's 1.35 reach. Now the brush takes 65 % at its core (two passes clear it, never one: a straight pass
    /// takes at most 65 % of a spot, under ArmAt), the cloth 0.65 x (0.15 x 0.5 + 0.5) = 37 % at a print's core on its first pass
    /// (the smear first; the rule's "about 35 %"), its second clears the core, a third the rim; the pad's reach is the mouse's
    /// (PadRubReach) and the finisher arms at 90 %. The port's strokes a spot with these (16 seeds a case; his Mac's run 1 in
    /// brackets): the camera with the pad at 60 fps median 3, most 4, 100 % within 4 (4, 5, 60 %); the seized watch's 3, 3, 100 %
    /// (4, 4, 100 %); the phone's 3, 4, 100 % (3, 4, 100 %); every mouse case median 2-3, most 4; every 15 fps case median 3 at
    /// most, most 5, 97 % or more within 4. The debris watch with the pad at 60 fps stays at median 4 (most 5, 94 % within 4;
    /// run 1's 5, 6, 20 %): three of its four spots are prints, a print's first stroke only smears it, and four of the pad's
    /// 60 fps strokes are 2.4 passes. Fix E2's report says why that one is the hand's waggle and not the rules.
    /// </para>
    /// </summary>
    public const float BrushK = 1f, ClothK = 1f, BrushStrength = .65f, ClothStrength = .65f;
    /// <summary>The tools' contact widths (the brush's chisel; Art's held cloth pad), metres, and the share of it the clean
    /// radius may reach: the cleaned CORE of a stroke (0.6 of the radius: Falloff) stays within 0.9 of the tool that made it
    /// (8 Nov 2026: was 0.6 of the width as the whole radius, 14.4 mm for the brush; the phone's 36 mm spots take 18 now).</summary>
    public const float BrushContact = .024f, ClothContact = .045f, ContactCap = .75f;
    /// <summary>The clean radius never shrinks under this many reference pixels on screen.</summary>
    public const float CleanFloorPx = 10f;
    /// <summary>Smear first (grease): a pass over a speck not yet smeared takes this share of the normal amount, and raises
    /// its smear by SmearGain times the pass (so half a pass smears it fully).</summary>
    public const float SmearShare = .15f, SmearGain = 2f;
    /// <summary>The finisher: past ArmAt the spot is armed; it finishes once the footprint's middle has travelled this share
    /// of the spot's diameter over it, or after this many seconds of a pad's rub in place. 8 Nov 2026: armed at 95 % (was 90),
    /// so the last pass is a real pass and a print is never one stroke and a flick. Fix E2 (Bench 8, run 1: the camera's and the
    /// watches' spots with the pad took 1.0-1.25 s, 4-6 of the hand's strokes, most of it after 90 %): armed at 90 % again, and
    /// 0.3 of the diameter (0.6 R) of travel then finishes it. Never in the pass that armed it from below: one straight pass
    /// takes at most 65 % of a spot (the self-check), and the hand's first stroke, which rubs half the spot twice (it presses at
    /// the middle and starts from an end), finished about 1 % of the port's spots (armed at 80 % with the brush at 70 % it
    /// finished a fifth of the mouse's, so the arm stays at 90 %). The pad's rub in place still finishes in 0.4 s.</summary>
    public const float ArmAt = .9f, FinishPathShare = .3f, FinishPadSeconds = .4f;
    /// <summary>The pad's in-place rub: the footprint orbits the cursor at this share of its clean radius, this many turns a second.</summary>
    public const float PadOrbitShare = .35f, PadOrbitTurns = 2f;
    /// <summary>A pad's cursor counts as held still on dirt after this long without moving (one frame isn't still: 15 Oct).</summary>
    public const float PadStillSeconds = .15f;
    /// <summary>
    /// A pad's rub reaches this much further than the mouse's (its clean radius, as Wide Brush widens it; the contact cap
    /// stays). 15 Oct, Bench 8 on his Mac: a thumb waggling the stick over the camera's film guide never cleaned it (160 s,
    /// "wasn't clean after 15 s of scrubbing" nine times): a stick's stroke is a line through the middle, the brush's
    /// 0.75 x the spot's radius never reached its edges, so it stalled under the 90 % finisher. The pad's rub held still
    /// already reached about this far (its orbit, 0.35 of the radius out); now its strokes do too.
    /// Fix E2 (8 Nov 2026): 1, the mouse's. The 1.35 was there to take the brush's 0.75 R to the spot's edge; since Round 6 E
    /// the brush's footprint is the whole spot (BrushK 1), so the pad's was 1.35 R, wider than the hand's waggle (±0.6 R at 60
    /// fps): a pass is the footprint's whole chord, so each stroke gave a spot's middle 0.6 / 1.35 = 0.44 of a pass, and the
    /// camera's spots took 4-5 strokes (bench8-report.txt:334). At 1 a stroke gives 0.6, and the footprint still reaches the
    /// spot's edge from a line through its middle (the 15 Oct stall stays fixed: the port's longest scrub was 5 strokes with the
    /// cursor on the spot's middle where the aim help's snap lands it, 7 with the press 6 px off it).
    /// </summary>
    public const float PadRubReach = 1f;

    /// <summary>A spot's radius from its patch's two scales (metres): the geometric mean.</summary>
    public static float SpotRadius(float scaleX, float scaleZ) => .5f * (float)Math.Sqrt(Math.Abs(scaleX * scaleZ));

    /// <summary>
    /// The tool's clean radius on a spot of radius R (metres): k × R (the Wide Brush upgrade multiplies k), never under the
    /// on-screen floor (passed in metres) and never over 0.6 × the tool's contact width.
    /// </summary>
    public static float CleanRadius(float spotRadius, bool cloth, float upgrade, float floorMetres)
    {
        float k = (cloth ? ClothK : BrushK) * Math.Max(1f, upgrade);
        float cap = ContactCap * (cloth ? ClothContact : BrushContact);
        float r = k * Math.Max(0f, spotRadius);
        r = Math.Max(r, Math.Max(0f, floorMetres));
        return Math.Min(r, cap);
    }

    /// <summary>The falloff across the footprint: 1 inside 0.6 r, falling to 0 at r.</summary>
    public static float Falloff(float d, float r)
    {
        if (!(r > 0f) || d >= r) return 0f;
        float core = .6f * r;
        return d <= core ? 1f : 1f - (d - core) / (r - core);
    }

    /// <summary>
    /// How much of one full pass a segment of the footprint's path gives a speck: the length of the segment inside the speck's
    /// r-circle over the length of the whole line inside it (0..1). <paramref name="along"/> is where the speck's foot lies
    /// along the segment from its start (metres, may be outside 0..length), <paramref name="d"/> its distance from the line.
    /// Summed over a straight path's frames it is exactly 1 for every speck the path crosses: at any frame rate or speed.
    /// </summary>
    public static float ChordShare(float along, float d, float r, float segmentLength)
    {
        if (!(r > 0f) || d >= r || !(segmentLength > 0f)) return 0f;
        float h = (float)Math.Sqrt(r * r - d * d);       // half the full chord
        float a = Math.Max(0f, along - h), b = Math.Min(segmentLength, along + h);
        return b <= a ? 0f : (b - a) / (2f * h);
    }

    /// <summary>
    /// A share w of a pass over a speck whose smear is <paramref name="smear"/> (0..1): the part spent smearing (taking only
    /// SmearShare) and the part that cleans at the full rate, split where the smear reaches 1, so one long frame and four
    /// short ones leave the same speck.
    /// </summary>
    public static void SmearSplit(float smear, float w, out float smearing, out float cleaning)
    {
        w = Math.Max(0f, w);
        float toFull = Math.Max(0f, 1f - Clamp01(smear)) / SmearGain;
        smearing = Math.Min(w, toFull);
        cleaning = w - smearing;
    }

    /// <summary>The share of a speck's painted dirt a pass-share takes, given the tool's strength and its smear split.</summary>
    public static float Removed(float strength, float smearing, float cleaning) => strength * (SmearShare * smearing + cleaning);

    /// <summary>True once an armed spot is finished: by the footprint's travel over it, or a pad's rub in place. The travel
    /// has a hair's tolerance (one part in ten thousand) so the boundary itself counts on every runtime: Unity's Mono may keep
    /// the product in double precision, and exactly 0.6 of the diameter then read as just short (15 Oct, Bench rules).</summary>
    public static bool Finished(float pathOverSpot, float spotDiameter, float padRubSeconds)
        => pathOverSpot >= FinishPathShare * spotDiameter * .9999f || padRubSeconds >= FinishPadSeconds;

    // ================================================================== the stroke speed and what follows it (Audio §7.1-7.2)

    /// <summary>The stroke speed's smoothing time constant, seconds.</summary>
    public const float SpeedSmoothing = .06f;

    /// <summary>One frame of the stroke speed, in closed form (15 fps and 60 fps agree).</summary>
    public static float SmoothSpeed(float s, float raw, float dt)
    {
        if (!(dt > 0f)) return s;
        return s + (raw - s) * (1f - (float)Math.Exp(-dt / SpeedSmoothing));
    }

    /// <summary>The rub loop's volume for a stroke speed: silent under 40 px/s, full at 1,000.</summary>
    public static float RubVolume(float s) => (float)Math.Pow(Clamp01((s - 40f) / 960f), .6);
    /// <summary>The rub loop's pitch for a stroke speed.</summary>
    public static float RubPitch(float s) => .92f + .16f * Clamp01(s / 1200f);
    /// <summary>The cloth's Bunch key for a stroke speed; the brush's Bend.</summary>
    public static float Bunch(float s) => Clamp01((s - 60f) / 840f);
    public static float Bend(float s) => Clamp01(s / 700f);
    /// <summary>The device's budge as a share of its 6 px for a stroke speed.</summary>
    public static float BudgeShare(float s) => Clamp01(s / 900f);
    /// <summary>The squeak's stroke reversal: the smoothed direction turns back on itself.</summary>
    public static bool Reversed(float vx, float vy, float px, float py)
        => vx * px + vy * py < -.3f * Hypot(vx, vy) * Hypot(px, py);

    // ================================================================== the bench's dirt (D12 A, 7 Nov 2026; Round 6 E, 8 Nov 2026)
    //
    // His 1 Nov note (N149, 35:15): "everyone's phone shouldn't have gunk in the same places"; 6 Nov (M08): "I would prefer
    // that the dust and the grime overall be entirely on the camera"; 7 Nov: "i just wanted more gunk on the items so that the
    // player really uses the tools that we've given them. when we do little small finger prints or small dust marks, its nice,
    // but i would like more of it". A dirty device wears a dust coat all over (DeviceGrime) that comes off only where a tool
    // passes, and a gunked job's spots are drawn per job from its device's places: the authored ones and, in Play, the extra
    // ones (DeviceDefinition: 5-7 spots a gunked job, today's 3 among them).

    /// <summary>Two spots of one job lie at least this share of their two radii apart, middle to middle (a little overlap at
    /// most: the phone's three authored spots overlap by 5.5 mm of their 36, 0.85 of the sum).</summary>
    public const float SpotGapShare = .8f;
    /// <summary>A draw gives up (and the spots keep their authored places) after this many shuffles that couldn't place them all.</summary>
    public const int DrawTries = 16;
    /// <summary>A gunked job (a Cleaning fault) carries this many spots in all when its places allow (5, 6 or 7, drawn per job):
    /// the authored ones plus extras cloned from them (DeviceDefinition.ExtraSpots).</summary>
    public const int GunkSpotsMin = 5, GunkSpotsMax = 7;

    /// <summary>
    /// One draw of places for the spots that share a surface (D12 A): each spot i (radius radius[i], metres) gets its own place
    /// j of placeX/placeZ (metres) into chosen[i], every two spots' middles at least SpotGapShare x the sum of their radii apart.
    /// Seeded: the same seed draws the same places. The spots go in a shuffled order, each to the first place of a shuffled list
    /// that is free and keeps the gaps; a shuffle that strands a spot is tried again (DrawTries in all). False when none worked
    /// (chosen is then left as it was: the caller keeps the authored places).
    /// </summary>
    public static bool DrawPlaces(int seed, float[] placeX, float[] placeZ, int places, float[] radius, int spots, int[] chosen)
        => DrawPlaces(seed, placeX, placeZ, places, radius, spots, chosen, null, null, null, null, 0);

    /// <summary>
    /// The same draw with each spot's own choice of places (8 Nov 2026: a print takes a glass place, caked grime a seam's;
    /// <paramref name="allowed"/>[spot * places + place], or null for any) and spots already fixed on the surface that the
    /// drawn ones keep their gaps from (<paramref name="fixedX"/>/<paramref name="fixedZ"/>/<paramref name="fixedR"/>,
    /// <paramref name="fixedCount"/> of them: Grace's camera's authored three).
    /// </summary>
    public static bool DrawPlaces(int seed, float[] placeX, float[] placeZ, int places, float[] radius, int spots, int[] chosen,
                                  bool[] allowed, float[] fixedX, float[] fixedZ, float[] fixedR, int fixedCount)
    {
        if (spots <= 0) return true;
        if (places < spots || placeX == null || placeZ == null || radius == null || chosen == null) return false;
        if (allowed != null && allowed.Length < spots * places) return false;
        var rng = new Random(seed);
        var placeOrder = new int[places];
        var spotOrder = new int[spots];
        var taken = new int[spots];
        var used = new bool[places];
        for (int attempt = 0; attempt < DrawTries; attempt++)
        {
            Shuffle(rng, placeOrder, places);
            Shuffle(rng, spotOrder, spots);
            for (int j = 0; j < places; j++) used[j] = false;
            bool stranded = false;
            for (int k = 0; k < spots && !stranded; k++)
            {
                int s = spotOrder[k];
                int found = -1;
                for (int n = 0; n < places && found < 0; n++)
                {
                    int p = placeOrder[n];
                    if (used[p] || allowed != null && !allowed[s * places + p]) continue;
                    bool clear = true;
                    for (int m = 0; m < k && clear; m++)
                    {
                        int o = spotOrder[m];
                        float dx = placeX[p] - placeX[taken[o]], dz = placeZ[p] - placeZ[taken[o]];
                        clear = Hypot(dx, dz) >= SpotGapShare * (radius[s] + radius[o]) - 1e-6f;
                    }
                    for (int f = 0; f < fixedCount && clear && fixedX != null; f++)
                        clear = Hypot(placeX[p] - fixedX[f], placeZ[p] - fixedZ[f]) >= SpotGapShare * (radius[s] + fixedR[f]) - 1e-6f;
                    if (clear) found = p;
                }
                if (found < 0) stranded = true;
                else { taken[s] = found; used[found] = true; }
            }
            if (stranded) continue;
            for (int s = 0; s < spots; s++) chosen[s] = taken[s];
            return true;
        }
        return false;
    }

    static void Shuffle(Random rng, int[] order, int count)
    {
        for (int i = 0; i < count; i++) order[i] = i;
        for (int i = count - 1; i > 0; i--)
        {
            int j = rng.Next(i + 1);
            int t = order[i]; order[i] = order[j]; order[j] = t;
        }
    }

    /// <summary>How many spots a gunked job carries in all for <paramref name="seed"/>: GunkSpotsMin..GunkSpotsMax (the draw
    /// then tries that many, and one fewer at a time, until the places hold them; never fewer than the authored ones).</summary>
    public static int GunkSpots(int seed) => GunkSpotsMin + new Random(seed).Next(GunkSpotsMax - GunkSpotsMin + 1);

    /// <summary>
    /// THE DUST COAT'S PASS (DeviceGrime; his 7 Nov verdict). The cloth's or the brush's footprint on the coat is the TOOL's
    /// own contact (metres, a radius: the brush's chisel is 24 mm wide, the pressed part of the cloth's 45 mm pad about 28),
    /// not the spot's; one full pass takes CoatBrushShare of the dust under the brush (dust is its job: three to four passes
    /// clean a strip) and CoatClothShare under the cloth (it smears dust; five passes), by the same chord-share rule as the
    /// spots (ChordShare x Falloff): frame-rate independent, nothing outside the footprint, nothing from a tool held still.
    /// </summary>
    public const float CoatBrushRadius = .012f, CoatClothRadius = .014f, CoatBrushShare = .4f, CoatClothShare = .2f;

    /// <summary>
    /// THE COAT'S DEAD ZONE (Fix E2, 8 Nov 2026; run 1: "the cloth held still on the device two seconds", 100 % -> 98.4 %). Every
    /// frame's contact used to stamp a capsule from last frame's, so a hand held "still" (a mouse's tremor, a pose re-derived a
    /// hair differently, a contact hopping between the glass and a spot's plane 0.3 mm above it) earned a share for every
    /// sub-millimetre twitch. Now nothing is stamped until the contact has travelled CoatDeadZone ALONG THE SURFACE (its move
    /// along the normal taken out: a hop in depth is not travel) from where the last stamp ended; then the whole way since is
    /// stamped at once (accumulated, never dropped: a slow honest stroke keeps its full share). A stroke's last sliver is stamped
    /// when the tool lifts if it is CoatMinSegment or more and the stroke stamped before; a tool that never moved a millimetre
    /// takes nothing at all.
    /// </summary>
    public const float CoatDeadZone = .001f, CoatMinSegment = .0003f;

    /// <summary>
    /// CALL 3, HIS DECISION (8 Nov 2026, "Perfect needs it off"): the repair is "Fixed!" when its faults are fixed (unchanged), and
    /// the grade Perfect also wants the dust coat mostly off: with more than CoatPerfectAt of its dust left the same finish is
    /// graded one step lower, Good (a little less pay), never blocked (DeviceGrime.HoldsPerfectBack, JobBase.Grade). The director's
    /// review of run 2: "'Fixed! · Perfect' lands on Grace's camera with every speck, lint hair and strap fleck still on". The dust
    /// judged is the dust that reads, on the face the device shows on the mat: the coat's points that face the device's own up
    /// (CoatFacesUp) and that a brush can reach from above, on its glass and its soft body (not a strap trailing off it, nor an
    /// all-metal device's light film). Chosen from the cost (Fix E3's report; an even raster of brush passes, rows 14.4 mm apart,
    /// the brush's full-share core): the phone's glass 9 passes (one sweep of five rows leaves 48 %: never Perfect in one sweep;
    /// 7 passes to 30 %, 10 to 10 %), Grace's camera's body and lens 18 (the hero model, bpy; her strap too would be 41).
    /// </summary>
    public const float CoatPerfectAt = .15f;
    /// <summary>A coat point "faces up" when its normal's share along the device's own up is more than this (about 73 degrees).</summary>
    public const float CoatFacesUp = .3f;

    /// <summary>
    /// An even raster of brush passes over a flat face <paramref name="width"/> wide (metres; each pass runs its whole length, rows
    /// <paramref name="spacing"/> apart from a half spacing in), by the coat's own rule (CoatBrushShare x Falloff a whole pass, the
    /// shares adding, capped at all of it): the passes until the face's mean dust left is <paramref name="threshold"/> or under
    /// (-1 past <paramref name="most"/>), the rows a sweep, and what one sweep leaves. Call 3's cost (the self-check; Fix E3's report).
    /// </summary>
    public static int CoatPassesFor(float width, float spacing, float threshold, int most, out int rowsASweep, out float afterOneSweep)
    {
        const float step = .001f;
        int n = Math.Max(1, (int)Math.Round(width / step));
        var taken = new float[n];
        rowsASweep = 0;
        while (-width / 2f + spacing / 2f + rowsASweep * spacing - spacing / 2f < width / 2f) rowsASweep++;
        afterOneSweep = 1f;
        for (int pass = 1; pass <= most; pass++)
        {
            float row = -width / 2f + spacing / 2f + ((pass - 1) % rowsASweep) * spacing;
            float sum = 0f;
            for (int i = 0; i < n; i++)
            {
                float x = -width / 2f + (i + .5f) * step;
                taken[i] = Math.Min(1f, taken[i] + CoatBrushShare * Falloff(Math.Abs(x - row), CoatBrushRadius));
                sum += taken[i];
            }
            float left = 1f - sum / n;
            if (pass == rowsASweep) afterOneSweep = left;
            if (left <= threshold) return pass;
        }
        return -1;
    }

    /// <summary>The length of a move along a surface (metres): the move with its part along the normal taken out.</summary>
    public static float AlongSurface(float dx, float dy, float dz, float nx, float ny, float nz)
    {
        float nn = nx * nx + ny * ny + nz * nz;
        if (nn > 1e-12f)
        {
            float k = (dx * nx + dy * ny + dz * nz) / nn;
            dx -= k * nx; dy -= k * ny; dz -= k * nz;
        }
        return (float)Math.Sqrt(dx * dx + dy * dy + dz * dz);
    }

    /// <summary>Whether the travel since the last stamp is stamped now: while the tool rubs, once it reaches CoatDeadZone; when
    /// the stroke ends (the tool lifted, or it jumped), its last sliver if it is CoatMinSegment or more and the stroke stamped
    /// before (DeviceGrime.WipeAt, EndStroke).</summary>
    public static bool StampNow(float travelled, bool ending, bool stampedBefore)
        => ending ? stampedBefore && travelled >= CoatMinSegment : travelled >= CoatDeadZone;

    /// <summary>The distance from a point to a segment (3D, metres), and where along it the nearest point lies (0 at a, 1 at b).</summary>
    public static float SegmentDistance(float px, float py, float pz, float ax, float ay, float az, float bx, float by, float bz, out float along)
    {
        float ex = bx - ax, ey = by - ay, ez = bz - az;
        float len2 = ex * ex + ey * ey + ez * ez;
        along = len2 > 1e-12f ? Clamp01(((px - ax) * ex + (py - ay) * ey + (pz - az) * ez) / len2) : 0f;
        float dx = px - (ax + ex * along), dy = py - (ay + ey * along), dz = pz - (az + ez * along);
        return (float)Math.Sqrt(dx * dx + dy * dy + dz * dz);
    }

    // ================================================================== small helpers

    public static float Clamp01(float v) => v < 0f ? 0f : v > 1f ? 1f : (float.IsNaN(v) ? 0f : v);
    public static float Clamp(float v, float lo, float hi) => v < lo ? lo : v > hi ? hi : v;
    public static float Hypot(float x, float y) => (float)Math.Sqrt(x * x + y * y);
    public static float SmoothStep(float from, float to, float x)
    {
        float t = to == from ? (x >= to ? 1f : 0f) : Clamp01((x - from) / (to - from));
        return t * t * (3f - 2f * t);
    }

    /// <summary>A critically damped spring toward 0, solved for the frame (ω = w): the value and its rate after dt.</summary>
    public static void Spring(ref float x, ref float v, float w, float dt)
    {
        if (!(dt > 0f)) return;
        float c2 = v + w * x;
        float decay = (float)Math.Exp(-w * dt);
        float drift = x + c2 * dt;
        x = drift * decay;
        v = (c2 - w * drift) * decay;
    }

#if UNITY_EDITOR || BENCH_RULES_TESTS
    // ================================================================== the self-check (console: Tests/BenchRules; editor: Fixit Fidget > Checks > Bench rules)

    static int assertions;

    /// <summary>Proves the rules above; throws on the first that fails. Returns the number of assertions.</summary>
    public static int SelfCheck()
    {
        assertions = 0;

        // ---- hit areas
        Check(ScrewHitRadius(4f) == 28f && ScrewHitRadius(25f) == 35f, "A screw's hit radius is max(28 px, the head + 10 px).");
        Check(Near(CircleDistance(14f, 0f, 0f, 0f, 28f), .5f) && CircleDistance(0f, 0f, 0f, 0f, 28f) == 0f, "A circle's distance is 0 at its middle and 1 at its edge.");
        float[] xs = { 0f, 100f, 100f, 0f, 50f }, ys = { 0f, 0f, 60f, 60f, 30f };
        var hx = new float[10]; var hy = new float[10];
        int corners = ConvexHull(xs, ys, 5, hx, hy);
        Check(corners == 4, "The hull of a rectangle and its middle has the rectangle's four corners.");
        Check(SignedDistance(50f, 30f, hx, hy, corners) < -29f && Near(SignedDistance(110f, 30f, hx, hy, corners), 10f), "Signed distance: negative inside, the gap outside.");
        float middle = HullDistance(50f, 30f, hx, hy, corners, 12f), edge = HullDistance(112f, 30f, hx, hy, corners, 12f), beyond = HullDistance(130f, 30f, hx, hy, corners, 12f);
        Check(middle < .01f && Near(edge, 1f, .01f) && beyond > 1f, $"A hull's distance: 0 at its middle ({middle:0.000}), 1 on the edge grown by its margin ({edge:0.000}), over 1 beyond ({beyond:0.000}).");
        Check(HullDistance(95f, 30f, hx, hy, corners, 12f) < HullDistance(105f, 30f, hx, hy, corners, 12f), "Nearer the middle is always nearer.");
        Check(PriorityClass(true, true) == 1 && PriorityClass(false, true) == 2 && PriorityClass(true, false) == 3 && PriorityClass(false, false) == 4, "The four priority classes.");
        Check(Beats(1, .9f, 2, .1f) && !Beats(2, .1f, 1, .9f) && Beats(2, .2f, 2, .3f), "A better class beats a nearer one; within a class the nearer wins.");

        // ---- the flight
        Check(Near(FlightSeconds(300f, false), .315f) && Near(FlightSeconds(600f, false), .39f) && Near(FlightSeconds(900f, false), .465f), "Flight time: 300 px 0.32 s, 600 px 0.39 s, 900 px 0.47 s.");
        Check(FlightSeconds(0f, false) == .30f && FlightSeconds(5000f, false) == .55f, "Flights are 0.30-0.55 s.");
        Check(Near(FlightSeconds(300f, true), .275f) && Near(FlightSeconds(500f, true), .325f) && FlightSeconds(5000f, true) == .35f && FlightSeconds(0f, true) == .22f, "Screws fly in 0.22-0.35 s (300 px 0.28 s, 500 px 0.33 s).");
        Check(Near(FetchSeconds(.3f), .24f) && FetchSeconds(.22f) == .22f, "A fetch takes four fifths of the screw's flight, at least 0.22 s.");
        Check(Ease(0f) == 0f && Near(Ease(1f), 1f) && Ease(.5f) > .5f, "The ease starts at 0, ends at 1 and launches quickly.");
        for (int i = 1; i <= 20; i++) Check(Ease(i / 20f) > Ease((i - 1) / 20f), "The ease always moves forward.");
        BezierWeights(.5f, out float w0, out float w1, out float w2);
        Check(Near(w0 + w1 + w2, 1f) && Near(w1 * ControlRise(1f), ArcRise * .5f), "The control point rises 0.35 of the flat distance; the arc peaks at half that.");
        Check(TumbleLeft(.5f) == 1f && TumbleLeft(1f) == 0f, "A screw's tumble is gone by its landing.");
        Check(Hop(0f) == 0f && Hop(HopSeconds) == 0f && Near(Hop(HopSeconds * .5f), 1f), "The hop goes up and comes down.");
        // The pose is a function of elapsed time: 15 fps and 60 fps meet the same pose at the same time.
        float t15 = 0f, t60 = 0f;
        for (int f = 0; f < 4; f++) t15 += 1f / 15f;
        for (int f = 0; f < 16; f++) t60 += 1f / 60f;
        Check(Near(Ease(t15 / .4f), Ease(t60 / .4f), 1e-4f), "15 fps and 60 fps reach the same point of a flight at the same moment.");

        // ---- the slot rule (Art's layout: the phone at (-30, -14), 72 x 148; the cups at x 36 and 60)
        var phone = new MatBox(-30f, -14f, 36f, 74f);
        var cup1 = new MatBox(36f, -24f, 9f, 9f);
        var cup4 = new MatBox(60f, -24f, 9f, 9f);
        Check(!ClearOfDevice(cup1, phone) && ClearOfDevice(cup4, phone), "The quarter-turned phone covers the left cup column; the right one is clear (its screws take cups 4-6).");
        var watch = new MatBox(-20f, 0f, 25f, 32.5f);
        Check(ClearOfDevice(cup1, watch), "The watch leaves every cup free.");
        Check(Fits(new MatBox(0f, 0f, 34f, 69f), 40f, 83f) && !Fits(new MatBox(0f, 0f, 65f, 65f), 40f, 83f), "A cover fits its well, or doesn't.");

        // ---- the press pass: one full pass over a speck takes exactly s × f, whatever the frames
        float r = .006f;
        for (int pieces = 1; pieces <= 9; pieces += 4)
        {
            float d = .002f, total = 0f, length = .04f;
            for (int k = 0; k < pieces; k++)
            {
                float segment = length / pieces;
                float along = .02f - k * segment;     // the speck's foot lies 2 cm along the whole path
                total += ChordShare(along, d, r, segment);
            }
            Check(Near(total, 1f, 1e-4f), $"A straight pass in {pieces} frame(s) gives the speck exactly one pass ({total:0.0000}).");
        }
        Check(ChordShare(0f, .007f, r, .04f) == 0f && ChordShare(.02f, 0f, r, 0f) == 0f, "Nothing outside the footprint, nothing for a still tool.");
        Check(Falloff(0f, 1f) == 1f && Falloff(.6f, 1f) == 1f && Near(Falloff(.8f, 1f), .5f) && Falloff(1f, 1f) == 0f, "The falloff: 1 inside 0.6 r, 0 at r.");
        // Smear first: one long frame and four short ones leave a speck the same.
        float smearA = 0f, takenA = 0f;
        SmearSplit(smearA, 1f, out float sm, out float cl); takenA += Removed(ClothStrength, sm, cl); smearA = Math.Min(1f, smearA + SmearGain * sm);
        float smearB = 0f, takenB = 0f;
        for (int k = 0; k < 4; k++) { SmearSplit(smearB, .25f, out sm, out cl); takenB += Removed(ClothStrength, sm, cl); smearB = Math.Min(1f, smearB + SmearGain * sm); }
        Check(Near(takenA, takenB, 1e-5f) && Near(smearA, 1f) && Near(smearB, 1f), $"Smear first is frame-rate independent ({takenA:0.000} vs {takenB:0.000} of the speck).");
        Check(takenA < ClothStrength && takenA > .3f, "The first pass over grease smears more than it clears.");
        // The widths (§4.4.5's table; 8 Nov 2026): the lens 9.6 mm under the cloth, the phone's 18 mm grime 18 under the brush, the cap.
        Check(Near(CleanRadius(.0096f, true, 1f, 0f), .0096f) && Near(CleanRadius(.018f, false, 1f, 0f), .018f), "Clean radius: the lens 9.6 mm (cloth), the phone's grime 18 mm (brush: the whole spot, as the cloth's).");
        Check(Near(CleanRadius(.05f, false, 1f, 0f), .018f) && Near(CleanRadius(.001f, false, 1f, .003f), .003f), "The brush is capped at 18 mm (its core, 0.6 of that, within its 24 mm chisel); the on-screen floor holds.");
        Check(CleanRadius(.008f, false, 1.25f, 0f) > CleanRadius(.008f, false, 1f, 0f), "Wide Brush widens the stroke.");
        Check(!Finished(FinishPathShare * .9f * .01f, .01f, 0f) && Finished(FinishPathShare * .01f, .01f, 0f) && !Finished(0f, .01f, FinishPadSeconds * .9f) && Finished(0f, .01f, FinishPadSeconds),
            $"The finisher: {FinishPathShare:0.##} of the diameter of travel, or {FinishPadSeconds:0.##} s of a pad's rub.");
        // Gradual (8 Nov 2026, his 7 Nov verdict; Fix E2's strengths): no pass clears a speck; the core of a print or of the brush's
        // dirt is two passes, its rim a third.
        SmearSplit(0f, 1f, out float sm1, out float cl1);
        float firstCloth = Removed(ClothStrength, sm1, cl1);
        Check(firstCloth > .3f && firstCloth < .4f && firstCloth < ArmAt && firstCloth + ClothStrength >= 1f,
            $"The cloth's first pass on a print takes about 35 % at its core ({firstCloth:P1}), smeared first; the second clears the core: never one pass.");
        Check(BrushStrength < ArmAt && BrushStrength >= .5f && 2f * BrushStrength >= 1f, $"The brush takes {BrushStrength:P0} a pass at its core: two passes, never one.");
        const float cleanAt = .97f;   // GrimeSpot's cleanAt (the prefabs keep its default): a spot this clean is clean
        Check(ArmAt >= .9f && ArmAt < cleanAt, $"The finisher arms at {ArmAt:P0}, with a tenth of the dirt left at most.");

        // ---- Fix E2: never a whole spot in one straight pass, on a model spot (a 16 mm disc of texels, GrimeSpot.Erase's
        // sum: the chord share, the falloff, smear first, the 1 % snap). Two pictures of dirt: a patch thick in the middle and
        // thinning to its edge (as the files are), and an even disc (the worst case for the rim). The mouse's footprint (1 R) and
        // the pad's (PadRubReach R), through the middle and 0.3 R off it, in one frame and in seven.
        for (int tool = 0; tool < 2; tool++)
            for (int even = 0; even < 2; even++)
            {
                bool cloth = tool == 1;
                float worst = 0f;
                for (int pad = 0; pad < 2; pad++)
                    for (int off = -1; off <= 1; off++)
                    {
                        float reach = pad == 1 ? PadRubReach : 1f;
                        float one = ModelPasses(cloth, even == 1, reach, off * .3f, 1, 1, out float core, out int coreTexels);
                        float seven = ModelPasses(cloth, even == 1, reach, off * .3f, 1, 7, out float core7, out _);
                        Check(Near(one, seven, 1e-4f) && Near(core, core7, 1e-4f), $"A straight pass over the model spot takes the same in one frame and in seven ({one:0.0000} vs {seven:0.0000}).");
                        if (off == 0)
                            Check(coreTexels > 100 && Near(core, cloth ? firstCloth : BrushStrength, 1e-3f),
                                $"One straight pass takes the rule's share at its footprint's core: {core:P1} ({(cloth ? "the cloth on grease" : "the brush")}, {coreTexels} texels).");
                        worst = Math.Max(worst, one);
                    }
                Check(worst < ArmAt - .1f && worst < cleanAt,
                    $"One straight pass takes at most {worst:P0} of a {(even == 1 ? "spot dirty to its edge" : "patch thinning to its edge")} with the {(cloth ? "cloth" : "brush")}: under the {ArmAt:P0} the finisher arms at, so no single pass ever cleans a spot.");
                float twice = ModelPasses(cloth, even == 1, 1f, 0f, 2, 3, out _, out _), thrice = ModelPasses(cloth, even == 1, 1f, 0f, 3, 3, out _, out _);
                if (cloth)
                    Check(twice < cleanAt && thrice >= ArmAt,
                        $"...the cloth's two passes there and back leave some of the print ({twice:P0}); three arm it or clean it ({thrice:P0}: the finisher's {FinishPathShare * 2f:0.#} R of travel does the rest).");
                else
                    Check(twice >= ArmAt,
                        $"...the brush's two passes there and back arm its spot or clean it ({twice:P0}): two passes, never one.");
            }
        // What the clumsy hand's strokes cover (Bench 8): a stroke is a half-cycle of its scrub. The mouse's is ±1.3 R (ClumsyHand:
        // 1.3 x the spot's diameter end to end), a whole pass at a spot's middle. The pad's waggle at 60 fps is ±0.6 R (the stick
        // sized through PadInput's 0.2 dead zone, not the Input System's 0.125 under it, and the curve: Fix E2's port of the hand),
        // so a stroke gives the middle A / r of a pass: 0.6 at the pad's reach of 1 R, 0.44 at the 1.35 it had.
        float mouseStroke = ChordShare(1.3f, 0f, 1f, 2.6f), padStroke = ChordShare(.6f, 0f, PadRubReach, 1.2f), padStrokeWas = ChordShare(.6f, 0f, 1.35f, 1.2f);
        Check(Near(mouseStroke, 1f) && padStroke >= .55f && padStroke > padStrokeWas + .1f,
            $"The clumsy hand's mouse stroke is a whole pass at a spot's middle ({mouseStroke:0.00}); its pad stroke at 60 fps {padStroke:0.00} of one (at the 1.35 reach, {padStrokeWas:0.00}).");

        // ---- the stroke speed and its sounds
        float s = 0f;
        for (int f = 0; f < 30; f++) s = SmoothSpeed(s, 600f, 1f / 60f);
        float s15 = 0f;
        for (int f = 0; f < 8; f++) s15 = SmoothSpeed(s15, 600f, 1f / 15f);
        Check(Near(s, 600f, 1f) && Near(s15, 600f, 1f), "The stroke speed settles to the hand's speed at 60 and at 15 fps.");
        Check(RubVolume(30f) == 0f && Near(RubVolume(1000f), 1f) && RubPitch(0f) == .92f && Near(RubPitch(1200f), 1.08f), "The rub's volume and pitch follow the speed.");
        Check(Reversed(1f, 0f, -1f, .1f) && !Reversed(1f, 0f, 1f, .2f), "A stroke turning back is a reversal; one carrying on is not.");
        float x = 1f, v = 0f, x15 = 1f, v15 = 0f;
        for (int f = 0; f < 18; f++) Spring(ref x, ref v, 20f, 1f / 60f);
        for (int f = 0; f < 5; f++) Spring(ref x15, ref v15, 20f, .3f / 5f);
        Check(Math.Abs(x) < .02f && x >= -1e-3f && Math.Abs(x - x15) < 1e-4f, "The budge springs back within 0.3 s, without a bounce, the same at 60 and 15 fps.");

        // ---- the dirt's places (D12 A): the phone's ten places on its glass (DeviceDefinition's preset), three 36 mm spots
        float[] gx = { .015f, -.014f, .002f, -.012f, .012f, -.013f, .013f, .013f, -.012f, 0f };
        float[] gz = { .020f, .002f, -.024f, .044f, .034f, -.040f, -.044f, -.008f, -.022f, .048f };
        float[] three = { .018f, .018f, .018f };
        var pick = new int[3];
        var again = new int[3];
        var layouts = new System.Collections.Generic.HashSet<string>();
        var placesUsed = new bool[gx.Length];
        bool allDrawn = true, gapsKept = true, distinct = true, repeatable = true;
        for (int seed = 1; seed <= 400; seed++)
        {
            if (!DrawPlaces(seed, gx, gz, gx.Length, three, 3, pick)) { allDrawn = false; continue; }
            DrawPlaces(seed, gx, gz, gx.Length, three, 3, again);
            repeatable &= pick[0] == again[0] && pick[1] == again[1] && pick[2] == again[2];
            distinct &= pick[0] != pick[1] && pick[1] != pick[2] && pick[0] != pick[2];
            for (int i = 0; i < 3; i++)
            {
                placesUsed[pick[i]] = true;
                for (int j = i + 1; j < 3; j++)
                    gapsKept &= Hypot(gx[pick[i]] - gx[pick[j]], gz[pick[i]] - gz[pick[j]]) >= SpotGapShare * .036f - 1e-6f;
            }
            var sorted = (int[])pick.Clone();
            Array.Sort(sorted);
            layouts.Add(string.Join(",", sorted));
        }
        Check(allDrawn && repeatable, "Every draw of the phone's three spots finds places, and the same seed draws the same places.");
        Check(distinct && gapsKept, "A draw gives each spot its own place, every two middles at least 0.8 of their radii's sum apart.");
        Check(layouts.Count >= 20 && Array.TrueForAll(placesUsed, u => u), $"Draws differ: {layouts.Count} different layouts in 400, every place used (his N149: not the same places on everyone's phone).");
        float[] crowd = { 0f, .010f, .020f };
        float[] zero3 = { 0f, 0f, 0f };
        int[] keep = { 7, 7, 7 };
        Check(!DrawPlaces(5, crowd, zero3, 3, three, 3, keep) && keep[0] == 7, "Three 36 mm spots never squeeze onto places 10 mm apart: no draw, the authored places kept.");
        Check(DrawPlaces(9, gx, gz, gx.Length, three, 0, keep), "A surface with no spots draws nothing.");

        // ---- the extras' draw (8 Nov 2026): each spot its own places, the fixed spots kept clear of; the count per job
        float[] ex = { .015f, -.014f, .002f, .020f, .000f }, ez = { .020f, .002f, -.024f, -.030f, -.057f };   // three big places, a print's, a seam's
        float[] mixed = { .018f, .011f, .009f };                                                                // a 36 mm spot, a 22 mm print, an 18 mm caked
        bool[] allowed =
        {
            true, true, true, false, false,     // the big spot: the big places only
            true, true, true, true, false,      // the print: a big place or the print's
            false, false, false, false, true,   // the caked grime: the seam
        };
        var mixedPick = new int[3];
        bool kinds = true;
        for (int seed = 1; seed <= 100 && kinds; seed++)
        {
            kinds &= DrawPlaces(seed, ex, ez, 5, mixed, 3, mixedPick, allowed, null, null, null, 0);
            kinds &= mixedPick[0] <= 2 && mixedPick[1] <= 3 && mixedPick[2] == 4;
        }
        Check(kinds, "A mixed draw gives each kind a place of its own kind (the caked grime the seam, the print never the seam).");
        float[] fx = { .015f }, fz = { .020f }, fr = { .018f };
        var nearFixed = new int[1];
        float[] oneSmall = { .011f };
        bool clearOfFixed = true;
        for (int seed = 1; seed <= 100 && clearOfFixed; seed++)
        {
            clearOfFixed &= DrawPlaces(seed, ex, ez, 5, oneSmall, 1, nearFixed, null, fx, fz, fr, 1);
            clearOfFixed &= nearFixed[0] != 0;   // the place under the fixed spot is never drawn
        }
        Check(clearOfFixed, "A drawn spot keeps its gap from a spot already fixed on the surface (Grace's camera's authored three).");
        bool counted = true;
        for (int seed = 1; seed <= 200; seed++) { int n = GunkSpots(seed); counted &= n >= GunkSpotsMin && n <= GunkSpotsMax && n == GunkSpots(seed); }
        Check(counted, $"A gunked job carries {GunkSpotsMin}-{GunkSpotsMax} spots, the same count for the same seed.");

        // ---- the dust coat's pass (DeviceGrime): a straight pass in any number of frames is one pass, a still tool none
        for (int pieces = 1; pieces <= 9; pieces += 4)
        {
            float d = .003f, total = 0f, length = .05f;
            for (int k = 0; k < pieces; k++)
            {
                float segment = length / pieces;
                total += ChordShare(.025f - k * segment, d, CoatBrushRadius, segment) * Falloff(d, CoatBrushRadius) * CoatBrushShare;
            }
            Check(Near(total, CoatBrushShare, 1e-4f), $"One brush pass over the coat in {pieces} frame(s) takes exactly {CoatBrushShare:P0} of the dust at its core ({total:0.0000}).");
        }
        Check(ChordShare(0f, .003f, CoatBrushRadius, 0f) == 0f, "A tool held still takes no dust off the coat.");
        Check(CoatBrushShare * 3f >= 1f && CoatClothShare * 5f >= 1f && CoatBrushShare * 2f < 1f && CoatClothShare * 4f < 1f,
            "The brush clears a strip of the coat in three passes, never two; the cloth in five, never four.");
        float sd = SegmentDistance(0f, .01f, 0f, -.05f, 0f, 0f, .05f, 0f, 0f, out float alongMiddle);
        float sdEnd = SegmentDistance(.08f, 0f, 0f, -.05f, 0f, 0f, .05f, 0f, 0f, out float alongEnd);
        Check(Near(sd, .01f) && Near(alongMiddle, .5f) && Near(sdEnd, .03f) && Near(alongEnd, 1f), "A point's distance to the stroke's segment, and where along it.");

        // ---- the coat's dead zone (Fix E2): a still tool's twitches take nothing; a slow straight stroke keeps its whole pass
        var twitch = new Random(611);
        var cx = new float[240]; var cy = new float[240]; var cz = new float[240];
        for (int f = 0; f < cx.Length; f++)
        {
            // a contact held "still": anywhere within 0.45 mm of where it began (a hand's tremor at the bench), hopping 0.3 mm in
            // depth every other frame (the glass and a spot's plane over it)
            double a = twitch.NextDouble() * 2.0 * Math.PI, rr = .00045 * Math.Sqrt(twitch.NextDouble());
            cx[f] = (float)(rr * Math.Cos(a)); cz[f] = (float)(rr * Math.Sin(a)); cy[f] = f % 2 == 0 ? 0f : .0003f;
        }
        DeadZoneRun(cx, cy, cz, 0f, .003f, CoatBrushRadius, out float stillLength, out float stillShare);
        Check(stillLength == 0f && stillShare == 0f, $"A tool held still, its contact twitching within 0.45 mm and hopping 0.3 mm in depth, takes nothing ({stillLength * 1000f:0.000} mm stamped).");
        for (int stroke = 0; stroke < 2; stroke++)
        {
            // a slow straight stroke: 0.05 mm a frame (3 mm a second at 60 fps), 30 mm (and 30.2: its last 0.2 mm is under the floor)
            float length = stroke == 0 ? .030f : .0302f;
            int frames = (int)Math.Round(length / .00005f);
            cx = new float[frames + 1]; cy = new float[frames + 1]; cz = new float[frames + 1];
            for (int f = 0; f <= frames; f++) { cx[f] = length * f / frames; cy[f] = 0f; cz[f] = 0f; }
            DeadZoneRun(cx, cy, cz, .015f, .003f, CoatBrushRadius, out float slowLength, out float slowShare);
            Check(slowLength <= length + 1e-6f && slowLength >= length - CoatMinSegment && Near(slowShare, 1f, 1e-3f),
                $"A slow straight stroke of {length * 1000f:0.0} mm, 0.05 mm a frame: {slowLength * 1000f:0.00} mm stamped in steps of a millimetre or so, and its whole pass over a point on its way ({slowShare:0.000}); at most a sliver under 0.3 mm at its very end is let go.");
        }

        // ---- call 3 (8 Nov 2026, his decision: "Perfect needs it off"): what the coat costs, on the phone's glass (62.8 mm wide)
        int perfectPasses = CoatPassesFor(.0628f, .0144f, CoatPerfectAt, 60, out int rowsSweep, out float oneSweep);
        Check(rowsSweep == 5 && perfectPasses == 9 && oneSweep > CoatPerfectAt + .25f,
            $"Call 3: an even raster of brush passes over the phone's glass, rows 14.4 mm apart (the brush's full-share core), takes the dust under {CoatPerfectAt:P0} in {perfectPasses} passes ({rowsSweep} a sweep); one sweep leaves {oneSweep:P0}: never Perfect in one sweep.");
        int at30 = CoatPassesFor(.0628f, .0144f, .30f, 60, out _, out _), at10 = CoatPassesFor(.0628f, .0144f, .10f, 60, out _, out _);
        Check(at30 == 7 && at10 == 10 && at30 < perfectPasses && perfectPasses < at10, $"Call 3's threshold on the phone's glass: 30 % left in {at30} passes, {CoatPerfectAt:P0} in {perfectPasses}, 10 % in {at10}.");
        int careless = CoatPassesFor(.0628f, .024f, CoatPerfectAt, 60, out int carelessRows, out float carelessSweep);
        Check(carelessRows == 3 && careless == 10 && carelessSweep > .6f,
            $"Rows the brush's whole width apart (24 mm, three a sweep) leave stripes between them: {carelessSweep:P0} after a sweep, {CoatPerfectAt:P0} after {careless} passes.");
        Check(CoatPerfectAt > 0f && CoatPerfectAt < .5f && CoatFacesUp > 0f && CoatFacesUp < 1f, "Call 3: Perfect wants most of the dust off (under half), judged on the faces that look up.");
        return assertions;
    }

    static bool Near(float a, float b, float within = 1e-3f) => Math.Abs(a - b) <= within;

    // A model spot for the self-check (Fix E2): a 16 mm disc of 64 x 64 texels over its patch, painted thick in its middle and
    // thinning to its edge (the files' patches) or, even, dirty right to its edge; `passes` straight passes there and back across
    // it, `offset` x R off its middle, each in `frames` frames, with a footprint of `reach` x R: GrimeSpot.Erase's sum for every
    // texel (ChordShare x Falloff, smear first for the cloth, the 1 % snap; the smear's flow moves dirt and takes none, so it is
    // left out). Returns the share of the dirt taken; core: the share taken within 0.6 of the footprint of the passes' line (its
    // core), over coreTexels texels.
    static float ModelPasses(bool cloth, bool even, float reach, float offset, int passes, int frames, out float core, out int coreTexels)
    {
        const int n = 64;
        const float R = .008f;
        float r = reach * R, y = offset * R, strength = cloth ? ClothStrength : BrushStrength;
        var px = new float[n * n]; var pz = new float[n * n];
        var start = new float[n * n]; var alpha = new float[n * n]; var smear = new float[n * n];
        float total = 0f;
        for (int j = 0; j < n; j++)
            for (int i = 0; i < n; i++)
            {
                int k = j * n + i;
                px[k] = ((i + .5f) / n - .5f) * 2f * R;
                pz[k] = ((j + .5f) / n - .5f) * 2f * R;
                float rho = Hypot(px[k], pz[k]) / R;
                float a = even ? (rho <= 1f ? 1f : 0f) : .9f * SmoothStep(1f, .55f, rho);
                if (a < .05f) a = 0f;   // GrimeSpot.Paint: the faintest texels don't count
                start[k] = alpha[k] = a;
                total += a;
            }
        float taken = 0f, ends = R + r + .001f;
        for (int p = 0; p < passes; p++)
        {
            float from = p % 2 == 0 ? -ends : ends, to = -from;
            for (int f = 0; f < frames; f++)
            {
                float ax = from + (to - from) * f / frames, bx = from + (to - from) * (f + 1) / frames;
                float length = Math.Abs(bx - ax), dir = bx > ax ? 1f : -1f;
                for (int k = 0; k < start.Length; k++)
                {
                    if (start[k] <= 0f) continue;
                    float along = (px[k] - ax) * dir, d = Math.Abs(pz[k] - y);
                    float w = Falloff(d, r) * ChordShare(along, d, r, length);
                    if (w <= 0f) continue;
                    float smearing = 0f, cleaning = w;
                    if (cloth && smear[k] < 1f)
                    {
                        SmearSplit(smear[k], w, out smearing, out cleaning);
                        smear[k] = Math.Min(1f, smear[k] + SmearGain * smearing);
                    }
                    float before = alpha[k];
                    if (before <= 0f) continue;
                    float after = Math.Max(0f, before - start[k] * Removed(strength, smearing, cleaning));
                    if (after < .01f) after = 0f;
                    alpha[k] = after;
                    taken += before - after;
                }
            }
        }
        float corePainted = 0f, coreTaken = 0f;
        coreTexels = 0;
        for (int k = 0; k < start.Length; k++)
        {
            if (start[k] <= 0f || Math.Abs(pz[k] - y) > .6f * r) continue;
            coreTexels++;
            corePainted += start[k];
            coreTaken += start[k] - alpha[k];
        }
        core = corePainted > 0f ? coreTaken / corePainted : 0f;
        return total > 0f ? taken / total : 0f;
    }

    // DeviceGrime.WipeAt's dead zone, replayed on a path of contacts (metres; the surface's normal +y): the length it stamps, and the
    // share of one pass it gives a point at (probeX, 0, probeZ) beside the path (ChordShare summed over the stamped segments).
    static void DeadZoneRun(float[] xs, float[] ys, float[] zs, float probeX, float probeZ, float radius, out float stamped, out float share)
    {
        stamped = 0f;
        share = 0f;
        if (xs.Length == 0) return;
        float ax = xs[0], ay = ys[0], az = zs[0];
        bool any = false;
        for (int f = 1; f <= xs.Length; f++)
        {
            bool ending = f == xs.Length;
            int i = ending ? xs.Length - 1 : f;
            float travel = AlongSurface(xs[i] - ax, ys[i] - ay, zs[i] - az, 0f, 1f, 0f);
            if (!StampNow(travel, ending, any)) continue;
            // the segment in the surface's plane at the anchor, as DeviceGrime.StampSegment lays it
            float dx = xs[i] - ax, dz = zs[i] - az, len = (float)Math.Sqrt(dx * dx + dz * dz);
            if (len > 0f)
            {
                float ux = dx / len, uz = dz / len;
                float rx = probeX - ax, rz = probeZ - az;
                float along = rx * ux + rz * uz, d = Math.Abs(rx * uz - rz * ux);
                share += ChordShare(along, d, radius, len);
            }
            stamped += travel;
            ax = xs[i]; ay = ys[i]; az = zs[i];
            any = true;
        }
    }

    static void Check(bool ok, string what)
    {
        assertions++;
        if (!ok) throw new InvalidOperationException("Bench rules FAILED: " + what);
    }
#endif
}
