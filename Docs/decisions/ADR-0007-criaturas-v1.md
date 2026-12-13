# ADR-0007 — Criaturas de v1.0 y núcleo compartido

- **Estado:** Aceptada
- **Fecha:** 2026-12-10

## Decisión
- Criaturas de v1.0: **Rastreador, Observador, Residente, Trepador** y, desde el 2026-12-12, **El Huésped**.
- El **Imitador queda eliminado** junto con todas sus dependencias (sensor electrónico, detector de uso de radio, engaños con voz).
- Todas comparten un núcleo (**Creature Kit**) y cada una añade comportamiento propio en su propio ensamblado. El núcleo nunca referencia a una criatura concreta.

## Consecuencias
- "Prueba de reutilización": la segunda criatura (Observador) debe añadirse sin modificar el núcleo.
- Detalle de diseño en `design/CREATURES.md`.
