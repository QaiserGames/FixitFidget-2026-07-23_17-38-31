# One source for Grace's new house: the plan page's SVG (plan_svg.py) and the game's data (make_plan_cs.py writes
# Assets/Scripts/GraceHomePlan.cs, read by the block-out, the build and her ways) are both made from this. Change it here, then run
# walks.py, make_plan_cs.py and the rules (dotnet run --project Tools/claude/grace_house/rules -c Release).
# Plan coordinates in metres: x east (0 at the west wall), y toward the street (0 at the back wall, 14 at the street wall).
W, D = 8.0, 14.0
HALL = 2.45            # the hall wall's centre line
STAIR = 1.1            # the stairs' width (x 0 to 1.1)
CEIL0, SLAB, CEIL1 = 3.0, 0.2, 2.8
UP = CEIL0 + SLAB      # upstairs floor level, 3.2 m
WALL_T = 0.12          # interior walls
EXT_T = 0.2            # exterior walls, outside the 8 x 14 footprint
DOOR_H0, DOOR_H1 = 2.4, 2.3

# Walls: (storey, axis, at, from, to, [(gap_from, gap_to, kind)]) kind: door (a doorway: frame and header at DOOR_H, no leaf:
# open houses), pocket (2.4 m pocket doors slid into the wall), bedroom (a pair of leaves she shuts at bedtime and that creak at a
# walk), front (her street door: the fade to and from the street), back (her back door), window (sill 0.9, head 2.4), open (full
# height, no header)
walls = [
    # ground floor
    (0, 'y', 0.0, 0.0, W, [(0.45, 1.55, 'back'), (3.1, 4.3, 'window')], 'ext'),  # back wall: the back door, the window over the sink
    (0, 'y', D, 0.0, W, [(0.45, 1.75, 'front'), (4.0, 7.0, 'window')], 'ext'), # street wall: front door, bay window
    (0, 'x', 0.0, 0.0, D, [], 'ext'),
    (0, 'x', W, 0.0, D, [], 'ext'),
    (0, 'x', HALL, 0.0, D, [(1.0, 2.4, 'door'), (6.0, 7.4, 'door'), (11.3, 12.7, 'door')], 'int'),
    (0, 'y', 9.0, HALL, W, [(3.6, 6.0, 'pocket')], 'int'),                       # pocket doors, front room to dining room
    (0, 'y', 4.5, HALL, W, [(2.9, 4.3, 'door')], 'int'),                         # dining room to kitchen
    # upstairs
    (1, 'y', 0.0, 0.0, W, [(0.7, 1.7, 'window'), (3.0, 4.0, 'window'), (6.2, 7.4, 'window')], 'ext'),  # back: the landing's, the bath's, the box room's
    (1, 'y', D, 0.0, W, [(4.0, 7.0, 'window')], 'ext'),
    (1, 'x', 0.0, 0.0, D, [], 'ext'),
    (1, 'x', W, 0.0, D, [], 'ext'),
    (1, 'x', HALL, 0.0, 10.9, [(1.3, 2.5, 'door'), (6.2, 7.4, 'door'), (9.4, 10.6, 'bedroom')], 'int'),
    (1, 'y', 10.9, 0.0, HALL, [], 'int'),                                        # the landing's end; the alcove beyond is the bedroom's
    (1, 'y', 9.0, HALL, W, [(6.5, 7.7, 'bedroom')], 'int'),                      # bedroom to photo room
    (1, 'y', 4.5, HALL, W, [(3.5, 4.7, 'door'), (5.7, 6.9, 'door')], 'int'),     # photo room to bath, photo room to box room
    (1, 'x', 5.0, 0.0, 4.5, [(1.7, 2.9, 'door')], 'int'),                        # bath to box room
]

