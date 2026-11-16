"""
Grace's new house (16 Nov 2026), Art A of the kit pass: the architecture and fixtures, built with Python in Blender 5.2
(fixit_blender.py beside it): her stairs and the rail round the stairwell, the kitchen run, the kettle, the island and its
stools, her front door, her bedroom doors, the open doorways, the pocket doors, the bay windows, the back sashes, the back
door, the bath, basin, mirror cabinet and WC, and the light fittings. export_grace_home_arch.py builds, audits and exports
them; review_grace_home_arch.py renders them in their rooms.

EVERY SIZE AND PLACE comes from Tools/claude/grace_house/house.py (imported as H; never retyped here). Plan metres: x east
0..8 (0 = the inside of the west wall), y toward the street 0..14 (0 = the inside of the back wall), heights above the
storey's floor; storey 1's floor at H.UP. Numbers that are not in house.py are this file's own design (named below), or
GraceHomePlan.cs's (CUPBOARD_FROM/TO, SILL, HEAD: export_grace_home_arch.py checks them against the .cs file).

FRAMES (the kit pass's contracts):
  * PLAN-FRAME pieces (GHM_Stairs, GHM_StairRail, GHM_KitchenRun) are modelled in the plan's own frame, Blender (x, -y, z)
    for plan (x, y, z), storey 1 parts at z = H.UP + h, origin at the plan's (0, 0, 0): the Unity step puts them under the
    house root with no offset and no turn. (In Blender, facing the back wall (+Y), east is on the right.)
  * FREE pieces: origin at the bottom centre, the front (the side a person uses) toward -Y, nothing below z = 0.
    Doors: origin at the bottom centre of the opening on the wall's middle plane, the front (-Y) toward the room the
    leaves open into. Windows: origin under the middle of the opening at the storey's FLOOR (z = 0: the sill at 0.9 and
    the head at 2.4 inside the model) on the exterior wall's inner face, the front (-Y) into the room. Ceiling lamps:
    origin at the ceiling rose (the top), hanging down -Z. Wall-hung pieces: origin at the bottom centre of the back.
  * Moving parts are children with their origin on the hinge axis: Leaf, Leaf_L, Leaf_R, Door. Lamps: the lit part is a
    child named Glow (material GHM_Glow_Warm). Drapes and Nets on the bay windows, Curtain on the kitchen's sash.

THE HOUSE STYLE (claude/art-style-guide.md as the brief quotes it; grace_house.py's family): middle-ground cartoon,
chunky, straight sides, one-segment bevels (0.004 to 0.012), flat shading, metallic 0, warm greys, detail in the texture
not the mesh, wood in the named wood materials with box UVs at 1 UV = 1 m (the Unity side's tiling textures), every part
facing whoever uses it. Brands fictional (the cooker is a "Paragon"; no words are drawn).

Nothing here is canon: Grace's taste (a sage kitchen, a cream cooker, teal and rose drapes) is a placeholder for Mansoor.
"""
import math
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
REPO = os.path.dirname(os.path.dirname(HERE))
sys.path.insert(0, HERE)
sys.path.insert(0, os.path.join(REPO, 'Tools', 'claude', 'grace_house'))

import bpy  # noqa: E402  (first: with the bpy module, bmesh and mathutils come with it)
import bmesh  # noqa: E402
from mathutils import Matrix, Vector  # noqa: E402

import fixit_blender as fb  # noqa: E402
import grace_house as gh  # noqa: E402
import grace_house_v2  # noqa: E402,F401  (adds its GH_ materials to grace_house's table: GH_Mirror)
import house as H  # noqa: E402

# ============================================================================================ numbers not in house.py
# GraceHomePlan.cs's own (make_plan_cs.py writes them; export_grace_home_arch.py checks they still agree)
CUPBOARD_FROM, CUPBOARD_TO = 1.5, 2.3        # the kitchen's wall cupboards, from and to (m up)
SILL, HEAD = 0.9, 2.4                        # every window's sill and head (GraceHomePlan.Sill, WindowHead)

# ============================================================================================ materials
# name: (sRGB hex, Unity smoothness, note). Metallic is 0 for every one (the house style). The CAFE_ and GH_ names are
# grace_house.py's (reused with their colours); GHM_ ones are new. Those marked "Art B" get their textures from Art B
# (grace_home_furniture.json); the colours here are their stand-ins.
GHM_MATERIALS = {
    'GHM_Brass':         ('#C49A47', 0.55, "brass that stays brass at metallic 0 (stair rods, knobs, the bay pole, lamp fittings)"),
    'GHM_StairRunner':   ('#7B2F31', 0.05, "Art B's texture: a Victorian runner. UVs: u from the runner's west edge in metres (0..0.70), v along it in metres"),
    'GHM_Tile_Splash':   ('#E8E2D4', 0.65, "Art B's texture: the kitchen splashback. UVs in metres from the run's west end (u) and the worktop (v)"),
    'GHM_Glass_Etched':  ('#D9E1E0', 0.85, "Art B's texture (RGBA): her front door's glass. UVs in metres from each pane's bottom left corner"),
    'GHM_Net':           ('#F2EDE2', 0.10, "Art B's texture (RGBA, mostly clear): the net curtains. UVs in metres across (u) and up from the hem (v); render both faces"),
    'GHM_Glass':         ('#B7C7CC', 0.95, "clear window glass: transparent (alpha about 0.15), render both faces"),
    'GHM_Glass_Frosted': ('#DDE3E1', 0.70, "the bath window's frosted glass: translucent (alpha about 0.85)"),
    'GHM_Glow_Warm':     ('#F4EBDA', 0.40, "the lit part of every lamp (opal glass, a bulb, a shade's inside): the Unity step turns its emission on (2700 K, #FFB56B)"),
    'GHM_Paint_Sage':    ('#8FA28A', 0.35, "the kitchen's painted units: a muted sage that stands off the butter walls and the cream cooker"),
    'GHM_Enamel_Cream':  ('#EFE6CF', 0.60, "the cooker's vitreous enamel"),
    'GHM_Wood_Pale':     ('#C9A77C', 0.30, "the inside of the cups' cupboard: pale pine, so her cups read in the dark"),
    'GHM_Glass_Green':   ('#1F5B3D', 0.80, "her desk lamp's cased green glass shade"),
    'GHM_Iron':          ('#2A2826', 0.30, "painted cast iron: the WC's high cistern and its brackets, the bay pole's brackets"),
    'GHM_BayFloor_G':    ('#9C7048', 0.45, "the bay's floor: map to the front room's floor finish ('boards')"),
    'GHM_BayFloor_U':    ('#9A858A', 0.05, "the bay's floor: map to her bedroom's floor finish ('carpet')"),
    'GHM_Ceiling':       ('#EFEBE2', 0.10, "the bays' ceilings: map to the house's ceiling paint"),
}
FINISH_KEYS = {'GHM_BayFloor_G': 'boards', 'GHM_BayFloor_U': 'carpet', 'GHM_Ceiling': 'ceiling'}


def smoothness(name):
    for table in (GHM_MATERIALS, gh.GH_MATERIALS, gh.CAFE_MATERIALS):
        if name in table:
            return table[name][1]
    raise KeyError(name)


def hexof(name):
    for table in (GHM_MATERIALS, gh.GH_MATERIALS, gh.CAFE_MATERIALS):
        if name in table:
            return table[name][0]
    raise KeyError(name)


def M(name):
    """The Blender material for a name in any of the tables (made on first use). Metallic 0 always."""
    return fb.material(name, hexof(name), rough=max(0.05, 1.0 - smoothness(name)), metal=0.0)


# ============================================================================================ building blocks


def P(x, y, z):
    """A plan point (x east, y toward the street, z up) in Blender's plan frame."""
    return Vector((x, -y, z))


def pbox(x0, x1, y0, y1, z0, z1):
    """A box from plan boundaries."""
    return fb.zbox(x0, x1, -y1, -y0, z0, z1)


def prbox(x0, x1, y0, y1, z0, z1, bevel):
    """A bevelled box from plan boundaries."""
    return fb.rbox(x0, x1, -y1, -y0, z0, z1, bevel=bevel)


def _prism(a_pts, b_pts):
    """A closed prism between two matching outlines (Blender points), outward-facing."""
    bm = bmesh.new()
    a = [bm.verts.new(p) for p in a_pts]
    b = [bm.verts.new(p) for p in b_pts]
    bm.faces.new(a)
    bm.faces.new(list(reversed(b)))
    n = len(a)
    for i in range(n):
        j = (i + 1) % n
        bm.faces.new([a[i], a[j], b[j], b[i]])
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])
    return bm


def prism_x(x0, x1, poly_yz):
    """A slab across plan x (x0..x1) whose side is the convex polygon [(plan y, z)] (a string, a spandrel panel)."""
    return _prism([P(x0, y, z) for y, z in poly_yz], [P(x1, y, z) for y, z in poly_yz])


def prism_y(y0, y1, poly_xz):
    """A slab across plan y (y0..y1) whose face is the convex polygon [(x, z)]."""
    return _prism([P(x, y0, z) for x, z in poly_xz], [P(x, y1, z) for x, z in poly_xz])


def lprism_y(y0, y1, poly_xz):
    """As prism_y, in the local (free-piece) frame: y is Blender y."""
    return _prism([Vector((x, y0, z)) for x, z in poly_xz], [Vector((x, y1, z)) for x, z in poly_xz])


def lprism_x(x0, x1, poly_yz):
    """A slab across local x whose side is the convex polygon [(y, z)] (Blender y)."""
    return _prism([Vector((x0, y, z)) for y, z in poly_yz], [Vector((x1, y, z)) for y, z in poly_yz])


def sheet(points, facing):
    """
    One open face through Blender points, wound to face `facing` (a Blender vector): for surfaces seen from one side only
    (a tread's top, a riser's face). Open shells keep the winding they are built with (ArchProp.finish).
    """
    bm = bmesh.new()
    vs = [bm.verts.new(Vector(p)) for p in points]
    f = bm.faces.new(vs)
    f.normal_update()
    if f.normal.dot(Vector(facing)) < 0:
        f.normal_flip()
    return bm


def transform(bm, matrix):
    bmesh.ops.transform(bm, matrix=matrix, verts=bm.verts[:])
    return bm


def spin(profile, sides=8, phase=0.0, cap_bottom=True, cap_top=True):
    """A lathe about Z whose profile [(r, z)] may start or end on the axis (a cone's tip there)."""
    prof = list(profile)
    bottom_tip = top_tip = None
    if prof[0][0] <= 1e-6:
        bottom_tip = (0.0, 0.0, prof[0][1])
        prof = prof[1:]
    if prof[-1][0] <= 1e-6:
        top_tip = (0.0, 0.0, prof[-1][1])
        prof = prof[:-1]
    return fb.loft([(0.0, 0.0, z, r, r) for r, z in prof], sides=sides, cap_bottom=cap_bottom and bottom_tip is None,
                   cap_top=cap_top and top_tip is None, tip=top_tip, bottom_tip=bottom_tip, phase=phase)


def sweep(path, profile, closed_profile=True, caps=False):
    """
    A tube along a polyline `path` (Blender points) with a 2D `profile` [(u, v)]: u across (horizontal, to the right of
    the path), v up (perpendicular to the path in its vertical plane). Corners are mitred. Open ends unless caps.
    """
    bm = bmesh.new()
    pts = [Vector(p) for p in path]
    n = len(pts)
    up = Vector((0, 0, 1))
    rings = []
    tangents, sides = [], []
    for i in range(n):
        if i == 0:
            t = (pts[1] - pts[0]).normalized()
        elif i == n - 1:
            t = (pts[-1] - pts[-2]).normalized()
        else:
            t = ((pts[i] - pts[i - 1]).normalized() + (pts[i + 1] - pts[i]).normalized()).normalized()
        s = t.cross(up)
        tangents.append(t)
        sides.append(s.normalized() if s.length > 1e-6 else None)
    # A ring whose tangent is vertical (a tap's neck, a pipe's riser) has no "across": it takes its neighbour's, so the
    # tube doesn't twist between them (a fixed +X there gave the kitchen tap's neck a half turn, inside out).
    for i in range(n):
        if sides[i] is None:
            near = [sides[j] for j in sorted(range(n), key=lambda j: abs(j - i)) if sides[j] is not None]
            sides[i] = near[0].copy() if near else Vector((1, 0, 0))
    # The faces turn out from the profile's middle, not from the path: a handrail's path runs along its underside, and a
    # face lying on the path has no "away" (the rails' undersides came out inside out, seen from the hall below).
    cu = sum(u for u, v in profile) / len(profile)
    cv = sum(v for u, v in profile) / len(profile)
    core = []
    for i in range(n):
        t, side = tangents[i], sides[i]
        side = (side - t * side.dot(t)).normalized()             # square to this ring's tangent
        vv = side.cross(t).normalized()
        scale = 1.0
        if 0 < i < n - 1:
            a = (pts[i] - pts[i - 1]).normalized()
            scale = 1.0 / max(0.3, abs(a.dot(t)))       # the mitre: wider at a corner
        rings.append([bm.verts.new(pts[i] + side * (u * scale if 0 < i < n - 1 else u) + vv * v) for u, v in profile])
        core.append(pts[i] + side * (cu * scale if 0 < i < n - 1 else cu) + vv * cv)
    m = len(profile)
    for r0, r1 in zip(rings, rings[1:]):
        for k in range(m if closed_profile else m - 1):
            j = (k + 1) % m
            bm.faces.new([r0[k], r0[j], r1[j], r1[k]])
    _face_out_from_path(bm, core)
    if caps:
        for ring, out in ((rings[0], pts[0] - pts[1]), (rings[-1], pts[-1] - pts[-2])):
            f = bm.faces.new(ring)
            f.normal_update()
            if f.normal.dot(out) < 0:
                f.normal_flip()
    return bm


def _face_out_from_path(bm, pts):
    """Turn each face of a swept tube to face away from the path (its nearest segment)."""
    for f in bm.faces:
        c = f.calc_center_median()
        best, near = None, None
        for a, b in zip(pts, pts[1:]):
            ab = b - a
            t = max(0.0, min(1.0, (c - a).dot(ab) / max(1e-12, ab.dot(ab))))
            q = a + ab * t
            d = (c - q).length
            if best is None or d < best:
                best, near = d, q
        f.normal_update()
        if f.normal.dot(c - near) < 0:
            f.normal_flip()


# ============================================================================================ the prop


class ArchProp(fb.Prop):
    """
    fixit_blender's Prop with three changes for architecture:
      * a part may carry its own UVs (`uv`: a function of the vertex and the face normal) where the house's box UVs
        would not do (the stair runner, the splashback, glass, the nets);
      * closed shells are oriented outward by their volume (as Prop does); OPEN shells (a tread's top, a riser's face, a
        sheet of glass) keep the winding they were built with, so a one-sided surface faces where it was told to;
      * nothing else: one mesh, its materials in slot order, box UVs at 1 UV = 1 m.
    """

    def __init__(self, name, floor=True):
        super().__init__(name, floor)
        self.uv_parts = []

    def add(self, part_name, src_bm, mat, smooth=False, uv=None):
        faces = super().add(part_name, src_bm, mat, smooth)
        if uv is not None:
            self.uv_parts.append((faces, uv))
        return faces

    def finish(self, collection=None):
        bm = self.bm
        self.floored = 0
        if self.floor:
            for v in bm.verts:
                if -0.02 < v.co.z < 0.0:
                    v.co.z = 0.0
                    self.floored += 1
        self.turned = 0
        seen = set()
        for start in bm.faces:
            if start in seen:
                continue
            shell, stack = [], [start]
            seen.add(start)
            while stack:
                f = stack.pop()
                shell.append(f)
                for e in f.edges:
                    for g in e.link_faces:
                        if g not in seen:
                            seen.add(g)
                            stack.append(g)
            edges = {e for f in shell for e in f.edges}
            if any(len(e.link_faces) != 2 for e in edges):
                continue                                            # open: keep its winding
            bmesh.ops.recalc_face_normals(bm, faces=shell)
            vol = 0.0
            for f in shell:
                vs = [v.co for v in f.verts]
                for i in range(1, len(vs) - 1):
                    vol += vs[0].dot(vs[i].cross(vs[i + 1]))
            if vol < 0.0:
                bmesh.ops.reverse_faces(bm, faces=shell)
                self.turned += 1
        bm.normal_update()
        fb.box_uvs(bm)
        uvl = bm.loops.layers.uv.verify()
        for faces, fn in self.uv_parts:
            for f in faces:
                if not f.is_valid:
                    continue
                for loop in f.loops:
                    loop[uvl].uv = fn(loop.vert.co, f.normal)
        me = bpy.data.meshes.new(self.name)
        bm.to_mesh(me)
        for m in self.mats:
            me.materials.append(m)
        ob = bpy.data.objects.new(self.name, me)
        ob['fixit_shells_turned'] = self.turned
        ob['stands_on_floor'] = bool(self.floor)
        (collection or bpy.context.scene.collection).objects.link(ob)
        return ob


def audit_connected(ob, tolerance=0.002):
    """
    fixit_blender.audit asks that each island touch another; a cluster of parts touching only each other passes it while
    floating as a group (a door, its field and its knob, a carcass away). Here the islands must form ONE group: touching
    is bounds within `tolerance`; returns (islands, [(materials, island count) of every group but the largest]).
    """
    isl = fb.islands(ob)
    n = len(isl)
    parent = list(range(n))

    def find(i):
        while parent[i] != i:
            parent[i] = parent[parent[i]]
            i = parent[i]
        return i
    for i in range(n):
        for j in range(i + 1, n):
            if fb.gap((isl[i][0], isl[i][1]), (isl[j][0], isl[j][1])) <= tolerance:
                parent[find(i)] = find(j)
    groups = {}
    for i in range(n):
        groups.setdefault(find(i), []).append(i)
    ordered = sorted(groups.values(), key=len, reverse=True)
    stray = [(sorted({m for i in g for m in isl[i][2]}), len(g), tuple(round(c, 3) for c in isl[g[0]][0])) for g in ordered[1:]]
    return n, stray


def attach(prop, parent, loc, collection=None):
    """Finish a child prop (built about its own origin: a hinge, a lamp's glow) and hang it under parent at loc."""
    ob = prop.finish(collection)
    ob.parent = parent
    ob.location = Vector(loc)
    return ob


# ============================================================================================ 1. the stairs (plan frame)
# The plan's flights, read once: each step's front (its riser's face), back, top and the top of the step below.
NOSE, TREAD_T = 0.025, 0.035          # the treads' nosing (toward the foot, +y) and thickness
STRINGS = (0.0, 0.03, 1.00, 1.085)    # the wall string (x 0..0.03) and the outer string (x 1.00..1.085, its hall face at 1.085)
XB = 1.04                             # the stair's balustrade line: balusters, handrail, newels
RUN = (0.17, 0.87)                    # the runner, 0.70 m, centred between the strings
RAIL_H, RAIL_W, RAIL_T = 0.90, 0.065, 0.055   # handrail: its top 0.9 above the nosings (the brief), its section
STRING_ABOVE, STRING_DEPTH = 0.06, 0.30       # the outer string: its top above the nosing line, its depth
SKIRT = 0.13                          # where the wall string meets the hall's and landing's skirtings (1 cm over HK_Skirting's 0.12)
SPACING = 0.125                       # two balusters a tread (the brief: three is too many)
RUNNER_T, ROD_R = 0.008, 0.008


def steps():
    """[(front, back, top, below, flight)] bottom to top; the first flight's last step and the half landing are one."""
    out = []
    f1 = H.stairs_first
    for i, (y0, y1, top) in enumerate(f1):
        below = 0.0 if i == 0 else f1[i - 1][2]
        back = y0
        if i == len(f1) - 1 and abs(y0 - H.half_landing[1]) < 1e-6 and abs(top - H.half_landing[2]) < 1e-6:
            back = H.half_landing[0]                 # the last tread runs on as the half landing
        out.append((y1, back, top, below, 1))
    for j, (y0, y1, top) in enumerate(H.stairs_second):
        below = H.half_landing[2] if j == 0 else H.stairs_second[j - 1][2]
        out.append((y1, y0, top, below, 2))
    return out


