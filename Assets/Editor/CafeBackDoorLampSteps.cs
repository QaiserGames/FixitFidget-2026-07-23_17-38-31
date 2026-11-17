#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;
using Shared = CafeRedesignShared;
using Run = CafeRedesignShared.Run;

// ---------------------------------------------------------------------------
// DOOR 1: THE LAMP OVER THE BACK DOOR (16 Nov 2026; Round 2 of the holes ledger: a flaw the lead flagged on his own work)
//
// Every night opens inside the café's back door, and on that door hangs the story's stake: the mortgage's FINAL NOTICE, its
// hang tag and the STAFF ONLY plate. The night's look of 16 Nov (CafeDaylight.NightLook: the ambient x0.4, so the street is
// dark) reaches the inside of the café too, where the café's own lights are at 15% by night: in the Night 0 lab's photo 02f
// ("opens in first person facing the door") the notice's paper went from luma 32 (15 Nov: dim, but read) to 16 (not read).
// The fix is the one a closed café has: a small lamp left on over the back door.
//
//   Fixit Fidget > Cafe redesign > Door 1 0 - Check first (read-only)
//   Fixit Fidget > Cafe redesign > Door 1 1 - The lamp over the back door (scene)
//   Fixit Fidget > Cafe redesign > Door 1 1 - Undo (scene)
//
// What it adds, all under one group ("Door 1 - the lamp over the back door"):
//   * the house kit's coach lantern (HK_PorchLantern, a piece he owns: black iron, a warm glass that glows as built) on the
//     bare plaster over the back door (Bar 2 took the old clock from there), centred on the door, its foot LanternGap over
//     the door frame's top. Stood by its own box, as measured: its back on the wall's face, turned so it stands out into the
//     room. No collider, heads walk under it, and as a thing high on the back wall it fades with that wall (CutawayWall).
//   * one spot light, on at night only (NightWalk.nightOnly, as the bins' lamp outside is). It stands where a picture light
//     would, not in the bulb (as the menu board's light does, Bar 2): LightAhead in front of the door's leaf, LightAboveFrame
//     over its frame, aimed at the notice. A light without shadows goes through walls, and Ace stands a metre behind this
//     door, outside, every night: so this one casts shadows (the wall and the door stop it, as they would), its reach is
//     short as well, and the checks follow its rays to Ace's place outside, the dumpster's lids and the pavement: every one
//     is stopped by something that casts a shadow. The night's dark-street photos stay as they were.
//   * the night's first view in first person looks 5° below level, not 8 (CafeViewMode's Night Opening Look): at 8 the
//     notice's letterhead stood under the HUD's sky badge; at 5 the whole notice stands between the badge and the caption.
// Nothing else changes: no mechanic, no route, nothing by day but a lantern on the wall.
//
// Runs through CafeRedesignShared.Step (the survey first and it changes nothing; one undo group and a record on the café's
// root; the checks after, and any FAIL puts everything back; never saved). The proof at night is the Night 0 lab's
// (NightZeroCheck): photo 02f with its check that the notice reads, and the four dark-street photos.
// ---------------------------------------------------------------------------
internal static class CafeBackDoorLampSteps
{
    public const string Title = "Door 1 - The lamp over the back door";
    const string Label = "door-1";
    const string MenuRoot = "Fixit Fidget/Cafe redesign/";
    const string MenuCheck = MenuRoot + "Door 1 0 - Check first (read-only)";
    const string MenuDo = MenuRoot + "Door 1 1 - The lamp over the back door (scene)";
    const string MenuUndo = MenuRoot + "Door 1 1 - Undo (scene)";

    // ---- the table: every number of this step (change one here; nothing else needs reading) ----
    const float LanternGap = .26f;          // the lantern's foot, this far over the door frame's top (m)
    const float LightAhead = .50f;          // the night light: this far in front of the door's leaf (m)...
    const float LightAboveFrame = .28f;     // ...and this far over the door frame's top (m)
    const float LightAngle = 76f;           // the spot's whole angle, degrees (its inner cone is 0.6 of it: Shared.MakeLight)
    const float LightRange = 2.0f;          // its reach (m): short of the floor
    const float LightIntensity = .26f;      // (the bins' lamp outside is 9 over 7 m; the menu board's picture light .5 over 1.6 m)
    const float OpeningLook = 5f;           // the night's first view in first person looks this far below level (it was 8: the notice's
                                            // letterhead stood under the HUD's sky badge; 3° less puts the whole notice between the badge and the caption)
    static readonly Color LightColour = new Color(1f, .80f, .56f);   // the street lamps' warm (NightWalkSteps.LampColour)

