# REPORT_ANTIGRAVITY_007 — Diagnóstico y corrección de 5 fallos de playtest

**Fecha:** 2026-12-14  
**Agente:** Antigravity  
**Destinatario / Revisión:** Responsable del proyecto, Codex y Claude Code (integrador en `main`)  
**Worktree y rama:** `C:\Proyectos\SOMETHING-WAITS-GEMINI`, rama `gemini/pruebas`  
**Estado:** Corregido, sincronizado y validado en pruebas automatizadas; **sin commit, sin push y sin tocar `main`, escenas `.unity`, `Docs/DECISIONS.md` ni `Packages/manifest.json`**.

---

## 1. Causas raíz confirmadas y soluciones aplicadas

### Problemas 1 y 2 — Desarmador no visible y manos del personaje invisibles en primera persona
- **Causa raíz confirmada (YAML + marcas de tiempo):**
  - En `PrototypeAssetBuilder`, `MeshContainer` destruye las submallas previas de `Items.asset` y `Character.asset`, y `PropMesh.Fill` / `SculptedSkin.ToMesh` agregaban las nuevas mallas en memoria sin marcar `EditorUtility.SetDirty(container)` ni guardar el `.asset` antes de `PrefabUtility.SaveAsPrefabAsset(...)` (que escribe el `.prefab` a disco de inmediato).
  - En la regeneración parcial de las `00:23–00:25`, `Model_*.prefab` (`00:23:08`) y `Player.prefab` (`00:23:13`) se guardaron a disco apuntando a `fileID` en memoria (`-8850877761924199725` para `Model_Desarmador`, `755278384722948422` para `FirstPersonArm` y `FirstPersonArm_Left`), mientras que `Items.asset` y `Character.asset` quedaron en disco de las `00:18:46` con `fileID` distintos (`-4300512861633204905` y `5127110262979712634`), dejando `MeshFilter.sharedMesh == null` (*Missing Mesh*) en ambas manos, en `Model_Linterna_Mano` y en `Model_Desarmador`.
- **Solución aplicada:**
  - `PropMesh.Fill`, `SculptedSkin.ToMesh`, `PrototypeAssetBuilder.MeshContainer` y `SaveModel` ahora marcan `SetDirty(container)` y ejecutan `AssetDatabase.SaveAssetIfDirty(container)` **antes** de `PrefabUtility.SaveAsPrefabAsset(...)`, garantizando atomicidad `contenedor -> prefab`.
  - `BuildItemModelsOnly` actualiza también `Player.prefab`, y se añadió `PrototypeAssetBuilder.RepairPrefabsWithoutScenes` (`SOMETHING WAITS > Prototipo > Reparar mallas y prefabs (sin escenas)`) para resincronizar contenedores y prefabs en modo batch sin regenerar ninguna escena `.unity`.
  - Verificado en YAML y en PlayMode: `Items.asset` y `Model_Desarmador.prefab` coinciden en `fileID: 732336139008370219`; `Character.asset` y `Player.prefab` (`FirstPersonArm` y `FirstPersonArm_Left`) coinciden en `fileID: 7978722951324474655`.

### Problema 3 — Aviso `"Golpear panel"` sin efecto perceptible
- **Causa raíz confirmada:**
  - `Panel_Metalico` (`NetworkNoiseMaker` en Almacén, `(15.8, 1.4, -4.0)`) es el señuelo físico aprobado del sistema de estímulos (`C-05`, validado en `StimulusTests.HittingThePanelIsStructureHit`), donde el host emite `StimulusType.StructureHit` (`35f`).
  - Parecía inerte por dos motivos: (1) la chapa `Plate` no tenía respuesta visual al golpearse, y (2) reproducía `ProceduralSounds.Thunk` (`0.18 s`, apagado) que además quedaba destruido/mudo tras reentrar en PlayMode por el fallo del Problema 4.
- **Solución aplicada:**
  - Se conservó la mecánica autoritativa del host y el texto `"Golpear panel"`.
  - En `NetworkNoiseMaker.PlayHitRpc()` (enviado por el host a todos los jugadores) se añadió una **vibración/hundimiento físico amortiguado** (`0.45 s`) sobre la placa `Plate` y un nuevo clip metálico resonante requerido `ProceduralSounds.MetalPanelHit` (`0.62 s`, alcance `28 m`). La criatura solo reacciona si percibe el estímulo físico `StructureHit` con sus sensores (`C-05`).

### Problema 4 — `PlayOneShot was called with a null AudioClip` y sonidos ausentes
- **Causa raíz confirmada (doble):**
  1. `ProjectSettings/EditorSettings.asset` tiene activo `m_EnterPlayModeOptionsEnabled: 1` y `m_EnterPlayModeOptions: 3` (*Disable Domain Reload*). Todos los clips generados en runtime con `AudioClip.Create` en `ProceduralSounds` y en las 6 clases `*Sounds` (`GoatSounds`, `GuestSounds`, `TrackerSounds`, `ObserverSounds`, `ClimberSounds`, `ResidentSounds`) carecían de `HideFlags.HideAndDontSave` y se cacheaban en campos `static` leídos con el operador C# `??=` (o `if (steps == null)` en `ProceduralSounds.Footstep`). Al salir de PlayMode o descargar recursos, Unity destruía el objeto nativo del `AudioClip` (*fake null*: `clip == null` en Unity, pero `ReferenceEquals(clip, null) == false` en C#). Al volver a entrar en PlayMode, `??=` no regeneraba el clip y devolvía el objeto destruido, disparando `PlayOneShot was called with a null AudioClip` en cada paso e interacción y dejando mudos pasos, linterna, puertas, ambiente y sonidos procedurales de criaturas.
  2. `AudioMix.Reset()` (en `SubsystemRegistration`) restablecía `duck = 1f` sin llamar a `Apply()`, por lo que salir de PlayMode durante una captura dejaba `AudioListener.volume` atenuado (`0.04`).
- **Solución aplicada:**
  - En `ProceduralSounds.Make`, `Soft`, `Loud` y `TensionMusic.Clip` se asigna `clip.hideFlags = HideFlags.HideAndDontSave`.
  - Se añadió `ProceduralSounds.Ensure(ref slot, build)` usando la comparación sobrecargada de Unity (`slot != null`) y se sustituyeron todos los `??=` en `ProceduralSounds` y en los 6 `*Sounds`, además de validar `steps[idx] == null` en `Footstep(index)` y los arreglos estáticos de `TensionMusic`.
  - `AudioMix.Reset()` ahora llama a `Apply()` para restaurar `AudioListener.volume = master * duck`.
  - En `AmbientAudio` y `CreatureJumpscare` se comprueba explícitamente que el clip cargado de `SoundFiles` no sea nulo antes de `PlayOneShot` (`SoundFiles.Get` ya registra `LogError` una vez si faltara un recurso requerido). Se respetan `C-03` y `C-06`.

### Problema 5 — Criaturas atrapadas dentro de puertas cerradas con tarjeta
- **Causa raíz confirmada (triple):**
  1. `CreatureSpawner.SpawnLater` elegía siempre el `spawnPoint` más lejano al jugador sin comprobar conectividad en el `NavMesh`. En `Lab_01`, desde la entrada `(2.5, 0, -24.75)`, los puntos más lejanos eran **Invernadero `(27.8, 0, 21.6)`** y **Criogenia `(-15, 0, 22.6)`**, ambos encerrados detrás de puertas con herramienta/tarjeta roja y puertas de Contención sin energía (`DoorNavBlocker` activo).
  2. `NetworkDoor.IsDoorwayOccupied()` usaba `OverlapBuffer` de tamaño `8` y medio grosor `0.45 m`; en marcos con más de 8 colliders estáticos podía omitirse el `CapsuleCollider` de `IBlocksDoors` y permitir cerrar una puerta sobre una criatura.
  3. `CreatureAgent.Move` podía caminar hacia puntos de ronda (`habitat.Rounds`) situados tras puertas bloqueadas (`PathPartial`) o quedar rozando el volumen recién tallado de un `DoorNavBlocker`.
- **Solución aplicada (100 % autoritativa del host, sin abrir puertas de tarjeta/herramienta ni usar datos ocultos del jugador):**
  - `CreatureSpawner.ChooseReachableSpawnPosition` + `ResolveOpenAnchor()` filtran los `spawnPoints` que tienen `NavMeshPathStatus.PathComplete` hacia la red principal abierta del territorio (`territory[0]`) antes de elegir aparición (funciona en `Lab_01` actual sin regenerar la escena), y `PrototypeAssetBuilder.Creature.cs` reubica esos 3 puntos a salas abiertas para futuras regeneraciones.
  - `NetworkDoor.IsDoorwayOccupied()` amplía `OverlapBuffer` a `32` y el umbral a `0.65 m` para impedir el cierre sobre criaturas.
  - `CreatureAgent` añade `EvictFromBlockedDoorway()` (si una puerta cerrada e infranqueable `!CreatureCanPass` solapa al agente, lo retira suavemente a su propio lado accesible sin cruzar la puerta) y descarta de inmediato destinos `PathPartial`/`PathInvalid` durante `Roam`, `Search` y `Retreat` para recalcular una ruta abierta.

---

## 2. Archivos modificados y motivo

### Código C#
- `Assets/_Project/Code/DebugTools/Editor/Art/PropMesh.cs` — `SetDirty(container)` al añadir mallas.
- `Assets/_Project/Code/DebugTools/Editor/Art/SculptedSkin.cs` — `SetDirty` + `SaveAssetIfDirty(container)` antes de referenciar mallas en prefabs.
- `Assets/_Project/Code/DebugTools/Editor/Art/PrototypeAssetBuilder.Items.cs` — guardado atómico en `MeshContainer`/`SaveModel`, actualización de `Player.prefab` en `BuildItemModelsOnly` y comando `RepairPrefabsWithoutScenes`.
- `Assets/_Project/Code/DebugTools/Editor/Art/PrototypeAssetBuilder.Creature.cs` — reubicación de los 3 `spawnPoints` que caían en Invernadero, Criogenia y Observación.
- `Assets/_Project/Code/World/Interaction/NetworkNoiseMaker.cs` — vibración física amortiguada de `Plate` y sonido metálico `MetalPanelHit` replicado por RPC del host.
- `Assets/_Project/Code/World/Interaction/ProceduralSounds.cs` — `Ensure(ref slot, build)` con `slot != null`, `HideFlags.HideAndDontSave`, validación por elemento en `Footstep` y nuevo clip `MetalPanelHit`.
- `Assets/_Project/Code/Creatures/{Goat,Guest,Tracker,Observer,Climber,Resident}/*Sounds.cs` — migración de `??=` a `ProceduralSounds.Ensure`.
- `Assets/_Project/Code/World/Audio/AudioMix.cs` — `Apply()` en `Reset()` al iniciar sesión sin Domain Reload.
- `Assets/_Project/Code/World/Audio/TensionMusic.cs` — validación de clips destruidos y `HideFlags.HideAndDontSave`.
- `Assets/_Project/Code/World/Audio/AmbientAudio.cs` y `Assets/_Project/Code/Creatures/Core/Runtime/CreatureJumpscare.cs` — guarda explícita antes de `PlayOneShot`.
- `Assets/_Project/Code/Creatures/Core/Runtime/CreatureSpawner.cs` — `ChooseReachableSpawnPosition` y `ResolveOpenAnchor()`.
- `Assets/_Project/Code/Creatures/Core/Runtime/CreatureAgent.cs` — `EvictFromBlockedDoorway()` y recálculo inmediato ante `PathPartial`/`PathInvalid` en ronda/búsqueda/retirada.
- `Assets/_Project/Code/World/Interaction/NetworkDoor.cs` — `OverlapBuffer[32]` y margen `0.65 m` en `IsDoorwayOccupied()`.
- **Nuevo test:** `Assets/_Project/Code/Tests/PlayMode/PlaytestFixesTests.cs`.

### Contenedores de mallas y prefabs resincronizados (sin tocar escenas `.unity`)
- `Assets/_Project/Art/Models/{Character,Items,Climber,Goat,Guest,Observer,Resident,ResidentGrowth,Tracker}.asset`
- `Assets/_Project/Prefabs/Players/Player.prefab`
- `Assets/_Project/Prefabs/Items/Pickup.prefab` y `Assets/_Project/Prefabs/Items/Models/Model_*.prefab`
- `Assets/_Project/Prefabs/Creatures/{Climber,Goat,Guest,Observer,Resident,Tracker}.prefab`
- Materiales regenerados por `LabMaterials.Build()` durante `RepairPrefabsWithoutScenes`.

### Coordinación de propiedad (para Claude Code)
- **Ninguna escena `.unity`** (`Lab_01.unity`, `Proto_NetworkTest.unity`, `Prueba_Escalada.unity`) fue modificada.
- `Player.prefab`, `Model_*.prefab` y `Creatures/*.prefab` se resincronizaron en `gemini/pruebas` únicamente porque en el commit previo `7d692bf` de esta rama habían quedado con `m_Mesh` huérfanos; al integrar en `main`, Claude Code puede tomar solo los cambios C# y ejecutar `PrototypeAssetBuilder.BuildAll` (o `RepairPrefabsWithoutScenes`).

---

## 3. Pruebas ejecutadas y resultados reales

- **Sincronización batch `PrototypeAssetBuilder.RepairPrefabsWithoutScenes`:** **ExitCode 0**, 0 errores de compilación.
- **EditMode (`Tools\run-editmode-tests.ps1`):** **218 / 218 pasaron, 0 fallaron, 0 omitidas**.
- **PlayMode nuevo (`PlaytestFixesTests` en `Lab_01`):** **4 / 4 pasaron, 0 fallaron, 0 omitidas**:
  1. `FirstPersonHandsAndScrewdriverAreVisibleAndSwitchCleanly` — valida mallas no nulas en ambas manos, linterna 3D, desarmador delante de cámara, cambio a palanca y ocultación al volver a linterna.
  2. `NoisePanelEmitsStructureHitVibratesAndPlaysMetalClip` — valida estímulo `StructureHit (35)` en host, vibración de placa y clip metálico.
  3. `DestroyedProceduralClipsRegenerateCleanlyWithoutNullPlayOneShot` — destruye clips procedurales de jugador, mundo y las 6 criaturas con `DestroyImmediate` y verifica que se regeneran y suenan en `PlayOneShot` sin warnings.
  4. `LockedCardDoorPreventsTrappedSpawnBlocksClosingOnCreatureAndKeepsSidesSeparated` — valida spawn conectado al pasillo abierto en `Lab_01`, separación tras `Puerta_C-K` con tarjeta roja, retiro desde umbral bloqueado y bloqueo de cierre de puerta abierta sobre una criatura.
- **PlayMode relacionado (`HeldItemTests;StimulusTests;SoundTests;LabMissionTests`):** **23 / 24 pasaron, 0 fallaron, 1 omitida** (`HeldItemTests.CaptureHands`, requiere `-Graphics`).

### Qué se validó automáticamente vs qué queda para prueba manual del usuario
- **Validado automáticamente:** mallas/jerarquía/visibilidad/frustum de manos y desarmador, vibración y estímulo del panel, regeneración de clips destruidos sin warnings `PlayOneShot(null)`, todos los WAV grabados en `Resources/Audio`, spawn alcanzable y bloqueo/evicción en puertas cerradas.
- **Requiere comprobación manual en Unity Editor (con pantalla y altavoces/auriculares):**
  - Juzgar visualmente la postura estética de las manos con linterna, desarmador y palanca en movimiento.
  - Escuchar en directo el timbre y mezcla del golpe al panel metálico, pasos, puertas, ambiente y criaturas tras entrar, salir y volver a entrar en PlayMode.
  - Observar en partida real que la criatura aparece activa en zonas abiertas sin quedar encerrada tras puertas de tarjeta.

---

## 4. Estado final de Git

- **Ruta:** `C:\Proyectos\SOMETHING-WAITS-GEMINI`
- **Rama:** `gemini/pruebas` (sin commit ni push nuevos sobre `7d692bf`).
- **Archivos previos conservados:** `ProjectSettings/URPProjectSettings.asset` (sin tocar), `PROPOSAL_ANTIGRAVITY_001.md`, `PROPOSAL_ANTIGRAVITY_002.md`, `REPORT_ANTIGRAVITY_005.md`, `REPORT_ANTIGRAVITY_006.md`.

---

## 5. Revisión de Claude Code (2026-12-14): aparición segura y pruebas

Encargo acotado a dos hallazgos de la auditoría y al encuadre del desarmador. No se rehizo ningún otro arreglo de este informe.

### Causa y solución
- **Aparición en un punto inaccesible.** Si ningún punto tenía ruta completa, o la referencia no estaba en el NavMesh, `ChooseReachableSpawnPosition` volvía a la lista completa de candidatos. Además, sin territorio ni consola, `ResolveOpenAnchor` usaba como referencia un punto de aparición, que siempre está conectado consigo mismo.
  - Ahora es `TryChooseReachableSpawnPosition(..., out chosen)` y devuelve `false` si no hay sitio seguro. `SpawnLater` registra un `LogError` y **no crea la criatura**. No reintenta: esa partida sigue sin criatura.
  - La referencia es el territorio o la consola de entrada, nunca un punto de aparición.
- **Sonido del panel.** La prueba comprueba ahora que el clip no es silencio, que la fuente puede sonar y está al alcance de quien golpea, que está callada antes, suena tras el golpe y se apaga después. **No demuestra que salga por los altavoces ni que suene bien.**
- **Encuadre del desarmador.** La prueba comprueba que el centro del modelo cae dentro del encuadre a 16:9, con la mano asentada. **No comprueba la postura ni si algo lo tapa.**

### Archivos cambiados
- `Assets/_Project/Code/Creatures/Core/Runtime/CreatureSpawner.cs`
- `Assets/_Project/Code/Tests/PlayMode/PlaytestFixesTests.cs` (2 pruebas nuevas: `WithoutASafePointThereIsNoSpawnPosition` y `WithoutASafePointTheCreatureNeverAppears`)
- Este informe.

### Pruebas ejecutadas por Claude Code (PlayMode, sin gráficos)
- `PlaytestFixesTests`: **6/6**, en dos ejecuciones seguidas.
- `PlaytestFixesTests;CreatureTests;StimulusTests`: **18/20**. Fallan dos de `CreatureTests`:
  1. `NavigationCoversTheLabAndRespectsLockedDoorsAndTheDuct`: `Ronda_9 (-16, 0, 8)` no es alcanzable desde el pasillo sin energía.
  2. `SeesWarnsChasesAndDownsAPlayerAndTheMissionIsLost`: tras derribar al jugador, la criatura no se aleja más de 5 m a tiempo. Su destino al empezar a retirarse era `(27.8, 0, 21)`, en el Invernadero, que ahora está tras una puerta con herramienta.
