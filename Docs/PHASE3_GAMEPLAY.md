# Fase 3 — Evolución del gameplay y el terror (handoff 004)

> **Rama:** `fase-3/gameplay-terror`, creada desde `fase-2/rastreador`. No toca `main`.
> Todos los valores son **parámetros de prototipo**, no decisiones de v1.0.
> Estado de cada hito en §3. Nada se marca como validado por personas hasta que alguien lo juegue.

## 1. Auditoría (2026-12-12)

| Sistema | Qué había | Qué faltaba según el handoff 004 |
|---|---|---|
| Criatura | Una sola (Rastreador), fija en la escena | Elegir una por partida; que la lista crezca sin tocar código |
| El Huésped | Aparición local inofensiva y al azar | Cazar de verdad, con red, sentidos y contrajuego |
| Criatura de observación | No existía | Crearla |
| Susto | Solo el del Rastreador, sin pantalla negra | Uno por criatura, con la secuencia de captura |
| Derribo | Sin límite de veces ni de tiempo; 5 s a salvo al levantarse | 2 recuperables, 60 s, muerte en el tercero, menos protección |
| Muerte y espectador | No existían | Crearlos |
| Objetivos | Una cadena fija; solo varía dónde están los objetos | 3–4 tipos, variables con semilla |
| Linterna | 150 s; también se encendía con el clic | 12–15 min; solo con F |
| Red | Host decide; 6 procesos probados en un equipo, versión anterior | Dos personas reales en dos equipos |
| Voz, Steam | Nada | Comparar y recomendar antes de integrar |
| Rendimiento | Sin perfilar con la planta alta; el usuario ve bajadas a 50–60 FPS al volver la luz | Medir y corregir |
| Planta alta | Seis salas con poco que hacer | Equipamiento, documentos, contraste de luz |

## 2. Canon: propuesta de adaptación y contradicciones
**No se ha cambiado ninguna decisión aprobada.** Esto necesita la respuesta del usuario:

1. **El Huésped no está en K-01** (Rastreador, Observador, Residente y Trepador). Está implementado como criatura jugable porque el handoff lo pide, con nombre provisional. Opciones: añadirlo a K-01 como quinta criatura, o que ocupe el hueco de otra.
2. **La criatura que solo se mueve cuando no la miras** se ha hecho adaptando el **Observador** de K-01, no inventando otra. Conserva su fantasía («algo te mira desde la oscuridad»), el acecho a distancia, la vista como sentido clave, la debilidad a la luz intensa y «vigilar en parejas» como contrajuego. Cambia una cosa: la *exposición acumulada* de `CREATURES.md` §4 (te daña que te mire) pasa a ser *cuánto se te acerca mientras no la miras*.
3. **D-18 frente a «dos derribos recuperables»:** en solitario nadie puede reanimarte. Se mantiene D-18: te levantas solo una vez y la siguiente caída termina la partida. Los dos derribos se aplican a partir de dos jugadores.
4. **D-16 (qué puede ver un espectador) sigue pendiente.** Provisional: el muerto solo sigue a compañeros vivos, sin cámara libre, sin hablar ni marcar.
5. **D-06 permite dos criaturas.** Aquí hay siempre una; la segunda queda para el director.
6. **K-05** propone otro orden de producción (Observador después del Rastreador, sin Huésped).
7. `REPORT_CHATGPT_004.md` ya existía (informe de la Fase 2). El de este handoff será `REPORT_CHATGPT_005.md`.

## 3. Hitos

| # | Hito | Estado |
|---|---|---|
| 1 | Auditoría y plan | **Hecho** |
| 2 | Una criatura por partida | **Implementado.** Falta jugarlo con personas |
| 3 | Caza propia de cada criatura | **Implementado.** Falta jugarlo con personas |
| 4 | Dos derribos, 60 s, muerte y espectador | **Implementado.** Falta jugarlo con personas |
| 5 | Objetivos variables | Pendiente |
| 6 | Playtest de dos personas (ejecutable y guía) | Pendiente |
| 7 | Rediseño y animación del Rastreador | Pendiente |
| 8 | Sonido y sustos | **Implementado** con audio aportado por el usuario; falta escucharlo y aclarar licencias |
| 9 | Iluminación y rendimiento | **Caída de FPS al volver la luz, corregida y medida.** Falta confirmar el parpadeo al moverse |
| 10 | Voz: comparación y recomendación | Pendiente |
| 11 | Steam: arquitectura y recomendación | Pendiente |
| 12 | Jugador, manos y objetos | Pendiente (la linterna, adelantada) |
| 13 | Documentos e historia ambiental | Pendiente |
| 14 | Puzles y ambientación de la planta alta | Pendiente |
| 15 | Integración final e informe | Pendiente |

Orden: el del handoff. Se adelantan dos cambios pequeños: linterna solo con F y 13 minutos de batería.

