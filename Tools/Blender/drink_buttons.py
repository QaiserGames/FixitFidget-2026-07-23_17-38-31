"""
The drinks machine's six buttons and the names under them: v2, 2 Nov 2026 (Round 1, his decision D3). v1 was 26 Oct 2026
(Drink buttons, Builder K); its FBX files stay in the project for Buttons 1.

WHY. His playtest of 1 Nov: "the players don't know what's coffee, and I kind of have to match it based off the logo, which
takes some time" (N025, 05:46); "The logos are very bad" (N082); "Hot chocolate, which one's that? See, I have to really
look" (N139). v1's caps carried the ticket's six cups in relief, but the six cups were six browns in three look-alike pairs,
and the word was left off on a width argument ("Hot Chocolate" at a readable size is twice a cap's width). His pick (D3):
"One picture per drink on the ticket, bubble and cap; its own shape and colour; the word under the cap; bigger ticket icons."

WHAT. In the paddle's own frame, as v1 (the origin the old ceramic paddle's centre, the front -Y, Z up), so Unity parents a cap
under "<Name> ceramic paddle" with no offset and BeveragePaddleMotion presses it as before (the press, the hit box and the
aim's targets don't change):
  * DB2_Cap_<Name>: v1's cap, unchanged in size and place: a 92 x 98 mm block 30 mm proud of the dark backing, its front
    edges rounded 9 mm in two segments, in the drink's own BF_ colour (the machine's: the same material as the tray's chip
    under its nozzle), a cream 72 mm label with a 1.5 mm ink rim;
  * DB2_Picture_<Name>, its child: the drink's picture in relief, built from the SAME pieces the icon sheet draws
    (Tools/UI/drink_pictures.py: the tickets', the speech bubbles' and the machine's line's picture) at 0.54 mm a pixel
    (128 px -> 69 mm), built like an enamel pin: each part's ink is the whole shape standing up to its colour, and the
    colour is the shape inset by the outline, flush on top (5.5 mm proud of the label for the first layer, 0.8 mm more a
    layer), so every outline shows where the icon draws it, even over an earlier piece; one outline round the cream's
    heap; the thin lines (handles, steam, the tea bag's string, the drizzle) as ribbons with round ends; the flat fills (a
    sleeve, a band, the latte's heart) a hair proud of their part. A higher layer stands prouder, so the relief overlaps
    exactly as the drawing paints, and seen from the front its silhouette is the icon's (0.98-1.00 overlap, measured).
And in the machine's own frame (BeverageDispenserV2.fbx: its base the origin, front -Y; Unity puts it under the dispenser's
root turned 180 degrees, as every Blender piece):
  * DB2_NameRail: the names' rail, a cream bar (the machine's own BF_Cream, its ivory header's) from cheek to cheek under the
    six caps, 44 mm tall, its face tipped back 14 degrees toward Ace's eye, standing 3 mm in front of the spouts' bends so
    the nozzles and the cups stay in view, a paper label strip seated in its face. The words themselves are TextMesh Pro,
    put on the strip by the Unity step (so the labs measure them like every word on the screen): Coffee, Tea, Cocoa,
    Espresso, Americano, Latte, each centred under its cap, 28 mm to the em (about 31 px at the close-up and in first
    person at 1080p), ink on paper.
Materials: BF_<Drink> and BF_Cream (the machine's, mapped by name in Unity and never remade there) and the pictures' DB2_<Key>
(Tools/UI/drink_pictures.PALETTE: the Unity step makes them as URP Lit from the manifest), and the names' strip's own
DB2_NameStrip, an unlit cream that shows its colour in any light (2 Nov 2026, fix round 3: STRIP_MATERIAL below says why).
"""
import math
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
UI = os.path.abspath(os.path.join(HERE, '..', 'UI'))
for p in (HERE, UI):
    if p not in sys.path:
        sys.path.insert(0, p)
import bpy  # noqa: E402
import bmesh  # noqa: E402
import fixit_blender as fb  # noqa: E402
import drink_pictures as dp  # noqa: E402

# ----------------------------------------------------------------------------- sizes (metres, the cap's own frame)