def flight_line(flight):
    """The line of the nosings of a flight: (height at y, slope per metre toward -y, cos of the pitch)."""
    st = [s for s in steps() if s[4] == flight and s[2] - s[3] > 1e-6]
    a, b = st[0], st[1]
    slope = (b[2] - a[2]) / (a[0] - b[0])
    y0, z0 = a[0] + NOSE, a[2]

    def z(y):
        return z0 + (y0 - y) * slope
    return z, slope, math.cos(math.atan(slope))


NOSING1, SLOPE1, COS1 = flight_line(1)
NOSING2, SLOPE2, COS2 = flight_line(2)
LAND_H = H.half_landing[2]


def newel_places():
    """The stair's newels: (name, x, y, half size). The foot newel stands on the hall floor in front of the first riser."""
    st = steps()
    foot_front = st[0][0]
    land_front = [s for s in st if s[4] == 1][-1][0]       # the half landing's front edge (its riser)
    land_back = [s for s in st if s[4] == 2][0][0]         # the second flight's first riser
    return {'foot': (XB, foot_front + 0.07, 0.10), 'A': (XB, land_front, 0.06), 'B': (XB, land_back, 0.06)}


TOP_NEWEL = (1.086, H.stairs_second[-1][1], 0.08)    # the rail's newel at the stair top (x between both lines, y at the top riser)


def tube(profile, sides=6, phase=0.0):
    """An open lathe about Z through [(r, z)] (its ends hidden in what it meets), every face turned away from the axis."""
    bm = bmesh.new()
    rings = []
    for r, z in profile:
        rings.append([bm.verts.new((r * math.cos(2 * math.pi * k / sides + math.radians(phase)),
                                    r * math.sin(2 * math.pi * k / sides + math.radians(phase)), z)) for k in range(sides)])
    for lo, hi in zip(rings, rings[1:]):
        for k in range(sides):
            j = (k + 1) % sides
            f = bm.faces.new([lo[k], lo[j], hi[j], hi[k]])
            f.normal_update()
            c = f.calc_center_median()
            if f.normal.dot(Vector((c.x, c.y, 0.0))) < 0:
                f.normal_flip()
    return bm


def turned_baluster(x, y, z0, z1, sides=6):
    """A turned baluster, six-sided (the brief), from z0 to z1 at (x, y): a long base taper, a neck, the vase, a neck, a flare."""
    L = z1 - z0
    prof = [(0.020, 0.0), (0.0115, 0.27 * L), (0.0185, 0.50 * L), (0.0105, 0.80 * L), (0.0165, L)]
    return fb.move(tube(prof, sides=sides, phase=30), P(x, y, z0))


RAIL_PROFILE = [(-0.026, 0.0), (0.026, 0.0), (0.0325, 0.012), (0.0325, 0.024), (0.022, 0.045), (0.0, 0.055),
                (-0.022, 0.045), (-0.0325, 0.024), (-0.0325, 0.012)]


def handrail(a, b):
    """A moulded handrail from plan point a to b (each the middle of the rail's underside)."""
    return sweep([P(*a), P(*b)], RAIL_PROFILE)


def newel(p, x, y, half, z0, z_cap, finial='ball', panels=False, plinth=0.22, plinth_bevel=0.008, name='newel', cap_h=0.06, finial_scale=1.0, finial_sides=6):
    """
    A square newel post at plan (x, y): a plinth block, a chamfered shaft (raised fields on its faces if `panels`), a
    collar, a moulded cap at z_cap, and a turned finial. `half` is the shaft's half width.
    """
    dark = M('CC_Wood_Espresso')
    pw = half + 0.015
    if plinth:
        p.add(name + ' plinth', prbox(x - pw, x + pw, y - pw, y + pw, z0, z0 + plinth, bevel=plinth_bevel) if plinth_bevel
              else pbox(x - pw, x + pw, y - pw, y + pw, z0, z0 + plinth), dark)
    c = 0.018
    zs0 = z0 + (plinth or 0.0) - 0.004
    zs1 = z_cap - 0.05
    ring = [(half - c, half), (half, half - c), (half, -half + c), (half - c, -half), (-half + c, -half), (-half, -half + c),
            (-half, half - c), (-half + c, half)]
    sb = bmesh.new()                                 # the chamfered shaft, open (its ends are in the plinth and the collar)
    lo = [sb.verts.new(P(x + u, y + v, zs0)) for u, v in ring]
    hi = [sb.verts.new(P(x + u, y + v, zs1)) for u, v in ring]
    for i in range(8):
        j = (i + 1) % 8
        f = sb.faces.new([lo[i], lo[j], hi[j], hi[i]])
        f.normal_update()
        mid = (lo[i].co + lo[j].co) / 2 - P(x, y, zs0)
        if f.normal.dot(mid) < 0:
            f.normal_flip()
    p.add(name + ' shaft', sb, dark)
    if panels:
        f0, f1 = zs0 + 0.10, zs1 - 0.10
        w = half - 0.035
        for bm in (pbox(x - w, x + w, y - half - 0.006, y - half + 0.002, f0, f1), pbox(x - w, x + w, y + half - 0.002, y + half + 0.006, f0, f1),
                   pbox(x - half - 0.006, x - half + 0.002, y - w, y + w, f0, f1), pbox(x + half - 0.002, x + half + 0.006, y - w, y + w, f0, f1)):
            p.add(name + ' field', bm, dark)
    p.add(name + ' collar', pbox(x - half - 0.008, x + half + 0.008, y - half - 0.008, y + half + 0.008, z_cap - 0.055, z_cap + 0.002), dark)
    cw = half + 0.03
    p.add(name + ' cap', prbox(x - cw, x + cw, y - cw, y + cw, z_cap, z_cap + cap_h, bevel=0.012), dark)
    top = z_cap + cap_h
    if finial == 'ball':
        r = half * 0.62 * finial_scale
        p.add(name + ' finial', fb.move(spin([(0.0, -0.002), (r * 0.55, 0.0), (r * 0.42, r * 0.5), (r, r * 1.35), (r * 0.8, r * 2.1), (0.0, r * 2.5)], sides=finial_sides, phase=30), P(x, y, top)), dark)
    elif finial == 'button':
        p.add(name + ' finial', fb.move(spin([(0.0, -0.002), (half * 0.7, 0.0), (half * 0.6, 0.025), (0.0, 0.04)], sides=6, phase=30), P(x, y, top)), dark)


def stairs():
    """
    GHM_Stairs (plan frame): the straight run against the west wall, her front door's first sight (16 Nov 2026 brief).
      * 8 risers of 0.20 from the hall floor at y 10.5 up to the half landing at 1.6 (the first flight's last step runs on
        as the landing to y 7.5), then 9 risers of 0.178 up to storey 1's floor at y 5.25 (H.stairs_first, H.half_landing,
        H.stairs_second); x 0 to H.STAIR;
      * oak treads with a rounded nosing, cream-painted risers, a wall string against the wall (it meets the skirtings at
        the foot and the top), a closed outer string on the hall side;
      * a runner down the middle (0.70, GHM_StairRunner) falling from each nosing to the brass rod in the crease below;
      * the balustrade on the outer string: turned balusters two a tread, a moulded handrail 0.9 m over the nosings, the big
        panelled newel at the foot (the first thing seen from her front door), posts at both ends of the half landing;
      * the hall side closed down to the floor under both flights and the landing (panelled spandrels, a skirting, a small
        cupboard door under the upper flight), and the cupboard's end under the stair top, panelled.
    The rail round the stairwell upstairs, and its newel at the stair top, is GHM_StairRail.
    """
    p = ArchProp('GHM_Stairs')
    oak, paint, dark, brass = M('CC_Wood_Counter'), M('GH_Paint_White'), M('CC_Wood_Espresso'), M('GHM_Brass')
    st = steps()
    wx0, wx1, ox0, ox1 = STRINGS
    tx0, tx1 = wx1 - 0.01, ox0 + 0.04          # treads and risers run into both strings (hidden ends)

    # ---- treads and risers (one-sided: seen from above and from the foot; the space under is a closed cupboard)
    for k, (front, back, top, below, fl) in enumerate(st):
        n = front + NOSE
        p.add('riser', sheet([P(tx0, front, below), P(tx1, front, below), P(tx1, front, top - TREAD_T), P(tx0, front, top - TREAD_T)], P(0, 1, 0)), paint)
        p.add('tread', sheet([P(tx0, back, top), P(tx1, back, top), P(tx1, n - 0.007, top), P(tx0, n - 0.007, top)], (0, 0, 1)), oak)
        p.add('tread nose', sheet([P(tx0, n - 0.007, top), P(tx1, n - 0.007, top), P(tx1, n, top - 0.007), P(tx0, n, top - 0.007)], P(0, 1, 1)), oak)
        p.add('tread nose', sheet([P(tx0, n, top - 0.007), P(tx1, n, top - 0.007), P(tx1, n, top - TREAD_T), P(tx0, n, top - TREAD_T)], P(0, 1, 0)), oak)
        p.add('tread nose', sheet([P(tx0, n, top - TREAD_T), P(tx1, n, top - TREAD_T), P(tx1, front - 0.002, top - TREAD_T), P(tx0, front - 0.002, top - TREAD_T)], (0, 0, -1)), oak)

    # ---- the runner: one strip from the hall floor to the top tread, over each nose and down to the crease below
    t = RUNNER_T
    path = [(st[0][0] + t, 0.0)]          # (plan y, z) of its top surface, bottom to top
    base = [(st[0][0], 0.0)]
    for k, (front, back, top, below, fl) in enumerate(st):
        path.append((front + NOSE + t, top + t))
        base.append((front + NOSE, top))
        if k + 1 < len(st):
            nxt = st[k + 1][0]
            path.append((nxt + t, top + t))      # into the crease at the next riser's foot
            base.append((nxt, top))
        else:
            path.append((back + 0.03, top + t))  # it ends on the top tread, square
            base.append((back + 0.03, top))
    lengths = [0.0]
    for (ya, za), (yb, zb) in zip(path, path[1:]):
        lengths.append(lengths[-1] + math.hypot(yb - ya, zb - za))
    rx0, rx1 = RUN
    uvmap = {}
    rb = bmesh.new()
    top_l = [rb.verts.new(P(rx0, y, z)) for y, z in path]
    top_r = [rb.verts.new(P(rx1, y, z)) for y, z in path]
    bot_l = [rb.verts.new(P(rx0, y, z)) for y, z in base]
    bot_r = [rb.verts.new(P(rx1, y, z)) for y, z in base]
    for i in range(len(path)):
        for v, u in ((top_l[i], 0.0), (top_r[i], rx1 - rx0), (bot_l[i], 0.0), (bot_r[i], rx1 - rx0)):
            uvmap[tuple(round(c, 5) for c in v.co)] = (u, lengths[i])
    for i in range(len(path) - 1):
        f = rb.faces.new([top_l[i], top_r[i], top_r[i + 1], top_l[i + 1]])
        f.normal_update()
        mid = (Vector(top_l[i].co) + Vector(top_r[i + 1].co)) / 2
        outward = mid - (Vector(bot_l[i].co) + Vector(bot_r[i + 1].co)) / 2
        if f.normal.dot(outward) < 0:
            f.normal_flip()
        for a, b, c, d, side in ((bot_l[i], bot_l[i + 1], top_l[i + 1], top_l[i], -1), (bot_r[i], bot_r[i + 1], top_r[i + 1], top_r[i], 1)):
            g = rb.faces.new([a, b, c, d])
            g.normal_update()
            if g.normal.x * side < 0:
                g.normal_flip()
    g = rb.faces.new([bot_l[-1], bot_r[-1], top_r[-1], top_l[-1]])      # the top end (the bottom end lies on the floor)
    g.normal_update()
    if g.normal.dot(P(0, -1, 0)) < 0:
        g.normal_flip()

    def runner_uv(co, n):
        return uvmap.get(tuple(round(c, 5) for c in co), (co.x - rx0, 0.0))
    p.add('runner', rb, M('GHM_StairRunner'), uv=runner_uv)

    # ---- brass stair rods: one in the crease at the foot of every riser, on the runner
    for k, (front, back, top, below, fl) in enumerate(st):
        c = P(0, front + t + ROD_R, below + t + ROD_R)
        p.add('stair rod', fb.cylinder((0.5 * (rx0 + rx1), c.y, c.z), ROD_R, (rx1 - rx0) + 0.07, sides=6, rot=(0, 90, 0)), brass)

    # ---- the wall string: a painted board up the wall, meeting the skirting at the foot and at the top
    yl1 = [s for s in st if s[4] == 1]
    yl2 = [s for s in st if s[4] == 2]
    land_y0, land_y1 = yl2[0][0], yl1[-1][0]                 # the half landing: from the second flight's first riser to its own front
    above = 0.07
    k1 = H.stairs_first[0][1] + NOSE + (above + st[0][2] - SKIRT) / SLOPE1           # where the first flight's line meets the skirting
    ka = land_y1 + NOSE - ((LAND_H + above) - (NOSING1(land_y1 + NOSE) + above)) / SLOPE1
    kb = land_y0 + NOSE + ((NOSING2(land_y0 + NOSE) + above) - (LAND_H + above)) / SLOPE2
    kt = land_y0 + NOSE - ((H.UP + SKIRT) - (NOSING2(land_y0 + NOSE) + above)) / SLOPE2
    knots = [(k1 + 0.08, SKIRT), (k1, SKIRT), (ka, LAND_H + above), (kb, LAND_H + above), (kt, H.UP + SKIRT), (H.void[1], H.UP + SKIRT)]
    for (ya, za), (yb, zb) in zip(knots, knots[1:]):
        poly = [(ya, za), (yb, zb), (yb, max(0.0, zb - 0.34)), (ya, max(0.0, za - 0.34))]
        if za - 0.34 < 0 < za:
            poly = [(ya, za), (yb, zb), (yb, max(0.0, zb - 0.34)), (ya, 0.0)]
        p.add('wall string', prism_x(wx0, wx1, poly), paint)

    # ---- the newels: the big one at the foot, posts at both ends of the half landing (down to the floor)
    nw = newel_places()
    fx, fy, fh = nw['foot']
    ax, ay, ah = nw['A']
    bx, by, bh = nw['B']

    def rail_bottom(y, flight):
        if flight == 1:
            return NOSING1(y) + RAIL_H - RAIL_T / COS1
        return NOSING2(y) + RAIL_H - RAIL_T / COS2
    y_foot_face = fy - fh
    foot_cap = NOSING1(y_foot_face) + RAIL_H + 0.06
    newel(p, fx, fy, fh - 0.015, 0.0, foot_cap, finial='ball', panels=True, plinth=0.26, name='foot newel', cap_h=0.085, finial_scale=1.25, finial_sides=8)
    a_cap = max(NOSING1(ay + ah) + RAIL_H, LAND_H + RAIL_H) + 0.06
    newel(p, ax, ay, ah, 0.0, a_cap, finial='button', panels=False, plinth=0.16, plinth_bevel=0, name='landing newel')
    b_cap = NOSING2(by - bh) + RAIL_H + 0.06
    newel(p, bx, by, bh, 0.0, b_cap, finial='button', panels=False, plinth=0.16, plinth_bevel=0, name='landing newel')

    # ---- the outer string: up the first flight, along the half landing, up the second flight to the top newel
    ty0 = TOP_NEWEL[1] + TOP_NEWEL[2]
    segs = [(fy - fh + 0.02, ay + ah - 0.02, lambda y: NOSING1(y) + STRING_ABOVE),
            (ay - ah + 0.02, by + bh - 0.02, lambda y: LAND_H + STRING_ABOVE),
            (by - bh + 0.02, ty0 - 0.02, lambda y: NOSING2(y) + STRING_ABOVE)]
    for ya, yb, top_at in segs:
        za, zb = top_at(ya), top_at(yb)
        poly = [(ya, za), (yb, zb), (yb, max(0.0, zb - STRING_DEPTH)), (ya, max(0.0, za - STRING_DEPTH))]
        p.add('outer string', prism_x(ox0, ox1, poly), dark)
        p.add('string capping', prism_x(ox0 - 0.006, ox1 + 0.008, [(ya, za + 0.012), (yb, zb + 0.012), (yb, zb - 0.014), (ya, za - 0.014)]), dark)

    # ---- the handrails, 0.9 m over the nosings
    p.add('handrail', handrail((XB, fy - fh + 0.02, rail_bottom(fy - fh + 0.02, 1)), (XB, ay + ah - 0.02, rail_bottom(ay + ah - 0.02, 1))), dark)
    p.add('handrail', handrail((XB, ay - ah + 0.02, LAND_H + RAIL_H - RAIL_T), (XB, by + bh - 0.02, LAND_H + RAIL_H - RAIL_T)), dark)
    p.add('handrail', handrail((XB, by - bh + 0.02, rail_bottom(by - bh + 0.02, 2)), (XB, ty0 - 0.02, rail_bottom(ty0 - 0.02, 2))), dark)

    # ---- the balusters: two a tread up both flights, the same spacing along the half landing
    keep_out = [(fy - fh, fy + fh), (ay - ah, ay + ah), (by - bh, by + bh), (TOP_NEWEL[1] - TOP_NEWEL[2], ty0)]

    def clear(y):
        return all(not (lo - 0.03 < y < hi + 0.03) for lo, hi in keep_out)
    for front, back, top, below, fl in st:
        if front <= TOP_NEWEL[1] + 1e-6:
            continue                                  # the top tread: the stair rail's newel stands there
        for d in (SPACING / 2, SPACING * 1.5):
            y = front - d
            if fl == 1 and y < land_y1 - 1e-6:
                continue                              # on the half landing: its own row below
            if not clear(y):
                continue
            if fl == 1:
                p.add('baluster', turned_baluster(XB, y, NOSING1(y) + STRING_ABOVE - 0.025, rail_bottom(y, 1) + 0.02), paint)
            else:
                p.add('baluster', turned_baluster(XB, y, NOSING2(y) + STRING_ABOVE - 0.025, rail_bottom(y, 2) + 0.02), paint)
    span0, span1 = by + bh, ay - ah
    nl = max(1, round((span1 - span0) / SPACING))
    for i in range(1, nl):
        y = span0 + (span1 - span0) * i / nl
        p.add('baluster', turned_baluster(XB, y, LAND_H + STRING_ABOVE - 0.01, LAND_H + RAIL_H - RAIL_T + 0.02), paint)

    # ---- the hall side closed to the floor: spandrel boards, raised fields, a skirting, the cupboard door
    sx0, sx1 = ox1 - 0.022, ox1 - 0.014           # the board (its face 14 mm behind the string's)
    fx1 = sx1 + 0.008                              # the fields and frames stand 8 mm proud of it
    under = lambda y, top_at: top_at(y) - STRING_DEPTH + 0.004
    s1 = segs[0][2]
    s2 = segs[2][2]
    ceiling = H.CEIL0
    door_y0, door_y1, door_h = 6.08, 6.70, 1.80    # the cupboard door under the upper flight (plan y, height)
    end_y = H.void[1]                              # the cupboard's end, under the stair top
    # the boards (convex pieces round the door)
    y_floor1 = fy - fh
    p.add('spandrel', prism_x(sx0, sx1, [(y_floor1, 0.0), (ay + ah, 0.0), (ay + ah, under(ay + ah, s1)), (y_floor1, max(0.0, under(y_floor1, s1)))]), paint)
    p.add('spandrel', prism_x(sx0, sx1, [(ay - ah, 0.0), (by + bh, 0.0), (by + bh, LAND_H + STRING_ABOVE - STRING_DEPTH + 0.004), (ay - ah, LAND_H + STRING_ABOVE - STRING_DEPTH + 0.004)]), paint)
    # where the second flight's spandrel reaches the hall ceiling
    y_meet = (H.stairs_second[0][1] + NOSE) - (ceiling - (NOSING2(H.stairs_second[0][1] + NOSE) + STRING_ABOVE - STRING_DEPTH)) / SLOPE2
    top2 = lambda y: min(ceiling, under(y, s2))
    dfr = 0.05                                     # the door's frame
    pieces2 = [(by - bh, door_y1 + dfr, 0.0), (door_y1 + dfr, door_y0 - dfr, door_h + dfr), (door_y0 - dfr, y_meet, 0.0)]
    for ya, yb, z0 in pieces2:
        p.add('spandrel', prism_x(sx0, sx1, [(ya, z0), (yb, z0), (yb, top2(yb)), (ya, top2(ya))]), paint)
    p.add('spandrel', prism_x(sx0, sx1, [(y_meet, 0.0), (end_y, 0.0), (end_y, ceiling), (y_meet, ceiling)]), paint)
    # the cupboard's end wall under the stair top (it faces the back hall), with its own corner post
    p.add('cupboard end', prism_y(end_y - 0.022, end_y, [(wx1 - 0.01, 0.0), (sx1, 0.0), (sx1, ceiling), (wx1 - 0.01, ceiling)]), paint)
    p.add('corner post', pbox(sx1 - 0.03, ox1 + 0.012, end_y - 0.04, end_y + 0.012, 0.0, ceiling), paint)
    # the skirting along the spandrels and across the end
    for ya, yb in ((y_floor1, ay + ah), (ay - ah, by + bh), (by - bh, door_y1 + dfr), (door_y0 - dfr, end_y)):
        p.add('skirting', pbox(sx1 - 0.002, sx1 + 0.016, yb, ya, 0.0, SKIRT), paint)
    p.add('skirting', pbox(wx1, sx1 - 0.002, end_y - 0.04, end_y - 0.022, 0.0, SKIRT), paint)

    # raised fields: the spandrels' panels, following the string's rake; a tall one is split by a rail at RAIL_Z
    RAIL_Z = 1.30

    def field(ya, yb, z0, top_at, inset=0.07):
        za, zb = top_at(ya) - inset, top_at(yb) - inset
        if min(za, zb) - z0 < 0.12:
            return
        if min(za, zb) - z0 > 1.7 and z0 < RAIL_Z - 0.3:
            p.add('spandrel field', prism_x(sx1 - 0.004, fx1, [(ya, z0), (yb, z0), (yb, RAIL_Z - 0.06), (ya, RAIL_Z - 0.06)]), paint)
            z0 = RAIL_Z + 0.06
        p.add('spandrel field', prism_x(sx1 - 0.004, fx1, [(ya, z0), (yb, z0), (yb, zb), (ya, za)]), paint)
    lo = SKIRT + 0.09
    under1 = lambda y: under(y, s1)
    f_a, f_b = y_floor1 - 0.57, ay + ah + 0.07                 # the first flight: two fields, from where one fits to the landing post
    f_m = 0.5 * (f_a + f_b)
    field(f_a, f_m + 0.04, lo, under1)
    field(f_m - 0.04, f_b, lo, under1)
    field(ay - ah - 0.07, by + bh + 0.07, lo, lambda y: LAND_H + STRING_ABOVE - STRING_DEPTH)
    field(by - bh - 0.07, door_y1 + dfr + 0.07, lo, top2)
    field(door_y0 - dfr - 0.07, end_y + 0.10, lo, top2)
    field(door_y1 + dfr - 0.01, door_y0 - dfr + 0.01, door_h + dfr + 0.08, top2, inset=0.08)
    # the cupboard's end: two tall fields
    for z0, z1 in ((lo, 1.45), (1.58, ceiling - 0.25)):
        p.add('end field', prism_y(end_y - 0.03, end_y - 0.02, [(wx1 + 0.08, z0), (sx1 - 0.10, z0), (sx1 - 0.10, z1), (wx1 + 0.08, z1)]), paint)

    # the cupboard door (fixed: the space under the stairs is a closed cupboard), its frame, a brass knob
    for ya, yb, z0, z1 in ((door_y1, door_y1 + dfr, 0.0, door_h + dfr), (door_y0 - dfr, door_y0, 0.0, door_h + dfr),
                           (door_y0 - dfr, door_y1 + dfr, door_h, door_h + dfr)):
        p.add('door frame', pbox(sx1 - 0.004, fx1 + 0.006, ya, yb, z0, z1), paint)
    p.add('cupboard door', pbox(sx1 - 0.012, sx1 + 0.010, door_y0 + 0.003, door_y1 - 0.003, 0.003, door_h - 0.003), paint)
    for z0, z1 in ((0.12, 0.80), (0.94, door_h - 0.12)):
        p.add('cupboard door field', pbox(sx1 + 0.009, sx1 + 0.016, door_y0 + 0.075, door_y1 - 0.075, z0, z1), paint)
    p.add('door knob', fb.ellipsoid(P(sx1 + 0.03, door_y0 + 0.07, 1.0), (0.014, 0.016, 0.016), u=6, v=4), brass)
    p.add('door knob neck', fb.cylinder(P(sx1 + 0.016, door_y0 + 0.07, 1.0), 0.006, 0.02, sides=6, rot=(0, 90, 0)), brass)
    return p


