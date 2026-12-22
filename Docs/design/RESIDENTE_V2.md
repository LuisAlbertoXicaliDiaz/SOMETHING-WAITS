# El Residente, versión 2: dentro de la pared

> Estado: el usuario aprobó la **idea** el 2026-12-21 («elijo la B y un rediseño para que se vea más terrorífico»).
> Ficha completa **aprobada por el usuario** el mismo día. Los valores siguen siendo provisionales hasta probarlos y el aspecto quedó cerrado con las láminas del apartado 6. Primera versión jugable en la rama `gemini/pruebas` desde el 2026-12-21 (apartado 10).

## 1. Por qué
Palabras del usuario: «el Residente ya no me convence, no da miedo». Diagnóstico de Claude: se le ve entero enseguida, su cara
es la de un hombre normal, avisa de todo y basta con salir de su zona.

**Objetivo:** que dé miedo la propia pared. **Sería un fracaso** que volviera a ser un grandullón que anda por el pasillo, o que derribara sin aviso.

## 2. Enfoques considerados
| Enfoque | A favor | En contra |
|---|---|---|
| A. Retocar el actual | Poco trabajo | Sigue siendo un grandullón |
| **B. Vive en la pared (elegido por el usuario)** | Miedo distinto al de las demás criaturas | Comportamiento y ataque nuevos; modelo rehecho sobre el actual |
| C. Quitarlo | Muy poco trabajo | Se pierde una criatura de v1.0 (K-01) |

## 3. Cómo se vive
1. **Entrar:** no hay nadie. Pared húmeda, raíces y una respiración que sale de dentro. La señal del borde de su zona se mantiene.
2. **Hacer ruido:** un bulto recorre la pared hacia el ruido. Se para a escuchar cuando hay silencio.
3. **Ataque:** el bulto se detiene, la pared se abomba y cruje, y sale medio cuerpo con el brazo grande. Agarra y **derriba en el sitio**.
4. **Salida completa:** rara, por acumular ruidos fuertes. Sale entero un rato corto y vuelve a la pared.

## 4. Reglas
- **Percepción:** oye por la pared (vibración) y casi no ve mientras está dentro. Nunca conoce una posición que no haya percibido.
- **Contrajuego:** callar y quedarse quieto, agacharse, apartarse de las paredes, cruzar cuando el bulto está lejos, devolver la energía (su zona encoge, como ahora).
- **Aviso justo:** siempre bulto y crujido antes del brazo, y la dirección queda fijada antes de golpear.
- **Tras derribar** se aleja por la pared (D-08). No remata.
- **Sin arrastre:** el agarre no mueve al jugador (se extiende al Residente el criterio de D-12, que era del Trepador).
- **Sin voces humanas** (C-03): respiración, crujidos de hormigón, roce húmedo.
- **Escondites:** D-21 sin cambios. Desde la pared solo cuenta como «ver entrar» si ya tenía el medio cuerpo fuera y te veía.
- **Dardo:** solo le afecta con el cuerpo fuera; el brazo queda colgando y luego se retrae. Contra el bulto no hace nada.
- **Puertas y huecos:** no sale por puertas, cristales, rejas ni persianas. Entre dos tramos de pared, el bulto se hunde y reaparece; el sonido no se corta.
- **No usa conductos** y deja de cerrar puertas a distancia. Es un cambio respecto a la versión 1.
- **Nunca** ataca en escaleras, junto al inicio ni en el único paso obligatorio si no queda sitio para apartarse.
- D-14 sigue igual: no coincide con el Trepador, salvo en Pesadilla.

## 5. Valores iniciales (provisionales, irán en su ScriptableObject)
| Dato | Valor |
|---|---|
| Alcance del brazo desde la pared | 1,7 m |
| Aviso antes de golpear | 0,9 s |
| Bulto: tranquilo / hacia un ruido | 1,2 / 3,5 m/s |
| Quieto y en silencio hasta que pierde el interés | 4 s |
| Espera mínima entre dos ataques | 6 s |
| Salida completa | 3 ruidos fuertes en 40 s; dura 15 s persiguiendo a 3,6 m/s (antes 4,25; bajado a petición del usuario, 2026-12-22); espera de 180 s |

Los pasillos más estrechos que el doble del alcance no tienen centro seguro: ahí solo valen el silencio y el momento. Hay que medir cuántos son antes de fijar el 1,7.

## 6. Aspecto: el Residente actual, tomado por la pared
**Condición del usuario (2026-12-21):** no hacerlo de cero, sino usar las bases del Residente. Las primeras láminas (demacrado, sin ojos, gritando) se descartan por genéricas.

