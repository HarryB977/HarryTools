# HarryTools Flags

Remembers yes-or-no things about your game, like "the door is open" or "the player has the key", also when you change scene.

You create each one with a name in a window, and you choose it from a list wherever you need it. One script turns it on, and another one, in any scene, looks at it.

> **Beta:** the API may still change before 1.0.0.

## How it works

Each of these things is a **flag**. It can only be **set** (yes) or **cleared** (no).

There are two types:

| Type | Who can use it | Example |
|---|---|---|
| **Global** | The whole game | The player has the key |
| **Local** | Only its scene | The chest of this room is open |

With local flags, five scenes can have their own `Chest01` without mixing them up.

**What the package does not include:** there are only yes-or-no values, not numbers or texts. And they are not saved when the game closes unless you ask for it: see [Save the flags](#save-the-flags).

## Installation

You need Unity 6000.0 or later and the [OpenUPM CLI](https://openupm.com/docs/getting-started-cli.html). From your project folder:

```sh
openupm add com.harryb97.tools.flags@1.0.0-beta.2
```

This also installs UniTask and the other packages it depends on. To install it by git URL instead, see the [reference](REFERENCE.md#installing-by-git-url).

If your scripts are inside an assembly definition, add `HarryTools.Flags` to its references, and `UniTask` if you save them.

## Getting started

You will make a switch that opens a door.

### 1. Create the flag

1. Open **Window > HarryTools > Flags**.
2. Press **+ Global** and call it `DoorOpen`. The name can have letters, numbers and `_`.

### 2. The one that changes it

```csharp
// Switch.cs
using HarryTools.Flags;
using UnityEngine;

public class Switch : MonoBehaviour {
    [SerializeField] private FlagRef m_flag;

    // Connect it to a button
    public void Press() {
        m_flag.Set(this);
    }
}
```

`FlagRef` is the variable that keeps a flag. Add the component to an object, and in **Flag** choose `DoorOpen` from the list. You never write the name.

`this` is optional. It is there so the window can show you which object changed the flag.

### 3. The one that looks at it

```csharp
// Door.cs
using HarryTools.Flags;
using UnityEngine;

public class Door : MonoBehaviour {
    [SerializeField] private FlagRef m_flag;
    [SerializeField] private GameObject m_closedDoor;   // the object that blocks the way

    private void OnEnable() {
        m_flag.Subscribe(OnFlagChanged);
        Refresh();   // the flag may have changed before this scene was loaded
    }

    private void OnDisable() {
        m_flag.Unsubscribe(OnFlagChanged);
    }

    // It is called when the flag changes
    private void OnFlagChanged(FlagChange _change) {
        Refresh();
    }

    private void Refresh() {
        m_closedDoor.SetActive(!m_flag.IsSet);
    }
}
```

Add it to another object, choose the same flag and assign the object that blocks the way.

### 4. Try it

Press Play and the button: the door disappears. Leave the **Flags** window open: the box of `DoorOpen` is checked, and you can change it by hand to see how the door reacts.

Both can be in different scenes. When you enter the scene of the door, `Refresh` reads the flag and leaves it open or closed.

## The same without code

The **Flag Listener** component (**HarryTools > Flags > Flag Listener**) does the job of `Door`. You choose a flag and what happens, with the actions of [HarryTools Actions](https://github.com/HarryB977/HarryTools/tree/main/Packages/com.harryb97.tools.actions):

| List | When it runs | What to put in it |
|---|---|---|
| **On Apply Set** | When the scene is loaded and the flag was already set | The door, already open |
| **On Apply Cleared** | When the scene is loaded and the flag was cleared | The door, already closed |
| **On Change Set** | When the flag is set while you are there | The animation of opening |
| **On Change Cleared** | When the flag is cleared while you are there | The animation of closing |

If you do not need an animation, fill only the two **On Apply** lists: they are also used when the flag changes.

You can also use flags inside any list of actions or conditions: the **Set Flag**, **Clear Flag** and **Toggle Flag** actions, and the **Flag Is Set** condition. They are in the **Flags** group.

## Save the flags

If you do nothing, the flags go back to their starting value when the game closes.

### If your game does not save anything yet

```csharp
// FlagSave.cs
using Cysharp.Threading.Tasks;
using HarryTools.Flags;
using UnityEngine;

public class FlagSave : MonoBehaviour {
    private const string Folder = "Saves";   // the folder where the file is
    private const string File = "Flags";     // the name of the file, without ending

    // Connect it to a "Save" button
    public void Save() {
        FlagsLocalSave.SaveAsync(Folder, File).Forget();
    }

    // Connect it to a "Continue" button
    public void Load() {
        FlagsLocalSave.LoadAsync(Folder, File).Forget();
    }

    // Connect it to a "New game" button
    public void NewGame() {
        Flags.ResetAll();   // all the flags go back to their starting value
    }
}
```

### If your game already has a save file

Put the flags inside your own data. `Flags.Capture()` gives you all of them in an object that can be saved, and `Flags.Restore(...)` puts them back:

```csharp
// GameData.cs
using System;
using HarryTools.Flags;

[Serializable]
public class GameData {
    public int coins;
    public FlagSnapshot flags;

    // Call it before writing the file
    public void CollectFlags() {
        flags = Flags.Capture();
    }

    // Call it after reading the file
    public void ApplyFlags() {
        Flags.Restore(flags);
    }
}
```

When flags are loaded, `Subscribe` and **Flag Listener** are notified, so the doors are placed on their own.

## The Flags window

**Window > HarryTools > Flags** shows all the flags, grouped by scene.

- **The box**: without playing, it is the starting value of the flag. While playing, it is the current one.
- **Rename**: change the name whenever you want. Nothing breaks: neither the scenes nor the saved games.
- **The uses**: when you select a flag, it shows which objects change it and which ones read it. Click one to go to it.
- **The history**: while playing, it shows each change, with its time and who made it.
- **The warnings**: for example, a flag that someone reads but nobody sets.

## What you will use most

On your `FlagRef`:

| Member | What it does |
|---|---|
| `IsSet` | `true` if it is set |
| `Set(this)` | Sets it |
| `Clear(this)` | Clears it |
| `Toggle(this)` | Changes it to the opposite |
| `SetValue(true, this)` | Sets it or clears it, depending on the value |
| `Subscribe(method)` / `Unsubscribe(method)` | Calls your method when it changes / stops calling it |

On `Flags`, for all of them at once:

| Member | What it does |
|---|---|
| `Capture()` | Gives you all the flags to save them |
| `Restore(snapshot)` | Puts back the saved ones |
| `ResetAll()` | All go back to their starting value |

If you set a flag that was already set, nothing happens and nobody is notified.

## If something does not work

**The list does not show my flag.** It is local to another scene. From an object you can only choose the global flags and those of its own scene. From an asset or a prefab of the project, only the global ones.

**The flag appears in red.** It was deleted, or it belongs to another scene. This happens when you move or copy an object to another scene. Choose it again.

**The door does not react when entering the scene.** Reading the flag is missing: call `Refresh()` in `OnEnable`, as in the example. `Subscribe` only notifies changes from then on.

**`No FlagDatabase found in a Resources folder` in the console.** You have not created any flag yet, or the asset `FlagDatabase` was moved out of its `Resources` folder.

**Play does not start: `Play blocked: ... flag database conflict(s)`.** There are two flags with the same name in the same group, which usually comes from merging branches in git. Rename one in the window.

**The flags are not kept after closing the game.** They have to be saved: see [Save the flags](#save-the-flags).

**The uses in the window are not up to date.** Use **Tools > HarryTools > Flags > Rebuild Usage Index**.

## More

The [reference](REFERENCE.md) has every rule: what each change notifies, what is stored in a saved game, the usage index, and what blocks Play and the build.
