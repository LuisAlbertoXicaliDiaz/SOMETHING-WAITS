# Mapa del bosque · Estación Forestal 02

Estado: **pedido por el usuario el 2026-12-24** («haz el mapa pero a buen tamaño y sin segundos pisos…», «el objetivo que sea juntar 6 muestras del 07 alrededor del mapa»). Implementado en local; **falta que lo pruebe**. La trama de las notas es provisional (ver [`LORE.md`](LORE.md)).

## Tamaño

Recinto vallado de unos 89 × 75 m, todo en una planta. Trece edificios pequeños unidos por senderos que forman anillos: casi nunca hay que volver por donde se vino.

## En qué se basa

| Lugar real | Qué se ha tomado |
|---|---|
| [Camp Wishe](https://www.scoutingny.com/?p=3926) ([interiores](https://www.scoutingny.com/?p=3930)) | Fachada normal junto a la carretera, comedor con porche entre dos pinos altos, cocina y cámara fría, cabañas numeradas y con cosas escritas, enfermería, lago |
| [Chernóbil-2 / Duga](https://dark-tourism.com/index.php/1067-duga) | Carretera militar de losas de hormigón y antena que se ve desde todas partes |
| [Camp Beechwood](https://abandonedin360.com/abandoned-commercial-properties/camp-beechwood/) | Corro del fuego y construcciones sueltas entre árboles |
| [Orientarse en un juego oscuro](https://www.gamedeveloper.com/design/navigation-and-wayfinding-in-a-quot-dark-game-quot-part-1) | Mapa contenido, siluetas grandes que orientan y recorridos en anillo |

Se orienta uno por tres siluetas (antena con pilotos rojos, chimenea de calderas y lago), por los postes con tablas de cada cruce y por los planos con el punto «usted está aquí».

## Misión: seis muestras del 07

1. Abrir la verja desde la garita.
2. Reunir **seis muestras del 07**. Hay una en cada zona: estación, comedor, cabañas, lago, garaje y antena. El objetivo dice cuántas van y **qué zonas faltan**.
3. Con la sexta vuelve la corriente en todo el recinto. Se llama al teleférico.
4. Aguantar hasta que llega y marcharse todos.

- El sitio exacto se sortea en cada partida entre 23 posibles; como mucho tres quedan tras una puerta con llave (`SpecimenHunt`).
- Los frascos no ocupan hueco: cuentan para todo el equipo. Golpean el cristal cuando alguien se acerca (9 m), con subtítulo. Cogerlos hace ruido.
- No hay fusibles, generadores ni escáner. Las tarjetas y herramientas abren la enfermería, Dirección, la cámara fría, el almacén, la cabaña del guarda, la transmisión y el búnker.
- D-13 se mantiene: las rejillas solo están en interiores.

## Encargos: tres misiones opcionales de exploración

Pedido por el usuario el 2026-12-24 («buenas misiones de exploracion»). **Las tres las propuso Claude y están sin confirmar.** Ninguna hace falta para escapar. Las hace el equipo entre todos; al empezar una, aparece debajo del objetivo con lo que falta.

| Encargo | Qué se hace | Qué se gana |
|---|---|---|
| **La ronda del guarda** | Firmar cinco relojes de ronda en cualquier orden: verja, comedor, cabañas, lago y antena | Se abre el arcón del vestíbulo: lanzadardos, jeringa, batería y la última nota del guarda |
| **La línea de la antena** | Conectar tres cajas en su orden: garaje, estación y antena. Fuera de orden salta entera y hace ruido. El orden lo da una nota y las muescas de cada caja | La antena dice **en qué edificio** está cada muestra que falta |
| **Los faroles del lago** | Encender los tres faroles: acampada, cabaña 3 y muelle. Se quedan encendidos | Aparece la luz del lago y se abre la caja de la orilla: señuelo, jeringa, batería y otra nota |

Código en `World/Errands/` y montaje en `PrototypeAssetBuilder.ForestErrands.cs`.

## Ambiente

Pedido por el usuario el 2026-12-24 («un poco mas de luz y haz mas tenebroso el bosque»). **Los detalles los eligió Claude y están sin confirmar.** Nada de esto da pistas de la misión.

- Luna y luz ambiental algo más altas; niebla a ras de suelo en doce hondonadas.
- **Niebla densa** (usuario: «que parezca como en sillent hill»): a 8 m se ve, a 15 m queda una sombra y a 20 m, nada; dentro de los edificios afloja. Bancos que cruzan despacio alrededor de cada jugador; no entran en los edificios. Solo afecta a lo que ven los jugadores, no a los sentidos de las criaturas.
- **Árboles, rocas y suelo** hechos en Blender a partir de fotos ([`TEXTURE_SOURCES.md`](../TEXTURE_SOURCES.md)); de lejos usan una versión ligera.
- Muñecos de ramas y hueso colgados sobre los senderos, seis calaveras en estacas y un matadero abandonado al oeste de la acampada.
- `ForestDread`: de vez en cuando unos ojos o una silueta se asoman tras un pino y se esconden al mirarlos; a veces suenan dos o tres pasos detrás al pararse. Cada equipo ve y oye los suyos; no hacen daño ni atraen criaturas.
- Criatura propia: el Carnicero ([`CREATURES.md`](CREATURES.md)). También es quien cruza la carretera al final de la cinemática inicial.

## Huida y variaciones

- Al escapar se ve la misma cinemática de 34 s, con decorado propio: la cabina sube por una torre de celosía entre pinos, pegada a una peña.
- Cada partida puede encadenar o atornillar puertas interiores y dejar salas sin luz, con las mismas reglas que el laboratorio. Ningún edificio se queda sin entrada.

## Rendimiento

Medido el 2026-12-24 **dentro del editor**, 1920 × 1080, calidad «PC», RTX 3060, un jugador con linterna y sin criaturas (`ForestScreenTests.FrameTimes`): entre **60 y 93 FPS**. Lo más bajo es la verja (60) y la carretera (62); lo más alto, el lago (93). Falta medirlo en el `.exe`, con el equipo completo y en el portátil.

## Dónde está cada cosa en el proyecto

- `Tools/forest-layout.json`: posiciones de edificios, senderos, valla y lago. Lo leen Unity y el dibujo del plano.
- `Tools/generate-forest-textures.py`: suelos, madera, abetos, carteles, plano y etiqueta.
- `PrototypeAssetBuilder.Forest*.cs`: terreno, bosque, edificios, muebles y misión. Menú **SOMETHING WAITS** o `BuildForestOnly`.
- `World/Match/MatchMaps.cs`: qué escena es cada mapa y las palabras que cambian (ascensor o teleférico).

El anfitrión elige el mapa en «Crear partida»; quien se une recibe el que toque.
