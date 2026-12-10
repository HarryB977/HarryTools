# HarryTools Text Effects

Typewriter and text effects for TextMeshPro, controlled with tags inside the text itself:

- Typewriter on any `TMP_Text`, both UGUI (`TextMeshProUGUI`) and 3D (`TextMeshPro`).
- Tags in the text: pauses, speed changes, waiting for confirmation, events, voice changes, instant blocks and effects.
- **Appear**, **continuous**, **one-shot** and **disappear** effects, defined as presets (assets) and extensible with your own classes. Presets accept optional parameters inside the tag.
- Per-character sound (typing voice), with a sound from the `audio` package if it is installed.
- Text events that run `ActionList`s from the `actions` package, in a sequential queue, plus a C# event.
- Localized text on the component itself (`LocalizedString`) if `com.unity.localization` is installed.
- Markup validation in the inspector and across languages, and an editor preview without entering Play mode.
- No per-frame allocations while the text is typed, animated or hidden; frames that run event actions or play a voice may allocate memory (that of the actions and of the audio package).

> **Beta:** the API may still change before 1.0.0.

## Installation

1. Install **PrimeTween** before the package. OpenUPM only has 1.3.3 and the dependency requires 1.5.0 or later, so use one of these two ways:
   - From the Asset Store: after importing it, select `Assets/Plugins/PrimeTween/PrimeTweenInstaller.asset` and click **Install**. That adds `"com.kyrylokuzyk.primetween": "file:../Assets/Plugins/PrimeTween/internal/com.kyrylokuzyk.primetween-<version>.tgz"` to `manifest.json`. Importing the asset alone is not enough.
   - From the author's npm registry: scope `com.kyrylokuzyk`, URL `https://registry.npmjs.org`. In that case remove `com.kyrylokuzyk` from the OpenUPM registry scopes if the CLI adds it.
