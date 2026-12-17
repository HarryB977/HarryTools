# HarryTools Domain Reload

Gives your static variables their starting value every time you press Play, when the Editor does not do it.

You put `[ClearOnReload]` above the variable, and that is all.

## Do you need it?

Unity can enter Play Mode much faster if you disable **domain reload**: in **Edit > Project Settings > Editor > Enter Play Mode Settings**, choose a **When entering Play Mode** option that does not reload the domain.

The price is that static variables are not reset. If you finish a game with `s_score = 500` and press Play again, it starts with 500. This package fixes that.

If you have not changed that setting, you do not need the package: Unity already resets everything, and the attributes do nothing. They do nothing in the built game either.

## Installation

You need Unity 6000.0 or later and the [OpenUPM CLI](https://openupm.com/docs/getting-started-cli.html). From your project folder:

```sh
openupm add com.harryb97.tools.domainreload
```

To install it by git URL instead, see the [repository page](https://github.com/HarryB977/HarryTools#installing-a-package-in-a-project).

If your scripts are inside an assembly definition, add `HarryTools.DomainReload` to its references.

## Reset a variable

Put the attribute above the static variable. There are three ways to write it, and the right one depends on the value you want at the start:

| Write this | The variable starts with | Use it for |
|---|---|---|
| `[ClearOnReload]` | The empty value of its type: `0`, `false`, `null` | Counters that start at 0, events, references to objects |
| `[ClearOnReload(3)]` | The value you write | Variables that do not start at 0 |
| `[ClearOnReload(AssignNewInstance = true)]` | A new, empty object | Lists, dictionaries and your own classes |

All three in a class:

```csharp
// Score.cs
using System;
using System.Collections.Generic;
using HarryTools.DomainReload;

public static class Score {
    [field: ClearOnReload] public static event Action Changed;                           // nobody subscribed
    [ClearOnReload] private static int s_points;                                         // 0
    [ClearOnReload(3)] private static int s_lives = 3;                                   // 3
    [ClearOnReload(AssignNewInstance = true)] private static List<int> s_history = new();   // an empty list

    public static int Points => s_points;
    public static int Lives => s_lives;
    public static int HistoryCount => s_history.Count;

    public static void Add(int _points) {
        s_points += _points;
        s_history.Add(_points);
        Changed?.Invoke();
    }

    public static void LoseLife() {
        s_lives--;
    }
}
```

The value of the attribute and the one after the `=` have to be the same: the attribute is used in the Editor, and the `=` in the built game.

For an `event` or a property with `{ get; set; }`, write `field:` inside the attribute, as in `Changed`.

## Run a method

When giving a value is not enough, put `[ExecuteOnReload]` above a static method without parameters:

```csharp
// TextCache.cs
using System.Collections.Generic;
using HarryTools.DomainReload;

public static class TextCache {
    private static readonly Dictionary<string, string> s_texts = new();

    public static int Count => s_texts.Count;

    public static void Save(string _name, string _text) {
        s_texts[_name] = _text;
    }

    // You do not call it: the Editor does when you press Play
    [ExecuteOnReload]
    private static void Clear() {
        s_texts.Clear();
    }
}
```

It is also the way to empty a `readonly` variable, which `[ClearOnReload]` cannot replace.

The variables are reset first and the methods run after them. Everything happens before the scene starts, so your `Awake` already finds the variables clean.

## If something does not work

**`Attribute 'ClearOnReload' is not valid on this declaration type`.** It is above an `event` or a property. Write `[field: ClearOnReload]`.

**The variable keeps its old value.** Look for a `[DomainReload]` warning in the console. The messages are in Spanish:

| The message says | What to do |
|---|---|
| `... no es estático y se ignora` | The variable or the method is not `static`. The attributes only work with static ones. |
| `... es readonly o const y no se puede limpiar` | Remove `readonly`, or clean it from a method with `[ExecuteOnReload]`. |
| `... tiene parámetros y no se puede ejecutar` | The method of `[ExecuteOnReload]` cannot have parameters. |
| `Fallo al limpiar ...` | The value does not fit the type of the variable, or the type cannot be created empty (it needs a constructor without parameters). |
| `Fallo al ejecutar ...` | Your method failed. The message includes its error. |

**There is no warning and it is still not reset.** The class is generic (`MyClass<T>`). Those are skipped, because there is a different variable for each `T`.
