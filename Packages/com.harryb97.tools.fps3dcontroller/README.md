# FPS 3D Controller

First-person movement and camera controller with Source-style movement: friction, ground and air acceleration (air strafing and bunnyhop), air jumps, dash, crouching, sliding and steps.

## Installation

```sh
openupm add com.harryb97.tools.fps3dcontroller
```

## Setup

```
Player        Rigidbody + CapsuleCollider + your component (IMovementHandler, ICameraHandler)
└── Head      Transform: receives the yaw. Its local height is the eye height
    └── Camera
```

- **Pivot at the feet**. The initial height of the `CapsuleCollider` is the player's total height. The controller rewrites `height` and `center`: the capsule floats `stepHeight` above the feet and only collides with walls; the ground check holds up the feet.
- **Rigidbody**: the controller writes `linearVelocity` every tick and applies its own gravity (`gravity`). Freeze rotation on X and Z (like the Sample prefab).
- **Layers**: `groundCheckMask` is used for both ground and ceiling. Put the player on a layer that is not in that mask (layer 6 in the Sample).
- **Head and camera**: the yaw is applied to `Head.localRotation`; pitch, roll and the slide tilt to the camera. When crouching or sliding, `Head` lowers to `CameraController.Data.crouchHeight`.
- **Orientation**: movement input is relative to `Orientation` (`Head` in the Sample).
- **Cursor**: `CameraController` locks and hides it when created.

## Usage

```csharp
using UnityEngine;
using HarryTools.FPS3DController;

[RequireComponent(typeof(Rigidbody), typeof(CapsuleCollider))]
public class Player : MonoBehaviour, IMovementHandler, ICameraHandler {
    [SerializeField] private MovementController.Data movementData;
    [SerializeField] private Transform head;
    [SerializeField] private Camera headCamera;
    [SerializeField] private CameraController.Data cameraData;

    private MovementController movementController;
    private CameraController cameraController;
    private Rigidbody rB;
    private CapsuleCollider col;

    private float lastJumpPressTime = float.NegativeInfinity;
    private float lastDashPressTime = float.NegativeInfinity;

    private void Awake() {
        TryGetComponent(out rB);
        TryGetComponent(out col);
    }

    private void Start() {
        movementController = new MovementController(this);
        cameraController = new CameraController(this);   // after movement: reads it through ICameraHandler.Movement
    }

    private void Update() {
        if (Input.GetKeyDown(KeyCode.Space)) lastJumpPressTime = Time.time;
        if (Input.GetKeyDown(KeyCode.LeftShift)) lastDashPressTime = Time.time;

        cameraController.Ticks(Time.deltaTime);
    }

    private void FixedUpdate() => movementController.Ticks(Time.fixedDeltaTime);
    private void OnDrawGizmos() => movementController?.ShowGizmos();

    // IMovementHandler
    Vector2 IMovementHandler.MovementInput => new(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
    bool IMovementHandler.JumpHeld => Input.GetKey(KeyCode.Space);
    bool IMovementHandler.CrouchHeld => Input.GetKey(KeyCode.LeftControl);
    float IMovementHandler.LastJumpPressTime => lastJumpPressTime;
    float IMovementHandler.LastDashPressTime => lastDashPressTime;
    Transform IMovementHandler.Transform => transform;
    Transform IMovementHandler.Orientation => head;
    Rigidbody IMovementHandler.Rigidbody => rB;
    CapsuleCollider IMovementHandler.Collider => col;
    MovementController.Data IMovementHandler.Data => movementData;

    // ICameraHandler
    Vector2 ICameraHandler.MovementInput => new(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
    Vector2 ICameraHandler.LookInput => new(Input.GetAxisRaw("Mouse X"), Input.GetAxisRaw("Mouse Y"));
    Transform ICameraHandler.Head => head;
    Camera ICameraHandler.Camera => headCamera;
    MovementController ICameraHandler.Movement => movementController;
    CameraController.Data ICameraHandler.Data => cameraData;
}
```

Movement runs in `FixedUpdate` with `Time.fixedDeltaTime` and the camera in `Update` with `Time.deltaTime`.

### Handlers

| `IMovementHandler` | What it is |
|---|---|
| `MovementInput` | Movement direction, relative to `Orientation` |
| `JumpHeld` | Only used with `autoBunnyhop`: jumps on landing while held |
| `CrouchHeld` | Crouch, and slide if moving fast enough |
| `LastJumpPressTime`, `LastDashPressTime` | `Time.time` of the last press, `float.NegativeInfinity` if never pressed |
| `Transform`, `Orientation`, `Rigidbody`, `Collider` | References |
| `Data` | `MovementController.Data` |

