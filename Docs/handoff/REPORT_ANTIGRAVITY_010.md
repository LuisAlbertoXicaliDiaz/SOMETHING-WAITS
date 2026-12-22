# Informe Final — Encargo 010 (Antigravity)

- **Carpeta:** `C:\Proyectos\SOMETHING-WAITS-IDEAS`
- **Rama:** `gemini/ideas-009`
- **Estado:** Completado (Pasos 1 a 7 + regeneración `BuildLabOnly` + pruebas EditMode y PlayMode pasadas)

---

## 1. Archivos nuevos y modificados

### Nuevos
- **Parte 1 — Válvula de vapor**
  - `Assets/_Project/Code/World/Steam/SteamValveSettings.cs` — ScriptableObject de balance (duración 7 s, enfriamiento 22 s, radio 2,6 m, visión clara de cerca 1,6 m, ruido `StimulusType.Machinery`, velo máximo 0,48).
  - `Assets/_Project/Code/World/Steam/SteamCloudModel.cs` — Lógica pura de tiempos (`SteamValveClock`) y geometría simétrica de corte de vista (`SteamCloudGeometry`).
  - `Assets/_Project/Code/World/Steam/SteamCloudRegistry.cs` — Registro de nubes activas.
  - `Assets/_Project/Code/World/Steam/NetworkSteamValve.cs` — `NetworkInteractable` sincronizado por hora del servidor (host, clientes y reconexiones), con `steamParticleMaterial` asignado, cámara activa vía `Camera.GetAllCameras` (descartando `targetTexture != null`) y velo suave sin cegar.
  - `Assets/_Project/Data/World/SteamValveSettings.asset` — Asset de balance.
- **Parte 2 — Sensor de movimiento viejo**
  - `Assets/_Project/Code/World/Sensors/MotionSensorSettings.cs` — ScriptableObject de balance y colores de aviso.
  - `Assets/_Project/Code/World/Sensors/MotionSensorModel.cs` — Lógica pura de zona, velocidad horizontal, postura y tiempos.
  - `Assets/_Project/Code/World/Sensors/NetworkMotionSensor.cs` — `NetworkInteractable` + `ILockable`, luz visible antes de activar, alarma por `StimulusService` (`StimulusType.Machinery`), desactivable para toda la partida con Desarmador vía `KeyLock` (`consumeKey = false`).
  - `Assets/_Project/Data/World/MotionSensorSettings.asset` — Asset de balance.
- **Parte 3 — Informe de incidente al terminar**
  - `Assets/_Project/Code/World/Match/IncidentReportSettings.cs` — ScriptableObject (umbral ruido fuerte 20, ventana de agrupación 4 s, radio cercano 3 m, histéresis 4,2 m, enfriamiento 4 s).
  - `Assets/_Project/Code/World/Match/IncidentReportModel.cs` — Lógica pura (`IncidentReportTracker`, `IncidentReportData`, `IncidentSignals` con `ulong` `NetworkObjectId`). Excluye pasos (`Walk`, `Crouch`, `Run`), agrupa ráfagas del mismo tipo/jugador, cuenta 1 vez por visita sin ser visto (`SeenThisVisit`).
  - `Assets/_Project/Code/Missions/Network/NetworkIncidentReport.cs` — Recolector en host que usa `prey.CanBeHunted`, escucha `LabMission.StageChanged`, no envía nada durante la partida (D-07, D-16) y publica solo al terminar.
  - `Assets/_Project/Code/UI/Prototype/IncidentReportHud.cs` — Dibujo estilo `HudSkin` con cálculo de caja probado en `1280x720` y `1920x1080` sin tapar botones.
  - `Assets/_Project/Data/World/IncidentReportSettings.asset` — Asset de balance.
- **Parte 4 / Paso 6 — Variaciones por partida**
  - `Assets/_Project/Code/World/Match/MatchVariationConfig.cs` — ScriptableObject de cantidades (1–2 atajos, 1–2 rejillas, 2–4 luces, 48 intentos).
  - `Assets/_Project/Code/World/Match/MatchVariationPlan.cs` — Resolutor determinista + validador BFS monótono anti-bloqueo.
  - `Assets/_Project/Code/Inventory/Network/NetworkMatchVariations.cs` — Aplica variaciones en host con `ItemScatter.ActiveSeed` tras colocar los objetos, validando con sus posiciones reales; sincroniza puertas/rejillas por `NetworkDoor.IsLocked` (`LockedVisual` cadena/tornillos + bloqueo a criaturas) y luces fundidas por `NetworkVariable<int> deadLightsMask`.
  - `Assets/_Project/Data/World/MatchVariationConfig.asset` — Asset de balance.