    // ---- what the checks hold it to ----
    const float OnNoticeMin = .05f;         // the least on the notice's middle (URP's own count: intensity x cone x range / d², x the door's angle)
    const float TopToFootMax = 6f;          // the notice's top may get this many times its foot, no more (a lamp from above, not a glare)
    const float OutsideCounts = .002f;      // outside the wall, light under this is none; over it, its ray must be stopped by a shadow caster
    const float OutsideCap = .05f;          // and even unstopped it would be no more than this (the reach is short as well)
    const float OverTheDoorShare = .25f;    // the plaster right over the door's frame gets this share of the notice's middle, no more (no hot patch)
    const float HeadRoom = 2.2f;            // the lantern's foot at least this high (m): heads walk under it

    public const string GroupName = "Door 1 - the lamp over the back door";
    public const string LanternName = "Back door lamp (the coach lantern over the back door, inside)";
    public const string LightName = "Back door lamp light (night only: on the final notice)";
    const string DoorPath = "24 - The bins (Night 0)/Back door (inside)";
    const string LanternPiece = "HK_PorchLantern";

    // ================================================================== menus

    [MenuItem(MenuCheck)]
    static void CheckFirst() => Shared.Check(Title, Label + "-check", run =>
    {
        Plan p = Survey(run);
        run.Line();
        if (Shared.Done(run, Title))
        {
            run.Line("Done in this scene. The lamp as it stands:");
            Verify(run, p);
        }
        else run.Info("Not done in this scene yet. Door 1 1 hangs the lantern and makes its night light as the survey says.");
    });

    [MenuItem(MenuDo)]
    static void HangTheLamp()
    {
        Plan plan = null;
        Shared.Step(Title, Label, run => plan = Survey(run), run => Change(run, plan), run => Photos(run, plan),
                    guards: false, rebake: false, roomPhotos: false);
    }

    [MenuItem(MenuUndo)]
    static void UndoTheLamp() => Shared.UndoStep(Title, Label, rebake: false);

    [MenuItem(MenuCheck, true)]
    [MenuItem(MenuDo, true)]
    [MenuItem(MenuUndo, true)]
    static bool NotPlaying() => !EditorApplication.isPlayingOrWillChangePlaymode;

    // ================================================================== the survey (nothing changes here)

    sealed class Plan
    {
        public Transform door, notice, plate;
        public Bounds doorBox, noticeBox, plateBox;
        public MeshRenderer wall, over;     // the wall over the door (its room side), and the first thing drawn over the lantern's place
        public float wallFace, ceiling;     // that wall's face (z) and that thing's underside (y; infinity: nothing there)
        public NightWalk walk;
        public NightZeroSet set;
        public CafeViewMode view;
        public GameObject model;
        public Vector3 lanternFoot;         // the middle of the lantern's foot, on the wall
        public Vector3 lightAt, aim;        // the night light's place, and what it looks at (the notice's middle)
        public float floor;                 // the floor at the door (y)
    }

