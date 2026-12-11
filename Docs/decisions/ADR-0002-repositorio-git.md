# ADR-0002 — Repositorio y control de versiones

- **Estado:** Aceptada
- **Fecha:** 2026-12-10

## Decisión
- **GitHub privado** con **Git LFS** para binarios (modelos, texturas, audio, vídeo, fuentes).
- `main` protegida: solo Claude Code integra en `main`.
- Otros agentes trabajan en ramas propias: `codex/<tarea>`, `gemini/<tarea>`, `proto/<tarea>`.
- YAML de Unity con `UnityYAMLMerge` (ver `.gitattributes`).
- Cada escena `.unity` tiene un único responsable; escenas aditivas por mapa.

## Consecuencias
- Repositorio creado el 2026-12-10: `LuisAlbertoXicaliDiaz/SOMETHING-WAITS` (privado).
- **La protección de ramas no está disponible** en repositorios privados con el plan gratuito de GitHub (respuesta HTTP 403). Hasta disponer de GitHub Pro o equivalente, la protección de `main` se aplica **por proceso** (ver `AI_WORKFLOW.md`): solo Claude Code integra en `main`, sin force-push.
- Vigilar las cuotas de almacenamiento y ancho de banda de LFS cuando crezca el arte.
