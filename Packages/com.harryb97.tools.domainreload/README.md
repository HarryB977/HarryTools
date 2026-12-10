# Domain Reload

With *Enter Play Mode Options* and domain reload disabled, static fields keep their values between Play sessions. The `[ClearOnReload]` and `[ExecuteOnReload]` attributes reset those fields and run static methods when entering Play Mode. If domain reload is enabled they do nothing, because Unity already resets statics.

## Usage

```csharp
using HarryTools.DomainReload;

// Goes back to its default value (null, 0, false...)
[ClearOnReload] private static Action OnChanged;

// Goes back to the given value
[ClearOnReload(10)] private static int lives = 10;

// Gets a new instance of the field's type (needs a parameterless constructor)
[ClearOnReload(AssignNewInstance = true)] private static List<int> values = new();

// Runs when entering Play Mode (static method without parameters)
[ExecuteOnReload]
private static void ResetCache() { }
```

## Limitations

- Only **static** fields and methods. `readonly` and `const` fields are ignored with a warning.
- Open generic types (`MyClass<T>`) are ignored: there is no concrete instance to clear.
- It only acts in the Editor. Builds always have domain reload.