    static Plan Survey(Run run)
    {
        var p = new Plan();
        Transform own = run.Cafe.Find(Shared.RedesignGroup + "/" + GroupName);

        p.door = Shared.Need(run, DoorPath);
        p.doorBox = Shared.RendererBounds(p.door);
        run.Require(p.doorBox.size.y > 1.8f && p.doorBox.size.y < 2.5f && p.doorBox.size.x > .6f && p.doorBox.size.x < 1.3f,
            $"the inside back door's drawn box isn't a door's: {Shared.BoundsText(p.doorBox)}");
        p.floor = p.doorBox.min.y;
        run.Info($"The inside back door, with its frame: {Shared.BoundsText(p.doorBox)}.");

        p.set = Shared.InScene<NightZeroSet>(run).FirstOrDefault();
        run.Require(p.set != null && p.set.insideDoor != null && p.set.outsideDoor != null,
            "no NightZeroSet with Ace's two places at the back door (Bins 1 makes them)");
        Vector3 inside = p.set.insideDoor.position, outside = p.set.outsideDoor.position;
        // This step is measured for a back door in a wall that runs along x, the room to its south (−z): say so if it isn't.
        run.Require(inside.z < p.doorBox.center.z - .2f && outside.z > p.doorBox.center.z + .2f && Mathf.Abs(inside.x - p.doorBox.center.x) < .5f,
            $"Ace's two places aren't either side of this door along z (inside {Shared.V(inside)}, outside {Shared.V(outside)}, the door's middle {Shared.V(p.doorBox.center)})");

        p.notice = run.Cafe.GetComponentsInChildren<Transform>(false).FirstOrDefault(t => t.name.StartsWith("LI_FinalNotice", StringComparison.Ordinal));
        run.Require(p.notice != null, "no LI_FinalNotice under the café's root (Café dressing 1 hangs it inside the back door)");
        p.noticeBox = Shared.RendererBounds(p.notice);
        run.Require(p.noticeBox.size.y > .1f && Mathf.Abs(p.noticeBox.center.x - p.doorBox.center.x) < .35f
                    && p.noticeBox.center.z > p.doorBox.min.z - .06f && p.noticeBox.center.z < p.doorBox.max.z
                    && p.noticeBox.min.y > p.doorBox.min.y + .8f && p.noticeBox.max.y < p.doorBox.max.y,
            $"the final notice isn't on this door: {Shared.BoundsText(p.noticeBox)}");
        p.plate = run.Cafe.GetComponentsInChildren<Transform>(false).FirstOrDefault(t => t.name.StartsWith("CK_StaffPlate", StringComparison.Ordinal)
                    && Mathf.Abs(t.position.x - p.doorBox.center.x) < .5f && Mathf.Abs(t.position.z - p.noticeBox.center.z) < .2f);
        run.Require(p.plate != null, "no CK_StaffPlate on this door (Bar 2 puts STAFF ONLY there)");
        p.plateBox = Shared.RendererBounds(p.plate);
        run.Info($"On it: the final notice ({Shared.BoundsText(p.noticeBox)}) and the STAFF ONLY plate ({Shared.BoundsText(p.plateBox)}).");

        // The wall over the door, the room's side of it: what five rays from inside the room meet first, across the lantern's
        // place (the drawn triangles themselves: Shared.DrawnAlong). It must be flat there, and just behind the door's leaf.
        bool Own(Transform t) => own != null && t.IsChildOf(own);
        float lanternMiddle = p.doorBox.max.y + LanternGap + .12f;
        var probe = new Vector3(p.doorBox.center.x, lanternMiddle, p.noticeBox.center.z - .3f);
        float nearest = float.PositiveInfinity, furthest = float.NegativeInfinity;
        foreach (Vector2 d in new[] { Vector2.zero, new Vector2(-.07f, -.1f), new Vector2(.07f, -.1f), new Vector2(-.07f, .1f), new Vector2(.07f, .1f) })
        {
            var hit = Shared.DrawnAlong(run, probe + new Vector3(d.x, d.y, 0f), Vector3.forward, 1.5f, Own);
            run.Require(hit.HasValue, $"no wall drawn over the back door, at the lantern's place (a ray north from {Shared.V(probe + new Vector3(d.x, d.y, 0f))} met nothing in 1.5 m)");
            float z = probe.z + hit.Value.distance;
            if (z < nearest) { nearest = z; p.wall = hit.Value.renderer; }
            furthest = Mathf.Max(furthest, z);
        }
        p.wallFace = nearest;
        run.Require(furthest - nearest <= .01f && p.wallFace >= p.noticeBox.center.z - .02f && p.wallFace <= p.noticeBox.center.z + .35f,
            $"the wall over the door ('{Shared.PathOf(p.wall.transform)}') isn't a flat face just behind the door's leaf: met between z {Shared.F(nearest)} and {Shared.F(furthest)} (the leaf at z {Shared.F(p.noticeBox.center.z)})");
        p.lanternFoot = new Vector3(p.doorBox.center.x, p.doorBox.max.y + LanternGap, p.wallFace);

        // What is drawn over the lantern's place (the ceiling), and what is drawn in it (nothing may be).
        var place = new Bounds(p.lanternFoot + new Vector3(0f, .12f, -.11f), new Vector3(.17f, .24f, .22f));
        var above = Shared.DrawnAlong(run, new Vector3(place.center.x, place.max.y, place.center.z), Vector3.up, 3f, Own);
        p.ceiling = above.HasValue ? place.max.y + above.Value.distance : float.PositiveInfinity;
        p.over = above?.renderer;
        List<string> inTheWay = Shared.DrawnThrough(run, Shrunk(place, .01f), Own);
        run.Require(inTheWay.Count == 0, "something is drawn where the lantern would hang: " + string.Join("; ", inTheWay));
        run.Require(p.lanternFoot.y >= p.floor + HeadRoom && p.ceiling - place.max.y >= .25f,
            $"no room for the lantern over the door: its foot at {Shared.F(p.lanternFoot.y, "0.00")} ({HeadRoom:0.0} or more over the floor at {Shared.F(p.floor, "0.00")}), its top at {Shared.F(place.max.y, "0.00")} " +
            $"(0.25 or more under '{(p.over != null ? p.over.name : "nothing")}' at {(p.over != null ? Shared.F(p.ceiling, "0.00") : "no height")})");
        run.Info($"The wall over the door: '{Shared.PathOf(p.wall.transform)}', its room side at z {Shared.F(p.wallFace)}; over the lantern's place " +
                 (p.over != null ? $"'{p.over.name}' at {Shared.F(p.ceiling, "0.00")}" : "nothing is drawn") + "; the place itself is bare.");

        p.walk = Shared.InScene<NightWalk>(run).FirstOrDefault();
        run.Require(p.walk != null, "no NightWalk in the scene (Night walk 1 makes it): the lamp's light is on at night only, through its Night Only list");
        p.view = Shared.InScene<CafeViewMode>(run).FirstOrDefault();
        run.Require(p.view != null, "no CafeViewMode in the scene (the night's first view is its)");
        run.Info($"The night's first view in first person looks {OpeningLookNow(p.view):0.#}° below level now (the step makes it {OpeningLook:0.#}°).");
        p.model = AssetDatabase.LoadAssetAtPath<GameObject>(HouseKitSteps.ModelFolder + "/" + LanternPiece + ".fbx");
        run.Require(p.model != null, $"{HouseKitSteps.ModelFolder}/{LanternPiece}.fbx isn't imported: run Fixit Fidget > Night > House kit 1 first");

        p.aim = p.noticeBox.center;
        p.lightAt = new Vector3(p.doorBox.center.x, p.doorBox.max.y + LightAboveFrame, p.noticeBox.center.z - LightAhead);
        Vector3 forward = (p.aim - p.lightAt).normalized;
        float inner = Mathf.Min(LightAngle * .6f, LightAngle - 1f);
        float OnDoor(Vector3 at) => Lit(p.lightAt, forward, LightAngle, inner, LightRange, LightIntensity, at) * Mathf.Max(0f, Vector3.Dot((p.lightAt - at).normalized, Vector3.back));
        Vector3 top = new Vector3(p.aim.x, p.noticeBox.max.y, p.aim.z), foot = new Vector3(p.aim.x, p.noticeBox.min.y, p.aim.z);
        run.Info($"The lantern's foot goes to {Shared.V(p.lanternFoot)}; the night light to {Shared.V(p.lightAt)}, {Vector3.Angle(forward, Vector3.ProjectOnPlane(forward, Vector3.up)):0}° down at the notice's middle " +
                 $"{Shared.V(p.aim)}: on the notice's top {OnDoor(top):0.000}, middle {OnDoor(p.aim):0.000}, foot {OnDoor(foot):0.000}; on the plate {OnDoor(p.plateBox.center):0.000}.");
        return p;
    }

