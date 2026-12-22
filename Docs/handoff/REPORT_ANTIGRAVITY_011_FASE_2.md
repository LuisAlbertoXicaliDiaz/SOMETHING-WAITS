# Informe — Encargo 011, FASE 2 (Bengala, jeringa de adrenalina y cuña para puertas)

Rama: `gemini/ideas-009` · Carpeta: `C:\Proyectos\SOMETHING-WAITS-IDEAS` · Fecha: 2026-12-22

---

## 1. Archivos nuevos y cambiados

### Nuevos
- **Ajustes y contratos (`SomethingWaits.World`):**
  - `Assets/_Project/Code/World/Items/FlareSettings.cs` — ScriptableObject y curva de intensidad/apagado de la bengala (30 s totales).
  - `Assets/_Project/Code/World/Items/SyringeSettings.cs` — ScriptableObject y reglas puras `SyringeRules` de la jeringa de adrenalina.
  - `Assets/_Project/Code/World/Items/DoorWedgeSettings.cs` — ScriptableObject y reglas puras `DoorWedgeRules` de la cuña para puertas.
  - `Assets/_Project/Code/World/Items/SupportItemsSettings.cs` — ScriptableObject con cantidades por dificultad y regla de solitario (jeringa → cuña adicional).
  - `Assets/_Project/Code/World/Items/FlareLightRegistry.cs` — Registro `FlareLightRegistry` (`IFlareLight`), `RevivableRegistry` (`IRevivable`) e `IWedgeCarrier` para desacoplar `World`, `Inventory`, `Players` y `Creatures.Core`.
- **Inventario y red (`SomethingWaits.Inventory`):**
  - `Assets/_Project/Code/Inventory/Model/SupportItemPlan.cs` — Reparto determinista por semilla sobre sitios libres (tras obligatorios, pilas y señuelos).
  - `Assets/_Project/Code/Inventory/Network/NetworkFlare.cs` — Bengala encendida en red con vuelo/rebote sin atravesar paredes, reloj autoritativo del servidor (sin reinicio al lanzar o reconectar), partículas URP y luz roja que respeta «Reducir parpadeos».
  - `Assets/_Project/Code/Inventory/Network/SupportItemScatter.cs` — Reparto en el host al iniciar la partida usando `ItemScatter.ActiveSeed`.
- **Constructor y assets:**
  - `Assets/_Project/Code/DebugTools/Editor/Art/PrototypeAssetBuilder.SupportItems.cs` — `BuildSupportItemsOnly` (modelos procedimentales, etiqueta «BENGALA DE EMERGENCIA», `Flare.prefab`, enlace al jugador y `BuildSupportItemScatter`).
  - `Assets/_Project/Art/Models/SupportItems.asset`, `Assets/_Project/Art/Textures/Proto/Label_Bengala.png`, `Assets/_Project/Data/Items/Mat_FlareLabel.mat`.
  - `Assets/_Project/Data/Items/Item_Bengala.asset`, `Item_Jeringa.asset`, `Item_Cuna.asset`, `FlareSettings.asset`, `SyringeSettings.asset`, `DoorWedgeSettings.asset`, `SupportItemsSettings.asset`.
  - `Assets/_Project/Prefabs/Items/Flare.prefab`, `Assets/_Project/Prefabs/Items/Models/Model_Bengala.prefab`, `Model_Jeringa.prefab`, `Model_Cuna.prefab`.
- **Pruebas:**
  - `Assets/_Project/Code/Tests/EditMode/Inventory/Phase2SupportItemsTests.cs`
  - `Assets/_Project/Code/Tests/PlayMode/Phase2SupportItemsPlayModeTests.cs`

