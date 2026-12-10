# Logger

Wrapper around `Debug.Log` that colors messages by type and adds a category to them. Messages are only emitted with the `DEBUG` symbol (Editor and Development Builds).

## Installation

```sh
openupm add com.harryb97.tools.logger
```

## Usage

```csharp
using Logger = HarryTools.LoggerTool.Logger;   // Avoids the clash with UnityEngine.Logger

Logger.Initialize();   // With DEBUG it enables Debug.unityLogger; without it, it disables all Unity logs

Logger.Log("Save", "Game saved");
Logger.LogWarning("Save", "Not enough space");
Logger.LogError("Save", "Corrupted file");
```

The result is `<b>[Save]</b> Game saved`, in white, yellow or red depending on the type.

## Console

`Logger` uses the static class `Console` underneath, which is in the `UnityEngine` namespace and offers more variants. Every method has a version with and without a category (`Log`, `LogFormat`, `LogWarning`, `LogWarningFormat`, `LogError`, `LogErrorFormat`, `LogException`):

```csharp
Console.Log("Message");
Console.Log("Save", data);
Console.LogFormat("Save", "Slot {0}", slot);
Console.LogWarning("Save", "Not enough space");
Console.LogErrorFormat("Save", "Slot {0} corrupted", slot);
Console.LogException("Save", exception);
```

All its methods have `[Conditional("DEBUG")]`: without `DEBUG` the call is removed, including its arguments.

## Limitations

- If the file has `using System;`, `Console` is ambiguous with `System.Console`. Use `UnityEngine.Console` or an alias.
- `LogException` only logs `exception.Message`, without the stack trace.
