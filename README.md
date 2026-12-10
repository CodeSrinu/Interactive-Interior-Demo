# Cozy Corner — Interactive Interior Demo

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
| `1` – `9` | Pick an option while a panel is open |
| Click a chip | Same as the number key |
| `E` or `Esc` | Close the open panel |

**The camera never moves or detaches.** Opening a panel stops movement and frees the cursor so you
can click chips, while the camera stays exactly where you are standing. Whatever you aim at is
highlighted: furniture and lamps get a warm lift; a single wall panel or floor tile gets a faint cool
lift so you can see exactly which piece the panel will change.

## What can be changed

Room-wide:

- **Paintwork** (walls): 6 paint colours, 6 wall surfaces (paint, dado, stripes, dots, lower tile, brick)
- **Flooring** (floor): 6 floors (planks, herringbone, square tile, hex tile, terrazzo, carpet)
  and 4 colour moods (Honey, Sage, Walnut, Linen)
- **Windows** ×3: sash, casement, frosted
- **Front door**: panel, plank, glazed, French — it stays closed so the demo never exposes the
  empty exterior

Furniture and decor:

- Sofa (three-seat / loveseat), armchair (wingback / rocking chair / pouf / floor cushion)
- Coffee table (coffee table / footstool / side table)
- Rug (large / braided oval / round / sheepskin / runner)
- Fireplace wall (mantel fireplace / low bookcase / sideboard)
- Living plant (monstera / olive tree / cactus / succulents), living art (gallery wall / one print / small print)
- Bed (double / single), wardrobe (double / narrow / tall chest)
- Bedroom art and bedroom plant

Switches and lamps:

- Floor lamp, table lamp, bedside lamp, ceiling light, bedroom pendant, desk fan (oscillating)
- The wall switch by the door toggles the ceiling light and its panel also sets **Day / Evening / Night**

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
  MSAA 4, URP Forward renderer, 56 MB player, 16.5 MB zip.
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
Assets/Demo/Runtime/      PlayerRig, DemoUI, DemoHighlighter, DemoAction + Swap/Door/Toggle/Room actions, ActionProxy, DemoLighting
Assets/Demo/Editor/       DemoBuild (scene), DemoShots (reference renders), DemoBuildWeb / DemoBuildWin / DemoPipeline / DemoDiag
Assets/CozyInteriors/     imported art pack (prefabs, shaders, themes, lighting presets, icons)
Assets/Scenes/            CozyDemo.unity (the demo) and the untouched URP SampleScene
Assets/WebGLTemplates/    Cozy loading screen
Tools/                    batch runner, logs, reference shots, earlier browser smoke-test captures
Builds/                   WebGL player (Builds/WebGL) and the delivery zip (Builds/CozyCorner-WebGL.zip)
```