- **Paso 4–7 — Constructor y ambiente**
  - `Assets/_Project/Code/DebugTools/Editor/Art/PrototypeAssetBuilder.Ideas010.cs` — Construcción por código de válvulas, sensores, informe, variaciones (cadena/tornillos) y chispazos del panel de achique.
  - `Assets/_Project/Code/World/Ambience/BilgePanelSparks.cs` — Chispazos suaves y solo visuales cuando el agua baja del 50 % (sin destellos rápidos ni estímulos).
- **Pruebas**
  - EditMode: `SteamValveTests.cs`, `MotionSensorTests.cs`, `IncidentReportTests.cs`, `MatchVariationPlanTests.cs`, `KeyLockMessageTests.cs`, `BilgePanelSparksTests.cs`.
  - PlayMode: `Ideas009PlayModeTests.cs` (escena creada por código sin `Lab_01`) e `Ideas010LabTests.cs` (sobre `Lab_01.unity` real).
- **Documentación**
  - `Docs/handoff/PROMPT_ANTIGRAVITY_010.md` y `Docs/handoff/REPORT_ANTIGRAVITY_010.md`.

### Modificados (cambios mínimos)
- `Assets/_Project/Code/Creatures/Core/Senses/CreatureSenses.cs` — `HasLineOfSight` en `CanSee` y `SeesLeakedLight` (conservando `PreyInHideout` tras el merge con `gemini/pruebas`). **Nota técnica:** `IsLitBy`, `IsObserved` y el oído (`Hear`) no se alteraron, por lo que el haz directo de la linterna aún se nota a través del vapor.
- `Assets/_Project/Code/Creatures/Core/Runtime/CreatureAgent.cs` — 1 línea en host: `IncidentSignals.NotifyServerCreatureSample(NetworkObjectId, ...)`.
- `Assets/_Project/Code/Players/Vitals/PlayerVitals.cs` — 2 líneas en host: `NotifyServerDowned()` en `ServerHit` y `NotifyServerRevived()` en `ServerRecover` solo si `IsBeingRevived && !WillRecover` (excluye segunda oportunidad en solitario D-18).
- `Assets/_Project/Code/World/Interaction/IServerInteractionHook.cs`, `Assets/_Project/Code/Inventory/Network/KeyLock.cs`, `Assets/_Project/Code/World/Interaction/NetworkInteractable.cs` — Mensajes exactos «Te falta: ...» desde `KeyLock` sin que `World` dependa de `Inventory` («Cerrada con llave» solo cuando no hay `KeyLock`).
- `Assets/_Project/Code/UI/Prototype/ConnectionMenu.cs` — Suscripción a `LocalInteractionRejectedWithMessage` y llamada a `IncidentReportHud.Draw(textAlpha)` en `DrawEnding`.
- `Assets/_Project/Code/World/Power/PoweredLights.cs` — `SetDead(bool)` (solo visual) para luces fundidas por variación.
- `Assets/_Project/Code/World/Interaction/MissionContracts.cs`, `Assets/_Project/Code/Inventory/Network/ItemScatter.cs`, `Assets/_Project/Code/Missions/Network/LabMission.cs` — `IMatchVariationApplier` y `BuildRealMandatoryPlacements()` tras `ServerEnsureLayout`.
- `Assets/_Project/Code/DebugTools/Editor/Art/PrototypeAssetBuilder.Lab.cs` y `PrototypeAssetBuilder.Notes.cs` — Llamadas a `BuildIncidentReport`, `AttachBilgePanelSparks`, `BuildIdeas010Devices`, `BuildMatchVariations` y las 3 notas nuevas.
- Escena y assets regenerados solo con `BuildLabOnly`: `Assets/_Project/Scenes/Lab_01.unity`, `Assets/_Project/Art/Models/Lab.asset`, `Assets/_Project/Data/World/NavMesh_Lab.asset`.

---

## 2. Pruebas ejecutadas (con números)

