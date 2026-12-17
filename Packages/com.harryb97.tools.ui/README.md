# HarryTools UI

Builds the interface of your game: screens, popups and loading screens that open and close with one line.

- Screens that open on top of others, with an animation.
- Popups that wait for their turn, with the background darkened.
- A loading screen that closes by itself when the load ends.
- One color palette for the whole interface: you change a color once and it changes everywhere.
- More than 7,000 icons to use inside your texts.
- Rounded rectangles with borders, shadows and gradients, without images.

It works with the Unity UI made of Canvas (uGUI) and TextMeshPro.

## How it works

Every screen of your game is a **view**: an object of the interface with a script that inherits from `View`. Opening it is showing that view.

All the views live inside a **UI Root**, an object that the package creates for you. It has three layers, and what is in a higher layer covers what is below:

| Layer | What goes in it | How it is shown |
|---|---|---|
| **Overlays** | What covers everything, like a loading screen. Only one at a time | `UI.Overlays.Show<LoadingScreen>()` |
| **Popups** | Small windows over the screen, like "Are you sure?" | `UI.Popups.Show<ConfirmPopup>()` |
| **Views** | The normal screens: menu, inventory, options... | `UI.Show<InventoryScreen>()` |

Between `< >` goes the name of your script. There are no texts or numbers to identify the screens.

You can use only the part that you need: the colors, the icons and the rectangles also work without a UI Root, in any Canvas.

## Installation

You need Unity 6000.0 or later. There are two steps, in this order.

### 1. Install PrimeTween

