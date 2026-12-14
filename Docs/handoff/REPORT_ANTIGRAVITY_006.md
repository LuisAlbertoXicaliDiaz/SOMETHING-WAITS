# REPORT_ANTIGRAVITY_006 — Integración jugable de la misión variable en `Lab_01`, mejoras del Cabrío y pulido de playtest

**Fecha:** 2026-12-14  
**Agente:** Antigravity  
**Destinatario / Revisión:** Codex y Claude Code (integrador en `main`)  
**Worktree y rama:** `C:\Proyectos\SOMETHING-WAITS-GEMINI`, rama `gemini/pruebas` (base `5075060`)  
**Estado:** Cambios aplicados y subidos a la rama `gemini/pruebas` para revisión de Codex/Claude; **sin tocar `main`, `Docs/DECISIONS.md`, `Packages/manifest.json` ni `PROPOSAL_ANTIGRAVITY_001/002.md`**.

---

## 1. Integración de la misión variable en `Lab_01`

### Assets nuevos creados y catálogo actualizado
Se conservaron intactos los IDs `1–4` en `Assets/_Project/Data/Items/ItemCatalog.asset` y se añadieron los IDs `5–8`:
1. `Item_Linterna` (ID 1, `Flashlight`)
2. `Item_Bateria` (ID 2, `Battery`)
3. `Item_Llave` (ID 3, `Key`, `MissionItemRole.RedKeycard`, nombre visible **"Tarjeta roja"**)
4. `Item_Fusible` (ID 4, `Objective`, `MissionItemRole.Fuse`)
5. **Nuevo:** `Assets/_Project/Data/Items/Item_Desarmador.asset` (ID 5, `Tool`, `Screwdriver`) + `Prefabs/Items/Models/Model_Desarmador.prefab`
6. **Nuevo:** `Assets/_Project/Data/Items/Item_Palanca.asset` (ID 6, `Tool`, `Crowbar`) + `Prefabs/Items/Models/Model_Palanca.prefab`
7. **Nuevo:** `Assets/_Project/Data/Items/Item_TarjetaNegra.asset` (ID 7, `Key`, `BlackKeycard`) + `Prefabs/Items/Models/Model_TarjetaNegra.prefab`
8. **Nuevo:** `Assets/_Project/Data/Items/Item_Credencial.asset` (ID 8, `Credential`, `Credential`) + `Prefabs/Items/Models/Model_Credencial.prefab`
9. **Nuevo:** `Assets/_Project/Data/World/MissionLayoutConfig_Lab01.asset` (`RequiredGenerators = 3`, `MaxAttempts = 32`, separación de zonas obligatorias, reparto entre pisos y fusible en zona final).

### Puertas cableadas y avisos exactos de cerradura
Las criaturas nunca abren ni atraviesan puertas cerradas con llave, tarjeta o herramienta:
- **Tarjeta roja (`RedKeycard`, reutilizable):** `Puerta_D-E_Llave`, `Puerta_C-K` (Criogenia), `Puerta_Alta_Observacion` y `Puerta_Alta_Deposito-Observacion` (Observación).
- **Desarmador (`Screwdriver`, reutilizable):** `Puerta_I-J` (Invernadero).
- **Palanca (`Crowbar`, reutilizable):** `Puerta_Despacho` (Despacho).
- **Zona final — Cerradura compuesta (`Tarjeta negra` + `Credencial` juntas, reutilizables):** `Puerta_Alta_Direccion` (Dirección, planta alta).
- **Mejora detectada en playtest (`ILockPromptProvider`):** se añadió la interfaz `ILockPromptProvider` en `World/Interaction/IServerInteractionHook.cs`, implementada por `Inventory/Network/KeyLock.cs` y consultada por `World/Interaction/NetworkDoor.cs` (manteniendo intacta la frontera de módulos `World` sin depender de `Inventory`). Al apuntar a una puerta cerrada, el aviso indica exactamente qué falta: `"Requiere: Palanca"`, `"Requiere: Desarmador"`, `"Requiere: Tarjeta roja"` o `"Requiere: Tarjeta negra y Credencial"`.