DRINKS = list(dp.PADDLE_ORDER)    # the FBX's paddle names, left to right (Cocoa is Hot Chocolate)
PREFIX = 'DB2_'
PITCH = 0.158                     # between paddles, as BeverageStationSetup lays them
PADDLE_Z = 0.469                  # the old paddle's centre over the machine's base (its origin)
PADDLE_Y = -0.149                 # and its y: the backing's front face is 13 mm behind it (y = -0.136)

BACKING_FRONT = 0.013             # the dark backing's front face, in the cap's frame
CAP_W, CAP_H = 0.092, 0.098       # the cap, across and up (the backing is 95 x 106, so a dark 1.5-4 mm rim shows round it; the hit box 93 x 92)
CAP_ZC = -0.005                   # the cap's middle, a little under the old tile's (the backing runs -59..+47 mm)
CAP_BACK = BACKING_FRONT + 0.007  # 7 mm inside the backing (hidden)
CAP_FRONT = -0.017                # 30 mm proud of the backing (the old tile was 26; a 9 mm press is a third of it)
CAP_BEVEL = 0.009
RIM = 0.0375                      # the label's ink rim, half size
LABEL = 0.036                     # the cream label, half size (72 mm)
LABEL_R = 0.009                   # its corner radius
RIM_H, LABEL_H = 0.0010, 0.0015   # proud of the cap, of the rim
PX = 0.00054                      # a picture pixel (the icons are drawn on a 128 grid): 128 px = 69 mm, inside the 72 mm label
PLATE_H, PART_H = 0.0015, 0.0040  # a layer-0 part's colour stands PLATE_H + PART_H proud of the label
STEP = 0.0008                     # each layer stands this much prouder than the one under it
PLATE_UNDER = 0.0002              # a part's ink (its outline, the whole shape) stops this much short of its colour's face
DETAIL_H = 0.0002                 # a flat fill stands this much proud of its part: still under the next layer's ink
STROKE_UNDER = 0.0004             # a stroke of layer L lies this much under layer L's colour: under its ink, over the
                                  # details of layer L-1 (which are STEP - DETAIL_H = 0.6 mm under it)
PART_THICK = 0.0010               # the coloured inset's own thickness, sunk in its ink
SINK = 0.0003                     # every piece sinks this much into what it stands on
PRESS = 0.009                     # the press travel the Unity step gives BeveragePaddleMotion (v1's)

# The names' rail, in the machine's frame (x across, y depth with the front -Y, z up). Measured from BeverageDispenserV2.fbx:
# the cheeks' inner faces at x = +-0.474; the caps' fronts at y = -0.166 and their bottoms at z = 0.415; each spout's bend
# is at most y = -0.2039 for z 0.35-0.36 and -0.2050 below (its nozzle collar -0.2100 for z 0.29-0.32); the cheeks' fronts
# at y = -0.230.
RAIL_X = 0.475                    # half its length: 1 mm into each cheek
RAIL_BACK = -0.2080               # 3 mm clear of the spouts' bends
RAIL_Z0, RAIL_Z1 = 0.356, 0.400   # its bottom (clear of the nozzle collars' tops, 0.32) and top (15 mm under the caps)
RAIL_FRONT0, RAIL_FRONT1 = -0.2290, -0.2180   # the face's bottom and top edges: tipped back 14 degrees toward the eye
RAIL_BEVEL = 0.002
STRIP_INSET = 0.004               # the paper label strip seated in the rail's face: 4 mm in from its top and bottom edges,
STRIP_X = 0.468                   # 7 mm short of each cheek,
STRIP_PROUD = 0.0006              # 0.6 mm proud of the face
WORD_LIFT = 0.0010                # the words stand this far in front of the face (0.4 mm in front of the strip)
WORD_EM = 0.028                   # the words' em as drawn (Baloo 2's own; TextMesh Pro, placed by the Unity step):
                                  # Americano, the widest, is 4.85 em in Baloo 2 Bold, 136 mm of its 150
WORD_SECTION = 0.150              # each word keeps inside its 158 mm section, 8 mm between sections
# How TextMesh Pro lays out the UI font (Assets/Editor/UiFontSteps.cs: Baloo 2 at a 1.12 face scale, with LiberationSans'
# line box, ascent 0.905 and descent -0.212 of TMP's size). The Unity step divides the size by the face scale so the letters
# are WORD_EM as drawn (2 Nov 2026, fix round 2: without it "Americano" ran 152 mm on his Mac); its Center alignment puts
# the baseline (ascent + descent) / 2 of TMP's size under the line's middle. The review renders use both.
UI_FACE_SCALE = 1.12
UI_ASCENT, UI_DESCENT = 0.905, -0.212

