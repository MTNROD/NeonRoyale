# Neon Royale - Unity Scaffold

Base inicial para crear el prototipo de **Neon Royale** en Unity.

## Objetivo

Este scaffold prepara la primera version jugable:

- Menu con seleccion de personaje.
- Seis personajes iniciales.
- Control en tercera persona.
- Disparo basico de energia.
- Salud y eliminacion.
- Controlador de partida tipo battle royale.
- Zona segura con cierre progresivo.
- Generador simple de blockout para el mapa Neon District.

## Como Usarlo En Unity

1. Crea un proyecto Unity 3D nuevo llamado `NeonRoyale`.
2. Copia las carpetas `Assets`, `Packages` y `ProjectSettings` de este scaffold dentro del proyecto Unity.
3. Abre Unity y deja que compile los scripts.
4. En la barra superior de Unity, abre `Neon Royale > Build Prototype Scenes`.
5. Unity creara automaticamente:
   - `Assets/Scenes/MainMenu.unity`
   - `Assets/Scenes/NeonDistrict.unity`
   - `Assets/Data/CharacterRoster.asset`
   - Prefabs placeholder de los seis personajes.
   - Materiales neon iniciales.
6. Abre `Assets/Scenes/MainMenu.unity` y pulsa Play.

## Que Crea La Herramienta

La opcion `Neon Royale > Build Prototype Scenes` crea:

- Menu principal con botones de anterior, siguiente, jugar y salir.
- Selector conectado al roster de personajes.
- Escena `NeonDistrict` con ciudad blockout synthwave.
- Calles principales, intersecciones, coberturas, plataformas bajas, puertas arcade y zona de metro.
- Limite fisico del mapa con barrera digital neon.
- Rejilla visual de calles y luces atmosfericas.
- Azoteas accesibles con nucleos de acceso exteriores, rampas jugables, barandales neon y cobertura.
- Barandales neon visuales sin colision en rampas para no bloquear la subida.
- Camara de tercera persona.
- Spawner del personaje seleccionado.
- Spawner de 9 bots placeholder.
- HUD con contador de jugadores vivos y ganador.
- HUD de vida del jugador.
- Reticula central.
- Marcador de impacto cuando aciertas.
- Proyectiles con rastro, flash de disparo e impacto neon.
- Flash visual al recibir dano.
- Bots con linea de vision basica y dano mas suave.
- Bots siguen buscando enemigos por todo el mapa aunque el jugador haya sido eliminado.
- Pantalla de resultado con espectar al eliminador cuando caes y volver al menu.
- En victoria o derrota final solo se muestra la opcion de volver al menu principal.
- El HUD de vida cambia al objetivo espectado cuando estas en modo espectador.
- El HUD muestra vida actual y vida maxima.
- La barra de vida principal vive en la parte inferior izquierda y reduce su ancho segun la salud.
- Barra de vida flotante sobre personajes al recibir dano.
- La barra flotante no aparece sobre el jugador local, porque su vida se lee en el HUD.
- Bots con puntos de ruta de calles/intersecciones para rodear edificios y paredes.
- NavMesh horneado desde el generador de escenas para que los bots naveguen calles, rampas y azoteas con rutas reales.
- Bots instanciados con `NavMeshAgent`, colocados sobre la malla navegable y con fallback para saltos/caidas simples.
- Bots con sprint, salto de obstaculos bajos y decisiones simples para bajar de estructuras.
- Bots que buscan armas si nacen desarmados.
- Bots con combate movil: strafe, retirada, esquiva de proyectiles cercanos y busqueda simple de cobertura cuando tienen poca vida.
- Spawn inicial aleatorio a nivel de calle para jugador y bots usando NavMesh, validacion de suelo, altura maxima, espacio libre y separacion amplia entre participantes.
- Bots con personaje aleatorio entre los seis animales del roster en cada partida.
- Personajes desarmados al iniciar la partida.
- Pickups de blaster neon colocados en plaza, metro, calles laterales y plataformas.
- Agacharse con `C` como toggle.
- Modo de apuntado en tercera persona con click derecho / `Fire2`.
- Disparo desde la cadera con dispersion y disparo apuntado mas preciso.
- Camara de hombro al apuntar, reticula guiada por camara y apuntado vertical completo con mouse o stick derecho.
- Colision de camara contra piso y paredes para evitar atravesar el mapa.
- Arco de disparo limitado del blaster: la reticula guia el tiro, pero el arma no puede disparar 360 grados hacia atras.
- Blaster con animacion visual de apuntado: se acerca al hombro, despliega paneles laterales, extiende el canon y tiene recoil/sway al disparar.
- Inventario estilo mochila con slots, stacks y desglose por rareza.
- Mochila visual con cards de objetos por tipo, cantidad y rareza.
- Sistema `ItemDefinition` para definir nombre, descripcion, tipo, rareza, colores, icono y stats de cada item.
- El builder crea assets editables en `Assets/Data/Items`.
- Cada `ItemDefinition` puede usar un `Icon Sprite` para la mochila y un `World Visual Prefab` para el pickup 3D del suelo.
- Assets visuales de items en `Assets/Resources/Items`: iconos PNG 2D, FBX 3D, materiales neon y prefabs 3D para botiquin, escudo y booster.
- El runtime usa primero los FBX de `Assets/Resources/Items/WorldModels`; si no existen, carga los prefabs procedurales de `Assets/Resources/Items/World`.
- Los `ItemDefinition` ahora tienen fallback automatico para cargar iconos/modelos desde `Resources`, incluso si el campo serializado esta vacio.
- La fuente editable de Blender para los tres primeros objetos vive en `Assets/ArtSource/Items/NR_Items_Collectibles.blend`.
- El botiquin ya tiene fuente fisica basada en referencia en `Assets/ArtSource/Items/NR_Item_Medkit_Physical.blend`.
- Los FBX listos para runtime viven en `Assets/Resources/Items/WorldModels` y las previews en `Assets/Resources/Items/Previews`.
- `Neon Royale > Build Item Visual Assets` regenera los sprites, prefabs 3D y enlaza esos assets a los `ItemDefinition`.
- `Neon Royale > Build Prototype Scenes` tambien ejecuta el builder visual de items, asi que una reconstruccion completa deja los pickups listos.
- Si todavia no hay arte importado, la mochila genera iconos 2D procedurales y el mundo usa skins 3D procedurales como fallback.
- La guia de colaboracion Unity + Blender para estos tres objetos esta en `Docs/item_asset_pipeline.md`.
- Prompt contextual de loot al acercarte o enfocar un objeto.
- Recogida manual del jugador con `E`; mochila con `Tab` / `I`; uso de consumibles con `1`, `2` y `3`.
- Rarezas synthwave: comun cian neon, raro verde lima neon, epico magenta/violeta neon y legendario dorado/naranja neon.
- Skins procedurales iniciales para objetos: carcasa oscura, paneles neon, iconografia de tipo y aro de rareza.
- Los bots recogen utilidad, la guardan y deciden cuando usar botiquin, escudo o booster.
- Pickups de utilidad con identidad neon: botiquin verde, escudo azul y booster amarillo en forma de rayo con puntas magenta.
- Efectos temporales para jugador y bots: escudo reduce dano recibido y booster aumenta velocidad por tiempo limitado.
- Menu de pausa con opciones e instrucciones de controles.
- Bloqueo de cursor durante la partida.
- Zona segura inicial.
- Modo battle royale basico.

