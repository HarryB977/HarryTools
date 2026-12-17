# HarryTools Prefab Lightmaps

Lets a prefab keep its baked lighting, so it looks well lit in any scene where you create it.

Unity stores the baked lighting in the scene, not in the prefab. If you bake a room and then create it with `Instantiate`, it appears without its light and its shadows. With this package you bake the prefab once, and each copy already comes with its lighting.

> **Beta:** the API may still change before 1.0.0.

## Do you need it?

| Your case | What to use |
|---|---|
| The scene is always the same | The normal baking of Unity. You do not need this package |
| You create rooms or pieces while playing, for example in a random map | This package |
| All your lights are realtime | Nothing: there is nothing to bake |

**What the package does not include:** light probes. The baked light illuminates the prefab, but not the characters that move through it.

## Installation

You need Unity 6000.0 or later and the [OpenUPM CLI](https://openupm.com/docs/getting-started-cli.html). From your project folder:

```sh
openupm add com.harryb97.tools.prefablightmaps@1.0.0-beta.2
```

This also installs the other packages it depends on. To install it by git URL instead, see the [reference](REFERENCE.md#installing-by-git-url).

## Getting started

At the end of these steps you will have a prefab that keeps its lighting. You do not need code.

### 1. Prepare the objects

Open the prefab and check two things in the objects that have to receive the light: walls, floor, furniture...

1. In the **Mesh Renderer**, check **Contribute Global Illumination**.
2. Select their 3D model in the project folder, check **Generate Lightmap UVs** in the **Model** tab and press **Apply**. The cube, the sphere, the capsule and the cylinder of Unity do not need it. For the floor, use a flat cube instead of a **Plane**, which does not have those UVs.

Then select the lights of the prefab and set **Mode** to **Baked**, or to **Mixed** if they also have to cast shadows of the objects that move.

### 2. Add the component

On the root of the prefab, press **Add Component > Prefab Lightmaps**, and save the prefab.

If something is missing in the previous step, the inspector tells you which object it is. Press **Select** to go to it.

### 3. Bake

Press **Bake** in the component and wait for it to finish. A folder with the name of the prefab appears next to it, with its textures. Do not move them by hand.

To bake several prefabs, select them all and press **Bake** once.

### 4. Create it

Nothing special is needed. The lighting is applied by itself:

```csharp
// RoomSpawner.cs
using UnityEngine;

public class RoomSpawner : MonoBehaviour {
    [SerializeField] private GameObject m_roomPrefab;

    // Call it when the room has to appear
    public void Spawn() {
        Instantiate(m_roomPrefab, transform.position, transform.rotation);
    }
}
```

You see the lighting only in Play. If you drag the prefab to a scene, in the editor it looks without its light, and it is normal.

## When you change the prefab

If you move an object, a wall or a light, the inspector says `The prefab changed since it was baked. Bake again.` Press **Bake** again. The textures keep their names, so nothing breaks.

## Add light from outside the prefab

When baking, the prefab is alone: there is no sky or sun. If it needs them:

1. Create a scene only with that light: the sun, the sky, the ambient light.
2. Drag it to **Bake Environment** in the component.
3. Press **Bake**.

That scene is only used to bake. You can use the same one for all your prefabs, so that they match.

## Change the quality

By default, the package uses values that work for most cases. To choose your own:

1. Create **Create > Lighting Settings** in your project folder.
2. Change what you need. **Lightmap Resolution** is the most important one: with a higher value there is more detail, and it takes longer and uses more memory.
3. Drag it to **Lighting Settings** in the component.

## Apply the lighting from code

Uncheck **Apply On Enable** if you want to decide the moment:

```csharp
// Room.cs
using HarryTools.PrefabLightmaps;
using UnityEngine;

public class Room : MonoBehaviour {
    [SerializeField] private PrefabLightmaps m_lightmaps;

    // Call it when the room has to be lit
    public void TurnOn() => m_lightmaps.Apply();

    // Call it when it is no longer needed
    public void TurnOff() => m_lightmaps.Release();
}
```

You do not need to call `Release` when destroying the object: it is done by itself.

If your scripts are inside an assembly definition, add `HarryTools.PrefabLightmaps` to its references.

## If something does not work

**In the editor it looks good, but not in the build.** Go to **Project Settings > Graphics > Lightmap Modes**, choose **Custom** and check the modes that you use: **Baked Directional**, and **Baked Shadowmask** if you have **Mixed** lights. If not, Unity removes from the game what it does not see in your scenes.

**`'...' is not marked Contribute GI, so it gets no lightmap.`** Check **Contribute Global Illumination** in that object.

**`The mesh of '...' has no lightmap UVs (UV2).`** Check **Generate Lightmap UVs** in its 3D model.

**`'...' is Batching Static.`** In the **Static** menu of that object, uncheck **Batching Static**. It is not compatible with prefabs created while playing.

**The prefab is black.** It has no **Baked** or **Mixed** lights, and there is no **Bake Environment**.

**Bake is disabled.** You are in Play, or the prefab has changes that are not saved.

**It asks me to save the scenes.** To bake, it has to close the open scenes for a moment. It opens them again at the end.

**The characters look dark inside.** The package does not include light probes. Use a **Mixed** or **Realtime** light for them.

## More

The [reference](REFERENCE.md) has every detail: how to bake using the open scenes, prefabs inside other prefabs, variants, memory and limitations.