- Estas dos pruebas no pasan por el código cambiado aquí: llaman a `ServerSpawn` o leen `Territory`, que no se han modificado. **No se ejecutó la versión anterior para confirmarlo**, ni se ha investigado la causa. `CreatureTests` no figura entre las pruebas de la sección 3.
- No se ejecutaron EditMode ni el resto de PlayMode.

### Pendiente
- Investigar los dos fallos de `CreatureTests`. El segundo puede notarse jugando solo: la criatura podría quedarse junto al jugador derribado.
- Manual: escuchar el panel, ver la postura de las manos con desarmador y palanca, y observar la aparición en una partida real.

### Git
- Rama `gemini/pruebas`, sobre `7d692bf`. Sin commit ni push.
- Durante la segunda tanda (09:57), otra herramienta modificó `PrototypeAssetBuilder.Lab.cs` y `PrototypeAssetBuilder.Wings.cs`. No son cambios de Claude Code; no se han tocado ni revisado.

---

## 6. Los dos fallos de `CreatureTests` (Claude Code, 2026-12-14)

Esta sección sustituye a los fallos que quedaban pendientes en la sección 5.

### Causas y solución
1. **La criatura no se alejaba tras derribar: error real, introducido por el arreglo del problema 5.** La retirada elige el punto de ronda más lejano. Si estaba tras una puerta cerrada, `CreatureAgent.Move` borraba la ruta y lo daba por «llegada», y la criatura se paraba junto al jugador (contra D-08). La regla es común a todas las criaturas.
   - `TryFindRetreat` busca ahora otro punto de ronda con ruta completa: el más cercano a la sala elegida que la aleje al menos 10 m; si no hay, el más lejano. Si una puerta se bloquea a mitad de camino, vuelve a buscar.
2. **`Ronda_9` inaccesible: prueba anticuada, no un fallo del juego.** Está en el Despacho, que la misión variable cierra con palanca. La prueba distingue ahora las salas cerradas, exige que lo sigan estando con energía, enciende la red a través de la misión y comprueba que todo es alcanzable al abrir las cerraduras.

### Archivos cambiados
- `Assets/_Project/Code/Creatures/Core/Runtime/CreatureAgent.cs`
- `Assets/_Project/Code/Tests/PlayMode/CreatureTests.cs`

### Pruebas ejecutadas
- EditMode: **218/218**.
- `CreatureTests` + `PlaytestFixesTests`: **14/14**.
- Cabrío, Residente, Huésped (también su adaptación), Observador y Trepador: pasan; se omiten 5 capturas que necesitan `-Graphics`. Se ejecutaron con el arreglo de `CreatureAgent` ya aplicado.
- No se ejecutó el resto de PlayMode ni una partida con dos jugadores.

### Observado, sin cambiar
- `CreatureAgent` toma la energía de `FindAnyObjectByType<NetworkGenerator>()`. Con siete generadores en la escena puede tocarle uno cualquiera, incluso uno no elegido. Solo lo usa el Residente: podría reaccionar antes de que vuelva la luz o no reaccionar nunca. Debería leer el panel central (`IsFuseHub`).
- Hay rejillas dentro de salas cerradas: el Rastreador y el Trepador pueden entrar por los conductos y volver a salir por ellos tras su tiempo de espera. Es una decisión de diseño.

### Git
- `gemini/pruebas` sobre `7d692bf`, sin commit ni push.

---

## 7. Residente, avisos, bloqueos de misión y agarre (Claude Code, 2026-12-14)

Resuelve lo que la sección 6 dejó «observado» sobre la energía del Residente.

### Causas y cambios
1. **Residente invisible.** `Resident.asset` estaba vacío (451 bytes) y el prefab apuntaba a una malla inexistente. La regeneración de las 10:01 se cortó en él. `MeshContainer` guardaba el archivo ya vaciado antes de crear la malla nueva (cambio de Antigravity de hoy).
   - Regenerado solo el Residente. En el prefab cambian dos referencias (malla y raíces); roster idéntico.
   - `MeshContainer` ya no guarda el archivo vacío. `PrefabMeshTests` avisa si un prefab pierde malla, huesos o materiales.
2. **Energía del Residente.** `CreatureAgent` leía un generador cualquiera. Usa `NetworkGenerator.FindMain()`: el panel central (`IsFuseHub`) o, sin misión, un generador suelto. Solo decide el host.
3. **Avisos sin función.** El de la captura era un generador candidato elegido, antes de colocar el fusible: no aceptaba nada.
   - Generadores: solo se apuntan cuando pulsar hace algo. Los no elegidos, los que esperan fusible y los ya encendidos no muestran nada.
   - Panel central: «Colocar fusible» si lo llevas; «Requiere: Fusible» si no.
   - Consolas de filtración, bombas y criogenia (siguen en la escena, son de la misión antigua): fuera de servicio.
   - Consolas de entrada y extracción: dejan de ofrecerse una vez usadas.
4. **Bloqueos de progresión.**
   - **Criogenia:** se entra por el Despacho (palanca), pero el reparto solo contaba la tarjeta roja y podía dejar la palanca dentro. Medido: **171 de 2000 semillas (8,6 %)**. Ahora `MissionLayoutConfig_Lab01` declara que exige también palanca.
   - **`Bombas_04`:** rincón tras maquinaria, a 2,91 m de los ojos con un alcance de 2,8. Excluido del sorteo en la misma configuración.
   - **`Contenedor_Bombas`:** `Gen_Bombas` está encima. Al salir se acababa dentro de la máquina. `HidingSpot` busca un hueco libre para salir y no se ofrece si está tapado.
   - Sin cambios en cerraduras ni en el orden variable.
5. **Agarre.** Postura de mano por objeto (`handPosition`, `handEuler`, `useEuler` en `ItemDefinition`; valores de prototipo). Desarmador por el mango, palanca por el centro. Gesto al usar y al sacar el objeto, visible también para los demás. Modelos y animaciones de personaje sin cambios.
6. **Retirada y aparición.** Revisadas: ruta completa al retirarse; sin punto seguro, error en consola y no aparece. Sin cambios nuevos.
7. **Panel y audio.** Sin cambios. La prueba confirma golpe, clip con señal, fuente sonando y vibración. La escucha es manual.

### Pruebas ejecutadas al final, completas
- EditMode: **235/235**.
- PlayMode con gráficos: **155; pasan 152, fallan 0, omitidas 3** (`PowerDoesNotSinkTheFrameRate`, `CaptureMenuAndHud` y `CaptureUiPreview1080` necesitan editor con ventana).
- Nuevas: energía del Residente (1 y 2 de 3 generadores no, 3 sí), su cuerpo desde que aparece hasta que ataca con y sin luz, avisos contra acciones, puertas reales contra el reparto, 300 semillas, agarre, mallas de prefabs.
- Pruebas anticuadas puestas al día con la misión variable: `UpperFloorTests` (2), `PerformanceTests` (2), `LabCaptureTests`, `HidingTests` (objetos) y `LabMissionTests` (generador inactivo).
- Capturas revisadas en `BuildLogs/Captures`: `residente_*` y `herramienta_*`.
- **No probado:** un cliente real. La visibilidad del Residente en clientes se apoya en que usan el mismo prefab.

### Archivos
- **Claude Code, hoy:** `CreatureAgent`, `CreatureSpawner`, `ItemScatter`, `MissionLayoutConfig`, `FuseSocket`, `HeldItemVisuals`, `ItemDefinition`, `LabMission`, `PlayerInteractor`, `IHeldItem`, `NetworkConsole`, `HidingSpot`; `Resident.prefab`, `Resident.asset`, `ResidentGrowth.asset` y sus texturas; `Item_Desarmador`, `Item_Palanca`, `MissionLayoutConfig_Lab01`; pruebas citadas.
- **Los dos:** `NetworkGenerator`, `PrototypeAssetBuilder.Items/.Lab`, `CreatureAgent`, `CreatureSpawner`, `PlaytestFixesTests`. En `PrototypeAssetBuilder.Scatter` solo Claude Code.
- **Antigravity:** el resto de archivos modificados (sonidos, puertas, pickups, modelos y prefabs, `PrototypeAssetBuilder.Wings`, `URPProjectSettings`).
- La regeneración alteró nueve materiales comunes; se devolvieron a su contenido de `HEAD`. `ClimberDrool.mat`, que Antigravity tenía modificado, quedó también igual que en `HEAD` (solo variaban valores de mezcla).

### Pendiente
- **Regenerar `Lab_01`** (necesita visto bueno): los builders ya mueven `Gen_Bombas` y `Gen_Criogenia` y quitan las consolas antiguas, pero la escena sigue como estaba. Hasta entonces, las tres consolas y sus pilotos se ven sin hacer nada.
- `Prueba_Escalada.unity` (escena de desarrollo) tiene una malla perdida del Rastreador. No se tocó.
- Manual: retirada de criaturas, Residente con generadores variables y visible, agarre en movimiento y junto a paredes, escucha del panel, partida con dos jugadores.

### Git
- `gemini/pruebas` sobre `7d692bf`. Sin commit ni push. Ninguna escena modificada. Unity estaba cerrado; sin conflictos de edición durante el trabajo.

---

## 8. Los generadores son consolas con pantalla (Claude Code, 2026-12-14)

El usuario pidió quitar las cajas grises y que las consolas con pantalla hagan su función. **Autorizó con ello cambiar `Lab_01.unity`.** Sustituye lo que la sección 7 deja pendiente sobre regenerar la escena y su «ninguna escena modificada».

- Escena regenerada solo para el laboratorio, con la orden nueva `SOMETHING WAITS/Prototipo/Regenerar solo el laboratorio` (`BuildLabOnly`). No toca personajes, criaturas ni las otras escenas. El diseño de consola ya estaba en el builder de Antigravity.
- Los seis candidatos son consolas. Siguen eligiéndose tres por partida, después del fusible.
- Quitadas las tres consolas de la misión antigua (filtración, bombas y criogenia) y sus luces.
- `Gen_Bombas` pasa a (29.25, 0, -8) y `Gen_Criogenia` a (-16, 0, 25.3). `Contenedor_Bombas` queda libre.
- Se movieron dos puntos de objetos: `Dormitorios_05` y `Generador_07`. Siguen siendo 132.
- Archivos: `Lab_01.unity`, `Lab.asset`, `NavMesh_Lab.asset`, `PrototypeAssetBuilder.Lab.cs`, `LabMissionTests.cs`, `HidingTests.cs`.
- Prueba nueva: `EveryGeneratorConsoleCanBeAimedAtAndStarted` (las seis se apuntan, se encienden y dejan de ofrecerse).
- Resultado final: **EditMode 235/235; PlayMode 156: pasan 153, fallan 0, omitidas 3** (las mismas, necesitan ventana). Capturas de las seis revisadas.
- Pendiente manual: partida completa hasta el ascensor y partida con dos jugadores.
- Git: `gemini/pruebas` sobre `7d692bf`, sin commit ni push.

### 8.1 Mensaje de las consolas sin fusible (a petición del usuario)
- Las tres consolas elegidas vuelven a mostrar **«Sin energía: arranca el generador»** mientras falta el fusible. Sustituye lo dicho en la sección 7, punto 3 («los que esperan fusible no muestran nada»).
- Si se pulsa, responde «Falta el fusible». Con el fusible puesto: «Encender generador». En marcha y no elegidas: sin aviso.
- Archivos: `NetworkGenerator.cs`, `LabMissionTests.cs`.
- Pruebas: EditMode 235/235; PlayMode de misión, interacción, Residente y arreglos 32/32. No se repitió el PlayMode completo.

---

## 9. Primer bloque de la propuesta 001 (Claude Code, 2026-12-14)

El usuario pidió empezar `PROPOSAL_ANTIGRAVITY_001.md` por lo que se pudiera, **sin tocar los generadores**. Se hizo lo que no depende de decisiones pendientes. `Lab_01` se regeneró solo con `BuildLabOnly`. Ninguna decisión de `Docs/DECISIONS.md` cambia.

### Hecho

| Propuesta | Qué hay ahora | Archivos principales |
|---|---|---|
| §2.1 Intro | Al autorizar la entrada, todos ven el mismo texto a la vez (17 s). Enter, B u ○ pone o quita el voto; con todos los votos se omite. La compuerta se abre al acabar. La espera de la criatura empieza entonces | `World/Intro/*`, `UI/Prototype/IntroHud.cs`, `LabMission`, `CreatureSpawner`, `ConnectionMenu`, `ControlInput` |
| §3 Taller (L) | Sala nueva con puerta al Almacén, escondite, plano, nota y 10 sitios de objetos. El total pasa de 132 a 142 | `PrototypeAssetBuilder.Workshop.cs`, `.Scatter`, `.Wings`, `.Lab` |
| §6 Conducto 2 | Agachado, del Taller a Bombas. Pasos metálicos solo como sonido. Vapor intermitente que estorba la vista. Las criaturas no caben | `World/Ambience/MetalCrawlway.cs`, `SteamVent.cs` |
| §7.1 Cápsula | Mirar una cápsula concreta unos 10 s da un susto, una vez por partida. Sin daño ni ruido para las criaturas | `World/Ambience/CapsuleScare.cs` |
| §7.2 Notas | 12 notas de pared. Se leen sin parar la partida y se cierran al alejarse, girarse o esconderse. Cada jugador abre la suya | `World/Lore/ReadableNote.cs`, `UI/Prototype/NoteHud.cs`, `PrototypeAssetBuilder.Notes.cs` |
| §7.3 Suelos | Cristales (5) y latas (3) que hacen ruido al pisarlos. Casi nada si se va agachado | `World/Stimuli/NoisyGround.cs`, `StimulusSettings` |
| §7.3 Agua | Gota visible, onda y chapoteo en los charcos | `DripAudio`, `CharacterAnimator` |
| §7.3 Energía y huida | Las luces titubean 1,6 s al volver. Sirena y dos balizas cuando viene el ascensor | `PoweredLights`, `NetworkElevator` |
| §3 Dirección | Salida de emergencia hacia el pasillo alto: se abre desde dentro y queda sin cerrojo | `World/Interaction/EmergencyExit.cs` |
| Añadido | 4 planos de las plantas con «usted está aquí». No marcan objetos ni generadores | `PrototypeAssetBuilder.Plans.cs`, `Tools/generate-textures.py` |

### Valores y textos provisionales
- Ruido: cristal 42 m, latas 30 m; andando ×0,7, agachado ×0,1 (`StimulusSettings_Prototype`).
- Intro: 1 s de entrada, 4 s por frase, 4 s de objetivo. Los textos de la intro y de las 12 notas son provisionales.
- Cápsula 10 s. Vapor: 2,4 s cada 5-9 s.

### Fuera, y por qué
- **Generadores (§5):** por petición del usuario.
- **Escalera noroeste y Subestación alta:** Observación pide solo tarjeta roja y Criogenia también palanca. La escalera saltaría ese requisito. Hay que decidir la progresión.
- **Conducto 3 (Quirófano ↔ Observación):** Quirófano está abierto y Observación pide tarjeta roja. Sería un atajo ilegal.
- **Conducto 1:** se queda de Seguridad a Laboratorio, porque hoy las dos salas están abiertas. El cambio a Dormitorios solo hace falta si el Laboratorio pasa a pedir tarjeta roja.
- **Puertas rojas nuevas (Laboratorio, Bombas, Archivo, Quirófano):** cambian el reparto y la progresión ya comprobados.
- **Bloqueado por decisiones:** tres criaturas y reserva (D-06, D-14), llavero contra 4 huecos, criaturas dentro de conductos, voz y walkie-talkie (T-18), equipo táctico.

### Pruebas
- Nuevas: `SkipVoteTests` (3), `HazardTests` (5), `IntroTests` (3), `NotesAndWorkshopTests` (5).
- `LabMissionTests.EveryZoneAndObjectIsReachable`: la comprobación de Dirección excluye también la salida de emergencia, que por fuera está cerrada.
- `PerformanceTests.PowerDoesNotSinkTheFrameRate`: seguía encendiendo la luz como en la misión antigua y fallaba con ventana. Puesta al día y con el Taller añadido. El límite no cambia.
- Batería final completa: **EditMode 238/238; PlayMode con gráficos 169: pasan 165, fallan 0, omitidas 4** (necesitan ventana; pasaron aparte con ella).
- Con el editor en ventana: rendimiento, menú, HUD, intro y notas pasan. 101-133 FPS a 1080p (RTX 3060, editor).
- **Inestable:** `TheBlowIsQuickButFair("rastreador",AndandoYCorre)` falló una vez (jugador a 2,56 m, alcance 2,60). En las demás pasadas se libró con 2,66-2,76 m. No se cambió el equilibrio ni la prueba. El margen es muy justo.

### Sin probar
- Un segundo jugador real: votación con dos equipos, notas y sonidos vistos desde un cliente.
- Escucha de los sonidos nuevos y mando físico.
- Partida completa a mano hasta el ascensor.

### Git
- `gemini/pruebas` sobre `7d692bf`, sin commit ni push.

## 10. Consolas, Residente, aprendizaje y contornos (Claude Code, 2026-12-14)

A petición del usuario tras jugar una partida.

### Causas
- **Consolas mal puestas:** los 6 sitios se habían escrito a mano; el de Bombas caía contra un tanque.
- **Raíces que asoman:** solo se comprobaba la pared en el centro de la raíz, no en el borde.
- **Residente que ignora:** no reaccionaba a la linterna, ni a quien estaba justo fuera de su zona, y dormido miraba siempre a la misma pared. No se reprodujo la escena exacta de la captura: se corrigieron las tres causas posibles halladas en el código.

