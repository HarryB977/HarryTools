# HarryTools Dialogue

Dialogues with choices, branches, persistent memory and configurable presentation on top of UGUI.

- Dialogues as assets (`DialogueAsset`) with start, line, choice, branch, actions, jump-to-another-dialogue and end nodes.
- Graph window to write and debug them: text directly on the canvas, colored groups, notes, search, validation warnings and tracking of the active node in Play.
- A static service (`Dialogue`) that runs **main** conversations (one at a time, with choices) and **ambient** ones (no limit).
- Choices with an optional timer, a "no answer" output, tags, visibility and availability conditions, and an "already chosen" state that is saved with the game.
- Shared presentation rules (`LineContainer`): how many lines fit, how long they last and how they advance. The views (`LineView`, `ChoiceView`) are base components that each project configures or inherits from; the package does not include a ready-made interface.
- Text with `texteffects` tags (pauses, effects, events, voices) and text events that run an `ActionList`.
- Skipping a conversation while still running its actions and flag changes.
- Optional history of what was shown and chosen.
- Automatically localized text: each dialogue has its own String Table Collection, with comments for translators, reading order, warnings for missing or outdated translations and optional sync with Google Sheets.

> **Beta:** the API may still change before 1.0.0.

## Installation

1. Install **PrimeTween** before the package. OpenUPM only has 1.3.3 and the dependency requires 1.5.0 or later, so use one of these two ways:
   - From the Asset Store: after importing it, select `Assets/Plugins/PrimeTween/PrimeTweenInstaller.asset` and press **Install**. That adds `"com.kyrylokuzyk.primetween": "file:../Assets/Plugins/PrimeTween/internal/com.kyrylokuzyk.primetween-<version>.tgz"` to `manifest.json`. Just importing the asset is not enough.
   - From the author's npm registry: scope `com.kyrylokuzyk`, URL `https://registry.npmjs.org`. In that case remove `com.kyrylokuzyk` from the OpenUPM registry scopes if the CLI adds it.
