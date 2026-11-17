using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// ---------------------------------------------------------------------------
// NIGHT 0 - PLAY CHECK: THE HILL STREETS, AS ACE SEES THEM (16 Nov 2026, Round 2 part two, the ledger's hole 14).
//
// North of Back Street the two streets climb a hill behind the night's road works. This part of the Night 0 lab stands Ace at the
// junction in first person, photographs the view up the hill, and checks it. It runs after the back of the café's frames and puts
// Ace and the view back where they were (StandAndLook, BackToTheRoof and Seen are in NightZeroCheck.cs).
//
// What stands up there is Fixit Fidget > Cafe redesign > Hill 1 1 (HillStreetSteps), named by its marker (HillStreets): six houses a
// street (a house is on the west street when it stands west of x = 0), two lamps a street. For each street:
//   * at least four of its six houses are seen: the middle of each house's top floor (its highest "Floor N - ..." module, the one
//     under its roof) is on the screen with nothing solid in front of it (at night the city is solid; the houses' parts have no
//     collider of their own, so a house never hides itself or its neighbour);
//   * how many of the houses seen have their windows lit now is told in a note, not asked (NightWalk.WindowsLit on any of the
//     house's ground or floor parts; the city lights about three in ten building parts at the start of the night, by its own
//     rule, and from the junction the houses' fronts are edge-on: the lamps and the lit street are this frame's picture);
//   * both of its lamps are lit: active, their spot light on.
// No hill streets in the scene (Hill 1 not run): one note, no frames.
// ---------------------------------------------------------------------------
public sealed partial class NightZeroCheck
{
    IEnumerator HillStreetFrames()
    {
        HillStreets hill = HillStreets.Instance;
        if (hill == null)
        {
            Note("the hill streets aren't in this scene (Fixit Fidget > Cafe redesign > Hill 1 1 hasn't run): no frames up the hill");
            yield break;
        }
        if (movement == null || view == null)
        {
            Note("no Ace or no view: no frames up the hill");
            yield break;
        }
        Vector3 stood = movement.transform.position;
        yield return HillUpTheStreet(hill, true, new Vector3(-12.2f, 0f, 23.5f), new Vector3(-12.2f, 6f, 65f), "08d-up-west-street-first-person");
        yield return HillUpTheStreet(hill, false, new Vector3(12.9f, 0f, 23.5f), new Vector3(12.9f, 6f, 65f), "08e-up-east-street-first-person");
        yield return BackToTheRoof(stood);
    }

    IEnumerator HillUpTheStreet(HillStreets hill, bool west, Vector3 feet, Vector3 lookAt, string photo)
    {
        string street = west ? "the west street" : "the east street";
        yield return StandAndLook(feet, lookAt);
        yield return Photo(photo);

        Camera eye = Camera.main;
        NightWalk walk = NightWalk.Instance;
        var parts = new HashSet<Renderer>();
        foreach (Renderer r in hill.parts) if (r != null) parts.Add(r);
        int houses = 0, seen = 0, lit = 0;
        var said = new List<string>();
        foreach (Transform house in hill.houses)
        {
            if (house == null || (house.position.x < 0f) != west) continue;
            houses++;
            Renderer top = HillTopFloor(house, parts, out string which);
            bool isSeen = top != null && Seen(eye, top, out Vector2 _);
            bool isLit = false;
            if (isSeen)
            {
                seen++;
                Transform roof = HillModule(house, "Roof - ");
                foreach (Renderer r in house.GetComponentsInChildren<Renderer>(true))
                {
                    if (!parts.Contains(r) || (roof != null && r.transform.IsChildOf(roof))) continue;
                    if (walk != null && walk.WindowsLit(r)) { isLit = true; break; }
                }
                if (isLit) lit++;
            }
            said.Add($"{HillNumber(house)}: {which} {(isSeen ? (isLit ? "seen, lit" : "seen, dark") : "not seen")}");
        }
        Check(houses == 6 && seen >= 4, $"up {street} in first person, at least four of its six houses are seen: {seen} of {houses} ({string.Join("; ", said)})");
        // (16 Nov, the lead, from the first photos: from the junction the houses' fronts are edge-on and their downhill sides are
        // blank walls, so a lit window up there does not show in this frame; the lamps and the lit street are the picture. Which
        // houses are lit is the city's own dice (NightWalk.PlanCityBedtimes): told, not asked.)
        Note($"...of the houses seen up {street}, {lit} of {seen} have a window lit now (the city's own dice; told, not asked)" +
             (walk == null ? " (no NightWalk in the scene)" : ""));

        int lamps = 0, on = 0;
        var lampSaid = new List<string>();
        foreach (GameObject lamp in hill.lamps)
        {
            if (lamp == null || (lamp.transform.position.x < 0f) != west) continue;
            lamps++;
            Light light = lamp.GetComponent<Light>();
            bool isOn = lamp.activeInHierarchy && light != null && light.enabled && light.intensity > 0f;
            if (isOn) on++;
            lampSaid.Add(lamp.name + (isOn ? $" lit ({light.intensity:0}, {light.range:0} m)" : " dark"));
        }
        Check(lamps == 2 && on == 2, $"...and both of {street}'s lamps are lit: {on} of {lamps} ({string.Join("; ", lampSaid)})");
    }

    // The house's top floor: its highest "Floor N - ..." module (the one under its roof), and that module's building part.
    static Renderer HillTopFloor(Transform house, HashSet<Renderer> parts, out string which)
    {
        which = "no floor over its ground";
        Transform best = null;
        int bestN = 0;
        foreach (Transform child in house)
        {
            if (!child.name.StartsWith("Floor ")) continue;
            int space = child.name.IndexOf(' ', 6);
            if (space < 0 || !int.TryParse(child.name.Substring(6, space - 6), out int n) || n <= bestN) continue;
            best = child;
            bestN = n;
        }
        if (best == null) return null;
        which = "its top floor (" + best.name + ")";
        foreach (Renderer r in best.GetComponentsInChildren<Renderer>(true)) if (parts.Contains(r)) return r;
        which += ", which has no building part,";
        return null;
    }

    static Transform HillModule(Transform house, string prefix)
    {
        foreach (Transform child in house) if (child.name.StartsWith(prefix)) return child;
        return null;
    }

    // "Hill house 3 - ..." -> "house 3".
    static string HillNumber(Transform house)
    {
        string n = house.name;
        int dash = n.IndexOf(" - ");
        return dash > 5 && n.StartsWith("Hill ") ? n.Substring(5, dash - 5) : n;
    }
}
