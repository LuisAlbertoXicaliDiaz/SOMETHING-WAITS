# ADR-0004 — Desconexión del host

- **Estado:** Aceptada
- **Fecha:** 2026-12-10

## Decisión
Si el host abandona o pierde la conexión, **la partida termina y todos los jugadores regresan al lobby**. **No** se implementa migración de host en v1.0.

## Consecuencias
- El cierre debe ser controlado: mensaje claro al resto de jugadores y vuelta al menú/lobby sin estados colgados.
- La migración de host puede evaluarse después del lanzamiento con un ADR nuevo.
