# Open Eye: game folder

`Research_CircularMovement/` is kept unchanged for reference. The real game lives here.

```
_Game/
  Scripts/
    Core/    GameManager (lives, game state, events), CameraFraming
    Player/  RobotController (jump state machine), RobotHealth (hits, invincibility)
    World/   Planet (spin), Hazard (Spike / Hole)
    Level/   LevelData (ScriptableObject), LevelSpawner
    UI/      GameUI
    Editor/  GameSetupBuilder (Tools > Open Eye > Build Game Scene)
  Prefabs/   Planet, Robot, Spike, Hole
  Levels/    Level_01.asset, ...
  Scenes/    Game.unity
```

## Controls (Input Actions, project-wide `InputSystem_Actions`)

| Action | Keyboard | Gamepad | Touch |
|---|---|---|---|
| Jump (tap = hop, hold = full) | W, Space, Up | South button (A) | Tap |
| Slam (in the air) | S, Down | East button (B), D-pad down | (not yet) |

## Decision: how holes work

**A hole is a trigger zone on the surface that only counts as a hit while the robot is grounded.**
The planet stays one `CircleCollider2D`. The robot can't fall in, but it loses a life if it is
standing on the hole. This keeps README constraint #1 (the robot never leaves the top, every obstacle is a trigger).
The other option, building the surface from segments so the robot really falls, was rejected because it breaks that constraint.

## Lives and hits

`GameManager` fires `OnLifeLost`, `OnLivesChanged`, `OnGameOver` and `OnStateChanged`.
After a hit, `RobotHealth` flashes and ignores hazards for `invincibilityTime`. The hazard that hit you
is also ignored until it has passed, so the same obstacle can never hit twice.

## Making a level

1. `Assets > Create > Open Eye > Level Data`.
2. Set `rotationSpeed` (degrees/second) and add obstacles: `angle` = degrees ahead of the robot,
   clockwise from the top (90 = right edge of the planet).
3. Drag the asset into `LevelSpawner.level` on the GameManager object.

Obstacle prefabs need a `Hazard` on the root, trigger colliders, and the root (pivot) on the ground line.
