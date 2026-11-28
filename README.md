# Research: Circular Movement Around a Planet

**Open EYE · Zawali Studio · Ouail Slama**

**Question:** Should we rotate the planet under the robot, or move the robot around a fixed planet?

**Answer:** Rotate the planet (Option 1). The reasons are below.

---

## How to run the samples

| Scene | Path | What it shows |
|---|---|---|
| `SceneA_RotatePlanet` | `Assets/Research_CircularMovement/Scenes/` | Option 1: planet rotates, robot stays on top |
| `SceneB_MoveRobot` | `Assets/Research_CircularMovement/Scenes/` | Option 2: planet is fixed, robot runs around it |

**Controls (both scenes):**

| Key | Action |
|---|---|
| W (tap) | Short hop |
| W (hold) | Full jump |
| S (in the air) | Slam down |

Touching the obstacle turns the robot red and logs `Hit obstacle!` in the Console.

**Scripts:** `PlanetRotator.cs` and `RobotJumpA.cs` (Scene A), `RobotOrbitB.cs` (Scene B).

---

## Option 1: Rotating the planet and keeping the robot still

**Planet:** implemented as a `Rigidbody2D` set to **Kinematic**, moved with the `MoveRotation()` method, plus a `CircleCollider2D`.

**Obstacles, holes and other colliders:** implemented as **children of the planet** with `Collider2D` components attached. Unity then automatically rotates those elements along with the planet.

> **Note:** Make sure the planet is **Kinematic**, so collisions don't affect the planet and only affect the robot.

**Robot:** if we keep the robot on top of the center of the circle, we can **freeze its X position** and keep Unity's normal gravity, without having to worry about it falling off the edge or implementing custom physics. It also gets a zero-friction Physics Material 2D so the spinning surface doesn't drag it.

**Camera:** fixed. Nothing needs to be added.

## Option 2: Moving the robot and keeping the planet still

**Planet:** static.

**Robot:** needs its own gravity toward the center. Two ways to do it:
- **Custom force:** set the robot's `gravityScale` to 0, then every `FixedUpdate` pull it toward the center (see the math below). This is what I used in Scene B.
- **Point Effector 2D:** applies forces to attract or repel against a source point. Give the planet a large **trigger** circle as the "gravity field" and use a **negative** force magnitude to attract. It has to be a trigger so the robot can be *inside* the field. If it were solid, the robot would only be pulled while touching its edge.

This also requires:
- **Keeping the feet on the surface:** every physics step, rotate the robot so its "up" points away from the center (`Atan2` of the direction, then `MoveRotation`).
- **Running:** split the velocity into a **radial** part (toward or away from the center) and a **tangential** part (along the surface). Set the tangential speed and leave the radial part to gravity.

**Camera:**
- **Following and rotating with the robot:** looks almost identical to Option 1, but needs smoothing to avoid jitter.
- **Following without rotating:** the controls still flip, so W jumps "down" at the bottom of the planet.

---

## Comparison

| Design need | Option 1 (rotate planet) | Option 2 (move robot) |
|---|---|---|
| Auto-run, no movement keys | Rotation speed *is* the run speed | Tangential velocity math |
| W always jumps "up" | Always | Flips unless the camera rotates |
| Jump | Standard Unity gravity | Custom radial impulse |
| Camera | Fixed, no code | Needs follow and rotation |
| Obstacles and holes return each lap | Free, because they're children | Free, because they never move |
| "Different speed levels" | Change one number | Retune physics |
| Risk for a first game | Low | Medium–high |

## What I found while testing

- **Floaty jump (both scenes):** the default Unity jump felt too floaty for a fast-paced game. I fixed it with heavier gravity, extra gravity when falling, a short hop when W is released early, and a slam on S.
- **Gravity bug (Scene B only):** the robot felt floaty and unresponsive at the bottom of the planet. Unity's own gravity was still on, so it pulled the robot *down the screen*: toward the planet at the top, but *away* from it at the bottom. Setting `gravityScale = 0` in `Awake()` fixed it. This kind of bug can't happen in Option 1.
- **Inspector vs. code values:** changing a default value in the script doesn't update a component that's already attached. Unity keeps the saved Inspector value until you reset the component.

---

## Decision

**Overall opinion:** Option 2 is much harder to implement than Option 1, and requires complicated math that would likely need to be applied to more entities later in development. Therefore, due to time constraints and for the sake of my own sanity, I will be implementing **Option 1**, and our level construction will be based on the constraints that come with it.

