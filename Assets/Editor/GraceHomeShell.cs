#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// ---------------------------------------------------------------------------
// GRACE'S NEW HOUSE: ITS SHELL AS MESHES (16 Nov 2026; claude/grace-house-kitpass-design-2026-11-16.md §1 call 8, §4)
//
// The walls, floors, ceilings and trims are made here from the plan, not modelled: each wall is cut round its doorways and
// windows to the plan's sizes, each face takes its own room's finish (a wall between the dining room and the hall is oxblood on
// one side and cream on the other), and every face's texture coordinates are in metres (1 UV = 1 m: a wallpaper or a floor
// texture tiles at its real size whatever the wall's length); the skirting, picture rail and cornice are profiles run along the
// real faces, stopping at every opening. All in the house root's own space, where plan (x, y, z) is (-x, z, y) (GraceHouse.World).
// ---------------------------------------------------------------------------
sealed class GraceHomeMesh
{
    readonly List<Vector3> v = new();
    readonly List<Vector3> n = new();
    readonly List<Vector2> uv = new();
    readonly List<List<int>> subs = new();
    readonly List<Material> mats = new();

    /// <summary>Every mesh made since the last Reset: the build's own (the prefab step keeps exactly these beside the prefab, and
    /// never a mesh the café's scene owns).</summary>
    public static readonly HashSet<Mesh> Made = new();
    public static void Reset() => Made.Clear();

    /// <summary>Where a vertical face's texture starts counting up from (the height of its storey's floor, in the root's space): a
    /// wallpaper's or a tiled dado's first row sits on the floor whichever storey it's on.</summary>
    public float vFrom;

    public bool Empty => v.Count == 0;
    public int Triangles { get { int t = 0; foreach (var s in subs) t += s.Count / 3; return t; } }

    int Sub(Material m)
    {
        int i = mats.IndexOf(m);
        if (i >= 0) return i;
        mats.Add(m);
        subs.Add(new List<int>());
        return mats.Count - 1;
    }

    /// <summary>Plan metres (x, y, z) to the root's own space.</summary>
    public static Vector3 L(float x, float y, float z) => new Vector3(-x, z, y);
    /// <summary>A plan direction to the root's own space.</summary>
    public static Vector3 LD(float x, float y, float z) => new Vector3(-x, z, y);

