#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;

// ---------------------------------------------------------------------------
// THE PITCH AND THE STATIONS, MEASURED (14 Nov 2026; storyboard 1, step 3)
//
// Before the cart's morning is rebuilt across the street, what is really there is written down: the ground Ace and the
// morning's people stand on (heights, and whose collider), what stands on and round the pitch, what keeps the player in
// by day, where the walkable floor ends, who walks and drives the street, and how the café's three stations (the till
// and its queue, the repair mat, the drinks machine) are put together, so each can be seated on the barrow's top.
//
//   Fixit Fidget > Cart > Cart 0 - Measure the pitch and the stations (read-only)
//
// Nothing is changed. The report and three plans to scale go to Logs/Cart/site-<stamp>/.
// ---------------------------------------------------------------------------
internal static class CartSiteSteps
{
    const string Tag = "[Cart site] ";
    const string CafeRoot = "ACE'S CAFE - layout study 02";
    // The plan's window: the south pavement and the car park's first bays, the street, the shop's apron.
    const float X0 = -12f, X1 = 10f, Z0 = -20f, Z1 = -2f;

    [MenuItem("Fixit Fidget/Cart/Cart 0 - Measure the pitch and the stations (read-only)")]
    static void Survey()
    {
        try
        {
            string folder = Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Logs", "Cart",
                "site-" + DateTime.Now.ToString("yyyy-MM-dd_HHmmss", CultureInfo.InvariantCulture));
            Directory.CreateDirectory(folder);
            var said = new StringBuilder();
            Vector3 pitch = CartKitSteps.Pitch;
            said.AppendLine("The pitch and the stations, measured " + DateTime.Now.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture) + " (nothing was changed)");
            said.AppendLine("The pitch: (" + F(pitch.x) + ", " + F(pitch.y) + ", " + F(pitch.z) + ")");
            said.AppendLine();

            // ---- plans to scale (north up; 60 px a metre; x -12 left to 10, z -2 top to -20)
            float w = X1 - X0, h = Z1 - Z0;
            var eye = new Vector3((X0 + X1) * .5f, 200f, (Z0 + Z1) * .5f);
            ShutShopSteps.Elevation(Path.Combine(folder, "plan-all.png"), eye, Vector3.down, w, h, 1f, 201f, 60);
            ShutShopSteps.Elevation(Path.Combine(folder, "plan-ground.png"), eye, Vector3.down, w, h, 199.55f, 201f, 60);      // y <= 0.45
            ShutShopSteps.Elevation(Path.Combine(folder, "plan-standing.png"), eye, Vector3.down, w, h, 194f, 199.7f, 60);     // y 0.3 to 6
            said.AppendLine("plan-*.png: 60 px a metre, x " + F(X0) + " (left) to " + F(X1) + ", z " + F(Z1) + " (top) to " + F(Z0) + "; -ground draws y <= 0.45, -standing y 0.3 to 6; magenta where nothing is drawn");
            said.AppendLine();

            GameObject root = GameObject.Find(CafeRoot);
            Transform cafe = root != null ? root.transform : null;
            Physics.SyncTransforms();

