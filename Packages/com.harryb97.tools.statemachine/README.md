# State Machine

C# state machine with states, conditional transitions and transitions from any state.

## Installation

```sh
openupm add com.harryb97.tools.statemachine
```

## Usage

```csharp
using HarryTools.StateMachineTool;

public class IdleState : BaseState {
    public override void OnEnter() { }
}

public class MoveState : BaseState {
    public override void Ticks() { }        // from Update
    public override void FixedTicks() { }   // from FixedUpdate
    public override void OnExit() { }
}
```

```csharp
private StateMachine stateMachine;

private void Start() {
    IdleState _idle = new();
    MoveState _move = new();

    stateMachine = new StateMachine()
        .AddTransition(_idle, _move, new FuncPredicate(() => IsMoving))
        .AddTransition(_move, _idle, new FuncPredicate(() => !IsMoving))
        .SetState(_idle);

    stateMachine.OnChangeState += _state => Debug.Log(_state.GetType().Name);
}

private void Update() => stateMachine.Ticks();
private void FixedUpdate() => stateMachine.FixedTicks();
```

`AddAnyTransition(_to, _condition)` adds a transition that is checked from any state.

For custom conditions or states, `IPredicate` (`bool Evaluate()`) and `IState` can be implemented directly.

## How it works

- `Ticks()` first checks the transitions from any state and then those of the current state. It applies the first one whose condition is met and then calls `Ticks()` on the current state.
- `FixedTicks()` only calls `FixedTicks()` on the current state; it does not check transitions.
- On a state change: `OnExit()` on the previous state, `OnEnter()` on the new one and the `OnChangeState` event. A transition to the current state does nothing.
- `SetState()` calls `OnEnter()` and the `OnSetState` event, without calling `OnExit()` on the previous state.

## Limitations

- States are identified by their type: there can only be one instance of each state class.
- `SetState()` only accepts states already added with `AddTransition` or `AddAnyTransition`, and it must be called before the first `Ticks()`.
- Transitions are stored in a `HashSet`: if several are met at the same time, the order between them is not guaranteed.

## Sample

**State Machine Sample**, importable from Package Manager > Samples: a `Player` with a `Rigidbody` and the `IdleState` and `MovementState` states. The GameObject is renamed after the current state. It uses the legacy Input Manager.
