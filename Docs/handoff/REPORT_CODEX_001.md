# Informe Codex 001 — Mandos Xbox y PlayStation

**Destinatario:** Claude Code
**Rama:** `codex/mandos` (base `fase-3/gameplay-terror`)
**Estado:** Implementación lista para revisión e integración; falta validación manual con hardware real.

## Objetivo y alcance

Se conectó el mando a las acciones de juego existentes y a los menús IMGUI. Se conservaron las teclas y el ratón del prototipo, se añadieron preferencias de cámara para el stick y se centralizaron la detección del último dispositivo y los nombres de botones. No se modificaron RPC, NetworkVariables, escenas, prefabs ni decisiones oficiales, y no se añadieron paquetes.

## Archivos modificados

- `Assets/_Project/Settings/InputSystem_Actions.inputactions`
- `Assets/_Project/Code/World/ControlInput.cs` y `SomethingWaits.World.asmdef`
- `Assets/_Project/Code/Players/Input/PlayerInputReader.cs`
- `Assets/_Project/Code/Players/Network/PlayerMotor.cs`
- `Assets/_Project/Code/Players/PlayerPreferences.cs`
- `Assets/_Project/Code/Players/Equipment/PlayerFlashlight.cs`
- `Assets/_Project/Code/Players/Vitals/PlayerSpectator.cs`
- `Assets/_Project/Code/Inventory/Network/PlayerInventory.cs`
- `Assets/_Project/Code/UI/Prototype/ConnectionMenu.cs`
- `Assets/_Project/Code/UI/Prototype/HudSkin.cs`
- `Assets/_Project/Code/UI/Prototype/VitalsHud.cs`
- `Assets/_Project/Code/UI/Settings/OptionsPanel.cs`
- `Assets/_Project/Code/Tests/EditMode/SomethingWaits.Tests.EditMode.asmdef`
- `Assets/_Project/Code/Tests/EditMode/Players/GamepadActionMapTests.cs` y su `.meta`

## Controles implementados

| Acción | Teclado y ratón | Xbox / nombres genéricos | PlayStation |
|---|---|---|---|
| Mover y mirar | WASD y ratón | Sticks izquierdo y derecho | Sticks izquierdo y derecho |
| Correr | Mantener Mayús | L3; se desactiva al soltar movimiento o pulsar L3 otra vez | L3; mismo comportamiento |
| Agacharse | C | B | Círculo |
| Interactuar | E | A | X |
| Usar objeto elegido | Clic izquierdo | RT | R2 |
| Linterna | F | Y | Triángulo |
| Cambiar batería | R | X | Cuadrado |
| Cambiar hueco | 1–4 o rueda | LB / RB | L1 / R1 |
| Soltar objeto | G | Cruceta abajo | Cruceta abajo |
| Espectador | Clic izquierdo / derecho | RB / LB | R1 / L1 |
| Pausa | Esc | Menú | Options |
| Menús | Enter / Esc | A aceptar / B volver | X aceptar / Círculo volver |

Los nombres cambian según la última entrada significativa. El movimiento pequeño del ratón o del stick no cambia el dispositivo mostrado. RT/R2 y el clic no activan la linterna.

La sensibilidad del stick, zona muerta, curva e inversión vertical se guardan en `PlayerPreferences` y aparecen en **Opciones → Controles**. El ratón conserva su sensibilidad actual. El campo de IP/puerto avisa que requiere teclado físico.

Al abrir cualquier menú se bloquean las entradas de juego y se consume el botón que lo cierra. La desconexión del mando activo abre pausa; no lo hace si la última entrada fue teclado o ratón. `PlayerInputReader.Simulated` conserva su ruta de entrada simulada.

## Verificación ejecutada

- EditMode completo: **153 aprobadas, 0 fallidas, 0 omitidas**.
- PlayMode con gráficos: **120 aprobadas, 0 fallidas, 2 omitidas**, total 122.
- Omitidas por los requisitos del runner: `PerformanceTests.PowerDoesNotSinkTheFrameRate` (requiere ventana y GPU mediante `win.sh`) y `ScreenCaptureTests.CaptureMenuAndHud` (requiere el editor con ventana).
- Pruebas nuevas con `InputTestFixture`: botones del mapa, exclusividad entre acciones, RT no activa la linterna, hombros/cruceta, bindings de teclado/ratón, sensibilidad estable a 30/120 FPS, zona muerta, inversión, persistencia y etiquetas PlayStation/Xbox.
- `git diff --check`: sin errores.

Los dos casos omitidos no se ejecutaron aparte en esta rama. No se han probado menús ni desconexión con un mando físico.

## Pendiente manual

- Probar un mando Xbox real y uno PlayStation, conectados por cable y Bluetooth.
- Confirmar el tacto de la sensibilidad y zona muerta en movimiento real.
- Recorrer menú principal, conexión, opciones, pausa y final usando únicamente el mando; confirmar que no se filtran acciones al jugador.
- Desconectar/reconectar el mando durante una partida y comprobar la pausa.
- Confirmar que teclado y ratón se sienten igual que antes.

## Límites y observaciones

- La clasificación PlayStation usa `DualShockGamepad`; otros `Gamepad`/`Joystick` muestran nombres Xbox. Los mandos genéricos que Unity exponga como joystick no siempre ofrecen un mapa de botones normalizado; el soporte garantizado de este encargo es Xbox y DualShock/DualSense reconocidos por Input System.
- La navegación y el bloqueo se implementaron para IMGUI existente. La cobertura automática valida el mapa de acciones y los controles puros de cámara; la integración visual de foco, el evento de desconexión y la sensación de juego siguen requiriendo prueba manual.
- El PlayMode con gráficos terminó con las dos omisiones indicadas; no se declara que esos casos hayan pasado.

## Integración

Revisar los commits de `codex/mandos` y probar en el Editor antes de integrar. No se hizo push ni merge.