### Constraints that come with Option 1

1. **The robot cannot move away from the top of the planet.** All obstacles in the game become **trigger** obstacles that make the player lose a life on contact and respawn right after, instead of physically pushing the robot.
2. **The robot must stay aligned with the planet's center** so no extra gravity system is needed. This means that if we want the player to see further ahead, we **move the camera, not the robot**: the camera is offset to the right so the robot sits on the left of the screen and obstacles come from the right.
3. **The planet rotates counter-clockwise** (positive speed in Unity), so obstacles travel from right to left across the top.

---

## Robot state machine (jump)

```mermaid
stateDiagram-v2
    [*] --> Grounded
    Grounded --> RisingHeld: W pressed
    RisingHeld --> RisingReleased: W released
    RisingHeld --> Falling: speed ≤ 0 (peak)
    RisingReleased --> Falling: speed ≤ 0 (peak)
    RisingHeld --> Slamming: S pressed
    RisingReleased --> Slamming: S pressed
    Falling --> Slamming: S pressed
    Falling --> Grounded: touches planet
    Slamming --> Grounded: touches planet
```

| State | Gravity used | How it's entered |
|---|---|---|
| Grounded | base | Robot touches the planet |
| RisingHeld | base | W pressed while grounded |
| RisingReleased | base × `lowJumpMultiplier` | W let go while still rising (short hop) |
| Falling | base × `fallMultiplier` | Vertical/radial speed drops below 0 |
| Slamming | base × `fallMultiplier`, starts at `slamSpeed` | S pressed while in the air |

Hitting an obstacle isn't a movement state. It's an event (`OnTriggerEnter2D`) that can happen in any state.

---

## The math

### Option 2: moving the robot

With $p$ the robot's position and $c$ the planet's center:

| Step | Formula | Meaning |
|---|---|---|
| Up direction | $\hat{u} = \dfrac{p - c}{\lVert p - c \rVert}$ | Arrow from the center to the robot, length 1 |
| Running direction | $\hat{t} = (-u_y,\; u_x)$ | "Up" turned 90° counter-clockwise |
| Radial speed | $v_r = \vec{v} \cdot \hat{u}$ | + rising, − falling |
| New velocity | $\vec{v} = \hat{t}\, v_{run} + \hat{u}\, v_r$ | Steady running + jumping/falling |
| Robot angle | $\alpha = \operatorname{atan2}(u_y, u_x) \cdot \dfrac{180}{\pi} - 90°$ | −90° because the sprite stands upright at 0° |

---

## Next alternative to test

- **Point Effector 2D** for Option 2, instead of my custom force, to compare how much code it saves and how stable it is.
- **Angles only (no physics):** store the robot's angle and height and compute its position with $c + (\cos\theta, \sin\theta)(r + h)$. Very predictable, but the jump arc and collisions would be hand-written.
- **`InputAction` bindings** instead of `Keyboard.current`, so controls can be rebound and support a gamepad in the real game.

---

## Sources

- [Unity: Rigidbody2D.MoveRotation](https://docs.unity.com/en-us/engine/6000.6/script-reference/unityengine/rigidbody2d/moverotation): rotating a kinematic body safely in `FixedUpdate`
- [Unity: Point Effector 2D reference](https://docs.unity.com/en-us/engine/6000.6/manual/unity2d/2d-physics/effectors-2d/point-effector-2d-reference): attracting objects toward a point
- [Unity Manual: Rigidbody 2D](https://docs.unity3d.com/2021.3/Documentation/Manual/class-Rigidbody2D.html): body types, and child colliders attaching to the parent body
- [Catlike Coding: Custom Gravity](https://catlikecoding.com/unity/tutorials/movement/custom-gravity/): custom gravity for walking on a sphere
- [GDC 2016: Math for Game Programmers: Building a Better Jump (Kyle Pittman)](https://gdcvault.com/play/1023148/contactUs): different gravity for rising and falling
- [Physics for Game Dev: A Platformer Physics Cheatsheet](https://medium.com/@brazmogu/physics-for-game-dev-a-platformer-physics-cheatsheet-f34b09064558): jump height, time and gravity formulas

## How I used AI


I used Claude to compare the two approaches, explain the Unity functions and the math, give me starting versions of the scripts, and help me debug (for example, the gravity bug in Scene B). I typed, tested and tuned the scripts myself.