# Dogdi (The Hound) · Plan de construcción

> **Para quien lo ejecute:** SUB-SKILL OBLIGATORIA: superpowers:subagent-driven-development o superpowers:executing-plans, tarea a tarea. Los pasos llevan casilla (`- [ ]`).
> **Estado:** aprobado por el usuario (2026-12-26), en construcción (2026-12-26). Tareas 1 a 3 hechas (celda aprobada por el usuario). Tareas 4 a 6 construidas, con pruebas del laboratorio por cerrar. Tarea 7: rechazó el primer modelo («le falta pelo y hacerlo más aterrador»); se rehace. Avance: `.superpowers/sdd/DOGDI_PLAN/progress.md`.

**Objetivo:** Dogdi vive en el Bioterio, acecha a oscuras y guarda una celda con candado que hay que abrir para coger la credencial.

**Arquitectura:** módulo nuevo `Creatures/Hound` sobre `CreatureBrain`/`CreatureAgent`, sin pasar por el sorteo de D-06: lo hace aparecer `HoundHome`, un componente de la escena que guarda rincones, límites y celda. La celda usa `NetworkDoor` más un candado que se mantiene pulsado (`CellPadlock`). El reparto añade un papel y un acceso; la validación de siempre evita partidas imposibles.

**Técnica:** Unity 6000.6.2f1, Netcode con autoridad del host, Blender para modelos y animaciones, NUnit.

**Diseño:** [`DOGDI.md`](DOGDI.md). Leer los dos.

## Reglas para todas las tareas

- Carpeta `C:\Proyectos\SOMETHING-WAITS-MAPA`, desde `e2cd5c3`. Rutas de código relativas a `Assets/_Project/Code/`.
- Un asmdef por módulo; `Creatures.Hound` referencia lo mismo que `Creatures.Swine` (Core, World, Creatures.Core, Netcode). Sin paquetes nuevos.
- El cliente pide y el host decide. Dogdi solo actúa por lo que percibe. Los números, en ScriptableObjects.
- Modelos, posturas y animaciones, en Blender. Fotos desde varios lados antes de llevarlos a Unity.
- Escenas y prefabs salen de `PrototypeAssetBuilder.*`; no se editan a mano.
- Ninguna descarga sin permiso del usuario, con nombre, origen y tamaño.
- **Guardar** = commit local al final de cada tarea, solo si el usuario lo ha autorizado. Nunca push ni unión a `main` sin que lo pida. `LakeWater.mat` queda siempre fuera.
- Pruebas: `powershell -ExecutionPolicy Bypass -File Tools\run-editmode-tests.ps1 -Filter <Clase>` (añadir `-Platform PlayMode` si toca). Unity cerrado. Solo las de lo que se toca. Abajo se abrevia «Pasar `<Clase>`».

## Lo que cambia por el trabajo reciente (hasta `e2cd5c3`)

- **Reparto:** varios muebles admiten la credencial (`PrototypeAssetBuilder.Containers.cs:126-132`), no solo las zonas. Hay que quitarla de los dos sitios.
- **Aturdir** ya no es solo cosa del dardo: el cortocircuito y el cepo de los roles llaman a `CreatureAgent.ServerStun`.
- **Señal de un rol** (`NetworkPickup.CollectKeyItems`) marca objetos `ItemKind.Key`. La llave de la celda es de ese tipo: también se marcará. Se acepta, es la habilidad.
- **Final:** `EscapeCreatureTracker` elige la criatura de la cinemática. Dogdi no puede contar ahí: no tiene plano.
- **Ala apagada:** `WingVisibility` oculta lo que cuelga de `Ala_Bioterio`. Dogdi y sus ojos no cuelgan de ese nodo.
- **Puertas atascadas al azar** (`Ideas010.cs:197-204`): en una misma partida pueden tocar las dos puertas libres de los corrales, y solo quedaría el conducto agachado. No era grave; ahora los corrales son paso obligatorio. **[C]** `Puerta_Viv_Galeria-Corrales_O` deja de ser candidata.

## Fallos a vigilar

1. Quien lleva la llave cae o se desconecta → la llave queda en el suelo y se puede coger. (Tarea 1)
2. Sueltas el botón, te alejas o te derriban a mitad del candado → vuelve a cero y la llave no se gasta. (Tarea 2)
3. Alguien cierra la reja contigo dentro → se abre desde dentro sin llave. (Tarea 4)
4. Un dardo, un cepo o un cortocircuito lo pilla en pleno salto → despierta y se va a un rincón; no se queda clavado ni muerde. (Tarea 5)
5. Le cierran una puerta en medio de la persecución o el camino a su rincón → elige otro rincón alcanzable; no se queda empujando. (Tarea 6)

