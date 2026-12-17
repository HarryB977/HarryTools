# HarryTools Addressables Tool

Loads sprites, sounds, prefabs and other assets when you need them, using Unity's Addressables with fewer lines.

## Do you need it?

When a scene has a reference to an asset, Unity loads it with the scene and keeps it in memory. With **Addressables** you decide when it is loaded and when it is released, and the asset can even be downloaded after installing the game.

Unity's package already does this. This one adds short methods that you can wait for with `await`, and a way to load everything that has the same label.

**What the package does not include:** it does not release anything on its own. Everything you load, you have to release.

## Installation

You need Unity 6000.0 or later and the [OpenUPM CLI](https://openupm.com/docs/getting-started-cli.html). From your project folder:

```sh
openupm add com.harryb97.tools.addressablestool
```

This also installs Addressables, UniTask and the other package it depends on. To install it by git URL instead, see the [repository page](https://github.com/HarryB977/HarryTools#installing-a-package-in-a-project).

If your scripts are inside an assembly definition, add `HarryTools.Addressables`, `UniTask`, `Unity.Addressables` and `Unity.ResourceManager` to its references.

## Getting started

### 1. Mark the asset

1. Open **Window > Asset Management > Addressables > Groups**. The first time, press **Create Addressables Settings**.
2. Select a sprite in the project and enable **Addressable** at the top of the inspector.

### 2. Load it and show it

```csharp
// IconImage.cs
using Cysharp.Threading.Tasks;
using HarryTools.AddressablesTool;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;
using UnityEngine.UI;

public class IconImage : MonoBehaviour {
    [SerializeField] private AssetReferenceSprite m_icon;   // choose it in the inspector
    [SerializeField] private Image m_image;

    private AsyncOperationHandle<Sprite> m_handle;

    private void Start() {
        Load().Forget();
    }

    private async UniTaskVoid Load() {
        Sprite _sprite;
        (_sprite, m_handle) = await AddressableSystem.LoadAsset<Sprite>(m_icon);
        m_image.sprite = _sprite;
    }

    private void OnDestroy() {
        if (m_handle.IsValid()) Addressables.Release(m_handle);
    }
}
```

Add it to an object, choose the sprite in **Icon** and press Play.

`LoadAsset` gives you two things:

- **The asset**, ready to use. Between `< >` goes its type.
- **The handle**: the receipt of the load. Keep it, because it is what you need to release the asset.

### 3. Release it

`Addressables.Release(m_handle)` tells Unity that you no longer use the asset. If nobody else does, it leaves the memory. Call it when the object that uses it disappears, as in `OnDestroy`.

One release for each load. If you forget it, the asset stays in memory until the game closes.

## Create a prefab

To create an object from a prefab, `InstantiateAsset` does the loading and the creation at once:

```csharp
// Spawner.cs
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using HarryTools.AddressablesTool;
using UnityEngine;
using UnityEngine.AddressableAssets;

public class Spawner : MonoBehaviour {
    [SerializeField] private AssetReferenceGameObject m_prefab;

    private readonly List<GameObject> m_created = new();

    // Connect it to a button
    public void Spawn() {
        SpawnAsync().Forget();
    }

    private async UniTaskVoid SpawnAsync() {
        (GameObject _object, _) = await AddressableSystem.InstantiateAsset(m_prefab, transform.position);
        m_created.Add(_object);
    }

    // Connect it to another button
    public void RemoveAll() {
        foreach (GameObject _object in m_created) {
            Addressables.ReleaseInstance(_object);   // instead of Destroy
        }
        m_created.Clear();
    }
}
```

After the prefab you can add, in this order and all optional, the position, the parent and the rotation.

Here you do not need the handle: `Addressables.ReleaseInstance` destroys the object and releases the prefab. With `Destroy`, the prefab would stay in memory.

## Load everything that has a label

A **label** is a tag that you give to several assets, for example `Enemies`. You create them in the **Groups** window, in the **Labels** column.

```csharp
// EnemyCatalog.cs
using Cysharp.Threading.Tasks;
using HarryTools.AddressablesTool;
using UnityEngine;
using UnityEngine.AddressableAssets;

public class EnemyCatalog : MonoBehaviour {
    [SerializeField] private AssetLabelReference m_label;   // choose the label in the inspector

    private AddressableGroup<GameObject> m_enemies;

    private void Start() {
        Load().Forget();
    }

    private async UniTaskVoid Load() {
        m_enemies = await AddressableSystem.CreateAddressableGroup<GameObject>(m_label.labelString);   // looks for them
        await m_enemies.LoadAllAssets();                                                               // loads them
        Debug.Log("Enemies: " + m_enemies.Count);
    }

    // Call it when Load has finished
    public void SpawnRandom() {
        int _index = Random.Range(0, m_enemies.Assets.Count);
        Instantiate(m_enemies.Assets[_index], transform.position, Quaternion.identity);
    }

    private void OnDestroy() {
        if (m_enemies != null) m_enemies.ReleaseAssets();
    }
}
```

| Member of the group | What it is |
|---|---|
| `Count` | How many assets have the label. You can read it before loading them |
| `LoadAllAssets()` | Loads them all. You can pass a method, which receives each asset as soon as it is ready |
| `Assets` | The loaded assets |
| `ReleaseAssets()` | Releases them all |

With several labels, `CreateAddressableGroup<GameObject>("Enemies", "Bosses")` looks for the assets that have any of them.

## Use the address instead of a reference

Each addressable asset has an **address**: the text that appears next to the **Addressable** box, which at first is its path. You can load with it:

```csharp
// LevelIcon.cs
using Cysharp.Threading.Tasks;
using HarryTools.AddressablesTool;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;

public class LevelIcon : MonoBehaviour {
    [SerializeField] private int m_level = 1;
    [SerializeField] private SpriteRenderer m_renderer;

    private AsyncOperationHandle<Sprite> m_handle;

    private void Start() {
        Load().Forget();
    }

    private async UniTaskVoid Load() {
        Sprite _sprite;
        (_sprite, m_handle) = await AddressableSystem.LoadAsset<Sprite>("LevelIcon" + m_level);   // LevelIcon1, LevelIcon2...
        m_renderer.sprite = _sprite;
    }

    private void OnDestroy() {
        if (m_handle.IsValid()) Addressables.Release(m_handle);
    }
}
```

Use it only when the name is built by the code, as here. For everything else, choose the asset in the inspector: you cannot misspell it, and it still works if you change the address.

## What you will use most

All of them are in `AddressableSystem`, and all need `await`:

| Method | What it does | To release it |
|---|---|---|
| `LoadAsset<Type>(asset)` | Loads one asset | `Addressables.Release(handle)` |
| `LoadAssets<Type>(list)` | Loads several at once | `Addressables.Release(handle)` |
| `InstantiateAsset(prefab, position, parent, rotation)` | Creates an object from a prefab | `Addressables.ReleaseInstance(object)` |
| `CreateAddressableGroup<Type>(label)` | Looks for everything that has a label | `group.ReleaseAssets()` |

`asset`, `list` and `prefab` can be references (`AssetReference`) or addresses.

There are three more, for special cases:

| Method | What it does |
|---|---|
| `Initialize()` | Prepares Addressables. Unity does it on its own in the first load; call it before if you do not want that load to take longer |
| `UpdateCatalogs()` | Looks for new content on your server and uses it. Only if you have remote content and **Only update catalogs manually** is enabled in the Addressables settings |
| `GetAssetsLocations(label)` | Finds where the assets with a label are, without loading them. `null` if there are none |

## If something does not work

**`InvalidKeyException` in the console.** That asset is not addressable, the address is written differently, or the type between `< >` is not its type. In the inspector, check that the reference is not empty.

**Nothing is loaded and the code after `await` does not run.** The load has failed: the error is in the console, just above.

**It works in the Editor but not in the build.** The addressable content has not been built. Use **Build > New Build** in the **Groups** window before building the game, or enable **Build Addressables on Player Build** in the Addressables settings.

**The images disappear.** The asset was released while something was still using it. Release it when the object that shows it is destroyed, not before.

**`Forget` or `await` gives a compile error.** Add `using Cysharp.Threading.Tasks;` at the top of the file. If you use assembly definitions, add `UniTask` to the references.