[PrimeTween](https://github.com/KyryloKuzyk/PrimeTween) is a free animation library, and this package uses it to open and close the screens. You need version 1.5.0 or later. If your project already has it, go to step 2.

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

### 2. Install UI

With the [OpenUPM CLI](https://openupm.com/docs/getting-started-cli.html), from your project folder:

```sh
openupm add com.harryb97.tools.ui
```

This also installs the other packages it depends on. If it says that `com.kyrylokuzyk.primetween` is an unresolved dependency, step 1 is missing. To install it by git URL instead, see the [reference](REFERENCE.md#installing-by-git-url).

If your scripts are inside an assembly definition, add `HarryTools.UI` and `UniTask` to its references.

## Getting started

At the end of these steps you will have a screen that opens and closes with two buttons.

### 1. Create the UI Root

Use **GameObject > HarryTools > UI Root**. It creates a Canvas with the three layers inside: **Views**, **Popups** and **Overlays**.

There is only one in the whole game. If you change scenes, put it in the first one and check **Dont Destroy On Load** in its inspector.

### 2. Create a screen

```csharp
// InventoryScreen.cs
using HarryTools.UI;

public class InventoryScreen : View {
}
```

1. Inside the **Views** object, create an empty object called `Inventory` and stretch it to fill the whole screen.
2. Add your `InventoryScreen` script to it. The components it needs are added by themselves.
3. Put inside it the image, the texts and the buttons that you want.

You see it while you edit. When you press Play, it hides and waits for someone to open it.

### 3. Open and close it

You do not need code if it is done by a button:

- **Open:** in **On Click** of the button, drag the `Inventory` object and choose **InventoryScreen > Show**.
- **Close:** in a button inside the screen, drag the same object and choose **InventoryScreen > Hide**.

From a script, it is like this:

```csharp
// PlayerMenus.cs
using HarryTools.UI;
using UnityEngine;

public class PlayerMenus : MonoBehaviour {
    // Call it when the player presses the inventory button
    public void ToggleInventory() {
        if (UI.IsVisible<InventoryScreen>()) UI.Hide<InventoryScreen>();
        else UI.Show<InventoryScreen>();
    }
}
```

`PlayerMenus` does not need a variable with the screen: it finds it by its type.

To open a screen when the game starts, drag it to **Show On Start** in the **UI Root**.

### 4. Choose the animation

In the inspector of the screen, **Transition** is the animation to open and close: **Fade**, **Slide**, **Scale**, or **Parallel** to use several at once. Without any, it appears at once.

## Fill the screen with data

Write a method in your screen that receives what it has to show. `Show` gives you the screen, so you can call it right away:

```csharp
// InventoryScreen.cs
using HarryTools.UI;
using TMPro;
using UnityEngine;

public class InventoryScreen : View {
    [SerializeField] private TMP_Text m_coinsLabel;

    public void Setup(int _coins) {
        m_coinsLabel.text = _coins.ToString();
    }
}
```

```csharp
UI.Show<InventoryScreen>().Setup(m_coins);
```

The name `Setup` is not special: call it whatever you want.

## Know when the screen opens and closes

When a screen closes, its object stays active: only its drawing is turned off. That is why `OnEnable` and `OnDisable` **are not called**. Use these methods in your screen instead:

```csharp
// PauseScreen.cs
using HarryTools.UI;
using UnityEngine;

public class PauseScreen : View {
    protected override void OnShown() => Time.timeScale = 0f;
    protected override void OnHidden() => Time.timeScale = 1f;
}
```

| Method | When it is called |
|---|---|
| `OnShown` | It starts to open |
| `OnHidden` | It has finished closing |
| `OnBecomeBackground` | Another screen has opened on top |
| `OnBecomeForeground` | It is the one on top again |

The animations work with the game paused.

If you need `Awake`, write it like this, or the screen will not work well:

```csharp
protected override void Awake() {
    base.Awake();
    // Your code
}
```

## Popups

A popup is a view too. Create it inside the **Popups** object, with a smaller size:

```csharp
// ConfirmPopup.cs
using System;
using HarryTools.UI;
using TMPro;
using UnityEngine;

public class ConfirmPopup : View {
    [SerializeField] private TMP_Text m_question;

    private Action m_onAccept;

    public void Setup(string _question, Action _onAccept) {
        m_question.text = _question;   // what the player reads
        m_onAccept = _onAccept;        // what happens if they accept
    }

    // Connect it to the accept button
    public void Accept() {
        Hide();
        m_onAccept?.Invoke();
    }
}
```

Connect the cancel button to **ConfirmPopup > Hide**. And to open it:

```csharp
// MainMenu.cs
using HarryTools.UI;
using UnityEngine;

public class MainMenu : MonoBehaviour {
    // Connect it to the quit button
    public void AskToQuit() {
        UI.Popups.Show<ConfirmPopup>().Setup("Do you want to quit?", Application.Quit);
    }
}
```

The package takes care of the rest:

- The background is darkened, and clicking on it closes the popup. Uncheck **Hide On Backdrop Click** to force the player to answer.
- If a popup is already open, the next one waits for its turn. Uncheck **Respect Queue** to open it on top.
- `UI.Popups.HideAll()` closes all of them, also those that were waiting.

## A loading screen

`ShowWhile` opens a screen, waits for something to end and closes it, even if there was an error:

```csharp
// LevelLoader.cs
using Cysharp.Threading.Tasks;
using HarryTools.UI;
using UnityEngine;
using UnityEngine.SceneManagement;

public class LevelLoader : MonoBehaviour {
    [SerializeField] private string m_sceneName;   // name of the scene, as it appears in Build Profiles

    // Connect it to the play button
    public void Load() {
        UI.Overlays.ShowWhile<LoadingScreen>(SceneManager.LoadSceneAsync(m_sceneName)).Forget();
    }
}
```

To draw a progress bar, your screen receives a number between 0 and 1. For that, it has to implement `IProgress<float>`:

```csharp
// LoadingScreen.cs
using System;
using HarryTools.UI;
using UnityEngine;
using UnityEngine.UI;

public class LoadingScreen : View, IProgress<float> {
    [SerializeField] private Image m_bar;   // its Image Type has to be Filled

    public void Report(float _progress) => m_bar.fillAmount = _progress;
}
```

Create it inside the **Overlays** object. Since the scene changes, the **UI Root** needs **Dont Destroy On Load**.

`ShowWhile` also accepts your own `UniTask` methods, with or without progress. See the [reference](REFERENCE.md#loading-screens).

## Keep the screens as prefabs

With many screens, it is more comfortable to have each one in its prefab and not to have them all in the scene:

1. Drag the screen to your project folder to make it a prefab, and delete it from the scene.
2. Create a list of screens with **Create > HarryTools > UI > View Collection**.
3. In it, press **Add Folder** and drag the folder with your prefabs. Then press **Refresh Views**.
4. Select the **UI Root** and add the list to **Collections**.

The code does not change: `UI.Show<InventoryScreen>()` creates the screen the first time.

In the inspector of each screen, **Lifetime** decides when it is created:

| Lifetime | When it is created | When it closes | Use it for |
|---|---|---|---|
| **Cached** | The first time it opens | It is kept | Almost everything. It is the default |
| **Preloaded** | When the game starts | It is kept | Big screens, so there is no pause when they open |
| **Transient** | Each time it opens | It is destroyed | Screens that are used once |

With **Preloaded**, choose also the **Default Layer**: for a loading screen, **Overlays**.

## Colors

### One palette for everything

1. Create a palette with **Create > HarryTools > UI > Color Palette** and choose its colors. Each one has a purpose: **Accent** for the main buttons, **Surface** for the panels, **Danger** to delete...
2. Drag it to **Color Palette** in the **UI Root**.
3. Add the **Colored Graphic** component to an image or a text, and choose one of those colors instead of a fixed one.

If you change the color in the palette, everything that uses it changes.

Each color has another one for the text that goes on top: check **Contrast** to use it. The palette warns you if that text would be hard to read.

If you need more colors, add them in **Custom Roles**.

### Change the palette while playing

For example, for a light and a dark theme:

```csharp
// ThemeSwitch.cs
using HarryTools.UI;
using UnityEngine;

public class ThemeSwitch : MonoBehaviour {
    [SerializeField] private ColorPalette m_light;
    [SerializeField] private ColorPalette m_dark;

    // Connect it to a toggle
    public void SetDark(bool _dark) => UI.Root.palette = _dark ? m_dark : m_light;
}
```

## Icons in the texts

1. Add the **Icon Processor** component to a TextMeshPro text.
2. Open **Window > HarryTools > UI > Icon Browser** and look for an icon. A click copies it, and a double click adds it to the selected text.

In the text, an icon is a tag with its name:

```text
<icon=home> Home
```

You do not have to memorize the names: copy them from the browser.

## Rounded rectangles

Use **GameObject > UI (Canvas) > Rectangle Graphic** instead of an image. In its inspector you choose the roundness, the border, the shadow and the gradient. **Glow Graphic**, in the same menu, draws a glow.

## What you will use most

| I want to... | Code |
|---|---|
| Open a screen | `UI.Show<InventoryScreen>()` |
| Close it | `UI.Hide<InventoryScreen>()`, or `Hide()` from the screen itself |
| Know if it is open | `UI.IsVisible<InventoryScreen>()` |
| Open a popup | `UI.Popups.Show<ConfirmPopup>()` |
| Close all the popups | `UI.Popups.HideAll()` |
| Open a loading screen | `UI.Overlays.ShowWhile<LoadingScreen>(...)` |
| Wait until it closes | `await UI.WaitUntilHidden<ConfirmPopup>()` |
| Change the palette | `UI.Root.palette = palette` |

## If something does not work

**`No view of type '...' was found`.** The screen is not inside the layer where you are looking for it, and its prefab is not in any **View Collection** of the **UI Root**. A popup is opened with `UI.Popups.Show`, not with `UI.Show`. If it is a new prefab, press **Refresh Views**.

**`NullReferenceException` after `Show`.** `Show` gives you `null` if it does not find the screen. Look at the previous warning in the console.

**`A UIRoot is already active; ignoring '...'`.** There are two **UI Root** objects. Usually, the second scene has its own: delete it.

**My screen disappears when I change scenes.** Check **Dont Destroy On Load** in the **UI Root**.

**The buttons do not respond.** Only the screen on top of each layer receives clicks. If it happens with all of them, check that the scene has an `EventSystem`.

**`OnEnable` is not called.** Use `OnShown`.

**The tag is seen instead of the icon.** The text does not have the **Icon Processor** component, or the name is not correct.

## Samples

In the Package Manager, in the **Samples** tab of the package:

- **Demo:** a scene with a menu, two popups in a row and a loading screen with a bar. Start with this one.
- **HeroUI:** ready-made buttons, panels, text fields, sliders and a dialog, to copy into your game.

## More

The [reference](REFERENCE.md) has the rest: loading several things with progress, your own animations, a palette for only one part of the interface, new icon sets and all the options of the rectangles.
