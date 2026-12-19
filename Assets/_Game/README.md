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
    Core/    GameManager (lives, timer, pause, game state, events), ProgressionTracker (parts, waves), CameraFraming,
             SceneLoader (scene changes with a fade)
    Player/  RobotController (jump/drill/stumble state machine), DrillEnergy, RobotHealth (hits, invincibility),
             RobotAnimator + RobotAnimSet (animation), RobotEffects (dirt, dust, sparkles)
    World/   Planet (spin, stop, total rotation), Hazard (Obstacle = Barrel / Hole / Opening / Meteor),
             Tunnel (dug band and shafts), TunnelOpening (entry/exit hazard), Bedrock (undrillable rock),
             PlanetMesh (helpers for the generated meshes), Collectible, CollectibleVisual (bob, glow, pickup),
             CollectibleWave, Pickup (energy cell, repair kit), Meteor, MeteorSpawner,
             CameraBackground (starfield, sized to cover the view)
    Level/   LevelData (settings), LevelLayout (layout prefab root), PlanetSnap, LevelSpawner
    UI/      GameUI (HUD, pickup popup, panels), EnergyBarUI (drill energy bar), TitleScreen (menu, credits, mission intro),
             UIButtonFeedback (hover and press scaling)
    Editor/  LevelPreview (shows the level in the Game scene while not playing),
             TitleSceneCreator (Tools > Open Eye > Create Title Scene, works once),
             WebBuild (Tools > Open Eye > Build Web / Build and Run Web)
  Art/       Characters/ (Robot_Animation/, old robot_run and robot_drill), Collectibles/ (fan, pickup icons), Obstacles/ (barrel),
             Projectiles/ (meteor), FX/ (Dig/, glow, meteor warning), UI/ (panel box, HUD/, Onboarding/), World/ (planet, stars),
             Sprite_2x.preset
  Data/      RobotAnimSet (robot frames and timings)
  Fonts/     Firjar (.ttf) + Firjar SDF (static TextMeshPro font asset)
  Resources/Shaders/  TrenchUnlit (textured mesh shader for tunnels and bedrock)
  Materials/ NoFriction (the robot's physics material)
  Prefabs/   Planet, Robot, Barrel, Collectible, World/Bedrock, Collectibles/Pickup, Projectiles/Meteor, UI/GameUI
  Levels/    Level_01.asset + Layout_01.prefab, ...
  Scenes/    Title.unity (first), Game.unity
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
  The robot frames have their pivot on the feet: Custom (0.453, 0.06). `hole_*` in `Art/FX/Dig/` is Bottom Center.
  The tiles in `Art/FX/Dig/` (`tunnel_tile_*`, `bedrock_tile`) are Texture Type **Default**, Wrap Mode **Repeat**.
- Prefabs: logic and colliders on the **root**, art on a child named **Visual**. Never scale a prefab
  root, and don't scale Visual children to fix sizes: PPU sets the size.
- The planet radius is 18.96 (1896 px in the design doc). The surface top is at y = 0, the camera at y = 1.17.
- `planet.png` has PPU 104.404 (3959 px / 37.92 units), so its drawn edge is exactly the collider radius.
- `background_stars@2x.png` is the `Starfield` child of the camera (sorting order -100). `CameraBackground` scales it
  to cover any aspect ratio. This is the one sprite whose scale is set by code.

### Temporary assets (replace when re-exported)

- `barrel.png` is 1x at PPU 100. Replace it with `barrel@2x.png` at PPU 200.
- `planet.png` isn't @2x (a 2x export would be above 4096). Keep it at 1x, with its size set by PPU (104.404).
- `timer_box_blank.png` and `parts_counter_box_blank.png` are copies of the exported boxes with the sample text
  ("08:00", "1/10") painted out. Replace them with exports that have no text.
- `pickup_energy@2x.png`, `pickup_repair@2x.png` and `energy_bar.png` are placeholders.

## Title screen and intro

`Scenes/Title.unity` is the first scene. `Tools > Open Eye > Create Title Scene` created it once and refuses to run
again: **the scene is the design, edit it by hand.**

```mermaid
stateDiagram-v2
    [*] --> Menu
    Menu --> Credits: Credits
    Credits --> Menu: Back / Esc
    Menu --> Mission: Play
    Mission --> Question: any key or click
    Question --> Question: Decline (shake, "Wrong answer, soldier.")
    Question --> GameScene: Accept
    Mission --> Menu: Esc
    Question --> Menu: Esc
    GameScene --> Menu: Main menu button
```

```
Main Camera > Starfield    same camera settings as the Game scene
Planet, Building           sprites in the world
Canvas (TitleScreen)
  Menu                     PlayButton, TutorialButton, CreditsButton
  MissionBubble
  Question                 QuestionBubble, AcceptButton, DeclineButton, WrongAnswer
  CreditsPanel             Box: texts, BackButton
EventSystem                first selected: PlayButton
```

- `TitleScreen` shows, hides and animates these objects. Timings and the shake are in its Inspector.
- **Editing a hidden part:** `MissionBubble`, `Question` and `CreditsPanel` are saved inactive. Tick them on to edit them;
  it doesn't matter how you leave them, `TitleScreen` sets them when the game runs.
- **Replacing art:** overwrite the PNG in `Art/UI/Onboarding/`. If its size changed, click **Set Native Size** on the Image.
- The bubbles grow out of their **pivot**, which sits on the tip of the tail.
- The building stands where you place it for the menu and slides to `TitleScreen.buildingIntroX` for the intro.
- **Tutorial** is dimmed because its Button has `Interactable` off. When there is a tutorial, turn it on and set its OnClick.
- **Button feedback:** add `UIButtonFeedback` to any Button to make it grow on hover/selection and shrink on press. On
  buttons that are visible during play (HUD), turn off `selectOnHover`.

**Changing scenes:** always use `SceneLoader.Load(SceneLoader.Title)` or `SceneLoader.Load(SceneLoader.Game)`. It fades to
black and back (0.3 s each way), resets `timeScale`, and creates itself when needed, so the Game scene still runs when you
press Play in it directly. `GameManager.GoToTitle()` and `Restart()` use it. A new scene must be in the build list.

## Controls (Input Actions, project-wide `InputSystem_Actions`)

| Action | Keyboard | Gamepad | Touch |
|---|---|---|---|
| Jump (tap = hop, hold = full) | W, Up | South button (A) | Tap |
| Slam (in the air) | S, Down | East button (B), D-pad down | (not yet) |
| Drill (hold, from the ground) | Space | West button (X) | (not yet) |
| Pause / resume | Esc, P | Start | Pause button |

## Hazards

Everything that can hurt or trip the robot has a `Hazard` with a **type** (when it hits) and an **effect** (what a hit
does). The planet stays one `CircleCollider2D`: every hazard is a trigger, so the robot never gets pushed off the top.

| `HazardType` | What | Hits | Effect |
|---|---|---|---|
| `Obstacle` | `Barrel` prefab | on any contact: jump over it or drill under it | `LoseLife` |
| `Opening` | the entry and exit of the robot's own tunnels | only a grounded robot, once armed (see below) | `Stumble` |
| `Meteor` | `Projectiles/Meteor` prefab | on any contact, unless the robot is underground | `LoseLife` |
| `Hole` | not used in any level right now | only a grounded robot | `LoseLife` |

`LoseLife` is handled by `RobotHealth`, `Stumble` by `RobotController`.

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
    Grounded --> Drilling: Drill pressed, enough energy, not on bedrock
    Drilling --> Surfacing: Drill released OR energy at 0 OR bedrock ahead
    Surfacing --> Grounded: back at the surface
    Grounded --> Stumbling: over an armed opening
    Stumbling --> Grounded: after stumbleTime
```

| State | Vertical motion | Planet collision | `IsGrounded` |
|---|---|---|---|
| Grounded | gravity (base) | on | **true** |
| RisingHeld | gravity (base) | on | false |
| RisingReleased | gravity × `lowJumpMultiplier` | on | false |
| Falling | gravity × `fallMultiplier` | on | false |
| Slamming | starts at `slamSpeed`, gravity × `fallMultiplier` | on | false |
| Drilling | down at `descendSpeed` to tunnel depth, no gravity | **ignored** | false |
| Surfacing | up at `ascendSpeed` to the surface, no gravity | **ignored** | false |
| Stumbling | sinks half its height and climbs back within `stumbleTime`, no gravity | **ignored** | false |

## Tunnel

- Hold Drill while grounded: the robot sinks to `tunnelDepthMultiplier` (default 2) × its collider height (3.1 units)
  and stays down while held. It surfaces when Drill is released, the energy runs out or bedrock is ahead.
- Underground, the robot passes **under everything**. Every obstacle trigger sits fully above the surface line.
- It leaves a **tunnel** (a child of the planet, so it spins with it): a band at tunnel depth along the way it
  travelled, plus a vertical shaft at the entry and at the exit. The surface in between stays intact.
- The band is as tall as the robot plus `tunnelMargin` (from 1.4 to 3.25 units deep). It stays visible for the whole
  level; only the shafts close.
- The look (texture, outline, margin) is on the `Robot` prefab under **Tunnel look**.

## Animation and effects

### Robot animation

`Data/RobotAnimSet` holds all frames and timings. `RobotAnimator` (on the Robot) plays them, following the
`RobotController` states; there is no Animator Controller. To change a frame or a speed, select the asset and edit it in the
Inspector. Changes made in play mode are kept.

| State | Frames | Timing |
|---|---|---|
| Ready, and after the game ends | `running_02` | slow breathing |
| Grounded | `running_01..05`, looping | `runFps` (10) x planet speed / `runReferenceSpeed` (20) |
| Rising | `jumping_01` at takeoff, then `02` | `takeoffTime` |
| Near the top | `jumping_03` | while the vertical speed is below `topSpeed` |
| Falling, Slamming | `jumping_04` | |
| Landing | `jumping_05` + squash | `landTime`, `squashTime` |
| Drilling: down the shaft | `dig_transition_01, 02, 04, 05` | spread over the way down |
| Drilling: at the bottom | `dig_transition_06, 07` | `digTurnTime` |
| Drilling: along the tunnel | `dig_transition_07` + fast shake | while Drill is held |
| Surfacing | `dig_transition_08..11` | spread over the way up |
| Stumbling | `jumping_02` / `04`, rocking around the feet | `stumbleFps`, `stumbleRockAngle` |

On top of that: a tilt after a hit (`hitTilt`; the red flash is in `RobotHealth`) and a shake when bedrock blocks drilling.

- **New frames:** put them in `Art/Characters/Robot_Animation/`, on the same 318x378 canvas, with the pivot at
  (0.453, 0.06), the feet line. The sprite atlas `RobotFrames` takes everything in that folder by itself.
- All tilt, squash and shake go on the **Visual** child, never on the root. `Visual` stays at position 0.

### Effects

| Effect | When | Where to change it |
|---|---|---|
| Dirt | drilling starts, robot surfaces | `Robot` prefab > `RobotEffects` |
| Dust | landing, stumbling, surfacing | same |
| Sparkles | a fan or pickup is collected | same |
| Mounds and patch | beside an opening; the patch stays when it has filled in | `Robot` prefab > `RobotController` > Opening look |
| Tunnel texture, tint, outline | | `Robot` prefab > `RobotController` > Tunnel look |
| Bedrock texture, tint, outline | | `Bedrock` prefab > Look |

- Dirt, dust and sparkles share one pool of sprites ("Effects pool" in the Hierarchy while playing).
- **Switch the tunnel texture:** `Robot` prefab > **Tunnel Texture**: `tunnel_tile_dark` (default) or `tunnel_tile_earth`.
- The textures repeat every 2.56 units, based on the position on the planet, so they run on through crossing tunnels.

## Openings and stumble

- The entry and the exit each leave an opening as wide as the robot (`TunnelOpening`). It only affects a **grounded**
  robot, and never costs a life. Jump over it.
- **Stumble:** when an opening is under its middle, the robot sinks about half its height and climbs back out. The
  planet stands still for `stumbleTime` (LevelData, 0.6 s) and then eases back to speed. The timer keeps running: that is
  the cost. No jumping or drilling during a stumble. An opening can only trip the robot once per lap.
- An opening **arms** only once the dig has ended and the robot has fully left it, so surfacing never trips you
  (also when you come up through an older opening).
- It **fills in** after `holeFillLaps` (LevelData, 2) full turns of the planet, as soon as the robot isn't touching it. So
  with 2 you pass it twice, and it closes right after the second time.

## Drill energy

`DrillEnergy` (on the Robot) holds the energy: 1 energy = 1 second underground. Settings are on LevelData:

| Field | Level_01 | |
|---|---|---|
| `drillEnergyMax` | 2 | full, and the energy at the start |
| `drillEnergyRegen` | 0.2 | per second, only while not underground |
| `drillEnergyPerPart` | 0.5 | for every part collected |
| `drillEnergyMinToStart` | 0.25 | drilling can't start below this: the energy bar flashes |

Energy drains while Drilling and Surfacing. The HUD listens to `OnEnergyChanged` (`EnergyBarUI`).

## Bedrock

`Prefabs/World/Bedrock` is a stretch of rock (`arcDegrees`, default 20°) that can't be drilled:

- Drilling can't **start** on it: the robot shakes and nothing else happens.
- Underground, the robot is forced up so that it comes out **just before** the edge.
- It does nothing to a robot on the surface.

Put it under an obstacle that must be jumped. The robot needs solid ground to start a dig, so leave room before a
buried item: at 40°/s a full jump covers 27°.

## Pickups

`Prefabs/Collectibles/Pickup` is a bonus item. Set its `type`:

| `PickupType` | Effect |
|---|---|
| `EnergyCell` | fills the drill energy |
| `RepairKit` | +1 life, never above the starting lives (3). Used up even when lives are full |

Pickups don't count toward `requiredParts`, aren't part of the waves, and don't come back once taken.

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

In the Game scene: one Canvas (`Prefabs/UI/GameUI.prefab`, named `Canvas` in the scene): Screen Space - Overlay, scaled from 1920x1080
with match 0.5. One EventSystem. All text is TextMeshPro with `Fonts/Firjar SDF`.

```
Canvas (GameUI)
  HUD      TopLeft (Battery, PartsCounter, EnergyBar), TopCenter (Timer), TopRight (PauseButton)
  Popups   FanCollectedPopup
  Panels   ReadyPanel, PausePanel, GameOverPanel, LayerCompletePanel
```

- `GameUI` only listens to `GameManager` and `ProgressionTracker` events; buttons call `GameManager`.
- **Main menu buttons** (pause, game over, layer complete) are listed in `GameUI` > `Main Menu Buttons`, like the Restart
  buttons. `GameUI` connects them to `GameManager.GoToTitle()`, so their OnClick stays empty.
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
     the robot's collider (cyan), the planet outline (green), the tunnel depth (orange) and angle ticks every 10°
     (labels every 30°, clockwise from the top).
   - Add obstacles by dragging `Prefabs/Barrel` into the layout (under `Obstacles`).
   - Add collectibles by dragging `Prefabs/Collectible` into a `Wave N` object. For a new wave, create an
     empty child named `Wave 3` and add a `CollectibleWave` component.
   - Placing: every item has a **PlanetSnap**. Drag it in the Scene view and it snaps to the surface at the
     nearest angle, facing outward; or type `angle` (90 = right edge) and `heightAboveSurface` in the
     Inspector. Collectibles at height 0.5 are reachable on the ground, 2.5 needs a jump.
   - A negative `heightAboveSurface` buries a collectible: it draws darker and only a drilling robot reaches it.
     Keep it between about -1.8 and -2.8 (inside the tunnel band).
   - Add bedrock by dragging `Prefabs/World/Bedrock` into the layout (height 0), under an obstacle. The red gizmo shows
     its arc.
   - Add pickups by dragging `Prefabs/Collectibles/Pickup` into the layout, outside the waves, and set the `type`.
   - Keep `LevelLayout.planetRadius` equal to the Planet's radius (18.96). The game warns if they differ.
   - Save (Ctrl+S). The Game scene shows the level on the planet without pressing Play: that's a copy for viewing
     only (never saved, not clickable), updated each time you save the layout.
2. **Settings:** `Assets > Create > Open Eye > Level Data`. Set the pacing, drill energy, opening and meteor values, `requiredParts`,
   `timeLimit`, `abilities` (Drill is ignored if it isn't ticked) and drag your layout into `layoutPrefab`.
3. Drag the LevelData into `LevelSpawner.level` on the GameManager object.

The game warns at start if the layout has fewer collectibles than `requiredParts`.

Obstacle prefabs need a `Hazard` and a `PlanetSnap` on the root, trigger colliders that sit fully **above**
the surface line (so drilling can pass under them), and the root (pivot) on the ground line.

## Web build

The build list (File > Build Profiles) must be, in this order:

0. `Scenes/Title.unity`
1. `Scenes/Game.unity`

`WebBuild` builds that list, and stops with a message if Title isn't first or Game is missing.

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
