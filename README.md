# Riverhold

**Riverhold** is a compact real-time strategy skirmish built in **Unity 6** and exported for the web (WebGL). Command the Azure Vanguard from the south-west quadrant of a symmetric, river-crossed battlefield, grow your economy, raise an army, and tear down every rival castle before they destroy yours.

![Genre](https://img.shields.io/badge/genre-RTS-1f6feb) ![Engine](https://img.shields.io/badge/engine-Unity%206-222c37) ![Platform](https://img.shields.io/badge/platform-WebGL-f2c766)

## Play

- **Play on itch.io:** https://neomordred.itch.io/riverhold
- **WebGL package:** [`dist/Riverhold-WebGL-itch.zip`](dist/Riverhold-WebGL-itch.zip) (13.3 MB) — the same HTML5 zip that is deployed to the itch.io channel `html5`.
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
- **Independent AI commanders.** Every computer opponent has its own `AIController` instance with its own economy, build order, production cycle, defense towers, target selection, timers and random seed. Opponents are not scripted as a group and may attack each other as well as the player.
- **One balanced map.** The 88 x 88 battlefield is rotationally symmetric: two rivers cross at the centre and divide the land into four equal quadrants. Four wooden bridges are the only crossings. Starting positions, resource access and bridge distances are identical for every realm.
- **Starting forces.** Every active team begins with one **Castle** and **two Builders** plus 300 gold.
- **Construction.** Builders can place and construct **Barracks** (150 gold), **Farms** (100 gold) and **Towers** (125 gold). Builders walk to the site and build automatically; extra Builders speed construction. Unfinished sites can be assisted by right-clicking them with Builders selected.
- **Ranged defense towers.** A completed Tower automatically fires 22-damage bolts at the nearest enemy within **10.5 range**, with a 1.4-second cooldown. Towers are static, have 900 HP and are built by Builders with **T**.
- **Army production.** A completed **Barracks** trains **Archers**, **Soldiers** and **Cavalry** with a visible queue, costs and build timers. **Right-click ground with a Barracks selected to set a rally point**; newly trained units walk there automatically. A Castle can train replacement Builders.
- **Quality-of-life selection.** **Double-click a unit** to select every living unit of the same type you own. Shift-click and drag-box selection still work as before.
- **Passive farm income.** Every completed Farm generates **+25 gold every 3 seconds**. The HUD shows current income per tick and a countdown to the next payout.
- **Rock-paper-scissors combat.** Soldiers deal bonus damage to Cavalry, Cavalry to Archers, and Archers to Soldiers. Units auto-acquire nearby enemies, chase within a leash and return to their guard point.
- **Team-aware unit collision.** Enemy units physically block movement (with swept collision so fast units cannot tunnel through them), while same-team units can pass through each other.
- **Castle elimination rule.** When a team's Castle is destroyed, that team is eliminated: all of its units and buildings are removed. The player wins once every rival realm is eliminated; the player loses if their own Castle falls.
- **Full RTS interface.** Box selection, shift-add selection, right-click move/attack/assist, formation moves, building placement ghost with validity feedback, health bars, construction/training progress, live minimap with camera viewport and click-to-jump, dispatches feed, pause menu, help overlay and a post-match stats screen.

## Controls

| Input | Action |
| --- | --- |
| Left-click | Select a unit or building |
| Double-click unit | Select all living units of that type you own |
| Left-drag | Box-select your units |
| Shift + left-click / drag | Add to or toggle selection |
| Right-click ground | Move selected units (formation) |
| Right-click ground (Barracks selected) | Set the Barracks rally point |
| Right-click enemy | Attack that unit or building |
| Right-click unfinished site (Builders selected) | Assist construction |
| B / F / T | Build Barracks / Farm / Tower (Builder selected) |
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
| Tower | 125g / 7s build | 900 | 22 | 10.5 | - | Auto-fires at the nearest enemy every 1.4s |
| Castle | - | 2600 | - | - | - | Loss eliminates the whole team |

- Starting gold: **300** for every active team.
- Unit cap: **45** per team.
- All teams are hostile to one another (free-for-all skirmish).
- AI commanders target a randomly chosen living rival when they launch a wave, keep a small home guard, retrain lost Builders, rebuild a destroyed Barracks and add one or two defense towers as their economy grows.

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
4. Use **Riverhold > Build WebGL + Deploy to itch.io** to build `Builds/WebGL/`, repackage `dist/Riverhold-WebGL-itch.zip` and push it to itch.io automatically. **Riverhold > Build WebGL (no deploy)** builds without uploading.

Command line build (builds, packages and deploys to itch.io):

```powershell
& "C:\Program Files\Unity\Hub\Editor\6000.2.8f1\Editor\Unity.exe" `
  -batchmode -nographics -quit `
  -projectPath "C:\Repositories\RTSdemo" `
  -buildTarget WebGL `
  -executeMethod Riverhold.EditorTools.ProjectBuilder.BuildWebGL `
  -logFile build.log
```

Use `-executeMethod Riverhold.EditorTools.ProjectBuilder.BuildWebGLNoDeploy` for a local-only batch build.

### Automatic itch.io deploy after each build

The Unity build pipeline is wired to deploy on every successful build:

1. `ProjectBuilder.BuildWebGL` builds the WebGL player into `Builds/WebGL/`.
2. It invokes `tools/publish-itch.ps1`.
3. That script runs `tools/package-itch.ps1` to recreate `dist/Riverhold-WebGL-itch.zip`, then runs Butler on the build folder whose contents are inside the zip:

```powershell
butler push Builds\WebGL neomordred/riverhold:html5 --userversion <version> --if-changed
```

Butler hashes the build files and only uploads changed chunks after the first push, so follow-up deploys are quick; if nothing changed, `--if-changed` exits without creating a new build. (The script pushes the directory rather than the zip archive because directory sources diff exactly, while repushing a freshly zipped archive would create a tiny metadata-only patch each time. The zip and directory contain the same files.) If Butler or its credentials are unavailable on a machine, the deploy step is skipped with a warning (exit code 3) and the build still succeeds; a real packaging or network failure is logged as an error (and fails batch-mode builds).

- **Local credentials:** `BUTLER_API_KEY` in the environment, or Butler's existing `%USERPROFILE%\.config\itch\butler_creds` file (used on this machine). No key is stored in the repo.
- **Version string:** `<bundleVersion>+<short git sha>[-dirty]` by default, or pass `-Version` to `publish-itch.ps1`.
- **Manual deploy without rebuilding Unity:**

```powershell
powershell -ExecutionPolicy Bypass -File tools\publish-itch.ps1
powershell -ExecutionPolicy Bypass -File tools\publish-itch.ps1 -DryRun
```

- **What Butler pushes:** the files from `Builds/WebGL/` (identical to the contents of `dist/Riverhold-WebGL-itch.zip`) into the `html5` channel. `--if-changed` makes no-op pushes harmless.
- **Target:** `neomordred/riverhold:html5` (override with `-Target`).

### GitHub Actions deploy

`.github/workflows/deploy-itch.yml` runs when:

- `dist/Riverhold-WebGL-itch.zip` is changed on `main`,
- a GitHub release is published, or
- the workflow is started manually (`workflow_dispatch`).

It installs Butler on the runner, extracts the committed `dist/Riverhold-WebGL-itch.zip`, and pushes the extracted files to `neomordred/riverhold:html5` using the `BUTLER_API_KEY` repository secret (`--if-changed`). The secret is configured on the repository.

The workflow deploys the packaged zip already in the repo; it does not compile Unity in the cloud. To rebuild Unity on every code push, add a Unity build job (for example with GameCI) and the required Unity license secrets before the deploy step.

The project uses `Assets/WebGLTemplates/Riverhold/index.html`: a full-window canvas with a styled loading screen and no footer clutter. The build has compression disabled so it works on any static host, including itch.io, without server configuration. Engine code stripping is disabled in `ProjectBuilder.SetupProject` because all scene objects and components are created at runtime; this avoids stripped native classes (such as the primitive colliders used only while extracting built-in meshes) from logging errors in the browser console.

To rebuild the itch.io package after a WebGL build:

```powershell
powershell -ExecutionPolicy Bypass -File tools\package-itch.ps1
```

The script zips the *contents* of `Builds/WebGL/` with forward-slash entry names, so `index.html` sits at the zip root. `dist/Riverhold-WebGL-itch.zip` in this repository is the verified output of that script.

## Publishing to itch.io

Live page: **https://neomordred.itch.io/riverhold** (project `neomordred/riverhold`, Butler channel `html5`).

### One-time channel setup

Butler has already pushed the first build to the `html5` channel (upload `#21449996`, build `#2719948`). Like any Butler-created HTML channel, it has to be marked as browser-playable once on itch.io:

1. Open the game's **Edit game** page: **https://itch.io/game/edit/5618568** (log in as NeoMordred).
2. Find the **html5** upload created by Butler. The page currently still embeds the earlier manual zip upload, so there are two HTML uploads until this is switched.
3. Tick **"This file will be played in the browser"** for the Butler **html5** upload, select it as the upload used by the page embed, and delete or hide the older manually uploaded zip so there is only one HTML upload.
4. Set the embed viewport to **1280 x 720** (16:9) and enable the fullscreen button. The UI's native reference is 1600 x 900 and scales cleanly; 1280 x 720 is the best default for the in-page itch.io frame, while fullscreen uses the player's monitor.
5. In the **Cover image** section, upload [`docs/itch/itch-cover-1260x1000.png`](docs/itch/itch-cover-1260x1000.png). It follows itch.io's 315:250 cover ratio; `docs/itch/itch-cover-630x500.png` and `docs/itch/itch-cover-315x250.png` are the same artwork at the recommended and minimum sizes.
6. Save the page.

After that, every automatic deploy updates the `html5` channel in place — no manual zip uploads are needed. (Butler cannot change the browser-playable flag or page embed settings through its API, which is why this switch is a one-time dashboard step.)

### Manual upload fallback

If you ever need to upload by hand instead of using Butler:

1. Go to the game's **Edit game** page.
2. Upload [`dist/Riverhold-WebGL-itch.zip`](dist/Riverhold-WebGL-itch.zip) (the zip contains `index.html` and the `Build/` folder at its root).
3. Tick **"This file will be played in the browser"**.
4. Set the viewport to **1280 x 720** and enable fullscreen.
5. Save and publish.

Ready-to-paste page copy, tagline, controls and tags are in [`docs/ITCH_IO.md`](docs/ITCH_IO.md).

## Project structure

```
Assets/
  Editor/ProjectBuilder.cs        Project setup, WebGL build and automatic itch.io deploy hook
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
  Riverhold-WebGL-itch.zip        Packaged HTML5 build deployed to itch.io
tools/
  package-itch.ps1                Rebuilds dist zip from Builds/WebGL
  publish-itch.ps1                Packages + pushes to itch.io via Butler
.github/workflows/
  deploy-itch.yml                 Pushes the repo zip to itch.io on zip change/release/manual run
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
- Defense Tower placement via hotkey **T**, construction completion, selection UI, and automatic projectile fire damaging and killing an enemy inside its 10.5 range.
- Barracks rally point set with a real right-click; a newly trained unit is verified to walk to the rally point.
- Double-click a Builder selects all owned Builders in one action.
- Pause, resume, field manual and return to main menu.
- Three independent AIs developing simultaneously: each built its own Barracks and four Farms, trained its own army, and launched its first wave at a different rival (`3`, `1`, `0`).
- Castle destruction wipes out every unit and building of that team and removes its AI controller; all rival castles eliminated -> victory; player Castle destroyed -> defeat; Play Again recreates a fresh 3-opponent match.
- Team-aware collision: a unit ordered through a friendly unit reaches its destination, while a unit ordered through an enemy unit is stopped without crossing its center (minimum separation maintained, no tunnelling).
- The packaged itch.io zip was extracted and smoke-tested separately through menu, lobby, battle start and active AI.

## License

MIT - see [LICENSE](LICENSE).
