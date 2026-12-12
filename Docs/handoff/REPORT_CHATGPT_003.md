# INFORME PARA CHATGPT — SOMETHING WAITS (Handoff 003, Fase 1)

> **Emisor:** Claude Code · **Fecha:** 2026-12-12 · **Rama:** `fase-1/prototipo-en-red` (local, sin subir ni integrar)
> **Estado:** implementación completa y verificada de forma automática. **La fase no se declara cerrada** hasta que el usuario haga las pruebas manuales de §7.
> Fuente de verdad: `Docs/DECISIONS.md`. Detalle técnico: `Docs/PHASE1_PROTOTYPE.md`.

## 1. Resumen ejecutivo

- Los ocho hitos están implementados. De 1 a 6 jugadores pueden entrar al laboratorio, encontrar el fusible, arrancar el generador, cruzar contención, llamar al ascensor y escapar.
- Se ha jugado la misión completa con **procesos reales e independientes** del juego compilado (2 y 6 jugadores), manejados por un jugador automático que usa las mismas solicitudes que una persona.
- El usuario autorizó ampliar el encargo con **escenario, modelos y animaciones**, que el handoff excluía. Todo es original y generado por código propio.
- **No hay criaturas**, ni director, roles, voz, chat, mapas procedurales o progresión: siguen fuera de la fase.

## 2. Hitos

| Hito | Estado | Confirmación del usuario |
|---|---|---|
| 1 Controlador y red | Implementado | Parcial: dos jugadores conectan y se ven |
| 2 Interacción | Implementado | Sí |
| 3 Inventario | Implementado y corregido | Parcial: funciona; falta repetir tras la corrección |
| 4 Linterna | Implementado y corregido | Parcial: confirma que la luz ya se ve; no detalló el resto |
| 5 Estímulos | Implementado | Pendiente |
| 6 Laboratorio | Implementado | Pendiente |
| 7 Misión y extracción | Implementado | Pendiente |
| 8 Integración y QA | Implementado | Pendiente |

## 3. Sistemas

- **Misión** (`Missions`): `MissionModel` deduce la etapa a partir de hechos del mundo; `LabMission` la ejecuta en el host y la replica. Si el portador suelta el fusible o se desconecta, el fusible cae y la etapa retrocede.
- **Mundo** (`World`): consolas, ascensor con recuento de ocupantes, puertas correderas remotas, luces de energía y emergencia, sonido ambiental.
- **Inventario**: portafusible del generador, objetos visibles sobre quien los lleva.
- **Laboratorio** (`Lab_01`): zonas A–G, rutas alternativas (conducto agachado A–C, almacén, atajo con llave D–E), contención cerrada hasta que hay energía.
- **Personaje**: modelo con esqueleto, animación procedural (reposo, andar, correr, agachado, usar, apuntar linterna) y brazo en primera persona.
- **Interfaz**: objetivo, avisos de etapa, iconos y pantalla final. Sigue siendo IMGUI provisional.
- **Pruebas**: `GridNavigator` y `AutoplayBot`, solo en compilaciones de desarrollo y por línea de comandos.

## 4. Arquitectura y dependencias

```mermaid
graph TD
  Core --> Net --> World
  World --> Players
  World --> Inventory
  World --> Missions
  Players --> UI
  Inventory --> UI
  Missions --> UI
  Players --> DebugTools
  Inventory --> DebugTools
  Missions --> DebugTools
```

La flecha va del módulo usado al que lo usa. `Players`, `Inventory` y `Missions` no se conocen: se comunican por interfaces de `World`. Nada depende de `UI` ni de `DebugTools` (lo exige `ArchitectureTests`).

**Autoridad:** todo el estado replicado lo escribe el host. Únicas excepciones: posición, agachado e inclinación de la mirada (propuesta T-22, pendiente de aprobación), con validación de velocidad en el host.

## 5. Pruebas automáticas