### Puntos reales de `ItemScatter`, 6 generadores candidatos y arreglo del panel del fusible
- `PrototypeAssetBuilder.Scatter.cs` genera **132 puntos reales** verificados por rayos sobre muebles/suelo y `NavMesh` repartidos en **18 zonas** (PB y P1): Seguridad (8), Pasillo (8), Laboratorio (10), Almacen (9), Generador (10), Vestuarios (9), Dormitorios (8), Bombas (7), Archivo (5), Despacho (5), Invernadero (8), Criogenia (6), Recepcion (5), Quirofano (8), Deposito (9), Nido (5), Observacion (7), Direccion (5).
- **6 `NetworkGenerator` candidatos** en `LabMission.generatorCandidates` (`requiredGenerators = 3`; el host elige 3 por semilla repartidos entre pisos usando índices originales del arreglo):
  - **Planta baja (3):** `Gen_SalaGenerador` `(14.5, 0, 3.0)`, `Gen_Bombas` `(18.0, 0, -12.6)`, `Gen_Criogenia` `(-16.0, 0, 21.8)` (`RedKeycard`).
  - **Planta alta (3):** `Gen_Recepcion` `(18.4, 4, -22.6)`, `Gen_Observacion` `(7.2, 4, 5.2)` (`RedKeycard`), `Gen_Deposito` `(16.6, 4, -11.4)`.
- **Corrección de bug de playtest en el panel del fusible y señalización de generadores (`NetworkGenerator.cs`, `LabMission.cs`, `PrototypeAssetBuilder.Lab.cs`, `PrototypeAssetBuilder.Wings.cs`):**
  - *Problema observado jugando:* el panel central `Generador` (Sala E) permitía una segunda interacción tras colocar el fusible y mostraba `"Generador en marcha"` con luz verde sin subir el contador `(0/3)`, mientras los 6 candidatos mostraban todos la misma luz ámbar (incluso los 3 desconectados) y las consolas decían `"Sin energía: arranca el generador"`.
  - *Solución implementada:*
    - `NetworkGenerator` añade `fuseHubMode` (`NetworkVariable<bool>`, autoridad de servidor). En flujo variable, `LabMission` marca el panel central `Generador` como `fuseHubMode = true`: acepta el fusible (`!fuseJustInstalled` permite completar la primera interacción), luego muestra `"Fusible instalado · enciende los 3 generadores"` y solo cambia a `"Red eléctrica restaurada"` + luz verde cuando los 3 generadores activos están en marcha.
    - Los 6 generadores candidatos ahora controlan directamente su `indicatorRenderer` y `statusLight`:
      - **Desconectados (3 no elegidos):** luz apagada, testigo oscuro, aviso `"Generador desconectado (no requerido)"`.
      - **Activos antes del fusible:** testigo rojo tenue, aviso `"Coloca primero el fusible en Sala del Generador"`.
      - **Activos con fusible instalado (listos para encender):** **baliza y luz ámbar brillante** (`range 4.6 m`) como señal ambiental visible a distancia, aviso `"Encender generador"`.
      - **En marcha:** luz **verde** + zumbido del motor, aviso `"Generador en marcha"`.
    - `LabMission` replica `pendingFloorSummary` (`NetworkVariable<byte>`) para que el objetivo en `MissionStage.ActivateGenerators` indique cuántos generadores con testigo ámbar faltan en **PB** y **P1** sin revelar la sala exacta (conservando `"0/3"` en el texto).
    - Las consolas auxiliares de `PrototypeAssetBuilder.Wings.cs` actualizan su mensaje a `"Sin energía: activa los 3 generadores"`.
