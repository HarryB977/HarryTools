# Interactions

Generic interaction base for Unity, independent of the controller:

- **Interactor** (`Interactor`): whoever interacts, for example the player. It holds the focus and runs interactions by type.
- **Interactable** (`Interactable`): the object being interacted with, for example a door knob. It has a list of interactions.
- **Interaction** (`Interaction`): one way of interacting with that object. It has a type (primary, secondary…), a text for the UI ("Open") and what happens when it runs.

The package **does not detect** anything: it does not cast rays or use triggers. Each controller detects in its own way and tells the `Interactor` through `SetFocus` and `Interact`. The *Interactions* sample in `com.harryb97.tools.fps3dcontroller` does it with a raycast from the camera.

Visuals (outline, on-screen messages, button icons) are not handled by the package either: the focus and interaction events notify so each game can draw them however it wants.

> **Beta:** the API may still change before 1.0.0.

## Installation

Install the package from [OpenUPM](https://openupm.com/packages/com.harryb97.tools.interactions/):

```sh
openupm add com.harryb97.tools.interactions@1.0.0-beta.1
```

By git URL, its dependency has to be added too, because Unity does not resolve it in that case:

```json
"com.harryb97.tools.interactions": "https://github.com/HarryB977/HarryTools.git?path=/Packages/com.harryb97.tools.interactions#interactions/1.0.0-beta.1",
"com.harryb97.tools.serializereferences": "https://github.com/HarryB977/HarryTools.git?path=/Packages/com.harryb97.tools.serializereferences#serializereferences/1.0.3"
```

## Setup without code

1. **Interaction types.** *Create > HarryTools > Interactions > Interaction Type*. Create one for each way of interacting your game has, for example `Primary` and `Secondary`. The package does not decide how many there are or which button they map to: that is up to whoever detects.
2. **Interactable.** On the object (with its collider), *Add Component > HarryTools > Interactions > Interactable*. Add one interaction per type:
   - **Type**: the type asset.
   - **Text**: *Fixed Text* or *Localized Text* (see below). Optional.
   - **Active**: whether it can run.
   - **Ignore While Running**: on by default. While a response is still running (for example, the door animation), new attempts are ignored.
   - **Responses**: what happens. *Unity Event* comes with the package; *Action List* shows up if the project has `com.harryb97.tools.actions`.
3. **Interactor.** On the player, *Add Component > HarryTools > Interactions > Interactor*, plus the component that detects (for example, the one in the `fps3dcontroller` sample).

If two parts of the same object are used separately (a knob and a latch), each one is an `Interactable` with its own collider. If they are several actions on the same part (opening and locking the knob), they go on the same `Interactable`, each with its own type.

## Usage from code

```csharp
using HarryTools.Interactions;

// Whoever detects (raycast, trigger…):
interactor.SetFocus(_hitInteractable);      // null to release the focus
if (_primaryPressed) interactor.Interact(primaryType);

// The game UI:
interactor.FocusChanged += (_previous, _current) => { /* show or hide the message and the outline */ };
interactor.FocusUpdated += _interactable => { /* the focus's text or interactions changed */ };
foreach (Interaction _interaction in interactor.Focus.AvailableInteractions) {
    Debug.Log($"{_interaction.Type.name}: {_interaction.Text}");
}

// At runtime:
_interactable.SetActive(false);
if (_interactable.TryGetInteraction(secondaryType, out Interaction _lock)) _lock.SetText("Unlock");
```

| Member | What it does |
|---|---|
| `Interactor.SetFocus(Interactable)` | Changes the focus. An object that cannot receive focus counts as `null` |
| `Interactor.Interact(InteractionType)` | Runs the first active interaction of that type on the focus. Returns `false` if nothing ran |
| `Interactor.Focus` | The current focus, or `null` |
| `Interactor.FocusChanged` | `(previous, current)`, either one can be `null`. There is also a `UnityEvent<Interactable>` |
| `Interactor.FocusUpdated` | The focus did not change, but its text or its interactions did |
| `Interactor.Interacted` | `(Interactable, Interaction)` after running |
| `Interactable.FocusEntered` / `FocusExited` / `Interacted` | The same, seen from the object. Also as `UnityEvent` in the inspector |
| `Interactable.Changed` | Its active state, its enabled state or an interaction changed |
| `Interactable.CanBeFocused` | Active, enabled and with at least one active interaction |
| `Interactable.AvailableInteractions` | Active interactions, in order |
| `Interactable.TryGetInteraction(InteractionType, out Interaction)` | First active interaction of that type |
| `Interactable.SetActive(bool)`, `Interaction.SetActive(bool)` | Activate or deactivate |
| `Interaction.SetText(string)` / `SetText(IInteractionText)` | Change the text. With `string` a fixed text is used |
| `Interaction.Text`, `Type`, `IsActive`, `IsRunning` | Interaction state |

To create your own texts or responses, implement `IInteractionText` or `IInteractionResponse` in a `[Serializable]` class with `[TypeMenu("...")]`, and they will appear in the inspector dropdown.

## Focus rules

- When the focus changes, the previous one is notified first (`FocusExited`) and then the new one (`FocusEntered`).
- Calling `SetFocus` with the current focus does nothing.
- An `Interactable` that is inactive, disabled or without active interactions cannot receive focus. If it loses that while focused (it is deactivated, destroyed or left without active interactions), the `Interactor` releases it.
- Disabling the `Interactor` releases the focus.
- `Interact` without focus, with a `null` type or with a type the focus does not have returns `false`, with no errors or events.
- If there are several interactions of the same type, the first active one is used.

## Optional assemblies

They are only compiled if the project has the corresponding package. Without it, they do not appear and do not cause errors.

| Assembly | Requires | Includes |
|---|---|---|
| `HarryTools.Interactions.Actions` | `com.harryb97.tools.actions` 2.0.0-beta.1 or later | **Action List** response, which runs an `ActionList` with `Self` = the Interactable and `Target` = the Interactor's GameObject. **Interactions/Set Interactable Active**, **Set Interaction Active** and **Set Interaction Text** actions; by default they target `Self` |
| `HarryTools.Interactions.Localization` | `com.unity.localization` | **Localized Text** text (`LocalizedString`). Notifies through `FocusUpdated` when the language changes |

With Actions and Conditions, conditional logic goes inside the list. For example, a door that rattles if it is locked: *If* (game condition) → rattle animation; otherwise → open animation.

## Limitations

- No hold-to-interact or look-for-a-while interactions.
- An `Interactor` does not lock the object: if two of them focus the same one, each receives its own events.
- `Localized Text` gets the text synchronously (`GetLocalizedString`).
- No state saving.
