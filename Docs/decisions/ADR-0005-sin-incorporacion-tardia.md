# ADR-0005 — Sin incorporación tardía y reconexión de 60 segundos

- **Estado:** Aceptada (actualizada 2026-12-10, handoff 002). Reconexión implementada en local el 2026-12-30, **sin probar con dos equipos**. Lo marcado con [C] lo propuso Claude y está **sin confirmar**.
- **Fecha:** 2026-12-10

## Decisión
- En v1.0 los **jugadores nuevos** solo pueden unirse mientras la sesión está en el lobby. Una vez iniciada la partida, se rechazan conexiones de jugadores que no estaban en ella (T-17).
- **Reconexión (T-21):** un jugador que **ya formaba parte** de la partida y se desconecta dispone de una ventana de **60 segundos** para volver. Se buscará recuperar su personaje, rol e inventario **si el host sigue activo**.
- Sin migración de host: si cae el host, la partida termina (ADR-0004).

## Consecuencias
- Se evita reconstruir estado para recién llegados, pero **sí** hay que conservar y restaurar el estado de un jugador desconectado durante 60 segundos.
- Hay que distinguir en la conexión entre "jugador nuevo" (rechazado) y "jugador que vuelve" (aceptado dentro de la ventana).

## Cómo funciona la reconexión (T-21)

**Quién vuelve.** El host reconoce a la persona por la identidad de Epic que ya comprueba la conexión. Ella no la escribe ni puede cambiarla, así que nadie ocupa el sitio de otro. Por conexión directa (pruebas, jugar solo) no hay identidad y no se puede volver.

**Qué recupera.** Plaza, personaje, nombre, sitio, caídas y estado de vida, objetos, huecos, carga de la linterna, usos y espera de la habilidad, cepos y cajas puestas. Lo guarda el host justo antes de que el cuerpo desaparezca; quien vuelve no aporta nada.

**Qué no.** Lo imprescindible (llaves, tarjetas, herramientas, fusible, muestra) cae al suelo en cuanto se va, para que el equipo no se atasque. La nota de la caja fuerte también, desde ahora. Una bengala encendida cae ardiendo. La linterna vuelve apagada.

| Situación | Qué pasa |
|---|---|
| El host aún no ha notado la caída | Al volver, corta la conexión vieja, guarda lo que llevaba y se lo da a la nueva: nunca hay dos cuerpos |
| El invitado se queda sin internet | Insiste cada 2 s hasta que se acaban los 60 s |
| El anfitrión cierra la partida | Se despide y el invitado no lo intenta |
| El anfitrión desaparece sin despedirse (cierra el juego de golpe) | La sala ya no existe y nadie contesta: tras tres intentos, se para |
| El anfitrión tiene un corte de internet | Epic cierra su sala, pero su partida sigue: el invitado vuelve directamente a él. **Esa partida se queda sin voz**, porque la voz va por la sala |
| La partida termina mientras no está | Ya no puede volver |
| Alguien nuevo intenta entrar | Rechazado, como siempre |

**En pantalla.** «Se ha cortado la conexión. Volviendo a la partida… 43 s», con la línea de carga vaciándose, y Cancelar para dejarlo. Los demás leen «Ana se ha desconectado. Tiene 60 s para volver» y «Ana ha vuelto». También se puede volver escribiendo el código, por ejemplo tras reiniciar el juego.

**Decisiones sin confirmar [C]**
- El cuerpo **desaparece** mientras no está: no se queda en el mapa ni lo atacan. El equipo puede seguir y hasta irse sin él.
- Derribado se fue, **derribado vuelve**, con los segundos que le quedaban: fuera no se desangra, porque nadie puede ayudarlo. Muerto vuelve muerto.
- Escondido, vuelve en la salida del escondite.
- Mientras carga el mapa, nada lo ataca (45 s como mucho), y después tiene la misma protección que al levantarse.
- La espera de la habilidad sigue corriendo mientras no está.
- Cada caída da otros 60 s, sin límite de veces.
- Salir a propósito no reintenta solo, pero se puede volver con el código en esos 60 s.
- En la sala previa también se recupera el personaje, si nadie lo ha cogido.

**Límites conocidos**
- La cuenta de cada equipo empieza cuando **ese** equipo nota el corte, así que pueden no coincidir. Manda la del host.
- Recargar el mapa gasta parte de los 60 s en un equipo lento.
- Con tres o más, si los demás están derribados cuando se cae el único en pie, la partida se pierde sin esperarlo.
- Las criaturas lo toman por alguien nuevo: olvidan lo que habían aprendido de él.

**Piezas:** `ReturnBook` (host, quién puede volver), `PlayerRecord` e `IRemembered` (qué llevaba), `ReturnPlan` (invitado, los intentos), `PeerBook` (conexiones), y `SessionService`, que los une.

## Historial
- Versión inicial: la reconexión no estaba soportada. **Sustituido** por T-21.
- 2026-12-30: resueltos los detalles técnicos que estaban pendientes e implementada.