# ============================================================================================ 2. the rail round the stairwell (plan frame, storey 1)


def stair_rail():
    """
    GHM_StairRail (plan frame, storey 1): the balustrade round the stairwell upstairs (H.void, open over the flights).
      * along x = 1.1 + the handrail's half width from the stair top (y 5.5) to y 10.5, and across y = 10.5 from the corner
        to the west wall: the stairs' turned balusters two to the 0.25 m, the same moulded handrail, 0.9 m high;
      * the newel at the stair top (where she stops for the scare two treads down: the stairs' handrail dies into it),
        a newel at the corner, a half newel against the west wall;
      * an oak nosing along the floor's edge (the balusters stand on it) and a painted fascia over the slab's edge, so
        the stairwell's edge reads finished from the hall below.
    """
    p = ArchProp('GHM_StairRail')
    oak, paint, dark = M('CC_Wood_Counter'), M('GH_Paint_White'), M('CC_Wood_Espresso')
    vx0, vy0, vx1, vy1 = H.void
    up = H.UP
    xg = vx1 + RAIL_W / 2                          # the rail's line along the stairwell (the brief)
    yg = vy1 + RAIL_W / 2                          # across its end
    nose_top = up + 0.025
    rail_top = up + RAIL_H
    tx, ty, th = TOP_NEWEL
    cx, cy, ch = xg, yg, 0.065
    wx, wy, wh = 0.03, yg, 0.065                   # the half newel against the west wall
    # the fascia over the slab's edge (it faces into the stairwell), and the nosing the balusters stand on
    p.add('fascia', pbox(vx1 - 0.015, vx1, ty + th, vy1 + 0.0, up - H.SLAB - 0.08, up - 0.002), paint)
    p.add('fascia', pbox(vx0, vx1 - 0.015, vy1 - 0.015, vy1, up - H.SLAB - 0.08, up - 0.002), paint)   # 15 mm proud of the slab's edge
    p.add('nosing', pbox(vx1 - 0.025, xg + 0.032, ty + th - 0.005, vy1, up - 0.012, nose_top), oak)
    p.add('nosing', pbox(vx0, xg + 0.032, vy1 - 0.025, yg + 0.032, up - 0.012, nose_top), oak)
    # newels: at the stair top, the corner, the wall
    newel(p, tx, ty, th, up, rail_top + 0.05, finial='ball', panels=True, plinth=0.12, plinth_bevel=0, name='top newel')
    newel(p, cx, cy, ch, up, rail_top + 0.05, finial='ball', panels=False, plinth=0.12, plinth_bevel=0, name='corner newel')
    p.add('wall newel', pbox(0.0, wx + wh, wy - wh, wy + wh, up, rail_top + 0.02), dark)
    p.add('wall newel cap', pbox(0.0, wx + wh + 0.02, wy - wh - 0.02, wy + wh + 0.02, rail_top + 0.02, rail_top + 0.07), dark)
    # handrails
    rb = rail_top - RAIL_T
    p.add('handrail', handrail((xg, ty + th - 0.02, rb), (xg, cy - ch + 0.02, rb)), dark)
    p.add('handrail', sweep([P(cx - ch + 0.02, yg, rb), P(wx + wh - 0.02, yg, rb)], RAIL_PROFILE), dark)
    # balusters
    a, b = ty + th, cy - ch
    n = max(1, round((b - a) / SPACING))
    for i in range(1, n):
        y = a + (b - a) * i / n
        p.add('baluster', turned_baluster(xg, y, nose_top - 0.01, rb + 0.02), paint)
    a, b = wx + wh, cx - ch
    n = max(1, round((b - a) / SPACING))
    for i in range(1, n):
        x = a + (b - a) * i / n
        p.add('baluster', turned_baluster(x, yg, nose_top - 0.01, rb + 0.02), paint)
    return p


# ============================================================================================ shared fittings


def cab_door(p, x0, x1, z0, z1, y_face, mat, handle='knob', label='door', knob_x=None, handle_mat='GHM_Brass'):
    """
    A painted cupboard door or drawer front on a carcass face at Blender y = y_face (the front toward -Y): a slab, a raised
    field 7 mm proud of it, and a handle: 'knob' (a brass knob), 'bar' (a bar pull along the top of a drawer) or None.
    """
    p.add(label, fb.zbox(x0, x1, y_face - 0.02, y_face + 0.002, z0, z1), M(mat))
    fw = min(0.065, (x1 - x0) / 4.5, (z1 - z0) / 4.5)
    p.add(label + ' field', fb.zbox(x0 + fw, x1 - fw, y_face - 0.027, y_face - 0.018, z0 + fw, z1 - fw), M(mat))
    if handle == 'knob':
        kx = knob_x if knob_x is not None else (x1 - 0.055 if (x1 - x0) > 0.25 else 0.5 * (x0 + x1))
        kz = z1 - 0.07 if (z1 - z0) > 0.45 and z1 < 1.2 else (z0 + 0.07 if z0 > 1.2 else 0.5 * (z0 + z1))
        p.add('knob', fb.ellipsoid((kx, y_face - 0.04, kz), (0.017, 0.016, 0.017), u=6, v=3), M(handle_mat))
    elif handle == 'bar':
        cx, cz = 0.5 * (x0 + x1), 0.5 * (z0 + z1)
        p.add('pull', fb.zbox(cx - 0.05, cx + 0.05, y_face - 0.045, y_face - 0.019, cz - 0.008, cz + 0.008), M(handle_mat))


def field_x(p, x, y0, y1, z0, z1, mat, out, inset=0.06, label='end field'):
    """A raised field on a panel facing +X (out = 1) or -X (out = -1) at x (Blender frame: y0 < y1)."""
    xa, xb = sorted((x, x + out * 0.008))
    p.add(label, fb.zbox(xa, xb, y0 + inset, y1 - inset, z0 + inset, z1 - inset), M(mat))


# ============================================================================================ 3. the kitchen run (plan frame)
KITCHEN = {
    'worktop': 0.92, 'top_t': 0.045, 'front': 0.70, 'door_face': 0.685, 'carcass_front': 0.665, 'kick': 0.10, 'kick_back': 0.06,
    'sink': (0.60, 0.46, 0.25),          # a butler sink, W x D x H (595 x 455 x 250, the real thing)
    'cooker_w': 0.60,                    # the brief
    'splash_to': CUPBOARD_FROM,          # the tiles from the worktop to the cupboards' bottom (1.5)
}


def counter_spec():
    """The run's places, all from the plan: the counter's footprint, the window over the sink, the kettle's spot."""
    c = next(f for f in H.furniture if f[1] == 'counter')
    _, _, x0, y0, x1, y1, top, _ = c
    win = next(g for w in H.walls if w[0] == 0 and w[1] == 'y' and w[2] == 0.0 for g in w[5] if g[2] == 'window')
    sink_x = 0.5 * (win[0] + win[1])
    cook_x = H.stations['kettle'][1]
    return {'x0': x0, 'x1': x1, 'y0': y0, 'y1': y1, 'top': top, 'win': win, 'sink_x': sink_x, 'cook_x': cook_x}