### Modificados
- `Assets/_Project/Code/Inventory/Items/ItemDefinition.cs` — Añadidos `ItemKind.Flare = 9`, `ItemKind.Syringe = 10` y `ItemKind.DoorWedge = 11` al final.
- `Assets/_Project/Code/Inventory/Network/PlayerInventory.cs` — Uso de bengala (encender/lanzar/soltar/derribo sin reiniciar tiempo), jeringa (reanimación rápida 1 s, un solo gasto al completar), cuña (colocar en puerta de bisagra cerrada y recuperar al retirarla).
- `Assets/_Project/Code/Inventory/Network/HeldItemVisuals.cs` — Efecto visual y sonoro de bengala encendida en la mano (1ª y 3ª persona) y posición real de la punta para `FlareLightRegistry`.
- `Assets/_Project/Code/Players/Vitals/PlayerVitals.cs` — Implementa `IRevivable` (`ServerBeginFastRevive`) reutilizando el camino normal de reanimación y el aviso a `IncidentSignals.NotifyServerRevived()`.
- `Assets/_Project/Code/World/Interaction/NetworkDoor.cs` — Estado replicado `isWedged`, visual visible desde ambos lados, retirada en 1 s por cualquier jugador desde ambos lados con recuperación (inventario o suelo si está lleno), y rotura al abrirse a la fuerza.
- `Assets/_Project/Code/Creatures/Core/Senses/CreatureSenses.cs` — Añadidas bengalas encendidas en `FeelLight` (6 m con vista directa, `LightFrom` = posición de la bengala) y atracción visual lejana cortada por vapor (`SeeDistantFlare`), ignorada dentro de la pared (`inWalls`).
- `Assets/_Project/Code/Creatures/Core/Runtime/CreatureAgent.cs` — Paso de `InWalls` a `CreatureSenses.Sense` y `+ door.WedgeExtraSeconds` en `UpdateDoor` (una línea en el host).
- `Assets/_Project/Code/World/Interaction/ProceduralSounds.cs` y `Docs/AUDIO_SOURCES.md` — Cinco sonidos procedimentales propios (`FlareIgnite`, `FlareBurn`, `SyringeUse`, `WedgePlace`, `WedgeBreak`).
- `Assets/_Project/Code/UI/Prototype/ProceduralUiIcons.cs` y `Assets/_Project/Code/UI/Prototype/ConnectionMenu.cs` — Iconos a color y textos de acción contextuales (Encender/Lanzar, Reanimar compañero, Colocar cuña).
- `Assets/_Project/Code/DebugTools/Editor/PrototypeAssetBuilder.cs` y `PrototypeAssetBuilder.Lab.cs` — Registro al final del catálogo (IDs 18, 19, 20) y `BuildSupportItemScatter` en el laboratorio.
- `Assets/_Project/Code/Tests/EditMode/Inventory/InventoryModelTests.cs` — Actualizada la comprobación del catálogo a 20 objetos verificando los IDs 1–17 intactos y los 18–20 nuevos.
- Escena y assets regenerados con `BuildSupportItemsOnly` → `BuildLabOnly` → `WallResidentBuilder.Build`: `ItemCatalog.asset`, `DefaultNetworkPrefabs.asset`, `Player.prefab`, `Lab_01.unity`, `Lab.asset`, `NavMesh_Lab.asset`, `WallPatches_Lab.asset`.

---

## 2. Pruebas ejecutadas

- **EditMode completo (`Tools\run-editmode-tests.ps1`):** **390 / 390** pasadas, 0 fallos, 0 omitidas.
  - Incluye `Phase2SupportItemsTests`: tiempos y curva de 30 s de la bengala, 500 semillas × 4 dificultades en cooperativo y en solitario sin pisar obligatorios ni repetir sitios, reglas de jeringa y cuña, e integridad del catálogo.
- **PlayMode Fase 2 (`-Platform PlayMode -Graphics -Filter "Phase2SupportItemsPlayModeTests"`):** **4 / 4** pasadas, 0 fallos, 0 omitidas.
  - Bengala alumbra a la criatura (`InLight`, `LightFrom` = bengala, nunca jugador), bloqueada por paredes, sin reinicio al cambiar de hueco o lanzar, y se apaga a los 30 s.
  - Jeringa inicia reanimación en 1 s, rechaza uso doble simultáneo y se gasta una sola vez al completar.
  - Cuña se coloca en puerta de bisagra cerrada (+5 s), se quita y recupera desde el otro lado en 1 s, y se rompe cuando la criatura abre la puerta a la fuerza.
  - Capturas visuales generadas y revisadas en `BuildLogs/Captures/phase2_*.png` (`phase2_items_floor`, `phase2_flare_burning`, `phase2_wedge_on_door`, `phase2_hand_flare`, `phase2_hand_syringe`, `phase2_hand_wedge`).