# Furniture: (storey, name, x0, y0, x1, y1, height, kind) kind: cover (0.9-1 m, hides a crouched Ace), tall (blocks her view),
# seat (hers), furn (low or in the way), mark (the thing Ace comes for), tv
furniture = [
    # front room: her armchair by the bay, angled at the TV (GH_Armchair); the TV her old wooden set (GH_TV) on its cabinet
    # (GH_TVCabinet) in the corner; the sofa's back is cover; the bookcase is tall
    (0, 'TV cabinet', 7.46, 10.98, 7.95, 12.03, 0.5, 'furn'),
    (0, 'TV', 7.42, 11.2, 7.95, 11.82, 1.31, 'tv'),
    (0, 'her armchair', 6.0, 12.6, 6.9, 13.5, 1.02, 'seat'),
    (0, 'the sofa', 3.75, 10.4, 4.65, 12.6, 0.95, 'cover'),
    (0, 'coffee table', 5.0, 11.0, 5.55, 11.95, 0.42, 'furn'),
    (0, 'bookcase', 6.3, 9.1, 7.85, 9.5, 2.0, 'tall'),
    # dining room: a table for six (2.0 x 1.0), its chairs, two of her sideboards end to end along the wall (cover)
    (0, 'dining table', 4.3, 5.9, 6.3, 6.9, 0.75, 'furn'),
    (0, 'chair', 4.5, 5.35, 4.95, 5.8, 0.95, 'furn'), (0, 'chair', 5.08, 5.35, 5.53, 5.8, 0.95, 'furn'), (0, 'chair', 5.66, 5.35, 6.11, 5.8, 0.95, 'furn'),
    (0, 'chair', 4.5, 7.0, 4.95, 7.45, 0.95, 'furn'), (0, 'chair', 5.08, 7.0, 5.53, 7.45, 0.95, 'furn'), (0, 'chair', 5.66, 7.0, 6.11, 7.45, 0.95, 'furn'),
    (0, 'sideboard', 7.44, 5.31, 7.95, 8.09, 0.87, 'cover'),
    # kitchen: the counter along the back wall (the sink under the window, the cooker with her kettle on it), the fridge
    # (GH_Fridge), the island (cover) and its stools
    (0, 'counter', 2.55, 0.1, 7.3, 0.7, 0.92, 'furn'),
    (0, 'fridge', 7.33, 0.12, 7.95, 0.81, 1.62, 'tall'),
    (0, 'the island', 4.2, 2.2, 6.4, 3.2, 0.95, 'cover'),
    (0, 'stool', 4.55, 3.4, 4.9, 3.75, 0.65, 'furn'), (0, 'stool', 5.15, 3.4, 5.5, 3.75, 0.65, 'furn'), (0, 'stool', 5.75, 3.4, 6.1, 3.75, 0.65, 'furn'),
    # hall: her coat stand by the front door
    (0, 'coat stand', 2.0, 13.45, 2.35, 13.8, 1.8, 'furn'),
    # the pocket doors between her front room and her dining room: their leaves stand 0.3 m out of the wall at each end of the
    # opening (the art: "0.3 m of each showing"), so the clear way through is x 3.9 to 5.7, not the wall's 3.6 to 6.0. Solid, and
    # nobody's way: listed here so the build, her ways and Ace's all take them the same (the QA read of 16 Nov, m5: Ace walked
    # through them). The build makes no art for them: they are the doors' own leaves.
    (0, 'pocket door leaf', 3.6, 9.0 - WALL_T / 2, 3.9, 9.0 + WALL_T / 2, 2.4, 'furn'),
    (0, 'pocket door leaf', 5.7, 9.0 - WALL_T / 2, 6.0, 9.0 + WALL_T / 2, 2.4, 'furn'),
    # upstairs: her bedroom. The bed's head against the back wall between her two doors (her pillow 2.4 m from each: a door
    # opened at a walk wakes her, sneaking doesn't); a chest at its foot; her bedside tables; two of her wardrobes in the
    # alcove over the hall; her dressing table (GH_DressingTable, its top at 0.76: not cover); an armchair by the bay (cover).
    # She sleeps on the side she gets in at (the 'bed' station, the landing door's side), her lamp on that side's table (16 Nov:
    # the art drew her on one pillow, and a lamp is switched off from the side its owner sleeps on); the other side is kept made.
    (1, 'bed', 4.0, 9.18, 5.6, 11.18, 0.55, 'furn'),
    (1, 'headboard', 4.0, 9.06, 5.6, 9.18, 1.1, 'furn'),
    (1, 'her bedside table', 3.45, 9.08, 3.9, 9.53, 0.6, 'furn'),
    (1, 'bedside table', 5.7, 9.08, 6.15, 9.53, 0.6, 'furn'),
    (1, 'blanket chest', 4.2, 11.25, 5.4, 11.7, 0.5, 'furn'),
    (1, 'wardrobe', 0.15, 11.5, 0.79, 13.48, 1.98, 'tall'),
    (1, 'dressing table', 7.4, 11.2, 7.95, 12.3, 0.76, 'furn'),
    (1, 'bedroom armchair', 6.9, 12.7, 7.75, 13.6, 1.02, 'cover'),
    # photo room: her bureau under her photos (cover), her reading chair. The bureau stands open (her letters on its fall): its
    # body is 0.5 m deep against the wall, and the fall and its two lopers reach 0.26 m further into the room, so its footprint
    # is 0.76 m deep (the art, GHM_Bureau, is placed by its body: the build keeps its back to the wall).
    (1, 'bureau', 7.19, 5.5, 7.95, 6.7, 1.0, 'cover'),
    (1, 'reading chair', 2.7, 7.9, 3.6, 8.8, 1.02, 'furn'),
    # bath: the bath, the basin, the WC
    (1, 'bath', 2.6, 0.2, 4.2, 0.95, 0.6, 'furn'),
    (1, 'basin', 4.3, 0.15, 4.85, 0.6, 0.85, 'furn'),
    (1, 'WC', 2.65, 3.8, 3.05, 4.44, 0.75, 'furn'),   # its back on the photo room's wall (its high cistern there), left of the doorway
    # box room: her boxes (GH_BoxStack is 1.15 tall: cover and more)
    (1, 'boxes', 5.3, 0.2, 6.5, 1.4, 0.9, 'cover'),
    (1, 'boxes', 6.7, 0.2, 7.85, 1.0, 1.15, 'cover'),
    (1, 'boxes', 7.0, 3.0, 7.85, 3.9, 0.9, 'cover'),
]
# The wall cupboards over the counter (1.5 to 2.3 m), the cups' one marked.
cupboards = [(5.1, 0.1, 5.8, 0.45), (5.8, 0.1, 6.5, 0.45, 'cups'), (6.5, 0.1, 7.2, 0.45)]  # three 0.7 m doors past the cooker; the cups behind the middle one
photos = [(7.95, 4.96 + i * 0.53, 7.98, 5.36 + i * 0.53) for i in range(7)]  # her photo wall: the photo room's east wall, over her desk

