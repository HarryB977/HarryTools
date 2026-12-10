# Localization

Layer over Unity's localization package (`com.unity.localization`). It initializes the system, keeps the tables of the current language and looks up texts and sprites by key. It includes components for TMP texts and for a language selector.

## Installation

```sh
openupm add com.harryb97.tools.localization
```

## Usage

```csharp
using HarryTools.Localization;

await LocalizationSystem.Initialize();       // language chosen by Unity's Startup Selectors
await LocalizationSystem.Initialize("es");   // forces a language by its code

LocalizationSystem.OnInitalize += () => { };
LocalizationSystem.OnSelectedLocaleChanged += () => { };

LocalizationSystem.ChangeLocale("en");       // also accepts a Locale or an index into AllLocales
```

State: `Initialized`, `CurrentLocale`, `AllLocales` and `GetCurrentLocaleIndex`.

### Texts and sprites

```csharp
string _title = LocalizationSystem.GetString("menu_title");
string _score = LocalizationSystem.GetString("score_label", 120);   // strings marked as smart
int _count = LocalizationSystem.GetStringsCount("tutorial_");      // keys that contain the text
Sprite _icon = await LocalizationSystem.GetSprite("shop_icon");    // asset table, loaded through Addressables

string _key = LocalizationSystem.GetLocalizedStringKey(localizedString);
```

`GetString` looks for the key in every string table and returns `""` if it does not find it. `GetSprite` returns `null`. They must be called after `Initialize`.

## Components

### Localization Text

Sets the text of a `LocalizedString` on a `TextMeshProUGUI`. It updates it in `Start` (waiting for `LocalizationSystem` to be initialized) and every time the language changes.

- **Key**: the `LocalizedString`.
- **Initialize On Start**: has no effect in the current code.
- **Mesh Label**: the TMP text. It is filled automatically with the one on the same object when the component is added.

To change the key from code: `SetKey(LocalizedString)`.

### Language selector

- **Localization Select Language**: when localization initializes, it instantiates an **Item** inside **Content** for each available language.
- **Localization Select Language Item**: the prefab for each language.
  - **Label**: TMP text with the native name of the language.
  - **Flag**: `Image`, not used in the current code.
  - **Check**: `Image` that is enabled on the selected language.

  Assign `Call_OnSelectLocal()` to a button's `OnClick` to select that language.

## Flags

Create the asset from **Assets > Create > HarryTools > Localization > Localization Config**:

- **Default Flag**: sprite (Addressable) used if the language is not in the list.
- **Flags**: `Locale` + sprite (Addressable) pairs.

`LocalizationConfig` is not loaded automatically: assign the instance before using it.

```csharp
LocalizationConfig.SetInstance(config);
Sprite _flag = await LocalizationConfig.Instance.GetFlag(LocalizationSystem.CurrentLocale);
```

## Limitations

- The sprites from `GetSprite` and `GetFlag` are loaded with Addressables and the package does not release their handles.
- In the Editor the static state is reset when entering Play Mode, even if domain reload is disabled.