- **Corrección de orden de spawn en Netcode:** `NetworkGenerator.ServerSetCandidateActive`, `ServerEnableByExternalFuse`, `ServerForcePowered` y `ServerSetFuseHubMode` permiten inicialización del host antes de `OnNetworkSpawn()` (`if (IsSpawned && !IsServer) return;`).

---

## 2. Mejoras del Cabrío (`SomethingWaits.Creatures.Goat`)

*No se modificó la IA del Huésped (ya entregada en `REPORT_ANTIGRAVITY_005.md`) ni el roster oficial (`DECISIONS.md`).*

1. **Búsqueda en escondites (`GoatDefinition.cs`, `Goat.asset`, `GoatBrain.cs`, `AdaptationSettings.cs`):**
   - `HideoutMemorySeconds` corregido de `0` a **`16` s** en `GoatDefinition` y `Assets/_Project/Data/Creatures/Goat.asset`.
   - Si ve entrar al jugador en un escondite, pasa de inmediato a `Inspect`, se acerca sin estrellarse contra la puerta, registra el escondite y ataca (`Unmasked` + `Strike`).
   - Si no vio la entrada, solo inspecciona escondites con evidencia perceptible cercana (`Adaptation.GetSuspiciousHideouts`), con límite (`MaxHideoutsPerSearch = 2`) y enfriamiento (`25 s`). Sin pistas, el jugador oculto a oscuras permanece a salvo.
   - `AdaptationSettings.Default`: `HideoutNoiseWeight = 0.75f`, `HideoutSuspicionDecayPerSecond = 0.02f`.
2. **Ataque con identidad propia (`GoatBrain.cs`, `GoatDefinition.cs`):**
   - Secuencia legible y esquivable: acecho (`Alert`) → rascado/aviso (`Attack/Coil`) → carga rápida (`Pounce`, `ChargeSpeed = 8.5 m/s`) → impacto (`Strike`, `D-08`) → retirada rápida (`Retreat`, `RetreatSpeed = 5.4 m/s`, `PostAttackRetreatSeconds = 6.5 s`).
3. **Pezuñas y gruñido demoníaco en audio 3D (`GoatSounds.cs`, `GoatPresence.cs`, `PrototypeAssetBuilder.Goat.cs`):**
   - `GoatSounds.HoofHeavy` (galope/carga/retirada) + `GoatSounds.Hoof` (pasos) sincronizados a `GoatAnimator.Stepped`.
   - `GoatSounds.DemonicGrowl` (55–95 Hz, 100 % procedural, no humano, cumple `C-03`).
   - Audio 3D (`spatialBlend = 1`, `Logarithmic`): `40 m` en pezuñas y `48 m` en garganta/llamada.

---

## 3. Pulido visual y de UX aplicado tras las pruebas en vivo del usuario

1. **Iconos propios en la barra de inventario (`ProceduralUiIcons.cs`, `ConnectionMenu.cs`, `Item_TarjetaNegra.asset`, `PrototypeAssetBuilder.Items.cs`):**
   - **Tarjeta negra:** icono propio oscuro con borde gris metálico, banda dorada y chip ámbar (`ProceduralUiIcons.BlackKeycard`); se eliminó la referencia al icono rojo `icon_llave` para que no se confundan ambas tarjetas.
   - **Palanca:** icono propio de acero forjado rojo en el centro con extremos y gancho partido en V en acero plateado (`ProceduralUiIcons.Crowbar`).
   - **Desarmador:** icono propio azul cobalto y amarillo con varilla cromada y punta Phillips negra (`ProceduralUiIcons.Screwdriver`).