    /// <summary>A flat quad: four corners in order round it (local space), its normal, a texture coordinate a corner.</summary>
    public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 normal, Vector2 ua, Vector2 ub, Vector2 uc, Vector2 ud, Material m)
    {
        if ((a - c).sqrMagnitude < 1e-8f || (b - d).sqrMagnitude < 1e-8f) return;
        int s = Sub(m), k = v.Count;
        v.Add(a); v.Add(b); v.Add(c); v.Add(d);
        for (int i = 0; i < 4; i++) n.Add(normal);
        uv.Add(ua); uv.Add(ub); uv.Add(uc); uv.Add(ud);
        // Unity's front face: the cross of its first two edges points at the viewer.
        if (Vector3.Dot(Vector3.Cross(b - a, c - a), normal) >= 0f) subs[s].AddRange(new[] { k, k + 1, k + 2, k, k + 2, k + 3 });
        else subs[s].AddRange(new[] { k, k + 2, k + 1, k, k + 3, k + 2 });
    }

    /// <summary>A quad in a vertical plane, its texture in metres: u along the face to the viewer's right, v up.</summary>
    public void Vertical(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 normal, Material m)
    {
        Vector3 right = Vector3.Cross(normal, Vector3.up).normalized;
        Vector2 U(Vector3 p) => new Vector2(Vector3.Dot(p, right), p.y - vFrom);
        Quad(a, b, c, d, normal, U(a), U(b), U(c), U(d), m);
    }

    /// <summary>A wall face: along x at plan y = t (fixedY), or along y at plan x = t; from s0 to s1 along it, z0 to z1 up;
    /// facing +axis (side 1) or -axis (side -1).</summary>
    public void WallFace(bool fixedY, float t, float s0, float s1, float z0, float z1, int side, Material m)
    {
        if (s1 - s0 < .001f || z1 - z0 < .001f) return;
        Vector3 P(float s, float z) => fixedY ? L(s, t, z) : L(t, s, z);
        Vector3 normal = fixedY ? LD(0f, side, 0f) : LD(side, 0f, 0f);
        Vertical(P(s0, z0), P(s1, z0), P(s1, z1), P(s0, z1), normal, m);
    }

    /// <summary>A horizontal rectangle in plan metres at height z, facing up or down; its texture in plan metres.</summary>
    public void Flat(float x0, float y0, float x1, float y1, float z, bool up, Material m)
    {
        if (x1 - x0 < .001f || y1 - y0 < .001f) return;
        Quad(L(x0, y0, z), L(x1, y0, z), L(x1, y1, z), L(x0, y1, z), up ? Vector3.up : Vector3.down,
             new Vector2(x0, y0), new Vector2(x1, y0), new Vector2(x1, y1), new Vector2(x0, y1), m);
    }

    /// <summary>A box in plan metres, every face (or those not left out: -x +x -y +y -z +z).</summary>
    public void Box(float x0, float y0, float z0, float x1, float y1, float z1, Material m, bool nx = true, bool px = true, bool ny = true,
                    bool py = true, bool nz = true, bool pz = true)
    {
        if (nx) WallFace(false, x0, y0, y1, z0, z1, -1, m);
        if (px) WallFace(false, x1, y0, y1, z0, z1, 1, m);
        if (ny) WallFace(true, y0, x0, x1, z0, z1, -1, m);
        if (py) WallFace(true, y1, x0, x1, z0, z1, 1, m);
        if (nz) Flat(x0, y0, x1, y1, z0, false, m);
        if (pz) Flat(x0, y0, x1, y1, z1, true, m);
    }

    /// <summary>
    /// A moulding: a profile (out from the face, up from the base) run along a face from s0 to s1, the face along x at plan
    /// y = t (fixedY) or along y at plan x = t, standing out toward side; capped at both ends.
    /// </summary>
    public void Run(bool fixedY, float t, float s0, float s1, int side, float baseZ, Vector2[] profile, Material m)
    {
        if (s1 - s0 < .01f || profile.Length < 2) return;
        Vector3 P(float s, Vector2 p)
        {
            float o = t + side * p.x;
            return fixedY ? L(s, o, baseZ + p.y) : L(o, s, baseZ + p.y);
        }
        Vector3 outward = fixedY ? LD(0f, side, 0f) : LD(side, 0f, 0f);
        float along = 0f;
        for (int i = 0; i + 1 < profile.Length; i++)
        {
            Vector2 a = profile[i], b = profile[i + 1];
            Vector2 d = b - a;
            if (d.sqrMagnitude < 1e-10f) continue;
            // The segment's normal in the profile's plane: the profiles run anticlockwise (out along the bottom, up the front,
            // back along the top), so the right-hand side of each segment is outside.
            Vector2 pn = new Vector2(d.y, -d.x).normalized;
            Vector3 normal = (outward * pn.x + Vector3.up * pn.y).normalized;
            float len = d.magnitude;
            Quad(P(s0, a), P(s1, a), P(s1, b), P(s0, b), normal,
                 new Vector2(s0, along), new Vector2(s1, along), new Vector2(s1, along + len), new Vector2(s0, along + len), m);
            along += len;
        }
        // The ends: a fan from the profile's first point (the profiles are convex).
        Vector3 axis = fixedY ? LD(1f, 0f, 0f) : LD(0f, 1f, 0f);
        foreach ((float s, Vector3 normal) in new[] { (s0, -axis), (s1, axis) })
            for (int i = 1; i + 1 < profile.Length; i++)
            {
                Vector3 a = P(s, profile[0]), b = P(s, profile[i]), c = P(s, profile[i + 1]);
                Quad(a, b, c, c, normal, profile[0], profile[i], profile[i + 1], profile[i + 1], m);
            }
    }

    /// <summary>The mesh as an object under parent (a renderer with its materials; no collider: the build adds its own).</summary>
    public GameObject Make(string name, Transform parent, bool castShadows = true)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        if (Empty) return go;
        var mesh = new Mesh { name = name, indexFormat = v.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
        mesh.SetVertices(v);
        mesh.SetNormals(n);
        mesh.SetUVs(0, uv);
        mesh.subMeshCount = subs.Count;
        for (int i = 0; i < subs.Count; i++) mesh.SetTriangles(subs[i], i);
        mesh.RecalculateBounds();
        mesh.RecalculateTangents();
        Made.Add(mesh);
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        var r = go.AddComponent<MeshRenderer>();
        r.sharedMaterials = mats.ToArray();
        r.shadowCastingMode = castShadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
        return go;
    }

    // ---- the house's mouldings (metres: out from the face, up from the base) ----

    /// <summary>A Victorian skirting, chunky: 16 cm tall, 2.2 cm proud, a bevel and a bead at the top.</summary>
    public static readonly Vector2[] Skirting = { new(0f, 0f), new(.022f, 0f), new(.022f, .125f), new(.014f, .15f), new(.006f, .16f), new(0f, .16f) };
    /// <summary>A picture rail: 4 cm tall, 2 cm proud, round-fronted.</summary>
    public static readonly Vector2[] PictureRail = { new(0f, -.02f), new(.012f, -.018f), new(.02f, -.006f), new(.02f, .006f), new(.012f, .018f), new(0f, .02f) };
    /// <summary>A cove cornice under the ceiling: 12 cm down the wall, 12 cm across the ceiling.</summary>
    public static readonly Vector2[] Cornice = { new(0f, -.12f), new(.012f, -.118f), new(.035f, -.1f), new(.07f, -.06f), new(.1f, -.025f), new(.118f, -.012f), new(.12f, 0f), new(0f, 0f) };
}
#endif