- **PlayMode regresión (`-Platform PlayMode -Graphics -Filter "DecoyTests|DartTests|ItemScatterSceneTests|LabMissionTests|WallResidentTests"`):** **32 / 32** pasadas, 0 fallos, 0 omitidas.

---

## 3. Qué no se ha comprobado y qué necesita dos jugadores

- **Dos clientes reales en red (host + cliente remoto):**
  - Uso simultáneo de dos jeringas por dos jugadores reales sobre un tercero derribado (probado en servidor con `IRevivable` y doble invocación secuencial en el mismo tick, falta prueba en red con dos clientes).
  - Conteo en el informe final de incidentes de una reanimación real con jeringa entre dos jugadores (el camino pasa por `PlayerVitals.ServerRecover()` con `IsBeingRevived && !WillRecover == true`, que invoca `IncidentSignals.NotifyServerRevived()`).
  - Reconexión de un cliente mientras una bengala ya arde en mano o en el suelo (el cálculo usa `NetworkManager.ServerTime.Time - ignitedAt.Value`, replicado por `NetworkVariable<double>`).
  - Visibilidad en tercera persona de los tres objetos en la mano de un compañero y de la bengala encendida desde otro cliente.
  - Retirada de cuña por un segundo jugador desde el lado opuesto de una puerta mientras una criatura está forzándola.

---

## 4. Valores de balance elegidos

- **Bengala (`FlareSettings.asset`):** `BurnSeconds = 30 s`, `FadeSeconds = 4 s`, `LightRadius = 6 m`, `AttractRadius = 18 m`, `AttractCooldown = 3 s`, `LightIntensity = 7.5`, `VisualRange = 10 m`, `ThrowSpeed = 7.5 m/s`, `ThrowLift = 2.4 m/s`, `Bounce = 0.30`.
- **Jeringa (`SyringeSettings.asset`):** `ReviveSeconds = 1.0 s`, `Range = 2.4 m`, `AimMaxAngle = 50°`.
- **Cuña (`DoorWedgeSettings.asset`):** `ExtraForceSeconds = 5.0 s`, `RemoveSeconds = 1.0 s`, `PlaceRange = 2.8 m`, ruido al colocar: `StimulusType.Switch` (intensidad 6, ruido flojo).
- **Reparto (`SupportItemsSettings.asset`):**
  - Fácil: 2 bengalas, 2 jeringas, 2 cuñas (solitario: 2 bengalas, 0 jeringas, 4 cuñas).
  - Normal: 2 bengalas, 1 jeringa, 2 cuñas (solitario: 2 bengalas, 0 jeringas, 3 cuñas).
  - Difícil: 1 bengala, 1 jeringa, 1 cuña (solitario: 1 bengala, 0 jeringas, 2 cuñas).
  - Pesadilla: 1 bengala, 1 jeringa, 0 cuñas (solitario: 1 bengala, 0 jeringas, 1 cuña).

---

## 5. Dudas para el usuario y notas para `Docs/DECISIONS.md`

- **Para apuntar en `Docs/DECISIONS.md`** (no editado por regla): registrar la aprobación de los tres objetos opcionales de un solo uso (bengala de emergencia 30 s / 6 m, jeringa de adrenalina 1 s solo compañeros / sustituida por cuña en solitario, y cuña de puertas +5 s / retirada en 1 s por ambos lados) junto con las cantidades por dificultad.
- **Duda opcional de juego:** actualmente, si el jugador tiene una bengala encendida en la mano y cambia a otro hueco, sigue ardiendo y contando tiempo (nunca se guarda apagada ni se reinicia) y las criaturas siguen notando su luz hasta que se apaga a los 30 s o se lanza. ¿Prefieres mantenerlo así o que al cambiar de hueco mientras está encendida la suelte automáticamente al suelo?
