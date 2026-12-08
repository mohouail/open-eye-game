# Open Eye: game folder

`Research_CircularMovement/` is kept unchanged for reference. The real game lives here.

```
_Game/
  Scripts/
    Core/    GameManager (lives, game state, events), ProgressionTracker (parts, waves), CameraFraming
    Player/  RobotController (jump/drill state machine), RobotHealth (hits, invincibility), RobotVisual (run/drill sprite)
    World/   Planet (spin), Hazard (Spike = Barrel prefab / Hole / Trench), Trench (dug gap), Collectible, CollectibleWave
    Level/   LevelData (settings), LevelLayout (layout prefab root), PlanetSnap, LevelSpawner
    UI/      GameUI
    Editor/  GameSetupBuilder (Tools > Open Eye > Build Game Scene / Add Missing Pieces),
             ArtSetup (art sizes, import settings; Tools > Open Eye > Apply Art Pass)
  Art/       Characters/ (robot_run, robot_drill), Collectibles/ (fan), Obstacles/ (barrel),
             Projectiles/ (meteor), Sprite_2x.preset
  Resources/Shaders/  TrenchUnlit (mesh shader for trenches)
  Prefabs/   Planet, Robot, Barrel, Hole, Collectible
  Levels/    Level_01.asset + Layout_01.prefab, ...
  Scenes/    Game.unity
```

## Art

**All art is exported @2x and imported at PPU 200.**

- The artboards are 1920x1080 and the camera is Orthographic Size 5.4, so 1 unit = 100 design px.
  An @2x PNG at PPU 200 therefore shows at its design size without any scaling.
- `Art/Sprite_2x.preset` is the Preset Manager default for PNGs under `Art/` (Sprite, Single,
  pivot Bottom Center, no compression, Bilinear, max 4096, PPU 200). New sprites need no manual setup.
  Exceptions set by hand: `barrel.png` (a 1x export, PPU 100, until `barrel@2x.png` replaces it)
  and `meteor@2x.png` (pivot Center).
- Prefabs: logic and colliders on the **root**, art on a child named **Visual**. Never scale a prefab
  root, and don't scale Visual children to fix sizes: PPU sets the size. (The planet's placeholder
  circle is the one exception until the planet art arrives.)
- The planet radius is 18.96 (1896 px in the design doc). The surface top is at y = 0, the camera at y = 1.17.

## Controls (Input Actions, project-wide `InputSystem_Actions`)

| Action | Keyboard | Gamepad | Touch |
|---|---|---|---|
| Jump (tap = hop, hold = full) | W, Up | South button (A) | Tap |
| Slam (in the air) | S, Down | East button (B), D-pad down | (not yet) |
| Drill (hold, from the ground) | Space | West button (X) | (not yet) |

## Decision: how holes work

**A hole is a trigger zone on the surface that only counts as a hit while the robot is grounded.**
The planet stays one `CircleCollider2D`. The robot can't fall in, but it loses a life if it is
standing on the hole. This keeps README constraint #1 (the robot never leaves the top, every obstacle is a trigger).
The other option, building the surface from segments so the robot really falls, was rejected because it breaks that constraint.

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
  stays down while held (max `maxDrillTime`, default 0.4 s), then surfaces.
- Underground, the robot passes **under everything**. Every obstacle trigger sits fully above the surface
  line, so nothing overlaps a robot at trench depth.
- Digging leaves an **open trench** (a child of the planet, so it spins with it). Its trigger runs along the
  surface arc. Like a Hole, it only hits a **grounded** robot (one life).
- A trench is harmless while it is being dug, and **arms** only once digging has ended and the robot has
  fully left it, so surfacing never costs a life. Next lap, it is a gap you must jump.
- Obstacles you drilled under stay where they are.
- At start the robot checks that a max-length trench is jumpable and logs a warning if it isn't.

## Lives and hits

`GameManager` fires `OnLifeLost`, `OnLivesChanged`, `OnGameOver` and `OnStateChanged`.
After a hit, `RobotHealth` flashes and ignores hazards for `invincibilityTime`. The hazard that hit you
is also ignored until it has passed, so the same obstacle can never hit twice.

## Collectibles, waves and completing a layer

- Each level needs `requiredParts` collectibles. The HUD shows `Parts: x/y`; reaching it switches to
  **LayerComplete** (planet stops, input ignored, "Layer complete" panel).
- Collectibles are grouped in children of the layout named `Wave 1`, `Wave 2`, ... (with a `CollectibleWave`).
  Wave 1 is visible at start. Wave N appears once the **total** collected reaches the number of items in
  waves 1..N-1, so items missed in earlier waves stay collectible.
- A newly revealed item that is on screen stays hidden until it has left the camera view, so nothing pops in.
- Items not inside any wave are visible from the start and count toward the total.

## Making a level

A level is two assets: a **LevelData** (settings) and a **layout prefab** (where things are).

1. **Layout:** duplicate `Levels/Layout_01.prefab` (Ctrl+D) and open it (double-click).
   - The gizmos show the planet outline (green), the trench depth (orange), angle ticks every 10°
     (labels every 30°, clockwise from the top) and where the robot starts (cyan box at 0°).
   - Add obstacles by dragging `Prefabs/Barrel` or `Prefabs/Hole` into the layout (under `Obstacles`).
   - Add collectibles by dragging `Prefabs/Collectible` into a `Wave N` object. For a new wave, create an
     empty child named `Wave 3` and add a `CollectibleWave` component.
   - Placing: every item has a **PlanetSnap**. Drag it in the Scene view and it snaps to the surface at the
     nearest angle, facing outward; or type `angle` (90 = right edge) and `heightAboveSurface` in the
     Inspector. Collectibles at height 0.5 are reachable on the ground, 2.5 needs a jump.
   - Keep `LevelLayout.planetRadius` equal to the Planet's radius (18.96). The game warns if they differ.
2. **Settings:** `Assets > Create > Open Eye > Level Data`. Set `rotationSpeed`, `requiredParts`,
   `planetColor`, `abilities` (Drill is ignored if it isn't ticked) and drag your layout into `layoutPrefab`.
3. Drag the LevelData into `LevelSpawner.level` on the GameManager object.

The game warns at start if the layout has fewer collectibles than `requiredParts`.

Obstacle prefabs need a `Hazard` and a `PlanetSnap` on the root, trigger colliders that sit fully **above**
the surface line (so drilling can pass under them), and the root (pivot) on the ground line.
