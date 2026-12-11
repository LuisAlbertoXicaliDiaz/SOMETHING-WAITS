# ADR-0005 — Sin incorporación tardía

- **Estado:** Aceptada
- **Fecha:** 2026-12-10

## Decisión
En v1.0 los jugadores **solo pueden unirse mientras la sesión está en el lobby**. Una vez iniciada la partida, se rechazan nuevas conexiones.

## Consecuencias
- Simplifica la sincronización del estado de partida (no hay que reconstruir estado para un recién llegado).
- La reconexión de un jugador que se cae tampoco está soportada en v1.0 salvo decisión posterior (pendiente de confirmar si se desea).
