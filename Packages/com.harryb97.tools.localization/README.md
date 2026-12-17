# HarryTools Localization

Shows your game in several languages and lets the player change the language while playing.

It works on top of Unity's own localization package, where you write the translations. This one adds:

- A component that puts the translated text in a label and updates it when the language changes.
- A language selector that creates one button for each language.
- Short methods to get a text or a sprite from code.

## Words you will see

| Word | What it is |
|---|---|
| **Locale** | A language of your game. Its **code** is a short text: `en`, `es`, `fr` |
| **String table** | The sheet with your texts: one row for each text and one column for each language |
| **Key** | The name of a row. For example, the key `menu_play` has `Play` in English and `Jugar` in Spanish |

**What the package does not include:** it does not translate, and it has no ready-made menu. The buttons of the selector are yours.

## Installation

You need Unity 6000.0 or later and the [OpenUPM CLI](https://openupm.com/docs/getting-started-cli.html). From your project folder:

```sh
openupm add com.harryb97.tools.localization
```

This also installs Unity's Localization, Addressables, UniTask and the other packages it depends on. To install it by git URL instead, see the [repository page](https://github.com/HarryB977/HarryTools#installing-a-package-in-a-project).

If your scripts are inside an assembly definition, add `HarryTools.Localization`, `Unity.Localization` and `UniTask` to its references.

## Getting started

### 1. Create the languages and the texts

This step is done with Unity's windows:

1. Open **Edit > Project Settings > Localization** and press **Create**.
2. Press **Locale Generator**, select your languages and press **Generate Locales**.
3. Open **Window > Asset Management > Localization Tables**, go to **New Table Collection** and create a **String Table Collection**.
4. Add a row with the key `menu_play` and write its text in each language.

### 2. Start it when the game begins

```csharp
// Boot.cs
using Cysharp.Threading.Tasks;
using HarryTools.Localization;
using UnityEngine;

public class Boot : MonoBehaviour {
    private void Start() {
        LocalizationSystem.Initialize().Forget();
    }
}
```

Add it to an object of the first scene. It only has to be called once. Until it finishes, the texts are not shown.

### 3. Translate a label

1. Create a text: **UI > Text - TextMeshPro**.
2. Add the **Localization Text** component to the same object. Its **Mesh Label** is filled on its own.
3. In **Key**, choose `menu_play` from the list.

Press Play: the label shows the text in the language of your system, if your game has it.

You do this with each fixed text of the game, without writing code.

### 4. Change the language

```csharp
// LanguageButton.cs
using HarryTools.Localization;
using UnityEngine;
using UnityEngine.Localization;

public class LanguageButton : MonoBehaviour {
    [SerializeField] private Locale m_language;   // choose it in the inspector

    // Connect it to the button
    public void Choose() {
        LocalizationSystem.ChangeLocale(m_language);
    }
}
```

All the labels with **Localization Text** change at once.

**To remember the language** the next time the player opens the game, open **Project Settings > Localization**, and in **Locale Selectors** add a **Player Pref Locale Selector** and put it first. Unity saves and reads the language from then on.

## A selector with all the languages

Instead of one button for each language, you can make one and let the package repeat it:

1. Create a button with a text inside, showing for example `Language`.
2. Add the **Localization Select Language Item** component to the button. In **Label**, assign the text. In **Check**, assign an image that marks the chosen language (optional). **Flag** is not used at the moment.
3. In the **On Click** of the button, connect `Call_OnSelectLocal` of that same component.
4. Save the button as a prefab and delete it from the scene.
5. In your options menu, create an object with a **Vertical Layout Group**, which will contain the buttons.
6. Add the **Localization Select Language** component to the menu. In **Item**, assign the prefab, and in **Content**, the object of the previous step.

When you press Play, a button appears for each language, with its name written in that language.

## Change a text from code

### When you can choose it in the inspector

If the text is one of a few, like the state of a door, choose the keys in the inspector and give them to the label:

```csharp
// DoorLabel.cs
using HarryTools.Localization;
using UnityEngine;
using UnityEngine.Localization;

public class DoorLabel : MonoBehaviour {
    [SerializeField] private LocalizationText m_label;
    [SerializeField] private LocalizedString m_openText;
    [SerializeField] private LocalizedString m_closedText;

    // Call it when the door opens or closes
    public void Show(bool _isOpen) {
        m_label.SetKey(_isOpen ? m_openText : m_closedText);
    }
}
```

The label keeps changing with the language.

### When the text has numbers or names

Write the text of the table with `{0}` where the value goes, like `Score: {0}`, and enable **Smart** in that text.

```csharp
// ScoreLabel.cs
using HarryTools.Localization;
using TMPro;
using UnityEngine;

public class ScoreLabel : MonoBehaviour {
    private const string ScoreKey = "score_label";   // the key in the string table

    [SerializeField] private TMP_Text m_label;

    private int m_score;

    private void OnEnable() {
        LocalizationSystem.OnInitalize += Refresh;
        LocalizationSystem.OnSelectedLocaleChanged += Refresh;
        Refresh();
    }

    private void OnDisable() {
        LocalizationSystem.OnInitalize -= Refresh;
        LocalizationSystem.OnSelectedLocaleChanged -= Refresh;
    }

    // Call it when the score changes
    public void SetScore(int _score) {
        m_score = _score;
        Refresh();
    }

    private void Refresh() {
        if (!LocalizationSystem.Initialized) return;   // it will be called again when it is ready
        m_label.text = LocalizationSystem.GetString(ScoreKey, m_score);
    }
}
```

`GetString` gives you a normal text: it does not change on its own with the language. That is why the script listens to `OnSelectedLocaleChanged`.

It looks for the key in all your string tables, so do not repeat a key in two of them.

## Translate an image

For images with text, use an **Asset Table Collection**: it is created like the one for texts, and each language has its own sprite.

```csharp
// LocalizedLogo.cs
using Cysharp.Threading.Tasks;
using HarryTools.Localization;
using UnityEngine;
using UnityEngine.UI;

public class LocalizedLogo : MonoBehaviour {
    private const string LogoKey = "logo";   // the key in the asset table

    [SerializeField] private Image m_image;

    private void Start() {
        Show().Forget();
    }

    private async UniTaskVoid Show() {
        await UniTask.WaitUntil(() => LocalizationSystem.Initialized);
        m_image.sprite = await LocalizationSystem.GetSprite(LogoKey);
    }
}
```

## Show the flag of the language

1. Mark the sprites of the flags as **Addressable** (the box at the top of the inspector).
2. Create the list with **Assets > Create > HarryTools > Localization > Localization Config**. In **Flags**, add each language with its sprite. **Default Flag** is the one for the languages that are not in the list.
3. Use it from a script:

```csharp
// LanguageFlag.cs
using Cysharp.Threading.Tasks;
using HarryTools.Localization;
using UnityEngine;
using UnityEngine.UI;

public class LanguageFlag : MonoBehaviour {
    [SerializeField] private LocalizationConfig m_config;
    [SerializeField] private Image m_image;

    private void OnEnable() {
        LocalizationSystem.OnInitalize += Refresh;
        LocalizationSystem.OnSelectedLocaleChanged += Refresh;
        Refresh();
    }

    private void OnDisable() {
        LocalizationSystem.OnInitalize -= Refresh;
        LocalizationSystem.OnSelectedLocaleChanged -= Refresh;
    }

    private void Refresh() {
        if (LocalizationSystem.Initialized) Show().Forget();
    }

    private async UniTaskVoid Show() {
        m_image.sprite = await m_config.GetFlag(LocalizationSystem.CurrentLocale);
    }
}
```

## What you will use most

All of them are in `LocalizationSystem`:

| Member | What it does |
|---|---|
| `Initialize()` | Prepares the languages. Once, at the start |
| `Initialize("es")` | The same, but it starts in that language, whatever the one of the system is |
| `ChangeLocale(language)` | Changes the language. It accepts a `Locale`, its code (`"es"`) or its position in `AllLocales` |
| `GetString("key")` | The text of that key in the current language. `""` if it does not exist |
| `GetString("key", values)` | The same, replacing `{0}`, `{1}`... with the values |
| `await GetSprite("key")` | The sprite of that key. `null` if it does not exist |
| `Initialized` | `true` when it is ready |
| `CurrentLocale` | The current language |
| `AllLocales` | All the languages of the game |
| `OnInitalize` | Event: it is ready |
| `OnSelectedLocaleChanged` | Event: the language has changed |

There are three more for special cases: `GetCurrentLocaleIndex` (the position of the current language in `AllLocales`), `GetStringsCount("tutorial_")` (how many keys contain that text) and `GetLocalizedStringKey(text)` (the key of a `LocalizedString`).

## If something does not work

**The labels stay as they were in the Editor.** `LocalizationSystem.Initialize()` has not been called. Check that the scene has the `Boot` script, also when you press Play in another scene.

**`GetString` gives an empty text.** The key does not exist or is written differently, or that language has no translation. If there is also an error in the console, you called it before `Initialize` finished.

**The text shows `{0}`.** Enable **Smart** in that text of the table, in every language.

**It works in the Editor but the build has no texts.** The translations are addressable content. Build it with **Window > Asset Management > Addressables > Groups > Build > New Build** before building the game.

**The language is not remembered.** Add the **Player Pref Locale Selector**, as explained in step 4. If you use `Initialize("es")`, the game always starts in that language.

**The memory grows when changing sprites or flags many times.** The images loaded with `GetSprite` and `GetFlag` are not released until the game closes.
