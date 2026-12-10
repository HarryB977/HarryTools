# HarryTools Game Flow

Game states with transitions that run phased loads and publish their progress. The package has two layers that can be used separately:

- **Load layer:** `LoadOperation` runs phases of tasks with overall progress, per-system progress, per-task progress and text keys. It knows nothing about states or screens.
- **Flow layer:** `GameFlow` keeps a stack of states and runs each change as a transition, which is a `LoadOperation` built from a definition.

The package does not include loading screens: it publishes the load state and the UI reads it.

> **Beta:** the API may still change before 1.0.0.

## Installation

Install the package from [OpenUPM](https://openupm.com/packages/com.harryb97.tools.gameflow/). The CLI also adds UniTask and the `com.harryb97.*` packages it depends on:

```sh
openupm add com.harryb97.tools.gameflow@1.0.0-beta.1
```

To install it by git URL you also have to add its dependencies, because Unity does not resolve them in that case. UniTask (`com.cysharp.unitask`) is installed from OpenUPM:

```json
"com.harryb97.tools.gameflow": "https://github.com/HarryB977/HarryTools.git?path=/Packages/com.harryb97.tools.gameflow#gameflow/1.0.0-beta.1",
"com.harryb97.tools.logger": "https://github.com/HarryB977/HarryTools.git?path=/Packages/com.harryb97.tools.logger#logger/1.0.3",
"com.harryb97.tools.domainreload": "https://github.com/HarryB977/HarryTools.git?path=/Packages/com.harryb97.tools.domainreload#domainreload/1.0.3",
"com.cysharp.unitask": "2.5.10"
```

Requires Unity 6000.0 or later. `com.harryb97.tools.gameloop` is optional (see [Integration with gameloop](#integration-with-gameloop)).

All code is in the `HarryTools.GameFlow` namespace.

## Load layer

### Tasks

A task is an `ILoadTask`: an `Id` unique within the operation, the name of the system it belongs to (`SystemId`), its `Weight` (non-negative) and a `Run(ILoadContext, CancellationToken)` method. `LoadTask` builds tasks from delegates:

```csharp
using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using HarryTools.GameFlow;

LoadTask _a = LoadTask.Create("a", "SystemA", async (_context, _token) => {
    _context.SetTextKey("key.a");
    for (int _i = 1; _i <= 10; _i++) {
        await UniTask.Yield(_token);
        _context.Report(_i / 10f);
    }
}, _weight: 2f);
LoadTask _c = LoadTask.Create("c", "SystemA", (_context, _token) => UniTask.CompletedTask);

// Variant with IProgress<float> (and optionally IProgress<string> for text keys)
LoadTask _b = LoadTask.FromProgress("b", "SystemB", async (_progress, _token) => {
    await UniTask.Yield(_token);
    _progress.Report(1f);
});
```

`ILoadContext.Report` and `ILoadContext.SetTextKey` can be called from any thread. A task's progress is clamped to [0,1], ignores `NaN` and never decreases; a task that finishes without error counts as 1 even if it never reported anything. The optional `_textKey` parameter of `LoadTask` sets the text key when the task starts.

A task must stop and throw `OperationCanceledException` when its token is cancelled. An `OperationCanceledException` thrown by a task when nothing has been cancelled counts as a failure of that task.

### Phases and operation

An operation runs its `LoadPhase`s one after another; the tasks of the same phase run in parallel. If a task id is repeated, `new LoadOperation(...)` throws `ArgumentException`.

```csharp
LoadOperation _operation = new LoadOperation(new[] {
    new LoadPhase("First", _a, _b),
    new LoadPhase("Second", _c)
}, new LoadOptions { WaitForContinue = true });

float _total = _operation.Progress;                    // [0,1], monotonic
float _system = _operation.GetSystemProgress("SystemA"); // 0 if the system has no tasks
bool _known = _operation.TryGetTaskProgress("a", out float _taskProgress);
string _key = _operation.CurrentTextKey;               // last key set by any task
string _taskKey = _operation.GetTaskTextKey("a");

LoadStatus _status = await _operation.RunAsync();
```

`RunAsync` can only be called once. States: `NotStarted`, `Running`, `WaitingForContinue`, `Completed`, `Failed` and `Cancelled`. `PhaseIndex` and `PhaseName` give the current phase.

Events: `Started`, `PhaseStarted(index, name)`, `PhaseCompleted(index, name)`, `TextKeyChanged(taskId, key)`, `WaitingForContinue`, `Completed` and `Failed(LoadFailure)`. **They are always raised on the main thread.** Exceptions from subscribers are logged and do not change the result of the operation.

### Deferred phases

`LoadPhase.Deferred(name, resolver, reservedWeight)` decides its tasks when the operation reaches the phase. Until it is resolved it takes up `reservedWeight` (1 by default) in the overall bar; once resolved, its tasks share that weight according to their own `Weight`. If it resolves 0 tasks it counts as complete. If the resolver throws an exception or returns a repeated id (also with respect to other phases), the operation fails with a null `LoadFailure.TaskId`.

### Progress

- The weight of a fixed phase is the sum of its tasks' weights; the weight of a deferred phase is its `reservedWeight` until it is resolved.
- Overall progress is `Σ(phase weight · phase progress) / Σ phase weight`, and it never decreases: the highest value reached is kept.
- If the total weight is 0, progress is 0 until completion and 1 on completion.
- `GetSystemProgress` weights only that system's tasks by `Weight`.

### Text keys

Tasks publish keys (not texts): `CurrentTextKey` returns the last one set and `GetTaskTextKey` the one of a task. Translation or formatting is done by whoever reads the key.

### Waiting to continue

With `LoadOptions.WaitForContinue` the operation stays in `WaitingForContinue` after the last phase and does not complete until `Continue()` is called. The wait does not depend on time (it works with `Time.timeScale = 0`). `Continue()` does nothing in any other state.

### Failures and retry

A failure never throws: `RunAsync` returns `LoadStatus.Failed` and `Failure` (`LoadFailure`) carries `TaskId`, `PhaseIndex`, `PhaseName` and `Exception`. On the first failure in a phase, the sibling tasks are cancelled.

`RetryAsync()` (only valid in `Failed`) goes back to the failed phase and runs only the tasks that had not finished (or the resolution of the deferred phase); the remaining phases follow. `PhaseStarted` is raised again for the retried phase. It must be called once `RunAsync` (or the `Failed` event) has finished returning, not from inside a `Failed` handler: in that case `RunAsync` would return `Failed` even though `Status` has already changed.

## Flow layer

### States

A state inherits from `GameState`. A single instance per type is registered and reused, so it keeps its data between visits.

```csharp
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using HarryTools.GameFlow;

public class StateA : GameState {
    public override StateMode Mode => StateMode.Replace;

    protected override void OnEnter(object _payload) { }
    protected override IEnumerable<ILoadTask> GetExitTasks() => new ILoadTask[] { LoadTask.Create("exit", "SystemA", (_context, _token) => UniTask.CompletedTask) };
    protected override void OnExit() { }
}

public class OverlayState : GameState {
    public override StateMode Mode => StateMode.Stack;
    public override IReadOnlyList<string> LoopsPausedWhileCovered => new[] { "LoopName" };

    protected override void OnCovered() { }
    protected override void OnUncovered() { }
}
```

- `StateMode.Replace`: replaces the whole stack.
- `StateMode.Stack`: enters on top of the current state, which becomes covered but stays on the stack. Only states in this mode can be closed, and pushing one when the stack is empty or when it is already on the stack is ignored.
- `OnEnter(payload)` is called at the end of the transition that enters the state. `OnExit` when its exit phase finishes. `OnCovered` when another state is pushed on top and `OnUncovered` when the one on top is closed.
- `GetExitTasks()` provides the tasks of the state's exit phase.

### Registration and requests

```csharp
using HarryTools.GameFlow;

GameFlow _flow = new GameFlow();
_flow.Register(new StateA());
_flow.Register(new OverlayState());

TransitionOutcome _outcome = await _flow.GoTo<StateA>(_payload);
await _flow.GoTo<OverlayState>();
await _flow.Close();
```

`Stack` is the stack from bottom to top (read-only), `Top` the state on top, `IsTransitioning` tells whether a transition is in progress and `Current` is the transition in progress or the last one that failed. `GetState<T>()` returns the registered state. Registering the same type twice throws `ArgumentException`.

`GoTo`, `Close` and `Retry` return a `TransitionOutcome`: `Completed`, `Failed`, `Ignored` (the request is rejected, nothing changes and a warning is logged) or `Cancelled`. A request made during a transition, including one that is waiting to continue, is ignored. `GameFlow.Continue()` releases a waiting transition.

The flow owns `Transition.Operation`: it can be read (state, progress, text keys), but to retry or continue you have to use `GameFlow.Retry()` and `GameFlow.Continue()`, not the operation's `RunAsync`, `RetryAsync` or `Continue`. If the operation is driven from outside, the flow does not find out and `Retry()` is ignored.

### Transition definitions

A definition receives a `TransitionRequest` (`Kind`, `From`, `To`, `Closing`, `Payload`) and returns a `TransitionPlan` with the screen key, the phases, `WaitForContinue` and `DetectSceneTasks`:

```csharp
// _a, _b and _c are the tasks created in the tasks section
_flow.DefineEnter<StateB>(_request => new TransitionPlan {
    ScreenKey = "screen.a",
    WaitForContinue = true,
    Phases = { new LoadPhase("Load", _a, _b) }
});

// With a specific source and destination it takes priority over the definition into StateB from any source
_flow.DefineEnter<StateA, StateB>(_request => new TransitionPlan { ScreenKey = "screen.b" });
_flow.DefineClose<OverlayState>(_request => new TransitionPlan());
```

Resolution: first the exact definition (source, destination), then the one from any source to the destination; a close uses the definition of the state being closed. Without a definition, the transition still runs (with the exit phases) and with a null `ScreenKey`. What to do with a null `ScreenKey` is up to the project's own screen, which is what reads it.

Payloads are `object` and are delivered both in `TransitionRequest.Payload` and in `OnEnter`.

### Transition order

1. `TransitionStarted` (not raised if building the transition fails: that failure arrives directly as `TransitionFailed`).
2. Exit phases, from top to bottom, one per exiting state, named `Exit/<StateType>` and with the tasks from `GetExitTasks()`. When each one finishes, `OnExit` is called and the state leaves the stack.
3. The plan's declared phases, in order.
4. The detection phase (`Detect`), if the plan has `DetectSceneTasks`.
5. The wait to continue, if the plan has `WaitForContinue`.
6. The stack change: `OnCovered` of the covered state when pushing, then `OnEnter` or `OnUncovered`.
7. `TransitionCompleted`.

If a phase fails, `TransitionFailed(transition, failure)` is raised and the request returns `Failed`. `Retry()` re-runs only the unfinished tasks and continues the transition without raising another `TransitionStarted`. If what failed was building the transition (the definition threw an exception, the plan is not valid, for instance with repeated task ids, or `GetExitTasks()` of an exiting state threw an exception), `TransitionFailed` is raised without a prior `TransitionStarted`, and the event's `LoadFailure` has a null `TaskId` and a `PhaseIndex` of -1. In that case `Current.Operation` is an operation that never ran (`Status` in `NotStarted` and a null `Failure`): the failure details are only in the event argument. `Retry()` builds the plan again, with a new `TransitionStarted`. `Retry()` is ignored if there is no failed transition.

### Stack after a failure

States that had already exited (`OnExit` called) do not come back: a failed `Replace` can leave the stack empty. A failure before any state exits leaves it intact. `Current` keeps the failed transition until another request starts a new transition (a `Retry()` that continues the same transition keeps it); an ignored request does not change it.

If a `Close` fails after its exit phase, the state left on top of the stack stays covered: it does not receive `OnUncovered` and its loops stay paused until a later transition.

### Events, threads and exceptions

`GameFlow` events (`TransitionStarted`, `TransitionFailed`, `TransitionCompleted`) and state methods are always called on the main thread. `GoTo`, `Close` and `Retry` can be called from any thread; `Continue()` and `Dispose()` only from the main thread. Exceptions from event subscribers and from `OnEnter`, `OnExit`, `OnCovered` and `OnUncovered` are logged and do not change the result of the transition.

An exception from `GetExitTasks()` is not handled that way: it happens while the transition is being built and makes it fail just like a definition that throws (`Failed`, null `TaskId`, `PhaseIndex` -1; `Retry()` builds it again).

### Requests from callbacks

- From `OnEnter`, `OnUncovered` and from `TransitionCompleted` and `TransitionFailed` handlers: the request is queued and starts once the current transition has finished notifying, that is, after all `TransitionCompleted` or `TransitionFailed` subscribers have returned, not when `OnEnter` or `OnUncovered` finishes. Only one fits; any extra request is ignored.
- From `OnExit` and `OnCovered`: ignored.
- During a transition: ignored.

### Detecting tasks in scenes

With `DetectSceneTasks`, the transition adds a deferred `Detect` phase at the end (reserved weight 1) that queries the `ILoadTaskProvider`s of the scenes loaded since the transition started. Only scenes that raise `SceneManager.sceneLoaded` during the transition (also during a `Retry`) count, and only components on active objects. Scenes loaded before are not checked. If a provider throws an exception or returns `null`, the phase fails; the retry resolves it again with the same scenes.

```csharp
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using HarryTools.GameFlow;
using UnityEngine;

public class SceneSetup : MonoBehaviour, ILoadTaskProvider {
    public IEnumerable<ILoadTask> GetLoadTasks() {
        yield return LoadTask.Create("setup", "SystemA", (_context, _token) => UniTask.CompletedTask);
    }
}
```

## Providing loads without depending on the package

A system can offer loads without referencing `gameflow`: it only needs to expose a method that takes `IProgress<float>` and, optionally, `IProgress<string>` for text keys, plus a `CancellationToken`. The orchestrating code adapts it with `LoadTask.FromProgress`:

```csharp
using System;
using System.Threading;
using Cysharp.Threading.Tasks;

// In the system (no reference to gameflow)
public async UniTask Initialize(IProgress<float> _progress, IProgress<string> _textKey, CancellationToken _token) {
    _textKey.Report("key.system");
    await UniTask.Yield(_token);
    _progress.Report(1f);
}

// In the code that uses gameflow, with an instance _system of the system
LoadTask _task = LoadTask.FromProgress("systemA", "SystemA", (_progress, _textKey, _token) => _system.Initialize(_progress, _textKey, _token));
```

To support `gameflow` only when it is installed, the system's asmdef adds a `versionDefines` entry and the code is guarded with the constant:

```json
"versionDefines": [
    { "name": "com.harryb97.tools.gameflow", "expression": "", "define": "MYSYSTEM_GAMEFLOW" }
]
```

```csharp
#if MYSYSTEM_GAMEFLOW
public class SystemLoadTask : HarryTools.GameFlow.ILoadTask {
    public string Id => "system";
    public string SystemId => "SystemA";
    public float Weight => 1f;
    public UniTask Run(HarryTools.GameFlow.ILoadContext _context, CancellationToken _token) => UniTask.CompletedTask;
}
#endif
```

If the system's asmdef references the `gameflow` asmdef by GUID, Unity ignores that reference while the package is not installed, and the code guarded by the constant is not compiled. It is the same mechanism `gameflow` uses with `gameloop`.

## Integration with gameloop

`com.harryb97.tools.gameloop` is optional and is not declared as a dependency. The code that uses it is only compiled when version 1.1.0 or later is installed (`versionDefines` defines `HARRYTOOLS_GAMEFLOW_GAMELOOP`); with an earlier version the integration is disabled. The package compiles and works without it.

With it, `GameState.LoopsPausedWhileCovered` lists the names of the loops that are paused while the state is covered by another:

- When covered (`OnCovered`), only the loops that were running are paused. A loop that does not exist is ignored without a warning.
- When uncovered (`OnUncovered`), when the covered state leaves the stack or when the flow is disposed (`Dispose`), only the loops the flow itself paused are resumed. A loop that was already paused before stays paused.

## Limitations

- The `GameFlow` class shares its name with the `HarryTools.GameFlow` namespace. From code inside another `HarryTools.*` namespace, `GameFlow` resolves to the namespace and the class has to be qualified (`HarryTools.GameFlow.GameFlow`). An alias only works if it is declared inside the namespace block, because one declared at the top of the file is looked up after the namespace has been found:

```csharp
namespace HarryTools.Other {
    using Flow = HarryTools.GameFlow.GameFlow;

    public class Example {
        private readonly Flow m_flow = new Flow();
    }
}
```

  Outside the `HarryTools.*` namespaces, `using HarryTools.GameFlow;` is enough.
- `GameFlow` is not a singleton and is not created on its own: the project creates and keeps its instance. `Dispose()` cancels the active transition and any later request is ignored.
- States are registered by type, one instance per type.
- There is no cancellation of a specific transition: only `Dispose()` of the flow.
- No component of the package uses `Time.*` or time-based waits: tasks that wait for time do so on their own.
- `LoadOperation` and `GameFlow` events are raised on the main thread; `LoadOperation.Progress`, `GetSystemProgress` and the other reads can be done from any thread.