| `ICameraHandler` | What it is |
|---|---|
| `MovementInput` | For the roll when strafing |
| `LookInput` | Mouse delta for that frame. Not scaled by deltaTime |
| `Head`, `Camera` | References |
| `Movement` | The `MovementController` (for FOV, bobbing and height) |
| `Data` | `CameraController.Data` |

### State

`MovementController` exposes `IsGrounded`, `IsCrouching`, `IsSliding`, `BelowCeiling`, `HorizontalSpeed`, `MaxSpeed`, `AirJumpsLeft` and `DashesLeft`. It has no events.

To offset the view without it returning (for example, weapon recoil):

```csharp
cameraController.AddLookOffset(_pitchUp: 1.5f, _yaw: 0f);   // positive pitch looks up
```

`SourceMovement` is static and can be used on its own: `ApplyFriction`, `Accelerate` and `AirAccelerate`.

## Configuration

### `MovementController.Data`

| Group | Fields | Notes |
|---|---|---|
| General | `gravity` | |
| Ground | `maxSpeed`, `groundAcceleration`, `friction`, `stopSpeed`, `maxGroundAngle` | Below `stopSpeed`, friction is computed as if moving at `stopSpeed`, so it stops quickly |
| Air | `airAcceleration`, `airWishSpeedCap` | The cap only applies in the wish direction, which allows gaining speed with air strafing |
| Jump | `jumpHeight`, `airJumps`, `jumpBufferTime`, `autoBunnyhop`, `coyoteTimeDuration` | Air jumps are recharged when touching the ground |
| Dash | `dashes`, `dashSpeed` | Air only. Horizontal, stops the fall, goes towards the input or, without input, forwards. Uses `jumpBufferTime` as buffer. Charges are recharged on the ground |
| Crouch | `crouchHeight`, `crouchSpeed`, `crouchTransitionSpeed` | Total height while crouched. Stays crouched under a ceiling. In the air it pulls the feet up instead of lowering the head |
| Slide | `slideStartSpeed`, `slideFriction`, `slideStopSpeed` | Starts when crouching on the ground at `slideStartSpeed` or more. Ends when dropping below `slideStopSpeed`, releasing, or leaving the ground |
| Step | `stepHeight` | Step height climbed without jumping |
| Ground Check | `groundCheckDistance`, `groundCheckMask` | Margin below the feet to detect the ground while in the air |

### `CameraController.Data`

| Group | Fields | Notes |
|---|---|---|
| Look | `mouseSensitivity`, `verticalMaxAngle`, `crouchHeight` | `crouchHeight` is the local height of `Head` while crouched |
| FOV | `defaultFov`, `maxSpeedFovBoost`, `fovChangeSpeed` | FOV increases above `MaxSpeed`, up to `maxSpeedFovBoost` at twice that speed |
| Camera Bob | `bobbingAmount`, `walkBobSpeed`, `bobFadeSpeed` | Follows speed and fades in and out smoothly. No bobbing while crouched or sliding |
| Height | `heightChangeSpeed` | Height transition when crouching |
| Roll | `strafeRollAngle`, `rollReturnSpeed` | Tilt when strafing on the ground |
| Slide | `slideTiltAngle` | Backwards tilt when sliding |

## Sample

**Player Movement Sample**, importable from Package Manager > Samples: scene, `Player` prefab and the example script above.

Controls: WASD to move, mouse to look, Space to jump, left Shift to dash and left Control to crouch. It uses the classic Input Manager (`Input.GetAxisRaw`, `Input.GetKey`), so it needs *Active Input Handling* set to *Input Manager (Old)* or *Both*.

**Interactions Sample**: interaction example with [`com.harryb97.tools.interactions`](https://openupm.com/packages/com.harryb97.tools.interactions/). Requires that package; without it, the sample does not compile but does not raise errors either.

- `RaycastInteractor`: casts a ray from the center of the camera (configurable max distance, layers and triggers), passes the hit `Interactable` (on the collider or a parent) to `Interactor.SetFocus` and, for each key in its list, calls `Interactor.Interact` with the associated type. By default: left click → `Primary`, right click → `Secondary`.
- `InteractionPromptLabel`: shows the focus's available interactions with `OnGUI` (`LMB: Open  ·  RMB: Lock`) and updates on `FocusChanged` and `FocusUpdated`. It is only for the example; each game draws its own UI.
- `SampleDoor`: hinged door that opens and locks from the *Unity Event* responses of its `Interactable`, and changes the lock text to "Unlock" with `Interaction.SetText`.
- `SamplePlayer`: copy of the player from the other sample, so this one can be imported on its own.

Same controls as the other sample, plus left and right click to interact.
