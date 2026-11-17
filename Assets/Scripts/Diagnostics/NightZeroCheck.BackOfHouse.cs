using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// ---------------------------------------------------------------------------
// NIGHT 0 - PLAY CHECK: THE BACK OF THE CAFÉ, AS ACE SEES IT (16 Nov 2026, Round 2 part two, the ledger's hole 14).
//
// Every night's first steps are at the back door. This part of the Night 0 lab stands Ace there in first person (the game's own
// walking camera), photographs what he sees, and checks it. It runs once the deal is done (Ace free at the dumpster) and puts Ace
// and the view back where they were (StandAndLook, BackToTheRoof and Seen are in NightZeroCheck.cs).
//
// What it looks for is what Street 2 (Fixit Fidget > Cafe redesign > Street 2 1 - Dress the back of house) put on the walls and
// named on its marker (BackOfHouse). Without the marker in the scene it notes that and checks nothing (the lab as before).
//   08a  across Back Street, on its far pavement, facing the wall's middle: all the back wall's posts but one at most are seen,
//        with its header and the ACE'S sign, edge on (the wall's rhythm is asked for where it shows: from the door the dumpster
//        hides the wall west of it below 3 m);
//   08b  at the back door (the bins' own spot outside it), looking west along the wall at eye height: the ACE'S sign is seen
//        (and where on the screen), and the header;
//   08c  1.3 m out from the back door, looking at it: the door's head is seen, the brass STAFF ONLY plate is seen.
// "Seen" here: the lab's Seen (the piece's middle on the screen with nothing solid between), or, where the middle is hidden, at
// least BackSeenAtLeast of 25 points across the piece in plain view. From the door at eye height the dumpster (1.85 m, solid at
// night) hides the lower part of everything west of it along the wall: a post's middle is behind it while its top half is plain
// to see, and the middle-only test would call that post unseen.
// ---------------------------------------------------------------------------
public sealed partial class NightZeroCheck
{
    const float AcrossTheStreet = 9.4f;    // 08a: this far out from the back wall's frame (Back Street's far pavement)
    const float BackDoorStandOff = 1.3f;   // 08c: this far out from the back door's face
    const int BackSeenAtLeast = 3;             // of 25 points across a piece, this many in plain view counts as seen

    IEnumerator BackOfHouseFrames()
    {
        BackOfHouse back = BackOfHouse.Instance;
        if (back == null)
        {
            Note("the back of the café isn't dressed in this scene (no BackOfHouse: Street 2 hasn't run), so its two first-person frames are skipped");
            yield break;
        }
        if (set == null || set.outsideDoor == null || movement == null || view == null)
        {
            Check(false, "the back of the café's frames: the bins' set, Ace and the view are in the scene");
            yield break;
        }
        Vector3 stood = movement.transform.position;
        float eyeY = view.EyePoint.y;    // on this pavement, now (the same ground as the door's)

        // ---------- 08a: across Back Street, facing the wall's middle (16 Nov, the lead, from the first photos: from the
        // door the dumpster hides the wall below 3 m west of it, so the wall's rhythm is asked for where it shows: from the far
        // pavement, the scout's "across-street-whole-wall") ----------
        Vector3 door = set.outsideDoor.position;
        Renderer[] backPosts = back.posts.Where(p => p != null && p.bounds.size.x > p.bounds.size.z).ToArray();   // the back wall's: wide along x
        if (back.header != null)
        {
            Bounds wall = back.header.bounds;
            yield return StandAndLook(new Vector3(wall.center.x, door.y, wall.max.z + AcrossTheStreet), new Vector3(wall.center.x, eyeY, wall.max.z));
            yield return Photo("08a-the-back-of-the-cafe-from-across-the-street");
            Camera across = Camera.main;
            int postsSeen = 0;
            var postNotes = new List<string>();
            foreach (Renderer post in backPosts)
            {
                bool seen = SeenOnTheBack(across, post, out Vector2 postAt, out int postPoints);
                if (seen) postsSeen++;
                postNotes.Add($"x {post.bounds.center.x:0.00}: {(seen ? PlacedOnScreen(postAt, postPoints) : $"not seen ({postPoints}/25)")}");
            }
            Check(backPosts.Length >= 4 && postsSeen >= backPosts.Length - 1,
                $"from across Back Street the wall's frame is seen: {postsSeen} of its {backPosts.Length} posts (all but one, or all: {string.Join("; ", postNotes)})");
            bool headerAcross = SeenOnTheBack(across, back.header, out Vector2 headerAcrossAt, out int headerAcrossPoints);
            bool signAcross = SeenOnTheBack(across, back.sign, out Vector2 signAcrossAt, out int signAcrossPoints);
            Check(headerAcross && signAcross, $"...with its header ({PlacedOnScreen(headerAcrossAt, headerAcrossPoints)}) and the ACE'S sign, edge on ({PlacedOnScreen(signAcrossAt, signAcrossPoints)})");
        }

        // ---------- 08b: at the back door, looking west along the wall ----------
        float westEnd = back.posts.Where(p => p != null).Select(p => p.bounds.center.x).DefaultIfEmpty(door.x - 12f).Min();
        yield return StandAndLook(door, new Vector3(westEnd, eyeY, door.z));
        yield return Photo("08b-the-back-of-the-cafe-first-person");
        Camera eye = Camera.main;
        bool sign = SeenOnTheBack(eye, back.sign, out Vector2 signAt, out int signPoints);
        Check(sign, $"from the back door, looking west along the wall, the ACE'S sign is seen ({PlacedOnScreen(signAt, signPoints)})");
        bool header = SeenOnTheBack(eye, back.header, out Vector2 headerAt, out int headerPoints);
        Check(header, $"...and the header is seen ({PlacedOnScreen(headerAt, headerPoints)})");

        // ---------- 08c: in front of the back door, looking at it ----------
        if (back.doorHead == null || back.plate == null)
        {
            Check(false, "the back door's head and the brass plate are on the marker");
        }
        else
        {
            Bounds head = back.doorHead.bounds;
            Vector3 front = new Vector3(head.center.x, door.y, head.min.z + BackDoorStandOff);
            // At the door's upper part, between its head and the plate, so both are in the frame.
            float lookY = (head.center.y + back.plate.bounds.center.y) * .5f;
            yield return StandAndLook(front, new Vector3(head.center.x, lookY, head.min.z));
            yield return Photo("08c-the-back-door-first-person");
            eye = Camera.main;
            bool doorHead = SeenOnTheBack(eye, back.doorHead, out Vector2 doorHeadAt, out int doorHeadPoints);
            Check(doorHead, $"{BackDoorStandOff:0.0} m out from the back door, looking at it, the door's head is seen ({PlacedOnScreen(doorHeadAt, doorHeadPoints)})");
            bool plate = SeenOnTheBack(eye, back.plate, out Vector2 plateAt, out int platePoints);
            Check(plate, $"...and the brass STAFF ONLY plate is seen ({PlacedOnScreen(plateAt, platePoints)})");
        }

        yield return BackToTheRoof(stood);
    }

