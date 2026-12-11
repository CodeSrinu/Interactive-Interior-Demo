# Architecture — how Cozy Corner is put together

This is the takeover map. The demo is deliberately small: **one generated scene, one first-person rig,
one interaction base class, four kinds of action, one UI script**. Everything you see in the apartment
is produced by an editor script from prefabs, so the scene file is disposable and the C# is the source
of truth.

> One thing that matters in this project: **every MonoBehaviour lives in a file with the exact same
> name**. Unity's player build corrupted the managed assemblies when several runtime classes shared a
> file (`level0` "Position out of bounds" at boot). Keep that rule if you add scripts.

---

## 1. The frame

```
Click  →  start card off, pointer locked
WASD / Shift / mouse  →  PlayerRig moves a CharacterController and the camera (camera never detaches)
Ray from camera (4 m)  →  ActionProxy or DemoAction
        →  DemoHighlighter tints the exact object / wall panel, the whole floor, or the whole ceiling
        →  DemoUI shows “E  <title>” at the crosshair
E  →  PlayerRig.Open(action) → DemoUI builds the chip panel from action.Groups
T  →  PlayerRig opens the always-available Room settings action (time of day + floor theme)
Click a chip or 1–9  →  action.Pick(group, option) → a closure changes the world
        →  DemoAction.Changed fires → highlight is re-applied to the new state + toast says what changed
E or Esc  →  panel closes, cursor locks again, highlight clears, you are exactly where you stood
```

There is **no inspection camera anymore**. Opening a panel stops movement, frees the cursor for
clicking chips, and leaves the camera exactly where it was so the thing you are changing stays framed
by your own view.

---

## 2. Editor scripts — `Assets/Demo/Editor/`

| File | Responsibility |
| --- | --- |
| `DemoBuild.cs` | **The whole apartment.** Generates `Assets/Scenes/CozyDemo.unity`: floors/ceilings, walls, corners, lighting, player, static props, window fills and doors, all interaction hotspots, paint materials, room-surface actions. Run `Interior Demo ▸ Rebuild Scene`. |
| `DemoShots.cs` | Renders 8 fixed camera stills into `Tools/Shots/` with plain `Camera.Render()` (no play mode). Used for layout checks. |
| `DemoBuildWeb.cs` | WebGL player build into `Builds/WebGL`, custom template `Assets/WebGLTemplates/Cozy`. |
| `DemoBuildWin.cs` | Windows diagnostic player into `Builds/Win` (not part of delivery). |
| `DemoPipeline.cs` | `Build Everything`: scene → shots → Windows → WebGL. |
| `DemoDiag.cs` | Headless probe that logs prefab sizes, pivots, furniture footprints and lamp setups to `Tools/logs/diag.log`. Handy before placing new kit pieces. |

### Where to change the room

`DemoBuild.cs`, top:

```csharp
const float W = 10f, D = 8f, DivX = 6f, Half = 0.075f;
```

- `W` = outside wall-centre-line width, `D` = depth, `DivX` = divider wall line. Interior is
  `(W − 0.162) × (D − 0.162)` ≈ **9.84 × 7.84 m**.
- **Wall pieces are placed as consecutive runs**, each 2 m / 1 m / 2 m window / 1 m door. If you change
  `W`, `D` or `DivX`, the segment lists in `BuildWalls` must still sum to the run length, and the
  window/door fill positions in `BuildWindowFills` must move with them. The current runs:
  - south (z = 0): `2+2+2+Window2+2 = 10`, window centred x = 3
  - north (z = D): `2+1+Door1+2+2+2 = 10`, front door x 3–4
  - west (x = 0): `2+Window2+2+2 = 8`, window centred z = 3
  - east (x = W): `2+2+Window2+2 = 8`, window centred z = 3
  - divider (x = DivX): `2+2+0.5+Arch1.5+2 = 8`; arch opening z 2–3.5, 1 m half wall z 0–2
- Floors and ceilings are 2 m tiles: `for x < W step 2`, `for z < D step 2`. Keep `W`/`D` even.
- Furniture positions in `BuildProps` / `BuildInteractions` are **world coordinates of the prefab
  pivot** (base-centre, facing local −Z). Windows and the front door are on the wall centre lines.

### Interaction hotspots

`BuildInteractions` is the catalogue:

- `Swap(parent, name, pos, yaw, choices, current)` — furniture, art, plants, windows, front door,
  bookcase. `PrefabChoice.offset/yaw` lets the wall shelf mount higher on the same pivot.
