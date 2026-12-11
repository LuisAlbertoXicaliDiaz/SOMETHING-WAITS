# ADR-0005 — Sin incorporación tardía y reconexión de 60 segundos

- **Estado:** Aceptada (actualizada 2026-12-10, handoff 002)
- **Fecha:** 2026-12-10

## Decisión
- En v1.0 los **jugadores nuevos** solo pueden unirse mientras la sesión está en el lobby. Una vez iniciada la partida, se rechazan conexiones de jugadores que no estaban en ella (T-17).
- **Reconexión (T-21):** un jugador que **ya formaba parte** de la partida y se desconecta dispone de una ventana de **60 segundos** para volver. Se buscará recuperar su personaje, rol e inventario **si el host sigue activo**.
- Sin migración de host: si cae el host, la partida termina (ADR-0004).

## Consecuencias
- Se evita reconstruir estado para recién llegados, pero **sí** hay que conservar y restaurar el estado de un jugador desconectado durante 60 segundos.
- Hay que distinguir en la conexión entre "jugador nuevo" (rechazado) y "jugador que vuelve" (aceptado dentro de la ventana).
- **Pendiente:** detalles técnicos de recuperación (identificación del jugador, qué pasa con su personaje durante la ausencia, qué ocurre al expirar la ventana).

## Historial
- Versión inicial: la reconexión no estaba soportada. **Sustituido** por T-21.
