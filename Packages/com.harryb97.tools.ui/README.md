# UI

UI system for uGUI:

- Layered views (Views, Popups and Overlays).
- Color palette with themes.
- Icons inside TMP texts.
- Procedural graphics: rounded rectangles with outline, shadows and gradients.

Replaces the old `popups`, `views`, `overlays` and `uicanvas` packages.

## Installation

1. Install **PrimeTween** before the package. OpenUPM only has 1.3.3 and the dependency requires 1.5.0 or later, so use one of these two options:
   - From the Asset Store: after importing it, select `Assets/Plugins/PrimeTween/PrimeTweenInstaller.asset` and press **Install**. That adds `"com.kyrylokuzyk.primetween": "file:../Assets/Plugins/PrimeTween/internal/com.kyrylokuzyk.primetween-<version>.tgz"` to `manifest.json`. Importing the asset alone is not enough.
   - From the author's npm registry: scope `com.kyrylokuzyk`, URL `https://registry.npmjs.org`. In that case remove `com.kyrylokuzyk` from the OpenUPM registry scopes if the CLI adds it.
2. Install the package from [OpenUPM](https://openupm.com/packages/com.harryb97.tools.ui/). The CLI also adds UniTask and the `com.harryb97.*` packages it depends on:

   ```sh
   openupm add com.harryb97.tools.ui
   ```

To install it from a git URL you also have to add its dependencies, because Unity does not resolve them in that case. UniTask (`com.cysharp.unitask`) is installed from OpenUPM:

```json
"com.harryb97.tools.ui": "https://github.com/HarryB977/HarryTools.git?path=/Packages/com.harryb97.tools.ui#ui/1.0.2",
"com.harryb97.tools.logger": "https://github.com/HarryB977/HarryTools.git?path=/Packages/com.harryb97.tools.logger#logger/1.0.1",
"com.harryb97.tools.domainreload": "https://github.com/HarryB977/HarryTools.git?path=/Packages/com.harryb97.tools.domainreload#domainreload/1.0.2",
"com.harryb97.tools.serializereferences": "https://github.com/HarryB977/HarryTools.git?path=/Packages/com.harryb97.tools.serializereferences#serializereferences/1.0.2",
"com.harryb97.harryutils": "https://github.com/HarryB977/HarryUtils.git#2.0.1",
"com.cysharp.unitask": "2.5.10"
```

## Views

### Setting up the UI

Create the `UIRoot` from **GameObject > HarryTools > UI Root**. It contains a full-screen Canvas and the three layers:

| Layer | Purpose | Order |
|---|---|---|
| **Views** | Screens you navigate between | bottom |
| **Popups** | Small windows, with a queue and a dimmed backdrop | middle |
| **Overlays** | Things that cover everything, such as a loading screen. Only one is active at a time | top |

There can only be **one active `UIRoot`**. If another one appears, a console warning is logged and it is ignored. Put it in the boot or persistent scene, or enable *Dont Destroy On Load*.

### Creating a view

A view is a prefab whose root has a component that inherits from `View`. `View` automatically adds `Canvas`, `CanvasGroup` and `GraphicRaycaster`.

```csharp
using HarryTools.UI;

public class InventoryView : View {
    [SerializeField] private TMPro.TMP_Text title;

    public InventoryView Setup(string _title) {
        title.text = _title;
        return this;
    }
}
```

Add the prefabs to a **View Collection** (**Create > HarryTools > UI > View Collection**). The collection can find them on its own in the folders you specify. Assign the collection to the `UIRoot`. You can also place views directly inside a layer in the scene: they are hidden on start and shown like any other view.

### Showing and hiding

```csharp
UI.Show<InventoryView>().Setup("Backpack");  // Views layer
await UI.ShowAsync<ShopView>();              // waits until it is instantiated and has finished entering
UI.Hide<InventoryView>();                    // searches every layer
view.Hide();                                 // from the view itself; can be assigned to a button
await UI.WaitUntilHidden<InventoryView>();

UI.Views.Show<MapView>();
UI.Popups.Show<ConfirmPopup>().Setup("Quit?");
UI.Overlays.Show<FadeOverlay>();
UI.Overlays.Hide();                          // hides the active overlay

UI.ViewShown += _view => Debug.Log(_view.name);
```

Within a layer, only the top view receives input. With **Cull Views Behind**, views behind it stop rendering. To react to state changes, override `OnShown`, `OnHidden`, `OnBecomeForeground` and `OnBecomeBackground`.

### Lifetime

Hiding a view **disables its `Canvas`**, not the GameObject. It does not rebuild the layout or call `OnEnable` or `OnDisable`, so hidden views cost little more than memory.

| Lifetime | When it is created | When hidden |
|---|---|---|
| **Cached** (default) | The first time it is shown | Kept |
| **Preloaded** | When the `UIRoot` starts, or with `await UI.PreloadAsync<T>()` | Kept |
| **Transient** | Every time it is shown | Destroyed |

Use **Preloaded** for heavy or frequently used views. They are preloaded in their **Default Layer**, which is also the layer where `view.Show()` shows the view when it does not belong to any layer yet. So a preloaded loading screen should have *Default Layer = Overlays*.

`ShowAsync` and `PreloadAsync` instantiate with `InstantiateAsync`, which spreads the cost over several frames. If they are cancelled, they leave no stray instances.

### Popups

- A popup with **Respect Queue** waits its turn if another one is already visible. `Show` returns the instance immediately, so you can call `Setup` even while it is still queued.
- There can be several popups of the same type with different data.
- The dimmed backdrop appears with the first popup. Clicking it hides the top popup, unless that popup has **Hide On Backdrop Click** disabled.
- `UI.Popups.HideAll()` hides every popup and clears the queue.

### Loading screens with `ShowWhile`

```csharp
await UI.Overlays.ShowWhile<LoadingOverlay>(SceneManager.LoadSceneAsync("Level"));
await UI.Overlays.ShowWhile<LoadingOverlay>(LoadDataAsync());
int coins = await UI.Overlays.ShowWhile<LoadingOverlay, int>(CountCoinsAsync());

// With progress: if the overlay implements IProgress<float>, it receives what the process reports
await UI.Overlays.ShowWhile<LoadingOverlay>(async (progress, ct) => {
    for (int i = 0; i < 10; i++) {
        await LoadPart(i, ct);
        progress.Report((i + 1) / 10f);
    }
});
```

The overlay is always hidden when the task ends, also if the task throws or is cancelled. The exception still reaches the caller of `await`. With an `AsyncOperation`, the overlay receives `operation.progress` every frame.

### Transitions

The view's **Transition** field selects the animation, which uses PrimeTween with unscaled time:

- **Fade**: opacity.
- **Slide**: enters from one side and exits towards another.
- **Scale**: scale.
- **Parallel**: several transitions at once.

If a view is hidden while it is entering, the enter animation is cancelled. For a custom animation, implement `IViewTransition` or override `OnEnterTransition` and `OnExitTransition` in the view.

## Color palette

Create a palette with **Create > HarryTools > UI > Color Palette** and assign it to the `UIRoot`. To use a different palette only in one branch of the hierarchy, add a `PaletteProvider`. If there is no provider, the package's default palette is used.

- **Built-in roles**: Background, Surface, Accent, Success, Warning, Danger, Black, White and Muted. Each one has its contrast color for the text on top of it.
- **Custom roles**: add the ones you need in *Custom Roles*, for example "Gold" or "Epic". They are stored by id, so you can rename them without breaking anything.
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

## Samples

They are imported from the Package Manager:

- **HeroUI**: themed templates for buttons, toggles, inputs, panels, separators and sliders; a dialog view; and the `LoadingOverlay` loading screen, ready for `ShowWhile`.
- **Demo**: scene with the three layers, two queued popups and a load with a progress bar.

## Tests

The EditMode and PlayMode tests are in `Tests/`. To run them, add the package to `testables` in the project manifest.