- `Lamp(...)` — adds `ToggleAction` to the lamp prefab and registers its `LampLight`.
- `Prop(...)` + `AddComponent<ToggleAction>()` — ceiling light, bedroom pendant, desk fan.
  The ceiling fixture gets three generated downward spots (`AddDownlights`) and its authored omni
  point is disabled; the pendant's authored spot is raised and driven with its point.
- `Prop(...CI_Decor_Switch_Plate)` + `ActionProxy` — forwards the plate to the ceiling-light toggle.
- `FireplaceLightGuard` on the fireplace swap keeps its glow a warm spot aimed into the living room
  after every swap, so the unshadowed point cannot reach the bedroom.
- `BuildSurfaces` — collects every wall/corner/half-wall renderer into `RoomAction(Walls)`, every floor
  tile into `RoomAction(Floor)`, and adds an `ActionProxy` to each collider. Ceiling proxies carry the
  full ceiling renderer list in `scope` so the whole ceiling highlights; the wall switch plate proxy is
  marked `subtle = false` so the small plate gets the strong highlight.
- `RoomSettingsAction` is created on the UI object (`DemoUI.Bind`) and exposes the Day/Evening/Night
  preset plus the floor colour themes, separate from the `Flooring` panel.
- Wall paint materials are **cloned** into `Assets/Demo/Materials/M_Wall_*.mat` with `_Tint` set to the
  paint colour. Paint is applied by assigning those materials, not by a property block, so it survives
  a wall finish change.

### Prefab conventions used by the builder

Cozy Interiors shell pieces: pivot at the **base of the start of the wall** on the centre line, run
along local +X, interior face normal −localZ. Yaw mapping: `0 → +X/−Z`, `90 → −Z/−X`,
`180 → −X/+Z`, `270 → +Z/+X`. Wall thickness 0.162, wall height 2.65 (ceiling underside). Furniture:
pivot base-centre, faces −Z. Painted surfaces use `CI_Soft` and respond to `_Tint`.

---

## 3. Runtime scripts — `Assets/Demo/Runtime/`

| File | Responsibility |
| --- | --- |
| `PlayerRig.cs` | First-person input. CharacterController walk/run/gravity, mouse look, head bob, pointer lock, 4 m probe, highlight calls (including whole-surface scope), E to open, T for room settings, E/Esc to close, click-to-recapture. Public speeds/eye height are serialized in the scene. |
| `DemoUI.cs` | Builds all uGUI in code with `Lato-Regular.ttf`: start card, crosshair, prompt pill, toast, bottom chip panel, number keys, mouse hit-testing of chips, panel slide animation, and the `T` room-settings source. Palette constants (`Ink`, `Paper`, `Accent`, …) live at the top. |
| `DemoHighlighter.cs` | Selection feedback. Writes `_Tint` through a `MaterialPropertyBlock` (never mutates shared materials). Whole objects get a warm lift; a single wall panel gets a faint cool lift; the whole floor or a fixed `scope` (all ceiling tiles) is tinted as one surface. Floor pieces are addressed by index, so the tint follows the re-instantiated pieces after a swap. |
| `DemoAction.cs` | Abstract base for everything interactable: `title`, `reach`, `Groups` (rows of options), `Pick(group, option)`, `Changed` event, static `Toast` event, sprite helper, `Pretty()` name formatter. `PrefabChoice` carries an optional offset/yaw. |
| `SwapAction.cs` | Hot-swaps a child prefab instance (furniture, plants, art, windows, door leaf). Destroys the old instance, instantiates the chosen prefab, keeps the pivot. |
| `ToggleAction.cs` | On/off for lamps and the fan, plus the optional **Time of day** row. Calls `DemoLighting`, subscribes to `LampChanged` so preset-driven lamps update their `on` state and chip, and reconciles once in `Start`. Fan oscillates the mount yaw and spins blades. |
| `RoomAction.cs` | Two modes. **Walls**: paint materials and `ShellFinishes` wall patterns (Paint/Dado/Stripes/Dots/TileLower/Brick). **Floor**: replaces every 2 m tile with the chosen finish. Floor colour themes are exposed through `SetTheme`/`CurrentTheme` for the separate room panel. Also maps a renderer to a piece index and returns every current piece for whole-floor highlighting. |
| `DoorAction.cs` | Hinged door with open/close animation. Present for the kit, **not used in the scene** — the front door is a `SwapAction` that stays closed. |
| `ActionProxy.cs` | Attached to wall/floor/ceiling/switch colliders to forward E to an action hosted elsewhere. `subtle` selects the faint surface highlight vs the strong object highlight; `scope` replaces a single renderer with a fixed group (ceiling). |
| `DemoLighting.cs` | Day / Evening / Night presets (sun, sky, ambient trilight, volume), lamp units with one or more driven lights, `_CI_LampLevel` glow, and `LampChanged`/`TimeChanged` events. `Register(lamp, extraLights)` supports multi-emitter fixtures. |
| `RoomSettingsAction.cs` | Always-available `T` panel: Day / Evening / Night and the floor colour theme, both read back from the live controllers. |
| `FireplaceLightGuard.cs` | Reconfigures the fireplace light into a warm living-room spot after the initial spawn and after every fireplace swap. |

