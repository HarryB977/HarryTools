# Disposable

`[StaticDispose]` attribute for static methods that must run in the Editor when the Play Mode state changes, for example to clear statics on exit.

## Installation

```sh
openupm add com.harryb97.tools.disposable
```

## Usage

```csharp
using HarryTools.Disposable;

private static List<Enemy> enemies = new();

[StaticDispose]
private static void Clear() => enemies.Clear();
```

## Limitations

- Only **static** methods without parameters. Those with parameters are ignored without warning.
- It runs on every state change except entering Play Mode: when exiting Edit Mode, when exiting Play Mode and when returning to Edit Mode. That is, several times per Play session.
- It only acts in the Editor. In builds it does nothing.