def kitchen_run():
    """
    GHM_KitchenRun (plan frame, storey 0): her kitchen along the back wall, on 'counter' (x 2.55 to 7.3, front at y 0.7,
    worktop at 0.92). West to east: a cupboard under a drawer; the white butler sink under the window (x 3.1 to 4.3) with a
    bridge tap on the strip behind it, its doors under; a stack of three drawers; the free-standing cream enamel cooker,
    0.6 m, centred on her kettle's spot (x 4.7) with its hob, grates, oven door, knobs and a backguard clock; drawers, a
    cupboard and a cupboard under the wall cupboards. A chunky chestnut worktop that runs into the window's reveal as its
    sill; Delft tiles from the worktop to 1.5 m (GHM_Tile_Splash); the three wall cupboards (H.cupboards, 1.5 to 2.3 m),
    the middle one the cups' cupboard: its door is the child `Door` (hinged on its west edge, the room's left), a pale
    pine inside with a shelf at 1.885 for her two cup boxes (empties Cups_A and Cups_B on it).
    The counter and the wall cupboards run back to the wall (y 0), not to the footprint's 0.1: a gap behind would show.
    """
    s = counter_spec()
    K = KITCHEN
    p = ArchProp('GHM_KitchenRun')
    sage, top_m, kick_m = 'GHM_Paint_Sage', M('CC_Wood_Counter'), M('CC_Dark_Kick')
    wt, tt, fy = s['top'], K['top_t'], s['y1']
    cf, df = K['carcass_front'], K['door_face']
    sw, sd, sh = K['sink']
    sx0, sx1 = s['sink_x'] - sw / 2, s['sink_x'] + sw / 2
    cw = K['cooker_w']
    cx0, cx1 = s['cook_x'] - cw / 2, s['cook_x'] + cw / 2
    x0, x1 = s['x0'], s['x1']
    wx0, wx1 = s['win'][0], s['win'][1]
    gap = 0.004                                                    # beside the free-standing cooker

    # ---- carcasses (sage), the kick (dark, set back), the worktop (chestnut, chunky) round the sink and the cooker
    for a, b, z1 in ((x0, sx0, wt - tt), (sx0, sx1, wt - sh + 0.002), (sx1, cx0 - gap, wt - tt), (cx1 + gap, x1, wt - tt)):
        p.add('carcass', prbox(a, b, 0.02, cf, K['kick'] - 0.005, z1 + 0.002, bevel=0.005), M(sage))
    for a, b in ((x0 + 0.01, cx0 - gap - 0.01), (cx1 + gap + 0.01, x1 - 0.01)):
        p.add('kick', pbox(a, b, 0.05, cf - K['kick_back'], 0.0, K['kick']), kick_m)
    p.add('worktop', prbox(x0 - 0.005, sx0, 0.0, fy, wt - tt, wt, bevel=0.006), top_m)
    p.add('worktop', prbox(sx1, cx0 - gap, 0.0, fy, wt - tt, wt, bevel=0.006), top_m)
    p.add('worktop', prbox(cx1 + gap, x1 + 0.005, 0.0, fy, wt - tt, wt, bevel=0.006), top_m)
    sink_back = fy + 0.005 - sd
    p.add('worktop (behind the sink)', pbox(sx0 - 0.002, sx1 + 0.002, 0.0, sink_back + 0.004, wt - tt, wt - 0.0005), top_m)
    p.add('worktop (the window sill)', pbox(wx0 + 0.002, wx1 - 0.002, -0.085, 0.002, wt - tt, wt - 0.0005), top_m)
    # the west end, seen from the hall's kitchen doorway: a raised field
    field_x(p, x0 + 0.001, -cf, -0.02, K['kick'], wt - tt, sage, -1)

    # ---- doors and drawers (Blender y of their face = -carcass front)
    yf = -cf
    def unit(a, b, kind):
        a, b = a + 0.004, b - 0.004
        if kind == 'door+drawer':
            cab_door(p, a, b, wt - tt - 0.17, wt - tt - 0.02, yf, sage, 'bar', 'drawer')
            cab_door(p, a, b, K['kick'] + 0.02, wt - tt - 0.19, yf, sage, 'knob')
        elif kind == 'drawers':
            zs = [K['kick'] + 0.02, 0.38, 0.60, wt - tt - 0.02]
            for z0, z1 in zip(zs, zs[1:]):
                cab_door(p, a, b, z0 + 0.008, z1 - 0.008, yf, sage, 'bar', 'drawer')
        elif kind == 'doors':
            m = 0.5 * (a + b)
            cab_door(p, a, m - 0.003, K['kick'] + 0.02, wt - sh - 0.012, yf, sage, 'knob', knob_x=m - 0.06)
            cab_door(p, m + 0.003, b, K['kick'] + 0.02, wt - sh - 0.012, yf, sage, 'knob', knob_x=m + 0.06)
    cups = [c for c in H.cupboards]
    ux = [cx1 + gap, cups[1][0], cups[2][0], x1]                 # the units east of the cooker line up under the cupboards
    unit(x0, sx0, 'door+drawer')
    unit(sx0, sx1, 'doors')
    unit(sx1, cx0 - gap, 'drawers')
    unit(ux[0], ux[1], 'drawers')
    unit(ux[1], ux[2], 'door+drawer')
    unit(ux[2], ux[3], 'door+drawer')

    # ---- the butler sink: white fireclay, thick walls, its apron proud of the doors; a plug; the bridge tap behind
    cer = M('DC_Ceramic')
    z0s, wall = wt - sh, 0.035
    yb0, yb1 = sink_back, fy + 0.005
    p.add('sink', prbox(sx0, sx1, yb1 - wall, yb1, z0s, wt, bevel=0.012), cer)                # the apron
    p.add('sink', prbox(sx0, sx1, yb0, yb0 + wall, z0s, wt, bevel=0.008), cer)
    p.add('sink', prbox(sx0, sx0 + wall, yb0 + wall - 0.004, yb1 - wall + 0.004, z0s, wt, bevel=0.008), cer)
    p.add('sink', prbox(sx1 - wall, sx1, yb0 + wall - 0.004, yb1 - wall + 0.004, z0s, wt, bevel=0.008), cer)
    p.add('sink', prbox(sx0 + 0.004, sx1 - 0.004, yb0 + 0.004, yb1 - 0.004, z0s, z0s + 0.04, bevel=0.008), cer)
    scx, scy = 0.5 * (sx0 + sx1), 0.5 * (yb0 + yb1)
    p.add('plug', fb.cylinder(P(scx, scy, z0s + 0.0405), 0.03, 0.002, sides=8), M('DC_SteelDark'))
    steel = M('DC_Steel')
    ty = 0.5 * (0.0 + yb0)                                          # the tap's line, on the strip behind the sink
    for sgn in (-1, 1):
        tx = scx + sgn * 0.09
        p.add('tap pillar', fb.cylinder(P(tx, ty, wt + 0.045), 0.016, 0.09, sides=8), steel)
        for rot in (0, 90):
            p.add('tap cross', fb.move(fb.turn(fb.rbox(-0.032, 0.032, -0.006, 0.006, -0.006, 0.006, bevel=0.002), rot, 'Z'), P(tx, ty, wt + 0.094)), steel)
        p.add('tap cap', fb.cylinder(P(tx, ty, wt + 0.104), 0.009, 0.016, sides=6), M('DC_Ceramic'))
    p.add('tap bridge', fb.cylinder(P(scx, ty, wt + 0.07), 0.011, 0.18, sides=6, rot=(0, 90, 0)), steel)
    neck = [P(scx, ty, wt + 0.07), P(scx, ty, wt + 0.20), P(scx, ty + 0.03, wt + 0.25), P(scx, ty + 0.09, wt + 0.265),
            P(scx, ty + 0.16, wt + 0.245), P(scx, ty + 0.21, wt + 0.20)]
    p.add('tap spout', sweep(neck, [(0.011 * math.cos(a), 0.011 * math.sin(a)) for a in [k * math.pi / 3 for k in range(6)]], caps=True), steel)

    # ---- the cooker: a 0.6 m cream enamel range, free-standing between the units (a "Paragon", no words drawn)
    en, dark = M('GHM_Enamel_Cream'), M('GH_Plastic_Dark')
    cfront = df
    p.add('cooker body', prbox(cx0, cx1, 0.04, cfront, 0.09, wt - 0.015, bevel=0.012), en)
    p.add('cooker plinth', pbox(cx0 + 0.03, cx1 - 0.03, 0.08, cfront - 0.06, 0.0, 0.095), kick_m)
    p.add('cooker top', prbox(cx0 - 0.002, cx1 + 0.002, 0.03, fy, wt - 0.02, wt + 0.006, bevel=0.008), en)
    p.add('cooker backguard', prbox(cx0 - 0.002, cx1 + 0.002, 0.015, 0.075, wt, wt + 0.26, bevel=0.01), en)
    p.add('backguard trim', pbox(cx0 + 0.01, cx1 - 0.01, 0.012, 0.08, wt + 0.255, wt + 0.272), steel)
    p.add('clock bezel', fb.cylinder(P(s['cook_x'], 0.0775, wt + 0.15), 0.045, 0.012, sides=12, rot=(90, 0, 0)), steel)
    p.add('clock face', fb.cylinder(P(s['cook_x'], 0.083, wt + 0.15), 0.036, 0.004, sides=12, rot=(90, 0, 0)), M('DC_Ceramic'))
    for a in (60.0, -30.0):
        hand = fb.zbox(-0.002, 0.002, -0.0865, -0.0855, 0.0, 0.028)
        p.add('clock hand', fb.move(fb.turn(hand, a, 'Y'), P(s['cook_x'], 0.0, wt + 0.15)), dark)
    for bx in (s['cook_x'] - 0.15, s['cook_x'] + 0.15):
        for by in (0.24, 0.47):
            p.add('burner', fb.cylinder(P(bx, by, wt + 0.012), 0.045, 0.012, sides=8), dark)
            for rot in (45, -45):
                bar = fb.zbox(-0.105, 0.105, -0.007, 0.007, 0.0, 0.016)
                p.add('pan support', fb.move(fb.turn(bar, rot, 'Z'), P(bx, by, wt + 0.012)), dark)
    yfc = -cfront
    p.add('control rail', pbox(cx0 + 0.02, cx1 - 0.02, cfront - 0.004, cfront + 0.006, 0.785, 0.865), steel)
    for i in range(4):
        kx = cx0 + 0.09 + i * (cw - 0.18) / 3
        p.add('cooker knob', fb.cylinder(P(kx, cfront + 0.02, 0.825), 0.021, 0.03, sides=8, rot=(90, 0, 0)), dark)
        p.add('knob cap', fb.cylinder(P(kx, cfront + 0.036, 0.825), 0.012, 0.004, sides=8, rot=(90, 0, 0)), steel)
    p.add('oven door', prbox(cx0 + 0.025, cx1 - 0.025, cfront - 0.004, cfront + 0.022, 0.18, 0.765, bevel=0.01), en)
    p.add('oven window', pbox(cx0 + 0.12, cx1 - 0.12, cfront + 0.02, cfront + 0.0235, 0.36, 0.58), M('GH_Glass_Dark'))
    p.add('oven handle', fb.cylinder(P(s['cook_x'], cfront + 0.062, 0.725), 0.011, cw - 0.13, sides=6, rot=(0, 90, 0)), steel)
    for hx in (cx0 + 0.07, cx1 - 0.07):
        p.add('oven handle post', pbox(hx - 0.009, hx + 0.009, cfront + 0.018, cfront + 0.062, 0.715, 0.735), steel)
    p.add('broiler drawer', prbox(cx0 + 0.025, cx1 - 0.025, cfront - 0.004, cfront + 0.018, 0.10, 0.165, bevel=0.006), en)
    p.add('broiler pull', pbox(s['cook_x'] - 0.06, s['cook_x'] + 0.06, cfront + 0.016, cfront + 0.034, 0.124, 0.142), steel)

    # ---- the splashback (Delft tiles, Art B's texture: UVs in metres from the run's west end and the worktop), a wood capping
    # The tiles and their capping stop at the sash's casing (GHM_Sash_1.2_Kitchen, its sides down to the worktop): tiled up
    # to its edge, never under it (the two faces would share a plane and flicker).
    splash_uv = lambda co, n: (co.x - x0, co.z - wt)
    reach = casing_outer(wx1 - wx0)
    wc0, wc1 = s['sink_x'] - reach - 0.0005, s['sink_x'] + reach + 0.0005
    for a, b in ((x0, wc0), (wc1, x1)):
        p.add('splashback', fb.zbox(a, b, -0.012, 0.0, wt - 0.002, K['splash_to']), M('GHM_Tile_Splash'), uv=splash_uv)
    cap_runs = [(x0 - 0.003, wc0), (wc1, H.cupboards[0][0]), (H.cupboards[-1][2], x1 + 0.003)]     # past the tiles' cut ends
    for a, b in cap_runs:
        if b - a > 0.02:
            p.add('splash capping', prbox(a, b, 0.0, 0.022, K['splash_to'] - 0.012, K['splash_to'] + 0.014, bevel=0.005), top_m)

    # ---- the wall cupboards: three 0.7 m units, 1.5 to 2.3 m, the middle one open inside (the cups' cupboard)
    cf_y = H.cupboards[0][3]                                       # their fronts (0.45)
    door_t = 0.02
    zc0, zc1 = CUPBOARD_FROM, CUPBOARD_TO
    (ax0, _, ax1, _), (mx0, _, mx1, _, _), (bx0, _, bx1, _) = H.cupboards
    for a, b in ((ax0, ax1), (bx0, bx1)):
        p.add('wall cupboard', prbox(a, b, 0.0, cf_y - door_t, zc0, zc1, bevel=0.005), M(sage))
    pale = M('GHM_Wood_Pale')
    ix0, ix1, iy0, iy1, iz0, iz1 = mx0 + 0.001, mx1 - 0.001, 0.021, cf_y - door_t, zc0 + 0.022, zc1 - 0.02   # 2-3 mm off the carcass
    for pts, facing in (([P(ix0, iy0, iz0), P(ix1, iy0, iz0), P(ix1, iy0, iz1), P(ix0, iy0, iz1)], P(0, 1, 0)),     # the back
                        ([P(ix0, iy0, iz0), P(ix0, iy1, iz0), P(ix0, iy1, iz1), P(ix0, iy0, iz1)], (1, 0, 0)),     # the sides
                        ([P(ix1, iy0, iz0), P(ix1, iy1, iz0), P(ix1, iy1, iz1), P(ix1, iy0, iz1)], (-1, 0, 0)),
                        ([P(ix0, iy0, iz0), P(ix1, iy0, iz0), P(ix1, iy1, iz0), P(ix0, iy1, iz0)], (0, 0, 1))):    # the floor
        p.add('cups cupboard inside', sheet(pts, facing), pale)
    shelf_z = 1.885
    p.add('cups shelf', pbox(mx0 + 0.002, mx1 - 0.002, 0.02, cf_y - door_t - 0.015, shelf_z - 0.02, shelf_z), pale)
    p.add('cups cupboard back', pbox(mx0, mx1, 0.0, 0.018, zc0, zc1), M(sage))
    p.add('cups cupboard bottom', prbox(mx0, mx1, 0.0, cf_y - door_t, zc0, zc0 + 0.02, bevel=0.004), M(sage))
    p.add('cups cupboard top', prbox(mx0, mx1, 0.0, cf_y - door_t, zc1 - 0.02, zc1, bevel=0.004), M(sage))
    p.add('cornice', prbox(ax0 - 0.02, bx1 + 0.02, 0.0, cf_y + 0.03, zc1, zc1 + 0.05, bevel=0.01), M(sage))
    p.add('pelmet', pbox(ax0, bx1, cf_y - 0.02, cf_y + 0.004, zc0 - 0.035, zc0 + 0.004), M(sage))
    for a, b, knob_side in ((ax0, ax1, 1), (bx0, bx1, -1)):
        kx = b - 0.06 if knob_side > 0 else a + 0.06
        cab_door(p, a + 0.004, b - 0.004, zc0 + 0.006, zc1 - 0.006, -(cf_y - door_t), sage, 'knob', knob_x=kx)
    return p


def cups_door():
    """The cups' cupboard's door (child `Door` of GHM_KitchenRun): built about its hinge, its west edge at its front face;
    the leaf runs +X from the hinge, its front toward -Y (the room). Unity: it opens toward the room by turning about its
    local up axis, +90 to +110 degrees."""
    (mx0, _, mx1, cf_y, _) = H.cupboards[1]
    w = mx1 - mx0 - 0.008
    h = CUPBOARD_TO - CUPBOARD_FROM - 0.012
    p = ArchProp('Door', floor=False)
    cab_door(p, 0.0, w, 0.0, h, 0.02, 'GHM_Paint_Sage', 'knob', knob_x=w - 0.06)   # its front face on the hinge line (y 0)
    return p


# ============================================================================================ 4. the kettle, the island, the stool (free)


def kettle():
    """
    GHM_Kettle (free): her whistling kettle for the hob, red enamel (GH_Enamel_Red, the old GH_Kettle's), 0.2 m across the
    body: a wide flat base, a domed shoulder, a lid with a black knob, a fixed black handle arching over it from the spout
    side to the back, the spout to +X with a steel whistle cap and its flip lever. Origin: the bottom centre (it stands on a
    burner's pan supports).
    """
    p = ArchProp('GHM_Kettle')
    red, dark, steel = M('GH_Enamel_Red'), M('GH_Plastic_Dark'), M('DC_Steel')
    p.add('body', spin([(0.0, 0.0), (0.088, 0.0), (0.098, 0.008), (0.103, 0.035), (0.100, 0.075), (0.088, 0.112), (0.066, 0.138),
                        (0.050, 0.150), (0.0, 0.150)], sides=14), red)
    p.add('lid', spin([(0.0, 0.147), (0.052, 0.147), (0.054, 0.154), (0.040, 0.166), (0.0, 0.171)], sides=14), red)
    p.add('lid knob', spin([(0.0, 0.169), (0.012, 0.169), (0.016, 0.180), (0.010, 0.190), (0.0, 0.192)], sides=8), dark)
    m = Matrix.Translation((0.075, 0.0, 0.045)) @ Matrix.Rotation(math.radians(48), 4, 'Y')
    spout = fb.loft([(0, 0, 0.0, 0.022, 0.018), (0, 0, 0.07, 0.015, 0.013), (0, 0, 0.115, 0.011, 0.011)], sides=8)
    p.add('spout', transform(spout, m), red)
    tip = m @ Vector((0, 0, 0.112))
    p.add('whistle', transform(fb.cylinder((0, 0, 0.012), 0.014, 0.026, sides=8), Matrix.Translation(tip) @ Matrix.Rotation(math.radians(48), 4, 'Y')), steel)
    p.add('whistle lever', fb.move(fb.turn(fb.zbox(-0.004, 0.004, -0.006, 0.006, 0.0, 0.045), -20, 'Y'), tip + Vector((-0.016, 0.0, 0.010))), dark)
    for sx in (-1, 1):
        p.add('handle post', fb.strut((sx * 0.052, 0.0, 0.205), (sx * 0.062, 0.0, 0.122), 0.008, 0.009, sides=6), dark)
    p.add('handle', fb.rbox(-0.062, 0.062, -0.014, 0.014, 0.198, 0.226, bevel=0.009), dark)
    return p


def island():
    """
    GHM_Island (free, 'the island' 2.2 x 1.0 x 0.95, cover: a crouched Ace hides behind it, so its top edge stays at 0.95):
    a painted island in the run's sage, three bays of a drawer over a door on its kitchen side (its front, -Y), raised fields
    on its ends and on its back, a chunky chestnut top overhanging 0.25 m on the back (+Y, the dining-room side, the stools)
    on three corbels, a dark kick. Origin: the bottom centre of the whole footprint.
    """
    f = next(f for f in H.furniture if f[1] == 'the island')
    W, D, Ht = f[4] - f[2], f[5] - f[3], f[6]
    over = 0.25
    p = ArchProp('GHM_Island')
    sage, top_m = 'GHM_Paint_Sage', M('CC_Wood_Counter')
    hw, hd = W / 2, D / 2
    tt = 0.045
    back = hd - over                                    # the cabinet's back
    fr = -hd + 0.035                                    # its front (the top overhangs it 3.5 cm)
    p.add('top', fb.rbox(-hw, hw, -hd, hd, Ht - tt, Ht, bevel=0.008), top_m)
    p.add('carcass', fb.rbox(-hw + 0.05, hw - 0.05, fr, back, 0.095, Ht - tt + 0.002, bevel=0.006), M(sage))
    p.add('kick', fb.zbox(-hw + 0.1, hw - 0.1, fr + 0.06, back - 0.04, 0.0, 0.10), M('CC_Dark_Kick'))
    bays = 3
    bw = (W - 0.1) / bays
    for i in range(bays):
        a = -hw + 0.05 + i * bw + 0.004
        b = a + bw - 0.008
        cab_door(p, a, b, Ht - tt - 0.17, Ht - tt - 0.02, fr, sage, 'bar', 'drawer')
        cab_door(p, a, b, 0.115, Ht - tt - 0.19, fr, sage, 'knob', knob_x=0.5 * (a + b))
    for sx in (-1, 1):
        x = sx * (hw - 0.05)
        field_x(p, x + (0.001 if sx < 0 else -0.001), fr, back, 0.10, Ht - tt, sage, sx, inset=0.07)
    for i in range(3):                                  # the back's raised fields, between the corbels
        a = -hw + 0.05 + 0.06 + i * (W - 0.1 - 0.12) / 3 + 0.03
        b = a + (W - 0.1 - 0.12) / 3 - 0.06
        p.add('back field', fb.zbox(a, b, back - 0.002, back + 0.008, 0.17, Ht - tt - 0.08), M(sage))
    for cx in (-hw + 0.35, 0.0, hw - 0.35):            # corbels under the overhang
        prof = [(back - 0.004, Ht - tt + 0.001), (back + over - 0.06, Ht - tt + 0.001), (back + over - 0.07, Ht - tt - 0.04),
                (back + 0.06, Ht - tt - 0.21), (back - 0.004, Ht - tt - 0.23)]
        p.add('corbel', lprism_x(cx - 0.025, cx + 0.025, prof), top_m)
    return p


def stool():
    """
    GHM_Stool (free, 'stool' 0.35 across, seat 0.65): a counter stool: a round chestnut seat with a teal velvet pad (her
    armchair's), four splayed turned legs, a ring of stretchers for the feet at 0.25. Three stand along the island's back.
    Origin: the bottom centre.
    """
    f = next(f for f in H.furniture if f[1] == 'stool')
    across, seat = f[4] - f[2], f[6]
    r = across / 2
    p = ArchProp('GHM_Stool')
    wood, dark = M('CC_Wood_Counter'), M('CC_Wood_Espresso')
    p.add('seat', spin([(0.0, seat - 0.035), (r - 0.012, seat - 0.035), (r, seat - 0.025), (r, seat - 0.008), (r - 0.012, seat), (0.0, seat)], sides=12), wood)
    p.add('pad', spin([(0.0, seat - 0.002), (r - 0.03, seat - 0.002), (r - 0.022, seat + 0.012), (r - 0.04, seat + 0.026), (0.0, seat + 0.028)], sides=12), M('GH_Velvet_Teal'))
    legs = []
    for k in range(4):
        a = math.radians(45 + 90 * k)
        top = (math.cos(a) * (r - 0.07), math.sin(a) * (r - 0.07), seat - 0.033)
        bot = (math.cos(a) * (r - 0.01), math.sin(a) * (r - 0.01), 0.0)
        legs.append((top, bot))
        p.add('leg', fb.strut(top, bot, 0.018, 0.014, sides=6), dark)
    for k in range(4):
        a = fb.at_z(*legs[k], 0.25)
        b = fb.at_z(*legs[(k + 1) % 4], 0.25)
        p.add('stretcher', fb.strut(tuple(a), tuple(b), 0.011, 0.011, sides=6), dark)
    return p


# ============================================================================================ 5-6, 9. doors and doorways (free)
# Free frame for an opening: origin at the bottom centre of the opening on the wall's middle plane, the wall's faces at
# y = -d/2 (the front: the room the leaves open into) and +d/2, the clear opening x -w/2..w/2, its head at h.
CASING_W, CASING_T = 0.11, 0.026     # the Victorian casing: 0.11 wide, its raised outer edge 26 mm proud of the wall
REVEAL = 0.006                       # linings stand 6 mm proud of the wall's own ends (no two faces in one plane)


def ring_frame(x0, x1, z0, z1, y0, y1, side, top, bottom):
    """A rectangular frame (a sash, a glazing bead ring): outer rect minus inner rect, a closed prism between y0 and y1."""
    bm = bmesh.new()
    o = [(x0, z0), (x1, z0), (x1, z1), (x0, z1)]
    i = [(x0 + side, z0 + bottom), (x1 - side, z0 + bottom), (x1 - side, z1 - top), (x0 + side, z1 - top)]
    O0 = [bm.verts.new((x, y0, z)) for x, z in o]
    O1 = [bm.verts.new((x, y1, z)) for x, z in o]
    I0 = [bm.verts.new((x, y0, z)) for x, z in i]
    I1 = [bm.verts.new((x, y1, z)) for x, z in i]
    for k in range(4):
        j = (k + 1) % 4
        bm.faces.new([O0[k], O0[j], O1[j], O1[k]])        # outer sides
        bm.faces.new([I0[j], I0[k], I1[k], I1[j]])        # inner sides
        bm.faces.new([O0[j], O0[k], I0[k], I0[j]])        # the y0 face
        bm.faces.new([O1[k], O1[j], I1[j], I1[k]])        # the y1 face
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])
    return bm


def pane_uv(x0, z0):
    """UVs in metres from a pane's bottom left (Art B's etched glass and nets tile in metres)."""
    return lambda co, n: (co.x - x0, co.z - z0)


def casing(p, w, h, y_face, out, mat, plinth=True, x_in=None, label='casing'):
    """
    A Victorian door casing on the wall face at y = y_face, standing out toward `out` (-1: -Y, +1: +Y): moulded sides on
    plinth blocks, a frieze across the head and a projecting cornice cap. x_in is the casings' inner edge (default: 8 mm
    outside the lining's face).
    """
    M_ = M(mat)
    xi = (w / 2 - REVEAL + 0.008) if x_in is None else x_in
    cw, ct = CASING_W, CASING_T
    prof = [(0.0, 0.0), (0.0, 0.016), (0.008, 0.022), (0.022, 0.022), (0.030, 0.016), (cw - 0.018, 0.016), (cw - 0.008, ct),
            (cw, ct), (cw, 0.0)]
    zb = 0.22 if plinth else 0.0
    zt = h - REVEAL
    for sx in (-1, 1):
        a = [Vector((sx * (xi + u), y_face + out * (d - 0.002), zb)) for u, d in prof]
        b = [Vector((sx * (xi + u), y_face + out * (d - 0.002), zt)) for u, d in prof]
        p.add(label, _prism(a, b), M_)
        if plinth:
            x0, x1 = sorted((sx * (xi - 0.008), sx * (xi + cw + 0.010)))
            y0, y1 = sorted((y_face - out * 0.002, y_face + out * (ct + 0.008)))
            p.add(label + ' plinth', fb.zbox(x0, x1, y0, y1, 0.0, zb + 0.004), M_)
    xo = xi + cw + 0.008
    y0, y1 = sorted((y_face - out * 0.002, y_face + out * 0.020))
    p.add(label + ' frieze', fb.zbox(-xo, xo, y0, y1, zt - 0.002, zt + 0.12), M_)
    y0, y1 = sorted((y_face - out * 0.002, y_face + out * 0.048))
    p.add(label + ' cap', fb.rbox(-xo - 0.028, xo + 0.028, y0, y1, zt + 0.118, zt + 0.165, bevel=0.01), M_)


