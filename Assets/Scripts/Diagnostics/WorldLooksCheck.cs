using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using TMPro;
using UnityEngine;
using UnityEngine.Rendering;

// ---------------------------------------------------------------------------
// WORLD LOOKS - A PLAY CHECK (playtest 1 Nov 2026, Round 0: three small looks no lab looked at)
//
//   Fixit Fidget › Playtest › World looks - play check (lab, drives itself)   (WorldLooksSteps writes the lab save and starts it)
//
// A lab session on a fresh Day 1 in the lab's own save (playtest-cafe-lab.json; his playtest save is never used), the autopilot
// off, with Grace's reunion print given in the save's memory (so her photo hangs, if the scene has it). Three looks:
//
//   1. THE PASSING BIRDS (N076, 18:14: "I see birds' shadows when the cafe itself is closed"): every renderer under "Passing
//      bird ..." casts no shadow (PassingBirdShadows switched them off as the scene started), still none a few seconds later
//      with the birds flying, and nothing turned one back on. Before the fix their Cast Shadows were on (the model's own) and
//      the low morning sun put a bird on the counter. StreetLife's own checks skip the birds by name; nothing else looked.
//   2. WORLD TEXT THAT IGNORES WALLS (40:30: "I shouldn't be able to see this on the back"): no legacy TextMesh is drawn
//      anywhere in the scene (its default font material skips the depth test), and no world TextMesh Pro text uses an Overlay
//      shader. Grace's photo, when the scene has it: its caption is TextMesh Pro in the game's font, the same size, the old
//      one switched off; photos from Back Street (02: the back wall, nothing through it) and from the room (03: the caption).
//   3. THE MAN AT THE BINS' LOOK (30:46, Deshawn: "I think this is the guy that's in the bin"): his look is kept for him, and
//      its look-alike CC0 outfit ("Suit") with it; then walk-in and patron bodies are made from the café's own prefabs (no
//      brain, no navigation: only their looks dealt, as a walk-in's are) with the CC0 body forced (the fifth that keeps it), and
//      with a city look forced: none wears his look or its look-alike; asked straight for the "Suit", the next outfit is worn.
//
// And the lab rule (PlayLab): a warning or an error logged while it runs fails it. Report and photos: Logs/WorldLooks/.
// Its last line: "[World looks] All N checks passed." or "[World looks] N of M checks FAILED. <folder>".
// ---------------------------------------------------------------------------
public sealed class WorldLooksCheck : PlayLab
{
    public const string PendingKey = "FixitFidget.WorldLooks.Check";
    /// <summary>Bodies made for each half of the look check (CC0 forced, city look forced), customers and patrons alternating.</summary>
    public const int Bodies = 12;

    protected override string Title => "World looks (the birds' shadows, world text through walls, the man at the bins' look) - play check";
    protected override string Tag => "[World looks]";

    const BindingFlags Any = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
    readonly List<GameObject> made = new List<GameObject>();
    PlayerMovement movement;
    CafeViewMode view;
    Vector3 startAt;

#if UNITY_EDITOR
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void StartFromTheEditor()
    {
        if (PlayerPrefs.GetInt(PendingKey, 0) == 0) return;
        PlayerPrefs.DeleteKey(PendingKey);
        PlayerPrefs.Save();
        if (!CafeLab.Active)
        {
            Debug.LogWarning("[World looks] The check was asked for outside a lab session; it only runs in the lab.");
            return;
        }
        var go = new GameObject("World looks check (this Play session only)");
        go.AddComponent<WorldLooksCheck>().folder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Logs", "WorldLooks",
            $"check-{DateTime.Now:yyyy-MM-dd_HHmmss}"));
    }
