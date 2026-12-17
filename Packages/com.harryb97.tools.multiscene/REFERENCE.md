# HarryTools MultiScene: reference

Every rule and detail of the package. To learn how to use it, start with the [guide](README.md).

- [Installing by git URL](#installing-by-git-url)
- [Scene groups](#scene-groups)
- [Order of a load](#order-of-a-load)
- [Properties](#properties)
- [Progress](#progress)
- [Errors and cancellation](#errors-and-cancellation)
- [Loading without SceneLoader](#loading-without-sceneloader)
- [SceneReference](#scenereference)
- [Limitations](#limitations)

All code is in the `HarryTools.MultiScene` namespace.

## Installing by git URL

Unity does not resolve the dependencies of a package installed by git URL, so they have to be added too. UniTask (`com.cysharp.unitask`) is installed from OpenUPM:

```json
"com.harryb97.tools.multiscene": "https://github.com/HarryB977/HarryTools.git?path=/Packages/com.harryb97.tools.multiscene#multiscene/2.0.0",
"com.harryb97.tools.logger": "https://github.com/HarryB977/HarryTools.git?path=/Packages/com.harryb97.tools.logger#logger/1.0.3",
"com.harryb97.tools.serializereferences": "https://github.com/HarryB977/HarryTools.git?path=/Packages/com.harryb97.tools.serializereferences#serializereferences/1.0.3",
"com.harryb97.harryutils": "https://github.com/HarryB977/HarryUtils.git#2.1.0",
"com.cysharp.unitask": "2.5.10",
"com.unity.addressables": "2.9.1"
```

Requires Unity 6000.0 or later.

## Scene groups

The asset is `SceneGroupsConfig`, with an array of `SceneGroup`:

| Field | Meaning |
|---|---|
| **Group Name** | The name used to load the group. If it is repeated, the first one is loaded. |
| **Active Scene** | The scene set as active when loading finishes. If it is empty or not loaded, the active scene does not change. |
| **Scenes** | The scenes of the group, each with its **Type**. |
| **Scene Actions** | Objects that implement `SceneGroup.ISceneAction`, chosen with the list of `serializereferences`. |

`SceneType.Default` scenes are unloaded when another group is loaded. `SceneType.Tool` scenes are not.

Each scene can be in the scene list of the build or be an Addressable. If it is both, the one of the build is used. A scene that is neither is skipped with a warning.

## Order of a load

`LoadSceneGroup` and `LoadSceneGroupAsync` do the following:

1. `TargetProgress` goes to 0. If the group does not exist, an error is logged and nothing else happens.
2. `BeforeLoadSceneGroup()`.
3. The `Default` scenes of the previous group are unloaded. `OnSceneUnloaded` is raised for each scene that is not Addressable, when its unload starts. Then `Resources.UnloadUnusedAssets` is called.
4. All the scenes of the new group are loaded at the same time, additively. `OnSceneLoaded` is raised when each one finishes, and `ISceneAction.OnSceneLoaded` is called.
5. The active scene is set, `OnSceneGroupLoaded` is raised and `ISceneAction.OnSceneGroupLoaded` is called.
6. `AfterLoadSceneGroup()`.

In the first load there is no previous group, so the scenes that were already open stay open.

`LoadSceneGroup` does not wait and cannot report when it ends. `LoadSceneGroupAsync` returns a `UniTask`.

## Properties

`SceneLoader.Properties` is the optional last argument of both methods:

| Field | Default | Meaning |
|---|---|---|
| `reloadDupScenes` | `false` | With `false`, a scene that is already open is not loaded. With `true`, it is loaded even if it is open, and the one that was open is not closed: there are two copies. |

A scene counts as open if there is another one with the same name.

## Progress

`TargetProgress` starts at 0 in each load, rises with the progress of the scenes and is 1 when all have loaded. Each scene weighs the same, whether it is in the build or Addressable. It never goes back during a load.

## Errors and cancellation

`LoadSceneGroupAsync(string, IProgress<float>, CancellationToken, Properties)` follows the same order, with these differences:

| Case | The other overloads | This one |
|---|---|---|
| Progress | Only in `TargetProgress`. | In `TargetProgress` and in the `IProgress<float>`, which can be `null`. |
| The group does not exist | An error is logged. | Throws `ArgumentException`. |
| A scene cannot be loaded | It is logged and the load goes on without it. | The other scenes finish loading and it throws `InvalidOperationException` with the names of the ones that failed. |
| The token is cancelled | | Throws `OperationCanceledException`. |

Unity cannot abort a scene that is already loading or unloading. A cancellation waits for the ones in progress before throwing, so another load can start afterwards. The scenes that had loaded stay open until that next load, which unloads the `Default` ones.

When it throws, the active scene is not set, and `OnSceneGroupLoaded`, `ISceneAction.OnSceneGroupLoaded` and `AfterLoadSceneGroup()` are not called.

## Loading without SceneLoader

`SceneGroupHelper` is the class that does the work, and can be used on its own:

| Member | Meaning |
|---|---|
| `LoadScenes(SceneGroup, IProgress<float>, bool)` | Unloads the previous group and loads this one. The progress is reported every frame and ends with 1; it can be `null`. The last argument is `reloadDupScenes`. |
| `LoadScenes(SceneGroup, IProgress<float>, CancellationToken, bool)` | The same, with the [errors and cancellation](#errors-and-cancellation) of `SceneLoader`. |
| `UnloadScenes()` | Unloads the `Default` scenes of the current group. |
| `OnSceneLoaded`, `OnSceneUnloaded`, `OnSceneGroupLoaded` | The events. |

All the methods return a `UniTask`.

## SceneReference

A serializable field that keeps a scene. In the inspector it accepts a `SceneAsset`, and its state is shown next to it.

| Member | Meaning |
|---|---|
| `Name` | Name of the scene, without path or extension. Empty if there is no scene. |
| `Path` | Path of the asset. |
| `Address` | Its address in Addressables. Empty if it is not addressable. |
| `Guid` | The identifier of the asset. |
| `HasValue` | `true` if a scene is assigned. |
| `State` | What can be done with it. It is computed every time it is read. |

| `State` | In the inspector | Meaning |
|---|---|---|
| `Empty` | | No scene is assigned. |
| `Regular` | **Build** | It is in the scene list of the build. |
| `Addressable` | **Addressable** | It is not in the build, but it is addressable. |
| `Unsafe` | **Not loadable** | It is neither, so it cannot be loaded. |

It stores the GUID, so renaming or moving the scene does not break it. `Path` and `Address` are updated in the Editor when the field is drawn, when scenes are moved or deleted, when the entries of Addressables change and before each build.

## Limitations

- The automatic update of `SceneReference` only goes through the ScriptableObjects in `Assets/`. The fields in scenes and prefabs are updated when they are shown in the inspector. After moving a scene, select the objects that use it and save.
- Two scenes with the same name in different folders are treated as the same one.
- `Tool` scenes are never unloaded by the package.
- Only the overloads with a `CancellationToken` can be cancelled. A second load should not start before the first one ends.
