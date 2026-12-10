# HarryTools Input

A layer over Unity's Input System that takes care of the repetitive parts of input:

- Action map switching with a stack and always-active maps.
- Detection of the device in use (keyboard and mouse, Xbox, PlayStation, generic) without flickering.
- Interactive rebinding with four slots (two for keyboard and mouse and two for gamepad), conflict detection and saving.
- Player control settings: camera sensitivity, horizontal and vertical axis inversion, and vibration with pause.
- Action icons for the current device, in `Image`, in TextMeshPro texts and in the `<input=...>` tag.
- Special presses: hold, mash and timed.
- Mouse cursor control per map and per request.
- Consistent UI selection when switching between mouse and gamepad.
- Optional integration with `localdata`, `texteffects`, `conditions` and `actions`.
- No per-frame allocations on the normal path (device detection, presses and the camera processor).

> **Beta:** the API may still change before 1.0.0.

## Installation

Install the package from [OpenUPM](https://openupm.com/packages/com.harryb97.tools.input/). The CLI also adds the `com.harryb97.*` packages it depends on:

```sh
openupm add com.harryb97.tools.input@1.0.0-beta.2
```

To install it by git URL you also have to add its dependencies, because Unity does not resolve them in that case:

```json
"com.harryb97.tools.input": "https://github.com/HarryB977/HarryTools.git?path=/Packages/com.harryb97.tools.input#input/1.0.0-beta.2",
"com.harryb97.tools.logger": "https://github.com/HarryB977/HarryTools.git?path=/Packages/com.harryb97.tools.logger#logger/1.0.3",
"com.harryb97.tools.domainreload": "https://github.com/HarryB977/HarryTools.git?path=/Packages/com.harryb97.tools.domainreload#domainreload/1.0.3"
```

Requires Unity 6000.0 or later, `com.unity.inputsystem` 1.18.0 and `com.unity.ugui` 2.0.0 (TextMeshPro). The project must use the Input System as the active input handling.

**Optional packages** (the package compiles and works without them; the code that uses them is only enabled when they are detected):

| Package | What it adds |
|---|---|
| `com.harryb97.tools.localdata` | Rebindings and settings are saved through `localdata`. Without it, `PlayerPrefs` is used. |
| `com.harryb97.tools.texteffects` | The `<input=...>` tag inside texts with effects. |
| `com.harryb97.tools.actions` (and `conditions`) | The map and vibration actions, and the device condition. |

## Setup

1. Open **Project Settings > HarryTools > Input** (or the **Tools > HarryTools > Input > Open Settings** menu). The first time the page is opened, outside Play mode, the `GameInputSettings` asset is created in `Assets/HarryTools/Input/Resources/`. This asset goes into git and into the build.
2. Assign the **actions asset** (`InputActionAsset`) the package works with. It can be an asset of your own; the project-wide actions asset is not required.
3. Create an **Icon Set** for each device family you want icons for (**Create > HarryTools > Input > Icon Set**) and add them to `Icon Sets`.
4. Fill in the rest of the settings if needed.

The package starts on its own before the first scene loads when it finds the asset in Resources. A `GameInputSettings` outside Resources is assigned with `GameInputSettings.Use`; in that case the package starts on the first API access. `Use` is meant to be called before anything subscribes: it restarts the package, and existing subscribers (`Changed` of `Device`, `Bindings`, `Controls` and `Icons`, and components that are already active) stop receiving events.

### GameInputSettings

| Field | What it does |
|---|---|
| **Actions** | Actions asset the package operates on. |
| **Initial Map** | Map active at startup. Empty uses the first one in the asset. |
| **Always Active Maps** | Maps that stay active regardless of the current map. |
| **Cursor Modes** | Cursor mode (`Free`, `Confined`, `LockedHidden`) for each map. |
| **Look Actions** | Camera actions that receive the sensitivity and inversion from the control settings. |
| **Cancel Rebind Path** | Control that cancels a rebinding (`<Keyboard>/escape` by default). |
| **Mouse Switch Threshold** | Pixels of accumulated mouse movement needed to switch to keyboard and mouse (10 by default). |
| **Stick Deadzone** | Stick magnitude that counts as gamepad input (0.3 by default). |
| **Keyboard Mouse Group** | Name of the control scheme that marks a binding as keyboard and mouse (`Keyboard&Mouse` by default). |
| **Gamepad Group** | Name of the control scheme that marks a binding as gamepad (`Gamepad` by default). |
| **Manage Selection** | Keeps a UI element selected while a gamepad or keyboard is in use and clears the selection when the mouse comes back. |
| **Default Controls** | Control settings until the player changes them. |
| **Icon Sets** | One Icon Set per device family. |

Group names are compared case-insensitively, and they are the names of the control schemes in the actions asset. If a name is left empty, bindings for that device are classified by their path only. A binding with no matching group is also classified by its path.

### Icon Sets

An `IconSet` groups the icons of a family (`KeyboardMouse`, `Xbox`, `PlayStation` or `Generic`):

- **Fallback**: sprite used when a control has no icon or the binding is empty. It is required: without it the sprite asset cannot be generated.
- **Entries**: one row per control, with its path (`<Keyboard>/space`, `<Gamepad>/buttonSouth`), its sprite and an optional name that replaces the one given by the Input System.
- All sprites in an Icon Set must come from the same texture.
- The package generates and maintains a **TMP Sprite Asset** as a sub-asset of the Icon Set (`HarryInput_<name>`) and registers it at startup, so `<sprite>` tags work without manual steps or TextMeshPro Resources.
- The Icon Set inspector can fill in the rows from a sprite sheet by name.
- A generic gamepad without its own Icon Set uses the Xbox one.

## API

The entry point is `GameInput`, which initializes itself before the first scene loads and on first access. It needs no components in the scene. Without `GameInputSettings` or without an actions asset it warns once and the API does nothing.

| Property | Area |
|---|---|
| `GameInput.Maps` | Map switching. |
| `GameInput.Device` | Device in use. |
| `GameInput.Bindings` | Rebinding, clearing and resetting. |
| `GameInput.Controls` | Control settings and vibration. |
| `GameInput.Icons` | Action icons. |
| `GameInput.Cursor` | Cursor. |
| `GameInput.Actions` | The actions asset in use. |

The areas (`Bindings`, `Icons`, the presses) take the `InputAction`. An `InputActionReference` is converted with `GameInput.Resolve(reference)`, which looks it up by id in the active asset, so it also works with a `PlayerInput`'s copy; the package's components accept the reference directly. `GameInput.Find("Map/Action")` looks it up by name.

`GameInput.UsePlayerInput(PlayerInput)` makes the package operate on that `PlayerInput`'s copy of the actions, keeping the rebindings, and re-targets the current map. `PlayerInput` is optional.

### Maps

```csharp
GameInput.Maps.SwitchTo("MapName");   // clears the stack
GameInput.Maps.Push("MapName");       // remembers the current one
GameInput.Maps.Pop();                 // goes back to the previous one
```

- `Current` is the active map, `Depth` the stack height and `Changed(previous, new)` is raised on every change.
- On a change, the map and the always-active maps are enabled, and the rest are disabled.
- `Pop` with an empty stack warns and does nothing.
- UI module: if the scene's `InputSystemUIInputModule` uses actions from a map (for example `UI`) that the active asset also has, the package points the module at that asset and enables it only while that map is active. If the asset does not have that map, the module is left alone: it keeps its actions and stays enabled.

### Device

`GameInput.Device.Current` is a `DeviceKind` (`KeyboardMouse`, `Xbox`, `PlayStation`, `Generic`). `IsGamepad`, `CurrentGamepad`, `Changed(previous, new)` and `GamepadDisconnected`.

- `XInputController` is Xbox; `DualShockGamepad` (includes DualSense) is PlayStation; any other `Gamepad` is generic.
- The keyboard and mouse buttons switch instantly; mouse movement, after accumulating `Mouse Switch Threshold` pixels (the accumulated value resets after 0.5 s without movement); a stick, after exceeding `Stick Deadzone`.
- Other devices are ignored.

### Rebinding

Each action has four symmetric **slots** (`BindingSlot`): `KeyboardPrimary` and `KeyboardSecondary` (the first two keyboard or mouse bindings of the original asset) and `GamepadPrimary` and `GamepadSecondary` (the first two gamepad bindings, shared by all gamepad brands). A cleared slot is still the same slot.

A binding is assigned to a device by its control scheme: if it belongs to the keyboard and mouse group or the gamepad group of `GameInputSettings` (and only one of the two), that group decides; in any other case the original path decides. That is why a binding with an empty path keeps its slot.

The group takes precedence over the path: any binding marked with a device's group counts as a slot of that device even if its path belongs to another layout (for example, Pointer or Pen inside the keyboard and mouse group). A binding like that can create secondary rows or slots and change which binding is the device's second one; to avoid it, remove it from the group or place it after the two slots. In a composite with parts from several devices, the group of the majority of the parts that have one decides; only if no part has a group does the path decide, and a tie goes to the first part.

To add an empty slot, in the Input Actions editor add the binding to the action, leave the path empty and tick its control scheme. The slot exists and can be assigned in game. In a composite, the editor only offers the control scheme checkbox on each part, so it has to be ticked on all of them.

```csharp
RebindOperation _op = GameInput.Bindings.Rebind(_action, BindingSlot.KeyboardSecondary);
_op.ConflictDetected += _o => _o.Resolve(ConflictChoice.Swap);
_op.Completed += _o => { };
_op.Canceled += _o => { };
```

- **Same shape:** the two slots of a device must have the same shape, either two simple bindings or two composites with the same set of part names. If they do not, the second slot does not exist for that action and a warning is logged once.
- `Rebind(action, slot, part)` listens for a control and cancels the rebinding in progress, if any. Composite actions require the part (`"Up"`).
- While listening, the action is disabled; when it finishes it is left as it was (if its map was disabled, it stays disabled).
- Rebinding gamepad slots only accepts generic controls (buttons, triggers, sticks, d-pad) and saves the path as `<Gamepad>/<control>`. Keyboard and mouse rebinding excludes mouse position and delta.
- If the chosen control is already used by another slot in the same map, the operation goes to `Conflict` and waits for `Resolve(ConflictChoice)`: `Swap` (the others get the previous path), `KeepBoth` or `Cancel`.
- `Clear` empties a slot (a composite without a part clears all its parts), `Reset` and `ResetMap` remove the path overrides of an action or a map, and `ResetAll` those of the whole asset. Processor overrides are kept.
- `GetEntries(map, SlotDevice, list)` fills in one `RebindEntry` per action (or per composite part) with a binding for that device, ready to build a controls screen. Each entry carries `Device`, `HasSecondary` (there is a second binding for that device; it is false if the device's two slots have different shapes) and the slots of its row, `PrimarySlot` and `SecondarySlot`. `DisplayName` gives the binding text, empty if it has been cleared.
- `Changed` is raised after completing a rebinding, clearing, resetting or loading the saved data.

### Saving

Path overrides and control settings are saved automatically on every change and loaded at startup, in a custom format (`InputSaveData`) that only stores the changed paths. Action or binding ids that no longer exist in the asset are ignored with a warning and the rest is applied.

Loaded data replaces the asset's path overrides: all of them are removed before applying it (processor overrides are kept), so an empty, deleted or other-store save does not inherit what a previous session left behind.

- With `localdata`: `LocalDataSystem` (group `HarryTools`, key `Input`).
- Without it: `PlayerPrefs` (`HarryTools.Input`).
- `GameInput.SetSaveStore(IInputSaveStore)` replaces it with your own; `null` goes back to the default one.

### Control settings

`GameInput.Controls.Current` is a `ControlSettingsData` with `mouseSensitivity`, `stickSensitivity`, `invertMouseX`, `invertMouseY`, `invertGamepadX`, `invertGamepadY`, `vibrationEnabled` and `vibrationIntensity`. `Set(data)`, `ResetToDefaults()` and `Changed`.

- Actions listed in `Look Actions` automatically get a processor (`harryLookSettings`) that applies the sensitivity and inversion of both axes, telling mouse and gamepad apart by the control's device. The camera code does not need to change.
- `GameInput.Controls.Rumble(low, high, seconds)` vibrates the gamepad in use, with the strength of the low-frequency motor (low) and the high-frequency motor (high), from 0 to 1. Both are multiplied by `vibrationIntensity`; it does nothing with vibration disabled or without a gamepad. Vibration stops when the gamepad disconnects and when exiting Play mode. `StopRumble()` stops it.
- `PauseRumble()` silences the motors and keeps the time left on the running vibration; a vibration started during the pause waits for `ResumeRumble()`, which continues it with the remaining time. `IsRumblePaused` tells whether a pause was requested with `PauseRumble()`.
- Losing application focus also pauses vibration, instead of stopping it, and resumes it when focus comes back. That pause is independent of `PauseRumble()` and does not count for `IsRumblePaused`: vibration only continues when neither pause is active. `ResumeRumble()` continues on the gamepad in use at that moment and discards the pending vibration if there is none.

### Icons

`GameInput.Icons` follows the device in use: `GetSprite(action, part)`, `GetTmpTag(action, part)` and `GetDisplayName(action, slot, part)`. `Changed` is raised when the device or the bindings change.

- Prompt icons use the primary slot of the device in use (`KeyboardPrimary` with keyboard and mouse, `GamepadPrimary` with a gamepad). If the primary is empty and the secondary has a control, the prompt uses the secondary; if both are empty, it uses the primary and therefore the fallback glyph. A composite without a part uses the icon of its first part.
- `GetSprite(action, slot, part)` and `GetTmpTag(action, slot, part)` give the icon of a specific slot (`KeyboardPrimary`, `KeyboardSecondary`, `GamepadPrimary` or `GamepadSecondary`), for controls screens. Keyboard slots use the keyboard and mouse Icon Set; gamepad slots use the one for the gamepad in use, or the Xbox one while the keyboard is in use.
- Gamepad paths with a specific layout (`<XInputController>/buttonSouth`, `<DualShockGamepad>/...`) are looked up in the Icon Set as `<Gamepad>/...`.
- A cleared binding or one without an icon always uses the `fallback` glyph, never an empty text, so the prompt still takes up one character.
- The glyph name is the control path without `<>` and with `/` turned into `_` (`Keyboard_space`, `Gamepad_buttonSouth`).
- `GetDisplayName` returns the name from the Icon Set row and, if it has none, the Input System's (in English).

Components:

| Component | What it does |
|---|---|
| **Input Icon Image** | Puts an action's icon (`InputActionReference` and optional part) in an `Image`. It hides itself if there is no icon. |
| **Input Prompt Text** | On a `TMP_Text`, replaces the `<input=...>` tags in the text with icons and updates when the device or the bindings change. |

### `<input=...>` tag

```text
<input=Action>
<input=Map/Action>
<input=Map/Action:part>
```

- Without a map, all maps are searched; if there is ambiguity the first one wins and a warning is logged.
- An invalid tag gives the fallback glyph and a warning. A cleared action or one without an icon gives the fallback glyph without a warning. The tag never disappears from the text.
- `InputPromptText` resolves it on any `TMP_Text`. With `texteffects` installed it also works inside an `EffectText`, and the text is resolved again when the device changes without losing the typewriter progress or the command queue.
- The `texteffects` validator checks the tags against the actions asset.
- Resolving the tag does not start the package. Until it starts, with the asset in Resources or on the first API access, the tag shows the keyboard and mouse icon.

### Special presses

Three classes with `Start()`, `Stop()`, `Paused` and `UseUnscaledTime`. A running press is advanced every frame with `Time.deltaTime` (or `unscaledDeltaTime`); `Tick(dt)` lets you advance it manually and does nothing with a `dt` of 0 or less, so with `timeScale = 0` the press does not react. The action the press reads must be enabled by the game.

A press started from a callback of its own action sees that press on its first `Tick` (`WasPressedThisFrame` is still true on that frame): a `TimedPress` judges it instantly and a `MashPress` counts it.

| Class | What it does |
|---|---|
| `HoldPress(action, duration, decay)` | `Progress` rises while held and raises `Completed` when it reaches 1. The decay is how much it drops per second when released; with 0 it resets instantly. |
| `MashPress(action, perPress, decay, limit)` | Each press adds to `Progress`, which decays over time. Raises `Won` when it reaches 1 and `Lost` if the limit runs out. |
| `TimedPress(action, duration, perfectWindow, goodWindow)` | A press judged by when it happens, with the windows centered on half the duration. `Finished` gives a `TimedResult` (`Perfect`, `Good` or `Miss`). |

### Cursor

`GameInput.Cursor` applies the current map's mode (`Cursor Modes` in the settings) and hides the cursor while a gamepad is in use.

```csharp
using (GameInput.Cursor.Request(MapCursorStyle.Free)) {
    // the cursor stays free until the request is released
}
```

- `Request` sets a mode above the map's until the `CursorRequest` is released (`Release` or `Dispose`). With several live requests, the most recent one wins.
- `Effective` is the mode in effect.

### UI selection

With `Manage Selection`, while a gamepad or the keyboard is in use the package keeps a UI element selected and clears the selection when the mouse comes back. **SelectionPanel** marks a group of elements: it remembers the last one used and, if there is none, selects `Initial`. The most recently enabled panel receives the selection.

### IInputService

`IInputService` exposes `Maps`, `Device`, `Bindings`, `Controls`, `Icons`, `Cursor` and `Find` as an interface, with the `InputService` adapter that delegates to `GameInput`. The package does not depend on any service provider: the game registers it in its own.

## Optional integrations

| With | What appears |
|---|---|
| `actions` | **Switch Map**, **Push Map**, **Pop Map**, **Rumble** (with low and high strength), **Pause Rumble** and **Resume Rumble** actions. |
| `conditions` | **Device Kind** condition (a specific kind or any gamepad). |
| `texteffects` | The `<input=...>` tag inside `EffectText` (see above). |
| `localdata` | Saving rebindings and settings in `localdata`. |

The map field of the actions uses a selector with the maps of the `GameInputSettings` actions asset.

## Sample

**Controls Screen** (Package Manager > HarryTools Input > Samples): a complete controls screen with a sample scene.

- Keyboard and Gamepad tabs; the one for the device in use opens first.
- Rows generated with `GetEntries`, primary and secondary columns for keyboard and one for gamepad, a button to clear the secondary, a conflict popup (swap, use in both, cancel) and reset all.
- Control settings: sensitivity, inversion, vibration and a vibration test button.
- An area with the three press types (two bars and a ring), texts with `InputPromptText` and, if `texteffects` is installed, an `EffectText` with `<input=...>`.
- Colored sprites generated for the sample, with one Icon Set per family, and a `GameInputSettings` outside Resources that the sample assigns with `GameInputSettings.Use`.

## Limitations

- **Steam Input** can present gamepads as Xbox, so they are detected as Xbox.
- **Single player:** there is no support for multiple players or multiple gamepads assigned per player.
- **The package owns the cursor:** lock state and visibility are set by `GameInput.Cursor`; code that changes them by hand will be overwritten on the next map, device or request change.
- Control names in text are **in English** if the Icon Set row has no name of its own.
- Gamepad rebinding saves `<Gamepad>/<control>` with a list of generic controls, so it does not distinguish model-specific controls.