Supporting art-side files that were modified for this demo (pack otherwise untouched):

- `Assets/CozyInteriors/Shaders/CI_Soft.shader` / `CI_SoftCommon.hlsl` — shadow keywords and sampling
  removed (WebGL drops those draws), `_Tint` multiply added for paint and highlight.
- `Assets/Settings/PC_RPAsset.asset` — all three shadow flags off (also the reason WebGL renders at all).

---

## 4. Adding things

**A new furniture swap:** add a `Swap(root, "Name", pos, yaw, new[] { PropChoice(folder, prefab, "Label") … }, 0)`
call in `BuildInteractions`. Pivot is the prefab's own; yaw 0 faces −Z. Use
`PrefabChoice.offset/yaw` when a variant (wall shelf, ceiling-hung pothos) needs a local lift or turn.

**A new room-wide control:** add a row to `RoomSettingsAction.Build` (or a new action and a key in
`PlayerRig.Update`). Read the selected value back from the live controller in `Groups` so the chip
cannot drift out of sync.

**A new paint colour:** add to `PaintNames`, `PaintSwatches` (UI chip) and `PaintTints` (material `_Tint`).

**A new floor finish:** add to `FloorFinishes`; the builder expects
`Assets/CozyInteriors/Prefabs/Shell/CI_Shell_Floor_<Name>_2m.prefab` (and `_1m`), plus an icon at
`Assets/CozyInteriors/Icons/Shell/CI_Shell_Floor_<Name>_1m.png`.

**A new interaction type:** subclass `DemoAction`, fill `Groups` in `Awake`, have each row's `pick`
closure change the world. If it is a surface, also provide a renderer for the `subtle` highlight.

**Tuning for feel (no rebuild of code needed if done in the scene):**

- `PlayerRig` walk/run speed, eye height, bob is code-side; the serialized values in the scene win
  until you rebuild.
- `DemoHighlighter.Tint` multipliers: `subtle` ≈ ×1.05/1.11/1.22 cool, object ≈ ×1.34/1.28/1.10 warm.
- UI palette/sizes: top of `DemoUI.cs`.
- Light mood: `CI_Light_Day/Evening/Night.asset` (sun intensity, colours, volume, lamp levels).
- Panel timing: `panelT` speed in `DemoUI.Update`, chip layout in `Rebuild`.

---

## 5. Build and hosting

The player is a plain static WebGL folder: `index.html` + `Build/*`. No server code.

- **Local:** `python -m http.server 8123 --bind 127.0.0.1` inside `Builds/WebGL`, then
  <http://127.0.0.1:8123/>. `file://` will not work (fetch + wasm).
- **LAN test:** bind `0.0.0.0` instead and open `http://<lan-ip>:8123/` (allow the firewall prompt).
- **itch.io:** upload `Builds/CozyCorner-WebGL.zip` as an HTML5 project — `index.html` is at the zip
  root. Tick "playable in browser"; the build is uncompressed, so no special server config needed.
- **Netlify Drop / GitHub Pages / S3 / Cloudflare Pages:** upload the **contents** of `Builds/WebGL`
  (`index.html` must sit next to the `Build/` folder). Any static host works; gzip/brotli is optional.
- It is **not** hosted on a public URL by this session — only the local test server at 127.0.0.1.

Rebuild commands are in `README.md` (`Interior Demo` menu or `Tools/unity.ps1`; close the Editor for
batch mode). Scene rebuild is ~1–2 min, WebGL is ~15 min on this machine.

---

## 6. Known deliberate limits

- No realtime shadows: the pack shaders' comparison sampler makes WebGL discard every unbound-shadow
  draw; the look is carried by vertex AO/edge light/wrap instead.
- Front door never opens (style change only) so the unmodelled exterior and the world edge stay hidden.
- No persistence: reload returns to the default apartment.
- Curtains are static decor; the pack only ships Long/Cafe/Roman shapes, and swapping them introduced
  alignment problems for little gain.
