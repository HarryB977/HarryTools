# HarryTools Signals

Lets one script tell others that something has happened, without knowing them.

The player loses health and the health bar updates. With signals, the player does not need a reference to the bar, and the bar does not need one to the player: both use the same **signal**.

## How it works

A signal is a notice with a name. Some scripts send it, and others listen to it.

There are two types:

| Type | What it does | Example |
|---|---|---|
| `Signal` | Only notifies | The game has ended |
| `Signal<int>` (or any other type) | Keeps a value and notifies when it changes | The health, the coins |

**What the package does not include:** there are no components or windows, and nothing is saved when the game closes. You use it from code.

## Installation

You need Unity 6000.0 or later and the [OpenUPM CLI](https://openupm.com/docs/getting-started-cli.html). From your project folder:

```sh
openupm add com.harryb97.tools.signals
```

To install it by git URL instead, see the [repository page](https://github.com/HarryB977/HarryTools#installing-a-package-in-a-project).

If your scripts are inside an assembly definition, add `HarryTools.Signals` to its references.

## Getting started

### 1. Create your signals

Create them all in one class. The rest of the game uses them from there:

```csharp
// GameSignals.cs
using HarryTools.Signals;
using UnityEngine;

public static class GameSignals {
    public static Signal GameOver { get; private set; }
    public static Signal<int> Health { get; private set; }

    // Unity calls it when the game starts, before loading the first scene
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Create() {
        GameOver = Signal.New("GameOver").Build();
        Health = Signal<int>.New("Health").WithValue(100).Build();   // starts at 100
    }
}
```

The text is the name of the signal. You choose it, and it has to be different for each one. You will not write it again: the scripts use `GameSignals.Health`.

### 2. Send

```csharp
// Player.cs
using UnityEngine;

public class Player : MonoBehaviour {
    // Call it when something hits the player
    public void TakeDamage(int _damage) {
        GameSignals.Health.Value -= _damage;   // changing the value already notifies

        if (GameSignals.Health.Value <= 0) {
            GameSignals.GameOver.Dispatch();   // a signal without a value is sent like this
        }
    }
}
```

### 3. Listen

```csharp
// HealthBar.cs
using UnityEngine;
using UnityEngine.UI;

public class HealthBar : MonoBehaviour {
    [SerializeField] private Slider m_bar;   // with Max Value at 100

    private void OnEnable() {
        GameSignals.Health.AddListener(Show);
        Show(GameSignals.Health.Value);   // the current value, without waiting for a change
    }

    private void OnDisable() {
        GameSignals.Health.RemoveListener(Show);
    }

    // Receives the new value every time it changes
    private void Show(int _health) {
        m_bar.value = _health;
    }
}
```

For a signal without a value, the method has no parameters:

```csharp
// GameOverScreen.cs
using UnityEngine;

public class GameOverScreen : MonoBehaviour {
    [SerializeField] private GameObject m_panel;   // a different object from the one with this script

    private void OnEnable() {
        GameSignals.GameOver.AddListener(Show);
    }

    private void OnDisable() {
        GameSignals.GameOver.RemoveListener(Show);
    }

    private void Show() {
        m_panel.SetActive(true);
    }
}
```

Always unsubscribe in `OnDisable`. The signal lives as long as the game, so it would keep calling an object that no longer exists.

### 4. Start a new game

The signals are not reset when you load a scene again: the health would still be 0. Give them their starting value when the game begins:

```csharp
// In the script that starts the game
GameSignals.Health.Value = 100;
```

## Options when creating a signal

They go between `New` and `Build`, in any order:

| Write this | What it does |
|---|---|
| `.WithValue(100)` | The starting value. It does not notify. Without it, the value starts empty (`0`, `false`, `null`). |
| `.DispatchOnSameValue(false)` | Does not notify when the new value is the same as the one it had. Without it, it always notifies. |
| `.WithListener(Method)` | Subscribes a method from the start, for something that listens during the whole game. |

`WithValue` and `DispatchOnSameValue` are only for signals with a value.

## Give a signal that can only be listened to

If you do not want other scripts to change the value, give them an `IReadOnlySignal`. It has the value and the two methods to subscribe, but it cannot send:

```csharp
// In GameSignals.cs
private static Signal<int> s_coins;

public static IReadOnlySignal<int> Coins => s_coins;   // others can only read it and listen

public static void AddCoins(int _amount) {
    s_coins.Value += _amount;                          // the only way to change it
}
```

`s_coins` is created in `Create`, like the rest.

## Find a signal by its name

If both scripts can use `GameSignals`, you do not need this section.

It is for code that cannot see that class, like two parts of the project in separate assembly definitions. In that case, the name that you wrote in `New("Health")` is what they have in common:

```csharp
// SignalReader.cs
using HarryTools.Signals;
using UnityEngine;

public class SignalReader : MonoBehaviour {
    private const string HealthSignal = "Health";   // the same text as in New("Health")

    private void Start() {
        int _health = Signal<int>.Get(HealthSignal).Value;
        Debug.Log("Health: " + _health);
    }
}
```

| Method | If the signal does not exist yet |
|---|---|
| `Signal<int>.Get("Health")` | Throws an exception |
| `await Signal<int>.GetAsync("Health")` | Waits until someone creates it. If nobody does, it waits forever |
| `Signal<int>.GetReadOnly("Health")` and `GetReadOnlyAsync` | The same two, but they give an `IReadOnlySignal` |

For signals without a value it is the same, without `<int>`: `Signal.Get("GameOver")`.

## If something does not work

**`Ya existe una señal registrada con el ID '...'` in the console.** You have created two signals with the same name, and the second one is not found by that name. It usually happens when the signal is created in the `Awake` of an object and its scene is loaded again. Create them in `GameSignals`, as in step 1.

**`No se ha encontrado ninguna señal con ID '...'`.** Nobody has created that signal yet, or its name is written differently.

**`La señal con ID '...' no es del tipo '...'`.** The type does not match: if you created a `Signal<int>`, you have to ask for `Signal<int>`, not `Signal<float>` or `Signal`.

**`MissingReferenceException` after changing scene.** A destroyed object is still subscribed. Add the `RemoveListener` call in its `OnDisable`.

**The bar does not show anything at the start.** `WithValue` does not notify. Read the value when you subscribe, as `HealthBar` does.

**Changing an element of a list does not notify.** The signal only notices when you assign `Value`. For a list, assign it again after changing it: `Items.Value = Items.Value;`.

## Sample

In **Package Manager > HarryTools Signals > Samples**, import **Signals Sample**. It has three scripts: `Player` creates the signal of the health, `Enemy` lowers it when you press Space and `HUD` shows it in a text. Add each one to an object and assign the text in `HUD`. It reads the keys with the old Input Manager, so **Active Input Handling** in **Project Settings > Player** has to be **Both** or **Input Manager (Old)**.
