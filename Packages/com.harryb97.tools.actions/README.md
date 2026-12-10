# Actions

Modular asynchronous actions configurable from the inspector. Depends on `com.harryb97.tools.serializereferences`, `com.harryb97.tools.conditions` and **UniTask** (it must be installed in the project).

## References by ID

The object fields of the actions (`Set Behaviour Enabled`, `Run/Cancel Action Runner`, `Instantiate > Parent`) use the `Self` / `Target` / `Custom` source. In `Custom` you can drag any scene object or retrieve it by its ID, even from an asset or from another scene. For this the project needs `com.harryb97.tools.conditions` 2.0.0-beta.1 and `com.harryb97.tools.scenerefs` 1.0.0-beta.1 in the manifest (plus `serializereferences` 1.0.3 and UniTask), which are resolved from OpenUPM.

## Usage

```csharp
using HarryTools.Actions;
using HarryTools.Conditions;

[SerializeField] private ActionList onOpen;           // Conditions + list of actions

onOpen.Run(this);                                     // Without waiting. Cancelled when the component is destroyed
ActionHandle _handle = onOpen.Run(this, _otherObject); // With 'Target'
_handle.Cancel();

bool _executed = await onOpen.RunAsync(LogicContext.From(this), destroyCancellationToken);
```

Or without code: the **Action Runner** component (*Add Component > HarryTools > Action Runner*), which runs on Awake/Start/OnEnable or from a UnityEvent (`Run`, `RunWithTarget`, `Cancel`).

## Creating an action

```csharp
// Instant
[Serializable, TypeMenu("Puzzles/Reset Puzzle")]
public class ResetPuzzle : InstantAction {
    [SerializeField] private Puzzle puzzle;
    protected override void Execute(LogicContext _context) => puzzle.ResetPuzzle();
}

// With duration: always respect the token
[Serializable, TypeMenu("Dialogues/Play Dialogue")]
public class PlayDialogue : IAction {
    [SerializeField] private Dialogue dialogue;

    public async UniTask Run(LogicContext _context, CancellationToken _token) {
        dialogue.Play();
        try {
            await UniTask.WaitWhile(() => dialogue.IsPlaying, cancellationToken: _token);
        } catch (OperationCanceledException) {
            dialogue.Stop();
            throw;
        }
    }
}
```

## Concepts

- **A single interface**: `IAction.Run(LogicContext, CancellationToken)`. There is no separate interface for cancellable actions.
- **Standard `CancellationToken`**: it is linked to `destroyCancellationToken` and works directly with `UniTask.Delay`, `WaitUntil`, etc.
- **Isolated errors**: if an action throws an exception, it is shown in the console (with the object as context) and the list continues.
- **`ActionHandle`**: each run has its own handle (`Cancel`, `Status`, `Task`, `Finished`), instead of a static dictionary.
- **Events**: `Invoke Unity Event` is just another action, so the event respects order, conditions and cancellation.

## Included

- **Flow**: Wait, Wait Frames, Wait Until (with timeout), If/Else, Sequence, Parallel (All/Any), Repeat, Run In Background, Run/Cancel Action Runner, Stop
- **Events**: Invoke Unity Event, Invoke GameObject Event
- **GameObject**: Set Active, Set Behaviour Enabled, Destroy, Instantiate
- **Transform**: Set Transform, Tween Transform (no tween libraries)
- **Audio**: Play Audio Source, Stop Audio Source, Play Clip At Point
- **Animator**: Set Parameter, Play State
- **Application**: Set Time Scale, Load Scene, Quit
- **Debug**: Log

## Migrating from Processes / Requisites

| Before                                       | Now                                                   |
|----------------------------------------------|-------------------------------------------------------|
| `IProcess` + `ICancellableProcess`           | `IAction` (or `InstantAction`)                        |
| `CanExecute()`                               | Check inside `Run` / `Execute`                        |
| `IRequisite` that checks                     | `ICondition` / `Condition`                            |
| `IRequisite` that waits (`Wait`, etc.)       | Action (`Wait`, `Wait Until`, ...)                    |
| `ProcessCancellationToken` / `RequisiteCancellationToken` | `System.Threading.CancellationToken`    |
| `ProcessesGroup` (requisites + processes + events) | `ActionList` (conditions + actions, with `Invoke Unity Event`) |
| `ProcessesGroup[]` in order                  | One `ActionList` with `If` / `Wait Until` actions     |
| `ProcessesUtils.Stop(groups)`                | `ActionHandle.Cancel()`                               |
| `SequenceInstance` + `Play Sequence`         | `ActionRunner` + `Run Action Runner` (with `Wait` between steps) |
