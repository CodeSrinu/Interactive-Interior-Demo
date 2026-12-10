# Cozy Interiors + Builder (URP)

<!-- count:start -->
Cozy Interiors is a free low poly interior kit for Unity URP with 339 models, including 45 modular shell pieces (walls, floors, ceilings, windows and doors), for eight rooms: bedroom, kitchen, living room, bakery, cafe, office, bathroom and kids room.
<!-- count:end -->
Open the demo scene and you can furnish a room in under a minute, then recolour every model at once with one of four themes.

The runtime builder shows a green or red preview, places furniture on a grid, and can turn, move and delete it. It has undo and redo and saves the room as JSON. The eight furnished demo rooms are builder layouts, so you can load one, change it and save it again.

The models, the theme palettes and the patterns work in any engine; see Models in other engines. The shaders, the theme controller, the builder, the cutaway and the demo run in Unity only.

## Contents

Models, prefabs and icons sit in one folder per room.

| Folder | What is in it |
|---|---|
| `Models/<Room>` | FBX files. Large models over 1,000 triangles hold `_LOD0` and `_LOD1`. |
| `Prefabs/<Room>` | One prefab per model, with colliders, surface boxes, placement data, LOD Group where needed, and lights on lamps. |
| `Prefabs/Rooms` | The eight empty demo shells, baked. |
| `Layouts` | `CI_Layout_<Room>.json`, the eight furnished rooms as builder layouts. |
| `Catalog`, `Icons` | `CI_Catalog`, the list the builder places from, and a 128 x 128 icon per model. |
| `Materials` | Six materials; see Materials. |
| `Characters` | Six animated characters (four people, a cat and a dog) with prefabs, Animator controllers and their own material; see Characters. |
| `Themes`, `Palettes` | Four themes: `CI_Theme_Honey`, `_Sage`, `_Walnut`, `_Linen`. Each is a 64 cell palette with an 8 x 8 texture. |
| `Patterns` | Sixteen patterns in one texture array (wood grain, tiles, stripes, brick and others). |
| `Lighting` | Three lighting presets (`CI_Light_Day`, `_Evening`, `_Night`), their Volume profiles and the sky material. |
| `Shaders` | `CozyInteriors/Soft`, `/Emissive`, `/Glass` and `/Grid`. |
| `Runtime` | The builder, the room shell, the cutaway, the theme and lighting controllers. |
| `Editor` | Bake Room Shell, Validate Room Shell and Import Layout JSON. |
| `Demo`, `Scenes` | The builder demo `CI_Demo_FurnishRoom`, `CI_Showcase_Rooms`, `CI_Characters_Demo` and three gallery scenes. |
| `Documentation` | This file, the changelog and the licence. |
| `LowPolyShaderToolkit` | The shared core: the palette asset, the Palette Manager and the sky shader. It sits beside the pack folder. |

The Godot 4.7 edition of this pack (the same models, shaders and demo, also free) is a separate download on the same page, with its own README.

Models and prefabs are named `CI_<Room>_<Name>`. Materials are `CI_M_<Name>`, themes `CI_Theme_<Name>`, lighting presets `CI_Light_<Name>`.

## Requirements

| | |
|---|---|
| Unity | 6000.6 or newer |
| Render pipeline | URP 17.6 or newer |
| Input System package | Needed for the demo scripts, used by `CI_Demo_FurnishRoom` and `CI_Gallery_Themes`. Without it the demo scripts are left out: the demo scene has no controls and the theme gallery does not cycle or orbit. The builder itself takes rays, not input, and does not need it. |

The pack does not change your pipeline asset. The demo scenes were set up with a Forward+ renderer, HDR on, linear colour space and SSAO. Use the same settings if you want your scenes to look like the screenshots. HDRP and the built-in pipeline are not supported.

The pack needs no layers or tags of its own.

## 5-minute start

1. Import the pack into a URP project.
2. Open `Scenes/CI_Demo_FurnishRoom` and press Play. Pick a room tab at the top and an item in the catalogue on the left, then click to place it. The hint in the bottom left lists the keys: LMB place, R rotate, RMB drag orbit, wheel zoom, Del delete, Ctrl+Z undo, Ctrl+Y redo, Tab hide UI. H shows the hint again. "Example" loads the furnished room; Save and Load use three slots.
3. The theme circles at the top recolour the room. Day, Evening and Night change the light.
4. In your own scene, drag a room shell from `Prefabs/Rooms` into it, add a Room Builder (Add Component > Cozy Interiors > Room Builder) and assign the shell, `Catalog/CI_Catalog`, `CI_M_Ghost` and `CI_M_Grid`. Then call it from your input code. This is a fragment: `builder` is the Room Builder component, `pointerPos` the screen position and `clicked` your own click test.

```csharp
builder.Begin("CI_Bedroom_Bed_Double");                          // pick an item; its ghost appears
builder.UpdateGhost(Camera.main.ScreenPointToRay(pointerPos));   // every frame: move the ghost
if (clicked) builder.TryPlace();                                 // place it where the ghost is green
string json = builder.Save();                                    // keep the room anywhere you like
```

5. To keep a room as a scene, copy a saved slot from `Application.persistentDataPath/CozyRooms/` (or use a file from `Layouts`), then run Tools > Cozy Interiors > Import Layout JSON and pick it.