# The stairs: first flight from y 10.5 (at the hall) up to the half landing (y 8.5 to 7.5, at 1.6 m), second flight to y 5.25 (3.2 m)
stairs_first = [(10.5 - 0.25 * (i + 1), 10.5 - 0.25 * i, (i + 1) * 0.2) for i in range(8)]
half_landing = (7.5, 8.5, 1.6)
stairs_second = [(7.5 - 0.25 * (j + 1), 7.5 - 0.25 * j, 1.6 + (j + 1) * 1.6 / 9) for j in range(9)]
void = (0.0, 5.25, STAIR, 10.5)      # the stairwell, open upstairs

# Her spots: (storey, name, x, y, facing degrees (0 east, 90 toward the street), cone half-angle, reach)
# The times are when she is there on a usual night as she walks it (GraceNight.Walk): up at 11:35 and at the kettle by 11:49,
# at her window 12:04 to 12:14, up to bed at 12:50 and in it by 1:18. The scare: two treads down her upper flight from the top
# (z 2.84), looking down her stairs at her front door.
her = [
    (0, '11:00 her armchair', 6.45, 13.05, -47, 50, 7.0),
    (0, '11:49 the kettle', 4.7, 1.15, -90, 55, 7.0),
    (0, '12:04 her window', 5.5, 13.55, 90, 55, 3.2),
    (0, 'the scare', 0.55, 5.75, 90, 14, 7.0),
    (1, '1:18 bed, her lamp on', 4.8, 9.6, 90, 80, 7.0),
]
# Ace's ways round (each kept 0.6 m clear on both sides: the block-out checks it)
routes = [
    (0, 'the hall to the cups', [(1.1, 14.6), (1.1, 13.4), (1.75, 12.8), (1.75, 1.7), (3.0, 1.7), (5.4, 1.35)]),
    (0, 'the front room loop', [(1.75, 12.0), (3.12, 12.0), (3.12, 9.7), (4.8, 9.7), (4.8, 8.3), (3.2, 8.3), (3.2, 6.7), (1.75, 6.7)]),
    (0, 'the kitchen loop', [(1.75, 6.7), (3.2, 6.7), (3.6, 5.4), (3.6, 4.5), (3.4, 2.6), (3.0, 1.7), (1.75, 1.7)]),
    (1, 'the bedroom loop', [(1.75, 9.6), (1.75, 10.0), (3.0, 10.0), (3.3, 12.3), (6.3, 12.3), (6.95, 10.5), (7.1, 9.0), (6.8, 7.6), (2.45, 6.8), (1.75, 6.8)]),
    (1, 'the back loop', [(1.75, 6.0), (1.75, 1.9), (3.4, 1.9), (4.1, 3.4), (4.1, 5.2), (6.3, 5.2), (6.3, 3.6), (5.5, 2.3), (4.3, 2.3)]),
]
rooms = [  # (storey, name, x0, y0, x1, y1)
    (0, 'FRONT ROOM', HALL, 9.0, W, D), (0, 'DINING ROOM', HALL, 4.5, W, 9.0), (0, 'KITCHEN', HALL, 0.0, W, 4.5), (0, 'HALL', 0.0, 0.0, HALL, D),
    (1, 'HER BEDROOM', HALL, 9.0, W, D), (1, 'PHOTO ROOM', HALL, 4.5, W, 9.0), (1, 'BATH', HALL, 0.0, 5.0, 4.5), (1, 'BOX ROOM', 5.0, 0.0, W, 4.5),
    (1, 'LANDING', 0.0, 0.0, HALL, 10.9),
]
# More of a room than its label's rectangle: her bedroom's alcove over the front of the hall (the wardrobe's).
room_parts = [(1, 'HER BEDROOM', 0.0, 10.9, HALL, D)]
# Where her walks start and end (standing, clear of the furniture: the block-out sweeps her body along them).
# 'sink': under the kitchen window, where her glass of water is drawn. 'inside the front door': where she stands once home on
# a Thursday (her street door leads here by the night's blink, as it does for Ace); 'front door' is her stoop, in the street.
stations = {'armchair': (0, 6.45, 12.2), 'kettle': (0, 4.7, 1.15), 'sink': (0, 3.7, 1.15), 'window': (0, 5.5, 13.55), 'bed': (1, 3.6, 10.4),
            'front door': (0, 1.1, 14.35), 'inside the front door': (0, 1.1, 13.6), 'stair foot': (0, 0.55, 10.9), 'stair top': (1, 0.55, 5.0)}

