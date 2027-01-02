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

## Las cuatro cinemáticas (2027-01-01)

Las pidió el usuario: «dignas de una buena historia de terror, con un buen final, metiendo diálogos». **El guion y los planos los eligió Claude y están sin confirmar.** Los diálogos son subtítulos: no hay voces. Todo el texto está en `World/Film/FilmScript.cs`, y cada personaje tiene una frase propia para llegar y otra para salir.

Rehechas el mismo día tras su primera prueba («no parece un laboratorio secreto, parece una bodega», «se supone que debe salir hacia arriba», «no deberían entrar al ascensor corriendo», «debería explicar un poco más el lore», «un flashback de Vanesa adulta», «eso de que ya le contesté no lo entendí», los ojos «más alejados, a oscuras»):

- **Laboratorio, inicial** (47,5 s): un cartel de «estación meteorológica» en una valla. Detrás, un portón blindado en la montaña. El grupo llega bajo la lluvia y tres de ellos dicen por qué han venido. Al excavar apareció una habitación sin puerta, con la mesa puesta para uno. El ascensor pasa de 0 a 1 personas a bordo y dentro no hay nadie.
- **Laboratorio, final** (93 s): ya están en el ascensor y la puerta no cierra; el pasillo se apaga hacia ellos. Mientras suben, la Central confiesa qué había abajo: «Construimos el laboratorio encima», «Todo lo que dormía ahí aprendía a buscar gente», «Lo de esa habitación pidió seis nombres. Se los dimos». El contador marca **uno más de los que son** y todos se vuelven hacia la esquina vacía. Una trampilla se abre en el patio y la cabina **sale de la tierra**. «Nosotros contamos cuatro». La criatura aparece dentro y no sale: «No es eso lo que quería salir». La tierra se la vuelve a tragar. Abajo, la silla de la cabecera está retirada. Unas pisadas descalzas salen de la trampilla y pasan por detrás de ellos.
- **Bosque, inicial** (61 s): hoy, Vanesa vuelve a ver el humo desde la torre. «La primera vez tenía ocho años». Los años corren hacia atrás y en el mismo sitio está ella de niña, con su abuelo Andrés. El humo se apaga y se enciende; ella le hace la misma seña con la linterna. «¡No le contestes!». Y el fuego le responde a ella: «Ya me contestó». De vuelta a hoy: «Doce años después, me sigue llamando». Después, la carretera, las caras y el campamento.
- **Bosque, final** (61 s): la camioneta deja atrás a la criatura y pasa dos veces por el mismo cartel. La Central no conoce ese valle. En mitad de la carretera está la mesa, con un plato para cada uno. Se para el motor, el bosque se queda a oscuras, el fuego hace la misma seña tres veces y se abren ojos lejos, entre los troncos.

Lo que sale del laboratorio **no se ve ni se nombra**: solo una cifra, una silla y unas pisadas. Ninguna criatura habla ni imita a nadie.

## Reglas de los textos

- Nunca dicen dónde hay un objeto, qué criatura ha tocado ni cómo se comporta (D-07).
- Ninguna criatura habla ni imita voces (GDD, regla 9): escriben, golpean, respiran o hacen señas.
- Entre 60 y 650 letras, para que se lean de pie y sin pausa.
