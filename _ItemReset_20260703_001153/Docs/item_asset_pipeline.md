# Neon Royale Item Asset Pipeline

Guia de colaboracion para crear los tres primeros objetos recogibles con Unity + Blender + Codex.

## Escala Y Reglas Base

- Unidad de Unity: 1 unidad = 1 metro aproximado.
- Tamano objetivo en mundo: 0.8 a 1.2 unidades de ancho.
- Altura visual sobre suelo: centro entre 0.25 y 0.55 unidades.
- Pivot: centro del objeto en X/Z, base visual cerca de Y = 0.
- Estilo: carcasa oscura, silueta simple, una forma iconica legible, acentos neon.
- Nombres de modelo:
  - `NR_Item_Medkit`
  - `NR_Item_Shield`
  - `NR_Item_SpeedBoost`
- Ruta Blender/export:
  - Fuente Blender: `Assets/ArtSource/Items/<Nombre>.blend`
  - Export Unity: `Assets/Resources/Items/WorldModels/NR_Item_<Nombre>.fbx`
  - Export intercambio: `Assets/ArtSource/Items/Exports/NR_Item_<Nombre>.glb`
  - Prefab fallback/procedural: `Assets/Resources/Items/World/NR_Item_<Nombre>.prefab`
  - Icono 2D: `Assets/Resources/Items/Icons/NR_Icon_<Nombre>.png`

## Materiales Base

| Material | Color base | Emission | Uso |
| --- | --- | --- | --- |
| `NR_Item_Casing` | `#030512` | azul muy oscuro | carcasa, cortes internos |
| `NR_Item_Medkit_Green` | `#00FF47` | verde neon | botiquin |
| `NR_Item_Shield_Blue` | `#0075FF` | azul electrico | escudo |
| `NR_Item_Speed_Yellow` | `#FFEB0D` | amarillo neon | rayo/sprint |
| `NR_Item_Boost_Magenta` | `#FF00D6` | magenta neon | acento speed |

## Botiquin Neon

Gameplay: cura vida al usarse.

Referencia aprobada:
- Icono de inventario: `Assets/ArtSource/Items/References/NR_Icon_Medkit_InventoryReference.jpg`
- Referencia fisica 3D: `Assets/ArtSource/Items/References/NR_Item_Medkit_ModelReference.jpg`
- Sprite runtime: `Assets/Resources/Items/Icons/NR_Icon_Medkit.png`
- Fuente Blender fisica: `Assets/ArtSource/Items/NR_Item_Medkit_Physical.blend`
- FBX runtime fisico: `Assets/Resources/Items/WorldModels/NR_Item_Medkit.fbx`
- Script regenerador: `Tools/build_medkit_reference_model.py`
- Previews fisicas:
  - `Assets/Resources/Items/Previews/NR_Item_Medkit_physical_3q_preview.png`
- Carga runtime:
  - `ItemDefinition.IconSprite` cae automaticamente a `Resources/Items/Icons/NR_Icon_Medkit`.
  - `ItemDefinition.WorldVisualPrefab` prefiere `Resources/Items/WorldModels/NR_Item_Medkit`.
  - Los `Medkit_*.asset` apuntan al FBX fisico actual para evitar quedarse usando el prefab viejo.
  - El prefab procedural viejo se archivo fuera de `Resources` en `Assets/ArtSource/Items/LegacyResources/RuntimePrefabs`.

Silueta 2D:
- Maletin rectangular oscuro.
- Cruz grande en cyan/verde.
- Asas laterales cortas.
- Disco o aura circular tenue detras del icono.

Modelo 3D en Blender:
- Cuerpo principal: cubo escalado `0.82 x 0.28 x 0.72`.
- Placa superior neon: cubo `0.66 x 0.05 x 0.56`, posicion `Y +0.16`.
- Cruz horizontal: cubo `0.50 x 0.07 x 0.12`, posicion `Y +0.22`.
- Cruz vertical: cubo `0.12 x 0.07 x 0.46`, posicion `Y +0.22`.
- Agarre izquierdo: cubo `0.08 x 0.18 x 0.50`, posicion `X -0.50`.
- Agarre derecho: cubo `0.08 x 0.18 x 0.50`, posicion `X +0.50`.

Checklist:
- Se entiende como cura aun visto desde arriba.
- La cruz no queda demasiado fina.
- No usar texto en el modelo.

## Escudo Temporal

Gameplay: reduce dano durante unos segundos.

Silueta 2D:
- Placa tipo escudo vertical.
- Halo o aro azul.
- Corte central oscuro para dar lectura tecnologica.

Modelo 3D en Blender:
- Base/proyector oscuro: cilindro bajo o cubo biselado `0.48 x 0.12 x 0.48`.
- Halo neon: torus o cilindro plano `0.84 x 0.04 x 0.84`.
- Placa central: cubo `0.44 x 0.54 x 0.08`, posicion `Y +0.26`.
- Corte inferior: cubo oscuro `0.28 x 0.12 x 0.10`, posicion `Y +0.10`.
- Raya central: cubo oscuro `0.08 x 0.38 x 0.04`, posicion `Y +0.28`.

Checklist:
- Debe leerse defensivo, no como municion.
- La placa central debe mirar ligeramente hacia la camara si hacemos prefab con billboard parcial.
- El halo puede rotar lento en Unity para hacerlo mas vivo.