#endif

    protected override IEnumerator Run()
    {
        yield return Until(() => DayClock.Instance != null && !DayClock.Instance.DayOver && Camera.main != null, 30f, "the lab's day is on");
        if (!lastWait) yield break;
        movement = FindAnyObjectByType<PlayerMovement>();
        view = movement != null ? movement.GetComponent<CafeViewMode>() : null;
        if (movement != null) startAt = movement.transform.position;
        yield return Seconds(1.5f);
        yield return TheBirds();
        yield return WorldText();
        yield return TheMansLook();
    }

    protected override void Restore()
    {
        foreach (GameObject body in made) if (body != null) Destroy(body);
        made.Clear();
        if (view != null && view.FirstPersonSelected) view.SetFirstPerson(false);
        if (movement != null) PutAce(startAt);
    }

    // ------------------------------------------------------------------ 1. the passing birds

    IEnumerator TheBirds()
    {
        PassingBirdShadows keeper = PassingBirdShadows.Instance;
        Check(keeper != null, "the passing birds' keeper is in the scene (made by itself as the scene loaded)");
        if (keeper == null) yield break;
        if (keeper.Birds.Count == 0)
        {
            Note("no passing birds in this scene: nothing to keep from casting shadows");
            yield break;
        }
        string Casting() => string.Join(", ", keeper.Birds.Where(r => r != null && r.shadowCastingMode != ShadowCastingMode.Off).Select(r => r.name));
        string roots = string.Join(", ", keeper.Birds.Where(r => r != null).Select(r => Root(r.transform)).Distinct());
        Check(Casting().Length == 0, $"the passing birds cast no shadow: {keeper.Birds.Count} renderer(s) under {roots}" +
                                     (Casting().Length > 0 ? $"; still casting: {Casting()}" : $" ({keeper.SwitchedOff} switched off as the scene started)"));
        Check(keeper.Birds.All(r => r == null || PassingBirdShadows.IsBird(Root(r.transform))),
            "...found by name, and only the birds (never their route markers)");
        yield return Seconds(3f);
        Check(Casting().Length == 0 && keeper.TurnedBackOn == 0,
            $"...still none 3 s later, the birds flying; nothing turned one back on ({keeper.TurnedBackOn})");
    }

    // The bird's own object: the top of its renderer's chain that is named as a passing bird.
    static string Root(Transform t)
    {
        for (Transform p = t; p != null; p = p.parent) if (PassingBirdShadows.IsBird(p.name)) return p.name;
        return t.name;
    }

    // ------------------------------------------------------------------ 2. world text through walls

    IEnumerator WorldText()
    {
        var through = new List<string>();
        foreach (TextMesh text in FindObjectsByType<TextMesh>(FindObjectsInactive.Exclude))
        {
            Renderer r = text != null ? text.GetComponent<Renderer>() : null;
            if (r != null && r.enabled && !string.IsNullOrWhiteSpace(text.text)) through.Add($"{PathOf(text.transform)} (\"{Short(text.text)}\")");
        }
        foreach (TextMeshPro text in FindObjectsByType<TextMeshPro>(FindObjectsInactive.Exclude))
        {
            Material m = text != null ? text.fontSharedMaterial : null;
            string shader = m != null && m.shader != null ? m.shader.name : "";
            if (text != null && text.isActiveAndEnabled && shader.IndexOf("Overlay", StringComparison.OrdinalIgnoreCase) >= 0)
                through.Add($"{PathOf(text.transform)} ({shader})");
        }
        Check(through.Count == 0, "no world text draws through walls (no legacy TextMesh drawn, no world TextMesh Pro on an Overlay shader)" +
                                  (through.Count > 0 ? ": " + string.Join("; ", through.Take(6)) : ""));

        GracePhotoDisplay photo = FindAnyObjectByType<GracePhotoDisplay>();
        if (photo == null)
        {
            Note("Grace's photo isn't in this scene (Fixit Fidget › Content › Grace showcase isn't installed here): its caption isn't checked");
            yield break;
        }
        yield return Until(() => photo.DisplayedVariant.Length > 0, 3f, "Grace's photo hangs in the café (the lab save holds her print)");
        TextMeshPro drawn = photo.WorldCaption;
        TextMesh old = photo.OldCaption;
        Renderer drawnRenderer = drawn != null ? drawn.GetComponent<Renderer>() : null;
        Check(drawn != null && drawn.isActiveAndEnabled && drawnRenderer != null && drawnRenderer.enabled
              && drawn.text.StartsWith("FINALLY IN THE FRAME", StringComparison.Ordinal),
            $"its caption is TextMesh Pro, drawn (\"{Short(drawn != null ? drawn.text : "")}\")");
        string shaderName = drawn != null && drawn.fontSharedMaterial != null && drawn.fontSharedMaterial.shader != null ? drawn.fontSharedMaterial.shader.name : "";
        Check(drawn != null && drawn.font == UiSkin.Font && shaderName.Length > 0 && shaderName.IndexOf("Overlay", StringComparison.OrdinalIgnoreCase) < 0
              && shaderName != "GUI/Text Shader",
            $"...in the game's font ({(drawn != null && drawn.font != null ? drawn.font.name : "none")}), on a shader walls hide ({shaderName})");
        Renderer oldRenderer = old != null ? old.GetComponent<Renderer>() : null;
        Check(oldRenderer == null || !oldRenderer.enabled, "...and the old TextMesh caption isn't drawn (it ignored walls)");
        if (old != null && drawn != null)
            Check(Mathf.Abs(drawn.fontSize - (old.fontSize > 0 ? old.fontSize : 16) * old.characterSize) < .01f
                  && Vector3.Distance(drawn.transform.position, old.transform.position) < .001f,
                $"...the same size and place ({drawn.fontSize:0.000})");
        // Photos: from Back Street, at the café's back wall where the photo hangs inside (nothing shows through), and from the room.
        // A text reads from its -forward side (the room); its +forward goes through the wall to the street.
        if (movement != null && view != null && drawn != null)
        {
            Vector3 at = drawn.transform.position;
            Vector3 outward = Flat(drawn.transform.forward).normalized;
            if (outward.sqrMagnitude < .01f) outward = Vector3.forward;
            Vector3 level = Vector3.up * (startAt.y - at.y);
            yield return LookAt(at + outward * 2.6f + level, at, "02-the-back-wall-from-back-street");
            yield return LookAt(at - outward * 3.2f + level, at, "03-the-photo-from-the-room");
            view.SetFirstPerson(false);
            PutAce(startAt);
            yield return Seconds(.5f);
        }
    }

    // Ace stands at a spot (feet on whatever is under it), in first person, looking at a point; a photo.
    IEnumerator LookAt(Vector3 feet, Vector3 point, string photoName)
    {
        if (Physics.Raycast(feet + Vector3.up * 2f, Vector3.down, out RaycastHit ground, 4f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            feet.y = ground.point.y + 1f;
        PutAce(feet);
        if (!view.FirstPersonSelected && !view.SetFirstPerson(true)) { Note($"{photoName}: first person wasn't available"); yield break; }
        Vector3 to = point - view.firstPersonCamera.transform.position;
        float yaw = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg;
        float pitch = -Mathf.Atan2(to.y, new Vector2(to.x, to.z).magnitude) * Mathf.Rad2Deg;
        view.LookTo(yaw, pitch);
        yield return Seconds(1.2f);
        yield return Photo(photoName);
    }

    void PutAce(Vector3 at)
    {
        var controller = movement.GetComponent<CharacterController>();
        bool was = controller != null && controller.enabled;
        if (controller != null) controller.enabled = false;
        movement.transform.position = at;
        if (controller != null) controller.enabled = was;
    }

    // ------------------------------------------------------------------ 3. the man at the bins' look

    IEnumerator TheMansLook()
    {
        NightZeroSet set = FindAnyObjectByType<NightZeroSet>();
        if (set == null || set.look == null)
        {
            Note("no bins set with his look in this scene (Fixit Fidget › Night › Bins 1): his look isn't checked");
            yield break;
        }
        string his = set.look.name;
        string[] alike = CustomerProfile.LookAlikesOf(his);
        Check(CustomerProfile.IsStandInLook(his), $"his look ({his}) is kept for him (NightZeroSet)");
        Check(alike.Length > 0 && alike.All(CustomerProfile.IsKeptOutfit),
            $"...and its look-alike CC0 outfit(s) with it ({string.Join(", ", alike)}: a dark suit, a red tie, sunglasses)");

        PatronSpawner patrons = FindAnyObjectByType<PatronSpawner>();
        CustomerSpawner customers = FindAnyObjectByType<CustomerSpawner>();
        GameObject patronPrefab = patrons != null ? patrons.PatronPrefab : null;
        GameObject customerPrefab = customers != null ? typeof(CustomerSpawner).GetField("customerPrefab", Any)?.GetValue(customers) as GameObject : null;
        Check(patronPrefab != null && customerPrefab != null, "the café's walk-in and patron prefabs are there to make bodies from");
        if (patronPrefab == null || customerPrefab == null) yield break;

        // Out of sight, under the café: nothing walks, nothing is seen; only their looks are dealt.
        Vector3 under = new Vector3(0f, -40f, 9f);
        var ownBodies = new List<GameObject>();
        var cityBodies = new List<GameObject>();
        for (int i = 0; i < Bodies; i++)
        {
            ownBodies.Add(Body(i % 2 == 0 ? customerPrefab : patronPrefab, under + Vector3.right * i, 1f, $"World looks check - own body {i}"));
            cityBodies.Add(Body(i % 2 == 0 ? customerPrefab : patronPrefab, under + Vector3.right * i + Vector3.forward * 2f, 0f, $"World looks check - city look {i}"));
        }
        yield return Frames(3);   // their Start deals their looks (PolygonNpcVisual)

        // The CC0 body forced: a fifth of the men's walk-ins and patrons keep it, in one of its outfits.
        var outfitsWorn = new List<string>();
        var wrong = new List<string>();
        foreach (GameObject body in ownBodies)
        {
            if (body == null) continue;
            PolygonNpcVisual city = body.GetComponent<PolygonNpcVisual>();
            NpcVisualVariants own = body.GetComponent<NpcVisualVariants>();
            if (city != null && city.ActiveAppearance >= 0) { wrong.Add($"{body.name} was dealt a city look ({city.ActiveAppearanceName})"); continue; }
            if (own == null || own.ActiveAppearance < 0) continue;
            outfitsWorn.Add(own.ActiveAppearanceName);
            if (Array.IndexOf(alike, own.ActiveAppearanceName) >= 0) wrong.Add($"{body.name} wears the \"{own.ActiveAppearanceName}\"");
        }
        Check(outfitsWorn.Count >= Bodies / 2 && wrong.Count == 0,
            $"{outfitsWorn.Count} walk-ins and patrons in the CC0 body: none in his look-alike (outfits worn: " +
            $"{string.Join(", ", outfitsWorn.GroupBy(o => o).Select(g => $"{g.Key} x{g.Count()}"))})" + (wrong.Count > 0 ? "; " + string.Join("; ", wrong) : ""));
        Check(outfitsWorn.Distinct().Count() >= Mathf.Min(3, outfitsWorn.Count), "...the other outfits still spread among them");

        // A city look forced: never his.
        var cityWorn = new List<string>();
        foreach (GameObject body in cityBodies)
        {
            PolygonNpcVisual city = body != null ? body.GetComponent<PolygonNpcVisual>() : null;
            if (city != null && city.ActiveAppearance >= 0) cityWorn.Add(city.ActiveAppearanceName);
        }
        if (cityWorn.Count == 0) Note("no city looks dealt (the purchased art isn't on this machine): the CC0 half is the check");
        Check(!cityWorn.Contains(his), $"{cityWorn.Count} walk-ins and patrons dealt a city look: none in his ({his}; dealt " +
                                       $"{string.Join(", ", cityWorn.Distinct().Take(8))}{(cityWorn.Distinct().Count() > 8 ? ", ..." : "")})");

        // Asked straight for the look-alike: the next outfit along is worn.
        NpcVisualVariants anyOwn = ownBodies.Where(b => b != null).Select(b => b.GetComponent<NpcVisualVariants>()).FirstOrDefault(o => o != null && o.AppearanceCount > 0);
        int suit = -1;
        if (anyOwn != null)
            for (int i = 0; i < anyOwn.AppearanceCount; i++)
                if (Array.IndexOf(alike, anyOwn.LabelOf(i)) >= 0) { suit = i; break; }
        if (anyOwn != null && suit >= 0)
        {
            anyOwn.ApplyAppearance(suit);
            Check(anyOwn.ActiveAppearance != suit && Array.IndexOf(alike, anyOwn.ActiveAppearanceName) < 0,
                $"asked straight for the \"{anyOwn.LabelOf(suit)}\", an own body wears the next outfit instead ({anyOwn.ActiveAppearanceName})");
        }
        else Note("no own body with the look-alike outfit to ask for (the prefabs' CC0 outfits have none)");

        foreach (GameObject body in made) if (body != null) Destroy(body);
        made.Clear();
        yield return Frames(2);
    }

    // A body from a café prefab with only its looks awake: made under an inactive holder so its brain, its navigation and its
    // seat never wake (nothing walks off, no agent warns about the navmesh); the customer's brain and talk taken off as the start
    // screen's crowd does; its share of the CC0 bodies set (1: always its own body, 0: always a city look).
    GameObject Body(GameObject prefab, Vector3 at, float keepOriginal, string name)
    {
        var holder = new GameObject("World looks check - holder");
        holder.SetActive(false);
        GameObject body = Instantiate(prefab, at, Quaternion.identity, holder.transform);
        body.name = name;
        foreach (CustomerInteractable talk in body.GetComponents<CustomerInteractable>()) DestroyImmediate(talk);
        foreach (CustomerBrain brain in body.GetComponents<CustomerBrain>()) DestroyImmediate(brain);
        foreach (Behaviour b in body.GetComponentsInChildren<Behaviour>(true))
            if (!(b is PolygonNpcVisual) && !(b is NpcVisualVariants) && !(b is Animator)) b.enabled = false;
        PolygonNpcVisual visual = body.GetComponent<PolygonNpcVisual>();
        FieldInfo share = typeof(PolygonNpcVisual).GetField("keepOriginalShare", Any);
        if (visual != null && share != null) share.SetValue(visual, keepOriginal);
        body.transform.SetParent(null, true);
        Destroy(holder);
        made.Add(body);
        return body;
    }

    static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);

    static string PathOf(Transform t)
    {
        string path = t.name;
        for (Transform p = t.parent; p != null; p = p.parent) path = p.name + "/" + path;
        return path;
    }
}
