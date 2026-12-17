# HarryTools Platformer 2D Controller

Moves the character of a 2D platform game: walk, jump, climb walls, go up ladders and ride on moving platforms.

- Walks on slopes and small steps without getting stuck.
- Comfortable jumps: it also jumps if the player presses a bit early, or a bit late after leaving an edge.
- Double jump, dash, crouch, walls and ladders. Each one is turned on with a checkbox.
- All the values are in the inspector, and you can change them while playing.

## How it works

The package gives you `MovementController`, a component that is not used directly: you write a small script that inherits from it. Your script only answers two questions: **which settings to use** and **what the player is pressing**. The package does the rest.

**What the package does not include:** animations, sounds or a camera. It tells you when the character jumps, lands or dashes, so that you can connect them.

## Installation

You need Unity 6000.0 or later and the [OpenUPM CLI](https://openupm.com/docs/getting-started-cli.html). From your project folder:

```sh
openupm add com.harryb97.tools.platformer2dcontroller
```

This also installs the other packages it depends on. To install it by git URL instead, see the [reference](REFERENCE.md#installing-by-git-url).

If your scripts are inside an assembly definition, add `HarryTools.Platformer2DController` to its references.

The examples of this guide read the keyboard with the **Input System** package of Unity, which new projects already have.

## Getting started

At the end of these steps you will have a character that walks and jumps.

### 1. Write the script

Copy it as it is:

```csharp
// PlayerMovement.cs
using System;
using HarryTools.Platformer2DController;
using UnityEngine;
using UnityEngine.InputSystem;

// The settings that you will see in the inspector. You do not have to write anything inside
[Serializable]
public class PlayerData : ControllerData { }

public class PlayerMovement : MovementController {
    [SerializeField] private PlayerData m_data;

    [Header("Input")]
    [SerializeField] private InputActionReference m_move;
    [SerializeField] private InputActionReference m_jump;
    [SerializeField] private InputActionReference m_dash;

    // Which settings to use
    protected override ControllerData Data => m_data;

    // What the player is pressing
    protected override Vector2 MoveInput => m_move.action.ReadValue<Vector2>();
    protected override bool JumpDownInput => m_jump.action.WasPressedThisFrame();
    protected override bool JumpHeldInput => m_jump.action.IsPressed();
    protected override bool DashDownInput => m_dash.action.WasPressedThisFrame();

    private void Start() {
        m_move.action.Enable();
        m_jump.action.Enable();
        m_dash.action.Enable();

        InitializeController();
    }

    private void Update() => MovementTicks();             // reads the jump and the dash
    private void FixedUpdate() => MovementFixedTicks();   // moves the character
}
```

### 2. Create the character

1. Create an empty object called `Player` and add `PlayerMovement` to it. The physics components are added by themselves.
2. In its **Rigidbody 2D**, open **Constraints** and check **Freeze Rotation Z**. If not, the character falls over.
3. Create a child object with its image. The position of `Player` is **its feet**, so move the child up until the feet of the image are there.
4. In **Input**, drag the actions of your input file. In the one that comes with new projects, `InputSystem_Actions`, they are **Player/Move**, **Player/Jump** and **Player/Sprint**.

You do not have to adjust the colliders: their size comes from **Controller Size**. Write there the **Height** and the **Width** of your character.

### 3. Choose the layers

The character has to know what is ground. It uses the **layers** of Unity, the list at the top right of the inspector of each object:

1. Create a layer called `Player` and put it on your character. It must not be in the same layer as the ground.
2. Create the ground with a **Box Collider 2D**, and leave it in the `Default` layer.
3. In **Collision Layers Mask** of `PlayerMovement`, check that `Default` is in the list. If your ground uses other layers, add them.

Press Play: the character walks and jumps.

## Adjust the movement

| I want it to... | Field |
|---|---|
| Run more | **Base Speed** |
| Start and stop faster | **Acceleration** and **Friction** |
| Jump higher | **Jump Power** |
| Fall faster | **Extra Constant Gravity** |
| Have double jump | **Max Air Jumps**: `1` is double jump, `0` is none |
| Climb higher steps without jumping | **Step Height**, in **Controller Size** |
| Climb steeper slopes | **Max Walkable Slope** |

You can change the values while playing, but write them down: Unity discards them when you exit Play.

## Turn on more abilities

| Ability | What to check | What else it needs |
|---|---|---|
| **Dash** | **Allow Dash** | The player has to be pressing a direction |
| **Crouch** | **Allow Crouching** | **Crouch Height**, in **Controller Size** |
| **Walls** | **Allow Wall Jump** | In **Climb Layer Mask**, choose the layer of the walls that can be climbed. Put that layer on them, and add it also to **Collision Layers Mask** |
| **Ladders** | **Allow Ladders** | In **Ladder Layer Mask**, choose the layer of the ladders. Each ladder has a collider with **Is Trigger** checked |

The character grabs a wall when it falls next to it while the player pushes towards it. Then it can jump from it, or go up and down.

It gets on a ladder just by touching it. Uncheck **Auto Attach To Ladders** if the player has to press up.

## Add animations and sounds

The controller tells you what happens with events:

```csharp
// PlayerEffects.cs
using HarryTools.Platformer2DController;
using UnityEngine;

public class PlayerEffects : MonoBehaviour {
    [SerializeField] private PlayerMovement m_movement;
    [SerializeField] private ParticleSystem m_dust;
    [SerializeField] private AudioSource m_jumpSound;

    private void OnEnable() {
        m_movement.OnJump += OnJump;
        m_movement.OnGroundedChanged += OnGroundedChanged;
    }

    private void OnDisable() {
        m_movement.OnJump -= OnJump;
        m_movement.OnGroundedChanged -= OnGroundedChanged;
    }

    private void OnJump(MovementController.JumpType _type) => m_jumpSound.Play();

    // _fallSpeed: how fast it was falling when it landed
    private void OnGroundedChanged(bool _isOnGround, float _fallSpeed) {
        if (_isOnGround) m_dust.Play();
    }
}
```

| Event | When it happens | What it gives you |
|---|---|---|
| `OnJump` | It jumps | The kind of jump: normal, from the air, from a wall... |
| `OnGroundedChanged` | It lands or leaves the ground | Whether it is on the ground, and the fall speed |
| `OnDashChange` | A dash starts or ends | Whether it is dashing, and the direction |
| `OnWallGrabChanged` | It grabs a wall or lets go | Whether it is grabbed |

For an `Animator`, read `Velocity`, `IsCrouching` and `IsClimbingLadder` in `Update`.

## Move the character from code

```csharp
// SpringBoard.cs
using HarryTools.Platformer2DController;
using UnityEngine;

public class SpringBoard : MonoBehaviour {
    [SerializeField] private float m_force = 30f;

    // It needs a collider with Is Trigger checked, taller than the Step Height of the character
    private void OnTriggerEnter2D(Collider2D _other) {
        if (_other.TryGetComponent(out MovementController _player)) {
            _player.AddFrameForce(Vector2.up * m_force, true);   // true: it loses the speed it had
        }
    }
}
```

| Method | Use it for |
|---|---|
| `AddFrameForce(force, true)` | Push it: springs, hits, explosions |
| `RepositionImmediately(position, true)` | Move it to another place, for example to a checkpoint |
| `TogglePlayer(false)` | Stop it during a cutscene. With `true`, it moves again |

Do not change the `Rigidbody2D` directly: the controller writes its speed in every step.

## Moving platforms

A platform has to tell the character how much it moves. For that it implements `IPhysicsObjectMove`:

```csharp
// MovingPlatform.cs
using HarryTools.Platformer2DController;
using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class MovingPlatform : MonoBehaviour, IPhysicsObjectMove {
    [SerializeField] private Vector2 m_distance = new(4f, 0f);
    [SerializeField] private float m_speed = 1f;

    private Rigidbody2D m_body;
    private Vector2 m_start;
    private Vector2 m_step;
    private float m_time;

    private void Awake() {
        m_body = GetComponent<Rigidbody2D>();
        m_body.bodyType = RigidbodyType2D.Kinematic;
        m_start = m_body.position;
    }

    private void FixedUpdate() {
        m_time += Time.deltaTime;
        Vector2 _next = m_start + m_distance * Mathf.Sin(m_time * m_speed);
        m_step = _next - m_body.position;
        m_body.linearVelocity = m_step / Time.deltaTime;
    }

    public bool RequireGrounding => true;   // it only moves the character that is standing on it
    public bool UsesBounding => false;      // it stops when the character leaves
    public Vector2 FramePositionDelta => m_step;
    public Vector2 FramePosition => m_body.position;
    public Vector2 Velocity => m_body.linearVelocity;
    public Vector2 TakeOffVelocity => m_body.linearVelocity;   // the speed the character keeps when it jumps
}
```

Put it on the same object as the collider, in a layer that counts as ground.

## If something does not work

**The character does not jump, or it is always falling.** The layer of the ground is not in **Collision Layers Mask**, or the character is in one of those layers.

**`Layer ... does not exists`.** **Collision Layers Mask** has a layer that your project does not have. In the inspector it appears as `(missing layer)`: choose another one.

**The character falls over.** Check **Freeze Rotation Z** in the **Rigidbody 2D**.

**The image is half buried.** The position of the object is its feet. Move up the child with the image.

**It does not grab the walls.** Check **Allow Wall Jump**, the layer in **Climb Layer Mask** and that the wall is in that layer. It only grabs them while falling.

**It slips or gets stuck on the walls.** Create a **Physics Material 2D** with **Friction** `0` and drag it to the **Rigidbody 2D**.

**`OnTriggerEnter2D` does not work well in my class.** If you use it in the script that inherits from `MovementController`, write `protected override` and call `base.OnTriggerEnter2D(_other)`.

## Sample

In the Package Manager, in the **Samples** tab of the package, **Player Movement Sample** has a scene with a character and a moving platform. It uses the old Input Manager: in **Project Settings > Player > Active Input Handling**, choose **Both**. It also needs the layers `Player`, `Climbable` and `Ladder` in your project.

## More

The [reference](REFERENCE.md) explains each field, and how to create zones that slow down or speed up the character.
