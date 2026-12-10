# Cozy Corner — manual test list

Build under test: `Builds/WebGL` (served at <http://127.0.0.1:8123/> while the local server runs).
Every item says what you should see. If something looks wrong, note the item number, browser and a
screenshot — that is enough for a fix.

Legend: **[S]** smoke test (do these first, ~5 minutes), **[F]** full pass.

---

## 1. Load and start

1. **[S]** Open the URL in Chrome. Dark loading screen with `COZY CORNER`, an orange progress bar and a
   percentage; it reaches `ready` and fades on its own.
2. **[S]** Behind it the room is already rendered from the doorway and the title card dims it:
   `COZY CORNER`, subtitle, controls and `CLICK TO STEP INSIDE`.
3. **[S]** Click once. The card disappears, the mouse is captured (no visible cursor) and the room is
   at normal brightness.
4. Reload: same behaviour, no flash of an empty/black canvas after loading.
5. Press `Esc`: the mouse is released. Click anywhere in the canvas: the mouse is captured again and
   mouse look works.

## 2. Movement and camera

6. **[S]** `W` walks forward, `S` back, `A`/`D` strafe. Speed feels like a calm walk.
7. Hold `Shift` — clearly faster, still controllable.
8. Mouse look is smooth, no jitter, no inverted axes, no drift when the mouse stops.
9. Walk into every wall, the half wall, the fireplace and the bed: you slide along them, never clip
   through, never get stuck, and cannot leave the apartment.
10. Walk through the arch into the bedroom; head height stays the same and you do not catch on the
    arch or floor pieces.
11. Look straight down and up: near geometry does not clip through the camera, the pitch stops before
    flipping over.
12. Walk over the thresholds, the living-room rug, the bedroom rug and the doormat: no bouncing or
    falling.
13. **The apartment is now 10 × 8 m (≈9.8 × 7.8 m inside).** Walk the full perimeter of both rooms:
    the extra depth is walkable, walls meet at the corners with no gaps, and the divider runs the full
    length with the arch around the middle.
14. The camera **never moves on its own**: not when aiming, not when a panel opens, not when picking.
    Only walking/looking moves it.

## 3. Highlight and prompt

15. **[S]** Aim at the sofa: the whole sofa lifts with a warm tint, the crosshair grows slightly and a
    dark pill reads `E  Sofa`.
16. Aim at empty space: the pill disappears and the sofa returns to its normal colour immediately.
17. **[S]** Aim at a wall: only the **single wall panel under the crosshair** gets a faint, cool lift —
    not the whole wall, not the room. Move the crosshair one panel across: the highlight moves with it.
18. Aim at the floor: the 2 m tile under the crosshair lifts faintly, the surrounding tiles stay
    normal.
19. Aim at the ceiling: one ceiling tile lifts faintly and the pill says `E  Ceiling light`.
20. Aim at the small switch plate beside the front door: the plate itself lifts (stronger than a wall)
    and the pill says `E  Ceiling light`.
21. Aim at a window (frame/glass), the front door, a lamp, the fan and the bedroom furniture: each is
    highlighted as a whole object and names itself in the pill.
22. Aim at an object from further than about 3.4 m: no prompt, no highlight. Step closer and it
    appears.
23. Highlight spacing: nothing else in the scene changes colour while an object is highlighted, and
    no material stays tinted after you look away.

## 4. Panel flow (no camera move)

24. **[S]** `E` on the sofa: the camera does **not** move; the bottom panel grows with the title
    `Sofa`, the hint `E or ESC to close`, and a row of picture chips. The sofa stays highlighted.
25. Pick the loveseat: the world changes behind the panel immediately, the toast at the top names the
    pick, the chip stays selected, and the camera is still exactly where it was.
26. Press `E`: the panel closes, the highlight clears and the mouse is captured again.
27. Open another object and close with `Esc`: same result, and the camera has not drifted.
28. Open a panel and try to walk: movement is blocked while the panel is open, and the view cannot
    drift.
29. Press a number with no chip (e.g. `9` on the 2-chip sofa row): nothing happens, no errors, panel
    stays open.
30. Click a chip with the mouse: it selects, the panel remains, the chip stays selected.
31. In `Paintwork`, numbers `1`–`6` choose paint colours; `7`–`9` choose the first three wall
    surfaces (the rest are click-only). In `Flooring`, `1`–`6` choose finishes, `7`–`9` the first
    three colour moods.
32. Re-open a panel you already changed: the chosen chip is the one shown as selected.
33. Close a panel while standing against a wall: no clipping, no fall, camera returns to normal eye
    height.

## 5. Swaps

For each, open it, pick every option in turn, and confirm the world changes immediately, the toast
reads the object and option name, and the panel keeps the picked chip highlighted.

34. **[S]** `Sofa` — Three seat / Loveseat.
35. **[S]** `Paintwork` — Paint colour: Warm white, Oat, Sage, Clay, Dusk, Olive. Every wall,
    half wall, divider and corner trim changes together.
36. **[S]** `Paintwork` — Wall surface: Paint, PaintDado, Stripes, Dots, TileLower, Brick. Pattern
    scale reads correctly, no seams at corners, and the pattern stays correct after changing paint
    and back.
37. **[S]** `Flooring` — Planks, Herringbone, SquareTile, HexTile, Terrazzo, Carpet. The tile under
    your feet changes with no hole, and the floor still collides.
38. `Flooring` — Colour mood: Honey, Sage, Walnut, Linen. Furniture and floor shift palette together,
    then the chosen floor finish is still the chosen finish.
39. `Armchair` — Wingback / Rocking chair / Pouf / Floor cushion.
40. `CoffeeTable` — Coffee table / Footstool / Side table.
41. `Rug` — Large rug / Braided oval / Round rug / Sheepskin / Runner.
42. `Fireplace` — Mantel fireplace / Low bookcase / Sideboard.
43. `LivingPlant` — Monstera / Olive tree / Cactus / Succulents.
44. `LivingArt` — Gallery wall / One print / Small print; pieces sit on the wall, not floating.
45. `Bed` — Double bed / Single bed; both clear the east wall and the bedroom door path, and the
    bedside table + lamp stay beside the bed.
46. `Wardrobe` — Double / Narrow / Tall chest; nothing pokes over the half wall into the living room.
47. `BedroomArt` and `BedroomPlant` — every option.
48. `Window` on each of the three windows — Sash / Casement / Frosted. The frame stays in the wall
    opening with no gap, from the room and from close up.
49. `Front door` — Panel / Plank / Glazed / French. It stays closed, flush in the frame, and you
    cannot walk through it.

## 6. Lamps, switches, fan and time of day

50. `Floor lamp`, `Table lamp`, `Bedside lamp`: On lights the bulb and spills light on nearby
    surfaces; Off darkens the bulb but keeps the shade shape visible.
51. `Ceiling light` from the wall switch by the door and from the fixture: On/Off works from both, and
    the room visibly brightens/darkens.
52. `Bedroom pendant`: On/Off.
53. `Ceiling light` → Time of day: Day / Evening / Night. Sun angle/colour, sky, ambient and volume
    change; lamps switch on for Evening/Night and back off for Day.
54. After Day → Night → Day, your paint, floor finish and furniture picks are unchanged, and the
    highlight still works on all of them.
55. `Desk fan`: On — blades spin and the head oscillates; Off — it stops. Toggle several times: it
    never drifts off the sideboard.

## 7. The enlarged room — layout and feel

56. **[S]** From the doorway: the bigger room still reads as a cosy apartment, no missing surfaces,
    no magenta, no black holes, no z-fighting stripes on walls or floor.
57. All furniture sits on the floor (no floating legs, no sinking props). In particular the bedside
    lamp sits **on** the bedside table by the bed, not floating.
58. Art hangs on walls, curtains reach the rods, plants sit in their pots, the floor mirror leans
    against the divider without intersecting it.
59. The three windows are still centred in their wall openings and the curtains line up with them;
    no window is half-covered by a wall piece after the resize.
60. The arch and half wall meet the north and south walls cleanly; walking through the arch never
    shows a gap into the void.
61. Nothing flickers or pops when moving, and nothing changes brightness suddenly when a highlight
    appears or clears.
62. UI legibility: title, prompt, toast and chips are readable against bright and dark views, and the
    panel sits at the bottom without blocking the object you are changing (look up slightly for tall
    furniture if you need to).
63. Resize the browser (half screen and full screen): crosshair, pill and panel stay correctly
    positioned and crisp.
64. Text is crisp at 100% and 150% Windows display scaling.

## 8. Performance and delivery

65. **[S]** With the browser performance monitor open, the demo is smooth (target 60 fps; report if it
    is visibly choppy).
66. Walk the whole apartment while turning: no stutter when new geometry appears, and no long hitch
    when opening a panel with many chips (`Rug`, `Flooring`).
67. Run it for a couple of minutes and change several things: memory and frame rate stay stable.
68. Refresh: the demo returns in its default state (nothing is saved). Close and reopen the tab: no
    console errors.
69. Load the same URL in Edge: same loading screen, controls and look.
70. If available, load in Firefox: same behaviour (WebGL 2).
71. Unzip `Builds/CozyCorner-WebGL.zip` into a different folder, serve it with
    `python -m http.server`, and confirm it runs — proves the delivered folder is self-contained.
72. Open the build from another machine on the LAN (`http://<your-ip>:8123/`): loads and plays.

---

## Known intentional behaviour (not bugs)

- The front door never opens; only its style changes.
- There are no realtime shadows (WebGL limitation of the pack shaders — see README).
- The room does not persist changes between reloads.
- The exterior is deliberately not modelled; windows show a simple sky.
- One click is required to capture the mouse — browsers do not allow it before a user gesture.
- The camera deliberately never moves when a panel opens; this is the new flow, not a missing
  feature.

## How to report

For each failed item send: item number, browser + version, what you expected, what happened, and a
screenshot. Items 1–3, 15–17, 24–26, 34–37 and 50–53 are the ones that block a usable demo;
everything else is polish.
