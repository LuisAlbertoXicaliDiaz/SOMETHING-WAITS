# Instrucciones para agentes — SOMETHING WAITS

Aplica a todos los agentes (Claude Code, Codex, Gemini, ChatGPT).

## Antes de trabajar
1. Lee [`Docs/DECISIONS.md`](Docs/DECISIONS.md). Es la fuente única de verdad.
2. Lee [`Docs/AI_WORKFLOW.md`](Docs/AI_WORKFLOW.md): papeles, ramas y propiedad de archivos.
3. Trabaja solo en tu rama y en los archivos asignados. Solo Claude Code integra en `main`.

## Reglas no negociables
- No reintroducir al **Imitador** ni ninguna imitación de voces o voces falsas.
- **No eliminar el chat de voz por proximidad** (aprobado).
- No convertir propuestas o decisiones pendientes en definitivas.
- Las criaturas solo actúan sobre lo que perciben; no leen estado global, interfaz ni pings.
- El cliente solicita; el host valida y aplica.
- No suponer que una escena, prefab, script o paquete existe sin comprobarlo.
- No declarar terminado nada que no se haya probado.

## Código
- C# en `Assets/_Project/Code/<Módulo>/`, un `.asmdef` por módulo, namespace `SomethingWaits.<Módulo>`.
- Lógica pura separada de MonoBehaviour/NetworkBehaviour; tests en `Assets/_Project/Code/Tests/`.
- Datos de balance en ScriptableObjects, no en constantes.
- No añadir paquetes ni dependencias sin ADR.
