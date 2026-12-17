# HarryTools FPS 3D Controller: reference

Every rule and detail of the package. To learn how to use it, start with the [guide](README.md).

- [Installing by git URL](#installing-by-git-url)
- [Setup](#setup)
- [Update order](#update-order)
- [Handlers](#handlers)
- [State](#state)
- [Movement settings](#movement-settings)
- [Camera settings](#camera-settings)
- [Samples](#samples)

All code is in the `HarryTools.FPS3DController` namespace.

## Installing by git URL

```json
"com.harryb97.tools.fps3dcontroller": "https://github.com/HarryB977/HarryTools.git?path=/Packages/com.harryb97.tools.fps3dcontroller#fps3dcontroller/2.1.1"
```

Requires Unity 6000.0 or later.

## Setup

```
Player        Rigidbody + CapsuleCollider + your component (IMovementHandler, ICameraHandler)
└── Head      Transform: receives the yaw. Its local height is the eye height
    └── Camera
```

- **Pivot at the feet**. The initial height of the `CapsuleCollider` is the player's total height. The controller rewrites `height` and `center`: the capsule floats `stepHeight` above the feet and only collides with walls; the ground check holds up the feet.
- **Rigidbody**: the controller writes `linearVelocity` every tick and applies its own gravity (`gravity`). Freeze rotation on X and Z. Turn off `Use Gravity`, otherwise both gravities are added.
- **Layers**: `groundCheckMask` is used for both ground and ceiling. Put the player on a layer that is not in that mask.
- **Head and camera**: the yaw is applied to `Head.localRotation`; pitch, roll and the slide tilt to the camera. When crouching or sliding, `Head` lowers to `CameraController.Data.crouchHeight`.
- **Orientation**: movement input is relative to `Orientation`, normally `Head`.
- **Cursor**: `CameraController` locks and hides it when created.

## Update order

`MovementController` runs in `FixedUpdate` with `Time.fixedDeltaTime` and `CameraController` in `Update` with `Time.deltaTime`. The camera is created after the movement, because it reads it through `ICameraHandler.Movement`. `MovementController.ShowGizmos` draws the checks.

## Handlers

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

## State

`MovementController` exposes `IsGrounded`, `IsCrouching`, `IsSliding`, `BelowCeiling`, `HorizontalSpeed`, `MaxSpeed`, `AirJumpsLeft` and `DashesLeft`. It has no events.

To offset the view without it returning:

```csharp
cameraController.AddLookOffset(_pitchUp: 1.5f, _yaw: 0f);   // positive pitch looks up
```

`SourceMovement` is static and can be used on its own: `ApplyFriction`, `Accelerate` and `AirAccelerate`.

## Movement settings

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

## Camera settings

| Group | Fields | Notes |
|---|---|---|
| Look | `mouseSensitivity`, `verticalMaxAngle`, `crouchHeight` | `crouchHeight` is the local height of `Head` while crouched |
| FOV | `defaultFov`, `maxSpeedFovBoost`, `fovChangeSpeed` | FOV increases above `MaxSpeed`, up to `maxSpeedFovBoost` at twice that speed |
| Camera Bob | `bobbingAmount`, `walkBobSpeed`, `bobFadeSpeed` | Follows speed and fades in and out smoothly. No bobbing while crouched or sliding |
| Height | `heightChangeSpeed` | Height transition when crouching |
| Roll | `strafeRollAngle`, `rollReturnSpeed` | Tilt when strafing on the ground |
| Slide | `slideTiltAngle` | Backwards tilt when sliding |

## Samples

Both use the classic Input Manager, so they need *Active Input Handling* set to *Input Manager (Old)* or *Both*. WASD to move, mouse to look, Space to jump, left Shift to dash and left Control to crouch.

**Interactions Sample** only compiles with `com.harryb97.tools.interactions`. Without it, there are no errors:

- `RaycastInteractor`: casts a ray from the center of the camera (configurable max distance, layers and triggers), passes the hit `Interactable` (on the collider or a parent) to `Interactor.SetFocus` and, for each key in its list, calls `Interactor.Interact` with the associated type. By default, left click and right click.
- `InteractionPromptLabel`: shows the available interactions with `OnGUI` and updates on `FocusChanged` and `FocusUpdated`.
- `SampleDoor` and `SamplePlayer`: the object of the sample and a copy of the player of the other sample.
