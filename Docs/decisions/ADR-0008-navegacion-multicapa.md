# ADR-0008 — Navegación multicapa y Red de Escalada

- **Estado:** Propuesta (pendiente de prueba técnica de 2–3 días en la Fase 2)
- **Fecha:** 2026-12-10

## Contexto
`NavMeshAgent` no está diseñado para moverse de forma fiable por paredes y techos ni para transiciones entre superficies con orientaciones distintas.

## Propuesta
- `MovementPlanner` en el núcleo con capas: `GroundLayer` (NavMesh, todas las criaturas) y `ClimbLayer` (Red de Escalada: grafo de nodos/tramos diseñado a mano sobre techos, paredes y conductos, conectado al suelo por anclajes).
- Replicación ligera: tramo + progreso + capa; los clientes reconstruyen la posición.
- Herramienta de editor para proponer nodos y validador de conectividad.

## Alternativas descartadas
NavMesh rotadas con links; locomoción libre por raycasts; navegación volumétrica 3D.
