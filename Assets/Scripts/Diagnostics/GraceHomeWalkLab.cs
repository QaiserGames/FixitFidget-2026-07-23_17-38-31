using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.Rendering.Universal;

// ---------------------------------------------------------------------------
// GRACE'S NEW HOUSE, WALKED (lab; 16 Nov 2026; claude/grace-house-kitpass-design-2026-11-16.md §3, §7)
//
// Added by Fixit Fidget > Night > Grace's new house 4 (GraceHomeLab: the house built into the playing scene only, nobody home).
// Once the night has begun and the lab start has put Ace on the pavement at her door, it walks the house the way a player
// would steer (a direction on screen, turned by the camera's yaw: as Break-ins 3's walk check does):
//   1. E at her door, and in: the blink takes Ace into the house; the house view is on; the camera is with him at once (it would
//      otherwise fly 900 m: CafeViewMode.WarpToAce);
//   2. every one of Ace's ways (GraceHomePlan.AceWays: the hall to the cups, the front room loop, the kitchen loop, up the
//      stairs, the bedroom loop, the back loop), getting from one to the next by her ways round the house (GraceHomeWays, with
//      Ace's body): a leg where he makes no headway for 2.5 s is a problem (he's put at its end and goes on), and time in the
//      air on the stairs is measured;
//   3. back down and out through her front door: the blink puts him on her stoop, the house view off, the camera with him.
// Photos from the game's own cameras: the house view at each way, first person in each room. The end line:
// "[Grace's new house] Walk: PASS ..." or "[Grace's new house] Walk: FAILED, N problem(s) ...".
// ---------------------------------------------------------------------------
[DisallowMultipleComponent]
[DefaultExecutionOrder(10000)]   // its LateUpdate last: her lamps as the lab wants them when the frame is drawn
public sealed class GraceHomeWalkLab : MonoBehaviour
{
    const string Tag = "[Grace's new house] ";
    const float Reach = .35f, StuckAfter = 2.5f, LegSeconds = 30f, CameraNear = 40f;

    /// <summary>Which house is walked (the scene's own, or a copy of its prefab for the session): said in the report.</summary>
    [NonSerialized] public string what = "";

    bool lampsOn;
    GraceHouse house;
    CafeViewMode view;
    PlayerMovement mover;
    CharacterController capsule;
    Transform ace;
    GraceHomeWays[] ways;
    readonly StringBuilder report = new();
    string folder;
    int problems, photos;
    float worstAir;
    string worstAirWhere = "";