# ----------------------------------------------------------------------------- materials

# The machine's own six (BeverageStationSetup's palette: its Color values are what the material shows, as sRGB) and its
# cream, mapped by name in Unity and never remade there. The six are also the tray's chips, and each picture's main fill.
BF_MATERIALS = {
    'BF_Coffee': '#5c331a', 'BF_Tea': '#699445', 'BF_Cocoa': '#994a2b', 'BF_Espresso': '#384545',
    'BF_Americano': '#4d7d8f', 'BF_Latte': '#cf994a', 'BF_Cream': '#decc9e',
}
# The pictures' own colours (drink_pictures.PALETTE), for the Unity step to make as URP Lit (smoothness 0.45, not metallic).
DB2_MATERIALS = {PREFIX + key: (hexstr, why) for key, (hexstr, why) in dp.PALETTE.items()}

# The names' strip: its own material, an UNLIT CREAM, a menu strip under the buttons that shows its colour in any light.
# 2 Nov 2026 (fix round 3; his Mac, the drink buttons lab at 9:16 on Day 1): the strip was the caps' label paper (DB2_Paper)
# and photographed #7E828B, a bluish mid-grey, in both views: the machine's face gets the morning's cool ambient and little
# of the lamps (the white marble counter photographed #7A838C in the same frame), so the ink read 4.3-4.5:1 against the
# 4.5:1 rule. No lighter paper is light enough (#F7F3EE is 93 % of white already) and no tilt finds more light (the
# counter's top, facing straight up, is no brighter). The first answer, a glow (URP Lit's emission) on the paper, didn't
# survive Unity: at 01:48 the material came back from its import with its _EMISSION keyword off. So the strip is URP UNLIT:
# its colour is STRIP_CREAM whatever the light, and needs no keyword. The cream: a warm paper half as bright as white
# (linear luminance 0.49), so the ink (#1F1B17) on it reads 8.8:1 as it is and 8.1:1 through the sample scene's
# post-processing (+0.2 EV, Neutral tonemapping), in the morning and at the evening alike; the morning's lit glow
# photographed about the same (#BDB6AC in the calibrated preview); and half of white doesn't glare in the dark café.
STRIP_MATERIAL = PREFIX + 'NameStrip'
STRIP_CREAM = '#c2b9a7'           # the unlit strip's colour


def unlit_material(name, hexstr):
    """A surface that shows its colour whatever the light, as URP Unlit does in Unity: to the camera an emission of its own
    linear colour (strength 1, so a render shows exactly the colour); to every other ray a plain diffuse of that colour,
    so it lights nothing around it (Unity's Unlit lights nothing either)."""
    m = bpy.data.materials.get(name) or bpy.data.materials.new(name)
    try:
        m.use_nodes = True          # deprecated in 5.x (always on); harmless where it still exists
    except Exception:
        pass
    nt = m.node_tree
    for n in list(nt.nodes):
        nt.nodes.remove(n)
    col = (*fb.rgb(hexstr), 1.0)
    out = nt.nodes.new('ShaderNodeOutputMaterial')
    emit = nt.nodes.new('ShaderNodeEmission')
    emit.inputs['Color'].default_value = col
    emit.inputs['Strength'].default_value = 1.0
    diffuse = nt.nodes.new('ShaderNodeBsdfDiffuse')
    diffuse.inputs['Color'].default_value = col
    path = nt.nodes.new('ShaderNodeLightPath')
    mix = nt.nodes.new('ShaderNodeMixShader')
    nt.links.new(path.outputs['Is Camera Ray'], mix.inputs['Fac'])
    nt.links.new(diffuse.outputs['BSDF'], mix.inputs[1])
    nt.links.new(emit.outputs['Emission'], mix.inputs[2])
    nt.links.new(mix.outputs['Shader'], out.inputs['Surface'])
    m.diffuse_color = col
    m['hex'] = hexstr
    m['unlit'] = True
    return m


