# Dogdi · The Hound

> **Diseño aprobado por el usuario (2026-12-26, «Lo apruebo»). Construido en local el mismo día; falta que lo pruebe.** También aprobó la celda, el modelo de pelo largo y los movimientos.
> Marcas: **[U]** lo pidió o aprobó el usuario · **[C]** lo propuso Claude y quedó aprobado con el diseño; los números se ajustan en pruebas.
> Imagen y modelo de concepto: `SOMETHING-WAITS-GEMINI/BuildLogs/ConceptosCriaturas/7_hound.png` (fuera de git).

## Qué se busca

Un perro que da miedo y pena. Primero son dos ojos rojos en lo oscuro; luego un ladrido y lo tienes encima; al final entiendes a quién estaba guardando.

**La regla que aprende el jugador:** busca los ojos, no te acerques y, si ladra, apártate del salto o cierra una puerta; la luz solo ayuda si se la mantienes en la cara. **[C, 2026-12-27]** Antes era «alúmbralos y no te quedes a oscuras». **[C]** Sustituye a la regla anterior («no corras, no lo alumbres, no le des la espalda»), que ya no encaja con lo que pidió el usuario.

## Historia

- **[U]** Dogdi era un perro de pruebas del Bioterio. Su cuidador se encariñó con él.
- **[U]** Los experimentos lo cambiaron y acabó matando a su cuidador. Escapó.
- **[U]** Conserva recuerdos de él. Guardó en su celda lo que tenía valor, y ataca o ladra a quien se acerca.
- **[C]** Arrastró también el cuerpo hasta la celda. Un guardia vio al muerto y puso el candado para que el perro no volviera a entrar. Dogdi quedó fuera y desde entonces ronda la celda.
- **[C]** Es el **cuidador de noche**, no el del cuaderno que ya existe: aquel es el hermano de El Cabrío y su historia no se toca.
- **[C]** La placa del collar dirá «DOGDI» en lugar de «BIOTERIO». El juego lo llama The Hound, como a las demás en inglés; su nombre se descubre leyendo.

### Textos **[C]**

**En la pared, junto a la celda · «Aviso de seguridad»**
> El candado lo he puesto yo. No es para que no salga: ya está fuera.
>
> Es para que no vuelva a entrar con él. Cuando me acerqué a tapar el cuerpo me ladró desde lo oscuro, y no me ladraba a mí. Me pedía que me fuera.

**Dentro, en la mano del cuidador · «Diario del cuidador de noche»**
> Hoy le he puesto nombre: Dogdi. Está prohibido. Cuando lo digo bajito, mueve la cola contra los barrotes.
>
> Le han vuelto a pinchar. Ya no quiere la luz. Le he dejado mi chaqueta y ha dormido encima.
>
> Hoy no me ha reconocido hasta que he hablado. Tenía la boca llena de sangre y me ha traído la pelota.
>
> Si un día me hace daño, no habrá sido él. Que nadie le grite. Se llama Dogdi.

## La celda

1. **[U]** Está en el Bioterio, cerrada con un candado que se abre con una llave. Abrirla es obligatorio.
2. **[C]** Va en la esquina noreste de los corrales, unos 4 × 4 m, en el sitio de un abrevadero y una valla. Barrotes, paja y puerta de reja que se abre hacia fuera. Desde fuera se ve el bulto del cuerpo, no el objeto.
3. **[U]** Dentro están el cuidador muerto, la **credencial** y su diario. La credencial ya era obligatoria: deja de repartirse al azar en el laboratorio y sale siempre aquí. Leer el diario no es obligatorio.
4. **[C]** La **llave** es de metal, con anilla, como la de la referencia. Aparece cada partida en una sala distinta del Bioterio: Recepción, Cuarto del cuidador, Lavado o Quirófano veterinario; nunca en los corrales. Se gasta al abrir, así que no ocupa hueco después.
5. **[C]** El candado es de latón con arco de acero, como el de la referencia. Se abre en 3 s, manteniendo pulsado, y suena. La cizalla no sirve: el aviso dice «Candado blindado: hace falta su llave».
6. **[C]** Dogdi **nunca muerde dentro de la celda**. Se queda fuera, a unos 6 m de la puerta, con los ojos fijos. No tapa la salida: si lo alumbras, se aparta.

## Cómo se comporta

