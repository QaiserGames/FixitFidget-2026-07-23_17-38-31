# Art placeholders: every picture you can redraw

Every icon and small picture the game shows is a PNG file in **one folder**, `Assets/Art/Resources/Icons/<family>/`, named by
what it is (`drink-latte.png`, `app-notes.png`, `hud-tip-jar-front.png`). Each one below is a placeholder: the game's own
drawing, saved as a file so you can draw over it. Your call 7 on 7 Nov ("icons as PNG files, one folder, one registry, a list for
my art pass"). The contact sheet, every picture with its name under it: `Docs/Studio/art-placeholders-sheet.png`.

## How to replace a picture

1. Find it below or on the contact sheet. Its row says where it shows, how big it is on screen, and what it must say at a glance.
2. Draw yours and **save it over the file**: the same name, a PNG with transparency, in the same folder.
   - **Any size, the same proportions.** The game draws it at the same size on screen; a picture drawn at twice the size is just
     sharper. (The six drinks are 512 x 512 already: your format.)
   - **"Tinted by the game"**: draw it white (shades of grey are fine): the game colours it (brass, gold, the hour's light, a
     customer's colour). **"Coloured in the file"**: your colours are used as they are.
3. In Unity: **Fixit Fidget › Art › Icons 2 - After replacing a picture: pack the sheet and check**. It packs the pictures that
   show inside words (the families glyph, drink, note, kind, furn, item, app, pack, upg, stat) into their sheet, then checks the
   folder. Its last line says `[Icons] All N checks passed.`
4. Press Play. That's it.

- **Nothing overwrites your file.** The bake (Art › Icons 1) and `Tools/UI/draw_button_icons.py` only write over their own
  placeholders; a file that isn't theirs any more is yours, and they say "kept". (Exception: re-rendering the bench's tool icons
  with `Tools/Blender/render_bench_icons.py` writes over `tool-*.png`: keep a copy of yours.)
- **To get a placeholder back**: delete your file, then run Art › Icons 1 (a drawn picture) or `python3 Tools/UI/draw_button_icons.py`
  and Art › Icons 2 (a picture inside words).
- **The notebook's people and places** are photos of the game's own models in `Assets/Data/Resources/UI/NotePhotos/` (the
  Notebook pictures 1 step made them; it never overwrites a picture it didn't make): draw over those there (table at the end).
- **Round 2's drinks machine** (the dial with six icon notches) takes its six pictures from `drink/drink-*.png` at 512: those six
  files are the drinks' source of truth from now on (the sheet's 128 px cells are made from them).

The status column says `placeholder` (the game's own drawing) or `HIS` (yours). It is worked out when this list is made
(`python3 -I Tools/UI/art_placeholders.py`); the Icons check's report (Fixit Fidget › Checks › Icons) says it live.

## The pictures, family by family

250 pictures, 178 of them files in the folder now; by family: glyph 99, drink 6, note 11, kind 12, furn 11, item 4, app 23, pack 2, upg 6, stat 5, hud 19, bark 12, mark 13, photo 14, tool 13.

### glyph: the buttons (pads, keyboard, mouse), drawn inside words

| File | Family | Where it shows | On screen at 1080p | PNG | Colour | Must say at a glance | Status |
|---|---|---|---|---|---|---|---|
| `glyph-dpad-down.png` | glyph | in a line of words: every button prompt, the strip, the plates, the tickets, the phone's hints (PadInput, ControlHints) | about 26 px tall beside 24 px words | 128 x 128 | coloured in the file | the D-pad's down | placeholder |
| `glyph-dpad-left.png` | glyph | in a line of words: every button prompt, the strip, the plates, the tickets, the phone's hints (PadInput, ControlHints) | about 26 px tall beside 24 px words | 128 x 128 | coloured in the file | the D-pad's left | placeholder |
| `glyph-dpad-leftright.png` | glyph | in a line of words: every button prompt, the strip, the plates, the tickets, the phone's hints (PadInput, ControlHints) | about 26 px tall beside 24 px words | 128 x 128 | coloured in the file | the D-pad's left and right | placeholder |
| `glyph-dpad-right.png` | glyph | in a line of words: every button prompt, the strip, the plates, the tickets, the phone's hints (PadInput, ControlHints) | about 26 px tall beside 24 px words | 128 x 128 | coloured in the file | the D-pad's right | placeholder |
| `glyph-dpad-up.png` | glyph | in a line of words: every button prompt, the strip, the plates, the tickets, the phone's hints (PadInput, ControlHints) | about 26 px tall beside 24 px words | 128 x 128 | coloured in the file | the D-pad's up | placeholder |
| `glyph-dpad-updown.png` | glyph | in a line of words: every button prompt, the strip, the plates, the tickets, the phone's hints (PadInput, ControlHints) | about 26 px tall beside 24 px words | 128 x 128 | coloured in the file | the D-pad's up and down | placeholder |
| `glyph-key-0.png` | glyph | in a line of words: every button prompt, the strip, the plates, the tickets, the phone's hints (PadInput, ControlHints) | about 26 px tall beside 24 px words | 128 x 128 | coloured in the file | the 0 key | placeholder |
| `glyph-key-1.png` | glyph | in a line of words: every button prompt, the strip, the plates, the tickets, the phone's hints (PadInput, ControlHints) | about 26 px tall beside 24 px words | 128 x 128 | coloured in the file | the 1 key | placeholder |
| `glyph-key-2.png` | glyph | in a line of words: every button prompt, the strip, the plates, the tickets, the phone's hints (PadInput, ControlHints) | about 26 px tall beside 24 px words | 128 x 128 | coloured in the file | the 2 key | placeholder |
| `glyph-key-3.png` | glyph | in a line of words: every button prompt, the strip, the plates, the tickets, the phone's hints (PadInput, ControlHints) | about 26 px tall beside 24 px words | 128 x 128 | coloured in the file | the 3 key | placeholder |
| `glyph-key-4.png` | glyph | in a line of words: every button prompt, the strip, the plates, the tickets, the phone's hints (PadInput, ControlHints) | about 26 px tall beside 24 px words | 128 x 128 | coloured in the file | the 4 key | placeholder |
| `glyph-key-5.png` | glyph | in a line of words: every button prompt, the strip, the plates, the tickets, the phone's hints (PadInput, ControlHints) | about 26 px tall beside 24 px words | 128 x 128 | coloured in the file | the 5 key | placeholder |
| `glyph-key-6.png` | glyph | in a line of words: every button prompt, the strip, the plates, the tickets, the phone's hints (PadInput, ControlHints) | about 26 px tall beside 24 px words | 128 x 128 | coloured in the file | the 6 key | placeholder |
| `glyph-key-7.png` | glyph | in a line of words: every button prompt, the strip, the plates, the tickets, the phone's hints (PadInput, ControlHints) | about 26 px tall beside 24 px words | 128 x 128 | coloured in the file | the 7 key | placeholder |
| `glyph-key-8.png` | glyph | in a line of words: every button prompt, the strip, the plates, the tickets, the phone's hints (PadInput, ControlHints) | about 26 px tall beside 24 px words | 128 x 128 | coloured in the file | the 8 key | placeholder |
| `glyph-key-9.png` | glyph | in a line of words: every button prompt, the strip, the plates, the tickets, the phone's hints (PadInput, ControlHints) | about 26 px tall beside 24 px words | 128 x 128 | coloured in the file | the 9 key | placeholder |
| `glyph-key-a.png` | glyph | in a line of words: every button prompt, the strip, the plates, the tickets, the phone's hints (PadInput, ControlHints) | about 26 px tall beside 24 px words | 128 x 128 | coloured in the file | the A key | placeholder |
| `glyph-key-b.png` | glyph | in a line of words: every button prompt, the strip, the plates, the tickets, the phone's hints (PadInput, ControlHints) | about 26 px tall beside 24 px words | 128 x 128 | coloured in the file | the B key | placeholder |
| `glyph-key-c.png` | glyph | in a line of words: every button prompt, the strip, the plates, the tickets, the phone's hints (PadInput, ControlHints) | about 26 px tall beside 24 px words | 128 x 128 | coloured in the file | the C key | placeholder |
| `glyph-key-ctrl.png` | glyph | in a line of words: every button prompt, the strip, the plates, the tickets, the phone's hints (PadInput, ControlHints) | about 26 px tall beside 24 px words | 128 x 128 | coloured in the file | the Ctrl key | placeholder |
| `glyph-key-d.png` | glyph | in a line of words: every button prompt, the strip, the plates, the tickets, the phone's hints (PadInput, ControlHints) | about 26 px tall beside 24 px words | 128 x 128 | coloured in the file | the D key | placeholder |
| `glyph-key-down.png` | glyph | in a line of words: every button prompt, the strip, the plates, the tickets, the phone's hints (PadInput, ControlHints) | about 26 px tall beside 24 px words | 128 x 128 | coloured in the file | the down arrow key | placeholder |
| `glyph-key-e.png` | glyph | in a line of words: every button prompt, the strip, the plates, the tickets, the phone's hints (PadInput, ControlHints) | about 26 px tall beside 24 px words | 128 x 128 | coloured in the file | the E key | placeholder |
| `glyph-key-enter.png` | glyph | in a line of words: every button prompt, the strip, the plates, the tickets, the phone's hints (PadInput, ControlHints) | about 26 px tall beside 24 px words | 128 x 128 | coloured in the file | the Enter key | placeholder |
| `glyph-key-esc.png` | glyph | in a line of words: every button prompt, the strip, the plates, the tickets, the phone's hints (PadInput, ControlHints) | about 26 px tall beside 24 px words | 128 x 128 | coloured in the file | the Esc key | placeholder |
| `glyph-key-f.png` | glyph | in a line of words: every button prompt, the strip, the plates, the tickets, the phone's hints (PadInput, ControlHints) | about 26 px tall beside 24 px words | 128 x 128 | coloured in the file | the F key | placeholder |
| `glyph-key-g.png` | glyph | in a line of words: every button prompt, the strip, the plates, the tickets, the phone's hints (PadInput, ControlHints) | about 26 px tall beside 24 px words | 128 x 128 | coloured in the file | the G key | placeholder |
| `glyph-key-h.png` | glyph | in a line of words: every button prompt, the strip, the plates, the tickets, the phone's hints (PadInput, ControlHints) | about 26 px tall beside 24 px words | 128 x 128 | coloured in the file | the H key | placeholder |
| `glyph-key-i.png` | glyph | in a line of words: every button prompt, the strip, the plates, the tickets, the phone's hints (PadInput, ControlHints) | about 26 px tall beside 24 px words | 128 x 128 | coloured in the file | the I key | placeholder |
| `glyph-key-j.png` | glyph | in a line of words: every button prompt, the strip, the plates, the tickets, the phone's hints (PadInput, ControlHints) | about 26 px tall beside 24 px words | 128 x 128 | coloured in the file | the J key | placeholder |
| `glyph-key-k.png` | glyph | in a line of words: every button prompt, the strip, the plates, the tickets, the phone's hints (PadInput, ControlHints) | about 26 px tall beside 24 px words | 128 x 128 | coloured in the file | the K key | placeholder |
| `glyph-key-l.png` | glyph | in a line of words: every button prompt, the strip, the plates, the tickets, the phone's hints (PadInput, ControlHints) | about 26 px tall beside 24 px words | 128 x 128 | coloured in the file | the L key | placeholder |
| `glyph-key-left.png` | glyph | in a line of words: every button prompt, the strip, the plates, the tickets, the phone's hints (PadInput, ControlHints) | about 26 px tall beside 24 px words | 128 x 128 | coloured in the file | the left arrow key | placeholder |
| `glyph-key-m.png` | glyph | in a line of words: every button prompt, the strip, the plates, the tickets, the phone's hints (PadInput, ControlHints) | about 26 px tall beside 24 px words | 128 x 128 | coloured in the file | the M key | placeholder |
| `glyph-key-n.png` | glyph | in a line of words: every button prompt, the strip, the plates, the tickets, the phone's hints (PadInput, ControlHints) | about 26 px tall beside 24 px words | 128 x 128 | coloured in the file | the N key | placeholder |
| `glyph-key-o.png` | glyph | in a line of words: every button prompt, the strip, the plates, the tickets, the phone's hints (PadInput, ControlHints) | about 26 px tall beside 24 px words | 128 x 128 | coloured in the file | the O key | placeholder |
| `glyph-key-p.png` | glyph | in a line of words: every button prompt, the strip, the plates, the tickets, the phone's hints (PadInput, ControlHints) | about 26 px tall beside 24 px words | 128 x 128 | coloured in the file | the P key | placeholder |
| `glyph-key-q.png` | glyph | in a line of words: every button prompt, the strip, the plates, the tickets, the phone's hints (PadInput, ControlHints) | about 26 px tall beside 24 px words | 128 x 128 | coloured in the file | the Q key | placeholder |
| `glyph-key-r.png` | glyph | in a line of words: every button prompt, the strip, the plates, the tickets, the phone's hints (PadInput, ControlHints) | about 26 px tall beside 24 px words | 128 x 128 | coloured in the file | the R key | placeholder |
| `glyph-key-right.png` | glyph | in a line of words: every button prompt, the strip, the plates, the tickets, the phone's hints (PadInput, ControlHints) | about 26 px tall beside 24 px words | 128 x 128 | coloured in the file | the right arrow key | placeholder |
| `glyph-key-s.png` | glyph | in a line of words: every button prompt, the strip, the plates, the tickets, the phone's hints (PadInput, ControlHints) | about 26 px tall beside 24 px words | 128 x 128 | coloured in the file | the S key | placeholder |
| `glyph-key-shift.png` | glyph | in a line of words: every button prompt, the strip, the plates, the tickets, the phone's hints (PadInput, ControlHints) | about 26 px tall beside 24 px words | 128 x 128 | coloured in the file | the Shift key | placeholder |
| `glyph-key-space.png` | glyph | in a line of words: every button prompt, the strip, the plates, the tickets, the phone's hints (PadInput, ControlHints) | about 26 px tall beside 24 px words | 256 x 128 | coloured in the file | the Space bar | placeholder |
| `glyph-key-t.png` | glyph | in a line of words: every button prompt, the strip, the plates, the tickets, the phone's hints (PadInput, ControlHints) | about 26 px tall beside 24 px words | 128 x 128 | coloured in the file | the T key | placeholder |
| `glyph-key-tab.png` | glyph | in a line of words: every button prompt, the strip, the plates, the tickets, the phone's hints (PadInput, ControlHints) | about 26 px tall beside 24 px words | 128 x 128 | coloured in the file | the Tab key | placeholder |
| `glyph-key-u.png` | glyph | in a line of words: every button prompt, the strip, the plates, the tickets, the phone's hints (PadInput, ControlHints) | about 26 px tall beside 24 px words | 128 x 128 | coloured in the file | the U key | placeholder |
| `glyph-key-up.png` | glyph | in a line of words: every button prompt, the strip, the plates, the tickets, the phone's hints (PadInput, ControlHints) | about 26 px tall beside 24 px words | 128 x 128 | coloured in the file | the up arrow key | placeholder |
| `glyph-key-v.png` | glyph | in a line of words: every button prompt, the strip, the plates, the tickets, the phone's hints (PadInput, ControlHints) | about 26 px tall beside 24 px words | 128 x 128 | coloured in the file | the V key | placeholder |
| `glyph-key-w.png` | glyph | in a line of words: every button prompt, the strip, the plates, the tickets, the phone's hints (PadInput, ControlHints) | about 26 px tall beside 24 px words | 128 x 128 | coloured in the file | the W key | placeholder |
| `glyph-key-x.png` | glyph | in a line of words: every button prompt, the strip, the plates, the tickets, the phone's hints (PadInput, ControlHints) | about 26 px tall beside 24 px words | 128 x 128 | coloured in the file | the X key | placeholder |
| `glyph-key-y.png` | glyph | in a line of words: every button prompt, the strip, the plates, the tickets, the phone's hints (PadInput, ControlHints) | about 26 px tall beside 24 px words | 128 x 128 | coloured in the file | the Y key | placeholder |
| `glyph-key-z.png` | glyph | in a line of words: every button prompt, the strip, the plates, the tickets, the phone's hints (PadInput, ControlHints) | about 26 px tall beside 24 px words | 128 x 128 | coloured in the file | the Z key | placeholder |
| `glyph-ls.png` | glyph | in a line of words: every button prompt, the strip, the plates, the tickets, the phone's hints (PadInput, ControlHints) | about 26 px tall beside 24 px words | 128 x 128 | coloured in the file | the left stick | placeholder |
| `glyph-ls-press.png` | glyph | in a line of words: every button prompt, the strip, the plates, the tickets, the phone's hints (PadInput, ControlHints) | about 26 px tall beside 24 px words | 128 x 128 | coloured in the file | the left stick pressed in | placeholder |
| `glyph-mouse-drag.png` | glyph | in a line of words: every button prompt, the strip, the plates, the tickets, the phone's hints (PadInput, ControlHints) | about 26 px tall beside 24 px words | 112 x 128 | coloured in the file | drag with the mouse | placeholder |
| `glyph-mouse-left.png` | glyph | in a line of words: every button prompt, the strip, the plates, the tickets, the phone's hints (PadInput, ControlHints) | about 26 px tall beside 24 px words | 112 x 128 | coloured in the file | the left mouse button | placeholder |
| `glyph-mouse-middle.png` | glyph | in a line of words: every button prompt, the strip, the plates, the tickets, the phone's hints (PadInput, ControlHints) | about 26 px tall beside 24 px words | 112 x 128 | coloured in the file | the middle mouse button | placeholder |
| `glyph-mouse-right.png` | glyph | in a line of words: every button prompt, the strip, the plates, the tickets, the phone's hints (PadInput, ControlHints) | about 26 px tall beside 24 px words | 112 x 128 | coloured in the file | the right mouse button | placeholder |
| `glyph-mouse-wheel.png` | glyph | in a line of words: every button prompt, the strip, the plates, the tickets, the phone's hints (PadInput, ControlHints) | about 26 px tall beside 24 px words | 112 x 128 | coloured in the file | the mouse wheel | placeholder |
| `glyph-press-l3-ps.png` | glyph | in a line of words: every button prompt, the strip, the plates, the tickets, the phone's hints (PadInput, ControlHints) | about 26 px tall beside 24 px words | 176 x 128 | coloured in the file | PlayStation's L3: the left stick clicked in | placeholder |
| `glyph-press-ls-sw.png` | glyph | in a line of words: every button prompt, the strip, the plates, the tickets, the phone's hints (PadInput, ControlHints) | about 26 px tall beside 24 px words | 176 x 128 | coloured in the file | the Switch's left stick clicked in (its letter and a press arrow) | placeholder |
| `glyph-press-ls-xb.png` | glyph | in a line of words: every button prompt, the strip, the plates, the tickets, the phone's hints (PadInput, ControlHints) | about 26 px tall beside 24 px words | 176 x 128 | coloured in the file | Xbox's LS: the left stick clicked in | placeholder |
| `glyph-press-r3-ps.png` | glyph | in a line of words: every button prompt, the strip, the plates, the tickets, the phone's hints (PadInput, ControlHints) | about 26 px tall beside 24 px words | 176 x 128 | coloured in the file | PlayStation's R3: the right stick clicked in | placeholder |
| `glyph-press-rs-sw.png` | glyph | in a line of words: every button prompt, the strip, the plates, the tickets, the phone's hints (PadInput, ControlHints) | about 26 px tall beside 24 px words | 176 x 128 | coloured in the file | the Switch's right stick clicked in (its letter and a press arrow) | placeholder |
| `glyph-press-rs-xb.png` | glyph | in a line of words: every button prompt, the strip, the plates, the tickets, the phone's hints (PadInput, ControlHints) | about 26 px tall beside 24 px words | 176 x 128 | coloured in the file | Xbox's RS: the right stick clicked in | placeholder |
| `glyph-ps-circle.png` | glyph | in a line of words: every button prompt, the strip, the plates, the tickets, the phone's hints (PadInput, ControlHints) | about 26 px tall beside 24 px words | 128 x 128 | coloured in the file | PlayStation's circle button | placeholder |
| `glyph-ps-create.png` | glyph | in a line of words: every button prompt, the strip, the plates, the tickets, the phone's hints (PadInput, ControlHints) | about 23 px tall beside 24 px words | 404 x 112 | coloured in the file | PlayStation's Create button | placeholder |
| `glyph-ps-cross.png` | glyph | in a line of words: every button prompt, the strip, the plates, the tickets, the phone's hints (PadInput, ControlHints) | about 26 px tall beside 24 px words | 128 x 128 | coloured in the file | PlayStation's cross (x) button | placeholder |
| `glyph-ps-l1.png` | glyph | in a line of words: every button prompt, the strip, the plates, the tickets, the phone's hints (PadInput, ControlHints) | about 23 px tall beside 24 px words | 176 x 112 | coloured in the file | PlayStation's L1 | placeholder |
| `glyph-ps-l2.png` | glyph | in a line of words: every button prompt, the strip, the plates, the tickets, the phone's hints (PadInput, ControlHints) | about 23 px tall beside 24 px words | 176 x 112 | coloured in the file | PlayStation's L2 | placeholder |
| `glyph-ps-options.png` | glyph | in a line of words: every button prompt, the strip, the plates, the tickets, the phone's hints (PadInput, ControlHints) | about 23 px tall beside 24 px words | 432 x 112 | coloured in the file | PlayStation's Options button | placeholder |
| `glyph-ps-r1.png` | glyph | in a line of words: every button prompt, the strip, the plates, the tickets, the phone's hints (PadInput, ControlHints) | about 23 px tall beside 24 px words | 176 x 112 | coloured in the file | PlayStation's R1 | placeholder |
| `glyph-ps-r2.png` | glyph | in a line of words: every button prompt, the strip, the plates, the tickets, the phone's hints (PadInput, ControlHints) | about 23 px tall beside 24 px words | 176 x 112 | coloured in the file | PlayStation's R2 | placeholder |
| `glyph-ps-share.png` | glyph | in a line of words: every button prompt, the strip, the plates, the tickets, the phone's hints (PadInput, ControlHints) | about 23 px tall beside 24 px words | 346 x 112 | coloured in the file | PlayStation's Share button | placeholder |
| `glyph-ps-square.png` | glyph | in a line of words: every button prompt, the strip, the plates, the tickets, the phone's hints (PadInput, ControlHints) | about 26 px tall beside 24 px words | 128 x 128 | coloured in the file | PlayStation's square button | placeholder |
| `glyph-ps-touchpad.png` | glyph | in a line of words: every button prompt, the strip, the plates, the tickets, the phone's hints (PadInput, ControlHints) | about 23 px tall beside 24 px words | 176 x 112 | coloured in the file | PlayStation's touchpad | placeholder |
| `glyph-ps-triangle.png` | glyph | in a line of words: every button prompt, the strip, the plates, the tickets, the phone's hints (PadInput, ControlHints) | about 26 px tall beside 24 px words | 128 x 128 | coloured in the file | PlayStation's triangle button | placeholder |
| `glyph-rs.png` | glyph | in a line of words: every button prompt, the strip, the plates, the tickets, the phone's hints (PadInput, ControlHints) | about 26 px tall beside 24 px words | 128 x 128 | coloured in the file | the right stick | placeholder |
| `glyph-rs-press.png` | glyph | in a line of words: every button prompt, the strip, the plates, the tickets, the phone's hints (PadInput, ControlHints) | about 26 px tall beside 24 px words | 128 x 128 | coloured in the file | the right stick pressed in | placeholder |
| `glyph-sw-a.png` | glyph | in a line of words: every button prompt, the strip, the plates, the tickets, the phone's hints (PadInput, ControlHints) | about 26 px tall beside 24 px words | 128 x 128 | coloured in the file | the Switch's A button | placeholder |
| `glyph-sw-b.png` | glyph | in a line of words: every button prompt, the strip, the plates, the tickets, the phone's hints (PadInput, ControlHints) | about 26 px tall beside 24 px words | 128 x 128 | coloured in the file | the Switch's B button | placeholder |
| `glyph-sw-l.png` | glyph | in a line of words: every button prompt, the strip, the plates, the tickets, the phone's hints (PadInput, ControlHints) | about 23 px tall beside 24 px words | 176 x 112 | coloured in the file | the Switch's L button | placeholder |
| `glyph-sw-minus.png` | glyph | in a line of words: every button prompt, the strip, the plates, the tickets, the phone's hints (PadInput, ControlHints) | about 23 px tall beside 24 px words | 176 x 112 | coloured in the file | the Switch's - button | placeholder |
| `glyph-sw-plus.png` | glyph | in a line of words: every button prompt, the strip, the plates, the tickets, the phone's hints (PadInput, ControlHints) | about 23 px tall beside 24 px words | 176 x 112 | coloured in the file | the Switch's + button | placeholder |
| `glyph-sw-r.png` | glyph | in a line of words: every button prompt, the strip, the plates, the tickets, the phone's hints (PadInput, ControlHints) | about 23 px tall beside 24 px words | 176 x 112 | coloured in the file | the Switch's R button | placeholder |
| `glyph-sw-x.png` | glyph | in a line of words: every button prompt, the strip, the plates, the tickets, the phone's hints (PadInput, ControlHints) | about 26 px tall beside 24 px words | 128 x 128 | coloured in the file | the Switch's X button | placeholder |
| `glyph-sw-y.png` | glyph | in a line of words: every button prompt, the strip, the plates, the tickets, the phone's hints (PadInput, ControlHints) | about 26 px tall beside 24 px words | 128 x 128 | coloured in the file | the Switch's Y button | placeholder |
| `glyph-sw-zl.png` | glyph | in a line of words: every button prompt, the strip, the plates, the tickets, the phone's hints (PadInput, ControlHints) | about 23 px tall beside 24 px words | 176 x 112 | coloured in the file | the Switch's ZL | placeholder |
| `glyph-sw-zr.png` | glyph | in a line of words: every button prompt, the strip, the plates, the tickets, the phone's hints (PadInput, ControlHints) | about 23 px tall beside 24 px words | 176 x 112 | coloured in the file | the Switch's ZR | placeholder |
| `glyph-xb-a.png` | glyph | in a line of words: every button prompt, the strip, the plates, the tickets, the phone's hints (PadInput, ControlHints) | about 26 px tall beside 24 px words | 128 x 128 | coloured in the file | Xbox's A button | placeholder |
| `glyph-xb-b.png` | glyph | in a line of words: every button prompt, the strip, the plates, the tickets, the phone's hints (PadInput, ControlHints) | about 26 px tall beside 24 px words | 128 x 128 | coloured in the file | Xbox's B button | placeholder |
| `glyph-xb-lb.png` | glyph | in a line of words: every button prompt, the strip, the plates, the tickets, the phone's hints (PadInput, ControlHints) | about 23 px tall beside 24 px words | 176 x 112 | coloured in the file | Xbox's LB | placeholder |
| `glyph-xb-lt.png` | glyph | in a line of words: every button prompt, the strip, the plates, the tickets, the phone's hints (PadInput, ControlHints) | about 23 px tall beside 24 px words | 176 x 112 | coloured in the file | Xbox's LT | placeholder |
| `glyph-xb-menu.png` | glyph | in a line of words: every button prompt, the strip, the plates, the tickets, the phone's hints (PadInput, ControlHints) | about 23 px tall beside 24 px words | 176 x 112 | coloured in the file | Xbox's Menu button | placeholder |
| `glyph-xb-rb.png` | glyph | in a line of words: every button prompt, the strip, the plates, the tickets, the phone's hints (PadInput, ControlHints) | about 23 px tall beside 24 px words | 176 x 112 | coloured in the file | Xbox's RB | placeholder |
| `glyph-xb-rt.png` | glyph | in a line of words: every button prompt, the strip, the plates, the tickets, the phone's hints (PadInput, ControlHints) | about 23 px tall beside 24 px words | 176 x 112 | coloured in the file | Xbox's RT | placeholder |
| `glyph-xb-view.png` | glyph | in a line of words: every button prompt, the strip, the plates, the tickets, the phone's hints (PadInput, ControlHints) | about 23 px tall beside 24 px words | 176 x 112 | coloured in the file | Xbox's View button | placeholder |
| `glyph-xb-x.png` | glyph | in a line of words: every button prompt, the strip, the plates, the tickets, the phone's hints (PadInput, ControlHints) | about 26 px tall beside 24 px words | 128 x 128 | coloured in the file | Xbox's X button | placeholder |
| `glyph-xb-y.png` | glyph | in a line of words: every button prompt, the strip, the plates, the tickets, the phone's hints (PadInput, ControlHints) | about 26 px tall beside 24 px words | 128 x 128 | coloured in the file | Xbox's Y button | placeholder |

### drink: the six drinks (512 x 512: the source of truth for Round 2's dial)

| File | Family | Where it shows | On screen at 1080p | PNG | Colour | Must say at a glance | Status |
|---|---|---|---|---|---|---|---|
| `drink-americano.png` | drink | the ticket's drink (44 px), the speech bubble's order (46 px), the machine's prompt line (in the words) | 44 to 46 px; about 26 px in a line | 512 x 512; its cell on the sheet 128 x 128 | coloured in the file | an americano (a slim paper cup to go) | placeholder |
| `drink-coffee.png` | drink | the ticket's drink (44 px), the speech bubble's order (46 px), the machine's prompt line (in the words) | 44 to 46 px; about 26 px in a line | 512 x 512; its cell on the sheet 128 x 128 | coloured in the file | a coffee (a tall diner mug) | placeholder |
| `drink-espresso.png` | drink | the ticket's drink (44 px), the speech bubble's order (46 px), the machine's prompt line (in the words) | 44 to 46 px; about 26 px in a line | 512 x 512; its cell on the sheet 128 x 128 | coloured in the file | an espresso (a tiny cup on a saucer) | placeholder |
| `drink-hot-chocolate.png` | drink | the ticket's drink (44 px), the speech bubble's order (46 px), the machine's prompt line (in the words) | 44 to 46 px; about 26 px in a line | 512 x 512; its cell on the sheet 128 x 128 | coloured in the file | a hot chocolate (a squat mug under cream) | placeholder |
| `drink-latte.png` | drink | the ticket's drink (44 px), the speech bubble's order (46 px), the machine's prompt line (in the words) | 44 to 46 px; about 26 px in a line | 512 x 512; its cell on the sheet 128 x 128 | coloured in the file | a latte (the footed glass, a heart in its foam) | placeholder |
| `drink-tea.png` | drink | the ticket's drink (44 px), the speech bubble's order (46 px), the machine's prompt line (in the words) | 44 to 46 px; about 26 px in a line | 512 x 512; its cell on the sheet 128 x 128 | coloured in the file | a tea (a teacup with its bag's tag) | placeholder |

### note: the chips before an errand's words

| File | Family | Where it shows | On screen at 1080p | PNG | Colour | Must say at a glance | Status |
|---|---|---|---|---|---|---|---|
| `note-back-shelf.png` | note | before a Now line, a pin's words, the notebook's Tonight (in the words), the phone's task card (48 px) | about 32 px beside 26 px words; 48 px on the phone | 208 x 208 | coloured in the file | the back shelf (go there) | placeholder |
| `note-bins.png` | note | before a Now line, a pin's words, the notebook's Tonight (in the words), the phone's task card (48 px) | about 32 px beside 26 px words; 48 px on the phone | 208 x 208 | coloured in the file | the bins | placeholder |
| `note-cones.png` | note | before a Now line, a pin's words, the notebook's Tonight (in the words), the phone's task card (48 px) | about 32 px beside 26 px words; 48 px on the phone | 208 x 208 | coloured in the file | the road cones | placeholder |
| `note-cups-sleeve.png` | note | before a Now line, a pin's words, the notebook's Tonight (in the words), the phone's task card (48 px) | about 32 px beside 26 px words; 48 px on the phone | 208 x 208 | coloured in the file | a sleeve of Grace's cups | placeholder |
| `note-door.png` | note | before a Now line, a pin's words, the notebook's Tonight (in the words), the phone's task card (48 px) | about 32 px beside 26 px words; 48 px on the phone | 208 x 208 | coloured in the file | the back door | placeholder |
| `note-gnome.png` | note | before a Now line, a pin's words, the notebook's Tonight (in the words), the phone's task card (48 px) | about 32 px beside 26 px words; 48 px on the phone | 208 x 208 | coloured in the file | Grace's gnome | placeholder |
| `note-house.png` | note | before a Now line, a pin's words, the notebook's Tonight (in the words), the phone's task card (48 px) | about 32 px beside 26 px words; 48 px on the phone | 208 x 208 | coloured in the file | a house | placeholder |
| `note-machine.png` | note | before a Now line, a pin's words, the notebook's Tonight (in the words), the phone's task card (48 px) | about 32 px beside 26 px words; 48 px on the phone | 208 x 208 | coloured in the file | the drinks machine | placeholder |
| `note-second-cafe.png` | note | before a Now line, a pin's words, the notebook's Tonight (in the words), the phone's task card (48 px) | about 32 px beside 26 px words; 48 px on the phone | 208 x 208 | coloured in the file | the goal: a second café | placeholder |
| `note-table.png` | note | before a Now line, a pin's words, the notebook's Tonight (in the words), the phone's task card (48 px) | about 32 px beside 26 px words; 48 px on the phone | 208 x 208 | coloured in the file | a table (clear it) | placeholder |
| `note-thrift.png` | note | before a Now line, a pin's words, the notebook's Tonight (in the words), the phone's task card (48 px) | about 32 px beside 26 px words; 48 px on the phone | 208 x 208 | coloured in the file | the thrift find | placeholder |

### kind: a fact's kind, the notebook's bullets

| File | Family | Where it shows | On screen at 1080p | PNG | Colour | Must say at a glance | Status |
|---|---|---|---|---|---|---|---|
| `kind-owns.png` | kind | the bullets of the notebook's facts, the night's page and the phone's Notes | about 26 to 32 px | 144 x 144 | coloured in the file | what someone owns | placeholder |
| `kind-owns-his.png` | kind | the bullets of the notebook's facts, the night's page and the phone's Notes | about 26 to 32 px | 144 x 144 | coloured in the file | what someone owns (on his paper, his rim) | placeholder |
| `kind-said.png` | kind | the bullets of the notebook's facts, the night's page and the phone's Notes | about 26 to 32 px | 144 x 144 | coloured in the file | what was said | placeholder |
| `kind-said-his.png` | kind | the bullets of the notebook's facts, the night's page and the phone's Notes | about 26 to 32 px | 144 x 144 | coloured in the file | what was said (on his paper, his rim) | placeholder |
| `kind-secret.png` | kind | the bullets of the notebook's facts, the night's page and the phone's Notes | about 26 to 32 px | 144 x 144 | coloured in the file | a secret | placeholder |
| `kind-secret-his.png` | kind | the bullets of the notebook's facts, the night's page and the phone's Notes | about 26 to 32 px | 144 x 144 | coloured in the file | a secret (on his paper, his rim) | placeholder |
| `kind-when.png` | kind | the bullets of the notebook's facts, the night's page and the phone's Notes | about 26 to 32 px | 144 x 144 | coloured in the file | when they do it | placeholder |
| `kind-when-his.png` | kind | the bullets of the notebook's facts, the night's page and the phone's Notes | about 26 to 32 px | 144 x 144 | coloured in the file | when they do it (on his paper, his rim) | placeholder |
| `kind-where.png` | kind | the bullets of the notebook's facts, the night's page and the phone's Notes | about 26 to 32 px | 144 x 144 | coloured in the file | where someone is | placeholder |
| `kind-where-his.png` | kind | the bullets of the notebook's facts, the night's page and the phone's Notes | about 26 to 32 px | 144 x 144 | coloured in the file | where someone is (on his paper, his rim) | placeholder |
| `kind-who.png` | kind | the bullets of the notebook's facts, the night's page and the phone's Notes | about 26 to 32 px | 144 x 144 | coloured in the file | who they are to someone | placeholder |
| `kind-who-his.png` | kind | the bullets of the notebook's facts, the night's page and the phone's Notes | about 26 to 32 px | 144 x 144 | coloured in the file | who they are to someone (on his paper, his rim) | placeholder |

### furn: Arrange's furniture kinds

| File | Family | Where it shows | On screen at 1080p | PNG | Colour | Must say at a glance | Status |
|---|---|---|---|---|---|---|---|
| `furn-banquette.png` | furn | Arrange's strip: each furniture kind's card | about 60 px | 128 x 128 | coloured in the file | a wall booth | placeholder |
| `furn-bistro.png` | furn | Arrange's strip: each furniture kind's card | about 60 px | 128 x 128 | coloured in the file | a bistro table | placeholder |
| `furn-bookshelf.png` | furn | Arrange's strip: each furniture kind's card | about 60 px | 128 x 128 | coloured in the file | a bookshelf | placeholder |
| `furn-communal.png` | furn | Arrange's strip: each furniture kind's card | about 60 px | 128 x 128 | coloured in the file | a communal table | placeholder |
| `furn-counter.png` | furn | Arrange's strip: each furniture kind's card | about 60 px | 128 x 128 | coloured in the file | a window counter | placeholder |
| `furn-lamp.png` | furn | Arrange's strip: each furniture kind's card | about 60 px | 128 x 128 | coloured in the file | a floor lamp | placeholder |
| `furn-lounge.png` | furn | Arrange's strip: each furniture kind's card | about 60 px | 128 x 128 | coloured in the file | armchairs | placeholder |
| `furn-plant.png` | furn | Arrange's strip: each furniture kind's card | about 60 px | 128 x 128 | coloured in the file | a plant | placeholder |
| `furn-plantstand.png` | furn | Arrange's strip: each furniture kind's card | about 60 px | 128 x 128 | coloured in the file | a plant stand | placeholder |
| `furn-rug.png` | furn | Arrange's strip: each furniture kind's card | about 60 px | 128 x 128 | coloured in the file | a rug | placeholder |
| `furn-square.png` | furn | Arrange's strip: each furniture kind's card | about 60 px | 128 x 128 | coloured in the file | a square table | placeholder |

### item: the tickets' repair devices and the clock

| File | Family | Where it shows | On screen at 1080p | PNG | Colour | Must say at a glance | Status |
|---|---|---|---|---|---|---|---|
| `item-camera.png` | item | the tickets: the repair device or the clock | 44 px | 128 x 128 | coloured in the file | a film camera | placeholder |
| `item-clock.png` | item | the tickets: the repair device or the clock | 44 px | 128 x 128 | coloured in the file | a clock (time) | placeholder |
| `item-phone.png` | item | the tickets: the repair device or the clock | 44 px | 128 x 128 | coloured in the file | a phone | placeholder |
| `item-watch.png` | item | the tickets: the repair device or the clock | 44 px | 128 x 128 | coloured in the file | a pocket watch | placeholder |

### app: the phone's tiles, the Franchise pictures, the phone's own glyphs (app-glyph-*: drawn in code)

| File | Family | Where it shows | On screen at 1080p | PNG | Colour | Must say at a glance | Status |
|---|---|---|---|---|---|---|---|
| `app-cafe.png` | app | the phone's bar: each app's tile (RecapPhone) | 64 px | 128 x 128 | coloured in the file | the Café (Arrange) | placeholder |
| `app-franchise.png` | app | the phone's bar: each app's tile (RecapPhone) | 64 px | 128 x 128 | coloured in the file | Franchise: the next café | placeholder |
| `app-franchise-cafe-ace.png` | app | the Franchise app's picture (RecapPhone) | 150 x 150 | 176 x 176 | coloured in the file | Ace's café | placeholder |
| `app-franchise-cafe-second.png` | app | the Franchise app's picture (RecapPhone) | 150 x 150 | 176 x 176 | coloured in the file | the second café (greyed, its "2") | placeholder |
| `app-glyph-bag.png` | app | the Shop's header; a shop tile's picture before the sheet has one (RecapPhone) | 24 to 36 px | (made by Icons 1) | tinted by the game (draw it white) | shopping | drawn in code until Icons 1 bakes it (then: placeholder) |
| `app-glyph-bean.png` | app | the beans pack's tile before the sheet has its picture (RecapPhone) | 36 px | (made by Icons 1) | tinted by the game (draw it white) | a coffee bean | drawn in code until Icons 1 bakes it (then: placeholder) |
| `app-glyph-bean-crease.png` | app | drawn on the bean (RecapPhone) | 36 px | (made by Icons 1) | tinted by the game (draw it white) | the bean's crease | drawn in code until Icons 1 bakes it (then: placeholder) |
| `app-glyph-bubble.png` | app | Reviews' tile and money tile before the sheet has theirs (RecapPhone) | 34 to 36 px | (made by Icons 1) | tinted by the game (draw it white) | what people said | drawn in code until Icons 1 bakes it (then: placeholder) |
| `app-glyph-chair.png` | app | the Café tile and the guests' money tile before the sheet has theirs (RecapPhone) | 34 to 36 px | (made by Icons 1) | tinted by the game (draw it white) | the café's seats | drawn in code until Icons 1 bakes it (then: placeholder) |
| `app-glyph-cup.png` | app | the cups pack's tile before the sheet has its picture (RecapPhone) | 36 px | (made by Icons 1) | tinted by the game (draw it white) | paper cups | drawn in code until Icons 1 bakes it (then: placeholder) |
| `app-glyph-cup-lid.png` | app | drawn with the cup (RecapPhone) | 36 px | (made by Icons 1) | tinted by the game (draw it white) | a cup's lid | drawn in code until Icons 1 bakes it (then: placeholder) |
| `app-glyph-gear.png` | app | Settings' tile and an upgrade's before the sheet has theirs; your work's money tile (RecapPhone) | 34 to 36 px | (made by Icons 1) | tinted by the game (draw it white) | settings; work | drawn in code until Icons 1 bakes it (then: placeholder) |
| `app-glyph-house.png` | app | Franchise's header; the second café's mark (RecapPhone) | 24 px | (made by Icons 1) | tinted by the game (draw it white) | a café (Franchise) | drawn in code until Icons 1 bakes it (then: placeholder) |
| `app-glyph-moon.png` | app | Tonight (RecapPhone) | 36 px | (made by Icons 1) | tinted by the game (draw it white) | tonight | drawn in code until Icons 1 bakes it (then: placeholder) |
| `app-glyph-note.png` | app | Notes' header (RecapPhone) | 24 px | (made by Icons 1) | tinted by the game (draw it white) | notes | drawn in code until Icons 1 bakes it (then: placeholder) |
| `app-glyph-star.png` | app | the phone's stars (Franchise's bar, Tonight's road) and a star badge (RecapPhone) | 24 to 32 px | (made by Icons 1) | tinted by the game (draw it white) | a star | drawn in code until Icons 1 bakes it (then: placeholder) |
| `app-glyph-sun.png` | app | the pause phone's Today tile before the sheet has it (RecapPhone) | 36 px | (made by Icons 1) | tinted by the game (draw it white) | today | drawn in code until Icons 1 bakes it (then: placeholder) |
| `app-glyph-tick.png` | app | the thrift find's tile and money tile before the sheet has theirs (RecapPhone) | 34 to 36 px | (made by Icons 1) | tinted by the game (draw it white) | a find, done | drawn in code until Icons 1 bakes it (then: placeholder) |
| `app-notes.png` | app | the phone's bar: each app's tile (RecapPhone) | 64 px | 128 x 128 | coloured in the file | Notes | placeholder |
| `app-reviews.png` | app | the phone's bar: each app's tile (RecapPhone) | 64 px | 128 x 128 | coloured in the file | Reviews: what people said | placeholder |
| `app-settings.png` | app | the pause phone's bar: its tile (RecapPhone) | 64 px | 128 x 128 | coloured in the file | Settings | placeholder |
| `app-shop.png` | app | the phone's bar: each app's tile (RecapPhone) | 64 px | 128 x 128 | coloured in the file | the Shop | placeholder |
| `app-today.png` | app | the pause phone's bar: its tile (RecapPhone) | 64 px | 128 x 128 | coloured in the file | Today | placeholder |

### pack: the Shop's packs

| File | Family | Where it shows | On screen at 1080p | PNG | Colour | Must say at a glance | Status |
|---|---|---|---|---|---|---|---|
| `pack-beans.png` | pack | the Shop's tiles: the packs of cups and beans | 60 px | 128 x 128 | coloured in the file | a 1 kg bag of beans | placeholder |
| `pack-cups.png` | pack | the Shop's tiles: the packs of cups and beans | 60 px | 128 x 128 | coloured in the file | a sleeve of 20 cups | placeholder |

### upg: the Shop's upgrades

| File | Family | Where it shows | On screen at 1080p | PNG | Colour | Must say at a glance | Status |
|---|---|---|---|---|---|---|---|
| `upg-bench.png` | upg | the Shop's tiles: each upgrade, by what it does | 60 px | 128 x 128 | coloured in the file | Bigger Bench | placeholder |
| `upg-brush.png` | upg | the Shop's tiles: each upgrade, by what it does | 60 px | 128 x 128 | coloured in the file | Wide Brush: faster scrubbing | placeholder |
| `upg-driver.png` | upg | the Shop's tiles: each upgrade, by what it does | 60 px | 128 x 128 | coloured in the file | Magnetic Driver: faster screws | placeholder |
| `upg-machine.png` | upg | the Shop's tiles: each upgrade, by what it does | 60 px | 128 x 128 | coloured in the file | Faster Machine | placeholder |
| `upg-restock.png` | upg | the Shop's tiles: each upgrade, by what it does | 60 px | 128 x 128 | coloured in the file | Bulk Restock: bigger packs | placeholder |
| `upg-shelf.png` | upg | the Shop's tiles: each upgrade, by what it does | 60 px | 128 x 128 | coloured in the file | Shelf Space: another intake tray | placeholder |

### stat: the money card's tiles

| File | Family | Where it shows | On screen at 1080p | PNG | Colour | Must say at a glance | Status |
|---|---|---|---|---|---|---|---|
| `stat-finds.png` | stat | the money card on Reviews: each tile's picture | 48 px | 128 x 128 | coloured in the file | your finds' money | placeholder |
| `stat-guests.png` | stat | the money card on Reviews: each tile's picture | 48 px | 128 x 128 | coloured in the file | the guests' money | placeholder |
| `stat-reputation.png` | stat | the money card on Reviews: each tile's picture | 48 px | 128 x 128 | coloured in the file | reputation | placeholder |
| `stat-reviews.png` | stat | the money card on Reviews: each tile's picture | 48 px | 128 x 128 | coloured in the file | the reviews | placeholder |
| `stat-work.png` | stat | the money card on Reviews: each tile's picture | 48 px | 128 x 128 | coloured in the file | your work's money | placeholder |

### hud: the HUD's pictures (drawn in code until Icons 1)

| File | Family | Where it shows | On screen at 1080p | PNG | Colour | Must say at a glance | Status |
|---|---|---|---|---|---|---|---|
| `hud-bill.png` | hud | the bill flying to the jar and away from it, with its two ghosts (HudMoney) | 58 x 28 | (made by Icons 1) | coloured in the file | a banknote: money in | drawn in code until Icons 1 bakes it (then: placeholder) |
| `hud-cafe-front-dark.png` | hud | the little café at the end of the stars' road (HudCorners) | 26 x 24 | (made by Icons 1) | coloured in the file | the café, lights off | drawn in code until Icons 1 bakes it (then: placeholder) |
| `hud-cafe-front-lit.png` | hud | the same, fading in when it lights up (HudCorners) | 26 x 24 | (made by Icons 1) | coloured in the file | the café, lights on (the same drawing, lit) | drawn in code until Icons 1 bakes it (then: placeholder) |
| `hud-coin.png` | hud | the coin flying to the jar (HudMoney) | 22 x 22 | (made by Icons 1) | coloured in the file | a coin: a tip | drawn in code until Icons 1 bakes it (then: placeholder) |
| `hud-glow.png` | hud | every soft glow: behind the stars, the jar (120 px), the sun and the moon, the city's lamps (HudCorners, HudMoney, HudSky, HudCity) | 6 to 120 px | (made by Icons 1) | tinted by the game (draw it white) | a soft round light with no edge | drawn in code until Icons 1 bakes it (then: placeholder) |
| `hud-money-hanging-ring.png` | hud | the money board's two hanging rings (HudCorners) | 14 x 14 | (made by Icons 1) | tinted by the game (draw it white) | a brass ring | drawn in code until Icons 1 bakes it (then: placeholder) |
| `hud-paper-torn-foot.png` | hud | tiled along the foot of every ticket and the receipt (JobTicket, HudMoney) | 16 x 10 a tile | (made by Icons 1) | tinted by the game (draw it white) | torn paper: its teeth must meet at the left and right edges (it repeats) | drawn in code until Icons 1 bakes it (then: placeholder) |
| `hud-sign-chain-link.png` | hud | the HUD sign's two chain links (HudCorners) | 9 x 9 | (made by Icons 1) | tinted by the game (draw it white) | a brass link the sign hangs from | drawn in code until Icons 1 bakes it (then: placeholder) |
| `hud-sign-cup.png` | hud | the cup on the café's sign, both faces (HudCorners) | 26 x 22 | (made by Icons 1) | tinted by the game (draw it white) | a hot cup: the café | drawn in code until Icons 1 bakes it (then: placeholder) |
| `hud-sign-scroll.png` | hud | the scroll at the end of the sign's bracket (HudCorners) | 22 x 22 | (made by Icons 1) | tinted by the game (draw it white) | a brass scroll | drawn in code until Icons 1 bakes it (then: placeholder) |
| `hud-sparkle.png` | hud | the stars' glint running the road; the money's sparkles (HudCorners, HudMoney) | 12 x 12 to 16 x 16 | (made by Icons 1) | tinted by the game (draw it white) | a glint | drawn in code until Icons 1 bakes it (then: placeholder) |
| `hud-star.png` | hud | the café's five stars on the HUD (HudCorners) | 22 x 22 | (made by Icons 1) | tinted by the game (draw it white) | a star: faint until earned, gold when earned | drawn in code until Icons 1 bakes it (then: placeholder) |
| `hud-ticket-patience-ring.png` | hud | every ticket: the ring round the face, its grey track and its patience fill (JobTicket) | 52 x 52 | (made by Icons 1) | tinted by the game (draw it white) | how much patience is left: keep it a plain, even ring (the game fills it round from the top) | drawn in code until Icons 1 bakes it (then: placeholder) |
| `hud-tip-jar-back.png` | hud | the tip jar, its glass behind the money (HudMoney) | 48 x 60 | (made by Icons 1) | coloured in the file | the jar's back glass | drawn in code until Icons 1 bakes it (then: placeholder) |
| `hud-tip-jar-contents.png` | hud | the tip jar's money, shown from the bottom up by the day's takings (HudMoney) | 48 x 60 | (made by Icons 1) | coloured in the file | a jar full of money: fill its whole height (the game shows a share of it) | drawn in code until Icons 1 bakes it (then: placeholder) |
| `hud-tip-jar-front.png` | hud | the tip jar's front glass and label, over the money (HudMoney) | 48 x 60 | (made by Icons 1) | coloured in the file | the jar: glass and its label | drawn in code until Icons 1 bakes it (then: placeholder) |
| `hud-window-cloud.png` | hud | the clouds drifting past the HUD window (HudSky) | 64 x 27, 52 x 22 | (made by Icons 1) | tinted by the game (draw it white) | a cloud | drawn in code until Icons 1 bakes it (then: placeholder) |
| `hud-window-moon.png` | hud | the HUD window's moon at night (HudSky) | 12 x 12 | (made by Icons 1) | tinted by the game (draw it white) | the moon | drawn in code until Icons 1 bakes it (then: placeholder) |
| `hud-window-sun.png` | hud | the HUD window's sun, moving with the hour (HudSky) | 15 x 15 | (made by Icons 1) | tinted by the game (draw it white) | the sun | drawn in code until Icons 1 bakes it (then: placeholder) |

### bark: the badges over heads, her mark, the bubble's tail (drawn in code until Icons 1)

| File | Family | Where it shows | On screen at 1080p | PNG | Colour | Must say at a glance | Status |
|---|---|---|---|---|---|---|---|
| `bark-badge-burst.png` | bark | a badge over a head: furious, walking out | 58 / 80 | (made by Icons 1) | coloured in the file | angry | drawn in code until Icons 1 bakes it (then: placeholder) |
| `bark-badge-cloud.png` | bark | a badge over a head: it came back unfixed | 58 / 80 | (made by Icons 1) | coloured in the file | gloomy | drawn in code until Icons 1 bakes it (then: placeholder) |
| `bark-badge-cup.png` | bark | a badge over a head: a drink wanted or given | 58 / 80 | (made by Icons 1) | coloured in the file | a drink | drawn in code until Icons 1 bakes it (then: placeholder) |
| `bark-badge-dots.png` | bark | a badge over a head: so-so, let down | 58 / 80 | (made by Icons 1) | coloured in the file | hmm | drawn in code until Icons 1 bakes it (then: placeholder) |
| `bark-badge-drop.png` | bark | a badge over a head: getting frustrated | 58 / 80 | (made by Icons 1) | coloured in the file | sweating | drawn in code until Icons 1 bakes it (then: placeholder) |
| `bark-badge-heart.png` | bark | a badge over a head (Juice.Emote): a perfect repair | 58 (first person), 80 (from above) | (made by Icons 1) | coloured in the file | loved it | drawn in code until Icons 1 bakes it (then: placeholder) |
| `bark-badge-mess.png` | bark | the badge over a messy table until it's cleared (Juice.Mark) | 46 (first person), 64 (from above) | (made by Icons 1) | coloured in the file | a mess here: clear it | drawn in code until Icons 1 bakes it (then: placeholder) |
| `bark-badge-star.png` | bark | a badge over a head: a good repair | 58 / 80 | (made by Icons 1) | coloured in the file | pleased | drawn in code until Icons 1 bakes it (then: placeholder) |
| `bark-badge-tick.png` | bark | a badge over a head, and over the fixed thrift find (Juice.Mark) | 58 / 80; 46 / 64 on a find | (made by Icons 1) | coloured in the file | reassured; done | drawn in code until Icons 1 bakes it (then: placeholder) |
| `bark-bubble-tail.png` | bark | every speech bubble's tail, and the choosing arrow (Barks) | 10 x 18 | (made by Icons 1) | tinted by the game (draw it white) | a pointer: draw it pointing right | drawn in code until Icons 1 bakes it (then: placeholder) |
| `bark-notice-fill.png` | bark | the same mark's fill, rising from the bottom as she notices (NoticeMark) | 54 x 54 | (made by Icons 1) | tinted by the game (draw it white) | keep it the disc inside the rim, plain: the game fills it amber from the bottom | drawn in code until Icons 1 bakes it (then: placeholder) |
| `bark-notice-paper.png` | bark | Grace's mark beside her head at night: the paper disc under the "?" (NoticeMark) | 54 x 54 | (made by Icons 1) | coloured in the file | she might notice you | drawn in code until Icons 1 bakes it (then: placeholder) |

### mark: the sparks, the bench card's marks, the job tag, the stamp, the night's arrow, the lessons (drawn in code until Icons 1)

| File | Family | Where it shows | On screen at 1080p | PNG | Colour | Must say at a glance | Status |
|---|---|---|---|---|---|---|---|
| `mark-bench-check.png` | mark | the bench card: a done step's tick, and the finished card's tick (BenchCards) | 12 px; 40 px | (made by Icons 1) | tinted by the game (draw it white) | done | drawn in code until Icons 1 bakes it (then: placeholder) |
| `mark-bench-flip-arrow.png` | mark | the bench card: the step that wants the device flipped (BenchCards) | 16 x 16 | (made by Icons 1) | tinted by the game (draw it white) | flip it over | drawn in code until Icons 1 bakes it (then: placeholder) |
| `mark-dust-mote.png` | mark | the brush's puff of dust, the cloth's motes (Juice.Dust) | 14 to 48 px | (made by Icons 1) | tinted by the game (draw it white) | a soft round mote with no edge | drawn in code until Icons 1 bakes it (then: placeholder) |
| `mark-fixed-stamp-frame.png` | mark | the rubber frame of the FIXED stamp slammed on a finished repair (FixedStamp) | 204 x 98 | (made by Icons 1) | tinted by the game (draw it white) | a worn rubber stamp's frame | drawn in code until Icons 1 bakes it (then: placeholder) |
| `mark-job-tag-disc.png` | mark | the job's colour tag over a device, its paper rim and its colour dot (JobMarker; a world sprite, one unit across) | about 15 px wide | (made by Icons 1) | tinted by the game (draw it white) | this one is that customer's (the game colours it) | drawn in code until Icons 1 bakes it (then: placeholder) |
| `mark-job-tag-price.png` | mark | the "$" on a thrift find's tag (JobMarker; mipmapped) | about 9 px tall | (made by Icons 1) | tinted by the game (draw it white) | for sale | drawn in code until Icons 1 bakes it (then: placeholder) |
| `mark-lesson-doors.png` | mark | the lesson card's picture: Doors (LessonCard) | 160 x 160 | (made by Icons 1) | coloured in the file | a door left ajar | drawn in code until Icons 1 bakes it (then: placeholder) |
| `mark-lesson-feet.png` | mark | the lesson card's picture: Soft feet (LessonCard) | 160 x 160 | (made by Icons 1) | coloured in the file | walking quietly | drawn in code until Icons 1 bakes it (then: placeholder) |
| `mark-lesson-nerve.png` | mark | the lesson card's picture: Nerve (LessonCard) | 160 x 160 | (made by Icons 1) | coloured in the file | keeping a straight face | drawn in code until Icons 1 bakes it (then: placeholder) |
| `mark-lesson-star.png` | mark | the lesson card's picture when a lesson has none of its own (LessonCard) | 160 x 160 | (made by Icons 1) | coloured in the file | a lesson learned | drawn in code until Icons 1 bakes it (then: placeholder) |
| `mark-night-arrow.png` | mark | the night's arrow to tonight's place, the amber dart (NightPointer) | 72 x 72 | (made by Icons 1) | tinted by the game (draw it white) | go this way | drawn in code until Icons 1 bakes it (then: placeholder) |
| `mark-night-arrow-rim.png` | mark | the same arrow's dark rim, under the dart (NightPointer) | 72 x 72 | (made by Icons 1) | tinted by the game (draw it white) | the dart's outline, a little bigger | drawn in code until Icons 1 bakes it (then: placeholder) |
| `mark-spark.png` | mark | sparks from a point: a part fitted, grime gone, a repair done (Juice.Sparkle) | 10 to 40 px | (made by Icons 1) | tinted by the game (draw it white) | a spark | drawn in code until Icons 1 bakes it (then: placeholder) |

### photo: the notebook's drawings (drawn in code; a file only where a subject has no photo)

| File | Family | Where it shows | On screen at 1080p | PNG | Colour | Must say at a glance | Status |
|---|---|---|---|---|---|---|---|
| `photo-alley.png` | photo | the notebook's picture of the bins (the night's page 100 px, the phone's Notes 36 to 40 px), only while the subject has no photo in UI/NotePhotos | 36 to 100 px | 128 x 128 | coloured in the file | the bins | drawn in code; baked by Icons 1 only if the subject has no photo |
| `photo-backdoor.png` | photo | the notebook's picture of the café's back door (the night's page 100 px, the phone's Notes 36 to 40 px), only while the subject has no photo in UI/NotePhotos | 36 to 100 px | 128 x 128 | coloured in the file | the café's back door | drawn in code; baked by Icons 1 only if the subject has no photo |
| `photo-barnaby.png` | photo | the notebook's picture of Barnaby, Grace's gnome (the night's page 100 px, the phone's Notes 36 to 40 px), only while the subject has no photo in UI/NotePhotos | 36 to 100 px | 128 x 128 | coloured in the file | Barnaby, Grace's gnome | drawn in code; baked by Icons 1 only if the subject has no photo |
| `photo-cafe.png` | photo | the notebook's picture of Ace's café (the night's page 100 px, the phone's Notes 36 to 40 px), only while the subject has no photo in UI/NotePhotos | 36 to 100 px | 128 x 128 | coloured in the file | Ace's café | drawn in code; baked by Icons 1 only if the subject has no photo |
| `photo-cones.png` | photo | the notebook's picture of the road works' cones (the night's page 100 px, the phone's Notes 36 to 40 px), only while the subject has no photo in UI/NotePhotos | 36 to 100 px | 128 x 128 | coloured in the file | the road works' cones | drawn in code; baked by Icons 1 only if the subject has no photo |
| `photo-corner.png` | photo | the notebook's picture of his corner (the night's page 100 px, the phone's Notes 36 to 40 px), only while the subject has no photo in UI/NotePhotos | 36 to 100 px | 128 x 128 | coloured in the file | his corner | drawn in code; baked by Icons 1 only if the subject has no photo |
| `photo-crate.png` | photo | the notebook's picture of his crate (the night's page 100 px, the phone's Notes 36 to 40 px), only while the subject has no photo in UI/NotePhotos | 36 to 100 px | 128 x 128 | coloured in the file | his crate | drawn in code; baked by Icons 1 only if the subject has no photo |
| `photo-cups.png` | photo | the notebook's picture of Grace's reunion cups (the night's page 100 px, the phone's Notes 36 to 40 px), only while the subject has no photo in UI/NotePhotos | 36 to 100 px | 128 x 128 | coloured in the file | Grace's reunion cups | drawn in code; baked by Icons 1 only if the subject has no photo |
| `photo-grace.png` | photo | the notebook's picture of Grace (the night's page 100 px, the phone's Notes 36 to 40 px), only while the subject has no photo in UI/NotePhotos | 36 to 100 px | 128 x 128 | coloured in the file | Grace | drawn in code; baked by Icons 1 only if the subject has no photo |
| `photo-gracehouse.png` | photo | the notebook's picture of Grace's house (the night's page 100 px, the phone's Notes 36 to 40 px), only while the subject has no photo in UI/NotePhotos | 36 to 100 px | 128 x 128 | coloured in the file | Grace's house | drawn in code; baked by Icons 1 only if the subject has no photo |
| `photo-lodger.png` | photo | the notebook's picture of the man at the bins (the night's page 100 px, the phone's Notes 36 to 40 px), only while the subject has no photo in UI/NotePhotos | 36 to 100 px | 128 x 128 | coloured in the file | the man at the bins | drawn in code; baked by Icons 1 only if the subject has no photo |
| `photo-neighbours.png` | photo | the notebook's picture of the neighbours' houses (the night's page 100 px, the phone's Notes 36 to 40 px), only while the subject has no photo in UI/NotePhotos | 36 to 100 px | 128 x 128 | coloured in the file | the neighbours' houses | drawn in code; baked by Icons 1 only if the subject has no photo |
| `photo-officer.png` | photo | the notebook's picture of the Officer (the night's page 100 px, the phone's Notes 36 to 40 px), only while the subject has no photo in UI/NotePhotos | 36 to 100 px | 128 x 128 | coloured in the file | the Officer | drawn in code; baked by Icons 1 only if the subject has no photo |
| `photo-someone.png` | photo | the notebook's picture of a regular (no face of their own) (the night's page 100 px, the phone's Notes 36 to 40 px), only while the subject has no photo in UI/NotePhotos | 36 to 100 px | 128 x 128 | coloured in the file | a regular (no face of their own) | drawn in code; baked by Icons 1 only if the subject has no photo |

### tool: the bench's tool, part and cover icons (the Blender lead's renders)

| File | Family | Where it shows | On screen at 1080p | PNG | Colour | Must say at a glance | Status |
|---|---|---|---|---|---|---|---|
| `tool-brush.png` | tool | the bench's step cards: the step's tool or part (BenchCards) | 32 to 50 px | 256 x 256 | coloured in the file | brush the dust off | placeholder (the Blender lead's render) |
| `tool-cloth.png` | tool | the bench's step cards: the step's tool or part (BenchCards) | 32 to 50 px | 256 x 256 | coloured in the file | wipe it clean | placeholder (the Blender lead's render) |
| `tool-cover.png` | tool | the bench's step cards: the step's tool or part (BenchCards) | 32 to 50 px | 256 x 256 | coloured in the file | the cover | placeholder (the Blender lead's render) |
| `tool-cover-phone.png` | tool | the bench's step cards: the step's tool or part (BenchCards) | 32 to 50 px | 256 x 256 | coloured in the file | the phone's back cover | placeholder (the Blender lead's render) |
| `tool-cover-watch.png` | tool | the bench's step cards: the step's tool or part (BenchCards) | 32 to 50 px | 256 x 256 | coloured in the file | the watch's back plate | placeholder (the Blender lead's render) |
| `tool-dust.png` | tool | the bench's step cards: the step's tool or part (BenchCards) | 32 to 50 px | 256 x 256 | coloured in the file | the dust is still on it: brush or wipe it off for Perfect (call 3) | placeholder (the brush's render with dust motes painted over it in PIL, 9 Nov 2026) |
| `tool-new-part.png` | tool | the bench's step cards: the step's tool or part (BenchCards) | 32 to 50 px | 256 x 256 | coloured in the file | a new part | placeholder (the Blender lead's render) |
| `tool-part-camera.png` | tool | the bench's step cards: the step's tool or part (BenchCards) | 32 to 50 px | 256 x 256 | coloured in the file | the camera's new part | placeholder (the Blender lead's render) |
| `tool-part-phone.png` | tool | the bench's step cards: the step's tool or part (BenchCards) | 32 to 50 px | 256 x 256 | coloured in the file | the phone's new part | placeholder (the Blender lead's render) |
| `tool-part-watch.png` | tool | the bench's step cards: the step's tool or part (BenchCards) | 32 to 50 px | 256 x 256 | coloured in the file | the watch's new part | placeholder (the Blender lead's render) |
| `tool-pry.png` | tool | the bench's step cards: the step's tool or part (BenchCards) | 32 to 50 px | 256 x 256 | coloured in the file | pry it open | placeholder (the Blender lead's render) |
| `tool-screw.png` | tool | the bench's step cards: the step's tool or part (BenchCards) | 32 to 50 px | 256 x 256 | coloured in the file | a screw | placeholder (the Blender lead's render) |
| `tool-screwdriver.png` | tool | the bench's step cards: the step's tool or part (BenchCards) | 32 to 50 px | 256 x 256 | coloured in the file | unscrew | placeholder (the Blender lead's render) |
| `tool-tweezers.png` | tool | the bench's step cards: the step's tool or part (BenchCards) | 32 to 50 px | 256 x 256 | coloured in the file | pick it out | placeholder (the Blender lead's render) |

## Pictures that stay drawn in code (and why)

These aren't flat pictures, or can't be one file without changing how they look this round:

| What | Where | Why it stays in code |
|---|---|---|
| the skin's rounded plate, soft shadow and circle | `UiSkin` | the primitives every panel is cut from (9-sliced, tinted): not pictures |
| the phone's plates, outline ring, focus ring and circle | `RecapPhone.MakeSprites` | the phone's skin, 9-sliced at its corner radius |
| a ring or a disc of any other size | `HudArt.Ring`, `HudArt.Disc` | primitives for any size (their four uses are files: the chain links, the money rings, the patience ring, the sun) |
| the HUD window's frame, gilt, glass shadow, reflections and stars | `HudSky` | drawn to the window's own box and tinted by the hour (Later, with the city) |
| the HUD window's city layers (about 15 a city) | `HudCity` | re-tinted by the hour, layer by layer (Later: tinted PNGs) |
| the sky's gradient | `HudGradient` | vertex colours that follow the clock: no picture |
| the money board | `HudMoney.BoardSprite` | drawn for each height it takes (Later: one 9-slice file) |
| the notebook's street maps | `NotePhotos.Map` | turned the way the overhead camera looks, tonight's street lit (a `map_<key>.png` in UI/NotePhotos already replaces one) |
| the fixed stamp's ink fleck | `FixedStamp.FleckSprite` | a soft dot |
| the pour ring and the hold ring | `BeverageStation.RingSprite` | a ring the pour and the hold fill; the machine is redone in Round 2 |
| Arrange's chevrons and hold ring | `ArrangeUI` | the strip's arrows and a hold fill: chrome, not pictures |
| Arrange's stand ring, planner's page and turn arrow | `ArrangeGhost` | textures of world quads with mipmaps (the planner's look), not sprites |
| the pad's cursor ring | `PadCursor` | drawn at the size the cursor asks |
| the start screen's vignette | `TitleMenuUI` | a full-screen falloff |
| the lit rooms' glow at night | `NightHomes` | a material's gradient |
| the till's display | `TillDisplay` | a drawing surface copied from the till's own picture |
| the screw hole | `Screw.DrawnHole` | already a file first (`Assets/Data/Resources/Bench/BT_ScrewHole.png`); this is its fallback |
| the grime, dust and fingerprints | `GrimeSpot`, `DeviceGrime` | Builder E's this round: PNG tiles under `Assets/Art/Grime/` (their lines below) |
| the support call's handset | `SupportCallIcon` | a vector mesh, not a texture: a dark disc and a handset tinted by the call's phase, waves only while ringing; as files it would be three Images with softer edges: a visible change (Later) |
| the guide pin's and the "You" pin's pointer | `UiPins.Pointer` | Builder A removes both pins this round, so it isn't baked |

## Other builders' pictures (this round)

<!-- other builders: kept by hand (art_placeholders.py keeps this section as it is) -->
Lines the other builders send (D keeps this list). Their files live with their work, not in the icons' folder.

| File | Builder | Where it shows | On screen at 1080p | PNG | Colour | Must say | Status |
|---|---|---|---|---|---|---|---|
| `Assets/Art/Resources/Marks/marker-ring.png` | A | the floor marker's ring on the floor (Day 1's four moments, a new station's first use); the column's colours are the shader's (`FloorMarker.shader`), no file | about 0.6 m across: from above and in first person | 256 x 256 | tinted by the game (draw it white; a 10 % rim with a half-alpha outer glow and a 22 % fill) | `Assets/Art/Resources/Marks/` (a Resources folder: loaded by name) | placeholder (A, 8 Nov 2026; `Tools/UI/draw_floor_marker.py`) |
| the floor marker's column | A | the column of light over the ring | 1.3 m tall | a shader, no texture (`FloorMarker.shader`) | | | (A's report says if a texture comes) |
| `Assets/Art/Grime/Resources/Grime/Dust_Fine.png` | E | the dust coat's fine dust: a light haze with specks and grit; RGB its shade round white (the game tints it warm grey), A its density; tiles over 40 mm | on every dirty device: the close-up, carried, from above | 512 x 512 RGBA | tinted by the game | `Assets/Art/Grime/Resources/Grime/` (loaded by name; keep the name and size) | placeholder (E, 8 Nov 2026; `Tools/Blender/draw_grime_tiles.py`) |
| `Assets/Art/Grime/Resources/Grime/Lint.png` | E | lint fibres on the coat: a few pale bent fibres; A the fibre, RGB its cream; tiles over 80 mm | the same | 512 x 512 RGBA | coloured in the file | the same folder | placeholder (E) |
| `Assets/Art/Grime/Resources/Grime/Grime_Tint.png` | E | the warm-brown tint the coat gathers toward edges and corners; RGB the brown, A where it lies; tiles over 60 mm | the same | 256 x 256 RGBA | coloured in the file | the same folder | placeholder (E) |
| `Assets/Art/Grime/Resources/Grime/Fingerprint_1.png`, `_2`, `_3` | E | one real print each (a right loop, a whorl, a partial left loop), upright, the oval 0.45 of the square tall; RGB the grease's grey, A the grease | a smudge spot on glass or a lens (the cloth's job) | 256 x 256 RGBA | coloured in the file | the same folder | placeholder (E) |
| `Assets/Art/Grime/Resources/Grime/Dust_Patch_1.png`, `_2` | E | a patch of dust: an irregular blob, thicker and darker in the middle, grain and flecks; RGB brown-grey, A density | a dust spot (the brush's job) | 128 x 128 RGBA | coloured in the file | the same folder | placeholder (E) |
| `Assets/Art/Grime/Resources/Grime/Grime_Caked_1.png`, `_2` | E | caked grime for a seam or a port: dense, dark, a crusty edge, cracks; RGB dark brown, A density | a caked spot in a seam or round a port (the brush's job) | 128 x 128 RGBA | coloured in the file | the same folder | placeholder (E) |
<!-- end of the other builders' section -->

## The notebook's photos (in `Assets/Data/Resources/UI/NotePhotos/`, not in the icons' folder)

On his Mac the Notebook pictures 1 step photographed 12 of the 13 subjects from the game's own models (256 x 256, the night's
page at 100 px and the phone's Notes at 36 to 40 px, coloured in the file). Draw over any of them there, same name: the step
never overwrites a picture it didn't make. A subject with no photo shows its drawing, `photo/photo-<key>.png` above.

| File | Shows |
|---|---|
| `grace.png` (in UI/NotePhotos) | Grace |
| `lodger.png` (in UI/NotePhotos) | the man at the bins |
| `officer.png` (in UI/NotePhotos) | the Officer |
| `neighbours.png` (in UI/NotePhotos) | the neighbours' houses |
| `gracehouse.png` (in UI/NotePhotos) | Grace's house |
| `backdoor.png` (in UI/NotePhotos) | the café's back door |
| `alley.png` (in UI/NotePhotos) | the bins |
| `corner.png` (in UI/NotePhotos) | his corner |
| `cafe.png` (in UI/NotePhotos) | Ace's café |
| `barnaby.png` (in UI/NotePhotos) | Barnaby, Grace's gnome |
| `cups.png` (in UI/NotePhotos) | Grace's reunion cups |
| `crate.png` (in UI/NotePhotos) | his crate |

## Other picture files in the project (not icons)

- `Assets/Art/UI/Furniture/furn_rug.png`, `furn_plantstand.png`, `furn_lamp.png`, `furn_bookshelf.png`: Round 4 F's décor pictures
  on the furniture assets (`FurnitureDefinition.picture`); the game shows the sheet's `furn-*.png` instead (Later: drop them).
- `Assets/Data/Resources/Bench/BT_ScrewHole.png`: the bench's screw-hole decal, a texture on (`BT_GrimeDust.png` and `BT_Fingerprints.bytes` are retired by E's tiles above; delete them once nothing reads them)
  the devices, not icons.