### Hecho
- **Consolas:** `PrototypeAssetBuilder.Generators.cs` busca pared lisa y libre, lejos de puertas y sin tapar carteles. 26 sitios en 13 salas. El host sigue sorteando 3, en salas distintas y en las dos plantas.
- **Raíces:** toda la raíz debe apoyar en pared; si no cabe, se encoge o va a otro sitio.
- **Residente:** se vuelve hacia la luz, reacciona a menos de 6,5 m aunque estés fuera de su zona y mira alrededor mientras espera.
- **Aprendizaje (`PreyPatterns`), las seis criaturas:** por dónde pasan, de qué sala a cuál huyen, qué escondites usan y, en quienes saltan o embisten (Rastreador y Cabrío), hacia qué lado esquivan. Todas menos el Residente eligen además táctica al perder a alguien (costumbre, adelantarse, escondites, emboscada) y repiten la que funciona. Solo usa lo percibido. **Empieza de cero en cada partida (D-10).** Se ve con F3.
- **Contorno:** `ItemOutline` en los seis objetos de la misión (tarjetas roja y negra, credencial, desarmador, palanca, fusible). No las baterías. No se ve a través de paredes; entero hasta 8 m, desaparece a 12 m. Color, grosor y distancia en `ItemOutline.mat`.

Todos los valores son provisionales.

### Pruebas
- Nuevas: `PreyPatternsTests`, `ItemOutlineTests`, tres en `ResidentBrainTests`, `ATorchOnItsBackWakesIt`, raíces planas y `NoGeneratorConsoleOverlapsAnything`.
- **EditMode 251/251. PlayMode con gráficos 174: pasan 169, falla 1, omitidas 4** (necesitan ventana; con ella pasan).
- **Falla de forma intermitente** `TheBlowIsQuickButFair("rastreador",AndandoYCorre)`: ya documentada en §9. Repetida cuatro veces, pasan tres; 2,57 m frente a un alcance de 2,60. Sin cambios en equilibrio ni en la prueba.
- Rendimiento con ventana: 92-121 FPS a 1080p en las medidas revisadas.
- Revisadas a ojo las capturas de las 26 consolas, los contornos y una raíz.

### Sin probar
- Si el aprendizaje se nota y resulta justo en una partida larga; segundo jugador real; mando físico.

### Git
- `gemini/pruebas` sobre `7d692bf`, sin commit ni push.

## 11. Cabrío sin atascos, Observador en las puertas y Subestación alta (Claude Code, 2026-12-14)

A petición del usuario tras jugar: «el cabrío se choca con cualquier cosita… la criatura a la que no le debes dar la espalda se bugeó en la puerta del almacén… sigue con lo demás del plan».

### Causas
- **Cabrío:** embestía sin mirar si había algo en medio, y cualquier roce con el borde de la navegación contaba como choque completo (3,5 s aturdido).
- **Observador en la puerta del Almacén:** `DoorNavBlocker` activaba el obstáculo de la hoja al empezar a abrirse; durante ~0,8 s el hueco entero quedaba fuera de la navegación y la criatura se desviaba por otra puerta o se quedaba con un camino parcial. Reproducido con `CreatureDoorTests` antes de arreglarlo (3 de 9 fallaban).

### Hecho
- **Puertas:** `NetworkDoor.IsFullyOpen`; la hoja solo recorta la navegación cuando la puerta está abierta del todo. Tras forzar una puerta, la criatura recalcula el camino.
- **Cabrío** (`GoatBrain`, `CreatureAgent`): no carga si hay un mueble o una puerta cerrada en la línea (lo rodea andando); cancela la carga si la presa se pone detrás de algo; esquiva obstáculos pequeños durante la carrera (giros de 12-60°); frena antes de una pared en vez de estamparse; se detiene `OvershootDistance` (4 m) después de fallar. **Ya no se aturde.** `StunSeconds` eliminado de `GoatDefinition`/`Goat.asset`. La animación y el sonido de choque siguen en el proyecto, sin uso por el cerebro.
- **Escalera noroeste y Subestación alta** (`PrototypeAssetBuilder.Substation.cs`): Observación → Subestación (transformadores, armarios, taquilla, nota, 2 sitios de consola, 8 de objetos) → galería de servicio → escalera → Criogenia. La puerta de abajo pide **palanca** (no se gasta), como el Despacho: la escalera no se salta ninguna cerradura. La Subestación es zona de tarjeta roja, como Observación. Actualizados planos de pared, cartel «Subestación», rondas de criatura, tejados y límites de la navegación.

Valores provisionales: `OvershootDistance`, ángulos de esquiva, distancia de frenado y la distribución de la Subestación.

### Pruebas
- Nuevas: `CreatureDoorTests` (9), `GoatBrainTests` (4 nuevas), `FindsItsWayAroundFurniture` (8 salas, una partida por sala: 0 choques, 0 s parado, cornea en 3,7-5,4 s), `TheNorthwestStairsAskForTheCrowbarLikeTheOffice`; `EveryStairCanBeClimbedAndDescended` incluye la escalera nueva.
- **EditMode 254/254. PlayMode con gráficos 192: pasan 185, fallan 3, omitidas 4.** Los tres fallos se corrigieron y se repitieron aparte (11/11):
  - `EveryNoteIsOnAWallAndCanBeRead` esperaba 12 notas (ahora 13).
  - `NavigationCoversTheLab…` no sabía que la Subestación está tras la tarjeta roja.
  - `IfYouNeverLookItGetsYou`: la ronda del Observador es sorteada con semilla fija y los puntos de ronda nuevos cambiaron el sorteo; se iba hacia el otro lado antes de fijarse. La prueba ahora emite un golpe del jugador al empezar.
- Con ventana: rendimiento 98-138 FPS a 1080p (igual que antes); capturas de las salas nuevas y de los planos revisadas a ojo.
- Incidencia: una ejecución quedó colgada en Windows al cortarla un límite de tiempo propio; hizo falta reiniciar el PC. No afectó a ningún archivo.

### Sin probar
- El Cabrío y la Subestación en una partida real a mano; segundo jugador; mando físico.

### Pendiente del plan (necesita decisión del usuario)
- Conducto 3 (Quirófano↔Observación no son contiguas), mover el conducto 1, puertas rojas nuevas (Laboratorio, Bombas, Archivo, Quirófano): cambian progresión y territorio.
- Bloqueado por decisiones: tres criaturas (D-06/D-14), llavero frente a 4 huecos, criaturas en conductos, walkie/voz (T-18), equipo táctico.

### Git
- `gemini/pruebas` sobre `7d692bf`, sin commit ni push.

## 12. Elegir criaturas y dificultad al crear partida; sustos sin cámara rota (Claude Code, 2026-12-14)

Petición del usuario: «agregar al menú de crear partida seleccionar ahí mismo la criatura que quieres o seleccionar hasta 2 y dificultad, y arregla los screamers… la cámara se mueve y se bugea con el piso».

### Sustos: causa y arreglo
- **Causa:** durante la cara el juego seguía moviendo la cámara del jugador: bajaba al suelo por el derribo, se agachaba y respondía al ratón y al arrastre. Además se dibujaba todo a menos de ~1 m, así que mirando abajo o agachado el suelo cortaba la cara.
- **Arreglo:** `PlayerMotor` no mueve, ni gira, ni agacha mientras `ThreatSense.IsScaring`; después cae al suelo con normalidad. `CreatureJumpscare` pasa la criatura a la capa 30 (sin nombre, solo durante la cara) y la cámara dibuja solo esa capa; al acabar todo vuelve.

### Crear partida
- `World/Match/MatchSetup.cs`: dificultad (Fácil / Normal / Difícil) y criaturas elegidas (vacío = al azar). Reglas: **D-06** (máximo 2; en Fácil o en solitario, una, la primera elegida) y **D-14** (Residente y Trepador nunca juntos, ni elegidos ni al azar).
- `MatchDifficultySettings` (`Data/World/MatchDifficulty.asset`), valores **provisionales**: Fácil 40 s hasta la primera criatura, velocidad ×0,9, nunca segunda; Normal 20 s, ×1,0, segunda 60 s después; Difícil 10 s, ×1,1, segunda 40 s después. Al azar: una, salvo Difícil con compañía (dos).
- `CreatureSpawner` saca una o dos criaturas, la segunda lejos de los jugadores y de la primera. `ThreatSense` y el negro de los sustos ya admiten dos criaturas.
- Menú: bajo el puerto, «Dificultad» (se cambia pulsando) y casillas «Al azar» + seis criaturas; funciona con ratón y mando.

### Contradicción a decidir
- **D-07** dice que al empezar la identidad de la criatura es desconocida. Elegirla en el menú lo contradice cuando no es «Al azar». Se ha hecho porque lo pidió el usuario; no se ha cambiado DECISIONS.md.

### Pruebas
- Nuevas: `MatchSetupTests` (7), `MatchChoiceTests` (3), `JumpscareCameraTests` (la vista no baja durante la cara, solo se dibuja la criatura, después cae).
- EditMode 261/261. PlayMode con gráficos 196: pasan 191, falla 1, omitidas 4 (necesitan ventana). El fallo (`HidingInFrontOfItDoesNotWork`) lo causó congelar al jugador: tampoco salía del escondite al ser atrapado. Corregido (la salida del escondite sigue durante el susto) y repetidas `HidingTests` + `JumpscareCameraTests`: 10/10.
- Capturas revisadas: página de crear partida con Difícil + Cabrío + Residente (Trepador desactivado) y el susto (solo la cara sobre negro).
- Observado, sin cambiar: la prueba `CaptureUiPreview1080` ya no muestra los paneles del menú (tampoco «Unirse»); `CaptureMenuAndHud` sí.

### Sin probar
- Dos criaturas con dos jugadores reales; equilibrio de las dificultades en una partida completa.

### Git
- `gemini/pruebas` sobre `7d692bf`, sin commit ni push.

## 13. Personaje femenino: la técnica (Claude Code, 2026-12-14)

Petición del usuario: versión femenina con el mismo traje, figura como la de su referencia y coleta, «que sí se diferencie».

- `CharacterFactory.BuildFemale`: mismo traje, casco, respirador y mochila; 1,70 m (×0,945), hombros y brazos más estrechos, cintura marcada, caderas más anchas, pecho discreto bajo el traje, piernas más finas y coleta rubia con goma saliendo por la nuca del casco (material nuevo `Hair`). El técnico no cambia.
- Mismo esqueleto y animaciones: `PlayerAppearance` (red, lo escribe el host a petición del propietario) activa un cuerpo u otro y llama a `CharacterAnimator.SetRestPose` con las medidas de cada uno. No cambia la cápsula, la altura de la vista ni nada del juego.
- Menú: fila «Personaje» (El técnico / La técnica) en Crear partida y en Unirse; se recuerda entre partidas (`PlayerPrefs`).
- Pruebas: `PlayerAppearanceTests` (2: cambia de cuerpo, pies en el suelo corriendo, más baja; color del jugador y oculta para sí misma) y captura `CaptureFemaleCharacter`. EditMode 261/261; PlayMode de jugador, escondites y sustos 17 pasan, 1 omitida (necesita ventana).
- Sin probar: verla desde otro equipo en una partida real a dos jugadores; el brazo en primera persona es el mismo guante para los dos.

## 14. Puerta, contorno, pisadas grabadas y lanzadardos (Claude Code, 2026-12-14)

- **Puerta Observación–Subestación:** una caja estaba en el giro de la hoja (fallo de Claude al hacer la Subestación). Movida a U(3.3, 2.75). Nueva `DoorSwingTests.NoDoorSwingsIntoAnything` abre cada puerta batiente del laboratorio y comprueba que la hoja no toca nada en todo el recorrido: antes del arreglo detectaba solo esta puerta; ahora pasa.
- **Contorno de objetos:** entero hasta 2,5 m y desaparece a 4 m (antes 8 y 12). `ItemOutline.shader` y `ItemOutline.mat`.
- **Pisadas grabadas:** cristal (3), agua (4) y latas (4) con grabaciones con licencia libre bajadas por Antigravity (`Resources/Audio/pisada_cristal_*`, `pisada_agua_*`, `lata_*`); si faltaran, suenan las sintéticas de antes. Procedencia y créditos CC-BY en `Docs/AUDIO_SOURCES.md`. El galope del Cabrío no se ha cambiado (los archivos son de caballo en bucle; faltan pezuñas sueltas y balidos).
- **Lanzadardos** (`ItemKind.DartGun`, `Item_Lanzadardos`, `DartSettings.asset`): un solo dardo; se dispara con «Usar» y se gasta acierte o no. El host traza el disparo (la dirección la manda el jugador; el origen es el del host). Criatura: quieta 10 s, sin pensar, andar ni atacar (no le llega dentro de un conducto). Jugador: 15 s sin moverse ni correr, vista lenta, velo oscuro y cuenta atrás. Valores del usuario; alcance 25 m provisional. Sonidos de disparo e impacto grabados. Está en la estantería de Seguridad (sala de inicio), fuera del reparto de la misión, para poder probarlo.
- Pruebas nuevas: `DartTests` (3), `DoorSwingTests` (1). EditMode 262/262 (el catálogo ahora tiene 9 objetos: prueba actualizada). PlayMode de inventario, objetos, planta alta, criaturas, sonidos, escondites, puertas, dardos, personajes y sustos: 57, pasan 56, 1 omitida (necesita ventana). No se ha repetido la tanda completa de PlayMode.
- Sin probar: cómo suenan las pisadas grabadas (volumen y variedad, a oído), el lanzadardos con dos jugadores reales y cómo se ve en la estantería y en la mano.

### 14.1 Lanzadardos rehecho y con mira (2026-12-14)

- Fallo del usuario: el arma se veía torcida en la mano (el modelo del suelo va tumbado y la mano no lo deshacía) y el hueco mostraba el icono genérico.
- Modelo nuevo según la referencia del usuario (`BuildDartGunMesh`): cañón largo y fino, bombona de CO2 paralela, cilindro trasero, mira de punto rojo, guardamonte y empuñadura inclinada 22°. La mano lo coge por la empuñadura.
- Apuntar: acción nueva `Aim` (clic derecho / LT o L2). `ItemDefinition` gana `canAim` y el punto de mira; `HeldItemVisuals` lleva el arma al centro y cierra la vista un 18 %; `HeldItemAim` (orden 60) coloca la mira después del balanceo de `HandRig`. Solo lo ve el propietario: los demás lo ven a la cadera.
- HUD: «Apuntar» y «Disparar» con el lanzadardos; icono propio `ProceduralUiIcons.DartGun`.
- Prueba: `PlaytestFixesTests.CaptureDartGun` (mira centrada al 1 %, cañón alineado, vuelve el campo de visión; capturas `lanzadardos_*`). PlayMode `CaptureDartGun;HeldItemTests;DartTests`: 10/10; EditMode 262/262.
- Falta: ver el icono en pantalla (no hay captura del HUD con el arma) y probarlo con dos jugadores.

---

## 15. Revisión técnica de los cambios de Claude (Antigravity, 2026-12-15)

Revisión de solo lectura sobre los bloques añadidos en las secciones 6 a 14.1 (lanzadardos, contorno, puertas, suelos ruidosos, sonidos licenciados, intro con votación, notas, subestación, taller, selector de partida, apariencia y `PreyPatterns`). **No se ejecutaron pruebas ni se editó código durante esta revisión.**

### Validado en código
- **Límites de módulos (`.asmdef`):** intactos; `World` no depende de `Inventory`/`Missions`/`UI`/`Creatures`, y ningún módulo de gameplay referencia `Creatures`/`Director`.
- **Autoridad del host (`T-03`):** el host controla disparo/consumo/alcance del lanzadardos (comprobando paredes antes que cuerpos en `PlayerInventory.cs:243-260`), votación de la intro, salida de emergencia, susto de cápsula, suelos ruidosos y spawn de criaturas.
- **Reglas de diseño (`C-03`, `C-04`, `D-06`, `D-14`):** sin Imitador ni voces falsas; `PreyPatterns` solo usa percepciones reales; `MatchSetup` limita a máximo 2 criaturas (1 en Fácil o solitario) y bloquea `Residente + Trepador`.
- **Contorno (`ItemOutline.shader`):** solo en objetos obligatorios de misión, respeta paredes/muebles (`ZTest LEqual`) y desaparece entre 2,5 m y 4 m.
- **Audio licenciado:** los 28 nombres cargados por `SoundFiles.Get(...)` existen en `Assets/_Project/Resources/Audio/` y su procedencia/licencia figura en `Docs/AUDIO_SOURCES.md`.

### Hallazgos importantes a corregir
1. **`DartSettings.asset` con `m_Script: {fileID: 0}`** (`Assets/_Project/Data/Items/DartSettings.asset:12-14`, `Darts.cs:54`): `DartSettings` está dentro de `Darts.cs` en vez de en `DartSettings.cs`. En builds compiladas de Unity el asset no deserializa su `MonoScript` y cae a valores por defecto en runtime.
2. **Jugador aturdido por dardo puede actuar o hacer trampa** (`PlayerInventory.cs:192,215,222,278`, `NetworkInteractable.cs:75-83`, `ServerMovementGuard.cs:82-107`): falta comprobar `vitals.IsDarted` para bloquear disparo, soltar objetos, recarga, interacción y movimiento en host. Además, `FireDartRpc` no impide disparar desde un escondite ni filtra `direction` con `NaN`.
3. **Criatura aturdida por dardo despierta sin limpiar estado** (`CreatureAgent.cs:138-158`): `ServerDart` no avisa al `Brain` ni limpia `forcing` ni `requestedGoal`; al despertar puede retomar un ataque/forzado en curso o quedar parada hasta ~1,2 s porque `SameAsRequested()` sigue verdadero tras `nav.ResetPath()`.
4. **`NetworkDoor.ServerSetOpen` no reinicia `movedSlowly`** (`NetworkDoor.cs:147-150`): si un jugador cerró agachado una puerta y una criatura la fuerza o cierra después, se mueve lenta y casi sin sonido.
5. **Fuga de `NativeList` en `IntroSequence`** (`IntroSequence.cs:32,56,59`): `NetworkList<ulong> voters` no llama a `Dispose()` en `OnDestroy()`, y `Elapsed`/`LocalVoted` acceden a `NetworkManager` sin comprobar `!= null`. Además, la purga de votos solo corre si cambia `connected.Count` (`L114-119`).
6. **Tres fallos en `CreatureBrain` / `PreyPatterns`**:
   - `CreatureBrain.ResetAdaptation()` (`CreatureBrain.cs:64`) reinicia `Adaptation`, pero no `Patterns`.
   - `CreatureBrain.LearnFrom` (`CreatureBrain.cs:96-109`) corre antes de `OnStrikeResolved`, registrando golpes acertados como esquivas.
   - `PreyPatterns.Gamma()` (`PreyPatterns.cs:303-307`) hace `Mathf.Log(1f - (float)random.NextDouble())`, que puede dar `0f` y producir `-Infinity`/`NaN`.
   - Al elegir `HuntTactic.Hideouts`, `GuestBrain`/`GoatBrain`/`TrackerBrain` ignoran `Adaptation.IsHideoutOnCooldown`.