## SpeedBoost

Gameplay: aumenta velocidad durante unos segundos.

Silueta 2D:
- Rayo amarillo grande.
- Acentos magenta en puntas/flechas.
- Base oscura fina para contraste.

Modelo 3D en Blender:
- Backplate oscuro: cubo `0.58 x 0.08 x 0.94`.
- Segmento rayo superior: cubo `0.20 x 0.14 x 0.55`, posicion `X -0.14, Y +0.18, Z -0.18`, rotacion Y `-28`.
- Segmento rayo inferior: cubo `0.20 x 0.14 x 0.55`, posicion `X +0.16, Y +0.18, Z +0.16`, rotacion Y `+28`.
- Nucleo rayo: cubo `0.18 x 0.14 x 0.34`, posicion `Y +0.18`, rotacion Y `+18`.
- Flecha frontal izquierda magenta: cubo `0.14 x 0.14 x 0.34`, posicion `X -0.18, Y +0.16, Z +0.48`, rotacion Y `+42`.
- Flecha frontal derecha magenta: cubo `0.14 x 0.14 x 0.34`, posicion `X +0.28, Y +0.16, Z +0.48`, rotacion Y `-42`.

Checklist:
- La silueta debe comunicar velocidad incluso sin color.
- El amarillo no debe perderse contra luces de ciudad; usar base oscura.
- Magenta solo como acento, no como color dominante.

## Flujo De Trabajo

1. Codex prepara o actualiza icono, modelo base y prefab builder.
2. En Blender refinamos forma: biseles, bevels, torus, cortes y proporciones.
3. Exportamos como FBX o GLB con escala aplicada.
4. En Unity importamos en `Assets/Resources/Items/WorldModels`.
5. Ejecutamos `Neon Royale > Build Item Visual Assets` para reimportar modelos, configurar sprites y enlazar `ItemDefinition`.
6. Solo usamos `Assets/Resources/Items/World` como fallback cuando todavia no hay FBX fisico.
7. Probamos en `NeonDistrict`: escala, brillo, lectura desde camara, prompt y recogida.

## Estado Actual: Foco Botiquin

- La escena `MainMenu` no muestra pickups 3D del mapa; el botiquin se instancia al entrar a `NeonDistrict`.
- El unico modelo 3D activo en `Assets/Resources/Items/WorldModels` debe ser `NR_Item_Medkit.fbx`.
- Se archivaron fuera de `Assets` los modelos colectivos y los restos 3D de Shield/SpeedBoost.
- `Neon Royale > Build Item Visual Assets` esta limitado temporalmente al botiquin para no regenerar los otros modelos.
- `DefaultUtilityPickupSpawner` crea solo botiquines por defecto mientras depuramos este asset.
- Los botiquines ya no usan cuatro puntos fijos: se generan 8 posiciones aleatorias sobre calles/NavMesh, con separacion minima, espacio libre y techo despejado.
- `BattleRoyaleGameMode` espera un frame antes de crear pickups para que el blockout del mapa ya tenga colliders.
- Las cuatro rarezas de botiquin (`Common`, `Rare`, `Epic`, `Legendary`) comparten `NR_Item_Medkit.fbx`; la rareza se comunica con base/halo de color.
- El spawner centra y escala el FBX al instanciarlo. Si Unity no carga renderers del FBX, genera un botiquin 3D fisico por codigo como respaldo visible.
- Si Unity sigue mostrando `NR_Items_Collectibles` o `LegacyResources`, cerrar y reabrir el proyecto para limpiar el cache del editor.

## Assets Blender Iniciales

Codex genero una primera version editable de los tres objetos, pero esa tanda se archivo para evitar confusiones mientras nos enfocamos en el botiquin.

- Archivo fuera de `Assets`: `_ArchivedItemModels/AllCollectibles_2026-07-02`.
- Se retiro `Assets/ArtSource/Items/NR_Items_Collectibles.blend` para que Unity deje de importar el modelo colectivo.
- Se retiraron temporalmente los FBX/GLB de Shield y SpeedBoost.
- El unico FBX runtime activo ahora debe ser:
  - `Assets/Resources/Items/WorldModels/NR_Item_Medkit.fbx`
- GLB de intercambio activo:
  - `Assets/ArtSource/Items/Exports/NR_Item_Medkit.glb`
- Previews:
  - `Assets/Resources/Items/Previews/NR_Item_Collectibles_preview.png`
  - `Assets/Resources/Items/Previews/NR_Item_Medkit_preview.png`
  - `Assets/Resources/Items/Previews/NR_Item_Shield_preview.png`
  - `Assets/Resources/Items/Previews/NR_Item_SpeedBoost_preview.png`

Para regenerar el botiquin fisico desde Blender:

```powershell
& "C:\Program Files\Blender Foundation\Blender 5.1\blender.exe" --background --python "Tools\build_medkit_reference_model.py"
```

## Criterios De Aprobacion

- El item se reconoce a distancia media.
- La rareza sigue visible con aro/base de color.
- El icono 2D y el modelo 3D comparten silueta.
- No hay texto incrustado en el asset visual.
- El prefab no tiene colliders internos innecesarios; el trigger lo maneja `UtilityPickup`.
