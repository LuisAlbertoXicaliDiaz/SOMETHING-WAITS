# REPORT_ANTIGRAVITY_005 — Port selectivo de misión variable y mejora real de adaptación del Huésped en Gemini

**Fecha:** 2026-12-14  
**Agente:** Antigravity  
**Destino:** `C:\Proyectos\SOMETHING-WAITS-GEMINI` (rama `gemini/pruebas`, base `5075060`)  
**Fuente de lectura:** `C:\Proyectos\SOMETHING-WAITS-F2` (rama `fase-3/gameplay-terror`, base `740d18f`, sin modificar)  
**Estado:** Listo para revisión e integración por Claude Code (sin commit, sin push, sin tocar `main` ni `Docs/DECISIONS.md`).

---

## 1. Verificación de Git y protección del trabajo previo

- **Rama y worktree de trabajo:** `C:\Proyectos\SOMETHING-WAITS-GEMINI` en `gemini/pruebas` (`5075060`).
- **Trabajo previo conservado intacto en Gemini:**
  - `M Assets/_Project/Art/Materials/Lab/CreatureEye.mat`
  - `?? Docs/handoff/PROPOSAL_ANTIGRAVITY_001.md`
  - `?? Docs/handoff/PROPOSAL_ANTIGRAVITY_002.md`
  - Todos los menús, HUD, iconos, fuentes y pruebas de UI del commit `5075060` quedaron intactos (0 líneas tocadas en `Code/UI`, `Art/UI`, `Docs/DECISIONS.md`, escenas, prefabs o `PrototypeAssetBuilder*`).
- **F2 intacto:** `C:\Proyectos\SOMETHING-WAITS-F2` no fue modificado ni revertido; sus ajustes gráficos previos no se copiaron a Gemini.

---

## 2. Port selectivo de la misión variable y corrección del mapeo de generadores

### Archivos portados y adaptados a Gemini
**Nuevos:**
- `Assets/_Project/Code/World/Interaction/MissionContracts.cs` — contratos compartidos (`MissionAccessFlags`, `MissionItemRole`, `IMissionItemCarrier`, `GeneratorCandidateInfo`, `IMissionLayoutProvider`).
- `Assets/_Project/Code/Inventory/Model/MissionLayoutPlan.cs` — planificador y validador anti-bloqueo determinista por semilla (reintentos, respaldo validado y selección de generadores).
- `Assets/_Project/Code/Inventory/Model/MissionLayoutConfig.cs` — ScriptableObject de reglas de reparto y respaldo.
- `Assets/_Project/Code/Tests/EditMode/Inventory/MissionLayoutPlanTests.cs` — pruebas puras de 80 semillas, ciclos de herramientas, cerradura compuesta y **huecos nulos en `generatorCandidates`**.

**Modificados:**
- `Assets/_Project/Code/World/Interaction/NetworkGenerator.cs` — candidato variable replicado (`candidateActive`, `zoneName`, `floorIndex`, `requiredAccess`, `ServerEnableByExternalFuse`).
- `Assets/_Project/Code/World/Extraction/NetworkElevator.cs` — ruido periódico (`StimulusType.Machinery`) durante la espera de llegada para atraer criaturas.
- `Assets/_Project/Code/Inventory/Items/ItemDefinition.cs` — `ItemKind.Tool`, `ItemKind.Credential` y `MissionItemRole`.
- `Assets/_Project/Code/Inventory/Network/KeyLock.cs` — cerraduras compuestas (`additionalKeys`, ej. Tarjeta negra + Credencial) y herramientas reutilizables (`consumeKey = false`).
- `Assets/_Project/Code/Inventory/Network/NetworkPickup.cs` — `InitialRole` y `ServerSetPlace` (solo host).
- `Assets/_Project/Code/Inventory/Network/PlayerInventory.cs` — `IMissionItemCarrier` y soltado seguro sin duplicación al desconectarse para herramientas y credenciales obligatorias.
- `Assets/_Project/Code/Inventory/Network/ItemScatter.cs` — implementa `IMissionLayoutProvider` manteniendo compatibilidad total con el reparto clásico actual de `Lab_01`.
- `Assets/_Project/Code/Missions/Model/MissionModel.cs` y `Assets/_Project/Code/Missions/Network/LabMission.cs` — flujo variable (`FindRedKeycard → FindCredentials → FindFuse → DeliverFuse → ActivateGenerators (3) → ActivateExtraction → WaitForElevator → Gather → Completed`, más `LayoutError`), replicación de semilla/máscara desde el host y protección contra victorias falsas.
- `Assets/_Project/Code/Tests/EditMode/Missions/MissionModelTests.cs` — pruebas del flujo variable y prevención de victorias falsas.

