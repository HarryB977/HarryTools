# HarryTools Platformer 3D Controller

Moves the character of a 3D platform game with physics: run, jump, climb steps, push boxes and ride on moving platforms.

- It goes up steps and over small obstacles smoothly, without getting stuck.
- It leans when it runs and turns by itself to where it moves.
- Comfortable jumps: it also jumps if the player presses a bit early, or a bit late after leaving an edge.
- Moving platforms with only one component.

## How it works

The character **floats**: a spring keeps its body at a certain height above the ground, and that is why small steps do not matter. Another spring keeps it standing.

You write a small script that answers some questions: what the player is pressing, where the camera looks and which settings to use. The package does the rest.

**What the package does not include:** a camera, animations or sounds. The sample has a simple camera that you can copy.

## Installation

You need Unity 6000.0 or later and the [OpenUPM CLI](https://openupm.com/docs/getting-started-cli.html). From your project folder:

```sh
openupm add com.harryb97.tools.platformer3dcontroller
```

To install it by git URL instead, see the [reference](REFERENCE.md#installing-by-git-url).

If your scripts are inside an assembly definition, add `HarryTools.Platformer3DController` to its references.

The examples of this guide read the keyboard with the **Input System** package of Unity, which new projects already have.

## Getting started

At the end of these steps you will have a character that runs and jumps.

### 1. Write the script

Copy it as it is. The second half only passes your variables to the controller:

```csharp
// Player.cs
using HarryTools.Platformer3DController;
using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody))]
public class Player : MonoBehaviour, IMovementHandler {
    [SerializeField] private MovementController.Data m_settings;
    [SerializeField] private Transform m_camera;

    [Header("Input")]
    [SerializeField] private InputActionReference m_move;
    [SerializeField] private InputActionReference m_jump;
    [SerializeField] private InputActionReference m_sprint;

    private Rigidbody m_body;
    private float m_lastJumpTime = float.NegativeInfinity;   // the player has not pressed jump yet

    public MovementController Movement { get; private set; }

    private void Awake() {
        m_body = GetComponent<Rigidbody>();
        Movement = new MovementController(this);

        m_move.action.Enable();
        m_jump.action.Enable();
        m_sprint.action.Enable();
    }

    private void Update() {
        if (m_jump.action.WasPressedThisFrame()) m_lastJumpTime = Time.time;
    }

    private void FixedUpdate() => Movement.Ticks(Time.fixedDeltaTime);   // moves the character

    // What the controller asks
    public Vector2 MovementInput => m_move.action.ReadValue<Vector2>();
    public bool SprintHeld => m_sprint.action.IsPressed();
    public float LastJumpPressTime => m_lastJumpTime;
    public Transform Orientation => m_camera;
    public Rigidbody Rigidbody => m_body;
    public MovementController.Data Data => m_settings;
}
```

### 2. Create the character

1. Create a **3D Object > Capsule**, call it `Player` and place it 1 meter above the ground.
2. In its **Capsule Collider**, change **Height** to `1.2`. That way there is a gap below for the steps.
3. Add the `Player` script. Unity adds the **Rigidbody** by itself.
4. In the **Rigidbody**, choose **Interpolate** in **Interpolate**, so that the movement looks smooth. Do not freeze the rotation: the controller needs it.
5. Drag the camera to **Camera**. "Forward" is always where the camera looks.
6. In **Input**, drag the actions of your input file. In the one that comes with new projects, `InputSystem_Actions`, they are **Player/Move**, **Player/Jump** and **Player/Sprint**.

Press Play: the character runs and jumps. The ground only needs a collider.

## Adjust the movement

They are all in **Settings**, and you can change them while playing:

| I want it to... | Field |
|---|---|
| Run more | **Speed**, and **Sprint Speed** when sprinting |
| Start and stop faster | **Acceleration** and **Max Acceleration** |
| Jump higher | **Jump Height**, in meters |
| Fall faster | **Fall Gravity Multiplier** |
| Turn less in the air | **Air Control**, from `0` to `1` |
| Lean less when running | **Lean** |
| Climb steeper slopes | **Max Ground Angle** |
| Float higher | **Ride Height**. **Ground Check Distance** has to be always greater |

Write down the values that you like: Unity discards them when you exit Play.

By default everything with a collider is ground. To leave something out, change **Ground Check Mask**.

## Add animations and sounds

The controller tells you when it jumps and when it lands:

```csharp
// PlayerEffects.cs
using UnityEngine;

public class PlayerEffects : MonoBehaviour {
    [SerializeField] private Player m_player;
    [SerializeField] private AudioSource m_jumpSound;
    [SerializeField] private ParticleSystem m_dust;

    private void Start() {
        m_player.Movement.OnJump += OnJump;
        m_player.Movement.OnGrounded += OnGrounded;
    }

    private void OnDestroy() {
        m_player.Movement.OnJump -= OnJump;
        m_player.Movement.OnGrounded -= OnGrounded;
    }

    private void OnJump() => m_jumpSound.Play();
    private void OnGrounded() => m_dust.Play();
}
```

Here you subscribe in `Start` and not in `OnEnable`, because `Movement` is created in the `Awake` of the player.

There is also `OnUngrounded`, when it leaves the ground. For an `Animator`, read these values in `Update`:

| Value | What it tells you |
|---|---|
| `Movement.HorizontalSpeed` | How fast it runs |
| `Movement.IsGrounded` | If it is on the ground |
| `Movement.IsJumping` | If it is in a jump |
| `Movement.IsSprinting` | If it is sprinting |

## Moving platforms

Press **Add Component > Moving Platform** on the object that moves. There is nothing else to do: the character moves and turns with it, whether you move it with an animation or with a script.

When it jumps, it keeps the speed of the platform. To avoid it, uncheck **Inherit Platform Velocity**.

## Draw a shadow on the ground

In a platform game it helps a lot to see where you are going to land. `GroundCheck` looks for the ground below a point:

```csharp
// BlobShadow.cs
using HarryTools.Platformer3DController;
using UnityEngine;

public class BlobShadow : MonoBehaviour {
    [SerializeField] private Rigidbody m_player;
    [SerializeField] private float m_maxDistance = 12f;

    private readonly GroundCheck m_ground = new();

    private void LateUpdate() {
        // From the player, downwards, with a radius of 0.25 and against all the layers. It ignores the player
        if (m_ground.Check(m_player.position, Vector3.down, 0.25f, m_maxDistance, ~0, m_player)) {
            transform.position = m_ground.Point + Vector3.up * 0.02f;
        }
    }
}
```

Put it on an object with the image of the shadow, outside the player.

## If something does not work

**The character falls over or rolls.** The call to `Movement.Ticks` is missing in `FixedUpdate`, or it is not touching the ground at the start.

**It does not jump.** **Ground Check Distance** has to be greater than **Ride Height**. Check also that the layer of the ground is in **Ground Check Mask**.

**It gets stuck on the steps.** The collider reaches the ground. Make it shorter, or increase **Ride Height**.

**It moves in the wrong direction.** **Camera** is empty or has another object.

**The movement looks jerky.** Choose **Interpolate** in the **Rigidbody**.

**It pushes the objects it stands on.** It is on purpose. Uncheck **Push Ground Rigidbodies**.

## Sample

In the Package Manager, in the **Samples** tab of the package, **Player Movement Sample** has a scene with steps, ramps, platforms, an elevator and boxes. It also has a camera that turns around the player, the shadow, dust particles and a squash effect, ready to copy. It works with URP.

## More

The [reference](REFERENCE.md) explains each setting and the options of `GroundCheck`.
