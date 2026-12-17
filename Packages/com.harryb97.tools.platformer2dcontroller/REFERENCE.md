# HarryTools Platformer 2D Controller: reference

Every rule and detail of the package. To learn how to use it, start with the [guide](README.md).

- [Installing by git URL](#installing-by-git-url)
- [MovementController](#movementcontroller)
- [Components](#components)
- [Layers](#layers)
- [Configuration](#configuration)
- [Events, methods and properties](#events-methods-and-properties)
- [Platforms and modifiers](#platforms-and-modifiers)

All code is in the `HarryTools.Platformer2DController` namespace.

## Installing by git URL

Unity does not resolve the dependencies of a package installed by git URL, so they have to be added too:

```json
"com.harryb97.tools.platformer2dcontroller": "https://github.com/HarryB977/HarryTools.git?path=/Packages/com.harryb97.tools.platformer2dcontroller#platformer2dcontroller/1.1.0",
"com.harryb97.tools.logger": "https://github.com/HarryB977/HarryTools.git?path=/Packages/com.harryb97.tools.logger#logger/1.0.3",
"com.harryb97.harryutils": "https://github.com/HarryB977/HarryUtils.git#2.1.0"
```

Requires Unity 6000.0 or later.

## MovementController

Abstract component. The class that inherits from it provides `Data`, `MoveInput`, `JumpDownInput`, `JumpHeldInput` and `DashDownInput`, and calls:

| Method | When |
|---|---|
| `InitializeController()` | Once, before the other two. Normally in `Start` |
| `MovementTicks()` | In `Update`. Reads the jump and dash input |
| `MovementFixedTicks()` | In `FixedUpdate`. Physics and movement |
| `UpdateController()` | After changing `ControllerSize` at runtime. Regenerates the colliders. `InitializeController` already calls it |

`ControllerData` is also abstract and is not a `ScriptableObject`. To share the same settings between prefabs, store it inside one, as the sample does.

## Components

`[RequireComponent]` adds `Rigidbody2D`, `BoxCollider2D`, `CapsuleCollider2D` and `ConstantForce2D`.

- Both colliders are sized automatically from `ControllerSize` and are not editable in the inspector. The `BoxCollider2D` is used on the ground (standing or crouching) and the `CapsuleCollider2D` in the air.
- Both colliders use the physics material assigned to the `Rigidbody2D`.
- Gravity comes from *Physics 2D*: the controller sets `gravityScale` to 1 in the air and to 0 on the ground. In the air it adds `ExtraConstantGravity` through the `ConstantForce2D`.

## Layers

The inspector shows a dropdown with the layers of the project. The name of the layer is what is stored, so renaming or deleting a layer shows `(missing layer)`:

- `collisionLayersMask`: list of layers that count as ground and ceiling. The character must not be in any of them. Triggers never count as ground. If one does not exist, a console warning is logged.
- `climbLayerMask`: layer of the walls that can be grabbed.
- `ladderLayerMask`: layer of the ladders. They are detected even if they are triggers.
- `playerLayerMask`: not used by the controller. `PlayerLayerMask` returns its layer number.

## Configuration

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

The wall is only grabbed while falling and with horizontal input towards it. With `RequireInputPush` disabled, the input is not needed to stay grabbed.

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

## Events, methods and properties

```csharp
movement.OnJump += type => { };                      // JumpType: Jump, Coyote, AirJump, WallJump
movement.OnGroundedChanged += (grounded, lastY) => { };
movement.OnDashChange += (dashing, direction) => { };
movement.OnWallGrabChanged += grabbed => { };
movement.OnRepositioned += position => { };
movement.OnToggledPlayer += active => { };

movement.AddFrameForce(new Vector2(0, 15f), _resetVelocity: true);   // Impulse applied on the next MovementFixedTicks
movement.RepositionImmediately(position, _resetVelocity: true);
movement.TogglePlayer(false);                                       // Rigidbody2D Kinematic and no movement

MovementController.MovementState state = movement.CurrentState;    // Position, rotation, velocity, grounded
movement.LoadState(state);
```

Read-only properties: `IsActive`, `IsCrouching`, `IsClimbingLadder`, `Velocity`, `GroundNormal`, `WallDirection`, `UpVector`, `RightVector`.

## Platforms and modifiers

- **`IPhysicsObjectMove`**: objects that move the character. They apply while standing on them (the component must be on the collider hit by the ground rays) or when entering their trigger if `RequireGrounding` is `false`. Their `FramePositionDelta` is added to the movement and their `TakeOffVelocity` is inherited when leaving the platform, if `UsesBounding` is `false`.
- **`ISpeedModifier`**: triggers that add `Modifier` to a speed multiplier (base `Vector2.one`), on the ground (`OnGround`), in the air (`InAir`) or both.

`OnTriggerEnter2D` and `OnTriggerExit2D` are `protected virtual`. If you override them, you have to call `base`.
