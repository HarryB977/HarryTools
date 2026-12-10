# Local Data

Saves and loads objects as JSON files in `Application.persistentDataPath`, using `JsonUtility`.

## Installation

```sh
openupm add com.harryb97.tools.localdata
```

## Usage

```csharp
using HarryTools.LocalData;

[Serializable]
public class SaveData {
    public int coins;
    public string playerName;
}

bool _created = await LocalDataSystem.SaveData(data, "Saves", "Slot1");        // false if the file already exists
bool _written = await LocalDataSystem.OverwriteData(data, "Saves", "Slot1");   // creates or overwrites
SaveData _data = await LocalDataSystem.LoadData<SaveData>("Saves", "Slot1");   // default if it does not exist or cannot be read
bool _removed = await LocalDataSystem.RemoveData("Saves", "Slot1");

bool _exists = LocalDataSystem.CheckData("Saves", "Slot1");
bool _dirExists = LocalDataSystem.CheckDirectory("Saves");
```

The snippet above saves to `{persistentDataPath}/Saves/Slot1.json`. The folder is created on write if it does not exist. The async methods return `UniTask`.

## Limitations

- `JsonUtility` rules apply: the type has to be `[Serializable]` and only public fields or fields with `[SerializeField]` are saved. Fields missing from the file keep their default value.
- `.dat` saves from 1.x versions are not read.
- If writing or deleting fails, an error is logged and `false` is returned. If reading fails, a warning is logged and `default` is returned.

## Sample

**Local Data Sample**, from *Package Manager > Local Data > Samples*: a `LocalDataManager` component with the *Load Local Data*, *Save Local Data* and *Remove Local Data* options in its context menu, which work on the `TestData` class.