7. **Estáticos sin `[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]`** con *Disable Domain Reload* (`m_EnterPlayModeOptions: 3`): `NoisyGround.Active`, `MetalCrawlway.Active` (ambos sin chequeo `!= null` al iterar), `DartBodies.Bodies`, `NetworkDoor.Spawned`, `CreatureAgent.Active` y `LabMission.Instance`/`StageChanged`.
8. **`CapsuleScare` sin `Linecast`** (`CapsuleScare.cs:55-71`): mide distancia (2,2 m) y ángulo (22°) pero no comprueba paredes entre el jugador y la cápsula.

### Detalles menores y notas frente a `Docs/DECISIONS.md`
- **El Cabrío en `MatchSetup.cs:22`:** figura como elegible, pero en `Docs/DECISIONS.md` (`K-01`) la sexta criatura sigue pendiente de registro formal. `DECISIONS.md` no se ha modificado.
- **Duración del dardo en jugador:** configurada en 15 s (`DartSettings.asset:16`) frente a los 12 s del borrador anterior (anotado por Claude como petición del usuario del 2026-12-14).
- **Audio del dardo:** `dardo_impacto.wav` (~3,17 MB) se importa como `DecompressOnLoad` y `DartShotRpc` usa `AudioSource.PlayClipAtPoint` saltándose `AudioMix`.
- **Hitbox del dardo en jugadores:** `DartBodies.Along` muestrea altura fija de pie (`0,25–1,6 m`) aunque el jugador esté agachado, derribado o escondido.

### Git
- Rama `gemini/pruebas`, listo para commit local solicitado por el usuario (sin push ni integración en `main`).

## 16. Pesadilla, conductos, criaturas más listas y aturdimiento (Claude Code, 2026-12-15)

Petición del usuario: modo Pesadilla con las seis criaturas a la máxima dificultad; que las criaturas puedan entrar en los conductos; mejorar al Rastreador, al Observador, al Trepador y al Residente; animación de aturdimiento con el lanzadardos. El Cabrío y el Huésped no se tocan (salvo para reptar y aturdirse).

- **Pesadilla** (`MatchDifficulty.Pesadilla`): salen las seis, también en solitario, una tras otra en pocos segundos (8 y 10 s), un 20 % más rápidas (`MatchDifficultySettings.DefaultNightmare`), y el Rastreador empieza en su nivel máximo (`CreatureBrain.StartAtFullStrength`). En el menú las seis casillas quedan marcadas y bloqueadas. Anotado en `DECISIONS.md` como excepción a D-06 y D-14.
- **Conductos agachados:** la navegación de las criaturas entra ahora en los conductos (altura libre 1,15 m en vez de 1,4; el interior es la zona «gatear», coste 2,5 para que no los tomen de paso). Dentro van al 55 % y reptan (`CreatureAgent.IsCrawling`, que calcula cada equipo con el mapa). El conducto A–C y el del taller dejan de ser refugio; pruebas y `PHASE2_CREATURE.md` actualizados. Hubo que regenerar el laboratorio (`Lab_01`, `Lab.asset`, `NavMesh_Lab.asset`).
- **Rastreador:** registra más muebles al perderte (al menos dos). Si te perdió junto a un conducto agachado y no estabas en los muebles, va a esperar 14 s a la otra boca (`CreatureHabitat.Crawlways`, sacado de `MetalCrawlway.Mouths`: es el edificio, no sabe si hay alguien).
- **Observador:** si lo has mirado 3,5 s seguidos o más, al apartar la vista no avanza de frente: te rodea deprisa y se planta a tu espalda (`FlankAfterSeconds`, `FlankSpeed`, `FlankDistance`).
- **Trepador:** acechando se adelanta 0,8 s a donde vas, para caer delante y no detrás. Si lo alumbran medio segundo, se escabulle 3,5 m por el techo fuera del haz y sigue acechando; si lo vuelven a alumbrar enseguida, huye como antes.
- **Residente:** un ruido fuerte (2,5 veces su umbral) hasta 9 m fuera de su zona la agranda 3 m (como mucho 8), y vuelve poco a poco con silencio. Ya no se rinde justo en el borde: te sigue 2,5 s fuera de su zona (como mucho 9 m más allá) antes de volver.
- **Aturdimiento** (`CreatureBodyPose`, en todos los equipos): el host replica inicio, fin y de dónde vino el dardo. Respingo, se viene abajo a su manera (el Cabrío de rodillas con los cuernos abajo, el Rastreador de costado con espasmos, el Huésped y el Residente doblados, el Observador inclinado y meciéndose, el Trepador cae del techo y tiembla en el suelo), respiración pesada, el dardo clavado en el tronco, y al rehacerse sacude el cuerpo y el dardo desaparece. Quejido y respiración generados con código (`make_stun_sounds.py`, `aturdido_*`), con el tono de cada criatura. La misma pieza hace la postura de reptar.
- De la revisión de Antigravity (§15) se corrigen solo los dos puntos que tocan este trabajo: al recibir el dardo la criatura suelta la puerta que forzaba y olvida su destino (punto 3, en parte: no se avisa al cerebro), y `MetalCrawlway.Active` se vacía al entrar en juego (punto 7, solo esa lista). El resto de §15 sigue pendiente.
- **Pruebas:** EditMode de partida y de las cuatro criaturas, 63/63 (nuevas: Observador ×2, Residente ×2; la de luz del Trepador cambiada a la nueva conducta). PlayMode con gráficos: conducto (las seis reptan por A–C sin atravesar el techo), navegación, taller y `DartTests` (incluida la nueva `EveryCreatureCollapsesWithTheDartStuck`), 7/7. Fotos en `BuildLogs/Captures/aturdido_*.png` y `aturdidos_todos.png`. No se ha ejecutado la tanda completa ni partidas enteras (petición del usuario).
- **Sin probar:** jugar Pesadilla, ver a las criaturas entrar en el conducto en una persecución real y si el Trepador cuelga bien de un techo de 1,25 m; la vigilancia de la boca del Rastreador no tiene prueba propia; los sonidos de aturdimiento a oído; todo con dos jugadores.

---

## 17. Arreglos de la revisión (Antigravity, 2026-12-15)

Se corrigieron los 8 hallazgos de la sección 15 conservando todo el trabajo previo sin commit de Claude (§16), sin tocar escenas, prefabs, sonidos, paquetes ni `Docs/DECISIONS.md`.

### Arreglos aplicados (punto por punto)
1. **`DartSettings` en su propio archivo y asset reparado:**
   - Creado `Assets/_Project/Code/World/Interaction/DartSettings.cs` (+ `.meta` con GUID `8a4f2c91b7e34d059f12c6a8e3b7d401`, con `ResetDefaults` en `SubsystemRegistration`).
   - Retirado `DartSettings` de `Assets/_Project/Code/World/Interaction/Darts.cs`.
   - Actualizado `Assets/_Project/Data/Items/DartSettings.asset:12-14` (`m_Script: {fileID: 11500000, guid: 8a4f2c91b7e34d059f12c6a8e3b7d401, type: 3}`), conservando `CreatureSeconds: 10`, `PlayerSeconds: 15` y `Range: 25`.
2. **Jugador aturdido (`IsDarted`) bloqueado en el host y validación de `FireDartRpc`:**
   - `Assets/_Project/Code/World/Vitals/IVitals.cs:12-13`: añadido `bool IsDarted => false;` (implementado ya por `PlayerVitals`).
   - `Assets/_Project/Code/Inventory/Network/PlayerInventory.cs:112-120, 199-247, 286-291, 316-341`: añadido `IsIncapacitated` (`IsDowned || IsDarted`) y `IsFinite(Vector3)` en `DropRpc`, `UseSlotRpc`, `FireDartRpc`, `UseBatteryRpc`, `ServerFireDart`, `ServerUseSlot` y `ServerUseBattery`. `FireDartRpc`/`ServerFireDart` además rechazan disparar desde dentro de un escondite (`HidingSpot.Of(OwnerClientId) != null`) o con `direction` con `NaN`/infinito.
   - `Assets/_Project/Code/World/Interaction/NetworkInteractable.cs:80`: bloquea interacción cuando `vitals.IsDowned || vitals.IsDarted`.
   - `Assets/_Project/Code/Players/Network/ServerMovementGuard.cs:15, 25-29, 87`: fija `maxSpeed = 0f` mientras `vitals.IsDarted` para que el host corrija movimiento ilegal de un cliente aturdido.
3. **Aviso al cerebro al aturdir una criatura (`OnStunned`):**
   - `Assets/_Project/Code/Creatures/Core/Model/CreatureBrain.cs:78-89`: añadido `public virtual void OnStunned()` que limpia `striking`, `hasPendingDodge`, `Rush`, `Facing`, `Speed`, `Unmasked`, descarta acciones pendientes y saca `Attack`/`Pounce` a `CreatureState.Recover`.
   - Sobrescrito para limpiar banderas internas en `GoatBrain.cs:307-313`, `TrackerBrain.cs:268-274`, `ClimberBrain.cs:189-195` y `ResidentBrain.cs:179-185`.
   - Llamado desde `Assets/_Project/Code/Creatures/Core/Runtime/CreatureAgent.cs:172` en `ServerDart`.
4. **`NetworkDoor.ServerSetOpen` reinicia `movedSlowly`:**
   - `Assets/_Project/Code/World/Interaction/NetworkDoor.cs:149-154`: `movedSlowly.Value = false;` antes de `isOpen.Value = open;`.
5. **`IntroSequence` (fuga nativa, nulos y purga de votos):**
   - `Assets/_Project/Code/World/Intro/IntroSequence.cs:56, 59`: comprobación `NetworkManager != null` en `Elapsed` y `LocalVoted`.
   - `IntroSequence.cs:77-81`: `OnDestroy()` llama `voters.Dispose()`.
   - `IntroSequence.cs:116-127`: purga de votos de desconectados ejecutada en cada tick con votantes activos aunque `connected.Count` no haya cambiado.
6. **`CreatureBrain` y `PreyPatterns`:**
   - `PreyPatterns.cs:92-112`: añadido `Reset()` y llamado desde `CreatureBrain.ResetAdaptation()` (`CreatureBrain.cs:67-75`).
   - `CreatureBrain.cs:113-138, 150-161`: `LearnFrom` difiere el registro de esquiva cuando hay un `CreatureAction.Strike` pendiente y `OnStrikeResolved(bool hit)` (que delega en `protected abstract void HandleStrikeResolved(bool hit)` en los 6 cerebros) solo registra la esquiva si `!hit`.
   - `PreyPatterns.cs:320-338`: `Gamma(float shape, Func<double> nextDouble)` acota `1.0 - u` lejos de 0 (`>= 1e-12`) en doble precisión para evitar `Log(0)`/`NaN`.
   - `GuestBrain.cs:370`, `GoatBrain.cs:435` y `TrackerBrain.cs:149-155`: al elegir `HuntTactic.Hideouts`, respetan `Adaptation.IsHideoutOnCooldown(where)`.
7. **Estáticos sin recarga de dominio y chequeos `!= null`:**
   - `Darts.cs:22-37` (`DartBodies.Bodies`), `NoisyGround.cs:20-41` (`NoisyGround.Active`), `NetworkDoor.cs:40-41, 73` (`NetworkDoor.Spawned`), `CreatureAgent.cs:28-33, 425, 488, 550` (`CreatureAgent.Active` y bucles de `NetworkDoor.All`) y `LabMission.cs:62-67` (`Instance` y `StageChanged`).
8. **`CapsuleScare` con línea de visión:**
   - `Assets/_Project/Code/World/Ambience/CapsuleScare.cs:63, 73-81`: añadido `HasLineOfSight` con `Physics.Linecast` (hasta 0,55 m antes del centro de la figura para que el cristal de la propia cápsula no bloquee, pero cualquier pared intermedia sí).

### Pruebas añadidas y resultados reales
- **EditMode** (`powershell -ExecutionPolicy Bypass -File Tools/run-editmode-tests.ps1 -Filter "PreyPatternsTests|PrefabMeshTests|SkipVoteTests"`):
  - **Resultado real:** `Passed | total 37 | pasan 37 | fallan 0 | omitidos 0`.
  - Nuevas: `PrefabMeshTests.DartSettingsAssetLoadsWithValidScript`, `PreyPatternsTests.GammaHandlesExtremeRandomValuesWithoutNaN`, `ResetAdaptationAlsoResetsPatterns`, `LandedStrikeDoesNotRegisterAsDodge`, `OnStunnedExitsAttackAndPounceToSafeRecover`, `HideoutTacticRespectsAdaptationCooldown`.
- **PlayMode** (`powershell -ExecutionPolicy Bypass -File Tools/run-editmode-tests.ps1 -Platform PlayMode -Filter "DartTests|DoorSwingTests|IntroTests|HazardTests"`):
  - **Resultado real:** `Skipped:Ignored | total 17 | pasan 15 | fallan 0 | omitidos 2` (las 2 omitidas son pruebas de captura que requieren `-Graphics`).
  - Nuevas: `DartTests.DartedPlayerCannotShootInteractOrCheatMove`, `DartTests.FireDartRejectsNaNAndHiding`, `DoorSwingTests.ServerSetOpenClearsSlowMovement`, `HazardTests.CapsuleScareDoesNotTriggerThroughWall`.

### Pendiente / preguntas
- **Sin probar:** comportamiento en red con dos procesos reales (cliente aturdido intentando moverse/disparar/interactuar, y purga de voto en reconexión simultánea); solo se verificó en host local en PlayMode.
- **No tocado por quedar fuera del alcance:** detalles menores de §15 (hitbox fija de pie en `DartBodies.Along`, importación `DecompressOnLoad` de `dardo_impacto.wav` y `AudioSource.PlayClipAtPoint` en `DartShotRpc`).

### Archivos tocados por Antigravity en esta sección
- Nuevos: `Assets/_Project/Code/World/Interaction/DartSettings.cs`, `Assets/_Project/Code/World/Interaction/DartSettings.cs.meta`.
- Modificados (código/datos): `Assets/_Project/Code/World/Interaction/Darts.cs`, `Assets/_Project/Data/Items/DartSettings.asset`, `Assets/_Project/Code/World/Vitals/IVitals.cs`, `Assets/_Project/Code/Inventory/Network/PlayerInventory.cs`, `Assets/_Project/Code/World/Interaction/NetworkInteractable.cs`, `Assets/_Project/Code/Players/Network/ServerMovementGuard.cs`, `Assets/_Project/Code/World/Interaction/NetworkDoor.cs`, `Assets/_Project/Code/World/Intro/IntroSequence.cs`, `Assets/_Project/Code/World/Stimuli/NoisyGround.cs`, `Assets/_Project/Code/Missions/Network/LabMission.cs`, `Assets/_Project/Code/World/Ambience/CapsuleScare.cs`, `Assets/_Project/Code/Creatures/Core/Runtime/CreatureAgent.cs`, `Assets/_Project/Code/Creatures/Core/Model/CreatureBrain.cs`, `Assets/_Project/Code/Creatures/Core/Model/PreyPatterns.cs`, `Assets/_Project/Code/Creatures/Goat/GoatBrain.cs`, `Assets/_Project/Code/Creatures/Guest/GuestBrain.cs`, `Assets/_Project/Code/Creatures/Tracker/TrackerBrain.cs`, `Assets/_Project/Code/Creatures/Climber/ClimberBrain.cs`, `Assets/_Project/Code/Creatures/Observer/ObserverBrain.cs`, `Assets/_Project/Code/Creatures/Resident/ResidentBrain.cs`.
- Modificados (pruebas e informe): `Assets/_Project/Code/Tests/EditMode/PrefabMeshTests.cs`, `Assets/_Project/Code/Tests/EditMode/Creatures/PreyPatternsTests.cs`, `Assets/_Project/Code/Tests/PlayMode/DartTests.cs`, `Assets/_Project/Code/Tests/PlayMode/DoorSwingTests.cs`, `Assets/_Project/Code/Tests/PlayMode/HazardTests.cs`, `Docs/handoff/REPORT_ANTIGRAVITY_007.md`.
- Git: `gemini/pruebas`, sin commit ni push; trabajo previo de Claude intacto; materiales en `Assets/_Project/Art/Materials/Lab/` limpios.

### 17.1 Revisión de Claude (2026-12-15)

- Revisado en el código punto por punto; el trabajo de la sección 16 sigue intacto.
- Comprobado: `DartSettings.asset` apunta al GUID de `DartSettings.cs.meta` con los mismos valores; `NetworkList.Dispose` de NGO 2.13 comprueba `IsCreated`, así que llamarlo en `IntroSequence.OnDestroy` no falla aunque NGO también lo libere.
- Pruebas repetidas por Claude: EditMode (`PreyPatternsTests|PrefabMeshTests|SkipVoteTests|BrainTests|CreatureAdaptationTests|MatchSetupTests`) 119/119; PlayMode con gráficos (`DartTests|DoorSwingTests|IntroTests|HazardTests` y el conducto) 17/18, 1 omitida (`CaptureIntroAndNote`, necesita el editor con ventana).
- Notas, sin cambiar nada: al despertar del dardo la criatura sigue en `Recover` el tiempo normal de recuperación, porque el cerebro no avanza mientras duerme; el guardián de movimiento deja 0,35 m de margen a un jugador dormido (solo comprueba lo horizontal).

---

## 19. Gateo en los conductos (Antigravity, 2026-12-15)

Se sustituyó el giro global de 78° de `CreatureBodyPose` por una animación de gateo propia en el animador de cada criatura, leyendo `CreatureBodyPose.Amount` (0 a 1 en 0,35 s, calculado localmente desde `agent.IsCrawling` sin tráfico de red). No se tocaron escenas, prefabs, sonidos, cerebros ni navegación.