    IEnumerator Start()
    {
        house = GetComponent<GraceHouse>();
        float began = Time.realtimeSinceStartup;
        while (Time.realtimeSinceStartup - began < 180f)
        {
            NightWalk night = NightWalk.Instance;
            if (view == null) view = FindAnyObjectByType<CafeViewMode>();
            if (night != null && night.Active && view != null && house != null && house.door != null && !NightCycle.Blinking)
            {
                float ahead = house.door.Outside(view.transform.position);
                if (ahead > 1.5f && ahead < 3.5f) break;
            }
            yield return null;
        }
        folder = Path.Combine("Logs", "Night", "grace-home-walk-" + DateTime.Now.ToString("yyyyMMdd-HHmmss"));
        Directory.CreateDirectory(folder);
        report.AppendLine("GRACE'S NEW HOUSE, WALKED AT NIGHT " + DateTime.Now.ToString("yyyy-MM-dd HH:mm") + " (" + (what.Length > 0 ? what : "the house") + "; nobody home)");
        if (view == null || house == null || house.door == null)
        {
            Finish("the night, Ace or her door never came");
            yield break;
        }
        ace = view.transform;
        mover = ace.GetComponent<PlayerMovement>();
        capsule = ace.GetComponent<CharacterController>();
        ways = new[] { new GraceHomeWays(0), new GraceHomeWays(1) };
        // Nobody's home tonight: her routine stays on the house as it ships, and she's sent out for this night only (so Ace can walk
        // every room at a walk); her lamps are all on for the photos (LateUpdate), which with her out they wouldn't be.
        GraceAtHome resident = house.GetComponent<GraceAtHome>();
        if (resident != null && resident.isActiveAndEnabled)
        {
            resident.OutAllNight("the walk lab: nobody home, so Ace can walk every room");
            yield return null;
            yield return null;
            resident.enabled = false;   // out, and her lamps left to the lab for this session (the scene and the prefab aren't changed)
            Line(true, "her routine is on the house (GraceAtHome) and woke with it: sent out for this night and switched off for the walk; her lamps are on for the photos");
        }
        else Line(true, "no GraceAtHome on this house: nobody home; her lamps are on for the photos");
        lampsOn = true;
        // Her bedroom doors stand open (with her at home, GraceAtHome shuts them at bedtime and Ace opens them).
        foreach (string door in new[] { GraceHomeDoor.BedroomFromLanding, GraceHomeDoor.BedroomFromPhotoRoom })
            if (house.Door(door) != null) house.Door(door).SetNow(1f);
        yield return new WaitForSecondsRealtime(1.5f);
        yield return Photo("at-her-door", false, 0f);

        // 0. Her street front, from the pavement: her nets across her window, lit by her front room.
        report.AppendLine();
        report.AppendLine("Her street front:");
        Check(house.StreetNets != null, "her nets are drawn across her street window (nobody sees an empty shell behind the glass)");
        if (house.StreetNets != null)
        {
            Color glow = house.StreetNetsGlow;
            Check(glow.maxColorComponent > .05f, $"her nets glow with her front room's lamps (the lab has them on: {glow.r:0.00}, {glow.g:0.00}, {glow.b:0.00})");
            Vector3 w = house.StreetNets.bounds.center - ace.position;
            yield return Photo("first-person-her-street-window-from-the-pavement", true, Mathf.Atan2(w.x, w.z) * Mathf.Rad2Deg, 0f);
            // Her front room dark and a lamp on elsewhere in her house (her hall light: she's up, on her way to bed or just home): her
            // nets glow faintly, so her house is never dark from the street with her up and about (the QA read of 16 Nov, M1 and m2).
            lampsOn = false;   // the lab's own hold on her lamps, off for these two looks
            foreach (GraceHomeLamp l in house.lamps) if (l != null) l.Set(l.lampName == GraceAtHome.HallLightName);
            yield return null;
            yield return null;
            Color faint = house.StreetNetsGlow;
            Check(faint.maxColorComponent > .05f && faint.maxColorComponent < glow.maxColorComponent * .5f,
                $"with her front room dark and only her hall light on they glow faintly ({faint.r:0.00}, {faint.g:0.00}, {faint.b:0.00}): she's up, somewhere in her house");
            yield return Photo("first-person-her-street-window-faint-only-her-hall-light", true, Mathf.Atan2(w.x, w.z) * Mathf.Rad2Deg, 0f);
            foreach (GraceHomeLamp l in house.lamps) if (l != null) l.Set(false);
            yield return null;
            yield return null;
            Check(house.StreetNetsGlow.maxColorComponent < .01f, "and with every lamp of her house off they are dark");
            lampsOn = true;
            yield return null;
            yield return null;
        }

        // 1. In through her door.
        report.AppendLine();
        report.AppendLine("Through her front door:");
        // Up onto her stoop (E is offered there: GraceDoorZone), E, and in.
        Vector3 stoop = house.door.DoorwayPoint + house.door.Outward * 1.0f;
        float t0 = Time.time;
        while (Flat(stoop - ace.position).magnitude > .3f && Time.time - t0 < 8f)
        {
            Steer(stoop);
            yield return null;
        }
        Stop();
        yield return new WaitForSecondsRealtime(.4f);
        Check(house.DoorPromptShown, "on her stoop the way in is offered (\"" + house.DoorPrompt + "\")");
        house.LetAceIn();
        Check(house.LetIns == 1, $"E on her stoop let Ace in ({house.LetIns} time(s), {house.door.Outside(ace.position):0.00} m in front of her door)");
        Vector3 inside = house.door.DoorwayPoint - house.door.Outward * 1.2f;
        t0 = Time.time;
        while (house.BlinksIn == 0 && Time.time - t0 < 10f)
        {
            Steer(inside);
            yield return null;
        }
        Stop();
        Check(house.BlinksIn == 1, $"a walk in through her open door: the blink took Ace into the house ({house.BlinksIn} blink(s) in {Time.time - t0:0.0} s)");
        if (house.BlinksIn == 0)
        {
            yield return Photo("stuck-at-her-door", false, 0f);
            Finish("Ace never got through her door: nothing more to walk");
            yield break;
        }
        yield return CameraWatch("going in");
        Check(house.InCell(ace.position), "Ace is in her house (" + Where() + ")");
        Check(house.Viewing, "the house view is on");
        yield return Photo("just-inside-her-front-door", false, 0f);
        yield return Photo("first-person-down-her-hall", true, Yaw(1.6f, 5f), 4f);

        // 2. Ace's ways, ground floor then upstairs.
        report.AppendLine();
        report.AppendLine("Ace's ways (his body, standing, at the walking pace a player's stick asks):");
        foreach (var way in GraceHomePlan.AceWays)
        {
            // The plan draws "the hall to the cups" from her stoop: in her new house that stretch is the street's (the blink), so
            // the way here starts inside her front door.
            var points = new List<(float x, float y)>();
            foreach (var p in way.points) if (p.y < GraceHomePlan.D - .5f) points.Add(p);
            if (points.Count == 0) continue;
            yield return Go(way.storey, points[0].x, points[0].y, "to the start of " + way.name);
            yield return Photo("way-" + Safe(way.name), false, 0f);
            for (int i = 1; i < points.Count; i++)
            {
                var p = points[i];
                yield return Leg(way.storey, p.x, p.y, $"{way.name}, point {i + 1}");
                if (i == points.Count / 2)
                {
                    var next = points[Mathf.Min(i + 1, points.Count - 1)];
                    yield return Photo("first-person-" + Safe(way.name), true, Yaw(next.x, next.y), 6f);
                }
            }
        }
        // From above, from four sides, on each floor: what stands between the camera and Ace must be out of the way (the walls' tops,
        // what hangs on them, her stairs, the street's houses): the photos are looked at.
        report.AppendLine();
        report.AppendLine("The house view from four sides (photos):");
        foreach (var (floorNo, spotX, spotY, spot) in new[] { (1, 3.0f, 10.0f, "upstairs-her-bedroom"), (0, 1.8f, 7.0f, "the-hall-by-her-stairs"), (0, 3.2f, 12.2f, "her-front-room") })
        {
            yield return Go(floorNo, spotX, spotY, "to " + spot + " for the views");
            for (int side = 0; side < 4; side++)
            {
                view.OrbitTo(house.houseYaw + side * 90f, house.housePitch, house.houseDistance);
                yield return new WaitForSecondsRealtime(1.6f);
                yield return Photo($"view-{spot}-side-{side + 1}", false, 0f);
            }
            view.OrbitTo(house.houseYaw, house.housePitch, house.houseDistance);
            yield return new WaitForSecondsRealtime(1.2f);
        }

        // Her kitchen counter is solid: a push straight at it leaves Ace standing in front of it (his head out of her cupboards).
        report.AppendLine();
        report.AppendLine("Her kitchen:");
        float counterFront = 0f, counterX = 4.9f;
        foreach (var f in GraceHomePlan.Furniture) if (f.name == "counter") counterFront = f.y1;
        yield return Go(0, counterX, counterFront + .75f, "to her counter");
        float pushed = Time.time;
        while (Time.time - pushed < 1.6f)
        {
            Steer(house.World(counterX, -2f));
            yield return null;
        }
        Stop();
        float radius = capsule != null ? capsule.radius * Mathf.Abs(ace.lossyScale.x) : .38f;
        float stoodAt = house.Plan(view.AceFeet).y;
        Check(counterFront > 0f && stoodAt > counterFront + radius - .06f,
              $"a push at her counter leaves Ace in front of it (his middle {stoodAt:0.00} m from the back wall; her counter's front at {counterFront:0.00}, his body {radius:0.00} m)");
        yield return Photo("first-person-at-her-counter", true, Yaw(6.15f, .3f), 0f);

        // Her cups' cupboard opens for Ace: standing at it, its door swings open (what he takes is seen before it is taken); a
        // step away, it is shut again.
        if (house.cupsDoor != null)
        {
            yield return Go(0, GraceHouse.CellCupsShelf.x, counterFront + .55f, "to her cups' cupboard");
            yield return new WaitForSecondsRealtime(.7f);
            Check(house.CupsDoorOpen > .95f, $"her cups' cupboard opens for Ace as he stands at it (open {house.CupsDoorOpen:0.00})");
            yield return Photo("first-person-her-cups-cupboard-open", true, Yaw(GraceHouse.CellCupsShelf.x, GraceHouse.CellCupsShelf.y), -24f);
            yield return Go(0, counterX - .6f, counterFront + .75f, "a step away from her cupboard");
            yield return new WaitForSecondsRealtime(.6f);
            Check(house.CupsDoorOpen < .05f, $"...and shuts as he steps away (open {house.CupsDoorOpen:0.00})");
        }
        else Line(true, "her cups' cupboard has no door of its own in this build (the kitchen run is a stand-in)");

        // Her lamps light their own rooms (a lamp with no shadow used to shine through her walls and floors, so the dark room
        // beside a lit one showed lit, where her eyes find it dark). Counted here; and with only her kitchen's light on, her
        // dining room behind the wall is photographed from above and through the doorway: it must be dark.
        report.AppendLine();
        report.AppendLine("Her lamps light their own rooms:");
        int parts = 0, bare = 0;
        foreach (Renderer part in house.GetComponentsInChildren<Renderer>(true))
        {
            if (part == null || (house.streetCopies != null && part.transform.IsChildOf(house.streetCopies))) continue;
            if (part.transform.IsChildOf(ace)) continue;
            if (part.name.EndsWith(GraceHouse.MoonStop, StringComparison.Ordinal)) continue;   // never drawn: the moon's casters carry no room's layer
            parts++;
            if ((part.renderingLayerMask & GraceHouse.AllRoomLayers) == 0u) bare++;
        }
        Check(parts > 100 && bare * 20 <= parts, $"what her house is made of carries its room's light layer: {parts - bare} of {parts} parts ({bare} are lit by every lamp)");
        int lit = 0, ownRoom = 0, everyRoom = 0;
        var wrong = new List<string>();
        foreach (GraceHomeLamp l in house.lamps)
        {
            if (l == null || l.source == null) continue;
            lit++;
            uint has = (uint)l.source.GetUniversalAdditionalLightData().renderingLayers, should = l.Layers;
            if (should == 0u || has != should) wrong.Add($"{l.lampName} ({l.room}: lights {has:X}, should light {should:X})");
            else if (should == GraceHouse.AllRoomLayers) everyRoom++;
            else ownRoom++;
        }
        Check(wrong.Count == 0 && lit > 0, wrong.Count == 0
            ? $"each of her {lit} lamps lights its own room: {ownRoom} their room alone, {everyRoom} every room (they cast a shadow, so her walls stop them)"
            : "a lamp lights the wrong rooms: " + string.Join("; ", wrong));
        uint kitchenLayer = 1u << GraceHouse.LightLayerOf("Kitchen"), worn = 0u;
        foreach (Renderer part in ace.GetComponentsInChildren<Renderer>(true)) if (part != null) worn |= part.renderingLayerMask & GraceHouse.AllRoomLayers;
        Check(worn == kitchenLayer, $"Ace takes the room he stands in: in her kitchen he is lit by her kitchen's lamps (his layers {worn:X}, her kitchen's {kitchenLayer:X})");
        lampsOn = false;
        foreach (GraceHomeLamp l in house.lamps) if (l != null) l.Set(l.lampName == GraceAtHome.KitchenLightName);
        yield return Go(0, 3.4f, 2.6f, "to the side of her island (on his kitchen way)");
        yield return new WaitForSecondsRealtime(.4f);
        yield return Photo("view-only-her-kitchen-light", false, 0f);
        yield return Photo("first-person-only-her-kitchen-light-toward-her-dining-room", true, Yaw(3.6f, 8f), 0f);
        Line(true, "photos with only her kitchen's light on: her dining room, behind the wall, must be dark (look at view-only-her-kitchen-light)");
        yield return WhatLightsHerDarkHouse();
        lampsOn = true;
        yield return null;

        // Out of her bay: the street as it is (copied round the house), and the frame time with it all in view.
        yield return Go(0, 5.4f, 12.9f, "to her bay");
        yield return Photo("first-person-out-of-her-bay", true, Yaw(5.4f, 30f), 0f);
        yield return FrameTime("in her front room (the house view)", 8f);

        // A look down from the half landing at her front door (the scare's view, two treads down the upper flight is hers).
        yield return Go(0, 1.6f, 10.0f, "back down to the hall");
        Line(true, $"time in the air at most {worstAir:0.00} s{(worstAirWhere.Length > 0 ? " (" + worstAirWhere + ")" : "")}");
        if (worstAir > .6f) Check(false, "Ace fell for more than 0.6 s somewhere (a gap in the floor or the stairs)");

        // 3. Out through her front door.
        report.AppendLine();
        report.AppendLine("Out through her front door:");
        int doorLines = house.DoorLines;
        var gap = GraceHouse.FrontDoorGap;
        float x = (gap.from + gap.to) * .5f;
        yield return Go(0, x, GraceHomePlan.D - 1.0f, "to her front door, inside");
        t0 = Time.time;
        Vector3 out1 = house.World(x, GraceHomePlan.D + .5f);
        while (house.BlinksOut == 0 && Time.time - t0 < 10f)
        {
            Steer(out1);
            yield return null;
        }
        Stop();
        Check(house.BlinksOut == 1, $"her front door opened as Ace came to it, and the blink put him outside ({house.BlinksOut} blink(s) in {Time.time - t0:0.0} s)");
        yield return CameraWatch("coming out");
        float outside = house.door.Outside(ace.position);
        Check(!house.InCell(ace.position) && outside > .3f && outside < 2.2f, $"Ace is on her stoop, {outside:0.00} m in front of her street door");
        Check(!house.Viewing, "the house view is off");
        yield return new WaitForSecondsRealtime(1.2f);
        Check(house.DoorLines == doorLines, $"her door said nothing as Ace came out onto her stoop ({house.DoorLines - doorLines} line(s){(house.DoorLines != doorLines ? ": \"" + house.DoorLine + "\"" : "")})");
        yield return Photo("out-on-her-stoop", false, 0f);
        Finish(null);
    }

    // ================================================================== the moon stays outside (16 Nov 2026)

    // With every lamp of hers off, whatever is lit on her ground floor is lit by something that is not hers: in the play photos
    // of 16 Nov pale shards lay across her dark hall by her front door and across her bedroom by its bay, read twice wrongly
    // from the photos (her door's glass not fading; then the moon through the glass). So the lab measures it: a camera under her
    // ground floor's ceiling looks straight down on the whole floor (her street wall at the top of the picture, the plan's x
    // running right to left), and counts what is bright as it is, then with one thing changed at a time: the moon off; the copied
    // street's lights off; her house's meshes casting from both faces; a shadow-only box standing in her street wall. The
    // pictures are kept beside the report (moon-*.png): where the light lies says where it comes in (it said: her outside walls
    // are faces, open at the corners and round every window and door; GraceHomeBuild.MoonShell). The check: as built, with the
    // moon up, next to nothing of her floor is bright.
    // The camera sees as far as the game's own (its far plane, 80 m): URP draws the moon's shadows no further than a camera's
    // far plane, and a probe that saw 4 m had shadows only in a ring under itself.
    readonly float[] probe = new float[2];

    IEnumerator WhatLightsHerDarkHouse()
    {
        report.AppendLine();
        report.AppendLine("With her lamps off, what lights her ground floor (a camera under her ceiling looking down; her street wall at the top):");
        lampsOn = false;
        foreach (GraceHomeLamp l in house.lamps) if (l != null) l.Set(false);
        yield return null;
        // 16 Nov 2026 (the night's look): in her dark rooms Ace keeps the people's moon (MoonOnPeople), so he is made out where he
        // was "only his ring" (the ledger). Then that moon is set aside while her floor is measured: it lights bodies, never her
        // floor, and Ace stands on it (the first run with it counted his own lit shirt as 0.20% of her floor).
        yield return AceIsMadeOutInHerDark();
        float people = CafeDaylight.NightLook.People;
        CafeDaylight.NightLook.People = 0f;
        yield return null;
        yield return null;
        report.AppendLine($"      (the people's own moon, {people:0.00}, is set aside for this measure and put back after it)");
        const float x0 = -.3f, x1 = GraceHomePlan.W + .3f, y0 = -.3f, y1 = GraceHomePlan.D + .9f;
        var rt = new RenderTexture(688, 1216, 24, RenderTextureFormat.ARGB32) { name = "Moon probe" };   // 8.6 x 15.2 m, 80 px a metre
        probeX0 = x0; probeX1 = x1; probeY0 = y0; probeY1 = y1;
        var go = new GameObject("Moon probe (the walk lab)") { hideFlags = HideFlags.DontSave };
        var cam = go.AddComponent<Camera>();
        cam.orthographic = true;
        cam.orthographicSize = (y1 - y0) * .5f;
        cam.aspect = (x1 - x0) / (y1 - y0);
        cam.nearClipPlane = .02f;
        cam.farClipPlane = 80f;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = Color.black;
        cam.allowHDR = false;
        cam.targetTexture = rt;
        go.transform.position = house.World((x0 + x1) * .5f, (y0 + y1) * .5f, GraceHomePlan.Ceil0 - .08f);
        go.transform.rotation = Quaternion.LookRotation(-house.transform.up, house.transform.forward);

        // What could light it: every directional light that is on (the moon), and the lights of the street copied round her house.
        var moons = new List<Light>();
        var streetLights = new List<Light>();
        foreach (Light l in FindObjectsByType<Light>(FindObjectsInactive.Exclude))
        {
            if (l == null || !l.enabled || l.intensity <= 0f) continue;
            if (l.type == LightType.Directional) moons.Add(l);
            else if (house.streetCopies != null && l.transform.IsChildOf(house.streetCopies)) streetLights.Add(l);
        }
        foreach (Light m in moons)
        {
            Vector3 from = house.transform.InverseTransformDirection(-m.transform.forward);   // toward the light, in her house's own axes
            float rise = Mathf.Asin(Mathf.Clamp(from.y, -1f, 1f)) * Mathf.Rad2Deg;
            report.AppendLine($"      a directional light: \"{m.name}\", intensity {m.intensity:0.00}, shadows {m.shadows}, {rise:0}° up; it comes from plan " +
                              $"({-from.x:0.00}, {from.z:0.00}) (x, y: her street wall is +y); colour {m.color.r:0.00}, {m.color.g:0.00}, {m.color.b:0.00}");
        }
        report.AppendLine($"      {streetLights.Count} light(s) of the copied street are on round her house");

        yield return Bright(cam, rt, "moon-0-as-built");
        float asBuilt = probe[1], asBuiltMean = probe[0];
        // 1. The moon off.
        foreach (Light m in moons) m.enabled = false;
        yield return Bright(cam, rt, "moon-1-the-moon-off");
        float moonOff = probe[1];
        int stillOn = 0;
        foreach (Light m in moons) if (m != null && m.enabled) stillOn++;
        if (stillOn > 0) report.AppendLine($"      ({stillOn} of them had been switched on again by the time the picture was taken: the trial didn't hold)");
        foreach (Light m in moons) m.enabled = true;
        // 2. The copied street's lights off.
        foreach (Light s in streetLights) s.enabled = false;
        yield return Bright(cam, rt, "moon-2-the-street-lights-off");
        float streetOff = probe[1];
        foreach (Light s in streetLights) s.enabled = true;
        // 3. Her house's meshes casting from both faces.
        var twoSided = new List<Renderer>();
        foreach (Renderer r in house.GetComponentsInChildren<Renderer>(true))
        {
            if (r == null || r.shadowCastingMode != UnityEngine.Rendering.ShadowCastingMode.On) continue;
            if (house.streetCopies != null && r.transform.IsChildOf(house.streetCopies)) continue;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.TwoSided;
            twoSided.Add(r);
        }
        yield return Bright(cam, rt, "moon-3-casting-from-both-faces");
        float bothFaces = probe[1];
        foreach (Renderer r in twoSided) if (r != null) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
        // 4. A closed box in her street wall, inside its thickness, floor to roof, never drawn (the trial that found the corners:
        // it stopped all but two thin lines either side of itself).
        GameObject shell = GameObject.CreatePrimitive(PrimitiveType.Cube);
        shell.name = "A box in her street wall (the walk lab's trial)";
        shell.hideFlags = HideFlags.DontSave;
        if (shell.TryGetComponent(out Collider solid)) Destroy(solid);
        shell.transform.SetParent(house.transform, false);
        float top = GraceHomePlan.Up + GraceHomePlan.Ceil1;
        shell.transform.localPosition = new Vector3(-GraceHomePlan.W * .5f, top * .5f, GraceHomePlan.D + GraceHomePlan.ExtT * .5f);
        shell.transform.localScale = new Vector3(GraceHomePlan.W + GraceHomePlan.ExtT * 2f, top, GraceHomePlan.ExtT - .04f);
        if (shell.TryGetComponent(out Renderer sr)) sr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly;
        yield return Bright(cam, rt, "moon-4-a-box-in-her-street-wall");
        float withShell = probe[1];
        Destroy(shell);
        yield return Bright(cam, rt, "moon-5-as-built-again");
        float again = probe[1];

        report.AppendLine($"      bright there (a pixel brighter than {BrightFrom} of 255): as built {asBuilt:0.00}% (mean {asBuiltMean:0.0}); the moon off {moonOff:0.00}%; " +
                          $"the copied street's lights off {streetOff:0.00}%; her meshes casting from both faces {bothFaces:0.00}%; a box in her street wall {withShell:0.00}%; " +
                          $"as built again {again:0.00}%");
        Check(asBuilt < MoonMayLight, $"with her lamps off and the moon up, her ground floor is dark: {asBuilt:0.00}% of it is bright (the bar: under {MoonMayLight:0.00}%; " +
                                      $"with the moon off {moonOff:0.00}%): the moon stays outside");
        cam.targetTexture = null;
        Destroy(go);
        rt.Release();
        Destroy(rt);
        CafeDaylight.NightLook.People = people;
    }

    // His figure in her dark kitchen, from the house view, as the night look's sweep measures it in the street's dark: his own
    // pixels (the view with him against the same view with him set aside), each against the pixel of floor behind it: he is made
    // out when 250 px of him or more stand 3 to 1 (NightLookMeasure.MadeOut; the sweep's header says why an area and not a share).
    IEnumerator AceIsMadeOutInHerDark()
    {
        Camera cam = Camera.main;
        if (cam == null || view == null) yield break;
        if (MoonOnPeople.Instance != null) MoonOnPeople.Instance.Settle();   // her lamps have only just gone off
        yield return new WaitForSecondsRealtime(.3f);
        bool onScreen = NightLookMeasure.AceBox(cam, view, out RectInt box);
        yield return new WaitForEndOfFrame();
        Texture2D shot = ScreenCapture.CaptureScreenshotAsTexture();
        int w = shot.width, h = shot.height;
        Color32[] px = shot.GetPixels32();
        bool[] hud = NightLookMeasure.HudMask(w, h);
        string file = $"{++photos:00}-view-her-dark-kitchen-ace-by-the-peoples-moon.png";
        File.WriteAllBytes(Path.Combine(folder, file), shot.EncodeToPNG());
        Destroy(shot);
        report.AppendLine($"      photo {file} (the house view, her lamps off; {Where()})");
        view.AceSetAside = true;
        yield return null;
        yield return new WaitForEndOfFrame();
        Texture2D aside = ScreenCapture.CaptureScreenshotAsTexture();
        view.AceSetAside = false;
        Color32[] without = aside.GetPixels32();
        Destroy(aside);
        yield return null;
        if (!onScreen || without.Length != px.Length)
        {
            Line(true, "Ace's box is not whole on screen in the house view here: his figure is not measured");
            yield break;
        }
        bool[] own = NightLookMeasure.ChangedIn(px, without, w, h, box, hud);
        NightLookMeasure.Stats figure = NightLookMeasure.Measure(px, w, h, null, null, null, own);
        NightLookMeasure.Stats behind = NightLookMeasure.Measure(without, w, h, null, null, null, own);
        float contrast = NightLookMeasure.Contrast(figure.p75, behind.median);
        float madeOut = NightLookMeasure.MadeOut(px, without, own, w, h);
        MoonOnPeople moon = MoonOnPeople.Instance;
        Check(madeOut >= NightLookMeasure.MadeOutArea,
            $"in her dark kitchen Ace is made out from the house view: {madeOut:0} px of him stand 3 to 1 against the floor behind them " +
            $"({NightLookMeasure.MadeOutArea:0} or more, of a 1920 x 1080 frame; {figure.pixels} px of him in all, his upper quarter {figure.p75:0.0} on a floor of " +
            $"{behind.median:0.0}: {contrast:0.0} to 1; " + (moon != null ? moon.Describe() : "no MoonOnPeople in the scene") + ")");
    }

    const int BrightFrom = 28;
    const float MoonMayLight = .05f;   // % of her floor (about 110 m2: 0.05% is a hand's breadth): a hairline at a wall's foot at most, never a shape
    float probeX0, probeX1, probeY0, probeY1;

    // The probe's picture, kept, and how much of her floor in it is bright: probe[0] the mean (0 to 255), probe[1] the share of
    // bright pixels (%), both counted inside her walls only (the pavement in front of her street wall is the moon's by right).
    // The picture's right is the plan's low x (the camera looks down with her street wall at the top).
    IEnumerator Bright(Camera cam, RenderTexture rt, string name)
    {
        yield return null;
        yield return null;
        yield return new WaitForEndOfFrame();
        RenderTexture before = RenderTexture.active;
        RenderTexture.active = rt;
        var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
        tex.Apply();
        RenderTexture.active = before;
        Color32[] px = tex.GetPixels32();
        long sum = 0;
        int bright = 0, counted = 0;
        float bx0 = float.PositiveInfinity, bx1 = float.NegativeInfinity, by0 = float.PositiveInfinity, by1 = float.NegativeInfinity;
        for (int row = 0; row < rt.height; row++)
        {
            float y = Mathf.Lerp(probeY0, probeY1, (row + .5f) / rt.height);
            if (y > GraceHomePlan.D - .12f || y < .12f) continue;   // her street and back walls, and what is outside them
            for (int col = 0; col < rt.width; col++)
            {
                float x = Mathf.Lerp(probeX1, probeX0, (col + .5f) / rt.width);
                if (x < .12f || x > GraceHomePlan.W - .12f) continue;
                Color32 p = px[row * rt.width + col];
                int luma = (p.r * 54 + p.g * 183 + p.b * 19) >> 8;
                sum += luma;
                counted++;
                if (luma <= BrightFrom) continue;
                bright++;
                bx0 = Mathf.Min(bx0, x); bx1 = Mathf.Max(bx1, x); by0 = Mathf.Min(by0, y); by1 = Mathf.Max(by1, y);
            }
        }
        probe[0] = counted > 0 ? (float)sum / counted : 0f;
        probe[1] = counted > 0 ? 100f * bright / counted : 0f;
        File.WriteAllBytes(Path.Combine(folder, name + ".png"), tex.EncodeToPNG());
        Destroy(tex);
        report.AppendLine($"      {name}.png: {probe[1]:0.00}% of her floor there bright, mean {probe[0]:0.0}" +
                          (bright > 0 ? $"; the bright lies within plan x {bx0:0.0}-{bx1:0.0}, y {by0:0.0}-{by1:0.0}" : ""));
    }

    // Her lamps on for the photos, whoever switched them this frame (her routine, with her out, has them off).
    void LateUpdate()
    {
        if (!lampsOn || house == null) return;
        foreach (GraceHomeLamp l in house.lamps)
            if (l != null && l.source != null && !l.source.enabled) l.Set(true);
    }

    IEnumerator FrameTime(string where, float seconds)
    {
        int frames = 0;
        float worst = 0f, began = Time.realtimeSinceStartup;
        while (Time.realtimeSinceStartup - began < seconds)
        {
            yield return null;
            frames++;
            worst = Mathf.Max(worst, Time.unscaledDeltaTime);
        }
        float average = (Time.realtimeSinceStartup - began) / Mathf.Max(1, frames);
        Line(true, $"frame time {where}: {average * 1000f:0.0} ms on average ({1f / Mathf.Max(1e-4f, average):0} a second), the worst of {frames} frames {worst * 1000f:0} ms");
    }

    // ------------------------------------------------------------------ walking

    // To a point of the plan by her ways round the house (with Ace's body), across the stairs if it's on the other floor.
    IEnumerator Go(int storey, float x, float y, string what)
    {
        Vector3 at = house.Plan(view.AceFeet);
        int from = at.z > GraceHomePlan.Up - .6f ? 1 : 0;
        // Her ways' grid with a body a little slimmer than Ace's (the plan's 0.34 m: walks.py's), so the stations at the foot and the top of
        // the stairs are on it; his capsule slides along whatever it brushes, as a player's does.
        var route = GraceHomeWays.Route(ways, from, at.x, at.y, storey, x, y, .34f);
        if (route == null)
        {
            Line(false, $"{what}: no way round the house from plan {at.x:0.00}, {at.y:0.00} (storey {from}) to {x:0.00}, {y:0.00} (storey {storey}); walked straight");
            problems++;
            yield return Leg(storey, x, y, what);
            yield break;
        }
        foreach (var p in route)
            yield return Leg(p.storey, p.x, p.y, what, p.h);
    }

    IEnumerator Leg(int storey, float x, float y, string what, float h = float.NaN)
    {
        float z = float.IsNaN(h) ? (storey == 0 ? 0f : GraceHomePlan.Up) : h;
        Vector3 target = house.World(x, y, z);
        float start = Time.time, bestAt = Time.time, best = Flat(target - ace.position).magnitude, air = 0f;
        while (Time.time - start < LegSeconds)
        {
            Vector3 to = Flat(target - ace.position);
            float d = to.magnitude;
            if (d <= Reach) break;
            if (d < best - .03f) { best = d; bestAt = Time.time; }
            else if (Time.time - bestAt > StuckAfter)
            {
                Line(false, $"{what}: stuck {best:0.00} m short of plan {x:0.00}, {y:0.00} for {StuckAfter:0.0} s at {Where()}; put there");
                problems++;
                Put(target);
                break;
            }
            Steer(target);
            air = capsule != null && !capsule.isGrounded ? air + Time.deltaTime : 0f;
            if (air > worstAir) { worstAir = air; worstAirWhere = what; }
            yield return null;
        }
        Stop();
    }

    // The way a player steers: a direction on screen, turned by the camera's yaw; slower as the point comes up.
    void Steer(Vector3 target)
    {
        if (mover == null) return;
        Vector3 to = Flat(target - ace.position);
        float d = to.magnitude;
        if (d < 1e-3f) { Stop(); return; }
        Vector3 local = Quaternion.Inverse(Quaternion.Euler(0f, view.MovementYaw, 0f)) * (to / d);
        float pace = Mathf.Clamp(d / 1.2f, .45f, 1f);
        mover.ScriptedInput = new Vector2(local.x, local.z) * pace;
    }

    void Stop()
    {
        if (mover != null) mover.ScriptedInput = Vector2.zero;
    }

    void Put(Vector3 floor)
    {
        bool was = capsule != null && capsule.enabled;
        if (capsule != null) capsule.enabled = false;
        float lift = capsule != null ? capsule.height * .5f - capsule.center.y + .05f : 1.05f;
        ace.position = floor + Vector3.up * lift;
        if (capsule != null) capsule.enabled = was;
    }

    static Vector3 Flat(Vector3 v) { v.y = 0f; return v; }

    float Yaw(float x, float y)
    {
        Vector3 d = Flat(house.World(x, y) - ace.position);
        if (house.InCell(ace.position) == false) d = Flat(house.Street(x, y) - ace.position);
        return d.sqrMagnitude < 1e-6f ? view.MovementYaw : Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
    }

    string Where()
    {
        Vector3 p = house.Plan(view.AceFeet);
        return $"plan {p.x:0.00}, {p.y:0.00}, {p.z:0.00} m up ({(house.InCell(ace.position) ? "in the house" : "in the street")})";
    }

    // The camera through a blink: for a second after it, never further than CameraNear from Ace (a fly would be hundreds of metres).
    IEnumerator CameraWatch(string what)
    {
        while (NightCycle.Blinking) yield return null;
        float far = 0f, until = Time.realtimeSinceStartup + 1f;
        while (Time.realtimeSinceStartup < until)
        {
            if (view.isometricCamera != null) far = Mathf.Max(far, Vector3.Distance(view.isometricCamera.transform.position, ace.position));
            yield return null;
        }
        Check(far < CameraNear, $"{what}: the camera stayed with Ace (at most {far:0.0} m from him in the second after the blink)");
    }

    // ------------------------------------------------------------------ photos and the report

    IEnumerator Photo(string name, bool firstPerson, float yaw, float pitch = 0f)
    {
        if (firstPerson && view.SetFirstPerson(true))
        {
            view.LookTo(yaw, pitch);
            yield return new WaitForSecondsRealtime(1.1f);
        }
        string file = $"{++photos:00}-{name}.png";
        ScreenCapture.CaptureScreenshot(Path.Combine(folder, file));
        yield return new WaitForEndOfFrame();
        yield return null;
        report.AppendLine($"      photo {file} ({(firstPerson ? "first person" : "the house view")}; {Where()})");
        if (firstPerson)
        {
            view.SetFirstPerson(false);
            yield return new WaitForSecondsRealtime(.9f);
        }
    }

    void Check(bool ok, string line)
    {
        if (!ok) problems++;
        Line(ok, line);
    }

    void Line(bool ok, string line) => report.AppendLine((ok ? "  ok       " : "  PROBLEM  ") + line);

    static string Safe(string s)
    {
        var b = new StringBuilder();
        foreach (char ch in s) b.Append(char.IsLetterOrDigit(ch) ? char.ToLowerInvariant(ch) : '-');
        return b.ToString().Trim('-');
    }

    void Finish(string failedBecause)
    {
        Stop();
        if (failedBecause != null) { problems++; report.AppendLine("PROBLEM: " + failedBecause); }
        report.AppendLine();
        report.AppendLine(problems == 0 ? "PASS" : problems + " problem(s)");
        string path = folder != null ? Path.Combine(folder, "report.txt") : null;
        if (path != null) File.WriteAllText(path, report.ToString());
        string line = Tag + (problems == 0 ? "Walk: PASS. " : $"Walk: FAILED, {problems} problem(s). ") + (folder ?? "") + "\n" + report;
        if (problems == 0) Debug.Log(line); else Debug.LogError(line);
        enabled = false;
    }
}
