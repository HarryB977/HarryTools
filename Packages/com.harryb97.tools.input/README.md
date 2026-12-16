# HarryTools Input

Works on top of Unity's Input System and does the parts that every game has to write again:

- Switching between groups of actions: gameplay, menu, vehicle...
- Showing the right button icon for the keyboard, the Xbox gamepad or the PlayStation one.
- Letting the player change the controls, and saving them.
- Camera sensitivity, inverted axes and vibration.
- Hiding the cursor, and using menus with a gamepad.

> **Beta:** the API may still change before 1.0.0.

## How it works

In Unity's Input System, the actions of the game (Move, Jump, Attack...) are in an **actions asset**. They are grouped in **maps**: usually one for the gameplay and one for the menus.

This package does not replace any of that. You create the actions in the same editor and read them in the same way. What you get is a class, `GameInput`, with one property for each job:

| Property | What it is for |
|---|---|
| `GameInput.Maps` | Choose which map is active. |
| `GameInput.Device` | Know if the player is using the keyboard or a gamepad, and which one. |
| `GameInput.Icons` | Get the icon of an action. |
| `GameInput.Bindings` | Change the key or button of an action. |
| `GameInput.Controls` | Sensitivity, inverted axes and vibration. |
| `GameInput.Cursor` | Free or lock the cursor. |

It starts on its own with the game. You do not have to add anything to the scene.

**What the package does not include:** the icons. You need your own sprites for the keys and buttons.

## Installation