### Cambios por archivo
- **`CreatureBodyPose.cs`** (`Assets/_Project/Code/Creatures/Core/Runtime/CreatureBodyPose.cs:20-23, 86-102, 114-182`): eliminados el giro y la bajada de reptar; `Update()` actualiza `crawl` (`Amount`) antes de los animadores (orden 100) y `LateUpdate()` conserva intacto todo el aturdimiento (`stun`, dardo clavado, sonidos) mientras sigue midiendo `LastHeight` sobre los huesos reales.
- **Trepador — `ClimberBody.cs`** (`Assets/_Project/Code/Creatures/Climber/ClimberBody.cs:49-59, 77-80, 89-95`): añadido `CanHang(state)` que devuelve `false` mientras `agent.IsCrawling`, evitando que se cuelgue del techo dentro del conducto.
- **Trepador — `ClimberAnimator.cs`** (`Assets/_Project/Code/Creatures/Climber/ClimberAnimator.cs:13-25, 76-87, 98-105, 146-175`): baja el tronco pegado al suelo (`CrawlDrop = 0,34`), abre ligeramente las patas dentro del ancho del conducto, baja codos y rodillas mediante polos IK y mantiene su propio paso a tirones.
- **Rastreador — `TrackerAnimator.cs`** (`Assets/_Project/Code/Creatures/Tracker/TrackerAnimator.cs:24-38, 106-125, 152-186, 208-235`): agazapado sobre sus cuatro patas (`CrawlCrouch = 0,36`), sin erguirse ni saltar, cuello bajo mirando al frente, patas más flexionadas y manos/pies en el suelo.
- **Huésped — `GuestAnimator.cs`** (`Assets/_Project/Code/Creatures/Guest/GuestAnimator.cs:22-35, 81-98, 117-205`): mezcla suave a postura a cuatro patas (`CrawlHipsY = 0,46`, espalda horizontal `82°–84°`, cuello adelantado `68°/46°`, cabeza al frente `6°`), manos alternas en el suelo en diagonal con rodillas y pies apoyados detrás.
- **Observador — `ObserverAnimator.cs`** (`Assets/_Project/Code/Creatures/Observer/ObserverAnimator.cs:24-39, 102-116, 124-213`): a cuatro patas (`CrawlHipsY = 0,48`, espalda horizontal `84°–85°`, cuello `62°`, cabeza `8°`), manos y rodillas en el suelo con paso alterno según velocidad, respetando `Frozen`, `OpenFace` y movimiento de ojos.
- **Residente — `ResidentAnimator.cs`** (`Assets/_Project/Code/Creatures/Resident/ResidentAnimator.cs:13-28, 82-95, 100-220`): a cuatro patas (`CrawlHipsY = 0,44`, espalda `76°–80°`, cabeza al frente `8°`), puño grande y brazo consumido apoyados alternamente en el suelo con polos hacia atrás para no tocar las paredes, rodillas y pies detrás.
- **Cabrío — `GoatAnimator.cs`** (`Assets/_Project/Code/Creatures/Goat/GoatAnimator.cs:13-29, 88-115, 118-241`): sobre manos y patas dobladas (`CrawlHipsY = 0,48`, espalda `78°–82°`, cuello `56°`, cabeza `20°` para llevar ambos cuernos bajo el techo), paso alterno con manos en el suelo y cañas de pezuñas horizontales atrás.
- **Prueba ampliada — `CreatureTests.cs`** (`Assets/_Project/Code/Tests/PlayMode/CreatureTests.cs:79-90`): conservadas las capturas de Claude y añadidas tres aserciones por criatura dentro del conducto A–C: hueso más alto `< 1,1 m`, algún hueso de manos/pies en el suelo (`< 0,12 m`) y ningún hueso fuera de las paredes (`|x + 4| < 0,72 m`).

### Resultados reales de las pruebas
- **PlayMode `-Graphics` (`ItCrawlsThroughTheDuctAfterSomeone`):** `Passed | total 1 | pasan 1 | fallan 0 | omitidos 0`.
- **PlayMode `-Graphics` (`EveryCreatureCollapsesWithTheDartStuck|ADartStopsTheCreatureForTenSeconds`):** `Passed | total 2 | pasan 2 | fallan 0 | omitidos 0`.
- **EditMode (`BrainTests`):** `Passed | total 65 | pasan 65 | fallan 0 | omitidos 0`.

### Revisión visual de las fotos nuevas (`BuildLogs/Captures/conducto_<criatura>_frente/lado.png`)
- **Rastreador:** agazapado sobre las cuatro patas con manos y pies firmes en la chapa del suelo, boca abierta mirando al frente y lomo con púas bien por debajo del techo.
- **Huésped:** a cuatro patas con manos y rodillas apoyadas en el suelo, espalda horizontal, bata cayendo sobre las piernas y cabeza adelantada mirando al frente con holgura clara bajo el techo.
- **Observador:** a cuatro patas con brazos largos y rodillas apoyadas en el suelo, espalda horizontal y cabeza llena de ojos mirando al frente sin acercarse al techo ni a las paredes.
- **Trepador:** en el suelo (ya no colgado del techo ni girado de lado), pegado a la chapa con las cuatro extremidades abiertas en araña, manos apoyadas y rodillas dentro del ancho y altura del conducto.
- **Residente:** apoyado en su puño grande y en el brazo consumido sobre el suelo, rodillas y piernas detrás, joroba con tuberías/rejilla bien por debajo del techo y rostro mirando al frente.
- **Cabrío:** manos ensangrentadas apoyadas en el suelo, patas de cabra dobladas atrás y cabeza mirando al frente con ambos cuernos (entero y roto) claramente por debajo del techo.

### Pendiente de probar jugando
- Transición visual en movimiento real al entrar y salir de los dos conductos (A–C y Taller–Bombas), verificando que la mezcla de 0,35 s y el ciclo alterno de paso se ven fluidos al perseguir a un jugador.
- Verificación visual en cliente remoto (segunda instancia en red) al seguir una criatura por el conducto.
- Revisar en juego si el Residente con la espalda jorobada o el Cabrío en curva de entrada rozan visualmente el marco al girar.

### Git
- Rama `gemini/pruebas`, sin commit ni push. Los tres materiales de ojos ensuciados por Unity (`CreatureEye.mat`, `GuestEye.mat`, `ObserverEye.mat`) se restauraron a `HEAD` con `git show`.

---

## 20. Agarrar dentro del conducto (Antigravity, 2026-12-15)

### Causa raíz confirmada
- En los prefabs, `senseOrigin` («Senses») se crea a altura de ojos de pie:
  - **Huésped:** `y = 1,72 m` (`PrototypeAssetBuilder.Guest.cs:47, 62`)
  - **Observador:** `y = 1,80 m` (`PrototypeAssetBuilder.Guest.cs:47, 91`)
  - **Residente:** `y = 1,60 m` (`PrototypeAssetBuilder.Resident.cs:28`)
  - **Cabrío:** `y = 1,80 m` (`PrototypeAssetBuilder.Goat.cs:27`)
  - **Rastreador:** `y = 1,15 m` (`PrototypeAssetBuilder.Creature.cs:64`) — única por debajo del techo del conducto (`1,25 m` por dentro, losa en `y ≈ 1,31 m`).
  - **Trepador:** `y = 0,72 m` colgado de `ClimberBody.lift` (`PrototypeAssetBuilder.Climber.cs:36-37`); mientras `lift` seguía alto o bajando al entrar, `senseOrigin` podía quedar por encima del techo.
- Al ser `head.position.y > 1,25 m`, los rayos de `CreatureSenses.CanSee` (`CreatureSenses.cs:132-133`) y `Obstacles` (`CreatureSenses.cs:235-249`) salían por encima de la losa del conducto y tropezaban con el techo: la criatura no recibía `SeesPrey`, no iniciaba ataque y, si llegaba a `CreatureAgent.ResolveStrike` (`CreatureAgent.cs:589-599`), fallaba la comprobación `senses.CanSee(prey)`.
- Comprobado también que `IsLaneBlocked`, `Mathf.Abs(to.y) < 1.5f` y `StrikeReach` no impedían el ataque dentro del conducto ni había que tocar prefabs ni cerebros.

### Qué cambié
- **`Assets/_Project/Code/Creatures/Core/Runtime/CreatureAgent.cs` (`L18-20`, `L50-51`, `L110`, `L131-132`, `L219`, `L252-279`):**
  - Guardada la posición local original de `senseOrigin` en `Awake()` (`restSenseLocalPos`).
  - Añadido `UpdateSenseHeight(float dt)` solo en el host (antes de `senses.IsObserved` y `senses.Sense`): mezcla suavemente `senseCrawl` (0 a 1 en `CrawlSenseBlend = 0,35 s`, igual que el gateo; inicializado a `1` en `OnNetworkSpawn` si ya nace dentro de un conducto) para bajar `senseOrigin` a como mucho `CrawlSenseHeight = 0,85 m` sobre los pies mientras `IsCrawling && !inDuct.Value`, y devolverlo a su altura original al salir.
  - Para el Trepador (`senseOrigin.parent != transform`, colgado de `ClimberBody.lift`), conserva su posición local relativa y solo limita su altura mundial a `transform.position.y + 0,85 m` durante la entrada si `lift` aún está bajando.
  - **Impacto en clientes:** ninguno; verificado que `senseOrigin` («Senses») es un `Transform` vacío sin renderers ni audio usado únicamente por `CreatureSenses` en el servidor (`CreatureAgent.cs:133`).
  - Se conserva íntegra la comprobación `senses.CanSee(prey)` en `ResolveStrike()` sin dar información que no perciben.
- **`Assets/_Project/Code/Tests/PlayMode/CreatureTests.cs` (`L129-156`):**
  - Añadida la prueba parametrizada `EveryCreatureCanSeeAndStrikeInTheDuct` para las 6 criaturas (`rastreador`, `huesped`, `observador`, `trepador`, `residente`, `cabrio`): coloca al jugador agachado dentro del conducto A–C (`x = -4, z = -9,5`) y a la criatura detrás (`z = -12,0`), verificando `IsCrawling`, `LastPercepts.SeesPrey` y que su golpe derriba al jugador (`Vitals.IsDowned`).

### Resultados reales de las pruebas
- **PlayMode `-Graphics` (`ItCrawlsThroughTheDuctAfterSomeone|EveryCreatureCanSeeAndStrikeInTheDuct|CreatureTests|DartTests`):** `Passed | total 21 | pasan 21 | fallan 0 | omitidos 0` (las 6 criaturas ven y derriban dentro del conducto).
- **EditMode (`BrainTests|SenseRulesTests`):** `Passed | total 69 | pasan 69 | fallan 0 | omitidos 0`.

### Qué falta probar jugando
- Persecución continua entrando desde fuera hacia dentro en ambos conductos (A–C y Taller–Bombas) para comprobar que la bajada de `0,35 s` de los sentidos encaja sin cortes de visión al cruzar el dintel.
- Verificar en partida real cómo se siente esquivar o frenar con linterna al Observador y al Trepador dentro del conducto, y probarlo con un segundo jugador en red.

### Git
- Rama `gemini/pruebas`, sin commit ni push. Conservado el trabajo de la sección 19; restaurados los 3 materiales de ojos (`CreatureEye.mat`, `GuestEye.mat`, `ObserverEye.mat`) con `git show HEAD:<ruta>`.

---

## 21. Documentos de criaturas y propuesta de cinemática (Antigravity, 2026-12-15)

### A) Documentos de criaturas añadidos al laboratorio
Añadidos 6 documentos en `Assets/_Project/Code/DebugTools/Editor/Art/PrototypeAssetBuilder.Notes.cs:40-53` usando el sistema `ReadableNote` existente y regenerando `Lab_01.unity` únicamente mediante `PrototypeAssetBuilder.BuildLabOnly`. Cada documento está en una sala distinta que no tenía nota previa (nunca se ven dos notas a la vez), sin revelar qué criatura tocó en la partida (`D-07`), sin menciones al Imitador ni voces falsas (`C-03`, `C-06`) y solo con pistas reales verificadas en los `*Brain.cs` y `*Definition.cs`.

1. **`Nota_Criatura_Rastreador`** — **Sala de Bombas (Zona I, planta baja)** · pared oeste `V(16.16, 1.5, -5.2)`, normal `+X`
   - **Título:** *Expediente 01 · El Rastreador*
   - **Texto:**
     > Va a cuatro patas y caza por oído y olfato. Oye una carrera desde la otra sala y sigue tu rastro reciente por el suelo.
     >
     > Cruza un charco de agua para cortar la pista y muévete agachado. Si te metes en un conducto agachado, se agacha para seguirte o te espera en la otra boca.
     >
     > No entres en un escondite a su vista ni con la linterna encendida.

2. **`Nota_Criatura_Huesped`** — **Vestuarios (Zona H, planta baja)** · pared norte `V(-11.4, 1.5, -15.16)`, normal `-Z`
   - **Título:** *Nota de vigilancia · El Huésped*
   - **Texto:**
     > Alto, con bata blanca. Se asoma en silencio por esquinas y marcos antes de lanzarse.
     >
     > Si siempre huyes por el mismo pasillo o das vueltas al mismo mueble, aprende tu ruta e intenta cortarte el paso. Cambia de dirección para despistarlo.
     >
     > Abre los escondites donde te vea entrar o donde note luz, y entra a cuatro patas en los conductos agachados.

3. **`Nota_Criatura_Observador`** — **Recepción (Planta alta)** · pared este `U(19.84, 1.5, -22.4)`, normal `-X`
   - **Título:** *Hoja de observación · El Observador*
   - **Texto:**
     > Mientras alguien lo mira se queda quieto como una estatua. En cuanto apartas la vista, se acerca.
     >
     > Alúmbralo de cerca con la linterna para quemarlo y obligarlo a huir. Si lo vigilas a oscuras demasiado rato apaga las lámparas cercanas, y si aguantas la mirada mucho tiempo te rodea por la espalda al girarte.
     >
     > También gatea por los conductos agachados.

4. **`Nota_Criatura_Trepador`** — **Nido / Sala infectada (Planta alta)** · pared este `U(29.84, 1.5, -11.4)`, normal `-X`
   - **Título:** *Parte de seguridad · El Trepador*
   - **Texto:**
     > Camina pegado al techo y se adelanta para caer justo delante de ti. Si oyes pasos arriba o cae polvo, mira al techo y apártate.
     >
     > La luz directa de la linterna lo obliga a esquivar; si insistes, lo espantas. No te confíes en los conductos agachados: dentro baja al suelo y repta detrás de ti.

5. **`Nota_Criatura_Residente`** — **Sala del Generador (Zona E, planta baja)** · pared oeste `V(2.16, 1.5, 1.5)`, normal `+X`
   - **Título:** *Registro técnico · El Residente*
   - **Texto:**
     > Jorobado, con un brazo enorme. Toma una zona del edificio como suya: mientras falta la energía su territorio crece, y al volver la luz se encoge.
     >
     > Dentro oye hasta los pasos, cierra puertas cercanas y golpea lento pero brutal. Aunque te sigue unos metros fuera e incluso entra en conductos, si te alejas de su zona acaba rindiéndose y vuelve.

6. **`Nota_Criatura_Cabrio`** — **Contención (Zona F, planta baja)** · pared este `V(5.84, 1.5, 22.4)`, normal `-X`
   - **Título:** *Hoja de contención · El Cabrío*
   - **Texto:**
     > Antes de embestir rasca el suelo y se agacha. Corre en línea recta y no gira en seco: apártate a un lado o pon un mueble entre los dos para que frene y falle.
     >
     > Lo atrae el olor a sangre cuando alguien cae herido. Si te ve esconderte irá directo a sacarte, y también se mete a cuatro patas en los conductos.

#### Pruebas ampliadas y resultados reales
- Ampliado `Assets/_Project/Code/Tests/PlayMode/NotesAndWorkshopTests.cs:35-64` (`EveryNoteIsOnAWallAndCanBeRead`): comprueba las 19 notas totales, la presencia de las 6 `Nota_Criatura_*`, que el frente no choca con paredes ni muebles (`CheckSphere`), que ninguna tapa escondites (`>= 0,85 m`) ni puertas (`>= 1,0 m`), y que todas se alcanzan, apuntan y leen.
- **PlayMode `-Graphics` (`NotesAndWorkshopTests|NavigationCoversTheLabAndRespectsLockedDoorsAndTheDuct`):** `Passed | total 6 | pasan 6 | fallan 0 | omitidos 0`.

---

### B) Propuesta para mejorar la cinemática de inicio (SOLO PROPUESTA, sin implementar)

**Estado actual comprobado:** `IntroSequence.cs` dura 17 s (`1 s` + `3 × 4 s` + `4 s`), `IntroHud.cs` pinta una pantalla negra fija tapando por completo la cámara en primera persona y solo suena un golpe lejano (`ProceduralSounds.DistantClang`) al empezar. La votación unánime (`SkipVote.cs`, `Enter` / `B` / `○`) es autoritativa del host y funciona bien.

Mejoras propuestas, ordenadas por importancia:

1. **Planos reales del laboratorio en lugar de pantalla negra fija**
   - **Qué cambia:** sustituir el fondo negro opaco de `IntroHud` por 3 planos lentos y oscuros del laboratorio (p. ej. pasillo de Seguridad con luz de emergencia, cápsulas de Criogenia y la esclusa/compuerta de acceso) dirigidos localmente desde `IntroSequence.Elapsed` con un velo oscuro suave para que el texto siga siendo legible. Nunca muestra criaturas (`D-07`) ni los objetos sorteados de esa semilla.
   - **Archivos:** nuevo componente local `Assets/_Project/Code/World/Intro/IntroCamera.cs` (o en `Players` controlando la cámara local), `Assets/_Project/Code/UI/Prototype/IntroHud.cs` (bajar opacidad del velo), `Assets/_Project/Code/DebugTools/Editor/Art/PrototypeAssetBuilder.Lab.cs` (solo si se serializan los puntos de plano).
   - **Dificultad:** media.
   - **Riesgo:** medio (cuidar que al terminar u omitir la cámara vuelva al instante a `PlayerCameraRig`, sin interferir con `IntroTests` ni con `AudioListener`).

2. **Capa sonora por compases (tensión progresiva y compuerta)**
   - **Qué cambia:** reemplazar el único `DistantClang` inicial por 3–4 marcas sonoras ligadas a `Elapsed`: zumbido grave de energía cayendo al inicio, golpe metálico lejano en la segunda frase, pitido de autorización y sonido de compuerta abriéndose al mostrar «Primer objetivo».
   - **Archivos:** `Assets/_Project/Code/World/Intro/IntroSequence.cs`, `Assets/_Project/Code/World/Interaction/ProceduralSounds.cs` (o clips ya existentes en `Resources/Audio/`).
   - **Dificultad:** baja.
   - **Riesgo:** bajo (solo audio local en cada cliente sincronizado por `Elapsed`).

