# One source for Grace's new house: the plan page's SVG (plan_svg.py) and the Unity block-out's data (make_plan_cs.py writes
# Assets/Editor/GraceHousePlan.cs) are both made from this. Change it here, then run make_plan_cs.py.
# Plan coordinates in metres: x east (0 at the west wall), y toward the street (0 at the back wall, 14 at the street wall).
W, D = 8.0, 14.0
HALL = 2.45            # the hall wall's centre line
STAIR = 1.1            # the stairs' width (x 0 to 1.1)
CEIL0, SLAB, CEIL1 = 3.0, 0.2, 2.8
UP = CEIL0 + SLAB      # upstairs floor level, 3.2 m
WALL_T = 0.12          # interior walls
EXT_T = 0.2            # exterior walls, outside the 8 x 14 footprint
DOOR_H0, DOOR_H1 = 2.4, 2.3

# Walls: (storey, axis, at, from, to, [(gap_from, gap_to, kind)]) kind: door (to DOOR_H), window (sill 0.9, head 2.4), open (full height)
walls = [
    # ground floor
    (0, 'y', 0.0, 0.0, W, [(0.45, 1.55, 'door')], 'ext'),                       # back wall, the back door
    (0, 'y', D, 0.0, W, [(0.45, 1.75, 'door'), (4.0, 7.0, 'window')], 'ext'),  # street wall: front door, bay window
    (0, 'x', 0.0, 0.0, D, [], 'ext'),
    (0, 'x', W, 0.0, D, [], 'ext'),
    (0, 'x', HALL, 0.0, D, [(1.0, 2.4, 'door'), (6.0, 7.4, 'door'), (11.3, 12.7, 'door')], 'int'),
    (0, 'y', 9.0, HALL, W, [(3.6, 6.0, 'door')], 'int'),                         # pocket doors, front room to dining room
    (0, 'y', 4.5, HALL, W, [(2.9, 4.3, 'door')], 'int'),                         # dining room to kitchen
    # upstairs
    (1, 'y', 0.0, 0.0, W, [], 'ext'),
    (1, 'y', D, 0.0, W, [(4.0, 7.0, 'window')], 'ext'),
    (1, 'x', 0.0, 0.0, D, [], 'ext'),
    (1, 'x', W, 0.0, D, [], 'ext'),
    (1, 'x', HALL, 0.0, 10.9, [(1.3, 2.5, 'door'), (6.2, 7.4, 'door'), (9.4, 10.6, 'door')], 'int'),
    (1, 'y', 10.9, 0.0, HALL, [], 'int'),                                        # the landing's end; the alcove beyond is the bedroom's
    (1, 'y', 9.0, HALL, W, [(6.5, 7.7, 'door')], 'int'),                         # bedroom to photo room
    (1, 'y', 4.5, HALL, W, [(3.5, 4.7, 'door'), (5.7, 6.9, 'door')], 'int'),     # photo room to bath, photo room to box room
    (1, 'x', 5.0, 0.0, 4.5, [(1.7, 2.9, 'door')], 'int'),                        # bath to box room
]