Prefabs also work on their own: drag any of them into a scene. Without a theme controller they show the Honey theme.

The galleries are `CI_Gallery_Models` (every model at true scale beside a 1.8 m figure), `CI_Gallery_Themes` and `CI_Gallery_Materials`. `CI_Showcase_Rooms` holds the eight furnished rooms as plain GameObjects, for anyone who wants scenes and not the builder.

## Models

<!-- models:start -->
The table lists all 339 models by room. Names are `CI_<Room>_<Name>`, listed here without the prefix.

| Room | Count | Models |
|---|---|---|
| Shell | 45 | Ceiling_Beam_2m, Ceiling_Flat_2m, Corner_Inner, Corner_Outer, Door_Barn, Door_French, Door_Glazed, Door_Panel, Door_Plank, Door_Shop, Floor_Carpet_1m, Floor_Carpet_2m, Floor_Herringbone_1m, Floor_Herringbone_2m, Floor_HexTile_1m, Floor_HexTile_2m, Floor_Planks_1m, Floor_Planks_2m, Floor_SquareTile_1m, Floor_SquareTile_2m, Floor_Terrazzo_1m, Floor_Terrazzo_2m, HalfWall_1m, HalfWall_2m, Threshold, Trim_Crown_1m, Trim_Crown_2m, Trim_Dado_1m, Trim_Dado_2m, Wall_0p5m, Wall_1m, Wall_2m, Wall_Arch_1p5m, Wall_Dado_1m, Wall_Dado_2m, Wall_DoorDouble_2m, Wall_Door_1m, Wall_EndCap, Wall_Window_1m, Wall_Window_2m, Window_Casement, Window_Frosted, Window_RoundTop, Window_Sash, Window_Shop_2m |
| Bedroom | 30 | AlarmClock, Armchair_Reading, Bed_Double, Bed_Single, BedsideTable_Drawer, BedsideTable_Round, BlanketChest, Blankets_Folded, BreakfastTray, Chest_Tall, CoatStand, Dresser_Mirror, Dresser_Stool, Hatbox_Stack, HotWaterBottle, JewelleryBox, KnittingBasket, Lamp_Bedside, LaundryBasket, Mirror_Floor, Pendant_Fabric, PerfumeBottles, PhotoFrame_Pair, PillowPile, Robe_Hook, Slippers, Suitcase_Old, Wardrobe_Double, Wardrobe_Narrow, WindowSeat |
| Kitchen | 34 | Base_0p4m, Base_0p6m, Base_Corner, Base_Drawer_0p6m, Base_Sink_1m, Chair, CuttingBoard_Bread, DishRack, DresserHutch, Fridge_Retro, FruitBowl, FryingPan, HerbPots, Kettle, KnifeBlock, MugTree, Pantry_Tall, PedalBin, Plate_Stack, PotRail, RangeCooker, RangeHood, Saucepan, Scale, SpiceRack, Stool, StorageJars, Table, TeaTowelRail, Toaster, UtensilCrock, WallCabinet_0p6m, WallClock, WallShelf_Open_0p6m |
| Living room | 32 | Armchair_Wingback, BoardGame_Stack, Bookcase_Low, Bookcase_Tall, Candle_Cluster, CoffeeTable, Cushion_Pair, FireTools, Fireplace_Mantel, FloorCushion, Footstool, Frame_Landscape, Lamp_Floor, Lamp_Table, LogBasket, MagazineRack, MantelClock, PetBed, Piano_Stool, Piano_Upright, Pouf, RecordCabinet, RecordCrate, RockingChair, SideTable, Sideboard, Sofa_Loveseat, Sofa_ThreeSeat, TeaSet_Tray, Throw_Draped, ValveRadio, WallShelf |
| Bakery | 34 | Baguette_Basket, BreadBasket_Wicker, BreadRack, BreadShelves_Wall, Bun_Tray, CakeBox_Stack, Cake_Stand, CashRegister, CookieJar, CoolingRack, Croissant_Tray, Cupcake_Tray, DeckOven, DisplayCounter_Glass, DoughMixer, Dough_Board, EggCrate, FlourBin, FlourSacks, FruitPie, Loaf_Braided, Loaf_Round, MeasuringJug, MenuBoard, MixingBowl_Whisk, OvenPeel, PaperBag_Stack, PriceBoard_Small, ProofingTrolley, RollingPin, SackTrolley, Scale, TillCounter, WorkTable_Floured |
| Cafe | 34 | BackShelf, BarShelf_Window, BarStool, BeanJars, BeanSacks, BoothBench, BudVase, CakeDome, Chair_Bistro, Chair_Lounge, CoatRack_Wall, CoffeeGrinder, CondimentCaddy, Counter_Corner, Counter_Straight, Cup_Saucer, Cup_Stack, EspressoMachine, LatteGlass, MenuBoard_Wall, MilkJug, NapkinHolder, NewspaperRack, PastryCase_Small, Pendant_Enamel, ServingTray, Sign_AFrame, SugarPourer, SyrupRack, Table_Bistro, Table_TwoSquare, Teapot, TipJar, UmbrellaStand |
| Office | 30 | ArchiveBoxes, Book_Stack_Desk, Bookcase_Glazed, Calendar_Wall, Chair_Swivel, CoatHooks, CorkBoard, DeskFan, DeskOrganiser, Desk_Pedestal, Desk_Writing, DocumentCart, DraftingStool, DraftingTable, FilingCabinet, Globe, Headphones_Stand, LadderShelf, Lamp_Banker, Lamp_Magnifier, Laptop_Closed, LetterTray, Map_Framed, Notebook_Open, Paper_Stack, PenCup, Printer, Telephone_Rotary, Typewriter, WasteBasket |
| Bathroom | 30 | Basin_Pedestal, BathCaddy, BathCandles, BathMat, BathSalts_Jars, BathStool, BathroomScale, Bathtub_Clawfoot, Bin_Small, Bottle_Set, LaundryHamper, LinenCabinet_Tall, MirrorCabinet, Mirror_Round, RobeHooks, RollBasket, RubberDuck, Sconce_Wall, ShowerRail, SoapDish, SpongeBrush_Set, StepStool, Toilet, ToiletRollHolder, ToothbrushCup, TowelRadiator, TowelRail_Towels, Towel_Stack, Vanity_Basin, WallShelf |
| Kids room | 30 | Ball, BeanBag, Block_Pile, BunkBed, Chair, Cot, CotMobile, CrayonBox, CubbyShelf, Desk, Easel, GrowthChart, Kite_Wall, NightLamp_Mushroom, PictureBooks, PlayTent, PuppetTheatre, RockingHorse, SpinningTop, StackingRings, TeddyBear, ToyBasket, ToyBoat, ToyCar, ToyChest, ToyDinosaur, ToyDrum, ToyRabbit, TrainSet, Xylophone |
| Decor | 40 | Basket_Lidded, Basket_Open, Blind_Roman, Book_Row, Book_Stack, Bowl_Ceramic, CeilingLight_ThreeArm, Clock_Cuckoo, Clock_Round, Curtain_Cafe, Curtain_Long, Cushion_Round, Cushion_Square, Doormat, Frame_Cluster, Frame_Medium, Frame_Small, Jug_Tulips, Pendant_Glass, Plant_Cactus, Plant_FernStand, Plant_IvyShelf, Plant_Monstera, Plant_OliveTree, Plant_PothosHanging, Plant_SnakePlant, Plant_SucculentTrio, Radiator_Panel, Rug_BraidedOval, Rug_LargeRect, Rug_Round, Rug_Runner, Rug_Sheepskin, Rug_SmallRect, Sconce_Plain, ShoeRack, Socket_Plate, StorageBox_Pair, Switch_Plate, Vase_DriedFlowers |

