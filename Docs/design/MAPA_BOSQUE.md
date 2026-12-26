# Mapa del bosque · Estación Forestal 02

Estado: **pedido por el usuario el 2026-12-24** («haz el mapa pero a buen tamaño y sin segundos pisos…», «el objetivo que sea juntar 6 muestras del 07 alrededor del mapa»). Implementado en local; **falta que lo pruebe**. La trama de las notas es provisional (ver [`LORE.md`](LORE.md)).

## Tamaño

Recinto vallado de unos 116 × 75 m, todo en una planta (hasta el 2026-12-26 eran 89 × 75). Dieciocho edificios pequeños unidos por senderos que forman anillos: casi nunca hay que volver por donde se vino.

## La colonia del oeste

Pedida por el usuario el 2026-12-26 («expande un poco mas grande el mapa con otras cabañas»). La valla del oeste se corre 27 m y entran cinco cabañas, con senderos en anillo unidos a los de siempre, un corro del fuego y una mesa. *El número de cabañas, su carácter y las notas los eligió Claude, sin confirmar.*

| Cabaña | Qué hay |
|---|---|
| **4** | Mesa, estufa y una marca de los días en la pared |
| **5** | Literas y dibujos de niños |
| **6** | La grande: sala y dormitorio |
| **7** | La del cazador: cráneos de ciervo y banco de trabajo |
| **8** | Apartada al sur, con tablones en las ventanas y las sillas de cara a la pared |

Cada una tiene un escondite, algo que registrar y una nota. Cuentan como zona «cabañas»: sigue habiendo **una sola** muestra entre las ocho. `PrototypeAssetBuilder.ForestWest.cs`.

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
3. Encender **tres generadores**, sorteados entre ocho sitios al aire libre. El objetivo dice cuáles faltan. Hasta la sexta muestra están precintados.
4. Con los tres en marcha vuelve la corriente en todo el recinto. Se abre la **barrera de la carretera** desde su consola, junto a la garita.
5. Aguantar mientras se levanta (20 s) y marcharse todos en la **camioneta** en la que llegaron.

- El sitio exacto se sortea en cada partida entre 26 posibles; como mucho tres quedan tras una puerta con llave (`SpecimenHunt`).
- Los frascos no ocupan hueco: cuentan para todo el equipo. Golpean el cristal cuando alguien se acerca (9 m), con subtítulo. Cogerlos hace ruido.
- **Los generadores hacen ruido** (usuario, 2026-12-26): al tirar de la palanca y cada 5 s durante unos 45 s emiten un estímulo de maquinaria, así que acuden las criaturas que lo oigan; después se asientan y dejan de atraer. *Cifras y sitios elegidos por Claude, sin confirmar.* `ForestGeneratorSpots`, `NetworkGenerator`.
- No hay fusibles ni escáner. Las tarjetas y herramientas abren la enfermería, Dirección, la cámara fría, el almacén, la cabaña del guarda, la transmisión y el búnker.
- D-13 se mantiene: las rejillas solo están en interiores.

## Lago

Se puede entrar y cruzarlo a pie (usuario, 2026-12-26: «que puedas caminar por el agua del lago»). Al norte lo corta la valla. Vadearlo borra el rastro de olor, pero los pasos en el agua se oyen más, y las criaturas también entran.

## Encargos: cuatro misiones opcionales de exploración

Pedido por el usuario el 2026-12-24 («buenas misiones de exploracion»). **Las propuso Claude y están sin confirmar**; la de la torre la pidió el usuario y su contenido lo eligió Claude. Ninguna hace falta para escapar. Las hace el equipo entre todos; al empezar una, aparece debajo del objetivo con lo que falta.

| Encargo | Qué se hace | Qué se gana |
|---|---|---|
| **La ronda del guarda** | Firmar cinco relojes de ronda en cualquier orden: verja, comedor, cabañas, lago y antena | Se abre el arcón del vestíbulo: lanzadardos, jeringa, batería y la última nota del guarda |
| **La línea de la antena** | Conectar tres cajas en su orden: garaje, estación y antena. Fuera de orden salta entera y hace ruido. El orden lo da una nota y las muescas de cada caja | La antena dice **en qué edificio** está cada muestra que falta |
| **Los faroles del lago** | Encender los tres faroles: acampada, cabaña 3 y muelle. Se quedan encendidos | Aparece la luz del lago y se abre la caja de la orilla: señuelo, jeringa, batería y otra nota |
| **Las tres columnas** | Encender tres señales de humo (sur, oeste y lago) y marcarlas desde lo alto de la torre, en la mesa del buscador de incendios. La mesa no responde hasta que arden las tres | El arcón de la torre: lanzadardos, jeringa, batería y una nota. Se enciende el farol de la caseta |

