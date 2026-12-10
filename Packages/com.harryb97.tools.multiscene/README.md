# MultiScene

Loads and unloads groups of scenes additively. Each scene can be in the build's scene list or be an Addressable.

## Installation

```sh
openupm add com.harryb97.tools.multiscene
```

## Setup

1. Create the asset from **Assets > Create > HarryTools > MultiScene > Scene Groups Config** and add groups to **Scene Groups**. Each group has:
   - **Group Name**: the name used to load the group.
   - **Active Scene**: the scene set as active when loading finishes.
   - **Scenes**: the group's scenes, each with its **Type**. `Tool` scenes are not unloaded when switching groups; `Default` ones are.
   - **Scene Actions**: `SceneGroup.ISceneAction` actions that run during loading (*Serialize References* type selector).
2. Add the `SceneLoader` component (or a subclass) to an object in the initial scene and assign the asset in **Scene Groups Config**.

## Usage

```csharp
using HarryTools.MultiScene;

SceneLoader.Instance.LoadSceneGroup("Gameplay");
SceneLoader.Instance.LoadSceneGroup(0);

await SceneLoader.Instance.LoadSceneGroupAsync("Gameplay", new SceneLoader.Properties {
    reloadDupScenes = false,     // true: reloads scenes that are already open
    delayBeforeLoading = 0.35f,  // seconds of real time: not affected by Time.timeScale
    delayAfterLoading = 0.35f
});
```

When a group is loaded, the previous one is unloaded first (except its `Tool` scenes) and then `Resources.UnloadUnusedAssets` is called.

### Loading screen

```csharp
public class GameSceneLoader : SceneLoader {
    protected override void BeforeLoadSceneGroup() { /* show */ }
    protected override void AfterLoadSceneGroup() { /* hide */ }
}
```

`TargetProgress` starts at 0 on each load, rises with the progress of the group's scenes (each scene weighs the same, whether it is in the build or Addressable) and is 1 when all of them are loaded.

### Events

```csharp
SceneGroupHelper _helper = SceneLoader.Instance.sceneGroupManager;

_helper.OnSceneLoaded += _sceneName => { };     // when each scene finishes loading
_helper.OnSceneUnloaded += _sceneName => { };   // when the unload of each non-Addressable scene starts
_helper.OnSceneGroupLoaded += () => { };        // with the whole group loaded and the active scene set
```

`SceneGroupHelper` can also be used without `SceneLoader`: `LoadScenes(SceneGroup, IProgress<float>, bool)` and `UnloadScenes()`. `LoadScenes` reports progress every frame and finishes by reporting 1.

### Scene Actions

```csharp
using HarryTools.MultiScene;
using HarryTools.SerializeReferences;

[Serializable, TypeMenu("Audio/Play Music")]
public class PlayMusicAction : SceneGroup.ISceneAction {
    public void OnSceneLoaded(string _sceneName) { }
    public void OnSceneGroupLoaded() { }
}
```

## SceneReference

Serializable field that references a scene. In the inspector you drag a `SceneAsset`, and its state is shown next to it: `Build`, `Addressable` or `Not loadable`.

```csharp
[SerializeField] private SceneReference scene;

if (scene.State == SceneReferenceState.Regular) SceneManager.LoadScene(scene.Name);
```

It stores the scene's GUID. The path (`Path`) and the Addressables address (`Address`) are synced in the Editor when the field is drawn, when scenes are moved or deleted, when Addressables entries change and before each build. `State` is computed every time it is queried.

## Limitations

- Scenes that are neither in the build nor Addressable are skipped with a warning.
- A scene that is already open is not reloaded if `reloadDupScenes` is `false`. The check is done by name.
- Automatic syncing (when moving scenes, changing Addressables or building) only goes through the ScriptableObjects in `Assets/`. `SceneReference` fields in scenes and prefabs are only updated when shown in the inspector.