# Furniture: (storey, name, x0, y0, x1, y1, height, kind) kind: cover (0.9-1 m, hides a crouched Ace), tall (blocks her view),
# seat (hers), furn (low or in the way), mark (the thing Ace comes for), tv
furniture = [
    # front room
    (0, 'TV cabinet', 7.5, 10.8, 7.95, 12.2, 0.6, 'furn'),
    (0, 'TV', 7.86, 11.0, 7.95, 12.0, 1.35, 'tv'),
    (0, 'her armchair', 6.0, 12.6, 6.9, 13.5, 1.0, 'seat'),
    (0, 'the sofa', 3.75, 10.4, 4.65, 12.6, 0.95, 'cover'),
    (0, 'coffee table', 5.0, 10.9, 5.45, 12.1, 0.45, 'furn'),
    (0, 'bookcase', 6.3, 9.1, 7.85, 9.5, 2.0, 'tall'),
    # dining room
    (0, 'dining table', 4.2, 5.6, 6.4, 7.2, 0.75, 'furn'),
    (0, 'chair', 4.5, 5.15, 4.9, 5.5, 0.95, 'furn'), (0, 'chair', 5.1, 5.15, 5.5, 5.5, 0.95, 'furn'), (0, 'chair', 5.7, 5.15, 6.1, 5.5, 0.95, 'furn'),
    (0, 'chair', 4.5, 7.3, 4.9, 7.65, 0.95, 'furn'), (0, 'chair', 5.1, 7.3, 5.5, 7.65, 0.95, 'furn'), (0, 'chair', 5.7, 7.3, 6.1, 7.65, 0.95, 'furn'),
    (0, 'sideboard', 7.5, 5.2, 7.95, 8.2, 0.95, 'cover'),
    # kitchen
    (0, 'counter', 2.55, 0.1, 7.3, 0.7, 0.92, 'furn'),
    (0, 'fridge', 7.3, 0.1, 7.95, 0.9, 1.9, 'tall'),
    (0, 'the island', 4.2, 2.2, 6.4, 3.2, 0.95, 'cover'),
    (0, 'stool', 4.55, 3.4, 4.9, 3.75, 0.65, 'furn'), (0, 'stool', 5.15, 3.4, 5.5, 3.75, 0.65, 'furn'), (0, 'stool', 5.75, 3.4, 6.1, 3.75, 0.65, 'furn'),
    # upstairs: her bedroom
    (1, 'bed', 6.0, 10.5, 7.95, 12.3, 0.55, 'furn'),
    (1, 'headboard', 7.82, 10.5, 7.95, 12.3, 1.1, 'furn'),
    (1, 'bedside table', 7.5, 12.35, 7.95, 12.8, 0.6, 'furn'),
    (1, 'wardrobe', 0.15, 11.3, 0.75, 13.7, 2.0, 'tall'),
    (1, 'dressing table', 3.4, 13.35, 5.0, 13.85, 0.95, 'cover'),
    # photo room
    (1, 'desk', 7.2, 5.4, 7.95, 7.0, 0.95, 'cover'),
    (1, 'reading chair', 2.7, 7.9, 3.6, 8.8, 1.0, 'furn'),
    # bath and box room
    (1, 'bath', 2.6, 0.2, 4.2, 1.0, 0.6, 'furn'),
    (1, 'sink', 4.3, 0.15, 4.85, 0.55, 0.9, 'furn'),
    (1, 'boxes', 5.3, 0.2, 6.5, 1.4, 0.9, 'cover'),
    (1, 'boxes', 6.7, 0.2, 7.85, 1.0, 0.9, 'cover'),
    (1, 'boxes', 7.0, 3.0, 7.85, 3.9, 0.9, 'cover'),
]
# The wall cupboards over the counter (1.5 to 2.3 m), the cups' one marked.
cupboards = [(2.75, 0.1, 6.25, 0.45), (6.25, 0.1, 6.95, 0.45, 'cups'), (6.95, 0.1, 7.25, 0.45)]
photos = [(7.95, 4.96 + i * 0.53, 7.98, 5.36 + i * 0.53) for i in range(7)]  # her photo wall: the photo room's east wall, over her desk

# The stairs: first flight from y 10.5 (at the hall) up to the half landing (y 8.5 to 7.5, at 1.6 m), second flight to y 5.25 (3.2 m)
stairs_first = [(10.5 - 0.25 * (i + 1), 10.5 - 0.25 * i, (i + 1) * 0.2) for i in range(8)]
half_landing = (7.5, 8.5, 1.6)
stairs_second = [(7.5 - 0.25 * (j + 1), 7.5 - 0.25 * j, 1.6 + (j + 1) * 1.6 / 9) for j in range(9)]
void = (0.0, 5.25, STAIR, 10.5)      # the stairwell, open upstairs

# Her spots: (storey, name, x, y, facing degrees (0 east, 90 toward the street), cone half-angle, reach)
her = [
    (0, '11:00 her armchair', 6.45, 13.05, -47, 50, 7.0),
    (0, '11:35 the kettle', 4.2, 1.05, -90, 55, 7.0),
    (0, '11:49 her window', 5.5, 13.55, 90, 55, 3.2),
    (0, 'the scare', 0.55, 8.0, 90, 14, 7.0),
    (1, '1:20 bed, her lamp on', 7.0, 11.4, 180, 70, 7.0),
]
# Ace's ways round (each kept 0.6 m clear on both sides: the block-out checks it)
routes = [
    (0, 'the hall to the cups', [(1.1, 14.6), (1.1, 13.4), (1.75, 12.8), (1.75, 1.7), (3.0, 1.7), (5.4, 1.35)]),
    (0, 'the front room loop', [(1.75, 12.0), (3.12, 12.0), (3.12, 9.7), (4.8, 9.7), (4.8, 8.3), (3.2, 8.3), (3.2, 6.7), (1.75, 6.7)]),
    (0, 'the kitchen loop', [(1.75, 6.7), (3.2, 6.7), (3.6, 5.4), (3.6, 4.5), (3.4, 2.6), (3.0, 1.7), (1.75, 1.7)]),
    (1, 'the bedroom loop', [(1.75, 9.6), (1.75, 10.0), (3.2, 10.0), (5.6, 9.9), (7.1, 9.6), (7.1, 9.0), (6.8, 7.6), (2.45, 6.8), (1.75, 6.8)]),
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
stations = {'armchair': (0, 6.45, 12.2), 'kettle': (0, 4.2, 1.05), 'window': (0, 5.5, 13.55), 'bed': (1, 5.55, 11.4),
            'front door': (0, 1.1, 14.35), 'stair foot': (0, 0.55, 10.9), 'stair top': (1, 0.55, 5.0)}
