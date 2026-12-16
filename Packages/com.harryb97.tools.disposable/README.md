# HarryTools Disposable

Empties your static variables when you stop playing in the Editor, so the next time you press Play they do not keep old data.

You mark a static method with `[StaticDispose]`, and the Editor calls it for you.

## Do you need it?

Static variables belong to the class, not to an object. If **domain reload** is disabled (**Edit > Project Settings > Editor > Enter Play Mode Settings**), Unity does not empty them between one Play and the next: a list that had 10 elements still has those 10 elements, already destroyed.

There are two HarryTools packages for this:

| Package | When it acts | Choose it when |
|---|---|---|
| **Disposable** (this one) | When Play Mode starts and ends | You want to free something as soon as you stop playing |
| [**Domain Reload**](https://github.com/HarryB977/HarryTools/tree/main/Packages/com.harryb97.tools.domainreload) | When Play Mode starts, only if domain reload is disabled | You only need your variables to start clean. This is the usual case |

Neither of them does anything in the built game.

## Installation

You need Unity 6000.0 or later and the [OpenUPM CLI](https://openupm.com/docs/getting-started-cli.html). From your project folder:

```sh
openupm add com.harryb97.tools.disposable
```

To install it by git URL instead, see the [repository page](https://github.com/HarryB977/HarryTools#installing-a-package-in-a-project).

If your scripts are inside an assembly definition, add `HarryTools.Disposable` to its references.

## How to use it

Write a static method without parameters that cleans the data, and put `[StaticDispose]` above it:

```csharp
// Enemy.cs
using System.Collections.Generic;
using HarryTools.Disposable;
using UnityEngine;

public class Enemy : MonoBehaviour {
    private static readonly List<Enemy> s_all = new();

    private void OnEnable() {
        s_all.Add(this);
    }

    private void OnDisable() {
        s_all.Remove(this);
    }

    // You do not call it: the Editor does
    [StaticDispose]
    private static void ClearList() {
        s_all.Clear();
    }
}
```

There is nothing to add to the scene and nothing to configure. The method can be `private`, and it works in any class, not only in components.

## Good to know

- The method is called **three times** in each Play: just before entering Play Mode, when you press Stop and when the Editor is back in Edit Mode. Write it so that calling it twice does no harm, like emptying a list.
- When you press Stop, it is called **before** the `OnDisable` and `OnDestroy` of your objects.

## If something does not work

**My method is not called.** Check that it is `static` and has no parameters. Methods with parameters are ignored, and the console does not say so.

**It is not called in the built game.** That is expected: it only acts in the Editor. A built game always starts with its static variables clean.
