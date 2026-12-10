# Changelog

## 1.2.1

- Walk and Run: the feet travel on their own tracks under the hips, the knees bend over the feet, and long skirts, robes and aprons move as one panel.

## 1.2.0

- Six new procedural rigged characters with LOD1 meshes and animations, a free update: parent, child, grandparent, barista, cat and dog. Four Humanoid rigs (22 bones) and two Generic rigs, LOD0 and LOD1, procedural, with prefabs, Animator controllers (`Speed` blends Idle, Walk and Run, role clips are triggers, Sit and Sleep hold) and the `CI_Characters_Demo` scene. They use only the palette cells that are the same in all four themes. See the Characters section of the README.
- `CICharacterDemo`, a small component that walks a character between two points or holds a Sit or Sleep clip.
- Clips: Idle and Walk for all, Run for the child, the cat and the dog, Talk for the four people, Sweep (parent), Stir (barista), Sit (grandparent and cat), Sleep and Eat (cat), Eat (dog). No combat clips.
- The characters are models, not a simulation: nothing places or moves them for you.

## 1.0.1

- Fixed flickering surfaces on 123 models. No two visible faces of a model lie in one plane any more, so stripes no longer crawl over doors, drawer fronts, table tops, picture frames and the like as the camera moves. Some parts moved by up to 5 mm; nothing that stood on the floor, hung on the wall or met the next shell piece moved off it.
- The linen cabinet's middle is now an open niche, so its folded towels and wicker baskets show.

## 1.0.0 (initial release)

- 339 low poly models: eight rooms (bedroom, kitchen, living room, bakery, cafe, office, bathroom, kids room), decor, and 45 modular shell pieces (walls, floors, ceilings, windows, doors and trims on a 0.5 m grid).
- 4 themes (Honey, Sage, Walnut, Linen) that recolour every model at once, with a 0.6 second fade through `ThemeController`.
- 6 wall finishes, 6 floor finishes and 16 tiling patterns.
- Runtime builder (`RoomBuilder`): catalogue, ghost preview, grid and wall snapping, surfaces, pick up and move, delete, 200 steps of undo and redo, and save and load to JSON. `RoomShell` with Bake Room Shell and Validate Room Shell in the editor, the `Cutaway` view, and Import Layout JSON.
- 3 lighting presets (Day, Evening, Night) with lamps and two shadowed spot lamps, through `LightingController`.
- The Furnish the Room demo with eight furnished example rooms, a showcase scene and three gallery scenes.
- 6 materials and the shaders `CozyInteriors/Soft`, `/Emissive`, `/Glass` and `/Grid`. The shared Low Poly Shader Toolkit core ships beside the pack.
- Models for other engines as a separate download (FBX, GLB, palette and pattern PNGs).