Of these, 19 are sets of a few pieces in one mesh (a pair of slippers, a row of books), each counted as one model, and 5 large models have a second LOD (LOD1 at 15% screen height, cross-fade).
<!-- models:end -->

One unit is one metre. Furniture has its pivot at the base centre of its footprint and faces -Z, so its back goes to the wall at +Z. Wall items have their pivot at the back centre on the wall face, ceiling items at the top centre. Walls start at their pivot, on their centre line, and run along +X. Floors and ceilings have their pivot at a corner.

## Themes

The pack ships 4 themes:

| Theme | Main colours |
|---|---|
| Honey (the default) | Mid brown wood, rust red fabrics with teal accents, cream walls |
| Sage | Grey brown wood, sage green painted furniture, mustard fabrics with rose accents, pale green walls |
| Walnut | Dark brown wood, slate blue painted furniture, terracotta fabrics with mustard accents, beige walls |
| Linen | Pale birch wood, grey blue painted furniture and fabrics, sand accents, off-white walls |

A theme is a 64 cell palette. Cells 0 to 31 change per theme (woods, painted furniture, fabrics, walls, floors, tiles, rugs). Cells 32 to 63 are the same in every theme (ceramics, metals, glass, lamp glow, plants, food, paper, books, toys).

A theme switch changes no material and no prefab. The `ThemeController` sets the global `_CI_ThemePalette` and fades to the next palette over 0.6 seconds. The pack never uses the toolkit global `_LPT_GlobalPalette`, so a Cozy room and a scene from another Low Poly Shader Toolkit pack can share one scene.

To make a theme of your own, duplicate a `CI_Theme_` asset and edit its palette in the Palette Manager (Tools > Low Poly Shader Toolkit). The palette alpha is smoothness: fabric cells sit at 0.05 or less and get a softer light wrap.

## Builder

The builder furnishes a baked room shell. It works in Play mode and in builds and needs no editor. It does only what this page lists.

| Placement | Where it goes | Snap and turn |
|---|---|---|
| Floor | Inside the floor cells, outside door swings | 0.25 m grid, 90 degree turns. Wall-backed items (cabinets, beds, sofas, wardrobes and the like) go flush to a wall within 0.3 m, slide along it in 0.05 m steps, and snap their sides to a neighbour or the corner within 0.1 m. |
| Rug | On the floor, under furniture | 0.25 m grid. Rugs only block other rugs. |
| Wall | On the inner face of a wall, 0.3 to 2.4 m up, clear of windows and doors | 0.25 m along and up the wall |
| Surface | On a shelf or top of a placed item | 0.05 m, 15 degree turns. It moves and turns with the item under it. |
| Ceiling | Inside the ceiling cells | 0.25 m grid |