            // ---- the ground, by a ray straight down every half metre
            var whose = new Dictionary<string, char>();
            var legend = new List<string>();
            said.AppendLine("THE GROUND (a ray down from y 6 every 0.5 m, triggers ignored): height in cm, then the collider's letter. Rows north to south.");
            var header = new StringBuilder("   z \\ x ");
            for (float x = X0; x <= X1 + .001f; x += .5f) header.Append(F1(x).PadLeft(7));
            said.AppendLine(header.ToString());
            for (float z = Z1; z >= Z0 - .001f; z -= .5f)
            {
                var row = new StringBuilder(F1(z).PadLeft(8) + " ");
                for (float x = X0; x <= X1 + .001f; x += .5f)
                {
                    if (!Physics.Raycast(new Vector3(x, 6f, z), Vector3.down, out RaycastHit hit, 12f, ~0, QueryTriggerInteraction.Ignore)) { row.Append("      -"); continue; }
                    string path = FullPath(hit.collider.transform, null);
                    if (!whose.TryGetValue(path, out char letter))
                    {
                        letter = whose.Count < 26 ? (char)('a' + whose.Count) : whose.Count < 52 ? (char)('A' + whose.Count - 26) : '?';
                        whose[path] = letter;
                        legend.Add("  " + letter + "  " + path + "  | " + hit.collider.GetType().Name + " | layer " + LayerMask.LayerToName(hit.collider.gameObject.layer) + " | " + Span(hit.collider.bounds));
                    }
                    row.Append((Mathf.RoundToInt(hit.point.y * 100f).ToString(CultureInfo.InvariantCulture) + letter).PadLeft(7));
                }
                said.AppendLine(row.ToString());
            }
            said.AppendLine("Whose collider:");
            foreach (string line in legend) said.AppendLine(line);
            said.AppendLine();

            // ---- every collider in the window
            Bounds window = MinMax(new Vector3(X0, -.5f, Z0), new Vector3(X1, 4f, -3.2f));
            Bounds apron = MinMax(new Vector3(-12f, -.5f, -5.2f), new Vector3(12f, 4f, .6f));
            var colliderLines = new List<(float z, string line)>();
            foreach (Collider c in CafeSecondPassSteps.InScene<Collider>())
            {
                if (c == null || !c.enabled || !c.gameObject.activeInHierarchy) continue;
                Bounds b = c.bounds;
                bool inWindow = window.Intersects(b), onApron = apron.Intersects(b);
                if (!inWindow && !onApron) continue;
                if (b.size.x > 150f && b.size.z > 150f && !inWindow) continue;
                bool drawn = c.GetComponent<Renderer>() != null && c.GetComponent<Renderer>().enabled;
                if (!inWindow && drawn) continue;   // on the apron only what isn't drawn is asked for (the day's walls)
                colliderLines.Add((b.center.z, (inWindow ? "window" : "apron ") + " | " + Span(b) + " | " + c.GetType().Name + (c.isTrigger ? " TRIGGER" : "") + (drawn ? "" : " (not drawn)") +
                    " | layer " + LayerMask.LayerToName(c.gameObject.layer) + " | " + FullPath(c.transform, null) + Behaviours(c.gameObject)));
            }
            said.AppendLine("COLLIDERS in the window (x " + F(X0) + ".." + F(X1) + ", z " + F(Z0) + "..-3.2, y -0.5..4), and on the apron those that are not drawn (" + colliderLines.Count + "), north to south:");
            foreach ((float z, string line) in colliderLines.OrderByDescending(l => l.z)) said.AppendLine("  " + line);
            said.AppendLine();

            // ---- what is drawn on and round the pitch
            Bounds zone = MinMax(new Vector3(-9f, -.2f, -16.5f), new Vector3(7f, 6f, -9.5f));
            var drawnLines = new List<string>();
            foreach (Renderer r in CafeSecondPassSteps.InScene<Renderer>())
            {
                if (r == null || !r.enabled || !r.gameObject.activeInHierarchy) continue;
                if (r is ParticleSystemRenderer || r is TrailRenderer || r is LineRenderer) continue;
                Bounds b = r.bounds;
                if (!zone.Intersects(b)) continue;
                string mats = string.Join(", ", r.sharedMaterials.Select(m => m != null ? m.name : "(none)"));
                drawnLines.Add(Span(b) + " | " + FullPath(r.transform, null) + " | " + mats + (r.forceRenderingOff ? " | FORCED OFF" : ""));
            }
            drawnLines.Sort(StringComparer.Ordinal);
            said.AppendLine("DRAWN on and round the pitch (x -9..7, z -16.5..-9.5): " + drawnLines.Count);
            foreach (string line in drawnLines) said.AppendLine("  " + line);
            said.AppendLine();

