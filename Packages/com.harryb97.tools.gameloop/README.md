# HarryTools Game Loop

Calls your methods every frame, in groups that you can pause separately.

It is useful for two things:

- **Pause only a part of the game.** The enemies stop, while the menu and its animations continue.
- **Use `Update` in a class that is not a component**, without creating an object for it.

## How it works

A **loop** is a group of methods that run every frame. You create one for each part of the game that pauses on its own, and your scripts subscribe their methods to it.

```text
Gameplay loop   ->  enemies, player, timers      paused
Interface loop  ->  menus, animations            running
```

**What the package does not include:** it does not stop the `Update` of your components, the physics or the animations. It only controls the methods that you subscribe.

## Installation

You need Unity 6000.0 or later and the [OpenUPM CLI](https://openupm.com/docs/getting-started-cli.html). From your project folder:

```sh
openupm add com.harryb97.tools.gameloop
```

To install it by git URL instead, see the [repository page](https://github.com/HarryB977/HarryTools#installing-a-package-in-a-project).

If your scripts are inside an assembly definition, add `HarryTools.GameLoop` to its references.

## Getting started

### 1. Create your loops

Create all of them in one class, so the rest of the game uses them from there:

```csharp
// GameLoops.cs
using HarryTools.GameLoop;
using UnityEngine;

public static class GameLoops {
    public static Loop Gameplay { get; private set; }

    // Unity calls it when the game starts, before loading the first scene
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Create() {
        Gameplay = new Loop("Gameplay");
        LoopSystem.AddLoop(Gameplay);   // from here on it runs every frame
    }
}
```

`"Gameplay"` is the name of the loop. You choose it, and it has to be different for each loop. You will not write it again: the scripts use `GameLoops.Gameplay`.

### 2. Subscribe a method

```csharp
// Spinner.cs
using UnityEngine;

public class Spinner : MonoBehaviour {
    [SerializeField] private float m_speed = 90f;

    private void OnEnable() {
        GameLoops.Gameplay.AddUpdateListener(Spin);
    }

    private void OnDisable() {
        GameLoops.Gameplay.RemoveUpdateListener(Spin);
    }

    // Runs every frame, like Update, unless the loop is paused
    private void Spin() {
        transform.Rotate(0f, m_speed * Time.deltaTime, 0f);
    }
}
```

The methods that you subscribe return nothing and have no parameters. Always unsubscribe: if you do not, the loop keeps calling a destroyed object and you get errors.

### 3. Pause it

```csharp
// PauseButton.cs
using UnityEngine;

public class PauseButton : MonoBehaviour {
    // Connect it to a button
    public void TogglePause() {
        GameLoops.Gameplay.IsPaused = !GameLoops.Gameplay.IsPaused;
    }
}
```

Add `Spinner` to a cube and connect `TogglePause` to a UI button. Press Play: the button stops and starts the cube, and everything else continues.

`Time.timeScale` does not change, so the menus and their animations are not affected.

## Run before or after the rest

Each loop has the same three moments as Unity:

| To subscribe | To unsubscribe | It runs | Use it for |
|---|---|---|---|
| `AddUpdateListener` | `RemoveUpdateListener` | Every frame | Almost everything |
| `AddFixedUpdateListener` | `RemoveFixedUpdateListener` | With each physics step | Moving a `Rigidbody` |
| `AddLateUpdateListener` | `RemoveLateUpdateListener` | Every frame, after all the `Update` | A camera that follows something |

## Use it in a class that is not a component

Normal classes do not have `OnEnable` or `OnDisable`, so subscribe in the constructor and give the class a method to stop:

```csharp
// Countdown.cs
using System;
using UnityEngine;

public class Countdown {
    private readonly Action m_onFinished;
    private float m_seconds;

    public Countdown(float _seconds, Action _onFinished) {
        m_seconds = _seconds;
        m_onFinished = _onFinished;
        GameLoops.Gameplay.AddUpdateListener(Tick);
    }

    public void Stop() {
        GameLoops.Gameplay.RemoveUpdateListener(Tick);
    }

    private void Tick() {
        m_seconds -= Time.deltaTime;
        if (m_seconds > 0f) return;
        Stop();
        m_onFinished();
    }
}
```

From any script, `new Countdown(3f, Explode)` calls your `Explode` method after three seconds, and the count stops while the loop is paused.

## Add and remove loops while the game runs

Most games create their loops at the start and keep them. If one of yours only exists for a while, these are the methods of `LoopSystem`. The text is the name you gave in `new Loop("...")`:

| Member | What it does |
|---|---|
| `AddLoop(loop)` | The loop starts to run. If there is already another one with that name, nothing happens and the new one does not run. |
| `RemoveLoop("Name")` | The loop stops running. |
| `HasLoop("Name")` | `true` if there is a loop with that name. |
| `TryGetLoop("Name", out ILoopable loop)` | Looks for a loop by its name. Returns `false` if it does not exist. |
| `Loops` | All the loops, by name. |

If you call `AddLoop` or `RemoveLoop` from a method that a loop is running, the change is made when all the loops have finished that frame's turn. Until then `HasLoop` gives the previous answer.

The first `AddLoop` creates an object called **Loop Manager** that survives the scene changes. It is the one that calls your methods: do not delete it. `LoopSystem.Initialize()` creates it earlier, and `LoopSystem.IsInitialized` says if it exists; you normally need neither.

## If something does not work

**My method is not called.** Check three things: that the loop was added with `LoopSystem.AddLoop`, that `IsPaused` is `false`, and that there is no other loop with the same name.

**`NullReferenceException` or `MissingReferenceException` after changing scene.** A destroyed object is still subscribed. Add the `Remove...Listener` call in its `OnDisable`.

**One method fails and others stop being called.** If a method of the loop throws an exception, the rest are not called in that frame. Fix the error that appears in the console.
