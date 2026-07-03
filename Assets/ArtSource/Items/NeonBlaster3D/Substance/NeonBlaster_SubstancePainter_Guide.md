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

## Paint pass notes

- Keep emissive masks clean; Unity rarity scripts tint emissive materials by rarity.
- Add light edge wear on `CutEdgeSteel`, not across the whole weapon.
- Add subtle roughness breakup to `DarkGunmetal` and `GraphitePanels`.
- Keep the muzzle, energy tube and side chamber readable from the third-person camera.
- Do not rename `Muzzle` or `Blaster Barrel`; gameplay/editor tools depend on them.
