# HarryTools Interactions

Lets the player look at an object, see what can be done with it ("Turn on") and do it with a button.

- Each object says what can be done with it and what happens, from the inspector.
- Your interface is told when the player looks at an object and when stops looking, to show or hide the text.
- The same object can have several interactions, each with its own button.

> **Beta:** the API may still change before 1.0.0.

## How it works

There are three parts:

| Part | What it is | Where it goes |
|---|---|---|
| **Interactable** | The object you interact with. It has a list of interactions. | On the object, next to its collider |
| **Interactor** | Who interacts. It remembers which object the player is looking at: that object is the **focus**. | On the player |
| **Interaction Type** | An asset that represents a button: the main one, the secondary one... | In your project folder |

The player does not know what each object does. It only says "I press the main button on what I am looking at", and the object answers.

**What the package does not include:** it does not look for objects and it does not draw anything. You decide how the player points at them (looking, getting close, with the mouse...) and how the text looks. This guide has a script for each thing, ready to copy.

## Installation

You need Unity 6000.0 or later and the [OpenUPM CLI](https://openupm.com/docs/getting-started-cli.html). This package is not in OpenUPM yet, so there are two steps, in this order:

1. Install the package it depends on. From your project folder:

   ```sh
   openupm add com.harryb97.tools.serializereferences@1.0.3
   ```

2. In Unity, open **Window > Package Manager**, press **+ > Install package from git URL** and paste this:

   ```text
   https://github.com/HarryB977/HarryTools.git?path=/Packages/com.harryb97.tools.interactions#interactions/1.0.0-beta.2
   ```

If your scripts are inside an assembly definition, add `HarryTools.Interactions` to its references.

## Getting started

At the end of these steps you will have a lamp that turns on and off when you look at it and press **E**.

### 1. Create the interaction type

In your project folder, use **Create > HarryTools > Interactions > Interaction Type** and call it `Primary`. It represents the main button, and all the objects of the game will share it.

You do not have to fill in anything. The asset is only used to drag it: to the object and to the player.

### 2. Prepare the object

This is what the lamp does. It knows nothing about interactions:

```csharp
// Lamp.cs
using UnityEngine;

public class Lamp : MonoBehaviour {
    [SerializeField] private Light m_light;

    // The interaction calls it
    public void Toggle() {
        m_light.enabled = !m_light.enabled;
    }
}
```

1. Add `Lamp` to the object and drag its light. The object needs a collider.
2. Press **Add Component > HarryTools > Interactions > Interactable**.
3. In **Interactions**, press **+** and fill in:
   - **Type**: drag the `Primary` asset.
   - **Text**: choose **Fixed Text** and write `Turn on / off`. It is what the player will read.
   - **Responses**: press **+**, choose **Unity Event**, drag the lamp and choose **Lamp > Toggle**.

### 3. Prepare the player

This script looks for what is in front of the camera and tells the `Interactor`:

```csharp
// PlayerInteraction.cs
using HarryTools.Interactions;
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerInteraction : MonoBehaviour {
    [SerializeField] private Interactor m_interactor;
    [SerializeField] private Camera m_camera;
    [SerializeField] private float m_distance = 2.5f;
    [SerializeField] private InteractionType m_primary;

    private void Update() {
        m_interactor.SetFocus(FindObjectInFront());

        if (Keyboard.current.eKey.wasPressedThisFrame) m_interactor.Interact(m_primary);
    }

    private Interactable FindObjectInFront() {
        Transform _eyes = m_camera.transform;
        if (!Physics.Raycast(_eyes.position, _eyes.forward, out RaycastHit _hit, m_distance)) return null;
        return _hit.collider.GetComponentInParent<Interactable>();   // null if it is a normal object
    }
}
```

1. On the player, press **Add Component > HarryTools > Interactions > Interactor**.
2. Add `PlayerInteraction` and drag the `Interactor`, the camera and the `Primary` asset.

Press Play, look at the lamp and press **E**.

The two methods you have used are the important ones:

| Method | What it does |
|---|---|
| `SetFocus(interactable)` | Says what the player is looking at. With `null`, nothing. You can call it every frame: if it is the same object, it does nothing |
| `Interact(type)` | Presses that button on the focus. Returns `false` if nothing happened, for example because there was no object |

## Show the text on screen

The `Interactor` tells you when the focus changes, so you do not have to check it in `Update`:

```csharp
// InteractionLabel.cs
using HarryTools.Interactions;
using TMPro;
using UnityEngine;

public class InteractionLabel : MonoBehaviour {
    [SerializeField] private Interactor m_interactor;
    [SerializeField] private InteractionType m_primary;
    [SerializeField] private TMP_Text m_label;

    private void OnEnable() {
        m_interactor.FocusChanged += OnFocusChanged;
        m_interactor.FocusUpdated += Show;
        Show(m_interactor.Focus);
    }

    private void OnDisable() {
        m_interactor.FocusChanged -= OnFocusChanged;
        m_interactor.FocusUpdated -= Show;
    }

    private void OnFocusChanged(Interactable _previous, Interactable _current) => Show(_current);

    private void Show(Interactable _focus) {
        if (_focus != null && _focus.TryGetInteraction(m_primary, out Interaction _interaction)) {
            m_label.text = "E: " + _interaction.Text;
        } else {
            m_label.text = "";
        }
    }
}
```

| Event | When it happens |
|---|---|
| `FocusChanged` | The player looks at another object, or stops looking. `_current` is `null` if there is none |
| `FocusUpdated` | It is the same object, but its text or its interactions have changed |
| `Interacted` | An interaction has been done |

Put this script on an object that is always active, not on the text that you hide.

## Highlight the object you look at

You do not need code. The **Interactable** has three events in the inspector: **On Focus Entered** (the player starts looking), **On Focus Exited** (stops looking) and **On Interacted**. For example, connect the first two to activate and deactivate an outline.

## Add a second button

1. Create another interaction type, `Secondary`.
2. In the **Interactable**, add another interaction with that type, its text and its response.
3. In `PlayerInteraction`, add another variable for the type, and the line that uses it in `Update`:

```csharp
[SerializeField] private InteractionType m_secondary;

private void Update() {
    m_interactor.SetFocus(FindObjectInFront());

    if (Keyboard.current.eKey.wasPressedThisFrame) m_interactor.Interact(m_primary);
    if (Keyboard.current.fKey.wasPressedThisFrame) m_interactor.Interact(m_secondary);
}
```

To write all the available options on screen, go through `AvailableInteractions` of the focus: each one has its `Type` and its `Text`.

If an object has two parts that are used separately, like two buttons of the same machine, put an **Interactable** on each one, with its own collider.

## Change an object while playing

The lamp could say "Turn on" or "Turn off" depending on how it is:

```csharp
// Lamp.cs
using HarryTools.Interactions;
using UnityEngine;

public class Lamp : MonoBehaviour {
    [SerializeField] private Light m_light;
    [SerializeField] private Interactable m_interactable;
    [SerializeField] private InteractionType m_primary;

    private void Start() => UpdateText();

    // The interaction calls it
    public void Toggle() {
        m_light.enabled = !m_light.enabled;
        UpdateText();
    }

    // Call it when the lamp breaks
    public void Break() {
        m_light.enabled = false;
        m_interactable.SetActive(false);   // the player cannot use it any more
    }

    private void UpdateText() {
        if (m_interactable.TryGetInteraction(m_primary, out Interaction _interaction)) {
            _interaction.SetText(m_light.enabled ? "Turn off" : "Turn on");
        }
    }
}
```

The text on screen changes by itself, because `FocusUpdated` notifies it.

| Method | What it does |
|---|---|
| `interactable.SetActive(false)` | Deactivates the whole object. If the player was looking at it, the focus is released |
| `interaction.SetActive(false)` | Deactivates only one of its interactions |
| `interaction.SetText("Turn off")` | Changes what the player reads |

`TryGetInteraction` only finds active interactions. To activate one again, keep it in a variable before deactivating it.

## With other packages

- **[Actions](https://github.com/HarryB977/HarryTools/blob/main/Packages/com.harryb97.tools.actions/README.md):** if you install it, **Responses** also offers **Action List**: several actions in order (play an animation, wait, play a sound...) without code. While the list is running, pressing again does nothing.
- **Localization** (the Unity package): if you install it, **Text** also offers **Localized Text**, which is translated to the language of the game.

## If something does not work

**Nothing happens when I press the button.** Check, in this order: the object has a collider, the **Interactable** is on that object or on one of its parents, the interaction has the same **Type** asset as the player, and **Active** is checked.

**The focus is always empty.** The ray may be hitting the player. Put the player on another layer and leave it out of the raycast, or move the camera outside its collider.

**It works only once.** With **Ignore While Running**, a new interaction is ignored while the previous one has not finished. If the response is an **Action List**, check that it ends.

**The text stays on screen.** Listen to `FocusChanged` with `_current` equal to `null`, as in the example.

**The object does not react to `SetFocus`.** An object that is deactivated or that has no active interactions cannot receive the focus.

## Sample

The [FPS 3D Controller](https://github.com/HarryB977/HarryTools/blob/main/Packages/com.harryb97.tools.fps3dcontroller/README.md) package has an **Interactions** sample: a scene with a door that can be opened and locked, the detector and the text on screen.

## More

The [reference](REFERENCE.md) has every member, the rules of the focus, the actions it adds to the Actions package and how to create your own texts and responses.