Overlap tests use the exact footprints with a 1 mm tolerance, not grid cells, so a 0.6 + 0.6 + 0.4 m run of kitchen cabinets closes with no gap. The preview is green where the item fits and red where it does not. Undo and redo keep 200 steps; one user action is one step (place, move, turn, delete, a finish, a theme, a load).

A refusal never throws. It returns false and leaves one plain line in `LastMessage`, for example "The room shell is not baked: run Tools > Cozy Interiors > Bake Room Shell."

### `RoomBuilder`

Add Component > Cozy Interiors > Room Builder.

| Member | Meaning |
|---|---|
| `shell` | The `RoomShell` to furnish |
| `catalog` | The `CozyCatalog` to place from |
| `ghostMaterial` | `CI_M_Ghost`, for the preview |
| `gridMaterial` | `CI_M_Grid`, for the grid under a floor preview (optional) |
| `themeController` | Fades themes when set; without it a theme switches at once |
| `lighting` | When set, picks the two shadow lamps nearest the room centre after each change |
| `themes` | The themes a layout may name |
| `Begin(string id)` | Selects a catalogue item and shows its ghost. False for an unknown id, a shell piece or an unbaked shell. |
| `Cancel()` | Drops the selection; an item being moved goes back. |
| `UpdateGhost(Ray worldRay)` | Moves the ghost to where the ray points, snapped, green or red. False when the ray misses every place the item can go. No allocation. |
| `HideGhost()` | Hides the ghost until the next `UpdateGhost` hits the room; call it while the pointer is over a panel so a stale spot never shows. |
| `Rotate(int steps)` | Turns the ghost 90 degrees per step, 15 on a surface |
| `TryPlace()` | Places the ghost, or drops the item being moved. False with the reason in `LastMessage` when the spot is blocked. |
| `PickUp(Ray worldRay)` | Picks up the item under the ray to move it, with everything on it |
| `Delete(Ray worldRay)` | Deletes the item under the ray and everything on it, as one step |
| `Undo()`, `Redo()` | One step back or forward |
| `Clear()` | Removes every item, as one step |
| `SetFloorFinish(string id)` | Swaps every floor piece to one of the 6 floor finishes |
| `SetWallFinish(string id, int segment = -1)` | Sets the wall finish of one wall segment, or of every wall with -1 |
| `SetTheme(CozyTheme theme)` | Switches the theme |
| `Save()` | The room as layout JSON. Changes nothing. |
| `ToLayout()` | The room as a `RoomLayout` object. Changes nothing. |
| `Load(string json)` | Replaces the room with a layout, as one step. Returns a `LoadResult`; never throws. |
| `ValidateLayout(string json)` | Checks a layout against this room and changes nothing |
| `WallFinishOf(int segment)` | The wall finish of a segment |
| `Items` | The placed items in layout order |
| `Selected` | The catalogue entry being placed or moved, or null |
| `Held` | The placed item being moved, or null |
| `Ghost` | The preview object, or null |
| `GhostValid` | True when the ghost is over a free spot |
| `UndoCount`, `RedoCount` | Steps Undo and Redo can take |
| `FloorFinish`, `ThemeName` | The current floor finish and theme name |
| `LastMessage` | The last refusal or warning as one line; empty after an action that went through |
| `Placed`, `Removed` | Events with the `PlacedItem`, for every item that enters or leaves the room, also through load, clear, undo and redo |
| `Changed` | Event after any change: items, finishes or theme |
| `NotBaked`, `Stale` | The `LastMessage` texts for a shell that was never baked or changed since its bake |

The demo has no touch controls. The builder takes rays, so touch input works the same way as the mouse: turn the touch position into a ray for `UpdateGhost` and call `TryPlace` when the finger lifts.

### `RoomShell`

Add Component > Cozy Interiors > Room Shell, on the root that holds the shell pieces. Room space is the frame of this object's position and turn about Y.

| Member | Meaning |
|---|---|
| `Bake()` | Reads the `CI_Shell_` pieces under this object and stores the room |
| `Validate()` | Problems to fix, one line each: gaps, corners without a corner piece, openings without a frame, unknown pieces, a missing or stale bake. Empty when the shell is fine. |
| `IsStale()` | True when the shell was never baked or a piece moved, scaled, appeared or went away since |
| `IsBaked` | True once Bake has run |
| `BakeHash` | Hash of the pieces at the last bake |
| `FloorCells`, `CeilingCells` | The 0.25 m cells under the floor and ceiling pieces |
| `Segments` | The wall segments in order round the room, with their openings and door swings |
| `FloorPieces`, `CeilingPieces` | The floor and ceiling renderers |
| `CeilingHeight` | Height of the ceiling underside, 2.65 m with the pack pieces |
| `RoomRotation` | Rotation of room space in the world |
| `RoomToWorld(Vector3 p)` | Room space to world space |
| `WorldToRoom(Vector3 p)`, `WorldToRoom(Ray r)` | World space to room space |

### `ThemeController`

Add Component > Cozy Interiors > Theme Controller. One per scene.

| Member | Meaning |
|---|---|
| `themes` | The palettes; the first is shown on enable |
| `Current` | The palette shown or being faded to |
| `SetTheme(CozyTheme t, float seconds = 0.6f)` | Fades to a theme. 0 seconds switches at once. A `LowPolyPalette` works too. |
| `ThemeChanged` | Event once per switch, with the new palette, when the fade starts |
| `Tick(float dt)` | One frame of the fade; `Update` calls it. No allocation. |

