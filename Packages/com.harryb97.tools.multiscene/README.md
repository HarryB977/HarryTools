# HarryTools MultiScene

Loads several scenes at once, as a group, and replaces them with another group when you ask for it.

Instead of one big scene for a level, you can have three: the map, the enemies and the interface. They can be edited separately, and the interface can be used in all the levels. This package loads the three together and gives you a loading screen.

## How it works

You create a list of **scene groups** in an asset. Each group has a name and its scenes:

| Group | Scenes |
|---|---|
| `Menu` | Menu |
| `Level1` | Map1, Enemies1, Interface |
| `Level2` | Map2, Enemies2, Interface |

One object, the **Scene Loader**, is always present. When you tell it to load `Level2`, it closes the scenes of the current group and opens those of the new one.

**What the package does not include:** it does not decide when to change (that is up to you, with a button or a script), and it does not have a ready-made loading screen, only what you need to make yours.

> If your game has only one scene at a time and what you need is to organize menu, gameplay and pause, look at [HarryTools Game Flow](https://github.com/HarryB977/HarryTools/tree/main/Packages/com.harryb97.tools.gameflow).

## Installation

You need Unity 6000.0 or later and the [OpenUPM CLI](https://openupm.com/docs/getting-started-cli.html). From your project folder:

```sh
openupm add com.harryb97.tools.multiscene
```

This also installs Addressables, UniTask and the other packages it depends on. To install it by git URL instead, see the [reference](REFERENCE.md#installing-by-git-url).

If your scripts are inside an assembly definition, add `HarryTools.MultiScene`, `HarryUtils` and `UniTask` to its references.

## Getting started

At the end of these steps you will have a menu with a button that loads a level made of two scenes.

### 1. Create the scenes

Create four scenes: `Boot`, `Menu`, `Map` and `Interface`. Add them to the scene list in **File > Build Profiles**, with `Boot` first.

`Boot` is loaded once, when the game starts, and is never closed. Do not put it in any group.

### 2. Create the groups

1. In the project, create the asset with **Assets > Create > HarryTools > MultiScene > Scene Groups Config**.
2. In **Scene Groups**, add two groups:

| Group Name | Active Scene | Scenes |
|---|---|---|
| `Menu` | Menu | Menu |
| `Level` | Map | Map, Interface |

The scenes are dragged from the project. Next to each one you have to see **Build**; if you see **Not loadable**, the scene is missing from the list of step 1.

**Active Scene** is the scene where new objects are created, and the one whose lighting is used. Choose the one of the map.

### 3. Add the loader

In the `Boot` scene, create an empty object, add the **Scene Loader** component and assign the asset in **Scene Groups Config**.

### 4. Load the groups

Write the names of the groups in one script, so you do not repeat them:

```csharp
// SceneGroups.cs
public static class SceneGroups {
    // The same texts as in Group Name
    public const string Menu = "Menu";
    public const string Level = "Level";
}
```

The first group is loaded from the `Boot` scene. Add this component to the same object:

```csharp
// Boot.cs
using HarryTools.MultiScene;
using UnityEngine;

public class Boot : MonoBehaviour {
    private void Start() {
        SceneLoader.Instance.LoadSceneGroup(SceneGroups.Menu);
    }
}
```

And the level, from a button of the `Menu` scene:

```csharp
// PlayButton.cs
using HarryTools.MultiScene;
using UnityEngine;

public class PlayButton : MonoBehaviour {
    // Connect it to the button
    public void Play() {
        SceneLoader.Instance.LoadSceneGroup(SceneGroups.Level);
    }
}
```

### 5. Try it

Open the `Boot` scene and press Play: `Menu` is loaded. Press the button: `Menu` closes, and `Map` and `Interface` open.

Leave only one **Audio Listener** and one **Event System** among the scenes that are open at the same time, or Unity will show a warning.

## Show a loading screen

Write your own loader, which inherits from `SceneLoader`. It has a method that runs before loading and another one that runs after:

```csharp
// GameSceneLoader.cs
using HarryTools.MultiScene;
using UnityEngine;
using UnityEngine.UI;

public class GameSceneLoader : SceneLoader {
    [SerializeField] private GameObject m_panel;
    [SerializeField] private Slider m_bar;

    protected override void BeforeLoadSceneGroup() {
        m_panel.SetActive(true);
    }

    protected override void AfterLoadSceneGroup() {
        m_panel.SetActive(false);
    }

    private void Update() {
        m_bar.value = TargetProgress;   // how much has been loaded, from 0 to 1
    }
}
```

1. In the `Boot` scene, remove **Scene Loader** from the object, add `GameSceneLoader` and assign the asset again.
2. Create a canvas in `Boot`, with a panel and a slider inside. Turn the panel off and assign both.

The rest of your scripts do not change: `SceneLoader.Instance` finds it just the same.

### Change how long it lasts

A small level loads so fast that the screen would only blink. That is why it waits 0.35 seconds before loading and another 0.35 after. You can change both in each load:

```csharp
// LongLoadButton.cs
using HarryTools.MultiScene;
using UnityEngine;

public class LongLoadButton : MonoBehaviour {
    // Connect it to a button
    public void Play() {
        SceneLoader.Instance.LoadSceneGroup(SceneGroups.Level, new SceneLoader.Properties {
            delayBeforeLoading = 0.5f,   // time for the screen to appear
            delayAfterLoading = 1f       // time that it stays when everything is ready
        });
    }
}
```

They are real seconds: they also pass when the game is paused with `Time.timeScale = 0`.

## Keep a scene open between groups

In the level example, going from `Level1` to `Level2` closes `Interface` and opens it again. To keep it open, set its **Type** to **Tool** in the group.

| Type | When changing group |
|---|---|
| **Default** | The scene is closed |
| **Tool** | The scene stays open. If the next group also has it, it is not loaded again |

A **Tool** scene stays open in **all** the groups that come later, also in the menu. The package does not close it: if you do not want it there, close it with Unity's `SceneManager.UnloadSceneAsync`.

## Do something when a group has loaded

### From a script

Wait for the load with `await` and write what comes next:

```csharp
// LevelStarter.cs
using Cysharp.Threading.Tasks;
using HarryTools.MultiScene;
using UnityEngine;

public class LevelStarter : MonoBehaviour {
    // Connect it to a button. This object has to be in the Boot scene, so that it is not closed
    public void Play() {
        PlayAsync().Forget();
    }

    private async UniTaskVoid PlayAsync() {
        await SceneLoader.Instance.LoadSceneGroupAsync(SceneGroups.Level);
        Debug.Log("The level is ready");
    }
}
```

### From any object, for every load

Use the events of the loader:

```csharp
// LoadLog.cs
using HarryTools.MultiScene;
using UnityEngine;

public class LoadLog : MonoBehaviour {
    private SceneGroupHelper m_groups;

    private void OnEnable() {
        m_groups = SceneLoader.Instance.sceneGroupManager;
        m_groups.OnSceneLoaded += OnScene;
        m_groups.OnSceneGroupLoaded += OnGroup;
    }

    private void OnDisable() {
        m_groups.OnSceneLoaded -= OnScene;
        m_groups.OnSceneGroupLoaded -= OnGroup;
    }

    // When each scene has loaded. It receives the name of the scene
    private void OnScene(string _sceneName) {
        Debug.Log("Scene ready: " + _sceneName);
    }

    // When all the scenes of the group have loaded
    private void OnGroup() {
        Debug.Log("Group ready");
    }
}
```

### From the asset, for one group

If each group needs something different, like its own music, write it as a class and choose it in the group, without more code:

```csharp
// LogAction.cs
using System;
using HarryTools.MultiScene;
using UnityEngine;

[Serializable]
public class LogAction : SceneGroup.ISceneAction {
    [SerializeField] private string m_message = "Welcome";

    public void OnSceneLoaded(string _sceneName) { }

    public void OnSceneGroupLoaded() {
        Debug.Log(m_message);
    }
}
```

In the asset, add an element in **Scene Actions** of the group and choose **Log Action** from the list. Its **Message** appears below.

## Use a scene in your own scripts

`SceneReference` is a variable that keeps a scene. You drag it in the inspector, so there is no name to misspell, and it still works if you rename the scene:

```csharp
// Door.cs
using HarryTools.MultiScene;
using UnityEngine;
using UnityEngine.SceneManagement;

public class Door : MonoBehaviour {
    [SerializeField] private SceneReference m_scene;

    // Connect it to a button, or call it when the player enters
    public void Enter() {
        SceneManager.LoadScene(m_scene.Name);
    }
}
```

## What you will use most

On `SceneLoader.Instance`:

| Member | What it does |
|---|---|
| `LoadSceneGroup("Name")` | Loads a group and does not wait. The text is its **Group Name** |
| `LoadSceneGroup(0)` | The same, with its position in the asset. The first one is 0 |
| `await LoadSceneGroupAsync("Name")` | Loads it and waits until it finishes |
| `sceneGroupManager` | Has the events `OnSceneLoaded`, `OnSceneUnloaded` and `OnSceneGroupLoaded` |

In your class, if it inherits from `SceneLoader`:

| Member | What it is |
|---|---|
| `BeforeLoadSceneGroup()` | Runs before loading |
| `AfterLoadSceneGroup()` | Runs when everything is ready |
| `TargetProgress` | How much has been loaded, from 0 to 1 |

## If something does not work

The messages of the console are in Spanish.

**`No existe el grupo de escenas: ...`.** There is no group with that name. Compare it with **Group Name** in the asset.

**`La escena '...' no está en la build ni es un Addressable`.** Add the scene to the list of **File > Build Profiles**.

**`[Singleton Critical Error] Se solicitó '...SceneLoader' pero no existe en la escena`.** There is no Scene Loader. You pressed Play in a scene other than `Boot`.

**The loading stops halfway and the screen stays visible.** The object with the loader is in a scene that has been closed. It has to be in `Boot`, and `Boot` cannot be in any group.

**The level is darker or has another sky.** The lighting comes from the **Active Scene** of the group.

**The bar goes back or does not move.** Check that the **Min Value** and **Max Value** of the slider are 0 and 1.

## More

The [reference](REFERENCE.md) has the rest: scenes in Addressables, loading groups without the Scene Loader, the exact order of a load and the details of `SceneReference`.
