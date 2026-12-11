# ADR-0001 — Versión de Unity

- **Estado:** Aceptada
- **Fecha:** 2026-12-10

## Contexto
El equipo tiene instalada Unity **6000.6.2f1**. Cambiar de versión a mitad de producción es caro.

## Decisión
Usar **Unity 6000.6.2f1** mientras los paquetes necesarios sean compatibles. No actualizar sin una razón técnica justificada, que se registrará en un ADR nuevo.

Versiones de paquetes recomendadas por este Editor (según su manifiesto interno), a fijar en `Packages/manifest.json`:

| Paquete | Versión |
|---|---|
| com.unity.render-pipelines.universal | 17.6.0 |
| com.unity.netcode.gameobjects | 2.13.2 |
| com.unity.transport | 6.6.0 |
| com.unity.inputsystem | 1.20.0 |
| com.unity.ai.navigation | 2.0.14 |
| com.unity.multiplayer.playmode | 3.0.0 |
| com.unity.multiplayer.tools | 2.2.11 |
| com.unity.test-framework | 1.8.0 |

## Consecuencias
- **Verificado el 2026-12-10:** todos los paquetes se resuelven en estas versiones y el proyecto compila en batch sin errores (`PackageVersionTests`).
- Eliminados de la plantilla por innecesarios: `com.unity.collab-proxy` (usamos Git) y `com.unity.visualscripting`.
- CI y todas las máquinas usan la misma versión.
