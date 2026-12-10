# Addressables Tool

Static methods over Addressables to load and instantiate assets by label, address, `AssetReference` or `IResourceLocation`. Each load returns the asset together with its handle so it can be released.

## Installation

```sh
openupm add com.harryb97.tools.addressablestool
```

## Usage

```csharp
using HarryTools.AddressablesTool;

await AddressableSystem.Initialize();
await AddressableSystem.UpdateCatalogs();   // checks for new remote catalogs and applies them
```

`UpdateCatalogs` is meant for when the option to update catalogs manually is enabled in the Addressables settings.

### Loading

```csharp
(Sprite _icon, AsyncOperationHandle<Sprite> _handle) = await AddressableSystem.LoadAsset<Sprite>("UI/Icon");
// ...
Addressables.Release(_handle);

(IList<AudioClip> _clips, AsyncOperationHandle<IList<AudioClip>> _clipsHandle) =
    await AddressableSystem.LoadAssets<AudioClip>(addresses, _clip => Debug.Log(_clip.name));
```

`LoadAsset` accepts an address, an `AssetReference` or an `IResourceLocation`. `LoadAssets` accepts a collection of any of them and an optional per-asset callback. If the load fails, the asset is `default` but the handle is still returned.

### Instantiating

```csharp
(GameObject _enemy, AsyncOperationHandle<GameObject> _handle) =
    await AddressableSystem.InstantiateAsset("Enemies/Goblin", _position, _parent, Quaternion.identity);
// ...
Addressables.ReleaseInstance(_enemy);
```

Like `LoadAsset`, it accepts an address, an `AssetReference` or an `IResourceLocation`.

### By labels

```csharp
// Union of the labels. null if there are no assets
IList<IResourceLocation> _locations = await AddressableSystem.GetAssetsLocations("Enemies", "Bosses");

AddressableGroup<GameObject> _group = await AddressableSystem.CreateAddressableGroup<GameObject>("Enemies");
if (_group.Count > 0) {
    await _group.LoadAllAssets(_prefab => Debug.Log(_prefab.name));
    foreach (GameObject _prefab in _group.Assets) { }

    _group.ReleaseAssets();
}
```

`AddressableGroup<T>` exposes `Count`, `Locations`, `Assets` and `OperationHandle`.

## Limitations

- The default rotation of `InstantiateAsset` is `default(Quaternion)` (0, 0, 0, 0), not `Quaternion.identity`. Always pass it.
- `CreateAddressableGroup` returns `null` if no label is passed. If no asset has the label, the group has a `Count` of 0 and `LoadAllAssets` must not be called.
