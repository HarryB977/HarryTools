# HarryTools ProBuilder Extensions

Puts textures on your ProBuilder walls, floors and frames automatically, without adjusting the UVs by hand.

- Select faces, press one button, and each one takes the part of the texture that best fits its size.
- Create that texture from two normal ones, for example paint over brick, with worn edges included.
- Change the look of a whole room by changing only its material.

Everything is done in the editor. There is no code to write.

## How it works

The technique is called **hotspot**. Instead of repeating a texture, you use one divided into rectangles: some long for baseboards, some tall for walls, some square for tiles. Each rectangle has its edges already drawn.

For each face, the tool looks for the rectangle with the most similar shape and size. That is why the edges of the wall match the edges of the texture.

There are three kinds of files:

| File | What it is |
|---|---|
| **Hotspot Layout** | How the texture is divided: only the rectangles, without an image. The package includes five |
| **Hotspot Recipe** | The ingredients to create a texture: a layout, two images and how worn it is |
| **Hotspot Texture** | The result that is used on the faces. The recipe creates it for you |

## Installation

You need Unity 6000.0 or later, a project with URP and the [OpenUPM CLI](https://openupm.com/docs/getting-started-cli.html). From your project folder:

```sh
openupm add com.harryb97.tools.probuilderextensions
```

This also installs ProBuilder. To install it by git URL instead, see the [reference](REFERENCE.md#installing-by-git-url).

Without URP you can also put textures on the faces, but not create them with the recipe.

## Getting started

At the end of these steps you will have a wall with its texture fitted. You need two textures that can be repeated, for example paint and brick.

### 1. Create the texture

1. Use **Create > HarryTools > ProBuilder Extensions > Hotspot Recipe**, call it `PaintedWall` and open it with a double click.
2. In **Layout**, choose **Walls**. If it does not appear in the list, press the eye icon of the search window to see the files of the packages.
3. In the top layer, drag the paint to **Albedo**. It is what is seen on almost all the wall.
4. In the bottom layer, drag the brick to **Albedo**. It is what is seen where the paint is worn.
5. In both, write in **Tile Size** how many meters one repetition of the image covers. If the photo of the brick shows 1 meter of wall, write `1`.
6. Press **Generate**.

A folder called `PaintedWall` appears next to the recipe. The important files are `PaintedWall`, the material, and `PaintedWall Hotspot`, the **Hotspot Texture**.

### 2. Put the material on the object

Drag the `PaintedWall` material to your ProBuilder object. It looks wrong for now: the whole texture is on each face.

### 3. Fit the faces

1. Select the object, enter the edit mode of ProBuilder and choose the face mode.
2. Select the faces of the wall.
3. Right click on the scene and choose **Hotspot Selection**. It is also in the ProBuilder toolbar.
4. In the small window that appears, choose `PaintedWall Hotspot` as the texture. You only have to choose it the first time.

Each face takes its rectangle. If you do not like the one it got, press **Hotspot selection** again to get a different one.

## Which layout to choose

| Layout | Use it for |
|---|---|
| **Walls** | Walls 2.6 meters high and half walls |
| **Floors** | Wooden planks, tiles and slabs |
| **Trims** | Baseboards and moldings |
| **Frames** | Door and window frames |
| **Generic** | Everything else |

They are in `Packages/HarryTools ProBuilder Extensions/Layouts`. Normally, a room has a material for each one: walls, floor, trims.

## Adjust the faces

The same window has these options:

| Option | What it does |
|---|---|
| **Allow Rotation** | Can turn the texture 90° if it fits better that way. Uncheck it for walls |
| **Allow Mirror** | Can flip it, so that equal faces do not look the same |
| **Scale Tolerance** | How different the size of the rectangle and the face can be |
| **Preserve Aspect** | Does not stretch the texture |
| **Random Tolerance** | With a higher value there is more variety, and the rectangles fit a bit worse |

With the buttons **Rotate** and **Flip** you turn or flip the selected faces by hand.

## Change how worn it looks

In the recipe, the **Wear** section controls the edges. The preview on the right changes while you move the values, and at the end you press **Generate** again.

| Field | What it does |
|---|---|
| **Style** | **Cracks** for plaster and tiles, **Bites** for metal and chipped paint, **None** for clean edges |
| **Intensity** | How much damage there is |
| **Edge Width** | Width of the edge where the bottom layer is seen |
| **Seed**, in the variation section | Another number gives you another pattern |

Start with **Style** and **Intensity**. The rest of the fields are in the [reference](REFERENCE.md#recipe).

## Change the look of a whole room

Two recipes with the same **Layout** have the rectangles in the same place. So you can create a `CleanWall` and an `OldWall`, both with **Walls**, and change one material for the other. You do not have to fit the faces again.

## Use a texture that you already have

If you downloaded a hotspot texture, you do not need a recipe:

1. Use **Create > HarryTools > ProBuilder Extensions > Hotspot Texture** and drag the image to **Target**.
2. Open it with a double click and draw its rectangles: drag with the left button to create one, and right click to delete it.
3. Put a material with that image on your object, and continue with the step [Fit the faces](#3-fit-the-faces).

## If something does not work

**`Hotspot UV: select a Hotspot Texture with a texture and at least one rect.`** You have not chosen the **Hotspot Texture** in the window, or it has no rectangles drawn.

**`Hotspot UV: ... face(s) had no patch within the scale tolerance and used the closest one.`** The face is much bigger or smaller than all the rectangles. Divide it into several faces, use another layout or increase **Scale Tolerance**.

**Hotspot Selection is disabled.** There are no faces selected. Check that you are in the face mode of ProBuilder.

**The faces show the wrong part of the texture.** The material of the object is not the one that belongs to that **Hotspot Texture**.

**The bricks are too big or too small.** Change **Tile Size** in the recipe and press **Generate**.

**The bricks are cut at the edge.** Check **Align To Patches** in that layer.

**`The top layer has no albedo; it will be plain white.`** Drag an image to **Albedo** in that layer.

**`shader '...' not found; the material was not created. Is URP installed?`** The recipe needs a project with URP.

## More

The [reference](REFERENCE.md) has every option of the recipe, how to create your own layouts and what each generated file contains.
