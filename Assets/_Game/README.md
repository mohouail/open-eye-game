`Research_CircularMovement` is an old prototype kept for reference. It is NOT part of the game; don't copy code from it.

# Open Eye: game folder

## Rules for working on this project

- **Prefabs, scenes and level layouts ARE the design.** Code is for behavior only.
- **Never generate, rebuild or overwrite prefabs, scenes or layouts from code.** To change an existing asset, make a
  minimal targeted edit (one value, one added component), or write the exact manual steps to do in Unity.
- **An editor tool may only CREATE an asset that doesn't exist yet.** It never replaces one.
- **Never run Unity from the command line while the editor is open.**

## Folders

```
_Game/
  Scripts/
    Core/    GameManager (lives, timer, pause, game state, events), ProgressionTracker (parts, waves), CameraFraming
    Player/  RobotController (jump/drill state machine), RobotHealth (hits, invincibility), RobotVisual (run/drill sprite)
    World/   Planet (spin), Hazard (Obstacle = Barrel / Hole / Trench / Meteor), Trench (dug gap), Collectible,
             CollectibleVisual (bob, glow, pickup), CollectibleWave, Meteor, MeteorSpawner,
             CameraBackground (starfield, sized to cover the view)
    Level/   LevelData (settings), LevelLayout (layout prefab root), PlanetSnap, LevelSpawner
    UI/      GameUI (HUD, pickup popup, panels)
    Editor/  LevelPreview (shows the level in the Game scene while not playing),
             WebBuild (Tools > Open Eye > Build Web / Build and Run Web)
  Art/       Characters/ (robot_run, robot_drill), Collectibles/ (fan), Obstacles/ (barrel),
             Projectiles/ (meteor), FX/ (glow, meteor warning), UI/ (panel box, HUD/), World/ (planet, stars),
             Sprite_2x.preset
  Fonts/     Firjar (.ttf) + Firjar SDF (static TextMeshPro font asset)
  Resources/Shaders/  TrenchUnlit (mesh shader for trenches)
  Materials/ NoFriction (the robot's physics material)
  Prefabs/   Planet, Robot, Barrel, Collectible, Projectiles/Meteor, UI/GameUI
  Levels/    Level_01.asset + Layout_01.prefab, ...
  Scenes/    Game.unity
```

## Art

**All art is exported @2x and imported at PPU 200.**

- The artboards are 1920x1080 and the camera is Orthographic Size 5.4, so 1 unit = 100 design px.
  An @2x PNG at PPU 200 therefore shows at its design size without any scaling.
- `Art/Sprite_2x.preset` is the Preset Manager default for PNGs under `Art/` (Sprite, Single,
  pivot Bottom Center, no compression, Bilinear, max 4096, PPU 200). New sprites need no manual setup.
  Exceptions set by hand: `barrel.png` (a 1x export, PPU 100, until `barrel@2x.png` replaces it),
  everything the UI uses in `Art/UI/` (1x, PPU 100, pivot Center; `rounded_box.png` also has a 36 px border),
  and `meteor@2x.png`, `Art/FX/` and `Art/World/` (pivot Center).
- Prefabs: logic and colliders on the **root**, art on a child named **Visual**. Never scale a prefab
  root, and don't scale Visual children to fix sizes: PPU sets the size.
- The planet radius is 18.96 (1896 px in the design doc). The surface top is at y = 0, the camera at y = 1.17.
- `planet.png` has PPU 104.404 (3959 px / 37.92 units), so its drawn edge is exactly the collider radius.
- `background_stars.png` is the `Starfield` child of the camera (sorting order -100). `CameraBackground` scales it
  to cover any aspect ratio. This is the one sprite whose scale is set by code.

### Temporary assets (replace when re-exported)