3. **Ritmo más ágil (10–12 s en vez de 17 s) y textos más secos**
   - **Qué cambia:** acortar `secondsPerLine` (`2,6–3,0 s`) y `objectiveSeconds` (`3,0 s`) y reescribir las 3 líneas con estilo de registro de incidente (código de instalación, días sin respuesta, corte de energía), manteniendo la misma estructura de `lines` y `objective`.
   - **Archivos:** `Assets/_Project/Code/World/Intro/IntroSequence.cs`, `Assets/_Project/Code/UI/Prototype/IntroHud.cs`, `Assets/_Project/Code/Tests/PlayMode/IntroTests.cs` (si alguna espera asume 17 s).
   - **Dificultad:** baja.
   - **Riesgo:** bajo.

4. **Transición física hacia la esclusa con apertura sincronizada de la compuerta**
   - **Qué cambia:** en los últimos 2 s, la cámara se alinea con la vista en primera persona mirando hacia la compuerta mientras esta empieza a abrirse, y si el grupo omite por unanimidad se hace un fundido rápido de `0,6 s` directo al control para evitar cortes bruscos.
   - **Archivos:** `Assets/_Project/Code/Missions/Network/LabMission.cs`, `Assets/_Project/Code/World/Intro/IntroSequence.cs`, `Assets/_Project/Code/UI/Prototype/IntroHud.cs`.
   - **Dificultad:** media.
   - **Riesgo:** bajo-medio (confirmar en `CreatureSpawner.cs:82` que el temporizador de criaturas sigue empezando al acabar la intro).

5. **Feedback claro en la votación para omitir**
   - **Qué cambia:** añadir un clic suave al votar/cancelar, un pulso ámbar en el segmento del jugador local en `IntroHud.DrawVote` y el texto «Omitiendo…» al completarse los votos.
   - **Archivos:** `Assets/_Project/Code/UI/Prototype/IntroHud.cs`, `Assets/_Project/Code/World/Intro/IntroSequence.cs`.
   - **Dificultad:** baja.
   - **Riesgo:** muy bajo.

### Git
- Rama `gemini/pruebas`, sin commit ni push. Conservados los cambios de §19 y §20; todos los materiales de `Assets/_Project/Art/Materials/Lab/` ensuciados por `BuildLabOnly` y PlayMode restaurados a `HEAD` con `git show HEAD:<ruta>`.

---

## 22. Cinemática de inicio y mapa en grande (Antigravity, 2026-12-15)

Se implementaron las 5 mejoras aprobadas de la cinemática de inicio (§21 B) y la mejora 6 (ver los 4 planos de pared en grande), conservando la autoridad del host, la votación unánime, la compatibilidad con 1 o varios jugadores (incluidos jugadores que entran tarde) y sin tocar criaturas, navegación, escondites ni chat de voz.

### Qué cambié por mejora
1. **Ritmo y textos (mejora 3)** — `Assets/_Project/Code/World/Intro/IntroSequence.cs`:
   - Duración total reducida de 17 s a **11,2 s** (`firstLineAt = 0,6 s`, `secondsPerLine = 2,7 s`, `objectiveSeconds = 2,5 s`).
   - Textos nuevos (registro de incidente):
     1. *«INSTALACIÓN SUBTERRÁNEA 04 · ONCE DÍAS SIN CONTACTO.»* (`0,6–3,3 s`)
     2. *«ENERGÍA CORTADA DESDE DENTRO. ACCESOS BLOQUEADOS. SIN SEÑAL DEL PERSONAL.»* (`3,3–6,0 s`)
     3. *«ÚNICA SALIDA: EL ASCENSOR DEL SECTOR NORTE. REQUIERE ENERGÍA.»* (`6,0–8,7 s`)
     - **Primer objetivo** (`8,7–11,2 s`): *«Encuentra la tarjeta roja de seguridad»*.
2. **Sonido por compases (mejora 2)** — `Assets/_Project/Code/World/Interaction/ProceduralSounds.cs` (`PowerDown`) y `Assets/_Project/Code/World/Intro/IntroSequence.cs` (`SoundCueTimes`, `UpdateSoundCues`, `SyncLateJoinCues`):
   - `audioSource.spatialBlend = 0f`, pasando por `AudioMix` (`AudioListener.volume`).
   - 4 marcas sincronizadas con `IntroSequence.Elapsed` (con omisión de marcas pasadas si alguien entra tarde):
     - `0,10 s` — `ProceduralSounds.PowerDown` (vol `0,55`, zumbido grave de energía cayendo).
     - `3,30 s` — `ProceduralSounds.DistantClang` (vol `0,65`, golpe lejano al entrar la frase 2).
     - `8,60 s` — `ProceduralSounds.ConsoleBeep` (vol `0,55`, pitido de autorización).
     - `9,30 s` — `ProceduralSounds.DoorSlide` (vol `0,75`, apertura hidráulica de la compuerta).
3. **Planos reales del laboratorio (mejora 1)** — nuevo `Assets/_Project/Code/World/Intro/IntroCamera.cs` (+ `.meta`) y `Assets/_Project/Code/UI/Prototype/IntroHud.cs`:
   - Cámara local dedicada (`depth = 10`, sin `AudioListener`, sin desactivar `PlayerCameraRig`), guiada por `IntroSequence.Elapsed` con 3 travellings oscuros sin criaturas ni objetos sorteados:
     - **Plano 1 (`0,0–4,0 s`):** Seguridad / acceso al pasillo central con luz roja de emergencia.
     - **Plano 2 (`4,0–7,8 s`):** Criogenia con las tres cápsulas iluminadas en azul (incluida la cápsula rota).
     - **Plano 3 (`7,8–11,2 s`):** Esclusa mirando a la compuerta `Puerta_Acceso`.
   - `IntroHud` dibuja un velo oscuro suave (`0,38`) sobre los planos, una banda inferior más oscura detrás del texto y breves cortes a negro (`0,35 s`) entre planos.
4. **Transición a la esclusa (mejora 4)** — `IntroCamera.cs`, `IntroSequence.cs` (`WasSkipped`) e `IntroHud.cs`:
   - En los últimos **2,0 s** (`9,2–11,2 s`), `IntroCamera` enlaza suavemente posición, rotación y FOV hacia la cámara en primera persona del jugador local.
   - Si el grupo omite por unanimidad, `skipped.Value = true` dispara un fundido rápido de `0,6 s` directo al control. No se alteró `LabMission.cs`.
5. **Votación para saltar más clara (mejora 5)** — `IntroSequence.cs` e `IntroHud.cs`:
   - Clic suave (`ProceduralSounds.Click`) al votar o cancelar; pulso ámbar en el segmento del jugador local; texto *«Omitiendo…»* al completarse los votos. Mantiene votación unánime del host (`Enter` / `B` / `○`).
6. **Ver el mapa en grande (mejora 6)** — `Assets/_Project/Code/World/Lore/ReadableNote.cs`, `Assets/_Project/Code/UI/Prototype/NoteHud.cs` y `Assets/_Project/Code/DebugTools/Editor/Art/PrototypeAssetBuilder.Plans.cs`:
   - Los 4 planos de pared (`Plano_Seguridad`, `Plano_Taller`, `Plano_Recepcion`, `Plano_CruceEste`) reutilizan `ReadableNote` (`NetworkInteractable`): al acercarse muestran *«Ver mapa»*, al pulsar `E` (o botón Interactuar del mando) se abren en grande localmente (`NoteHud.DrawMap`) mostrando la planta correcta (`plan_baja`/`plan_alta`) y el marcador rojo pulsante de *«USTED ESTÁ AQUÍ»* en `MapMarkerUv`, sin pausar la partida ni mostrar criaturas, jugadores u objetos de misión.
   - Volver a pulsar `E` muestra/ejecuta *«Cerrar mapa»*, y también se cierra al alejarse, mirar fuera, esconderse o caer derribado.
   - `Lab_01.unity` regenerado únicamente mediante `PrototypeAssetBuilder.BuildLabOnly`.

### Resultados reales de las pruebas
- **PlayMode `-Graphics` (`IntroTests|SkipVoteTests|NotesAndWorkshopTests|NavigationCoversTheLabAndRespectsLockedDoorsAndTheDuct`):** `Skipped:Ignored | total 11 | pasan 10 | fallan 0 | omitidos 1` (la 1 omitida es `CaptureIntroAndNote`, que exige editor con ventana).
- **PlayMode `-Graphics` (`CaptureIntroShots`, tras pulir encuadre Plano 1):** `Passed | total 1 | pasan 1 | fallan 0 | omitidos 0`.
- **EditMode (`SkipVoteTests`):** `Passed | total 3 | pasan 3 | fallan 0 | omitidos 0`.

### Fotos revisadas
- `BuildLogs/Captures/intro_1_seguridad.png` — pasillo de Seguridad con luz roja, puerta central al fondo, sin objetos de misión.
- `BuildLogs/Captures/intro_2_criogenia.png` — las 3 cápsulas criogénicas iluminadas en azul (2 con sujetos y la 3.ª rota desde dentro).
- `BuildLogs/Captures/intro_3_esclusa.png` — compuerta pesada de entrada con franja amarilla/negra.
- `BuildLogs/Captures/mapa_planta_baja.png` — plano `PLANTA BAJA` en grande sobre fondo oscurecido, punto rojo exacto en Seguridad.
- `BuildLogs/Captures/mapa_planta_alta.png` — plano `PLANTA SUPERIOR` en grande sobre fondo oscurecido, punto rojo exacto en Recepción.

### Qué falta probar jugando
- Partida real con **dos jugadores en red**: comprobar que ambos ven los 3 planos sincronizados, que el pulso ámbar y *«Omitiendo…»* se ven bien con 2 segmentos, que un jugador que entra tarde no queda atascado y que abrir un plano de pared no afecta a la pantalla del compañero.
- Escuchar a oído el balance de volumen de las 4 marcas sonoras de la cinemática (`PowerDown`, `DistantClang`, `ConsoleBeep`, `DoorSlide`) y el clic de voto junto con `AudioMix`.
- Comprobar con mando físico que `B` / `○` vota en la intro y el botón de interactuar abre y cierra los 4 planos.

### Git
- Rama `gemini/pruebas`, sin commit ni push. Materiales de `Assets/_Project/Art/Materials/Lab/` restaurados a `HEAD` con `git show HEAD:<ruta>`.

### 19.1 Revisión de Claude (2026-12-15)

- Revisado el código: `CreatureBodyPose` conserva el aturdimiento sin cambios y calcula la mezcla de gateo en `Update`, antes de que la lean los animadores; el Trepador solo deja de colgarse mientras está dentro de un conducto.
- Pruebas repetidas por Claude, PlayMode con gráficos (`ItCrawlsThroughTheDuctAfterSomeone|DartTests|CreatureCaptureTests|ClimberTests|GoatTests|GuestTests|ObserverTests|ResidentTests`): 46/46.
- Fotos revisadas (`conducto_frente_todos.png`, `conducto_lado_todos.png`): las seis van a cuatro patas, apoyadas en el suelo y sin tocar techo ni paredes.
- La mejora 9 (ascensor) no se hizo en esta tanda: sigue pendiente.

### 20.1 Revisión de Claude (2026-12-15)

- Revisado `CreatureAgent.UpdateSenseHeight`: solo corre en el host y `senseOrigin` no lo usa nadie más que `CreatureSenses`. Se mantiene la comprobación de visión del golpe. El Trepador limita la altura en el mundo sin romper su colgado.
- Pruebas repetidas por Claude:
  - PlayMode con gráficos (`EveryCreatureCanSeeAndStrikeInTheDuct|ItCrawlsThroughTheDuctAfterSomeone|DartTests|ClimberTests|ObserverTests`): 23/23.
  - EditMode (`BrainTests|SenseRulesTests`): 69/69.
- No se comprobó que la prueba nueva falle sin el arreglo: la causa (sentidos por encima del techo) se confirmó leyendo el código y las alturas de los prefabs.

### 21.1 Revisión de Claude (2026-12-15)

- Pistas de las 6 notas cotejadas con el código:
  - el agua que corta el rastro (`ScentBreaker`);
  - la luz que se escapa del escondite (`SeesLeakedLight`);
  - el territorio del Residente crece sin energía;
  - la embestida recta del Cabrío, que frena ante una pared y rodea si hay algo en medio;
  - la quemadura y las lámparas del Observador.
  No inventan habilidades. Matiz: el Cabrío anticipa un poco hacia dónde te apartas (`LeadDodge`), así que "apártate a un lado" funciona mejor en el último momento.
- `Lab_01`, `Lab.asset` y `NavMesh_Lab.asset` se regeneraron con `BuildLabOnly`; la navegación del conducto sigue bien.
- Pruebas repetidas por Claude, PlayMode con gráficos (`NotesAndWorkshopTests|NavigationCoversTheLabAndRespectsLockedDoorsAndTheDuct|EveryCreatureCanSeeAndStrikeInTheDuct|ItCrawlsThroughTheDuctAfterSomeone`): 13/13.
- Propuesta de cinemática: pendiente de que el usuario elija.

### 22.1 Revisión de Claude (2026-12-15)

- Revisado el código, SIN ejecutar pruebas (el usuario pidió no hacerlo):
  - `IntroSequence`: las marcas de sonido no se repiten si alguien entra tarde; `skipped` lo decide el host.
  - `IntroCamera`: es local, sin AudioListener, y se apaga sola al terminar.
  - Los planos reutilizan `ReadableNote` (`IsMap`).
  - `ConnectionMenu.cs` tiene un solo cambio, que no figuraba en el informe: ocultar la mira con el mapa abierto. Es correcto.
- `ObserverEye.mat` estaba ensuciado: devuelto a HEAD.
- Fotos revisadas:
  - El mapa en grande se lee bien. El punto rojo tapa el "SE" de SEGURIDAD; es un detalle menor.
  - El plano de Criogenia es muy bueno.
  - El plano 1 (Seguridad) está casi negro y encuadra una pared plana: hay que reencuadrarlo con más profundidad y luz roja visible.
  - El plano 3 (esclusa) es una puerta plana y corta el cartel "ENTRADA": conviene más distancia o un poco de ángulo.
- Planos 1 y 3 reencuadrados por Claude en `IntroCamera.Shots`:
  - Seguridad: desde la esquina noreste, en diagonal hacia la mesa y el arco, con la luz roja de emergencia.
  - Esclusa: de lado, por encima del banco, con la compuerta y el cartel ENTRADA enteros.
  - Solo se ejecutó `CaptureIntroShots` para las fotos: 1/1. No se repitió ninguna otra prueba.
  - En la foto de la esclusa sale a la derecha la mano del jugador de prueba, que está en la consola (lo hace `Authorize()`). En partida los jugadores esperan en la esclusa.
- Pendiente conocido: Seguridad y Criogenia son zonas de reparto de objetos, así que en algún plano podría verse un objeto pequeño sorteado. Para evitarlo del todo habría que ocultar los `NetworkPickup` a la cámara de la cinemática.
- Arreglo de Claude tras la prueba del usuario: en la cinemática se veía flotando el brazo del jugador local con la linterna. Ahora `IntroCamera` oculta a su propia cámara los renderers del jugador local (antes y después de cada render, con `RenderPipelineManager`). No toca los que ya estaban ocultos, por ejemplo en un escondite. Los demás jugadores se siguen viendo. Foto `intro_3_esclusa.png` repetida (solo `CaptureIntroShots`, 1/1): ya no sale el brazo. La bola que se ve sobre la consola es el pomo de su palanca.

### 22.2 Cinemática rehecha como cámaras de vigilancia (Claude, 2026-12-15)

Lo pidió el usuario tras probarla: seguía viéndose el brazo, y quería más lugares y una cinemática más distinta.

- **El brazo:**
  - `HandRig` ya no activa la linterna ni el brazo en primera persona del propietario mientras `IntroSequence.IsPlaying`.
  - `IntroCamera` sigue ocultando además el cuerpo local en su render.
  - Se quitó el enlace en movimiento con la cámara del jugador, que acercaba la toma a su cabeza: ahora es un corte.
- **Estilo:** seis cámaras de seguridad fijas, altas, con barrido lento, de 1,9 s cada una. La duración total no cambia (11,2 s): no hace falta regenerar el laboratorio.
  - CAM 07 Pasillo central
  - CAM 12 Criogenia
  - CAM 09 Contención
  - CAM 15 Extracción: el ascensor, mientras se lee «ÚNICA SALIDA: EL ASCENSOR…»
  - CAM 03 Seguridad
  - CAM 01 Esclusa EN DIRECTO, con los jugadores esperando
  - Se evitan Generador y Bombas, porque allí pueden estar los generadores que sortea la semilla.
- **`IntroHud`:**
  - tinte frío;
  - grano que cambia unas 12 veces por segundo;
  - líneas de barrido y marcas de encuadre;
  - rótulo de la cámara y «● REC», que pasa a «● EN DIRECTO» en rojo en la última toma, con la hora;
  - estática casi opaca 0,18 s tras cada corte.
- **Sonido:** `ProceduralSounds.CctvStatic` suena en cada cambio de cámara. Si alguien entra tarde, no se le repiten los cortes pasados. Las cuatro marcas anteriores se mantienen.
- **Comprobado:**
  - Solo `CaptureIntroShots` (1/1); fotos `intro_1_pasillo` … `intro_6_esclusa` y `intro_camaras_todas.png` revisadas.
  - El HUD (rótulos, grano, estática) no sale en esas fotos: falta verlo en el editor.
  - No se repitieron las demás pruebas de la cinemática, por petición del usuario.
- Corrección tras la prueba del usuario: la CAM 01 (esclusa) quedaba dentro del conducto del techo (x≈2,9, y≈2,9) y media imagen salía negra. Se movió a (1,5; 2,6; -24,6). Foto repetida (`CaptureIntroShots`, 1/1): se ve la esclusa entera, con el banco y las taquillas. Las demás cámaras no están dentro de conductos ni de tuberías.

## 24. Mejoras visuales rápidas (Claude, 2026-12-15)

A petición del usuario, antes de grabar clips para redes:

1. **Suavizado de bordes.**
   - SMAA en calidad alta por defecto y en el nivel «Alto» (antes FXAA).
   - Quien ya tenía el ajuste guardado lo conserva.
   - Archivo: `GraphicsPreferences`.