            // ---- lights on the street
            said.AppendLine("LIGHTS in the window:");
            CafeDaylight daylight = CafeSecondPassSteps.InScene<CafeDaylight>().FirstOrDefault();
            foreach (Light light in CafeSecondPassSteps.InScene<Light>().Where(l => l != null && l.isActiveAndEnabled))
            {
                Vector3 p = light.transform.position;
                if (p.x < X0 || p.x > X1 || p.z < Z0 || p.z > Z1) continue;
                bool warm = daylight != null && daylight.warmLights != null && daylight.warmLights.Contains(light);
                said.AppendLine("  (" + F(p.x) + ", " + F(p.y) + ", " + F(p.z) + ") | " + light.type + " | " + F(light.intensity) + ", range " + F(light.range) + " | #" + ColorUtility.ToHtmlStringRGB(light.color) +
                                " | " + light.shadows + (warm ? " | one of CafeDaylight's warm lights" : "") + " | " + FullPath(light.transform, null));
            }
            said.AppendLine();

            // ---- the walkable floor
            NavMeshTriangulation tri = NavMesh.CalculateTriangulation();
            if (tri.vertices == null || tri.vertices.Length == 0) said.AppendLine("NAVMESH: none loaded in Edit mode.");
            else
            {
                Vector3 min = tri.vertices[0], max = tri.vertices[0];
                foreach (Vector3 v in tri.vertices) { min = Vector3.Min(min, v); max = Vector3.Max(max, v); }
                said.AppendLine("NAVMESH: " + tri.vertices.Length + " vertices, x " + F(min.x) + ".." + F(max.x) + " y " + F(min.y) + ".." + F(max.y) + " z " + F(min.z) + ".." + F(max.z));
            }
            said.AppendLine("  nearest walkable point within 3 m of the pitch: " + (NavMesh.SamplePosition(pitch + Vector3.up, out NavMeshHit near, 3f, NavMesh.AllAreas) ? Point(near.position) : "none"));
            for (int i = 0; i < NavMesh.GetSettingsCount(); i++)
            {
                NavMeshBuildSettings s = NavMesh.GetSettingsByIndex(i);
                said.AppendLine("  agent type " + s.agentTypeID + " \"" + NavMesh.GetSettingsNameFromID(s.agentTypeID) + "\": radius " + F(s.agentRadius) + ", height " + F(s.agentHeight) + ", step " + F(s.agentClimb) + ", slope " + F(s.agentSlope));
            }
            foreach (MonoBehaviour b in CafeSecondPassSteps.InScene<MonoBehaviour>().Where(m => m != null && m.GetType().Name == "NavMeshSurface"))
                said.AppendLine("  NavMeshSurface on " + FullPath(b.transform, null) + (b.isActiveAndEnabled ? "" : " (off)") + Fields(b, 0));
            foreach (NavMeshAgent agent in CafeSecondPassSteps.InScene<NavMeshAgent>().Take(12))
                said.AppendLine("  NavMeshAgent on " + FullPath(agent.transform, null) + ": type " + agent.agentTypeID + ", radius " + F(agent.radius) + ", speed " + F(agent.speed) + (agent.gameObject.activeInHierarchy ? "" : " (off)"));
            said.AppendLine();

            // ---- who walks and drives the street
            string[] movers = { "Car", "Traffic", "Vehicle", "Arrival", "Neighbor", "Neighbour", "Walker", "Stroll", "Route", "Pedestrian", "Patron", "Parking", "Bird", "Spawner" };
            said.AppendLine("WHO MOVES in the scene (behaviours whose type says so):");
            foreach (IGrouping<Type, MonoBehaviour> group in CafeSecondPassSteps.InScene<MonoBehaviour>().Where(m => m != null && movers.Any(k => m.GetType().Name.IndexOf(k, StringComparison.OrdinalIgnoreCase) >= 0))
                         .GroupBy(m => m.GetType()).OrderBy(g => g.Key.Name))
            {
                said.AppendLine("  " + group.Key.Name + " x " + group.Count());
                foreach (MonoBehaviour m in group.Take(8))
                    said.AppendLine("      " + (m.isActiveAndEnabled ? "on " : "off") + " " + FullPath(m.transform, null) + " at " + Point(m.transform.position));
                if (group.Count() <= 3) foreach (MonoBehaviour m in group) said.Append(Fields(m, 6));
            }
            said.AppendLine();