## Archivos

| Archivo | Para qué |
|---|---|
| `World/Interaction/MissionContracts.cs`, `Inventory/Model/MissionLayoutPlan.cs` | Papel y acceso `CellKey` |
| `Inventory/Model/HoldModel.cs`, `Inventory/Network/CellPadlock.cs` (nuevos) | Candado mantenido |
| `World/Interaction/IHoldInteractable.cs`, `World/Interaction/IGuardedCell.cs` (nuevos) | Soltar el botón; estado de la celda |
| `DebugTools/Editor/Art/PrototypeAssetBuilder.Hound.cs` (nuevo) | Celda, `HoundHome` y prefab |
| `Creatures/Hound/` (nuevo) | `HoundDefinition`, `HoundBrain`, `HoundHome`, `HoundMotions`, `HoundAnimator`, `HoundPresence`, `HoundSounds`, `HoundJumpscare` |
| `ArtSource/Props/Celda/`, `ArtSource/Creatures/Hound/` (nuevos) | Fuentes de Blender |
| `Tests/EditMode/Creatures/HoundBrainTests.cs`, `Tests/EditMode/Inventory/HoldModelTests.cs`, `Tests/PlayMode/HoundTests.cs`, `Tests/PlayMode/CellTests.cs` (nuevos) | Pruebas |

---

### Tarea 1: La llave y la credencial en el reparto

**Archivos:** modificar `MissionContracts.cs`, `MissionLayoutPlan.cs` (grants y prioridad), `PrototypeAssetBuilder.cs` (objeto), `PrototypeAssetBuilder.Scatter.cs`, `PrototypeAssetBuilder.Containers.cs`, `PrototypeAssetBuilder.Lab.cs` (pickup `LlaveCelda`), `UI/Prototype/ProceduralUiIcons.cs`. Pruebas: `MissionLayoutPlanTests.cs`, `UiResourcesAndIconsTests.cs`.

**Produce:** `MissionAccessFlags.CellKey = 1u << 13`; `MissionItemRole.CellKey = 1u << 14`, incluido en `MandatoryRoles`; `cellKeyItem` (`Item_LlaveCelda`, «Llave de la celda», `ItemKind.Key`); zona de reparto `"CeldaDogdi"`.

- [ ] **1. Prueba que falla** en `MissionLayoutPlanTests`: `TheCredentialIsAlwaysInTheCellAndItsKeyNever` con 2000 semillas por cada `MatchDifficulty`, usando `ItemScatter.SpecsFor` y sitios con una zona `CeldaDogdi` (acceso `CellKey`, admite solo `Credential`) y cuatro sitios de llave en `Bioterio`:

```csharp
Assert.IsTrue(result.IsValid, result.ErrorMessage);
Assert.IsFalse(result.UsedFallback);
Assert.AreEqual("CeldaDogdi", spots[result.ItemSpotIndices[credential]].Zone);
Assert.AreEqual("Bioterio", spots[result.ItemSpotIndices[cellKey]].Zone);
Assert.AreEqual(4, keySpotsUsed.Count, "La llave sale en las cuatro salas");
```

  Y `ValidatorRejectsTheKeyLockedInsideItsOwnCell`: la llave en `CeldaDogdi` da `IsValid == false`.
- [ ] **2. Pasar `MissionLayoutPlanTests`:** no compila, falta `CellKey`.
- [ ] **3. Código:** los dos valores nuevos, `DefaultGrants(CellKey) => CellKey`, prioridad de `CellKey` justo antes de `Credential`. Icono propio de llave de anilla.
- [ ] **4. Escena:** en el laboratorio, quitar `Credential` de `t1SecurityRoles`, `t1ToolRoles` y de los muebles (el bosque no cambia). Añadir `CellKey` solo a los sitios de `Bioterio` dentro de Recepción (−14…−2, 32…46), Cuidador (−14…−6, 46…62), Lavado (22…36, 32…46) y Quirófano (24…36, 46…62). `Carved("Bioterio")` recorta la celda, x > 20 y z > 58, para que ni un generador ni otro objeto caigan dentro. `CeldaDogdi` tiene un solo sitio, puesto a mano en (22,6; 0; 60,6), que admite solo `Credential` y pide `CellKey`.
- [ ] **5. Pasar `MissionLayoutPlanTests`, `ItemScatterSceneTests` y `MultipleSeedsVaryLocationsAndGeneratorsWithoutSoftlocks`:** en verde. Añadir a `LabMissionTests` `TheCellKeyIsLeftOnTheFloorWhenItsCarrierDisconnects`, calcada de la del fusible.
- [ ] **6. Guardar.**

