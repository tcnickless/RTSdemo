# Riverhold

**Riverhold** is a compact real-time strategy skirmish built in **Unity 6** and exported for the web (WebGL). Command the Azure Vanguard from the south-west quadrant of a symmetric, river-crossed battlefield, grow your economy, raise an army, and tear down every rival castle before they destroy yours.

![Genre](https://img.shields.io/badge/genre-RTS-1f6feb) ![Engine](https://img.shields.io/badge/engine-Unity%206-222c37) ![Platform](https://img.shields.io/badge/platform-WebGL-f2c766)

## Play

- **WebGL (itch.io):** download [`dist/Riverhold-WebGL-itch.zip`](dist/Riverhold-WebGL-itch.zip) (13.3 MB), then upload the zip as an HTML5 project on itch.io (see [Publishing to itch.io](#publishing-to-itchio)).
- **Run locally:** unzip the package (or use `Builds/WebGL/` after building) and serve it over HTTP (see [Run locally](#run-locally)).

## Screenshots

| Main menu | Skirmish lobby |
| --- | --- |
| ![Riverhold main menu](docs/screenshots/main-menu.png) | ![Skirmish lobby with three AI opponents](docs/screenshots/lobby.png) |

| Building a Farm | An independent AI crosses a bridge |
| --- | --- |
| ![Placing a Farm with the build ghost and builder command cards](docs/screenshots/building.png) | ![Violet Covenant cavalry crossing a bridge toward the player's base](docs/screenshots/crossing.png) |

| Your base, Barracks and economy | The symmetric four-realm battlefield |
| --- | --- |
| ![Player base with Castle, Barracks, Farm, Archer and training panel](docs/screenshots/gameplay.png) | ![Zoomed-out view of the crossed rivers, four bridges and all four realms](docs/screenshots/map-overview.png) |

| Field manual | Victory |
| --- | --- |
| ![How to Play overlay](docs/screenshots/field-manual.png) | ![Victory screen with post-match statistics](docs/screenshots/victory.png) |

## Features

- **Main menu** with title, battlefield briefing and a prominent **Start Skirmish** prompt (plus a How to Play field manual).
- **Pre-match lobby** where you choose **1, 2 or 3 AI opponents**. Each opponent occupies its own quadrant and is active or inactive accordingly.
- **Independent AI commanders.** Every computer opponent has its own `AIController` instance with its own economy, build order, production cycle, target selection, timers and random seed. Opponents are not scripted as a group and may attack each other as well as the player.
- **One balanced map.** The 88 x 88 battlefield is rotationally symmetric: two rivers cross at the centre and divide the land into four equal quadrants. Four wooden bridges are the only crossings. Starting positions, resource access and bridge distances are identical for every realm.
- **Starting forces.** Every active team begins with one **Castle** and **two Builders** plus 300 gold.
- **Construction.** Builders can place and construct **Barracks** (150 gold) and **Farms** (100 gold). Builders walk to the site and build automatically; extra Builders speed construction. Unfinished sites can be assisted by right-clicking them with Builders selected.
- **Army production.** A completed **Barracks** trains **Archers**, **Soldiers** and **Cavalry** with a visible queue, costs and build timers. A Castle can train replacement Builders.
- **Passive farm income.** Every completed Farm generates **+25 gold every 3 seconds**. The HUD shows current income per tick and a countdown to the next payout.
- **Rock-paper-scissors combat.** Soldiers deal bonus damage to Cavalry, Cavalry to Archers, and Archers to Soldiers. Units auto-acquire nearby enemies, chase within a leash and return to their guard point.
- **Castle elimination rule.** When a team's Castle is destroyed, that team is eliminated: all of its units and buildings are removed. The player wins once every rival realm is eliminated; the player loses if their own Castle falls.
- **Full RTS interface.** Box selection, shift-add selection, right-click move/attack/assist, formation moves, building placement ghost with validity feedback, health bars, construction/training progress, live minimap with camera viewport and click-to-jump, dispatches feed, pause menu, help overlay and a post-match stats screen.

## Controls

| Input | Action |
| --- | --- |
| Left-click | Select a unit or building |
| Left-drag | Box-select your units |
| Shift + left-click / drag | Add to or toggle selection |
| Right-click ground | Move selected units (formation) |
| Right-click enemy | Attack that unit or building |
| Right-click unfinished site (Builders selected) | Assist construction |
| B / F | Build Barracks / Farm (Builder selected) |
| 1 / 2 / 3 | Train Archer / Soldier / Cavalry (Barracks); 1 trains a Builder at the Castle |
| W A S D / arrow keys / screen edge | Pan camera |
| Mouse wheel | Zoom |
| Middle-mouse drag | Pan camera |
| Space | Jump to your Castle |
| Minimap click / drag | Jump the camera |
| F1 | Toggle the field manual |
| Esc | Cancel placement / close help / pause / resume |

## Rules and balance

| Entity | Cost | HP | Damage | Range | Speed | Notes |
| --- | ---: | ---: | ---: | ---: | ---: | --- |
| Builder | 60g / 5s (Castle) | 90 | 6 | 1.5 | 5.2 | Builds at 1x speed |
| Archer | 85g / 6s | 95 | 16 | 8.5 | 4.1 | Ranged, 1.25x vs Soldiers |
| Soldier | 95g / 7s | 185 | 18 | 1.6 | 3.9 | 1.5x vs Cavalry |
| Cavalry | 135g / 9s | 235 | 25 | 1.75 | 5.9 | 1.5x vs Archers |
| Barracks | 150g / 8s build | 950 | - | - | - | Trains the army; 5-slot queue |
| Farm | 100g / 5.5s build | 500 | - | - | - | +25 gold every 3 seconds |
| Castle | - | 2600 | - | - | - | Loss eliminates the whole team |

- Starting gold: **300** for every active team.
- Unit cap: **45** per team.
- All teams are hostile to one another (free-for-all skirmish).
- AI commanders target a randomly chosen living rival when they launch a wave, keep a small home guard, retrain lost Builders and rebuild a destroyed Barracks.

## The map

- World bounds: `[-44, 44]` on both axes (88 x 88 units).
- Vertical river: `|x| < 3.7`; horizontal river: `|z| < 3.7`.
- Bridges: east-west bridges cross the vertical river at `z = ±20`; north-south bridges cross the horizontal river at `x = ±20`.
- Start positions: Azure Vanguard (player) south-west `(-25, -25)`, Crimson Legion north-west `(-25, 25)`, Amber Dominion north-east `(25, 25)`, Violet Covenant south-east `(25, -25)`.
- Opponent counts map to: 1 AI -> Crimson; 2 AIs -> Crimson + Amber; 3 AIs -> Crimson + Amber + Violet.

## Run locally

A WebGL build needs an HTTP server (opening `index.html` directly from disk will not work).

If you have Python:

```powershell
cd Builds/WebGL
python -m http.server 8123
# open http://127.0.0.1:8123
```

Or with Node.js:

```powershell
cd Builds/WebGL
npx http-server -p 8123 -c-1
# open http://127.0.0.1:8123
```

## Open and build in Unity

Requirements: Unity **6000.2.8f1** (Unity 6.2) with the **WebGL Build Support** module. The project uses the built-in render pipeline and UGUI only, with no external asset packages.

1. Open the project folder `RTSdemo` in Unity Hub.
2. Open `Assets/Scenes/Main.unity` (an intentionally empty scene: `GameBootstrap` starts automatically via `RuntimeInitializeOnLoadMethod`).
3. Press **Play**.
4. Menu **Riverhold > Build WebGL (itch.io)** produces `Builds/WebGL/`.

Command line build:

```powershell
& "C:\Program Files\Unity\Hub\Editor\6000.2.8f1\Editor\Unity.exe" `
  -batchmode -nographics -quit `
  -projectPath "C:\Repositories\RTSdemo" `
  -buildTarget WebGL `
  -executeMethod Riverhold.EditorTools.ProjectBuilder.BuildWebGL `
  -logFile build.log
```

The project uses `Assets/WebGLTemplates/Riverhold/index.html`: a full-window canvas with a styled loading screen and no footer clutter. The build has compression disabled so it works on any static host, including itch.io, without server configuration. Engine code stripping is disabled in `ProjectBuilder.SetupProject` because all scene objects and components are created at runtime; this avoids stripped native classes (such as the primitive colliders used only while extracting built-in meshes) from logging errors in the browser console.

To rebuild the itch.io package after a WebGL build:

```powershell
powershell -ExecutionPolicy Bypass -File tools\package-itch.ps1
```

The script zips the *contents* of `Builds/WebGL/` with forward-slash entry names, so `index.html` sits at the zip root. `dist/Riverhold-WebGL-itch.zip` in this repository is the verified output of that script.

## Publishing to itch.io

1. Create a new project on itch.io with **Kind of project: HTML**.
2. Upload [`dist/Riverhold-WebGL-itch.zip`](dist/Riverhold-WebGL-itch.zip) (the zip contains `index.html` and the `Build/` folder at its root).
3. Tick **"This file will be played in the browser"**.
4. Set viewport to **1600 x 900** (or enable fullscreen); the UI scales responsively from 16:9.
5. Save and publish.

Ready-to-paste page copy, tagline, controls and tags are in [`docs/ITCH_IO.md`](docs/ITCH_IO.md).

## Project structure

```
Assets/
  Editor/ProjectBuilder.cs        Project setup + WebGL batch build
  Plugins/WebGL/RiverholdDebug.jslib  Browser telemetry bridge for automated tests
  Resources/MatOpaque.mat         Runtime material templates (guarantees shader inclusion)
  Resources/MatTransparent.mat    Placement ghost template
  Scenes/Main.unity               Empty boot scene
  WebGLTemplates/Riverhold/       Full-window itch.io WebGL template
  Scripts/
    Core/      Config, map data, A* pathfinder, primitives, FX, SFX, GameManager, bootstrap, debug bridge
    World/     Procedural map builder, animated water, building and unit models
    Gameplay/  Team, Unit, Building, Projectile, SelectionController, AIController
    Input/     CameraController, BattleInput
    UI/        UiKit, UIManager (menu / lobby / HUD / overlays), minimap, world-space health bars
dist/
  Riverhold-WebGL-itch.zip        Ready-to-upload itch.io HTML5 package
```

### Architecture notes

- **No prefabs or imported art.** Everything is generated at runtime from Unity primitives, generated textures and code-built UGUI. This keeps the repository self-contained and the WebGL build under 14 MB zipped.
- **Pathfinding.** `Pathfinder` runs A* over an 88 x 88 grid. Rivers/bridges are static terrain; building footprints register dynamic blocked rectangles. Paths are string-pulled and followed with local separation steering.
- **AI independence.** Each `AIController` is attached to its own team. It chooses its own build spots, assigns its own Builders, queues its own units, and selects attack targets from its own `System.Random` instance. There is no shared AI brain or wave scheduler.
- **Deterministic simulation logic.** The gameplay code avoids external services and runs fully client-side.

## Automated verification

The WebGL build exposes a lightweight telemetry bridge (`DebugBridge` + `RiverholdDebug.jslib`) used by end-to-end browser tests during development. It publishes `window.__riverholdState` (phase, gold, team stats, units, buildings, selection, placement state, AI wave data) and accepts `unityInstance.SendMessage("GameBootstrap", "DebugCommand", "...")` for test setup. It does not affect normal play.

Verified in headless Chromium against the built WebGL player (49/49 checks, zero console errors, zero page errors), covering:

- Main menu load and Start Skirmish -> lobby -> deploy flow.
- Lobby opponent selector for 1 AI and 3 AI, active/inactive team slots, starting Castles, Builders and 300-gold funding.
- Bridge pathfinding probes: routes to adjacent quadrants detour over bridges and are longer than the straight line.
- Real mouse selection of a Builder, Barracks placement via the command card and world click, hotkey **F** for Farm placement, and builders completing both buildings.
- Farm passive income: exactly +25 gold per completed Farm every 3 simulated seconds.
- Training an Archer from the Barracks (cost, queue, spawn).
- Pause, resume, field manual and return to main menu.
- Three independent AIs developing simultaneously: each built its own Barracks and four Farms, trained its own army, and launched its first wave at a different rival (`3`, `1`, `0`).
- Castle destruction wipes out every unit and building of that team and removes its AI controller; all rival castles eliminated -> victory; player Castle destroyed -> defeat; Play Again recreates a fresh 3-opponent match.
- The packaged itch.io zip was extracted and smoke-tested separately through menu, lobby, battle start and active AI.

## License

MIT - see [LICENSE](LICENSE).
