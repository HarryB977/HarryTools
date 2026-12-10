# Signals

Events identified by an ID and registered in a central class. The emitter and the listener only share the ID, not a reference to each other.

## Installation

```sh
openupm add com.harryb97.tools.signals
```

## Usage

### Signal without a value

```csharp
using HarryTools.Signals;

Signal _gameOver = Signal.New("GameOver")
    .WithListener(() => Debug.Log("Game Over"))
    .Build();

_gameOver.Dispatch();
```

### Signal with a value

Notifies listeners when `Value` is assigned. `WithValue` sets the initial value without notifying.

```csharp
Signal<int> _health = Signal<int>.New("PlayerHealth")
    .WithValue(100)
    .DispatchOnSameValue(false)   // does not notify if the value does not change (notifies by default)
    .Build();

_health.Value -= 10;
```

### Getting a signal

```csharp
Signal<int> _health = Signal<int>.Get("PlayerHealth");             // exception if it does not exist or has another type
Signal<int> _health = await Signal<int>.GetAsync("PlayerHealth");  // waits until it is registered

IReadOnlySignal<int> _health = await Signal<int>.GetReadOnlyAsync("PlayerHealth");
_health.AddListener(OnHealthChanged);
_health.RemoveListener(OnHealthChanged);
```

`IReadOnlySignal` and `IReadOnlySignal<T>` allow subscribing (and, in the generic one, reading `Value`), but not dispatching. On a `Signal` without a value, listeners are added with `WithListener` or through its `IReadOnlySignal`.

## Notes

- `Build` throws `ArgumentException` if the ID is null or empty.
- IDs are unique. If a signal with that ID already exists, a warning is shown and the new one is not registered: `Get` keeps returning the first one.
- `Signal` and `Signal<T>` share the registry. Requesting an ID with another type throws `InvalidCastException`.
- `GetAsync` and `GetReadOnlyAsync` return `Task` (not `UniTask`) and never complete if the ID is never registered.
- There is no way to remove a signal from the registry. In the Editor it is cleared when entering and exiting Play Mode.

## Sample

**Signals Sample**, from *Package Manager > Signals > Samples*: `Player` registers the `PlayerHealth` signal, `Enemy` takes health away when Space is pressed and `HUD` shows it in a text.