def materials():
    mats = {}
    for name, hexstr in BF_MATERIALS.items():
        mats[name] = fb.material(name, hexstr, rough=0.55)
    for name, (hexstr, _why) in DB2_MATERIALS.items():
        mats[name] = fb.material(name, hexstr, rough=0.6)
    mats[STRIP_MATERIAL] = unlit_material(STRIP_MATERIAL, STRIP_CREAM)
    return mats


# ----------------------------------------------------------------------------- 2D to the cap


def to_cap(pts):
    """Icon pixels (y down, the picture's centre at 64,64) -> the cap's (x, z), centred on the label."""
    return [((px - 64.0) * PX, CAP_ZC - (py - 64.0) * PX) for px, py in pts]


def prism(points_xz, y_front, y_back):
    """A flat shape (x, z) as a solid from y_front to y_back (the front is the more negative y)."""
    pts = dp.dedupe(list(points_xz))
    bm = bmesh.new()
    front = [bm.verts.new((x, y_front, z)) for x, z in pts]
    back = [bm.verts.new((x, y_back, z)) for x, z in pts]
    faces = [bm.faces.new(front), bm.faces.new(list(reversed(back)))]
    n = len(pts)
    for i in range(n):
        j = (i + 1) % n
        bm.faces.new([front[i], front[j], back[j], back[i]])
    big = [f for f in faces if len(f.verts) > 4]
    if big:
        bmesh.ops.triangulate(bm, faces=big)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])
    return bm


def ribbon(points_xz, width, y_front, y_back, closed=False):
    """A strip of that width along a polyline (x, z), as a solid from y_front to y_back."""
    n = len(points_xz)
    half = width / 2.0
    left, right = [], []
    for i, (x, z) in enumerate(points_xz):
        a = points_xz[i - 1] if closed else points_xz[max(i - 1, 0)]
        b = points_xz[(i + 1) % n] if closed else points_xz[min(i + 1, n - 1)]
        tx, tz = b[0] - a[0], b[1] - a[1]
        L = math.hypot(tx, tz) or 1.0
        nx, nz = -tz / L, tx / L
        left.append((x + nx * half, z + nz * half))
        right.append((x - nx * half, z - nz * half))
    bm = bmesh.new()
    lf = [bm.verts.new((x, y_front, z)) for x, z in left]
    rf = [bm.verts.new((x, y_front, z)) for x, z in right]
    lb = [bm.verts.new((x, y_back, z)) for x, z in left]
    rb = [bm.verts.new((x, y_back, z)) for x, z in right]
    for i in (range(n) if closed else range(n - 1)):
        j = (i + 1) % n
        bm.faces.new([lf[i], rf[i], rf[j], lf[j]])
        bm.faces.new([lb[j], rb[j], rb[i], lb[i]])
        bm.faces.new([lf[j], lb[j], lb[i], lf[i]])
        bm.faces.new([rf[i], rb[i], rb[j], rf[j]])
    if not closed:
        bm.faces.new([lf[0], lb[0], rb[0], rf[0]])
        bm.faces.new([rf[-1], rb[-1], lb[-1], lf[-1]])
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])
    return bm


def dot(x, z, r, y_front, y_back, sides=12):
    """A round pen's dot (a stroke's end or a sharp turn), as the 2D drawing puts one at every point."""
    pts = [(x + r * math.cos(2 * math.pi * k / sides), z + r * math.sin(2 * math.pi * k / sides)) for k in range(sides)]
    return prism(pts, y_front, y_back)


def turns(line, closed):
    """The points of a polyline that need a round dot to match the 2D pen: an open line's two ends, and any point where
    it turns by more than 30 degrees."""
    out = []
    n = len(line)
    for i in range(n):
        if not closed and (i == 0 or i == n - 1):
            out.append(line[i])
            continue
        a, b, c = line[i - 1], line[i], line[(i + 1) % n]
        u = (b[0] - a[0], b[1] - a[1])
        v = (c[0] - b[0], c[1] - b[1])
        lu, lv = math.hypot(*u), math.hypot(*v)
        if lu < 1e-9 or lv < 1e-9:
            continue
        cosang = (u[0] * v[0] + u[1] * v[1]) / (lu * lv)
        if cosang < math.cos(math.radians(30)):
            out.append(b)
    return out


# ----------------------------------------------------------------------------- building