You need Unity 6000.0 or later and the [OpenUPM CLI](https://openupm.com/docs/getting-started-cli.html). From your project folder:

```sh
openupm add com.harryb97.tools.input@1.0.0-beta.3
```

This also installs the Input System and the other packages it depends on. If Unity asks to enable the new input backend, accept. To install it by git URL instead, see the [reference](REFERENCE.md#installing-by-git-url).

If your scripts are inside an assembly definition, add `HarryTools.InputTool` and `Unity.InputSystem` to its references.

## Getting started

At the end of these steps you will have a script that reads an action, with the package running.

### 1. Have an actions asset

New Unity projects already have one: `InputSystem_Actions`, in the `Assets` folder. It has a `Player` map and a `UI` map, and this guide uses them.

If yours does not have it, create one with **Create > Input Actions** and add your maps and actions.

### 2. Create the settings

1. Open **Project Settings > HarryTools > Input**. Opening the page creates the settings file in `Assets/HarryTools/Input/Resources`. Do not move it out of a `Resources` folder.
2. Drag your actions asset to **Actions**.
3. In **Initial Map**, choose the map that is active when the game starts: `Player`.

### 3. Read an action

```csharp
// PlayerController.cs
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerController : MonoBehaviour {
    [SerializeField] private InputActionReference m_move;
    [SerializeField] private InputActionReference m_jump;
    [SerializeField] private float m_speed = 5f;

    private void Update() {
        Vector2 _move = m_move.action.ReadValue<Vector2>();
        transform.Translate(new Vector3(_move.x, 0f, _move.y) * (m_speed * Time.deltaTime));

        if (m_jump.action.WasPressedThisFrame()) {
            Debug.Log("Jump");
        }
    }
}
```

Add it to an object and choose the `Move` and `Jump` actions in the inspector. They are in the actions asset, if you open it with the small arrow in the Project window.

This is the normal way to read actions in the Input System. The package already enabled the `Player` map, so you do not have to call `Enable()`.

### 4. Try it

Press Play. The object moves with WASD and with a gamepad, and the console shows `Jump` when you press space.

## Switch between gameplay and menus

Only one map is active at a time. When a menu opens, you change to the `UI` map and the player stops moving. When it closes, you go back.

This example needs an action that opens the menu. Add one called `Pause` to the `Player` map, with the Escape key.

```csharp
// PauseMenu.cs
using HarryTools.InputTool;
using UnityEngine;
using UnityEngine.InputSystem;

public class PauseMenu : MonoBehaviour {
    [SerializeField] private GameObject m_panel;
    [SerializeField] private InputActionReference m_pause;
    [SerializeField, MapName] private string m_menuMap;   // choose "UI" in the inspector

    private void Update() {
        if (m_pause.action.WasPressedThisFrame()) {
            Open();
        }
    }

    private void Open() {
        m_panel.SetActive(true);
        GameInput.Maps.Push(m_menuMap);   // activates UI and remembers Player
    }

    // Connect it to the "Resume" button of the panel
    public void Close() {
        m_panel.SetActive(false);
        GameInput.Maps.Pop();             // goes back to Player
    }
}
```

The panel has to be a different object from the one with the script.

`[MapName]` turns the text field into a list with the maps of your asset, so you do not have to write the name.

There are two ways to change:

| Use | When |
|---|---|
| `Push` and `Pop` | Something opens on top and then closes: a menu, the inventory, a dialogue. `Pop` goes back to the map that was active. |
| `SwitchTo` | The change is for good and there is nothing to go back to: from the main menu to the gameplay. |

### Maps that are always active

Some actions have to work with any map, like a screenshot or a push-to-talk key. Put them in their own map and add it to **Always Active Maps** in Project Settings.

The buttons on the screen do not need this: the EventSystem that Unity creates has its own actions, and they work with any map. Only if you assigned your asset to the EventSystem, its buttons stop reacting when the `UI` map is not active. In that case, add `UI` to the list.

### Hide the cursor during the gameplay

In Project Settings, add a row to **Cursor Modes** for each map:

| Mode | What happens |
|---|---|
| `Free` | The cursor is visible and moves freely. It is the mode of the maps without a row. |
| `Confined` | Visible, but it does not leave the window. |
| `LockedHidden` | Hidden and fixed in the center. For first and third person games. |

With `Player` in `LockedHidden`, the menu of the example above shows the cursor when it opens and hides it when it closes. While the player uses a gamepad, the cursor is always hidden.

The package controls the cursor from now on. Do not change `Cursor.visible` or `Cursor.lockState` in your scripts.

## Show the icon of a button

The icon changes by itself when the player picks up a gamepad, and when the player changes the controls.

### 1. Create the icons

You need one group of icons, an **Icon Set**, for each kind of device:

1. Import an image with all the icons of the device, as a **Sprite (2D and UI)** in **Multiple** mode, and slice it in the Sprite Editor. All the icons of a set have to be in the same image.
2. Create the set with **Create > HarryTools > Input > Icon Set**.
3. In **Kind**, choose the device: `KeyboardMouse`, `Xbox`, `PlayStation` or `Generic`.
4. In **Fallback**, put the icon that is shown when a key has no icon. It is required.
5. Assign a sprite to each key or button of the list. If the sprites have names like `space` or `buttonSouth`, drag the image to **Sprite Sheet** and press **Auto-fill**.
6. Open **Project Settings > HarryTools > Input** and add the set to **Icon Sets**.

To start, one set for the keyboard and one for Xbox are enough: the other gamepads use the Xbox one until they have their own.

### 2. Show it

You do not need code. Choose the one you need:

| To show | Do this |
|---|---|
| Only the icon | Add the **Input Icon Image** component to a UI image and choose the action. |
| A text with icons inside | Add the **Input Prompt Text** component to a TextMeshPro text and write the text in the component. |

In the text, write the name of the action where you want its icon:

```text
Press <input=Jump> to jump
```

`Jump` is the name that the action has in the actions asset. For one direction of an action like Move, add it at the end: `<input=Move:up>`.

## Know which device the player uses

```csharp
// DeviceLabel.cs
using HarryTools.InputTool;
using TMPro;
using UnityEngine;

public class DeviceLabel : MonoBehaviour {
    [SerializeField] private TMP_Text m_label;

    private void OnEnable() {
        GameInput.Device.Changed += Refresh;
        Refresh(GameInput.Device.Current, GameInput.Device.Current);
    }

    private void OnDisable() {
        GameInput.Device.Changed -= Refresh;
    }

    private void Refresh(DeviceKind _previous, DeviceKind _current) {
        m_label.text = GameInput.Device.IsGamepad ? "Gamepad" : "Keyboard and mouse";
    }
}
```

`Current` gives the exact kind: `KeyboardMouse`, `Xbox`, `PlayStation` or `Generic`. There is also `GameInput.Device.GamepadDisconnected`, useful to pause the game.

## Let the player change the controls

One component for each row of your controls screen. It shows the key and changes it when the button is pressed:

```csharp
// RebindButton.cs
using HarryTools.InputTool;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

public class RebindButton : MonoBehaviour {
    [SerializeField] private InputActionReference m_action;
    [SerializeField] private BindingSlot m_slot = BindingSlot.KeyboardPrimary;
    [SerializeField] private string m_part;   // empty, except for actions with directions
    [SerializeField] private TMP_Text m_label;

    private void OnEnable() {
        GameInput.Bindings.Changed += ShowControl;
        ShowControl();
    }

    private void OnDisable() {
        GameInput.Bindings.Changed -= ShowControl;
    }

    // Connect it to the button
    public void Rebind() {
        m_label.text = "Press a key...";
        RebindOperation _rebind = GameInput.Bindings.Rebind(m_action, m_slot, m_part);
        _rebind.ConflictDetected += Swap;
        _rebind.Canceled += Cancel;
    }

    private void ShowControl() {
        m_label.text = GameInput.Bindings.DisplayName(m_action, m_slot, m_part);
    }

    // The key is already used by another action: each one takes the key of the other
    private void Swap(RebindOperation _rebind) {
        _rebind.Resolve(ConflictChoice.Swap);
    }

    private void Cancel(RebindOperation _rebind) {
        ShowControl();
    }
}
```

- **The slot** says which key is changed. Each action can have two for the keyboard and mouse (`KeyboardPrimary`, `KeyboardSecondary`) and two for the gamepad (`GamepadPrimary`, `GamepadSecondary`).
- **The part** is only for actions like Move, where each direction has its own key. Make one row for each: `Up`, `Down`, `Left` and `Right`. They are the names that appear in the actions asset.
- **Escape** cancels. You can change that key in Project Settings.
- **Saving is automatic**, and so is loading when the game starts.

To go back to the original controls, call `GameInput.Bindings.ResetAll()` from a button.

### A complete controls screen

The package has one already made, with keyboard and gamepad tabs, conflicts and options. Import it from **Package Manager > HarryTools Input > Samples > Controls Screen** and change it as you like.

## Sensitivity, inverted axes and vibration

First, tell the package which actions move the camera: in Project Settings, add your `Look` action to **Look Actions**. From then on, its value already includes the sensitivity and the inverted axes. Your camera script does not change.

Then connect your options menu. This is the mouse sensitivity:

```csharp
// SensitivitySlider.cs
using HarryTools.InputTool;
using UnityEngine;
using UnityEngine.UI;

public class SensitivitySlider : MonoBehaviour {
    [SerializeField] private Slider m_slider;   // for example, from 0.1 to 3

    private void OnEnable() {
        m_slider.value = GameInput.Controls.Current.mouseSensitivity;
        m_slider.onValueChanged.AddListener(SetSensitivity);
    }

    private void OnDisable() {
        m_slider.onValueChanged.RemoveListener(SetSensitivity);
    }

    private void SetSensitivity(float _value) {
        ControlSettingsData _data = GameInput.Controls.Current;   // a copy of all the options
        _data.mouseSensitivity = _value;                          // change one
        GameInput.Controls.Set(_data);                            // apply and save
    }
}
```

The other options work in the same way: `stickSensitivity`, `invertMouseX`, `invertMouseY`, `invertGamepadX`, `invertGamepadY`, `vibrationEnabled` and `vibrationIntensity`.

### Make the gamepad vibrate

From any script, when something happens:

```csharp
// Explosion.cs
using HarryTools.InputTool;
using UnityEngine;

public class Explosion : MonoBehaviour {
    private void Start() {
        GameInput.Controls.Rumble(0.8f, 0.3f, 0.4f);   // strong motor, weak motor, seconds
    }
}
```

The strength goes from 0 to 1. Nothing happens if the player turned vibration off or is using the keyboard.

## Hold, mash and timed presses

For interactions that are more than one press. This one fills a ring while the button is held:

```csharp
// HoldToOpen.cs
using HarryTools.InputTool;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class HoldToOpen : MonoBehaviour {
    [SerializeField] private InputActionReference m_action;
    [SerializeField] private Image m_ring;   // an image of type Filled

    private HoldPress m_hold;

    private void OnEnable() {
        m_hold = new HoldPress(m_action, 1.5f);   // seconds it has to be held
        m_hold.Completed += Open;
        m_hold.Start();                           // starts listening to the button
    }

    private void OnDisable() {
        m_hold.Completed -= Open;
        m_hold.Stop();
    }

    private void Update() {
        m_ring.fillAmount = m_hold.Progress;      // from 0 to 1
    }

    private void Open() {
        Debug.Log("Open");
    }
}
```

The three kinds are used in the same way:

| Class | What the player does | Events |
|---|---|---|
| `new HoldPress(action, seconds)` | Keeps the button pressed. | `Completed` |
| `new MashPress(action, perPress, lostPerSecond, limit)` | Presses many times. Each press fills `perPress` (0.1 is ten presses) and the bar empties with time. | `Won`, `Lost` |
| `new TimedPress(action, seconds, perfect, good)` | Presses once, at the right moment: the middle of the time. `perfect` and `good` are how many seconds each window lasts. | `Finished`, with `Perfect`, `Good` or `Miss` |

## Use menus with a gamepad

A gamepad has no cursor, so one button of the menu always has to be selected. The package does it for you:

1. Add a **SelectionPanel** component to each menu or window.
2. In **Initial**, choose the button that is selected when it opens.

When the menu opens again, the last button used is selected. When the player moves the mouse, the selection disappears.

## What you will use most

| Member | What it does |
|---|---|
| `GameInput.Maps.SwitchTo(map)` | Changes the active map. |
| `GameInput.Maps.Push(map)` / `Pop()` | Changes the map and goes back later. |
| `GameInput.Device.Current` / `IsGamepad` | The device in use. |
| `GameInput.Device.Changed` | Event: the player changed device. |
| `GameInput.Icons.GetSprite(action)` | The icon of an action, if you need it from code. |
| `GameInput.Bindings.Rebind(action, slot, part)` | Waits for a key and assigns it. |
| `GameInput.Bindings.DisplayName(action, slot, part)` | The name of the key. |
| `GameInput.Bindings.Clear(action, slot)` | Leaves the action without that key. |
| `GameInput.Bindings.ResetAll()` | The original controls. |
| `GameInput.Bindings.Changed` | Event: a control changed. |
| `GameInput.Controls.Current` / `Set(data)` | Reads and changes the options. |
| `GameInput.Controls.Rumble(strong, weak, seconds)` | Vibration. |
| `GameInput.Cursor.Request(mode)` | Changes the cursor for a while, whatever the map is. See the [reference](REFERENCE.md#cursor). |

Where it says `action` you can pass the `InputActionReference` of the inspector.

## If something does not work

**`No GameInputSettings asset found` in the console.** Open **Project Settings > HarryTools > Input** once, outside Play mode. If you moved the settings file, it has to be inside a folder called `Resources`.

**`The GameInputSettings asset has no Actions asset assigned`.** Drag your actions asset to **Actions** in that page.

**An action does nothing.** Its map is not the active one. The active map is `GameInput.Maps.Current.name`. Check **Initial Map**, and that every `Push` has its `Pop`.

**The buttons on the screen do not react.** Check that the scene has an EventSystem with the **Input System UI Input Module** component. If that component uses your actions asset, the `UI` map has to be active: add it to **Always Active Maps**, or change to it when the menu opens.

**Some actions do not change when the player changes the controls.** The script uses another copy of the actions: the C# class that Unity can generate from the asset, or a `PlayerInput` component. Use `InputActionReference` fields. With `PlayerInput`, call `GameInput.UsePlayerInput(playerInput)` once at the start.

**An icon is always the fallback one.** That key has no sprite in the Icon Set, or the set is not in the **Icon Sets** list.

**`<input=...>` appears as text.** The text has no **Input Prompt Text** component, or the text was written in TextMeshPro instead of in the component.

**`Rebind` gives an `ArgumentException`.** The action does not have that slot, or it has directions and the part is empty. To add a second key to an action, add another binding in the actions asset.

## More

The [reference](REFERENCE.md) has every detail: all the settings, the exact rules of the slots and the conflicts, saving the controls in your own system, the integration with other HarryTools packages and the limitations.
