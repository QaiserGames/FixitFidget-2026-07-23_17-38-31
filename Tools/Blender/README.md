# Tools/Blender: props built with Python in Blender

These scripts build the game's props in Blender 5.2 from code, so a piece can be changed by changing a
number and building it again. They follow the café's art rules (`claude/art-style-guide.md`,
`claude/furniture-library.md` in the project docs): real sizes in metres, chunky and friendly,
flat-shaded, one-segment bevels, junctions worked out from boundaries, and an audit that fails any part
floating more than 2 mm from the rest.

| Script | What it builds | Output |
|---|---|---|
| `export_barnaby.py` | Barnaby, Grace's garden gnome (Night 1) | `Assets/Art/Models/Night/Barnaby.fbx`, `BlenderSource/Night1_Barnaby.blend` |
| `export_grace_house.py` | Grace's ground floor: 24 pieces (break-ins, step 4) | `Assets/Art/Models/GraceHouse/GH_*.fbx`, `BlenderSource/GraceHouse_GroundFloor.blend` (+ `.json`, what was built) |
| `review_grace.py` | The same pieces laid out, with review renders (Cycles) | `Tools/Blender/out/` (not kept in git) |
| `export_one.py` | One of Grace's pieces again, by name, leaving the others alone | e.g. `blender -b --python Tools/Blender/export_one.py -- GH_Rug Assets/Art/Models/GraceHouse` |
| `mockup_grace.py` | The first render-only mock-up of her ground floor (layout v1, superseded: it was drawn 0.68 m too deep, for a slim Ace) | `Tools/Blender/out/` |
| `plan_v2.py` | Layout v2 of Grace's house, both floors, for a 1.0 m wide Ace: every number in one place (the shell as measured, the stairs, the rooms, where each piece goes) | (read by the scripts below) |
| `draw_plan_v2.py` | The plan picture of layout v2, with Ace's real footprint along the way (needs matplotlib) | e.g. `grace-house-plan-v2.png` |
| `mockup_v2.py` | A render-only mock-up of layout v2: both floors, looked into from the street, by day and by night; the new pieces are plain stand-ins | `Tools/Blender/out/` |
| `draw_facade_v2.py` | Her front from the street, the door today and widened to 1.30 m, drawn from the house's own meshes | e.g. `grace-house-front-door-v2.png` |
| `export_bench_tools.py` | The bench's five tools (`bench_tools.py`, 7 Oct 2026): screwdriver, tweezers, brush, pry tool, cloth; origin at the working tip, the tweezers' leaves as children at the heel | `Assets/Art/Models/BenchTools/BT_*.fbx` (+ `bench_tools.json`), `BlenderSource/BenchTools_v1.blend` |
| `export_grace_cover.py` | Grace's cover for session 5 (`grace_cover.py`): a bar-height kitchen island (1.12 m) and a stack of three boxes (1.14 m) | `Assets/Art/Models/GraceHouse/GH_KitchenIsland.fbx`, `GH_BoxStack.fbx` (+ `grace_cover.json`), `BlenderSource/GraceCover_v1.blend` |
| `review_bench_tools.py` | Review renders of both: the tools as the inspection camera sees them, each tool alone, the cover pieces with a crouched Ace behind them from Grace's eye | `Tools/Blender/out/` (not kept in git) |
| `grace_breakfast_bar.py`, `export_grace_breakfast_bar.py` (7 Nov 2026, Round 3 item 3.3) | Grace's breakfast bar made to read as one (his "random cabinet or dresser right behind her chair"): the same `GH_KitchenIsland`, place, footprint (plan X 2.45-3.55, Y 2.47-3.10, the export checks it against her map) and 1.12 m worktop; a 0.30 m overhang on three corbels over two tucked stools (teal cushions from her armchair) on the street side, a beadboard knee wall, her two mugs of tea and a bowl of fruit on top, the doors and drawers turned to her kitchen. The export writes only the bar's FBX and the manifest with both pieces (the boxes as built by `grace_cover.py`) | `Assets/Art/Models/GraceHouse/GH_KitchenIsland.fbx` (+ `grace_cover.json` v2), `BlenderSource/GraceBreakfastBar_v1.blend` |
| `review_grace_breakfast_bar.py` | The 9 Oct island and the bar side by side: alone from both sides, from his crouched eye in her entry, from the overhead view, and from her kettle with a crouched Ace behind it (her front room from `mockup_v2.py`, the furniture as built) | `Tools/Blender/out/grace-breakfast-bar/` (not kept in git) |
| `stock_crate.py`, `export_stock_crate.py`, `review_stock_crate.py` (7 Nov 2026, Round 3 item a3) | The back shelf's crate as things (his "take cups and beans... feels terrible"): `StockCrate_Sleeve`, a sleeve of 20 of the café's own paper cups (the cup `DrinkLiquidVisual` draws) nested 12 mm apart with a kraft band, lying on its rims; `StockCrate_Bag`, a 1 kg bag of the café's beans in the retail bag's family (kraft, black valve and tin tie) with a bean on a cream label and no words. Model prefabs in Resources, loaded by name; the review sets them beside the old boxes, a café cup and the 12 oz retail bag | `Assets/Data/Resources/StockCrate_Sleeve.fbx`, `StockCrate_Bag.fbx` (`Resources.Load` by the bare name; `Fixit Fidget > Days > Crate 1` maps their materials and saves prefab variants in `Assets/Art/Prefabs/StockCrate/`), `Assets/Art/Models/StockCrate/stock_crate.json`, `BlenderSource/StockCrate_v1.blend`; renders in `Tools/Blender/out/stock-crate/` |
| `unity_mesh.py` | Reads meshes (positions, triangles) out of a Unity text asset, for measuring things like the house shell | (a helper) |
| `bench_stage.py`, `bench_stage_textures.py`, `export_bench_stage.py` | The silicone repair mat (14 Oct 2026, Art's A1): grid, rulers, six screw cups with steel discs, the new-part pad, the cover well, and its empties `Cup_1..6`, `Pad_Small/Large`, `Well_Small/Large`; built in the bench rig's own frame (no turn under the stage) | `Assets/Art/Models/BenchStage/BM_RepairMat.fbx` (+ `bench_stage.json`), `Assets/Art/Textures/Bench/BM_Grid_color.png`, `BM_Rulers.png`, `BlenderSource/BenchStage_v1.blend` |
| `export_bench_tools.py` (v4) | Adds to the tools: `BT_ClothHeld` (keys `Press`, `Bunch`), the `Bend` key on `BT_Brush`, the thinner `BT_Cloth`, `BT_ToolRest` with its `Seat_*` empties, `BT_ScrapTray` | `Assets/Art/Models/BenchTools/` (+ `bench_tools.json` v3), `BlenderSource/BenchTools_v4.blend` |
| `bench_tools_upgraded.py`, `export_bench_tools_upgraded.py` (2 Nov 2026, Round 2) | The tools the Shop's tool upgrades put on the rest (his N162: bought, and the rest looked the same): the Magnetic Driver at levels 1-3 (`BT_ScrewdriverMagnetic_1..3`: the old driver's blade and handle profile, a red handle with black pads, a screw-holder sleeve of 1, 2 or 3 ring magnets above the tip) and the Wide Brush at levels 1-2 (`BT_BrushWide_1..2`: a lens-shaped flat wash brush 1.35 and 1.6 times the old one's width on a walnut handle, key `Bend`). The export drops each onto the rest as exported, at its old tool's seat, with the rest's own rays: both bars within 0.3 mm (it solves the wide ferrule's thickness for that), nothing else touched, 0.5 mm from the seated neighbours | `Assets/Data/Resources/BenchTools/BT_*.fbx` (loaded by name at run time: `UpgradedToolLook`), `Assets/Art/Models/BenchTools/bench_tools_upgraded.json`, `BlenderSource/BenchToolsUpgraded_v1.blend` |
| `review_bench_tools_upgraded.py` | The rest from the close-up's angle with the upgraded tools in four states (nothing bought, one level each, his Day 4, everything) on one labelled sheet, and the close-up frame | `Tools/Blender/out/bench-tools-upgraded/` (not kept in git) |
| `review_bench_stage.py` | The close-up review: each device on the mat from the close-up camera (58 degrees, 0.58 m, 40 degree lens) with UI/UX's zones drawn over, the mat alone, the cloth's states and the brush's bend, a 2x zoom on the cups; the mat's rendered colour | `Tools/Blender/out/bench-stage/` |
| `render_bench_icons.py` | The checklist card's icons (256 px, transparent, an 8 px outline): the eight generic ones and (14 Oct, wave 2) the five per device, `part_phone`, `part_watch`, `part_camera`, `cover_phone`, `cover_watch` (`ICONS=` for a subset); a contact sheet at 36 and 56 px on the card's cream | `Assets/Data/Resources/UI/BenchIcons/*.png`, `Tools/Blender/out/bench-icons-contact-sheet.png` |
| `hero_phone.py`, `hero_watch.py`, `hero_camera.py`, `hero_lib.py`, `export_hero_devices.py` | The hero devices (wave 2, 14 Oct 2026): AUTHORED at 1x / 3x / 2x, EXPORTED REAL through `hero_lib.scale_build` (the TD's one scale); screws 3.8 mm pan heads (phone black oxide, watch blued); Grace's camera v3.6 (a real neck strap: lugs, split rings, protectors, keepers, a gathered loop; the body 32 mm deep with rounded ends; the clean and jammed shutter mechanisms). `devices.json` v3: `units: real`, `authoredScale`, the prefab `moves`, the screws, the REAL audit (+-7 %) | `Assets/Art/Models/Devices/HD_*.fbx` (+ `devices.json`), `BlenderSource/Hero*_v3.blend` |
| `bench_screw_hole.py` | `BT_ScrewHole.png` (Art A8): the hole a screw leaves, a decal on a quad 1.15 x the head: a dark bore 0.48 x the head with two thread rings, a lit lip, a soft dip, a witness ring; 256 px RGBA (Pillow, no Blender) | `Assets/Data/Resources/Bench/BT_ScrewHole.png` |
| `draw_bench_dirt.py` (7 Nov 2026, Round 5, D12 A) | The bench's dirt, numpy and Pillow only: `BT_GrimeDust.png`, the grime layer's tiling dust (512 px over 40 mm: a cloud with grit and lint; alpha is the density), and `BT_Fingerprints.bytes`, four real prints (256 px each: ridges grown along a loop's or a whorl's field by Gabor filtering, a finger's pressure, a partial one) for the smudges, in place of the old concentric rings; a preview of the prints goes to `Tools/Blender/out/` | `Assets/Data/Resources/Bench/BT_GrimeDust.png`, `BT_Fingerprints.bytes` (loaded by `DeviceGrime` and `GrimeSpot`) |
| `draw_grime_tiles.py` (8 Nov 2026, Round 6 E; his 7 Nov verdict) | The dirt's pictures as files he can replace, numpy and Pillow only (it reuses `draw_bench_dirt.py`'s noise and print grower): the dust coat's three tiles (`Dust_Fine` 512 px over 40 mm, a light haze carrying light specks and grit; `Lint` 512 px over 80 mm, a few bent fibres; `Grime_Tint` 256 px over 60 mm, a warm-brown cloud the shader gathers toward a part's edges) and the spots' pictures (`Fingerprint_1..3` 256 px, one faint real print each; `Dust_Patch_1..2` and `Grime_Caked_1..2` 128 px). Each overwritten at its name by his own. A preview sheet goes to `Tools/Blender/out/` (not kept) | `Assets/Art/Grime/Resources/Grime/*.png` (loaded by name: `DeviceGrime`, `GrimeSpot`; the `Dust coat.shader` beside them) |
| `review_bench_dirt.py` (Round 5; its sweep is gone since Round 6: the coat comes off only where a tool passes, DeviceGrime) | Three dirty devices from the close-up's angle (the gunked phone and the thrift watch at one of their draws of places, Grace's camera as authored), each dirty (the coat and its spots), mid-sweep (0.25 s after the first wipe) and clean, on one labelled sheet, and the phone's print at the zoom; the coat's and the wake's numbers copied from `DeviceGrime` and `BenchRules` | `Tools/Blender/out/bench-dirt/` (not kept in git) |
| `review_devices_wave2.py` | The devices at real size on the mat from the TD's framings (layout view and zoom limit, 16:9 and 16:10, UI/UX's U1-U6 drawn), screws out in their cups with the hole decal, numbers (fill, screw px, zone checks), and a turntable of Grace's camera | `Tools/Blender/out/devices-wave2/` |
| `cafe_repairside.py`, `cafe_cafeside.py`, `cafe_wave1_textures.py`, `export_cafe_wave1.py` | The café full from above (Art's B3): the pickup row, Ace's desk corner and its glass notes, the donor parts, the whiteboard, the parts delivery, the syrup rack, the cup station, the bar mat, the mortgage letter and the final notice | `Assets/Art/Models/CafeKit/LI_*.fbx` (+ `cafe_dressing.json`), `Assets/Art/Textures/Cafe/LI_Tags.png`, `LI_Whiteboard.png`, `LI_Mortgage.png`, `LI_FinalNotice.png`, `BlenderSource/CafeDressing_v1.blend` |
| `review_cafe_wave1.py` | The overhead review from the real CmShopCam (43 degrees, 34 m, 44 degree lens) before and after, a 10-pixel check, a turntable | `Tools/Blender/out/cafe-wave1/` |
| `cafe_aframe.py` (24 Oct 2026, art audit a14) | The patio A-frame rebuilt as a true A (two leaves from one hinge, both feet down, a chalkboard each side, the iron in the old DC_Chalk slot); the old names (`Decor_MenuBoard.001`, mesh `Cube.002`), slots and Z-up export kept, drawn at 1/4.2 | `Assets/Art/Models/MenuBoard.fbx`, `BlenderSource/CafeAFrame_v2.blend` |
| `cafe_till.py` (24 Oct 2026, art audit a34) | The till's labels: opens `CashRegister.fbx` as it is, puts its twenty key tops on `CF_TillKeys` and its two displays on `CF_TillScreen`, mapped; not a vertex moves, the old slots and export kept | `Assets/Art/Models/CashRegister.fbx`, `BlenderSource/CafeTill_v5.blend` |
| `drink_buttons.py`, `export_drink_buttons.py`, `review_drink_buttons.py` (26 Oct 2026, Drink buttons) | The drinks machine's six buttons as pieces, after his "just words on a square in different colors": one cap a drink (`DB_Cap_<Name>`, 92 x 98 mm, 30 mm proud, the drink's own BF_ colour) with a cream label and the drink's PICTURE in relief as its child (`DB_Picture_<Name>`: the ticket's icon, `Tools/UI/draw_button_icons.py` `drink()`, rebuilt in 3D from its own pixel coordinates at 0.54 mm a pixel, ink plates for its outlines); built in the paddle's own frame so Unity parents it under `<Name> ceramic paddle` with no offset. No words (the prompt line says "Pour Latte"). The review renders it on the real machine from the game's close-up pose at 1920 x 1080 | `Assets/Art/Models/DrinkButtons/DB_Cap_*.fbx` (+ `DB_DrinkButtons.json`), `BlenderSource/DrinkButtons_v1.blend`; renders in `Tools/Blender/out/drink-buttons/` (not kept) |
| `cafe_art_fix_textures.py` (24 Oct 2026) | The art audit's pictures, Pillow only, Baloo 2 only: `LI_Screen.png` (a50), `GH_Photo.png` (a72), `CF_TillKeys.png` and `CF_TillScreen.png` (a34), `CF_AFrame.png` re-chalked near-white (a62) | `Assets/Art/Textures/Cafe/`, `Assets/Art/Textures/GraceHouse/` |
| `cart_kit.py`, `cart_kit_textures.py`, `export_cart_kit.py` (14 Nov 2026, storyboard 1, step 1) | Ace's cart for the spine's opening, after his "the idea was to start of on a cart, not a counter thats right infront of the cafe": a 2.2 m barrow (two 26 in wheels, legs and ash handles, a striped parasol open and furled, a lantern, a bench lamp, the painted name board and a chalked slate), a one-lever espresso machine with its lever and portafilter as children, the cash tin, a coin saucer, the basket; `Seat_*` and `Stand_*` empties say where the game's own things and people go | `Assets/Art/Models/Cart/CT_*.fbx` + `cart_kit.json`, `Assets/Art/Textures/Cart/`, `BlenderSource/CartKit_v1.blend`; `review <folder>` renders it |
| `shut_shop.py`, `shut_shop_textures.py`, `export_shut_shop.py` (14 Nov 2026, storyboard 1, step 2) | The corner shop while it isn't Ace's: built in the café scene's own world metres to a survey of the real building (`Fixit Fidget > Cart > Shop 0`), so it goes in at the origin unturned. One model, every part a child the game can take away by name: the doorway with its leaves shut (each hinged at its jamb), a chain and padlock through the pulls, FOR LEASE on the east leaf, brown paper over every pane (24, each with the dark behind it), the post on the step, the roof with three skylights (day and lit glass); and the board over the door with the last owner's name scraped off (`SS_FasciaGhost`, CK_Fascia's own shape). The paper hangs on the street side of the glass: behind it the café's glass veiled it white | `Assets/Art/Models/ShutShop/SS_*.fbx` + `shut_shop.json`, `Assets/Art/Textures/ShutShop/`, `BlenderSource/ShutShop_v1.blend`; `review <folder>` renders it on a stand-in of the front |

`fixit_blender.py` holds the shared helpers (materials, boxes, lofts, struts, the audit, FBX export),
`barnaby.py` and `grace_house.py` the pieces.

The layout v2 scripts run from this folder, for example:

```
blender -b --python Tools/Blender/mockup_v2.py -- Tools/Blender/out ground
python Tools/Blender/draw_plan_v2.py Tools/Blender/out/grace-house-plan-v2.png
python Tools/Blender/draw_facade_v2.py "Assets/Playtests/AcesCafeLayout/Street doors.asset" Tools/Blender/out/grace-house-front-door-v2.png
```

`mockup_v2.py` takes a view after the output folder: `ground`, `first`, `night`, `from-the-sw` or `all`.

## Running them

In Blender: open a script in the **Scripting** tab and press **Run Script**. It clears the scene first,
so run it in a new file. Or headless, from the repository's folder:

```
blender -b --python Tools/Blender/export_grace_house.py
```

They also run with Blender as a Python module (`pip install bpy==5.2.2`, Python 3.13), which is how they
were first run (29 Sept 2026, overnight). The `.blend` files are Blender 5.2 files.

## The conventions

- 1 Blender unit = 1 m. Z is up. A piece's front faces -Y, which is +Z in Unity.
- Origin at the bottom centre. A tool's origin is its working tip, the handle up +Z (`bench_tools.py`). A piece hung on a wall (cupboards, wall frames) has its origin at the
  bottom centre of its back, with the back at y = 0.
- Nothing of a piece goes below the floor: when a piece is finished, points a hair under z = 0 (the
  square end of a splayed leg) are put on it. Things that aren't furniture (the mock-up's floor slabs)
  say `floor=False`.