    // ================================================================== the change

    static void Change(Run run, Plan p)
    {
        Transform group = Shared.StepGroup(run, GroupName);

        // 1. The lantern, stood by its own box: turned so that it stands out into the room, its back on the wall's face,
        //    centred on the door, its foot where the table says.
        var lantern = (GameObject)PrefabUtility.InstantiatePrefab(p.model, group);
        lantern.name = LanternName;
        lantern.transform.SetPositionAndRotation(p.lanternFoot, Quaternion.identity);
        Shared.Made(run, lantern);
        Bounds asBuilt = Shared.RendererBounds(lantern.transform);
        Vector3 standsOut = asBuilt.center - lantern.transform.position;    // its origin is its wall plate's foot: its box's middle is out from the wall
        standsOut.y = 0f;
        float turn = standsOut.sqrMagnitude > 1e-6f ? Mathf.Round(Vector3.SignedAngle(standsOut, Vector3.back, Vector3.up) / 90f) * 90f : 0f;
        lantern.transform.rotation = Quaternion.Euler(0f, turn, 0f);
        Bounds box = Shared.RendererBounds(lantern.transform);
        lantern.transform.position += new Vector3(p.lanternFoot.x - box.center.x, p.lanternFoot.y - box.min.y, p.wallFace - box.max.z);
        Shared.Note(run, $"The lantern ({LanternPiece}) as built stands out along {Shared.V(standsOut.normalized)} from its plate: turned {turn:0}° so that is into the room.");

        // 2. Its light, at night only: a picture light's place in front of the door, aimed at the notice. Soft shadows; important.
        Light light = Shared.MakeLight(run, group, LightName, p.lightAt, Quaternion.LookRotation((p.aim - p.lightAt).normalized, Vector3.up),
                                       LightType.Spot, LightColour, LightIntensity, LightRange, LightAngle, LightShadows.Soft);
        light.shadowStrength = 1f;
        light.renderMode = LightRenderMode.ForcePixel;
        light.gameObject.SetActive(false);
        Shared.AddToList(run, p.walk, "nightOnly", light.gameObject, "the back door's lamp light: on with the night, as the bins' lamp outside is");

        // 3. The night's first view in first person: a little less far down, so the whole notice stands clear of the HUD.
        Shared.SetNumber(run, p.view, "nightOpeningLook", OpeningLook, "the night's first view: the notice's letterhead clear of the HUD's sky badge");

        Physics.SyncTransforms();
        run.Line();
        Verify(run, p);
    }