- **EditMode completo** (`Tools\run-editmode-tests.ps1`):
  - **Resultado:** `Passed` — **372 / 372 pasan**, **0 fallan**, **0 omitidos**.
  - Incluye: `ArchitectureTests`, `SteamValveTests`, `MotionSensorTests`, `IncidentReportTests` (con exclusión de pasos, agrupación en ventana de 4 s, visitas vistas, derribados y no-solapamiento en 720p/1080p), `MatchVariationPlanTests` (600 semillas), `KeyLockMessageTests`, `BilgePanelSparksTests`, más todas las pruebas previas del proyecto.
- **PlayMode — Pruebas nuevas** (`-Filter "Ideas009PlayModeTests;Ideas010LabTests"`):
  - **Resultado:** `Passed` — **8 / 8 pasan**, **0 fallan**, **0 omitidos**.
  - Cubre: vapor corta vista pero no oído; sensor salta de pie y no agachado con recorrido por tiempo y se desactiva con Desarmador sin gastarlo; mensaje «Te falta: Desarmador»; 4 válvulas y 4 sensores alcanzables y lejos de escondites en `Lab_01`; informe oculto en partida y publicado solo al final; chispazos `< 50 %` agua sin emitir estímulos; 3 notas nuevas; variaciones con **500 semillas sobre `Lab_01` real** con bloqueo a criaturas y luces fundidas.
- **PlayMode — Tanda pedida de regresión** (`-Filter "BasementTests;VivariumTests;DockTests;DoorSwingTests;ItemScatterSceneTests;LabMissionTests;UpperFloor"`):
  - Primera pasada: **33 / 34 pasan** (1 fallo en `LabMissionTests.EveryZoneAndObjectIsReachable` porque `Nota_Direccion_Fallo` quedaba detrás del escritorio del director en `z = 8.0`).
  - Corrección: movida `Nota_Direccion_Fallo` a `U(28.2, 1.5, 3.16)` (pared sur despejada de Dirección) y regenerado `Lab_01` con `BuildLabOnly`.
  - Verificación tras corrección (`-Filter "LabMissionTests;Ideas010LabTests"`): **17 / 17 pasan**, **0 fallan**, **0 omitidos** (12/12 de `LabMissionTests` + 5/5 de `Ideas010LabTests`).

---

## 3. Posiciones exactas colocadas en `Lab_01`

### 4 Válvulas de vapor (`NetworkSteamValve`)
| Nombre | Zona | Posición `(x, y, z)` | Yaw |
|---|---|---|---|
| `Valvula_Vapor_Sotano_Tuberias` | Galería de tuberías (Sótano, planta −1) | `(8.00, -2.65, 11.82)` | `180°` |
| `Valvula_Vapor_Bioterio_Lavado` | Sala de lavado (Bioterio) | `(22.18, 1.35, 41.20)` | `90°` |
| `Valvula_Vapor_Pasillo_Bombas_Muelle` | Pasillo entre Bombas y Muelle | `(33.00, 1.35, -6.92)` | `180°` |
| `Valvula_Vapor_PlantaAlta_Galeria` | Galería (Planta alta) | `(18.18, 5.35, -2.50)` | `90°` |

### 4 Sensores de movimiento (`NetworkMotionSensor`, `KeyLock` = Desarmador, `consumeKey = false`)
| Nombre | Zona | Posición `(x, y, z)` | Yaw |
|---|---|---|---|
| `Sensor_Movimiento_Bioterio_Galeria` | Galería de jaulas (Bioterio) | `(11.00, 2.25, 32.18)` | `0°` |
| `Sensor_Movimiento_Sotano_Taller` | Taller de mantenimiento (Sótano) | `(-4.18, -1.75, -11.00)` | `-90°` |
| `Sensor_Movimiento_Muelle_Pasillo` | Pasillo Taller ↔ Muelle | `(28.00, 2.25, -26.18)` | `180°` |
| `Sensor_Movimiento_PlantaAlta_Pasillo` | Pasillo / Galería (Planta alta) | `(21.82, 6.25, 4.20)` | `-90°` |

