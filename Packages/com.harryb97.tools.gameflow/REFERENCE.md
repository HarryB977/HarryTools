# HarryTools Game Flow: reference

Every rule and detail of the package. To learn how to use it, start with the [guide](README.md).

- [Installing by git URL](#installing-by-git-url)
- [States](#states)
- [What a state loads](#what-a-state-loads)
- [Tasks](#tasks)
- [Detecting tasks in scenes](#detecting-tasks-in-scenes)
- [Definitions](#definitions)
- [Requests](#requests)
- [Order of a transition](#order-of-a-transition)
- [Events](#events)
- [Failures and retry](#failures-and-retry)
- [Progress](#progress)
- [Text keys](#text-keys)
- [Loading without states](#loading-without-states)
- [Offering loads without depending on the package](#offering-loads-without-depending-on-the-package)
- [Integration with gameloop](#integration-with-gameloop)
- [Limitations](#limitations)

All code is in the `HarryTools.GameFlow` namespace.

## Installing by git URL

Unity does not resolve the dependencies of a package installed by git URL, so they have to be added too. UniTask (`com.cysharp.unitask`) is installed from OpenUPM:

```json
"com.harryb97.tools.gameflow": "https://github.com/HarryB977/HarryTools.git?path=/Packages/com.harryb97.tools.gameflow#gameflow/1.0.0-beta.2",
"com.harryb97.tools.logger": "https://github.com/HarryB977/HarryTools.git?path=/Packages/com.harryb97.tools.logger#logger/1.0.3",
"com.harryb97.tools.domainreload": "https://github.com/HarryB977/HarryTools.git?path=/Packages/com.harryb97.tools.domainreload#domainreload/1.0.3",
"com.cysharp.unitask": "2.5.10"
```

Requires Unity 6000.0 or later. `com.harryb97.tools.gameloop` is optional (see [Integration with gameloop](#integration-with-gameloop)).

## States

A state inherits from `GameState`. One instance per type is registered and reused, so it keeps its data between visits. The flow keeps the active states in a stack: `Stack` goes from bottom to top and `Top` is the last one.

| Member | Meaning |
|---|---|
| `Mode` | `StateMode.Replace`: the whole stack leaves and this state is the only one. `StateMode.Stack`: it enters on top, and the state below becomes covered but stays on the stack. |
| `OnLoad(LoadPlan)` | Fills the plan with what has to load before entering. It is called while the transition is being built, before any work runs. |
| `OnEnter(object)` | Everything has loaded and the state is on top. Receives the payload. |
| `OnUnload(LoadSteps)` | Fills the list with the work to finish before leaving. Like `OnLoad`, it is called while the transition is being built. |
| `OnExit()` | The work of `OnUnload` has finished and the state leaves the stack. |
| `OnCovered()` | Another state is entering on top. |
| `OnUncovered()` | The state on top was closed. |
| `LoopsPausedWhileCovered` | See [Integration with gameloop](#integration-with-gameloop). |

Only `Mode` is required.

## What a state loads

`LoadSteps` is an ordered list. Each call adds one step, which is a `LoadPhase`. A step starts when the previous one has finished, and everything inside one step runs at the same time. The calls can be chained.

| Member | Meaning |
|---|---|
| `LoadScene(name, mode)` | A step that loads a scene. The mode is `LoadSceneMode.Single` by default; `Additive` keeps the scenes that are already loaded. |
| `Then(methods)` | A step with one or more methods of the form `UniTask Method(ILoadContext)`. |
| `Then(tasks)` | A step with one or more `ILoadTask`. |
| `Phases` | The list itself, to add a `LoadPhase` directly: with a name, or deferred. |

The package does not unload scenes: with additive scenes, the project adds its own step that unloads them.

`LoadPlan` is the `LoadSteps` that `OnLoad` receives, and adds:

| Member | Meaning |
|---|---|
| `Request` | The request the plan is for: `Kind`, `From`, `To`, `Closing` and `Payload`. |
| `Payload` | Shortcut for `Request.Payload`. |
| `WaitForContinue` | Holds the transition when everything has loaded, until `GameFlow.Continue()`. The wait does not depend on time (it works with `Time.timeScale = 0`). |
| `DetectSceneTasks` | See [Detecting tasks in scenes](#detecting-tasks-in-scenes). |
| `ShowLoading` | Whether the loading events are raised. Null, the default, means yes if the plan has any task, any deferred phase or `DetectSceneTasks`. The work of `OnUnload` alone does not count. |

### Deferred phases

`LoadPhase.Deferred(name, resolver, reservedWeight)` decides its tasks when the loading reaches it. Until then it takes up `reservedWeight` (1 by default) in the overall progress; afterwards its tasks share that weight. A resolver that returns no tasks counts as complete. If it throws, returns `null` or returns an id that is already in use, the loading fails.

## Tasks

A task is one piece of work. `Then(method)` creates one for each method, and `LoadTask` creates them with more options:

| Method | What the task does |
|---|---|
| `LoadTask.Create(method, ...)` | Runs a method `UniTask Method(ILoadContext)`. |
| `LoadTask.Scene(name, mode, ...)` | Loads a scene. It fails if the scene is not in the scene list of the build profile. |

Both take the same optional parameters:

| Parameter | What it is for |
|---|---|
| `_id` | A name to ask for the progress or the text key of this task. It cannot be repeated inside one loading. |
| `_system` | The name of a group, to ask for the progress of the whole group. |
| `_weight` | How much the task counts in the progress compared with the others. 1 by default, never negative. |
| `_textKey` | Text key published when the task starts. |

```csharp
_plan.Then(
    LoadTask.Create(MethodA, _system: "GroupA", _weight: 3f),
    LoadTask.Create(MethodB, _system: "GroupB", _textKey: "key.b"));
```

### ILoadContext

What every task receives:

| Member | Meaning |
|---|---|
| `Report(float)` | Progress of the task. It is clamped to [0,1], ignores `NaN` and never decreases. A task that finishes without error counts as 1 even if it never reported. |
| `SetTextKey(string)` | Publishes the text key of what the task is doing. |
| `Token` | Cancelled when the loading stops. The task has to stop with it. |

Every member can be used from any thread. `ILoadContext` is an `IProgress<float>`, so it can be passed to any method that takes one.

An `OperationCanceledException` thrown by a task when nothing has been cancelled counts as a failure of that task.

### Your own task type

`ILoadTask` can be implemented directly: `Id` and `SystemId` (both can be null), `Weight` and `Run(ILoadContext, CancellationToken)`. The token is the same as `ILoadContext.Token`.

## Detecting tasks in scenes

With `LoadPlan.DetectSceneTasks`, one last phase (`Detect`, deferred, with a reserved weight of 1) asks the `ILoadTaskProvider` components for their tasks and runs all of them at the same time.

- Only scenes loaded since the transition started count, also during a `Retry()`. Scenes loaded before are not checked.
- Only components on active objects count.
- If a provider throws or returns `null`, the phase fails. The retry asks again in the same scenes.

## Definitions

A definition fills the plan of one specific transition **instead of** the `OnLoad` of the state:

| Method | When it is used |
|---|---|
| `DefineEnter<TFrom, TTo>(plan => ...)` | Entering `TTo` with `TFrom` on top of the stack. |
| `DefineEnter<TTo>(plan => ...)` | Entering `TTo` from any state. |
| `DefineClose<T>(plan => ...)` | Closing `T`. |

The first match wins: the exact pair, then the one from any state, then `OnLoad`. Closing a state never calls `OnLoad`, so without a `DefineClose` nothing loads. Defining the same transition again replaces the previous definition.

`TFrom` is the state on top. With a `Stack` state open, it is that one and not the states below it.

## Requests

`GoTo<T>(payload)`, `GoTo(type, payload)`, `Close(payload)` and `Retry()` return a `TransitionOutcome` that can be awaited:

| Outcome | Meaning |
|---|---|
| `Completed` | The transition finished. |
| `Failed` | Something failed while loading. `Retry()` is available. |
| `Ignored` | The request was rejected and nothing changed. A `Request ignored` warning gives the reason. |
| `Cancelled` | The flow was disposed. |

Requests are ignored when the state is not registered, when a transition is running (also while it waits for `Continue()`), when a `Stack` state is requested with an empty stack or is already on it, when `Close()` is called on a `Replace` state or with an empty stack, and after `Dispose()`.

`IsTransitioning` tells whether a transition is running. `Current` is the transition in progress or the last one that failed. `GetState<T>()` returns the registered state, or null. Registering the same type twice throws `ArgumentException`.

`Register`, `DefineEnter`, `DefineClose`, `Continue` and `Dispose` have to be called on the main thread. `GoTo`, `Close` and `Retry` can be called from any thread.

### Requests from callbacks

- From `OnEnter`, `OnUncovered` and the handlers of `TransitionCompleted` and `TransitionFailed`: the request waits and starts when all the handlers of the current transition have returned. Only one can wait; the others are ignored.
- From `OnExit`, `OnCovered` and any other moment of a transition: ignored.

## Order of a transition

1. The plan is built: `OnLoad` or the definition, then `OnUnload` of every state that leaves.
2. `TransitionStarted`, then `LoadingStarted` if the loading is shown.
3. From top to bottom, each state that leaves runs the steps of its `OnUnload`, gets `OnExit` and leaves the stack. Its steps without a name are called `Exit/<State>`.
4. The steps of the plan, in order.
5. The `Detect` phase, with `DetectSceneTasks`.
6. The wait for `Continue()`, with `WaitForContinue`.
7. `OnCovered` of the state that was on top, when a `Stack` state enters.
8. `OnEnter`, or `OnUncovered` after closing.
9. `LoadingEnded` if the loading was shown, then `TransitionCompleted`.

## Events

All of them are raised on the main thread. Exceptions thrown by subscribers, `OnEnter`, `OnExit`, `OnCovered` and `OnUncovered` are logged and do not change the transition.

| Event | Argument | When |
|---|---|---|
| `TransitionStarted` | `Transition` | The plan is built and the transition starts. |
| `LoadingStarted` | `GameState`: the state it goes to | Right after `TransitionStarted`, if the loading is shown. When closing, the state that is left on top. |
| `LoadingProgress` | `float`, from 0 to 1 | With 0 at the start, then when the progress changes, at most once per frame, and with 1 at the end. |
| `WaitingForContinue` | None | Everything has loaded and the plan has `WaitForContinue`. It does not depend on `ShowLoading`. |
| `LoadingEnded` | None | Exactly once for each `LoadingStarted`. |
| `TransitionCompleted` | `Transition` | The transition has finished. |
| `TransitionFailed` | `Transition`, `LoadFailure` | Something failed. |

After a failure `LoadingEnded` is not raised yet: it comes when the retry completes, when another transition starts or when the flow is disposed.

`Transition` has the `Request` and the `Operation` that runs the work. The operation can be read (status, progress, text keys) but belongs to the flow: use `GameFlow.Retry()` and `GameFlow.Continue()`, not its `RunAsync`, `RetryAsync` or `Continue`. If it is driven from outside, the flow does not find out and `Retry()` is ignored.

## Failures and retry

A task fails when it throws. The error is logged as `Loading failed in <task>`, the other tasks of its step are cancelled, `TransitionFailed` is raised and the request returns `Failed`.

`LoadFailure` carries:

| Member | Meaning |
|---|---|
| `TaskName` | The id of the task or, without one, the method or the scene it runs. Null if no task was running. |
| `PhaseIndex`, `PhaseName` | The step that failed. The name is null for steps without one. |
| `Exception` | The error. |

`Retry()` runs again the tasks of that step that had not finished and goes on with the rest. It does not raise another `TransitionStarted` or `LoadingStarted`. It is ignored if there is no failed transition.

### Failures while building the plan

If `OnLoad`, `OnUnload` or a definition throws, or the plan is not valid (a repeated id), nothing has run yet. `TransitionFailed` is raised without `TransitionStarted` or `LoadingStarted`, with a null `TaskName` and a `PhaseIndex` of -1. The operation of that transition never ran: the details are only in the argument of the event. `Retry()` builds the plan again and raises `TransitionStarted`.

### The stack after a failure

States that already left do not come back: a failed `Replace` can leave the stack empty. `Current` keeps the failed transition until another one starts; an ignored request does not change it.

If a `Close` fails after its state left, the state that is now on top stays covered: it does not get `OnUncovered` and its loops stay paused until a later transition.

## Progress

- The weight of a step is the sum of the weights of its tasks. A deferred phase uses its reserved weight.
- The overall progress is `Σ(step weight · step progress) / Σ step weight`. It never decreases.
- The work of `OnUnload` is part of the same progress.
- If the total weight is 0, the progress is 0 until the end and then 1.

The progress of a group or of one task is read from the operation, for example `_flow.Current.Operation`:

| Member of `LoadOperation` | Meaning |
|---|---|
| `Progress` | Overall progress. |
| `GetSystemProgress(system)` | Progress of the tasks created with that `_system`. 0 if there are none. |
| `TryGetTaskProgress(id, out progress)` | Progress of the task with that `_id`. False if it does not exist. |

They can be read from any thread.

## Text keys

Tasks publish keys, not texts: whoever reads the key translates or formats it. `LoadOperation.CurrentTextKey` is the last key published by any task, `GetTaskTextKey(id)` the one of a task, and `TextKeyChanged(taskId, key)` is raised on each change (the id is null for a task without one).

## Loading without states

`LoadOperation` runs a list of steps on its own, without a `GameFlow`:

```csharp
LoadSteps _steps = new LoadSteps();
_steps.Then(MethodA, MethodB);
_steps.Then(MethodC);

LoadOperation _operation = new LoadOperation(_steps);
LoadStatus _status = await _operation.RunAsync();
```

It can also be created from a list of `LoadPhase`, and takes `LoadOptions` with `WaitForContinue`.

- `RunAsync(token)` can only be called once. It never throws because of a task: it returns `Completed`, `Failed` or `Cancelled`.
- `Status` can also be `NotStarted`, `Running` and `WaitingForContinue`. `PhaseIndex` and `PhaseName` are the current step, and `Failure` the reason of a failure.
- `RetryAsync(token)` is only valid in `Failed`. It has to be called once `RunAsync` has returned, not from a handler of `Failed`: in that case `RunAsync` would return `Failed` even though `Status` has already changed.
- `Continue()` ends the wait. It does nothing in any other status.
- Events, always on the main thread: `Started`, `PhaseStarted(index, name)`, `PhaseCompleted(index, name)`, `TextKeyChanged(taskId, key)`, `WaitingForContinue`, `Completed` and `Failed(LoadFailure)`. `PhaseStarted` is raised again for a step that is retried.

## Offering loads without depending on the package

A system can offer its loading without referencing `gameflow`: a method that takes an `IProgress<float>` and a `CancellationToken` is enough.

```csharp
// In the system, without a reference to gameflow
public async UniTask Initialize(IProgress<float> _progress, CancellationToken _token) {
    await UniTask.Yield(_token);
    _progress.Report(1f);
}

// In the state, with an instance _system of it
_plan.Then(_load => _system.Initialize(_load, _load.Token));
```

To support `gameflow` only when it is installed, the assembly definition of the system adds a `versionDefines` entry and the code that uses the package is guarded with that constant:

```json
"versionDefines": [
    { "name": "com.harryb97.tools.gameflow", "expression": "", "define": "MYSYSTEM_GAMEFLOW" }
]
```

If that assembly definition references the one of `gameflow` by GUID, Unity ignores the reference while the package is not installed.

## Integration with gameloop

`com.harryb97.tools.gameloop` is optional and is not declared as a dependency. The code that uses it is only compiled with version 1.1.0 or later (`versionDefines` defines `HARRYTOOLS_GAMEFLOW_GAMELOOP`); with an earlier version the integration is disabled.

With it, `GameState.LoopsPausedWhileCovered` gives the names of the loops that are paused while the state is covered:

- When the state is covered, only the loops that were running are paused. A loop that does not exist is ignored without a warning.
- When it is uncovered, when it leaves the stack or when the flow is disposed, only the loops the flow paused are resumed. A loop that was already paused stays paused.

## Limitations

- The `GameFlow` class shares its name with the `HarryTools.GameFlow` namespace. From code inside another `HarryTools.*` namespace the class has to be qualified (`HarryTools.GameFlow.GameFlow`). An alias only works if it is declared inside the namespace block:

  ```csharp
  namespace HarryTools.Other {
      using Flow = HarryTools.GameFlow.GameFlow;
  }
  ```

- `GameFlow` is not a singleton and is not created on its own: the project creates and keeps its instance.
- States are registered by type, one instance per type.
- A single transition cannot be cancelled: only `Dispose()` stops it, and the flow cannot be used afterwards.
- Nothing in the package uses `Time.*` or waits for time: tasks that need it do it on their own.