    // ================================================================== the checks (they read the scene as it stands)

    static void Verify(Run run, Plan p)
    {
        Transform group = run.Cafe.Find(Shared.RedesignGroup + "/" + GroupName);
        Transform lantern = group != null ? group.Find(LanternName) : null;
        Light light = group != null ? group.GetComponentsInChildren<Light>(true).FirstOrDefault(l => l.name == LightName) : null;
        run.Check(lantern != null && light != null, $"the lantern and its night light are under '{Shared.RedesignGroup}/{GroupName}'");
        if (lantern == null || light == null) return;

        // ---- the lantern ----
        Bounds box = Shared.RendererBounds(lantern);
        float out_ = p.wallFace - box.min.z, gap = box.min.y - p.doorBox.max.y;
        run.Check(Mathf.Abs(box.max.z - p.wallFace) <= .02f && out_ >= .12f && out_ <= .30f,
            $"the lantern hangs on the wall over the door: its back at z {Shared.F(box.max.z)} (the wall's face {Shared.F(p.wallFace)}), standing {Shared.F(out_, "0.00")} m out into the room");
        run.Check(Mathf.Abs(box.center.x - p.doorBox.center.x) <= .02f && Mathf.Abs(gap - LanternGap) <= .02f,
            $"it is centred on the door ({Shared.F(Mathf.Abs(box.center.x - p.doorBox.center.x), "0.000")} m off) and its foot is {Shared.F(gap, "0.00")} m over the door frame's top");
        run.Check(box.min.y >= p.floor + HeadRoom && p.ceiling - box.max.y >= .25f && lantern.GetComponentsInChildren<Collider>(true).Length == 0,
            $"heads walk under it and no route meets it: its foot {Shared.F(box.min.y - p.floor, "0.00")} m over the floor, its top {(p.over != null ? Shared.F(p.ceiling - box.max.y, "0.00") + " m under '" + p.over.name + "'" : "under nothing")}, no collider");
        List<string> others = Shared.DrawnThrough(run, Shrunk(box, .01f), t => t.IsChildOf(lantern));
        run.Check(others.Count == 0, "nothing else is drawn inside the lantern's box (the drawn triangles, a centimetre in from its sides)" + (others.Count > 0 ? ": " + string.Join(", ", others) : ""));
        Material glass = lantern.GetComponentsInChildren<Renderer>(true).SelectMany(r => r.sharedMaterials)
            .FirstOrDefault(m => m != null && m.IsKeywordEnabled("_EMISSION") && m.HasProperty("_EmissionColor") && m.GetColor("_EmissionColor").maxColorComponent > .5f);
        run.Check(glass != null, "the lantern's glass glows (a material with emission over 0.5)" + (glass != null ? $": {glass.name}, {glass.GetColor("_EmissionColor")}" : ""));

        // ---- its light ----
        bool listed = p.walk.nightOnly != null && p.walk.nightOnly.Contains(light.gameObject);
        run.Check(light.type == LightType.Spot && light.shadows != LightShadows.None && light.shadowStrength > .99f && light.renderMode == LightRenderMode.ForcePixel
                  && Mathf.Abs(light.spotAngle - LightAngle) < .01f && Mathf.Abs(light.range - LightRange) < .001f && Mathf.Abs(light.intensity - LightIntensity) < .001f,
            $"the night light is a {light.spotAngle:0}° spot (inner {light.innerSpotAngle:0}°), reach {light.range:0.0} m, strength {light.intensity:0.00}, casting shadows ({light.shadows}), counted as important");
        run.Check(!light.gameObject.activeSelf && listed, "it is off now and in the night walk's Night Only list (on with the night, off with the day)");
        run.Check(Mathf.Abs(OpeningLookNow(p.view) - OpeningLook) < .01f, $"the night's first view in first person looks {OpeningLookNow(p.view):0.#}° below level ({OpeningLook:0.#} wanted)");

        Vector3 at = light.transform.position, forward = light.transform.forward;
        float OnDoor(Vector3 point) => Lit(at, forward, light.spotAngle, light.innerSpotAngle, light.range, light.intensity, point) * Mathf.Max(0f, Vector3.Dot((at - point).normalized, Vector3.back));
        float z = p.noticeBox.center.z;
        float top = OnDoor(new Vector3(p.noticeBox.center.x, p.noticeBox.max.y, z)), middle = OnDoor(p.noticeBox.center), foot = OnDoor(new Vector3(p.noticeBox.center.x, p.noticeBox.min.y, z));
        float plate = OnDoor(p.plateBox.center);
        float half = light.spotAngle * .5f;
        float widest = Corners(p.noticeBox).Concat(Corners(p.plateBox)).Max(c => Vector3.Angle(forward, c - at));
        run.Check(middle >= OnNoticeMin && foot > 0f && top / Mathf.Max(foot, 1e-5f) <= TopToFootMax && plate > 0f && widest < half,
            $"it lights the notice from above: top {top:0.000}, middle {middle:0.000} ({OnNoticeMin:0.00} or more), foot {foot:0.000} (the top {top / Mathf.Max(foot, 1e-5f):0.0} times the foot, {TopToFootMax:0} or less), " +
            $"the plate {plate:0.000}; the notice and the plate whole inside its cone (the widest corner {widest:0}° off its middle, the cone's edge at {half:0}°)");
        float overDoor = OnDoor(new Vector3(p.doorBox.center.x, p.doorBox.max.y + .10f, p.wallFace));
        run.Check(overDoor <= middle * OverTheDoorShare, $"no hot patch on the plaster over the door: {overDoor:0.000} there ({OverTheDoorShare:0.00} of the notice's middle or less: {middle * OverTheDoorShare:0.000})");

        // ---- what it would put outside: each ray that carries light there must be stopped by something that casts a shadow ----
        bool CastsNoShadow(Transform t)
        {
            MeshRenderer r = t.GetComponent<MeshRenderer>();
            return r == null || r.shadowCastingMode == UnityEngine.Rendering.ShadowCastingMode.Off || t.IsChildOf(group);
        }
        int carried = 0, unstopped = 0;
        string through = "";
        float Outside(IEnumerable<Vector3> points)
        {
            float most = 0f;
            foreach (Vector3 q in points)
            {
                float lit = Lit(at, forward, light.spotAngle, light.innerSpotAngle, light.range, light.intensity, q);
                most = Mathf.Max(most, lit);
                if (lit <= OutsideCounts) continue;
                carried++;
                float far = Vector3.Distance(at, q);
                if (Shared.DrawnAlong(run, at, q - at, far - .02f, CastsNoShadow).HasValue) continue;
                unstopped++;
                if (through.Length == 0) through = $" (the first: to {Shared.V(q)}, {lit:0.0000})";
            }
            return most;
        }
        Vector3 ace = p.set.outsideDoor.position;
        var onAce = new List<Vector3>();
        for (float y = .05f; y <= 1.86f; y += .15f)
            foreach (float dx in new[] { -.25f, 0f, .25f })
                foreach (float dz in new[] { -.2f, 0f, .2f })
                    onAce.Add(new Vector3(ace.x + dx, p.floor + y, ace.z + dz));
        var lids = new List<Renderer>();
        p.set.LidRenderers(lids);
        var onLids = lids.Where(r => r != null).SelectMany(r => Corners(r.bounds)).ToList();
        var onPavement = new List<Vector3>();
        for (float pz = p.doorBox.max.z + .1f; pz <= p.doorBox.max.z + 2.01f; pz += .2f)
            for (float px = -1.2f; px <= 1.21f; px += .3f)
                onPavement.Add(new Vector3(p.doorBox.center.x + px, p.floor, pz));
        float aceGets = Outside(onAce), lidsGet = Outside(onLids), pavementGets = Outside(onPavement);
        run.Check(unstopped == 0 && aceGets <= OutsideCap && lidsGet <= OutsideCap && pavementGets <= OutsideCap,
            $"it puts nothing outside the wall: of {onAce.Count + onLids.Count + onPavement.Count} places on Ace at the back door outside, the dumpster's lids ({lids.Count} parts) and the pavement by the door, " +
            $"its rays carry light to {carried} ({OutsideCounts:0.000} or more) and {unstopped} of those get past the wall and the door{through}; unstopped it would be at most " +
            $"{aceGets:0.0000} on Ace, {lidsGet:0.0000} on the lids, {pavementGets:0.0000} on the pavement ({OutsideCap:0.00} or less)");
        Vector3 inside = p.set.insideDoor.position;
        float aceInside = new[] { new Vector3(inside.x, p.floor + 1.75f, inside.z), new Vector3(inside.x, p.floor + 1.2f, inside.z) }
            .Max(q => Lit(at, forward, light.spotAngle, light.innerSpotAngle, light.range, light.intensity, q));
        run.Info($"On Ace where the night opens (inside the door): {aceInside:0.000} at his head and chest (it may light him: he is found from the roof).");
    }