def build_cap(name, mats, collection=None):
    """v1's cap with its label: one object, DB2_Cap_<Name>."""
    p = fb.Prop(PREFIX + 'Cap_' + name, floor=False)
    x0, x1 = -CAP_W / 2, CAP_W / 2
    z0, z1 = CAP_ZC - CAP_H / 2, CAP_ZC + CAP_H / 2
    p.add('cap', fb.rbox(x0, x1, CAP_FRONT, CAP_BACK, z0, z1, bevel=CAP_BEVEL, segments=2), mats['BF_' + name])
    rim = to_cap(dp.rrect(64 - RIM / PX, 64 - RIM / PX, 64 + RIM / PX, 64 + RIM / PX, (LABEL_R + RIM - LABEL) / PX, 5))
    p.add('rim', prism(rim, CAP_FRONT - RIM_H, CAP_FRONT + SINK), mats[PREFIX + 'Ink'])
    label = to_cap(dp.rrect(64 - LABEL / PX, 64 - LABEL / PX, 64 + LABEL / PX, 64 + LABEL / PX, LABEL_R / PX, 5))
    p.add('label', prism(label, CAP_FRONT - RIM_H - LABEL_H, CAP_FRONT - RIM_H + SINK), mats[PREFIX + 'Paper'])
    ob = p.finish(collection)
    return ob, p


LABEL_FRONT = CAP_FRONT - RIM_H - LABEL_H      # the label's face, where the picture stands


def part_front(layer):
    """The front of a coloured part of this layer (its plate's front is PART_H behind it)."""
    return LABEL_FRONT - PLATE_H - layer * STEP - PART_H


def build_picture(name, mats, collection=None):
    """The drink's picture in relief: one object, DB2_Picture_<Name>, standing on the label (see the header)."""
    kind = dp.KIND_OF_PADDLE[name]
    p = fb.Prop(PREFIX + 'Picture_' + name, floor=False)
    ink = mats[PREFIX + 'Ink']
    for piece in dp.pieces(kind):
        what = piece[0]
        if what in ('part', 'union'):
            # Like an enamel pin: the ink is the whole shape, standing up to just under the colour's face, and the colour is
            # the shape inset by the outline, flush on top of it. So the outline shows wherever the icon draws it, even over
            # an earlier layer (the espresso's cup on its saucer), and a union's inner seams are covered by its colour.
            _, shapes, colour, layer = piece
            shapes = shapes if what == 'union' else [shapes]
            front = part_front(layer)
            for shape in shapes:
                p.add('plate', prism(to_cap(shape.points()), front + PLATE_UNDER, LABEL_FRONT + SINK), ink)
            for shape in shapes:
                p.add('part', prism(to_cap(shape.inset(dp.OUTLINE).points()), front, front + PART_THICK), mats[PREFIX + colour])
        elif what == 'detail':
            _, shape, colour, layer = piece
            front = part_front(layer)
            p.add('detail', prism(to_cap(shape.points()), front - DETAIL_H, front + SINK), mats[PREFIX + colour])
        elif what == 'stroke':
            _, line, width, closed, colour, layer = piece
            front = part_front(layer) + STROKE_UNDER
            back = LABEL_FRONT + SINK
            mat = mats[PREFIX + colour]
            p.add('stroke', ribbon(to_cap(line), width * PX, front, back, closed=closed), mat)
            for x, y in turns(line, closed):
                (cx, cz), = to_cap([(x, y)])
                p.add('pen', dot(cx, cz, width * PX / 2.0, front, back), mat)
        else:
            raise ValueError(what)
    ob = p.finish(collection)
    return ob, p


def rail_profile():
    """The rail's section in the machine's (y, z): back-bottom, front-bottom, front-top, back-top."""
    return [(RAIL_BACK, RAIL_Z0), (RAIL_FRONT0, RAIL_Z0), (RAIL_FRONT1, RAIL_Z1), (RAIL_BACK, RAIL_Z1)]