def linings(p, w, h, d, mat, stop=None):
    """The opening's linings: boards over the wall's ends and under its head, REVEAL proud of them; a door stop at y = stop."""
    M_ = M(mat)
    t = 0.022
    for sx in (-1, 1):
        x0, x1 = sorted((sx * (w / 2 - REVEAL), sx * (w / 2 - REVEAL + t)))
        p.add('lining', fb.zbox(x0, x1, -d / 2 - 0.002, d / 2 + 0.002, 0.0, h - REVEAL + t), M_)
    p.add('lining head', fb.zbox(-w / 2 + REVEAL - 0.001, w / 2 - REVEAL + 0.001, -d / 2 - 0.002, d / 2 + 0.002, h - REVEAL, h - REVEAL + t), M_)
    if stop is not None:
        for sx in (-1, 1):
            x0, x1 = sorted((sx * (w / 2 - REVEAL), sx * (w / 2 - REVEAL - 0.014)))
            p.add('door stop', fb.zbox(x0, x1, stop, stop + 0.012, 0.0, h - REVEAL), M_)
        p.add('door stop', fb.zbox(-w / 2 + REVEAL, w / 2 - REVEAL, stop, stop + 0.012, h - REVEAL - 0.014, h - REVEAL), M_)


def doorway(name, w, h, d):
    """An open doorway (the house is open: his rule): linings and the casing on both faces, no leaf."""
    p = ArchProp(name)
    linings(p, w, h, d, 'GH_Paint_White')
    casing(p, w, h, -d / 2, -1, 'GH_Paint_White')
    casing(p, w, h, d / 2, 1, 'GH_Paint_White')
    return p


def knob_set(p, x, z, y_front, y_back, mat='GHM_Brass', rose=0.028):
    """A brass knob, neck and rose on both faces of a leaf (front face at y_front, back at y_back)."""
    for yf, s in ((y_front, -1), (y_back, 1)):
        p.add('rose', fb.cylinder((x, yf + s * 0.003, z), rose, 0.008, sides=8, rot=(90, 0, 0)), M(mat))
        p.add('knob neck', fb.cylinder((x, yf + s * 0.022, z), 0.009, 0.036, sides=6, rot=(90, 0, 0)), M(mat))
        p.add('knob', fb.ellipsoid((x, yf + s * 0.046, z), (0.025, 0.018, 0.025), u=6, v=4), M(mat))


def hinge_knuckles(p, x, y, zs, mat='DC_SteelDark'):
    for z in zs:
        p.add('hinge', fb.cylinder((x, y, z), 0.008, 0.09, sides=6), M(mat))


def panel_leaf(name, w, h, t, rows, stile, knob_x=None, knob_z=0.98, mirror=False, mat='GH_Paint_White', hinges=(0.25, None)):
    """
    A panelled leaf about its hinge (a child): the house's sunk-panel slab (grace_house.panelled_slab: one column of panels
    `rows`), its front face on y = 0 (the hinge line), the leaf running +X from the hinge (-X if mirror), a brass knob set
    near the free edge on both faces, two hinge knuckles on the hinge line.
    """
    p = ArchProp(name, floor=False)
    slab = gh.panelled_slab(w, h, t, ((stile, w - stile),), rows)
    transform(slab, Matrix.Translation((0.0, t / 2, 0.0)))
    if mirror:
        transform(slab, Matrix.Scale(-1.0, 4, (1, 0, 0)))
    p.add('leaf', slab, M(mat))
    kx = (w - 0.06) if knob_x is None else knob_x
    kx = -kx if mirror else kx
    knob_set(p, kx, knob_z, 0.0, t)
    hz = [hinges[0], h - hinges[0]]
    hinge_knuckles(p, 0.0, -0.002, hz)
    return p


def bedroom_doors():
    """
    GHM_BedroomDoors (free, used twice: the landing's and the photo room's doorways into her bedroom, 1.2 x 2.3 in 0.12 m
    walls): linings, a door stop, the casing on both faces, a pair of four-panel... two-panel leaves, 0.59 m each (children
    Leaf_L, Leaf_R, hinged at the jambs on the front face), brass knobs both sides. The leaves swing toward -Y: put the front
    toward her bedroom (both swings are clear of her bed and bedside tables). They are the one door-sound danger near her
    pillow: shut at bedtime, they creak at a walk.
    """
    w, h, d = 1.2, H.DOOR_H1, H.WALL_T
    p = ArchProp('GHM_BedroomDoors')
    leaf_front = -d / 2 + 0.004
    t = 0.04
    linings(p, w, h, d, 'GH_Paint_White', stop=leaf_front + t)
    casing(p, w, h, -d / 2, -1, 'GH_Paint_White')
    casing(p, w, h, d / 2, 1, 'GH_Paint_White')
    return p, (w, h, d, leaf_front, t)


def build_bedroom_doors():
    p, (w, h, d, yf, t) = bedroom_doors()
    root = p.finish()
    lw = (w - 2 * REVEAL - 0.004 - 0.004) / 2
    lh = h - REVEAL - 0.003 - 0.008
    rows = ((0.15, 0.90), (1.08, lh - 0.13))
    attach(panel_leaf('Leaf_L', lw, lh, t, rows, 0.10), root, (-w / 2 + REVEAL + 0.002, yf, 0.008))
    attach(panel_leaf('Leaf_R', lw, lh, t, rows, 0.10, mirror=True), root, (w / 2 - REVEAL - 0.002, yf, 0.008))
    return root


def build_doorway(name, w, h):
    return doorway(name, w, h, H.WALL_T).finish()


def pocket_doors():
    """
    GHM_PocketDoors (free, the 2.4 m opening between her front room and dining room, 2.4 high, a 0.12 m wall): split
    linings (the leaves run out between them), a head lining, the casing on both faces, and two tall panelled leaves (two
    columns of three panels, oak-grained like her front door) slid into the wall with 0.3 m of each showing, a brass flush
    pull in each face near the lead edge. Children Leaf_L and Leaf_R, their origins at the lead edge's
    foot on the wall's middle plane (they slide along X: never moved in play, the house is open).
    """
    gap = next(g for wl in H.walls if wl[0] == 0 for g in wl[5] if g[2] == 'pocket')
    w, h, d = gap[1] - gap[0], 2.4, H.WALL_T
    p = ArchProp('GHM_PocketDoors')
    paint = M('GH_Paint_White')
    t = 0.022
    slot = 0.022                                         # the slot the leaves run through (the leaf is 0.036)
    for sx in (-1, 1):
        x0, x1 = sorted((sx * (w / 2 - REVEAL), sx * (w / 2 - REVEAL + t)))
        for y0, y1 in ((-d / 2 - 0.002, -slot), (slot, d / 2 + 0.002)):
            p.add('split lining', fb.zbox(x0, x1, y0, y1, 0.0, h - REVEAL + t), paint)
    p.add('lining head', fb.zbox(-w / 2 + REVEAL - 0.001, w / 2 - REVEAL + 0.001, -d / 2 - 0.002, d / 2 + 0.002, h - REVEAL, h - REVEAL + t), paint)
    casing(p, w, h, -d / 2, -1, 'GH_Paint_White')
    casing(p, w, h, d / 2, 1, 'GH_Paint_White')
    return p, (w, h, d)


def pocket_leaf(name, w, h, t, mirror):
    """A pocket door leaf: its lead edge at x = 0 (the leaf runs into the wall toward -X, or +X if mirror), centred on y."""
    p = ArchProp(name, floor=False)
    oak, brass = M('CC_Wood_Counter'), M('GHM_Brass')
    stile = 0.12
    cols = ((stile, w / 2 - 0.035), (w / 2 + 0.035, w - stile))
    rows = ((0.16, 0.62), (0.72, 1.48), (1.58, h - 0.14))
    slab = gh.panelled_slab(w, h, t, cols, rows)
    # the panelled_slab runs x 0..w with its hinge edge at 0: the lead edge must be at x = 0, the leaf running away
    transform(slab, Matrix.Translation((-w, 0.0, 0.0)))
    if mirror:
        transform(slab, Matrix.Scale(-1.0, 4, (1, 0, 0)))
    p.add('leaf', slab, oak)
    s = 1.0 if mirror else -1.0
    px = s * 0.07
    for yf in (-t / 2, t / 2):
        sgn = -1 if yf < 0 else 1
        p.add('flush pull', fb.zbox(px - 0.022, px + 0.022, yf - 0.0015 if sgn < 0 else yf - 0.0005, yf + 0.0005 if sgn < 0 else yf + 0.0015, 1.0, 1.14), brass)
    return p


def build_pocket_doors():
    p, (w, h, d) = pocket_doors()
    root = p.finish()
    lw, lh, t = w / 2 + 0.06, h - REVEAL - 0.012, 0.036
    show = 0.3
    attach(pocket_leaf('Leaf_L', lw, lh, t, mirror=False), root, (-w / 2 + REVEAL + show, 0.0, 0.006))
    attach(pocket_leaf('Leaf_R', lw, lh, t, mirror=True), root, (w / 2 - REVEAL - show, 0.0, 0.006))
    return root


def glazed_leaf(name, w, h, t, glass_z, panel_z, mat, glass_mat, mirror=False, bars=0, label_uv=True):
    """
    A half-glazed panelled leaf about its hinge (a child; front face on y = 0, running +X, or -X if mirror): stiles and
    rails, a raised panel below, glass above (glazing bars: `bars` = 0, or 1 for four panes), a bead ring on both faces.
    """
    p = ArchProp(name, floor=False)
    M_ = M(mat)
    st, br, lr, tr = 0.10, 0.20, 0.12, 0.12
    g0, g1 = glass_z
    pz0, pz1 = panel_z
    parts = [(0.0, st, 0.0, h), (w - st, w, 0.0, h), (st, w - st, 0.0, br), (st, w - st, pz1, g0), (st, w - st, h - tr, h)]
    for x0, x1, z0, z1 in parts:
        p.add('leaf frame', fb.zbox(x0, x1, 0.0, t, z0, z1), M_)
    p.add('leaf panel', fb.zbox(st - 0.004, w - st + 0.004, 0.012, t - 0.012, br - 0.004, pz1 + 0.004), M_)
    for y0, y1 in ((0.004, 0.012), (t - 0.012, t - 0.004)):
        p.add('panel field', fb.zbox(st + 0.05, w - st - 0.05, y0, y1, br + 0.05, pz1 - 0.05), M_)
    gx0, gx1 = st, w - st
    p.add('glass', fb.zbox(gx0 - 0.004, gx1 + 0.004, t / 2 - 0.003, t / 2 + 0.003, g0 - 0.004, g1 + 0.004), M(glass_mat), uv=pane_uv(gx0, g0))
    for y0, y1 in ((-0.008, 0.002), (t - 0.002, t + 0.008)):
        p.add('glazing bead', ring_frame(gx0 - 0.006, gx1 + 0.006, g0 - 0.006, g1 + 0.006, y0, y1, 0.022, 0.022, 0.022), M_)
    if bars:
        cx, cz = 0.5 * (gx0 + gx1), 0.5 * (g0 + g1)
        p.add('glazing bar', fb.zbox(cx - 0.012, cx + 0.012, 0.006, t - 0.006, g0, g1), M_)
        p.add('glazing bar', fb.zbox(gx0, gx1, 0.006, t - 0.006, cz - 0.012, cz + 0.012), M_)
    if mirror:
        for v in p.bm.verts:
            v.co.x = -v.co.x
    return p


def front_door():
    """
    GHM_FrontDoor (free): her front door from inside, in the street wall's 'front' gap (1.3 x 2.4 in the 0.2 m exterior
    wall): a chestnut door frame, a transom and a fanlight of three etched lights over a pair of half-glazed panelled leaves
    (etched glass, GHM_Glass_Etched), children Leaf_L and Leaf_R hinged at the jambs on their hall faces and opening into
    the hall (-Y); the active leaf (Leaf_R) has the knob and the letter plate, the other a barrel bolt at its head; an oak
    threshold; the casing on the hall face. Origin: the bottom centre of the opening on the wall's middle plane; the front
    (-Y) is the hall.
    """
    gap = next(g for wl in H.walls if wl[0] == 0 for g in wl[5] if g[2] == 'front')
    w, h, d = gap[1] - gap[0], H.DOOR_H0, H.EXT_T
    p = ArchProp('GHM_FrontDoor')
    wood, paint = M('CC_Wood_Counter'), M('GH_Paint_White')
    fw = 0.065                                            # the frame's members
    leaf_h, tb = 2.03, 0.06                               # the leaves' height; the transom bar
    for sx in (-1, 1):
        x0, x1 = sorted((sx * (w / 2 + 0.01), sx * (w / 2 - fw)))
        p.add('door frame', fb.zbox(x0, x1, -d / 2 - 0.002, d / 2 + 0.002, 0.0, h + 0.01), wood)
    p.add('door frame head', fb.zbox(-w / 2 + fw - 0.002, w / 2 - fw + 0.002, -d / 2 - 0.002, d / 2 + 0.002, h - fw, h + 0.01), wood)
    p.add('transom', fb.zbox(-w / 2 + fw - 0.002, w / 2 - fw + 0.002, -d / 2 + 0.01, d / 2 - 0.02, leaf_h + 0.02, leaf_h + 0.02 + tb), wood)
    # the fanlight: three etched lights between two bars
    fz0, fz1 = leaf_h + 0.02 + tb, h - fw
    fx0, fx1 = -w / 2 + fw, w / 2 - fw
    p.add('fanlight glass', fb.zbox(fx0, fx1, -0.003, 0.003, fz0 - 0.002, fz1 + 0.002), M('GHM_Glass_Etched'), uv=pane_uv(fx0, fz0))
    for k in (1, 2):
        bx = fx0 + (fx1 - fx0) * k / 3
        p.add('fanlight bar', fb.zbox(bx - 0.016, bx + 0.016, -0.03, 0.03, fz0, fz1), wood)
    p.add('fanlight bead', ring_frame(fx0, fx1, fz0, fz1, -0.03, -0.02, 0.02, 0.02, 0.02), wood)
    # the door stop the leaves close against (the leaves' hall faces are 30 mm in from the wall's hall face)
    yf = -d / 2 + 0.03
    t = 0.05
    for sx in (-1, 1):
        x0, x1 = sorted((sx * (w / 2 - fw), sx * (w / 2 - fw - 0.015)))
        p.add('door stop', fb.zbox(x0, x1, yf + t, yf + t + 0.015, 0.0, leaf_h + 0.02), wood)
    p.add('door stop', fb.zbox(-w / 2 + fw, w / 2 - fw, yf + t, yf + t + 0.015, leaf_h + 0.005, leaf_h + 0.02), wood)
    p.add('threshold', fb.rbox(-w / 2 + fw - 0.002, w / 2 - fw + 0.002, -d / 2 - 0.01, d / 2, 0.0, 0.026, bevel=0.008), wood)
    casing(p, w + 0.02, h + 0.01, -d / 2, -1, 'GH_Paint_White', x_in=w / 2 + 0.006)
    return p, (w, h, d, fw, leaf_h, yf, t)


def build_front_door():
    p, (w, h, d, fw, leaf_h, yf, t) = front_door()
    root = p.finish()
    lw = (w - 2 * fw - 0.004 - 0.006) / 2
    lh = leaf_h - 0.026 - 0.004
    for name, mirror, hx in (('Leaf_L', False, -w / 2 + fw + 0.002), ('Leaf_R', True, w / 2 - fw - 0.002)):
        lp = glazed_leaf(name, lw, lh, t, (1.10, lh - 0.13), (0.20, 0.98), 'CC_Wood_Counter', 'GHM_Glass_Etched', mirror=mirror)
        brass = M('GHM_Brass')
        if name == 'Leaf_R':                                 # the active leaf: the knob, the letter plate, the keyhole
            kx = -(lw - 0.055)
            knob_set(lp, kx, 1.0, 0.0, t)
            lp.add('letter plate', fb.rbox(-lw / 2 - 0.14, -lw / 2 + 0.14, -0.012, 0.002, 1.02, 1.09, bevel=0.004), brass)
            lp.add('letter flap', fb.zbox(-lw / 2 - 0.12, -lw / 2 + 0.12, -0.016, -0.011, 1.035, 1.075), brass)
            lp.add('escutcheon', fb.zbox(kx - 0.012, kx + 0.012, -0.004, 0.002, 0.86, 0.92), brass)
        else:                                                # the standing leaf: a barrel bolt at its head into the frame
            bx = lw - 0.05
            lp.add('bolt plate', fb.zbox(bx - 0.018, bx + 0.018, -0.006, 0.001, lh - 0.24, lh - 0.02), brass)
            lp.add('bolt barrel', fb.cylinder((bx, -0.014, lh - 0.10), 0.008, 0.26, sides=6), brass)
            lp.add('bolt knob', fb.cylinder((bx + 0.016, -0.014, lh - 0.17), 0.006, 0.03, sides=6, rot=(0, 90, 0)), brass)
        hinge_knuckles(lp, 0.0 if name == 'Leaf_L' else 0.0, -0.002, (0.28, lh - 0.28))
        attach(lp, root, (hx, yf, 0.028))
    return root


def back_door():
    """
    GHM_BackDoor (free): her back door, 1.1 x 2.4 in the back wall (H.walls storey 0, 'back'), shut (it never opens in
    play): a painted frame with a plain transom light, a half-glazed four-pane leaf (child Leaf, hinged on its west jamb,
    -X, on its hall face), a brass knob, a key left in the lock under it, a barrel bolt shot at its head, the casing on the
    hall face. Origin: the bottom centre of the opening on the wall's middle plane; the front (-Y) is the hall.
    """
    gap = next(g for wl in H.walls if wl[0] == 0 for g in wl[5] if g[2] == 'back')
    w, h, d = gap[1] - gap[0], H.DOOR_H0, H.EXT_T
    p = ArchProp('GHM_BackDoor')
    paint = M('GH_Paint_White')
    fw, leaf_h, tb = 0.06, 2.03, 0.055
    for sx in (-1, 1):
        x0, x1 = sorted((sx * (w / 2 + 0.01), sx * (w / 2 - fw)))
        p.add('door frame', fb.zbox(x0, x1, -d / 2 - 0.002, d / 2 + 0.002, 0.0, h + 0.01), paint)
    p.add('door frame head', fb.zbox(-w / 2 + fw - 0.002, w / 2 - fw + 0.002, -d / 2 - 0.002, d / 2 + 0.002, h - fw, h + 0.01), paint)
    p.add('transom', fb.zbox(-w / 2 + fw - 0.002, w / 2 - fw + 0.002, -d / 2 + 0.01, d / 2 - 0.02, leaf_h + 0.02, leaf_h + 0.02 + tb), paint)
    fz0, fz1, fx0, fx1 = leaf_h + 0.02 + tb, h - fw, -w / 2 + fw, w / 2 - fw
    p.add('transom glass', fb.zbox(fx0, fx1, -0.003, 0.003, fz0 - 0.002, fz1 + 0.002), M('GHM_Glass'))
    p.add('transom bead', ring_frame(fx0, fx1, fz0, fz1, -0.03, -0.02, 0.02, 0.02, 0.02), paint)
    yf, t = -d / 2 + 0.03, 0.05
    for sx in (-1, 1):
        x0, x1 = sorted((sx * (w / 2 - fw), sx * (w / 2 - fw - 0.015)))
        p.add('door stop', fb.zbox(x0, x1, yf + t, yf + t + 0.015, 0.0, leaf_h + 0.02), paint)
    p.add('door stop', fb.zbox(-w / 2 + fw, w / 2 - fw, yf + t, yf + t + 0.015, leaf_h + 0.005, leaf_h + 0.02), paint)
    p.add('threshold', fb.rbox(-w / 2 + fw - 0.002, w / 2 - fw + 0.002, -d / 2 - 0.01, d / 2, 0.0, 0.026, bevel=0.008), M('CC_Wood_Counter'))
    casing(p, w + 0.02, h + 0.01, -d / 2, -1, 'GH_Paint_White', x_in=w / 2 + 0.006)
    return p, (w, h, d, fw, leaf_h, yf, t)


