# HarryTools Text Effects

Makes your TextMeshPro texts appear letter by letter, with effects that you write inside the text itself:

```text
Be careful...<pause=0.5> the bridge is <shake>about to fall</>!
```

- Letters that appear one by one, with pauses and changes of speed.
- Words that shake, wave or change color.
- A typing sound for each letter.
- Things that happen when the text reaches a word.

> **Beta:** the API may still change before 1.0.0.

## How it works

You add one component, **EffectText**, to any TextMeshPro text. It shows the text little by little and applies the effects.

The effects are **tags**, like the ones of TextMeshPro: `<shake>` opens the effect and `</>` closes it. The tags of TextMeshPro (`<color>`, `<b>`, `<sprite>`...) still work and can be mixed with these.

From your scripts you only say when to show a text, when to complete it at once and when to hide it.

**What the package does not include:** the dialogue box, the input and the typing sounds. For complete conversations with characters and choices there is another package, HarryTools Dialogue, that uses this one.

## Installation

You need Unity 6000.0 or later. There are two steps, in this order.

### 1. Install PrimeTween

[PrimeTween](https://github.com/KyryloKuzyk/PrimeTween) is a free animation library, and this package uses its easing curves. You need version 1.5.0 or later. If your project already has it, go to step 2.

Choose one of the two ways:

**From the Package Manager**

1. Open **Edit > Project Settings > Package Manager** and add a **Scoped Registry** with these values:

   | Field | Value |
   |---|---|
   | Name | `npm` |
   | URL | `https://registry.npmjs.org` |
   | Scope(s) | `com.kyrylokuzyk` |

2. Press **Save**.
3. Open **Window > Package Manager**, press **+ > Install package by name** and write `com.kyrylokuzyk.primetween` in the name and `1.5.3` in the version.

**From the Asset Store**

1. Get [PrimeTween](https://assetstore.unity.com/packages/slug/252960) and import it into the project.
2. Select the file `Assets/Plugins/PrimeTween/PrimeTweenInstaller` and press **Install** in the inspector. Importing it is not enough: without this button it is not installed.

### 2. Install Text Effects

With the [OpenUPM CLI](https://openupm.com/docs/getting-started-cli.html), from your project folder:

```sh
openupm add com.harryb97.tools.texteffects@1.0.0-beta.4
```

This also installs the other packages it depends on. If it says that `com.kyrylokuzyk.primetween` is an unresolved dependency, step 1 is missing. To install it by git URL instead, see the [reference](REFERENCE.md#installing-by-git-url).

If your scripts are inside an assembly definition, add `HarryTools.TextEffects` to its references.

## Getting started

At the end of these steps you will have a text that types itself when you press Play, without code.

### 1. Create the settings

Open **Project Settings > HarryTools > Text Effects** once. Opening the page creates the settings file, with the effects included in the package. Do not move it out of its `Resources` folder.

### 2. Prepare a text

1. Create a text: **GameObject > UI > Text - TextMeshPro**.
2. Add the **EffectText** component to it.
3. Write this in the **Plain Text** field of EffectText, not in the one of TextMeshPro:

   ```text
   Hello!<pause=0.5> This word <wave>moves</> and this one <shake>shakes</>.
   ```

### 3. Try it

Press **Play** in the preview of the component, without starting the game. Or start the game: the text is typed when the object is enabled.

## What you can write in the text

### Effects

They are written around the words: `<wave>text</>`.

| Tag | What it does |
|---|---|
| `<shake>` | The letters shake. |
| `<wave>` | The letters go up and down. |
| `<pulse>` | The letters become more and less transparent. |
| `<colorpulse>` | The color changes back and forth. |
| `<shakeonce>` | Shakes once, when it appears. |
| `<punch>` | Grows once, when it appears. |
| `<fade>`, `<scale>`, `<slide>` | How the letters appear: from transparent, from small, or from one side. |

You can put one inside another: `<wave><color=red>text</color></>`.

To change an effect only in one place, write its values in the tag: `<wave amplitude=0.3 frequency=4>text</>`. The names are the fields of the effect; the [reference](REFERENCE.md#effect-types-and-presets) has the list.

### Rhythm

They are written alone, at the point where they happen. They are not closed.

| Tag | What it does |
|---|---|
| `<pause=0.5>` | Waits half a second. |
| `<speed=2>` | Types twice as fast from here. `<speed=1>` goes back to normal. |
| `<waitinput>` | Stops until the player presses the button to continue. |
| `<instant>text</>` | This part appears at once. This one is closed. |

If you write a tag wrong, the inspector of EffectText tells you.

## Show texts from a script

This is a message box with several lines. The "Next" button completes the line if it is still being typed, and shows the next one if it is complete.

Before adding it, deactivate **Show On Enable** in the EffectText: now the script decides when it starts.

```csharp
// MessageBox.cs
using HarryTools.TextEffects;
using UnityEngine;

public class MessageBox : MonoBehaviour {
    [SerializeField] private EffectText m_text;
    [SerializeField, TextArea] private string[] m_lines;

    private int m_index;

    private void Start() {
        m_text.SetText(m_lines[0]);   // loads the line and starts typing it
    }

    // Connect it to the "Next" button
    public void Next() {
        switch (m_text.State) {
            case EffectTextState.Typing:
                m_text.Skip();        // shows the rest at once
                break;
            case EffectTextState.WaitingInput:
                m_text.Continue();    // the text has a <waitinput>: goes on typing
                break;
            case EffectTextState.Complete:
                ShowNextLine();
                break;
        }
    }

    private void ShowNextLine() {
        m_index++;

        if (m_index < m_lines.Length) {
            m_text.SetText(m_lines[m_index]);
        } else {
            m_text.Hide();            // the letters disappear with an effect
        }
    }
}
```

`State` says what the text is doing: `Hidden`, `Typing`, `WaitingInput`, `Complete` or `Hiding`.

### Know when it ends

EffectText has events for this. Here a "Close" button appears when the text is complete, and the panel closes when the letters have disappeared:

```csharp
// Notice.cs
using HarryTools.TextEffects;
using UnityEngine;

public class Notice : MonoBehaviour {
    [SerializeField] private EffectText m_text;
    [SerializeField] private GameObject m_panel;
    [SerializeField] private GameObject m_closeButton;

    private void OnEnable() {
        m_text.TypingCompleted += ShowCloseButton;
        m_text.Hidden += ClosePanel;
    }

    private void OnDisable() {
        m_text.TypingCompleted -= ShowCloseButton;
        m_text.Hidden -= ClosePanel;
    }

    // Call it from the script that wants to show something
    public void Open(string _message) {
        m_closeButton.SetActive(false);
        m_panel.SetActive(true);
        m_text.SetText(_message);
    }

    // Connect it to the "Close" button
    public void Close() {
        m_text.Hide();
    }

    private void ShowCloseButton() {
        m_closeButton.SetActive(true);
    }

    private void ClosePanel() {
        m_panel.SetActive(false);
    }
}
```

The panel has to be a different object from the one with the script.

## Do something at a point of the text

For example, play an animation when the text reaches a word. You do not need code:

1. Write `<event=door>` at that point of the text. `door` is a name that you invent.
2. In the EffectText, add an entry to **Events** with the same name: `door`.
3. In **Actions** of that entry, choose what happens. **Invoke Unity Event** calls any public method, like the **On Click** of a button. There are others to activate objects, play animations or wait.

The name is only used to join the tag with its entry. If they do not match, the inspector warns you.

If the player skips the text, the events that were left still run. To avoid it, deactivate **Run When Skipped** in the entry.

## Typing sound

You need the HarryTools Audio package.

1. Create a voice with **Create > HarryTools > Text Effects > Typing Voice**.
2. In **Sound**, choose a short sound. **Every N Characters** says how often it plays: with 2, one letter yes and one letter no.
3. Assign the voice to **Default Voice** in the EffectText.

To change the voice in the middle of a text, write a name in the **Tag Name** of the other voice, for example `robot`, and use `<voice=robot>`.

## Change how things look

| To change | Do this |
|---|---|
| The speed of a text | **Characters Per Second** in the EffectText. With 0, it uses the one in Project Settings. |
| How the letters appear and disappear | **Appear Preset** and **Disappear Preset** in the EffectText. Empty uses the ones in Project Settings. |
| Texts that keep going with the game paused | **Time Mode** to `Unscaled`. |
| An effect, in the whole game | Create your own preset, as explained below. |

### Create your own effect

You do not need code. An effect is a file called **Effect Preset**:

1. Create it with **Create > HarryTools > Text Effects > Effect Preset**.
2. In **Tag Name**, write the name that you will use in the texts, for example `scared`.
3. In **Effect**, choose a type and change its values.

Now you can write `<scared>text</>` in any text.

## Texts in several languages

If the project has Unity Localization, change **Source Mode** to `Localized` and choose the entry of your table. The tags are written in the text of each language.

**Tools > HarryTools > Text Effects > Validate String Tables** checks that no translation has lost a tag.

## What you will use most

| Member | What it does |
|---|---|
| `SetText(text)` | Changes the text and starts typing it. |
| `Show()` | Types the current text from the beginning. |
| `Skip()` | Completes the text at once, or up to the next `<waitinput>`. |
| `Continue()` | Goes on after a `<waitinput>`. |
| `Hide()` | Hides the text with its effect. `HideImmediate()` hides it without it. |
| `Pause()` / `Resume()` | Stops and continues everything. |
| `State` | What the text is doing. |
| `TypingCompleted` | Event: the text is complete. |
| `WaitingInput` | Event: it has reached a `<waitinput>`. |
| `Hidden` | Event: the text has disappeared. |

## If something does not work

**`No TextEffectsSettings asset found` in the console.** Open **Project Settings > HarryTools > Text Effects** once, outside Play mode.

**The errors mention `PrimeTween`.** It is not installed, or its version is older than 1.5.0. See [step 1 of the installation](#1-install-primetween).

**The tags appear as text.** The text was written in TextMeshPro instead of in the EffectText, or the name of the effect does not exist.

**The text starts on its own, or starts twice.** Deactivate **Show On Enable** if a script shows it.

**The text does not advance with the game paused.** Change **Time Mode** to `Unscaled`.

**The text stops in the middle.** It has a `<waitinput>`: call `Continue()`.

## More

The [reference](REFERENCE.md) has every detail: the exact rules of the tags, the values of each effect, how to write new effects in C#, your own tags, the actions for the Actions package and the validation.
