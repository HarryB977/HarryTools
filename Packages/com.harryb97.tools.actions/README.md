# HarryTools Actions

Makes things happen in order from the inspector: wait a second, turn on a light, play a sound, move a door.

You add actions to a list and they run one after another. It is enough for doors, buttons, traps, small scenes or tutorials, without writing a script for each one.

> **Beta:** the API may still change before 1.0.0.

## How it works

An **action** is one step. An **action list** has two parts:

1. **Conditions** (optional): if they are not met, nothing runs.
2. **Actions**: they run from top to bottom. Each one starts when the previous one has finished.

There are two ways to use a list:

| Way | When |
|---|---|
| The **Action Runner** component | You do not want to write code, or it starts with a button or with the scene |
| An `ActionList` in your script | Your script decides when it runs |

**What the package does not include:** it is not a timeline or a visual editor with nodes. It is a list in the inspector.

## Installation

You need Unity 6000.0 or later and the [OpenUPM CLI](https://openupm.com/docs/getting-started-cli.html). From your project folder:

```sh
openupm add com.harryb97.tools.actions@2.0.0-beta.2
```

This also installs UniTask and the other packages it depends on. To install it by git URL instead, see the [reference](REFERENCE.md#installing-by-git-url).

If your scripts are inside an assembly definition, add `HarryTools.Actions`, `HarryTools.Conditions`, `HarryTools.SerializeReferences` and `UniTask` to its references.

## Getting started, without code

You will make a cube that goes up, waits and comes back when you press a button.

1. Create a cube and add the **Action Runner** component (**HarryTools > Action Runner**).
2. In **Actions**, press **+** three times and choose:

| Action | Values |
|---|---|
| **Transform > Tween Transform** | **Target**: **Self**. **To**: `0, 2, 0`. **Relative**: on. **Duration**: 1 |
| **Flow > Wait** | **Seconds**: 1 |
| **Transform > Tween Transform** | **Target**: **Self**. **To**: `0, -2, 0`. **Relative**: on. **Duration**: 1 |

3. Create a UI button. In its **On Click**, drag the cube and choose **ActionRunner > Run**.
4. Press Play and the button.

**Self** means "the object that has the list". To act on another object, choose **Custom** and drag it.

### Options of Action Runner

| Option | What it does |
|---|---|
| **Run On** | When it starts on its own: **Awake**, **Start** or **On Enable**. With **Manual**, only when something calls `Run` |
| **When Already Running** | If it is called again before it ends: **Restart** starts over, **Ignore** does nothing and **Parallel** runs both |
| **Cancel On Disable** | Stops when the object is turned off |

It has three methods to connect to buttons and other events: `Run`, `RunWithTarget` and `Cancel`.

## Run a list from your script

```csharp
// Door.cs
using HarryTools.Actions;
using UnityEngine;

public class Door : MonoBehaviour {
    [SerializeField] private ActionList m_onOpen;

    // Connect it to a button
    public void Open() {
        m_onOpen.Run(this);
    }
}
```

In the inspector, **On Open** has the same conditions and actions as the component. `Run(this)` starts them and continues without waiting. If the door is destroyed, the actions stop.

### With the object that enters

Pass a second object and the actions can use it with the **Target** option:

```csharp
// TriggerZone.cs
using HarryTools.Actions;
using UnityEngine;

public class TriggerZone : MonoBehaviour {
    [SerializeField] private ActionList m_onEnter;

    private void OnTriggerEnter(Collider _other) {
        m_onEnter.Run(this, _other.gameObject);
    }
}
```

With this component you can make a trap that destroys what enters: **GameObject > Destroy** with **Target**. To limit it to the player, add the condition **GameObject > Compare Tag** in **Conditions**.

| Option | Which object it is |
|---|---|
| **Self** | The one with your script: the first value of `Run` |
| **Target** | The other one: the second value of `Run` |
| **Custom** | The one you drag in the inspector |

### Wait until it ends

```csharp
// Chest.cs
using Cysharp.Threading.Tasks;
using HarryTools.Actions;
using HarryTools.Conditions;
using UnityEngine;

public class Chest : MonoBehaviour {
    [SerializeField] private ActionList m_onOpen;

    // Connect it to a button
    public void Open() {
        OpenAsync().Forget();
    }

    private async UniTaskVoid OpenAsync() {
        bool _hasRun = await m_onOpen.RunAsync(LogicContext.From(this), destroyCancellationToken);
        if (_hasRun) Debug.Log("Here is your prize");
    }
}
```

- The result is `false` when the conditions were not met.
- `LogicContext.From(this)` is the object that will be **Self**. To add **Target**: `LogicContext.From(this, _other)`.
- `destroyCancellationToken` is a variable that all components have. It stops the actions if the object is destroyed.

### Stop it halfway

`Run` gives you the control of that run:

```csharp
// Alarm.cs
using HarryTools.Actions;
using UnityEngine;

public class Alarm : MonoBehaviour {
    [SerializeField] private ActionList m_alarm;

    private ActionHandle m_running;

    // Connect it to a button
    public void StartAlarm() {
        StopAlarm();   // so there are never two at once
        m_running = m_alarm.Run(this);
    }

    // Connect it to another button
    public void StopAlarm() {
        if (m_running != null) m_running.Cancel();
    }
}
```

`m_running.IsRunning` says if it is still running.

## Actions that come with the package

| Group | Actions |
|---|---|
| **GameObject** | **Set Active** (turn on, off or change), **Set Behaviour Enabled** (the same, for a component), **Instantiate**, **Destroy** |
| **Transform** | **Set Transform** (at once), **Tween Transform** (little by little) |
| **Audio** | **Play Audio Source**, **Stop Audio Source**, **Play Clip At Point** |
| **Animator** | **Set Parameter**, **Play State** |
| **Events** | **Invoke Unity Event** (calls methods of your scripts, like the **On Click** of a button), **Invoke GameObject Event** (the same, and gives them an object) |
| **Application** | **Load Scene**, **Set Time Scale**, **Quit** |
| **Debug** | **Log** |
| **Flow** | They control the order. See the next section |

Some ask for a text. It is always the name of something that already exists in Unity: the scene in **Load Scene**, the parameter or the state of the Animator window in the **Animator** ones.

### Control the order

| I want to | Action |
|---|---|
| Wait some seconds | **Wait** |
| Wait until something happens | **Wait Until**, with conditions. **Timeout** is the maximum wait |
| Do one thing or another | **If**, with conditions: **Then** runs if they are met, and **Otherwise** if not |
| Do several things at once | **Parallel** |
| Repeat | **Repeat**. With **Count** at 0, it does not stop until it is cancelled |
| Start something and not wait for it | **Run In Background** |
| Group several steps as if they were one | **Sequence**, for example inside **Parallel** |
| Use the list of another object | **Run Action Runner** |
| End here | **Stop** |

## Write your own action

When you need something from your game, write a class, and it appears in the list with the rest.

### An action that happens at once

```csharp
// Score.cs
using UnityEngine;

public class Score : MonoBehaviour {
    public int Points { get; private set; }

    public void Add(int _points) {
        Points += _points;
    }
}
```

```csharp
// AddPoints.cs
using System;
using HarryTools.Actions;
using HarryTools.Conditions;
using HarryTools.SerializeReferences;
using UnityEngine;

[Serializable, TypeMenu("Game/Add Points")]   // where it appears in the list
public class AddPoints : InstantAction {
    [SerializeField] private Score m_score;
    [SerializeField] private int m_points = 10;

    protected override void Execute(LogicContext _context) {
        m_score.Add(m_points);
    }
}
```

It is a normal class, not a component.

### An action that takes time

Use `IAction` and write `Run`. The list continues when the method ends:

```csharp
// FadeOut.cs
using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using HarryTools.Actions;
using HarryTools.Conditions;
using HarryTools.SerializeReferences;
using UnityEngine;

[Serializable, TypeMenu("Game/Fade Out")]
public class FadeOut : IAction {
    [SerializeField] private CanvasGroup m_group;
    [SerializeField] private float m_seconds = 1f;

    public async UniTask Run(LogicContext _context, CancellationToken _token) {
        while (m_group.alpha > 0f) {
            m_group.alpha -= Time.deltaTime / m_seconds;
            await UniTask.Yield(_token);   // continues in the next frame
        }
    }
}
```

`_token` is what stops the action when the list is cancelled. Pass it to everything you `await`.

### With Self, Target and Custom

To let the inspector choose between the three options, use `TargetGameObject` (or `TargetComponent<T>` for a component) and `Resolve`:

```csharp
// LookUp.cs
using System;
using HarryTools.Actions;
using HarryTools.Conditions;
using HarryTools.SerializeReferences;
using UnityEngine;

[Serializable, TypeMenu("Game/Look Up")]
public class LookUp : InstantAction {
    [SerializeField] private TargetGameObject m_object = new();

    protected override void Execute(LogicContext _context) {
        GameObject _object = m_object.Resolve(_context);   // the one of Self, Target or Custom
        if (_object != null) _object.transform.up = Vector3.up;
    }
}
```

## What you will use most

| Write this | What it does |
|---|---|
| `m_list.Run(this)` | Starts the list and continues |
| `m_list.Run(this, other)` | The same, with a second object |
| `await m_list.RunAsync(LogicContext.From(this), destroyCancellationToken)` | Waits until it ends. `false` if the conditions were not met |
| `handle.Cancel()` | Stops what `Run` started |
| `handle.IsRunning` | `true` while it is running |

## If something does not work

**Nothing happens.** Check the **Conditions** of the list: if they are not met, nothing runs and there is no message. Also check that something calls `Run`, or that **Run On** is not **Manual**.

**It stops halfway.** The object was destroyed or turned off. With **Action Runner**, disable **Cancel On Disable** to continue when it is turned off.

**An error in the console, and the list continues.** That is how it works: if an action fails, its error is shown and the next one runs.

**My action is not in the list.** It needs `[Serializable]`, and it has to inherit from `InstantAction` or have `IAction`.

**An action with Target does nothing.** Your script only gives one object. Use `Run(this, other)`, or `RunWithTarget` in **Action Runner**.

**It does not advance while the game is paused.** With `Time.timeScale = 0`, the waits stop. Enable **Ignore Time Scale** in **Wait**, **Wait Until** and **Tween Transform**.

## More

The [reference](REFERENCE.md) has the fields of each action, what happens when a run is cancelled and how to run actions without an inspector.
