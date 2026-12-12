# ADR-0008 — Navegación multicapa y Red de Escalada

- **Estado:** Propuesta (prueba técnica hecha el 2026-12-12; pendiente de aprobación)
- **Fecha:** 2026-12-10

## Contexto
`NavMeshAgent` no está diseñado para moverse de forma fiable por paredes y techos ni para transiciones entre superficies con orientaciones distintas.

## Propuesta
- `MovementPlanner` en el núcleo con capas: `GroundLayer` (NavMesh, todas las criaturas) y `ClimbLayer` (Red de Escalada: grafo de nodos/tramos diseñado a mano sobre techos, paredes y conductos, conectado al suelo por anclajes).
- Replicación ligera: tramo + progreso + capa; los clientes reconstruyen la posición.
- Herramienta de editor para proponer nodos y validador de conectividad.

## Alternativas descartadas
NavMesh rotadas con links; locomoción libre por raycasts; navegación volumétrica 3D.

## Resultado de la prueba técnica (2026-12-12)
Escena aislada `Prueba_Escalada`: 18 nodos y 21 tramos sobre suelo, dos paredes laterales, pared norte, techo y conducto. Usa el cuerpo del Rastreador como maniquí; **no es el Trepador**.

| Pregunta | Resultado |
|---|---|
| ¿Se recorre suelo → pared → techo → conducto y vuelta? | Sí, sin saltos (test automático) |
| ¿Basta con replicar el tramo? | Sí: 16 bytes de datos al empezar cada tramo, sin posición continua. 30 tramos en 45 s |
| ¿Coinciden dos equipos? | Dos procesos en el mismo PC: media 2.5 mm, p95 16 mm, máximo 88 mm |
| ¿Se ve creíble? | Las patas se apoyan en paredes y techo con la misma animación procedural |
| ¿Se detectan errores de diseño? | El validador avisa de nodos sin camino al suelo |

**Sin probar:** latencia real, cambio en marcha entre NavMesh y red (los anclajes existen, pero el maniquí solo usa la red), interrupción a mitad de tramo, percepción desde el techo y una herramienta que proponga nodos.

**Recomendación:** aprobar el enfoque y resolver el enlace con `GroundLayer` al implementar el Trepador.
