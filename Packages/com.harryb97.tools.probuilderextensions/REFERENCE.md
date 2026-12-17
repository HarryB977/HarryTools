# HarryTools ProBuilder Extensions: reference

Every rule and detail of the package. To learn how to use it, start with the [guide](README.md).

- [Installing by git URL](#installing-by-git-url)
- [Hotspot UV](#hotspot-uv)
- [Hotspot Selection options](#hotspot-selection-options)
- [Hotspot Layout](#hotspot-layout)
- [Built-in layouts](#built-in-layouts)
- [Hotspot texture generator](#hotspot-texture-generator)
- [Recipe](#recipe)
- [Outputs](#outputs)

## Installing by git URL

```json
"com.harryb97.tools.probuilderextensions": "https://github.com/HarryB977/HarryTools.git?path=/Packages/com.harryb97.tools.probuilderextensions#probuilderextensions/1.2.3"
```

Requires Unity 6000.0 or later and ProBuilder 6 (`com.unity.probuilder`), which comes from the Unity registry. The texture generator requires URP.

## Hotspot UV

Assigns each selected face the rectangle (*patch*) of a *hotspot* atlas that best fits its aspect ratio and its world size.

1. Create a **Hotspot Texture**: `Create > HarryTools > ProBuilder Extensions > Hotspot Texture`. There are two ways to define its patches:
   - Assign it a **Hotspot Layout** (recommended; this is what the generator does).
   - Without a layout: assign it the atlas texture and draw the rectangles in pixels.
2. Open it with a double click (or `Tools > HarryTools > ProBuilder Extensions > Hotspot Rect Creator`) to draw or edit the patches.
   - Left click and drag: create · Left click: select · Right click: delete · Middle button: pan · Wheel: zoom
3. Assign the objects a material with that same texture.
4. In ProBuilder, select faces and use **Hotspot Selection** (in the ProBuilder toolbar, the scene context menu or `Tools > HarryTools > ProBuilder Extensions > Hotspot Selection`).

## Hotspot Selection options

- **Allow Rotation**: allows rotating the face 90° if it fits better that way. Each patch can disallow it.
- **Allow Mirror**: allows randomly flipping the patches that support it.
- **Scale Tolerance**: how much the patch size can differ from the face size (0.25 = ±25%). Only applies to Hotspot Textures with a layout. If no patch fits, a tiling strip is used for long faces or, if there is none, the closest one (with a warning in the console).
- **Preserve Aspect**: fits the face inside the rectangle without distorting it, instead of stretching it.
- **Random Tolerance**: how much worse than the best patch another one can be to enter the random pick. Applying again picks another one at random.

## Hotspot Layout

Resolution-independent set of patches (`Create > HarryTools > ProBuilder Extensions > Hotspot Layout`). It is used both to generate the atlas and to map, so they always match.

- **World Width**: meters the atlas covers horizontally. Sets the density: texture width / World Width.
- **Per-patch options** (in the Rect Creator, with the patch selected):
  - **Allow Rotation**: turn off for walls or anything that has to stay upright.
  - **Allow Mirror X / Y**: random flipping so that equal faces do not look identical.
  - **Allow Tiling**: the patch repeats along its length instead of stretching. Only on patches that span the full width or the full height.
  - **Inset**: pixels trimmed from each side when mapping, to keep the neighbor from bleeding in with mipmaps.

## Built-in layouts

In `Packages/HarryTools ProBuilder Extensions/Layouts`. All of them are 8×8 m (512 px/m at 4096 px), meant for interiors:

| Layout | Contents |
|---|---|
| **Walls** | Walls 2.6 m high and 0.37 to 3.25 m wide, 1.2 m half walls and a tiling strip for walls over 4 m. No rotation. |
| **Floors** | Planks (tiling strips) and tiles or slabs from 0.3 to 2.45 m. |
| **Trims** | Baseboards and moldings from 6 to 30 cm (tiling strips), wainscots and small pieces. |
| **Frames** | Door and window jambs, lintels, sills and panels. No rotation. |
| **Generic** | Squares and rectangles from 0.12 to 4.2 m for everything else. |

## Hotspot texture generator

Creates a hotspot atlas from two tileable textures and a layout: a **top layer** (paint, plaster, varnish…) and a **bottom layer** that shows through in the joints and chipped areas (brick, wood, mortar…). Each patch gets a bevel on its edges, and the wear is computed procedurally, without painted masks.

1. Create a **Hotspot Recipe**: `Create > HarryTools > ProBuilder Extensions > Hotspot Recipe`.
2. Open it with a double click (or `Tools > HarryTools > ProBuilder Extensions > Hotspot Texture Generator`). On the right there is a preview of each map; the **Style** tab shows only the damage of the chosen style (cracks or bites). The preview is 512 px, so the finest detail looks smoothed.
3. Choose a layout, the two layers and the wear, and press **Generate**.

## Recipe

The recipe is organized in sections: Layout, Layers, Bevel and Rim, Wear, Wear Texture, Shading and Variation. Small measurements are edited in centimeters.

- **Layout**: the patches. All recipes with the same layout produce the same rectangles, so changing the material does not require mapping the faces again.
- **Top / Bottom**: Albedo (required, tileable), Normal and Metallic/Smoothness (optional; R = metallic, A = smoothness), tint and:
  - **Tile Size**: real-world meters covered by one repetition of the texture (for example, 1 if the texture shows 1 m of brick wall). This way bricks are the same size on every patch.
  - **Align To Patches**: the layer starts at the bottom-left corner of each patch, with no offset or rotation. Useful for bricks, planks or tiles: each patch starts with a full course. The texture has to start at a joint.
- **Wear**:
  - **Style**: the type of damage added to the edge.
    - **Cracks** (default): thin cracks that start at the edge and branch inward. They are grooves in the top layer itself and do not reveal the bottom one. For tiles, plaster or enamel.
    - **Bites**: rounded bites that reveal the bottom layer. For metal or chipped paint.
    - **None**: only the damaged edge (Edge Width) and the wear texture, if any.
  - **Intensity**: how much damage the style and the texture add. 0 = only the damaged edge; 1 = long and numerous cracks or deep bites. Does not change Edge Width.
  - **Bevel Width**: width of the rounded bevel (cm).
  - **Edge Width**: minimum width (cm, 0 to 5) of the damaged strip that runs along the whole edge of each patch and reveals the bottom layer. It is never narrower at any point of the edge, so no stretch is left undamaged. 0 = clean bevel.
  - **Wear Size**: size of the pattern (cm). In Cracks it is called Crack Spacing: the typical spacing between cracks (and their length at Intensity 1); in Bites it is called Bite Length: the length of each bite.
  - **Wear Texture** (optional): an "edge wear" or grunge frame image, white inside and with a black, ragged border. Only a strip on its left side is read, and it repeats along the edge of each patch without distortion. Loose specks are removed. It combines with Style; to use only the texture, choose None.
    - **Texture Border**: what fraction of the image width is read as the strip.
    - **Texture Depth**: how far the texture reaches into the patch (cm) at Intensity 1.
  - **Cavity**: how much joints, cracks, worn areas and the foot of the bevel are darkened. It makes edges readable even when both layers are the same material.
  - **Edge Tone**: how much the worn edge of the top layer is lightened.
  - **Gap Depth**: depth of joints and worn areas relative to the bevel.
- **Resolution**: width of the textures (the height follows the layout's aspect ratio).
- **World Width Override**: changes the meters the atlas covers without touching the layout.
- **Variation**: how much the layer changes from one patch to another. 0 = the texture stays continuous across the whole atlas; 1 = each patch takes a different piece (and rotates 90° if the patch allows it). Lower it if the patches look very different in color.
- **Seed**: changes the wear pattern and the variation of each patch.

## Outputs

In a folder next to the recipe, with its name:

- `<Recipe>_BaseColor.png`, `<Recipe>_Normal.png`, `<Recipe>_Mask.png` (URP Metallic/Smoothness), `<Recipe>_Occlusion.png` (AO) and `<Recipe>_Height.png`.
- `<Recipe>.mat`: URP Lit material with the five maps. The Height Map starts with parallax intensity at 0; raise it in the material if you want it (regenerating keeps your value).
- `<Recipe> Hotspot.asset`: Hotspot Texture ready for Hotspot Selection.

Generating again overwrites the same files and keeps their GUIDs, so materials and scenes keep pointing to them even if they were moved to another folder.
