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
| 2 | Una criatura por partida | En curso |
| 3 | Caza propia de cada criatura | En curso |
| 4 | Dos derribos, 60 s, muerte y espectador | En curso |
| 5 | Objetivos variables | Pendiente |
| 6 | Playtest de dos personas (ejecutable y guía) | Pendiente |
| 7 | Rediseño y animación del Rastreador | Pendiente |
| 8 | Sonido y sustos (la secuencia común entra en el hito 3) | Pendiente |
| 9 | Iluminación y rendimiento | Pendiente |
| 10 | Voz: comparación y recomendación | Pendiente |
| 11 | Steam: arquitectura y recomendación | Pendiente |
| 12 | Jugador, manos y objetos | Pendiente (la linterna, adelantada) |
| 13 | Documentos e historia ambiental | Pendiente |
| 14 | Puzles y ambientación de la planta alta | Pendiente |
| 15 | Integración final e informe | Pendiente |

Orden: el del handoff. Se adelantan dos cambios pequeños: linterna solo con F y 13 minutos de batería.
