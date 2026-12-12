# SOMETHING WAITS / ALGO TE ESPERA

*"You taught it how to find you."*

Juego de terror cooperativo en primera persona (1–6 jugadores) para PC, desarrollado en Unity 6000.6.2f1 (URP) con Netcode for GameObjects.

## Estado
Fase 1 — Prototipo en red: implementada, pendiente de las pruebas manuales de [cierre](Docs/PHASE1_PROTOTYPE.md). Para jugar: *SOMETHING WAITS → Abrir laboratorio (Lab_01)* y Play.

## Documentación
- [Registro de decisiones](Docs/DECISIONS.md) ← fuente única de verdad
- [GDD](Docs/GDD.md) · [Alcance](Docs/SCOPE.md)
- [Criaturas](Docs/design/CREATURES.md) · [Roles](Docs/design/ROLES.md) · [Audio y comunicación](Docs/design/AUDIO_COMMUNICATION.md)
- [Diseño técnico](Docs/TECHNICAL_DESIGN.md) · [ADRs](Docs/decisions/) · [Plan de pruebas](Docs/TEST_PLAN.md)
- [Flujo de trabajo con IAs](Docs/AI_WORKFLOW.md)

## Requisitos
- Unity 6000.6.2f1
- Git + Git LFS (`git lfs install`)

## Compilar y ejecutar tests (con el Editor cerrado)
```powershell
powershell -ExecutionPolicy Bypass -File Tools\run-editmode-tests.ps1
```
