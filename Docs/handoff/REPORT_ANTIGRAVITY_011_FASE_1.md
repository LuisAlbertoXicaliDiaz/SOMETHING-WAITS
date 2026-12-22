# Informe — Encargo 011, FASE 1 (Controles, accesibilidad y tensión)

- **Carpeta:** `C:\Proyectos\SOMETHING-WAITS-IDEAS`
- **Rama:** `gemini/ideas-009`
- **Base verificada:** merge limpio con `origin/main` (confirmado `ResidentBrain.WallStage`). Sin regenerar el laboratorio ni tocar `Creatures/Resident/**`, `WallResidentBuilder.cs`, `WallResidentTests.cs` ni `Docs/DECISIONS.md`.

---

## 1. Archivos nuevos y cambiados

### Nuevos
- `Assets/_Project/Code/World/AccessibilityPreferences.cs` — Preferencias locales en `PlayerPrefs`: `ReduceCameraMotion`, `ReduceFlicker`, `TextSize` (`Normal`, `Grande`, `MuyGrande`) y `SoundSubtitles`.
- `Assets/_Project/Code/World/Audio/SoundSubtitles.cs` — Lógica pura (`SoundSubtitleLog`) y canal local (`SoundSubtitles`) con filtro por alcance audible real, dirección relativa (`delante`, `detrás`, `izquierda`, `derecha`), deduplicación y caducidad. Nunca nombra ni describe criaturas (D-07).
- `Assets/_Project/Code/Players/Input/CrouchToggleModel.cs` — Lógica pura de agacharse con un toque (correr levanta, limpieza en derribo/escondite/reaparición/menú, respeto a techo bajo).
- `Assets/_Project/Code/UI/Prototype/SoundSubtitlesHud.cs` — Dibujo de subtítulos de sonidos con estilo `HudSkin` y escala de texto.
- `Assets/_Project/Code/Tests/EditMode/Players/Phase1AccessibilityTests.cs` — Pruebas EditMode de `CrouchToggleModel`, persistencia en `PlayerPrefs` y `SoundSubtitleLog`.
- `Assets/_Project/Code/Tests/PlayMode/Phase1ControlsPlayModeTests.cs` — Pruebas PlayMode en `Lab_01` de agacharse con un toque (levantarse, correr, derribo, escondite y techo bajo) e inversión vertical del ratón independiente del stick.

### Modificados (cambio mínimo)
- `Assets/_Project/Code/Players/PlayerPreferences.cs` — `CrouchToggle` y `InvertMouseY` (independiente de `InvertY` del stick), ambos apagados por defecto.
- `Assets/_Project/Code/Players/Input/PlayerInputReader.cs` — Flanco `CrouchPressed` en `PlayerInputFrame`.
- `Assets/_Project/Code/Players/Network/PlayerMotor.cs` — Integración de `CrouchToggleModel` (limpieza en spawn, teletransporte, escondite, derribo y menú; sin tocar validación del host), inversión vertical del ratón, reducción de vaivén e inclinación en escondites (`AccessibilityPreferences.MotionScale`) y jadeo local corto al agotarse la resistencia (`ProceduralSounds.Gasp`, sin estímulo).
- `Assets/_Project/Code/World/Power/FlickerLight.cs`, `Assets/_Project/Code/World/Power/Dread.cs`, `Assets/_Project/Code/Players/Equipment/PlayerFlashlight.cs`, `Assets/_Project/Code/Creatures/Core/Runtime/CreatureJumpscare.cs`, `Assets/_Project/Code/World/Extraction/EscapeCamera.cs`, `Assets/_Project/Code/World/Intro/IntroCamera.cs` — Reducción de movimiento de cámara (`MotionScale`) y reducción de parpadeos (`ReduceFlicker`) manteniendo visibles los avisos de peligro y batería crítica. En `CreatureJumpscare.cs` solo se multiplicó la sacudida y el parpadeo de `glare`, sin tocar tiempos, cámara ni cara (`ResidentJumpscare.cs` intacto).
- `Assets/_Project/Code/World/Interaction/NetworkDoor.cs`, `NetworkGenerator.cs`, `Assets/_Project/Code/World/Extraction/NetworkConsole.cs`, `NetworkElevator.cs`, `Assets/_Project/Code/World/Steam/NetworkSteamValve.cs`, `Assets/_Project/Code/World/Sensors/NetworkMotionSensor.cs`, `Assets/_Project/Code/World/Vitals/HeartbeatAudio.cs` — Emisión local de subtítulos neutros solo dentro del alcance audible real.
- `Assets/_Project/Code/UI/Prototype/HudSkin.cs`, `IncidentReportHud.cs`, `VitalsHud.cs`, `HidingHud.cs`, `ConnectionMenu.cs`, `Assets/_Project/Code/UI/Settings/OptionsPanel.cs` — Escala de texto (`Normal`, `Grande`, `Muy grande`) en todo el HUD y Opciones, opciones nuevas en sus 3 pestañas, respiración más agitada de la rendija del escondite con `ThreatSense.Level` (respetando `MotionScale`), aviso suave + tono al completar un paso de la misión, reducción de parpadeo/movimiento del fondo del menú y comprobación segura de `GetComponent` / jugador observado desconectado.
- `Assets/_Project/Code/Players/Vitals/PlayerSpectator.cs` y `Assets/_Project/Code/Players/Visuals/CharacterAnimator.cs` — Eliminadas asignaciones por fotograma (`SphereCastNonAlloc`, reutilización de `aliveBuffer`, array estático `Sides` y eliminación de array temporal en `Pose`) y comprobación segura si `Watching` se desconecta.
- `Assets/_Project/Code/Tests/EditMode/World/IncidentReportTests.cs` — Verificación geométrica de `IncidentReportHud` sin solapamientos en 1280×720 y 1920×1080 con los 3 tamaños de texto.