2. Install the package from [OpenUPM](https://openupm.com/packages/com.harryb97.tools.dialogue/). The CLI also adds UniTask and the `com.harryb97.*` packages it depends on:

   ```sh
   openupm add com.harryb97.tools.dialogue@1.0.0-beta.2
   ```

To install it from a git URL you also have to add its dependencies, because Unity does not resolve them in that case. UniTask (`com.cysharp.unitask`) is installed from OpenUPM:

```json
"com.harryb97.tools.dialogue": "https://github.com/HarryB977/HarryTools.git?path=/Packages/com.harryb97.tools.dialogue#dialogue/1.0.0-beta.2",
"com.harryb97.tools.texteffects": "https://github.com/HarryB977/HarryTools.git?path=/Packages/com.harryb97.tools.texteffects#texteffects/1.0.0-beta.2",
"com.harryb97.tools.actions": "https://github.com/HarryB977/HarryTools.git?path=/Packages/com.harryb97.tools.actions#actions/2.0.0-beta.1",
"com.harryb97.tools.conditions": "https://github.com/HarryB977/HarryTools.git?path=/Packages/com.harryb97.tools.conditions#conditions/2.0.0-beta.1",
"com.harryb97.tools.flags": "https://github.com/HarryB977/HarryTools.git?path=/Packages/com.harryb97.tools.flags#flags/1.0.0-beta.1",
"com.harryb97.tools.scenerefs": "https://github.com/HarryB977/HarryTools.git?path=/Packages/com.harryb97.tools.scenerefs#scenerefs/1.0.0-beta.1",
"com.harryb97.tools.serializereferences": "https://github.com/HarryB977/HarryTools.git?path=/Packages/com.harryb97.tools.serializereferences#serializereferences/1.0.3",
"com.harryb97.tools.localdata": "https://github.com/HarryB977/HarryTools.git?path=/Packages/com.harryb97.tools.localdata#localdata/2.0.3",
"com.harryb97.tools.logger": "https://github.com/HarryB977/HarryTools.git?path=/Packages/com.harryb97.tools.logger#logger/1.0.3",
"com.harryb97.tools.domainreload": "https://github.com/HarryB977/HarryTools.git?path=/Packages/com.harryb97.tools.domainreload#domainreload/1.0.3",
"com.cysharp.unitask": "2.5.10"
```

Requires Unity 6000.0 or later, `com.unity.ugui` 2.0.0 (TextMeshPro) and `com.unity.localization` 1.5.14, which Unity resolves from its registry.

## Setup

1. Open **Project Settings > HarryTools > Dialogue** (or **Tools > HarryTools > Dialogue > Open Settings**). The first time the page is opened (outside Play) the `DialogueSettings` asset is created in `Assets/HarryTools/Dialogue/Resources/`. This asset goes in git and in the build. Without it the default values are used without warning.
2. Check that the project has **Localization Settings** with at least one locale: dialogue text lives in String Tables.
3. Create characters with **Create > HarryTools > Dialogue > Character** and dialogues with **Create > HarryTools > Dialogue > Dialogue**. A dialogue is edited in the graph window (see below): double-click the asset.
4. Set up at least one main `LineContainer` in the scene with a `LineView` prefab and, if there are choices, a `ChoiceView`.
5. Launch the dialogue from a `DialogueLauncher`, from the **Start Dialogue** action or from code with `Dialogue.Start`.

## Pieces

| Piece | What it is |
|---|---|
| `DialogueAsset` | A dialogue: its nodes, connected by ID, and its settings (own clock, own ambient policy, whether it can be skipped). It always has exactly one start node. |
| `DialogueCharacter` | A character: localized name (`LocalizedString`) and typing voice (`TypingVoice` from `texteffects`). |
| `ChoiceTag` | Logic-free tag assigned to options so the view can give them a look. |
| `DialogueActor` | The character in the scene: which `DialogueCharacter` it is and, optionally, its `LineContainer` for ambient dialogues. It is the `Self` of the actions and events of its lines. |
| `Dialogue` | Static service: starts dialogues, lists the active ones, pauses, resumes or stops all of them and raises the global events. |
| `DialogueRun` | A running conversation: `Advance`, `Skip`, `Pause`, `Resume`, `Stop`, state, current node, open choice and its own events. |
| `DialogueLauncher` | Component that starts a dialogue with its object as the origin. |
| `LineContainer` | Shared line presentation rules and choice view of the main conversation. |
| `LineView` / `ChoiceView` | UGUI base components for a line and for a choice. |
| `DialogueSettings` | Project default values. |
| `DialogueMemory` / `DialogueHistory` | Persistent memory and in-memory history. |

## Nodes

| Node | Content | Outputs |
|---|---|---|
| **Start** | Dialogue entry. Cannot be deleted. | 1 |
| **Line** | Character, text, translator note, script note, delay before and after, actions before / on start / on end (each list with its *Run When Skipped* option), text event table, optional own lifetime and advance. | 1 |
| **Choice** | Options, optional timer and rule when it reaches 0. | One per option + *No Answer* |
| **Branch** | Cases, each with its `ConditionList`. The first one that passes is taken. | One per case + *Otherwise* |
| **Actions** | `ActionList`, whether the dialogue waits for it to finish and whether it runs when skipping. | 1 |
| **Jump** | Another `DialogueAsset`, in *Continue* mode (continues there) or *Call And Return* (enters and returns to this node's output when it finishes). | 1 |
| **End** | Ends the dialogue. | 0 |

An unconnected output ends the dialogue; inside a *Call And Return* jump, it returns to the calling dialogue. Cycles are allowed.

Order of a line: delay before → *Before* actions (the dialogue waits for them) → the line is shown and the *On Start* actions are launched (without waiting for them) → typing with its events → lifetime → *On End* actions (the dialogue waits for them) → delay after.

Nodes are edited in the graph window (see **Graph window**). Node, output and option IDs are managed by the tool and are not shown.

## Graph window

### Opening

- **Double-click** a `DialogueAsset`.
- The **Open Graph** button in the asset's Inspector, which also shows the dialogue settings and a summary (number of nodes and warnings).
- The **Window > HarryTools > Dialogue Graph** menu, and the toolbar asset field to switch dialogue.

The window shows one dialogue at a time. Changes are written to the asset immediately, with Unity undo; there is no save button. Positions, groups and notes travel with the asset and the runtime does not use them. The toolbar has the asset field, **Snap to Grid**, **Mini Map**, the number of warnings and the search. In Play the conversation selector and **Follow** also appear.

### Creating and connecting

- **Space** or right-click on the canvas opens the node type search (**Create Node**).
- Dragging a connection from an output and dropping it on empty space opens the same search: the created node ends up connected to the output.
- An output accepts a single connection; an input accepts several. Cycles are allowed.
- Deleting a node disconnects the outputs that pointed to it. The Start node cannot be deleted or duplicated.
- The *No Answer* output of a choice and *Otherwise* of a branch are always visible.
- **Auto Layout** (right-click) places nodes in levels from left to right. It runs by itself, once, when opening a dialogue whose nodes are all at the origin. That first layout writes the positions to the asset, so the asset ends up modified.
- Double-clicking a Jump node opens the target dialogue.

### Nodes on the canvas

- The canvas has no editable fields: each node shows a read-only summary and everything is edited in the side panel. Lines show the character and up to two lines of their text in the source language; choices, one line per option next to its output. The summary strips text tags and is cut with "…" when it does not fit, so the text never changes the size of the node.
- All content nodes have the same width. Inputs sit on the left edge and outputs on the right, and the option rows of a choice all have the same height.
- Nodes show indicators of what they carry (actions, events, delays, own lifetime and advance, timer, summary of each case, jump target and mode).
- **Start** and **End** are compact nodes: just the title and their connection. Start (green) has one output and End (red) one input. An unconnected output also ends the dialogue.
- Connections that go backwards (the target node is to the left of the source or at the same x, including those from a node to itself) are drawn fainter and thinner. They mean the same as the others and are recalculated when nodes are moved. In Play, a traversed connection is marked the same way even if it goes backwards.

### Side panel

- With a node selected, the header shows the node type with its color and a short ID. Below are collapsible sections, always in the same order; the window remembers during the session which ones are open for each node type.
  - **Line:** *Text* (character, text, translator note and script note), *Translations*, *Timing* (delays before and after, own lifetime and advance), *Actions* (before, on start and on end) and *Text Events*.
  - **Choice:** *Timer* (use timer, seconds and rule when it runs out) and *Options*, with a collapsible block per option titled with its text: text and its translations, lock reason and its translations, default option, state after choosing, tags, visibility and availability conditions, actions on choosing and translator note.
  - **Branch:** one block per case with its conditions. *Otherwise* is taken when no case passes.
  - **Actions** and **Jump:** their fields, without sections. **Start** and **End:** a description.
- The options of a choice and the cases of a branch are added, removed and reordered from the panel; their outputs are rebuilt automatically.
- Text is written in the source language in the panel and saved to the table as you type. Translations are edited in *Translations* (see **Localization**).
- With nothing selected, the panel shows the dialogue settings (clock, ambient policy and allow skip).

### Groups and notes

- **Ctrl+G** (or **Create Group** in the context menu) groups the selected nodes. The group has an editable title and a color (the group's **Color** menu and color picker), and moves with its nodes.
- To take a node out of a group, drag it out while holding **Shift** or use **Remove from Group**. A group left without nodes disappears.
- **Create Note** adds a free-text note with adjustable size.

### Align, copy and search

- With several nodes selected, the context menu offers align and distribute.
- **Copy, paste and duplicate** generate new IDs for nodes, outputs and options. Connections between the copied nodes are kept and those leaving the selection are removed. Texts are copied to new table entries. Paste works across windows and across dialogues through the system clipboard.
- **Ctrl+F** or the toolbar search field searches by line or option text (source language), character, script note and node type. Picking a result centers the view on the node and selects it.

### Validation

The list at the bottom updates when the dialogue is opened and after each change. It only reports: it does not block Play or builds. Clicking an entry selects and centers its node, and nodes with warnings carry a mark with the message as a tooltip. There are two levels:

- **Warnings:** dialogue without Start or with an unconnected Start, nodes unreachable from Start, outputs pointing to a deleted node, missing character or missing Jump target dialogue, line or option without text in the source language, missing table entries, unknown text tags or events without an entry in the line's event table, timer with *ChooseSelected* and no default option, and a choice in a dialogue launched as ambient.
- **Info notes:** unconnected outputs (they end the dialogue). *No Answer* is only flagged when the timer uses that rule.

**Revalidate all** validates every dialogue in the project, searches again for dialogues launched as ambient and shows a summary. That detection only looks at the ambient `DialogueLauncher`s in open scenes and in project prefabs that launch the dialogue directly: it does not follow Jumps, the **Start Dialogue** action or code. For those cases, the runtime writes a warning to the console, once per dialogue and session, when an ambient conversation reaches a choice (which answers itself with the fallback option).

### Debugging in Play

- In Play the window follows the running conversations: the current node is highlighted and the connections traversed in that conversation are marked. When it ends, the marking stays until the next conversation or until exiting Play.
- The toolbar selector lists the active conversations (the main one first) and lets you choose which one to follow. By default the main one is followed. A window with no dialogue open shows the dialogue of the conversation that starts.
- With **Follow** enabled, the view centers itself on the active node and switches to the dialogue the conversation jumps to (and back when returning from a *Call And Return* Jump). It also switches to a main conversation of another dialogue. Moving the view manually turns **Follow** off until it is pressed again.
- In Play the canvas and the side panel, translations included, are read-only: nodes are not created, deleted, connected or moved.
- For custom integrations, `Dialogue.NodeEntered` and `DialogueRun.NodeEntered` report each node a conversation enters. The Start node is reported on the conversation's first update; if it is paused, including the pause applied by the main conversation's ambient policy, it is reported when it resumes.

## Running

`Dialogue.Start(asset, options)` returns a `DialogueRun`, or `null` if it cannot start (null asset, no start node, or there is already a main conversation). The dialogue starts on the next frame, which leaves time to subscribe to the run's events.

`DialogueStartOptions`:

| Option | What it does |
|---|---|
| `IsMain` | Main (default) or ambient. There can only be one main at a time; ambient ones have no limit. |
| `AmbientPolicy` | What running ambient conversations do while this main one lasts. Without a value, each ambient one uses the one from its asset and, if the asset does not override it, the one from Settings. |
| `Time` | Clock of this conversation. Without a value, the asset's or the one from Settings. |
| `Origin` | Object that launched the dialogue. It is the `Target` of the `LogicContext` of all the dialogue's actions and conditions, and the position used to pick actors. |
| `Actors` | Fixed character → `DialogueActor` pairs for this conversation. |

**Actor of each line:** the one assigned in `Actors`; if there is none, the active `DialogueActor` of that character closest to the origin (or the first registered one if there is no origin); if there are none, the line has no actor. The actor's object is the `Self` of the line's actions and events; without an actor, `Self` is empty. Text events get the same context as the line's other actions, whether they run when typed, when skipped or without a view. Branch and choice conditions and the actions of *Actions* nodes are evaluated with an empty `Self`.

**Events:** `Started`, `Ended` (with `EndReason`: `Completed`, `Stopped` or `Skipped`), `NodeEntered` (each node the conversation enters; Start on its first update, or when it resumes if a pause or the main conversation's ambient policy holds it), `LineStarted`, `LineEnded`, `ChoicePresented` and `ChoiceMade` on `Dialogue`, and the same ones (except `Started`) on each `DialogueRun`. `ChoiceMade` is not raised when the *No Answer* output is taken.

**Control:** `DialogueRun.Advance()` is the player input on the current line (see containers). `Dialogue.Main` is the running main conversation, `Dialogue.Active` all of them (a copy: they can be stopped while iterating), and `Dialogue.PauseAll`, `ResumeAll` and `StopAll` act on all of them.

**Ambient policies** (`AmbientPolicy`), which apply to the running ambient conversations at the moment a main one starts:

- `Continue`: they keep going.
- `Pause`: they are paused with their line until the main one ends. This pause is separate from a manual pause: `Resume` and `ResumeAll` do not lift it, and the end of the main one does not lift a manual pause. The ambient conversation continues when it has neither of the two left.
- `Silence`: they are stopped and not resumed.

An ambient conversation that starts while a main one is already running gets no policy: it continues normally.

A conversation crosses at most 1000 nodes in a single frame without waiting for anything (a line, a delay, a choice or some actions). If it exceeds that, as in a cycle of nodes that do not wait, it is stopped (`Stopped`) with a warning.

If a run throws an exception, it is stopped with an error in the console and the others continue.

### DialogueLauncher

| Field | What it does |
|---|---|
| **Dialogue** | Dialogue it launches. |
| **Launch On** | `Manual` (only with `Launch()`), `Start` or `Enable`. |
| **Is Main** | Main or ambient. |
| **Actors** | Fixed actors for the conversation. |

`Launch()` does not start another conversation while its own is still active: it returns the running one. `Stop()` only stops its own. The launcher's object is the origin.

## Choices

Each option (`ChoiceOption`) has:

- Text and translator note.
- **Tags**: list of `ChoiceTag`; the view decides their look.
- **Visible** (`ConditionList`): if it does not pass, the option does not appear.
- **Available** (`ConditionList`): if it does not pass, it appears locked, with an optional reason text (**Locked Reason**).
- **Is Default**: fallback option for the timer.
- **After Chosen**: `Nothing`, `MarkSeen` (appears as seen), `Disable` (appears locked) or `Hide` (stops appearing). The state comes from memory, so it persists across conversations and saves.
- **On Chosen**: `ActionList` launched when it is chosen, without waiting for it.

**Timer** (optional): duration in seconds on the conversation's clock and rule when it reaches 0:

- `ChooseSelected`: the selected option; if there is none, the first one marked as default; if there is none, the first available one.

When it opens, the choice selects the first available option marked as default or, if there is none, the first available one. **Initial Selection** in Settings changes this to `None` (no selection).
- `NoAnswer`: the *No Answer* output is taken.

If all visible options are locked or none are visible, *No Answer* is taken; if it is not connected, the dialogue ends there with a warning.

The open choice is `DialogueRun.CurrentChoice` (`ChoicePrompt`): `Options` (the visible ones, with `Available`, `Seen` and `IsDefault`), `SelectedIndex`, `HasTimer`, `Remaining01` (from 1 to 0) and the `Changed` event when the selection changes. Control: `MoveSelection(delta)` (only through available ones, wrapping around), `Select(index)`, `Confirm()` and `Choose(index)`. Locked options cannot be selected or chosen. The options' state is computed when the choice opens.

Choices belong to main conversations. In an ambient one the fallback option is taken immediately and a warning is written to the console, once per dialogue and session.

## Memory and saving

`DialogueMemory` stores, per dialogue (asset GUID), how many times it has been played and which options have been chosen (by their stable ID, which does not change when renaming or reordering). It does not use flags and does not appear in the Flags window.

- A dialogue counts as played when it starts. Only the dialogue that is started counts: dialogues reached through a jump do not add up.
- `PlayCount`, `WasChosen`, `MarkPlayed`, `MarkChosen`, `Forget` and `ResetAll`.
- `Capture()` returns a `DialogueMemorySnapshot` (compatible with `JsonUtility`, versioned) for the game's save slot; `Restore(snapshot)` applies it and raises `Restored`. Restoring with a conversation running affects the next choice that opens.
- `DialogueMemoryLocalSave.SaveAsync(directory, file)` / `LoadAsync(directory, file)`: optional helper that saves and loads the memory with `localdata`.

The ID of each dialogue is its asset's GUID: renaming or moving the asset changes nothing. **Duplicating** a dialogue creates an independent copy: new node, option and output IDs, its own String Table Collection with the text copied in all languages, and its own memory.

## History

Optional: it is enabled in Settings (**History Enabled**). `DialogueHistory.Entries` stores the lines shown and the options chosen in **main** conversations (lines crossed while skipping are not shown and are not recorded); `Added` reports each new entry and `Clear()` empties it.

- `HistoryEntry`: `Kind` (`Line` or `Choice`), `Character` (lines only), `Text` (`LocalizedString`) and `Dialogue`. `GetText()` gives the text in the current language without `texteffects` tags, keeping the TextMeshPro ones.
- **History Max** limits the entries (the oldest are discarded) and **History Clear** decides whether it is emptied when each main conversation ends (`OnConversationEnd`) or only from code (`Never`).
- It is only data: each game shows it its own way. It is not saved with the game.

## Containers and views

### LineContainer

| Field | What it does |
|---|---|
| **Is Main** | Receives the lines of the main conversation and shows its choices. |
| **Is Default Ambient** | Receives the ambient lines whose actor has no container. |
| **Max Visible** | Maximum lines on screen. With 1, each line replaces the previous one; with more, when a new one comes in with the container full, the oldest leaves. Not applied with **Exit** `AfterTime`. |
| **Reuse View** | With **Max Visible** 1, each new line is written into the view already on screen, without hiding the previous text first. Enabled by default. |
| **Exit** | When a line leaves the screen: `PushedOut` (by age), `AfterTime` (by time) or `Both` (whichever happens first). See below. |
| **Stay Time** | Seconds a line stays on screen after the dialogue moves on, with **Exit** `AfterTime` or `Both`. |
| **Lifetime** | How long a line lasts after being typed: `Fixed` (seconds), `ByTextLength` (base + seconds per character), `ByVoice` (for now the same as `ByTextLength`) or `UntilNext` (does not expire). |
| **Advance** | `Input`, `Auto` or `Both`. |
| **Line Prefab** | Prefab with a `LineView`. Views are reused from a pool. |
| **Line Parent** | Parent of the views. Empty uses the object itself. |
| **Choice View** | The `ChoiceView` that shows choices while this is the main container. |

If several main (or default ambient) containers are active, the last one enabled is used and a warning is shown.

**Routing:** the main conversation goes to the main container; an ambient one, to the container of the line's actor, then to the default ambient one. If there is no container, the line is not shown but the dialogue continues with its actions and timings (the line lasts as long as its lifetime says, with the lifetime and advance from Settings) and a warning is shown once per conversation. Its text events run in order when the line ends; if it is skipped, only those with *Run When Skipped*. A line whose container or view disappears midway continues the same way without a view, with the events its view did not get to fire.

**Lifetime and advance:** the lifetime starts counting when typing ends. Each line uses the container's lifetime and advance, unless the line overrides them; the Settings values apply to lines that have no container. With input, the first call to `Advance` completes the typing, or continues if the text is waiting at `<waitinput>` (in any mode); the next one ends the line. An automatic line with `UntilNext` lifetime also accepts input, so it does not stay forever.

**When a line leaves the screen:** when a line ends the dialogue moves on, but the view stays visible according to **Exit**:

- `PushedOut`: until another one replaces it or pushes it out, or until its conversation ends. Lines from the same conversation pile up while it continues and all leave when it ends.
- `AfterTime`: until its **Stay Time** passes, even if its conversation has already ended. There is no line limit.
- `Both`: whichever of the two comes first: another line pushes it out or its **Stay Time** passes. When the conversation ends, each line stays until its **Stay Time**.

In all cases it leaves when its conversation is skipped. On leaving, the text's `Hide` is called and the view returns to the pool when it finishes hiding.

Container events: `LineAdded`, `LineRemoved` and `LinesMoved`; `Visible` lists the views on screen, from oldest to newest. The container only orders the views as siblings; layout and animations belong to the views (or to a `LayoutGroup`).

### LineView

Reference to an `EffectText` (**Text**, with *Show On Enable* disabled) and, optionally, a `TMP_Text` for the name (**Speaker Name**). When it receives a line it sets the character's name, their typing voice as `DefaultVoice` (or the prefab's if the character has none), the line's event table (with the actor, or nothing, as `Self` and the `Origin` as `Target`), the conversation's clock, and the localized text, which starts typing when it arrives.

Virtual methods for subclasses: `Bind`, `OnEnter`, `OnExit` and `OnIndexChanged(index, count)` (0 is the oldest). Text events run in a queue of the view: returning to the pool does not cancel them.

### ChoiceView

The main container calls `Show(prompt)` and `Hide()`, which enable and disable its object. Subclasses draw in `Refresh()` (when shown and each time the selection changes), read `Prompt` and respond with its methods (`Select`, `MoveSelection`, `Confirm`, `Choose`). `GetOptionText(index)` and `GetLockedReason(index)` give the texts in the current language. Buttons, navigation, tags and the timer bar (`Prompt.Remaining01`) belong to the subclass.

The package does not read input: the game calls `Advance`, `Skip` and the choice methods from its controls.

## Skipping

`DialogueRun.Skip()` advances without showing text until the next choice or the end, running in order what would have happened: *Before*, *On Start* and *On End* actions, text events and *Actions* nodes. Lists with *Run When Skipped* disabled do not run. The line on screen is completed (its skipped events run according to the `texteffects` rule), and all the lines of that conversation still on screen leave through the normal exit path before the choice opens, whenever the skip happens. Lines from other conversations are not touched.

- Skipping does not wait for actions: they are queued and run one after another while the dialogue has already moved on. Branches are evaluated at that moment, so a condition can read the state before the queue has finished applying it.
- Actions queued by a skip keep running even if the conversation is stopped with `Stop`.
- Skipping stops at the choices of the main conversation; after choosing, you can skip again.
- A skip is also subject to the 1000-nodes-per-frame limit (see Running): a cycle without choices stops the conversation with a warning.
- It only works if the dialogue allows it (**Allow Skip**) and the conversation is running: it is ignored while paused or with a choice open.

## Time and pause

Each conversation uses scaled or unscaled time (`DialogueTime`). By default, **unscaled** (Settings); each dialogue can override it and so can each call to `Start`. The clock affects typing, line lifetime, delays and choice timers.

`DialogueRun.Pause()` freezes the conversation, its timings and its line on screen (also the typing, with `EffectText.Pause`). Actions already running are **not** paused. `Resume()` undoes `Pause()`; `Dialogue.PauseAll` and `ResumeAll` act on all of them. `Resume` does not lift the pause from a main conversation's `Pause` policy: that ambient one stays paused until the main one ends.

## Logic

For `conditions` and `actions` (**Dialogue** folder of the type picker):

| Type | Name | Description |
|---|---|---|
| Condition | **Choice Was Chosen** | The option was chosen at some point in the dialogue, according to memory. The option is picked from a list of the given dialogue. |
| Condition | **Play Count** | Compares the number of times the dialogue has been started with a value. |
| Condition | **Is Main Dialogue Running** | A main conversation is running. |
| Action | **Start Dialogue** | Starts a dialogue, main or ambient, with the context's target (or its `Self`) as the origin. With *Wait Until End* it finishes when the dialogue ends; cancelling the action stops waiting but does not stop the dialogue. |
| Action | **Stop Dialogue** | Stops the main one, all of them, or all of those of one dialogue. |
| Action | **Skip Dialogue** | Skips the main one to its next choice or its end. |
| Action | **Advance Dialogue** | Gives the main one the advance input. |
| Action | **Forget Dialogue** | Clears the memory of a dialogue. |

The `flags` conditions and actions (and any others) work inside nodes. Dialogues are assets, so they only see **global flags**.

## Localization

The text of lines, options and lock reasons is written in the side panel of the graph window in the **source language** (the one in Settings; empty uses the project language) and saved to Unity Localization String Tables.

### Tables and keys

- Each dialogue has **its own String Table Collection**, created when the first text is written, in the Settings folder (**Tables Folder**, by default `Assets/Localization/Dialogue`), named `Dialogue_<asset name>` and with one table per project locale. The dialogue links it by GUID: renaming the asset or the collection breaks nothing.
- **Keys** are generated from the stable ID of the node or option (the lock reason adds `.locked`). They are never written by hand or renamed.
- The **Translations** section of the panel lists each project locale except the source one, with one text field per locale for the line, each option and each lock reason. It writes to that locale's table under the same key, creates the table or entry if missing, and is undone with Ctrl+Z. A locale without text shows *Not translated*.
- With no locales in the project, the text field shows a warning and writes nothing.

### Comments and order

- Each entry carries a comment for the translator, in English, with the kind of text (`Line`, `Option` or `Locked reason`), the dialogue, the source character (lines only), where it comes from in the flow (after the start, after an option, a branch case or "Otherwise") and the translator note if there is one. The script note never appears. If a text is reachable from several places, the sources are separated with `; `.
- Entries are ordered by walking the dialogue from Start, following outputs in order, a choice followed by its options and their lock reasons; whatever Start does not reach goes at the end. Keys and IDs never change.
- Comments and order are updated when the dialogue is saved, before pushing to the sheet and after pulling (pulling changes the order). They can be seen in Unity's **Localization Tables** window.

### Deletion

- Deleting a node or an option deletes its entries in all the collection's tables, in the same Undo step. Undoing brings them back with their texts. Paste and duplicate create new entries.
- **Clean orphan entries**, in the `DialogueAsset` Inspector, removes from the collection the entries whose owner no longer exists and that no text in the dialogue points to, after asking for confirmation with the number of entries. It is meant for leftovers from before this version.

### New languages

- When a locale is added to the project, each dialogue collection and the characters collection get their empty table. In the sheet, that locale's columns appear on the next push.
- Removing a locale deletes nothing: its table stays in the collection and its columns in the sheet.

### Outdated translations

- Each translation stores the source text that existed when it was written or reviewed. If the original changes, the translation becomes **Outdated**. "Untranslated" is something else: the entry does not exist or is empty.
- It shows in the locale field of the panel (the mark and the previous source text), in validation and in the sheet.
- A translation stops being outdated when its text changes, when the original goes back to how it was, with **Mark as reviewed** (per locale) or **Mark all as reviewed** (all locales of that text), or when the translator marks it as reviewed in the sheet. A translation is never cleared or deleted for being outdated.

### Character names

- The tool keeps its own collection, `DialogueCharacters`, in the Settings tables folder. Each `DialogueCharacter` has a stable ID that is the key of its entry.
- The name is written in the character's Inspector, in the source language, with its translations and the same review marks and buttons as lines.
- A character whose name points to another table is shown as is and is not changed without asking: the **Move to dialogue characters table** button copies the name, in all languages, to its own entry in the collection and points the character to it. The original entry stays as it was.
- When duplicating a character whose name is its own `DialogueCharacters` entry, the name is copied to a new entry, so the two do not share text by accident. A name that points to another table stays shared until the button is pressed.
- Characters are pushed and pulled as the `Characters` tab.

### Validation

In addition to what is described in the graph window, the validator reports on localization:

- **Untranslated in:** info note, one per line, option or lock reason (an option's text and reason count together), with the list of locales without text.
- **Outdated in:** warning, with the list of locales with an outdated translation.
- **Translation (code):** warning when a translation differs from the original in text tags or events, according to the `texteffects` rules.
- **Speaker name untranslated in:** info note, one per character on their first line, with the locales in which their name has no text.

For an option, these messages start with `Option: `, except the **Translation** ones for its lock reason, which start with `Locked reason: `.

## Google Sheets

Syncing with a Google sheet is optional and uses Unity Localization's Google Sheets extension. Calls block the editor and are not run in Play.

### Step-by-step guide

1. **Google Cloud project.** In the Google Cloud console create a new project or choose an existing one.
2. **Sheets API.** In that project, open APIs and services and enable the Google Sheets API.
3. **OAuth credentials.**
   - Configure the consent screen and add your Google account as a test user.
   - Create an OAuth client ID of type "Desktop app" and copy its ID and secret.
   - An API key only allows pulling from sheets accessible with it; pushing and creating tabs require OAuth.
4. **Service asset.**
   - Create a **Sheets Service Provider** asset (**Assets > Create > Localization > Google Sheets Service**) outside any `Resources` folder, so the credentials never go into a build. If it is inside one, Settings warns about it.
   - Choose OAuth authentication, enter the client ID and secret and authorize access from the asset itself in the browser.
5. **Sheet.** Create a sheet in Google Drive and copy its ID, the part of the URL between `/d/` and `/edit`.
6. **Configuration.** In **Project Settings > HarryTools > Dialogue**, Google Sheets section, assign the service asset and the ID. They are saved in `ProjectSettings`, outside `Resources` and builds.
7. **Test connection.** Checks access to the sheet and shows the result. With an API key it warns that only pulling is possible.
8. **First push.** With **Push all**, or **Push** in the graph window toolbar for a single dialogue. Each dialogue creates its tab.

### What is synced

- Each dialogue has its tab, which is created if it does not exist and keeps being used even if the dialogue is renamed. It is titled with the dialogue's name and the first six characters of its ID, because Google requires unique titles. Characters go in the `Characters` tab.
- Each collection's tab is remembered per sheet. With a different **Spreadsheet ID** no tab from the previous sheet is reused: one with the same title is looked up or created.
- The columns are the key, its comment, the source language text and, for each other locale, its text and a `<code> Status` column. They are rebuilt when locales are added. Do not insert columns between them: pushing writes them by position.
- It is run from **Window > HarryTools > Dialogue > Push all / Pull all** and the equivalent buttons in Settings (also for characters), and from **Push** and **Pull** in the graph toolbar for the open dialogue. The "all" commands continue with the rest if one fails and give a summary at the end.
- If the push fails, the sheet does not change, but what the previous pull brought in stays in the tables. If a pull fails midway, the cells it had already taken stay in the tables unsaved.

### Pull and push rules

- **Pushing always pulls first.** If the pull fails, nothing is pushed. It then regenerates comments and order and pushes the key, comments, the text of all locales and the marks.
- **Pulling** only updates the locales that are not the source one and never touches the source column or the text written in the graph.
- A local translation is only replaced if the sheet changed since the last sync. **If the same translation changed in both places since then, the sheet wins** and it is counted and reported as a conflict.
- **An empty cell never deletes a local translation.**
- Unknown rows (from deleted nodes, added by hand, with an edited or empty key, or with a repeated key from its second row on) are kept at the end, are not imported, and are counted. On push they are written again below the others with their values and notes, so nothing written in them is lost. Pulling does not create or rename keys or delete local entries that are not in the sheet.
- If there are unknown rows or conflicts, a warning is shown in the console and in the summary.
- Pulling a dialogue that does not have a collection yet creates nothing.
- What the tool remembers from each sync lives in the tables, so Ctrl+Z after a pull also undoes it: the next pull takes the text from the sheet again. No translation is lost because of it.
- With an **API key** only pulling is possible: pushing and creating tabs need OAuth and fail before sending anything.
- Columns are located by their **header title**, so they do not need to be renamed. Each locale's column is recognized by the code in parentheses at the end, case-insensitively, even if the locale name before it changes. A locale whose header is missing is skipped, and if the key header is missing nothing is pulled.
- Errors (no connection, no permissions, sheet does not exist) are shown in a dialog and in the console.

### Working with translators

- Translators only edit the text columns of their language. The key and comments are not touched, and the source column is never pulled.
- The `<code> Status` column marks outdated translations with **Outdated** and the previous source text. To mark one as reviewed, the translator **clears the content of that cell, but keeps its cell note**, and it is pulled. If the original changed after the last push, the mark is not removed.
- Notes for translators or reviewers go in Google Sheets **cell notes**, on the key cell or on a locale's text cell, not in the comment columns, which belong to the tool and are rewritten on push. On push, each note goes back to its key's row and its locale's column, even if rows or columns move. Notes on the comment cells and the source column do not move with their row.

## Settings

| Field | What it does |
|---|---|
| **Default Time** | Clock for dialogues that do not have their own. `Unscaled` by default. |
| **Default Ambient Policy** | Ambient policy when neither the call nor the asset specifies one. `Continue` by default. |
| **Default Lifetime / Default Advance** | Lifetime and advance of lines without a container that do not override them. |
| **Initial Selection** | Option selected when a choice opens: `DefaultOrFirst` (default) or `None`. |
| **History Enabled / History Max / History Clear** | History (see above). |
| **Tables Folder** | Folder where the dialogue collections and the characters collection are created. |
| **Source Locale Code** | Language the dialogues are written in. Empty uses the project's. |
| **Service Provider / Spreadsheet ID** | Google credentials and target sheet (editor only, see Google Sheets). |
| **Test connection, Push all, Pull all, Push characters, Pull characters** | Checking and syncing with the sheet. |

## Limits of this block

- No per-line voice with the `audio` package; `ByVoice` lifetime behaves like `ByTextLength` (block 4).
- No Sample with interface prefabs (block 4).
- The graph structure is not edited in Play.
- Translations store in their entries the source text they were written against (`SourceSnapshot`) and the text from the last sync (`SheetSyncSnapshot`). They are table metadata, so they also reach builds.

## Notes

- Logs with `logger`, `Dialogue` category.
- The static state is compatible with Play without domain reload.
