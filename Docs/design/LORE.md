# Historia del laboratorio

> **PROVISIONAL.** Propuesta de Claude a petición del usuario (2026-12-24, «mas notas interactivas en todo el mapa explicando el LORE»). Sin aprobar.
> Los textos están en `PrototypeAssetBuilder.Lore.cs` y `PrototypeAssetBuilder.Notes.cs`; las biografías, en `CharacterStories` y `CreatureStories`. Si cambia uno, hay que mirar los demás.

## Lo que pasó

1. **La habitación.** Al excavar los cimientos de la Instalación 04 apareció una habitación sin puerta, con una mesa, una silla y un plato puesto. Algo espera en ella. Nunca se dice qué es ni se le ve.
2. **La casa.** El edificio entero se levantó alrededor. El maestro de obras bajó a despedirse y no volvió: es El Residente.
3. **El Programa VIGIL.** (Antes «Programa Espera»; cambiado por el usuario el 2026-12-26.) Las criaturas llegaron de sitios distintos (compradas, en cápsulas, algunas ya estaban). Tras dormir encima de la habitación, todas empiezan a «ensayar» con la gente.
4. **Lo que aprende.** Cada criatura olvida al amanecer lo que aprendió esa noche. No se pierde: se lo queda lo de abajo. *«Le hemos enseñado a encontrarnos»* es el lema del juego («You taught it how to find you») y explica que las criaturas no recuerden nada entre partidas (GDD, regla 7).
5. **Las otras instalaciones.** La 01 duró nueve años; la 02, cuatro; la 03, siete meses. Cada vez aprende más deprisa.
6. **Los seis.** Lo de abajo pidió seis nombres. La Central los dio. A cada uno le falta alguien que entró allí o algo que oyó: vienen solos y creen que fue idea suya.
7. **El director** se arrepintió: quitó el fusible, ató el ascensor al escáner y pidió por escrito que no mandaran a nadie.

## Dónde se lee

| Hilo | Notas |
|---|---|
| La obra | Sótano (hojas 1 y 2), Generador (última hoja) |
| El Programa | Recepción, Archivo, Laboratorio, pasillo del ala oeste (fax de la 03), Dirección |
| Lo que espera | Observación, Celdas, Extracción, Nido, Invernadero |
| Tomás, el técnico | Vestuarios (carta de Marcos) |
| Elena, la médica | Quirófano (carta de la cirujana) |
| Héctor, el investigador | Muestras (informe 07) |
| Damián, el explorador | Depósito (hoja de conductos) |
| Valeria, la comunicadora | Entreplanta (registro de radio de las 3:12) |
| Mateo, el transportista | Muelle (hoja de ruta) |
| El Cabrío y su hermano | Bioterio |
| Dogdi y su cuidador de noche | Bioterio: aviso en la pared de la celda y diario en la mano del cuidador ([`DOGDI.md`](DOGDI.md)) |
| El susto de los tubos | Criogenia |

## La 02, el bosque (2026-12-24)

Provisional, como lo demás. La Estación Forestal 02 duró cuatro años. De ahí salieron **seis muestras del 07**, un frasco por zona, y nadie quiso llevárselas al cerrar. Son 24 notas: casi todas en `ForestLore` (`PrototypeAssetBuilder.ForestMission.cs`), y las de los dos arcones en `PrototypeAssetBuilder.ForestErrands.cs`. Qué es el 07 no se dice; las notas solo cuentan que los frascos golpean cuando hay alguien cerca.

**Andrés Robles, el guardabosques** (personaje jugable, 61 años): cuidaba el monte treinta años antes de la instalación y siguió cuando cerró. Nunca trabajó para ella. Firmaba cinco relojes cada noche y encendía tres faroles junto al lago. En la tienda de la acampada, que ha quemado dos veces, hay una mochila con su nombre que nunca fue suya. Qué hay en el lago no se dice.

## Las dos cintas VHS (2026-12-26)

Las pidió el usuario: una con las instalaciones antes del escape y otra con el escape y los ataques. **Los planos y los textos los eligió Claude y están sin confirmar.**

- **«Bienvenida»** (75 s): el vídeo de la Instalación 04 para el personal nuevo. Recepción, pasillo, almacén, tanques, invernadero, corrales del Bioterio, criogenia, quirófano y cabina de observación de la planta alta, contención y la foto de grupo. «Somos ochenta y cuatro. Nos conocemos todos.» Algo va mal en varios planos: el animal del corral es el Cabrío y nadie lo mira, un sujeto abre los ojos, el paciente del quirófano echa la cabeza atrás y mira a la cámara, el Huésped también, y en la foto sobra alguien. Acaba con: «Si de noche oye golpes, no conteste».
- **«Noche del cierre»** (106 s): copia de las cámaras, de las 02:13 a las 02:41, y lo que grabó una becaria con su videocámara. El Trepador rompe el tubo 3 y se lleva a la doctora; el Observador levanta al guardia del cuello; en el almacén, el Trepador espera encima de una estantería y sube al mozo por la cabeza; el Huésped sale de la celda 02 y estrella contra el suelo al ayudante; se va la luz y el Rastreador arrastra al químico; el Cabrío embiste a dos que aporrean una puerta cerrada; en el Bioterio, el veterinario se encierra en una jaula, el Cabrío pasa de largo y vuelve; en la planta alta las luces se apagan detrás de la enfermera, y en el quirófano el Huésped está a su espalda; la becaria graba cómo cae el director y luego cae ella; al final, el pasillo con los cuerpos, el Observador y «¿HAY ALGUIEN AHÍ?».

No hay voces en ninguna. La segunda es cruda y con sangre a petición del usuario. La primera cinta está en la acampada y la segunda, en el búnker.

**El personal que sale** (director, doctora, becaria, químico, ayudante, guardia, operario, recepcionista, mozo de almacén, veterinario y enfermera) no son los protagonistas, que nunca trabajaron allí, y no lleva linterna. **Elegido por Claude, sin confirmar:** que no salga ningún protagonista, los once oficios, qué pasa en cada sala y quién muere a manos de qué criatura. No tienen nombre.

## Reglas de los textos

- Nunca dicen dónde hay un objeto, qué criatura ha tocado ni cómo se comporta (D-07).
- Ninguna criatura habla ni imita voces (GDD, regla 9): escriben, golpean, respiran o hacen señas.
- Entre 60 y 650 letras, para que se lean de pie y sin pausa.