2. Install the package from [OpenUPM](https://openupm.com/packages/com.harryb97.tools.texteffects/). The CLI also adds UniTask and the `com.harryb97.*` packages it depends on:

   ```sh
   openupm add com.harryb97.tools.texteffects@1.0.0-beta.1
   ```

To install it by git URL you also have to add its dependencies, because Unity does not resolve them in that case. UniTask (`com.cysharp.unitask`) is installed from OpenUPM:

```json
"com.harryb97.tools.texteffects": "https://github.com/HarryB977/HarryTools.git?path=/Packages/com.harryb97.tools.texteffects#texteffects/1.0.0-beta.1",
"com.harryb97.tools.actions": "https://github.com/HarryB977/HarryTools.git?path=/Packages/com.harryb97.tools.actions#actions/2.0.0-beta.1",
"com.harryb97.tools.conditions": "https://github.com/HarryB977/HarryTools.git?path=/Packages/com.harryb97.tools.conditions#conditions/2.0.0-beta.1",
"com.harryb97.tools.scenerefs": "https://github.com/HarryB977/HarryTools.git?path=/Packages/com.harryb97.tools.scenerefs#scenerefs/1.0.0-beta.1",
"com.harryb97.tools.serializereferences": "https://github.com/HarryB977/HarryTools.git?path=/Packages/com.harryb97.tools.serializereferences#serializereferences/1.0.3",
"com.harryb97.tools.logger": "https://github.com/HarryB977/HarryTools.git?path=/Packages/com.harryb97.tools.logger#logger/1.0.3",
"com.harryb97.tools.domainreload": "https://github.com/HarryB977/HarryTools.git?path=/Packages/com.harryb97.tools.domainreload#domainreload/1.0.3",
"com.cysharp.unitask": "2.5.10"
```

Requires Unity 6000.0 or later and `com.unity.ugui` 2.0.0 (TextMeshPro).

**Optional packages** (the package compiles and works without them; the code that uses them is only enabled when they are detected):

| Package | What it adds |
|---|---|
| `com.unity.localization` | The *Localized* text source on the component and String Table validation. |
| `com.harryb97.tools.audio` | The sound of typing voices (`SoundRef` from the `audio` catalog). Without it, the voice only filters which characters make a sound and the per-character event reports the active voice. |

## Getting started

1. Open **Project Settings > HarryTools > Text Effects** (or the **Tools > HarryTools > Text Effects > Open Settings** menu). The first time the page is opened (outside Play mode) the `TextEffectsSettings` asset is created in `Assets/HarryTools/TextEffects/Resources/`, already holding the package's 10 presets and the default effects: `fade` for appear and `fadeout` for disappear. This asset goes into git and into the build.
2. Add an **EffectText** component to an object with `TextMeshProUGUI` or `TextMeshPro` (the required `TMP_Text` is added automatically).
3. Write the text with tags in the inspector and click **Play** in the component's own preview, or enter Play mode.

While the `TextEffectsSettings` asset exists, the registry maintains itself: every preset (`TextEffectPreset`) or voice (`TypingVoice`) created, moved or deleted in the project is added to or removed from its list on import. If an entry is removed from the list by hand, it is added back on the next import. Without the asset, presets and voices are not registered and a warning is logged to the console.

## EffectText component

| Field | What it does |
|---|---|
| **Source Mode** | `Plain` (the component's text field, `Plain Text`) or `Localized` (`LocalizedString`, only with `com.unity.localization`). |
| **Characters Per Second** | Base typewriter speed. With 0 or less, the one from Settings is used (40 by default). |
| **Time Mode** | `Default` (the one from Settings), `Scaled` or `Unscaled`. |
| **Show On Enable** | Starts typing when the component is enabled. |
| **Appear Preset / Disappear Preset** | The component's default effects. Empty uses the ones from Settings; if there are none there either, letters appear and disappear without animation. |
| **Hide Mode / Hide Order / Hide Character Delay** | Disappearing goes letter by letter (from start to end or the other way round, with a delay between letters) or all at once. |
| **Default Voice** | Typing voice active until a `<voice>` tag changes it. |
| **Events** | Text event table (see below). |

### API

| Member | Description |
|---|---|
| `SetText(string, bool show = true)` | Parses and loads a text. Starts typing it unless `show` is `false`. Does not clear the event queue. |
| `Show()` | Starts typing the current text from the beginning. If called during disappearing, it interrupts it without raising `Hidden`. |
| `Skip()` | Completes the text up to the next `<waitinput>` or to the end. Ignores pauses, applies voice changes without sound and runs the skipped events in order if their entry allows it. |
| `Continue()` | Continues after a `<waitinput>`. If it is not waiting, it does nothing. |
| `Hide()` | Starts disappearing with an effect. If called while typing, the letters already visible disappear. If the text is already hidden, it does nothing and does not raise `Hidden`. |
| `HideImmediate()` | Hides instantly. |
| `DefaultVoice` | Default voice, also assignable from code. |
| `SetEventProvider(ITextEventProvider)` | Replaces the component's event table with another source. `null` goes back to its own table. |
| `TimeMode` | Time used by `Update` (`Default`, `Scaled` or `Unscaled`). Can be changed at any time. |
| `Pause()` / `Resume()` / `IsPaused` | While paused nothing advances: not typing, not text pauses, not effects, not disappearing. The component is not disabled and the event queue is not paused. |
| `SetEventContext(GameObject)` | Object that text event actions receive as `Self`. `null` goes back to the `EffectText` itself. |
| `State` | `Hidden`, `Typing`, `WaitingInput`, `Complete` or `Hiding`. |
| `Text` | Current text, with tags. |
| `RefreshSubstitutions()` | Resolves the substitution tags of the current text again (see below). |
| C# events | `CharacterShown` (`CharacterShownArgs`: index, character, active voice and whether it was shown by `Skip`), `EventReached` (event name), `WaitingInput`, `TypingCompleted`, `Hidden`. |

The component does not read input: the caller decides when to call the methods. Calls made from a listener while the typewriter is advancing are applied when that advance finishes.

## Text tags

Tags use the same `< >` as TextMeshPro. The parser only consumes the ones it recognizes (the reserved ones below and the names of registered presets and voices) and leaves the rest as is for TextMeshPro, so `<color>`, `<b>`, `<sprite>`, `<link>` and the rest keep working. To write a literal `<` that matches a tag, use `<noparse>…</noparse>`.

**Point tags** (not closed):

| Tag | Effect |
|---|---|
| `<pause=s>` | Stops the typewriter for `s` seconds. |
| `<speed=x>` | Multiplies the base speed by `x` from that point. `<speed=1>` goes back to the base speed. |
| `<waitinput>` | Stops the typewriter until `Continue()` is called. |
| `<event=name>` | Fires the event `name` when that point is reached. |
| `<voice=name>` | Changes the typing voice from that point. |

**Range tags:**

| Tag | Effect |
|---|---|
| `<instant>…</>` | The block appears whole at once (its letters apply their appear effect at the same time). |
| `<preset>…</>` | Applies the preset to that span. Several presets can overlap. |
| `<preset param=value param2=value>…</>` | Same, overriding preset parameters only in that span. |

**Closing range tags:** `</>` closes the last open range tag of this package (it does not close TextMeshPro tags); `</name>` closes the last open one with that name and also those opened after it; `</>` also closes `<instant>`; an unclosed range tag extends to the end of the text.

**Reserved names:** `pause`, `speed`, `waitinput`, `event`, `voice`, `instant` and TextMeshPro tags. A preset or voice with a reserved or repeated name, or with invalid characters (only letters, digits, `_` and `-`), is not registered and a warning is shown in Settings. Names are case-insensitive.

### Substitution tags

Other packages or the project itself can register point tags `<name=argument>` that the parser replaces with TextMeshPro markup. Implement `ITextSubstitution` and register it with `TextSubstitutions.Register`:

| Member | Description |
|---|---|
| `ITextSubstitution.TagName` | Tag name, case-insensitive. |
| `ITextSubstitution.TryResolve(argument, out markup)` | Returns the markup that takes the tag's place. If it returns `false`, the tag is removed and a warning is logged. |
| `ITextSubstitution.Validate(argument, out message)` | Editor check. If it returns `false`, the message is shown as a warning in validation. |
| `TextSubstitutions.Register` / `Unregister` | Adds or removes a substitution. A reserved or invalid name is not registered and a warning is logged; if it matches a preset, a warning is logged and the substitution takes priority. |
| `TextSubstitutions.TryGet(name, out substitution)` | Looks up a registered substitution. |
| `TextSubstitutions.NotifyChanged(name)` / `Changed` | Signals that the markup of that tag may have changed. |

- Substitution tags are not closed and are left untouched inside `<noparse>`.
- `ParsedText.SubstitutionTags` lists the substitution tags a text contains.
- Each active `EffectText` listens to `TextSubstitutions.Changed` and calls `RefreshSubstitutions()` when its text contains that tag.
- `RefreshSubstitutions()` parses the text again. If the number of letters and commands does not change, it applies the new text without losing the visible letters, the state, the pending commands, the events already fired or the effects' time. If it changes, it logs a warning and loads the text again with the same rules as a language change.

**Parameter values:** they are assigned to the effect's serialized field with the same name (case-insensitive). Supported: `float`, `int`, `bool`, enums by name, colors in HTML format (`#rrggbb`, `red`…) and comma-separated vectors. An unknown parameter or one with an invalid value generates a warning and is ignored.

## Effect types and presets

Each `TextEffect` declares its type:

| Type | When it runs |
|---|---|
| **Appear** | For a duration from when the letter becomes visible (progress from 0 to 1 with a PrimeTween `Ease`). |
| **Continuous** | Endlessly, while the letter is visible. |
| **One-shot** | Once, for a duration, when the first letter of its span appears. Affects the whole span at once. |
| **Disappear** | During `Hide()`. |

Appear and disappear presets also work as range tags: they replace the default effect in that span.

Included presets (they can be duplicated and edited, or new ones created with **Create > HarryTools > Text Effects > Effect Preset**):

| Preset | Type | Effect parameters |
|---|---|---|
| `fade` | Appear | `duration`, `ease`, `direction` |
| `scale` | Appear | `duration`, `ease`, `from`, `direction` |
| `slide` | Appear | `duration`, `ease`, `offset`, `direction` |
| `fadeout` | Disappear | `duration`, `ease`, `direction` |
| `shake` | Continuous | `amplitude`, `frequency` |
| `wave` | Continuous | `amplitude`, `frequency`, `wavelength` |
| `pulse` | Continuous | `min`, `frequency` (alpha pulse) |
| `colorpulse` | Continuous | `color`, `frequency` |
| `shakeonce` | One-shot | `duration`, `ease`, `amplitude` |
| `punch` | One-shot | `duration`, `ease`, `strength` |

The parameters that can be written in a tag are the serialized fields of the effect the preset contains; they are visible in its inspector.

### Custom effects

Inherit from `TextEffect` (a `[Serializable]` class), override the `Kind` property to declare its type and the `Apply(ref CharacterState, in EffectTime)` method, and declare the parameters as serialized fields. The effect appears in the preset's type selector just like the package's own, and its fields can be overridden from tags.

`CharacterState` gives access to the letter's four corners and colors (`BottomLeft`, `TopLeft`, `TopRight`, `BottomRight`, `ColorBL`…), its index and that of its span, and provides helpers (`Translate`, `ScaleAroundCenter`, `RotateAroundCenter`, `MultiplyAlpha`, `LerpColor`). `EffectTime` gives `Elapsed`, `Progress` (0 to 1 without easing; continuous effects receive 0 and use `GlobalTime`) and `GlobalTime`. `Apply` is called every frame for each affected letter: it must not allocate memory. The base class provides `duration` and `ease` (`Eased(t)`).

## Typing voice

`TypingVoice` (**Create > HarryTools > Text Effects > Typing Voice**) defines:

- **Tag Name**: name for `<voice=name>`.
- **Every N Characters**: plays every N characters that can make a sound.
- **Skip Whitespace / Skip Punctuation**: which characters make no sound.
- **Pitch Range**: random pitch multiplier (minimum and maximum).
- **Sound**: sound from the `audio` catalog (only with `com.harryb97.tools.audio`). On a 3D `TextMeshPro` it plays at the component's position; on UGUI, without a position.

The component uses its **Default Voice** until `<voice=name>` changes it; the change lasts until the end of the text or until the next `<voice>` tag. Showing the text with `Skip` does not play the skipped characters. Without `audio`, the `CharacterShown` event reports the active voice so the sound can be played some other way.

## Events and action queue

The component's **Events** table holds `{ name, ActionList, run when skipped }` entries. When `<event=name>` is reached:

1. The C# event `EventReached` is raised at that moment.
2. If there is an entry with that name (case-insensitive), its `ActionList` enters the component's **action queue**: each list waits for the previous one to finish. The typewriter does not wait for the queue.
3. With `Skip`, skipped events enter the queue in order, except those whose entries have *Run When Skipped* disabled.

`SetText` and `Hide` do not clear the queue; disabling or destroying the component cancels it. An `<event>` without an entry only fires the C# event, and validation warns about it.

An event source other than the table can be set from code with `SetEventProvider(ITextEventProvider)`.

### Actions

For the `actions` package, with an `EffectText` as the target (**Text Effects** dropdown):

| Action | Description |
|---|---|
| **Show Text** | Calls `Show()`. With *Wait Until Complete* it waits until typing finishes, including `<waitinput>` waits. |
| **Hide Text** | Calls `Hide()`. With *Wait Until Hidden* it waits until the text is hidden; the wait also ends if the text was already hidden or if `Show()` interrupts the disappearing. |
| **Skip Text** | Calls `Skip()`. |
| **Continue Text** | Calls `Continue()`. |

## Localization

With `com.unity.localization` installed, the component accepts a `LocalizedString` (*Localized* mode), edited with Unity's drawer. Rules when the language changes at runtime:

- If the text was being typed (or waiting for `<waitinput>`), it starts again with the new text, but events already fired (by position: the n-th `<event>`) are not repeated.
- If it was complete, it is shown complete without the typewriter.
- If it was hiding, it stays hidden with the new text.

`SetText(string)` is still available to feed the text from outside. Localization is optional: only `com.unity.localization` is used and the HarryTools `localization` package is not needed.

## Validation

In the component's inspector, always visible and updated while editing:

- Malformed range tag, `</>` with nothing open, nonexistent parameter or one with an invalid value.
- Unknown voice (`<voice=name>`): always an error.
- Substitution tag with an argument its `Validate` rejects: warning with the substitution's message.
- Unknown preset: only detected when the tag looks like one of ours, that is, it has parameters (`x=y`) or is closed with `</>` or `</name>`; an unknown tag without parameters or closing is left to TextMeshPro without a warning.
- `<event>` without an entry in the component's table.
- Across languages (*Localized* mode): compared with the project's base language, each translation must have the same `<event>` and `<waitinput>` tags (same number and names), and it is an **error** if not. Missing or extra pauses or presets are a **warning**.

The checks are available from code in the public `TextValidator` class (editor assembly): `ValidateText` validates a text and `ValidateLocales` compares the texts of several languages.

The **Tools > HarryTools > Text Effects > Validate String Tables** menu validates all String Table Collections in the project (syntax, presets, voices and parity across languages) and writes the result to the console. It does not check event names against any table, because they depend on who uses the string. Requires `com.unity.localization`.

## Editor preview

In the `EffectText` inspector, in edit mode and with the object active: a language selector (with `LocalizedString`) and **Play**, **Skip**, **Continue**, **Hide**, **Restart** and **Stop** buttons. The text is shown in the Scene and Game views with its effects, pauses and disappearing. Events are listed in the inspector as they happen, without running their actions, and there is no sound. On stop or deselect, the TMP returns to its state and the scene and prefab are not modified.

## Performance

- The text is parsed and the buffers prepared only when the text changes; that is where memory is allocated.
- Per frame there are no allocations while the text is typed, animated or hidden; frames that run event actions or play a voice may allocate memory (that of the actions and of the audio package).
- Effects are computed in a single loop over the visible letters, with no per-letter tweens: PrimeTween's `Ease` is evaluated as a function.
- A complete text without continuous effects stops touching the mesh.

## Notes

- The static state is compatible with Enter Play Mode without domain reload.