2. **Tono de cine y color por sala.**
   - `PostProcess_Lab` pasa de Neutral a ACES, con exposición de 0,25 a 0,55 para compensar.
   - Nuevo `ZoneGrade` (World): volumen global cuyo peso sube al entrar la cámara activa en la caja de la sala, con 2,5 m de fundido. No usa colisionadores, así que no estorba a rayos ni disparadores.
   - Tres perfiles en `Data/World/PostProcess_Ambiente_*`:
     - Criogenia: fría;
     - Contención: verdosa;
     - Seguridad: rojiza.
   - World referencia ahora `Unity.RenderPipelines.Core.Runtime`, un paquete ya instalado. No es un paquete nuevo.
3. **Polvo del haz.**
   - Segundo sistema `Polvo_Haz`: 200 motas por segundo en un prisma de 0,6 a 4,6 m por delante de la mirada, en espacio de mundo.
   - Solo brilla donde le llega luz.
   - `AirDust` admite `ahead` y `followView`.
4. **Tubos que fallan.**
   - Los `FlickerLight` con inestabilidad > 0 zumban en 3D (`ProceduralSounds.TubeBuzz`); el volumen sigue a la luz.
   - Al cortarse, a veces (30 %, como mucho cada 5 s) chisporrotean (`ProceduralSounds.Spark`) y sueltan chispas naranjas que rebotan en el suelo (`Chispas`, material `Spark`).
   - Todo es local, solo presentación.

**Comprobado:**
- Laboratorio regenerado con `BuildLabOnly` sin errores.
- PlayMode `CaptureEveryZoneWithAndWithoutPower`, `OwnFlashlightMakesAClearDifference` (×2) y `CaptureIntroShots`: 4/4.
- PlayMode `GraphicsPreferencesTests`, `IntroTests` y `CaptureIntroShots`: 4 pasan y 1 omitida.
- Fotos de zonas revisadas: el color de Criogenia y Seguridad se nota.

**Falta:**
- **Polvo:** existe y sigue a la cámara (diagnóstico temporal, ya quitado: unas 590 motas). Las fotos automáticas teletransportan y capturan enseguida, así que no da tiempo a que se acumule. Falta verlo jugando.
- **Chispas y zumbido:** no se ven ni se oyen en las fotos. Falta probarlo en el editor.

## 25. Optimización para equipos modestos (Claude, 2026-12-15)

- **Nuevo ajuste «Efectos»** en Opciones › Gráficos: Bajos, Medios o Altos. Va incluido en los niveles de calidad.
- **Bajo** pasa a ser: nitidez 65 % (FSR), sombras de 512, FXAA y efectos bajos.
  - Efectos bajos:
    - sin oclusión ambiental (SSAO), sin resplandor, grano ni aberración;
    - como mucho 3 lámparas con sombra, y duras;
    - linterna propia con sombra dura;
    - 35 % del polvo y sin polvo en el haz.
  - Efectos medios: sin grano ni aberración; 5 lámparas con sombras duras; 65 % del polvo.
- **Cómo se aplica:**
  - Un volumen propio de prioridad 60 anula los efectos de imagen, sin tocar `PostProcess_Lab`.
  - La SSAO se apaga en la pieza del renderizador y se deja como estaba al salir, para que el asset no quede cambiado en el editor.
  - `World.EffectsQuality` es el nivel que leen `LampShadows`, `AirDust` y `PlayerFlashlight`.
- **Primera vez que se abre el juego:** si no hay ajustes guardados, elige nivel según el equipo (`GraphicsPreferences.Recommended`).
  - Bajo: gráfica con menos de 2 GB, menos de 6 GB de RAM o 2 núcleos.
  - Medio: menos de 4 GB de gráfica, menos de 12 GB de RAM o 4 núcleos.
  - Quien ya tenía ajustes los conserva.
- **Comprobado:** PlayMode `GraphicsPreferencesTests` (ampliada con `ModestComputersStartOnALighterLevel`) y `PerformanceTests`: 4/4.
  - Se omite `PowerDoesNotSinkTheFrameRate`, que necesita ventana.
  - El asset del renderizador no quedó cambiado.
- **Falta:** medir los FPS reales en Bajo frente a Alto, en un equipo modesto o en el editor.

## 26. Agarre más seguro y sin tirón al aparecer (Claude, 2026-12-15)

**Agarre**

Petición del usuario: la criatura llegaba de frente y un paso atrás bastaba para librarse.

- `LungeFraction` sube de 0,6 a 0,85: corrige y avanza durante casi todo el aviso.
- `LungeSpeed` sube de 5 a 6,2 m/s, más que correr (5,2).
- Alcance real (`StrikeReach`) un poco mayor:

  | Criatura | Antes | Ahora |
  |---|---|---|
  | Huésped | 1,9 | 2,3 |
  | Observador | 1,95 | 2,35 |
  | Rastreador | 2,6 | 2,9 |
  | Residente | 2,35 | 2,7 |

- Residente: embestida de 2,2 a 4,2 m/s y aviso de 0,95 a 0,75 s.
- El Cabrío y el Trepador no cambian: tienen sus propias mecánicas.
- Los cambios están en los `.asset` de `Data/Creatures` y en los valores por defecto del código.
- `ResidentTests.SteppingBackAvoidsTheBlow` espera ahora 0,7 s, el final de la parte del aviso en que corrige. Un salto largo atrás sigue librando.

**Tirón al aparecer**

- **Causa:** cada criatura sintetizaba todos sus sonidos en `Awake` al instanciarse. Medido: 85–210 ms por criatura, el 95 % del coste.
- **Arreglo:** nuevo `CreatureSoundWarmup` (Creatures.Core).
  - Cada `*Sounds` registra un paso por sonido (`PrewarmSteps`) al cargar el código.
  - `CreatureSpawner.Awake` los genera en cada equipo al cargar la partida, con unos 8 ms por fotograma.
  - `Prewarm()` completa lo que falte si una criatura aparece antes.
- **Medido después:** instanciar cuesta 1–4 ms.
  - La generación previa tiene algunos pasos de 30–65 ms en los primeros segundos de la partida, durante la cinemática.
- Nueva prueba `CreatureTests.CreatureSoundsAreReadyBeforeAnyCreatureAppears`.

**Comprobado**

- EditMode `BrainTests|SenseRulesTests|CreatureDefinition`: 69/69.
- PlayMode captura (`CreatureCaptureTests|ResidentTests|GuestTests|ObserverTests|TrackerTests|EveryCreatureCanSeeAndStrikeInTheDuct`): 26/26.
- PlayMode criaturas (`CreatureTests|GoatTests|GuestTests|ObserverTests|ResidentTests|ClimberTests|TrackerTests`): 50/51 con la prueba nueva. Falló solo por un identificador mal puesto en la propia prueba; corregido, `CreatureTests` da 16/16.

## 27. Más terror: cinco ideas (Claude, 2026-12-15)

Elegidas por el usuario entre las propuestas. Todo es presentación local, salvo la 5, que es comportamiento del host con lo que la criatura percibe. Se respetan C-03 y C-06.

1. **Silencio de golpe.**
   - `ThreatSense.ReportDistance` + `ThreatSense.Silence`: con una criatura a menos de 7 m, fuera de los conductos, el ambiente, los goteos, el vapor y el zumbido de los tubos se cortan en unos 0,25 s y vuelven despacio (unos 3 s).
   - La música de persecución no cambia.
2. **Luces que mueren en cadena.**
   - `Dread.LampFactor`: a menos de 5,5 m de la criatura la lámpara se apaga del todo; en el borde de 0,9 m titubea antes de morir.
   - Al avanzar la criatura, caen una tras otra hacia el jugador.
   - Cada lámpara que muere suena con un chasquido de relé (`ProceduralSounds.LampCut`, `Dread.Clunk`) en `PoweredLights` y `FlickerLight`.
   - Efecto secundario: el Trepador agarrado al techo deja ahora una zona oscura mayor. Es una pista más clara para mirar arriba.
3. **Rastro de captura** (`Players/Visuals/CaptureTrail`).
   - Al derribar a alguien queda en el suelo, para todos:
     - sangre arrastrada y un charco, con las calcas `Image_decal_smear` y `Image_decal_pool` que ya usa el laboratorio;
     - una linterna caída encendida (foco con sombra dura) que parpadea cada vez más y muere a los 120 s.
   - Como mucho 3 rastros a la vez.
   - La linterna del suelo es decorativa: quien es reanimado conserva la suya.
4. **Sustos falsos** (`World/Ambience/FalseScares`, construidos por `BuildFalseScares`).
   - Uno cada 75–150 s, no antes de los 50 s, y solo:
     - con calma (`ThreatSense.Level` < 0,08);
     - fuera de la cinemática;
     - con el jugador en pie.
   - Tipos:
     - tubería que revienta a un lado, con chorro de vapor y silbido;
     - algo metálico que cae a la espalda (solo sonido);
     - una rata hecha por código que cruza por delante chillando (`ProceduralSounds.Squeak`).
   - Cada equipo tiene los suyos. No son estímulos: las criaturas no los oyen.
5. **Te mira y se va** (`CreatureBrain.Watch`, campos `WatchChance`, `WatchAfterSeconds` y `WatchLeaveSpeed` en `CreatureDefinition`).
   - Mientras ronda, al ver a alguien a 8–18 m, tira una vez por minuto: con la probabilidad `WatchChance` se planta mirándolo 2,5–4 s y se aleja hacia el punto de ronda más lejano.
   - Si se le acercan a 5 m o la alumbran, vuelve a cazar.
   - Activado solo en el Rastreador y el Huésped (0,5, desde los 45 s de vida). En los demás vale 0, porque tienen su propia forma de acechar.

**Comprobado:**
- EditMode `BrainTests|SenseRulesTests`: 72/72. Incluye las tres pruebas nuevas en `TrackerBrainTests`.
- Laboratorio regenerado sin errores.
- PlayMode `FrightTests` (nueva: los tres sustos caben en el pasillo y la captura deja sangre y una linterna encendida) más `CreatureTests|GuestTests|TrackerTests|CreatureCaptureTests|ResidentTests|ObserverTests`: 38/38. `FrightTests` repetida con la linterna: 2/2.

**Falta probar jugando:**
- el silencio;
- las lámparas en cadena con su sonido;
- la rata: es pequeña y oscura, en la foto apenas se distingue;
- el vapor: sale a un lado, fuera de la vista;
- cuántas veces mira y se va.

## 28. Protagonistas: modelo y animación (Claude)

- **Traje** (`CharacterFactory.cs`, material nuevo `Reflective`): cinta reflectante en antebrazos, espinillas y pecho; cremallera; bolsillo con solapa; puños de guante; lámpara frontal en el casco.
- **Técnica**: cintura más estrecha y alta, caderas y glúteos marcados, busto más definido, cuello y brazos más finos, muslo lleno con rodilla y tobillo finos; pies algo más abiertos.
- **Animación** (`CharacterAnimator.cs`): pies en dos carriles con arco hacia fuera al dar el paso (antes se cruzaban), brazos más pegados al cuerpo y con más balanceo al correr.
- **Polvo del haz**: partículas más pequeñas y tenues (con mucha luz parecía nieve).
- **Herramienta nueva**: `SOMETHING WAITS/Prototipo/Regenerar solo los personajes` (`CharacterRefresh.cs`) rehace las mallas del técnico y la técnica en el mismo asset y actualiza solo sus materiales en `Player.prefab`.
- Pruebas: `CaptureCharacterPoses`, `CaptureFemaleCharacter`, `TorchArmStaysOutsideTheBodyWithSomeoneInFront`, `CaptureEveryZoneWithAndWithoutPower`: 4/4.
- **Pies cruzados (corregido)**: al andar de lado cada pie se desplazaba 40 cm hacia el costado y pasaba al otro. Ahora el paso lateral es más corto y ningún pie cruza la línea central del cuerpo. Prueba nueva `FeetNeverCrossWhenWalkingSideways` (derecha, izquierda, corriendo y en diagonal): separación mínima 0,11 m, pasa. La foto de reposo de espaldas deja asentarse a la técnica antes de disparar.
- **Coleta**: se veía azulada porque reflejaba la luz fría del laboratorio. Ahora el material es rubio mate, sin reflejos del ambiente, y la coleta tiene cinco mechones que se separan hacia la punta y dos sueltos en la nuca.
- Pruebas tras estos cambios: `FeetNeverCrossWhenWalkingSideways`, `CaptureCharacterPoses`, `CaptureFemaleCharacter`, `TorchArmStaysOutsideTheBodyWithSomeoneInFront`: 4/4; `CaptureFemaleCharacter` otra vez tras el cambio de material: 1/1.

### 28.1 Brazo pegado a un compañero, guardar, sacar y soltar (Claude)

- **Brazo deforme** (`HandRig.cs`, `KeepArmOpen`): con un compañero justo delante la linterna se retiraba hacia el pecho y el codo se plegaba a 76°, 8 cm por detrás del hombro. Ahora, visto desde fuera, la muñeca nunca queda a menos del 80 % del largo del brazo: si no hay sitio, la linterna baja a la altura de la cintura. Medido a 0,70 y 0,85 m y de −50° a +50°: pliegue de 106° en todos los casos. Prueba nueva `TorchArmStaysNaturalPressedAgainstSomeone`.
- **Cambiar de objeto** (`HeldItemVisuals.cs`): primero baja y se guarda lo que hay en la mano (0,16 s) y después sube lo nuevo (0,22 s). Nunca hay dos a la vez.
- **Soltar**: si lo que había ya no está en el inventario (soltado o gastado), la mano se adelanta y baja girando la muñeca, el objeto desaparece a mitad del gesto y la mano vuelve vacía (0,34 s). Derribado, se cae al momento, como antes.
- **Linterna** (`HandRig.cs`): al guardarla y al sacarla baja junto a la cadera en 0,18 s en vez de aparecer y desaparecer de golpe.
- Pruebas: nueva `SwitchingStowsFirstAndDroppingReachesOut`. `HeldItemTests` y `FirstPersonHandsAndScrewdriverAreVisibleAndSwitchCleanly` ahora esperan 0,6 s a que acabe el gesto antes de comprobar. La cinta reflectante del pecho ahora sigue solo al tronco (`RaisingAnArmDoesNotDragTheSideOfTheBody` lo detectó). `HeldItemTests|PlaytestFixesTests|LabCaptureTests`: 24/24.

### 28.2 Aleta de color de la técnica, agarre de la linterna, paso y reanimación (Claude)

- **Aleta azul (o del color del jugador) en los hombros de la técnica**: la causaba `CharacterRefresh` («Regenerar solo los personajes»), no la escultura. `EditorUtility.CopySerialized` dejó en `AccentFemale` 3.923 triángulos que unían un brazalete con el otro (lado de hasta 0,63 m); al mover los brazos se estiraban. Esculpida de cero salía limpia (lado máximo 0,014 m). Ahora la malla se copia pieza a pieza. La herramienta además actualiza la pose de reposo de cada cuerpo en `PlayerAppearance`. Prueba nueva `NoPieceOfEitherBodyStretchesAcrossIt` (ningún triángulo de más de 6 cm en los cuatro cuerpos).
- **Agarre de la linterna visto por otros** (`CharacterAnimator.GripTorch`): el puño esculpido rodea un mango que cruza la palma; la linterna iba a lo largo del antebrazo y lo atravesaba. Ahora el antebrazo sube desde abajo hacia la linterna, la muñeca gira para que el mango del puño quede a lo largo de la linterna y el puño se coloca sobre su eje. El guante va en dos piezas, la caña con el antebrazo y el puño con la mano, para que no se parta al girar. Sigue la regla del brazo abierto pegado a otro jugador.
- **Paso** (`CharacterAnimator`): ciclo de 1,75 m en vez de 1,45 m (antes 4,4 pasos por segundo al andar), apoyo del 52 %, el pie apoyado recorre un 12 % menos y la cadera baja lo justo para que llegue al suelo con la pierna casi recta. La pierna que avanza dobla más la rodilla.
- **Reanimar**: con una rodilla en el suelo y el otro pie delante, el tronco sobre el herido, las manos una sobre otra y compresiones de todo el cuerpo a unas 110 por minuto. El herido se sacude con cada compresión.
- Prueba de fotos nueva `CaptureGripStrideAndRevive` (`agarre_*`, `tecnica_frente_linterna`, `zancada_0..7`, `reanimar_*`).
- Pruebas: `LabCaptureTests|HeldItemTests|PlaytestFixesTests|VitalsTests|PlayerAppearanceTests`: 35/35; luego `NoPieceOfEitherBodyStretchesAcrossIt` y `RaisingAnArmDoesNotDragTheSideOfTheBody`: 2/2.

## 29. Mono de cuerda con platillos (Claude)

Pedido del usuario (2026-12-15): «tu haz el modelo e implementa lo del mono». Solo el mono; la bengala no.

