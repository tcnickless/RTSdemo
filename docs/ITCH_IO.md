# Riverhold - itch.io page copy

Live page: **https://neomordred.itch.io/riverhold**
Edit page (log in as NeoMordred): **https://itch.io/game/edit/5618568**

Butler target: `neomordred/riverhold:html5` — builds are pushed automatically by `tools/publish-itch.ps1` after each Unity WebGL build (and by `.github/workflows/deploy-itch.yml` for repo zip updates/releases).

One-time dashboard step: on the Edit page, tick **"This file will be played in the browser"** for the Butler-created **html5** upload, select it for the page embed, and remove or hide any older manual zip upload.

## Cover / profile thumbnail

Upload **`docs/itch/itch-cover-1260x1000.png`** as the project's **Cover image** on the Edit game page. itch.io displays the cover on the game page, in search/browse listings and on your profile. It uses the recommended **315:250** aspect ratio (1260x1000); the same design is also provided at 630x500 and 315x250 for previewing. The cover is built from a staged in-game hero shot plus custom title typography via `tools/make-cover.ps1` (source art: `docs/itch/hero-art.png`).

Use this copy on the itch.io project page. The packaged HTML5 file is `dist/Riverhold-WebGL-itch.zip`.

## Short description (tagline)

Crossed rivers. Four realms. One survivor. A compact real-time strategy skirmish with independent AI commanders.

## Page description

**RIVERHOLD** is a compact real-time strategy skirmish played on one hand-crafted, perfectly symmetric battlefield.

Two rivers cut the land into four equal quadrants. Four wooden bridges are the only crossings. You command the Azure Vanguard from the south-west; one, two or three rival commanders hold the remaining corners. Every rival runs its own economy, builds its own base, trains its own army and picks its own targets.

### How it plays

- **Start with a Castle and two Builders.** Your Castle is your lifeline: if it is destroyed, your entire team is wiped out.
- **Build an economy.** Builders construct Barracks, Farms and Towers. Every completed Farm pays **+25 gold every 3 seconds**.
- **Raise an army.** A Barracks trains **Archers**, **Soldiers** and **Cavalry**. Each counters another type: Soldiers beat Cavalry, Cavalry beat Archers, Archers beat Soldiers.
- **Hold the line with towers.** Defense Towers automatically fire at the nearest enemy within 10.5 range. Place them to protect bridges, farms and your Castle.
- **Cross the bridges.** March your army over the rivers, break the enemy Castle and move on to the next realm.
- **Last realm standing wins.** Rival AIs fight each other too, so the battlefield never stays still.

### Play a skirmish

1. Press **Start Skirmish**.
2. Choose **1, 2 or 3 AI opponents** in the lobby.
3. Deploy to battle.

### Controls

| Input | Action |
| --- | --- |
| Left-click | Select a unit or building |
| Left-drag | Box-select units |
| Double-click a unit | Select all units of that type you own |
| Right-click | Move, attack or assist construction |
| Right-click ground with Barracks selected | Set the Barracks rally point |
| B / F / T | Build Barracks / Farm / Tower (Builder selected) |
| 1 / 2 / 3 | Train Archer / Soldier / Cavalry (Barracks) |
| W A S D / arrows / screen edge | Pan camera |
| Mouse wheel / middle-drag | Zoom / pan |
| Space | Jump to your Castle |
| Esc | Cancel placement, close help or pause |
| F1 | Field manual |

Select a Builder and press **B** to place a Barracks (150 gold), **F** to place a Farm (100 gold) or **T** to place a Tower (125 gold), then click open ground. Select a Barracks and press **1**, **2** or **3** to queue troops.

### Features

- Full main menu, pre-match lobby, pause menu, field manual, dispatches feed and post-match stats
- Runtime-drawn 3D battlefield with animated rivers, wooden bridges and four distinct realms
- Live minimap with click-and-drag camera control
- Independent AI commanders with their own build orders, defense towers, production cycles and attack waves
- Constructible ranged defense Towers with automatic enemy targeting and projectiles
- Barracks rally points so newly trained units march to a chosen gathering spot
- Double-click unit-type selection for fast army control
- Balanced free-for-all rules: every active realm starts with 300 gold, a Castle and two Builders
- Mouse and keyboard controls; 1600 x 900 responsive layout

### Technical

- Built with Unity 6 (WebGL)
- Mouse and keyboard recommended; desktop browser required
- No downloads, accounts or external assets: everything is generated in the build

## Tags

`real-time strategy`, `rts`, `strategy`, `skirmish`, `base building`, `single player`, `ai`, `fantasy`, `unity`, `webgl`

## Genre and platform settings

- **Kind of project:** HTML
- **Upload:** `Riverhold-WebGL-itch.zip`
- **Embed:** yes, viewport **1280 x 720** (16:9; native UI reference is 1600 x 900, tested at 1280x720, 1366x768 and 1600x900)
- **Fullscreen button:** enabled (recommended)
- **Price:** free (or pay what you want)