### Tarea 2: Candado que se abre manteniendo pulsado

**Archivos:** crear `HoldModel.cs`, `CellPadlock.cs`, `IHoldInteractable.cs`, `IGuardedCell.cs`; modificar `PlayerInputReader.cs`, `PlayerInteractor.cs`, `UI/Prototype/VitalsHud.cs` (reutiliza `Progress`). Prueba: `HoldModelTests.cs`.

**Consume:** `cellKeyItem`. **Produce:**

```csharp
public sealed class HoldModel { public HoldModel(float seconds); public float Progress { get; } public ulong? Holder { get; }
    public bool Begin(ulong who); public void Cancel(ulong who); public bool Tick(float dt, bool stillValid); } // true una sola vez, al terminar
public interface IHoldInteractable { void RequestRelease(); }
public interface IGuardedCell { bool IsOpen { get; } bool IsLooted { get; } }
public sealed class CellPadlock : NetworkInteractable, IHoldInteractable, IGuardedCell, ILockPromptProvider // serializa door, key, catalog, guarded (NetworkPickup), holdSeconds = 3
```

- [ ] **1. Pruebas que fallan** en `HoldModelTests`: `ThreeSecondsOpenItOnce` (a 2,9 s `false`, a 3,0 s `true`, después `false`); `LettingGoStartsOver` (2 s, `Cancel`, `Progress == 0`); `ASecondPersonCannotTakeOver` (`Begin(2)` da `false` y `Cancel(2)` no corta al primero); `InvalidCancels` (`Tick(dt, false)` deja `Holder == null`).
- [ ] **2. Pasar `HoldModelTests`:** no compila.
- [ ] **3. `HoldModel`.** Pasar: en verde.
- [ ] **4. `CellPadlock`:** empezar exige la llave; seguir exige estar vivo, a su alcance y con la llave. Al terminar gasta la llave, quita el cierre, abre la puerta y esconde el candado. Emite `StimulusType.DoorSlow` al empezar y `DoorFast` al abrir. Sin llave, también con las pinzas, el texto es exactamente «Candado blindado: hace falta su llave». Con ella, «Mantén para abrir el candado».
- [ ] **5. `PlayerInputReader`:** `InteractHeld`, con el mismo bloqueo que `InteractPressed`. `PlayerInteractor` avisa con `RequestRelease()` al soltar o al dejar de apuntar. Vale igual con mando.
- [ ] **6. Pasar `HoldModelTests` y `GamepadActionMapTests`:** en verde. **Guardar.**

### Tarea 3: Celda, candado, llave, cuidador y diario en Blender

**Archivos:** crear `ArtSource/Props/Celda/celda.py` y su `.blend`; modelos en `Assets/_Project/Art/Models/Celda/`.

**Produce:** `Celda_Reja`, `Celda_Puerta` (bisagra en el origen, 1,2 × 2,05 m), `Celda_Paja`, `Candado`, `Candado_Arco`, `LlaveCelda`, `CuidadorNoche`, `Diario`.

- [ ] **1.** Modelar. Candado de latón con arco de acero y llave de anilla redonda con agujero y paletón dentado, como las referencias del usuario. El cuidador, sentado contra la pared del fondo, chaqueta puesta y diario en la mano; sin cara reconocible de ningún protagonista.
- [ ] **2.** Fotos: conjunto desde fuera, cuidador por dos lados, candado y llave de cerca. **Enseñarlas al usuario antes de seguir.**
- [ ] **3.** Exportar. Límite: 25.000 triángulos entre todo. **Guardar.**

### Tarea 4: La celda en los corrales, las notas y la luz

**Archivos:** crear `PrototypeAssetBuilder.Hound.cs` (`BuildHoundCell`); modificar `PrototypeAssetBuilder.Vivarium.cs`, `.Notes.cs`, `.Ideas010.cs`, `World/Power/PoweredLights.cs`. Pruebas: `CellTests.cs`, `VivariumTests.cs`, `LabMissionTests.cs`.

