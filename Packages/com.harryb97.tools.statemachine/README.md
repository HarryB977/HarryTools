# HarryTools State Machine

Organizes the behavior of a character or an object in states (idle, move, attack...), and changes from one to another when the conditions you write are met.

Without it, a character usually ends up with a long `Update` full of `if`. With it, each state is a small class that only knows what it does.

## How it works

There are three pieces:

| Piece | What it is | Example |
|---|---|---|
| **State** | A class that says what to do while it is active | `IdleState`, `MoveState` |
| **Transition** | From which state to which, and when | From idle to move, when there is movement |
| **State machine** | The one that keeps the active state and changes it | One for each character |

Only one state is active at a time. Every frame the machine looks at the conditions, changes state if one is met and runs the active state.

**What the package does not include:** it has no window or components, and it is not related to the Animator. You use it from code.

> To change between menu, gameplay and pause, with scenes to load, use [HarryTools Game Flow](https://github.com/HarryB977/HarryTools/tree/main/Packages/com.harryb97.tools.gameflow).

## Installation

You need Unity 6000.0 or later and the [OpenUPM CLI](https://openupm.com/docs/getting-started-cli.html). From your project folder:

```sh
openupm add com.harryb97.tools.statemachine
```

To install it by git URL instead, see the [repository page](https://github.com/HarryB977/HarryTools#installing-a-package-in-a-project).

If your scripts are inside an assembly definition, add `HarryTools.StateMachine` to its references.

## Getting started

At the end of these steps you will have an object that goes to the place you tell it, and waits when it arrives.

### 1. Write the states

One class per state, which inherits from `BaseState`. They are normal classes: you do not add them to any object. Each one receives the character in its constructor, to be able to move it.

```csharp
// IdleState.cs
using HarryTools.StateMachineTool;
using UnityEngine;

public class IdleState : BaseState {
    public override void OnEnter() {
        Debug.Log("Waiting");
    }
}
```

```csharp
// MoveState.cs
using HarryTools.StateMachineTool;
using UnityEngine;

public class MoveState : BaseState {
    private readonly Character m_character;

    public MoveState(Character _character) {
        m_character = _character;
    }

    public override void OnEnter() {
        Debug.Log("Moving");
    }

    public override void Ticks() {
        m_character.MoveStep();   // every frame while this state is active
    }
}
```

Write only the methods you need:

| Method | When it runs | For |
|---|---|---|
| `OnEnter()` | Once, when the state starts | Play an animation, reset a timer |
| `Ticks()` | Every frame | What you would write in `Update` |
| `FixedTicks()` | With each physics step | What you would write in `FixedUpdate` |
| `OnExit()` | Once, when the state ends | Undo what `OnEnter` did |

### 2. Create the machine in the character

```csharp
// Character.cs
using HarryTools.StateMachineTool;
using UnityEngine;

public class Character : MonoBehaviour {
    [SerializeField] private float m_speed = 3f;

    private StateMachine m_machine;

    // Where it has to go. Other scripts change it
    public Vector3 Destination { get; set; }

    private bool HasArrived => transform.position == Destination;

    private void Start() {
        Destination = transform.position;

        IdleState _idle = new();
        MoveState _move = new(this);

        m_machine = new StateMachine()
            .AddTransition(_idle, _move, new FuncPredicate(() => !HasArrived))
            .AddTransition(_move, _idle, new FuncPredicate(() => HasArrived))
            .SetState(_idle);   // the first state. Always at the end
    }

    private void Update() {
        m_machine.Ticks();
    }

    private void FixedUpdate() {
        m_machine.FixedTicks();
    }

    public void MoveStep() {
        transform.position = Vector3.MoveTowards(transform.position, Destination, m_speed * Time.deltaTime);
    }
}
```

`AddTransition` reads like a sentence: from `_idle`, go to `_move`, when it has not arrived. The condition goes inside `new FuncPredicate(() => ...)`, and can be anything that gives `true` or `false`.

`Update` and `FixedUpdate` are required: the machine does nothing on its own.

### 3. Try it

```csharp
// MoveButton.cs
using UnityEngine;

public class MoveButton : MonoBehaviour {
    [SerializeField] private Character m_character;

    // Connect it to a button
    public void MoveForward() {
        m_character.Destination += Vector3.forward * 3f;
    }
}
```

Add `Character` to a cube and connect `MoveForward` to a UI button. The console shows `Waiting`, then `Moving` when you press the button, and `Waiting` again when the cube arrives.

## Go to a state from any other

Some changes can happen at any moment, like being hit. Instead of writing a transition from each state, write one:

```csharp
// In Character.cs, where you create the machine
.AddAnyTransition(_hurt, new FuncPredicate(() => m_isHurt))
```

`_hurt` is another state of yours and `m_isHurt` a `bool` of the character. While the condition is `true`, the machine goes to that state from any other and stays there. When the reaction ends, set `m_isHurt` to `false`, and leave with a normal transition: `.AddTransition(_hurt, _idle, new FuncPredicate(() => !m_isHurt))`.

When several conditions are met in the same frame, only one is used: first those of `AddAnyTransition`, then those of the active state, in the order you added them.

## Know when it changes

`OnChangeState` gives you the new state every time there is a change. It is useful for what is not part of the states, like a sound or a text on the screen while you test:

```csharp
// In Character.cs, at the end of Start
m_machine.OnChangeState += ShowState;
```

```csharp
// In Character.cs
private void ShowState(IState _state) {
    name = "Character (" + _state.GetType().Name + ")";   // Character (MoveState)
}
```

It is not raised for the first state, the one of `SetState`. For that one there is `OnSetState`, but you have to subscribe before calling `SetState`.

You do not need to unsubscribe here, because the machine belongs to the character and disappears with it.

## Write a condition as a class

When the same condition is used in several characters, or needs its own data, write it as a class instead of a `FuncPredicate`:

```csharp
// IsNear.cs
using HarryTools.StateMachineTool;
using UnityEngine;

public class IsNear : IPredicate {
    private readonly Transform m_a;
    private readonly Transform m_b;
    private readonly float m_distance;

    public IsNear(Transform _a, Transform _b, float _distance) {
        m_a = _a;
        m_b = _b;
        m_distance = _distance;
    }

    public bool Evaluate() {
        return Vector3.Distance(m_a.position, m_b.position) < m_distance;
    }
}
```

You use it in the same place: `.AddTransition(_idle, _attack, new IsNear(transform, m_target, 2f))`.

## Good to know

- **One state per class.** You cannot have two `MoveState` objects in the same machine: the second one is ignored. Use two classes.
- **When it changes**, the order is `OnExit` of the old state, `OnEnter` of the new one, `OnChangeState` and the `Ticks` of the new one, all in the same frame.
- **`SetState` is for the first state.** If you call it later it also changes the state, but without calling the `OnExit` of the previous one. For a change decided by your code, use a transition with a `bool`.

## If something does not work

**`NullReferenceException` in `Ticks`.** `SetState` is missing: the machine does not have a first state.

**`KeyNotFoundException` in `SetState`.** That state does not appear in any transition. Add its transitions before calling `SetState`.

**It never changes state.** Check that `Update` calls `m_machine.Ticks()`, and that the condition is really met.

**It changes back and forth all the time.** The conditions of two states are met at the same time. They have to be opposite, like `HasArrived` and `!HasArrived`.

## Sample

In **Package Manager > HarryTools State Machine > Samples**, import **State Machine Sample**. Add its `Player` component to an object with a `Rigidbody` and move it with the arrow keys: the name of the object shows the active state. It reads the keys with the old Input Manager, so **Active Input Handling** in **Project Settings > Player** has to be **Both** or **Input Manager (Old)**.
