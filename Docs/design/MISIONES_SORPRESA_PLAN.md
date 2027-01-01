# Misiones sorpresa · Plan de construcción

> **Para quien lo ejecute:** SUB-SKILL OBLIGATORIA si la tienes: superpowers:executing-plans, tarea a tarea. Los pasos llevan casilla (`- [ ]`).
> **Estado (2026-12-31):** las cuatro entregas están programadas y colocadas. La 1 la hizo Antigravity; las 2, 3 y 4, Claude, a petición del usuario («terminalo todo tu de una vez»), sin plan aparte: las reglas salen del diseño y las medidas, de los contratos de abajo. Falta la prueba del usuario. Este documento detalla paso a paso solo la entrega 1.

**Objetivo:** en el bosque, cada partida anuncia al entrar la misión sorpresa; se buscan tres piezas, se carga la batería y se monta todo en la camioneta para poder salir.

**Arquitectura:** módulo nuevo `World/Surprise/`: reglas puras, una base de red `SurpriseMission` y una clase por misión. `LabMission` sortea cuál toca y solo le pregunta si falta y qué bloquea. Las piezas son sitios fijos de la escena en los que el host decide qué hay, como las muestras del 07.

**Técnica:** Unity 6000.6.2f1, Netcode con autoridad del host, Blender para modelos, NUnit.

**Diseño:** [`MISIONES_SORPRESA.md`](MISIONES_SORPRESA.md). Leer los dos.

## Quién hace qué

Pedido por el usuario: «mientras tú haces los modelos, que Antigravity haga lo demás que no usa Blender y se van ayudando».

| | Claude | Antigravity |
|---|---|---|
| Hace | Modelos y posturas en Blender, sonidos grabados, revisión y unión | Código, pruebas, textos en pantalla, colocación en el mapa |
| Carpeta | `C:\Proyectos\SOMETHING-WAITS-MAPA` | `C:\Proyectos\SOMETHING-WAITS-GEMINI`, rama `gemini/misiones-sorpresa` |
| Solo toca | `ArtSource/**`, `Assets/_Project/Art/Models/**`, `Assets/_Project/Resources/Audio/**`, `Tools/audio/**`, `Docs/AUDIO_SOURCES.md`, `Docs/DECISIONS.md` | El resto de `Assets/_Project/Code/**`, `Assets/_Project/Data/**` y la escena `Forest_01` |

**Cómo se ayudan:** el contrato de abajo es lo que une las dos partes. Si a uno no le encaja una medida o un nombre, no lo cambia por su cuenta: lo apunta en «Peticiones» al final de este documento y el otro lo corrige.