- `barrel.png` is 1x at PPU 100. Replace it with `barrel@2x.png` at PPU 200.
- `robot_run@2x.png` has a stray mark under the feet, so `Robot` > `Visual` sits at y = -0.115. When the art is
  fixed, set **Robot > Visual position y to 0** (and the robot in the layouts' `Preview (editor only)` to y = 18.96).
- `background_stars.png` is 8001 px wide (above the 4096 limit). Replace it with a 3840x2160 export.
- `planet.png` isn't @2x (a 2x export would be above 4096). Keep it at 1x, with its size set by PPU (104.404).
- `timer_box_blank.png` and `parts_counter_box_blank.png` are copies of the exported boxes with the sample text
  ("08:00", "1/10") painted out. Replace them with exports that have no text.
- The onboarding screens were exported at ~4x. Re-export them at @2x before the menus are built.

## Controls (Input Actions, project-wide `InputSystem_Actions`)

| Action | Keyboard | Gamepad | Touch |
|---|---|---|---|
| Jump (tap = hop, hold = full) | W, Up | South button (A) | Tap |
| Slam (in the air) | S, Down | East button (B), D-pad down | (not yet) |
| Drill (hold, from the ground) | Space | West button (X) | (not yet) |
| Pause / resume | Esc, P | Start | Pause button |

## Hazards

Everything that can cost a life has a `Hazard` with a type. The planet stays one `CircleCollider2D`: every hazard is a
trigger, so the robot never falls in or gets pushed off the top.

| `HazardType` | What | Hits |
|---|---|---|
| `Obstacle` | `Barrel` prefab | on any contact: jump over it or drill under it |
| `Trench` | the gap left by the robot's own drill | only a grounded robot, once armed (see below) |
| `Meteor` | `Projectiles/Meteor` prefab | on any contact, unless the robot is underground |
| `Hole` | not used in any level right now | only a grounded robot |

## Robot states

```mermaid
stateDiagram-v2
    [*] --> Falling
    Grounded --> RisingHeld: Jump pressed
    RisingHeld --> RisingReleased: Jump released
    RisingHeld --> Falling: speed ≤ 0 (peak)
    RisingReleased --> Falling: speed ≤ 0 (peak)
    RisingHeld --> Slamming: Slam pressed
    RisingReleased --> Slamming: Slam pressed
    Falling --> Slamming: Slam pressed
    Falling --> Grounded: touches planet
    Slamming --> Grounded: touches planet
    Grounded --> Drilling: Drill pressed
    Drilling --> Surfacing: Drill released OR maxDrillTime reached
    Surfacing --> Grounded: back at the surface
```

| State | Vertical motion | Planet collision | `IsGrounded` |
|---|---|---|---|
| Grounded | gravity (base) | on | **true** |
| RisingHeld | gravity (base) | on | false |
| RisingReleased | gravity × `lowJumpMultiplier` | on | false |
| Falling | gravity × `fallMultiplier` | on | false |
| Slamming | starts at `slamSpeed`, gravity × `fallMultiplier` | on | false |
| Drilling | down at `descendSpeed` to trench depth, no gravity | **ignored** | false |
| Surfacing | up at `ascendSpeed` to the surface, no gravity | **ignored** | false |

## Drilling and trenches

- Hold Drill while grounded: the robot sinks to `trenchDepthMultiplier` (default 2) × its collider height,
  stays down while held (max `maxDrillTime`, set on LevelData, 0.4 s in Level_01), then surfaces.
- Underground, the robot passes **under everything**. Every obstacle trigger sits fully above the surface
  line, so nothing overlaps a robot at trench depth.
- Digging leaves an **open trench** (a child of the planet, so it spins with it). Its trigger runs along the
  surface arc. It only hits a **grounded** robot (one life).
- A trench is harmless while it is being dug, and **arms** only once digging has ended and the robot has
  fully left it, so surfacing never costs a life. Next lap, it is a gap you must jump.
- Obstacles you drilled under stay where they are.
- At start the robot checks that a max-length trench is jumpable at the level's `maxSpeed` and logs a warning if it isn't.

## Pacing

The planet spins at `min(startSpeed + collected * speedPerPart, maxSpeed)` degrees per second (all on LevelData;
Level_01: 20, 2, 40). Each change is eased over about 0.5 s (`Planet.speedEaseTime`).

## Meteors

- `MeteorSpawner` (on the GameManager object) sends meteors from the upper right while Playing. Settings are on
  LevelData: on/off, interval, speed, angle, delay before the first one, warning time.
- Each meteor aims at where the robot is when it spawns and flies straight, in world space. A pulsing marker
  shows at the screen edge where it will enter; it follows the robot until the meteor spawns.
- A hit costs one life through `RobotHealth`. A robot that is Drilling or Surfacing can't be hit.
- A meteor pops when the rock touches the planet (`Meteor.surfaceContactRadius`) or hits the robot.

## UI

One Canvas (`Prefabs/UI/GameUI.prefab`, named `Canvas` in the scene): Screen Space - Overlay, scaled from 1920x1080
with match 0.5. One EventSystem. All text is TextMeshPro with `Fonts/Firjar SDF`.

```
Canvas (GameUI)
  HUD      TopLeft (Battery, PartsCounter), TopCenter (Timer), TopRight (PauseButton)
  Popups   FanCollectedPopup
  Panels   ReadyPanel, PausePanel, GameOverPanel, LayerCompletePanel
```

- `GameUI` only listens to `GameManager` and `ProgressionTracker` events; buttons call `GameManager`.
- **Timer:** counts down from `LevelData.timeLimit` (480 s in Level_01) only while Playing, and turns red below 0:30.
  At 0 the game is over with the reason "Time's up!" (otherwise "Out of lives").
- **Pause:** only from Playing. It sets `timeScale` to 0 and the state to `GameState.Paused`.
- The font asset only contains basic Latin letters, digits and punctuation. Other characters need a new font asset.
- To change the UI, edit the prefab.
- A fresh clone needs `Assets/TextMesh Pro` (TMP Essentials). If it's missing, use
  **Window > TextMeshPro > Import TMP Essential Resources**.

## Lives and hits

`GameManager` fires `OnLifeLost`, `OnLivesChanged`, `OnGameOver` and `OnStateChanged`.
After a hit, `RobotHealth` flashes and ignores hazards for `invincibilityTime`. The hazard that hit you
is also ignored until it has passed, so the same obstacle can never hit twice.

## Collectibles, waves and completing a layer

- Each level needs `requiredParts` collectibles. The HUD shows `x/y` next to the fan icon; reaching it switches to
  **LayerComplete** (planet stops, input ignored, "Layer complete" panel).
- Collectibles are grouped in children of the layout named `Wave 1`, `Wave 2`, ... (with a `CollectibleWave`).
  Wave 1 is visible at start. Wave N appears once the **total** collected reaches the number of items in
  waves 1..N-1, so items missed in earlier waves stay collectible.
- A newly revealed item that is on screen stays hidden until it has left the camera view, so nothing pops in.
- Items not inside any wave are visible from the start and count toward the total.

## Making a level

A level is two assets: a **LevelData** (settings) and a **layout prefab** (where things are).

1. **Layout:** duplicate `Levels/Layout_01.prefab` (Ctrl+D) and open it (double-click). To change an existing level,
   just open its layout.
   - You see the level as in the game: the real planet, and the robot standing at 0°. They are in the child
     `Preview (editor only)`, can't be clicked in the Scene view, and are turned off when the game runs.
   - The gizmos (turn on **Gizmos** in the Scene view) show what the camera sees at the start (yellow frame, 16:9),
     the robot's collider (cyan), the planet outline (green), the trench depth (orange) and angle ticks every 10°
     (labels every 30°, clockwise from the top).
   - Add obstacles by dragging `Prefabs/Barrel` into the layout (under `Obstacles`).
   - Add collectibles by dragging `Prefabs/Collectible` into a `Wave N` object. For a new wave, create an
     empty child named `Wave 3` and add a `CollectibleWave` component.
   - Placing: every item has a **PlanetSnap**. Drag it in the Scene view and it snaps to the surface at the
     nearest angle, facing outward; or type `angle` (90 = right edge) and `heightAboveSurface` in the
     Inspector. Collectibles at height 0.5 are reachable on the ground, 2.5 needs a jump.
   - A negative `heightAboveSurface` buries a collectible: it draws darker and only a drilling robot reaches it.
     Keep it between about -1.8 and -2.4 (the robot's body at trench depth).
   - Keep `LevelLayout.planetRadius` equal to the Planet's radius (18.96). The game warns if they differ.
   - Save (Ctrl+S). The Game scene shows the level on the planet without pressing Play: that's a copy for viewing
     only (never saved, not clickable), updated each time you save the layout.
2. **Settings:** `Assets > Create > Open Eye > Level Data`. Set the pacing and meteor values, `requiredParts`,
   `timeLimit`, `abilities` (Drill is ignored if it isn't ticked) and drag your layout into `layoutPrefab`.
3. Drag the LevelData into `LevelSpawner.level` on the GameManager object.

The game warns at start if the layout has fewer collectibles than `requiredParts`.

Obstacle prefabs need a `Hazard` and a `PlanetSnap` on the root, trigger colliders that sit fully **above**
the surface line (so drilling can pass under them), and the root (pivot) on the ground line.

## Web build

The build list (File > Build Profiles) must contain only `Scenes/Game.unity`.

**Build:** in Unity, use one of these menu items:

- **Tools > Open Eye > Build Web**: builds into `<project root>/Builds/Web` and opens that folder.
- **Tools > Open Eye > Build and Run Web**: same, then Unity serves the build locally and opens it in your browser.

Each build replaces the previous `Builds/Web`. `Builds/` is in `.gitignore`. Building **switches the
active platform to Web** (the first switch takes a while). That's fine: play mode in the Editor works the same.
The Console logs the result, size and duration, plus the errors if the build fails.

**Testing:** use **Build and Run Web**, or any local web server pointed at `Builds/Web`.
Double-clicking `index.html` does **not** work: browsers block loading the game files from `file://`.

**Click to focus:** the browser only sends keyboard input to the game after the player clicks on it.
On itch.io, click the game once before pressing keys.

**Upload to itch.io:**

1. Zip the **contents** of `Builds/Web` (select `index.html`, `Build/`, `TemplateData/` and zip them),
   so `index.html` is at the top level of the zip, not inside a `Web/` folder.
2. On itch.io: create a new project, set **Kind of project: HTML**, upload the zip and tick
   **"This file will be played in the browser"**.
3. Under Embed options, set the viewport to **960 x 540**. Optionally turn on the fullscreen button.

Player settings used (Web): product "Open Eye", company "Zawali Studio", Gzip compression with
Decompression Fallback on (loads on any host without server setup), default canvas 960x540,
Default template. `WebBuild` re-applies these before each build.