2. **Modelos 3D de herramientas con extrusión continua y agarre realista en primera persona (`PropMesh.cs`, `LabMaterials.cs`, `PrototypeAssetBuilder.Items.cs`, `Item_Palanca.asset`, `Item_Desarmador.asset`):**
   - Se añadió `PropMesh.Loft(...)` para piezas orgánicas/forjadas continuas sin uniones escalonadas.
   - **Palanca (`Model_Palanca`):** barra octogonal roja lisa en el tramo central (sin goma), cuello y gancho continuo de ~128° en acero pulido (`MetalBare`) con uña bifurcada en V, y cola en cincel afilado.
   - **Desarmador (`Model_Desarmador`):** mango ergonómico azul cobalto (`ToolBlue`) con collarín hexagonal antirodadura, inserciones laterales amarillas (`ToolYellow`) con ojal trasero, relieve antideslizante, varilla cromada (`Chrome`) y punta Phillips negra de 4 aletas en cruz (`ToolTipDark`).
   - **Agarre en mano izquierda:** ambos objetos alineados exactamente con el eje `Z` del puño cerrado (igual que la linterna) para que los dedos rodeen el mango de forma natural sin atravesarlo.
   - Menú rápido adicional: `SOMETHING WAITS > Prototipo > Regenerar modelos de objetos` (`PrototypeAssetBuilder.BuildItemModelsOnly`).
3. **Rediseño de vegetación y sustrato del Invernadero (`BotanicalTextures.cs`, `PropMesh.cs`, `LabMaterials.cs`, `LabProps.cs`):**
   - Nuevo generador procedural `BotanicalTextures.cs` (llamado desde `LabMaterials.Build()`): crea **13 texturas PNG de 512×512** (hojas tropicales vivas/secas con nervaduras, frondas de helecho pinnadas de 15 pares, tierra húmeda con perlita y tallo fibroso, cada una con sus mapas `_normal` y `_mask`).
   - Materiales URP Lit de follaje (`Leaf`, `LeafDry`, `Fern`, `FernDry`) con `Alpha Clipping` (`0.42`), doble cara (`CullMode.Off`), mapas normales de venas y `mipMapsPreserveCoverage = true` para evitar halos y pérdida de volumen a distancia; además `Stem`, `StemDry` y `SoilDry`.
   - Nueva primitiva `PropMesh.LeafBlade(...)` para hojas 3D curvadas con arqueo, caída por gravedad, pliegue central en V y torsión orgánica.
   - `LabProps.Planter(...)` reconstruido con tallos curvos cónicos ramificados (`Loft`), coronas de hojas en espiral áurea, helechos frondosos en la base y bordes de las jardineras, mangueras de riego por goteo y hojas caídas sobre tierra húmeda (conservando intactos colisionadores y puntos de aparición de `Lab_01`).

---

## 4. Estado real de pruebas y validaciones (distinción estricta)

### Validado y ejecutado con éxito antes de la última ronda de pulido visual/UX
- **Regeneración `PrototypeAssetBuilder.BuildAll`:** 0 errores (`Lab_01.unity`, prefabs, catálogo y NavMesh).
- **EditMode completo (`Tools\run-editmode-tests.ps1`):** **218 / 218 pasaron, 0 fallaron, 0 omitidas** (`ArchitectureTests`, `MissionLayoutPlanTests`, `MissionModelTests`, `InventoryModelTests`, `GoatBrainTests`, `CreatureAdaptationTests`, pruebas de UI).
- **PlayMode en `Lab_01.unity`:**
  - `LabMissionTests`: **8 / 8 pasaron** (flujo completo con 3 generadores exactos, cerradura compuesta, 30 semillas reales sobre 132 sitios, desconexión sin duplicados, alcanzabilidad y reinicio).
  - `InventoryTests`: **todos pasaron**.
  - `GoatTests`: **5 / 5 ejecutables pasaron**, 1 omitida (`CapturePoses`, requiere `-Graphics`).
  - `GuestAdaptationTests`: **2 / 2 pasaron**.

### Regeneración posterior confirmada en disco (Editor abierto del usuario)
- El usuario ejecutó `SOMETHING WAITS > Prototipo > Regenerar assets` en Unity Editor tras los cambios de palanca, desarmador, vegetación del invernadero y generadores: confirmado en `git status` que existen las 13 texturas PNG botánicas, los 9 materiales nuevos (`Chrome`, `Fern`, `FernDry`, `SoilDry`, `Stem`, `StemDry`, `ToolBlue`, `ToolTipDark`, `ToolYellow`) y la escena `Lab_01.unity` regenerada.