### `LightingController`

Add Component > Cozy Interiors > Lighting Controller. One per scene.

| Member | Meaning |
|---|---|
| `sun` | The one directional light; it is the moon at night |
| `day`, `evening`, `night` | The three `LightPreset` assets |
| `volume` | The post Volume; its profile follows the preset |
| `sky` | The sky material; the scene gets a copy, the asset is never written |
| `SetTimeOfDay(TimeOfDay t)` | Applies Day, Evening or Night to the sun, ambient light, sky, Volume and lamps |
| `Current` | The time of day shown |
| `PresetFor(TimeOfDay t)` | The preset asset for a time of day |
| `PickShadowLamps(IReadOnlyList<ILampShade> lampList, Vector3 roomCentre)` | Gives the lamps to the controller. At Evening and Night the two shaded lamps nearest the centre turn their spot on. |
| `MaxShadowLamps` | 2 |
| `PointDim` | 0.6, the point light level of a lamp whose spot is on |

### `Cutaway`

Add Component > Cozy Interiors > Cutaway. It lifts the sides of the room that face the camera so you can see in. Each wall segment is one side, with its wall pieces, corners, trims, windows, doors and the wall items on it. A lifted side renders shadows only, so the room keeps its light, and its wall items are hidden. From above the ceiling height the ceiling renders shadows only; pendants and ceiling lights stay. Renderers go back to their own settings when a side is no longer lifted. It works with or without a builder.

| Member | Meaning |
|---|---|
| `shell` | The baked room |
| `cam` | The camera the sides are judged against |
| `threshold` | A side lifts when the dot of its outward normal and the direction to the camera is above this (0.2) |
| `builder` | Optional; wall items then come from it and refresh on its `Changed` event |
| `Apply()` | Sets the renderers for the camera position now. Cheap when nothing changed. |
| `IsNear(int i)` | True when segment i faces the camera now |
| `MarkDirty()` | Re-reads the shell and the wall items before the next Apply |

### Layout JSON

Version 1. Positions are in metres, rounded to 1 mm.

```json
{ "format": "CozyRoom", "version": 1, "shell": "CI_Room_Bedroom",
  "theme": "Honey", "floor": "Planks", "wall": "PaintDado", "walls": [ [2, "TileLower"] ],
  "items": [ { "id": "CI_Bedroom_Bed_Double", "p": [1.25, 0, 2.5], "r": 180, "on": -1 },
             { "id": "CI_Bedroom_Lamp_Bedside", "p": [0.1, 0, 0.05], "r": 15, "on": 0, "s": 0 } ] }
```

| Key | Meaning |
|---|---|
| `theme`, `floor`, `wall` | Theme name, floor finish, and the finish of every wall segment |
| `walls` | Segments with a finish of their own, as [segment index, finish] |
| `id` | Catalogue id: the model name. Renamed models keep their old id as an alias, so old saves load. |
| `p`, `r` | Position and turn about Y in degrees. Room space, or the frame of the surface under it for a Surface item. |
| `on`, `s` | Index of the earlier item this one stands on (-1 for none) and which of its surfaces |
| `w` | Wall segment of a Wall item |

Load never throws. A file it cannot read, or a newer version, gives an error and changes nothing. Otherwise the `LoadResult` lists every problem in one of three lists: `skipped` (unknown ids, bad references; not loaded), `clamped` (loaded with a changed value, such as a position past 100 m) and `invalid` (loaded where it breaks a placement rule, outlined red until you move it). Every shipped layout loads with nothing skipped and nothing invalid.

A layout holds at most 2,000 items, and the demo warns at 1,800. That is a data limit, not a performance promise: a room with 2,000 items is far past what the performance table measured.

The demo keeps its three slots in `Application.persistentDataPath/CozyRooms/`. `Save()` returns a string, so you can store a room anywhere.

### What the builder never does

| | |
|---|---|
| Shells | It does not build or edit walls, floors, storeys or stairs at runtime. Shells are made in the editor. |
| Items | No scaling, no free placement off the grid, no turns on any axis but Y, no colour per item. Colour comes from the theme. |
| Physics | No stacking by physics, no gravity drops, no collision response. |
| Generation | No procedural rooms and no auto-furnishing. |
| Network | No multiplayer, cloud saves or save encryption. |
| Game systems | No prices, currency, inventory or quests. |
| Lighting | No light bake and no light probes placed at runtime. |

## Shells and grid

Rooms are built in the editor from the `Prefabs/Shell` pieces on a 0.5 m grid. In Unity 6 the grid settings live in the Grid and Snap overlay of the Scene view toolbar, not in the Edit menu: set the grid size to 0.5 there and turn on grid snapping. Walls are 0.5, 1 and 2 m long, 0.15 m thick and 2.7 m high. The ceiling underside sits at 2.65 m. Floors and ceilings come in 1 x 1 and 2 x 2 m. Walls overlap 0.075 m into the corner pieces, so there is no gap at the corners.

Windows and doors go into the openings of the wall pieces with an opening (`Wall_Window_1m`, `Wall_Window_2m`, `Wall_Door_1m`, `Wall_DoorDouble_2m`, `Wall_Arch_1p5m`). `Window_Shop_2m` is a whole wall piece with its own opening and replaces a 2 m wall.