**Consume:** tareas 1–3. **Produce:** puerta `Puerta_CeldaDogdi`, candado `Candado_CeldaDogdi`, notas `Nota_AvisoCelda` y `Nota_DiarioNoche`.

- [ ] **1. Pruebas que fallan** en `CellTests`: `WithoutTheKeyTheCellStaysShut` (con las pinzas en la mano, sigue cerrada y sale el texto del candado); `HoldingWithTheKeyOpensItAndUsesItUp`; `FromInsideItAlwaysOpens` (reja cerrada con el jugador dentro: `ServerTryInteract` da `Ok`); `TheCredentialCannotBeSeenFromOutside` (rayo desde los ojos de un jugador a 2 m de la reja: lo tapa el cuerpo).
- [ ] **2. Montaje:** x 20…24, z 58…62, con la puerta en la cara sur, hacia fuera. Quitar el abrevadero (20,5; 60,8) con su paja, el banco (23,2; 58,8) y acortar la valla (19,5; 57,5) para que no tape la reja. La credencial, junto al cuerpo por el lado que no se ve.
- [ ] **3. Notas:** los dos textos de `DOGDI.md`, letra por letra. El aviso, en la pared este fuera de la celda, sin tapar la puerta del Quirófano (24; 54).
- [ ] **4. Luz, solo corrales:** `Brillo_Viv_Corrales_1/2` de 2,1/2,0 a 0,5; `Emergencia_Viv_4` de 3,6 a 1,2, alcance 6 m; `Luz_Viv_Corrales_2` queda fundida con un campo nuevo guardado en `PoweredLights` (`burntOut`; `SetDead` no se guarda en la escena) y no vuelve con la corriente.
- [ ] **5. Variaciones** (`PrototypeAssetBuilder.Ideas010.cs`): quitar `Puerta_Viv_Galeria-Corrales_O` de `shortcutSpecs` y su `Edge`; añadir `CeldaDogdi` a `allZones` y `Edge("Main_Bioterio_CeldaDogdi", "Bioterio", "CeldaDogdi", MissionAccessFlags.CellKey, main: true)`. Prueba en `CellTests`: `TheCorralsAlwaysKeepADoorOpen`, con 200 semillas.
- [ ] **6.** Regenerar (`-BuildPrototypeAssets`). Pasar `CellTests`, `VivariumTests` y `LabMissionTests`, con la llave y la celda añadidas a `FullMissionFromEntranceToExtraction` y a las dos pruebas de puertas: en verde. `AutoplayBot` mantiene `InteractHeld` 3 s ante el candado para poder acabar sus partidas.
- [ ] **7.** Captura de los corrales con y sin corriente, mirada de verdad. **Guardar.**

### Tarea 5: Cómo piensa

**Archivos:** crear `HoundDefinition.cs`, `HoundBrain.cs`, asmdef; modificar `Percepts.cs`, `CreatureState.cs`, `CreatureBrain.cs`. Prueba: `HoundBrainTests.cs`.

**Produce:**

```csharp
// Percepts: bool PreyReading, OtherPreyNear, DoorInWay.   CreatureAction: Growl = 12, Howl = 13.
// CreatureBrain: public virtual ulong? SparedPrey => null;   // los sentidos prefieren a otra si la hay cerca
public interface IHoundHome { IReadOnlyList<Vector3> Dens { get; } bool IsDark(int den); Bounds Territory { get; } Bounds Cell { get; } Vector3 CellDoor { get; } bool CellLooted { get; } }
public sealed class HoundBrain : CreatureBrain { public HoundBrain(HoundDefinition d, IHoundHome home, int difficulty, int seed);
    public int Den { get; } public bool EyesOpen { get; } public float RestLeft { get; } }
```

`HoundDefinition`, valores iniciales: `RestSeconds {45,30,20,14}`, `ChaseSeconds {4,5,6,7}`, `LeapFrom 4–7`, `BarkLead 0,7`, `LeapSpeed 7`, `ChaseSpeed 5,6`, `EyesBeforeLeap 1,5`, `FaceLightSeconds 0,5`, `WarnDistance 6`, `GuardDistance 6`, `LootedRestFactor 2`, `OpensDoors false`.

Estados: `Stalk` acecha, `Alert` ladra, `Pounce` salta, `Chase`, `Attack`, `Retreat` cambia de rincón, `Feed` come.

- [ ] **1. Pruebas que fallan**, con una casa de prueba de cuatro rincones:

