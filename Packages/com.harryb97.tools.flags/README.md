# HarryTools Flags

Boolean world-state flags, to remember what happens in one scene and read it in another ("the switch in room 3 opened the hallway door"):

- Two scopes: **global** (for the whole game) and **local** (for one scene), so five scenes can each have their own `Door01`.
- Created, renamed and deleted from the **Flags window**, which also shows the live value in Play, who uses each flag and a history of changes and reads.
- `FlagRef` fields pick the flag from a dropdown: no hand-typed names.
- `Flag Listener`: an object reacts to a flag, snapping into place on load and animating on live changes.
- Ready-made condition and actions for `conditions` and `actions`.
- Saving inside the game's own save system (`Capture`/`Restore`) or with a helper based on `localdata`.
- Renaming a flag or a scene does not break references or save files.

> **Beta:** the API may still change before 1.0.0.

## Installation

Install the package from [OpenUPM](https://openupm.com/packages/com.harryb97.tools.flags/). The CLI also adds the `com.harryb97.*` packages it depends on:

```sh
openupm add com.harryb97.tools.flags@1.0.0-beta.1
```

To install it from a git URL you also have to add its dependencies, because Unity does not resolve them in that case:

```json
"com.harryb97.tools.flags": "https://github.com/HarryB977/HarryTools.git?path=/Packages/com.harryb97.tools.flags#flags/1.0.0-beta.1",
"com.harryb97.tools.conditions": "https://github.com/HarryB977/HarryTools.git?path=/Packages/com.harryb97.tools.conditions#conditions/2.0.0-beta.1",
"com.harryb97.tools.actions": "https://github.com/HarryB977/HarryTools.git?path=/Packages/com.harryb97.tools.actions#actions/2.0.0-beta.1",
"com.harryb97.tools.scenerefs": "https://github.com/HarryB977/HarryTools.git?path=/Packages/com.harryb97.tools.scenerefs#scenerefs/1.0.0-beta.1",
"com.harryb97.tools.serializereferences": "https://github.com/HarryB977/HarryTools.git?path=/Packages/com.harryb97.tools.serializereferences#serializereferences/1.0.3",
"com.harryb97.tools.localdata": "https://github.com/HarryB977/HarryTools.git?path=/Packages/com.harryb97.tools.localdata#localdata/2.0.3",
"com.harryb97.tools.logger": "https://github.com/HarryB977/HarryTools.git?path=/Packages/com.harryb97.tools.logger#logger/1.0.3",
"com.harryb97.tools.domainreload": "https://github.com/HarryB977/HarryTools.git?path=/Packages/com.harryb97.tools.domainreload#domainreload/1.0.3",
"com.cysharp.unitask": "https://github.com/Cysharp/UniTask.git?path=src/UniTask/Assets/Plugins/UniTask#2.5.10"
```

Requires Unity 6000.0 or later.

## How it works

Each flag has:

| Field | What it is |
|---|---|
| **guid** | Internal identifier (32 hexadecimal characters). The tool generates it when the flag is created, it never changes, and it is what references and save files store. |
| **Name** | Visible text (`Door01`): letters, digits and `_`, no spaces. Unique within its scope, case-insensitive. It can be renamed without breaking anything. |
| **Scope** | `Global`, or `Local` to a scene (identified by its asset GUID, so renaming or moving the scene does not break its flags). |
| **Initial value** | The flag's value until something changes it (`false` by default). |
| **Description** | An optional line to remember what it is for. |

A global flag and a local flag can have the same name. To avoid confusion the name is never shown alone: always with its scope (`Global / Door01`, `Hospital_Floor1 / Door01`).

The definitions live in a `FlagDatabase` asset (`Assets/HarryTools/Flags/Resources/FlagDatabase.asset`, created automatically the first time). It goes into git and into the build, because it is needed at runtime for the initial values. Its inspector is read-only: flags are edited from the Flags window.

**Global and local:** anything that crosses scenes is global. A local flag can only be used from its own scene, and assets (ScriptableObjects, prefabs in Assets) only see global flags.

## The Flags window

**Window > HarryTools > Flags.**

- On the left, the list: a Global group and one group per scene with local flags (including closed scenes), plus a "Missing scene" group with the flags of scenes that no longer exist. Search field and All / Global / Local filter. Each row shows the checkbox, the name, the number of uses, the last change (in Play) and a warning if there is one.
- **Outside Play, the checkbox is the initial value. In Play, it is the current value**, and changing it counts as a live change, so you can see the Flag Listeners react. The row that changes lights up briefly.
- `+ Global` and `+ Local` buttons (with a scene selector, the active scene by default). Rename in the row or in the details. Deleting a flag that has uses shows the list and asks for confirmation. Duplicate names in the same scope are not allowed.
- On the right, the flag details: scope, name, initial value, description and its **uses**: who sets it (Set, Clear, Toggle) and who reads it (Flag Is Set, Flag Listener). A click selects the object if its scene is open, or the asset; if the scene is closed, it offers to open it.
- **Play session history**: changes and reads with time, value and source. It is cleared every time you enter Play. Consecutive repeated reads from the same source (for example a `Wait Until` that checks every frame) are grouped into one entry with a counter.
- **Warnings** (non-blocking): read but never set, set but never read, no uses at all, same name as global and local, flags of a scene that no longer exists, and broken references.

## The `FlagRef` field

```csharp
using HarryTools.Flags;

[SerializeField] private FlagRef doorOpen;
```

In the inspector it is a single line with the current scope and name (with a different icon or color for global and local):

```
[ Global / DoorB                 ▾ ]
[ Hospital_Floor1 / Door01       ▾ ]
[ ⚠ Door01 (deleted)             ▾ ]   in red: the flag no longer exists
[ ⚠ Hospital_Basement / LightsOn ▾ ]   in red: local to another scene
```

- The dropdown has a search field and offers the **global** flags and, if the object lives in a scene, **that scene's local flags**. Nothing else. In ScriptableObjects, prefabs in Assets and prefab mode it only sees global flags.
- At the end of the dropdown, **Create new…** opens the Flags window with creation set up in the right scope; once created, the field is assigned.
- You cannot type text in the field. Undo, multi-editing and prefab overrides work as with any property.
- Optionally, `[FlagUsage(FlagUsageKind.Read)]` (or `Write`) on a `FlagRef` field in your code tells the usage index whether that field reads or writes the flag. Without the attribute it counts as an "other" use.

### From code

```csharp
if (doorOpen.IsSet) { ... }
doorOpen.Set(this);        // the optional Object is the source shown in the history
doorOpen.Clear(this);
doorOpen.Toggle(this);
doorOpen.SetValue(true, this);

doorOpen.Subscribe(OnDoorChanged);     // only this flag's changes
doorOpen.Unsubscribe(OnDoorChanged);

private void OnDoorChanged(FlagChange _change)
{
    // _change.OldValue, _change.NewValue, _change.Reason (Live, Restore or Reset), _change.Source
}
```

The static `Flags` class offers the same (`Flags.IsSet(ref)`, `Flags.Set(ref, source)`, …) and two global events: `Flags.Changed` (for each flag whose value changes) and `Flags.Restored` (once when a `Restore` or `ResetAll` finishes).

- If the new value equals the current one, nothing happens and no event is raised.
- An empty `FlagRef` (never assigned): reading returns `false` without a warning; writing does nothing and warns in the console once per reference.
- A `FlagRef` pointing to a flag that no longer exists: reading returns `false` and writing does nothing; it warns in the console once per reference, both on read and on write.
- A flag has its initial value until something changes it in the current playthrough.

## Flag Listener

Component (`HarryTools > Flags > Flag Listener`) that makes an object react to a flag, for example a door. It has a `FlagRef` and four `ActionList`s from `actions`:

| List | When it runs |
|---|---|
| **On Apply Set / On Apply Cleared** | When the object is enabled (`OnEnable`: scene load or activation) and after a `Restore` or `ResetAll`, depending on the flag's value. To place the object **without animation**. |
| **On Change Set / On Change Cleared** | When the flag changes live (reason `Live`) while the component is enabled. To **animate**. |

- If an *On Change* list is empty, the *On Apply* list for the same value is used.
- If the flag changes while the object is disabled or its scene is unloaded, nothing happens; it is applied again when enabled.
- If a change arrives while the previous list is still running, the previous one is cancelled. Disabling the component cancels whatever is running.
- The `Self` of the actions' context is the listener's GameObject.

The switch only changes the flag; the door decides how to react. This way the result does not depend on `Start` order: the value is applied on enable and again if a save is loaded later.

## Condition and actions

They appear in the type menu under `Flags/`:

- **Flag Is Set** condition (with `Invert`, like the other conditions). Together with the `Wait Until` action from `actions` it can be used to wait for a flag to change.
- **Set Flag**, **Clear Flag** and **Toggle Flag** actions. They pass the context's `Self` as the source for the history.

## Saving

Flags only persist if the game saves. There is no per-scene reset: retrying a level means loading the last save.

### `Capture` and `Restore`

```csharp
FlagSnapshot snapshot = Flags.Capture();   // [Serializable], compatible with JsonUtility
// ... the game's save system puts it in its file, one slot with its flags ...
Flags.Restore(snapshot);                   // replaces the whole state, does not merge it
Flags.ResetAll();                          // new game: everything goes back to its initial value
```

- Only flags that have been changed are saved. Untouched flags keep taking their initial value, so changing an initial value during development also affects old saves for the flags that were not touched.
- `Restore` and `ResetAll` raise `Flags.Changed` once for each flag whose effective value changes (reason `Restore` or `Reset`) and, when done, `Flags.Restored`. Flag Listeners treat `Restore` as "apply".
- An entry with a `guid` that no longer exists in the database is ignored with a warning and loading continues.
- The dump carries a version number and a `type` field per entry (always `bool` for now), so other types can be added without breaking old saves.

### `FlagsLocalSave`

Optional helper for games that have no save system. It uses `LocalDataSystem` from `localdata`, and only saves or loads when the game calls it:

```csharp
await FlagsLocalSave.SaveAsync("Saves", "slot1.json");

bool loaded = await FlagsLocalSave.LoadAsync("Saves", "slot1.json");   // false if the file is missing or cannot be read
```

## Usage index

The index (`Assets/HarryTools/Flags/FlagUsageIndex.asset`, created automatically) stores where each flag is used: scene or asset, hierarchy path and component, and the kind of use (sets, reads, other). It is an editor-only **cache**, is not included in the build and can be fully rebuilt.

- It finds `FlagRef`s inside `[SerializeReference]`, so it sees the actions and conditions of any `ActionList` or `ConditionList`.
- It is updated when scenes and assets are saved, and when files change outside the editor (git pull). Closed scenes changed outside the editor are read from their YAML, approximately.
- **Tools > HarryTools > Flags > Rebuild Usage Index** rebuilds it by opening each unloaded scene additively, and also checks the assets.
- Commit the index to the repository. It is rewritten when scenes are saved, so it can cause merge conflicts: keep either version and rebuild.

## Validation on entering Play and on build

**Blocks** Play and the build, with a report in the console:

- Two flags with the same `guid` in the database.
- Two flags with the same name in the same scope (can happen after a git merge; the window prevents it).

**Warns without blocking**, with one message per case:

- `FlagRef` to a deleted flag.
- Local `FlagRef` pointing to a scene other than its own (for example after duplicating a scene or moving an object between scenes).
- Local flags of scenes that no longer exist.

If the project has no database, validation does nothing.

## Limitations

- **Booleans only** in v1. Numeric checks are done with `conditions`. The save format is already prepared for other types.
- **Assets only reference global flags.** There are no "relative" local flags (an asset that says `Door01` and resolves against the scene it runs in).
- **A local flag can only be used from its own scene.** The editor warns about it; it is not validated at runtime.
- **Uses from C# code without a `FlagRef` field do not appear** in the index or in the window.
- **Uses in scenes changed outside the editor are approximate** until the scene is saved or Rebuild is pressed.
- **The usage index reads the prefab or the ScriptableObjects of each asset**: sub-assets that are not ScriptableObjects are not scanned.
- **Constants for code** (`GlobalFlags.GiftLeft`) are future work: in v1 a `FlagRef` field is used.
- Deleting a scene leaves its local flags in the "Missing scene" group until you delete or reassign them.
- Runtime warnings go through the `logger` package, which strips them in builds without `DEBUG`.
