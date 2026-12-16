# HarryTools Logger

Writes messages in the Unity console with a color and a category, and removes them from the final version of your game.

`Debug.Log("Game saved")` becomes `Logger.Log("Save", "Game saved")`, and the console shows:

> **[Save]** Game saved

Information is white, warnings are yellow and errors are red. In a release build the messages are not written.

## Installation

You need Unity 6000.0 or later and the [OpenUPM CLI](https://openupm.com/docs/getting-started-cli.html). From your project folder:

```sh
openupm add com.harryb97.tools.logger
```

To install it by git URL instead, see the [repository page](https://github.com/HarryB977/HarryTools#installing-a-package-in-a-project).

If your scripts are inside an assembly definition, add `HarryTools.Logger` to its references.

## How to use it

```csharp
// SaveButton.cs
using UnityEngine;
using Logger = HarryTools.LoggerTool.Logger;   // needed: Unity has another class called Logger

public class SaveButton : MonoBehaviour {
    private const string Category = "Save";

    // Connect it to a button
    public void Save() {
        Logger.Log(Category, "Game saved");
    }
}
```

The first text is the **category**: a word of your choice that appears in bold before the message. It does not have to exist anywhere else. It is there so you can find your messages: write `[Save]` in the search box of the console and only those are shown.

There are three methods, one for each type of message:

| Method | Color | For |
|---|---|---|
| `Logger.Log(category, message)` | White | Things that work as expected |
| `Logger.LogWarning(category, message)` | Yellow | Something is odd, but the game continues |
| `Logger.LogError(category, message)` | Red | Something has failed |

## Which builds show the messages

| Where | Messages |
|---|---|
| Editor | Yes |
| Build with **Development Build** enabled | Yes |
| Build without **Development Build** | No |

You do not have to do anything for this to work.

The plain `Debug.Log` calls, yours and those of other packages, are still written in a release build. To turn those off too, call `Logger.Initialize()` once when the game starts:

```csharp
// Boot.cs
using UnityEngine;
using Logger = HarryTools.LoggerTool.Logger;

public class Boot : MonoBehaviour {
    private void Awake() {
        Logger.Initialize();   // in a release build, nothing writes in the log from here on
    }
}
```

Think about it before you do it: errors are turned off too, so the log of a player will not help you find a problem.

## Messages without a category, with a format or with an exception

`Logger` uses another class of the package, `Console`, which has more variants. It is in the `UnityEngine` namespace, so you already have it wherever you use Unity.

```csharp
// ConsoleExamples.cs
using UnityEngine;

public class ConsoleExamples : MonoBehaviour {
    private void Start() {
        Console.Log("A message without a category");
        Console.Log("Save", transform.position);                 // any value, not only text
        Console.LogFormat("Save", "Slot {0} of {1}", 1, 3);      // [Save] Slot 1 of 3
        Console.LogException("Save", new System.Exception("The file is damaged"));
    }
}
```

| Method | Also as | What it writes |
|---|---|---|
| `Log` | `LogWarning`, `LogError` | A value or a text |
| `LogFormat` | `LogWarningFormat`, `LogErrorFormat` | A text with `{0}`, `{1}`... replaced by the values that follow |
| `LogException` | | The message of an exception, in red. It does not include the line where it happened; for that, use Unity's `Debug.LogException` |

All of them can be called with a category first or without it.

One case to watch: `LogFormat("Slot {0}", "A")`, with two texts, is read as a category and a message. When the first value is a text, always give the category.

## If something does not work

**`'Logger' is an ambiguous reference`.** Add the line `using Logger = HarryTools.LoggerTool.Logger;` at the top of the file.

**`'Console' is an ambiguous reference`.** The file also has `using System;`, which has its own `Console`. Add `using Console = UnityEngine.Console;`.

**My messages do not appear in a build.** Enable **Development Build** in the build window.

**A double click on a message opens the code of the package instead of mine.** The message passes through the package. Select it and use the links in the lower part of the console to go to your line.