| Momento | Qué hace |
|---|---|
| **Acecha** **[U]** | Quieto en un rincón oscuro. No se le oye ni se le ve el cuerpo; solo los dos ojos y la sonrisa de colmillos en rojo. **[U, 2026-12-26]** Con cualquier luz encima (linterna, bengala o lámpara encendida) los dientes no brillan. **[2026-12-27]** De lejos se ve la sonrisa dibujada y, a unos 2 m, la cambian sus dientes de verdad: nunca las dos. |
| **Ladra para echarte** **[U]** | La primera vez que alguien se acerca a la celda, ladra y gruñe desde lo oscuro sin atacar. A partir de ahí, ataca. |
| **Se lanza** **[U]** | Cuando pasas cerca: ladrido y, 0,7 s después, salto. El ladrido es el aviso. |
| **Te persigue** **[U]** | Unos segundos, algo más rápido que tú. Si te alcanza, te derriba y se va; no remata (D-08). |
| **Vuelve a lo oscuro** **[U]** | Va a otro rincón, distinto del último, y no ataca durante un rato. |
| **Si lo alumbras** | **[U, 2026-12-27]** La linterna ya no basta para espantarlo. **[C]** Acechando, a menos de 9 m: gruñe, se planta y ataca igual. De más lejos: cierra los ojos y va al rincón oscuro más cercano a ti. Atacando: el ladrido no se corta; desde el salto hacen falta 1 / 1,5 / 2 / 2,5 s seguidos de luz en la cara (Fácil a Pesadilla), y entonces descansa la mitad. Si está descansando, perdonando una visita a la celda o de guardia, se va como antes. |

- **[C]** Nunca sale del Bioterio y no cuenta para el máximo de dos criaturas (D-06). Está en todas las partidas del laboratorio, también en solitario, y no se elige en el menú. En Pesadilla se suma a las seis. No sale en el bosque.
- **[C]** No abre puertas: cerrarlas lo detiene. Sí pasa por los conductos agachados del Bioterio, así que ninguna sala es segura del todo.
- **[C]** La sirena de comida también lo llama. Da unos 16 s para abrir la celda, pero acuden todas las demás.
- **[C]** Cuando vuelve la luz, solo acecha en los rincones con la lámpara apagada o rota. Siempre le quedan al menos dos.
- **[C]** Cuando te llevas la credencial aúlla una vez, y a partir de ahí espera el doble entre ataques: ya no tiene qué guardar.

## Para que sea justo

- Los ojos se ven siempre **al menos 1,5 s** antes de que pueda saltar. Si no hay línea de vista a sus ojos, no salta.
- No ataca a quien está leyendo una nota, caído o escondido, ni dos veces seguidas a la misma persona si hay otra cerca.
- Ningún rincón está a menos de 3 m de una puerta ni del sitio donde sale la llave.
- Todos los jugadores ven los mismos ojos en el mismo sitio.

## Números para empezar **[C]**

| | Fácil | Normal | Difícil | Pesadilla |
|---|---|---|---|---|
| Descanso entre ataques | 45 s | 30 s | 20 s | 14 s |
| Persecución | 4 s | 5 s | 6 s | 7 s |

Iguales en todas: salta desde 4–7 m; el salto va a 7 m/s y la persecución a 5,6 m/s (el jugador corre a 5,2).

## Lo que hay que cambiar

- **Luz de los corrales.** Tienen dos brillos fijos y una luz de emergencia, puestos para que el Bioterio se viera mejor. Con ellos no hay oscuridad donde esconderse. **[C]** Bajarlos solo en los corrales; las otras seis salas se quedan igual.
- **Reparto de objetos.** Añadir la llave y la celda como zona cerrada, con la misma comprobación que evita partidas imposibles.
- **Avisar al anfitrión de quién está leyendo.** Hoy cada equipo solo sabe si lee su propio jugador; hace falta para no atacar a quien lee.
- **Criatura nueva** sobre la base común, con modelo ligero hecho en Blender a partir del concepto, esqueleto y animaciones: sentado, acecho, ladrido, salto, carrera, mordisco, huida, comer y susto.
- **Celda, candado, llave, cuidador y diario**, modelados en Blender.
- **Sonidos** de perros de verdad (grabaciones libres CC0), porque los sintéticos del Carnicero no gustaron. Antes de descargar nada se pide permiso con el nombre, el origen y el tamaño.

## Maneras de hacerlo

1. **Criatura propia que vive en el Bioterio.** Cada partida es distinta y se siente un perro. Es la que más trabajo lleva. **Recomendada.**
2. **El Rastreador con cuerpo de perro.** Más barato y ya acecha a oscuras, pero se jugaría como otro Rastreador y no guardaría la celda.
3. **Un susto preparado, sin inteligencia.** Lo más barato, pero a la segunda partida ya sabes dónde sale.

## Fuera de este encargo

Que salga en el bosque o fuera del Bioterio, calmarlo con su nombre o su pelota, domesticarlo, y que aparezca en las cintas o en las cinemáticas.

## Cuándo está hecho

- La credencial sale siempre en la celda y la llave siempre en una sala permitida, en muchas partidas simuladas y en las cuatro dificultades, sin ninguna imposible.
- Pruebas de lo tocado: acecha, avisa, salta, desiste con la luz, vuelve a otro rincón, no muerde en la celda y no sale del Bioterio.
- Las pruebas de las otras siete criaturas siguen igual que antes.
- Lo prueba el usuario: solo y con dos equipos, y si los corrales quedan demasiado oscuros.

## A criterio de quien lo construya

Rincones exactos (de 8 a 10), postura de cada animación, forma de reutilizar las cerraduras actuales y nombres internos. Si la esquina noreste choca con una puerta o un generador, se mueve la celda dentro de los corrales.