## 4. Cómo funciona lo hecho (hitos 2–4)

### 4.1 Una criatura por partida
- El host la elige al activarse el generador, con una semilla y los pesos de `Data/Creatures/CreatureRoster.asset` (ahora iguales). No cambia hasta que acaba la partida.
- Los clientes la reciben como objeto de red: todos tienen la misma. La interfaz nunca dice cuál es (D-07).
- **Añadir otra:** un prefab con su definición, decisiones, sonidos y susto, y una fila en la lista. Nada más.
- **Para probar una concreta:** menú *SOMETHING WAITS → Criatura de la partida*. En el bot, `-creature rastreador|huesped|observador`.

### 4.2 Qué distingue a cada una

| | Rastreador | El Huésped | Observador |
|---|---|---|---|
| Te encuentra por | Oído, olfato y rastro | Oído, vista y pistas | Vista, desde muy lejos |
| Se mueve | A cuatro patas, también por conductos | Andando, tarareando; acelera cuanto más te ve | Solo mientras nadie lo mira |
| Si te pierde | Sigue el rastro | Te corta el paso y registra sala por sala | Busca cerca y vuelve a vigilar |
| Escondites | Pasa de largo si no te vio entrar | Solo abre uno si oyó algo al lado, vio luz o te vio entrar | No los registra |
| Cómo se le gana | Silencio, agua, puertas | Callarse cuando deja de tararear; correr en distancias largas | Mirarlo, y alumbrarlo de cerca hasta que huya |

### 4.3 Derribo y muerte

| Valor (`Data/Players/VitalsSettings.asset`) | Prototipo |
|---|---|
| Derribos recuperables | 2; la tercera captura mata |
| Tiempo para ser levantado | 60 s, detenido mientras alguien ayuda |
| A salvo al levantarse | 1,5 s (antes 5) |
| Quien ayuda se interrumpe si se mueve | más de 0,8 m |

Al morir se suelta todo lo que se llevaba. El muerto mira 3 s su final y pasa a seguir a un compañero vivo; con clic cambia. La misión sigue con los vivos y se pierde si no queda nadie en pie.

### 4.4 Linterna
Solo F la enciende y la apaga. Batería: 13 minutos seguidos.

## 5. Pruebas

### 5.1 Ejecutadas (2026-12-12)
- EditMode: 141 de 141.
- PlayMode sin gráficos: 82 pasan, 0 fallan, 17 omitidas (necesitan tarjeta gráfica).
- PlayMode con gráficos: 98 pasan, 0 fallan, 1 omitida.
- **No ejecutado:** ninguna prueba en red con varios procesos tras estos cambios; los «otros jugadores» de las pruebas son cuerpos simulados en el mismo proceso. Tampoco se ha medido el rendimiento.

### 5.2 Manuales (pendientes, las hace una persona)
- [ ] Con cada criatura: ¿se entiende cómo te encuentra y cómo evitarla?
- [ ] Observador: ¿da miedo volverse? ¿se queda quieto siempre que lo miras?
- [ ] Huésped: ¿registra de forma creíble? ¿se nota cuándo deja de tararear?
- [ ] Sustos: ¿se ven bien de cerca y duran lo justo?
- [ ] Dos jugadores: los dos ven la misma criatura; reanimar, interrumpir, tercer derribo, espectador y final con un muerto.
- [ ] La linterna solo responde a F.

## 6. Primera prueba del usuario (2026-12-12)

| Lo que vio | Causa | Arreglo |
|---|---|---|
| El aviso «la linterna se enciende con F» salía en cada clic | Se mostraba a propósito | Quitado: el clic no hace ni dice nada |
| Caída de FPS al encender la luz | 40 lámparas calculaban sombras a la vez, también las que no se ven | `LampShadows`: solo las 7 más cercanas que se están viendo |
| Susto flojo, sin gritos | El grito se generaba por código con los agudos recortados | Gritos grabados, distintos por criatura; medio segundo de silencio antes; la sala desaparece y la cara llena la pantalla |
| La cámara del espectador temblaba | Partía en cada fotograma de la orientación del cuerpo muerto | Cámara propia, fija detrás del compañero y mirándolo |
| (visto de paso) Dibujos infantiles en blanco | Nombre de imagen equivocado | Corregido |

### Rendimiento medido (1920×1080, RTX 3060, i5-10400F, dentro del editor)

| Lugar | Sin energía | Con energía, antes | Con energía, ahora |
|---|---|---|---|
| Pasillo | 120 FPS | 63 | 108 |
| Laboratorio | 133 | 67 | 115 |
| Generador | 142 | 73 | 119 |
| Planta alta | 135 | 84 | 123 |

Se repite con `BuildLogs/win.sh PerformanceTests`. Es un equipo, un jugador y sin criatura en escena.