Código en `World/Errands/` y montaje en `PrototypeAssetBuilder.ForestErrands.cs` (la torre, en `ForestTower.cs`).

## Torre de vigilancia

Pedida por el usuario el 2026-12-24. Está al este de la carretera, con sendero y rótulo propios. De madera, con cuatro tramos de escalera, balcón y caseta acristalada de 7 × 6,5 m a 10,4 m de altura (agrandada el mismo día: «la torre esta muy chica no hay nada que ver»): radio, estufa, librería, tablero de fotos, alcoba, catalejo y campana. Cuatro escondites: ropero, catre, leñera del balcón y leñera del cobertizo del pie. **Desde arriba la niebla queda debajo como un mar que tapa el suelo**; solo asoman las copas y las columnas de humo. Las criaturas también pueden subir.

## Dónde buscar objetos

Pedido por el usuario el 2026-12-24 («mas lugares para buscar objetos mas acordes al bosque y no tanto los del laboratorio»). En cabañas, comedor, garaje, calderas, archivo y casa de botes: roperos, alacenas, baúles y leñeras en lugar de taquillas y armarios de chapa. Al aire libre, junto a los senderos: tocones huecos, mochilas, una hielera, una caja de pesca, leñeras, colmenas y una despensa contra osos. La enfermería, el laboratorio, la transmisión y el búnker conservan los suyos. Lista en `ForestContainers()` y formas en `PrototypeAssetBuilder.ForestContainers.cs`.

## Cintas VHS

Pedidas por el usuario el 2026-12-26. Hay dos y no son parte de la misión: «Bienvenida», junto al fuego de la acampada, y «Noche del cierre», en el escritorio del búnker. Se ven en el **televisor del Archivo**, en la Estación Forestal: con una cinta encima, al interactuar entra en el vídeo y empieza. La ve todo el equipo a la vez. La cinta se queda en el aparato, así que no vuelve a ocupar hueco.

**Ver completa** (pedido por el usuario): mientras corre, interactuar la pone a pantalla completa por donde vaya, a quien lo pida; se cierra con la misma tecla o Escape, y sola si te atacan o te alejas. Cuando acaba se puede ver **una sola vez más**, desde el principio y a pantalla completa. Después la cinta está gastada para todo el equipo. **Elegido por Claude, sin confirmar:** que la repetición sea una por cinta y para todo el equipo, no una por jugador, y que ya no se pueda parar.

**Elegido por Claude, sin confirmar:** los sitios, que el televisor funcione sin los generadores, que la cinta no se recupere y que su sonido no atraiga a las criaturas. Qué cuentan: [`LORE.md`](LORE.md).

Código en `Inventory/Network/VhsPlayer.cs` y montaje en `PrototypeAssetBuilder.Vhs.cs`. Televisor y cinta, en Blender (`ArtSource/Props/Televisor` y `Cinta`). La pantalla completa es `UI/Prototype/TapeHud.cs`. Las películas se ruedan en el propio laboratorio (`VhsTapeRecorder`, con `SW_CINTAS=1` o `2`; `SW_TOMA` para tomas sueltas y `SW_CINTAS=0` para mirar a los actores) y se montan con `Tools/make-vhs-tapes.py`. Los actores están en [`CHARACTER_3D_PIPELINE.md`](../CHARACTER_3D_PIPELINE.md) §17.

## Ambiente

Pedido por el usuario el 2026-12-24 («un poco mas de luz y haz mas tenebroso el bosque»). **Los detalles los eligió Claude y están sin confirmar.** Nada de esto da pistas de la misión.