**Se conserva:** esqueleto, joroba, brazo derecho enorme, brazo izquierdo consumido, cabeza baja y adelantada, y la rejilla y los tubos de la espalda.

**Aspecto aprobado por el usuario el 2026-12-21.** Láminas en `ArtSource/Creatures/ResidenteV2/`: `residente_v2_cuerpo.png` (cuerpo y salida de la pared) y `residente_v2_caras.png` (arriba a la derecha, la cara tapada; arriba a la izquierda, la del ojo).

**Cambia:**
- El brazo grande, su hombro y las piernas pasan de carne a **hormigón** (la joroba sigue siendo de piel, como en la lámina): marcas de encofrado, agujeros redondos y alguna varilla oxidada.
- **Cabeza partida por una grieta vertical:** una mitad de hormigón liso y otra de piel.
  - **Mientras busca (cara tapada):** la piel ha crecido sobre el ojo y la boca. El ojo se mueve por debajo.
  - **Cuando te encuentra (cara del ojo):** la piel se rasga, queda un ojo sin párpado mirándote, se ven encías y dientes humanos, y la grieta se abre con colmillos.
  - El cambio es también el aviso de que ya te ha localizado. Lo decide el estado del host, igual para todos los jugadores. Al perderte, la piel vuelve a cerrarse poco a poco.
  - Si la piel que se rasga no queda bien en el modelo, se usa fija la cara del ojo.
- Los tubos y la rejilla parecen piezas del edificio que siguen conectadas a la pared.
- Menos músculo que en la lámina, sin abdominales: pecho hundido, costillas marcadas.
- Sin pantalón corto: las piernas quedan fundidas con hormigón y raíces.
- Al salir, el brazo grande va primero, y después la cabeza.

Se modifica `ResidentFactory` y se reutilizan sus huesos, zona, raíces y sonidos. La animación y el susto se adaptan a salir de la pared.

## 7. Red y técnica (criterio de Claude)
- El host decide tramo de pared, posición, estado y golpe. Los clientes dibujan el bulto con esos datos; también quien se reconecta.
- Los tramos de pared válidos se calculan al generar el mapa, no a mano.
- Mientras está dentro no tiene colisión ni bloquea a jugadores o a otras criaturas.
- Se conserva de la versión 1: la zona que crece y encoge, las raíces, el oído y el alejamiento tras golpear.
- El modelo actual se guarda hasta que el nuevo esté aprobado.

## 8. Orden
1. **Prueba desechable** en una sala aparte, con formas simples: bulto, sonido, aviso y brazo. El usuario decide si da miedo.
2. Láminas de aspecto: **hecho**.
3. Comportamiento definitivo con pruebas y red.
4. Modelo, animación, susto y sonidos.
5. Integración en el laboratorio, nota del Residente al día y prueba con dos jugadores.

El paso 1 se saltó el 2026-12-21: el usuario pidió probarlo ese mismo día en multijugador, así que la primera versión va directamente en el laboratorio.

## 9. Fuera de alcance
Arrastre, atravesar techo o suelo, voces, romper paredes de verdad y cambiar a las otras criaturas.

## 10. Qué hay en la primera versión
- **Hecho:** bulto que recorre la pared, aviso con cara y manos, agujero, medio cuerpo fuera con el brazo grande, vuelta a la pared, dardo solo con el cuerpo fuera y cara que se rasga en el susto. Código en `Creatures/Resident/ResidentWallBody.cs` y `WallBulge.cs`.
- **Valores usados**, distintos de los del apartado 5: alcance 1,9 m, aviso 0,95 s (puntería fija a los 0,6 s), espera de 6 s entre ataques. Están en `Data/Creatures/Resident.asset`.
- **Salida completa** (pedida por el usuario el 2026-12-21): 3 ruidos fuertes en 40 s, separados al menos 4 s; la pared revienta durante 1,7 s, sale entera, caza unos 15 s con el andar y el golpe de la versión 1 y vuelve a la pared más cercana. No la repite en 180 s. Si derriba a alguien, vuelve enseguida (D-08). El agujero se queda abierto mientras está fuera.
- **El cuerpo no choca con los jugadores** al salir: en la primera prueba en red empujó a uno al vacío.
- **Sin hacer:** modelo definitivo con brazo y piernas de hormigón, y medir los pasillos sin centro seguro.
- **Paredes:** `Data/World/WallPatches_Lab.asset`. Hay que recalcularlas cada vez que se regenera el laboratorio: menú «SOMETHING WAITS/Residente/Preparar paredes del laboratorio».
- **Volver al antiguo:** quitar `LivesInWall` en `Data/Creatures/Resident.asset`.