El reparto de sombras también quita una causa posible del parpadeo al moverse (el espacio de sombras no daba para 40 lámparas), pero **no se ha comprobado jugando**.

Los sonidos se han revisado por volumen y espectrograma, **no de oído**. Procedencia: `AUDIO_SOURCES.md`.

Pruebas tras estos cambios: EditMode 141 de 141; PlayMode con gráficos 101 de 103, y las 2 omitidas pasan aparte con ventana.

## 7. Segunda prueba del usuario (2026-12-12)

| Lo que vio | Causa | Arreglo |
|---|---|---|
| El objeto elegido no sale en la mano | No existía ese dibujo: solo se veía la linterna, y el hueco elegido no se enviaba a nadie | El hueco se pide al host, que lo valida y lo replica (`PlayerInventory.heldSlot`); `HeldItemVisuals` lo enseña en la mano izquierda, al propietario y a los demás |
| La criatura tarda en atrapar | Se paraba en seco al avisar: bastaba con seguir andando para salir del alcance, y luego tardaba más de un segundo en volver a intentarlo | Avanza durante el 60 % del aviso y se compromete en el resto |
| El sonido de captura es bajo | El grito competía con todo lo demás y tenía margen de volumen y distorsión | Sonidos nuevos (`*_captura_*`) y el resto del juego baja al 5 % durante la captura |
| Con dos jugadores solo sale una criatura | **Intencional** (§2 y §4.1) | Ninguno. D-06 permite dos como máximo, pero no hay selección de dificultad y la segunda queda para el director |
| Lámparas tapadas ocupan el reparto de sombras | Se elegían solo por encuadre y distancia | `LampShadows` descarta las que una pared tapa del todo y quedan más lejos que su alcance |

### Golpe (valores de prototipo, en `Data/Creatures`)
Aviso de 0,45 s en las tres (antes 0,50 / 0,65 / 0,60), avance a 5 m/s, alcance del Huésped 1,90 m (antes 1,75). Con latencia, el host alarga el aviso lo que tarda la ida y vuelta, hasta 0,15 s.

| Al oír el aviso (reacción de 0,25 s) | Resultado en las tres |
|---|---|
| Quieto | Atrapado |
| Quieto y echa a correr | Atrapado |
| Andando, sigue andando | Atrapado |
| Andando y echa a correr | Se libra |

### Volumen de la captura (calculado, no escuchado)
Volumen percibido (ponderación K, primer segundo): gritos de −6,4 / −4,3 / −5,1 a −3,3 / −2,6 / −2,7 LUFS; golpes de −9,3 / −9,7 / −8,8 a −3,7 / −4,8 / −4,0 (Rastreador / Huésped / Observador). Pico real −1 dBTP en cada archivo. No se ha grabado la mezcla final.

### Lámparas (1920×1080, RTX 3060, i5-10400F, editor, un jugador, sin criatura)

| Lugar | Sin energía | Con energía, §6 | Con energía, reparto de §6 medido hoy | Con energía, ahora |
|---|---|---|---|---|
| Pasillo | 124 FPS | 108 | 110 | 117 |
| Laboratorio | 133 | 115 | 115 | 119 |
| Generador | 143 | 119 | 119 | 123 |
| Planta alta | 147 | 123 | 124 | 128 |

Sombras gastadas en lámparas tapadas, en 16 vistas: de 66 a 28. Las 28 restantes están cerca y se conservan a propósito.

### Pruebas ejecutadas
- EditMode 142 de 142. PlayMode con gráficos: 120 pasan, 0 fallan, 2 omitidas (piden ventana); esas se pasaron aparte con ventana y pasan.
- Dos procesos reales en el mismo equipo (`-hands -bait`), Rastreador:
  - Todos los cambios de mano se vieron en el otro equipo, sin duplicados y con el mismo contenido, sin retraso y con 80 ms por sentido (`Tools/net/udp_delay.py`).
  - Del aviso al golpe: 0,47–0,48 s sin retraso. Con 80 ms por sentido, 0,46 s para el host y 0,61 s para el cliente.
  - Misión completa sin criatura: los dos terminan en 109 s. El fusible se ve en la mano del otro y desaparece al colocarlo.
  - Huésped y Observador no se han probado con dos procesos; sí en las pruebas de un proceso.

### Pendiente, lo comprueba una persona
- [ ] ¿Los gritos y la música suenan bien y dan miedo?
- [ ] ¿La linterna sigue parpadeando al moverse?
- [ ] Reanimar, morir y ser espectador con otra persona en otro PC.
- [ ] ¿Se ven bien el objeto en la mano y las capturas con host y cliente en dos PC?
- [ ] ¿El golpe se siente rápido pero justo?

### Visto de paso, sin tocar
La criatura puede pasar varios minutos rondando solo el ala este si nadie entra en su oído (una partida de 4 minutos), y una vez dio media vuelta en una puerta de arriba y repitió la escalera.
