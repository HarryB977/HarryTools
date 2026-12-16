# HarryTools Game Flow

Moves your game from one state to another (menu, gameplay, pause...) and does the loading that each change needs.

You write one class per state. Each class says what it loads, what it does when it starts and what it does when it ends. Then you say "go to gameplay" from any script, and the package does everything in the right order.

> **Beta:** the API may still change before 1.0.0.

## How it works

When you go from the menu to the gameplay, this happens:

| Order | What runs | What it is for |
|---|---|---|
| 1 | The work declared in `MenuState.OnUnload` | Things that must finish before leaving, like saving |
| 2 | `MenuState.OnExit` | The menu is no longer active |
| 3 | The work declared in `GameplayState.OnLoad` | Load the scene, create enemies, read the save file... |
| 4 | `GameplayState.OnEnter` | Everything is ready: the game starts |

You only write the methods you need. The whole change, from 1 to 4, is called a **transition**.

**What the package does not include:** there are no components to add, no window and no loading screen. You use it from code, and it tells your own UI when to show the loading screen and how far the loading is.

## Installation

You need Unity 6000.0 or later and the [OpenUPM CLI](https://openupm.com/docs/getting-started-cli.html). From your project folder:

```sh
openupm add com.harryb97.tools.gameflow@1.0.0-beta.2
```

This also installs UniTask and the other packages it depends on. To install it by git URL instead, see the [reference](REFERENCE.md#installing-by-git-url).

If your scripts are inside an assembly definition, add `HarryTools.GameFlow` and `UniTask` to its references.

## Getting started

At the end of these steps you will have a menu scene with a button that takes you to a gameplay scene.

### 1. Create the scenes

Create three scenes: `Boot`, `Menu` and `Gameplay`. Add them to the scene list in **File > Build Profiles**, with `Boot` first.

`Boot` is only loaded once, when the game starts. It holds the object that controls the states.

### 2. Write the states

One class per state. They are normal classes, not components: you do not add them to any object.

```csharp
// MenuState.cs
using HarryTools.GameFlow;

public class MenuState : GameState {
    public override StateMode Mode => StateMode.Replace;

    protected override void OnLoad(LoadPlan _plan) {
        _plan.LoadScene("Menu");
    }
}
```

```csharp
// GameplayState.cs
using HarryTools.GameFlow;
using UnityEngine;

public class GameplayState : GameState {
    public override StateMode Mode => StateMode.Replace;

    protected override void OnLoad(LoadPlan _plan) {
        _plan.LoadScene("Gameplay");
    }

    protected override void OnEnter(object _payload) {
        Debug.Log("The game starts");
    }

    protected override void OnExit() {
        Debug.Log("The game ends");
    }
}
```

- `Replace` means that this state takes the place of the one that was active.
- `"Menu"` and `"Gameplay"` are the names of your scenes. Scene names are the only strings this guide uses.

### 3. Create the flow

`GameFlow` is the object that knows which state is active and changes it. You create one and keep it for the whole game.

```csharp
// Game.cs
using Cysharp.Threading.Tasks;
using HarryTools.GameFlow;
using UnityEngine;

[DefaultExecutionOrder(-1000)]   // creates the flow before any other script needs it
public class Game : MonoBehaviour {
    public static GameFlow Flow { get; private set; }

    private void Awake() {
        DontDestroyOnLoad(gameObject);

        Flow = new GameFlow();
        Flow.Register(new MenuState(), new GameplayState());   // all the states of your game
    }

    private void Start() {
        Flow.GoTo<MenuState>().Forget();   // the first state
    }

    private void OnDestroy() {
        Flow.Dispose();
    }
}
```

In the `Boot` scene, create an empty object and add the `Game` component to it.

`DontDestroyOnLoad` matters: this object has to survive when the scenes change. If it is destroyed, the loading stops halfway.

### 4. Change state from a button

```csharp
// MenuButtons.cs
using Cysharp.Threading.Tasks;
using UnityEngine;

public class MenuButtons : MonoBehaviour {
    // Connect it to the "Play" button
    public void Play() {
        Game.Flow.GoTo<GameplayState>().Forget();
    }
}
```

In the `Menu` scene, add this component to an object and connect `Play` to the **On Click** event of a UI button.

You can call `GoTo` from any script: a button, a key, a trigger at the end of a level... `.Forget()` means "start it and do not wait for it to finish".

### 5. Try it

Open the `Boot` scene and press Play. The `Menu` scene loads. Press your button: the `Gameplay` scene loads and the console shows `The game starts`.

## Show a loading screen

The flow tells you when a loading starts, how far it is and when it ends:

```csharp
// LoadingScreen.cs
using HarryTools.GameFlow;
using UnityEngine;
using UnityEngine.UI;

public class LoadingScreen : MonoBehaviour {
    [SerializeField] private GameObject m_panel;
    [SerializeField] private Slider m_bar;

    private void OnEnable() {
        Game.Flow.LoadingStarted += Show;
        Game.Flow.LoadingProgress += SetProgress;
        Game.Flow.LoadingEnded += Hide;
    }

    private void OnDisable() {
        Game.Flow.LoadingStarted -= Show;
        Game.Flow.LoadingProgress -= SetProgress;
        Game.Flow.LoadingEnded -= Hide;
    }

    private void Show(GameState _next) {
        m_panel.SetActive(true);
    }

    private void SetProgress(float _progress) {
        m_bar.value = _progress;   // from 0 to 1
    }

    private void Hide() {
        m_panel.SetActive(false);
    }
}
```

1. In the `Boot` scene, create a canvas as a child of the `Game` object, so it also survives the scene changes.
2. Add `LoadingScreen` to the canvas.
3. Inside the canvas, create a panel with a slider, turn the panel off, and assign both in the inspector.

The panel has to be a different object from the one with the script. If the script turned its own object off, it would stop receiving the events.

The events are only raised when the new state has something to load. `Show` receives that state, so you can have more than one screen: `if (_next is GameplayState)`.

## Send data to a state

Pass the data to `GoTo`. It can be anything: a number, a text, an object of yours.

```csharp
// LevelButton.cs
using Cysharp.Threading.Tasks;
using UnityEngine;

public class LevelButton : MonoBehaviour {
    [SerializeField] private int m_level = 1;

    // Connect it to the button of the level
    public void Play() {
        Game.Flow.GoTo<LevelState>(m_level).Forget();
    }
}
```

The state receives it when loading and when entering:

```csharp
// LevelState.cs
using HarryTools.GameFlow;
using UnityEngine;

public class LevelState : GameState {
    public override StateMode Mode => StateMode.Replace;

    protected override void OnLoad(LoadPlan _plan) {
        int _level = (int)_plan.Payload;
        _plan.LoadScene("Level" + _level);   // Level1, Level2...
    }

    protected override void OnEnter(object _payload) {
        int _level = (int)_payload;
        Debug.Log("Playing level " + _level);
    }
}
```

Every new state has to be registered in `Game`:

```csharp
// In Game.cs, inside Awake
Flow.Register(new MenuState(), new GameplayState(), new LevelState());
```

## Add a pause menu

Pausing is different from going to another state: the game has to stay there, behind the pause menu, and continue when the menu closes. For that there is another mode, `Stack`.

**1. Write the state.** It has no `OnLoad` because there is nothing to load:

```csharp
// PauseState.cs
using HarryTools.GameFlow;
using UnityEngine;

public class PauseState : GameState {
    public override StateMode Mode => StateMode.Stack;   // opens on top, without replacing

    protected override void OnEnter(object _payload) {
        Time.timeScale = 0f;
    }

    protected override void OnExit() {
        Time.timeScale = 1f;
    }
}
```

**2. Register it** with the others:

```csharp
// In Game.cs, inside Awake
Flow.Register(new MenuState(), new GameplayState(), new PauseState());
```

**3. Open it and close it** from a component in the `Gameplay` scene:

```csharp
// PauseMenu.cs
using Cysharp.Threading.Tasks;
using HarryTools.GameFlow;
using UnityEngine;

public class PauseMenu : MonoBehaviour {
    [SerializeField] private GameObject m_panel;

    private void OnEnable() {
        Game.Flow.TransitionCompleted += Refresh;
    }

    private void OnDisable() {
        Game.Flow.TransitionCompleted -= Refresh;
    }

    // Runs after every change of state: the panel is visible only while the pause is active
    private void Refresh(Transition _transition) {
        m_panel.SetActive(Game.Flow.Top is PauseState);
    }

    // For the pause button, or the Escape key
    public void Pause() {
        Game.Flow.GoTo<PauseState>().Forget();
    }

    // For the "Resume" button of the panel
    public void Resume() {
        Game.Flow.Close().Forget();
    }

    // For the "Main menu" button of the panel
    public void ExitToMenu() {
        Game.Flow.GoTo<MenuState>().Forget();
    }
}
```

As with the loading screen, the panel has to be a different object from the one with the script.

- `Resume`: `Close()` closes the pause, and the gameplay is the active state again. Nothing is loaded.
- `ExitToMenu` does not need to close the pause first. The menu is a `Replace` state, so the pause and the gameplay both end, and `OnExit` is called on both.

If the gameplay needs to know when the pause opens and closes, it can use these two methods:

```csharp
// In GameplayState.cs
protected override void OnCovered() {
    // another state, like the pause, opened on top of this one
}

protected override void OnUncovered() {
    // it closed: this state is active again
}
```

## Load more than a scene

A state can wait for any work that takes time, not only scenes. Some ideas:

- Create many objects, a few per frame, so the game does not freeze.
- Read a save file or download data.
- Generate a level.

Write each piece of work as a method of the state and add it in `OnLoad`:

```csharp
// GameplayState.cs
using Cysharp.Threading.Tasks;
using HarryTools.GameFlow;
using UnityEngine;

public class GameplayState : GameState {
    public override StateMode Mode => StateMode.Replace;

    protected override void OnLoad(LoadPlan _plan) {
        _plan.LoadScene("Gameplay");            // first
        _plan.Then(CreateEnemies, ReadSave);    // when the scene is ready, both at the same time
        _plan.Then(PlacePlayer);                // when both have finished
    }

    private async UniTask CreateEnemies(ILoadContext _load) {
        const int Count = 50;
        for (int _i = 0; _i < Count; _i++) {
            new GameObject("Enemy");
            _load.Report((_i + 1f) / Count);       // moves the loading bar
            await UniTask.Yield(_load.Token);      // continues in the next frame
        }
    }

    private async UniTask ReadSave(ILoadContext _load) {
        await UniTask.Yield(_load.Token);          // read your file here
    }

    private UniTask PlacePlayer(ILoadContext _load) {
        new GameObject("Player");
        return UniTask.CompletedTask;              // this one has nothing to wait for
    }
}
```

- **Order:** each `LoadScene` or `Then` is one step. A step starts when the previous one has finished. What you put inside the same `Then` runs at the same time.
- **The methods** always have the same shape: they return a `UniTask` and receive an `ILoadContext`.
- **`_load.Report(...)`** says how much of this method is done, from 0 to 1. It is optional: without it, the bar moves when the method ends.
- **`_load.Token`** stops the work if the loading is cancelled. Pass it to everything you `await`.
- **`OnLoad` only makes the list.** The methods run later, when their turn comes.

### Save before leaving a state

`OnUnload` works like `OnLoad`, but for the state that leaves:

```csharp
// GameplayState.cs
using Cysharp.Threading.Tasks;
using HarryTools.GameFlow;

public class GameplayState : GameState {
    public override StateMode Mode => StateMode.Replace;

    protected override void OnLoad(LoadPlan _plan) {
        _plan.LoadScene("Gameplay");
    }

    protected override void OnUnload(LoadSteps _steps) {
        _steps.Then(SaveGame);   // the next state does not load until this finishes
    }

    private async UniTask SaveGame(ILoadContext _load) {
        await UniTask.Yield(_load.Token);   // write your file here
    }
}
```

### Wait for "press any key"

`WaitForContinue` keeps the loading screen when everything has loaded, until you call `Continue()`:

```csharp
// In GameplayState.cs
protected override void OnLoad(LoadPlan _plan) {
    _plan.LoadScene("Gameplay");
    _plan.WaitForContinue = true;
}
```

```csharp
// ContinuePrompt.cs
using UnityEngine;

public class ContinuePrompt : MonoBehaviour {
    [SerializeField] private GameObject m_button;

    private void OnEnable() {
        Game.Flow.WaitingForContinue += ShowButton;
        Game.Flow.LoadingEnded += HideButton;
    }

    private void OnDisable() {
        Game.Flow.WaitingForContinue -= ShowButton;
        Game.Flow.LoadingEnded -= HideButton;
    }

    private void ShowButton() {
        m_button.SetActive(true);
    }

    private void HideButton() {
        m_button.SetActive(false);
    }

    // Connect it to the button
    public void Continue() {
        Game.Flow.Continue();
    }
}
```

Add it to the same object as `LoadingScreen`. The button goes inside the panel and starts turned off.

### Let the player retry when something fails

If a method of `OnLoad` fails with an exception, the loading stops, the error appears in the console and the new state does not start. The loading screen stays visible, so you can offer to try again:

```csharp
// LoadingError.cs
using Cysharp.Threading.Tasks;
using HarryTools.GameFlow;
using UnityEngine;

public class LoadingError : MonoBehaviour {
    [SerializeField] private GameObject m_message;

    private void OnEnable() {
        Game.Flow.TransitionFailed += ShowMessage;
    }

    private void OnDisable() {
        Game.Flow.TransitionFailed -= ShowMessage;
    }

    private void ShowMessage(Transition _transition, LoadFailure _failure) {
        m_message.SetActive(true);
    }

    // Connect it to a "Retry" button
    public void Retry() {
        m_message.SetActive(false);
        Game.Flow.Retry().Forget();   // repeats only what had not finished
    }
}
```

Add it to the same object as `LoadingScreen` too.

### Let the objects of a scene prepare themselves

A state is not inside any scene, so you cannot drag objects or prefabs of the scene into it. When a component placed in the scene has work to do while loading, it can offer that work itself:

```csharp
// EnemySpawner.cs
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using HarryTools.GameFlow;
using UnityEngine;

public class EnemySpawner : MonoBehaviour, ILoadTaskProvider {
    [SerializeField] private GameObject m_prefab;
    [SerializeField] private int m_count = 10;

    // The flow calls it when the scene has loaded
    public IEnumerable<ILoadTask> GetLoadTasks() {
        yield return LoadTask.Create(Spawn);
    }

    private async UniTask Spawn(ILoadContext _load) {
        for (int _i = 0; _i < m_count; _i++) {
            Instantiate(m_prefab, transform);
            _load.Report((_i + 1f) / m_count);
            await UniTask.Yield(_load.Token);
        }
    }
}
```

Add the component to an object of the `Gameplay` scene, and tell the state to look for this kind of component:

```csharp
// In GameplayState.cs
protected override void OnLoad(LoadPlan _plan) {
    _plan.LoadScene("Gameplay");
    _plan.DetectSceneTasks = true;
}
```

A scene can have none, one or many. They all run at the same time, after the steps of `OnLoad`.

The flow only looks at active objects of the scenes that were loaded in that transition. That is why `Game` cannot do this job: its scene was loaded before.

## Load something different depending on where you come from

Most games do not need this: a state normally loads the same thing every time, and `OnLoad` is enough.

When one specific change is different, define it in `Game`. Here, the gameplay waits for the player only when it comes from the menu:

```csharp
// In Game.cs, inside Awake, after Register
Flow.DefineEnter<MenuState, GameplayState>(_plan => {
    _plan.LoadScene("Gameplay");
    _plan.WaitForContinue = true;
});
```

The first state is the one you come from and the second is the one you go to. For that change, this is used **instead of** `GameplayState.OnLoad`. For any other change, `OnLoad` is used as always.

## What you will use most

On your `GameFlow` (`Game.Flow`):

| Member | What it does |
|---|---|
| `Register(states)` | Adds the states. Once, at the start. |
| `GoTo<State>(data)` | Goes to a state. The data is optional. |
| `Close()` | Closes the active state and goes back to the one behind it. Only for `Stack` states. |
| `Continue()` | Ends the wait of `WaitForContinue`. |
| `Retry()` | Tries again after a failure. |
| `Top` | The active state. |
| `IsTransitioning` | `true` while a change is in progress. |
| `Dispose()` | Stops the flow. Call it in the `OnDestroy` of the object that keeps it. |

| Event | When it is raised | What it gives you |
|---|---|---|
| `LoadingStarted` | A state with something to load is about to load | The state |
| `LoadingProgress` | The progress changes | A number from 0 to 1 |
| `WaitingForContinue` | Everything has loaded and it waits for `Continue()` | Nothing |
| `LoadingEnded` | The loading is over | Nothing |
| `TransitionCompleted` | A change of state has finished, with or without loading | The transition |
| `TransitionFailed` | Something failed while loading | The transition and the error |

In your states:

| Write this | For |
|---|---|
| `Mode` | Required. `Replace` takes the place of everything; `Stack` opens on top. |
| `OnLoad(plan)` | What to load before entering. |
| `OnEnter(payload)` | What to do when the state starts. |
| `OnUnload(steps)` | Work to finish before leaving. |
| `OnExit()` | What to do when the state ends. |
| `OnCovered()` / `OnUncovered()` | Another state opened on top / it closed. |

Inside `OnLoad`:

| Member | What it does |
|---|---|
| `_plan.LoadScene("Name")` | Adds a step that loads a scene. |
| `_plan.Then(MethodA, MethodB)` | Adds a step with one or more methods that run at the same time. |
| `_plan.Payload` | The data sent with `GoTo`. |
| `_plan.WaitForContinue` | `true` to wait for `Continue()` at the end. |
| `_plan.DetectSceneTasks` | `true` to also run the work offered by the components of the scene. |
| `_plan.ShowLoading` | `false` to load without raising the loading events. |

## If something does not work

**The state does not change.** Look for a `Request ignored` warning in the console. It says why:

| The warning says | What to do |
|---|---|
| `... is not registered` | Add the state to `Flow.Register(...)` in `Game`. |
| `a transition is already running` | Another change has not finished. If it uses `WaitForContinue`, it waits until you call `Continue()`. |
| `... stacks and the stack is empty` | A `Stack` state needs another one behind it. Go to a `Replace` state first. |
| `... is already in the stack` | That state is already open. |
| `... replaces the stack and cannot be closed` | `Close()` is only for `Stack` states. Use `GoTo` to leave this one. |
| `the flow was disposed` | The `Game` object was destroyed, or you pressed Play in a scene other than `Boot`. |

**`Loading failed in ...` in the console.** One of your methods failed. The message gives its name and the error.

**`Scene '...' cannot be loaded`.** The scene is not in the list of **File > Build Profiles**, or its name is written differently.

**`NullReferenceException` when using `Game.Flow`.** You pressed Play in a scene other than `Boot`, so nothing created the flow.

**The loading screen stays visible.** If there is an error in the console, it is waiting for `Retry()` or for another `GoTo`. If there is none, check that you call `Continue()`.

**`Forget` or `await` gives a compile error.** Add `using Cysharp.Threading.Tasks;` at the top of the file. If you use assembly definitions, add `UniTask` to the references.

**`'GameFlow' is a namespace but is used like a type`.** It happens in code inside a `HarryTools.*` namespace. Write `HarryTools.GameFlow.GameFlow`.

## More

The [reference](REFERENCE.md) has every detail: loading without states, several progress bars, loading texts, additive scenes, the exact rules of a transition and the integration with `gameloop`.