            // ---- the player
            foreach (CharacterController body in CafeSecondPassSteps.InScene<CharacterController>())
                said.AppendLine("PLAYER BODY: " + FullPath(body.transform, null) + " at " + Point(body.transform.position) + ", turned " + F(body.transform.eulerAngles.y) + "; radius " + F(body.radius) + ", height " + F(body.height) +
                                ", centre " + Point(body.center) + ", step " + F(body.stepOffset) + ", slope " + F(body.slopeLimit) + ", layer " + LayerMask.LayerToName(body.gameObject.layer) + Behaviours(body.gameObject));
            said.AppendLine();

            // ---- the three stations, piece by piece
            foreach (string group in new[] { "02 - intake and queue", "03 - repair work area", "04 - drinks work area" })
            {
                Transform station = cafe != null ? cafe.Find(group) : null;
                if (station == null) { said.AppendLine("STATION \"" + group + "\": NOT FOUND"); continue; }
                said.AppendLine("STATION \"" + group + "\" at " + Point(station.position) + ", turned " + F(station.eulerAngles.y) + ", scale " + Point(station.lossyScale) +
                                ": name | where (world) | turned | drawn bounds | collider | behaviours");
                Walk(station, 1, 6, said);
                said.AppendLine();
            }

            // ---- every behaviour of the project's own in the three stations, with what it holds (each once)
            said.AppendLine("WHAT THE STATIONS' BEHAVIOURS HOLD:");
            foreach (string group in new[] { "02 - intake and queue", "03 - repair work area", "04 - drinks work area" })
            {
                Transform station = cafe != null ? cafe.Find(group) : null;
                if (station == null) continue;
                foreach (MonoBehaviour m in station.GetComponentsInChildren<MonoBehaviour>(true))
                {
                    if (m == null) continue;
                    string space = m.GetType().Namespace ?? "";
                    if (space.StartsWith("Unity", StringComparison.Ordinal) || space.StartsWith("TMPro", StringComparison.Ordinal) || space.StartsWith("Cinemachine", StringComparison.Ordinal)) continue;
                    if (m.GetType().Name == "ToolPickup" || m.GetType().Name == "IntakeTray" || m.GetType().Name == "BeveragePaddleMotion") continue;
                    said.Append("  " + m.GetType().Name + " on " + FullPath(m.transform, cafe) + (m.isActiveAndEnabled ? "" : " (off)") + Fields(m, 0));
                }
            }
            said.AppendLine();

