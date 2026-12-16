# HarryTools Dialogue

Conversations with characters, written in a window with boxes and arrows.

- Lines that type themselves, with effects, pauses and the voice of each character.
- Questions with answers, and paths that change depending on what the player did before.
- The game remembers which answers were chosen.
- All the texts are ready to be translated.

> **Beta:** the API may still change before 1.0.0.

## How it works

There are three parts:

1. **The dialogue:** a file where you write the conversation. It is a drawing of boxes (**nodes**) joined by arrows: a line, another line, a question, an answer that goes one way and another that goes another way.
2. **The interface:** the box where the text appears and the buttons of the answers. You draw them in your canvas as you like, and add the components of the package so it knows where to write.
3. **The launcher:** a component that starts a dialogue, for example when the player talks to a character.

When a dialogue starts, the package goes from node to node, writes each line in your box and creates a button for each answer.

**What the package does not include:** a ready-made interface, and the input. You tell it when the player presses the button to continue, with a very short script.

## Installation

You need Unity 6000.0 or later. There are two steps, in this order.

### 1. Install PrimeTween

[PrimeTween](https://github.com/KyryloKuzyk/PrimeTween) is a free animation library that the text effects use. You need version 1.5.0 or later. If your project already has it, go to step 2.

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

### 2. Install Dialogue

With the [OpenUPM CLI](https://openupm.com/docs/getting-started-cli.html), from your project folder:

```sh
openupm add com.harryb97.tools.dialogue@1.0.0-beta.4
```

This also installs Unity Localization, HarryTools Text Effects and the other packages it depends on. If it says that `com.kyrylokuzyk.primetween` is an unresolved dependency, step 1 is missing. To install it by git URL instead, see the [reference](REFERENCE.md#installing-by-git-url).

If your scripts are inside an assembly definition, add `HarryTools.Dialogue` to its references.

## Getting started

At the end of these steps you will have a conversation with a question, in your own dialogue box.

### 1. Prepare the project

This is done once.

1. **The language.** Open **Project Settings > Localization**, press **Create** and save the file. Then press **Locale Generator** and add the language you write in. The texts are saved by language, so at least one is needed, even if you are not going to translate the game.
2. **The text effects.** Open **Project Settings > HarryTools > Text Effects** once. Opening the page creates its settings.
3. **The dialogues.** Open **Project Settings > HarryTools > Dialogue** once. It creates its settings too.

### 2. Write the dialogue

1. Create a character with **Create > HarryTools > Dialogue > Character** and write its **Name**.
2. Create a dialogue with **Create > HarryTools > Dialogue > Dialogue** and double-click it. The window has one node: **Start**.
3. Drag from the output of **Start** to an empty place, release, and choose **Line**. Select it and, in the panel on the side, choose the **Character** and write the **Text**.
4. Drag from the output of the line and choose **Choice**. In the panel, press **Add Option** twice and write the **Text** of each one.
5. Drag from each answer and create the **Line** that follows it.

An output without an arrow ends the conversation. There is no save button: everything is saved as you write.

### 3. Draw the interface

Start from a scene with a canvas and its EventSystem.

**The box of the lines**

1. Create a panel with the look of your dialogue box. Put two TextMeshPro texts inside: one for the name and one for the line.
2. Add **EffectText** to the text of the line, and deactivate its **Show On Enable**.
3. Add **Line View** to the panel. In **Text**, drag the text of the line. In **Speaker Name**, the text of the name.
4. Drag the panel to the Project window to make it a prefab, and delete it from the scene. The package creates it when it is needed.

**The answers**

1. Create an empty object in the canvas with a **Vertical Layout Group**. The buttons will appear here.
2. Put a TextMeshPro button inside, with the look of your answers. It is only a model: the package hides it and makes a copy for each answer.
3. Add **Choice View** to the parent object and drag the button to **Option Prefab**.
4. Deactivate the parent object. The package activates it when there is a question.

**Join everything**

1. Create another empty object in the canvas, where the dialogue box has to appear, and add **Line Container** to it.
2. Activate **Is Main**.
3. In **Advance**, choose `Input`, so the lines wait for the player.
4. In **Line Prefab**, drag the prefab of the box. In **Choice View**, the object of the answers.

### 4. The button to continue

```csharp
// DialogueInput.cs
using HarryTools.Dialogue;
using UnityEngine;
using UnityEngine.InputSystem;

public class DialogueInput : MonoBehaviour {
    [SerializeField] private InputActionReference m_continue;

    private void OnEnable() {
        m_continue.action.Enable();
    }

    private void Update() {
        if (m_continue.action.WasPressedThisFrame()) {
            Dialogue.Main?.Advance();
        }
    }
}
```

Add it to any object of the scene and choose an action, for example `UI/Submit`, that new projects already have.

`Dialogue.Main` is the conversation that is running, or `null` if there is none. `Advance()` does what the player expects: if the line is being typed, it completes it; if it is complete, it goes to the next one. While there is a question, it does nothing.

### 5. Start it

1. Add a **Dialogue Launcher** to an object and choose your dialogue.
2. In **Launch On**, choose `Start`, only to try it.
3. Press Play.

## Start a conversation when the player talks to someone

Leave **Launch On** in `Manual` and call the launcher from the script of the character:

```csharp
// Npc.cs
using HarryTools.Dialogue;
using UnityEngine;

public class Npc : MonoBehaviour {
    [SerializeField] private DialogueLauncher m_launcher;

    // Call it when the player interacts with the character
    public void Talk() {
        if (Dialogue.Main != null) return;   // there is already a conversation

        m_launcher.Launch();
    }
}
```

### Stop the player while there is a conversation

`Dialogue.Started` and `Dialogue.Ended` are raised with every conversation of the game, so one script is enough for all:

```csharp
// PlayerBlocker.cs
using HarryTools.Dialogue;
using UnityEngine;

public class PlayerBlocker : MonoBehaviour {
    [SerializeField] private MonoBehaviour m_movement;   // the script that moves your player

    private void OnEnable() {
        Dialogue.Started += Block;
        Dialogue.Ended += Unblock;
    }

    private void OnDisable() {
        Dialogue.Started -= Block;
        Dialogue.Ended -= Unblock;
    }

    private void Block(DialogueRun _run) {
        if (_run.IsMain) {
            m_movement.enabled = false;
        }
    }

    private void Unblock(DialogueRun _run, EndReason _reason) {
        if (_run.IsMain) {
            m_movement.enabled = true;
        }
    }
}
```

`IsMain` is `false` in the background conversations, that are explained [below](#background-conversations).

### Do something when one conversation ends

`Launch()` returns the conversation that has started, a `DialogueRun`. Use its own event:

```csharp
// Guard.cs
using HarryTools.Dialogue;
using UnityEngine;

public class Guard : MonoBehaviour {
    [SerializeField] private DialogueLauncher m_launcher;
    [SerializeField] private GameObject m_door;

    public void Talk() {
        if (Dialogue.Main != null) return;

        DialogueRun _run = m_launcher.Launch();
        if (_run != null) {
            _run.Ended += OpenDoor;
        }
    }

    private void OpenDoor(DialogueRun _run, EndReason _reason) {
        m_door.SetActive(false);
    }
}
```

### Skip a conversation

```csharp
// SkipButton.cs
using HarryTools.Dialogue;
using UnityEngine;

public class SkipButton : MonoBehaviour {
    // Connect it to the "Skip" button
    public void Skip() {
        Dialogue.Main?.Skip();
    }
}
```

It goes to the next question, or to the end. What the skipped nodes had to do is still done. To forbid it in one dialogue, deactivate **Allow Skip**: it is in the side panel when no node is selected.

## Answers

These options are in each answer, in the side panel:

| Field | What it is for |
|---|---|
| **After Chosen** | What happens with the answer when it has already been chosen: nothing, it looks faded (`Mark Seen`), it is locked (`Disable`) or it disappears (`Hide`). Good for questions that the player can ask one by one. |
| **Visible Conditions** | If they are not met, the answer does not appear. |
| **Available Conditions** | If they are not met, it appears locked. In **Locked Reason** you can write why. |
| **On Chosen** | What happens when it is chosen. |

For an answer with a time limit, activate **Use Timer** in the node. To show the time, assign an image of type `Filled` to **Timer Fill** in the Choice View.

The answers can be chosen with the mouse, the keyboard and a gamepad.

## Conversations that change

The **Branch** node chooses a path on its own. Each **case** has conditions: the first one that is met is followed, and if none is, **Otherwise**.

These are the most useful conditions:

| Condition | When it is met |
|---|---|
| **Dialogue > Play Count** | The conversation has been started a number of times. For a character that says something different the second time. |
| **Dialogue > Choice Was Chosen** | The player chose an answer, in this conversation or in another one. |
| **Flags > Flag Is Set** | Something happened in the game. |

### Change the game from a conversation

A **flag** is a yes or no that the whole game can read, for example "the player accepted the mission". It is the simplest way for a conversation to change something outside.

1. Create the flag in **Window > HarryTools > Flags**.
2. In **On Chosen** of an answer, add the action **Flags > Set Flag** and choose it. If it does not depend on an answer, use an **Actions** node.
3. Read it from your scripts:

```csharp
// MissionMarker.cs
using HarryTools.Flags;
using UnityEngine;

public class MissionMarker : MonoBehaviour {
    [SerializeField] private FlagRef m_missionAccepted;   // choose the flag in the inspector
    [SerializeField] private GameObject m_marker;

    private void OnEnable() {
        m_missionAccepted.Subscribe(Refresh);
        m_marker.SetActive(m_missionAccepted.IsSet);
    }

    private void OnDisable() {
        m_missionAccepted.Unsubscribe(Refresh);
    }

    private void Refresh(FlagChange _change) {
        m_marker.SetActive(m_missionAccepted.IsSet);
    }
}
```

If your scripts are inside an assembly definition, add `HarryTools.Flags` to its references.

## Make the text more alive

The texts accept the tags of HarryTools Text Effects:

```text
Wait...<pause=0.5> did you hear <shake>that</>?
```

The most used are `<pause=0.5>`, `<speed=2>`, `<shake>`, `<wave>` and `<waitinput>`. The complete list is in the guide of that package.

For the voice of a character, create a **Typing Voice** (Create > HarryTools > Text Effects) and assign it to the character. You need the HarryTools Audio package for the sound.

## Background conversations

Characters that talk between them while the player walks by. They do not stop the game, they can be several at the same time, and they cannot have questions.

1. In the **Dialogue Launcher**, deactivate **Is Main**.
2. Add a **Dialogue Actor** to each character of the scene, and choose who it is.
3. Put a **Line Container** over each character, for example a speech bubble in a world space canvas. Leave **Is Main** deactivated and choose `Auto` in **Advance**, so the lines pass by themselves.
4. Assign that container to the **Container** field of the Dialogue Actor.

## Save the game

The package remembers how many times each conversation was started and which answers were chosen, but only while the game is open. To keep it, put it in your own save file:

```csharp
// SaveGame.cs
using System;
using System.IO;
using HarryTools.Dialogue;
using UnityEngine;

public class SaveGame : MonoBehaviour {
    [Serializable]
    private class SaveData {
        public int coins;                          // your own data
        public DialogueMemorySnapshot dialogues;   // what the dialogues remember
    }

    private string FilePath => Path.Combine(Application.persistentDataPath, "save.json");

    public void Save() {
        SaveData _data = new SaveData();
        _data.dialogues = DialogueMemory.Capture();
        File.WriteAllText(FilePath, JsonUtility.ToJson(_data));
    }

    public void Load() {
        if (!File.Exists(FilePath)) return;

        SaveData _data = JsonUtility.FromJson<SaveData>(File.ReadAllText(FilePath));
        DialogueMemory.Restore(_data.dialogues);
    }
}
```

For a new game, call `DialogueMemory.ResetAll()`. The flags are saved apart: see the HarryTools Flags package.

## Translate the dialogues

Add the other languages in **Project Settings > Localization**. Each text of the side panel then has a **Translations** section, with a field for each language. If you change the original later, the translations are marked as outdated.

To work with translators you can send all the texts to a Google sheet and bring them back. See the [steps](REFERENCE.md#google-sheets).

## What you will use most

| Member | What it does |
|---|---|
| `launcher.Launch()` | Starts the dialogue of the launcher. |
| `Dialogue.Start(dialogue)` | Starts a dialogue without a launcher, from a `DialogueAsset` field. |
| `Dialogue.Main` | The conversation that is running, or `null`. |
| `Dialogue.Main?.Advance()` | The player pressed the button to continue. |
| `Dialogue.Main?.Skip()` | Goes to the next question or to the end. |
| `Dialogue.Main?.Stop()` | Ends it now. |
| `Dialogue.Main?.Pause()` / `Resume()` | Stops and continues it. |
| `Dialogue.Started`, `Dialogue.Ended` | Events: any conversation starts or ends. |
| `DialogueMemory.Capture()` / `Restore(data)` | Saves and loads what was chosen. |

## If something does not work

**The dialogue starts but nothing is seen.** The scene needs an active **Line Container** with **Is Main** activated and a **Line Prefab**. The console says which of the two is missing.

**The box appears without text.** Check the **Text** field of the Line View. If it is assigned, look for the line in the dialogue: the list at the bottom of the window shows the texts that are missing.

**The box says `No translation found`.** The game is running in a language that the dialogue is not translated to. Unity starts the game in the language of your computer if the project has it. To try another one, use the language menu in the corner of the Game view, or write the translation.

**I cannot write the text in the side panel.** The project has no language. See [step 1](#1-prepare-the-project).

**The lines pass by themselves.** **Advance** is `Both` or `Auto` in the Line Container. Choose `Input`.

**The question appears without buttons.** Check **Choice View** in the Line Container and **Option Prefab** in the Choice View.

**The button does not continue.** Check that the action of `DialogueInput` is assigned, and that there is no other object blocking the input.

**The dialogue does not start.** If another conversation is running, the console says which one. Only one main conversation can run at a time.

**The errors mention `PrimeTween`.** It is not installed, or its version is older than 1.5.0. See [step 1 of the installation](#1-install-primetween).

**The conversation does not stop with `Time.timeScale` at 0.** It is the default, so a conversation can pause the game. Change **Default Time** to `Scaled` in Project Settings, or call `Dialogue.PauseAll()`.

## More

The [reference](REFERENCE.md) has every detail: all the nodes, the shortcuts of the window, several lines on screen at the same time, how to make your own views in C#, the history of what was said, the actions and conditions, and the sync with Google Sheets.
