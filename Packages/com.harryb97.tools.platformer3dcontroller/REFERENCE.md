# HarryTools Platformer 3D Controller: reference

Every rule and detail of the package. To learn how to use it, start with the [guide](README.md).

- [Installing by git URL](#installing-by-git-url)
- [MovementController](#movementcontroller)
- [Setup](#setup)
- [IMovementHandler](#imovementhandler)
- [State and events](#state-and-events)
- [GroundCheck](#groundcheck)
- [Settings](#settings)

All code is in the `HarryTools.Platformer3DController` namespace.

## Installing by git URL

```json
"com.harryb97.tools.platformer3dcontroller": "https://github.com/HarryB977/HarryTools.git?path=/Packages/com.harryb97.tools.platformer3dcontroller#platformer3dcontroller/1.0.4"
```

Requires Unity 6000.0 or later.

## MovementController

C# class based on physics. One spring keeps the `Rigidbody` at a fixed height above the ground, another keeps it upright and facing where it moves, and horizontal movement is a capped acceleration toward a target velocity. It is created with an `IMovementHandler`, and `Ticks` is called from `FixedUpdate`. `ShowGizmos` draws the ground check.

The package does not depend on Input System, Cinemachine or URP.

## Setup

- **Rigidbody and collider** on the player, with no constraints. The controller sets `useGravity = false` when it is created and applies its own gravity: `Physics.gravity * gravityMultiplier`. Do not freeze rotation: the upright spring controls it.
- **Layers**: the player does not need its own layer. The ground check ignores the colliders of its own `Rigidbody`. `groundCheckMask` decides what counts as ground.
- **Ground check**: cast downward from the `Rigidbody` position. `groundCheckDistance` is measured from there and has to be greater than `rideHeight`.
- **Orientation**: input is relative to the yaw of `Orientation` (usually the camera).
- **Moving platforms**: add `MovingPlatform` to the root of the platform. It works for any of its child colliders and for any way of moving it (animation, script or kinematic rigidbody). The player follows its position and only its yaw rotation.
- **Rigidbodies underfoot**: if they are not kinematic, they receive the player's weight and the jump impulse (`pushGroundRigidbodies`).
- **Up** is `-Physics.gravity`. If world gravity changes, the direction the player stays upright in changes too.

## IMovementHandler

| Member | What it is |
|---|---|
| `MovementInput` | Movement direction (clamped to magnitude 1), relative to `Orientation` |
| `SprintHeld` | While `true`, `sprintSpeed` is used |
| `LastJumpPressTime` | `Time.time` of the last jump press, `float.NegativeInfinity` if it has never been pressed |
| `Orientation` | Transform whose yaw orients the input |
| `Rigidbody` | The player's Rigidbody |
| `Data` | Settings (`MovementController.Data`) |

## State and events

- `IsGrounded`, `IsJumping`, `IsSprinting`, `IsLevitating` (on the ground and not jumping).
- `Velocity`, `HorizontalSpeed`, `MaxSpeed`, `FacingDirection`, `Up`.
- `Ground` (the `GroundCheck` in use) and `Platform` (the `MovingPlatform` underfoot, or `null`).
- `OnJump`, `OnGrounded` and `OnUngrounded` events.

## GroundCheck

Sphere cast toward the ground that ignores the colliders of a `Rigidbody`. It can be used on its own:

```csharp
private readonly GroundCheck ground = new();

if (ground.Check(body.position, -Movement.Up, 0.25f, 12f, ~0, body)) {
    Vector3 point = ground.Point;   // also Distance, Hit, IsGrounded
}
```

`Check(origin, direction, radius, maxDistance, mask, ignored = null, maxGroundAngle = 90f)`. `maxDistance` is measured from the origin, not from the edge of the sphere. Surfaces steeper than `maxGroundAngle` do not count as ground.

## Settings

| Group | Fields | Notes |
|---|---|---|
| Ground Check | `groundCheckRadius`, `groundCheckDistance`, `groundCheckMask`, `maxGroundAngle` | `groundCheckDistance` > `rideHeight` |
| Levitation | `rideHeight`, `rideStiffness`, `rideDamper` | Height spring. The damper uses the velocity relative to the ground |
| Movement | `speed`, `sprintSpeed`, `acceleration`, `maxAcceleration`, `accelerationCurve`, `lean`, `airControl`, `keepAirMomentum` | `accelerationCurve` multiplies acceleration based on the dot product between the input and the current velocity (by default, turning against it accelerates twice as much). `lean` is the height above the center where the force is applied, and it tilts the body. With `keepAirMomentum`, horizontal velocity is kept in the air when there is no input |
| Upright | `uprightStiffness`, `uprightDamper` | Rotation spring |
| Gravity | `gravityMultiplier`, `fallGravityMultiplier` | The second one is applied on top when falling |
| Jump | `jumpHeight`, `jumpBufferTime`, `coyoteTime`, `failedJumpCooldown` | The height does not depend on mass. The jump keeps horizontal velocity. If a jump does not take off, levitation resumes after `failedJumpCooldown` |
| Platforms | `inheritPlatformVelocity`, `pushGroundRigidbodies` | When leaving a platform, its velocity is inherited |

Levitation, movement and torque are accelerations: the values do not depend on mass or collider size. While levitating, gravity is not applied; the spring holds the player up.