def build_rail(mats, collection=None):
    """The names' rail (DB2_NameRail): the profile swept from cheek to cheek, its face's two long edges rounded 2 mm (one
    segment, the house rule), in the machine's own frame (its origin the machine's base)."""
    p = fb.Prop(PREFIX + 'NameRail', floor=False)
    bm = bmesh.new()
    prof = rail_profile()
    left = [bm.verts.new((-RAIL_X, y, z)) for y, z in prof]
    right = [bm.verts.new((RAIL_X, y, z)) for y, z in prof]
    bm.faces.new(list(reversed(left)))
    bm.faces.new(right)
    n = len(prof)
    for i in range(n):
        j = (i + 1) % n
        bm.faces.new([left[i], left[j], right[j], right[i]])
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])
    long_front = []
    for e in bm.edges:
        a, b = e.verts
        if abs(a.co.x - b.co.x) < 0.5:
            continue                                   # an end's edge
        if any(abs(a.co.y - fy) < 1e-6 and abs(a.co.z - fz) < 1e-6 for fy, fz in ((RAIL_FRONT0, RAIL_Z0), (RAIL_FRONT1, RAIL_Z1))):
            long_front.append(e)
    bmesh.ops.bevel(bm, geom=long_front, offset=RAIL_BEVEL, segments=1, affect='EDGES', profile=0.5)
    p.add('rail', bm, mats['BF_Cream'])
    # The paper label strip the names are printed on, seated in the face: paper white, so ink on it keeps its contrast in
    # the café's dimmer corners (ink on the lit cream alone falls under 4.5:1 below about 60 % light; on paper, 5:1), and
    # since 2 Nov (fix round 3) its own material, an unlit cream (STRIP_MATERIAL): the morning light alone left it 4.3:1.
    (y0, z0), (y1, z1) = (RAIL_FRONT0, RAIL_Z0), (RAIL_FRONT1, RAIL_Z1)
    length = math.hypot(y1 - y0, z1 - z0)
    dy, dz = (y1 - y0) / length, (z1 - z0) / length          # up the face
    ny, nz = -dz, dy                                          # its normal, toward the front (-y) and a little up

    def on_face(t, h):
        return (y0 + dy * t + ny * h, z0 + dz * t + nz * h)

    quad = [on_face(STRIP_INSET, -SINK), on_face(STRIP_INSET, STRIP_PROUD), on_face(length - STRIP_INSET, STRIP_PROUD),
            on_face(length - STRIP_INSET, -SINK)]
    strip = bmesh.new()
    sl = [strip.verts.new((-STRIP_X, y, z)) for y, z in quad]
    sr = [strip.verts.new((STRIP_X, y, z)) for y, z in quad]
    strip.faces.new(list(reversed(sl)))
    strip.faces.new(sr)
    for i in range(4):
        j = (i + 1) % 4
        strip.faces.new([sl[i], sl[j], sr[j], sr[i]])
    bmesh.ops.recalc_face_normals(strip, faces=strip.faces[:])
    p.add('label strip', strip, mats[STRIP_MATERIAL])
    ob = p.finish(collection)
    return ob, p


def rail_face():
    """The rail's face for the words, in the machine's (y, z): its middle, its tilt (degrees, the top tipped back from the
    eye) and its slope length."""
    (y0, z0), (y1, z1) = (RAIL_FRONT0, RAIL_Z0), (RAIL_FRONT1, RAIL_Z1)
    tilt = math.degrees(math.atan2(y1 - y0, z1 - z0))
    return {'mid': ((y0 + y1) / 2.0, (z0 + z1) / 2.0), 'tilt': tilt, 'length': math.hypot(y1 - y0, z1 - z0)}


def build_all(collection=None):
    mats = materials()
    results = []
    for name in DRINKS:
        cap, cap_prop = build_cap(name, mats, collection)
        pic, pic_prop = build_picture(name, mats, collection)
        pic.parent = cap
        for ob, prop in ((cap, cap_prop), (pic, pic_prop)):
            results.append(entry(name, ob, prop))
    rail, rail_prop = build_rail(mats, collection)
    results.append(entry('Rail', rail, rail_prop))
    return results


def entry(name, ob, prop):
    n_islands, floating = fb.audit(ob)
    st = fb.stats(ob)
    return {'name': name, 'object': ob, 'prop': prop, 'islands': n_islands, 'floating': floating,
            'tris': st['tris'], 'size': st['size'], 'min': st['min'], 'max': st['max'],
            'materials': st['materials'], 'turned': ob.get('fixit_shells_turned', 0)}


def machine_place(index):
    """Where button `index` (0 Coffee .. 5 Latte) sits in the machine's frame (BeverageDispenserV2.fbx, Blender axes)."""
    return ((index - 2.5) * PITCH, PADDLE_Y, PADDLE_Z)