| Entrega | Claude | Antigravity |
|---|---|---|
| 1 · Base y camioneta | Batería, manguera, bidón y cargador (**hechos**) | Tareas 1 a 6 |
| 2 · Presión en Criogenia | Manómetro, avisadores, válvulas y volantes (**hechos**, [medidas](#contrato-de-la-entrega-2-presión-en-criogenia)) | Nada: lo hizo Claude |
| 3 · Pedir auxilio | Mesa de radio, tres piezas e interruptores (**hechos**, [medidas](#contrato-de-la-entrega-3-pedir-auxilio)) | Nada: lo hizo Claude |
| 4 · El traslado | Cápsula, anclaje, llaves, base y postura de los ocho personajes (**hechos**, [medidas](#contrato-de-la-entrega-4-el-traslado)) | Nada: lo hizo Claude |

## Contrato de la entrega 1

**Modelos.** `BakedProps.Load("ArtSource/Props/PiezasCamioneta/salida/PiezasCamioneta.bin", labMeshes)` y `BakedProps.Skin("PiezasCamioneta")`. Metros y ejes de Unity; el frente de cada pieza mira a −Z.

| Parte | Origen | Dónde va |
|---|---|---|
| `Bateria` | centro de la base | en la camioneta, `(-0.46, 0.735, 1.32)`; cubre la batería vieja, que se queda |
| `Manguera` | su centro | en la camioneta, `(-0.025, 0.93, 2.0)`; suelta en el suelo, a 0,09 de altura |
| `Bidon` | centro de la base | vacío junto a la rueda, `(-1.22, 0, 1.75)`, giro Y −70° |
| `Cargador` | centro de la base | mesa de la garita, de cara a quien entra; hacen falta 0,65 m de ancho |
| `Testigo` | el del `Cargador` | igual que el `Cargador`; material propio que brilla: rojo cargando, verde lista |
| `Aguja` | su eje | hija del `Cargador`, en `(0.085, 0.196, -0.1145)`; giro Z de +50° (vacía) a −40° (cargada) |
| `PinzasSueltas`, `PinzasPuestas` | el del `Cargador` | una u otra; con las puestas, la `Bateria` va en `(0.34, 0, 0)` del cargador |

Las posiciones «en la camioneta» son locales a la camioneta aparcada. El capó es la parte `Capo` de `Camioneta.bin`, en `(0, 1.075, 1.03)`: cerrado sin giro, abierto con `Euler(-52, 0, 0)`.

**Sonidos.** Grabaciones, **ninguno hecho por código** (usuario, 2026-12-31). Se piden con `SoundFiles.Get(nombre)`. Nada de `ProceduralSounds` en archivos nuevos.

| Nombre | Cuándo |
|---|---|
| `pieza_coger` | al recoger una pieza |
| `montar_trinquete` | bucle mientras se monta la manguera o la batería |
| `montar_gasolina` | bucle mientras se vacía el bidón |
| `capo_cerrar` | al montar lo último |
| `cargador_pinzas` | al poner la batería a cargar |
| `cargador_zumbido` | bucle mientras carga |
| `cargador_listo` | al terminar de cargar |

**Entregados** por Claude el 2026-12-31, en `Assets/_Project/Resources/Audio`. Los tres bucles empalman sin corte: se reproducen enteros con `loop`. Si hace falta otro, se pide en «Peticiones»: no se sustituye por uno hecho por código.

**Textos en pantalla.** Los estilos que ya hay, sin inventar otros: `HudSkin`, `HudGauge`, `HudMeasure`, `NoticeHud` a través de `PlayerFeedback.ShowInfo(..., NoticeTopic.Errand)`, y el aro de mantener pulsado de `HoldHud`.

## Modelos de las entregas 2 a 4

Hechos en Blender el 2026-12-31 y ya colocados (`PrototypeAssetBuilder.LabSurprise.cs`, `PrototypeAssetBuilder.ForestDistress.cs`). Se cargan como los de la entrega 1: `BakedProps.Load("ArtSource/Props/<X>/salida/<X>.bin", labMeshes)` y `BakedProps.Skin("<X>")`, con `<X>` = `Presion`, `Auxilio` o `Traslado`.

Metros, ejes y giros de Unity; el frente mira a −Z. «Pared» quiere decir que el origen está en la pared y la pieza sobresale hacia −Z. Los sitios son locales a la pieza que se nombra. «Brilla» quiere decir material propio, de los `Glow…` que ya hay. Los sonidos de estas tres se piden en `SurpriseSounds.cs`: mientras falte una grabación propia suena otra que ya está en el juego, o nada.

### Contrato de la entrega 2: Presión en Criogenia

| Parte | Origen | Dónde va |
|---|---|---|
| `Manometro` | pared, centro de la esfera | centro a 1,55 de altura; mide 0,75 × 0,87 |
| `Aguja` | su eje | `(0, 0, -0.100)` del `Manometro`; giro Z = `120 - 2.6667 * presión`, de 0 a 90 |
| `Franja_Facil`, `_Normal`, `_Dificil`, `_Pesadilla` | el de la `Aguja` | una sola, en `(0, 0, -0.106)`; mismo giro, con la presión buscada. Lo verde cubre 6, 4, 3 o 2 puntos a cada lado; lo rojo empieza 15 por encima |
| `Avisador` | pared, centro | tres en Criogenia, a 0,80 de altura y 0,30 entre ellos |
| `Pulsador` | su cara | `(0.048, 0, -0.092)` del `Avisador`; al pulsar entra 0,006 hacia +Z |
| `Repetidor` | pared, centro | uno junto a cada válvula |
| `Mas`, `Quieta`, `Menos` | su centro | en los dos: `y` 0,062, 0 y −0,062, `z` −0,096; `x` −0,045 en el `Avisador` y 0 en el `Repetidor`. Brillan verde, ámbar y rojo; apagadas, con la textura |
| `Rotulo_Contencion`, `_Laboratorio`, `_Bombas` | su centro | `(0, 0.122, -0.0915)` de `Avisador` y `Repetidor` |
| `Valvula` | pared, centro del eje | a 1,25 de altura; mide 1,10 de alto y sale 0,34 |
| `Indice` | su punta | `(-0.08 + 0.04 * posición, 0.262, -0.224)` de la `Valvula`, posición de 0 a 4 |
| `Volante` | su centro | puesto, `(0, 0, -0.300)` de la `Valvula`; gira en Z (a la izquierda abre: Z positivo). Suelto en el suelo, a 0,030 y con X 90° |

Las válvulas son iguales; dos salen sin `Volante`.

### Contrato de la entrega 3: Pedir auxilio

| Parte | Origen | Dónde va |
|---|---|---|
| `Mesa` | suelo, centro | 1,70 × 0,72; quien opera se pone en −Z |
| `Lampara`, `Ampolla`, `Filamento` | base de la lámpara | los tres juntos en `(0.175, 0.915, 0.04)`; sueltos, de pie, a 0,015 del suelo. La `Ampolla` es vidrio; el `Filamento` brilla solo con corriente |
| `Cristal` | su cara de contacto | `(0.425, 0.935, -0.051)`; suelto, tumbado con X 90° y a 0,020 |
| `Manipulador` | centro de la base | `(0.12, 0.76, -0.215)`; suelto, apoyado a 0 |
| `Brazo` | su eje | `(0, 0.0405, 0.018)` del `Manipulador`, siempre con él; al transmitir baja con X −4° |
| `Aguja` | su eje | `(-0.245, 0.984, -0.0435)`; giro Z de +50° (nada) a −50° (señal limpia) |
| `Boton_Izquierda`, `Boton_Derecha` | su base | `(-0.50, 0.810, -0.234)` y `(-0.38, 0.810, -0.234)`, los dos con X −28°; al pulsar entran 0,005 por su eje Y |
| `Testigo` | su centro | `(0.485, 1.185, -0.0515)`; pone «EN EL AIRE». Encendido, su textura de color va **también** como mapa de emisión, o el texto desaparece |
| `Interruptor` | pared, centro | a 1,40 de altura; la puerta abierta ocupa hasta 0,37 a su izquierda |
| `Palanca` | su eje | `(0, -0.060, -0.062)` del `Interruptor`; X 0° con línea, −100° saltada |
| `Piloto` | su centro | `(0.082, 0.140, -0.046)` del `Interruptor`; brilla rojo cuando ha saltado |

Los sitios sin nombre de pieza son de la `Mesa`.

### Contrato de la entrega 4: El traslado

| Parte | Origen | Dónde va |
|---|---|---|
| `Capsula`, `Vidrio`, `Latido` | centro de la cápsula | los tres juntos; en el suelo, a 0,170. El `Vidrio` es vidrio; el `Latido` late con escala entre 0,92 y 0,98: a tamaño 1 asoma un milímetro por el vidrio |
| `Anclaje` | pared, centro | a 1,25 de altura; la cápsula va en `(0, 0, -0.215)` |
| `Garra_Izquierda`, `Garra_Derecha` | su bisagra | `(-0.160, 0.175, -0.072)` y `(0.160, 0.175, -0.072)` del `Anclaje`; X 0° cerrada, 75° abierta |
| `Llave` | donde entra en el anclaje | `(-0.268, 0.180, -0.075)` y `(0.268, 0.180, -0.075)` del `Anclaje`; gira en Z. Suelta, a 0,0195 del suelo y con Z −90° |
| `Base` | suelo, centro | junto al ascensor; la cápsula se apoya en `(0, 0.640, 0)` |
| `Piloto` | su centro | `(0.062, 0.372, -0.108)` de la `Base`; brilla rojo sin cápsula y verde con ella |

**Llevarla.** La postura está hecha en Blender para los ocho, en `ArtSource/Characters/Comun/Agarres/salida/Capsula_<Nombre>.json`, con los mismos ejes que las tarjetas (`CharacterModels.Grips.cs`, `CardGrip` y `RestTurns`). No hace falta buscar las manos por código ni retocar dedos.

- `D[SW_Chest]` = giro actual del pecho por el inverso de su giro en reposo (`RestTurns`).
- Para cada hueso de `bones`, en ese orden: `D[hueso] = D[anterior] * turns[i]`, y su giro es `D[hueso] * reposo[hueso]`. El anterior es el pecho para el brazo, el brazo para el antebrazo, el antebrazo para la mano, la mano para la primera falange y la falange previa para las demás.
- La cápsula va en `pecho.position + D[SW_Chest] * capsule`, con giro `D[SW_Chest] * turn`. Como cuelga del pecho igual que los brazos, las manos no se despegan al andar.
- `lean`: grados que la espalda se echa atrás. Se reparten entre `SW_Spine` y `SW_Chest` y el cuello compensa.

Para retocar una: abrir `Agarres/Capsula_<Nombre>.blend`, mover la acción «Capsula» y exportar como dice la cabecera de `llevar_capsula.py`.

### Sonidos de las entregas 2 a 4 (sin descargar)

Candidatos buscados el 2026-12-31, todos grabaciones **CC0** según su ficha. **No se descargan sin permiso del usuario.** Al añadir el archivo a `Resources/Audio`, el juego lo usa solo.

| Archivo del juego | Candidato | Tamaño | Mientras tanto |
|---|---|---|---|
| `valvula_giro` | [Rueda oxidada, Nox_Sound](https://freesound.org/people/Nox_Sound/sounds/559470/) | 1,3 MB | `escopeta_cierra` |
| `vapor_revienta` | [Olla a presión, Joseph Sardin](https://bigsoundbank.com/pressure-cooker-s0805.html) | 9,3 MB | `capo_cerrar` |
| `radio_ruido` | [Ruido de onda corta 2, zmobie](https://freesound.org/people/zmobie/sounds/257879/) | 0,24 MB | nada |
| `radio_telegrafo` | [Manipulador Morse, Mediaman57](https://freesound.org/people/Mediaman57/sounds/347147/) | 2,8 MB | nada |
| `chispas` | [Soldaduras cortas, Joseph Sardin](https://bigsoundbank.com/short-welds-s0952.html) | 0,9 MB | nada |
| `capsula_latido` | [Latido 4, Joseph Sardin](https://bigsoundbank.com/heart-beat-4-s1929.html) | 6,5 MB | nada |

`interruptor_salta` e `interruptor_sube` salen de la grabación 1092, ya descargada para la camioneta. El resto usa grabaciones que ya están en el juego.

## Reglas para todas las tareas

- El cliente pide y el host decide. Estado en `NetworkVariable`, para que quien vuelve tras desconectarse vea lo mismo.
- Números en `Data/World/SurpriseSettings.asset`, no en el código.
- Ningún texto dice **dónde** está algo (usuario, 2026-12-27).
- Las criaturas solo se enteran por `StimulusService.TryEmit`.
- La escena sale de `PrototypeAssetBuilder.BuildForestOnly`; no se edita a mano.
- Fuera de los commits: `LakeWater.mat`, `Rain.mat`, `UniversalRenderPipelineGlobalSettings.asset`, `EditorBuildSettings.asset` y cualquier material o prefab que Unity ensucie solo.
- Un commit local por tarea, por nombre de archivo. Sin push, rebase, reset, clean ni stash.
- Pruebas con Unity cerrado: `powershell -ExecutionPolicy Bypass -File Tools\run-editmode-tests.ps1 -Filter <Clase>` (con `-Platform PlayMode` si toca). Solo las de lo que se toca. Abajo: «Pasar `<Clase>`».

## Fallos a vigilar

1. Alguien suelta el botón, se aleja o lo derriban a mitad de montar → vuelve a cero y la pieza no se pierde. (Tarea 4)
2. Dos personas cogen la misma pieza o montan a la vez → vale una; la otra recibe «ocupado». (Tareas 3 y 4)
3. Barrera abierta, todos junto a la camioneta y algo sin montar → no empieza la cuenta atrás y el objetivo dice qué falta. (Tarea 2)
4. Cogen la batería después de volver la luz → el cargador funciona igual, en cualquier orden. (Tarea 4)
5. Todos caídos con la camioneta lista o a medias → la partida se pierde igual que ahora. (Tarea 2)

---

### Tarea 1: Reglas puras de la sorpresa

**Archivos:**
- Crear: `Assets/_Project/Code/World/Surprise/SurpriseRules.cs`, `PiecePlan.cs`, `SurpriseHistoryStore.cs`, `SurpriseSettings.cs`
- Prueba: `Assets/_Project/Code/Tests/EditMode/World/SurpriseRulesTests.cs`

**Interfaces que produce** (`namespace SomethingWaits.World`):

```csharp
public enum SurpriseKind : byte { None = 0, Truck = 1, Distress = 2, Pressure = 3, Transfer = 4 }
public enum MissionPieceId : byte { None = 0, Battery = 1, Hose = 2, Jerrycan = 3 }

public static class SurpriseRules
{
    public static MatchMap MapOf(SurpriseKind kind);                 // Truck y Distress: Bosque; Pressure y Transfer: Laboratorio
    public static string TitleOf(SurpriseKind kind);                 // «La camioneta no arranca»
    public static string RadioOf(SurpriseKind kind);                 // última frase de la introducción
    public static string NameOf(MissionPieceId piece);               // «batería», «manguera», «bidón»
    public static MissionPieceId[] PiecesOf(SurpriseKind kind);      // Truck: Battery, Hose, Jerrycan
    public static SurpriseKind Pick(IReadOnlyList<SurpriseKind> available, SurpriseKind last, int seed);
}
public static class PiecePlan
{   // índice de sitio para cada pieza; vacío si no se puede
    public static int[] Choose(IReadOnlyList<(string Zone, Vector3 Position)> spots, int pieces, Vector3 away, float minDistance, int seed);
}
public static class SurpriseHistoryStore
{   // surprise_history.json en persistentDataPath; un fallo de disco devuelve None y no rompe la partida
    public static SurpriseKind Last(MatchMap map, string path = null);
    public static void Record(MatchMap map, SurpriseKind kind, string path = null);
}
```

`SurpriseSettings : ScriptableObject`, con estos valores: `MountSeconds 4`, `ChargeSeconds 25`, `ChargerNoiseInterval 5`, `ChargerNoiseScale 0.35`, `MountNoiseInterval 1`, `MountNoiseScale 0.35`, `MinPieceDistance 20`.

- [ ] **Paso 1: escribir las pruebas que fallan**

```csharp
[Test] public void NeverTheSameTwiceInARow()
{
    var two = new[] { SurpriseKind.Truck, SurpriseKind.Distress };
    for (int seed = 0; seed < 200; seed++)
        Assert.AreEqual(SurpriseKind.Distress, SurpriseRules.Pick(two, SurpriseKind.Truck, seed));
}
[Test] public void WithOnlyOneBuiltItRepeats() =>
    Assert.AreEqual(SurpriseKind.Truck, SurpriseRules.Pick(new[] { SurpriseKind.Truck }, SurpriseKind.Truck, 7));
[Test] public void WithNoneBuiltThereIsNoSurprise() =>
    Assert.AreEqual(SurpriseKind.None, SurpriseRules.Pick(System.Array.Empty<SurpriseKind>(), SurpriseKind.None, 7));
[Test] public void TheFirstMatchCanBringEither() // con last = None salen las dos en 200 semillas
[Test] public void PiecesGoToDifferentZonesAndFarFromWhereTheyAreUsed() // 300 semillas, 10 sitios en 8 zonas, 2 de ellos a menos de 20 m: 3 índices distintos, 3 zonas distintas, todos a 20 m o más
[Test] public void TooFewSpotsGivesNothing() // 2 zonas válidas para 3 piezas: devuelve vacío
[Test] public void HistoryRemembersEachMapAndSurvivesABrokenFile() // en archivo temporal: bosque y laboratorio por separado; con texto roto, None
[Test] public void NoTextSaysWhereAPieceIs() // TitleOf y RadioOf no contienen: garaje, cabaña, lago, comedor, antena, estación, torre
```

- [ ] **Paso 2:** Pasar `SurpriseRulesTests`. Esperado: no compila, faltan los tipos.
- [ ] **Paso 3:** escribir los cuatro archivos. Texto exacto de la radio para `Truck`: «Central: La camioneta no va a arrancar: le faltan la batería, una manguera y gasolina. Búsquenlas mientras recogen las muestras. Y si oyen que alguien los llama... no contesten.»
- [ ] **Paso 4:** Pasar `SurpriseRulesTests`. Esperado: todas pasan.
- [ ] **Paso 5:** commit «Misiones sorpresa: reglas del sorteo y del reparto de piezas».

### Tarea 2: La etapa nueva en la misión

**Archivos:**
- Crear: `Assets/_Project/Code/World/Surprise/SurpriseMission.cs`
- Modificar: `Missions/Model/MissionModel.cs`, `Missions/Network/LabMission.cs`, `Tests/PlayMode/HostSceneFixture.cs`, `DebugTools/Autoplay/AutoplayBot.cs`
- Prueba: `Tests/EditMode/Missions/MissionModelTests.cs`

**Interfaces que produce:**

```csharp
public abstract class SurpriseMission : NetworkBehaviour
{
    public static bool Enabled { get; set; }                 // true; HostSceneFixture lo apaga, como TeamLobby
    public static SurpriseMission Active { get; }            // en todos los equipos; null si no hay
    public abstract SurpriseKind Kind { get; }
    public MissionPieceId[] Pieces { get; }
    public int PiecesFound { get; }
    public bool Has(MissionPieceId piece);
    public abstract bool IsComplete { get; }
    public abstract bool BlocksCall { get; }                 // no se puede llamar a la salida sin terminarla
    public abstract string Objective { get; }                // con luz; «qué · detalle», como los demás objetivos
    public void ServerActivate(int seed);
    public bool ServerTakePiece(MissionPieceId piece);       // false si ya la tiene el equipo
    public abstract void ServerForceComplete();
}
```

En `MissionModel`: `MissionStage.Surprise = 16`, `MissionFacts.SurprisePending`, y `Chapter(MissionStage stage, bool hunt, string surprise = null)` y `ChaptersOf(bool surprise)` (4 con sorpresa, 3 sin ella). Con sorpresa, la parte 3 es la sorpresa con su título y la 4 es salir.

`LabMission` recibe `[SerializeField] SurpriseMission[] surprises`. Tras fijar `matchSeed`, el host elige con `SurpriseRules.Pick` entre las de la escena, la activa y la apunta en el historial. Las demás quedan apagadas.

- [ ] **Paso 1: escribir las pruebas que fallan** (en `MissionModelTests`)

```csharp
private static MissionFacts Forest(bool pending) => new() { Started = true, SpecimensRequired = 6, SpecimensFound = 6, RequiredGenerators = 3, ActiveGeneratorsRunning = 3, SurprisePending = pending };

[Test] public void TheSurpriseComesAfterTheLightAndBeforeLeaving()
{
    Assert.AreEqual(MissionStage.Surprise, MissionModel.Evaluate(Forest(true)));
    Assert.AreEqual(MissionStage.ActivateExtraction, MissionModel.Evaluate(Forest(false)));
}
[Test] public void WithTheBarrierOpenTheSurpriseStillShows() // ExtractionActivated y ElevatorOpen con pending: Surprise
[Test] public void NobodyEscapesWithTheSurprisePending() // Escaped = true con pending: no es Completed
[Test] public void EveryoneDownedStillLosesWithTheSurprisePending() // Failed
[Test] public void WithoutLightTheSurpriseWaits() // ActiveGeneratorsRunning = 2, pending: ActivateGenerators
[Test] public void InTheLabItComesBeforeTheScan() // flujo variable con todo encendido, SampleMissing y pending: Surprise
[Test] public void WithASurpriseThereAreFourParts()
{
    Assert.AreEqual((3, "La camioneta no arranca"), MissionModel.Chapter(MissionStage.Surprise, true, "La camioneta no arranca"));
    Assert.AreEqual((4, "Salir del bosque"), MissionModel.Chapter(MissionStage.Gather, true, "La camioneta no arranca"));
    Assert.AreEqual((3, "Salir del bosque"), MissionModel.Chapter(MissionStage.Gather, true));
    Assert.AreEqual(4, MissionModel.ChaptersOf(true)); Assert.AreEqual(3, MissionModel.ChaptersOf(false));
}
```

- [ ] **Paso 2:** Pasar `MissionModelTests`. Esperado: fallan las nuevas.
- [ ] **Paso 3:** escribir `SurpriseMission`, la etapa y los cambios de `LabMission`:
  - `IsPowered` incluye `MissionStage.Surprise`: con luz, sigue habiendo luz.
  - `UpdateElevator` recibe `everyoneInside && !pendiente`: sin terminar no hay cuenta atrás.
  - `Objective` devuelve `SurpriseMission.Active.Objective` en la etapa nueva.
  - `ServerForceCompleteObjectives` llama a `ServerForceComplete`.
  - `AutoplayBot` apaga `SurpriseMission.Enabled` donde ya apaga `IntroSequence` y `TeamLobby`: el robot no sabe hacerla y se quedaría parado.
- [ ] **Paso 4:** Pasar `MissionModelTests` y, en PlayMode, `LabMissionTests`. Esperado: todas pasan; las de siempre no cambian.
- [ ] **Paso 5:** commit «Misiones sorpresa: etapa propia entre la luz y la salida».

### Tarea 3: Piezas que se encuentran

**Archivos:**
- Crear: `Assets/_Project/Code/World/Surprise/PieceSpot.cs`
- Prueba: se cubre en la tarea 6, con la escena.

**Interfaz que produce:** `public sealed class PieceSpot : NetworkInteractable`, con `string Zone`, `MissionPieceId Piece` (en `NetworkVariable<byte>`; `None` = vacío, ni se ve ni se toca) y `void ServerSet(MissionPieceId piece)`. Campo `GameObject[] looks`, con el modelo de cada pieza en el índice de `MissionPieceId`.

- [ ] **Paso 1:** escribirla siguiendo `NetworkSpecimen`: no ocupa hueco y cuenta para todo el equipo. Texto al mirar: «Coger la batería», «Coger la manguera», «Coger el bidón». Al cogerla: `ServerTakePiece`, sonido `pieza_coger`, estímulo `StimulusType.PickupItem` y aviso a todos «Batería · 1 de 3».
- [ ] **Paso 2:** comprobar que compila: Pasar `SurpriseRulesTests`. Esperado: pasan.
- [ ] **Paso 3:** commit «Misiones sorpresa: piezas que cuentan para el equipo».

### Tarea 4: La camioneta y el cargador

**Archivos:**
- Mover, con su `.meta`: `Inventory/Model/HoldModel.cs` → `World/Interaction/HoldModel.cs` (`namespace SomethingWaits.World`); ajustar `HoldModelTests`
- Crear: `World/Surprise/TruckRepairModel.cs`, `TruckRepair.cs`, `TruckMount.cs`, `BatteryCharger.cs`
- Modificar: `UI/Prototype/HoldHud.cs`
- Prueba: `Tests/EditMode/World/TruckRepairModelTests.cs`

**Interfaces que produce:**

```csharp
public sealed class TruckRepairModel                          // pura
{
    public void Found(MissionPieceId piece);
    public bool BeginCharge(bool powered, double now, float seconds);   // pide batería encontrada, luz y cargador libre
    public float Charge(double now);                          // 0 a 1
    public bool TakeCharged(double now);                      // solo con la carga completa
    public MissionPieceId NextToMount { get; }                // manguera, bidón y batería cargada, en ese orden; None si no hay nada
    public bool Mount(MissionPieceId piece);
    public bool IsMounted(MissionPieceId piece);
    public bool IsComplete { get; }
    public string Describe(double now, bool barrierOpen);
}
```

- `TruckRepair : SurpriseMission`: `Kind = Truck`, `BlocksCall = false`.
- `TruckMount : NetworkInteractable, IHoldInteractable`: un solo punto, ante el capó, que monta `NextToMount` en 4 s. Sigue a `CellPadlock`.
- `BatteryCharger : NetworkInteractable`.

- [ ] **Paso 1: escribir las pruebas que fallan**

```csharp
[Test] public void TheBatteryNeedsLightAndTwentyFiveSeconds()
{
    var m = new TruckRepairModel(); m.Found(MissionPieceId.Battery);
    Assert.IsFalse(m.BeginCharge(false, 0, 25f));
    Assert.IsTrue(m.BeginCharge(true, 0, 25f));
    Assert.IsFalse(m.TakeCharged(24.9)); Assert.AreEqual(MissionPieceId.None, m.NextToMount);
    Assert.IsTrue(m.TakeCharged(25)); Assert.AreEqual(MissionPieceId.Battery, m.NextToMount);
}
[Test] public void HoseAndFuelCanGoInBeforeTheLight() // Found(Hose), Found(Jerrycan): NextToMount es Hose y, montada, Jerrycan
[Test] public void NothingIsMountedTwiceNorWithoutFindingIt() // Mount(Hose) sin encontrar: false; segunda vez: false
[Test] public void ItIsCompleteOnlyWithTheThree()
[Test] public void ItSaysWhatIsMissingAndNeverWhere()
{   // sin nada encontrado: «Deja lista la camioneta · Falta encontrar la batería, la manguera y el bidón.»
    // con todo encontrado y la batería sin cargar: «Deja lista la camioneta · Falta cargar la batería y montar la manguera y el bidón.»
    // barrierOpen añade al final: « La barrera ya está abierta.»
}
```

- [ ] **Paso 2:** Pasar `TruckRepairModelTests`. Esperado: no compila.
- [ ] **Paso 3:** escribir los archivos. Textos al mirar:
  - Camioneta: «Mantén para montar la manguera», «Mantén para echar la gasolina», «Mantén para montar la batería»; sin nada que montar, «Le falta: batería y bidón».
  - Cargador: «Poner la batería a cargar», «Sin corriente», «Cargando», «Coger la batería cargada», «Hace falta una batería».
  - Ruido: cargando, `Machinery` cada 5 s; montando, `DoorSlow` cada 1 s; las escalas, en `SurpriseSettings`.
  - Capó: abierto cuando la misión está activa y ha acabado la introducción. Al montar lo último se cierra y se encienden los faros.
  - `HoldHud` acepta también `TruckMount`, con el mismo aro y el icono de la pieza.
- [ ] **Paso 4:** Pasar `TruckRepairModelTests` y `HoldModelTests`. Esperado: pasan.
- [ ] **Paso 5:** commit «La camioneta no arranca: montar, cargar y salir».

### Tarea 5: Anuncio y pantalla

**Archivos:**
- Crear: `UI/Prototype/SurpriseHud.cs`
- Modificar: `UI/Prototype/ObjectiveHud.cs`, `UI/Prototype/ObjectiveIcons.cs`, `World/Intro/IntroSequence.cs`, `DebugTools/Editor/CreatureMenu.cs` (o un `SurpriseMenu.cs` al lado)
- Prueba: `Tests/EditMode/UI/HudBlocksTests.cs`

**Interfaces:** `SurpriseHud.Draw(float left, float top, float textLeft)` devuelve la `y` donde sigue `ErrandHud`. `ObjectiveHud.TryStep(..., bool hunt = false, bool surprise = false)`.

- [ ] **Paso 1: prueba que falla:** `TheSurpriseIsOneMoreStepOnlyWhenThereIsOne`: con `hunt` y `surprise`, `Surprise` es el paso 3 de 6; sin `surprise`, no es un paso y el total sigue en 5.
- [ ] **Paso 2:** Pasar `HudBlocksTests`. Esperado: falla.
- [ ] **Paso 3:** escribirlo:
  - Antes de la luz, debajo del objetivo y con el aspecto de `ErrandHud`: una marca por pieza y «La camioneta no arranca, 1 de 3». Se ve **desde el principio**, también con cero.
  - En la etapa `Surprise`, es el objetivo principal y esa fila desaparece.
  - `IntroSequence.Lines` cambia **su última frase** por `SurpriseRules.RadioOf` si hay misión. Siguen siendo cinco: no cambia ningún tiempo.
  - Al abrirse la verja, aviso con `NoticeHud`: título «Esta noche», texto el de `TitleOf`.
  - Menú del editor «SOMETHING WAITS/Misión sorpresa»: Al azar, La camioneta no arranca.
- [ ] **Paso 4:** Pasar `HudBlocksTests`. Esperado: pasan.
- [ ] **Paso 5:** commit «Misiones sorpresa: anuncio, piezas y objetivo en pantalla».

### Tarea 6: Colocarlo en el bosque y probarlo entero

**Archivos:**
- Crear: `DebugTools/Editor/Art/PrototypeAssetBuilder.ForestSurprise.cs`, `Tests/PlayMode/SurpriseTests.cs`
- Modificar: `PrototypeAssetBuilder.ForestMission.cs`, `PrototypeAssetBuilder.ForestRooms.cs`, `PrototypeAssetBuilder.ForestBuildings.cs` (que `Truck` pueda dejar fuera el capó), `Scenes/Forest_01.unity`

- [ ] **Paso 1: escribir las pruebas que fallan**, con `ForestTests` como guía:
  - `EveryPieceSpotIsReachableWithoutKeys`: los 10 sitios o más, en zonas sin `requiredAccess`, con camino por la malla de navegación desde la verja y sin nada sólido encima.
  - `TheTruckMissionFromStartToFinish`: coger las tres piezas, montar manguera y bidón **antes** de la luz, seis muestras, tres generadores, abrir la barrera, comprobar que con todos junto a la camioneta no hay cuenta atrás (`SecondsUntilDoorsClose` es −1), cargar, montar la batería y salir.
  - `LettingGoOrBeingDownedStartsTheMountOver`: soltar a la mitad, y derribado a la mitad: progreso a cero y la pieza sigue sin montar.
  - `TwoPlayersCannotMountAtOnce`: el segundo recibe `Busy`.
- [ ] **Paso 2:** Pasar `SurpriseTests` en PlayMode. Esperado: fallan.
- [ ] **Paso 3:** montar: 10 sitios de pieza o más, en 8 zonas abiertas o más (edificios sin llave, `GarajeOeste`, torre, cabañas del oeste y exterior junto a senderos), nunca encima de una muestra; el cargador en la mesa de la garita, apartando los papeles y sin tapar el lanzadardos; el punto de montar ante el capó; los faros apagados hasta el final.
- [ ] **Paso 4:** ejecutar `BuildForestOnly` y Pasar `SurpriseTests` y `ForestTests` en PlayMode. Esperado: pasan.
- [ ] **Paso 5:** guardar tres capturas en `BuildLogs/Sorpresa/`: camioneta con el capó abierto y sin montar, montada, y cargador con la batería puesta.
- [ ] **Paso 6:** commit «La camioneta no arranca, colocada en el bosque», e informe `Docs/handoff/REPORT_ANTIGRAVITY_014.md`.

---

## Al terminar

1. Antigravity entrega el informe y para. No une nada.
2. Claude revisa los cambios, une la rama en `mapa/generadores-texturas` cuando el usuario lo pida y pasa EditMode completo.
3. El usuario prueba: solo y con dos equipos. Después, el plan de la entrega 2.

## Peticiones

Una línea por petición: quién, qué necesita y por qué. Quien la resuelve la tacha.

- (ninguna)
