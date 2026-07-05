# Neon Blaster - Substance 3D Painter Guide

## Source mesh

- Mesh: `NR_Item_NeonBlaster_Substance_Source.fbx`
- Runtime FBX: `../Exports/NR_Item_NeonBlaster_Physical.fbx`
- Unit target: 24 cm prop source, scaled by Unity prefab builders.
- Orientation: keep the exported FBX orientation unchanged. Unity applies the runtime rotation in `BlasterWorldPrefabBuilder`.

## Texture set intent

Paint one shared PBR set first, then make rarity variants by swapping emissive colors and small accent masks.

- Common: cyan rarity frame/accent.
- Rare: green rarity frame/accent.
- Epic: magenta rarity frame/accent.
- Legendary: gold rarity frame/accent plus stronger charge glow.

## Material ID guide

- `NR_BLS_DarkGunmetal`: main black metal body.
- `NR_BLS_GraphitePanels`: raised armor panels.
- `NR_BLS_CutEdgeSteel`: exposed bevels, seams, bolts, rails and wear-prone edges.
- `NR_BLS_RibbedGripRubber`: handle and grip areas.
- `NR_BLS_Emission_Cyan`: cyan runtime emissive strips.
- `NR_BLS_Emission_Magenta`: magenta core, muzzle and charge elements.
- `NR_BLS_EnergyGlass_Magenta`: transparent/polished chamber tubes.

## Export textures

Use a Unity URP/HDRP-style metallic roughness export preset if available. The automated fallback exports document channels, Normal and AO to `Exports/UnityDocMaps`.

- `NR_BLS_BaseColor`
- `NR_BLS_Normal`
- `NR_BLS_MetallicSmoothness` or `NR_BLS_MetallicRoughness`
- `NR_BLS_Emission`
- Optional: `NR_BLS_AO`

Recommended size: 2048 for gameplay, 4096 only for close marketing renders.

## Recreate the Painter source

If `NR_Item_NeonBlaster_BakePass.spp` is missing on a new machine, recreate it from the source mesh:

1. Open Substance 3D Painter and create a new project.
2. Use template `PBR - Metallic Roughness`.
3. Select `NR_Item_NeonBlaster_Substance_Source.fbx` as the mesh.
4. Set document resolution to `2048`.
5. Keep material/texture set names unchanged.
6. Save the project as `NR_Item_NeonBlaster_BakePass.spp` in this folder.
7. Run `nr_neon_blaster_apply_base_plugin.py` to rebuild the base material layers.
8. Export with `nr_neon_blaster_export_docmaps_v3_plugin.py` so Unity refreshes `Exports/UnityDocMaps`.

The repository tracks `.spp` files through Git LFS, so the recreated source should be committed as an LFS asset.

## Neon Royale Painter plugin

The Painter plugin is installed in:

- `C:/Users/mrodr/Documents/Adobe/Adobe Substance 3D Painter/python/plugins/nr_neon_royale_blaster_tools.py`
- `C:/Users/mrodr/Documents/Adobe/Adobe Substance 3D Painter/python/startup/nr_neon_royale_startup.py`

When Substance 3D Painter opens, use the `Neon Royale` menu:

- `Open Neon Blaster Project`: opens the current `.spp`.
- `Recreate Neon Blaster V2 Project`: backs up the old `.spp`, creates a new project from `NR_Item_NeonBlaster_Substance_Source.fbx`, reapplies the base material pass and saves it.
- `Apply Neon Blaster Base Materials`: reapplies the base PBR layers to all texture sets.
- `Export Neon Blaster Unity DocMaps`: exports document-channel maps for Unity normals/AO/height.
- `Export Neon Blaster Unity URP`: exports visible URP preview maps that Unity uses for the base colors.

Use `Recreate Neon Blaster V2 Project` after procedural mesh changes so Painter bakes against the latest geometry.

## Paint pass notes

- Keep emissive masks clean; Unity rarity scripts tint emissive materials by rarity.
- Add light edge wear on `CutEdgeSteel`, not across the whole weapon.
- Add subtle roughness breakup to `DarkGunmetal` and `GraphitePanels`.
- Keep the muzzle, energy tube and side chamber readable from the third-person camera.
- Do not rename `Muzzle` or `Blaster Barrel`; gameplay/editor tools depend on them.
