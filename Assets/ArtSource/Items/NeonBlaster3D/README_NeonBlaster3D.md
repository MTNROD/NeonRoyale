# Neon Blaster 3D

Modelo fisico procedural de la Neon Blaster para Neon Royale.

## Archivos

- `NR_Item_NeonBlaster_Physical.blend`: fuente editable en Blender.
- `Exports/NR_Item_NeonBlaster_Physical.fbx`: export principal para Unity.
- `Exports/NR_Item_NeonBlaster_Physical.glb`: export de intercambio/preview.
- `Substance/NR_Item_NeonBlaster_Substance_Source.fbx`: export con UVs/material IDs para Substance 3D Painter.
- `Substance/NeonBlaster_SubstancePainter_Guide.md`: notas de pintado PBR y convencion de texturas.
- `Previews/NR_Item_NeonBlaster_Physical_preview.png`: render rapido de control.
- `build_neon_blaster.py`: script procedural para regenerar el modelo.

## Escala y gameplay

- Largo aproximado: 24 cm.
- Root: `NR_NeonBlaster_ROOT`.
- Punto de disparo: empty `Muzzle`.
- Compatibilidad visual: mesh hijo `Blaster Barrel` para scripts que busquen el canion.
- Colision fuente: `COL_NeonBlaster_Box`, oculto del render/export.
- Integracion runtime: `NeonBlasterModelVisual` carga `Resources/Items/World/Blaster/NR_Item_NeonBlaster_Physical`.
- El arma equipada conserva el root `Equipped Energy Blaster` para recoil/aim.
- Los pickups de suelo conservan su trigger/luz y reemplazan visualmente las primitivas por el FBX.
- Los colores base de la blaster se mantienen en el modelo fisico; la rareza vive en auras, glow de pickup y particulas para no tapar la pintura base.
- Integracion tipo MedKit: `BlasterWorldPrefabBuilder` genera prefabs en `Resources/Items/World/Blaster/Visuals`, `Pickups` y `Materials`.
- Instalacion existente: `BlasterVisualInstaller` actualiza los 6 personajes y los pickups de `NeonDistrict`.
- `Build Prototype Scenes` ahora asegura prefabs de blaster y ejecuta `BlasterVisualInstaller` al terminar.
- Los pickups por rareza usan un holograma 3D escalonado: comun hex, raro hex + scan arcs, epico hex + burst, legendario doble hex + star flares.

## Direccion visual

- Base hard-surface sci-fi con metal oscuro/grafito.
- Emisivos cyan para trazos de energia y magenta para nucleo/disparo.
- Camara lateral magenta visible para reforzar lectura de arma energetica.
- Emblema triangular lateral para conectar con las rarezas de inventario.
- Pase Substance-ready: paneles extra, seams, micro-bolts, disipadores, grip grooves y UV smart-project por pieza.
- Pase v2: muzzle con anillos/mandibulas, jaula del tubo de energia, placas laterales por capas, sight superior reforzado y grip con heel/palm plates.

## Siguiente pase sugerido

- Abrir el FBX de `Substance/` en Substance 3D Painter para hornear y pintar mapas PBR.
- Separar variantes por rareza cambiando emisivos/bordes: comun cyan, raro verde, epico magenta, legendario dorado.