When a room is built, put a Room Shell component on its root and run Tools > Cozy Interiors > Bake Room Shell. The builder and the cutaway read only the baked data, so bake again after every change to the pieces. Tools > Cozy Interiors > Validate Room Shell lists gaps, open corners and openings without a frame. The eight demo shells in `Prefabs/Rooms` ship baked. A shell keeps its wall finishes in a scene through a Shell Finishes component (Add Component > Cozy Interiors > Shell Finishes): set `wall`, and per wall segment `walls`, to one of the six wall finishes. Import Layout JSON adds it for you.

## Finishes

The pack has 6 wall finishes: `Paint`, `PaintDado`, `Stripes`, `Dots`, `TileLower` and `Brick`. A finish sets the pattern and colours of the upper wall and of the lower wall below the dado line at 0.9 m; `PaintDado` also shows the dado rail. The wall pieces carry the finish index on the renderer, so a finish change does not change a material and the walls stay in the SRP Batcher. The panelled dado walls keep their own look.

There are also 6 floor finishes: `Planks`, `Herringbone`, `SquareTile`, `HexTile`, `Terrazzo` and `Carpet`. A floor finish swaps the mesh of every floor piece.

The 16 patterns tile every 0.25 or 0.5 m, so they line up across 0.5, 1 and 2 m walls and across floor pieces. They are low contrast and hold no lettering or figures.

## Lighting presets

The pack has 3 lighting presets. All light is realtime: one directional light through the windows, an ambient gradient, the lamps (Forward+) and SSAO. There is no fog indoors.

| Preset | Sun or moon | Elevation | Lamps |
|---|---|---|---|
| Day | 255 240 214, intensity 1.6 | 38 degrees | off |
| Evening | 255 172 112, intensity 1.0 | 9 degrees | 0.6 |
| Night | moon 150 168 220, intensity 0.15 | 40 degrees | 1.0 |

Lamps light up with the preset through `_CI_LampLevel`. Their point lights never cast shadows. Every lamp with a shade also carries a downward spot of 120 degrees with shadows, off by default; at Evening and Night the lighting controller turns it on for the two lamps nearest the room centre and dims their point light to 0.6, so the room is as bright as before. The fireplace and the night lamp never cast shadows.

Each preset has a post Volume: Neutral tonemapping, bloom from a threshold of 1.4 so only bulbs, flames and lit shades glow, SSAO, and a warm and cool split tone. There is no vignette.

## Materials

The pack has 6 materials. A model uses one, except lamps and the fireplace (Soft and Emissive) and windows, the cake dome, the pastry case and the display counter (Soft and Glass).

| Material | Shader | For |
|---|---|---|
| `CI_M_Soft` | `CozyInteriors/Soft` | Every opaque model and shell piece |
| `CI_M_Soft_TwoSided` | `CozyInteriors/Soft`, culling off | Curtains, lamp shades, towels and thin fabric |
| `CI_M_Emissive` | `CozyInteriors/Emissive` | Bulbs, lit shades, fire, the oven glow, the night lamp |
| `CI_M_Glass` | `CozyInteriors/Glass` | Window panes and glass fronts |
| `CI_M_Ghost` | `CozyInteriors/Glass` | The builder preview only |
| `CI_M_Grid` | `CozyInteriors/Grid` | The builder grid only |

Colour comes from the theme palette through the UVs; there are no colour textures. The Soft shader mixes two palette cells with one pattern, darkens creases from baked vertex AO and lights worn edges.

## Performance

Measured in a macOS player on Apple M1 Pro (Metal) at 1920 x 1080. Each furnished room runs at Night with its lamps on and up to 2 shadowed spot lamps (the table lists how many). Batches are listed per pass and are reported, not promised.

<!-- perf:start -->
| room | items | shadow lamps | frames | fps avg | frame p95 ms | frame p99 ms | gpu avg ms | gpu p95 ms | cpu avg ms |
|---|---|---|---|---|---|---|---|---|---|
| Bedroom | 33 | 2 | 9383 | 469.11 | 2.55 | 2.67 | 4.26 | 4.53 | 2.41 |
| Kitchen | 42 | 1 | 9431 | 471.55 | 2.58 | 2.76 | 4.26 | 4.72 | 2.12 |
| Living | 39 | 2 | 8671 | 433.53 | 2.67 | 2.80 | 4.67 | 5.02 | 2.31 |
| Bakery | 66 | 2 | 8233 | 411.64 | 2.78 | 3.02 | 4.94 | 5.33 | 2.43 |
| Cafe | 64 | 2 | 8426 | 421.30 | 2.72 | 2.87 | 4.83 | 5.16 | 2.37 |
| Office | 33 | 2 | 9064 | 453.18 | 2.62 | 2.76 | 4.46 | 4.82 | 2.21 |
| Bathroom | 24 | 1 | 10172 | 508.60 | 2.46 | 2.58 | 3.92 | 4.30 | 1.97 |
| Kids | 37 | 1 | 9497 | 474.81 | 2.55 | 2.68 | 4.23 | 4.59 | 2.11 |

