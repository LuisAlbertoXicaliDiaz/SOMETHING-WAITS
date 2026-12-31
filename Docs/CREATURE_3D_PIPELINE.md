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
- El Huésped lleva desde el 2026-12-29 su diseño antiguo, a petición del usuario. Para rehacerlo: `juego.py -- huesped`, después `cara_huesped.py` (dibuja los ojos y encuentra solo dónde están) y `CreatureModels.InstallGuest`, que no toca a las demás criaturas.
- Sus movimientos están en `Guest_animado.blend` (una acción por movimiento) y salen de `huesped_mover.py`: `-- hoja todos` saca fotos en `BuildLogs/Huesped/` y `-- crear` guarda el .blend y exporta `Movimientos_Guest.bytes`. Los lee `CreatureMotions`, el mismo lector que usa Dogdi. Lo que se cambie a mano en el .blend no llega al juego: hay que cambiarlo en el script. Si se rehace el cuerpo, volver a exportar.
- El pelo del Huésped se aligera por anillos enteros; con la reducción automática se levanta en la coronilla.
- Lo que cuelga (`Colgante_…`) lo mueve `CreatureDangle`, después del animador y del susto. No cuenta para la altura ni para el suelo en `CreatureBodyPose`.
- El Residente abre la cabeza por la grieta (`ResidentAnimator.door`), no bajando la mandíbula. En la pared, la piel que se rasga va encima de su cara.

## Movimiento

`BoneRig.Swing` y `BoneRig.Reach` dan peso: tronco, cuello y cabeza llegan con muelle, cada tramo más suelto que el anterior, y se aprietan al atacar. El paso mide lo que avanza el cuerpo mientras el pie apoya.

### Aturdidas

`aturdir.py` anima en Blender cómo cae, se rinde y se levanta cada criatura (`Cae`, `Rendida`, `Levanta`). Para retocar una:

- `blender -b --factory-startup --python ArtSource/Creatures/Rediseno/aturdir.py -- Goat hoja` deja las fotos en `BuildLogs/Aturdidas/`; con `crear`, escribe el `.blend` en `aturdidas/` y el archivo que lee el juego en `Resources/Aturdidas/`.
- Usa la malla y los huesos de `salida/`: si se cambia el modelo de una criatura, hay que volver a pasarlo.
- Las rodillas dan en el suelo a los 0,60 s (`HIT`, y `KneesHit` en `CreatureBodyPose`, que las pone encima del animador y las mezcla al empezar y al acabar).
- `StunKneelTests` con `-Graphics` deja las ocho en `BuildLogs/Captures/aturdidas.png`.

## Triángulos (antes: 115.000–686.000 y de 5 a 13 materiales)

| Rastreador | Huésped | Observador | Trepador | Residente | Cabrío |
|---|---|---|---|---|---|
| 33.963 | 61.840 | 49.390 | 44.341 | 61.394 | 76.562 |

El Carnicero (bosque, 2026-12-24) no sale de un cuerpo esculpido en Unity: `cerdo.py` lo modela y `cerdo_juego.py` le pone esqueleto propio (65 huesos, con pelo, baba, cadena y mandil que cuelgan) y lo hornea en `salida/Swine.*`. Lo monta `PrototypeAssetBuilder.BuildSwineOnly`. 86.686 triángulos. La quijada baja y sale hacia delante al abrirse (`SwineAnimator.OpenJaw`): solo girando se metería en el cuello. Las cuencas y la nariz llevan un fondo negro: sin globos oculares, como la máscara de referencia.

Dogdi (The Hound, 2026-12-26) también nace en Blender, en `ArtSource/Creatures/Hound/`: `hound.py` lo esculpe, `hound_juego.py` hace la malla ligera, el pelo en tiras recortadas, el esqueleto (55 huesos) y las texturas, y `hound_mover.py` sus **doce movimientos**, editables en `Hound_animado.blend`. 43.483 triángulos y un material con recorte por transparencia.

- Al revés que las demás, **no se anima por código**: `Movimientos_Hound.bytes` guarda los giros de cada hueso y `HoundAnimator` solo elige, funde y ajusta el paso a la velocidad.
- `hound_limpiar.py` va siempre después de `hound_juego.py`: quita el pelo y la punta del cuello que asomaban en la boca y endereza los dientes reflejados.
- La sonrisa roja solo sale a oscuras (`HoundSmile` mide en cada equipo la luz que le llega). De cerca brillan sus dientes de verdad, que van en su propio material (`Hound_dientes.mat`: `hound_limpiar.py` los deja al final de la malla y apunta cuántos son en `Hound.json`); de lejos, el dibujo de `hound_sonrisa.py`.
- Los ojos llevan un resplandor rojo (`HoundEyeShine`) que crece con la distancia: sin él, a 5,5 m medían dos píxeles. No alumbra y no atraviesa paredes.
- Tras tocar los movimientos: `blender -b Hound.blend --python hound_mover.py -- crear` y el menú *Prototipo → Regenerar el cuerpo de Dogdi*.
- Las texturas dependen del despliegue guardado en `salida/despliegue.npz`: si se borra, hay que hornear de nuevo (unos 14 minutos).

Los FPS en partida están sin medir.
