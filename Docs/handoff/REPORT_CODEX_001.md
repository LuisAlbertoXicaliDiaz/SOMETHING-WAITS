# Informe Codex 001 — Mandos Xbox y PlayStation

**Destinatario:** Claude Code
**Rama:** `codex/mandos` (base `ada1f23`)
**Estado:** Correcciones adicionales listas para revisión; validación manual con mandos reales pendiente.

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

---

## Revisión correctiva solicitada sobre `ada1f23`

### Hallazgos, causa y corrección

| Punto | Confirmación y causa | Corrección | Prueba / cobertura |
|---|---|---|---|
| 1. L3 correr | **Confirmado.** `PlayerMotor` y `PlayerInteractor` leen en el mismo fotograma; cada lectura volvía a consumir el flanco de `SprintToggle` y podía invertir dos veces el estado. | `PlayerInputReader` guarda y devuelve el mismo `PlayerInputFrame` durante el fotograma. `Simulated` sigue teniendo prioridad. | `SprintToggleIsStableWhenTwoConsumersReadInOneFrame`: primero falló con `SprintHeld=false`; pasó tras el arreglo. |
| 2. Pantalla final | **Confirmado por inspección.** El botón era `GUI.Button`, fuera del sistema de foco; además, Cancel con misión terminada entraba en la rama que bloqueaba el cursor. | “Volver al menú” usa `HudSkin.MenuItem`, que acepta Submit de mando y Enter. Cancel queda excluido mientras `MissionOver`. | Compilación y EditMode completos; el recorrido visual y B/Esc en la pantalla final no tienen prueba automatizada directa y quedan para comprobación manual. |
| 3. Cerrar pausa con B | **Confirmado por inspección.** El bloqueo por fotograma no cubría `IsPressed()` mientras B seguía abajo. | `GameplayInputReleaseGate` conserva bloqueada cada acción de juego que estaba presionada al cerrar el menú hasta observar que se suelta. Se aplica a cualquier acción, no solo agacharse. | `GameplayReleaseGateBlocksHeldMenuActionUntilRelease` cubre mantener, soltar y volver a pulsar; pasó. |
| 4. Foco de Crear/Unirse | **Confirmado.** `Go` reiniciaba siempre a índice 0, coincidente con el botón que abrió la página. | Crear/Unirse inicia con el foco del botón de conexión; al volver restaura el índice de origen. | `MenuFocusCanStartOnConnectAndRestoreSourceItem` pasó. No recorre por sí misma cada pantalla IMGUI. |
| 5. Pausa dependiente del orden de Update | **Confirmado por inspección.** Renovar el bloqueo solo en `ConnectionMenu.Update` permitía una lectura previa en el mismo fotograma. | Estado persistente de menú en `ControlInput`, consultado directamente por `PlayerInputReader`; la acción de pausa también se consulta en la lectura. Movimiento, mirada, correr, agacharse e interactuar quedan vacíos mientras el menú está abierto. | `GameplayReaderReturnsEmptyWhileMenuIsOpen` pasó. La matriz completa de botones del menú no está automatizada. |
| 6. Indicaciones de espectador | **Confirmado.** Los textos de ratón estaban intercambiados en `VitalsHud`. | `VitalsHud` toma ambas indicaciones de `ControlInput.Prompt`, cuya asignación corresponde a las acciones Next/Previous. | `SavedMasterVolumeLoadsBeforeSceneAndSpectatorKeyboardPromptsMatchActions` verifica la correspondencia de teclado; pasó. |
| 7. Texto fijo de batería | **Confirmado.** `EquipmentText` decía siempre R. La búsqueda no encontró otros textos fijos de botones en UI/World. | El aviso se genera con `ControlInput.Prompt("Battery")`; se añadió una variante por dispositivo para probar las etiquetas. | `EquipmentBatteryPromptUsesCurrentDeviceButton` verifica X, □ y pasó. |
| 8. Repetición de Opciones | **Confirmado por inspección.** El foco repetía cada 0,15 s desde el primer movimiento y Resolución heredaba esa repetición horizontal. | La navegación ahora espera 0,35 s al empezar y repite cada 0,12 s. `Rows.Step` consume y descarta la repetición para la fila Resolución; `OptionsPanel.Display` no se modificó. | EditMode compila y pasa; falta una prueba temporal automatizada y revisar el comportamiento visual con mando. |
| 9. Carga de volumen | **Riesgo confirmado.** La carga ocurría en `SubsystemRegistration`, con orden no garantizado respecto a `AudioMix.Reset`. | Solo las cachés vuelven a null en `SubsystemRegistration`; el volumen guardado se carga en `BeforeSceneLoad`. | Prueba por reflexión verifica el momento de inicialización y ejecuta la carga, comprobando `AudioMix.Master` y `AudioListener.volume`; pasó. |
| 10. Desconexión y aviso | **Confirmado por inspección.** La pausa se activaba al desconectar cualquier mando si el último dispositivo era un mando; el aviso se limpiaba solo en una ruta. | Se compara el `deviceId` desconectado con el último dispositivo usado. El aviso se limpia al salir de pausa tanto con Cancel como con Reanudar. | `DisconnectMatchingUsesTheLastActivePhysicalDevice` verifica que otro mando no coincide; pasó. El evento real y la reaparición del aviso quedan para validación manual. |

### Verificación de esta revisión

- EditMode final: **160 aprobadas, 0 fallidas, 0 omitidas**.
- PlayMode completo con `-Graphics`: **119 aprobadas, 1 fallida, 2 omitidas**, de 122.
- La única falla fue `GraphicsPreferencesTests.PresetsApplyWithoutTouchingTheProjectAsset`. También falla ejecutada aisladamente. Al iniciar, `QualitySettings.GetRenderPipelineAssetAt(...)` ya entrega el asset runtime `PC_RPAsset (ajustes)`; después la prueba espera que `QualitySettings.renderPipeline` sea otra referencia al aplicar el preset. El módulo de gráficos y esa prueba no fueron modificados en esta tarea; la falla se reproduce por sí misma con el estado actual de preferencias y queda señalada para su propietario.
- Las dos omisiones son los casos ya documentados por el proyecto: `PerformanceTests.PowerDoesNotSinkTheFrameRate` y `ScreenCaptureTests.CaptureMenuAndHud` (requieren condiciones de ventana/GPU/editor).
- `git diff --check`: limpio. Unity creó una escena temporal de prueba no rastreada; se retiró. No se cambiaron escenas, prefabs, paquetes, red ni assets del proyecto.
- No se probaron menús con mando físico. Xbox y PlayStation por cable y Bluetooth siguen **PENDIENTES**.

### Archivos de las correcciones

- `Assets/_Project/Code/Players/Input/PlayerInputReader.cs`
- `Assets/_Project/Code/Players/PlayerPreferences.cs`
- `Assets/_Project/Code/World/ControlInput.cs`
- `Assets/_Project/Code/World/Equipment/IHandEquipment.cs`
- `Assets/_Project/Code/UI/Prototype/ConnectionMenu.cs`
- `Assets/_Project/Code/UI/Prototype/HudSkin.cs`
- `Assets/_Project/Code/UI/Prototype/VitalsHud.cs`
- `Assets/_Project/Code/UI/Settings/OptionsPanel.cs`
- `Assets/_Project/Code/Tests/EditMode/Players/GamepadActionMapTests.cs`
- `Assets/_Project/Code/Tests/EditMode/SomethingWaits.Tests.EditMode.asmdef`