### Corrección aplicada al desajuste de índices de generadores
En la primera versión de F2, `LabMission` omitía entradas `null` al llenar `List<GeneratorCandidateInfo>`, pero `MissionLayoutPlan.SelectGenerators` devolvía índices de la lista filtrada (`0..infos.Count-1`) y construía la máscara con ellos, desplazando los bits respecto al arreglo original `generatorCandidates[]` de Unity.

**Corrección en Gemini:**
1. `LabMission.CollectGeneratorCandidates` conserva siempre `GeneratorCandidateInfo.Index = i` (el índice original en Unity) y avisa si hay entradas `null`.
2. `MissionLayoutPlan.ValidateGeneratorMetadata` rechaza índices duplicados o fuera de rango (`0..30`).
3. `MissionLayoutPlan.SelectGenerators`, `ValidateReachability`, `ActiveGeneratorIndices` y `BuildGeneratorMask` operan **siempre** con los índices originales (`GeneratorCandidateInfo.Index`). Un respaldo que apunte a un hueco `null` es rechazado.
4. `LabMission.MaskMatchesNonNullCandidates` comprueba antes de activar la partida que todos los bits activos de la máscara correspondan a entradas no nulas y exactamente al número requerido.
5. Cubierto por las pruebas `GeneratorMaskUsesOriginalUnityIndicesWhenCandidatesContainNullGaps` y `RejectsDuplicateOrOutOfRangeGeneratorCandidateIndices` en `MissionLayoutPlanTests.cs`.

### Estado real de la misión (separación estricta)
- **Lógica portada y probada en EditMode:** completa (progresión de tarjeta roja, herramientas, tarjeta negra + credencial, fusible, 3 generadores variables entre pisos, anti-bloqueo, semilla y autoridad del host).
- **Escena `Lab_01.unity` configurada:** **NO todavía.** En `PrototypeAssetBuilder.Scatter.cs` existen 18 zonas con superficies reales en PB y P1 (Seguridad, Pasillo, Laboratorio, Despacho, Almacen, Generador, Vestuarios, Dormitorios, Bombas, Archivo, Invernadero, Criogenia, Recepcion, Quirofano, Deposito, Observacion, Nido, Direccion), pero la escena actual sigue cableada al prototipo clásico (1 fusible, 1 llave, baterías, 1 generador fijo y 3 consolas).
- **Misión variable jugable en `Lab_01`:** **pendiente de integración por Claude Code.** Falta:
  1. Crear los `ItemDefinition` assets (Tarjeta roja, Desarmador, Palanca, Tarjeta negra, Credencial) y registrarlos en `ItemCatalog`.
  2. Cablear puertas de seguridad/herramientas y la cerradura compuesta (`KeyLock` con Tarjeta negra + Credencial) en `PrototypeAssetBuilder*` / `Lab_01.unity`.
  3. Crear un `MissionLayoutConfig`, asignarlo en `ItemScatter.layoutConfig` y rellenar `Floor`, `Surface`, `RequiredAccess` y `AllowedRoles` por punto en `PrototypeAssetBuilder.Scatter.cs`.
  4. Colocar 4+ `NetworkGenerator` candidatos en PB/P1 y asignarlos en `LabMission.generatorCandidates` (`requiredGenerators = 3`).
  5. Implementar la UI de introducción y votación unánime de omisión.

---

## 3. Diagnóstico real y mejora de la IA del Huésped

### Por qué fallaba la primera versión de F2 en una mesa real
Al trazar `CreatureSenses.Look()` → `Percepts` → `GuestBrain.ThinkChase()` → `CreatureAgent.Move()` → `NavMeshAgent.SetDestination()`, aparecieron **cuatro fallos concretos**:
1. **Corte inmediato de traza ante oclusiones breves:** en F2, un único tick de 0.1 s con `!p.SeesPrey` (al cruzar detrás de un monitor, mesa o esquina) llamaba a `observedTrace.Clear()`, impidiendo cerrar vueltas alrededor de una mesa.
2. **Auto-sabotaje al girar para cortar el paso:** en `GuestBrain.ThinkChase`, al girar el Huésped hacia el lado contrario de la mesa su `angle > PeripheralHalfAngle (80°)` hacía `p.SeesPrey = false`. En ese instante el código dejaba de aplicar el destino de corte, `if (p.Heard) Goal = p.NoisePosition` lo devolvía detrás del jugador y `LoseSightSeconds` lo sacaba de `Chase` hacia `Search`.
3. **Trampa de camino más corto en NavMesh:** en F2 el destino se ponía `+110°` por delante del jugador sobre un círculo sintético. Si el Huésped iba 30°–70° detrás, el camino más corto en NavMesh hasta `+110°` **seguía siendo la misma dirección de persecución**, y un punto sintético podía caer dentro de una mesa rectangular.
4. **Sin verificación de ruta en NavMesh:** `CreatureAgent.Move` no comprobaba `NavMesh.CalculatePath == PathComplete` sobre el destino de intercepción.