- **Modelo** (`DebugTools/Editor/Art/MonkeyFactory.cs`, esculpido desde cero): juguete antiguo de unos 25 cm con pelo pardo, cara y orejas claras, ojos saltones con párpados de pelo, una sonrisa con dos filas de dientes algo torcidos, chaleco amarillo con botones dorados, pantalón de rayas rojas y blancas, zapatos, cola enroscada, dos platillos de latón y llave de cuerda en la espalda. Cabeza, brazos y llave van en piezas aparte para animarlos. Materiales `Toy*` nuevos en `LabMaterials`.
- **Objeto**: `ItemKind.Decoy`, `Item_Mono` («Mono de cuerda», id 10 del catálogo; los ids anteriores no cambian). Ocupa un hueco. Ayuda en el HUD: «Dar cuerda y lanzar». Icono propio.
- **Uso** (`PlayerInventory.ServerThrowDecoy`, con autoridad del host): sale del inventario al darle cuerda (clic-clic, lo oyen todos) y a los 0,55 s se lanza en un arco corto. Si al jugador lo tumban mientras da cuerda, se le cae a los pies.
- **Mono lanzado** (`Inventory/Network/NetworkDecoy.cs`, prefab `Prefabs/Items/Decoy.prefab` registrado en red con `NetworkTransform` del servidor): el host lo mueve con gravedad y choques de esfera; rebota en paredes y techo, y al tocar suelo se queda de pie. Toca los platillos 20 s, con engranaje en bucle, y se va parando en los últimos 2,5 s. Después se queda quieto en el suelo y no se puede recoger. Los brazos, la cabeza, la llave y los golpes de platillo se calculan en cada equipo a partir de la hora del servidor a la que cayó, así que todos lo ven y lo oyen igual.
- **Criaturas**: mientras toca, cada 0,75 s emite el estímulo nuevo `StimulusType.Toy` (intensidad 40, provisional) en la posición del mono y **sin dueño** (`Stimulus.NoSource`). No se ha tocado ningún cerebro: cada criatura lo oye con sus propias reglas, igual que cualquier otro ruido (el Residente, solo en su zona o cerca). El ruido no dice dónde está ningún jugador.
- **Datos**: `DecoySettings` (`Data/Items/DecoySettings.asset`): cuerda, fuerza del lanzamiento, rebote, 20 s, 2,5 s de parada, golpes por segundo, cada cuánto hace ruido, y cuántos aparecen (2 en Normal, 1 en Pesadilla).
- **Reparto** (`DecoyScatter` en la escena y `DecoyPlan`, C# puro con semilla): al empezar la partida, el host pone los monos en sitios de objetos que el reparto de la misión ha dejado libres, cada uno en una zona distinta, con la semilla de la partida. Si las pruebas desactivan el reparto, no aparece ninguno.
- **Sonidos** (`Tools/audio/make_decoy_sounds.py`, generados con código): `mono_cuerda`, `mono_platillos_1`, `mono_platillos_2`, `mono_engranaje`. Anotados en `Docs/AUDIO_SOURCES.md`. El juego no tiene mezclador de audio; suenan con fuentes 3D como el resto.
- **Regenerado**: menú nuevo «Regenerar el mono de cuerda» (`BuildDecoyOnly`, crea el objeto, el modelo y el prefab, y enlaza solo dos campos del inventario del jugador) y después `BuildLabOnly` para el repartidor de la escena.
- **Pruebas**:
  - EditMode `DecoyTests`: 20 s y parada leídos del asset; golpes sin saltos; menos en Pesadilla; una zona por mono con la misma semilla; el objeto está en el catálogo.
  - PlayMode `DecoyTests`: cae de pie sin atravesar paredes, el ruido no tiene dueño y está donde el mono, y se calla a los 20 s. Una criatura que lo oye va hacia él sin saber dónde está el jugador. También genera las fotos `mono_frente`, `mono_lado`, `mono_detras`, `mono_tocando` y `mono_mano`.
  - PlayMode `DecoyScatterTests`: 2 monos en sitios distintos, sin caer encima de otro objeto.
- **Sin probar**: con dos jugadores reales; que el cliente vea el vuelo y oiga los platillos a la vez que el host. No hay prueba automática con dos procesos.

### 29.1 Más aterrador (Claude)

El usuario: «el mono no se ve tan aterrador como el original». Sin copiar ningún diseño concreto de película o juego:
- **Cara**: boca abierta de oreja a oreja con labios oscuros, encías, garganta negra y dos filas de dientes grandes, amarillentos y torcidos, con dos colmillos. Ceño fruncido de pelo.
- **Ojos**: de cristal, saltones y de distinto tamaño, amarillentos, con venas rojas, iris ámbar y una pupila diminuta que mira fija. Párpados caídos.
- **Desgaste**: calva en lo alto de la cabeza con una costura, una oreja mordida, pelo más oscuro y apelmazado, y colores desteñidos y sucios (cara, chaleco, rayas y latón sin brillo).
- **Movimiento** (`NetworkDecoy.Watch`): la cabeza gira a tirones, como un mecanismo que se engancha, para mirar a quien está cerca (hasta 14 m). Cuando se para, se queda ladeada observando. Es solo imagen: cada jugador lo ve mirándole a él y las criaturas no reciben nada.
- Pruebas: `DecoyTests|DecoyScatterTests` 4/4 y EditMode `DecoyTests|ItemCatalogTests` en verde. Foto nueva: `mono_cara`.

## 30. Ascensor: aviso claro de la extracción (Claude)

Punto 9 de `gemini-mejoras.md`. La lógica del ascensor y de la misión no cambia; solo se replican dos horas para el HUD.

- `NetworkElevator.SecondsLeft`: cuenta atrás de la llegada y del cierre de puertas, con la hora del servidor (replicada).
- `LabMission.SecondsUntilDoorsClose` (con todos dentro, cuánto falta para que empiecen a cerrarse) y `SecondsSinceReopened` (cuándo se reabrieron porque alguien salió).
- `UI/Prototype/ExtractionHud.cs`: aviso centrado bajo la mira, solo en la fase final:
  - mientras llega: «EL ASCENSOR LLEGA EN 0:06», con barra;
  - fuera de la cabina: «ENTRA EN EL ASCENSOR», con cuántos hay dentro y hacia dónde queda («12 m a tu izquierda»). En rojo y parpadeando si las puertas ya se cierran;
  - dentro: «ESTÁS DENTRO», más «Falta 1 jugador: las puertas no se cierran sin él» o «Las puertas se cierran en 2», y «CERRANDO PUERTAS»;
  - si alguien sale mientras se cierran: «Alguien ha salido: las puertas se vuelven a abrir», durante 3,5 s.
- Pruebas: EditMode `ExtractionHudTests` (textos de cada momento); PlayMode `ElevatorReopensIfSomeoneStepsOut` comprueba ahora también la cuenta atrás replicada, el «se cierran en» y el aviso de reapertura. `LabMissionTests` 12/12.
- **Sin probar**: en partida real con varios jugadores, y cómo se ve el aviso en pantalla (no hay foto del HUD).

## 31. F4: todos los objetos para probar (Claude)

Pedido del usuario (2026-12-15) para probar sin jugar la partida entera.
- `DebugTools/Items/AllItemsCheat.cs`: F4 deja en el suelo, en un semicírculo delante del host, uno de cada objeto del catálogo (hoy 10). No atraviesa paredes; si hay un mueble, el objeto queda encima.
- Solo el host (un cliente ve «F4 solo funciona en el host») y solo en el editor o en versiones de desarrollo (`Debug.isDebugBuild`): no existe en la versión final. Se instala sola al cargar; no toca escenas ni prefabs.
- `PlayerInventory.ServerSpawnItemAt` (solo host) para dejar un objeto en un sitio.
- Prueba PlayMode `AllItemsCheatTests`: 1/1. README actualizado.

## 32. Contorno en todos los objetos (Claude, 2026-12-15)

Pedido del usuario: el contorno ya no se limita a los seis objetos de la misión. Cambia lo decidido en §10 («No las baterías»).
- `NetworkPickup.ShowModel` añade `ItemOutline` a cualquier objeto del suelo: baterías, linternas, lanzadardos, mono de cuerda, etc. Mismo material, misma distancia (entero hasta 2,5 m, desaparece a 4 m) y sigue sin verse a través de paredes.
- El mono lanzado (`NetworkDecoy`) no es un objeto del suelo y no lleva contorno.
- Pruebas PlayMode `ItemOutlineTests` (ahora `EveryPickupHasAnOutline`), `AllItemsCheatTests` (comprueba los 10 tipos) e `InventoryTests`: 11/11.

## 33. Batería de la linterna: 5 minutos (Claude, 2026-12-15)

Pedido del usuario: con 13 minutos duraba toda la partida sin recargar.
- `FlashlightSettings_Prototype.asset`: `DurationSeconds` 780 → 300 (5 min encendida). Recarga igual (3 s, batería completa).
- Contradice el handoff 004 §15 (12-15 min) y `PHASE3_GAMEPLAY.md` §4.4, que se actualizó. Las pruebas que exigían 720-900 s ahora exigen 240-360 s.

## 34. Sustos con gestos (Claude, 2026-12-17)

Pedido del usuario: las caras de los sustos se veían estáticas (llegaban, abrían la boca y se quedaban así).
- `CreatureJumpscare` añade gestos comunes: `Twitch` (tic de ida y vuelta), `Snap` (paso seco), `Bites` (mordiscos), `Stutter` (movimiento a saltos) y `Breath`.
- Cada criatura los usa a su manera en `ShowFace`, sin cambiar duración, distancias ni sonidos:
  - Residente: tic de cabeza, sacudida mientras brama, se echa hacia ti dos veces y la mandíbula muerde.
  - Huésped: la cabeza chasquea hacia el otro lado a mitad del ladeo, cabeceos, y la mandíbula cae un trozo más al final.
  - Cabrío: bala sacudiendo la cabeza y la echa hacia atrás de golpe; la boca abre y cierra con el balido.
  - Trepador: se mueve a saltos (como si faltaran fotogramas), el cuello cruje dos veces y la boca muerde.
  - Observador: ladea la cabeza con curiosidad, gira de un tic, y la cara abierta aletea.
  - Rastreador: sacude la cabeza como un perro con una presa, muerde el aire y abre del todo al final.
- Sin huesos nuevos: ojos y párpados no se mueven (los modelos no los tienen; haría falta regenerar los prefabs).
- Pruebas PlayMode `CapturePoses|CaptureJumpscare|JumpscareCameraTests|HidingTests`: 16/16. Las capturas (`BuildLogs/Captures/*_susto_*`) muestran la cara en encuadre en todos los momentos. Falta verlo en movimiento en el juego.

## 35. Muelle de carga, primera ala de D-19 (Claude, 2026-12-17)

Pedido del usuario: un mapa más grande para 6 jugadores (plano en `Docs/PROPUESTA_MAPA_6_JUGADORES.md`, aprobado con un cambio: todo abierto siempre, aunque juegue una sola persona).
- `PrototypeAssetBuilder.Dock.cs` (nuevo): nave de 30 × 54 m y 7 m de alto al este (x 36…66, z −32…22), unos 1.600 m².
  - Cuatro filas de estanterías de palés de 4,4 m con un pasillo transversal en medio, para poder rodear a una criatura. Tapan la vista como paredes, con huecos al azar.
  - Oficina de envíos acristalada (noroeste), andenes con persianas bajadas (sureste), carretilla, palés, grúa puente y tres claraboyas.
  - Dos entradas, sin cerraduras: un pasillo desde la sala de bombas (puerta nueva en su pared este) y otro desde el taller (puerta nueva en su pared sur). Se puede dar la vuelta bombas → muelle → taller sin volver por el laboratorio.
  - Luces: 6 lámparas colgadas (alcance 14 m, solo con energía), lámpara en la oficina y en los pasillos, 3 luces de emergencia rojas sin energía y luz de luna fría en las claraboyas.
  - 4 escondites (2 taquillas, 2 contenedores), 10 sitios de reparto de objetos, 2 sitios posibles de consola de generador, 14 puntos de ronda, 2 de aparición, un charco y un plano de pared.
- Navegación: los límites del horneado llegan ahora a x 67. Encima de las estanterías, de la grúa y de la oficina no hay suelo navegable.
- Plano del juego: `plan_baja.png` se regeneró con el muelle (límites x −27…67) y `FloorPlan` usa la escala nueva. El cartel `sign_muelle` es nuevo.
- `CeilingLamp` acepta un alcance opcional (por defecto 8 m, como antes). Hay un material nuevo, `GlowMoon`.
- Pruebas nuevas `DockTests` (3): se llega desde Seguridad, por cada entrada y dando la vuelta; puertas, escondites, rondas, consola y plano existen; no hay suelo navegable encima de las estanterías.
- Se corrigieron dos pruebas:
  - `NotesAndWorkshopTests`: espera 5 planos de pared.
  - `HidingInFrontOfItDoesNotWork`: miraba la cabeza a los 0,43 s, antes de que acabe el negro del susto (0,46 s desde f7aaa4d). Pasaba o fallaba según la velocidad de los fotogramas. Ahora espera a esas constantes.
- La batería PlayMode completa dio 223/235 (8 fallos, 4 omitidas). Se arreglaron los del muelle:
  - La rejilla de alcance de `LabMissionTests` y `AutoplayBot` llegaba solo a x 37. Ahora llega a x 67.
  - `CreatureTests` daba por cerrado todo el noreste (invernadero). Ahora excluye el muelle.
  - `Puerta_Muelle_Taller` abre 90° en vez de 100°, porque chocaba con la pared del pasillo.
  - Las 9 pruebas afectadas pasan. `TheTorchDrivesItAway` (8,993 m frente a 9) pasó al repetirla.
- Sin resolver, y no viene del muelle (falla igual con el laboratorio regenerado sin él): `TheBlowIsQuickButFair(*, AndandoYCorre)`. f925b4f hizo la embestida más rápida que correr (6,2 m/s, 85 % del aviso, alcance 2,9 m; su nota dice que retroceder no basta para librarse), pero la prueba sigue exigiendo que quien anda y echa a correr se libre. Decide el usuario cuál manda.
- Pendiente:
  - Probarlo en el juego: escala, si da miedo o solo cansa, cuánto se tarda en cruzarlo y si las criaturas lo patrullan bien.
  - Sin energía, la luz de luna apenas se nota.
  - Siguientes alas: Bioterio y Sótano, después de la prueba del usuario.

## 36. Arreglos pedidos tras probar el Muelle (2026-12-17, sin commit)

- **Depósito de la planta alta roto:** la sala era una sola malla de 175.000 vértices y se dibujaba mal en el juego. Ahora son cinco piezas (`Alta_Deposito_*`) y se ve bien.
- **Objetos en el Muelle:** se añaden las «zonas favorecidas» (`ItemScatter.favoredZones`, `MissionLayoutRules.FavoredZones`, `DecoyPlan`). El Muelle siempre recibe un objeto opcional y un señuelo, sin aumentar el total de objetos.
- **Luz y decoración del Muelle:**
  - más alcance en las lámparas colgadas y claraboyas con luz de luna;
  - un contenedor abierto, palés envueltos, una transpaleta, una oficina más completa, una estantería caída con un cuerpo, una lona y extintores.
- **Mando en el menú de crear partida:**
  - las criaturas forman una cuadrícula de 2 columnas (`HudSkin.MenuGrid`/`MoveFocus`);
  - izquierda/derecha cambia el personaje y la dificultad.
- **Distribuciones del mando** (`World/GamepadLayouts.cs`, en Opciones › Controles):
  - las cuatro distribuciones son Clásica, Táctica, Gatillos invertidos y Zurda;
  - solo cambian los enlaces del mando y la elección se guarda en `sw.padLayout`;
  - los textos e iconos de los botones salen de la distribución activa;
  - aceptar y volver siguen siempre en A/B (Cruz/Círculo en PlayStation).
- **Planta alta ampliada:**
  - **Muestras** (x 30…36, z -14…0): se entra desde el ala técnica y desde el rellano de la escalera este. Tiene tanques de especímenes, una mesa de laboratorio y una taquilla para esconderse.
  - **Entreplanta del Muelle:** rejilla a 4 m sobre la franja oeste de la nave, con una caseta de cristal, una taquilla y una escalera propia hasta la nave.
  - Ambas tienen zonas de reparto, puntos de ronda, carteles y aparecen en el plano de la planta alta.
- **Pruebas:**
  - Ejecutadas: EditMode, 297/297.
  - Ejecutadas: PlayMode de mapa, misión, escondites y notas, 37/37, más la nueva `TheUpperFloorExtensionConnectsTheNestTheLandingAndTheDock`.
  - `UpperFloorTests.EverySpotIs…` ahora aparta también los señuelos.
  - Se corrigió un palé que tapaba la vista del `Contenedor_Muelle_1`.
- **Sin probar:**
  - con mando real y en partida;
  - la batería PlayMode completa (unos 45 minutos);
  - sigue pendiente la decisión sobre la embestida (`TheBlowIsQuickButFair`, §35).

## 37. D-20: muebles, tarjetas de color, objetos nuevos y cinemáticas (Claude, 2026-12-17, sin commit)

- **Muebles** (`NetworkContainer`, `PrototypeAssetBuilder.Containers.cs`):
  - 31 muebles que se abren, colocados solos contra paredes libres;
  - unos se abren libres y otros con tarjeta azul, verde o amarilla, palanca, cizalla o código (`KeyLock`, `CodeLock`);
  - abrir hace ruido;
  - lo que hay dentro no se apunta ni se coge hasta abrir (`NetworkContainer.Hides`).
- **Puertas:**
  - azules en Muestras y verdes en la oficina del Muelle y la caseta;
  - cadena en Muelle–Bombas (se corta con la cizalla);
  - persiana con manivela entre la escalera este y el Muelle (`NetworkDoor.rollUp`).
- **Objetos nuevos:**
  - tarjetas azul, verde y amarilla, cizalla, vial, manivela y nota con código;
  - modelos detallados hechos en código (`BuildD20ItemModels`).
- **Misión:**
  - segundo fusible (`NetworkGenerator.fusesRequired`);
  - etapa `ScanSample` con `NetworkScanner` en Dirección;
  - código de la caja fuerte distinto en cada partida (`SafeCombination`);
  - reparto por superficie y por dificultad (`MissionItemSpec.Surface`, `MissionLayoutConfig.ItemsFor`).
- **Cinemáticas:**
  - inicial (`IntroCamera`/`IntroHud`): unos 24 s de cámaras de vigilancia y radio en subtítulos, el grupo ante la compuerta y el avance por el pasillo con la criatura cruzando;
  - final (`EscapeSequence`, `EscapeCamera`, `EscapeHud`, decorado `Escenario_Escape` inactivo en x=300): 30 s; en la cabina van copias de los personajes de quienes escaparon;
  - las dos se omiten si votan todos.
- **Pruebas:**
  - nuevas: `ContainerTests` (7), `ContainerItemsTests` (5), `EscapeTests` (2) y las capturas de muebles, objetos e intro;
  - adaptadas: misión completa, Muelle, accesos, catálogo e intro de 25 s;
  - EditMode: 309/309.
  - PlayMode completo: 237/247. Después se corrigieron los fallos propios y las 39 afectadas pasan (38 y 1 omitida a propósito).
    - Una caja tapaba la salida de un conducto: ahora los muebles las dejan libres.
    - El objeto de la caja fuerte no se alcanzaba de pie: ahora está junto a la puerta.
    - Rondas tras puertas de color: las pruebas las tratan como salas cerradas.
    - El número de objetos del reparto se actualizó.
  - Siguen fallando las 3 de la embestida (`TheBlowIsQuickButFair(*, AndandoYCorre)`): ya fallaban antes de D-20 y esperan decisión (§35).
- **Sin probar:**
  - el usuario en partida, con varios jugadores y con mando;
  - el reparto por dificultad lo propuse yo y estaba «pendiente de confirmar».