def build_back_door():
    p, (w, h, d, fw, leaf_h, yf, t) = back_door()
    root = p.finish()
    lw = w - 2 * fw - 0.006
    lh = leaf_h - 0.026 - 0.004
    lp = glazed_leaf('Leaf', lw, lh, t, (1.10, lh - 0.13), (0.20, 0.98), 'GH_Paint_White', 'GHM_Glass', bars=1)
    brass = M('GHM_Brass')
    kx = lw - 0.06
    knob_set(lp, kx, 1.0, 0.0, t)
    lp.add('escutcheon', fb.zbox(kx - 0.013, kx + 0.013, -0.004, 0.002, 0.84, 0.92), brass)
    lp.add('key', fb.cylinder((kx, -0.022, 0.875), 0.004, 0.04, sides=6, rot=(90, 0, 0)), brass)        # the shank, out of the lock
    lp.add('key bow', fb.cylinder((kx, -0.046, 0.875), 0.016, 0.006, sides=8, rot=(90, 0, 0)), brass)  # its bow, flat to the door
    bx = lw - 0.05
    lp.add('bolt plate', fb.zbox(bx - 0.018, bx + 0.018, -0.006, 0.001, lh - 0.26, lh - 0.04), brass)
    lp.add('bolt barrel', fb.cylinder((bx, -0.014, lh - 0.06), 0.008, 0.26, sides=6), brass)    # shot up into the head
    lp.add('bolt knob', fb.cylinder((bx + 0.016, -0.014, lh - 0.12), 0.006, 0.03, sides=6, rot=(0, 90, 0)), brass)
    hinge_knuckles(lp, 0.0, -0.002, (0.28, lh - 0.28))
    attach(lp, root, (-w / 2 + fw + 0.003, yf, 0.028))
    return root


# ============================================================================================ 7-8. windows (free)
# Free frame for a window: origin at the storey's FLOOR under the middle of the opening, on the exterior wall's inner face
# (y = 0; the wall runs to y = +EXT_T outside); the front (-Y) is the room. The sill at SILL and the head at HEAD.


def sash_window(p, x0, x1, z0, z1, yb, depth, panes_across, glass_mat, mat='GH_Paint_White', meet=0.035, label='sash', beads=True, lifts=True, one_glass=False):
    """
    A box-sash window between x0..x1 and z0..z1 whose frame's room face is at y = yb and runs `depth` outward (+Y): the
    pulley stiles and head, the outer sill, staff beads; two sashes, the lower inside the upper, `panes_across` panes each
    (2: a glazing bar down the middle); a brass catch on the meeting rails and two lifts on the lower sash.
    """
    M_ = M(mat)
    fw = 0.05
    for xa, xb in ((x0, x0 + fw), (x1 - fw, x1)):
        p.add(label + ' pulley stile', fb.zbox(xa, xb, yb, yb + depth, z0, z1), M_)
    p.add(label + ' head', fb.zbox(x0 + fw - 0.002, x1 - fw + 0.002, yb, yb + depth, z1 - fw, z1), M_)
    p.add(label + ' sill', lprism_x(x0, x1, [(yb + 0.01, z0), (yb + depth + 0.03, z0 - 0.02), (yb + depth + 0.03, z0 + 0.012), (yb + 0.01, z0 + 0.045)]), M_)
    if beads:
        for xa, xb, za, zb in ((x0 + fw, x0 + fw + 0.018, z0, z1 - fw), (x1 - fw - 0.018, x1 - fw, z0, z1 - fw), (x0 + fw, x1 - fw, z1 - fw - 0.018, z1 - fw)):
            p.add(label + ' staff bead', fb.zbox(xa, xb, yb - 0.004, yb + 0.014, za, zb), M_)
    sx0, sx1 = x0 + fw, x1 - fw
    sz0, sz1 = z0 + 0.045, z1 - fw
    mid = 0.5 * (sz0 + sz1)
    st = 0.045
    lower = (yb + 0.016, yb + 0.056)                 # the lower sash, inside
    upper = (yb + 0.060, yb + 0.100)                 # the upper sash, outside
    for (ya, yc), za, zb, bottom, top in ((lower, sz0, mid + meet / 2, 0.075, meet), (upper, mid - meet / 2, sz1, meet, st)):
        p.add(label + ' sash', ring_frame(sx0 + 0.002, sx1 - 0.002, za, zb, ya, yc, st, top, bottom), M_)
        gz0, gz1 = za + bottom, zb - top
        if not one_glass:
            p.add(label + ' glass', fb.zbox(sx0 + st - 0.004, sx1 - st + 0.004, 0.5 * (ya + yc) - 0.002, 0.5 * (ya + yc) + 0.002, gz0 - 0.004, gz1 + 0.004),
                  M(glass_mat), uv=pane_uv(sx0 + st, gz0))
        if panes_across == 2:
            cx = 0.5 * (sx0 + sx1)
            p.add(label + ' glazing bar', fb.zbox(cx - 0.011, cx + 0.011, ya + 0.006, yc - 0.006, gz0 - 0.002, gz1 + 0.002), M_)
    if one_glass:                                    # one pane between the two sashes (seen through both)
        p.add(label + ' glass', fb.zbox(sx0 + st - 0.004, sx1 - st + 0.004, lower[1] + 0.0005, upper[0] - 0.0005, sz0 + 0.07, sz1 - st + 0.004),
              M(glass_mat), uv=pane_uv(sx0 + st, sz0 + 0.075))
    brass = M('GHM_Brass')
    cx = 0.5 * (sx0 + sx1)
    p.add(label + ' catch', fb.zbox(cx - 0.035, cx + 0.035, lower[0] - 0.004, upper[0] + 0.004, mid + meet / 2 - 0.002, mid + meet / 2 + 0.012), brass)
    if lifts:
        for lx in (sx0 + 0.12, sx1 - 0.12):
            p.add(label + ' lift', fb.zbox(lx - 0.018, lx + 0.018, lower[0] - 0.016, lower[0] + 0.002, sz0 + 0.03, sz0 + 0.05), brass)


CASING_SIDE = 0.095                                 # a window casing's side, wide


def casing_outer(w):
    """How far a window's casing reaches across the wall face from the window's centre line (its sides' outer edge)."""
    return w / 2 - REVEAL + 0.008 + CASING_SIDE


def window_casing(p, w, z_sill, z_head, out_y=0.0, mat='GH_Paint_White', sides_to=None):
    """A window's casing on the room face (y = out_y, standing out toward -Y): sides, a frieze head with a cap."""
    M_ = M(mat)
    xi = w / 2 - REVEAL + 0.008
    cw = CASING_SIDE
    prof = [(0.0, 0.0), (0.0, 0.014), (0.008, 0.02), (0.02, 0.02), (0.028, 0.014), (cw - 0.016, 0.014), (cw - 0.007, 0.022), (cw, 0.022), (cw, 0.0)]
    zb = z_sill if sides_to is None else sides_to
    zt = z_head - REVEAL
    for sx in (-1, 1):
        a = [Vector((sx * (xi + u), out_y - (dd - 0.002), zb)) for u, dd in prof]
        b = [Vector((sx * (xi + u), out_y - (dd - 0.002), zt)) for u, dd in prof]
        p.add('window casing', _prism(a, b), M_)
    xo = xi + cw + 0.006
    p.add('window casing frieze', fb.zbox(-xo, xo, out_y - 0.018, out_y + 0.002, zt - 0.002, zt + 0.10), M_)
    p.add('window casing cap', fb.rbox(-xo - 0.022, xo + 0.022, out_y - 0.042, out_y + 0.002, zt + 0.098, zt + 0.138, bevel=0.009), M_)


def sash(name, w, glass='GHM_Glass', kitchen=False):
    """
    GHM_Sash_1.0 / GHM_Sash_1.2 and their variants (free): a back window, sill 0.9, head 2.4, in the 0.2 m exterior wall:
    its linings (the inner reveal), a two-over-two box sash set in the outer half of the wall, a bullnosed window board and
    an apron, the casing round it. The kitchen's (GHM_Sash_1.2_Kitchen) has no window board (her worktop runs into the reveal
    as its sill: GHM_KitchenRun) and a cafe curtain (child Curtain); the bath's (GHM_Sash_1.0_Bath) has frosted glass.
    """
    p = ArchProp(name)
    d = H.EXT_T
    paint = M('GH_Paint_White')
    frame_y = 0.075                                 # the frame's room face: an inner reveal of 7.5 cm, lined
    t = 0.022
    worktop = H.furniture[[f[1] for f in H.furniture].index('counter')][6]
    lining_from = worktop - 0.0005 if kitchen else SILL      # the kitchen's linings stand on the worktop (its sill)
    for sx in (-1, 1):
        x0, x1 = sorted((sx * (w / 2 - REVEAL), sx * (w / 2 - REVEAL + t)))
        p.add('lining', fb.zbox(x0, x1, -0.002, frame_y + 0.002, lining_from, HEAD - REVEAL + t), paint)
    p.add('lining head', fb.zbox(-w / 2 + REVEAL - 0.001, w / 2 - REVEAL + 0.001, -0.002, frame_y + 0.002, HEAD - REVEAL, HEAD - REVEAL + t), paint)
    sash_window(p, -w / 2 + REVEAL, w / 2 - REVEAL, SILL, HEAD - REVEAL, frame_y, d - frame_y + 0.004, 2, glass)
    if kitchen:
        window_casing(p, w, SILL, HEAD, sides_to=H.furniture[[f[1] for f in H.furniture].index('counter')][6])
    else:
        p.add('window board', fb.rbox(-w / 2 - 0.04, w / 2 + 0.04, -0.045, frame_y + 0.004, SILL - 0.004, SILL + 0.026, bevel=0.008), paint)
        p.add('apron', fb.rbox(-w / 2 - 0.02, w / 2 + 0.02, -0.018, 0.002, SILL - 0.09, SILL - 0.002, bevel=0.004), paint)
        window_casing(p, w, SILL + 0.026, HEAD)
    return p


def cafe_curtain(w):
    """The kitchen sash's cafe curtain (child Curtain): a brass rod across the reveal at the meeting rails and lace (GHM_Net,
    Art B's, see-through: render both faces) gathered on it to the worktop under a cream heading. Origin at the rod's middle."""
    p = ArchProp('Curtain', floor=False)
    rod_z = 0.0
    p.add('rod', fb.cylinder((0, 0, rod_z), 0.006, w - 2 * REVEAL + 0.004, sides=6, rot=(0, 90, 0)), M('GHM_Brass'))
    drop = (SILL + HEAD) / 2 - 0.04 - (H.furniture[[f[1] for f in H.furniture].index('counter')][6] + 0.015)
    pleats = 12
    xs = [-(w / 2 - REVEAL - 0.01) + (w - 2 * REVEAL - 0.02) * i / (2 * pleats) for i in range(2 * pleats + 1)]
    bm = bmesh.new()
    top = [bm.verts.new((x, -0.012 if i % 2 else 0.004, rod_z - 0.004)) for i, x in enumerate(xs)]
    bot = [bm.verts.new((x, -0.016 if i % 2 else 0.006, rod_z - drop)) for i, x in enumerate(xs)]
    for i in range(len(xs) - 1):
        f = bm.faces.new([top[i], top[i + 1], bot[i + 1], bot[i]])
        f.normal_update()
        if f.normal.y > 0:
            f.normal_flip()
    x0c, z0c = xs[0], rod_z - drop
    p.add('cafe curtain', bm, M('GHM_Net'), uv=lambda co, n, x0c=x0c, z0c=z0c: (co.x - x0c, co.z - z0c))     # Art B's lace, see-through
    p.add('heading', fb.zbox(xs[0], xs[-1], -0.014, 0.008, rod_z - 0.035, rod_z + 0.004), M('GH_Lace'))
    return p


def build_sash(name, w, glass='GHM_Glass', kitchen=False):
    root = sash(name, w, glass, kitchen).finish()
    if kitchen:
        attach(cafe_curtain(w), root, (0.0, 0.035, (SILL + HEAD) / 2 - 0.04))
    return root


# ---------------------------------------------------------------------------------------------------------- the bays
BAY_FRONT, BAY_OUT = 1.6, 0.6        # the brief: a 1.6 m front face, projecting 0.6 m beyond the wall
BAY_WALL = 0.12


def bay_polyline():
    """The bay's inner outline (local frame, +Y toward the street): the opening's corners at the wall's outer face, the
    front corners 0.6 m out."""
    gap = next(g for wl in H.walls if wl[0] == 0 and wl[1] == 'y' and wl[2] == H.D for g in wl[5] if g[2] == 'window')
    w = gap[1] - gap[0]
    y_mouth = H.EXT_T
    return w, [(-w / 2, y_mouth), (-BAY_FRONT / 2, y_mouth + BAY_OUT), (BAY_FRONT / 2, y_mouth + BAY_OUT), (w / 2, y_mouth)]


def face_matrix(a, b):
    """A frame on the bay face from a to b (inner surface): x along it, y outward (away from the room), z up."""
    ax, ay = a
    bx, by = b
    L = math.hypot(bx - ax, by - ay)
    ux, uy = (bx - ax) / L, (by - ay) / L
    nx, ny = uy, -ux                                   # to the right of a->b, walking left to right: outward (+Y side)
    if ny < 0:
        nx, ny = -nx, -ny
    m = Matrix(((ux, nx, 0, ax), (uy, ny, 0, ay), (0, 0, 1, 0), (0, 0, 0, 1)))
    return m, L


def bay_window(storey):
    """
    GHM_BayWindow_G / _U (free; the ground floor's and upstairs' street windows, H.walls' 3.0 m 'window' gap x 4 to 7):
    a three-sided slanted bay projecting 0.6 m (a 1.6 m front face, two angled cheeks), the bay's own floor and ceiling
    (the room's ceiling height: 3.0 or 2.8), panelled walls below the sills with a skirting, a window board round all three
    at the sill (0.9), a one-over-one sash in each face (heads at 2.4) with its casing, a frieze above to the ceiling, linings
    over the wall's ends at the mouth. Children: Drapes (heavy drapes tied back at each side, the room's colour) and Nets
    (net curtains drawn across all three, GHM_Net: she looks out through them at 12:04; from the street they twitch).
    Origin: the floor under the middle of the opening on the wall's inner face; the front (-Y) is the room.
    THE STREET WALL'S GAP MUST BE CUT FULL HEIGHT (floor to ceiling) for the bay: it is the room carried out to the street.
    """
    ceil = H.CEIL0 if storey == 0 else H.CEIL1
    name = 'GHM_BayWindow_G' if storey == 0 else 'GHM_BayWindow_U'
    floor_mat = 'GHM_BayFloor_G' if storey == 0 else 'GHM_BayFloor_U'
    p = ArchProp(name)
    paint = M('GH_Paint_White')
    w, pts = bay_polyline()
    outline = [(-w / 2, 0.0)] + pts + [(w / 2, 0.0)]
    # floor and ceiling over the whole bay, from the wall's inner face out
    p.add('bay floor', sheet([(x, y, 0.0) for x, y in outline], (0, 0, 1)), M(floor_mat))            # one face each: the room's floor
    p.add('bay ceiling', sheet([(x, y, ceil) for x, y in outline], (0, 0, -1)), M('GHM_Ceiling'))      # and ceiling carried out
    # the mouth: linings over the wall's ends
    for sx in (-1, 1):
        x0, x1 = sorted((sx * (w / 2 - REVEAL), sx * (w / 2 + 0.02)))
        p.add('mouth lining', fb.zbox(x0, x1, -0.002, H.EXT_T + 0.01, 0.0, ceil), paint)
    # the three faces
    post = {0: 0.11, 1: 0.13, 2: 0.11}
    wins = []
    for k, (a, b) in enumerate(zip(pts, pts[1:])):
        m, L = face_matrix(a, b)
        pw = post[k]
        parts = []
        e = 0.03                                                   # each face runs on past its corners into the next
        parts.append(('wall below', fb.zbox(-e, L + e, 0.0, BAY_WALL, 0.0, SILL - 0.004)))
        parts.append(('wall above', fb.zbox(-e, L + e, 0.0, BAY_WALL, HEAD - REVEAL, ceil)))
        parts.append(('post', fb.zbox(-e, pw, 0.0, BAY_WALL, SILL - 0.006, HEAD)))
        parts.append(('post', fb.zbox(L - pw, L + e, 0.0, BAY_WALL, SILL - 0.006, HEAD)))
        parts.append(('wainscot field', fb.zbox(0.09, L - 0.09, -0.008, 0.001, 0.24, SILL - 0.13)))
        parts.append(('skirting', fb.zbox(0.0, L, -0.018, 0.001, 0.0, 0.13)))
        for label, bm in parts:
            p.add(label, transform(bm, m), paint)
        # the window: a one-over-one sash between the posts, its casing on the room face
        sub = ArchProp('tmp', floor=False)
        ww = L - 2 * pw
        sash_window(sub, -ww / 2, ww / 2, SILL + 0.026, HEAD - REVEAL, 0.012, BAY_WALL - 0.012 + 0.004, 1, 'GHM_Glass', label='bay sash', beads=False, lifts=False, one_glass=True)
        xi = ww / 2 + 0.004
        for sx in (-1, 1):
            x0, x1 = sorted((sx * xi, sx * (xi + 0.07)))
            sub.add('bay casing', fb.zbox(x0, x1, -0.018, 0.002, SILL + 0.02, HEAD + 0.07), paint)
        sub.add('bay casing head', fb.zbox(-xi - 0.07, xi + 0.07, -0.02, 0.002, HEAD - 0.01, HEAD + 0.075), paint)
        mm = m @ Matrix.Translation((L / 2, 0.0, 0.0))
        sub_bm = sub.bm
        transform(sub_bm, mm)
        # carry the sub-prop's parts over with their materials and UVs (by rebuilding from its faces)
        for label, faces in sub.parts:
            mat = sub.mats[faces[0].material_index] if faces else paint
            nb = bmesh.new()
            vmap = {}
            for f in faces:
                for v in f.verts:
                    if v not in vmap:
                        vmap[v] = nb.verts.new(v.co)
            for f in faces:
                nb.faces.new([vmap[v] for v in f.verts])
            uvf = None
            if mat.name == 'GHM_Glass':
                ux, uy = m.col[0][0], m.col[0][1]
                ox, oy = (mm @ Vector((-ww / 2, 0, 0)))[0], (mm @ Vector((-ww / 2, 0, 0)))[1]
                uvf = (lambda co, n, ux=ux, uy=uy, ox=ox, oy=oy: ((co.x - ox) * ux + (co.y - oy) * uy, co.z - SILL))
            p.add(label, nb, mat, uv=uvf)
        sub.bm.free()
        wins.append((m, L, pw))
    # the window board round all three faces, bullnosed, 5 cm into the room
    board = sweep([Vector((x, y, SILL + 0.026)) for x, y in [(pts[0][0] - 0.0, pts[0][1] - 0.03)] + pts[1:-1] + [(pts[-1][0], pts[-1][1] - 0.03)]],
                  [(-0.045, -0.032), (BAY_WALL - 0.02, -0.032), (BAY_WALL - 0.02, 0.0), (-0.035, 0.0), (-0.045, -0.01)])
    p.add('window board', board, paint)
    return p, wins, ceil


def offset_polyline(pts, d):
    """The bay's outline moved d into the room (the interior is to the right walking A to D), mitred at the corners."""
    out = []
    n = len(pts)
    norms = []
    for (ax, ay), (bx, by) in zip(pts, pts[1:]):
        L = math.hypot(bx - ax, by - ay)
        norms.append(Vector(((by - ay) / L, -(bx - ax) / L, 0.0)))
    for i, (x, y) in enumerate(pts):
        if i == 0:
            nv, s = norms[0], 1.0
        elif i == n - 1:
            nv, s = norms[-1], 1.0
        else:
            nv = (norms[i - 1] + norms[i]).normalized()
            s = 1.0 / max(0.5, nv.dot(norms[i]))
        out.append(Vector((x, y, 0.0)) + nv * d * s)
    return out


