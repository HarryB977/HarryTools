# HarryTools Scene References

Lets you drag an object of one scene into a variable of another scene, or of an asset.

Unity does not allow this. If a button in the `Interface` scene has to turn on a lamp in the `Map` scene, you cannot drag the lamp into the button. With this package you can: you change the type of the variable, and you drag it as always.

> **Beta:** the API may still change before 1.0.0.

## Do you need it?

| Where the variable is | Where the object is | What to use |
|---|---|---|
| A component of a scene | The same scene | The usual `[SerializeField]`. You do not need this package |
| A component of a scene | Another scene | `SceneRef` |
| An asset, like a ScriptableObject | Any scene | `SceneRef` |

## How it works

When you drag the object, the package gives it an **ID**: a name that is not repeated in the whole project, like `Lamp01`. The variable keeps that identity, and while playing it looks for the object among the loaded scenes.

You will see the ID at the top of the inspector of the object. You can change it whenever you want: the variables that point to it do not break.

**What the package does not include:** it does not load scenes. If the scene of the object is not loaded, the object does not exist and the variable gives you `null`.

## Installation

You need Unity 6000.0 or later and the [OpenUPM CLI](https://openupm.com/docs/getting-started-cli.html). From your project folder:

```sh
openupm add com.harryb97.tools.scenerefs@1.0.0-beta.2
```

This also installs the other packages it depends on. To install it by git URL instead, see the [reference](REFERENCE.md#installing-by-git-url).

If your scripts are inside an assembly definition, add `HarryTools.SceneRefs` to its references.

## Getting started

### 1. Write the variable

```csharp
// LampButton.cs
using HarryTools.SceneRefs;
using UnityEngine;

public class LampButton : MonoBehaviour {
    [SerializeField] private SceneRef<Light> m_lamp;

    // Connect it to a button
    public void Toggle() {
        Light _lamp = m_lamp.Value;   // the light, or null if its scene is not loaded
        if (_lamp == null) return;
        _lamp.enabled = !_lamp.enabled;
    }
}
```

Between `< >` goes what you want to receive: any component, or `GameObject` for the whole object.

### 2. Drag the object

1. Open both scenes at the same time: with the first one open, drag the second one from the project to the Hierarchy window.
2. Select the object with `LampButton` and drag the light of the other scene to **Lamp**.
3. Save both scenes.

The variable shows the object, its ID and its scene: `Lamp01 · Map`.

If you do not want to open the other scene, press the **▾** button of the variable. It shows all the objects of the project that already have an ID, also those of closed scenes.

### 3. Try it

Press Play with both scenes open, and press the button: the light of the other scene turns on and off.

## Use it from an asset

It is the same variable. Here, an asset that says where the player appears in each level:

```csharp
// LevelInfo.cs
using HarryTools.SceneRefs;
using UnityEngine;

[CreateAssetMenu(menuName = "Level Info")]
public class LevelInfo : ScriptableObject {
    [SerializeField] private SceneRef<Transform> m_start;

    // Call it when the scene of the level has loaded
    public void Place(Transform _player) {
        Transform _start = m_start.Value;
        if (_start != null) _player.position = _start.position;
    }
}
```

## When to read the value

Use `Value` when you need the object, as in the examples, and not in `Awake` or `OnEnable`. If several scenes are loaded at the same time, in `Awake` the other one may not be ready yet. In `Start` it already is, if they were loaded together.

There is no cost in keeping a `SceneRef` and reading `Value` several times.

Two different cases give `null`. To tell them apart there is `IsAssigned`:

| | `IsAssigned` | `Value` |
|---|---|---|
| You have not dragged anything | `false` | `null` |
| There is an object, but its scene is not loaded, or it was destroyed | `true` | `null` |

## Objects created while playing

An object created with `Instantiate` is not in any scene beforehand, so it has no ID and you cannot drag it. Normally you keep it in a variable of your script, and that is enough.

If other scenes have to find it, give it an ID from code and look for it with the same text:

```csharp
// BossSpawner.cs
using HarryTools.SceneRefs;
using UnityEngine;

public class BossSpawner : MonoBehaviour {
    public const string BossId = "Boss";   // the ID that the created object will have

    [SerializeField] private GameObject m_prefab;

    // Call it when the fight begins
    public void Spawn() {
        GameObject _boss = Instantiate(m_prefab);
        SceneRefs.Assign(_boss, BossId);
    }
}
```

```csharp
// BossHealthBar.cs
using HarryTools.SceneRefs;
using UnityEngine;

public class BossHealthBar : MonoBehaviour {
    // Call it when the fight has begun
    public void Show() {
        if (SceneRefs.TryFind(BossSpawner.BossId, out Transform _boss)) {
            Debug.Log("Boss found at " + _boss.position);
        }
    }
}
```

| Method | What it does |
|---|---|
| `SceneRefs.Assign(object, "Boss")` | Gives an ID to an object. `false` if another one already has it |
| `SceneRefs.Find("Boss")` | Gives you the object with that ID, or `null` |
| `SceneRefs.TryFind("Boss", out Light light)` | Gives you one of its components. `false` if it does not find it |

The text is the ID that appears in the inspector of the object. For the objects that you place in the scene, use `SceneRef` instead: you drag them, and there is no text to misspell.

## The ID in the inspector

Below the tag and the layer, each object has a row:

| What you see | What it does |
|---|---|
| **Add ID** | The object has no ID. Press it to give it one. Normally you do not need to: it is added when you drag it |
| `Lamp01` | Its ID. You can write another one |
| **⟳** | Gives it a new identity. The variables that pointed to it **stop working** |
| **✕** | Removes the ID |

When you duplicate an object, the copy receives the next ID: `Lamp02`.

## If something does not work

**Play does not start: `Play blocked: ... scene id conflict(s)`.** Two objects have the same ID. It usually happens when you duplicate a whole scene. Select the asset `Assets/HarryTools/SceneRefs/SceneIdIndex`, look for the new scene and press **Regenerate IDs in scene**.

**`Value` is `null`.** The scene of the object is not loaded, you read it in `Awake`, or the object was destroyed. The console shows a warning with its last known ID and scene.

**The variable shows `missing` in red.** The object was deleted, or it was copied and pasted in another scene. To move an object between scenes, drag it in the Hierarchy window, and it keeps its identity.

**The object created again does not connect.** Deleting an object and creating another one with the same ID does not repair the variable: drag the new one.

**The ID disappears from a prefab.** The prefabs of the project have no ID, only their copies in a scene do.

**The **▾** list does not show an object.** It has no ID yet, or its scene changed outside Unity. Use **Tools > HarryTools > SceneRefs > Rebuild Id Index**.

**I use git.** Upload the `SceneIdIndex` asset with the project. If it has a merge conflict, keep any version and use **Rebuild Id Index**.

**`'SceneRefs' is a namespace but is used like a type`.** It happens in code inside a `HarryTools.*` namespace. Write `HarryTools.SceneRefs.SceneRefs`.

## More

The [reference](REFERENCE.md) has every rule: what is stored in each variable, prefabs, duplicates, teamwork with git and what blocks the build.
