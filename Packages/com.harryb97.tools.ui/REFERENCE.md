# HarryTools UI: reference

Every rule and detail of the package. To learn how to use it, start with the [guide](README.md).

- [Installing by git URL](#installing-by-git-url)
- [UI Root](#ui-root)
- [Creating a view](#creating-a-view)
- [Showing and hiding](#showing-and-hiding)
- [Lifetime](#lifetime)
- [Popups](#popups)
- [Loading screens](#loading-screens)
- [Transitions](#transitions)
- [Color palette](#color-palette)
- [Icons](#icons)
- [Procedural graphics](#procedural-graphics)
- [Themed controls](#themed-controls)
- [Tests](#tests)

All code is in the `HarryTools.UI` namespace.

## Installing by git URL

[PrimeTween](README.md#1-install-primetween) has to be installed first. Unity does not resolve the dependencies of a package installed by git URL, so they have to be added too. UniTask (`com.cysharp.unitask`) is installed from OpenUPM:

```json
"com.harryb97.tools.ui": "https://github.com/HarryB977/HarryTools.git?path=/Packages/com.harryb97.tools.ui#ui/1.0.4",
"com.harryb97.tools.logger": "https://github.com/HarryB977/HarryTools.git?path=/Packages/com.harryb97.tools.logger#logger/1.0.3",
"com.harryb97.tools.domainreload": "https://github.com/HarryB977/HarryTools.git?path=/Packages/com.harryb97.tools.domainreload#domainreload/1.0.3",
"com.harryb97.tools.serializereferences": "https://github.com/HarryB977/HarryTools.git?path=/Packages/com.harryb97.tools.serializereferences#serializereferences/1.0.3",
"com.harryb97.harryutils": "https://github.com/HarryB977/HarryUtils.git#2.1.0",
"com.cysharp.unitask": "2.5.10"
```

Requires Unity 6000.0 or later.

PrimeTween can also come from its Asset Store installer, which adds `"com.kyrylokuzyk.primetween": "file:../Assets/Plugins/PrimeTween/internal/com.kyrylokuzyk.primetween-<version>.tgz"` to `manifest.json`. With the npm registry, `com.kyrylokuzyk` must not be in the scopes of the OpenUPM registry, which only has version 1.3.3.

## UI Root

Create the `UIRoot` from **GameObject > HarryTools > UI Root**. It contains a full-screen Canvas and the three layers:

| Layer | Purpose | Order |
|---|---|---|
| **Views** | Screens you navigate between | bottom |
| **Popups** | Small windows, with a queue and a dimmed backdrop | middle |
| **Overlays** | Things that cover everything, such as a loading screen. Only one is active at a time | top |

There can only be **one active `UIRoot`**. If another one appears, a console warning is logged and it is ignored. Put it in the boot or persistent scene, or enable *Dont Destroy On Load*.

## Creating a view

A view is an object or a prefab whose root has a component that inherits from `View`. `View` automatically adds `Canvas`, `CanvasGroup` and `GraphicRaycaster`.

```csharp
using HarryTools.UI;

public class ExampleView : View {
    [SerializeField] private TMPro.TMP_Text title;

    public ExampleView Setup(string _title) {
        title.text = _title;
        return this;
    }
}
```

Add the prefabs to a **View Collection** (**Create > HarryTools > UI > View Collection**). The collection can find them on its own in the folders you specify. Assign the collection to the `UIRoot`. You can also place views directly inside a layer in the scene: they are hidden on start and shown like any other view.

## Showing and hiding

```csharp
UI.Show<ExampleView>().Setup("Title");  // Views layer
await UI.ShowAsync<OtherView>();   // waits until it is instantiated and has finished entering
UI.Hide<ExampleView>();   // searches every layer
view.Hide();   // from the view itself; can be assigned to a button
await UI.WaitUntilHidden<ExampleView>();

UI.Views.Show<OtherView>();
UI.Popups.Show<ExamplePopup>().Setup("Title");
UI.Overlays.Show<ExampleOverlay>();
UI.Overlays.Hide();   // hides the active overlay

UI.ViewShown += _view => Debug.Log(_view.name);
```

Within a layer, only the top view receives input. With **Cull Views Behind**, views behind it stop rendering. To react to state changes, override `OnShown`, `OnHidden`, `OnBecomeForeground` and `OnBecomeBackground`.

## Lifetime

Hiding a view **disables its `Canvas`**, not the GameObject. It does not rebuild the layout or call `OnEnable` or `OnDisable`, so hidden views cost little more than memory.

| Lifetime | When it is created | When hidden |
|---|---|---|
| **Cached** (default) | The first time it is shown | Kept |
| **Preloaded** | When the `UIRoot` starts, or with `await UI.PreloadAsync<T>()` | Kept |
| **Transient** | Every time it is shown | Destroyed |

Use **Preloaded** for heavy or frequently used views. They are preloaded in their **Default Layer**, which is also the layer where `view.Show()` shows the view when it does not belong to any layer yet. So a preloaded loading screen should have *Default Layer = Overlays*.

`ShowAsync` and `PreloadAsync` instantiate with `InstantiateAsync`, which spreads the cost over several frames. If they are cancelled, they leave no stray instances.

## Popups

- A popup with **Respect Queue** waits its turn if another one is already visible. `Show` returns the instance immediately, so you can call `Setup` even while it is still queued.
- There can be several popups of the same type with different data.
- The dimmed backdrop appears with the first popup. Clicking it hides the top popup, unless that popup has **Hide On Backdrop Click** disabled.
- `UI.Popups.HideAll()` hides every popup and clears the queue.

## Loading screens

```csharp
await UI.Overlays.ShowWhile<ExampleOverlay>(SceneManager.LoadSceneAsync(sceneName));
await UI.Overlays.ShowWhile<ExampleOverlay>(LoadDataAsync());
int result = await UI.Overlays.ShowWhile<ExampleOverlay, int>(CountAsync());

// With progress: if the overlay implements IProgress<float>, it receives what the process reports
await UI.Overlays.ShowWhile<ExampleOverlay>(async (progress, ct) => {
    for (int i = 0; i < 10; i++) {
        await LoadPart(i, ct);
        progress.Report((i + 1) / 10f);
    }
});
```

The overlay is always hidden when the task ends, also if the task throws or is cancelled. The exception still reaches the caller of `await`. With an `AsyncOperation`, the overlay receives `operation.progress` every frame.

## Transitions

The view's **Transition** field selects the animation, which uses PrimeTween with unscaled time:

- **Fade**: opacity.
- **Slide**: enters from one side and exits towards another.
- **Scale**: scale.
- **Parallel**: several transitions at once.

If a view is hidden while it is entering, the enter animation is cancelled. For a custom animation, implement `IViewTransition` or override `OnEnterTransition` and `OnExitTransition` in the view.

## Color palette

Create a palette with **Create > HarryTools > UI > Color Palette** and assign it to the `UIRoot`. To use a different palette only in one branch of the hierarchy, add a `PaletteProvider`. If there is no provider, the package's default palette is used.

- **Built-in roles**: Background, Surface, Accent, Success, Warning, Danger, Black, White and Muted. Each one has its contrast color for the text on top of it.
- **Custom roles**: add the ones you need in *Custom Roles*. They are stored by id, so you can rename them without breaking anything.
- **Tones**: each `ColorInfo` has a **Tone** from -3 to 3 to get lighter or darker versions of a role without creating new roles. It is computed in OKLab space.
- **Contrast**: the inspector warns when a role and its contrast color do not reach 4.5:1, the WCAG AA level.

`ColoredGraphic` applies a role to any `Graphic`. If the palette changes, it changes color with a transition.

## Icons

Add **IconProcessor** to a TMP text and write the tags in the text:

```
<icon=home> Home      <icon=mdi:account-circle> Profile      <icon=house>
```

- The default set is **Material Design Icons 7.4.47**, with about 7,400 icons.
- Names accept `-` or `_` interchangeably and are case-insensitive. Aliases are also accepted, such as `house` for `home`.
- **Window > HarryTools > UI > Icon Browser** opens the browser:
  - Search by name, alias or tag and filter by set.
  - A click copies the tag to the clipboard.
  - A double click adds it to the selected TMP text.
- **Window > HarryTools > UI > Icon Set Importer** creates new sets from a TTF font and its icon list. It accepts the Material Design Icons `meta.json` and the Google Material Symbols `codepoints` file. Only use fonts with a free license. The new set is used with `<icon=id:name>`.

## Procedural graphics

- **RectangleGraphic** draws SDF rounded rectangles:
  - Gradient fill.
  - Border and outline, which can have a gradient.
  - Outer shadow, with offset.
  - Inner shadow.
  - Emboss.
  - Respects **RectMask2D** softness.
- **GlowGraphic** draws glows.

The newer options (outline gradient, inner shadow and shadow offset) use their own material, but only on the graphics that enable them. The rest are still batched in the same draw call.

Roundness can follow the palette style: Button, Panel, Input or Item.

## Themed controls

| Component | What it does |
|---|---|
| **Colored Graphic** | Applies a palette role to a `Graphic`. `SetColor(ColorInfo)` changes it from code |
| **Palette Provider** | Another palette for its children |
| **Button Element** | Button on a Rectangle Graphic, with colors for normal and hover, scale when pressed and the events **On Click Unity** and `onClick` |
| **Themed Toggle** | Colors for the on and off states of a toggle |
| **Hide Parent View** | Hides the view it is in when clicked. With **Pass Through**, the click also reaches what is behind |

## Tests

The EditMode and PlayMode tests are in `Tests/`. To run them, add the package to `testables` in the project manifest.