### Pendiente de validar (importante para Codex / revisión)
1. **Re-ejecutar suite EditMode y PlayMode tras la última ronda de cambios:** no se pudieron re-lanzar por consola mientras el Editor de Unity del usuario estaba abierto (`Temp\UnityLockfile`). Conviene correr:
   - `powershell -ExecutionPolicy Bypass -File Tools\run-editmode-tests.ps1`
   - PlayMode: `LabMissionTests`, `InventoryTests`, `GoatTests` (en especial verificar `LabMissionTests.FullMissionFromEntranceToExtraction` con `fuseHubMode` y el nuevo texto de `Mission.Objective` — sigue incluyendo `"0/3"`).
2. **Prueba multijugador real con dos procesos (host + cliente remoto):** **NO probada en esta sesión** (solo autoridad de host y permisos de `NetworkVariable` en local).
3. **Verificación visual/auditiva manual pendiente:**
   - Revisar en Unity el nuevo desarmador, el agarre en primera persona de palanca y desarmador, las nuevas plantas del invernadero y el ciclo completo fusible → balizas ámbar en 3 generadores → luz restaurada.
   - Escuchar el audio 3D del Cabrío con auriculares.

---

## 5. Resumen de Git (`C:\Proyectos\SOMETHING-WAITS-GEMINI`, rama `gemini/pruebas`)

### Archivos nuevos clave (sin seguimiento)
- **Misión y contratos (desde `REPORT_ANTIGRAVITY_005` + `006`):**
  - `Assets/_Project/Code/World/Interaction/MissionContracts.cs`
  - `Assets/_Project/Code/Inventory/Model/MissionLayoutConfig.cs`
  - `Assets/_Project/Code/Inventory/Model/MissionLayoutPlan.cs`
  - `Assets/_Project/Code/Tests/EditMode/Inventory/MissionLayoutPlanTests.cs`
  - `Assets/_Project/Data/World/MissionLayoutConfig_Lab01.asset`
  - `Assets/_Project/Data/Items/Item_{Desarmador,Palanca,TarjetaNegra,Credencial}.asset`
  - `Assets/_Project/Prefabs/Items/Models/Model_{Desarmador,Palanca,TarjetaNegra,Credencial}.prefab`
- **Adaptación de criaturas (desde `REPORT_ANTIGRAVITY_005`):**
  - `Assets/_Project/Code/Creatures/Core/Model/AdaptationSettings.cs`
  - `Assets/_Project/Code/Creatures/Core/Model/CreatureAdaptationMemory.cs`
  - `Assets/_Project/Code/Tests/EditMode/Creatures/CreatureAdaptationTests.cs`
  - `Assets/_Project/Code/Tests/PlayMode/GuestAdaptationTests.cs`
- **Arte procedural de herramientas e invernadero:**
  - `Assets/_Project/Code/DebugTools/Editor/Art/BotanicalTextures.cs`
  - 13 texturas PNG en `Assets/_Project/Art/Textures/Lab/` (`plant_leaf_*`, `plant_fern_*`, `soil_*`, `stem_*`)
  - 9 materiales nuevos en `Assets/_Project/Art/Materials/Lab/` (`Chrome`, `Fern`, `FernDry`, `SoilDry`, `Stem`, `StemDry`, `ToolBlue`, `ToolTipDark`, `ToolYellow`)
- **Documentación de handoff (conservados previos):**
  - `Docs/handoff/PROPOSAL_ANTIGRAVITY_001.md` (previo, intacto)
  - `Docs/handoff/PROPOSAL_ANTIGRAVITY_002.md` (previo, intacto)
  - `Docs/handoff/REPORT_ANTIGRAVITY_005.md`
  - `Docs/handoff/REPORT_ANTIGRAVITY_006.md`