| Prueba | Comprueba |
|---|---|
| `WaitsStillAndSilentWithItsEyesOpen` | 20 s sin nadie: `Stalk`, `Speed == 0`, ninguna acción |
| `BarksThenLeaps` | presa a 5 m: `Screech`, y `Pounce` entre 0,65 y 0,8 s después |
| `NeverLeapsBeforeItsEyesHaveBeenInSight` | con 1,4 s de línea de vista no ladra; si se corta, la cuenta vuelve a cero |
| `TheFirstTimeSomeoneNearsTheCellItOnlyWarns` | a menos de 6 m de la celda: `Growl` y nada más; la segunda vez, ataca |
| `ALightWhileStalkingMovesItToAnotherDen` | `EyesOpen == false`, `Retreat`, `Den` distinto |
| `HalfASecondOfLightEndsTheChase` | a 0,4 s sigue; a 0,5 s, `Retreat` |
| `TheChaseLastsWhatTheDifficultySays` | 4/5/6/7 s y luego `Retreat` |
| `AfterAnAttackItRestsInADifferentDen` | rincón distinto y sin atacar 45/30/20/14 s |
| `OneBiteAndItLeaves` | tras `Strike` acertado, `Retreat`, sin segundo golpe |
| `NeverBitesInsideTheCell` | presa dentro de `Cell`: ni `Pounce` ni `Attack`; se queda a 5–7 m de `CellDoor` |
| `LeavesReadersAlone` | con `PreyReading` no ataca |
| `SparesTheSamePersonIfAnotherIsNear` | `SparedPrey` es la última atacada; si está sola, sí la ataca |
| `NeverChasesOutOfTheVivarium` | `Goal` siempre dentro de `Territory`; presa fuera: `Retreat` |
| `OnlyUsesDarkDens` | nunca elige un rincón con `IsDark == false` |
| `LootingTheCellHowlsOnceAndDoublesTheRest` | un solo `Howl`; descanso × 2 |
| `StunnedInMidLeapItWakesAndHides` | `OnStunned` en `Pounce`: sin `Strike`, `Rush == null`, acaba en `Retreat` |
| `ADoorInTheWaySendsItToAnotherDen` | `DoorInWay` 1 s: otro rincón |

- [ ] **2. Pasar `HoundBrainTests`:** no compila.
- [ ] **3. Escribir `HoundDefinition` y `HoundBrain`.** No usa adaptación ni «te mira y se va»: ya acecha. La sirena funciona por la base (`CallToEat`).
- [ ] **4. Pasar `HoundBrainTests` y las pruebas de cerebro de las otras siete:** en verde. **Guardar.**

### Tarea 6: Vivir en el Bioterio

**Archivos:** crear `HoundHome.cs`; modificar `CreatureAgent.cs`, `CreatureSenses.cs`, `CreatureDefinition.cs` (`OpensDoors = true` por defecto), `ReadableNote.cs`, `EscapeCreatureTracker.cs`, `MatchSetup.cs`, `HostSceneFixture.cs`, `PrototypeAssetBuilder.Hound.cs`. Pruebas: `HoundTests.cs`, `Phase3EscapeTests.cs`, `MatchSetupTests.cs`.

**Consume:** tareas 4 y 5. **Produce:** `HoundHome : MonoBehaviour, IHoundHome` con `static HoundHome Current`, `static bool Enabled`, `CreatureAgent ServerSpawn(int seed)`; `ReadableNote.ServerIsReading(ulong clientId)`; `MatchSetup.HoundId = "dogdi"`, con `NameOf` «The Hound» y fuera de `Creatures`.

- [ ] **1. Pruebas que fallan.** EditMode: Dogdi no cambia `PickCreatureIndex()`, y no aparece en `Resolve`, `CountIn` ni en Pesadilla. PlayMode, `HoundTests`: `AppearsInEveryLabMatchBesidesTheChosenOnes`; `DensAreFairAndTwoStayDarkWithPower` (8–10 rincones, a 3 m o más de toda puerta y sitio de llave, camino entre todos, dos o más oscuros con corriente); `AClosedDoorStopsItAndItPicksAnotherDen`; `ReadingANoteKeepsYouSafe`; `StaysInTheVivariumWhenYouRunOut`; `TheFeedSirenCallsItToo`.
- [ ] **2. `HoundHome`:** aparece al empezar la partida, sin el margen de las demás, en un rincón oscuro. El bosque no lleva este componente. No pasa por `CreatureSpawner.Spawned` ni por `speedScale`: sus números ya van por dificultad. La oscuridad se decide con `PoweredLights.IsLit` de la lámpara de cada rincón, no con el brillo, que cambia según la cámara. En las demás pruebas, `HostSceneFixture` lo deja apagado.
- [ ] **3. `ReadableNote`:** el host apunta quién abre y el cliente avisa al cerrar o apartarse. Se borra al desconectarse.
- [ ] **4. `CreatureAgent`:** con `OpensDoors == false`, una puerta cerrada delante activa `DoorInWay` y no se fuerza. Los conductos agachados, como las demás.
- [ ] **5.** Regenerar. Pasar `HoundTests`, `Phase3EscapeTests`, `MatchSetupTests`, `FeedSirenTests`, `CreatureDoorTests` y `NotesAndWorkshopTests`: en verde. **Guardar.**

