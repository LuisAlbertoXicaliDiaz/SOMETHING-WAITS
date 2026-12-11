# ADR-0009 — Modelo de luz jugable en servidor

- **Estado:** Propuesta
- **Fecha:** 2026-12-10

## Contexto
El servidor no puede leer la iluminación renderizada, que además depende de la GPU de cada cliente. Observador (exposición), Trepador (aversión a la luz) y Residente (energía) dependen de la luz.

## Propuesta
`LightService` en `SW.World`: fuentes de luz lógicas (volúmenes y conos) registradas y consultadas en el servidor, iguales para todos los clientes. La luz renderizada es solo presentación.
