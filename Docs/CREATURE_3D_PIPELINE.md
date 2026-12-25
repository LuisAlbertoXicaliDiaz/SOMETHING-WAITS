# Criaturas: de Blender al juego

Rediseño de las seis aprobado por el usuario el 2026-12-23. Cambian cuerpo, textura y movimiento; inteligencia, red, colisión, navegación y sonido son los de antes.

## Canal

1. `CreatureModels.Export` (Unity) guarda en `ArtSource/Creatures/Rediseno/reposo/` la malla, los pesos y los huesos de los cuerpos esculpidos por código (`TrackerFactory` y demás). Solo hizo falta una vez.
2. `criaturas.py` define los seis rediseños sobre una postura del juego (`posturas/`). Es la misma definición de las láminas aprobadas.
3. `juego.py` lo lleva al juego: aligera, hornea en un atlas y devuelve la malla a la postura de reposo con el esqueleto de siempre.
   `blender -b --python juego.py -- rastreador <carpeta de juego.py>` (`huesped`, `observador`, `trepador`, `residente`, `cabrio`).
   Deja texturas en `Assets/_Project/Art/Creatures/<Nombre>/` y malla y huesos en `salida/`.
4. `CreatureModels.Install` (Unity) crea malla y material y viste el prefab y las copias de la cinemática final. Repetible. `PrototypeAssetBuilder` llama a `CreatureModels.Dress` al reconstruir los prefabs.

## Reglas

- No cambiar el nombre ni el orden de los huesos del cuerpo. Las articulaciones sí se mueven con las proporciones: los animadores leen el reposo al arrancar.
- Un solo material por criatura. El pelo fino y los hilos toman el color de una franja de muestras al pie del atlas.
- Malla y texturas salen juntas de cada ejecución: el despiece cambia de una a otra, así que no sirve rehacer solo una.
- Las láminas abiertas (la cara del Residente) deben mirar hacia fuera: Unity oculta el revés.
- El pelo del Huésped se aligera por anillos enteros; con la reducción automática se levanta en la coronilla.
- Lo que cuelga (`Colgante_…`) lo mueve `CreatureDangle`, después del animador y del susto. No cuenta para la altura ni para el suelo en `CreatureBodyPose`.
- El Residente abre la cabeza por la grieta (`ResidentAnimator.door`), no bajando la mandíbula. En la pared, la piel que se rasga va encima de su cara.

## Movimiento

`BoneRig.Swing` y `BoneRig.Reach` dan peso: tronco, cuello y cabeza llegan con muelle, cada tramo más suelto que el anterior, y se aprietan al atacar. El paso mide lo que avanza el cuerpo mientras el pie apoya.

## Triángulos (antes: 115.000–686.000 y de 5 a 13 materiales)

| Rastreador | Huésped | Observador | Trepador | Residente | Cabrío |
|---|---|---|---|---|---|
| 33.963 | 61.840 | 49.390 | 44.341 | 61.394 | 76.562 |

El Carnicero (bosque, 2026-12-24) no sale de un cuerpo esculpido en Unity: `cerdo.py` lo modela y `cerdo_juego.py` le pone esqueleto propio (65 huesos, con pelo, baba, cadena y mandil que cuelgan) y lo hornea en `salida/Swine.*`. Lo monta `PrototypeAssetBuilder.BuildSwineOnly`. 86.686 triángulos. La quijada baja y sale hacia delante al abrirse (`SwineAnimator.OpenJaw`): solo girando se metería en el cuello. Las cuencas y la nariz llevan un fondo negro: sin globos oculares, como la máscara de referencia.

Los FPS en partida están sin medir.
