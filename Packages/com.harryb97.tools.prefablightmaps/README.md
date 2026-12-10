# HarryTools Prefab Lightmaps

Per-prefab baked lightmaps. Unity stores baked lighting per scene, so a prefab instantiated at runtime loses its lightmaps. This package bakes a prefab's lighting once, stores the result next to the prefab and applies it to every instance that is created, in any scene:

- `PrefabLightmaps` component on the prefab root, with a **Bake** button in its inspector.
- Textures are saved in a folder next to the prefab, with fixed names so their GUIDs do not change when baking again.
- Instances of the same bake share their entries in `LightmapSettings.lightmaps`; the last one destroyed releases them.
- Applying and releasing are synchronous and write the lightmap list only once.
- Supports nested prefabs, prefab variants and baked additive scenes.

> **Beta:** the API may still change before 1.0.0.

## Installation

Install the package from [OpenUPM](https://openupm.com/packages/com.harryb97.tools.prefablightmaps/). The CLI also adds the `com.harryb97.*` packages it depends on:

```sh
openupm add com.harryb97.tools.prefablightmaps@1.0.0-beta.1
```

To install it by git URL, its dependencies have to be added too, because Unity does not resolve them in that case:

```json
"com.harryb97.tools.prefablightmaps": "https://github.com/HarryB977/HarryTools.git?path=/Packages/com.harryb97.tools.prefablightmaps#prefablightmaps/1.0.0-beta.1",
"com.harryb97.tools.logger": "https://github.com/HarryB977/HarryTools.git?path=/Packages/com.harryb97.tools.logger#logger/1.0.3",
"com.harryb97.tools.domainreload": "https://github.com/HarryB977/HarryTools.git?path=/Packages/com.harryb97.tools.domainreload#domainreload/1.0.3"
```

Requires Unity 6000.0 or later.

## Prefab setup

Add the `PrefabLightmaps` component to the prefab root (or to the part of the prefab that is baked). There can only be one per GameObject. Its settings:

| Field | What it is |
|---|---|
| **Lighting Settings** | Unity `LightingSettings` asset used for baking. It can be shared between prefabs. If empty, the package's default values are used: baked GI without realtime GI, Progressive GPU lightmapper (Unity falls back to CPU if there is no suitable GPU), Shadowmask as mixed mode, directional lightmaps, resolution of 20 texels per unit, max size 1024 and normal quality compression. |
| **Bake Environment** | Optional scene used as the bake base: it provides lights that are not part of the prefab, the sky and the ambient light. Several prefabs can share it. Its contents do not travel with the prefab. |
| **Apply On Enable** | On by default. Applies the lighting in `OnEnable`. If turned off, `Apply()` has to be called. |

The bake data (lightmaps, renderers, lights, lightmap mode and fingerprint) is serialized in the prefab and is read-only in the inspector.

To receive a lightmap, a renderer needs the **Contribute GI** flag and lightmap UVs on its mesh.

## Bake

The **Bake** button in the inspector bakes the selected prefab. There are no global menus: everything is done from the inspector.

1. Saves the open scene setup and asks to save the scenes that have changes. If the dialog is cancelled, nothing is baked.
2. Creates a temporary scene saved in `Assets/__PrefabLightmapsBake__/`: a copy of the environment scene, or an empty scene if there is no environment.
3. Instantiates the prefab at the origin, with no rotation and scale 1, and starts Unity's async bake with its progress bar. It can be cancelled.
4. When it finishes, reads the indices and offsets of each renderer, the state of each light and the textures used.
5. Copies the textures to `<prefab folder>/<PrefabName>/`, with the same import settings, and writes the data to the component on the prefab asset.
6. Deletes the temporary scene and its folder and restores the open scenes.

If the bake fails or is cancelled, the prefab keeps its previous bake. A bake in which no renderer receives a lightmap counts as a failure: nothing is written and the prefab keeps its previous bake.

- **Environment lights:** they do not exist in the game, so they only contribute baked lighting. Mixed lights in the environment are baked as Baked and Realtime ones contribute nothing. Mixed lights on the prefab itself stay Mixed, with their shadowmask data.
- **Multi-selection:** the inspector supports multi-editing. With several prefabs selected, **Bake** queues them and they are baked one after another, each with its own temporary scene.
- **Prefab Mode:** with unsaved changes in Prefab Mode, **Bake** is disabled until the prefab is saved. The bake temporarily closes Prefab Mode and reopens it when it finishes.
- **Play Mode:** **Bake** and **Bake From Open Scenes** are disabled in Play. Entering Play during a bake cancels it and restores the scenes, unless the dialog to save modified scenes is cancelled: in that case the open scenes are left as they are.
- **Untitled scenes:** an unmodified Untitled scene is replaced by a new default scene when the bake finishes. With several scenes open, the Untitled scene is not restored.
- **Unsaved changes at the end:** if, when a bake finishes, there are scenes with unsaved changes other than the temporary one, you are asked to save them. If that dialog is cancelled, the open scenes are left as they are, without restoring the ones from before the bake, and the rest of the queue is cancelled.
- **Recovery:** if the Editor closes or recompiles in the middle of a bake, the temporary folder is deleted with a warning on return and the saved scenes are restored.

### Bake From Open Scenes

Only visible on a prefab instance placed in a scene. Bakes the open scenes as they are, without a temporary scene or restoring, and writes the result to the prefab asset of that instance, like the normal bake. Useful for setting up the environment by hand. Since the result goes to the prefab's folder, a single scene can serve several prefabs.

- Rewrites the lighting data of the open scenes.
- Bakes with the lighting of the open scenes. The inspector's up-to-date status, however, compares against the component's own **Lighting Settings** and **Bake Environment**.
- Rejects instances with added or removed objects or components. Apply or revert those overrides before baking.

## Texture folder

Textures are saved in `<prefab folder>/<PrefabName>/` with the names `<PrefabName>_Lightmap-<i>_light`, `_dir` and `_shadowmask`, with the extension of the source file. Baking again overwrites the same files, so their GUIDs and the references pointing to them (Addressables included) are kept. Leftover files, if the new bake produces fewer lightmaps, are deleted.

## Runtime behavior

- **Apply:** registers the lightmaps, assigns the index and `lightmapScaleOffset` to each renderer and `bakingOutput` to each light, all in the same frame and with a single write to `LightmapSettings.lightmaps`. Calling `Apply()` several times does nothing. A destroyed renderer or light is skipped.
- **Sharing:** entries are identified by their color texture. If the lightmap is already in the list, because another instance added it or a scene put it there, its index is reused and it is not duplicated. The list is never reordered or compacted: the gaps the package leaves are reused, and its own gaps left at the end are trimmed.
- **Release:** `OnDestroy` calls `Release()`. When the last instance using an entry lets go of it, the entry becomes an empty `LightmapData` and the texture is no longer referenced. Gaps are reused, and the package's own gaps left at the end of the list are trimmed. Scene lightmaps are never removed. Disabling an instance does not release, so pooling stays cheap.
- **Never-activated objects:** Unity does not call `OnDestroy` on an object that was never active. If `Apply()` is called on one of them, `Release()` has to be called before destroying it.
- **Scene changes:** loading or unloading scenes can rewrite `LightmapSettings.lightmaps`. The package checks this when scenes are loaded and unloaded and when the active scene changes, and if any index changed, it reapplies the live instances.
- **Lightmap mode:** if the lightmap list is empty before applying, `LightmapSettings.lightmapsMode` switches to the bake's mode. If it already has lightmaps in another mode, nothing changes and a warning is logged once per active scene and bake.
- **Missing textures:** if a bake texture is not available at runtime, a warning is logged once per component, nothing is applied and no exception is thrown.
- **Profiler:** `PrefabLightmaps.Apply` and `PrefabLightmaps.Release` markers.

## Instances in baked scenes and Apply On Enable

If an instance placed by hand in a scene also received a lightmap in that scene's bake, with **Apply On Enable** on the prefab's bake takes priority. With **Apply On Enable** off, the instance keeps the scene's lighting until `Apply()` is called.

## Nested prefabs and variants

- Each renderer and each light belongs to the nearest `PrefabLightmaps` above it, including the one on its own GameObject. This way two components never apply to the same renderer.
- When baking the outer prefab, the data of an inner prefab with its own component is written as an override of that nested instance inside the outer asset. The inner prefab asset is not touched, and when instantiated on its own it keeps its own bake.
- A variant inherits the base prefab's bake as long as it is not baked on its own. If it is baked, its data is saved in the variant and its textures in its own folder.

## Inspector warnings

- The object is not part of a prefab.
- The prefab has no bake data.
- **Outdated bake:** something the bake depends on changed (meshes, materials, transforms, Contribute GI, Receive GI and Scale In Lightmap of the renderers, the prefab's lights, the `LightingSettings` asset or the environment scene). It detects the usual changes; it does not aim to be exact.
- Bake textures are missing.
- Renderers without Contribute GI or without lightmap UVs: they do not receive a lightmap.
- Renderers with Batching Static: static batching breaks the lightmaps of the instances.
- Last bake report: warnings from the environment lights and other bake steps. It is kept in Editor memory, per prefab.

## Builds

The package does not reassign shaders. Two things to keep in mind:

- **Variant stripping:** in **Project Settings > Graphics > Lightmap Modes**, use **Custom** and keep enabled the lightmap modes your bakes use (directional, shadowmask). With **Automatic**, Unity decides based on the scenes included in the build and can strip variants that only the prefab instances use.
- **First variant compilation:** to avoid the hitch on the first appearance of each variant, especially on mobile, add the lightmap variants to a `ShaderVariantCollection` and warm it up (`ShaderVariantCollection.WarmUp`) before instantiating.

## Limitations

- **No light probes:** the package does not store or apply light probe data.
- **No edit mode preview:** the component does not use `[ExecuteAlways]`. An instance placed by hand shows without its lighting outside Play, because Unity overwrites lightmaps assigned in edit mode when it reloads the lighting data.
- **Static batching:** breaks the lightmaps of instantiated pieces. A prefab's renderers must not be Batching Static.
- **Terrain** is not supported.