    // Seen from the camera now: the lab's Seen (its middle), or at least BackSeenAtLeast of 5 x 5 points across its box (its two
    // largest sizes, through its middle) on the screen with nothing solid between (a hit within 5 cm of the point is the piece's
    // own face). at: where on the screen (the middle, or the mean of the points seen), 0..1 from the bottom left.
    static bool SeenOnTheBack(Camera eye, Renderer piece, out Vector2 at, out int points)
    {
        points = 0;
        if (Seen(eye, piece, out at)) { points = 25; return true; }
        if (eye == null || piece == null || !piece.enabled || !piece.gameObject.activeInHierarchy) return false;
        Bounds b = piece.bounds;
        Vector3 size = b.size;
        // The axis held at the middle: the box's smallest.
        int thin = size.x <= size.y && size.x <= size.z ? 0 : size.y <= size.z ? 1 : 2;
        Vector2 sum = Vector2.zero;
        for (int i = 0; i < 5; i++)
            for (int j = 0; j < 5; j++)
            {
                Vector3 p = b.center;
                int k = 0;
                for (int axis = 0; axis < 3; axis++)
                {
                    if (axis == thin) continue;
                    p[axis] = Mathf.Lerp(b.min[axis], b.max[axis], ((k == 0 ? i : j) + .5f) / 5f);
                    k++;
                }
                Vector3 vp = eye.WorldToViewportPoint(p);
                if (vp.z <= 0f || vp.x < .01f || vp.x > .99f || vp.y < .01f || vp.y > .99f) continue;
                if (Physics.Linecast(eye.transform.position, p, out RaycastHit hit, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                    && Vector3.Distance(hit.point, p) > .05f && !hit.collider.transform.IsChildOf(piece.transform)) continue;
                points++;
                sum += new Vector2(vp.x, vp.y);
            }
        if (points > 0) at = sum / points;
        return points >= BackSeenAtLeast;
    }

    static string PlacedOnScreen(Vector2 at, int points) =>
        $"at {at.x:0.00}, {at.y:0.00} of the screen ({(at.x < .4f ? "left" : at.x > .6f ? "right" : "middle")}, " +
        $"{(at.y < .4f ? "low" : at.y > .6f ? "high" : "eye level")}), {points}/25 points in plain view";
}