- No two faces share a plane: make the part that should show a few millimetres proud.
- Every closed shell faces outward: `Prop.finish` checks each closed shell's volume and turns one built inside out the
  right way round (`orient_shells`). Barnaby's flopped hat had come out inside out, so in Unity you saw into his head
  (6 Oct 2026); the report says how many were turned.
- Doors have their origin on the hinge line at the floor, so Unity can swing them about Y.
- The bench stage's mat, rest and tray (14 Oct 2026) are the exception to "front faces -Y": they are built in the
  InspectRig's own frame (the player at Blender +Y) so they go under the rig's stage with no turn.
- Colours are sRGB hex, converted to linear for Blender. The materials are named after the Unity
  materials they become: the café's own (`CC_Wood_Counter`, `DC_Steel`, `T2_Brass`, ...) or new
  ones (`GH_*` for Grace's house; `Night 1 - *` for Barnaby, the placeholder's own).
- FBX: Forward -Z, Up +Y, Apply Unit, FBX Scale All, the axis turn baked in (the node comes in upright
  with no turn and scale 1), face smoothing (flat shading survives), exported from a copy at the origin
  so a layout in the `.blend` never moves a piece.

## In Unity afterwards

- The upgraded tools (2 Nov 2026): `Fixit Fidget > Bench > Bench tools 2 - The upgraded tools: import and check (the models
  only)` sets their import settings (the brushes' `Bend` key on), makes the three new BT_ materials, checks and photographs them on
  the rest; the game swaps the model at run time (`ToolPickup`, `UpgradedToolLook`), so the scene doesn't change.
- The bench's tools: `Fixit Fidget > Bench > Bench tools 1 - Import and check the tools (the models only)`. Since 14 Oct
  its manifest also carries the rest, the tray and the held cloth; BT_ClothHeld and BT_Brush need `importBlendShapes = true`
  (the step sets it false today), and the rest's `Seat_*` are empties (children with no mesh).
- The repair mat (14 Oct): a step to come (Bench stage 1): the FBX, its BM_ materials with their two pictures and tiling.
- Grace's cover: `Fixit Fidget > Night > Grace's cover 1 - Import and check the pieces (the models only)`.
- Barnaby: `Fixit Fidget > Night > Night 1 - Barnaby: use the Blender model (the prefab only)`.
- The drinks machine's buttons (26 Oct): `Fixit Fidget > Drinks > Buttons 1 - The machine's new buttons (scene and prefab, with Undo)`
  imports the six caps, maps their materials by name (the machine's BF_ six, nine DB_ ones it makes), parents each under its
  paddle, retires the old tile and its printed word, photographs the machine; `Fixit Fidget > Drinks > Lab - The machine's
  buttons (drives itself)` plays every button and measures the pictures and the words.
- Grace's furniture: `Fixit Fidget > Night > Break-ins - Grace's furniture: import and check (the models only)`.
- The cart (14 Nov 2026): `Fixit Fidget > Cart > Cart 1 - Import the cart kit` (its materials, textures and models, by the
  lived-in kit's own import code) and `Cart 2 - Photograph the cart on its pitch (read-only)`.
- The shut shop (14 Nov 2026): `Fixit Fidget > Cart > Shop 0 - Measure the shop's outside (read-only)`, `Shop 1 - Import the shut
  shop kit`, `Shop 2 - Make the shut shop's set` (the prefab `Assets/Data/Resources/Chapter 0/Shut shop.prefab`, with `ShutShop`
  wired to its pieces: make it again whenever the kit is built again) and `Shop 3 - Photograph the shut shop from the cart
  (read-only)`, which uses `HourPreview` to put the scene in the game's own light for an hour and checks it left the scene as it was.

Both set the import settings, map the materials by name, check what came in, and photograph it. Neither
changes the café scene.
