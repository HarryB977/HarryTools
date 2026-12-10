# SceneRefs

References to scene objects through a unique, readable ID, from any scene or asset:

- `SceneRef<T>`: a single inspector field that accepts scene objects (from the same scene, another scene, or from an asset such as a ScriptableObject) and retrieves them by their ID at runtime.
- Readable, editable IDs (`Apple01`, `Apple02`), unique across the whole project, shown as a row in the GameObject header.
- Runtime registry that includes inactive objects, so a disabled object can be activated by ID.
- Project-wide ID index, with an object picker that covers even closed scenes.
- A duplicate ID blocks Play and the build, with a report in the console.
- Integrated with `conditions` and `actions`: the `Custom` option of object references uses `SceneRef<T>`.

> **Beta:** the API may still change before 1.0.0.

## Installation

Install the package from [OpenUPM](https://openupm.com/packages/com.harryb97.tools.scenerefs/). The CLI also adds the `com.harryb97.*` packages it depends on:

```sh
openupm add com.harryb97.tools.scenerefs@1.0.0-beta.1
```

To install it from a git URL you also have to add its dependencies, because Unity does not resolve them in that case:

```json
"com.harryb97.tools.scenerefs": "https://github.com/HarryB977/HarryTools.git?path=/Packages/com.harryb97.tools.scenerefs#scenerefs/1.0.0-beta.1",
"com.harryb97.tools.logger": "https://github.com/HarryB977/HarryTools.git?path=/Packages/com.harryb97.tools.logger#logger/1.0.3",
"com.harryb97.tools.domainreload": "https://github.com/HarryB977/HarryTools.git?path=/Packages/com.harryb97.tools.domainreload#domainreload/1.0.3"
```

The `conditions` and `actions` 2.0.0-beta.1 packages depend on this one, so projects using them must also have it in their manifest.

## How it works

Each referenceable object carries a hidden `SceneId` component with two values:

| Value | What it is |
|---|---|
| **guid** | Internal identifier (32 hexadecimal characters). The tool generates it, it never changes, and it is what references store. |
| **Visible ID** | Readable text (`Apple01`). Edited in the GameObject header; used to identify the object, for lookups from code and in messages. Unique across the whole project, case-insensitive. |

Because the reference stores the guid and not the name, you can rename a visible ID without breaking any reference in closed scenes or in assets.

## Usage

### The `SceneRef<T>` field

```csharp
using HarryTools.SceneRefs;

[SerializeField] private SceneRef<Light> lamp;        // lamp.Value is a Light
[SerializeField] private SceneRef<GameObject> door;   // door.Value is a GameObject
```

`T` can be `GameObject` or any `Component`. `Value` returns the requested type, without `GetComponent`. `IsAssigned` tells an empty field apart from an assigned one whose object is not loaded.

The field always stores both: the direct Unity reference (if Unity can store it in that place) and the guid. When resolving, it uses the direct reference if it is still alive and, otherwise, looks up the guid in the runtime registry. If the field points to a component, it also stores exactly which one: its concrete type and its position among the components of that type (the second `AudioSource` stays the second).

### Assigning an object

Drag a GameObject or a component from a scene onto the field.

- If the object had no ID, one is added automatically, based on its name.
- If the field asks for `T` and you drag a GameObject, it takes its `T`. If it has none, it is rejected. Assets are rejected too.
- Between two different scenes Unity does not allow storing the direct reference, so only the guid is stored. This is what allows using it from a ScriptableObject.
- The `▾` button opens a searchable picker with every object in the index that has a `T`, grouped by scene, **including closed scenes**. For open scenes it lists the objects as they currently are, including those not saved yet.
- The field shows the object, the ID and the scene (`Apple01 · Kitchen`). If the guid is not in the index, it is shown in red with `missing`.

### The ID row in the header

In a GameObject's inspector, below Tag and Layer:

```
ID   [Apple01          ]  [⟳] [✕]      with ID
ID   [ Add ID ]                         without ID
```

- **Add ID** adds an ID based on the object's name. If it already exists, the trailing number is incremented (`Apple01` becomes `Apple02`, `Door` becomes `Door1`), keeping leading zeros. Characters that are not letters, digits or `-` become `_` (`Door (1)` becomes `Door_1`).
- When you type an ID already used by another object, the field turns red and a line says `Used by <scene>/<path>`. It is saved anyway, but Play and the build stay blocked until you fix it.
- **⟳** generates a new guid and keeps the visible ID. It asks for confirmation, because existing references to this object break.
- **✕** removes the ID.
- With several objects selected, the row shows `Add ID` (adds one to each object) or `—` if the IDs differ. Several IDs cannot be edited at once.
- The row does not appear in prefab mode or when selecting a prefab in the Project window.
- All of the above supports Undo.

When an object is duplicated (Ctrl+D) or pasted, the copy gets a new guid and the incremented ID, and the copy's `SceneRef`s that pointed to objects in the original hierarchy point to the copy.

### Index and Rebuild

The index is an editor-only asset (`Assets/HarryTools/SceneRefs/SceneIdIndex.asset`, created automatically) with every ID in the project: which scene it is in, its hierarchy path and the component types of each object. It is **a cache**: all its content can be rebuilt from the scenes, so there is no need to edit it by hand or resolve its git conflicts (see [Teams and git](#teams-and-git)).

- It is updated when a scene is saved. Scenes that change outside the editor (git pull, merge, duplicating the asset) are reindexed by reading their YAML, without opening them, as long as they are saved as text. That lightweight read does not know the component types; they are filled in on the next save or Rebuild.
- Its inspector is read-only: a searchable table, conflicts in red, the **Rebuild Index** button and a **Regenerate IDs in scene** button for each scene in conflict.
- **Tools > HarryTools > SceneRefs > Rebuild Id Index** (or the inspector button) opens each unloaded scene additively, reads it exactly and closes it, and also checks the prefabs in Assets. It asks first if there are scenes with unsaved changes.

### What blocks Play and the build

These conflicts prevent entering Play and building (the build checks every scene in the index, not only those in the build):

- Two objects with the same guid.
- Two objects with the same visible ID (case-insensitive).
- A `SceneId` inside a prefab in Assets.

Each conflict is reported in the console; clicking the message selects the object if its scene is open. Before entering Play, unsaved changes in open scenes are taken into account. If the validation itself fails with an error, Play and the build are also blocked and the error is shown in the console.

The typical cases are a scene duplicated from the Project window or a git merge that brings a duplicate guid. Which object changes is not chosen automatically: use **Regenerate IDs in scene** in the index inspector for the scene you want to fix, or ⟳ on a specific object. Regenerating a scene gives each object a new guid and an incremented ID, and updates the scene's `SceneRef`s that pointed to its own objects.

### Prefabs

Prefabs in the Assets folder have no ID.

- When a prefab is created or saved, the tool removes the `SceneId`s from the asset. If you created it from a scene object with an ID, the instance left in the scene keeps it (same guid and same ID) as an added component.
- A prefab instance in a scene can have its own ID. That is the normal case.
- A reference between objects of the same prefab is stored only as a direct reference, without an ID. This holds both in the asset and in each scene instance: an instance whose component points to one of its children gets no ID and no overrides.
- A prefab in Assets that points to a scene object (only possible from the `▾` picker) stores only the guid.

### Teams and git

- **Commit the index to the repository** (`Assets/HarryTools/SceneRefs/SceneIdIndex.asset` and its `.meta`). Without it, a fresh clone or a CI build does not know about closed scenes: validation does not check them and the `▾` picker does not show them until a Rebuild.
- The index is rewritten when scenes are saved, so merge conflicts in it are normal. **If the index has a conflict, or cannot be loaded, press Rebuild Index** (in its inspector or in **Tools > HarryTools > SceneRefs > Rebuild Id Index**). There is no need to resolve the conflict by hand: keep either version and rebuild. If the file cannot be loaded (for example, with conflict markers), it is recreated empty and a console warning asks for the Rebuild.
- **Save Scene As or duplicating a scene duplicates its IDs.** The copy has the same guids and IDs as the original, so Play and the build stay blocked until you press **Regenerate IDs in scene** on the scene you want to change.
- **To move an object to another scene, drag it in the Hierarchy** from one scene to the other. That way it keeps its guid. Copy and paste creates a new object with a new guid: references to the original break when you delete the original.

### From code

```csharp
GameObject apple = SceneRefs.Find("Apple01");                // null if not loaded
if (SceneRefs.TryFind("Apple01", out Light light)) { ... }   // component of the object

// Objects created at runtime:
GameObject clone = Instantiate(prefab);
SceneRefs.Assign(clone, "Apple99");   // false and a console error if the ID already exists
```

`Find` and `TryFind` look up by visible ID, case-insensitive, among the objects of the loaded scenes (inactive ones included). `Assign` adds a `SceneId` with a new guid and registers it.

## Integration with `conditions` and `actions`

In `TargetGameObject` and `TargetComponent<T>`, the `Custom` option is a `SceneRef`: actions and conditions that point to objects accept objects from another scene from a ScriptableObject with no extra work. The fields `BehaviourIsEnabled.behaviour`, `SetBehaviourEnabledAction.behaviours`, `RunActionRunnerAction.runner`, `CancelActionRunnerAction.runner` and `InstantiateAction.parent` become `TargetComponent<T>`.

## Limitations

- **Recreating an object with the same ID does not reconnect references.** If you delete an object and create another with the same visible ID, references to the old one still point to its guid, which no longer exists.
- **The warning uses the label from assignment time.** A reference that does not resolve warns with the ID and scene it had when it was assigned (`<guid> (last known as Apple01 in Kitchen)`). Renaming an ID does not rewrite scenes or assets. The warning is shown once per reference and scene load.
- **Copies made with `Instantiate` of scene objects with an ID are not registered.** The registry is only filled when scenes load and with `SceneRefs.Assign`. If a copy needs an ID, assign it from code right after instantiating it.
- **Awake and OnEnable.** A `SceneRef` resolved during `Awake` or `OnEnable` may return `null` and warn if its target scene loads in the same batch. A later access resolves it, because the `null` is not cached.
- **Runtime warnings go through the `logger` package**, which strips them in builds without `DEBUG`.
- **`SceneRefs.Assign` does not sanitize IDs.** The text is used as is; only the header row and automatic assignment clean up problematic characters.
- **Name clash.** The `SceneRefs` class lives in the `HarryTools.SceneRefs` namespace. Inside code in another `HarryTools.*` namespace, `SceneRefs` may resolve to the namespace instead of the class. Use `HarryTools.SceneRefs.SceneRefs` or an alias (`using SceneRegistry = HarryTools.SceneRefs.SceneRefs;`).
- **Referencing a scene object in Play mode** adds an ID to it that is lost when exiting Play, like any change made in that mode.
- There is no waiting for a scene to load: if the object is not loaded, `null` is returned, a warning is logged and execution continues.
- IDs in prefabs in Assets are not supported (see Prefabs).
