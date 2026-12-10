# Platformer 3D Controller

Physics-based 3D movement controller for platformers, using the floating capsule approach: one spring keeps the `Rigidbody` at a fixed height above the ground, another keeps it upright and facing where it moves, and horizontal movement is a capped acceleration toward a target velocity.

The Runtime does not depend on Input System, Cinemachine or URP. Input and camera orientation are provided by whoever implements `IMovementHandler`.

## Installation

```sh
openupm add com.harryb97.tools.platformer3dcontroller
```

## Setup

- **Rigidbody and collider** on the player (the Sample uses a `SphereCollider` with radius 0.5, with Interpolate and no constraints). The controller sets `useGravity = false` when it is created and applies its own gravity: `Physics.gravity * gravityMultiplier`. Do not freeze rotation: the upright spring controls it.
- **Layers**: the player does not need its own layer. The ground check ignores the colliders of its own `Rigidbody`. `groundCheckMask` decides what counts as ground.
- **Ground check**: cast downward from the `Rigidbody` position. `groundCheckDistance` is measured from there and has to be greater than `rideHeight`.
- **Orientation**: input is relative to the yaw of `Orientation` (usually the camera).
- **Moving platforms**: add `MovingPlatform` to the root of the platform. It works for any of its child colliders and for any way of moving it (animation, script or kinematic rigidbody). The player follows its position and only its yaw rotation.
- **Rigidbodies underfoot**: if they are not kinematic, they receive the player's weight and the jump impulse (`pushGroundRigidbodies`).
- **Up** is `-Physics.gravity`. If world gravity changes, the direction the player stays upright in changes too.

## Usage

`MovementController` is a C# class. It is created with an `IMovementHandler`, and `Ticks` is called from `FixedUpdate`:

```csharp
using UnityEngine;
using HarryTools.Platformer3DController;

[RequireComponent(typeof(Rigidbody))]
public class Player : MonoBehaviour, IMovementHandler {
    [SerializeField] private MovementController.Data movementData;
    [SerializeField] private Transform orientation;   // usually the camera

    private Rigidbody rB;
    private float lastJumpPressTime = float.NegativeInfinity;

    public MovementController Movement { get; private set; }

    private void Awake() {
        TryGetComponent(out rB);
        Movement = new MovementController(this);
    }

    private void Update() {
        if (Input.GetKeyDown(KeyCode.Space)) lastJumpPressTime = Time.time;
    }

    private void FixedUpdate() => Movement.Ticks(Time.fixedDeltaTime);
    private void OnDrawGizmosSelected() => Movement?.ShowGizmos();

    // IMovementHandler
    Vector2 IMovementHandler.MovementInput => new(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
    bool IMovementHandler.SprintHeld => Input.GetKey(KeyCode.LeftShift);
    float IMovementHandler.LastJumpPressTime => lastJumpPressTime;
    Transform IMovementHandler.Orientation => orientation;
    Rigidbody IMovementHandler.Rigidbody => rB;
    MovementController.Data IMovementHandler.Data => movementData;
}
```

The snippet uses the legacy Input Manager for brevity. Any input source works.

### IMovementHandler

| Member | What it is |
|---|---|
| `MovementInput` | Movement direction (clamped to magnitude 1), relative to `Orientation` |
| `SprintHeld` | While `true`, `sprintSpeed` is used |
| `LastJumpPressTime` | `Time.time` of the last jump press, `float.NegativeInfinity` if it has never been pressed |
| `Orientation` | Transform whose yaw orients the input |
| `Rigidbody` | The player's Rigidbody |
| `Data` | Settings (`MovementController.Data`) |

### State and events

- `IsGrounded`, `IsJumping`, `IsSprinting`, `IsLevitating` (on the ground and not jumping).
- `Velocity`, `HorizontalSpeed`, `MaxSpeed`, `FacingDirection`, `Up`.
- `Ground` (the `GroundCheck` in use) and `Platform` (the `MovingPlatform` underfoot, or `null`).
- `OnJump`, `OnGrounded` and `OnUngrounded` events.

```csharp
Movement.OnJump += OnJump;
Movement.OnGrounded += OnGrounded;

// In OnDestroy
Movement.OnJump -= OnJump;
Movement.OnGrounded -= OnGrounded;
```

### GroundCheck

Sphere cast toward the ground that ignores the colliders of a `Rigidbody`. It can be used on its own, for example for a shadow:

```csharp
private readonly GroundCheck ground = new();

if (ground.Check(body.position, -Movement.Up, 0.25f, 12f, ~0, body)) {
    shadow.position = ground.Point;   // also Distance, Hit, IsGrounded
}
```

`Check(origin, direction, radius, maxDistance, mask, ignored = null, maxGroundAngle = 90f)`. `maxDistance` is measured from the origin, not from the edge of the sphere. Surfaces steeper than `maxGroundAngle` do not count as ground.

## Settings (`MovementController.Data`)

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

## Sample

**Player Movement Sample**, importable from Package Manager > Samples. It includes:

- A scene with steps, ramps, blocks, a moving platform, an elevator, a rotating platform, physics boxes and a seesaw.
- `Player`: implementation of `IMovementHandler`.
- `SampleInput`: keyboard and mouse with Input System or with the legacy Input Manager. WASD or arrow keys to move, Space to jump, Left Shift to sprint.
- `OrbitCamera`: orbit camera with the mouse, zoom with the wheel and wall collision. Esc releases the cursor and left click locks it again.
- `BlobShadow`, `PlayerDust` (dust when jumping, landing and walking), `SquashAndStretch` and `PlatformMover`.

The Sample's materials are URP.