---

## 2. Pruebas ejecutadas (con números)

- **EditMode completo** (`Tools\run-editmode-tests.ps1`):
  - **Resultado:** `Passed` — **379 / 379 pasan**, **0 fallan**, **0 omitidos**.
- **PlayMode — Fase 1** (`-Platform PlayMode -Graphics -Filter "Phase1ControlsPlayModeTests"`):
  - **Resultado:** `Passed` — **2 / 2 pasan**, **0 fallan**, **0 omitidos** (agacharse con un toque en los 5 escenarios + inversión vertical del ratón independiente del stick).
- **PlayMode — Regresión de jugador/escondites/linterna** (`-Platform PlayMode -Graphics -Filter "VitalsTests|HidingTests|FlashlightTests"`):
  - **Resultado:** `Passed` — **26 / 26 pasan**, **0 fallan**, **0 omitidos**.

---

## 3. Qué no se ha comprobado y qué necesita dos jugadores

- **No comprobado en esta pasada:**
  - **Capturas IMGUI del HUD** con los tres tamaños de texto a 1280×720 y 1920×1080: Unity en `-batchmode` no abre ventana GameView para `ScreenCapture.CaptureScreenshot` (igual que `ScreenCaptureTests.CaptureUiPreview1080`, que se omite en batch). El encaje de `IncidentReportHud` en los 3 tamaños y 2 resoluciones sí quedó probado por cálculo en EditMode; conviene hacer una revisión visual rápida en Editor con ventana.
  - La tanda completa de PlayMode (la pasará Claude).
- **Necesita dos jugadores:**
  - Confirmar en red real que si el jugador observado en `PlayerSpectator` se desconecta de golpe, el espectador cambia limpiamente al siguiente vivo (o vuelve a `HAS MUERTO` sin excepción en `VitalsHud`).
  - Comprobar que las preferencias locales (`ReduceCameraMotion`, `ReduceFlicker`, `SoundSubtitles`, `TextSize`) de un cliente no afectan en absoluto a los demás jugadores.

---

## 4. Valores de balance elegidos

- **Tamaño de texto (`AccessibilityPreferences.TextSizeMultiplierOf`):** Normal `1.00×`, Grande `1.18×`, Muy grande `1.34×`.
- **Subtítulos de sonidos (`SoundSubtitleLog`):** máximo `4` líneas simultáneas, duración `2,6 s`, ventana de deduplicación `0,85 s`; dirección horizontal `±42°` delante/detrás y laterales izquierda/derecha.
- **Respiración:** jadeo al agotar resistencia con `ProceduralSounds.Gasp` a volumen `0,38` (local 2D, sin estímulo); rendija de escondite acelera de `1,5` a `4,2 rad/s` y amplitud de `0,004` a `0,011` de altura según `ThreatSense.Level` (multiplicado por `MotionScale`).
- **Aviso de paso completado:** `ProceduralSounds.ConsoleBeep` a volumen `0,24` + rótulo `PASO COMPLETADO` sobre el banner del nuevo objetivo.
- **Reducir parpadeos:** frecuencias lentas de `1,4–2,4 rad/s` con variación suave en lugar de cortes rápidos de Perlin a `9–30 Hz`.

---

## 5. Dudas para el usuario

1. **Escala «Muy grande» (`1.34×`):** ¿te resulta suficiente para lectura cómoda a distancia o prefieres subirla a `1.40×` tras verla en 1280×720 en el Editor?
2. **Subtítulos de pasos propios/ajenos:** se incluyeron exactamente los 7 tipos pedidos (puertas, generador, consolas, ascensor, válvula de vapor, alarma del sensor y latido). ¿Quieres añadir también cristales/latas pisados en una iteración posterior o dejarlo así para no saturar?
3. **Propuesta para `Docs/DECISIONS.md` (sin editarlo):** no cambia ninguna regla de diseño ni autoridad de red; solo añadir en notas de accesibilidad que las opciones locales (agacharse con un toque, inversión de ratón, reducir movimiento, reducir parpadeos, tamaño de texto y subtítulos neutros de sonido) son siempre por cliente y respetan D-07.
