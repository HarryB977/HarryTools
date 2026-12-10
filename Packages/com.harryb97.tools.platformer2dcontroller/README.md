# Platformer 2D Controller

2D platformer movement controller based on `Rigidbody2D`: walking on slopes and steps, jump with buffer and coyote time, air jumps, dash, crouching, walls, ladders and moving platforms. Depends on `com.harryb97.harryutils` and `com.harryb97.tools.logger`.

## Installation

```sh
openupm add com.harryb97.tools.platformer2dcontroller
```

## Usage

`MovementController` is abstract: inherit from it, give it the data and the input, and call its methods from the loop.

```csharp
using UnityEngine;
using HarryTools.Platformer2DController;

[System.Serializable]
public class PlayerData : ControllerData { }

public class PlayerMovement : MovementController {
    [SerializeField] private PlayerData data;

    protected override ControllerData Data => data;

    protected override Vector2 MoveInput => new(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
    protected override bool JumpDownInput => Input.GetKeyDown(KeyCode.Space);
    protected override bool JumpHeldInput => Input.GetKey(KeyCode.Space);
    protected override bool DashDownInput => Input.GetKeyDown(KeyCode.X);

    private void Start() => InitializeController();
    private void Update() => MovementTicks();             // Reads the jump and dash input
    private void FixedUpdate() => MovementFixedTicks();   // Physics and movement
}
```

- `ControllerData` is also abstract and is not a `ScriptableObject`. In the sample it is stored inside one (`PlayerConfig`) so it can be shared between prefabs.
- `UpdateController()` regenerates the colliders from `ControllerSize`. `InitializeController()` already calls it; use it if you change the size at runtime.
- The input does not depend on any particular system: any source works for the abstract properties.

## Components

`[RequireComponent]` adds `Rigidbody2D`, `BoxCollider2D`, `CapsuleCollider2D` and `ConstantForce2D`.

- Both colliders are sized automatically from `ControllerSize` and are not editable in the inspector. The `BoxCollider2D` is used on the ground (standing or crouching) and the `CapsuleCollider2D` in the air.
- Both colliders use the physics material assigned to the `Rigidbody2D`.
- Gravity comes from *Physics 2D*: the controller sets `gravityScale` to 1 in the air and to 0 on the ground. In the air it adds `ExtraConstantGravity` through the `ConstantForce2D`.

## Layers

Layers are written by name in the `ControllerData`:

- `collisionLayersMask`: list of layers that count as ground and ceiling. If one does not exist, a console warning is logged.
- `climbLayerMask`: layer of the walls that can be grabbed.
- `ladderLayerMask`: layer of the ladders. They are detected even if they are triggers.
- `playerLayerMask`: exposed as `PlayerLayerMask`, the controller does not use it.

## Configuration (`ControllerData`)

**Settings**

| Field | Description |
|---|---|
| `PositionCorrection` | How the height above the ground is adjusted: `Velocity` (with velocity) or `Immediate` (with `MovePosition`). |
| `VerticalDeadZoneThreshold` | Minimum vertical input to crouch and to climb up or down ladders. |
| `HorizontalDeadZoneThreshold` | Minimum horizontal input to count as pushing against a wall. |
| `ControllerSize` | `Height`, `Width`, `StepHeight` (step height climbed without jumping), `CrouchHeight` and `RayInset` (inset of the ground rays from the edge). In the Editor, `StepHeight` is clamped to `Height - 0.05` and `CrouchHeight` to a minimum of `StepHeight + 0.05`. |

**Movement**

| Field | Description |
|---|---|
| `BaseSpeed` | Maximum horizontal speed. |
| `Acceleration` / `Friction` | Speed change per second with and without input. |
| `AirFrictionMultiplier` | Multiplies acceleration and friction in the air. |
| `DirectionCorrectionMultiplier` | Multiplies acceleration when changing direction. |
| `MaxWalkableSlope` | Maximum slope in degrees that counts as ground. |

**Jump**

| Field | Description |
|---|---|
| `ExtraConstantGravity` | Downward force added in the air. |
| `BufferedJumpTime` | How long a jump press is remembered before touching the ground. |
| `CoyoteTime` | Time to jump after leaving the ground. |
| `JumpPower` | Vertical jump impulse. |
| `EndJumpEarlyExtraForceMultiplier` | Multiplies `ExtraConstantGravity` if jump is released while rising. |
| `MaxAirJumps` | Air jumps. Recharged when touching the ground, when letting go of a wall and when entering or leaving a ladder. |

**Dash** (`AllowDash`)