            // ---- the street's own life: who walks where
            foreach (MonoBehaviour life in CafeSecondPassSteps.InScene<MonoBehaviour>().Where(m => m != null && m.GetType().Name == "StreetLife"))
            {
                said.AppendLine("STREETLIFE on " + FullPath(life.transform, null) + (life.isActiveAndEnabled ? "" : " (off)") + ":");
                FieldInfo actorsField = life.GetType().GetField("actors", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                if (!(actorsField?.GetValue(life) is IList actors)) { said.Append(Fields(life, 0)); continue; }
                Bounds pitchBox = MinMax(new Vector3(-4.6f, -1f, -13.75f), new Vector3(4.2f, 3f, -10.85f));
                foreach (object actor in actors)
                {
                    if (actor == null) continue;
                    Type type = actor.GetType();
                    Transform body = type.GetField("actor")?.GetValue(actor) as Transform;
                    Transform[] waypoints = type.GetField("waypoints")?.GetValue(actor) as Transform[];
                    var points = (waypoints ?? new Transform[0]).Where(t => t != null).Select(t => t.position).ToList();
                    bool through = false;
                    for (int i = 0; i < points.Count; i++)
                    {
                        Vector3 a = points[i], b = points[(i + 1) % points.Count];
                        for (float t = 0f; t <= 1f; t += .02f) if (pitchBox.Contains(Vector3.Lerp(a, b, t) + Vector3.up * .5f)) { through = true; break; }
                    }
                    bool nearby = points.Any(p => Mathf.Abs(p.x) < 40f && p.z > -40f && p.z < 30f);
                    if (!nearby && !through) continue;
                    var rest = new List<string>();
                    foreach (FieldInfo field in type.GetFields(BindingFlags.Instance | BindingFlags.Public))
                    {
                        if (field.Name == "actor" || field.Name == "waypoints" || field.Name == "animator") continue;
                        rest.Add(field.Name + " " + Value(field.GetValue(actor), 2));
                    }
                    said.AppendLine("  " + (through ? "THROUGH THE PITCH  " : "                   ") + (body != null ? FullPath(body, cafe) + (body.gameObject.activeInHierarchy ? "" : " (off)") : "(no body)") +
                                    " | " + string.Join(" > ", points.Select(Point)) + " | " + string.Join(", ", rest));
                }
                said.AppendLine("  and what else it holds:" + Fields(life, 0).Replace("actors = ", "actors (listed above) = ").Split('\n').Where(l => !l.Contains("actors (listed above)")).Aggregate("", (acc, l) => acc + "\n" + l));
            }
            said.AppendLine();

            File.WriteAllText(Path.Combine(folder, "report.txt"), said.ToString());
            Debug.Log(Tag + "Survey done: " + folder + " (" + colliderLines.Count + " colliders, " + drawnLines.Count + " drawn things round the pitch; nothing was changed).");
        }
        catch (Exception e) { Debug.LogError(Tag + "Survey FAILED: " + e); }
    }

    static void Walk(Transform t, int depth, int maxDepth, StringBuilder said)
    {
        foreach (Transform child in t)
        {
            var line = new StringBuilder(new string(' ', depth * 2));
            line.Append(child.name).Append(child.gameObject.activeSelf ? "" : " (off)");
            line.Append(" | ").Append(Point(child.position)).Append(" | ").Append(F(child.eulerAngles.y));
            Renderer r = child.GetComponent<Renderer>();
            line.Append(" | ").Append(r != null ? (r.enabled ? "" : "not drawn ") + Span(r.bounds) + " [" + string.Join(", ", r.sharedMaterials.Select(m => m != null ? m.name : "(none)")) + "]" : "-");
            Collider[] cs = child.GetComponents<Collider>();
            line.Append(" | ").Append(cs.Length == 0 ? "-" : string.Join("; ", cs.Select(c => c.GetType().Name + (c.isTrigger ? " TRIGGER" : "") + (c.enabled ? "" : " off") + " " + Span(c.bounds))));
            line.Append(Behaviours(child.gameObject));
            said.AppendLine(line.ToString());
            if (depth < maxDepth) Walk(child, depth + 1, maxDepth, said);
            else if (child.childCount > 0) said.AppendLine(new string(' ', depth * 2 + 2) + "(" + child.GetComponentsInChildren<Transform>(true).Length + " more under it)");
        }
    }

    static string Behaviours(GameObject go)
    {
        string[] names = go.GetComponents<Component>().Where(c => c != null && !(c is Transform) && !(c is Renderer) && !(c is MeshFilter) && !(c is Collider))
            .Select(c => c.GetType().Name + (c is Behaviour b && !b.enabled ? " (off)" : "")).ToArray();
        return names.Length == 0 ? "" : " | " + string.Join(", ", names);
    }

    // A behaviour's public and serialized fields, one a line: numbers and vectors as they are, things in the scene by their
    // path and place, lists by their length and first few.
    static string Fields(object thing, int indent)
    {
        var said = new StringBuilder();
        if (thing == null) return "";
        string pad = new string(' ', indent + 6);
        foreach (FieldInfo field in thing.GetType().GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic))
        {
            if (!field.IsPublic && field.GetCustomAttribute<SerializeField>() == null) continue;
            object value;
            try { value = field.GetValue(thing); } catch { continue; }
            said.Append('\n').Append(pad).Append(field.Name).Append(" = ").Append(Value(value));
        }
        said.Append('\n');
        return said.ToString();
    }

    static string Value(object value, int depth = 0)
    {
        if (value == null) return "null";
        if (value is UnityEngine.Object o) { if (o == null) return "none"; }
        switch (value)
        {
            case string s: return "\"" + s + "\"";
            case float f: return F(f);
            case Vector4 v4: return "(" + F(v4.x) + ", " + F(v4.y) + ", " + F(v4.z) + ", " + F(v4.w) + ")";
            case Vector3 v: return Point(v);
            case Vector2 v2: return "(" + F(v2.x) + ", " + F(v2.y) + ")";
            case Transform t: return FullPath(t, null) + " at " + Point(t.position) + (t.gameObject.activeInHierarchy ? "" : " (off)");
            case GameObject g: return g.scene.IsValid() ? FullPath(g.transform, null) + " at " + Point(g.transform.position) : "asset " + g.name;
            case LineRenderer line:
            {
                var ends = new List<string>();
                for (int i = 0; i < line.positionCount && i < 4; i++) ends.Add(Point(line.useWorldSpace ? line.GetPosition(i) : line.transform.TransformPoint(line.GetPosition(i))));
                return "LineRenderer on " + FullPath(line.transform, null) + " through " + string.Join(" ", ends) + ", width " + F(line.widthMultiplier);
            }
            case Component c: return c.gameObject.scene.IsValid() ? c.GetType().Name + " on " + FullPath(c.transform, null) + " at " + Point(c.transform.position) : "asset " + c.name;
            case UnityEngine.Object other: return other.GetType().Name + " " + other.name;
            case IList list:
            {
                int cap = list.Count > 0 && list[0] is Vector4 ? 3 : 24;
                var items = new List<string>();
                for (int i = 0; i < list.Count && i < cap; i++) items.Add(Value(list[i], depth + 1));
                return "[" + list.Count + "] " + string.Join(" ; ", items) + (list.Count > cap ? " ; ..." : "");
            }
            default:
            {
                Type type = value.GetType();
                if (depth < 3 && type.IsClass && type.IsSerializable && !type.IsPrimitive && type != typeof(string))
                {
                    var parts = new List<string>();
                    foreach (FieldInfo field in type.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic))
                    {
                        if (!field.IsPublic && field.GetCustomAttribute<SerializeField>() == null) continue;
                        object inner;
                        try { inner = field.GetValue(value); } catch { continue; }
                        parts.Add(field.Name + " = " + Value(inner, depth + 1));
                    }
                    return "{ " + string.Join(", ", parts) + " }";
                }
                return Convert.ToString(value, CultureInfo.InvariantCulture);
            }
        }
    }

    static Bounds MinMax(Vector3 min, Vector3 max)
    {
        var b = new Bounds();
        b.SetMinMax(min, max);
        return b;
    }

    static string Span(Bounds b) =>
        "x " + F(b.min.x) + ".." + F(b.max.x) + " y " + F(b.min.y) + ".." + F(b.max.y) + " z " + F(b.min.z) + ".." + F(b.max.z);

    static string Point(Vector3 p) => "(" + F(p.x) + ", " + F(p.y) + ", " + F(p.z) + ")";
    static string F(float v) => v.ToString("0.00", CultureInfo.InvariantCulture);
    static string F1(float v) => v.ToString("0.0", CultureInfo.InvariantCulture);

    static string FullPath(Transform t, Transform under)
    {
        var names = new List<string>();
        for (Transform p = t; p != null && p != under; p = p.parent) names.Add(p.name);
        names.Reverse();
        return string.Join("/", names);
    }
}
#endif