- **Interiores oscuros** (usuario, 2026-12-24: «son muy iluminados por dentro y de nada sirve la linterna»): dentro de un edificio llega un 14 % de la luz de la noche, y las lámparas y luces de emergencia alumbran cerca de la mitad. Solo en el bosque; `FogBanks` y `PoweredAmbient`.
- Luna y luz ambiental algo más altas; niebla a ras de suelo en doce hondonadas.
- **Niebla densa** (usuario: «que parezca como en sillent hill»): a 8 m se ve, a 13 m queda una sombra y a 18 m, nada (el 2026-12-24 pidió un 15 % más); dentro de los edificios afloja. Bancos que cruzan despacio alrededor de cada jugador; no entran en los edificios. Solo afecta a lo que ven los jugadores, no a los sentidos de las criaturas.
- **Árboles, rocas y suelo** hechos en Blender a partir de fotos ([`TEXTURE_SOURCES.md`](../TEXTURE_SOURCES.md)); de lejos usan una versión ligera, y una se funde en la otra a lo largo de varios metros. **Los abetos jóvenes son sólidos**, con al menos 1,75 m entre uno y otro.
- **Las hojas se mueven** con el viento (usuario, 2026-12-26): abetos, hierba y helechos, en el sombreador (`ForestWind.hlsl`). No es una pista: no delata a nadie.
- Muñecos de ramas y hueso colgados sobre los senderos, seis calaveras en estacas y un matadero abandonado al oeste de la acampada.
- `ForestDread`: de vez en cuando unos ojos o una silueta se asoman tras un pino y se esconden al mirarlos; la silueta es un modelo con huesos (`ArtSource/Props/Siluetas`, `WatcherPose`) que asoma agarrado al tronco; a veces suenan dos o tres pasos detrás al pararse. Cada equipo ve y oye los suyos; no hacen daño ni atraen criaturas.
- **Chaparrones** (`ForestRain`): uno en los primeros minutos y después en dos de cada tres tandas de cinco minutos y medio. Salen del reloj de la partida: llueve a la vez para todos. No cae ni moja bajo techo, y no cambia lo que oyen o ven las criaturas.
- Tres camionetas de los guardas y tres barcas, modeladas en Blender (`ArtSource/Props/Camioneta` y `Barca`).
- Criatura propia: el Carnicero ([`CREATURES.md`](CREATURES.md)). También es quien cruza la carretera al final de la cinemática inicial.

## Huida y variaciones

- **El bosque no acaba en un ascensor** (usuario, 2026-12-26). El final es una huida en camioneta por la carretera, 34 s, con cinemática propia (`ForestEscapeFilm`): el motor no arranca, la criatura de la partida sale por la verja, prende en el último instante, la persigue y golpea la batea, y se queda atrás. En la camioneta van quienes escaparon. *Los planos los propuso Claude, sin confirmar.* El laboratorio conserva su ascensor.
- El teleférico queda como edificio que explorar, con la boca de las cabinas tapiada.
- Cada partida puede encadenar o atornillar puertas interiores y dejar salas sin luz, con las mismas reglas que el laboratorio. Ningún edificio se queda sin entrada.

## Rendimiento

Medido el 2026-12-24 **dentro del editor**, 1920 × 1080, calidad «PC», RTX 3060, un jugador con linterna y sin criaturas (`ForestScreenTests.FrameTimes`): entre **60 y 93 FPS**. Lo más bajo es la verja (60) y la carretera (62); lo más alto, el lago (93). **Es anterior a la colonia del oeste, los generadores y el viento: no se ha repetido.** El usuario lo probó el 2026-12-26 con el mapa grande y dice que los FPS van bien. Falta medirlo en el `.exe`, con el equipo completo y en el portátil.

## Dónde está cada cosa en el proyecto

- `Tools/forest-layout.json`: posiciones de edificios, senderos, valla y lago. Lo leen Unity y el dibujo del plano.
- `Tools/generate-forest-textures.py`: suelos, madera, abetos, carteles, plano y etiqueta.
- `PrototypeAssetBuilder.Forest*.cs`: terreno, bosque, edificios, muebles y misión. Menú **SOMETHING WAITS** o `BuildForestOnly`.
- `World/Match/MatchMaps.cs`: qué escena es cada mapa y las palabras que cambian (ascensor o camioneta).

El anfitrión elige el mapa en «Crear partida»; quien se une recibe el que toque.