| Field | Description |
|---|---|
| `DashVelocity` / `DashDuration` / `DashCooldown` | Velocity, duration and cooldown. |
| `DashEndHorizontalMultiplier` | Multiplies the horizontal velocity when the dash ends. |

The direction comes from `MoveInput` (never downwards). There is no dash without input or while crouching. It is recharged when touching the ground.

**Crouch** (`AllowCrouching`)

| Field | Description |
|---|---|
| `CrouchSlowDownTime` | Time to reach crouching speed. |
| `CrouchSpeedModifier` | Speed multiplier while crouching. |

Crouching only happens on the ground. The character does not stand up (or jump) if there is no room to stand.

**Walls** (`AllowWallJump`)

| Field | Description |
|---|---|
| `RequireInputPush` | You have to push towards the wall to stay grabbed. |
| `WallJumpPower` | Jump impulse when grabbed or pushing against the wall. |
| `WallPushPower` | Jump impulse in the other cases. |
| `WallJumpTotalInputLossTime` / `WallJumpInputLossReturnTime` | After jumping off the wall, time without control towards it and time until control is fully recovered. |
| `WallClimbSpeed` | Vertical speed with vertical input, and maximum fall speed without it. |
| `WallFallAcceleration` | Fall acceleration while grabbed. |
| `WallPopForce` | Vertical impulse when letting go while rising. |
| `WallCoyoteTime` | Time to jump after letting go. |
| `WallDetectorRange` | Wall detection distance. |

The wall is only grabbed while falling.

**Ladders** (`AllowLadders`)

| Field | Description |
|---|---|
| `AutoAttachToLadders` | Gets on the ladder when touching it. Otherwise vertical input is needed. |
| `SnapToLadders` | Without horizontal input, centers on the ladder's X. |
| `LadderCooldownTime` | Time before getting back on is allowed. |
| `LadderSnapTime` | Smoothing time for the centering. |
| `LadderPopForce` | Vertical impulse when leaving the ladder at the top. |
| `LadderClimbSpeed` / `LadderSlideSpeed` | Speed going up and going down. |
| `LadderShimmySpeedMultiplier` | Multiplies `Acceleration` for sideways movement on the ladder. |

**Moving Platforms**

| Field | Description |
|---|---|
| `NegativeYVelocityNegation` | Multiplies the inherited negative vertical velocity when leaving a platform. |
| `ExternalVelocityDecayRate` | Rate at which the inherited velocity is lost. |

## API

```csharp
movement.OnJump += type => { };                      // JumpType: Jump, Coyote, AirJump, WallJump
movement.OnGroundedChanged += (grounded, lastY) => { };
movement.OnDashChange += (dashing, direction) => { };
movement.OnWallGrabChanged += grabbed => { };
movement.OnRepositioned += position => { };
movement.OnToggledPlayer += active => { };

movement.AddFrameForce(new Vector2(0, 15f), _resetVelocity: true);   // Impulse applied on the next MovementFixedTicks
movement.RepositionImmediately(spawnPoint, _resetVelocity: true);
movement.TogglePlayer(false);                                       // Rigidbody2D Kinematic and no movement

MovementController.MovementState state = movement.CurrentState;    // Position, rotation, velocity, grounded
movement.LoadState(state);
```

Read-only properties: `IsActive`, `IsCrouching`, `IsClimbingLadder`, `Velocity`, `GroundNormal`, `WallDirection`, `UpVector`, `RightVector`.

## Platforms and modifiers

- **`IPhysicsObjectMove`**: objects that move the character. They apply while standing on them (the component must be on the collider hit by the ground rays) or when entering their trigger if `RequireGrounding` is `false`. Their `FramePositionDelta` is added to the movement and their `TakeOffVelocity` is inherited when leaving the platform, if `UsesBounding` is `false`.
- **`ISpeedModifier`**: triggers that add `Modifier` to a speed multiplier (base `Vector2.one`), on the ground (`OnGround`), in the air (`InAir`) or both.

`OnTriggerEnter2D` and `OnTriggerExit2D` are `protected virtual`. If you override them, you have to call `base`.

## Sample

*Player Movement Sample*, importable from Package Manager > Samples: test scene, player prefab, oscillating platform (`SinPlatform`) and a `Player Config`.

- Input uses the old Input Manager (`Input.GetAxisRaw`, Space to jump, X to dash).
- The config uses the `Player`, `Climbable` and `Ladder` layers, which have to be created in the project.
- Adds the menu entry **Assets > Create > HarryTools > Platformer 2D Controller > Sample > Player Config**.
