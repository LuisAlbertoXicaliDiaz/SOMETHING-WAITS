# ADR-0006 — Chat de voz por proximidad

- **Estado:** Aceptada. Proveedor y reglas aprobados el 2026-12-30; **falta probarla con dos equipos reales**
- **Fecha:** 2026-12-10
- **Sustituye a:** la propuesta anterior "sin chat de voz integrado; solo pings y texto".

## Decisión (aprobada)
- El juego **tendrá chat de voz por proximidad**, disponible para **todos** los jugadores.
- El chat de voz **no** es exclusivo del Comunicador.
- La distancia y los obstáculos podrán afectar la comunicación (detalle en diseño técnico posterior).
- Los dispositivos de comunicación podrán ampliar o estabilizar la comunicación.
- **Ninguna criatura** imita voces humanas, reproduce voces falsas de compañeros ni se hace pasar por un jugador.
- Los pings de interfaz no son estímulos perceptibles por las criaturas.
- **Actualización 2026-12-10 (handoff 002):** las criaturas **no pueden escuchar** el chat de voz (C-06; propuesta contraria rechazada).
- **Actualización 2026-12-10 (handoff 002):** los espectadores **no pueden comunicarse** con jugadores vivos (D-16).

## Proveedor: la voz de Epic (aprobado por el usuario el 2026-12-30)
Viene en el paquete de las salas (ADR-0010): sin paquetes nuevos, sin coste y sin otra cuenta.

| Vía | Por qué no |
|---|---|
| Vivox (Unity) | Gratis hasta 5.000 usuarios a la vez, pero suma un paquete y otro servicio además de Epic |
| Dissonance | De pago (60 $ el 2026-12-30) y la voz pasaría por la conexión del anfitrión |
| Captura propia con códec | Habría que añadir el códec y resolver ruido, cortes y retraso |

- Epic captura y envía el micrófono, y entrega la voz de cada persona **por separado**; el juego la reproduce en su cabeza.
- Hace falta la acción **Voice → `createLobbyConference`** (la guía de Epic la llama `lobbyConference`) en la política «Jugadores» del portal; comprobada activa el 2026-12-30. `createRoomToken`, `mute` y `kick`, apagadas.
- Límite de Epic: 16 personas por sala con voz.
- **Privacidad:** el audio pasa por servidores de Epic, que dice no guardarlo; sí guarda 30 días la IP y el identificador de cada conexión. El juego no graba nada: en memoria hay menos de un segundo. Se entra con el micrófono cerrado.
- **Solo en salas con código.** «Jugar solo», la conexión directa de las pruebas y los jugadores virtuales no tienen voz.

## Reglas (diseño aprobado el 2026-12-30)
| Caso | Qué pasa |
|---|---|
| En partida | Entera hasta 4 m y nada desde 35 m; entre medias baja poco a poco y de lejos pierde el brillo (el usuario pidió más alcance el 2026-12-31: «se pierde muy fácil aunque estemos cerca»; antes, 1,5–20 m; *cifras de Claude, sin confirmar*). Tras una pared o puerta cerrada queda el 60 % y solo lo grave |
| Mezcla | Una voz nunca pasa de tres cuartos de la salida, tampoco al 200 % (la mitad se quedaba corta: «muy baja aunque esté al máximo», 2026-12-31): tapaba la cinemática y el ascensor (`VoiceSpeaker.Ceiling`) |
| Ruido de fondo | `VoiceGate` calla lo que suena bastante más flojo que quien habla. Un grito ya no sube ese listón: antes, después de gritar, la voz normal quedaba en silencio varios segundos. Se aplica al recibir, porque Epic no deja tocar lo que envía. Opciones: Apagado, Normal, Fuerte. El volumen automático de Epic va apagado |
| Sala de espera, cinemáticas y pantalla final | Todos igual, sin distancia |
| Derribado | Habla con normalidad |
| Muerto | Oye a los vivos cerca de quien observa; solo le oyen otros muertos, sin distancia (D-16) |
| Silenciado | Deja de oírlo solo quien lo silencia, hasta cerrar el juego, aunque salga y vuelva |
| Se cae la voz | La partida sigue y el juego vuelve a entrar solo, insistiendo cada vez con más calma (`VoiceRecovery`). Si Epic sacó al invitado de la sala, vuelve también a la sala. Se puede silenciar y dejar de silenciar mientras tanto |
| Sin micrófono, sin permiso o rechazada por Epic | La sala se abre igual, sin voz o solo para escuchar |

- Hablar: mantener **V** o **← de la cruceta**; micrófono abierto en Opciones. En los menús la cruceta mueve el foco, así que con el mando se habla con **Y / △** (L3, descartado por el usuario el 2026-12-30) *(propuesta de Claude, sin confirmar; también lo de cinemáticas y pantalla final)*.
- Valores en `Resources/Audio/VoiceSettings.asset`.
- Al volver tras un corte (T-21), la voz vuelve con la sala. Si el corte fue del anfitrión, Epic cierra la sala y esa partida sigue sin voz.

## Piezas
| Archivo | Qué hace |
|---|---|
| `Networking/Voice/EpicVoice`, `IVoiceLine` | La voz de la sala; en las pruebas, una fingida |
| `Networking/Voice/VoiceBuffer` | Tapa los tirones de la red (60 ms) y evita que se acumule retraso (250 ms) |
| `Voice/VoiceRules`, `VoiceSettings` | Quién oye a quién y cuánto |
| `Voice/VoiceChat`, `VoiceSpeaker` | Micrófono propio y un altavoz por compañero |
| `UI/Prototype/VoiceHud` | Quién habla |

El host apunta en cada jugador su identidad de voz con lo que dice la conexión: nadie puede hacerse pasar por otro.

## Límites conocidos
- Si es el anfitrión quien pierde la sala de Epic (un corte largo de internet), Epic la cierra y esa partida se queda sin voz.
- Quién oye a quién lo decide cada equipo al reproducir: un juego modificado podría escuchar a distancia.
- Con altavoces y micrófono abierto puede haber eco.
- En la sala de espera no se puede silenciar a nadie; sí en la pausa.

## Consecuencias
- La voz es un módulo aislado (`SomethingWaits.Voice`), sin que la lógica de criaturas dependa de ella.
- El audio de voz **nunca** se conecta al sistema de percepción de las criaturas.
- Los espectadores no pueden emitir voz hacia los jugadores vivos.