| room | items | batches main | batches depth normals | batches shadow | setpass | triangles |
|---|---|---|---|---|---|---|
| Bedroom | 33 | 119.00 | 57.70 | 83.30 | 37.00 | 71034.63 |
| Kitchen | 42 | 127.00 | 60.00 | 110.00 | 33.00 | 75315.59 |
| Living | 39 | 139.20 | 82.80 | 158.27 | 37.01 | 90620.63 |
| Bakery | 66 | 167.00 | 87.23 | 159.77 | 34.00 | 117452.40 |
| Cafe | 64 | 167.23 | 93.77 | 144.00 | 37.62 | 105667.90 |
| Office | 33 | 114.07 | 56.93 | 105.93 | 38.01 | 67911.73 |
| Bathroom | 24 | 110.00 | 35.00 | 79.00 | 37.00 | 51330.11 |
| Kids | 37 | 121.00 | 53.00 | 82.17 | 37.00 | 70965.32 |

| tool | value | unit |
|---|---|---|
| load_500_parse_validate | 2.49 | ms |
| load_500_with_instantiate | 12.58 | ms |
| load_500_items_loaded | 500 | items |
| load_500_items_outlined_red | 367 | items |
| save_500 | 0.7044 | ms |
| ghost_update | 0.0026 | ms |
| ghost_update_gc | 0 | bytes |
| theme_fade_tick | 0.0000 | ms |
| theme_fade_gc | 0 | bytes |
<!-- perf:end -->

The first table is the frame times of a 20 s orbit of each room in a release player. The second is the batches per pass (draw calls, split by turning shadows and the SSAO depth normals pass off in a development player), SetPass and triangles. The third is the tool timings; its 500 item layout repeats a room example, so most items are outlined red but are still checked and built. Kitchen, Bathroom and Kids room have one shadowed spot lamp, the others two.

The pack was measured on Apple M1 Pro only; nothing was profiled on a phone or in a Windows player. The GPU Resident Drawer was off for these numbers. In a test it worked with the Soft shader but cost about 17% frame rate in a Night room test (373 against 308 fps).

## Models in other engines

The "models for other engines" download (`CozyInteriors_1.2.1_Models_FBX_GLB.zip`) holds every model as FBX and GLB by room, with LODs as separate files, the four theme palettes as 256 x 256 PNGs, the 16 patterns as PNGs with `periods.txt`, and `README_models.txt`. The shaders, the theme controller, the builder, the cutaway and the demo are Unity only.

| Topic | Detail |
|---|---|
| Axes | FBX: Y up, 1 unit is 1 m, models face -Z. GLB: standard glTF. The characters are the opposite: they face +Z in the FBX and -Z in the GLB. |
| Pivots | The same as in the Unity pack. |
| Material | One material per model with a theme PNG. Set the filter to nearest and turn mipmaps off. The UVs are points at cell centres, so each face gets one flat colour. |
| Themes | Swap the palette PNG. |
| Alpha | The palette alpha is smoothness, not opacity. Do not wire it to alpha. |
| Glow and glass | Lamp and fire faces use cells 41 to 43 and want an emissive material. Glass faces use cell 40 and want a transparent material. |
| Extra data | A second palette cell in UV2, pattern UV in metres in UV1, and vertex colour R AO, G pattern slice / 15, B pattern strength, A edge highlight. `README_models.txt` describes them for your own shader. |

## Characters

Version 1.2.0 adds six animated characters: four residents (parent, child, grandparent, barista) and two pets (cat, dog). Four have a Humanoid rig and two have a Generic rig. They are tools for your own game, not a simulation: the builder does not place or move them, and there is no behaviour code beyond the small demo component. They stand, sit and walk where you put them. The pack has no combat clips.

Every model is procedural, built by scripts, and uses their own material `MAT_CozyInteriors_Characters` (a lit material on the Honey palette texture). Only the palette cells that hold the same colour in all four themes (cells 32 to 63) are used, so a theme switch never recolours a person. Scale is 1 and each model stands on the floor at the origin; it faces +Z in Unity. Triangle counts are 1124 to 2500 for LOD0 and 560 to 1354 for LOD1.

| Character | Rig | Bones | Height | Tris LOD0 | Tris LOD1 | Clips |
|---|---|---|---|---|---|---|
| `CI_Parent` | Humanoid | 22 | 1.72 m | 2050 | 1100 | Idle, Walk, Talk, Sweep |
| `CI_Child` | Humanoid | 22 | 1.10 m | 2474 | 1244 | Idle, Walk, Run, Talk |
| `CI_Grandparent` | Humanoid | 22 | 1.56 m | 2164 | 1136 | Idle, Walk, Talk, Sit |
| `CI_Barista` | Humanoid | 22 | 1.68 m | 2500 | 1354 | Idle, Walk, Talk, Stir |
| `CI_Cat` | Generic | 20 | 0.30 m | 1140 | 564 | Idle, Walk, Run, Eat, Sit, Sleep |
| `CI_Dog` | Generic | 20 | 0.50 m | 1124 | 560 | Idle, Walk, Run, Eat |

Humanoid rigs have the 21 deform bones of the Unity Humanoid avatar plus Root (22 bones), a T-pose bind with arms horizontal, mitten hands and no finger, face or IK bones. The pets are Generic rigs with clean bone names (Root, Spine_01, Spine_02, Neck, Head, Jaw, Tail_01, Tail_02, Ear_L, Ear_R and the legs). All six use one head ratio of 0.20 for the people and differ in height, build and body shape.