### 3 Notas nuevas (`ReadableNote`)
| Nombre | Zona | Posición `(x, y, z)` | Normal |
|---|---|---|---|
| `Nota_Bioterio_Cuidador_Fallo` | Cuarto del cuidador (Bioterio) | `(-6.16, 1.50, 58.20)` | `(-1, 0, 0)` |
| `Nota_Sotano_Cuadros_Fallo` | Cuadros eléctricos (Sótano, suelo elevado) | `(16.40, -2.20, -10.16)` | `(0, 0, -1)` |
| `Nota_Direccion_Fallo` | Dirección (Planta alta, pared sur despejada) | `(28.20, 5.50, 3.16)` | `(0, 0, 1)` |

### Puertas/rejillas y luces candidatas a variación (`NetworkMatchVariations`)
- **Atajos encadenables (Pinzas):** `Puerta_B-C_Norte`, `Puerta_Sot_Taller-Archivo`, `Puerta_Sot_Galeria-Achique`, `Puerta_Viv_Galeria-Corrales_O`, `Puerta_Viv_Recepcion-Frigorifica`.
- **Rejillas/pasos atornillables (Desarmador):** `Puerta_B-D`, `Puerta_Viv_Frigorifica-Corrales`, `Puerta_Sot_Cisterna-Galeria`, `Puerta_Alta_Quirofano-Nido`.
- **Luces fundibles (solo visual, nunca escaleras):** `Luz_Viv_Galeria_2`, `Luz_Viv_Lavado`, `Luz_Viv_Cuidador`, `Luz_Sot_Taller`, `Luz_Alta_2`, `Luz_Quirofano_2`, `Luz_Deposito_2`, `Luz_Observacion_3`.
- **Protegidos (nunca candidatos):** las dos escaleras del Sótano (`D19_Bombas_Sotano`, `D19_Dormitorios_Sotano`), entrada Muelle→Bioterio (`D19_Muelle_Bioterio`), todos los accesos principales y ninguna única salida.

---

## 4. Qué no se ha comprobado y qué necesita dos jugadores

- **No comprobado en esta pasada:**
  - Tanda completa de PlayMode (la pasará Claude, excluyendo las 3 `TheBlowIsQuickButFair` ya conocidas con `AndandoYCorre`).
  - Inspección visual en pantalla real de partículas de vapor, velo, chispazos y proporciones de `IncidentReportHud` en 720p/1080p (verificados por código/geometría, no con captura gráfica).
- **Necesita prueba con 2 jugadores (Multiplayer Play Mode / red real):**
  - Verificación visual en cliente remoto y en cliente reconectado a mitad de partida de: nube de vapor activa, alarma/desactivación del sensor, cadena/tornillos de variaciones, máscara de luces fundidas y recepción del informe final exclusivamente al acabar la partida.
  - Verificación de conteo de reanimaciones entre 2 jugadores (y confirmar que la segunda oportunidad en solitario D-18 no suma reanimación).

---

## 5. Propuesta para `Docs/DECISIONS.md` (sin editarlo)

Cuando se apruebe tras probar en partida, se puede registrar:
- **D-23 (propuesta):** Válvulas de vapor (4 en `Lab_01`, cortan vista y luz filtrada de escondite salvo a < 1,6 m; no cortan oído, olfato ni `IsLitBy` de linterna), sensores de movimiento viejos (4 en `Lab_01`, evitables agachado y desactivables sin gastar Desarmador), informe de incidente solo al final de partida (sin fugas durante la partida, D-07/D-16) y variaciones por partida con semilla del reparto.

---

## 6. Dudas para el usuario

1. **Linterna a través del vapor:** ahora mismo el vapor corta `CanSee` y `SeesLeakedLight`, pero la criatura sigue sintiendo el haz directo de la linterna (`IsLitBy`, por ejemplo para quemar al Observador o espantar al Trepador). ¿Quieres dejarlo así o prefieres que el vapor también corte `IsLitBy`?
2. **Candado/cadena en el pasillo Bombas–Muelle:** la válvula está justo en medio de ese pasillo (`x = 33`), entre la puerta libre de Bombas y la puerta con cadena del Muelle. ¿Te encaja ese uso táctico (cortar vista al cruzar el cuello de botella) o prefieres moverla al pasillo más abierto junto a Bombas?
3. **Variaciones en dificultades bajas:** actualmente `MatchVariationConfig` usa el mismo rango (1–2 atajos, 1–2 rejillas, 2–4 luces) en todas las dificultades. ¿Te gustaría que Fácil tenga menos variaciones o mantener el mismo rango en todas?
