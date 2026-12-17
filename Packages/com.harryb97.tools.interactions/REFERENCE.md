# HarryTools Interactions: reference

Every rule and detail of the package. To learn how to use it, start with the [guide](README.md).

- [Installing by git URL](#installing-by-git-url)
- [Inspector](#inspector)
- [Members](#members)
- [Your own texts and responses](#your-own-texts-and-responses)
- [Focus rules](#focus-rules)
- [Optional assemblies](#optional-assemblies)
- [Limitations](#limitations)

All code is in the `HarryTools.Interactions` namespace.

## Installing by git URL

Unity does not resolve the dependencies of a package installed by git URL, so they have to be added too:

```json
"com.harryb97.tools.interactions": "https://github.com/HarryB977/HarryTools.git?path=/Packages/com.harryb97.tools.interactions#interactions/1.0.0-beta.2",
"com.harryb97.tools.serializereferences": "https://github.com/HarryB977/HarryTools.git?path=/Packages/com.harryb97.tools.serializereferences#serializereferences/1.0.3"
```

Requires Unity 6000.0 or later.

## Inspector

**Interaction Type** (*Create > HarryTools > Interactions > Interaction Type*) has no fields: it identifies a way of interacting. The package does not decide how many there are or which button they map to.

Fields of each interaction of an **Interactable**:

| Field | What it is |
|---|---|
| **Type** | The type asset |
| **Text** | *Fixed Text* or *Localized Text*. Optional |
| **Active** | Whether it can run |
| **Ignore While Running** | On by default. While a response is still running, new attempts are ignored |
| **Responses** | What happens, in order. *Unity Event* comes with the package; *Action List* appears with `com.harryb97.tools.actions` |

The **Interactable** also has its own **Active** field and the events **On Focus Entered**, **On Focus Exited** and **On Interacted**. The **Interactor** has **On Focus Changed**.

## Members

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

## Your own texts and responses

Implement `IInteractionText` or `IInteractionResponse` in a `[Serializable]` class with `[TypeMenu("...")]`, and it will appear in the inspector dropdown.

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

With Actions and Conditions, conditional logic goes inside the list.

## Limitations

- No hold-to-interact or look-for-a-while interactions.
- An `Interactor` does not lock the object: if two of them focus the same one, each receives its own events.
- `Localized Text` gets the text synchronously (`GetLocalizedString`).
- No state saving.