Each prefab has an Animator controller: the float `Speed` blends Idle at 0 with Walk and Run at their ground speed, and every other clip is a trigger of the same name. `Sit` and `Sleep` hold until `Speed` rises above 0.1.

### Clips

All clips are 30 fps, authored in place and baked at 120 Hz keys, looping clips start and end on the same pose, and feet in contact stay within 1 cm. Walk is 1.4 m/s for an adult; bodies with hips under 0.80 m scale it by hip height so the legs can plant, and the cat and the dog take shorter, quicker steps (12 frames, 2.5 steps per second) so they walk at 0.54 m/s and 0.89 m/s. The speeds below are the ones in `characters.json`. The core Sit clip puts the hip joint at 0.30 x the character's height with the knees bent 95 degrees, so a seat 0.07 x height under the hip joint (0.36 m for the grandparent) takes the weight. The grandparent's own Sit raises the hips by 0.106 m so her seat lands on the 0.465 m top of the wingback armchair cushion in `Prefabs/Living`; for a chair of another height, move the prefab root up or down by the difference. Sleep rests the cat on the floor. In Sweep both hands grip the broom handle, with the bristles on the floor; in the other clips the parent carries the broom upright in the right fist. The barista holds the milk pitcher upright at the apron in the left fist and the spoon in the right; in Stir the stirring hand is over the rim and the spoon tip circles at the pitcher mouth. The grandparent wears an oatmeal knitted cardigan with an open front and its own full sleeves over a short sleeved top; it is the outermost layer and covers the top and the torso in every clip. The child carries a small teddy bear by one paw at the hip.

| Character | Clip | Frames at 30 fps | Loop | Ground speed |
|---|---|---|---|---|
| `CI_Parent` | Idle | 90 | yes | in place |
| `CI_Parent` | Walk | 30 | yes | 1.40 m/s |
| `CI_Parent` | Talk | 90 | yes | in place |
| `CI_Parent` | Sweep | 60 | yes | in place |
| `CI_Child` | Idle | 90 | yes | in place |
| `CI_Child` | Walk | 30 | yes | 0.75 m/s |
| `CI_Child` | Run | 20 | yes | 1.71 m/s |
| `CI_Child` | Talk | 90 | yes | in place |
| `CI_Grandparent` | Idle | 90 | yes | in place |
| `CI_Grandparent` | Walk | 30 | yes | 1.12 m/s |
| `CI_Grandparent` | Talk | 90 | yes | in place |
| `CI_Grandparent` | Sit | 90 | yes | in place |
| `CI_Barista` | Idle | 90 | yes | in place |
| `CI_Barista` | Walk | 30 | yes | 1.40 m/s |
| `CI_Barista` | Talk | 90 | yes | in place |
| `CI_Barista` | Stir | 60 | yes | in place |
| `CI_Cat` | Idle | 90 | yes | in place |
| `CI_Cat` | Walk | 12 | yes | 0.54 m/s |
| `CI_Cat` | Run | 18 | yes | 0.93 m/s |
| `CI_Cat` | Eat | 60 | yes | in place |
| `CI_Cat` | Sit | 90 | yes | in place |
| `CI_Cat` | Sleep | 120 | yes | in place |
| `CI_Dog` | Idle | 90 | yes | in place |
| `CI_Dog` | Walk | 12 | yes | 0.89 m/s |
| `CI_Dog` | Run | 18 | yes | 1.53 m/s |
| `CI_Dog` | Eat | 60 | yes | in place |

### Demo

`Scenes/CI_Characters_Demo` furnishes the living room and the cafe from their example layouts and places all six characters. In the demo scene the parent sweeps, the child talks, the dog eats and the barista stirs, each at the stops of a short walk (`CICharacterDemo`, a small component you can put on any character: two points, a pause and an optional trigger). The grandparent sits in the wingback armchair and the cat sleeps in the pet bed, both through the `holdTrigger` field.

The characters are models, not a simulation: nothing in the pack moves them for you.

### Budgets

Every character is held to a triangle budget for its role at LOD0 (animal 500 to 1500, npc 1000 to 2500), and LOD1 keeps 40 to 60 percent of the LOD0 triangles. Children count as npc. The build stops when a character is over or under its budget, so the tables above are inside it. In this pack LOD0 runs from 1124 to 2500 triangles and LOD1 from 560 to 1354.

## Known limitations

| Limit | Detail |
|---|---|
| Shells are made in the editor | See What the builder never does. |
| A layout fits its shell | Items are stored in room space. Loaded into a different shell, items that break its rules are outlined red, and wall items on a wall segment the shell does not have are skipped. |
| Import Layout JSON places items and wall finishes | The floor finish and theme stay in the layout file; set them on the shell and the scene. |
| Tested on Metal only | Visual checks and timings come from an Apple M1 Pro. Windows and console builds were not tested. |
| URP only | Other pipelines are not supported. |
| No audio | The pack ships no sound files. |

## AI disclosure

Code and documentation were written with an AI coding assistant. Models and textures are procedural, built by scripts, with no generative AI art.

## Licence

See `LICENSE.txt` in this folder.

## Support

cholak.apps@gmail.com

If the pack is useful, a rating on the store is welcome. The same author also makes the Low Poly Shader Toolkit, the PSX Horror Kit, the Abandoned Industrial Kit and Nature Seasons.