POLE_Z = HEAD + 0.13                 # the bay pole, over the casings' heads
POLE_IN = 0.09                       # its distance into the room from the bay's walls


def bay_drapes(storey, wins, ceil):
    """Heavy drapes tied back at each side of the bay (child Drapes), with the brass bay pole they hang from: gathered on
    the pole near the mouth, pulled in by a tieback at about 1 m, falling to a puddle; the front room's teal velvet, her
    bedroom's rose. The pole runs round the three faces 9 cm in from them, on three brackets, with ball finials."""
    p = ArchProp('Drapes', floor=False)
    fabric = M('GH_Velvet_Teal' if storey == 0 else 'GH_Fabric_Rose')
    brass = M('GHM_Brass')
    w, pts = bay_polyline()
    pole = offset_polyline(pts, POLE_IN)
    back = [pole[0] + Vector((0.0, -0.14, 0.0))] + pole + [pole[-1] + Vector((0.0, -0.14, 0.0))]
    path = [Vector((q.x, q.y, POLE_Z)) for q in back]
    circle = [(0.013 * math.cos(k * math.pi / 3), 0.013 * math.sin(k * math.pi / 3)) for k in range(6)]
    p.add('bay pole', sweep(path, circle, caps=True), brass)
    for q in (path[0], path[-1]):
        p.add('finial', fb.move(fb.ellipsoid((0, 0, 0), (0.024, 0.024, 0.024), u=6, v=3), q), brass)
    for q, (x, y) in zip(path[1:-1], pts):                 # brackets from the pole back to the wall at each corner
        wall = Vector((x, y, POLE_Z))
        d = wall - q
        L = d.length
        arm = fb.zbox(-0.008, 0.008, 0.0, L + 0.02, -0.012, 0.012)
        ang = math.atan2(-d.x, d.y)
        p.add('pole bracket', transform(arm, Matrix.Translation(q) @ Matrix.Rotation(ang, 4, 'Z')), brass)
    for sx, (q0, q1) in ((-1, (path[1], path[2])), (1, (path[-2], path[-3]))):
        along = (q1 - q0).normalized()
        inward = Vector((along.y, -along.x, 0.0)) * (-sx)
        if inward.y > 0:
            inward = -inward
        top_c = q0 + along * 0.24
        rings = []
        for z, half, depth, pull, push in ((POLE_Z + 0.02, 0.21, 0.045, 0.0, 0.0), (1.78, 0.18, 0.06, 0.02, 0.01), (1.02, 0.075, 0.065, 0.12, 0.03),
                                           (0.55, 0.14, 0.07, 0.05, 0.03), (0.0, 0.2, 0.08, 0.0, 0.05)):
            c = top_c - along * pull + inward * push
            rings.append((c, half, depth, z))
        bm = bmesh.new()
        sides = 8
        loops = []
        for c, half, depth, z in rings:
            loop = []
            for i in range(sides):
                ang = 2 * math.pi * i / sides
                fold = 1.0 + (0.14 if i % 2 else -0.06)
                pt = c + along * (math.cos(ang) * half) + inward * (math.sin(ang) * depth * fold)
                loop.append(bm.verts.new((pt.x, pt.y, z)))
            loops.append(loop)
        for lo, hi in zip(loops, loops[1:]):
            for i in range(sides):
                j = (i + 1) % sides
                bm.faces.new([lo[i], lo[j], hi[j], hi[i]])
        bm.faces.new(list(reversed(loops[0])))
        bm.faces.new(loops[-1])
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])
        p.add('drape', bm, fabric)
        c = rings[2][0]
        tie = fb.cylinder((0, 0, 0), 1.0, 0.045, sides=8)
        p.add('tieback', transform(tie, Matrix.Translation((c.x, c.y, 1.02)) @ Matrix.Rotation(math.atan2(along.y, along.x), 4, 'Z')
                                   @ Matrix.Diagonal((0.092, 0.078, 1.0, 1.0))), fabric)
    return p


NET_Z = HEAD - REVEAL - 0.035


def bay_nets(wins):
    """The net curtains (child Nets): on one net wire that runs round the bay in front of the casings, a gathered net across
    each of the three sashes from the wire to just above the window board (one-sided pleated sheets: render both faces),
    GHM_Net (Art B's lace, mostly see-through; UVs in metres across and up from the hem). Origin: the front window's net,
    top middle (a twitch there reads from the street)."""
    p = ArchProp('Nets', floor=False)
    w, pts = bay_polyline()
    wire = [Vector((q.x, q.y, NET_Z)) for q in offset_polyline(pts, 0.032)]
    circle = [(0.0035 * math.cos(k * math.pi / 2), 0.0035 * math.sin(k * math.pi / 2)) for k in range(4)]
    p.add('net wire', sweep(wire, circle, caps=True), M('GHM_Brass'))
    z0 = SILL + 0.03
    for m, L, pw in wins:
        ww = L - 2 * pw
        pleats = max(4, int(ww / 0.11))
        xs = [-ww / 2 - 0.02 + (ww + 0.04) * i / (2 * pleats) for i in range(2 * pleats + 1)]
        bm = bmesh.new()
        top = [bm.verts.new((x, -0.032 + (0.004 if i % 2 else -0.004), NET_Z + 0.002)) for i, x in enumerate(xs)]
        bot = [bm.verts.new((x, -0.032 + (0.012 if i % 2 else -0.012), z0)) for i, x in enumerate(xs)]
        for i in range(len(xs) - 1):
            f = bm.faces.new([top[i], top[i + 1], bot[i + 1], bot[i]])
            f.normal_update()
            if f.normal.y > 0:
                f.normal_flip()
        mm = m @ Matrix.Translation((L / 2, 0.0, 0.0))
        transform(bm, mm)
        o = mm @ Vector((-ww / 2 - 0.02, 0, 0))
        ux, uy = m.col[0][0], m.col[0][1]
        p.add('net', bm, M('GHM_Net'), uv=lambda co, n, ox=o.x, oy=o.y, ux=ux, uy=uy: ((co.x - ox) * ux + (co.y - oy) * uy, co.z - z0))
    return p


def build_bay(storey):
    p, wins, ceil = bay_window(storey)
    root = p.finish()
    m, L, pw = wins[1]
    origin = m @ Vector((L / 2, -0.032, NET_Z))
    drapes = bay_drapes(storey, wins, ceil)
    attach(drapes, root, (0.0, 0.0, 0.0))
    nets = bay_nets(wins)
    for v in nets.bm.verts:
        v.co -= origin
    attach(nets, root, origin)
    return root


# ============================================================================================ 10. the bath (free)


def superellipse(a, b, n=3.0, pts=16, cx=0.0, cy=0.0):
    out = []
    for k in range(pts):
        t = 2 * math.pi * k / pts
        c, s = math.cos(t), math.sin(t)
        out.append((cx + a * math.copysign(abs(c) ** (2.0 / n), c), cy + b * math.copysign(abs(s) ** (2.0 / n), s)))
    return out


def ring_loft(rings, close_first=True, close_last=True):
    """A shell through rings of points [(z, [(x, y), ...])] (all the same count), each band quads, the ends capped."""
    bm = bmesh.new()
    loops = [[bm.verts.new((x, y, z)) for x, y in r] for z, r in rings]
    n = len(loops[0])
    for lo, hi in zip(loops, loops[1:]):
        for k in range(n):
            j = (k + 1) % n
            bm.faces.new([lo[k], lo[j], hi[j], hi[k]])
    if close_first:
        bm.faces.new(list(reversed(loops[0])))
    if close_last:
        bm.faces.new(loops[-1])
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])
    return bm


def lathe_shell(profile, sides=12, phase=0.0):
    """A closed lathe whose profile [(r, z)] is a loop (down the outside and back up the inside): a shade, a dome."""
    bm = bmesh.new()
    rings = [[bm.verts.new((r * math.cos(2 * math.pi * k / sides + math.radians(phase)), r * math.sin(2 * math.pi * k / sides + math.radians(phase)), z))
              for k in range(sides)] for r, z in profile]
    m = len(rings)
    for i in range(m):
        lo, hi = rings[i], rings[(i + 1) % m]
        for k in range(sides):
            j = (k + 1) % sides
            bm.faces.new([lo[k], lo[j], hi[j], hi[k]])
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])
    return bm


def bath():
    """
    GHM_Bath (free, 'bath' 1.6 x 0.75 x 0.6): a cast-iron roll-top bath on four brass claw feet, white enamel, its rolled rim
    at 0.6; the taps (a brass bridge pair with a spout) on the rim at its -X end with the plug and the overflow there (the
    end to put at her bath room's west wall); the other end sloped for her back. Origin: the bottom centre; front -Y.
    """
    f = next(f for f in H.furniture if f[1] == 'bath')
    L, Wd, Ht = f[4] - f[2], f[5] - f[3], f[6]
    a, b = L / 2, Wd / 2
    p = ArchProp('GHM_Bath')
    enamel, brass = M('DC_Ceramic'), M('GHM_Brass')
    se = lambda aa, bb, cx=0.0, n=3.2: superellipse(aa, bb, n, 20, cx)
    rings = [(0.17, se(a - 0.14, b - 0.105)), (0.23, se(a - 0.08, b - 0.065)), (0.42, se(a - 0.025, b - 0.022)),
             (Ht - 0.05, se(a - 0.008, b - 0.008)), (Ht - 0.022, se(a, b)), (Ht, se(a - 0.02, b - 0.02)),
             (Ht - 0.006, se(a - 0.042, b - 0.042, -0.01)), (Ht - 0.04, se(a - 0.05, b - 0.05, -0.012)),
             (0.40, se(a - 0.075, b - 0.07, -0.03)), (0.25, se(a - 0.20, b - 0.13, -0.06)), (0.235, se(a - 0.24, b - 0.15, -0.07))]
    p.add('tub', ring_loft(rings), enamel)          # flat shaded (the house style: smooth only for worktops and tabletops)
    for sx in (-1, 1):
        for sy in (-1, 1):
            top = Vector((sx * (a - 0.24), sy * (b - 0.16), 0.20))
            knee = Vector((sx * (a - 0.19), sy * (b - 0.12), 0.10))
            paw = Vector((sx * (a - 0.16), sy * (b - 0.10), 0.03))
            p.add('claw foot', fb.loft([(top.x, top.y, 0.215, 0.035, 0.03), (knee.x, knee.y, 0.10, 0.026, 0.024), (paw.x, paw.y, 0.05, 0.03, 0.028)], sides=6), brass)
            p.add('claw', fb.ellipsoid((paw.x + sx * 0.012, paw.y, 0.028), (0.045, 0.036, 0.028), u=6, v=4), brass)
    tx = -a + 0.045
    for sy in (-1, 1):
        p.add('tap pillar', fb.cylinder((tx, sy * 0.085, Ht + 0.035), 0.017, 0.07, sides=8), brass)
        for rot in (0, 90):
            p.add('tap cross', fb.move(fb.turn(fb.zbox(-0.03, 0.03, -0.006, 0.006, -0.006, 0.006), rot, 'Z'), (tx, sy * 0.085, Ht + 0.074)), brass)
    p.add('tap bridge', fb.cylinder((tx, 0.0, Ht + 0.05), 0.011, 0.17, sides=6, rot=(90, 0, 0)), brass)
    spout = [(tx, 0.0, Ht + 0.05), (tx, 0.0, Ht + 0.10), (tx + 0.035, 0.0, Ht + 0.125), (tx + 0.085, 0.0, Ht + 0.115), (tx + 0.10, 0.0, Ht + 0.085)]
    p.add('tap spout', sweep(spout, [(0.012 * math.cos(k * math.pi / 3), 0.012 * math.sin(k * math.pi / 3)) for k in range(6)], caps=True), brass)
    p.add('plug', fb.cylinder((-a + 0.30, 0.0, 0.2365), 0.028, 0.003, sides=8), M('DC_SteelDark'))
    p.add('overflow', fb.cylinder((-a + 0.115, 0.0, Ht - 0.10), 0.022, 0.006, sides=8, rot=(0, 90, 0)), brass)
    return p


def basin():
    """
    GHM_Basin (free, 'basin' 0.55 x 0.45 x 0.85): a pedestal basin in white fireclay: a rounded bowl on a fluted, flared
    pedestal, a flat ledge at the back with two brass pillar taps, a plug. Origin: the bottom centre; front -Y.
    """
    f = next(f for f in H.furniture if f[1] == 'basin')
    W, D, Ht = f[4] - f[2], f[5] - f[3], f[6]
    a, b = W / 2, D / 2
    p = ArchProp('GHM_Basin')
    cer, brass = M('DC_Ceramic'), M('GHM_Brass')
    se = lambda aa, bb, cy=0.0: superellipse(aa, bb, 3.4, 12, 0.0, cy)
    rings = [(Ht - 0.19, se(0.12, 0.10, 0.03)), (Ht - 0.10, se(a - 0.035, b - 0.04)), (Ht - 0.03, se(a, b)), (Ht, se(a - 0.008, b - 0.008)),
             (Ht - 0.004, se(a - 0.045, b - 0.085, -0.03)), (Ht - 0.07, se(a - 0.075, b - 0.11, -0.035)), (Ht - 0.115, se(a - 0.14, b - 0.15, -0.04))]
    p.add('bowl', ring_loft(rings), cer)
    p.add('pedestal', fb.move(spin([(0.0, 0.0), (0.115, 0.0), (0.12, 0.02), (0.085, 0.08), (0.068, 0.40), (0.08, Ht - 0.24), (0.112, Ht - 0.185), (0.0, Ht - 0.185)], sides=8, phase=22.5), (0.0, 0.03, 0.0)), cer)
    for sx in (-1, 1):
        p.add('tap pillar', fb.cylinder((sx * 0.115, b - 0.06, Ht + 0.035), 0.015, 0.07, sides=8), brass)
        for rot in (0, 90):
            p.add('tap cross', fb.move(fb.turn(fb.zbox(-0.026, 0.026, -0.005, 0.005, -0.005, 0.005), rot, 'Z'), (sx * 0.115, b - 0.06, Ht + 0.072)), brass)
        p.add('tap spout', fb.strut((sx * 0.115, b - 0.13, Ht + 0.045), (sx * 0.115, b - 0.065, Ht + 0.05), 0.008, 0.01, sides=6), brass)
    p.add('plug', fb.cylinder((0.0, -0.035, Ht - 0.1135), 0.02, 0.003, sides=8), M('DC_SteelDark'))
    return p


BRACKET = 0.06                      # the mirror cabinet's shelf brackets, under its shelf


def bath_mirror():
    """
    GHM_BathMirror (free, wall-hung over the basin, 1.45 to 2.0 m): a dark varnished mirror cabinet, a bevelled mirror door
    with a brass knob, a little cornice, a shelf under it on two brackets. Origin: the bottom centre of its back, the
    brackets' foot (its back at y = 0): hang it at 1.45 - BRACKET (1.39) so the shelf is at 1.45 and the cornice at 2.0.
    """
    f = next(f for f in H.furniture if f[1] == 'basin')
    W = f[4] - f[2]
    p = ArchProp('GHM_BathMirror', floor=True)
    lift = BRACKET
    wood, brass = M('CC_Wood_Espresso'), M('GHM_Brass')
    hw, h, d = W / 2 - 0.02, 2.0 - 1.45, 0.13
    shelf_t = 0.03
    p.add('shelf', fb.rbox(-hw - 0.01, hw + 0.01, -d - 0.02, 0.0, 0.0, shelf_t, bevel=0.006), wood)
    for sx in (-1, 1):
        p.add('shelf bracket', lprism_x(sx * (hw - 0.04) - 0.012, sx * (hw - 0.04) + 0.012, [(-0.002, 0.0), (-0.002, -0.06), (-0.07, 0.002)]), wood)
    p.add('cabinet', fb.rbox(-hw, hw, -d, 0.0, shelf_t - 0.002, h - 0.05, bevel=0.006), wood)
    p.add('cornice', fb.rbox(-hw - 0.02, hw + 0.02, -d - 0.025, 0.0, h - 0.052, h, bevel=0.008), wood)
    p.add('door', ring_frame(-hw + 0.012, hw - 0.012, shelf_t + 0.012, h - 0.064, -d - 0.022, -d + 0.002, 0.045, 0.045, 0.045), wood)
    p.add('mirror', fb.zbox(-hw + 0.052, hw - 0.052, -d - 0.016, -d - 0.008, shelf_t + 0.052, h - 0.104), M('GH_Mirror'))
    p.add('knob', fb.ellipsoid((hw - 0.035, -d - 0.031, 0.5 * (shelf_t + h - 0.05)), (0.012, 0.012, 0.012), u=6, v=3), brass)
    for v in p.bm.verts:
        v.co.z += lift
    return p


def wc():
    """
    GHM_WC (free, 'WC' 0.4 x 0.64; the high cistern at 2.0 m): a white pedestal pan with a mahogany seat and lid down, a
    brass flush pipe up the wall to a painted cast-iron cistern on two brackets, its lever and a pull chain with a white
    handle. Origin: the bottom centre of the footprint; front -Y; its back (+Y) on the wall (the photo room's, in the plan).
    """
    f = next(f for f in H.furniture if f[1] == 'WC')
    W, D = f[4] - f[2], f[5] - f[3]
    pan_w, pan_d = min(W, D), max(W, D)
    p = ArchProp('GHM_WC')
    cer, wood, brass, iron = M('DC_Ceramic'), M('CC_Wood_Espresso'), M('GHM_Brass'), M('GHM_Iron')
    yb = pan_d / 2                                        # the wall
    se = lambda aa, bb, cy: superellipse(aa, bb, 2.4, 12, 0.0, cy)
    rim = 0.39
    rings = [(0.0, se(0.12, 0.19, 0.04)), (0.12, se(0.11, 0.17, 0.03)), (0.26, se(0.15, 0.24, -0.02)), (rim - 0.015, se(0.185, 0.26, -0.035)),
             (rim, se(0.18, 0.255, -0.035))]
    p.add('pan', ring_loft(rings), cer)
    p.add('pan back', fb.rbox(-0.11, 0.11, 0.12, yb - 0.08, 0.20, rim, bevel=0.02), cer)
    p.add('seat', ring_loft([(rim + 0.002, se(0.19, 0.265, -0.04)), (rim + 0.024, se(0.19, 0.265, -0.04))]), wood)
    p.add('lid', ring_loft([(rim + 0.024, se(0.185, 0.26, -0.045)), (rim + 0.042, se(0.18, 0.255, -0.045))]), wood)
    p.add('seat hinge', fb.zbox(-0.09, 0.09, 0.19, 0.23, rim, rim + 0.045), wood)
    cz = 2.0
    pipe = [(0.0, 0.17, 0.28), (0.0, yb - 0.06, 0.40), (0.0, yb - 0.06, cz + 0.01)]
    p.add('flush pipe', sweep(pipe, [(0.018 * math.cos(k * math.pi / 3), 0.018 * math.sin(k * math.pi / 3)) for k in range(6)], caps=True), brass)
    p.add('cistern', fb.rbox(-0.23, 0.23, yb - 0.21, yb - 0.01, cz, cz + 0.27, bevel=0.012), iron)
    p.add('cistern lid', fb.rbox(-0.245, 0.245, yb - 0.225, yb, cz + 0.27, cz + 0.30, bevel=0.01), iron)
    p.add('cistern panel', fb.zbox(-0.17, 0.17, yb - 0.218, yb - 0.208, cz + 0.05, cz + 0.22), iron)
    for sx in (-1, 1):
        p.add('cistern bracket', lprism_x(sx * 0.15 - 0.015, sx * 0.15 + 0.015, [(yb, cz + 0.002), (yb - 0.19, cz + 0.002), (yb, cz - 0.20)]), iron)
    # The lever and its chain on the WC's left (-X): in the plan its right side is 14 cm from the bath room's west wall,
    # where a chain would hang in the plaster; its left is open toward the door.
    p.add('lever', fb.zbox(-0.36, -0.20, yb - 0.13, yb - 0.11, cz + 0.20, cz + 0.22), iron)
    p.add('pull chain', fb.cylinder((-0.35, yb - 0.12, cz - 0.10), 0.0035, 0.62, sides=4), brass)
    p.add('pull handle', fb.move(spin([(0.0, -0.075), (0.014, -0.07), (0.02, -0.035), (0.01, 0.0), (0.0, 0.002)], sides=8), (-0.35, yb - 0.12, cz - 0.405)), cer)
    return p