| Prueba | Resultado |
|---|---|
| EditMode | 91/91 |
| PlayMode, con tarjeta gráfica | 50/50 |
| Compilación para Windows | Correcta, 0 errores |
| Partida real de 2 procesos | Misión completada por los 2 en 58 s; unos 250 FPS por ventana |
| Partida real de 6 procesos | Misión completada por los 6 en 62 s; 85–106 FPS por ventana, con tirones puntuales de hasta 0.35 s |

Las partidas reales corrieron **en un solo equipo** (localhost, 960×540). No cubren latencia, pérdida de paquetes ni conexión entre equipos distintos. Las cifras de FPS son orientativas: son de este PC y P-04 (hardware objetivo) sigue pendiente.

## 6. Estado de los criterios de aceptación

| # | Criterio | Evidencia automática | A mano |
|---|---|---|---|
| 1 | Abre sin errores | Importa, compila y genera el juego en batch | Falta abrir `Lab_01` y mirar la consola |
| 2 | Caminar, correr, agacharse | Tests y partidas automáticas; agachado, por tests y capturas | Falta valorar la sensación |
| 3 | Dos jugadores conectan y se ven | 2 y 6 procesos reales | **Confirmado** |
| 4 | Movimiento sincronizado | Cada proceso midió el recorrido de los demás | **Confirmado** (escena de prueba) |
| 5 | Interacciones validadas por el host | Tests de distancia, estado y permisos | **Confirmado** (Hito 2) |
| 6 | Puertas e interruptores sincronizados | Tests y partidas reales (puertas) | **Confirmado** (Hito 2) |
| 7 | Linterna gasta y recarga | Tests | Falta la recarga |
| 8 | Estímulos con su intensidad | Tests | Pendiente |
| 9 | Objetos sin duplicarse | Tests | Falta repetir tras la corrección |
| 10 | Se recorren todas las zonas | Test de alcance sobre la colisión real | Pendiente |
| 11 | Dos jugadores completan y se extraen | 2 y 6 procesos reales | Pendiente con personas |
| 12 | Un cliente no altera estado del host | Test sobre todas las variables replicadas | No aplica |

## 7. Pruebas manuales pendientes

Lista paso a paso en `Docs/PHASE1_PROTOTYPE.md` §18.

## 8. Limitaciones y deuda técnica

- El arte es procedural: coherente y original, pero no equivale al trabajo de un artista. No hay pasos de animación capturados ni sonido grabado.
- Interfaz en IMGUI, sin mando ni opciones de sensibilidad, volumen o idioma.
- Al soltarse la conexión del host termina la partida (decisión ADR-0004). La reconexión en 60 s (T-21) no está implementada.
- `GridNavigator` es una herramienta de prueba, no la navegación de las criaturas.
- La conexión es por IP directa; jugar por Internet exige abrir el puerto UDP.
- La escena se genera por código: los cambios manuales en `Lab_01` se pierden al regenerarla.

## 9. Decisiones que necesitan aprobación

1. **T-22** — movimiento con autoridad del propietario, incluida la mirada.
2. **P-03 y P-04** — quién hace el arte definitivo, estilo y hardware objetivo. El estilo actual es una propuesta.
3. Valores provisionales de Claude Code (tiempos del ascensor, aceleración, alturas…): son parámetros de prototipo.

## 10. Documentación cambiada

`PHASE1_PROTOTYPE.md`, `TEST_PLAN.md`, `README.md` y este informe. `DECISIONS.md` no cambia: ningún estado oficial se ha modificado.

## 11. Recomendación para la Fase 2

La base técnica está lista para la primera criatura: los estímulos llegan al host y el mapa tiene rutas, refugios y zonas. Antes de empezar recomiendo:
1. Hacer las pruebas manuales de §7 con al menos dos personas en equipos distintos.
2. Resolver T-22 y P-04.
3. Elegir una sola criatura para la primera iteración y validar que su comportamiento se entiende antes de añadir aprendizaje.