### Archivos de código modificados
- **Mundo y misión:** `IServerInteractionHook.cs`, `NetworkDoor.cs`, `NetworkGenerator.cs`, `NetworkElevator.cs`, `MissionModel.cs`, `LabMission.cs`.
- **Inventario:** `ItemDefinition.cs`, `ItemScatter.cs`, `KeyLock.cs`, `NetworkPickup.cs`, `PlayerInventory.cs`.
- **UI (solo HUD de objetivos e iconos de inventario; menús de `5075060` intactos):** `ConnectionMenu.cs`, `ProceduralUiIcons.cs`.
- **Criaturas:** `CreatureBrain.cs`, `CreatureDefinition.cs`, `CreatureAgent.cs`, `GuestBrain.cs`, `GuestDefinition.cs`, `TrackerBrain.cs`, `ObserverBrain.cs`, `ClimberBrain.cs`, `ResidentBrain.cs`, `GoatBrain.cs`, `GoatDefinition.cs`, `GoatPresence.cs`, `GoatSounds.cs`.
- **Editor / Constructores:** `PrototypeAssetBuilder.cs`, `PrototypeAssetBuilder.Items.cs`, `PrototypeAssetBuilder.Lab.cs`, `PrototypeAssetBuilder.Wings.cs`, `PrototypeAssetBuilder.Upper.cs`, `PrototypeAssetBuilder.Scatter.cs`, `PrototypeAssetBuilder.Goat.cs`, `LabMaterials.cs`, `LabProps.cs`, `PropMesh.cs`.
- **Pruebas:** `GoatBrainTests.cs`, `InventoryModelTests.cs`, `MissionModelTests.cs`, `GoatTests.cs`, `LabMissionTests.cs`.
- **Assets derivados regenerados por `BuildAll`:** escenas (`Lab_01.unity`, `Proto_NetworkTest.unity`, `Prueba_Escalada.unity`), mallas (`Art/Models/*.asset`), prefabs (`Player`, `Pickup`, `Model_*`, criaturas), `ItemCatalog.asset`, `Goat.asset`, `NavMesh_Lab.asset`, materiales regenerados en `Art/Materials/Lab/`.
- **Nota de revisión para Codex/Claude:** `ProjectSettings/URPProjectSettings.asset` se dejó fuera del commit (cambio automático menor de Unity Editor); `Docs/DECISIONS.md` y `Packages/manifest.json` no fueron modificados.

---

## 6. Pasos rápidos de verificación en Unity (`C:\Proyectos\SOMETHING-WAITS-GEMINI`)

1. Abrir `Lab_01.unity` y verificar que no hay errores de compilación ni consola roja.
2. Ejecutar **EditMode** (`Tools\run-editmode-tests.ps1`) y **PlayMode** (`LabMissionTests`, `InventoryTests`, `GoatTests`, `GuestAdaptationTests`) con el Editor cerrado.
3. En PlayMode como **Host**:
   - Confirmar avisos de cerradura exactos (`Requiere: Palanca`, `Requiere: Desarmador`, `Requiere: Tarjeta roja`, `Requiere: Tarjeta negra y Credencial`).
   - Confirmar iconos y modelos 3D + agarre en mano de **Tarjeta negra**, **Palanca** y **Desarmador**.
   - Entrar al **Invernadero** (requiere Desarmador) para validar las nuevas plantas, helechos, venas bajo la luz UV y tierra húmeda.
   - Colocar el **Fusible** en Sala del Generador: confirmar que el panel dice *"Fusible instalado · enciende los 3 generadores"*, que el HUD indica el reparto por piso (`PB`/`P1`), que **solo los 3 generadores activos** encienden baliza ámbar (y los 3 desconectados quedan apagados) y que al encender los 3 se restaura la luz en todo el laboratorio y se habilita la extracción.
   - Probar el **Cabrío** con auriculares (pezuñas 3D, gruñido lejano, escondite visto vs sin pistas, carga y retirada).