# Her lamps and the house's lights: (storey, name, x, y, height above that floor, kind, room). kind: standard (her lamp by the
# armchair), tv (the screen's glow), pendant, ceiling, strip (under the kitchen's cupboards), landing (the scare's light),
# bedside (her lamp in bed), desk. Which are on at night is her routine's business (GraceAtHome); these are where they hang.
lamps = [
    (0, 'her standard lamp', 7.45, 13.55, 1.55, 'standard', 'FRONT ROOM'),
    (0, 'the TV', 7.25, 11.5, 1.0, 'tv', 'FRONT ROOM'),   # its glow: a hand's width in front of the screen (the set faces west), not inside the set
    (0, 'the hall light', 1.75, 12.4, 2.65, 'pendant', 'HALL'),
    (0, 'the back hall light', 1.75, 2.6, 2.65, 'pendant', 'HALL'),
    (0, 'the dining room light', 5.3, 6.4, 2.25, 'pendant', 'DINING ROOM'),
    (0, 'the kitchen light', 5.0, 2.4, 2.95, 'ceiling', 'KITCHEN'),
    (0, 'under the cupboards', 6.15, 0.4, 1.47, 'strip', 'KITCHEN'),
    (1, 'the landing light', 1.2, 4.6, 2.55, 'landing', 'LANDING'),
    (1, 'her bedside lamp', 3.67, 9.3, 0.95, 'bedside', 'HER BEDROOM'),   # on her side's table (the landing door's side)
    (1, 'the bedroom light', 5.2, 11.6, 2.55, 'pendant', 'HER BEDROOM'),
    (1, 'her desk lamp', 7.7, 6.45, 1.35, 'desk', 'PHOTO ROOM'),
    (1, 'the bath light', 3.7, 2.2, 2.75, 'ceiling', 'BATH'),
    (1, 'the box room bulb', 6.5, 2.2, 2.45, 'ceiling', 'BOX ROOM'),
]
# Each room's floor and walls (art keys the kit pass maps to materials): an old San Francisco house, kept up, one colour a room.
finishes = {
    'HALL': ('boards', 'cream'), 'FRONT ROOM': ('boards', 'sage paper'), 'DINING ROOM': ('boards', 'oxblood paper'),
    'KITCHEN': ('check tiles', 'butter'), 'LANDING': ('boards', 'cream'), 'HER BEDROOM': ('carpet', 'blue paper'),
    'PHOTO ROOM': ('boards', 'ochre'), 'BATH': ('white tiles', 'mint tiles'), 'BOX ROOM': ('bare boards', 'grey'),
}

