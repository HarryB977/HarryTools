# Game Loop

Named loops (`Update`, `FixedUpdate` and `LateUpdate`) that any class can subscribe to without being a `MonoBehaviour`. Each loop can be paused separately.

## Installation

```sh
openupm add com.harryb97.tools.gameloop
```

## Usage

```csharp
using HarryTools.GameLoop;

// Optional: the "Loop Manager" (DontDestroyOnLoad) is created automatically by AddLoop; RemoveLoop, HasLoop and TryGetLoop never create it.
// Initialize() is idempotent: calling it again does not clear the loops
LoopSystem.Initialize();

ILoopable gameplay = new Loop("Gameplay");
LoopSystem.AddLoop(gameplay);

gameplay.AddUpdateListener(OnUpdate);
gameplay.AddFixedUpdateListener(OnFixedUpdate);
gameplay.AddLateUpdateListener(OnLateUpdate);

gameplay.IsPaused = true;               // Stops calling its listeners

gameplay.RemoveUpdateListener(OnUpdate);
LoopSystem.RemoveLoop("Gameplay");

LoopSystem.HasLoop("Gameplay");                       // bool
LoopSystem.TryGetLoop("Gameplay", out ILoopable loop);
LoopSystem.IsInitialized;                             // true if the Loop Manager exists right now

private void OnUpdate() { }             // LoopSystem.LoopDelegate: void with no parameters
```

`Loop` implements the `Add...Listener` and `Remove...Listener` methods explicitly, so the variable has to be of type `ILoopable`. Registered loops are in `LoopSystem.Loops`, indexed by `LoopID`.

## Limitations

- `AddLoop` silently ignores a loop with a `LoopID` that is already registered.
- `AddLoop` and `RemoveLoop` called from a listener are applied when the current pass (`Update`, `FixedUpdate` or `LateUpdate`) finishes, not instantly: `HasLoop` keeps returning the previous value until then.