### Tarea 7: Modelo y animaciones en Blender

**Archivos:** crear `ArtSource/Creatures/Hound/hound.py`, `hound_mover.py`, `Hound.blend`; salida en `Assets/_Project/Art/Creatures/Hound/`.

**Consume:** `Concepto_Hound.blend`, aprobado. **Produce:** malla, texturas y `Movimientos_Hound.bytes` (cabecera `SWHM`: huesos, y por movimiento nombre, segundos, si se repite, metros y giros), con las acciones `Sentado`, `Acecho`, `Aviso`, `Ladrido`, `Salto`, `Carrera`, `Mordisco`, `Huida`, `Comer`, `Aullido` y `Susto`.

- [ ] **1.** Aligerar a 45.000 triángulos como mucho y un material. Tienen que seguir viéndose dientes, hueso y cara. Placa del collar: «DOGDI».
- [ ] **2.** Esqueleto de cuadrúpedo con mandíbula, orejas y cola. Los ojos, aparte, para encenderlos solos.
- [ ] **3.** Animar y dejar las acciones editables en el `.blend`. Fotos de cada una por dos lados. **Enseñarlas al usuario antes de seguir.**
- [ ] **4.** Exportar. **Guardar.**

### Tarea 8: Cuerpo, ojos, voz y susto en el juego

**Archivos:** crear `HoundMotions.cs`, `HoundAnimator.cs`, `HoundPresence.cs`, `HoundSounds.cs`, `HoundJumpscare.cs`, `Tools/audio/hound_audio.py`; completar el prefab. Pruebas: `HoundTests.cs`, `PrefabMeshTests.cs`.

**Consume:** `HoundBrain.EyesOpen` replicado como `NetworkVariable<bool>` en `HoundPresence`.

- [ ] **1. Pedir permiso** para las grabaciones CC0 (ladrido, gruñido, jadeo, aullido, uñas), con nombre, origen y tamaño. Sin permiso, la tarea sigue muda y se dice.
- [ ] **2. Pruebas que fallan:** `StalkingShowsOnlyItsEyes` (`EyesOpen`: ojos encendidos y ningún sonido; a oscuras, captura con dos puntos rojos y sin cuerpo); `EyesStayVisibleFromOutsideTheWing` (ningún renderer de Dogdi entre los que apaga `WingVisibility`); `LightClosesItsEyesAndItsClawsAreHeard`.
- [ ] **3.** `HoundMotions` lee el archivo y `HoundAnimator` mezcla por estado; el paso sigue a la velocidad real para que no patine. Los ojos brillan por material, sin alumbrar el rincón.
- [ ] **4.** Sonidos con aviso visual si el jugador los tiene activados, como las demás. Susto con `CreatureJumpscare`.
- [ ] **5.** Añadir los sonidos a `CreatureSoundWarmup`. Pasar `HoundTests`, `PrefabMeshTests` y `SoundTests`: en verde. Mirar las capturas. **Guardar.**

### Tarea 9: Cierre

- [ ] **1.** Pasar EditMode entero y las PlayMode de lo tocado, más las de las otras siete criaturas. Punto de partida: EditMode 526/526 y tres fallos PlayMode ya conocidos, `TheBlowIsQuickButFair(*, AndandoYCorre)`.
- [ ] **2.** Actualizar `CREATURES.md`, `LORE.md`, `CREATURE_3D_PIPELINE.md`, `AUDIO_SOURCES.md`, `TEST_PLAN.md` y `DECISIONS.md`.
- [ ] **3.** Entregar al usuario la lista de pruebas: solo y con dos equipos; oscuridad de los corrales con y sin corriente; si los ojos se ven a tiempo; candado con teclado y mando; mismos ojos en las dos pantallas; FPS en los corrales.