### Qué se cambió en Gemini
- **[AdaptationSettings.cs](file:///C:/Proyectos/SOMETHING-WAITS-GEMINI/Assets/_Project/Code/Creatures/Core/Model/AdaptationSettings.cs):** añade `BriefOcclusionGraceSeconds = 2.6f`, `MaxOcclusionJumpDistance = 7.5f`, `LoopInterceptReverseDegrees = 105f` y estructura `AdaptationTelemetry` de solo lectura.
- **[CreatureAdaptationMemory.cs](file:///C:/Proyectos/SOMETHING-WAITS-GEMINI/Assets/_Project/Code/Creatures/Core/Model/CreatureAdaptationMemory.cs):**
  - Tolera oclusiones breves (`≤ 2.6 s`) sin leer jamás `p.PreyPosition` cuando `!p.SeesPrey` y sin inventar posiciones ocultas. Si el hueco supera `2.6 s` o la reaparición supera `7.5 m`, borra la traza y reduce confianza.
  - Guarda las **posiciones reales caminables observadas** del circuito (`loopWalkablePoints`) y, al superar el umbral de confianza (2 vueltas observadas; 1 sola vuelta da `0.48 < 0.75`), elige una muestra real situada **`~105°` en sentido inverso (`-loopWinding`) desde la posición de la criatura**, forzando que el camino más corto en NavMesh (`105°` inverso frente a `255°` directo) rodee la mesa por el lado opuesto.
  - Mantiene la maniobra acotada (`LoopInterceptDuration = 3.2 s`, enfriamiento `8.0 s`) mediante `TryContinueIntercept` durante el breve punto ciego al girar, y la cancela si el jugador **invierte su sentido de giro** (`≥ 0.45 s`), **abandona la zona del circuito**, entra en alcance de golpe o si NavMesh rechaza la ruta.
  - Sospecha en escondites con decaimiento, límite por búsqueda (`MaxHideoutsPerSearch = 2`) y enfriamiento (`25 s`, anulado solo por ruido/luz directa nueva en ese mismo escondite). Memoria exclusivamente por partida (`D-10`).
- **[CreatureAgent.cs](file:///C:/Proyectos/SOMETHING-WAITS-GEMINI/Assets/_Project/Code/Creatures/Core/Runtime/CreatureAgent.cs):** valida el destino de intercepción con `nav.CalculatePath(targetPos, interceptProbePath)` (`PathComplete`), reporta aceptación/rechazo al cerebro, expone `AdaptationStatus` y ofrece logging **discreto y desactivado por defecto** (`CreatureAgent.LogAdaptationDebug` / `logAdaptationEvents`, nunca por frame en build normal).
- **[GuestBrain.cs](file:///C:/Proyectos/SOMETHING-WAITS-GEMINI/Assets/_Project/Code/Creatures/Guest/GuestBrain.cs)** (y `TrackerBrain`, `ResidentBrain`, `GoatBrain`, `ClimberBrain`, `ObserverBrain`): integran `TryGetInterceptGoal` y `TryContinueIntercept` sin crear ningún cerebro paralelo.

---

## 4. Pruebas ejecutadas y resultados reales en `SOMETHING-WAITS-GEMINI`

### Compilación y EditMode (`Tools\run-editmode-tests.ps1`)
- **Errores de compilación:** 0.
- **Advertencias nuevas introducidas:** 0 (se corrigió incluso un aviso `CS0618` en `LabMission.FindLayoutProvider`; solo quedan avisos preexistentes en `NetworkPickup.IsSceneObject` y pruebas PlayMode previas).
- **Resultado EditMode:** **215 / 215 pasaron, 0 fallaron, 0 omitidas** (incluye `ArchitectureTests`, pruebas de UI de Gemini, `MissionLayoutPlanTests`, `MissionModelTests`, `CreatureAdaptationTests`, `GuestBrainTests` y `TrackerBrainTests`).

### Prueba de persecución real en PlayMode (`GuestAdaptationTests` + regresión)
Se ejecutó `Tools\run-editmode-tests.ps1 -Platform PlayMode` con filtro `GuestAdaptationTests;GuestTests;LabMissionTests;InventoryTests;CreatureTests`:
- **Resultado PlayMode:** **29 / 30 pasaron, 0 fallaron, 1 omitida** (`GuestTests.CapturePoses`, omitida por ejecutarse sin `-Graphics`).
- **Resultado real observado de `GuestAdaptsAndReversesAroundRealLabTableWithPartialOcclusion`** (mesa central oeste de Zona C en `Lab_01.unity`, con una mampara temporal sobre la mesa para forzar cortes reales de línea de visión y NavMesh real):
  - **Oclusiones parciales reales registradas:** `559` frames con `SeesPrey == false` durante las vueltas.
  - **Vuelta 1:** `Circuito detectado #1 conf=0.48 centro=(-12.92, 0.05, 0.40) radio=2.7m` → **no** intenta cortar todavía.
  - **Vuelta 2:** `Circuito detectado #2 conf=0.89 centro=(-12.59, 0.05, 0.00) radio=2.8m` (centro real de la mesa: `(-12.60, 0.00, 0.00)`).
  - **Destino de intercepción:** `(-12.41, 0.01, 2.30)` (lado norte opuesto de la mesa, distinto de la posición inmediata del jugador).
  - **Aceptación de NavMesh:** `aceptado=True` (`PathComplete`).
  - **Cambio real de trayectoria:** el `NavMeshAgent` del Huésped **invirtió su giro `-78.6°`** alrededor de la mesa en lugar de repetir la misma persecución indefinidamente.
- **Resultado de `GuestDoesNotLearnUnseenLoopAndResetsBetweenSpawns`:** con el Huésped en Seguridad sin ver el Laboratorio, dar vueltas no sumó circuitos (`ObservedLoops = 0`, `LoopConfidence = 0`); al aparecer de nuevo, la memoria inicia en `0`.
- **Contrajuego y pérdida de vista (cubierto en EditMode `CreatureAdaptationTests`):** invertir dirección o salir de la mesa cancela la intercepción y baja la confianza; perder de vista mantiene `LastKnownPosition` sin revelar la posición actual oculta.

### Qué queda pendiente (no declarado validado)
1. **Prueba manual interactiva en el Editor con jugador humano** en `Lab_01` (el test PlayMode automatizado confirmó el corte real con NavMesh y oclusor en `Lab_01`, pero conviene que tú también lo sientas jugando a mano).
2. **Prueba multijugador en red con dos procesos (host + cliente remoto)** para validar replicación real extremo a extremo.
3. **Cableado en escena de la misión variable** por Claude Code (`PrototypeAssetBuilder*`, `Lab_01.unity`, nuevos `ItemDefinition` y UI de intro).

---

## 5. Cómo probarlo tú en `C:\Proyectos\SOMETHING-WAITS-GEMINI`

1. **Pruebas automatizadas (con Unity cerrado):**
   ```powershell
   cd C:\Proyectos\SOMETHING-WAITS-GEMINI
   powershell -ExecutionPolicy Bypass -File Tools\run-editmode-tests.ps1
   powershell -ExecutionPolicy Bypass -File Tools\run-editmode-tests.ps1 -Platform PlayMode -Filter "SomethingWaits.Tests.PlayMode.GuestAdaptationTests"
   ```
2. **Prueba manual del Huésped en `Lab_01.unity`:**
   - Abre `C:\Proyectos\SOMETHING-WAITS-GEMINI`, entra a `Lab_01` y dale a **Play** como Host con el **Huésped**.
   - Ve al Laboratorio (Zona C, alrededor de las mesas centrales) y deja que te persiga dando 2 vueltas seguidas en el mismo sentido.
   - Si quieres ver el registro discreto en la Console (sin spam por frame), activa **`Log Adaptation Events`** en el componente `CreatureAgent` del Huésped durante PlayMode: verás el circuito #1 (`0.48`), el circuito #2 (`~0.89`), el destino de corte y `aceptado=True`, y verás al Huésped girar al lado opuesto de la mesa. Si cambias de sentido o te vas de la sala, perderá la predicción.