# ============================================================================================ 11. the light fittings
LAMP_FOR = {   # piece: (plan lamp name exactly as in H.lamps, builder kind)
    'GHM_Lamp_HallLight': ('the hall light', 'bell'),
    'GHM_Lamp_BackHallLight': ('the back hall light', 'bell'),
    'GHM_Lamp_DiningLight': ('the dining room light', 'fringe'),
    'GHM_Lamp_KitchenLight': ('the kitchen light', 'flush'),
    'GHM_Lamp_UnderCupboards': ('under the cupboards', 'strip'),
    'GHM_Lamp_LandingLight': ('the landing light', 'globe'),
    'GHM_Lamp_BedroomLight': ('the bedroom light', 'drum'),
    'GHM_Lamp_DeskLamp': ('her desk lamp', 'desk'),
    'GHM_Lamp_BathLight': ('the bath light', 'flush'),
    'GHM_Lamp_BoxRoomBulb': ('the box room bulb', 'bulb'),
}


def plan_lamp(name):
    return next(l for l in H.lamps if l[1] == name)


def lamp_drop(name):
    """How far below what it hangs from the plan puts the light (the piece's light_at z, from its top at z = 0): the
    ceiling, or for the strip the wall cupboards' underside."""
    s, _, x, y, h, kind, room = plan_lamp(name)
    ceil = CUPBOARD_FROM if kind == 'strip' else (H.CEIL0 if s == 0 else H.CEIL1)
    return ceil - h


def canopy(p, r=0.055, z0=0.0):
    """The brass cup at the top of a fitting's rod, its top at z0: the ceiling, or just inside a plaster rose's underside."""
    p.add('canopy', spin([(0.0, z0), (r, z0), (r * 0.9, z0 - 0.014), (r * 0.4, z0 - 0.028), (0.0, z0 - 0.03)], sides=10), M('GHM_Brass'))


ROSE_UNDER = -0.025                 # a canopy's top under a plaster rose (the rose is 2.6 to 2.8 cm deep there: 2 mm in)


def medallion(p, r=0.17):
    p.add('ceiling rose', spin([(0.0, 0.0), (r, 0.0), (r * 0.88, -0.014), (r * 0.5, -0.026), (0.0, -0.028)], sides=12), M('GH_Paint_White'))


def lamp(piece):
    """
    One light fitting (GHM_Lamp_*): the fitting in its materials, and its Glow child (GHM_Glow_Warm: opal glass, a shade's
    lining, the bulb) with its origin where the light sits (light_at). Ceiling pieces: origin at the rose, hanging -Z; her
    desk lamp: origin at its foot. Returns (root object, light_at local, the plan lamp name).
    """
    lamp_name, kind = LAMP_FOR[piece]
    brass, glow = M('GHM_Brass'), M('GHM_Glow_Warm')
    floor = kind == 'desk'
    p = ArchProp(piece, floor=floor)
    g = ArchProp('Glow', floor=False)
    if kind != 'desk':
        drop = lamp_drop(lamp_name)
        light = Vector((0.0, 0.0, -drop))
    if kind == 'bell':                                   # the hall's: an opal bell on a brass rod under a plaster rose
        medallion(p)
        canopy(p, z0=ROSE_UNDER)
        s0 = -drop + 0.075
        p.add('rod', fb.cylinder((0, 0, 0.5 * (-0.025 + s0 + 0.03)), 0.006, abs(s0 + 0.03 + 0.025), sides=6), brass)
        p.add('gallery', spin([(0.0, s0 + 0.032), (0.022, s0 + 0.032), (0.05, s0 + 0.012), (0.052, s0 - 0.012), (0.0, s0 - 0.012)], sides=10), brass)
        g.add('opal shade', lathe_shell([(0.047, s0 - 0.004), (0.062, s0 - 0.03), (0.097, s0 - 0.10), (0.118, s0 - 0.165), (0.113, s0 - 0.172),
                                         (0.092, s0 - 0.105), (0.057, s0 - 0.034), (0.042, s0 - 0.010)], sides=12), glow)
        g.add('bulb', fb.ellipsoid((0, 0, -drop), (0.03, 0.03, 0.04), u=8, v=4), glow)
    elif kind == 'fringe':                               # the dining room's: a fringed silk shade on a long rod
        medallion(p, 0.19)
        canopy(p, z0=ROSE_UNDER)
        t0 = -drop + 0.13
        p.add('rod', fb.cylinder((0, 0, 0.5 * (-0.025 + t0 + 0.02)), 0.006, abs(t0 + 0.02 + 0.025), sides=6), brass)
        p.add('gallery', spin([(0.0, t0 + 0.022), (0.025, t0 + 0.022), (0.03, t0), (0.0, t0)], sides=10), brass)
        prof = [(0.07, t0 + 0.004), (0.115, t0 - 0.06), (0.21, t0 - 0.19), (0.245, t0 - 0.245), (0.24, t0 - 0.25), (0.205, t0 - 0.195),
                (0.11, t0 - 0.065), (0.066, t0 - 0.002)]
        p.add('silk shade', lathe_shell(prof, sides=14), M('GH_Lampshade'))
        g.add('shade lining', lathe_shell([(0.06, t0 - 0.01), (0.105, t0 - 0.067), (0.20, t0 - 0.197), (0.234, t0 - 0.246), (0.23, t0 - 0.248),
                                           (0.197, t0 - 0.2), (0.1, t0 - 0.072), (0.056, t0 - 0.014)], sides=14), glow)
        bm = bmesh.new()
        n = 28
        ring_t = [bm.verts.new((0.246 * math.cos(2 * math.pi * k / n), 0.246 * math.sin(2 * math.pi * k / n), t0 - 0.243)) for k in range(n)]
        ring_b = [bm.verts.new((0.252 * math.cos(2 * math.pi * k / n), 0.252 * math.sin(2 * math.pi * k / n), t0 - (0.33 if k % 2 else 0.30))) for k in range(n)]
        ring_ti = [bm.verts.new((0.240 * math.cos(2 * math.pi * k / n), 0.240 * math.sin(2 * math.pi * k / n), t0 - 0.243)) for k in range(n)]
        ring_bi = [bm.verts.new((0.246 * math.cos(2 * math.pi * k / n), 0.246 * math.sin(2 * math.pi * k / n), t0 - (0.33 if k % 2 else 0.30))) for k in range(n)]
        for k in range(n):
            j = (k + 1) % n
            bm.faces.new([ring_t[k], ring_t[j], ring_b[j], ring_b[k]])
            bm.faces.new([ring_ti[j], ring_ti[k], ring_bi[k], ring_bi[j]])
            bm.faces.new([ring_b[k], ring_b[j], ring_bi[j], ring_bi[k]])
            bm.faces.new([ring_ti[k], ring_ti[j], ring_t[j], ring_t[k]])
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])
        p.add('fringe', bm, M('GH_Pillow_Mustard'))
        g.add('bulb', fb.ellipsoid((0, 0, -drop), (0.032, 0.032, 0.044), u=8, v=4), glow)
    elif kind == 'flush':                                # the kitchen's and the bath's: an opal dish in a brass ring
        r = 0.15 if lamp_name == 'the kitchen light' else 0.125
        p.add('ring', spin([(0.0, 0.0), (r + 0.012, 0.0), (r + 0.014, -0.02), (r - 0.004, -0.032), (0.0, -0.032)], sides=16), brass)
        g.add('opal dish', spin([(0.0, -0.025), (r - 0.002, -0.025), (r - 0.012, -0.06), (r * 0.6, -0.105), (0.0, -0.118)], sides=16), glow)
        light = Vector((0.0, 0.0, -drop))
    elif kind == 'strip':                                # under the wall cupboards: a slim enamel strip with a diffuser
        L = 0.9
        p.add('housing', fb.rbox(-L / 2, L / 2, -0.03, 0.03, -0.024, 0.0, bevel=0.006), M('GHM_Enamel_Cream'))
        for sx in (-1, 1):
            p.add('end cap', fb.zbox(sx * L / 2 - 0.012, sx * L / 2 + 0.012, -0.031, 0.031, -0.026, -0.001), M('GHM_Enamel_Cream'))
        g.add('diffuser', fb.rbox(-L / 2 + 0.015, L / 2 - 0.015, -0.019, 0.019, -0.034, -0.02, bevel=0.004), glow)
        light = Vector((0.0, 0.0, -drop))
    elif kind == 'globe':                                # the landing's (the scare's light): an opal ball on a short rod
        canopy(p, 0.05)
        c = -drop
        p.add('rod', fb.cylinder((0, 0, 0.5 * (-0.025 + c + 0.13)), 0.006, abs(c + 0.13 + 0.025), sides=6), brass)
        p.add('gallery', spin([(0.0, c + 0.135), (0.02, c + 0.135), (0.045, c + 0.112), (0.046, c + 0.092), (0.0, c + 0.092)], sides=10), brass)
        g.add('opal globe', spin([(0.0, c + 0.095), (0.04, c + 0.098), (0.085, c + 0.065), (0.105, c + 0.0), (0.09, c - 0.06), (0.045, c - 0.097), (0.0, c - 0.105)], sides=12), glow)
    elif kind == 'drum':                                 # her bedroom's: a pleated-look cream shade on a short rod
        canopy(p, 0.05)
        t0 = -drop + 0.11
        p.add('rod', fb.cylinder((0, 0, 0.5 * (-0.025 + t0 + 0.02)), 0.006, abs(t0 + 0.02 + 0.025), sides=6), brass)
        p.add('spider', spin([(0.0, t0 + 0.02), (0.022, t0 + 0.02), (0.026, t0 - 0.004), (0.0, t0 - 0.004)], sides=8), brass)
        prof = [(0.12, t0), (0.19, t0 - 0.21), (0.186, t0 - 0.214), (0.116, t0 - 0.004)]
        p.add('shade', lathe_shell(prof, sides=16), M('GH_Lampshade'))
        for k in range(4):
            a = math.radians(45 + 90 * k)
            p.add('spider arm', fb.strut((math.cos(a) * 0.118, math.sin(a) * 0.118, t0 - 0.002), (0.0, 0.0, t0 + 0.004), 0.003, 0.003, sides=4), brass)
        g.add('shade lining', lathe_shell([(0.114, t0 - 0.006), (0.183, t0 - 0.212), (0.18, t0 - 0.214), (0.111, t0 - 0.008)], sides=16), glow)
        g.add('bulb', fb.ellipsoid((0, 0, -drop), (0.03, 0.03, 0.042), u=8, v=4), glow)
    elif kind == 'bulb':                                 # the box room's: a bare bulb on a flex from a bakelite rose
        p.add('rose', spin([(0.0, 0.0), (0.042, 0.0), (0.04, -0.018), (0.02, -0.03), (0.0, -0.03)], sides=10), M('DC_Ceramic'))
        c = -drop
        p.add('flex', fb.cylinder((0, 0, 0.5 * (-0.028 + c + 0.11)), 0.003, abs(c + 0.11 + 0.028), sides=4), M('GH_Plastic_Dark'))
        p.add('lampholder', spin([(0.0, c + 0.112), (0.012, c + 0.112), (0.018, c + 0.098), (0.018, c + 0.052), (0.0, c + 0.052)], sides=8), M('GH_Plastic_Dark'))
        g.add('bulb', spin([(0.0, c + 0.055), (0.014, c + 0.055), (0.017, c + 0.03), (0.032, c - 0.0), (0.03, c - 0.03), (0.016, c - 0.045), (0.0, c - 0.048)], sides=10), glow)
    elif kind == 'desk':                                 # her desk lamp: a brass banker's lamp with a green glass shade
        p.add('base', fb.rbox(-0.11, 0.11, -0.065, 0.065, 0.0, 0.022, bevel=0.008), brass)
        p.add('base dome', spin([(0.0, 0.02), (0.05, 0.02), (0.04, 0.045), (0.016, 0.06), (0.0, 0.062)], sides=10), brass)
        p.add('stem', fb.cylinder((0, 0.02, 0.17), 0.008, 0.24, sides=6), brass)
        p.add('harp', fb.zbox(-0.115, 0.115, 0.012, 0.028, 0.27, 0.282), brass)
        for sx in (-1, 1):
            p.add('harp arm', fb.zbox(sx * 0.115 - 0.006, sx * 0.115 + 0.006, -0.01, 0.028, 0.27, 0.315), brass)
        cy, cz, r, L = -0.012, 0.29, 0.07, 0.26
        arc = [math.radians(a) for a in (-25, 20, 65, 90, 115, 160, 205)]
        bm = bmesh.new()
        outer0 = [bm.verts.new((-L / 2, cy + r * math.cos(t), cz + r * math.sin(t))) for t in arc]
        outer1 = [bm.verts.new((L / 2, cy + r * math.cos(t), cz + r * math.sin(t))) for t in arc]
        inner0 = [bm.verts.new((-L / 2 + 0.004, cy + (r - 0.004) * math.cos(t), cz + (r - 0.004) * math.sin(t))) for t in arc]
        inner1 = [bm.verts.new((L / 2 - 0.004, cy + (r - 0.004) * math.cos(t), cz + (r - 0.004) * math.sin(t))) for t in arc]
        for k in range(len(arc) - 1):
            bm.faces.new([outer0[k], outer1[k], outer1[k + 1], outer0[k + 1]])
            bm.faces.new([outer0[k], outer0[k + 1], inner0[k + 1], inner0[k]])
            bm.faces.new([outer1[k + 1], outer1[k], inner1[k], inner1[k + 1]])
        for o0, o1, i0, i1 in ((outer0[0], outer1[0], inner0[0], inner1[0]), (outer0[-1], outer1[-1], inner0[-1], inner1[-1])):
            bm.faces.new([o0, i0, i1, o1])
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])
        p.add('green shade', bm, M('GHM_Glass_Green'))
        gb = bmesh.new()
        g0 = [gb.verts.new((-L / 2 + 0.006, cy + (r - 0.006) * math.cos(t), cz + (r - 0.006) * math.sin(t))) for t in arc]
        g1 = [gb.verts.new((L / 2 - 0.006, cy + (r - 0.006) * math.cos(t), cz + (r - 0.006) * math.sin(t))) for t in arc]
        for k in range(len(arc) - 1):
            f = gb.faces.new([g0[k], g0[k + 1], g1[k + 1], g1[k]])
            f.normal_update()
            mid = f.calc_center_median()
            if f.normal.dot(Vector((0.0, cy, cz)) - Vector((0.0, mid.y, mid.z))) < 0:
                f.normal_flip()
        g.add('shade lining', gb, glow)
        g.add('bulb', fb.ellipsoid((0.0, cy, cz - 0.01), (0.07, 0.026, 0.026), u=8, v=4), glow)
        light = Vector((0.0, cy, cz - 0.015))
        lip_y, lip_z = cy + r * math.cos(math.radians(205)), cz + r * math.sin(math.radians(205))     # the shade's front lip
        p.add('chain eye', fb.zbox(0.064, 0.076, lip_y - 0.004, lip_y + 0.008, lip_z - 0.010, lip_z + 0.004), brass)
        p.add('pull chain', fb.cylinder((0.07, lip_y + 0.002, lip_z - 0.045), 0.002, 0.072, sides=4), brass)
        p.add('pull bead', fb.ellipsoid((0.07, lip_y + 0.002, lip_z - 0.086), (0.006, 0.006, 0.008), u=6, v=3), brass)
    root = p.finish()
    for v in g.bm.verts:
        v.co -= light
    attach(g, root, light)
    return root, light, lamp_name


# ============================================================================================ the list
# name: builder returning the finished root object (children attached). export_grace_home_arch.py adds what each piece is.
BUILDERS = {
    'GHM_Stairs': lambda: stairs().finish(),
    'GHM_StairRail': lambda: stair_rail().finish(),
    'GHM_KitchenRun': lambda: build_kitchen_run(),
    'GHM_Kettle': lambda: kettle().finish(),
    'GHM_Island': lambda: island().finish(),
    'GHM_Stool': lambda: stool().finish(),
    'GHM_FrontDoor': lambda: build_front_door(),
    'GHM_BedroomDoors': lambda: build_bedroom_doors(),
    'GHM_Doorway_1.2': lambda: build_doorway('GHM_Doorway_1.2', 1.2, H.DOOR_H1),
    'GHM_Doorway_1.4': lambda: build_doorway('GHM_Doorway_1.4', 1.4, H.DOOR_H0),
    'GHM_PocketDoors': lambda: build_pocket_doors(),
    'GHM_BackDoor': lambda: build_back_door(),
    'GHM_BayWindow_G': lambda: build_bay(0),
    'GHM_BayWindow_U': lambda: build_bay(1),
    'GHM_Sash_1.0': lambda: build_sash('GHM_Sash_1.0', 1.0),
    'GHM_Sash_1.0_Bath': lambda: build_sash('GHM_Sash_1.0_Bath', 1.0, glass='GHM_Glass_Frosted'),
    'GHM_Sash_1.2': lambda: build_sash('GHM_Sash_1.2', 1.2),
    'GHM_Sash_1.2_Kitchen': lambda: build_sash('GHM_Sash_1.2_Kitchen', 1.2, kitchen=True),
    'GHM_Bath': lambda: bath().finish(),
    'GHM_Basin': lambda: basin().finish(),
    'GHM_BathMirror': lambda: bath_mirror().finish(),
    'GHM_WC': lambda: wc().finish(),
    'GHM_Lamp_HallLight': lambda: lamp('GHM_Lamp_HallLight')[0],
    'GHM_Lamp_BackHallLight': lambda: lamp('GHM_Lamp_BackHallLight')[0],
    'GHM_Lamp_DiningLight': lambda: lamp('GHM_Lamp_DiningLight')[0],
    'GHM_Lamp_KitchenLight': lambda: lamp('GHM_Lamp_KitchenLight')[0],
    'GHM_Lamp_UnderCupboards': lambda: lamp('GHM_Lamp_UnderCupboards')[0],
    'GHM_Lamp_LandingLight': lambda: lamp('GHM_Lamp_LandingLight')[0],
    'GHM_Lamp_BedroomLight': lambda: lamp('GHM_Lamp_BedroomLight')[0],
    'GHM_Lamp_DeskLamp': lambda: lamp('GHM_Lamp_DeskLamp')[0],
    'GHM_Lamp_BathLight': lambda: lamp('GHM_Lamp_BathLight')[0],
    'GHM_Lamp_BoxRoomBulb': lambda: lamp('GHM_Lamp_BoxRoomBulb')[0],
}


def empty(name, loc, parent):
    e = bpy.data.objects.new(name, None)
    e.empty_display_size = 0.05
    bpy.context.scene.collection.objects.link(e)
    e.parent = parent
    e.location = Vector(loc)
    return e


def build_kitchen_run():
    root = kitchen_run().finish()
    (mx0, _, mx1, cf_y, _) = H.cupboards[1]
    attach(cups_door(), root, P(mx0 + 0.004, cf_y, CUPBOARD_FROM + 0.006))
    y_mid = 0.5 * (0.02 + cf_y - 0.02 - 0.015)
    for name, fx in (('Cups_A', 0.27), ('Cups_B', 0.73)):
        empty(name, P(mx0 + fx * (mx1 - mx0), y_mid, 1.885), root)
    return root