    static float OpeningLookNow(CafeViewMode view)
    {
        SerializedProperty look = new SerializedObject(view).FindProperty("nightOpeningLook");
        return look != null ? look.floatValue : float.NaN;
    }

    // The lamp's light at a point, as URP counts it before the surface's own angle: strength x the cone's falloff x the
    // range's falloff / distance². No walls counted: the light has no shadows.
    static float Lit(Vector3 at, Vector3 forward, float angle, float inner, float range, float intensity, Vector3 point)
    {
        Vector3 to = point - at;
        float d = to.magnitude;
        if (d >= range || d < 1e-4f) return 0f;
        float cos = Vector3.Dot(to / d, forward);
        float cosOuter = Mathf.Cos(angle * .5f * Mathf.Deg2Rad), cosInner = Mathf.Cos(inner * .5f * Mathf.Deg2Rad);
        float cone = Mathf.Clamp01((cos - cosOuter) / Mathf.Max(1e-4f, cosInner - cosOuter));
        float r = d / range, fade = Mathf.Clamp01(1f - r * r * r * r);
        return intensity * cone * cone * fade * fade / Mathf.Max(.01f, d * d);
    }

    static IEnumerable<Vector3> Corners(Bounds b)
    {
        for (int i = 0; i < 8; i++)
            yield return new Vector3((i & 1) == 0 ? b.min.x : b.max.x, (i & 2) == 0 ? b.min.y : b.max.y, (i & 4) == 0 ? b.min.z : b.max.z);
    }

    static Bounds Shrunk(Bounds b, float by) => new Bounds(b.center, new Vector3(Mathf.Max(0f, b.size.x - 2f * by), Mathf.Max(0f, b.size.y - 2f * by), Mathf.Max(0f, b.size.z - 2f * by)));

    // ================================================================== photos (Edit Mode: the day's look; the night's proof is the Night 0 lab's)

    static void Photos(Run run, Plan p)
    {
        Vector3 d = p.doorBox.center;
        Shared.Photo(run, "the-back-door-from-the-room", new Vector3(d.x - .45f, p.floor + 1.6f, d.z - 3.4f), new Vector3(d.x, p.floor + 1.9f, d.z), 50f);
        Shared.Photo(run, "the-lamp-from-the-bar-side", new Vector3(d.x - 1.9f, p.floor + 1.65f, d.z - 1.6f), new Vector3(d.x, p.doorBox.max.y + .2f, d.z), 50f);
        Shared.Photo(run, "up-at-the-lamp-from-the-door", new Vector3(d.x, p.floor + 1.6f, d.z - .9f), new Vector3(d.x, p.doorBox.max.y + LanternGap + .1f, d.z), 60f);
        Shared.GameCameraPhoto(run, "the-game-camera");
    }
}
#endif
