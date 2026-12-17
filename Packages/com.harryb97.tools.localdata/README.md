# HarryTools Local Data

Saves your data in a file on the player's device and loads it back.

You write a class with what you want to keep, and call `OverwriteData` to save it and `LoadData` to read it. It is enough for a save game, the options or a record table.

## How it works

Each save is a text file in JSON format, inside the folder that Unity reserves for your game on each device. You decide two names, the folder and the file:

```text
OverwriteData(data, "Saves", "Slot1")   ->   <folder of your game>/Saves/Slot1.json
```

The folder is created the first time, and the `.json` ending is added for you.

**What the package does not include:** it does not save on its own, it does not encrypt the file and it does not upload it anywhere. The player can open it and change it.

## Installation

You need Unity 6000.0 or later and the [OpenUPM CLI](https://openupm.com/docs/getting-started-cli.html). From your project folder:

```sh
openupm add com.harryb97.tools.localdata
```

This also installs UniTask and the other package it depends on. To install it by git URL instead, see the [repository page](https://github.com/HarryB977/HarryTools#installing-a-package-in-a-project).

If your scripts are inside an assembly definition, add `HarryTools.LocalData` and `UniTask` to its references.

## Getting started

### 1. Write what you want to save

```csharp
// SaveData.cs
using System;
using System.Collections.Generic;

[Serializable]   // without this line nothing is saved
public class SaveData {
    public int coins;
    public int level = 1;   // the value of a new game
    public List<string> items = new();
}
```

The variables have to be `public`, or have `[SerializeField]`.

### 2. Save and load

Keep the names in a single script, so the rest of your game never writes them:

```csharp
// SaveGame.cs
using Cysharp.Threading.Tasks;
using HarryTools.LocalData;

public static class SaveGame {
    private const string Folder = "Saves";   // the folder where the files are
    private const string File = "Slot1";     // the name of the file, without .json

    // The data of the current game. Your scripts read it and change it
    public static SaveData Data { get; private set; } = new();

    public static async UniTask Save() {
        await LocalDataSystem.OverwriteData(Data, Folder, File);
    }

    public static async UniTask Load() {
        Data = await LocalDataSystem.LoadData<SaveData>(Folder, File);
        Data ??= new SaveData();   // there was no file: start a new game
    }

    public static async UniTask Delete() {
        await LocalDataSystem.RemoveData(Folder, File);
        Data = new SaveData();
    }

    public static bool Exists() {
        return LocalDataSystem.CheckData(Folder, File);
    }
}
```

### 3. Use it from your menu

```csharp
// MainMenu.cs
using Cysharp.Threading.Tasks;
using UnityEngine;

public class MainMenu : MonoBehaviour {
    [SerializeField] private GameObject m_continueButton;

    private void Start() {
        m_continueButton.SetActive(SaveGame.Exists());   // only if there is a saved game
    }

    // Connect it to the "Continue" button
    public void Continue() {
        ContinueAsync().Forget();
    }

    private async UniTaskVoid ContinueAsync() {
        await SaveGame.Load();   // waits until the file has been read
        Debug.Log("Coins: " + SaveGame.Data.coins);
    }
}
```

And from any script that changes something:

```csharp
// Coin.cs
using Cysharp.Threading.Tasks;
using UnityEngine;

public class Coin : MonoBehaviour {
    // Call it when the player takes the coin
    public void Take() {
        SaveGame.Data.coins++;
        SaveGame.Save().Forget();
        Destroy(gameObject);
    }
}
```

Reading and writing take a moment, so these methods are not instant:

- `await` waits until it has finished. Use it when the next line needs the data, as in `Continue`.
- `.Forget()` starts it and does not wait. Use it when nothing depends on the result, as in `Take`.

## Use several save slots

Give each slot its own file name:

```csharp
// SaveSlots.cs
using Cysharp.Threading.Tasks;
using HarryTools.LocalData;

public static class SaveSlots {
    private const string Folder = "Saves";

    public static UniTask<bool> Save(SaveData _data, int _slot) {
        return LocalDataSystem.OverwriteData(_data, Folder, FileName(_slot));
    }

    public static UniTask<SaveData> Load(int _slot) {
        return LocalDataSystem.LoadData<SaveData>(Folder, FileName(_slot));
    }

    private static string FileName(int _slot) {
        return "Slot" + _slot;   // Slot1, Slot2...
    }
}
```

Use other files for things that do not belong to a game, like the options. That way, deleting a game does not delete them.

## What you will use most

All of them are in `LocalDataSystem`. The two texts are always the folder and the name of the file:

| Method | What it does | What it gives you |
|---|---|---|
| `OverwriteData(data, folder, file)` | Saves. If the file exists, it is replaced. | `false` if it could not be written |
| `SaveData(data, folder, file)` | Saves only if the file does not exist yet. | `false` if it already existed or could not be written |
| `LoadData<SaveData>(folder, file)` | Reads the file. Between `< >` goes your class. | Your data, or `null` if there is no file or it is damaged |
| `RemoveData(folder, file)` | Deletes the file. | `false` if it did not exist or could not be deleted |
| `CheckData(folder, file)` | Looks for the file. It is instant, without `await`. | `true` if it exists |
| `CheckDirectory(folder)` | Looks for the folder. It is instant, without `await`. | `true` if it exists |

## What can be saved

It uses Unity's `JsonUtility`, so the rules are the same as for the variables of the inspector:

| Can be saved | Cannot be saved |
|---|---|
| Numbers, texts, `bool`, enums | Dictionaries |
| `Vector3`, `Color` and similar | Properties (`{ get; set; }`) |
| Lists and arrays | A list on its own: put it inside a class |
| Other classes of yours with `[Serializable]` | Objects of the scene, prefabs, sprites |

For the last case, save something that lets you find it again, like its name or its number in a list.

**When you add a variable in an update of your game**, old files still load. The new variable keeps the value it has in the class, so give it a sensible one. If you rename a variable, its old value is lost.

## If something does not work

**Everything is empty after loading.** The class needs `[Serializable]`, and its variables have to be `public` or have `[SerializeField]`.

**`SaveData` does not save my changes.** It never replaces a file. Use `OverwriteData`.

**`NullReferenceException` after loading.** There was no file and `LoadData` gave you `null`. Add the `??= new SaveData()` line of the example.

**I want to see the file.** Write `Debug.Log(Application.persistentDataPath);` in any script: that is the folder of your game.

**`Ha ocurrido un error al intentar guardar los datos` or `No se han podido leer los datos` in the console.** The file could not be written or read. The message ends with the reason. Check that the names do not have characters like `:` or `?`.

**`Forget` or `await` gives a compile error.** Add `using Cysharp.Threading.Tasks;` at the top of the file. If you use assembly definitions, add `UniTask` to the references.

## Sample

In **Package Manager > HarryTools Local Data > Samples**, import **Local Data Sample**. Add its `LocalDataManager` component to an object, press Play and open the menu of the component (right click on its title) to save, load and delete a test file.
