# Cozy Corner — Interactive Interior Demo

> **Current build:** scene and WebGL player were rebuilt on 11 Dec 2026 from
> `Assets/Demo/Editor/DemoBuild.cs`, so `Builds/WebGL` and `Builds/CozyCorner-WebGL.zip` include the
> latest fix set. Re-run `Interior Demo → Build Everything` (or the batch commands under
> **Rebuilding**) after any source change; the scene is generated from code.

A first-person apartment you can redecorate. One combined living room and bedroom, a 10 × 8 m
footprint (≈9.8 × 7.8 m inside), built in Unity 6000.3.17f1 with URP 17. Designed to run in the
browser (WebGL) with keyboard and mouse.

- **Playable build:** `Builds/WebGL` (delivery zip: `Builds/CozyCorner-WebGL.zip`)
- **Scene:** `Assets/Scenes/CozyDemo.unity`
- **Art:** [Cozy Interiors](https://sendudev.itch.io/cozy-interiors) by SenduDev (the only art pack used)
- **UI font:** Lato (SIL Open Font License)
- **Takeover docs:** `ARCHITECTURE.md` (what every script does and where to tweak), `TESTING.md` (manual pass)

## Run it locally

WebGL needs to be served over HTTP; opening `index.html` from disk will not work.

```powershell
cd "Builds\WebGL"
python -m http.server 8123 --bind 127.0.0.1
```

Then open <http://127.0.0.1:8123/> in Chrome, Edge or Firefox (WebGL 2 required).
A local test server from this session may still be running at the same URL.

## Hosting / sharing

The player is a plain static site: `index.html` + `Build/`. No server code, all paths are relative.

- **Same Wi-Fi:** run the server with `--bind 0.0.0.0`, allow the firewall prompt, open
  `http://<your-lan-ip>:8123/` on the other device.
- **itch.io:** upload `Builds/CozyCorner-WebGL.zip` as an HTML5 project (the zip root already has
  `index.html`), tick *This file will be played in the browser*. The build is uncompressed, so no
  special upload settings are needed.
- **Netlify Drop / Cloudflare Pages / GitHub Pages / S3:** upload the **contents** of `Builds/WebGL`
  so `index.html` sits next to the `Build/` folder.
- The demo is **not** on a public URL from this session; only the local `127.0.0.1` server.

## Controls

| Input | Action |
| --- | --- |
| Click | Step inside / capture the mouse (click again after `Esc`) |
| `W A S D` | Walk |
| `Shift` | Run |
| Mouse | Look |
| `E` | Open the change panel for what the crosshair is on |
| `T` | Open **Room settings** (Day / Evening / Night and floor theme) |
| `1` – `9` | Pick an option while a panel is open |
| Click a chip | Same as the number key |
| `E` or `Esc` | Close the open panel |

**The camera never moves or detaches.** Opening a panel stops movement and frees the cursor so you
can click chips, while the camera stays exactly where you are standing. Whatever you aim at is
highlighted: furniture and lamps get a warm lift; a wall panel gets a faint cool lift, while the
**whole floor** or **whole ceiling** is tinted as one surface so you can see the full area the panel
will change.

## What can be changed

Room-wide:

- **Paintwork** (walls): 6 paint colours, 6 wall surfaces (paint, dado, stripes, dots, lower tile, brick)
- **Flooring** (floor): 6 floors (planks, herringbone, square tile, hex tile, terrazzo, carpet)
- **Room settings** (`T`): Day / Evening / Night, and 4 floor colour themes (Honey, Sage, Walnut,
  Linen) as a separate control from the floor material picker
- **Windows** ×3: sash, casement, frosted
- **Front door**: panel, plank, glazed, French — it stays closed so the demo never exposes the
  empty exterior

Furniture and decor:

- Sofa (three-seat / loveseat), armchair (wingback / rocking chair / pouf / floor cushion)
- Coffee table (coffee table / footstool / side table)
- Rug (large / braided oval / round / sheepskin / runner)
- Fireplace wall (mantel fireplace / low bookcase / sideboard)
- Bookcase (tall / low / ladder shelf / glazed / wall shelf)
- All 8 plants are interchangeable at each of the 3 plant spots: monstera, olive tree, fern,
  cactus, succulent trio, snake plant, ivy shelf, pothos
- Living art (gallery wall / one print / small print)
- Bed (double / single), wardrobe (double / narrow / tall chest)
- Bedroom art

Switches and lamps:

- Floor lamp, table lamp, bedside lamp, ceiling light, bedroom pendant, desk fan (oscillating)
- The wall switch by the door toggles the ceiling light. Time of day is now in the `T` room settings
  panel, so the switch panel only shows power.
- Day starts with every lamp off and the UI reporting **Off**. Evening/Night switch the lamps on (and
  their panels update to **On**), so the chips always match the real lights.
- The ceiling fixture uses three downward spots instead of one omni light; the bedroom pendant adds
  its stronger downward spot; the fireplace glow is a warm spot aimed into the living room so it no
  longer bleeds through the divider into the bedroom.

## Latest fix set

1. **Lights start off and stay in sync.** Day starts with every lamp off and its panel showing
   **Off**. Evening/Night switch lamps on and the panels/`on` state update with them. Off shades
   read as pale fabric, not black holes, and a lamp switched on during the day gives visible feedback.
2. **Room settings panel (`T`).** Day / Evening / Night and the floor colour theme are now a separate,
   always-available panel; the `Flooring` panel only changes floor materials and the ceiling panel
   only handles power.
3. **All plants.** All 8 plant prefabs are selectable at each of the 3 plant spots, including the
   formerly static snake plant by the east window. The pothos is a ceiling-hung model in the pack, so
   it is lifted to ceiling height when picked at a plant spot instead of dropping below the floor.
4. **Chairs.** The living armchair faces the coffee table and the bedroom reading chair faces into
   the room/bed instead of the window.
5. **Bookcase.** The tall bookcase is now interactable with tall, low, ladder, glazed and wall-shelf
   variants. No extra models were needed.
6. **Whole-surface highlight.** Floor customisation highlights every floor tile; ceiling
   customisation highlights every ceiling tile, not one panel.
7. **Light fixes.** The three-arm ceiling fixture now casts three downward spots; the bedroom pendant
   has a stronger downward spot; the fireplace glow is a warm spot aimed into the living room and can
   no longer bleed through the divider.

## Rebuilding

Open the project in Unity 6000.3.17f1 and use the **Interior Demo** menu:

- `Rebuild Scene` — regenerates `Assets/Scenes/CozyDemo.unity` from `Assets/Demo/Editor/DemoBuild.cs`
- `Render Shots` — 8 PNGs in `Tools/Shots/` (editor camera, for layout checks)
- `Build WebGL` — player into `Builds/WebGL`
- `Build Everything` — scene + shots + Windows + WebGL

Batch entry points (Editor must be closed):

```powershell
.\Tools\unity.ps1 -Method InteriorDemo.EditorTools.DemoBuild.Rebuild   -Tag scene
.\Tools\unity.ps1 -Method InteriorDemo.EditorTools.DemoBuildWeb.Build  -Tag webgl
.\Tools\unity.ps1 -Method InteriorDemo.EditorTools.DemoPipeline.BuildAll -Tag all
```

## WebGL notes

- IL2CPP, managed stripping Low, exception support None, compression Disabled, linear colour space,
  MSAA 4, URP Forward renderer. Player: 56.4 MB; delivery zip: 17.4 MB.
- Custom template at `Assets/WebGLTemplates/Cozy/index.html` (warm loading screen, full-bleed canvas).
- **Realtime shadows are off on purpose.** The pack shaders sample URP's shadow comparison sampler;
  WebGL rejects that draw when the shadow map cannot be bound, which made every painted surface
  vanish. The painted look is carried by the pack's vertex AO, edge light and warm/cool wrap, so
  the room reads the same without the shadow pass (and runs faster). See the comment at the top of
  the `ForwardLit` pass in `Assets/CozyInteriors/Shaders/CI_Soft.shader`.
- `CI_Soft.shader` / `CI_SoftCommon.hlsl` also carry a small `_Tint` addition used for wall paint and
  the selection highlight; the pack's own materials are untouched.

## Source layout

```
Assets/Demo/Runtime/      PlayerRig, DemoUI, DemoHighlighter, DemoAction + Swap/Door/Toggle/Room actions,
                          ActionProxy, DemoLighting, RoomSettingsAction, FireplaceLightGuard
Assets/Demo/Editor/       DemoBuild (scene), DemoShots (reference renders), DemoBuildWeb / DemoBuildWin / DemoPipeline / DemoDiag
Assets/CozyInteriors/     imported art pack (prefabs, shaders, themes, lighting presets, icons)
Assets/Scenes/            CozyDemo.unity (the demo) and the untouched URP SampleScene
Assets/WebGLTemplates/    Cozy loading screen
Tools/                    batch runner, logs, reference shots, earlier browser smoke-test captures
Builds/                   WebGL player (Builds/WebGL) and the delivery zip (Builds/CozyCorner-WebGL.zip)
```
