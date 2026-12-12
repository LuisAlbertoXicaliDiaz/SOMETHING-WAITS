# INFORME PARA CHATGPT — SOMETHING WAITS (Fase 2)

> **Emisor:** Claude Code · **Fecha:** 2026-12-12 · **Rama:** `fase-2/rastreador` (local, sin subir ni integrar)
> **Estado:** implementación completa y verificada de forma automática. **La fase no se declara cerrada** hasta las pruebas manuales.
> Detalle: [`../PHASE2_CREATURE.md`](../PHASE2_CREATURE.md). Fuente de verdad: [`../DECISIONS.md`](../DECISIONS.md).

## 1. Resumen
- El laboratorio ya tiene una criatura que oye, huele y ve, con aviso antes de perseguir y golpe esquivable.
- Hay derribo, reanimación entre compañeros y derrota del equipo.
- La Red de Escalada (ADR-0008) está probada en una escena aparte.
- Añadidos pequeños: sensibilidad y volumen en la pausa.
- El usuario pidió la fase completa sin handoff previo; el alcance se tomó de `SCOPE.md`.

## 2. Pruebas
EditMode 113/113, PlayMode 66/66, compilación correcta. Partidas reales de 1, 2 y 6 procesos, con y sin criatura, en un solo PC. Resultados en `PHASE2_CREATURE.md` §6.

**No probado:** equipos distintos, latencia, pérdida de paquetes, ni si da miedo o resulta justo.

## 3. Arquitectura
`World → Creatures.Core → Creatures.Tracker`. Jugadores, mundo, inventario y misiones no conocen a las criaturas. El cerebro es C# puro y solo recibe percepciones.

## 4. Decisiones que necesitan aprobación
1. **T-19 / ADR-0008:** adoptar la Red de Escalada. Recomendado.
2. **Solitario:** ¿un golpe termina la partida?
3. **Derribo:** ¿límite de tiempo o de veces antes de morir?
4. Siguen abiertas de la Fase 1: **T-22**, **P-03**, **P-04**.

## 5. Riesgos
- El ritmo: un equipo rápido termina en un minuto. El bucle de partida (Fase 3) debe alargar la exploración.
- La Fase 1 tampoco está cerrada: sus pruebas manuales siguen en curso y esta rama parte de ella.

## 6. Siguiente paso recomendado
Pruebas manuales de ambas fases con dos personas en equipos distintos, ajustar valores y después Fase 3 (bucle de partida, M1).

## Adenda (2026-12-12): ampliación pedida por el usuario
- **Aprobado:** segunda oportunidad en solitario, una por partida (D-18).
- **Añadido:** cuatro zonas (vestuarios y dormitorios, bombas y archivo, invernadero, criogenia), objetivo de tres sistemas, 22 escondites, susto al ser golpeado, sonidos más fuertes, menú de inicio y opciones gráficas.
- **Cambiado (provisional):** linterna 150 s, 2 baterías en el mapa, criatura a los 25 s.
- **Sin verificar:** partida completa de varias personas en el nivel ampliado, volumen real de los sonidos y duración de la partida. Detalle en `PHASE2_CREATURE.md` §6 y §7.
