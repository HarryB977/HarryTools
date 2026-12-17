# HarryTools Actions: reference

Every rule and detail of the package. To learn how to use it, start with the [guide](README.md).

- [Installing by git URL](#installing-by-git-url)
- [Action lists](#action-lists)
- [ActionHandle](#actionhandle)
- [Action Runner](#action-runner)
- [Writing actions](#writing-actions)
- [Cancellation](#cancellation)
- [Choosing objects](#choosing-objects)
- [Included actions](#included-actions)
- [Migrating from Processes / Requisites](#migrating-from-processes--requisites)

The main types are in the `HarryTools.Actions` namespace, and the included actions in `HarryTools.Actions.Variants`.

## Installing by git URL

Unity does not resolve the dependencies of a package installed by git URL, so they have to be added too. UniTask (`com.cysharp.unitask`) is installed from OpenUPM:

```json
"com.harryb97.tools.actions": "https://github.com/HarryB977/HarryTools.git?path=/Packages/com.harryb97.tools.actions#actions/2.0.0-beta.2",
"com.harryb97.tools.conditions": "https://github.com/HarryB977/HarryTools.git?path=/Packages/com.harryb97.tools.conditions#conditions/2.0.0-beta.1",
"com.harryb97.tools.scenerefs": "https://github.com/HarryB977/HarryTools.git?path=/Packages/com.harryb97.tools.scenerefs#scenerefs/1.0.0-beta.1",
"com.harryb97.tools.serializereferences": "https://github.com/HarryB977/HarryTools.git?path=/Packages/com.harryb97.tools.serializereferences#serializereferences/1.0.3",
"com.harryb97.tools.logger": "https://github.com/HarryB977/HarryTools.git?path=/Packages/com.harryb97.tools.logger#logger/1.0.3",
"com.harryb97.tools.domainreload": "https://github.com/HarryB977/HarryTools.git?path=/Packages/com.harryb97.tools.domainreload#domainreload/1.0.3",
"com.cysharp.unitask": "2.5.10"
```

Requires Unity 6000.0 or later.

## Action lists

`ActionList` is a serializable class, to be used as a field of any component or ScriptableObject.

| Member | Meaning |
|---|---|
| `Run(MonoBehaviour, GameObject)` | Starts the list with the object of the component as `Self` and the second one as `Target`. It is cancelled when the component is destroyed. Returns an `ActionHandle`. |
| `Run(LogicContext, CancellationToken)` | The same, with a given context and token. |
| `RunAsync(LogicContext, CancellationToken)` | Runs the list and waits. Returns `false` if the conditions are not met. Throws `OperationCanceledException` if the token is cancelled. |
| `Conditions`, `Actions` | Its two parts. |
| `IsEmpty` | `true` if there are no actions. |

- The conditions are checked once, at the start.
- Empty entries are ignored.
- If an action throws an exception, it is logged with the object as context and the next action runs.

It can be created from code: `new ActionList(actionA, actionB)`, or with a `ConditionList` first. An array or list of `IAction` can also be run directly with `RunSequence(context, token)`, which waits, or `Start(context, token)`, which returns an `ActionHandle`.

## ActionHandle

Controls one run. Each run has its own.

| Member | Meaning |
|---|---|
| `Cancel()` | Stops the run. If it has already ended, it does nothing. |
| `Status` | `Running`, `Completed`, `Cancelled` or `Faulted`. |
| `IsRunning` | `true` while the status is `Running`. |
| `Task` | A `UniTask` that ends when the run ends, for whatever reason. It never throws and can be awaited several times. |
| `Finished` | Event raised when the run ends, for whatever reason. |

A run whose conditions are not met ends as `Completed`.

## Action Runner

| Field | Meaning |
|---|---|
| **Run On** | `Manual`, `Awake`, `Start` or `OnEnable`. |
| **When Already Running** | `Restart` cancels the current run and starts another, `Ignore` does nothing, `Parallel` allows several. |
| **Cancel On Disable** | Cancels all the runs when the component is disabled. |

| Member | Meaning |
|---|---|
| `Run()` | Runs the list, with its object as `Self`. |
| `RunWithTarget(GameObject)` | The same, with a `Target`. |
| `RunAndGetHandle(GameObject)` | The same, and returns the handle. `null` if it was ignored. |
| `Cancel()` | Cancels all the runs. |
| `IsRunning` | `true` if there is at least one run. |

## Writing actions

| Type | Use |
|---|---|
| `InstantAction` | Actions that end in the same frame. The method to write is `Execute`. |
| `IAction` | Any action: `UniTask Run(LogicContext, CancellationToken)`. |

The classes have to be `[Serializable]`. `[TypeMenu("Group/Name")]` sets where they appear in the list.

An action that waits has to respect the token, passing it to the UniTask methods or checking it every frame. To undo something when it is cancelled, catch `OperationCanceledException` and throw it again, so the list also stops.

## Cancellation

A run is cancelled by `ActionHandle.Cancel()`, by its token, by the destruction of its component or by the **Stop** action. No more actions run after that, and the one that was waiting stops.

## Choosing objects

The actions that act on an object use `TargetGameObject` or `TargetComponent<T>` of `conditions`, with three sources: `Self`, `Target` and `Custom`. `Custom` accepts objects of the same scene, of another scene or from an asset, and finds them by the ID of the object, shown in the header of its inspector. See the reference of `conditions` and the guide of `scenerefs`.

## Included actions

### Flow

| Action | Fields |
|---|---|
| Wait | **Seconds**, **Ignore Time Scale** |
| Wait Frames | **Frames** |
| Wait Until | **Conditions**, checked every frame; **Timeout**, in seconds, 0 for no limit; **On Timeout**: continue, or cancel the rest of the list; **Ignore Time Scale**, for the timeout. |
| If | **Conditions**, **Then**, **Otherwise** |
| Sequence | **Label**, only to organize the inspector; **Actions** |
| Parallel | **Wait For**: all the actions, or the first one that ends, which cancels the rest; **Actions** |
| Repeat | **Count**, 0 for no limit; **Stop When**, checked before each repetition; **Actions** |
| Run In Background | **Cancel With Parent**: they stop if the list is cancelled. Without it, they stop when `Self` is destroyed; **Actions** |
| Run Action Runner | **Runner**; **Wait**: continues when it ends; **Forward Target**: gives it the current `Target`. |
| Cancel Action Runner | **Runner** |
| Stop | **Conditions**: only stops if they are met. Also stops the lists that contain this one. |

### Events

| Action | Fields |
|---|---|
| Invoke Unity Event | **Unity Event** |
| Invoke GameObject Event | **Argument**: the object that is sent; **Unity Event** |

### GameObject

| Action | Fields |
|---|---|
| Set Active | **Target**, **Mode**: enable, disable or toggle |
| Set Behaviour Enabled | **Behaviours**, **Mode** |
| Instantiate | **Prefab**; **Spawn Point**: position and rotation, those of the prefab if empty; **Parent**: the root of the scene if empty |
| Destroy | **Target**, **Delay** |

### Transform

| Action | Fields |
|---|---|
| Set Transform | **Target**, **Property**, **Space**, **Value**, **Relative** |
| Tween Transform | **Target**, **Property**, **Space**, **To**, **Relative**, **Duration**, **Ease**, **Ignore Time Scale**, **Wait** |

With **Relative**, the value is added to the current one. The scale is always local.

### Audio

| Action | Fields |
|---|---|
| Play Audio Source | **Audio Source**; **Clip**, empty for the one it already has; **One Shot**: can overlap; **Wait Until Finished**: stops the sound if the list is cancelled |
| Stop Audio Source | **Audio Source**, **Pause** |
| Play Clip At Point | **Clip**, **Position**, **Volume** |

### Animator

| Action | Fields |
|---|---|
| Set Parameter | **Animator**, **Parameter**, **Type**, **Bool Value**, **Number Value** |
| Play State | **Animator**, **State Name**, **Layer** (-1 for the first with that state), **Cross Fade** in seconds |

### Application and Debug

| Action | Fields |
|---|---|
| Set Time Scale | **Time Scale** |
| Load Scene | **Scene Name**: name or path, has to be in the build; **Mode**; **Wait** |
| Quit | Closes the game. In the Editor, exits Play Mode. |
| Log | **Type**, **Message** |

With **Load Scene** in **Single** mode, the object with the list is destroyed with its scene, so the actions after it do not run.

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
