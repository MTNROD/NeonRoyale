# Panda: recurso vigente

Este directorio conserva una unica linea jugable de Panda. Las imagenes de
referencia se mantienen como informacion artistica; las generaciones 3D
anteriores no forman parte del juego.

## Perfil canonico

- Altura visual: 1.75 m.
- Peso narrativo: 110 kg.
- Masa de gameplay: 100 kg.
- Ancho aproximado: 0.85 m.
- Character Controller: altura 1.75 m, radio 0.38 m, centro Y 0.875 m.
- Rol: lider fuerte, robusto, estratega y sereno bajo presion.

La fuente de gameplay para estos valores es `Assets/Data/Panda.asset`.

## Pipeline activo

- Generador: `Tools/Blender/build_panda_custom_locomotion.py`.
- Maestro editable: `Tools/Blender/Output/Panda_AnimationMaster_V1.blend`.
- Exportacion animada: `BlenderCustom/NR_Panda_CustomLocomotion_V1.glb`.
- Clips Unity: `BlenderCustom/Unity/Clips`.
- Controlador: `BlenderCustom/Unity/NR_Panda_BlenderCustom_V1_Locomotion.controller`.
- Prefab riggeado: `Assets/Prefabs/Characters/Validation/NR_Character_Panda_BlenderCustomV1.prefab`.
- Prefab jugable: `Assets/Prefabs/Characters/Panda.prefab`.

El nombre de la clase `PandaUnityAIPlayableVisual` se conserva por
compatibilidad de serializacion. Su contenido instala exclusivamente el rig
Blender Custom vigente.

### Skinning vigente

Cada vertice exportado conserva como maximo cuatro influencias de hueso y sus
pesos suman 1.0. El generador limpia y normaliza el skinning antes de hornear
los clips, por lo que Blender y Unity reciben la misma deformacion y el
exportador no descarta pesos de forma implicita.

La herramienta `Tools/Blender/audit_panda_skin_weights.py` verifica el maestro
sin modificarlo y escribe su reporte en
`Temp/PandaCustomAnimation/panda_skin_weight_audit.json`. La transicion
bilateral de la zona alta e interior de los muslos se conserva para suavizar
la entrepierna; pantorrillas, pies y dedos no comparten pesos entre lados.

## Locomocion vigente

La biblioteca contiene 74 clips horneados a 30 fps: locomocion direccional,
agachado, salto, caida, aterrizaje, estados armados y apuntado, ademas de
arranques, frenadas, giros de 90/180 grados y seis transiciones dedicadas para
entrar o salir del agachado sin arma, armado o apuntando. Los clips son
in-place y el movimiento base de huesos tiene una sola autoridad: Blender.

### Marcha biomecanica

Caminar y correr usan perfiles separados de apoyo y balanceo en lugar de una
onda simetrica. La caminata mantiene cada pie apoyado durante el 62 por ciento
del ciclo y la carrera durante el 49 por ciento. Hacia delante el contacto
progresa de talon a punta; hacia atras la punta inicia el apoyo, la zancada es
mas corta y la flexion de rodilla se reduce.

La parte inferior permanece inmovil durante los seis idles. Las variantes
laterales conservan separados pies y rodillas, cierran exactamente el ciclo y
mantienen amplitud equivalente a izquierda y derecha. Los limites horneados de
rodilla son 48 grados al caminar, 60 al correr y 76 al desplazarse agachado.

`Tools/Blender/audit_panda_biomechanics.py` audita el maestro sin modificarlo y
escribe `Temp/PandaCustomAnimation/panda_biomechanics_audit.json`. El reporte
comprueba seis idles y 32 ciclos de locomocion, incluyendo contacto, simetria,
cierre del ciclo y ausencia de cruce entre piernas.

El perfil de masa anima cinco huesos secundarios de abdomen y pecho con
respuesta retrasada y rebote amortiguado. Las zancadas laterales conservan
separacion positiva entre piernas y las poses de suelo se corrigen durante el
horneado para evitar penetracion de pies. En gameplay solo se aplican capas
aditivas acotadas para aceleracion, frenado y agarre del arma; durante el
agachado su peso se reduce para conservar la silueta horneada.

### Adaptacion al terreno

`PandaFootPlacementPolish` agrega una capa independiente de Animation Rigging
despues del Animator y antes del agarre del arma. Usa dos restricciones IK para
apoyar los pies y una correccion vertical aditiva de cadera para rampas,
escalones y desniveles. La calibracion inicial conserva la pose horneada en
suelo plano; la inclinacion de los pies se limita a 28 grados y solo acepta
superficies transitables de hasta 52 grados.

El sistema admite correcciones de hasta 0.22 m hacia arriba y 0.30 m hacia
abajo, mientras que la cadera queda limitada a 0.055 m de subida y 0.11 m de
bajada. Su smoke test usa un desnivel invisible de 0.12 m y comprueba ambos
pies, la respuesta de cadera y la convivencia con el rig de agarre del arma.

En suelo plano las restricciones de pierna permanecen con peso cero para no
convertir la respiracion de la cadera en flexion de rodillas. El solver se
activa solo al superar 0.012 m de desnivel o 3 grados de pendiente y conserva
el plano de flexion horneado de cada rodilla. La marcha hacia atras invierte la
zancada de muslo, pero mantiene la flexion anatomica de pantorrilla y tobillo.

## Apariencias

El catalogo `NR_Panda_Wardrobe_Catalog` se conserva vacio mientras se produce
el nuevo atuendo. Asi permanecen funcionales la pantalla de apariencias, los
slots y las selecciones guardadas sin reintroducir prendas Panda2Clean.

El atuendo futuro debera compartir el esqueleto del maestro Blender Custom y
entregarse como una skin completa y como piezas independientes para torso,
piernas, calzado, manos, rostro, cuello y cintura.

## Referencias preservadas

Las carpetas `UnityAI/References`, `UnityAI/ReferencesTransparent` y
`UnityAIReferences` contienen las referencias visuales aprobadas. No son
dependencias de runtime y no deben incluirse en prefabs jugables.
