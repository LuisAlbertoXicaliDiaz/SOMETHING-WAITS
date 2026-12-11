# ADR-0003 — Netcode for GameObjects con host autoritativo

- **Estado:** Aceptada
- **Fecha:** 2026-12-10

## Decisión
- **Netcode for GameObjects** + **Unity Transport** en desarrollo; transporte/sesiones de **Steam** en la fase de vertical slice, detrás de una interfaz propia.
- **Host autoritativo** (servidor de escucha, sin servidores dedicados).
- El host ejecuta criaturas, director, objetivos y valida habilidades, enfriamientos, recursos e interacciones.
- **Regla de código:** el cliente *solicita* (p. ej. "intentar reparar"); el host comprueba distancia, estado, recursos, enfriamiento y condiciones antes de aplicar el resultado. Ninguna RPC de cliente aplica resultados directamente.
- El multijugador existe **desde la Fase 1**: jugar en solitario = host con un jugador.

## Consecuencias
- El host tiene ventaja de latencia e información; aceptable en un juego cooperativo.
- Multiplayer Play Mode simula como máximo 4 jugadores por instancia: las pruebas de 5–6 jugadores requieren builds independientes.
- Si el host cae, la partida termina (ADR-0004).