## Prueba Jugable Recomendada

1. Ejecuta `Neon Royale > Build Prototype Scenes`.
2. Abre `Assets/Scenes/MainMenu.unity`.
3. Pulsa Play.
4. Cambia de personaje con `<` y `>`.
5. Pulsa `JUGAR`.
6. En `NeonDistrict`, muevete con WASD, agachate con `C`, apunta con click derecho, recoge loot enfocado con `E`, abre la mochila con `Tab` / `I`, usa botiquin con `1`, escudo con `2`, booster con `3` y dispara con click izquierdo.
7. Pulsa ESC para abrir/cerrar el menu de pausa.
8. En pausa, abre `OPCIONES` para ver las instrucciones de controles.

La escena crea 9 bots simples para probar el loop battle royale de 10 participantes.

El mapa `NeonDistrict` usa un blockout urbano: avenidas en cruz, manzanas densas con muchos edificios, plaza central, patios pequenos, callejones, coberturas, coches placeholder, edificios con senales neon, plataformas elevadas, azoteas accesibles, limite fisico de mapa, luces synthwave y puntos de interes.

Importante: ejecuta `Neon Royale > Build Prototype Scenes` solo cuando Unity no este en Play Mode. Si el boton Play esta activo, detén la partida primero.

## Recomendacion De Version

Usa una version LTS de Unity que tengas instalada. Este prototipo usa `com.unity.ai.navigation`, asi que deja que Unity Package Manager termine de resolver el paquete antes de ejecutar el builder.

## Siguiente Fase

Cuando el prototipo offline funcione, el siguiente paso sera decidir la capa de networking:

- Unity Netcode for GameObjects para empezar dentro del ecosistema Unity.
- Photon Fusion si queremos llegar rapido a sesiones online mas comodas.
- Mirror si preferimos una solucion abierta y muy usada.
