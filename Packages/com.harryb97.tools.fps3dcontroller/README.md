# HarryTools FPS 3D Controller

Moves the player of a first person game, with its camera.

- Walk, jump, double jump, crouch, slide, dash and climb steps.
- Fast movement, like in classic shooters: you can gain speed by turning in the air.
- A camera that moves with the steps, tilts at the sides and opens the view when running.
- All the values are in the inspector, and you can change them while playing.

## How it works

There are two parts, and each one works on its own:

| Part | What it does | When it is called |
|---|---|---|
| `MovementController` | Moves the body | In `FixedUpdate` |
| `CameraController` | Turns the view | In `Update` |

You write a script for your player that creates them and answers their questions: what the player is pressing, which object is the head, which settings to use... The guide has the complete script to copy.

**What the package does not include:** weapons, health, sounds or the model of the player.

## Installation

You need Unity 6000.0 or later and the [OpenUPM CLI](https://openupm.com/docs/getting-started-cli.html). From your project folder:

```sh
openupm add com.harryb97.tools.fps3dcontroller
```

To install it by git URL instead, see the [reference](REFERENCE.md#installing-by-git-url).

If your scripts are inside an assembly definition, add `HarryTools.FPS3DController` to its references.

The examples of this guide read the keyboard with the **Input System** package of Unity, which new projects already have.

## Getting started

At the end of these steps you will have a player that moves and looks around.

### 1. Write the script

Copy it as it is. The second half only passes your variables to the two controllers:

```csharp
// Player.cs
using HarryTools.FPS3DController;
using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody), typeof(CapsuleCollider))]
public class Player : MonoBehaviour, IMovementHandler, ICameraHandler {
    [SerializeField] private MovementController.Data m_movementSettings;
    [SerializeField] private CameraController.Data m_cameraSettings;
    [SerializeField] private Transform m_head;
    [SerializeField] private Camera m_camera;

    [Header("Input")]
    [SerializeField] private InputActionReference m_move;
    [SerializeField] private InputActionReference m_look;
    [SerializeField] private InputActionReference m_jump;
    [SerializeField] private InputActionReference m_crouch;
    [SerializeField] private InputActionReference m_dash;

    private MovementController m_movementController;
    private CameraController m_cameraController;
    private Rigidbody m_body;
    private CapsuleCollider m_collider;

    // When each button was pressed for the last time. At the beginning, never
    private float m_lastJumpTime = float.NegativeInfinity;
    private float m_lastDashTime = float.NegativeInfinity;

    private void Start() {
        m_body = GetComponent<Rigidbody>();
        m_collider = GetComponent<CapsuleCollider>();

        m_move.action.Enable();
        m_look.action.Enable();
        m_jump.action.Enable();
        m_crouch.action.Enable();
        m_dash.action.Enable();

        m_movementController = new MovementController(this);   // this one first
        m_cameraController = new CameraController(this);
    }

    private void Update() {
        if (m_jump.action.WasPressedThisFrame()) m_lastJumpTime = Time.time;
        if (m_dash.action.WasPressedThisFrame()) m_lastDashTime = Time.time;

        m_cameraController.Ticks(Time.deltaTime);   // turns the view
    }

    private void FixedUpdate() => m_movementController.Ticks(Time.fixedDeltaTime);   // moves the body

    // What both ask
    public Vector2 MovementInput => m_move.action.ReadValue<Vector2>();

    // What the movement asks
    public bool JumpHeld => m_jump.action.IsPressed();
    public bool CrouchHeld => m_crouch.action.IsPressed();
    public float LastJumpPressTime => m_lastJumpTime;
    public float LastDashPressTime => m_lastDashTime;
    public Transform Transform => transform;
    public Transform Orientation => m_head;
    public Rigidbody Rigidbody => m_body;
    public CapsuleCollider Collider => m_collider;
    MovementController.Data IMovementHandler.Data => m_movementSettings;

    // What the camera asks
    public Vector2 LookInput => m_look.action.ReadValue<Vector2>();
    public Transform Head => m_head;
    public Camera Camera => m_camera;
    public MovementController Movement => m_movementController;
    CameraController.Data ICameraHandler.Data => m_cameraSettings;
}
```

### 2. Create the player

It is three objects, one inside the other:

```text
Player          the script, at the height of the feet
└── Head        an empty object, at the height of the eyes
    └── Camera  the camera
```

1. Create an empty object called `Player` **on the ground** and add the script. Unity adds the **Rigidbody** and the **Capsule Collider**.
2. In the **Capsule Collider**, write the height of the player in **Height**, for example `1.8`.
3. In the **Rigidbody**:
   - Uncheck **Use Gravity**. The controller has its own gravity, in its settings.
   - In **Interpolate**, choose **Interpolate**.
   - In **Constraints**, check **Freeze Rotation** in **X** and **Z**.
4. Inside it, create an empty object called `Head` and move it up to the eyes, for example `1.6` in **Y**. Put the camera inside, in the position `0, 0, 0`.
5. In the script, drag the `Head` and the camera.
6. In **Input**, drag the actions of your input file. In the one that comes with new projects, `InputSystem_Actions`, they are **Player/Move**, **Player/Look**, **Player/Jump**, **Player/Crouch** and **Player/Sprint** for the dash.

### 3. Choose the layers

The player has to know what is ground, and it must not be confused with itself:

1. Create a layer called `Player` and put it on your player.
2. In **Ground Check Mask**, inside **Movement Settings**, choose the layers of the ground. By default it is only `Default`.

Press Play. The mouse is locked so that you can look around: press **Esc** to see it in the editor.

## Adjust the movement

They are in **Movement Settings**, and you can change them while playing:

| I want it to... | Field |
|---|---|
| Run more | **Max Speed** |
| Start faster | **Ground Acceleration** |
| Stop faster | **Friction** |
| Jump higher | **Jump Height**, in meters |
| Have double jump | **Air Jumps**: `1` is double jump, `0` is none |
| Not have a dash | **Dashes**: `0` |
| Keep jumping while the button is held | **Auto Bunnyhop** |
| Not slide when crouching | **Slide Start Speed**: a value higher than **Max Speed** |
| Climb higher steps | **Step Height** |
| Turn more or less in the air | **Air Acceleration** and **Air Wish Speed Cap** |

Write down the values that you like: Unity discards them when you exit Play.

The dash only works in the air. Its charges come back when touching the ground, like the double jump.

## Adjust the camera

They are in **Camera Settings**:

| I want to... | Field |
|---|---|
| Change the sensitivity of the mouse | **Mouse Sensitivity** |
| Remove the movement of the steps | **Bobbing Amount**: `0` |
| Remove the tilt at the sides | **Strafe Roll Angle**: `0` |
| See more at the sides | **Default Fov** |
| Not open the view when running | **Max Speed Fov Boost**: `0` |
| Change how low it gets when crouching | **Crouch Height**, and the one in **Movement Settings** for the body |

Some players get dizzy with the movement of the camera. It is a good idea to let them turn it off in the options of your game.

## Add weapon recoil

`AddLookOffset` moves the view up without returning. Add this method to your `Player`:

```csharp
// Call it when the weapon shoots
public void Recoil() {
    m_cameraController.AddLookOffset(1.5f, Random.Range(-0.5f, 0.5f));   // degrees up, and degrees to the side
}
```

## Add sounds and animations

The controller has no events. You read how the player is in `Update`:

```csharp
// PlayerSteps.cs
using UnityEngine;

public class PlayerSteps : MonoBehaviour {
    [SerializeField] private Player m_player;
    [SerializeField] private AudioSource m_stepSound;
    [SerializeField] private float m_stepDistance = 2f;   // meters between steps

    private float m_walked;

    private void Update() {
        if (!m_player.Movement.IsGrounded || m_player.Movement.IsSliding) return;

        m_walked += m_player.Movement.HorizontalSpeed * Time.deltaTime;
        if (m_walked < m_stepDistance) return;

        m_walked = 0f;
        m_stepSound.Play();
    }
}
```

| Value | What it tells you |
|---|---|
| `IsGrounded` | If it is on the ground |
| `IsCrouching`, `IsSliding` | If it is crouching or sliding |
| `BelowCeiling` | If there is a ceiling that does not let it stand up |
| `HorizontalSpeed` | How fast it moves |
| `AirJumpsLeft`, `DashesLeft` | How many it has left, for example to show them on screen |

## If something does not work

**The player does not jump, or it is always falling.** The layer of the ground is not in **Ground Check Mask**.

**It flies up or shakes.** The player is in a layer of **Ground Check Mask**: it detects itself as ground.

**It starts inside the ground.** The position of `Player` is its feet, not its center.

**The view goes very fast or very slow.** Change **Mouse Sensitivity**. Do not multiply `LookInput` by `Time.deltaTime`.

**It jumps less than what I wrote in Jump Height.** **Use Gravity** is checked in the **Rigidbody**, and there are two gravities at the same time.

**The movement looks jerky.** Choose **Interpolate** in the **Rigidbody**.

**I do not see the mouse in the menus.** The camera controller hides it when it is created. In your menu, use `Cursor.lockState = CursorLockMode.None` and `Cursor.visible = true`, and do not call `Ticks` of the camera while it is open.

## Samples

In the Package Manager, in the **Samples** tab of the package:

- **Player Movement Sample:** a scene with the player ready to play.
- **Interactions Sample:** a door that opens and locks when you look at it and click. It needs the [Interactions](https://github.com/HarryB977/HarryTools/blob/main/Packages/com.harryb97.tools.interactions/README.md) package.

Both use the old Input Manager: in **Project Settings > Player > Active Input Handling**, choose **Both**.

## More

The [reference](REFERENCE.md) explains each setting and each question of the two controllers.
