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
